"""Pictures of the workshop styles (signs over the door, enamel plates, posters, graffiti, floor paint).
python Tools/visual_art.py <dir with car cutouts>   Cutouts: XARGS="-sheet cut -cuts <list>" ./cam.sh <dir> "do:sheet;wait:14;x,0,1,0,0,0,10"  (list: fusca;car:fusca@0,0;Idle;140;Fun;0;.75;2.4;1800;900;4)
Writes Props/v_sign_d.jpg, Props/v_deco_d.jpg, Tex/w_<style>_over/mask.bytes and World/VisualCells.cs. Fonts: the game's own (OFL)."""
import sys,os,math,random
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageChops
R=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..'); FD=os.path.join(R,'Assets/Resources/Fonts/'); CUT=sys.argv[1]; rnd=random.Random(7); nr=np.random.RandomState(7)
LIL,STN,CON,KAL,ELI,BLK='LilitaOne-Regular.ttf','SairaStencilOne-Regular.ttf','BarlowCondensed-Bold.ttf','Kalam-Bold.ttf','SpecialElite-Regular.ttf','MPLUSRounded1c-Black.ttf'
def C(h,a=255): return tuple(int(h[i:i+2],16) for i in (0,2,4))+(a,)
def noise(w,h,s,o=4):
    r=np.zeros((h,w)); k=1
    for _ in range(o):
        a=Image.fromarray((nr.rand(max(2,int(h/s)+2),max(2,int(w/s)+2))*255).astype(np.uint8)).resize((w,h),Image.BICUBIC); r+=np.asarray(a,float)/255*k; k*=.5; s=max(2,s/2)
    return (r-r.min())/(r.max()-r.min())
def F(f,s): return ImageFont.truetype(FD+f,int(s))
def text(im,t,x,y,size,col,font=LIL,anchor='mm',stroke=0,sc=None,shadow=None,sx=1.,rot=0,track=0,maxw=None):
    f=F(font,size); w=sum(f.getlength(c)+track for c in t)-track if track else f.getlength(t); w*=sx
    if maxw and w>maxw: sx*=maxw/w; w=maxw
    pad=int(size*.6)+stroke; L=Image.new('RGBA',(int(w/sx)+2*pad,int(size*1.5)+2*pad)); d=ImageDraw.Draw(L)
    def put(dx,dy,c,st,s2):
        if track:
            q=pad+dx
            for ch in t: d.text((q,pad+dy+size*1.1),ch,font=f,fill=c,stroke_width=st,stroke_fill=s2,anchor='ls'); q+=f.getlength(ch)+track
        else: d.text((pad+dx,pad+dy+size*1.1),t,font=f,fill=c,stroke_width=st,stroke_fill=s2,anchor='ls')
    if shadow:
        for k in range(shadow[1],0,-1): put(k,k,C(shadow[0]),stroke,C(shadow[0]))
    put(0,0,C(col),stroke,C(sc) if sc else None); bb=(pad,int(pad+size*.38),int(w/sx)+pad,int(pad+size*1.1)); cx,cy=(bb[0]+bb[2])/2,(bb[1]+bb[3])/2
    L=L.resize((max(1,int(L.width*sx)),L.height),Image.LANCZOS); cx*=sx
    if anchor[0]=='l': cx=pad*sx
    if anchor[0]=='r': cx=(int(w/sx)+pad)*sx
    if rot: M=Image.new('RGBA',(L.width*2,L.height*2+L.width)); M.paste(L,(int(M.width/2-cx),int(M.height/2-cy))); L=M.rotate(rot,Image.BICUBIC); cx,cy=L.width/2,L.height/2
    im.alpha_composite(L,(int(max(0,x-cx)),int(max(0,y-cy))),(int(max(0,cx-x)),int(max(0,cy-y)))) ; return w
