#!/usr/bin/env bash
# Publishes the MaskURL desktop app as a single-file self-contained Windows
# executable: one MaskURL.exe that runs on any x64 Windows PC with no .NET
# runtime installed and no installer (spec #1 packaging decision; smoke
# procedure in docs/testing.md "Packaged-exe smoke").
#
# Builds on any OS (the WPF project sets EnableWindowsTargeting), so CI can
# produce the artifact from a Linux runner.
#
# Usage: tools/publish-windows.sh <output-dir>
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT_DIR="${1:-}"
[ -n "$OUT_DIR" ] || { echo "usage: publish-windows.sh <output-dir>" >&2; exit 2; }
OUT_DIR="${OUT_DIR%/}"  # a trailing slash would break the single-file compare below
command -v dotnet >/dev/null 2>&1 || { echo "publish: dotnet not found" >&2; exit 2; }

mkdir -p "$OUT_DIR"
dotnet publish "$REPO_ROOT/MaskURL/MaskURL/MaskURL.csproj" \
  --configuration Release \
  --runtime win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:DebugType=none \
  -p:DebugSymbols=false \
  -o "$OUT_DIR"

# The contract is a single file: fail loudly if anything else landed beside it.
FILES=$(find "$OUT_DIR" -type f | sort)
COUNT=$(printf '%s\n' "$FILES" | wc -l)
if [ "$COUNT" -ne 1 ] || [ "$(printf '%s\n' "$FILES")" != "$OUT_DIR/MaskURL.exe" ]; then
  echo "publish: expected exactly one MaskURL.exe in $OUT_DIR, found:" >&2
  printf '%s\n' "$FILES" >&2
  exit 1
fi
echo "publish: $OUT_DIR/MaskURL.exe ($(du -h "$OUT_DIR/MaskURL.exe" | cut -f1)) is the single self-contained artifact
"