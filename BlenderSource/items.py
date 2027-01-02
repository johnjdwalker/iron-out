"""Everything you can build. Each item is made of parts that already sit where they belong.
blender -b --python items.py -- Shield Hammer ...      (no names = all)
Points to weld, wire and grind are written to items/<name>.json for Unity."""
import sys, os, math, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ironlib import *
import dummy as DM        # the gloves are shaped around the gorilla's own hand

INFO = os.path.normpath(os.path.join(HERE, "..", "Assets", "Art", "Resources", "Items"))
STEEL, DARK, PAINT, PAINT2, WOOD, LEATHER, RUBBER, GOLD, CLOTH, GLOW, BLACK, COPPER, GLASS = "Steel DarkSteel Paint Paint2 Wood Leather Rubber Gold Cloth Glow Black Copper Glass".split()

class Item:
    def __init__(s, name, title, **kw): s.d = dict(name=name, title=title, parts=[], wires=[], **kw)
    def part(s, h, name, label, weld=None, bevel=0, smooth=35, hot=False, gadget=False, base=False, terminal=None, attach=False):
        """weld: where the torch has to go. gadget: pushed in by hand, then wired."""
        ob = h if isinstance(h, bpy.types.Object) else h.build(name, smooth=smooth, bevel=bevel); ob.name = name
        V = np.array([(ob.matrix_world @ v.co)[:] for v in ob.data.vertices]); c = (V.min(0) + V.max(0)) / 2; c = [-c[0], c[2], -c[1]]
        p = dict(name=name, label=label, center=[float(x) for x in c], weld=[list(map(float, w)) for w in (weld or [])], hot=hot, gadget=gadget, base=base, attach=attach, terminal=list(map(float, terminal if terminal else c)))
        s.d["parts"].append(p); return ob
    def done(s):
        s.d['wires'] = [x for w in s.d['wires'] for x in w]
        for p in s.d['parts']: p['weld'] = [x for w in p['weld'] for x in w]     # Unity's reader has no lists inside lists
        os.makedirs(INFO, exist_ok=True); json.dump(s.d, open(os.path.join(INFO, s.d["name"] + ".json"), "w"), indent=1); export("Item_" + s.d["name"])

def ring(h, r0, r1, y, t, mat, axis="z", seg=48, bevel=.003, at=(0, 0, 0)):
    b = bevel; return h.lathe([(r0, y), (r0, y + t - b), (r0 + b, y + t), (r1 - b, y + t), (r1, y + t - b), (r1, y)], mat, seg, axis, at, closed=True)
def bolt(h, p, axis="z", r=.006, mat=STEEL, l=.004):
    d = dict(x=A(1, 0, 0), y=A(0, 1, 0), z=A(0, 0, 1)).get(axis, axis); return h.rod(p, A(*p) + A(*d) * l, r, mat, seg=6)
def prism(h, pts, z0, z1, mat, plane="xy", color=(1, 1, 1)): return h.prism(pts, z0, z1, mat, plane, color) if hasattr(h, "soft") else flat(h, pts, z0, z1, mat, plane, color)
def flat(h, pts, z0, z1, mat, plane="xy", color=(1, 1, 1)):
    """A flat outline with thickness."""
    n = len(pts); f = (lambda u, v, w: (u, v, w)) if plane == "xy" else (lambda u, v, w: (w, v, u)) if plane == "zy" else (lambda u, v, w: (u, w, v))
    V = [f(u, v, z0) for u, v in pts] + [f(u, v, z1) for u, v in pts]
    return h.put(V, [list(range(n))[::-1], list(range(n, 2 * n))] + [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)], mat, color)
def star(r, r2, n=5, turn=90): return [((r if k % 2 == 0 else r2) * math.cos(math.radians(turn + k * 180 / n)), (r if k % 2 == 0 else r2) * math.sin(math.radians(turn + k * 180 / n))) for k in range(2 * n)]
def battery(h, c, ax=(1, 0, 0)):
    a = A(*ax); c = A(*c); h.rod(c - a * .026, c + a * .026, .0115, BLACK); h.rod(c - a * .012, c + a * .020, .0121, COPPER); h.rod(c + a * .026, c + a * .031, .005, STEEL); return h
def button(h, c, axis="z", mat="Red"):
    d = dict(x=A(1, 0, 0), y=A(0, 1, 0), z=A(0, 0, 1))[axis] if isinstance(axis, str) else A(*axis); c = A(*c); h.rod(c, c + d * .007, .0135, DARK); h.rod(c + d * .007, c + d * .012, .0095, mat); return h
def coil(h, c, axis, r=.016, l=.03, n=5):
    c = A(*c); d = A(*axis); u = A(0, 1, 0) if abs(d[1]) < .9 else A(1, 0, 0); w = np.cross(d, u); h.rod(c, c + d * l, r * .55, DARK)
    return h.tube([c + d * l * t + (u * math.cos(t * n * 6.283) + w * math.sin(t * n * 6.283)) * r for t in np.linspace(.05, .95, n * 9)], .0026, COPPER, seg=5)

# ---------------------------------------------------------------- shields and thunder weapons
def Shield():
    it = Item("Shield", "STAR SHIELD", kind="shield", mass=2.6, damage=34, edge=True, colors=["Blue", "Red"])
    R = .36; dome = lambda r: .085 * (1 - (r / R) ** 2)
    def shell(r0, r1, mat, lift=0., t=.007):
        rs = np.linspace(r0, r1, 7); return [(r, dome(r) + lift) for r in rs] + [(r, dome(r) + lift - t) for r in rs[::-1]]
    h = Hard(); h.lathe(shell(.0, R, STEEL), STEEL, 64, "z"); ring(h, R - .008, R + .006, -.007, .012, STEEL, seg=64, bevel=.005); it.part(h, "Plate", "ROUND PLATE", base=True, smooth=40)
    h = Hard(); h.lathe(shell(.262, .348, PAINT, .0045), PAINT, 64, "z", closed=True); it.part(h, "OuterRing", "LARGE RING", [(0, .30, dome(.30) + .006), (0, -.30, dome(.30) + .006)], smooth=40)
    h = Hard(); h.lathe(shell(.150, .215, PAINT2, .0045), PAINT2, 64, "z", closed=True); it.part(h, "InnerRing", "SMALL RING", [(.18, 0, dome(.18) + .006), (-.18, 0, dome(.18) + .006)], smooth=40)
    h = Hard(); n = 7                                   # the star is our own: seven thin points around a raised hub
    pts = star(.135, .048, n); prism(h, pts, dome(.1) + .002, dome(.1) + .014, STEEL); ring(h, .0, .034, dome(0) - .002, .018, PAINT, seg=32); it.part(h, "Star", "STAR PLATE", [(0, .06, dome(.05) + .012)], bevel=.003)
    for s, nm in ((.075, "GripStrap"), (-.095, "ArmStrap")):
        h = Hard(); a = np.linspace(0, math.pi, 13); w = .055 if s > 0 else .07; y = [(s, -math.cos(t) * w, dome(.1) - .012 - math.sin(t) * (.052 if s > 0 else .07)) for t in a]
        for k in range(12): m = (A(*y[k]) + A(*y[k + 1])) / 2; d = A(*y[k + 1]) - A(*y[k]); h.box(m, (.030 if s > 0 else .045, np.linalg.norm(d) * 1.12, .005), LEATHER, .0015, (math.degrees(math.atan2(d[2], d[1])), 0, 0))
        for q in (-w, w): h.box((s, q, dome(.12) - .010), (.038, .022, .006), STEEL, .002); bolt(h, (s, q, dome(.12) - .013), (0, 0, -1))
        it.part(h, nm, "GRIP STRAP" if s > 0 else "ARM STRAP", [(s, -w, dome(.12) - .014), (s, w, dome(.12) - .014)])
    it.d.update(grip=[.075, 0, dome(.1) - .06], gripRot=[0, 0, 0], edgeAt=[0, R, 0], radius=R, edgeKind="round"); it.done()

