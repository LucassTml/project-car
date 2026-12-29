"""Scrap for the junkyard, made from the game's own cars: empty shells without doors and bonnet, flattened bodies, bales, doors, engines, crane.
  blender -b --factory-startup --python Tools/sucata.py [-- names...] [preview=<folder>]
Vertex colour: r = baked shade, g = 1 where the paint is (World/Junkyard.cs gives it a colour), 0 = bare metal and rubber."""
import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bx import *; from mathutils import noise
import random
A=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []; PV=next((a[8:] for a in A if a.startswith('preview=')),None); A=[a for a in A if '=' not in a]
CARS=os.path.join(OUT,'cars'); P,T=mat('C=b03a2a;s=.4'),mat('C=3a3532;s=.2')
def load(car,*names):
    reset(); global P,T; P,T=mat('C=b03a2a;s=.4'),mat('C=3a3532;s=.2'); bpy.ops.import_scene.fbx(filepath=os.path.join(CARS,car+'.fbx')); keep={}
    for o in list(bpy.data.objects):
        if o.type!='MESH' or o.name not in names:
            if o.type=='MESH' and o.name.startswith(('doorL.paint','hood.paint')): keep['box_'+o.name[:4]]=[o.matrix_world@Vector(c) for c in o.bound_box]
    for o in list(bpy.data.objects):
        if o.type!='MESH' or o.name not in names: bpy.data.objects.remove(o); continue
        w=o.matrix_world.copy(); o.parent=None; o.data.transform(w); o.matrix_world=Matrix(); pt=o.name.endswith('.paint'); o.data.materials.clear(); o.data.materials.append(P if pt else T); keep[o.name]=o
    return keep
def drop(o,f):
    """Remove the faces f(centre, normal) says yes to."""
    bm=bmesh.new(); bm.from_mesh(o.data); bm.normal_update(); bmesh.ops.delete(bm,geom=[q for q in bm.faces if f(q.calc_center_median(),q.normal)],context='FACES'); bm.to_mesh(o.data); bm.free()
def slim(o,n):
    weld(o,.002); t=sum(len(p.vertices)-2 for p in o.data.polygons)
    if t>n: m=o.modifiers.new('d','DECIMATE'); m.ratio=n/t; apply(o)
def warp(o,f):
    for v in o.data.vertices: v.co=f(v.co)
    o.data.update()
def lim(c): return [(min(v[i] for v in c),max(v[i] for v in c)) for i in range(3)]
def finish(name,dist=.5,angle=35):
    ms=[o for o in bpy.data.objects if o.type=='MESH']
    for o in ms: w=o.matrix_world.copy(); o.parent=None; o.data.transform(w); o.matrix_world=Matrix()
    g=join(ms,name) if len(ms)>1 else ms[0]; g.name=name; shade(g,angle); bake_ao(dist,20); a=g.data.color_attributes.active_color; me=g.data
    pm=[i for i,m in enumerate(me.materials) if m and m.name.startswith('C=b03a2a')]
    for p in me.polygons:
        for l in p.loop_indices: c=a.data[l].color; a.data[l].color=(c[0],1 if p.material_index in pm else 0,0,1)
    if PV: os.makedirs(PV,exist_ok=True); preview(os.path.join(PV,name+'.png'),(480,300),(1.0,-1.3,.75),1.0,10)
    for p in me.polygons: p.material_index=0
    one=mat('C=808080;s=.2'); me.materials.clear(); me.materials.append(one); export('world/'+name,ao=False,merge=False)
