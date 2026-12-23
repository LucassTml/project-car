"""Posters with the girls. Cutouts come from the game:  XARGS="-sheet cut -cuts <abs>/Tools/girl_cuts.txt" ./cam.sh <dir> "do:sheet;wait:40;x,0,1,0,0,0,10"
then  python Tools/girl_art.py <dir> [names...]  -> Assets/Resources/Pic/art_*.jpg.  Fonts: the game's own (OFL)."""
import sys,os,math,random
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..'); FD=os.path.join(R,'Assets/Resources/Fonts/'); CUT=sys.argv[1]; ART={}
JP,LIL,BAR,KAL,RND='MPLUSRounded1c-Black.ttf','LilitaOne-Regular.ttf','BarlowCondensed-Bold.ttf','Kalam-Bold.ttf','MPLUSRounded1c-Bold.ttf'
def art(f): ART[f.__name__]=f; return f
def hx(h,a=255): h=h.lstrip('#'); return tuple(int(h[i:i+2],16) for i in(0,2,4))+(a,)
class P:
    def __init__(s,w=768,h=1152,top='ffffff',bot=None,mid=None):
        s.w,s.h=w,h; c=[np.array(hx(x)[:3],float) for x in([top,mid,bot] if mid else [top,bot or top])]; t=np.linspace(0,len(c)-1,h); i=np.minimum(t.astype(int),len(c)-2); f=(t-i)[:,None]; c=np.array(c); g=c[i]*(1-f)+c[i+1]*f; s.a=np.repeat(g[:,None],w,1)/255
    def im(s): return Image.fromarray((s.a.clip(0,1)*255+.5).astype(np.uint8))
    def lay(s,im,x=0,y=0,a=1.):
        """straight-alpha image on top"""
        q=np.asarray(im.convert('RGBA'),float)/255; s.pre(q[...,:3]*q[...,3:],q[...,3],x,y,a); return s
    def pre(s,c,al,x,y,a=1.):
        h,w=al.shape; x,y=int(x),int(y); x0,y0,x1,y1=max(x,0),max(y,0),min(x+w,s.w),min(y+h,s.h)
        if x1<=x0 or y1<=y0: return s
        q=c[y0-y:y1-y,x0-x:x1-x]*a; k=al[y0-y:y1-y,x0-x:x1-x,None]*a; s.a[y0:y1,x0:x1]=s.a[y0:y1,x0:x1]*(1-k)+q; return s
    def draw(s,f,a=1.,blur=0,ss=2):
        im=Image.new('RGBA',(s.w*ss,s.h*ss)); d=ImageDraw.Draw(im); f(d,ss); im=im.resize((s.w,s.h),Image.LANCZOS); 
        if blur: im=im.filter(ImageFilter.GaussianBlur(blur))
        return s.lay(im,0,0,a)
    def add(s,f,a=1.,blur=0,ss=2):
        im=Image.new('RGB',(s.w*ss,s.h*ss)); f(ImageDraw.Draw(im),ss); im=im.resize((s.w,s.h),Image.LANCZOS); im=im.filter(ImageFilter.GaussianBlur(blur)) if blur else im; s.a=1-(1-s.a.clip(0,1))*(1-np.asarray(im,float)/255*a); return s
    def girl(s,name,cx,foot,height,outline=0,oc='ffffff',shadow=None,glow=None,tint=None,flip=False,rim=None):
        """cutout with its bottom at `foot`, centre at cx, scaled to `height` pixels"""
        im=Image.open(os.path.join(CUT,name+'.png')).convert('RGBA'); q=np.asarray(im,float)/255; al=q[...,3]; ys,xs=np.where(al>.05); q=q[ys.min():ys.max()+1,xs.min():xs.max()+1]; k=min(height/q.shape[0],s.w*.97/q.shape[1]); w,h=max(1,int(q.shape[1]*k)),int(q.shape[0]*k)
        q=np.stack([np.asarray(Image.fromarray((q[...,i]).astype(np.float32),'F').resize((w,h),Image.LANCZOS)) for i in range(4)],-1).clip(0,1); q=q[:,::-1] if flip else q; pd=40+outline; c=np.zeros((h+2*pd,w+2*pd,3)); al=np.zeros((h+2*pd,w+2*pd)); c[pd:-pd,pd:-pd]=q[...,:3]; al[pd:-pd,pd:-pd]=q[...,3]; x,y=cx-w/2-pd,foot-h-pd; m=Image.fromarray((al*255).astype(np.uint8)); full=lambda b: np.ones(al.shape+(3,))*np.array(hx(b)[:3])/255
        if shadow: b=np.asarray(m.filter(ImageFilter.GaussianBlur(9)),float)/255; s.pre(full(shadow[0])*b[...,None],b,x+shadow[1],y+shadow[2],shadow[3])
        if glow: b=np.asarray(m.filter(ImageFilter.MaxFilter(13)).filter(ImageFilter.GaussianBlur(16)),float)/255; s.pre(full(glow)*b[...,None],b,x,y,.85)
        if outline:
            b=m
            for _ in range(outline//2): b=b.filter(ImageFilter.MaxFilter(5))
            b=np.asarray(b.filter(ImageFilter.GaussianBlur(1)),float)/255; s.pre(full(oc)*b[...,None],b,x,y)
        if tint is not None: t=np.array(hx(tint[0])[:3])/255; c=c*(1-tint[1])+c*t*tint[1]*1.25
        if rim: b=np.asarray(m.filter(ImageFilter.GaussianBlur(5)),float)/255; e=(al*(1-np.roll(b,rim[1],1))).clip(0,1); c=1-(1-c)*(1-full(rim[0])*e[...,None]*1.3).clip(0,1); c=np.minimum(c,al[...,None])
        s.pre(c.clip(0,1),al,x,y); return s
    def text(s,t,x,y,size,col='ffffff',font=JP,stroke=0,sc='000000',shadow=None,rot=0,anchor='mm',sx=1.,track=0,a=1.):
        f=ImageFont.truetype(FD+font,size*2); st=stroke*2; pad=st+size
        if track: ws=[f.getlength(c) for c in t]; W=int(sum(ws)+track*2*(len(t)-1)); H=size*3
        else: b=f.getbbox(t,stroke_width=st); W,H=b[2]-b[0],b[3]-b[1]
        im=Image.new('RGBA',(W+2*pad,H+2*pad)); d=ImageDraw.Draw(im)
        if track:
            q=pad
            for c,w in zip(t,ws): d.text((q,pad),c,font=f,fill=hx(col),stroke_width=st,stroke_fill=hx(sc)); q+=w+track*2
        else: d.text((pad-b[0],pad-b[1]),t,font=f,fill=hx(col),stroke_width=st,stroke_fill=hx(sc))
        bb=im.getbbox(); im=im.crop((bb[0]-4,bb[1]-4,bb[2]+4,bb[3]+4)); im=im.resize((max(1,int(im.width/2*sx)),im.height//2),Image.LANCZOS)
        if rot: im=im.rotate(rot,expand=True,resample=Image.BICUBIC)
        X=x-(im.width/2 if anchor[0]=='m' else 0 if anchor[0]=='l' else im.width); Y=y-im.height/2
        if shadow: k=np.asarray(im,float)[...,3]/255; s.pre(np.ones(k.shape+(3,))*(np.array(hx(shadow[0])[:3])/255)*k[...,None],k,X+shadow[1],Y+shadow[2])
        return s.lay(im,X,Y,a)
    def vert(s,t,x,y,size,col='ffffff',gap=1.05,**k):
        for i,c in enumerate(t): s.text(c,x,y+i*size*gap,size,col,**k)
        return s
    def halftone(s,col,x0,y0,x1,y1,step=14,a=.5,r0=0,r1=.62):
        def f(d,k):
            for j,y in enumerate(np.arange(0,s.h+step,step*.866)):
                for x in np.arange(-(j%2)*step/2,s.w+step,step): t=min(1,max(0,((x-x0)*(x1-x0)+(y-y0)*(y1-y0))/((x1-x0)**2+(y1-y0)**2))); r=(r0+(r1-r0)*t)*step; d.ellipse([(x-r)*k,(y-r)*k,(x+r)*k,(y+r)*k],fill=hx(col)) if r>.6 else 0
        return s.draw(f,a)
    def rays(s,cx,cy,col,n=16,a=.5,rot=0):
        return s.draw(lambda d,k:[d.polygon([(cx*k,cy*k)]+[((cx+2200*math.cos((i+u)*2*math.pi/n+rot))*k,(cy+2200*math.sin((i+u)*2*math.pi/n+rot))*k) for u in(0,.5)],fill=hx(col)) for i in range(n)],a,ss=1)
    def sun(s,cx,cy,r,c1,c2,stripes=True):
        im=np.zeros((2*r,2*r,4)); y,x=np.mgrid[0:2*r,0:2*r]; t=(y/(2*r))[...,None]; im[...,:3]=np.array(hx(c1)[:3])*(1-t)+np.array(hx(c2)[:3])*t; al=(r-np.hypot(x-r+.5,y-r+.5)).clip(0,1)
        if stripes:
            for i in range(7): yy=r*(1.08+i*.135); al*=1-((y>yy)&(y<yy+3+i*2.3))
        im[...,3]=al*255; return s.lay(Image.fromarray(im.astype(np.uint8)),cx-r,cy-r)
    def city(s,base,col,lit,seed=1,hmin=60,hmax=260,wmin=34,wmax=80,a=1.,p=.45):
        rs=random.Random(seed)
        def f(d,k):
            x=-10
            while x<s.w:
                w=rs.randint(wmin,wmax); h=rs.randint(hmin,hmax); d.rectangle([x*k,(base-h)*k,(x+w)*k,s.h*k],fill=hx(col))
                for yy in range(int(base-h+10),int(base),15):
                    for xx in range(x+6,x+w-8,12):
                        if rs.random()<p: d.rectangle([xx*k,yy*k,(xx+6)*k,(yy+7)*k],fill=hx(rs.choice(lit)))
                x+=w+rs.choice([0,0,4])
        return s.draw(f,a,ss=1)
    def grid(s,y0,col,a=.8,vx=None,n=16):
        vx=vx or s.w/2
        def f(d,k): [d.line([(vx*k,y0*k),((vx+(i-n/2)*s.w*.32)*k,(s.h*1.5)*k)],fill=hx(col),width=2*k) for i in range(n+1)]; [d.line([(0,(y0+(s.h-y0)*(i/11)**2.1)*k),(s.w*k,(y0+(s.h-y0)*(i/11)**2.1)*k)],fill=hx(col),width=2*k) for i in range(12)]
        def g(d,k): f(d,k); d.rectangle([0,0,s.w*k,y0*k],fill=(0,0,0,0) if d.im.mode=='RGBA' else (0,0,0))
        return s.add(g,a,1.2)
    def rect(s,x0,y0,x1,y1,col,a=1.,r=0,line=None,lw=3): return s.draw(lambda d,k:d.rounded_rectangle([x0*k,y0*k,x1*k,y1*k],r*k,fill=hx(col) if col else None,outline=hx(line) if line else None,width=int(lw*k)),a)
    def poly(s,pts,col,a=1.): return s.draw(lambda d,k:d.polygon([(x*k,y*k) for x,y in pts],fill=hx(col)),a)
    def petals(s,col,n=40,seed=1,rmin=6,rmax=18,a=.9,blur=0):
        rs=random.Random(seed)
        for _ in range(n):
            r=rs.uniform(rmin,rmax); im=Image.new('RGBA',(int(r*8),int(r*8))); d=ImageDraw.Draw(im); c=r*4; d.ellipse([c-r*2,c-r*1.1,c+r*2,c+r*1.1],fill=hx(col)); d.polygon([(c+r*2.1,c),(c+r*1.4,c-r*.4),(c+r*2.1,c-r*.9)],fill=(0,0,0,0)); im=im.rotate(rs.uniform(0,360),resample=Image.BICUBIC).resize((int(r*3),int(r*3*rs.uniform(.5,1))),Image.LANCZOS); s.lay(im,rs.uniform(-20,s.w),rs.uniform(-20,s.h),a)
        return s
    def stars(s,n=120,seed=2,ymax=None,col='ffffff'): rs=random.Random(seed); return s.add(lambda d,k:[(lambda x,y,r:d.ellipse([(x-r)*k,(y-r)*k,(x+r)*k,(y+r)*k],fill=hx(col)[:3]))(rs.uniform(0,s.w),rs.uniform(0,ymax or s.h),rs.choice([.8,1,1.3,2.2])) for _ in range(n)],.9)
    def paper(s,k=.035,vig=.18,seed=1):
        rs=np.random.RandomState(seed); n=rs.normal(size=(s.h//2+1,s.w//2+1)); n=np.asarray(Image.fromarray(n.astype(np.float32),'F').resize((s.w,s.h),Image.BILINEAR)); y,x=np.mgrid[0:s.h,0:s.w]; r=np.hypot((x/s.w-.5)*1.5,(y/s.h-.5)*1.5); s.a=s.a*(1+n[...,None]*k)*(1-vig*(r**2.4)[...,None].clip(0,1)); return s
def vsplit(p,x0,x1,col,a=1.): return p.poly([(x0+60,0),(p.w,0),(p.w,p.h),(x1,p.h)],col,a)
@art
def calendario():
    p=P(768,1152,'fff1dc','ffd9c4'); p.rays(384,430,'ffb98a',22,.45).halftone('ff8f6a',384,120,384,900,16,.25); p.sun(384,410,270,'fff6d8','ffd070',False); p.girl('calendario',384,842,660,8,shadow=('7a2a1a',10,10,.35)); p.rect(0,850,768,1152,'fffaf0'); p.rect(0,846,768,856,'d8362a')
    p.text('OFICINA KAWAII',384,70,86,'d8362a',LIL,6,'fffaf0',('7a1a1a',5,6)); p.text('desde 1978 · motor, funilaria e café passado na hora',384,130,23,'7a2a1a',RND); p.text('JANEIRO',40,898,50,'d8362a',LIL,anchor='lm'); p.text('一月',300,900,44,'2a5a8a',JP); p.text('2027',728,898,50,'2a5a8a',LIL,anchor='rm')
    for i,d in enumerate('DSTQQSS'): p.text(d,94+i*97,948,26,'d8362a' if i==0 else '3a3a44',RND)
    for n in range(31): c=(n+5)%7; r=(n+5)//7; p.text(str(n+1),94+c*97,982+r*29,25,'d8362a' if c==0 else '2a2a34',RND)
    return p.paper()
@art
def rainha():
    p=P(768,1152,'2a6ae0','0f2a78',mid='5aa0ff'); p.rays(384,520,'ffffff',18,.16,.1)
    for i in range(16):
        for j in range(4):
            if (i+j)%2: p.rect(i*48,960+j*48,i*48+48,1008+j*48,'ffffff')
            else: p.rect(i*48,960+j*48,i*48+48,1008+j*48,'10131f')
    p.text('01',384,430,640,'ffffff',LIL,a=.16); p.girl('rainha',384,1030,850,8,'ffffff',('08123a',14,12,.5)); p.text('GRANDE PRÊMIO DA VILA',384,66,60,'ffffff',BAR,4,'10131f'); p.vert('レースの女王',700,190,58,'ffe05a',stroke=5,sc='10204a'); p.text('KAORI',34,1094,92,'ffe05a',LIL,7,'10204a',anchor='lm'); p.text('tricampeã · carro 01',330,1104,34,'ffffff',RND,5,'10204a',anchor='lm'); return p.paper(.02)
@art
def meianoite():
    p=P(768,1152,'1a1040','ff5a8a',mid='6a2a9a'); p.stars(140,3,560); p.sun(384,560,230,'ffe27a','ff4a8a'); p.city(700,'1c1038',['ffd86a','ff7ac0','7ae0ff'],4,60,250); p.poly([(0,700),(768,700),(768,1152),(0,1152)],'160c30'); p.grid(700,'ff5ac8',.75); p.girl('meianoite',384,1086,690,0,glow='ff4aa8',rim=('ff9ad0',6)); p.text('真夜中のドリフト',384,108,74,'fff2fa',JP,5,'c0287a',('1a0a3a',5,6)); p.text('MIDNIGHT DRIFT',384,186,46,'7af0ff',BAR,track=9); p.text('RIN · lado A: Contra-esterço  ·  lado B: Fumaça na Marginal',384,1116,25,'ffd8ee',RND); return p.paper(.03)
@art
def estrada():
    p=P(1024,1024,'ffe9b8','ff9a7a',mid='ffc48a'); p.sun(690,360,190,'fff8dc','ff9a5a'); p.poly([(0,520),(1024,480),(1024,640),(0,640)],'3a9ac0'); [p.rect(x,540+i*22,x+120,543+i*22,'ffffff',.5) for i,x in enumerate((90,420,640,260))]; p.poly([(0,640),(1024,600),(1024,1024),(0,1024)],'f0b88a'); p.poly([(0,820),(1024,730),(1024,1024),(0,1024)],'5a4a5e'); [p.poly([(x,930-x*.06),(x+110,923-x*.06),(x+104,936-x*.06),(x-6,943-x*.06)],'ffe9b8') for x in range(20,1024,220)]
    p.girl('estrada',560,960,640,0,shadow=('5a2a3a',0,12,.4),rim=('ffe0a0',-6)); p.rect(26,26,998,998,None,1,0,'fff8ea',10); p.text('海岸線',74,120,120,'fff8ea',JP,6,'d8583a',anchor='lm'); p.text('ESTRADA DO SOL',78,214,52,'d8583a',BAR,track=7,anchor='lm'); p.text('Helena e os Conversíveis',78,266,32,'7a3a3a',KAL,anchor='lm'); p.text('LP · 33 RPM · ESTÉREO',950,966,24,'fff8ea',BAR,anchor='rm',track=3); return p.paper(.035)
@art
def revista():
    p=P(768,1152,'f8d8e2','e8a8c0',mid='ffeef4'); p.girl('revista',400,1190,1010,0,shadow=('8a4a6a',16,10,.35)); p2=p; p.text('TURBO',384,104,215,'d81e50',BAR,sx=1.28); p.girl('revista',400,1190,1010); p.text('& cia · a revista de quem acelera com classe',384,206,25,'5a1a34',RND); p.text('Edição 208 · R$ 14,90',734,24,20,'5a1a34',RND,anchor='rm')
    for y,a,b in((420,'VALENTINA','“Luxo é ligar de primeira”'),(560,'10 CONVERSÍVEIS','para 1 dia de sol'),(960,'FINANCIAMENTO','sem lágrimas? A gente testou')): p.text(a,34,y,46,'d81e50',BAR,3,'ffffff',anchor='lm'); p.text(b,34,y+40,25,'3a1a2a',RND,3,'ffffff',anchor='lm')
    p.rect(612,1030,736,1116,'ffffff'); [p.rect(622+i*5.2,1040,622+i*5.2+(3 if i*7%5<3 else 1.5),1094,'101014') for i in range(20)]; p.text('9 772027 000208',674,1106,14,'101014',BAR); return p.paper(.012,.1)
@art
def doutora():
    p=P(768,1152,'e8dcff','b8f0e0'); p.halftone('a880f0',0,0,768,1152,18,.35); p.rect(0,0,768,150,'7a4ad0'); p.text('OFICINA TOTAL',384,76,104,'ffffff',LIL,shadow=('3a1a7a',5,6)); p.girl('doutora',430,1190,980,10,shadow=('4a2a8a',12,12,.4))
    for y,a,b in((300,'DRA. ZOE RESPONDE','“Tec-tec-tec é tosse?”'),(480,'ESTETOSCÓPIO','não é só para gente'),(900,'TESTE','seu carro sente saudade?')): p.rect(24,y-34,24+26*len(a)+20,y+22,'ffd84a',1,8); p.text(a,40,y-6,42,'3a1a7a',BAR,anchor='lm'); p.text(b,34,y+48,27,'3a1a7a',RND,4,'ffffff',anchor='lm')
    p.vert('診断',700,230,74,'ff5a9a',stroke=6,sc='ffffff'); return p.paper(.012,.1)
@art
def verao():
    p=P(768,1152,'ff7a8a','ffe08a',mid='ffa86a'); p.sun(384,500,215,'fff6c0','ff8a5a'); p.poly([(0,610),(768,610),(768,820),(0,820)],'2a8aa8'); [p.rect(384-w/2+o,626+i*17,384+w/2+o,630+i*17,'ffe8b0',.8) for i,(w,o) in enumerate(((330,0),(250,20),(300,-16),(180,10),(230,-6),(120,14)))]; p.poly([(0,790),(300,770),(768,810),(768,1152),(0,1152)],'f6d29a'); p.poly([(0,784),(300,764),(768,804),(768,812),(300,774),(0,794)],'fff8ea')
    for x,s in((70,1),(700,-1)):
        p.draw(lambda d,k:d.line([(x*k,1000*k),((x+s*24)*k,700*k),((x+s*70)*k,430*k)],fill=hx('5a3040'),width=18*k,joint='curve')); 
        for a in range(-20,220,34): p.draw(lambda d,k:d.pieslice([(x+s*70-150+70*math.cos(math.radians(a)))*k,(430-60-70*math.sin(math.radians(a)))*k,(x+s*70+150+70*math.cos(math.radians(a)))*k,(430+60-70*math.sin(math.radians(a)))*k],-a-14,-a+14,fill=hx('3a2a4a')))
    p.girl('verao',384,1100,770,0,shadow=('a8603a',18,8,.35),rim=('fff0a0',5)); p.text('SAL & GRAXA',384,104,104,'fffaf0',LIL,7,'d8405a',('7a1a4a',5,7)); p.text('夏の海 · Praia do Sossego · km 90',384,180,31,'fffaf0',RND,3,'b8384a'); return p.paper(.03)
@art
def cha():
    p=P(1152,768,'dff0e0','bfe0c8'); p.halftone('ffffff',0,0,1152,0,20,.6); p.rect(0,540,1152,768,'c89a6a'); p.rect(0,536,1152,548,'8a5a3a'); 
    p.rect(700,60,1090,420,'fff8ea',1,8,'8a5a3a',14); p.rect(720,80,1070,400,'a8dcf4'); p.sun(980,170,48,'fffbe0','ffe08a',False); p.rect(889,74,901,406,'8a5a3a'); p.rect(714,232,1076,242,'8a5a3a'); p.petals('ffb0c8',16,5,6,11); p.rect(330,590,900,640,'8a5a3a',1,10); p.rect(370,640,396,750,'6a4028'); p.rect(834,640,860,750,'6a4028'); p.girl('cha',610,756,600,8,shadow=('5a3a2a',8,8,.35)); p.text('お茶の時間',40,76,76,'3a7a5a',JP,6,'ffffff',anchor='lm'); p.text('pausa para o café',46,142,38,'8a4a3a',KAL,anchor='lm'); p.text('AKEMI  e  YUKI',46,186,26,'3a7a5a',BAR,track=4,anchor='lm'); return p.paper(.025,.14)
@art
def boost():
    p=P(768,1152,'ffd23a','ff7a1e'); p.rays(384,600,'fff2a0',26,.7,.05); p.halftone('ff5a1e',384,500,384,1152,18,.5); p.poly([(60,250),(170,170),(190,60),(330,130),(470,40),(520,150),(690,120),(640,250),(730,350),(560,350),(470,420),(380,340),(220,400),(210,310)],'ffffff'); p.text('BOOST!',384,232,150,'e8302a',LIL,8,'2a1420',('2a1420',7,8),6); p.girl('boost',400,1160,800,10,'2a1420'); p.vert('ターボ',78,560,110,'18b8a8',stroke=8,sc='ffffff'); p.text('MEL · Galpão do Turbo',384,1112,42,'ffffff',LIL,6,'2a1420'); p.text('1,8 kg de pressão e muito amor',384,30,24,'2a1420',RND); return p.paper(.02,.1)
@art
def som():
    p=P(768,1152,'0c0c1c','3a1a6a'); 
    for i in range(24): h=60+190*abs(math.sin(i*1.7)*math.cos(i*.6)); p.rect(i*32+3,760-h,i*32+27,760,'40ffe0' if i%3 else 'ff4ac0',.55)
    for x in(110,658):
        p.rect(x-100,560,x+100,1010,'15151f',1,14,'3a3a52',5)
        for y,r in((660,66),(860,88)): p.draw(lambda d,k:[d.ellipse([(x-q)*k,(y-q)*k,(x+q)*k,(y+q)*k],fill=hx(c)) for q,c in((r,'2a2a3c'),(r*.82,'0e0e16'),(r*.36,'40ffe0'),(r*.28,'1c1c2a'))])
    p.girl('som',384,1090,760,0,glow='40ffe0',rim=('ff6ad0',6)); p.text('JADE',384,150,210,'40ffe0',LIL,shadow=('ff4ac0',7,7)); p.text('SOUND SYSTEM',384,268,56,'ffffff',BAR,track=12); p.vert('重低音',60,330,60,'ff4ac0'); p.text('SÁB 23H · ESTACIONAMENTO DO ENCONTRO',384,1106,31,'ffffff',BAR,track=2); p.text('traga protetor de ouvido e bolo para os vizinhos',384,1136,18,'b8a8ff',RND); return p.paper(.03)
@art
def entrega():
    p=P(768,1152,'fff0c8','ffb84a'); p.poly([(0,470),(768,300),(768,820),(0,990)],'f07a1e'); p.poly([(0,520),(768,350),(768,372),(0,542)],'ffffff',.8); [p.rect(20+i*46,430+i*63,240+i*30,436+i*63,'ffffff',.7) for i in range(7)]; p.girl('entrega',400,1040,720,8,shadow=('8a3a0a',14,12,.4)); p.text('DUDA EXPRESS',384,112,104,'2a2a34',LIL,6,'ffffff',('f07a1e',6,7)); p.text('chega antes da fome',384,188,40,'8a3a0a',KAL); p.vert('速達',706,640,70,'ffffff',stroke=5,sc='2a2a34'); p.rect(0,1062,768,1152,'2a2a34'); p.text('pastel, pastilha de freio e bilhete de amor',384,1106,31,'ffe066',RND); return p.paper(.02)
@art
def lua():
    p=P(768,1152,'0a1030','3a4a9a'); p.stars(220,6,900); p.sun(384,430,250,'fffbe8','c8d8ff',False); p.draw(lambda d,k:[d.ellipse([(384+x-r)*k,(430+y-r)*k,(384+x+r)*k,(430+y+r)*k],fill=hx('b0c0ec')) for x,y,r in((-90,-60,38),(70,40,52),(-30,110,26),(110,-100,22))],.55); p.city(1152,'0a1230',['ffe08a','8ab0ff'],9,60,190,p=.3); p.girl('lua',384,1080,800,0,glow='8ad0ff',rim=('c0f0ff',5)); p.vert('月夜の詩',82,170,72,'f0f6ff',stroke=3,sc='2a3a8a'); p.text('LUNA',686,900,86,'f0f6ff',LIL,4,'2a3a8a',anchor='rm'); p.text('“Meu blefe rima com madrugada.”',384,1112,36,'cfe0ff',KAL); return p.paper(.03)
@art
def sakura():
    p=P(768,1152,'ffe8f0','ff9ab8'); p.sun(384,470,300,'d8304a','e85a70',False); p.petals('ffffff',26,2,8,20,.8); p.girl('sakura',384,1110,900,6,shadow=('a83a5a',12,10,.4)); p.petals('ffc0d4',34,8,8,22,.95); p.vert('桜',92,130,130,'a81e3c'); p.vert('カジノ',90,262,56,'a81e3c'); p.rect(0,1040,768,1152,'8a1430',.92); p.text('Cassino da Sakura',384,1080,60,'ffe8c0',LIL); p.text('a casa sempre sorri',384,1128,26,'ffc8d8',KAL); return p.paper(.025)
@art
def rivais():
    p=P(1152,768,'c81e2c','8a0e1c'); p.poly([(620,0),(1152,0),(1152,768),(500,768)],'2a5ad8'); p.halftone('ffffff',576,0,1152,768,18,.12); p.halftone('000000',576,0,0,768,18,.18); p.girl('rival_a',285,800,700,0,shadow=('3a0410',12,10,.5),rim=('ffd0a0',6)); p.girl('rival_k',868,800,700,0,shadow=('08123a',-12,10,.5),rim=('c0e8ff',-6)); p.poly([(612,0),(634,0),(514,768),(492,768)],'ffffff'); p.text('VS',572,390,210,'ffe05a',LIL,12,'14141e',('14141e',8,10),-8); p.text('AYA',50,690,110,'ffffff',LIL,7,'14141e',anchor='lm'); p.text('KAORI',1102,690,110,'ffffff',LIL,7,'14141e',anchor='rm'); p.text('宿命の対決 · FINAL DA LIGA',576,52,50,'ffffff',JP,5,'14141e'); return p.paper(.02)
@art
def banda():
    p=P(1152,768,'ff9ac8','ffe0a0',mid='ffc8e0'); p.rays(576,460,'ffffff',24,.4); p.halftone('ff5a9a',576,300,576,768,18,.35); p.girl('banda',576,790,650,10,shadow=('a83a6a',10,10,.35)); p.text('カワイイ♥オーケストラ',576,70,70,'ff3a80',JP,7,'ffffff'); p.text('HANA · AKEMI · MIKA · BIA · NINA',576,730,40,'ffffff',LIL,6,'d82a6a'); return p.paper(.02,.1)
@art
def girassol():
    p=P(768,1152,'8ad0f8','fff4c8',mid='d0f0ff'); [p.draw(lambda d,k:[d.ellipse([(x+q-r)*k,(y-r*.6)*k,(x+q+r)*k,(y+r*.6)*k],fill=hx('ffffff')) for q,r in((-60,40),(0,62),(64,44))],.9) for x,y in((170,240),(610,330),(420,150))]; p.poly([(0,820),(768,760),(768,1152),(0,1152)],'7ab84a'); rs=random.Random(4)
    def flower(x,y,r): p.draw(lambda d,k:[d.line([(x*k,y*k),(x*k,(y+r*6)*k)],fill=hx('4a8a34'),width=int(r*.22*k))]+[d.ellipse([(x+math.cos(a)*r*.78-r*.34)*k,(y+math.sin(a)*r*.78-r*.34)*k,(x+math.cos(a)*r*.78+r*.34)*k,(y+math.sin(a)*r*.78+r*.34)*k],fill=hx('ffc82a')) for a in np.linspace(0,6.283,13)]+[d.ellipse([(x-r*.55)*k,(y-r*.55)*k,(x+r*.55)*k,(y+r*.55)*k],fill=hx('6a3a1e'))])
    [flower(x,rs.uniform(740,820),rs.uniform(26,38)) for x in range(20,768,62)]; p.girl('girassol',384,1110,780,0,shadow=('3a6a2a',10,8,.35)); [flower(x,rs.uniform(960,1050),rs.uniform(44,62)) for x in(50,165,610,725)]; p.text('ひまわり',384,86,92,'ffffff',JP,7,'f08a1e'); p.text('um domingo sem capô aberto',384,164,36,'3a6a8a',KAL); return p.paper(.02,.1)
if __name__=='__main__':
    for n in sys.argv[2:] or list(ART): a=ART[n]().im(); a.save(os.path.join(R,'Assets/Resources/Pic/art_%s.jpg'%n),quality=88,optimize=True); print(n,a.size)
