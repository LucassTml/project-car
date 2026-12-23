"""Draws the casino textures (cards, chips, table felts). python Tools/fun_art.py [faces folder]   -> Assets/Scripts/Casino/Resources/fun"""
import sys,os,math
from PIL import Image,ImageDraw,ImageFont,ImageFilter
H=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT=os.path.join(H,'Assets/Scripts/Casino/Resources/fun'); FACES=sys.argv[1] if len(sys.argv)>1 else os.path.join(os.environ['TEMP'],'fun_faces')
F='C:/Windows/Fonts/'; font=lambda n,s: ImageFont.truetype(F+n,int(s))
def hx(h,a=255): return tuple(int(h[i:i+2],16) for i in (0,2,4))+(a,)
def heart(c,r,flip=1):
    p=[]
    for i in range(60): t=i/60*2*math.pi; x=16*math.sin(t)**3; y=13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t); p.append((c[0]+x*r/17,c[1]-flip*(y+2.5)*r/17))
    return p
def suit(d,s,c,r,col):
    x,y=c
    if s==1: d.polygon(heart(c,r),fill=col)
    elif s==3: d.polygon([(x,y-r),(x+r*.74,y),(x,y+r),(x-r*.74,y)],fill=col)
    else:
        if s==0: d.polygon(heart((x,y-r*.12),r*.92,-1),fill=col)
        else:
            q=r*.45
            for a,b in ((0,-.5),(-.47,.16),(.47,.16)): d.ellipse([x+a*r-q,y+b*r-q,x+a*r+q,y+b*r+q],fill=col)
            d.rectangle([x-r*.2,y-r*.3,x+r*.2,y+r*.4],fill=col)
        d.polygon([(x,y+r*.1),(x+r*.34,y+r),(x-r*.34,y+r)],fill=col)
W,HH=816,1142
def base(bg='fffdf8'):
    im=Image.new('RGBA',(W,HH),hx('b9a7ad')); d=ImageDraw.Draw(im); d.rounded_rectangle([5,5,W-6,HH-6],56,fill=hx(bg)); return im,d
RK=['A','2','3','4','5','6','7','8','9','10','J','Q','K']; COURT=[['duda','sakura','akemi'],['bia','mika','hana'],['rafa','yuki','nina'],['nina','luna','sakura']]
def corner(im,rank,s,col):
    c=Image.new('RGBA',(W,HH),(0,0,0,0)); d=ImageDraw.Draw(c); f=font('cambriab.ttf',188 if rank!='10' else 160); d.text((96 if rank!='10' else 104,108),rank,font=f,fill=col,anchor='mm'); suit(d,s,(98,246),52,col); im.alpha_composite(c); im.alpha_composite(c.rotate(180))
