"""Motorcycles. Parts: shell (frame, seat, tail), steer (fork, bars, lamp, front fender; turns about the head), tank (picture of the fuel tank slot), wheel (front), wheelR."""
from cardetail import *
SPONGE = trim('19191b', .18, 0, .5); FRM = trim('17181b', .55, .2)
def loft(sec, sides=22, m=14, k=(1, 1, 1)):
    """Closed body through sections (z, y centre, half width, half height, squareness 2=round 4=boxy)."""
    s = sorted(sec); c = [Cur(*[(q[0], q[i]) for q in s]) for i in range(1, 5)]; zs = np.concatenate([[s[0][0]], s[0][0] + (s[-1][0] - s[0][0]) * (.5 - .5 * np.cos(np.linspace(.12, math.pi - .12, m))), [s[-1][0]]]); P = []; th = np.linspace(0, 2 * math.pi, sides, endpoint=False)
    for i, z in enumerate(zs): y, w, h, e = (float(f(z)) for f in c); f = .02 if i in (0, len(zs) - 1) else 1; P += [(w * f * abs(math.cos(t)) ** (2 / e) * np.sign(math.cos(t)), y + h * f * abs(math.sin(t)) ** (2 / e) * np.sign(math.sin(t)), z) for t in th]
    P = A(P); T = grid(len(zs), sides, False, True); g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); mid = P[T].mean(1); ctr = np.stack([0 * mid[:, 0], c[0](mid[:, 2]), mid[:, 2]], 1); fl = ((mid - ctr) * g).sum(1) < 0; T[fl] = T[fl][:, ::-1]; return P, smoothn(P, T), T
