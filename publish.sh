#!/usr/bin/env bash
# Builds release artifacts into artifacts/<target>/:
#   ./publish.sh              -> win-x64, linux-x64, android-arm64
#   ./publish.sh win-x64      -> artifacts/win-x64
#   ./publish.sh linux-x64    -> artifacts/linux-x64
#   ./publish.sh android      -> artifacts/android
set -euo pipefail

export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"
export ANDROID_HOME="${ANDROID_HOME:-/opt/android-sdk}"

TARGET="${1:-all}"

publish_desktop() {
  local rid="$1"
  dotnet publish src/Hunter.Game -c Release -r "$rid" --self-contained true -o "artifacts/$rid"
}

publish_android() {
  mkdir -p artifacts/android
  dotnet publish src/Hunter.Android -c Release -r android-arm64 -o artifacts/android
}

case "$TARGET" in
  all)
    publish_desktop win-x64
    publish_desktop linux-x64
    publish_android
    ;;
  win-x64|linux-x64)
    publish_desktop "$TARGET"
    ;;
  android|android-arm64)
    publish_android
    ;;
  *)
    echo "Usage: $0 [all|win-x64|linux-x64|android]" >&2
    exit 1
    ;;
esac
