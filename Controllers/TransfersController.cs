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
            if (dto.Amount <= 0)
                return BadRequest("Сумма перевода должна быть больше нуля");

            if (dto.FromAccountId == dto.ToAccountId)
                return BadRequest("Нельзя перевести на тот же счёт");

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var fromAccount = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == dto.FromAccountId && a.UserId == userId);

            if (fromAccount == null)
                return BadRequest("Счёт отправителя не найден");

            var toAccount = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == dto.ToAccountId);

            if (toAccount == null)
                return BadRequest("Счёт получателя не найден");

            if (fromAccount.Balance < dto.Amount)
                return BadRequest("Недостаточно средств на счёте");

            if (fromAccount.Currency != toAccount.Currency)
                return BadRequest("Перевод между разными валютами не поддерживается");

            fromAccount.Balance -= dto.Amount;
            toAccount.Balance += dto.Amount;

            var transaction = new Transaction
            {
                FromAccountId = fromAccount.Id,
                ToAccountId = toAccount.Id,
                Amount = dto.Amount,
                Date = DateTime.UtcNow,
                Type = "Transfer"
            };
            _context.Transactions.Add(transaction);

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
        public int ToAccountId { get; set; }
        public decimal Amount { get; set; }
    }
}