class Bike:
    panels = ()
    def __init__(s, p, lod): s.p = p; s.lod = lod; s.bag = Bag(); s.xz = [p['wb'] / 2, -p['wb'] / 2]; s.build()
    def t(s, m, k=FRM, part='shell'): s.bag.add(part + '.trim', *m, **k)
    def pa(s, m, tone=0, part='shell'): s.bag.add(part + '.paint', *m, col=(1, tone, 0, 1))
    def lamp(s, c, r, lens, part='shell', front=True, dome=.02):
        sg = 1 if front else -1; m = lathe(c, [(r, 0), (r * .8, sg * dome * .5), (r * .4, sg * dome * .9), (0, sg * dome)], 'z', 20, None, 80); uv = (m[0][:, :2] - A(c)[:2]) / r; col, g, kd = lens; s.bag.add(part + '.light', *m, (*hexc(col), 1), uv, (g, kd))
    def wheel(s, name, r, w, style, knob=0, disc=0):
        h = w / 2; rr = r - (.062 if w < .11 else .085); T = lambda m, k: s.bag.add(name + '.trim', *m, **k); ty = trim('18181a', .2, 0, .3); sd = 32 if not s.lod else 14; T(lathe((0, 0, 0), [(rr, -h * .55), (rr + .02, -h * .95), (r - .028, -h), (r - .010, -h * .62), (r, 0), (r - .010, h * .62), (r - .028, h), (rr + .02, h * .95), (rr, h * .55)], 'x', sd, None, 50), ty)
        if knob and not s.lod: [T(move(rbox((x * h * .5, r - .006, 0), (h * .55, .022, .028), .003), (0, 0, 0), rot(a * 360 / 26 + (6.9 if x else 0), 'x')), ty) for a in range(26) for x in ((-1, 1) if a % 2 else (0,))]
        T(lathe((0, 0, 0), [(rr - .012, -h * .5), (rr + .004, -h * .62), (rr + .004, h * .62), (rr - .012, h * .5), (rr - .02, 0), (rr - .012, -h * .5)], 'x', sd, None, 40), CHR if style == 'spoke' else trim('c9ccd0', .7, .8) if style != 'gold' else trim('c8a040', .7, .8)); T(cyl((0, 0, 0), .035, w * 1.05, 'x', 14, .004), ALU)
        if s.lod: return
        if style == 'spoke':
            for i in range(28): a = i * 360 / 28; sg = 1 if i % 2 else -1; T(tube([A([sg * .028, 0, 0]) + rot(a, 'x') @ A([0, .03, 0]), rot(a + (9 if i % 4 < 2 else -9), 'x') @ A([0, rr - .01, 0])], .0017, 4, k=1), CHR)
        else:
            n = 5 if style == 'star' else 3 if style == 'gold' else 5
            for i in range(n):
                for d in ((-9, 9) if style == 'star' else (0,)): T(move(rbox((0, (rr + .03) / 2, 0), (w * .34, rr - .03, .032 if style == 'star' else .06), .008), (0, 0, 0), rot(i * 360 / n + d, 'x')), trim('c9ccd0', .7, .8) if style != 'gold' else trim('c8a040', .7, .8))
    def build(s):
        p = s.p; wr = p['wr']; hf = p['wb'] / 2; tr = p.get('tr', wr); hy, hz = p['bar'][0] - .09, p['bar'][1] + .05; hub = A([0, wr, hf]); head = A([0, hy, hz]); s.bag.pivot['steer'] = tuple(head); s.bag.pivot['tank'] = tuple(A([0, *p['tankc']])); ln = hub - head; S = 'steer'; w = p.get('fw', .085); k = p.get('metal', ALU); add = lambda m, q=BLK: s.t(m, q, S)
        u = nrm(ln); hyb = lambda t: head + ln * t
        for x in (-w, w):
            o = A([x, 0, 0]); add(tube([o + hyb(-.04), o + hyb(.55)], .017 + p.get('thick', 0), 10, k=1), CHR); add(tube([o + hyb(.50), o + hyb(1.0)], .024 + p.get('thick', 0), 10, k=1), k)
            if p.get('gaiter'): add(tube([o + hyb(.14 + .03 * i) for i in range(12)], .028, 8, k=1), RUB)
        add(cyl(hub, .010, w * 2 + .05, 'x', 10), CHR); [add(rbox(hyb(q), (w * 2 + .055, .03, .055), .010, rot(p['rake'], 'x')), BLK) for q in (.0, .16)]
        by, bz = p['bar']; bw = p.get('bw', .36); rise = p.get('rise', .05)
        if p.get('clip'): bars = [[(x * w, hy - .01, hz - .01), (x * (w + .05), hy - .015, hz - .02), (x * bw, hy - .05, hz - .13)] for x in (-1, 1)]
        else: bars = [[(-bw, by, bz - .10), (-bw * .72, by + rise * .5, bz - .05), (-.09, by - rise, bz + .03), (.09, by - rise, bz + .03), (bw * .72, by + rise * .5, bz - .05), (bw, by, bz - .10)]]
        for b in bars: add(tube(b, .011, 8), CHR if not p.get('clip') else BLK)
        for x in (-1, 1):
            e = A([x * bw, (by if not p.get('clip') else hy - .05), (bz - .10) if not p.get('clip') else hz - .13]); d = nrm(e - A(bars[-1][-2] if x > 0 else bars[0][1])); add(tube([e - d * .12, e + d * .005], .017, 10, k=1), RUB); add(tube([e - d * .13 + A([0, 0, .04]), e + A([0, -.004, .055])], .005, 6, k=1), ALU); add(rbox(e - d * .15, (.045, .04, .04), .008), BLK)
            if p.get('mirror', 1): mc = e + A([x * .02, .15, .05]) if not p.get('clip') else A([x * .30, hy + .10, hz + .10]); add(tube([e - d * .15, mc + A([-x * .03, -.03, 0])], .005, 6, k=1), CHR if not p.get('clip') else BLK); add(lathe(mc, [(0, .024), (.036, .018), (.052, .002), (.05, -.008)], 'z', 16), CHR if not p.get('clip') else BLK); n = 'mirR' if x > 0 else 'mirL'; th = np.linspace(0, 6.283, 17)[:-1]; Auto.glassquad(s, n, mc + A([0, 0, -.007]), np.stack([np.cos(th), np.sin(th)], 1) * .047, .047, .047); s.bag.pivot[n] = tuple(mc)
            io = A([x * (w + .11), p['lamp'][0] - .01, p['lamp'][1] - .10]) if not p.get('fair') else None
            if io is not None: add(tube([io * A([.5, 1, 1]), io], .007, 6, k=1), BLK); m = ball(io + A([x * .02, 0, .01]), (.055, .055, .07), 12); s.bag.add(S + '.light', *m, (*hexc('ff8a1a'), 1), (m[0][:, :2] - io[:2]) / .03, (2 if x > 0 else 2.5, 3))
        ly, lz, lr = p['lamp']
        if not p.get('fair'): s.t(lathe((0, ly, lz), [(0, -.13), (lr * .6, -.115), (lr * .95, -.06), (lr * 1.02, 0), (lr * .93, .004)], 'z', 24), CHR if p.get('chromelamp') else BLK, S) if p['lampk'] == 0 else s.pa(rbox((0, ly, lz - .05), (lr * 2.4, lr * 2.2, .11), .03, None, 2), p.get('ltone', 0), S); s.lamp((0, ly, lz + (.006 if p['lampk'] else 0)), lr * (.96 if not p['lampk'] else .85), ('e8ecef', 1, 0), S)
        # clocks
        R = rot(40, 'x'); gc = A([0, hy + p.get('gup', .10) - .01, hz + .02]); add(rbox(gc + R @ A([0, .018, .022]), (.19, .128, .04), .014, R), BLK); dc = gc + R @ A([0, .057, -.001]); PN.drum(s.bag, add, dc, R, .022, .022); [PN.lamp(add, q, dc + R @ A([x, 0, 0]), .0085, R) for q, x in (('left', -.080), ('oil', -.056), ('battery', -.032), ('fuel', .032), ('lights', .056), ('right', .080))]
        for x, kd in ((-.045, 'speed'), (.045, 'rpm')): Auto.gauge(s, 0, gc + R @ A([x, 0, -.001]), .036, R, kd)
        for q in ('needlespeed', 'needlerpm'):
            c = s.bag.pivot[q]
        s.bag.d[S + '.trim'] = s.bag.d.get(S + '.trim', []) + s.bag.d.pop('shell.trim', [])
        # front fender
        fr = wr + p.get('fgap', .035); a0, a1 = p.get('fend', (20, 150)); c = hub + (A([0, p['fhigh'], 0]) if p.get('fhigh') else 0); pts = [c + A([0, fr * math.sin(math.radians(a)), fr * math.cos(math.radians(a))]) for a in np.linspace(a0, a1, 14)]; nn = [(q - c) / fr for q in pts]; fw = p.get('fendw', .075); s.pa(sweep(pts, nn, [(-fw, -.028), (-fw * .82, -.004), (0, .012), (fw * .82, -.004), (fw, -.028), (fw * .8, -.012), (0, .004), (-fw * .8, -.012)], False), p.get('ftone', 0), S)
        # frame
        piv = A([0, wr + .05, -.17]); sy, sz = p['seat'][0], p['seat'][1]; hd = head + ln * .10 + A([0, 0, -.03]); tz = -hf + .05; low = wr - .06
        if not p.get('step'): s.t(tube([hd, (0, p['tankc'][0] - .02, p['tankc'][1]), (0, sy - .08, sz + .15), (0, sy - .07, -hf + .12)], .02, 8)); s.t(tube([hd, (0, wr + .28, .28), (0, low, .22), (0, low - .02, -.05), (0, piv[1], piv[2])], .017, 8))
        else: s.t(tube([hd, (0, wr + .24, .27), (0, wr + .10, .10), (0, wr + .16, -.12), (0, sy - .12, -hf + .20)], .028, 8))
        for x in (-1, 1): q = A([x, 1, 1]); s.t(tube([A([.09, sy - .07, -hf + .02]) * q, A([.085, sy - .08, sz]) * q, A([.07, wr + .16, -.20]) * q], .011, 6)); s.t(tube([A([.075, piv[1], piv[2]]) * q, A([.085, tr + .01, -hf]) * q], .020, 8, k=1), BLK if not p.get('alu') else ALU); s.t(tube([A([.06, p['foot'][0], p['foot'][1]]) * q, A([.20, p['foot'][0], p['foot'][1]]) * q], .011, 8, k=1), RUB); s.t(rbox(A([.085, tr + .01, -hf]) * q, (.02, .05, .07), .006), ALU)
        s.t(cyl((0, tr, -hf), .010, .22, 'x', 10), CHR); s.t(tube([(-.07, low - .01, .02), (-.16, .02 + low * .25, -.06), (-.20, .015, -.10)], .009, 6), STEEL)
        # tank, seat, tail
        ty, tzc = p['tankc']; s.pa(loft(p['tank']), 0, 'tank'); s.t(lathe((0, ty + p['tcap'][0], tzc + p['tcap'][1]), [(.035, -.01), (.035, .010), (.026, .016), (0, .016)], 'y', 18), CHR, 'tank')
        if p.get('stripe'): [s.pa((q[0] * A([1.01, 1, 1]) + A([0, 0, 0]), q[1], q[2]), 1, 'tank') for q in [loft(p['stripe'])]]
        st = p['seatsec']; s.t(loft(st, 20, 12), SPONGE); [s.pa(loft(q), t) for q, t in p.get('panels', [])]; [s.t(loft(q), t) for q, t in p.get('trims', [])]
        for q, x, t in p.get('sides', []):
            m = loft(q, 16, 8); s.pa((m[0] + A([x, 0, 0]), m[1], m[2]), t); s.pa((m[0] * A([1, 1, 1]) + A([-x, 0, 0]), m[1], m[2]), t)
        # rear fender, lamp, plate
        fr = tr + p.get('rgap', .045); c = A([0, tr + p.get('rup', .0), -hf]); a0, a1 = p.get('rfend', (55, 165)); pts = [c + A([0, fr * math.sin(math.radians(a)), fr * math.cos(math.radians(a))]) for a in np.linspace(a0, a1, 12)]; m = sweep(pts, [(q - c) / fr for q in pts], [(-.075, -.03), (-.06, -.004), (0, .010), (.06, -.004), (.075, -.03), (.055, -.012), (0, .002), (-.055, -.012)], False); s.pa(m, p.get('rtone', 0)) if p.get('rpaint') else s.t(m, BLK)
        e = A([0, *p['tail']]); m = rbox(e, (.12, .055, .05), .014, None, 2); s.bag.add('shell.light', *m, (*hexc('b01018'), 1), (m[0][:, :2] - e[:2]) / A([.06, .028]), (3, 2)); s.t(rbox(e + A([0, 0, .03]), (.13, .065, .05), .012), BLK)
        for x in (-1, 1): q = e + A([x * .12, -.02, .03]); s.t(tube([e + A([0, -.02, .03]), q], .006, 6, k=1), BLK); m = ball(q, (.05, .05, .065), 12); s.bag.add('shell.light', *m, (*hexc('ff8a1a'), 1), (m[0][:, :2] - q[:2]) / .03, (2 if x > 0 else 2.5, 3))
        pl = e + A([0, -.12, -.03]); s.bag.pivot['plateR'] = tuple(pl); s.t(rbox(pl, (.19, .16, .006), .003, rot(-12, 'x')), trim('e9eaec', .5)); s.t(rbox(pl + A([0, .07, .05]), (.03, .05, .12), .008), BLK); s.t(rbox((-.115, tr + .06, -hf * .45), (.012, .05, hf * .9), .005, rot(-3, 'x')), BLK)
        if p.get('rack'): [s.t(tube(q, .008, 6), CHR) for q in ([(-.10, sy + .02, -hf + .05), (-.10, sy + .06, -hf - .06), (-.09, sy + .06, -hf - .26), (.09, sy + .06, -hf - .26), (.10, sy + .06, -hf - .06), (.10, sy + .02, -hf + .05)], [(-.095, sy + .06, -hf - .16), (.095, sy + .06, -hf - .16)])]
        for f in p.get('fit', []): f(s)
        s.wheel('wheel', wr, p['tw'][0], p['wh'], p.get('knob')); s.wheel('wheelR', tr, p['tw'][1], p['wh'], p.get('knob'))
