

public record CreateBudgetRequest(int CategoryId, int? SubCategoryId, decimal MonthlyLimit, string Month);