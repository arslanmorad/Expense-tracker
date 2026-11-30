using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

public class CsvImportConfirmTests : SqliteTestBase
{
    private Mock<UserManager<ApplicationUser>> CreateMockUserManager()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var mock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        return mock;
    }



    

    // =================================================================
    // Duplicate rows skipped on second import
    // =================================================================
    [Fact]
    public async Task CsvImport_DuplicateRows_SkipsDuplicates()
    {
        var mockUserManager = CreateMockUserManager();
        using var context = NewContext();
  
        var user = new ApplicationUser { Id = "user-123", Email = "user-123@example.com", UserName = "user-123"};
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
        .ReturnsAsync(user);

        var account = new Account { UserId = "user-123", Name = "Checking", Type = "Checking", Currency = "USD", Balance = 10000 };
        var category = new Category { UserId = "user-123", Name = "Food", Icon = "🍔" };
        context.Accounts.Add(account);
        context.Categories.Add(category);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = new CsvFileUploadService(context, mockUserManager.Object);

        var transactions = new List<TransactionPreviewResponse>
        {
            new(DateTime.UtcNow, "Grocery", -42.50m),
        };
        var request = new ConfirmImportRequest(account.Id, category.Id, transactions);

        var first = await service.ConfirmAsync(request, new ClaimsPrincipal());
        first.Success.Should().BeTrue();
        first.Data!.ImportedCount.Should().Be(1);
        first.Data.SkippedCount.Should().Be(0);

        var second = await service.ConfirmAsync(request, new ClaimsPrincipal());
        second.Success.Should().BeTrue();
        second.Data!.ImportedCount.Should().Be(0);
        second.Data.SkippedCount.Should().Be(1);
    }

    [Fact]
    public async Task CsvImport_NegativeAmount_HandledCorrectly()
    {
        var mockUserManager = CreateMockUserManager();
        var user = new ApplicationUser { Id = "user-123", Email = "user-123@example.com", UserName = "user-123"};
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
        .ReturnsAsync(user);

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