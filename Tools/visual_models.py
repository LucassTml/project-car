"""Furniture and signs of the workshop styles.  blender -b --factory-startup -P Tools/visual_models.py -- [names...] [preview=dir]"""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from bx import *
A=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []; PV=next((a[8:] for a in A if a.startswith('preview=')),None); A=[a for a in A if '=' not in a]
FD=os.path.join(ROOT,'Assets/Resources/Fonts/'); ALL={}
def model(f): ALL[f.__name__]=f; return f
ST='C=5b6268;s=.45;m=.6'; DK='C=26282b;s=.35'; CHR='C=cfd4d8;s=.85;m=1'; GRN='C=4f6b5c;s=.42;m=.1'; GRY='C=8d948c;s=.42;m=.15'; WD='P=wood_table_001;m=1.4;c=b98f68'; WDD='P=wood_table_001;m=1.4;c=7d5638'; LEA='C=6b3d24;s=.5'; CRM='C=e7dcc0;s=.45'; BRS='C=c39a48;s=.75;m=.9'; RUB='C=1b1b1c;s=.18'; PAP='C=f3efe2;s=.15'; RED='C=b5331f;s=.5'
def B(x0,x1,y0,y1,z0,z1,m,b=.004,rot=None): return box('b',((x0+x1)/2,(y0+y1)/2,(z0+z1)/2),(x1-x0,y1-y0,z1-z0),mat(m),bevel=b,rot=rot)
def T(pts,r,m,**k): return tube('t',pts,r,mat(m),**k)
def letters(s,size,m,depth,y,bevel=0):
    c=bpy.data.curves.new('l','FONT'); c.body=s; c.size=size; c.extrude=depth/2; c.bevel_depth=bevel; c.bevel_resolution=0; c.space_character=1.16; c.resolution_u=3; c.align_x='CENTER'; c.align_y='CENTER'; c.font=bpy.data.fonts.load(FD+'BarlowCondensed-Bold.ttf')
    t=bpy.data.objects.new('l',c); bpy.context.scene.collection.objects.link(t); bpy.context.view_layer.update(); me=bpy.data.meshes.new_from_object(t.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(t); o=bpy.data.objects.new('l',me); bpy.context.scene.collection.objects.link(o); o.data.transform(Matrix.Translation((0,y,.02))@Matrix.Rotation(math.pi/2,4,'X')); o.data.materials.clear(); o.data.materials.append(mat(m)); return o
def cushion(x0,x1,y0,y1,z0,z1,m,r=.05,puff=.02):
    o=box('c',((x0+x1)/2,(y0+y1)/2,(z0+z1)/2),(x1-x0,y1-y0,z1-z0),mat(m)); bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.subdivide_edges(bm,edges=bm.edges,cuts=7,use_grid_fill=True)
    s=((x1-x0)/2,(y1-y0)/2,(z1-z0)/2)
    for v in bm.verts:
        q=[v.co[i]/s[i] for i in range(3)]; c=Vector([max(-s[i]+r,min(s[i]-r,v.co[i])) for i in range(3)]); d=v.co-c
        if d.length>1e-6: v.co=c+d.normalized()*r
        big=2 if s[2]<=s[1] else 1; oth=[i for i in range(3) if i!=big]; v.co[big]+=math.copysign(puff*(1-q[oth[0]]**4)*(1-q[oth[1]]**4),q[big]) if abs(q[big])>.9 else 0
    bm.to_mesh(o.data); bm.free(); return shade(o,60)
# ------------------------------------------------------------------ signs over the door
@model
def v_frame():
    """steel frame for the painted board (9.2 x 1.1 m, board surface at y=0), rivets and four gooseneck lamps"""
    w,h=4.6,.55
    B(-w,w,.012,.05,-h,h,'C=3f4648;s=.35;m=.4',0)
    for s in (-1,1): B(-w-.05,w+.05,-.03,.07,s*h-.025,s*h+.025,ST,.006); B(s*w-.025,s*w+.025,-.03,.07,-h,h,ST,.006)
    for i in range(24):
        for s in (-1,1): ball('r',(-w+.1+i*(2*w-.2)/23,-.032,s*h),.022,mat(CHR),seg=8)
    for x in (-3.5,-1.18,1.18,3.5):
        T([(x,.05,h+.03),(x,-.05,h+.24),(x,-.32,h+.34),(x,-.58,h+.24),(x,-.62,h+.12)],.016,DK)
        cyl('p',(x,.03,h+.04),.05,.03,mat(DK),bevel=.004); lathe('s',(x,-.62,h-.05),[(.03,.17),(.05,.15),(.07,.11),(.16,.03),(.19,0),(.185,-.004),(.15,.03),(.06,.10)],mat('C=1f5f55;s=.6'),sides=24)
        lathe('i',(x,-.62,h-.052),[(.182,.0),(.15,.026),(.06,.095)],mat('C=efe8d6;s=.5'),sides=24); ball('b',(x,-.62,h-.02),(.075,.075,.09),mat('C=ffe2b0;s=.4;e=ffd08a;p=2.4;g=0'),seg=14)
@model
def v_letras():
    """clean style: lit white letters with metal sides, a thin accent line"""
    t=letters('OFICINA DO VOVÔ',.92,'C=f7fafb;s=.5;e=eef6ff;p=.85;g=0',.02,-.085); s=letters('OFICINA DO VOVÔ',.92,'C=9aa4aa;s=.7;m=.8',.07,-.03,.012); w=max(v.co.x for v in t.data.vertices)-min(v.co.x for v in t.data.vertices); k=min(1.18,8.6/w/1.12)
    for o in (t,s): o.data.transform(Matrix.Scale(k,4)); o.data.transform(Matrix.Diagonal((1.12,1,1,1)))
    B(-4.5,4.5,-.03,0,-.50,-.47,'C=57d8ea;s=.4;e=35c0d6;p=1.9;g=0',0)
STROKE={'O':[[(.5,0),(.18,.08),(0,.35),(0,.65),(.18,.92),(.5,1),(.82,.92),(1,.65),(1,.35),(.82,.08),(.5,0)]],'F':[[(.05,0),(.05,1),(.95,1)],[(.05,.53),(.75,.53)]],'I':[[(.5,0),(.5,1)]],'C':[[(.95,.2),(.72,.03),(.45,0),(.15,.12),(0,.4),(0,.6),(.15,.88),(.45,1),(.72,.97),(.95,.8)]],'N':[[(0,0),(0,1),(.95,0),(.95,1)]],'A':[[(0,0),(.5,1),(1,0)],[(.2,.36),(.8,.36)]],'D':[[(0,0),(0,1),(.45,1),(.85,.8),(.98,.5),(.85,.2),(.45,0),(0,0)]],'V':[[(0,1),(.5,0),(1,1)]]}
def neon(word,x,z,h,w,gap,m,y=-.05,r=.019):
    for ch in word:
        if ch==' ': x+=w*.7; continue
        c='O' if ch=='Ô' else ch; ww=w*(.25 if c=='I' else 1)
        for st in STROKE[c]: T([(x+p[0]*ww,y,z+p[1]*h) for p in st],r,m,smooth=c in 'OCD' and len(st)>6)
        if ch=='Ô': T([(x+w*.22,y,z+h*1.13),(x+w*.5,y,z+h*1.30),(x+w*.78,y,z+h*1.13)],r*.85,m,smooth=False)
        x+=ww+gap
    return x
@model
def v_neon():
    """street style: red neon name, blue rails, a crossed wrench"""
    R='C=ff3b30;s=.4;e=ff2a20;p=3.2;g=0'; BL='C=3f8cff;s=.4;e=2f7bff;p=3;g=0'; W0=(6*.44+.11+6*.17)
    neon('OFICINA',-4.05,-.30,.60,.38,.17,R); neon('DO',-.33,-.30,.42,.28,.14,BL); neon('VOVÔ',.85,-.30,.60,.40,.18,R)
    for z in (-.44,.50): T([(-4.3,-.05,z),(4.3,-.05,z)],.016,BL,smooth=False)
    for s in (-1,1): T([(s*4.3,-.05,-.44),(s*4.45,-.05,.03),(s*4.3,-.05,.50)],.016,BL)
    c=Vector((3.72,-.05,.03)) # wrench
    p=[(-.42,-.34),(-.34,-.42),(.16,.08),(.30,.05),(.42,.18),(.40,.34),(.27,.21),(.19,.23),(.17,.31),(.30,.44),(.14,.44),(.02,.31),(.05,.17),(-.42,-.34)]
    T([(c.x+a*.62,c.y,c.z+b*.62) for a,b in p],.015,'C=ffd84a;s=.4;e=ffc42a;p=2.4;g=0',smooth=False)
    for x in (-4.0,-2.9,-1.8,-.2,.9,2.1,3.0): B(x-.02,x+.02,-.03,.0,-.47,-.41,DK,0)
# ------------------------------------------------------------------ office furniture
@model
def v_mesa():
    """old steel desk with a worn wooden top; top at 0.765"""
    B(-1.2,1.2,-.4,.4,.725,.765,WDD,.008); B(-1.205,1.205,-.405,-.395,.722,.752,'C=8a8f86;s=.6;m=.7',.002)
    for s in (-1,1):
        x0,x1=(s*1.14,s*.70) if s<0 else (s*.70,s*1.14); B(x0,x1,-.35,.36,.09,.725,GRN,.008); 
        for i,(z0,z1) in enumerate(((.51,.70),(.31,.49),(.12,.29))): B(x0+.02,x1-.02,-.365,-.345,z0,z1,'C=587766;s=.45;m=.1',.006); B((x0+x1)/2-.07,(x0+x1)/2+.07,-.385,-.365,(z0+z1)/2+.02,(z0+z1)/2+.035,CHR,.003); B((x0+x1)/2-.045,(x0+x1)/2+.045,-.372,-.36,(z0+z1)/2-.045,(z0+z1)/2-.015,PAP,.001)
        for x in (x0+.04,x1-.04):
            for y in (-.31,.32): cyl('f',(x,y,.05),.018,.1,mat(ST))
    B(-.70,.70,.30,.33,.25,.725,GRN,.004)
    # blotter, paper trays, mug with pens, stapler, stamp, invoice spike
    B(-.42,.25,-.30,.10,.766,.772,'C=2e4a40;s=.2',.001); B(-.33,.0,-.25,.05,.7725,.7745,PAP,0,rot=(0,0,6)); 
    for k in range(2):
        z=.775+k*.075; B(-1.12,-.80,-.12,.32,z,z+.006,GRY,.001); [B(a,b,c,d,z,z+.04,GRY,.001) for a,b,c,d in ((-1.12,-1.114,-.12,.32),(-.806,-.80,-.12,.32),(-1.12,-.80,.314,.32))]; B(-1.10,-.82,-.10,.30,z+.006,z+.02+k*.008,PAP,.001)
        for x in (-1.117,-.803): 
            for y in (-.10,.30): cyl('l',(x,y,z+.04),.004,.075,mat(ST),sides=6) if k==0 else None
    lathe('m',(-.62,.22,.766),[(.036,0),(.04,.004),(.04,.095),(.036,.095),(.036,.008)],mat('C=e9e2cf;s=.6'),sides=20)
    for i,(c,a,b) in enumerate((('2456b8',.012,.008),('1b1b1c',-.014,.01),('b5331f',.0,-.014),('e0a520',.018,-.01))): T([(-.62+a*.6,.22+b*.6,.78),(-.62+a*2.1,.22+b*2.1,.905)],.004,'C=%s;s=.5'%c,smooth=False)
    B(.62,.66,-.22,-.08,.766,.80,RED,.008); cyl('s',(-.70,-.18,.772),.035,.012,mat(ST)); T([(-.70,-.18,.77),(-.70,-.18,.89)],.002,CHR,smooth=False)
    for i in range(4): B(-.76,-.64,-.21,-.14,.79+i*.012,.7915+i*.012,'C=%s;s=.1'%('f3efe2','e8d68a','cfe0e8','f3efe2')[i],0,rot=(0,0,i*13-15))
@model
def v_cadeira():
    """old swivel chair, brown leather, steel star foot"""
    for i in range(5): a=math.radians(90+i*72); T([(0,0,.12),(.17*math.cos(a),.17*math.sin(a),.10),(.29*math.cos(a),.29*math.sin(a),.07)],.017,ST); cyl('w',(.29*math.cos(a),.29*math.sin(a),.032),.032,.026,mat(RUB),rot=(90,0,math.degrees(a)),bevel=.004)
    cyl('c',(0,0,.24),.028,.26,mat(CHR)); cyl('c2',(0,0,.16),.042,.10,mat(ST)); B(-.13,.13,-.13,.13,.375,.40,ST,.004)
    cushion(-.25,.25,-.25,.24,.40,.50,LEA,.045,.018); T([(0,.18,.39),(0,.31,.42),(0,.33,.62),(0,.29,.80)],.016,ST); o=cushion(-.22,.22,.225,.30,.62,1.02,LEA,.036,.02)
    for x in (-.11,.0,.11):
        for z in (.74,.90): ball('b',(x,.216,z),.016,mat('C=4d2a18;s=.5'),seg=10)
    for s in (-1,1): T([(s*.20,-.02,.40),(s*.31,-.02,.42),(s*.32,-.02,.60),(s*.32,.12,.645),(s*.29,.27,.66)],.013,CHR); B(s*.32-.028,s*.32+.028,-.10,.14,.645,.672,WDD,.012)
@model
def v_armario():
    """pair of worn steel lockers with louvres, handles and stickers, helmet on top"""
    for k,x in enumerate((-.41,.01)):
        c=('C=5e7a6b;s=.42;m=.15','C=68806f;s=.42;m=.15')[k]; B(x,x+.40,-.24,.24,.06,1.82,c,.006); B(x+.012,x+.388,-.252,-.24,.09,1.79,c,.005)
        for z in (1.62,1.58,1.54,1.50,.30,.26,.22): B(x+.10,x+.30,-.262,-.250,z,z+.014,'C=43574c;s=.4;m=.2',.002,rot=(24,0,0))
        B(x+.33,x+.352,-.275,-.25,.95,1.08,CHR,.004); cyl('k',(x+.341,-.262,.90),.011,.02,mat(CHR),rot=(90,0,0),sides=12); B(x+.13,x+.27,-.256,-.251,1.40,1.45,PAP,0)
    for x in (-.38,.38):
        for y in (-.2,.2): cyl('f',(x,y,.03),.018,.06,mat(DK))
    B(-.33,-.17,-.258,-.2525,1.06,1.22,RED,.001,rot=(0,-8,0)); cyl('s',(.12,-.2555,1.22),.055,.004,mat('C=e0a520;s=.4'),rot=(90,0,0))
    B(-.36,-.02,-.17,.16,1.822,1.96,'P=wooden_planks;m=1.2;c=a98a66',.004); B(.06,.38,-.16,.14,1.822,1.90,'C=9b7b52;s=.1',.003); B(.09,.35,-.13,.12,1.90,1.96,'C=8a8f86;s=.3',.003)
@model
def v_arquivo():
    """four-drawer filing cabinet, radio-clock papers on top"""
    B(-.23,.23,-.30,.30,.02,1.30,GRY,.006)
    for i in range(4): z=.05+i*.31; B(-.215,.215,-.316,-.30,z,z+.295,'C=979e95;s=.45;m=.15',.006); B(-.05,.05,-.336,-.316,z+.16,z+.175,CHR,.003); B(-.04,.04,-.32,-.315,z+.20,z+.235,PAP,.001)
    B(-.18,.10,-.18,.18,1.30,1.33,'C=8c3c1a;s=.3',.003,rot=(0,0,8)); B(-.17,.10,-.17,.17,1.33,1.355,'C=2f5f86;s=.3',.003,rot=(0,0,-5)); B(-.16,.08,-.15,.15,1.355,1.37,PAP,.002)
@model
def v_ventilador():
    """old standing fan with a wire cage"""
    lathe('b',(0,0,0),[(.0,.0),(.20,.0),(.21,.015),(.16,.045),(.04,.06),(.03,.10)],mat(GRN),sides=32); cyl('p',(0,0,.58),.014,.98,mat(CHR)); cyl('p2',(0,0,.34),.02,.50,mat(CHR))
    lathe('m',(0,.05,1.12),[(.0,-.10),(.05,-.095),(.075,-.05),(.08,.03),(.06,.09),(.0,.10)],mat(GRN),rot=(90,0,0),sides=24)
    c=(0,-.10,1.12)
    for r,y in ((.205,-.06),(.14,-.085),(.075,-.095),(.215,0.0),(.14,.03)): bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=.0035,major_segments=40,minor_segments=5,location=(0,c[1]+y,1.12),rotation=(math.pi/2,0,0)); o=bpy.context.object; o.data.materials.append(mat(CHR))
    for i in range(20): a=i/20*2*math.pi; T([(.03*math.cos(a),c[1]-.10,1.12+.03*math.sin(a)),(.14*math.cos(a),c[1]-.088,1.12+.14*math.sin(a)),(.212*math.cos(a),c[1]-.03,1.12+.212*math.sin(a)),(.215*math.cos(a),c[1],1.12+.215*math.sin(a)),(.13*math.cos(a),c[1]+.035,1.12+.13*math.sin(a))],.002,CHR,res=4)
    cyl('d',(0,c[1]-.10,1.12),.034,.012,mat(RED),rot=(90,0,0))
    for i in range(4):
        a=i*math.pi/2+.3; v=[]; n=6
        for j in range(n+1): t=j/n; r=.03+t*.155; w=.03+.055*math.sin(t*2.2); v+=[(r*math.cos(a)-w*math.sin(a),c[1]-.03-.02*w/.08,1.12+r*math.sin(a)+w*math.cos(a)),(r*math.cos(a)+w*math.sin(a),c[1]-.03+.03*w/.08,1.12+r*math.sin(a)-w*math.cos(a))]
        new('bl',v,[(2*j,2*j+1,2*j+3,2*j+2) for j in range(n)]+[(2*j+2,2*j+3,2*j+1,2*j) for j in range(n)],mat('C=b9c4bd;s=.5'),smooth=60)
