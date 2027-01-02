"""The third batch: two new suits, eight pistols, six guns and ten melee weapons, all our own designs.
blender -b --python arsenal2.py -- NightClaw Dagger ...      (no names = all)"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arsenal import *
import arsenal, items, traceback
from items import ell, cap, box, mirror, sminn, smaxx, armor, plate, helm, torso_s, belly_s, suit_common, HEADC, sculpt, DM, Sculpt, prism, ring, blade

# ---------------------------------------------------------------- suits
def harness(it):
    h = Hard(); h.rod((0, .02, 0), (0, 1.0, 0), .022, DARK); h.box((0, .36, 0), (.10, .03, .10), DARK, .006); h.rod((-.33, .90, 0), (.33, .90, 0), .018, DARK); [h.rod((s * .33, .90, 0), (s * .34, .20, 0), .016, DARK) for s in (1, -1)]; h.rod((0, 1.0, 0), (0, 1.10, 0), .03, RUBBER); it.part(h, "Frame", "HARNESS", base=True)
def front(fn, x, y, out=.003):
    """The point on the front of a shape, for lights that lie on its surface."""
    z = .30
    while z > 0 and fn(A(x, y, z)[None])[0] > out: z -= .001
    return (x, y, z)
def limbs(it, mat, second, lines, claws, labels):
    """Shoulders, arm plates, forearms and gloves for both sides. The gloves keep a finger shape, so your fingers still move."""
    for s, n in ((1, "R"), (-1, "L")):
        m = lambda P, s=s: P * A(s, 1, 1)
        pad = lambda P, m=m: ell(m(P), (.310, .890, 0), (.086, .088, .100), (0, 0, 20)); l, r = sorted((s * .20, s * .43)); cut = lambda P: P[..., 1] - .872 + .5 * (np.abs(P[..., 0]) - .315)
        it.part(plate("Shoulder" + n, armor(pad, .008, open_=[cut], lines=[lambda P, cut=cut: cut(P) + .035], second=[lambda P, cut=cut: np.abs(cut(P) + .018) - .012] if second else []), (l, .77, -.13), (r, 1.01, .13), mat, .0058, .35), "Shoulder" + n, labels[0] + " " + n, [(s * .30, .90, .09)], hot=True)
        ga = lambda P, m=m: cap(m(P), (.335, .50, 0), (.340, .215, 0), .064, .049)
        it.part(plate("Gauntlet" + n, armor(ga, .008, open_=[lambda P: .485 - P[..., 1], lambda P: P[..., 1] - .232], lines=lines(0), second=second(0) if second else []), (min(s * .25, s * .42), .20, -.085), (max(s * .25, s * .42), .51, .085), mat, .0055, .35), "Gauntlet" + n, labels[1] + " " + n, [(s * .335, .46, .06)], hot=True)
        ub = lambda P, m=m: np.minimum(cap(m(P), (.262, .835, -.008), (.340, .560, -.042), .085, .072), cap(m(P), (.350, .535, -.045), (.349, .505, -.045), .079, .077)); al = lambda P, m=m: (m(P) - A(.262, .835, -.008)) @ A(.271, -.956, -.118)
        it.part(plate("Arm" + n, armor(ub, .008, open_=[al, lambda P: P[..., 1] - .478], lines=lines(1, al), second=second(1, al) if second else []), (min(s * .15, s * .45), .44, -.15), (max(s * .15, s * .45), .88, .10), mat, .0058, .35), "Arm" + n, labels[2] + " " + n, [(s * .31, .66, .05)], hot=True)
        ho = lambda P, m=m: (m(P) - DM.WR); dn = lambda P, ho=ho: ho(P) @ DM.DN; ow = lambda P, ho=ho: ho(P) @ DM.OUTW; K = DM.HK
        tips = [(DM.WR + (DM.DN * (b + l - .006) + DM.FW * o) * K, DM.WR + (DM.DN * (b + l + .018) + DM.FW * o) * K - DM.OUTW * .004) for o, b, l in ((.028, .088, .070), (.010, .092, .078), (-.009, .089, .073), (-.027, .082, .058))] if claws else []
        gl = lambda P, m=m: sminn(DM.hand(m(P)) - .0032, cap(m(P), DM.WR + A(0, .012, 0), (.340, .228, 0), .042, .043), .016)
        def glove(P, gl=gl, dn=dn, ow=ow, m=m, tips=tips):
            S = Sculpt(P); d = gl(P); x = dn(P); k = 0
            for c in (.082, .118, .142): k = np.maximum(k, np.exp(-((x - c * K) / .0022) ** 2))
            S.d = d + .0024 * k; S.c[..., :3] = (1 - .7 * k)[..., None]; h = ow(P); al = np.where((x > .028 * K) & (x < .076 * K) & (h > .012), .5, 1.) if not claws else np.ones_like(x)
            for a, b in tips: q = cap(m(P), a, b, .0078, .0024); S.d = np.minimum(S.d, q); al = np.where(q < .001, 0., al)
            S.c[..., 3] = al; return S.res()
        hl, hh = A(.27, -.03, -.07), A(.43, .245, .30); hl, hh = (hl, hh) if s > 0 else (A(-hh[0], hl[1], hl[2]), A(-hl[0], hh[1], hh[2]))
        it.part(sculpt("Glove" + n, glove, hl, hh, .0034, mat, .5, ao=.012), "Glove" + n, labels[3] + " " + n, [(s * .345, .20, .045)])
def eyes2(it, w, hgt, tilt, x=.041, y=.012):
    h = Hard()
    for s in (1, -1): h.box(HEADC + A(s * x, y, .117), (w, hgt, .012), GLOW, .003, (0, s * 16, s * tilt))
    it.part(h, "Eyes", "EYE LENSES", gadget=True, terminal=(0, HEADC[1] - .02, .15))
def NightClaw():
    """A sleek black cat suit. It soaks up hits and gives them back as one big pulse."""
    it = Item("NightClaw", "NIGHT CLAW SUIT", kind="suit", mass=6, damage=40, power="pulse", colors=["Black", "Purple"]); jaw, face, eye, neck = suit_common(it); harness(it); lo, hi = HEADC - A(.15, .155, .16), HEADC + A(.15, .25, .19)
    def cat(P):
        Q = mirror(P) - HEADC; d = helm(P); d = sminn(d, ell(Q, (0, -.040, .112), (.036, .026, .040)), .03); d = sminn(d, cap(Q, (.020, .034, .122), (.072, .052, .096), .008, .006), .016)
        ear = cap(Q, (.074, .120, -.010), (.096, .196, -.022), .034, .005); ear = smaxx(ear, -(Q[..., 2] - .004) * -1 - .004, .006); return sminn(d, ear, .022)
    slit = lambda P: box(mirror(P), HEADC + A(.043, .012, .13), (.028, .0078, .06), .003, (0, 0, 20)); ridge = lambda P: np.abs(P[..., 0]) - .010 - .30 * np.maximum(0, P[..., 1] - HEADC[1] - .03); cheek = lambda P: P[..., 1] - HEADC[1] + .030 + .55 * np.abs(P[..., 0])
    it.part(plate("Mask", armor(cat, .008, open_=[slit, neck], lines=[ridge, cheek], second=[lambda P: np.maximum(ridge(P), -(P[..., 2] - .02))]), lo, hi, PAINT, .0044, .45), "Mask", "CAT MASK", [(.10, HEADC[1] - .06, .03), (-.10, HEADC[1] - .06, .03)], hot=True)
    vee = lambda P, c: P[..., 1] - c - .75 * np.abs(P[..., 0]); armh = lambda P: ell(mirror(P), (.235, .875, 0), (.055, .085, .085)); nk = lambda P: cap(P, (0, .9, 0), (0, 1.1, 0), .088); core = lambda P: np.maximum(np.hypot(P[..., 0], P[..., 1] - .80) - .030, -P[..., 2])
    it.part(plate("Chest", armor(torso_s, .009, open_=[core, lambda P: .985 - P[..., 1], lambda P: P[..., 1] - .645 - .10 * np.abs(P[..., 0]), armh, nk], lines=[lambda P: vee(P, .69), lambda P: vee(P, .735), lambda P: vee(P, .855), lambda P: np.abs(P[..., 0]) + 10 * (P[..., 2] > 0)], second=[lambda P: np.maximum(np.abs(vee(P, .712)) - .016, -P[..., 2])]), (-.30, .60, -.20), (.30, 1.02, .22), PAINT, .0066, .35), "Chest", "CHEST WEAVE", [(.14, .70, .13), (-.14, .70, .13)], hot=True)
    it.part(plate("Belly", armor(belly_s, .008, open_=[lambda P: .625 - P[..., 1], lambda P: P[..., 1] - .345], lines=[lambda P: np.abs((P[..., 1] - .35 - .6 * np.abs(P[..., 0])) % .058 - .029), lambda P: np.abs(P[..., 0]) - .105], second=[lambda P: np.maximum(np.abs(np.abs(P[..., 0]) - .125) - .010, -P[..., 2])]), (-.23, .32, -.2), (.23, .66, .2), PAINT, .0066, .35), "Belly", "BELLY WEAVE", [(.10, .60, .12), (-.10, .60, .12)], hot=True)
    def lines(k, al=None): return [lambda P: np.abs((P[..., 1] + .9 * np.abs(P[..., 2])) % .062 - .031)] if k == 0 else [lambda P: np.abs((al(P) - .5 * np.abs(P[..., 2])) % .07 - .035)]
    def second(k, al=None): return [lambda P: np.abs(P[..., 1] - .440) - .012] if k == 0 else [lambda P: np.abs(al(P) - .10) - .010]
    limbs(it, PAINT, second, lines, True, ("SHOULDER", "FOREARM", "SLEEVE", "CLAW GLOVE"))
    h = Hard(); torso = lambda P: torso_s(P)          # glowing lines that run from the pulse core over the chest
    for s in (1, -1):
        for a, b in (((.040, .815), (.150, .905)), ((.040, .785), (.165, .800)), ((.028, .765), (.090, .690))): h.tube([front(torso, s * (a[0] + (b[0] - a[0]) * t), a[1] + (b[1] - a[1]) * t, .0045) for t in np.linspace(0, 1, 9)], .0030, GLOW, seg=6)
    it.part(h, "Lines", "PULSE LINES", gadget=True, terminal=front(torso, .09, .69, .008)); h = Hard(); z = front(torso, 0, .80)[2]; ring(h, .020, .030, z - .010, .014, DARK, "z", 28, at=(0, .80, 0)); prism(h, [(0, .782), (.0155, .800), (0, .818), (-.0155, .800)], z - .008, z + .006, GLOW); it.part(h, "Core", "PULSE CORE", gadget=True, terminal=(0, .765, z))
    eyes2(it, .052, .0135, 20, .043, .012); it.d.update(wires=[["Core", "Lines"], ["Core", "Eyes"]], grip=[0, .9, 0]); it.done()
def RedMender():
    """A quilted red and black suit with a healing pump. Whatever you lose in it grows back."""
    it = Item("RedMender", "RED MENDER SUIT", kind="suit", mass=6, damage=40, power="mend", colors=["Red", "Black"]); jaw, face, eye, neck = suit_common(it); harness(it); lo, hi = HEADC - A(.14, .155, .16), HEADC + A(.14, .18, .18)
    def msk(P): Q = mirror(P) - HEADC; d = helm(P); d = sminn(d, cap(Q, (0, .030, .128), (0, -.040, .136), .007, .012), .03); return sminn(d, cap(Q, (.030, .036, .124), (.088, .022, .082), .007, .006), .016)
    slit = lambda P: box(mirror(P), HEADC + A(.043, .010, .13), (.024, .0095, .06), .004, (0, 0, -8)); band = lambda P: np.abs(P[..., 1] - HEADC[1] - .010 - .42 * P[..., 0]) - .034 - .02 * np.abs(P[..., 0]); stitch = lambda P: np.abs(P[..., 0]) + .0016 * (np.sin(P[..., 1] * 900) > 0)
    it.part(plate("Mask", armor(msk, .008, open_=[slit, neck], lines=[lambda P: stitch(P) + 10 * (np.abs(P[..., 1] - HEADC[1]) < .05) * (P[..., 2] > 0), lambda P: np.abs(band(P))], second=[lambda P: np.maximum(band(P), -(P[..., 2] + .02))]), lo, hi, PAINT, .0044, .45), "Mask", "STITCHED MASK", [(.10, HEADC[1] - .06, .03), (-.10, HEADC[1] - .06, .03)], hot=True)
    quilt = lambda P: np.minimum(np.abs((P[..., 1] + P[..., 0] * .8) % .052 - .026), np.abs((P[..., 1] - P[..., 0] * .8) % .052 - .026)); armh = lambda P: ell(mirror(P), (.235, .875, 0), (.055, .085, .085)); nk = lambda P: cap(P, (0, .9, 0), (0, 1.1, 0), .088); core = lambda P: np.maximum(np.hypot(P[..., 0] + .085, P[..., 1] - .80) - .036, -P[..., 2])
    side = lambda P: .118 - .25 * (P[..., 1] - .75) - np.abs(P[..., 0])
    it.part(plate("Chest", armor(torso_s, .010, open_=[core, lambda P: .985 - P[..., 1], lambda P: P[..., 1] - .645 - .10 * np.abs(P[..., 0]), armh, nk], lines=[quilt, side], second=[side]), (-.30, .60, -.20), (.30, 1.02, .22), PAINT, .0066, .35), "Chest", "QUILTED VEST", [(.14, .70, .13), (-.14, .70, .13)], hot=True)
    it.part(plate("Belly", armor(belly_s, .009, open_=[lambda P: .625 - P[..., 1], lambda P: P[..., 1] - .345], lines=[quilt, lambda P: np.abs(P[..., 0]) - .100], second=[lambda P: .100 - np.abs(P[..., 0])]), (-.23, .32, -.2), (.23, .66, .2), PAINT, .0066, .35), "Belly", "QUILTED BELLY", [(.10, .60, .12), (-.10, .60, .12)], hot=True)
    h = Hard(); n = 30; R = lambda t: [(math.sin(a) * r, .435, math.cos(a) * r) for a in [t] for r in [next(r for r in np.arange(.30, .05, -.001) if belly_s(A(math.sin(a) * r, .435, math.cos(a) * r)[None])[0] < .012)]][0]
    pts = [R(t) for t in np.linspace(0, 2 * math.pi, n + 1)]
    for a, b in zip(pts, pts[1:]): m = (A(*a) + A(*b)) / 2; d = A(*b) - A(*a); h.box(m, (np.linalg.norm(d) * 1.15, .030, .007), LEATHER, .0015, (0, -math.degrees(math.atan2(d[2], d[0])), 0))
    for t in (-1.0, -.62, .62, 1.0, 2.4, 2.9, -2.4, -2.9): c = A(*R(t)); h.box(c + A(math.sin(t), 0, math.cos(t)) * .012, (.040, .046, .024), LEATHER, .005, (0, math.degrees(t), 0)); h.box(c + A(math.sin(t), 0, math.cos(t)) * .0250 + A(0, .010, 0), (.042, .020, .004), DARK, .002, (0, math.degrees(t), 0))
    c = A(*R(0)); h.box(c + A(0, 0, .006), (.062, .044, .010), STEEL, .004); h.box(c + A(0, 0, .0115), (.034, .010, .004), "GemGreen", .002); h.box(c + A(0, 0, .0115), (.010, .032, .004), "GemGreen", .002); it.part(h, "Belt", "POUCH BELT", [(.05, .435, c[2] + .01), (-.05, .435, c[2] + .01)])
    def lines(k, al=None): return [quilt] if k == 0 else [lambda P: np.abs(al(P) - .07), lambda P: np.abs(al(P) - .25)]
    def second(k, al=None): return [lambda P: .30 - P[..., 1], lambda P: .03 - np.abs(P[..., 2])][:1] if k == 0 else [lambda P: np.maximum(.07 - al(P), al(P) - .25)]
    limbs(it, PAINT, second, lines, False, ("SHOULDER PAD", "FOREARM GUARD", "SLEEVE", "GLOVE"))
    h = Hard(); z = front(torso_s, -.085, .80)[2]; ring(h, .026, .037, z - .016, .022, DARK, "z", 32, at=(-.085, .80, 0)); h.rod((-.085, .80, z - .012), (-.085, .80, z + .002), .026, BLACK, seg=26); h.box((-.085, .80, z + .004), (.036, .011, .006), "GemGreen", .002); h.box((-.085, .80, z + .004), (.011, .036, .006), "GemGreen", .002); it.part(h, "Core", "HEALING PUMP", gadget=True, terminal=(-.085, .765, z))
    h = Hard()
    for dx in (0, .012): h.tube([(x + dx, y, front(torso_s, x + dx, y, .006)[2]) for x, y in [(-.085 + .185 * t, .760 - .05 * math.sin(t * math.pi)) for t in np.linspace(0, 1, 15)]], .0042, "GemGreen", seg=7)
    it.part(h, "Lines", "HEALING TUBES", gadget=True, terminal=front(torso_s, .10, .76, .008)); eyes2(it, .046, .0175, -8, .043, .010); it.d.update(wires=[["Core", "Lines"], ["Core", "Eyes"]], grip=[0, .9, 0]); it.done()

def BadgerClaw():
    """A brawler's suit after a badger: stripes over the mask, small round ears, a ruff of fur and claws that shoot out of the back of the hands."""
    it = Item("BadgerClaw", "BADGER CLAW SUIT", kind="suit", mass=6, damage=40, power="claw", colors=["Yellow", "Black"]); jaw, face, eye, neck = suit_common(it); harness(it); lo, hi = HEADC - A(.15, .155, .16), HEADC + A(.15, .20, .19)
    def snout(P):
        Q = mirror(P) - HEADC; d = helm(P); d = sminn(d, ell(Q, (0, -.034, .118), (.034, .030, .046)), .034); d = sminn(d, cap(Q, (.016, .040, .120), (.086, .034, .090), .010, .008), .016)
        ear = ell(Q, (.094, .104, -.012), (.034, .036, .016)); ear = smaxx(ear, -ell(Q, (.096, .106, .006), (.021, .023, .013)), .004); return sminn(d, ear, .016)
    slit = lambda P: box(mirror(P), HEADC + A(.043, .010, .13), (.025, .0088, .06), .003, (0, 0, 13)); q = lambda P: mirror(P) - HEADC
    stripe = lambda P: np.maximum(np.abs(q(P)[..., 0] - .046 - .10 * np.maximum(0, q(P)[..., 1])) - .019 - .05 * np.maximum(0, q(P)[..., 1]), -(q(P)[..., 1] + .012)); nose = lambda P: ell(P - HEADC, (0, -.022, .160), (.020, .014, .022))
    it.part(plate("Mask", armor(snout, .008, open_=[slit, neck], lines=[stripe, lambda P: np.abs(P[..., 0]) + 10 * (P[..., 1] < HEADC[1] + .02)], second=[stripe, nose]), lo, hi, PAINT, .0044, .45), "Mask", "BADGER MASK", [(.10, HEADC[1] - .06, .03), (-.10, HEADC[1] - .06, .03)], hot=True)
    armh = lambda P: ell(mirror(P), (.235, .875, 0), (.055, .085, .085)); nk = lambda P: cap(P, (0, .9, 0), (0, 1.1, 0), .088); ax = lambda P: np.abs(P[..., 0])
    rip = lambda P: np.maximum(np.min([np.abs(P[..., 1] - c + .42 * (ax(P) - .20)) - .0150 * np.clip((ax(P) - .045) / .05, 0, 1) for c in (.700, .755, .810)], axis=0), .055 - ax(P)); yoke = lambda P: .895 - .28 * ax(P) - P[..., 1]
    it.part(plate("Chest", armor(torso_s, .010, open_=[lambda P: .985 - P[..., 1], lambda P: P[..., 1] - .645 - .10 * ax(P), armh, nk], lines=[yoke, lambda P: ax(P) + 10 * (P[..., 2] > 0), lambda P: np.abs(ax(P) - .050) + 10 * (P[..., 2] < 0) + 10 * (P[..., 1] > .80)], second=[rip, yoke]), (-.30, .60, -.20), (.30, 1.02, .22), PAINT, .0066, .35), "Chest", "STRIPED CHEST", [(.14, .70, .13), (-.14, .70, .13)], hot=True)
    it.part(plate("Belly", armor(belly_s, .009, open_=[lambda P: .625 - P[..., 1], lambda P: P[..., 1] - .345], lines=[lambda P: np.abs((P[..., 1] - .35) % .064 - .032) + 10 * (ax(P) > .105), lambda P: ax(P) - .105], second=[lambda P: .105 - ax(P) + 10 * (P[..., 2] > 0), lambda P: np.maximum(.120 - ax(P), 0) + 10 * (P[..., 1] > .44)]), (-.23, .32, -.2), (.23, .66, .2), PAINT, .0066, .35), "Belly", "TOUGH BELLY", [(.10, .60, .12), (-.10, .60, .12)], hot=True)
    def lines(k, al=None): return [lambda P: np.abs(P[..., 1] - .30), lambda P: np.abs(P[..., 1] - .42)] if k == 0 else [lambda P: np.abs(al(P) - .09), lambda P: np.abs(al(P) - .27)]
    def second(k, al=None): return [lambda P: np.min([np.abs(P[..., 1] - c - .25 * P[..., 2]) for c in (.325, .360, .395)], axis=0) - .0095] if k == 0 else [lambda P: np.maximum(.09 - al(P), al(P) - .27)]
    limbs(it, PAINT, second, lines, False, ("SHOULDER PAD", "FOREARM GUARD", "SLEEVE", "HEAVY GLOVE"))
    h = Hard(); rng = np.random.RandomState(5)      # the ruff: tufts of fur round the neck
    for row, (r0, y0, l, n) in enumerate(((.118, .985, .058, 26), (.104, 1.000, .050, 22))):
        for k in range(n):
            t = 2 * math.pi * (k + .5 * row) / n + rng.uniform(-.05, .05); d = A(math.sin(t), 0, math.cos(t)); a = d * (r0 - .020) * A(1.12, 1, .96) + A(0, y0, -.008); out = l * rng.uniform(.8, 1.15); e = a + d * out * .80 + A(0, -out * .55 - .004, 0); m = (a + e) / 2 + A(0, .007, 0); h.rod(tuple(a), tuple(m), .0125, BLACK if k % 3 else LEATHER, r2=.0105, seg=7); h.rod(tuple(m), tuple(e), .0105, BLACK if k % 3 else LEATHER, r2=.0010, seg=7)
    it.part(h, "Ruff", "FUR RUFF", [(0, .985, .11), (0, .985, -.12)])
    h = Hard(); n = 30; R = lambda t: [(math.sin(t) * r, .425, math.cos(t) * r) for r in [next(r for r in np.arange(.30, .05, -.001) if belly_s(A(math.sin(t) * r, .425, math.cos(t) * r)[None])[0] < .012)]][0]; pts = [R(t) for t in np.linspace(0, 2 * math.pi, n + 1)]
    for a, b in zip(pts, pts[1:]): m = (A(*a) + A(*b)) / 2; d = A(*b) - A(*a); h.box(m, (np.linalg.norm(d) * 1.15, .034, .008), LEATHER, .0015, (0, -math.degrees(math.atan2(d[2], d[0])), 0))
    c = A(*R(0)); h.box(c + A(0, 0, .006), (.086, .050, .010), STEEL, .006); [h.box(c + A(x, 0, .0125), (.0065, .036, .004), DARK, .0015, (0, 0, -16)) for x in (-.018, 0, .018)]; it.part(h, "Belt", "CLAW MARK BELT", [(.06, .425, c[2] + .01), (-.06, .425, c[2] + .01)])
    h = Hard(); z = front(torso_s, 0, .860)[2]; h.box((0, .862, z + .003), (.040, .026, .010), DARK, .004); h.box((0, .862, z + .0085), (.024, .010, .004), GLOW, .0015); it.part(h, "Core", "HEALING CELL", gadget=True, terminal=(0, .838, z + .004))
    eyes2(it, .049, .0155, 13, .043, .010); it.d.update(wires=[["Core", "Eyes"]], grip=[0, .9, 0]); it.done()

