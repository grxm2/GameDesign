"""Stage 3 Starlight Observatory, detailed pass (keeps file / mesh names / sizes of starlight.py).
usage: mayapy -I starlight2.py <pipeline_dir> <out_dir>
Style: low-poly flat, rounded bevels; floating moonstone, tiered hexagons, silver trim, inlaid glow lines,
layered floating-rock undersides, crystal clusters at the feet."""
import sys, json, random
from math import sin, cos, pi, atan2, hypot
from pathlib import Path

PIPE, OUT = sys.argv[1], Path(sys.argv[2])
sys.path.insert(0, PIPE)
import build, rounded
import rounded_collection as rc
cmds = build.cmds
rc.ROOT = OUT
rounded.sg = rc.shader
cmds.loadPlugin("fbxmaya", quiet=True)
TAU = 2 * pi

DEEP, DEEP2, STONE, STONE2, FACET, CAP, CAP2 = "3E435F", "4A4F6E", "616B92", "6C7599", "858BAE", "A7A6CE", "B6B5D8"
RECESS = "3A4066"
SILVER, SILVER2 = "C9CEDF", "AEB4C8"
CYAN, VIOLET, PALE, WARM = "7ADBEF_emit", "AE8CFA_emit", "D0FAFF_emit", "FFF4C9_emit"
VEIL, VEIL2 = "9CCFE8_veil", "AE8CFA_veil"
GOLD = "E8BC69"
records = []


# ------------------------------------------------------------------ helpers
def prism(m, x, y, z, r, h, colors, n=6, phase=pi / 6, bevel=.04, sx=1., sz=1.):
    b = min(bevel, h / 3, r / 4)
    m.oval(x, y, z, [(0, (r - b) * sx, (r - b) * sz, 0, 0), (b, r * sx, r * sz, 0, 0),
                     (h - b, r * sx, r * sz, 0, 0), (h, (r - b) * sx, (r - b) * sz, 0, 0)], colors, n, phase)


def poly_pts(x, y, z, r, n, phase, sx=1., sz=1.):
    return [(x + r * sx * sin(phase + TAU * i / n), y, z + r * sz * cos(phase + TAU * i / n)) for i in range(n)]


def outline(m, pts, radius, color, closed=True, n=4):
    p = list(pts) + ([pts[0]] if closed else [])
    m.tube(p, [radius] * len(p), color, n)


def ring(m, x, y, z, r, radius, color, n=6, phase=pi / 6, sx=1., sz=1.):
    outline(m, poly_pts(x, y, z, r, n, phase, sx, sz), radius, color)


def circle_xy(m, x, y, z, r, radius, color, n=16, a0=0., a1=TAU, closed=True):
    pts = [(x + r * cos(a0 + (a1 - a0) * i / n), y + r * sin(a0 + (a1 - a0) * i / n), z) for i in range(n + (0 if closed else 1))]
    outline(m, pts, radius, color, closed)


def underside(m, x, y, z, rx, rz, depth, colors, rng, n=7, tip=.12):
    """Layered floating-rock body hanging below y (tapers to a blunt tip)."""
    levels = []
    for k, f in enumerate((1.0, .92, .74, .5, tip)):
        hy = -depth * (0, .2, .5, .8, 1.0)[k]
        j = 1 + rng.uniform(-.05, .05) if 0 < k < 4 else 1
        levels.append((hy, rx * f * j, rz * f * j, rng.uniform(-.06, .06) * rx * (k > 0), rng.uniform(-.06, .06) * rz * (k > 0)))
    levels.reverse()
    m.oval(x, y, z, levels, colors, n, rng.uniform(0, TAU), True)


def cluster(m, x, y, z, s, rng, palette=("7ADBEF", PALE), count=3):
    for i in range(count):
        t = rng.uniform(0, TAU)
        d = s * (.0 if i == 0 else rng.uniform(.25, .45))
        m.gem(x + d * cos(t), y, z + d * sin(t), s * (.5 if i == 0 else .32), s * (1.25 if i == 0 else rng.uniform(.6, .9)),
              list(palette), (cos(t) if i else 0) * .12 * s, i + rng.random())


def ticks(m, x, y, z, r, count, color, w=.05, l=.12, h=.012, phase=0.):
    for i in range(count):
        t = phase + TAU * i / count
        m.box(x + r * sin(t), y, z + r * cos(t), w, h, l, color, .004, t)


