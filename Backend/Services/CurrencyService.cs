


using Microsoft.EntityFrameworkCore;

public class CurrencyService(AppDbContext _context) : ICurrencyService
{

    public async Task<ServiceResult<ChangeCurrencyResponse>> ChangeAsync(string userId, string fromCurrency, string toCurrency)
    {
        if (string.IsNullOrEmpty(userId))
            return ServiceResult<ChangeCurrencyResponse>.Fail("User not found");

        if (string.IsNullOrEmpty(fromCurrency) || string.IsNullOrEmpty(toCurrency))
            return ServiceResult<ChangeCurrencyResponse>.Fail("Currency cannot be empty");

        if (fromCurrency == toCurrency)
            return ServiceResult<ChangeCurrencyResponse>.Fail("Cannot change to the same currency");

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
            return ServiceResult<ChangeCurrencyResponse>.Fail("User not found");

        string targetCurrency;
        string targetSymbol;

        if (toCurrency == "USD")
        {
            targetCurrency = "USD";
            targetSymbol = "$";
        }
        else
        {
            var toCurrencyRow = await _context.CurrencyRates
                .FirstOrDefaultAsync(c => c.FromCurrency == "USD" && c.ToCurrency == toCurrency);

            if (toCurrencyRow is null)
                return ServiceResult<ChangeCurrencyResponse>.Fail("Currency rate not found");

            targetCurrency = toCurrencyRow.ToCurrency;
            targetSymbol = toCurrencyRow.CurrencySymbol;
        }

        user.PreferredCurrency = targetCurrency;
        await _context.SaveChangesAsync();

        var response = new ChangeCurrencyResponse(targetCurrency, targetSymbol);
        return ServiceResult<ChangeCurrencyResponse>.Ok(response);
    }

    public decimal Convert(decimal amount, string from, string to)
    {
        if (from == to) return amount;

        decimal fromRateValue = 1m;
        if (from != "USD")
        {
            var fromRate = _context.CurrencyRates
                .FirstOrDefault(r => r.FromCurrency == "USD" && r.ToCurrency == from);

            if (fromRate is null)
                throw new InvalidOperationException($"No rate for {from} → {to}");

            fromRateValue = fromRate.Rate;
        }

        decimal toRateValue = 1m;
        if (to != "USD")
        {
            var toRate = _context.CurrencyRates
                .FirstOrDefault(r => r.FromCurrency == "USD" && r.ToCurrency == to);

            if (toRate is null)
                throw new InvalidOperationException($"No rate for {from} → {to}");

            toRateValue = toRate.Rate;
        }

        decimal converted = amount * (toRateValue / fromRateValue);
        return Math.Round(converted, 2, MidpointRounding.ToEven);
    }


}