# ---------------------------------------------------------------- hand pistols
def frame(h, l, w=.026, y=0., g=.098, lean=17, mat=PAINT): h.box((0, y, l / 2 - .032), (w, .020, l), mat, .004); grip_(h, .0, y - .008, w + .003, g, lean); guard(h, .012, .066, y - .008, .029)
def slide(h, z0, z1, w=.0265, y=.024, hh=.028, mat=PAINT2): h.box((0, y, (z0 + z1) / 2), (w, hh, z1 - z0), mat, .004); serr(h, y, z0 + .010, 7, w / 2 + .0003); h.box((w / 2 - .001, y + .006, .052), (.004, .012, .028), STEEL, .001); h.box((0, y + hh / 2 + .0025, z0 + .010), (.016, .005, .007), BLACK, .001); h.box((0, y + hh / 2 + .0025, z1 - .007), (.004, .006, .006), BLACK, .001)
def pmag(h, lean=17, g=.098, w=.020): r = math.radians(lean); L = g * .53; h.box((0, -.008 - L * math.cos(r), -L * math.sin(r)), (w, g, .031), DARK, .003, (lean, 0, 0)); L = g * 1.06; h.box((0, -.008 - L * math.cos(r), -L * math.sin(r)), (w + .009, .010, .046), BLACK, .003, (lean, 0, 0))
def PocketPistol():
    it = gun("PocketPistol", "POCKET PISTOL", mass=.45, damage=12, recoil=[2.2, 5], rpm=440, rounds=8, spread=1.3, colors=["Silver", "Black"]); h = Hard(); frame(h, .115, .023, 0, .074); it.part(h, "Frame", "SMALL FRAME", base=True)
    h = Hard(); slide(h, -.036, .084, .0235, .021, .024); it.part(h, "Slide", "SMALL SLIDE", [(0, .009, -.02)], bevel=0); h = Hard(); barrel(h, .021, .02, .0875, .0062, None, .0038); it.part(h, "Barrel", "TINY BARREL", [(0, .021, .086)]); h = Hard(); pmag(h, 17, .074, .016); it.part(h, "Magazine", "SMALL MAG", gadget=True)
    it.d.update(grip=[0, -.035, -.010], muzzle=[0, .021, .090], support=[0, -.045, 0], action="Slide", travel=.024, eject=[.014, .028, .04]); it.done()
