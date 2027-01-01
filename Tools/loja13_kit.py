"""Helpers for the shop furniture of v13: every part lies on the atlas w_loja13 (plain colours + printed cells of Tools/loja13_art.py). Used by loja13_models.py and loja13_signs.py."""
import sys,os,json,math,random; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); from bx import *
UV={l.split()[0]:[float(v) for v in l.split()[1:]] for l in open(ROOT+'/Assets/Resources/Text/loja13.txt')}; SWP=ROOT+'/Tools/loja13_sw.json'; SW=json.load(open(SWP)) if os.path.exists(SWP) else []; DONE=[]; M={}
COL=dict(steel='c0c6ca:.28:.9',chrome='dfe4e8:.12:1',iron='2c2f34:.45:.5',black='1b1c1f:.5:0',gloss='17181b:.15:0',white='f3f0e6:.4:0',cream='efe3c4:.5:0',red='b3322a:.45:0',dred='7c2420:.5:0',orange='e2702a:.45:0',yel='f0b830:.45:0',green='2f6f4f:.5:0',petrol='1f5a56:.45:0',lgreen='7fae58:.6:0',blue='28548c:.45:0',lblue='8fc0d2:.4:0',navy='22304e:.5:0',brown='6b4228:.55:0',dwood='4a2c1a:.5:0',wood='a8743e:.6:0',lwood='d0a468:.6:0',grey='8b9196:.55:0',lgrey='c9ccc8:.55:0',dgrey='4a4f55:.55:.2',rubber='1a1a1c:.85:0',leather='8c2a20:.38:0',tleather='5a3a26:.4:0',foam='5f7f9a:.85:0',conc='a8a49a:.9:0',clay='b8582f:.85:0',gold='d2a848:.25:.9',copper='b8683a:.3:.9',glassy='2a3a42:.06:.1',mirror='b9c6cc:.03:.97',purple='5a2a7a:.4:0',skin='d8a27a:.6:0',ice='dceef4:.2:0',fish='9fb0bd:.25:.3',pfish='d98a7a:.25:.2',shrimp='e88a5a:.35:0',paper='efe9da:.8:0',lime='b8d84a:.45:0',cork='b98a58:.9:0',teal='2f8f83:.45:0',sky='5fa8c8:.45:0',cone='d8a050:.7:0',choc='4a2a1a:.5:0',straw='dcc48a:.8:0')
def sw(c):
    h,ro,me=(COL.get(c) or (c if ':' in c else c+':.5:0')).split(':'); k=[h,float(ro),float(me)]
    if k not in SW: SW.append(k)
    i=SW.index(k); return ((i%64*32+16)/2048,1-(1792+i//64*32+16)/2048)
def mt(k='o'):
    if k not in M: M[k]=mat({'o':'T=w_loja13','e':'C=ffe9b8;e=ffe9b8;p=1.4','g':'G=a9c4cc22'}[k])
    return M[k]
def uvs(o,f):
    me=o.data; l=me.uv_layers.new(name='UVMap') if not me.uv_layers else me.uv_layers[0]
    for p in me.polygons:
        r=f(p,[me.vertices[me.loops[i].vertex_index].co for i in p.loop_indices])
        for i,t in zip(p.loop_indices,r): l.data[i].uv=t
    o.data.materials.clear(); o.data.materials.append(mt()); return o
def into(cell,u,v): a=UV[cell]; return (a[0]+(a[2]-a[0])*min(.995,max(.005,u)),a[1]+(a[3]-a[1])*min(.995,max(.005,v)))
def flat(o,c):
    if ' ' in c: # "cell metres": skin projected along the main axis
        cell,m=c.split(); m=float(m); tr=lambda x:abs((x/m+.5)%2-1)
        def f(p,q): n=p.normal; a=max(range(3),key=lambda i:abs(n[i])); i,j=[(1,2),(0,2),(0,1)][a]; return [into(cell,tr(v[i]),tr(v[j])) for v in q]
        return uvs(o,f)
    t=sw(c); return uvs(o,lambda p,q:[t]*len(q))
def P(w,d,h,x=0,y=0,z=0,c='white',b=.006,rot=None): return flat(box('b',(x,y,z+h/2),(w,d,h),None,bevel=b,rot=rot,seg=1),c)
def Y(r,h,x=0,y=0,z=0,c='steel',rot=None,s=12,r2=None): return flat(cyl('c',(x,y,z if rot else z+h/2),r,h,None,rot=rot,sides=s,r2=r2),c)
def U(pts,r,c='steel',res=4,sm=False): return flat(tube('t',pts,r,None,res=res,smooth=sm),c)
def L(prof,x=0,y=0,z=0,c='white',s=14,rot=None): return flat(lathe('l',(x,y,z),prof,None,rot=rot,sides=s),c)
def O(x,y,z,size,c='white',s=10,rot=None): return flat(ball('o',(x,y,z),size,None,rot=rot,seg=s),c)
def Q(w,h,x,y,z,cell,rot=0,tilt=0):
    """printed card, centre at x,y,z, looks to -Y; rot around Z, tilt = leaning back"""
    o=new('q',[(-w/2,0,-h/2),(w/2,0,-h/2),(w/2,0,h/2),(-w/2,0,h/2)],[(0,1,2,3)],None,(x,y,z),(-tilt,0,rot))
    if cell in UV: return uvs(o,lambda p,q:[into(cell,v.x/w+.5,v.z/h+.5) for v in q])
    return flat(o,cell)
def FL(w,d,x,y,z,cell): o=new('q',[(-w/2,-d/2,0),(w/2,-d/2,0),(w/2,d/2,0),(-w/2,d/2,0)],[(0,1,2,3)],None,(x,y,z)); return uvs(o,lambda p,q:[into(cell,v.x/w+.5,v.y/d+.5) for v in q])
def LB(w,d,h,x,y,z,cell,c='white',b=.008,rot=None):
    """packet: label on the four sides, colour on top"""
    t=sw(c); return uvs(box('b',(x,y,z+h/2),(w,d,h),None,bevel=b,rot=rot,seg=1),lambda p,q:[t]*len(q) if abs(p.normal.z)>.6 else [into(cell,(v.x/w+.5) if abs(p.normal.y)>abs(p.normal.x) else (v.y/d+.5),v.z/h+.5) for v in q])
def WR(r,h,x,y,z,cell,c='white',s=14,cap=.06):
    """can or tub with a wrapped label"""
    t=sw(c); o=lathe('l',(x,y,z),[(0,0),(r,0),(r,h*cap),(r,h*(1-cap)),(r*1.03,h*(1-cap)),(r*1.03,h),(0,h)],None,sides=s)
    def f(p,q):
        m=sum(v.z for v in q)/len(q)
        if m<h*cap or m>h*(1-cap) or abs(p.normal.z)>.8: return [t]*len(q)
        a=[(math.atan2(v.x,-v.y)/math.pi+1)%1 for v in q]
        if max(a)-min(a)>.5: a=[k+1 if k<.5 else k for k in a]
        return [into(cell,min(k,1),(v.z/h-cap)/(1-2*cap)) for k,v in zip(a,q)]
    return uvs(o,f)
def lite(o): o.data.materials.clear(); o.data.materials.append(mt('e')); return o
def glass(o): o.data.materials.clear(); o.data.materials.append(mt('g')); return o
def fl(q):
    if not q: return []
    return [a for b in q for a in fl(b)] if isinstance(q,(list,tuple)) else [q]
def mv(ps,x=0,y=0,z=0,rz=0,s=1):
    ps=fl(ps); m=Matrix.Translation((x,y,z))@Matrix.Rotation(math.radians(rz),4,'Z')@Matrix.Scale(s,4)
    bpy.context.view_layer.update()
    for o in ps: o.data.transform(m@o.matrix_world); o.matrix_world=Matrix()
    return ps
def fin(name,*parts):
    """one object per kind of material: name (atlas), name_e (light), name_g (glass)"""
    ps=fl(parts); bpy.context.view_layer.update(); by={}
    for o in ps:
        w=o.matrix_world.copy(); o.data.transform(w); o.matrix_world=Matrix(); k={M.get('e'):'_e',M.get('g'):'_g'}.get(o.data.materials[0],'') if o.data.materials else ''
        for a in o.data.uv_layers: a.name='UVMap'
        by.setdefault(k,[]).append(o)
    for k,l in by.items(): o=join(l,name+k) if len(l)>1 else l[0]; o.name=name+k; o.data.name=name+k; DONE.append(o)
def finish(name,dist):
    s=8; bpy.context.view_layer.update(); json.dump(SW,open(SWP,'w')); names=sorted({o.name.split('_e')[0] if o.name.endswith('_e') else o.name[:-2] if o.name.endswith('_g') else o.name for o in DONE}); at={n:i for i,n in enumerate(names)}
    for o in DONE: n=o.name[:-2] if o.name[-2:] in('_e','_g') else o.name; i=at[n]; o.location=((i%10)*s,(i//10)*s,0)
    print(name,len(names),'things, biggest',sorted((sum(len(p.vertices)-2 for p in o.data.polygons),o.name) for o in DONE)[-8:],'colours',len(SW))
    export(name,merge=False,out=OUT+'/world',dist=dist)
