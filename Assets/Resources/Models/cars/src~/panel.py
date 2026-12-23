"""Instrument panel pieces shared by cars and motorcycles: warning lamps with icons, gear drum, ignition key, gear knob with its gate, handbrake lever.
Glow groups (uv2.y) of BR/CarTrim: 5.. = warning lamps in the order of LAMPS (body.Lamp in CarBody.cs)."""
from carkit import *
LAMPS = ('oil', 'battery', 'temp', 'engine', 'brake', 'handbrake', 'fuel', 'lights', 'abs', 'left', 'right')
COL = dict(oil='ff3020', battery='ff3020', temp='ff3020', engine='ffa818', brake='ff3020', handbrake='ff3020', fuel='ffa818', lights='38ff60', abs='ffa818', left='38ff60', right='38ff60')
BLK = trim('1b1b1e', .42); FACE = trim('0c0c0e', .3); LIT = trim('f0efe6', .3, 0, 0, 4); CHR = trim('e4e7ea', .93, 1); BACK = rot(180, 'y')
def ln(x0, y0, x1, y1, w=.12): d = nrm(A([x1 - x0, y1 - y0], float)); n = A([-d[1], d[0]]) * w / 2; a = A([x0, y0]) - d * w * .3; b = A([x1, y1]) + d * w * .3; return [a - n, b - n, b + n, a + n]
def ring(r, n=16, w=.13): return [[(q * math.cos(2 * math.pi * (i + e) / n), q * math.sin(2 * math.pi * (i + e) / n)) for q, e in ((r - w / 2, 0), (r + w / 2, 0), (r + w / 2, 1), (r - w / 2, 1))] for i in range(n)]
def disc(x, y, r, n=10): return [(x + r * math.cos(2 * math.pi * i / n), y + r * math.sin(2 * math.pi * i / n)) for i in range(n)]
# every icon: polygons in a -1..1 square as the driver sees it, plus text (string, x, y, size)
ICON = dict(
    oil=([[(-.55, -.35), (.35, -.35), (.45, .15), (-.55, .15)], ln(.4, .0, .95, .38), ln(-.55, .0, -.9, .25), ln(-.9, .25, -.6, .4), ln(-.25, .15, -.25, .4), ln(-.45, .42, -.05, .42), disc(.95, -.05, .13, 8)], ()),
    battery=([ln(-.8, -.5, .8, -.5), ln(-.8, .35, .8, .35), ln(-.8, -.5, -.8, .35), ln(.8, -.5, .8, .35), [(-.6, .4), (-.25, .4), (-.25, .6), (-.6, .6)], [(.25, .4), (.6, .4), (.6, .6), (.25, .6)], ln(-.6, -.07, -.2, -.07), ln(.2, -.07, .6, -.07), ln(.4, -.27, .4, .13)], ()),
    temp=([ln(0, -.2, 0, .85, .2), disc(0, -.35, .25), ln(.1, .7, .4, .7), ln(.1, .35, .4, .35), ln(.1, .02, .4, .02), ln(-.9, -.55, -.35, -.65), ln(.35, -.65, .9, -.55), ln(-.9, -.85, 0, -.9), ln(0, -.9, .9, -.85)], ()),
    engine=([[(-.6, -.55), (.3, -.55), (.5, -.35), (.5, .3), (.25, .45), (-.45, .45), (-.6, .25)], ln(-.6, -.05, -.88, -.05), ln(-.9, -.35, -.9, .25), ln(-.08, .45, -.08, .7), ln(-.4, .72, .24, .72), [(.58, -.4), (.88, -.4), (.88, .3), (.58, .15)]], ()),
    brake=(ring(.62) + [ln(0, -.05, 0, .33, .16), disc(0, -.32, .09, 6)] + [ln(s * .88 * math.cos(a), .88 * math.sin(a), s * .88 * math.cos(a + .35), .88 * math.sin(a + .35)) for s in (-1, 1) for a in (-.55, -.17, .2)], ()),
    handbrake=(ring(.62) + [ln(s * .88 * math.cos(a), .88 * math.sin(a), s * .88 * math.cos(a + .35), .88 * math.sin(a + .35)) for s in (-1, 1) for a in (-.55, -.17, .2)], (('P', 0, 0, .8),)),
    fuel=([ln(-.55, -.7, .3, -.7, .16), ln(-.45, -.7, -.45, .7, .14), ln(.2, -.7, .2, .7, .14), ln(-.45, .7, .2, .7), ln(-.4, .15, .15, .15), [(-.4, -.6), (.15, -.6), (.15, .1), (-.4, .1)], ln(.3, .3, .5, .1), ln(.5, .1, .5, -.5), ln(.5, -.5, .75, -.5), ln(.75, -.5, .75, .4), ln(.75, .4, .5, .65)], ()),
    lights=([[(.1, -.55), (.45, -.45), (.68, -.2), (.75, 0), (.68, .2), (.45, .45), (.1, .55)]] + [ln(-.05, y, -.85, y - .12) for y in (-.45, -.15, .15, .45)], ()),
    abs=(ring(.68), (('ABS', 0, 0, .58),)),
    left=([[(-.8, 0), (-.1, .6), (-.1, -.6)], [(-.1, -.25), (.75, -.25), (.75, .25), (-.1, .25)]], ()),
    right=([[(.8, 0), (.1, .6), (.1, -.6)], [(.1, -.25), (-.75, -.25), (-.75, .25), (.1, .25)]], ()))
