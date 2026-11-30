
/*
using System.Security.Claims;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

public class CsvFileUploadServiceTestst
{
    private AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private Mock<UserManager<ApplicationUser>> CreateMockUserManager()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var mock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        return mock;
    }

    private static IFormFile CreateCsvFile(string content, string fileName = "import.csv")
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName);
    }

    // =================================================================
    // 1. Valid CSV with 2 rows → both parsed successfully
    // =================================================================
    [Fact]
    public async Task CsvImport_ValidFile_ImportsAllRows()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();
        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new CsvFileUploadService(context, mockUserManager.Object);

        var csv = "Date,Description,Amount\n" +
                  "2026-01-15,Grocery,-42.50\n" +
                  "2026-01-16,Salary,1200.00\n";

        var file = CreateCsvFile(csv);
        var result = await service.UploadAsync(file, new ClaimsPrincipal());

        result.Success.Should().BeTrue();
        result.Data!.TotalRows.Should().Be(2);
        result.Data.SuccessCount.Should().Be(2);
        result.Data.ErrorCount.Should().Be(0);
        result.Data.ValidTransactions.Should().HaveCount(2);
    }

    // =================================================================
    // 2. Malformed row (2 columns) → reported in errors, other rows still parse
    // =================================================================
    [Fact]
    public async Task CsvImport_MalformedRow_ReportsErrorWithoutCrashing()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();
        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new CsvFileUploadService(context, mockUserManager.Object);

        var csv = "Date,Description,Amount\n" +
                  "2026-01-15,Grocery,-42.50\n" +
                  "2026-01-16,Broken\n" +                 // ← only 2 cols
                  "2026-01-17,Salary,1200.00\n";

        var file = CreateCsvFile(csv);
        var result = await service.UploadAsync(file, new ClaimsPrincipal());

        result.Success.Should().BeTrue("the file is still processable");
        result.Data!.SuccessCount.Should().Be(2, "two rows parsed correctly");
        result.Data.ErrorCount.Should().Be(1, "one malformed row");
        result.Data.Errors[0].RowNumbers.Should().Be(3, "row 3 in the file");
        result.Data.Errors[0].Errors.Should().Contain("at least 3 columns");
    }


    // =================================================================
    // 4. Empty CSV (just header) → 0 rows, 0 errors
    // =================================================================
    [Fact]
    public async Task CsvImport_EmptyFile_ReturnsEmptyResult()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();
        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new CsvFileUploadService(context, mockUserManager.Object);

        var csv = "Date,Description,Amount\n";   // header only
        var file = CreateCsvFile(csv);
        var result = await service.UploadAsync(file, new ClaimsPrincipal());

        result.Success.Should().BeTrue();
        result.Data!.TotalRows.Should().Be(0);
        result.Data.SuccessCount.Should().Be(0);
        result.Data.ErrorCount.Should().Be(0);
    }

    // =================================================================
    // 5. Row with empty description → error, not crash
    // =================================================================
    [Fact]
    public async Task CsvImport_NullDescription_HandlesGracefully()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();
        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new CsvFileUploadService(context, mockUserManager.Object);

        var csv = "Date,Description,Amount\n" +
                  "2026-01-15,,-42.50\n";   // empty description

        var file = CreateCsvFile(csv);
        var result = await service.UploadAsync(file, new ClaimsPrincipal());

        result.Success.Should().BeTrue();
        result.Data!.SuccessCount.Should().Be(0);
        result.Data.ErrorCount.Should().Be(1);
        result.Data.Errors[0].Errors.Should().Contain("Description");
    }

    // =================================================================
    // 6. Invalid date → error, other rows still parse
    // =================================================================
    [Fact]
    public async Task CsvImport_InvalidDateFormat_SkipsRow()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();
        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new CsvFileUploadService(context, mockUserManager.Object);

        var csv = "Date,Description,Amount\n" +
                  "not-a-date,Grocery,-42.50\n" +
                  "2026-01-16,Salary,1200.00\n";

        var file = CreateCsvFile(csv);
        var result = await service.UploadAsync(file, new ClaimsPrincipal());

        result.Success.Should().BeTrue();
        result.Data!.SuccessCount.Should().Be(1, "one valid row");
        result.Data.ErrorCount.Should().Be(1, "one bad date");
        result.Data.Errors[0].Errors.Should().Contain("Invalid data format");
    }
}





using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

public class CsvImportConfirmTests1 : SqliteTestBase
{
    private Mock<UserManager<ApplicationUser>> CreateMockUserManager()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var mock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        return mock;
    }

    private void SetupUser(Mock<UserManager<ApplicationUser>> mockUserManager, string userId = "user-123")
    {
        var user = new ApplicationUser { Id = userId, Email = $"{userId}@example.com", UserName = userId };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(user);
    }

    // =================================================================
    // Duplicate rows skipped on second import
    // =================================================================
    [Fact]
    public async Task CsvImport_DuplicateRows_SkipsDuplicates()
    {
        var mockUserManager = CreateMockUserManager();
        SetupUser(mockUserManager);

        using var ctx = NewContext();
        var account = new Account { UserId = "user-123", Name = "Checking", Type = "Checking", Currency = "USD", Balance = 10000 };
        var category = new Category { UserId = "user-123", Name = "Food", Icon = "🍔" };
        ctx.Accounts.Add(account);
        ctx.Categories.Add(category);
        await ctx.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = new CsvFileUploadService(ctx, mockUserManager.Object);

        var transactions = new List<TransactionPreviewResponse>
        {
            new(DateTime.UtcNow, "Grocery", -42.50m),
        };
        var request = new ConfirmImportRequest(account.Id, category.Id, transactions);

        // First import → 1 imported
        var first = await service.ConfirmAsync(request, new ClaimsPrincipal());
        first.Success.Should().BeTrue();
        first.Data!.ImportedCount.Should().Be(1);
        first.Data.SkippedCount.Should().Be(0);

        // Second import → 0 imported, 1 skipped
        var second = await service.ConfirmAsync(request, new ClaimsPrincipal());
        second.Success.Should().BeTrue();
        second.Data!.ImportedCount.Should().Be(0);
        second.Data.SkippedCount.Should().Be(1);
    }

    // =================================================================
    // Negative amount → Expense type, balance decreases
    // =================================================================
    [Fact]
    public async Task CsvImport_NegativeAmount_HandledCorrectly1()
    {
        var mockUserManager = CreateMockUserManager();
        SetupUser(mockUserManager);

        using var ctx = NewContext();
        var account = new Account { UserId = "user-123", Name = "Checking", Type = "Checking", Currency = "USD", Balance = 1000 };
        var category = new Category { UserId = "user-123", Name = "Food", Icon = "🍔" };
        ctx.Accounts.Add(account);
        ctx.Categories.Add(category);
        await ctx.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = new CsvFileUploadService(ctx, mockUserManager.Object);

        var transactions = new List<TransactionPreviewResponse>
        {
            new(DateTime.UtcNow, "Grocery", -42.50m),
        };
        var request = new ConfirmImportRequest(account.Id, category.Id, transactions);

        var result = await service.ConfirmAsync(request, new ClaimsPrincipal());

        result.Success.Should().BeTrue();
        result.Data!.ImportedCount.Should().Be(1);

        var saved = await ctx.Transactions.FirstAsync(TestContext.Current.CancellationToken);
        saved.Type.Should().Be("Expense");
        saved.Amount.Should().Be(42.50m);

        var updatedAccount = await ctx.Accounts.FindAsync(new object?[] { account.Id }, TestContext.Current.CancellationToken);
        updatedAccount!.Balance.Should().Be(957.50m);
    }
}
*/