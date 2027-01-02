"""The five suits, modelled over the gorilla's own muscles: a dark ribbed layer underneath, with separate raised plates on top.
All our own designs.   blender -b --python suits.py -- Suit Tyrant NightClaw RedMender BadgerClaw   (no names = all)"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arsenal2 import *
import arsenal2, items, traceback, json
from items import ring, prism, eyeglow, bpy, INFO
H0 = HEADC; WEAVE = "Weave"
st = lambda x: (lambda t: t * t * (3 - 2 * t))(np.clip(x, 0, 1))
X = lambda P: np.abs(P[..., 0]); Y = lambda P: P[..., 1]; Z = lambda P: P[..., 2]
def lobe(x, y, cx, cy, wx, wy, e=3.): return np.sqrt(np.clip(1 - np.abs((x - cx) / wx) ** e - np.abs((y - cy) / wy) ** e, 0, 1))
MAIN, SECOND, BARE = 1., .5, 0.
def layers(base, panels, open_=(), thick=.011, under=(.16, BARE), rib=None, engrave=()):
    """panels: (region, height, edge width, color, tint). A region is below 0 inside. rib: a fine pattern on what lies between them. engrave: thin cut lines."""
    def fn(P):
        S = Sculpt(P); b = base(P); lift = np.zeros_like(b); al = np.full(b.shape, float(under[1])); rgb = np.full(b.shape, float(under[0])); near = np.full(b.shape, 1e3); cover = np.zeros_like(b)
        for r, h, w, a, t in panels:
            v = r(P); s = st(-v / w); up = h * s; on = v < 0; lift = np.where(on, np.maximum(up, lift * (1 - s)), lift); hard = np.abs(al - a) > .7; q = np.clip(.5 - v / .016, 0, 1); al = np.where(hard, np.where(on, a, al), al * (1 - q) + a * q); q = np.clip(.5 - v / .005, 0, 1); rgb = rgb * (1 - q) + t * q; near = np.where(on, np.abs(v), np.minimum(near, np.abs(v))); cover = np.maximum(cover, s)
        if rib is not None: lift = lift + rib(P) * (1 - cover)
        g = np.zeros_like(b)
        for l in engrave: g = np.maximum(g, np.exp(-(l(P) / .0026) ** 2))
        d = b - lift + .0022 * g; rgb = rgb * (1 - .55 * np.exp(-(near / .0028) ** 2)) * (1 - .6 * g); w = np.maximum(d, -(b + thick))
        for o in open_: w = smaxx(w, -o(P), .003)
        S.d = w; S.c[..., :3] = np.where(d < -thick * .8, .14, rgb)[..., None]; S.c[..., 3] = np.where(d < -thick * .8, 0., al); return S.res()
    return fn
ribs = lambda per, h=.0022: lambda P: h * np.abs(np.sin(Y(P) * math.pi / per))
both = lambda *r: lambda P: np.max([q(P) for q in r], axis=0)
any_ = lambda *r: lambda P: np.min([q(P) for q in r], axis=0)
grow = lambda r, x: lambda P: r(P) - x
def poly(pts):
    """A region drawn as a polygon on the front, x is measured from the middle (both sides the same)."""
    V = [A(*p) for p in pts]
    def f(P):
        p = np.stack([X(P), Y(P)], -1); d = np.full(p.shape[:-1], 1e9); s = np.ones(p.shape[:-1]); n = len(V)
        for i in range(n):
            a, b = V[i], V[i - 1]; e = b - a; w = p - a; q = w - e * np.clip((w @ e) / (e @ e), 0, 1)[..., None]; d = np.minimum(d, (q * q).sum(-1)); c1 = p[..., 1] >= a[1]; c2 = p[..., 1] < b[1]; c3 = e[0] * w[..., 1] > e[1] * w[..., 0]; s = np.where((c1 & c2 & c3) | (~c1 & ~c2 & ~c3), -s, s)
        return s * np.sqrt(d)
    return f
FR = lambda P: .005 - Z(P); BK = lambda P: Z(P) + .005

# ---------------------------------------------------------------- the body under it
def torsoM(P, pec=1.):
    Q = mirror(P); d = DM.torso(Q) - .006; d = sminn(d, ell(Q, (.088, .842, .088), (.098, .068, .052 * (.8 + .2 * pec))), .016); d = sminn(d, ell(Q, (.150, .745, -.015), (.062, .125, .088)), .03)
    d = sminn(d, cap(Q, (.03, 1.000, -.030), (.170, .935, -.020), .050, .050), .03); d = sminn(d, cap(Q, (0, .93, -.01), (0, 1.055, .010), .100, .084), .03)
    return d + .006 * np.exp(-(Q[..., 0] / .010) ** 2) * st((Z(P) - .05) / .05) * st((Y(P) - .76) / .03) * st((.93 - Y(P)) / .04) + .010 * np.exp(-(Q[..., 0] / .016) ** 2) * st((-Z(P) - .05) / .05)
def bellyM(P, abs_=.011):
    Q = mirror(P); x, y = Q[..., 0], Y(P); d = np.minimum(DM.torso(Q) - .004, 9); f = st((Z(P) - .02) / .06); a = 0
    for c, w in ((.628, .030), (.572, .029), (.515, .029), (.450, .038)): a = np.maximum(a, lobe(x, y, .041, c, .037, w))
    for k in range(4): a = np.maximum(a, .75 * lobe(x + (y - .55) * .5, y - .35 * (x - .12), .128, .645 - .060 * k, .036, .026))
    return d - abs_ * a * f
def armM(P, s, big=1.):
    Q = P * A(s, 1, 1); d = sminn(cap(Q, SHO, DM.EL, .074, .060), ell(Q, (DM.SH + DM.EL) / 2 + A(.004, .035, .034), (.056, .105, .050), (0, 0, 17)), .022); d = sminn(d, ell(Q, (DM.SH + DM.EL) / 2 + A(.006, .050, -.040), (.056, .125, .046), (0, 0, 17)), .022)
    d = sminn(d, ell(Q, (.252, .872, -.005), (.078, .082, .084)), .025); return sminn(d, cap(Q, (.350, .545, -.048), (.349, .480, -.043), .068, .070), .02) - .004 * big
SHO = A(.246, .860, -.006)
def foreM(P, s):
    Q = P * A(s, 1, 1); d = cap(Q, (.3485, .500, -.045), (.342, .215, -.016), .064, .047); return sminn(d, ell(Q, (.352, .405, -.028), (.064, .095, .058)), .02)
along = lambda s: lambda P: (P * A(s, 1, 1) - A(.262, .835, -.008)) @ A(.271, -.956, -.118)
def side(s, c): return lambda P: np.arctan2(Z(P) - c[2], P[..., 0] * s - c[0])        # 0 outside, +90 in front, 180 to the body
def sector(ang, mid, half, r=.07): return lambda P: (np.abs((ang(P) - math.radians(mid) + math.pi) % (2 * math.pi) - math.pi) - math.radians(half)) * r
def span(f, a, b): return lambda P: np.maximum(a - f(P), f(P) - b)
ARMHOLE = lambda P: ell(mirror(P), (.262, .872, -.005), (.072, .096, .098))
def gapped(Q, g):
    """The gorilla's hand with the fingers apart, so a metal glove has real fingers and not a mitten."""
    K = DM.HK; q = Q - (DM.WR + DM.DN * .05 * K); L = np.stack([q @ DM.OUTW, q @ DM.DN, q @ DM.FW], -1); d = box(L, (0, 0, 0), A(.014, .040, .040) * K, .016) - g
    for o, b, l in DM.FING:
        a = DM.WR + DM.DN * (b - .006) + DM.FW * o * 1.24; e = DM.WR + DM.DN * (b + l) + DM.FW * o * 1.80 - DM.OUTW * .004; m = (a + e) / 2 + DM.OUTW * .006
        d = sminn(d, DM.path(Q, [a, m, e], [.0108, .0104, .0092]) - g * .5, .004)
    t0, t1, t2 = DM.thumb(); return sminn(d, DM.path(Q, [t0, t1 + DM.FW * .010, t2 + DM.FW * .024], [.019, .0145, .0118]) - g * .6, .008)
