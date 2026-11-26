"""Build a local copy of bench.html with a fake artifact database wired in.

The real one cannot be driven from here - a browser pane is not signed in to claude.ai -
and the behaviour that keeps going wrong is the restore: what the page does in the seconds
before the saved results arrive, and whether it reads the snapshot correctly when they do.

THE STUB MIMICS THE PUBLISHED CONTRACT, NOT THIS PAGE'S ASSUMPTIONS. That distinction is
the whole value of it. The first version of this harness handed the snapshot callback a
plain array of {id, data} objects, because that is what the page expected - so it passed
while the real page was broken twice over. The contract (db.d.ts in the artifact
capabilities skill) says the callback receives a QuerySnapshot: an object with `docs`, and
each document's body behind a `data()` METHOD, with `metadata.fromCache`. If the page is
wrong about either, `for (const d of docs)` throws on a non-iterable or every status reads
undefined, and with no error callback the failure is silent.

Scenarios:

  restore   use("db") resolves after 2.5s, then a snapshot carrying the dump   (the normal case)
  silent    use("db") resolves, and the store never answers at all             (the 10s timeout)
  dead      the subscription fails with a terminal error                       (the error callback)
  none      no window.claude at all                                            (a file opened off disk)

usage: python harness.py <bench.html> <dbdump/results dir> <out.html> [scenario]
"""
import glob
import io
import json
import os
import sys

BENCH = sys.argv[1]
DUMP = sys.argv[2]
OUT = sys.argv[3]
SCENARIO = sys.argv[4] if len(sys.argv) > 4 else 'restore'

SCENARIOS = ('restore', 'silent', 'dead', 'none')
if SCENARIO not in SCENARIOS:
    raise SystemExit('scenario must be one of %s' % ', '.join(SCENARIOS))

docs = []
for path in sorted(glob.glob(os.path.join(DUMP, '*.json'))):
    key = os.path.splitext(os.path.basename(path))[0]
    docs.append({'id': key, 'body': json.load(io.open(path, encoding='utf-8'))})

STUB = """<script>
var RAW = %(docs)s;
var SCENARIO = "%(scenario)s";

// A QuerySnapshot as db.d.ts defines it: docs, size, empty, docChanges(), metadata - and
// each document's body behind data(), not as a property.
function snapshot()
{
    var made = RAW.map(function (row)
    {
        return {
            id: row.id,
            exists: true,
            data: function () { return row.body; },
            metadata: { fromCache: false, hasPendingWrites: false }
        };
    });
    return {
        docs: made,
        size: made.length,
        empty: made.length === 0,
        docChanges: function () { return []; },
        metadata: { fromCache: false, hasPendingWrites: false }
    };
}

var FAKE = {
    collection: function ()
    {
        return {
            doc: function ()
            {
                return { set: function () { return Promise.resolve(); } };
            },
            get: function ()
            {
                if (SCENARIO === "restore") { return Promise.resolve(snapshot()); }
                if (SCENARIO === "dead") { return Promise.reject({ code: "revoked", message: "gone" }); }
                return new Promise(function () {});          // silent: never settles
            },
            onSnapshot: function (next, onError)
            {
                if (SCENARIO === "restore") { setTimeout(function () { next(snapshot()); }, 50); }
                if (SCENARIO === "dead")
                {
                    setTimeout(function () { onError({ code: "revoked", message: "gone" }); }, 50);
                }
                return function () {};
            }
        };
    }
};

if (SCENARIO !== "none")
{
    window.claude = {
        use: function (name)
        {
            return new Promise(function (resolve)
            {
                setTimeout(function () { resolve(name === "db" ? FAKE : null); }, 2500);
            });
        }
    };
}
</script>
"""

stub = STUB % {'docs': json.dumps(docs), 'scenario': SCENARIO}

html = io.open(BENCH, encoding='utf-8').read()
anchor = '<script>\nconst GROUPS'
if anchor not in html:
    raise SystemExit('could not find the page script in %s' % BENCH)

io.open(OUT, 'w', encoding='utf-8', newline='\n').write(html.replace(anchor, stub + anchor, 1))
print('%s written: scenario %r, %d stubbed documents' % (OUT, SCENARIO, len(docs)))