@model
def v_quadrado():
    """steel tray with glasses of coffee and a rag: small things for the low table"""
    B(-.16,.16,-.11,.11,0,.008,CHR,.003); 
    for x,y in ((-.08,.03),(.0,-.03)): lathe('g',(x,y,.008),[(.026,0),(.03,.004),(.036,.085),(.033,.085),(.027,.008)],mat('G=cfd8d466'),sides=12); lathe('c',(x,y,.012),[(.0,.0),(.026,.0),(.030,.045),(.0,.046)],mat('C=2a140a;s=.8'),sides=12)
@model
def v_mesapneu():
    """low table: two tyres and a round top"""
    for z in (.09,.27): lathe('t',(0,0,z),[(.20,-.08),(.27,-.09),(.325,-.075),(.345,-.04),(.345,.04),(.325,.075),(.27,.09),(.20,.08),(.19,.0),(.20,-.08)],mat(RUB),sides=44)
    for z in (.09,.27):
        for i in range(44): a=i/44*2*math.pi; box('g',(.347*math.cos(a),.347*math.sin(a),z),(.008,.02,.10),mat('C=242425;s=.12'),rot=(0,0,math.degrees(a)))
    cyl('w',(0,0,.375),.40,.028,mat(WD),bevel=.006,sides=48); cyl('w2',(0,0,.394),.10,.012,mat('C=ef7a26;s=.5'),sides=32)
