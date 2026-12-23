"""Sponsor boards for the race track."""
import os,math
from PIL import Image,ImageDraw,ImageFont
H=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT=os.path.join(H,'Assets/Scripts/Track/Resources/trk'); F='C:/Windows/Fonts/'
B=[('ÓLEO ESCORREGÃO','20W50 • escorrega bem','1a1a22','ffc81e','impact.ttf'),('VELAS FAÍSCA CERTA','pegou de primeira','c81e2a','ffffff','ariblk.ttf'),('PNEUS CARECÃO','agora com borracha','f4f0e6','1c1c24','ariblk.ttf'),('AutoPeças Akemi','você precisa. ela tem.','5a1f7a','ffd6ef','georgiab.ttf'),('CASSINO DA SAKURA','a casa sempre sorri','8a1a5a','ffd98a','georgiab.ttf'),('BORRACHARIA DO RAFA','furou? rafou.','14402c','8affb0','impact.ttf'),('PASTEL TURBO','queijo • carne • 1.2 bar','ffb81e','a01818','ariblk.ttf'),('GUARANÁ CAPI','gelado feito capivara','1f8a3f','ffffff','ariblk.ttf'),('FLIPERAMA AKIHABARA','só mais uma ficha','241048','7af0ff','ariblk.ttf'),('ESCAPES RONCO BOM','o vizinho que lute','2a2a30','ff7a2a','impact.ttf'),('CAFÉ RETÍFICA','acorda até motor fundido','4a2a1a','ffe2b0','georgiab.ttf'),('OFICINA KAWAII','fundada pelo Vovô Tanaka','ff8fc0','5a1040','ariblk.ttf')]
im=Image.new('RGB',(2048,1020)); 
for i,(a,b,bg,fg,fn) in enumerate(B):
    w,h=1024,170; q=Image.new('RGB',(w,h),'#'+bg); d=ImageDraw.Draw(q); 
    for k in range(-2,14): d.polygon([(k*90,h),(k*90+36,h),(k*90+36+60,0),(k*90+60,0)],fill=tuple(int(x*.9+y*.1) for x,y in zip(Image.new('RGB',(1,1),'#'+bg).getpixel((0,0)),(255,255,255))))
    s=104
    while ImageFont.truetype(F+fn,s).getlength(a)>w-80: s-=2
    d.text((w/2,66),a,font=ImageFont.truetype(F+fn,s),fill='#'+fg,anchor='mm'); d.text((w/2,140),b,font=ImageFont.truetype(F+'arialbd.ttf',34),fill='#'+fg,anchor='mm'); d.rectangle([0,0,w-1,h-1],outline='#'+fg,width=6); im.paste(q,(i%2*1024,i//2*170))
im.resize((2048,1024)).save(os.path.join(OUT,'boards.png'))
