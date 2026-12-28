"""Models of the Vale do Apito.  blender -b --factory-startup -P Tools/vale_models.py -- [names...] [preview=dir]"""
import sys,os,random; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from bx import *
A=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []; PV=next((a[8:] for a in A if a.startswith('preview=')),None); A=[a for a in A if '=' not in a]
BRICK='P=red_brick_03;m=2.6;c=e6cdbd'; PLAST='P=worn_plaster_wall;m=3;c=%s'; TILE='P=clay_roof_tiles_02;m=2.2;c=c9a18c'; IRON='P=corrugated_iron;m=2;c=b98a6c'; WOOD='P=wooden_planks;m=1.7;c=a8937c'; DECK='P=wood_floor_deck;m=1.8;c=9c8468'; STONE='P=concrete_wall_006;m=2.4;c=c4b8a4'; FLOOR='P=concrete_floor_worn_001;m=3;c=c9bba6'
RUST='C=7a4a30;s=.25;m=.5'; STEEL='C=4c5154;s=.4;m=.7'; BRASS='C=c79a3c;s=.75;m=.9'; DARK='C=2a2622;s=.2'
def wall(p0,p1,h,th,m,holes=(),cell=1.05,top=None,z0=0,arch=(),step=False):
    """Wall of small cells with openings. holes: (u0,u1,v0,v1) along the wall. top(u)=height there. arch: indexes of holes with a round head."""
    a=Vector((p0[0],p0[1],0)); b=Vector((p1[0],p1[1],0)); L=(b-a).length; d=(b-a)/L; n=Vector((-d.y,d.x,0))*(th/2)
    us={0,L}; vs={0,h}
    for (u0,u1,v0,v1) in holes: us|={max(0,u0),min(L,u1)}; vs|={max(0,v0),min(h,v1)}
    def fill(s):
        s=sorted(s); o=[]
        for i in range(len(s)-1):
            if s[i+1]-s[i]<.02: continue
            k=max(1,round((s[i+1]-s[i])/cell)); o+=[s[i]+(s[i+1]-s[i])*j/k for j in range(k)]
        return o+[s[-1]]
    U=fill(us); V=fill(vs)
    def solid(i,j):
        if i<0 or j<0 or i>=len(U)-1 or j>=len(V)-1: return False
        u=(U[i]+U[i+1])/2; v=(V[j]+V[j+1])/2
        for (u0,u1,v0,v1) in holes:
            if u0<u<u1 and v0<v<v1: return False
        return top is None or (v<top(u) if step else V[j]<max(top(U[i]),top(U[i+1]))-.02)
    P=lambda u,v,s: a+d*u+n*s+Vector((0,0,z0+(v if step or top is None else min(v,top(u))))); vv=[];ff=[]
    def q(*c): k=len(vv); vv.extend(c); ff.append((k,k+1,k+2,k+3))
    for i in range(len(U)-1):
        for j in range(len(V)-1):
            if not solid(i,j): continue
            u0,u1,v0,v1=U[i],U[i+1],V[j],V[j+1]
            for s in (-1,1): q(*[P(*c,s) for c in ((u0,v0),(u1,v0),(u1,v1),(u0,v1))][::-s])
            for (di,dj,c0,c1) in ((-1,0,(u0,v0),(u0,v1)),(1,0,(u1,v1),(u1,v0)),(0,1,(u0,v1),(u1,v1)),(0,-1,(u1,v0),(u0,v0))):
                if not solid(i+di,j+dj): q(P(*c0,1),P(*c1,1),P(*c1,-1),P(*c0,-1))
    me=bpy.data.meshes.new('wall'); me.from_pydata([tuple(v) for v in vv],[],ff); o=bpy.data.objects.new('wall',me); bpy.context.scene.collection.objects.link(o); weld(o); o.data.materials.append(mat(m))
    for k in arch: # voussoir ring that makes the head look round
        u0,u1,v0,v1=holes[k]; r=(u1-u0)/2; c=(u0+u1)/2; seg=8
        for i in range(seg):
            t0=math.pi*i/seg; t1=math.pi*(i+1)/seg; e=[]
            for s in (-1.12,1.12):
                e+=[P(c+math.cos(t0)*r,v1-r+math.sin(t0)*r,s),P(c+math.cos(t0)*(r+.24),v1-r+math.sin(t0)*(r+.24),s),P(c+math.cos(t1)*(r+.24),v1-r+math.sin(t1)*(r+.24),s),P(c+math.cos(t1)*r,v1-r+math.sin(t1)*r,s)]
            new('arch',e,[(0,1,2,3),(4,7,6,5),(1,5,6,2),(0,3,7,4)],mat(m))
        for s in (-1,1): # corners above the arc
            pts=[P(c+s*r,v1,0)]+[P(c+s*math.cos(math.pi/2*i/4)*r,v1-r+math.sin(math.pi/2*i/4)*r,0) for i in range(5)]; off=n; vs2=[p+off for p in pts]+[p-off for p in pts]; k2=len(pts); new('sp',vs2,[tuple(range(k2)),tuple(range(2*k2-1,k2-1,-1))]+[(i,i+1,k2+i+1,k2+i) for i in range(1,k2-1)],mat(m))
    return o