# ------------------------------------------------------------------ racing
@model
def v_bancos():
    """two old racing seats on a steel rail, used as a sofa (faces -Y)"""
    for s in (-1,1): B(-.85,.85,s*.22-.02,s*.22+.02,.10,.14,ST,.004)
    for x in (-.80,0,.80):
        for y in (-.24,.24): B(x-.02,x+.02,y-.02,y+.02,0,.12,ST,.003)
    for cx,c in ((-.42,'C=1d3b52;s=.4'),(.42,'C=1d3b52;s=.4')):
        o=cushion(cx-.27,cx+.27,-.28,.24,.17,.31,c,.05,.012); [cushion(cx+s*.27-.05,cx+s*.27+.05,-.27,.24,.17,.40,c,.045,.004) for s in (-1,1)]
        k=len(bpy.data.objects); parts=[cushion(cx-.25,cx+.25,.18,.30,.32,1.0,c,.055,.015),cushion(cx-.15,cx+.15,.17,.29,.98,1.20,c,.05,.01)]+[cushion(cx+s*.25-.045,cx+s*.25+.045,.10,.29,.36,.92,c,.04,.004) for s in (-1,1)]
        parts+=[cushion(cx-.17,cx+.17,.158,.22,.40,.92,'C=ef7a26;s=.35',.03,.012)]
        for p in parts: p.data.transform(Matrix.Translation(p.location)); p.location=(0,0,0); p.data.transform(Matrix.Translation((0,.2,.3))@Matrix.Rotation(math.radians(-12),4,'X')@Matrix.Translation((0,-.2,-.3)))
        cushion(cx-.17,cx+.17,-.24,.12,.285,.325,'C=ef7a26;s=.35',.018,.01)
        for s in (-1,1): B(cx+s*.09-.025,cx+s*.09+.025,.20,.225,.98,1.04,DK,.004,rot=(-12,0,0))
