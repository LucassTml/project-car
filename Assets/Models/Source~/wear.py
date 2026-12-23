"""The wardrobe: garments cut from the source models, fitted, recoloured and painted in 3D."""
from people import *
from PIL import Image,ImageDraw,ImageFont
def cloth(p,col,strength=1.,s=40,weave=0,keep=False):
    sh=shading(p.tex,s,strength)
    if weave: P,N,m=p.posmap(); sh=sh*(1+weave*(fbm(P*[900,900,900],7,2)-.5))
    p.sh=sh; t=p.tex.copy()
    if not keep: t[...,:3]=np.clip(hexc(col)*sh[...,None],0,1)
    p.tex=t; return p
def lay(p,mask,col,a=1.,shade=1.):
    c=hexc(col) if isinstance(col,str) else col; k=(np.clip(mask,0,1)*a)[...,None]; t=p.tex.copy(); s=1+(getattr(p,'sh',np.ones(t.shape[:2],F))-1)*shade; t[...,:3]=np.clip(mix(t[...,:3],c*s[...,None],k),0,1); p.tex=t; return p
def hexs(c): return '%02x%02x%02x'%tuple(int(255*min(1,max(0,v))) for v in c)
def band(x,a,b,e=.0012): return sstep(a-e,a+e,x)*(1-sstep(b-e,b+e,x))
def text(s,size=200,col='ffffff',font='ariblk.ttf',outline=None,pad=24,extra=0):
    f=ImageFont.truetype(font,size); b=f.getbbox(s); w,h=b[2]-b[0]+pad*2,b[3]-b[1]+pad*2; im=Image.new('RGBA',(w,h),(0,0,0,0)); d=ImageDraw.Draw(im); q=tuple(int(255*c) for c in hexc(col)); o=tuple(int(255*c) for c in hexc(outline)) if outline else None; d.text((pad-b[0],pad-b[1]),s,font=f,fill=q+(255,),stroke_width=int(size*.06) if o else 0,stroke_fill=o); return np.array(im).astype(F)/255
def pixel(rows,pal,k=24):
    """pixel-art decal from strings"""
    a=np.zeros((len(rows),max(map(len,rows)),4),F)
    for y,r in enumerate(rows):
        for x,c in enumerate(r):
            if c in pal: a[y,x,:3]=hexc(pal[c]); a[y,x,3]=1
    return np.kron(a,np.ones((k,k,1),F)).astype(F)
def decal(p,img,cx,cy,w,side='front',rot=0,a=1.):
    P,N,m=p.posmap(); s=1 if side=='front' else -1; h=w*img.shape[0]/img.shape[1]; x=(cx-P[...,0])*s; y=cy-P[...,1]; r=math.radians(rot); u=x*math.cos(r)+y*math.sin(r); v=-x*math.sin(r)+y*math.cos(r); X=((u/w+.5)*img.shape[1]).astype(F); Y=((v/h+.5)*img.shape[0]).astype(F); im=img.copy(); im[...,:3]*=im[...,3:]; q=cv2.remap(cv2.GaussianBlur(im,(0,0),max(.4,img.shape[1]/(w*3000))),X,Y,cv2.INTER_LINEAR,borderValue=0); k=(q[...,3]*(N[...,2]*s>.12)*m*a)[...,None]; c=q[...,:3]/np.maximum(q[...,3:],1e-3); t=p.tex.copy(); t[...,:3]=np.clip(mix(t[...,:3],c*p.sh[...,None],k),0,1); p.tex=t; return p
Y=lambda t,b,o=0: t.pos['J_Bip_'+b][1]+o
def stitch(p,d,col,w=.0011,dash=260,axis=1):
    """dashed seam where |d|<w"""
    P,N,m=p.posmap(); q=np.sin((P[...,axis]+P[...,0]*.3)*dash*6.283/4)>-.35; return lay(p,(np.abs(d)<w)*q*m,col,.8)
