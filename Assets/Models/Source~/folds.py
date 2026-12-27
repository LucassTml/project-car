"""Painted cloth folds and removal of everything that could poke through clothes. Used by cast.py (Who.done)."""
from detail import *
def folds(p,t,amt=1.):
    """anime folds, painted in metres: rays out of the armpits, rings at elbow, cuff, knee and ankle, sagging lines over the waist, long ones down a skirt. Crisp dark shapes with a lit ridge beside them"""
    if p.kind!='cloth' or p.name.startswith('acc') or p.name in('strap','collar') or min(p.tex.shape[:2])<512: return p
    # khaki and denim take thinner folds, or they look like camouflage
    P,N,m=p.posmap(); a=(p.tex[...,3]>.5)&m
    if a.sum()<500: return p
    q=lambda b: t.pos['J_Bip_'+b]; S,E,W_,HP,K,FT=[q('L_'+b) for b in('UpperArm','LowerArm','Hand','UpperLeg','LowerLeg','Foot')]; hy=q('C_Hips')[1]; sy=q('C_Spine')[1]; sx,ex,wx=abs(S[0]),abs(E[0]),abs(W_[0])
    if P[...,1][a].max()<FT[1]+.12: return p                                   # shoes
    Q=P[a].astype(F); nn=N[a]; x=np.abs(Q[:,0]); y=Q[:,1]; z=Q[:,2]; side=np.tanh(Q[:,0]/.03); tz=np.tanh(z/.03); wv=(fbm(Q*[16,16,16],11,2)-.5); w2=(fbm(Q*[34,34,34],5,2)-.5); g=lambda d,s: np.exp(-(d/s)**2)
    if p.name=='Bottoms_01' and y.max()<hy+.16: amt*=.62
    dark=np.zeros(len(Q),F); lite=np.zeros(len(Q),F)
    def add(phase,w,sharp=.34):
        nonlocal dark,lite; v=np.sin(phase); dark=np.maximum(dark,sstep(sharp,sharp+.30,v)*w); lite=np.maximum(lite,sstep(sharp,sharp+.35,np.sin(phase+1.35))*w*(v<sharp))
    arm=(x>sx+.004)&(y>hy+.05); reach=x[arm].max() if arm.any() else 0; skirt=y.min()<K[1]+.22 and not (np.abs(Q[:,0])[y<K[1]+.25].min(initial=9)>.012) if (y<K[1]+.25).any() else False
    torso=(~arm)&(y>hy-.09); legs_=(y<hy-.02)&~skirt
    # sleeves
    if reach>ex+.02: add((x-ex)*190+wv*7+np.abs(z)*40,arm*g(x-ex,.045)*(.87-.13*tz)); add((x-reach)*230+wv*8+y*30,arm*g(x-reach+.045,.035)*.9)
    if reach>sx: add((x-sx)*120+wv*8+(y-S[1])*60*tz,arm*sstep(sx+.10,sx+.02,x)*.7*(y<S[1]+.02))
    # armpit to chest and back
    ax,ay=sx-.020,S[1]-.060; dx,dy=ax-x,y-ay; r=np.hypot(dx,dy); an=np.arctan2(dy,dx); add(an*9+wv*5+1.1,torso*sstep(.012,.035,r)*sstep(.135,.05,r)*sstep(-2.2,-1.5,an)*sstep(.55,-.1,an)*.95,.42)
    # cloth resting on the waist
    lo=y[torso].min() if torso.any() else 0
    if lo<sy+.02: add((y+.22*x*(.2+.8*tz))*105+wv*9+side*.9,torso*g(y-(max(lo,hy)+.055),.045)*(.35+.65*sstep(.03,.09,x)),.42)
    if skirt:
        th=np.arctan2(Q[:,0],z); add(th*9+wv*3.2+w2*1.5,sstep(hy+.02,hy-.13,y)*(.8+.2*wv),.38)
    else:
        lx=np.where(Q[:,0]>0,1,-1)*Q[:,0]
        # crotch rays, knee and hem rings
        cx,cy=.012,HP[1]-.055; r=np.hypot(x-cx,y-cy); an=np.arctan2(y-cy,x-cx); add(an*10+wv*3,legs_*sstep(.02,.05,r)*sstep(.15,.06,r)*.75,.42)
        kb=.81-.19*np.tanh(nn[:,2]*3); add((y-K[1]+.10*z)*200+wv*5+side,legs_*g(y-K[1],.045)*kb,.36)
        low=y[legs_].min() if legs_.any() else 9
        if low<K[1]-.12: add((y-low+.12*lx)*200+wv*6+side*2,legs_*g(y-low-.05,.042)*.95,.32)
    k=np.zeros(a.shape,F); l=k.copy(); k[a]=dark; l[a]=lite; h=a.shape[1]; b=max(.6,h/1500); aa=np.maximum(blur(a.astype(F),b),.05); k=blur(k*a,b)/aa; l=blur(l*a,b*1.6)/np.maximum(blur(a.astype(F),b*1.6),.05)
    c=p.tex[...,:3]; big=np.zeros(a.shape,F); big[a]=fbm(Q*[7,5,7],23,2)-.5; L=lum(c); bright=sstep(.05,.30,L); shade=np.array([.70,.65,.80],F); mx=c.max(-1,keepdims=True)+1e-3; rich=c*(c/mx)**.35
    o=mix(c,rich*shade,(k*.72*amt*mix(.75,1,bright))[...,None]); o=mix(o,np.clip(c*1.16+.045,0,1),(l*.55*amt)[...,None]); o=o*(1+big*.10)[...,None]; tx=p.tex.copy(); tx[...,:3]=np.where(a[...,None],o.clip(0,1),c); p.tex=tx; return p
