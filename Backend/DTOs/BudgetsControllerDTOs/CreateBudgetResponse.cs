

public record CreateBudgetResponse(int Id, int CategoryId, int? SubCategoryId, decimal MonthlyLimit, string Month, DateTime CreatedAt);
