"""Pixel art for the arcade games, drawn as vectors and boiled down to pixels.  python Tools/arcade_art.py [faces]  -> Assets/Scripts/Arcade/Resources/arc"""
import sys,os,math,random
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np
H=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT=os.path.join(H,'Assets/Scripts/Arcade/Resources/arc'); FACES=sys.argv[1] if len(sys.argv)>1 else os.path.join(os.environ['TEMP'],'fun_faces'); F='C:/Windows/Fonts/'
def hx(h,a=255): return tuple(int(h[i:i+2],16) for i in (0,2,4))+(a,)
def mix(a,b,t): return tuple(int(x+(y-x)*t) for x,y in zip(a,b))
class D:
    def __init__(s,w,h,S=8): s.w,s.h,s.S=w,h,S; s.im=Image.new('RGBA',(w*S,h*S),(0,0,0,0)); s.d=ImageDraw.Draw(s.im)
    def c(s,c): return hx(c) if isinstance(c,str) else c
    def poly(s,p,c): s.d.polygon([(x*s.S,y*s.S) for x,y in p],fill=s.c(c))
    def ell(s,x,y,rx,ry,c,ang=0):
        if ang: s.poly([(x+math.cos(t)*rx*math.cos(ang)-math.sin(t)*ry*math.sin(ang),y+math.cos(t)*rx*math.sin(ang)+math.sin(t)*ry*math.cos(ang)) for t in [i*math.pi/16 for i in range(32)]],c)
        else: s.d.ellipse([(x-rx)*s.S,(y-ry)*s.S,(x+rx)*s.S,(y+ry)*s.S],fill=s.c(c))
    def rect(s,x,y,w,h,c,r=0): s.d.rounded_rectangle([x*s.S,y*s.S,(x+w)*s.S-1,(y+h)*s.S-1],r*s.S,fill=s.c(c))
    def line(s,p,c,w=1):
        s.d.line([(x*s.S,y*s.S) for x,y in p],fill=s.c(c),width=int(w*s.S),joint='curve')
        for x,y in p: s.d.ellipse([(x-w/2)*s.S,(y-w/2)*s.S,(x+w/2)*s.S,(y+w/2)*s.S],fill=s.c(c))
    def text(s,x,y,t,size,c,f='ariblk.ttf',a='mm'): s.d.text((x*s.S,y*s.S),t,font=ImageFont.truetype(F+f,int(size*s.S)),fill=s.c(c),anchor=a)
    def hi(s,k): return s.im.resize((int(s.w*k),int(s.h*k)),Image.LANCZOS)
    def px(s,outline='24142c',crop=False):
        a=np.asarray(s.im).astype(float); S=s.S; a=a.reshape(s.h,S,s.w,S,4); al=a[...,3:4]; m=al.sum((1,3)); rgb=(a[...,:3]*al).sum((1,3))/np.maximum(m,1); al=m[...,0]/(S*S*255); out=np.zeros((s.h,s.w,4),'uint8'); on=al>.42; out[...,:3]=np.clip(np.round(rgb/8)*8,0,255); out[...,3]=on*255
        if outline:
            o=hx(outline); p=np.pad(on,1); near=p[:-2,1:-1]|p[2:,1:-1]|p[1:-1,:-2]|p[1:-1,2:]; e=near&~on; out[e]=o
        return Image.fromarray(out,'RGBA')
SPR={}; HI={}
def spr(n,w,h,f,outline='24142c',hi=False):
    d=D(w,h); f(d); SPR[n]=d.px(outline); HI[n]=d
# ------------------------------------------------------------ racer: cars seen from behind
def rear(kind,col,lean=0):
    def f(d):
        w,h=d.w,d.h; cx=w/2+lean*1.2; c=hx(col); dk=mix(c,hx('100818'),.45); lt=mix(c,hx('ffffff'),.4)
        def wh(x0,x1,y): d.rect(x0,y,x1-x0,h-1-y,'17131c',1.5)
        if kind=='moto':
            d.rect(cx-3,h-16,6,15,'17131c',2); d.ell(cx,h-17,6,4,c); d.poly([(cx-7,h-20),(cx+7,h-20),(cx+6,h-33),(cx-6,h-33)],'3a5fd0'); d.ell(cx,h-38,6,6.5,'f2f2f6'); d.rect(cx-6,h-39,12,3,'2a3140',1); d.line([(cx-6,h-30),(cx-12,h-22)],'3a5fd0',3); d.line([(cx+6,h-30),(cx+12,h-22)],'3a5fd0',3); d.rect(cx-9,h-30,18,12,'e8472e',2); d.text(cx,h-24,'!',8,'ffffff'); d.rect(cx-2.5,h-15,5,3,'ff3040'); return
        if kind in('kombi','bus','truck'):
            top=2; wh(5,13,h-9); wh(w-13,w-5,h-9)
            if kind=='truck':
                d.rect(3,top,w-6,h-13,'e9e2d2',1.5); d.rect(5,top+2,w-10,h-18,'cfc4ae'); 
                for i in range(1,4): d.line([(3+i*(w-6)/4,top+2),(3+i*(w-6)/4,h-14)],'a89c86',.7)
                d.rect(3,h-13,w-6,5,'3a3440'); d.text(w/2,h/2-6,'FÉ EM',7,'c0302e'); d.text(w/2,h/2+2,'DEUS',7,'c0302e'); d.rect(5,h-12,6,3,'ff3040'); d.rect(w-11,h-12,6,3,'ff3040'); d.rect(w/2-6,h-12,12,3.5,'f6e8a0'); return
            d.rect(3,top,w-6,h-9,c,5); d.rect(3,h*.46,w-6,h*.54-9,mix(c,hx('ffffff'),.75) if kind=='kombi' else dk,3); d.rect(8,top+4,w-16,h*.28,'26323f',2); d.poly([(12,top+5),(20,top+5),(14,h*.35),(10,h*.35)],'5a7488'); d.rect(5,h-19,5,7,'ff3040',1); d.rect(w-10,h-19,5,7,'ff3040',1); d.rect(w/2-6,h-16,12,4,'e8e8e8'); d.rect(4,h-11,w-8,3,'d8d8dc',1); return
        wh(cx-w*.44,cx-w*.27,h-10); wh(cx+w*.27,cx+w*.44,h-10); L,R=w*.06,w*.94
        if kind=='fusca':
            d.ell(cx,h*.52,w*.33,h*.48,c); d.rect(cx-w*.45,h*.52,w*.2,h*.38,c,4); d.rect(cx+w*.25,h*.52,w*.2,h*.38,c,4); d.ell(cx,h*.66,w*.3,h*.26,lt); d.ell(cx,h*.70,w*.29,h*.25,c); d.rect(cx-w*.17,h*.16,w*.34,h*.2,'26323f',4); 
            for i in range(5): d.line([(cx-6+i*3,h*.45),(cx-6+i*3,h*.5)],dk,.8)
            d.ell(cx-w*.35,h*.62,2.6,3.6,'ff3040'); d.ell(cx+w*.35,h*.62,2.6,3.6,'ff3040'); d.rect(cx-w*.42,h*.84,w*.84,2.2,'d8d8dc',1); d.rect(cx-5,h*.70,10,3.5,'e8e8e8'); return
        # sedans / hatches
        d.poly([(cx-w*.30,1.5),(cx+w*.30,1.5),(cx+w*.40,h*.42),(cx-w*.40,h*.42)],c if kind!='ae86' else 'f4f4f8'); d.poly([(cx-w*.26,3.5),(cx+w*.26,3.5),(cx+w*.34,h*.40),(cx-w*.34,h*.40)],'26323f'); d.poly([(cx-w*.2,4),(cx-w*.08,4),(cx-w*.17,h*.38),(cx-w*.29,h*.38)],'52687c')
        d.rect(cx-w*.46,h*.38,w*.92,h*.42,'f4f4f8' if kind=='ae86' else c,3); d.rect(cx-w*.46,h*.62,w*.92,h*.22,'1b1722' if kind=='ae86' else dk,2); d.rect(cx-w*.44,h*.40,w*.88,1.4,lt if kind!='ae86' else 'ffffff')
        d.rect(cx-w*.43,h*.46,w*.2,h*.13,'ff3040',1); d.rect(cx+w*.23,h*.46,w*.2,h*.13,'ff3040',1); d.rect(cx-w*.43,h*.46,w*.06,h*.13,'ffb040',1); d.rect(cx+w*.37,h*.46,w*.06,h*.13,'ffb040',1); d.rect(cx-w*.17,h*.46,w*.34,h*.13,'17131c' if kind=='ae86' else dk); d.rect(cx-5.5,h*.49,11,3.8,'e8e8e8'); d.ell(cx+w*.25,h*.86,1.8,1.6,'9a9aa6')
        if kind=='ae86': d.rect(cx-w*.36,h*.33,w*.72,2.4,'1b1722',1); d.rect(cx-w*.30,h*.35,1.6,2.6,'1b1722'); d.rect(cx+w*.27,h*.35,1.6,2.6,'1b1722')
    return f
