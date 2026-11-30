using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

public class ConcurrencyTests : SqliteTestBase
{
    private Mock<UserManager<ApplicationUser>> CreateMockUserManager(string userId = "user-123")
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var mock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        mock.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(new ApplicationUser { Id = userId, Email = $"{userId}@test.com", UserName = userId });

        return mock;
    }


    [Fact]
    public async Task ConcurrentTransfers_NeverOverdraft()
    {
        var userId = "user-123";
        int fromId, to1Id, to2Id;

        await using (var seed = NewContext())
        {
            var from = new Account { UserId = userId, Name = "Checking", Type = "Checking", Currency = "USD", Balance = 100 };
            var to1  = new Account { UserId = userId, Name = "Savings1", Type = "Savings",  Currency = "USD", Balance = 0 };
            var to2  = new Account { UserId = userId, Name = "Savings2", Type = "Savings",  Currency = "USD", Balance = 0 };
            seed.Accounts.AddRange(from, to1, to2);
            await seed.SaveChangesAsync(TestContext.Current.CancellationToken);
            fromId = from.Id; to1Id = to1.Id; to2Id = to2.Id;
        }

        await using var ctxA = NewContext();
        await using var ctxB = NewContext();

        var svcA = new TransferService(CreateMockUserManager(userId).Object, ctxA);
        var svcB = new TransferService(CreateMockUserManager(userId).Object, ctxB);

        var reqA = new CreateTransferRequest(
            FromAccountId: fromId,
            ToAccountId: to1Id,
            Amount: 80,
            Description: "A",
            Date: DateTime.UtcNow);

        var reqB = new CreateTransferRequest(
            FromAccountId: fromId,
            ToAccountId: to2Id,
            Amount: 80,
            Description: "B",
            Date: DateTime.UtcNow);

        var results = await Task.WhenAll(
            svcA.CreateAsync(reqA, new ClaimsPrincipal()),
            svcB.CreateAsync(reqB, new ClaimsPrincipal()));

        results.Count(r => r.Success).Should().Be(1, "only one transfer fits in the balance");
        results.Count(r => !r.Success).Should().Be(1);

        await using var verify = NewContext();
        var src = await verify.Accounts.FindAsync(new object?[] { fromId }, TestContext.Current.CancellationToken);
        src!.Balance.Should().Be(20, "exactly one 80-transfer should have applied");

        var txCount = await verify.Transactions.CountAsync(TestContext.Current.CancellationToken);
        txCount.Should().Be(2, "one successful transfer = 2 linked transactions; the failure created none");
    }

    [Fact]
    public async Task ConcurrentUpdates_RowVersionConflict_ReturnsError()
    {
        var userId = "user-123";
        int accountId;

        await using (var seed = NewContext())
        {
            var acc = new Account { UserId = userId, Name = "Checking", Type = "Checking", Currency = "USD", Balance = 1000 };
            seed.Accounts.Add(acc);
            await seed.SaveChangesAsync(TestContext.Current.CancellationToken);
            accountId = acc.Id;
        }

        await using var ctxA = NewContext();
        await using var ctxB = NewContext();

        var a = await ctxA.Accounts.FirstAsync(x => x.Id == accountId, TestContext.Current.CancellationToken);
        var b = await ctxB.Accounts.FirstAsync(x => x.Id == accountId, TestContext.Current.CancellationToken);

        a.Balance += 100;
        b.Balance += 200;

        await ctxA.SaveChangesAsync(TestContext.Current.CancellationToken);

        var act = async () => await ctxB.SaveChangesAsync(TestContext.Current.CancellationToken);
        await act.Should().ThrowAsync<DbUpdateConcurrencyException>(
            "the second context is writing a stale Version");

        await using var verify = NewContext();
        var final = await verify.Accounts.FindAsync(new object?[] { accountId }, TestContext.Current.CancellationToken);
        final!.Balance.Should().Be(1100);
    }

    [Fact]
    public async Task ConcurrentTransactionAndTransfer_BalanceConsistent()
    {
        var userId = "user-123";
        int accId, otherId, categoryId;

        await using (var seed = NewContext())
        {
            var a = new Account { UserId = userId, Name = "Checking", Type = "Checking", Currency = "USD", Balance = 500 };
            var b = new Account { UserId = userId, Name = "Savings",  Type = "Savings",  Currency = "USD", Balance = 0 };
            var cat = new Category { UserId = userId, Name = "Food", Icon = "🍔" };
            seed.Accounts.AddRange(a, b);
            seed.Categories.Add(cat);
            await seed.SaveChangesAsync(TestContext.Current.CancellationToken);
            accId = a.Id; otherId = b.Id; categoryId = cat.Id;
        }

        await using var ctxT = NewContext();
        await using var ctxX = NewContext();

        var txSvc  = new TransactionService(CreateMockUserManager(userId).Object, ctxT);
        var trfSvc = new TransferService(CreateMockUserManager(userId).Object, ctxX);

        var expenseReq = new CreateTransactionRequest(
            AccountId: accId,
            Amount: 100,
            Type: "Expense",
            Description: "Concurrent expense",
            CategoryId: categoryId,
            Date: DateTime.UtcNow);

        var transferReq = new CreateTransferRequest(
            FromAccountId: accId,
            ToAccountId: otherId,
            Amount: 150,
            Description: "Concurrent transfer",
            Date: DateTime.UtcNow);

        var expenseTask  = txSvc.CreateAsync(expenseReq, new ClaimsPrincipal());
        var transferTask = trfSvc.CreateAsync(transferReq, new ClaimsPrincipal());

        await Task.WhenAll(expenseTask, transferTask);

        var expenseResult  = await expenseTask;
        var transferResult = await transferTask;

        await using var verify = NewContext();
        var acc = await verify.Accounts.FindAsync(new object?[] { accId }, TestContext.Current.CancellationToken);

        decimal appliedExpense  = expenseResult.Success ? 100m : 0m;
        decimal appliedTransfer = transferResult.Success ? 150m : 0m;

        acc!.Balance.Should().Be(500m - appliedExpense - appliedTransfer);

        var appliedCount = (expenseResult.Success ? 1 : 0) + (transferResult.Success ? 1 : 0);
        appliedCount.Should().BeGreaterThanOrEqualTo(1, "at least one should land with this balance");
    }
}