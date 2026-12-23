"""Parts that fit any car: performance kits and cosmetics (Resources/Models/cars/extras.fbx, read with CarModel.Get("extras")). Every part has its origin where it is mounted.
blender -b --factory-startup --python extras.py [-- --out png]     paint = colour chosen in code (CarMods.cs / CarLooks.cs)"""
import sys, os; sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cardetail import *
import carkit
bag = Bag(); PA = dict(col=(1, 0, 0, 1)); IRON = trim('5a4a42', .4, .7, .5); GOLD = trim('d8b45a', .75, 1); BLUE = trim('2a5ad8', .8, .8); PINK = trim('ff5fa8', .6, .3); PK = trim('ff9ccb', .25, 0, .5); WHITE = trim('f4f0ea', .3, 0, .4)
def add(part, m, k): bag.add(part + ('.paint' if k is PA else '.trim'), *m, **k)
def snail(part, z, R, r, k, sg):
    """Scroll of a turbo: tube growing round the axis z, ending in a tangent outlet."""
    n = 30; th = np.linspace(-.3, 1.75 * math.pi, n); rr = np.linspace(r * .5, r, n); P = [(R * math.cos(t) * sg, R * math.sin(t), z) for t in th]; Ps = []
    for i in range(0, n - 1): a = A(P[i]); b = A(P[i + 1]); add(part, sweep([a, (a + b) / 2, b + (b - a) * .15], nrm(A([a[0], a[1], 0.])), [(rr[i] * math.cos(q), rr[i] * math.sin(q)) for q in np.linspace(0, 2 * math.pi, 13)[:-1]], False, True, 80, i in (0, n - 2)), k)
    e = A(P[-1]); d = nrm(e - A(P[-2])); add(part, tube([e, e + d * .05, e + d * .085], r * .98, 12, k=2), k); add(part, tube([e + d * .078, e + d * .090], r * 1.25, 12, k=1), CHR); return e + d * .09
def turbo():
    p = 'turbo'; o = snail(p, -.048, .046, .026, IRON, 1); q = snail(p, .046, .050, .027, ALU, -1); add(p, cyl((0, 0, 0), .026, .07, 'z', 18), STEEL); add(p, cyl((0, 0, .046), .050, .03, 'z', 28, .004), ALU); add(p, cyl((0, 0, -.048), .046, .03, 'z', 28, .004), IRON)
    add(p, lathe((0, 0, .06), [(.036, 0), (.040, .035), (.044, .037), (.044, .043), (.036, .043), (.031, .01), (0, .008)], 'z', 28), ALU); add(p, lathe((0, 0, .066), [(.011, 0), (.007, .018), (0, .022)], 'z', 14), CHR); [add(p, move(rbox((0, .019, .074), (.003, .024, .010), .0008, rot(28, 'y')), (0, 0, 0), rot(i * 36, 'z')), CHR) for i in range(10)]
    for z in (-.022, .022): add(p, lathe((0, 0, z), [(.034, -.004), (.040, 0), (.034, .004)], 'z', 24), CHR)
    add(p, cyl((0, 0, -.085), .036, .05, 'z', 20), IRON); add(p, lathe((0, 0, -.112), [(.036, -.006), (.052, -.006), (.052, .006), (.036, .006)], 'z', 20), STEEL)
    # wastegate actuator with its rod, oil and water lines
    add(p, cyl((.082, .052, .03), .026, .034, 'z', 20, .005), GOLD); add(p, cyl((.082, .052, .008), .023, .012, 'z', 20, .003), GOLD); add(p, tube([(.082, .052, 0), (.080, .046, -.05)], .0035, 6, k=1), CHR); add(p, rbox((.066, .036, -.05), (.036, .008, .008), .002, rot(30, 'z')), STEEL); add(p, tube([(.082, .052, .048), (.07, .075, .07), (.03, .07, .06)], .004, 6), RUB)
    add(p, tube([(0, .026, 0), (0, .06, .0), (-.03, .10, -.03), (-.09, .11, -.08)], .0055, 7), trim('c8ccd0', .5, .7, .8)); add(p, cyl((0, .031, 0), .009, .012, 'y', 6), BLUE); add(p, tube([(0, -.026, 0), (0, -.09, 0), (-.05, -.13, -.02)], .010, 8), RUB); return o, q
