"""Faces, hair, clothes and the final export. See kit.py."""
from kit import *
import kit
kit._par()
# ------------------------------------------------------------------ skin
def tone(tex,hexv,ref=(.965,.84,.755)):
    """recolour painted skin (keeps pinks and shadows)"""
    c=hexc(hexv); r=np.array(ref,F); t=tex.copy(); l=np.clip(t[...,:3]/r,0,1.25); d=lum(c[None])[0]; g=mix(1.0,1.25,np.clip((.75-d)/.5,0,1)); t[...,:3]=np.clip(l**g*c,0,1); return t
# ------------------------------------------------------------------ face
FACEKEYS=['Blink','Blink_L','Blink_R','A','I','U','E','O','Joy','Fun','Angry','Sorrow','Surprised']
def warp_face(P,o,c):
    """reshape: P relative to head bone o; c = dict of factors"""
    q=P-o; y=q[:,1]; ey=c['_eye'][1]-o[1]; z=q[:,2]
    j=c.get('jaw',1); k=sstep(ey-.015,ey-.095,y); q[:,0]*=1+(j-1)*k
    ch=c.get('cheek',0); k=np.exp(-((y-(ey-.045))/.022)**2)*np.clip(np.abs(q[:,0])/.05,0,1); q[:,0]*=1+ch*k; q[:,2]+=ch*.03*k*np.clip(z/.08,0,1)
    cn=c.get('chin',0); k=sstep(ey-.05,ey-.1,y)*np.clip(z/.04,0,1); q[:,1]-=cn*k
    e=c.get('eye',1); ew=c.get('eyew',e); f=np.clip(z/.05,0,1)
    if e!=1 or ew!=1:
        for s in(-1,1):
            ex=c['_eye'][0]*0+s*abs(c['_eye'][0]-o[0]); dx,dy=q[:,0]-ex,y-ey; k=np.exp(-((dx/.034)**2+(dy/.034)**2)**2)*f; q[:,0]+=dx*(ew-1)*k; q[:,1]+=dy*(e-1)*k
    t=c.get('tilt',0)
    if t: k=np.exp(-((y-ey)/.03)**2)*f*(np.abs(q[:,0])>.008); q[:,1]+=t*(np.abs(q[:,0])-.035)*k
    n=c.get('nose',0); k=np.exp(-(q[:,0]/.009)**2-((y-(ey-.035))/.014)**2)*f; q[:,2]+=n*k
    return q+o
def iris(tex,c1,c2,c3=None,pupil='1a1020',style='',size=1024):
    """draw both irises: c1 top, c2 bottom, c3 glow. style: '', star, cat, soft, ring"""
    h=size//2; al=cv2.resize(tex[...,3],(size,h),interpolation=cv2.INTER_CUBIC); out=np.zeros((h,size,4),F); c1,c2=hexc(c1),hexc(c2); c3=hexc(c3) if c3 else np.clip(c2*1.25+.18,0,1)
    n,lab,st,ce=cv2.connectedComponentsWithStats((al>.5).astype(np.uint8)); 
    for i in range(1,n):
        x,y,w,hh,a=st[i]
        if a<200: continue
        cx,cy=x+w/2,y+hh/2; yy,xx=np.mgrid[0:h,0:size].astype(F); u=(xx+.5-cx)/(w/2); v=(yy+.5-cy)/(hh/2); r=np.sqrt(u*u+v*v); m=1-sstep(.97,1.03,r)
        t=sstep(-.62,.62,v); col=c1*.80*(1-t)[...,None]+np.clip(c2*1.06,0,1)*t[...,None]
        an=np.arctan2(v,u); st1=.5+.5*np.sin(an*21+np.sin(an*6)*2); st2=.5+.5*np.sin(an*47+1.3*np.sin(an*9)); col=col*(1+(.20*(st1-.5)+.10*(st2-.5))*sstep(.38,.62,r)*(1-sstep(.86,.95,r)))[...,None]
        g=np.exp(-((u/.70)**2+((v-.60)/.42)**2)*1.2); col=mix(col,c3,(g*.92)[...,None])                                  # lower light pool
        g=np.exp(-(((r-.74)/.10)**2))*sstep(-.25,.6,v); col=mix(col,np.clip(c3*1.1+.12,0,1),(g*.55)[...,None])
        pc=mix(hexc(pupil),c1*.42,.45); pr=np.sqrt((u/(.17 if style=='cat' else .30))**2+((v+.05)/(.5 if style=='cat' else .37))**2); pk=1-sstep(.78,1.10,pr); col=mix(col,pc,(pk*.92)[...,None]); col=mix(col,c3,(np.exp(-((pr-1.22)/.12)**2)*.32)[...,None])
        if style=='star':
            a5=np.cos(an*4); sr=r/(.16+.2*np.maximum(a5,0)**3); col=mix(col,np.array([1,.97,.85],F),((1-sstep(.8,1.05,sr))*.9)[...,None])
        if style=='ring': col=mix(col,np.clip(c3+.15,0,1),(np.exp(-((r-.54)/.05)**2)*.62)[...,None])
        if style=='flower': pt=.30+.13*np.cos(an*5); col=mix(col,np.clip(c3+.1,0,1),(np.exp(-((r-pt)/.045)**2)*.8)[...,None])
        if style=='cross': k=np.minimum(np.abs(u)/.07+np.abs(v+.05)/.34,np.abs(v+.05)/.07+np.abs(u)/.34); col=mix(col,np.array([1,1,1],F),((1-sstep(.8,1.2,k))*.85)[...,None])
        edge=sstep(.84,.99,r); col=mix(col,c1*.26,(edge*.88)[...,None]); col=mix(col,c1*.20,(sstep(-.30,-1.0,v)*.62)[...,None])        # lid shadow
        rf=np.exp(-(((u+.10)/.62)**2+((v+.52)/.20)**2)**2); col=mix(col,np.clip(c2*.5+np.array([.50,.55,.66],F),0,1),(rf*.42)[...,None])      # sky in the upper half
        b=np.exp(-(((u-.40)/.20)**2+((v-.42)/.12)**2)); col=mix(col,np.ones(3,F),(b*.55)[...,None])
        q=m[...,None]; out[...,:3]=out[...,:3]*(1-q)+np.clip(col,0,1)*q; out[...,3]=np.maximum(out[...,3],m)
    f=out[...,3]>.02; c,_=out[...,:3],0; 
    for _ in range(2): c2_,f2=dilate(out[...,:3],f); out[...,:3]=c2_; f=f2
    return out
