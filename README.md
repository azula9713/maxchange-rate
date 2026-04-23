# maxchange-rate

First-pass macOS menu bar app for watching Sampath Bank's GBP `T/T Buying` exchange rate.

## What it does

- Shows the latest GBP `T/T Buying` rate in the macOS menu bar.
- Fetches data from Sampath's public endpoint: `https://www.sampath.lk/api/exchange-rates`
- Refreshes on launch, every 4 hours, and on demand from the menu.

## Run it

1. Open this folder in Xcode.
2. Select the `maxchange-rate` executable scheme.
3. Run the app.

The app stays in the menu bar and hides its Dock icon.
