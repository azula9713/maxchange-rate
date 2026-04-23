// swift-tools-version: 6.0
import PackageDescription

let package = Package(
    name: "maxchange-rate",
    platforms: [
        .macOS(.v13)
    ],
    products: [
        .executable(
            name: "maxchange-rate",
            targets: ["MaxchangeRate"]
        )
    ],
    targets: [
        .executableTarget(
            name: "MaxchangeRate",
            path: "Sources/maxchange-rate"
        ),
        .testTarget(
            name: "MaxchangeRateTests",
            dependencies: ["MaxchangeRate"],
            path: "Tests/MaxchangeRateTests"
        )
    ]
)
