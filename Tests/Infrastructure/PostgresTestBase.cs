using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

public abstract class PostgresTestBase : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres;
    protected DbContextOptions<AppDbContext> Options { get; private set; } = null!;

    protected PostgresTestBase()
    {
        _postgres = new PostgreSqlBuilder("postgres:15-alpine")
            .WithDatabase("spendwise_test")
            .WithUsername("test")
            .WithPassword("test")
            .Build();
    }

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        Options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        using var ctx = new AppDbContext(Options);
        await ctx.Database.EnsureCreatedAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _postgres.DisposeAsync();
    }

    protected AppDbContext NewContext() => new AppDbContext(Options);
}