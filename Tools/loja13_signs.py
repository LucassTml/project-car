"""Signs over the shops of v13, every one built: enamel plate, painted planks, letter boxes, neon tubes, light box. blender -b --factory-startup -P Tools/loja13_signs.py, then python Tools/loja13_art.py. Origin: middle of the lower edge, back at y = 0. The second line stays text in the game (it is translated)."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from loja13_kit import *
reset(); FD=ROOT+'/Assets/Resources/Fonts/'; FN=dict(L='LilitaOne-Regular.ttf',B='BarlowCondensed-Bold.ttf',S='SairaStencilOne-Regular.ttf',T='SpecialElite-Regular.ttf',K='Kalam-Bold.ttf',M='MPLUSRounded1c-Black.ttf',C='SairaCondensed-SemiBold.ttf',P='PatrickHand-Regular.ttf'); fonts={}
def word(s,f,w,h,x,y,z,depth,c,tube_=0,glow=False,res=2):
    """text that fits in w x h around x,z; back at y"""
    cu=bpy.data.curves.new('t','FONT'); cu.body=s; cu.size=1; cu.resolution_u=res; cu.align_x='CENTER'; cu.space_character=1.04
    if f not in fonts: fonts[f]=bpy.data.fonts.load(FD+FN[f])
    cu.font=fonts[f]
    if tube_: cu.fill_mode='NONE'; cu.bevel_resolution=0
    t=bpy.data.objects.new('t',cu); bpy.context.scene.collection.objects.link(t); bpy.context.view_layer.update(); bb=t.bound_box; W=bb[6][0]-bb[0][0]; H=bb[6][1]-bb[0][1]; k=min(w/W,h/H); cu.size=k
    if tube_: cu.bevel_depth=tube_
    else: cu.extrude=depth/2
    bpy.context.view_layer.update(); me=bpy.data.meshes.new_from_object(t.evaluated_get(bpy.context.evaluated_depsgraph_get())); bb=t.bound_box; mx=(bb[0][0]+bb[6][0])/2; my=(bb[0][1]+bb[6][1])/2; bpy.data.objects.remove(t); o=bpy.data.objects.new('t',me); bpy.context.scene.collection.objects.link(o)
    o.data.transform(Matrix.Translation((x,y-(tube_ or depth/2),z))@Matrix.Rotation(math.radians(90),4,'X')@Matrix.Translation((-mx,-my,0))); shade(o,30); flat(o,c); return lite(o) if glow else o
H=1.08
def enamel(w,s,f,bg,fg): return [P(w,.03,H,0,-.045,0,bg,.012),U([(-w/2+.05,-.062,.05),(w/2-.05,-.062,.05),(w/2-.05,-.062,H-.05),(-w/2+.05,-.062,H-.05),(-w/2+.05,-.062,.05)],.012,fg),word(s,f,w-.45,.52,0,-.06,.67,.014,fg),[Y(.022,.02,x,-.066,z,'steel',rot=(90,0,0),s=8) for x in [-w/2+.12+i*(w-.24)/max(1,round(w/3)) for i in range(round(w/3)+1)] for z in(.11,H-.11)],P(w*.96,.03,.06,0,-.015,.2,'iron'),P(w*.96,.03,.06,0,-.015,.8,'iron')]
def planks(w,s,f,bg,fg): return [[P(w-abs(((i*37)%5)-2)*.05,.035,H/4-.012,(((i*53)%5)-2)*.02,-.04-(i%2)*.006,i*H/4,bg,.008) for i in range(4)],[P(.07,.02,H-.04,x,-.07,.02,'iron',.004) for x in(-w/2+.28,w/2-.28)],[Y(.02,.02,x,-.085,z,'steel',rot=(90,0,0),s=6) for x in(-w/2+.28,w/2-.28) for z in(.14,.41,.68,.95)],word(s,f,w-1.1,.54,0,-.064,.68,.03,fg)]
def boxes(w,s,f,bg,fg,edge='dgrey'): return [P(w,.05,H,0,-.02,0,bg,.01),P(w-.3,.03,.035,0,-.06,.52,'steel',0),P(w-.3,.03,.035,0,-.06,.82,'steel',0),word(s,f,w-.5,.58,0,-.075,.68,.09,edge),word(s,f,w-.5,.58,0,-.165,.68,.008,fg),P(w,.07,.05,0,-.035,H-.02,edge,.006),P(w,.07,.04,0,-.035,-.01,edge,.006)]
def neon(w,s,f,bg,fg): return [P(w,.07,H,0,-.035,0,bg,.015),P(w-.1,.012,H-.1,0,-.073,.05,'gloss',0),word(s,f,w-.6,.55,0,-.076,.68,.006,fg),word(s,f,w-.6,.55,0,-.088,.68,0,'white',.011,True),[lite(U([(-w/2+.12,-.1,z),(w/2-.12,-.1,z)],.011,'white')) for z in(.1,H-.1)],[P(.05,.05,.05,s2*(w/2-.1),-.09,z-.025,'black',.004) for s2 in(-1,1) for z in(.1,H-.1)]]
def light(w,s,f,bg,fg): return [P(w,.2,H,0,-.1,0,'steel',.02),P(w-.08,.012,H-.08,0,-.202,.04,bg,0),word(s,f,w-.45,.54,0,-.208,.68,.012,fg),[P(.012,.004,H-.1,x,-.21,.05,'grey',0) for x in ([-w/4,w/4] if w>8 else [0])] if 0 else None]
ST=dict(e=enamel,p=planks,c=boxes,n=neon,l=light)
for l in '''padaria|p|11.3|Padaria Estrela|K|s_mogno .7|ffe6a8:.5:0
bar|e|11.3|Bar do Zé|L|yel|7c2420:.35:0
ipe|l|11.3|Conveniência Ipê|C|cream|petrol
akemi|c|8.7|AutoPeças Akemi|S|14403d:.4:.1|yel
borracharia|e|9.3|Borracharia do Rafa|B|navy|yel
barbearia|e|6.3|Barbearia do Nelson|B|cream|blue
irmaos|p|10.9|Mercadinho Dois Irmãos|L|green|cream
loterica|l|6.9|Lotérica Boa Sorte|M|1f6fb5:.3:0|f2d23a:.35:0
acai|c|7.3|Açaí da Praia|L|3a1a56:.4:0|lime
pet|p|8.3|Pet Shop Caramelo|P|7a4422:.6:0|ffe6a8:.5:0
construtor|e|10.3|Casa do Construtor|S|orange|cream
convmar|l|8.3|Conveniência do Mar|B|sky|cream
surf|p|8.3|Surf do Lucas|K|lwood|petrol
sorveteria|c|7.3|Sorveteria Polo Sul|L|e6eee2:.4:0|teal
peixaria|p|10.3|Peixaria Baiacu|S|navy|cream
mare|e|9.3|Mercadinho Maré Mansa|L|green|cream
farmacia|l|10.3|Farmácia Vida Longa|M|cream|green
turbo|n|12.3|Turbo & Cia|S|black|orange
cantina|p|10.3|Cantina da Nonna Ivete|K|dred|ffe6a8:.5:0
moveis|c|9.3|Móveis Bom Gosto|C|s_mogno .7|straw
flori|p|8.3|Floricultura Bem-me-quer|P|3f6a3a:.5:0|cream
eletronica|n|10.3|Eletrônica Faísca|M|navy|yel
karaoke|n|11.3|Karaokê Desafinados|L|1d1030:.3:0|5a4a8a:.4:0
academia|c|10.3|Academia Ferro Velho|S|black|yel
livraria|p|11.3|Livraria & Sebo Traça|K|5a2a4a:.5:0|ffe6a8:.5:0
maofria|l|8.4|Lotérica Mão Fria|M|sky|cream
tesoura|c|8.4|Salão Tesoura Louca|P|cream|dred
caca|p|8.4|Sapataria do Cacá|L|brown|yel
chan|e|8.4|Pastel do Chan|L|red|yel
otica|c|8.4|Ótica Vê Bem|C|cream|blue
zuzu|p|8.4|Armarinho Zuzu|K|teal|cream
xerox|e|8.4|Xerox & Cia|B|dgrey|cream
papelaria|n|8.4|Papelaria Caderno|M|black|orange'''.split('\n'):
    k,st,w,s,f,bg,fg=l.split('|'); fin('placa_'+k,ST[st](float(w),s,f,bg,fg))
finish('signs13',.05)
