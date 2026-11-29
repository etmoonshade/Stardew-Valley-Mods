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
    - [-] **4.** ^some-key text         -> an item that cannot be checked here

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

# Two letters, because TESTING.md ran out of alphabet: section AA went in on 2026-11-29.
GROUP_RE = re.compile(r'^##\s+([A-Z]{1,2}\d?)\.\s+(.*)$')

# A "## <something>." heading that GROUP_RE does not take. Worth saying out loud: an
# unmatched heading is not skipped, it is SWALLOWED - its items land silently in the
# previous section, which is what "AA" did on its first run here and is the same class of
# quiet loss as the blank-line truncation this generator had before.
HEADINGLIKE_RE = re.compile(r'^##\s+(\S+)\.\s+\S')
ITEM_RE = re.compile(r'^-\s+\[([ x!-])\]\s+\*\*(\d+)\.\*\*\s+(.*)$')

# The tick-box characters, and the only place the set is written down.
STATUS = {' ': 'open', 'x': 'pass', '!': 'fail', '-': 'skip'}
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

# A markdown table's |---|---| rule, which carries no content of its own. A dash is
# required so that a row of genuinely empty cells - "| x | | |" - is kept as a row.
SEPARATOR_RE = re.compile(r'^\|[\s:|-]*-[\s:|-]*\|$')


def cells(row):
    """The cells of one markdown table row."""
    return [c.strip() for c in row.strip().strip('|').split('|')]


