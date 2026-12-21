using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PBank.Data;
using PBank.Models; 
using System.Security.Claims;
using System.Text.Json;

namespace PBank.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class StocksController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly HttpClient _http;
        private readonly IConfiguration _config;

        public StocksController(AppDbContext context, HttpClient http, IConfiguration config)
        {
            _context = context;
            _http = http;
            _config = config;
        }

        private string? FinnhubKey => _config["Finnhub:ApiKey"];

        // GET: api/Stocks — реальные котировки (или имитация, если ключа нет)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Stock>>> GetStocks()
        {
            var stocks = await _context.Stocks.ToListAsync();
            var key = FinnhubKey;

            if (!string.IsNullOrWhiteSpace(key))
            {
                foreach (var s in stocks)
                {
                    try
                    {
                        var url = $"https://finnhub.io/api/v1/quote?symbol={s.Ticker}&token={key}";
                        var json = await _http.GetStringAsync(url);
                        using var doc = JsonDocument.Parse(json);
                        var root = doc.RootElement;

                        if (root.TryGetProperty("c", out var c) && c.GetDecimal() > 0)
                        {
                            s.Price = c.GetDecimal();
                            s.UpdatedAt = DateTime.UtcNow;
                        }
                    }
                    catch
                    {
                        // fallback ниже
                    }
                }
            }
            else
            {
                var rnd = new Random();
                foreach (var s in stocks)
                {
                    decimal delta = Math.Round(s.Price * ((decimal)rnd.NextDouble() * 0.03m - 0.015m), 2);
                    s.Price = Math.Max(1, s.Price + delta);
                    s.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
            return stocks;
        }

        // GET: api/Stocks/chart/{ticker} — свечи/точки для графика
        [HttpGet("chart/{ticker}")]
        public async Task<IActionResult> GetChart(string ticker)
        {
            var key = FinnhubKey;

            if (!string.IsNullOrWhiteSpace(key))
            {
                try
                {
                    var to = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    var from = to - 24 * 3600;
                    var url = $"https://finnhub.io/api/v1/stock/candle?symbol={ticker}&resolution=60&from={from}&to={to}&token={key}";
                    var json = await _http.GetStringAsync(url);
                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("s", out var status) && status.GetString() == "ok"
                        && root.TryGetProperty("c", out var closes) && closes.GetArrayLength() > 1)
                    {
                        return Content(json, "application/json");
                    }
                    // no_data / ошибка — идём в fallback
                }
                catch
                {
                    // fallback
                }
            }

            return await BuildFallbackChart(ticker);
        }

        private async Task<IActionResult> BuildFallbackChart(string ticker)
        {
            var stock = await _context.Stocks.FirstOrDefaultAsync(s => s.Ticker == ticker);
            decimal basePrice = stock?.Price ?? 100;

            var rnd = new Random();
            var timestamps = new List<long>();
            var closes = new List<decimal>();
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            // Плавная синусоида вокруг текущей цены + небольшой шум, шаг 1 час
            double phase = rnd.NextDouble() * Math.PI * 2;
            for (int i = 23; i >= 0; i--)
            {
                timestamps.Add(now - i * 3600);
                double wave = Math.Sin(phase + (23 - i) * 0.45) * 0.015;
                double noise = (rnd.NextDouble() - 0.5) * 0.004;
                decimal price = Math.Round(basePrice * (decimal)(1 + wave + noise), 2);
                closes.Add(Math.Max(1, price));
            }

            return Ok(new { s = "ok", t = timestamps, c = closes });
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

        [HttpPost("sell")]
        public async Task<IActionResult> SellStock(BuyStockDto dto)
        {
            if (dto.Quantity <= 0) return BadRequest("Количество должно быть больше нуля");

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var stock = await _context.Stocks.FindAsync(dto.StockId);
            if (stock == null) return BadRequest("Акция не найдена");

            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == dto.AccountId && a.UserId == userId);
            if (account == null) return BadRequest("Счёт не найден или не принадлежит вам");

            var holding = await _context.UserStocks
                .FirstOrDefaultAsync(u => u.UserId == userId && u.StockId == stock.Id);

            if (holding == null || holding.Quantity < dto.Quantity)
                return BadRequest("Недостаточно акций для продажи");

            decimal total = stock.Price * dto.Quantity;

            account.Balance += total;
            holding.Quantity -= dto.Quantity;

            if (holding.Quantity == 0)
            {
                _context.UserStocks.Remove(holding);
            }

            _context.Transactions.Add(new Transaction
            {
                FromAccountId = account.Id,
                ToAccountId = account.Id,
                Amount = total,
                Date = DateTime.UtcNow,
                Type = $"Продажа {stock.Ticker} x{dto.Quantity}"
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = $"Продано {dto.Quantity} шт. {stock.Ticker} по {stock.Price} ₽",
                total,
                balance = account.Balance
            });
        }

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