def Hammer():
    it = Item("Hammer", "THUNDER HAMMER", kind="hammer", mass=5.5, damage=70, power="lightning", colors=["Silver", "Brown"])
    h = Hard(); h.rod((0, -.24, 0), (0, .15, 0), .0165, WOOD, seg=14); pts = [(.0178 * math.cos(t), -.20 + .30 * t / 62.8, .0178 * math.sin(t)) for t in np.linspace(0, 62.8, 200)]; h.tube(pts, .0042, LEATHER, seg=5); it.part(h, "Handle", "HANDLE ROD", base=True)
    h = Hard(); h.box((0, .215, 0), (.190, .118, .118), STEEL, .013)
    for x in (-.052, .052): h.box((x, .215, 0), (.014, .125, .125), DARK, .003)
    for z in (-1, 1):                                  # storm swirls, our own pattern
        for s in (-1, 1): h.tube([(s * (.006 + .0042 * t) * math.cos(t) , .215 + (.006 + .0042 * t) * math.sin(t), z * .0595) for t in np.linspace(0, 9, 40)], .0022, GOLD, seg=5)
    it.part(h, "Head", "STEEL BLOCK", [(-.03, .157, .03), (.03, .157, -.03)], hot=True)
    for s, n in ((1, "FaceR"), (-1, "FaceL")):
        h = Hard(); h.box((s * .108, .215, 0), (.036, .142, .142), STEEL, .016)
        h.box((s * .129, .215, 0), (.010, .104, .104), PAINT, .004); it.part(h, n, "HAMMER FACE", [(s * .092, .283, 0), (s * .092, .147, 0)], hot=True)
    h = Hard(); ring(h, .0165, .030, -.262, .030, STEEL, "y", 20); h.lathe([(0, -.276), (.018, -.272), (.024, -.262), (.0, -.258)], STEEL, 20); h.tube([(.0, -.27, .016), (.0, -.31, .03), (0, -.335, .012), (0, -.335, -.012), (0, -.31, -.03), (0, -.27, -.016)], .005, LEATHER, flat=2); it.part(h, "Pommel", "POMMEL", [(.018, -.24, 0)])
    h = battery(Hard(), (0, .283, .020)); h.box((0, .276, .020), (.062, .006, .030), DARK, .002); it.part(h, "Battery", "BATTERY", gadget=True, terminal=(-.03, .285, .02))
    h = button(Hard(), (0, .06, .017)); it.part(h, "Button", "BUTTON", gadget=True, terminal=(0, .078, .022))
    h = coil(Hard(), (0, .274, -.028), (0, 1, 0), .017, .034); h.rod((0, .306, -.028), (0, .316, -.028), .008, GLOW, r2=.003); it.part(h, "StormCoil", "STORM COIL", gadget=True, terminal=(.016, .28, -.028))
    it.d.update(wires=[["Battery", "Button"], ["Button", "StormCoil"]], grip=[0, -.10, 0], muzzle=[0, .32, -.028]); it.done()

def Axe():
    it = Item("Axe", "STORM AXE", kind="axe", mass=6.5, damage=82, edge=True, power="lightning", colors=["Silver", "Brown"])
    c = lambda y: A(.010 * math.sin(y * 9), y, .008 * math.cos(y * 7)); ys = np.linspace(-.42, .36, 26); h = Hard()
    for k in range(3): h.tube([c(y) + A(.0095 * math.cos(y * 22 + k * 2.09), 0, .0095 * math.sin(y * 22 + k * 2.09)) for y in np.linspace(-.42, .36, 70)], [.0115 + .002 * math.sin(i * .9 + k) for i in range(70)], WOOD, seg=7)
    it.part(h, "Handle", "TWISTED HANDLE", base=True, smooth=70)
    # blade: flat outline that thins towards the edge
    h = Hard(); N_ = 22; top = [(.045 + .135 * (t ** .8), .335 + .050 * t ** 2) for t in np.linspace(0, 1, 8)]; edge = [(.18 + .052 * math.sin(t * math.pi) + .012 * t, .385 - .30 * t) for t in np.linspace(0, 1, N_)]; bot = [(.192 - .147 * t, .085 + .125 * t ** .55) for t in np.linspace(0, 1, 8)]
    o = top + edge[1:] + bot[1:]; n = len(o); ctr = (.07, .265); V, F = [], []
    for s in (1, -1):
        b = len(V); V.append((ctr[0], ctr[1], s * .019))
        for u, v in o: V.append((ctr[0] + (u - ctr[0]) * .60, ctr[1] + (v - ctr[1]) * .66, s * .0155))
        for u, v in o: V.append((u, v, s * (.0008 if u > .17 else .011)))
        for i in range(n): j = (i + 1) % n; q = [[b, b + 1 + i, b + 1 + j], [b + 1 + i, b + 1 + n + i, b + 1 + n + j, b + 1 + j]]; F += q if s > 0 else [f[::-1] for f in q]
    m = len(V) // 2; F += [[1 + n + i, m + 1 + n + i, m + 1 + n + (i + 1) % n, 1 + n + (i + 1) % n] for i in range(n)]; h.put(V, F, STEEL)
    for z in (-1, 1): h.tube([(.075 + .07 * t, .30 - .06 * t + .02 * math.sin(t * 9), z * .0178) for t in np.linspace(0, 1, 16)], .0024, GLOW, seg=5)
    it.part(h, "Blade", "AXE BLADE", [(.040, .31, .016), (.040, .23, -.016)], hot=True, smooth=28)
    h = Hard(); h.box((-.075, .265, 0), (.10, .088, .088), STEEL, .012); h.box((-.128, .265, 0), (.022, .110, .110), DARK, .008); h.box((-.05, .265, 0), (.016, .094, .094), PAINT, .003); it.part(h, "Back", "HAMMER BACK", [(-.028, .31, 0), (-.028, .22, 0)], hot=True)
    h = Hard(); h.box((0, .265, 0), (.066, .105, .056), DARK, .010); [bolt(h, (x, .265 + y, .028)) for x in (-.02, .02) for y in (-.035, .035)]; it.part(h, "Collar", "STEEL COLLAR", [(0, .207, .018), (0, .207, -.018)])
    h = battery(Hard(), (0, .19, .030), (0, 1, 0)); h.box((0, .19, .020), (.028, .06, .006), DARK, .002); it.part(h, "Battery", "BATTERY", gadget=True, terminal=(0, .16, .034)); h = button(Hard(), (0, .02, .020)); it.part(h, "Button", "BUTTON", gadget=True, terminal=(0, .04, .026))
    h = coil(Hard(), (0, .318, 0), (0, 1, 0), .018, .04); h.rod((0, .356, 0), (0, .375, 0), .009, GLOW, r2=.002); it.part(h, "StormCoil", "STORM COIL", gadget=True, terminal=(.017, .325, 0))
    it.d.update(wires=[["Battery", "Button"], ["Button", "StormCoil"]], grip=[0, -.14, 0], edgeAt=[.232, .24, 0], muzzle=[0, .38, 0]); it.done()

# ---------------------------------------------------------------- suits (they sit on a stand; helmet at the top)
def plate(name, fn, lo, hi, mat, step=.006, ratio=.35, ao=.02):
    """Curved armor, colored by its alpha: 1 main color, .5 second color, 0 bare metal."""
    return sculpt(name, fn, lo, hi, step, mat, ratio, ao=ao)
def armor(shape, thick, cuts=(), second=(), lines=(), bare=(), open_=()):
    thick *= 1.5                                # thick enough that the grid never leaves pinholes
    def fn(P):
        S = Sculpt(P); d = shape(P); k = 0
        for l in lines: k = np.maximum(k, np.exp(-(l(P) / .0036) ** 2))
        d = d + .0032 * k; w = np.abs(d + thick / 2) - thick / 2
        for o in open_: w = smaxx(w, -o(P), .004)
        S.d = w; S.c[..., :3] = 1; al = np.full(d.shape, 1.)
        # the color borders sit at alpha .75 and .25 and fade evenly, so they stay straight on any mesh
        for q in second: al = np.minimum(al, .75 + np.clip(q(P) / .03, -.25, .25))
        for q in bare: al = np.minimum(al, .25 + np.clip(q(P) / .03, -.25, .75))
        S.c[..., :3] *= (1 - .7 * k)[..., None] if len(lines) else 1
        S.c[..., 3] = al; S.c[..., :3] = np.where((d < -thick * .85)[..., None], .2, S.c[..., :3]); return S.res()
    return fn
def smaxx(a, b, k): h = np.clip(.5 - .5 * (b - a) / k, 0, 1); return b * (1 - h) + a * h + k * h * (1 - h)
def sminn(a, b, k): return -smaxx(-a, -b, k)

HEADC = A(0, 1.16, .015)       # worn by the gorilla player: arms, body and head, no legs
def helm(P): Q = mirror(P) - HEADC; d = ell(Q, (0, .02, -.005), (.118, .145, .138)); d = sminn(d, ell(Q, (0, -.055, .03), (.090, .080, .105)), .05); return sminn(d, box(Q, (0, -.075, .085), (.045, .035, .035), .02), .05)
def torso_s(P): Q = mirror(P); d = sminn(ell(Q, (0, .80, 0), (.215, .19, .165)), ell(Q, (.10, .84, .07), (.12, .10, .095)), .05); return sminn(d, ell(Q, (.15, .90, -.01), (.10, .075, .10)), .05)
def belly_s(P): Q = mirror(P); return sminn(ell(Q, (0, .53, .005), (.195, .17, .16)), ell(Q, (0, .44, 0), (.18, .11, .145)), .05)
def suit_common(it, tyrant=False):
    M1 = PAINT
    jaw = lambda P: np.maximum(P[..., 1] - (HEADC[1] - .038) - .16 * np.abs(P[..., 0]), HEADC[2] + .035 - P[..., 2]); face = lambda P: np.maximum(np.maximum(np.abs(P[..., 0]) - .079 + .25 * np.maximum(0, HEADC[1] - .02 - P[..., 1]), HEADC[2] + .045 - P[..., 2]), np.abs(P[..., 1] - HEADC[1] - .0) - .105)
    eye = lambda P: box(mirror(P), HEADC + A(.041, .012, .13), (.024, .0068, .06), .003, (0, 0, -12)); neck = lambda P: P[..., 1] - HEADC[1] + .118
    return jaw, face, eye, neck
