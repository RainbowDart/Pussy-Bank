using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PBank.Data;
using PBank.Models;
using System.Text; 

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddScoped<TokenService>();
builder.Services.AddSingleton<EmailService>();
builder.Services.AddHttpClient();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
        };
    });

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "PBank API", Version = "v1" });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Введите токен (без слова Bearer)"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    var baseCats = db.CashbackCategories.Where(c => c.WeekKey == null).ToList();
    if (baseCats.Count == 0)
    {
        db.CashbackCategories.AddRange(
            new CashbackCategory { Name = "Супермаркеты", Percent = 5 },
            new CashbackCategory { Name = "Фастфуд", Percent = 3 },
            new CashbackCategory { Name = "Всё", Percent = 1 },
            new CashbackCategory { Name = "Транспорт", Percent = 4 },
            new CashbackCategory { Name = "Аптеки", Percent = 3 },
            new CashbackCategory { Name = "Одежда", Percent = 2 },
            new CashbackCategory { Name = "Развлечения", Percent = 2 }
        );
    }

    var seedStocks = new[]
    {
        new Stock { Ticker = "AAPL",  CompanyName = "Apple",     Price = 180 },
        new Stock { Ticker = "MSFT",  CompanyName = "Microsoft", Price = 420 },
        new Stock { Ticker = "GOOGL", CompanyName = "Alphabet",  Price = 165 },
        new Stock { Ticker = "AMZN",  CompanyName = "Amazon",    Price = 185 },
        new Stock { Ticker = "TSLA",  CompanyName = "Tesla",     Price = 250 },
        new Stock { Ticker = "SBER",  CompanyName = "Сбербанк",  Price = 280 },
        new Stock { Ticker = "GAZP",  CompanyName = "Газпром",   Price = 130 }
    };

    foreach (var s in seedStocks)
    {
        if (!db.Stocks.Any(x => x.Ticker == s.Ticker))
        {
            db.Stocks.Add(s);
        }
    }

    db.SaveChanges();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseHttpsRedirection();
}

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();