def sides(it, mat, pad, upper, fore, claws, labels, palm=None, glovecol=SECOND, hot=True):
    for s, n in ((1, "R"), (-1, "L")):
        l, r = sorted((s * .18, s * .47)); K = DM.HK
        it.part(plate("Shoulder" + n, pad(s), (l, .74, -.155), (r, 1.06, .155), mat, .0048, .20), "Shoulder" + n, labels[0] + " " + n, [(s * .31, .90, .10)], hot=hot)
        l, r = sorted((s * .25, s * .46)); it.part(plate("Gauntlet" + n, fore(s), (l, .20, -.150), (r, .52, .085), mat, .0046, .20), "Gauntlet" + n, labels[1] + " " + n, [(s * .34, .44, .03)], hot=hot)
        l, r = sorted((s * .13, s * .46)); it.part(plate("Arm" + n, upper(s), (l, .44, -.16), (r, .98, .12), mat, .0048, .20), "Arm" + n, labels[2] + " " + n, [(s * .31, .66, .06)], hot=hot)
        m = lambda P, s=s: P * A(s, 1, 1); tips = [(DM.WR + (DM.DN * (b + l - .006) + DM.FW * o * 1.80) * K, DM.WR + (DM.DN * (b + l + .020) + DM.FW * o * 1.90) * K - DM.OUTW * .005) for o, b, l in ((.028, .088, .070), (.010, .092, .078), (-.009, .089, .073), (-.027, .082, .058))] if claws else []
        gl = lambda P, m=m: sminn(gapped(m(P), .0034), cap(m(P), DM.WR + A(0, .012, -.002), (.342, .232, -.018), .042, .046), .016)
        def glove(P, gl=gl, m=m, tips=tips):
            S = Sculpt(P); d = gl(P); o = m(P) - DM.WR; x = o @ DM.DN; h = o @ DM.OUTW; f = o @ DM.FW; up = st((h - .004) / .010); g = 0; al = np.full(d.shape, float(under_glove)); rgb = np.full(d.shape, .16 if palm is None else .2)
            back = np.maximum(np.maximum(.016 * K - x, x - .080 * K), np.abs(f + .001) - .036 * K); s1 = st(-back / .004) * up; cuff = np.maximum(-.088 - x, x + .022); s2 = st(-cuff / .004); lift = .0042 * s1 + .0036 * s2; al = np.where((back < 0) & (h > .006), glovecol, al); al = np.where(cuff < 0, MAIN, al); rgb = np.where(((back < 0) & (h > .006)) | (cuff < 0), 1., rgb)
            for a, b in ((.090, .114), (.122, .140), (.147, .170)):
                seg = np.maximum(a * K - x, x - b * K); q = st(-seg / .003) * up; lift = lift + .0026 * q; on = (seg < 0) & (h > .003); al = np.where(on, MAIN, al); rgb = np.where(on, 1., rgb)
            S.d = d - lift
            for a, b in tips: q = cap(m(P), a, b, .0078, .0020); on = q < S.d; S.d = np.minimum(S.d, q); al = np.where(on, 0., al); rgb = np.where(on, 1.25, rgb)
            S.c[..., :3] = rgb[..., None]; S.c[..., 3] = al; return S.res()
        under_glove = BARE; hl, hh = A(.27, -.04, -.08), A(.43, .245, .31); hl, hh = (hl, hh) if s > 0 else (A(-hh[0], hl[1], hl[2]), A(-hl[0], hh[1], hh[2]))
        it.part(sculpt("Glove" + n, glove, hl, hh, .0032, mat, .30, ao=.012), "Glove" + n, labels[3] + " " + n, [(s * .345, .20, .045)])
        if palm:
            pc = DM.WR + DM.DN * .050 * K; t = 0.
            while gl((pc - DM.OUTW * t)[None] * A(s, 1, 1))[0] < 0: t += .0005
            pc, pn = pc * A(s, 1, 1), -DM.OUTW * A(s, 1, 1); pc = pc + pn * t; h = Hard(); h.rod(pc - pn * .006, pc + pn * .005, .0255, palm, seg=28); h.rod(pc + pn * .003, pc + pn * .0065, .0205, BLACK, seg=28); h.rod(pc + pn * .003, pc + pn * .0078, .0155, GLOW, seg=24); it.part(h, "Blaster" + n, "PALM BLASTER", gadget=True, terminal=tuple(pc + pn * .008))
def plain(s, mat_lines):  return None

# ---------------------------------------------------------------- helmets
def skull(Q, jaw=1.):
    """Flat cheeks, a brow and a chin instead of an egg."""
    d = ell(Q, (0, .026, -.010), (.116, .140, .136)); d = sminn(d, ell(Q, (0, -.056, .030), (.092 * jaw, .078, .100)), .04); d = sminn(d, box(Q, (0, -.088, .088), (.034 * jaw, .022, .030), .016), .03)
    for n, c in (((1., -.10, .55), .1020), ((.55, -.55, 1.), .1290), ((0, .30, 1.), .1400), ((1., .28, -.25), .1130)): n = A(*n) / np.linalg.norm(n); d = smaxx(d, Q @ n - c, .020)
    return d
slot = lambda x, y, w, h, t: lambda P: box(mirror(P), H0 + A(x, y, .13), (w, h, .07), .002, (0, 0, t))
NECK = lambda P: Y(P) - H0[1] + .116
def eyes3(it, x, y, w, h, t, z, label="EYE LENSES"):
    q = Hard(); [q.box(H0 + A(s * x, y, z), (w, h, .010), GLOW, .002, (0, s * 20, s * t)) for s in (1, -1)]; it.part(q, "Eyes", label, gadget=True, terminal=(0, H0[1] - .02, .15))
hp = lambda P: mirror(P) - H0

