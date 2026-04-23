import AppKit
import Foundation
import SwiftUI

@main
struct MaxchangeRateApp: App {
    @NSApplicationDelegateAdaptor(AppDelegate.self) private var appDelegate
    @StateObject private var store = ExchangeRateStore()

    var body: some Scene {
        MenuBarExtra {
            MenuBarContentView(store: store)
        } label: {
            HStack(spacing: 4) {
                Image(systemName: "sterlingsign.circle.fill")
                Text(store.menuBarTitle)
                    .monospacedDigit()
            }
        }
        .menuBarExtraStyle(.menu)
    }
}

final class AppDelegate: NSObject, NSApplicationDelegate {
    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.accessory)
    }
}

@MainActor
final class ExchangeRateStore: ObservableObject {
    @Published private(set) var currentRate: BankRate?
    @Published private(set) var lastRefresh = Date?.none
    @Published private(set) var errorMessage: String?
    @Published private(set) var isLoading = false

    private let service = SampathRateService()
    private var refreshTimer: Timer?

    init() {
        Task {
            await refresh()
            startRefreshTimer()
        }
    }

    var menuBarTitle: String {
        if let currentRate {
            return Self.displayNumberFormatter.string(from: currentRate.ttBuying as NSNumber) ?? "--"
        }

        if isLoading {
            return "..."
        }

        return "--"
    }

    func refresh() async {
        isLoading = true
        defer { isLoading = false }

        do {
            currentRate = try await service.fetchGBPBuyingRate()
            lastRefresh = Date()
            errorMessage = nil
        } catch {
            errorMessage = error.localizedDescription
        }
    }

    func openSourcePage() {
        guard let url = URL(string: "https://www.sampath.lk/rates-and-charges?activeTab=exchange-rates") else {
            return
        }

        NSWorkspace.shared.open(url)
    }

    private func startRefreshTimer() {
        refreshTimer?.invalidate()
        refreshTimer = Timer.scheduledTimer(withTimeInterval: 14_400, repeats: true) { [weak self] _ in
            guard let self else { return }
            Task { await self.refresh() }
        }
    }

    static let displayNumberFormatter: NumberFormatter = {
        let formatter = NumberFormatter()
        formatter.numberStyle = .decimal
        formatter.minimumFractionDigits = 2
        formatter.maximumFractionDigits = 2
        return formatter
    }()

    static let exactNumberFormatter: NumberFormatter = {
        let formatter = NumberFormatter()
        formatter.numberStyle = .decimal
        formatter.minimumFractionDigits = 4
        formatter.maximumFractionDigits = 4
        return formatter
    }()

    static let refreshedAtFormatter: DateFormatter = {
        let formatter = DateFormatter()
        formatter.dateStyle = .medium
        formatter.timeStyle = .short
        return formatter
    }()
}

struct MenuBarContentView: View {
    @ObservedObject var store: ExchangeRateStore

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            if let rate = store.currentRate {
                VStack(alignment: .leading, spacing: 4) {
                    Text("Sampath GBP T/T Buying")
                        .font(.headline)

                    Text(ExchangeRateStore.exactNumberFormatter.string(from: rate.ttBuying as NSNumber) ?? "\(rate.ttBuying)")
                        .font(.system(size: 22, weight: .semibold, design: .rounded))

                    Text(rate.rateTimestamp)
                        .font(.footnote)
                        .foregroundStyle(.secondary)
                        .fixedSize(horizontal: false, vertical: true)
                }
            } else if store.isLoading {
                Label("Loading latest rate...", systemImage: "arrow.triangle.2.circlepath")
                    .foregroundStyle(.secondary)
            } else {
                Label("Rate unavailable", systemImage: "exclamationmark.triangle")
                    .foregroundStyle(.secondary)
            }

            if let lastRefresh = store.lastRefresh {
                Text("Last synced: \(ExchangeRateStore.refreshedAtFormatter.string(from: lastRefresh))")
                    .font(.footnote)
                    .foregroundStyle(.secondary)
            }

            if let errorMessage = store.errorMessage {
                Text(errorMessage)
                    .font(.footnote)
                    .foregroundStyle(.red)
                    .fixedSize(horizontal: false, vertical: true)
            }

            Divider()

            Button("Refresh Now") {
                Task { await store.refresh() }
            }

            Button("Open Sampath Exchange Rates") {
                store.openSourcePage()
            }

            Divider()

            Button("Quit maxchange-rate") {
                NSApp.terminate(nil)
            }
        }
        .padding(12)
        .frame(width: 320, alignment: .leading)
    }
}

struct BankRate: Equatable {
    let currencyCode: String
    let currencyName: String
    let ttBuying: Decimal
    let ttSelling: Decimal
    let odBuying: Decimal
    let rateTimestamp: String
    let description: String
}

