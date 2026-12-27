"""Details that make an outfit look tailored: sewn edges, straps with buckles, pouches, lapels, cords, badges. Used by cast.py."""
from wear import *
from hairdo import *
def dress_up(p,t,seam=.62,edge=.80,fade=.84,st=None):
    """sewing on every garment: darker folded edge, a seam line and dashed stitches along all cut edges and pattern borders, colours that deepen towards the hem"""
    if not hasattr(p,'sh') or p.kind!='cloth' or p.name.startswith('acc') or min(p.tex.shape[:2])<512: return p
    P,N,m=p.posmap(); a=(p.tex[...,3]>.5)&m; h,w=a.shape; k=max(1,w//1024)
    dx=np.linalg.norm(P[:,k:]-P[:,:-k],axis=-1)/k; ok=a[:,k:]&a[:,:-k]&(dx<.004)&(dx>1e-6)
    if ok.sum()<100: return p
    mpp=float(np.median(dx[ok])); d=cv2.distanceTransform(cv2.copyMakeBorder(a.astype(np.uint8),1,1,1,1,cv2.BORDER_CONSTANT,value=0),cv2.DIST_L2,5)[1:-1,1:-1]*mpp; c=p.tex[...,:3]
    y=P[...,1]; lo,hi=y[a].min(),y[a].max(); g=sstep(lo,lo+.55*(hi-lo),y); tint=mix(np.array([.80,.76,.90],F),np.ones(3,F),g[...,None]); tint=mix(np.ones(3,F),tint,(1-fade)/.2)
    f=(edge+(1-edge)*sstep(.0,.0045,d))*(1-(1-seam)*np.exp(-((d-.0062)/max(.0007,mpp*.8))**2)); dash=np.sin((P[...,0]+P[...,1]*1.3+P[...,2]*.7)*1150)>-.25; s=np.exp(-((d-.0085)/max(.00055,mpp*.7))**2)*dash*a
    l=float(lum(c[a]).mean()); sc=hexc(st) if st else np.clip(c*(1.28 if l<.72 else .80)+(.07 if l<.72 else 0),0,1); q=c*tint*f[...,None]; q=mix(q,sc,(s*.55)[...,None]); x=p.tex.copy(); x[...,:3]=np.where(a[...,None],q.clip(0,1),c); p.tex=x; return p
_TR={}
def _cut(q):
    """the garment without the parts its texture hides (cut sleeves, the rest of a shell): straps must not be fitted around those"""
    if q.kind!='cloth' or len(q.T)==0: return q
    k=(id(q),id(q.tex),len(q.T)); 
    if k not in _TR: _TR[k]=(trim(q.copy()),q.tex)
    return _TR[k][0]
def _cross(ps,c,n):
    """points where the surfaces cut the plane exactly: coarse limbs have hardly any vertex near it"""
    out=[np.zeros((0,3))]
    for p in ps:
        h=(p.P-c)@n
        for a,b in((0,1),(1,2),(2,0)):
            i,j=p.T[:,a],p.T[:,b]; k=h[i]*h[j]<0; i,j=i[k],j[k]; f=(h[i]/(h[i]-h[j]))[:,None]; out.append(p.P[i]*(1-f)+p.P[j]*f)
    return np.concatenate(out)
def _under(s,under): return [q for q in (_cut(q) for q in (under or (s.over+[s.b])) if len(q.P) and not isinstance(q,list)) if len(q.P)]
def _near(parts,Q,lim=.09):
    """skin weights of the closest vertex: (JN,J,W)"""
    V=np.concatenate([p.P for p in parts]); I=np.concatenate([np.stack([np.full(len(p.P),i),np.arange(len(p.P))],1) for i,p in enumerate(parts)]); JN=['J_Bip_C_Hips']; J=np.zeros((len(Q),4),int); W=np.zeros((len(Q),4))
    for n,q in enumerate(Q):
        i,v=I[((V-q)**2).sum(1).argmin()]; p=parts[i]
        for k in range(4):
            b=p.JN[p.J[v,k]]; b=b if b.startswith('J_Bip') else (bip(p.src,b) if p.src else 'J_Bip_C_Hips')
            if b not in JN: JN.append(b)
            J[n,k]=JN.index(b); W[n,k]=p.W[v,k]
    return JN,J,W
def loop(s,c,n,w,col,under=None,off=.0045,th=.0035,lim=None,gloss=.55,kind='cloth',nu=44,arc=None,line=None,slack=1.08,frame=False):
    """strap around whatever lies in the plane through c with normal n: belts, garters, chokers, cuffs, bag straps. arc=(a0,a1) degrees for an open one, 0 = front"""
    ps=_under(s,under); c=np.array(c,float); n=norm(np.array(n,float)); z=np.array([0,0,1.]) if abs(n[2])<.9 else np.array([0,1.,0]); a=norm(z-n*(z@n)); b=np.cross(n,a); V=np.concatenate([p.P for p in ps]+[_cross(ps,c,n)])-c
    if lim is not None: V=V[lim(V+c)]
    h=V@n; sl=max(w*.75,.012)
    while (np.abs(h)<sl).sum()<min(12,len(h)): sl*=1.4      # few points along a forearm
    V=V[np.abs(h)<sl]; an=np.arctan2(V@b,V@a); r=np.hypot(V@a,V@b); A=np.linspace(-math.pi,math.pi,nu,endpoint=False) if not arc else np.radians(np.linspace(arc[0],arc[1],nu)); R=np.zeros(nu)
    for i,x in enumerate(A):
        d=np.abs((an-x+math.pi)%(2*math.pi)-math.pi); q=d<.16; R[i]=np.percentile(r[q],97) if q.sum()>1 else 0
    if (R==0).any(): g=np.where(R>0)[0]; R=np.interp(np.arange(nu),g,R[g],period=nu)
    K=np.array([1,2,3,2,1])/9; pad=np.concatenate([R[-2:],R,R[:2]]) if not arc else np.pad(R,2,'edge'); R=np.maximum(np.convolve(pad,K,'valid'),R*.985)+off
    rows=[]; 
    for u,o in((-.5,-.6),(-.5,.4),(-.36,1),(.36,1),(.5,.4),(.5,-.6)): rows.append(np.array([c+n*u*w+(a*math.cos(x)+b*math.sin(x))*(R[i]+o*th) for i,x in enumerate(A)]))
    mid=np.array([c+(a*math.cos(x)+b*math.sin(x))*R[i] for i,x in enumerate(A)]); JN,J,W=_near(ps,mid); tx=np.ones((64,256,4),F); tx[...,:3]=hexc(col); v=np.linspace(0,1,64)[:,None]
    if line: k=np.exp(-((np.abs(v-.5)-.27)/.035)**2)*(np.sin(np.linspace(0,256*.55,256))[None]>-.3); tx[...,:3]=mix(tx[...,:3],hexc(line),(k*.9)[...,None])
    p=strip(rows,(J,W),JN,tx,'strap',not arc); p.kind=kind; p.gloss=gloss; p.dens=.35; p.sh=None; del p.sh; s.over_late=getattr(s,'over_late',[]); s.over_late.append(p)
    if frame: return p,lambda deg: (lambda i: (mid[i]+norm(mid[i]-c)*th,norm(mid[i]-c),n,JN,J[i],W[i]))(int(np.abs((A-math.radians(deg)+math.pi)%(2*math.pi)-math.pi).argmin()))
    return p,lambda deg: (lambda i: (mid[i]+norm(mid[i]-c)*th,norm(mid[i]-c),n,JN,J[i],W[i]))(int(np.abs((A-math.radians(deg)+math.pi)%(2*math.pi)-math.pi).argmin()))
def solidbox(s,at,size,col,kind='metal',round_=4.,off=0,shift=(0,0),gloss=.3,name='bit',out=.7,seg=10):
    """rounded box sitting on a strap: size = (along the strap, across, thick)"""
    o,d,n,JN,j,w=at; t=np.cross(n,d); P=[];N=[];T=[]; e=2/round_
    f=lambda x: np.sign(x)*np.abs(x)**e
    for i in range(seg+1):
        for k in range(seg*2+1):
            a=-math.pi/2+math.pi*i/seg; b=2*math.pi*k/(seg*2); q=np.array([f(math.cos(a))*f(math.cos(b)),f(math.cos(a))*f(math.sin(b)),f(math.sin(a))]); P.append(o+t*(q[0]*size[0]/2+shift[0])+n*(q[1]*size[1]/2+shift[1])+d*(q[2]*size[2]/2+size[2]/2+off)); g=np.sign(q)*np.abs(q)**(round_-1); N.append(t*g[0]/size[0]+n*g[1]/size[1]+d*g[2]/size[2])
    for i in range(seg):
        for k in range(seg*2): a=i*(seg*2+1)+k; b=a+seg*2+1; T+=[(a,b,a+1),(a+1,b,b+1)]
    P,N,T=np.array(P),norm(np.array(N)),np.array(T); g=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]); fl=(g*N[T].mean(1)).sum(1)<0; T[fl]=T[fl][:,[0,2,1]]; p=Part(P,N,np.full((len(P),2),.5),T,JN,np.tile(j,(len(P),1)),np.tile(w,(len(P),1)),solid(col,8),None,kind,out,name); p.gloss=gloss; s.over_late=getattr(s,'over_late',[]); s.over_late.append(p); return p