def slab(x0,x1,y0,y1,z,th,m,cell=1.2,skip=None,slope=None):
    """Sheet of cells (floor or roof). slope(x,y)=height. skip(x,y): missing piece."""
    nx=max(1,round((x1-x0)/cell)); ny=max(1,round((y1-y0)/cell)); f=slope or (lambda x,y:z)
    X=[x0+(x1-x0)*i/nx for i in range(nx+1)]; Y=[y0+(y1-y0)*i/ny for i in range(ny+1)]; ok=lambda i,j: 0<=i<nx and 0<=j<ny and not (skip and skip((X[i]+X[i+1])/2,(Y[j]+Y[j+1])/2)); vv=[];ff=[]
    def q(*c): k=len(vv); vv.extend(c); ff.append((k,k+1,k+2,k+3))
    for i in range(nx):
        for j in range(ny):
            if not ok(i,j): continue
            c=[(X[i],Y[j]),(X[i+1],Y[j]),(X[i+1],Y[j+1]),(X[i],Y[j+1])]; T=[(x,y,f(x,y)) for x,y in c]; B=[(x,y,f(x,y)-th) for x,y in c]; q(*T); q(*B[::-1])
            for k,(di,dj) in enumerate(((0,-1),(1,0),(0,1),(-1,0))):
                if not ok(i+di,j+dj): e=(k+1)%4; q(B[k],B[e],T[e],T[k])
    me=bpy.data.meshes.new('slab'); me.from_pydata(vv,[],ff); o=bpy.data.objects.new('slab',me); bpy.context.scene.collection.objects.link(o); weld(o); o.data.materials.append(mat(m)); return o
def beam(a,b,w,h,m):
    a=Vector(a); b=Vector(b); d=b-a; o=box('beam',(a+b)/2,(d.length,w,h),mat(m)); o.rotation_euler=d.to_track_quat('X','Z').to_euler(); return o
def frame(x,y,z,w,h,m,along='x',t=.09,cross=True):
    """Window frame with bars in an opening (x,y centre, z bottom)."""
    X=lambda u,v,su,sv: box('fr',(x+(u if along=='x' else 0),y+(0 if along=='x' else u),z+v),((su if along=='x' else .07),(.07 if along=='x' else su),sv),mat(m))
    X(-w/2+t/2,h/2,t,h); X(w/2-t/2,h/2,t,h); X(0,t/2,w-2*t,t); X(0,h-t/2,w-2*t,t)
    if cross: X(0,h/2,t*.6,h-2*t); X(0,h*.55,w-2*t,t*.6)
def rnd(s): random.seed(s)