def eyeglow(it, tyrant=False):
    h = Hard(); [h.box(HEADC + A(s * .041, .012, .118 if not tyrant else .116), (.046, .0125, .012), GLOW, .002, (0, s * 16, s * 12)) for s in (1, -1)]; return h
def Suit():
    it = Item("Suit", "POWER ARMOR", kind="suit", mass=9, damage=40, power="blaster", colors=["Purple", "Orange"]); jaw, face, eye, neck = suit_common(it)
    h = Hard(); h.rod((0, .02, 0), (0, 1.0, 0), .022, DARK); h.box((0, .36, 0), (.10, .03, .10), DARK, .006); h.rod((-.33, .90, 0), (.33, .90, 0), .018, DARK); [h.rod((s * .33, .90, 0), (s * .34, .20, 0), .016, DARK) for s in (1, -1)]; h.rod((0, 1.0, 0), (0, 1.10, 0), .03, RUBBER); it.part(h, "Frame", "HARNESS", base=True)
    ridge = lambda P: np.abs(P[..., 0]) - .020 - .05 * np.maximum(0, P[..., 1] - HEADC[1])
    lo, hi = HEADC - A(.14, .155, .16), HEADC + A(.14, .18, .17)
    it.part(plate("Helmet", armor(helm, .009, open_=[face, neck], lines=[lambda P: ridge(P), lambda P: P[..., 2] + .035], second=[lambda P: ridge(P) + .0]), lo, hi, PAINT, .005, .4), "Helmet", "HELMET SHELL", [(0, HEADC[1] - .10, -.10)], hot=True)
    fcol = armor(helm, .008, open_=[lambda P: -face(P) - .0025, eye, neck], lines=[lambda P: P[..., 1] - HEADC[1] + .040 + .25 * np.abs(P[..., 0]), lambda P: P[..., 1] - HEADC[1] - .045 + .5 * np.abs(P[..., 0]), lambda P: np.abs(P[..., 0]) - .05 - .2 * (HEADC[1] - P[..., 1])], second=[lambda P: P[..., 1] * 0 - 1], bare=[lambda P: jaw(P)])
    it.part(plate("Face", fcol, lo, hi, PAINT, .0042, .5), "Face", "FACE PLATE", [(.08, HEADC[1], .09), (-.08, HEADC[1], .09)], hot=True)
    core = lambda P: np.hypot(P[..., 0], P[..., 1] - .80) - .047
    c1 = lambda P: P[..., 1] - .715 - .18 * np.abs(P[..., 0]); top = lambda P: .985 - P[..., 1]; low = lambda P: P[..., 1] - .645 - .10 * np.abs(P[..., 0]); armh = lambda P: ell(mirror(P), (.235, .875, 0), (.055, .085, .085)); nk = lambda P: cap(P, (0, .9, 0), (0, 1.1, 0), .09)
    it.part(plate("Chest", armor(torso_s, .011, open_=[lambda P: np.maximum(core(P), -P[..., 2]), top, low, armh, nk], lines=[c1, lambda P: np.abs(P[..., 0]) - .008 if False else np.abs(P[..., 0]) - .105 - .3 * (P[..., 1] - .8), lambda P: P[..., 2]], second=[lambda P: np.maximum(c1(P), -P[..., 2])]), (-.30, .60, -.20), (.30, 1.02, .22), PAINT, .0068, .35), "Chest", "CHEST PLATE", [(.14, .70, .13), (-.14, .70, .13)], hot=True)
    it.part(plate("Belly", armor(belly_s, .010, open_=[lambda P: .625 - P[..., 1], lambda P: P[..., 1] - .345], cuts=[], lines=[lambda P: np.abs((P[..., 1] - .35 + .2 * np.abs(P[..., 0])) % .068 - .034), lambda P: np.abs(P[..., 0]) - .085], second=[lambda P: np.maximum(np.abs(P[..., 0]) - .085, -P[..., 2])]), (-.23, .32, -.2), (.23, .66, .2), PAINT, .0068, .35), "Belly", "BELLY PLATES", [(.10, .60, .12), (-.10, .60, .12)], hot=True)
    for s, n in ((1, "R"), (-1, "L")):
        m = lambda P, s=s: P * A(s, 1, 1)
        pad = lambda P, m=m: ell(m(P), (.315, .895, 0), (.090, .095, .105), (0, 0, 20)); l, r = sorted((s * .20, s * .43))
        it.part(plate("Shoulder" + n, armor(pad, .010, open_=[lambda P: P[..., 1] - .875 + .5 * (np.abs(P[..., 0]) - .315)], lines=[lambda P: P[..., 1] - .93 + .25 * (np.abs(P[..., 0]) - .31)], second=[lambda P: P[..., 1] - .93 + .25 * (np.abs(P[..., 0]) - .31)]), (l, .77, -.13), (r, 1.01, .13), PAINT, .0058, .35), "Shoulder" + n, "SHOULDER " + n, [(s * .30, .90, .09)], hot=True)
        ga = lambda P, m=m: cap(m(P), (.335, .50, 0), (.340, .215, 0), .068, .050)
        it.part(plate("Gauntlet" + n, armor(ga, .009, open_=[lambda P: .485 - P[..., 1], lambda P: P[..., 1] - .232], lines=[lambda P: P[..., 1] - .42, lambda P: P[..., 1] - .29, lambda P: np.abs(P[..., 2]) - .02], second=[lambda P: np.maximum(P[..., 1] - .42, .29 - P[..., 1])]), (min(s * .25, s * .42), .20, -.085), (max(s * .25, s * .42), .51, .085), PAINT, .0055, .35), "Gauntlet" + n, "GAUNTLET " + n, [(s * .335, .46, .06)], hot=True)
        ub = lambda P, m=m: np.minimum(cap(m(P), (.262, .835, -.008), (.340, .560, -.042), .088, .074), cap(m(P), (.350, .535, -.045), (.349, .505, -.045), .080, .078))
        al = lambda P, m=m: (m(P) - A(.262, .835, -.008)) @ A(.271, -.956, -.118)
        it.part(plate("Arm" + n, armor(ub, .009, open_=[al, lambda P: P[..., 1] - .478], lines=[lambda P, al=al: al(P) - .09, lambda P, al=al: al(P) - .235], second=[lambda P, al=al: np.maximum(.09 - al(P), al(P) - .235)], bare=[]), (min(s * .15, s * .45), .44, -.15), (max(s * .15, s * .45), .88, .10), PAINT, .0058, .35), "Arm" + n, "ARM PLATE " + n + "", [(s * .31, .66, .05)], hot=True)
        ho = lambda P, m=m: (m(P) - DM.WR); dn = lambda P: ho(P) @ DM.DN; ow = lambda P: ho(P) @ DM.OUTW; K = DM.HK
        gl = lambda P, m=m: sminn(DM.hand(m(P)) - .0036, cap(m(P), DM.WR + A(0, .012, 0), (.340, .228, 0), .043, .044), .016)
        def glove(P, gl=gl, dn=dn, ow=ow):      # solid metal over the hand, cut into plates at every knuckle
            S = Sculpt(P); d = gl(P); x = dn(P); o = ho(P) @ DM.FW; k = 0
            for c in (.082, .118, .142): k = np.maximum(k, np.exp(-((x - c * K) / .0022) ** 2))
            k = np.maximum(k, np.exp(-((x - .022 * K) / .003) ** 2)); S.d = d + .0030 * k; S.c[..., :3] = (1 - .75 * k)[..., None]; h = ow(P); al = np.where((x > .028 * K) & (x < .078 * K) & (h > .012), .5, 1.); al = np.where(h < -.010, 0., al) if True else al * 0
            S.c[..., 3] = al; return S.res()
        hl, hh = A(.27, -.02, -.07), A(.43, .245, .27); hl, hh = (hl, hh) if s > 0 else (A(-hh[0], hl[1], hl[2]), A(-hl[0], hh[1], hh[2]))
        it.part(sculpt("Glove" + n, glove, hl, hh, .0034, PAINT, .5, ao=.012), "Glove" + n, "METAL GLOVE " + n, [(s * .345, .20, .045)])
        pc = DM.WR + DM.DN * .050 * K; t = 0.
        while gl((pc - DM.OUTW * t)[None] * A(s, 1, 1))[0] < 0: t += .0005
        pc, pn = pc * A(s, 1, 1), -DM.OUTW * A(s, 1, 1); pc = pc + pn * t; h = Hard(); h.rod(pc - pn * .006, pc + pn * .005, .024, DARK, seg=26); h.rod(pc + pn * .003, pc + pn * .0075, .0155, GLOW, seg=24); it.part(h, "Blaster" + n, "PALM BLASTER", gadget=True, terminal=tuple(pc + pn * .008))
    h = Hard(); ring(h, .030, .046, .158, .016, DARK, "z", 32, at=(0, .80, 0)); h.lathe([(0, .170), (.020, .168), (.030, .164), (.030, .158), (0, .158)], GLOW, 28, "z", (0, .80, 0)); [h.box((.0235 * math.cos(t), .80 + .0235 * math.sin(t), .168), (.014, .004, .005), STEEL, .001, (0, 0, math.degrees(t))) for t in np.linspace(0, 6.283, 7)[:-1]]
    it.part(h, "Core", "POWER CORE", gadget=True, terminal=(0, .755, .165)); it.part(eyeglow(it), "Eyes", "EYE LIGHTS", gadget=True, terminal=(0, HEADC[1] - .02, .15))
    it.d.update(wires=[["Core", "BlasterR"], ["Core", "BlasterL"], ["Core", "Eyes"]], grip=[0, .9, 0]); it.done()