# ---- tops
def vest(t,vest='6a48b0',shirt='ffffff',trim=None,src='BF'):
    p=garment(src,'Tops_01',t); o=p.tex; b=o[...,2]-o[...,0]; l=lum(o); sm=np.clip(blur(((l>.40)|((b>.22)&(l>.2))).astype(F),1.2)*1.6-.3,0,1); sh1=shading(o,30,1.0); p.sh=sh1; t2=o.copy(); lv=np.clip(l/max(np.median(l[(sm<.1)&(o[...,3]>.9)]),.02),.35,2.4); w=np.clip(l,0,1); ws=mix(hexc(shirt)*.62*np.array([.86,.88,1.06],F),hexc(shirt),sstep(.28,.9,l)[...,None]); t2[...,:3]=np.clip(mix(hexc(vest)*(lv**.75)[...,None],ws,sm[...,None]),0,1); p.tex=t2; p.shirtmask=sm; return p
def tie(t,col='c8303a',src='BF',key='Accessory'):
    p=garment(src,key,t); return cloth(p,col,.9,12)
def dress(t,col='ffffff',widen=1.,src='HF',strength=1.): return cloth(garment(src,'Tops_01',t,widen),col,strength)
def blouse(t,col,hem=None,widen=1.,sleeve=None,strength=1.,src='HF'):
    """top half of the dress: puffy long sleeves; sleeve = length 0..1 (None = full)"""
    p=dress(t,col,widen,src,strength); y=Y(t,'C_Hips') -.02 if hem is None else hem; ex=abs(t.pos['J_Bip_L_LowerArm'][0]); hx=abs(t.pos['J_Bip_L_Hand'][0]); sx=abs(t.pos['J_Bip_L_UpperArm'][0]); lim=9 if sleeve is None else sx+(hx-sx)*sleeve
    return alpha(p,lambda P,N:(P[...,1]>y)&(np.abs(P[...,0])<lim))
def sweater(t,col,hood=False,sleeve=None,hem=None,widen=1.,strength=1.,collar=None,flat=False):
    """hoodie; hood=False leaves a sweatshirt, sleeve<.5 a T-shirt"""
    p=garment('HM','Tops_01',t,widen); jn=np.array(['Hood' in n for n in p.JN]); st=np.array(['HoodString' in n for n in p.JN]); w=(p.W*jn[p.J]).sum(1); ws=(p.W*st[p.J]).sum(1)
    if not hood: c=p.UV[p.T].mean(1); k=~(((c[:,1]<.45)&((np.abs(c[:,0]-.5)<.19)|(c[:,1]<.22)&(np.abs(c[:,0]-.5)<.268)))|(ws[p.T].mean(1)>.02)); p.sec={}; p.springs=[]; p.keep(k)
    cloth(p,col,strength); sx,ex,hx=[abs(t.pos['J_Bip_L_'+b][0]) for b in('UpperArm','LowerArm','Hand')]
    if sleeve is not None: lim=sx+(hx-sx)*sleeve; alpha(p,lambda P,N:np.abs(P[...,0])<lim); P,N,m=p.posmap(); lay(p,band(np.abs(P[...,0]),lim-.016,lim),hexc(col)*.88); p.slim=lim
    if hem is not None: alpha(p,lambda P,N:P[...,1]>hem); P,N,m=p.posmap(); lay(p,band(P[...,1],hem,hem+.014),hexc(col)*.88)
    return p
def tee(t,col,sleeve=.26,hem=None,widen=.93,collar=None,**k):
    p=sweater(t,col,False,sleeve,Y(t,'C_Hips',-.045) if hem is None else hem,widen,.8); P,N,m=p.posmap(); y0=Y(t,'C_Neck'); return p
def collar(t,b,col,h=.022,off=.007,y=None,open=0):
    """neck band grown from the body"""
    y=Y(t,'C_Neck',-.012) if y is None else y; q=shell(b,t,off,lambda P,N:(P[...,1]-.35*np.abs(P[...,2]-.0)*0>y-h*.5-.45*np.clip(P[...,2]-.01,0,1))&(P[...,1]<y+h*.5-.45*np.clip(P[...,2]-.01,0,1))&(np.abs(P[...,0])<.075)&~((open>0)&(P[...,2]>0)&(np.abs(P[...,0])<open)),1024,'collar'); q.tex[...,:3]=hexc(col); q.sh=np.ones(q.tex.shape[:2],F); q.dens=.7; return q