def grad(w,h,a,b,mid=None):
    c=np.array([C(a)[:3],C(b)[:3]] if not mid else [C(a)[:3],C(mid)[:3],C(b)[:3]],float); t=np.linspace(0,len(c)-1,h); i=np.minimum(t.astype(int),len(c)-2); f=(t-i)[:,None]; g=c[i]*(1-f)+c[i+1]*f; return Image.fromarray(np.repeat(g[:,None],w,1).astype(np.uint8)).convert('RGBA')
def wear(im,amount=.5,rust=True,scale=60,edge=26):
    """sun-bleached paint, chips with rust, dirt running down"""
    a=np.asarray(im.convert('RGB'),float); h,w=a.shape[:2]; n=noise(w,h,scale); n2=noise(w,h,9,3); a=a*(.90+.16*n[...,None]); g=a.mean(-1,keepdims=True); a=a+(g*1.05-a)*.14*amount
    yy,xx=np.mgrid[0:h,0:w]; e=np.minimum(np.minimum(xx,w-1-xx),np.minimum(yy,h-1-yy)); k=n*.55+n2*.45+np.clip(1-e/edge,0,1)*.22; t=.80-.12*amount
    if rust: m=np.clip((k-t)/.02,0,1)[...,None]; r=np.array([112,66,40])*(.6+.7*n2[...,None]); a=a*(1-m)+r*m; m2=np.clip((k-t+.035)/.02,0,1)[...,None]-m; a=a*(1-.35*m2)+235*.35*m2
    st=np.repeat(noise(w,8,7,2)[:1],h,0); a*=(1-.10*amount*np.clip(st-.55,0,1)*2.2*(yy/h))[...,None]; return Image.fromarray(a.clip(0,255).astype(np.uint8)).convert('RGBA')
def car(name,w,flip=False,tone=None):
    im=Image.open(os.path.join(CUT,name+'.png')).convert('RGBA'); im=im.crop(im.getbbox()); im=im.resize((w,int(im.height*w/im.width)),Image.LANCZOS)
    if flip: im=im.transpose(Image.FLIP_LEFT_RIGHT)
    if tone: # two-colour print with dots
        a=np.asarray(im,float); g=(a[...,:3]*[.3,.6,.1]).sum(-1)/255; g=np.clip((g-.08)*1.25,0,1); yy,xx=np.mgrid[0:im.height,0:im.width]; d=(np.sin((xx+yy)*.9)*np.sin((xx-yy)*.9)+1)/2; g=np.clip(g+(d-.5)*.25,0,1); g=np.floor(g*4+.5)/4; A,B=np.array(C(tone[0])[:3],float),np.array(C(tone[1])[:3],float); o=np.dstack([A*(1-g[...,None])+B*g[...,None],a[...,3]]); im=Image.fromarray(o.astype(np.uint8))
    return im
def border(im,m,w,col,r=0): ImageDraw.Draw(im).rounded_rectangle((m,m,im.width-1-m,im.height-1-m),r,outline=C(col),width=w)
def flourish(im,x,y,s,col,k=1):
    d=ImageDraw.Draw(im); p=[]
    for i in range(60): t=i/59; a=t*4.6; r=s*(1-t*.86); p.append((x+k*(math.cos(a)*r*.62-s*.6),y-math.sin(a)*r*.5))
    for i in range(59): q=int(1+s*.09*math.sin(math.pi*min(1,(i+4)/62))); d.line((p[i],p[i+1]),fill=C(col),width=q*2)
    d.line((x+k*0,y,x+k*s*2.2,y),fill=C(col),width=max(2,int(s*.05)))
S=[];DC=[]
def cell(name,w,h,sheet):
    def f(fn): im=Image.new('RGBA',(w,h),(255,255,255,255)); r=fn(im); sheet.append((name,(r or im).convert('RGB'))); return fn
    return f
