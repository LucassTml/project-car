"""Character workshop: takes CC0 VRoid models apart and builds new people from the pieces.
Everything is in Unity space (x right, y up, z forward, metres), textures are numpy float RGBA 0..1 with v pointing down.
A Part = a piece of mesh with its own texture. cast.py describes the people, build() packs one into <out>/<id>.bin + 2 PNG atlases read by Assets/Editor/GirlBaker.cs."""
import struct,json,io,os,sys,math,colorsys
import numpy as np, cv2
HERE=os.path.dirname(os.path.abspath(__file__)); SRC=os.environ.get('GIRL_SRC',os.path.join(HERE,'src')); BAKER=SRC
F=np.float32
SHORT={'D':'AvatarSample_D','Dark':'AvatarSample_D_Darkness','E':'AvatarSample_E','F':'AvatarSample_F','G':'AvatarSample_G','BF':'Base_Female','BM':'Base_Male','HF':'HairSample_Female','HM':'HairSample_Male','Fumi':'Sakurada_Fumiriya','Shino':'Sendagaya_Shino'}
# ------------------------------------------------------------------ helpers
def hexc(h): h=h.lstrip('#'); return np.array([int(h[i:i+2],16)/255 for i in (0,2,4)],F)
def lum(a): return a[...,0]*.3+a[...,1]*.59+a[...,2]*.11
def norm(v): return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-9)
def sstep(a,b,x): t=np.clip((x-a)/(b-a+1e-9),0,1); return t*t*(3-2*t)
def mix(a,b,t): return a+(b-a)*t
def blur(a,s): return cv2.GaussianBlur(a.astype(F),(0,0),s) if s>0 else a
def solid(hex,size=8,a=1): t=np.ones((size,size,4),F); t[...,:3]=hexc(hex); t[...,3]=a; return t
def resize(t,w,h): return cv2.resize(t,(int(w),int(h)),interpolation=cv2.INTER_AREA if w<t.shape[1] else cv2.INTER_CUBIC).clip(0,1)
def noise3(p,seed=0):
    """value noise on (...,3) positions"""
    i=np.floor(p).astype(np.int64); f=p-i; f=f*f*(3-2*f); r=0
    def h(x,y,z): n=(x*374761393+y*668265263+z*2147483647%1000003*73856093+seed*19349663)&0xffffffff; n=((n^(n>>13))*1274126177)&0xffffffff; return ((n^(n>>16))&0xffff)/65535.
    for dx in(0,1):
        for dy in(0,1):
            for dz in(0,1): r=r+h(i[...,0]+dx,i[...,1]+dy,i[...,2]+dz)*np.abs(1-dx-f[...,0])*np.abs(1-dy-f[...,1])*np.abs(1-dz-f[...,2])
    return r.astype(F)
