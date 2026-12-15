using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PBank.Data;
using PBank.Models;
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

        // GET: api/Cashbacks/categories — список доступных категорий
        [HttpGet("categories")]
        public async Task<ActionResult<IEnumerable<CashbackCategory>>> GetCategories()
        {
            return await _context.CashbackCategories.ToListAsync();
        }

        // GET: api/Cashbacks — кешбеки пользователя
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Cashback>>> GetCashbacks()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            if (role == "Admin" || role == "Employee")
                return await _context.Cashbacks.Include(c => c.Category).ToListAsync();

            return await _context.Cashbacks.Include(c => c.Category)
                .Where(c => c.UserId == userId).ToListAsync();
        }

        // POST: api/Cashbacks — выбрать категорию кешбека
        [HttpPost]
        public async Task<ActionResult<Cashback>> CreateCashback(CashbackDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var category = await _context.CashbackCategories.FindAsync(dto.CategoryId);
            if (category == null) return BadRequest("Категория не найдена");

            var existing = await _context.Cashbacks
                .FirstOrDefaultAsync(c => c.UserId == userId && c.CategoryId == dto.CategoryId);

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
                    Balance = dto.Balance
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
}