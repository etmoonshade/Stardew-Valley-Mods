"""Delete one item from TESTING.md and renumber everything after it.

Numbers in that file are not all item numbers - capacities, stack sizes and day counts
are written in bold too, and "10 / 25 / 50 / **99**" must not become 98. So every
candidate is classified and EVERY DECISION IS PRINTED, both the rewrites and the
refusals, because a silent misclassification here is a cross-reference that points at
the wrong test and nothing would ever catch it.

usage: python renumber.py <TESTING.md> <item number to drop> [--write]
"""
import io
import re
import sys

BOLD = re.compile(r'\*\*(\d+)\*\*')
PLAIN = re.compile(r'\b([Ii]tems?)\s+(\d+)\b')
HEADER = re.compile(r'^(- \[[ x!-]\] \*\*)(\d+)(\.\*\* \^)')

# An item reference either has the word "item" shortly before it, or continues a list
# that did - "items **135** and **136**".
NEAR_ITEM = re.compile(r'\b[Ii]tems?\b[^.]{0,40}$', re.S)
CONTINUES = re.compile(r'\*\*\d+\*\*(?:,|\s+and)\s*$', re.S)


def main():
    path = sys.argv[1]
    drop = int(sys.argv[2])
    write = '--write' in sys.argv

    text = io.open(path, encoding='utf-8', newline='').read()
    newline = '\r\n' if '\r\n' in text else '\n'
    lines = text.split(newline)

    # ---- cut the item's own block: its header line and every line until the next item,
    # heading or horizontal rule.
    start = None
    for i, line in enumerate(lines):
        header = HEADER.match(line)
        if header and int(header.group(2)) == drop:
            start = i
            break

    if start is None:
        sys.exit(f'no item **{drop}.** in {path}')

    end = start + 1
    while end < len(lines):
        line = lines[end]
        if HEADER.match(line) or line.startswith('## ') or line.strip() == '---':
            break
        end += 1

    print(f'dropping item {drop}: lines {start + 1}-{end} ({end - start} lines)')
    for line in lines[start:end]:
        print('  - ' + line.strip()[:92])

    kept = lines[:start] + lines[end:]

    # ---- renumber the item headers
    moved = 0

    def renumber(match):
        nonlocal moved
        n = int(match.group(2))
        if n <= drop:
            return match.group(0)
        moved += 1
        return match.group(1) + str(n - 1) + match.group(3)

    kept = [HEADER.sub(renumber, line) for line in kept]
    print(f'\nrenumbered {moved} item headers')

    # ---- rewrite the cross-references, over the whole text so a reference that wraps
    # across two lines is still seen as one.
    body = newline.join(kept)
    decisions = []

    def bold(match):
        n = int(match.group(1))
        before = body[:match.start()]
        why = ('near "item"' if NEAR_ITEM.search(before)
               else 'continues a list' if CONTINUES.search(before)
               else None)

        context = re.sub(r'\s+', ' ', body[max(0, match.start() - 70):match.end() + 25]).strip()

        if why is None:
            decisions.append(('kept  ', n, 'not an item reference', context))
            return match.group(0)
        if n <= drop:
            decisions.append(('kept  ', n, f'{why}, but at or below {drop}', context))
            return match.group(0)

        decisions.append((f'-> {n - 1:<3}', n, why, context))
        return f'**{n - 1}**'

    def plain(match):
        n = int(match.group(2))
        context = re.sub(r'\s+', ' ', body[max(0, match.start() - 40):match.end() + 40]).strip()
        if n <= drop:
            decisions.append(('kept  ', n, 'plain, at or below ' + str(drop), context))
            return match.group(0)
        decisions.append((f'-> {n - 1:<3}', n, 'plain "item N"', context))
        return f'{match.group(1)} {n - 1}'

    body = BOLD.sub(bold, body)
    body = PLAIN.sub(plain, body)

    print('\nevery number considered:')
    for verdict, n, why, context in decisions:
        print(f'  {verdict}  {n:<4} {why:<34} {context[:84]}')

    if write:
        io.open(path, 'w', encoding='utf-8', newline='').write(body)
        print(f'\nwritten: {path}')
    else:
        print('\n(dry run; pass --write to apply)')


main()