def LongSlide():
    it = gun("LongSlide", "LONG SLIDE .45", mass=1.1, damage=27, recoil=[3.4, 7.5], rpm=340, rounds=8, spread=.35, colors=["Silver", "Brown"]); h = Hard(); h.box((0, 0, .060), (.026, .020, .200), PAINT, .004); grip_(h, 0, -.008, .029, .102, 17, PAINT2); guard(h, .012, .068, -.008, .030); h.box((0, .012, -.046), (.010, .014, .022), PAINT, .004); it.part(h, "Frame", "STEEL FRAME", base=True)
    h = Hard(); slide(h, -.046, .190, .0265, .025, .029, PAINT); vents(h, .027, .115, 4, .016, .0134, (.002, .010, .008)); it.part(h, "Slide", "LONG SLIDE", [(0, .010, -.02)], bevel=0); h = Hard(); barrel(h, .025, .02, .194, .0080, None, .0056); ring(h, .008, .0125, .186, .006, GOLD, "z", 20, .001, (0, .025, 0)); it.part(h, "Barrel", "MATCH BARREL", [(0, .025, .192)]); h = Hard(); pmag(h, 17, .100, .018); it.part(h, "Magazine", "STEEL MAG", gadget=True)
    extras(it, (.025, .195), (.041, -.010), None, .0150, .12); it.d.update(grip=[0, -.046, -.012], muzzle=[0, .025, .198], support=[0, -.05, 0], action="Slide", travel=.038, eject=[.016, .034, .05]); it.done()