@model
def v_capacete():
    """open old racing helmet with a stripe and goggles"""
    lathe('h',(0,0,.13),[(.128,-.10),(.134,-.04),(.132,.02),(.115,.075),(.075,.115),(.0,.13)],mat('C=f1ead8;s=.8'),sides=36); lathe('i',(0,0,.13),[(.12,-.10),(.10,-.02),(.0,.02)],mat(DK),sides=24)
    for i in range(12): a0=math.radians(-60+i*20); 
    pf=[(.128,-.10),(.134,-.04),(.132,.02),(.115,.075),(.075,.115),(.0,.13)]; pp=[(-r,z) for r,z in pf]+[(r,z) for r,z in pf[-2::-1]]; vs=[]
    for y,z in pp:
        L=math.hypot(y,z) or 1; k=1+.0022/L
        for x in (-.034,-.017,0,.017,.034): q=(x*x)/.27; vs.append((x,y*k,.13+z*k-(q if abs(y)<.08 else 0)))
    new('st',vs,[(i*5+j,i*5+j+1,i*5+j+6,i*5+j+5) for i in range(len(pp)-1) for j in range(4)],mat('C=ef7a26;s=.8'),smooth=50)
    T([(-.137,.02,.12),(-.12,-.07,.125),(0,-.142,.128),(.12,-.07,.125),(.137,.02,.12)],.012,RUB); 
    for q in (-1,1): lathe('g',(q*.045,-.142,.128),[(.0,.018),(.032,.016),(.038,.0),(.036,-.006)],mat('C=3a4c56;s=.92'),rot=(90,0,q*14),sides=20); lathe('gr',(q*.045,-.142,.128),[(.034,.018),(.041,.012),(.041,-.008)],mat(BRS),rot=(90,0,q*14),sides=20)
