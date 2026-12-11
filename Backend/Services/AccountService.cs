


using Microsoft.EntityFrameworkCore;
using MyApiProject.Migrations;

public class AccountService(AppDbContext _context, ICurrencyService _converter) : IAccountService
{
    public async Task<ServiceResult<CreateAccResponse>> CreateAsync(string userId, CreateAccRequest request)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return ServiceResult<CreateAccResponse>.Fail("User not found");
        }

        if (string.IsNullOrEmpty(request.Name))
        {
            return ServiceResult<CreateAccResponse>.Fail("Name cant be empty");
        }

        if (request.Name.Length > 30)
        {
            return ServiceResult<CreateAccResponse>.Fail("Name must be fewer than 30 characters");
        }

        if (request.Type.Length > 30)
        {
            return ServiceResult<CreateAccResponse>.Fail("Type must be fewer than 30 characters");
        }

        if (request.Currency.Length > 5)
        {
            return ServiceResult<CreateAccResponse>.Fail("Currency must be fewer than 5 characters");
        }

        var symbol = request.Currency == "USD"
    ? "$"
    : (await _context.CurrencyRates
        .Where(r => r.FromCurrency == "USD" && r.ToCurrency == request.Currency)
        .Select(r => r.CurrencySymbol)
        .FirstOrDefaultAsync()) ?? "$";

        var account = new Account
        {
            UserId = userId,
            Name = request.Name,
            Type = request.Type,
            Currency = request.Currency,
            CurrencySymbol = symbol,
            Balance = 0,
            IsInNetWorth = request.IsInNetWorth,
            CreatedAt = DateTime.UtcNow
        };

        _context.Accounts.Add(account);

        var auditLog = new AuditLog
        {
            EntityType = "Accounts",
            EntityId = account.Id,
            UserId = userId,
            Action = "Created",
            OldValue = "N/A",
            NewValue = $"Name: {account.Name}, Type: {account.Type}, Currency: {account.Currency}, CurrencySymbol: {account.CurrencySymbol}, Balance: {account.Balance}",
            Timestamp = DateTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync();

        var response = new CreateAccResponse(
            Id: account.Id,
            Name: account.Name,
            Type: account.Type,
            Currency: account.Currency,
            CurrencySymbol: account.CurrencySymbol,
            Balance: account.Balance,
            IsInNetWorth: account.IsInNetWorth,
            CreatedAt: account.CreatedAt
        );

        return ServiceResult<CreateAccResponse>.Ok(response);
    }

    public async Task<ServiceResult<List<Account>>> GetAllAsync(string userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return ServiceResult<List<Account>>.Fail("User not found");

        }

        var accounts = await _context.Accounts
     .Where(a => a.UserId == userId && !a.IsDeleted).OrderByDescending(a => a.CreatedAt).ToListAsync();

        if (accounts is null)
        {
            return ServiceResult<List<Account>>.Fail("No accounts in this user");
        }

        return ServiceResult<List<Account>>.Ok(accounts);

    }
    public async Task<ServiceResult<UpdateAccResponse>> UpdateAsync(string userId, int accountId, UpdateAccRequest request)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return ServiceResult<UpdateAccResponse>.Fail("User not found");
        }

        var account = await _context.Accounts.FirstOrDefaultAsync(a => a.Id == accountId && !a.IsDeleted);
        if (account is null)
        {
            return ServiceResult<UpdateAccResponse>.Fail("Account not found");
        }

        if (account.UserId != userId)
        {
            return ServiceResult<UpdateAccResponse>.Fail("You dont own this account");
        }

        var oldName = account.Name;
        var oldType = account.Type;
        var oldCurrency = account.Currency;
        var oldCurrencySymbol = account.CurrencySymbol;
        var oldBalance = account.Balance;
        var oldIsInWorth = account.IsInNetWorth;

        var symbol = request.Currency == "USD"
        ? "$"
        : (await _context.CurrencyRates
        .Where(r => r.FromCurrency == "USD" && r.ToCurrency == request.Currency)
        .Select(r => r.CurrencySymbol)
        .FirstOrDefaultAsync()) ?? "$";

        account?.Name = request.Name;
        account?.Type = request.Type;
        account?.Currency = request.Currency;
        account?.CurrencySymbol = symbol;
        account?.IsInNetWorth = request.IsInNetWorth;

        var auditLog = new AuditLog
        {
            EntityType = "Accounts",
            EntityId = account!.Id,
            UserId = userId,
            Action = "Updated",
            OldValue = $"Name: {oldName}, Type: {oldType}, Currency: {oldCurrency}, CurrencySymbol: {oldCurrencySymbol}, Balance: {oldBalance}, IsInNetWorth: {oldIsInWorth}",
            NewValue = $"Name: {account.Name}, Type: {account.Type}, Currency: {account.Currency}, CurrencySymbol: {account.CurrencySymbol} Balance: {account.Balance}, IsInNetWorth: {account.IsInNetWorth}",
            Timestamp = DateTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);

        await _context.SaveChangesAsync();

        var response = new UpdateAccResponse(
            Id: account.Id,
            Name: account.Name,
            Type: account.Type,
            Currency: account.Currency,
            CurrencySymbol: account.CurrencySymbol,
            Balance: account.Balance,
            IsInNetWorth: account.IsInNetWorth,
            UpdatedAt: DateTime.UtcNow
        );

        return ServiceResult<UpdateAccResponse>.Ok(response);
    }
    public async Task<ServiceResult<bool>> DeleteAsync(string userId, int accountId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return ServiceResult<bool>.Fail("User not found");
        }

        var account = await _context.Accounts.FindAsync(accountId);
        if (account is null)
        {
            return ServiceResult<bool>.Fail("Account not found");
        }

        if (account.UserId != userId)
        {
            return ServiceResult<bool>.Fail("You dont own this account");
        }

        account.IsDeleted = true;

        var autoPayments = await _context.RecurringRules.Where(r => r.AccountId == accountId && !r.IsDeleted).ToListAsync();
        foreach (var autoPayment in autoPayments)
        {
            autoPayment.IsDeleted = true;
            autoPayment.IsActive = false;
        }

        var transactions = await _context.Transactions.Where(t => t.AccountId == accountId && !t.IsDeleted).ToListAsync();
        foreach (var transaction in transactions)
        {
            transaction.IsDeleted = true;
        }

        var transfers = await _context.Transfers
        .Where(t => t.ToAccountId == accountId || t.FromAccountId == accountId && !t.IsDeleted).ToListAsync();
        foreach (var transfer in transfers)
        {
            transfer.IsDeleted = true;
        }


        var auditLog = new AuditLog
        {
            EntityType = "Accounts",
            EntityId = account.Id,
            UserId = userId,
            Action = "Deleted",
            OldValue = $"Name: {account.Name}, Type: {account.Type}, Currency: {account.Currency}, Balance: {account.Balance}",
            NewValue = "N/A",
            Timestamp = DateTime.UtcNow
        };

        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync();

        return ServiceResult<bool>.NoContent("Account deleted successfully");
    }
    public async Task<ServiceResult<ProjectedBalanceResponse>> GetProjectedBalanceViewAsync(string userId, int accountId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return ServiceResult<ProjectedBalanceResponse>.Fail("User not found");
        }


        var account = await _context.Accounts.FirstOrDefaultAsync(a => a.Id == accountId && !a.IsDeleted);
        if (account is null)
        {
            return ServiceResult<ProjectedBalanceResponse>.Fail("Account not found");
        }
        if (account.UserId != userId)
        {
            return ServiceResult<ProjectedBalanceResponse>.Fail("You do not own this account");
        }

        var allRecurringRules = await _context.RecurringRules
        .Where(r => r.AccountId == accountId && !r.IsDeleted).ToListAsync();

        if (allRecurringRules is null)
        {
            return ServiceResult<ProjectedBalanceResponse>.Ok(new ProjectedBalanceResponse(
                CurrentBalance: account.Balance,
                Projections: new List<ProjectionItem>()
            ));
        }

        var currentBalance = account.Balance;
        var projections = new List<ProjectionItem>();

        foreach (var rule in allRecurringRules)
        {
            var currentDate = DateTime.UtcNow.Date;

            var endDate = currentDate.AddMonths(3);

            while (currentDate <= endDate)
            {
                if (rule.NextRunDate.Date == currentDate)
                {
                    var projection = new ProjectionItem
                    (
                        Date: currentDate,
                        Description: $"Recurring: {rule.Frequency}",
                        Amount: -rule.Amount,
                        BalanceAfter: currentBalance - rule.Amount
                    );

                    projections.Add(projection);
                    currentBalance -= rule.Amount;

                    if (rule.Frequency == "Weekly")
                        rule.NextRunDate = rule.NextRunDate.AddDays(7);
                    else if (rule.Frequency == "Monthly")
                        rule.NextRunDate = rule.NextRunDate.AddMonths(1);
                    else if (rule.Frequency == "Yearly")
                        rule.NextRunDate = rule.NextRunDate.AddYears(1);
                }

                currentDate = currentDate.AddDays(1);
            }
        }

        return ServiceResult<ProjectedBalanceResponse>.Ok(new ProjectedBalanceResponse(
           CurrentBalance: account.Balance,
           Projections: projections.OrderBy(p => p.Date).ToList()
       ));
    }

    public async Task<ServiceResult<GetNetWorthResponse>> GetNetWorthAsync(string userId, string preferredCurrency)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return ServiceResult<GetNetWorthResponse>.Fail("User not found");
        }

        if (string.IsNullOrEmpty(preferredCurrency))
            preferredCurrency = "USD";

        var accounts = await _context.Accounts
            .Where(a => a.UserId == userId && a.IsInNetWorth && !a.IsDeleted)
            .ToListAsync();

        var netWorth = accounts.Sum(a =>
            _converter.Convert(a.Balance, a.Currency, preferredCurrency));

        var symbol = preferredCurrency == "USD"
     ? "$"
     : (await _context.CurrencyRates
         .Where(r => r.FromCurrency == "USD" && r.ToCurrency == preferredCurrency)
         .Select(r => r.CurrencySymbol)
         .FirstOrDefaultAsync()) ?? "$";

        return ServiceResult<GetNetWorthResponse>.Ok(new GetNetWorthResponse(
            NetWorth: netWorth,
            PreferredCurrency: preferredCurrency,
            CurrencySymbol: symbol
        ));

    }
}