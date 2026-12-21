using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PBank.Data;
using PBank.Models;
using System.Globalization;
using System.Security.Claims;

namespace PBank.Controllers
{
    [Route("api/[controller]")]
    [ApiController] 
    [Authorize]
    public class CashbacksController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CashbacksController(AppDbContext context)
        {
            _context = context;
        }

        private static string CurrentWeekKey()
        {
            var now = DateTime.UtcNow;
            var cal = CultureInfo.InvariantCulture.Calendar;
            int week = cal.GetWeekOfYear(now, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
            return $"{now.Year}-W{week:D2}";
        }

        // Гарантирует, что для текущей недели есть пул из 5 категорий
        private async Task<List<CashbackCategory>> EnsureWeekPool()
        {
            string weekKey = CurrentWeekKey();
            var pool = await _context.CashbackCategories
                .Where(c => c.WeekKey == weekKey)
                .ToListAsync();

            if (pool.Count == 0)
            {
                // Берём все базовые категории (WeekKey == null) и выбираем 5 случайных
                var baseCats = await _context.CashbackCategories
                    .Where(c => c.WeekKey == null)
                    .ToListAsync();

                var rnd = new Random();
                var chosen = baseCats.OrderBy(_ => rnd.Next()).Take(5).ToList();

                foreach (var c in chosen)
                {
                    c.WeekKey = weekKey;
                }
                await _context.SaveChangesAsync();
                pool = chosen;
            }

            return pool;
        }

        // GET: api/Cashbacks/categories — справочник (базовые категории)
        [HttpGet("categories")]
        public async Task<ActionResult<IEnumerable<CashbackCategory>>> GetCategories()
        {
            return await _context.CashbackCategories
                .Where(c => c.WeekKey == null)
                .ToListAsync();
        }

        // GET: api/Cashbacks/pool — пул текущей недели + выбранные пользователем
        [HttpGet("pool")]
        public async Task<ActionResult> GetPool()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var pool = await EnsureWeekPool();
            string weekKey = CurrentWeekKey();

            var mySelections = await _context.Cashbacks
                .Where(c => c.UserId == userId && c.WeekKey == weekKey)
                .ToListAsync();

            return Ok(new
            {
                weekKey,
                pool = pool.Select(c => new
                {
                    c.Id,
                    c.Name,
                    c.Percent,
                    selected = mySelections.Any(s => s.CategoryId == c.Id)
                }),
                selectedIds = mySelections.Select(s => s.CategoryId).ToList(),
                maxSelect = 2
            });
        }

        // POST: api/Cashbacks/select — выбрать 1–2 категории из пула
        [HttpPost("select")]
        public async Task<ActionResult> Select([FromBody] SelectCashbackDto dto)
        {
            if (dto.CategoryIds == null || dto.CategoryIds.Count == 0)
                return BadRequest("Выберите хотя бы одну категорию");

            if (dto.CategoryIds.Count > 2)
                return BadRequest("Можно выбрать не более 2 категорий");

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var pool = await EnsureWeekPool();
            string weekKey = CurrentWeekKey();

            var poolIds = pool.Select(c => c.Id).ToHashSet();
            if (dto.CategoryIds.Any(id => !poolIds.Contains(id)))
                return BadRequest("Можно выбрать только категории из пула текущей недели");

            // Удаляем старые выборы на эту неделю
            var old = await _context.Cashbacks
                .Where(c => c.UserId == userId && c.WeekKey == weekKey)
                .ToListAsync();
            _context.Cashbacks.RemoveRange(old);

            // Добавляем новые
            foreach (var cid in dto.CategoryIds.Distinct())
            {
                _context.Cashbacks.Add(new Cashback
                {
                    UserId = userId,
                    CategoryId = cid,
                    Balance = 0,
                    WeekKey = weekKey,
                    LastUpdated = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Категории кэшбека обновлены", weekKey });
        }

        // GET: api/Cashbacks — выбранные категории на текущую неделю (+ история)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Cashback>>> GetCashbacks()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            if (role == "Admin" || role == "Employee")
                return await _context.Cashbacks.Include(c => c.Category).ToListAsync();

            return await _context.Cashbacks.Include(c => c.Category)
                .Where(c => c.UserId == userId)
                .ToListAsync();
        }

        // POST: api/Cashbacks — совместимость со старым фронтом (выбор одной категории)
        [HttpPost]
        public async Task<ActionResult<Cashback>> CreateCashback(CashbackDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var pool = await EnsureWeekPool();
            string weekKey = CurrentWeekKey();

            var category = pool.FirstOrDefault(c => c.Id == dto.CategoryId);
            if (category == null) return BadRequest("Категория не из пула текущей недели");

            var mySelections = await _context.Cashbacks
                .Where(c => c.UserId == userId && c.WeekKey == weekKey)
                .ToListAsync();

            if (mySelections.Count >= 2)
                return BadRequest("Можно выбрать не более 2 категорий");

            var existing = mySelections.FirstOrDefault(c => c.CategoryId == dto.CategoryId);
            if (existing != null)
            {
                existing.Balance += dto.Balance;
                existing.LastUpdated = DateTime.UtcNow;
            }
            else
            {
                _context.Cashbacks.Add(new Cashback
                {
                    UserId = userId,
                    CategoryId = dto.CategoryId,
                    Balance = dto.Balance,
                    WeekKey = weekKey,
                    LastUpdated = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();
            return Ok();
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCashback(int id)
        {
            var cb = await _context.Cashbacks.FindAsync(id);
            if (cb == null) return NotFound();
            _context.Cashbacks.Remove(cb);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    public class CashbackDto
    {
        public int CategoryId { get; set; }
        public decimal Balance { get; set; }
    }

    public class SelectCashbackDto
    {
        public List<int> CategoryIds { get; set; } = new();
    }
}