def TargetPistol():
    it = gun("TargetPistol", "TARGET PISTOL", mass=1.0, damage=14, recoil=[.9, 2], rpm=480, rounds=10, spread=.12, colors=["Blue", "Silver"]); h = Hard(); h.box((0, .012, .030), (.027, .044, .130), PAINT, .006); grip_(h, 0, -.010, .034, .108, 22, WOOD); guard(h, .012, .068, -.010, .030); h.box((0, -.112, -.040), (.050, .010, .064), WOOD, .004, (22, 0, 0)); it.part(h, "Body", "TARGET FRAME", base=True)
    h = Hard(); barrel(h, .022, .092, .255, .0125, None, .0034); rail(h, .0, .20, .042, DARK); h.box((0, .050, .245), (.003, .014, .010), BLACK, .001); h.box((0, -.002, .150), (.016, .016, .100), PAINT2, .004); it.part(h, "Barrel", "BULL BARREL", [(0, .036, .096), (0, .008, .096)]); h = Hard(); h.rod((0, .022, -.060), (0, .022, -.032), .0105, STEEL, seg=16); [h.box((s * .016, .022, -.050), (.012, .010, .012), DARK, .002) for s in (1, -1)]; it.part(h, "Slide", "BOLT", gadget=True)
    extras(it, (.022, .256), (.046, .03), None, .0160, .12); it.d.update(grip=[0, -.050, -.015], muzzle=[0, .022, .258], support=[0, -.055, 0], action="Slide", travel=.022, eject=[.016, .030, .03]); it.done()
def Derringer():
    it = gun("Derringer", "TWO SHOT DERRINGER", mass=.4, damage=40, recoil=[5, 13], rpm=200, rounds=2, spread=1.4, colors=["Gold", "Brown"]); h = Hard(); prism(h, [(-.030, .030), (.020, .034), (.020, -.004), (-.006, -.012), (-.030, -.004)], -.010, .010, PAINT, "zy"); prism(h, [(-.008, -.004), (-.034, .010), (-.056, -.022), (-.066, -.062), (-.040, -.070), (-.026, -.034)], -.012, .012, PAINT2, "zy"); h.box((0, .036, -.026), (.006, .018, .010), STEEL, .002, (-28, 0, 0)); h.box((0, -.016, .010), (.005, .016, .006), STEEL, .002, (18, 0, 0)); it.part(h, "Frame", "TINY FRAME", base=True, bevel=.003)
    h = Hard(); [barrel(h, y, .020, .090, .0095, None, .0056) for y in (.026, .007)]; h.box((0, .0165, .055), (.012, .020, .066), STEEL, .002); h.box((0, .037, .084), (.003, .006, .006), GOLD, .001); it.part(h, "Barrel", "TWO BARRELS", [(0, .036, .024)]); h = Hard(); h.rod((-.014, .016, .012), (.014, .016, .012), .0050, GOLD, seg=14); h.box((.016, .010, .006), (.004, .020, .010), GOLD, .001); it.part(h, "Latch", "BARREL LATCH", gadget=True)
    it.d.update(grip=[0, -.026, -.036], muzzle=[0, .026, .093], support=[0, -.03, 0], action="", travel=0, eject=[0, .04, 0]); it.done()
def SnubRevolver():
    it = gun("SnubRevolver", "SNUB REVOLVER", mass=.7, damage=30, recoil=[3.8, 10], rpm=220, rounds=5, spread=1.1, colors=["Black", "Brown"]); h = Hard(); prism(h, [(-.026, .040), (.062, .040), (.062, .032), (-.004, .032), (-.004, -.006), (.062, -.006), (.062, -.016), (-.018, -.016), (-.032, .010)], -.0095, .0095, PAINT, "zy"); grip_(h, -.016, -.010, .027, .078, 22, PAINT2); guard(h, -.006, .050, -.016, .028); h.box((0, .042, -.030), (.006, .018, .010), STEEL, .002, (-25, 0, 0)); it.part(h, "Frame", "SNUB FRAME", base=True, bevel=.002)
    h = Hard(); h.rod((0, .013, -.002), (0, .013, .058), .0180, STEEL, seg=30)
    for k in range(5): a = k * 2 * math.pi / 5; c = (.0112 * math.cos(a), .013 + .0112 * math.sin(a)); h.rod((c[0], c[1], .058), (c[0], c[1], .0586), .0050, VOID, bevel=0, seg=12); h.rod((c[0], c[1], -.0026), (c[0], c[1], -.002), .0053, VOID, bevel=0, seg=16); a += math.pi / 5; h.rod((.019 * math.cos(a), .013 + .019 * math.sin(a), .018), (.019 * math.cos(a), .013 + .019 * math.sin(a), .056), .0034, DARK, seg=8)
    it.part(h, "Cylinder", "FIVE SHOT CYLINDER", gadget=True); h = Hard(); barrel(h, .024, .062, .112, .0095, None, .0056); h.box((0, .011, .084), (.011, .016, .044), PAINT, .003); h.box((0, .036, .100), (.004, .010, .018), PAINT, .001); it.part(h, "Barrel", "SNUB BARREL", [(0, .037, .065), (0, -.002, .065)])
    it.d.update(grip=[0, -.040, -.026], muzzle=[0, .024, .115], support=[0, -.045, -.01], action="Cylinder", travel=0); it.done()