def buckle(s,at,w,col='e0c070',col2='2a2622'):
    """frame + pin"""
    solidbox(s,at,(w*1.15,w*1.32,.0045),col,'metal',7); solidbox(s,at,(w*.72,w*.86,.0055),col2,'cloth',7,gloss=.4); solidbox(s,at,(w*.75,w*.14,.0075),col,'metal',4)
def pouch(s,at,size,col,flap=None,shift=(0,0),pin='e0c070'):
    solidbox(s,at,size,col,'cloth',6,shift=shift,gloss=.25,out=1.); fl=flap or hexs(hexc(col)*.8); q=(shift[0],shift[1]+size[1]*.24*(1 if at[2][1]>0 else -1)); solidbox(s,at,(size[0]*1.05,size[1]*.55,size[2]*1.10),fl,'cloth',6,shift=q,gloss=.3,out=1.); solidbox(s,at,(size[0]*.18,size[1]*.18,size[2]*1.22),pin,'metal',3,shift=(shift[0],shift[1]))
def leg(s,side,k,w,col,**a):
    """garter / knee / ankle strap: side L or R, k 0 = hip joint, 1 = knee, 2 = ankle"""
    t=s.t; B=['UpperLeg','LowerLeg','Foot']; i=min(int(k),1); q=t.pos[f'J_Bip_{side}_{B[i]}']; e=t.pos[f'J_Bip_{side}_{B[i+1]}']; c=mix(q,e,k-i); sg=np.sign(c[0]); return loop(s,c,e*0+[0,1,0],w,col,lim=lambda V:(V[:,0]*sg>.004)&(np.abs(V[:,0]-c[0])<.13),**a)