def shell(name,car,left=True,hood=True,dent=1.0,seed=1):
    k=load(car,'lod.paint','lod.trim'); b=k['lod.paint']; t=k['lod.trim']; d=lim(k['box_door']); wx=max(v.co.x for v in b.data.vertices)
    def side(c,s): return s*c.x>wx*.52 and d[1][0]+.02<c.y<d[1][1]-.02 and d[2][0]+.03<c.z<d[2][1]-.02
    for o in (b,t):
        drop(o,lambda c,n:side(c,-1) if left else side(c,1))
        if hood and 'box_hood' in k: h=lim(k['box_hood']); drop(o,lambda c,n:h[0][0]+.04<c.x<h[0][1]-.04 and h[1][0]+.04<c.y<h[1][1]-.05 and c.z>h[2][0]-.06 and n.z>.45)
    # a few dents, the roof a little down
    zt=max(v.co.z for v in b.data.vertices)
    def f(v):
        n=noise.noise(v*1.7+Vector((seed*7.3,0,0))); q=noise.noise(v*4+Vector((0,seed*3.1,0))); r=max(0,(v.z-zt*.62)/(zt*.38)); return Vector((v.x*(1+.035*n*dent),v.y+.03*q*dent,v.z-.07*r*dent*(1+n)))
    for o in (b,t): warp(o,f)
    # floor and dark inside so that nobody looks through the car at the ground
    slim(b,2700); slim(t,1050); y0,y1=lim([v.co for v in b.data.vertices])[1]; box('floor',(0,(y0+y1)/2,.30),(wx*1.7,(y1-y0)*.86,.03),T); box('dash',(0,d[1][1]-.1,.72),(wx*1.6,.25,.22),T,.03); finish(name)
def crushed(name,car,h=.5,seed=1):
    k=load(car,'lod.paint','lod.trim'); random.seed(seed)
    for o in (k['lod.paint'],k['lod.trim']):
        def f(v):
            n=noise.noise(v*2.1+Vector((seed*5.7,0,0))); q=noise.noise(v*5.2+Vector((0,seed*4.3,0))); g=noise.noise(Vector((v.x*1.1,v.y*1.3,seed*9.1))); z=max(0,v.z-.12); low=min(z,.62)*.52; up=max(0,z-.62); zz=low+up*.16*(1+n)+.055*q+.075*g*(z/.7 if z<.7 else 1); s=1+.05*n+.06*max(0,.5-abs(z-.45))
            return Vector((v.x*s+.05*q,v.y*(1+.02*n)+.05*q,max(0,zz)*h/.5))
        warp(o,f)
    slim(k['lod.paint'],1150); slim(k['lod.trim'],420); finish(name,.35,28)
def bale(name,seed=1):
    """Pressed block of scrap."""
    reset(); global P,T; P,T=mat('C=b03a2a;s=.4'),mat('C=3a3532;s=.2'); random.seed(seed); o=box('b',(0,0,.35),(1.15,.75,.7),P); bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.subdivide_edges(bm,edges=bm.edges[:],cuts=8,use_grid_fill=True); bm.to_mesh(o.data); bm.free()
    warp(o,lambda v:v+Vector((noise.noise(v*6+Vector((seed,0,0))),noise.noise(v*6+Vector((0,seed+3,0))),noise.noise(v*7+Vector((0,0,seed+5)))*.6 if v.z>.05 else 0))*.075); slim(o,560)
    for p in o.data.polygons:
        if noise.noise(p.center*3.3+Vector((seed*2,0,0)))>.12: p.material_index=1
    o.data.materials.append(T)
    for y in (-.2,.2): tube('w',[(-.6,y,.02),(-.6,y,.70),(.6,y,.70),(.6,y,.02)],.008,T,4)
    finish(name,.3,20)
def door(name,car='gol'):
    k=load(car,'doorL.paint'); o=k['doorL.paint']; slim(o,420); c=lim([v.co for v in o.data.vertices]); warp(o,lambda v:Vector((v.y-(c[1][0]+c[1][1])/2,-(v.x-c[0][1]),v.z-c[2][0]))); finish(name)
def hood(name,car):
    k=load(car,'hood.paint'); o=k['hood.paint']; slim(o,260); c=lim([v.co for v in o.data.vertices]); warp(o,lambda v:Vector((v.x,-(v.z-c[2][1]),v.y-c[1][0]))); finish(name)
def engine(name):
    """Four cylinder engine with gearbox, on nothing: it goes on a pallet. Paint = rocker cover."""
    reset(); global P,T; P,T=mat('C=b03a2a;s=.4'),mat('C=3a3532;s=.2'); box('blk',(0,0,.30),(.50,.26,.30),T,.02); box('sump',(0,0,.09),(.42,.20,.16),T,.03); box('head',(0,0,.50),(.50,.22,.12),T,.012); box('cover',(0,.01,.59),(.46,.15,.075),P,.025); cyl('bell',(.32,0,.30),.19,.16,T,(0,90,0),18,r2=.13); box('gear',(.52,0,.27),(.28,.17,.19),T,.03)
    for i in range(4): x=-.18+i*.12; tube('ex',[(x,-.10,.49),(x,-.2,.47),(x*.6,-.24,.36),(0,-.24,.24)],.021,T,6); tube('in',[(x,.10,.50),(x,.2,.53),(x*.7,.24,.56)],.02,T,6)
    cyl('carb',(0,.26,.62),.05,.12,T,None,12); cyl('pul',(-.29,0,.20),.075,.04,T,(0,90,0),16); cyl('alt',(-.2,-.2,.42),.06,.13,T,(0,90,0),14); cyl('pul2',(-.29,-.2,.42),.035,.03,T,(0,90,0),12); cyl('filt',(.08,-.17,.25),.045,.12,T,(90,0,0),14); finish(name,.3)