def emblem(m, kind, cx, cy, cz, s, color, flat=False, r=None):
    """Glyph made of tubes. flat: lies in xz (on a tile); else stands in xy facing +z."""
    r = r or s * .075
    P = (lambda u, v: (cx + u, cy, cz - v)) if flat else (lambda u, v: (cx + u, cy + v, cz))
    if kind == "Crescent":
        outer = [P(s * cos(a), s * sin(a)) for a in [pi * .35 + i * pi * 1.3 / 12 for i in range(13)]]
        m.tube(outer, [r * (.35 + .75 * sin(pi * i / 12)) for i in range(13)], color, 5)
        inner = [P(s * .38 + s * .6 * cos(a), s * .6 * sin(a)) for a in [pi * .5 + i * pi / 10 for i in range(11)]]
        m.tube(inner, [r * (.25 + .4 * sin(pi * i / 10)) for i in range(11)], color, 4)
    elif kind == "Star":
        pts = []
        for i in range(11):
            rad = s if i % 2 == 0 else s * .42
            a = pi / 2 + TAU * i / 10
            pts.append(P(rad * cos(a), rad * sin(a)))
        m.tube(pts, [r] * 11, color, 4)
        m.tube([P(0, 0), P(0, .001)], [r * 1.6, r * 1.6], color, 6)
    elif kind == "Sun":
        m.tube([P(s * .46 * cos(TAU * i / 14), s * .46 * sin(TAU * i / 14)) for i in range(15)], [r] * 15, color, 4)
        m.tube([P(0, 0), P(0, .001)], [s * .2, s * .2], color, 8)
        for i in range(8):
            a = TAU * i / 8 + pi / 8
            m.tube([P(s * .64 * cos(a), s * .64 * sin(a)), P(s * (1 if i % 2 else .86) * cos(a), s * (1 if i % 2 else .86) * sin(a))], [r, r * .4], color, 4)
    elif kind == "Wave":
        for row in (-.32, .0, .32):
            pts = [P(-s + 2 * s * i / 14, s * row + s * .17 * sin(TAU * i / 14 * 1.5)) for i in range(15)]
            m.tube(pts, [r * (.5 + .5 * sin(pi * i / 14)) for i in range(15)], color, 4)
    elif kind == "Eye":
        top = [P(s * cos(a), s * .5 * sin(a)) for a in [i * pi / 10 for i in range(11)]]
        bot = [P(s * cos(a), -s * .5 * sin(a)) for a in [i * pi / 10 for i in range(11)]]
        m.tube(top, [r] * 11, color, 4)
        m.tube(bot, [r] * 11, color, 4)
        m.tube([P(s * .28 * cos(TAU * i / 10), s * .28 * sin(TAU * i / 10)) for i in range(11)], [r * .8] * 11, color, 4)
        m.tube([P(0, 0), P(0, .001)], [s * .12, s * .12], color, 6)


def tiered_pad(a, rx, top_color, glyph, glyph_color, marks=0, accent=SILVER, crystals=True):
    """Hex pad: deep base, trimmed tier, and a pressable Top (pivot at its foot)."""
    rng = a.rng
    b = a.part("Base")
    prism(b, 0, 0, 0, rx, .12, [DEEP, DEEP2])
    prism(b, 0, .12, 0, rx * .9, .1, [STONE, STONE2], phase=pi / 6)
    ring(b, 0, .225, 0, rx * .885, .022, accent)
    ticks(b, 0, .222, 0, rx * .8, 18, FACET, .05, .1, .01, pi / 18)
    for i in range(6):                       # corner studs with tiny crystals
        t = pi / 6 + TAU * i / 6
        px, pz = rx * .97 * sin(t), rx * .97 * cos(t)
        b.cyl(px, .1, pz, .07, .06, [SILVER2], 6)
        if crystals and i % 2 == 0:
            b.gem(px * 1.03, .02, pz * 1.03, .12, .26 + rng.uniform(0, .08), ["7ADBEF", PALE], .03, i)
    top = a.part("Top", (0, .22, 0))
    prism(top, 0, .22, 0, rx * .74, .1, [top_color, FACET], phase=0)
    prism(top, 0, .32, 0, rx * .6, .018, [RECESS], phase=0, bevel=.006)
    ring(top, 0, .325, 0, rx * .66, .016, SILVER2, phase=0)
    if glyph:
        emblem(top, glyph, 0, .345, 0, rx * .36, glyph_color, flat=True)
    for k in range(marks):
        ang = pi + (k - (marks - 1) / 2) * .42
        x, z = rx * .52 * sin(ang), rx * .52 * cos(ang)
        prism(top, x, .32, z, .085, .05, [GOLD, "F2CF86"], phase=0, bevel=.01)
    return b, top