# ------------------------------------------------------------------ street
@model
def v_pallet():
    """sofa of pallets with dark cushions"""
    W='P=wooden_planks;m=1.1;c=b7976f'
    for lv in range(2):
        z=lv*.14
        for y in (-.36,0,.36): B(-.9,.9,y-.04,y+.04,z,z+.022,W,.003); [B(x-.05,x+.05,y-.04,y+.04,z+.022,z+.10,W,.003) for x in (-.85,0,.85)]
        for i in range(7): B(-.9+i*.283,-.9+i*.283+.10,-.4,.4,z+.10,z+.122,W,.003)
    for i in range(5): B(-.9,.9,.405,.43,.30+i*.115,.30+i*.115+.09,W,.003,rot=(-6,0,0))
    for x in (-.8,.8): B(x-.03,x+.03,.43,.47,.05,.86,W,.003,rot=(-6,0,0))
    for s in (-1,1): cushion(s*.45-.44,s*.45+.44,-.41,.36,.265,.41,'C=23252b;s=.2',.05,.02); o=cushion(s*.45-.42,s*.45+.42,.24,.38,.42,.80,'C=2b2e36;s=.2',.05,.025)
    cushion(-.78,-.42,.08,.20,.42,.74,'C=c8322a;s=.2',.05,.03); cushion(.45,.80,.08,.20,.42,.74,'C=2a5fc4;s=.2',.05,.03)
