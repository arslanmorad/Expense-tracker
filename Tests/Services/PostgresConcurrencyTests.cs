using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

public class PostgresConcurrencyTests : PostgresTestBase
{

    private Mock<UserManager<ApplicationUser>> CreateMockUserManager(string userId = "user-123")
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var mock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        mock.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
            .ReturnsAsync(new ApplicationUser
            {
                Id = userId,
                Email = $"{userId}@test.com",
                UserName = userId
            });
        return mock;
    }
    
    [Fact]
    public async Task ConcurrentUpdates_PostgresEnforcesRowVersion()
    {
        int accountId;
        await using (var context = NewContext())
        {
            var acc = new Account
            {
                UserId = "user-123",
                Name = "Checking",
                Type = "Checking",
                Currency = "USD",
                Balance = 1000
            };
            context.Accounts.Add(acc);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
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
            "Postgres enforces the RowVersion concurrency token");

        await using var verify = NewContext();
        var final = await verify.Accounts.FindAsync(
            new object?[] { accountId }, TestContext.Current.CancellationToken);
        final!.Balance.Should().Be(1100);
    }

    [Fact]
    public async Task ConcurrentTransfers_FromSameAccount_NeverOverdrafts()
    {
        int fromId, to1Id, to2Id;
        await using (var seed = NewContext())
        {
            var from = new Account { UserId = "user-123", Name = "Checking", Type = "Checking", Currency = "USD", Balance = 100 };
            var to1  = new Account { UserId = "user-123", Name = "Savings1", Type = "Savings",  Currency = "USD", Balance = 0 };
            var to2  = new Account { UserId = "user-123", Name = "Savings2", Type = "Savings",  Currency = "USD", Balance = 0 };
            seed.Accounts.AddRange(from, to1, to2);
            await seed.SaveChangesAsync(TestContext.Current.CancellationToken);
            fromId = from.Id; to1Id = to1.Id; to2Id = to2.Id;
        }

        await using var ctxA = NewContext();
        await using var ctxB = NewContext();

        var svcA = new TransferService(CreateMockUserManager().Object, ctxA);
        var svcB = new TransferService(CreateMockUserManager().Object, ctxB);

         var reqB = new CreateTransferRequest(
            FromAccountId: fromId,
            ToAccountId: to2Id,
            Amount: 80,
            Description: "A",
            Date: DateTime.UtcNow
        );
         var reqA = new CreateTransferRequest(
            FromAccountId: fromId,
            ToAccountId: to2Id,
            Amount: 80,
            Description: "B",
            Date: DateTime.UtcNow
        );

        var results = await Task.WhenAll(
            svcA.CreateAsync(reqA, new ClaimsPrincipal()),
            svcB.CreateAsync(reqB, new ClaimsPrincipal()));

        results.Count(r => r.Success).Should().Be(1,
            "only one 80-transfer fits in a 100 balance; the second must fail with concurrency");

        results.Count(r => !r.Success).Should().Be(1);

        await using var verify = NewContext();
        var src = await verify.Accounts.FindAsync(new object?[] { fromId }, TestContext.Current.CancellationToken);
        src!.Balance.Should().Be(20,
            "exactly one transfer should have applied; balance never goes negative");

        var txCount = await verify.Transactions.CountAsync(TestContext.Current.CancellationToken);
        txCount.Should().Be(2,
            "one successful transfer creates 2 entries; the failed one created none");
    }
}
