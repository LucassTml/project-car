"""Label and food atlas for the small goods: Resources/Props/w_goods_d.png + w_goods_arm.png + Text/goods.txt (cell uv). Run after goods.py (which writes Tools/goods_sw.json with the plain colours).
4096 px: rows 0-7 labels 512x256 (front on the left half, again on the right half), rows of food skins 256x256, 8 boards 512x512, 64 book spines, plain swatches."""
import json,math,os,random
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); F=R+'/Assets/Resources/Fonts/'; S=4096
im=Image.new('RGB',(S,S),'#888'); arm=Image.new('RGB',(S//8,S//8),(255,130,0)); D=ImageDraw.Draw(im); A=ImageDraw.Draw(arm); uv={}
def font(n,s): return ImageFont.truetype(F+{'L':'LilitaOne-Regular.ttf','K':'Kalam-Bold.ttf','B':'BarlowCondensed-Bold.ttf','M':'MPLUSRounded1c-Black.ttf','m':'MPLUSRounded1c-Medium.ttf'}[n],int(s))
def cell(name,x,y,w,h,ro=.5,me=0): uv[name]=(x/S+.0002,1-(y+h)/S+.0002,(x+w)/S-.0002,1-y/S-.0002); A.rectangle([x//8,y//8,(x+w)//8-1,(y+h)//8-1],fill=(255,int(ro*255),int(me*255)))
def fit(d,t,f,w,h,mx=200):
    s=mx
    while s>8:
        b=d.multiline_textbbox((0,0),t,font=font(f,s),spacing=0,align='center')
        if b[2]-b[0]<=w and b[3]-b[1]<=h: break
        s-=2
    return font(f,s)
def put(d,cx,cy,t,f,w,h,col,st=None,mx=200): d.multiline_text((cx,cy),t,font=fit(d,t,f,w,h,mx),fill=col,anchor='mm',align='center',spacing=0,stroke_width=3 if st else 0,stroke_fill=st)
def icon(d,k,x,y,r):
    e=lambda a,b,c,q,f,o=None:d.ellipse([x+a*r,y+b*r,x+c*r,y+q*r],fill=f,outline=o,width=3)
    p=lambda pts,f:d.polygon([(x+a*r,y+b*r) for a,b in pts],fill=f)
    if k=='orange': e(-.9,-.8,.9,1,'#f58a1f'); e(-.6,-.55,-.1,-.1,'#ffb45a'); p([(0,-.8),(.7,-1.2),(.5,-.6)],'#3f9a3a')
    elif k=='grape':
        for a,b in [(-.6,-.3),(0,-.3),(.6,-.3),(-.3,.2),(.3,.2),(0,.7)]: e(a-.35,b-.35,a+.35,b+.35,'#7a3fa8'); e(a-.2,b-.25,a,b-.05,'#b98ae0')
        p([(0,-.6),(.7,-1.1),(.4,-.4)],'#3f9a3a')
    elif k=='tomato': e(-.95,-.75,.95,1,'#d8301f'); e(-.6,-.5,-.1,-.1,'#ff7a60'); [p([(0,-.7),(math.cos(a)*.6,-.7+math.sin(a)*.35),(math.cos(a+.5)*.3,-.7+math.sin(a+.5)*.2)],'#2f8a34') for a in (0,1.2,2.4,3.6,4.8)]
    elif k=='corn': e(-.45,-1,.45,1,'#ffd23a'); [e(a*.25-.1,b*.25-.1,a*.25+.1,b*.25+.1,'#e8a81a') for a in (-1,0,1) for b in range(-3,4)]; p([(-.1,1.1),(-.9,-.2),(-.3,.3)],'#4fa03a'); p([(.1,1.1),(.9,-.2),(.3,.3)],'#4fa03a')
    elif k=='fish': e(-.8,-.45,.6,.45,'#8fb8d0'); p([(.4,0),(1.1,-.5),(1.1,.5)],'#6f98b4'); e(-.6,-.18,-.42,0,'#1a1a22')
    elif k=='wheat': [e(s*.35-.18,b-.2,s*.35+.18,b+.2,'#e0a63a') for s in (-1,1) for b in (-.8,-.35,.1)]; d.line([x,y-r,x,y+r],fill='#a8742a',width=5)
    elif k=='cup': d.rounded_rectangle([x-.7*r,y-.4*r,x+.5*r,y+.7*r],r*.25,fill='#fffaf0'); e(.3,-.2,.95,.4,None,'#fffaf0'); d.ellipse([x-.6*r,y-.5*r,x+.4*r,y-.25*r],fill='#4a2614'); [d.arc([x+a*r,y-1.1*r,x+(a+.25)*r,y-.6*r],90,270,fill='#fffaf0',width=4) for a in (-.4,0)]
    elif k=='drop': e(-.65,-.1,.65,1.0,'#4aa8e8'); p([(0,-1),(-.58,.2),(.58,.2)],'#4aa8e8'); e(-.4,.2,-.1,.6,'#c8ecff')
    elif k=='flame': e(-.6,-.1,.6,1,'#f2541f'); p([(0,-1.1),(-.58,.3),(.58,.3)],'#f2541f'); e(-.3,.35,.3,.95,'#ffd23a')
    elif k=='cross': d.rectangle([x-.3*r,y-.9*r,x+.3*r,y+.9*r],fill='#fff'); d.rectangle([x-.9*r,y-.3*r,x+.9*r,y+.3*r],fill='#fff')
    elif k=='bolt': p([(.2,-1.1),(-.7,.2),(-.05,.2),(-.25,1.1),(.7,-.25),(.05,-.25)],'#ffe23a')
    elif k=='heart': e(-.9,-.7,.05,.25,'#ff5f8a'); e(-.05,-.7,.9,.25,'#ff5f8a'); p([(-.85,0),(.85,0),(0,1)],'#ff5f8a')
    elif k=='cat': p([(-.8,-.3),(-.7,-1.1),(-.1,-.7)],'#fff6e8'); p([(.8,-.3),(.7,-1.1),(.1,-.7)],'#fff6e8'); e(-.85,-.8,.85,.8,'#fff6e8'); [e(s*.38-.1,-.15,s*.38+.1,.12,'#3a2a2a') for s in (-1,1)]; e(-.09,.18,.09,.32,'#ff7f9a')
    elif k=='star': p([(math.sin(i*math.pi/5)*(1 if i%2==0 else .42),-math.cos(i*math.pi/5)*(1 if i%2==0 else .42)) for i in range(10)],'#ffd84d')
    elif k=='gear': [d.regular_polygon((x,y,r),4,rotation=a,fill='#d6dbe0') for a in (0,30,60)]; e(-.35,-.35,.35,.35,'#3a3f48')
    elif k=='leaf': p([(-.9,.8),(-.6,-.5),(.9,-.9),(.6,.5)],'#4fae4a'); d.line([x-.9*r,y+.8*r,x+.7*r,y-.7*r],fill='#e6ffd8',width=4)
    elif k=='guarana': [ (e(a-.42,b-.42,a+.42,b+.42,'#d8281f'),e(a-.24,b-.24,a+.24,b+.24,'#fff'),e(a-.12,b-.12,a+.12,b+.12,'#1c1414')) for a,b in ((-.45,.3),(.45,.3),(0,-.45))]
    elif k=='choc': [d.rounded_rectangle([x+(a-.42)*r,y+(b-.42)*r,x+(a+.42)*r,y+(b+.42)*r],5,fill='#6a381c',outline='#8f5430',width=3) for a in (-.45,.45) for b in (-.45,.45)]
    elif k=='capy': e(-.9,-.45,.7,.8,'#a8703c'); e(.1,-.9,1,.15,'#b98048'); e(.55,-.6,.68,-.45,'#1a1010'); e(.25,-1.05,.45,-.8,'#8a5a2e')
    elif k=='cow': e(-.8,-.8,.8,.9,'#fff'); e(-.8,-.6,-.1,.1,'#2a2a30'); e(-.5,.25,.5,.95,'#ffb8c0'); [e(s*.35-.08,-.2,s*.35+.08,0,'#000' if s>0 else '#fff') for s in (-1,1)]; [e(s*.2-.07,.5,s*.2+.07,.65,'#a85a68') for s in (-1,1)]
    elif k=='pasta': [d.arc([x-r,y-r+i*r*.28,x+r,y+r*.6+i*r*.28],200,340,fill='#f0c050',width=8) for i in range(4)]
rn=random.Random(4)
L=r'''guarana|GUARANÁ\nKAWAII|o original da vila|1f8a3f|ffffff|d8281f|guarana|.3|.6
cola|Cola\nCapivara|sossego em lata|b81f2a|ffffff|ffe6a8|capy|.3|.6
cerveja|GELÔMETRO|pilsen da serra|f0c030|7a1f10|ffffff|star|.3|.6
laranja|Laranjinha\nZÉ|faz cócega no nariz|f58a1f|ffffff|2f8a34|orange|.3|.6
uva|UVA TURBO|1,2 bar de energia|3a1f6a|ffffff|c9f23a|bolt|.3|.6
agua|Serra Azul|água mineral|bfe6f8|1f5fa8|ffffff|drop|.3|0
leite|Estrelinha|leite integral|ffffff|2f6fc0|e85a6b|cow|.5|0
suco|Frutal|néctar de laranja|ffb52a|ffffff|2f8a34|orange|.45|0
cafe|CAFÉ\nBUZINA|torrado, moído, barulhento|5a2a16|ffe6b8|d8342c|cup|.45|0
extrato|da Nonna|extrato de tomate|c8281f|fff2c8|2f8a34|tomato|.4|.3
milho|Espiguinha|milho verde|2f8a3a|fff2a8|ffd23a|corn|.4|.3
sardinha|MARÉ BOA|sardinha em óleo|1f5f98|ffffff|ffd23a|fish|.35|.4
oleo|Solzinho|óleo de soja|f6cf3a|b3301f|ffffff|star|.3|0
azeitona|Caroço|azeitona verde|e8ecc8|3a5a1f|8fae3a|leaf|.4|0
geleia|Vovó Lurdes|geleia de morango|fff0f0|b81f3a|ff8fa8|heart|.4|0
arroz|PISTÃO|arroz agulhinha tipo 1|f4f7ff|1f4fa8|d8342c|gear|.5|0
feijao|Cambota|feijão carioca|8a3a1f|fff0d0|f0c050|wheat|.5|0
acucar|Doçura|açúcar refinado|dff0ff|2f6fc0|ff8fb8|heart|.5|0
massa|Lacinho|macarrão com ovos|2f5fb0|fff2c0|f0c050|pasta|.35|0
farinha|NEVADA|farinha de trigo|fff6e0|a8742a|c8302a|wheat|.6|0
cookie|CREC!|biscoito recheado|7a2f8f|ffffff|ffd23a|choc|.35|0
chips|Chip-Chop|batata ondulada|f5c51f|c02a1f|ffffff|flame|.3|0
trovao|TROVÃO|salgadinho de queijo|e8501f|fff2a8|2a1f3a|bolt|.3|0
pipoca|Estourinho|pipoca doce|e85a9a|ffffff|fff2a8|heart|.3|0
choco|Beijoca|chocolate ao leite|5a2a86|ffffff|ffd84d|choc|.25|.1
bala|Zum-Zum|balas de mel|ffd23a|6a3a10|ffffff|star|.35|0
cereal|MIAU-Os|cereal que ronrona|2f9fd8|ffffff|ff8f2a|cat|.55|0
achoc|Choco-Bem|achocolatado em pó|d8342c|fff6e0|6a381c|cup|.45|0
sabao|ESPUMÃO|lava até consciência|2f7fd8|ffffff|ffe23a|drop|.55|0
deterg|Brilhô|detergente neutro|bff2c0|1f7a3a|ffffff|drop|.25|0
shampoo|Cachos de Mel|shampoo hidratante|f2b0d0|7a2050|ffffff|heart|.3|0
pasta|Sorrisol|creme dental|ffffff|c8203a|2f9fd8|star|.45|0
dor|Dorsumiu|20 comprimidos|ffffff|1f5fa8|e85a2a|cross|.55|0
xarope|Tosse-Tchau|xarope sabor cereja|b81f3a|ffffff|ffd0d8|cross|.3|0
vitc|Vitamina C+|efervescente|f58a1f|ffffff|fff2a8|orange|.4|0
azia|Fogo Zero|antiácido|2fa86a|ffffff|d8ffe8|flame|.5|0
curativo|Dodói|curativos com gatinho|ff9fc0|ffffff|fff2f6|cat|.55|0
creme|Pele de Pêssego|creme para as mãos|ffe0c8|c85a3a|ff9f7a|heart|.35|0
pinga|Curva da Serra|cachaça ouro|e8d8a8|5a2a10|a8742a|wheat|.4|0
vinho|Nonna Ivete|vinho tinto de mesa|f6ecd8|7a1430|c8a04a|grape|.5|0
ketchup|KETCHUP|da Nonna|c8201a|ffffff|2f8a34|tomato|.3|0
mostarda|MOSTARDA|da brava|f2c21f|7a3a10|ffffff|flame|.3|0
motor|GIRABEM|20W50 mineral|1f3f8f|ffffff|ffb01f|gear|.35|0
tinta|CINTILA|tinta spray|e8e8f0|d8207a|2f9fd8|star|.3|.3
friozinho|Friozinho|aditivo de radiador|2fb0a0|ffffff|dffcf4|drop|.35|0
graxa|GRUDA|graxa de lítio|f0a01f|2a1a10|d8342c|gear|.4|.2
cola2|Pega-Dedo|cola instantânea|ffe23a|b81f1f|1f1f28|flame|.4|0
fusivel|FAÍSCA BOA|fusíveis e lâmpadas|24262e|ffd23a|d8342c|bolt|.55|0
turbo|SOPRA+|turbina T-38|16161c|ff7fb5|2fd0c8|bolt|.5|0
filtro|RESPIRA|filtro esportivo|d8281f|ffffff|16161c|gear|.5|0
racao|Caramelo|ração do vira-lata|e88b3a|fff6e6|5a2a10|heart|.5|0
adubo|Bem-me-quer|adubo de flor|3f8a3a|ffffff|ffb8d8|leaf|.5|0
pilha|Faisquinha|pilhas AA|1f2f7a|ffd23a|d8342c|bolt|.4|.2
radio|Som do Zé|rádio AM/FM|f0e6d0|2f3f8f|d8342c|star|.55|0
whey|PESADÃO|pó de força, baunilha|16161a|ffd23a|d8342c|flame|.35|0
sal|Marzinho|sal refinado|ffffff|1f5fa8|9fd0f0|fish|.5|0
fermento|Sobe-Sobe|fermento em pó|d8342c|ffffff|ffe23a|wheat|.4|.2
vela7|Fé e Luz|vela 7 dias|fff0d0|8a5a1f|ffd84d|flame|.5|0
incenso|Bom Astral|incenso de lavanda|6a4a9a|fff0ff|d8b8ff|leaf|.55|0
sorvete|Geladinho\nda Lu|picolé de manga|ff9f3a|ffffff|2fa0a0|heart|.4|0
panetone|Bolinha|bolo inglês|a83a5a|fff2d8|ffd84d|star|.5|0
papel|Nuvem|papel higiênico|d8f0ff|3f7fc0|ffffff|cat|.6|0
palito|Fininho|palitos de dente|c8302a|fff2c8|2f8a34|leaf|.6|0
caneta|Rabisco|caneta azul|2f5fd0|ffffff|ffd23a|star|.45|0'''.split('\n')
for i,l in enumerate(L):
    k,t,sub,bg,fg,ac,ic,ro,me=l.split('|'); t=t.replace('\\n','\n'); bg,fg,ac=['#'+c for c in (bg,fg,ac)]; x,y=i%8*512,i//8*256; T=Image.new('RGB',(512,256),bg); d=ImageDraw.Draw(T)
    for q in (0,256):
        c=q+108; st=i%4
        if st==0: d.ellipse([c-150,150,c+150,420],fill=ac)
        elif st==1: d.polygon([(q-20,190),(q+236,120),(q+236,256),(q-20,256)],fill=ac)
        elif st==2: d.rectangle([q,170,q+215,256],fill=ac); d.rectangle([q,160,q+215,165],fill=fg)
        else: d.ellipse([c-82,92,c+82,256],fill=ac)
        icon(d,ic,c,196 if st!=3 else 178,40); put(d,c,62,t,'L',196,92,fg,None if st else bg,84); put(d,c,132,sub,'B',190,26,fg,bg if st in(0,1,3) else None,26); put(d,c+66,238,'350 ml' if i<5 else 'cont. 1 un','B',70,18,fg,bg,18)
        d.rectangle([q+216,0,q+256,256],fill=bg); d.rectangle([q+219,14,q+253,110],fill='#fff')
        for b in range(12): d.text((q+222,18+b*7),'='*rn.randint(3,6),font=font('B',8),fill='#333')
        d.rectangle([q+219,190,q+253,236],fill='#fff'); [d.line([q+221+b*2.5,194,q+221+b*2.5,232],fill='#111',width=rn.choice((1,2))) for b in range(13)]
    im.paste(T,(x,y)); cell(k,x,y,512,256,float(ro),float(me))
# ---------- food and material skins, 256 px ----------
def noise(seed,oct=5,b=4):
    r=np.random.RandomState(seed); a=np.zeros((256,256))
    for o in range(oct): n=b*2**o; g=Image.fromarray((r.rand(n,n)*255).astype('uint8')).resize((256,256),Image.BICUBIC); a+=np.asarray(g)/255*.55**o
    a-=a.min(); return a/a.max()
def ramp(a,cols):
    c=np.array([[int(h[i:i+2],16) for i in(0,2,4)] for h in cols],float); t=np.clip(a,0,1)*(len(c)-1); i=np.minimum(t.astype(int),len(c)-2); f=(t-i)[...,None]; return Image.fromarray((c[i]*(1-f)+c[i+1]*f).astype('uint8'))
yy,xx=np.mgrid[0:256,0:256]/256.0-.5; rr=np.sqrt(xx**2+yy**2)*2; V=1-np.abs(yy)*2
def disc(a,b,m=1.0): return Image.composite(a,b,Image.fromarray(((rr<m)*255).astype('uint8')))
def dots(t,n,cols,r,seed=1,mr=.9,rot=False):
    d=ImageDraw.Draw(t); q=random.Random(seed)
    for _ in range(n):
        a=q.random()*6.28; m=math.sqrt(q.random())*mr*128; x,y=128+math.cos(a)*m,128+math.sin(a)*m; s=q.uniform(*r); d.ellipse([x-s,y-s*(.6 if rot else 1),x+s,y+s*(.6 if rot else 1)],fill='#'+q.choice(cols))
    return t
sk={}
sk['pao']=(ramp(noise(1)*.5+V*.5,['b8651f','d98a34','eeb765','f6d9a0']),.6); sk['salgado']=(ramp(noise(2,6,8),['9a4f14','c8782a','dc9a44','ecb868']),.45); sk['pastel']=(ramp(noise(3,5,6),['c88a30','dfaa50','efc878','f7dda0']),.4)
sk['queijo']=(ramp(noise(4,3),['f2c04a','f8d470','fbe29a']),.4); sk['pdq']=(ramp(noise(5,6,8)*.7+V*.3,['c8862a','e8b95a','f4d890']),.5); sk['bolo']=(ramp(noise(6,6,16),['5a2c14','6e3a1c','82481f']),.7); sk['f_massa']=(ramp(noise(7,5),['e8c070','f2d490','f8e2b0']),.6)
sk['carne']=(ramp(noise(8,6,10),['3a1c10','5a2c18','7a4024']),.5); sk['alface']=(ramp(noise(9,5),['3f8a2a','6ab83f','a8dc6a']),.4); sk['tomate']=(ramp(noise(10,3),['b81f14','d8301f','e85038']),.25); sk['f_laranja']=(ramp(noise(11,6,24),['e87a14','f58f24','f8a03a']),.4)
t=ramp(noise(12,4),['2f6a24','3f8430','2f6a24']); d=ImageDraw.Draw(t)
for i in range(8): d.line([(i*32+16+8*math.sin(j*.5+i),j*8) for j in range(33)],fill='#8fc860',width=9)
sk['melancia']=(t,.3); t=ramp(np.clip(1-rr,0,1)*3,['3f8430','e8f0c0','e8404a','e84a50']); sk['melcorte']=(dots(t,26,['1c1010'],(3,4),3,.6,True),.3)
t=ramp(noise(13,4),['c88a1f','e0a83a','c88a1f']); d=ImageDraw.Draw(t); [d.line([(a,0),(a+256*s,256)],fill='#7a5a14',width=4) for a in range(-256,512,32) for s in(-1,1)]; sk['abacaxi']=(t,.6)
sk['manga']=(ramp(noise(14,3)*.4+V*.6,['d84a1f','f08a2a','f8c03a','9abf3a']),.3); sk['folha']=(ramp(noise(15,5),['2f6a2a','4a8f38','6fb04a']),.45); sk['f_uva']=(ramp(noise(16,3),['4a1f5a','6a2f7a','8f4f9f']),.2)
base=ramp(noise(17,5),['d8a04a','e8b868','c88434']); t=disc(ramp(noise(18,4),['f2c860','f8dc90','e8902f']),base,.86); t=dots(t,18,['b8241c','c8342a'],(12,14),5,.72); sk['pizza']=(dots(t,40,['2f7a2a','1c1c1c','3f8a30'],(3,5),6,.75),.35)
def strands(c,n,seed):
    c=['#'+h for h in c]
    t=Image.new('RGB',(256,256),c[0]); d=ImageDraw.Draw(t); q=random.Random(seed)
    for _ in range(n): x,y,r,a=q.uniform(40,216),q.uniform(40,216),q.uniform(20,90),q.uniform(0,360); d.arc([x-r,y-r,x+r,y+r],a,a+q.uniform(60,200),fill=q.choice(c[1:]),width=6)
    return t
t=strands(['c89040','f0cc78','f8dc98','e0b458'],240,1); sk['espaguete']=(dots(t,24,['b8281c','c8402a'],(10,20),7,.42),.4); t=ramp(noise(19,4),['b8281c','c83a24','d8502f']); d=ImageDraw.Draw(t); q=random.Random(3)
for _ in range(60): x,y=q.uniform(10,246),q.uniform(10,246); d.rounded_rectangle([x-13,y-9,x+13,y+9],8,fill='#'+q.choice(['f4dc9a','f0d088','f8e4b0']),outline='#c89a50',width=2)
sk['nhoque']=(t,.4); sk['feijoada']=(dots(ramp(noise(20,4),['2a120c','40200f','52281a']),120,['5a2a1a','3a180e','7a3a24','2a100a'],(6,10),2,1.2,True),.25); sk['arroz_']=(dots(Image.new('RGB',(256,256),'#e8e2d2'),700,['ffffff','f6f0e2','fffaf0'],(3,6),2,1.4,True),.6)
sk['acai']=(ramp(noise(21,5),['2a0f38','3f1850','5a2a6a']),.25); t=dots(sk['acai'][0].copy(),26,['f4e0a0','f8ecc0'],(12,14),4,.75); sk['acaitop']=(dots(t,120,['c88a3a','e0a850'],(2,4),5,.6),.35); sk['cafe_']=(ramp(rr+noise(22,3)*.2,['3a1c0c','4a2410','8a5a30','6a3a1c']),.15)
sk['choco_']=(ramp(noise(23,3),['4a2412','5a2e18','6a3a20']),.3); sk['granulado']=(dots(ramp(noise(24),['3a1c0c','4a2614']),500,['2a1208','6a3a1c','5a2e14'],(3,5),3,1.4,True),.5); sk['creme_']=(ramp(noise(25,3),['f8ecd8','fff8ec']),.5); sk['morango']=(dots(ramp(noise(26,3),['c81f2a','d8303a','e84a4a']),90,['f8d870'],(2,3),4,1.4),.3)
sk['gelatina']=(ramp(V,['a85a10','d8882a','f0b04a']),.12); sk['salame']=(dots(ramp(noise(27,4),['7a1c1c','9a2a26','b03a30']),200,['f0d0c0','e8b8a8'],(3,7),6,1.4),.4); sk['madeira']=(ramp(np.abs(np.sin(xx*30+noise(28,4)*5))*.6+noise(29)*.4,['6a3f20','8a5830','a8703f']),.5); sk['madescura']=(ramp(np.abs(np.sin(xx*30+noise(28,4)*5))*.6+noise(29)*.4,['3a2012','4f2d1a','653c22']),.35)
sk['vime']=(ramp((np.sin(xx*100)*np.sign(np.sin(yy*100))+1)/2,['8a5a2a','c8944a','e0b470']),.7); sk['papel_']=(ramp(noise(30,6,16),['c8a070','d4b080','c09868']),.8); sk['jornal_']=(Image.new('RGB',(256,256),'#ece6d8'),.8); d=ImageDraw.Draw(sk['jornal_'][0]); put(d,128,28,'O KAWAII','L',240,46,'#222'); d.rectangle([16,60,150,150],fill='#8a8a86'); [d.line([16+(i%2)*124,162+i//2*8,126+(i%2)*114,162+i//2*8],fill='#777',width=3) for i in range(22)]; [d.line([160,62+i*9,240,62+i*9],fill='#777',width=3) for i in range(10)]
sk['ouro']=(ramp(noise(31,4),['b8862a','d8a83f','e8c060']),.3,.9); sk['aco']=(ramp(noise(32,6,16),['a8aeb4','b8bec4','c8ced4']),.3,.9); sk['cromo']=(ramp(noise(33,3),['d0d5da','dde2e6']),.12,1); sk['ferro']=(ramp(noise(34,6,16),['2a2c30','34373c','3e4248']),.5,.7); sk['borracha']=(ramp(noise(35,6,16),['1c1d20','26272b']),.75); sk['marmore']=(ramp(np.abs(noise(36,6)-.5)*3,['a8a49c','e8e4dc','f4f1ea']),.2); sk['tecidover']=(ramp((np.sin(xx*400)*np.sin(yy*400)+1)/2,['8a1424','a01c2c']),.85); sk['couro']=(ramp(noise(37,6,24),['2a1a14','3a241a','44291c']),.45); sk['cera']=(ramp(V,['f0dcb0','fff2d8']),.4)
t=Image.new('RGB',(256,256),'#f2efe6'); d=ImageDraw.Draw(t); [d.rectangle([a*64,b*64,a*64+63,b*64+63],fill='#c8302a') for a in range(4) for b in range(4) if (a+b)%2]; sk['xadrez']=(t,.8); t=Image.new('RGB',(256,256),'#c8302a'); d=ImageDraw.Draw(t); [d.rectangle([a*64+32,0,a*64+63,255],fill='#f8f4ea') for a in range(4)]; sk['listra']=(t,.6)
t=Image.new('RGB',(256,256),'#101418'); d=ImageDraw.Draw(t); put(d,128,84,'19:38','B',220,110,'#ff4a3a'); put(d,128,190,'SENHA 027','B',220,50,'#ffd23a'); sk['painel']=(t,.2); t=Image.new('RGB',(256,256),'#1f3f8f'); d=ImageDraw.Draw(t); put(d,128,50,'BANCO\nDA VILA','L',200,80,'#ffe6a8'); [d.rounded_rectangle([20,120+i*42,236,152+i*42],8,fill='#e8f0ff') for i in range(3)]; [put(d,128,136+i*42,s,'B',200,24,'#1f3f8f') for i,s in enumerate(['SAQUE','SALDO (coragem)','CHORAR'])]; sk['atm']=(t,.2)
for i,(k,v) in enumerate(sk.items()):
    x,y=i%16*256,2048+i//16*256; im.paste(v[0],(x,y)); cell(k,x,y,256,256,v[1],v[2] if len(v)>2 else 0)
assert len(sk)<=64,len(sk)
# ---------- boards 512 ----------
B=[('quadro_padaria','#22302a','PADARIA ESTRELA','Pão francês ...... 1\nPão de queijo .... 5\nCoxinha .......... 8\nSonho ............ 7\nCafé ............. 3','fornada às 7h e às 17h'),('quadro_cantina','#5a1a16','MENU DA NONNA','Nhoque da fortuna .. 24\nEspaguete ao sugo .. 22\nPizza da casa ...... 30\nPudim ............... 9','repetir é obrigatório'),('quadro_bar','#26201a','HOJE TEM','Pastel de feira ... 9\nTorresmo ......... 10\nCaldo de cana ..... 6\nCerveja gelada ... 10','fiado só pra quem tem 90 anos\nacompanhado dos pais'),('quadro_flor','#2f4a30','FLORES DO DIA','Rosa ............ 5\nGirassol ........ 6\nBuquê perdão ... 25\nBuquê desculpa\nmesmo ........... 60',''),('quadro_treino','#1a1a1e','TREINO DE HOJE','3x10 trocar pneu\n4x12 empurrar Fusca\n2x20 girar manivela\n1x tomar café','sem choro'),('quadro_farm','#e8fff0','DICA DO DIA','Beba água.\nDurma cedo.\nNão cheire\ngasolina.','a balança é grátis\n(a verdade também)'),('quadro_musica','#1d1030','TOP 5 DESAFINO','1. Evidente\n2. Fio de Escape\n3. Lua de Óleo\n4. Meu Fusca Fugiu\n5. Parabéns','nota máxima até hoje: 41'),('quadro_banco','#f6f0e0','TAXAS DE HOJE','Empréstimo .... 9,9%\nSorriso ....... grátis\nCafezinho ..... grátis\nPerder a senha . 12,00','aqui seu dinheiro\nnão enguiça')]
for i,(k,bg,t,b,s) in enumerate(B):
    x,y=i*512,3072; T=Image.new('RGB',(512,512),bg); d=ImageDraw.Draw(T); li=int(bg[1:3],16); c='#fff6e0' if li<140 else '#2a3a30'; c2='#ffd84d' if li<140 else '#c8302a'; d.rounded_rectangle([12,12,500,500],16,outline=c2,width=5); put(d,256,66,t,'L',450,72,c2); d.multiline_text((256,250),b,font=fit(d,b,'K',440,250,60),fill=c,anchor='mm',align='left',spacing=2); 
    if s: put(d,256,440,s,'K',430,76,c2,None,40)
    im.paste(T,(x,y)); cell(k,x,y,512,512,.8)
# ---------- 64 book spines ----------
bk=['O Carburador e o Mar','Dom Cambota','Memórias de um Opala','Vidas Turbo','Grande Serra','A Hora da Graxa','O Alienador','Capitães da Areia Fina','Quincas Biela','O Cortiço V8','Iracema 1.6','Macunaíma GT','Senhora Embreagem','O Guarani 4x4','Sagarana Diesel','A Moreninha Turbo']
for i in range(64):
    x,y=i*64,3584; q=random.Random(i); c=q.choice(['8c1f2a','1f4f7a','2f6a3f','c88a2a','5a2a6a','2a2a32','d8d0b8','a84a2a','1f7a7a','c85a7a']); li=int(c[:2],16); D.rectangle([x,y,x+63,y+255],fill='#'+c); f='#2a2018' if c=='d8d0b8' else '#ffe6b0'; [D.rectangle([x,y+a,x+63,y+a+5],fill=f) for a in (14,232)]; T=Image.new('RGB',(200,60),'#'+c); d=ImageDraw.Draw(T); put(d,100,28,bk[i%16],'B' if i%3 else 'K',194,44,f); im.paste(T.rotate(90,expand=True),(x+2,y+26)); cell('livro%d'%i,x,y,64,256,.6)
# ---------- swatches ----------
sw=json.load(open(R+'/Tools/goods_sw.json')) if os.path.exists(R+'/Tools/goods_sw.json') else []
for i,(h,ro,me) in enumerate(sw): x,y=i%64*64,3840+i//64*64; D.rectangle([x,y,x+63,y+63],fill='#'+h); A.rectangle([x//8,y//8,x//8+7,y//8+7],fill=(255,int(ro*255),int(me*255)))
im.save(R+'/Assets/Resources/Props/w_goods_d.png'); arm.save(R+'/Assets/Resources/Props/w_goods_arm.png'); open(R+'/Assets/Resources/Text/goods.txt','w',newline='\n').write('\n'.join(k+' '+' '.join('%.5f'%v for v in u) for k,u in uv.items())); print(len(uv),len(sw))
im.resize((1400,1400),Image.LANCZOS).save(os.environ.get('PV','goods_pv.jpg'))
