"""blender -b --factory-startup --python Assets/Resources/Models/cars/src~/build_cars.py -- [ids] [--view a,b,c] [--out png prefix] [--noexport]"""
import sys, os, time; sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cars_def import *; import carkit; from perf_def import PERF; CARS.update(PERF)
from truck_def import TRUCKS; CARS.update(TRUCKS)
try: from bikes_def import BIKES
except ImportError: BIKES = {}
a = sys.argv[sys.argv.index('--') + 1:]; opt = {a[i][2:]: a[i + 1] for i in range(len(a) - 1) if a[i].startswith('--') and not a[i + 1].startswith('--')}; ids = a[0].split(',') if a and not a[0].startswith('--') else list(CARS)
if ids == ['all']: ids = list(CARS) + list(BIKES)
def views(sp):
    L = sp['shape'].L / 3.81 if 'shape' in sp else .6; h = sp['shape'].H / 1.38 if 'shape' in sp else .75; k = max(L, h ** .8); return dict(a=((2.9 * k, 1.35, 4.5 * k), (0, .60 * h, .12), 52), b=((-3.3 * k, 1.5, -4.3 * k), (0, .60 * h, -.1), 52), s=((6.8 * k, .95, 0), (0, .66 * h, 0), 60), f=((0, .9, 6.4 * k), (0, .62 * h, 0), 62), r=((0, 1.0, -6.4 * k), (0, .62 * h, 0), 62), t=((1.5, 4.8, 3), (0, .5, 0), 50), c=((1.25, 1.0, 3.0 * k), (.25, .55, 1.5 * k), 50), i=((-.36, sp['shape'].H - .36 if 'shape' in sp else 1, sp.get('p5', .6) - 1.05), (-.15, sp['shape'].H - .55 if 'shape' in sp else 1, 1.2), 20), w=((2.3, .55, 2.0), (.72, .4, 1.15), 50), d=((-1.5, 1.3, .6), (0, .75, .1), 24))
def put(bag, sp, k): pass
PL = dict(gol='VOV-1978', fusca='FUS-1300', opala='OPL-4100', kombi='FEI-0007', guincho='SOS-2424', uno='UNO-1001', chevette='CHV-1974', m3='BMW-0030', brasilia='BRA-0510')
def one(i):
    t = time.time(); sp = (CARS.get(i) or BIKES[i])(); carkit.MATS.clear(); carkit.PLATE = PL.get(i) or '%s%s%s-%04d' % (i[0].upper(), 'ABDEKMRSTV'[len(i) * 3 % 10], 'BCGHLNPUXZ'[sum(map(ord, i)) % 10], (sum(ord(c) * 37 ** k for k, c in enumerate(i)) % 8999) + 1000); bpy.ops.wm.read_factory_settings(use_empty=True); carkit._env = None; carkit._tc.clear()
    if i in BIKES: s = sp['build'](0); s1 = sp['build'](1)
    else: s = Auto(sp); s.finish(); s1 = Auto(sp, 1); s1.finish()
    for k, v in (sp.get('piv') or {}).items(): s.bag.pivot[k] = v
    for p in s.panels if i not in BIKES else ():
        if p.part.startswith('door') and p.kind == 'panel': x = sp['shape'].W - .035; z = p.poly[:, 0].max(); s.bag.pivot[p.part + 'R'] = (x, .6, z); s.bag.pivot[p.part + 'L'] = (-x, .6, z)
    ao(s.bag, skip=('hood', 'boot', 'wheel', 'wheelR'), only=None); objs, tot = make(s.bag, '', sp['paint'])
    # far version: everything outside, one mesh per material
    b = Bag()
    for k in s1.bag.d:
        n, m = k.split('.')
        if n.startswith('needle') or n.startswith('wiper') or m == 'mirror': continue
        P, N, T, c, u, w = s1.bag.cat(k)
        if m == 'glass': m = 'trim'; c = np.tile([*hexc('1c262b'), 1], (len(P), 1)); u = np.tile([.93, .1], (len(P), 1)); w = w * 0
        if n in ('lever', 'gear', 'key', 'hbrake') or n == 'steer' and i not in BIKES: continue
        b.d.setdefault(('lodwR.' if n == 'wheelR' else 'lodw.' if n == 'wheel' else 'lod.') + m, []).append((P, N, T, c, u, w))
    lo, lt = make(b, '', sp['paint'])
    for o in lo:
        if o.name == 'lod.trim' and lt['lod.trim'] > 2500: decimate(o, 2500 / lt['lod.trim'])
        if o.name == 'lod.paint' and lt['lod.paint'] > 5000: decimate(o, 5000 / lt['lod.paint'])
    w = tot.get('wheel.trim', 0); n = sum(tot.values()); print('CAR', i, 'tris', n + w * (3 if i not in BIKES else 0), 'lod', sum(len(o.data.polygons) for o in lo), {k: v for k, v in tot.items() if v > 900}, '%.0fs' % (time.time() - t))
    if '--noexport' not in a: export(i, objs + lo)
    if 'view' in opt:
        for o in lo: bpy.data.objects.remove(o)
        for o in objs:
            if i in BIKES and o.name.startswith('wheel'): o.location = Vector(G2B @ A([0, sp['wr'], s.xz[0 if o.name.startswith('wheel.') else 1]]))
            elif o.name.startswith('wheel.') and i not in BIKES:
                x = sp['shape'].W - .115
                for sx in (1, -1):
                    for z in s.xz: q = o.copy(); bpy.context.scene.collection.objects.link(q); q.location = Vector(G2B @ A([x * sx, sp['wr'], z])); q.rotation_euler = (0, 0, 0 if sx > 0 else math.pi)
                bpy.data.objects.remove(o)
            elif o.name.startswith('steer.'): o.rotation_euler = (math.radians(48 if sp.get('van') else 22), 0, 0)
        if 'open' in opt:
            for o in objs:
                try: n = o.name.split('.')[0]
                except ReferenceError: continue
                if n in ('doorL', 'doorR') : o.rotation_euler = (0, 0, math.radians(-60 if n == 'doorL' else 60))
                if n == 'hood': o.rotation_euler = (math.radians(-62), 0, 0)
                if n == 'boot': o.rotation_euler = (math.radians(70), 0, 0)
        V = views(sp); render(opt.get('out', 'car_') + i + '_', objs, [(v, *V[v]) for v in opt['view'].split(',')], size=tuple(int(x) for x in opt.get('size', '960x540').split('x')))
for i in ids:
    try: one(i)
    except Exception: import traceback; print('CAR', i, 'FAILED'); traceback.print_exc()