def Tyrant():
    it = Item("Tyrant", "TYRANT SUIT", kind="suit", mass=10, damage=40, power="blaster", colors=["Green", "Gold"]); jaw, face, eye, neck = suit_common(it, True)
    h = Hard(); h.rod((0, .02, 0), (0, 1.0, 0), .022, DARK); h.box((0, .36, 0), (.10, .03, .10), DARK, .006); h.rod((-.33, .90, 0), (.33, .90, 0), .018, DARK); [h.rod((s * .33, .90, 0), (s * .34, .20, 0), .016, DARK) for s in (1, -1)]; h.rod((0, 1.0, 0), (0, 1.10, 0), .03, RUBBER); it.part(h, "Frame", "HARNESS", base=True)
    # mask: a riveted iron face with a grille mouth and a heavy brow
    lo, hi = HEADC - A(.14, .155, .16), HEADC + A(.14, .18, .19)
    def msk(P):
        Q = mirror(P) - HEADC; d = helm(P); d = sminn(d, cap(Q, (0, .034, .132), (.070, .030, .098), .013), .012); d = sminn(d, path(Q, [(0, .028, .136), (0, -.018, .152)], [.007, .013]), .014); d = sminn(d, ell(Q, (.055, -.022, .100), (.026, .018, .022)), .02); return d
    grille = lambda P: np.maximum(np.maximum(np.abs(P[..., 0]) - .040, np.abs(P[..., 1] - HEADC[1] + .062) - .017), HEADC[2] + .06 - P[..., 2]); slots = lambda P: np.maximum(grille(P), .0032 - np.abs((P[..., 0] + .005) % .0125 - .00625) * 1.0)
    it.part(plate("Mask", armor(msk, .008, open_=[lambda P: -np.maximum(face(P) - .008, 0) + 1e3 * (face(P) < .008) * -1 if False else -(face(P) - .008), eye, neck, slots], bare=[lambda P: P[..., 1] * 0 - 1], lines=[lambda P: np.abs(P[..., 0]) - .060]), lo, hi, PAINT, .0038, .5), "Mask", "IRON MASK", [(.085, HEADC[1], .07), (-.085, HEADC[1], .07)], hot=True)
    def hood(P):
        Q = P - HEADC; fold = .004 * np.sin(np.arctan2(Q[..., 0], Q[..., 2] + .05) * 14 + Q[..., 1] * 14); return sminn(ell(Q, (0, .028, -.022), (.150, .176, .168)), sminn(ell(Q, (0, .165, -.055), (.04, .05, .07)), ell(mirror(P), (0, .945, -.02), (.25, .085, .165)), .05), .07) + fold
    op = lambda P: np.maximum(ell(P - HEADC, (0, -.005, .16), (.108, .138, .17)), HEADC[2] - .005 - P[..., 2]); hc = lambda P: P[..., 1] - .905
    it.part(plate("Hood", armor(hood, .010, open_=[op, hc], second=[lambda P: np.abs(ell(P - HEADC, (0, -.005, .16), (.108, .138, .17))) - .012, lambda P: P[..., 1] - .922]), (-.28, .87, -.24), (.28, 1.42, .20), CLOTH, .0075, .35), "Hood", "HOOD", [(.12, .93, .10), (-.12, .93, .10)])
    low = lambda P: P[..., 1] - .645; armh = lambda P: ell(mirror(P), (.235, .875, 0), (.055, .085, .085)); rivl = lambda P: np.abs(P[..., 0]) - .11
    it.part(plate("Chest", armor(torso_s, .012, open_=[lambda P: .96 - P[..., 1], low, armh], lines=[rivl, lambda P: P[..., 1] - .70, lambda P: P[..., 2]], second=[lambda P: np.maximum(np.abs(P[..., 1] - .68) - .018, -1)]), (-.30, .60, -.20), (.30, 1.0, .22), CLOTH, .0068, .35), "Chest", "TUNIC PLATE", [(.14, .70, .13), (-.14, .70, .13)], hot=True)
    it.part(plate("Belly", armor(lambda P: belly_s(P) + .003 * np.sin(np.arctan2(P[..., 0], P[..., 2]) * 22), .010, open_=[lambda P: .63 - P[..., 1], lambda P: P[..., 1] - .33], second=[lambda P: .595 - P[..., 1]]), (-.23, .30, -.2), (.23, .66, .2), CLOTH, .0068, .35), "Belly", "SKIRT", [(.10, .60, .12), (-.10, .60, .12)])
    def cape(P): z = -.20 - .10 * np.clip((.95 - P[..., 1]) / .75, 0, 1) ** 1.3 + .018 * np.sin(P[..., 0] * 48 + 1.2 * np.sin(P[..., 1] * 7)) * np.clip((1.0 - P[..., 1]) / .3, 0, 1); w = .21 + .14 * np.clip((.95 - P[..., 1]) / .6, 0, 1); return np.maximum(np.maximum(np.abs(P[..., 2] - z) * .75 - .0075, np.abs(P[..., 0]) - w), np.maximum(P[..., 1] - .97, .18 - P[..., 1]))
    it.part(plate("Cape", lambda P: (lambda S: (setattr(S, "d", cape(P)), S.c.__setitem__((..., 3), np.clip(.75 + (np.abs(P[..., 1] - .20) - .014) / .03, .5, 1)), S.res())[-1])(Sculpt(P)), (-.38, .16, -.36), (.38, .99, -.12), CLOTH, .008, .35), "Cape", "CAPE", [(.16, .95, -.18), (-.16, .95, -.18)])
    for s, n in ((1, "R"), (-1, "L")):
        m = lambda P, s=s: P * A(s, 1, 1); ga = lambda P, m=m: np.minimum(cap(m(P), (.335, .50, 0), (.340, .215, 0), .070, .050), cap(m(P), (.3355, .47, 0), (.3355, .45, 0), .077, .077) + .004)
        it.part(plate("Gauntlet" + n, armor(ga, .009, open_=[lambda P: .490 - P[..., 1], lambda P: P[..., 1] - .232], bare=[lambda P: P[..., 1] * 0 - 1], lines=[lambda P: np.abs((P[..., 1] - .24) % .055 - .0275)]), (min(s * .25, s * .43), .20, -.09), (max(s * .25, s * .43), .52, .09), PAINT, .0055, .4), "Gauntlet" + n, "IRON GAUNTLET", [(s * .335, .46, .06)], hot=True)
        ub = lambda P, m=m: np.minimum(cap(m(P), (.262, .835, -.008), (.340, .560, -.042), .088, .074), cap(m(P), (.350, .535, -.045), (.349, .505, -.045), .080, .078))
        al = lambda P, m=m: (m(P) - A(.262, .835, -.008)) @ A(.271, -.956, -.118)
        it.part(plate("Arm" + n, armor(ub, .009, open_=[al, lambda P: P[..., 1] - .478], lines=[lambda P, al=al: al(P) - .09, lambda P, al=al: al(P) - .235], second=[], bare=[lambda P: P[..., 1] * 0 - 1]), (min(s * .15, s * .45), .44, -.15), (max(s * .15, s * .45), .88, .10), PAINT, .0058, .35), "Arm" + n, "IRON SLEEVE", [(s * .31, .66, .05)], hot=True)
        ho = lambda P, m=m: (m(P) - DM.WR); dn = lambda P: ho(P) @ DM.DN; ow = lambda P: ho(P) @ DM.OUTW; K = DM.HK
        gl = lambda P, m=m: sminn(DM.hand(m(P)) - .0036, cap(m(P), DM.WR + A(0, .012, 0), (.340, .228, 0), .043, .044), .016)
        def glove(P, gl=gl, dn=dn, ow=ow):      # solid metal over the hand, cut into plates at every knuckle
            S = Sculpt(P); d = gl(P); x = dn(P); o = ho(P) @ DM.FW; k = 0
            for c in (.082, .118, .142): k = np.maximum(k, np.exp(-((x - c * K) / .0022) ** 2))
            k = np.maximum(k, np.exp(-((x - .022 * K) / .003) ** 2)); S.d = d + .0030 * k; S.c[..., :3] = (1 - .75 * k)[..., None]; h = ow(P); al = np.where((x > .028 * K) & (x < .078 * K) & (h > .012), .5, 1.); al = np.where(h < -.010, 0., al) if False else al * 0
            S.c[..., 3] = al; return S.res()
        hl, hh = A(.27, -.02, -.07), A(.43, .245, .27); hl, hh = (hl, hh) if s > 0 else (A(-hh[0], hl[1], hl[2]), A(-hl[0], hh[1], hh[2]))
        it.part(sculpt("Glove" + n, glove, hl, hh, .0034, PAINT, .5, ao=.012), "Glove" + n, "METAL GLOVE " + n, [(s * .345, .20, .045)])
        pc = DM.WR + DM.DN * .050 * K; t = 0.
        while gl((pc - DM.OUTW * t)[None] * A(s, 1, 1))[0] < 0: t += .0005
        pc, pn = pc * A(s, 1, 1), -DM.OUTW * A(s, 1, 1); pc = pc + pn * t; h = Hard(); h.rod(pc - pn * .006, pc + pn * .005, .024, GOLD, seg=26); h.rod(pc + pn * .003, pc + pn * .0075, .0155, GLOW, seg=24); it.part(h, "Blaster" + n, "PALM BLASTER", gadget=True, terminal=tuple(pc + pn * .008))
    h = Hard()
    for s in (1, -1): h.lathe([(0, .0), (.030, .0), (.034, .006), (.026, .012), (.012, .014), (0, .016)], GOLD, 28, "z", (s * .115, .925, .135)); ring(h, .012, .018, .012, .006, DARK, "z", 20, at=(s * .115, .925, .135))
    h.tube([(.115 - .23 * t, .925 - .035 * math.sin(t * math.pi), .146 + .012 * math.sin(t * math.pi)) for t in np.linspace(0, 1, 14)], .0045, GOLD, seg=6); h.rod((0, .880, .150), (0, .880, .166), .018, GLOW, seg=20); it.part(h, "Core", "POWER CLASP", gadget=True, terminal=(0, .862, .16)); it.part(eyeglow(it, True), "Eyes", "EYE LIGHTS", gadget=True, terminal=(0, HEADC[1] - .02, .15))
    it.d.update(wires=[["Core", "BlasterR"], ["Core", "BlasterL"], ["Core", "Eyes"]], grip=[0, .9, 0]); it.done()