def RayPistol():
    it = gun("RayPistol", "RETRO RAY GUN", mass=.8, damage=26, recoil=[1.2, 2.6], rpm=260, rounds=99, spread=.3, fire="energy", colors=["Red", "Silver"]); h = Hard(); h.lathe([(0, -.070), (.016, -.066), (.030, -.045), (.034, -.015), (.030, .020), (.020, .050), (.014, .060), (0, .060)], PAINT, 30, "z", (0, .030, 0)); grip_(h, .0, .004, .027, .100, 20, PAINT2); guard(h, .012, .062, .006, .032); prism(h, [(-.055, .058), (.020, .064), (-.030, .098), (-.072, .096)], -.003, .003, PAINT2, "zy"); it.part(h, "Body", "RAY GUN BODY", base=True)
    h = Hard(); h.rod((0, .030, .058), (0, .030, .175), .0070, GLASS, seg=16); [ring(h, .0065, r, z, .006, STEEL, "z", 28, .001, (0, .030, 0)) for z, r in ((.070, .030), (.092, .025), (.114, .020), (.136, .015))]; h.rod((0, .030, .170), (0, .030, .192), .0110, PAINT2, seg=18, r2=.006); h.rod((0, .030, .190), (0, .030, .196), .0075, GLOW, seg=14); it.part(h, "Barrel", "RING EMITTER", [(0, .044, .064), (0, .016, .064)])
    h = Hard(); h.rod((-.037, .030, -.012), (.037, .030, -.012), .013, GLOW, seg=20); [ring(h, .011, .018, s * .034 - .003, .006, DARK, "x", 20, .001, (0, .030, -.012)) for s in (1, -1)]; it.part(h, "Cell", "RAY CELL", gadget=True, terminal=(.040, .030, -.012)); it.part(button(Hard(), (0, .060, .030), "y"), "Button", "RAY SWITCH", gadget=True, terminal=(0, .074, .030)); it.d.update(wires=[["Cell", "Button"]], grip=[0, -.038, -.014], muzzle=[0, .030, .198], support=[0, -.05, 0], action="", travel=0); it.done()
def Broomhandle():
    it = gun("Broomhandle", "ANTIQUE PISTOL", mass=1.1, damage=21, recoil=[2.6, 6], rpm=420, rounds=10, spread=.6, colors=["Black", "Brown"]); h = Hard(); h.box((0, .020, .010), (.022, .044, .125), PAINT, .004); h.box((0, -.030, .046), (.022, .064, .040), PAINT, .004); guard(h, -.022, .026, -.002, .030); h.lathe([(0, 0), (.0125, .0), (.0135, .02), (.0120, .06), (.0150, .095), (.0165, .104), (0, .106)], PAINT2, 20, "y", (0, 0, 0)); H = h.v; it.part(h, "Frame", "BOX FRAME", base=True)
    o = bpy.data.objects["Frame"]                       # the round handle was turned pointing up; it belongs under the frame, leaning back
    for v in o.data.vertices:
        x, y, z = v.co.x, v.co.z, -v.co.y
        if x * x + z * z < .0175 ** 2 and o.data.materials[0] is not None and any(True for _ in (0,)) and v.index in HANDLE(o): r = math.radians(20); yy, zz = -.002 - y * math.cos(r) - z * math.sin(r) * 0, -.034 - y * math.sin(r) + z; v.co = (x, -zz, yy)
    h = Hard(); barrel(h, .030, .072, .215, .0068, None, .0044); h.rod((0, .030, .070), (0, .030, .100), .0100, STEEL, r2=.0070, seg=18); h.box((0, .040, .208), (.003, .010, .008), BLACK, .001); h.box((0, .046, .078), (.014, .010, .020), DARK, .002); it.part(h, "Barrel", "THIN BARREL", [(0, .042, .074)]); h = Hard(); h.box((0, .034, -.060), (.014, .016, .030), STEEL, .002); [h.box((s * .011, .036, -.066), (.010, .012, .012), DARK, .002) for s in (1, -1)]; it.part(h, "Slide", "SQUARE BOLT", gadget=True)
    it.d.update(grip=[0, -.050, -.050], muzzle=[0, .030, .218], support=[0, -.045, .03], action="Slide", travel=.026, eject=[0, .050, .0]); it.done()
def HANDLE(o):
    """The corners that belong to the wood handle."""
    if not hasattr(HANDLE, "k") or HANDLE.k[0] is not o: m = [i for i, x in enumerate(o.data.materials) if x.name.startswith("Paint2")]; HANDLE.k = (o, {v for p in o.data.polygons if p.material_index in m for v in p.vertices})
    return HANDLE.k[1]
def TacPistol():
    it = gun("TacPistol", "TACTICAL PISTOL", mass=.9, damage=20, recoil=[2.2, 4.6], rpm=520, rounds=21, spread=.5, colors=["Green", "Black"]); h = Hard(); frame(h, .190, .028, 0, .104); rail(h, .082, .150, -.014); h.box((0, .004, -.034), (.022, .014, .030), PAINT, .005); it.part(h, "Frame", "TACTICAL FRAME", base=True)
    h = Hard(); slide(h, -.040, .155, .0280, .0245, .029); [h.box((s * .0142, .0245, .104 + k * .010), (.0016, .018, .005), BLACK, .0005, (20, 0, 0)) for s in (1, -1) for k in range(4)]; h.box((0, .040, .030), (.014, .004, .024), VOID, .001); it.part(h, "Slide", "CUT SLIDE", [(0, .010, -.02)], bevel=0); h = Hard(); barrel(h, .0245, .02, .166, .0076, None, .0046); h.box((0, .0245, .180), (.027, .030, .030), DARK, .004); vents(h, .0245, .174, 2, .012, .0138, (.002, .016, .006)); bore(h, .0245, .1950, .0050); it.part(h, "Barrel", "VENTED BARREL", [(0, .040, .168)]); h = Hard(); pmag(h, 17, .116); it.part(h, "Magazine", "LONG PISTOL MAG", gadget=True)
    extras(it, (.0245, .196), (.0395, -.012), None, .0155, .12); it.d.update(grip=[0, -.046, -.012], muzzle=[0, .0245, .198], support=[0, -.05, 0], action="Slide", travel=.034, eject=[.016, .034, .05]); it.done()

# ---------------------------------------------------------------- bigger guns
def BattleRifle():
    it = gun("BattleRifle", "BATTLE RIFLE", mass=4.6, damage=44, recoil=[3.6, 5.6], rpm=560, auto=True, rounds=20, spread=.6, colors=["Brown", "Black"]); h = Hard(); h.box((0, .018, .030), (.038, .062, .260), PAINT, .006); grip_(h, -.050, -.012, .030, .104, 18); guard(h, -.032, .034, -.012, .033); rail(h, -.09, .15, .0515); h.box((.0195, .026, .045), (.003, .020, .060), STEEL, .001); h.rod((-.019, .040, .08), (-.042, .040, .08), .005, BLACK, seg=12); it.part(h, "Body", "BATTLE RIFLE BODY", base=True)
    h = Hard(); barrel(h, .026, .160, .560, .0100, .060, .0056); h.box((0, .022, .270), (.046, .050, .220), PAINT2, .010); vents(h, .026, .190, 6, .030, .0232, (.003, .012, .018)); h.box((0, .050, .385), (.010, .030, .014), BLACK, .002); it.part(h, "Barrel", "HEAVY BARREL", [(.020, .030, .164), (-.020, .030, .164)]); h = Hard(); polystock(h, -.100, .042, .21); it.part(h, "Stock", "RIFLE STOCK", [(0, .042, -.102)], bevel=.004); h = Hard(); mag(h, -.035, .068, 5, .026, .066, .0006, 1.0); it.part(h, "Magazine", "BIG BOX MAG", gadget=True)
    extras(it, (.026, .561), (.056, .03), (-.004, .30), .0200, .17); it.d.update(grip=[0, -.060, -.066], muzzle=[0, .026, .564], support=[0, -.010, .28], action="", travel=0, eject=[.024, .028, .05]); it.done()