def usina():
    reset(); rnd(4); W=13; D=13; H=6.4; win=[(1.2+i*3.3,2.7+i*3.3,1.5,4.3) for i in range(8)]
    front=[w for i,w in enumerate(win) if i not in (3,4)]+[(10.9,15.1,-.1,4.6)]
    wall((-W,0),(W,0),H,.42,BRICK,front,arch=range(len(front)))
    wall((W,D),(-W,D),H,.42,BRICK,win,arch=range(8),top=lambda u: H if u<15 else H-1.1*abs(math.sin(u*1.7)))
    g=lambda u: H+3.1*(1-abs(u-D/2)/(D/2))
    wall((W,0),(W,D),H+3.1,.42,BRICK,[(2,3.5,1.5,4.3),(9.5,11,1.5,4.3),(5.4,7.6,6,7.6)],top=g,arch=(0,1),cell=.8); wall((-W,D),(-W,0),H+3.1,.42,BRICK,[(4.9,8.1,-.1,3.6),(5.6,7.4,6,7.6)],top=g,arch=(0,),cell=.8)
    for i in range(9): x=-W+.0+i*3.25; [box('pil',(x if 0<i<8 else x*.985,y,H/2),(.62,.3,H),mat(BRICK)) for y in ((-.3,D+.3) if i!=4 else (D+.3,))]
    for y in (-.27,D+.27): box('corn',(0,y,H-.12),(2*W+.5,.34,.24),mat(BRICK)); 
    # roof: trusses and sheets, some blown away
    for i in range(9):
        x=-W+.5+i*3.12
        for s in (0,D): beam((x,s,H+.02),(x,D/2,H+3.02),.12,.2,WOOD)
        beam((x,.2,H+.1),(x,D-.2,H+.1),.12,.18,WOOD); beam((x,D/2,H+.1),(x,D/2,H+3),.1,.12,WOOD)
    for k in range(1,6):
        for s in (-1,1): y=D/2+s*D/2*k/5.5; z=H+3.14-3.1*k/5.5; box('pur',(0,y,z),(2*W,.09,.11),mat(WOOD))
    hole={(int(random.uniform(-10,9)),random.choice((0,1)),random.randint(0,4)) for _ in range(15)}
    def sk(x,y): return any(abs(x-(hx+.5))<1.3 and (y>D/2)==bool(s) and abs(abs(y-D/2)-(r+.7)*1.2)<.9 for hx,s,r in hole)
    slab(-W-.4,W+.4,-.5,D/2,0,.035,IRON,1.3,sk,lambda x,y:H+3.24-(D/2-y)*3.1/(D/2)); slab(-W-.4,W+.4,D/2,D+.5,0,.035,IRON,1.3,sk,lambda x,y:H+3.24-(y-D/2)*3.1/(D/2))
    slab(-W+.2,W-.2,.2,D-.2,.12,.14,FLOOR,1.6)
    # office in the corner
    wall((8.6,D-.2),(8.6,8.6),3,.16,PLAST%'c8bfa4',[(1.2,2.2,-.1,2.2)]); wall((8.6,8.6),(W-.2,8.6),3,.16,PLAST%'c8bfa4',[(1.2,3.2,1,2.2)]); slab(8.55,W-.2,8.55,D-.2,3.08,.08,WOOD)
    # the cane mill: bed, three rollers, gears, flywheel
    M=lambda n,l,s,m,**k: box(n,(l[0]-4,l[1]+6.4,l[2]),s,mat(m),**k)
    M('bed',(0,0,.42),(3.4,2.2,.6),STONE,bevel=.05)
    for s in (-1,1): M('side',(s*1.25,0,1.35),(.24,1.9,1.3),STEEL,bevel=.06); M('cap',(s*1.25,0,2.1),(.34,1.2,.26),RUST,bevel=.06)
    for y,z in ((-.52,1.15),(.52,1.15),(0,1.78)): cyl('roll',(-4,6.4+y,z),.42,2.3,mat(STEEL),rot=(0,90,0),sides=20); cyl('shaft',(-4,6.4+y,z),.12,3.7,mat(RUST),rot=(0,90,0),sides=12)
    def gear(x,y,z,r,t,n):
        pr=[]
        for i in range(n*2):
            for q in (0,1): a=math.pi*2*(i+q*.6)/(n*2); rr=r+(.09 if i%2 else 0); pr.append((rr*math.cos(a),rr*math.sin(a)))
        k=len(pr); inn=[(math.cos(2*math.pi*i/k)*r*.82,math.sin(2*math.pi*i/k)*r*.82) for i in range(k)]; v=[(-t/2,a,b) for a,b in pr]+[(t/2,a,b) for a,b in pr]+[(-t/2,a,b) for a,b in inn]+[(t/2,a,b) for a,b in inn]; f=[]
        for i in range(k): j=(i+1)%k; f+=[(i,j,k+j,k+i),(2*k+i,3*k+i,3*k+j,2*k+j),(i,2*k+i,2*k+j,j),(k+i,k+j,3*k+j,3*k+i)]
        new('gear',v,f,mat(RUST),(x,y,z))
        for i in range(6): a=math.pi*i/3; o=box('spoke',(x,y+math.cos(a)*r*.42,z+math.sin(a)*r*.42),(t*.7,r*.84,.12),mat(RUST),rot=(math.degrees(a),0,0))
        cyl('hub',(x,y,z),r*.16,t*1.5,mat(STEEL),rot=(0,90,0),sides=14)
    gear(-6.05,6.4,1.78,.75,.2,16); gear(-6.05,7.75,2.05,1.55,.2,34) if False else gear(-6.05,8.32,1.95,1.12,.2,24); gear(-2,7.9,1.95,1.72,.16,30)
    cyl('sh2',(-4,8.1,1.95),.11,4.4,mat(STEEL),rot=(0,90,0),sides=12); M('chute',(0,-2,2.1),(1.9,2.1,.06),IRON,rot=(-28,0,0)); [beam((-4+s*.9,3.6,.1),(-4+s*.9,3.7,2.5),.1,.1,WOOD) for s in (-1,1)]
    # boiler with brick saddle and pipes, whistle stand
    cyl('boiler',(4.6,9.4,1.9),1.25,5.4,mat(STEEL),rot=(0,90,0),sides=28,bevel=.05); [cyl('hoop',(4.6+k,9.4,1.9),1.29,.09,mat(RUST),rot=(0,90,0),sides=28) for k in (-2.2,-.8,.8,2.2)]
    for k in (-1.7,1.7): box('sad',(4.6+k,9.4,.6),(.7,2.5,1.1),mat(BRICK))
    cyl('door',(1.84,9.4,1.55),.42,.12,mat(RUST),rot=(0,90,0),sides=18); cyl('dome',(5.2,9.4,3.3),.42,.7,mat(STEEL),sides=18,bevel=.08); tube('pipe',[(5.2,9.4,3.6),(5.2,9.4,4.6),(5.2,8.2,5),(5.2,2.2,5),(5.2,1.1,5),(5.2,1.1,1.5)],.085,mat(RUST),8); tube('pipe2',[(6.6,9.4,3.1),(6.6,9.4,5.4),(6.6,12.7,5.4)],.13,mat(RUST),8)
    cyl('gauge',(1.8,8.85,2.5),.16,.08,mat(BRASS),rot=(0,90,0),sides=16)
    # fallen things
    for i in range(12): box('rub',(random.uniform(-12,12),random.choice((random.uniform(.6,2.4),random.uniform(10.8,12.4))),.2),(random.uniform(.2,.5),random.uniform(.12,.3),.14),mat(BRICK),rot=(random.uniform(-9,9),0,random.uniform(0,180)))
    beam((-10.5,4,.2),(-7.6,1.6,4.2),.14,.2,WOOD); slab(-10.8,-9.2,8.6,10.8,0,.03,IRON,1,None,lambda x,y:.25+(y-8.6)*.16)
    export('world/vale_usina',dist=1.1)
