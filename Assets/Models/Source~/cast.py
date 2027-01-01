"""Everybody who lives in town. python cast.py [ids...]  -> out/   (then GirlBaker makes the prefabs)"""
import sys,time
from wear import *
from detail import *
from folds import *
OUT=os.path.abspath(os.path.join(HERE,'..','..','..','GirlOut')); CAST={}
def person(f): CAST[f.__name__]=f; return f
SKIN=dict(pale='fdece4',fair='fbdfcd',warm='f5cfb3',tan='e3ae86',brown='b97b56',dark='85503a')
def H(*c): return [(i/(len(c)-1),x) for i,x in enumerate(c)]
HAIR=dict(black=H('0d0b12','1b1720','2f2a38','6a647c'),brown=H('2e1712','5a3220','8a5434','d09a6c'),chestnut=H('3a1a12','74371f','a8592f','eaa468'),blonde=H('8a5a22','d09a42','f2cc74','fff0b8'),grey=H('5a5a64','8e8e98','bcbcc6','eeeef4'),white=H('9a9aa8','cfcfda','eeeef4','ffffff'),red=H('4a0c18','a01a2a','de3a40','ff9486'),orange=H('7a2c10','c8541c','f58a34','ffc888'),dkbrown=H('1c100e','38221c','5a3a2c','a07a60'))
class Who:
    """collects the pieces of one person"""
    def __init__(s,id,height,skin='fair',base='BF',rad={},length={},**meta):
        s.id,s.h,s.skin=id,height,SKIN.get(skin,skin); s.t=space(base).scaled(rad,length); s.base=base; s.b=body(s.t,base,s.skin); s.over=[]; s.acc=[]; s.hair=[]; s.fc=[]; s.meta=meta; s.dark=lum(hexc(s.skin)[None])[0]<.6
    def wear(s,*p):
        for q in p: s.over+=q if isinstance(q,list) else [q]+([q.collar] if hasattr(q,'collar') else [])
        return p[0]
    def face(s,model,eyes,brow,blush=.4,lips=None,line='33202a',shape={},hl='big',style='',mk={},**k):
        bl=('e86a5a' if s.dark else 'ff8f88',blush) if blush else None; s.fc=face(model,s.t,s.skin,eyes,brow,line,shape,makeup(bl,lips=lips,**mk),hl=hl,iris_style=style,**k); return s
    def add(s,name,bone='C_Head',pos=(0,0,0),rot=(0,0,0),scale=1,**c): s.acc+=acc(name,s.t,'J_Bip_'+bone,pos,rot,scale,{k.lstrip('_'):v for k,v in c.items()}); return s
    def locks(s,tex,name,fn,**k): L=Locks(s.t,tex,name,**k); fn(L); s.hair.append(L.part()); return s
    def nocollar(s,j): s.over=[q for q in s.over if q is not getattr(j,'collar',None)]; return j
    def hat(s,line=.128,rx=.112,ry=.120,rz=.098):
        """press the hair under a hat"""
        h=s.t.pos['J_Bip_C_Head']; k=s.t.headr; c=np.array([0,line-.02,.0])
        for p in s.hair:
            q=(p.P-h)/k-c; w=sstep(.0,.03,q[:,1]); r=np.sqrt((q[:,0]/rx)**2+(q[:,1]/rz)**2+(q[:,2]/ry)**2); f=np.where(r>1,1/np.maximum(r,1e-6),1); p.P=(q*(1+(f-1)*w)[:,None]+c)*k+h; p.pm=None
        return s
    def under(s,p,jacket=None):
        """shorten the sleeves of a shirt worn under a jacket"""
        B=s.b; P,N,m=B.posmap(); B.sh=np.ones(B.tex.shape[:2],F); lay(B,(np.abs(P[...,0])<.125)*(P[...,1]<Y(s.t,'C_UpperChest',.045))*(P[...,1]>Y(s.t,'C_Hips')),np.median(p.tex[p.tex[...,3]>.9][:,:3],0)*.95)   # skin between shirt and jacket takes the shirt colour
        x=abs(s.t.pos['J_Bip_L_UpperArm'][0]); alpha(p,lambda P,N:np.abs(P[...,0])<x+.012+.07*sstep(-.05,-.09,P[...,1]-s.t.pos['J_Bip_L_UpperArm'][1])+9*(P[...,1]<Y(s.t,'C_Spine'))); push(p,lambda P,N:-.006*sstep(x-.05,x,np.abs(P[:,0]))-.018*sstep(Y(s.t,'C_Hips'),Y(s.t,'C_Spine'),P[:,1])*sstep(.045,.09,np.abs(P[:,0]))); return p
    def tuck(s,p,y): alpha(p,lambda P,N:P[...,1]>y); return p
    def beard(s,stops,full=1.,stache=1.,off=.011):
        f=next(p for p in s.fc if p.name=='face'); my=-.0632
        def mk(x,y,z):
            ax=np.abs(x); up=np.interp(ax,[0,.016,.03,.05,.075,.095],[my-.009,my-.006,my+.004,my+.018,my+.036,my+.052]); b=(1-sstep(up-.003,up+.003,y))*(z>f.eye[2]-.085)*full
            st=np.exp(-((y-(my+.0105-.011*(ax/.024)**1.6))/.0068)**2*1.2)*(1-sstep(.021,.027,ax))*(z>f.eye[2]-.03)*stache*1.25; return np.maximum(b,st)
        s.fc.append(faceshell(f,mk,off,stops)); return s
    def done(s,shadow=.5,keepskin=False,**m):
        for k,j in enumerate(s.over):   # what is worn under a jacket must not poke through it
            if hasattr(j,'collar'):
                for q in s.over[:k]:
                    if q.name in('Tops_01','tank','tee','top'): hide(q,[j],.07,.032,1); push(q,lambda P,N:-.013*sstep(.045,.085,np.abs(P[:,0])))
                    if q.name in('Tops_01','tank','tee','top','bib') and len(q.T): beneath(q,j)
        for q in s.over: trim(q)      # cut-off sleeves are gone before straps and bracelets are fitted
        s.over=[q for q in s.over if len(q.T)]
        if s.id.split('_')[0] in EXTRA and '_' not in s.id: EXTRA[s.id](s)
        for q in s.over: folds(q,s.t); dress_up(q,s.t)
        tidy(s)
        s.over=[q for q in s.over if len(q.T)]; late=getattr(s,'over_late',[]); b=slim(s,s.b if keepskin else legless(s,swallow(hide(s.b,s.over),s.over))); s.meta.update(m); mt=s.meta; hairshadow(next(p for p in s.fc if p.name=='face'),[h for h in s.hair if h.name!='scalp'] or [b],a=shadow if s.hair else 0); export(OUT,s.id,s.t,[b]+s.over+late+s.hair+s.acc,s.fc,s.h,size=mt.pop('size',2048),fsize=mt.pop('fsize',1024),meta=mt)
EXTRA={}
YB=lambda s,b,o=0: Y(s.t,b,o)
# =================================================================== main cast
@person
def akemi():
    s=Who('akemi',1.70,'fair',rad={'spine':.95,'chest':.97},length={'upperleg':1.09,'lowerleg':1.1,'spine':1.02}); t=s.t; legs(s.b,t,'2c2438',sheer=.22)
    v=s.wear(vest(t,'6438b4','ffffff')); P,N,m=v.posmap(); body_=(1-v.shirtmask)*(P[...,1]<YB(s,'C_UpperChest',.05)); v.sh=np.clip(lum(v.tex)/lum(hexc('6438b4')[None])[0],.5,1.3); hy=YB(s,'C_Hips'); 
    for o,c in((.075,'e8b83a'),(.084,'e8b83a')): lay(v,band(P[...,1],hy+o,hy+o+.0045)*body_,c)
    ar=((np.abs(((P[...,0]*90+ (P[...,1]*90).round())%2)-1)<.0)); s.wear(skirt(t,'2e2a44')); P,N,m=s.over[-1].posmap(); y0=P[...,1][m].min(); lay(s.over[-1],band(P[...,1],y0+.016,y0+.022),'e8b83a')
    s.wear(tie(t,'e0a82c')); s.wear(boots(t,s.b,'3a2430',.30,sole='1c1418',laces='e0b050')); s.add('badge','C_UpperChest',(-.0,-.028,.012),rot=(-6,0,0),ff7ab0='6438b4'); s.add('pencil',pos=(-.104,.093,.012),rot=(-12,6,0),scale=1.15); s.add('gear',pos=(.093,.128,.055),rot=(-12,58,0),scale=1.25); s.add('gear',pos=(.104,.104,.050),rot=(-8,66,20),scale=.85,d8b050='c8ccd8'); s.add('watch','L_Hand')
    s.face('Shino',('9a3a08','ffb224','fff4a8'),'8e1c2c',.28,('d84858',.62),'3a0e1c',dict(tilt=.16,jaw=.93,eye=1.07,eyew=1.07,chin=.002),hl='sharp',style='ring',mk=dict(shadow=('c86a80',.4),mole=(.0365,-.024)))
    s.hair=hair('Shino',t,H('5a0c1c','b41a30','ea3c46','ffa08c'),root=('3a0818',.16)); s.done(ring=.5)
@person
def mika():
    s=Who('mika',1.61,'tan','HF'); t=s.t; d=s.wear(dress(t,'8c22d8')); P,N,m=d.posmap(); y=P[...,1]; x=np.abs(P[...,0]); hx=x[m].max(); y0=y[m].min(); lay(d,band(y,y0+.03,y0+.040),'ffd050',1,.5); lay(d,band(y,y0+.048,y0+.052),'ffd050',1,.5); lay(d,(1-sstep(y0+.028,y0+.03,y)),'ff5ab4'); lay(d,sstep(hx-.055,hx-.053,x),'ff5ab4'); lay(d,band(x,hx-.062,hx-.055),'ffd050',1,.5); lay(d,(y>YB(s,'C_Neck',-.03))*(x<.1),'ff5ab4')
    k=np.arctan2(P[...,0],P[...,2])/6.2832*22; hv=(y-y0-.12)/.05; sx,sy=(k+.5*(np.floor(hv)%2))%1-.5,hv%1-.5; r=np.hypot(sx*.9,sy); a=np.arctan2(sy,sx); lay(d,(r<.16+.09*np.cos(a*5))*(y<YB(s,'C_Hips'))*(y>y0+.07),'ffc8f0',.8); lay(d,band(y,YB(s,'C_Spine',-.022),YB(s,'C_Spine',-.004))*(x<.13),'ff5ab4',1,.8)
    legs(s.b,t,'2a1c3a',top=YB(s,'L_LowerLeg',.13)); P,N,m=s.b.posmap(); lay(s.b,band(P[...,1],YB(s,'L_LowerLeg',.115),YB(s,'L_LowerLeg',.13)),'ff5ab4'); sh=garment('HF','Shoes_01',t); s.wear(cloth(sh,'ff4aa8',.8)); s.add('hoops'); s.add('bracelets','L_Hand'); s.add('bow','C_UpperChest',(0,.045,.108),rot=(-14,0,0),scale=1.15,e0405a='ffd050',c8304a='ff5ab4')
    s.face('HF',('b83c00','ff961a','fff08a'),'3a2434',.55,('ff3a80',.65),'1c0c18',dict(eye=1.1,eyew=1.08,jaw=.94,tilt=.06),mk=dict(shadow=('e85ac8',.6)),style='star')
    s.hair=hair('HF',t,H('181022','35264c','68489a','c8a0f0'),tip=('ff4ab0',.5,.92)); s.add('bow',pos=(.09,.165,.03),rot=(0,40,12),scale=.8,e0405a='ff4ab0',c8304a='ffd050'); s.done(ring=.5)
@person
def sakura():
    s=Who('sakura',1.67,'pale','G',length={'upperleg':1.03,'lowerleg':1.03}); t=s.t; d=garment('G','Onepice',t); d.sh=np.ones(d.tex.shape[:2],F); s.wear(d); sh=garment('G','Shoes_01',t); s.wear(sh)
    s.face('G',('b0246a','ff8ac0','ffe8f4'),'e89ab8',.45,('f0608a',.55),'6a3048',dict(tilt=.09,eye=1.02),mk=dict(shadow=('f090b0',.45),mole=(-.034,-.030)),hl='soft',style='star'); s.hair=hair('G',t,H('b87a98','eec4d8','fff0f4','ffffff'),tip=('ff86b8',.42,.9)); s.add('flower',pos=(-.10,.135,.045),rot=(0,-62,0),scale=1.7); s.add('flower',pos=(-.108,.108,.036),rot=(0,-68,40),scale=1.2,ff9ac0='ffe0ec'); s.done(ring=.45)
@person
def luna():
    s=Who('luna',1.64,'pale','F'); t=s.t; d=garment('F','Onepice',t); d.sh=np.ones(d.tex.shape[:2],F); s.wear(d); P,N,m=s.b.posmap(); c=s.b.tex[...,:3]; sk=((c[...,0]>c[...,2]+.02)&(P[...,1]<YB(s,'C_Hips',.03))&(np.abs(P[...,0])<.3)).astype(F); s.b.sh=np.ones(c.shape[:2],F); lay(s.b,blur(sk,1.),'2a2a6a'); s.wear(garment('F','Shoes_01',t)); s.face('F',('2a3a90','7ae0ff','f0ffff'),'9ab0e0',.28,('b86a90',.4),'20244a',dict(jaw=.95),hl='soft',style='ring',clean=False); s.hair=hair('F',t,H('6a80b8','b4c8ea','e6f0ff','ffffff'),tip=('6ad8f0',.62,1.02)); s.done(ring=.5)
def twin(id,**k):
    s=Who(id,1.59,'fair',**k); return s
@person
def yuki():
    s=Who('yuki',1.59,'fair'); t=s.t; u=s.wear(uniform(t,'fff8ee','ffb8c8',buttons='e8a0b0',pocket=False)); s.wear(trousers(t,'c8b0a0',widen=1.0)); s.wear(shoes(t,'b87858','fff4e8',sneaker=False)); s.wear(tie(t,'ff9ab0'))
    a=wrap(t,s.b,s.over[:2],YB(s,'C_Chest',.075),YB(s,'L_UpperLeg',-.30),88,-88,.009,flare=.05,shape=lambda u,v:(np.abs(u-.5)<np.where(v<.30,.20+.9*np.clip(v-.17,0,1)**1.2,.5))*(v<.985-.12*(2*np.abs(u-.5))**4)); fabric(a,'fffdf8',.10); U,V=np.meshgrid(np.linspace(0,1,1024),np.linspace(0,1,1024)); lay(a,sstep(.955,.96,V+.12*(2*np.abs(U-.5))**4),'ffb8c8'); 
    for (cx,cy,q) in((.5,.52,1.),): st=text('ESTRELA',160,'d8607a','comicbd.ttf'); 
    a.tex=stamp(a.tex,st,.5,.20,.26); a.tex=stamp(a.tex,starimg('ffcf5a'),.5,.105,.075); 
    for i in range(9): a.tex=stamp(a.tex,starimg('ffd8a0'),.08+.105*i,.86+.03*(i%2),.028)
    s.wear(a); s.add('toque',pos=(0,-.012,.004),rot=(-5,0,0),scale=1.02); s.face('D',('9a4a20','ffa860','fff0c0'),'6a6a7c',.8,('ff8a88',.35),'4a3038',dict(eye=1.1,jaw=.96,cheek=.04),hl='big',mk=dict(freckles=.0)); s.hair=hair('D',t,H('8088a0','c2cadc','f0f4fc','ffffff'),tip=('b8c8f0',.7,1.05)); s.hat(.140,.104,.110,.075); s.done(ring=.45)
@person
def yumi():
    s=Who('yumi',1.59,'fair'); t=s.t; u=s.wear(uniform(t,'f4c21c','c8302a',collarc='f4c21c')); P,N,m=u.posmap(); lay(u,band(P[...,1],YB(s,'C_Chest',-.05),YB(s,'C_Chest',-.015)),'c8302a'); s.wear(jeans(t,'35507e')); s.wear(shoes(t,'c8302a')); s.add('badge','C_UpperChest',(0,-.02,.012),ff7ab0='2a6fc8'); s.add('fannypack','C_Hips',(0,.03,.004),e8743a='3a3a44',c05a28='c8302a')
    s.face('D',('4a6ab0','a8d0ff','ffffff'),'6a6a7c',.45,None,'4a3038',dict(eye=.93,eyew=1.05,jaw=.97,cheek=.03,tilt=-.12),hl='dull'); s.hair=hair('D',t,H('8088a0','c2cadc','f0f4fc','ffffff'),tip=('ffd070',.6,1.0),sx=-1); fixflip(s.hair); s.add('cap_front',pos=(0,-.004,0),rot=(-4,0,0),scale=1.01); s.hat(); s.done(ring=.4,sleepy=.35)
def fixflip(hs):
    for h in hs:
        if h.name=='hair': h.T=h.T[:,[0,2,1]]; h.N=h.N*[-1,1,1]
    return hs
def stamp(tex,img,cx,cy,w,a=1.):
    """paste an image into a texture at uv centre, width in uv"""
    H_,W_=tex.shape[:2]; pw=max(2,int(w*W_)); ph=max(2,int(pw*img.shape[0]/img.shape[1])); im=resize(img,pw,ph); x,y=int(cx*W_-pw/2),int(cy*H_-ph/2); t=tex.copy(); x0,y0=max(x,0),max(y,0); x1,y1=min(x+pw,W_),min(y+ph,H_); q=im[y0-y:y1-y,x0-x:x1-x]; k=q[...,3:]*a; t[y0:y1,x0:x1,:3]=mix(t[y0:y1,x0:x1,:3],q[...,:3],k); return t
