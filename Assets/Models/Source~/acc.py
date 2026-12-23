"""Accessories, modelled in Blender: blender -b -P acc.py  -> acc.glb (read by people.acc(), not by Tools/bx.py: here -y is the FRONT).
Coordinates: relative to the bone they sit on; x = her left, -y = front, z = up. Head bone: skull centre z .085, radius .1 with hair ~.115, eyes z .063 y -.09, ears x .1"""
import bpy,math,os,sys
from mathutils import Vector,Matrix
HERE=os.path.dirname(os.path.abspath(__file__)); bpy.ops.wm.read_factory_settings(use_empty=True); C=bpy.context; parts=[]
def mat(n):
    m=bpy.data.materials.get(n) or bpy.data.materials.new(n); h=n.split('_')[1]; c=[(int(h[i:i+2],16)/255)**2.2 for i in(0,2,4)]; m.diffuse_color=(*c,.35 if n[0]=='g' else 1); return m
def fin(o,m,bev=0,sub=0,smooth=True):
    o.data.materials.clear(); o.data.materials.append(mat(m))
    if bev: b=o.modifiers.new('b','BEVEL'); b.width=bev; b.segments=2; b.limit_method='ANGLE'; b.angle_limit=.6
    if sub: s=o.modifiers.new('s','SUBSURF'); s.levels=s.render_levels=sub
    for p in o.data.polygons: p.use_smooth=smooth
    parts.append(o); return o
def rot(o,r): o.rotation_euler=[math.radians(a) for a in r]; return o
def box(m,p,s,r=(0,0,0),bev=.002,sub=0): bpy.ops.mesh.primitive_cube_add(size=1,location=p); o=C.object; o.scale=s; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); rot(o,r); return fin(o,m,bev,sub)
def cyl(m,p,r,h,ro=(0,0,0),r2=None,n=24,bev=.001): bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if r2 is None else r2,depth=h,location=p); return fin(rot(C.object,ro),m,bev)
def ball(m,p,s,r=(0,0,0),n=16): bpy.ops.mesh.primitive_uv_sphere_add(segments=n,ring_count=n//2+2,radius=1,location=p); o=C.object; o.scale=s if hasattr(s,'__len__') else (s,)*3; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); return fin(rot(o,r),m)
def torus(m,p,R,r,ro=(0,0,0),s=(1,1,1),n=32,k=8): bpy.ops.mesh.primitive_torus_add(major_radius=R,minor_radius=r,major_segments=n,minor_segments=k,location=p); o=C.object; o.scale=s; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); return fin(rot(o,ro),m)
def tube(m,pts,r,cyc=False,res=6):
    c=bpy.data.curves.new('t','CURVE'); c.dimensions='3D'; s=c.splines.new('NURBS'); s.points.add(len(pts)-1)
    for q,p in zip(s.points,pts): q.co=(*p,1)
    s.use_endpoint_u=not cyc; s.use_cyclic_u=cyc; s.order_u=min(4,len(pts)); c.bevel_depth=r; c.bevel_resolution=2; c.resolution_u=res; c.use_fill_caps=True; o=bpy.data.objects.new('t',c); C.collection.objects.link(o); C.view_layer.objects.active=o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.convert(target='MESH'); return fin(C.object,m)
def grid(m,f,nu,nv,th=0,cu=False,sub=0):
    """surface from f(u,v)"""
    V=[f(i/(nu if cu else nu-1),j/(nv-1)) for j in range(nv) for i in range(nu)]; Q=[(j*nu+i,j*nu+(i+1)%nu,(j+1)*nu+(i+1)%nu,(j+1)*nu+i) for j in range(nv-1) for i in range(nu if cu else nu-1)]; me=bpy.data.meshes.new('g'); me.from_pydata(V,[],Q); o=bpy.data.objects.new('g',me); C.collection.objects.link(o); C.view_layer.objects.active=o
    if th: s=o.modifiers.new('so','SOLIDIFY'); s.thickness=th; s.offset=0
    return fin(o,m,0,sub)