# ---------------------------------------------------------------- signs (long board, 2048 x 236) and the panel beside the door (900 x 420)
@cell('mec',2048,244,S)
def _(im):
    im=grad(2048,244,'f3e4bf','ead6a6'); d=ImageDraw.Draw(im); d.rectangle((0,206,2048,244),fill=C('1f5f55')); d.rectangle((0,198,2048,206),fill=C('c8862a')); border(im,9,5,'1f5f55')
    text(im,'OFICINA DO VOVÔ',1024,102,142,'b5331f',LIL,stroke=3,sc='8a2414',shadow=('24584f',11),track=6); 
    for s in (-1,1): flourish(im,1024+s*690,104,46,'c8862a',s)
    text(im,'MECÂNICA EM GERAL   ·   LATARIA   ·   ELÉTRICA   ·   DESDE 1978',1024,225,27,'f3e4bf',CON,track=5); 
    a=car('fusca',250,False,('1d4a43','f3e4bf')); im.alpha_composite(a,(40,196-a.height+2)); a=car('opala',262,True,('1d4a43','f3e4bf')); im.alpha_composite(a,(2048-40-262,196-a.height+4)); return wear(im,.3)
@cell('corrida',2048,244,S)
def _(im):
    im=grad(2048,244,'a9d8ea','8fc8df'); d=ImageDraw.Draw(im)
    d.polygon([(0,150),(2048,150),(2048,196),(0,196)],fill=C('ef7a26')); d.rectangle((0,144,2048,150),fill=C('1d3b52')); d.rectangle((0,196,2048,202),fill=C('1d3b52'))
    for x0 in (0,1848):
        for i in range(10):
            for j in range(12): 
                if (i+j)%2==0: d.rectangle((x0+i*20,j*20+2,x0+i*20+20,j*20+22),fill=C('f6f2e6'))
                else: d.rectangle((x0+i*20,j*20+2,x0+i*20+20,j*20+22),fill=C('1a2026'))
    text(im,'OFICINA DO VOVÔ',1024,82,132,'f8f4e8',STN,stroke=5,sc='1d3b52',shadow=('1d3b52',8),track=4,maxw=1130); text(im,'EQUIPE TANAKA  ·  PREPARAÇÃO E MECÂNICA  ·  DESDE 1978',1024,173,34,'1d2a36',CON,track=6)
    for x,n in ((318,'20'),(1730,'78')): d.ellipse((x-92,16,x+92,200),fill=C('f8f4e8'),outline=C('1d3b52'),width=7); text(im,n,x,108,116,'1a2026',STN)
    return wear(im,.3)
@cell('limpa',2048,244,S)
def _(im):
    im=grad(2048,244,'30383e','272e33'); d=ImageDraw.Draw(im); d.rectangle((0,236,2048,244),fill=C('35b6c8')); return im
@cell('rua',2048,244,S)
def _(im):
    a=noise(2048,244,120); b=np.dstack([22+16*a,24+16*a,30+20*a]).astype(np.uint8); im=Image.fromarray(b).convert('RGBA'); d=ImageDraw.Draw(im)
    for i in range(60): x=rnd.randint(0,2048);y=rnd.randint(0,244);r=rnd.randint(2,22); L=Image.new('RGBA',im.size); ImageDraw.Draw(L).ellipse((x-r,y-r,x+r,y+r),fill=C(rnd.choice(['b02a26','1f4fa8','3a3f4a','8a8f98']),70)); im=Image.alpha_composite(im,L.filter(ImageFilter.GaussianBlur(3)))
    return im
@cell('mec2',900,420,S)
def _(im):
    im=grad(900,420,'f1e6cb','e6d5ad'); border(im,10,8,'b5331f',18); text(im,'MECÂNICA',450,86,106,'b5331f',LIL,shadow=('24584f',6),track=4); text(im,'EM GERAL',450,168,60,'24584f',LIL,track=8); d=ImageDraw.Draw(im); d.rectangle((70,210,830,214),fill=C('c8862a'))
    text(im,'FUSCA  ·  GOL  ·  OPALA  ·  KOMBI',450,254,50,'2a2622',CON,maxw=780); text(im,'Freio, motor, câmbio e suspensão',450,312,36,'24584f',KAL,maxw=760); text(im,'desde 1978  ·  fiado só amanhã',450,368,36,'b5331f',KAL,maxw=740); return wear(im,.6)
