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

        // GET: api/Cards - список карт текущего пользователя
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Card>>> GetCards()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            return await _context.Cards
                .Include(c => c.Account)
                .Where(c => c.Account.UserId == userId)
                .ToListAsync();
        }

        // POST: api/Cards - создать карту для счёта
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

            _context.Cards.Add(card);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetCards), new { id = card.Id }, card);
        }

        // PATCH: api/Cards/5/block - заблокировать карту
        [HttpPatch("{id}/block")]
        public async Task<IActionResult> BlockCard(int id)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var card = await _context.Cards
                .Include(c => c.Account)
                .FirstOrDefaultAsync(c => c.Id == id && c.Account.UserId == userId);

            if (card == null)
                return NotFound();

            card.Status = "Blocked";
            await _context.SaveChangesAsync();

            return Ok(card);
        }

        private string GenerateCardNumber()
        {
            Random rnd = new Random();
            string num = "4276";
            for (int i = 0; i < 3; i++)
                num += rnd.Next(1000, 9999).ToString();
            return num;
        }

        private string GenerateCVV()
        {
            Random rnd = new Random();
            return rnd.Next(100, 999).ToString();
        }
    }
}