def done(name):
    global parts
    for o in parts:
        C.view_layer.objects.active=o; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.ops.object.convert(target='MESH')
        bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in parts]; C.view_layer.objects.active=parts[0]
    if len(parts)>1: bpy.ops.object.join()
    o=C.object; o.name=name; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT'); o.data.set_sharp_from_angle(angle=.9); parts=[]; return o
S=(-1,1); sin,cos,pi=math.sin,math.cos,math.pi
def dome(rx,ry,rz,z0,a0=0,a1=pi/2,cz=.085,cy=.004): return lambda u,v:(rx*cos(u*2*pi)*sin(a0+(a1-a0)*v),cy+ry*sin(u*2*pi)*sin(a0+(a1-a0)*v),cz+z0+rz*cos(a0+(a1-a0)*v))
# ---------- eyes
def frame(m,shape,r=.0016,gl='g_dfefff',w=.027,h=.024,arm=True,sx=.034,z=.062,y=-.115):
    for s in S:
        n=24; P=[]
        for i in range(n):
            a=i/n*2*pi; k=1 if shape=='round' else (abs(cos(a))**4+abs(sin(a))**4)**-.25; P.append((s*sx+w*cos(a)*k,y+.010*abs(s*sx+w*cos(a)*k)/.05,z+h*sin(a)*k*(1 if shape!='cat' else 1+.12*s*cos(a))))
        tube(m,P,r,True,2); grid(gl,lambda u,v,P=P:tuple(Vector((s*sx,y+.0065,z)).lerp(Vector(P[int(round(u*n))%n]),.02+.97*v)),n,3,cu=True)
        if arm: tube(m,[(s*(sx+w*.98),y+.0125,z+.006),(s*.082,y+.022,z+.007),(s*.1,-.05,z+.006),(s*.104,-.004,z+.002),(s*.1,.012,z-.014)],r*.95)
    tube(m,[(-.0085,y+.001,z+.005),(0,y-.003,z+.010),(.0085,y+.001,z+.005)],r)
frame('m_c89a4a','round'); done('glasses_round')
frame('c_3a2a30','rect',.0022,w=.026,h=.018); done('glasses_rect')
frame('c_a83a5a','cat',.0021,w=.027,h=.019); done('glasses_cat')
frame('c_16161a','rect',.0024,'c_1c1c24',w=.028,h=.018); done('sunglasses')
for s in S: cyl('m_d8a03a',(s*.036,-.118,.158),.033,.03,(68,0,s*10),.029); cyl('c_3a2622',(s*.036,-.107,.154),.036,.014,(68,0,s*10)); cyl('e_9fe8ff',(s*.0365,-.1325,.1638),.0245,.004,(68,0,s*10)); torus('m_f0c060',(s*.0365,-.1325,.1638),.0265,.0032,(68,0,s*10))
box('m_b07a2a',(0,-.122,.158),(.016,.012,.012))
tube('c_4a2f28',[(-.066,-.1,.152),(-.112,-.045,.138),(-.121,.03,.12),(-.085,.095,.108),(0,.122,.102),(.085,.095,.108),(.121,.03,.12),(.112,-.045,.138),(.066,-.1,.152)],.0075); done('goggles')
# ---------- ears / head
def phones(cup,pad,band,mic=False,glow=None):
    tube(band,[(-.118,0,.07),(-.128,0,.13),(-.095,.0,.198),(0,.0,.222),(.095,.0,.198),(.128,0,.13),(.118,0,.07)],.0075,res=10); tube(pad,[(-.08,.0,.196),(0,.0,.213),(.08,.0,.196)],.009)
    for s in S: cyl(cup,(s*.129,0,.066),.036,.024,(0,90,0),bev=.006); torus(pad,(s*.114,0,.066),.026,.0125,(0,90,0)); cyl(glow or band,(s*.1425,0,.066),.022,.004,(0,90,0))
    if mic: tube('c_24242a',[(.128,-.02,.05),(.124,-.07,.022),(.09,-.12,.008),(.05,-.14,.006)],.0028); ball('c_16161a',(.046,-.141,.006),(.009,.007,.007))
