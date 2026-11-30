using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

public abstract class SqliteTestBase : IDisposable
{
    protected readonly SqliteConnection Connection;
    protected readonly DbContextOptions<AppDbContext> Options;

    protected SqliteTestBase()
    {
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();

        Options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(Connection)
            .Options;

        using var ctx = new AppDbContext(Options);
        ctx.Database.EnsureCreated();
    }

    protected AppDbContext NewContext() => new AppDbContext(Options);

    public void Dispose() => Connection.Dispose();
}