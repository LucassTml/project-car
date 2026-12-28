"""Models of the forest missions round the Vale do Apito.  blender -b --factory-startup -P Tools/mato_models.py -- [names...] [preview=dir]"""
import sys,os,random; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from bx import *
import bx; _add0=bx._add; bx._add=lambda o,m,*a,**k: _add0(o,mat(m) if isinstance(m,str) else m,*a,**k)
A=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []; PV=next((a[8:] for a in A if a.startswith('preview=')),None); A=[a for a in A if '=' not in a]
CLOTH='C=0c0b0e;s=.05'; EYE='C=e8ecd8;s=.6;e=dfe8c8;p=2'; WOOD='C=5c4a3a;s=.08;g=.3'; RUST='C=6a4630;s=.25;m=.5'; IRON='C=3c4144;s=.4;m=.6'; BRASS='C=b08a3a;s=.6;m=.85'; GLASS='G=ffe9b048'
def loft(name,rings,m,n=28,parent=None,loc=(0,0,0),angle=60,hem=True):
    """rings: (z, rx, ry, cx, cy, fold) from the bottom up; fold = depth of the cloth folds."""
    vv=[];ff=[]
    for (z,rx,ry,cx,cy,f) in rings:
        for i in range(n):
            a=2*math.pi*i/n; k=1+f*(math.sin(a*5+z*1.3)*.6+math.sin(a*9-z*2.1+1)*.4); vv.append((cx+math.cos(a)*rx*k,cy+math.sin(a)*ry*k,z-(f*.5*math.sin(a*7)+f*.35*math.sin(a*3+1) if hem and z<.05 else 0)))
    for j in range(len(rings)-1):
        for i in range(n): a,b=j*n+i,j*n+(i+1)%n; ff.append((a,b,b+n,a+n))
    k=len(vv); vv+=[(rings[-1][3],rings[-1][4],rings[-1][0]),(rings[0][3],rings[0][4],rings[0][0])]; t=(len(rings)-1)*n
    for i in range(n): ff.append((t+i,t+(i+1)%n,k)); ff.append(((i+1)%n,i,k+1))
    return new(name,vv,ff,m,loc,None,parent,angle)