def filt(part, c, r0, r1, l):
    """Cone filter along +z."""
    n = 24; add(part, lathe(c, [(r0 * .7, -.02), (r0 * 1.04, -.02), (r0 * 1.04, .008), (r0, .008)], 'z', 24), RUB)
    for i in range(n): a = i * 360 / n; add(part, move(extr([(r0 * .8, .006), (r0, .006), (r1, l), (r1 * .8, l)], 'x', -r0 * .075, r0 * .075), c, rot(a, 'z') @ A([[1, 0, 0], [0, 0, 1], [0, 1, 0]], float)) if False else move(sweep([(0, r0 * .99, .006), (0, r1, l)], (0, 1, 0), [(-r0 * .10, -.01), (0, .003), (r0 * .10, -.01)], False, False), c, rot(a, 'z')), PINK)
    add(part, lathe(c, [(0, l - .006), (r1 * 1.05, l - .006), (r1 * 1.05, l + .006), (r1 * .7, l + .010), (0, l + .010)], 'z', 24), CHR)
def bov(): p = 'bov'; add(p, cyl((0, .02, 0), .014, .05, 'y', 16), ALU); add(p, lathe((0, .05, 0), [(.016, -.004), (.024, 0), (.024, .030), (.021, .036), (0, .036)], 'y', 20), BLUE); add(p, lathe((0, .087, 0), [(0, 0), (.010, 0), (.010, .006), (0, .008)], 'y', 12), CHR); add(p, cyl((.028, .062, 0), .013, .03, 'x', 14), CHR); [add(p, lathe((0, .055 + i * .008, 0), [(.0235, -.0015), (.0252, 0), (.0235, .0015)], 'y', 18), CHR) for i in range(3)]
def bottle():
    """Lies along x, straps on the floor at y=0."""
    p = 'bottle'; r = .085; y = r + .03; prof = [(0, -.22), (.05, -.218), (r * .96, -.19), (r, -.165), (r, .13), (r * .8, .175), (.03, .20), (.028, .225), (0, .225)]; add(p, lathe((0, y, 0), prof, 'x', 32, None, 45), PA); [add(p, lathe((x, y, 0), [(r + .001, -.016), (r + .005, -.014), (r + .005, .014), (r + .001, .016)], 'x', 32), CHR) for x in (-.12, .08)]; [add(p, rbox((x, .018, 0), (.034, .036, .20), .006), STEEL) for x in (-.12, .08)]
    add(p, cyl((.245, y, 0), .022, .05, 'x', 16, .003), GOLD); add(p, cyl((.245, y + .035, 0), .010, .03, 'y', 10), GOLD); add(p, lathe((.245, y + .055, 0), [(0, -.006), (.024, -.006), (.026, 0), (.024, .006), (0, .006)], 'y', 12), trim('d02838', .5)); add(p, cyl((.262, y - .02, .026), .018, .012, 'z', 16), CHR); add(p, tube([(.27, y, 0), (.31, y, .01), (.33, .04, .06), (.30, .012, .16)], .007, 7), trim('9aa4b8', .5, .6, .8))
    add(p, lathe((-.02, y, 0), [(r + .0008, -.075), (r + .0008, .075)], 'x', 32, None, 40, -10, 190), WHITE); q = rot(90, 'y'); add(p, text('NITRO', .058, (-.02, y + math.sin(.9) * (r + .003), -math.cos(.9) * (r + .003)), rot(-52, 'x') @ rot(180, 'y') if False else rot(52, 'x') @ rot(180, 'y'), .002), trim('d8287a', .4))
