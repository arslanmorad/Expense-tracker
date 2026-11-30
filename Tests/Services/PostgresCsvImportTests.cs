using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using System.Security.Claims;
using Xunit;

public class PostgresCsvImportRollbackTests : PostgresTestBase
{
    private Mock<UserManager<ApplicationUser>> CreateMockUserManager()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var mock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        mock.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(new ApplicationUser
            {
                Id = "user-123",
                Email = "user-123@test.com",
                UserName = "user-123"
            });
        return mock;
    }

    [Fact]
    public async Task ConfirmAsync_InsufficientBalanceMidBatch_RollsBackAll()
    {
        int accountId, categoryId;
        await using (var seed = NewContext())
        {
            var newAccount = new Account
            {
                UserId = "user-123",
                Name = "Checking",
                Type = "Checking",
                Currency = "USD",
                Balance = 100
            };

            var category = new Category { UserId = "user-123", Name = "Food", Icon = "🍔" };
            seed.Accounts.Add(newAccount);
            seed.Categories.Add(category);
            await seed.SaveChangesAsync(TestContext.Current.CancellationToken);
            accountId = newAccount.Id;
            categoryId = category.Id;
        }

        await using var ctx = NewContext();
        var service = new CsvFileUploadService(ctx, CreateMockUserManager().Object);

        var transactions = new List<TransactionPreviewResponse>
        {
            new(DateTime.UtcNow, "Valid expense 1", -40m),
            new(DateTime.UtcNow, "Insufficient balance row", -200m),
            new(DateTime.UtcNow, "Would-be row 3", -10m),
        };

        var request = new ConfirmImportRequest(accountId, categoryId, transactions);
        var result = await service.ConfirmAsync(request, new ClaimsPrincipal());

        await using var verify = NewContext();

        var txCount = await verify.Transactions.CountAsync(TestContext.Current.CancellationToken);
        txCount.Should().Be(2, "rows 1 and 3 are valid; row 2 fails on insufficient balance");

        var reloadedAccount = await verify.Accounts.FindAsync(
            new object?[] { accountId }, TestContext.Current.CancellationToken);
        reloadedAccount!.Balance.Should().Be(50, "100 - 40 (row 1) - 10 (row 3) = 50; row 2 rejected");

    }
}