def asset(name):
    return build.Asset(name, "Sanctuary")


def export(a):
    rc.new_scene()
    group, nodes = rc.geometry(a)
    rec = rc.export_fbx(a, group, nodes)
    records.append(rec)
    print("EXPORT", rec["file"], rec["triangles"], rec["bounds_m"], flush=True)


# ================================================================ MoonCrystal (landmark)
a = asset("MoonCrystal")
rng = a.rng
b = a.part("Base")
prism(b, 0, .3, 0, 1.5, .22, [DEEP, DEEP2])
prism(b, 0, .52, 0, 1.28, .2, [STONE, STONE2], phase=0)
prism(b, 0, .72, 0, 1.0, .18, [FACET, CAP], phase=pi / 6)
ring(b, 0, .53, 0, 1.47, .03, SILVER)
ring(b, 0, .9, 0, .98, .025, SILVER2)
ring(b, 0, .73, 0, 1.25, .02, CYAN, phase=0)
ticks(b, 0, .905, 0, .82, 12, PALE, .05, .14, .01)
underside(b, 0, .3, 0, 1.45, 1.35, 1.6, [DEEP, STONE, DEEP2, STONE2], rng, 8)
for i in range(6):
    t = TAU * i / 6
    cluster(b, 1.2 * cos(t), .52, 1.2 * sin(t), .55 if i % 2 else .4, rng, ("7ADBEF", PALE) if i % 2 else ("AE8CFA", "EAD1FF_emit"), 2)
c = a.part("Crystal", (0, 3.6, 0))
c.oval(0, 1.0, 0, [(0, .02, .02, 0, 0), (.9, .62, .62, 0, 0), (3.3, .72, .72, 0, 0), (4.4, .02, .02, 0, 0)],
       ["D0FAFF_emit", "9FE6F5", "C9F2FF_emit", "7ADBEF"], 6, 0)
for i in range(4):
    t = TAU * i / 4 + .5
    c.oval(.78 * cos(t), 1.3 + .2 * i, .78 * sin(t), [(0, .02, .02, 0, 0), (.35, .24, .24, 0, 0), (1.1, .27, .27, .08 * cos(t), .08 * sin(t)), (1.7, .01, .01, .18 * cos(t), .18 * sin(t))],
           ["AE8CFA", "EAD1FF_emit"] if i % 2 else ["7ADBEF", PALE], 6, t)
h = a.part("Halo", (0, 3.6, 0))
for k, (rr, yy, col) in enumerate(((1.45, 3.6, SILVER), (1.25, 3.75, SILVER2))):
    outline(h, [(rr * cos(TAU * i / 32), yy + .1 * sin(TAU * i / 8) * (1 if k else -1), rr * sin(TAU * i / 32)) for i in range(32)], .045 - k * .012, col, True, 6)
for i in range(8):
    t = TAU * i / 8
    h.gem(1.45 * cos(t), 3.5, 1.45 * sin(t), .14, .28, [PALE] if i % 2 else ["AE8CFA", "EAD1FF_emit"], 0, i)
export(a)

# ================================================================ ShadeTile
a = asset("ShadeTile")
s = a.part("Tile_Solid")
s.box(0, 0, 0, 1.96, .1, .94, DEEP, .04)
s.box(0, .1, 0, 1.92, .08, .9, STONE2, .03)
s.box(0, .18, 0, 1.8, .035, .8, CAP, .012)
outline(s, [(-.93, .2, -.44), (.93, .2, -.44), (.93, .2, .44), (-.93, .2, .44)], .022, SILVER2)
prism(s, 0, .214, 0, .26, .01, [FACET], phase=0, bevel=.003)
ring(s, 0, .222, 0, .32, .014, CYAN, phase=0)
for sx in (-1, 1):
    ring(s, sx * .62, .222, 0, .18, .01, CYAN, n=6, phase=0)
    s.tube([(sx * .34, .222, 0), (sx * .44, .222, 0)], [.01, .01], CYAN, 4)
    for sz in (-1, 1):
        s.cyl(sx * .85, .2, sz * .36, .045, .035, [PALE], 6)
