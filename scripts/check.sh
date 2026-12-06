#!/usr/bin/env bash
set -euo pipefail
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"

GIT_DIR="$(git rev-parse --git-dir 2>/dev/null || true)"
if [ -z "${_CHECK_LOCKED:-}" ] && [ -n "$GIT_DIR" ]; then
  export _CHECK_LOCKED=1
  exec python3 -c '
import fcntl, os, subprocess, sys
fd = os.open(sys.argv[1], os.O_CREAT | os.O_RDWR, 0o666)
fcntl.flock(fd, fcntl.LOCK_EX)
raise SystemExit(subprocess.call(sys.argv[2:]))
' "$GIT_DIR/check.lock" "$0" "$@"
fi

if [ -n "$GIT_DIR" ]; then
  rm -f "$GIT_DIR/check.stamp"
fi

dotnet build -warnaserror
dotnet format --verify-no-changes
dotnet test tests/Hunter.Tests --blame-hang-timeout 15s /nr:false

if [ -n "$GIT_DIR" ] && [ -f ".agents/hooks/stop-check.py" ]; then
  python3 .agents/hooks/stop-check.py --record-pass || true
fi
