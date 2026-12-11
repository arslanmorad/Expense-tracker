using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using System.Dynamic;
using YourNamespace.Data.Interceptors;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }


    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<CurrencyRate> CurrencyRates => Set<CurrencyRate>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<SubCategory> SubCategories => Set<SubCategory>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<RecurringRule> RecurringRules => Set<RecurringRule>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Transfer> Transfers => Set<Transfer>();


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Transfer>()
        .HasOne(t => t.FromAccount)
        .WithMany(t => t.FromTransfer)
        .HasForeignKey(t => t.FromAccountId)
        .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Transfer>()
        .HasOne(t => t.ToAccount)
        .WithMany(t => t.ToTransfer)
        .HasForeignKey(t => t.ToAccountId)
        .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Account>()
        .Property(a => a.RowVersion)
        .IsConcurrencyToken()
        .ValueGeneratedNever();

        modelBuilder.Entity<CurrencyRate>().HasData(
new CurrencyRate { Id = 1, FromCurrency = "USD", ToCurrency = "EUR", CurrencySymbol = "€", Rate = 0.9116m, UpdatedAt = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc) },
new CurrencyRate { Id = 2, FromCurrency = "EUR", ToCurrency = "USD", CurrencySymbol = "$", Rate = 1.0970m, UpdatedAt = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc) },
new CurrencyRate { Id = 3, FromCurrency = "USD", ToCurrency = "GBP", CurrencySymbol = "£", Rate = 0.7630m, UpdatedAt = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc) },
new CurrencyRate { Id = 4, FromCurrency = "GBP", ToCurrency = "USD", CurrencySymbol = "$", Rate = 1.3106m, UpdatedAt = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc) },
new CurrencyRate { Id = 5, FromCurrency = "USD", ToCurrency = "RUB", CurrencySymbol = "₽", Rate = 82.0747m, UpdatedAt = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc) },
new CurrencyRate { Id = 6, FromCurrency = "RUB", ToCurrency = "USD", CurrencySymbol = "$", Rate = 0.01218m, UpdatedAt = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc) },
new CurrencyRate { Id = 7, FromCurrency = "USD", ToCurrency = "JOD", CurrencySymbol = "د.أ", Rate = 0.7090m, UpdatedAt = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc) },
new CurrencyRate { Id = 8, FromCurrency = "JOD", ToCurrency = "USD", CurrencySymbol = "$", Rate = 1.4104m, UpdatedAt = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc) },
new CurrencyRate { Id = 9, FromCurrency = "USD", ToCurrency = "SAR", CurrencySymbol = "⃁", Rate = 3.7500m, UpdatedAt = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc) },
new CurrencyRate { Id = 10, FromCurrency = "SAR", ToCurrency = "USD", CurrencySymbol = "$", Rate = 0.2667m, UpdatedAt = new DateTime(2026, 11, 27, 0, 0, 0, DateTimeKind.Utc) }

);
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(new ConcurrencyVersionInterceptor());
        base.OnConfiguring(optionsBuilder);
    }
}