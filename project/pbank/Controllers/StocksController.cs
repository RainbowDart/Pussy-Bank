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
    public class StocksController : ControllerBase
    {
        private readonly AppDbContext _context;

        public StocksController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/Stocks — список акций + имитация движения цены
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Stock>>> GetStocks()
        {
            var stocks = await _context.Stocks.ToListAsync();
            var rnd = new Random();

            foreach (var s in stocks)
            {
                // Колебание ±1.5% от текущей цены
                decimal delta = Math.Round(s.Price * ((decimal)rnd.NextDouble() * 0.03m - 0.015m), 2);
                s.Price = Math.Max(1, s.Price + delta);
                s.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            return stocks;
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<ActionResult<Stock>> AddStock(Stock stock)
        {
            _context.Stocks.Add(stock);
            await _context.SaveChangesAsync();
            return Ok(stock);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteStock(int id)
        {
            var stock = await _context.Stocks.FindAsync(id);
            if (stock == null) return NotFound();
            _context.Stocks.Remove(stock);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // POST: api/Stocks/buy — купить акцию
        [HttpPost("buy")]
        public async Task<IActionResult> BuyStock(BuyStockDto dto)
        {
            if (dto.Quantity <= 0) return BadRequest("Количество должно быть больше нуля");

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var stock = await _context.Stocks.FindAsync(dto.StockId);
            if (stock == null) return BadRequest("Акция не найдена");

            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == dto.AccountId && a.UserId == userId);
            if (account == null) return BadRequest("Счёт не найден или не принадлежит вам");

            decimal total = stock.Price * dto.Quantity;
            if (account.Balance < total) return BadRequest("Недостаточно средств");

            account.Balance -= total;

            var existing = await _context.UserStocks
                .FirstOrDefaultAsync(u => u.UserId == userId && u.StockId == stock.Id);

            if (existing != null)
            {
                // Пересчёт средней цены покупки
                int newQty = existing.Quantity + dto.Quantity;
                existing.AveragePrice = (existing.AveragePrice * existing.Quantity + total) / newQty;
                existing.Quantity = newQty;
                existing.PurchasedAt = DateTime.UtcNow;
            }
            else
            {
                _context.UserStocks.Add(new UserStock
                {
                    UserId = userId,
                    StockId = stock.Id,
                    Quantity = dto.Quantity,
                    AveragePrice = stock.Price,
                    PurchasedAt = DateTime.UtcNow
                });
            }

            _context.Transactions.Add(new Transaction
            {
                FromAccountId = account.Id,
                ToAccountId = account.Id,
                Amount = total,
                Date = DateTime.UtcNow,
                Type = $"Покупка {stock.Ticker} x{dto.Quantity}"
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = $"Куплено {dto.Quantity} шт. {stock.Ticker} по {stock.Price} ₽",
                total,
                balance = account.Balance
            });
        }

        // GET: api/Stocks/portfolio — портфель пользователя + итог
        [HttpGet("portfolio")]
        public async Task<ActionResult> GetPortfolio()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            var query = _context.UserStocks.Include(u => u.Stock).AsQueryable();
            if (role != "Admin" && role != "Employee")
                query = query.Where(u => u.UserId == userId);

            var items = await query.ToListAsync();

            var result = items.Select(u => new
            {
                u.Id,
                u.StockId,
                ticker = u.Stock?.Ticker,
                companyName = u.Stock?.CompanyName,
                u.Quantity,
                u.AveragePrice,
                currentPrice = u.Stock?.Price ?? 0,
                currentValue = (u.Stock?.Price ?? 0) * u.Quantity,
                profit = (u.Stock?.Price ?? 0) * u.Quantity - u.AveragePrice * u.Quantity
            }).ToList();

            var totalInvested = items.Sum(u => u.AveragePrice * u.Quantity);
            var totalCurrent = items.Sum(u => (u.Stock?.Price ?? 0) * u.Quantity);
            var totalProfit = totalCurrent - totalInvested;

            return Ok(new
            {
                items = result,
                totalInvested,
                totalCurrent,
                totalProfit
            });
        }

        // DELETE: api/Stocks/portfolio/{id} — админ может удалить запись портфеля
        [Authorize(Roles = "Admin")]
        [HttpDelete("portfolio/{id}")]
        public async Task<IActionResult> DeletePortfolioItem(int id)
        {
            var item = await _context.UserStocks.FindAsync(id);
            if (item == null) return NotFound();
            _context.UserStocks.Remove(item);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    public class BuyStockDto
    {
        public int StockId { get; set; }
        public int AccountId { get; set; }
        public int Quantity { get; set; }
    }
}