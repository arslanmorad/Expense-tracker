using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

public class BalanceConsistencyTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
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

    [Fact]
    public async Task Balance_AlwaysEqualsSumOfTransactions()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();

        var user = new ApplicationUser
        {
            Id = "user-123",
            Email = "test@example.com",
            UserName = "testTest"
        };

        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
        .ReturnsAsync(user);

        var account = new Account
        {
            UserId = "user-123",
            Name = "Checking",
            Type = "Checking",
            Currency = "USD",
            Balance = 1000
        };

        var category = new Category
        {
            UserId = "user-123",
            Name = "Food",
            Icon = "🍔"
        };

        context.Accounts.Add(account);
        context.Categories.Add(category);
        await context.SaveChangesAsync(_ct);
        
        var service = new TransactionService(mockUserManager.Object, context);

        var requestA = new CreateTransactionRequest(
            AccountId: account.Id,
            Amount: 100m,
            Type: "Income",
            Description: "Income A",
            CategoryId: category.Id,
            Date: DateTime.UtcNow
        );

         var requestB = new CreateTransactionRequest(
            AccountId: account.Id,
            Amount: 30m,
            Type: "Expense",
            Description: "Expense B",
            CategoryId: category.Id,
            Date: DateTime.UtcNow
        );

         var requestC = new CreateTransactionRequest(
            AccountId: account.Id,
            Amount: 50m,
            Type: "Income",
            Description: "Income C",
            CategoryId: category.Id,
            Date: DateTime.UtcNow
        );

         var requestD = new CreateTransactionRequest(
            AccountId: account.Id,
            Amount: 20m,
            Type: "Expense",
            Description: "Expense D",
            CategoryId: category.Id,
            Date: DateTime.UtcNow
        );

        var principal = new ClaimsPrincipal();

        await service.CreateAsync(requestA, principal);
        await service.CreateAsync(requestB, principal);
        await service.CreateAsync(requestC, principal);
        await service.CreateAsync(requestD, principal);


        var response = await context.Accounts.FindAsync(new object?[] { account.Id }, TestContext.Current.CancellationToken);
        response!.Balance.Should().Be(1100m);
    }

    [Fact]
    public async Task Balance_AfterMixOfOperations_StillConsistent()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();

        var user = new ApplicationUser
        {
            Id = "user-123",
            Email = "test@example.com",
            UserName = "testTest"
        };

        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
        .ReturnsAsync(user);

        var account = new Account
        {
            UserId = "user-123",
            Name = "Checking",
            Type = "Checking",
            Currency = "USD",
            Balance = 1000
        };

        var category = new Category
        {
            UserId = "user-123",
            Name = "Food",
            Icon = "🍔"
        };

        context.Accounts.Add(account);
        context.Categories.Add(category);
        await context.SaveChangesAsync(_ct);
        
        var service = new TransactionService(mockUserManager.Object, context);

        var requestA = new CreateTransactionRequest(
            AccountId: account.Id,
            Amount: 100m,
            Type: "Income",
            Description: "Income A",
            CategoryId: category.Id,
            Date: DateTime.UtcNow
        );

         var requestB = new CreateTransactionRequest(
            AccountId: account.Id,
            Amount: 30m,
            Type: "Expense",
            Description: "Expense B",
            CategoryId: category.Id,
            Date: DateTime.UtcNow
        );

        var principal = new ClaimsPrincipal();

       var income = await service.CreateAsync(requestA, principal);
       var expense = await service.CreateAsync(requestB, principal);

        var updateRequest = new UpdateTransactionRequest
        (
            Amount: 350m,
            Type: "Income",
            Description: "Salary",
            CategoryId: category.Id
        );

        await service.UpdateAsync(income.Data!.Id, updateRequest, principal);

        await service.DeleteAsync(expense.Data!.Id, principal);

        var response = await context.Accounts.FindAsync(new object?[] { account.Id }, TestContext.Current.CancellationToken);

        response!.Balance.Should().Be(1350m);
    }

    [Fact]
    public async Task Balance_AfterSoftDelete_RecalculatesCorrectly()
    {
        var context = CreateInMemoryContext();
        var mockUserManager = CreateMockUserManager();

        var user = new ApplicationUser
        {
            Id = "user-123",
            Email = "test@example.com",
            UserName = "testTest"
        };

        mockUserManager.Setup(m => m.GetUserAsync(It.IsAny<ClaimsPrincipal>()))
        .ReturnsAsync(user);

        var account = new Account
        {
            UserId = "user-123",
            Name = "Checking",
            Type = "Checking",
            Currency = "USD",
            Balance = 500
        };

        var category = new Category
        {
            UserId = "user-123",
            Name = "Food",
            Icon = "🍔"
        };

        context.Accounts.Add(account);
        context.Categories.Add(category);
        await context.SaveChangesAsync(_ct);
        
        var service = new TransactionService(mockUserManager.Object, context);

        var requestA = new CreateTransactionRequest(
            AccountId: account.Id,
            Amount: 100m,
            Type: "Income",
            Description: "Income A",
            CategoryId: category.Id,
            Date: DateTime.UtcNow
        );

         var requestB = new CreateTransactionRequest(
            AccountId: account.Id,
            Amount: 40m,
            Type: "Expense",
            Description: "Expense B",
            CategoryId: category.Id,
            Date: DateTime.UtcNow
        );

        var principal = new ClaimsPrincipal();

       var income = await service.CreateAsync(requestA, principal);
       var expense = await service.CreateAsync(requestB, principal);

        await service.DeleteAsync(income.Data!.Id, principal);

        var response1 = await context.Accounts.FindAsync(new object?[] { account.Id }, TestContext.Current.CancellationToken);
        response1!.Balance.Should().Be(460m);

        await service.DeleteAsync(expense.Data!.Id, principal);

        var response2 = await context.Accounts.FindAsync(new object?[] { account.Id }, TestContext.Current.CancellationToken);
        response2!.Balance.Should().Be(500m);
    }
}

