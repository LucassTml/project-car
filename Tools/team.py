"""Share work between helper copies of the project and the main one. Run from your own copy.
  python Tools/team.py pull   get everybody else's published files      python Tools/team.py push   type-check, then publish yours"""
import os,sys,shutil,fnmatch,subprocess,hashlib,json
HERE=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); C=json.load(open(os.path.join(HERE,'Tools','team.json'))); ME=open(os.path.join(HERE,'me.txt')).read().strip(); MAIN=C['main']
SHARE=['Assets/Resources/Props/','Assets/Resources/Tex/','Assets/Resources/Models/','Assets/Resources/Shaders/','Assets/Resources/Pic/','Assets/Resources/Audio/','Tools/']
SCAN=['Assets','Packages','ProjectSettings','Tools']; TOP=['build.sh','typecheck.sh','cam.sh','selftest.sh','BRIEF.md']
def lp(p): return '\\\\?\\'+os.path.abspath(p) if os.name=='nt' else p
def owner(rel):
    b=rel[:-5] if rel.endswith('.meta') else rel
    for n,pats in C['own'].items():
        if any(fnmatch.fnmatch(b,p) for p in pats): return n
    return None
def walk(root):
    out={}
    for s in SCAN:
        for d,_,fs in os.walk(lp(os.path.join(root,s))):
            for f in fs: p=os.path.join(d,f); out[os.path.relpath(p,lp(root)).replace('\\','/')]=p
    for f in TOP:
        if os.path.exists(os.path.join(root,f)): out[f]=os.path.join(root,f)
    return out
def same(a,b): return os.path.getsize(a)==os.path.getsize(b) and open(a,'rb').read()==open(b,'rb').read()
def cp(a,root,rel): q=lp(os.path.join(root,rel.replace('/',os.sep))); os.makedirs(os.path.dirname(q),exist_ok=True); shutil.copy2(a,q)
def pull():
    m,h=walk(MAIN),walk(HERE); n=0
    for r,p in m.items():
        if owner(r)==ME or '__pycache__' in r: continue
        if r not in h or not same(p,h[r]): cp(p,HERE,r); n+=1
    print('pulled',n,'files')
def push():
    pull(); r=subprocess.run(['bash','typecheck.sh'],cwd=HERE,capture_output=True,text=True).stdout
    if 'error' in r: print(r+'\nNOT pushed: fix the errors first (if they are only in files you do not own, tell the main agent).'); sys.exit(1)
    m,h=walk(MAIN),walk(HERE); n=[]
    for f,p in h.items():
        if '__pycache__' in f: continue
        o=owner(f); new=o is None and f not in m and any(f.startswith(s) for s in SHARE)
        if o==ME or new:
            if f not in m or not same(p,m[f]): cp(p,MAIN,f); n.append(f)
        elif f in m and not same(p,m[f]): print('  ignored, not yours:',f)
        elif f not in m and not f.endswith('.meta'): print('  ignored, new file outside your area:',f)
    for f in m:
        if owner(f)==ME and f not in h: os.remove(m[f]); print('  removed',f)
    print('pushed',len(n),'files'); print('\n'.join('  '+x for x in n if not x.endswith('.meta'))[:3000])
{'pull':pull,'push':push}[sys.argv[1]]()
