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
    public class CreditsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CreditsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Credits - список кредитов текущего пользователя
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Credit>>> GetCredits()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            return await _context.Credits.Where(c => c.UserId == userId).ToListAsync();
        }

        // POST: api/Credits - взять кредит
        [HttpPost]
        public async Task<ActionResult<Credit>> TakeCredit(CreditDto dto)
        {
            if (dto.Amount <= 0)
                return BadRequest("Сумма кредита должна быть больше нуля");

            if (dto.TermMonths <= 0)
                return BadRequest("Срок кредита должен быть больше нуля");

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            decimal monthlyRate = dto.InterestRate / 100 / 12;
            decimal monthlyPayment = dto.Amount * (monthlyRate * (decimal)Math.Pow((double)(1 + monthlyRate), dto.TermMonths))
                / ((decimal)Math.Pow((double)(1 + monthlyRate), dto.TermMonths) - 1);

            var credit = new Credit
            {
                UserId = userId,
                Amount = dto.Amount,
                InterestRate = dto.InterestRate,
                TermMonths = dto.TermMonths,
                MonthlyPayment = Math.Round(monthlyPayment, 2),
                RemainingDebt = dto.Amount,
                Status = "Active",
                IssuedAt = DateTime.UtcNow
            };

            _context.Credits.Add(credit);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetCredits), new { id = credit.Id }, credit);
        }
    }

    public class CreditDto
    {
        public decimal Amount { get; set; }
        public decimal InterestRate { get; set; }
        public int TermMonths { get; set; }
    }
}