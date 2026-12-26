"""Validates the files in changelog/. Run by CI from the repository root."""

import re
import sys
from pathlib import Path

SECTIONS = ["Features", "Changes", "Optimizations", "Bugfixes"]
FOLDER = Path("changelog")
LABELS_FILE = FOLDER / "labels.txt"
NOT_ENTRIES = [FOLDER / "README.md", LABELS_FILE]


def read_lines(path):
    return path.read_text(encoding="utf-8-sig").splitlines()


def read_labels():
    return [line.strip() for line in read_lines(LABELS_FILE) if line.strip()]


def entry_files():
    return sorted(path for path in FOLDER.iterdir() if path not in NOT_ENTRIES)


def read_entries(path, labels):
    """Returns the entries of a file as (section, text) pairs, and its problems as (line number, message) pairs."""
    entries = []
    problems = []
    section = None
    for number, line in enumerate(read_lines(path), start=1):
        line = line.rstrip()
        if not line:
            continue
        if line.startswith("#"):
            section = line.removeprefix("### ")
            if section not in SECTIONS:
                problems.append((number, f"unknown section '{section}'. Allowed: {', '.join(SECTIONS)}"))
        elif section is None:
            problems.append((number, f"'{line}' is outside a section. Start with '### ' and one of: "
                                     f"{', '.join(SECTIONS)}"))
        elif line.startswith("- "):
            entries.append((section, line))
            # A name in brackets before "(" is a Markdown link, not a label.
            label = re.match(r"- +\[([^\]]*)\](?!\()", line)
            if label and label[1] not in labels:
                problems.append((number, f"unknown label '{label[1]}'. Allowed: {', '.join(labels)}"))
        elif line.startswith("  ") and entries and entries[-1][0] == section:
            entries[-1] = (entries[-1][0], f"{entries[-1][1]}\n{line}")
        else:
            problems.append((number, f"'{line}' is not an entry. An entry starts with '- ', and its next lines with "
                                     "two spaces"))
    return entries, problems


def check():
    labels = read_labels()
    count = 0
    failed = False
    for path in entry_files():
        entries, problems = read_entries(path, labels)
        count += len(entries)
        for number, message in problems:
            failed = True
            print(f"::error file={path.as_posix()},line={number}::{path.as_posix()}:{number}: {message}")
    if failed:
        sys.exit(1)
    print(f"Changelog is valid, entries: {count}")


if __name__ == "__main__":
    if sys.argv[1:] != ["check"]:
        sys.exit("usage: changelog.py check")
    check()
