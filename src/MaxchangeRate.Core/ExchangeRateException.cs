namespace MaxchangeRate.Core;

public sealed class ExchangeRateException : Exception
{
    public ExchangeRateException(ExchangeRateFailure failure, string? value = null, Exception? innerException = null)
        : base(CreateMessage(failure, value), innerException)
    {
        Failure = failure;
        Value = value;
    }

    public ExchangeRateFailure Failure { get; }

    public string? Value { get; }

    private static string CreateMessage(ExchangeRateFailure failure, string? value)
    {
        return failure switch
        {
            ExchangeRateFailure.InvalidResponse => "Sampath returned an unexpected response.",
            ExchangeRateFailure.UnsuccessfulPayload => "Sampath did not return a successful exchange-rate payload.",
            ExchangeRateFailure.GbpRateMissing => "GBP was not present in the exchange-rate feed.",
            ExchangeRateFailure.InvalidRateValue => $"Received an invalid rate value: {value}",
            ExchangeRateFailure.RequestTimedOut => "Sampath took too long to respond. Please try Refresh Now in a moment.",
            _ => "Unable to fetch the latest exchange rate."
        };
    }
}