def lamp(add, name, c, s, R):
    """c = centre of the lamp on the panel, s = half size, R = panel rotation (faces -z)."""
    k = trim(COL[name], .3, 0, 0, 5 + LAMPS.index(name)); P, T = ICON[name]
    for q in P: add(move(extr([(a * s, b * s) for a, b in q], 'z', -.0012, 0), c, R), k)
    for t, x, y, z in T: add(text(t, z * s * 1.25, A(c) + R @ A([x * s, y * s, -.0012]), R @ BACK, .001), k)
def grid9(add, c, R, dx=.031, dy=.026, s=.0105, names=LAMPS[:9], n=3):
    for i, q in enumerate(names): lamp(add, q, A(c) + R @ A([(i % n - (n - 1) / 2) * dx, -(i // n) * dy, 0]), s, R)
def drum(bag, add, c, R, r=.030, w=.026):
    """Turning drum with the gear letters behind a small window: part 'gear', 45 degrees per step R N 1 2 3 4 5 6 (see CarBody.Gear)."""
    c = A(c); bag.pivot['gear'] = tuple(c + R @ A([0, 0, r - .0035])); p = A(bag.pivot['gear']); G = lambda m, k: bag.add('gear.trim', *move(m, p, R), **k); G(cyl((0, 0, 0), r, w, 'x', 24), trim('17171b', .3))
    for i, t in enumerate('RN123456'): M = rot(45 * i, 'x'); G(text(t, .026, M @ A([0, 0, -r - .0004]), M @ BACK, .001), trim('ff8a5a', .3, 0, 0, 4) if t == 'R' else trim('9affb0', .3, 0, 0, 4) if t == 'N' else LIT)
    h = .013; q = w / 2 + .003
    for a, b in (((-q - .004, h), (q + .004, h + .005)), ((-q - .004, -h - .005), (q + .004, -h)), ((-q - .004, -h), (-q, h)), ((q, -h), (q + .004, h))): add(move(extr([(a[0], a[1]), (b[0], a[1]), (b[0], b[1]), (a[0], b[1])], 'z', -.0065, .002), c, R), CHR)
def key(bag, add, c, R):
    """Ignition lock with a key that turns about the axis pointing at the driver, and a little cat on the ring."""
    c = A(c); add(cyl(c + R @ A([0, 0, -.004]), .019, .014, 'z', 18, .003, R), CHR); add(cyl(c + R @ A([0, 0, -.0112]), .013, .002, 'z', 18, 0, R), BLK); bag.pivot['key'] = tuple(c + R @ A([0, 0, -.012])); p = A(bag.pivot['key']); K = lambda m, k: bag.add('key.trim', *move(m, p, R), **k)
    K(rbox((0, 0, -.006), (.004, .010, .014), .001), CHR); K(rbox((0, 0, -.026), (.007, .026, .028), .003), BLK); K(lathe((0, -.018, -.036), [(.009 + .0013 * math.cos(t), .0013 * math.sin(t)) for t in np.linspace(math.pi, -math.pi, 6)], 'x', 14, None, 180), CHR)
    pk = trim('ff8fc0', .45); K(ball((0, -.040, -.037), (.022, .022, .018), 12), pk); [K(ball((x, -.029, -.037), (.008, .010, .006), 8), pk) for x in (-.007, .007)]; [K(ball((x, -.039, -.0462), (.0035, .0045, .002), 6), trim('2a1a20', .6)) for x in (-.0045, .0045)]
def knob(bag, p, col, six=False, r=.027):
    """Gear knob: flattened ball with the gate drawn on top."""
    K = lambda m, k: bag.add('lever.trim', *move(m, p, rot(-24, 'x')), **k); dark = sum(hexc(col)) < 1.5; ink = trim('f4f2ea' if dark else '17171b', .3); K(ball((0, 0, 0), (r * 2, r * 1.55, r * 2), 18), trim(col, .72)); y = r * .70; K(lathe((0, y - .003, 0), [(r * .80, -.004), (r * .80, .002), (0, .0026)], 'y', 24), trim(col, .5)); t = y + .0002; xs = (-.0115, 0, .0115); h = .0072; L = lambda a, b, c, d: K(rbox(((a + c) / 2, t, (b + d) / 2), (abs(a - c) + .0014, .0008, abs(b - d) + .0014), .0002), ink); L(xs[0], 0, xs[2], 0)
    for i, x in enumerate(xs): L(x, -h * .62, x, h * .62)
    for i, g in enumerate('123456' if six else '12345R'): K(text(g, .0078, (xs[i // 2], t + .0004, (1 if i % 2 == 0 else -1) * h * 1.35), rot(90, 'x') @ rot(180, 'z') if False else A([[-1, 0, 0], [0, 0, 1], [0, 1, 0]], float), .0006), ink)
def handbrake(bag, add, c, up=.0):
    """Part 'hbrake': pivot at the rear end of the slot, grip pointing forward; raised by code."""
    c = A(c); add(rbox(c + A([0, .004, .02]), (.055, .03, .20), .012), BLK); bag.pivot['hbrake'] = tuple(c + A([0, .02, -.08])); p = A(bag.pivot['hbrake']); H = lambda m, k: bag.add('hbrake.trim', *move(m, p), **k); H(tube([(0, 0, 0), (0, .012, .05), (0, .022, .12)], .010, 8), trim('5c6066', .5, .7, .3)); H(cyl((0, .031, .185), .0165, .15, 'z', 14, .005, rot(-6, 'x')), BLK); H(cyl((0, .040, .265), .009, .016, 'z', 10, .002, rot(-6, 'x')), CHR)
