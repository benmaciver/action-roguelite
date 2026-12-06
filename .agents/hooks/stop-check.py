#!/usr/bin/env python3
"""Antigravity Stop hook: run ./scripts/check.sh when .NET/config files are dirty."""

import json
import subprocess
import sys
from pathlib import Path


def emit(decision: str, reason: str | None = None) -> None:
    payload: dict[str, str] = {"decision": decision}
    if reason:
        payload["reason"] = reason
    print(json.dumps(payload))


def main() -> int:
    try:
        data = json.load(sys.stdin)
    except Exception:
        emit("stop")
        return 0

    if data.get("terminationReason") != "NO_TOOL_CALL" or data.get("continuationActive"):
        emit("stop")
        return 0

    repo_root = Path(__file__).resolve().parents[2]
    status = subprocess.run(
        ["git", "status", "--porcelain", "--", "*.cs", "*.csproj", "*.props", ".editorconfig"],
        cwd=repo_root,
        capture_output=True,
        text=True,
    )
    if status.returncode != 0 or not status.stdout.strip():
        emit("stop")
        return 0

    check = subprocess.run(
        ["./scripts/check.sh"],
        cwd=repo_root,
        capture_output=True,
        text=True,
    )
    if check.returncode == 0:
        emit("stop")
        return 0

    output = (check.stdout + "\n" + check.stderr).strip()
    tail = output[-2000:] if len(output) > 2000 else output
    emit("continue", f"./scripts/check.sh failed. Fix before finishing:\n{tail}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
