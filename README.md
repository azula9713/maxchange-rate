# maxchange-rate

`maxchange-rate` is a lightweight macOS menu bar app for watching Sampath Bank's GBP `T/T Buying` exchange rate.

## Features

- Shows `icon + value` in the menu bar using 2 decimals.
- Shows the exact fetched value in the expanded menu.
- Fetches data from Sampath's public endpoint: `https://www.sampath.lk/api/exchange-rates`
- Refreshes on launch, every 4 hours, and on demand from the menu.
- Retries slow or transient network failures before surfacing an error.

## Install From GitHub Releases

Releases ship as a zipped `.app` bundle for macOS.

1. Download `maxchange-rate-macos.zip` from the latest GitHub Release.
2. Unzip it to get `maxchange-rate.app`.
3. Drag `maxchange-rate.app` into `/Applications`.
4. Launch it.

Because GitHub releases are not App Store distributions, the app is packaged with ad-hoc signing only unless you later add Developer ID signing and notarization.

If macOS blocks first launch as an unidentified developer:

1. Right-click `maxchange-rate.app`.
2. Choose `Open`.
3. Confirm the prompt once.

If Gatekeeper still keeps the quarantine flag attached, you can remove it manually:

```bash
xattr -dr com.apple.quarantine /Applications/maxchange-rate.app
```

## Build Locally

### Run in development

```bash
swift run
```

### Package a release `.app`

```bash
chmod +x scripts/package_release.sh
scripts/package_release.sh
```

That script builds a release executable, wraps it in a real macOS `.app` bundle, and writes these artifacts into `dist/`:

- `maxchange-rate.app`
- `maxchange-rate-macos.zip`
- `SHA256SUMS.txt`

## GitHub Releases Automation

This repo includes a GitHub Actions workflow that:

- runs `swift test`
- builds the release `.app`
- zips it for distribution
- uploads the release zip and checksum file when you push a tag like `v0.1.0`

## Current Limitations

- The GitHub release artifact is a direct-download Mac app, not a Mac App Store build.
- The release flow currently packages a zipped `.app`, not a `.dmg`.
- Without Developer ID signing and notarization, first launch may require the manual Gatekeeper override above.
