

public record UpdateRecurringRuleRequest(int AccountId, decimal Amount, string Type, int CategoryId, string Frequency, DateTime NextRunDate);
