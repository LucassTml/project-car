# Race track models. blender -b --factory-startup --python Tools/fun_track.py -- [names]      (front at -Y here, turned round on export)
import sys,os,math,random; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
_a=sys.argv; sys.argv=_a[:_a.index('--')+1]+['__none__'] if '--' in _a else _a+['--','__none__']
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'fun_casino.py'),encoding='utf8').read(); exec(src[:src.index('for n in (A or ALL):')])
A=_a[_a.index('--')+1:] if '--' in _a else []
CON='P=concrete_wall_006;m=3'; ST='C=aeb4bd;s=.55;m=.7;g=.1'; WHT='C=f2f0ea;s=.45;g=.1'; RED_='C=c8242c;s=.5;g=.08'; BLK='C=1c1b20;s=.3'; YEL='C=f0c020;s=.5;g=.06'; BLU='C=2456b0;s=.5;g=.06'; ROOF='P=box_profile_metal_sheet;m=1.6;c=e8ecf4;sat=0'
def glow(c,p=1.6): return mat('C=%s;s=.4;e=%s;p=%s;g=0'%(c,c,p))
def truss(name,a,b,w,m):
    """square lattice beam between two points (axis aligned x or z)"""
    ax=0 if abs(b[0]-a[0])>abs(b[2]-a[2]) else 2; L=abs(b[ax]-a[ax]); h=w/2; off=[(-h,-h),(h,-h),(h,h),(-h,h)]; P=lambda t,o:(a[0]+(b[0]-a[0])*t+(0 if ax==0 else o[0]),a[1]+o[1] if ax==2 else a[1]+o[0],a[2]+(b[2]-a[2])*t+(o[1] if ax==0 else 0))
    for o in off: tube(name,[P(0,o),P(1,o)],.035,m,res=4,smooth=False)
    n=max(2,int(L/w/1.1))
    for i in range(n):
        for k in range(4): tube(name,[P(i/n,off[k]),P((i+1)/n,off[(k+1)%4])],.018,m,res=4,smooth=False)
def gantry():
    s=mat(ST); W=9.2
    for x in (-W,W): truss('t',(x,0,0),(x,0,6.4),.6,s); box('f',(x,0,.15),(1.3,1.3,.3),mat(CON),.03)
    truss('b',(-W,0,6.0),(W,0,6.0),.6,s); box('bd',(0,-.42,6.05),(15,.12,1.5),mat('C=16131f;s=.5'),.02); box('bd2',(0,.35,6.05),(15,.12,1.5),mat('C=16131f;s=.5'),.02); box('e',(0,-.5,6.84),(15.1,.06,.08),glow('ff4fa0')); box('e2',(0,-.5,5.26),(15.1,.06,.08),glow('38d0ff'))
    for i in range(5): box('l%d'%i,(-1.6+i*.8,-.5,5.0),(.5,.2,.5),mat(BLK),.03); lathe('lm%d'%i,(-1.6+i*.8,-.6,4.95),[(.19,0),(.19,.05),(.17,.05)],mat(BLK),rot=(90,0,0),sides=20)
def stand():
    c=mat(CON); st=mat(ST); W=24; n=8
    for i in range(n): box('s%d'%i,(0,i*.85,.25+i*.42),(W,.86,.5+i*.84*0+.0),c); box('st%d'%i,(0,i*.85+.2,.62+i*.42),(W-.4,.36,.06),mat((RED_,WHT,BLU)[i%3]),.01)
    box('wall',(0,-.6,.55),(W,.12,1.1),mat(WHT)); 
    for x in (-W/2+.1,0,W/2-.1): prof2=[(-.4,0),(n*.85-.4,0),(n*.85-.4,n*.42+.2),(-.4,.2)]; new('sd',[(x-.1,y,z) for y,z in prof2]+[(x+.1,y,z) for y,z in prof2],[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],c)
    for i in range(7): x=-W/2+.6+i*(W-1.2)/6; tube('p',[(x,n*.85-.2,3.2),(x,n*.85-.2,7.2)],.09,st,smooth=False); tube('r',[(x,n*.85+.2,7.3),(x,-1.2,6.5)],.07,st,smooth=False); tube('d',[(x,n*.85-.2,5.6),(x,3.2,7.0)],.045,st,smooth=False)
    o=box('roof',(0,2.9,7.05),(W+.6,8.8,.08),mat(ROOF),rot=(5.4,0,0)); box('fas',(0,-1.5,6.55),(W+.6,.08,.5),mat(RED_),.01)
