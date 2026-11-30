

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;



public class TransferControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly AppDbContext _context;

    private readonly CustomWebApplicationFactory _factory;

    public TransferControllerTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
        _context = factory.Services.GetRequiredService<AppDbContext>();
        _factory = factory;

    }

    private async Task<string> SignupAndLogin(string email, string password = "Saloosa85.")
    {
        await _client.PostAsJsonAsync("/api/auth/signup", new
        {
            Email = email,
            Password = password,
            FirstName = "Test",
            LastName = "User"
        });

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            Email = email,
            Password = password
        });


        var body = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        return body!.AccessToken;
    }
    private async Task<AccountResponse> CreateAccount(string name, decimal initialBalance, Category category)
    {
        var response = await _client.PostAsJsonAsync("/api/accounts/createAccount", new
        {
            Name = name,
            Type = "Checking",
            Currency = "$"
        });

        var account = (await response.Content.ReadFromJsonAsync<AccountResponse>())!;

        if (initialBalance > 0)
        {
            var tx = await _client.PostAsJsonAsync("/api/transactions/createTransaction", new
            {
                AccountId = account.Id,
                Amount = initialBalance,
                Type = "Income",
                Description = "Initial balance",
                CategoryId = category.Id,
                Date = DateTime.UtcNow
            });
            tx.StatusCode.Should().Be(HttpStatusCode.OK, "funding the account must succeed");
        }

        return account;
    }

    private async Task<string> GetUserIdByEmail(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.FirstAsync(u => u.Email == email);
        return user.Id;
    }

    [Fact]
    public async Task GetAllTransfers_NoToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/transfers/getAllTransfers", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateTransfers_ValidRequest_ReturnsOK()
    {
        var email = $"Test-{Guid.NewGuid()}@example.com";
        var token = await SignupAndLogin(email);
        _client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", token);

        var userId = await GetUserIdByEmail(email);

        var category = new Category{
            UserId = userId,
            Name = "Food",
            Icon = "🍔"
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var fromAccount = await CreateAccount("Checking", 1000, category);
        var toAccount = await CreateAccount("Savings", 500, category);

        var response = await _client.PostAsJsonAsync("/api/transfers/createTransfer", new
        {
            FromAccountId = fromAccount.Id,
            ToAccountId = toAccount.Id,
            Amount = 200,
            Description = "Test transfer",
            Date = DateTime.UtcNow

        }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);


        var body = await response.Content.ReadFromJsonAsync<TransferResponse>(cancellationToken: TestContext.Current.CancellationToken);
        body.Should().NotBeNull();
        body.Amount.Should().Be(200);
        body.FromAccountId.Should().Be(fromAccount.Id);
        body.ToAccountId.Should().Be(toAccount.Id);
        body.Description.Should().Be("Test transfer");

    }

    [Fact]
    public async Task CreateTransfer_InsufficientFunds_ReturnsBadRequest()
    {
        var email = $"Test-{Guid.NewGuid()}@example.com";
        var token = await SignupAndLogin(email);
        _client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", token);

        var userId = await GetUserIdByEmail(email);

        var category = new Category{
            UserId = userId,
            Name = "Food",
            Icon = "🍔"
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var fromAccount = await CreateAccount("Checking", 100, category);
        var toAccount = await CreateAccount("Savings", 1000, category);

        var response = await _client.PostAsJsonAsync("/api/transfers/createTransfer", new
        {
            FromAccountId = fromAccount.Id,
            ToAccountId = toAccount.Id,
            Amount = 200,
            Description = "Test transfer",
            Date = DateTime.UtcNow

        }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

    }

    [Fact]
    public async Task CreateTransfer_SameAccount_ReturnsBadRequest()
    {

        var email = $"Test-{Guid.NewGuid()}@example.com";
        var token = await SignupAndLogin(email);
        _client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", token);

        var userId = await GetUserIdByEmail(email);

        var category = new Category{
            UserId = userId,
            Name = "Food",
            Icon = "🍔"
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var account = await CreateAccount("Checking", 1000, category);

        var response = await _client.PostAsJsonAsync("/api/transfers/createTransfer", new
        {
            FromAccountId = account.Id,
            ToAccountId = account.Id,
            Amount = 200,
            Description = "Test transfer",
            Date = DateTime.UtcNow

        }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

    }

    [Fact]
    public async Task CreateTransfer_ThenCheckBalances_UpdatesBoth()
    {
        var email = $"Test-{Guid.NewGuid()}@example.com";
        var token = await SignupAndLogin(email);
        _client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", token);

        var userId = await GetUserIdByEmail(email);

        var category = new Category{
            UserId = userId,
            Name = "Food",
            Icon = "🍔"
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var fromAccount = await CreateAccount("Checking", 1000, category);
        var toAccount = await CreateAccount("Savings", 500, category);

        await _client.PostAsJsonAsync("/api/transfers/createTransfer", new
        {
            FromAccountId = fromAccount.Id,
            ToAccountId = toAccount.Id,
            Amount = 200,
            Description = "Test transfer",
            Date = DateTime.UtcNow

        }, TestContext.Current.CancellationToken);

        var response = await _client.GetAsync("/api/accounts/getAllAccounts", TestContext.Current.CancellationToken);
        var accounts = await response.Content.ReadFromJsonAsync<List<AccountResponse>>(cancellationToken: TestContext.Current.CancellationToken);

        var updatedFrom = accounts!.First(a => a.Id == fromAccount.Id);
        var updatedTo = accounts!.First(a => a.Id == toAccount.Id);

        updatedFrom.Balance.Should().Be(800);
        updatedTo.Balance.Should().Be(700);

    }
}