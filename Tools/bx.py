"""Blender helpers for game models. Run:  blender -b --factory-startup --python my_script.py
Blender space: metres, Z up. Blender (x, y, z) arrives in Unity as (x, z, y): so a model whose front should look along Unity +Z must face +Y here, and +X stays right.
Material name = game material (see Kit.ModelMat): "C=ff8800;s=.5;m=1"  "P=wood_table_001;m=1.5"  "T=myatlas"  "G=59737a52"
  import sys; sys.path.insert(0, r'<project>/Tools'); from bx import *
  reset(); o=box('desk',(0,0,.7),(1.2,.6,.04),mat('P=wood_table_001;m=1.2'),bevel=.01); export('desk'); preview('desk.png')
"""
import bpy,bmesh,math,os
from mathutils import Vector,Matrix,Euler
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT=os.path.join(ROOT,'Assets','Resources','Models')
def reset(): bpy.ops.wm.read_factory_settings(use_empty=True)
def _hex(h): c=[int(h[i:i+2],16)/255 for i in (0,2,4)]; return tuple((x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4) for x in c)
def mat(name):
    m=bpy.data.materials.get(name)
    if m: return m
    m=bpy.data.materials.new(name); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; a=dict(q.split('=',1) for q in name.split(';') if '=' in q)
    h=a.get('C') or a.get('K') or a.get('G') or a.get('c') or 'b09070'; b.inputs['Base Color'].default_value=(*_hex(h),1); b.inputs['Roughness'].default_value=1-float(a.get('s',.3)) if 'C' in a else .4; b.inputs['Metallic'].default_value=float(a.get('m',0)) if 'C' in a else 0
    if 'e' in a: b.inputs['Emission Color'].default_value=(*_hex(a['e']),1); b.inputs['Emission Strength'].default_value=float(a.get('p',1.5))
    if 'G' in a: b.inputs['Alpha'].default_value=.35
    tex=os.path.join(ROOT,'Assets/Resources',('Tex/'+a['P']) if 'P' in a else ('Props/'+a.get('T','?')))
    for e in ('_d.jpg','_d.png'):
        if os.path.exists(tex+e) and ('P' in a or 'T' in a): t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(tex+e); m.node_tree.links.new(t.outputs[0],b.inputs['Base Color']); break
    return m
def _add(o,m,rot=None,parent=None,smooth=None):
    if m: o.data.materials.append(m)
    if rot: o.rotation_euler=[math.radians(r) for r in rot]
    if parent: o.parent=parent
    if smooth is not None: shade(o,smooth)
    return o
def shade(o,angle=40):
    """Smooth shading with hard edges above 'angle' degrees."""
    for p in o.data.polygons: p.use_smooth=True
    bm=bmesh.new(); bm.from_mesh(o.data)
    for e in bm.edges: e.smooth=len(e.link_faces)==2 and e.calc_face_angle(0)<math.radians(angle)
    bm.to_mesh(o.data); bm.free(); return o
