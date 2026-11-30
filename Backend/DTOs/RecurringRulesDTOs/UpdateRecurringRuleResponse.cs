

public record UpdateRecurringRuleResponse(int Id, int AccountId, decimal Amount, string Type, int CategoryId, string Frequency, DateTime NextRunDate);
