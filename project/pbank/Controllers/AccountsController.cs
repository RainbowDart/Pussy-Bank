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
    public class AccountsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AccountsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Accounts — админ/сотрудник видят всё, юзер — только своё
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Account>>> GetAccounts()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            if (role == "Admin" || role == "Employee")
                return await _context.Accounts.ToListAsync();

            return await _context.Accounts.Where(a => a.UserId == userId).ToListAsync();
        }

        // POST: api/Accounts — любой авторизованный; баланс 0 (или как у админа)
        [HttpPost]
        public async Task<ActionResult<Account>> CreateAccount(Account account)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            var allowedCurrencies = new[] { "RUB", "USD", "EUR" };
            if (!allowedCurrencies.Contains(account.Currency))
                return BadRequest("Недопустимая валюта");

            var allowedTypes = new[] { "Debit", "Credit", "Broker" };
            if (!allowedTypes.Contains(account.Type))
                return BadRequest("Недопустимый тип счёта");

            account.UserId = userId;
            account.AccountNumber = GenerateUniqueAccountNumber();

            if (role != "Admin")
                account.Balance = 0;
            if (account.Balance < 0)
                return BadRequest("Баланс не может быть отрицательным");

            _context.Accounts.Add(account);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetAccounts), new { id = account.Id }, account);
        }
         
        // DELETE: api/Accounts/5 — только админ
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAccount(int id)
        {
            var account = await _context.Accounts.FindAsync(id);
            if (account == null) return NotFound();

            _context.Accounts.Remove(account);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private string GenerateUniqueAccountNumber()
        {
            Random rnd = new Random();
            for (int attempt = 0; attempt < 20; attempt++)
            {
                string num = "40817" + rnd.Next(10000000, 99999999).ToString() + rnd.Next(10000000, 99999999).ToString();
                if (!_context.Accounts.Any(a => a.AccountNumber == num))
                    return num;
            }
            return "40817" + DateTime.UtcNow.Ticks.ToString().PadLeft(16, '0').Substring(0, 16);
        }
    }
}