def highlights(tex,kind='big',size=1024,tint='ffffff'):
    h=size//2; al=cv2.resize(tex[...,3],(size,h)); out=np.zeros((h,size,4),F); out[...,:3]=hexc(tint); yy,xx=np.mgrid[0:h,0:size].astype(F); n,lab,st,ce=cv2.connectedComponentsWithStats((al>.4).astype(np.uint8)); big=[(st[i][4],ce[i]) for i in range(1,n) if st[i][4]>30]
    if not big: return resize(tex,size,h)
    big=sorted(big,key=lambda q:-q[0]); L=[min((c for _,c in big if c[0]<size/2),key=lambda c:c[1],default=None),min((c for _,c in big if c[0]>=size/2),key=lambda c:c[1],default=None)]
    def el(cx,cy,rx,ry,a=1,rot=0): c,s=math.cos(rot),math.sin(rot); u=(xx-cx)*c+(yy-cy)*s; v=-(xx-cx)*s+(yy-cy)*c; out[...,3]=np.maximum(out[...,3],a*(1-sstep(.86,1.08,np.sqrt((u/rx)**2+(v/ry)**2))))
    k=size/1024
    for c in L:
        if c is None: continue
        x,y=c
        if kind=='big': el(x-2*k,y+2*k,33*k,41*k,1,.35); el(x+62*k,y+100*k,17*k,19*k,.95); el(x-10*k,y+72*k,8*k,9*k,.8); el(x+44*k,y+6*k,6*k,7*k,.8)
        elif kind=='soft': el(x,y,29*k,34*k,.97,.3); el(x+58*k,y+92*k,14*k,15*k,.8); el(x-10*k,y+66*k,6*k,7*k,.7)
        elif kind=='sharp': el(x,y+2*k,34*k,20*k,1,-.35); el(x+58*k,y+94*k,15*k,10*k,.9,-.3); el(x-8*k,y+50*k,7*k,6*k,.8)
        elif kind=='dull': el(x,y,17*k,15*k,.75)
    return out
def recol(tex,hexv,dark=.0,size=None):
    """recolour a lash/brow/line texture, keep alpha"""
    t=tex.copy(); l=lum(t); c=hexc(hexv); t[...,:3]=np.clip(c*(1-dark+dark*l)[...,None],0,1); return t
def face(model,tgt,skin,eyes,brow,line='2a1a22',shape={},paint_fn=None,lash=True,hl='big',iris_style='',linefrom=None,browfrom=None,pupil='1a1020',mouth='b8505a',res=1024,blush=None,smooth_n=.72,eyewhite='fbf7fa',clean=None):
    """-> list of face parts sharing one set of morphs"""
    m=Model(model); male=m.name in('Base_Male','HairSample_Male','Sakurada_Fumiriya'); out=[]
    for key,kind in (('Face_00_SKIN','face'),('FaceMouth','mouth'),('EyeWhite','white'),('EyeIris','iris'),('EyeHighlight','hl'),('FaceEyeline','line'),('FaceEyelash','lash'),('FaceBrow','brow')):
        p=m.part('Face',key,True)
        if p is None: continue
        if kind=='lash' and not lash: continue
        p.name=kind; p.kind='face' if kind=='face' else 'eye'; p.out=1 if kind=='face' else 0; t=p.tex
        if kind in('line','brow','lash'):
            f={'line':linefrom,'lash':linefrom,'brow':browfrom}[kind]
            if f: q=Model(f).part('Face',{'line':'FaceEyeline','lash':'FaceEyelash','brow':'FaceBrow'}[kind]); t=q.tex if q is not None else t*0
        if kind=='iris': e=(eyes+(None,None))[:3] if isinstance(eyes,tuple) else (eyes,eyes,None); t=iris(t,e[0],e[1],e[2],pupil,iris_style)
        if kind=='hl': t=highlights(t,hl)
        if kind=='line': t=recol(resize(t,1024,256),line,.35); 
        if kind=='lash': t=recol(resize(t,1024,256),line,.3)
        if kind=='brow': t=recol(resize(t,1024,256),brow,.25)
        if kind=='white': l=lum(t); t=t.copy(); t[...,:3]=hexc(eyewhite)*np.clip(l/max(l.max(),.01),.6,1)[...,None]
        if kind=='mouth': t=t.copy()
        if kind=='face' and (clean or m.name=='AvatarSample_F' and clean is None): t=Model('BF').part('Face','Face_00_SKIN').tex
        if kind=='face': t=tone(resize(t,res,res),skin) 
        p.tex=t; out.append(p)
    hd=m.pos['J_Bip_C_Head']; ip=m.part('Face','EyeIris').P; ip=ip[ip[:,0]<0]; eye=(ip.min(0)+ip.max(0))/2; sh=dict(shape); sh['_eye']=eye
    if not male and sh.get('eye',1)>.95: sh['eyew']=sh.get('eyew',sh.get('eye',1))*1.045; sh['eye']=sh.get('eye',1)*1.09
    th=tgt.pos['J_Bip_C_Head']; s=tgt.headr*sh.get('scale',1)
    for p in out:
        P0=p.P.copy(); P1=warp_face(P0.copy(),hd,sh)
        ex={}
        for g in m.vrm['blendShapeMaster']['blendShapeGroups']:
            if not g['binds']: continue
            nm=g['name'] if g['name'] in FACEKEYS else {'a':'A','i':'I','u':'U','e':'E','o':'O','blink':'Blink','joy':'Joy','angry':'Angry','sorrow':'Sorrow','fun':'Fun','blink_l':'Blink_L','blink_r':'Blink_R'}.get(g['presetName'],g['name'])
            if nm not in FACEKEYS: continue
            D=np.zeros_like(P0); ks=list(p.morph)
            allk=(m.j['meshes'][g['binds'][0]['mesh']]); tn=(allk['primitives'][0].get('extras') or allk['extras'])['targetNames']
            for b in g['binds']: D+=p.morph[tn[b['index']].split('Fcl_')[-1]]*b['weight']/100
            ex[nm]=D
        find=lambda k: next((v for q,v in p.morph.items() if q.upper()==k.upper()),None)
        for nm,k in (('EyeJoy','EYE_Joy'),('MouthFun','MTH_Fun'),('MouthDown','MTH_Down'),('BrowSad','BRW_Sorrow'),('BrowUp','BRW_Surprised'),('BrowAngry','BRW_Angry')):
            v=find(k); ex[nm]=v if v is not None else np.zeros_like(P0)
        p.morph={k:(warp_face(P0+d,hd,sh)-P1)*s for k,d in ex.items()}
        p.P=(P1-hd-([0,0,.002] if p.name=='white' else 0))*s+th
        if p.name=='face':
            c=th+np.array([0,.075,-.005])*s; sp=norm(p.P-c); sp=norm(sp*[1,.55,1]); ear=(np.abs(p.P[:,0]-th[0])>.066*s)&(p.P[:,2]<th[2]+.03*s); w=np.where(ear,.0,smooth_n)[:,None]; w=w*sstep(-.055,.0,(p.P[:,1]-th[1])/s)[:,None]; p.N=norm(p.N*(1-w)+sp*w)
        p.JN=[n if n.startswith('J_Bip') or n in('J_Adj_L_FaceEye','J_Adj_R_FaceEye') else 'J_Bip_C_Head' for n in p.JN]; p.pm=None
        p.eye=(eye-hd)*s+th
        if paint_fn and p.name=='face': p.tex=paint_fn(p,p.eye,s) if callable(paint_fn) else p.tex
    return out