def starimg(c,n=5,size=128,inner=.45,rot=0):
    im=Image.new('RGBA',(size*4,size*4)); d=ImageDraw.Draw(im); r=size*1.9; pts=[(size*2+math.sin(i*math.pi/n+rot)*(r if i%2==0 else r*inner),size*2-math.cos(i*math.pi/n+rot)*(r if i%2==0 else r*inner)) for i in range(2*n)]; d.polygon(pts,fill=tuple(int(255*x) for x in hexc(c))+(255,)); return np.array(im.resize((size,size),Image.LANCZOS)).astype(F)/255
@person
def bia():
    s=Who('bia',1.63,'tan',length={'upperleg':1.04,'lowerleg':1.04}); t=s.t; top=s.wear(tee(t,'ffd21e',.24,widen=.92)); P,N,m=top.posmap(); lay(top,band(np.abs(P[...,0]),top.slim-.016,top.slim),'128a48'); s.wear(rib(top,t,'128a48')); decal(top,text('10',300,'128a48','ariblk.ttf'),0,YB(s,'C_Chest',.03),.12); decal(top,text('BIA',200,'128a48'),0,YB(s,'C_UpperChest',.02),.10,'back'); decal(top,text('10',300,'128a48'),0,YB(s,'C_Chest',.0),.17,'back'); decal(top,starimg('128a48'),-.062,YB(s,'C_UpperChest',-.005),.026)
    sh=s.wear(trousers(t,'2456c0',length=.66,widen=1.16)); P,N,m=sh.posmap(); lay(sh,band(np.abs(np.abs(P[...,0])-.125),0,.012)*(np.abs(N[...,0])>.75),'ffffff'); legs(s.b,t,'ffffff',top=YB(s,'L_LowerLeg',-.03)); P,N,m=s.b.posmap(); s.b.sh=np.ones(s.b.tex.shape[:2],F); lay(s.b,band(P[...,1],YB(s,'L_LowerLeg',-.055),YB(s,'L_LowerLeg',-.045)),'128a48'); lay(s.b,band(P[...,1],YB(s,'L_LowerLeg',-.075),YB(s,'L_LowerLeg',-.065)),'ffd21e'); s.wear(shoes(t,'18a058','fafafa')); s.add('bracelets','R_Hand',ff6aa8='128a48',c_6ad8e0='ffd21e',rot=(0,180,0))
    s.face('Shino',('1c6a34','5ad070','e8ffb0'),'4a2616',.5,('e8705a',.3),'2c1410',dict(eye=1.08,jaw=.97,cheek=.03),mk=dict(freckles=1.),style='ring'); tx=strandtex(HAIR['chestnut'],3); s.hair=[scalp(t,HAIR['chestnut'])]; s.locks(tx,'p',lambda L:(pulled(L,(0,.175,-.105)),tail(L,(0,.178,-.112),.26,18,.032,.05,(0,.1,-1),up=.035,curl=.012),ring(L,(0,.178,-.114),.02,(0,.1,-1)),sidelocks(L,.10,.018,64)),stiff=.35,grav=.12); s.hair+=bangs('HF',t,HAIR['chestnut']); s.add('flower',pos=(-.095,.14,.045),rot=(0,-60,0),scale=1.35,ff9ac0='ffffff'); s.done()
@person
def nina():
    s=Who('nina',1.56,'pale'); t=s.t; top=s.wear(sweater(t,'b9a4ff',True,widen=1.08)); P,N,m=top.posmap(); hy=P[...,1][m].min(); lay(top,band(P[...,1],hy-.01,hy+.04),'7a5ae8'); hx=np.abs(P[...,0][m]).max(); lay(top,sstep(hx-.05,hx-.048,np.abs(P[...,0])),'7a5ae8'); decal(top,pixel(['.##...##.','####.####','#########','#########','.#######.','..#####..','...###...','....#....'],{'#':'ff5a9a'}),0,YB(s,'C_Chest',.01),.085); decal(top,text('REC',200,'ffffff'),0,YB(s,'C_UpperChest',-.03),.11,'back')
    legs(s.b,t,'2a2640'); P,N,m=s.b.posmap(); s.b.sh=np.ones(s.b.tex.shape[:2],F); s.wear(skirt(t,'3c3560')); s.wear(shoes(t,'8affe0','ffffff')); s.add('headphones',scale=1.0); 
    s.face('F',('5a2ab0','c88aff','ffe0ff'),'5a8a8a',.6,('ff8ab0',.4),'30204a',dict(eye=1.1,jaw=.95),style='star'); s.hair=hair('E',t,H('2a7a80','58c8c0','98f0e0','e8fff8'),scale=1.07,drop=lambda q,l:False,tip=('b088ff',.45,.95)); s.done()
@person
def duda():
    s=Who('duda',1.66,'brown',length={'upperleg':1.05,'lowerleg':1.05}); t=s.t; te=s.wear(shell(s.b,t,.005,lambda P,N:(P[...,1]>Y(t,'C_Hips'))&(P[...,1]<Y(t,'C_Neck',-.045))&(np.abs(P[...,0])<.16),1024,'top')); te.tex[...,:3]=hexc('1c1c24'); te.sh=np.ones(te.tex.shape[:2],F)
    j=s.wear(jacket(t,'f07a1e',1.02,.032,hem=YB(s,'C_Hips',.0),rib_='2a2a32')); P,N,m=j.posmap(); x=np.abs(P[...,0]); lay(j,band(P[...,1],YB(s,'C_Chest',-.03),YB(s,'C_Chest',.0))*(x<.2),'e8f0d8',1,.3); lay(j,band(x,abs(t.pos['J_Bip_L_LowerArm'][0])-.045,abs(t.pos['J_Bip_L_LowerArm'][0])-.015),'e8f0d8',1,.3); lay(j,(P[...,1]>YB(s,'C_UpperChest',.03))*(x<.3),'2a2a32'); decal(j,text('DUDA EXPRESS',140,'ffffff'),0,YB(s,'C_UpperChest',.0),.19,'back')
    p=s.wear(jeans(t,'2e3444',widen=.98)); P,N,m=p.posmap(); ky=YB(s,'L_LowerLeg'); lay(p,band(P[...,1],ky-.05,ky+.055)*(N[...,2]>.05),'1a1c22'); lay(p,band(P[...,1],ky-.004,ky+.004)*(N[...,2]>.05),'f07a1e'); s.tuck(p,YB(s,'L_Foot',.115)); s.wear(boots(t,s.b,'26262c',.2,sole='f07a1e',laces='f07a1e')); s.add('fannypack','C_Hips',(0,.045,.002),e8743a='26262c',c05a28='f07a1e'); s.add('studs')
    s.face('HF',('4a2470','b06aff','f0d0ff'),'1c1014',.4,('c04a4a',.4),'140a0c',dict(tilt=.08,jaw=.95),hl='sharp'); tx=strandtex(HAIR['black'],4,tip=('38e0a8',.42,.85)); s.hair=[scalp(t,HAIR['black'])]; s.locks(tx,'c',lambda L:curls(L,.17,190,.0092,4.0,.021,42,vol=.026),stiff=.5,grav=.05); s.done(ring=.25)
@person
def rafa():
    s=Who('rafa',1.60,'warm'); t=s.t; tk=s.wear(shell(s.b,t,.005,lambda P,N:(P[...,1]>Y(t,'C_Hips',-.02))&((P[...,1]<Y(t,'C_UpperChest',.03))&(np.abs(P[...,0])<.098)|(np.abs(np.abs(P[...,0])-.062)<.018)&(P[...,1]>Y(t,'C_Chest'))),2048,'tank')); P,N,m=tk.posmap(); tk.sh=.9+.2*fbm(P*[25,14,25],2); tk.tex[...,:3]=np.clip(hexc('f6f6f0')*tk.sh[...,None],0,1); decal(tk,text('DRIFT',200,'2f8f5b',outline='ffffff'),0,YB(s,'C_Chest',.04),.125)
    p=s.wear(trousers(t,'2f8f5b',widen=1.14)); P,N,m=p.posmap(); lay(p,(np.abs(N[...,0])>.8)*band(np.abs(P[...,0]),.09,.3)*(np.abs(P[...,2]-.0)<.014),'f6f6f0'); q=wrap(t,s.b,[p,tk],YB(s,'C_Hips',.075),YB(s,'C_Hips',.03),180,-180,.006,nu=48,nv=5); s.wear(fabric(q,'2f8f5b',.3)); 
    for sg in(-1,1): sl=sleeve_knot(t,s,sg,'2f8f5b'); s.wear(sl)
    s.wear(shoes(t,'f0b03a')); s.add('cap',pos=(0,0,0),rot=(6,180,0)); s.add('pendant','C_UpperChest',(0,-.0,.0)); s.add('watch','L_Hand',c_24242a='f0b03a')
    s.face('E',('2a4ab0','7ab8ff','e8ffff'),'b87a2a',.5,None,'5a3418',dict(scale=1.06,jaw=.98,cheek=.03),mk=dict(smudge='4a4048')); tx=strandtex(HAIR['blonde'],5); s.hair=[scalp(t,HAIR['blonde'])]; s.locks(tx,'s',lambda L:(short(L,.085,170,.026,sweep=(.15,0,0),lift=.014),sidelocks(L,.07,.02,60))); s.hair+=bangs('HM',t,HAIR['blonde'],sc=.98); s.hat(); s.done()
def sleeve_knot(t,s,sg,col):
    y=Y(t,'C_Hips',.045); L=Locks(t,np.ones((64,64,4),F),'k%d'%(sg+1),stiff=.4,grav=.1); h=t.pos['J_Bip_C_Head']/1.; f=lambda p:(np.array(p)-t.pos['J_Bip_C_Head'])/t.headr; z=.118; L.JN[0]='J_Bip_C_Hips'; pts=[f((sg*.012,y,z)),f((sg*.034,y-.03,z+.012)),f((sg*.045,y-.11,z+.010)),f((sg*.050,y-.20,z-.004))]; L.lock(pts,.05,.5,None,seg=10,sides=8,taper=(.55,1,.9)); 
    if sg>0: L.ball(f((0,y,z+.004)),.020/t.headr,(1.2,.9,.8),12)
    p=L.part(); p.kind='cloth'; p.name='knot'; p.tex=solid(col,16); return p
# =================================================================== new cast
def racing(s,base,c1,c2,num,t):
    top=s.wear(sweater(t,base,False,widen=.88,hem=YB(s,'C_Hips',.012),strength=.8)); pn=s.wear(trousers(t,base,widen=1.0,strength=1.1)); 
    for p in(top,pn): P,N,m=p.posmap(); x=np.abs(P[...,0]); side=(np.abs(P[...,2]-(t.pos['J_Bip_C_Chest'][2]))<.030)*(np.abs(N[...,0])>.45) if p is top else (np.abs(P[...,2]-.0)<.026)*(N[...,0]*np.sign(P[...,0])>.35); lay(p,side,c1); lay(p,side*(np.abs(np.abs(P[...,2]-(t.pos['J_Bip_C_Chest'][2] if p is top else 0))-.026)<.003),c2)
    P,N,m=top.posmap(); x=np.abs(P[...,0]); y=P[...,1]; lay(top,band(y-x*.55,Y(t,'C_Chest',-.005),Y(t,'C_Chest',.030))*(x<.2),c1); lay(top,band(y-x*.55,Y(t,'C_Chest',.037),Y(t,'C_Chest',.044))*(x<.2),c2); ux=abs(t.pos['J_Bip_L_UpperArm'][0]); lay(top,band(x,ux+.04,ux+.085),c1); lay(top,band(x,ux+.092,ux+.099),c2); hx=x[m].max(); lay(top,sstep(hx-.03,hx-.028,x),c2); lay(top,(x<.003)*(P[...,2]>.03),'c8ccd4'); decal(top,text(num,260,c2),-.055,Y(t,'C_UpperChest',-.02),.05); decal(top,text(num,260,c1),0,Y(t,'C_UpperChest',-.03),.13,'back'); s.wear(rib(top,t,c1,.03,.5)); s.add('belt','C_Hips',(0,.028,0),scale=1.0,_26262c=c2); return top,pn
@person
def aya():
    s=Who('aya',1.70,'fair',length={'upperleg':1.1,'lowerleg':1.1}); t=s.t; racing(s,'fafafc','d8202c','18181e','07',t); s.tuck(s.over[1],YB(s,'L_Foot',.075)); s.wear(boots(t,s.b,'f4f4f6',.16,sole='d8202c',laces='d8202c')); tx=strandtex(H('1a1c2c','303650','5a6690','c0d0ff'),6,tip=('8a9cf0',.6,1.)); s.hair=[scalp(t,H('1a1c2c','303650','5a6690','8a96c0'))]; s.locks(tx,'p',lambda L:(pulled(L,(0,.195,-.085)),tail(L,(0,.20,-.092),.46,20,.034,.05,(0,.25,-1),up=.04,curl=.006,v=(.1,1)),ring(L,(0,.20,-.094),.021,(0,.25,-1)),sidelocks(L,.17,.02,62)),stiff=.3,grav=.14); s.hair+=bangs('Shino',t,H('1a1c2c','303650','5a6690','c0d0ff')); s.add('studs')
    s.face('Shino',('2a1a7a','8a7aff','e0e8ff'),'2a3050',.15,('c85a70',.5),'16142a',dict(tilt=.2,jaw=.92,eye=.98,eyew=1.05,chin=.002),hl='sharp'); s.done(ring=.5)
@person
def malu():
    s=Who('malu',1.55,'warm',rad={'spine':(1.14,1.16),'chest':1.08,'hips':1.1,'upperleg':1.12,'lowerleg':1.06,'upperarm':1.1}); t=s.t; top=s.wear(tee(t,'2a2a3a',.30,widen=.98)); P,N,m=top.posmap(); lay(top,(np.abs(P[...,0])>.115),'ff5a8a'); s.wear(rib(top,t,'ff5a8a')); decal(top,pixel(['..#......#..','...#....#...','..########..','.##.####.##.','############','#.########.#','#.#......#.#','...##..##...'],{'#':'5aff9a'}),0,YB(s,'C_Chest',.03),.115); decal(top,text('GAME OVER',140,'5aff9a','consolab.ttf'),0,YB(s,'C_UpperChest',-.02),.16,'back')
    legs(s.b,t,'ffffff'); P,N,m=s.b.posmap(); s.b.sh=np.ones(s.b.tex.shape[:2],F); lay(s.b,((P[...,1]/.045)%2<1)*(P[...,1]<YB(s,'C_Hips'))*(np.abs(P[...,0])<.3),'ff5a8a'); sh=s.wear(jeans(t,'4a78b8',length=.72,widen=1.04)); s.wear(shoes(t,'ffd23a')); s.add('glasses_round',scale=1.0,c89a4a='e8484a'); s.add('bracelets','L_Hand'); s.add('fannypack','C_Hips',(0,.05,.012),scale=1.06,e8743a='5a3aa8',c05a28='ff5a8a')
    s.face('D',('1a7a5a','4ae8a8','e8ffd0'),'c85a1c',.65,None,'5a2814',dict(eye=1.1,jaw=1.03,cheek=.08)); tx=strandtex(HAIR['orange'],7); s.hair=[scalp(t,HAIR['orange'])]; s.locks(tx,'b',lambda L:(cover(L,.045,46,.036,.022,tipin=.022,face=50,vol=.018),bun(L,(.072,.205,-.02),.036),bun(L,(-.072,.205,-.02),.036)),stiff=.6); s.hair+=bangs('E',t,HAIR['orange'],sc=1.08); s.add('hoops',e_f0c860='5aff9a'); s.done()
@person
def tereza():
    s=Who('tereza',1.52,'warm',rad={'spine':(1.25,1.3),'chest':1.18,'upperchest':1.08,'hips':1.22,'upperleg':1.15,'lowerleg':1.1,'upperarm':1.2},length={'upperleg':.94,'lowerleg':.94},age=70); t=s.t; d=s.wear(dress(t,'7a9ad8',strength=.9)); floral(d,'fff4e8','ff8a9a','ffd86a',seed=2); alpha(d,lambda P,N:(np.abs(P[...,0])<abs(t.pos['J_Bip_L_LowerArm'][0])-.02)|(P[...,1]<Y(t,'C_Hips',.06))); legs(s.b,t,'e8c8b0',a=.35); s.under(d); c=s.wear(jacket(t,'c86a8a',1.0,.07,hem=YB(s,'C_Hips',-.01),strength=1.,zipc='a84a6a')); P,N,m=c.posmap(); c.sh=c.sh*(1+.12*np.sin(P[...,0]*900)*np.sin(P[...,1]*900)); s.wear(shoes(t,'a8586a','f0e0d0',sneaker=False)); s.add('glasses_cat',pos=(0,-.004,.002)); s.add('pendant','C_UpperChest',(0,.0,.022),d8dce4='f0d8a0')
    s.face('BF',('4a3424','a8784a','f0d8a0'),'9a94a0',.45,('c8606a',.6),'5a4048',dict(eye=.88,jaw=1.05,cheek=.09,tilt=-.10),mk=dict(wrinkle=.8),hl='soft',lash=False); tx=strandtex(HAIR['grey'],8); s.hair=[scalp(t,HAIR['grey'])]; s.locks(tx,'g',lambda L:(pulled(L,(0,.175,-.11),44,.030,.012),bun(L,(0,.185,-.128),.044))); s.hair+=bangs('HM',t,HAIR['grey'],sc=.97); s.add('flower',pos=(-.05,.20,-.10),rot=(0,-120,0),scale=1.3,ff9ac0='c86a8a'); s.done()
def floral(p,c1,c2,c3,seed=1,n=170,r=.013):
    P,N,m=p.posmap(); rs=np.random.RandomState(seed); Q=p.P; 
    for i in range(n):
        c=Q[rs.randint(len(Q))]; d=np.linalg.norm(P-c.astype(F),axis=-1); k=d<r*1.6
        if not k.any(): continue
        nn=N[k].mean(0); a=norm(np.cross(nn,[.2,1,.1])); b=np.cross(nn,a); e=P[k]-c.astype(F); an=np.arctan2(e@b,e@a)+rs.uniform(0,6); q=d[k]; col=hexc([c1,c2][i%2]); pet=q<r*(.62+.38*np.abs(np.cos(an*2.5))); t=p.tex; v=t[k]; sh=p.sh[k][:,None]; v[:,:3]=np.where(pet[:,None],(col*sh).clip(0,1),v[:,:3]); v[:,:3]=np.where((q<r*.26)[:,None],hexc(c3),v[:,:3]); t[k]=v
    return p