def bucket():
    """Racing shell seat; origin like Auto.seat (y = seat height)."""
    p = 'bucket'; b = CLOTH('1b1b1f'); b2 = CLOTH('26262c'); gr = lambda P: .012 * np.cos(P[:, 0] * 48) * (np.abs(P[:, 0]) < .17)
    add(p, rbox((0, .035, .02), (.40, .11, .50), .045, rot(-9, 'x'), 1, (9, 1, 3), lambda P: gr(P) * (P[:, 1] > .02)), b); [add(p, rbox((q * .215, .070, .03), (.07, .17, .47), .032, rot(-7, 'x') @ rot(q * 8, 'z'), 1), b2) for q in (-1, 1)]
    R = rot(-15, 'x'); add(p, rbox((0, .41, -.275), (.40, .62, .085), .038, R, 1, (9, 4, 1), lambda P: gr(P) * (P[:, 2] > .01)), b)
    for q in (-1, 1): add(p, rbox((q * .215, .30, -.215), (.065, .34, .16), .03, R @ rot(-q * 16, 'y'), 1), b2); add(p, rbox((q * .19, .60, -.295), (.13, .22, .13), .045, R @ rot(-q * 24, 'y'), 1), b2)
    shell = [(-.27, -.08), (-.27, .36), (-.23, .50), (-.27, .66), (-.20, .78), (-.12, .86), (.12, .86), (.20, .78), (.27, .66), (.23, .50), (.27, .36), (.27, -.08)]; add(p, move(extr(rpoly(shell, .05, .06), 'z', -.035, .012, .008), (0, .06, -.29), R), PA); add(p, rbox((0, -.01, .02), (.52, .05, .52), .02, rot(-6, 'x'), 1), PA)
    [add(p, move(rbox((q * .075, .60, .055), (.075, .028, .012), .010), (0, .06, -.29), R), trim('0c0c0e', .2)) for q in (-1, 1)]; add(p, move(text('KAWAII', .062, (0, .72, .046), None, .003), (0, .06, -.29), R @ rot(0, 'y')), trim('ff8fc0', .4))
    for q in (-1, 1): add(p, sweep([(q * .06, .70, -.30), (q * .07, .50, -.205), (q * .09, .28, -.13), (q * .05, .15, .02)], (0, .3, 1), [(-.022, 0), (-.022, .004), (.022, .004), (.022, 0)]), trim('e8387c', .25)); add(p, sweep([(q * .20, .10, -.12), (q * .10, .135, -.01), (q * .03, .14, .03)], (0, 1, .2), [(-.022, 0), (-.022, .004), (.022, .004), (.022, 0)]), trim('e8387c', .25)); add(p, rbox((q * .15, -.055, .02), (.03, .05, .46), .006), DARK)
    add(p, cyl((0, .148, .035), .028, .014, 'y', 16, .003), CHR)
def blower():
    """Roots blower; origin = carburettor flange of the engine below, scoop on top."""
    p = 'blower'; add(p, rbox((0, .085, 0), (.215, .135, .36), .045, None, 2), ALU); [add(p, rbox((q * .108, .085, 0), (.008, .010, .32), .003, None), ALU) for q in (-1, 1)]
    for i in range(9): z = -.15 + i * .0375; add(p, rbox((0, .088, z), (.228, .128, .008), .003), ALU)
    add(p, rbox((0, .012, 0), (.17, .03, .30), .006), STEEL); add(p, cyl((.045, .085, .20), .060, .05, 'z', 28, .006), ALU); add(p, cyl((.045, .085, .25), .056, .055, 'z', 30, .004), CHR); add(p, cyl((.045, .085, .281), .02, .012, 'z', 6), STEEL)
    for q in (-1, 1): add(p, rbox((0, .172, q * .075), (.10, .05, .115), .008), CHR); add(p, cyl((.056, .172, q * .075), .012, .03, 'x', 10), GOLD)
    # scoop
    pts = [(-.12, .20), (-.12, .225), (-.105, .30), (.105, .30), (.12, .225), (.12, .20)]; add(p, extr(rpoly(pts, .015, .03), 'z', -.15, .13, .01), PA); add(p, rbox((0, .250, .1335), (.19, .072, .012), .008), DARK); [add(p, cyl((x, .25, .139), .030, .008, 'z', 20), trim('d02838', .5)) for x in (-.06, 0, .06)]; add(p, rbox((0, .202, -.01), (.25, .012, .29), .004), CHR)