# ---------------------------------------------------------------- guns: barrel towards +z, game props with simple solid insides
def grip_(h, z, y, w=.028, l=.10, lean=17, mat=RUBBER):
    if hasattr(h, "soft"): return h.grip(z, y, w, l, lean, mat)
    r = math.radians(lean); h.box((0, y - l / 2 * math.cos(r), z - l / 2 * math.sin(r)), (w, l, .046), mat, .008, (lean, 0, 0))
    for k in range(7): c = (0, y - (.02 + k * .011) * math.cos(r), z - (.02 + k * .011) * math.sin(r)); h.box(c, (w + .0025, .0035, .034), BLACK, .001, (lean, 0, 0))
def rail(h, z0, z1, y, mat=BLACK):
    if hasattr(h, "soft"): return h.rail(z0, z1, y, mat)
    h.box((0, y, (z0 + z1) / 2), (.021, .006, z1 - z0), mat, .0015); n = int((z1 - z0) / .010); [h.box((0, y + .0045, z0 + .005 + k * (z1 - z0) / n), (.021, .005, .0055), mat, .0008) for k in range(n)]
def guard(h, z0, z1, y, d=.030):
    if hasattr(h, "soft"): h.guard(z0, z1, y)
    h.tube([(0, y, z0), (0, y - d * .8, z0 + .004), (0, y - d, z0 + .014), (0, y - d, z1 - .012), (0, y - d * .7, z1 - .002), (0, y, z1)], .0034, BLACK, seg=6, flat=1.7); h.tube([(0, y, (z0 + z1) / 2 + .004), (0, y - d * .45, (z0 + z1) / 2 + .001), (0, y - d * .75, (z0 + z1) / 2 + .008)], .0030, STEEL, seg=6, flat=1.5)
def bend(h, pts, w, d, mat=DARK):
    """One smooth curved magazine through the (y, z) points."""
    return h.curved(pts, w, d, mat)
def extras(it, muzzle, top, under, r=.0165, sup=.15):
    """Attachments: optional, they snap on without welding."""
    y, z = muzzle; h = Hard(); h.rod((0, y, z), (0, y, z + sup), r, BLACK, seg=24, bevel=.003); [ring(h, r - .002, r + .0012, z + .02 + k * .02, .004, DARK, "z", 24, .0005, (0, y, 0)) for k in range(int(sup / .024))]; h.rod((0, y, z + sup), (0, y, z + sup + .0012), .0055, "Void", seg=16); it.part(h, "Suppressor", "SUPPRESSOR", attach=True)
    y, z = top; h = Hard(); h.box((0, y + .006, z), (.026, .012, .046), BLACK, .003); ring(h, .0145, .0185, z - .022, .044, BLACK, "z", 24, .002, (0, y + .029, 0)); h.rod((0, y + .029, z + .012), (0, y + .029, z + .0135), .0145, GLASS, seg=24, bevel=0); h.rod((0, y + .029, z + .0110), (0, y + .029, z + .0116), .0011, "RedDot", seg=10, bevel=0); h.rod((.018, y + .029, z), (.026, y + .029, z), .007, DARK, seg=12); it.part(h, "RedDot", "RED DOT SIGHT", attach=True)
    if under:
        y, z = under; h = Hard(); h.box((0, y - .005, z), (.024, .010, .045), BLACK, .002); h.rod((0, y - .008, z), (0, y - .080, z - .006), .0135, RUBBER, seg=14, r2=.0155); [ring(h, .012, .0155, y - .030 - k * .012, .004, BLACK, "y", 14, .0005, (0, 0, z - .003)) for k in range(4)]; it.part(h, "Foregrip", "FOREGRIP", attach=True)
    y, z = (under[0] + .012, under[1] + .06) if under else (muzzle[0] - .030, muzzle[1] - .035); x = .024 if under else 0; h = Hard(); h.box((x * .7, y, z), (.018, .016, .040), BLACK, .003); h.rod((x, y, z - .022), (x, y, z + .034), .0098, BLACK, seg=18); h.rod((x, y, z + .034), (x, y, z + .0355), .0078, GLOW, seg=16, bevel=0); it.part(h, "Flashlight", "FLASHLIGHT", attach=True)
def Pistol():
    it = Item("Pistol", "9MM PISTOL", kind="gun", mass=.7, damage=17, recoil=[2.6, 5.5], rpm=420, auto=False, rounds=17, pellets=1, spread=.8, colors=["Black", "Black"])
    h = Hard(); h.box((0, .000, .050), (.026, .020, .165), PAINT, .004); grip_(h, .0, -.008, .029, .098); guard(h, .012, .068, -.008, .030); rail(h, .088, .125, -.013); h.box((0, -.002, -.030), (.022, .012, .024), PAINT, .004); it.part(h, "Frame", "PISTOL FRAME", base=True)
    h = Hard(); h.box((0, .024, .046), (.0265, .028, .186), PAINT2, .004); [h.box((s * .0135, .024, -.036 + k * .0055), (.0015, .020, .0022), BLACK, .0004) for s in (1, -1) for k in range(7)]; h.box((.0125, .030, .052), (.004, .013, .030), STEEL, .001); h.box((0, .0405, -.038), (.018, .005, .007), BLACK, .001); h.box((0, .0405, .130), (.004, .006, .006), BLACK, .001); it.part(h, "Slide", "SLIDE", [(.0, .010, -.02)], bevel=0)
    h = Hard(); h.rod((0, .024, .02), (0, .024, .1425), .0075, STEEL); h.rod((0, .024, .1425), (0, .024, .1430), .0046, "Void", bevel=0); h.rod((0, .010, .05), (0, .010, .139), .004, DARK); it.part(h, "Barrel", "SHORT BARREL", [(0, .024, .141)])
    h = Hard(); r = math.radians(17); h.box((0, -.008 - .052 * math.cos(r), -.052 * math.sin(r)), (.020, .098, .032), DARK, .003, (17, 0, 0)); h.box((0, -.008 - .104 * math.cos(r), -.104 * math.sin(r)), (.029, .010, .048), BLACK, .003, (17, 0, 0)); it.part(h, "Magazine", "PISTOL MAG", attach=False, gadget=True)
    extras(it, (.024, .143), (.039, -.012), None, .0145, .115); it.d.update(grip=[0, -.045, -.012], muzzle=[0, .024, .146], support=[0, -.05, .0], action="Slide", travel=.034, eject=[.016, .032, .05]); it.done()
