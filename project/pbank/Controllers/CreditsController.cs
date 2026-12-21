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

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Credit>>> GetCredits()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            if (role == "Admin" || role == "Employee")
                return await _context.Credits.ToListAsync();

            return await _context.Credits.Where(c => c.UserId == userId).ToListAsync();
        }

        // GET: api/Credits/pending — заявки для сотрудника/админа
        [Authorize(Roles = "Admin,Employee")]
        [HttpGet("pending")]
        public async Task<ActionResult<IEnumerable<Credit>>> GetPending()
        {
            return await _context.Credits
                .Where(c => c.Status == "Pending")
                .OrderBy(c => c.IssuedAt)
                .ToListAsync();
        }

        // POST: api/Credits — подать заявку (статус Pending)
        [HttpPost]
        public async Task<ActionResult<Credit>> TakeCredit(CreditDto dto)
        {
            if (dto.Amount <= 0) return BadRequest("Сумма кредита должна быть больше нуля");
            if (dto.TermMonths <= 0) return BadRequest("Срок кредита должен быть больше нуля");

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var credit = new Credit
            {
                UserId = userId,
                RequestedAmount = dto.Amount,
                RequestedRate = dto.InterestRate,
                RequestedTermMonths = dto.TermMonths,
                Amount = 0,
                InterestRate = 0,
                TermMonths = 0,
                MonthlyPayment = 0,
                RemainingDebt = 0,
                Status = "Pending",
                IssuedAt = DateTime.UtcNow
            };

            _context.Credits.Add(credit);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetCredits), new { id = credit.Id }, credit);
        }

        // PATCH: api/Credits/{id}/approve — одобрить заявку
        [Authorize(Roles = "Admin,Employee")]
        [HttpPatch("{id}/approve")]
        public async Task<IActionResult> Approve(int id, [FromBody] ApproveCreditDto dto)
        {
            var credit = await _context.Credits.FindAsync(id);
            if (credit == null) return NotFound();
            if (credit.Status != "Pending") return BadRequest("Заявка уже обработана");

            if (dto.Amount <= 0) return BadRequest("Сумма должна быть больше нуля");
            if (dto.TermMonths <= 0) return BadRequest("Срок должен быть больше нуля");
            if (dto.InterestRate < 0) return BadRequest("Ставка не может быть отрицательной");

            decimal monthlyRate = dto.InterestRate / 100 / 12;
            decimal monthlyPayment;

            if (monthlyRate == 0)
            {
                monthlyPayment = dto.Amount / dto.TermMonths;
            }
            else
            {
                double factor = Math.Pow((double)(1 + monthlyRate), dto.TermMonths);
                monthlyPayment = dto.Amount * (monthlyRate * (decimal)factor) / ((decimal)factor - 1);
            }

            credit.Amount = dto.Amount;
            credit.InterestRate = dto.InterestRate;
            credit.TermMonths = dto.TermMonths;
            credit.ApprovedAmount = dto.Amount;
            credit.ApprovedRate = dto.InterestRate;
            credit.ApprovedTermMonths = dto.TermMonths;
            credit.MonthlyPayment = Math.Round(monthlyPayment, 2);
            credit.RemainingDebt = dto.Amount;
            credit.Status = "Active";
            credit.ApprovedByUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            credit.ApprovedAt = DateTime.UtcNow;

            // Зачисляем сумму на первый счёт пользователя (желательно RUB, иначе любой)
            var account = await _context.Accounts
                .Where(a => a.UserId == credit.UserId)
                .OrderByDescending(a => a.Currency == "RUB")
                .ThenBy(a => a.Id)
                .FirstOrDefaultAsync();

            if (account != null)
            {
                account.Balance += dto.Amount;
            }

            await _context.SaveChangesAsync();
            return Ok(credit);
        }

        // PATCH: api/Credits/{id}/reject — отклонить заявку
        [Authorize(Roles = "Admin,Employee")]
        [HttpPatch("{id}/reject")]
        public async Task<IActionResult> Reject(int id, [FromBody] RejectCreditDto dto)
        {
            var credit = await _context.Credits.FindAsync(id);
            if (credit == null) return NotFound();
            if (credit.Status != "Pending") return BadRequest("Заявка уже обработана");

            credit.Status = "Rejected";
            credit.RejectReason = string.IsNullOrWhiteSpace(dto.Reason) ? "Отклонено сотрудником" : dto.Reason;
            credit.ApprovedByUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            credit.ApprovedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return Ok(credit);
        }

        // POST: api/Credits/{id}/repay — погашение (partial / interest / full)
        [HttpPost("{id}/repay")]
        public async Task<IActionResult> Repay(int id, [FromBody] RepayCreditDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            var credit = await _context.Credits.FindAsync(id);
            if (credit == null) return NotFound();

            if (role != "Admin" && role != "Employee" && credit.UserId != userId)
                return Forbid();

            if (credit.Status != "Active")
                return BadRequest("Кредит не активен");

            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == dto.AccountId && a.UserId == credit.UserId);
            if (account == null) return BadRequest("Счёт не найден");

            decimal payAmount = dto.Amount;

            if (dto.Mode == "full")
            {
                payAmount = credit.RemainingDebt;
            }
            else if (dto.Mode == "interest")
            {
                // Проценты за текущий месяц (упрощённо: ставка/12 * остаток)
                payAmount = Math.Round(credit.RemainingDebt * (credit.InterestRate / 100 / 12), 2);
            }
            else
            {
                if (payAmount <= 0) return BadRequest("Сумма должна быть больше нуля");
            }

            if (payAmount <= 0) return BadRequest("Нечего погашать");
            if (account.Balance < payAmount) return BadRequest("Недостаточно средств на счёте");

            account.Balance -= payAmount;
            credit.RemainingDebt = Math.Max(0, credit.RemainingDebt - payAmount);

            _context.Transactions.Add(new Transaction
            {
                FromAccountId = account.Id,
                ToAccountId = account.Id,
                Amount = payAmount,
                Date = DateTime.UtcNow,
                Type = dto.Mode == "full" ? $"Досрочное погашение кредита #{credit.Id}" : $"Платёж по кредиту #{credit.Id}"
            });

            if (credit.RemainingDebt <= 0)
                credit.Status = "Closed";

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = credit.Status == "Closed"
                    ? "Кредит полностью погашен"
                    : $"Платёж {payAmount} ₽ принят",
                remainingDebt = credit.RemainingDebt,
                status = credit.Status
            });
        }

        // DELETE: api/Credits/5 — только админ
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCredit(int id)
        {
            var credit = await _context.Credits.FindAsync(id);
            if (credit == null) return NotFound();

            _context.Credits.Remove(credit);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    public class CreditDto
    {
        public decimal Amount { get; set; }
        public decimal InterestRate { get; set; }
        public int TermMonths { get; set; }
    }

    public class ApproveCreditDto 
    {
        public decimal Amount { get; set; }
        public decimal InterestRate { get; set; }
        public int TermMonths { get; set; }
    }

    public class RejectCreditDto
    {
        public string? Reason { get; set; }
    }

    public class RepayCreditDto
    {
        public int AccountId { get; set; }
        public decimal Amount { get; set; }
        public string Mode { get; set; } = "partial"; // partial | interest | full
    }
}