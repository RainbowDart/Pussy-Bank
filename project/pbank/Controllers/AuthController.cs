using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PBank.Data;
using PBank.Models;
using System.Text.RegularExpressions;

namespace PBank.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly TokenService _tokenService;
        private readonly EmailService _emailService;

        private static readonly Regex EmailRegex = new Regex(
            @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public AuthController(AppDbContext context, TokenService tokenService, EmailService emailService)
        {
            _context = context;
            _tokenService = tokenService;
            _emailService = emailService;
        }

        private static bool IsValidEmail(string email)
        {
            return !string.IsNullOrWhiteSpace(email) && EmailRegex.IsMatch(email);
        }

        [HttpPost("register")]
        public async Task<ActionResult> Register(RegisterDto dto)
        {
            if (!IsValidEmail(dto.Email))
                return BadRequest("Введите корректный email");

            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest("Пользователь с таким email уже существует");

            string code = new Random().Next(100000, 999999).ToString();
            string hash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var pending = await _context.PendingRegistrations
                .FirstOrDefaultAsync(p => p.Email == dto.Email);

            if (pending != null)
            {
                pending.PasswordHash = hash;
                pending.FullName = dto.FullName;
                pending.Code = code;
                pending.ExpiresAt = DateTime.UtcNow.AddMinutes(15);
            }
            else
            {
                _context.PendingRegistrations.Add(new PendingRegistration
                {
                    Email = dto.Email,
                    PasswordHash = hash,
                    FullName = dto.FullName,
                    Code = code,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(15)
                });
            }

            await _context.SaveChangesAsync();
            _ = Task.Run(() => _emailService.SendCode(dto.Email, code));
            return Ok(new { message = "Код подтверждения отправлен на почту (действует 15 минут)" });
        }

        [HttpPost("confirm")]
        public async Task<ActionResult> Confirm(ConfirmDto dto)
        {
            if (!IsValidEmail(dto.Email))
                return BadRequest("Введите корректный email");

            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest("Пользователь с таким email уже существует");

            var pending = await _context.PendingRegistrations
                .FirstOrDefaultAsync(p => p.Email == dto.Email);

            if (pending == null) return BadRequest("Заявка не найдена. Зарегистрируйтесь заново");

            if (pending.ExpiresAt < DateTime.UtcNow)
                return BadRequest("Код истёк. Запросите новый");

            if (pending.Code != dto.Code) return BadRequest("Неверный код");

            var user = new User
            {
                Email = pending.Email,
                PasswordHash = pending.PasswordHash,
                FullName = pending.FullName,
                Role = "User",
                IsEmailConfirmed = true,
                EmailCode = null,
                EmailCodeExpiresAt = null
            };

            _context.Users.Add(user);
            _context.PendingRegistrations.Remove(pending);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Email подтверждён" });
        }

        [HttpPost("resend")]
        public async Task<ActionResult> Resend(ResendDto dto)
        {
            if (!IsValidEmail(dto.Email))
                return BadRequest("Введите корректный email");

            var pending = await _context.PendingRegistrations
                .FirstOrDefaultAsync(p => p.Email == dto.Email);

            if (pending == null) return BadRequest("Заявка не найдена. Зарегистрируйтесь заново");

            string code = new Random().Next(100000, 999999).ToString();
            pending.Code = code;
            pending.ExpiresAt = DateTime.UtcNow.AddMinutes(15);
            await _context.SaveChangesAsync();

            _ = Task.Run(() => _emailService.SendCode(dto.Email, code));
            return Ok(new { message = "Код отправлен повторно (действует 15 минут)" });
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponse>> Login(LoginDto dto)
        {
            if (!IsValidEmail(dto.Email))
                return Unauthorized("Неверный email или пароль");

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