def SMG():
    it = Item("SMG", "SMG", kind="gun", mass=2.4, damage=13, recoil=[1.3, 2.6], rpm=850, auto=True, rounds=30, pellets=1, spread=1.6, colors=["Black", "Black"])
    h = Hard(); h.box((0, .020, .06), (.040, .058, .25), PAINT, .007); h.box((0, -.012, .115), (.030, .05, .05), PAINT, .005); grip_(h, .0, -.010, .030, .10); guard(h, .016, .082, -.010, .032); rail(h, -.05, .18, .052); [h.box((.0205, .024, .0 + k * .012), (.0016, .022, .004), BLACK, .0004) for k in range(6)];     h.box((0, .030, .02), (.018, .018, .10), STEEL, .003); h.rod((-.018, .034, .05), (-.036, .034, .05), .005, BLACK, seg=12); it.part(h, "Receiver", "SMG BODY", base=True)
    h = Hard(); h.rod((0, .020, .16), (0, .020, .275), .0078, STEEL); h.box((0, .018, .215), (.040, .044, .085), PAINT2, .008); [h.box((s * .0205, .020, .19 + k * .017), (.002, .020, .007), BLACK, .001) for s in (1, -1) for k in range(4)]; h.rod((0, .020, .275), (0, .020, .2756), .0046, "Void", bevel=0); h.box((0, .050, .245), (.005, .016, .006), BLACK, .001); it.part(h, "Barrel", "SMG BARREL", [(0, .045, .186), (0, -.006, .186)])
    h = Hard(); [h.rod((s * .014, .030, -.065), (s * .014, .018, -.235), .0048, DARK, seg=10) for s in (1, -1)]; h.box((0, -.008, -.240), (.036, .095, .014), RUBBER, .005); h.box((0, .030, -.066), (.042, .030, .012), DARK, .003); it.part(h, "Stock", "WIRE STOCK", [(.016, .030, -.062), (-.016, .030, -.062)])
    h = Hard(); bend(h, [(-.034 - k * .029, .115 + .0016 * k * k) for k in range(6)], .022, .036); h.box((0, -.192, .151), (.026, .009, .042), BLACK, .002, (-13, 0, 0)); it.part(h, "Magazine", "SMG MAG", gadget=True)
    extras(it, (.020, .276), (.060, .05), (-.005, .205), .0165, .13); it.d.update(grip=[0, -.05, -.015], muzzle=[0, .02, .28], support=[0, .0, .215], action="", travel=0, eject=[.022, .030, .05]); it.done()
def Rifle():
    it = Item("Rifle", "BATTLE RIFLE", kind="gun", mass=3.3, damage=29, recoil=[1.9, 4.6], rpm=700, auto=True, rounds=30, pellets=1, spread=.5, colors=["Black", "Black"])
    h = Hard(); h.box((0, -.004, .045), (.032, .040, .19), PAINT, .006); h.box((0, -.020, .100), (.030, .060, .066), PAINT, .005); grip_(h, -.012, -.022, .029, .102, 22); guard(h, .004, .068, -.022, .034); h.rod((0, .012, -.045), (0, .012, -.20), .0135, DARK, seg=18); [ring(h, .012, .0150, -.10 - k * .02, .006, BLACK, "z", 18, .001, (0, .012, 0)) for k in range(4)]; 
    h.box((0, .036, .050), (.034, .040, .205), PAINT, .007); rail(h, -.05, .15, .0595); h.box((.0170, .036, .062), (.004, .016, .052), STEEL, .001); h.rod((.017, .022, .015), (.024, .022, .012), .006, DARK, seg=10); h.box((0, .050, -.058), (.040, .008, .012), BLACK, .002); it.part(h, "Body", "RIFLE BODY", base=True)
    h = Hard(); h.rod((0, .036, .15), (0, .036, .50), .0085, STEEL); h.rod((0, .036, .30), (0, .036, .34), .0125, DARK); h.rod((0, .036, .50), (0, .036, .545), .0115, BLACK, seg=16); [h.box((s * .0112, .036, .508 + k * .009), (.003, .007, .005), "Void", .0005) for s in (1, -1) for k in range(4)]; h.rod((0, .036, .545), (0, .036, .5456), .005, "Void", bevel=0); 
    h.lathe([(.017, .155), (.0225, .158), (.0225, .405), (.0195, .41), (.0165, .41), (.0165, .155)], PAINT2, 8, "z", (0, .036, 0), closed=True, twist=22.5); rail(h, .16, .40, .0595, PAINT2); [h.box((s * .0212, .036, .185 + k * .030), (.003, .009, .018), "Void", .001) for s in (1, -1) for k in range(7)]; rail(h, .20, .38, .0105, PAINT2); it.part(h, "Barrel", "LONG BARREL", [(.02, .036, .157), (-.02, .036, .157)])
    h = Hard(); prism(h, [(-.10, .030), (-.245, .034), (-.262, .024), (-.262, -.098), (-.240, -.102), (-.195, -.030), (-.105, -.010)], -.016, .016, PAINT2, "zy"); h.box((0, -.036, -.264), (.034, .128, .012), RUBBER, .004); it.part(h, "Stock", "RIFLE STOCK", [(0, .028, -.10)], bevel=.004)
    h = Hard(); bend(h, [(-.046 - k * .030, .100 + .0013 * k * k) for k in range(6)], .021, .056); h.box((0, -.208, .132), (.025, .010, .062), BLACK, .002, (-11, 0, 0)); it.part(h, "Magazine", "RIFLE MAG", gadget=True)
    extras(it, (.036, .546), (.0675, .04), (.004, .30), .0185, .17); it.d.update(grip=[0, -.07, -.03], muzzle=[0, .036, .55], support=[0, .018, .30], action="", travel=0, eject=[.022, .036, .06]); it.done()
def Shotgun():
    it = Item("Shotgun", "PUMP SHOTGUN", kind="gun", mass=3.4, damage=13, recoil=[9, 15], rpm=75, auto=False, rounds=6, pellets=9, spread=3.6, pump=True, colors=["Black", "Brown"])
    h = Hard(); h.box((0, .012, .03), (.036, .062, .21), PAINT, .008); h.box((.0185, .022, .045), (.003, .020, .066), STEEL, .001); guard(h, -.022, .045, -.016, .034); rail(h, -.05, .10, .046); 
    [(h.rod((-.022, .034, -.03 + k * .028), (-.022, .034 - .038, -.03 + k * .028), .0092, "Red", seg=14), h.rod((-.022, -.004, -.03 + k * .028), (-.022, -.014, -.03 + k * .028), .0098, GOLD, seg=14)) for k in range(4)]; h.box((-.018, .012, .012), (.006, .016, .11), BLACK, .002); it.part(h, "Receiver", "SHOTGUN BODY", base=True)
    h = Hard(); h.rod((0, .028, .13), (0, .028, .60), .0118, STEEL, seg=20); h.rod((0, .028, .60), (0, .028, .6006), .0092, "Void", bevel=0); h.rod((0, .043, .575), (0, .047, .575), .003, GOLD, seg=10); h.box((0, .008, .535), (.014, .036, .016), DARK, .003); 
    h.rod((0, -.004, .13), (0, -.004, .55), .0128, DARK, seg=20); h.rod((0, -.004, .55), (0, -.004, .565), .0148, STEEL, seg=12); it.part(h, "Barrel", "SHOTGUN BARREL", [(0, .041, .136)])
    h = Hard(); h.lathe([(.0135, .24), (.022, .243), (.0235, .25), (.0235, .385), (.022, .393), (.0135, .396)], PAINT2, 22, "z", (0, -.004, 0), closed=True); [ring(h, .0225, .0248, .255 + k * .013, .006, RUBBER, "z", 22, .001, (0, -.004, 0)) for k in range(10)]; it.part(h, "Pump", "FORE-END", [(.02, -.004, .242)])
    h = Hard(); prism(h, [(-.070, .030), (-.070, -.014), (-.115, -.050), (-.145, -.056), (-.165, -.030), (-.33, -.090), (-.345, -.085), (-.345, .018), (-.20, .012), (-.13, .022)], -.0165, .0165, PAINT2, "zy"); h.box((0, -.035, -.351), (.036, .112, .016), RUBBER, .005); it.part(h, "Stock", "WOOD STOCK", [(0, .032, -.072)], bevel=.008)
    extras(it, (.028, .601), (.054, .02), (-.030, .33), .0205, .17); it.d["parts"] = [p for p in it.d["parts"] if p["name"] != "Foregrip"]; bpy.data.objects.remove(bpy.data.objects["Foregrip"]); it.d.update(grip=[0, -.030, -.115], muzzle=[0, .028, .605], support=[0, -.004, .32], action="Pump", travel=.085, eject=[.022, .022, .05]); it.done()

