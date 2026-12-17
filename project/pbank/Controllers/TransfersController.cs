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
    public class TransfersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TransfersController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> Transfer(TransferDto dto)
        {
            if (dto.Amount <= 0) return BadRequest("Сумма перевода должна быть больше нуля");

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var fromAccount = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == dto.FromAccountId && a.UserId == userId);

            if (fromAccount == null) return BadRequest("Счёт отправителя не найден");

            Account? toAccount = null;

            if (dto.ToAccountId.HasValue && dto.ToAccountId.Value > 0)
            {
                if (dto.FromAccountId == dto.ToAccountId.Value)
                    return BadRequest("Нельзя перевести на тот же счёт");

                toAccount = await _context.Accounts
                    .FirstOrDefaultAsync(a => a.Id == dto.ToAccountId.Value);
            }
            else if (!string.IsNullOrWhiteSpace(dto.ToEmail))
            {
                var targetUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == dto.ToEmail.Trim());

                if (targetUser == null)
                    return BadRequest("Пользователь с таким email не найден");

                toAccount = await _context.Accounts
                    .Where(a => a.UserId == targetUser.Id && a.Currency == fromAccount.Currency)
                    .OrderBy(a => a.Id)
                    .FirstOrDefaultAsync();

                if (toAccount == null)
                    return BadRequest("У получателя нет счёта в той же валюте");
            }
            else if (!string.IsNullOrWhiteSpace(dto.ToName))
            {
                var targetUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.FullName.ToLower() == dto.ToName.Trim().ToLower());

                if (targetUser == null)
                    return BadRequest("Пользователь с таким именем не найден");

                toAccount = await _context.Accounts
                    .Where(a => a.UserId == targetUser.Id && a.Currency == fromAccount.Currency)
                    .OrderBy(a => a.Id)
                    .FirstOrDefaultAsync();

                if (toAccount == null)
                    return BadRequest("У получателя нет счёта в той же валюте");
            }
            else
            {
                return BadRequest("Укажите счёт, email или имя получателя");
            }

            if (toAccount == null) return BadRequest("Счёт получателя не найден");
            if (fromAccount.Balance < dto.Amount) return BadRequest("Недостаточно средств");
            if (fromAccount.Currency != toAccount.Currency) return BadRequest("Разные валюты");

            fromAccount.Balance -= dto.Amount;
            toAccount.Balance += dto.Amount;

            _context.Transactions.Add(new Transaction
            {
                FromAccountId = fromAccount.Id,
                ToAccountId = toAccount.Id,
                Amount = dto.Amount,
                Date = DateTime.UtcNow,
                Type = "Transfer",
                Message = string.IsNullOrWhiteSpace(dto.Message) ? null : dto.Message.Trim()
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = $"Перевод {dto.Amount} {fromAccount.Currency} выполнен успешно",
                fromBalance = fromAccount.Balance,
                toBalance = toAccount.Balance
            });
        }
    }

    public class TransferDto
    {
        public int FromAccountId { get; set; }
        public int? ToAccountId { get; set; }
        public string? ToEmail { get; set; }
        public string? ToName { get; set; }
        public decimal Amount { get; set; }
        public string? Message { get; set; }
    }
}