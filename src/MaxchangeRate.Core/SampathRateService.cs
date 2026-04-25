using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MaxchangeRate.Core;

public sealed class SampathRateService
{
    public static readonly Uri DefaultEndpoint = new("https://www.sampath.lk/api/exchange-rates");

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = false
    };

    private readonly HttpClient httpClient;
    private readonly Uri endpoint;

    public SampathRateService(HttpClient? httpClient = null, Uri? endpoint = null)
    {
        this.httpClient = httpClient ?? CreateDefaultHttpClient();
        this.endpoint = endpoint ?? DefaultEndpoint;
    }

    public async Task<BankRate> FetchGbpBuyingRateAsync(CancellationToken cancellationToken = default)
    {
        Exception? lastError = null;

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                using var request = CreateRequest();
                using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    throw new ExchangeRateException(ExchangeRateFailure.InvalidResponse);
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                return await ParseRateAsync(stream, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                lastError = error;

                if (attempt >= 3 || !ShouldRetry(error))
                {
                    break;
                }

                await Task.Delay(TimeSpan.FromSeconds(attempt * 1.5), cancellationToken).ConfigureAwait(false);
            }
        }

        if (lastError is TaskCanceledException or TimeoutException)
        {
            throw new ExchangeRateException(ExchangeRateFailure.RequestTimedOut, innerException: lastError);
        }

        throw lastError ?? new ExchangeRateException(ExchangeRateFailure.InvalidResponse);
    }

    public static BankRate ParseRate(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        return ParseRate(JsonSerializer.Deserialize<ExchangeRatesResponse>(json, SerializerOptions));
    }

    public static async Task<BankRate> ParseRateAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var payload = await JsonSerializer.DeserializeAsync<ExchangeRatesResponse>(stream, SerializerOptions, cancellationToken)
            .ConfigureAwait(false);

        return ParseRate(payload);
    }

    private static BankRate ParseRate(ExchangeRatesResponse? payload)
    {
        if (payload is null)
        {
            throw new ExchangeRateException(ExchangeRateFailure.InvalidResponse);
        }

        if (!payload.Success)
        {
            throw new ExchangeRateException(ExchangeRateFailure.UnsuccessfulPayload);
        }

        var row = payload.Data.FirstOrDefault(rate => rate.CurrencyCode == "GBP");
        if (row is null)
        {
            throw new ExchangeRateException(ExchangeRateFailure.GbpRateMissing);
        }

        return new BankRate(
            row.CurrencyCode,
            row.CurrencyName,
            ParseDecimal(row.TtBuying),
            ParseDecimal(row.TtSelling),
            ParseDecimal(row.OdBuying),
            row.RateTimestamp,
            payload.Description);
    }

    private static decimal ParseDecimal(string value)
    {
        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
        {
            throw new ExchangeRateException(ExchangeRateFailure.InvalidRateValue, value);
        }

        return parsed;
    }

    private static HttpClient CreateDefaultHttpClient()
    {
        return new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(60)
        };
    }

    private HttpRequestMessage CreateRequest()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Macintosh; Intel Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko)");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/plain"));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*"));
        request.Headers.AcceptLanguage.ParseAdd("en-US,en;q=0.9");
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        return request;
    }

    private static bool ShouldRetry(Exception error)
    {
        if (error is TaskCanceledException or TimeoutException)
        {
            return true;
        }

        if (error is HttpRequestException requestException)
        {
            return requestException.StatusCode is null
                or HttpStatusCode.RequestTimeout
                or HttpStatusCode.TooManyRequests
                or HttpStatusCode.BadGateway
                or HttpStatusCode.ServiceUnavailable
                or HttpStatusCode.GatewayTimeout;
        }

        return false;
    }
}

internal sealed record ExchangeRatesResponse(
    [property: JsonPropertyName("success")] bool Success,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("data")] IReadOnlyList<ExchangeRateRow> Data);

internal sealed record ExchangeRateRow(
    [property: JsonPropertyName("CurrCode")] string CurrencyCode,
    [property: JsonPropertyName("CurrName")] string CurrencyName,
    [property: JsonPropertyName("ODBUY")] string OdBuying,
    [property: JsonPropertyName("TTBUY")] string TtBuying,
    [property: JsonPropertyName("TTSEL")] string TtSelling,
    [property: JsonPropertyName("RateWEF")] string RateTimestamp);
