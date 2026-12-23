"""Parametric vehicle bodies. Game space here: x right, y up, z forward, metres, ground y=0 (converted when the Blender mesh is made).
A body is an implicit solid (side profile + plan + section, rounded where they meet, plus cabin and extras). Each of four views (side, top, front, back) is meshed with a
constrained Delaunay triangulation, so panels, window openings and lamps are cut along exact curves and every vertex gets the normal of the true surface: reflections flow over the gaps.
Output objects are "<part>.<material>": materials paint (colour from code), trim (vertex colour = albedo, uv = smooth,metal, uv2 = roughcast,emission id), glass, light. See Assets/Scripts/Cars/CarBody.cs."""
import math, os, sys
import numpy as np
import bpy
from mathutils import Vector, Matrix
from mathutils.geometry import delaunay_2d_cdt, tessellate_polygon
from mathutils.bvhtree import BVHTree
A = np.asarray
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.dirname(HERE)

# ---------- small maths ----------
class Cur:
    """Monotone cubic through points; straight runs stay straight."""
    def __init__(s, *p):
        p = sorted(p); s.x = A([a for a, _ in p], float); s.y = A([b for _, b in p], float); n = len(p); h = np.diff(s.x); d = np.diff(s.y) / h; m = np.zeros(n); m[0] = d[0]; m[-1] = d[-1]
        for i in range(1, n - 1):
            if d[i - 1] * d[i] > 0: a = 2 * h[i] + h[i - 1]; b = h[i] + 2 * h[i - 1]; m[i] = (a + b) / (a / d[i - 1] + b / d[i])
        s.m = m; s.h = h
    def __call__(s, t):
        t = np.clip(t, s.x[0], s.x[-1]); i = np.clip(np.searchsorted(s.x, t, 'right') - 1, 0, len(s.h) - 1); h = s.h[i]; u = (t - s.x[i]) / h; u2 = u * u; u3 = u2 * u
        return (2 * u3 - 3 * u2 + 1) * s.y[i] + (u3 - 2 * u2 + u) * h * s.m[i] + (3 * u2 - 2 * u3) * s.y[i + 1] + (u3 - u2) * h * s.m[i + 1]
def C(v): return v if callable(v) else (lambda t, v=v: np.zeros_like(A(t, float)) + v)
def lin(*p): p = sorted(p); xs = [a for a, _ in p]; ys = [b for _, b in p]; return lambda t: np.interp(t, xs, ys)
def rint(a, b, r): return np.minimum(np.maximum(a, b), -r) + np.hypot(np.maximum(r + a, 0), np.maximum(r + b, 0))
def runi(a, b, r): return np.maximum(np.minimum(a, b), r) - np.hypot(np.maximum(r - a, 0), np.maximum(r - b, 0))
def bump(d, w): return np.exp(-(d / w) ** 2)
def nrm(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)
def rot(deg, axis):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a)
    return A({'x': [[1, 0, 0], [0, c, -s], [0, s, c]], 'y': [[c, 0, s], [0, 1, 0], [-s, 0, c]], 'z': [[c, -s, 0], [s, c, 0], [0, 0, 1]]}[axis])
def hexc(h): return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
def resample(p, step, closed=True):
    p = A(p, float); out = []; n = len(p)
    for i in range(n if closed else n - 1):
        a, b = p[i], p[(i + 1) % n]; k = max(1, int(math.ceil(np.linalg.norm(b - a) / step - 1e-6)))
        for j in range(k): out.append(a + (b - a) * j / k)
    if not closed: out.append(p[-1])
    return A(out)
def rpoly(pts, r=.03, step=.05):
    """Polygon with rounded corners. A point may carry its own radius as third number."""
    out = []; n = len(pts)
    for i in range(n):
        q = pts[i]; rr = q[2] if len(q) > 2 else r; p = A(q[:2], float); a = A(pts[i - 1][:2], float); b = A(pts[(i + 1) % n][:2], float); da = a - p; db = b - p; la = np.linalg.norm(da); lb = np.linalg.norm(db); da /= la; db /= lb; c = float(np.clip(da @ db, -1, 1)); an = math.acos(c)
        if rr < 1e-4 or an > 3.0: out.append(p); continue
        d = min(rr / math.tan(an / 2), la * .48, lb * .48); k = max(2, int((math.pi - an) / .35))
        for j in range(k + 1): t = j / k; out.append((1 - t) ** 2 * (p + da * d) + 2 * t * (1 - t) * p + t * t * (p + db * d))
    return resample(out, step)
def circ(u, v, r, n=28, rv=None): return A([(u + r * math.cos(2 * math.pi * i / n), v + (rv or r) * math.sin(2 * math.pi * i / n)) for i in range(n)])
def area2(p): x, y = p[:, 0], p[:, 1]; return .5 * float(np.sum(x * np.roll(y, -1) - np.roll(x, -1) * y))
def offset(p, d):
    """Grow (d>0) or shrink a dense closed polygon."""
    t = nrm(np.roll(p, -1, 0) - np.roll(p, 1, 0)); n = np.stack([t[:, 1], -t[:, 0]], 1) * (1 if area2(p) > 0 else -1); return p + n * d
def inside(poly, P):
    x, y = P[:, 0], P[:, 1]; r = np.zeros(len(P), bool); q = np.roll(poly, 1, 0)
    for (x1, y1), (x2, y2) in zip(poly, q):
        if y1 == y2: continue
        c = (y1 > y) != (y2 > y); r ^= c & (x < (x2 - x1) * (y - y1) / (y2 - y1) + x1)
    return r

