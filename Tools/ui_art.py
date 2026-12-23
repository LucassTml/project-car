"""Draws the interface artwork into Assets/Resources/Pic (run once: python -X utf8 Tools/ui_art.py [preview.png])."""
import os,sys,math,random
import numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageFont,ImageChops
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); P=os.path.join(R,'Assets/Resources/Pic'); F=os.path.join(R,'Assets/Resources/Fonts'); os.makedirs(P,exist_ok=True); random.seed(4); rng=np.random.default_rng(4)
S=4
def hx(h,a=255): return (int(h[0:2],16),int(h[2:4],16),int(h[4:6],16),a)
def grad(w,h,c0,c1,ang=0):
    y=np.linspace(0,1,h)[:,None]*math.cos(ang)+np.linspace(0,1,w)[None,:]*math.sin(ang); y=(y-y.min())/(y.max()-y.min()); a=np.array(c0,float)[None,None]*(1-y[...,None])+np.array(c1,float)[None,None]*y[...,None]; return Image.fromarray(a.astype('uint8'),'RGBA')
def rr(w,h,r,box=None): m=Image.new('L',(w,h),0); ImageDraw.Draw(m).rounded_rectangle(box or (0,0,w-1,h-1),r,fill=255); return m
def put(im,layer,mask): t=layer.copy(); t.putalpha(ImageChops.multiply(t.getchannel('A'),mask)); return Image.alpha_composite(im,t)
def down(im,s=S): return im.resize((im.width//s,im.height//s),Image.LANCZOS)
def bleed(im):
    # keep colour under transparent pixels so edges do not go dark
    a=np.array(im).astype(float); al=a[...,3:]/255; b=Image.fromarray((np.concatenate([a[...,:3]*al,a[...,3:]],2)).astype('uint8'),'RGBA').filter(ImageFilter.GaussianBlur(6)); b=np.array(b).astype(float); c=b[...,:3]/np.maximum(b[...,3:]/255,.02); out=np.where(al>.01,a[...,:3],np.clip(c,0,255)); return Image.fromarray(np.concatenate([out,a[...,3:]],2).astype('uint8'),'RGBA')
def save(n,im): bleed(im).save(os.path.join(P,n+'.png'))
def nine(n,size,r,c0,c1,edge=None,ew=2,shadow=0,inner=None,gloss=0,pad=0,off=0):
    """rounded 9-slice with shadow padding"""
    w=size*S; im=Image.new('RGBA',(w,w),(0,0,0,0)); p=pad*S; box=(p,p,w-1-p,w-1-p)
    if shadow: m=rr(w,w,r*S,(p,p+off*S,w-1-p,w-1-p+off*S)).filter(ImageFilter.GaussianBlur(pad*S*.42)); im=put(im,Image.new('RGBA',(w,w),(20,5,25,shadow)),m.point(lambda v:v*shadow//255)); 
    m=rr(w,w,r*S,box)
    if edge: im=put(im,Image.new('RGBA',(w,w),edge),m); e=ew*S; m=rr(w,w,(r-ew)*S,(p+e,p+e,w-1-p-e,w-1-p-e))
    im=put(im,grad(w,w,c0,c1),m)
    if inner: e=(ew+5)*S; k=Image.new('L',(w,w),0); ImageDraw.Draw(k).rounded_rectangle((p+e,p+e,w-1-p-e,w-1-p-e),(r-ew-5)*S,outline=255,width=int(1.5*S)); im=put(im,Image.new('RGBA',(w,w),inner),k.point(lambda v:v*inner[3]//255))
    if gloss: k=rr(w,w,(r-ew-2)*S,(p+(ew+2)*S,p+(ew+1)*S,w-1-p-(ew+2)*S,w//2)); g=np.array(k).astype(float)*np.linspace(1,0,w)[:,None]**.6*gloss/255; im=put(im,Image.new('RGBA',(w,w),(255,255,255,255)),Image.fromarray(g.astype('uint8')))
    save(n,down(im))
W=(255,255,255,255)
nine('panel',160,34,hx('33213f',248),hx('1c1228',250),hx('ff8fc0'),2.5,150,hx('ffffff',26),0,24,8)
nine('panel_soft',120,26,hx('2a1b36',225),hx('1a1124',225),hx('ffffff',36),1.5,90,None,0,16,5)
nine('panel_cream',160,34,hx('fffaf0'),hx('fbe8dc'),hx('ffffff'),4,120,hx('f39ac0',150),0,24,8)
nine('btn',112,30,hx('5a3f72'),hx('412c56'),hx('8d6aa8'),2,110,None,34,16,5)
nine('btn_h',112,30,hx('7d5699'),hx('5b3c77'),hx('ffb3d4'),2.5,130,None,48,16,6)
nine('btn_a',112,30,hx('3a2650'),hx('4d3566'),hx('ff8fc0'),2.5,50,None,0,16,2)
nine('pink',112,30,hx('ff8dbf'),hx('e2478f'),hx('ffd6e8'),2,130,None,90,16,5)
nine('pink_h',112,30,hx('ffabd1'),hx('f0619f'),hx('ffffff'),3,150,None,110,16,7)
nine('chip',64,20,hx('ffffff',235),hx('ffffff',235))
nine('slot',120,24,hx('120b1a',190),hx('1d1328',190),hx('ffffff',28),1.5)
nine('slot_h',120,24,hx('40294f',235),hx('35213f',235),hx('ff8fc0'),2.5)
nine('field',80,18,hx('fffdf8'),hx('f7ecdf'),hx('d9b9a4'),2)
nine('glow',160,60,hx('ff7fb5',0),hx('ff7fb5',0),None,0,200,None,0,40,0)
# round knob / dot / toggle
im=Image.new('RGBA',(64*S,64*S),(0,0,0,0)); d=ImageDraw.Draw(im); d.ellipse((6*S,8*S,58*S,60*S),fill=(20,5,25,110)); im=im.filter(ImageFilter.GaussianBlur(3*S)); d=ImageDraw.Draw(im); d.ellipse((8*S,6*S,56*S,54*S),fill=W); d.ellipse((13*S,11*S,51*S,49*S),fill=hx('ff7fb5')); d.ellipse((20*S,15*S,38*S,27*S),fill=(255,255,255,120)); save('knob',down(im))
im=Image.new('RGBA',(128*S,128*S),(0,0,0,0)); ImageDraw.Draw(im).ellipse((2*S,2*S,126*S,126*S),fill=W); save('dot',down(im))
g=np.linspace(-1,1,256); xx,yy=np.meshgrid(g,g); a=np.clip(1-np.sqrt(xx**2+yy**2),0,1)**1.6*255; Image.fromarray(np.dstack([np.full((256,256,3),255.),a]).astype('uint8'),'RGBA').save(os.path.join(P,'soft.png'))
a=np.repeat(np.linspace(255,0,256)[None,:]**1.0,8,0); Image.fromarray(np.dstack([np.full((8,256,3),255.),a]).astype('uint8'),'RGBA').save(os.path.join(P,'fade.png'))
# petals, heart, star
def shape(n,sz,fn): im=Image.new('RGBA',(sz*S,sz*S),(0,0,0,0)); fn(ImageDraw.Draw(im),sz*S); save(n,down(im))
def heart(d,w,c=W,k=.88): 
    pts=[(16*math.sin(t)**3,-(13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t))) for t in np.linspace(0,2*math.pi,120)]; d.polygon([(w/2+x/17*w/2*k,w*.47+y/17*w/2*k) for x,y in pts],fill=c)
shape('heart',96,heart)
def star(d,w): d.polygon([(w/2+math.sin(i*math.pi/5)*(w*.47 if i%2==0 else w*.22),w/2-math.cos(i*math.pi/5)*(w*.47 if i%2==0 else w*.22)) for i in range(10)],fill=W)
shape('star',96,star)
def petal(d,w): 
    pts=[(math.sin(t)*(.32+.1*math.cos(t)),-math.cos(t)*.46+(.07 if abs(t)<.12 else 0)) for t in np.linspace(-math.pi,math.pi,80)]; d.polygon([(w/2+x*w,w/2+y*w) for x,y in pts],fill=W)
shape('petal',64,petal)
# diagonal soft stripes + dots pattern (tileable)
im=Image.new('RGBA',(256,256),(255,255,255,0)); d=ImageDraw.Draw(im)
for y in range(8):
    for x in range(8): r=5.5; cx=x*32+(16 if y%2 else 0)+8; cy=y*32+16; d.ellipse((cx-r,cy-r,cx+r,cy+r),fill=(255,255,255,255))
im.save(os.path.join(P,'dots.png'))
# paper, leather, tape, polaroid, coffee ring
def noise(h,w,sc,o=4):
    a=np.zeros((h,w))
    for k in range(o): n=max(2,int(w/sc*2**k)); m=max(2,int(h/sc*2**k)); t=Image.fromarray((rng.random((m,n))*255).astype('uint8')).resize((w,h),Image.BICUBIC); a+=np.array(t)/255*.5**k
    return (a-a.min())/(a.max()-a.min())
H,Wd=1024,820
for side in ('L','R'):
    n=noise(H,Wd,260); f=noise(H,Wd,10,2); b=np.array([250,240,218.])[None,None]*(1-.05*n[...,None])*(1-.035*f[...,None]); u=np.linspace(0,1,Wd)[None,:]; v=np.linspace(0,1,H)[:,None]; sp=(1-u if side=='L' else u); dark=1-.33*np.exp(-sp*22)-.05*np.exp(-sp*5); edge=np.minimum(np.minimum(v,1-v)*14,(u if side=='L' else 1-u)*16).clip(0,1); dark=dark*(.86+.14*edge); b=b*dark[...,None]; b[...,2]*=(.93+.07*edge)
    im=Image.fromarray(b.clip(0,255).astype('uint8')).convert('RGBA'); im.putalpha(rr(Wd,H,16)); im.save(os.path.join(P,'paper'+side+'.png'))
n=noise(512,512,14,3); m=noise(512,512,200); b=np.array([122,44,58.])[None,None]*(.8+.3*n[...,None])*(.85+.25*m[...,None]); Image.fromarray(b.clip(0,255).astype('uint8')).convert('RGBA').save(os.path.join(P,'leather.png'))
im=Image.new('RGBA',(200*2,60*2),(0,0,0,0)); d=ImageDraw.Draw(im); pts=[(4+(i%2)*8,i*8) for i in range(16)]+[(396-(i%2)*8,i*8) for i in range(15,-1,-1)]; d.polygon(pts,fill=(255,170,200,170)); 
for i in range(-4,24): d.line((i*20,120,i*20+60,0),fill=(255,255,255,70),width=7)
k=Image.new('L',im.size,0); ImageDraw.Draw(k).polygon(pts,fill=190); im.putalpha(k); im.resize((200,60),Image.LANCZOS).save(os.path.join(P,'tape.png'))
nine('polaroid',160,5,hx('fffefa'),hx('f4efe6'),None,0,120,None,0,14,5)
im=Image.new('RGBA',(400*2,400*2),(0,0,0,0)); d=ImageDraw.Draw(im)
for i in range(60): t=i/60*2*math.pi; r=300+6*math.sin(t*3); d.arc((400-r,400-r,400+r,400+r),i*6,i*6+7,fill=(120,70,30,int(70+50*math.sin(t*2+1))),width=int(10+7*math.sin(t*5)))
im.filter(ImageFilter.GaussianBlur(1.6)).resize((400,400),Image.LANCZOS).save(os.path.join(P,'coffee.png'))
# ---- logo
LF=os.path.join(F,'LilitaOne-Regular.ttf')
def word(txt,size,c0,c1,outl,white,arc=0):
    f=ImageFont.truetype(LF,size); w=int(f.getlength(txt))+260; h=int(size*1.7); tot=Image.new('RGBA',(w,h),(0,0,0,0)); mk=Image.new('L',(w,h),0); x=130
    for i,ch in enumerate(txt):
        cw=f.getlength(ch); t=(x+cw/2)/w*2-1; g=Image.new('L',(int(cw+80),h),0); ImageDraw.Draw(g).text((40,h*.16+arc*t*t),ch,font=f,fill=255); g=g.rotate(-t*arc*.12+(3 if i%2 else -3),Image.BICUBIC,center=(cw/2+40,h/2)); mk.paste(ImageChops.lighter(mk.crop((int(x-40),0,int(x-40)+g.width,h)),g),(int(x-40),0)); x+=cw
    def fat(m,r): return m.filter(ImageFilter.GaussianBlur(r*.55)).point(lambda v:255 if v>14 else int(v*255/14))
    o2=fat(mk,white); o1=fat(mk,outl); sh=ImageChops.offset(o2,0,14).filter(ImageFilter.GaussianBlur(12)); tot=put(tot,Image.new('RGBA',(w,h),(50,8,50,255)),sh.point(lambda v:v*150//255)); tot=put(tot,Image.new('RGBA',(w,h),W),o2); tot=put(tot,Image.new('RGBA',(w,h),hx('6b1f5c')),o1); d3=ImageChops.offset(mk,0,9); tot=put(tot,Image.new('RGBA',(w,h),hx('a02a74')),ImageChops.lighter(d3,ImageChops.offset(mk,0,5)))
    tot=put(tot,grad(w,h,c0,c1),mk); y=np.linspace(0,1,h)[:,None]; gl=(np.array(mk)*((y<.44)&(y>.1))*.33*(1-np.abs(y-.3)*2)).clip(0,255); sm=Image.fromarray(gl.astype('uint8')).filter(ImageFilter.GaussianBlur(3)); sm=ImageChops.multiply(sm,mk.filter(ImageFilter.MinFilter(7))); return put(tot,Image.new('RGBA',(w,h),W),sm)
a=word('OFICINA',330,hx('fff27a'),hx('ff9a3d'),20,44,26); b=word('KAWAII',400,hx('ffc4e0'),hx('ff4f9e'),22,48,-20)
L=Image.new('RGBA',(2000,1130),(0,0,0,0)); L.alpha_composite(a,((2000-a.width)//2-60,20)); L.alpha_composite(b,((2000-b.width)//2+50,370))
# wrench + heart sticker behind and little gear
def sticker(sz,fn,ang):
    im=Image.new('RGBA',(sz,sz),(0,0,0,0)); fn(ImageDraw.Draw(im),sz); im=im.rotate(ang,Image.BICUBIC,expand=True); m=im.getchannel('A'); o=m.filter(ImageFilter.GaussianBlur(13)).point(lambda v:255 if v>16 else v*15); return Image.alpha_composite(put(Image.new('RGBA',im.size,(0,0,0,0)),Image.new('RGBA',im.size,W),o),im)
def wr(d,s):
    c=hx('8fe3ff'); e=hx('2f6f9c'); d.rounded_rectangle((s*.42,s*.25,s*.58,s*.8),s*.05,fill=c,outline=e,width=9)
    for cy in (.2,.82): d.ellipse((s*.33,s*(cy-.13),s*.67,s*(cy+.13)),fill=c,outline=e,width=9)
    d.rounded_rectangle((s*.44,s*.0,s*.56,s*.2),6,fill=(0,0,0,0)); d.ellipse((s*.43,s*.76,s*.57,s*.88),fill=(0,0,0,0)); d.rounded_rectangle((s*.437,s*.26,s*.563,s*.76),s*.03,fill=c)
w=sticker(520,wr,38); base=Image.new('RGBA',L.size,(0,0,0,0)); base.alpha_composite(w,(1380,10)); h=sticker(300,lambda d,s:heart(d,s,hx('ff5fa8')),-14); base.alpha_composite(h,(1650,640)); st=sticker(220,lambda d,s:(star(d,s)),12); base.alpha_composite(st,(60,470)); L=Image.alpha_composite(base,L)
L=L.crop(L.getbbox()); L=L.resize((1400,int(L.height*1400/L.width)),Image.LANCZOS); save('logo',L)
if len(sys.argv)>1:
    pv=Image.new('RGBA',(1700,1500),hx('52709a')); pv.alpha_composite(L,(20,20)); x=20
    for n in ('panel','panel_soft','panel_cream','btn','btn_h','pink','pink_h','slot','slot_h','field','polaroid','knob','heart','star','petal','tape'): i=Image.open(os.path.join(P,n+'.png')); pv.alpha_composite(i,(x%1640,900+(x//1640)*180)); x+=i.width+8
    i=Image.open(os.path.join(P,'paperL.png')).resize((300,380)); pv.alpha_composite(i,(1100,1110)); i=Image.open(os.path.join(P,'paperR.png')).resize((300,380)); pv.alpha_composite(i,(1400,1110)); pv.alpha_composite(Image.open(os.path.join(P,'coffee.png')).resize((180,180)),(900,1250)); pv.convert('RGB').resize((1130,1000),Image.LANCZOS).save(sys.argv[1],quality=88)
