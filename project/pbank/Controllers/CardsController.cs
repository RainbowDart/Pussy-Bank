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
    public class CardsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CardsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Card>>> GetCards()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            if (role == "Admin" || role == "Employee")
                return await _context.Cards.Include(c => c.Account).ToListAsync();

            return await _context.Cards.Include(c => c.Account)
                .Where(c => c.Account.UserId == userId).ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<Card>> CreateCard(Card card)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == card.AccountId && a.UserId == userId);

            if (account == null)
                return BadRequest("Счёт не найден или не принадлежит вам");

            card.CardNumber = GenerateCardNumber();
            card.CardHolder = User.FindFirst(ClaimTypes.Name)?.Value?.ToUpper() ?? "UNKNOWN";
            card.ExpiryDate = DateTime.Now.AddYears(3).ToString("MM/yy");
            card.CVV = GenerateCVV();
            card.Status = "Active";
            card.Design = string.IsNullOrWhiteSpace(card.Design) ? "classic" : card.Design;

            _context.Cards.Add(card);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetCards), new { id = card.Id }, card);
        }

        [HttpPatch("{id}/block")]
        public async Task<IActionResult> BlockCard(int id)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            var card = await _context.Cards.Include(c => c.Account)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (card == null) return NotFound();

            if (role != "Admin" && role != "Employee" && card.Account.UserId != userId)
                return Forbid();

            card.Status = "Blocked";
            await _context.SaveChangesAsync();
            return Ok(card);
        }

        [HttpPatch("{id}/design")]
        public async Task<IActionResult> ChangeDesign(int id, [FromBody] CardDesignDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            var card = await _context.Cards.Include(c => c.Account)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (card == null) return NotFound();

            if (role != "Admin" && role != "Employee" && card.Account.UserId != userId)
                return Forbid();

            var allowed = new[] { "classic", "dark", "gradient", "gold" };
            if (!allowed.Contains(dto.Design))
                return BadRequest("Недопустимый дизайн");

            card.Design = dto.Design;
            await _context.SaveChangesAsync();
            return Ok(card);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCard(int id)
        {
            var card = await _context.Cards.FindAsync(id);
            if (card == null) return NotFound();

            _context.Cards.Remove(card);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private string GenerateCardNumber()
        {
            Random rnd = new Random();
            string num = "4276";
            for (int i = 0; i < 3; i++) num += rnd.Next(1000, 9999).ToString();
            return num;
        }

        private string GenerateCVV()
        {
            Random rnd = new Random();
            return rnd.Next(100, 999).ToString();
        }
    }

    public class CardDesignDto
    {
        public string Design { get; set; } = "classic";
    }
}