def ScoutRifle():
    it = gun("ScoutRifle", "SCOUT RIFLE", mass=3.2, damage=70, recoil=[6, 11], rpm=75, rounds=6, spread=.12, pump=True, bolt=True, colors=["Brown", "Black"]); h = Hard(); prism(h, [(-.060, .022), (.330, .018), (.335, .002), (.120, -.010), (.050, -.020), (-.060, -.022)], -.0185, .0185, PAINT, "zy"); h.rod((0, .030, -.060), (0, .030, .150), .0145, DARK, seg=20); guard(h, -.030, .036, -.020, .030); h.box((0, -.030, .078), (.022, .026, .060), DARK, .003); rail(h, .150, .290, .040); it.part(h, "Body", "SCOUT BODY", base=True, bevel=.005)
    h = Hard(); barrel(h, .030, .150, .590, .0082, .030, .0050); h.box((0, .044, .570), (.003, .016, .008), BLACK, .001); it.part(h, "Barrel", "SCOUT BARREL", [(0, .042, .153)]); h = Hard(); woodstock(h, -.060, .024, .28); it.part(h, "Stock", "SCOUT STOCK", [(0, .024, -.064)], bevel=.007); h = Hard(); h.rod((0, .032, -.095), (0, .032, -.056), .0085, STEEL, seg=14); h.rod((.008, .032, -.076), (.048, .014, -.080), .0045, STEEL, seg=10); h.rod((.046, .015, -.080), (.056, .010, -.081), .0088, STEEL, seg=14); it.part(h, "Bolt", "BOLT HANDLE", gadget=True); h = Hard(); scope(h, .074, .220, .18, .0115); it.part(h, "Scope", "SCOUT SCOPE", gadget=True)
    it.d.update(grip=[0, -.040, -.112], muzzle=[0, .030, .593], support=[0, .0, .22], action="Bolt", travel=.055, eject=[.022, .032, .05]); it.done()
def NightSMG():
    it = gun("NightSMG", "SILENT SMG", mass=2.5, damage=15, recoil=[.9, 1.7], rpm=720, auto=True, rounds=30, spread=.9, colors=["Black", "Purple"]); h = Hard(); h.rod((0, .026, -.100), (0, .026, .120), .0215, PAINT, seg=26); h.box((0, .002, .030), (.030, .040, .170), PAINT, .006); grip_(h, -.030, -.014, .029, .100, 14); guard(h, -.012, .052, -.014, .031); rail(h, -.06, .11, .0500); it.part(h, "Body", "ROUND BODY", base=True)
    h = Hard(); h.rod((0, .026, .118), (0, .026, .330), .0235, PAINT2, seg=28, bevel=.004); [ring(h, .0225, .0250, .150 + k * .024, .005, DARK, "z", 28, .0005, (0, .026, 0)) for k in range(7)]; bore(h, .026, .330, .0062); it.part(h, "Barrel", "SILENT BARREL", [(0, .049, .122), (0, .003, .122)]); h = Hard(); [h.rod((s * .014, .030, -.098), (s * .014, .030, -.265), .0042, DARK, seg=8) for s in (1, -1)]; h.box((0, -.005, -.268), (.036, .095, .012), RUBBER, .004); it.part(h, "Stock", "WIRE STOCK", [(.014, .030, -.100), (-.014, .030, -.100)]); h = Hard(); mag(h, -.030, .085, 6, .021, .036, .0028, 5); it.part(h, "Magazine", "CURVED SMG MAG", gadget=True)
    it.d.update(grip=[0, -.056, -.044], muzzle=[0, .026, .333], support=[0, .004, .20], action="", travel=0, eject=[.024, .034, .03]); it.done()
def PumpShorty():
    it = gun("PumpShorty", "SHORTY SHOTGUN", mass=2.2, damage=12, recoil=[11, 20], rpm=85, rounds=4, pellets=9, spread=5.4, pump=True, colors=["Red", "Black"]); h = Hard(); h.box((0, .012, .030), (.036, .060, .170), PAINT, .008); h.box((.0185, .022, .045), (.003, .020, .060), STEEL, .001); grip_(h, -.044, -.012, .031, .104, 24); guard(h, -.026, .038, -.016, .033); rail(h, -.04, .10, .045); it.part(h, "Body", "SHORTY BODY", base=True)
    h = Hard(); barrel(h, .028, .112, .300, .0118, None, .0092); h.rod((0, -.004, .112), (0, -.004, .285), .0125, DARK, seg=20); h.rod((0, -.004, .285), (0, -.004, .296), .0145, STEEL, seg=12); h.box((0, .012, .276), (.014, .034, .012), DARK, .003); it.part(h, "Barrel", "SHORT SHOTGUN BARREL", [(0, .041, .116)]); h = Hard(); h.lathe([(.0135, .165), (.022, .168), (.023, .175), (.023, .245), (.022, .252), (.0135, .255)], PAINT2, 22, "z", (0, -.004, 0), closed=True); [ring(h, .022, .0242, .180 + k * .013, .006, RUBBER, "z", 22, .001, (0, -.004, 0)) for k in range(5)]; h.box((0, -.060, .212), (.024, .080, .026), PAINT2, .007); it.part(h, "Pump", "FRONT GRIP", [(.02, -.004, .168)])
    it.d.update(grip=[0, -.058, -.060], muzzle=[0, .028, .303], support=[0, -.045, .212], action="Pump", travel=.050, eject=[.022, .022, .05]); it.done()
def NailGun():
    it = gun("NailGun", "NAIL GUN", mass=2.0, damage=10, recoil=[1.2, 2.2], rpm=620, auto=True, rounds=60, spread=1.0, fire="nail", colors=["Yellow", "Black"]); h = Hard(); h.box((0, .030, .030), (.056, .066, .150), PAINT, .012); grip_(h, -.014, -.002, .032, .104, 6); guard(h, .006, .066, -.002, .034); h.box((0, -.108, -.010), (.058, .020, .090), PAINT, .006); h.rod((0, .030, -.046), (0, .030, -.056), .026, BLACK, seg=24); [h.box((s * .0285, .030, .01 + k * .014), (.002, .036, .006), BLACK, .0005) for s in (1, -1) for k in range(5)]; it.part(h, "Body", "NAIL GUN BODY", base=True)
    h = Hard(); h.rod((0, .030, .104), (0, .030, .150), .0190, DARK, seg=20); h.rod((0, .030, .150), (0, .030, .185), .0095, STEEL, seg=16); h.box((0, .030, .172), (.030, .012, .016), STEEL, .002); bore(h, .030, .185, .0040); it.part(h, "Barrel", "NAIL NOSE", [(0, .050, .108), (0, .010, .108)]); h = Hard(); h.box((0, -.046, .120), (.020, .130, .030), DARK, .004, (-20, 0, 0)); [h.box((0, -.004 - k * .011, .1215 - k * .004 + .012), (.022, .003, .024), GOLD, .0005, (-20, 0, 0)) for k in range(9)]; it.part(h, "Magazine", "NAIL RACK", gadget=True); h = Hard(); h.box((0, -.136, -.010), (.066, .038, .104), DARK, .007); h.box((0, -.136, .043), (.040, .014, .003), "GemGreen", .001); it.part(h, "Battery", "BIG BATTERY", gadget=True)
    it.d.update(grip=[0, -.050, -.018], muzzle=[0, .030, .190], support=[0, -.02, .08], action="", travel=0); it.done()
