"""Fetch CC0 assets from Poly Haven into the game.
  python Tools/ph.py tex <name> ...            -> Assets/Resources/Tex/<name>_d/_n/_arm.jpg (1k)
  python Tools/ph.py model <name>[:maxtris] .. -> Assets/Resources/Props/<name>.fbx + textures (origin = bottom centre)
Set BLENDER to blender.exe. Downloads are cached in %TEMP%/ph_cache."""
import json,os,sys,subprocess,tempfile,urllib.request
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); CACHE=os.path.join(tempfile.gettempdir(),'ph_cache'); os.makedirs(CACHE,exist_ok=True)
def get(url,path=None):
    r=urllib.request.Request(url,headers={'User-Agent':'game-asset-fetch/1.0'})
    d=urllib.request.urlopen(r,timeout=90).read()
    if path: os.makedirs(os.path.dirname(path),exist_ok=True); open(path,'wb').write(d)
    return d
def files(n): return json.loads(get('https://api.polyhaven.com/files/'+n))
kind,names=sys.argv[1],sys.argv[2:]
if kind=='tex':
    out=os.path.join(ROOT,'Assets/Resources/Tex')
    for n in names:
        f=files(n)
        for src,suf in (('Diffuse','_d'),('nor_gl','_n'),('arm','_arm')):
            p=os.path.join(out,n+suf+'.jpg')
            if os.path.exists(p): continue
            if src not in f: print('  missing',src,n); continue
            get(f[src]['1k']['jpg']['url'],p)
        print('tex',n)
else:
    todo=[]
    for a in names:
        n,_,t=a.partition(':'); d=os.path.join(CACHE,n); g=files(n)['gltf']['1k']['gltf']; p=os.path.join(d,n+'.gltf')
        if not os.path.exists(p):
            for rel,i in g['include'].items(): get(i['url'],os.path.join(d,rel))
            get(g['url'],p)
        todo.append([n,p,int(t or 6000)])
    j=os.path.join(CACHE,'todo_%d.json'%os.getpid()); json.dump(todo,open(j,'w'))
    r=subprocess.run([os.environ['BLENDER'],'-b','--factory-startup','--python',os.path.join(ROOT,'Tools','ph_blender.py'),'--',j,os.path.join(ROOT,'Assets/Resources/Props')],capture_output=True,text=True)
    print('\n'.join(l for l in (r.stdout+r.stderr).splitlines() if l.startswith('prop') or 'Error' in l or 'Traceback' in l or 'File "' in l))
