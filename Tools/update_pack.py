"""Update files for the in-game "Atualizar" button.
  python -I Tools/update_pack.py <game folder> <version> <out folder> <base url of the release> [notes file]
Every file is cut into pieces at places that depend only on its content, so two versions share most pieces even when data moves.
Writes <game folder>/versao.json (what this copy consists of), <out>/versao.json (the same, for the download page) and <out>/<name>.pack (all pieces, one after another).
The game compares its own list with the new one and downloads only the pieces it does not have."""
import sys, os, re, json, hashlib, zlib, datetime, concurrent.futures as cf
import numpy as np
MIN, MAX, BITS, STEP = 1 << 16, 1 << 20, 18, 1 << 23
pool = cf.ThreadPoolExecutor(8)      # numpy, sha256 and zlib all let other threads run
def hits_in(a, s):
    b = a[max(0, s - 7):min(len(a), s + STEP)]
    if len(b) < 8: return np.zeros(0, int)
    h = np.zeros(len(b) - 7, np.uint64)
    for k in range(8): h *= np.uint64(0x100000001B3); h ^= b[k:len(b) - 7 + k]
    h *= np.uint64(0x9E3779B97F4A7C15); h >>= np.uint64(64 - BITS); return np.nonzero(h == 77)[0] + max(0, s - 7) + 8
def cuts(d):
    """offsets where pieces end"""
    a = np.frombuffer(d, np.uint8); n = len(a); hits = np.unique(np.concatenate([np.zeros(0, int)] + list(pool.map(lambda s: hits_in(a, s), range(0, n, STEP))))); out = []; p = 0
    while p < n:
        i = np.searchsorted(hits, p + MIN); e = int(hits[i]) if i < len(hits) else n; e = min(e, p + MAX, n); out.append((p, e)); p = e
    return out
def pieces(path):
    d = open(path, 'rb').read(); m = memoryview(d); whole = pool.submit(lambda: hashlib.sha256(d).hexdigest()); c = cuts(d); hs = list(pool.map(lambda q: hashlib.sha256(m[q[0]:q[1]]).hexdigest()[:20], c)); return whole.result(), len(d), [(h, m[a:b]) for h, (a, b) in zip(hs, c)]
def squeeze(raw):
    z = zlib.compressobj(6, zlib.DEFLATED, -15); c = z.compress(raw) + z.flush(); return c if len(c) < len(raw) * .96 else raw
def files(root):
    for r, _, fs in os.walk(root):
        for f in sorted(fs):
            p = os.path.join(r, f); q = os.path.relpath(p, root).replace('\\', '/')
            if q != 'versao.json' and not q.startswith('atualizacao/') and 'DoNotShip' not in q and 'BackUpThisFolder' not in q: yield q, p
if __name__ == '__main__':
    root, ver, out, base = sys.argv[1:5]; notes = open(sys.argv[5], encoding='utf-8').read().strip() if len(sys.argv) > 5 else ''
    os.makedirs(out, exist_ok=True); name = 'ProjectB-Car-%s.pack' % ver; seen = {}; pos = 0; fl = []
    with open(os.path.join(out, name), 'wb') as pack:
        for q, p in sorted(files(root)):
            sha, n, cs = pieces(p)
            new = {}
            for h, raw in cs:
                if h not in seen and h not in new: new[h] = raw
            for h, c in zip(new, pool.map(squeeze, new.values())): pack.write(c); seen[h] = (pos, len(c)); pos += len(c)
            # copies that are updated from 12.0 or older keep their old file name, so the list always uses that one (Updater.Lo turns it round)
            q = re.sub(r'^Project B-Car(\.exe$|_Data/)', r'OficinaKawaii\1', q); fl.append({'p': q, 'n': n, 's': sha, 'c': ' '.join('%s:%d:%d:%d' % (h, len(raw), *seen[h]) for h, raw in cs)})
    m = {'version': ver, 'date': datetime.date.today().isoformat(), 'notes': notes, 'pack': base.rstrip('/') + '/' + name, 'size': pos, 'files': fl}; t = json.dumps(m, ensure_ascii=False)
    for d in (root, out): open(os.path.join(d, 'versao.json'), 'w', encoding='utf-8', newline='\n').write(t)
    print('%d files, %d pieces, pack %.0f MB, list %.0f KB' % (len(fl), len(seen), pos / 1e6, len(t) / 1e3))