def blocks(body):
    """An item's body, grouped into paragraphs and tables.

    Everything past the first blank line inside an item. The lead run before that blank
    line stays in the item's one-line text, where it has always been, so this only adds
    what used to be thrown away.

    THROWN AWAY IS LITERAL. A blank line used to end the item, and every indented line
    after it matched nothing and was dropped in silence - 269 lines across 19 items,
    including the whole Detect / Clamp / No-limit matrix in item 80, the ceiling table in
    item 20, and the four-row table in item 110 that the item's own text promises. The
    page had never shown any of it.

    Blocks rather than one flattened string, because the thing most often dropped was a
    table, and a table run through the old `re.sub(r'\\s+', ' ')` would come out as a wall
    of pipe characters - worse than the nothing it replaced.
    """
    out = []
    buf = []

    def take():
        if not buf:
            return

        if buf[0].startswith('|'):
            rows = [cells(line) for line in buf if not SEPARATOR_RE.match(line)]
            head = rows[0] if rows else []
            out.append({
                'table': {
                    # A header row of nothing but empty cells is a spacer rather than a
                    # header, so the page is told not to draw it as one.
                    'head': head if any(head) else None,
                    'rows': rows[1:],
                }
            })
        else:
            out.append({'p': re.sub(r'\s+', ' ', ' '.join(buf)).strip()})

        buf[:] = []

    for line in body:
        if not line:
            take()
            continue

        # A table begins and ends a block on its own, with no blank line needed, because
        # that is how they are written in TESTING.md.
        if buf and line.startswith('|') != buf[0].startswith('|'):
            take()

        buf.append(line)

    take()
    return out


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
    pending_body = []
    seen_blank = [False]
    lines = []

    def flush():
        if item is not None:
            item['text'] = re.sub(r'\s+', ' ', ' '.join([item['text']] + pending_note)).strip()
            item['body'] = blocks(pending_body)

    def reset():
        pending_note[:] = []
        pending_body[:] = []
        seen_blank[0] = False

    for raw in io.open(path, encoding='utf-8').read().split('\n'):
        line = raw.rstrip()
        lines.append(line)

        heading = GROUP_RE.match(line)
        if heading:
            flush()
            item = None
            reset()
            current = {'key': heading.group(1), 'title': heading.group(2).strip(), 'items': []}
            groups.append(current)
            continue

        nearly = HEADINGLIKE_RE.match(line)
        if nearly:
            print('WARNING: "' + line.strip() + '" looks like a section heading but is not '
                  'one, so its items would be filed under the section above it',
                  file=sys.stderr)

        found = ITEM_RE.match(line)
        if found:
            flush()
            reset()
            if current is None:
                raise SystemExit('item %s appears before any group heading' % found.group(2))

            text = found.group(3).strip()
            keyed = KEY_RE.match(text)
            item = {
                'id': int(found.group(2)),
                'status': STATUS[found.group(1)],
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
        if item is None:
            continue

        if line.startswith('      '):
            # Before the first blank line the text is the item's one-line summary, which
            # is where it has always gone. After it, the shape matters - see blocks().
            (pending_body if seen_blank[0] else pending_note).append(line.strip())
        elif not line.strip():
            # A BLANK LINE NO LONGER ENDS THE ITEM. It used to, which quietly dropped
            # every table and every second paragraph in the file. What ends an item is a
            # heading, a rule, the next item, or unindented prose - all of which are
            # unambiguous, where a blank line between an item and its own table is not.
            if seen_blank[0]:
                pending_body.append('')
            seen_blank[0] = True
        else:
            flush()
            item = None
            reset()

    flush()
    return [g for g in groups if g['items']], lines


def read_gaps(lines):
    """The bullets under "## Known gaps", as list items.

    Generated rather than written into the template, because the template's hand-kept copy
    had already drifted: TESTING.md dropped the line about another mod's items once
    section N started covering them, and the page went on claiming it was untested. Two
    copies of anything in this file disagree eventually - that is the reason the page is
    generated at all.
    """
    bullets = []
    inside = False

    for line in lines:
        if line.startswith('#'):
            inside = line.strip().lower() == '## known gaps'
            continue
        if not inside:
            continue
        if line.startswith('- '):
            bullets.append(line[2:].strip())
        elif line.startswith('  ') and line.strip() and bullets:
            bullets[-1] += ' ' + line.strip()

    def markup(text):
        out = text.replace('&', '&amp;').replace('<', '&lt;').replace('>', '&gt;')
        out = re.sub(r'`([^`]+)`', r'<code>\1</code>', out)
        out = re.sub(r'\*\*([^*]+)\*\*', r'<strong>\1</strong>', out)
        return out

    return ''.join('<li>%s</li>' % markup(b) for b in bullets)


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

    # Every already-answered item, so the page opens showing what the file records. This
    # used to be the passing ones only: a failed or unanswerable item was computed here,
    # printed to the console and then never put in the page, so it opened as untouched.
    seeded = {
        item['key']: item['status']
        for g in groups for item in g['items'] if item['status'] != 'open'
    }
    by_status = {
        name: [k for k, v in seeded.items() if v == name]
        for name in ('pass', 'fail', 'skip')
    }

    payload = [
        {
            'key': g['key'],
            'title': g['title'],
            'items': [
                {'id': i['id'], 'key': i['key'], 'text': i['text'], 'body': i.get('body') or []}
                for i in g['items']
            ],
        }
        for g in groups
    ]

    template = io.open(TEMPLATE, encoding='utf-8').read()
    for name, value, empty in (('GROUPS', payload, '[]'), ('KEY', smoke_ids, '[]'), ('SEEDED', seeded, '{}')):
        marker = '/*__%s__*/%s/*__END__*/' % (name, empty)
        if marker not in template:
            raise SystemExit('template is missing the %s marker' % name)
        template = template.replace(marker, json.dumps(value, ensure_ascii=True, indent=None, sort_keys=True))

    gaps = read_gaps(lines)
    if not gaps:
        raise SystemExit('no bullets found under "## Known gaps" in TESTING.md')
    marker = '/*__GAPS__*/<li>none</li>/*__END__*/'
    if marker not in template:
        raise SystemExit('template is missing the GAPS marker')
    template = template.replace(marker, gaps)

    template = template.replace('<!--__SHORTCUTS__-->', '')

    io.open(OUT, 'w', encoding='utf-8', newline='\n').write(template)

    # Reported because this was silently zero until 2026-11-28, and a count is the only
    # way anyone would notice it going back to zero.
    bodied = [i for g in groups for i in g['items'] if i.get('body')]
    tables = sum(1 for i in bodied for b in i['body'] if 'table' in b)

    print('%d items in %d groups -> %s' % (len(ids), len(groups), OUT))
    print('  with a body: %d items, %d blocks of which %d are tables'
          % (len(bodied), sum(len(i['body']) for i in bodied), tables))
    print('  confirmed: %d' % len(by_status['pass']))
    print('  failed:    %s' % (', '.join(by_status['fail']) or 'none'))
    print('  cannot be tested: %s' % (', '.join(by_status['skip']) or 'none'))
    print('  not yet run: %d' % (len(ids) - len(seeded)))
    print()
    print('seed for the artifact database (ArtifactData batch):')
    print(json.dumps([{'id': k, 'status': v} for k, v in sorted(seeded.items())], indent=None))


if __name__ == '__main__':
    main()
