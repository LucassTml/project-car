"""Pictures for the tuning screens (UI/Tuning.cs): python Tools/tuning_art.py"""
import math,os
import numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageChops
OUT=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),'Assets','Resources','Pic'); N=512; K=4; S=N*K; C=S/2; rng=np.random.default_rng(3)
def poly(pts): m=Image.new('L',(S,S),0); ImageDraw.Draw(m).polygon(pts,fill=255); return m
def disc(r,c=(C,C)): m=Image.new('L',(S,S),0); ImageDraw.Draw(m).ellipse([c[0]-r,c[1]-r,c[0]+r,c[1]+r],fill=255); return m
def rect(x0,y0,x1,y1,r=0): m=Image.new('L',(S,S),0); ImageDraw.Draw(m).rounded_rectangle([x0,y0,x1,y1],r,fill=255); return m
def cut(a,b): return ImageChops.subtract(a,b)
yy,xx=np.mgrid[0:S,0:S]; ang=np.arctan2(yy-C,xx-C); rad=np.hypot(xx-C,yy-C)
def metal(base,spin=.10,brush=.05,light=1.0):
    """turned metal: brightness changes with the angle like on a lathe-cut face"""
    a=1+spin*np.cos(2*ang-1.1)+spin*.6*np.cos(4*ang+.7); rings=np.interp(rad.ravel(),np.arange(0,S),rng.normal(0,brush,S)).reshape(rad.shape); a=(a+rings)*light; return Image.fromarray(np.clip(np.array(base)[None,None,:]*a[:,:,None],0,255).astype(np.uint8))
def flat(base,g=.18): a=1+g*(-(yy-C)/S*2*.5-(xx-C)/S*.4); return Image.fromarray(np.clip(np.array(base)[None,None,:]*a[:,:,None],0,255).astype(np.uint8))
class Pic:
    def __init__(s): s.im=Image.new('RGBA',(S,S),(0,0,0,0))
    def add(s,m,col,bevel=7,depth=.55):
        """a piece with a bright upper left edge and a dark lower right one"""
        b=m.filter(ImageFilter.GaussianBlur(bevel*K/2)); e=np.asarray(b,float)/255; gx=np.gradient(e,axis=1); gy=np.gradient(e,axis=0); sh=np.clip((gx*.7+gy)*bevel*K*depth,-.75,.75); c=np.asarray(col if isinstance(col,Image.Image) else Image.new('RGB',(S,S),col),float); c=np.where(sh[:,:,None]>0,c+(255-c)*sh[:,:,None]*.75,c*(1+sh[:,:,None])); p=Image.fromarray(np.clip(c,0,255).astype(np.uint8)).convert('RGBA'); p.putalpha(m)
        d=Image.new('RGBA',(S,S),(0,0,0,0)); d.putalpha(m.filter(ImageFilter.GaussianBlur(5*K)).point(lambda v:int(v*.35))); s.im=Image.alpha_composite(Image.alpha_composite(s.im,ImageChops.offset(d,2*K,4*K)) if bevel>3 else s.im,p); return s
    def save(s,n): s.im.resize((N,N),Image.LANCZOS).save(os.path.join(OUT,n+'.png')); print(n)
def pt(r,a): return (C+r*math.sin(math.radians(a)),C-r*math.cos(math.radians(a)))
def gear(teeth,ro,ri):
    p=[]
    for i in range(teeth):
        a=360/teeth*i
        for da,r in ((-.27,ri),(-.17,ro),(.17,ro),(.27,ri)): p.append(pt(r*K,a+da*360/teeth))
    return poly(p)
