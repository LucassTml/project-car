"""Title logo like a chrome car badge: script 'Oficina', wide 'KAWAII', Japanese line.  python Tools/ui_logo.py <Yellowtail.ttf>"""
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
R='Assets/Resources/'; W,H=1400,640; S=2
f1=ImageFont.truetype(sys.argv[1],360*S); f2=ImageFont.truetype(R+'Fonts/BarlowCondensed-Bold.ttf',104*S); f3=ImageFont.truetype(R+'Fonts/MPLUSRounded1c-Bold.ttf',34*S)
def layer(): return Image.new('L',(W*S,H*S),0)
a=layer(); d=ImageDraw.Draw(a); d.text((70*S,-6*S),'Oficina',font=f1,fill=255); a=a.rotate(4,center=(W*S/2,H*S/2),resample=Image.BICUBIC)
bb=a.getbbox()
b=layer(); d=ImageDraw.Draw(b); x=430*S
for ch in 'KAWAII': d.text((x,408*S),ch,font=f2,fill=255); x+=d.textlength(ch,font=f2)+26*S
j=layer(); d=ImageDraw.Draw(j); d.text((432*S,530*S),'かわいい整備工場  ·  desde 1961',font=f3,fill=255)
ln=layer(); d=ImageDraw.Draw(ln); d.rectangle((110*S,462*S,400*S,467*S),fill=255); d.rectangle((110*S,478*S,400*S,480*S),fill=255); d.rectangle((x+14*S,462*S,1290*S,467*S),fill=255); d.rectangle((x+14*S,478*S,1290*S,480*S),fill=255)
im=Image.new('RGBA',(W*S,H*S),(0,0,0,0))
def put(mask,col): im.alpha_composite(Image.merge('RGBA',[Image.new('L',mask.size,c) for c in col]+[mask]))
sh=ImageChops.lighter(ImageChops.lighter(a,b),ln); put(sh.filter(ImageFilter.GaussianBlur(16*S)).point(lambda v:int(v*.75)),(12,6,16))
# badge depth
for i in range(9*S,0,-1): put(ImageChops.offset(a,i,i),(150,32,84) if i>2*S else (96,14,52))
# chrome: vertical gradient with a dark horizon
g=Image.new('RGB',(1,H*S)); y0,y1=bb[1],bb[3]
def mix(p,q,t): return tuple(int(p[k]+(q[k]-p[k])*t) for k in range(3))
for y in range(H*S):
    t=min(1,max(0,(y-y0)/(y1-y0))); g.putpixel((0,y), mix((255,255,255),(255,214,230),t/.5) if t<.5 else mix((255,150,192),(255,240,246),(t-.5)/.5))
ch=g.resize((W*S,H*S)).convert('RGBA'); ch.putalpha(a); im.alpha_composite(ch)
put(b,(246,241,231)); put(ln,(255,111,168)); put(j,(200,190,205))
im=im.resize((W,H),Image.LANCZOS); im.crop((40,20,1360,600)).save(R+'Pic/logo.png')