def makeup(blush=None,freckles=0,lips=None,smudge=None,wrinkle=0,beard=None,stubble=None,moustache=None,shadow=None,mole=None,nose=.5,extra=None):
    """painter for the face skin texture; positions in metres around the eye centre"""
    def f(p,eye,s):
        P,N,m=p.posmap(); t=p.tex.copy(); x=(P[...,0])/s; y=(P[...,1]-eye[1])/s; z=(P[...,2]-eye[2])/s; ax=np.abs(x); fr=(N[...,2]>.1)&m; ex=abs(eye[0])/s; c=t[...,:3]
        def lay(k,h,a=1): c[:]=mix(c,hexc(h) if isinstance(h,str) else h,(np.clip(k,0,1)*a)[...,None])
        def mul(k,h,a=1): c[:]=c*mix(np.ones(3,F),hexc(h),(np.clip(k,0,1)*a)[...,None])
        if blush: k=np.exp(-(((ax-ex*1.16)/.0205)**2+((y+.0295)/.0120)**2))*fr; mul(k,blush[0],blush[1]*.72); mul(np.exp(-((x/.013)**2+((y+.034)/.006)**2))*fr,blush[0],blush[1]*.30); 
        if blush and blush[1]>.3:
            for i in(-1,0,1): lx=ax-ex*1.22-i*.0052-(y+.031)*-.45; mul((np.abs(lx)<.00055)*(np.abs(y+.031)<.0036)*fr,blush[0],.30)
        if nose: mul(np.exp(-((x/.006)**2+((y+.036)/.004)**2))*fr,'ff9a90',.35*nose)
        if lips: mul(np.exp(-((x/.0110)**2+((y+.0640)/.0030)**2)**2)*fr,lips[0],lips[1]); lay(np.exp(-(((x-.0015)/.0030)**2+((y+.0652)/.0007)**2))*fr,'ffffff',.55*min(1,lips[1]*1.6)); mul(np.exp(-((x/.0085)**2+((y+.0700)/.0016)**2))*fr,'d88a80',.32)
        if shadow: k=np.exp(-(((ax-ex)/.026)**2+((y-.013)/.012)**2))*fr; mul(k,shadow[0],shadow[1])
        if freckles:
            rs=np.random.RandomState(3)
            for i in range(int(26*freckles)): fx,fy=rs.normal(0,.027),-.031+rs.normal(0,.0062); mul((np.hypot(x-fx,y-fy)<rs.uniform(.0006,.0011))*fr,'c98a6a',.75)
        if mole: mul((np.hypot(x-mole[0],y-mole[1])<.0011)*fr,'5a3028',.95)
        if smudge:
            q=fbm(P*160,5); k=np.exp(-(((x-.031)/.011)**2+((y+.036)/.005)**2))*fr*sstep(.3,.62,q); lay(k,smudge,.62)
        if wrinkle:
            ln=lambda d,w: np.exp(-(d/w)**2)
            r=np.hypot(ax-(ex-.034),y+.012); mul(ln((ax-(.0165+(-.036-y)*.42)),.0009)*sstep(-.066,-.058,y)*(1-sstep(-.042,-.036,y))*fr,'b87a68',.8*wrinkle)   # nasolabial
            mul(ln(y+.0265+.006*np.cos((ax-ex)/.024*1.5),.0008)*(np.abs(ax-ex)<.021)*fr,'c08a76',.75*wrinkle)                                     # bags
            for i in(-1,0,1): mul(ln(y-.004-(ax-ex-.03)*i*.42,.0007)*sstep(.026,.03,ax-ex)*(1-sstep(.037,.043,ax-ex))*fr,'b87a68',.75*wrinkle)
            for i in range(2): mul(ln(y-.052-i*.0085-.0012*np.cos(x*150+i),.0008)*(1-sstep(.02,.036,ax))*fr,'c08a76',.6*wrinkle)
        if stubble: up=np.interp(ax,[0,.012,.03,.05,.075,.095],[-.052,-.050,-.050,-.038,-.022,-.010]); jaw=(1-sstep(up-.012,up+.004,y))*m*sstep(-.09,-.06,z); mul(jaw*(.55+.45*fbm(P*1100,2)),stubble[0],stubble[1])
        if extra: extra(P,N,m,x,y,z,ex,c,lay,mul)
        t[...,:3]=c.clip(0,1); return t
    return f
