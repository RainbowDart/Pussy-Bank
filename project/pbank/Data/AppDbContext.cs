using Microsoft.EntityFrameworkCore;
using PBank.Models;

namespace PBank.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Card> Cards { get; set; }
        public DbSet<Credit> Credits { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Cashback> Cashbacks { get; set; }
        public DbSet<Stock> Stocks { get; set; }
        public DbSet<BrokerAccount> BrokerAccounts { get; set; }
        public DbSet<SupportTicket> SupportTickets { get; set; }
        public DbSet<CashbackCategory> CashbackCategories { get; set; }
        public DbSet<UserStock> UserStocks { get; set; }
        public DbSet<PendingRegistration> PendingRegistrations { get; set; }

    }
}