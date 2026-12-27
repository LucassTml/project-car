"""Thin out heavy models that are repeated all over the map (weak PCs). blender -b --factory-startup --python Tools/thin.py -- "Models/fun/t_tyrewall=.24" "Props/plastic_monobloc_chair_01=.3" ...
Ratio per file; objects under 200 triangles stay as they are. Names, materials, UVs and vertex colours are kept."""
import bpy, sys, os, math
R = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Assets', 'Resources')
for a in sys.argv[sys.argv.index('--') + 1:]:
    n, q = a.split('='); f = os.path.join(R, n + '.fbx'); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f, colors_type='LINEAR'); t0 = t1 = 0
    for o in [o for o in bpy.data.objects if o.type == 'MESH']:
        t = sum(len(p.vertices) - 2 for p in o.data.polygons); t0 += t; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
        if t > 200:
            if o.data.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
            bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.0003); bpy.ops.object.mode_set(mode='OBJECT')
            m = o.modifiers.new('d', 'DECIMATE'); m.ratio = max(float(q), 120 / t); bpy.ops.object.modifier_apply(modifier='d'); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(42))
        t1 += sum(len(p.vertices) - 2 for p in o.data.polygons)
    bpy.ops.export_scene.fbx(filepath=f, object_types={'MESH', 'EMPTY'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, mesh_smooth_type='FACE', use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode='STRIP', axis_forward='-Z', axis_up='Y', colors_type='LINEAR'); print('THIN', n, t0, '->', t1, [(o.name, tuple(round(math.degrees(r)) for r in o.rotation_euler), tuple(round(s, 3) for s in o.scale), o.parent.name if o.parent else None) for o in bpy.data.objects][:3])