def hairshadow(facep,hair,d=(0,.62,.8),col='c98f8c',a=.5,size=700):
    """bake the shadow the fringe drops on the face (anime look), light from the front top"""
    d=norm(np.array(d,float)); r=norm(np.cross([0,1,0],d)); u=np.cross(d,r); P=np.concatenate([h.P[h.T].reshape(-1,3) for h in hair]); T=np.arange(len(P)).reshape(-1,3); f=facep
    mn=np.array([(f.P@r).min()-.03,(f.P@u).min()-.03]); sc=size/(max((f.P@r).max()-mn[0],(f.P@u).max()-mn[1])+.03); xy=np.stack([(P@r-mn[0])*sc,(P@u-mn[1])*sc],1); k=((xy[T]>-50)&(xy[T]<size+50)).all((1,2)); _,m,zb=raster(xy,T[k],np.zeros((len(P),1),F),size,size,P@d)
    Q,N,cm=f.posmap(); X=((Q@r.astype(F)-mn[0])*sc).astype(F); Y=((Q@u.astype(F)-mn[1])*sc).astype(F); z=Q@d.astype(F); s=(zb>-1e8).astype(F); zz=np.where(zb>-1e8,zb,-9).astype(F); near=cv2.remap(zz,X,Y,cv2.INTER_NEAREST,borderValue=-9); sh=((near>z+.003)&cm&(N[...,2]>-.2)).astype(F); sh=blur(sh,1.6)
    t=f.tex.copy(); t[...,:3]*=mix(np.ones(3,F),hexc(col),(sh*a)[...,None]); f.tex=t
# ------------------------------------------------------------------ hair
def hairtex(tex,stops,streak=.0): t=np.ones((1024,512,4),F); a=resize(tex,512,1024); l=lum(a); rm=blur(np.repeat(l.mean(1,keepdims=True),4,1),12)[:,:1]; l=l*(rm.mean()/np.maximum(rm,.05))**.95; lo,hi=np.percentile(l,2),np.percentile(l,98); l=np.clip((l-lo)/(hi-lo+1e-6),0,1); l=.56+(mix(l,blur(l,2.2),.55)-.5)*.62; g=np.linspace(0,1,1024)[:,None]; l=np.clip(l*(.86+.20*sstep(.05,.55,g)),0,1); t[...,:3]=ramp(l,stops); return t
def strandtex(stops,seed=1,tip=None,root=None):
    """own hair strip: u across, v root->tip, fine painted strands. stops = shadow..light colours"""
    h,w=1024,512; rs=np.random.RandomState(seed); base=np.zeros(w,F)
    for k,a in((6,.5),(17,.35),(43,.3),(90,.18)): base+=a*np.interp(np.arange(w),np.linspace(0,w,k),rs.rand(k))
    base=(base-base.min())/(base.max()-base.min()); v=np.linspace(0,1,h)[:,None]; l=np.clip(.42+.34*base[None]+.07*np.sin(v*5+base[None]*4),0,1); l=l*(1-.35*sstep(.16,0,v))*(1-.18*sstep(.75,1,v)); t=np.ones((h,w,4),F); t[...,:3]=ramp(l,stops)
    if tip: k=sstep(tip[1],tip[2] if len(tip)>2 else 1.,v+.10*(base[None]-.5)); t[...,:3]=mix(t[...,:3],ramp(l,[(0,tip[0]),(1,tip[0])])*(.72+.5*l)[...,None],k[...,None])
    if root: k=1-sstep(.0,root[1],v+.12*(base[None]-.5)); t[...,:3]=mix(t[...,:3],hexc(root[0])*(.7+.5*l)[...,None],k[...,None])
    t[...,:3]=t[...,:3].clip(0,1); return t
def gradv(tex,c,a,b,seed=2):
    """blend towards colour c from v=a to v=b (roots at v 0)"""
    h,w=tex.shape[:2]; rs=np.random.RandomState(seed); j=np.interp(np.arange(w),np.linspace(0,w,40),rs.rand(40))[None]; v=np.linspace(0,1,h)[:,None]; l=lum(tex); k=sstep(a,b,v+.09*(j-.5)); t=tex.copy(); t[...,:3]=mix(t[...,:3],(hexc(c)*(.62+.6*l/max(l.max(),.1))[...,None]).clip(0,1),k[...,None]); return t