phones('c_f2f2f6','c_ff7ab8','c_ff7ab8',glow='e_8affe6'); done('headphones')
phones('c_2a2c34','c_1a1a20','c_c8302a',True); done('headset')
def cap(c,c2,brim=True,dz=.036,r=(.121,.130,.102)):
    grid(c,lambda u,v:tuple(p*k for p,k in zip(dome(r[0],r[1],r[2],dz,.0,pi/2)(u,v),(1,1+.05*max(0,-sin(u*2*pi))*sin(v*pi),1))),32,9,.004,True); ball(c2,(0,.004,.085+dz+r[2]+.001),(.008,.008,.004)); tube(c2,[(r[0]*1.012*cos(a/16*2*pi),.004+r[1]*1.012*sin(a/16*2*pi),.085+dz+.004) for a in range(16)],.004,True,3)
    if brim: grid(c2,lambda u,v:((.098+.004*v)*cos(pi+u*pi)*(1-.05*v),-.045-.045*sin(u*pi)-(.112*v)*sin(u*pi)**.55,.085+dz+.004-.030*v-.016*v*v+.020*v*(1-(2*u-1)**2)-.010*(2*u-1)**2),20,6,.004)
    for i in range(6): a=i/6*2*pi+.52; tube(c2,[(r[0]*1.006*cos(a)*sin(t),.004+r[1]*1.006*sin(a)*sin(t),.085+dz+r[2]*1.004*cos(t)) for t in(.05,.5,1.0,1.5)],.0011)
cap('c_2f8f5b','c_f4f4f0'); done('cap')
cap('c_f0b41c','c_c8302a'); grid('c_ffffff',lambda u,v:(-.03+.06*u,-(.1295-.006*v-.028*v*v-1.2*(-.03+.06*u)**2)-.0025,.131+.044*v),8,5,.002); done('cap_front')
# police cap (quepe)
grid('c_2a3a5a',lambda u,v:((.128+.022*sin(v*pi*.5))*cos(u*2*pi),.004+(.137+.022*sin(v*pi*.5))*sin(u*2*pi),.125+.05*v+.016*v*(-sin(u*2*pi)*.5+.5)),32,5,.004,True); grid('c_2a3a5a',lambda u,v:(.150*(1-v)*cos(u*2*pi),.004+.159*(1-v)*sin(u*2*pi),.175+.016*(-sin(u*2*pi)*.5+.5)*(1-v)+.010*v+.006*sin(v*pi)),32,5,.003,True)
grid('c_16181e',lambda u,v:(.1305*cos(u*2*pi),.004+.1395*sin(u*2*pi),.122+.018*v),32,3,.003,True); grid('c_101014',lambda u,v:(.1*cos(pi+u*pi),-.06-.03*sin(u*pi)-.06*v*sin(u*pi)**.6,.128-.026*v),18,5,.003); cyl('m_e8c050',(0,-.1545,.157),.014,.006,(90,0,0),n=8); ball('m_f8e090',(0,-.159,.157),(.006,.003,.006)); done('quepe')
# helmets
def shellhelm(c,rim=True):
    fr=lambda u:0 if sin(u*2*pi)<-.35 else 1
    grid(c,lambda u,v:(.150*cos(u*2*pi)*sin(.02+1.72*v),.01+.160*sin(u*2*pi)*sin(.02+1.72*v),.09+.142*cos(.02+1.72*v)-.055*v**3*fr(u)),36,12,.008,True); tube('c_1c1c22',[(.151*cos(a/24*2*pi),.01+.161*sin(a/24*2*pi),.075-.052*fr(a/24)) for a in range(24)],.006,True,3)
