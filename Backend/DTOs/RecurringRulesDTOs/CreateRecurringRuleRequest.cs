

public record CreateRecurringRuleRequest(int AccountId, decimal Amount, string Type, int CategoryId, string Frequency, DateTime NextRunDate);