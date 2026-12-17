using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PBank.Data;
using PBank.Models;

namespace PBank.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly TokenService _tokenService;
        private readonly EmailService _emailService;

        public AuthController(AppDbContext context, TokenService tokenService, EmailService emailService)
        {
            _context = context;
            _tokenService = tokenService;
            _emailService = emailService;
        }

        [HttpPost("register")]
        public async Task<ActionResult> Register(RegisterDto dto)
        {
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest("Пользователь с таким email уже существует");

            string code = new Random().Next(100000, 999999).ToString();

            var user = new User
            {
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                FullName = dto.FullName,
                Role = "User",
                EmailCode = code,
                IsEmailConfirmed = false
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            await _emailService.SendCode(dto.Email, code);

            return Ok(new { message = "Код подтверждения отправлен на почту" });
        }

        [HttpPost("confirm")]
        public async Task<ActionResult> Confirm(ConfirmDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null) return BadRequest("Пользователь не найден");

            if (user.EmailCode != dto.Code) return BadRequest("Неверный код");

            user.IsEmailConfirmed = true;
            user.EmailCode = null;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Email подтверждён" });
        }

        [HttpPost("resend")]
        public async Task<ActionResult> Resend(ResendDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null) return BadRequest("Пользователь не найден");

            if (user.IsEmailConfirmed) return BadRequest("Email уже подтверждён");

            string code = new Random().Next(100000, 999999).ToString();
            user.EmailCode = code;
            await _context.SaveChangesAsync();

            await _emailService.SendCode(dto.Email, code);

            return Ok(new { message = "Код отправлен повторно" });
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponse>> Login(LoginDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null)
                return Unauthorized("Неверный email или пароль");

            bool isPasswordValid = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);
            if (!isPasswordValid)
                return Unauthorized("Неверный email или пароль");

            if (!user.IsEmailConfirmed)
                return Unauthorized("Подтвердите email");

            string token = _tokenService.GenerateToken(user);

            return Ok(new AuthResponse
            {
                Token = token,
                Role = user.Role
            });
        }
    }
}