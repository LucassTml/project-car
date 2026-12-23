import bpy,sys,json,os,shutil
from mathutils import Vector
todo,out=sys.argv[sys.argv.index('--')+1:]; os.makedirs(out,exist_ok=True)
for name,path,maxt in json.load(open(todo)):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=path)
    objs=[o for o in bpy.data.objects if o.type=='MESH']
    if not objs: print('prop',name,'EMPTY'); continue
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True); bpy.context.view_layer.objects.active=o
    bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM'); bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    bpy.ops.object.make_single_user(object=True,obdata=True)
    if len(objs)>1: bpy.ops.object.join()
    o=bpy.context.view_layer.objects.active; bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    tris=sum(len(p.vertices)-2 for p in o.data.polygons)
    if tris>maxt: m=o.modifiers.new('d','DECIMATE'); m.ratio=maxt/tris; m.use_collapse_triangulate=True; bpy.ops.object.modifier_apply(modifier='d')
    for m in bpy.data.materials:
        if not m.users: continue
        base=None; cut=''
        for n in m.node_tree.nodes if m.use_nodes else []:
            if n.type=='TEX_IMAGE' and n.image:
                f=bpy.path.abspath(n.image.filepath); b=os.path.basename(f).lower()
                for k,s in (('_diff','_d'),('_nor_gl','_n'),('_arm','_arm')):
                    if k in b:
                        t=b.split(k)[0]; e=os.path.splitext(b)[1]
                        if s=='_d': base=t
                        q=os.path.join(out,t+s+e)
                        if not os.path.exists(q): shutil.copy(f,q)
        bs=next((n for n in (m.node_tree.nodes if m.use_nodes else []) if n.type=='BSDF_PRINCIPLED'),None)
        if bs and bs.inputs['Alpha'].is_linked: cut=';cut=.4'
        m.name=('T='+base+cut) if base else 'C=8a8a8a'
    vs=[v.co for v in o.data.vertices]; lo=Vector((min(v.x for v in vs),min(v.y for v in vs),min(v.z for v in vs))); hi=Vector((max(v.x for v in vs),max(v.y for v in vs),max(v.z for v in vs)))
    off=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z))
    for v in o.data.vertices: v.co-=off
    if len(o.data.materials)>1: bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.separate(type='MATERIAL'); bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,name+'.fbx'),object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,mesh_smooth_type='FACE',use_tspace=False,add_leaf_bones=False,bake_anim=False,path_mode='STRIP',axis_forward='-Z',axis_up='Y',colors_type='LINEAR')
    s=hi-lo; print('prop %s tris %d->%d size(x,y,z up) %.2f %.2f %.2f'%(name,tris,min(tris,maxt),s.x,s.z,s.y))