for i,l in enumerate((-3,-1,0,1,3)): spr('p86_%d'%i,60,36,rear('ae86','f4f4f8',l))
spr('t_fusca',48,34,rear('fusca','5ab0d8')); spr('t_fusca2',48,34,rear('fusca','f0c040')); spr('t_uno',50,36,rear('uno','d8402e')); spr('t_opala',58,34,rear('opala','3f8a5a')); spr('t_kombi',50,48,rear('kombi','2f9fb0')); spr('t_truck',64,66,rear('truck','c0302e')); spr('t_moto',28,46,rear('moto','e8a020'))
def palm(d):
    w,h=d.w,d.h; d.line([(w/2+3,h),(w/2+1,h*.6),(w/2-2,h*.3)],'8a6238',4); 
    for i in range(6): d.line([(w/2+3-i*.6,h-4-i*9),(w/2+6-i*.6,h-5-i*9)],'6a4828',1)
    for a,l in ((-150,24),(-120,20),(-60,20),(-30,24),(-178,20),(-2,20)):
        r=math.radians(a); x,y=w/2-2,h*.3; p=[(x,y)]; 
        for k in range(1,6): t=k/5; p.append((x+math.cos(r)*l*t,y+math.sin(r)*l*t*.7+t*t*14))
        d.line(p,'2f8a4a',4.5); d.line(p,'5cc06a',1.6)
    for x in (-4,2): d.ell(w/2+x,h*.33,2.6,2.8,'8a5a30')
spr('s_palm',64,84,palm)
def ipe(c,c2):
    def f(d):
        w,h=d.w,d.h; d.line([(w/2,h),(w/2,h*.5)],'6a4a38',5); d.line([(w/2,h*.65),(w/2-12,h*.42)],'6a4a38',3); d.line([(w/2,h*.6),(w/2+12,h*.4)],'6a4a38',3); r=random.Random(4)
        for i in range(16): a=i*2.4; q=(i/16)**.5; d.ell(w/2+math.cos(a)*q*22,h*.3+math.sin(a)*q*17,8,7,c2 if i%2 else c)
        for i in range(26): a=r.random()*6.3; q=r.random()**.5; d.ell(w/2+math.cos(a)*q*24,h*.27+math.sin(a)*q*17,1.6,1.6,mix(hx(c),hx('ffffff'),.5))
    return f
spr('s_ipe',62,76,ipe('f6c52e','d89a18')); spr('s_ipe2',62,76,ipe('ef7ab8','c04a90')); spr('s_tree',62,76,ipe('4aa85a','2f7a48'))
def board(t1,t2,bg,fg):
    def f(d): w,h=d.w,d.h; d.rect(w*.2,h*.6,3,h*.4,'5a4a40'); d.rect(w*.75,h*.6,3,h*.4,'5a4a40'); d.rect(1,1,w-2,h*.64,'f4efe0',1); d.rect(3,3,w-6,h*.64-4,bg,1); d.text(w/2,h*.21,t1,11,fg); d.text(w/2,h*.46,t2,8.5,fg)
    return f
spr('s_b1',84,56,board('PASTEL','A 2 KM','f6c52e','a02020')); spr('s_b2',84,56,board('CASSINO','DA SAKURA','8a1a5a','ffd98a')); spr('s_b3',84,56,board('OFICINA','KAWAII','ff8fc0','5a1440')); spr('s_b4',84,56,board('BORRACHA','DO RAFA','2a3a50','7af0a0'))
def arrow(s):
    def f(d): w,h=d.w,d.h; d.rect(w/2-1.5,h*.5,3,h*.5,'5a4a40'); d.rect(1,1,w-2,h*.62,'f0c020',2); [d.poly([(6+i*9 if s>0 else w-6-i*9,5),(12+i*9 if s>0 else w-12-i*9,h*.32),(6+i*9 if s>0 else w-6-i*9,h*.62-4),(10+i*9 if s>0 else w-10-i*9,h*.62-4),(16+i*9 if s>0 else w-16-i*9,h*.32),(10+i*9 if s>0 else w-10-i*9,5)],'1a1420') for i in range(3)]
    return f
