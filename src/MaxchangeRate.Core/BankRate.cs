using System.Globalization;

namespace MaxchangeRate.Core;

public sealed record BankRate(
    string CurrencyCode,
    string CurrencyName,
    decimal TtBuying,
    decimal TtSelling,
    decimal OdBuying,
    string RateTimestamp,
    string Description)
{
    public string MenuDisplay => TtBuying.ToString("N2", CultureInfo.InvariantCulture);

    public string ExactDisplay => TtBuying.ToString("N4", CultureInfo.InvariantCulture);
}