def chamine():
    reset(); prof=[(1.9,0),(1.9,2.6),(1.55,2.9)]+[(1.52-.62*i/11,2.9+i*2) for i in range(12)]+[(1.12,24.95),(1.12,25.5),(.8,25.6),(.8,24)]; o=lathe('ch',(0,0,0),prof,mat(BRICK),sides=12,smooth=20)
    for z in (6,10,14,18,22): cyl('h',(0,0,z),1.52-.62*(z-2.9)/22+.05,.1,mat(RUST),sides=12)
    for z in range(4,25): tube('r',[(1.42-.62*(z-2.9)/22,-.2,z),(1.72-.62*(z-2.9)/22,-.2,z),(1.72-.62*(z-2.9)/22,.2,z),(1.42-.62*(z-2.9)/22,.2,z)],.02,mat(RUST),4)
    export('world/vale_chamine',dist=1)
def casa(name,col,ruin):
    reset(); rnd(len(name)*7); W=3.2; D=5.6; H=2.9; m=PLAST%col; T=1.5; w=(1.0,2.0)
    g=lambda u: H+T*(1-abs(u-D/2)/(D/2)); br=(lambda u: 1.3+1.5*abs(math.sin(u*2.1+1))) if ruin else None
    wall((-W,0),(W,0),H,.2,m,[(.8,2.0,1,2.1),(3.7,4.65,-.1,2.15)],cell=.7); wall((W,D),(-W,D),H,.2,m,[(1.2,2.2,1.05,2.05),(4.4,5.3,-.1,2.1)],cell=.7,top=br)
    wall((-W,D),(-W,0),H+T,.2,m,[(2.3,3.4,1,2.1)],top=g,cell=.6); wall((W,0),(W,D),H+T,.2,m,[] if not ruin else [(2.2,3.3,1,2.1)],top=(lambda u: g(u) if u<2.6 else 1+1.6*abs(math.sin(u*3))) if ruin else g,cell=.6)
    wall((0.2,.1),(.2,D-.1),H,.12,m,[(2.9,3.8,-.1,2.1)],cell=.7); slab(-W+.1,W-.1,.1,D-.1,.1,.12,FLOOR,1.1); slab(-W-.15,W+.15,-1.9,-.1,.08,.16,STONE,1)
    for z in (.32,): [box('base',(0,y,z-.12),(2*W+.24,.05,.4),mat(STONE)) for y in (-.12,D+.12)]
    sk=(lambda x,y: x>.6 and y>1.6 or random.random()<.05) if ruin else (lambda x,y: random.random()<.03)
    P=T/(D/2); slab(-W-.35,W+.35,-.35,D/2,0,.09,TILE,.75,sk,lambda x,y:H+T+.14-(D/2-y)*P); slab(-W-.35,W+.35,D/2,D+.35,0,.09,TILE,.75,sk,lambda x,y:H+T+.14-(y-D/2)*P)
    for k in range(5):
        x=-W+.1+k*1.55
        for s in (0,D): beam((x,s,H-.02),(x,D/2,H+T-.02),.08,.12,WOOD)
    cyl('ridge',(0 if not ruin else -1.4,D/2,H+T+.13),.11,2*W+.7 if not ruin else 4.2,mat(TILE),rot=(0,90,0),sides=8)
    # porch
    slab(-W-.35,W+.35,-2.1,-.3,0,.06,TILE,.75,(lambda x,y: x>1.4) if ruin else None,lambda x,y:2.18+(y+2.1)*.3); [box('post',(x,-1.85,1.1),(.12,.12,2.1),mat(WOOD),rot=(0,9 if ruin and x>2 else 0,0)) for x in (-W+.05,-1,1.1,W-.05)]; box('pl',(0 if not ruin else -.9,-1.85,2.1),(2*W+.4 if not ruin else 4.6,.12,.12),mat(WOOD))
    # shutters and door
    B='C=%s;s=.2'%{'d8c8a4':'3f6b5a','b4c2ba':'7a3f34','d6b6a6':'4a6a88'}[col]
    for u,s in ((.8,-1),(2.0,1)): box('sh',(-W+u+s*.3,-.16,1.55),(.58,.05,1.1),mat(B),rot=(0,0,s*-8)); 
    box('door',(-W+4.65+.02,.42,1.05),(.05,.9,2.08),mat(B),rot=(0,0,-14)); frame(-W+1.7+3.0 if False else W-1.7,D,1.05,1,1,B,cross=True)
    if ruin:
        for i in range(16): box('t',(random.uniform(.6,3),random.uniform(1.4,5.3),.16+random.random()*.2),(.4,.3,.07),mat(TILE),rot=(random.uniform(-25,25),random.uniform(-25,25),random.uniform(0,180)))
        beam((1,2,.2),(2.9,4.6,2.1),.09,.13,WOOD); beam((2.3,1,.2),(.7,4.9,1.4),.08,.12,WOOD)
    export('world/'+name,dist=.8)
