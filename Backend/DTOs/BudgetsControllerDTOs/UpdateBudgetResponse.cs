

public record UpdateBudgetResponse(int Id, int CategoryId, int? SubCategoryId, decimal MonthlyLimit, string Month, DateTime CreatedAt);