# ---------- the solid ----------
class Shape:
    """See cars_def.py for the parameters. All curves may be numbers or Cur."""
    def __init__(s, **k):
        s.feat = None; s.extra = None; s.two = lambda X, N: 0; s.ru = .012; s.crown = .02; s.bowF = .06; s.bowR = .05; s.rcF = .09; s.rcR = .08; s.rs = .045; s.cab = None; s.rb = .03; s.fine = True; s.__dict__.update(k)
        for q in ('deck', 'plan', 'sec', 'nose', 'tail', 'bot', 'rs'): setattr(s, q, C(getattr(s, q)))
        if s.cab:
            c = s.cab; d = dict(rA=.05, rC=.06, rR=.05, crown=.03, bowF=.10, bowR=.06, base=.6); d.update(c); s.cab = d
            for q in ('x', 'plan', 'roof', 'zf', 'zr', 'rR'): d[q] = C(d.get(q, 0))
            y = np.linspace(d['y0'], d['y1'], 9); d['cf'] = 1 / math.hypot(1, (d['zf'](y[-1]) - d['zf'](y[0])) / (y[-1] - y[0])); d['cr'] = 1 / math.hypot(1, (d['zr'](y[-1]) - d['zr'](y[0])) / (y[-1] - y[0]))
    def lower(s, x, y, z):
        ax = np.abs(x); W = s.W; a = ax - (s.plan(z) - s.sec(y) + (s.feat(ax, y, z) if s.feat else 0)); q = (ax / W) ** 2
        r = rint(a, z - (s.nose(y) - s.bowF * q), s.rcF); r = rint(r, -z - (s.tail(y) - s.bowR * q), s.rcR)
        r = rint(r, y - (s.deck(z) + s.crown * (1 - np.minimum(q, 1.2))), s.rs(z)); return rint(r, s.bot(z) - y, s.rb)
    def cabin(s, x, y, z):
        c = s.cab; ax = np.abs(x); r = rint(ax - (c['x'](y) - c['plan'](z)), (z - c['zf'](y) + c['bowF'] * (ax / s.W) ** 2) * c['cf'], c['rA'])
        r = rint(r, (-z + c['zr'](y) + c['bowR'] * (ax / s.W) ** 2) * c['cr'], c['rC']); r = rint(r, y - (c['roof'](z) + c['crown'] * (1 - (ax / (s.W * .75)) ** 2)), c['rR'](z)); return np.maximum(r, c['base'] - y)
    def f(s, x, y, z):
        r = s.lower(x, y, z)
        if s.extra: r = s.extra(s, x, y, z, r)
        if s.cab: r = runi(r, s.cabin(x, y, z), s.ru)
        return r
    def normal(s, P, e=.0016):
        x, y, z = P.T; return nrm(np.stack([s.f(x + e, y, z) - s.f(x - e, y, z), s.f(x, y + e, z) - s.f(x, y - e, z), s.f(x, y, z + e) - s.f(x, y, z - e)], 1))
    # view: (ray axis, sign, u axis, v axis)
    VIEW = dict(side=(0, 1, 2, 1), top=(1, 1, 2, 0), front=(2, 1, 0, 1), back=(2, -1, 0, 1))
    def lift(s, view, uv):
        """Project 2D points of a view on the outer surface: positions, normals, hit."""
        ax, sg, ua, va = s.VIEW[view]; n = len(uv); P = np.zeros((n, 3)); P[:, ua] = uv[:, 0]; P[:, va] = uv[:, 1]; hi, lo = {'side': (s.W + .12, 0), 'top': (s.H + .1, .1), 'front': (s.L / 2 + .12, -s.L / 2), 'back': (s.L / 2 + .12, -s.L / 2)}[view]
        M = (170 if getattr(s, 'thin', 0) else 70) if view in ('front', 'back') else 44; ts = np.linspace(hi, lo, M + 1); a = np.full(n, np.nan); b = np.full(n, np.nan); un = np.ones(n, bool)
        for i, t in enumerate(ts):
            idx = np.where(un)[0]
            if len(idx) == 0: break
            Q = P[idx]; Q[:, ax] = sg * t; neg = s.f(*Q.T) < 0; k = idx[neg]; a[k] = ts[max(0, i - 1)]; b[k] = t; un[k] = False
        hit = ~un; idx = np.where(hit)[0]; a = a[idx]; b = b[idx]; Q = P[idx]
        for _ in range(13): m = (a + b) / 2; Q[:, ax] = sg * m; ng = s.f(*Q.T) < 0; b = np.where(ng, m, b); a = np.where(ng, a, m)
        Q[:, ax] = sg * (a + b) / 2; P[idx] = Q; N = np.zeros((n, 3)); N[:, ax] = sg
        if len(idx): N[idx] = s.normal(P[idx])
        return P, N, hit
    def seams(s):
        """3D polylines where the skin turns from one view to the next (45 degrees), and where the cabin meets the body."""
        out = []; W = s.W; n = 60; L = s.L / 2; X = np.linspace(0, W, 26); add = lambda x, y, z: out.append(np.stack(np.broadcast_arrays(x, y, z), 1)); one = np.ones(26); F = lambda x, y, z: s.feat(x, y, z) if s.feat else 0; phis = (22.5, 45, 67.5) if s.fine else (45,)
        dk = lambda x, z: s.deck(z) + s.crown * (1 - np.minimum((x / W) ** 2, 1.2)); sd = lambda x, y, z: s.plan(z) - s.sec(y) + F(x, y, z)
        for ph in phis:
            A1 = 1 - math.cos(math.radians(ph)); B1 = 1 - math.sin(math.radians(ph)); z = np.linspace(-L, L, n); r = s.rs(z); y = s.deck(z) - r * B1; x = W * np.ones(n)
            for _ in range(6): x = sd(x, y, z) - r * A1; y = dk(x, z) - r * B1
            add(x, y, z)
            for g, end, bow in ((1, s.nose, s.bowF), (-1, s.tail, s.bowR)):
                y = s.deck(g * L * one); q = (X / W) ** 2; z = g * end(y)
                for _ in range(8): r = s.rs(z); z = g * (end(y) - bow * q - r * A1); y = dk(X, z) - r * B1
                add(X, y, z); y = np.linspace(s.ymin, s.deck(g * L * np.ones(1))[0] + .02, 26); x = W * one; r = s.rcF if g > 0 else s.rcR; z = g * end(y)
                for _ in range(8): z = g * (end(y) - bow * (x / W) ** 2 - r * B1); x = sd(x, y, z) - r * A1
                add(x, y, z)
            if s.cab:
                c = s.cab; z = np.linspace(-L, L, n * 2); r = c['rR'](z); y = c['roof'](z); x = W * .8 * np.ones(n * 2); rf = lambda x, z: c['roof'](z) + c['crown'] * (1 - (x / (W * .75)) ** 2)
                for _ in range(8): x = c['x'](y) - c['plan'](z) - r * A1; y = rf(x, z) - r * B1
                add(x, y, z)
                for g, end, bow, cc, rr in ((1, c['zf'], c['bowF'], c['cf'], c['rA']), (-1, c['zr'], c['bowR'], c['cr'], c['rC'])):
                    y = np.linspace(c['y0'] - .1, c['y1'] + .03, 30); x = c['x'](y)
                    for _ in range(8): z = end(y) - g * (bow * (x / W) ** 2 + rr * B1 / cc); x = c['x'](y) - c['plan'](z) - rr * A1
                    add(x, y, z); q = (X / W) ** 2; y = c['y1'] * one; z = end(y)
                    for _ in range(14): r = c['rR'](z); z = end(y) - g * (bow * q + r * A1 / cc); y = .5 * y + .5 * (rf(X, z) - r * B1)
                    add(X, y, z)
        if s.cab:
            c = s.cab; zc = (float(c['zf'](c['y0'])) + float(c['zr'](c['y0']))) / 2; th = np.linspace(0, math.pi, 90)
            for of in ((0, 1.6, -1.6) if s.fine else (0,)):
                lo = np.zeros(90); hi = np.full(90, L); of *= s.ru
                for _ in range(22): m = (lo + hi) / 2; x = np.sin(th) * m; z = zc + np.cos(th) * m; xx = np.minimum(x, s.plan(z)); y = dk(x, z) + max(0, -of); ins = s.cabin(x, y, z) < max(0, of); lo = np.where(ins, m, lo); hi = np.where(ins, hi, m)
                add(x, y, z)
        res = []
        for q in out:
            if isinstance(q, tuple): continue
            v = np.abs(s.f(*q.T)) < .006; res.append((q, s.normal(q), v))
        return res
    def at(s, view, u, v):
        w = getattr(s, 'wsf', None)
        if w and view == 'front' and v > w[0]: z = w[1](u, v); d = .002; n = nrm(A([-(w[1](u + d, v) - w[1](u - d, v)) / (2 * d), -(w[1](u, v + d) - w[1](u, v - d)) / (2 * d), 1.])); return A([u, v, z]), n
        P, N, h = s.lift(view, A([[u, v]], float)); return P[0], N[0]