def AK():
    it = Item("AK", "AK-47 STYLE RIFLE", kind="gun", mass=3.8, damage=34, recoil=[2.4, 6.2], rpm=600, auto=True, rounds=30, pellets=1, spread=.9, colors=["Black", "Brown"])
    h = Hard(); h.box((0, .008, .045), (.034, .052, .25), PAINT, .004); h.lathe([(0, -.085), (.0175, -.085), (.0175, .135), (0, .135)], PAINT, 20, "z", (0, .034, 0)); [h.box((0, .050, -.06 + k * .032), (.026, .004, .010), DARK, .001) for k in range(6)]; h.box((.0178, .034, .05), (.003, .014, .07), STEEL, .001); h.rod((.018, .034, .085), (.036, .034, .085), .0045, STEEL, seg=10); h.box((.0182, .008, .0), (.003, .009, .09), DARK, .001); guard(h, .004, .072, -.018, .034); grip_(h, -.018, -.018, .028, .098, 20); h.box((0, .060, .150), (.018, .014, .030), PAINT, .003); rail(h, -.045, .065, .055); it.part(h, "Body", "AK BODY", base=True)
    h = Hard(); h.rod((0, .020, .165), (0, .020, .53), .0078, STEEL); h.rod((0, .050, .165), (0, .050, .36), .0095, DARK); h.box((0, .036, .365), (.016, .046, .024), DARK, .003); h.box((0, .040, .490), (.010, .050, .016), DARK, .002); h.rod((0, .060, .490), (0, .078, .490), .002, STEEL); h.rod((0, .020, .53), (0, .020, .565), .0115, DARK, r2=.0095, seg=14); h.rod((0, .020, .565), (0, .020, .5656), .005, "Void", bevel=0)
    h.box((0, .006, .245), (.040, .036, .150), PAINT2, .012); h.box((0, .050, .245), (.032, .022, .130), PAINT2, .009); [h.box((s * .0203, .006, .215 + k * .03), (.002, .010, .016), DARK, .001) for s in (1, -1) for k in range(3)]; h.rod((0, .003, .33), (0, .003, .52), .0028, STEEL, seg=8); it.part(h, "Barrel", "AK BARREL", [(.017, .020, .170), (-.017, .020, .170)])
    h = Hard(); prism(h, [(-.078, .030), (-.078, -.016), (-.15, -.030), (-.33, -.100), (-.345, -.095), (-.330, .004), (-.20, .018)], -.016, .016, PAINT2, "zy"); h.box((0, -.046, -.341), (.034, .108, .010), DARK, .003, (-8, 0, 0)); it.part(h, "Stock", "WOOD STOCK", [(0, .032, -.082)], bevel=.007)
    h = Hard(); bend(h, [(-.018 - .0250 * k + .0006 * k * k, .108 + .0031 * k * k * .5 + .002 * k) for k in range(8)], .022, .058); it.part(h, "Magazine", "CURVED MAG", gadget=True)
    extras(it, (.020, .566), (.0625, .01), (-.012, .275), .0185, .17); it.d.update(grip=[0, -.066, -.036], muzzle=[0, .020, .57], support=[0, .0, .25], action="", travel=0, eject=[.022, .036, .06]); it.done()
def Double():
    it = Item("Double", "BUCKSHOT SHOTGUN", kind="gun", mass=3.1, damage=15, recoil=[12, 19], rpm=170, auto=False, rounds=2, pellets=12, spread=4.6, colors=["Silver", "Brown"])
    h = Hard(); prism(h, [(-.075, .030), (-.060, .046), (.060, .046), (.060, -.012), (-.020, -.022), (-.075, -.016)], -.021, .021, PAINT, "zy"); guard(h, -.055, .030, -.016, .034); [h.box((s * .009, .050, -.060), (.007, .018, .012), STEEL, .002, (-25, 0, 0)) for s in (1, -1)]; h.box((0, .050, -.030), (.008, .006, .030), DARK, .002)
    [h.tube([(s * .0216, .016 + .010 * math.sin(t), -.005 + .004 * t) for t in np.linspace(-9, 9, 30)], .0011, GOLD, seg=4) for s in (1, -1)]; it.part(h, "Body", "SHOTGUN BODY", base=True)
    h = Hard()
    for s in (1, -1): h.rod((s * .0125, .028, .058), (s * .0125, .028, .46), .0125, STEEL, r2=.0118, seg=20); h.rod((s * .0125, .028, .46), (s * .0125, .028, .4606), .0095, "Void", bevel=0)
    h.box((0, .040, .26), (.008, .005, .40), DARK, .001); h.rod((0, .043, .450), (0, .048, .450), .003, GOLD, seg=10); it.part(h, "Barrel", "TWIN BARRELS", [(.0125, .041, .064), (-.0125, .041, .064)])
    h = Hard(); h.box((0, .004, .165), (.044, .026, .190), PAINT2, .010); [h.box((s * .0222, .004, .10 + k * .010), (.0016, .014, .004), BLACK, .0004) for s in (1, -1) for k in range(13)]; it.part(h, "Foreend", "WOOD GRIP", [(0, .006, .262)])
    h = Hard(); prism(h, [(-.072, .030), (-.072, -.014), (-.115, -.046), (-.150, -.056), (-.170, -.034), (-.33, -.092), (-.345, -.086), (-.345, .010), (-.20, .008), (-.13, .020)], -.0165, .0165, PAINT2, "zy"); h.box((0, -.039, -.350), (.035, .104, .012), RUBBER, .005); it.part(h, "Stock", "WOOD STOCK", [(0, .032, -.076)], bevel=.008)
    it.d.update(grip=[0, -.032, -.115], muzzle=[0, .028, .465], support=[0, -.002, .17], action="", travel=0, eject=[.0, .05, -.05]); it.done()

# ---------------------------------------------------------------- blades and bat
def blade(h, pts, w, mat=STEEL):
    """pts: (y, edge x, back x). Thick at the back, nothing at the edge."""
    V, F = [], []; n = len(pts)
    for y, e, b in pts: m = b + (e - b) * .45; V += [(e, y, 0), (m, y, w * .5), (b, y, w * .42), (b, y, -w * .42), (m, y, -w * .5)]
    for i in range(n - 1): F += [[i * 5 + k, i * 5 + (k + 1) % 5, (i + 1) * 5 + (k + 1) % 5, (i + 1) * 5 + k] for k in range(5)]
    F += [[4, 3, 2, 1, 0], [(n - 1) * 5 + k for k in range(5)]]; return h.put(V, F, mat)
def Knife():
    it = Item("Knife", "COMBAT KNIFE", kind="blade", mass=.35, damage=34, edge=True, colors=["Black", "Silver"])
    h = Hard(); h.box((0, -.055, 0), (.028, .110, .019), RUBBER, .007); [h.box((0, -.02 - k * .013, 0), (.030, .004, .0212), BLACK, .001) for k in range(6)]; h.box((0, -.114, 0), (.030, .012, .021), DARK, .003); it.part(h, "Grip", "KNIFE GRIP", base=True)
    h = Hard(); blade(h, [(.0, .016, -.014), (.10, .017, -.014), (.13, .0155, -.0135), (.155, .010, -.010), (.172, .003, -.004), (.182, -.0015, -.002)], .0052); [h.box((-.0125, .022 + k * .008, 0), (.006, .004, .0060), DARK, .0006) for k in range(6)]; it.part(h, "Blade", "SHORT BLADE", [(0, .006, .004)], hot=True)
    h = Hard(); h.box((0, .002, 0), (.062, .009, .024), PAINT, .003); it.part(h, "Guard", "KNIFE GUARD", [(.02, .007, .008)]); it.d.update(grip=[0, -.055, 0], edgeAt=[.017, .08, 0], tip=[0, .182, 0]); it.done()
def Katana():
    it = Item("Katana", "KATANA", kind="blade", mass=1.1, damage=58, edge=True, colors=["Red", "Gold"])
    h = Hard(); h.box((0, -.13, 0), (.028, .255, .022), BLACK, .009)
    for k in range(13): y = -.02 - k * .018; [h.box((0, y, s * .0112), (.030, .0055, .0022), PAINT, .0008, (0, 0, q * 32)) for s in (1, -1) for q in (1, -1)]
    h.box((0, -.260, 0), (.031, .014, .025), GOLD, .004); it.part(h, "Grip", "WRAPPED GRIP", base=True)
    bow = lambda y: -.045 * (y / .72) ** 2; h = Hard(); ys = np.linspace(0, .69, 22); blade(h, [(y, bow(y) + .0155 - .003 * y, bow(y) - .0150 + .003 * y) for y in ys] + [(.715, bow(.715) + .006, bow(.715) - .011), (.735, bow(.735) - .010, bow(.735) - .0115)], .0070); it.part(h, "Blade", "LONG BLADE", [(0, .010, .005), (0, .010, -.005)], hot=True, smooth=25)
    h = Hard(); ring(h, .0, .038, .0, .006, PAINT2, "y", 32, .002); [h.rod((.026 * math.cos(t), -.001, .026 * math.sin(t)), (.026 * math.cos(t), .007, .026 * math.sin(t)), .0055, DARK, seg=12) for t in np.linspace(0, 6.283, 7)[:-1]]; h.box((0, .013, 0), (.034, .018, .011), PAINT2, .002); it.part(h, "Guard", "ROUND GUARD", [(.024, .006, .0)]); it.d.update(grip=[0, -.10, 0], edgeAt=[.010, .35, 0], tip=[bow(.735), .735, 0]); it.done()
