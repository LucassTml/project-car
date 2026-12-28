"""Ceci's four crayon drawings (Assets/Resources/Tex/mato_d1..4.jpg).  python Tools/mato_art.py [preview.jpg]"""
import random,math,sys,os
from PIL import Image,ImageDraw,ImageFilter,ImageChops
W,H=880,620; OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../Assets/Resources/Tex')
F={'A':[[(0,1),(.5,0),(1,1)],[(.2,.6),(.8,.6)]],'C':[[(1,.15),(.5,0),(0,.4),(.1,.85),(.6,1),(1,.85)]],'E':[[(1,0),(0,0),(0,1),(1,1)],[(0,.5),(.7,.5)]],'I':[[(.5,0),(.5,1)]],'O':[[(.5,0),(0,.4),(.2,1),(.8,1),(1,.4),(.5,0)]],'M':[[(0,1),(.1,0),(.5,.6),(.9,0),(1,1)]],'Ç':[[(1,.15),(.5,0),(0,.4),(.1,.85),(.6,1),(1,.85)],[(.5,1),(.65,1.15),(.4,1.3)]],'L':[[(0,0),(0,1),(.9,1)]],'H':[[(0,0),(0,1)],[(1,0),(1,1)],[(0,.5),(1,.5)]],'T':[[(0,0),(1,0)],[(.5,0),(.5,1)]],'U':[[(0,0),(.05,.8),(.5,1),(.95,.8),(1,0)]],'N':[[(0,1),(0,0),(1,1),(1,0)]],'S':[[(1,.1),(.5,0),(.1,.25),(.8,.6),(.8,.95),(0,.95)]],'P':[[(0,1),(0,0),(.9,.15),(.8,.5),(0,.55)]],'R':[[(0,1),(0,0),(.9,.15),(.8,.5),(0,.55),(1,1)]],'D':[[(0,0),(0,1),(.8,.8),(.9,.3),(0,0)]],'G':[[(1,.15),(.5,0),(0,.4),(.1,.9),(.9,.95),(.95,.55),(.6,.55)]],'V':[[(0,0),(.5,1),(1,0)]],'6':[[(.8,0),(.1,.5),(.1,.95),(.8,.95),(.8,.55),(.1,.6)]]}
class Paper:
    def __init__(s,seed):
        s.r=random.Random(seed); s.im=Image.new('RGB',(W,H),(238,229,204)); s.grain=Image.effect_noise((W,H),70).filter(ImageFilter.GaussianBlur(.7))
        for _ in range(5): x,y,q=s.r.randint(0,W),s.r.randint(0,H),s.r.randint(40,130); m=Image.new('L',(W,H),0); ImageDraw.Draw(m).ellipse((x-q,y-q,x+q,y+q),fill=20); s.im.paste((180,150,100),mask=m.filter(ImageFilter.GaussianBlur(30)))
    def line(s,pts,c,w=7,j=2.2,hard=.85):
        """One crayon stroke: wobbly, with the grain of the paper showing through."""
        q=[]; r=s.r
        for (a,b) in zip(pts,pts[1:]):
            n=max(2,int(math.dist(a,b)/16)); q+=[(a[0]+(b[0]-a[0])*i/n+r.uniform(-j,j),a[1]+(b[1]-a[1])*i/n+r.uniform(-j,j)) for i in range(n)]
        q.append(pts[-1]); m=Image.new('L',(W,H),0); d=ImageDraw.Draw(m); d.line(q,fill=255,width=w,joint='curve')
        for p in q: d.ellipse((p[0]-w/2,p[1]-w/2,p[0]+w/2,p[1]+w/2),fill=255)
        s.im.paste(c,mask=ImageChops.multiply(m,s.grain.point(lambda v:min(255,int(max(0,v-70)*4*hard)))))
    def fill(s,x0,y0,x1,y1,c,w=8,step=11):
        y=y0; f=0
        while y<y1: s.line([(x0 if f else x1,y),(x1 if f else x0,y+step*.8)],c,w,3,.6); y+=step; f^=1
    def word(s,x,y,t,h,c=(40,40,60)):
        for ch in t:
            if ch!=' ': k=s.r.uniform(.85,1.15); s.r.random(); [s.line([(x+px*h*.6*k,y+py*h*k) for px,py in st],c,5,1) for st in F[ch]]
            x+=h*.86 if ch!=' ' else h*.55
    def ground(s,y): s.fill(0,y,W,H,(90,150,60),10,14)
    def sun(s,x,y,c=(240,180,30)):
        a=[(x+math.cos(t*.5)*34,y+math.sin(t*.5)*34) for t in range(14)]; s.line(a,c,9)
        for k in range(9): t=k*.7; s.line([(x+math.cos(t)*48,y+math.sin(t)*48),(x+math.cos(t)*78,y+math.sin(t)*78)],c,7)
    def moon(s,x,y): s.line([(x,y-34),(x-28,y-10),(x-26,y+18),(x,y+34),(x-10,y+10),(x-8,y-14),(x,y-34)],(210,200,120),8)
    def house(s,x,y,w,h,c,roof=(170,60,40),light=False):
        s.fill(x,y,x+w,y+h,c,8,12); s.line([(x,y),(x,y+h),(x+w,y+h),(x+w,y),(x,y)],(60,40,40),6); s.line([(x-14,y),(x+w/2,y-h*.6),(x+w+14,y),(x-14,y)],roof,11); s.fill(x+w*.12,y+h*.25,x+w*.4,y+h*.55,(250,210,70) if light else (130,170,210),7,9); s.line([(x+w*.6,y+h),(x+w*.6,y+h*.4),(x+w*.85,y+h*.4),(x+w*.85,y+h)],(90,55,30),7)
    def tree(s,x,y,h): s.line([(x,y),(x+s.r.uniform(-5,5),y-h*.55)],(110,70,40),12); a=[(x+math.cos(t*.7)*h*.24*s.r.uniform(.7,1.2),y-h*.72+math.sin(t*.7)*h*.26*s.r.uniform(.8,1.2)) for t in range(16)]; s.line(a,(45,110,50),13); s.fill(x-h*.17,y-h*.9,x+h*.17,y-h*.55,(60,130,60),9,12)
    def girl(s,x,y,h=95,wave=False,dress=(200,60,90)): c=(60,40,40); s.line([(x+math.cos(t)*h*.14,y-h*.82+math.sin(t)*h*.14) for t in [i*.6 for i in range(12)]],c,5,1); s.line([(x,y-h*.68),(x-h*.2,y-h*.28),(x+h*.2,y-h*.28),(x,y-h*.68)],dress,9); [s.line([(x+k*h*.08,y-h*.28),(x+k*h*.09,y)],c,5,1) for k in (-1,1)]; s.line([(x,y-h*.6),(x-h*.24,y-h*(.9 if wave else .4))],c,5,1); s.line([(x,y-h*.6),(x+h*.24,y-h*.42)],c,5,1); [s.line([(x+k*h*.05,y-h*.85),(x+k*h*.05+1,y-h*.84)],c,5,0) for k in (-1,1)]; s.line([(x-h*.05,y-h*.76),(x,y-h*.74),(x+h*.05,y-h*.76)],c,3,.5); [s.line([(x+k*h*.13,y-h*.86),(x+k*h*.24,y-h*.74)],(90,50,20),6,1) for k in (-1,1)]
    def him(s,x,y,h,wave=False):
        c=(18,16,22)
        for k in range(4): s.line([(x+(k-1.5)*h*.018,y),(x+(k-1.5)*h*.012,y-h*.84)],c,9,2,1.2)
        s.line([(x+math.cos(t)*h*.035,y-h*.93+math.sin(t)*h*.062) for t in [i*.6 for i in range(12)]],c,10,1,1.2); s.line([(x-h*.05,y-h*.78),(x-h*.09,y-h*.45),(x-h*.075,y-h*.18)],c,6,1.5,1.2); s.line([(x+h*.05,y-h*.78),(x+h*.1,y-h*(.95 if wave else .45)),(x+h*(.13 if wave else .08),y-h*(1.08 if wave else .2))],c,6,1.5,1.2)
        d=ImageDraw.Draw(s.im); [d.ellipse((x+k*h*.017-3,y-h*.94-4,x+k*h*.017+3,y-h*.94+4),fill=(238,232,190)) for k in (-1,1)]
    def hen(s,x,y): s.line([(x-16,y-14),(x,y-4),(x+14,y-14),(x+12,y-28)],(190,120,60),9,1); s.line([(x,y-4),(x,y+6)],(220,150,40),4,1); s.line([(x+12,y-33),(x+14,y-36)],(200,40,40),6,0)
    def save(s,n): s.im.save(os.path.join(OUT,n),quality=88); return s.im
