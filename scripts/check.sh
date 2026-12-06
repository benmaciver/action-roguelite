#!/usr/bin/env bash
set -euo pipefail
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"
dotnet build -warnaserror
dotnet format --verify-no-changes
dotnet test tests/Hunter.Tests --blame-hang-timeout 15s /nr:false