def dice():
    p = 'dice'
    for x, y, a in ((-.022, -.105, 15), (.026, -.13, -22)):
        R = rot(a, 'y') @ rot(a * .5, 'z'); s = .042; add(p, rbox((x, y, 0), (s, s, s), .007, R, 2), PA); add(p, tube([(0, .01, 0), (x * .8, y * .5, 0), (x, y + s * .5, 0)], .0011, 5), WHITE)
        for ax, n in ((0, 5), (2, 3), (1, 6)):
            L = {5: [(-1, -1), (1, 1), (-1, 1), (1, -1), (0, 0)], 3: [(-1, -1), (0, 0), (1, 1)], 6: [(-1, -1), (-1, 0), (-1, 1), (1, -1), (1, 0), (1, 1)]}[n]
            for sg in (-1, 1):
                for u, v in L: c = [u * .0115, v * .0115]; c.insert(ax, sg * (s / 2 + .0004)); add(p, cyl(A([x, y, 0]) + R @ A(c), .0038, .0016, 'xyz'[ax], 10, 0, None) if a == 0 else move(cyl(c, .0038, .0016, 'xyz'[ax], 10), (x, y, 0), R), WHITE)
def plush():
    """Cat and capybara for the top of the dashboard; they look at the driver (-z)."""
    E = trim('20161c', .7)
    p = 'plushcat'; c = trim('f6e6d2', .1, 0, .8); add(p, ball((0, .035, 0), (.062, .062, .052), 16), c); add(p, ball((0, .088, -.004), (.074, .060, .060), 18), c)
    for q in (-1, 1): add(p, lathe((q * .024, .108, -.002), [(.014, 0), (.007, .014), (0, .024)], 'y', 10, rot(-q * 18, 'z')), c); add(p, ball((q * .017, .090, -.0335), (.008, .011, .004), 10), E); add(p, ball((q * .026, .079, -.030), (.012, .007, .004), 8), PK); add(p, ball((q * .024, .030, -.022), (.018, .018, .022), 10), c); add(p, ball((q * .020, .010, -.020), (.022, .018, .028), 10), c)
    add(p, ball((0, .0825, -.035), (.006, .004, .004), 8), PINK); add(p, lathe((0, .058, -.002), [(.026, -.005), (.030, 0), (.026, .005)], 'y', 18), PINK); add(p, ball((0, .052, -.029), (.010, .010, .010), 10), GOLD); add(p, tube([(0, .02, .02), (.03, .02, .036), (.044, .045, .03)], .007, 8), c)
    p = 'plushcapi'; c = trim('a8703e', .1, 0, .8); add(p, ball((0, .040, .008), (.085, .072, .105), 18), c); add(p, rbox((0, .083, -.040), (.052, .050, .062), .020, rot(8, 'x'), 2), c); add(p, rbox((0, .076, -.070), (.042, .034, .014), .006, None, 1), trim('7a4a28', .1, 0, .8))
    for q in (-1, 1): add(p, ball((q * .023, .108, -.022), (.012, .012, .010), 10), c); add(p, ball((q * .0265, .092, -.050), (.005, .007, .008), 8), E); add(p, ball((q * .026, .010, -.022), (.022, .020, .026), 10), c); add(p, ball((q * .026, .010, .035), (.022, .020, .026), 10), c)
    add(p, ball((0, .117, -.040), (.024, .022, .024), 14), trim('ff9a28', .4)); add(p, rbox((.004, .131, -.040), (.012, .002, .006), .0008, rot(20, 'z')), trim('3f8f3a', .3))