@cell('corrida2',900,420,S)
def _(im):
    im=grad(900,420,'f6f2e4','ece6d2'); d=ImageDraw.Draw(im); d.polygon([(0,300),(900,220),(900,300),(0,380)],fill=C('ef7a26')); d.polygon([(0,388),(900,308),(900,336),(0,416)],fill=C('7fc3dd')); border(im,8,7,'1d3b52',14); a=car('opala',470,False); im.alpha_composite(a,(410,150)); text(im,'PREPARAÇÃO',300,72,84,'1d3b52',STN,maxw=500); text(im,'motor · freio · acerto',300,136,46,'c4501c',KAL,maxw=480); text(im,'vence quem',170,212,40,'1d3b52',CON); text(im,'termina',170,256,40,'1d3b52',CON); return wear(im,.3)
@cell('limpa2',900,420,S)
def _(im):
    im=grad(900,420,'f4f6f7','e8ecee'); d=ImageDraw.Draw(im); d.rectangle((0,0,26,420),fill=C('35b6c8'))
    for i,(a,b) in enumerate((('01','Diagnóstico'),('02','Motor e câmbio'),('03','Freio e suspensão'),('04','Elétrica'),('05','Revisão completa'))): text(im,a,78,58+i*76,44,'35b6c8',CON,'lm'); text(im,b,164,58+i*76,46,'2c343a',CON,'lm'); d.rectangle((78,94+i*76,840,96+i*76),fill=C('c9d1d6'))
    return im
@cell('rua2',900,420,S)
def _(im):
    a=noise(900,420,90); im=Image.fromarray(np.dstack([34+22*a,36+22*a,44+26*a]).astype(np.uint8)).convert('RGBA'); text(im,'24 HORAS',450,120,150,'e8433a',BLK,stroke=8,sc='f2f2f2',shadow=('10131a',14),rot=5); text(im,'motor frio não ganha racha',450,250,54,'8fc4ff',KAL,rot=2,maxw=800); text(im,'racha não, seu guarda: teste',450,325,46,'e8e8ea',KAL,rot=-1,maxw=800); return wear(im,.5,False)
# ---------------------------------------------------------------- small pictures
def plate(name,w,h,bg,fn,wr=.5,r=26):
    im=Image.new('RGBA',(w,h),C(bg)); border(im,10,6,'f4eedc',r); fn(im); DC.append((name,wear(im,wr).convert('RGB')))
plate('pl_oleo',420,300,'a8281c',lambda im:(text(im,'ÓLEO',210,92,96,'f6e6b4',LIL,shadow=('5a120c',6)),text(im,'VAGA-LUME',210,176,58,'f4eedc',STN,maxw=360),text(im,'o motor dorme tranquilo',210,240,30,'f6e6b4',KAL,maxw=360)))
plate('pl_pneu',420,300,'e0a520',lambda im:(text(im,'PNEUS',210,84,86,'20241f',STN),text(im,'CAPIVARA',210,164,66,'8c2216',LIL,maxw=360),text(im,'agarra até no sabão',210,236,34,'20241f',KAL,maxw=350)))
plate('pl_gas',300,420,'1f5f55',lambda im:(text(im,'GASOLINA',150,80,60,'f4eedc',CON,maxw=250),text(im,'IPÊ',150,190,130,'f2c23a',LIL,shadow=('0c2f2a',8)),text(im,'comum e azul',150,300,38,'f4eedc',KAL),text(im,'POSTO',150,360,46,'f2c23a',STN)))
plate('pl_bat',420,240,'1f4a86',lambda im:(text(im,'BATERIAS',210,70,60,'f4eedc',CON,track=6),text(im,'TROVÃO',210,140,84,'f2c23a',STN,maxw=350),text(im,'pega até na segunda',210,202,28,'f4eedc',KAL)))
plate('pl_guar',300,300,'f0e2bc',lambda im:(ImageDraw.Draw(im).ellipse((30,30,270,270),fill=C('2f7a4a')),text(im,'GUARANÁ',150,122,54,'f4eedc',LIL,maxw=215),text(im,'JABUTI',150,180,54,'f2c23a',LIL,maxw=190)))
plate('pl_nao',420,200,'f4eedc',lambda im:(border(im,10,8,'a8281c',20),text(im,'NÃO EMPRESTO',210,66,56,'a8281c',CON,maxw=350),text(im,'FERRAMENTA',210,126,60,'20241f',STN,maxw=350),text(im,'nem peça',210,172,26,'20241f',KAL)))
plate('pl_ferv',420,200,'d9a21c',lambda im:(text(im,'SERVIÇO BEM FEITO',210,66,50,'20241f',CON,maxw=350),text(im,'NÃO TEM PRESSA',210,130,54,'8c2216',STN,maxw=350)))
for i,(n,c1,c2) in enumerate((('07','f4eedc','20241f'),('20','ef7a26','f8f4e8'),('43','8fc8df','1d3b52'),('78','1d3b52','f8f4e8'))):
    im=Image.new('RGBA',(256,256),C('f4eedc' if i else 'a8281c')); ImageDraw.Draw(im).ellipse((14,14,242,242),fill=C(c1),outline=C(c2),width=8); text(im,n,128,128,150,c2,STN); DC.append(('num%d'%i,wear(im,.45).convert('RGB')))
