import Foundation
import Testing
@testable import MaxchangeRate

struct MaxchangeRateTests {
    @Test
    func parsesGBPRateFromPayload() throws {
        let payload = """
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
        """

        let service = SampathRateService(session: .shared)
        let rate = try service.parseRate(from: Data(payload.utf8))

        #expect(rate == BankRate(
            currencyCode: "GBP",
            currencyName: "U.K. Pound",
            ttBuying: Decimal(string: "422.8989", locale: Locale(identifier: "en_US_POSIX"))!,
            ttSelling: Decimal(string: "435.1793", locale: Locale(identifier: "en_US_POSIX"))!,
            odBuying: Decimal(string: "421.957", locale: Locale(identifier: "en_US_POSIX"))!,
            rateTimestamp: "Thursday, April 23 2026, 09:57:25 AM",
            description: "Sample description"
        ))
    }

    @Test
    func throwsWhenGBPRateMissing() throws {
        let payload = """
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
        """

        let service = SampathRateService(session: .shared)

        #expect(throws: RateServiceError.gbpRateMissing) {
            try service.parseRate(from: Data(payload.utf8))
        }
    }

    @Test
    @MainActor
    func usesDifferentDisplayPrecisions() {
        let value = NSDecimalNumber(decimal: Decimal(string: "422.8989", locale: Locale(identifier: "en_US_POSIX"))!)

        #expect(ExchangeRateStore.displayNumberFormatter.string(from: value) == "422.90")
        #expect(ExchangeRateStore.exactNumberFormatter.string(from: value) == "422.8989")
    }
}
