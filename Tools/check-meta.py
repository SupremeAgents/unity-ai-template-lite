#!/usr/bin/env python3
"""Assets/ 配下の .meta の漏れを検出する（Unity不要・標準ライブラリのみ）。

- orphan: 実体のない .meta
- missing: 実体（ファイル・フォルダ）に対応する .meta がない

Gitで追跡しているファイルだけを対象にする。Unityが無視する名前
（ドットで始まる、末尾が ~、.tmp、cvs）は .meta を要求しない。
リポジトリのルートで実行する: python Tools/check-meta.py
"""
import os
import subprocess
import sys

ROOT_DIR = "Assets"


def ignored_by_unity(name):
    lower = name.lower()
    return name.startswith(".") or name.endswith("~") or lower.endswith(".tmp") or lower == "cvs"


def main():
    out = subprocess.run(
        ["git", "-c", "core.quotepath=off", "ls-files", "-z", "--", ROOT_DIR],
        check=True, stdout=subprocess.PIPE,
    ).stdout.decode("utf-8")
    tracked = [p for p in out.split("\0") if p]
    tracked_set = set(tracked)

    # 追跡ファイルと、その親フォルダ（Assets自体は除く）を「実体」とする
    entries = set()
    for path in tracked:
        if path.endswith(".meta"):
            continue
        parts = path.split("/")
        if any(ignored_by_unity(p) for p in parts):
            continue
        for i in range(2, len(parts) + 1):
            entries.add("/".join(parts[:i]))

    problems = []
    for path in sorted(tracked_set):
        if path.endswith(".meta"):
            target = path[: -len(".meta")]
            if not os.path.exists(target):
                problems.append(f"orphan .meta（実体なし）: {path}")
    for entry in sorted(entries):
        if entry + ".meta" not in tracked_set:
            problems.append(f"missing .meta（.metaなし）: {entry}")

    if problems:
        print("\n".join(problems))
        print(f"NG: {len(problems)} 件")
        return 1
    print(f"OK: .meta の漏れなし（追跡ファイル {len(tracked)} 件）")
    return 0


if __name__ == "__main__":
    sys.exit(main())
