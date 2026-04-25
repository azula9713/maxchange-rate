#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
DOTNET="${DOTNET:-dotnet}"
CONFIGURATION="${CONFIGURATION:-Release}"
OUTPUT_DIR="$ROOT_DIR/dist/dotnet"

RIDS=("$@")
if [ "${#RIDS[@]}" -eq 0 ]; then
  RIDS=("osx-arm64" "linux-x64" "win-x64")
fi

mkdir -p "$OUTPUT_DIR"

for rid in "${RIDS[@]}"; do
  publish_dir="$OUTPUT_DIR/$rid"
  archive_base="$OUTPUT_DIR/maxchange-rate-$rid"

  "$DOTNET" publish "$ROOT_DIR/src/MaxchangeRate.Desktop/MaxchangeRate.Desktop.csproj" \
    --configuration "$CONFIGURATION" \
    --runtime "$rid" \
    --self-contained true \
    -p:PublishSingleFile=true \
    -p:PublishReadyToRun=true \
    --output "$publish_dir"

  if [[ "$rid" == win-* ]]; then
    (cd "$publish_dir" && zip -qr "$archive_base.zip" .)
  else
    tar -C "$publish_dir" -czf "$archive_base.tar.gz" .
  fi
done