def male(id,h,skin='fair',rad={},length={},**m): return Who(id,h,skin,'BM',rad,length,male=1,**m)
@person
def tiao():
    s=male('tiao',1.70,'brown',{'spine':(1.32,1.5),'chest':(1.18,1.25),'hips':(1.18,1.3),'upperchest':1.08,'upperarm':1.15,'upperleg':1.1},{'upperleg':.95,'lowerleg':.95},age=58); t=s.t; tk=s.wear(shell(s.b,t,.007,lambda P,N:(P[...,1]>Y(t,'C_Hips',-.05))&(P[...,1]<Y(t,'C_UpperChest',.05))&(np.abs(P[...,0])<.15),1024,'tank')); P,N,m=tk.posmap(); tk.sh=.88+.24*fbm(P*[20,12,20],2); tk.tex[...,:3]=np.clip(hexc('ece6d6')*tk.sh[...,None],0,1); lay(tk,sstep(.62,.72,fbm(P*14,9)),'9a8a72',.5)
    j=s.wear(jacket(t,'a8402e',1.02,.075,hem=YB(s,'C_Hips',-.05),sleeve=.40,zipc='7a2a20')); plaid(j,'e8c890','3a2420'); p=s.wear(jeans(t,'4a5a70',widen=1.0)); P,N,m=p.posmap(); lay(p,sstep(.6,.72,fbm(P*11,4)),'2e2c2c',.45); s.tuck(p,YB(s,'L_Foot',.075)); s.wear(boots(t,s.b,'6a4a34',.16,sole='241c18')); s.add('belt','C_Hips',(0,.055,.0),scale=1.17,_26262c='5a3a24'); s.add('strawhat',scale=1.0,pos=(0,.006,0))
    s.face('BM',('2a1a12','7a4c2c','c89a6a'),'b8b0ac',.25,None,'2a1a14',dict(jaw=1.12,cheek=.10,eye=.86,nose=.003),mk=dict(wrinkle=1.,stubble=('9a9088',.35)),hl='dull',lash=False); tx=strandtex(HAIR['grey'],9); s.hair=[scalp(t,HAIR['grey'])]; s.locks(tx,'s',lambda L:short(L,.026,120,.02,lift=.005)); s.beard(HAIR['grey'],0,1.,.008); s.hat(.12); s.done(shadow=.2)
def plaid(p,c1,c2,w=.034):
    P,N,m=p.posmap(); x=np.where(np.abs(P[...,0])>.17,P[...,2],P[...,0]); y=np.where(np.abs(P[...,0])>.17,P[...,0],P[...,1]); a=(x/w)%1; b=(y/w)%1; lay(p,(a<.28),c2,.38); lay(p,(b<.28),c2,.38); lay(p,band(a,.60,.67,.02),c1,.6); lay(p,band(b,.60,.67,.02),c1,.6); return p
@person
def kenji():
    s=male('kenji',1.79,'fair',{'spine':.96},{'upperleg':1.04,'lowerleg':1.04}); t=s.t; te=s.wear(shell(s.b,t,.006,lambda P,N:(P[...,1]>Y(t,'C_Hips',-.10))&(P[...,1]<Y(t,'C_Neck',-.03))&(np.abs(P[...,0])<.17),1024,'tee')); P,N,m=te.posmap(); te.sh=.9+.2*fbm(P*[24,14,24],2); te.tex[...,:3]=np.clip(hexc('f2f2f4')*te.sh[...,None],0,1); j=s.wear(jacket(t,'1c1e28',1.05,.045,rib_='c8a040',zipc='e0c060')); P,N,m=j.posmap(); decal(j,text('M',400,'c8a040','timesbd.ttf'),0,YB(s,'C_Chest',.03),.10,'back'); decal(j,text('KENJI GARAGE',140,'c8a040'),0,YB(s,'C_UpperChest',.0),.22,'back'); x=np.abs(P[...,0]); ux=abs(t.pos['J_Bip_L_UpperArm'][0]); lay(j,(np.abs(N[...,1])>.7)*(x>ux)*(np.abs(P[...,2]-.0)<.02),'c8a040')
    s.wear(trousers(t,'30323c')); s.wear(shoes(t,'f4f4f6','d8b050')); s.add('sunglasses',pos=(0,.062,.018),rot=(-16,0,0),scale=1.12); s.add('pendant','C_UpperChest',(0,.02,.018),scale=1.15); s.add('watch','L_Hand',scale=1.15,c_24242a='c8a040'); s.add('studs')
    s.face('Fumi',('28405a','6aa8d0','e0f8ff'),'70707e',.12,None,'201820',dict(tilt=.16,jaw=.96,eye=1.02),hl='sharp',eyewhite='f4f4f8'); s.hair=hair('Fumi',t,H('5a606e','a2aabc','e0e6ee','ffffff'),scale=1.03); s.done(ring=.55)
@person
def cris():
    s=Who('cris',1.68,'tan',length={'upperleg':1.07,'lowerleg':1.07}); t=s.t; u=s.wear(uniform(t,'8aa8d0','2a3a5a',collarc='8aa8d0')); P,N,m=u.posmap(); y=P[...,1]; x=np.abs(P[...,0]); lay(u,band(x,.045,.095)*(y>YB(s,'C_UpperChest',.055)),'2a3a5a'); decal(u,text('TRÂNSITO',150,'2a3a5a'),0,YB(s,'C_UpperChest',-.02),.17,'back'); hv=shell(u,t,.006,lambda P,N:(np.abs(P[...,0])<.118)&(P[...,1]<Y(t,'C_UpperChest',.062))&(P[...,1]>Y(t,'C_Spine',.0))&~((np.abs(P[...,0])<.036+.25*np.clip(P[...,1]-Y(t,'C_Chest'),0,1))&(P[...,2]>0)&(P[...,1]>Y(t,'C_Chest'))),2048,'vest'); P,N,m=hv.posmap(); hv.sh=np.clip(.92+.16*fbm(P*[22,14,22],3),.5,1.2); hv.tex[...,:3]=np.clip(hexc('d8f03a')*hv.sh[...,None],0,1); lay(hv,band(P[...,1],YB(s,'C_Chest',-.035),YB(s,'C_Chest',-.005)),'e8ecf0'); lay(hv,band(np.abs(P[...,0]),.062,.082)*(P[...,1]>YB(s,'C_Chest')),'e8ecf0'); lay(hv,(np.abs(P[...,0])<.0025)*(P[...,2]>0),'6a7a10'); decal(hv,text('CET',220,'2a3a5a'),0,YB(s,'C_UpperChest',-.01),.10,'back'); s.wear(hv)
    s.wear(trousers(t,'2a3a5a')); s.tuck(s.over[-1],YB(s,'L_Foot',.095)); s.wear(boots(t,s.b,'18181c',.18,sole='101014',laces='30303a')); s.add('dutybelt','C_Hips',(0,.052,.0),scale=.98); s.add('quepe'); s.add('watch','L_Hand')
    s.face('F',('1a5a4a','4ac0a0','e0fff0'),'3a2018',.35,('c85048',.55),'241410',dict(jaw=.97,tilt=.04)); tx=strandtex(HAIR['dkbrown'],10); s.hair=[scalp(t,HAIR['dkbrown'])]; s.locks(tx,'b',lambda L:(pulled(L,(0,.03,-.112),44,.028,.008),braid(L,(0,.03,-.115),.26,.019,curve=[(0,.03,-.115),(.015,-.03,-.125),(.05,-.10,-.10),(.072,-.17,-.045),(.075,-.24,.02)]),sidelocks(L,.08,.014,64,1)),stiff=.35,grav=.1); s.hair+=bangs('HF',t,HAIR['dkbrown'],sc=1.0); s.hat(.125,.118,.127,.075); s.done()
@person
def lara():
    s=Who('lara',1.67,'tan',rad={'upperarm':1.16,'lowerarm':1.1,'upperchest':1.05,'hips':1.08,'upperleg':1.08,'spine':1.05}); t=s.t; top=s.wear(tee(t,'f4e8d0',.24,widen=.95)); P,N,m=top.posmap(); lay(top,((P[...,1]/.018)%2<1),'3a9aa8'); s.wear(rib(top,t,'3a9aa8')); s.wear(jeans(t,'5a80b0',widen=1.02)); s.tuck(s.over[-1],YB(s,'L_Foot',.065)); s.wear(boots(t,s.b,'8a5a3c',.15,sole='3a2a20')); 
    a=wrap(t,s.b,s.over[:3],YB(s,'C_Chest',.07),YB(s,'L_UpperLeg',-.22),82,-82,.009,flare=.03,shape=lambda u,v:(np.abs(u-.5)<np.where(v<.32,.19+1.*np.clip(v-.19,0,1)**1.2,.5))*(v<.99)); fabric(a,'3a8a4a',.16); U,V=np.meshgrid(np.linspace(0,1,1024),np.linspace(0,1,1024)); pk=(np.abs(U-.5)<.24)*band(V,.52,.80,.002); lay(a,pk,hexc('3a8a4a')*.7); lay(a,(np.abs(U-.5)<.234)*band(V,.526,.794,.002),hexc('3a8a4a')*1.12); lay(a,(np.abs(U-.5)<.0015)*band(V,.52,.8),hexc('3a8a4a')*.7); a.tex=stamp(a.tex,text('FEIRA',160,'fff0d0','comicbd.ttf'),.5,.13,.15); a.tex=stamp(a.tex,text('DA LARA',160,'fff0d0','comicbd.ttf'),.5,.20,.19); s.wear(a)
    s.add('headscarf',d8402a='f0a020',b8301e='d07a10'); s.add('hoops'); s.add('bracelets','L_Hand',ff6aa8='f0a020',_6ad8e0='3a8a4a')
    s.face('BF',('5a3410','c8822c','ffe8a0'),'3a2014',.55,('d85a48',.5),'2a1410',dict(jaw=1.0,cheek=.05,eye=1.02),mk=dict(freckles=.5,mole=(-.026,-.052))); tx=strandtex(HAIR['brown'],11); s.hair=[scalp(t,HAIR['brown'])]; s.locks(tx,'w',lambda L:(cover(L,.24,50,.042,.03,face=50,vol=.010,wave=(.009,2.0),el_top=60),),stiff=.4,grav=.08); s.hair+=bangs('F',t,HAIR['brown'],sc=1.); s.hat(.12,.112,.120,.092); s.done()
@person
def iris():
    s=Who('iris',1.62,'pale','HF',rad={'spine':.95}); t=s.t; q=Model('Dark').part('Body','Tops_01'); fit(q,'Dark',t); q.name='coat'; q.tex=q.tex.copy(); l=lum(q.tex); q.tex[...,:3]=np.clip(q.tex[...,:3]*1.25+np.array([.045,.03,.06],F),0,1); s.wear(q); legs(s.b,t,'1c1824'); P,N,m=s.b.posmap(); s.b.sh=np.ones(s.b.tex.shape[:2],F); lay(s.b,(np.abs(((P[...,1]+P[...,2]*.6)/.017)%1-.5)<.06)*(P[...,1]<YB(s,'C_Hips'))*(np.abs(P[...,0])<.3),'8a5ac8',.8); g=garment('Dark','Shoes_01',t); s.wear(g); s.add('studs'); s.add('pendant','C_UpperChest',(0,.045,.01),e0c060='c8c8d8'); s.add('gear',pos=(.098,.12,.045),rot=(0,62,0),scale=1.1,d8b050='b8b8c8')
    s.face('Dark',('4a1490','b45aff','ffd0ff'),'3a2a4a',.12,('6a2050',.75),'140c1c',dict(eye=1.03),mk=dict(shadow=('6a3a80',.6)),hl='soft',style='ring'); trimears(s); s.fc[0].tex=tone(Model('BF').part('Face','Face_00_SKIN').tex,s.skin); s.fc[0].tex=makeup(('ff9ab0',.2),lips=('7a2858',.8),shadow=('7a4a98',.6))(s.fc[0],s.fc[0].eye,t.headr); s.hair=hair('D',t,H('0e0c14','1e1a28','3a324c','9a88c8'),scale=1.03); streak(s.hair,'a040ff'); s.done(ring=.6)
def trimears(s):
    """round ears instead of the elf ears"""
    p=s.fc[0]; h=s.t.pos['J_Bip_C_Head']; 
    for q in s.fc:
        x=q.P[:,0]-h[0]; a=np.abs(x); q.P[:,0]=h[0]+np.sign(x)*np.where(a>.092,.092+(a-.092)*.16,a); q.pm=None
def streak(hs,col,ids=(3,)):
    for h in hs:
        if h.name!='hair': continue
        lab=h.comps(); c=np.array([h.P[np.unique(h.T[lab==l])].mean(0) for l in range(lab.max()+1)]); x=c[:,0]; z=c[:,2]; pick=[i for i in np.argsort(-(z-z.min())*2-np.abs(x-.055)*-6) if x[i]>.02][:2]; t2=h.tex.copy(); l=lum(t2); l=l/max(l.max(),.1); t2[...,:3]=np.clip(hexc(col)*(.45+1.1*l)[...,None],0,1); W=h.tex.shape[1]; h.tex=np.concatenate([h.tex,t2],1); sel=np.zeros(len(h.P),bool); [sel.__setitem__(np.unique(h.T[lab==i]),True) for i in pick]; h.UV[:,0]=(h.UV[:,0]%1.0001)*.5+np.where(sel,.5,0)
@person
def jo():
    s=Who('jo',1.66,'dark',rad={'upperarm':1.08,'upperchest':1.05},length={'upperleg':1.05,'lowerleg':1.05}); t=s.t; u=s.wear(uniform(t,'d8202c','ffffff',collarc='18181e')); P,N,m=u.posmap(); lay(u,band(P[...,1]-np.abs(P[...,0])*.4,YB(s,'C_Chest',-.05),YB(s,'C_Chest',-.022)),'ffffff'); lay(u,band(P[...,1]-np.abs(P[...,0])*.4,YB(s,'C_Chest',-.016),YB(s,'C_Chest',-.008)),'18181e'); decal(u,text('BOX 7',220,'ffffff'),0,YB(s,'C_UpperChest',-.03),.15,'back'); decal(u,text('JO',180,'ffffff'),.055,YB(s,'C_UpperChest',-.005),.036)
    p=s.wear(trousers(t,'22242c',widen=1.12)); P,N,m=p.posmap(); q=band(P[...,1],YB(s,'L_LowerLeg',.07),YB(s,'L_LowerLeg',.17))*(np.abs(N[...,0])>.6); lay(p,q,'343844'); s.wear(shoes(t,'d8202c','ffffff')); s.add('headset'); s.add('belt','C_Hips',(0,.05,0),scale=.98); s.add('watch','L_Hand',c_24242a='d8202c')
    s.face('BF',('5a2a08','d8862a','ffe090'),'1a100c',.25,('a84a48',.35),'140a08',dict(jaw=.99,tilt=.05,eye=1.0),hl='sharp'); tx=strandtex(H('5a1c10','a83c1c','e8683a','ffb080'),12,root=('1a1010',.35)); s.hair=[scalp(t,H('3a1410','5a2016','7a3020','8a4030'))]; s.locks(tx,'s',lambda L:(curls(L,.05,250,.0068,2.6,.019,46,el0=-2,vol=.020,top=1.25),)); s.done(ring=.25)
@person
def carol():
    s=Who('carol',1.64,'warm'); t=s.t; u=s.wear(uniform(t,'3ab8a8','2a8a80',collarc='3ab8a8',buttons='3ab8a8')); s.wear(trousers(t,'3ab8a8')); s.under(u); s.wear(shoes(t,'ffffff','ff9ab8')); j=s.wear(jacket(t,'fbfbff',1.06,.075,hem=YB(s,'C_Hips',-.045),strength=1.1,zipc='d0d4e0')); P,N,m=j.posmap(); decal(j,pixel(['.#..#..#.','.#..#..#.','.........','..#####..','.#######.','.#######.','..##.##..'],{'#':'3ab8a8'}),.075,YB(s,'C_UpperChest',-.035),.034)
    a=wrap(t,s.b,[j,s.over[1]],YB(s,'C_Hips',-.03),YB(s,'L_UpperLeg',-.27),322,38,.004,nu=52,nv=14,flare=.06); s.wear(fabric(a,'fbfbff',.12)); s.add('stethoscope','C_UpperChest',(0,.012,.026)); 
    s.face('Shino',('2a6a34','84d060','f8ffc0'),'7a3a1c',.6,('f07a78',.4),'4a2418',dict(eye=1.08,jaw=.97,cheek=.03),mk=dict(freckles=1.3)); tx=strandtex(HAIR['chestnut'],13,tip=('f0b070',.6,1.)); s.hair=[scalp(t,HAIR['chestnut'])]; s.locks(tx,'w',lambda L:(cover(L,.20,52,.040,.022,face=46,vol=.015,wave=(.007,1.6)),),stiff=.42,grav=.07); s.hair+=bangs('G',t,HAIR['chestnut'],sc=1.03); s.add('bow',pos=(-.088,.135,.055),rot=(0,-52,-10),scale=.7,e0405a='3ab8a8',c8304a='fbfbff'); s.done()