def capela():
    reset(); W=2.7; D=8.6; H=3.6; m=PLAST%'efe6d2'; T=1.9; B='C=3c5f86;s=.25'
    g=lambda u: H+T*(1-abs(u-W)/W); esp=lambda u: 6.9 if abs(u-W)<1.05 else 5.5 if abs(u-W)<1.7 else 4.3
    wall((-W,0),(W,0),6.9,.34,m,[(W-.8,W+.8,-.1,2.7),(W-.45,W+.45,3.6,4.5),(W-.5,W+.5,5.15,6.3)],step=True,top=esp,cell=.55,arch=(0,1,2)); wall((W,D),(-W,D),H+T,.26,m,[(W-.4,W+.4,3.3,4.1)],top=g,cell=.6)
    for s in (-1,1): wall((s*W,0),(s*W,D),H,.26,m,[(1.9,2.7,1.5,2.9),(4.2,5,1.5,2.9),(6.4,7.2,1.5,2.9)],cell=.65,arch=(0,1,2)); [frame(s*W,y,1.5,.8,1.4,B,'y') for y in (2.3,4.6,6.8)]
    P=T/W
    for s in (-1,1): slab(min(0,s*(W+.35)),max(0,s*(W+.35)),.15,D+.3,0,.09,TILE,.7,lambda x,y: s>0 and abs(y-6)<.5 and 1<x<1.8,lambda x,y:H+T+.12-abs(x)*P)
    for k in range(5): y=.7+k*1.8; [beam((s*W,y,H),(0,y,H+T-.02),.09,.13,WOOD) for s in (-1,1)]; beam((-W,y,H+.35),(W,y,H+.35),.09,.12,WOOD)
    slab(-W+.1,W-.1,.1,D-.1,.14,.16,FLOOR,.9); slab(-W+.1,W-.1,6.7,D-.1,.3,.17,FLOOR,.9); box('altar',(0,7.6,.8),(1.9,.7,1),mat(PLAST%'dcd0b8'),bevel=.03); box('mesa',(0,7.6,1.34),(2.1,.86,.08),mat(WOOD),bevel=.02); box('step',(0,-.6,.06),(2.6,.9,.16),mat(STONE),bevel=.03)
    for k in range(4):
        for s in (-1,1):
            y=1.9+k*1.05; box('seat',(s*1.35,y,.56),(1.7,.36,.05),mat(DECK),rot=(0,0,3 if k==2 and s>0 else 0)); box('back',(s*1.35,y-.2,.86),(1.7,.04,.4),mat(DECK),rot=(-9,0,0)); [box('esp',(s*1.35+q*.74,y-.19,.62),(.06,.07,.94),mat(DECK),rot=(-4,0,0)) for q in (-1,1)]; [box('leg',(s*1.35+q*.7,y,.34),(.06,.34,.42),mat(DECK)) for q in (-1,1)]
    box('c1',(0,0,7.45),(.09,.09,1.1),mat(STEEL)); box('c2',(0,0,7.6),(.6,.09,.09),mat(STEEL)); box('c3',(0,D-.18,2.75),(.08,.06,1.3),mat(WOOD)); box('c4',(0,D-.18,2.98),(.76,.06,.08),mat(WOOD)); box('faixa',(0,-.18,.45),(2*W+.36,.03,.9),mat(PLAST%'7f9fc0')) if False else None
    for s in (-1,1): box('dr',(s*1.12,-.5,1.3),(.06,.76,2.4),mat(B),rot=(0,0,s*14)); 
    box('bb',(0,0,6.05),(1.1,.1,.1),mat(WOOD))
    export('world/vale_capela',dist=.9)
    reset(); lathe('sino',(0,0,0),[(.02,.02),(.27,-.0),(.3,.03),(.24,.1),(.18,.26),(.155,.42),(.09,.5),(.02,.52)],mat(BRASS),sides=24); cyl('eye',(0,0,.55),.05,.1,mat(STEEL),sides=10); ball('bad',(0,0,.02),.1,mat(STEEL),seg=10); export('world/vale_sino',ao=True)