def new(name,verts,faces,m=None,loc=(0,0,0),rot=None,parent=None,smooth=None):
    me=bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts],[],[tuple(f) for f in faces]); me.update(); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); o.location=loc
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); return _add(o,m,rot,parent,smooth)
def box(name,loc,size,m,bevel=0,rot=None,parent=None,seg=2):
    x,y,z=[s/2 for s in size]; o=new(name,[(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),(-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)],[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m,loc,rot,parent)
    if bevel: bev(o,min(bevel,min(size)*.49),seg)
    return o
def bev(o,w,seg=2,angle=30):
    b=o.modifiers.new('b','BEVEL'); b.width=w; b.segments=seg; b.limit_method='ANGLE'; b.angle_limit=math.radians(angle); b.harden_normals=False; apply(o); shade(o,50); return o
def cyl(name,loc,r,h,m,rot=None,sides=24,r2=None,bevel=0,parent=None,smooth=40):
    r2=r if r2 is None else r2; v=[];n=sides
    for i in range(n): a=2*math.pi*i/n; v.append((r*math.cos(a),r*math.sin(a),-h/2))
    for i in range(n): a=2*math.pi*i/n; v.append((r2*math.cos(a),r2*math.sin(a),h/2))
    f=[tuple(range(n))[::-1],tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]; o=new(name,v,f,m,loc,rot,parent,smooth)
    if bevel: bev(o,bevel)
    return o
def lathe(name,loc,prof,m,rot=None,sides=32,parent=None,smooth=35):
    """prof: [(radius,z)...] bottom to top"""
    v=[];f=[];n=sides
    for r,z in prof:
        for i in range(n): a=2*math.pi*i/n; v.append((max(r,1e-5)*math.cos(a),max(r,1e-5)*math.sin(a),z))
    for k in range(len(prof)-1):
        for i in range(n): f.append((k*n+i,k*n+(i+1)%n,(k+1)*n+(i+1)%n,(k+1)*n+i))
    o=new(name,v,f,m,loc,rot,parent); weld(o); return shade(o,smooth)
def ball(name,loc,size,m,rot=None,parent=None,seg=24):
    prof=[(math.sin(math.pi*i/(seg//2))*.5,-math.cos(math.pi*i/(seg//2))*.5) for i in range(seg//2+1)]; o=lathe(name,loc,prof,m,rot,seg,parent,180); o.scale=size if hasattr(size,'__len__') else (size,)*3; return o
def tube(name,pts,r,m,res=8,parent=None,cyclic=False,smooth=True):
    """Round tube through points (smooth curve)."""
    c=bpy.data.curves.new(name,'CURVE'); c.dimensions='3D'; c.bevel_depth=r; c.bevel_resolution=max(1,res//4); c.resolution_u=6; c.use_fill_caps=True; s=c.splines.new('NURBS' if smooth and len(pts)>2 else 'POLY'); s.points.add(len(pts)-1)
    for p,q in zip(s.points,pts): p.co=(*q,1)
    if s.type=='NURBS': s.order_u=3; s.use_endpoint_u=True
    s.use_cyclic_u=cyclic; t=bpy.data.objects.new(name,c); bpy.context.scene.collection.objects.link(t); me=bpy.data.meshes.new_from_object(t.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(t); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); o.data.materials.clear(); return _add(o,m,None,parent,40)
def text(name,loc,s,size,m,depth=.01,rot=(90,0,0),font=None,parent=None,bevel=0):
    c=bpy.data.curves.new(name,'FONT'); c.body=s; c.size=size; c.extrude=depth/2; c.bevel_depth=bevel; c.align_x='CENTER'; c.align_y='CENTER'
    if font: c.font=bpy.data.fonts.load(font)
    t=bpy.data.objects.new(name,c); bpy.context.scene.collection.objects.link(t); bpy.context.view_layer.update(); me=bpy.data.meshes.new_from_object(t.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(t); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); o.data.materials.clear(); o.location=loc; return _add(o,m,rot,parent)
def apply(o):
    """Apply all modifiers."""
    me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); old=o.data; o.modifiers.clear(); o.data=me; me.name=o.name; return o
def subsurf(o,lv=2): s=o.modifiers.new('s','SUBSURF'); s.levels=lv; s.render_levels=lv; apply(o); return shade(o,60)
def mirror(o,axis=0): m=o.modifiers.new('m','MIRROR'); m.use_axis=[i==axis for i in range(3)]; m.use_clip=True; m.merge_threshold=.001; return apply(o)
def cut(o,by):
    """Boolean subtract, removes the cutter."""
    b=o.modifiers.new('c','BOOLEAN'); b.object=by; b.solver='EXACT'; apply(o); bpy.data.objects.remove(by); return o
def weld(o,d=.0004): bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=d); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(o.data); bm.free(); return o
def join(objs,name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]; bpy.ops.object.join(); o=bpy.context.view_layer.objects.active; o.name=name; return o
def tris(): return sum(len(p.vertices)-2 for o in bpy.data.objects if o.type=='MESH' for p in o.data.polygons)
def bake_ao(dist=.6,samples=24):
    """Soft ambient occlusion into vertex colours (the game's shaders use the red channel). Needs enough vertices to show."""
    s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.samples=samples; s.cycles.device='CPU'
    if not s.world: s.world=bpy.data.worlds.new('w')
    s.world.light_settings.distance=dist; objs=[o for o in bpy.data.objects if o.type=='MESH' and len(o.data.polygons)]
    for o in objs:
        for a in list(o.data.color_attributes): o.data.color_attributes.remove(a)
        o.data.color_attributes.active_color=o.data.color_attributes.new('AO','BYTE_COLOR','CORNER')
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]; bpy.ops.object.bake(type='AO',target='VERTEX_COLORS')
def export(name,ao=True,merge=True,out=None,dist=.6):
    """Write Assets/Resources/Models/<name>.fbx. merge=True joins everything into one object per material (best for static props). merge=False keeps your objects and parenting so code can find and animate parts with Kit.Part(go,'name')."""
    bpy.context.view_layer.update()
    ms=[o for o in bpy.data.objects if o.type=='MESH']
    for o in ms:
        if o.data.users>1: o.data=o.data.copy()
    if merge:
        for o in ms: w=o.matrix_world.copy(); o.parent=None; o.data.transform(w); o.matrix_world=Matrix()
        for o in ms:
            if w.determinant()<0: o.data.flip_normals()
        for o in list(bpy.data.objects):
            if o.type=='EMPTY': bpy.data.objects.remove(o)
        g=join(ms,name) if len(ms)>1 else ms[0]
        if len(g.data.materials)>1:
            bpy.context.view_layer.objects.active=g; g.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.separate(type='MATERIAL'); bpy.ops.object.mode_set(mode='OBJECT')
        for o in [o for o in bpy.data.objects if o.type=='MESH']:
            used={p.material_index for p in o.data.polygons}
            if len(used)==1 and len(o.data.materials)>1: m=o.data.materials[used.pop()]; o.data.materials.clear(); o.data.materials.append(m)
    if ao: bake_ao(dist)
    p=out or OUT; os.makedirs(p,exist_ok=True); t=tris()
    bpy.ops.export_scene.fbx(filepath=os.path.join(p,name+'.fbx'),object_types={'MESH','EMPTY'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='FACE',use_tspace=False,add_leaf_bones=False,bake_anim=False,path_mode='STRIP',axis_forward='-Z',axis_up='Y',colors_type='LINEAR')
    print('exported',name,t,'tris')
def preview(path,size=(900,600),view=(1.0,-1.4,.8),zoom=1.0,samples=24,floor=True):
    """Quick Cycles render to look at the model."""
    s=bpy.context.scene; pts=[o.matrix_world@Vector(c) for o in bpy.data.objects if o.type=='MESH' for c in o.bound_box]; lo=Vector([min(p[i] for p in pts) for i in range(3)]); hi=Vector([max(p[i] for p in pts) for i in range(3)]); c=(lo+hi)/2; r=(hi-lo).length/2
    cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); s.collection.objects.link(cam); cam.data.lens=55; d=Vector(view).normalized(); cam.location=c+d*r*3.6/zoom; cam.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler(); s.camera=cam
    sun=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); sun.data.energy=3; sun.data.angle=.1; sun.rotation_euler=(.7,.2,.6); s.collection.objects.link(sun); extra=[cam,sun]
    if floor: f=new('floor__',[(-50,-50,lo.z),(50,-50,lo.z),(50,50,lo.z),(-50,50,lo.z)],[(0,1,2,3)],mat('C=8f949c;s=.2')); extra.append(f)
    if not s.world: s.world=bpy.data.worlds.new('w')
    s.world.use_nodes=True; s.world.node_tree.nodes['Background'].inputs[0].default_value=(.55,.7,.95,1); s.world.node_tree.nodes['Background'].inputs[1].default_value=.8
    s.render.engine='CYCLES'; s.cycles.samples=samples; s.cycles.use_denoising=True; s.cycles.device='CPU'; s.render.resolution_x,s.render.resolution_y=size; s.render.filepath=os.path.abspath(path); s.view_settings.view_transform='Standard'; bpy.ops.render.render(write_still=True)
    for o in extra: bpy.data.objects.remove(o)