def fbm(p,seed=0,o=3): return sum(noise3(p*2**k,seed+k)*.5**k for k in range(o))/sum(.5**k for k in range(o))
# ------------------------------------------------------------------ source models
class Model:
    cache={}
    def __new__(c,n):
        n=SHORT.get(n,n)
        if n not in c.cache: s=object.__new__(c); s.load(n); c.cache[n]=s
        return c.cache[n]
    def load(s,n):
        p=os.path.join(SRC,n+'.vrm'); p=p if os.path.exists(p) else os.path.join(BAKER,n+'.vrm.bytes')
        r=open(p,'rb').read(); jl=struct.unpack_from('<I',r,12)[0]; s.j=json.loads(r[20:20+jl]); s.b=r[28+jl:]; s.vrm=s.j['extensions']['VRM']; s.name=n
        ns=s.j['nodes']; s.names=[x.get('name','n%d'%i) for i,x in enumerate(ns)]; par={c:i for i,x in enumerate(ns) for c in x.get('children',[])}
        s.pos={}; s.par={}
        for i in range(len(ns)):
            a=np.zeros(3); k=i
            while k is not None: a+=np.array(ns[k].get('translation',[0,0,0])); k=par.get(k)
            s.pos[s.names[i]]=a*[1,1,-1]; s.par[s.names[i]]=s.names[par[i]] if i in par else None
        s.springs=[]; 
        for g in s.vrm['secondaryAnimation']['boneGroups']: s.springs.append(dict(stiff=g['stiffiness'],grav=g['gravityPower'],drag=g['dragForce'],rad=g['hitRadius'],roots=[s.names[b] for b in g['bones']]))
        s.imgs={}
    def acc(s,i):
        a=s.j['accessors'][i]; n=a['count']; c={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]; ty={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']]; r=np.zeros((n,c),F if ty=='<f4' else np.int64)
        def rd(bv,o,cnt,cc,t): v=s.j['bufferViews'][bv]; return np.frombuffer(s.b,t,cnt*cc,v.get('byteOffset',0)+o).reshape(cnt,cc)
        if 'bufferView' in a: r[:]=rd(a['bufferView'],a.get('byteOffset',0),n,c,ty)
        if 'sparse' in a: q=a['sparse']; ix=rd(q['indices']['bufferView'],q['indices'].get('byteOffset',0),q['count'],1,{5125:'<u4',5123:'<u2',5121:'u1'}[q['indices']['componentType']])[:,0]; r[ix]=rd(q['values']['bufferView'],q['values'].get('byteOffset',0),q['count'],c,ty)
        return r
    def img(s,i):
        if i not in s.imgs:
            v=s.j['bufferViews'][s.j['images'][i]['bufferView']]; o=v.get('byteOffset',0); a=cv2.imdecode(np.frombuffer(s.b,'u1',v['byteLength'],o),cv2.IMREAD_UNCHANGED).astype(F)/255
            if a.ndim==2: a=np.dstack([a,a,a])
            if a.shape[2]==3: a=np.dstack([a,np.ones(a.shape[:2],F)])
            s.imgs[i]=a[...,[2,1,0,3]]
        return s.imgs[i]
    def part(s,mesh,key,targets=False):
        """all triangles of the materials whose name contains key"""
        for me,nd in [(s.j['meshes'][n['mesh']],n) for n in s.j['nodes'] if 'mesh' in n]:
            if not me['name'].startswith(mesh): continue
            tr=[]; pr0=None; im=None
            for pr in me['primitives']:
                mt=s.vrm['materialProperties'][pr['material']]
                if key in mt['name'] or (key=='HAIR' and 'HAIR' in mt['name']): tr.append(s.acc(pr['indices'])[:,0].reshape(-1,3)); pr0=pr0 or pr; im=im if im is not None else s.j['textures'][mt['textureProperties']['_MainTex']]['source']
            if not tr: continue
            at=pr0['attributes']; T=np.concatenate(tr)[:,[0,2,1]]; jn=[s.names[x] for x in s.j['skins'][nd['skin']]['joints']]
            P=s.acc(at['POSITION'])*[1,1,-1]; N=s.acc(at['NORMAL'])*[1,1,-1]; J=s.acc(at['JOINTS_0']); W=s.acc(at['WEIGHTS_0']).astype(F)
            p=Part(P,N,s.acc(at['TEXCOORD_0']),T,[jn[i] for i in range(len(jn))],J,W,s.img(im).copy(),src=s)
            if targets:
                names=(me['primitives'][0].get('extras') or me.get('extras'))['targetNames']; p.morph={}
                for q,t in zip(names,pr0['targets']): p.morph[q.split('Fcl_')[-1]]=s.acc(t['POSITION'])*[1,1,-1]
            return p.compact()
        return None
class Part:
    def __init__(s,P,N,UV,T,JN,J,W,tex,src=None,kind='cloth',out=1.,name=''):
        s.P=np.asarray(P,np.float64); s.N=norm(np.asarray(N,np.float64)); s.UV=np.asarray(UV,np.float64); s.T=np.asarray(T,np.int64); s.JN=list(JN); s.J=np.asarray(J,np.int64); s.W=np.asarray(W,np.float64); s.W/=np.maximum(s.W.sum(1,keepdims=True),1e-9); s.tex=tex; s.src=src; s.kind=kind; s.out=out; s.morph=None; s.name=name; s.dens=1.; s.ring=None; s.springs=[]; s.sec={}; s.pm=None
    def compact(s):
        u=np.unique(s.T); m=np.full(len(s.P),-1); m[u]=np.arange(len(u)); s.P,s.N,s.UV,s.J,s.W=s.P[u],s.N[u],s.UV[u],s.J[u],s.W[u]; s.T=m[s.T]
        if s.ring is not None: s.ring=s.ring[u]
        if s.morph: s.morph={k:v[u] for k,v in s.morph.items()}
        return s
    def copy(s): import copy; q=copy.copy(s); q.P,q.N,q.UV,q.T,q.J,q.W=s.P.copy(),s.N.copy(),s.UV.copy(),s.T.copy(),s.J.copy(),s.W.copy(); q.JN=list(s.JN); q.tex=s.tex; q.springs=list(s.springs); q.sec=dict(s.sec); return q
    def keep(s,mask): s.T=s.T[mask]; s.pm=None; return s.compact()
    # ---- texture painting in 3D
    def posmap(s,size=None):
        """per texel: position, normal, coverage. Lets you paint in metres instead of UVs."""
        h,w=s.tex.shape[:2]
        if s.pm is None or s.pm[0].shape[:2]!=(h,w): s.pm=raster(s.UV*[w,h],s.T,np.concatenate([s.P,s.N],1),w,h)
        a,m=s.pm; return a[...,:3],a[...,3:6],m
    def comps(s,by='P'):
        """connected pieces: label per triangle"""
        key=np.round(s.P*1e4).astype(np.int64) if by=='P' else np.round(s.UV*1e4).astype(np.int64); _,inv=np.unique(key,axis=0,return_inverse=True); inv=inv.ravel(); T=inv[s.T]; lab=np.arange(inv.max()+1)
        while True:
            m=np.minimum.reduce([lab[T[:,0]],lab[T[:,1]],lab[T[:,2]]]); n=lab.copy()
            for k in range(3): np.minimum.at(n,T[:,k],m)
            n=n[n]
            if (n==lab).all(): break
            lab=n
        return np.unique(lab[T[:,0]],return_inverse=True)[1].ravel()
def raster(xy,T,A,w,h,z=None,pad=3):
    """rasterise triangles (pixel coords xy) interpolating attributes A; z = depth buffer mode (keeps largest z). Returns (h,w,k) and mask"""
    out=np.zeros((h,w,A.shape[1]),F); m=np.zeros((h,w),bool); zb=np.full((h,w),-1e9,F) if z is not None else None
    X=xy[T]; mn=np.floor(X.min(1)-.5).astype(int); mx=np.ceil(X.max(1)+.5).astype(int); d=(X[:,1,0]-X[:,0,0])*(X[:,2,1]-X[:,0,1])-(X[:,2,0]-X[:,0,0])*(X[:,1,1]-X[:,0,1])
    for t in range(len(T)):
        if abs(d[t])<1e-9: continue
        x0,y0=max(mn[t,0],0),max(mn[t,1],0); x1,y1=min(mx[t,0],w-1),min(mx[t,1],h-1)
        if x1<x0 or y1<y0: continue
        gx=np.arange(x0,x1+1)+.5; gy=(np.arange(y0,y1+1)+.5)[:,None]; a,b,c=X[t]
        w1=((gx-a[0])*(c[1]-a[1])-(c[0]-a[0])*(gy-a[1]))/d[t]; w2=((b[0]-a[0])*(gy-a[1])-(gx-a[0])*(b[1]-a[1]))/d[t]; w0=1-w1-w2; e=-1e-3; k=(w0>=e)&(w1>=e)&(w2>=e)
        if not k.any(): continue
        if z is not None: zz=w0*z[T[t,0]]+w1*z[T[t,1]]+w2*z[T[t,2]]; k&=zz>zb[y0:y1+1,x0:x1+1]; zb[y0:y1+1,x0:x1+1][k]=zz[k]
        out[y0:y1+1,x0:x1+1][k]=(w0[...,None]*A[T[t,0]]+w1[...,None]*A[T[t,1]]+w2[...,None]*A[T[t,2]])[k]; m[y0:y1+1,x0:x1+1]|=k
    if z is not None: return out,m,zb
    for _ in range(pad): out,m=dilate(out,m)
    return out,m
def dilate(a,m):
    k=np.ones((3,3),F); c=cv2.filter2D(m.astype(F),-1,k,borderType=cv2.BORDER_CONSTANT); s=cv2.filter2D(a*m[...,None].astype(F),-1,k,borderType=cv2.BORDER_CONSTANT); s=s if s.ndim==3 else s[...,None]; n=(~m)&(c>.5); a=a.copy(); a[n]=s[n]/c[n][:,None]; return a,m|n
# ------------------------------------------------------------------ fitting between bodies
LIMB={}; 
for S in 'LR':
    LIMB.update({f'J_Bip_{S}_UpperLeg':(1,f'J_Bip_{S}_LowerLeg'),f'J_Bip_{S}_LowerLeg':(1,f'J_Bip_{S}_Foot'),f'J_Bip_{S}_Foot':(2,f'J_Bip_{S}_ToeBase'),f'J_Bip_{S}_ToeBase':(2,None),f'J_Bip_{S}_Shoulder':(0,f'J_Bip_{S}_UpperArm'),f'J_Bip_{S}_UpperArm':(0,f'J_Bip_{S}_LowerArm'),f'J_Bip_{S}_LowerArm':(0,f'J_Bip_{S}_Hand'),f'J_Bip_{S}_Hand':(0,f'J_Bip_{S}_Middle1')})
    for fn in ('Thumb','Index','Middle','Ring','Little'): LIMB[f'J_Bip_{S}_{fn}1']=(0,f'J_Bip_{S}_{fn}2'); LIMB[f'J_Bip_{S}_{fn}2']=(0,f'J_Bip_{S}_{fn}3'); LIMB[f'J_Bip_{S}_{fn}3']=(0,None)
LIMB.update({'J_Bip_C_Hips':(1,'J_Bip_C_Spine'),'J_Bip_C_Spine':(1,'J_Bip_C_Chest'),'J_Bip_C_Chest':(1,'J_Bip_C_UpperChest'),'J_Bip_C_UpperChest':(1,'J_Bip_C_Neck'),'J_Bip_C_Neck':(1,'J_Bip_C_Head'),'J_Bip_C_Head':(1,None)})
CHAIN=['J_Bip_C_Hips','J_Bip_C_Spine','J_Bip_C_Chest','J_Bip_C_UpperChest','J_Bip_C_Neck','J_Bip_C_Head']+[f'J_Bip_{S}_{b}' for S in 'LR' for b in ['Shoulder','UpperArm','LowerArm','Hand','UpperLeg','LowerLeg','Foot','ToeBase']+[f+str(k) for f in ('Thumb','Index','Middle','Ring','Little') for k in (1,2,3)]]
def bip(m,n):
    """nearest body bone at or above n; J_Sec_L_UpperArm style helpers count as the bone itself"""
    while n and not n.startswith('J_Bip'): n=m.par.get(n)
    return n or 'J_Bip_C_Hips'
class Space:
    """size description of one body: bone positions and cross-section radius per bone"""
    def __init__(s,m):
        s.pos={b:m.pos[b].copy() for b in CHAIN}; s.pos['J_Adj_L_FaceEye']=m.pos['J_Adj_L_FaceEye']; s.pos['J_Adj_R_FaceEye']=m.pos['J_Adj_R_FaceEye']; b=m.part('Body','Body_00_SKIN'); own=np.array([bip(m,n) for n in b.JN]); dom=own[b.J[np.arange(len(b.P)),b.W.argmax(1)]]; s.rad={}
        for k in CHAIN:
            q=b.P[dom==k]; r=np.ones(3)*.05
            if len(q)>3: r=np.sqrt(((q-s.pos[k])**2).mean(0))
            if k.startswith('J_Bip_C') : r=np.array([np.sqrt((q[:,0]**2).mean()),1,np.sqrt(((q[:,2]-q[:,2].mean())**2).mean())]) if len(q)>3 else np.ones(3)*.05
            s.rad[k]=r
        s.headr=1.
    def scaled(s,rad={},length={}):
        """a new body: rad/length = factors by short bone name (spine,chest,upperleg...), applied to both sides"""
        import copy; t=copy.deepcopy(s); f=lambda d,b: d.get(b.split('_')[-1].lower().rstrip('123'),1)
        for b in CHAIN:
            pr=PAR[b]; ax=LIMB[b][0]
            r=f(rad,b); r=np.array([r,r,r]) if np.isscalar(r) else np.array([r[0],1,r[1]]); r[ax]=1; t.rad[b]=s.rad[b]*r
            if pr:
                d=s.pos[b]-s.pos[pr]; pax=LIMB[pr][0]; pr_r=f(rad,pr); pr_r=np.array([pr_r]*3,float) if np.isscalar(pr_r) else np.array([pr_r[0],1,pr_r[1]]); k=pr_r.copy(); k[pax]=f(length,pr)
                if pr=='J_Bip_C_UpperChest' and 'Shoulder' in b: k=np.array([pr_r[0],f(length,pr),1])
                if b=='J_Bip_C_Head' or b=='J_Bip_C_Neck': k[[0,2]]=1
                t.pos[b]=t.pos[pr]+d*k
        t.headr=rad.get('head',1.)
        lo=min(t.pos['J_Bip_L_ToeBase'][1]-s.pos['J_Bip_L_ToeBase'][1],9); 
        for b in t.pos:
            if b in CHAIN: t.pos[b]=t.pos[b]-[0,lo,0]
        for e in('J_Adj_L_FaceEye','J_Adj_R_FaceEye'): t.pos[e]=t.pos['J_Bip_C_Head']+(s.pos[e]-s.pos['J_Bip_C_Head'])*t.headr
        return t
PAR={}
def _par():
    m=Model('BF')
    for b in CHAIN: p=m.par[b]; PAR[b]=p if p in CHAIN else None
def fitmap(a,b):
    """per bone: source origin, scale, target origin"""
    M={}
    for k in CHAIN:
        ax,ch=LIMB[k]; sc=b.rad[k]/np.maximum(a.rad[k],1e-4); 
        if ch: l=abs(a.pos[ch][ax]-a.pos[k][ax]); sc[ax]=abs(b.pos[ch][ax]-b.pos[k][ax])/max(l,1e-4)
        else: sc[ax]=np.mean([sc[i] for i in range(3) if i!=ax])
        if any(x in k for x in('Thumb','Index','Middle','Ring','Little')) or 'Hand' in k: u=np.linalg.norm(b.pos[k[:8]+'Middle1']-b.pos[k[:8]+'Hand'])/np.linalg.norm(a.pos[k[:8]+'Middle1']-a.pos[k[:8]+'Hand']); sc[:]=u
        if 'Foot' in k or 'Toe' in k: u=np.linalg.norm(b.pos[k[:8]+'ToeBase']-b.pos[k[:8]+'Foot'])/np.linalg.norm(a.pos[k[:8]+'ToeBase']-a.pos[k[:8]+'Foot']); sc[:]=u
        if 'Head' in k: sc[:]=b.headr/a.headr
        if 'Shoulder' in k: sc[1:]=b.rad['J_Bip_C_UpperChest'][2]/a.rad['J_Bip_C_UpperChest'][2]
        M[k]=(a.pos[k],sc,b.pos[k])
    return M
SP={}
def space(n):
    if n not in SP: SP[n]=Space(Model(n))
    return SP[n]
def fit(p,srcname,target,widen=1.):
    """re-shape a part made for srcname's body onto the target body"""
    m=p.src; M=fitmap(space(srcname),target); own=[bip(m,n) for n in p.JN]; P=np.zeros_like(p.P); N=np.zeros_like(p.N)
    for k in range(4):
        for j in np.unique(p.J[:,k]):
            q=(p.J[:,k]==j)&(p.W[:,k]>0)
            if not q.any(): continue
            o,s,t=M[own[j]]; P[q]+=((p.P[q]-o)*s*widen**(np.arange(3)!=LIMB[own[j]][0])+t)*p.W[q,k:k+1]; N[q]+=p.N[q]/s*p.W[q,k:k+1]
    p.P=P; p.N=norm(N); p.pm=None
    for n in p.JN:   # helper bones (skirt, sleeve, hood) travel with their body bone
        if n.startswith('J_Sec') and not any(x in n for x in ('Bust','_UpperArm','_LowerArm','_UpperLeg','_LowerLeg')):
            q=n
            while q and q.startswith('J_Sec'):
                b=bip(m,q); o,s,t=M[b]; p.sec[q]=((m.pos[q]-o)*s+t, m.par[q] if (m.par[q] or '').startswith('J_Sec') and not any(x in m.par[q] for x in('_UpperLeg','_LowerLeg')) else b); q=m.par[q]
            for c,pr in m.par.items():
                if pr==n and c.startswith('J_Sec') and c not in p.sec: b=bip(m,c); o,s,t=M[b]; p.sec[c]=((m.pos[c]-o)*s+t,n)
    p.springs=[dict(g,roots=[r for r in g['roots'] if r in p.sec],kind='cloth') for g in m.springs if any(r in p.sec for r in g['roots'])]
    return p
def bind(p):
    """replace helper bones we do not keep by their body bone"""
    p.JN=[n if n in p.sec or n.startswith('J_Bip') or n.startswith('H_') or n.startswith('J_Adj') else bip(p.src,n) if p.src else n for n in p.JN]; return p
# ------------------------------------------------------------------ colour
def shading(tex,s=40,strength=1.):
    """fold shading of an existing cloth texture, normalised around 1"""
    l=lum(tex); m=tex[...,3]>.5; b=blur(l*m,s)/np.maximum(blur(m.astype(F),s),1e-3); r=np.clip(l/np.maximum(b,.03),.35,1.7); return 1+(r-1)*strength
def paint(tex,col,strength=1.,s=40): t=tex.copy(); t[...,:3]=np.clip(col*shading(tex,s,strength)[...,None],0,1); return t
def ramp(l,stops):
    """grey -> colour ramp; stops [(pos,hex),...]"""
    xs=[a for a,_ in stops]; cs=np.array([hexc(c) for _,c in stops]); return np.stack([np.interp(l,xs,cs[:,k]) for k in range(3)],-1).astype(F)
# ------------------------------------------------------------------ hiding skin under clothes
def covered(body,garments,dist=.07,back=.012):
    """bool per body vertex: is there cloth right above it?"""
    O=(body.P-body.N*back).astype(F); D=body.N.astype(F); hit=np.zeros(len(O),bool)
    for g in garments:
        a=g.P[g.T[:,0]].astype(F); e1=g.P[g.T[:,1]].astype(F)-a; e2=g.P[g.T[:,2]].astype(F)-a; h,w=g.tex.shape[:2]; al=g.tex[...,3]; lo=a.min(0)-.1; hi=a.max(0)+.1; idx=np.where(((O>lo-.1)&(O<hi+.1)).all(1)&~hit)[0]
        for c in range(0,len(idx),256):
            i=idx[c:c+256]; o=O[i][:,None]; d=D[i][:,None]; pv=np.cross(d,e2[None]); det=(pv*e1).sum(-1); inv=1/np.where(np.abs(det)<1e-12,1e-12,det); tv=o-a[None]; u=(tv*pv).sum(-1)*inv; qv=np.cross(tv,e1[None]); v=(d*qv).sum(-1)*inv; t=(qv*e2).sum(-1)*inv
            k=(u>=-.01)&(v>=-.01)&(u+v<=1.01)&(t>0)&(t<dist+back); r,q=np.nonzero(k)
            if len(r)==0: continue
            uu,vv=u[r,q],v[r,q]; uv=g.UV[g.T[q,0]]*(1-uu-vv)[:,None]+g.UV[g.T[q,1]]*uu[:,None]+g.UV[g.T[q,2]]*vv[:,None]; ok=al[np.clip((uv[:,1]%1*h).astype(int),0,h-1),np.clip((uv[:,0]%1*w).astype(int),0,w-1)]>.5; hit[i[r[ok]]]=True
    return hit
def hide(body,garments,dist=.07,back=.012,erode=0):
    c=covered(body,garments,dist,back); body.P=body.P-body.N*(c*.0075)[:,None]
    _,inv=np.unique(np.round(body.P*1e4).astype(np.int64),axis=0,return_inverse=True); inv=inv.ravel(); k=np.ones(inv.max()+1,bool); np.logical_and.at(k,inv,c)
    for _ in range(erode): T=inv[body.T]; bad=~k[T].all(1); k2=k.copy(); k2[T[bad].ravel()]=False; k=k2
    return body.keep(~k[inv][body.T].all(1))
def trim(p,th=.5):
    """drop triangles that are fully cut out by the texture's alpha"""
    h,w=p.tex.shape[:2]; a=p.tex[...,3]; uv=p.UV[p.T]; ok=np.zeros(len(p.T),bool)
    for b in [(1,0,0),(0,1,0),(0,0,1),(.33,.33,.34),(.5,.5,0),(0,.5,.5),(.5,0,.5),(.6,.2,.2),(.2,.6,.2),(.2,.2,.6)]: q=(uv*np.array(b)[None,:,None]).sum(1); ok|=a[np.clip((q[:,1]%1*h).astype(int),0,h-1),np.clip((q[:,0]%1*w).astype(int),0,w-1)]>th
    return p.keep(ok)
# ------------------------------------------------------------------ atlas
def islands(p):
    """UV rectangles in use, overlapping ones merged"""
    lab=p.comps('UV'); R=[]
    for l in range(lab.max()+1): uv=p.UV[p.T[lab==l]].reshape(-1,2); R.append([*uv.min(0),*uv.max(0),{l}])
    ch=True
    while ch:
        ch=False
        for i in range(len(R)):
            for j in range(i+1,len(R)):
                a,b=R[i],R[j]; e=.004
                if a[0]<b[2]+e and b[0]<a[2]+e and a[1]<b[3]+e and b[1]<a[3]+e: R[i]=[min(a[0],b[0]),min(a[1],b[1]),max(a[2],b[2]),max(a[3],b[3]),a[4]|b[4]]; R.pop(j); ch=True; break
            if ch: break
    return lab,R
def pack(parts,size,pad=6,maxscale=1.):
    """copy the used texture rectangles of all parts into one atlas, rewrites UVs. dens = relative resolution"""
    items=[]
    for pi,p in enumerate(parts):
        h,w=p.tex.shape[:2]; lab,R=islands(p)
        for r in R: x0,y0,x1,y1=r[0]*w,r[1]*h,r[2]*w,r[3]*h; items.append(dict(p=pi,lab=lab,set=r[4],x=x0,y=y0,w=max(x1-x0,1),h=max(y1-y0,1),d=p.dens,pad=max(pad,size//72) if max(x1-x0,y1-y0)<2 else pad))
    def tryf(f):
        L=[]
        for i,it in enumerate(items): k=min(it['d']*f,maxscale*max(1,it['d'])); L.append((max(4,int(math.ceil(it['h']*k)))+it['pad']*2,max(4,int(math.ceil(it['w']*k)))+it['pad']*2,i))
        L.sort(reverse=True); sky=[(0,0,size)]; out={}
        for h,w,i in L:
            if w>size: return None
            best=None
            for s in range(len(sky)):
                x=sky[s][0]
                if x+w>size: continue
                y=max(t[1] for t in sky if t[0]<x+w and t[0]+t[2]>x)
                if y+h<=size and (best is None or (y+h,x)<best): best=(y+h,x); by=y
            if best is None: return None
            x=best[1]; out[i]=(x,by,w,h); ns=[]
            for t in sky:
                a,b=t[0],t[0]+t[2]
                if b<=x or a>=x+w: ns.append(t)
                else:
                    if a<x: ns.append((a,t[1],x-a))
                    if b>x+w: ns.append((x+w,t[1],b-x-w))
            ns.append((x,best[0],w)); sky=sorted(ns)
        return out
    lo,hi=.02,4.; best=None
    for _ in range(11):
        f=math.sqrt(lo*hi); r=tryf(f)
        if r: best=(f,r); lo=f
        else: hi=f
    f,r=best; at=np.zeros((size,size,4),F); filled=np.zeros((size,size),bool); newuv=[p.UV.copy() for p in parts]
    # vertices shared between rectangles must be split
    for pi,p in enumerate(parts):
        its=[i for i,it in enumerate(items) if it['p']==pi]; nT=p.T.copy(); extra=[]; owner=np.full(len(p.P),-1)
        for i in its:
            it=items[i]; tm=np.isin(it['lab'],list(it['set'])); 
            for t in np.unique(p.T[tm]):
                if owner[t]==-1: owner[t]=i
    for i,(x,y,w,h) in r.items():
        it=items[i]; pad=it['pad']; p=parts[it['p']]; th,tw=p.tex.shape[:2]; k=(w-2*pad)/it['w'],(h-2*pad)/it['h']; M=np.array([[k[0],0,x+pad-it['x']*k[0]],[0,k[1],y+pad-it['y']*k[1]]],np.float64)
        src=p.tex; q=max(k)
        if q<.75: # proper downsampling
            sw,sh=max(1,int(round(tw*k[0]))),max(1,int(round(th*k[1]))); src=cv2.resize(p.tex,(sw,sh),interpolation=cv2.INTER_AREA); M=np.array([[k[0]*tw/sw,0,M[0,2]],[0,k[1]*th/sh,M[1,2]]])
        o=cv2.warpAffine(src,M,(size,size),flags=cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE); at[y:y+h,x:x+w]=o[y:y+h,x:x+w]
        u=np.unique(p.T[np.isin(it['lab'],list(it['set']))]); s=(w-2*pad)/it['w'],(h-2*pad)/it['h']; newuv[it['p']][u,0]=(x+pad+(p.UV[u,0]*tw-it['x'])*s[0])/size; newuv[it['p']][u,1]=(y+pad+(p.UV[u,1]*th-it['y'])*s[1])/size
    for p,u in zip(parts,newuv): p.UV=u
    return at,f