def hair(model,tgt,stops=None,scale=1.,drop=None,cutlow=None,tex=None,sx=1.,sy=1.,sz=1.,keep=None,back=True,off=(0,0,0),stretch=None,tip=None,root=None):
    """hair of a source model on the target head. drop(P0)->bool per strand removes strands (P0 = strand points relative to head)"""
    m=Model(model); o=m.pos['J_Bip_C_Head']; t=tgt.pos['J_Bip_C_Head']; res=[]; p=m.part('Hair','HAIR')
    allt=p.tex; p.tex=tex if tex is not None else hairtex(allt,stops)
    if tip: p.tex=gradv(p.tex,*tip)
    if root: p.tex=gradv(p.tex[::-1],root[0],1-root[1],1.)[::-1]
    q=p.P-o; lab=p.comps('P')
    if drop:
        k=np.ones(lab.max()+1,bool)
        for l in range(lab.max()+1):
            v=np.unique(p.T[lab==l]); 
            if drop(q[v],l): k[l]=False
        p.keep(k[lab]); q=p.P-o
    S=np.array([sx,sy,sz])*scale*tgt.headr; f=(lambda a: a) if stretch is None else stretch; p.P=f(q.copy())*S+t+np.array(off); p.kind='hair'; p.name='hair'; p.dens=1.
    used={p.JN[j] for j in np.unique(p.J[p.W>0])}; hb=set()
    for n in used:
        while n and n.startswith('HairJoint'): hb.add(n); n=m.par[n]
    for c,pr in m.par.items():
        if pr in hb and c not in hb: hb.add(c)
    for n in hb: p.sec[n]=(f((m.pos[n]-o)[None].copy())[0]*S+t+np.array(off),m.par[n] if m.par[n] in hb else 'J_Bip_C_Head')
    p.springs=[dict(g,roots=[r for r in g['roots'] if r in hb],kind='hair') for g in m.springs if any(r in hb for r in g['roots'])]; res.append(p)
    if back:
        b=m.part('Body','HairBack') or Model('BF').part('Body','HairBack'); bo=(b.src.pos['J_Bip_C_Head']); b.P=(b.P-bo)*tgt.headr*1.004+t; b.tex=resize(b.tex,512,512); l=lum(b.tex); b.tex=b.tex.copy(); st=stops or [(0,'%02x%02x%02x'%tuple(int(255*c) for c in np.median(p.tex[:200,:,:3].reshape(-1,3),0)))]*1+[(1,'%02x%02x%02x'%tuple(int(255*c) for c in np.median(p.tex[:200,:,:3].reshape(-1,3),0)))]; b.tex[...,:3]=ramp(np.clip(l*.6,0,1),st); b.tex[...,3]=(b.tex[...,3]>.35); b.kind='hair'; b.out=0; b.name='scalp'; b.dens=.35; b.ring=None; res.append(b)
    return res