def Suit():
    it = Item("Suit", "POWER ARMOR", kind="suit", mass=9, damage=40, power="blaster", colors=["Red", "Gold"]); harness(it); lo, hi = H0 - A(.15, .155, .17), H0 + A(.15, .19, .18)
    face = lambda P: poly([(0, -.118), (.040, -.112), (.064, -.066), (.072, -.010), (.088, .040), (.070, .088), (.030, .100), (.018, .074), (0, .074)])(P - A(0, H0[1], 0)); fr = lambda P: H0[2] + .035 - Z(P); facer = both(face, fr)
    def hel(P):
        Q = hp(P); d = skull(Q); return sminn(d, ell(Q, (.112, .004, -.012), (.016, .036, .036)), .008)
    crest = lambda P: X(P) - .013; ear = lambda P: np.hypot(Y(P) - H0[1] - .004, Z(P) - H0[2] + .012) - .026 + 9 * (X(P) < .09)
    it.part(plate("Helmet", layers(hel, [(lambda P: -1 + 0 * X(P), .003, .01, MAIN, 1.), (both(crest, lambda P: H0[1] + .06 - Y(P)), .0045, .003, SECOND, 1.), (ear, .005, .003, SECOND, 1.), (grow(ear, -.012), .002, .003, BARE, .9)], [facer, NECK], engrave=[lambda P: np.abs(Z(P) - H0[2] + .05) + 9 * (X(P) < .02), lambda P: np.abs(Y(P) - H0[1] + .050) + 9 * (Z(P) > H0[2] - .05)]), lo, hi, PAINT, .0044, .24), "Helmet", "HELMET SHELL", [(0, H0[1] - .10, -.10)], hot=True)
    eye = slot(.041, .010, .026, .0072, -13); fs = lambda P: P - A(0, H0[1], 0)
    jawp = lambda P: poly([(0, -.120), (.042, -.114), (.060, -.072), (.040, -.058), (.022, -.066), (0, -.066)])(fs(P)); cheek = lambda P: poly([(.030, -.054), (.064, -.062), (.073, -.008), (.060, -.004), (.030, -.016)])(fs(P)); brow = lambda P: poly([(0, .026), (.066, .038), (.084, .042), (.068, .084), (.030, .094), (.020, .068), (0, .068)])(fs(P)); nose = lambda P: poly([(0, -.058), (.020, -.050), (.022, -.014), (.012, .020), (0, .020)])(fs(P))
    def fac(P): return skull(hp(P)) + .0012
    it.part(plate("Face", layers(fac, [(jawp, .0055, .004, BARE, 1.05), (cheek, .0050, .004, SECOND, 1.), (brow, .0065, .004, SECOND, 1.), (nose, .0035, .004, SECOND, .92)], [lambda P: -facer(P) - .0022, eye, NECK], under=(.22, BARE)), lo, hi, PAINT, .0034, .32), "Face", "FACE PLATE", [(.08, H0[1], .09), (-.08, H0[1], .09)], hot=True)
    core = lambda P: np.maximum(np.hypot(P[..., 0], Y(P) - .80) - .046, -Z(P))
    pecp = both(poly([(.056, .792), (.120, .738), (.200, .772), (.222, .850), (.205, .935), (.110, .948), (.046, .925), (.014, .880), (.014, .856), (.046, .840)]), FR); collar = both(poly([(0, .898), (.040, .942), (.105, .962), (.190, .950), (.150, .996), (.080, 1.004), (0, .972)]), FR); ribp = both(poly([(.0, .735), (.040, .745), (.112, .724), (.190, .752), (.186, .690), (.110, .664), (0, .672)]), FR); flank = lambda P: np.maximum(np.maximum(.690 - Y(P), Y(P) - .86), np.maximum(np.abs(Z(P) + .005) - .042, .15 - X(P)))
    bk1 = both(poly([(.018, .70), (.120, .68), (.185, .76), (.200, .90), (.120, .965), (.018, .985)]), BK); bk2 = lambda P: np.maximum(np.maximum(X(P) - .012, Z(P)), np.abs(Y(P) - .83) - .15)
    it.part(plate("Chest", layers(lambda P: torsoM(P) - .006, [(pecp, .011, .007, MAIN, 1.), (ribp, .007, .005, SECOND, 1.), (collar, .008, .005, SECOND, 1.), (flank, .006, .005, BARE, .8), (bk1, .010, .006, MAIN, 1.), (bk2, .012, .005, SECOND, 1.), (lambda P: np.maximum(core(P) - .012, .0), .006, .004, BARE, 1.)], [core, lambda P: 1.050 - Y(P), lambda P: Y(P) - .650, ARMHOLE, lambda P: cap(P, (0, .95, .0), (0, 1.1, .01), .080)], rib=ribs(.021,.0030), engrave=[lambda P: np.abs(Y(P) - .880 - .35 * (X(P) - .12)) + 9 * (X(P) < .05) + 9 * (Z(P) < 0)]), (-.32, .62, -.22), (.32, 1.08, .24), PAINT, .0054, .21), "Chest", "CHEST PLATE", [(.14, .70, .13), (-.14, .70, .13)], hot=True)
    rows = [(both(poly([(0, c - .020), (.060, c - .015), (.094, c - .002), (.090, c + .024), (.050, c + .018), (0, c + .012)]), FR), .009, .005, SECOND if k % 2 else MAIN, 1.) for k, c in enumerate((.628, .580, .532, .484))]; hip = both(poly([(0, .345), (.060, .352), (.100, .430), (.094, .462), (0, .452)]), FR); sidep = [(lambda P, c=c: np.maximum(np.abs(Y(P) - c - .20 * (X(P) - .12)) - .026, .112 - X(P)), .008, .005, MAIN, 1.) for c in (.600, .535, .470, .405)]; bkp = [(both(lambda P, c=c: np.maximum(np.abs(Y(P) - c) - .027, X(P) - .098), BK), .007, .005, MAIN, 1.) for c in (.61, .545, .48, .415)]
    it.part(plate("Belly", layers(lambda P: bellyM(P, .004), rows + sidep + bkp + [(hip, .010, .005, MAIN, 1.)], [lambda P: .672 - Y(P), lambda P: Y(P) - .345], rib=ribs(.019,.0028)), (-.24, .32, -.22), (.24, .69, .24), PAINT, .0052, .21), "Belly", "BELLY PLATES", [(.10, .60, .12), (-.10, .60, .12)], hot=True)
    def pad(s):
        q = lambda P: P * A(s, 1, 1); b = lambda P: smaxx(ell(q(P), (.300, .902, -.002), (.100, .098, .112), (0, 0, 24)), (q(P) @ (A(1, .9, 0) / 1.345)) - .905, .03); cut = lambda P: Y(P) - .862 + .55 * (X(P) - .315); return layers(b, [(lambda P: cut(P) * -1 + .070, .007, .005, MAIN, 1.), (span(cut, .012, .058), .004, .004, SECOND, 1.), (span(cut, -.01, .006), .003, .003, BARE, .9)], [cut, lambda P: X(P) - .215], thick=.010, engrave=[lambda P: np.abs(Z(P)) + 9 * (cut(P) < .075)])
    def upper(s):
        al, an = along(s), side(s, (.31, .66, -.03)); return layers(lambda P: armM(P, s), [(both(span(al, .070, .215), sector(an, 20, 84)), .009, .006, SECOND, 1.), (both(span(al, .080, .205), sector(an, 200, 58)), .007, .006, MAIN, 1.), (span(al, .226, .250), .008, .004, MAIN, 1.), (both(span(Y, .478, .560), sector(an, 280, 75)), .012, .006, MAIN, 1.)], [lambda P: Y(P) - .470, lambda P: X(P) - .155], rib=ribs(.019,.0028), engrave=[lambda P: np.abs(al(P) - .145) + 9 * (sector(an, 20, 60)(P) > 0)])
    def fore(s):
        an = side(s, (.346, .36, -.03)); c = lambda P: foreM(P, s) - .006 * st((Y(P) - .36) / .10); return layers(c, [(both(span(Y, .262, .470 ), sector(an, -10, 74)), .012, .007, MAIN, 1.), (both(span(Y, .270, .455), sector(an, 165, 78)), .007, .006, SECOND, 1.), (span(Y, .232, .252), .009, .004, BARE, .95), (both(span(Y, .330, .425), sector(an, -10, 24)), .017, .005, SECOND, 1.)], [lambda P: .497 - Y(P), lambda P: Y(P) - .230], rib=ribs(.019,.0028), engrave=[lambda P: np.abs((Y(P) - .33) % .024 - .012) + 9 * (both(span(Y, .340, .415), sector(an, -10, 17))(P) > 0)])
    sides(it, PAINT, pad, upper, fore, False, ("SHOULDER", "GAUNTLET", "ARM PLATE", "METAL GLOVE"), palm=DARK)
    z = front(torsoM, 0, .80)[2]; h = Hard(); ring(h, .034, .047, z - .004, .020, DARK, "z", 36, at=(0, .80, 0)); ring(h, .028, .034, z + .002, .012, STEEL, "z", 36, at=(0, .80, 0)); h.lathe([(0, z + .012), (.016, z + .011), (.028, z + .006), (.028, z), (0, z)], GLOW, 30, "z", (0, .80, 0)); [h.box((.0365 * math.cos(t), .80 + .0365 * math.sin(t), z + .016), (.010, .005, .006), COPPER, .001, (0, 0, math.degrees(t))) for t in np.linspace(0, 6.283, 11)[:-1]]
    it.part(h, "Core", "POWER CORE", gadget=True, terminal=(0, .755, z + .01)); eyes3(it, .041, .010, .050, .0135, -13, .1135, "EYE LIGHTS")
    it.d.update(wires=[["Core", "BlasterR"], ["Core", "BlasterL"], ["Core", "Eyes"]], grip=[0, .9, 0]); it.done()