# ---------- mesh collection ----------
class Bag:
    def __init__(s): s.d = {}; s.pivot = {}
    def add(s, part, P, N, T, col=(1, 1, 1, 1), uv=(0, 0), uv2=(0, 0)):
        P = A(P, float); n = len(P)
        if n == 0 or len(T) == 0: return
        f = lambda v, k: np.broadcast_to(A(v, float), (n, k)).copy(); s.d.setdefault(part, []).append((P, A(N, float), A(T, int), f(col, 4), f(uv, 2), f(uv2, 2)))
    def cat(s, part):
        o = 0; r = [[] for _ in range(6)]
        for q in s.d[part]:
            for i in range(6): r[i].append(q[i] + o if i == 2 else q[i])
            o += len(q[0])
        return [np.concatenate(x) for x in r]
def trim(h, s=.3, m=0., cast=0., em=0): return dict(col=(*hexc(h), 1), uv=(s, m), uv2=(cast, em))
def mirrored(P, N, T): k = A([-1, 1, 1]); return P * k, N * k, T[:, ::-1]

# ---------- primitives: return P,N,T ----------
def grid(nu, nv, closeu=False, closev=False):
    i, j = np.meshgrid(np.arange(nu if closeu else nu - 1), np.arange(nv if closev else nv - 1), indexing='ij'); i = i.ravel(); j = j.ravel(); a = i * nv + j; b = ((i + 1) % nu) * nv + j; c = ((i + 1) % nu) * nv + (j + 1) % nv; d = i * nv + (j + 1) % nv; return np.concatenate([np.stack([a, b, c], 1), np.stack([a, c, d], 1)])
def fixw(P, N, T):
    """Make the winding agree with the normals."""
    g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); m = N[T].mean(1); fl = (g * m).sum(1) < 0; T = T.copy(); T[fl] = T[fl][:, ::-1]; return P, N, T
def autos(P, T, ang=40):
    """Split normals: smooth below ang degrees."""
    P = A(P, float); T = A(T, int); key = {}; idx = np.empty(len(P), int)
    for i, p in enumerate(np.round(P * 5000).astype(int)): idx[i] = key.setdefault(tuple(p), len(key))
    g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); ok = np.linalg.norm(g, axis=1) > 1e-12; T = T[ok]; g = g[ok]; u = nrm(g); inc = {}
    for t, tri in enumerate(T):
        for v in tri: inc.setdefault(idx[v], []).append(t)
    c = math.cos(math.radians(ang)); VP = []; VN = []; VT = []; cache = {}
    for t, tri in enumerate(T):
        f = []
        for v in tri:
            l = A(inc[idx[v]]); l = l[(u[l] @ u[t]) > c]; n = g[l].sum(0); n = n / max(np.linalg.norm(n), 1e-12); k = (idx[v], tuple(np.round(n, 3)))
            if k not in cache: cache[k] = len(VP); VP.append(P[v]); VN.append(n)
            f.append(cache[k])
        VT.append(f)
    return A(VP), A(VN), A(VT, int)
def move(m, c=(0, 0, 0), R=None): P, N, T = m; return (P @ R.T if R is not None else P) + A(c), (N @ R.T if R is not None else N), T
def rbox(c, size, r=.01, R=None, seg=1, div=(1, 1, 1), disp=None):
    """Box with rounded edges. div subdivides the flat parts, disp(P)->offset along the normal."""
    h = A(size, float) / 2
    if r <= .0025 and disp is None:
        P = A([(x, y, z) for x in (-h[0], h[0]) for y in (-h[1], h[1]) for z in (-h[2], h[2])]); Q = []; N = []; T = []
        for a in range(3):
            for g in (-1, 1): i = np.where(P[:, a] * g > 0)[0]; o = len(Q) * 4; Q.append(P[i]); n = np.zeros(3); n[a] = g; N.append(np.tile(n, (4, 1))); T += [(o, o + 1, o + 3), (o, o + 3, o + 2)]
        return move(fixw(np.concatenate(Q), np.concatenate(N), A(T, int)), c, R)
    r = min(r, h.min() * .98); Ps = []; Ns = []; Ts = []; o = 0
    def ax(k): d = [-math.tan(math.pi / 4 * (1 - i / seg)) for i in range(seg)]; f = np.linspace(-1, 1, div[k] + 1); H = h[k] - r; return [(-H, q) for q in d] + [(H * t, 0.) for t in f] + [(H, -q) for q in d[::-1]]
    for a in range(3):
        b, c2 = (a + 1) % 3, (a + 2) % 3; U = ax(b); W = ax(c2)
        for sg in (1, -1):
            P = np.zeros((len(U) * len(W), 3)); N = np.zeros_like(P); k = 0
            for ub, un in U:
                for wb, wn in W: n = np.zeros(3); n[a] = sg; n[b] = un; n[c2] = wn; n /= np.linalg.norm(n); q = np.zeros(3); q[a] = sg * (h[a] - r); q[b] = ub; q[c2] = wb; P[k] = q + n * r; N[k] = n; k += 1
            Ps.append(P); Ns.append(N); Ts.append(grid(len(U), len(W)) + o); o += len(P)
    P = np.concatenate(Ps); N = np.concatenate(Ns); T = np.concatenate(Ts)
    if disp is not None:
        P = P + N * disp(P)[:, None]; P, N, T = fixw(P, N, T); N = smoothn(P, T)
    return move(fixw(P, N, T), c, R)
