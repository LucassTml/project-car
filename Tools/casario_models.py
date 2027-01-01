"""Small things on houses and blocks of flats (World/Casario.cs).  blender -b --factory-startup -P Tools/casario_models.py -- [preview=dir]"""
import sys,os,math,random; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from bx import *
PV=next((a[8:] for a in sys.argv if a.startswith('preview=')),None); STEEL='C=8b8f92;s=.4;m=.5'; ALU='C=b4b8ba;s=.5;m=.5'; DARK='C=3a3c3d;s=.3'
def done(name):
    os.makedirs(os.path.join(OUT,'world'),exist_ok=True); export('world/casa_'+name)
    if PV: preview(os.path.join(PV,name+'.png'))
# television aerial: mast with guy ring, boom, rods that get shorter, a folded dipole
reset(); m=mat(STEEL); cyl('mast',(0,0,1.3),.02,2.6,m,sides=6); cyl('foot',(0,0,.03),.09,.06,m,sides=8); box('boom',(0,0,2.45),(.022,1.35,.022),m)
for i,(y,w) in enumerate(((-.62,.95),(-.42,.86),(-.2,.78),(-.02,.72),(.16,.66),(.34,.6),(.52,.55),(.64,.5))): cyl('rod%d'%i,(0,y,2.458),.0085,w,m,rot=(0,90,0),sides=5)
for z in (2.445,2.46): cyl('dip',(0,-.31,z),.011,.8,m,rot=(0,90,0),sides=5)
box('uhf',(0,-.005,1.9),(.36,.035,.3),mat('C=a7aaab;s=.3;m=.3')); box('boxa',(.04,0,1.72),(.09,.06,.13),mat(DARK)); tube('fio',[(.03,0,1.7),(.035,.02,1.1),(.03,.0,.5),(.05,.02,.05)],.008,mat(DARK),4); done('antena')
# mesh dish of the nineties on a tripod
reset(); prof=[(.001,0),(.25,.02),(.5,.08),(.75,.18),(.9,.27)]; o=lathe('dish',(0,0,0),prof,mat('C=b9bdbd;s=.25;m=.2'),sides=20); o2=lathe('dish2',(0,0,0),[(r,z-.02) for r,z in prof[::-1]],mat('C=93989a;s=.25;m=.2'),sides=20)
rim=lathe('rim',(0,0,.27),[(.88,-.02),(.92,-.02),(.92,.02),(.88,.02),(.88,-.02)],mat(STEEL),sides=20); arm=[tube('arm%d'%k,[(.85*math.cos(k*2.094),.85*math.sin(k*2.094),.25),(0,0,.8)],.012,mat(STEEL),4) for k in range(3)]; lnb=cyl('lnb',(0,0,.8),.05,.14,mat(DARK),sides=10)
for q in [o,o2,rim,lnb]+arm: q.matrix_world=Matrix.Translation((0,.05,1.05))@Matrix.Rotation(math.radians(-42),4,'X')@q.matrix_world
cyl('post',(0,-.02,.52),.035,1.04,mat(STEEL),sides=8)
for k in range(3): tube('leg%d'%k,[(.42*math.cos(k*2.094+.5),.42*math.sin(k*2.094+.5),0),(0,0,.6)],.016,mat(STEEL),4)
done('prato')
# water tank of fibre cement: ribbed barrel, lid with a knob, pipes, on two beams
reset(); body=mat('C=9fa3a0;s=.12'); prof=[(.52,.12),(.60,.13),(.66,.5),(.665,.55),(.675,.56),(.69,.85),(.72,.86),(.72,.93)]; lathe('barrel',(0,0,0),prof,body,sides=24); lathe('lid',(0,0,0),[(.69,.925),(.76,.915),(.77,.95),(.74,.98),(.5,1.05),(.12,1.09),(.12,1.13),(.001,1.14)],mat('C=878c8a;s=.12'),sides=24)
for x in (-.36,.36): box('beam%f'%x,(x,0,.06),(.14,1.3,.12),mat('C=8a8478;s=.1'),bevel=.01)
tube('ladrao',[(.66,0,.8),(.78,0,.8),(.8,0,.7),(.8,0,.05)],.022,mat('C=a4764a;s=.3'),6); tube('desce',[(0,.6,.2),(0,.76,.2),(0,.78,.1),(0,.78,.01)],.022,mat('C=a4764a;s=.3'),6); done('caixa')
# electricity meter in its grey box with the glass eye, pipe going up
reset(); f=mat('C=8f9496;s=.35;m=.3'); box('caixa',(0,-.07,.24),(.36,.14,.48),f,bevel=.012); box('porta',(0,-.145,.24),(.31,.012,.43),mat('C=9da2a3;s=.4;m=.3'),bevel=.004); cyl('olho',(0,-.155,.33),.075,.02,mat('C=26343a;s=.9'),rot=(90,0,0),sides=16); lathe('aro',(0,-.155,.33),[(.075,-.012),(.092,-.012),(.092,.012),(.075,.012)],f,rot=(90,0,0),sides=16)
box('numero',(0,-.153,.16),(.12,.004,.05),mat('C=e6e0cc;s=.2')); cyl('cano',(.1,-.05,1.05),.018,1.15,mat('C=6f7374;s=.3;m=.3'),sides=7); done('medidor')
for o in []: pass
# two gas bottles in a small brick shelter with a barred door
reset(); br=mat('P=red_brick_03;m=1.6'); box('l',(-.46,-.24,.4),(.1,.48,.8),br); box('r',(.46,-.24,.4),(.1,.48,.8),br); box('chao',(0,-.24,.03),(.82,.48,.06),mat('C=9d978c;s=.1')); box('laje',(0,-.26,.84),(1.16,.62,.07),mat('C=a29c90;s=.1'),bevel=.01)
for x,c in ((-.2,'4f7f98'),(.2,'9aa0a0')): lathe('b%f'%x,(x,-.22,.06),[(.13,0),(.17,.03),(.175,.3),(.15,.38),(.06,.41),(.05,.41)],mat('C=%s;s=.35;m=.2'%c),sides=16); lathe('g%f'%x,(x,-.22,.06),[(.09,.4),(.1,.4),(.1,.52),(.09,.52),(.09,.4)],mat('C=%s;s=.35;m=.2'%c),sides=12)
for i in range(7): cyl('v%d'%i,(-.39+i*.13,-.47,.42),.007,.74,mat(DARK),sides=5)
for z in (.1,.42,.76): cyl('h%f'%z,(0,-.47,z),.009,.82,mat(DARK),rot=(0,90,0),sides=5)
done('gas')
# folding rack for washing under a window
reset(); random.seed(4); s=mat(STEEL)
for x in (-.55,.55): cyl('b%f'%x,(x,-.28,.0),.012,.56,s,rot=(90,0,0),sides=5); tube('t%f'%x,[(x,-.5,0),(x,-.02,-.35)],.009,s,4)
cols=['e4dfd0','7f98a8','b89a62','a3523c','66806c','d8d2c0']
for i in range(5):
    y=-.08-i*.11; cyl('w%d'%i,(0,y,.01),.004,1.1,s,rot=(0,90,0),sides=4); x=-.5
    while x<.3:
        w=random.uniform(.2,.42); h=random.uniform(.3,.6); c=mat('C=%s;s=.05'%random.choice(cols)); v=[]; N=4
        for j in range(N+1):
            for k in range(2): v.append((x+w*j/N,y+(.012 if j%2 else -.012),.015-h*k))
        f=[(j*2,j*2+1,j*2+3,j*2+2) for j in range(N)]; f+=[q[::-1] for q in f]; me=bpy.data.meshes.new('pano'); me.from_pydata(v+v,[],f[:N]+[tuple(a+len(v) for a in q) for q in f[N:]]); o=bpy.data.objects.new('pano',me); bpy.context.scene.collection.objects.link(o); o.data.materials.append(c); x+=w+random.uniform(.05,.35)
done('varal')