@model
def v_som():
    """speaker tower, with the mixing deck on top"""
    for k,z in enumerate((0,.62)):
        B(-.32,.32,-.24,.24,z,z+.60,'C=1b1c20;s=.25',.012); B(-.29,.29,-.25,-.24,z+.02,z+.58,'C=26272c;s=.2',.004)
        for (x,q,r) in ((0,.24,.20),(-.12,.51,.05),(.12,.51,.05)):
            lathe('c',(x,-.25,z+q),[(r,-.0),(r*1.05,.012),(r*.96,.016),(r*.86,.006),(r*.35,-.03),(.0,-.02)],mat('C=0f1012;s=.4'),rot=(90,0,0),sides=36); lathe('d',(x,-.25,z+q),[(r*.34,-.026),(r*.2,-.008),(.0,.0)],mat(('C=c8322a;s=.6','C=2a5fc4;s=.6')[k]),rot=(90,0,0),sides=24)
            bpy.ops.mesh.primitive_torus_add(major_radius=r*1.03,minor_radius=.007,major_segments=40,minor_segments=6,location=(x,-.262,z+q),rotation=(math.pi/2,0,0)); bpy.context.object.data.materials.append(mat(CHR))
        for x in (-.31,.31):
            for zz in (z+.01,z+.59): B(x-.02,x+.02,-.255,-.21,zz-.02 if zz>z+.3 else zz,zz+.01 if zz>z+.3 else zz+.03,CHR,.004)
    B(-.28,.28,-.18,.18,1.22,1.29,'C=33363c;s=.4;m=.3',.008)
    for x in (-.14,.14): cyl('p',(x,.0,1.295),.115,.012,mat('C=111214;s=.6'),sides=36); cyl('l',(x,0,1.303),.04,.004,mat(('C=c8322a;s=.4','C=2a5fc4;s=.4')[x>0]),sides=24)
    for i in range(5): B(-.05+i*.025-.004,-.05+i*.025+.004,-.15,-.12,1.29,1.302,CHR,.001)