def smoothn(P, T):
    k = np.round(P * 4000).astype(int); _, inv = np.unique(k, axis=0, return_inverse=True); inv = inv.ravel(); g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); acc = np.zeros((inv.max() + 1, 3))
    for i in range(3): np.add.at(acc, inv[T[:, i]], g)
    return nrm(acc)[inv]
def lathe(c, prof, axis='y', sides=24, R=None, ang=40, a0=0, a1=360):
    """prof [(radius, height)...] around the axis."""
    p = A(prof, float); full = a1 - a0 >= 360; n = sides if full else sides + 1; th = np.radians(a0 + (a1 - a0) * np.arange(n) / sides); d = nrm(np.diff(p, axis=0)); sn = np.stack([d[:, 1], -d[:, 0]], 1); Ps = []; Ns = []; Ts = []; o = 0; ca = math.cos(math.radians(ang))
    for i in range(len(p) - 1):
        if np.allclose(p[i], p[i + 1]): continue
        na = sn[i]; nb = sn[i]
        if i > 0 and sn[i] @ sn[i - 1] > ca: na = sn[i] + sn[i - 1]
        if i < len(p) - 2 and sn[i] @ sn[i + 1] > ca: nb = sn[i] + sn[i + 1]
        for q, m in ((p[i], na), (p[i + 1], nb)): m = m / np.linalg.norm(m); Ps.append(np.stack([q[0] * np.cos(th), np.full(n, q[1]), q[0] * np.sin(th)], 1)); Ns.append(np.stack([m[0] * np.cos(th), np.full(n, m[1]), m[0] * np.sin(th)], 1))
        Ts.append(grid(2, n, False, full) + o); o += 2 * n
    P = np.concatenate(Ps); N = np.concatenate(Ns); T = np.concatenate(Ts); g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); T = T[np.linalg.norm(g, axis=1) > 1e-12]
    if axis == 'x': M = A([[0, 1, 0], [1, 0, 0], [0, 0, 1]]); P = P @ M.T; N = N @ M.T
    if axis == 'z': M = A([[1, 0, 0], [0, 0, 1], [0, 1, 0]]); P = P @ M.T; N = N @ M.T
    return move(fixw(P, N, T), c, R)
def cyl(c, r, h, axis='y', sides=20, bev=.0, R=None, r2=None):
    r2 = r if r2 is None else r2; b = min(bev, r * .5, h * .45); p = [(0, -h / 2), (r - b, -h / 2), (r, -h / 2 + b), (r2, h / 2 - b), (r2 - b, h / 2), (0, h / 2)] if b else [(0, -h / 2), (r, -h / 2), (r2, h / 2), (0, h / 2)]; return lathe(c, p, axis, sides, R, 50 if b else 30)
def ball(c, size, sides=16, R=None):
    k = max(4, sides // 2); m = lathe((0, 0, 0), [(math.sin(math.pi * i / k) * .5, -math.cos(math.pi * i / k) * .5) for i in range(k + 1)], 'y', sides, None, 180); s = A(size if hasattr(size, '__len__') else (size,) * 3, float); return move((m[0] * s, nrm(m[1] / s), m[2]), c, R)
def smooth_path(p, k=4, closed=False):
    p = A(p, float); n = len(p); out = []
    for i in range(n if closed else n - 1):
        a, b, c, d = (p[(i + j) % n] if closed else p[min(max(i + j, 0), n - 1)] for j in (-1, 0, 1, 2))
        for j in range(k): t = j / k; out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - 3 * c + d - a) * t ** 3))
    if not closed: out.append(p[-1])
    return A(out)
def sweep(path, nor, prof, closed=False, closedp=True, ang=40, caps=True):
    """Profile [(across, out)...] along a path with surface normals. across = path direction x normal."""
    path = A(path, float); nor = A(nor, float); nor = np.broadcast_to(nor, path.shape); n = len(path); t = nrm(np.roll(path, -1, 0) - np.roll(path, 1, 0)) if closed else nrm(np.gradient(path, axis=0)); b = nrm(np.cross(t, nor)); nn = nrm(np.cross(b, t)); p = A(prof, float); m = len(p); Ps = []; Ns = []; Ts = []; o = 0; k = m if closedp else m - 1; d = nrm(np.array([p[(i + 1) % m] - p[i] for i in range(k)])); sn = np.stack([d[:, 1], -d[:, 0]], 1)
    if closedp and area2(p) < 0: sn = -sn
    ca = math.cos(math.radians(ang))
    for i in range(k):
        na = sn[i]; nb = sn[i]
        if (closedp or i > 0) and sn[i] @ sn[i - 1] > ca: na = sn[i] + sn[i - 1]
        if (closedp or i < k - 1) and sn[i] @ sn[(i + 1) % k] > ca: nb = sn[i] + sn[(i + 1) % k]
        for q, w in ((p[i], na), (p[(i + 1) % m], nb)): w = w / np.linalg.norm(w); Ps.append(path + b * q[0] + nn * q[1]); Ns.append(b * w[0] + nn * w[1])
        Ts.append(grid(2, n, False, closed) + o); o += 2 * n
    if closedp and caps and not closed:
        tr = A(tessellate_polygon([[Vector((q[0], q[1], 0)) for q in p]]), int)
        for e, sg in ((0, -1), (n - 1, 1)): Ps.append(path[e] + np.outer(p[:, 0], b[e]) + np.outer(p[:, 1], nn[e])); Ns.append(np.tile(t[e] * sg, (m, 1))); Ts.append(tr + o); o += m
    return fixw(np.concatenate(Ps), np.concatenate(Ns), np.concatenate(Ts))
def tube(path, r, sides=8, closed=False, k=4, caps=True):
    p = smooth_path(path, k, closed) if k > 1 else A(path, float); t = nrm(np.gradient(p, axis=0)); up = A([0, 1, 0]) if abs(t[:, 1]).mean() < .8 else A([1, 0, 0]); n = nrm(np.cross(np.cross(t, up) + 1e-7, t)); return sweep(p, n, [(r * math.cos(2 * math.pi * i / sides), r * math.sin(2 * math.pi * i / sides)) for i in range(sides)], closed, True, 80, caps)