def crane(name):
    """Old crawler crane: under-carriage, house. Boom and magnet are boxes in the game so that they can turn. Paint = yellow panels."""
    reset(); global P,T; P,T=mat('C=b03a2a;s=.4'),mat('C=3a3532;s=.2')
    for s in (-1,1):
        o=box('track',(s*1.15,0,.40),(.5,3.3,.8),T,.32,seg=4)
        for i in range(15): box('pad',(s*1.15,-1.225+i*.175,.81),(.56,.11,.05),T); box('pad',(s*1.15,-1.225+i*.175,.02),(.56,.11,.05),T)
        for i in range(5): cyl('rol',(s*1.41,-1.15+i*.575,.36),.2,.05,T,(0,90,0),14)
    box('frame',(0,0,.55),(1.8,1.8,.4),T,.05); cyl('ring',(0,0,.84),.75,.2,T,None,28)
    box('deck',(0,-.35,1.02),(2.1,3.2,.16),T,.03); box('house',(-.0,-1.15,1.72),(2.0,1.55,1.25),P,.07); box('counter',(0,-2.0,1.45),(2.05,.35,.75),T,.06)
    for i in range(6): box('gr',(1.005,-1.55+i*.16,1.75),(.02,.05,.75),T)
    cyl('exh',(.6,-1.5,2.55),.06,.6,T,None,12); x=.62
    for a in ((-.40,-.32),(.40,-.32),(-.40,.78),(.40,.78)): box('pil',(x+a[0],a[1],1.85),(.07,.07,1.5),P,.01)
    box('croof',(x,.23,2.63),(.95,1.3,.08),P,.03); box('clow',(x,.80,1.32),(.87,.05,.5),P,.01); box('cside',(x+.42,.23,1.32),(.05,1.15,.5),P,.01); box('cback',(x,-.33,1.6),(.87,.05,1.0),P,.01); box('seat',(x,-.05,1.35),(.5,.5,.14),T,.04); box('sback',(x,-.27,1.7),(.5,.12,.6),T,.04)
    for s in (-.15,.15): cyl('lev',(x+s,.55,1.4),.014,.55,T,(12,0,0),6)
    for s in (-.42,.12): box('foot',(s-.1,.95,1.2),(.09,.5,.3),T,.02)
    finish(name)
ALL={'sc_gol':lambda n:shell(n,'gol',True,True,1,1),'sc_fusca':lambda n:shell(n,'fusca',True,True,1,2),'sc_kombi':lambda n:shell(n,'kombi',False,False,1,3),'sc_opala':lambda n:shell(n,'opala',False,True,1.2,4),'sc_uno':lambda n:shell(n,'uno',True,False,1,5),'sc_chevette':lambda n:shell(n,'chevette',False,True,1,6),'sc_c20':lambda n:shell(n,'c20',True,True,1,7),
 'cr_gol':lambda n:crushed(n,'gol',.5,1),'cr_opala':lambda n:crushed(n,'opala',.5,2),'cr_fusca':lambda n:crushed(n,'fusca',.52,3),'cr_monza':lambda n:crushed(n,'monza',.48,4),'cr_kombi':lambda n:crushed(n,'kombi',.55,5),'fardo_a':lambda n:bale(n,1),'fardo_b':lambda n:bale(n,9),
 'porta_gol':lambda n:door(n,'gol'),'porta_fusca':lambda n:door(n,'fusca'),'capo_gol':lambda n:hood(n,'gol'),'capo_fusca':lambda n:hood(n,'fusca'),'motor_velho':engine,'guindaste':crane}
for n in (A or ALL): ALL[n](n)
