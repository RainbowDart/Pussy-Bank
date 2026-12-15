using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PBank.Data;
using PBank.Models;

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

        // GET: api/Accounts - список счетов текущего пользователя
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Account>>> GetAccounts()
        {
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            return await _context.Accounts.Where(a => a.UserId == userId).ToListAsync();
        }

        // POST: api/Accounts - создать счет
        [HttpPost]
        public async Task<ActionResult<Account>> CreateAccount(Account account)
        {
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            account.UserId = userId;
            account.AccountNumber = GenerateAccountNumber();

            _context.Accounts.Add(account);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetAccounts), new { id = account.Id }, account);
        }

        private string GenerateAccountNumber()
        {
            Random rnd = new Random();
            return "40817" + rnd.Next(10000000, 99999999).ToString() + rnd.Next(10000000, 99999999).ToString();
        }
    }
}