def T_(y, z, l, w, h, e=2.6, nose=.75, drop=0): return [(z - l / 2, y - .02 - drop, w * .55, h * .62, e), (z - l * .28, y - drop * .5, w * .8, h * .85, e), (z, y, w, h, e), (z + l * .3, y + .005, w * .95, h * .97, e), (z + l / 2, y - .01, w * nose, h * .72, e)]
def bk(**p):
    p.setdefault('rake', math.degrees(math.atan2(p['wb'] / 2 - p['bar'][1] - .05, p['bar'][0] - .09 - p['wr']))); return dict(wr=p['wr'], wb=p['wb'], paint=p['paint'], build=lambda lod: Bike(p, lod))
def cg(): return bk(wr=.30, wb=1.28, bar=(1.02, .32), tankc=(.80, .16), tank=T_(.80, .16, .50, .135, .105), tcap=(.105, .08), seat=(.775, -.22), seatsec=[(-.62, .80, .10, .035, 3), (-.45, .79, .125, .045, 3), (-.15, .765, .12, .045, 3), (.0, .765, .075, .035, 3)], foot=(.32, .02), lamp=(.86, .50, .088), lampk=1, chromelamp=1, sides=[([(-.30, .61, .018, .07, 3), (-.18, .60, .024, .09, 3), (-.04, .60, .018, .07, 3)], .095, 0)], panels=[([(-.80, .80, .05, .03, 3), (-.68, .775, .085, .045, 3), (-.45, .73, .10, .04, 3)], 0)], tail=(.755, -.80), tw=(.075, .09), wh='spoke', rack=1, rfend=(70, 170), stripe=[(-.02, .775, .131, .022, 2.6), (.16, .785, .1365, .028, 2.6), (.34, .79, .130, .022, 2.6)], paint=('c0262b', 'f0ece2'))
def biz():
    def f(s):
        s.pa(loft([(.02, .50, .07, .06, 3), (.10, .42, .085, .10, 3), (.24, .60, .075, .20, 3), (.33, .80, .055, .10, 3), (.36, .86, .03, .04, 3)])); 
        for x in (-1, 1): m = loft([(.30, .58, .012, .20, 3), (.34, .60, .10, .24, 3), (.375, .60, .012, .20, 3)], 16, 8); s.pa((m[0] + A([x * .13, 0, 0]), m[1], m[2]), 1)
        s.pa(loft([(.30, .90, .06, .06, 3), (.40, .92, .09, .075, 3), (.45, .90, .07, .05, 3)]), 0, 'steer'); s.t(rbox((0, .335, .12), (.30, .02, .20), .008), RUB)
    return bk(wr=.28, wb=1.22, bar=(1.00, .30), step=1, tankc=(.62, -.28), tank=[(-.50, .62, .09, .08, 3), (-.35, .61, .12, .10, 3), (-.15, .60, .115, .10, 3), (-.04, .57, .07, .07, 3)], tcap=(.10, -.05), seat=(.755, -.24), seatsec=[(-.58, .755, .10, .035, 3), (-.42, .75, .125, .045, 3), (-.18, .735, .12, .04, 3), (-.02, .735, .07, .03, 3)], foot=(.30, .06), lamp=(.92, .455, .07), lampk=1, mirror=1, panels=[([(-.78, .72, .05, .035, 3), (-.62, .68, .10, .07, 3), (-.40, .665, .125, .06, 3)], 0)], tail=(.70, -.79), tw=(.07, .08), wh='star', rfend=(60, 170), fgap=.03, fit=[f], paint=('e86aa6', 'f6f1ea'), fw=.075)