struct SampathRateService {
    private let endpoint = URL(string: "https://www.sampath.lk/api/exchange-rates")!
    private let session: URLSession

    init(session: URLSession = SampathRateService.makeSession()) {
        self.session = session
    }

    func fetchGBPBuyingRate() async throws -> BankRate {
        var lastError: Error?

        for attempt in 1 ... 3 {
            do {
                let (data, response) = try await session.data(for: makeRequest())

                guard let httpResponse = response as? HTTPURLResponse,
                      200 ..< 300 ~= httpResponse.statusCode else {
                    throw RateServiceError.invalidResponse
                }

                return try parseRate(from: data)
            } catch {
                lastError = error

                guard attempt < 3, shouldRetry(after: error) else {
                    break
                }

                try await Task.sleep(for: .seconds(Double(attempt) * 1.5))
            }
        }

        if let urlError = lastError as? URLError, urlError.code == .timedOut {
            throw RateServiceError.requestTimedOut
        }

        throw lastError ?? RateServiceError.invalidResponse
    }

    func parseRate(from data: Data) throws -> BankRate {
        let payload = try JSONDecoder().decode(ExchangeRatesResponse.self, from: data)

        guard payload.success else {
            throw RateServiceError.unsuccessfulPayload
        }

        guard let row = payload.data.first(where: { $0.currencyCode == "GBP" }) else {
            throw RateServiceError.gbpRateMissing
        }

        return try BankRate(
            currencyCode: row.currencyCode,
            currencyName: row.currencyName,
            ttBuying: parseDecimal(row.ttBuying),
            ttSelling: parseDecimal(row.ttSelling),
            odBuying: parseDecimal(row.odBuying),
            rateTimestamp: row.rateTimestamp,
            description: payload.description
        )
    }

    private func parseDecimal(_ value: String) throws -> Decimal {
        guard let decimal = Decimal(string: value, locale: Locale(identifier: "en_US_POSIX")) else {
            throw RateServiceError.invalidRateValue(value)
        }

        return decimal
    }

    private func makeRequest() -> URLRequest {
        var request = URLRequest(url: endpoint)
        request.timeoutInterval = 60
        request.cachePolicy = .reloadIgnoringLocalCacheData
        request.setValue("Mozilla/5.0 (Macintosh; Intel Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko)", forHTTPHeaderField: "User-Agent")
        request.setValue("application/json, text/plain, */*", forHTTPHeaderField: "Accept")
        request.setValue("en-US,en;q=0.9", forHTTPHeaderField: "Accept-Language")
        request.setValue("no-cache", forHTTPHeaderField: "Cache-Control")
        return request
    }

    private func shouldRetry(after error: Error) -> Bool {
        guard let urlError = error as? URLError else {
            return false
        }

        switch urlError.code {
        case .timedOut, .networkConnectionLost, .notConnectedToInternet, .cannotConnectToHost, .cannotFindHost, .dnsLookupFailed:
            return true
        default:
            return false
        }
    }

    private static func makeSession() -> URLSession {
        let configuration = URLSessionConfiguration.default
        configuration.timeoutIntervalForRequest = 60
        configuration.timeoutIntervalForResource = 90
        configuration.waitsForConnectivity = true
        configuration.requestCachePolicy = .reloadIgnoringLocalCacheData
        return URLSession(configuration: configuration)
    }
}

struct ExchangeRatesResponse: Decodable {
    let success: Bool
    let description: String
    let data: [ExchangeRateRow]
}

struct ExchangeRateRow: Decodable {
    let currencyCode: String
    let currencyName: String
    let odBuying: String
    let ttBuying: String
    let ttSelling: String
    let rateTimestamp: String

    enum CodingKeys: String, CodingKey {
        case currencyCode = "CurrCode"
        case currencyName = "CurrName"
        case odBuying = "ODBUY"
        case ttBuying = "TTBUY"
        case ttSelling = "TTSEL"
        case rateTimestamp = "RateWEF"
    }
}

enum RateServiceError: LocalizedError, Equatable {
    case invalidResponse
    case unsuccessfulPayload
    case gbpRateMissing
    case invalidRateValue(String)
    case requestTimedOut

    var errorDescription: String? {
        switch self {
        case .invalidResponse:
            return "Sampath returned an unexpected response."
        case .unsuccessfulPayload:
            return "Sampath did not return a successful exchange-rate payload."
        case .gbpRateMissing:
            return "GBP was not present in the exchange-rate feed."
        case let .invalidRateValue(value):
            return "Received an invalid rate value: \(value)"
        case .requestTimedOut:
            return "Sampath took too long to respond. Please try Refresh Now in a moment."
        }
    }
}
