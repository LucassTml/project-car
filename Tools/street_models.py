"""Street furniture (own models): bus shelter, litter bin. blender -b --factory-startup --python Tools/street_models.py"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from bx import *
TEAL, DARK, STEEL, WOOD, CONC = 'C=1d8a86;s=.45', 'C=2b3236;s=.4;m=.4', 'C=9aa3a8;s=.5;m=.7', 'C=9a6238;s=.3', 'C=aaa69c;s=.1'
def shelter():
    # origin on the pavement; opens towards +Y (Unity +Z); 4 m wide
    reset(); box('base', (0, -.05, .03), (4.4, 1.5, .06), mat(CONC), bevel=.02, seg=1)
    for x in (-1.95, 0, 1.95): cyl('post', (x, -.62, 1.22), .045, 2.35, mat(TEAL), sides=12); tube('arm', [(x, -.62, 2.25), (x, -.50, 2.44), (x, -.1, 2.52), (x, .70, 2.60)], .035, mat(TEAL), res=6)
    n = 8  # curved roof
    import bmesh as B; bm = B.new(); rows = []
    for k in range(n + 1): t = k / n; y = -.85 + 1.75 * t; z = 2.50 + .13 * math.sin(t * 2.1) ; rows.append([bm.verts.new((x, y, z + dz)) for x, dz in ((-2.25, 0), (2.25, 0), (2.25, .05), (-2.25, .05))])
    for a, b in zip(rows, rows[1:]):
        for i in range(4): bm.faces.new((a[i], a[(i + 1) % 4], b[(i + 1) % 4], b[i]))
    bm.faces.new(rows[0]); bm.faces.new(rows[-1]); B.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('roof'); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new('roof', me); bpy.context.scene.collection.objects.link(o); me.materials.append(mat('C=f4efe2;s=.35')); shade(o, 35)
    box('band', (0, .90, 2.62), (4.5, .04, .16), mat(TEAL), bevel=.012, seg=1); box('band2', (0, .925, 2.62), (4.5, .012, .035), mat('C=f6c94a;s=.4'))
    for x in (-.975, .975): box('glass', (x, -.62, 1.35), (1.80, .012, 1.35), mat('G=9fd0d050')); [box('rail', (x, -.62, z), (1.88, .035, .035), mat(TEAL)) for z in (.66, 2.04)]
    # bench: three slats and a back
    for x in (-1.3, .1): tube('leg', [(x, -.42, .06), (x, -.42, .42), (x, -.02, .42), (x, -.02, .06)], .022, mat(DARK), res=6)
    for y in (-.38, -.22, -.06): box('slat', (-.6, y, .46), (1.9, .13, .035), mat(WOOD), bevel=.008, seg=1)
    for z in (.68, .84): box('back', (-.6, -.50, z), (1.9, .03, .12), mat(WOOD), bevel=.008, seg=1, rot=(-8, 0, 0))
    # time table case
    box('case', (1.35, -.55, 1.40), (.78, .07, 1.08), mat(DARK), bevel=.012, seg=1); box('sheet', (1.35, -.512, 1.40), (.68, .008, .98), mat('C=fff6e4;s=.3')); box('h', (1.35, -.506, 1.80), (.60, .006, .13), mat('C=e8447c;s=.3'))
    for i in range(5): box('l', (1.35 - .05 * (i % 2), -.506, 1.62 - i * .105), (.50 - .10 * (i % 2), .006, .035), mat('C=315f7c;s=.3'))
    bake_ao(.7, 24); export('world/ponto')
def bin_():
    reset(); cyl('pole', (0, 0, .56), .030, 1.12, mat(DARK), sides=10); cyl('foot', (0, 0, .015), .085, .03, mat(DARK), sides=12)
    lathe('body', (0, .20, .44), [(.115, 0), (.135, .012), (.175, .46), (.185, .47), (.185, .50), (.165, .50), (.13, .10), (0, .10)], mat('C=ffffff;s=.4'), sides=14); lathe('hood', (0, .20, .99), [(.20, 0), (.205, .02), (.17, .085), (.09, .13), (0, .14)], mat(DARK), sides=14)
    for x in (-.15, .15): cyl('stay', (x, .20, .96), .010, .10, mat(DARK), sides=6)
    box('clip', (0, .06, .80), (.05, .13, .06), mat(DARK)); box('clip2', (0, .06, .54), (.05, .13, .04), mat(DARK)); bake_ao(.4, 24); export('world/lixeira')
shelter(); print('SHELTER', tris()); preview(os.path.join(sys.argv[-1], 'p1.png'), view=(1, 1.4, .6), size=(700, 450)); bin_(); print('BIN', tris()); preview(os.path.join(sys.argv[-1], 'p2.png'), view=(1, 1.4, .8), size=(450, 450))