@person
def vo():
    s=male('vo',1.62,'warm',{'spine':(1.05,1.12),'upperchest':.96,'upperarm':.94},{'upperleg':.92,'lowerleg':.92},age=78); t=s.t; u=s.wear(shell(s.b,t,.006,lambda P,N:(P[...,1]>Y(t,'C_Hips',-.10))&(P[...,1]<Y(t,'C_Neck',-.02))&(np.abs(P[...,0])<.17),1024,'tee')); P,N,m=u.posmap(); u.sh=.9+.2*fbm(P*[24,14,24],2); u.tex[...,:3]=np.clip(hexc('e8dcc0')*u.sh[...,None],0,1); lay(u,band(np.abs(P[...,0]),.0100,.0112)*(P[...,2]>0),hexc('e8dcc0')*.68); [lay(u,(np.hypot(P[...,0],P[...,1]-YB(s,'C_UpperChest',.03)+i*.045)<.0042)*(P[...,2]>0),'8a6a48') for i in range(6)]; s.wear(collar(t,s.b,'e8dcc0',h=.03)); j=s.wear(jacket(t,'3f5674',1.12,.06,strength=1.1,zipc='2c3c54')); P,N,m=j.posmap(); decal(j,text('TANAKA',180,'e8dcc0'),.07,YB(s,'C_UpperChest',-.035),.055); decal(j,text('OFICINA TANAKA',150,'e8dcc0'),0,YB(s,'C_UpperChest',-.02),.26,'back'); decal(j,gearimg('e8dcc0'),0,YB(s,'C_Chest',.02),.12,'back'); p=s.wear(trousers(t,'6a6250',widen=1.03)); s.tuck(p,YB(s,'L_Foot',.04)); s.wear(boots(t,s.b,'5a3c2a',.12,sole='221814')); s.add('glasses_round',pos=(0,-.006,.004),scale=1.02,c89a4a='8a8a94'); s.add('cap',pos=(0,.002,0),scale=1.0,_2f8f5b='3f5674',f4f4f0='2c3c54')
    s.face('BM',('3a2a20','8a6844','e8d0a0'),'eeeef2',.3,None,'4a3a38',dict(eye=.84,jaw=1.03,cheek=.05,tilt=-.13,nose=.002),mk=dict(wrinkle=1.15),hl='soft',lash=False); tx=strandtex(HAIR['white'],14); s.hair=[scalp(t,HAIR['white'])]; s.locks(tx,'s',lambda L:short(L,.032,130,.022,lift=.007)); s.beard(HAIR['white'],1,1.,.013); s.hat(); s.done(shadow=.2)
def gearimg(c,size=256):
    im=Image.new('RGBA',(size*2,size*2)); d=ImageDraw.Draw(im); q=tuple(int(255*x) for x in hexc(c))+(255,); r=size
    for i in range(8): a=i/8*6.283; x,y=r+math.cos(a)*r*.78,r+math.sin(a)*r*.78; e=r*.17; pts=[(x+math.cos(a+k)*e*1.3,y+math.sin(a+k)*e*1.3) for k in(.78,2.36,3.93,5.5)]; d.polygon(pts,fill=q)
    d.ellipse((r*.24,r*.24,r*1.76,r*1.76),fill=q); d.ellipse((r*.62,r*.62,r*1.38,r*1.38),fill=(0,0,0,0)); return np.array(im.resize((size,size),Image.LANCZOS)).astype(F)/255
# =================================================================== v4: eight new friends
def gloves(s,col,fingerless=False,cuff=None,wrist=.012):
    P,N,m=s.b.posmap(); x=np.abs(P[...,0]); h=abs(s.t.pos['J_Bip_L_Hand'][0]); k=x>h-wrist
    if fingerless: k=k&(x<abs(s.t.pos['J_Bip_L_Middle1'][0])+.012)
    if not hasattr(s.b,'sh'): s.b.sh=np.clip(lum(s.b.tex)/max(float(np.median(lum(s.b.tex)[m])),.1),.7,1.15)
    lay(s.b,k*1.,col); 
    if cuff: lay(s.b,band(x,h-wrist,h-wrist+.010),cuff)
@person
def helena():
    s=Who('helena',1.72,'fair',rad={'spine':.94},length={'upperleg':1.10,'lowerleg':1.11,'spine':1.02}); t=s.t; legs(s.b,t,'33222a',sheer=.25); b=s.wear(blouse(t,'fff6ea',hem=YB(s,'C_Hips',.02))); k=s.wear(skirt(t,'6e2034')); P,N,m=k.posmap(); y0=P[...,1][m].min(); lay(k,band(P[...,1],y0+.012,y0+.017),'e0b868'); s.wear(tie(t,'8a2438')); 
    c=s.wear(jacket(t,'c89a62',1.04,.062,hem=YB(s,'C_Hips',-.02),zipc='a87a48')); s.under(b); alpha(b,lambda P,N:~((N[...,1]>9))); a=wrap(t,s.b,[c,k],YB(s,'C_Hips',.0),YB(s,'L_LowerLeg',.06),318,42,.001,nu=56,nv=18,flare=.09); s.wear(fabric(a,'c89a62',.16)); s.wear(lapel(s,c,'a8763e',.062,.058,y0=YB(s,'C_Spine',.03)))
    q,at=belt(s,YB(s,'C_Spine',-.005),.034,'5a3222',line='c89a62'); buckle(s,at(0),.034); [solidbox(s,at(d),(.017,.017,.004),'e0c070') for d in(-32,32)]; gloves(s,'5a3222',cuff='c89a62',wrist=.03); s.wear(boots(t,s.b,'5a2a22',.34,sole='2a1614',laces='5a2a22')); s.add('beret',pos=(.004,-.006,.006),rot=(-8,0,-7),scale=1.03,_5a2a34='7a2438',_401c24='54182a'); s.add('drops',e84a6a='2aa07a'); s.add('flower','C_UpperChest',(-.075,.012,.098),scale=1.1,ff9ac0='e0b868')
    s.face('Shino',('2a6a4a','6ad098','e8ffd0'),'6a2a18',.26,('c83a50',.8),'36140e',dict(tilt=.12,jaw=.93,eye=1.03,eyew=1.07),hl='soft',mk=dict(shadow=('c88a60',.45),mole=(.030,-.052))); hc=H('4a1612','8a3220','c05a34','f0a070'); tx=strandtex(hc,21,tip=('e88a50',.6,1.05)); s.hair=[scalp(t,hc)]; s.locks(tx,'w',lambda L:(cover(L,.33,58,.044,.050,face=44,vol=.016,wave=(.015,2.1),layers=2),sidelocks(L,.20,.026,54,2,wave=(.011,2.))),stiff=.35,grav=.08); s.hair+=bangs('G',t,hc,sc=1.03); s.hat(.150,.116,.124,.090); s.done(ring=.55)
@person
def rin():
    s=Who('rin',1.67,'pale',length={'upperleg':1.09,'lowerleg':1.09}); t=s.t; te=s.wear(shell(s.b,t,.005,lambda P,N:(P[...,1]>Y(t,'C_Hips',-.02))&(P[...,1]<Y(t,'C_Neck',-.02))&(np.abs(P[...,0])<.16),1024,'top')); P,N,m=te.posmap(); te.sh=.86+.28*fbm(P*[26,16,26],2); te.tex[...,:3]=np.clip(hexc('e8e8ee')*te.sh[...,None],0,1); decal(te,text('180 SX',200,'d8202c'),0,YB(s,'C_Chest',.05),.10)
    j=s.wear(jacket(t,'1c1c24',1.02,.052,hem=YB(s,'C_Hips',.015),rib_='d8202c',zipc='c8ccd4')); P,N,m=j.posmap(); x=np.abs(P[...,0]); ux=abs(t.pos['J_Bip_L_UpperArm'][0]); y=P[...,1]; lay(j,band(x,ux+.03,ux+.075),'d8202c'); lay(j,band(x,ux+.083,ux+.092),'f4f4f8'); lay(j,(y>YB(s,'C_UpperChest',.035))*(x<ux+.01),'d8202c'); lay(j,band(y,YB(s,'C_UpperChest',.022),YB(s,'C_UpperChest',.031))*(x<ux),'f4f4f8'); decal(j,text('RIN',240,'f4f4f8',outline='d8202c'),0,YB(s,'C_UpperChest',-.01),.13,'back'); decal(j,text('DRIFT QUEEN',140,'f4f4f8'),0,YB(s,'C_Chest',.02),.19,'back'); decal(j,text('27',240,'f4f4f8'),.088,YB(s,'C_UpperChest',-.02),.034)
    p=s.wear(trousers(t,'24242e',widen=.96)); P,N,m=p.posmap(); ky=YB(s,'L_LowerLeg'); lay(p,(np.abs(P[...,2])<.020)*(N[...,0]*np.sign(P[...,0])>.35),'d8202c'); lay(p,band(P[...,1],ky-.05,ky+.06)*(N[...,2]>.1),'3a3a48'); [lay(p,band(P[...,1],ky-.03+i*.022,ky-.026+i*.022)*(N[...,2]>.1),'14141a') for i in range(4)]; p.gloss=.22; j.gloss=.18; s.tuck(p,YB(s,'L_Foot',.105)); s.wear(boots(t,s.b,'1c1c22',.24,sole='d8202c',laces='d8202c'))
    q,at=belt(s,YB(s,'C_Hips',.035),.026,'3a3a44',tilt=6,line='d8202c'); buckle(s,at(0),.026,'d0d4dc'); q,at=leg(s,'R',.42,.026,'3a3a44',line='d8202c'); buckle(s,at(20),.026,'d0d4dc'); pouch(s,at(70),(.055,.075,.026),'2a2a34',pin='d8202c'); q,at=leg(s,'R',.62,.018,'3a3a44'); buckle(s,at(20),.018,'d0d4dc'); choker(s,'1a1a20',.013); gloves(s,'24242c',True,'d8202c'); s.add('studs'); s.add('pendant','C_UpperChest',(0,.015,.012))
    s.face('F',('7a0c20','f0455a','ffc0a8'),'1a1420',.14,('c84a60',.55),'120c14',dict(tilt=.20,jaw=.92,eye=.99,eyew=1.07),hl='sharp',style='cat',mk=dict(shadow=('b04a5a',.4),mole=(-.0365,-.022)),clean=True); hc=H('100e16','22202c','3c3a4c','8a88a8'); tx=strandtex(hc,22,tip=('d81e34',.60,1.0)); tr=strandtex(H('5a0814','b01828','f03c48','ff9a90'),23); s.hair=[scalp(t,hc)]
    s.locks(tx,'c',lambda L:(cover(L,.12,50,.036,.040,face=48,vol=.016,seed=16),short(L,.055,70,.026,lift=.020,face=60,el0=20)),stiff=.6,grav=.05); s.locks(tr,'r',lambda L:(sidelocks(L,.19,.030,50,2),fringe(L,'side',4,.026,.080,9,.024,20),tail(L,(0,.03,-.105),.20,7,.022,.030,(0,-.3,-1),up=.0)),stiff=.5,grav=.05); s.hair+=bangs('HF',t,hc,sc=1.03); s.done(ring=.6)
@person
def mel():
    s=Who('mel',1.54,'warm',length={'upperleg':1.02,'lowerleg':1.02}); t=s.t; top=s.wear(sweater(t,'f8f4e8',True,widen=1.02)); P,N,m=top.posmap(); hx=np.abs(P[...,0][m]).max(); hy=P[...,1][m].min(); ux=abs(t.pos['J_Bip_L_UpperArm'][0]); lay(top,sstep(hx-.05,hx-.048,np.abs(P[...,0])),'18b8a8'); lay(top,band(P[...,1],hy-.01,hy+.035),'18b8a8'); lay(top,band(np.abs(P[...,0]),ux+.03,ux+.062),'ff8a1e'); lay(top,band(np.abs(P[...,0]),ux+.07,ux+.078),'18b8a8'); decal(top,turboimg('ff8a1e','18b8a8'),0,YB(s,'C_Chest',.022),.115); decal(top,text('MAIS BOOST!',150,'ff8a1e',outline='ffffff'),0,YB(s,'C_UpperChest',-.03),.18,'back')
    legs(s.b,t,'2a2a38'); P,N,m=s.b.posmap(); s.b.sh=np.ones(s.b.tex.shape[:2],F); lay(s.b,(np.abs(((P[...,1]-P[...,0]*.0)/.05)%1-.5)<.10)*(P[...,1]<YB(s,'L_LowerLeg',.10))*(np.abs(P[...,0])<.3),'18b8a8'); sh=s.wear(shorts(s,'ff8a1e',.055,-.15)); s.wear(boots(t,s.b,'f0c040',.19,sole='2a2a34',laces='18b8a8')); s.add('toolbelt','C_Hips',(0,.03,0),scale=1.06,_6a4630='3a3a48',_8a5c38='18b8a8',_704626='128a80'); q,at=leg(s,'L',.52,.022,'3a3a48',line='ff8a1e'); buckle(s,at(-15),.022); pouch(s,at(-70),(.045,.06,.024),'18b8a8',pin='f0c040'); gloves(s,'ff8a1e',True,'fff4e0'); s.add('goggles',pos=(0,.012,.004),rot=(-6,0,0),scale=1.05,_9fe8ff='a8ffd8',d8a03a='c8ccd8',f0c060='e8ecf4',_3a2622='18b8a8',_4a2f28='2a2a34')
    s.face('D',('b8480a','ffa42e','fff2a0'),'b84a18',.6,('ff7a68',.4),'5a2010',dict(eye=1.14,eyew=1.08,jaw=.96,cheek=.05),hl='big',style='flower',mk=dict(freckles=1.2,smudge='5a5258')); hc=H('9a3a10','e06a1c','ff9a3c','ffd898'); tx=strandtex(hc,24,tip=('ffd24a',.62,1.05)); s.hair=[scalp(t,hc)]
    for sg in(-1,1): s.locks(tx,'t%d'%(sg+1),lambda L:(pulled(L,(sg*.105,.125,-.030),40,.030,.010),tail(L,(sg*.115,.130,-.034),.34,20,.036,.058,(sg*1.,.25,-.25),up=.045,curl=.020,wave=(.007,1.5)),ring(L,(sg*.112,.128,-.033),.024,(sg*1.,.25,-.25))),stiff=.4,grav=.07)
    s.hair=halves(s.hair); s.hair+=bangs('E',t,hc,sc=1.05); s.done(ring=.6)
def halves(hs):
    """two pulled-back halves: each side keeps only its own strands"""
    for i,p in enumerate(q for q in hs if q.name=='hair'):
        lab=p.comps('P'); k=np.ones(lab.max()+1,bool); sg=-1 if i==0 else 1
        for l in range(lab.max()+1): v=p.P[np.unique(p.T[lab==l])]; k[l]=v[:,0].mean()*sg>-.012
        p.keep(k[lab])
    return hs
def turboimg(c1,c2,S_=256):
    y,x=np.mgrid[0:S_,0:S_]/S_*2-1; r=np.hypot(x,y); a=np.arctan2(y,x); im=np.zeros((S_,S_,4),F); im[...,:3]=hexc(c1); im[...,3]=((r<.86)|((x>.0)&(x<.98)&(y<-.42)&(y>-.86)))*1.; im[...,:3]=np.where((r<.62)[...,None],hexc('fff8ea'),im[...,:3]); bl=(np.sin(a*9+r*7)>.0)&(r<.56)&(r>.16); im[...,:3]=np.where(bl[...,None],hexc(c2),im[...,:3]); im[...,:3]=np.where((r<.16)[...,None],hexc(c1),im[...,:3]); return blur(im,1.)
@person
def valentina():
    s=Who('valentina',1.73,'warm',rad={'spine':.93,'chest':.97},length={'upperleg':1.12,'lowerleg':1.12,'spine':1.02}); t=s.t; b=s.wear(blouse(t,'20243a',hem=YB(s,'C_Hips',-.01),widen=.96,sleeve=.5)); p=s.wear(trousers(t,'20243a',widen=1.0,flare=.012)); P,N,m=p.posmap(); lay(p,(np.abs(P[...,2])<.008)*(N[...,0]*np.sign(P[...,0])>.35),'d8b060'); 
    j=s.wear(jacket(t,'fbf8f4',1.0,.040,hem=YB(s,'C_Hips',-.055),strength=.7,zipc='e4ddd4')); s.nocollar(j); s.under(b); P,N,m=j.posmap(); hx=np.abs(P[...,0][m]).max(); lay(j,band(np.abs(P[...,0]),hx-.030,hx-.024),'d8b060'); s.wear(lapel(s,j,'20243a',.040,.062,y0=YB(s,'C_Spine',.055),edge='d8b060')); f=(P[...,2]>0)&m; [lay(j,(np.hypot(np.abs(P[...,0])-.060,P[...,1]-YB(s,'C_Spine',.03-.045*i))<.0075)*f,'d8b060',1,.3) for i in range(3)]; lay(j,(np.abs(np.abs(P[...,0])-.10)<.030)*band(P[...,1],YB(s,'C_Hips',.012),YB(s,'C_Hips',.017))*f,'c8bca8')
    q,at=belt(s,YB(s,'C_Hips',.055),.022,'8a5a34',under=[p,b]); buckle(s,at(0),.024); s.wear(shoes(t,'20243a','d8b060',sneaker=False)); s.add('scarf','C_Neck',(0,-.008,.0),scale=.70,e8d8c0='d83a5a',dcc8ac='b02a48'); s.add('badge','C_UpperChest',(.0,-.02,.018),ff7ab0='d8b060'); s.add('watch','L_Hand',_24242a='d8b060'); s.add('drops',e84a6a='f0f4ff')
    s.face('Shino',('1c4ab0','4ab0ff','d8f8ff'),'a87a3a',.30,('e0405c',.85),'3a2418',dict(tilt=.10,jaw=.94,eye=1.04,eyew=1.07),hl='sharp',style='ring',mk=dict(shadow=('d8a060',.5))); hc=H('9a6a2c','dcae54','f8dc8c','fff6d0'); tx=strandtex(hc,25); s.hair=[scalp(t,hc)]; s.locks(tx,'b',lambda L:(cover(L,.055,62,.040,.016,face=42,vol=.018,tipin=.030,part=-26,layers=2),sidelocks(L,.05,.030,52,2)),stiff=.7,grav=.03); s.hair+=bangs('D',t,hc,sc=1.05); s.done(ring=.7)