def extr(poly, axis, a, b, bev=0, ang=30, taper=None):
    """Extrude a closed 2D polygon along an axis from a to b. poly coordinates: axis x -> (z,y), y -> (x,z), z -> (x,y)."""
    p = A([q[:2] for q in poly], float); m = len(p); M = {'x': lambda u, v, w: (w, v, u), 'y': lambda u, v, w: (u, w, v), 'z': lambda u, v, w: (u, v, w)}[axis]; P = []; T = []; rings = [(p, a), (p, b)]
    if bev: q = offset(p, -bev); rings = [(q, a), (p, a + bev * np.sign(b - a)), (p, b - bev * np.sign(b - a)), (q, b)]
    for q, w in rings: P += [M(u, v, w) for u, v in q]
    for k in range(len(rings) - 1):
        for i in range(m): j = (i + 1) % m; o = k * m; T += [(o + i, o + j, o + m + j), (o + i, o + m + j, o + m + i)]
    tr = A(tessellate_polygon([[Vector((u, v, 0)) for u, v in rings[0][0]]]), int); T += [tuple(t) for t in tr]; T += [tuple(t + m * (len(rings) - 1)) for t in tr]; P = A(P, float); T = A(T, int); c = P.mean(0)
    # orientation: polygon sense decides
    s = 1 if area2(p) > 0 else -1; d = np.sign(b - a) * {'x': -1, 'y': -1, 'z': 1}[axis] * s; ns = m * 2 * (len(rings) - 1); T[:ns] = T[:ns] if d > 0 else T[:ns][:, ::-1]
    ax = {'x': 0, 'y': 1, 'z': 2}[axis]; g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); e = np.zeros(len(T)); nt = len(tr); e[ns:ns + nt] = -np.sign(b - a); e[ns + nt:] = np.sign(b - a); fl = (np.arange(len(T)) >= ns) & (g[:, ax] * e < 0); T[fl] = T[fl][:, ::-1]
    return autos(P, T, ang)
_tc = {}
def text(s, size, c, R=None, depth=.004, font=None):
    """Raised letters facing +z (front) by default; readable from outside when R turns them to the wanted side."""
    k = (s, font, depth > .0015)
    if k not in _tc:
        cu = bpy.data.curves.new('t', 'FONT'); cu.body = s; cu.size = 1; cu.extrude = .5 if depth > .0015 else 0; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'; cu.resolution_u = 1
        if font: cu.font = bpy.data.fonts.load(font)
        o = bpy.data.objects.new('t', cu); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.update(); me = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); me.calc_loop_triangles(); P = A([tuple(v.co) for v in me.vertices]); T = A([tuple(t.vertices) for t in me.loop_triangles], int); _tc[k] = (P, T); bpy.data.objects.remove(o)
    P, T = _tc[k]; P = P * A([size, size, depth]); P = P * A([-1, 1, 1]); T = T[:, ::-1]; return move(autos(P, T, 30), c, R)

# ---------- panels ----------
class Panel:
    """view + closed 2D outline. kind: panel (own object), hole (nothing), glass (window pane, belongs to 'part'), lamp (lens)."""
    def __init__(s, name, view, poly, kind='panel', part=None, gap=.0055, seal=None, lamp=None, tone=None): s.name = name; s.view = view; s.poly = A(poly, float); s.kind = kind; s.part = part or name; s.seal = seal; s.lamp = lamp; g = gap if kind == 'panel' else 0; s.inn = offset(s.poly, -g / 2) if g else s.poly; s.out = offset(s.poly, g / 2) if g else s.poly
LOD = [dict(ang=13, amax=.18, amin=.017), dict(ang=24, amax=.5, amin=.05)]
def refine(sh, view, box, q):
    ax, sg = sh.VIEW[view][:2]; u0, u1, v0, v1 = box; nu = max(1, round((u1 - u0) / q['amax'])); nv = max(1, round((v1 - v0) / q['amax'])); us = np.linspace(u0, u1, nu + 1); vs = np.linspace(v0, v1, nv + 1); c = A([(us[i], us[i + 1], vs[j], vs[j + 1]) for i in range(nu) for j in range(nv)]); done = []; ca = math.cos(math.radians(q['ang']))
    for _ in range(9):
        if len(c) == 0: break
        n = len(c); f = [0, .5, 1]; uv = np.concatenate([np.stack([c[:, 0] + (c[:, 1] - c[:, 0]) * a, c[:, 2] + (c[:, 3] - c[:, 2]) * b], 1) for a in f for b in f]); P, N, h = sh.lift(view, uv); N = N.reshape(9, n, 3); h = h.reshape(9, n); w = N[:, :, ax] * sg; ok = h & (w > .34)
        def var(pairs):
            m = np.ones(n)
            for a, b in pairs: d = (N[a] * N[b]).sum(1); m = np.minimum(m, np.where(ok[a] & ok[b], d, 1))
            return m
        su = var([(0, 3), (3, 6), (1, 4), (4, 7), (2, 5), (5, 8), (0, 6), (1, 7), (2, 8)]); sv = var([(0, 1), (1, 2), (3, 4), (4, 5), (6, 7), (7, 8), (0, 2), (3, 5), (6, 8)]); part = ok.any(0) & ~ok.all(0); lu = c[:, 1] - c[:, 0]; lv = c[:, 3] - c[:, 2]
        a = ((su < ca) & (lu > q['amin'] * 2)) | (part & (lu > q['amin'] * 4)); b = ((sv < ca) & (lv > q['amin'] * 2)) | (part & (lv > q['amin'] * 4)); none = ~ok.any(0) & (lu < .2); a &= ~none; b &= ~none; keep = ~(a | b); done.append(c[keep]); nx = []
        for m, su_, sv_ in ((a & b, 1, 1), (a & ~b, 1, 0), (~a & b, 0, 1)):
            d = c[m]; mu = (d[:, 0] + d[:, 1]) / 2; mv = (d[:, 2] + d[:, 3]) / 2
            for p in ([(d[:, 0], mu), (mu, d[:, 1])] if su_ else [(d[:, 0], d[:, 1])]):
                for r in ([(d[:, 2], mv), (mv, d[:, 3])] if sv_ else [(d[:, 2], d[:, 3])]): nx.append(np.stack([p[0], p[1], r[0], r[1]], 1))
        c = np.concatenate(nx) if nx else c[:0]
    if len(c): done.append(c)
    c = np.concatenate(done); p = np.concatenate([c[:, [0, 2]], c[:, [0, 3]], c[:, [1, 2]], c[:, [1, 3]]]); return np.unique(np.round(p, 5), axis=0)
def segdist(P, S0, S1):
    r = np.full(len(P), 9.); d = S1 - S0; l = np.maximum((d * d).sum(1), 1e-12)
    for i in range(0, len(P), 400): q = P[i:i + 400, None, :] - S0[None]; t = np.clip((q * d[None]).sum(2) / l, 0, 1); r[i:i + 400] = np.linalg.norm(q - t[..., None] * d[None], axis=2).min(1)
    return r