def stripes_(f, per, w): return lambda P: np.abs((f(P)) % per - per / 2) - w
ALLP = lambda P: -1 + 0 * X(P)
def Tyrant():
    """Riveted iron under a hooded cloak: a tyrant's armor."""
    it = Item("Tyrant", "TYRANT SUIT", kind="suit", mass=10, damage=40, power="blaster", colors=["Green", "Gold"]); harness(it); lo, hi = H0 - A(.15, .155, .17), H0 + A(.15, .19, .19)
    fs = lambda P: P - A(0, H0[1], 0); facer = both(lambda P: np.hypot(X(P) / .086, (Y(P) - H0[1] + .004) / .122) * .09 - .09, lambda P: H0[2] + .020 - Z(P))
    def msk(P): Q = hp(P); d = skull(Q); d = sminn(d, cap(Q, (0, .034, .134), (.072, .040, .098), .012, .010), .012); d = sminn(d, path(Q, [(0, .030, .134), (0, -.020, .156), (0, -.030, .146)], [.007, .012, .008]), .010); return sminn(d, cap(Q, (.034, -.024, .118), (.070, -.014, .088), .012, .010), .014)
    grille = lambda P: np.maximum(np.maximum(np.abs(X(P)) - .038, np.abs(Y(P) - H0[1] + .066) - .019), H0[2] + .05 - Z(P)); slots = lambda P: np.maximum(grille(P), .0026 - np.abs((P[..., 0] + .0058) % .0116 - .0058))
    plates = [(lambda P: poly([(0, .034), (.070, .042), (.084, .060), (.060, .104), (0, .118)])(fs(P)), .0040, .004, BARE, 1.), (lambda P: poly([(.024, -.006), (.078, .000), (.080, -.050), (.050, -.094), (.046, -.046)])(fs(P)), .0045, .004, BARE, 1.), (lambda P: poly([(0, -.088), (.044, -.088), (.052, -.100), (.034, -.124), (0, -.128)])(fs(P)), .0050, .004, BARE, 1.)]
    it.part(plate("Mask", layers(msk, plates, [lambda P: -facer(P), slot(.041, .010, .024, .0092, -9), NECK, slots], under=(.72, BARE)), lo, hi, PAINT, .0033, .32), "Mask", "IRON MASK", [(.085, H0[1], .07), (-.085, H0[1], .07)], hot=True)
    op = lambda P: np.maximum(ell(P - H0, (0, -.010, .15), (.100, .134, .19)), H0[2] - .010 - Z(P)); Qh = lambda P: hp(P)
    def hood(P):
        Q = Qh(P); t = np.arctan2(Q[..., 0], Q[..., 2] + .06); d = sminn(ell(Q, (0, .024, -.022), (.146, .172, .166)), cap(Q, (0, .150, -.030), (0, .172, -.110), .050, .026), .06); d = sminn(d, ell(mirror(P), (0, .965, -.015), (.262, .080, .172)), .07)
        low_ = st((1.10 - Y(P)) / .12); d = d + .0055 * low_ * np.sin(t * 13 + 9 * Y(P)) + .003 * (1 - low_) * np.sin(Q[..., 1] * 60 + 3 * np.abs(t)) * st((-Q[..., 2] + .05) / .1); return d - .007 * np.exp(-(op(P) / .010) ** 2)
    it.part(plate("Hood", layers(hood, [(ALLP, .0, .01, MAIN, 1.), (lambda P: np.abs(op(P)) - .011, .002, .004, SECOND, 1.), (span(Y, .900, .925), .002, .004, SECOND, 1.)], [op, lambda P: Y(P) - .900]), (-.30, .86, -.24), (.30, 1.42, .22), CLOTH, .0062, .24), "Hood", "HOOD", [(.12, .93, .10), (-.12, .93, .10)])
    tun = lambda P: torsoM(P, .5) - .005 - .0035 * np.sin(np.arctan2(P[..., 0], Z(P)) * 20) * st((.80 - Y(P)) / .1); strap = lambda P: np.abs(P[..., 0] * .75 + (Y(P) - .80)) - .020 + 9 * (Z(P) < 0)
    gorget = both(poly([(0, .872), (.070, .900), (.190, .905), (.170, .985), (.07, 1.00), (0, 1.00)]), FR); rivets = lambda P: np.minimum(np.hypot(X(P) - .065, Y(P) - .918), np.hypot(X(P) - .150, Y(P) - .925)) - .007 + 9 * (Z(P) < 0)
    it.part(plate("Chest", layers(tun, [(ALLP, 0, .01, MAIN, 1.), (span(Y, .668, .700), .004, .004, SECOND, 1.), (gorget, .010, .006, BARE, 1.), (rivets, .0145, .006, SECOND, 1.), (both(poly([(0, .665), (.016, .665), (.016, .87), (0, .87)]), FR), .004, .004, SECOND, 1.)], [lambda P: 1.050 - Y(P), lambda P: Y(P) - .650, ARMHOLE, lambda P: cap(P, (0, .95, .0), (0, 1.1, .01), .080)], engrave=[lambda P: np.abs(Y(P) - .775 + .2 * X(P)) + 9 * (X(P) < .02)]), (-.32, .62, -.22), (.32, 1.08, .24), CLOTH, .0054, .21), "Chest", "TUNIC PLATE", [(.14, .70, .13), (-.14, .70, .13)], hot=True)
    def skirt(P): t = np.arctan2(P[..., 0], Z(P)); k = st((.54 - Y(P)) / .16); return DM.torso(mirror(P)) - .006 - .024 * k + .008 * np.sin(t * 15 + 5 * Y(P)) * k
    belt = lambda P: np.abs(Y(P) - .565) - .024; buckle = both(lambda P: np.maximum(X(P) - .036, np.abs(Y(P) - .565) - .031), FR)
    it.part(plate("Belly", layers(skirt, [(ALLP, 0, .01, MAIN, 1.), (belt, .010, .005, MAIN, .22), (buckle, .017, .005, SECOND, 1.), (both(lambda P: np.maximum(X(P) - .020, np.abs(Y(P) - .565) - .015), FR), .020, .003, BARE, .4), (span(Y, .325, .345), .003, .004, SECOND, 1.)], [lambda P: .672 - Y(P), lambda P: Y(P) - .325]), (-.27, .30, -.24), (.27, .69, .26), CLOTH, .0054, .22), "Belly", "SKIRT", [(.10, .60, .12), (-.10, .60, .12)])
    def cape(P):
        k = np.clip((.95 - Y(P)) / .75, 0, 1); z = -.215 - .11 * k ** 1.3 + (.006 + .020 * k) * np.sin(P[..., 0] * 46 + 1.3 * np.sin(Y(P) * 6)) + .25 * np.maximum(0, X(P) - .20); w = .22 + .15 * np.clip((.95 - Y(P)) / .6, 0, 1); return np.maximum(np.maximum(np.abs(Z(P) - z) * .72 - .0075, X(P) - w), np.maximum(Y(P) - .97, .18 - Y(P)))
    def capef(P): S = Sculpt(P); S.d = cape(P); S.c[..., 3] = np.where(np.minimum(np.abs(Y(P) - .205), 9) < .013, .5, 1.); S.c[..., :3] = (.55 + .45 * st((Z(P) + .215 + .11 * np.clip((.95 - Y(P)) / .75, 0, 1) ** 1.3 + .02) / .04))[..., None]; return S.res()
    it.part(plate("Cape", capef, (-.42, .16, -.40), (.42, .99, -.10), CLOTH, .0068, .25), "Cape", "CAPE", [(.16, .95, -.18), (-.16, .95, -.18)])
    def pad(s):
        q = lambda P: P * A(s, 1, 1); cut = lambda P: Y(P) - .835 + .55 * (X(P) - .315); b = lambda P: ell(q(P), (.300, .898, -.002), (.100, .098, .110), (0, 0, 24)); return layers(b, [(span(cut, .070, 9), .009, .005, BARE, 1.), (span(cut, .034, .064), .006, .004, BARE, .9), (span(cut, -.01, .028), .003, .004, BARE, .8), (both(span(cut, .048, .054)), .0075, .003, SECOND, 1.)], [cut, lambda P: X(P) - .215], under=(.3, BARE))
    def bands(f, a, b, per, h=.006): return [(span(f, a + k * per, a + (k + 1) * per - .004), h + .002 * (k % 2), .005, BARE, 1. - .12 * (k % 2)) for k in range(int(round((b - a) / per)))]
    def upper(s): al = along(s); return layers(lambda P: armM(P, s, .6), bands(al, .030, .262, .029) + [(span(Y, .476, .535), .009, .006, BARE, 1.)], [lambda P: Y(P) - .470, lambda P: X(P) - .155], under=(.22, BARE))
    def fore(s): c = lambda P: foreM(P, s) - .010 * st((Y(P) - .38) / .08); an = side(s, (.346, .36, -.03)); return layers(c, bands(Y, .262, .436, .029) + [(span(Y, .440, .492), .013, .005, BARE, 1.), (span(Y, .462, .472), .0165, .003, SECOND, 1.), (span(Y, .232, .256), .009, .004, SECOND, 1.)], [lambda P: .497 - Y(P), lambda P: Y(P) - .230], under=(.22, BARE))
    sides(it, PAINT, pad, upper, fore, False, ("IRON SHOULDER", "IRON GAUNTLET", "IRON SLEEVE", "METAL GLOVE"), palm=GOLD)
    h = Hard()
    for s in (1, -1): z = front(hood, s * .115, .945)[2]; h.lathe([(0, .0), (.030, .0), (.034, .006), (.026, .012), (.012, .014), (0, .016)], GOLD, 28, "z", (s * .115, .945, z)); ring(h, .012, .018, z + .012, .006, DARK, "z", 20, at=(s * .115, .945, 0))
    h.tube([(.115 - .23 * t, .945 - .038 * math.sin(t * math.pi), front(hood, .115 - .23 * t, max(.908, .945 - .038 * math.sin(t * math.pi)), .012)[2]) for t in np.linspace(0, 1, 16)], .0048, GOLD, seg=7); z = front(tun, 0, .860)[2] + .010; h.rod((0, .862, z - .01), (0, .862, z + .010), .022, GOLD, seg=24); h.rod((0, .862, z), (0, .862, z + .014), .016, GLOW, seg=22)
    it.part(h, "Core", "POWER CLASP", gadget=True, terminal=(0, .842, z + .01)); eyes3(it, .041, .010, .046, .0165, -9, .112, "EYE LIGHTS"); it.d.update(wires=[["Core", "BlasterR"], ["Core", "BlasterL"], ["Core", "Eyes"]], grip=[0, .9, 0]); it.done()