@person
def kaori():
    s=Who('kaori',1.71,'pale',rad={'spine':.95},length={'upperleg':1.11,'lowerleg':1.11}); t=s.t; racing(s,'f8fafe','2a6ae0','16225a','01',t); top,pn=s.over[0],s.over[1]; P,N,m=top.posmap(); y=P[...,1]; x=np.abs(P[...,0]); lay(top,(y>YB(s,'C_UpperChest',.045))*(x<abs(t.pos['J_Bip_L_UpperArm'][0])+.02),'2a6ae0'); lay(top,band(y,YB(s,'C_UpperChest',.036),YB(s,'C_UpperChest',.043))*(x<.18),'e8c050'); gradient(pn,'2a6ae0',YB(s,'L_LowerLeg',.10),YB(s,'L_Foot',.05)); gradient(top,'dce8fc',YB(s,'C_Spine',.03),YB(s,'C_Hips',.0),amt=.6); top.gloss=pn.gloss=.20
    s.tuck(pn,YB(s,'L_Foot',.10)); s.wear(boots(t,s.b,'f4f6fc',.22,sole='2a6ae0',laces='e8c050')); q,at=belt(s,YB(s,'C_Hips',.04),.034,'16225a',line='e8c050'); buckle(s,at(0),.034); q,at=arm(s,'L',.42,.030,'e8c050',line='16225a'); q,at=leg(s,'L',.40,.024,'16225a',line='e8c050'); buckle(s,at(-20),.024); gloves(s,'16225a',False,'e8c050',.03); choker(s,'16225a',.014)
    a=wrap(t,s.b,[top,pn],YB(s,'C_Hips',.045),YB(s,'L_UpperLeg',-.30),300,60,.008,nu=44,nv=14,flare=.22,shape=lambda u,v:v>.30+.68*np.abs(u-.5)*1.5-.35); fabric(a,'2a6ae0',.16); gradient(a,'16225a',YB(s,'L_UpperLeg',-.10),YB(s,'L_UpperLeg',-.30)); s.wear(a)
    s.face('Fumi' if False else 'Shino',('1a2a8a','5a9aff','e0f6ff'),'8a90a8',.16,('c85a78',.55),'22263e',dict(tilt=.19,jaw=.915,eye=1.0,eyew=1.07,chin=.002),hl='sharp',style='cross',mk=dict(shadow=('7a8ac8',.35))); hc=H('8a92b4','c4cce4','eef2fc','ffffff'); tx=strandtex(hc,26,tip=('5a8af0',.62,1.08)); s.hair=[scalp(t,hc)]; s.locks(tx,'l',lambda L:(cover(L,.50,60,.040,.045,face=46,vol=.014,layers=2,bones=4),sidelocks(L,.26,.024,58,2)),stiff=.35,grav=.08); s.hair+=bangs('HF',t,hc,tex=None,sc=1.03,tip=('8ab0f8',.75,1.1)); s.add('gear',pos=(-.098,.125,.050),rot=(-10,-58,0),scale=1.05,d8b050='e8c050'); s.done(ring=.65)
@person
def jade():
    s=Who('jade',1.60,'tan',length={'upperleg':1.04,'lowerleg':1.03}); t=s.t; top=s.wear(sweater(t,'20222c',True,widen=1.16)); P,N,m=top.posmap(); x=np.abs(P[...,0]); hy=P[...,1][m].min(); ux=abs(t.pos['J_Bip_L_UpperArm'][0]); hx=x[m].max(); gradient(top,'3a2a7a',YB(s,'C_Chest',.0),hy-.02,amt=.9); lay(top,band(x,ux+.06,ux+.066),'40ffe0',1,0); lay(top,band(x,ux+.078,ux+.084),'ff4ac0',1,0); lay(top,sstep(hx-.05,hx-.048,x),'3a2a7a'); decal(top,eqimg(),0,YB(s,'C_Chest',.02),.15); decal(top,text('JADE',220,'40ffe0'),0,YB(s,'C_UpperChest',-.01),.15,'back'); decal(top,text('SOUND SYSTEM',120,'ff4ac0'),0,YB(s,'C_Chest',.035),.17,'back')
    push(top,lambda P,N:.012*sstep(YB(s,'C_Spine'),YB(s,'C_Hips'),P[:,1])); legs(s.b,t,'1c1c26'); P,N,m=s.b.posmap(); s.b.sh=np.ones(s.b.tex.shape[:2],F); lay(s.b,(np.abs(P[...,2])<.010)*(N[...,0]*np.sign(P[...,0])>.3)*(P[...,1]<YB(s,'C_Hips'))*(x[:1,:1]*0+1 if False else 1)*(np.abs(P[...,0])<.3),'40ffe0',1,0); s.wear(shorts(s,'3a3c4a',.03,-.17,.012)); s.wear(shoes(t,'f4f4fa','40ffe0')); q,at=leg(s,'L',1.72,.040,'ff4ac0',line='ffffff'); s.add('djphones',scale=1.0); s.add('bracelets','L_Hand',ff6aa8='ff4ac0',_6ad8e0='40ffe0',ffd84a='b48aff'); choker(s,'20222c',.012); gloves(s,'20222c',True,'40ffe0')
    s.face('HF',('0a6a70','30e0c8','e0ffe0'),'1a6a68',.45,('e85a78',.55),'0c2a30',dict(eye=1.09,eyew=1.08,jaw=.94,tilt=.05),hl='big',style='ring',mk=dict(shadow=('8a5ad8',.5))); hc=H('0a4a54','12908c','34d0c0','b0fff0'); tx=strandtex(hc,27,tip=('ff6ad0',.66,1.05)); s.hair=[scalp(t,hc)]; s.locks(tx,'m',lambda L:(cover(L,.15,52,.044,.045,face=46,vol=.020,wave=(.010,1.7),seed=26),sidelocks(L,.12,.026,54,2,wave=(.008,1.5))),stiff=.5,grav=.05); s.hair+=bangs('G',t,hc,sc=1.04); s.done(ring=.65)
def eqimg(n=9,rows=7):
    h=[3,5,7,4,6,7,5,3,2]; a=np.zeros((rows*24,n*24,4),F)
    for i in range(n):
        for j in range(h[i]): y=(rows-1-j)*24; a[y+4:y+21,i*24+3:i*24+21,:3]=mix(hexc('40ffe0'),hexc('ff4ac0'),j/6); a[y+4:y+21,i*24+3:i*24+21,3]=1
    return a
@person
def zoe():
    s=Who('zoe',1.62,'fair',length={'upperleg':1.04,'lowerleg':1.04}); t=s.t; den='5a6ad0'; top=s.wear(tee(t,'fff2d8',.27,widen=.9)); P,N,m=top.posmap(); lay(top,((P[...,1]/.020)%2<1),'ffc85a'); s.wear(rib(top,t,'ffc85a')); ov=s.wear(trousers(t,den,weave=.3,widen=1.06)); push(ov,lambda P,N:-.010*sstep(YB(s,'C_Hips',-.05),YB(s,'C_Hips',.0),P[:,1])); s.tuck(ov,YB(s,'L_Foot',.07))
    bib=shell(top,t,.007,lambda P,N:((np.abs(P[...,0])<.080-.14*np.clip(P[...,1]-Y(t,'C_Chest'),0,1))&(P[...,1]<Y(t,'C_UpperChest',.006))&(P[...,2]>0)|(np.abs(np.abs(P[...,0])-.060)<.0115)&(P[...,1]>Y(t,'C_Chest'))|(P[...,1]<Y(t,'C_Spine',.0)))&(np.abs(P[...,0])<.17),1024,'bib'); P,N,m=bib.posmap(); bib.sh=.88+.24*fbm(P*[34,20,34],3); bib.tex[...,:3]=np.clip(hexc(den)*bib.sh[...,None],0,1); decal(bib,text('OBD',200,'ffc85a',outline='3a3a8a'),0,YB(s,'C_Chest',.02),.055); lay(bib,(np.hypot(np.abs(P[...,0])-.060,P[...,1]-YB(s,'C_UpperChest',-.012))<.0085)*(N[...,2]>0),'f0c860',1,.3); s.wear(bib); alpha(top,lambda P,N:P[...,1]>Y(t,'C_Spine',-.02))
    j=s.wear(jacket(t,'ffffff',1.10,.090,hem=YB(s,'C_Hips',-.03),strength=.9,zipc='d8dcec')); s.nocollar(j); P,N,m=j.posmap(); decal(j,text('Dra. ZOE',140,'7a4ad0','comicbd.ttf'),.105,YB(s,'C_UpperChest',-.03),.052); decal(j,text('DOUTORA DO MOTOR',120,'7a4ad0'),0,YB(s,'C_UpperChest',-.01),.22,'back'); decal(j,gearimg('7a4ad0'),0,YB(s,'C_Chest',.0),.075,'back'); a=wrap(t,s.b,[j,ov],YB(s,'C_Hips',-.01),YB(s,'L_LowerLeg',.10),318,42,.001,nu=56,nv=16,flare=.07); s.wear(fabric(a,'ffffff',.13)); s.wear(lapel(s,j,'eef0fa',.090,.045,edge='b8bcd8'))
    q,at=belt(s,YB(s,'C_Hips',.055),.026,'7a4ad0',under=[bib,ov]); solidbox(s,at(28),(.052,.085,.026),'2a2c3a','cloth',8,shift=(0,-.030)); solidbox(s,at(28),(.040,.042,.0285),'7affc0','glow',8,shift=(0,-.018)); [solidbox(s,at(28),(.008,.008,.0295),c,'cloth',4,shift=(dx,-.056)) for dx,c in((-.013,'ff5a7a'),(0,'ffc85a'),(.013,'5ab0ff'))]; pouch(s,at(-40),(.05,.06,.026),'7a4ad0'); s.wear(shoes(t,'7a4ad0','fff8f0')); s.add('stethoscope','C_UpperChest',(0,.012,.024),_2a2c34='ff7ab0'); s.add('glasses_round',c89a4a='7a4ad0',scale=1.05)
    s.face('E',('4a1a90','a868ff','ffd8ff'),'5a2a80',.5,('f07a90',.45),'2a1440',dict(scale=1.05,jaw=.96,cheek=.03,eye=1.06),hl='big'); hc=H('32145a','6a30a8','a060e0','e0b8ff'); tx=strandtex(hc,28,tip=('ff9ae0',.7,1.1)); s.hair=[scalp(t,hc)]; s.locks(tx,'s',lambda L:(short(L,.085,170,.030,sweep=(.10,0,.05),lift=.020,el0=-20),sidelocks(L,.06,.022,62)),stiff=.7); s.hair+=bangs('HM',t,hc,sc=1.02); s.add('pencil',pos=(-.104,.093,.012),rot=(-12,6,0),scale=1.15); s.done(ring=.55)
@person
def clara():
    s=Who('clara',1.68,'tan',rad={'upperarm':1.05},length={'upperleg':1.08,'lowerleg':1.08}); t=s.t; top=s.wear(tee(t,'fffaf0',.24,widen=.90)); s.wear(rib(top,t,'2ab0c8')); decal(top,sunimg('ffd04a','ff6a5a'),0,YB(s,'C_Chest',.035),.12); decal(top,text('SAL & GRAXA',150,'2ab0c8'),0,YB(s,'C_Chest',-.035),.13)
    j=s.wear(jacket(t,'28a8c0',1.06,.080,hem=YB(s,'C_Hips',-.06),sleeve=.36,zipc='28a8c0',strength=.9)); floral(j,'fff4e0','ff8a6a','ffd86a',seed=5,n=150,r=.022); s.nocollar(j); p=s.wear(jeans(t,'7ab0dc',length=.60,widen=1.05,fade=.8)); P,N,m=p.posmap(); lay(p,band(P[...,1],p.cut,p.cut+.022),'cfe6f8'); lay(p,sstep(.62,.74,fbm(P*16,4))*.8,'dff0fc'); s.wear(shoes(t,'ff8a6a','fffaf0'))
    q,at=belt(s,YB(s,'C_Hips',.045),.018,'c8a070',line='fff4e0'); solidbox(s,at(0),(.028,.024,.006),'e8d8c0'); q,at=leg(s,'R',1.86,.010,'ffd86a'); q,at=arm(s,'L',1.86,.012,'ff8a6a'); q,at=arm(s,'L',1.80,.008,'2ab0c8'); q,at=arm(s,'R',1.86,.016,'c8a070',line='fff4e0'); q,at=choker(s,'c8a070',.005); solidbox(s,at(0),(.014,.020,.007),'fffaf0','cloth',3); q,at=leg(s,'L',.40,.018,'8a6a4a',line='fff4e0'); pouch(s,at(-60),(.045,.055,.022),'c8a070',pin='2ab0c8'); s.add('sunglasses',pos=(0,.066,.012),rot=(-18,0,0),scale=1.10,_16161a='ff8a6a',_1c1c24='2a6a8a')
    s.face('BF',('0a6a90','38c8e8','e8fff0'),'a87038',.55,('e8786a',.4),'4a2a18',dict(eye=1.06,jaw=.98,cheek=.03,tilt=.02),hl='big',mk=dict(freckles=1.5)); hc=H('8a5828','c8904a','f0c878','fff2cc'); tx=strandtex(hc,29,tip=('fff4c8',.35,1.),root=('6a4020',.35)); s.hair=[scalp(t,H('6a4020','946030','c08a48','e8c080'))]; s.locks(tx,'p',lambda L:(pulled(L,(0,.150,-.112)),tail(L,(0,.152,-.118),.36,20,.036,.056,(0,.25,-1),up=.045,curl=.012,wave=(.012,1.9)),ring(L,(0,.152,-.120),.022,(0,.25,-1)),sidelocks(L,.15,.018,60,2,wave=(.006,1.3))),stiff=.4,grav=.08); s.hair+=bangs('HF',t,hc,sc=1.02); s.done(ring=.55)
def hanahead_rosa(s):
    t=s.t
    s.face('BF',('1466b8','46c8f4','c8fdff'),'b8486e',.6,('ff7a78',.35),'5a2436',dict(eye=1.13,eyew=1.07,jaw=.93,cheek=.035),mk=dict(smudge='55525c',freckles=.55),style='ring')
    s.hair=hair('E',t,H('a83262','ee6ea2','ffa2c6','ffdbe8'),scale=1.075,tip=('ffd0a0',.72,1.05)); s.add('flower',pos=(-.098,.112,.062),rot=(0,-50,0),scale=1.15); s.done(ring=.6)
def hanahead(s):   # dark brown hair, warm eyes, a smear of grease
    t=s.t; s.face('BF',('4a2410','b06a2a','ffd890'),'3a2018',.35,('d8766a',.35),'2c1614',dict(eye=1.10,eyew=1.05,jaw=.94,cheek=.03),mk=dict(smudge='3c3836',freckles=.35),style='ring'); s.hair=hair('E',t,H('1a0f0d','35201a','5c3a2b','a4785a'),scale=1.06); s.done(ring=.4)
def hanaw(id): return Who(id,1.58,'fair',length={'upperleg':1.03,'lowerleg':1.04})
@person
def hana_corrida():
    s=hanaw('hana_corrida'); t=s.t; racing(s,'ff8fc0','fff6fa','c83a7a','08',t); top,pn=s.over[0],s.over[1]; gradient(pn,'fff6fa',YB(s,'L_LowerLeg',.02),YB(s,'L_Foot',.05)); top.gloss=pn.gloss=.2; s.tuck(pn,YB(s,'L_Foot',.09)); s.wear(boots(t,s.b,'fff6fa',.19,sole='c83a7a',laces='c83a7a')); q,at=belt(s,YB(s,'C_Hips',.04),.032,'5a2040',line='fff6fa'); buckle(s,at(0),.032); gloves(s,'5a2040',False,'fff6fa',.03); q,at=leg(s,'R',.45,.022,'5a2040',line='fff6fa'); pouch(s,at(60),(.045,.06,.022),'c83a7a'); choker(s,'5a2040',.013); hanahead(s)
@person
def hana_rosa():
    s=hanaw('hana_rosa'); t=s.t; u=s.wear(uniform(t,'ffb0d0','ff6aa8',buttons='f0c860',collarc='ff6aa8')); p=s.wear(trousers(t,'ffb0d0',weave=.2,widen=1.10)); P,N,m=p.posmap(); lay(p,(np.abs(P[...,2])<.012)*(N[...,0]*np.sign(P[...,0])>.35),'ff6aa8'); decal(u,text('OFICINA KAWAII',130,'ff4a90'),0,YB(s,'C_UpperChest',-.01),.20,'back'); decal(u,gearimg('ffffff'),0,YB(s,'C_Chest',-.02),.09,'back'); s.tuck(p,YB(s,'L_Foot',.085)); s.wear(boots(t,s.b,'fff4e8',.17,sole='ff6aa8',laces='ff6aa8')); q,at=belt(s,YB(s,'C_Hips',.06),.030,'8a4a2a',line='fff0c8'); buckle(s,at(0),.030); pouch(s,at(50),(.055,.07,.028),'8a4a2a'); pouch(s,at(-50),(.05,.06,.026),'8a4a2a'); gloves(s,'fff4e8',True,'ff6aa8'); s.add('bandana','C_Neck',(0,.0,0),scale=.98,d8402a='ffffff'); hanahead(s)
