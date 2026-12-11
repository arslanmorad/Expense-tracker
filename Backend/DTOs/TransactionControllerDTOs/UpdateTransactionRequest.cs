

public record UpdateTransactionRequest(decimal Amount, string Type, int? CategoryId, int? SubCategoryId, string Description);