def ad(name,cr,bg,bg2,head,sub,foot,hc,tone=None,flip=False,rays=None,w=512,h=720):
    im=grad(w,h,bg,bg2); d=ImageDraw.Draw(im); cx,cy=w/2,h*.56
    if rays:
        L=Image.new('RGBA',(w,h)); q=ImageDraw.Draw(L)
        for i in range(0,24,2): a0,a1=[math.radians(k*15) for k in (i,i+1)]; q.polygon([(cx,cy),(cx+1200*math.cos(a0),cy+1200*math.sin(a0)),(cx+1200*math.cos(a1),cy+1200*math.sin(a1))],fill=C(rays,120))
        im=Image.alpha_composite(im,L); d=ImageDraw.Draw(im)
    a=car(cr,int(w*.94),flip,tone); sh=Image.new('RGBA',(w,h)); ImageDraw.Draw(sh).ellipse((40,cy+a.height*.36,w-40,cy+a.height*.56),fill=(20,16,12,120)); im=Image.alpha_composite(im,sh.filter(ImageFilter.GaussianBlur(9))); im.alpha_composite(a,(int(w*.03),int(cy-a.height*.5)))
    text(im,head,w/2,90,92,hc,LIL,maxw=w-70,stroke=2,sc=hc,shadow=('201a16',5)); text(im,sub,w/2,168,40,'2a2420' if tone or bg>'9' else 'f4eedc',KAL,maxw=w-80); d=ImageDraw.Draw(im); d.rectangle((0,h-92,w,h),fill=C(hc)); text(im,foot,w/2,h-46,40,'f6eed8',CON,maxw=w-60); border(im,0,14,'f4ecd8'); im=wear(im,.35,False,120); DC.append((name,im.convert('RGB')))
