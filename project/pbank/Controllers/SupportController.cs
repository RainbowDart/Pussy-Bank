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
    public class SupportController : ControllerBase
    {
        private readonly AppDbContext _context;

        public SupportController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<SupportTicket>>> GetTickets()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            if (role == "Admin" || role == "Employee")
                return await _context.SupportTickets.OrderByDescending(t => t.CreatedAt).ToListAsync();

            return await _context.SupportTickets
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<SupportTicket>> CreateTicket(SupportTicket ticket)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            ticket.UserId = userId;
            ticket.Status = "Open";
            ticket.CreatedAt = DateTime.UtcNow;
            ticket.Reply = null;
            ticket.RepliedAt = null;
            ticket.RepliedByUserId = null;

            _context.SupportTickets.Add(ticket);
            await _context.SaveChangesAsync();
            return Ok(ticket);
        }

        [Authorize(Roles = "Admin,Employee")]
        [HttpPatch("{id}/reply")]
        public async Task<IActionResult> Reply(int id, [FromBody] SupportReplyDto dto)
        {
            var ticket = await _context.SupportTickets.FindAsync(id);
            if (ticket == null) return NotFound();

            if (string.IsNullOrWhiteSpace(dto.Reply))
                return BadRequest("Введите текст ответа");

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            ticket.Reply = dto.Reply.Trim();
            ticket.RepliedAt = DateTime.UtcNow;
            ticket.RepliedByUserId = userId;
            ticket.Status = "Resolved";

            await _context.SaveChangesAsync();
            return Ok(ticket);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTicket(int id)
        {
            var ticket = await _context.SupportTickets.FindAsync(id);
            if (ticket == null) return NotFound();
            _context.SupportTickets.Remove(ticket);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    public class SupportReplyDto
    {
        public string Reply { get; set; } = string.Empty;
    }
}