class Locks:
    """makes new strands: ponytails, braids, curls, buns"""
    def __init__(s,tgt,tex,name='x',stiff=.45,grav=.03,drag=.4,rad=.02): s.t=tgt; s.h=tgt.pos['J_Bip_C_Head']; s.k=tgt.headr; s.P=[];s.N=[];s.UV=[];s.T=[];s.J=[];s.W=[];s.JN=['J_Bip_C_Head'];s.sec={};s.roots=[]; s.tex=tex; s.name=name; s.sp=dict(stiff=stiff,grav=grav,drag=drag,rad=rad); s.n=0
    def chain(s,pts,parent='J_Bip_C_Head'):
        """physics bones along pts (relative to the head, metres); returns ids"""
        ids=[]; pr=parent
        for i,p in enumerate(pts): n=f'H_{s.name}_{s.n}'; s.n+=1; s.sec[n]=(np.array(p)*s.k+s.h,pr); s.JN.append(n); ids.append((len(s.JN)-1,np.array(p,float))); pr=n
        s.roots.append(s.JN[ids[0][0]]); return ids
    def lock(s,pts,w,th=.35,chain=None,seg=10,sides=6,normal=None,u=(0,1),v=(0,1),taper=(.55,1,.0),twist=0,wave=None):
        """one strand through control points (relative to head)"""
        pts=np.array(pts,float); t=np.linspace(0,1,seg+1); c=spline(pts,t)
        if wave: a,fq,ph=(tuple(wave)+(0.,))[:3]; tg=norm(np.gradient(c,axis=0)); n0=norm(np.cross(tg,[.3,.1,1.])); b0=np.cross(tg,n0); e=np.minimum(t*4,1)[:,None]*a; c=c+n0*np.cos(t*fq*6.283+ph)[:,None]*e+b0*np.sin(t*fq*6.283+ph)[:,None]*e
        tg=norm(np.gradient(c,axis=0)); out=c*[1,.6,1] if normal is None else np.tile(normal,(seg+1,1)); n=norm(out-tg*(out*tg).sum(1,keepdims=True)); b=np.cross(tg,n); wd=w*np.interp(t,[0,.35,1],taper)
        if twist: a=t*twist; n,b=n*np.cos(a)[:,None]+b*np.sin(a)[:,None],b*np.cos(a)[:,None]-n*np.sin(a)[:,None]
        base=sum(len(x) for x in s.P); P=[];N=[];UV=[];J=[];W=[]
        for i in range(seg+1):
            for k in range(sides+1):
                a=k/sides*2*math.pi; ca,sa=math.cos(a),math.sin(a); P.append(c[i]+b[i]*ca*wd[i]*.5+n[i]*sa*wd[i]*.5*th); N.append(b[i]*ca*th+n[i]*sa); UV.append((u[0]+(u[1]-u[0])*(.5+.5*ca if True else k/sides),v[0]+(v[1]-v[0])*(t[i]*.98+.01)))
                j=[0]*4; ww=[0]*4
                if chain:
                    d=np.array([x[1] for x in chain]); s0=np.linalg.norm(np.diff(d,axis=0),axis=1).cumsum() if len(d)>1 else np.array([]); s0=np.concatenate([[0],s0]); pr=np.argmin(((c[i]-d)**2).sum(1)) if len(d)>1 else 0
                    # position along the chain
                    best=(9,0,0)
                    for q in range(len(d)-1): e=d[q+1]-d[q]; f=np.clip(((c[i]-d[q])@e)/(e@e),0,1); dd=((d[q]+e*f-c[i])**2).sum(); best=min(best,(dd,q,f))
                    q,f=best[1],best[2]; f=f*f*(3-2*f); lo=chain[q-1][0] if q>0 else 0; up=chain[q][0]; mid=.5*(1+0); 
                    if f<.5: j[0],j[1]=up,lo; ww[0]=.5+f; ww[1]=.5-f
                    else: nx=chain[min(q+1,len(chain)-2)][0]; j[0],j[1]=up,nx; ww[0]=1.5-f; ww[1]=f-.5
                    k0=np.clip(t[i]*6,0,1); 
                    if q==0 and k0<1: ww=[x*k0 for x in ww]; j[2]=0; ww[2]=1-k0
                else: ww[0]=1
                J.append(j); W.append(ww)
        for i in range(seg):
            for k in range(sides): a=base+i*(sides+1)+k; e=a+sides+1; s.T+= [(a,e,a+1),(a+1,e,e+1)]
        s.P.append(np.array(P)*s.k+s.h); s.N.append(np.array(N)); s.UV.append(np.array(UV)); s.J+=J; s.W+=W
    def ball(s,c,r,sq=(1,1,1),seg=12,u=(0,1)): 
        """round puff for afro / bun cores"""
        base=sum(len(x) for x in s.P); P=[];N=[];UV=[]
        for i in range(seg//2+1):
            for k in range(seg+1): a,b=k/seg*2*math.pi,i/(seg//2)*math.pi; d=np.array([math.cos(a)*math.sin(b),math.cos(b),math.sin(a)*math.sin(b)]); P.append(np.array(c)+d*r*np.array(sq)); N.append(d); UV.append((u[0]+(u[1]-u[0])*(abs(2*k/seg-1)),.1+.6*i/(seg//2)))
        for i in range(seg//2):
            for k in range(seg): a=base+i*(seg+1)+k; e=a+seg+1; s.T+=[(a,a+1,e),(a+1,e+1,e)]
        s.P.append(np.array(P)*s.k+s.h); s.N.append(np.array(N)); s.UV.append(np.array(UV)); s.J+=[[0]*4]*len(P); s.W+=[[1,0,0,0]]*len(P)
    def part(s):
        P=np.concatenate(s.P); T=np.array(s.T); N=norm(np.concatenate(s.N)); g=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]); flip=(g*N[T].mean(1)).sum(1)<0; T[flip]=T[flip][:,[0,2,1]]
        p=Part(P,N,np.concatenate(s.UV),T,s.JN,s.J,s.W,s.tex,None,'hair'); p.name='hair'; p.sec=s.sec; p.springs=[dict(s.sp,roots=s.roots,kind='hair')] if s.roots else []; return p
def spline(p,t):
    n=len(p)-1; x=np.clip(t*n,0,n-1e-6); i=x.astype(int); f=(x-i)[:,None]; g=lambda k: p[np.clip(k,0,n)]; a,b,c,d=g(i-1),g(i),g(i+1),g(i+2); return .5*((2*b)+(c-a)*f+(2*a-5*b+4*c-d)*f**2+(3*b-a-3*c+d)*f**3)
# ------------------------------------------------------------------ accessories made in Blender (acc.py -> acc.glb)
ACC=None
def acc(name,tgt,bone='J_Bip_C_Head',pos=(0,0,0),rot=(0,0,0),scale=1.,colors={},rel=None):
    """rigid object on a bone. Material names: c_RRGGBB plain, m_RRGGBB metal, g_RRGGBB glass, e_RRGGBB glowing; colors={'old':'new'} swaps"""
    global ACC
    if ACC is None:
        s=object.__new__(Model); r=open(os.path.join(HERE,'acc.glb'),'rb').read(); jl=struct.unpack_from('<I',r,12)[0]; s.j=json.loads(r[20:20+jl]); s.b=r[28+jl:]; ACC=s
    nd=next(n for n in ACC.j['nodes'] if n.get('name')==name); out=[]; k=tgt.headr if 'Head' in bone else 1; e=np.radians(rot); cx,sx,cy,sy,cz,sz=math.cos(e[0]),math.sin(e[0]),math.cos(e[1]),math.sin(e[1]),math.cos(e[2]),math.sin(e[2])
    R=np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]])@np.array([[1,0,0],[0,cx,-sx],[0,sx,cx]])@np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]]); o=tgt.pos[bone]
    for pr in ACC.j['meshes'][nd['mesh']]['primitives']:
        mn=ACC.j['materials'][pr['material']]['name']; mn=mn.split('.')[0]; ty,h=mn.split('_')[0],mn.split('_')[1]; h=colors.get(h,h); at=pr['attributes']; P=ACC.acc(at['POSITION'])*[1,1,-1]; N=ACC.acc(at['NORMAL'])*[1,1,-1]; T=ACC.acc(pr['indices'])[:,0].reshape(-1,3)[:,[0,2,1]]
        # glTF y-up export: Blender front (-y) = +z in glTF; mirrored into Unity as -z, so turn around
        P=P*[-1,1,-1]; N=N*[-1,1,-1]; n=len(P); p=Part((P*scale)@R.T*k+o+np.array(pos)*k,N@R.T,np.full((n,2),.5),T,[bone],np.zeros((n,4)),np.tile([1,0,0,0],(n,1)),solid(h,8,(.72 if lum(hexc(h)[None])[0]<.3 else .09) if ty=='g' else 1),None,{'c':'cloth','m':'metal','g':'glass','e':'glow','s':'skin','h':'hair'}[ty],.8 if ty!='g' else 0); p.name='acc_'+name; out.append(p)
    return out
# ------------------------------------------------------------------ clothes
def body(tgt,src,skin,paintfn=None):
    p=Model(src).part('Body','Body_00_SKIN'); p.tex=Model('HF').part('Body','Body_00_SKIN').tex if src=='BF' else p.tex; p.tex=tone(p.tex,skin); fit(p,src,tgt); p.kind='skin'; p.name='body'
    if paintfn: paintfn(p,tgt)
    return p
