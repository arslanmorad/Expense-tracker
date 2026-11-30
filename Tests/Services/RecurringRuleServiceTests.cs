using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

public class RecurringRuleTests : SqliteTestBase
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private Mock<UserManager<ApplicationUser>> CreateMockUserManager()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var mock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        return mock;
    }

    private IServiceScopeFactory BuildScopeFactory()
    {
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(Connection));
        return services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
    }

    private async Task<(AppDbContext context, int accountId, int categoryId)> SeedAccount(CancellationToken ct)
    {
        var context = NewContext();
        var account = new Account { UserId = "user-123", Name = "Checking", Type = "Checking", Currency = "USD", Balance = 10000 };
        var category = new Category { UserId = "user-123", Name = "Rent", Icon = "🏠" };
        context.Accounts.Add(account);
        context.Categories.Add(category);
        await context.SaveChangesAsync(ct);
        return (context, account.Id, category.Id);
    }

    [Fact]
    public async Task RecurringRule_DueToday_CreatesTransaction()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);

        context.RecurringRules.Add(new RecurringRule
        {
            UserId = "user-123",
            AccountId = accountId,
            CategoryId = categoryId,
            Amount = 100m,
            Type = "Income",
            Frequency = "Monthly",
            NextRunDate = DateTime.UtcNow.Date,
            IsActive = true,
            IsDeleted = false
        });

        await context.SaveChangesAsync(_ct);

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        var txns = await verify.Transactions.ToListAsync(_ct);
        txns.Should().HaveCount(1);
        txns[0].AccountId.Should().Be(accountId);
    }

    [Fact]
    public async Task RecurringRule_NotDue_DoesNotCreateTransaction()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);

        context.RecurringRules.Add(new RecurringRule
        {
            UserId = "user-123",
            AccountId = accountId,
            CategoryId = categoryId,
            Amount = 100m,
            Type = "Income",
            Frequency = "Monthly",
            NextRunDate = DateTime.UtcNow.Date.AddDays(1),
            IsActive = true,
            IsDeleted = false
        });
        await context.SaveChangesAsync(_ct);

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        (await verify.Transactions.CountAsync(_ct)).Should().Be(0);
    }

    [Fact]
    public async Task RecurringRule_Weekly_NextRunDateAdvances()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);
        var original = DateTime.UtcNow.Date;
        int ruleId;

        var rule = new RecurringRule
        {
            UserId = "user-123",
            AccountId = accountId,
            CategoryId = categoryId,
            Amount = 100m,
            Type = "Income",
            Frequency = "Weekly",
            NextRunDate = original,
            IsActive = true,
            IsDeleted = false
        };
        context.RecurringRules.Add(rule);
        await context.SaveChangesAsync(_ct);
        ruleId = rule.Id;

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        var updated = await verify.RecurringRules.FindAsync(new object?[] { ruleId }, _ct);
        updated!.NextRunDate.Date.Should().Be(original.AddDays(7));
    }

    [Fact]
    public async Task RecurringRule_Inactive_DoesNothing()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);

        context.RecurringRules.Add(new RecurringRule
        {
            UserId = "user-123",
            AccountId = accountId,
            CategoryId = categoryId,
            Amount = 100m,
            Type = "Income",
            Frequency = "Monthly",
            NextRunDate = DateTime.UtcNow.Date,
            IsActive = false,
            IsDeleted = false
        });
        await context.SaveChangesAsync(_ct);

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        (await verify.Transactions.CountAsync(_ct)).Should().Be(0);
    }

    [Fact]
    public async Task RecurringRule_MultipleRules_AllProcessed()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);

        context.RecurringRules.AddRange(
            new RecurringRule { UserId = "user-123", AccountId = accountId, CategoryId = categoryId, Amount = 100m, Type = "Income", Frequency = "Monthly", NextRunDate = DateTime.UtcNow.Date, IsActive = true, IsDeleted = false },
            new RecurringRule { UserId = "user-123", AccountId = accountId, CategoryId = categoryId, Amount = 200m, Type = "Income", Frequency = "Monthly", NextRunDate = DateTime.UtcNow.Date, IsActive = true, IsDeleted = false });
        await context.SaveChangesAsync(_ct);

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        (await verify.Transactions.CountAsync(_ct)).Should().Be(2);
    }

    [Fact]
    public async Task RecurringRule_IncomeRule_CreatesIncomeTransaction()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);

        context.RecurringRules.Add(new RecurringRule
        {
            UserId = "user-123",
            AccountId = accountId,
            CategoryId = categoryId,
            Amount = 3000m,
            Type = "Income",
            Frequency = "Monthly",
            NextRunDate = DateTime.UtcNow.Date,
            IsActive = true,
            IsDeleted = false
        });
        await context.SaveChangesAsync(_ct);

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        var txn = await verify.Transactions.FirstAsync(_ct);

        txn.Type.Should().Be("Income", "positive amount = income");
        txn.Amount.Should().Be(3000m, "amount stored positive; Type indicates direction");
    }

    [Fact]
    public async Task RecurringRule_CreatesTransactionWithUserId()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);

        context.RecurringRules.Add(new RecurringRule
        {
            UserId = "user-123",
            AccountId = accountId,
            CategoryId = categoryId,
            Amount = 100m,
            Type = "Income",
            Frequency = "Monthly",
            NextRunDate = DateTime.UtcNow.Date,
            IsActive = true,
            IsDeleted = false
        });
        await context.SaveChangesAsync(_ct);

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        var txn = await verify.Transactions.FirstAsync(_ct);
        txn.UserId.Should().Be("user-123", "transaction must be owned by the rule's user");
    }

    [Fact]
    public async Task RecurringRule_CreatesTransaction_UpdatesAccountBalance()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);

        context.RecurringRules.Add(new RecurringRule
        {
            UserId = "user-123",
            AccountId = accountId,
            CategoryId = categoryId,
            Amount = 100m,
            Type = "Expense",
            Frequency = "Monthly",
            NextRunDate = DateTime.UtcNow.Date,
            IsActive = true,
            IsDeleted = false
        });
        await context.SaveChangesAsync(_ct);

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        var updated = await verify.Accounts.FindAsync(new object?[] { accountId }, _ct);
        updated!.Balance.Should().Be(9900m, "expense of 100 should reduce balance");
    }

    [Fact]
    public async Task RecurringRule_Monthly_NextRunDateAdvancesByOneMonth()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);
        var original = DateTime.UtcNow.Date;
        int ruleId;

        var rule = new RecurringRule
        {
            UserId = "user-123",
            AccountId = accountId,
            CategoryId = categoryId,
            Amount = 100m,
            Type = "Income",
            Frequency = "Monthly",
            NextRunDate = original,
            IsActive = true,
            IsDeleted = false
        };
        context.RecurringRules.Add(rule);
        await context.SaveChangesAsync(_ct);
        ruleId = rule.Id;

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        var updated = await verify.RecurringRules.FindAsync(new object?[] { ruleId }, _ct);
        updated!.NextRunDate.Date.Should().Be(original.AddMonths(1),
            "Monthly should advance by 1 month, not 30");
    }

    [Fact]
    public async Task CreateRecurringRule_ValidType_Succeeds()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);
        var mockUserManager = CreateMockUserManager();
        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new RecurringRulesService(mockUserManager.Object, context);

        var result = await service.CreateAsync(
            new CreateRecurringRuleRequest(
                AccountId: accountId,
                Amount: 1000m,
                Type: "Expense",
                CategoryId: categoryId,
                Frequency: "Monthly",
                NextRunDate: DateTime.UtcNow.Date),
            new ClaimsPrincipal());

        result.Success.Should().BeTrue();
        result.Data!.Type.Should().Be("Expense");
        result.Data.Amount.Should().Be(1000m);
    }

    [Fact]
    public async Task CreateRecurringRule_InvalidType_Rejects()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);
        var mockUserManager = CreateMockUserManager();
        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new RecurringRulesService(mockUserManager.Object, context);

        var result = await service.CreateAsync(
            new CreateRecurringRuleRequest(
                AccountId: accountId,
                Amount: 1000m,
                Type: "Refund",
                CategoryId: categoryId,
                Frequency: "Monthly",
                NextRunDate: DateTime.UtcNow.Date),
            new ClaimsPrincipal());

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().ContainAny("Income", "Expense");
    }

    [Fact]
    public async Task CreateRecurringRule_NegativeAmount_Rejects()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);
        var mockUserManager = CreateMockUserManager();
        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new RecurringRulesService(mockUserManager.Object, context);

        var result = await service.CreateAsync(
            new CreateRecurringRuleRequest(
                AccountId: accountId,
                Amount: -1000m,
                Type: "Expense",
                CategoryId: categoryId,
                Frequency: "Monthly",
                NextRunDate: DateTime.UtcNow.Date),
            new ClaimsPrincipal());

        result.Success.Should().BeFalse("Amount must be positive; Type indicates direction");
    }

    [Fact]
    public async Task RecurringRule_DeletedAccount_DoesNotCreateTransaction()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);

        var account = await context.Accounts.FindAsync(new object?[] { accountId }, _ct);
        account!.IsDeleted = true;
        context.RecurringRules.Add(new RecurringRule
        {
            UserId = "user-123",
            AccountId = accountId,
            CategoryId = categoryId,
            Amount = 100m,
            Type = "Expense",
            Frequency = "Monthly",
            NextRunDate = DateTime.UtcNow.Date,
            IsActive = true,
            IsDeleted = false
        });
        await context.SaveChangesAsync(_ct);


        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        (await verify.Transactions.CountAsync(_ct)).Should().Be(0,
            "rule pointing at a deleted account should be skipped");
    }

    [Fact]
    public async Task RecurringRule_BiWeekly_NextRunDateAdvancesBy14Days()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);
        var original = DateTime.UtcNow.Date;
        int ruleId;

        var rule = new RecurringRule
        {
            UserId = "user-123",
            AccountId = accountId,
            CategoryId = categoryId,
            Amount = 100m,
            Type = "Expense",
            Frequency = "Bi-Weekly",
            NextRunDate = original,
            IsActive = true,
            IsDeleted = false
        };
        context.RecurringRules.Add(rule);
        await context.SaveChangesAsync(_ct);
        ruleId = rule.Id;

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        var updated = await verify.RecurringRules.FindAsync(new object?[] { ruleId }, _ct);
        updated!.NextRunDate.Date.Should().Be(original.AddDays(14));
    }

    [Fact]
    public async Task RecurringRule_Daily_NextRunDateAdvancesBy1Day()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);
        var original = DateTime.UtcNow.Date;
        int ruleId;

        var rule = new RecurringRule
        {
            UserId = "user-123",
            AccountId = accountId,
            CategoryId = categoryId,
            Amount = 100m,
            Type = "Expense",
            Frequency = "Daily",
            NextRunDate = original,
            IsActive = true,
            IsDeleted = false
        };
        context.RecurringRules.Add(rule);
        await context.SaveChangesAsync(_ct);
        ruleId = rule.Id;

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        var updated = await verify.RecurringRules.FindAsync(new object?[] { ruleId }, _ct);
        updated!.NextRunDate.Date.Should().Be(original.AddDays(1));
    }

    [Fact]
    public async Task RecurringRule_Yearly_NextRunDateAdvancesBy1Year()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);
        var original = DateTime.UtcNow.Date;
        int ruleId;

        var rule = new RecurringRule
        {
            UserId = "user-123",
            AccountId = accountId,
            CategoryId = categoryId,
            Amount = 100m,
            Type = "Expense",
            Frequency = "Yearly",
            NextRunDate = original,
            IsActive = true,
            IsDeleted = false
        };
        context.RecurringRules.Add(rule);
        await context.SaveChangesAsync(_ct);
        ruleId = rule.Id;

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        var updated = await verify.RecurringRules.FindAsync(new object?[] { ruleId }, _ct);
        updated!.NextRunDate.Date.Should().Be(original.AddYears(1));
    }

    [Fact]
    public async Task RecurringRule_UnknownFrequency_DoesNotAdvance()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);
        var original = DateTime.UtcNow.Date;
        int ruleId;

            var rule = new RecurringRule
            {
                UserId = "user-123",
                AccountId = accountId,
                CategoryId = categoryId,
                Amount = 100m,
                Type = "Expense",
                Frequency = "Fortnightly",
                NextRunDate = original,
                IsActive = true,
                IsDeleted = false
            };
            context.RecurringRules.Add(rule);
            await context.SaveChangesAsync(_ct);
            ruleId = rule.Id;

        var service = new RecurringRuleService(BuildScopeFactory());
        await service.ProcessAsync(_ct);

        using var verify = NewContext();
        var updated = await verify.RecurringRules.FindAsync(new object?[] { ruleId }, _ct);
        updated!.NextRunDate.Date.Should().Be(original, "unknown frequency should not advance");
    }

    [Fact]
    public async Task CreateRecurringRule_DoesNotChangeAccountBalance()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);   // balance 10000
        var mockUserManager = CreateMockUserManager();
        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        var service = new RecurringRulesService(mockUserManager.Object, context);

        await service.CreateAsync(
            new CreateRecurringRuleRequest(
                AccountId: accountId,
                Amount: 1000m,
                Type: "Expense",
                CategoryId: categoryId,
                Frequency: "Monthly",
                NextRunDate: DateTime.UtcNow.Date),
            new ClaimsPrincipal());

        var account = await context.Accounts.FindAsync(new object?[] { accountId }, _ct);
        account!.Balance.Should().Be(10000m,
            "creating a rule is a schedule, not a payment — balance should not change");
    }

    [Fact]
    public async Task UpdateRecurringRule_OtherUsersRule_ReturnsFailure()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);  // account belongs to "user-123"
        int ruleId;

            var rule = new RecurringRule
            {
                UserId = "user-123",
                AccountId = accountId,
                CategoryId = categoryId,
                Amount = 100m,
                Type = "Expense",
                Frequency = "Monthly",
                NextRunDate = DateTime.UtcNow.Date,
                IsActive = true,
                IsDeleted = false
            };
            context.RecurringRules.Add(rule);
            await context.SaveChangesAsync(_ct);
            ruleId = rule.Id;

        var mockUserManager = CreateMockUserManager();
        var otherUser = new ApplicationUser { Id = "user-999", Email = "other@example.com", UserName = "other" };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(otherUser);

        using var context2 = NewContext();
        var service = new RecurringRulesService(mockUserManager.Object, context2);

        var result = await service.UpdateAsync(ruleId,
            new UpdateRecurringRuleRequest(
                AccountId: accountId, Amount: 500m, Type: "Expense",
                CategoryId: categoryId, Frequency: "Weekly",
                NextRunDate: DateTime.UtcNow.Date),
            new ClaimsPrincipal());

        result.Success.Should().BeFalse("you should not be able to update another user's rule");
    }

    [Fact]
    public async Task DeleteRecurringRule_OtherUsersRule_ReturnsFailure()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);
        int ruleId;

            var rule = new RecurringRule
            {
                UserId = "user-123",
                AccountId = accountId,
                CategoryId = categoryId,
                Amount = 100m,
                Type = "Expense",
                Frequency = "Monthly",
                NextRunDate = DateTime.UtcNow.Date,
                IsActive = true,
                IsDeleted = false
            };
            context.RecurringRules.Add(rule);
            await context.SaveChangesAsync(_ct);
            ruleId = rule.Id;
        

        var mockUserManager = CreateMockUserManager();
        var otherUser = new ApplicationUser { Id = "user-999", Email = "other@example.com", UserName = "other" };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(otherUser);

        using var context2 = NewContext();
        var service = new RecurringRulesService(mockUserManager.Object, context2);

        var result = await service.DeleteAsync(ruleId, new ClaimsPrincipal());

        result.Success.Should().BeFalse("you should not be able to delete another user's rule");
    }

    [Fact]
    public async Task UpdateRecurringRule_InvalidType_ReturnsFailure()
    {
        var (context, accountId, categoryId) = await SeedAccount(_ct);
        int ruleId;

            var rule = new RecurringRule
            {
                UserId = "user-123",
                AccountId = accountId,
                CategoryId = categoryId,
                Amount = 100m,
                Type = "Expense",
                Frequency = "Monthly",
                NextRunDate = DateTime.UtcNow.Date,
                IsActive = true,
                IsDeleted = false
            };
            context.RecurringRules.Add(rule);
            await context.SaveChangesAsync(_ct);
            ruleId = rule.Id;
        

        var mockUserManager = CreateMockUserManager();
        var user = new ApplicationUser { Id = "user-123", Email = "test@example.com", UserName = "testTest" };
        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(user);

        using var context2 = NewContext();
        var service = new RecurringRulesService(mockUserManager.Object, context2);

        var result = await service.UpdateAsync(ruleId,
            new UpdateRecurringRuleRequest(
                AccountId: accountId, Amount: 100m, Type: "Refund", 
                CategoryId: categoryId, Frequency: "Weekly",
                NextRunDate: DateTime.UtcNow.Date),
            new ClaimsPrincipal());

        result.Success.Should().BeFalse("Type must be Income or Expense");
    }
}