def crowd():
    r=random.Random(3); sk=['f0c8a0','c88a5a','8a5a3a','e8b088','a06a42']; cl=['e8402e','f0c020','2f9f5a','2f6fd0','f4f0ea','e06aa8','7a4ad0','28303a']; hr=['2a1c18','5a3420','c89a50','16141c','ff8fbf']
    for i in range(10):
        x=-4.5+i*1.0+r.uniform(-.12,.12); m=mat('C=%s;s=.15'%r.choice(cl)); s=mat('C=%s;s=.3'%r.choice(sk)); h=mat('C=%s;s=.4'%r.choice(hr)); j=r.uniform(-.03,.05); box('b',(x,.0,.36+j),(.38,.22,.52),m,.07,seg=1); box('l',(x,-.24,.09+j),(.34,.42,.15),mat('C=%s;s=.15'%r.choice(['2a3450','3a3a40','6a5a48'])),.04,seg=1); ball('h',(x,-.02,.78+j),(.2,.21,.24),s,seg=8); ball('hr',(x,.02,.83+j),(.23,.22,.2),h,seg=8)
        up=r.random()<.45
        for q in (-1,1): o=box('a',(x+q*.205,-.04,.86+j if up else .38+j),(.09,.1,.46),s if up else m,.03,seg=1); o.rotation_euler[1]=math.radians(q*(14 if up else -8))
        if r.random()<.25:
            fm=mat('C=%s;s=.2'%r.choice(['2f9f5a','f0c020','e8402e'])); fr=r.uniform(-20,20)
            if up: box('fl',(x+.31,-.04,1.13+j),(.4,.02,.26),fm,rot=(0,fr,0))  # held in the raised hand