def cloth_arms(it, labels, col, claws=False, glovecol=MAIN, padf=None, seams=True, guard=None):
    """Arms for the cloth suits: the muscles show through, with a few raised bands and a forearm guard."""
    def pad(s):
        q = lambda P: P * A(s, 1, 1); cut = lambda P: Y(P) - .838 + .55 * (X(P) - .315); b = lambda P: sminn(ell(q(P), (.292, .894, -.002), (.096, .092, .102), (0, 0, 24)), ell(q(P), (.318, .862, .0), (.066, .070, .088)), .02); return layers(b, padf(cut), [cut, lambda P: X(P) - .205], under=(1., col[0]))
    def upper(s): al, an = along(s), side(s, (.31, .66, -.03)); return layers(lambda P: armM(P, s, .2), col[1](al, an), [lambda P: Y(P) - .470, lambda P: X(P) - .155], under=(1., col[0]), engrave=[lambda P: np.abs(sector(an, 15, 62)(P)) + 9 * (span(al, .05, .24)(P) > 0)])
    def fore(s): an = side(s, (.346, .36, -.03)); return layers(lambda P: foreM(P, s) + .002, guard(an), [lambda P: .497 - Y(P), lambda P: Y(P) - .230], under=(1., col[0]))
    sides(it, WEAVE, pad, upper, fore, claws, labels, glovecol=glovecol)
def waist(fn, y): return lambda t: next((math.sin(t) * r, y, math.cos(t) * r) for r in np.arange(.32, .05, -.001) if fn(A(math.sin(t) * r, y, math.cos(t) * r)[None])[0] < .006)
def belt(h, R, hgt=.032, mat=LEATHER, n=36, t=.008):
    pts = [R(a) for a in np.linspace(0, 2 * math.pi, n + 1)]
    for a, b in zip(pts, pts[1:]): m = (A(*a) + A(*b)) / 2; d = A(*b) - A(*a); h.box(m, (np.linalg.norm(d) * 1.18, hgt, t), mat, .0015, (0, -math.degrees(math.atan2(d[2], d[0])), 0)); [h.box(m * A(1.022, 1, 1.022) + A(0, q * hgt * .40, 0), (np.linalg.norm(d) * .5, .0018, .002), CLOTH, 0, (0, -math.degrees(math.atan2(d[2], d[0])), 0)) for q in (1, -1)]