for x in (-.6, 0, .6):
    s.box(x, -.12, 0, .26, .12, .26, STONE, .03, .4)
g = a.part("Tile_Ghost")
g.box(0, .06, 0, 1.94, .16, .92, VEIL, .03)
outline(g, [(-.93, .225, -.44), (.93, .225, -.44), (.93, .225, .44), (-.93, .225, .44)], .016, PALE)
ring(g, 0, .225, 0, .32, .01, "BFEAF7_emit", phase=0)
for sx in (-1, 1):
    ring(g, sx * .62, .225, 0, .18, .008, "BFEAF7_emit", phase=0)
export(a)

# ================================================================ MoonLedge_Segment A/B/C (2.4 x 2.42 x 2.0; tiled by Unity)
for v in "ABC":
    a = asset("MoonLedge_Segment_" + v)
    rng = random.Random("ledge" + v)
    m = a.part("Ledge_Stone")
    t = a.part("Ledge_Top")
    d = .985
    # top slab, silver trim, inlaid rune line
    t.box(0, 2.16, 0, 2.4, .2, 2 * d, CAP2, .05)
    t.box(0, 2.36, 0, 2.28, .06, 2 * d - .1, CAP, .02)
    for sx in (-1, 1):
        t.box(sx * 1.13, 2.36, 0, .1, .07, 2 * d - .06, SILVER, .015)
        for zz in (-.6, 0, .6):
            t.cyl(sx * 1.13, 2.43, zz, .035, .015, [PALE], 6)
    t.tube([(0, 2.425, -d + .08), (0, 2.425, -.3)], [.018, .018], CYAN, 4)
    t.tube([(0, 2.425, .3), (0, 2.425, d - .08)], [.018, .018], CYAN, 4)
    ring(t, 0, 2.425, 0, .28, .016, CYAN, phase=0)
    ring(t, 0, 2.425, 0, .14, .012, PALE, n=4, phase=0)
    # body: layered moonstone strata that taper into a floating rock
    for k, (y0, hh, f) in enumerate(((1.62, .54, .98), (1.06, .58, .93), (.5, .58, .86))):
        jx, jz = rng.uniform(-.05, .05), rng.uniform(-.03, .03)
        m.oval(jx, y0, jz, [(0, 1.12 * f, .93 * f, 0, 0), (.05, 1.17 * f, .96 * f, 0, 0), (hh - .05, 1.17 * f, .96 * f, 0, 0), (hh, 1.12 * f, .93 * f, 0, 0)],
               [[DEEP2, STONE], [STONE, STONE2], [DEEP, DEEP2]][k], 8, pi / 8, True)
        for sz in (-1, 1):   # glow seams on the end faces, where the columns meet
            m.box(jx, y0 + hh * .45, jz + sz * .875 * f, .78 * f, .05, .02, VIOLET if k == 1 else CYAN, .004)
    underside(m, 0, .5, 0, 1.0, .8, 1.3 + rng.uniform(0, .4), [DEEP, STONE, DEEP2], rng, 7)
    # crystals sprouting from the flanks, a few rune ticks
    for side in (-1, 1):
        if rng.random() < .8:
            cluster(m, side * 1.05, .5 + rng.uniform(0, .5), rng.uniform(-.5, .5), .42, rng,
                    ("7ADBEF", PALE) if side > 0 else ("AE8CFA", "EAD1FF_emit"), 3)
    for k in range(2):
        m.box(rng.uniform(-.5, .5), -1.0 - .3 * k, rng.uniform(-.6, .6), .34, .24, .34, STONE, .05, rng.uniform(0, pi))
    export(a)

# ================================================================ mirror pads
a = asset("MirrorBase_Heavy")
tiered_pad(a, 1.2, STONE2, "Crescent", CYAN, marks=3)
export(a)
a = asset("MirrorBase_Giant")
b, top = tiered_pad(a, 1.3, STONE2, None, None, marks=0, accent=GOLD)
emblem(top, "Star", 0, .345, .3, .22, "EAD1FF_emit", flat=True)
for sx, zz in ((-.3, -.12), (.3, -.28)):          # giant footprints set into the recess
    top.oval(sx, .335, zz, [(0, .13, .24, 0, 0), (.012, .12, .22, 0, 0)], "E8BC69_emit", 12)
    for k in range(4):
        top.cyl(sx + (k - 1.5) * .07, .335, zz - .31, .035, .012, ["E8BC69_emit"], 6)