def xt(): return bk(wr=.335, tr=.325, wb=1.40, bar=(1.13, .32), bw=.40, rise=.06, tankc=(.92, .16), tank=T_(.92, .17, .44, .12, .12, 2.6, .7), tcap=(.12, .05), seat=(.875, -.24), seatsec=[(-.68, .90, .085, .03, 3), (-.45, .885, .11, .04, 3), (-.12, .87, .10, .04, 3), (.10, .90, .06, .035, 3)], foot=(.37, .02), lamp=(.98, .47, .078), lampk=1, gaiter=1, fhigh=.16, fend=(12, 118), fgap=.045, fendw=.07, sides=[([(-.36, .70, .015, .08, 3), (-.20, .69, .024, .11, 3), (-.02, .70, .015, .08, 3)], .10, 1), ([(.05, .84, .012, .05, 3), (.20, .82, .03, .10, 3), (.34, .80, .012, .07, 3)], .115, 1)], panels=[([(-.92, .87, .04, .02, 3), (-.76, .84, .08, .035, 3), (-.45, .80, .10, .04, 3)], 0)], tail=(.83, -.90), rup=.12, tw=(.09, .115), wh='spoke', knob=1, rfend=(80, 150), paint=('f2f2ee', '2457b8'))
def cb(): return bk(wr=.32, tr=.31, wb=1.40, bar=(1.05, .34), tankc=(.84, .18), tank=T_(.84, .18, .54, .15, .11, 2.8), tcap=(.11, .08), seat=(.795, -.26), seatsec=[(-.70, .84, .10, .04, 3), (-.50, .83, .135, .05, 3), (-.18, .785, .13, .045, 3), (-.03, .79, .08, .035, 3)], foot=(.33, -.02), lamp=(.90, .53, .095), lampk=0, chromelamp=1, sides=[([(-.34, .64, .018, .08, 3), (-.20, .63, .028, .10, 3), (-.04, .63, .018, .08, 3)], .105, 0)], panels=[([(-.90, .83, .06, .035, 3), (-.76, .80, .10, .05, 3), (-.50, .755, .115, .045, 3)], 0)], tail=(.79, -.90), tw=(.095, .115), wh='star', thick=.003, stripe=[(.0, .82, .146, .014, 2.8), (.18, .83, .1515, .017, 2.8), (.38, .835, .142, .014, 2.8)], paint=('7a1f24', 'd8a840'))
def ninja():
    def f(s):
        s.pa(loft([(.30, .80, .19, .13, 2.6), (.48, .82, .20, .15, 2.4), (.62, .80, .15, .12, 2.2), (.72, .76, .06, .05, 2)], 24, 12)); s.bag.add('shell.glass', *loft([(.33, .97, .13, .10, 2.4), (.46, .95, .15, .11, 2.2), (.60, .88, .11, .07, 2)], 20, 10))
        for x in (-1, 1): m = loft([(-.12, .42, .015, .10, 3), (.08, .46, .035, .20, 3), (.34, .56, .045, .28, 2.8), (.50, .66, .02, .16, 2.6)], 20, 12); s.pa((m[0] + A([x * .175, 0, 0]), m[1], m[2])); m = loft([(-.02, .45, .012, .03, 3), (.18, .52, .040, .05, 3), (.42, .64, .02, .03, 3)], 14, 8); s.pa((m[0] + A([x * .198, 0, 0]), m[1], m[2]), 1)
        s.pa(loft([(-.14, .27, .10, .05, 3), (.10, .25, .155, .07, 3), (.34, .30, .12, .08, 3)]))
        for x in (-.075, .075): m = lathe((x, .785, .672), [(.052, -.02), (.052, .004), (.03, .018), (0, .022)], 'z', 18, None, 80); s.bag.add('shell.light', *m, (*hexc('e8ecef'), 1), (m[0][:, :2] - A([x, .785])) / .052, (1, 0))
    return bk(wr=.305, tr=.31, wb=1.41, bar=(.97, .36), clip=1, bw=.31, tankc=(.86, .16), tank=T_(.86, .14, .50, .165, .12, 2.6, .85), tcap=(.12, .04), seat=(.805, -.30), seatsec=[(-.56, .88, .09, .035, 3), (-.44, .83, .125, .04, 3), (-.20, .80, .13, .035, 3), (-.06, .82, .09, .03, 3)], foot=(.38, -.16), lamp=(.80, .55, .08), lampk=0, fair=1, gup=.06, fend=(35, 135), fendw=.08, sides=[([(-.50, .76, .015, .06, 3), (-.32, .72, .03, .08, 3), (-.12, .70, .015, .05, 3)], .115, 0)], panels=[([(-.93, .92, .035, .03, 2.6), (-.78, .90, .10, .055, 2.6), (-.50, .82, .135, .06, 2.8)], 0)], tail=(.90, -.93), tw=(.12, .18), wh='gold', thick=.007, alu=1, rfend=(75, 150), fit=[f], paint=('2f9f4a', 'f0f0ee'))
BIKES = dict(cg=cg, biz=biz, xt=xt, cb=cb, ninja=ninja)