ad('ad_fusca','fusca','f3d9a0','e9b86a','O TEIMOSO','pega no tranco, pega no amor','ANDA ATÉ SEM VOCÊ PEDIR','b5331f',rays='fff1c9')
ad('ad_opala','opala','2b5d6e','183844','SEIS CILINDROS','e um só pensamento','CONSULTE O POSTO ANTES','c8862a')
ad('ad_kombi','kombi','efe2c0','d8c08c','CABE TUDO','a feira, a banda e a sogra','DO CARRETO AO CASAMENTO','1f5f55',tone=('1f5f55','f6ecd0'),flip=True)
ad('ad_cg','cg','e8dcc0','d9a56a','125 MOTIVOS','para chegar antes do almoço','FAZ 50 COM UM LITRO E UM SANTO','a8281c',rays='f7e9c6')
ad('ad_gp','opala','7fc3dd','f4e9cc','GRANDE PRÊMIO','VILA IPÊ  ·  12 DE OUTUBRO','ENTRADA: 1 KG DE ALIMENTO','c4501c')
ad('ad_puma','puma','1a1c28','3a1a2a','MADRUGADA','encontro no estacionamento, 23h','SEM BARULHO (MENTIRA)','c8322a')
# calendar, chalk price board
im=grad(420,600,'f6efdc','f0e6cb'); a=car('kombi',360); im.paste(Image.new('RGBA',(420,250),C('9cc3bd')),(0,0)); ImageDraw.Draw(im).rectangle((0,200,420,250),fill=C('8a7a5c')); im.alpha_composite(a,(30,60)); text(im,'AUTOPEÇAS RAPOSO',210,30,40,'a8281c',CON,maxw=380); text(im,'JANEIRO',210,292,42,'a8281c',CON)
for i,q in enumerate('DSTQQSS'): text(im,q,50+i*53,328,28,'5a5248',CON)
for k in range(31): i=(k+4); x,y=50+i%7*53,366+i//7*44; text(im,str(k+1),x,y,32,'a8281c' if i%7==0 else '2a2622',CON)
DC.append(('calend',wear(im,.3,False).convert('RGB')))
# graffiti pieces for the street style
def graf(name,word,w,h,c1,c2,line,bg='2a2d36',rot=3,sub=None):
    n=noise(w,h,90); g=np.array(C(bg)[:3],float); im=Image.fromarray((g*(.8+.4*n[...,None])).clip(0,255).astype(np.uint8)).convert('RGBA')
    for i in range(26): x,y,r=rnd.randint(0,w),rnd.randint(int(h*.1),h),rnd.randint(int(h*.05),int(h*.24)); L=Image.new('RGBA',im.size); ImageDraw.Draw(L).ellipse((x-r,y-r,x+r,y+r),fill=C(rnd.choice([c1,c2,line]),44)); im=Image.alpha_composite(im,L.filter(ImageFilter.GaussianBlur(r*.35)))
    M=Image.new('RGBA',(w,h)); f=F(BLK,h*.58); W=sum(f.getlength(ch)*.86 for ch in word); x=w/2-W/2; k=min(1,(w*.86)/W); x=w/2-W*k/2
    for lay in range(4):
        q=x
        for i,ch in enumerate(word):
            G=Image.new('RGBA',(int(h*1.2),int(h*1.2))); d=ImageDraw.Draw(G); o=(h*.6,h*.6); st={0:26,1:18,2:7,3:0}[lay]; col={0:'f2f2ee',1:'0e1016',2:'0e1016',3:c1}[lay]
            if lay==1:
                for z in range(1,16): d.text((o[0]+z,o[1]+z),ch,font=f,fill=C(line),stroke_width=9,stroke_fill=C(line),anchor='mm')
            d.text(o,ch,font=f,fill=C(col),stroke_width=int(st*h/420),stroke_fill=C(col),anchor='mm')
            if lay==3: m=G.getchannel('A'); a=np.asarray(grad(G.width,G.height,c1,c2,'ffffff' if i%3==1 else None).convert('RGB')); G=Image.fromarray(np.dstack([a,np.asarray(m)])); d=ImageDraw.Draw(G); d.ellipse((o[0]-h*.13,o[1]-h*.22,o[0]-h*.09,o[1]-h*.15),fill=(255,255,255,230))
            G=G.rotate([7,-5,4,-8,6][i%5],Image.BICUBIC); G=G.resize((max(1,int(G.width*k)),G.height)); M.alpha_composite(G,(int(max(0,q+f.getlength(ch)*.43*k-G.width/2)),int(max(0,h*.46-G.height/2+[6,-10,4,-4][i%4]))),(0,int(max(0,G.height/2-h*.46)))); q+=f.getlength(ch)*(.95 if len(word)<4 else .86)*k
    d=ImageDraw.Draw(M)
    for i in range(9): x0=rnd.randint(int(w*.12),int(w*.88)); y0=int(h*.68); d.line((x0,y0,x0,y0+rnd.randint(20,int(h*.24))),fill=C(rnd.choice([c1,line]),220),width=5)
    im.alpha_composite(M)
    if sub: text(im,sub,w*.72,h*.9,h*.13,'f2f2ee',KAL,rot=rot)
    DC.append((name,im.convert('RGB')))