CHESTCUT = [lambda P: 1.050 - Y(P), lambda P: Y(P) - .650, ARMHOLE, lambda P: cap(P, (0, .95, .0), (0, 1.1, .01), .080)]
def NightClaw():
    """A sleek black cat suit. It soaks up hits and gives them back as one big pulse."""
    it = Item("NightClaw", "NIGHT CLAW SUIT", kind="suit", mass=6, damage=40, power="pulse", colors=["Black", "Purple"]); harness(it); lo, hi = H0 - A(.15, .155, .17), H0 + A(.15, .25, .20); fs = lambda P: P - A(0, H0[1], 0)
    def cat(P):
        Q = hp(P); d = skull(Q, .92); d = sminn(d, ell(Q, (0, -.040, .116), (.032, .024, .042)), .028); d = sminn(d, cap(Q, (.014, .036, .128), (.080, .060, .088), .0085, .006), .012); d = sminn(d, cap(Q, (0, .040, .128), (0, -.018, .150), .008, .010), .014); d = sminn(d, cap(Q, (.028, -.040, .112), (.082, -.012, .070), .010, .007), .014)
        ear = cap(Q, (.070, .112, -.006), (.094, .194, -.020), .038, .004); ear = smaxx(ear, -ell(Q, (.078, .150, .020), (.017, .038, .018), (0, 0, -16)), .004); return sminn(d, ear, .016)
    e = slot(.043, .010, .028, .0080, 20); eyeo = lambda P: e(P) - .006; snt = lambda P: poly([(0, -.018), (.018, -.022), (.010, -.036), (0, -.040)])(fs(P)) + 9 * (Z(P) < .1)
    lines = [(both(lambda P: np.abs(poly([(0, .046), (.020, .064), (.050, .130), (0, .165)])(fs(P))) - .0026, lambda P: -Z(P)), .0016, .002, SECOND, 1.4), (both(lambda P: np.abs(Y(P) - H0[1] + .046 - .50 * X(P)) - .0026, lambda P: .040 - X(P)), .0016, .002, SECOND, 1.4), (snt, .004, .003, BARE, .5), (eyeo, .0035, .003, BARE, .55)]
    it.part(plate("Mask", layers(cat, lines, [e, NECK], under=(1., MAIN), engrave=[lambda P: X(P) + 9 * (Z(P) > 0), lambda P: np.abs(Y(P) - H0[1] + .060 - .25 * X(P)) + 9 * (X(P) > .046) + 9 * (Z(P) < .05)]), lo, hi, WEAVE, .0034, .22), "Mask", "CAT MASK", [(.10, H0[1] - .06, .03), (-.10, H0[1] - .06, .03)], hot=True)
    core = lambda P: np.maximum(np.hypot(P[..., 0], Y(P) - .80) - .030, -Z(P)); tooth = lambda P: np.abs(np.abs((np.arctan2(P[..., 0], Z(P)) * .9) % .36 - .18) - .09) 
    neckl = [(both(lambda P, k=k: np.hypot((X(P) - .150 * math.sin(k * .36)) / .8, (Y(P) - .985 + .098 * math.cos(k * .36)) / 1.6) - .0125, FR), .012, .008, BARE, 1.1) for k in range(5)]
    trim = lambda c, a: both(lambda P: np.abs(Y(P) - c - a * X(P)) - .0030, lambda P: .03 - X(P)); pan = [(both(poly([(.018, .745), (.120, .722), (.196, .770), (.214, .860), (.150, .900), (.060, .868), (.018, .850)]), FR), .0045, .005, MAIN, 1.5)]
    it.part(plate("Chest", layers(torsoM, pan + [(trim(.700, .30), .002, .002, SECOND, 1.4), (trim(.672, .30), .002, .002, SECOND, 1.4), (both(lambda P: np.abs(X(P) - .155 + .5 * (Y(P) - .85)) - .004, BK), .002, .002, SECOND, 1.4)] + neckl, [core] + CHESTCUT, under=(1., MAIN), engrave=[lambda P: X(P) + 9 * (Z(P) > 0), lambda P: np.abs(ell(mirror(P), (.262, .872, -.005), (.085, .109, .111)))]), (-.32, .62, -.22), (.32, 1.08, .24), WEAVE, .0052, .19), "Chest", "CHEST WEAVE", [(.14, .70, .13), (-.14, .70, .13)], hot=True)
    it.part(plate("Belly", layers(lambda P: bellyM(P, .013), [(both(lambda P: np.abs(X(P) - .098 - .25 * np.abs(Y(P) - .52)) - .0032), .002, .002, SECOND, 1.4), (span(Y, .395, .425), .005, .004, MAIN, 1.8), (both(lambda P: np.maximum(X(P) - .026, np.abs(Y(P) - .410) - .020), FR), .010, .004, BARE, 1.)], [lambda P: .672 - Y(P), lambda P: Y(P) - .345], under=(1., MAIN), engrave=[lambda P: X(P) + 9 * (Z(P) > 0)]), (-.24, .32, -.22), (.24, .69, .24), WEAVE, .0050, .19), "Belly", "BELLY WEAVE", [(.10, .60, .12), (-.10, .60, .12)], hot=True)
    zig = lambda f, an, c: lambda P: np.abs(f(P) - c - .012 * np.abs((an(P) * 1.91) % 2 - 1)) - .0028
    cloth_arms(it, ("SHOULDER", "FOREARM", "SLEEVE", "CLAW GLOVE"), (MAIN, lambda al, an: [(zig(al, an, .085), .002, .002, SECOND, 1.4), (zig(al, an, .225), .002, .002, SECOND, 1.4), (both(span(Y, .485, .55), sector(an, 280, 60)), .006, .005, MAIN, 1.8)]), True, MAIN, lambda cut: [(span(cut, .058, 9), .0045, .005, MAIN, 1.5), (span(cut, .030, .036), .003, .002, SECOND, 1.4)], guard=lambda an: [(both(span(Y, .262, .462), sector(an, 0, 70)), .006, .005, MAIN, 1.8), (span(Y, .470, .480), .004, .003, BARE, 1.), (span(Y, .236, .252), .005, .003, BARE, 1.)] + [(both(lambda P, c=c: np.abs(Y(P) - c - .03 * np.abs(an(P))) - .0028, sector(an, 0, 60)), .008, .002, SECOND, 1.4) for c in (.300, .335, .370, .405)])
    h = Hard(); tor = lambda P: torsoM(P) - .0045
    for s in (1, -1):
        for a, b in (((.040, .815), (.150, .880)), ((.040, .785), (.175, .800)), ((.028, .765), (.090, .715))): h.tube([front(tor, s * (a[0] + (b[0] - a[0]) * t), a[1] + (b[1] - a[1]) * t, .0015) for t in np.linspace(0, 1, 11)], .0028, GLOW, seg=6)
    it.part(h, "Lines", "PULSE LINES", gadget=True, terminal=front(tor, .09, .715, .006)); h = Hard(); z = front(torsoM, 0, .80)[2]; ring(h, .020, .031, z - .006, .016, DARK, "z", 28, at=(0, .80, 0)); prism(h, [(0, .782), (.0155, .800), (0, .818), (-.0155, .800)], z - .006, z + .010, GLOW); it.part(h, "Core", "PULSE CORE", gadget=True, terminal=(0, .765, z))
    eyes3(it, .043, .010, .052, .0145, 20, .112); it.d.update(wires=[["Core", "Lines"], ["Core", "Eyes"]], grip=[0, .9, 0]); it.done()
