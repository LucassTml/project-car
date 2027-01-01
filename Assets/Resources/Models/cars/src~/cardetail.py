"""Fittings shared by all vehicles: seals, bumpers, lamps, grilles, mirrors, interior, underbody, wheels."""
import carkit
from carkit import *
import panel as PN
RUB = trim('141416', .35); BLK = trim('1b1b1e', .42); GREY = trim('3a3b3f', .4); CHR = trim('e4e7ea', .93, 1); ALU = trim('b9bdc2', .7, .9); STEEL = trim('5c6066', .5, .7, .3); DARK = trim('121214', .15); UNDER = trim('26262a', .12, 0, .6)
PEB = lambda h, s=.25: trim(h, s, 0, .35)          # pebbled plastic
CLOTH = lambda h: trim(h, .06, 0, .8)
SEAL = [(-.008, -.001), (-.0065, .004), (0, .0055), (.0065, .004), (.008, -.001)]
def flat(w, h, b=.2): q = min(w * b, h); return [(-w / 2, -.002), (-w / 2 + q * .15, h * .55), (-w / 2 + q, h), (w / 2 - q, h), (w / 2 - q * .15, h * .55), (w / 2, -.002)]
class Auto(Body):
    """spec: see cars_def.py. Coordinates in game space."""
    def __init__(s, sp, lod=0):
        s.sp = sp; sh = sp['shape'];  s.wr = sp['wr']; s.wb = sp['wb']; s.xz = [s.wb / 2 + sp.get('axf', 0), -s.wb / 2 + sp.get('axr', 0)]; s.C = sp.get('int', dict()); sh.lining = PEB(s.C.get('door', '54493f'), .2); zc0, zc1 = sp['cabz']; sh.inside = lambda c: (c[:, 2] < zc0) & (c[:, 2] > zc1) | (c[:, 1] > sp['belt'] + .06); s.W = sh.W; s.Wi = sp.get('wi', sh.W); s.Lh = sh.L / 2; super().__init__(sh, sp['panels'], lod, sp.get('lines', ())); s.S = trimset(sp)
    def finish(s):
        for f in s.sp['fit']: f(s)
        if not s.lod: s.interior(); s.under(); s.linings(); s.doorseals()
    def doorseals(s):
        """Rubber behind the door gaps, so that no daylight shows from the seat."""
        for p in s.panels:
            if p.kind == 'panel' and p.part.startswith('door'): P, N, h = s.on('side', resample(p.poly, .06)); s.put('shell.trim', sweep(P[h] - N[h] * .0235, N[h], [(-.020, 0), (-.020, .0015), (.020, .0015), (.020, 0)], bool(h.all())), RUB, True)
    def linings(s):
        q = dict(ang=22, amax=.3, amin=.05)
        for v in ('side', 'top', 'front', 'back'): s.view(v, q, True)
    # ---- outside
    def seals(s, k=RUB, prof=SEAL, chrome=False, only=None):
        for p in s.panels:
            if p.kind == 'glass' and (not only or p.name in only):
                P, N, h = s.on(p.view, resample(p.poly, .09)); s.ring(p, P, N, prof, k)
                if chrome: s.ring(p, P, N, [(-.012, -.001), (-.011, .004), (-.0075, .005), (-.0065, 0)] if True else 0, CHR)
    def ring(s, p, P, N, prof, k): m = sweep(P, N, prof, True); s.put(p.part + '.trim', m, k, p.view == 'side', p.view)
    def frame(s, view, poly, prof, k, part='shell', off=0):
        P, N, h = s.on(view, resample(poly, .05), off); m = sweep(P[h], N[h], prof, bool(h.all())); s.put(part + '.trim', m, k, view in ('side',) or A(poly)[:, 0].min() > .001 and view != 'top', view)
    def bumper(s, front, y, h, k=BLK, out=.055, z0=None, strip=None, part='shell.trim', off=.004, r=.35, over=None, sunk=.01, paint=False):
        """Moulded bar round the corner, y = centre height."""
        p, n = s.contour(y, (abs(z0) if z0 else s.xz[0 if front else 1] * (1 if front else -1) + s.sp['ar'] + .03), front, 26, off); c = min(out, h) * r; H = h / 2; prof = [(-H, -sunk), (-H, out - c * 1.6), (-H + c * .45, out - c * .45), (-H + c * 1.5, out), (H - c * 1.5, out), (H - c * .45, out - c * .45), (H, out - c * 1.6), (H, -sunk)]; m = sweep(p, n, prof, False, True, 50)
        if paint: s.bag.add('shell.paint', *m, col=(1, 0, 0, 1))
        else: s.bag.add(part, *m, **k)
        if strip: hh, sk = strip[:2]; dy = strip[2] if len(strip) > 2 else 0; q = A([0, -dy * (1 if front else 1), 0]); s.bag.add(part, *sweep(p + A([0, dy, 0]), n, [(-hh / 2, out - .004), (-hh / 2 + .004, out + .006), (hh / 2 - .004, out + .006), (hh / 2, out - .004)], False), **sk)
        if over:
            for x in (-over, over): i = int(np.argmin(np.abs(p[:, 0] - x))); s.bag.add(part, *rbox(p[i] + n[i] * (out * .6), (.05, h * 1.7, out * 1.3), .02), **(RUB if k is CHR and s.sp.get('rubover') else k))
        return p, n
    def grille(s, poly, slats, k=BLK, depth=.05, back=DARK, frame=None, vert=0, sk=None, th=.006):
        """Recess behind a front hole, with horizontal and vertical bars."""
        p = A(poly); x1 = p[:, 0].max(); y0, y1 = p[:, 1].min(), p[:, 1].max(); xs = np.linspace(-x1, x1, 13); b = lambda y, o: np.stack([xs, np.full(13, y)], 1); P, N, h = s.on('front', b((y0 + y1) / 2, 0)); zc = P[:, 2] if h.all() else np.interp(xs, xs[h], P[h, 2]); s.bag.add('shell.trim', *fixw(*wall(xs, zc - depth, y0 - .01, y1 + .01)), **back)
        for i in range(slats): y = y0 + (y1 - y0) * (i + 1) / (slats + 1); s.bag.add('shell.trim', *sweep(np.stack([xs, np.full(13, y), zc - .008], 1), (0, 0, 1), [(-th, -.02), (-th, 0), (-th * .5, .004), (th * .5, .004), (th, 0), (th, -.02)]), **(sk or k))
        for i in range(vert): x = -x1 + 2 * x1 * (i + 1) / (vert + 1); z = float(np.interp(x, xs, zc)); s.bag.add('shell.trim', *rbox((x, (y0 + y1) / 2, z - .014), (.006, y1 - y0, .02), .002), **(sk or k))
        if frame: s.frame('front', poly, flat(.016, .008), frame)
    def lampbox(s, view, poly, k=BLK, w=.012, h=.007): s.frame(view, poly, flat(w, h), k)
    def roundlamp(s, x, y, r, k=CHR, view='front', deep=.0, w=.018, lens=('e8ecef', 1, 0), dome=.025, z=None):
        """Round lamp standing on the surface: chrome ring + domed lens."""
        P, N = s.sh.at(view, x, y); sg = 1 if view == 'front' else -1; z = P[2] if z is None else z; a = np.linspace(0, 1, 6); prof = [(r * q, sg * (dome * (1 - q * q))) for q in a][::-1]; m = lathe((x, y, z + sg * deep), [(r, 0)] + prof[1:], 'z', 24, None, 80); uv = (m[0][:, :2] - A([x, y])) / r; s.lamp(m, lens, uv); s.put('shell.trim', lathe((x, y, z + sg * deep), [(r + w, -sg * .03), (r + w, sg * .002), (r + w * .55, sg * .010), (r, sg * .004), (r - .003, -sg * .004)], 'z', 28), k, True)
    def lamp(s, m, lens, uv): col, g, kd = lens; P, N, T = m; s.bag.add('shell.light', P, N, T, (*hexc(col), 1), uv, (g, kd)); a, b, t = mirrored(P, N, T); s.bag.add('shell.light', a, b, t, (*hexc(col), 1), uv * A([-1, 1]), (g + .5 if g == 2 else g, kd))
    def boxlamp(s, c, size, lens, r=.008, R=None):
        m = rbox(c, size, r, R); uv = (m[0] - A(c)) / (A(size) / 2); a = int(np.argmin(size)); uv = uv[:, [0, 1]] if a == 2 else uv[:, [2, 1]] if a == 0 else uv[:, [0, 2]]; s.lamp(m, lens, uv)
    def handle(s, z, y, k=BLK, w=.13, style='bar', part='door.trim'):
        P, N = s.sh.at('side', z, y); x = P[0]
        if style == 'flap': s.put(part, rbox((x + .001, y, z), (.012, .042, w), .005), k, True, 'side'); s.put(part, rbox((x + .006, y - .004, z), (.008, .02, w * .8), .003), DARK, True, 'side')
        else: s.put(part, rbox((x + .022, y, z), (.014, .02, w), .006), k, True, 'side'); [s.put(part, rbox((x + .008, y, z + q * w * .4), (.03, .022, .022), .006), k, True, 'side') for q in (-1, 1)]
        s.put(part, cyl((x + .004, y - .035, z - w * .3), .009, .012, 'x', 10), CHR, True, 'side')
    def mirror(s, z, y, k=BLK, size=(.15, .095), style='box', out=.08):
        P, N = s.sh.at('side', z, y); x = P[0]; w, h = size; c = A([x + out + w / 2 - .03, y + h * .35, z + .02])
        if style == 'round': m = lathe(c, [(0, .03), (h * .35, .026), (h * .52, .008), (h * .55, -.01), (h * .5, -.014)], 'z', 20); s.put('door.trim', tube([(x - .01, y - .02, z), (x + out * .5, y + .01, z + .01), (c[0], c[1] - h * .4, z + .02)], .007), k, True, 'side')
        else: m = rbox(c, (w, h, .06), .022, rot(-6, 'y'), 2); s.put('door.trim', rbox((x + out * .35, y + h * .12, z + .01), (out + .03, h * .42, .05), .012), BLK if k == 'paint' else k, True, 'side')
        s.put('door.trim', m, k, True, 'side') if k != 'paint' else s.both('side', 'door.paint', *m, col=(1, 0, 0, 1)); gw, gh = (h * .5, h * .5) if style == 'round' else (w / 2 - .012, h / 2 - .012); zz = c[2] - (.031 if style != 'round' else .0125)
        if style == 'round': th = np.linspace(0, 2 * math.pi, 21)[:-1]; pts = np.stack([np.cos(th) * gw, np.sin(th) * gh], 1)
        else: pts = rpoly([(-gw, -gh), (gw, -gh), (gw, gh), (-gw, gh)], .014, 1)
        for sg, n in ((1, 'mirR'), (-1, 'mirL')): s.glassquad(n, A([c[0] * sg, c[1], zz]), pts, gw, gh)
        s.bag.pivot['mirR'] = (c[0], c[1], zz); s.bag.pivot['mirL'] = (-c[0], c[1], zz)
    def glassquad(s, n, c, pts, gw, gh):
        P = np.concatenate([[[0, 0]], pts]); k = len(pts); T = A([(0, 1 + i, 1 + (i + 1) % k) for i in range(k)]); X = np.concatenate([P + A(c)[:2], np.full((k + 1, 1), c[2])], 1); X, N, T = fixw(X, np.tile([0, 0, -1.], (k + 1, 1)), T); s.bag.add(n + '.mirror', X, N, T, uv=np.stack([.5 - P[:, 0] / gw / 2, .5 + P[:, 1] / gh / 2], 1))
    def wipers(s, xs=(-.42, .12), y=None, ln=.44, k=BLK, side=1):
        y = y or s.sp['belt'] - .005
        for i, x in enumerate(xs):
            P, N = s.sh.at('front', x, y); n = 'wiper%d' % i; p = P + N * .006; s.bag.pivot[n] = tuple(p); q = [s.sh.at('front', x + side * ln * t, y + .03 + .03 * t) for t in np.linspace(.05, 1, 7)]; s.bag.add(n + '.trim', *sweep([a + b * .010 for a, b in q], [b for _, b in q], [(-.006, -.004), (-.003, .006), (.003, .006), (.006, -.004)]), **k); s.bag.add(n + '.trim', *tube([p, p + N * .02, (q[3][0] + q[3][1] * .02)], .005, 6), **k); s.bag.add(n + '.trim', *cyl(p, .014, .02, 'y', 10, .003), **k)
    def plate(s, front, y, off=.0):
        P, N = s.sh.at('front' if front else 'back', 0, y); z = P[2] + (off + .008) * (1 if front else -1); n = 'plateF' if front else 'plateR'; s.bag.pivot[n] = (0, y, z); s.bag.add('shell.trim', *rbox((0, y, z), (.40, .13, .012), .004), **trim('e9eaec', .5)); s.bag.add('shell.trim', *rbox((0, y + .050, z + .0015 * (1 if front else -1)), (.394, .026, .012), .001), **trim('1b3fa0', .5))
        g = 1 if front else -1; s.bag.add('shell.trim', *text(carkit.PLATE, .084, (0, y - .045, z + .0088 * g), None if front else rot(180, 'y'), .0009, None), **trim('1a1b1e', .4))
        for x in (-.15, .15): s.bag.add('shell.trim', *cyl((x, y - .045, z + (.007 if front else -.007)), .006, .004, 'z', 8), **ALU)
    def badge(s, t, view, x, y, size, k=CHR, z=None, part='shell.trim', font=None):
        P, N = s.sh.at(view, x, y); R = None if view == 'front' else rot(180, 'y') if view == 'back' else rot(90, 'y'); pt = P + N * .003
        if N[1] > .25: R = (rot(math.degrees(math.asin(min(1, N[1]))) * (-1 if view == 'front' else 1), 'x') @ (R if R is not None else np.eye(3)))
        s.bag.add(part, *text(t, size, pt, R, .005, font), **k)
    def crest(s, y, r=.035, k=CHR, view='front', off=.004, z=None):
        P, N = s.sh.at(view, 0, y); g = 1 if view == 'front' else -1; z = P[2] if z is None else z; s.bag.add('shell.trim', *lathe((0, y, z + g * off), [(r, -g * .02), (r, g * .003), (r * .86, g * .006), (r * .8, g * .002)], 'z', 24), **k); h = [(r * .60 * math.cos(math.radians(60 * q + 30)), r * .60 * math.sin(math.radians(60 * q + 30))) for q in range(6)]  # a nut: the maker's sign of every car of this world
        s.bag.add('shell.trim', *extr([(a, b) for a, b in h], 'z', 0, g * .005), **k) if False else s.bag.add('shell.trim', *move(extr(h, 'z', 0, g * .006), (0, y, z + g * off - g * .002)), **k)
    def wells(s, wx=.30):
        for c in s.xz:
            R = s.sp['ar'] + .02; x1 = s.W - s.sp.get('wx1', .035 if s.Wi == s.W else .17); x0 = s.W - wx; y0 = s.wr; m = lathe((0, y0, c), [(R, x0), (R, x1)], 'x', 16, None, 40, -90, 90); m = (m[0], -m[1], m[2][:, ::-1]); s.put('shell.trim', m, UNDER, True); s.put('shell.trim', extr([(c + R * math.cos(t), y0 + R * math.sin(t)) for t in np.linspace(0, math.pi, 14)], 'x', x0 - .004, x0), UNDER, True)
    # ---- inside
    def seat(s, x, y, z, st, col, w=.47, bench=0):
        k = dict(CLOTH(col), uv2=(.8, 3)); k2 = dict(CLOTH(s.C.get('seat2', col)), uv2=(.8, 3)); W = bench or w; n = max(3, round(W / .13)); gr = lambda P, f, a: -a * np.exp(-((((P[:, 0] / W + .5) * f) % 1 - .5) / .09) ** 2) * (np.abs(P[:, 0]) < W * .44); hb = {'low': .50, 'head': .56, 'sport': .64}[st]; dv = 2 * n + 1
        cush = lambda P: gr(P, n, .007) * (P[:, 1] > .03) + .016 * (1 - (2 * P[:, 0] / W) ** 2) * (P[:, 1] > .03) + (.022 * (np.abs(P[:, 0]) > W * .36) * (P[:, 1] > .03) if st == 'sport' else 0)
        s.bag.add(s.sp_, *rbox((x, y + .045, z + .02), (W, .15, .50), .045, rot(-6, 'x'), 1, (dv, 1, 2), cush), **k); s.bag.add(s.sp_, *rbox((x, y + .06 + hb / 2, z - .285), (W * .97, hb, .125), .045, rot(-14, 'x'), 1, (dv, 2, 1), lambda P: gr(P, n, .007) * (P[:, 2] > .02) + (.03 * (np.abs(P[:, 0]) > W * .34) * (P[:, 2] > 0) if st == 'sport' else 0)), **k2)
        if st == 'head':
            for q in ([x] if not bench else [x - W * .27, x + W * .27]): s.bag.add(s.sp_, *rbox((q, y + .15 + hb, z - .385), (.25, .15, .085), .035, rot(-10, 'x'), 2), **k); [s.bag.add(s.sp_, *cyl((q + d, y + .06 + hb, z - .365), .006, .1, 'y', 6), **CHR) for d in (-.06, .06)] if not bench else 0
        if not bench: [s.bag.add(s.sp_, *rbox((x + d, y - .05, z + .02), (.03, .035, .46), .006), **DARK) for d in (-.15, .15)]; s.bag.add(s.sp_, *cyl((x + (.25 if x > 0 else -.25) * W / .5, y + .06, z - .22), .028, .02, 'x', 12, .004), **BLK); s.bag.add(s.sp_, *rbox((x - (.26 if x > 0 else -.26), y + .10, z - .2), (.025, .09, .03), .008), **trim('a01c1c', .4))
    def gauge(s, i, c, r, R, kind):
        """kind: speed, rpm, small. Needle objects needle<kind>."""
        F = trim('0c0c0e', .3); W = trim('f0efe6', .3, 0, 0, 4); O = trim('ff5a1e', .3, 0, 0, 4); s.bag.add('shell.trim', *lathe(c, [(0, 0), (r, 0), (r * 1.06, -.008), (r * 1.10, 0)], 'z', 28, R), **F); n = {'speed': 11, 'rpm': 9}.get(kind, 3); a0, a1 = (225, -45) if n > 3 else (150, 30); c = A(c)
        for j in range((n - 1) * 2 + 1 if n > 3 else 3):
            t = j / ((n - 1) * 2 if n > 3 else 2); a = math.radians(a0 + (a1 - a0) * t); big = j % 2 == 0; l = r * (.16 if big else .08); q = A([math.cos(a) * (r * .95 - l / 2), math.sin(a) * (r * .95 - l / 2), -.002]); s.bag.add('shell.trim', *move(rbox((0, 0, 0), (l, .0022, .001), .0002, rot(math.degrees(a), 'z')), c + R @ q, R), **(O if kind == 'rpm' and t > .8 else W))
            if big and n > 3: s.bag.add('shell.trim', *text(str(j * 10 if kind == 'speed' else j // 2), r * .2, c + R @ A([math.cos(a) * r * .66, math.sin(a) * r * .66, -.002]), R @ rot(180, 'y'), .001), **W)
        nm = 'needle' + kind; s.bag.pivot[nm] = tuple(c + R @ A([0, 0, -.005])); p = A(s.bag.pivot[nm]); s.bag.add(nm + '.trim', *move(rbox((0, r * .36, 0), (.0035, r * .95, .0015), .0005), p), **O); s.bag.add(nm + '.trim', *move(cyl((0, 0, -.001), r * .11, .006, 'z', 10), p), **BLK)
    def interior(s):
        c = s.C; sp = s.sp; sh = s.sh; van = sp.get('van'); p5 = sp['p5']; H = sp.get('hcab', sh.H); st = c.get('seat', 'head'); col = c.get('cloth', '3d3b40'); dc = PEB(c.get('dash', '232326')); dc2 = PEB(c.get('dash2', '2e2d31')); sill = .24 + sp.get('uy', 0); fl = sill + .06; top = float(sh.deck(p5)); w = s.Wi * .8; dz = p5 - (.32 if van else .16); dy = top - .07 + sp.get('ddy', 0); sy = .72 if van else H - 1.06; sz = p5 - (1.0 if van else c.get('sz', .98)); T = 'shell.trim'; add = lambda m, k: s.bag.add(T, *m, **k); s.dy = dy; s.dz = dz; z0, z1 = sp['cabz']; car = CLOTH(c.get('carpet', '2a2726')); fy = .62 if van else fl
        # floor, firewall, bulkhead, shelf
        wf = s.Wi - .055; add(rbox((0, fl, (z0 + z1) / 2), (wf * 2, .03, z0 - z1), .004), car); add(rbox((0, fl + .06, (z0 + z1) / 2 + .1), (.24, .14, z0 - z1 - .3), .05), car) if not van else 0
        if van: add(rbox((0, .60 - .15, z0 - .62), (wf * 2, .32, .75), .02), car); add(rbox((0, .55, z1 + .2), (wf * 2, .5, .4), .02), car)
        else: add(rbox((0, (fl + top) / 2, z0 - .01), (wf * 2, top - fl - .03, .02), .004), DARK); add(rbox((0, (fl + top) / 2 - .02, z1 + .01), (wf * 2 * sp.get('bw', 1), top - fl - .06, .02), .004), DARK)
        if sp.get('shelf'): a, b = sp['shelf']; add(rbox((0, top - .015, (a + b) / 2), (wf * 1.86, .025, a - b), .006), CLOTH(c.get('door', '54493f'))); [add(lathe((x, top, (a + b) / 2), [(.07, 0), (.075, .008), (.06, .012), (0, .008)], 'y', 18), BLK) for x in (-.42, .42)]
        # dashboard
        ds = c.get('style', '80'); wd = s.Wi * 2 - .16; e1 = lambda poly, a, b, k, bev=.012: add(extr([(dz + u, dy + v) for u, v in poly], 'x', a, b, bev, 35), k)
        def e(poly, a, b, k, bev=.012):
            # the instruments sit in a hollow of the dashboard: lower front edge between gx - hw and gx + hw
            if c.get('one'): e1(poly, a, b, k, bev); return
            i = max(j for j, q in enumerate(poly) if q[1] > .045 and q[0] > -.09); low = poly[:i + 1]; low[-1] = (-.052, low[-1][1]) if low[-1][0] < -.052 else low[-1]; rest = [q for q in poly[i + 1:] if q[1] < -.045] ; rest = rest or [(.17, -.05)]; fx = min(q[0] for q in poly); mid = low + [(-.052, -.040), (fx + .012, -.040)] + rest; e1(poly, a, gx - hw + .004, k, bev); e1(mid, gx - hw, gx + hw, k, .004); e1(poly, gx + hw - .004, b, k, bev)
        gx = -.36; hw = .235
        if ds == '70': e([(.17, .05), (-.02, .075), (-.10, .055), (-.115, .03), (-.10, .015), (.17, .0)], -wd / 2, wd / 2, dc); m = extr([(dz - .085, dy + (.02 if c.get('one') else -.045)), (dz - .07, dy - .13), (dz - .02, dy - .15), (dz + .1, dy + (.02 if c.get('one') else -.045))], 'x', -wd / 2, wd / 2, .006, 35); add(m, trim(c.get('metal', '2e2d31'), .75, .1) if c.get('metal') != 'paint' else dc2); (add(extr([(dz - .087, dy + .02), (dz - .083, dy - .046), (dz + .1, dy - .046), (dz + .1, dy + .02)], 'x', gx + hw, wd / 2, .004, 35), trim(c.get('metal', '2e2d31'), .75, .1) if c.get('metal') != 'paint' else dc2) if not c.get('one') else 0); [s.bag.add('shell.paint', *m, col=(1, 0, 0, 1)) if c.get('metal') == 'paint' else 0]
        elif ds == '90': e([(.17, .06), (.05, .085), (-.06, .075), (-.13, .03), (-.15, -.04), (-.12, -.13), (-.05, -.2), (.1, -.2)], -wd / 2, wd / 2, dc, .02)
        else: e([(.17, .055), (-.05, .065), (-.13, .045), (-.145, .02), (-.125, -.03), (-.10, -.09), (-.13, -.12), (-.12, -.17), (.05, -.19)], -wd / 2, wd / 2, dc)
        # cluster in front of the driver
        tilt = rot(-20, 'x'); gc = A([gx, dy + .065, dz - .10])
        if ds == '70' and c.get('one'): add(lathe(gc + A([0, 0, .0]), [(.0, .0), (.075, 0), (.082, -.012), (.09, 0), (.088, .06)], 'z', 28, tilt), CHR); s.gauge(0, gc + tilt @ A([0, 0, -.003]), .066, tilt, 'speed'); q = A([gx + .155, dy + .055, dz - .125]); add(rbox(q + A([0, -.012, .008]), (.115, .125, .012), .005, tilt), trim('0c0c0e', .4)); PN.drum(s.bag, add, q + tilt @ A([0, .030, -.001]), tilt); PN.lamp(add, 'left', q + tilt @ A([-.034, .030, -.001]), .009, tilt); PN.lamp(add, 'right', q + tilt @ A([.034, .030, -.001]), .009, tilt); PN.grid9(add, q + tilt @ A([0, -.004, -.001]), tilt, .031, .0255)
        else:
            hood = [(gx - hw, dy - .035), (gx - hw, dy + .095), (gx - hw + .03, dy + .13), (gx + hw - .03, dy + .13), (gx + hw, dy + .095), (gx + hw, dy - .035)]; add(extr(hood, 'z', dz - .06, dz + .05, .012), dc); add(sweep([(a, b, dz - .062) for a, b in hood], (0, 0, -1), [(-.012, -.03), (-.012, .03), (-.004, .04), (.006, .04), (.012, .03), (.012, -.03)], False), dc); add(rbox((gx, dy + .042, dz - .066), (hw * 2 - .03, .15, .012), .003), trim('0c0c0e', .4))
            R = rot(-4, 'x'); s.gauge(0, (gx - .110, dy + .048, dz - .076), .061, R, 'speed'); s.gauge(1, (gx + .110, dy + .048, dz - .076), .061, R, 'rpm'); cc = A([gx, dy + .088, dz - .0745]); PN.drum(s.bag, add, cc, R); PN.lamp(add, 'left', cc + A([-.034, 0, 0]), .009, R); PN.lamp(add, 'right', cc + A([.034, 0, 0]), .009, R); PN.grid9(add, (gx, dy + .054, dz - .0745), R, .030, .0255)
            s.gauge(2, (gx - .196, dy - .001, dz - .076), .020, R, 'temp'); s.gauge(3, (gx + .196, dy - .001, dz - .076), .020, R, 'fuel'); [add(text(t, .009, (gx + x, dy + .029, dz - .0745), R @ PN.BACK, .001), PN.LIT) for t, x in (('TEMP', -.196), ('GAS', .196))]
        # centre: vents, radio, heater, glovebox
        zc = dz - (.135 if ds != '70' else .085); cy = dy - .03; ra = rot(-8, 'x')
        for x in (.0, .125, -.66 * wd / 1.45, .62 * wd / 1.45) if ds != '70' else ():
            yy = dy + .012 if ds == '80' else dy - .02; add(rbox((x, yy, zc - .004), (.12, .05, .02), .006, ra), BLK); [add(rbox((x, yy - .014 + j * .009, zc - .015), (.11, .003, .012), .001, ra), GREY) for j in range(4)]
        PN.key(s.bag, add, (-.106 if ds != '70' else -.135, dy + (.030 if ds != '70' else -.05), zc - (.006 if ds != '70' else .002)), rot(-4, 'x'))
        ry = dy - (.075 if ds != '70' else .06); add(rbox((0, ry, zc + (.012 if ds == '80' else -.004)), (.19, .055, .03), .005), BLK); add(rbox((0, ry + .008, zc - (.004 if ds == '80' else .02)), (.10, .018, .004), .001), trim('203a30', .7, 0, 0, 4)); [add(cyl((x, ry, zc - (.008 if ds == '80' else .024)), .012, .02, 'z', 14, .003), CHR) for x in (-.078, .078)]; [add(rbox((-.04 + j * .02, ry - .015, zc - (.004 if ds == '80' else .02)), (.015, .008, .005), .0015), GREY) for j in range(5)]
        if ds != '70': add(rbox((0, ry - .07, zc + .012), (.19, .055, .03), .005), dc2); [add(cyl((x, ry - .07, zc - .008), .014, .016, 'z', 14, .003), BLK) for x in (-.055, 0, .055)]
        add(rbox((.38, dy - .085, zc + (.015 if ds == '80' else 0)), (.34, .10, .02), .008), dc2); add(rbox((.38, dy - .055, zc + (.003 if ds == '80' else -.012)), (.05, .012, .008), .002), CHR if ds == '70' else BLK)
        s.bag.add(T, *ball((.30, dy + .085, dz + .02), (.045, .035, .04), 12), **trim('ff7fb5', .5)); s.bag.add(T, *ball((.30, dy + .115, dz + .015), (.036, .034, .036), 12), **trim('ffd9c4', .4)); s.bag.add(T, *ball((.30, dy + .124, dz + .02), (.042, .03, .042), 12), **trim('7a4a8f', .4))   # little dashboard doll
        # steering wheel (own object, local axis z towards the front)
        sw = A([gx, dy + (.02 if not van else .05), dz - (.29 if not van else .22)]); s.bag.pivot['steer'] = tuple(sw); r = c.get('swr', .185); sc = BLK if ds != '70' else trim(c.get('wheelcol', '1b1b1e'), .55); W = lambda m, k: s.bag.add('steer.trim', *move(m, sw), **k); W(lathe((0, 0, 0), [(r + .013 * math.cos(t), .013 * math.sin(t)) for t in np.linspace(math.pi, -math.pi, 9)], 'z', 36, None, 180), sc); sk = c.get('spokes', 2)
        for a in {2: (8, 172), 3: (0, 180, 270), 4: (15, 165, 235, 305)}[sk]: d = rot(a, 'z'); W(move(rbox((r * .52, 0, .012), (r * .98, .035, .012), .005, rot(4, 'y')), (0, 0, 0), d), ALU if c.get('swalu') else sc)
        W(rbox((0, 0, .008), (.13 if sk != 3 else .09, .075 if sk != 3 else .09, .035), .015, None, 2), sc if sk != 3 else BLK); W(lathe((0, 0, -.011), [(.017, .004), (.018, -.0005), (.021, -.0005), (.022, .006)], 'z', 20), CHR); W(extr([(.0125 * math.sin(t) ** 3, .0125 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 16 + .001) for t in np.linspace(3.1, -3.1, 19)], 'z', -.0125, -.006), CHR); R = rot(48 if van else 22, 'x'); add(cyl(sw + R @ A([0, 0, .10]), .025, .19, 'z', 14, 0, R), BLK); add(cyl(sw + R @ A([0, 0, .06]), .034, .06, 'z', 14, .005, R), BLK); [add(tube([sw + R @ A([q * .03, 0, .06]), sw + R @ A([q * .12, .012, .05]), sw + R @ A([q * .16, .015, .04])], .006, 6), BLK) for q in (-1, 1)]
        # lever, handbrake, pedals
        lz = dz - (.42 if not van else .30); ly = fy + .10; s.bag.pivot['lever'] = (0, ly, lz); add(lathe((0, ly - .01, lz), [(.07, 0), (.045, .03), (.02, .07), (0, .07)], 'y', 16), RUB); s.bag.add('lever.trim', *tube([(0, ly, lz), (0, ly + .12, lz - .01), (0, ly + .23, lz - .05)], .007, 8), **CHR); PN.knob(s.bag, A([0, ly + .25, lz - .055]), c.get('knob', '1b1b1e'), c.get('six')); PN.handbrake(s.bag, add, (0, fy + .135, lz - .42) if not van else (-.085, fy + .11, lz - .16))
        for i, x in enumerate((-.50, -.38, -.25)): add(rbox((x, fy + .13, z0 - (.08 if not van else .02)), (.06, .07 if i < 2 else .13, .012), .003, rot(-35, 'x')), RUB); add(tube([(x, fy + .13, z0 - .07), (x, fy + .28, z0 - .03)], .006, 6), STEEL)
        # seats
        s.sp_ = 'seats.trim'; [s.seat(x, sy, sz, st, col) for x in (-.36, .36)]; s.sp_ = 'bench.trim'
        for zz in sp.get('bench', []): s.seat(0, sy + .02, zz, sp.get('benchst') or (st if st != 'sport' else 'low'), col, .47, w * 1.62)
        # belts, door furniture
        for q in (-1, 1): add(sweep([(q * (s.Wi - .10), H - .30, sz - .30), (q * (s.Wi - .13), sy + .35, sz - .36), (q * (s.Wi - .12), sy - .05, sz - .28)], (-q, 0, 0), [(-.022, 0), (-.022, .003), (.022, .003), (.022, 0)]), trim('19191b', .2)) if H > 1.25 else 0
        zd = sz + .32; X = s.sh.at('side', zd, .62 if not van else .9)[0][0] - .03; yb = sp['belt']; D = lambda m, k: s.put('door.trim', m, k, True, 'side'); D(rbox((X - .035, yb - .24, zd - .02), (.06, .045, .36), .015), dc); D(rbox((X - .012, yb - .11, zd + .16), (.02, .03, .10), .006), CHR if ds == '70' else BLK); D(cyl((X - .02, yb - .30, zd + .22), .018, .03, 'x', 12, .003), BLK); D(rbox((X - .045, yb - .33, zd + .24), (.012, .09, .016), .005, rot(40, 'x')), CHR if ds == '70' else BLK); D(rbox((X - .03, yb - .52, zd - .05), (.05, .14, .5), .015), dc2)
        # inside mirror and visors
        P, N = s.sh.at('front', 0, sp.get('wstop', H - .10) - .045); m = P - N * .06 + A([0, -.012, -.03]); s.bag.pivot['mirIn'] = tuple(m); m = m + A([-.02, -.012, 0]); s.bag.pivot['mirIn'] = tuple(m); g = rpoly([(-.145, -.036), (.145, -.036), (.145, .036), (-.145, .036)], .014, 1); add(rbox(m + A([0, 0, .013]), (.312, .092, .022), .012, None, 2), BLK); add(tube([m + A([0, .0, .02]), m + A([0, .03, .035]), P - N * .02], .007, 6), BLK); s.glassquad('mirIn', m, g, .145, .036)
        for q in (-1, 1): P, N = s.sh.at('front', q * .33, sp.get('wstop', H - .10) - .01); add(rbox(P - N * .03 + A([0, .030, -.055]), (.34, .010, .075), .004, rot(12, 'x')), PEB('b9ad99', .1)) if not sp.get('open') else 0
    def under(s):
        f = 'shell.trim'; add = lambda m, k=UNDER: s.bag.add(f, *m, **k); z0, z1 = s.sp['cabz']; W = s.Wi; rear = s.sp.get('rear'); L = s.Lh; zr = z0; z0 = min(z0, L - .55) if s.sp.get('van') else z0
        u = s.sp.get('uy', 0); z1 = max(z1, -L + .5) if s.sp.get('van') else z1; s.wells(); add(rbox((0, .235 + u, (z0 + z1) / 2), (W * 2 - .16, .05, z0 - z1), .01))
        for x in (-.36, .36): add(rbox((x, .20 + u, (z0 + z1) / 2), (.07, .05, z0 - z1 - .1), .01))
        a, b = z0, min(L - .07, float(s.sh.nose(.33)) - s.sh.bowF * .3 - .05)
        if not rear:
            for x in (-.42, .42): add(rbox((x, .34 + u, (a + b) / 2), (.065, .09, b - a), .012)); add(cyl((x * 1.12, .60, s.xz[0]), .085, .26, 'y', 18, .01)); add(cyl((x * 1.12, .735, s.xz[0]), .05, .02, 'y', 14, .004), BLK)
            add(rbox((0, .36 + u, b - .09), (1.0, .07, .06), .012)); add(rbox((0, min(.715 + u, float(s.sh.deck(L - .22)) - .075), L - .22), (1.0, .035, .05), .008))
        elif not s.sp.get('van'): add(rbox((0, .36, (a + b) / 2 - .10), (W * 1.2, .03, b - a - .2), .01)); add(ball((0, .44, (a + b) / 2 - .06), (.62, .22, .62), 20))
        c, d = z1, -L + .06
        if not rear and not s.sp.get('nofloor'): add(rbox((0, .43 + u, (c + d) / 2 + .08), (W * 1.45, .03, c - d - .22), .01), CLOTH('2a2726'))
        elif rear: [add(rbox((x, .36, (c + d) / 2 + .1), (.06, .08, max(.1, c - d - .2)), .01)) for x in (-.5, .5)]
    # ---- wheels: axis x, outside +x
    def wheel(s, style='steel', w=.165, col='c4c7cb', rr=.62, part='wheel', n=None, cap=CHR):
        r = s.wr; T = part + '.trim'; add = lambda m, k: s.bag.add(T, *m, **k); L = s.lod; sd = 40 if not L else 16; h = w / 2; ty = trim('1a1a1c', .22, 0, .25)
        if L: add(lathe((0, 0, 0), [(r * rr, -h * .9), (r * .95, -h), (r, -h * .6), (r, h * .6), (r * .95, h), (r * rr, h * .9)], 'x', sd), ty); add(lathe((0, 0, 0), [(0, h * .55), (r * rr, h * .75)], 'x', sd), trim(col, .6, .6)); add(lathe((0, 0, 0), [(r * rr, -h * .8), (0, -h * .6)], 'x', sd), DARK); return
        g = .006; add(lathe((0, 0, 0), [(r * rr, -h * .80), (r * rr + .012, -h * .94), (r * .82, -h), (r * .93, -h * .95), (r * .975, -h * .82), (r * .995, -h * .66), (r, -h * .5), (r, -h * .45), (r - g, -h * .43), (r - g, -h * .37), (r, -h * .35), (r + .001, -h * .06), (r - g, -h * .04), (r - g, h * .04), (r + .001, h * .06), (r, h * .35), (r - g, h * .37), (r - g, h * .43), (r, h * .45), (r, h * .5), (r * .995, h * .66), (r * .975, h * .82), (r * .93, h * .95), (r * .82, h), (r * rr + .012, h * .94), (r * rr, h * .80)], 'x', 32, None, 32), ty)
        for i in range(26):
            for q in (-1, 1): add(move(extr([(q * h * .47, -.0075), (q * h * .70, -.010), (q * h * .70, .003), (q * h * .47, .0070)][::q], 'y', r - .012, r + .0002), (0, 0, 0), rot((i + q * .25) * 360 / 26, 'x')), ty)
        R = r * rr; rim = trim(col, .72, .85) if style not in ('steel', 'fusca') else trim(col, .6, .35); add(lathe((0, 0, 0), [(R - .012, -h * .80), (R + .004, -h * .86), (R + .006, -h * .78), (R - .02, -h * .6), (R - .035, 0), (R - .02, h * .55), (R + .004, h * .78), (R + .008, h * .86), (R - .004, h * .90), (R - .012, h * .80), (R - .028, h * .55), (R - .045, h * .2)], 'x', 32, None, 50), rim); add(lathe((0, 0, 0), [(R - .04, -h * .1), (0, -h * .1)], 'x', 24), DARK); f = h * .62; hub = .045
        if style == 'none': return
        if style in ('steel', 'fusca'):
            add(lathe((0, 0, 0), [(0, f * .9), (hub * 1.7, f * .95), (R * .62, f * 1.12), (R * .80, f * .75), (R - .03, f * .55), (R - .03, f * .4)], 'x', 32, None, 60), rim)
            for i in range(n or 12): a = i * 360 / (n or 12); add(move(rbox((f * .80, R * .80, 0), (.006, R * .13, R * .16), .002), (0, 0, 0), rot(a, 'x')), DARK)
            if style == 'fusca': add(lathe((0, 0, 0), [(R * .60, f * 1.05), (R * .56, f * 1.30), (R * .35, f * 1.62), (R * .15, f * 1.75), (0, f * 1.78)], 'x', 32, None, 60), cap)
            else: add(lathe((0, 0, 0), [(R * .30, f * .9), (R * .27, f * 1.35), (R * .18, f * 1.5), (0, f * 1.52)], 'x', 24, None, 60), cap if cap else BLK)
        else:
            if style in WHEELS: WHEELS[style](s, add, R, f, h, rim, cap)
            sp = 0 if style in WHEELS else {'five': 5, 'multi': 10, 'mesh': 14, 'three': 3, 'eight': 8, 'orig': 4}.get(style, 5)
            if sp: add(lathe((0, 0, 0), [(R * .25, f * .4), (R * .25, f * 1.02), (R * .20, f * 1.12), (0, f * 1.12)], 'x', 24, None, 40), rim); add(lathe((0, 0, 0), [(R * .13, f * 1.1), (R * .12, f * 1.22), (0, f * 1.24)], 'x', 20), cap or BLK); wd = {5: .30, 10: .11, 14: .07, 3: .5, 8: .16, 4: .42}.get(sp, .1) * R
            for i in range(sp):
                a = i * 360 / sp
                for tw in ((-14, 14) if sp == 14 else (0,)): add(move(extr([(R * .16, -wd * .5), (R * .97, -wd * (.42 if sp != 5 else .62)), (R * .97, wd * (.42 if sp != 5 else .62)), (R * .16, wd * .5)], 'x', f * .55, f * (1.0 if sp != 14 else .95), .006), (0, 0, 0), rot(a + tw, 'x')), rim)
        for i in range(0 if style in WHEELS else 5 if style in ('five', 'multi') else 4): a = 2 * math.pi * i / (5 if style in ('five', 'multi') else 4) + .3; add(cyl((f * 1.08, math.cos(a) * R * .36, math.sin(a) * R * .36), .0095, .02, 'x', 6), CHR)
        add(cyl((h * .72, R - .03, 0), .003, .03, 'x', 6), BLK)
# ---- wheels of the sports cars: spoke = (angle, half width inside, half width outside, sideways shift outside)
def spokes(add, R, f, rim, L, r0=.16, r1=.98, d0=.55, d1=1.04, bev=.005):
    for a, w0, w1, sh in L: add(move(extr([(R * r0, -R * w0), (R * r1, R * (sh - w1)), (R * r1, R * (sh + w1)), (R * r0, R * w0)], 'x', f * d0, f * d1, bev), (0, 0, 0), rot(a, 'x')), rim)
def hub(add, R, f, rim, cap, r=.24, n=5, rb=.17, face=1.08):
    add(lathe((0, 0, 0), [(R * r, f * .4), (R * r, f * (face - .06)), (R * (r - .03), f * face), (0, f * face)], 'x', 28, None, 40), rim); add(lathe((0, 0, 0), [(R * .10, f * (face - .02)), (R * .09, f * (face + .10)), (0, f * (face + .12))], 'x', 20), cap or BLK)
    for i in range(n): a = 2 * math.pi * i / n + .3; add(cyl((f * face, math.cos(a) * R * rb, math.sin(a) * R * rb), .0075, .016, 'x', 6), CHR)
def w_dbl(s, add, R, f, h, rim, cap): spokes(add, R, f, rim, [(i * 72 + q * 10, .060, .062, q * -.015) for i in range(5) for q in (-1, 1)]); hub(add, R, f, rim, cap)
def w_seven(s, add, R, f, h, rim, cap): spokes(add, R, f, rim, [(i * 360 / 7 + q * 7, .038, .040, 0) for i in range(7) for q in (-1, 1)], .16, .985, .62, .96, .004); hub(add, R, f, rim, cap, .22)
def w_six(s, add, R, f, h, rim, cap): spokes(add, R, f, rim, [(i * 60, .13, .095, 0) for i in range(6)], .16, .97, .30, .98, .007); hub(add, R, f, rim, cap, .23, 5); add(lathe((0, 0, 0), [(R * .86, f * .7), (R * .90, f * 1.02), (R * .97, f * 1.10), (R * .99, f * .8)], 'x', 40), rim)
def w_gt3(s, add, R, f, h, rim, cap): spokes(add, R, f, rim, [(i * 72 + q * 7, .045, .040, q * .085) for i in range(5) for q in (-1, 1)], .14, .985, .55, 1.0, .005); hub(add, R, f, rim, trim('d02020', .6, .3), .21, 0, .1, 1.02); add(lathe((0, 0, 0), [(R * .13, f * .95), (R * .13, f * 1.14), (R * .09, f * 1.18), (0, f * 1.18)], 'x', 6), trim('d02020', .6, .4))
def w_magnum(s, add, R, f, h, rim, cap):
    add(lathe((0, 0, 0), [(R * .20, f * .55), (R * .90, f * .55)], 'x', 30), BLK); spokes(add, R, f, CHR, [(i * 72, .20, .125, 0) for i in range(5)], .10, .90, .5, 1.05, .012); add(lathe((0, 0, 0), [(R * .84, f * .5), (R * .86, f * 1.0), (R * .97, f * 1.15), (R, f * .9)], 'x', 40), CHR); hub(add, R, f, CHR, CHR, .27, 5, .18, 1.12); add(lathe((0, 0, 0), [(R * .15, f * 1.1), (R * .15, f * 1.45), (R * .10, f * 1.55), (0, f * 1.55)], 'x', 24), CHR)
def w_wire(s, add, R, f, h, rim, cap):
    for i in range(24):
        for q, z0, z1 in ((-1, 1.35, .75), (1, 1.05, 1.0), (1, .35, .55)): a = math.radians(i * 15 + (7 if z0 < 1 else 0)); b = a + q * .42; add(tube([(f * z0, R * .15 * math.cos(b), R * .15 * math.sin(b)), (f * z1, R * .95 * math.cos(a), R * .95 * math.sin(a))], .0021, 4, k=1, caps=False), CHR)
    add(lathe((0, 0, 0), [(R * .17, -f * .1), (R * .17, f * 1.4), (R * .13, f * 1.5), (0, f * 1.52)], 'x', 24), CHR); [add(move(rbox((f * 1.52, R * .15, 0), (.016, R * .22, .030), .005), (0, 0, 0), rot(q, 'x')), CHR) for q in (30, 150, 270)]
def w_fuchs(s, add, R, f, h, rim, cap):
    add(lathe((0, 0, 0), [(R * .12, f * .60), (R * .95, f * .50)], 'x', 30), BLK)
    for i in range(5): add(move(extr(rpoly([(R * .16, -R * .10), (R * .42, -R * .20), (R * .72, -R * .16), (R * .97, -R * .30), (R * .97, R * .30), (R * .72, R * .16), (R * .42, R * .20), (R * .16, R * .10)], .008, .03), 'x', f * .55, f * .98, .007), (0, 0, 0), rot(i * 72, 'x')), rim); add(move(rbox((f * .985, R * .52, 0), (.003, R * .30, R * .12), .001), (0, 0, 0), rot(i * 72, 'x')), BLK)
    hub(add, R, f, BLK, CHR, .20, 5, .15, .98)
WHEELS = dict(dbl=w_dbl, seven=w_seven, six=w_six, gt3=w_gt3, magnum=w_magnum, wire=w_wire, fuchs=w_fuchs)
def wall(xs, zs, y0, y1): n = len(xs); P = np.concatenate([np.stack([xs, np.full(n, y0), zs], 1), np.stack([xs, np.full(n, y1), zs], 1)]); return P, np.tile([0, 0, 1.], (2 * n, 1)), grid(2, n)
def trimset(sp): return {}
# ---------- standard openings from the cabin shape
def cabin_panels(sh, belt, top, doors, sill=.265, pA=.055, pB=.048, pC=.07, q=None, qr=.03, doorfront=None, wsb=None, wst=None, rgb=None, rgt=None, wsx=.075, rgx=.10, frame=.034, lean=0, topd=None, glassq=True, rA=.02, tail=None):
    """doors: z of front shut line at the sill, B line, (C line). q: (z bottom, z top) of the rearmost side window end (None = follows the rear glass)."""
    c = sh.cab; W = sh.W; e = lambda y: (c['x'](A(y, float)) / W) ** 2; zA = lambda y: float(c['zf'](A(y, float)) - c['bowF'] * e(y)) - pA; zC = lambda y: float(c['zr'](A(y, float)) + c['bowR'] * e(y)) + pC; out = []; td = topd or top + frame; R = lambda p, r=.02: rpoly(p, r, .05); ys = lambda a, b, n=4: [a + (b - a) * i / n for i in range(n + 1)]
    z0 = doors[0]; zb = doors[1]; dfb = doorfront if doorfront is not None else z0 + .04; edge = min(dfb, zA(belt) + .035)
    out.append(Panel('gdoor', 'side', R([(z, y) for y, z in [(y, zA(y)) for y in ys(belt, top)]] + [(zb + pB - lean, top), (zb + pB, belt)], rA), 'glass', 'door'))
    d1 = Panel('door', 'side', R([(z0, sill), (edge, belt - .03)] + [(zA(y) + .036, y) for y in ys(belt, td)] + [(zb - lean, td), (zb, belt), (zb, sill)], .025)); last = zb; ds = [d1]
    qb, qt = q or (zC(belt), zC(top)); qb = max(qb, zC(belt) + .01); qt = max(qt, zC(top) + .015)
    if len(doors) > 2:
        zc = doors[2]; rb = min(zc + pB, qb if len(doors) == 3 and not glassq else 9); out.append(Panel('gdoor2', 'side', R([(zb - pB, belt), (zb - pB - lean, top), (max(zc + pB, zC(top)), top), (max(zc + pB, zC(belt)) if True else 0, belt)], .02), 'glass', 'doorr')); ds.append(Panel('doorr', 'side', R([(zb - .006, sill), (zb - .006, belt), (zb - .006 - lean, td), (max(zc, zC(td) - .036), td), (max(zc, zC(belt) - .036), belt), (zc, belt - .1)] + (tail or [(zc, sill)]), .025))); last = zc
    if glassq and qb < last - pB - .08: out.append(Panel('gq', 'side', R([(last - pB, belt), (last - pB - (lean if len(doors) < 3 else 0), top), (min(qt, last - pB - .03), top), (qb, belt)], qr), 'glass', 'shell'))
    xb = lambda y, m: float(c['x'](A(y, float))) - m; a = wsb or belt - .02; b = wst or top + .02; out.append(Panel('ws', 'front', R([(-xb(a, wsx), a), (xb(a, wsx), a), (xb(b, wsx * .85), b), (-xb(b, wsx * .85), b)], .035), 'glass', 'shell')); a = rgb or belt + .02; b = rgt or top; g = Panel('rg', 'back', R([(-xb(a, rgx), a), (xb(a, rgx), a), (xb(b, rgx * .8), b), (-xb(b, rgx * .8), b)], .05), 'glass', 'shell'); out.append(g); return out, ds
def arches(wb, wr, r, r2=None, dz=(0, 0), flat=0): return [Panel('af', 'side', circ(wb / 2 + dz[0], wr, r, 44), 'hole'), Panel('ar', 'side', circ(-wb / 2 + dz[1], wr, r2 or r, 44), 'hole')]
def rect(x0, x1, y0, y1, r=.012): return rpoly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], r, .05)
def arch(wb, wr, R, a=.013, w=.035, dz=(0, 0)): return lambda x, y, z: a * sum(bump(np.maximum(np.hypot(z - c, y - wr) - R, 0), w) for c in (wb / 2 + dz[0], -wb / 2 + dz[1]))
def lidpoly(sh, z0, x0, x1, inset=.045, front=True, r=.03, n=7, z1=None):
    """Top-view outline of a bonnet (or boot lid): straight at z0, the outer edge follows the curved nose or tail."""
    g = 1 if front else -1; end, bow = (sh.nose, sh.bowF) if front else (sh.tail, sh.bowR); ye = float(sh.deck(g * sh.L / 2)); e = z1 or float(end(ye)); f = [(g * (e - bow * (x / sh.W) ** 2 - inset), x) for x in np.linspace(-x1, x1, n)]; return rpoly([(z0, -x0)] + f + [(z0, x0)], r)
def belt(s, za, zb, k=RUB, w=.02, h=.009, part='shell.trim'):
    """Weather strip where the side glass meets the body, between z=za and zb (za > zb)."""
    c = s.sh.cab; z = np.linspace(za, zb, 14); x = s.W * .9 * np.ones(14)
    for _ in range(8): y = s.sh.deck(z) + s.sh.crown * (1 - (x / s.W) ** 2); x = c['x'](y) - c['plan'](z)
    s.put(part, sweep(np.stack([x + .004, y + .004, z], 1), nrm(A([1., 1., 0])), [(-w / 2, -.006), (-w / 2, h * .3), (-w / 4, h), (w / 4, h), (w / 2, h * .3), (w / 2, -.006)]), k, True, 'side')