# ---- bottoms
def trousers(t,col,widen=1.,length=1.,weave=0,strength=1.,flare=0,src='BM'):
    p=garment(src,'Bottoms_01',t,widen); l=lum(p.tex); q=p.tex.copy(); q[...,:3]=np.clip(l[...,None]*1.,0,1); p.tex=q; k=strength
    p.tex=q; sh=np.clip((l+.02)/np.maximum(blur(l,30)+.02,.05),.3,1.9); p.sh=(1+(sh-1)*.55*k)
    if weave: P,N,m=p.posmap(); p.sh=p.sh*(1+weave*(fbm(P*900,7,2)-.5))
    q[...,:3]=np.clip(hexc(col)*p.sh[...,None],0,1); p.tex=q
    if length<1: y=mix(Y(t,'L_Foot'),Y(t,'L_UpperLeg'),1-length); alpha(p,lambda P,N:P[...,1]>y); P,N,m=p.posmap(); lay(p,band(P[...,1],y,y+.016),hexc(col)*.85); p.cut=y
    if flare: push(p,lambda P,N:flare*sstep(Y(t,'L_LowerLeg',.05),Y(t,'L_Foot'),P[:,1]))
    return p
def jeans(t,col='3f5f8f',fade=.5,**k):
    p=trousers(t,col,weave=.35,**k); P,N,m=p.posmap(); ky=Y(t,'L_LowerLeg'); f=np.exp(-((P[...,1]-(ky+.11))/.12)**2)*np.clip(N[...,2],0,1)+.8*np.exp(-((P[...,1]-ky)/.035)**2)*np.clip(N[...,2],0,1); lay(p,f*fade,np.clip(hexc(col)*1.45+.12,0,1),.7); return p
