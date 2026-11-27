"""Write the test bench's results back into TESTING.md.

build_bench.py goes one way: TESTING.md -> bench.html -> the published page. The page then
saves what you tick into the artifact's own database, keyed by the ^stable-key beside each
item, and nothing carried that back. So TESTING.md drifted behind the actual testing - 13
items marked confirmed in the file against 31 passing in the database. This closes the loop.

The database is read with the ArtifactData tool, not by this script, because it is Claude's
to reach rather than a local service. Dump it first:

    ArtifactData  action: list  collection: results  out_dir: <somewhere>
      url: https://claude.ai/artifact/ApQ57hU5s11vbtThcsFm6i

which writes one <key>.json per item, then:

    python apply_results.py ../../TESTING.md <somewhere>/results

Status only. The database wins, including when it turns a tick back off, and every change
is printed.

NOTES ARE NOT WRITTEN. The italic "*Confirmed ...*" lines in TESTING.md are hand-written
prose that explains what was actually observed, and a script that merged a one-word web
note into them would do more harm than the typing it saves. Any note in the database that
is not already somewhere in the file is printed instead, to be folded in by hand.
"""
import glob
import io
import json
import os
import re
import sys

# "skip" is the page's N/A button: an item that cannot be checked here at all, which is
# not the same answer as a failure and must not be counted as one.
MARKER = {'pass': 'x', 'fail': '!', 'skip': '-', 'open': ' '}
ITEM = re.compile(r'^(- \[)([ x!-])(\] \*\*\d+\.\*\* \^)([a-z0-9][a-z0-9-]*)(.*)$')


def read_results(source):
    """{key: {status, note}} from a dump directory or a single JSON file."""
    results = {}

    if os.path.isdir(source):
        for path in sorted(glob.glob(os.path.join(source, '*.json'))):
            key = os.path.splitext(os.path.basename(path))[0]
            results[key] = json.load(io.open(path, encoding='utf-8'))
        return results

    loaded = json.load(io.open(source, encoding='utf-8'))
    if isinstance(loaded, dict):
        return loaded

    # The list shape build_bench.py prints as its seed.
    for row in loaded:
        results[row['id']] = row
    return results


def main():
    if len(sys.argv) < 3:
        raise SystemExit('usage: python apply_results.py <TESTING.md> <results dir or json>')

    path, source = sys.argv[1], sys.argv[2]
    results = read_results(source)
    text = io.open(path, encoding='utf-8').read()
    lines = text.split('\n')

    seen = set()
    changes = []

    for i, line in enumerate(lines):
        found = ITEM.match(line)
        if not found:
            continue

        key = found.group(4)
        if key not in results:
            continue

        seen.add(key)
        status = (results[key].get('status') or 'open').lower()
        if status not in MARKER:
            print('  ?? %s has an unknown status %r, left alone' % (key, status))
            continue

        was, now = found.group(2), MARKER[status]
        if was == now:
            continue

        lines[i] = found.group(1) + now + found.group(3) + key + found.group(5)
        changes.append((key, was, now))

    if changes:
        io.open(path, 'w', encoding='utf-8', newline='\n').write('\n'.join(lines))

    print('%d items in the database, %d matched an item in %s' % (len(results), len(seen), path))
    print()

    if changes:
        print('changed:')
        for key, was, now in changes:
            print('  [%s] -> [%s]  %s' % (was, now, key))
    else:
        print('nothing to change; the file already agrees with the database.')

    orphans = sorted(set(results) - seen)
    if orphans:
        print()
        print('IN THE DATABASE BUT NOT IN THE FILE - a renamed or deleted item, and the')
        print('result is now stranded. Check each one before assuming it is junk:')
        for key in orphans:
            print('  %s (%s)' % (key, results[key].get('status')))

    notes = [(k, (results[k].get('note') or '').strip()) for k in sorted(seen)]
    notes = [(k, n) for k, n in notes if n and n.lower() != 'confirmed.' and n not in text]
    if notes:
        print()
        print('NOTES TO FOLD IN BY HAND (not written by this script):')
        for key, note in notes:
            print('  %s: %s' % (key, note))


if __name__ == '__main__':
    main()
