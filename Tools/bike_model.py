"""Public bicycle and its rack (own models). blender -b --factory-startup --python Tools/bike_model.py
Objects are named part_material (p paint, d dark, s steel); origins sit on the turning axes so that World/Bikes.cs can move them."""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from bx import *
P, D, S, B = 'C=ffffff;s=.6', 'C=1d2023;s=.3', 'C=c9ced4;s=.7;m=.85', 'C=5a3a26;s=.35'
R, RY, FY, BB, WZ = .335, -.47, .61, (0, 0, .30), .335
def grp(name, objs, pivot=(0, 0, 0)):
    bpy.context.view_layer.update()
    for o in objs: o.data = o.data.copy(); o.data.transform(o.matrix_world); o.matrix_world = Matrix()
    g = join(objs, name) if len(objs) > 1 else objs[0]; g.name = name; bpy.context.view_layer.update(); g.data.transform(Matrix.Translation([-c for c in pivot])); g.location = pivot
    ms = g.data.materials
    if len(ms) > 1: m = ms[0]; ms.clear(); ms.append(m); [setattr(p, 'material_index', 0) for p in g.data.polygons]
    return g
def ring(r, c, sides, seg, m, squash=1): return lathe('r', (0, 0, 0), [(r + c * math.cos(a), c * squash * math.sin(a)) for a in [2 * math.pi * i / seg for i in range(seg + 1)]], mat(m), (0, 90, 0), sides, smooth=180)
def T(pts, r, m, res=4, **k): return tube('t', pts, r, mat(m), res, **k)
def arc(cy, r, a0, a1, w, m, n=9):   # mudguard: a bent strip
    v = []; f = []
    for i in range(n + 1):
        a = math.radians(a0 + (a1 - a0) * i / n)
        for x, d in ((-w, -.012), (0, .004), (w, -.012)): v.append((x, cy + (r + d) * math.cos(a), WZ + (r + d) * math.sin(a)))
    for i in range(n):
        for k in (0, 1): a = i * 3 + k; f += [(a, a + 1, a + 4, a + 3)]
    o = new('g', v, f, mat(m)); s = o.modifiers.new('s', 'SOLIDIFY'); s.thickness = .004; apply(o); return shade(o, 50)
def wheel():
    d = [ring(R - .019, .019, 26, 7, D)]; s = [ring(R - .046, .010, 26, 4, S, 1.4), cyl('h', (0, 0, 0), .021, .085, mat(S), (0, 90, 0), 8)]
    for i in range(16):
        a = 2 * math.pi * i / 16; x = .03 * (1 if i % 2 else -1); b = a + (.35 if i % 4 < 2 else -.35); T0 = [(x, .02 * math.cos(b), .02 * math.sin(b)), (0, (R - .05) * math.cos(a), (R - .05) * math.sin(a))]; p, q = Vector(T0[0]), Vector(T0[1]); dr = q - p; o = cyl('k', (0, 0, 0), .0022, dr.length, mat(S), sides=3); o.matrix_world = Matrix.Translation((p + q) / 2) @ dr.to_track_quat('Z', 'Y').to_matrix().to_4x4(); s.append(o)
    return d, s
