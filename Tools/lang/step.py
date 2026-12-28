#!/usr/bin/env python3
# Translation in chunks, without printing the English.  Run with nothing on stdin to see the first chunk of pending strings, then answer on stdin:
#   <number> <english>                 (keep {0}, [E], <tags>, \n exactly)
#   <number> <english> ~~ <new pt>     rewrites the Portuguese line in its source too (never for lines marked * = recorded voice)
# Numbers left out stay as they are (names, ids). The next chunk is printed.   step.py [chars per chunk] [area]
import sys, io, json, os, re
sys.path.insert(0, __file__.replace('\\', '/').rsplit('/', 1)[0])
from common import *
sys.stdout.reconfigure(encoding='utf-8'); sys.stdin.reconfigure(encoding='utf-8')
args = [a for a in sys.argv[1:]]
size = int(args[0]) if args else 24000
STATE = LANG + '.chunk.json'
ORDER = ['talk', 'story', 'ui', 'shop', 'cars', 'world', 'core', 'characters', 'track', 'casino', 'arcade', 'audio', 'novidades']
def speakers():
    d = {}
    for f in glob.glob(ROOT + '/Assets/Resources/Voice/_talk/*.txt'):
        for raw in rd(f).split('\n'):
            s = raw.strip()
            m = re.match(r'^(?:%\w+ )?([\w.]+)(\*?):\s*(.*?)(\s*\[[^\]]*\])?$', s)
            if m: d[esc(m.group(3))] = d.get(esc(m.group(3)), '') if m.group(3) not in d else d[esc(m.group(3))]; d[esc(m.group(3))] = (m.group(1).split('.')[0] + m.group(2))
            elif s.startswith('?'): d[esc(re.sub(r'(\s*\{[^}]*\})?(\s*\[[^\]]*\])?$', '', s.lstrip('?').strip()))] = '?'
    return d
def rewrite(old, new, src):
    if src.startswith('talk/'):
        p = ROOT + '/Assets/Resources/Voice/_talk/' + src[5:]
    else: p = ROOT + '/Assets/Scripts/' + src
    s = io.open(p, encoding='utf-8', newline='').read()
    if not src.startswith('talk/'): old, new = old.replace('"', '\\"'), new.replace('"', '\\"')
    if old not in s: return False
    io.open(p, 'w', encoding='utf-8', newline='').write(s.replace(old, new)); return True
ans = '' if sys.stdin.isatty() else sys.stdin.read()
if ans.strip() and os.path.exists(STATE):
    chunk = json.load(io.open(STATE, encoding='utf-8'))
    got = {}; bad = []; changed = 0; sp = speakers()
    for l in ans.split('\n'):
        m = re.match(r'^(\d+) (.*)$', l.rstrip())
        if not m or int(m.group(1)) >= len(chunk): continue
        got[int(m.group(1))] = m.group(2)
    out = {}; skip = []
    for i, (k, f) in enumerate(chunk):
        if i not in got: skip.append(k); continue
        en = got[i]; pt = k
        if ' ~~ ' in en:
            en, new = en.split(' ~~ ', 1)
            if sp.get(k, '').endswith('*') or not rewrite(k, new, f): bad.append('%d not rewritten' % i)
            else:
                pt = new; changed += 1; put(LANG + 'rewritten.tsv', [k + '\t' + new + '\t' + f])
        ph = lambda x: sorted(re.findall(r'\{\d+\}', x))
        if ph(pt) != ph(en): bad.append('%d placeholders' % i); continue
        out.setdefault(area(f), []).append(pt + '\t' + en)
    for a, lines in out.items(): put(TEXT + 'en_%s.txt' % a, lines)
    put(LANG + 'skip.tsv', skip)
    os.remove(STATE)
    print('ok %d, kept %d, rewritten %d %s' % (sum(map(len, out.values())), len(skip), changed, ' '.join(bad)))
p = pending()
p.sort(key=lambda x: (ORDER.index(area(x[1])) if area(x[1]) in ORDER else 99, x[1]))
if len(args) > 1: p = [x for x in p if area(x[1]) == args[1]]
chunk = []; n = 0; last = None; sp = speakers() if p and p[0][1].startswith('talk/') else {}
for k, f in p:
    if n + len(k) > size and chunk: break
    if f != last: print('== ' + f); last = f
    w = sp.get(k, '')
    print('%d %s%s' % (len(chunk), (w + ': ' if f.startswith('talk/') and w != '?' else '? ' if w == '?' else ''), k))
    chunk.append((k, f)); n += len(k) + 8
json.dump(chunk, io.open(STATE, 'w', encoding='utf-8'))
print('-- %d pending' % len(p))