def skirt(t,col,strength=1.,src='BF'):
    p=garment(src,'Bottoms_01',t); l=lum(p.tex); p.sh=np.clip((l+.03)/(np.median(l[600//2:,:])+.03),.4,1.8)**.8 if False else 1+(shading(p.tex,24,1.)-1)*.9*strength; q=p.tex.copy(); q[...,:3]=np.clip(hexc(col)*p.sh[...,None],0,1); p.tex=q; return p
# ---- on the skin
def legs(b,t,col,top=None,bottom=None,a=1.,sheer=0):
    """tights / leggings / socks painted on the body skin"""
    P,N,m=b.posmap(); top=Y(t,'C_Hips',.05) if top is None else top; k=(P[...,1]<top)*(np.abs(P[...,0])<.3); 
    if bottom: k=k*(P[...,1]>bottom)
    tx=b.tex.copy(); base=lum(tx); c=hexc(col); s=np.clip(base/np.maximum(blur(base,40),.1),.7,1.2); col3=c*s[...,None]
    if sheer: col3=mix(col3,tx[...,:3],sheer*np.clip(N[...,2],0,1)[...,None])
    tx[...,:3]=mix(tx[...,:3],col3,(k*a)[...,None]); b.tex=tx; return b
# ---- shoes
def shoes(t,upper='7a4a30',sole='f4f1ea',src='BF',sneaker=True,key='Shoes_01'):
    p=garment(src,key,t); l=lum(p.tex); p.sh=np.clip((l+.02)/(blur(l,20)+.02),.55,1.6); q=p.tex.copy(); q[...,:3]=np.clip(hexc(upper)*p.sh[...,None],0,1); p.tex=q; P,N,m=p.posmap(); y=P[...,1]-P[...,1][m].min()
    if sneaker:
        lay(p,1-sstep(.022,.024,y),sole); lay(p,band(y,.022,.0245),hexc(sole)*.72); zt=t.pos['J_Bip_L_ToeBase'][2]; lay(p,sstep(zt+.032,zt+.034,P[...,2])*(y>.02)*(y<.05),sole,.95)
        fx=np.abs(np.abs(P[...,0])-abs(t.pos['J_Bip_L_Foot'][0])); z=P[...,2]-t.pos['J_Bip_L_Foot'][2]
        for i in range(4): lay(p,band(z,.035+i*.016,.041+i*.016)*(fx<.02)*(N[...,1]>.35),'ffffff')
    else: lay(p,1-sstep(.018,.020,y),sole)
    p.name='shoes'; p.dens=.8; p.gloss=.18 if sneaker else .55; return p
def boots(t,b,col,h=.2,sole='2a2422',off=.012,laces='d8c8a0'):
    """work boot: loafer foot + shaft grown from the leg"""
    s=shoes(t,col,sole,sneaker=False); y0=Y(t,'L_Foot',-.035); y1=Y(t,'L_Foot')+h-.06; q=shell(b,t,lambda P,N:off+.010*sstep(y1-.05,y1,P[:,1])+.006*(1-sstep(y0,y0+.05,P[:,1])),lambda P,N:(P[...,1]>y0-.03)&(P[...,1]<y1)&(P[...,2]<t.pos['J_Bip_L_Foot'][2]+.075),1024,'boot'); P,N,m=q.posmap(); f=fbm(P*[30,60,30],3); q.sh=.82+.36*f; q.tex[...,:3]=np.clip(hexc(col)*q.sh[...,None],0,1); lay(q,band(P[...,1],y1-.016,y1),hexc(col)*.7); fx=np.abs(np.abs(P[...,0])-abs(t.pos['J_Bip_L_Foot'][0]))
    for i in range(int((y1-y0)/.022)): y=y0+.02+i*.022; lay(q,band(P[...,1]+fx*.35,y,y+.006)*(fx<.026)*(N[...,2]>.35),laces)
    q.dens=.7; q.gloss=.5; return [s,q]
def socks(b,t,col,h=.1): return legs(b,t,col,top=Y(t,'L_Foot')+h)
# ---- edges, wraps
def loops(p,sel):
    """boundary vertices satisfying sel(P)"""
    _,inv=np.unique(np.round(p.P*1e4).astype(np.int64),axis=0,return_inverse=True); inv=inv.ravel(); T=inv[p.T]; E=np.sort(np.concatenate([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]]),1); u,c=np.unique(E,axis=0,return_counts=True); b=np.unique(u[c==1]); first=np.full(inv.max()+1,-1); first[inv[::-1]]=np.arange(len(inv))[::-1]; i=first[b]; return i[sel(p.P[i])]
def strip(rows,W,JN,col,name='strip',closed=True,v2=False):
    """surface from rows of points (r,n,3), weights from (J,W) per column"""
    r,n=len(rows),len(rows[0]); P=np.concatenate(rows); T=[]
    for j in range(r-1):
        for i in range(n if closed else n-1): a=j*n+i; b=j*n+(i+1)%n; T+=[(a,b,a+n),(b,b+n,a+n)]
    T=np.array(T); N=np.zeros((len(P),3)); g=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]); [np.add.at(N,T[:,k],g) for k in range(3)]; N=norm(N); c=P.mean(0); 
    if ((P-c)*[1,0,1]*N).sum()<0: N=-N; T=T[:,[0,2,1]]
    J,Wt=W; uv=np.stack([np.tile(np.linspace(0,1,n),r),np.repeat(np.linspace(0,1,r),n)],1); return Part(P,N,uv,T,JN,np.tile(J,(r,1)) if len(J)==n else J,np.tile(Wt,(r,1)) if len(Wt)==n else Wt,col if not isinstance(col,str) else solid(col,16),None,'cloth',1,name)
def rib(p,t,col,h=.024,inward=.9,n=40,ymin=None,shade=True,gap=0):
    """collar ribbing along the neck hole of a top"""
    nk=t.pos['J_Bip_C_Neck']; ymin=nk[1]-.09 if ymin is None else ymin; i=loops(p,lambda P:(np.abs(P[:,0])<.13)&(P[:,1]>ymin)); Q=p.P[i]; ang=np.arctan2(Q[:,0],Q[:,2]-nk[2]); bins=np.linspace(-math.pi,math.pi,n,endpoint=False) if not gap else np.linspace(math.radians(gap),2*math.pi-math.radians(gap),n); R=[];K=[]
    for a in bins:
        d=np.abs((ang-a+math.pi)%(2*math.pi)-math.pi); w=np.exp(-(d/.13)**2)+1e-9; R.append((Q*w[:,None]).sum(0)/w.sum()); K.append(i[d.argmin()])
    R=np.array(R); K=np.array(K); ax=np.array([nk[0],0,nk[2]]); inn=(ax-R)*[1,0,1]; dist=np.linalg.norm(inn,axis=1,keepdims=True); inn=norm(inn); inward=np.clip((dist-.052)/h,.2,inward*2.4) if not gap else inward; a=R-inn*.0035; b=R+inn*h*inward*.5+[0,h*.55,0]+0; c=R+inn*h*inward+[0,h,0]; e=c+inn*.004-[0,.004,0]; tx=np.ones((32,256,4),F); u=np.arange(256); s=.92+.10*np.sin(u/256*6.283*64)[None]; tx[...,:3]=hexc(col)*s[...,None]; q=strip([a-[0,.004,0],a,b,c,e],(p.J[K],p.W[K]),p.JN,tx.clip(0,1),'rib',not gap); q.src=p.src; q.dens=1.; q.sec=p.sec; q.springs=[]; return q
def wrap(t,b,under,y0,y1,th0=85,th1=-85,off=.008,nu=25,nv=22,shape=None,flare=0,follow=.55,ends=.0):
    """cloth panel hung around the body in front of everything in `under` (aprons, coat tails). th 0 = front, +90 = her right. shape(u,v)->alpha"""
    V=np.concatenate([p.P for p in under]); a=np.degrees(np.arctan2(V[:,0],V[:,2])); r=np.hypot(V[:,0],V[:,2]); k=np.abs(V[:,0])<.30; V,a,r=V[k],a[k],r[k]; G=np.zeros((nv,nu)); ys=np.linspace(y0,y1,nv); ths=np.linspace(th0,th1,nu)
    for j,y in enumerate(ys):
        for i,th in enumerate(ths): d=np.abs((a-th+180)%360-180); q=(np.abs(V[:,1]-y)<.022)&(d<11); G[j,i]=r[q].max() if q.any() else 0
    for j in range(1,nv): G[j]=np.maximum(G[j],G[j-1]*(1-.004)) if ys[j]<t.pos['J_Bip_C_Hips'][1]+.03 else np.where(G[j]==0,G[j-1],G[j])
    G=cv2.GaussianBlur(np.maximum(G,.05).astype(F),(0,0),1.1); P=[];J=[];W=[]; hp=t.pos['J_Bip_C_Hips'][1]; kn=t.pos['J_Bip_L_LowerLeg'][1]; JN=['J_Bip_C_Hips','J_Bip_C_Spine','J_Bip_C_Chest','J_Bip_C_UpperChest','J_Bip_L_UpperLeg','J_Bip_R_UpperLeg']; ys_b=[t.pos[n][1] for n in JN[:4]]
    for j,y in enumerate(ys):
        for i,th in enumerate(ths):
            e=math.radians(th); rr=G[j,i]+off+flare*max(0,(hp-y))+.004*math.sin(i*1.9)*max(0,hp-y)*3; x,z=math.sin(e)*rr,math.cos(e)*rr; P.append((x,y,z))
            if y>=hp: q=np.interp(y,ys_b,[0,1,2,3]); lo=int(min(q,2)); f=q-lo; J.append([lo,lo+1,0,0]); W.append([1-f,f,0,0])
            else: q=min(1,(hp-y)/.13)*follow; s=sstep(-.05,.05,x); J.append([0,4,5,0]); W.append([1-q,q*(1-s),q*s,0])
    P=np.array(P); rows=[P[j*nu:(j+1)*nu] for j in range(nv)]; p=strip(rows,(np.array(J),np.array(W)),JN,np.ones((1024,1024,4),F),'wrap',False); p.dens=.6
    if shape: U,Vv=np.meshgrid((np.arange(1024)+.5)/1024,(np.arange(1024)+.5)/1024); p.tex[...,3]=shape(U,Vv).astype(F)
    p.sh=np.ones((1024,1024),F); return p
def rowsj(p): return p
def fabric(p,col,folds=.18,seed=1,vert=True):
    """plain painted cloth with soft vertical folds"""
    h,w=p.tex.shape[:2]; U,V=np.meshgrid(np.linspace(0,1,w),np.linspace(0,1,h)); f=fbm(np.stack([U*9,V*2.2,U*0],-1),seed,3); g=fbm(np.stack([U*30,V*5,U*0],-1),seed+4,2); p.sh=(1+folds*(f-.5)*2+folds*.5*(g-.5)).astype(F); p.tex[...,:3]=np.clip(hexc(col)*p.sh[...,None],0,1); return p
def jacket(t,col,widen=1.05,open=.035,hem=None,strength=1.,rib_=None,sleeve=None,hood=False,zipc='c8ccd4'):
    """open jacket from the sweatshirt: front gap `open` half width (0 = zipped)"""
    p=sweater(t,col,hood,sleeve,hem,widen,strength); P,N,m=p.posmap(); f=P[...,2]>t.pos['J_Bip_C_Chest'][2]; x=np.abs(P[...,0])
    if open>0: alpha(p,lambda P,N:~((np.abs(P[...,0])<open*(1+.6*np.clip((P[...,1]-Y(t,'C_Chest'))/.15,-1,1)))&(P[...,2]>t.pos['J_Bip_C_Chest'][2]))); xo=open*(1+.6*np.clip((P[...,1]-Y(t,'C_Chest'))/.15,-1,1)); lay(p,band(x,xo,xo+.005)*f,zipc,.9); lay(p,band(x,xo+.005,xo+.018)*f,hexc(col)*.82)
    else: lay(p,(x<.0035)*f,zipc); lay(p,band(x,.0035,.011)*f,hexc(col)*.78)
    if open>0: p.collar=rib(p,t,rib_ or hexs(hexc(col)*.8),.030,.35,gap=30)
    if rib_: hy=P[...,1][m].min(); lay(p,band(P[...,1],hy-.01,hy+.035),rib_); hx=np.abs(P[...,0][m]).max(); lay(p,sstep(hx-.045,hx-.043,x),rib_)
    return p
def uniform(t,shirt,trim=None,buttons='f4f0e8',src='BF',collarc=None,pocket=True):
    """short sleeved work shirt with collar"""
    p=vest(t,shirt,collarc or shirt,src=src); P,N,m=p.posmap(); f=(N[...,2]>.2); p.sh=np.ones(p.tex.shape[:2],F)*np.clip(lum(p.tex)/max(lum(hexc(shirt)[None])[0],.05),.5,1.25); lay(p,band(np.abs(P[...,0]),.0100,.0112)*f*(P[...,1]<Y(t,'C_UpperChest',-.01)),hexc(shirt)*.68)
    for i in range(6): y=Y(t,'C_UpperChest',-.035)-i*.045; lay(p,(np.hypot(P[...,0],P[...,1]-y)<.0042)*f,buttons,1,.4)
    if pocket: c=(np.abs(np.abs(P[...,0])-.060)<.025)&(np.abs(P[...,1]-Y(t,'C_UpperChest',-.055))<.026); e=(np.abs(np.abs(P[...,0])-.060)<.0235)&(np.abs(P[...,1]-Y(t,'C_UpperChest',-.055))<.0245); lay(p,(c&~e)*f,hexc(shirt)*.62); lay(p,band(P[...,1],Y(t,'C_UpperChest',-.043),Y(t,'C_UpperChest',-.0415))*c*f,hexc(shirt)*.62)
    if trim: sx=np.abs(P[...,0]); hx=sx[m].max(); lay(p,sstep(hx-.014,hx-.012,sx),trim)
    return p