def bike(low=False):
    seat, head0, head1 = (0, -.236, .85), (0, .475, .93), (0, .515, .74)
    p = [T([BB, (0, -.17, .70)], .017, P), T([(0, -.128, .63), (0, .30, .775), (0, .482, .885)], .016, P), T([BB, (0, .18, .47), (0, .508, .775)], .018, P), T([head0, head1], .022, P)]
    for x in (-.058, .058): p += [T([(x * .5, -.03, .30), (x, RY, WZ)], .0095, P), T([(x * .4, -.150, .66), (x, RY, WZ)], .008, P)]
    p.append(arc(RY, R + .022, 22, 163, .034, P, 10))
    # chain guard
    g = new('cg', [(.055, .10, .36), (.055, -.44, .372), (.055, -.47, .335), (.055, -.44, .298), (.055, .07, .215), (.055, .12, .28)], [(0, 1, 2, 3, 4, 5)], mat(P)); m = g.modifiers.new('s', 'SOLIDIFY'); m.thickness = .008; apply(g); p.append(g)
    frame_p = grp('frame_p', p)
    d = [ball('sd', (0, -.27, .865), (.17, .20, .075), mat(D), seg=12), ball('sn', (0, -.15, .86), (.07, .22, .055), mat(D), seg=10), T([(-.012, -.02, .06 + .03), (-.09, .05, .012)], .008, D) if False else T([(-.055, -.10, .29), (-.11, -.16, .10)], .008, D)]
    frame_d = grp('frame_d', d)
    s = [T([(0, -.168, .69), seat], .013, S), cyl('ax', (0, RY, WZ), .009, .15, mat(S), (0, 90, 0), 6), cyl('bb', BB, .024, .085, mat(S), (0, 90, 0), 8), ball('bell0', (0, 0, -9), .01, mat(S), seg=4)]; bpy.data.objects.remove(s.pop())
    # rear carrier
    for x in (-.05, .05): s += [T([(x, -.20, .735), (x, -.62, .735)], .006, S), T([(x, -.56, .735), (x * 1.2, RY, WZ)], .005, S)]
    for y in (-.32, -.46, -.61): s.append(T([(-.055, y, .735), (.055, y, .735)], .005, S))
    frame_s = grp('frame_s', s); rl = grp('tail', [box('tl', (0, -.822, .47), (.05, .02, .035), mat('C=c01818;s=.8'), bevel=.004, seg=1)])
    wd, ws = wheel(); wheel_d = grp('wheel_d', wd); wheel_s = grp('wheel_s', ws)
    # crank: arms along Z, right one up
    c = [cyl('cr', (.042, 0, 0), .088, .006, mat(S), (0, 90, 0), 16), T([(.062, 0, 0), (.072, 0, .165)], .009, S), T([(-.062, 0, 0), (-.072, 0, -.165)], .009, S)]; crank_s = grp('crank_s', c)
    pd = grp('pedal_d', [box('pd', (0, 0, 0), (.085, .085, .022), mat(D), bevel=.004, seg=1)])
    # steering: origin on the head tube, tilted axis is handled in the game
    H = (0, .495, .835); q = [T([(x, .52, .715), (x, .545, .60), (x, FY, WZ)], .010, P) for x in (-.05, .05)] + [T([(-.05, .518, .715), (.05, .518, .715)], .013, P), arc(FY, R + .022, 48, 168, .034, P, 8)]; steer_p = grp('steer_p', q, H)
    s = [T([(0, .478, .92), (0, .452, 1.02)], .012, S), T([(-.29, .235, 1.03), (-.27, .36, 1.045), (-.12, .47, 1.03), (0, .455, 1.02), (.12, .47, 1.03), (.27, .36, 1.045), (.29, .235, 1.03)], .011, S, res=4), cyl('ax', (0, FY, WZ), .009, .14, mat(S), (0, 90, 0), 6), ball('bell', (.17, .43, 1.065), (.055, .055, .04), mat(S), seg=10)]
    # basket: wires
    x0, x1, y0, y1, z0, z1 = .13, .17, .60, .80, .80, 1.0; r = .0042
    def loop(k): x = x0 + (x1 - x0) * k; a = y0 - .01 * k; b = y1 + .05 * k; z = z0 + (z1 - z0) * k; return [(-x, a, z), (x, a, z), (x, b, z), (-x, b, z)]
    for k in (0, .33, .66, 1): l = loop(k); s += [T(l + l[:1], r * (1.6 if k == 1 else 1), S, smooth=False)]
    lo, hi = loop(0), loop(1)
    for i in range(4):
        for t in (0, .25, .5, .75): A = [Vector(l[i]).lerp(Vector(l[(i + 1) % 4]), t) for l in (lo, hi)]; o = cyl('w', (0, 0, 0), r * .8, (A[1] - A[0]).length, mat(S), sides=4); o.matrix_world = Matrix.Translation((A[0] + A[1]) / 2) @ (A[1] - A[0]).to_track_quat('Z', 'Y').to_matrix().to_4x4(); s.append(o)
    for t in (.17, .34, .5, .66, .83): x = x0 * (2 * t - 1); s.append(T([(x, y0, z0), (x, y1, z0)], r * .8, S))
    s.append(T([(0, .50, .80), (0, .62, .80)], .008, S)); steer_s = grp('steer_s', s, H)
    gr = [T([(x * .291, .232, 1.03), (x * .287, .30, 1.037)], .017, D, res=4) for x in (-1, 1)] + [T([(x * .235, .415, 1.030), (x * .262, .345, 1.018), (x * .268, .28, 1.008)], .005, D) for x in (-1, 1)] + [cyl('lamp', (0, .575, .76), .036, .06, mat(D), (90, 0, 0), 10)]; steer_d = grp('steer_d', gr, H)
    lens = grp('lens', [cyl('lens', (0, .608, .76), .030, .008, mat('C=fff4d0;s=.9'), (90, 0, 0), 10)], H)
    # far version: three flat strips and two rings
    f = [ring(R - .02, .02, 12, 3, D), ring(R - .02, .02, 12, 3, D)]; f[0].location = (0, RY, WZ); f[1].location = (0, FY, WZ); f += [box('s', (0, -.23, .87), (.12, .26, .05), mat(D)), box('b', (0, .33, 1.03), (.58, .16, .025), mat(D)), box('k', (0, .70, .90), (.29, .22, .19), mat(D))]; grp('low_d', f)
    f = []
    for a, b, w in (((0, 0, .3), (0, -.18, .78), .034), ((0, -.13, .63), (0, .48, .885), .034), ((0, 0, .3), (0, .5, .77), .036), ((0, RY, WZ), (0, 0, .3), .05), ((0, RY, WZ), (0, -.15, .66), .04), ((0, FY, WZ), (0, .47, .95), .04)): p, q = Vector(a), Vector(b); o = cyl('l', (0, 0, 0), w * .55, (q - p).length, mat(P), sides=3); o.matrix_world = Matrix.Translation((p + q) / 2) @ (q - p).to_track_quat('Z', 'Y').to_matrix().to_4x4(); f.append(o)
    f.append(arc(RY, R + .02, 22, 163, .03, P, 3)); f.append(arc(FY, R + .02, 48, 168, .03, P, 3)); grp('low_p', f)
reset(); bike(); near = sum(len(p.vertices) - 2 for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('low') for p in o.data.polygons); print('near', near, 'low', tris() - near)
if '--look' in sys.argv:
    for o in bpy.data.objects:
        if o.name.startswith('low'): o.hide_render = True
    for n in ('wheel_d', 'wheel_s'):
        o = bpy.data.objects[n]; o.location = (0, RY, WZ); c = o.copy(); bpy.context.scene.collection.objects.link(c); c.location = (0, FY, WZ)
    bpy.data.objects['crank_s'].location = BB
    for k in (1, -1): o = bpy.data.objects['pedal_d']; c = o.copy(); bpy.context.scene.collection.objects.link(c); c.location = (.118 * k, 0, .30 + .165 * k)
    bpy.data.objects['pedal_d'].hide_render = True; mat(P).node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*__import__('bx')._hex('e8542c'), 1)
    preview(sys.argv[-1], view=(1.5, .7, .45), zoom=1.25)
else: export('world/bike', merge=False, dist=.25)
