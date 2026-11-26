"""Build the test-bench page from TESTING.md.

The checklist lives in TESTING.md, in the repo, where it can be diffed and reviewed. The
page is a rendering of it with tick boxes and notes. Generating one from the other is the
whole point: two hand-maintained copies of 95 test items would disagree within a week, and
the disagreement would be invisible.

Reads the item text, the group headings and the per-item status straight out of the
markdown:

    ## A. Loading                 -> a group
    - [ ] **1.** text             -> an item
    - [x] **2.** text             -> an item already confirmed
    - [!] **3.** text             -> an item that failed

usage: python build_bench.py <repo root> [out.html]
"""
import io
import json
import os
import re
import sys

ROOT = sys.argv[1] if len(sys.argv) > 1 else '../..'
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), 'bench.html')

HERE = os.path.dirname(os.path.abspath(__file__))
TEMPLATE = os.path.join(HERE, 'template.html')
SOURCE = os.path.join(ROOT, 'TESTING.md')

# One per subsystem, for the smoke-test filter. Chosen rather than derived, because
# "representative" is a judgement; checked against the parsed ids so a renumber cannot
# leave this pointing at the wrong tests.
SMOKE = [7, 10, 18, 31, 36, 41, 55, 67, 74, 92]

GROUP_RE = re.compile(r'^##\s+([A-Z]\d?)\.\s+(.*)$')
ITEM_RE = re.compile(r'^-\s+\[([ x!])\]\s+\*\*(\d+)\.\*\*\s+(.*)$')


def parse(path):
    """Groups, items and per-item status, in file order."""
    groups = []
    current = None
    item = None
    pending_note = []

    def flush():
        if item is not None:
            item['text'] = re.sub(r'\s+', ' ', ' '.join([item['text']] + pending_note)).strip()

    for raw in io.open(path, encoding='utf-8').read().split('\n'):
        line = raw.rstrip()

        heading = GROUP_RE.match(line)
        if heading:
            flush()
            item = None
            pending_note[:] = []
            current = {'key': heading.group(1), 'title': heading.group(2).strip(), 'items': []}
            groups.append(current)
            continue

        found = ITEM_RE.match(line)
        if found:
            flush()
            pending_note[:] = []
            if current is None:
                raise SystemExit('item %s appears before any group heading' % found.group(2))
            item = {
                'id': int(found.group(2)),
                'status': {' ': 'open', 'x': 'pass', '!': 'fail'}[found.group(1)],
                'text': found.group(3).strip(),
            }
            current['items'].append(item)
            continue

        # A continuation line belongs to the item above it. Anything else - prose between
        # items, the status key, the gaps section - is left out of the page, which carries
        # its own.
        if item is not None and line.startswith('      '):
            pending_note.append(line.strip())
        elif line.strip() == '' or line.startswith('#') or line.startswith('---'):
            flush()
            item = None
            pending_note[:] = []

    flush()
    return [g for g in groups if g['items']]


def main():
    groups = parse(SOURCE)

    ids = [item['id'] for g in groups for item in g['items']]
    if len(ids) != len(set(ids)):
        duplicated = sorted({i for i in ids if ids.count(i) > 1})
        raise SystemExit('duplicate item numbers in TESTING.md: %s' % duplicated)
    if ids != sorted(ids):
        raise SystemExit('item numbers are out of order in TESTING.md')

    unknown = [i for i in SMOKE if i not in ids]
    if unknown:
        raise SystemExit('SMOKE names items that do not exist: %s' % unknown)

    confirmed = [item['id'] for g in groups for item in g['items'] if item['status'] == 'pass']
    failed = [item['id'] for g in groups for item in g['items'] if item['status'] == 'fail']

    payload = [
        {
            'key': g['key'],
            'title': g['title'],
            'items': [{'id': i['id'], 'text': i['text']} for i in g['items']],
        }
        for g in groups
    ]

    template = io.open(TEMPLATE, encoding='utf-8').read()
    for name, value in (('GROUPS', payload), ('KEY', SMOKE), ('CONFIRMED', confirmed)):
        marker = '/*__%s__*/[]/*__END__*/' % name
        if marker not in template:
            raise SystemExit('template is missing the %s marker' % name)
        template = template.replace(marker, json.dumps(value, ensure_ascii=True, indent=None))

    template = template.replace('<!--__SHORTCUTS__-->', '')

    io.open(OUT, 'w', encoding='utf-8', newline='\n').write(template)

    print('%d items in %d groups -> %s' % (len(ids), len(groups), OUT))
    print('  confirmed: %s' % (', '.join(str(i) for i in confirmed) or 'none'))
    print('  failed:    %s' % (', '.join(str(i) for i in failed) or 'none'))
    print()
    print('seed for the artifact database (ArtifactData batch):')
    print(json.dumps(
        [{'id': str(i), 'status': 'pass'} for i in confirmed]
        + [{'id': str(i), 'status': 'fail'} for i in failed],
        indent=None))


if __name__ == '__main__':
    main()