graf('graf_graxa','GRAXA',1200,460,'ff4a3c','ffb02e','1b4fd0',sub='vila ipê · 98')
graf('graf_v8','V8',560,460,'46b4ff','2a5cf0','d8322a')
graf('graf_torque','TORQUE',1200,460,'4fc0ff','1f55e0','e0382e',rot=2,sub='turno da noite')
# neutral info boards for the clean style
im=Image.new('RGBA',(600,420),C('f4f6f7')); text(im,'TORQUE DE APERTO',40,54,52,'22616c',CON,'lm')
for i,(a,b) in enumerate((('Roda','110 Nm'),('Vela','25 Nm'),('Bujão do cárter','35 Nm'),('Cabeçote','40 Nm + 90°'),('Biela','30 Nm + 90°'))): text(im,a,40,126+i*56,42,'2c343a',CON,'lm'); text(im,b,560,126+i*56,42,'35a0b0',CON,'rm'); ImageDraw.Draw(im).rectangle((40,152+i*56,560,154+i*56),fill=C('cfd6da'))
DC.append(('info_torque',im.convert('RGB')))
im=grad(600,420,'dfe6ea','b9c4ca'); a=car('monza',520); im.alpha_composite(a,(40,120)); text(im,'revisão em dia',300,60,52,'22616c',CON); DC.append(('info_carro',im.convert('RGB')))
im=Image.new('RGBA',(420,300),C('35a0b0')); text(im,'5S',90,150,150,'f4f6f7',BLK); 
for i,q in enumerate(('separar','arrumar','limpar','manter','repetir')): text(im,q,200,56+i*47,40,'f4f6f7',CON,'lm')
DC.append(('info_5s',im.convert('RGB')))
# signs of the house and the garage: neutral and kawaii
def wood(w,h,t,sub,col,bg='c99a62',name=''):
    a=noise(w,h*6,40).reshape(h*6,w)[::6][:h]; g=np.array(C(bg)[:3],float); im=Image.fromarray((g*(.78+.35*a[...,None])).clip(0,255).astype(np.uint8)).convert('RGBA'); border(im,8,5,'4a2f1c',16); return im
im=wood(256,64,'','','').resize((768,192)); DC.append(('madeira',im.convert('RGB')))
# ---------------------------------------------------------------- packing
def pack(items,W,name,cells,mn=1024):
    y=x=rh=0; pos=[]
    for n,im in sorted(items,key=lambda q:-q[1].height):
        if x+im.width>W: x=0; y+=rh+6; rh=0
        pos.append((n,im,x,y)); x+=im.width+6; rh=max(rh,im.height)
    H=mn if W==2048 else y+rh
    while H<y+rh: H*=2
    A=Image.new('RGB',(W,H),(120,112,100))
    for n,im,x,y in pos:
        A.paste(im.resize((im.width+4,im.height+4)),(max(0,x-2),max(0,y-2))); A.paste(im,(x,y)); cells.append((name+'/'+n,x+1,H-y-im.height+1,x+im.width-1,H-y-1,W,H))
    p=os.path.join(R,'Assets/Resources/Props/'+name); A.resize((2048,H if W==2048 else 2048),Image.LANCZOS).save(p+'_d.jpg',quality=94); print(name,W,H,y+rh)
    if name=='v_deco': Image.new('RGB',(8,8),(255,150,0)).save(p+'_arm.png')
    else: Image.new('RGB',(8,8),(255,120,0)).save(p+'_arm.png')
