using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

public class ReportsService(UserManager<ApplicationUser> _userManager, AppDbContext _context) : IReportsService
{
    public async Task<ServiceResult<List<GetCategorieSpendResponse>>> GetSpendAsync(ClaimsPrincipal claimsPrincipal)
    {
        var user = await _userManager.GetUserAsync(claimsPrincipal);
        if (user is null)
        {
            return ServiceResult<List<GetCategorieSpendResponse>>.Fail("User not found");
        }

        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var nextMonthStart = monthStart.AddMonths(1);

        var categories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.UserId == user.Id && !c.IsDeleted)
            .Select(c => new { c.Id, c.Name, c.CreatedAt })
            .ToListAsync();

        if (categories.Count == 0)
        {
            return ServiceResult<List<GetCategorieSpendResponse>>.Ok(new List<GetCategorieSpendResponse>());
        }

        var spendByCategory = await _context.Transactions
     .AsNoTracking()
     .Where(t => t.UserId == user.Id
         && !t.IsDeleted
         && t.CategoryId != null     
         && t.Type == "Expense"
         && t.Date >= monthStart
         && t.Date < nextMonthStart)
     .GroupBy(t => t.CategoryId!.Value) 
     .Select(g => new
     {
         CategoryId = g.Key,
         TotalSpent = g.Sum(t => t.Amount)
     })
     .ToDictionaryAsync(x => x.CategoryId, x => x.TotalSpent);


        var results = categories.Select(category => new GetCategorieSpendResponse(
            CategoryName: category.Name,
            TotalSpent: Math.Abs(spendByCategory.GetValueOrDefault(category.Id, 0m)),
            CreatedAt: category.CreatedAt
        )).ToList();

        return ServiceResult<List<GetCategorieSpendResponse>>.Ok(results);
    }

    public async Task<ServiceResult<List<GetBalanceHistoryResponse>>> GetBalanceAsync(ClaimsPrincipal claimsPrincipal, int months = 1)
    {
        var user = await _userManager.GetUserAsync(claimsPrincipal);
        if (user is null)
        {
            return ServiceResult<List<GetBalanceHistoryResponse>>.Fail("User not found");
        }

        var accounts = await _context.Accounts
            .AsNoTracking()
            .Where(a => a.UserId == user.Id && !a.IsDeleted)
            .Select(a => a.Balance)
            .ToListAsync();

        if (accounts.Count == 0)
        {
            return ServiceResult<List<GetBalanceHistoryResponse>>.Fail("Accounts not found");
        }

        var currentNetWorth = accounts.Sum();

        var allTransactions = await _context.Transactions
            .AsNoTracking()
            .Where(t => t.UserId == user.Id && !t.IsDeleted)
            .Select(t => new { t.Date, t.Amount, t.Type })
            .ToListAsync();

        var results = new List<GetBalanceHistoryResponse>();
        var now = DateTime.UtcNow;

        for (int i = months; i > 0; i--)
        {
            var monthDate = now.AddMonths(-i);
            var monthStart = new DateTime(monthDate.Year, monthDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var nextMonthStart = monthStart.AddMonths(1);

            var netWorthAtMonthEnd = allTransactions
                .Where(t => t.Date < nextMonthStart)
                .Sum(t => t.Type == "Income" ? t.Amount : -t.Amount);

            results.Add(new GetBalanceHistoryResponse(
                Month: monthStart.ToString("MMMM yyyy"),
                Networth: netWorthAtMonthEnd
            ));
        }

        results.Add(new GetBalanceHistoryResponse(
            Month: "Current",
            Networth: currentNetWorth
        ));

        return ServiceResult<List<GetBalanceHistoryResponse>>.Ok(results);
    }

    public async Task<ServiceResult<GetIncomeExpenseResponse>> GetIncomeAsync(ClaimsPrincipal claimsPrincipal)
    {
        var user = await _userManager.GetUserAsync(claimsPrincipal);
        if (user is null)
        {
            return ServiceResult<GetIncomeExpenseResponse>.Fail("User not found");
        }

        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var nextMonthStart = monthStart.AddMonths(1);

        var transactions = await _context.Transactions
            .AsNoTracking()
            .Where(t => t.UserId == user.Id
                && !t.IsDeleted
                && t.Date >= monthStart
                && t.Date < nextMonthStart)
            .Select(t => new { t.Type, t.Amount })
            .ToListAsync();

        var income = transactions.Where(t => t.Type == "Income").Sum(t => t.Amount);
        var expenses = transactions.Where(t => t.Type == "Expense").Sum(t => t.Amount);

        var savings = income - expenses;
        var savingRates = income > 0 ? (savings / income) * 100 : 0;

        var response = new GetIncomeExpenseResponse(
            Income: income,
            Expenses: expenses,
            Savings: savings,
            SavingRates: savingRates
        );

        return ServiceResult<GetIncomeExpenseResponse>.Ok(response);
    }
}