class Body:
    def __init__(s, sh, panels, lod=0, lines=()): s.sh = sh; s.panels = panels; s.lod = lod; s.lines = lines; s.bag = Bag(); sh.fine = lod == 0; s.seam = sh.seams(); s.go()
    def go(s):
        for v in ('side', 'top', 'front', 'back'): s.view(v)
    def view(s, view, q=None, inner=False):
        sh = s.sh; ax, sg, ua, va = sh.VIEW[view]; q = q or LOD[s.lod]; L = sh.L / 2 + .02; box = {'side': (-L, L, sh.ymin - .01, sh.H + .02), 'top': (-L, L, 0, sh.W + .02)}.get(view, (0, sh.W + .02, sh.ymin - .01, sh.H + .02)); pts = [tuple(p) for p in refine(sh, view, box, q)]; S0 = []; S1 = []; edges = []; vs = []
        def line(p, closed):
            o = len(vs); vs.extend(tuple(x) for x in p); n = len(p); e = [(o + i, o + (i + 1) % n) for i in range(n if closed else n - 1)]; edges.extend(e); return p
        outl = []
        for P in s.panels:
            if P.view == view:
                for k, pl in enumerate((P.out, P.inn) if P.inn is not P.out else (P.out,)): line(pl, True); outl.append((pl, np.roll(pl, -1, 0)))
            else:
                X, N, h = sh.lift(P.view, P.out); d = N[:, ax] * sg; ok = h & (d > .2); Y = X[:, [ua, va]]
                if view != 'side': ok &= X[:, 0] >= -.03
                n = len(Y)
                for i in range(n):
                    j = (i + 1) % n
                    if ok[i] and ok[j] and np.linalg.norm(Y[i] - Y[j]) < .2: o = len(vs); vs.append(tuple(Y[i])); vs.append(tuple(Y[j])); edges.append((o, o + 1)); outl.append((Y[i:i + 1], Y[j:j + 1]))
        for Y3, N3, ok in s.seam:
            ok = ok & (N3[:, ax] * sg > .3)
            for i in range(len(Y3) - 1):
                if ok[i] and ok[i + 1]: o = len(vs); vs.append(tuple(Y3[i][[ua, va]])); vs.append(tuple(Y3[i + 1][[ua, va]])); edges.append((o, o + 1))
        if view == 'side': zz = np.linspace(-L + .03, L - .03, 60); line(np.stack([zz, sh.bot(zz) + .004], 1), False)
        elif view != 'top': xx = np.linspace(0, sh.W - .01, 14); line(np.stack([xx, np.full(14, float(sh.bot((L if view == 'front' else -L) * .985)) + .006)], 1), False)
        for v, p in s.lines:
            if v == view: line(A(p), False)
        if view != 'side': y0, y1 = box[2:] if view != 'top' else box[:2]; line(A([(0, t) if view != 'top' else (t, 0) for t in np.linspace(y0, y1, int((y1 - y0) / .07))]), False)
        if vs:
            e = A(edges); V0 = A(vs); a = V0[e[:, 0]]; b = V0[e[:, 1]]; pp = A(pts); near = segdist(pp, a, b); pts = [tuple(p) for p, d in zip(pp, near) if d > min(.012, q['amin'] * 1.0)]
        allv = [Vector(p) for p in vs + pts]; r = delaunay_2d_cdt(allv, edges, [], 0, 1e-5); V = A([tuple(p) for p in r[0]]); F = A([f for f in r[2] if len(f) == 3], int); X, N, h = sh.lift(view, V); mc = V[F].mean(1); XC, NC, hc = sh.lift(view, mc); g = np.cross(X[F[:, 1]] - X[F[:, 0]], X[F[:, 2]] - X[F[:, 0]]); fl = g[:, ax] * sg < 0; F[fl] = F[fl][:, ::-1]; g[fl] *= -1; gn = nrm(g)
        good = h[F].all(1) & hc & (gn[:, ax] * sg > .10) & (np.linalg.norm(g, axis=1) > 1e-9) & ((gn * NC).sum(1) > (.80 if inner else .2 if sh.extra else .55))
        if view != 'side': good &= mc[:, 0 if view != 'top' else 1] > 0
        own = np.full(len(F), -1); drop = np.zeros(len(F), bool)
        for i, P in enumerate(s.panels):
            if P.view == view:
                o = inside(P.out, mc) & (own < 0) & ~drop; n = inside(P.inn, mc); own[o & n] = i; drop |= o & ~n
            else:
                a2, s2, u2, v2 = sh.VIEW[P.view]; c = (NC[:, a2] * s2 > .06) & good; idx = np.where(c)[0]
                if len(idx) == 0: continue
                p2 = XC[idx][:, [u2, v2]]; m = inside(P.out, p2); idx = idx[m]
                if len(idx) == 0: continue
                Q, _, hh = sh.lift(P.view, XC[idx][:, [u2, v2]]); m = hh & (np.abs(Q[:, a2] - XC[idx][:, a2]) < .02); drop[idx[m]] = True
        w = np.stack([np.abs(NC[:, 0]) if True else 0, NC[:, 1], NC[:, 2], -NC[:, 2]], 1); me = {'side': 0, 'top': 1, 'front': 2, 'back': 3}[view]; dom = w[:, me] >= w.max(1) * getattr(s.sh, 'dom', .93); good &= ~drop & (dom | (own >= 0)); S = (np.concatenate([a for a, _ in outl]), np.concatenate([b for _, b in outl])) if outl else None
        for i in [-1] + sorted(set(own[good & (own >= 0)])):
            m = good & (own == i); f = F[m]
            if len(f) == 0: continue
            P = s.panels[i] if i >= 0 else None; used, inv = np.unique(f, return_inverse=True); f = inv.reshape(-1, 3); s.emit(P, view, V[used], X[used], N[used], f, S, inner)
    def both(s, view, part, P, N, T, **k):
        """Add and mirror. In the side view L/R parts are separate objects."""
        a = part; b = part
        if view == 'side' and part[:4] in ('door', 'slid') or '#' in part: a = part.replace('#', '') if '#' in part else part; h, t = a.split('.'); a = h + 'R.' + t; b = h + 'L.' + t
        s.bag.add(a, P, N, T, **k); s.bag.add(b, *mirrored(P, N, T), **k)
    def emit(s, P, view, V, X, N, T, S, inner):
        ax, sg = s.sh.VIEW[view][:2]; kind = P.kind if P else 'shell'; part = P.part if P else 'shell'
        if kind == 'hole': return
        if inner:
            if kind in ('glass', 'lamp'): return
            s.inner(part, view, X, N, T); return
        if kind == 'glass': s.both(view, part + '.glass', X - N * .005, N, T); return
        if kind == 'lamp': s.lens(P, view, V, X, N, T); return
        tc = s.sh.two(X[T].mean(1), N[T].mean(1)) * np.ones(len(T))
        for tv in (0, 1):
            f = T[(tc > .5) == (tv == 1)]
            if len(f): u, i = np.unique(f, return_inverse=True); s.both(view, part + '.paint', X[u], N[u], i.reshape(-1, 3), col=(1, tv, 0, 1))
        if s.lod: return
        # folded edges along cuts
        e = np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]); k = np.sort(e, 1); u, idx, cnt = np.unique(k, axis=0, return_index=True, return_counts=True); be = e[idx[cnt == 1]]
        if S is None or len(be) == 0: return
        mid = (V[be[:, 0]] + V[be[:, 1]]) / 2; on = (segdist(mid, *S) < .0012); be = be[on]
        if len(be) == 0: return
        t = np.zeros_like(X); d = X[be[:, 1]] - X[be[:, 0]]; o = nrm(np.cross(d, N[be[:, 0]])); np.add.at(t, be[:, 0], o); np.add.at(t, be[:, 1], o); t = nrm(t); ids = np.unique(be); mp = np.full(len(X), -1); mp[ids] = np.arange(len(ids)); n = len(ids); B = X[ids]; Bn = N[ids]; Bt = t[ids]; r = .0022; dp = .016 if P else .02; R = [(B, Bn), (B + Bt * r * .7 - Bn * r * .3, nrm(Bn + Bt)), (B + Bt * r - Bn * r, Bt), (B + Bt * r - Bn * dp, Bt)]
        if not P: R += [(B + Bt * r - Bn * dp, Bn), (B + Bt * .034 - Bn * (dp + .001), Bn)]
        Pp = np.concatenate([a for a, _ in R]); Nn = np.concatenate([b for _, b in R]); a = mp[be[:, 0]]; b = mp[be[:, 1]]; Tt = []
        for k in range(len(R) - 1):
            if k == 3: continue
            Tt += [np.stack([b + k * n, a + k * n, a + (k + 1) * n], 1), np.stack([b + k * n, a + (k + 1) * n, b + (k + 1) * n], 1)]
        c = np.tile(s.tone(B, Bn), (len(R), 1)); c[2 * n:, 0] *= .55; s.both(view, part + '.paint', Pp, Nn, np.concatenate(Tt), col=c)
    def tone(s, X, N): c = np.ones((len(X), 4)); c[:, 1] = s.sh.two(X, N) ; return c
    def inner(s, part, view, X, N, T):
        c = X[T].mean(1); cab = s.sh.inside(c) if hasattr(s.sh, 'inside') else np.zeros(len(c), bool); Q = X - N * .021
        for m, k in ((cab, s.sh.lining), (~cab, trim('2b2b2e', .15))):
            if m.any(): u, i = np.unique(T[m], return_inverse=True); s.both(view, part + '.trim', Q[u], -N[u], i.reshape(-1, 3)[:, ::-1], **k)
    def lens(s, P, view, V, X, N, T):
        """uv = lamp-local -1..1, uv2 = (group, kind); colour of the glass."""
        c = (P.poly.max(0) + P.poly.min(0)) / 2; h = (P.poly.max(0) - P.poly.min(0)) / 2; g, k, col = P.lamp; uv = (V - c) / h; s.bag.add('shell.light', X - N * .002, N, T, (*hexc(col), h[0] / max(h)), uv, (g + (.25 if False else 0), k)); a, b, t = mirrored(X - N * .002, N, T); s.bag.add('shell.light', a, b, t, (*hexc(col), h[0] / max(h)), uv * A([-1, 1]) if view != 'side' else uv, (g + .5 if g in (2,) else g, k))
    # ---- things laid on the surface
    def on(s, view, pts, off=0): P, N, h = s.sh.lift(view, A(pts, float)); return P + N * off, N, h
    def strip(s, part, view, pts, prof, k, closed=False, step=.05, off=0, mir=True):
        """Trim strip following the surface. prof in metres (across,out)."""
        p = resample(pts, step, closed); P, N, h = s.on(view, p, off); m = sweep(P[h], N[h], prof, closed); s.put(part, m, k, mir, view)
    def put(s, part, m, k, mir=False, view='x'):
        if mir: s.both(view, part, *m, **k)
        else: s.bag.add(part, *m, **k)
    def contour(s, y, z0, front=True, n=40, off=0, x1=None):
        """Plan outline of the body at height y from the right side round the nose (or tail) to the left; starts at |z|=z0."""
        sg = 1 if front else -1; v = 'front' if front else 'back'; W = s.sh.W; out = []; zs = np.linspace(z0, s.sh.L / 2, 14); P, N, h = s.sh.lift('side', np.stack([zs * sg, np.full(14, y)], 1)); a = [(p, q) for p, q, k in zip(P, N, h) if k and abs(q[2]) < .72]; xs = W * np.sin(np.linspace(math.pi / 2, 0, n)) ** .8; P, N, h = s.sh.lift(v, np.stack([xs, np.full(n, y)], 1)); a += [(p, q) for p, q, k in zip(P, N, h) if k and abs(q[2]) >= .7]; p = A([q[0] for q in a]); q = A([q[1] for q in a]); q[:, 1] = 0; q = nrm(q); p = p + q * off; k = A([-1, 1, 1]); p = np.concatenate([p, (p * k)[::-1][1:]]); q = np.concatenate([q, (q * k)[::-1][1:]]); return p, q