spr('s_r',36,36,arrow(1)); spr('s_l',36,36,arrow(-1)); spr('s_post',8,40,lambda d:(d.rect(2.5,0,3,40,'d8d8dc'),d.rect(2.5,6,3,6,'e03030')))
def capy(d,k=1,ship=False):
    w,h=d.w,d.h; b='a8703c'; l='c8925a'; dk='7a4c28'; d.ell(w*.52,h*.66,w*.36,h*.30,b); d.ell(w*.24,h*.42,w*.21,h*.24,b); d.rect(w*.04,h*.36,w*.26,h*.27,l,h*.09); d.ell(w*.36,h*.2,w*.05,h*.07,dk); d.ell(w*.24,h*.33,w*.028,h*.045,'201418'); d.ell(w*.08,h*.42,w*.025,h*.03,dk); d.rect(w*.3,h*.82,w*.12,h*.17,dk,1); d.rect(w*.66,h*.82,w*.12,h*.17,dk,1); d.ell(w*.27,h*.13,w*.07,h*.08,'ff9a2e')
spr('s_capy',44,38,capy)
def cow(d): w,h=d.w,d.h; d.rect(12,10,32,16,'f8f4ec',5); d.ell(22,14,6,4,'3a3038'); d.ell(36,19,6,5,'3a3038'); d.rect(3,5,13,12,'f8f4ec',4); d.rect(2,11,8,7,'ffb0a8',3); d.ell(8,9,1.2,1.4,'201418'); [d.rect(x,24,4,10,'e8e0d4') for x in (14,20,35,40)]; d.line([(4,5),(2,2)],'d8c8a0',1.6); d.line([(13,5),(15,2)],'d8c8a0',1.6)
spr('s_cow',48,36,cow)
def bg(name,W,HH,f): SPR[name]=f(W,HH)
def grad(W,HH,stops):
    a=np.zeros((HH,W,4),'uint8'); 
    for y in range(HH):
        t=y/(HH-1)*(len(stops)-1); i=min(int(t),len(stops)-2); q=mix(hx(stops[i]),hx(stops[i+1]),t-i); a[y,:]=q
    # ordered dither
    B=np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]])/16-.5; yy,xx=np.mgrid[0:HH,0:W]; n=B[yy%4,xx%4][...,None]*14; a[...,:3]=np.clip(np.round((a[...,:3]+n)/12)*12,0,255); return Image.fromarray(a,'RGBA')
def ridge(im,base,amp,seed,col,col2=None,per=3):
    W,HH=im.size; r=random.Random(seed); ph=[(k,r.random()*6.28,1/(k**.9)) for k in range(1,14)]; d=ImageDraw.Draw(im); tot=sum(q for _,_,q in ph[per-1:])
    for x in range(W): y=base-amp*sum(math.sin(x/W*2*math.pi*k*1+p)*q for k,p,q in ph[per-1:])/tot*1.6; d.line([(x,y),(x,HH)],fill=hx(col)); (col2 and d.point((x,y),fill=hx(col2)))
    return im