def RailGun():
    it = gun("RailGun", "RAIL GUN", mass=5.4, damage=96, recoil=[7, 11], rpm=70, rounds=12, spread=.02, fire="rail", colors=["White", "Blue"]); h = Hard(); prism(h, [(-.250, .060), (.100, .064), (.140, .046), (.140, -.006), (.060, -.020), (-.090, -.020), (-.130, -.060), (-.250, -.066)], -.028, .028, PAINT, "zy"); grip_(h, -.020, -.014, .031, .104, 16); guard(h, -.004, .060, -.016, .032); h.box((0, .000, -.255), (.050, .116, .012), RUBBER, .004); it.part(h, "Body", "RAIL BODY", base=True, bevel=.007)
    h = Hard()
    for s in (1, -1): h.box((0, .022 + s * .019, .370), (.030, .016, .480), PAINT2, .004); h.box((0, .022 + s * .0105, .370), (.012, .003, .470), GLOW, .0005)
    [h.box((0, .022, z), (.044, .070, .018), DARK, .005) for z in (.170, .300, .430, .560)]; bore(h, .022, .606, .0070); it.part(h, "Barrel", "TWIN RAILS", [(.014, .050, .145), (-.014, .050, .145), (0, -.008, .145)])
    it.part(coil(Hard(), (0, .066, -.060), (0, 0, 1), .019, .110, 8), "Coil", "CHARGE COIL", gadget=True, terminal=(0, .086, .050)); h = Hard(); h.rod((-.034, .024, -.170), (.034, .024, -.170), .020, GLOW, seg=22); [ring(h, .018, .026, s * .031 - .004, .008, DARK, "x", 22, .001, (0, .024, -.170)) for s in (1, -1)]; it.part(h, "Cell", "POWER CELL", gadget=True, terminal=(.038, .024, -.170)); it.d.update(wires=[["Cell", "Coil"]], grip=[0, -.056, -.036], muzzle=[0, .022, .612], support=[0, -.016, .26], action="", travel=0); it.done()

# ---------------------------------------------------------------- melee
def hilt(it, l=.11, w=.028, gw=.070, mat=LEATHER, label="DAGGER GRIP", pommel=True):
    h = Hard(); h.box((0, -l / 2, 0), (w, l, .020), mat, .007); [h.box((0, -.016 - k * .012, 0), (w + .002, .0035, .0218), BLACK, .001) for k in range(int((l - .03) / .012))]
    if pommel: h.rod((0, -l - .012, 0), (0, -l + .002, 0), .0155, STEEL, seg=18)
    it.part(h, "Grip", label, base=True); h = Hard(); h.box((0, .003, 0), (gw, .010, .022), PAINT, .003); it.part(h, "Guard", "HAND GUARD", [(.02, .009, .008)])
def double(h, pts, w, mat=STEEL):
    """A blade with an edge on both sides. pts: (y, half width)."""
    V, F = [], []; n = len(pts)
    for y, x in pts: V += [(x, y, 0), (0, y, w * min(1, x / .006) / 2), (-x, y, 0), (0, y, -w * min(1, x / .006) / 2)]
    for i in range(n - 1): F += [[i * 4 + k, i * 4 + (k + 1) % 4, (i + 1) * 4 + (k + 1) % 4, (i + 1) * 4 + k] for k in range(4)]
    return h.put(V, F + [[3, 2, 1, 0], [(n - 1) * 4 + k for k in range(4)]], mat)
def Dagger():
    it = Item("Dagger", "THROWING DAGGER", kind="blade", mass=.3, damage=30, edge=True, colors=["Gold", "Black"]); hilt(it, .095, .024, .058); h = Hard(); double(h, [(0, .013), (.05, .0145), (.13, .012), (.18, .006), (.205, .0008)], .0055); h.box((0, .060, 0), (.004, .090, .0060), DARK, .001); it.part(h, "Blade", "DAGGER BLADE", [(0, .010, .004)], hot=True, smooth=20); it.d.update(grip=[0, -.048, 0], edgeAt=[.014, .09, 0], tip=[0, .205, 0]); it.done()
def Machete():
    it = Item("Machete", "MACHETE", kind="blade", mass=.8, damage=48, edge=True, colors=["Black", "Green"]); h = Hard(); prism(h, [(.016, 0), (.017, -.05), (.014, -.10), (.024, -.135), (-.012, -.140), (-.016, -.09), (-.013, -.04), (-.016, 0)], -.0125, .0125, PAINT2); [h.rod((0, -y, -.0135), (0, -y, .0135), .0042, GOLD, seg=12) for y in (.025, .065, .105)]; it.part(h, "Grip", "MACHETE GRIP", base=True, bevel=.005)
    h = Hard(); blade(h, [(-.004, .018, -.014), (.10, .021, -.015), (.24, .031, -.018), (.34, .038, -.020), (.40, .032, -.020), (.435, .012, -.018), (.445, -.006, -.014)], .0055); it.part(h, "Blade", "WIDE BLADE", [(0, .006, .004), (0, .006, -.004)], hot=True, smooth=25); it.d.update(grip=[0, -.066, 0], edgeAt=[.030, .24, 0], tip=[.004, .442, 0]); it.done()
def Cleaver():
    it = Item("Cleaver", "BUTCHER CLEAVER", kind="blade", mass=.9, damage=50, edge=True, colors=["Silver", "Brown"]); h = Hard(); h.box((0, -.060, 0), (.030, .120, .022), PAINT2, .008); [h.rod((0, -y, -.0125), (0, -y, .0125), .0042, STEEL, seg=12) for y in (.025, .060, .095)]; it.part(h, "Grip", "CLEAVER GRIP", base=True)
    h = Hard(); blade(h, [(.0, .016, -.014), (.018, .020, -.014), (.022, .082, -.018), (.20, .088, -.020), (.215, .076, -.018)], .0060); h.rod((-.004, .192, -.0045), (-.004, .192, .0045), .0080, VOID, seg=16, bevel=0); it.part(h, "Blade", "CLEAVER BLADE", [(0, .008, .004), (0, .008, -.004)], hot=True, smooth=20); it.d.update(grip=[0, -.060, 0], edgeAt=[.085, .11, 0]); it.done()
def TwinFang():
    it = Item("TwinFang", "FANG SWORD", kind="blade", mass=1.3, damage=62, edge=True, colors=["Black", "Red"]); hilt(it, .17, .028, .095, CLOTH if False else LEATHER, "FANG GRIP"); h = Hard(); double(h, [(0, .021), (.05, .018), (.28, .022), (.46, .025), (.55, .018), (.640, .0008)], .0080); h.box((0, .23, 0), (.007, .38, .0088), PAINT2, .001); [prism(h, [(s * .018, .06), (s * .048, .115), (s * .020, .105)], -.0028, .0028, STEEL) for s in (1, -1)]; it.part(h, "Blade", "FANG BLADE", [(.012, .010, .004), (-.012, .010, .004)], hot=True, smooth=20); it.d.update(grip=[0, -.075, 0], edgeAt=[.023, .34, 0], tip=[0, .640, 0]); it.done()
def Mace():
    it = Item("Mace", "FLANGED MACE", kind="club", mass=3.0, damage=58, colors=["Gold", "Black"]); h = Hard(); h.rod((0, -.30, 0), (0, .30, 0), .0130, DARK, seg=16); h.tube([(.0145 * math.cos(t), -.29 + .19 * t / 70, .0145 * math.sin(t)) for t in np.linspace(0, 70, 190)], .0026, LEATHER, seg=4); h.rod((0, -.325, 0), (0, -.300, 0), .020, PAINT, seg=18); ring(h, .012, .021, -.088, .010, PAINT, "y", 20, .002); it.part(h, "Handle", "MACE HANDLE", base=True)
    h = Hard(); h.rod((0, .285, 0), (0, .430, 0), .026, STEEL, seg=20); h.rod((0, .430, 0), (0, .475, 0), .016, PAINT, r2=.002, seg=14)
    for k in range(7): a = k * 2 * math.pi / 7; c, s = math.cos(a), math.sin(a); o = [(.020, .292), (.046, .322), (.064, .358), (.046, .400), (.020, .424)]; n = len(o); V = [(r * c - t * s, y, r * s + t * c) for t in (-.0045, .0045) for r, y in o]; h.put(V, [list(range(n))[::-1], list(range(n, 2 * n))] + [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)], STEEL)
    it.part(h, "Head", "FLANGED HEAD", [(.014, .282, 0), (-.014, .282, 0)], hot=True, smooth=25); it.d.update(grip=[0, -.19, 0]); it.done()