@model
def v_semaforo():
    """old traffic light on a pole stump"""
    lathe('b',(0,0,0),[(.0,.0),(.20,.0),(.20,.03),(.06,.06),(.045,.12)],mat(ST),sides=24); cyl('p',(0,0,.55),.04,1.0,mat(ST)); B(-.15,.15,-.11,.11,1.0,1.86,'C=2b2d2a;s=.35',.02)
    for z,c,e in ((1.70,'ff4a3a',2.2),(1.43,'e8a020',.25),(1.16,'2fae5a',.2)):
        ball('l',(0,-.10,z),(.19,.07,.19),mat('C=%s;s=.7;e=%s;p=%s;g=0'%(c,c,e)),seg=20); o=cyl('v',(0,-.17,z),.112,.13,mat('C=22241f;s=.35'),rot=(90,0,0),sides=28)
        bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm,geom=[f for f in bm.faces if len(f.verts)>4 or f.calc_center_median().y<-.03],context='FACES'); bm.to_mesh(o.data); bm.free(); s=o.modifiers.new('s','SOLIDIFY'); s.thickness=.006; apply(o)
# ------------------------------------------------------------------ clean
WH='C=eef1f2;s=.55'; LG='C=c3cacf;s=.5'; AL='C=b9c1c6;s=.75;m=.85'; AC='C=35a0b0;s=.55'
@model
def v_mesalimpa():
    """white desk on a slim frame; top at 0.765"""
    B(-1.2,1.2,-.4,.4,.735,.765,WH,.006); 
    for s in (-1,1):
        for y in (-.36,.36): B(s*1.12-.02,s*1.12+.02,y-.02,y+.02,.0,.735,AL,.004)
        B(s*1.12-.02,s*1.12+.02,-.36,.36,.0,.04,AL,.004)
    B(-1.12,1.12,.34,.36,.55,.735,LG,.003); B(.66,1.08,-.34,.32,.10,.70,WH,.006)
    for i in range(3): z=.12+i*.193; B(.67,1.07,-.352,-.34,z,z+.185,'C=e2e7e9;s=.5',.004); B(.67,1.07,-.356,-.35,z+.17,z+.182,AL,.001)
    for i in range(5): B(-1.08+i*.05,-1.04+i*.05,.02,.28,.766,1.03-.01*(i%3),('C=35a0b0;s=.35','C=dfe4e6;s=.35','C=2c343a;s=.35','C=dfe4e6;s=.35','C=35a0b0;s=.35')[i],.003)
    B(-.55,.20,-.30,.05,.766,.770,'C=2c343a;s=.3',.001)
@model
def v_cadeiralimpa():
    """office chair with a mesh back"""
    for i in range(5): a=math.radians(90+i*72); T([(0,0,.11),(.18*math.cos(a),.18*math.sin(a),.095),(.31*math.cos(a),.31*math.sin(a),.07)],.017,AL); cyl('w',(.31*math.cos(a),.31*math.sin(a),.032),.032,.03,mat(RUB),rot=(90,0,math.degrees(a)),bevel=.004)
    cyl('c',(0,0,.24),.026,.28,mat(CHR)); cushion(-.25,.25,-.25,.24,.40,.485,'C=3a4248;s=.2',.04,.015); T([(0,.15,.40),(0,.30,.42),(0,.33,.62),(0,.31,.78)],.02,AL)
    vs=[];n=8
    for i in range(n+1):
        for j in range(n+1): u=i/n*2-1; v=j/n; vs.append((u*(.23-.03*v),.29-.05*(1-u*u)*-1+.05*(v-.5)**2*2-.0,.56+v*.56))
    f=[(i*(n+1)+j,(i+1)*(n+1)+j,(i+1)*(n+1)+j+1,i*(n+1)+j+1) for i in range(n) for j in range(n)]; o=new('m',vs,f,mat('C=4a555c;s=.25')); s=o.modifiers.new('s','SOLIDIFY'); s.thickness=.014; apply(o); shade(o,50)
    T([(-.235,.30,.56),(-.205,.32,1.12),(.205,.32,1.12),(.235,.30,.56),(-.235,.30,.56)],.013,DK,smooth=False)
    for s in (-1,1): T([(s*.20,0,.41),(s*.31,0,.42),(s*.32,0,.62)],.014,AL); B(s*.32-.035,s*.32+.035,-.12,.12,.62,.645,DK,.01)