def arm(s,side,k,w,col,**a):
    """band on the arm: k 0 = shoulder joint, 1 = elbow, 2 = wrist"""
    t=s.t; B=['UpperArm','LowerArm','Hand']; i=min(int(k),1); c=mix(t.pos[f'J_Bip_{side}_{B[i]}'],t.pos[f'J_Bip_{side}_{B[i+1]}'],k-i); return loop(s,c,(1,0,0),w,col,lim=lambda V:np.linalg.norm((V-c)[:,1:],axis=1)<.10,nu=26,**a)
def belt(s,y,w,col,tilt=0,**a):
    t=s.t; h=t.pos['J_Bip_C_Hips']; a.setdefault('lim',lambda V:np.abs(V[:,0])<.21); return loop(s,(0,y,h[2]),(math.sin(math.radians(tilt)),math.cos(math.radians(tilt)),0),w,col,**a)
def sling(s,side,w,col,**a):
    """bag / harness strap from one shoulder to the other hip (side = +1 over her right shoulder)"""
    t=s.t; c=t.pos['J_Bip_C_Chest']; x=abs(t.pos['J_Bip_L_UpperArm'][0]); a.setdefault('lim',lambda V:(np.abs(V[:,0])<x+.015)&(V[:,1]>Y(t,'C_Hips',-.02))&(V[:,1]<Y(t,'C_Neck',.02))); return loop(s,c+[0,.0,0],norm(np.array([-side*.93,.62,0.])),w,col,**a)