def Sledge():
    it = Item("Sledge", "SLEDGEHAMMER", kind="club", mass=5.0, damage=72, colors=["Red", "Brown"]); h = Hard(); h.lathe([(0, -.42), (.021, -.418), (.022, -.40), (.0165, -.36), (.0150, -.10), (.0160, .15), (.0175, .36), (0, .362)], PAINT2, 20); [ring(h, .0155, .0195, -.34 + k * .022, .012, RUBBER, "y", 18, .001) for k in range(6)]; it.part(h, "Handle", "LONG HANDLE", base=True, smooth=50)
    h = Hard(); h.box((0, .340, 0), (.110, .062, .062), PAINT, .010); [h.rod((s * .054, .340, 0), (s * .092, .340, 0), .0330, STEEL, seg=8, bevel=.004) for s in (1, -1)]; h.rod((0, .370, 0), (0, .376, 0), .018, WOOD, seg=14); it.part(h, "Head", "SLEDGE HEAD", [(0, .306, .030), (0, .306, -.030)], hot=True); it.d.update(grip=[0, -.22, 0]); it.done()
def Crowbar():
    it = Item("Crowbar", "CROWBAR", kind="club", mass=1.8, damage=38, colors=["Red", "Silver"]); h = Hard(); h.rod((0, -.30, 0), (0, .24, 0), .0110, PAINT, seg=6, bevel=.002); it.part(h, "Handle", "STEEL BAR", base=True)
    h = Hard(); h.tube([(0, .235, 0), (0, .290, 0), (.010, .328, 0), (.040, .350, 0), (.072, .342, 0), (.092, .312, 0)], [.0112, .0112, .0112, .0105, .0095, .0050], PAINT, seg=8); prism(h, [(.078, .330), (.098, .322), (.108, .286), (.098, .286)], -.011, .011, PAINT2); it.part(h, "Head", "HOOK END", [(.011, .240, 0), (-.011, .240, 0)], hot=True); h = Hard(); prism(h, [(-.010, -.295), (.010, -.295), (.022, -.365), (.014, -.368), (-.004, -.330)], -.012, .012, PAINT2); it.part(h, "Pry", "PRY END", [(.011, -.298, 0)], hot=True); it.d.update(grip=[0, -.17, 0]); it.done()
def Pickaxe():
    it = Item("Pickaxe", "PICKAXE", kind="club", mass=3.6, damage=66, spikes=True, colors=["Silver", "Brown"]); h = Hard(); h.lathe([(0, -.40), (.020, -.398), (.021, -.38), (.0155, -.34), (.0145, -.05), (.0165, .25), (.0200, .36), (0, .362)], PAINT2, 18); it.part(h, "Handle", "PICK HANDLE", base=True, smooth=50)
    h = Hard(); h.box((0, .330, 0), (.060, .046, .046), PAINT, .008); xs = np.linspace(.025, .235, 12)
    for s in (1, -1): h.tube([(s * x, .335 - 1.05 * (x - .025) ** 2, 0) for x in xs], [.0165 - .0155 * ((x - .025) / .21) ** 1.3 for x in xs], STEEL, seg=8)
    it.part(h, "Head", "PICK HEAD", [(0, .304, .020), (0, .304, -.020)], hot=True); it.d.update(grip=[0, -.20, 0]); it.done()
def Wrench():
    it = Item("Wrench", "BIG WRENCH", kind="club", mass=2.2, damage=42, colors=["Red", "Silver"]); h = Hard(); prism(h, [(-.014, -.24), (.014, -.24), (.011, .16), (-.011, .16)], -.0085, .0085, PAINT); h.rod((0, -.245, -.0090), (0, -.245, .0090), .020, PAINT, seg=20); h.rod((0, -.245, -.0093), (0, -.245, .0093), .0095, VOID, seg=16, bevel=0); it.part(h, "Handle", "WRENCH HANDLE", base=True, bevel=.003)
    h = Hard(); prism(h, [(-.018, .145), (.014, .145), (.030, .175), (.034, .205), (.010, .212), (-.012, .232), (-.010, .290), (.030, .300), (.030, .318), (-.030, .322), (-.044, .290), (-.040, .190)], -.0120, .0120, PAINT2); it.part(h, "Head", "FIXED JAW", [(0, .150, .010), (0, .150, -.010)], hot=True, bevel=.003); h = Hard(); prism(h, [(.000, .214), (.034, .207), (.036, .228), (.002, .234)], -.0105, .0105, STEEL); h.rod((-.022, .200, 0), (-.022, .232, 0), .0125, STEEL, seg=16); it.part(h, "Jaw", "MOVING JAW", gadget=True, bevel=.002) if False else it.part(h, "Jaw", "MOVING JAW", gadget=True); it.d.update(grip=[0, -.14, 0]); it.done()
def Halberd():
    it = Item("Halberd", "GUARD HALBERD", kind="axe", mass=3.4, damage=76, edge=True, colors=["Blue", "Gold"]); h = Hard(); h.rod((0, -.62, 0), (0, .46, 0), .0135, WOOD, seg=14); [ring(h, .013, .0168, y, .020, PAINT2, "y", 16, .001) for y in (-.60, -.24, .06, .40)]; h.tube([(.0150 * math.cos(t), -.20 + .24 * t / 60, .0150 * math.sin(t)) for t in np.linspace(0, 60, 170)], .0024, LEATHER, seg=4); it.part(h, "Handle", "LONG POLE", base=True)
    h = Hard(); o = [(.016, .470), (.060, .440), (.122, .425), (.146, .480), (.150, .535), (.140, .590), (.118, .632), (.070, .600), (.016, .570)]; n = len(o); V = [(x, y, z * (.0005 if x > .115 else .0055)) for z in (-1, 1) for x, y in o]; h.put(V, [list(range(n))[::-1], list(range(n, 2 * n))] + [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)], STEEL); prism(h, [(-.014, .490), (-.050, .505), (-.108, .470), (-.060, .545), (-.014, .555)], -.0045, .0045, STEEL); h.rod((0, .445, 0), (0, .590, 0), .0180, PAINT, seg=16); it.part(h, "Blade", "AXE HEAD", [(.014, .450, .012), (-.014, .450, .012)], hot=True, smooth=20)
    h = Hard(); double(h, [(.585, .012), (.630, .020), (.720, .012), (.800, .0008)], .0095); it.part(h, "Point", "TOP SPIKE", [(0, .592, .010)], hot=True, smooth=20); it.d.update(grip=[0, -.12, 0], edgeAt=[.145, .53, 0], tip=[0, .80, 0], muzzle=[0, .80, 0]); it.done()

ALL3 = [PocketPistol, LongSlide, TargetPistol, Derringer, SnubRevolver, RayPistol, Broomhandle, TacPistol, BattleRifle, ScoutRifle, NightSMG, PumpShorty, NailGun, RailGun, Dagger, Machete, Cleaver, TwinFang, Mace, Sledge, Crowbar, Pickaxe, Wrench, Halberd]
items.COL["White"] = (.8, .8, .8)
if __name__ == "__main__":
    want = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []; bad = []
    for f in ALL3:
        if want and f.__name__ not in want: continue
        try:
            reset(); items.gunmode(f.__name__, globals()); f(); it = json.load(open(os.path.join(INFO, f.__name__ + ".json"))); print("MADE", f.__name__, len(it["parts"]), sum(len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH"))
            if not os.environ.get("IRON_NOPIC"):
                if it["kind"] == "suit": bpy.data.objects["Frame"].hide_render = True
                shot(f.__name__, it["kind"], it["colors"])
        except Exception: traceback.print_exc(); bad.append(f.__name__)
    print("BROKEN", bad)