# ---------- finishing ----------
def ao(bag, rays=20, dist=.30, skip=(), only=None):
    """Occlusion in colour alpha of trim (and inner) vertices."""
    V = []; F = []; o = 0
    for k in bag.d:
        if k.endswith('.glass') or k.split('.')[0] in skip: continue
        P, N, T = bag.cat(k)[:3]; V.append(P); F.append(T + o); o += len(P)
    V = np.concatenate(V); F = np.concatenate(F); t = BVHTree.FromPolygons(V.tolist(), F.tolist()); rng = np.random.RandomState(3); D = nrm(rng.normal(size=(rays, 3)))
    for k, l in bag.d.items():
        if not k.endswith('.trim') or only and k.split('.')[0] not in only: continue
        for q in l:
            P, N, c = q[0], q[1], q[3]; key = {};
            for i in range(len(P)):
                h = (round(P[i][0] * 250), round(P[i][1] * 250), round(P[i][2] * 250), round(N[i][0] * 3), round(N[i][1] * 3), round(N[i][2] * 3)); a = key.get(h)
                if a is None:
                    n = N[i]; b = 0; w = Vector(P[i] + n * .004)
                    for d in D:
                        e = d if d @ n > 0 else -d; r = t.ray_cast(w, Vector(e), dist)
                        if r[0] is not None: b += 1 - r[3] / dist
                    a = key[h] = 1 - b / rays * .95
                c[i, 3] = max(.25, a)
