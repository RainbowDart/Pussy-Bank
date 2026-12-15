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

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Cashback>>> GetCashbacks()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            if (role == "Admin" || role == "Employee")
                return await _context.Cashbacks.ToListAsync();

            return await _context.Cashbacks.Where(c => c.UserId == userId).ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<Cashback>> CreateCashback(Cashback cashback)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            cashback.UserId = userId;
            _context.Cashbacks.Add(cashback);
            await _context.SaveChangesAsync();
            return Ok(cashback);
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
}