"""Workshop interface shapes (v13): painted steel plates with screws and worn edges, enamel buttons, a job-card paper. The flat pink set of ui_flat.py stays as k_*.png for the Kawaii look.  python Tools/ui_mec.py"""
from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageFont
import random, math
O='Assets/Resources/Pic/'; S=4; random.seed(7)
def h(c,a=255): return tuple(int(c[i:i+2],16) for i in (0,2,4))+(a,)
def rr(n,pad,r,inset=0,cut=0):
    m=Image.new('L',(n*S,n*S),0); d=ImageDraw.Draw(m); a=(pad+inset)*S; b=(n-pad-inset)*S-1
    if cut: c=cut*S; d.polygon([(a+c,a),(b-c,a),(b,a+c),(b,b-c),(b-c,b),(a+c,b),(a,b-c),(a,a+c)],fill=255)
    else: d.rounded_rectangle((a,a,b,b),max(1,r-inset)*S,fill=255)
    return m
def noise(n,amp,streak=0):
    im=Image.new('L',(n,n)); im.putdata([128+int(random.gauss(0,amp)) for _ in range(n*n)])
    if streak: im=im.resize((max(1,n//streak),n)).resize((n,n),Image.BICUBIC)
    return im.resize((n*S,n*S),Image.BICUBIC)
def fill(im,c,m): im.paste(Image.new('RGBA',im.size,c),(0,0),m); return im
def over(im,c,a,m):
    lay=Image.new('RGBA',im.size,c[:3]+(0,)); lay.putalpha(m.point(lambda v:int(v*a))); return Image.alpha_composite(im,lay)
def screw(im,x,y,r,ang):
    d=ImageDraw.Draw(im); x*=S;y*=S;r*=S; d.ellipse((x-r-S,y-r-S*.4,x+r+S,y+r+S*1.6),fill=(0,0,0,120)); d.ellipse((x-r,y-r,x+r,y+r),fill=(146,142,130,255)); d.ellipse((x-r+S*.6,y-r+S*.6,x+r-S*.9,y+r-S*.9),fill=(186,181,166,255)); q=r*.72
    d.line((x-math.cos(ang)*q,y-math.sin(ang)*q,x+math.cos(ang)*q,y+math.sin(ang)*q),fill=(58,55,48,255),width=int(S*1.1))
def plate(name,n,pad,r,top,bot,edge,alpha=255,shadow=.5,screws=0,cut=0,hi=.22,rim=None,scratch=0,inner=None,streak=0,amp=5):
    im=Image.new('RGBA',(n*S,n*S),(0,0,0,0)); m=rr(n,pad,r,0,cut)
    if shadow: sh=ImageChops.offset(m,0,int(pad*S*.14)).filter(ImageFilter.GaussianBlur(pad*S*.3)); im=over(im,(8,7,5),shadow,sh)
    im=fill(im,h(edge,255),m); i=rr(n,pad,r,1.4,cut); g=Image.new('RGBA',(1,n*S)); a,b=h(top),h(bot)
    for y in range(n*S): t=y/(n*S-1); g.putpixel((0,y),tuple(int(a[k]+(b[k]-a[k])*t) for k in range(3))+(alpha,))
    g=g.resize((n*S,n*S)); N=noise(n,amp,streak); g=Image.merge('RGBA',[ImageChops.add(c,N,1,-128) for c in g.split()[:3]]+[g.split()[3]]); im=Image.composite(g,im,i)
    # light on the upper edge, dark on the lower one
    up=ImageChops.subtract(i,ImageChops.offset(i,0,int(1.5*S))); lo=ImageChops.subtract(i,ImageChops.offset(i,0,-int(1.8*S))); im=over(im,(255,250,232),hi,up); im=over(im,(0,0,0),.42,lo)
    if rim: a=rr(n,pad,r,rim[1],cut); b=rr(n,pad,r,rim[1]+rim[2],cut); im=over(im,h(rim[0]),rim[3],ImageChops.subtract(a,b))
    if scratch: # paint chipped off the corners only: the middle is stretched
        d=ImageDraw.Draw(im); 
        for _ in range(scratch):
            c=random.choice([(0,0),(1,0),(0,1),(1,1)]); u=random.uniform(2,16); v=random.uniform(.6,2.2)
            if random.random()<.5: u,v=v,u
            x=pad+u if c[0]==0 else n-pad-u; y=pad+v if c[1]==0 else n-pad-v; q=random.uniform(.5,1.5); d.ellipse(((x-q*1.6)*S,(y-q)*S,(x+q*1.6)*S,(y+q)*S),fill=(150,142,124,150))
    if screws:
        k=pad+screws; 
        for j,(x,y) in enumerate([(k,k),(n-k,k),(k,n-k),(n-k,n-k)]): screw(im,x,y,2.9,.5+j*1.1)
    im.resize((n,n),Image.LANCZOS).save(O+name+'.png')
OR='e07a1f'
plate('panel',160,24,6,'2b2d2b','1f211f','0d0e0d',250,.6,screws=10,rim=('d8cfb4',4.5,.9,.20),scratch=9,streak=9,amp=7)
plate('panel_soft',120,16,4,'262826','1c1e1c','0c0d0c',224,.32,hi=.16,streak=8,amp=5)
plate('btn',110,16,4,'474a44','343731','141512',255,.3,hi=.32,scratch=4)
plate('btn_h',110,16,4,'575a52','41453d',OR,255,.35,hi=.4,scratch=4)
plate('btn_a',110,16,4,'2a2c28','353832',OR,255,.12,hi=.08)
plate('pink',110,16,4,'e58a2e','c4621a','4a2208',255,.32,hi=.5,scratch=6)
plate('pink_h',110,16,4,'f39c40','d8732a','ffe0a8',255,.4,hi=.6,scratch=6)
plate('slot',72,0,3,'141514','191b19','060706',190,0,hi=0)
plate('slot_h',72,0,3,'2a2b27','30322c',OR,230,0,hi=.1)
plate('field',60,0,3,'e9dfc4','f1e8d0','6e6348',255,0,hi=0,amp=3)
# job card: yellowed paper, double ruled frame, a grease thumb in one corner
n=168; pad=24; im=Image.new('RGBA',(n*S,n*S),(0,0,0,0)); m=rr(n,pad,2); sh=ImageChops.offset(m,0,int(pad*S*.16)).filter(ImageFilter.GaussianBlur(pad*S*.3)); im=over(im,(8,7,5),.55,sh); im=fill(im,h('9c8d68'),m); g=Image.new('RGBA',im.size,h('ece2c6')); N=noise(n,4); g=Image.merge('RGBA',[ImageChops.add(c,N,1,-128) for c in g.split()[:3]]+[g.split()[3]]); im=Image.composite(g,im,rr(n,pad,2,1))
im=over(im,h('8a5a2c'),.10,ImageChops.subtract(rr(n,pad,2,1),rr(n,pad,2,9).filter(ImageFilter.GaussianBlur(5*S))))
for a,w,al in ((7,1.3,.75),(10,.6,.6)): im=over(im,h('3f4a42'),al,ImageChops.subtract(rr(n,pad,1,a),rr(n,pad,1,a+w)))
im.resize((n,n),Image.LANCZOS).save(O+'panel_cream.png')
# round knob for sliders
im=Image.new('RGBA',(64*S,64*S),(0,0,0,0)); d=ImageDraw.Draw(im); c=32*S
for r,col in ((30,(10,10,9,255)),(28,(120,116,104,255)),(26,(66,67,62,255)),(20,(40,41,38,255))): d.ellipse((c-r*S,c-r*S,c+r*S,c+r*S),fill=col)
d.line((c,c-19*S,c,c-6*S),fill=h(OR),width=5*S); im.resize((64,64),Image.LANCZOS).save(O+'knob.png')
# ---- logo: stamped badge like the back of a 70s car
W,H=1320,580; K=2; im=Image.new('RGBA',(W*K,H*K),(0,0,0,0)); f1=ImageFont.truetype('../w13/fonts/RacingSansOne-Regular.ttf',300*K); f2=ImageFont.truetype('Assets/Resources/Fonts/SairaStencilOne-Regular.ttf',118*K); f3=ImageFont.truetype('Assets/Resources/Fonts/SairaCondensed-SemiBold.ttf',46*K)
def text(t,f,xy): m=Image.new('L',im.size,0); ImageDraw.Draw(m).text(xy,t,font=f,fill=255); return m
def chrome(im,m,a,b,line):
    im=over(im,(0,0,0),.75,ImageChops.offset(m,6*K,9*K).filter(ImageFilter.GaussianBlur(7*K))); fat=m.filter(ImageFilter.MaxFilter(4*K*2+1)); im=fill(im,h(line),fat); bb=m.getbbox(); g=Image.new('RGBA',(1,H*K)); A,B=h(a),h(b)
    for y in range(H*K): t=min(1,max(0,(y-bb[1])/(bb[3]-bb[1]))); t=t*.55 if t<.5 else .55+(t-.5)*.9; g.putpixel((0,y),tuple(int(A[k]+(B[k]-A[k])*t) for k in range(3))+(255,))
    im.paste(g.resize(im.size),(0,0),m); return over(im,(255,255,255),.55,ImageChops.subtract(m,ImageChops.offset(m,0,3*K)))
im=chrome(im,text('PROJECT',f2,(34*K,26*K)),'f3ead2','c9bb95','23241f'); im=chrome(im,text('B-Car',f1,(18*K,120*K)),'ffb04a','c84e12','23241f')
b=im.getbbox(); d=ImageDraw.Draw(im); y=470*K; d.rectangle((40*K,y,900*K,y+5*K),fill=h('f3ead2',235)); d.rectangle((40*K,y+10*K,900*K,y+13*K),fill=h(OR,235)); im=over(im,h('f3ead2'),.95,text('OFICINA MECÂNICA  •  DESDE 1978',f3,(42*K,496*K)))
im.resize((W,H),Image.LANCZOS).save(O+'logo.png')
sheet=Image.new('RGB',(1500,900),(92,104,96)); x=20;y=20
for nme in 'panel panel_soft panel_cream btn btn_h btn_a pink pink_h slot slot_h field knob'.split():
    q=Image.open(O+nme+'.png'); q=q.resize((q.width*2,q.height*2)); 
    if x+q.width>1480: x=20;y+=340
    sheet.paste(q,(x,y),q); x+=q.width+10
q=Image.open(O+'logo.png').resize((660,290)); sheet.paste(q,(820,600),q); sheet.save('../w13/ui.jpg')
