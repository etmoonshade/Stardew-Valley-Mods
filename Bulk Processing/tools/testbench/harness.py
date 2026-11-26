"""Build a local copy of bench.html with a fake, deliberately slow artifact database.

The real one cannot be reached from here - the browser pane is not signed in to claude.ai -
and the behaviour under test is exactly what happens in the seconds before the saved
results arrive. So stub it: claude.use("db") resolves after 2.5s, and the snapshot lands
50ms later carrying the real dump of the live collection.

usage: python harness.py <bench.html> <dbdump/results dir> <out.html>
"""
import glob
import io
import json
import os
import sys

BENCH, DUMP, OUT = sys.argv[1], sys.argv[2], sys.argv[3]

docs = []
for path in sorted(glob.glob(os.path.join(DUMP, '*.json'))):
    key = os.path.splitext(os.path.basename(path))[0]
    docs.append({'id': key, 'data': json.load(io.open(path, encoding='utf-8'))})

stub = """<script>
var DOCS = %s;
var FAKE = {
    collection: function ()
    {
        return {
            doc: function () { return { set: function () { return Promise.resolve(); } }; },
            onSnapshot: function (fn) { setTimeout(function () { fn(DOCS); }, 50); }
        };
    }
};
window.claude = {
    use: function (name)
    {
        return new Promise(function (resolve)
        {
            setTimeout(function () { resolve(name === "db" ? FAKE : null); }, 2500);
        });
    }
};
</script>
""" % json.dumps(docs)

html = io.open(BENCH, encoding='utf-8').read()
anchor = '<script>\nconst GROUPS'
assert anchor in html, 'could not find the page script'
html = html.replace(anchor, stub + anchor, 1)

io.open(OUT, 'w', encoding='utf-8', newline='\n').write(html)
print('%s written with %d stubbed documents' % (OUT, len(docs)))
