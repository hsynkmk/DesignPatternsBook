"""Check every relative markdown link in the book.

Usage:  python -I scripts/check_links.py

Reports links whose target file/folder does not exist, and `#anchor`s that
do not match a heading in the target file (GitHub slug rules). Links inside
fenced code blocks and inline code are ignored. Exit code 1 if anything is
broken.
"""
from __future__ import annotations

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SKIP_DIRS = {".git", "DotNetBook", "scripts", "node_modules"}
LINK_RE = re.compile(r"\[(?:[^\[\]]|\[[^\]]*\])*\]\(([^)\s]+)(?:\s+\"[^\"]*\")?\)")
FENCE_RE = re.compile(r"^\s*(```|~~~)")
INLINE_CODE_RE = re.compile(r"`[^`\n]*`")
HEADING_RE = re.compile(r"^#{1,6}\s+(.*?)\s*#*\s*$")


def slug(text: str) -> str:
    text = re.sub(r"<[^>]+>", "", text)
    text = re.sub(r"[`*_~]|\[|\]|\([^)]*\)", lambda m: m.group(0)[1:-1] if m.group(0).startswith("(") else "", text)
    text = text.strip().lower()
    text = re.sub(r"[^\w\- ]", "", text)
    return text.replace(" ", "-")


_anchor_cache: dict[str, set[str]] = {}


def anchors(path: str) -> set[str]:
    if path not in _anchor_cache:
        found: set[str] = set()
        counts: dict[str, int] = {}
        in_fence = False
        with open(path, encoding="utf-8") as fh:
            for line in fh:
                if FENCE_RE.match(line):
                    in_fence = not in_fence
                    continue
                if in_fence:
                    continue
                m = HEADING_RE.match(line)
                if m:
                    s = slug(m.group(1))
                    n = counts.get(s, 0)
                    found.add(s if n == 0 else f"{s}-{n}")
                    counts[s] = n + 1
        _anchor_cache[path] = found
    return _anchor_cache[path]


def main() -> int:
    broken: list[str] = []
    files = 0
    links = 0
    for dirpath, dirnames, filenames in os.walk(ROOT):
        dirnames[:] = [d for d in dirnames if d not in SKIP_DIRS]
        for fn in filenames:
            if not fn.endswith(".md"):
                continue
            files += 1
            path = os.path.join(dirpath, fn)
            relpath = os.path.relpath(path, ROOT).replace("\\", "/")
            in_fence = False
            with open(path, encoding="utf-8") as fh:
                for no, line in enumerate(fh, 1):
                    if FENCE_RE.match(line):
                        in_fence = not in_fence
                        continue
                    if in_fence:
                        continue
                    for m in LINK_RE.finditer(INLINE_CODE_RE.sub("", line)):
                        href = m.group(1)
                        if re.match(r"^[a-z][a-z0-9+.-]*:", href, re.I):
                            continue
                        links += 1
                        target, _, anchor = href.partition("#")
                        tpath = path if not target else os.path.normpath(os.path.join(dirpath, target))
                        if not os.path.exists(tpath):
                            broken.append(f"{relpath}:{no}: missing {href}")
                            continue
                        if anchor and tpath.endswith(".md") and anchor.lower() not in anchors(tpath):
                            broken.append(f"{relpath}:{no}: bad anchor {href}")
    for b in broken:
        print(b)
    print(f"{files} files, {links} relative links, {len(broken)} broken")
    return 1 if broken else 0


if __name__ == "__main__":
    sys.exit(main())
