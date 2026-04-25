using MaxchangeRate.Core;

namespace MaxchangeRate.Core.Tests;

public sealed class SampathRateServiceTests
{
    [Fact]
    public void ParsesGbpRateFromPayload()
    {
        const string payload = """
        {
          "success": true,
          "description": "Sample description",
          "data": [
            {
              "CurrCode": "USD",
              "CurrName": "U.S. Dollar",
              "ODBUY": "312.8512",
              "TTBUY": "314.75",
              "TTSEL": "321.25",
              "RateWEF": "Thursday, April 23 2026, 09:57:25 AM"
            },
            {
              "CurrCode": "GBP",
              "CurrName": "U.K. Pound",
              "ODBUY": "421.957",
              "TTBUY": "422.8989",
              "TTSEL": "435.1793",
              "RateWEF": "Thursday, April 23 2026, 09:57:25 AM"
            }
          ]
        }
        """;

        var rate = SampathRateService.ParseRate(payload);

        Assert.Equal(new BankRate(
            "GBP",
            "U.K. Pound",
            422.8989m,
            435.1793m,
            421.957m,
            "Thursday, April 23 2026, 09:57:25 AM",
            "Sample description"), rate);
    }

    [Fact]
    public void ThrowsWhenGbpRateMissing()
    {
        const string payload = """
        {
          "success": true,
          "description": "Sample description",
          "data": [
            {
              "CurrCode": "USD",
              "CurrName": "U.S. Dollar",
              "ODBUY": "312.8512",
              "TTBUY": "314.75",
              "TTSEL": "321.25",
              "RateWEF": "Thursday, April 23 2026, 09:57:25 AM"
            }
          ]
        }
        """;

        var exception = Assert.Throws<ExchangeRateException>(() => SampathRateService.ParseRate(payload));
        Assert.Equal(ExchangeRateFailure.GbpRateMissing, exception.Failure);
    }

    [Fact]
    public void UsesDifferentDisplayPrecisions()
    {
        var rate = new BankRate("GBP", "U.K. Pound", 422.8989m, 435.1793m, 421.957m, "Timestamp", "Description");

        Assert.Equal("422.90", rate.MenuDisplay);
        Assert.Equal("422.8989", rate.ExactDisplay);
    }
}