shellhelm('c_f07a1e'); grid('g_8fc8ff',lambda u,v:(.156*cos(pi+.45+u*(pi-.9)),.004+.172*sin(pi+.45+u*(pi-.9)),.128-.085*v),20,6,.002)
for s in S: cyl('c_1c1c22',(s*.15,-.03,.1),.014,.012,(0,90,0)); tube('c_1c1c22',[(s*.143,-.02,.05),(s*.1,-.035,-.01),(s*.03,-.05,-.028),(0,-.052,-.03)],.005)
done('helmet')
# straw hat, toque, headscarf
grid('c_e0c07a',lambda u,v:(.118*cos(u*2*pi)*min(1,v*1.9+.01),.004+.128*sin(u*2*pi)*min(1,v*1.9+.01),.215-.10*max(0,(v-.45)/.55)**1.2),32,10,.004,True); grid('c_d8b46a',lambda u,v:((.118+.11*v)*cos(u*2*pi),.004+(.128+.105*v)*sin(u*2*pi),.118-.022*sin(v*pi*.5)+.02*v*cos(u*4*pi)),40,7,.004,True); tube('c_8a3a2a',[(.121*cos(a/16*2*pi),.004+.131*sin(a/16*2*pi),.128) for a in range(16)],.008,True,3); done('strawhat')
grid('c_fdfaf4',lambda u,v:((.108+.004*cos(u*2*pi*14))*cos(u*2*pi),(.114+.004*cos(u*2*pi*14))*sin(u*2*pi),.15+.05*v),84,3,.003,True)
def tq(u,v): r=(1.+.26*sin(min(v*1.5,1)*pi*.66))*(math.sqrt(max(0,1-(max(0,(v-.5)/.5))**2))*.985+.015); w=1+.04*cos(u*2*pi*9)*(1-v); return (.108*r*w*cos(u*2*pi),.114*r*w*sin(u*2*pi),.198+.095*sin(min(1,v*1.1)*pi*.5))
grid('c_ffffff',tq,72,12,.003,True); done('toque')
grid('c_d8402a',dome(.119,.127,.098,.004,0,pi/2*.98,.112),32,9,.004,True); tube('c_b8301e',[(.1205*cos(a/16*2*pi),.004+.1285*sin(a/16*2*pi),.118) for a in range(16)],.006,True,3); ball('c_d8402a',(0,-.124,.142),(.014,.012,.012))
for s in S: ball('c_d8402a',(s*.03,-.121,.158),(.026,.008,.013),(0,s*-32,0))
done('headscarf')
# hair bits
for s in S: grid('c_e0405a',lambda u,v,s=s:(s*(.006+.046*u),-.010*sin(u*pi),(-.5+v)*(.014+.044*u**.7)),8,6,.007,sub=1)
ball('c_c8304a',(0,-.005,0),(.011,.010,.013)); done('bow')
for i in range(5): a=i/5*2*pi; ball('c_ff9ac0',(.0135*cos(a),0,.0135*sin(a)),(.0125,.004,.0095),(0,-math.degrees(a),0),12)
ball('c_ffd84a',(0,-.004,0),(.0065,.004,.0065)); done('flower')
for i in range(8): a=i/8*360; box('m_d8b050',(.015*cos(math.radians(a)),0,.015*sin(math.radians(a))),(.009,.005,.007),(0,-a,0),.001)
torus('m_d8b050',(0,0,0),.0105,.0042,(90,0,0),(1,1,1),20); done('gear')
cyl('c_f0b830',(0,0,0),.0034,.105,(90,0,0),n=6); cyl('c_e8c8a0',(0,-.058,0),.0034,.012,(90,0,0),.0012,n=6); cyl('m_c0c0c8',(0,.0555,0),.0036,.008,(90,0,0)); ball('c_e87a8a',(0,.061,0),(.0034,.004,.0034)); done('pencil')
for s in S: torus('m_f0c860',(s*.1025,-.006,.012),.0165,.0017,(0,90,0),(1,1,1),24,6)
done('hoops')
for s in S: ball('m_e8e8f0',(s*.105,-.008,.03),.0036); torus('m_d0d0dc',(s*.1045,0,.052),.007,.0012,(90,0,0),(1,1,1),16,6)
done('studs')
# facial hair
for s in S: grid('h_c8c8c8',lambda u,v,s=s:(s*(.001+.026*u),-.1165+6.6*(.026*u)**2+.002*v-.004*sin(u*pi)*sin(v*pi),.0115-.008*u**1.6+(-.5+v)*.0105*(1-u**2.5*.85)),10,6,.006,sub=1)
done('moustache')
def bd(L): return grid('h_d8d8d8',lambda u,v:((.074-.022*v)*sin((u-.5)*pi*.98)*(1-.35*v*(1-abs(2*u-1))),-.035-(.0655+.004*v)*cos((u-.5)*pi*.98)-.012*v*sin(u*pi),.026-(.022+L*max(0,sin(u*pi))**1.6)*v-.016*sin(u*pi)**2*(1-v)),26,8,.008,sub=1)
bd(.045); done('beard')
# ---------- body things (hips bone / upper chest bone)
def belt(r=(.142,.108),z=.02,c='c_6a4630',w=.028): grid(c,lambda u,v:(r[0]*cos(u*2*pi),r[1]*sin(u*2*pi),z+w*(v-.5)),40,3,.006,True); box('m_d0b060',(0,-r[1]-.004,z),(.036,.008,.034),bev=.004); box(c,(0,-r[1]-.007,z),(.018,.006,.016))
belt()
for s,yy in((1,-.05),(-1,-.045)): box('c_8a5c38',(s*.146,yy,-.045),(.03,.075,.09),(0,0,s*8),.008); box('c_704626',(s*.151,yy,-.012),(.032,.08,.03),(0,0,s*8),.006)
cyl('c_c8302a',(.152,-.07,.03),.008,.07); cyl('m_c8ccd4',(.152,-.07,.075),.003,.04); cyl('c_2a6fc8',(.154,-.035,.026),.008,.06); cyl('m_c8ccd4',(.154,-.035,.066),.003,.04); box('m_b8bcc4',(-.153,-.06,.03),(.006,.018,.09)); torus('m_b8bcc4',(-.153,-.06,.082),.013,.0045,(0,90,0)); box('c_f2e2c0',(-.15,-.025,.012),(.012,.03,.05)); done('toolbelt')
belt(z=0,c='c_26262c',w=.024); done('belt')
belt(z=0,c='c_1a1c22',w=.032)
for s,yy in((1,-.04),(-1,-.03),(-1,.035)): box('c_24262e',(s*.142,yy,-.012),(.028,.045,.06),(0,0,s*10),.006)
box('c_101014',(.146,.02,.0),(.026,.03,.075),bev=.005); cyl('c_101014',(.146,.026,.06),.003,.06); done('dutybelt')
box('c_e8743a',(0,-.118,-.02),(.15,.055,.085),bev=.02); box('c_c05a28',(0,-.147,-.03),(.11,.012,.05),bev=.006); tube('m_d8d8e0',[(-.06,-.147,.008),(.06,-.147,.008)],.002); grid('c_3a3a44',lambda u,v:(.140*cos(u*2*pi),.106*sin(u*2*pi),.024*(v-.5)),40,3,.004,True); done('fannypack')
def straps(c,k=1):
    for s in S: tube(c,[(s*.08,.11,.21),(s*.08,.03,.215),(s*.085,-.075,.13),(s*.092,-.105,.01),(s*.105,-.03,-.09),(s*.09,.11,-.07)],.0105*k)