@person
def hana_jaqueta():
    s=hanaw('hana_jaqueta'); t=s.t; te=s.wear(shell(s.b,t,.005,lambda P,N:(P[...,1]>Y(t,'C_Hips',-.03))&(P[...,1]<Y(t,'C_Neck',-.03))&(np.abs(P[...,0])<.16),1024,'top')); te.sh=np.ones(te.tex.shape[:2],F); te.tex[...,:3]=hexc('fff4e8'); decal(te,text('VRUM!',200,'ff5a9a'),0,YB(s,'C_Chest',.04),.11)
    j=s.wear(jacket(t,'3a4a9a',1.04,.045,hem=YB(s,'C_Hips',.0),rib_='ffd0e4',zipc='f0c860')); P,N,m=j.posmap(); x=np.abs(P[...,0]); lay(j,(x>abs(t.pos['J_Bip_L_UpperArm'][0])+.015)*(x<np.abs(P[...,0][m]).max()-.045),'fff4e8'); decal(j,text('HANA',240,'ff8fc0',outline='ffffff'),0,YB(s,'C_UpperChest',-.01),.17,'back'); decal(j,starimg('ffd860'),0,YB(s,'C_Chest',.0),.07,'back'); decal(j,text('H',240,'ffd860'),.082,YB(s,'C_UpperChest',-.02),.036); p=s.wear(jeans(t,'5a86c0',widen=1.02)); s.tuck(p,YB(s,'L_Foot',.06)); s.wear(shoes(t,'ff7ab0')); q,at=belt(s,YB(s,'C_Hips',.045),.022,'5a3a28'); buckle(s,at(0),.022); q,at=sling(s,1,.022,'ff8fc0',line='ffffff'); choker(s,'3a4a9a',.010); hanahead(s)
@person
def hana_verao():
    s=hanaw('hana_verao'); t=s.t; d=s.wear(dress(t,'fff8ee')); alpha(d,lambda P,N:(np.abs(P[...,0])<abs(t.pos['J_Bip_L_UpperArm'][0])+.075)|(P[...,1]<Y(t,'C_Hips',.06))); floral(d,'ffd23a','ff9a3a','8a5a2a',seed=9,n=120,r=.018); P,N,m=d.posmap(); y=P[...,1]; y0=y[m].min(); lay(d,band(y,y0,y0+.02),'8fd0a0'); lay(d,band(y,YB(s,'C_Spine',-.024),YB(s,'C_Spine',.0))*(np.abs(P[...,0])<.13),'8fd0a0'); s.wear(shoes(t,'b87848','f4e4c8',sneaker=False)); legs(s.b,t,'ffffff',top=YB(s,'L_Foot',.10)); choker(s,'8fd0a0',.010); q,at=arm(s,'L',1.84,.012,'ffd23a'); s.add('flower','C_UpperChest',(-.055,.018,.098),scale=1.2,ff9ac0='ffd23a',ffd84a='8a5a2a'); hanahead(s)
@person
def hana_moletom():
    s=hanaw('hana_moletom'); t=s.t; top=s.wear(sweater(t,'ffe9a8',True,widen=1.14)); P,N,m=top.posmap(); hx=np.abs(P[...,0][m]).max(); hy=P[...,1][m].min(); lay(top,sstep(hx-.05,hx-.048,np.abs(P[...,0])),'e8a050'); lay(top,band(P[...,1],hy-.01,hy+.04),'e8a050'); decal(top,pixel(['##.....##','###...###','#########','#.#####.#','###.#.###','####.####','.#######.','..#####..'],{'#':'e8a050'}),0,YB(s,'C_Chest',.02),.10); decal(top,text('MIAU',220,'e8a050'),0,YB(s,'C_UpperChest',-.02),.14,'back'); legs(s.b,t,'4a3a4a'); s.wear(shorts(s,'7a5a4a',.03,-.16,.010)); s.wear(shoes(t,'e8a050')); q,at=leg(s,'L',1.62,.030,'ffe9a8',line='e8a050'); q,at=leg(s,'R',1.62,.030,'ffe9a8',line='e8a050'); hanahead(s)
# =================================================================== v5: shopkeepers and owners at the car meet (small textures like the passers-by)
@person
def ivete():   # nonna with an apron
    s=Who('ivete',1.55,'fair',rad={'spine':(1.3,1.35),'chest':1.2,'hips':1.26,'upperleg':1.18,'upperarm':1.24},length={'upperleg':.94,'lowerleg':.94},age=66); t=s.t; d=s.wear(dress(t,'b83038',strength=.9)); alpha(d,lambda P,N:(np.abs(P[...,0])<abs(t.pos['J_Bip_L_LowerArm'][0])-.04)|(P[...,1]<Y(t,'C_Hips',.06))); P,N,m=d.posmap(); y=P[...,1]; lay(d,(np.abs(P[...,0])<.105)*(N[...,2]>.1)*(y<YB(s,'C_UpperChest',-.02)),'fff6e4'); lay(d,band(y,YB(s,'C_Spine',-.02),YB(s,'C_Spine',.006))*((np.abs(P[...,0])<.105)|(N[...,2]<-.1)),'fff6e4'); decal(d,text('NONNA',170,'2f8f4d'),0,YB(s,'C_Chest',.0),.12); legs(s.b,t,'e8c8b0',a=.35); s.wear(shoes(t,'5a2a24','f0e0d0',sneaker=False)); s.add('hoops'); s.face('BF',('2a1c14','6a4a30','c8a880'),'b8b8c0',.35,('c04048',.55),'5a3a34',dict(eye=.9,jaw=1.08,cheek=.12),mk=dict(wrinkle=.9),hl='dull'); tx=strandtex(HAIR['grey'],31); s.hair=[scalp(t,HAIR['grey'])]; s.locks(tx,'b',lambda L:(pulled(L,(0,.20,-.06),36,.034),bun(L,(0,.225,-.065),.052),ring(L,(0,.205,-.06),.032,(0,1,-.3)))); ped(s,keepskin=False)
@person
def brigite():   # trainer
    s=Who('brigite',1.74,'tan',rad={'upperarm':1.28,'lowerarm':1.12,'upperchest':1.1,'chest':1.05,'upperleg':1.15,'lowerleg':1.1},length={'upperleg':1.04}); t=s.t; q=s.wear(tee(t,'ffd23a',.28)); s.wear(rib(q,t,'1c1c22')); decal(q,text('FORÇA!',180,'1c1c22'),0,YB(s,'C_Chest',.05),.17); p=s.wear(trousers(t,'2a2c38',length=.72,widen=1.04)); s.wear(shoes(t,'e8443a','ffffff')); s.add('watch','L_Hand'); s.face('HF',('1c3a2a','3a8a5a','c8f0b0'),'8a5a22',.4,('d85a58',.45),'3a2418',dict(jaw=1.0),mk=dict(freckles=.6)); tx=strandtex(HAIR['blonde'],32); s.hair=[scalp(t,HAIR['blonde'])]; s.locks(tx,'b',lambda L:(pulled(L,(0,.20,-.07),36,.034),bun(L,(0,.235,-.075),.05),ring(L,(0,.21,-.07),.03,(0,1,-.4)))); ped(s,keepskin=False)
@person
def ligia():   # bookseller
    s=Who('ligia',1.64,'brown',length={'upperleg':1.02},age=38); t=s.t; d=s.wear(dress(t,'5a3a7a')); floral(d,'e8c86a','c8a0e0','2a1a3a',seed=12,n=110,r=.013); legs(s.b,t,'2a2030',sheer=.5); s.under(d); s.wear(jacket(t,'c8a878',1.0,.05,hem=YB(s,'C_Hips',-.0),strength=.9,zipc='8a6a44')); s.wear(shoes(t,'4a2a1c','e8d8c0',sneaker=False)); s.add('glasses_rect',pos=(0,-.003,.003)); s.face('BF',('20120c','5a3420','b88050'),'180e0c',.35,('a84050',.5),'140a0a',dict(tilt=.04)); tx=strandtex(HAIR['dkbrown'],33); s.hair=[scalp(t,HAIR['dkbrown'])]; s.locks(tx,'c',lambda L:curls(L,.13,120,.0085,3.0,.018,44,vol=.034)); ped(s)
@person
def padre():   # the priest
    s=male('padre',1.76,'warm',{'spine':(1.12,1.2),'chest':1.05},age=60); t=s.t; u=s.wear(uniform(t,'22242c',None,src='BM',collarc='ffffff')); s.wear(trousers(t,'22242c',widen=1.02)); s.wear(shoes(t,'1c1a1c','101010',sneaker=False)); s.add('pendant','C_UpperChest',(0,-.03,.024),d8dce4='e0b84a'); s.add('glasses_rect',pos=(0,-.003,.003)); s.face('BM',('2a2018','6a5038','c8b090'),'b0b0b8',.4,None,'4a3a38',dict(eye=.88,jaw=1.04,cheek=.05),mk=dict(wrinkle=.7),hl='dull',lash=False); tx=strandtex(HAIR['grey'],34); s.hair=[scalp(t,HAIR['grey'])]; s.locks(tx,'s',lambda L:short(L,.028,110,.024,lift=.005,el0=-12)); ped(s)
@person
def dani():   # engineer, Supra
    s=Who('dani',1.69,'pale',length={'upperleg':1.06,'lowerleg':1.04}); t=s.t; q=s.wear(tee(t,'f4f4f8',.24,widen=.92)); s.wear(rib(q,t,'e8447c')); j=s.wear(jacket(t,'e8447c',1.02,.04,hem=YB(s,'C_Hips',.02),rib_='2a2a34',zipc='f0f0f4')); decal(j,text('BOOST',200,'ffffff'),0,YB(s,'C_UpperChest',-.01),.17,'back'); s.wear(jeans(t,'2a3048',widen=.96)); s.wear(shoes(t,'ffffff','e8447c')); s.add('watch','L_Hand'); s.face('F',('1a2a5a','4a78d8','d8f0ff'),'6a0c18',.4,('e05a68',.45),'3a1418'); tx=strandtex(HAIR['red'],35); s.hair=[scalp(t,HAIR['red'])]; s.locks(tx,'l',lambda L:(cover(L,.09,42,.040,.01,face=48,layers=1,vol=.014,tipin=.02),)); s.hair+=bangs('D',t,HAIR['red'],sc=1.03); ped(s)
@person
def otavio():   # quiet man with a V8
    s=male('otavio',1.84,'fair',{'spine':(1.15,1.2),'chest':1.1,'upperarm':1.12,'upperchest':1.06},{'upperleg':1.02},age=55); t=s.t; q=s.wear(tee(t,'3a3c44',.26)); s.wear(rib(q,t,'3a3c44')); decal(q,text('V8',220,'d8b04a'),0,YB(s,'C_Chest',.04),.13); s.wear(jacket(t,'4a2e20',1.04,.03,hem=YB(s,'C_Hips',.01),zipc='c8c8d0')); s.wear(jeans(t,'2c3444')); s.wear(boots(t,s.b,'2a1c14',.16,sole='141010')); s.face('BM',('28343a','5a7884','d0e4ec'),'9a9aa4',.25,None,'3a2c2a',dict(jaw=1.07,eye=.88,tilt=-.05),mk=dict(wrinkle=.55),lash=False); s.beard(HAIR['grey'],0,1.,.008); tx=strandtex(HAIR['grey'],36); s.hair=[scalp(t,HAIR['grey'])]; s.locks(tx,'s',lambda L:short(L,.040,110,.026,lift=.008,el0=-15)); ped(s,shadow=.2)
@person
def guga():   # did everything wrong once
    s=male('guga',1.73,'tan',{'spine':.97}); t=s.t; s.wear(sweater(t,'7a5ac8',True)); s.wear(trousers(t,'6a6a58',length=.80,widen=1.12)); s.wear(shoes(t,'f0a83a','ffffff')); s.face('HM',('2a1a10','7a5030','d8a870'),'5a2c12',.2,None,'2a1812',dict(eye=1.0),mk=dict(stubble=('5a3a28',.25))); tx=strandtex(HAIR['chestnut'],37); s.hair=[scalp(t,HAIR['chestnut'])]; s.locks(tx,'c',lambda L:curls(L,.055,130,.0085,2.6,.019,46,vol=.034),stiff=.6); ped(s)
@person
def nanda():   # weighs every bolt
    s=Who('nanda',1.60,'dark',rad={'upperarm':1.06}); t=s.t; q=s.wear(tee(t,'58c8f0',.24,widen=.9)); s.wear(rib(q,t,'ffffff')); decal(q,text('-12%',190,'ffffff'),0,YB(s,'C_Chest',.05),.15); ov=s.wear(trousers(t,'e0a040',widen=1.1)); s.tuck(ov,YB(s,'L_Foot',.07)); s.wear(boots(t,s.b,'3a2a20',.14,sole='1c1614')); s.add('hoops'); s.face('HF',('180e0a','4a2c1c','a87850'),'100a08',.4,('c04a58',.45),'100a08'); tx=strandtex(HAIR['black'],38); s.hair=[scalp(t,HAIR['black'])]; s.locks(tx,'c',lambda L:curls(L,.095,130,.0080,3.6,.018,44,vol=.040)); ped(s)
# =================================================================== passers-by (smaller textures)
def ped(s,**k): s.done(size=2048,fsize=1024,ped=1,**k)
@person
def ped01():   # office worker on her way
    s=Who('ped01',1.66,'warm',length={'upperleg':1.06,'lowerleg':1.05}); t=s.t; s.wear(blouse(t,'f4f0ff',hem=YB(s,'C_Hips',.03))); s.wear(skirt(t,'3a3a4a')); legs(s.b,t,'3a2a30',sheer=.4); g=garment('HF','Shoes_01',t); s.wear(cloth(g,'2a2228')); s.face('BF',('3a2214','8a5a34','e8c890'),'2a1a14',.35,('d05058',.55),dict(tilt=.05) and '2a1814'); tx=strandtex(HAIR['dkbrown'],21); s.hair=[scalp(t,HAIR['dkbrown'])]; s.locks(tx,'l',lambda L:(cover(L,.10,40,.040,.01,face=48,layers=1,vol=.013,tipin=.015),)); s.hair+=bangs('D',t,HAIR['dkbrown'],sc=1.03); ped(s)
@person
def ped02():   # student with a backpack
    s=male('ped02',1.75,'tan'); t=s.t; s.wear(sweater(t,'4a9a6a',True)); s.wear(jeans(t,'3a4a6a')); s.wear(shoes(t,'e8e8e8')); s.add('backpack','C_UpperChest',(0,-.02,.01),scale=1.05); s.face('HM',('241814','6a4630','c8a078'),'1c1410',.2,None,'1c1210'); s.hair=hair('HM',t,HAIR['black']); ped(s)
@person
def ped03():   # auntie with shopping
    s=Who('ped03',1.57,'brown',rad={'spine':(1.3,1.35),'hips':1.25,'chest':1.2,'upperleg':1.2,'upperarm':1.25,'lowerleg':1.1},age=52); t=s.t; d=s.wear(dress(t,'e8a030')); floral(d,'b83a5a','fff0d0','5a3a1a',3,150,.016); alpha(d,lambda P,N:(np.abs(P[...,0])<abs(t.pos['J_Bip_L_LowerArm'][0])-.06)|(P[...,1]<Y(t,'C_Hips',.06))); s.wear(shoes(t,'b83a5a','3a2420',sneaker=False)); s.add('hoops'); s.face('BF',('20120c','5a3420','b88050'),'180e0c',.35,('b83a48',.6),'140a0a',dict(jaw=1.07,cheek=.1,eye=.95),mk=dict(wrinkle=.45)); tx=strandtex(HAIR['black'],22); s.hair=[scalp(t,HAIR['black'])]; s.locks(tx,'c',lambda L:curls(L,.075,110,.0085,2.8,.019,46,vol=.03)); ped(s)
@person
def ped04():   # jogger
    s=male('ped04',1.80,'dark',{'upperarm':1.1,'upperchest':1.05},{'upperleg':1.04}); t=s.t; q=s.wear(tee(t,'28a0e0',.24)); s.wear(rib(q,t,'ffffff')); decal(q,text('CORRE',180,'ffffff'),0,YB(s,'C_Chest',.05),.16); p=s.wear(trousers(t,'22242c',length=.66,widen=1.12)); legs(s.b,t,'ffffff',top=YB(s,'L_Foot',.125)); s.wear(shoes(t,'f05a28')); s.add('watch','L_Hand',scale=1.1); s.face('BM',('180e0a','4a2c1c','a87850'),'100a08',.1,None,'100a08',dict(jaw=1.03)); tx=strandtex(HAIR['black'],23); s.hair=[scalp(t,HAIR['black'])]; s.locks(tx,'s',lambda L:short(L,.018,110,.02,lift=.003,th=.6)); ped(s)
@person
def ped05():   # surfer girl
    s=Who('ped05',1.65,'tan',length={'upperleg':1.05}); t=s.t; q=s.wear(tee(t,'ff9a8a',.24)); s.wear(rib(q,t,'fff0d8')); decal(q,sunimg(),0,YB(s,'C_Chest',.03),.13); s.wear(jeans(t,'7aa8d8',length=.70,widen=1.05)); s.wear(shoes(t,'fff0d8')); s.add('bracelets','L_Hand'); s.face('F',('1a5a8a','5ac8e8','f0ffff'),'a87038',.6,('f07a68',.4),'4a2a1c',mk=dict(freckles=1.)); tx=strandtex(HAIR['blonde'],24,root=('8a5a30',.3)); s.hair=[scalp(t,H('6a4420','a07038','c89850','e8c080'))]; s.locks(tx,'w',lambda L:(cover(L,.22,42,.036,.02,face=46,layers=1,wave=(.010,2.2),vol=.015),)); s.hair+=bangs('HF',t,HAIR['blonde'],sc=1.03); ped(s)
def sunimg(c1='ffd04a',c2='f0602a'):
    s=256; y,x=np.mgrid[0:s,0:s]/s-.5; r=np.hypot(x,y); im=np.zeros((s,s,4),F); im[...,:3]=mix(hexc(c1),hexc(c2),np.clip(y+.5,0,1)[...,None]); im[...,3]=(r<.46)*~((y>.02)&(((y-.02)/.09)%1<.35)); return im
