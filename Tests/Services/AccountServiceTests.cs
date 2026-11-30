using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;
using Xunit;

public class AccountServiceTests
{
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private AppDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_ReturnsSuccess()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request = new CreateAccRequest("Checking", "Checking", "$");

        var result = await service.CreateAsync("user-123", request);

        result.Success.Should().BeTrue();
        result.Data!.Name.Should().Be("Checking");
        result.Data!.Type.Should().Be("Checking");
        result.Data!.Currency.Should().Be("$");
        result.Data!.Balance.Should().Be(0);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_SavesToDatabase()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request = new CreateAccRequest("Checking", "Checking", "$");

        await service.CreateAsync("user-123", request);

        var saved = await context.Accounts.FirstOrDefaultAsync(_ct);

        saved.Should().NotBeNull();
        saved.Name.Should().Be("Checking");
        saved.Type.Should().Be("Checking");
        saved.Currency.Should().Be("$");
        saved.Balance.Should().Be(0);
        saved.UserId.Should().Be("user-123");
        saved.IsDeleted.Should().BeFalse();

    }

    [Fact]
    public async Task CreateAsync_ValidRequest_CreatesAuditLog()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request = new CreateAccRequest("Checking", "Checking", "$");

        await service.CreateAsync("user-123", request);

        var auditAccount = await context.AuditLogs.FirstOrDefaultAsync(_ct);

        auditAccount.Should().NotBeNull();
        auditAccount.EntityType.Should().Be("Accounts");
        auditAccount.Action.Should().Be("Created");
        auditAccount.OldValue.Should().Be("N/A");
        auditAccount.NewValue.Should().Contain("Checking");
    }

    [Fact]
    public async Task CreateAsync_EmptyUserId_ReturnsFailure()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request = new CreateAccRequest("Checking", "Checking", "$");

        var result = await service.CreateAsync("", request);

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().NotBeNullOrEmpty();
        result.Data.Should().BeNull();

    }

    [Fact]
    public async Task CreateAsync_EmptyName_ReturnsFailure()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request = new CreateAccRequest("", "Checking", "$");

        var result = await service.CreateAsync("user-123", request);

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().NotBeNullOrEmpty();
        result.Data.Should().BeNull();

    }

    [Fact]
    public async Task GetAllAsync_ValidRequest_ReturnsSuccess()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request1 = new CreateAccRequest("A", "Checking", "$");
        var request2 = new CreateAccRequest("B", "Savings", "$");
        var request3 = new CreateAccRequest("C", "Checking", "$");

        await service.CreateAsync("user-123", request1);
        await service.CreateAsync("user-123", request2);
        await service.CreateAsync("user-999", request3);

        var result = await service.GetAllAsync("user-123");

        result.Success.Should().BeTrue();
        result.Data.Should().HaveCount(2);
        result.Data.Should().OnlyContain(a => a.UserId == "user-123");

    }

    [Fact]
    public async Task GetAllAsync_EmptyUserId_ReturnsFailure()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request1 = new CreateAccRequest("A", "Checking", "$");
        var request2 = new CreateAccRequest("B", "Savings", "$");
        var request3 = new CreateAccRequest("C", "Checking", "$");

        await service.CreateAsync("user-123", request1);
        await service.CreateAsync("user-123", request2);
        await service.CreateAsync("user-999", request3);

        var result = await service.GetAllAsync("");

        result.Success.Should().BeFalse();

    }

    [Fact]
    public async Task GetAllAsync_EmptyList_ReturnsFailure()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var result = await service.GetAllAsync("user-123");

        result.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data.Should().BeEmpty();

    }

    [Fact]
    public async Task GetAllAsync_ExcludesSoftDeletedAccounts()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request1 = new CreateAccRequest("A", "Checking", "$");
        var request2 = new CreateAccRequest("B", "Savings", "$");

        var createdAcc1 = await service.CreateAsync("user-123", request1);
        var createdAcc2 = await service.CreateAsync("user-123", request2);

        await service.DeleteAsync("user-123", createdAcc1!.Data!.Id);

        var result = await service.GetAllAsync("user-123");

        result.Data.Should().HaveCount(1);
        result.Data.First().Name.Should().Be("B");

    }

    [Fact]
    public async Task GetAllAsync_ReturnsNewestFirst()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request1 = new CreateAccRequest("A", "Checking", "$");
        var request2 = new CreateAccRequest("B", "Savings", "$");

        var createdAcc1 = await service.CreateAsync("user-123", request1);
        await Task.Delay(100, _ct);

        var createdAcc2 = await service.CreateAsync("user-123", request2);

        var result = await service.GetAllAsync("user-123");

        result.Data.Should().HaveCount(2);
        result.Data.First().Name.Should().Be("B");
        result.Data.Last().Name.Should().Be("A");
    }

    [Fact]
    public async Task UpdateAsync_OwnAccount_PersistsChanges()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request = new CreateAccRequest("A", "Checking", "$");
        var createdAcc = await service.CreateAsync("user-123", request);

        var update = new UpdateAccRequest("NewName", "NewType", "NewCurrency");
        var result = await service.UpdateAsync("user-123", createdAcc.Data!.Id, update);

        result.Success.Should().BeTrue();

        var response = await context.Accounts.FirstAsync(_ct);
        response.Name.Should().Be("NewName");
        response.Type.Should().Be("NewType");
        response.Currency.Should().Be("NewCurrency");
    }

    [Fact]
    public async Task UpdateAsync_DoesNotChangeBalance()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request = new CreateAccRequest("A", "Checking", "$");
        var createdAcc = await service.CreateAsync("user-123", request);

        var account = await context.Accounts.FirstAsync(_ct);
        account.Balance = 1234.56m;
        await context.SaveChangesAsync(_ct);

        var update = new UpdateAccRequest("NewName", "NewType", "NewCurrency");
        var result = await service.UpdateAsync("user-123", createdAcc.Data!.Id, update);

        result.Success.Should().BeTrue();

        var resposne = await context.Accounts.FirstAsync(_ct);
        resposne.Balance.Should().Be(1234.56m, "updating metadata must never touch Balance");
    }

    [Fact]
    public async Task UpdateAsync_OtherUsersAccount_ReturnsFailure()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request = new CreateAccRequest("A", "Checking", "$");
        var createdAcc = await service.CreateAsync("user-123", request);

        var update = new UpdateAccRequest("NewName", "NewType", "NewCurrency");
        var result = await service.UpdateAsync("user-999", createdAcc.Data!.Id, update);

        result.Success.Should().BeFalse("a user must never update another user's account");

        var resposne = await context.Accounts.FirstAsync(_ct);
        resposne.Name.Should().Be("A", "the malicious update must not persist");
    }

    [Fact]
    public async Task DeleteAsync_OtherUsersAccount_ReturnsFailure()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request = new CreateAccRequest("A", "Checking", "$");
        var createdAcc = await service.CreateAsync("user-123", request);

        var result = await service.DeleteAsync("user-999", createdAcc.Data!.Id);

        result.Success.Should().BeFalse("a user must never delete another user's account");

        var resposne = await context.Accounts.FirstAsync(TestContext.Current.CancellationToken);
        resposne.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task CreateAsync_AlwaysStartsAtZeroBalance()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request = new CreateAccRequest("A", "Checking", "$");
        var createdAcc = await service.CreateAsync("user-123", request);

        createdAcc.Success.Should().BeTrue();
        createdAcc.Data!.Balance.Should().Be(0m, "new accounts never start with money");

        var response = await context.Accounts.FirstAsync(_ct);
        response.Balance.Should().Be(0m);
    }

    [Fact]
    public async Task CreateAsync_SameUserTwice_BothPersist()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request1 = new CreateAccRequest("A", "Checking", "$");
        var request2 = new CreateAccRequest("B", "Savings", "$");

        var createdAcc1 = await service.CreateAsync("user-123", request1);
        var createdAcc2 = await service.CreateAsync("user-123", request2);

        createdAcc1.Success.Should().BeTrue();
        createdAcc2.Success.Should().BeTrue();
        createdAcc1.Data!.Id.Should().NotBe(createdAcc2.Data!.Id, "two accounts must be two distinct rows");

        var response = await context.Accounts.CountAsync(_ct);
        response.Should().Be(2, "no deduplication of same-user accounts");
    }

    [Fact]
    public async Task UpdateAsync_ValidRequest_CreatesAuditLog()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request = new CreateAccRequest("A", "Checking", "$");
        var createdAcc = await service.CreateAsync("user-123", request);

        var updateRequest = new UpdateAccRequest("NewName", "NewType", "NewCurrency");
        var update = await service.UpdateAsync("user-123", createdAcc.Data!.Id, updateRequest);

        var updateAudit = await context.AuditLogs.FirstOrDefaultAsync(a => a.Action == "Updated", _ct);

        updateAudit.Should().NotBeNull("README claims a complete audit trail — updates must be audited");
        updateAudit!.EntityType.Should().Be("Accounts");
        updateAudit.OldValue.Should().Contain("A");
        updateAudit.NewValue.Should().Contain("NewName");
    }

    [Fact]
    public async Task DeleteAsync_ValidRequest_CreatesAuditLog()
    {
        var context = CreateInMemoryContext();
        var service = new AccountService(context);

        var request = new CreateAccRequest("A", "Checking", "$");
        var createdAcc = await service.CreateAsync("user-123", request);

        var update = await service.DeleteAsync("user-123", createdAcc.Data!.Id);

        var deleteAudit = await context.AuditLogs.FirstOrDefaultAsync(a => a.Action == "Deleted", _ct);

        deleteAudit.Should().NotBeNull("soft-deletes must be audited");
        deleteAudit!.EntityType.Should().Be("Accounts");
    }

}