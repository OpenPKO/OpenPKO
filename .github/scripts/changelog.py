"""Checks the files in changelog/ and moves them into CHANGELOG.md. Run by GitHub Actions from the repository root."""

import re
import sys
from pathlib import Path

SECTIONS = ["Features", "Changes", "Optimizations", "Bugfixes"]
CHANGELOG = Path("CHANGELOG.md")
FOLDER = Path("changelog")
LABELS_FILE = FOLDER / "labels.txt"
NOT_ENTRIES = [FOLDER / "README.md", LABELS_FILE]
NOTHING_TO_RELEASE = 3


def read_lines(path):
    return path.read_text(encoding="utf-8-sig").splitlines()


def read_labels():
    return [line.strip() for line in read_lines(LABELS_FILE) if line.strip()]


def entry_files():
    return sorted(path for path in FOLDER.iterdir() if path not in NOT_ENTRIES)


def parse_entries(numbered_lines, labels):
    """Returns the entries as (section, text) pairs, and the problems as (line number, message) pairs."""
    entries = []
    problems = []
    section = None
    for number, line in numbered_lines:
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


def print_problems(path, problems):
    for number, message in problems:
        print(f"::error file={path.as_posix()},line={number}::{path.as_posix()}:{number}: {message}")


def read_waiting_entries(files):
    """Returns the entries of all files, or stops the script if a file has a problem."""
    labels = read_labels()
    waiting = []
    failed = False
    for path in files:
        entries, problems = parse_entries(enumerate(read_lines(path), start=1), labels)
        waiting += entries
        print_problems(path, problems)
        failed = failed or bool(problems)
    if failed:
        sys.exit(1)
    return waiting


def find_version(lines, version):
    """Returns the start and the end of a version in the lines of CHANGELOG.md, or None."""
    headings = [index for index, line in enumerate(lines) if line.startswith("## ")]
    for start, end in zip(headings, headings[1:] + [len(lines)]):
        if lines[start].split()[1] == f"v{version}":
            return start, end
    return None


def read_version(lines, start, end):
    """Returns the entries of a version, or stops the script if it has a problem."""
    entries, problems = parse_entries(enumerate(lines[start + 1:end], start=start + 2), read_labels())
    if problems:
        print_problems(CHANGELOG, problems)
        sys.exit(1)
    return entries


def format_entries(entries):
    blocks = []
    for section in SECTIONS:
        texts = [text for entry_section, text in entries if entry_section == section]
        if texts:
            blocks.append("\n".join([f"### {section}", "", *texts]))
    return "\n\n".join(blocks)


def cut_entries(entries, max_length, link):
    """Returns the text of the entries. A text over the maximum length is cut after an entry and ends with the link."""
    text = format_entries(entries)
    kept = sorted(entries, key=lambda entry: SECTIONS.index(entry[0]))
    while len(text) > max_length and kept:
        kept.pop()
        text = "\n\n".join(part for part in [format_entries(kept), f"[Full changelog]({link})"] if part)
    return text


def check():
    entries = read_waiting_entries(entry_files())
    print(f"Changelog is valid, entries: {len(entries)}")


def release(version, date):
    files = entry_files()
    waiting = read_waiting_entries(files)
    lines = read_lines(CHANGELOG)
    found = find_version(lines, version)
    if found:
        start, end = found
        entries = read_version(lines, start, end) + waiting
    elif waiting:
        start = end = next((index for index, line in enumerate(lines) if line.startswith("## ")), len(lines))
        entries = waiting
    else:
        print(f"There are no waiting entries, and {CHANGELOG} has no v{version}", file=sys.stderr)
        sys.exit(NOTHING_TO_RELEASE)
    parts = ["\n".join(lines[:start]), f"## v{version} ({date})", format_entries(entries), "\n".join(lines[end:])]
    text = "\n\n".join(part.strip("\n") for part in parts if part.strip("\n"))
    CHANGELOG.write_text(text + "\n", encoding="utf-8", newline="\n")
    for path in files:
        path.unlink()


def print_text(version, max_length=None, link=None):
    lines = read_lines(CHANGELOG)
    found = find_version(lines, version)
    if not found:
        sys.exit(f"{CHANGELOG} has no v{version}")
    entries = [(section, re.sub(r"\n +(?! |[-*+] )", " ", text)) for section, text in read_version(lines, *found)]
    print(format_entries(entries) if max_length is None else cut_entries(entries, max_length, link))


if __name__ == "__main__":
    match sys.argv[1:]:
        case ["check"]:
            check()
        case ["release", version, date]:
            release(version, date)
        case ["text", version]:
            print_text(version)
        case ["text", version, max_length, link]:
            print_text(version, int(max_length), link)
        case _:
            sys.exit("usage: changelog.py check | release <version> <date> | text <version> [<max length> <link>]")
