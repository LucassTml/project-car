"""Printed things of the shops of v13: shutter paintings, posters, boards, price strips, labels, plain colours. python Tools/loja13_art.py (before and after loja13_models.py, which adds colours to Tools/loja13_sw.json).
Writes Resources/Props/w_loja13_d.png + _arm.png and Text/loja13.txt (cell uv). 2048 px, the last 256 rows are plain colours of 32 px."""
import json,math,os,random
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); F=R+'/Assets/Resources/Fonts/'; S=2048
im=Image.new('RGB',(S,S),'#888'); arm=Image.new('RGB',(S//4,S//4),(255,130,0)); D=ImageDraw.Draw(im); A=ImageDraw.Draw(arm); uv={}
FN={'L':'LilitaOne-Regular.ttf','K':'Kalam-Bold.ttf','B':'BarlowCondensed-Bold.ttf','M':'MPLUSRounded1c-Black.ttf','S':'SairaStencilOne-Regular.ttf','T':'SpecialElite-Regular.ttf','C':'SairaCondensed-SemiBold.ttf'}
def font(n,s): return ImageFont.truetype(F+FN[n],int(s))
def cell(n,x,y,w,h,ro=.5,me=0): uv[n]=((x+.6)/S,1-(y+h-.6)/S,(x+w-.6)/S,1-(y+.6)/S); A.rectangle([x//4,y//4,(x+w)//4-1,(y+h)//4-1],fill=(255,int(ro*255),int(me*255)))
def fit(d,t,f,w,h,mx=200):
    s=mx
    while s>6:
        b=d.multiline_textbbox((0,0),t,font=font(f,s),spacing=2,align='center')
        if b[2]-b[0]<=w and b[3]-b[1]<=h: break
        s-=1
    return font(f,s)
def put(d,cx,cy,t,f,w,h,col,st=None,mx=200,sw=3): d.multiline_text((cx,cy),t,font=fit(d,t,f,w,h,mx),fill=col,anchor='mm',align='center',spacing=2,stroke_width=sw if st else 0,stroke_fill=st)
def worn(T,seed,k=26):
    q=np.random.RandomState(seed); w,h=T.size; n=np.asarray(Image.fromarray((q.rand(h//14+2,w//14+2)*255).astype('uint8')).resize((w,h),Image.BICUBIC)).astype(float)/255; a=np.asarray(T).astype(float); a=a*(1-.16*(n[...,None]>.72)*n[...,None])+(n[...,None]-.5)*k*.5; return Image.fromarray(a.clip(0,255).astype('uint8'))
X=lambda d,p,c:d.polygon(p,fill=c)
def pic(w,h,bg): T=Image.new('RGB',(w,h),bg); return T,ImageDraw.Draw(T)
# ---------- 8 painted roller shutters 512 x 256: every one is a small piece of street art, the slats are drawn over it ----------
def sh_onca():
    T,d=pic(512,256,'#1f5a56'); d.ellipse([150,20,370,250],fill='#e8a13a')
    for x in (165,310): d.ellipse([x,10,x+50,64],fill='#e8a13a'); d.ellipse([x+12,22,x+38,52],fill='#5a2a14')
    q=random.Random(4)
    for i in range(46):
        a=q.uniform(0,6.28); r=q.uniform(60,104); x=260+math.cos(a)*r; y=135+math.sin(a)*r*1.02; s=q.uniform(5,11); d.ellipse([x-s,y-s*.8,x+s,y+s*.8],outline='#4a1f10',width=4)
    d.ellipse([200,140,320,236],fill='#f6dfb0')
    for x in (208,284): d.ellipse([x,92,x+34,122],fill='#f7f2d8'); d.ellipse([x+11,96,x+24,120],fill='#14201c')
    X(d,[(240,152),(280,152),(260,176)],'#2a1410'); d.line([260,176,260,196],fill='#2a1410',width=4); d.arc([228,176,260,212],20,170,fill='#2a1410',width=4); d.arc([260,176,292,212],10,160,fill='#2a1410',width=4); put(d,74,210,'RUÍNA\nCREW','S',120,70,'#f6dfb0'); put(d,440,206,'93','S',110,70,'#e85a2a'); return T
def sh_fusca():
    T,d=pic(512,256,'#e8c477'); d.ellipse([330,24,440,134],fill='#e2632b'); X(d,[(0,170),(120,96),(230,160),(360,90),(512,172),(512,256),(0,256)],'#2f6f66'); d.rectangle([0,206,512,256],fill='#4a4640'); d.pieslice([120,96,330,262],180,360,fill='#b3322a'); d.rounded_rectangle([92,160,362,214],26,fill='#b3322a'); d.pieslice([160,116,226,212],180,360,fill='#cfe6ea'); d.pieslice([222,116,296,212],180,360,fill='#cfe6ea')
    for x in (120,274): d.ellipse([x,176,x+64,240],fill='#1c1c1e'); d.ellipse([x+18,194,x+46,222],fill='#d8d8d0')
    [d.line([0,230+i*0,40+i*90,230],fill='#f2d23a',width=4) for i in (1,)]; put(d,430,190,'segue\na estrada','K',150,70,'#fff4d8'); return T
def sh_onda():
    T,d=pic(512,256,'#f1e4c4')
    for i,c in enumerate(['#d9482b','#ec7a2e','#f0b23c','#2f8f83','#1f5a76']): d.ellipse([-40+i*26,20+i*30,360-i*20,420-i*20],fill=c)
    d.ellipse([140,150,330,340],fill='#f1e4c4'); put(d,412,92,'NÃO\nPARE','S',170,130,'#1f5a76'); put(d,412,200,'(mentira, é proibido parar)','B',180,40,'#d9482b'); return T
def sh_flores():
    T,d=pic(512,256,'#23405c'); q=random.Random(9)
    for i in range(11):
        x=30+i*46; y=q.randint(60,190); d.line([x,256,x,y],fill='#5fa05a',width=6); r=q.randint(18,30); c=q.choice(['#f0b23c','#e2632b','#f4ead0','#d9482b'])
        for k in range(8): a=k*.785; d.ellipse([x+math.cos(a)*r-r*.55,y+math.sin(a)*r-r*.55,x+math.cos(a)*r+r*.55,y+math.sin(a)*r+r*.55],fill=c)
        d.ellipse([x-r*.5,y-r*.5,x+r*.5,y+r*.5],fill='#6b3a1c'); [d.ellipse([x+s*18-14,220+s*8,x+s*18+14,232+s*8],fill='#5fa05a') for s in (-1,1)]
    return T
def sh_preco():
    T,d=pic(512,256,'#f2c12e'); d.rectangle([0,0,512,54],fill='#b3261c'); put(d,256,28,'SAPATARIA DO CACÁ','L',470,44,'#fff2cf'); put(d,256,116,'MEIA SOLA  •  SALTO  •  COSTURA','B',470,40,'#3a1c10'); put(d,256,176,'pronto na sexta','K',330,60,'#b3261c'); put(d,256,232,'(não diz qual)','B',300,28,'#3a1c10'); X(d,[(30,150),(92,150),(120,200),(150,212),(150,226),(30,226)],'#6b3a1c'); d.rectangle([30,226,60,240],fill='#2a1410'); return T
def sh_geo():
    T,d=pic(512,256,'#ece2cb'); c=['#1f5a56','#e2632b','#f0b23c','#23405c','#b3322a']; q=random.Random(3)
    for j in range(4):
        for i in range(8):
            x,y=i*64,j*64; k=q.randint(0,3); a,b=q.sample(c,2)
            if k==0: d.pieslice([x-64,y-64,x+64,y+64],0,90,fill=a)
            elif k==1: d.rectangle([x,y,x+63,y+63],fill=a); d.ellipse([x+12,y+12,x+52,y+52],fill=b)
            elif k==2: X(d,[(x,y),(x+64,y),(x,y+64)],a); X(d,[(x+64,y+64),(x+64,y),(x,y+64)],b)
            else: d.pieslice([x,y,x+128,y+128],180,270,fill=a)
    return T
def sh_aluga():
    T,d=pic(512,256,'#8d979b'); d.rectangle([116,44,396,204],fill='#f6f2e2'); d.rectangle([124,52,388,196],outline='#b3261c',width=6); put(d,256,98,'ALUGA-SE','L',240,60,'#b3261c'); put(d,256,154,'tratar na padaria\n(perguntar pela Yuki)','B',240,52,'#2a2a2a')
    q=random.Random(2); [put(d,q.randint(40,470),q.choice([24,230]),q.choice(['TOCA','ZN','LIXO?','K7','Bia+Zé','AP 1.8']),'K',90,40,q.choice(['#23405c','#b3322a','#1c1c1e']),None,34) for i in range(7)]; return T
def sh_foguete():
    T,d=pic(512,256,'#1c2a3e'); q=random.Random(7); [d.ellipse([x,y,x+3,y+3],fill='#fff4d8') for x,y in [(q.randint(0,511),q.randint(0,200)) for i in range(70)]]; d.ellipse([-60,190,570,420],fill='#e2632b'); d.ellipse([380,20,460,100],fill='#f4ead0'); d.ellipse([400,40,418,58],fill='#d8cba8'); T2=Image.new('RGBA',(300,120),(0,0,0,0)); e=ImageDraw.Draw(T2); e.rounded_rectangle([60,30,230,90],30,fill='#f0b23c'); e.polygon([(200,30),(290,60),(200,90)],fill='#b3322a'); e.polygon([(60,30),(20,0),(90,30)],fill='#2f8f83'); e.polygon([(60,90),(20,120),(90,90)],fill='#2f8f83'); e.ellipse([150,42,186,78],fill='#cfe6ea'); e.polygon([(60,40),(0,60),(60,80)],fill='#fff2a8'); T2=T2.rotate(28,expand=True,resample=Image.BICUBIC); T.paste(T2,(110,10),T2); put(d,110,226,'marte tem vaga?','K',200,40,'#fff4d8'); return T
for i,f in enumerate([sh_onca,sh_fusca,sh_onda,sh_flores,sh_preco,sh_geo,sh_aluga,sh_foguete]):
    T=worn(f().filter(ImageFilter.GaussianBlur(.5)),i+20); a=np.asarray(T).astype(float); y=(np.arange(256)%13)/13; l=np.where(y<.13,.50,.80+.24*np.sin(y*np.pi)-.10*y); T=Image.fromarray((a*l[:,None,None]).clip(0,255).astype('uint8')); x,yy=i%4*512,i//4*256; im.paste(T,(x,yy)); cell('porta%d'%i,x,yy,512,256,.55,.15)
# ---------- posters 192 x 256 (row 512) ----------
def poster(i,n,f,ro=.45): T,d=pic(192,256,'#f2ead6'); f(d); im.paste(T,(i%10*192,512+i//10*256)); cell(n,i%10*192,512+i//10*256,192,256,ro)
def p_corte(d):
    d.rectangle([0,0,192,256],fill='#efe6d0'); put(d,96,24,'CORTES','L',170,34,'#1f3f77')
    for k in range(6):
        x,y=20+k%2*84,48+k//2*66; d.ellipse([x+14,y+10,x+54,y+58],fill='#d8a27a'); [d.pieslice([x+10,y+2,x+58,y+44],180,360,fill='#2a1a12') if k%3==0 else d.rectangle([x+14,y+2,x+54,y+20],fill='#3a2418') if k%3==1 else d.ellipse([x+4,y-4,x+64,y+34],fill='#1c1410')]; d.text((x+30,y+58),'n.%d'%(k+1),font=font('B',12),fill='#1f3f77')
def p_navalha(d): d.rectangle([0,0,192,256],fill='#1f3f77'); put(d,96,56,'BARBA\nCABELO\nE BIGODE','L',160,90,'#f2ead6'); d.rounded_rectangle([40,150,150,166],6,fill='#d8dde0'); d.rounded_rectangle([30,168,120,184],6,fill='#8c2f1f'); put(d,96,222,'desde 1968','K',150,40,'#f0b23c')
def p_treino(d): d.rectangle([0,0,192,256],fill='#f0b23c'); d.ellipse([66,40,126,100],fill='#1c1c1e'); d.rounded_rectangle([50,96,142,200],20,fill='#1c1c1e'); d.rectangle([10,66,182,76],fill='#6a6a6a'); [d.rectangle([x,40,x+14,102],fill='#b3261c') for x in (6,172)]; d.line([60,110,30,72],fill='#1c1c1e',width=18); d.line([132,110,162,72],fill='#1c1c1e',width=18); put(d,96,228,'SÓ MAIS UMA','S',170,34,'#b3261c')
def p_agua(d): d.rectangle([0,0,192,256],fill='#cfe6ea'); d.ellipse([58,86,134,170],fill='#2f7fa8'); X(d,[(96,30),(60,110),(132,110)],'#2f7fa8'); put(d,96,212,'BEBA ÁGUA\nentre uma série\ne uma desculpa','B',170,70,'#1f3f57')
def p_racao(d): d.rectangle([0,0,192,256],fill='#e8a13a'); d.ellipse([46,54,146,150],fill='#8a5228'); X(d,[(50,90),(30,40),(84,62)],'#6b3a1c'); X(d,[(142,90),(162,40),(108,62)],'#6b3a1c'); [d.ellipse([x,88,x+14,104],fill='#1c1410') for x in (72,106)]; d.ellipse([84,112,108,128],fill='#1c1410'); put(d,96,200,'RAÇÃO\nVIRA-LATA PREMIUM','L',176,70,'#3a1c10')
def p_mega(d): d.rectangle([0,0,192,256],fill='#0f7a43'); put(d,96,40,'MEGA','L',150,60,'#ffffff'); [d.ellipse([18+k%3*54,84+k//3*50,62+k%3*54,128+k//3*50],fill='#f2c12e') for k in range(6)]; [put(d,40+k%3*54,105+k//3*50,s,'B',30,30,'#1c1c1e') for k,s in enumerate(['04','11','18','23','37','59'])]; put(d,96,220,'R$ 87\nMILHÕES','L',170,60,'#f2c12e')
def p_acai(d): d.rectangle([0,0,192,256],fill='#3a1a56'); d.pieslice([30,70,162,200],0,180,fill='#f0b23c'); d.ellipse([30,112,162,158],fill='#5a2a7a'); [d.ellipse([52+k*18,116+k%2*12,70+k*18,134+k%2*12],fill=c) for k,c in enumerate(['#f2d23a','#d9482b','#f2d23a','#d9482b','#f4ead0'])]; put(d,96,40,'AÇAÍ 500 ml','L',170,44,'#c9f27a'); put(d,96,224,'granola não conta\ncomo salada','B',170,46,'#f2ead6')
def p_onda(d): d.rectangle([0,0,192,256],fill='#f0b23c'); d.ellipse([60,36,132,108],fill='#e2632b'); d.pieslice([-60,90,170,320],180,330,fill='#1f5a76'); d.pieslice([0,120,150,300],180,330,fill='#cfe6ea'); put(d,110,226,'ALOHA, UAI','L',150,40,'#fff2cf')
def p_peixe(d):
    d.rectangle([0,0,192,256],fill='#23405c'); put(d,96,26,'PESCADOS','L',170,34,'#f2ead6')
    for k,(n,c) in enumerate([('TAINHA','#9fb0bd'),('PARGO','#d98a7a'),('ROBALO','#b8b088'),('NAMORADO','#7fa0b0')]): y=56+k*48; d.ellipse([20,y,120,y+30],fill=c); X(d,[(112,y+15),(144,y),(144,y+30)],c); d.ellipse([34,y+8,42,y+16],fill='#14181c'); put(d,150,y+36,n,'B',70,16,'#f0b23c')
def p_oferta(d): d.rectangle([0,0,192,256],fill='#f7dc3a'); d.rectangle([0,0,192,64],fill='#c92f2f'); put(d,96,32,'OFERTA','L',170,50,'#fff2a8'); put(d,96,120,'TOMATE\nR$ 6,99','L',170,90,'#c92f2f'); put(d,96,204,'(era R$ 6,98)','K',170,44,'#1c1c1e')
def p_perfume(d): d.rectangle([0,0,192,256],fill='#e9efe6'); d.rectangle([66,90,126,190],fill='#2f9f5a'); d.rectangle([84,64,108,90],fill='#c9a050'); put(d,96,34,'Eau de Oficina','K',170,40,'#1f5a36'); put(d,96,224,'notas de graxa\ne madressilva','B',160,44,'#1f5a36')
def p_tv(d): d.rectangle([0,0,192,256],fill='#23305c'); d.rounded_rectangle([26,60,166,166],12,fill='#5a3a22'); d.rounded_rectangle([38,70,130,156],14,fill='#9fd8d0'); [d.ellipse([140,78+k*24,156,94+k*24],fill='#d8c8a0') for k in range(3)]; put(d,96,32,'EM CORES!','L',170,44,'#f0b23c'); put(d,96,212,'24 polegadas\n24 parcelas','B',160,56,'#f2ead6')
def p_sofa(d): d.rectangle([0,0,192,256],fill='#e2d2b0'); d.rounded_rectangle([24,96,168,150],14,fill='#b3322a'); d.rounded_rectangle([16,120,176,172],12,fill='#8c2420'); put(d,96,44,'LIQUIDA\nTUDO','L',170,70,'#5a2a14'); put(d,96,214,'12x de quase nada','K',170,50,'#5a2a14')
def p_cera(d): d.rectangle([0,0,192,256],fill='#c92f2f'); d.ellipse([36,70,156,190],fill='#f2c12e'); d.ellipse([48,82,144,178],fill='#1c1c1e'); put(d,96,130,'CERA\nTUBARÃO','L',84,60,'#f2ead6'); put(d,96,36,'BRILHO QUE CEGA','B',176,40,'#f2ead6'); put(d,96,224,'(use óculos)','K',150,36,'#f2ead6')
def p_sabao(d): d.rectangle([0,0,192,256],fill='#2f7fa8'); q=random.Random(5); [d.ellipse([x,y,x+r,y+r],outline='#e8f6fa',width=3) for x,y,r in [(q.randint(0,170),q.randint(50,240),q.randint(10,44)) for _ in range(20)]]; put(d,96,34,'XAMPU\nAUTOMOTIVO','L',176,56,'#ffffff'); d.rounded_rectangle([64,100,128,210],10,fill='#f2c12e'); d.rectangle([82,82,110,100],fill='#c92f2f'); put(d,96,154,'5 L','L',54,40,'#c92f2f')
def p_sorvete(d): d.rectangle([0,0,192,256],fill='#cfe9e2'); X(d,[(62,126),(130,126),(96,226)],'#d8a050'); [d.ellipse([a,b,a+56,b+56],fill=c) for a,b,c in [(50,84,'#f4ead0'),(86,84,'#6b3a1c'),(68,46,'#e8a13a')]]; put(d,96,24,'SÓ HOJE: CALOR','L',176,32,'#1f6f66')
def p_ferram(d): d.rectangle([0,0,192,256],fill='#e07b2a'); put(d,96,40,'QUEM MEDE\nDUAS VEZES','L',176,60,'#fff4e0'); d.rectangle([20,110,172,140],fill='#f2c12e'); [d.line([24+k*10,110,24+k*10,120 if k%5 else 130],fill='#1c1c1e',width=2) for k in range(15)]; put(d,96,204,'corta uma e\nreclama só três','B',170,70,'#3a1c10')
def p_revista(d): d.rectangle([0,0,192,256],fill='#e2632b'); put(d,96,32,'AUTO & AVESSO','S',180,40,'#fff2cf'); d.rounded_rectangle([30,130,162,180],16,fill='#1f5a56'); d.pieslice([54,90,140,176],180,360,fill='#1f5a56'); [d.ellipse([x,160,x+34,194],fill='#1c1c1e') for x in (40,118)]; put(d,96,224,'teste: 0 a 100\nem 3 semanas','B',170,46,'#fff2cf')
PS=dict(corte=p_corte,navalha=p_navalha,treino=p_treino,agua=p_agua,racao=p_racao,mega=p_mega,acai=p_acai,onda=p_onda,peixe=p_peixe,oferta=p_oferta,perfume=p_perfume,tv=p_tv,sofa=p_sofa,cera=p_cera,sabao=p_sabao,sorvete=p_sorvete,ferram=p_ferram,revista=p_revista)
for i,(k,f) in enumerate(PS.items()): poster(i,'c_'+k,f)
# ---------- boards 256 x 192 (row 1024) ----------
def board(i,n,bg,fr,title,rows,f='K',c1='#f2ead6',c2='#f0b23c'):
    T,d=pic(256,192,fr); d.rectangle([8,8,247,183],fill=bg); put(d,128,28,title,'L',220,30,c2); k=len(rows)
    for j,(a,b) in enumerate(rows): y=54+j*(124/k); d.text((22,y),a,font=font(f,min(20,96/k)),fill=c1); d.text((234,y),b,font=font(f,min(20,96/k)),fill=c2,anchor='ra')
    im.paste(T,(i%8*256,1024+i//8*192)); cell(n,i%8*256,1024+i//8*192,256,192,.7)
G='#22302a'; board(0,'q_barba',G,'#7a4a2c','PREÇOS',[('Corte','25'),('Barba','18'),('Bigode','10'),('Conselho','grátis')]); board(1,'q_acai','#3a1a56','#c9f27a','AÇAÍ',[('300 ml','12'),('500 ml','18'),('Balde','49'),('Arrepend.','0')],'B'); board(2,'q_loteria','#f6f2e2','#1f6fb5','RESULTADOS',[('Mega','04 11 18 23 37 59'),('Quina','07 22 31 48 70'),('Bicho','capivara')],'B','#1c1c1e','#1f6fb5'); board(3,'q_pet',G,'#c98a4b','BANHO E TOSA',[('Pequeno','35'),('Médio','50'),('Grande','70'),('Gato bravo','consulte')]); board(4,'q_obra','#e07b2a','#3a1c10','HOJE NA OBRA',[('Cimento 50 kg','42'),('Areia m3','95'),('Tijolo un.','0,99'),('Paciência','em falta')],'B','#fff4e0','#fff4e0'); board(5,'q_peixe','#23405c','#f2ead6','DO DIA',[('Tainha kg','28'),('Camarão kg','55'),('Moqueca p/2','68'),('Pirão','incluso')]); board(6,'q_gelo','#cfe9e2','#1f6f66','SABORES',[('Milho verde','6'),('Coco','6'),('Brigadeiro','7'),('Surpresa','5')],'K','#1f3f3a','#b3322a'); board(7,'q_surf',G,'#e0701f','ALUGUEL',[('Prancha / h','25'),('Long / h','35'),('Aula','60'),('Tombo','grátis')])
board(8,'q_lava','#1f3f57','#f2c12e','LAVA-RÁPIDO',[('Ducha','15'),('Completa','35'),('Com cera','60'),('Motor','reze')],'B'); board(9,'q_treino','#1c1c1e','#f0b23c','HOJE: PERNA',[('Agachar','4x12'),('Leg press','4x15'),('Panturrilha','5x20'),('Escada','boa sorte')]); board(10,'q_tv','#1f2f4f','#f0b23c','CONSERTOS',[('Rádio','30'),('TV','80'),('Videogame','50'),('Coração','a combinar')],'B')
board(11,'q_borr','#1c1c1e','#2f3f8f','SERVIÇOS',[('Remendo','20'),('Balancear','15 cada'),('Rodízio','30'),('Calibrar','grátis')],'B')
# jackpot display, calendar, clock, open signs, floor stickers
T,d=pic(512,192,'#101412'); put(d,256,44,'MEGA ACUMULADA','B',470,44,'#3fe07a'); put(d,256,120,'R$ 87.000.000','S',480,90,'#ffb020'); im.paste(T,(1024,1216)); cell('painel_led',1024,1216,512,192,.3)
T,d=pic(192,192,'#f6f2e2'); d.rectangle([0,0,192,48],fill='#b3261c'); put(d,96,24,'OFICINA DO VOVÔ','B',180,30,'#fff2cf'); [put(d,16+k%7*27,66+k//7*26,str(k+1),'B',22,20,'#b3261c' if k%7==0 else '#2a2a2a',None,18) for k in range(31)]; im.paste(T,(1536,1216)); cell('folhinha',1536,1216,192,192,.7)
T,d=pic(192,192,'#f4f0e4'); d.ellipse([2,2,189,189],fill='#2a2c30'); d.ellipse([14,14,177,177],fill='#f6f2e2'); [d.line([95+math.sin(k*.5236)*66,95-math.cos(k*.5236)*66,95+math.sin(k*.5236)*76,95-math.cos(k*.5236)*76],fill='#1c1c1e',width=5) for k in range(12)]; d.line([95,95,128,66],fill='#1c1c1e',width=7); d.line([95,95,84,34],fill='#1c1c1e',width=5); im.paste(T,(1728,1216)); cell('relogio',1728,1216,192,192,.4)
# ---------- strips of price tags 512 x 32 (row 1408), 8 of them; product labels 128 x 128 (row 1536) ----------
q=random.Random(1)
for i in range(8):
    x,y=i%4*512,1408+i//4*32; D.rectangle([x,y,x+511,y+31],fill=['#e9e2cf','#f2c12e','#dfe4e4','#e9e2cf'][i%4])
    for k in range(6): a=x+10+k*84; big=q.random()<.25; D.rectangle([a,y+3,a+62,y+28],fill='#c92f2f' if big else '#ffffff'); D.text((a+31,y+16),'%d,%s'%(q.choice([2,3,4,5,7,9,12,18,24]),q.choice(['99','49','90','50'])),font=font('B',22),fill='#fff2a8' if big else '#1c1c1e',anchor='mm')
    cell('preco%d'%i,x,y,512,32,.6)
def lab(i,n,bg,fg,t,sub='',f='L',band=None):
    x,y=i%16*128,1472+i//16*128; T,d=pic(128,128,bg)
    if band: d.rectangle([0,84,128,128],fill=band)
    put(d,64,50 if sub else 64,t,f,116,66,fg); sub and put(d,64,104,sub,'B',116,28,'#ffffff' if band else fg); im.paste(T,(x,y)); cell(n,x,y,128,128,.45)
for i,a in enumerate([('l_cimento','#d8d2c2','#1f5a76','CIMENTO\nTATU','50 kg','S','#1f5a76'),('l_cal','#f4f0e4','#b3322a','CAL','20 kg','L','#b3322a'),('l_tinta','#f4f0e4','#e2632b','TINTA\nARARA','18 L','L','#e2632b'),('l_tinta2','#f4f0e4','#1f5a76','TINTA\nARARA','látex','L','#1f5a76'),('l_racao','#c98a3a','#fff4d8','VIRA\nLATA','15 kg','L','#7a3a1c'),('l_gato','#2f6f66','#fff4d8','GATO\nBRAVO','8 kg','L','#1c3f3a'),('l_areia','#cfd8da','#23405c','AREIA\nLIMPA','4 kg','L'),('l_xampu','#2f7fa8','#ffffff','XAMPU\nAUTO','neutro','L','#c92f2f'),('l_cera','#c92f2f','#f2c12e','CERA\nTUBARÃO','pasta','L','#1c1c1e'),('l_pneu','#1c1c1e','#f2f2ea','PRETI\nNHO','pneu','L','#c92f2f'),('l_vidro','#9fd0dc','#1f3f57','LIMPA\nVIDRO','500 ml','L'),('l_gelo','#1f6fa8','#ffffff','GELO','em cubos','L'),('l_carvao','#1c1c1e','#e2632b','CARVÃO\nBRASA','5 kg','L','#b3261c'),('l_isca','#2f8f83','#fff4d8','ISCA\nVIVA','ou quase','L'),('l_picole','#f2c12e','#b3261c','PICO\nLÉ','','L'),('l_sal','#f4f0e4','#23405c','SAL\nGROSSO','churrasco','L','#b3261c'),
 ('l_whey','#1c1c1e','#f0b23c','MONS\nTRÃO','whey','S'),('l_remedio','#f4f6f2','#2f9f5a','+','genérico','M','#2f9f5a'),('l_perfume','#e9dcc0','#5a3a1c','Lavanda\nda Vó','','K'),('l_xarope','#7a2f1f','#fff4d8','XAROPE','tosse','L'),('l_fralda','#cfe6ea','#1f5a76','FRALDA\nTURMA','G','L','#1f5a76'),('l_som','#2a2c30','#f0b23c','STEREO\n2000','','S'),('l_game','#23305c','#e2632b','MASTER\nBIT','','S'),('l_prego','#8a6a44','#fff4d8','PREGO\n17x27','','S'),('l_parafina','#f2ead6','#1f5a76','PARA\nFINA','água fria','L'),('l_perigo','#f2c12e','#1c1c1e','!\nCUIDADO','','S'),('l_extintor','#c92f2f','#ffffff','ABC','','S'),('l_leite','#e6eef0','#23405c','LEITE\nMIMOSA','','L'),('l_suco','#e8a13a','#fff4d8','SUCO','manga','L','#2f6f3a'),('l_pao','#d8a860','#5a2a14','PÃO','fresco','L'),('l_empurre','#1f6f56','#f2ead6','EMPURRE','(ou puxe)','L'),('l_visa','#f4f0e4','#23405c','ACEITAMOS\nCHEQUE','menos o seu','B','#b3261c')]): lab(i,*a)
# ---------- skins 128 x 128 (row 1728 .. 1791 is half) ----------
def skin(i,n,a,ro,me=0): T=Image.fromarray(a.clip(0,255).astype('uint8')); T=T.resize((128,64)); im.paste(T,(i*128,1728)); cell(n,i*128,1728,128,64,ro,me)
yy,xx=np.mgrid[0:128,0:128]; rs=np.random.RandomState(4); C=lambda h:np.array([int(h[i:i+2],16) for i in (0,2,4)],float); g=np.sin(yy*.5+np.sin(xx*.05)*3)*.5+.5; mix=lambda a,b,k:C(a)*(1-k[...,None])+C(b)*k[...,None]
skin(0,'s_pinho',mix('c89a62','a87840',g),.6); skin(1,'s_mogno',mix('6b3a22','4a2414',g),.45); hole=((xx%16-8)**2+(yy%16-8)**2<9).astype(float); skin(2,'s_furos',mix('c8a878','4a3420',hole),.7); skin(3,'s_xadrez',mix('b9bfc2','8f979b',(((xx+yy)//8%2)*((xx-yy)//8%2)).astype(float)),.4,.7); skin(4,'s_gelo',mix('e8f4f8','b8d4e0',rs.rand(128,128)),.25); skin(5,'s_areia',mix('d8bc8a','b89460',rs.rand(128,128)),.95); skin(6,'s_tijolo',mix('b8552f','d8c8b0',((yy%16<2)|((xx+(yy//16%2)*16)%32<2)).astype(float)),.85); skin(7,'s_malha',mix('3a4a4c','7a8a8c',((xx%8<2)|(yy%8<2)).astype(float)),.6); skin(8,'s_teclas',mix('d8d4c8','2a2c30',((xx%16<3)|(yy%21<4)).astype(float)),.5); skin(9,'s_couro',mix('8c2a20','6b1c16',rs.rand(128,128)*.6),.35); skin(10,'s_brita',mix('9a968c','6f6b62',rs.rand(128,128)),.95); skin(11,'s_vinil',mix('1c1c20','3a3c42',(np.hypot(xx-64,yy-64)%6<2).astype(float)),.3)
# ---------- swatches ----------
P=R+'/Tools/loja13_sw.json'; sw=json.load(open(P)) if os.path.exists(P) else []; print('colours',len(sw))
for i,(h,ro,me) in enumerate(sw): x,y=i%64*32,1792+i//64*32; D.rectangle([x,y,x+31,y+31],fill='#'+h); A.rectangle([x//4,y//4,x//4+7,y//4+7],fill=(255,int(ro*255),int(me*255)))
im.save(R+'/Assets/Resources/Props/w_loja13_d.png'); arm.save(R+'/Assets/Resources/Props/w_loja13_arm.png'); open(R+'/Assets/Resources/Text/loja13.txt','w',newline='\n').write('\n'.join(k+' '+' '.join('%.5f'%v for v in u) for k,u in uv.items())); print(len(uv),'cells')
im.resize((1400,1400),Image.LANCZOS).save(os.environ.get('PV','loja13_pv.jpg'))