ST=(150,156,166); DK=(58,62,70)
def bolt(p,r=26): p.add(disc((r+12)*K),metal((120,124,132)),5); p.add(poly([pt(r*K,i*60+12) for i in range(6)]),flat((172,176,184)),5)
# crank pulley with a white notch at the top
p=Pic(); p.add(disc(236*K),metal(DK,.06),8); p.add(cut(disc(222*K),disc(196*K)),(26,27,30),6); p.add(cut(disc(192*K),disc(150*K)),metal(ST),6); p.add(cut(disc(150*K),disc(70*K)),metal((92,97,106),.08),7)
for i in range(4): x,y=pt(110*K,45+i*90); p.add(disc(17*K,(x,y)),(30,31,35),4)
p.add(disc(66*K),metal((132,137,146)),6); bolt(p); p.add(poly([pt(239*K,-1.6),pt(239*K,1.6),pt(200*K,1.1),pt(200*K,-1.1)]),(250,250,244),2); p.save('tune_pulley')
# toothed pulleys with a yellow mark
for n,t,ho in (('tune_crank',20,0),('tune_cam',40,5)):
    ro=238; ri=238-(26 if t==20 else 15); p=Pic(); p.add(gear(t,ro,ri),metal(ST,.09),5); p.add(cut(disc((ri-14)*K),disc((ri-26)*K)),(70,74,82),4)
    if ho:
        p.add(disc((ri-34)*K),metal((112,118,128),.07),5)
        for i in range(ho): x,y=pt(118*K,36+i*72); p.add(disc(43*K,(x,y)),(22,23,27),6)
    else: p.add(disc((ri-36)*K),metal((120,126,136),.08),5)
    bolt(p,30 if t==20 else 24); x,y=pt((ri-20)*K,0); p.add(poly([(x,y-13*K),(x-11*K,y+9*K),(x+11*K,y+9*K)]),(255,208,40),3); p.save(n)
# distributor from above: body with clips and vacuum capsule
p=Pic(); p.add(rect(C+90*K,C-34*K,C+214*K,C+34*K,20*K),metal((150,152,156),.05),7); p.add(disc(52*K,(C+206*K,C)),metal((176,172,150),.06),8); p.add(disc(176*K),flat((158,160,166)),9)
for a in (60,240): x,y=pt(170*K,a); p.add(disc(24*K,(x,y)),flat((198,200,206)),5)
p.add(disc(154*K),flat((132,48,34),.3),9); p.add(disc(110*K),flat((150,58,42),.3),7)
for i in range(4): x,y=pt(112*K,18+i*90); p.add(disc(33*K,(x,y)),flat((140,50,36),.3),7); p.add(disc(17*K,(x,y)),(36,22,20),4)
p.add(disc(36*K),flat((140,50,36),.3),7); p.add(disc(19*K),(36,22,20),4); p.save('tune_dist')
# brass mixture screw
p=Pic(); p.add(disc(226*K),flat((92,96,104)),9); p.add(disc(186*K),(34,35,40),8)
for i in range(40): x0,y0=pt(174*K,i*9); p.add(disc(9*K,(x0,y0)),flat((196,158,70)),3)
p.add(disc(168*K),metal((214,174,82),.10),9); p.add(rect(C-150*K,C-17*K,C+150*K,C+17*K,6*K),(52,38,16),6); x,y=pt(136*K,90); p.save('tune_screw')
# alternator from the side
p=Pic(); p.add(disc(206*K),flat((164,168,176)),10)
for i in range(16): p.add(poly([pt(196*K,i*22.5-6),pt(196*K,i*22.5+6),pt(128*K,i*22.5+7),pt(128*K,i*22.5-7)]),(40,42,48),4)
p.add(disc(112*K),metal((128,133,142)),8); p.add(cut(disc(108*K),disc(88*K)),(34,35,39),5); bolt(p,28); x,y=pt(214*K,0); p.add(disc(34*K,(x,y)),flat((150,154,162)),6); p.add(disc(14*K,(x,y)),(30,31,35),4); p.save('tune_alt')
# timing light
p=Pic(); p.add(poly([(C-190*K,C-60*K),(C+60*K,C-74*K),(C+60*K,C+44*K),(C-190*K,C+30*K)]),flat((222,96,40)),10); p.add(rect(C+50*K,C-86*K,C+150*K,C+56*K,16*K),flat((44,46,52)),8); p.add(rect(C+140*K,C-70*K,C+166*K,C+40*K,8*K),(246,246,226),5); p.add(poly([(C-120*K,C+24*K),(C-30*K,C+30*K),(C-66*K,C+190*K),(C-158*K,C+176*K)]),flat((44,46,52)),9); p.add(rect(C-30*K,C+40*K,C-2*K,C+92*K,10*K),(196,40,36),5); p.save('tune_gun')
# lever (a pry bar)
p=Pic(); p.add(rect(C-12*K,C-236*K,C+12*K,C+236*K,11*K),flat((176,181,190),.3),6); p.add(rect(C-26*K,C+70*K,C+26*K,C+238*K,24*K),flat((196,44,40),.3),9); p.save('tune_lever')