export(a)
a = asset("MoonPlate")                               # generic weight plate for this stage (wind harp, vent)
tiered_pad(a, 1.0, STONE2, "Wave", CYAN, marks=0)
export(a)

# ================================================================ MirrorPerch_Feather (top at y 0.19, pad on the -z half)
a = asset("MirrorPerch_Feather")
rng = a.rng
p = a.part("Perch")
prism(p, 0, -.14, 0, 2.1, .2, [STONE, STONE2], n=8, phase=pi / 8, sx=1.05, sz=.76)
prism(p, 0, .06, 0, 1.98, .13, [CAP, CAP2], n=8, phase=pi / 8, sx=1.05, sz=.76)
ring(p, 0, .19, 0, 1.96, .025, SILVER, n=8, phase=pi / 8, sx=1.05, sz=.76)
ring(p, 0, .19, .8, .62, .016, CYAN, phase=0)
underside(p, 0, -.14, 0, 2.15, 1.55, 1.9, [DEEP, STONE, DEEP2, STONE2], rng, 9)
for i in range(5):
    t = TAU * i / 5 + .3
    p.box(2.6 * cos(t), -.6 - .25 * (i % 3), 1.9 * sin(t), .42, .3, .42, STONE2, .06, t)
for side in (-1, 1):                                  # crystal "feather" fins
    for k in range(3):
        p.gem(side * (1.95 - .1 * k), .1, -.9 + .9 * k, .2, .55 + .2 * (k == 1), ["7ADBEF", PALE], side * .22, k)
top = a.part("Top", (0, .19, -.7))
prism(top, 0, .19, -.7, .82, .08, [FACET, CAP], phase=0)
prism(top, 0, .27, -.7, .66, .015, [RECESS], phase=0, bevel=.005)
ring(top, 0, .275, -.7, .72, .014, SILVER2, phase=0)
emblem(top, "Sun", 0, .29, -.7, .36, PALE, flat=True)
export(a)

# ================================================================ LightBridge (6 segments, top at y 0)
a = asset("LightBridge")
for i in range(6):
    z0 = -2.5 + i
    seg = a.part("Segment_%02d" % (i + 1))
    seg.box(0, -.3, z0, 1.94, .24, .97, VEIL, .03)
    seg.box(0, -.06, z0, 1.86, .05, .9, "C9F2FF_emit", .012)
    ring(seg, 0, -.008, z0, .22, .01, PALE, n=4, phase=0)
    for sx in (-1, 1):
        seg.box(sx * .99, -.36, z0, .09, .38, .97, SILVER, .02)
        seg.box(sx * 1.0, .0, z0 + .42, .08, .7, .08, SILVER2, .015)             # rail post
        seg.gem(sx * 1.0, .7, z0 + .42, .1, .18, [PALE], 0, i)
        seg.tube([(sx * 1.0, .62, z0 - .5), (sx * 1.0, .66, z0), (sx * 1.0, .62, z0 + .5)], [.02] * 3, "BFEAF7_emit", 4)
export(a)

# ================================================================ StarChart (frame + read plate at +z 1.7)
a = asset("StarChart")
rng = a.rng
f = a.part("Frame")
prism(f, 0, 0, 0, .78, .14, [DEEP, DEEP2])
prism(f, 0, .14, 0, .62, .12, [STONE, STONE2], phase=0)
ring(f, 0, .265, 0, .6, .02, SILVER, phase=0)
f.oval(0, .26, 0, [(0, .17, .17, 0, 0), (.85, .12, .12, 0, 0), (.95, .16, .16, 0, 0)], [SILVER2, SILVER], 6, 0)   # post
for side in (-1, 1):                                    # crescent arms holding the panel
    arm = [(side * (.15 + .75 * sin(a0)), .95 + .55 * (1 - cos(a0)), 0) for a0 in [i * pi / 2 / 8 for i in range(9)]]
    f.tube(arm, [.05 - .002 * i for i in range(9)], SILVER, 6)
