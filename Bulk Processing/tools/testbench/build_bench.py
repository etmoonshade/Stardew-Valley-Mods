"""Build the test-bench page from TESTING.md.

The checklist lives in TESTING.md, in the repo, where it can be diffed and reviewed. The
page is a rendering of it with tick boxes and notes. Generating one from the other is the
whole point: two hand-maintained copies of ninety-odd test items would disagree within a
week, and the disagreement would be invisible.

Reads the item text, the group headings and the per-item status straight out of the
markdown:

    ## A. Loading                       -> a group
    - [ ] **1.** ^some-key text         -> an item
    - [x] **2.** ^some-key text         -> an item already confirmed
    - [!] **3.** ^some-key text         -> an item that failed

About the "^some-key" markers
-----------------------------
Results are saved against the KEY, never against the item number. The numbers move:
inserting one test renumbers every test after it, and that has already happened once -
adding the detected-stack-size item shifted everything from 78 upwards, which silently
repointed every saved result in that range at a different test.

A key is assigned the first time an item is seen, written back into TESTING.md so it sits
next to the test it belongs to, and never changed afterwards. Renumbering and rewording
are then both free. Changing a key by hand is what loses a result, so don't.

usage: python build_bench.py [<repo root>] [out.html]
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
# "representative" is a judgement.
#
# Named by STABLE KEY, not by number, for the same reason results are. Numbers here were
# silently wrong once: inserting the loading-ceiling item shifted everything from 79 up,
# and a list reading [.., 93] went on validating cleanly while pointing at the test that
# had moved into 93's place. The numbers the page shows are looked up from these.
SMOKE = [
    'nothing-about-vanilla-machines',
    'each-machine-appears-twice',
    'furnace-ore-bars-out',
    'keg',
    'large-egg-gives-two',
    'large-egg-goes-back',
    'requirebars-off-drops-bar',
    'three-cp-options-gone',
    'detect-reads-raised-limit',
    'corrupt-one-machines-json',
]

GROUP_RE = re.compile(r'^##\s+([A-Z]\d?)\.\s+(.*)$')
ITEM_RE = re.compile(r'^-\s+\[([ x!])\]\s+\*\*(\d+)\.\*\*\s+(.*)$')
KEY_RE = re.compile(r'^\^([a-z0-9][a-z0-9-]*)\s+(.*)$')

# Words too generic to identify a test, dropped when inventing a key from its opening
# words.
# Articles and prepositions only. Negations stay: "with the recipe known" and "with the
# recipe NOT known" are adjacent tests, and dropping the "not" would collapse them into
# the same key.
NOISE = {'a', 'an', 'the', 'and', 'is', 'are', 'it', 'its', 'in', 'on', 'of', 'to', 'at',
         'with', 'this', 'that', 'from', 'for', 'by', 'as', 'be'}

# The italic "*Confirmed ...*" note appended to a passing item. Cut before slugifying, or
# a key ends up recording the date it was ticked rather than what it tests.
NOTE_RE = re.compile(r'\*(Confirmed|Answered).*', re.S)


def slugify(text, taken):
    """Invent a stable key from an item's opening words."""
    plain = NOTE_RE.sub('', text)
    plain = re.sub(r'[`*_]', '', plain).lower()
    words = [w for w in re.findall(r'[a-z0-9]+', plain) if w not in NOISE]
    base = '-'.join(words[:4])[:44].strip('-') or 'item'

    key = base
    n = 2
    while key in taken:
        key = '%s-%d' % (base, n)
        n += 1

    taken.add(key)
    return key


def parse(path):
    """Groups, items and per-item status, in file order, plus the raw lines."""
    groups = []
    current = None
    item = None
    pending_note = []
    lines = []

    def flush():
        if item is not None:
            item['text'] = re.sub(r'\s+', ' ', ' '.join([item['text']] + pending_note)).strip()

    for raw in io.open(path, encoding='utf-8').read().split('\n'):
        line = raw.rstrip()
        lines.append(line)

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

            text = found.group(3).strip()
            keyed = KEY_RE.match(text)
            item = {
                'id': int(found.group(2)),
                'status': {' ': 'open', 'x': 'pass', '!': 'fail'}[found.group(1)],
                'text': keyed.group(2).strip() if keyed else text,
                'key': keyed.group(1) if keyed else None,
                'line': len(lines) - 1,
            }
            current['items'].append(item)
            continue

        # A line that looks like a checklist item but does not parse is a mistake, not
        # prose - "**19a.**" was written once and silently vanished from the page, because
        # the number has to be a number. Numbers are free to change now that results are
        # keyed by name, so there is no reason to invent one.
        if line.lstrip().startswith('- [') and not found:
            raise SystemExit('line %d looks like an item but does not parse: %s'
                             % (len(lines), line.strip()[:70]))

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
    return [g for g in groups if g['items']], lines


