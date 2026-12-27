"""Keep C# snippets in the chapters identical to the tested code in samples/.

A chapter names the code it shows:

    <!-- sample: tests/Shop.UnitTests/PayrollTests.cs::Hours_above_forty -->

The part after :: is a type or member name (a prefix is enough). Without it, the whole file is used.

    python -I scripts/sync_snippets.py           refresh the snippets
    python -I scripts/sync_snippets.py --check   only report differences (used in CI)
"""
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
MARK = re.compile(r"^<!-- sample: (?P<path>[^:\s]+)(?:::(?P<name>\w+))? -->\n(?:```csharp\n.*?^```\n)?", re.M | re.S)


def extract(path: str, name: str | None) -> str:
    lines = (ROOT / "samples" / path).read_text(encoding="utf-8").splitlines()
    if name is None:
        return "\n".join(lines).strip()
    declared = [re.search(r"^\s*(?:public|internal|private|protected|static)\b[^=;(]*?\b(\w+)(?:<[^>()]*>)?\s*(?:[(:{]|=>|$)", line)
                for line in lines]
    names = {i: match[1] for i, match in enumerate(declared) if match}
    found = [i for i, n in names.items() if n == name] or [i for i, n in names.items() if n.startswith(name)]
    if len(found) > 1:  # a type and its constructor share a name: take the type
        found = [i for i in found if re.search(r"\b(class|record|struct|interface|enum)\b", lines[i])]
    if len(found) != 1:
        raise SystemExit(f"'{name}' matches {len(found)} members in {path}")
    start = found[0]
    first = start
    while first > 0 and re.match(r"\s*(\[|//)", lines[first - 1]):
        first -= 1
    depth, last = 0, start
    for last in range(start, len(lines)):
        depth += sum(lines[last].count(c) for c in "({[") - sum(lines[last].count(c) for c in ")}]")
        if depth == 0 and lines[last].rstrip().endswith((";", "}")):
            break
    block = lines[first:last + 1]
    indent = min(len(line) - len(line.lstrip()) for line in block if line.strip())
    return "\n".join(line[indent:] for line in block)


def main() -> None:
    check, count, stale = "--check" in sys.argv, 0, []
    for page in sorted(ROOT.rglob("*.md")):
        text = page.read_text(encoding="utf-8")

        def fill(match: re.Match) -> str:
            nonlocal count
            count += 1
            marker = match.group(0).split("\n", 1)[0]
            return f"{marker}\n```csharp\n{extract(match['path'], match['name'])}\n```\n"

        updated = MARK.sub(fill, text)
        if updated != text:
            stale.append(page.relative_to(ROOT).as_posix())
            if not check:
                page.write_text(updated, encoding="utf-8", newline="\n")
    print(f"{count} snippets, {len(stale)} pages {'out of date' if check else 'updated'}")
    for page in stale:
        print("  " + page)
    sys.exit(1 if check and stale else 0)


if __name__ == "__main__":
    main()