box('c_4a6fb8',(0,.175,.06),(.26,.13,.34),bev=.035); box('c_2f4a80',(0,.248,.0),(.18,.035,.14),bev=.014); straps('c_2f4a80'); done('backpack')
box('c_f07a1e',(0,.27,.09),(.36,.32,.36),bev=.02); box('c_fff2e0',(0,.432,.10),(.26,.006,.16),bev=.002); box('c_f8f0d0',(0,.27,-.07),(.364,.324,.022),bev=.002); box('c_c85a10',(0,.27,.27),(.366,.326,.03),bev=.01); straps('c_24242a'); done('deliverybox')
tube('c_2a2c34',[(-.055,.03,.115),(-.06,-.03,.105),(-.055,-.085,.05),(-.02,-.118,-.02),(0,-.122,-.05),(.02,-.118,-.02),(.055,-.085,.05),(.06,-.03,.105),(.055,.03,.115)],.0045); tube('c_2a2c34',[(-.055,.03,.115),(0,.055,.125),(.055,.03,.115)],.0045); tube('c_2a2c34',[(0,-.122,-.05),(.01,-.126,-.09),(.03,-.128,-.11)],.0038); cyl('m_d0d4dc',(.032,-.130,-.118),.015,.008,(90,0,0)); done('stethoscope')
box('c_ffffff',(.06,-.112,.0),(.052,.004,.026),(0,0,12),.002); box('c_ff7ab0',(.06,-.114,.0085),(.052,.003,.009),(0,0,12),.001); done('badge')
grid('c_d8402a',lambda u,v:((.066+.016*v)*cos(u*2*pi)*(1+.03*sin(u*2*pi*5)),.004+(.062+.020*v)*sin(u*2*pi)*(1+.03*sin(u*2*pi*5))-.012*v*(1-sin(u*2*pi))*.5,.032-.030*v-.055*v*max(0,-sin(u*2*pi))**4),44,8,.005,True); done('bandana')
torus('c_e8d8c0',(0,.0,.012),.068,.021,(0,0,0),(1,.98,.9),32,10); torus('c_dcc8ac',(0,-.004,-.014),.076,.019,(6,0,0),(1,1,.9),32,10); box('c_e8d8c0',(.045,-.085,-.085),(.052,.016,.14),(8,0,-6),.008); done('scarf')
tube('m_e0c060',[(-.05,.02,.10),(-.05,-.05,.07),(-.02,-.098,.01),(0,-.112,-.01),(.02,-.098,.01),(.05,-.05,.07),(.05,.02,.10)],.0014); box('m_d8dce4',(0,-.116,-.028),(.006,.004,.032),bev=.001); torus('m_d8dce4',(0,-.116,-.010),.0065,.0026,(90,0,0),(1,1,1),16,6); torus('m_d8dce4',(0,-.116,-.047),.005,.0022,(90,0,0),(1,1,1),16,6); done('pendant')
# wrist / hands (left hand, x+)
torus('c_24242a',(-.012,0,0),.029,.0055,(0,90,0),(1,.86,1.1),24,8); cyl('m_d8d8e0',(-.012,-.001,.0265),.014,.008); cyl('e_c8f0ff',(-.012,-.001,.031),.011,.001); done('watch')
for i in range(3): torus(['c_ff6aa8','c_6ad8e0','c_ffd84a'][i],(-.012-.009*i,0,0),.0285,.0032,(0,90,4*i),(1,.86,1.1),24,8)
done('bracelets')
box('c_1a1a22',(0,0,0),(.072,.008,.145),bev=.006); box('e_9fd8ff',(0,-.0043,0),(.065,.001,.132),bev=.0005); box('c_ff8ab8',(0,.0045,0),(.073,.003,.146),bev=.001); done('phone')

