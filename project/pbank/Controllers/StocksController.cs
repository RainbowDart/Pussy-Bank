using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PBank.Data;
using PBank.Models;
using System.Collections.Concurrent;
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

        // Кэш графиков: ticker -> (время получения, точки)
        private static readonly ConcurrentDictionary<string, (DateTime At, object Data)> ChartCache = new();

        // Тикеры, которые Twelve Data не знает (404), чтобы не дёргать их каждый раз
        private static readonly ConcurrentDictionary<string, bool> BadTickers = new();

        public StocksController(AppDbContext context, HttpClient http, IConfiguration config)
        {
            _context = context;
            _http = http;
            _config = config;
        }

        private string? TwelveDataKey => _config["TwelveData:ApiKey"];

        // GET: api/Stocks — котировки Twelve Data (кэш 5 мин)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Stock>>> GetStocks()
        {
            var stocks = await _context.Stocks.ToListAsync();
            var key = TwelveDataKey;

            if (!string.IsNullOrWhiteSpace(key))
            {
                var now = DateTime.UtcNow;
                foreach (var s in stocks)
                {
                    if (s.UpdatedAt > now.AddMinutes(-5))
                        continue;

                    if (BadTickers.ContainsKey(s.Ticker))
                        continue;

                    try
                    {
                        var url = $"https://api.twelvedata.com/quote?symbol={s.Ticker}&apikey={key}";
                        var json = await _http.GetStringAsync(url);
                        using var doc = JsonDocument.Parse(json);
                        var root = doc.RootElement;

                        string? priceStr = null;
                        if (root.TryGetProperty("close", out var closeEl) && closeEl.ValueKind == JsonValueKind.String)
                            priceStr = closeEl.GetString();
                        else if (root.TryGetProperty("price", out var priceEl) && priceEl.ValueKind == JsonValueKind.String)
                            priceStr = priceEl.GetString();

                        if (!string.IsNullOrWhiteSpace(priceStr)
                            && decimal.TryParse(priceStr, System.Globalization.NumberStyles.Any,
                                System.Globalization.CultureInfo.InvariantCulture, out var price)
                            && price > 0)
                        {
                            s.Price = price;
                            s.UpdatedAt = DateTime.UtcNow;
                        }
                        else
                        {
                            Console.WriteLine($"[TWELVEDATA QUOTE] {s.Ticker}: не удалось разобрать цену");
                        }
                    }
                    catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
                    {
                        Console.WriteLine($"[TWELVEDATA QUOTE] {s.Ticker}: 404 — тикер не найден, помечаем");
                        BadTickers[s.Ticker] = true;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[TWELVEDATA QUOTE ERROR] {s.Ticker}: {ex.Message}");
                    }

                    await Task.Delay(250);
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

        // GET: api/Stocks/chart/{ticker} — свечи Twelve Data (interval=1h, 24 точки) + кэш 10 мин
        [HttpGet("chart/{ticker}")]
        public async Task<IActionResult> GetChart(string ticker)
        {
            if (ChartCache.TryGetValue(ticker, out var cached)
                && cached.At > DateTime.UtcNow.AddMinutes(-10))
            {
                return Ok(cached.Data);
            }

            var key = TwelveDataKey;

            if (!string.IsNullOrWhiteSpace(key) && !BadTickers.ContainsKey(ticker))
            {
                try
                {
                    var url = $"https://api.twelvedata.com/time_series?symbol={ticker}&interval=1h&outputsize=24&apikey={key}";
                    var json = await _http.GetStringAsync(url);
                    Console.WriteLine($"[TWELVEDATA CHART] {ticker}: {json.Substring(0, Math.Min(300, json.Length))}");

                    using var doc = JsonDocument.Parse(json);
                    var root = doc.RootElement;

                    if (root.TryGetProperty("status", out var status) && status.GetString() == "ok"
                        && root.TryGetProperty("values", out var values) && values.GetArrayLength() > 1)
                    {
                        var times = new List<long>();
                        var closes = new List<decimal>();

                        foreach (var point in values.EnumerateArray())
                        {
                            if (point.TryGetProperty("datetime", out var dtStr)
                                && DateTime.TryParse(dtStr.GetString(), out var dt)
                                && point.TryGetProperty("close", out var closeStr)
                                && decimal.TryParse(closeStr.GetString(), System.Globalization.NumberStyles.Any,
                                    System.Globalization.CultureInfo.InvariantCulture, out var close))
                            {
                                times.Add(new DateTimeOffset(dt, TimeSpan.Zero).ToUnixTimeSeconds());
                                closes.Add(close);
                            }
                        }

                        var ordered = times.Select((t, i) => new { t, c = closes[i] })
                            .OrderBy(x => x.t).ToList();

                        if (ordered.Count > 1)
                        {
                            var result = new
                            {
                                s = "ok",
                                t = ordered.Select(x => x.t).ToList(),
                                c = ordered.Select(x => x.c).ToList()
                            };
                            ChartCache[ticker] = (DateTime.UtcNow, result);
                            return Ok(result);
                        }
                    }
                    Console.WriteLine($"[TWELVEDATA CHART] {ticker}: status != ok или мало точек -> fallback");
                }
                catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                {
                    Console.WriteLine($"[TWELVEDATA CHART] {ticker}: 429 — лимит запросов, fallback");
                }
                catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    Console.WriteLine($"[TWELVEDATA CHART] {ticker}: 404 — тикер не найден, помечаем");
                    BadTickers[ticker] = true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[TWELVEDATA CHART ERROR] {ticker}: {ex.Message}");
                }
            }
            else
            {
                Console.WriteLine("[TWELVEDATA] ApiKey не задан или тикер помечен как 404 -> fallback");
            }

            var fallback = await BuildFallbackChart(ticker);
            return fallback;
        }

        private async Task<IActionResult> BuildFallbackChart(string ticker)
        {
            var stock = await _context.Stocks.FirstOrDefaultAsync(s => s.Ticker == ticker);
            decimal basePrice = stock?.Price ?? 100;

            var rnd = new Random();
            var timestamps = new List<long>();
            var closes = new List<decimal>();
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            double phase = rnd.NextDouble() * Math.PI * 2;
            for (int i = 23; i >= 0; i--)
            {
                timestamps.Add(now - i * 3600);
                double wave = Math.Sin(phase + (23 - i) * 0.45) * 0.015;
                double noise = (rnd.NextDouble() - 0.5) * 0.004;
                decimal price = Math.Round(basePrice * (decimal)(1 + wave + noise), 2);
                closes.Add(Math.Max(1, price));
            }

            var result = new { s = "ok", t = timestamps, c = closes };
            ChartCache[ticker] = (DateTime.UtcNow, result);
            return Ok(result);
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