def armazem():
    reset(); W=5; D=7.4; H=3.7; m=PLAST%'d2c8ae'; B='C=6a3b2a;s=.2'
    wall((-W,0),(W,0),H+1.5,.26,m,[(1,2.4,-.1,2.6),(4.2,5.8,1,2.5),(7.4,8.8,-.1,2.6)],step=True,top=lambda u: H+1.5 if abs(u-W)<2.6 else H+.9,cell=.7); wall((W,D),(-W,D),H,.24,m,[(4,5,-.1,2.2)],cell=.85)
    for s in (-1,1): wall((s*W,0),(s*W,D),H+.3,.24,m,[(4,5.2,1.7,2.6)],top=lambda u:H+.3-u*.1,cell=.85)
    slab(-W-.1,W+.1,.15,D+.3,0,.05,IRON,1.1,lambda x,y: 1<x<3 and 4<y<5.4,lambda x,y:H+.18-y*.12); slab(-W+.1,W-.1,.1,D-.1,.16,.18,DECK,1.1); slab(-W-.2,W+.2,-2.2,-.1,.12,.2,STONE,1.1)
    slab(-W-.2,W+.2,-2.4,-.12,0,.05,IRON,1.1,None,lambda x,y:2.95+(y+2.4)*.16); [box('post',(x,-2.15,1.5),(.13,.13,2.85),mat(WOOD)) for x in (-4.9,-1.7,1.7,4.9)]; box('b',(0,-2.15,2.86),(10.2,.12,.12),mat(WOOD))
    box('fx',(0,-.17,3.62),(6.4,.05,.72),mat('C=8a4a2c;s=.15')); [box('cn',(0,-.15,z),(10.2,.1,.1),mat(PLAST%'a89868')) for z in (3.18,)]
    frame(0,0,1,1.6,1.5,B); [box('tab',(q*.05,-.17,1.35+i*.4),(1.9,.03,.16),mat(WOOD),rot=(0,q*4,0)) for i,q in enumerate((1,-1,1))]
    box('d1',(3.1,-.16,1.3),(1.5,.07,2.6),mat(B)); [box('dt',(3.1,-.22,z),(1.7,.03,.17),mat(WOOD),rot=(0,a,0)) for z,a in ((1.7,14),(1.1,-10))] # closed door with boards; the other one is open
    box('d2',(-3.96,.75,1.3),(.07,1.3,2.55),mat(B),rot=(0,0,8))
    box('counter',(0,3.6,.66),(6.2,.7,1),mat(DECK),bevel=.02); box('ctop',(0,3.55,1.19),(6.5,.86,.06),mat(WOOD),bevel=.015)
    for x in (-3.4,0,3.4):
        for z in (.5,1.15,1.8,2.45): box('sh',(x,6.95,z),(3.1,.5,.05),mat(DECK),rot=(0,5 if x==3.4 and z==1.8 else 0,0))
        [box('sv',(x+q*1.55,6.95,1.35),(.06,.5,2.5),mat(DECK)) for q in (-1,1)]
    export('world/vale_armazem',dist=.9)
