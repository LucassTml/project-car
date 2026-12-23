import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from bx import *
# Hana's work glove, closed around a handle that runs along Z through the origin. Forearm goes back (+Y) and down.
reset(); G=mat('K=ffd9e6'); P=mat('K=ff7fb5'); SL=mat('K=5d86c9'); W=mat('K=fff6ee'); SK=mat('K=ffdcc8')
def arc(n,z,r,t,a0,a1,tilt=0,k=1.0):
    pts=[(math.cos(math.radians(a))*r*k,math.sin(math.radians(a))*r,z+tilt*(a-a0)/(a1-a0)) for a in [a0+(a1-a0)*i/9 for i in range(10)]]; return tube(n,pts,t,G,8)
parts=[]
for i,z in enumerate((-.031,-.0105,.0105,.031)):
    t=(.0098,.0108,.0112,.0104)[i]; parts.append(arc('f%d'%i,z,.0225,t,70,-215 if i else -200,-.002)); e=[p for p in [(math.cos(math.radians(a))*.0225,math.sin(math.radians(a))*.0225,z) for a in (70,-60,-215 if i else -200)]]
    for p in e: parts.append(ball('j',p,t*2.12,G,seg=12))
palm=ball('palm',(.0095,.034,0),(.056,.04,.094),G); parts.append(palm); parts.append(ball('heel',(.006,.055,-.02),(.05,.05,.07),G)); 
th=tube('th',[(-.008,.036,.03),(-.024,.018,.048),(-.026,-.006,.052),(-.012,-.024,.049)],.0118,G,8); parts+= [th,ball('tt',(-.012,-.024,.049),.0245,G,seg=12),ball('tb',(-.008,.036,.03),.032,G,seg=12)]
wrist=tube('w',[(.004,.05,-.012),(.004,.1,-.034)],.0235,G,12); parts.append(wrist)
h=join(parts,'hand'); m=h.modifiers.new('r','REMESH'); m.mode='VOXEL'; m.voxel_size=.0022; m.use_smooth_shade=True; s=h.modifiers.new('s','SMOOTH'); s.iterations=5; s.factor=.5; d=h.modifiers.new('d','DECIMATE'); d.ratio=.16; apply(h); h.data.materials.clear(); h.data.materials.append(G); shade(h,180)
ax=Vector((0,.1-.05,-.034+.012)).normalized(); q=ax.to_track_quat('Z','Y').to_euler(); rot=[math.degrees(a) for a in q]
def ring(n,at,prof,mt): return lathe(n,Vector((.004,.05,-.012))+ax*at,prof,mt,rot,28)
ring('cuff',.045,[(.026,0),(.0325,.002),(.034,.01),(.0325,.018),(.026,.02)],P)
ring('skin',.062,[(.021,0),(.0225,.03),(.0235,.05)],SK)
ring('sleeve',.095,[(.027,0),(.034,-.002),(.0365,.006),(.036,.03),(.040,.12),(.046,.24)],SL); ring('hem',.093,[(.0345,0),(.0375,.002),(.0378,.012),(.0355,.014)],W)
# heart on the back of the hand
pts=[(16*math.sin(t)**3,13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t)) for t in [2*math.pi*i/40 for i in range(40)]]
hv=[(0,x*.00072,y*.00072) for x,y in pts]+[(.0035,x*.0005,y*.0005) for x,y in pts]; n=40; hf=[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]+[tuple(range(n,2*n))]; new('heart',hv,hf,P,(.0372,.034,.004),(0,0,14))
export('hand',ao=False); print(tris()); preview(sys.argv[-1],(900,450),view=(1.2,-.9,.5),zoom=1.25,samples=16,floor=False)
