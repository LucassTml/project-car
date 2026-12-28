import io, os, glob, re, sys
from extract import ROOT, collect, esc
TEXT = ROOT + '/Assets/Resources/Text/'
LANG = ROOT + '/Tools/lang/'
def rd(p): return io.open(p, encoding='utf-8-sig').read() if os.path.exists(p) else ''
def table():
    """escaped portuguese -> escaped english, from every en*.txt"""
    t = {}
    for f in sorted(glob.glob(TEXT + 'en*.txt')):
        for l in rd(f).split('\n'):
            if '\t' in l: k, v = l.rstrip('\r').split('\t', 1); t[k] = v
    return t
def skipped(): return set(l for l in rd(LANG + 'skip.tsv').split('\n') if l)
def pending():
    """[(escaped pt, source)] without English, in source order"""
    t, s = table(), skipped()
    return [(esc(k), f) for k, f in collect().items() if esc(k) not in t and esc(k) not in s]
def area(f): return f.split('/')[0].lower()
def put(path, lines):
    with io.open(path, 'a', encoding='utf-8', newline='\n') as w:
        for l in lines: w.write(l + '\n')