def caixa():
    reset(); Z=6.2
    for sx in (-1,1):
        for sy in (-1,1): beam((sx*1.75,sy*1.75,0),(sx*1.2,sy*1.2,Z+.07),.2,.2,WOOD); box('ft',(sx*1.75,sy*1.75,.1),(.5,.5,.3),mat(STONE))
    q=lambda z:1.75-.55*z/Z
    for z0,z1 in ((.5,3),(3.2,5.8)):
        for s in (-1,1):
            for a,b in ((1,-1),(-1,1)): beam((a*q(z0),s*q(z0),z0),(b*q(z1),s*q(z1),z1),.05,.1,RUST); beam((s*q(z0),a*q(z0),z0),(s*q(z1),b*q(z1),z1),.05,.1,RUST)
    slab(-1.8,1.8,-1.8,1.8,Z+.12,.12,DECK,.9); cyl('tank',(0,0,Z+1.49),1.6,2.8,mat('C=8a5a3c;s=.25;m=.3'),sides=28); [cyl('h',(0,0,Z+z),1.63,.08,mat(RUST),sides=28) for z in (.3,1.1,1.95,2.8)]; cyl('roof',(0,0,Z+3.3),1.85,.9,mat(IRON),r2=.08,sides=28)
    tube('p',[(0,0,Z),(0,0,.6),(.9,0,.3)],.07,mat(RUST),6); [beam((s*.22,-1.95,0),(s*.22,-1.72,Z+3),.05,.05,RUST) for s in (-1,1)]; [box('rg',(0,-1.95+.23*z/(Z+3),z),(.44,.04,.04),mat(RUST)) for z in [.4+i*.42 for i in range(21)]]
    export('world/vale_caixa',dist=.8)
def galpao():
    reset(); rnd(9); W=3.6; D=6; H=3; 
    wall((-W,0),(W,0),H+.9,.12,WOOD,[(2.2,5,-.1,2.7)],cell=.7); wall((W,D),(-W,D),H,.12,WOOD,[(5.6,6.4,1.5,2.2)],cell=.7); [wall((s*W,0),(s*W,D),H+.9,.12,WOOD,[] if s<0 else [(2,2.9,1.5,2.2)],top=lambda u:H+.9-u*.15,cell=.7) for s in (-1,1)]
    for x in (-W,W):
        for y in (0,D): box('p',(x,y,1.7),(.2,.2,3.4+(.5 if y==0 else -.5)),mat(WOOD))
    slab(-W-.4,W+.4,-.5,D+.4,0,.04,IRON,1,None,lambda x,y:H+1-y*.15); slab(-W+.1,W-.1,.1,D-.1,.08,.1,FLOOR,1); [beam((x,0,H+.86),(x,D,H-.04),.1,.14,WOOD) for x in (-2.4,0,2.4)]
    for z in (.7,1.4,2.1): box('sh',(-3.2,3.2,z),(.6,4.6,.05),mat(DECK)); box('sh2',(0,5.65,z),(4.6,.5,.05),mat(DECK))
    [box('sv',(-3.2,y,1.1),(.6,.06,2.1),mat(DECK)) for y in (.95,3.2,5.45)]; [box('sv',(x,5.65,1.1),(.06,.5,2.1),mat(DECK)) for x in (-2.3,0,2.3)]
    export('world/vale_galpao',dist=.8)
