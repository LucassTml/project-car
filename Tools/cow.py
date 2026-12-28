"""Zebu cow (own model), standing and grazing. blender -b --factory-startup --python Tools/cow.py -- <preview folder>"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from bx import *
HIDE, DARK, HORN = 'C=eee7d8;s=.2', 'C=4a4038;s=.25', 'C=8b7a5e;s=.4'
def blob(parts, name, m, ratio):
    os_ = [ball('b', c, sz, mat(m), rot=(rx, 0, 0), seg=14) for c, sz, rx in parts]; q = join(os_, name); d = q.modifiers.new('r', 'REMESH'); d.mode = 'VOXEL'; d.voxel_size = .035; apply(q); d = q.modifiers.new('s', 'SMOOTH'); d.factor = .5; d.iterations = 9; apply(q)
    d = q.modifiers.new('d', 'DECIMATE'); d.ratio = ratio; apply(q); q.data.materials.clear(); q.data.materials.append(mat(m)); return shade(q, 75)
def cow(name, graze):
    reset(); P = [((0, .62, 1.06), (.60, .74, .66), 0), ((0, .1, 1.0), (.66, 1.15, .74), 0), ((0, -.45, 1.04), (.54, .72, .78), 0), ((0, -.5, 1.42), (.26, .46, .36), 0), ((0, -.6, .74), (.14, .5, .42), 0)]
    neck = [(-.72, 1.14), (-.9, .98), (-1.05, .78), (-1.16, .56)] if graze else [(-.72, 1.2), (-.88, 1.32), (-1.02, 1.42), (-1.12, 1.48)]
    for i, (y, z) in enumerate(neck): P.append(((0, y, z), (.32 - i * .02, .42, .48 - i * .05), 0))
    hy, hz = neck[-1]; dy, dz = (-.10, -.17) if graze else (-.17, -.10); a = 60 if graze else 30
    P += [((0, hy + dy * .4, hz + dz * .4), (.25, .36, .27), a), ((0, hy + dy * 1.4, hz + dz * 1.4), (.19, .34, .2), a)]
    for s_ in (-1, 1): P += [((s_ * .17, -.52, .8), (.24, .3, .56), 0), ((s_ * .18, .74, .84), (.26, .42, .66), 0)]
    blob(P, 'body', HIDE, .055)
    nose = (0, hy + dy * 2.2, hz + dz * 2.2); ball('nose', nose, (.16, .15, .14), mat(DARK), seg=10)
    for s in (-1, 1):
        ball('ear', (s * .2, hy + .06, hz + .06), (.26, .07, .12), mat(HIDE), rot=(0, s * 25, 0), seg=8); tube('horn', [(s * .07, hy + .05, hz + .08), (s * .15, hy + .06, hz + .2), (s * .14, hy + .03, hz + .31)], .025, mat(HORN), res=5); ball('eye', (s * .108, hy + dy * .7, hz + dz * .55 + .03), (.035, .05, .05), mat(DARK), seg=8)
        for y in (-.54, .8):
            cyl('leg', (s * .17, y, .46), .06, .4, mat(HIDE), sides=8, r2=.1); ball('knee', (s * .17, y, .28), (.14, .14, .16), mat(HIDE), seg=8); cyl('shin', (s * .17, y, .16), .045, .26, mat(HIDE), sides=8, r2=.055); cyl('hoof', (s * .17, y - .01, .04), .07, .09, mat(DARK), sides=8, r2=.055)
    tube('tail', [(0, .96, 1.25), (0, 1.04, 1.1), (0, 1.04, .6)], .022, mat(HIDE), res=5); ball('tuft', (0, 1.04, .5), (.09, .09, .24), mat(DARK), seg=8)
    print('COW', name, tris()); preview(os.path.join(sys.argv[-1], name + '.png'), view=(1, -.9, .45), size=(500, 380), samples=12); bake_ao(.6, 24); export('world/' + name)
cow('cow', False); cow('cow2', True)
