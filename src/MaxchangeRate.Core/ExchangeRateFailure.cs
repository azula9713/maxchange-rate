namespace MaxchangeRate.Core;

public enum ExchangeRateFailure
{
    InvalidResponse,
    UnsuccessfulPayload,
    GbpRateMissing,
    InvalidRateValue,
    RequestTimedOut
}