# ---------- v4
def blob(c,f,nu=32,nv=14,th=0): return grid(c,f,nu,nv,th,True)
blob('c_5a2a34',lambda u,v:((.118+.036*sin(min(v*1.25,1)*pi))*cos(u*2*pi)*(1-max(0,(v-.45)/.55)**2.2)+.012*v,.004+(.128+.034*sin(min(v*1.25,1)*pi))*sin(u*2*pi)*(1-max(0,(v-.45)/.55)**2.2)+.010*v,.150+.052*sin(v*pi*.62)-.012*cos(u*2*pi)*v),40,14); blob('c_401c24',lambda u,v:(.119*cos(u*2*pi),.004+.129*sin(u*2*pi),.140+.016*v),40,3,.004); tube('c_401c24',[(.012,.012,.194),(.013,.013,.206),(.017,.012,.214)],.0035); done('beret')
def bigphones():
    tube('c_20242c',[(-.128,0,.07),(-.140,0,.14),(-.103,.0,.214),(0,.0,.240),(.103,.0,.214),(.140,0,.14),(.128,0,.07)],.0105,res=10); tube('c_3a4250',[(-.095,.0,.207),(-.05,0,.224),(0,.0,.229),(.05,0,.224),(.095,.0,.207)],.0135)
    for s in S: cyl('c_20242c',(s*.139,0,.064),.047,.030,(0,90,0),bev=.009); torus('c_3a4250',(s*.119,0,.064),.034,.0155,(0,90,0)); cyl('c_3a4250',(s*.156,0,.064),.034,.004,(0,90,0)); torus('e_40ffe0',(s*.1575,0,.064),.027,.0030,(0,90,0)); cyl('e_40ffe0',(s*.158,0,.064),.009,.003,(0,90,0))
