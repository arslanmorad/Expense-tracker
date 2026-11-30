

public interface ICurrencyService
{
    decimal Convert(decimal amount, string from, string to);
    Task<ServiceResult<ChangeCurrencyResponse>> ChangeAsync(string userId, string fromCurrency, string toCurrency);
}