@person
def ped06():   # grandpa in a flat cap
    s=male('ped06',1.66,'fair',{'spine':(1.2,1.35),'hips':1.1,'chest':1.08},{'upperleg':.94,'lowerleg':.94},age=72); t=s.t; u=s.wear(uniform(t,'c8d8e8',None,src='BM',collarc='c8d8e8')); plaid(u,'ffffff','6a88a8',.026); s.wear(trousers(t,'8a7a5c',widen=1.02)); s.wear(shoes(t,'5a3c28','2a1c14',sneaker=False)); s.add('belt','C_Hips',(0,.055,0),scale=1.1,_26262c='4a3020'); s.add('glasses_rect',pos=(0,-.003,.003)); s.face('BM',('38485a','7a98b0','e0f0f8'),'d8d8dc',.4,None,'4a3a38',dict(eye=.85,jaw=1.06,cheek=.08,tilt=-.12,nose=.003),mk=dict(wrinkle=1.),hl='dull',lash=False); s.beard(HAIR['white'],0,1.,.007); tx=strandtex(HAIR['white'],25); s.hair=[scalp(t,HAIR['white'])]; s.locks(tx,'s',lambda L:short(L,.03,100,.024,lift=.006,el0=-20)); s.add('cap',_2f8f5b='7a6a50',f4f4f0='6a5a42'); s.hat(); ped(s,shadow=.2)
@person
def ped07():   # gamer / office boy
    s=male('ped07',1.71,'fair'); t=s.t; u=s.wear(uniform(t,'f4f4f8',None,src='BM',collarc='f4f4f8',pocket=True)); s.wear(tie(t,'3a5ac8','BM')); s.wear(trousers(t,'3a3c48')); s.wear(shoes(t,'2a2024','141014',sneaker=False)); s.add('glasses_rect',pos=(0,0,.002)); s.add('watch','L_Hand'); s.face('HM',('2a2018','6a5038','c8b090'),'2a1c18',.2,None,'241814',dict(eye=.95)); s.hair=hair('Fumi',t,HAIR['brown'],scale=1.0,sy=.97); ped(s)
@person
def ped08():   # yoga / gym
    s=Who('ped08',1.63,'brown'); t=s.t; q=s.wear(sweater(t,'e858a0',False,None,YB(s,'C_Hips',.02),.92)); s.wear(rib(q,t,'e858a0')); legs(s.b,t,'38305a'); P,N,m=s.b.posmap(); s.b.sh=np.ones(s.b.tex.shape[:2],F); lay(s.b,(np.abs(P[...,2]-.0)<.012)*(np.abs(N[...,0])>.6)*(P[...,1]<YB(s,'C_Hips'))*(np.abs(P[...,0])<.3),'e858a0'); s.wear(shorts_over(t,s,'38305a')); s.wear(shoes(t,'ffffff','e858a0')); s.face('HF',('2a140c','8a4a24','e8b070'),'180e0c',.4,('c84a58',.45),'140a0a',dict(jaw=.96)); tx=strandtex(HAIR['black'],27); s.hair=[scalp(t,HAIR['black'])]; s.locks(tx,'b',lambda L:(pulled(L,(0,.21,-.05),36,.034),bun(L,(0,.232,-.055),.046),ring(L,(0,.212,-.052),.03,(0,1,-.3)))); ped(s,keepskin=False)
def shorts_over(t,s,c): q=shell(s.b,t,.006,lambda P,N:(P[...,1]<Y(t,'C_Hips',.04))&(P[...,1]>Y(t,'L_UpperLeg',-.13))&(np.abs(P[...,0])<.3),1024,'shorts'); P,N,m=q.posmap(); q.sh=.9+.2*fbm(P*[30,16,30],2); q.tex[...,:3]=np.clip(hexc(c)*q.sh[...,None],0,1); return q
@person
def ped09():   # musician
    s=male('ped09',1.77,'brown',{'spine':.94}); t=s.t; q=s.wear(tee(t,'2a2a30',.26)); s.wear(rib(q,t,'2a2a30')); decal(q,text('SAMBA',180,'ffd04a'),0,YB(s,'C_Chest',.07),.17); decal(q,text('ROCK',180,'ffffff'),0,YB(s,'C_Chest',.025),.14); s.wear(jeans(t,'2a3040',widen=.95)); s.wear(shoes(t,'c8302a')); s.add('studs'); s.face('BM',('20140c','6a4024','c89058'),'140c0a',.15,None,'120a08',dict(jaw=.98),mk=dict(stubble=('3a2820',.35))); tx=strandtex(HAIR['black'],28); s.hair=[scalp(t,HAIR['black'])]; s.locks(tx,'c',lambda L:curls(L,.10,130,.0080,3.6,.018,44,vol=.034),stiff=.6); ped(s)
@person
def ped10():   # nurse going home
    s=Who('ped10',1.60,'warm',rad={'spine':1.08,'hips':1.08,'upperleg':1.06}); t=s.t; u=s.wear(uniform(t,'a8c8f0','ffffff',collarc='a8c8f0')); s.wear(trousers(t,'a8c8f0')); s.wear(shoes(t,'ffffff')); s.add('badge','C_UpperChest',(0,-.02,.012),ff7ab0='3a7ac8'); s.face('D',('3a2a5a','8a7ab8','e8e0ff'),'1c1418',.5,('e07a80',.35),'2a1a20'); tx=strandtex(HAIR['black'],29); s.hair=[scalp(t,HAIR['black'])]; s.locks(tx,'p',lambda L:(pulled(L,(0,.10,-.115),36,.034),tail(L,(0,.10,-.12),.16,10,.036,.04,(0,-.2,-1),up=.0),sidelocks(L,.09,.018,64,1))); s.hair+=bangs('D',t,HAIR['black'],sc=1.03); ped(s)
@person
def ped11():   # punk
    s=Who('ped11',1.68,'pale',length={'upperleg':1.06}); t=s.t; q=s.wear(tee(t,'f0f0f0',.24,widen=.9)); s.wear(rib(q,t,'2a2a30')); plaid(q,'2a2a30','2a2a30',.022); j=s.wear(jacket(t,'22222a',1.02,.05,hem=YB(s,'C_Hips',.02),zipc='d0d0d8')); s.wear(trousers(t,'a82a3a',widen=1.0)); plaid(s.over[-1],'f0d8a0','3a1018',.05); s.wear(boots(t,s.b,'1c1c20',.24,sole='101012',laces='f0e040')); s.add('studs'); s.add('belt','C_Hips',(0,.05,0),scale=.96); s.face('Shino',('1a6a5a','4ae0c0','f0ffe8'),'2a5a30',.15,('5a2030',.6),'0c0c10',dict(tilt=.14),mk=dict(shadow=('4a4a58',.6)),hl='sharp'); tx=strandtex(H('145a28','2aa04a','6ae06a','d8ffa8'),30,root=('1a1a1a',.2)); s.hair=[scalp(t,HAIR['black'])]; s.locks(tx,'s',lambda L:(short(L,.09,130,.03,lift=.02,sweep=(.1,.35,-.1)),sidelocks(L,.05,.02,60))); s.hair+=bangs('Fumi',t,H('145a28','2aa04a','6ae06a','d8ffa8'),sc=1.05); ped(s)
@person
def ped12():   # dad in shorts
    s=male('ped12',1.74,'warm',{'spine':(1.24,1.35),'chest':1.1,'hips':(1.12,1.15),'upperarm':1.08},age=41); t=s.t; q=s.wear(tee(t,'d8d0c0',.26,widen=.97)); s.wear(rib(q,t,'3a7a9a')); P,N,m=q.posmap(); lay(q,band(P[...,1],YB(s,'C_Chest',-.01),YB(s,'C_Chest',.05)),'3a7a9a'); lay(q,band(P[...,1],YB(s,'C_Chest',.056),YB(s,'C_Chest',.064)),'d86a3a'); s.wear(trousers(t,'a8906a',length=.64,widen=1.12)); s.wear(shoes(t,'7a5a40','e8d8c0')); s.face('BM',('2a1c14','6a4a30','c8a880'),'2a1c16',.3,None,'2a1a16',dict(jaw=1.06,cheek=.06,eye=.92),mk=dict(stubble=('5a4438',.45),wrinkle=.25)); s.hair=hair('HM',t,HAIR['dkbrown'],scale=.97,sx=-1); fixflip(s.hair); ped(s)
def _b(s,y,w,c,bc=None,line=None,tilt=0): q,at=belt(s,YB(s,'C_Hips',y),w,c,line=line,tilt=tilt); buckle(s,at(0),w,bc or 'e0c070'); return at
def _g(s,sd,k,w,c,line=None,po=None,ang=20,bc='d0d4dc'):
    q,at=leg(s,sd,k,w,c,line=line); buckle(s,at(ang if sd=='R' else -ang),w,bc)
    if po: pouch(s,at(68 if sd=='R' else -68),(.046,.062,.024),po)
def ex(f): EXTRA[f.__name__[1:]]=f; return f
@ex
def _hana(s): gloves(s,'8a5a34',True,'f0c860'); _g(s,'R',.50,.022,'6a4028',po='c08a4c'); choker(s,'6a4028',.009)
@ex
def _akemi(s): _b(s,.095,.018,'1c1828'); choker(s,'2e2a44',.010)
@ex
def _mika(s): choker(s,'2a1c3a',.012); arm(s,'L',.45,.014,'ffd050')
@ex
def _yumi(s): _b(s,.045,.024,'3a3a44'); arm(s,'L',.42,.030,'c8302a',line='ffffff'); gloves(s,'f4f4f0',False,'c8302a',.03)
@ex
def _bia(s): arm(s,'L',.36,.030,'ffffff',line='128a48'); arm(s,'R',1.82,.022,'128a48')
@ex
def _nina(s): choker(s,'ff5a9a',.010); _g(s,'L',.52,.020,'7a5ae8',po='ff9ac8',bc='f4f4fa'); gloves(s,'2a2640',True,'8affe0')
@ex
def _duda(s): gloves(s,'26262c',False,'f07a1e',.03); sling(s,1,.026,'2a2a32',line='f07a1e'); _g(s,'R',.45,.022,'2a2a32',line='f07a1e',po='f07a1e'); choker(s,'26262c',.010)
@ex
def _rafa(s): gloves(s,'5a3a28',True,'f0b03a'); _g(s,'L',.45,.022,'5a3a28',po='7a5238'); arm(s,'R',1.80,.020,'2f8f5b')
@ex
def _aya(s): _b(s,.04,.032,'18181e',line='d8202c'); gloves(s,'d8202c',False,'18181e',.03); _g(s,'R',.45,.022,'18181e',line='d8202c'); arm(s,'L',.45,.026,'18181e',line='ffffff')
@ex
def _malu(s): gloves(s,'ff5a8a',True,'5aff9a'); choker(s,'2a2a3a',.010); _g(s,'R',.42,.018,'2a2a3a',line='5aff9a')
@ex
def _kenji(s): _b(s,.045,.026,'2a1c18')
@ex
def _cris(s): arm(s,'R',.35,.034,'c8f03a',line='ffffff'); gloves(s,'f4f4f4',False,'2a3a5a',.02)
@ex
def _lara(s): arm(s,'L',1.80,.022,'c8703a',line='fff0c8'); arm(s,'R',1.84,.012,'f0c050')
@ex
def _jo(s): _b(s,.045,.030,'18181e',line='d8202c'); gloves(s,'18181e',True,'d8202c'); arm(s,'L',.40,.030,'f0c050',line='18181e'); _g(s,'R',.42,.022,'18181e',po='d8202c')
@ex
def _carol(s): choker(s,'3ab8a8',.008)
@ex
def _luna(s): choker(s,'20244a',.008)
# ---- street people: something in the hand of the tailor for everybody
def crossbag(s,side,col,flap,strap='3a2a28',size=(.150,.115,.050)):
    """bag on the hip, strap over the other shoulder"""
    q,at=sling(s,side,.022,strap,line='c8b090',gloss=.15); h,ah=belt(s,YB(s,'C_Hips',-.015),.010,strap); pouch(s,ah(-72*side),size,col,flap)
def fanny(s,col,flap,y=.035): q,at=belt(s,YB(s,'C_Hips',y),.026,flap); pouch(s,at(14),(.150,.078,.050),col,flap)
@ex
def _ped01(s): crossbag(s,1,'c86a5a','a84a44','5a2a2a'); arm(s,'L',1.82,.014,'e0c070',kind='metal'); choker(s,'e8c878',.005)
@ex
def _ped02(s): arm(s,'R',1.86,.020,'20222a',line='5ae0c0')
@ex
def _ped03(s): arm(s,'R',1.80,.010,'f0c050',kind='metal'); arm(s,'R',1.72,.008,'f0c050',kind='metal'); belt(s,YB(s,'C_Spine',.0),.030,'b83a5a'); choker(s,'f4e8d0',.010,gloss=.9)
@ex
def _ped04(s): arm(s,'R',1.80,.034,'f4f4f4'); fanny(s,'f05a28','2a2c34')
@ex
def _ped05(s): choker(s,'f4e4c0',.007); arm(s,'R',1.84,.016,'5ac8b0',line='ffffff')
@ex
def _ped07(s): crossbag(s,-1,'4a5468','363e50','23262e',(.190,.140,.045)); _b(s,.045,.026,'241a18')
@ex
def _ped08(s): arm(s,'R',.52,.034,'2a2440',line='ffffff'); fanny(s,'f4f0ff','c8468a',.045)
@ex
def _ped09(s): choker(s,'e8c050',.008,kind='metal'); arm(s,'L',1.80,.030,'5a3018',line='e8c050'); arm(s,'R',1.84,.012,'2f8f5b')
@ex
def _ped10(s): arm(s,'L',1.84,.016,'ffffff',line='3a7ac8'); crossbag(s,1,'f4e8d8','e0a090','c88a78',(.130,.100,.045))
@ex
def _ped11(s): choker(s,'18181c',.016,line='d8d8e0'); arm(s,'R',1.78,.036,'18181c',line='d8d8e0'); _g(s,'L',.42,.020,'18181c')
@ex
def _ped12(s): fanny(s,'2f6a8a','22404f'); arm(s,'L',1.82,.022,'2a2a30',line='e0c070')
def wearables():
    """hats, glasses, bags for the shop: one file with all of them, positions relative to their bone on Hana's body"""
    s=hanaw('hana'); t=s.t; k=1.58/1.60; W=[('goggles','goggles','C_Head',(0,.008,.004),(-5,0,0),1.05,{}),('cap','cap','C_Head',(0,.012,.002),(6,0,0),1.12,{}),('beret','beret','C_Head',(.004,.010,.004),(-8,0,-7),1.10,{'5a2a34':'ff7ab0','401c24':'d8508a'}),('strawhat','strawhat','C_Head',(0,.016,0),(-4,0,0),1.10,{}),('catears','catears','C_Head',(0,.006,0),(0,0,0),1.09,{}),('crown','crown','C_Head',(0,.176,-.005),(-6,0,0),1.05,{}),('helmet','helmet','C_Head',(0,.004,0),(0,0,0),1.10,{}),('glasses_round','glasses_round','C_Head',(0,0,-.001),(0,0,0),1.06,{}),('glasses_heart','glasses_heart','C_Head',(0,0,-.001),(0,0,0),1.06,{}),('sunglasses','sunglasses','C_Head',(0,0,-.001),(0,0,0),1.06,{}),('headphones','headphones','C_Head',(0,.004,0),(0,0,0),1.07,{}),('djphones','djphones','C_Head',(0,.002,0),(0,0,0),1.03,{}),('backpack','backpack','C_UpperChest',(0,-.02,.0),(0,0,0),.92,{'4a6fb8':'ff8fc0','2f4a80':'c84a86'}),('capybag','capybag','C_UpperChest',(0,-.02,.0),(0,0,0),.95,{}),('scarf','scarf','C_Neck',(0,0,0),(0,0,0),1.,{'e8d8c0':'ff6a8a','dcc8ac':'d84a6a'})]
    pal=[]; items=[]; blob=[]; off=0
    def w(a,ty):
        nonlocal off; a=np.ascontiguousarray(a,ty); blob.append(a.tobytes()); o=off; off+=a.nbytes; return o
    for name,src,bone,pos,rot,sc,col in W:
        P=[];N=[];C=[];U=[];T=[];SN=[]; b=0
        for p in acc(src,t,'J_Bip_'+bone,pos,rot,sc,col):
            q=tuple(np.round(p.tex[0,0],4)); 
            if q not in pal: pal.append(q)
            n=len(p.P); P.append((p.P-t.pos['J_Bip_'+bone])*k); N.append(p.N); SN.append(smooth_normals(p.P,p.N,p.T)); C.append(np.tile([KIND.get(p.kind,.25),p.out*.5,1,.25 if p.kind=='cloth' else 0],(n,1))); U.append(np.full(n,float(pal.index(q)))); T.append(p.T+b); b+=n
        P,N,SN,C,U,T=map(np.concatenate,(P,N,SN,C,U,T)); items.append(dict(name=name,bone='J_Bip_'+bone,n=len(P),t=int(T.size),P=w(P,'<f4'),N=w(N,'<f4'),S=w(SN,'<f4'),C=w(C,'<f4'),U=w(U,'<f4'),T=w(T,'<i4')))
    h=json.dumps(dict(items=items,pal=[[float(x) for x in q] for q in pal])).encode(); os.makedirs(OUT,exist_ok=True); open(os.path.join(OUT,'wear.wear'),'wb').write(struct.pack('<I',len(h))+h+b''.join(blob)); print('wear',len(items),len(pal))