def steers():
    p = 'steersport'; r = .172; W = lambda m, k: add(p, m, k); a = np.linspace(-62, 242, 40); W(lathe((0, 0, 0), [(r + .0155 * math.cos(t), .0155 * math.sin(t)) for t in np.linspace(math.pi, -math.pi, 11)], 'z', 44, None, 180), CLOTH('17171a')); W(lathe((0, 0, 0), [(r + .0168 * math.cos(t), .0168 * math.sin(t)) for t in np.linspace(math.pi, -math.pi, 11)], 'z', 3, None, 180, 84, 96), PA)
    for d in (0, 180, 270): R = rot(d, 'z'); W(move(rbox((r * .55, .0, .014), (r * .86, .045, .004), .001), (0, 0, 0), R), trim('3a3b40', .5, .8)); [W(move(cyl((r * q, 0, .0115), .009 - .0015 * i, .002, 'z', 14), (0, 0, 0), R), DARK) for i, q in enumerate((.45, .60, .74))]
    W(cyl((0, 0, .012), .050, .008, 'z', 28, .002), PA); [W(cyl((.037 * math.cos(t), .037 * math.sin(t), .006), .0042, .008, 'z', 6), CHR) for t in np.linspace(0, 2 * math.pi, 7)[:-1]]; W(cyl((0, 0, .004), .024, .012, 'z', 22, .003), BLK); H = [(.012 * math.sin(t) ** 3, .012 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 16) for t in np.linspace(3.1, -3.1, 19)]; W(extr(H, 'z', -.0045, 0), PINK)
    p = 'steerheart'; H = lambda k, o=0: [(k * 1.02 * math.sin(t) ** 3, k * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 15 + o) for t in np.linspace(0, 2 * math.pi, 57)[:-1]]; add(p, sweep([(x, y, 0) for x, y in H(.188, .012)], (0, 0, -1), [(.0145 * math.cos(q), .0145 * math.sin(q)) for q in np.linspace(0, 2 * math.pi, 11)[:-1]], True, True, 80), PA)
    for d in (8, 172, 270): add(p, move(rbox((.09, 0, .010), (.16, .026, .010), .004), (0, 0, 0), rot(d, 'z')), WHITE)
    add(p, extr(H(.05), 'z', -.006, .022, .005), WHITE); add(p, extr(H(.026), 'z', -.011, -.004, .002), PA)
def tips():
    p = 'tipdual'
    for x in (-.058, .058): add(p, lathe((x, 0, 0), [(.040, .16), (.050, .10), (.050, -.02), (.0535, -.026), (.050, -.031), (.045, -.028), (.044, .10), (0, .10)], 'z', 28), CHR); add(p, lathe((x, 0, -.012), [(.0502, -.012), (.0508, 0), (.0502, .012)], 'z', 28), trim('6a7ad8', .8, 1)); add(p, lathe((x, 0, .02), [(.0502, -.010), (.0506, 0), (.0502, .010)], 'z', 28), trim('c89a50', .8, 1))
    p = 'tipbig'; add(p, lathe((0, 0, 0), [(.045, .20), (.070, .14), (.070, -.05), (.0745, -.058), (.070, -.065), (.062, -.060), (.060, .12), (0, .12)], 'z', 34), CHR); add(p, lathe((0, 0, -.03), [(.0702, -.02), (.0708, 0), (.0702, .02)], 'z', 34), trim('6a7ad8', .8, 1)); add(p, lathe((0, 0, .02), [(.0702, -.02), (.0706, 0), (.0702, .02)], 'z', 34), trim('c89a50', .8, 1))
    p = 'tipheart'; H = lambda k: [(k * 1.02 * math.sin(t) ** 3, k * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 15) for t in np.linspace(0, 2 * math.pi, 37)[:-1]]; o = H(.075); add(p, sweep([(x, y, -.03) for x, y in o] , (0, 0, -1), [(-.006, -.16), (-.006, 0), (0, .004), (.006, 0), (.006, -.16)], True, True, 40), PA); add(p, extr(H(.070), 'z', .05, .055), DARK)