def assign_keys(groups, lines, path):
    """Give any item without a key one, and write it back into the markdown.

    Written back rather than kept in a sidecar file, so the key sits beside the test it
    belongs to and nobody can renumber the list without seeing them.
    """
    taken = set(i['key'] for g in groups for i in g['items'] if i['key'])
    added = []

    for group in groups:
        for item in group['items']:
            if item['key']:
                continue

            item['key'] = slugify(item['text'], taken)
            at = item['line']
            marker = '**%d.**' % item['id']
            head, sep, tail = lines[at].partition(marker)
            if not sep:
                raise SystemExit('could not place a key on line %d' % (at + 1))

            lines[at] = '%s%s ^%s%s' % (head, marker, item['key'], tail)
            added.append((item['id'], item['key']))

    if added:
        io.open(path, 'w', encoding='utf-8', newline='\n').write('\n'.join(lines))
        print('assigned %d new keys:' % len(added))
        for number, key in added:
            print('  %3d  ^%s' % (number, key))
        print()

    return added


def main():
    groups, lines = parse(SOURCE)
    assign_keys(groups, lines, SOURCE)

    ids = [item['id'] for g in groups for item in g['items']]
    if len(ids) != len(set(ids)):
        duplicated = sorted(set(i for i in ids if ids.count(i) > 1))
        raise SystemExit('duplicate item numbers in TESTING.md: %s' % duplicated)
    if ids != sorted(ids):
        raise SystemExit('item numbers are out of order in TESTING.md')

    keys = [item['key'] for g in groups for item in g['items']]
    if len(keys) != len(set(keys)):
        duplicated = sorted(set(k for k in keys if keys.count(k) > 1))
        raise SystemExit('duplicate stable keys in TESTING.md: %s' % duplicated)

    unknown = [k for k in SMOKE if k not in keys]
    if unknown:
        raise SystemExit('SMOKE names keys that do not exist: %s' % unknown)

    # The template works in numbers, so look them up here rather than teaching it keys.
    smoke_ids = sorted(item['id'] for g in groups for item in g['items'] if item['key'] in SMOKE)

    confirmed = [item['key'] for g in groups for item in g['items'] if item['status'] == 'pass']
    failed = [item['key'] for g in groups for item in g['items'] if item['status'] == 'fail']

    payload = [
        {
            'key': g['key'],
            'title': g['title'],
            'items': [{'id': i['id'], 'key': i['key'], 'text': i['text']} for i in g['items']],
        }
        for g in groups
    ]

    template = io.open(TEMPLATE, encoding='utf-8').read()
    for name, value in (('GROUPS', payload), ('KEY', smoke_ids), ('CONFIRMED', confirmed)):
        marker = '/*__%s__*/[]/*__END__*/' % name
        if marker not in template:
            raise SystemExit('template is missing the %s marker' % name)
        template = template.replace(marker, json.dumps(value, ensure_ascii=True, indent=None))

    template = template.replace('<!--__SHORTCUTS__-->', '')

    io.open(OUT, 'w', encoding='utf-8', newline='\n').write(template)

    print('%d items in %d groups -> %s' % (len(ids), len(groups), OUT))
    print('  confirmed: %s' % (', '.join(confirmed) or 'none'))
    print('  failed:    %s' % (', '.join(failed) or 'none'))
    print()
    print('seed for the artifact database (ArtifactData batch):')
    print(json.dumps(
        [{'id': k, 'status': 'pass'} for k in confirmed]
        + [{'id': k, 'status': 'fail'} for k in failed],
        indent=None))


if __name__ == '__main__':
    main()
