import sys; sys.path.insert(0,r'%s'%__import__('os').path.dirname(__import__('os').path.abspath(__file__)))
from bx import *
# Caps are made by the game (FluidItem), because they come off for pouring.
# Bottles and cans for liquids. Front (label) looks along -Y here, bottom at z=0. The spout is at the front top, the handle behind it, like on real jugs.
def jug(n,body,cap,label,strip,w=.105,d=.155,h=.235):
    reset(); B=mat(body); C=mat(cap); L=mat(label); S=mat(strip); y=0
    box('b',(0,0,h*.36),(w,d,h*.72),B,bevel=.024,seg=5)
    # shoulder towards the spout in front, a handle bridge behind with a real hole
    lathe('s',(0,-d*.17,h*.66),[(.049,0),(.046,.018),(.034,.036),(.021,.047),(.019,.066)],B,sides=28)
    tube('g',[(0,-d*.05,h*.875),(0,d*.16,h*.905),(0,d*.36,h*.86),(0,d*.42,h*.74),(0,d*.40,h*.62)],.0125,B,res=12)
    box('l',(0,-d/2-.0006,h*.34),(w*.78,.0016,h*.46),L,bevel=.0007,seg=1); box('l2',(0,-d/2-.0016,h*.50),(w*.78,.0012,h*.07),S)
    for s in (-1,1): box('lx%d'%s,(s*(w/2+.0006),-.004,h*.34),(.0016,d*.62,h*.46),L,bevel=.0007,seg=1); box('ly%d'%s,(s*(w/2+.0016),-.004,h*.50),(.0012,d*.62,h*.07),S)
    # grip ribs at the lower edge and a seam round the body
    for k in range(3): box('n%d'%k,(0,0,.016+k*.008),(w+.0024,d-.03,.0028),B,bevel=.001,seg=1)
    export(n,out=os.path.join(OUT,'world')); preview(os.path.join(sys.argv[-1],n+'.png')) if sys.argv[-1]!='x' else None
def small(n,body,cap,label,strip):
    reset(); B=mat(body); C=mat(cap); L=mat(label); S=mat(strip)
    lathe('b',(0,0,0),[(0,0),(.030,0),(.034,.004),(.034,.102),(.030,.116),(.016,.126),(.0145,.138)],B,sides=32)
    lathe('l',(0,0,.020),[(.0346,0),(.0346,.070)],L,sides=32); lathe('l2',(0,0,.076),[(.0350,0),(.0350,.010)],S,sides=32); export(n,out=os.path.join(OUT,'world')); preview(os.path.join(sys.argv[-1],n+'.png')) if sys.argv[-1]!='x' else None
def jerry(n,body,dark,cap):
    reset(); B=mat(body); D=mat(dark); C=mat(cap); w=.165; d=.345; h=.40
    box('b',(0,0,h/2),(w,d,h),B,bevel=.030,seg=5)
    # pressed ribs: a frame and a cross on both sides
    for s in (-1,1):
        x=s*(w/2+.0015)
        for a,b in (((-.115,.085),(.115,.315)),((-.115,.315),(.115,.085))):
            m=((a[0]+b[0])/2,(a[1]+b[1])/2); L=math.hypot(b[0]-a[0],b[1]-a[1]); an=math.degrees(math.atan2(b[1]-a[1],b[0]-a[0])); box('x%s%s'%(s,an>0),(x+s*(.0011 if an>0 else 0),m[0],m[1]),(.007,L,.020),B,bevel=.003,seg=2,rot=(an,0,0))
        for yy in (-.128,.128): box('f%s%s'%(s,yy),(x,yy,.20),(.006,.014,.27),B,bevel=.0025,seg=2)
        for zz in (.066,.334): box('q%s%s'%(s,zz),(x+s*.0008,0,zz),(.006,.27,.014),B,bevel=.0025,seg=2)
    box('se',(0,0,h/2),(.006,d+.010,h+.010),B,bevel=.0028,seg=2)
    for k in (-1,0,1): tube('h%d'%k,[(k*.045,-.050,h-.004),(k*.045,-.046,h+.030),(k*.045,.075,h+.030),(k*.045,.079,h-.004)],.0085,B,res=10)
    cyl('n',(0,-.118,h+.012),.034,.050,D,rot=(24,0,0),sides=24,bevel=.003); export(n,out=os.path.join(OUT,'world')); preview(os.path.join(sys.argv[-1],n+'.png')) if sys.argv[-1]!='x' else None
jug('frasco_oleo','C=e2a413;s=.55','C=1c1c20;s=.5','C=f4efe2;s=.35','C=b3261e;s=.4')
jug('frasco_agua','C=e05a96;s=.62','C=f4f4f0;s=.5','C=f7f7f4;s=.35','C=2f6fb0;s=.4',.12,.175,.27)
small('frasco_freio','C=2f3f7a;s=.55','C=f0c22c;s=.5','C=f4efe2;s=.35','C=b3261e;s=.4')
jerry('galao_etanol','C=2c7a4b;s=.45;m=.1','C=1d2a22;s=.4','C=d9dcdf;s=.6;m=.8'); jerry('galao_gasolina','C=b02c22;s=.45;m=.1','C=2c1613;s=.4','C=d9dcdf;s=.6;m=.8')