def rims():
    """Complete wheels, r = .30; the disc is paint so that it can have any colour."""
    s = type('S', (), {})(); s.wr = .30; s.lod = 0; s.bag = bag
    for part, base in (('rimstar', 5), ('rimmesh', 16), ('rimheart', 5), ('rimdeep', 6)):
        Auto.wheel(s, 'none', .20, 'd5d8dc', .67, part); r = .30; R = r * .67; h = .10; f = h * .60
        if part == 'rimstar':
            for i in range(5):
                for tw in (-9, 9): add(part, move(extr([(R * .14, -R * .05), (R * .98, -R * .055), (R * .98, R * .055), (R * .14, R * .05)], 'x', f * .55, f * 1.05, .005), (0, 0, 0), rot(i * 72 + tw, 'x')), PA)
        elif part == 'rimmesh':
            for i in range(16):
                for tw in (-15, 15): add(part, move(extr([(R * .28, -R * .020 + 0), (R * .97, -R * .024 + math.radians(tw) * R * .75), (R * .97, R * .024 + math.radians(tw) * R * .75), (R * .28, R * .020)], 'x', f * .62, f * .94, .003), (0, 0, 0), rot(i * 22.5, 'x')), PA)
            [add(part, cyl((h * .84, math.cos(a) * R * .97, math.sin(a) * R * .97), .0045, .012, 'x', 6), GOLD) for a in np.linspace(0, 2 * math.pi, 25)[:-1]]
        elif part == 'rimheart':
            for i in range(5): H = [(R * .62 + R * .30 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 15, R * .33 * math.sin(t) ** 3) for t in np.linspace(3.1, -3.1, 25)]; add(part, move(extr(H, 'x', f * .55, f * 1.05, .006), (0, 0, 0), rot(i * 72, 'x')), PA); add(part, move(extr([(R * .1, -.012), (R * .4, -.012), (R * .4, .012), (R * .1, .012)], 'x', f * .5, f * .95, .003), (0, 0, 0), rot(i * 72, 'x')), PA); add(part, move(extr([(R * .8, -.010), (R * .99, -.010), (R * .99, .010), (R * .8, .010)], 'x', f * .5, f * .92, .003), (0, 0, 0), rot(i * 72, 'x')), PA)
        else:
            for i in range(6): add(part, move(extr([(R * .14, -R * .13), (R * .80, -R * .085), (R * .80, R * .085), (R * .14, R * .13)], 'x', f * .10, f * .50, .006), (0, 0, 0), rot(i * 60, 'x')), PA)
            add(part, lathe((0, 0, 0), [(R * .76, f * .15), (R * .78, f * .48), (R * .86, f * .48), (R * .88, f * .15)], 'x', 36), PA); [add(part, cyl((f * .52, math.cos(a) * R * .82, math.sin(a) * R * .82), .005, .010, 'x', 6), GOLD) for a in np.linspace(0, 2 * math.pi, 19)[:-1]]
        add(part, lathe((0, 0, 0), [(R * .27, f * .2), (R * .27, f * .95), (R * .22, f * 1.08), (0, f * 1.08)], 'x', 28), PA); add(part, lathe((0, 0, 0), [(R * .14, f * 1.05), (R * .13, f * 1.2), (0, f * 1.22)], 'x', 20), CHR); [add(part, cyl((f * .95, math.cos(a) * R * .20, math.sin(a) * R * .20), .008, .03, 'x', 6), CHR) for a in np.linspace(0, 2 * math.pi, 6)[:-1]]
def cone(): filt('cone', (0, 0, 0), .058, .040, .13)
def scoop(): p = 'scoop'; add(p, extr(rpoly([(-.20, 0), (-.17, .075), (.17, .075), (.20, 0)], .03, .04), 'z', -.30, .20, .02), PA); add(p, rbox((0, .038, .20), (.30, .045, .012), .012), DARK)
for g in (turbo, bov, bottle, bucket, blower, dice, plush, steers, tips, rims, cone, scoop): g()
ao(bag); objs, tot = make(bag, '', ('ff7fb5', '222222')); print('EXTRAS', sum(tot.values()), {k: v for k, v in tot.items() if v > 1500}); export('extras', objs)
if '--out' in sys.argv:
    parts = []; [parts.append(o.name.split('.')[0]) for o in objs if o.name.split('.')[0] not in parts]; n = 7
    for o in objs: i = parts.index(o.name.split('.')[0]); o.location = Vector(((i % n) * .75 - 2.25, 0, 2.2 - (i // n) * .75)); big = max(o.dimensions); k = {'dice': 3, 'plushcat': 3.5, 'plushcapi': 3.5, 'bov': 4, 'turbo': 2.4, 'cone': 2.5, 'tipdual': 1.8, 'tipbig': 1.8, 'tipheart': 2}.get(parts[i], 1); o.scale = (k, k, k); o.rotation_euler = (0, 0, math.radians({'r': 60}.get(parts[i][0], 200)))
    render(sys.argv[sys.argv.index('--out') + 1], objs, [('x', (0, 1.6, 6), (0, 1.35, 0), 42)], size=(1600, 900))
