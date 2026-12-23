"""Pieces of the shop PC (early 2000s look, all drawn here) and its wallpaper.  python Tools/ui_xp.py"""
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
O='Assets/Resources/Pic/xp_'; S=4
def c(h): return np.array([int(h[i:i+2],16) for i in (0,2,4)],float)
def grad(h,stops):
    y=np.linspace(0,1,h); p=[s[0] for s in stops]; k=np.array([c(s[1]) for s in stops]); return np.stack([np.interp(y,p,k[:,i]) for i in range(3)],1)
def piece(name,stops,r=(4,4),edge=None,n=48,ew=1.2,inner=None):
    g=np.repeat(grad(n*S,stops)[:,None,:],n*S,1).astype('uint8'); im=Image.fromarray(g).convert('RGBA'); m=Image.new('L',(n*S,n*S),0); d=ImageDraw.Draw(m); t,b=r; q=max(t,b)
    d.rounded_rectangle((0,0,n*S-1,n*S-1),q*S,fill=255,corners=(t>0,t>0,b>0,b>0))
    if edge:
        e=Image.new('RGBA',im.size,tuple(int(x) for x in c(edge))+(255,)); k=Image.new('L',im.size,0); w=int(ew*S); ImageDraw.Draw(k).rounded_rectangle((w,w,n*S-1-w,n*S-1-w),max(1,q*S-w),fill=255,corners=(t>0,t>0,b>0,b>0)); im=Image.composite(im,e,k)
        if inner:
            k2=Image.new('L',im.size,0); w2=int((ew+2)*S); ImageDraw.Draw(k2).rounded_rectangle((w2,w2,n*S-1-w2,n*S-1-w2),max(1,q*S-w2),fill=255); rim=Image.new('RGBA',im.size,tuple(int(x) for x in c(inner))+(255,)); im=Image.composite(im,Image.composite(rim,im,k),k2)
    im.putalpha(m); im.resize((n,n),Image.LANCZOS).save(O+name+'.png')
piece('title',[(0,'0a5be0'),(.08,'3a95ff'),(.2,'0f63e6'),(.5,'0353e0'),(.85,'0a66fb'),(1,'0344c4')],(8,0),'0842b8')
piece('title_off',[(0,'7a96df'),(.1,'9db6ef'),(.5,'7f9be0'),(1,'7390d8')],(8,0),'6a83c8')
piece('task',[(0,'3a80f3'),(.08,'5b9bff'),(.2,'2a63d8'),(.8,'235cd6'),(1,'1941a5')],(0,0))
piece('tray',[(0,'22a0f0'),(.1,'5cc4ff'),(.3,'1290e8'),(.85,'0f86de'),(1,'0c62b4')],(0,0))
piece('start',[(0,'5fb35c'),(.12,'8fd48a'),(.35,'3f9a3f'),(.8,'378f37'),(1,'2a6d2a')],(12,12))
piece('start_h',[(0,'6fd06a'),(.12,'a8eaa2'),(.35,'50b850'),(.8,'46aa46'),(1,'338233')],(12,12))
piece('btn',[(0,'ffffff'),(.5,'f4f3ec'),(1,'dcd8c8')],(4,4),'1f4a80')
piece('btn_h',[(0,'ffffff'),(.5,'f7f5ee'),(1,'e4e0d0')],(4,4),'1f4a80',inner='f9b64c')
piece('btn_a',[(0,'dedbce'),(.5,'e6e3d8'),(1,'f0eee6')],(4,4),'1f4a80')
piece('btn_p',[(0,'ffd9ea'),(.5,'ff9cc6'),(1,'f07fb0')],(4,4),'8a2f5c')
piece('btn_ph',[(0,'ffe6f1'),(.5,'ffb0d2'),(1,'f78fbd')],(4,4),'8a2f5c',inner='fff1b0')
piece('taskbtn',[(0,'4c90ff'),(.1,'7fb4ff'),(.3,'3c81f3'),(1,'3372e0')],(3,3))
piece('taskbtn_a',[(0,'1a3f9c'),(.2,'1e4cb4'),(1,'2356c4')],(3,3))
piece('close',[(0,'f0a080'),(.2,'e8603c'),(.6,'d8401c'),(1,'b03010')],(4,4),'ffffff')
piece('tab',[(0,'ffffff'),(1,'fcfcfe')],(3,0),'919b9c')
piece('field',[(0,'ffffff'),(1,'ffffff')],(0,0),'7f9db9')
piece('group',[(0,'ece9d8'),(1,'ece9d8')],(5,5),'c6c2ae')
piece('card',[(0,'ffffff'),(1,'f7f9fd')],(3,3),'b9c8e4')
piece('card_h',[(0,'fffdf2'),(1,'fff3cf')],(3,3),'f0b040')
# wallpaper: green hill under a big sky, painted with noise, plus three pink trees
W,H=1280,760; rng=np.random.default_rng(5)
def noise(w,h,f,o=5):
    r=np.zeros((h,w)); a=1; t=0
    for i in range(o):
        g=rng.random((int(f*2**i*h/w)+3,int(f*2**i)+3)).astype('float32'); r+=a*np.asarray(Image.fromarray(g).resize((w,h),Image.BICUBIC)); t+=a; a*=.52
    return r/t
y,x=np.mgrid[0:H,0:W]; u=x/W; v=y/H
sky=grad(H,[(0,'2f6fd0'),(.35,'5f9fea'),(.62,'a9d2f7'),(1,'dff0fb')])[:,None,:].repeat(W,1); n=noise(W,H,5,6); cl=np.clip((n-.50)*5.2,0,1)*np.clip(1.15-abs(v-.27)*2.6,0,1); sh=np.clip((np.roll(n,14,0)-.5)*3,0,1)[...,None]; sky=sky*(1-cl[...,None]*.95)+(np.array([255,255,255])*(1-sh*.16))*cl[...,None]*.95
hill=.70+.10*np.sin(u*3.1+.5)-.07*np.sin(u*6.3+1.2); hill2=.80-.13*np.sin(u*2.6-.35)
def grass(a,b,line,s):
    t=np.clip((v-line)/(1-line+1e-6),0,1)[...,None]; q=noise(W,H,s,6)[...,None]; return (c(a)*(1-t)+c(b)*t)*(.80+.42*q)
img=sky; m=np.clip((v-hill)*H/1.6,0,1)[...,None]; img=img*(1-m)+grass('8fbf4a','4f8f2c',hill,26)*m; m=np.clip((v-hill2)*H/1.6,0,1)[...,None]; img=img*(1-m)+grass('7cc23c','2f7d1f',hill2,40)*m
im=Image.fromarray(np.clip(img,0,255).astype('uint8')); d=ImageDraw.Draw(im,'RGBA')
for tx,sc in ((930,1.0),(1040,.72),(1120,.5)):
    ty=int((.80-.13*np.sin(tx/W*2.6-.35))*H)+6; d.line((tx,ty,tx+3*sc,ty-70*sc),fill=(92,62,54,255),width=int(9*sc)); rr=np.random.default_rng(tx)
    for i in range(230):
        a=rr.random()*6.283; q=rr.random()**.6; px=tx+np.cos(a)*q*62*sc; py=ty-92*sc+np.sin(a)*q*40*sc; s=(7+rr.random()*9)*sc; k=.78+.22*(1-(py-(ty-132*sc))/(80*sc))+rr.random()*.08; d.ellipse((px-s,py-s,px+s,py+s),fill=(int(min(255,255*k)),int(168*k),int(206*k),235))
im.filter(ImageFilter.GaussianBlur(.5)).save(O+'wall.jpg',quality=90)