def RedMender():
    """A tactical red and black suit with a healing pump. Whatever you lose in it grows back."""
    it = Item("RedMender", "RED MENDER SUIT", kind="suit", mass=6, damage=40, power="mend", colors=["Red", "Black"]); harness(it); lo, hi = H0 - A(.14, .155, .17), H0 + A(.14, .19, .19); fs = lambda P: P - A(0, H0[1], 0)
    def msk(P): Q = hp(P); d = ell(Q, (0, .022, -.008), (.114, .138, .134)); d = sminn(d, ell(Q, (0, -.058, .032), (.086, .078, .098)), .045); d = sminn(d, cap(Q, (0, .030, .128), (0, -.030, .144), .008, .013), .022); d = sminn(d, cap(Q, (.018, .046, .122), (.082, .034, .086), .009, .007), .014); return d + .004 * np.exp(-((Q[..., 1] + .068) / .008) ** 2) * st((Q[..., 2] - .05) / .04) * st((.045 - Q[..., 0]) / .01)
    e = slot(.043, .008, .0225, .0105, -10); band = lambda P: np.abs(Y(P) - H0[1] - .010 - .42 * P[..., 0]) - .036 - .02 * X(P) + 9 * (Z(P) < -.03); seam = lambda P: np.minimum(X(P) + 9 * (np.abs(Y(P) - H0[1]) < .05) * (Z(P) > 0), np.abs(X(P) - .060 - .3 * (Y(P) - H0[1])) + 9 * (Y(P) < H0[1] + .05)); stitches = lambda P: np.maximum(np.maximum(X(P) - .010, np.abs((Y(P) - .004) % .022 - .011) - .0018), -(np.abs(Y(P) - H0[1]) - .058))
    it.part(plate("Mask", layers(msk, [(band, .0030, .003, SECOND, 1.5), (stitches, .0026, .002, SECOND, 1.6), (lambda P: e(P) - .006, .0045, .003, SECOND, .8)], [e, NECK], under=(1., MAIN), engrave=[seam]), lo, hi, WEAVE, .0034, .22), "Mask", "STITCHED MASK", [(.10, H0[1] - .06, .03), (-.10, H0[1] - .06, .03)], hot=True)
    core = lambda P: np.maximum(np.hypot(P[..., 0] + .085, Y(P) - .80) - .036, -Z(P)); sd = lambda P: .128 - .30 * (Y(P) - .74) - X(P); quilt = lambda P: np.minimum(np.abs((Y(P) + P[..., 0] * .8) % .046 - .023), np.abs((Y(P) - P[..., 0] * .8) % .046 - .023)) + 9 * (sd(P) > -.004)
    strapR = lambda P: np.abs((P[..., 0] * .62 + Y(P)) - .862) - .019; grid = lambda P: np.abs((P[..., 0] - .62 * Y(P)) % .050 - .025) - .019; vest = both(poly([(.006, .690), (.090, .678), (.108, .760), (.092, .900), (.060, .950), (.006, .905)]), FR)
    it.part(plate("Chest", layers(torsoM, [(sd, .0035, .005, SECOND, 1.3), (vest, .0060, .006, MAIN, 1.), (strapR, .011, .004, SECOND, .9), (both(strapR, lambda P: np.abs(P[..., 0] * .62 + Y(P) - .862) - .016, grid), .0155, .004, SECOND, 1.9), (span(Y, 1.010, 1.040), .004, .004, SECOND, 1.3)], [core] + CHESTCUT, under=(1., MAIN), engrave=[quilt, lambda P: np.abs(Y(P) - .775 - .1 * X(P)) + 9 * (vest(P) > 0)]), (-.32, .62, -.22), (.32, 1.08, .24), WEAVE, .0052, .20), "Chest", "QUILTED VEST", [(.14, .70, .13), (-.14, .70, .13)], hot=True)
    sb = lambda P: .104 - X(P) + .10 * (.6 - Y(P)); it.part(plate("Belly", layers(lambda P: bellyM(P, .010), [(sb, .003, .005, SECOND, 1.3)], [lambda P: .672 - Y(P), lambda P: Y(P) - .345], under=(1., MAIN), engrave=[lambda P: np.minimum(np.abs((Y(P) + P[..., 0] * .8) % .046 - .023), np.abs((Y(P) - P[..., 0] * .8) % .046 - .023)) + 9 * (sb(P) > -.004), lambda P: X(P) + 9 * (sb(P) < 0)]), (-.24, .32, -.22), (.24, .69, .24), WEAVE, .0050, .20), "Belly", "QUILTED BELLY", [(.10, .60, .12), (-.10, .60, .12)], hot=True)
    h = Hard(); R = waist(lambda P: bellyM(P, .010), .435); belt(h, R)
    for t in (-1.0, -.60, .60, 1.0, 1.45, -1.45, 2.3, 2.8, -2.3, -2.8): c = A(*R(t)); o = A(math.sin(t), 0, math.cos(t)); h.box(c + o * .014, (.042, .052, .026), LEATHER, .006, (0, math.degrees(t), 0)); h.box(c + o * .0275 + A(0, .012, 0), (.044, .024, .004), DARK, .002, (0, math.degrees(t), 0)); h.rod(c + o * .029 + A(0, .006, 0), c + o * .0325 + A(0, .006, 0), .0042, STEEL, seg=12)
    c = A(*R(0)); h.rod(c - A(0, 0, .002), c + A(0, 0, .012), .032, STEEL, seg=32); h.rod(c + A(0, 0, .010), c + A(0, 0, .0145), .0255, RUBBER, seg=32); h.box(c + A(0, 0, .0155), (.034, .010, .004), "GemGreen", .002); h.box(c + A(0, 0, .0155), (.010, .034, .004), "GemGreen", .002); it.part(h, "Belt", "POUCH BELT", [(.05, .435, c[2] + .01), (-.05, .435, c[2] + .01)])
    cloth_arms(it, ("SHOULDER PAD", "FOREARM GUARD", "SLEEVE", "GLOVE"), (MAIN, lambda al, an: [(both(sector(an, 190, 62), span(al, .05, .30)), .003, .004, SECOND, 1.3), (span(al, .238, .256), .006, .004, SECOND, 1.), (both(span(Y, .480, .560), sector(an, 280, 62)), .009, .005, SECOND, 1.6)]), False, SECOND, lambda cut: [(span(cut, .052, 9), .006, .005, SECOND, 1.5), (span(cut, .026, .046), .0045, .004, MAIN, 1.)], guard=lambda an: [(ALLP, .0, .01, SECOND, 1.2), (both(span(Y, .270, .462), sector(an, -5, 66)), .008, .005, MAIN, 1.), (span(Y, .415, .432), .011, .003, SECOND, .8), (span(Y, .305, .322), .011, .003, SECOND, .8), (span(Y, .234, .254), .006, .003, SECOND, 1.6)])
    h = Hard(); z = front(torsoM, -.085, .80)[2] + .006; ring(h, .026, .037, z - .016, .024, DARK, "z", 32, at=(-.085, .80, 0)); h.rod((-.085, .80, z - .012), (-.085, .80, z + .002), .026, BLACK, seg=26); h.box((-.085, .80, z + .004), (.036, .011, .006), "GemGreen", .002); h.box((-.085, .80, z + .004), (.011, .036, .006), "GemGreen", .002); [h.rod((-.085 + .0315 * math.cos(a), .80 + .0315 * math.sin(a), z), (-.085 + .0315 * math.cos(a), .80 + .0315 * math.sin(a), z + .010), .0028, STEEL, seg=8) for a in np.linspace(0, 6.283, 7)[:-1]]; it.part(h, "Core", "HEALING PUMP", gadget=True, terminal=(-.085, .765, z))
    h = Hard()
    for dx in (0, .012): h.tube([(x + dx, y, front(lambda P: torsoM(P) - .008, x + dx, y, .004)[2]) for x, y in [(-.085 + .185 * t, .760 - .05 * math.sin(t * math.pi)) for t in np.linspace(0, 1, 15)]], .0042, "GemGreen", seg=7)
    it.part(h, "Lines", "HEALING TUBES", gadget=True, terminal=front(torsoM, .10, .76, .008)); eyes3(it, .043, .008, .043, .019, -10, .112); it.d.update(wires=[["Core", "Lines"], ["Core", "Eyes"]], grip=[0, .9, 0]); it.done()