cells=[]; pack(S,2048,'v_sign',cells); pack(DC,2780,'v_deco',cells)
with open(os.path.join(R,'Assets/Scripts/World/VisualCells.cs'),'w',newline='\r\n',encoding='utf8') as f:
    f.write('using UnityEngine;\n\n/// UV rectangles of the pictures of the workshop styles (written by Tools/visual_art.py): added to the ones of DecorCells.\npublic static class VisualCells\n{\n    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Add()\n    {\n        var u = DecorCells.Uv;\n')
    for n,x0,y0,x1,y1,W,H in cells: f.write('        u["%s"] = new Vector4(%.5ff, %.5ff, %.5ff, %.5ff);\n'%(n,x0/W,y0/H,x1/W,y1/H))
    f.write('    }\n}\n')
# ---------------------------------------------------------------- floor paint: the original keeps its paw prints for the Kawaii look
ov=Image.open(os.path.join(R,'Assets/Resources/Tex/w_shop_over.bytes')); mk=Image.open(os.path.join(R,'Assets/Resources/Tex/w_shop_mask.bytes')).convert('RGB'); o=np.asarray(ov,float).copy(); m=np.asarray(mk,float).copy(); H,W=o.shape[:2]
r,g,b=o[...,0],o[...,1],o[...,2]; mx,mn_=o[...,:3].max(-1),o[...,:3].min(-1); pink=(r>150)&(r-g>45)&(b-g>10); grow=np.asarray(Image.fromarray((pink*255).astype(np.uint8)).filter(ImageFilter.MaxFilter(7)))>0; low=np.asarray(ov.resize((W//24,H//24),Image.BOX).resize((W,H),Image.BICUBIC),float)
teal=(b-r>40)&(g-r>40); yel=(r>140)&(r-b>90)&(g>90)
def save(n,o,m): Image.fromarray(o.clip(0,255).astype(np.uint8)).save(os.path.join(R,'Assets/Resources/Tex/%s_over.bytes'%n),format='PNG'); Image.fromarray(m.clip(0,255).astype(np.uint8)).save(os.path.join(R,'Assets/Resources/Tex/%s_mask.bytes'%n),format='PNG')
def clean():
    q=o.copy(); k=grow; q[k]=np.array([58,52,46,0]); lo=np.asarray(Image.fromarray(o[...,3].astype(np.uint8)).filter(ImageFilter.MedianFilter(9)).filter(ImageFilter.GaussianBlur(6)),float); q[k,3]=np.minimum(lo[k],70); mm=m.copy(); ks=np.asarray(Image.fromarray((k*255).astype(np.uint8)).resize(mk.size))>0; mm[ks]=[76,0,0]; return q,mm
def recol(q,sel,h,al=1.): c=np.array(C(h)[:3],float); l=(q[...,:3].max(-1)/235)[...,None]; q[sel,:3]=(c*(.75+.25*l))[sel]; q[sel,3]*=al
q,mm=clean(); yy,xx=np.mgrid[0:H,0:W]; stain=np.clip((noise(W,H,170)-.52)*2.6,0,1)*105; blk=q[...,3]<stain; q[blk,:3]=[44,38,32]; q[...,3]=np.where(blk,stain,q[...,3]); recol(q,teal&~grow,'2f6b5c'); save('w_mec',q,mm)
q,mm=clean(); recol(q,teal&~grow,'ef7a26'); recol(q,yel&~grow,'f6f2e4'); lane=(xx>W*.695)&(xx<W*.755)&(yy>H*.36); save('w_corrida',q,mm)
q,mm=clean(); recol(q,teal&~grow,'1f55d8'); recol(q,yel&~grow,'d8322a'); save('w_rua',q,mm)
q,mm=clean(); keep=(teal|yel)&~grow; q[~keep,3]*=.12; recol(q,teal&~grow,'35a8ba'); recol(q,yel&~grow,'e9eef0'); q[keep,3]=np.maximum(q[keep,3],200); mm[...,1]*=.35; save('w_limpa',q,mm)