def bg_serra(W,HH): im=grad(W,HH,['3a7fd0','7ab8ec','d8ecf4']); d=ImageDraw.Draw(im); [d.ellipse([x,y,x+w,y+w//3],fill=(255,255,255,255)) for x,y,w in ((40,18,60),(70,12,40),(210,26,70),(330,14,50),(360,20,60),(450,30,40))]; ridge(im,HH*.62,16,3,'7f9fc4',None,2); ridge(im,HH*.76,13,8,'5a8a8a',None,2); return ridge(im,HH*.9,7,5,'3f7a52','62a05e',3)
def bg_praia(W,HH):
    im=grad(W,HH,['4a2a78','c04a8a','ff8a5a','ffd98a']); d=ImageDraw.Draw(im); d.ellipse([230,30,290,90],fill=hx('fff0b0')); [d.rectangle([225,y,295,y+k],fill=im.getpixel((5,y))) for k,y in ((1,58),(2,66),(3,75))]
    d.polygon([(60,HH),(75,60),(92,36),(104,34),(120,58),(150,HH)],fill=hx('5a2a5e')); d.polygon([(130,HH),(150,70),(170,62),(200,HH)],fill=hx('6a3468')); ridge(im,HH*.86,6,3,'4a2450',None,3); d.line([(99,34),(172,62)],fill=hx('3a1c40')); return im
def bg_noite(W,HH):
    im=grad(W,HH,['0c0a24','1c1848','4a2a6a']); d=ImageDraw.Draw(im); r=random.Random(2); [d.point((r.randrange(W),r.randrange(HH*2//3)),fill=(255,255,240,255)) for _ in range(120)]; d.ellipse([400,12,426,38],fill=hx('fff4c8')); d.ellipse([408,8,432,32],fill=im.getpixel((2,18))); x=0
    while x<W:
        w=r.randrange(12,30); h=r.randrange(18,58); d.rectangle([x,HH-h,x+w,HH],fill=hx(r.choice(['1a1438','221a48','2a2054'])))
        for yy in range(HH-h+3,HH-4,5):
            for xx in range(x+2,x+w-2,4): (r.random()<.45 and d.rectangle([xx,yy,xx+1,yy+2],fill=hx(r.choice(['ffd878','ffb050','8fd8ff','ff8fc0']))))
        x+=w
    return im
bg('bg_serra',512,96,bg_serra); bg('bg_praia',512,96,bg_praia); bg('bg_noite',512,96,bg_noite)
# ------------------------------------------------------------ caramelo runner
def dog(ph,mode='run'):
    def f(d):
        c='d8964a'; dk='a8682c'; lt='f4cf98'; y0=0; leg=lambda x,y,a,l=8,col=c: d.line([(x,y),(x+math.sin(a)*l*.55,y+math.cos(a)*l*.55),(x+math.sin(a+.4)*l,y+l*max(.45,math.cos(a)))],col,2.8)
        if mode=='duck': y0=6
        by=12+y0+(math.sin(ph*2)*1 if mode=='run' else 0); s=1 if mode!='duck' else .75
        for x,p,col in ((12,0,dk),(26,math.pi,dk),(14,2.2,c),(28,2.2+math.pi,c)): leg(x,by+4,math.sin(ph+p)*.95 if mode in('run','duck') else (.9 if x<20 else -.9),8*s,col)
        d.line([(9,by),(4,by-4),(3,by-8+math.sin(ph)*2)],c,2.6); d.rect(8,by-5,23,10*s+1,c,4.5); d.rect(12,by+1,16,4*s,lt,2); d.line([(27,by-1),(32,by-6)],c,7); d.ell(34,by-7,5.6,5,c); d.rect(35,by-7,8,4.6,lt,2); d.ell(42.6,by-6,1.5,1.3,'201418'); d.ell(36,by-8.6,1,1.3,'201418'); d.poly([(29,by-10),(33,by-12),(32,by-3),(28.5,by-4)],dk); d.line([(28,by-1),(32,by+1.5)],'e03a4a',2)
        if mode=='run': d.line([(38,by-3),(39,by-1.6)],'e86a7a',1.6)
    return f
for i in range(6): spr('dog%d'%i,46,30,dog(i/6*2*math.pi))
spr('dogj',46,30,dog(0,'jump')); 
for i in range(2): spr('dogd%d'%i,46,30,dog(i*math.pi,'duck'))
spr('o_cone',18,20,lambda d:(d.rect(1,16,16,3,'d8501e',1),d.poly([(9,1),(14.5,17),(3.5,17)],'ff7a2a'),d.poly([(7,7),(11,7),(12,10.5),(6,10.5)],'fff4e8')))
spr('o_hyd',16,24,lambda d:(d.rect(4,6,8,17,'d8302e',2),d.ell(8,6,4.6,4,'e8504a'),d.rect(1.5,11,13,4,'b02420',1.5),d.rect(3,21,10,2.5,'8a1a18')))
spr('o_trash',22,28,lambda d:(d.poly([(3,7),(19,7),(17,27),(5,27)],'5a8a5a'),d.rect(2,3,18,4,'7ab07a',1.5),d.line([(8,11),(8.6,23)],'3f6a42',1.2),d.line([(14,11),(13.4,23)],'3f6a42',1.2)))
spr('o_crate',26,22,lambda d:(d.rect(1,1,24,20,'b07a40',1),d.rect(3,3,20,16,'8a5a2c'),d.line([(4,4),(22,18)],'c89058',2.6),d.line([(22,4),(4,18)],'c89058',2.6)))
for i in range(2): spr('o_bird%d'%i,24,18,lambda d,i=i:(d.ell(12,9,7,4,'8a90a8'),d.ell(19,6,3,2.8,'6a7090'),d.poly([(21,6),(24,7),(21,7.6)],'f0b030'),d.ell(19.6,5.4,.8,.8,'e03030'),d.poly([(5,8),(0,5),(1,11)],'6a7090'),d.poly([(9,8),(15,8),(10,0 if i==0 else 17)],'aab0c8')))
def pastel(d): d.poly([(1,11),(4,3),(16,2),(18,10),(15,13),(3,14)],'e8a848'); d.poly([(3,11),(5,5),(15,4),(16,10)],'f8cc70'); [d.ell(x,y,1,.8,'c07a28') for x,y in ((7,7),(11,9),(13,6))]
spr('i_pastel',20,16,pastel); spr('i_cox',16,18,lambda d:(d.ell(8,11,6.4,6,'d88a30'),d.poly([(3,8),(8,0),(13,8)],'d88a30'),d.ell(6,10,2,3,'f0b058'))); spr('i_can',12,18,lambda d:(d.rect(1,1,10,16,'2f8a4a',2),d.rect(1,6,10,6,'f0c030'),d.ell(6,9,2,2,'d8302e'),d.rect(2,1,8,1.6,'d8d8dc'))); spr('i_bone',18,10,lambda d:(d.rect(4,3.4,10,3.2,'fff4e0'),[d.ell(x,y,2.4,2.2,'fff4e0') for x in (3.5,14.5) for y in (3,7)])); spr('i_heart',12,11,lambda d:(d.ell(3.7,4,2.9,2.9,'ff4a78'),d.ell(8.3,4,2.9,2.9,'ff4a78'),d.poly([(1.2,5.2),(10.8,5.2),(6,10.4)],'ff4a78'),d.ell(3.6,3.4,1,1,'ffd0dc')))
spr('i_mag',16,16,lambda d:(d.ell(8,8,7,7,'e0303a'),d.rect(1,8,14,8,(0,0,0,0)),d.rect(1,8,4.6,6,'e0303a'),d.rect(10.4,8,4.6,6,'e0303a'),d.rect(1,12,4.6,3,'e8e8f0'),d.rect(10.4,12,4.6,3,'e8e8f0')))
def street(W,HH):
    im=Image.new('RGBA',(W,HH),(0,0,0,0)); d=ImageDraw.Draw(im); r=random.Random(6); x=0; cols=['f0a860','7ac0c8','f08aa0','f4e09a','9ad09a','c8a0e0','f4f0e4','e87a5a']; names=['PADARIA','AÇOUGUE','BAR DO ZÉ','PASTÉIS','LOTÉRICA','BAZAR','PET SHOP','SALÃO']; f=ImageFont.truetype(F+'tahomabd.ttf',9); i=0
    while x<W:
        w=64; h=[74,88,70,94,78,84,72,90][i%8]; c=hx(cols[i%8]); y=HH-h; d.rectangle([x,y,x+w-1,HH],fill=c); d.rectangle([x,y,x+w-1,y+4],fill=mix(c,hx('ffffff'),.5)); d.line([(x+w-1,y),(x+w-1,HH)],fill=mix(c,hx('301838'),.4)); d.rectangle([x,HH-14,x+w-1,HH],fill=mix(c,hx('301838'),.35))
        if h>80:
            for wx in (x+9,x+37): d.rectangle([wx,y+10,wx+17,y+26],fill=hx('f8f4ea')); d.rectangle([wx+2,y+12,wx+15,y+26],fill=hx('4a6a88')); d.line([(wx+8,y+12),(wx+8,y+26)],fill=hx('f8f4ea'))
        yb=HH-50; d.rectangle([x+3,yb,x+w-5,yb+12],fill=mix(c,hx('200c28'),.7)); d.text((x+w/2-1,yb+6),names[i%8],font=f,fill=hx('ffe8a0'),anchor='mm')
        if i%3==1:
            d.rectangle([x+8,HH-36,x+w-12,HH],fill=hx('8a94a0')); [d.line([(x+8,yy),(x+w-12,yy)],fill=hx('6a7480')) for yy in range(HH-34,HH,3)]
        else: d.rectangle([x+8,HH-34,x+34,HH-8],fill=hx('ffeec0')); d.rectangle([x+10,HH-32,x+32,HH-10],fill=hx('5a7a90')); d.rectangle([x+40,HH-34,x+54,HH],fill=mix(c,hx('200c28'),.55)); [d.polygon([(x+6+k*8,HH-38),(x+14+k*8,HH-38),(x+13+k*8,HH-32),(x+7+k*8,HH-32)],fill=hx('ffffff' if k%2 else 'e0404a')) for k in range(6)]
        x+=w; i+=1
    return im
bg('bg_rua',512,96,street)
def morro(W,HH):
    im=grad(W,HH,['58b8e8','a8dcf0','ffe8c0']); d=ImageDraw.Draw(im); [d.ellipse([x,y,x+w,y+w//3],fill=(255,255,255,255)) for x,y,w in ((30,12,50),(180,20,64),(300,8,44),(420,22,60))]; ridge(im,HH*.55,18,9,'6ab07a',None,2); r=random.Random(1)
    for i in range(210): x=r.randrange(W); y=HH*.55+r.random()*HH*.5; w=r.randrange(6,12); c=r.choice(['d87a4a','e8b070','c86a50','7ab0c0','f0d0a0','e89aa8']); d.rectangle([x,y,x+w,y+9],fill=hx(c)); d.rectangle([x,y,x+w,y+1],fill=hx('8a8078')); d.rectangle([x+2,y+3,x+4,y+6],fill=hx('3a3a4a')); (w>8 and d.rectangle([x+w-4,y+3,x+w-2,y+6],fill=hx('ffe8a0')))
    return im
bg('bg_morro',512,110,morro)
def calcada(W,HH):
    im=Image.new('RGBA',(W,HH),hx('ece6da')); d=ImageDraw.Draw(im)
    for y in range(HH):
        for k in range(-1,3):
            x=k*32+math.sin(y/HH*math.pi*2)*9+16; d.line([(x,y),(x+13,y)],fill=hx('2c2a34'))
    d.rectangle([0,0,W,2],fill=hx('b8b0a4')); return im
bg('bg_calc',64,28,calcada)
# ------------------------------------------------------------ blocks (12 px tiles)
def tile(c,ic):
    def f(d):
        q=hx(c); d.rect(0,0,12,12,mix(q,hx('140a1c'),.45)); d.rect(0,0,11.4,11.4,mix(q,hx('ffffff'),.45)); d.rect(1,1,10.4,10.4,q); k=mix(q,hx('ffffff'),.75); s=mix(q,hx('140a1c'),.55)
        if ic==0: d.ell(6,6,3.4,3.4,k); d.ell(6,6,1.6,1.6,s)
        elif ic==1: d.rect(3.5,3,5,6,k,1); d.rect(3.5,4.4,5,.9,s)
        elif ic==2: d.poly([(7,2),(3.4,6.6),(5.8,6.6),(4.8,10),(8.6,5.2),(6.2,5.2)],k)
        elif ic==3: [d.rect(6-3.8*abs(math.cos(a))-.9,6-3.8*abs(math.sin(a))-.9,7.6*abs(math.cos(a))+1.8,7.6*abs(math.sin(a))+1.8,k) for a in (0,math.pi/2)]; d.ell(6,6,3,3,k); d.ell(6,6,1.3,1.3,s)
        elif ic==4: d.poly([(6+3.6*math.cos(i*math.pi/3),6+3.6*math.sin(i*math.pi/3)) for i in range(6)],k); d.ell(6,6,1.5,1.5,s)
        elif ic==5: d.line([(3.4,8.6),(8,4)],k,1.9); d.ell(8.2,3.8,1.9,1.9,k)
        elif ic==6: d.rect(2.6,4,6.8,4.8,k,.6); d.rect(3.4,2.8,1.4,1.4,k); d.rect(7,2.8,1.4,1.4,k)
        else: d.rect(2,2,8,8,s,1)
    return f
for i,c in enumerate(['37b8e8','f0c030','b05ae0','4ac060','e84a4a','4a6ae8','f08a30','6a6478']): spr('b%d'%i,12,12,tile(c,i),None)
# ------------------------------------------------------------ capybara in space
def ship(fl):
    def f(d): 
        d.poly([(12,30),(16,38+fl*4),(20,30)],'ffb030'); d.poly([(14,30),(16,34+fl*3),(18,30)],'fff0a0'); d.poly([(3,28),(9,14),(9,30)],'e04a8a'); d.poly([(29,28),(23,14),(23,30)],'e04a8a'); d.ell(16,18,8.5,14,'e8ecf4'); d.ell(16,24,8,8,'b8c0d4'); d.ell(16,13,6.4,7,'8fe0ff'); d.ell(16,14,4.6,5,'a8703c'); d.rect(12.6,8.5,6.8,5,'c8925a',2); d.ell(13.2,13.4,.9,1.1,'201418'); d.ell(18.8,13.4,.9,1.1,'201418'); d.ell(16,7.6,1.8,1.6,'ff9a2e'); d.rect(4,18,2.4,8,'f0c030',1); d.rect(25.6,18,2.4,8,'f0c030',1)
    return f
spr('ship0',32,42,ship(0)); spr('ship1',32,42,ship(1))
for i in range(2):
    spr('e_pombo%d'%i,24,20,lambda d,i=i:(d.poly([(12,9),(1,2 if i==0 else 15),(3,11)],'9aa4c0'),d.poly([(12,9),(23,2 if i==0 else 15),(21,11)],'9aa4c0'),d.ell(12,10,5.4,6.4,'7a84a8'),d.ell(12,5.4,3.8,3.6,'6a5aa0'),d.ell(10.4,5,1.1,1.3,'ff4040'),d.ell(13.6,5,1.1,1.3,'ff4040'),d.poly([(11,7),(13,7),(12,10)],'f0b030')))
    spr('e_mosq%d'%i,22,22,lambda d,i=i:(d.ell(5 if i else 6,7,5,2.6 if i else 4,'c8e8f0'),d.ell(17 if i else 16,7,5,2.6 if i else 4,'c8e8f0'),d.ell(11,11,2.8,6,'3a3444'),[d.line([(9,y),(13,y)],'f4f4f8',1) for y in (10,13,16)],d.ell(11,5,2.8,2.6,'2a2434'),d.ell(9.8,4.6,.9,.9,'ff5050'),d.ell(12.2,4.6,.9,.9,'ff5050'),d.line([(11,16),(11,21)],'d0d0d8',1)))
    spr('e_cox%d'%i,26,22,lambda d,i=i:(d.poly([(8,10),(13,1),(18,10)],'d88a30'),d.ell(13,10,6,5,'e8a048'),d.ell(11,9,1,1.3,'201418'),d.ell(15,9,1,1.3,'201418'),d.ell(13,15,12,4,'8a9ab8'),d.ell(13,14,12,3,'b8c4dc'),[d.ell(4+k*4.5,15.4,1.2,1.2,'ffe060' if (k+i)%2 else 'ff5060') for k in range(5)]))
    spr('boss%d'%i,96,72,lambda d,i=i:(d.ell(20,22,20,9 if i else 13,'c8e8f0'),d.ell(76,22,20,9 if i else 13,'c8e8f0'),d.ell(48,40,17,24,'3a3050'),[d.rect(33+abs(k-2)*1.2,28+k*7,30-abs(k-2)*2.4,2.6,'f4f4f8',1) for k in range(5)],d.ell(48,15,14,12,'2c2440'),d.ell(41,13,4.6,5.4,'ff4050'),d.ell(55,13,4.6,5.4,'ff4050'),d.ell(40,11.6,1.5,1.8,'ffffff'),d.ell(54,11.6,1.5,1.8,'ffffff'),d.line([(48,24),(48,34)],'e8e8f0',2.4),[d.line([(48+s*15,34+k*8),(48+s*30,42+k*9),(48+s*34,54+k*7)],'2c2440',2.4) for s in (-1,1) for k in range(2)],d.poly([(34,6),(48,-3),(62,6),(58,8),(48,3),(38,8)],'f0c030')))
for i in range(5): spr('boom%d'%i,28,28,lambda d,i=i:[d.ell(14+math.cos(a)*i*2.2,14+math.sin(a)*i*2.2,max(.8,5.5-i*1.0),max(.8,5.5-i*1.0),['fff8c0','ffd040','ff8030','e04030','6a3040'][min(4,i+(k%2))]) for k,a in enumerate([j*math.pi/4 for j in range(8)])],None)
for n,c,t in (('u_p','e84a4a','P'),('u_s','3a9ae8','E'),('u_b','8a5ae0','B'),('u_1','4ac060','♥')): spr(n,16,16,lambda d,c=c,t=t:(d.ell(8,8,7,7,c),d.ell(8,8,5.2,5.2,mix(hx(c),hx('ffffff'),.25)),d.text(8,8,t,9,'ffffff','seguisym.ttf' if t=='♥' else 'ariblk.ttf')))
# ------------------------------------------------------------ bumper cars (top view, nose to the right)
for i,c in enumerate(['ff6fae','3a9ae8','4ac060','f0a030','a05ae0','e84a4a']): spr('bump%d'%i,34,24,lambda d,c=c:(d.rect(1,2,32,20,'2a2434',7),d.rect(3,4,28,16,c,6),d.rect(4,5,24,3,mix(hx(c),hx('ffffff'),.5),1.5),d.rect(9,7,11,10,'3a3048',3),d.ell(14,12,4,4,'f0c8a0'),d.ell(13,12,4,4.2,mix(hx(c),hx('301020'),.5)),d.rect(20,8,2,8,'d0d8e8',1),d.ell(28,8,1.7,1.7,'fff4c0'),d.ell(28,16,1.7,1.7,'fff4c0'),d.rect(5,11,4,2,'f0e060')))
# ------------------------------------------------------------ dance arrows
def arr(rot,c,c2):
    def f(d): p=[(16,2),(29,15),(22,15),(22,29),(10,29),(10,15),(3,15)]; q=[(16,6),(24.6,13),(19.6,13),(19.6,26.6),(12.4,26.6),(12.4,13),(7.4,13)]; R=lambda p:[(16+(x-16)*math.cos(rot)-(y-16)*math.sin(rot),16+(x-16)*math.sin(rot)+(y-16)*math.cos(rot)) for x,y in p]; d.poly(R(p),c); d.poly(R(q),c2); 
    return f
for i,r in enumerate((-math.pi/2,math.pi,0,math.pi/2)):
    c=['ff5a9a','4ab8ff','5ae08a','ffc83a'][i]; spr('ar%d'%i,32,32,arr(r,c,mix(hx(c),hx('ffffff'),.45))); spr('rc%d'%i,32,32,arr(r,'8a80a8','3a3058')); spr('rl%d'%i,32,32,arr(r,'ffffff',c))
# ------------------------------------------------------------ misc
spr('coin',14,14,lambda d:(d.ell(7,7,6,6,'d89a20'),d.ell(7,7,4.6,4.6,'ffd84a'),d.rect(6,4,2,6,'d89a20'))); spr('ticket',22,14,lambda d:(d.rect(1,2,20,10,'f07ab0',1.5),d.rect(3,4,16,6,'ffe0ee'),d.text(11,7,'♥',7,'e04a8a','seguisym.ttf'))); spr('trophy',18,20,lambda d:(d.ell(9,6,6,6,'ffd04a'),d.rect(3,1,12,5,'ffd04a'),d.ell(2.6,5,2,3,'d89a20'),d.ell(15.4,5,2,3,'d89a20'),d.rect(7.6,11,2.8,4,'d89a20'),d.rect(4,15,10,3.4,'8a5a30',1)))
for fn in sorted(os.listdir(FACES)):
    im=Image.open(os.path.join(FACES,fn)).convert('RGBA'); bb=im.getchannel('A').point(lambda v:255 if v>40 else 0).getbbox(); im=im.crop((bb[0],bb[1],bb[2],bb[1]+int((bb[2]-bb[0])*1.02)))
    for s,t in ((64,''),(36,'_s')):
        q=im.resize((s,s),Image.LANCZOS); a=np.asarray(q).copy(); on=a[...,3]>120; a[...,:3]=np.clip(np.round(a[...,:3]/20.)*20,0,255); a[...,3]=on*255; SPR['f_'+fn[:-4]+t]=Image.fromarray(a,'RGBA')
# ------------------------------------------------------------ fonts
CH=''.join(chr(i) for i in range(32,127))+'ÁÀÂÃÉÊÍÓÔÕÚÇáàâãéêíóôõúçºª•♥★←→↑↓×–'
def fnt(key,file,size,alt='seguisym.ttf'):
    f=ImageFont.truetype(F+file,size); g=ImageFont.truetype(F+alt,size); asc,desc=f.getmetrics(); hh=asc+desc
    for c in CH:
        q=g if c in '♥★←→↑↓' else f; w=max(1,int(round(q.getlength(c)))); im=Image.new('L',(w+4,hh+2),0); d=ImageDraw.Draw(im); d.fontmode='1'; d.text((1,0),c,font=q,fill=255); bb=im.getbbox()
        x1=max(w,(bb[2]-1) if bb else w); o=Image.new('RGBA',(x1+1,hh),(0,0,0,0)); o.paste(Image.new('RGBA',(x1+1,hh),(255,255,255,255)),(0,0),im.crop((1,0,x1+2,hh))); SPR['%s%d'%(key,ord(c))]=o
fnt('a','tahomabd.ttf',11); fnt('b','ariblk.ttf',19); fnt('c','impact.ttf',38)
# ------------------------------------------------------------ pack
def pack():
    W=1024; x=y=rh=0; pos={}
    for n,im in sorted(SPR.items(),key=lambda q:-q[1].height):
        if x+im.width>W: x=0; y+=rh+1; rh=0
        pos[n]=(x,y); rh=max(rh,im.height); x+=im.width+1
    A=Image.new('RGBA',(W,y+rh+1),(0,0,0,0))
    for n,(px,py) in pos.items(): A.paste(SPR[n],(px,py))
    A.save(os.path.join(OUT,'atlas.png')); os.replace(os.path.join(OUT,'atlas.png'),os.path.join(OUT,'atlas.bytes')); open(os.path.join(OUT,'index.txt'),'w').write('\n'.join('%s %d %d %d %d'%(n,p[0],p[1],SPR[n].width,SPR[n].height) for n,p in pos.items())); print('atlas',A.size,len(pos)); return A
if __name__=='__main__':
    os.makedirs(OUT,exist_ok=True); A=pack(); b=Image.new('RGBA',A.size,(90,100,130,255)); b.alpha_composite(A); b.resize((A.width*2,A.height*2),Image.NEAREST).convert('RGB').crop((0,0,2048,min(2048,A.height*2))).save(os.path.join(os.environ['TEMP'],'atlas.jpg'),quality=90)
# ------------------------------------------------------------ cabinet art: marquees (1024x256) and side panels (512x1024)
def cabart():
    G=[('rodovia','RODOVIA 86','3a1a6a','ff5a7a','ffd84a',[('p86_2',4.1)],[('s_palm',4.2)]),('pastel','PASTEL RUN','ff8a2a','ffd04a','ffffff',[('dog1',5.4)],[('i_pastel',7),('i_cox',7)]),('pecas','ENCAIXA PEÇAS','1a2a7a','40b8ff','ffffff',[('b0',7),('b4',7)],[('b1',7),('b2',7)]),('capivara','CAPIVARA ESPACIAL','0e0a2e','6a3ac0','7af0ff',[('ship0',5)],[('e_cox0',6),('e_pombo0',6)]),('passinho','PASSINHO DO FREIO DE MÃO','6a1a7a','ff5fc0','ffffff',[('ar0',4.5),('ar1',4.5)],[('ar2',4.5),('ar3',4.5)]),('batebate','BATE-BATE BRASIL','0a5a3a','f0c030','ffffff',[('bump0',6)],[('bump1',6)]),('garra','GARRA DA SORTE','ff5f9f','ffc0dc','ffffff',[('i_heart',9)],[('i_heart',9)]),('pinball','PINBALL CARAMELO','2a1060','ff8a2a','ffe08a',[('dogj',5.4)],[('i_bone',7)])]
    for id,t,c0,c1,tc,L,R in G:
        W,HH=1024,256; S=2; im=Image.new('RGBA',(W*S,HH*S),hx(c0)); d=ImageDraw.Draw(im); cx,cy=W*S/2,HH*S*.62
        for i in range(24): a=i*math.pi/12; d.polygon([(cx,cy),(cx+math.cos(a)*3000,cy+math.sin(a)*3000),(cx+math.cos(a+.13)*3000,cy+math.sin(a+.13)*3000)],fill=mix(hx(c0),hx(c1),.55))
        g=Image.new('RGBA',im.size,hx(c1)); m=Image.new('L',im.size,0); ImageDraw.Draw(m).ellipse([cx-900,cy-330,cx+900,cy+330],fill=150); im.paste(g,(0,0),m.filter(ImageFilter.GaussianBlur(120)))
        def put(n,k,x,y,rot=0): q=HI[n].hi(k*S).rotate(rot,Image.BICUBIC,True); sh=Image.new('RGBA',q.size,(20,8,30,255)); sh.putalpha(q.getchannel('A')); [im.alpha_composite(sh,(int(x-q.width/2+dx),int(y-q.height/2+dy))) for dx in (-7,0,7) for dy in (-7,0,7)]; im.alpha_composite(sh,(int(x-q.width/2+14),int(y-q.height/2+16))); im.alpha_composite(q,(int(x-q.width/2),int(y-q.height/2)))
        big=len(t)<=14; tw=W*S-(900 if len(L)==1 else 960); two=len(t)>18; lines=t.split(' DO ') if two else [t]; lines=[lines[0],'DO '+lines[1]] if two else lines; sz=230
        while max(ImageFont.truetype(F+'ariblk.ttf',sz).getlength(l) for l in lines)>tw or sz*len(lines)*1.05>HH*S*.86: sz-=4
        f=ImageFont.truetype(F+'ariblk.ttf',sz); d=ImageDraw.Draw(im)
        for i,l in enumerate(lines):
            y=HH*S/2+(i-(len(lines)-1)/2)*sz*1.02; d.text((cx+10,y+12),l,font=f,fill=(16,6,26,255),anchor='mm',stroke_width=22,stroke_fill=(16,6,26,255)); d.text((cx,y),l,font=f,fill=hx(tc),anchor='mm',stroke_width=14,stroke_fill=hx('24102e')); d.text((cx,y),l,font=f,fill=hx(tc),anchor='mm',stroke_width=5,stroke_fill=mix(hx(c1),hx('ffffff'),.3))
        for q,s in ((L,-1),(R,1)):
            for i,(n,k) in enumerate(q): put(n,k,cx+s*(W*S/2-185)-(i*110 if s>0 else -i*110),HH*S/2+(i*2-1)*(60 if len(q)>1 else 0),s*6)
        d=ImageDraw.Draw(im); d.rectangle([0,0,W*S-1,HH*S-1],outline=hx(tc),width=14); im.resize((W,HH),Image.LANCZOS).convert('RGB').save(os.path.join(OUT,'mq_%s.png'%id))
        if id in('garra','passinho','pinball'): continue
        W,HH=512,1024; im=Image.new('RGBA',(W*S,HH*S),hx(c0)); d=ImageDraw.Draw(im)
        for i in range(9): k=i*150; d.polygon([(0,HH*S-k),(W*S,HH*S-k-700),(W*S,HH*S-k-700+(80 if i%2 else 34)),(0,HH*S-k+(80 if i%2 else 34))],fill=mix(hx(c0),hx(c1),.35+.07*i))
        r=random.Random(5); [d.ellipse([x-q,y-q,x+q,y+q],fill=mix(hx(c0),hx(c1),.75)) for x,y,q in [(r.randrange(W*S),r.randrange(HH*S),r.randrange(6,26)) for _ in range(40)]]
        put(L[0][0],L[0][1]*(2.3 if id not in('pecas',) else 3.4),W*S*.5,HH*S*.60,-8); [put(n,k*(1.0+.2*i),W*S*(.27+.46*i),HH*S*(.80+.05*i),i*18-9) for i,(n,k) in enumerate(R)]
        if id=='pecas': [put('b%d'%i,9,W*S*(.2+.2*(i%4)),HH*S*(.75+.09*(i//4)),i*13) for i in range(7)]
        f=ImageFont.truetype(F+'ariblk.ttf',120); q=Image.new('RGBA',(1900,300),(0,0,0,0)); ImageDraw.Draw(q).text((950,150),t,font=f,fill=hx(tc),anchor='mm',stroke_width=14,stroke_fill=hx('24102e')); k=min(1,1000/f.getlength(t)); q=q.resize((int(1900*k*1.25),int(300*k*1.25)),Image.LANCZOS).rotate(34,Image.BICUBIC,True); im.alpha_composite(q,(int(W*S/2-q.width/2),int(HH*S*.30-q.height/2))) if q.width<=W*S*2 and W*S/2-q.width/2>=0 else im.paste(q,(int(W*S/2-q.width/2),int(HH*S*.30-q.height/2)),q)
        im.resize((W,HH),Image.LANCZOS).convert('RGB').save(os.path.join(OUT,'sd_%s.png'%id))
if __name__=='__main__':
    cabart(); fs=sorted(f for f in os.listdir(OUT) if f.startswith('mq_') and f.endswith('png')); S=Image.new('RGB',(1536,900)); [S.paste(Image.open(os.path.join(OUT,f)).resize((512,128)),(i%3*512,i//3*132)) for i,f in enumerate(fs)]; [S.paste(Image.open(os.path.join(OUT,f)).resize((250,500)),(i*256,400)) for i,f in enumerate(sorted(f for f in os.listdir(OUT) if f.startswith('sd_') and f.endswith('png')))]; S.save(os.path.join(os.environ['TEMP'],'cabart.jpg'),quality=88)
def carpet2():
    N=1024; S=2; im=Image.new('RGB',(N*S,N*S),hx('140c26')[:3]); r=random.Random(12); cs=['ff4f9a','35c8f0','f2c531','7a4ae8','3fd08a']
    def wrap(f):
        for ox in (-N*S,0,N*S):
            for oy in (-N*S,0,N*S): f(ox,oy)
    d=ImageDraw.Draw(im)
    for i in range(46):
        x,y=r.randrange(N*S),r.randrange(N*S); c=mix(hx(r.choice(cs)),hx('140c26'),.18)[:3]; k=r.randrange(5); a=r.random()*6.28; q=r.randrange(50,120)
        if k==0: wrap(lambda ox,oy:d.line([(x+ox+math.cos(a)*t*q*.5+math.cos(a+1.57)*math.sin(t*2.2)*q*.35,y+oy+math.sin(a)*t*q*.5+math.sin(a+1.57)*math.sin(t*2.2)*q*.35) for t in [j*.25 for j in range(24)]],fill=c,width=16,joint='curve'))
        elif k==1: wrap(lambda ox,oy:d.ellipse([x+ox-q*.6,y+oy-q*.6,x+ox+q*.6,y+oy+q*.6],outline=c,width=14))
        elif k==2: wrap(lambda ox,oy:d.line([(x+ox+math.cos(a+j*2.094)*q*.75,y+oy+math.sin(a+j*2.094)*q*.75) for j in (0,1,2,0,1)],fill=c,width=14,joint='curve'))
        elif k==3: wrap(lambda ox,oy:d.polygon([(x+ox+math.cos(a+j*.628)*q*(.75 if j%2==0 else .32),y+oy+math.sin(a+j*.628)*q*(.75 if j%2==0 else .32)) for j in range(10)],fill=c))
        else: wrap(lambda ox,oy:[d.ellipse([x+ox+j%3*34-9,y+oy+j//3*34-9,x+ox+j%3*34+9,y+oy+j//3*34+9],fill=c) for j in range(9)])
    for i in range(300): x,y=r.randrange(N*S),r.randrange(N*S); d.ellipse([x-4,y-4,x+4,y+4],fill=(90,70,130))
    im=im.resize((N,N),Image.LANCZOS); g=np.random.default_rng(1).normal(0,1,(N,N,1)); a=np.asarray(im).astype(float)*(.92+.07*g); Image.fromarray(a.clip(0,255).astype('uint8')).save(os.path.join(OUT,'carpet2.png'))
if __name__=='__main__': carpet2()