def garment(src,key,tgt,widen=1.,kind='cloth',name=None): p=Model(src).part('Body',key); fit(p,src,tgt,widen); p.kind=kind; p.name=name or key; return p
def shell(b,tgt,off,mask,tex_size=2048,name='shell'):
    """cloth grown out of the body: off(P,N)->metres, mask(P,N)->bool texels"""
    p=b.copy(); p.tex=np.ones((tex_size,tex_size,4),F); p.kind='cloth'; p.name=name; o=off(p.P,p.N) if callable(off) else off; o=np.asarray(o); p.P=p.P+p.N*(o[:,None] if o.ndim else o); P,N,m=p.posmap(); t=p.tex.copy(); t[...,3]=(mask(P,N)&m) if mask else m; p.tex=t; return p
def alpha(p,fn): 
    """cut with fn(P,N)->bool keep"""
    P,N,m=p.posmap(); t=p.tex.copy(); t[...,3]*=fn(P,N)|~m; p.tex=t; return p
def onenormal(p):
    """same direction for every copy of a corner: pushing along split normals tore the seams open"""
    _,inv=np.unique(np.round(p.P*1e4).astype(np.int64),axis=0,return_inverse=True); inv=inv.ravel(); a=np.zeros((inv.max()+1,3)); np.add.at(a,inv,p.N); return norm(a)[inv]
def push(p,fn): d=fn(p.P,p.N); p.P=p.P+onenormal(p)*d[:,None]; p.pm=None; return p
# ------------------------------------------------------------------ export
KIND={'skin':0.,'cloth':.25,'hair':.5,'metal':.75,'glow':1.,'face':0.,'eye':1.}
def faceshell(fp,mask,off,stops,seed=1):
    """beard / moustache grown from the face mesh, moves with the expressions. mask(x,y,z)->0..1 in metres around the eye line"""
    p=fp.copy(); p.morph={k:v.copy() for k,v in fp.morph.items()}; p.name='beard'; p.kind='hair'; p.out=.5; e=fp.eye; P,N,m=fp.posmap(); x,y,z=P[...,0],P[...,1]-e[1],P[...,2]; k=mask(x,y,z); n=fbm(np.stack([x*700,y*90,z*200],-1),seed,2); l=np.clip(.25+.6*fbm(np.stack([x*900,y*60,z*300],-1),seed+3,3)+.25*(n-.5),0,1); t=np.ones(p.tex.shape,F); t[...,:3]=ramp(l,stops); t[...,3]=((k+(n-.5)*.55)>.5)&m; p.tex=t; q=fp.P; kv=mask(q[:,0],q[:,1]-e[1],q[:,2]); p.P=q+fp.N*(np.clip(kv,0,1)*off-.0006)[:,None]; p.pm=None; p.eye=fp.eye; return trim(p)
def handmask(p): h=np.array([('Hand' in n or any(f in n for f in('Thumb','Index','Middle','Ring','Little'))) for n in p.JN]); return ((p.W*h[p.J]).sum(1)>.5)*1.
def own(p,t):
    """own shadow per vertex: below the chin, inside the hair, under the arms"""
    o=np.ones(len(p.P)); hd=t.pos['J_Bip_C_Head']; q=(p.P-hd)/t.headr
    if p.name=='scalp': o*=.45
    elif p.kind=='skin' and p.name=='body': o*=1-.80*sstep(-.075,-.030,q[:,1])*sstep(-.045,.0,q[:,2])*(np.abs(q[:,0])<.09)
    elif p.kind=='hair': r=np.sqrt((q[:,0]/.105)**2+(q[:,2]/.115)**2); o*=1-.55*(1-sstep(.72,.98,r))*(q[:,1]<.03)*(q[:,1]>-.2)
    ux=abs(t.pos['J_Bip_L_UpperArm'][0])
    if p.kind=='cloth' and not p.name.startswith('acc'): o*=1-.40*np.exp(-(((np.abs(p.P[:,0])-ux+.012)/.026)**2+((p.P[:,1]-t.pos['J_Bip_L_UpperArm'][1]+.055)/.035)**2))
    return o
def smooth_normals(P,N,T):
    _,inv=np.unique(np.round(P*2e4).astype(np.int64),axis=0,return_inverse=True); inv=inv.ravel(); a=np.zeros((inv.max()+1,3)); np.add.at(a,inv,N); r=norm(a)[inv]; bad=(np.abs(np.linalg.norm(r,axis=1)-1)>.01); r[bad]=N[bad]; return r