@model
def v_sofalimpo():
    G='C=7f8a91;s=.12'; B(-.92,.92,-.36,.38,.10,.24,'C=6d777e;s=.12',.03)
    for x in (-.84,.84):
        for y in (-.30,.32): cyl('f',(x,y,.05),.02,.10,mat(AL))
    for s in (-1,1): cushion(s*.36-.355,s*.36+.355,-.40,.20,.24,.42,G,.05,.02); cushion(s*.36-.345,s*.36+.345,.14,.32,.42,.80,G,.055,.02); cushion(s*.81-.10,s*.81+.10,-.38,.38,.18,.60,G,.05,.006)
    B(-.72,.72,.30,.40,.22,.74,'C=6d777e;s=.12',.03); cushion(.36,.68,.02,.15,.42,.72,AC.replace('.55','.15'),.045,.03)
@model
def v_gabinetes():
    """wall of white workshop cabinets, 3.4 m, with an aluminium worktop and lit shelf"""
    for i in range(4):
        x=-1.7+i*.85; B(x+.004,x+.846,-.28,.28,.09,.88,WH,.006); 
        if i%2==0:
            for k in range(4): z=.11+k*.192; B(x+.02,x+.83,-.292,-.28,z,z+.182,'C=e2e7e9;s=.55',.005); B(x+.02,x+.83,-.302,-.29,z+.166,z+.18,AL,.002)
        else:
            for s in (0,1): B(x+.02+s*.41,x+.42+s*.41,-.292,-.28,.11,.87,'C=e2e7e9;s=.55',.005); B(x+.39+s*.05,x+.405+s*.05,-.306,-.29,.42,.62,AL,.002)
        B(x+.004,x+.846,-.02,.28,1.52,2.18,WH,.006); [B(x+.02+s*.41,x+.42+s*.41,-.032,-.02,1.535,2.165,(AC if i==1 and s==0 else 'C=e2e7e9;s=.55'),.005) for s in (0,1)]
    B(-1.7,1.7,-.22,.28,.0,.09,DK,.003); B(-1.71,1.71,-.31,.29,.88,.92,'C=aab3b8;s=.6;m=.6',.004); B(-1.68,1.68,.262,.28,.92,1.52,'C=d7dde0;s=.5',.002); B(-1.66,1.66,.05,.08,1.503,1.518,'C=ffffff;s=.4;e=f2faff;p=2.2;g=0',0)
    for i in range(3): B(-1.4+i*.11,-1.31+i*.11,.02,.16,.921,1.08+.03*(i%2),('C=35a0b0;s=.4','C=c3cacf;s=.4','C=2c343a;s=.4')[i],.004)
    for i in range(6): T([(.2+i*.09,.255,1.12),(.2+i*.09,.255,1.40-.02*i)],.007,CHR,smooth=False)
    B(.12,.80,.245,.262,1.06,1.10,DK,.002)
@model
def v_ledbar():
    """hanging LED line"""
    B(-.75,.75,-.05,.05,0,.045,WH,.006); B(-.74,.74,-.042,.042,-.006,.0,'C=ffffff;s=.4;e=f6fbff;p=2.6;g=0',0)
    for x in (-.6,.6): cyl('w',(x,0,.42),.0025,.76,mat(DK),sides=5)
# ------------------------------------------------------------------ house and garage
@model
def v_placa():
    """hanging wooden sign 1.8 x .42 with iron corners"""
    B(-.9,.9,-.02,.02,-.21,.21,'P=wood_table_001;m=1.1;c=a97a4c',.008); B(-.93,.93,-.028,.028,.20,.235,WDD,.005); B(-.93,.93,-.028,.028,-.235,-.20,WDD,.005)
    for x in (-.86,.86):
        for z in (-.17,.17): B(x-.035,x+.035,-.026,.026,z-.02,z+.02,DK,.003); ball('r',(x,-.028,z),.014,mat(BRS),seg=8)
@model
def v_cama():
    pass
del ALL['v_cama']
for n,f in ALL.items():
    if A and n not in A: continue
    reset(); f(); export(n,dist=.35)
    if PV: preview(os.path.join(PV,n+'.png'),size=(420,320),samples=10,view=(.7,-1.5,.7))
