#!/usr/bin/env bash
# Self-contained builds (no .NET runtime needed): ./publish.sh -> artifacts/win-x64 and artifacts/linux-x64
set -euo pipefail
export PATH="$HOME/.dotnet:$PATH"
for rid in win-x64 linux-x64; do
  dotnet publish src/Hunter.Game -c Release -r "$rid" --self-contained true -o "artifacts/$rid"
done