def export(outdir,id,tgt,parts,faceparts,height,size=2048,fsize=1024,rate=None,meta={}):
    """parts -> body mesh; faceparts -> face mesh (submesh 0 opaque, 1 blended). height = final height in metres incl. head"""
    os.makedirs(outdir,exist_ok=True); glass=[p for p in parts if p.kind=='glass']; parts=[bind(trim(p) if p.kind!='glass' else p) for p in parts if p.kind!='glass']; parts=[p for p in parts if len(p.T)]
    DENS={'body':.8,'hair':1.,'scalp':.4}
    for p in parts: p.dens*=DENS.get(p.name,1.)
    top=max(p.P[:,1].max() for p in faceparts); low=min(p.P[:,1].min() for p in parts); k=height/(top-low); hd=tgt.pos['J_Bip_C_Head']
    for p in parts:   # angel ring coordinate: elevation around the head + strand random
        if p.kind=='hair':
            q=(p.P-hd)/tgt.headr-np.array([0,.085,0]); r=np.linalg.norm(q,axis=1); p.ring=np.stack([np.arcsin(np.clip(q[:,1]/np.maximum(r,1e-3),-1,1))/1.5708,np.repeat(0.,len(q))],1); lab=p.comps('P'); vl=np.zeros(len(p.P)); vl[p.T.ravel()]=np.repeat(lab,3); p.ring[:,1]=(np.sin(vl*12.9898)*43758.5453)%1+p.UV[:,0]*2
            out=norm(q*[1,1/1.05,1]); w=.66*(1-sstep(.135,.21,r))[:,None]; p.N=norm(p.N*(1-w)+out*w)
        else: p.ring=np.zeros((len(p.P),2))
        if p.name=='scalp': p.ring[:,0]=-5
    at,f=pack(parts,size); cv2.imwrite(os.path.join(outdir,id+'_body.png'),(at[...,[2,1,0,3]].clip(0,1)*255+.5).astype(np.uint8),[cv2.IMWRITE_PNG_COMPRESSION,6])
    op=[p for p in faceparts if p.name in('face','mouth','white','beard')]; ov=[p for n in('iris','hl','brow','lash','line') for p in faceparts if p.name==n]
    for g in glass: g.morph=None
    allf=op+ov+glass
    for p in allf: p.ring=np.zeros((len(p.P),2)); p.dens={'face':1.,'iris':.85,'hl':.5,'line':.7,'lash':.6,'brow':.6,'mouth':.45,'white':.3,'beard':.6}.get(p.name,1.)
    ft,_=pack(allf,fsize,7); 
    ft[...,3]=np.where(True,ft[...,3],1); cv2.imwrite(os.path.join(outdir,id+'_face.png'),(ft[...,[2,1,0,3]].clip(0,1)*255+.5).astype(np.uint8),[cv2.IMWRITE_PNG_COMPRESSION,6])
    # skeleton
    bones={}; 
    def add(n):
        if n in bones: return
        if n in tgt.pos and (n in CHAIN): pr=PAR[n]; ps=tgt.pos[n]
        elif n.startswith('J_Adj'): pr='J_Bip_C_Head'; ps=tgt.pos[n]
        else:
            for p in parts+allf:
                if n in p.sec: ps,pr=p.sec[n]; break
            else: raise Exception('bone? '+n)
        if pr: add(pr)
        bones[n]=(np.array(ps)*k,pr)
    for n in CHAIN: add(n)
    add('J_Adj_L_FaceEye'); add('J_Adj_R_FaceEye')
    for p in parts:
        for n in p.sec: add(n)
    bl=list(bones); idx={n:i for i,n in enumerate(bl)}; blob=[]; head=dict(id=id,bones=[[n,idx[bones[n][1]] if bones[n][1] else -1,*[round(float(v),5) for v in bones[n][0]]] for n in bl],height=height,meta=meta,meshes=[],springs=[]); off=[0]
    ground=low*k
    for b in head['bones']: b[3]-=ground
    def w(a,t): a=np.ascontiguousarray(a,t); blob.append(a.tobytes()); o=off[0]; off[0]+=a.nbytes; return o
    def mesh(name,groups,morphs):
        ps=[p for g in groups for p in g]; P=np.concatenate([p.P for p in ps])*k-[0,ground,0]; N=np.concatenate([p.N for p in ps]); base=np.cumsum([0]+[len(p.P) for p in ps]); subs=[]; i=0
        SN=np.concatenate([smooth_normals(p.P,p.N,p.T) for p in ps]); C=np.concatenate([np.concatenate([np.tile([KIND[p.kind] if p.kind in KIND else 0,min(1,p.out*.5)],(len(p.P),1)),own(p,tgt)[:,None],(handmask(p) if p.name=='body' else np.full(len(p.P),getattr(p,'gloss',0.)))[:,None]],1) for p in ps]); UV=np.concatenate([p.UV for p in ps]); UV2=np.concatenate([p.ring for p in ps]); J=np.concatenate([np.array([idx.get(n,idx['J_Bip_C_Head'] if name=='face' else 0) for n in p.JN])[p.J] for p in ps]); W=np.concatenate([p.W for p in ps])
        for g in groups:
            t=[]
            for p in g: t.append(p.T+base[i]); i+=1
            t=np.concatenate(t) if t else np.zeros((0,3),int); subs.append([w(t,'<i4'),int(t.size)])
        # weld identical vertices
        m=dict(name=name,n=len(P),P=w(P,'<f4'),N=w(N,'<f4'),S=w(SN,'<f4'),C=w(C,'<f4'),UV=w(np.stack([UV[:,0],1-UV[:,1]],1),'<f4'),UV2=w(UV2,'<f4'),J=w(J,'<i4'),W=w(W/np.maximum(W.sum(1,keepdims=True),1e-9),'<f4'),subs=subs,morphs=[])
        if morphs:
            for nm in FACEKEYS+['EyeJoy','MouthFun','MouthDown','BrowSad','BrowUp','BrowAngry']: m['morphs'].append([nm,w(np.concatenate([(p.morph[nm] if p.morph and nm in p.morph else np.zeros_like(p.P)) for p in ps])*k,'<f4')])
        head['meshes'].append(m); return len(P),sum(s[1]//3 for s in subs)
    r=[mesh('body',[parts],False),mesh('face',[op,ov+glass],True)]
    seen=set()
    for p in parts:
        for g in p.springs:
            rt=[x for x in g['roots'] if x in idx and x not in seen]; seen|=set(rt)
            if rt: head['springs'].append(dict(stiff=float(g['stiff']),grav=float(g['grav']),drag=float(g['drag']),rad=float(g['rad'])*k,roots=[idx[x] for x in rt],kind=g.get('kind','hair')))
    h=json.dumps(head).encode(); h+=b' '*(-len(h)%4); open(os.path.join(outdir,id+'.bin'),'wb').write(struct.pack('<I',len(h))+h+b''.join(blob)); print(f"{id}: body {r[0]} face {r[1]} bones {len(bl)} texel scale {f:.2f}",flush=True)
