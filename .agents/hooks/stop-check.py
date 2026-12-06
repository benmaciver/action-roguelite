#!/usr/bin/env python3
"""Antigravity Stop hook: run ./scripts/check.sh when .NET/config files are dirty."""

import argparse
import errno
import fcntl
import hashlib
import json
import os
import subprocess
import sys
from pathlib import Path


def emit(decision: str, reason: str | None = None) -> None:
    payload: dict[str, str] = {"decision": decision}
    if reason:
        payload["reason"] = reason
    print(json.dumps(payload))


def get_git_dir(repo_root: Path) -> Path | None:
    res = subprocess.run(
        ["git", "rev-parse", "--git-dir"],
        cwd=repo_root,
        capture_output=True,
        text=True,
    )
    if res.returncode != 0 or not res.stdout.strip():
        return None
    git_dir = Path(res.stdout.strip())
    return git_dir if git_dir.is_absolute() else (repo_root / git_dir)


def is_check_running(git_dir: Path) -> bool:
    lock_path = git_dir / "check.lock"
    if not lock_path.exists():
        return False
    try:
        fd = os.open(lock_path, os.O_RDONLY)
    except OSError:
        return False
    try:
        fcntl.flock(fd, fcntl.LOCK_EX | fcntl.LOCK_NB)
    except OSError as exc:
        if exc.errno in (errno.EAGAIN, errno.EACCES):
            return True
        return False
    else:
        fcntl.flock(fd, fcntl.LOCK_UN)
        return False
    finally:
        os.close(fd)


def compute_fingerprint(repo_root: Path) -> str:
    h = hashlib.sha256()

    head = subprocess.run(
        ["git", "rev-parse", "HEAD"],
        cwd=repo_root,
        capture_output=True,
    )
    h.update(head.stdout if head.returncode == 0 else b"UNBORN")
    h.update(b"\x00")

    for args in (
        ["git", "diff", "--cached", "--binary"],
        ["git", "diff", "--binary"],
    ):
        diff = subprocess.run(args, cwd=repo_root, capture_output=True)
        h.update(diff.stdout)
        h.update(b"\x00")

    untracked = subprocess.run(
        ["git", "ls-files", "--others", "--exclude-standard", "-z"],
        cwd=repo_root,
        capture_output=True,
    )
    for raw_rel in untracked.stdout.split(b"\x00"):
        if not raw_rel:
            continue
        rel = raw_rel.decode("utf-8", errors="surrogateescape")
        h.update(raw_rel)
        h.update(b"\x00")
        p = repo_root / rel
        if p.is_symlink():
            h.update(b"L")
            h.update(os.readlink(p).encode("utf-8", errors="surrogateescape"))
        elif p.is_file():
            h.update(b"F")
            h.update(p.read_bytes())
        h.update(b"\x00")

    return h.hexdigest()


def record_pass(repo_root: Path) -> int:
    git_dir = get_git_dir(repo_root)
    if git_dir is None:
        return 0
    stamp_path = git_dir / "check.stamp"
    tmp_path = git_dir / f"check.stamp.{os.getpid()}.tmp"
    tmp_path.write_text(compute_fingerprint(repo_root) + "\n", encoding="utf-8")
    os.replace(tmp_path, stamp_path)
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(add_help=False)
    parser.add_argument("--record-pass", action="store_true")
    args, _ = parser.parse_known_args()

    repo_root = Path(__file__).resolve().parents[2]
    if args.record_pass:
        return record_pass(repo_root)

    try:
        data = json.load(sys.stdin)
    except Exception:
        emit("stop")
        return 0

    if data.get("terminationReason") != "NO_TOOL_CALL" or data.get("continuationActive"):
        emit("stop")
        return 0

    status = subprocess.run(
        ["git", "status", "--porcelain", "--", "*.cs", "*.csproj", "*.props", ".editorconfig"],
        cwd=repo_root,
        capture_output=True,
        text=True,
    )
    if status.returncode != 0 or not status.stdout.strip():
        emit("stop")
        return 0

    git_dir = get_git_dir(repo_root)
    if git_dir is not None:
        if is_check_running(git_dir):
            emit("stop")
            return 0
        stamp_path = git_dir / "check.stamp"
        if stamp_path.is_file():
            try:
                if stamp_path.read_text(encoding="utf-8").strip() == compute_fingerprint(repo_root):
                    emit("stop")
                    return 0
            except OSError:
                pass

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