class _Rays:
    def __init__(s,P,n): s.P=P; s.N=np.tile(np.array(n,float),(len(P),1))
def _bones(p,keys): u=np.array([any(k in n for k in keys) for n in p.JN]); return (p.W*u[p.J]).sum(1)
def swallow(q,over,keys=('UpperArm','Shoulder','UpperChest','Chest','Spine','Hips'),far=.26,erode=0,bans=('UpperLeg','LowerLeg','Neck','Head')):
    """drop faces of q that are shut in: cloth in front of them AND behind them. The normal test of hide() misses armpits, waists and the inside of sleeves, and those came through when an arm moved"""
    if not len(q.T) or not over: return q
    c=(covered(_Rays(q.P,(0,0,1)),over,far,0))&(covered(_Rays(q.P,(0,0,-1)),over,far,0)); w=_bones(q,keys); c&=(w>.5)&(_bones(q,bans)<.30)
    _,inv=np.unique(np.round(q.P*1e4).astype(np.int64),axis=0,return_inverse=True); inv=inv.ravel(); k=np.ones(inv.max()+1,bool); np.logical_and.at(k,inv,c)
    return q.keep(~k[inv][q.T].all(1))
def beneath(q,j):
    """shirt under an open jacket: drop what the jacket closes in, press the rest of the covered part inwards"""
    j=trim(j.copy())
    if not len(j.T): return q
    swallow(q,[j],('UpperArm','LowerArm','Shoulder','UpperChest','Chest','Spine','Hips'),.3,0,('Neck','Head'))
    if len(q.T): c=covered(q,[j],.05,.02); q.P=q.P-onenormal(q)*(c*.010)[:,None]; q.pm=None
    return q
def tidy(s):
    """order of the layers: shirt over trousers; whatever is inside goes away or steps back a little"""
    tops=[q for q in s.over if q.name in('Tops_01','tank','tee','top') and len(q.T)]; bot=[q for q in s.over if q.name in('Bottoms_01','shorts') and len(q.T)]
    for b in bot:
        for q in [q for q in s.over if q.name=='boot' and len(q.T)]:                   # trouser legs tucked into boots
            top=q.P[:,1].max(); swallow(b,[q],('LowerLeg','Foot'),.3,0,()); b.P=b.P-onenormal(b)*(.012*(1-sstep(top+.004,top+.030,b.P[:,1])))[:,None]; b.pm=None
        for q in tops:
            hem=q.P[:,1].min()
            if hem>b.P[:,1].max()-.01: continue
            lap=(b.P[:,1]>hem-.004); u=np.zeros(len(b.P)); u[lap]=.009*sstep(hem-.004,hem+.016,b.P[lap,1])
            tight=covered(q,[b],.03,0)&(q.P[:,1]<hem+.05)                       # tucked in: the trousers are outside, leave it
            if tight.mean()*len(q.P)>.45*max(1,(q.P[:,1]<hem+.05).sum()): continue
            swallow(b,[q],('Hips','Spine','UpperLeg','Chest'),.3,0,('LowerLeg',)); u=np.zeros(len(b.P)); u=.009*sstep(hem-.004,hem+.016,b.P[:,1]); b.P=b.P-onenormal(b)*u[:,None]; b.pm=None
    return s
def legless(s,b):
    """legs inside trousers and boots go away, the hips came through the sides of the trousers below the shirt"""
    g=[q for q in s.over if len(q.T) and (q.name=='boot' or q.name=='Bottoms_01' and not any('Skirt' in n for n in q.JN))]
    if not g: return b
    b=swallow(b,g,('Hips','UpperLeg','LowerLeg','Foot'),.3,0,('Chest','Hand'))
    for q in g:                                                                   # hips wider than the trousers: no cloth in front of them, so go by height
        if q.name!='Bottoms_01': continue
        lo,hi=q.P[:,1].min()+.035,q.P[:,1].max()-.012; c=(b.P[:,1]>lo)&(b.P[:,1]<hi)&(_bones(b,('Hips','UpperLeg','LowerLeg'))>.5)&(np.abs(b.P[:,0])<.32); b=b.keep(~c[b.T].all(1))
    return b
def slim(s,b):
    """thighs under a skirt become narrower than the skirt, down to nothing at the hem: they came through its sides on every step"""
    t=s.t; hy=t.pos['J_Bip_C_Hips'][1]; sk=[q for q in s.over if len(q.T) and any('Skirt' in n for n in q.JN) and q.P[:,1].min()<hy-.06]
    if not sk: return b
    hem=max(q.P[:,1].min() for q in sk)+.02; w=_bones(b,('UpperLeg','Hips')); P=b.P; y=P[:,1]; k=sstep(hem+.01,hem+.09,y)*(1-sstep(hy+.02,hy+.09,y))*np.clip(w*1.5,0,1)
    A=t.pos['J_Bip_L_UpperLeg']; B=t.pos['J_Bip_L_LowerLeg']; f=np.clip((A[1]-y)/(A[1]-B[1]),0,1); cx=np.sign(P[:,0])*np.abs(A[0]+(B[0]-A[0])*f); cz=A[2]+(B[2]-A[2])*f; g=(1-.34*k); Q=P.copy(); Q[:,0]=cx+(P[:,0]-cx)*np.where(np.abs(P[:,0])>np.abs(cx),g,1); Q[:,2]=cz+(P[:,2]-cz)*(1-.22*k); b.P=Q; b.pm=None; return b