@person
def hana_classica():   # the pink look of the first versions
    s=Who('hana_classica',1.58,'fair',length={'upperleg':1.03,'lowerleg':1.04}); t=s.t; den='3b6bc6'
    top=s.wear(tee(t,'fff4e4',.27,widen=.9)); P,N,m=top.posmap(); lay(top,band(np.abs(P[...,0]),top.slim-.02,top.slim),'ff9a5a'); s.wear(rib(top,t,'ff9a5a'))
    ov=s.wear(trousers(t,den,weave=.3,widen=1.08)); P,N,m=ov.posmap(); ky=YB(s,'L_LowerLeg'); ax=np.abs(np.abs(P[...,0])-abs(t.pos['J_Bip_L_LowerLeg'][0])); k=(ax<.045)*band(P[...,1],ky-.035,ky+.055)*(N[...,2]>.1); lay(ov,k*(P[...,0]<0),'e8734a'); k2=(ax<.041)*band(P[...,1],ky-.031,ky+.051)*(N[...,2]>.1); lay(ov,(k-k2).clip(0,1)*(P[...,0]<0)*(np.sin(P[...,1]*900+P[...,0]*900)>0),'fff0c8')
    s.tuck(ov,YB(s,'L_Foot',.085)); bib=shell(top,t,.008,lambda P,N:((np.abs(P[...,0])<.082-.16*np.clip(P[...,1]-Y(t,'C_Chest'),0,1))&(P[...,1]<Y(t,'C_UpperChest',.006))|(np.abs(np.abs(P[...,0])-.060)<.0125)&(P[...,1]>Y(t,'C_Chest'))|(P[...,1]<Y(t,'C_Spine',.0)))&(np.abs(P[...,0])<.17),2048,'bib'); P,N,m=bib.posmap(); bib.sh=(resize(np.dstack([top.sh]*4)/2,2048,2048)[...,0]*2)*(1+.3*(fbm(P*900,7,2)-.5)); bib.tex[...,:3]=np.clip(hexc(den)*bib.sh[...,None],0,1); y=P[...,1]; x=np.abs(P[...,0])
    fr=N[...,2]>0; pk=(x<.046)*band(y,YB(s,'C_Chest',-.015),YB(s,'C_Chest',.055))*fr; pi=(x<.0435)*band(y,YB(s,'C_Chest',-.0125),YB(s,'C_Chest',.0525))*fr; lay(bib,pk,hexc(den)*.62); lay(bib,pi,hexc(den)*1.12); lay(bib,band(y,YB(s,'C_Chest',.040),YB(s,'C_Chest',.0415))*pi,'fff0c8')
    ed=np.abs(x-(.075-.16*np.clip(y-Y(t,'C_Chest'),0,1)))<.0011; lay(bib,ed*(y<YB(s,'C_UpperChest',.0))*(y>YB(s,'C_Spine'))*fr*(np.sin(y*1500)>-.2),'fff0c8')
    lay(bib,(np.hypot(x-.060,y-YB(s,'C_UpperChest',-.012))<.0085)*fr,'f0c860',1,.3); star=np.array(Image.new('RGBA',(8,8)))
    decal(bib,text('H',220,'ffd860',outline='e8734a'),0,YB(s,'C_Chest',.018),.034); s.wear(bib); alpha(top,lambda P,N:P[...,1]>Y(t,'C_Spine',-.02)); push(ov,lambda P,N:-.012*sstep(YB(s,'C_Hips',-.05),YB(s,'C_Hips',.0),P[:,1]))
    s.wear(boots(t,s.b,'c08a4c',.17,sole='5a3a28')); s.add('toolbelt','C_Hips',(0,.045,0),scale=1.07); s.add('bandana','C_Neck',(0,.0,0),scale=.98,d8402a='f0483a'); s.add('watch','L_Hand')
    hanahead_rosa(s)
# =================================================================== v13: the people you can play as (Core/Quem.cs has their names and quirks)
def grease(p,amt=.45,seed=3,f=12,a=.60): P,N,m=p.posmap(); lay(p,sstep(a,a+.13,fbm(P*f,seed)),'1e1b18',amt); return p
def rag(s,at,col='c4b89e'): solidbox(s,at,(.055,.085,.010),col,'cloth',5,shift=(0,-.040),gloss=.1,out=.8); solidbox(s,at,(.040,.120,.008),hexs(hexc(col)*.86),'cloth',4,shift=(.012,-.050),off=.003,gloss=.1,out=.8)
def dungarees(s,top,den,stitch_='c8a878',patch=None):
    t=s.t; ov=s.wear(trousers(t,den,weave=.3,widen=1.08)); grease(ov); P,N,m=ov.posmap(); ky=YB(s,'L_LowerLeg'); ax=np.abs(np.abs(P[...,0])-abs(t.pos['J_Bip_L_LowerLeg'][0])); f=(N[...,2]>.1)
    if patch: k=(ax<.045)*band(P[...,1],ky-.035,ky+.055)*f; lay(ov,k*(P[...,0]<0),patch)
    s.tuck(ov,YB(s,'L_Foot',.085)); bib=shell(top,t,.008,lambda P,N:((np.abs(P[...,0])<.082-.16*np.clip(P[...,1]-Y(t,'C_Chest'),0,1))&(P[...,1]<Y(t,'C_UpperChest',.006))|(np.abs(np.abs(P[...,0])-.060)<.0125)&(P[...,1]>Y(t,'C_Chest'))|(P[...,1]<Y(t,'C_Spine',.0)))&(np.abs(P[...,0])<.17),2048,'bib'); P,N,m=bib.posmap(); bib.sh=(resize(np.dstack([top.sh]*4)/2,2048,2048)[...,0]*2)*(1+.3*(fbm(P*900,7,2)-.5)); bib.tex[...,:3]=np.clip(hexc(den)*bib.sh[...,None],0,1); y=P[...,1]; x=np.abs(P[...,0]); fr=N[...,2]>0
    pk=(x<.046)*band(y,YB(s,'C_Chest',-.015),YB(s,'C_Chest',.055))*fr; pi=(x<.0435)*band(y,YB(s,'C_Chest',-.0125),YB(s,'C_Chest',.0525))*fr; lay(bib,pk,hexc(den)*.55); lay(bib,pi,hexc(den)*1.10); lay(bib,band(y,YB(s,'C_Chest',.040),YB(s,'C_Chest',.0415))*pi,stitch_); lay(bib,(np.abs(P[...,0]-.012)<.0012)*pi*(y<YB(s,'C_Chest',.040)),stitch_)
    ed=np.abs(x-(.075-.16*np.clip(y-Y(t,'C_Chest'),0,1)))<.0011; lay(bib,ed*(y<YB(s,'C_UpperChest',.0))*(y>YB(s,'C_Spine'))*fr*(np.sin(y*1500)>-.2),stitch_); lay(bib,(np.hypot(x-.060,y-YB(s,'C_UpperChest',-.012))<.0085)*fr,'c8ccd0',1,.4); grease(bib,.4,5); s.wear(bib); alpha(top,lambda P,N:P[...,1]>Y(t,'C_Spine',-.02)); push(ov,lambda P,N:-.012*sstep(YB(s,'C_Hips',-.05),YB(s,'C_Hips',.0),P[:,1])); return ov,bib
@person
def hana():   # Vovo's granddaughter: navy dungarees with grease, cream shirt, red bandana
    s=hanaw('hana'); t=s.t; top=s.wear(tee(t,'ddd3bd',.30,widen=.9)); grease(top,.22,8,9,.64); s.wear(rib(top,t,'2b3850')); dungarees(s,top,'33425c',patch='4a5c78'); gloves(s,'6f6455',cuff='4c443a',wrist=.02)
    s.wear(boots(t,s.b,'6a4428',.18,sole='2a1d16',laces='a8906a')); s.add('toolbelt','C_Hips',(0,.045,0),scale=1.07); s.add('bandana','C_Neck',(0,.0,0),scale=.98,d8402a='a8321f'); s.add('watch','L_Hand'); q,at=belt(s,YB(s,'C_Hips',.012),.020,'3a2a1e'); rag(s,at(150)); hanahead(s)
@person
def p_tadeu():   # used to drive a tow truck: broad, short beard, open work shirt
    s=male('p_tadeu',1.82,'brown',{'spine':1.06,'chest':1.08,'upperchest':1.07,'upperarm':1.14,'lowerarm':1.1},{'upperleg':1.02},age=31); t=s.t; q=s.wear(tee(t,'e4ded0',.24,widen=.97)); grease(q,.25,8,9,.64); s.wear(rib(q,t,'e4ded0'))
    j=s.wear(jacket(t,'3f5a4c',1.04,.060,hem=YB(s,'C_Hips',-.03),sleeve=.40,zipc='2c4036')); grease(j,.35,6); decal(j,text('GUINCHO',170,'e8dcc0'),0,YB(s,'C_UpperChest',-.005),.20,'back'); p=s.wear(jeans(t,'3a4660',widen=1.02)); grease(p); s.tuck(p,YB(s,'L_Foot',.085)); s.wear(boots(t,s.b,'5a3c26',.18,sole='1e1712')); q,at=belt(s,YB(s,'C_Hips',.045),.030,'3a2618'); buckle(s,at(0),.032,'c8b070'); rag(s,at(140)); s.add('watch','L_Hand',scale=1.12)
    s.face('BM',('1c100a','5a3418','c08a54'),'150d0a',.15,None,'140b09',dict(jaw=1.03,eye=.96),mk=dict(stubble=('241812',.3))); tx=strandtex(HAIR['black'],51); s.hair=[scalp(t,HAIR['black'])]; s.locks(tx,'c',lambda L:curls(L,.045,150,.0066,2.4,.016,46,vol=.018),stiff=.7); s.beard(H('0d090b','151012','1f1819','2e2526'),.78,.85,.006); s.done(shadow=.25)
@person
def p_dandara():   # race mechanic: burnt orange coverall tied at the waist, long braids
    s=Who('p_dandara',1.69,'dark',rad={'upperarm':1.06},length={'upperleg':1.07,'lowerleg':1.07}); t=s.t; q=s.wear(tee(t,'34373d',.24,widen=.92)); grease(q,.2,8); s.wear(rib(q,t,'34373d')); decal(q,text('EQUIPE 78',170,'e8dcc0'),0,YB(s,'C_Chest',.05),.13)
    p=s.wear(trousers(t,'b8562a',widen=1.12)); grease(p); w=wrap(t,s.b,[p,q],YB(s,'C_Hips',.075),YB(s,'C_Hips',.028),180,-180,.006,nu=48,nv=5); s.wear(fabric(w,'b8562a',.3))
    for sg in(-1,1): s.wear(sleeve_knot(t,s,sg,'b8562a'))
    s.tuck(p,YB(s,'L_Foot',.085)); s.wear(boots(t,s.b,'2c2a2a',.18,sole='161414',laces='b8562a')); gloves(s,'4a4038',True); s.add('hoops'); s.add('watch','L_Hand')
    s.face('HF',('1a0e08','5a3018','c88a50'),'100a08',.25,('a04a48',.45),'100908',dict(jaw=.97,tilt=.05,eye=1.02)); tx=strandtex(HAIR['black'],52); s.hair=[scalp(t,HAIR['black'])]; s.locks(tx,'b',lambda L:(pulled(L,(0,.085,-.118),64,.016,.007),ring(L,(0,.085,-.120),.030,(0,-.4,-1)),[braid(L,(x,.080+.012*(1-abs(x)*30),-.122),.30-abs(x)*1.2,.0095) for x in(-.030,-.018,-.006,.006,.018,.030)]),stiff=.45,grav=.08); s.done(ring=.2)
@person
def p_joca():   # never sleeps: ginger, glasses, grey hoodie
    s=male('p_joca',1.77,'pale',{'spine':.93,'upperarm':.95},{'upperleg':1.03,'lowerleg':1.04},age=24); t=s.t; q=s.wear(sweater(t,'6d7a80',True)); grease(q,.25,8); decal(q,text('PLANTÃO',170,'e8dcc0'),0,YB(s,'C_Chest',.03),.15); p=s.wear(trousers(t,'4c4a3c',widen=1.10)); grease(p,.35); s.tuck(p,YB(s,'L_Foot',.06)); s.wear(shoes(t,'2c3e58','e8e4d8')); s.add('glasses_rect'); s.add('watch','L_Hand')
    s.face('HM',('1e4a3a','4c9a78','c8f0d8'),'8a4a22',.3,None,'4a2418',dict(eye=1.04,jaw=.97),mk=dict(freckles=.8)); s.hair=hair('Fumi',t,H('5a2410','9a4420','cc7436','f0b070'),scale=1.03); s.done(ring=.4)
@person
def p_ivone():   # thirty years behind counters: petrol green coverall, silver in her hair
    s=Who('p_ivone',1.63,'warm',rad={'spine':(1.14,1.18),'hips':(1.12,1.12),'chest':1.06,'upperarm':1.12,'upperleg':1.08},age=48); t=s.t; u=s.wear(uniform(t,'2f5f60','24494a',collarc='2f5f60')); grease(u,.3,6); decal(u,text('IVONE',150,'f0e4c8'),.058,YB(s,'C_UpperChest',-.012),.046); decal(u,text('MECÂNICA',170,'f0e4c8'),0,YB(s,'C_UpperChest',-.02),.19,'back'); p=s.wear(trousers(t,'2f5f60',widen=1.08)); grease(p); s.tuck(p,YB(s,'L_Foot',.085)); s.wear(boots(t,s.b,'4a3424',.17,sole='1c1612')); q,at=belt(s,YB(s,'C_Hips',.055),.030,'3a2618'); buckle(s,at(0),.030,'c8b070'); pouch(s,at(75),(.055,.075,.026),'5a3c26'); rag(s,at(-120)); s.add('studs'); s.add('watch','L_Hand')
    s.face('BF',('2a1a10','74482a','d8a878'),'4a3a34',.35,('b0483c',.5),'2a1814',dict(jaw=1.04,cheek=.05,eye=.94),mk=dict(wrinkle=.45),hl='sharp'); hc=H('2c2422','574a46','8e827e','d8d0ca'); tx=strandtex(hc,54); s.hair=[scalp(t,hc)]; s.locks(tx,'w',lambda L:(cover(L,.125,56,.036,.012,face=48,vol=.018,wave=(.008,1.6),el_top=66),),stiff=.6); s.hair+=bangs('HF',t,hc,sc=1.0); s.done(ring=.3)
@person
def p_yara():   # from up the river: black braid, denim vest, khaki trousers
    s=Who('p_yara',1.61,'tan',rad={'spine':.98},length={'upperleg':1.03,'lowerleg':1.03}); t=s.t; q=s.wear(tee(t,'c8963a',.28,widen=.92)); grease(q,.2,8,9,.64); s.wear(rib(q,t,'8a5a20')); j=s.wear(jacket(t,'44587a',1.03,.066,hem=YB(s,'C_Hips',.02),sleeve=.10,zipc='c8ccd0')); grease(j,.25,6); p=s.wear(trousers(t,'8a7c5a',widen=1.10)); grease(p); P,N,m=p.posmap(); k=band(P[...,1],YB(s,'L_LowerLeg',.09),YB(s,'L_LowerLeg',.20))*(np.abs(N[...,0])>.6); lay(p,k,'75683f'); s.tuck(p,YB(s,'L_Foot',.085)); s.wear(boots(t,s.b,'5c3a22',.17,sole='221812')); q,at=belt(s,YB(s,'C_Hips',.045),.028,'4a2f1c'); buckle(s,at(0),.028,'c8b070'); rag(s,at(140),'a8452f'); s.add('bandana','C_Neck',(0,0,0),scale=.98,d8402a='2f6b5c'); s.add('bracelets','L_Hand',ff6aa8='a8321f',_6ad8e0='c8963a')
    s.face('F',('160d0a','4a2a18','b07a48'),'120c0c',.35,('b8584a',.4),'140c0a',dict(jaw=.98,cheek=.03,tilt=.08,eye=1.03)); hc=H('08070b','131118','262430','5c5a70'); tx=strandtex(hc,55); s.hair=[scalp(t,hc)]; s.locks(tx,'b',lambda L:(pulled(L,(0,.03,-.112),46,.028,.008),braid(L,(0,.03,-.115),.40,.0190),ring(L,(0,.02,-.118),.022,(0,-1,-.3)),sidelocks(L,.15,.018,60)),stiff=.4,grav=.08); s.hair+=bangs('E',t,hc,sc=1.0); s.done(ring=.5)
@person
def p_gilson():   # retired bus driver: round, grey moustache, braces
    s=male('p_gilson',1.73,'warm',{'spine':(1.26,1.42),'chest':(1.14,1.2),'hips':(1.14,1.22),'upperarm':1.12,'upperleg':1.06},{'upperleg':.97,'lowerleg':.97},age=56); t=s.t; q=s.wear(tee(t,'d8d6cc',.30,widen=.98)); grease(q,.25,8,9,.62); s.wear(rib(q,t,'7a4a30')); P,N,m=q.posmap(); lay(q,((P[...,1]/.030)%1<.16),'a8b4b0'); lay(q,(np.abs(np.abs(P[...,0])-.068)<.0125),'6a2c1c'); p=s.wear(trousers(t,'4a5058',widen=1.04)); grease(p); s.tuck(p,YB(s,'L_Foot',.07)); s.wear(boots(t,s.b,'33261c',.15,sole='16110e')); s.add('watch','L_Hand',scale=1.15)
    s.face('BM',('2a3440','5c7488','c8d8e4'),'8c867e',.35,None,'33241e',dict(jaw=1.10,cheek=.09,eye=.88),mk=dict(wrinkle=.7),hl='dull',lash=False); hc=H('4a4a50','7c7c84','aeaeb6','e6e6ec'); tx=strandtex(hc,56); s.hair=[scalp(t,hc)]; s.locks(tx,'s',lambda L:short(L,.042,130,.026,lift=.010,el0=-15)); s.beard(H('5a5a5e','8a8a8e','b4b4b8','dcdce0'),0,1.35,.010); s.done(shadow=.2)
if __name__=='__main__':
    if sys.argv[1:]==['wear']: wearables(); sys.exit()
    ids=sys.argv[1:] or list(CAST)
    if len(ids)>3:
        import subprocess; n=6; ps=[subprocess.Popen([sys.executable,__file__]+[i]) for i in ids[:n]]; rest=ids[n:]
        while rest or any(p.poll() is None for p in ps):
            time.sleep(.2)
            for k,p in enumerate(ps):
                if p.poll() is not None and rest: ps[k]=subprocess.Popen([sys.executable,__file__,rest.pop(0)])
    else:
        for i in ids:
            t0=time.time()
            try: CAST[i](); print('  %.1fs'%(time.time()-t0),flush=True)
            except Exception: import traceback; print('FAILED',i); traceback.print_exc()
