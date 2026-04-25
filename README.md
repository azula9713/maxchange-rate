# maxchange-rate

`maxchange-rate` is a lightweight cross-platform tray app for watching Sampath Bank's GBP `T/T Buying` exchange rate.

## Features

- Shows the latest GBP buying rate in the tray tooltip/menu.
- Shows the GBP buying rate directly in the macOS menu bar.
- Shows the exact fetched value in the tray menu.
- Fetches data from Sampath's public endpoint: `https://www.sampath.lk/api/exchange-rates`
- Refreshes on launch, every 4 hours, and on demand from the menu.
- Retries slow or transient network failures before surfacing an error.

## Install From GitHub Releases

Releases can ship self-contained Avalonia/.NET builds for macOS, Windows, and Linux. The packaging script writes archives into `dist/dotnet/`.

## Build Locally

### Run in development

```bash
dotnet run --project src/MaxchangeRate.Desktop
```

If `dotnet` is not installed globally, install a local .NET SDK into `.dotnet/`:

```bash
curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
bash /tmp/dotnet-install.sh --channel 10.0 --install-dir .dotnet
DOTNET_ROOT="$PWD/.dotnet" PATH="$PWD/.dotnet:$PATH" dotnet run --project src/MaxchangeRate.Desktop
```

### Test

```bash
dotnet test MaxchangeRate.slnx
```

### Package cross-platform builds

```bash
scripts/package_dotnet_desktop.sh
```

By default this publishes self-contained builds for:

- `osx-arm64`
- `linux-x64`
- `win-x64`

You can pass specific runtime IDs:

```bash
scripts/package_dotnet_desktop.sh linux-x64 win-x64
```

## GitHub Releases Automation

This repo includes a GitHub Actions workflow for the Avalonia/.NET app that:

- restores dependencies
- builds on macOS, Windows, and Ubuntu
- runs the .NET test suite
- can publish self-contained desktop artifacts when manually dispatched

## Current Limitations

- The app uses a native macOS status item for the menu-bar value and Avalonia's portable tray/app indicator model on Windows and Linux.
- Linux tray support depends on the desktop environment. Ubuntu GNOME may require AppIndicator support to show tray icons.