def card(n,s):
    im,d=base(); col=hx('c8203f') if s in(1,3) else hx('241a33'); L,T,R,B=212,120,W-212,HH-120
    if n==0:
        suit(d,s,(W/2,HH/2),235,col)
        if s==0: suit(d,1,(W/2,HH/2-10),70,hx('ff8fc0'))
    elif n<10:
        v=n+1; side=0 if v<4 else 2 if v<6 else 3 if v<9 else 4; cen=v-side*2; X0,X1=W/2-138,W/2+138; Y0,Y1=190,HH-190; ps=[]
        for i in range(side):
            for x in (X0,X1): ps.append((x,Y0+(Y1-Y0)*i/(side-1)))
        if cen==1: ps.append((W/2,HH/2 if v!=7 else Y0+(Y1-Y0)*.25))
        else:
            for i in range(cen): ps.append((W/2,Y0+(Y1-Y0)*(i/(cen-1) if side==0 else (.25+i*.5 if side==3 else .167+i*.667))))
        for p in ps:
            if p[1]>HH/2+5:
                t=Image.new('RGBA',(200,200),(0,0,0,0)); suit(ImageDraw.Draw(t),s,(100,100),82,col); t=t.rotate(180); im.alpha_composite(t,(int(p[0]-100),int(p[1]-100)))
            else: suit(d,s,p,82,col)
    else:
        pal=[('d9c8ff','8d6bd6'),('ffd3e2','f07aa6'),('cdeedd','4fae86'),('ffe7b0','ee9f3c')][s]; w,h=R-L,B-T; half=Image.new('RGBA',(w,h//2),hx(pal[0])); hd=ImageDraw.Draw(half)
        for i in range(-20,40): hd.polygon([(i*60,h//2),(i*60+30,h//2),(i*60+30+200,0),(i*60+200,0)],fill=hx(pal[1],255) if i%2 else hx(pal[0]))
        half=Image.blend(half,Image.new('RGBA',half.size,hx(pal[0])),.55); hd=ImageDraw.Draw(half); hd.ellipse([w/2-190,60,w/2+190,440],fill=(255,255,255,150))
        fp=os.path.join(FACES,COURT[s][n-10]+'.png')
        if os.path.exists(fp):
            f=Image.open(fp).convert('RGBA'); bb=f.getchannel('A').point(lambda v:255 if v>40 else 0).getbbox(); f=f.crop(bb); k=(h//2-18)/f.height*1.12; f=f.resize((int(f.width*k),int(f.height*k)),Image.LANCZOS)
            if f.width>w*1.25: k=w*1.25/f.width; f=f.resize((int(f.width*k),int(f.height*k)),Image.LANCZOS)
            sh=Image.new('RGBA',f.size,hx(pal[1])); sh.putalpha(f.getchannel('A')); y=22; x=(w-f.width)//2; t=Image.new('RGBA',half.size,(0,0,0,0)); t.paste(sh,(x+10,y+6),sh); half.alpha_composite(t); t=Image.new('RGBA',half.size,(0,0,0,0)); t.paste(f,(x,y),f); half.alpha_composite(t); hd=ImageDraw.Draw(half)
        if n==12: hd.polygon([(24,110),(24,40),(52,72),(76,26),(100,72),(128,40),(128,110)],fill=hx('e9b53c'),outline=hx('8a5a10'))
        if n==11: hd.ellipse([30,30,122,122],fill=hx('e9b53c')); suit(hd,1,(76,78),34,hx('c8203f'))
        im.paste(half,(L,T)); im.paste(half.rotate(180),(L,T+h//2)); d=ImageDraw.Draw(im); d.polygon([(L,HH/2+34),(R,HH/2-34),(R,HH/2-14),(L,HH/2+54)],fill=hx('e9b53c')); d.polygon([(L,HH/2+38),(R,HH/2-30),(R,HH/2-26),(L,HH/2+42)],fill=hx('fff3cf')); d.rectangle([L,T,R,B],outline=col,width=7); d.rectangle([L-12,T-12,R+12,B+12],outline=hx('e0b04a'),width=4)
    corner(im,RK[n],s,col); return im
def flower(d,c,r,col,core):
    for i in range(5): a=i*72*math.pi/180-math.pi/2; x,y=c[0]+math.cos(a)*r*.56,c[1]+math.sin(a)*r*.56; d.ellipse([x-r*.42,y-r*.42,x+r*.42,y+r*.42],fill=col)
    d.ellipse([c[0]-r*.2,c[1]-r*.2,c[0]+r*.2,c[1]+r*.2],fill=core)
def back():
    im,d=base(); d.rounded_rectangle([44,44,W-45,HH-45],36,fill=hx('8c1d58')); d.rounded_rectangle([60,60,W-61,HH-61],28,outline=hx('f3cf7a'),width=8)
    t=Image.new('RGBA',(W,HH),(0,0,0,0)); td=ImageDraw.Draw(t)
    for j in range(16):
        for i in range(12): flower(td,(90+i*62+(j%2)*31,110+j*64),24,hx('b83a78'),hx('f3cf7a'))
    m=Image.new('L',(W,HH),0); ImageDraw.Draw(m).rounded_rectangle([80,80,W-81,HH-81],20,fill=255); im.paste(t,(0,0),Image.composite(t.getchannel('A'),Image.new('L',(W,HH),0),m)); d=ImageDraw.Draw(im); d.ellipse([W/2-190,HH/2-190,W/2+190,HH/2+190],fill=hx('5c1040'),outline=hx('f3cf7a'),width=10); flower(d,(W/2,HH/2),165,hx('ff8fc0'),hx('f3cf7a')); return im
def cards():
    A=Image.new('RGBA',(2048,2048),(255,255,255,255)); cw,ch=2048/10,2048/6
    for i in range(53):
        im=card(i%13,i//13) if i<52 else back(); x,y=int(i%10*cw),int(i//10*ch); im=im.resize((int((i%10+1)*cw)-x,int((i//10+1)*ch)-y),Image.LANCZOS); A.paste(im,(x,y))
    A.convert('RGB').save(os.path.join(OUT,'cards.png'))
def chips():
    A=Image.new('RGBA',(1024,1024),(255,255,255,255)); cols=[('5','e84a8a'),('10','3f86e0'),('25','2f9e62'),('50','ee7d2c'),('100','2a2233'),('500','7a45d0')]; R=340
    for i,(t,c) in enumerate(cols):
        im=Image.new('RGBA',(R*2,R*2),hx(c)); d=ImageDraw.Draw(im); C=R
        for k in range(8): a=k*45; d.pieslice([4,4,2*R-4,2*R-4],a-9,a+9,fill=(255,250,240,255))
        d.ellipse([C-R*.74]*2+[C+R*.74]*2,fill=hx(c)); d.ellipse([C-R*.68]*2+[C+R*.68]*2,outline=(255,240,200,255),width=8)
        for k in range(24): a=k*15*math.pi/180; x,y=C+math.cos(a)*R*.61,C+math.sin(a)*R*.61; d.ellipse([x-7,y-7,x+7,y+7],fill=(255,240,200,255))
        d.ellipse([C-R*.53]*2+[C+R*.53]*2,fill=(255,250,242,255)); f=font('ariblk.ttf',R*(.62 if len(t)<3 else .46)); d.text((C,C-8),t,font=f,fill=hx(c),anchor='mm'); im=im.resize((340,340),Image.LANCZOS); A.paste(im,(i%3*341,i//3*341))
        y0=690+i*55; s=Image.new('RGBA',(1024,50),hx(c)); sd=ImageDraw.Draw(s)
        for k in range(8): x=k*128+64; sd.rectangle([x-25,0,x+25,50],fill=(255,250,240,255)); sd.rectangle([x-9,16,x+9,34],fill=hx(c))
        A.paste(s,(0,y0))
    A.convert('RGB').save(os.path.join(OUT,'chips.png'))
def felt(w,h,col,col2):
    import random; import numpy as np
    r=np.random.default_rng(3); n=r.normal(0,1,(h,w)); a=np.zeros((h,w,3)); yy,xx=np.mgrid[0:h,0:w]; v=np.clip(1-(((xx/w-.5)*1.5)**2+((yy/h-.5)*1.3)**2),0,1)[...,None]; a[:]=np.array(hx(col2)[:3])*(1-v)+np.array(hx(col)[:3])*v; a+=n[...,None]*4; return Image.fromarray(a.clip(0,255).astype('uint8')).convert('RGBA')
def arctext(im,txt,f,cx,cy,R,mid,col,sp=1.0,inward=False):
    """text along a circle; mid = angle in degrees of the text middle (90 = below the centre)"""
    ws=[f.getlength(c)*sp for c in txt]; tot=sum(ws); s=1 if inward else -1; a=math.radians(mid)-s*tot/2/R*-1 if False else None
    ang=math.radians(mid)+(tot/2/R)
    for c,w in zip(txt,ws):
        ang-=w/2/R; t=Image.new('RGBA',(int(f.size*2),)*2,(0,0,0,0)); ImageDraw.Draw(t).text((f.size,f.size),c,font=f,fill=col,anchor='mm'); t=t.rotate(90-math.degrees(ang),Image.BICUBIC); x,y=cx+math.cos(ang)*R,cy+math.sin(ang)*R; im.alpha_composite(t,(int(x-f.size),int(y-f.size))) if 0<=x-f.size and 0<=y-f.size and x+f.size<im.width and y+f.size<im.height else None; ang-=w/2/R
def bj():
    # felt area 2.56 x 1.28 m -> 2048 x 1024, 800 px per metre; top of the picture = dealer side, seen from the player
    P=800; w,h=2048,1024; im=felt(w,h,'7d1c58','4a1138'); d=ImageDraw.Draw(im); gold=hx('f2cf86'); cream=hx('ffeef4'); cx=w/2; oy=.45*P   # local z=0 is .45 m below the dealer edge
    e=lambda x,z:(cx+x*P,oy+z*P)
    for off in (0,14): d.arc([cx-1000+off,-760+off+0,cx+1000-off,640-off],20,160,fill=gold,width=6 if off==0 else 2)
    arctext(im,'BLACKJACK PAGA 3 : 2',font('georgiab.ttf',58),cx,-900,1375,90,gold,1.12); arctext(im,'A BANCA PARA EM 17  •  BOA SORTE',font('georgiab.ttf',27),cx,-900,1437,90,cream,1.15)
    d.rounded_rectangle([cx-330,oy-.245*P,cx+330,oy-.035*P],24,outline=hx('f2cf86',150),width=3)
    for i,(x,z) in enumerate([(0,.37),(-.74,.2),(.74,.2)]):
        X,Y=e(x,z); r=62; d.ellipse([X-r-10,Y-r-10,X+r+10,Y+r+10],outline=gold,width=3); d.ellipse([X-r,Y-r,X+r,Y+r],outline=gold,width=7); t=Image.new('RGBA',(140,140),(0,0,0,0)); flower(ImageDraw.Draw(t),(70,70),44,hx('ff8fc0',120),hx('f2cf86',150)); im.alpha_composite(t,(int(X-70),int(Y-70)))
    for x in (120,w-120): flower(d,(x,120),54,hx('a8336f'),gold)
    im.convert('RGB').save(os.path.join(OUT,'felt_bj.png'))
RED={1,3,5,7,9,12,14,16,18,19,21,23,25,27,30,32,34,36}
def roulette():
    # 14 x 5 cells, drawn 146 px per cell; picture as the player sees it (0 on the left)
    w,h=2048,1024; C=140; ox,oy=(w-14*C)//2,(h-5*C)//2; im=felt(w,h,'7d1c58','4a1138'); d=ImageDraw.Draw(im); gold=hx('f2cf86'); f=font('cambriab.ttf',84); g=font('cambriab.ttf',46)
    def cell(x,y,cw,ch,t,fill,ft,rot=0):
        r=[ox+x*C,oy+y*C,ox+(x+cw)*C,oy+(y+ch)*C]; d.rectangle(r,outline=gold,width=5); c=((r[0]+r[2])/2,(r[1]+r[3])/2)
        if fill and fill!='dia': m=11; d.rounded_rectangle([r[0]+m,r[1]+m,r[2]-m,r[3]-m],int(C*.3),fill=hx(fill))
        s=Image.new('RGBA',(700,200),(0,0,0,0)); ImageDraw.Draw(s).text((350,100),t,font=ft,fill=hx('fff3e6'),anchor='mm'); s=s.rotate(rot,expand=True); im.alpha_composite(s,(int(c[0]-s.width/2),int(c[1]-s.height/2)))
    cell(0,0,1,3,'0','1f8a55',f)
    for n in range(1,37): cell(1+(n-1)//3,2-(n-1)%3,1,1,str(n),'c9234a' if n in RED else '1b1420',f)
    for i in range(3): cell(13,2-i,1,1,'2:1',None,g); cell(1+i*4,3,4,1,['1ª DÚZIA','2ª DÚZIA','3ª DÚZIA'][i],None,g)
    for i,t in enumerate(['1 a 18','PAR','','','ÍMPAR','19 a 36']): cell(1+i*2,4,2,1,t,None,g)
    for i,c in ((2,'c9234a'),(3,'1b1420')): X,Y=ox+(2+i*2)*C,oy+4.5*C; d.polygon([(X-C*.8,Y),(X,Y-C*.38),(X+C*.8,Y),(X,Y+C*.38)],fill=hx(c),outline=gold)
    d.rectangle([34,34,w-35,h-35],outline=gold,width=4); d.rectangle([46,46,w-47,h-47],outline=hx('f2cf86',120),width=2)
    for x in (100,w-100):
        for y in (100,h-100): flower(d,(x,y),40,hx('c94f86'),gold)
    im.convert('RGB').save(os.path.join(OUT,'felt_rl.png'))
def carpet():
    # art-deco fans with blossoms, 2 m repeat
    N=1024; S=2; im=Image.new('RGB',(N*S,N*S),hx('4a0f33')[:3]); d=ImageDraw.Draw(im); R=N*S//4; g=(214,164,78); cs=['5c1440','3a0c2c','6e1a4a','8a2558','c0567f']
    for j in range(-2,17):
        for i in range(-1,6):
            cx=i*R*2//1+(R if j%2 else 0); cy=(9-j)*R//2+R//2; 
            for k,(f,c) in enumerate(((1,'g'),(.965,'5c1440'),(.80,'g'),(.785,'3f0d30'),(.62,'g'),(.6,'7a1f50'),(.42,'g'),(.405,'3a0c2c'))): r=R*f; d.ellipse([cx-r,cy-r,cx+r,cy+r],fill=g if c=='g' else hx(c)[:3])
            for a in range(0,180,15): x,y=math.cos(math.radians(a)),-math.sin(math.radians(a)); d.line([cx+x*R*.62,cy+y*R*.62,cx+x*R*.78,cy+y*R*.78],fill=(170,120,66),width=5)
            flower(d,(cx,cy-R*.2),R*.17,hx('d9709a')[:3],g)
    im=im.resize((N,N),Image.LANCZOS); import numpy as np; r=np.random.default_rng(1); a=np.asarray(im).astype(float); n=r.normal(0,1,(N,N,1)); n=(n+np.roll(n,1,0)+np.roll(n,1,1))/1.7; Image.fromarray((a*(.93+.05*n)).clip(0,255).astype('uint8')).save(os.path.join(OUT,'carpet.png'))
def damask():
    N=1024; S=2; M=N*S; im=Image.new('RGB',(M,M),hx('4d1440')[:3]); d=ImageDraw.Draw(im); c1=hx('71285f')[:3]; c2=hx('8a3a6e')[:3]; g=hx('a8763c')[:3]
    for ox,oy in ((M/4,M/4),(3*M/4,3*M/4),(3*M/4,-M/4),(M/4,5*M/4),(M/4,-3*M/4),(3*M/4,7*M/4)):
        for q in range(2):
            for sx in (-1,1):
                for t in range(26): a=t/25*math.pi*1.25; r=M*.13*(1-t/40); x=ox+sx*(M*.03+r*math.sin(a)*1.1); y=oy+(1 if q else -1)*(M*.02+M*.2*(1-math.cos(a))/2+t*M*.0018); w=M*.022*(1-t/34); d.ellipse([x-w,y-w,x+w,y+w],fill=c1)
        flower(d,(ox,oy),M*.085,c2,g)
        for sy in (-1,1):
            flower(d,(ox,oy+sy*M*.235),M*.045,c1,g); d.polygon([(ox,oy+sy*M*.2),(ox+M*.022,oy+sy*M*.155),(ox,oy+sy*M*.11),(ox-M*.022,oy+sy*M*.155)],fill=c2)
    for ox,oy in ((M/4,3*M/4),(3*M/4,M/4)):
        flower(d,(ox,oy),M*.05,c1,g)
        for a in range(0,360,45): x,y=ox+math.cos(math.radians(a))*M*.1,oy+math.sin(math.radians(a))*M*.1; r=M*(.018 if a%90 else .028); d.polygon([(x,y-r),(x+r*.6,y),(x,y+r),(x-r*.6,y)],fill=c1)
    for k in range(5): x=k*M/4; d.line([x,0,x,M],fill=(96,44,60),width=5) if k%2==0 else None
    im.resize((N,N),Image.LANCZOS).save(os.path.join(OUT,'damask.png'))
os.makedirs(OUT,exist_ok=True)
if len(sys.argv)<3: cards(); chips(); bj(); roulette(); carpet(); damask()