def choker(s,col,w=.012,**a): t=s.t; n=t.pos['J_Bip_C_Neck']; h=t.pos['J_Bip_C_Head']; a.setdefault('lim',lambda V:np.hypot(V[:,0],V[:,2]-n[2])<.075); return loop(s,mix(n,h,.52),(0,1,-.18),w,col,under=[s.b],off=.0022,nu=30,**a)
def lapel(s,j,col,open_=.035,w=.05,y0=None,y1=None,edge=None):
    """turned-over collar along the opening of a jacket"""
    t=s.t; y0=Y(t,'C_Chest',-.05) if y0 is None else y0; y1=Y(t,'C_Neck',-.02) if y1 is None else y1; cz=t.pos['J_Bip_C_Chest'][2]
    def f(P): k=np.clip((P[...,1]-y0)/(y1-y0),0,1); xo=open_*(1+.6*np.clip((P[...,1]-Y(t,'C_Chest'))/.15,-1,1)); x=np.abs(P[...,0])-xo; return k,x,w*np.where(k<.72,sstep(0,.72,k)**.8,1-.45*sstep(.80,.83,k)*(1-sstep(.90,1.,k)))
    q=shell(j,t,.0045,lambda P,N:(lambda k,x,m:(x>-.004)&(x<m)&(P[...,1]>y0)&(P[...,1]<y1)&(P[...,2]>cz))(*f(P)),1024,'lapel'); P,N,m=q.posmap(); k,x,mm=f(P); q.sh=np.ones(q.tex.shape[:2],F); q.tex[...,:3]=hexc(col); lay(q,(x>mm-.004)*1.,edge or hexs(hexc(col)*.7)); q.gloss=.15; q.over=1; return q
def shorts(s,col,top=.045,low=-.12,off=.007): return shorts_of(s.t,s,col,top,low,off)
def shorts_of(t,s,col,top,low,off):
    q=shell(s.b,t,lambda P,N:off+.010*sstep(Y(t,'L_UpperLeg',low+.05),Y(t,'L_UpperLeg',low),P[:,1]),lambda P,N:(P[...,1]<Y(t,'C_Hips',top))&(P[...,1]>Y(t,'L_UpperLeg',low))&(np.abs(P[...,0])<.3),1024,'shorts'); P,N,m=q.posmap(); q.sh=.86+.28*fbm(P*[34,14,34],5); q.tex[...,:3]=np.clip(hexc(col)*q.sh[...,None],0,1); y=Y(t,'L_UpperLeg',low); lay(q,band(P[...,1],y,y+.016),hexs(hexc(col)*1.18)); return q
def gradient(p,col,a,b,axis=1,amt=1.):
    """colour that flows into another one between two heights"""
    P,N,m=p.posmap(); return lay(p,sstep(a,b,P[...,axis])*amt,col)
def panel(p,test,col,line=None): P,N,m=p.posmap(); k=test(P,N); lay(p,k,col); return p