bigphones(); done('djphones')
def heart(c,x,y,z,r,t=.0030,fill=None):
    P=[]
    for i in range(36): a=i/36*2*pi; P.append((x+r*sin(a)**3*1.02,y+.010*abs(x+r*sin(a)**3)/.05,z+r*(.8125*cos(a)-.3125*cos(2*a)-.125*cos(3*a)-.0625*cos(4*a))))
    tube(c,P,t,True,2)
    if fill: grid(fill,lambda u,v:tuple(Vector((x,y+.007,z)).lerp(Vector(P[int(round(u*36))%36]),.02+.97*v)),36,3,cu=True)
for s in S: heart('c_ff5a9a',s*.036,-.117,.064,.029,.0030,'c_ff9ac8'); tube('c_ff5a9a',[(s*.064,-.106,.072),(s*.082,-.093,.070),(s*.1,-.05,.068),(s*.104,-.004,.064),(s*.1,.012,.048)],.0022)
tube('c_ff5a9a',[(-.009,-.117,.070),(0,-.121,.074),(.009,-.117,.070)],.0026); done('glasses_heart')
tube('c_2a2430',[(-.108,-.012,.10),(-.112,-.008,.15),(-.082,-.004,.198),(0,.0,.217),(.082,-.004,.198),(.112,-.008,.15),(.108,-.012,.10)],.0048,res=10)
for s in S:
    grid('c_2a2430',lambda u,v,s=s:(s*(.070+.030*cos(u*2*pi)*(1-v)+.012*v),.002+.012*sin(u*2*pi)*(1-v),.196+.062*v+.010*cos(u*2*pi)*s*0),18,6,cu=True); grid('c_ff9ac8',lambda u,v,s=s:(s*(.070+.0035+.019*(u*2-1)*(1-v)+.009*v),-.0125*(1-v)-.0005,.203+.044*v),5,5,.002)
done('catears')
for i in range(9): a=i/9*2*pi; r=.052; box('m_f0c850',(r*cos(a),r*sin(a),.012),(.040,.004,.018),(0,0,math.degrees(a)+90),.001)
for i in range(9):
    a=(i+.5)/9*2*pi; r=.055; cyl('m_f0c850',(r*cos(a),r*sin(a),.036),.013,.034,r2=.001,n=4); ball('c_ff5a8a' if i%2 else 'c_5ab8ff',(r*cos(a)*1.02,r*sin(a)*1.02,.058),(.005,.005,.005),n=8)
torus('m_ffe08a',(0,0,.004),.054,.0045,n=36); done('crown')
box('c_b07a4a',(0,.175,.05),(.23,.13,.27),bev=.05); ball('c_b07a4a',(0,.165,.225),(.098,.075,.078)); box('c_8a5a34',(0,.245,.205),(.085,.05,.062),bev=.022)
for s in S: ball('c_8a5a34',(s*.062,.155,.288),(.018,.012,.018)); ball('c_1a1416',(s*.040,.236,.246),(.008,.006,.010)); ball('c_ff9a9a',(s*.066,.222,.215),(.013,.006,.009)); ball('c_1a1416',(s*.013,.272,.222),(.006,.004,.004))
box('c_f2d27a',(0,.247,.0),(.14,.02,.10),bev=.012); ball('c_ff8a2a',(0,.165,.312),(.022,.022,.019)); cyl('c_4aa84a',(0,.165,.333),.004,.012); straps('c_6a4426'); done('capybag')
for s in S: tube('m_e8c050',[(s*.086,-.012,.052),(s*.087,-.012,.044)],.0012); ball('c_e84a6a',(s*.0875,-.012,.036),(.0055,.0055,.0085),n=10); done('drops') if s==1 else None
bpy.ops.export_scene.gltf(filepath=os.path.join(HERE,'acc.glb'),export_format='GLB',export_yup=True,export_apply=True,export_texcoords=False,export_materials='EXPORT')