cy = 2.05
panel = [(1.18 * sin(TAU * i / 6), cy + 1.0 * cos(TAU * i / 6)) for i in range(6)]
f.add([(x, y, zz) for zz in (-.07, .07) for x, y in panel],
      [tuple(range(6))[::-1], tuple(range(6, 12))] + [(i, (i + 1) % 6, 6 + (i + 1) % 6, 6 + i) for i in range(6)], ["343B60", "343B60"] + [STONE] * 6)
outline(f, [(x, y, .09) for x, y in panel], .055, SILVER, True, 6)
outline(f, [(.95 * x, cy + .95 * (y - cy), .085) for x, y in panel], .022, SILVER2)
stars = [(-.75, 2.62), (-.4, 2.78), (-.05, 2.6), (.35, 2.8), (.72, 2.58), (-.6, 1.35), (0, 1.25), (.62, 1.38)]
for (x, y), (x2, y2) in zip(stars[:4], stars[1:5]):
    f.tube([(x, y, .08), (x2, y2, .08)], [.008, .008], "8FA3D8", 4)
for x, y in stars:
    f.tube([(x, y, .08), (x, y, .09)], [.03, .03], PALE, 6)
for i in range(4):                                     # four glyph sockets
    sx = .84 - .56 * i
    f.oval(sx, cy - .1, .07, [(0, .02, .02, 0, 0), (.001, .21, .21, 0, 0)], RECESS, 12)
    circle_xy(f, sx, cy - .1, .1, .22, .022, SILVER2, 16)
    f.tube([(sx, cy - .36, .09), (sx, cy - .3, .09)], [.015, .015], CYAN, 4)
f.tube([(-.25, cy + 1.05, 0), (0, cy + 1.25, 0), (.25, cy + 1.05, 0)], [.04, .05, .04], SILVER, 6)   # crest
f.gem(0, cy + 1.18, 0, .16, .34, ["7ADBEF", PALE], 0, 1)
for i in range(3):
    cluster(f, -.6 + .6 * i + rng.uniform(-.1, .1), .0, -.62, .3, rng, ("AE8CFA", "EAD1FF_emit") if i == 1 else ("7ADBEF", PALE), 2)
f.tube([(0, .02, .78), (0, .02, 1.0)], [.02, .02], CYAN, 4)          # inlay running to the read plate
rb = a.part("ReadPlate_Base")
prism(rb, 0, 0, 1.7, .95, .1, [DEEP, DEEP2])
prism(rb, 0, .1, 1.7, .85, .06, [STONE, STONE2], phase=0)
ring(rb, 0, .165, 1.7, .84, .018, SILVER, phase=0)
ticks(rb, 0, .163, 1.7, .74, 12, FACET, .04, .09, .01)
top = a.part("Top", (0, .16, 1.7))
prism(top, 0, .16, 1.7, .66, .08, [CAP, FACET], phase=pi / 6)
prism(top, 0, .24, 1.7, .52, .014, [RECESS], phase=pi / 6, bevel=.005)
emblem(top, "Eye", 0, .262, 1.7, .32, CYAN, flat=True)
export(a)

# ================================================================ glyph icons + tiles
for kind in ("Crescent", "Star", "Sun", "Wave"):
    col = PALE if kind == "Sun" else "EAD1FF_emit" if kind == "Star" else CYAN
    a = asset("Glyph_" + kind)
    emblem(a.part("Icon"), kind, 0, 0, 0, .16, col)
    export(a)
    a = asset("GlyphTile_" + kind)
    tiered_pad(a, .82, STONE2, kind, col, crystals=False)
    export(a)

# ================================================================ StarWaygate (exit, also used lit as the arrival gate)
a = asset("StarWaygate")
rng = a.rng
f = a.part("Frame")
acy = 3.0
for side in (-1, 1):
    x = side * 1.42
    prism(f, x, 0, 0, .52, .18, [DEEP, DEEP2])
    prism(f, x, .18, 0, .42, .14, [STONE, STONE2], phase=0)
    ring(f, x, .325, 0, .41, .018, SILVER, phase=0)
    for k in range(4):                                  # floating hex column drums
        y0 = .4 + k * .66
        prism(f, x, y0, 0, .3 - .015 * k, .56, [STONE2, FACET] if k % 2 else [STONE, STONE2], n=6, phase=0, bevel=.05)
        ring(f, x, y0 + .58, 0, .2, .012, CYAN if k % 2 else VIOLET, phase=0)
        f.box(x, y0 + .2, .26 - .01 * k, .06, .18, .02, PALE, .005)
    cluster(f, x + side * .45, .0, .25, .32, rng, ("7ADBEF", PALE) if side > 0 else ("AE8CFA", "EAD1FF_emit"), 3)