def paiol():
    """Vaulted store under an earth mound, brick mouth facing -Y."""
    reset(); R=2.3; D=9; n=10; v=[];f=[]
    pr=[(-R,0),(-R,1.5)]+[(-R*math.cos(math.pi*i/n),1.5+R*.78*math.sin(math.pi*i/n)) for i in range(1,n)]+[(R,1.5),(R,0)]; k=len(pr); ny=8
    for j in range(ny+1): v+=[(x,D*j/ny,z) for x,z in pr]
    for j in range(ny): f+=[(j*k+i,j*k+i+1,(j+1)*k+i+1,(j+1)*k+i) for i in range(k-1)]
    f.append(tuple(ny*k+i for i in range(k))); me=bpy.data.meshes.new('vault'); me.from_pydata(v,[],f); o=bpy.data.objects.new('vault',me); bpy.context.scene.collection.objects.link(o); o.data.materials.append(mat(BRICK)); o.data.flip_normals()
    if o.data.polygons[0].normal.x<0: o.data.flip_normals()
    slab(-R,R,0,D,.05,.1,FLOOR,1); wall((-4.2,0),(4.2,0),4.3,.5,BRICK,[(4.2-R,4.2+R,-.1,3.22)],top=lambda u:4.3-.35*abs(u-4.2)*.6,cell=.6,arch=(0,)) 
    for i in range(12): t=math.pi*(i+.5)/12; box('vs',(-R*1.06*math.cos(t),-.06,1.5+R*.84*math.sin(t)),(.3,.6,.46),mat(STONE),rot=(0,-90+math.degrees(t),0)) if False else None
    vv=[];ff=[];nx=16;my=12
    for j in range(my+1):
        for i in range(nx+1):
            x=-7+14*i/nx; y=.2+(D+4.6)*j/my; e=max(0,1-(abs(x)/7)**2.4); q=1 if y<D-.5 else max(0,1-((y-D+.5)/5)**2); vv.append((x,y,-.3+4.55*e**.55*q**.6+.12*math.sin(x*3+y*2)))
    for j in range(my): ff+=[(j*(nx+1)+i,j*(nx+1)+i+1,(j+1)*(nx+1)+i+1,(j+1)*(nx+1)+i) for i in range(nx)]
    # front of the mound closes against the wall
    base=len(vv); vv+=[(vv[i][0],.2,-.3) for i in range(nx+1)]; ff+=[(base+i,base+i+1,i+1,i) for i in range(nx) if abs(-7+14*(i+.5)/nx)>3.9]
    new('terra',vv,ff,mat('P=leafy_grass;m=3;c=6f8f4e'),smooth=60)
    export('world/vale_paiol',dist=.9)
def trole():
    reset(); box('b',(0,0,.62),(1.5,2.6,.16),mat(DECK),bevel=.02); [box('r',(0,y,.62),(1.6,.12,.24),mat(RUST)) for y in (-1.32,1.32)]
    for y in (-.8,.8): cyl('ax',(0,y,.3),.05,1.2,mat(STEEL),rot=(0,90,0),sides=8); [(cyl('w',(s*.5,y,.3),.26,.1,mat(RUST),rot=(0,90,0),sides=18),cyl('fl',(s*.43,y,.3),.31,.03,mat(RUST),rot=(0,90,0),sides=18)) for s in (-1,1)]
    for s in (-1,1): [box('st',(s*.7,y,1.1),(.08,.08,.86),mat(WOOD)) for y in (-1.2,0,1.2)]; [box('pl',(s*.75,0,z),(.03,2.6,.2),mat(WOOD),rot=(1.5 if z>1 else 0,0,0)) for z in (.9,1.25)]
    export('world/vale_trole')
def bomba():
    reset(); C='C=a8352c;s=.35'; box('b',(0,0,.08),(.8,.6,.16),mat(STONE),bevel=.02); box('c',(0,0,.85),(.56,.42,1.4),mat(C),bevel=.06); box('fc',(0,-.215,1.1),(.42,.03,.42),mat('C=e6dcc0;s=.4'),bevel=.01); cyl('dial',(0,-.235,1.1),.17,.02,mat('C=f4efe0;s=.5'),rot=(90,0,0),sides=20); box('nd',(.03,-.25,1.14),(.015,.01,.14),mat(DARK),rot=(0,30,0)); box('cap',(0,0,1.6),(.62,.48,.1),mat(C),bevel=.03); lathe('globe',(0,0,1.66),[(.09,0),(.11,.05),(.2,.14),(.22,.26),(.19,.38),(.08,.45),(.01,.46)],mat('C=efe8d2;s=.6'),sides=20); tube('h',[(.3,0,1.2),(.44,0,1.1),(.46,0,.6),(.42,0,.3),(.36,0,.5),(.33,0,.95)],.022,mat(DARK),8); box('nz',(.32,0,1.05),(.06,.05,.22),mat(STEEL),bevel=.01); export('world/vale_bomba')
def pickup_tarp(): pass
ALL={'usina':usina,'chamine':chamine,'casa_a':lambda:casa('vale_casa_a','d8c8a4',False),'casa_b':lambda:casa('vale_casa_b','b4c2ba',False),'casa_c':lambda:casa('vale_casa_c','d6b6a6',True),'capela':capela,'armazem':armazem,'caixa':caixa,'galpao':galpao,'paiol':paiol,'trole':trole,'bomba':bomba}
for n in (A or ALL):
    ALL[n]()
    if PV and n!='capela': os.makedirs(PV,exist_ok=True); preview(os.path.join(PV,n+'.png'),(640,420),(.8,-1.5,.7),1.15,8)
