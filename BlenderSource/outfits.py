"""Clothes from the mirror: army, gangster, nerd, builder and the big guy with the donut. They go over the gorilla's own fur.
blender -b --python outfits.py"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from suits import *
from suits import st
FABRIC, GLOSS = "Fabric", "Gloss"; RED, YELLOW, CARD, BLACK = "Red", "Yellow", "Card", "Black"
sh = lambda P: (P[..., 0], Y(P), Z(P))
def noise(P, f, seed=0.):
    x, y, z = [P[..., i] * f + seed * (i + 1.7) for i in range(3)]; return (np.sin(x * 1.3 + 2 * np.sin(y * .9 + z)) + np.sin(y * 1.7 + 2 * np.sin(z * 1.1 + x * .7)) + np.sin(z * 1.5 + 2 * np.sin(x * .8 + y * 1.2))) / 3
def body(P): return sminn(torsoM(P, .6), bellyM(P, .003), .02)
def rgb(S, c, where=None):
    c = np.broadcast_to(np.array(c, float), S.c[..., :3].shape) if not isinstance(c, np.ndarray) or c.ndim == 1 else c
    S.c[..., :3] = c if where is None else np.where(where[..., None], c, S.c[..., :3])
def folds(P, k=1.): return .0028 * k * noise(P * A(1, .55, 1), 34) + .0016 * k * noise(P, 75, 3)
def shirt(name, paint, out=.014, lo=.335, sleeve=True, neck=.974, front=None, arm=.300, tank=False, extra=None):
    """A piece of clothing around the chest and belly: paint gets the points and the shape and gives the colors."""
    hole = (lambda P: ell(mirror(P), (.262, .880, -.005), (.090, .130, .115))) if tank else (lambda P: ell(mirror(P), (.290, .872, -.005), (.060, .088, .092)))
    def fn(P):
        S = Sculpt(P); b = body(P); d = b - out - folds(P) * st((.95 - Y(P)) / .1); d = d - .006 * np.exp(-((Y(P) - lo - .016) / .010) ** 2)
        nk = ell(P, (0, neck + .060, .035), (.108, .082 if not tank else .135, .118)); d = d - .004 * np.exp(-((nk - .007) / .006) ** 2)
        if extra: d = np.minimum(d, extra(P, b))
        w = np.maximum(d, -(b - out + .010)); w = smaxx(w, lo - Y(P), .004); w = smaxx(w, -nk, .004); w = smaxx(w, -hole(P), .005); w = np.maximum(w, Y(P) - 1.005)
        if front: w = smaxx(w, -front(P), .004)
        S.d = w; rgb(S, paint(P, d, nk)); return S.res()
    sculpt(name, fn, (-.34, lo - .03, -.25), (.34, 1.02, .30), .0062, FABRIC, .17, ao=.03)
    if not sleeve: return
    for s, n in ((1, "R"), (-1, "L")):
        l, r = sorted((s * .17, s * .47)); al = along(s)
        def fn2(P, s=s, al=al):
            S = Sculpt(P); b = armM(P, s, 0); a = al(P); d = b - out * .85 - folds(P, .8) - .004 * np.exp(-((a - arm + .010) / .006) ** 2); w = np.maximum(d, -(b - out * .85 + .009)); w = smaxx(w, a - arm, .004); w = smaxx(w, .175 - X(P) - .12 * (Y(P) - .86), .004); S.d = w; rgb(S, paint(P, d, a * 0 + 1)); return S.res()
        sculpt("Arm" + n, fn2, (l, .48, -.17), (r, 1.0, .14), .0062, FABRIC, .17, ao=.03)
def cloth(c, v=.16):
    c = A(*c); return lambda P, d, nk: c * (1 + v * noise(P, 120))[..., None]
def camo(P, d=None, nk=None):
    a, b, c = noise(P, 26), noise(P, 30, 5), noise(P, 34, 9); o = np.broadcast_to(A(.155, .17, .075), P.shape).copy(); o[a > .22] = (.065, .085, .035); o[b > .30] = (.24, .20, .115); o[c > .42] = (.025, .026, .020); return o * (1 + .1 * noise(P, 150))[..., None]
def dome(name, fn, col, mat, lo=(-.20, -.10, -.22), hi=(.20, .24, .26), step=.0048, ratio=.35):
    def f(P):
        S = Sculpt(P); Q = mirror(P) - H0; S.d = fn(Q); rgb(S, col(Q, P) if callable(col) else col); return S.res()
    return sculpt(name, f, H0 + A(*lo), H0 + A(*hi), step, mat, ratio, ao=.02)
head = lambda Q, g: ell(Q, (0, .030, -.012), (.118 + g, .142 + g, .138 + g))
def shell(Q, g, t, cut): return smaxx(np.maximum(head(Q, g), -head(Q, g - t)), cut, .004)
def loop(y, rx, rz, z0, n=40, a0=0, a1=360): return [H0 + A(rx * math.sin(t), y, z0 + rz * math.cos(t)) for t in np.radians(np.linspace(a0, a1, n))]

def Military():
    shirt("Shirt", camo)
    def vest(P):
        S = Sculpt(P); b = body(P); Q = mirror(P); d = b - .034; w = np.maximum(d, -(b - .020)); w = smaxx(w, .60 - Y(P), .008); w = smaxx(w, Y(P) - .925, .008); w = smaxx(w, X(P) - (.115 + .35 * np.clip(.80 - Y(P), 0, .15)), .008)
        for x, y in ((.0, .660), (.072, .660)): w = np.minimum(w, np.maximum(box(Q, (x, y, .185), (.031, .046, .05), .007), -(b - .030)))
        w = np.minimum(w, np.maximum(box(P, (.07, .845, .18), (.036, .022, .05), .005), -(b - .030))); web = np.abs((Y(P) - .60) % .036 - .018) - .006; S.d = w - .0022 * st(-web / .002) * (Z(P) > 0); c = np.broadcast_to(A(.085, .088, .050), P.shape).copy(); c[web < 0] *= 1.35; flap = (Y(P) > .682) & (Y(P) < .712) & (Z(P) > .13); c[flap] *= .7; rgb(S, c); return S.res()
    sculpt("Vest", vest, (-.24, .55, -.24), (.24, .97, .28), .0058, FABRIC, .32, ao=.02); h = Hard(); [h.tube([(s * .085, .90, .140), (s * .115, .985, .05), (s * .115, .985, -.06), (s * .085, .90, -.165)], .014, LEATHER, 8) for s in (1, -1)]; h.build("Straps", smooth=50)
    dome("Hat", lambda Q: smaxx(np.maximum(head(Q, .034) - .003 * noise(Q, 60), -head(Q, .020)), (.040 - .10 * np.clip(-Q[..., 2], 0, .09) - .045 * st((X(Q) - .06) / .05)) - Q[..., 1], .005), lambda Q, P: camo(P), FABRIC)
    h = Hard(); h.tube(loop(.082, .157, .176, -.012), .0075, DARK, 7, closed=True); [h.tube([H0 + A(s * .045 + .034 * math.cos(t), .118 + .024 * math.sin(t), .150 - .05 * abs(s * .045 + .034 * math.cos(t)) ** 1.3) for t in np.linspace(0, 6.28, 15)[:-1]], .0075, DARK, 7, closed=True) for s in (1, -1)]; [h.box(H0 + A(s * .046, .118, .143), (.066, .046, .010), GLASS, .004, (-18, s * 14, 0)) for s in (1, -1)]; h.tube([H0 + A(.126, .03, .03), H0 + A(.108, -.06, .065), H0 + A(.05, -.128, .09), H0 + A(-.05, -.128, .09), H0 + A(-.108, -.06, .065), H0 + A(-.126, .03, .03)], .006, LEATHER, 7); h.build("Goggles", smooth=50)
def Gangster():
    def hood(P, b): Q = mirror(P); return np.minimum(np.maximum(cap(Q, (0, .925, -.140), (.115, .955, -.070), .052, .040), -(b - .004)), 9)
    def paint(P, d, nk): c = cloth((.020, .020, .024), .25)(P, d, nk); z = (np.abs(P[..., 0]) < .006) & (Z(P) > .05) & (Y(P) < .93) & (nk != 1); c[z] = (.45, .36, .10); hem = Y(P) < .372; c[hem & (nk != 1)] = (.30, .012, .012); pk = (np.abs(X(P) - .095) < .004) & (Y(P) < .50) & (Y(P) > .41) & (Z(P) > .05) & (nk != 1); c[pk] = (.30, .012, .012); return c
    shirt("Shirt", paint, out=.020, neck=.968, arm=.325, extra=hood); h = Hard()
    C = [(s * .115 * math.sin(t), .985 - .165 * (1 - math.cos(t)) / 2 * 1.25, 0) for s in (1,) for t in np.linspace(0, 6.283, 41)[:-1]]
    def front(x, y):
        for z in np.arange(.34, -.3, -.002):
            if body(A(x, y, z)[None])[0] < .030: return z
        return 0.
    L = [(x, y, front(x, y) if y < .955 else -.02 - .0 + .10 * (1 - min(1, abs(x) / .12)) * 0) for x, y, _ in C]; L = [p for p in L if p[1] < .955]; L = sorted(L, key=lambda p: math.atan2(p[0], .9 - p[1])); [h.ball(p, .0095, GOLD, 10) if hasattr(h, "ball") else h.rod(A(*p) - A(0, .006, 0), A(*p) + A(0, .006, 0), .0085, GOLD, seg=8) for p in np.array([A(*L[i]) * (1 - f) + A(*L[i + 1]) * f for i in range(len(L) - 1) for f in (0, .5)])]
    b = A(*min(L, key=lambda p: p[1])); h.rod(b + A(0, -.040, -.002), b + A(0, -.040, .010), .034, GOLD, seg=28); prism(h, [(b[0] + x, b[1] - .040 + y) for x, y in ((-.015, -.014), (-.005, -.014), (-.005, .002), (.005, -.014), (.015, -.014), (.015, .016), (.005, .0), (-.015, .016))], b[2] + .010, b[2] + .014, "GemGold"); h.build("Chain", smooth=50)
    def cp(Q): d = shell(Q, .020, .010, .052 - Q[..., 1]); v = ell(Q, (0, .062, -.155), (.105, .0095, .100)); return np.minimum(np.maximum(d, -np.maximum(np.maximum(box(Q, (0, .085, .15), (.045, .030, .06), .012), .066 - Q[..., 1]), -9)), np.maximum(v, -head(Q, .010)))
    dome("Hat", cp, lambda Q, P: np.where(((Q[..., 1] < .066) | (np.abs(np.sin(np.arctan2(Q[..., 0], Q[..., 2] + .012) * 3)) < .03))[..., None], A(.012, .012, .014), A(.42, .012, .014)), FABRIC, lo=(-.20, -.02, -.29)); shades("Glasses", True)
def shades(name, dark):
    h = Hard(); m, l = (BLACK, "Black") if dark else (BLACK, None)
    for s in (1, -1):
        c = H0 + A(s * .047, .024, .139); P = [c + A((.040 if dark else .036) * math.copysign(abs(math.cos(t)) ** (.6 if dark else 1), math.cos(t)), (.026 if dark else .034) * math.copysign(abs(math.sin(t)) ** (.6 if dark else 1), math.sin(t)), -.5 * abs(.0 + s * .04 * math.cos(t) + .02) ** 1.4 * 1.0) for t in np.linspace(0, 2 * math.pi, 25)[:-1]]; h.tube(P, .0048, m, 7, closed=True)
        if dark: h.box(c + A(s * .002, 0, -.006), (.070, .044, .006), "Void", .003, (0, s * 10, 0))
        h.tube([c + A(s * .038, .008, -.008), H0 + A(s * .122, .032, .060), H0 + A(s * .128, .030, -.02)], .0045, m, 7)
    h.tube([H0 + A(-.014, .032, .146), H0 + A(0, .036, .149), H0 + A(.014, .032, .146)], .0045, m, 7)
    if not dark: h.box(H0 + A(0, .035, .148), (.016, .013, .013), WHITE_, .002, (0, 0, 8))
    h.build(name, smooth=50)
WHITE_ = "Card"
def Nerd():
    def paint(P, d, nk): c = cloth((.60, .64, .70), .05)(P, d, nk); g = ((np.abs((P[..., 0]) % .032 - .016) < .0012) | (np.abs(Y(P) % .032 - .016) < .0012)); c[g] = (.16, .24, .46); pl = (np.abs(X(P)) < .016) & (Z(P) > .03) & (nk != 1); c[pl] = (.66, .68, .72); return c
    shirt("Shirt", paint, out=.013, neck=.985, arm=.235); h = Hard()
    def fr(x, y, back=False):
        for z in np.arange(.34, -.3, -.002) if not back else np.arange(-.34, .3, .002):
            if body(A(x, y, z)[None])[0] < .0175: return z
        return 0.
    for s in (1, -1): X0 = lambda y: s * (.070 + .05 * st((y - .55) / .35) * .6); h.tube([(X0(y), y, fr(X0(y), y)) for y in np.linspace(.36, .93, 20)] + [(s * .105, .982, .03), (s * .105, .985, -.05)] + [(X0(y), y, fr(X0(y), y, True)) for y in np.linspace(.93, .36, 20)], .0085, RED, 6); h.box((X0(.50), .50, fr(X0(.50), .50) + .008), (.024, .020, .008), GOLD, .003)
    for y in (.86, .78, .70, .62, .54, .46): z = fr(0, y); h.rod((0, y, z), (0, y, z + .005), .0065, CARD, seg=12)
    z = fr(.118, .80); h.box((.112, .795, z + .004), (.058, .060, .007), CARD, .003, (0, 20, 0)); [h.rod((.095 + k * .014, .805, z + .010 - k * .004), (.095 + k * .014, .850, z + .008 - k * .004), .0042, m, seg=8) for k, m in enumerate(("Blue", "Red", "Black"))]; h.build("Braces", smooth=50)
    h = Hard(); z = fr(0, .925) + .020; [prism(h, [(s * .006, .925 - .008), (s * .060, .925 - .030), (s * .060, .925 + .030), (s * .006, .925 + .008)][::s], z - .009, z + .009, RED) for s in (1, -1)]; h.box((0, .925, z + .003), (.022, .024, .024), RED, .006); h.build("Tie", smooth=40, bevel=.003); shades("Glasses", False)
    dome("Hat", lambda Q: np.maximum(smaxx(np.maximum(head(Q, .012) - .004 * np.abs(np.sin(Q[..., 0] * 260)) , -head(Q, -.004)), np.maximum(.075 - Q[..., 1], -9), .006), .0 - 9 + 0 * Q[..., 0]), lambda Q, P: np.broadcast_to(A(.055, .022, .010), P.shape), FABRIC)   # neatly combed hair
def Builder():
    def paint(P, d, nk):
        c = cloth((.95, .17, .008), .06)(P, d, nk); a = nk == 1; band = np.abs(Y(P) - .48) < .024; band |= np.abs(Y(P) - .62) < .024; band |= (np.abs(X(P) - .105) < .020) & (Y(P) > .62); edge = np.abs(Y(P) - .48) < .032; edge |= np.abs(Y(P) - .62) < .032; edge |= (np.abs(X(P) - .105) < .027) & (Y(P) > .62); c[edge & ~a] = (.60, .80, .02); c[band & ~a] = (.66, .68, .70); zip_ = (np.abs(P[..., 0]) < .007) & (Z(P) > 0) & ~a; c[zip_] = (.03, .03, .03); g = cloth((.10, .115, .14), .2)(P, d, nk); return np.where(a[..., None] if a.any() else False, g, c)
    shirt("Shirt", paint, out=.018, neck=.965, arm=.215, lo=.36); dome("Hat", lambda Q: np.minimum(shell(Q, .030, .012, .050 - Q[..., 1]) - 0, 9) - .0045 * np.exp(-(Q[..., 0] / .012) ** 2) * (Q[..., 1] > .1) - .003 * np.exp(-((X(Q) - .045) / .010) ** 2) * (Q[..., 1] > .1), A(.95, .50, .008), GLOSS)
    def brim(Q): r = ell(Q, (0, .052, .012), (.166, .010, .205)); return np.maximum(r, -head(Q, .016))
    dome("Brim", brim, A(.95, .50, .008), GLOSS); h = Hard()
    B = [(.0 + R_ * math.sin(t), .395, 0) for R_, t in ()]
    w = waist(lambda P: body(P) - .020, .395); L = [A(*w(t)) for t in np.linspace(0, 2 * math.pi, 41)[:-1]]; h.tube(L, .013, LEATHER, 6, closed=True); [h.tube([A(*p) + A(0, d, 0) for p in L], .010, LEATHER, 6, closed=True) for d in (.014, -.014)]; f = A(*w(0)); h.box(f + A(0, 0, .016), (.058, .046, .012), STEEL, .004)
    for a, hh in ((-1.0, .085), (-.62, .065), (.75, .08)): p = A(*w(a)) + A(math.sin(a), 0, math.cos(a)) * .030; h.box(p + A(0, -.020, 0), (.075, hh, .046), LEATHER, .010, (0, math.degrees(a), 0)); h.rod(p + A(.012, 0, 0), p + A(.014, .060, .004), .008, YELLOW, seg=8); h.rod(p + A(-.014, 0, 0), p + A(-.016, .045, .002), .006, STEEL, seg=8)
    h.build("ToolBelt", smooth=40)
def BigGuy():
    spots = [(.05, .70, .020), (-.07, .62, .026), (.02, .54, .016), (.09, .50, .022), (-.03, .78, .013), (-.10, .48, .014)]
    def paint(P, d, nk):
        c = cloth((.74, .72, .66), .05)(P, d, nk); rib = np.abs(np.sin(np.arctan2(P[..., 0], Z(P) + .02) * 60)) < .25; c[rib] *= .90; n = .35 * noise(P, 90)
        for i, (x, y, r) in enumerate(spots): q = np.sqrt((P[..., 0] - x) ** 2 + (Y(P) - y) ** 2) < r * (1 + n); c[q & (Z(P) > 0)] = ((.45, .035, .012), (.55, .32, .03), (.20, .09, .035))[i % 3]
        return c
    shirt("Shirt", paint, out=.016, neck=.930, sleeve=False, lo=.40, tank=True)
    dome("Hat", lambda Q: shell(Q, .016, .010, .070 - Q[..., 1]), lambda Q, P: np.stack([np.where(k := (np.floor((np.arctan2(P[..., 0], Q[..., 2] + .012) + math.pi) / (math.pi / 3)) % 3) == 0, .60, np.where(np.floor((np.arctan2(P[..., 0], Q[..., 2] + .012) + math.pi) / (math.pi / 3)) % 3 == 1, .75, .02)), np.where(k, .02, np.where(np.floor((np.arctan2(P[..., 0], Q[..., 2] + .012) + math.pi) / (math.pi / 3)) % 3 == 1, .48, .10)), np.where(k, .02, np.where(np.floor((np.arctan2(P[..., 0], Q[..., 2] + .012) + math.pi) / (math.pi / 3)) % 3 == 1, .03, .55))], -1), FABRIC)
    h = Hard(); t = H0 + A(0, .186, -.012); h.rod(t, t + A(0, .045, 0), .005, STEEL, seg=8); [h.box(t + A(s * .040, .045, 0), (.075, .004, .024), RED if s > 0 else YELLOW, .001, (s * 18, 0, 0)) for s in (1, -1)]; h.ball(t + A(0, .050, 0), .009, YELLOW, 10) if hasattr(h, "ball") else h.rod(t + A(0, .044, 0), t + A(0, .056, 0), .008, YELLOW, seg=10); h.build("Propeller", smooth=40)
def Donut():
    for k in range(3): donut(k)
def donut(stage):
    cuts = [A(.052, 0, .040), A(-.030, 0, .058), A(.046, 0, -.022), A(-.058, 0, .020)][:(0, 1, 4)[stage]]; bite = lambda P: np.min([np.linalg.norm(P - c, axis=-1) - .027 + .002 * np.sin(np.arctan2(P[..., 0] - c[0], P[..., 2] - c[2]) * 7) for c in cuts], axis=0) if cuts else np.full(P.shape[:-1], 9.)
    R_, r_ = .040, .021; tor = lambda P, g=0: np.sqrt((np.sqrt(P[..., 0] ** 2 + Z(P) ** 2) - R_) ** 2 + (Y(P) * 1.12) ** 2) - r_ - g
    def dough(P): S = Sculpt(P); S.d = smaxx(tor(P), -bite(P), .002); inside = bite(P) < .0035; rgb(S, np.where(inside[..., None], A(.72, .48, .20), A(.46, .22, .070)) * (1 + .25 * np.exp(-(Y(P) / .005) ** 2))[..., None]); return S.res()
    def ice(P): S = Sculpt(P); a = np.arctan2(P[..., 0], Z(P)); w = np.maximum(tor(P, .0032), -(Y(P) - .001 + .005 * np.sin(a * 5) + .003 * np.sin(a * 9 + 1))); S.d = np.maximum(w, -bite(P)); rgb(S, A(.85, .18, .36)); return S.res()
    sculpt("Dough%d" % stage, dough, (-.068, -.03, -.068), (.068, .03, .068), .0022, FABRIC, .16); sculpt("Icing%d" % stage, ice, (-.072, -.03, -.072), (.072, .034, .072), .0020, GLOSS, .16); h = Hard(); q = np.random.RandomState(4)
    for k in range(46):
        a = q.rand() * 6.283; f = (q.rand() - .5) * 2.0; n = A(math.sin(a) * math.sin(f), math.cos(f) / 1.12, math.cos(a) * math.sin(f)); p = A(math.sin(a) * R_, 0, math.cos(a) * R_) + A(math.sin(a) * math.sin(f) * (r_ + .0036), math.cos(f) * (r_ + .0036) / 1.12, math.cos(a) * math.sin(f) * (r_ + .0036))
        if bite(p[None])[0] < .003: continue
        d = np.cross(n, q.rand(3) - .5); d = d / np.linalg.norm(d) * .0036; h.rod(p - d, p + d, .0013, ("Card", "Blue", "Yellow", "Green", "Red")[k % 5], seg=6)
    h.build("Sprinkles%d" % stage, smooth=40)
if __name__ == "__main__":
    want = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for f in (Military, Gangster, Nerd, Builder, BigGuy, Donut):
        if want and f.__name__ not in want: continue
        try: reset(); f(); export("Outfit_" + f.__name__); print([o.name + " %d" % sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects], flush=True)
        except Exception: traceback.print_exc()
