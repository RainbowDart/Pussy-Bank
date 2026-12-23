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
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public UsersController(AppDbContext context)
        {
            _context = context;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<User>>> GetUsers()
        {
            return await _context.Users.ToListAsync();
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<User>>> Search(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return await _context.Users.ToListAsync();

            var q = query.Trim().ToLower();
            return await _context.Users
                .Where(u => u.FullName.ToLower().Contains(q)
                         || u.Email.ToLower().Contains(q)
                         || u.Id.ToString() == q)
                .ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<User>> GetUser(int id)
        {
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            if (role != "Admin" && userId != id)
                return Forbid();

            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            return user;
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<ActionResult<User>> CreateUser(User user)
        {
            if (string.IsNullOrWhiteSpace(user.Email) || string.IsNullOrWhiteSpace(user.PasswordHash))
                return BadRequest("Email и пароль обязательны");

            if (await _context.Users.AnyAsync(u => u.Email == user.Email))
                return BadRequest("Пользователь с таким email уже существует");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(user.PasswordHash);
            user.IsEmailConfirmed = true;
            user.EmailCode = null;
            user.EmailCodeExpiresAt = null;

            if (string.IsNullOrWhiteSpace(user.Role))
                user.Role = "User";

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, User user)
        {
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            if (role != "Admin" && userId != id)
                return Forbid();

            var existing = await _context.Users.FindAsync(id);
            if (existing == null) return NotFound();

            existing.FullName = user.FullName ?? existing.FullName;
            if (!string.IsNullOrWhiteSpace(user.Email))
                existing.Email = user.Email;

            await _context.SaveChangesAsync();
            return NoContent();
        } 

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpPatch("{id}/role")]
        public async Task<IActionResult> ChangeRole(int id, [FromBody] RoleDto dto)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            if (dto.Role != "User" && dto.Role != "Employee" && dto.Role != "Admin")
                return BadRequest("Недопустимая роль");

            user.Role = dto.Role;
            await _context.SaveChangesAsync();
            return Ok(user);
        }
    }

    public class RoleDto
    {
        public string Role { get; set; } = string.Empty;
    }
}