def pitbox():
    # one 6 m bay, 8 m deep, front at -Y
    w=mat(WHT); c=mat('P=garage_floor;m=2.5'); box('fl',(0,0,.03),(6,8,.06),c); 
    for x in (-2.95,2.95): box('w',(x,0,2),(.12,8,4),w)
    box('bk',(0,3.95,2),(6,.12,4),w); box('top',(0,0,4.1),(6,8.2,.2),mat(CON)); box('fr',(0,-3.95,3.55),(6,.14,.9),mat(RED_),.01); box('ln',(0,-4.03,3.12),(6,.03,.06),glow('fff0d0')); 
    for x in (-2.85,2.85): box('pl',(x,-3.95,1.6),(.3,.2,3.2),mat(BLK),.02)
    for i in range(5): cyl('dr',(0,-3.7,3.05+i*.0),.16,5.6,mat(ST),rot=(0,90,0),sides=14) if i==0 else None
    box('bn',(-2.3,3.4,.9),(1.2,.7,.06),mat(ST),.01); box('bn2',(-2.3,3.4,.45),(1.1,.6,.84),mat(BLU),.02); box('sh',(1.6,3.7,1.6),(2.4,.4,.05),mat(ST)); box('sh2',(1.6,3.7,2.2),(2.4,.4,.05),mat(ST))
    for i in range(6): lathe('ty',(1.0+i%2*.75,3.0-.0,.12+i//2*.22),[(.16,-.1),(.3,-.1),(.33,-.05),(.33,.05),(.3,.1),(.16,.1)],mat(BLK),sides=18)
    for i in range(7): box('bx',(.7+i*.3,3.7,1.72+(i%2)*.0),(.2,.24,.2),mat('C=%s;s=.4'%['f0c020','2456b0','c8242c'][i%3]),.01)
    box('lamp',(0,0,3.95),(2.4,.2,.05),glow('fff4e0',2)); 
def tower():
    w=mat(WHT); g=mat('G=4a708a70'); k=mat(BLK); box('a',(0,0,2),(9,7,4),w,.03); box('b',(0,0,5.6),(9.6,7.6,.24),mat(CON),.02); box('gl',(0,0,4.75),(8.8,6.8,1.5),g); box('in',(0,.5,4.64),(7,4.5,1.3),mat('C=3a4250;s=.3')); 
    for x in (-4.4,-2.2,0,2.2,4.4):
        for y in (-3.4,3.4): box('m',(x,y,4.75),(.1,.1,1.6),k)
    box('c',(0,.8,7.1),(4.4,4.4,2.8),w,.03); box('gl2',(0,.8,7.5),(4.5,4.5,1.2),g); box('r2',(0,.8,8.6),(5,5,.2),mat(RED_),.02); box('band',(0,-3.53,3.6),(9.02,.06,.5),mat(RED_)); box('door',(2.6,-3.52,1.1),(1.4,.08,2.2),k,.01); box('dg',(2.6,-3.57,1.25),(1.1,.03,1.6),g); box('win',(-1.6,-3.52,1.7),(4,.08,1.3),k,.01); box('wg',(-1.6,-3.57,1.7),(3.8,.03,1.1),mat('C=2a3a48;s=.9;m=.2'))
    box('aw',(0,-4.3,2.75),(9.2,1.7,.1),mat(RED_),.02,rot=(6,0,0)); tube('an',[(1.6,1.5,8.6),(1.6,1.5,12)],.04,mat(ST),smooth=False)
    for i in range(3): lathe('dish',(-1.4+i*.9,2.2,8.99),[(.0,0),(.25,.04),(.4,.14)],w,rot=(-60,0,i*40),sides=16)
def tyrewall():
    k=mat(BLK)
    for i in range(6):
        for j in range(3): lathe('t',(-1.65+i*.66,0,.13+j*.24),[(.16,-.11),(.29,-.12),(.33,-.07),(.33,.07),(.29,.12),(.16,.11)],mat(WHT if (i//2)%2==0 else RED_) if j<2 or 1 else k,sides=14)
    box('belt',(0,-.335,.42),(4,.03,.3),mat('C=22242c;s=.4'))
def lamp():
    s=mat(ST); lathe('p',(0,0,0),[(.22,0),(.22,.2),(.12,.3),(.08,12),(0,12)],s,sides=12); box('h',(0,-.3,12),(2.2,.5,.12),s,.02)
    for i in range(4): box('l%d'%i,(-.8+i*.53,-.45,11.86),(.42,.4,.16),mat('C=fff4d8;s=.5;e=fff0c8;p=1.6;g=0'),.02,rot=(-25,0,0))
def xmas():
    k=mat(BLK); box('b',(0,0,.1),(.9,.6,.2),mat(CON),.02); tube('p',[(0,0,.1),(0,0,3.1)],.06,mat(ST),smooth=False); box('bd',(0,-.06,2.0),(.62,.12,2.1),k,.03)
def tree(seed,c1,c2,h=5.2,trunk='6a4e38'):
    r=random.Random(seed); m1=mat('C=%s;s=.15;g=.25'%c1); m2=mat('C=%s;s=.15;g=.25'%c2); t=mat('C=%s;s=.1;g=.3'%trunk); tube('tr',[(0,0,-.2),(.08,.05,h*.25),(-.05,.1,h*.5)],.17,t); 
    for i in range(4): a=i*1.6+r.random(); tube('br',[(-.02,.08,h*.42),(math.cos(a)*.6,math.sin(a)*.6,h*.6),(math.cos(a)*1.1,math.sin(a)*1.1,h*.75)],.07,t,res=4)
    from mathutils import noise
    for i in range(9):
        a=i*2.4; q=(i/9)**.5*1.5; R=r.uniform(.95,1.35); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3,radius=R,location=(math.cos(a)*q,math.sin(a)*q,h*.72+r.uniform(-.3,.7)-(q*.25))); o=bpy.context.object; o.scale=(1,1,.78)
        for v in o.data.vertices: n=noise.noise(v.co*2.6+Vector((i*7,0,0))); n2=noise.noise(v.co*7+Vector((0,i*5,0))); v.co*=1+n*.22+n2*.16
        o.data.materials.append(m1 if i%3 else m2); d=o.modifiers.new('d','DECIMATE'); d.ratio=.45; apply(o); shade(o,35)
def palm():
    r=random.Random(1); t=mat('C=8a6a48;s=.1;g=.3'); g=mat('C=4a8a3a;s=.3;g=.15'); g2=mat('C=5fa048;s=.3;g=.15'); tube('tr',[(0,0,-.2),(.15,0,2.4),(.5,.1,4.8),(.7,.1,7)],.15,t); top=Vector((.7,.1,7))
    for i in range(13):
        a=i*2.4; L=2.5+r.random()*.6; up=r.uniform(.2,1.0); vs=[];fs=[];n=9
        for k in range(n+1): u=k/n; c=top+Vector((math.cos(a)*L*u,math.sin(a)*L*u,up*math.sin(u*2.4)*1.1-u*u*1.5)); w=.42*math.sin(min(1,u*1.15+.08)*math.pi)**.6+.02; s=Vector((-math.sin(a),math.cos(a),0)); vs+=[c+s*w+Vector((0,0,-.16*w/.42)),c,c-s*w+Vector((0,0,-.16*w/.42))]
        for k in range(n): b=k*3; fs+=[(b,b+1,b+4,b+3),(b+1,b+2,b+5,b+4)]
        me=bpy.data.meshes.new('lf'); me.from_pydata([tuple(v) for v in vs],[],fs+[]); o=bpy.data.objects.new('lf',me); bpy.context.scene.collection.objects.link(o); me.materials.append(g if i%2 else g2); shade(o,60); o2=o.copy(); o2.data=me.copy(); bpy.context.scene.collection.objects.link(o2); o2.data.flip_normals(); o2.location.z-=.01
    for i in range(5): ball('co',(top.x+math.cos(i*1.3)*.2,top.y+math.sin(i*1.3)*.2,6.85),(.24,.24,.28),mat('C=6a4a2a;s=.2'),seg=10)
def tent():
    for x in (-1.9,1.9):
        for y in (-1.9,1.9): tube('p',[(x,y,0),(x,y,2.3)],.035,mat(ST),smooth=False)
    a=2.1; new('t',[(-a,-a,2.3),(a,-a,2.3),(a,a,2.3),(-a,a,2.3),(0,0,3.3)],[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],mat(RED_)); new('t2',[(-a,-a,2.28),(a,-a,2.28),(a,a,2.28),(-a,a,2.28),(0,0,3.26)],[(4,1,0),(4,2,1),(4,3,2),(4,0,3)],mat(WHT))
    for x,y,w,d in ((0,-a,2*a,.03),(0,a,2*a,.03),(-a,0,.03,2*a),(a,0,.03,2*a)): box('v',(x,y,2.18),(w,d,.26),mat(WHT))
    box('tb',(0,-1.2,.75),(3,.7,.05),mat(WHT),.01); box('tb2',(0,-1.5,.4),(3,.03,.7),mat(BLU)); [box('bx',(-1.1+i*.55,-1.2,.87),(.3,.3,.2),mat('C=%s;s=.4'%['f0c020','c8242c','2456b0','2f9f5a','f4f0ea'][i]),.02) for i in range(5)]
def podium():
    for x,h,c in ((0,.9,'f0c020'),(-1.3,.6,'c8ccd6'),(1.3,.4,'c07a3a')): box('p',(x,0,h/2),(1.28,1.2,h),mat('C=%s;s=.5'%c),.02)
    box('bk',(0,.9,1.9),(5.4,.1,3.4),mat('C=2a1846;s=.4'),.02); box('bs',(0,0,.03),(5.4,2.4,.06),mat(BLK)); box('nl',(0,.83,3.55),(5.3,.05,.06),glow('ff4fa0'))
def trophy():
    g=mat(GOLD); lathe('t',(0,0,0),[(0,0),(.075,0),(.075,.05),(.03,.07),(.018,.11),(.03,.15),(.075,.2),(.095,.3),(.09,.32),(.07,.24),(0,.2)],g,sides=28); [tube('h',[(s*.085,0,.29),(s*.14,0,.28),(s*.13,0,.2),(s*.06,0,.18)],.008,g) for s in (-1,1)]; box('b',(0,0,-.02),(.17,.17,.05),mat(WOOD),.006)
ALL={'gantry':gantry,'stand':stand,'crowd':crowd,'pitbox':pitbox,'tower':tower,'tyrewall':tyrewall,'lamp':lamp,'xmas':xmas,'tree0':lambda:tree(1,'4f8f3e','6aa64a'),'tree1':lambda:tree(2,'f2c23a','e0a522',4.8),'tree2':lambda:tree(3,'e88ac0','d06aa8',4.6),'tree3':lambda:tree(4,'3f7a3a','558c40',6.2),'palm':palm,'tent':tent,'podium':podium,'trophy':trophy}
for n in (A or ALL):
    reset(); ALL[n]()
    if PV: preview(os.path.join(PV,'t_'+n+'.png'),(480,360),view=eval(os.environ.get("VW","(.7,-1.3,.5)")),samples=8)
    turn(); export('fun/t_'+n,dist=1.2)