def Bat():
    it = Item("Bat", "SPIKED BAT", kind="club", mass=1.3, damage=40, spikes=True, colors=["Brown", "Silver"]); P = [(0, -.34), (.021, -.338), (.0225, -.325), (.0150, -.312), (.0135, -.20), (.0165, -.05), (.027, .15), (.0325, .30), (.0325, .42), (.028, .450), (.015, .463), (0, .466)]
    h = Hard(); h.lathe(P, WOOD, 26); pts = [((.0142 + .001) * math.cos(t), -.30 + .17 * t / 100, .0152 * math.sin(t)) for t in np.linspace(0, 100, 260)]; h.tube(pts, .0026, LEATHER, seg=4); it.part(h, "Bat", "WOODEN BAT", base=True, smooth=50)
    rad = lambda y: np.interp(y, [.15, .30, .42, .45], [.027, .0325, .0325, .028])
    for nm, lab, ys, off in (("SpikesA", "SPIKE BAND", (.18, .25), 0), ("SpikesB", "SPIKE BAND", (.33, .40), .4)):
        h = Hard()
        for y in ys:
            r = rad(y); ring(h, r - .002, r + .0026, y - .007, .014, PAINT2, "y", 26, .001)
            for k in range(7): t = off + k * .8976 + y * 9; d = A(math.cos(t), .12, math.sin(t)); h.rod(A(0, y, 0) + d * (r - .002), A(0, y, 0) + d * (r + .042), .0048, STEEL, r2=.0004, seg=8, bevel=.0001)
        it.part(h, nm, lab, [(0, ys[0], rad(ys[0]) + .003), (0, ys[1], -rad(ys[1]) - .003)])
    it.d.update(grip=[0, -.22, 0]); it.done()

GUNS = "Pistol SMG Rifle AK Shotgun Double Revolver HandCannon MachinePistol SawedOff PDW DrumGun Carbine Bullpup LMG Minigun Marksman Sniper Lever DrumShotgun GrenadeLauncher StarBlaster PocketPistol LongSlide TargetPistol Derringer SnubRevolver RayPistol Broomhandle TacPistol BattleRifle ScoutRifle NightSMG PumpShorty NailGun RailGun".split()
def gunmode(name, G):
    """Guns are made with soft, moulded shapes. See guncraft.py."""
    import ironlib, guncraft, items; items.Hard = G["Hard"] = guncraft.Soft if name in GUNS else ironlib.Hard
ALL = [Shield, Hammer, Axe, Pistol, SMG, Rifle, AK, Shotgun, Double, Knife, Katana, Bat]
LOOK = dict(Steel=(.55, .56, .58, 1, .3), DarkSteel=(.13, .135, .15, 1, .42), Paint=(.05, .12, .45, .6, .3), Paint2=(.55, .03, .03, .6, .3), Wood=(.25, .11, .045, 0, .55), Leather=(.16, .07, .035, 0, .6), Rubber=(.025, .025, .028, 0, .65), Gold=(.75, .48, .14, 1, .28), Cloth=(.035, .12, .05, 0, .85), Glow=(.3, .85, 1, 0, .3), Black=(.02, .02, .022, .3, .45), Copper=(.75, .32, .15, 1, .3), Glass=(.1, .15, .2, 0, .05), Red=(.6, .02, .015, 0, .35), Void=(.002, .002, .002, 0, .9), RedDot=(1, .02, .02, 0, .3))
COL = {"Blue": (.02, .10, .50), "Red": (.48, .015, .015), "Silver": (.5, .51, .53), "Brown": (.22, .095, .04), "Purple": (.20, .03, .42), "Orange": (.85, .26, .02), "Green": (.025, .13, .05), "Gold": (.72, .45, .12), "Black": (.022, .022, .025)}
def look(colors):
    for m in bpy.data.materials:
        r, g, b, me, ro = LOOK.get(m.name, (.5, .5, .5, 0, .5)); c1, c2 = COL[colors[0]], COL[colors[1]]
        if m.name in ("Paint", "Weave"): r, g, b = c1
        if m.name == "Paint2": r, g, b = c2
        m.use_nodes = True; t = m.node_tree; p = t.nodes.get("Principled BSDF"); p.inputs["Metallic"].default_value = me; p.inputs["Roughness"].default_value = ro
        v = t.nodes.new("ShaderNodeVertexColor"); v.layer_name = "Col"; base = t.nodes.new("ShaderNodeRGB"); base.outputs[0].default_value = (r, g, b, 1); src = base.outputs[0]
        if m.name in ("Paint", "Cloth", "Weave"):       # armor carries its second color in alpha
            for lim, c in ((.75, c2), (.25, (.5, .51, .53))):
                k = t.nodes.new("ShaderNodeMath"); k.operation = "LESS_THAN"; k.inputs[1].default_value = lim; t.links.new(v.outputs[1], k.inputs[0]); x = t.nodes.new("ShaderNodeMix"); x.data_type = "RGBA"; x.inputs[7].default_value = (*c, 1); t.links.new(k.outputs[0], x.inputs[0]); t.links.new(src, x.inputs[6]); src = x.outputs[2]
            if m.name == "Cloth": src0 = src
        mu = t.nodes.new("ShaderNodeVectorMath"); mu.operation = "MULTIPLY"; t.links.new(src, mu.inputs[0]); t.links.new(v.outputs[0], mu.inputs[1]); t.links.new(mu.outputs[0], p.inputs["Base Color"])
        if m.name in ("Glow", "RedDot"): p.inputs["Emission Color"].default_value = (r, g, b, 1); p.inputs["Emission Strength"].default_value = 6
def picture(name, colors):
    """A nice render of the finished item."""
    from mathutils import Vector
    look(colors); sc = bpy.context.scene; obs = [o for o in bpy.data.objects if o.type == "MESH"]; gun = name in ("Pistol", "SMG", "Rifle", "Shotgun", "AK", "Double"); bare = name in ("Suit", "Tyrant", "NightClaw", "RedMender", "BadgerClaw")
    for o in obs: o.hide_render = gun and o.name in ("Suppressor", "RedDot", "Foregrip", "Flashlight") and name in ("Pistol", "Shotgun", "AK")
    pts = np.concatenate([np.array([(o.matrix_world @ v.co)[:] for v in o.data.vertices]) for o in obs if not o.hide_render]); c = (pts.min(0) + pts.max(0)) / 2; r = np.linalg.norm(pts - c, axis=1).max()
    d = Vector(conv(A(*((-2.2, .7, .9) if gun else (1.0, .35, 2.2) if bare or name == "Shield" else (.7, .25, 2.2))))).normalized(); cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); cam.data.type = "ORTHO"; cam.data.ortho_scale = r * (1.9 if bare else 2.05); cam.location = Vector(c) + d * r * 5; cam.rotation_euler = d.to_track_quat("Z", "Y").to_euler(); sc.camera = cam
    for v, e, s, k in (((2, 2.5, 2.5), 32, 1.2, (1, .95, .88)), ((-2.5, 1, 1.5), 16, 1.5, (.65, .8, 1)), ((0, 2, -3), 30, 1, (1, .9, .8)), ((-3, .5, -1), 14, 1.2, (.8, .9, 1))):
        l = bpy.data.objects.new("l", bpy.data.lights.new("l", "AREA")); l.data.energy = e * r * r * 9; l.data.size = s * r * 2; l.data.color = k; sc.collection.objects.link(l); l.location = Vector(c) + Vector(conv(A(*v))) * r * 1.3; l.rotation_euler = (Vector(c) - l.location).to_track_quat("-Z", "Y").to_euler()
    w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.06, .066, .078, 1); sc.world = w; sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = int(os.environ.get("IRON_SAMPLES", "10")); sc.cycles.max_bounces = 3; sc.cycles.use_denoising = True; sc.view_settings.look = "AgX - Medium High Contrast"
    k = int(os.environ.get("IRON_PX", "420")); sc.render.resolution_x = sc.render.resolution_y = k; sc.render.filepath = os.path.normpath(os.path.join(HERE, "..", "Shots", "item_" + name + ".png")); bpy.ops.render.render(write_still=True)
if __name__ == "__main__":
    want = [a for a in (sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])]
    for f in ALL:
        if want and f.__name__ not in want: continue
        reset(); gunmode(f.__name__, globals()); f(); it = json.load(open(os.path.join(INFO, f.__name__ + ".json"))); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "item_" + f.__name__ + ".blend"))
        if not os.environ.get("IRON_NOPIC"): picture(f.__name__, it["colors"])
