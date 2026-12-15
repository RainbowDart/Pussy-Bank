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
    public class BrokerAccountsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public BrokerAccountsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<BrokerAccount>>> GetAccounts()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            return await _context.BrokerAccounts.Where(b => b.UserId == userId).ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<BrokerAccount>> CreateAccount(BrokerAccount account)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            account.UserId = userId;
            _context.BrokerAccounts.Add(account);
            await _context.SaveChangesAsync();
            return Ok(account);
        }
    }
}