MATS = {}
def matl(kind, paint=('c9302c', '222222')):
    if kind in MATS: return MATS[kind]
    m = bpy.data.materials.new(kind); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; MATS[kind] = m; at = nt.nodes.new('ShaderNodeVertexColor'); at.layer_name = 'Col'; sq = lambda h: (*[((x + .055) / 1.055) ** 2.4 for x in hexc(h)], 1)
    if kind == 'paint':
        mx = nt.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.inputs[6].default_value = sq(paint[0]); mx.inputs[7].default_value = sq(paint[1]); sp = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(at.outputs[0], sp.inputs[0]); nt.links.new(sp.outputs[1], mx.inputs[0]); nt.links.new(mx.outputs[2], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .3; b.inputs['Coat Weight'].default_value = 1; b.inputs['Coat Roughness'].default_value = .02; b.inputs['Metallic'].default_value = .15
    elif kind == 'glass': b.inputs['Base Color'].default_value = (.12, .16, .17, 1); b.inputs['Roughness'].default_value = .02; b.inputs['Alpha'].default_value = .35
    else:
        g = nt.nodes.new('ShaderNodeGamma'); g.inputs[1].default_value = 2.2; nt.links.new(at.outputs[0], g.inputs[0]); ml = nt.nodes.new('ShaderNodeMix'); ml.data_type = 'RGBA'; ml.blend_type = 'MULTIPLY'; ml.inputs[0].default_value = 1 if kind == 'trim' else 0; nt.links.new(g.outputs[0], ml.inputs[6]); nt.links.new(at.outputs[1], ml.inputs[7]); nt.links.new(ml.outputs[2], b.inputs['Base Color'])
        if kind == 'trim': uv = nt.nodes.new('ShaderNodeUVMap'); uv.uv_map = 'UVMap'; sp = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(uv.outputs[0], sp.inputs[0]); mt = nt.nodes.new('ShaderNodeMath'); mt.operation = 'SUBTRACT'; mt.inputs[0].default_value = 1; nt.links.new(sp.outputs[0], mt.inputs[1]); nt.links.new(mt.outputs[0], b.inputs['Roughness']); nt.links.new(sp.outputs[1], b.inputs['Metallic'])
        else: b.inputs['Roughness'].default_value = .05; b.inputs['Coat Weight'].default_value = 1
    return m
G2B = A([[1, 0, 0], [0, 0, 1], [0, 1, 0]], float)   # Blender (x,y,z) arrives in Unity as (x,z,y): the front faces +Y in Blender. This mirrors, so triangles are reversed in make().
def make(bag, pre='', paint=('c9302c', '222222')):
    """Blender objects from the bag. Pivots per part name."""
    objs = []; tot = {}
    for k in sorted(bag.d):
        P, N, T, c, u, w = bag.cat(k); part, mt = k.split('.'); pv = A(bag.pivot.get(part, (0, 0, 0)), float)
        # weld identical vertices
        key = np.round(np.concatenate([P * 8000, N * 90, c * 60, u * 200, w * 50], 1)).astype(np.int64); _, i, inv = np.unique(key, axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); T = inv[T]; T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]; P, N, c, u, w = P[i], N[i], c[i], u[i], w[i]
        me = bpy.data.meshes.new(pre + k); Q = (P - pv) @ G2B.T; M = N @ G2B.T; me.from_pydata(Q.tolist(), [], T[:, ::-1].tolist()); me.update(); li = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', li)
        a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); a.data.foreach_set('color', c[li].ravel()); l = me.uv_layers.new(name='UVMap'); l.data.foreach_set('uv', u[li].ravel()); l = me.uv_layers.new(name='UV2'); l.data.foreach_set('uv', w[li].ravel()); me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool)); me.normals_split_custom_set_from_vertices(nrm(M).tolist())
        o = bpy.data.objects.new(pre + k, me); o.location = Vector(G2B @ pv); bpy.context.scene.collection.objects.link(o); me.materials.append(matl(mt, paint)); objs.append(o); tot[k] = len(T)
    return objs, tot
def decimate(o, ratio):
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = ratio; me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me; return o
def export(name, objs):
    os.makedirs(OUT, exist_ok=True); bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'), use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode='STRIP', axis_forward='-Z', axis_up='Y', colors_type='LINEAR')
_env = None
def render(path, objs, views, size=(960, 540), samples=20):
    """views: [(suffix, camera position, target, lens)] in game space."""
    s = bpy.context.scene; global _env
    if not _env:
        w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; nt = w.node_tree; sk = nt.nodes.new('ShaderNodeTexSky'); sk.sky_type = 'NISHITA'; sk.sun_elevation = math.radians(38); sk.sun_rotation = math.radians(205); sk.sun_intensity = .35; nt.links.new(sk.outputs[0], nt.nodes['Background'].inputs[0]); nt.nodes['Background'].inputs[1].default_value = .13
        me = bpy.data.meshes.new('fl'); me.from_pydata([(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [], [(0, 1, 2, 3)]); f = bpy.data.objects.new('floor__', me); s.collection.objects.link(f); m = bpy.data.materials.new('fl'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.23, .23, .235, 1); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .8; me.materials.append(m); c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(c); s.camera = c; _env = c
        for x, z, h in ((-14, 10, 5), (-20, -6, 7), (16, 14, 6), (18, -10, 4), (0, 26, 6), (4, -24, 5)): b = bpy.data.meshes.new('b'); b.from_pydata([(x + a, z + e, q) for q in (0, h) for a, e in ((-4, -3), (4, -3), (4, 3), (-4, 3))], [], [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)]); bo = bpy.data.objects.new('b', b); s.collection.objects.link(bo)
    s.render.engine = 'CYCLES'; s.cycles.samples = samples; s.cycles.use_denoising = True; s.cycles.device = 'CPU'; s.cycles.max_bounces = 5; s.render.resolution_x, s.render.resolution_y = size; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'
    for suf, p, t, lens in views:
        c = _env; c.data.lens = lens; c.data.clip_start = .02; p = Vector(G2B @ A(p, float)); t = Vector(G2B @ A(t, float)); c.location = p; c.rotation_euler = (t - p).to_track_quat('-Z', 'Y').to_euler(); s.render.filepath = os.path.abspath(path + suf + '.png'); bpy.ops.render.render(write_still=True)
