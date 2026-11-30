using Microsoft.EntityFrameworkCore;

public class RecurringRuleService(IServiceScopeFactory _scopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await ProcessAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    public async Task ProcessAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var today = DateTime.UtcNow.Date;

        var recurringRules = await context.RecurringRules
            .Where(r => r.NextRunDate.Date == today && r.IsActive && !r.IsDeleted)
            .ToListAsync(stoppingToken);

        foreach (var rule in recurringRules)
        {
            var account = await context.Accounts
                .FirstOrDefaultAsync(a => a.Id == rule.AccountId && !a.IsDeleted, stoppingToken);
            if (account is null) continue;

            var type = rule.Type;
            var amount = Math.Abs(rule.Amount);

            var transaction = new Transaction
            {
                UserId = rule.UserId,
                AccountId = rule.AccountId,
                Amount = amount,  
                Description = $"Recurring: {rule.Frequency}",
                CategoryId = rule.CategoryId,
                Type = type,
                Date = today,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow
            };
            context.Transactions.Add(transaction);

            if (type == "Income") account.Balance += amount;
            else                  account.Balance -= amount;

            rule.NextRunDate = rule.Frequency switch
            {
                "Daily"     => rule.NextRunDate.AddDays(1),
                "Weekly"    => rule.NextRunDate.AddDays(7),
                "Bi-Weekly" => rule.NextRunDate.AddDays(14),
                "Monthly"   => rule.NextRunDate.AddMonths(1),
                "Yearly"    => rule.NextRunDate.AddYears(1),
                _            => rule.NextRunDate
            };
        }

        await context.SaveChangesAsync(stoppingToken);
    }
}