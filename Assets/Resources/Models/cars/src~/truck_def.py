"""The tow truck: a Chevrolet C-40 (the C-20 cab on a longer frame) with a sliding flat bed. The hull is only the cab; frame, lockers and bed are plain parts. "bed" is its own object, pivot at the hinge."""
from cars_def import *
HINGE = (0, .98, -3.05)
def guincho():
    L = 8.0; W = 1.0; H = 1.94; wb = 4.5; wr = .40; ar = .47; e = 1.525; a = .75; Y = .10; by = 1.255; bk = 1.18
    ws = (1.02 + e, 1.05 + Y, .52 + e, 1.76 + Y); rw = (bk, 1.07 + Y, bk + .10, 1.76 + Y); doors = (.86 + e, -.24 + e)
    sh = mk(L, W, H, wb, [(-4, 1.10 + Y), (.6 + e, 1.115 + Y), (.95 + e, 1.095 + Y), (1.7 + e, 1.07 + Y), (4.0, 1.0 + Y)], dict(ws=ws, rw=rw, xb=.905, xr=.765, roof=[(bk, 1.735 + Y), (.1 + e, 1.772 + Y), (.5 + e, 1.745 + Y)]),
        nose=[(.36 + Y, .12), (.55 + Y, .04), (.75 + Y, .02), (.95 + Y, .03), (1.05 + Y, .06)], tail=[(y, 4 + bk) for y in (.2, .8, 1.3)], wr=wr, ar=ar, axf=a, axr=a, sec=((.40, .06), (.55, .02), (.75, 0), (.95, 0), (1.1, .012), (1.22, .04)), sill=.46, bot=(.58, .52), rs=.035, bow=(.05, .01), rc=(.06, .04), plan=(.955, 1, .97))
    gl, dr = cabin_panels(sh, by, 1.77, doors, sill=.50, glassq=False, rgx=.15, rgb=by + .05, rgt=1.75); dr[0].poly = dr[0].poly
    hl = rect(.62, .87, .80, .97); ic = rect(.62, .87, .725, .785); gr = rect(-.60, .60, .76, .99, .015); f = 'shell.trim'; OR = trim('e8641c', .45); FR = trim('2b2d31', .3, .2); PL = trim('8f959b', .45, .6); WH = trim('e9e7e0', .45); RED = trim('c22a22', .45)
    def fit(s):
        s.seals(); s.bumper(True, .60, .20, CHR, .08, r=.4); s.grille(gr, 3, trim('6a6d72', .5, .3), .06, DARK, CHR, 1); s.lampbox('front', hl, CHR); s.lampbox('front', ic, CHR); belt(s, ws[0] - .19, doors[1] + .04, part='door.trim'); s.handle(doors[1] + .13, by - .105, CHR, .13, 'bar'); s.mirror(ws[0] - .25, by - .005, BLK, (.19, .30), 'box', .10); s.wipers(y=by - .015); s.plate(True, .60, .082); s.badge('CHEVROLET', 'front', 0, 1.03, .075); s.wheel('steel', .23, 'e9e7e0', cap=CHR)
        add = lambda m, k, p=f: s.bag.add(p, *m, **k); bx = lambda c, z, k, r=.01, p=f, R=None: add(rbox(c, z, r, R), k, p); hi = not s.lod
        for q, x in ((90, 1), (-90, -1)):
            for t, y, k, sz in (('GUINCHO', 1.06, trim('1c1c20', .4), .135), ('24 HORAS', .90, trim('e07a1f', .4), .13)): X = s.sh.at('side', (doors[0] + doors[1]) / 2 - .02, y)[0][0]; add(text(t, sz, (x * (X + .003), y, (doors[0] + doors[1]) / 2 - .02), rot(q, 'y'), .004), k, 'door' + '.trim' if x > 0 else 'door.trim') if hi and False else s.bag.add('doorR.trim' if x > 0 else 'doorL.trim', *text(t, sz, (x * (X + .003), y, (doors[0] + doors[1]) / 2 - .02), rot(q, 'y'), .004), **k) if hi else 0
        # roof: light bar stand
        bx((0, 1.905, .30 + e), (1.10, .05, .20), BLK, .02); [bx((x, 1.89, .30 + e), (.05, .06, .12), FR) for x in (-.40, .40)]
        # frame
        for x in (-.42, .42): bx((x, .74, -1.35), (.075, .17, 5.0), FR, .012)
        for z in (.7, -.4, -1.9, -2.8, -3.6): bx((0, .74, z), (.84, .10, .07), FR)
        zr = -wb / 2 + a; add(cyl((0, wr, zr), .065, 1.5, 'x', 14), FR); add(ball((0, wr, zr), (.36, .36, .40), 18), FR); add(cyl((0, .52, .1), .045, 3.0, 'z', 12), FR)
        for x in (-.60, .60): bx((x, .55, zr), (.07, .05, 1.2), FR, .01); bx((x, .60, zr), (.07, .04, .8), FR, .01)
        # mudguards, lockers, tank, steps
        for x in (-1, 1):
            m = extr([(zr + .56 * math.cos(t), wr + .52 * math.sin(t)) for t in np.linspace(.15, math.pi - .15, 16)] + [(zr + .53 * math.cos(t), wr + .49 * math.sin(t)) for t in np.linspace(math.pi - .15, .15, 16)], 'x', x * .66, x * 1.06); add(m, BLK)
            bx((x * .86, .66, -.30), (.40, .42, 1.25), OR, .02); bx((x * 1.062, .66, -.30), (.008, .34, 1.12), WH, .003); bx((x * 1.07, .72, -.30), (.02, .025, .16), CHR, .005)
            for i in range(5): bx((x * 1.068, .50, -.75 + i * .225), (.004, .035, .11), RED if i % 2 else trim('f0b41c', .5), .001)
            bx((x * .92, .36, 1.62), (.22, .03, .34), PL, .008); bx((x * .86, .37, zr - .57), (.38, .42, .012), BLK, .004)
        add(cyl((.62, .62, .80), .20, .55, 'z', 20, .03), PL); add(tube([(.42, .52, 2.4), (.50, .45, 1.4), (.55, .42, .5)], .035, 10), trim('6a5a4c', .3, .4))
        # control box behind the cab, left side
        bx((-1.02, .92, .78), (.14, .26, .34), trim('d8d4c8', .4), .015); bx((-1.095, .93, .78), (.006, .20, .28), trim('26262a', .4), .003)
        # rear cross bar with lamps
        bx((0, .60, -3.90), (2.12, .20, .07), FR, .012); [bx((x, .67, -3.80), (.08, .18, .25), FR) for x in (-.42, .42)]
        s.boxlamp((.90, .61, -3.945), (.22, .11, .03), TAIL); s.boxlamp((.70, .61, -3.945), (.14, .11, .03), IND); s.boxlamp((.55, .61, -3.945), (.12, .11, .03), REV); s.bag.pivot['plateR'] = (0, .61, -3.95); bx((0, .61, -3.945), (.40, .13, .012), trim('e9eaec', .5), .004); bx((0, .66, -3.9525), (.394, .026, .004), trim('1b3fa0', .5), .001)
        # ---- the bed
        b = 'bed.trim'; z0, z1 = -4.12, 1.02; D = 1.02; Lb = z1 - z0; mz = (z0 + z1) / 2; BD = trim('5a5f66', .38, .55)
        for x in (-.72, .72): bx((x, D - .02, mz + .12), (.70, .04, Lb - .24), BD, .004, b); add(extr([(z0 + .24, D), (z0 + .24, D - .05), (z0, D - .10), (z0, D - .085)], 'x', x - .35, x + .35), BD, b)
        bx((0, D - .035, mz + .12), (.74, .03, Lb - .24), trim('3a3d42', .3, .4), .004, b)
        n = 34 if hi else 0
        for i in range(n):
            for x in (-.72, .72): bx((x, D + .002, z0 + .36 + i * (Lb - .5) / n), (.62, .007, .03), PL, .002, b)
        for x in (-1, 1):
            bx((x * 1.10, D - .01, mz + .06), (.07, .13, Lb - .12), OR, .012, b); bx((x * .36, D - .085, mz), (.07, .09, Lb - .3), FR, .01, b)
            for i in range(9): bx((x * 1.1375, D - .01, z0 + .4 + i * .55), (.004, .05, .22), RED if i % 2 else WH, .001, b)
            for z in (-.9, -2.2, -3.4): add(lathe((x * 1.02, D + .004, z), [(.045, 0), (.045, .012), (.028, .012), (.028, 0)], 'y', 14), CHR, b)
        for i in range(6): bx((0, D - .075, z0 + .5 + i * .85), (2.1, .06, .07), FR, .008, b)
        # headboard and winch
        for x in (-1.05, -.35, .35, 1.05): bx((x, D + .33, z1 - .04), (.06, .66, .06), OR, .012, b)
        for y in (.30, .64): bx((0, D + y, z1 - .04), (2.16, .06, .06), OR, .012, b)
        for i in range(12 if hi else 0): bx((-1.0 + i * 2 / 11, D + .47, z1 - .04), (.014, .30, .014), FR, .003, b)
        bx((0, D + .05, z1 - .30), (.62, .06, .34), FR, .01, b); [bx((x, D + .16, z1 - .30), (.035, .24, .26), OR, .01, b) for x in (-.26, .26)]; add(cyl((0, D + .17, z1 - .30), .045, .50, 'x', 14), PL, b); add(cyl((0, D + .17, z1 - .30), .082, .36, 'x', 18), trim('8a8274', .35, .5), b); bx((.40, D + .16, z1 - .30), (.22, .16, .18), trim('d8b01c', .4), .02, b)
        if hi: s.bag.add(b, *text('GUINCHO DA VILA', .17, (0, D + .47, z1 - .066), rot(180, 'y'), .006), **WH); s.bag.add(b, *text('SEMPRE ALGUÉM TE PUXA', .062, (0, D - .012, z0 + .14), rot(180, 'y') @ rot(0, 'x'), .003), **WH) if False else 0
        s.bag.pivot['bed'] = HINGE
    sh.two = lambda X, N: (X[:, 1] < .82).astype(float)
    k = spec(sh, gl, dr, [], fit, wb, wr, ar, [lp('hl', 'front', hl, HEADR), lp('ic', 'front', ic, IND), Panel('gr', 'front', gr, 'hole'), Panel('hood', 'top', lidpoly(sh, 1.06 + e, .84, .82))], axf=a, axr=a, belt=by - .005, p5=ws[0] - .03, cabz=(ws[0], bk + .06), bench=[], wstop=1.785, nofloor=True, uy=.26, piv=dict(hood=(0, float(sh.deck(1.06 + e)) + .01, 1.06 + e), bed=HINGE), paint=('f1efe8', 'e8641c'),
        lines=[('side', [(z, .82) for z in np.linspace(bk + .02, 3.95, 50)]), ('front', [(x, .82) for x in np.linspace(0, W - .03, 12)])], int=dict(style='80', cloth='5a3a30', door='4a3a34', dash='2a2624', swr=.22, sz=.82))
    return k
TRUCKS = dict(guincho=guincho)