def d1():
    p=Paper(1); p.sun(780,90); p.ground(470); p.house(90,350,150,130,(220,190,130)); p.house(330,300,110,180,(230,225,210),(120,80,60)); p.line([(385,235),(385,190)],(90,70,50),7); p.line([(368,206),(402,206)],(90,70,50),7); p.tree(560,480,170); p.tree(640,470,210); p.him(700,478,205); p.tree(755,480,190); p.tree(835,490,160); p.girl(270,540); p.word(40,40,'CECI 6 ANOS',38); return p.save('mato_d1.jpg')
def d2():
    p=Paper(2); p.moon(110,100); p.fill(0,0,W,40,(60,70,120),10,14); p.ground(480); p.tree(90,480,220); p.tree(190,490,170); p.him(330,500,300); [p.hen(520+i*52,520+(i%2)*22) for i in range(6)]; p.word(500,120,'ELAS OLHAM',36); p.word(500,180,'PRA ELE',36); return p.save('mato_d2.jpg')
def d3():
    p=Paper(3); p.moon(760,90); p.ground(490); p.house(470,280,280,220,(200,180,140),(120,60,50),True); p.girl(562,392,70); p.him(330,540,400); p.word(40,40,'O MOÇO',44); p.word(40,110,'SÓ OLHA'.replace('Ó','O'),44); return p.save('mato_d3.jpg')
def d4():
    p=Paper(4); p.ground(500); p.tree(90,500,190); p.tree(800,500,210); p.sun(690,90,(240,190,60)); p.him(400,560,460,True); p.girl(270,570,150,True); p.line([(560,560),(560,500),(640,500),(640,560),(560,560)],(120,80,40),8); p.line([(585,500),(585,480),(615,480),(615,500)],(120,80,40),7); p.word(40,40,'TCHAU MOÇO',46); return p.save('mato_d4.jpg')
L=[d1(),d2(),d3(),d4()]
if len(sys.argv)>1: o=Image.new('RGB',(W,H)); [o.paste(i.resize((W//2,H//2)),((k%2)*W//2,k//2*H//2)) for k,i in enumerate(L)]; o.save(sys.argv[1])