def BadgerClaw():
    """A brawler's suit after a badger: stripes over the mask, round ears, a ruff of fur and claws that shoot out of the back of the hands."""
    it = Item("BadgerClaw", "BADGER CLAW SUIT", kind="suit", mass=6, damage=40, power="claw", colors=["Yellow", "Black"]); harness(it); lo, hi = H0 - A(.15, .155, .17), H0 + A(.15, .20, .20); q = lambda P: hp(P)
    def snout(P):
        Q = hp(P); d = skull(Q, 1.04); d = sminn(d, ell(Q, (0, -.034, .120), (.034, .028, .048)), .030); d = sminn(d, cap(Q, (.012, .046, .124), (.088, .036, .086), .011, .008), .012); d = sminn(d, cap(Q, (.030, -.030, .108), (.078, -.050, .064), .012, .010), .016)
        ear = ell(Q, (.092, .108, -.012), (.036, .038, .018)); ear = smaxx(ear, -ell(Q, (.094, .110, .008), (.023, .025, .015)), .004); return sminn(d, ear, .012)
    e = slot(.043, .008, .025, .0092, 13); stripe = lambda P: np.maximum(np.abs(q(P)[..., 0] - .046 - .10 * np.maximum(0, q(P)[..., 1])) - .021 - .06 * np.maximum(0, q(P)[..., 1]), -(q(P)[..., 1] + .018)); nose = lambda P: ell(P - H0, (0, -.022, .164), (.018, .012, .018)); che = lambda P: np.maximum(np.abs(q(P)[..., 1] + .058 - .3 * (q(P)[..., 0] - .06)) - .013, .050 - q(P)[..., 0]) + 9 * (Z(P) < -.02)
    it.part(plate("Mask", layers(snout, [(stripe, .0040, .004, SECOND, 1.3), (che, .0035, .003, SECOND, 1.3), (nose, .003, .003, SECOND, .6)], [e, NECK], under=(1., MAIN), engrave=[lambda P: X(P) + 9 * (Y(P) < H0[1] + .03)]), lo, hi, WEAVE, .0034, .22), "Mask", "BADGER MASK", [(.10, H0[1] - .06, .03), (-.10, H0[1] - .06, .03)], hot=True)
    rip = lambda P: np.maximum(np.min([np.abs(Y(P) - c + .42 * (X(P) - .20)) - .0160 * np.clip((X(P) - .045) / .05, 0, 1) for c in (.700, .755, .810)], axis=0), .055 - X(P)); yoke = lambda P: .905 - .28 * X(P) - Y(P); pecp = both(poly([(.010, .765), (.100, .742), (.190, .782), (.205, .868), (.110, .872), (.010, .895)]), FR)
    it.part(plate("Chest", layers(torsoM, [(pecp, .0045, .006, MAIN, 1.), (rip, .0060, .004, SECOND, 1.3), (yoke, .0060, .005, SECOND, 1.3), (lambda P: np.abs(yoke(P) + .012) - .003, .0055, .002, MAIN, 1.)], CHESTCUT, under=(1., MAIN), engrave=[lambda P: X(P) + 9 * (Z(P) > 0)]), (-.32, .62, -.22), (.32, 1.08, .24), WEAVE, .0052, .20), "Chest", "STRIPED CHEST", [(.14, .70, .13), (-.14, .70, .13)], hot=True)
    fl = lambda P: .100 - X(P); it.part(plate("Belly", layers(lambda P: bellyM(P, .013), [(fl, .004, .005, SECOND, 1.3)] + [(both(lambda P, c=c: np.abs(Y(P) - c - .25 * (X(P) - .1)) - .007, lambda P: .112 - X(P)), .0075, .004, MAIN, 1.) for c in (.62, .565, .51)], [lambda P: .672 - Y(P), lambda P: Y(P) - .345], under=(1., MAIN), engrave=[lambda P: X(P) + 9 * (Z(P) > 0)]), (-.24, .32, -.22), (.24, .69, .24), WEAVE, .0050, .20), "Belly", "TOUGH BELLY", [(.10, .60, .12), (-.10, .60, .12)], hot=True)
    cloth_arms(it, ("SHOULDER PAD", "FOREARM GUARD", "SLEEVE", "HEAVY GLOVE"), (MAIN, lambda al, an: [(span(al, .075, .090), .004, .004, SECOND, 1.3), (span(al, .232, .400), .004, .005, SECOND, 1.3), (both(span(Y, .480, .560), sector(an, 280, 62)), .009, .005, SECOND, 1.7)]), False, MAIN, lambda cut: [(span(cut, .070, 9), .007, .005, SECOND, 1.4), (span(cut, .040, .064), .005, .004, SECOND, 1.1), (span(cut, .012, .034), .003, .004, SECOND, .9)], guard=lambda an: [(ALLP, 0, .01, SECOND, 1.2), (both(span(Y, .262, .470), sector(an, -5, 78)), .008, .006, MAIN, 1.), (span(Y, .236, .254), .006, .003, BARE, .9)] + [(both(lambda P, c=c: np.abs(Y(P) - c - .03 * an(P)) - .008, sector(an, -5, 62)), .0115, .003, SECOND, 1.2) for c in (.315, .365, .415)])
    h = Hard(); rng = np.random.RandomState(5)
    for row, (r0, y0, l, n) in enumerate(((.136, .985, .062, 34), (.120, 1.004, .054, 30), (.108, 1.022, .044, 26))):
        for k in range(n):
            t = 2 * math.pi * (k + .5 * row) / n + rng.uniform(-.06, .06); d = A(math.sin(t), 0, math.cos(t)); a = d * (r0 - .022) * A(1.14, 1, .98) + A(0, y0, -.008); o = l * rng.uniform(.75, 1.2); e_ = a + d * o * .80 + A(0, -o * .60 - .004, 0); m = (a + e_) / 2 + A(0, .008, 0); mt = (BLACK, LEATHER, BLACK, DARK)[rng.randint(4)]; h.rod(tuple(a), tuple(m), .0120, mt, r2=.0100, seg=6); h.rod(tuple(m), tuple(e_), .0100, mt, r2=.0008, seg=6)
    it.part(h, "Ruff", "FUR RUFF", [(0, .985, .11), (0, .985, -.12)])
    h = Hard(); R = waist(lambda P: bellyM(P, .013), .425); belt(h, R, .036); c = A(*R(0)); h.box(c + A(0, 0, .006), (.074, .050, .010), STEEL, .005)
    for k in (-1, 0, 1): h.rod(c + A(k * .017 + .006, .016, .012), c + A(k * .017 - .006, -.016, .012), .0032, DARK, seg=8)
    for t in (-.9, .9, 2.5, -2.5): p = A(*R(t)); o = A(math.sin(t), 0, math.cos(t)); h.box(p + o * .014, (.044, .050, .026), LEATHER, .006, (0, math.degrees(t), 0)); h.box(p + o * .0275 + A(0, .012, 0), (.046, .022, .004), DARK, .002, (0, math.degrees(t), 0))
    it.part(h, "Belt", "CLAW MARK BELT", [(.06, .425, c[2] + .01), (-.06, .425, c[2] + .01)])
    h = Hard(); z = front(torsoM, 0, .860)[2] + .006; h.box((0, .862, z + .003), (.040, .026, .010), DARK, .004); h.box((0, .862, z + .0085), (.024, .010, .004), GLOW, .0015); it.part(h, "Core", "HEALING CELL", gadget=True, terminal=(0, .838, z + .004))
    eyes3(it, .043, .008, .048, .0165, 13, .112); it.d.update(wires=[["Core", "Eyes"]], grip=[0, .9, 0]); it.done()
LOOKS = dict(Weave=(.05, .12, .45, .35, .42)); items.LOOK.update(LOOKS)
ALL5 = [Suit, Tyrant, NightClaw, RedMender, BadgerClaw]
if __name__ == "__main__":
    want = [a for a in (sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])]
    for f in ALL5:
        if want and f.__name__ not in want: continue
        try:
            reset(); f(); it = json.load(open(os.path.join(INFO, f.__name__ + ".json"))); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "item_" + f.__name__ + ".blend")); items.picture(f.__name__, it["colors"])
        except Exception: print("[Iron] FAILED", f.__name__); traceback.print_exc()