nblocks = 9
for i in range(nblocks):                                # segmented arch with gaps of light
    a0 = pi * i / nblocks + .015
    a1 = pi * (i + 1) / nblocks - .015
    build.arch_block(f, 0, acy, 0, 1.24, 1.62, a0, a1, .56, [STONE, STONE2, FACET][i % 3])
    am = (a0 + a1) / 2
    f.box(1.43 * cos(am), acy + 1.43 * sin(am), .29, .05, .05, .02, PALE, .004, 0)
circle_xy(f, 0, acy, .3, 1.43, .02, SILVER, 24, 0, pi, closed=False)
circle_xy(f, 0, acy, .3, 1.22, .014, SILVER2, 24, 0, pi, closed=False)
f.gem(0, acy + 1.58, 0, .3, .62, ["7ADBEF", PALE], 0, 0)          # keystone crystal
f.gem(-.22, acy + 1.55, .05, .16, .34, ["AE8CFA", "EAD1FF_emit"], -.08, 1)
f.gem(.22, acy + 1.55, -.05, .16, .34, ["AE8CFA", "EAD1FF_emit"], .08, 2)
for i, ang in enumerate((pi * .82, pi * .62, pi * .38, pi * .18)):
    x, y = 1.43 * cos(ang), acy + 1.43 * sin(ang)
    st = a.part("Star_%d" % (i + 1))
    emblem(st, "Star", x, y, .33, .17, SILVER2)
    emblem(a.part("StarLit_%d" % (i + 1)), "Star", x, y, .36, .2, WARM)
sf = a.part("Surface")
outline_pts = [(-1.13, .35)] + [(1.2 * cos(pi - pi * i / 16), acy + 1.2 * sin(pi - pi * i / 16)) for i in range(17)] + [(1.13, .35)]
nb = len(outline_pts)
sf.add([(x, y, zz) for zz in (-.02, .02) for x, y in outline_pts], [tuple(range(nb)), tuple(range(nb, 2 * nb))[::-1]], [VEIL2, VEIL2])
for k in range(3):
    circle_xy(sf, 0, 2.0, .04, .35 + .3 * k, .02, "EAD1FF_emit", 18)
export(a)

# ================================================================ WindHarp
a = asset("WindHarp")
rng = a.rng
f = a.part("Frame")
prism(f, 0, 0, 0, .72, .12, [DEEP, DEEP2], sz=.5)
prism(f, 0, .12, 0, .6, .1, [STONE, STONE2], phase=0, sz=.5)
ring(f, 0, .225, 0, .58, .016, SILVER, phase=0, sz=.5)
for k, (rr, col) in enumerate(((.07, SILVER), (.035, SILVER2))):
    off = (0, 0, .07 * k)
    f.tube([(-.6, .2, off[2]), (-.72, 1.2, off[2]), (-.5, 2.2, off[2]), (0, 2.58, off[2]), (.5, 2.2, off[2]), (.72, 1.2, off[2]), (.6, .2, off[2])],
           [rr * 1.2, rr * 1.3, rr * 1.15, rr, rr * 1.15, rr * 1.3, rr * 1.2], col, 6)
f.tube([(-.62, .5, 0), (.62, .5, 0)], [.04, .04], SILVER2, 6)
for side in (-1, 1):
    f.gem(side * .72, 1.2, .02, .1, .22, [PALE], 0, side)
emblem(f, "Crescent", 0, 2.62, 0, .18, PALE)
cluster(f, .45, .0, .25, .28, rng, ("7ADBEF", PALE), 2)
st = a.part("Strings", (0, 1.2, 0))
for i in range(7):
    x = -.45 + .15 * i
    st.tube([(x, .52, 0), (x, 2.15 - abs(x) * 1.0, 0)], [.014, .014], CYAN, 4)
export(a)

(OUT / "manifest_starlight2.json").write_text(json.dumps(records, indent=1), encoding="utf-8")
build.maya.standalone.uninitialize()