def limb(name,pts,rs,m,parent=None,n=9,loc=(0,0,0)):
    """Tapering tube through points with a radius each."""
    vv=[];ff=[]; P=[Vector(p) for p in pts]
    for i,p in enumerate(P):
        d=(P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized(); u=d.cross(Vector((0,1,.02))).normalized(); w=d.cross(u)
        for k in range(n): a=2*math.pi*k/n; vv.append(p+(u*math.cos(a)+w*math.sin(a))*rs[i])
    for j in range(len(P)-1):
        for i in range(n): a,b=j*n+i,j*n+(i+1)%n; ff.append((a,b,b+n,a+n))
    k=len(vv); vv+=[P[0],P[-1]]; t=(len(P)-1)*n
    for i in range(n): ff.append(((i+1)%n,i,k)); ff.append((t+i,t+(i+1)%n,k+1))
    return new(name,vv,ff,m,loc,None,parent,70)
def comprido():
    """The tall one. 3.4 m, front to -Y. Head, eyes and arms are objects of their own so that the game can move them."""
    reset(); loft('body',[(0,.36,.31,0,.05,.30),(.12,.30,.26,0,.05,.24),(.45,.225,.20,.01,.045,.20),(.9,.185,.165,.015,.035,.15),(1.4,.165,.145,.01,.02,.11),(1.85,.168,.14,0,.0,.08),(2.2,.195,.145,-.005,-.012,.06),(2.5,.235,.15,-.01,-.02,.05),(2.68,.255,.135,-.012,-.03,.04),(2.78,.205,.115,-.012,-.045,.03),(2.85,.115,.09,-.012,-.06,.02),(2.93,.062,.062,-.012,-.075,0),(3.06,.048,.05,-.012,-.092,0),(3.17,.046,.046,-.012,-.105,0)],CLOTH,36)
    h=loft('head',[(-.055,.028,.034,0,-.012,0),(-.02,.052,.062,0,-.016,0),(.03,.069,.08,0,-.014,0),(.10,.081,.093,0,-.006,0),(.18,.085,.098,0,.002,0),(.25,.076,.09,0,.008,0),(.31,.052,.064,0,.012,0),(.34,.02,.026,0,.014,0)],CLOTH,22,None,(-.012,-.108,3.16))
    for s,n in ((-1,'eyeL'),(1,'eyeR')): ball(n,(s*.034,-.083,.135),(.017,.012,.024),EYE,(0,s*8,0),h,12)
    for s,n,z in ((-1,'armL',.62),(1,'armR',.86)):
        # one arm longer than the other, elbows a little too low
        L=2.62-z; p=[(0,0,0),(s*.055,.012,-.10),(s*.085,.03,-L*.32),(s*.105,.035,-L*.55),(s*.085,-.01,-L*.78),(s*.07,-.045,-L)]; a=limb(n,p,[.062,.066,.046,.036,.03,.021],CLOTH,None,10,(s*.215-.012,-.02,2.62))
        for i in range(4):
            u=(i-1.5)*.021; q=(s*.07+s*.004,-.045+u,-L); limb('f',[q,(q[0]+s*.012,q[1]+u*.55,-L-.10),(q[0]+s*.004,q[1]+u*.9-.012,-L-.20-(i%3)*.012),(q[0]-s*.012,q[1]+u*.8-.03,-L-.29-(i%2)*.02)],[.0105,.0095,.0075,.0025],CLOTH,a,6)
    fs=[o for o in bpy.data.objects if o.name.startswith('f')and o.name[:2] in('f','f.')]
    for n in ('armL','armR'):
        a=bpy.data.objects[n]; ks=[o for o in a.children]
        for o in ks: o.data.transform(o.matrix_local); o.matrix_local=Matrix(); o.parent=None; o.location=a.location
        bpy.context.view_layer.update(); join([a]+ks,n)
    export('world/comprido',merge=False,ao=True)
def vigia():
    """What it leaves behind: the same figure, a hand high, carved in black wood. Also rides on the bonnet."""
    reset(); W='C=241812;s=.42'; cyl('base',(0,0,.004),.026,.008,BRASS,None,28); loft('body',[(.008,.017,.015,0,0,.1),(.02,.0125,.0115,0,0,.1),(.045,.0095,.0085,0,0,.08),(.07,.0105,.0085,0,-.001,.05),(.083,.0135,.0085,0,-.002,.03),(.089,.0085,.006,0,-.003,0),(.094,.0036,.0036,0,-.004,0),(.102,.0032,.0032,0,-.005,0)],W,20,hem=False)
    for s in (-1,1): limb('arm',[(s*.0125,-.001,.084),(s*.0165,.001,.064),(s*.0165,-.002,.044),(s*.0135,-.006,.026+s*.003)],[.0036,.003,.0024,.0012],W,None,8)
    b=join([o for o in bpy.data.objects if o.name.startswith(('body','arm'))],'body'); h=loft('head',[(-.004,.0025,.003,0,0,0),(.002,.0056,.0066,0,-.001,0),(.011,.0068,.0078,0,0,0),(.018,.0058,.0068,0,.001,0),(.023,.0022,.0028,0,.001,0)],W,16,None,(0,-.0055,.103))
    for s in (-1,1): ball('eye',(s*.0029,-.0066,.0105),(.0024,.0016,.0032),EYE,None,h,10)
    export('world/vigia',merge=False,ao=False)
def lampiao():
    """Old oil lamp on a crooked post at the side of the forest path. Glass is its own object."""
    reset(); random.seed(4); limb('post',[(0,0,-.35),(.015,.01,.5),(-.02,.02,1.2),(.02,0,1.78),(.03,.0,1.9)],[.075,.068,.06,.052,.04],WOOD,None,9); limb('hook',[(.02,0,1.72),(.02,-.12,1.80),(.02,-.24,1.80),(.02,-.27,1.755)],[.012,.012,.011,.009],IRON,None,8)
    z=1.40; c=(.02,-.27); cyl('tank',(c[0],c[1],z),.062,.055,RUST,None,20,bevel=.008); cyl('burner',(c[0],c[1],z+.04),.034,.03,BRASS,None,16); cyl('top',(c[0],c[1],z+.262),.05,.03,RUST,None,18,r2=.03); cyl('top2',(c[0],c[1],z+.232),.058,.014,RUST,None,18)
    for i in range(4): a=math.pi/4+i*math.pi/2; tube('w',[(c[0]+math.cos(a)*.056,c[1]+math.sin(a)*.056,z+.02),(c[0]+math.cos(a)*.066,c[1]+math.sin(a)*.066,z+.13),(c[0]+math.cos(a)*.05,c[1]+math.sin(a)*.05,z+.235)],.0032,IRON,6)
    tube('handle',[(c[0]-.058,c[1],z+.235),(c[0]-.05,c[1],z+.33),(c[0],c[1],z+.365),(c[0]+.05,c[1],z+.33),(c[0]+.058,c[1],z+.235)],.0035,IRON,6); lathe('glass',(c[0],c[1],z+.05),[(.03,0),(.047,.04),(.05,.09),(.038,.15),(.034,.175)],GLASS,None,20); export('world/mato_lampiao')
def bomba():
    """Motor pump on a skid beside the stream: engine left, pump right. Places for battery (front left), belt (middle) and oil (top left) are empty."""
    reset(); G='C=3f6b52;s=.35;g=.35'
    for y in (-.24,.24): box('skid',(0,y,.05),(1.5,.09,.1),WOOD,.008)
    for x in (-.55,.55): box('cross',(x,0,.115),(.09,.62,.05),WOOD,.006)
    box('block',(-.36,.04,.36),(.42,.34,.40),G,.03); box('head',(-.36,.04,.61),(.36,.26,.12),G,.02)
    for i in range(7): box('fin',(-.36,.04,.565+i*.018),(.40,.30,.006),G)
    cyl('oilneck',(-.22,-.08,.70),.026,.07,IRON,None,14); cyl('tank',(-.36,.05,.80),.115,.34,RUST,(0,90,0),24,bevel=.02); cyl('exh',(-.62,.06,.56),.03,.26,RUST,(0,0,0),12); cyl('exh2',(-.62,.06,.73),.045,.14,RUST,None,14)
    cyl('pul1',(-.08,-.02,.33),.085,.045,IRON,(0,90,0),28,bevel=.006); cyl('sh1',(-.13,-.02,.33),.018,.1,IRON,(0,90,0),10); cyl('pul2',(-.08,-.02,.62-.0),.05,.045,IRON,(0,90,0),24,bevel=.005) if False else None
    cyl('pul2',(.10,.02,.33),.12,.045,IRON,(0,90,0),30,bevel=.006); lathe('volute',(.42,.02,.33),[(.02,-.09),(.15,-.08),(.19,-.03),(.19,.03),(.15,.08),(.02,.09)],G,(0,90,0),30); cyl('sh2',(.24,.02,.33),.018,.3,IRON,(0,90,0),10); box('foot',(.42,.02,.17),(.16,.3,.1),G,.01)
    cyl('out',(.42,.02,.58),.045,.18,IRON,None,16); cyl('fl',(.42,.02,.68),.075,.02,IRON,None,18); tube('pipe',[(.42,.02,.68),(.42,.02,.9),(.42,.2,1.0),(.42,.55,1.0)],.04,RUST,12); tube('suck',[(.52,.02,.33),(.78,.02,.31),(.98,-.1,.12),(1.1,-.3,-.35),(1.12,-.6,-.7)],.04,IRON,12)
    box('tray',(-.42,-.27,.15),(.34,.22,.02),IRON,.004); box('panel',(-.08,.22,.46),(.16,.03,.2),IRON,.006); cyl('key',(-.08,.20,.5),.014,.02,BRASS,(90,0,0),12); tube('cord',[(-.36,-.14,.42),(-.36,-.2,.44)],.012,'C=8a2c22;s=.3',8); export('world/mato_bomba')
ALL={'comprido':comprido,'vigia':vigia,'lampiao':lampiao,'bomba':bomba}
for n in (A or ALL):
    ALL[n]()
    if PV: os.makedirs(PV,exist_ok=True); preview(os.path.join(PV,n+'.png'),(420,640) if n!='bomba' else (640,420),(.35,-1.5,.25) if n!='bomba' else (.5,-1.4,.8),1.0,12)
