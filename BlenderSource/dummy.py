"""The practice dummy: a gorilla with no legs. blender -b --python dummy.py -- <group>   (groups: skin flesh segs1 segs2 bones organs)
Each group is saved on its own, so they can run side by side. dummy_join.py puts them together."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ironlib import *

CACHE = os.path.join(HERE, "cache"); os.makedirs(CACHE, exist_ok=True)
N = lambda v: A(*v) / np.linalg.norm(v)

# The chest, belly and head are planned in a handy space of their own, then stretched to the gorilla's size.
TS, HS = A(1.25, .93, 1.35), A(1.25, 1.2, 1.25)
def toT(p): p = np.asarray(p, float); return np.stack([p[..., 0] * TS[0], .40 + (p[..., 1] - .905) * TS[1], p[..., 2] * TS[2]], -1)
def unT(p): return np.stack([p[..., 0] / TS[0], .905 + (p[..., 1] - .40) / TS[1], p[..., 2] / TS[2]], -1)
def snout(p): return .022 * np.clip((1.685 - p[..., 1]) / .03, 0, 1) * np.clip(p[..., 2] / .05, 0, 1)
def toH(p): p = np.asarray(p, float); return np.stack([p[..., 0] * HS[0], 1.04 + (p[..., 1] - 1.60) * HS[1], p[..., 2] * HS[2] + .02 + snout(p)], -1)
def unH(p): return np.stack([p[..., 0] / HS[0], 1.60 + (p[..., 1] - 1.04) / HS[1], (p[..., 2] - .02) / HS[2]], -1)
def stretch(ob, f):
    """Moves a finished object from planning space into the gorilla."""
    me = ob.data; n = len(me.vertices); co = np.empty(n * 3); me.vertices.foreach_get("co", co); w = co.reshape(-1, 3) + np.array(ob.location)
    u = lambda b: np.stack([-b[..., 0], b[..., 2], -b[..., 1]], -1)
    piv = conv(f(u(np.array(ob.location)[None]))[0]); me.vertices.foreach_set("co", (conv(f(u(w))) - piv).ravel()); ob.location = piv; me.update()

# joints, right side (x > 0)
SH, EL, WR = A(.238, .885, -.005), A(.350, .52, -.05), A(.345, .125, -.01)
HP = A(.092, .925, 0); HK = 1.32
DN = N((.10, -.22, .97)); FW = N(np.cross(DN, A(0, 1, 0))); OUTW = np.cross(FW, DN)     # along the hand, towards the thumb, back of the hand
if FW[0] > 0: FW = -FW
if OUTW[1] < 0: OUTW = -OUTW
EYE = A(.0325, 1.7075, .0720); EYER = .0168
FING = [(o * HK, b * HK, l * HK) for o, b, l in [(.028, .088, .070), (.010, .092, .078), (-.009, .089, .073), (-.027, .082, .058)]]   # offset, base, length

FUR, SKIN, FAT, MEAT, DARK = (.060, .034, .020), (.40, .28, .215), (.72, .50, .20), (.33, .022, .018), (.12, .006, .006)
BONE, CART, CLOTH = (.72, .62, .44), (.62, .66, .62), (.035, .04, .05)

def lin(P, *pr):
    d = None
    for x in pr: d = x if d is None else np.minimum(d, x)
    return d
def smin(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b * (1 - h) + a * h - k * h * (1 - h)
def smax(a, b, k): return -smin(-a, -b, k)

def torsoH(Q):
    d = ell(Q, (0, 1.32, 0), (.163, .17, .108))
    for e, k in [(ell(Q, (.075, 1.365, .058), (.082, .06, .047)), .03), (ell(Q, (.16, 1.435, -.005), (.06, .055, .055)), .04),
                 (cap(Q, (.03, 1.53, -.02), (.15, 1.455, -.018), .034, .03), .04), (ell(Q, (.08, 1.36, -.065), (.075, .1, .045)), .04),
                 (ell(Q, (0, 1.12, .004), (.132, .17, .092)), .05), (ell(Q, (0, .975, 0), (.152, .105, .1)), .05),
                 (ell(Q, (.07, .925, -.05), (.083, .085, .072)), .03)]: d = smin(d, e, k)
    return d
def torso(Q):
    d = torsoH(unT(Q)) * 1.08
    d = smin(d, ell(Q, (0, .48, .005), (.170, .15, .14)), .05); d = smin(d, ell(Q, (.085, .80, .070), (.10, .085, .068)), .06)
    d = smin(d, ell(Q, (.12, .88, -.05), (.12, .085, .09)), .05); return smin(d, cap(Q, (0, .90, -.02), (0, 1.02, .01), .105, .088), .05)
def head(G):
    Q = unH(G); d = ell(Q, (0, 1.728, -.010), (.081, .088, .098)); d = smin(d, ell(Q, (0, 1.80, -.022), (.036, .026, .06)), .035)
    d = smin(d, ell(Q, (0, 1.655, .014), (.070, .070, .076)), .03); d = smin(d, ell(Q, (0, 1.645, .076), (.050, .044, .043)), .022)
    d = smin(d, cap(Q, (0, 1.737, .086), (.044, 1.734, .066), .0125), .016); d = smin(d, ell(Q, (.050, 1.682, .050), (.022, .018, .024)), .02)
    d = smin(d, ell(Q, (0, 1.684, .105), (.021, .0125, .015)), .008); d = smin(d, ell(Q, (.0115, 1.681, .112), (.011, .0085, .010)), .005)
    d = smax(d, -ell(Q, (.0105, 1.680, .124), (.0055, .0045, .009)), .003)
    d = smin(d, sphere(Q, EYE, EYER + .0034), .006); d = smax(d, -ell(Q, EYE + A(0, 0, .020), (.0158, .0118, .020)), .002)
    d = smax(d, -path(Q, [(0, 1.637, .1185), (.018, 1.637, .1145), (.032, 1.639, .102), (.042, 1.645, .088)], [.0030, .0030, .0028, .0014]), .005)
    ear = smax(ell(Q, (.088, 1.703, -.006), (.011, .027, .021), (0, 25, 0)), -ell(Q, (.099, 1.705, .001), (.0095, .018, .013)), .004)
    d = smin(d, ear, .008); return smax(d, -(sphere(Q, EYE, EYER + .0004)), .0008) * 1.2
def hand(Q):
    q = Q - (WR + DN * .05 * HK); L = np.stack([q @ OUTW, q @ DN, q @ FW], -1)
    d = box(L, (0, 0, 0), A(.014, .043, .038) * HK, .016)
    for o, b, l in FING:
        a = WR + DN * b + FW * o; m = a + DN * l * .5 + OUTW * .005; e = a + DN * l - OUTW * .004
        d = smin(d, path(Q, [a, m, e], [.0135, .0125, .0108]), .008)
    t0, t1, t2 = thumb(); return smin(d, path(Q, [t0, t1, t2], [.019, .0155, .0125]), .012)
def thumb(): return [WR + (DN * a + FW * b) * HK for a, b in ((.020, .022), (.055, .050), (.088, .060))]
def arm(Q):
    d = cap(Q, SH, EL, .078, .056); d = smin(d, ell(Q, SH + A(.016, -.03, 0), (.078, .098, .085)), .03)
    d = smin(d, ell(Q, (SH + EL) / 2 + A(0, 0, .028), (.054, .12, .052), (0, 0, 17)), .03); d = smin(d, cap(Q, EL, WR, .057, .037), .03)
    d = smin(d, ell(Q, EL * .72 + WR * .28, (.063, .12, .060)), .035); return smin(d, hand(Q), .025)
def body(P):
    Q = mirror(P); d = smin(torso(Q), head(Q), .035); return smin(d, arm(Q), .028)

def arm_side(Q): return .205 + .05 * np.clip(.85 - Q[..., 1], 0, .3) - Q[..., 0]     # below 0 in the arm
def bare(P):
    """Below 0 where there is no fur: face, chest, hands."""
    Q = mirror(P); H = unH(Q); n = .010 * wave(P, 70, 23) + .006 * wave(P, 210, 24)
    f = lin(Q, ell(H, (0, 1.668, .098), (.060, .050, .062)), ell(H, (.031, 1.712, .09), (.030, .027, .04)), ell(H, (.095, 1.704, .004), (.013, .021, .018)) + .004)
    c = ell(Q, (0, .735, .17), (.098, .150, .11)) + n; h = hand(Q) - .012 + n * .7 + np.maximum(0, .030 - (Q - WR) @ DN) * .8
    return lin(Q, f + n * .35, c, h)
def clothed(P):
    b = np.clip(bare(P) / .010, 0, 1); tuft = np.sin(wave(P * A(1, .35, 1), 95, 25) * 3.0)
    return body(P) - b * (.005 + .0022 * tuft)

def skincol(S, P):
    Q = mirror(P); H = unH(Q); n = wave(P, 60, 3)[..., None]; k = wave(P * A(1, .22, 1), 420, 4)[..., None]
    fur = A(*FUR) * (1 + .30 * n + .45 * k) * (1 + .35 * np.clip((Q[..., 1:2] - .75) / .5, 0, 1)); b = bare(P)
    sk = A(*SKIN) * (1 + .07 * n + .05 * wave(P, 400, 5)[..., None]); w = np.clip(.5 - b / .005, 0, 1)[..., None]; S.c[..., :3] = np.clip(fur * (1 - w) + sk * w, 0, 1)
    S.paint(np.maximum(ell(H, (0, 1.684, .115), (.020, .012, .014)), b), (.17, .105, .085), .008); S.paint(ell(H, (.0105, 1.680, .122), (.0058, .0048, .009)), (.02, .01, .01), .002)
    S.paint(path(H, [(0, 1.637, .1175), (.018, 1.637, .1135), (.032, 1.639, .101), (.042, 1.645, .087)], [.0036, .0036, .0034, .0018]), (.10, .03, .03), .002)
    S.paint(np.abs(sphere(H, EYE, EYER + .002)) - .003 + np.maximum(0, EYE[2] + .006 - H[..., 2]), (.12, .07, .055), .003)
    for o, bb, l in FING: S.paint(sphere(Q, WR + DN * (bb + l) + FW * o + OUTW * .008, .009), (.16, .11, .09), .003)
def skin(P):
    S = Sculpt(P); S.d = clothed(P); skincol(S, P); S.c[..., 3] = .5 + .5 * np.clip(bare(P) / .008, 0, 1); return S.res()

def fibres(P):
    """Muscle strands that follow each part of the body."""
    Q = mirror(P); ar = arm_side(Q) < 0
    u = np.where(ar, Q @ N((.9, .35, 0)), Q[..., 0]); w = Q[..., 2]
    chest = np.clip((Q[..., 1] - .72) / .05, 0, 1) * np.clip((.90 - Q[..., 1]) / .03, 0, 1) * (~ar)
    a = np.sin(u * 620 + w * 500 + wave(P, 25, 9) * 1.1); b = np.sin(Q[..., 1] * 640 + Q[..., 0] * 260 + wave(P, 25, 8) * 1.1)
    return a * (1 - chest) + b * chest
def fleshcol(P, d, depth0=.0):
    f = fibres(P)[..., None]; n = wave(P, 50, 5)[..., None]
    return A(*MEAT) * (1 + .5 * f + .3 * n) + A(.16, .09, .06) * np.clip(n - .55, 0, 1) * 1.5
CHEEK = [((.056, 1.690, .046), (.055, 1.628, .022), .017), ((.056, 1.694, .066), (.044, 1.648, .088), .0068), ((.050, 1.700, .080), (.036, 1.655, .099), .0052), ((.009, 1.718, .090), (.021, 1.674, .099), .0078), ((.020, 1.690, .096), (.013, 1.660, .108), .0055)]     # the last two run beside the nose
def flesh(P):
    Q = mirror(P); S = Sculpt(P); d = body(P); S.d = d + .0085 - .0011 * fibres(P) - .001 * wave(P, 90, 2)
    S.c[..., :3] = np.clip(fleshcol(P, d), 0, 1); H = unH(Q); S.d = S.d - .0045 * np.clip(1 - ell(H, (0, 1.684, .100), (.022, .018, .018)) / .012, 0, 1)
    for a, b, rr in CHEEK:
        a, b = A(*a), A(*b); along = N(b - a); side = N(np.cross(along, A(1, .2, .3))); k = np.clip(-cap(H, a, b, rr) / .004 + .5, 0, 1); st = np.sin((H @ side) * 1500 + wave(P, 30, 77) * .8)
        S.d = S.d - k * (.0030 + .0011 * st); col = A(.50, .055, .045) * (1 + .42 * st[..., None]); S.c[..., :3] = S.c[..., :3] * (1 - k[..., None]) + np.clip(col, 0, 1) * k[..., None]
        for e in (a, b): S.paint(sphere(H, e, rr * .75), (.62, .48, .40), .006)     # pale ends where it holds on to bone
    S.paint(ell(H, (0, 1.692, .104), (.0065, .019, .016)), (.70, .62, .55), .004)        # the gristle of the nose
    for a, b, r in [((.03, .90, .13), (.14, .80, .15), .005), ((0, .78, .17), (0, .45, .16), .007), (WR + A(0, .06, 0), WR, .03), (EL + A(0, .06, -.045), EL + A(0, 0, -.05), .016)]:
        S.paint(cap(Q, a, b, r), (.55, .42, .34), .012)   # tendons
    return S.res()

# ---------- the pieces he comes apart into: skin outside, then fat, then meat ----------
def rag(P, amt, f=70, s=11): return amt * (wave(P, f, s) + .45 * wave(P, f * 3.1, s + 1))
def planes(P, Q):
    y = Q[..., 1]; r = rag(Q, .006); H = unH(Q)
    mid = P[..., 0] + .010 * wave(P * A(0, 1, 1), 34, 23) + .004 * wave(P * A(0, 1, 1), 110, 24)      # a ragged line down the middle
    return dict(right=mid, left=-mid, neck=y - 1.005 + .25 * Q[..., 2] + r, waist=y - .575 + rag(P, .018, 40, 21), arm=-arm_side(Q) + r, elbow=(Q - EL) @ N(WR - SH) + r, wrist=(Q - WR) @ N(DN + A(0, -.8, 0)) + .01 + r,
        scalp=H[..., 1] - 1.752 - .22 * H[..., 2] + rag(P, .006, 60, 27))
SEG = {  # name: (planes that must be > 0), (planes that must be < 0), box
    "Head": (["neck"], [], (-.16, .93, -.16), (.16, 1.34, .20)), "HeadOpen": (["neck"], ["scalp"], (-.16, .93, -.16), (.16, 1.34, .20)),
    "Chest": (["waist"], ["neck", "arm"], (-.30, .50, -.22), (.30, 1.10, .22)), "Pelvis": ([], ["waist", "arm"], (-.25, .28, -.20), (.25, .66, .20)),
    "Half_R": (["right"], ["arm"], (-.05, .28, -.22), (.32, 1.34, .22)), "Half_L": (["left"], ["arm"], (-.32, .28, -.22), (.05, 1.34, .22)),
    "UpperArm": (["arm"], ["elbow"], (.17, .44, -.15), (.46, 1.02, .13)), "Forearm": (["arm", "elbow"], ["wrist"], (.22, .06, -.15), (.47, .62, .10)),
    "Hand": (["arm", "wrist"], [], (.19, -.03, -.08), (.47, .19, .29))}
def segment(name):
    pos, neg, lo, hi = SEG[name]
    def fn(P):
        Q = mirror(P); S = Sculpt(P); d = clothed(P); pl = planes(P, Q); S.d = d; skincol(S, P)
        cut = None
        for p in pos: cut = -pl[p] if cut is None else smax(cut, -pl[p], .004)
        for p in neg: cut = pl[p] if cut is None else smax(cut, pl[p], .004)
        m = np.clip(fleshcol(P, d), 0, 1); b = body(P); S.c[..., :3] = np.where((b < -.0045)[..., None], A(*FAT) * (1 + .25 * wave(P, 260, 6)[..., None]), S.c[..., :3])
        w = np.clip((-b - .0085 + .002 * wave(P, 120, 7)) / .002, 0, 1)[..., None]; S.c[..., :3] = S.c[..., :3] * (1 - w) + m * w; fur = np.where(b < -.003, 0, .5 + .5 * np.clip(bare(P) / .008, 0, 1))
        # the torn edge bleeds onto the skin
        bl = 0 * np.clip((cut + .018 + .016 * wave(P, 85, 14)) / .006, 0, 1)[..., None] * np.clip((b + .006) / .003, 0, 1)[..., None]
        S.c[..., :3] = S.c[..., :3] * (1 - .9 * bl) + A(*DARK) * 1.6 * .9 * bl
        S.d = np.maximum(d, cut)
        if name in ("Chest", "Pelvis", "Half_R", "Half_L"):
            inner = smax(torsoH(unT(Q)) * 1.05 + .024 + .002 * wave(P, 80, 15), np.maximum(Q[..., 1] - .912, .405 - Q[..., 1]), .03)
            k = np.clip(.5 - (inner - .002) / .004, 0, 1)[..., None]; S.c[..., :3] = S.c[..., :3] * (1 - k) + A(.24, .018, .016) * (1 + .4 * wave(P, 60, 16)[..., None]) * k
            S.d = smax(S.d, -inner, .004)
            if name[:4] == "Half": S.d = smax(S.d, -np.minimum(ell(unH(Q), (0, 1.728, -.012), (.068, .0785, .0835)) * 1.2, bone_core(Q) - .0015), .003)
        elif name == 'HeadOpen':    # room for the skull
            S.d = smax(S.d, -ell(unH(Q), (0, 1.728, -.012), (.068, .0785, .0835)) * 1.2, .003)
        else:                       # a hole for the bone
            S.d = smax(S.d, -(bone_core(Q) - .0015), .002)
        # stringy bits along the tear
        S.c = np.clip(S.c, 0, 1); S.c[..., 3] = fur; return S.res()
    return fn, lo, hi
def bone_core(Q): return lin(Q, cap(Q, SH, EL, .0165), cap(Q, EL + A(.009, 0, .010), WR + A(.008, 0, .008), .0095), cap(Q, EL - A(.011, 0, .008), WR - A(.008, 0, .008), .0095), cap(Q, (0, .88, -.04), (0, 1.07, -.01), .024))

# ---------- bones ----------
def fit(pts, depth):
    """Moves points inwards until they sit that deep under the skin."""
    P = np.array(pts, float); e = .002
    for _ in range(12):
        d = torsoH(mirror(P)) + depth; g = np.stack([torsoH(mirror(P + e * A(*[i == j for j in range(3)]))) - torsoH(mirror(P - e * A(*[i == j for j in range(3)]))) for i in range(3)], -1) / (2 * e)
        P = P - g / np.maximum(np.linalg.norm(g, axis=-1, keepdims=True), 1e-6) * np.maximum(d, 0)[:, None]
    return P
def bonecol(S, P, seed=0):
    n = wave(P, 55, 30 + seed)[..., None]; f = wave(P, 300, 31)[..., None]
    S.c[..., :3] = S.c[..., :3] * (1 + .10 * n + .07 * f); w = np.clip(n - .35, 0, 1) * .8; S.c[..., :3] = np.clip(S.c[..., :3] * (1 - w) + A(.30, .05, .03) * w, 0, 1)
def bone(name, fn, lo, hi, step=.003, ratio=.15, sides=(1,), **kw):
    for s in sides:
        def g(P):
            S = Sculpt(P); fn(P * A(s, 1, 1), S); bonecol(S, P); return S.res()
        l, h = A(*lo), A(*hi)
        if s < 0: l[0], h[0] = -h[0], -l[0]
        sculpt("Bone_" + name + ("" if len(sides) == 1 else "_R" if s > 0 else "_L"), g, l, h, step, "Bone", ratio, ao=.012, **kw)
def longbone(a, b, r, ka, kb, bow=(0, 0, 0)):
    a, b = A(*a), A(*b); m = (a + b) / 2 + A(*bow)
    def f(P, S):
        S.add(path(P, [a, m, b], [r * 1.15, r, r * 1.1]), BONE, .001)
        for c, q in [(a, ka), (b, kb)]:
            for o, k in q: S.add(sphere(P, c + A(*o), k), (.70, .64, .52), .014)
    return f
SPINE = []
def spine_pts():
    ys = []; y = 1.60
    for h in [.0175] * 7 + [.0255] * 12 + [.0345] * 5: y -= h / 2; ys.append((y, h)); y -= h / 2
    out = []
    for i, (y, h) in enumerate(ys):
        z = np.interp(y, [.98, 1.05, 1.13, 1.25, 1.38, 1.47, 1.54, 1.62], [-.045, -.028, -.030, -.055, -.064, -.045, -.026, -.022]); out.append((y, h, z))
    return out
def g_bones():
    sp = spine_pts()
    def vertebra(y, h, z, r):
        def f(P, S):
            q = P - A(0, y, z); rr = np.hypot(q[..., 0], q[..., 2] * 1.15)
            S.add(np.maximum(rr - r + .0016 * np.cos(np.clip(q[..., 1] / h * 6, -3, 3)), np.abs(q[..., 1]) - h * .38), BONE, .002)
            S.add(cap(P, (0, y, z - r), (0, y - h * .45, z - r - .024), .0045, .0055), BONE, .006)
            M = mirror(P); S.add(cap(M, (r * .5, y, z - r * .8), (r + (.008 if h < .02 else .015), y + h * .1, z - r - .006), .0042, .005), BONE, .006)
            S.add(cap(M, (r * .55, y - h * .5, z - r), (r * .55, y + h * .5, z - r), .0042), BONE, .004)
        return f
    for i, (y, h, z) in enumerate(sp):
        r = .0125 if i < 7 else .0125 + .0005 * (i - 7) if i < 19 else .0195
        part = "Neck" if i < 7 else "Chest" if y > 1.085 else "Pelvis"
        bone(f"Vertebra{i + 1:02d}_{part}", vertebra(y, h, z, r), (-.05, y - h - .012, z - .062), (.05, y + h, z + .03), .0026, .14)
    H = Hard()
    for i in range(len(sp) - 1):
        y = sp[i][0] - sp[i][1] / 2; z = sp[i][2]; r = (.011 if i < 7 else .0135 if i < 19 else .0175)
        H = Hard(); H.rod((0, y - .0035, z), (0, y + .0035, z), r, "Bone", color=CART, seg=12); H.build(f"Bone_Disc{i + 1:02d}_" + ("Neck" if i < 7 else "Chest" if y > 1.085 else "Pelvis"))
    # ribs
    W = [.050, .080, .100, .114, .124, .130, .134, .134, .130, .123, .112, .098]
    fronts = {}
    for i in range(12):
        y, h, z = sp[7 + i]; w = W[i]; end = 158 if i < 7 else 140 - 6 * (i - 7) if i < 10 else 95 - 18 * (i - 10)
        drop = .028 + .0052 * min(i, 9); pts = []
        for t in np.linspace(8, end, 16):
            a = math.radians(t); pts.append((w * math.sin(a) ** .8, y + .004 - drop * (1 - math.cos(a)) / 2, z + (.085 + z * -1 + .0) * (1 - math.cos(a)) / 2 + .0 - .012 * math.sin(a)))
        pts = fit(pts, .0195); fronts[i] = pts[-1]
        for s in (1, -1):
            H = Hard(); H.tube([p * A(s, 1, 1) for p in pts], [.0052 + .0012 * math.sin(k / 15 * 3.1) for k in range(16)], "Bone", seg=8, color=BONE, flat=.62)
            if i < 10:
                if i < 7: e = A(.014, 1.405 - .0165 * i, .0)
                else: e = fronts[i - 1] + A(.004, -.006, 0)
                e[2] = fronts[i][2] + .01 if i < 7 else e[2]
                mid = (fronts[i] + e) / 2 + A(0, -.006 if i > 3 else 0, .004); c = fit([fronts[i], mid, e], .017)
                H.tube([p * A(s, 1, 1) for p in c], .0052, "Bone", seg=8, color=CART, flat=.7)
            H.build(f"Bone_Rib{i + 1:02d}_" + ("R" if s > 0 else "L"), smooth=80)
    zt, zf, zb = [fit([(0, y, .2)], .021)[0][2] for y in (1.43, 1.39, 1.30)]; zf = min(zf, .078)
    def sternum(P, S):
        S.add(path(P * A(.55, 1, 1), [(0, 1.422, zt - .004), (0, 1.39, zf)], [.0115, .010]), BONE, .004)
        S.add(path(P * A(.62, 1, 1), [(0, 1.39, zf), (0, 1.30, zb)], [.0085, .0095]), BONE, .006); S.add(cap(P, (0, 1.295, zb), (0, 1.268, zb - .002), .006, .003), CART, .006)
    bone("Sternum", sternum, (-.04, 1.25, zf - .04), (.04, 1.45, max(zf, zb) + .02))
    two = (1, -1)
    cl = fit([(.014, 1.430, zt - .004), (.045, 1.440, .05), (.08, 1.452, .035), (.12, 1.462, .012), (.160, 1.463, -.012)], .0155)
    bone("Clavicle", lambda P, S: S.add(path(P, cl, [.0078, .006, .0055, .006, .007]), BONE, .004), (0, 1.41, -.03), (.185, 1.49, zf + .02), sides=two)
    def scap(P, S):
        a, b, c = A(.155, 1.44, -.032), A(.062, 1.435, -.082), A(.082, 1.305, -.088)
        n = N(np.cross(b - a, c - a)); q = P - (a + b + c) / 3; h = np.abs(q @ n - .004 * np.cos(q[..., 1] * 30)) - .0026
        e = np.maximum.reduce([(P - p) @ (np.cross(N(r - p), n) * (1 if np.cross(N(r - p), n) @ ((a + b + c) / 3 - p) < 0 else -1)) for p, r in [(a, b), (b, c), (c, a)]])
        S.add(smax(h, e - .006, .004), BONE, .002); S.add(path(P, [b + A(.008, -.022, -.004), (.12, 1.447, -.066), (.172, 1.468, -.030)], [.004, .006, .0075]), BONE, .008)
        S.add(ell(P, (.160, 1.432, -.02), (.010, .018, .013)), BONE, .01); S.add(path(P, [(.15, 1.45, -.02), (.138, 1.45, .018)], [.006, .005]), BONE, .008)
    bone("Scapula", scap, (.04, 1.28, -.12), (.2, 1.5, .04), sides=two)
    bone("Humerus", longbone(SH + A(-.006, 0, 0), EL, .0145, [((0, 0, 0), .030), ((.018, -.016, .006), .018)], [((.017, .004, 0), .018), ((-.018, .004, 0), .0185)]), (.18, .47, -.10), (.40, .94, .05), sides=two)
    bone("Radius", longbone(EL + A(.014, -.022, .012), WR + A(.008, .014, .006), .0086, [((0, 0, 0), .0135)], [((0, 0, 0), .0135)], (.010, 0, .006)), (.31, .09, -.09), (.41, .53, .04), sides=two)
    bone("Ulna", longbone(EL + A(-.011, -.010, -.016), WR + A(-.008, .016, -.008), .0084, [((0, .013, -.008), .0150), ((0, -.008, .006), .0125)], [((0, 0, 0), .0105)], (-.005, 0, -.008)), (.28, .09, -.11), (.39, .57, .03), sides=two)
    def handbones(P, S):
        for u, v in [(a, b) for b in (.008, .020) for a in (-.016, -.005, .006, .017)]: S.add(sphere(P, WR + (DN * v + FW * u) * HK, .0083), BONE, .0005)
        for o, bb, l in FING:
            a = WR + DN * .03 * HK + FW * o * .72; b = WR + DN * (bb - .002) + FW * o; S.add(path(P, [a, (a + b) / 2, b], [.0068, .0046, .0068]), BONE, .0005); m = b + DN * l * .5 + OUTW * .005; e = b + DN * l * .97 - OUTW * .003
            k1 = b + (m - b) * .9; k2 = m + (e - m) * .5
            for p, q in [(b + DN * .005, k1 - DN * .002), (k1 + DN * .004, k2 - DN * .001), (k2 + DN * .004, e - DN * .004)]: S.add(path(P, [p, (p + q) / 2, q], [.006, .0041, .0052]), BONE, .0005)
        t0, t1, t2 = thumb(); m = (t1 + t2) / 2
        for p, q in [(t0, t1 - (t1 - t0) * .06), (t1, m - DN * .001), (m + DN * .004, t2 - DN * .004)]: S.add(path(P, [p, (p + q) / 2, q], [.0073, .0048, .006]), BONE, .0005)
    bone("Hand", handbones, (.20, -.01, -.06), (.47, .17, .27), .0024, .14, sides=two)
    # hips
    def hip(P, S):
        M = mirror(P)
        w = ell(M, (.078, 1.005, -.012), (.056, .066, .058), (0, 0, -18)); inn = ell(M, (.060, 1.022, .006), (.054, .07, .055), (0, 0, -18))
        S.add(smax(smax(w, -inn, .004), M[..., 1] - 1.055 - .1 * (M[..., 2] * 0), .006), BONE, .002)
        S.add(sphere(M, HP + A(-.008, .002, 0), .029), BONE, .012); S.add(path(M, [HP + A(-.02, .01, .015), (.045, .935, .050), (.007, .915, .058)], [.012, .009, .012]), BONE, .01)
        S.add(path(M, [HP + A(-.015, -.01, -.02), (.062, .872, -.032), (.040, .862, 0), (.012, .897, .050)], [.013, .0145, .009, .008]), BONE, .01)
        S.add(path(P, [(0, 1.0, -.045), (0, .955, -.066), (0, .905, -.066), (0, .885, -.052)], [.024, .019, .010, .005]), BONE, .008); S.add(cap(M, (.01, .985, -.055), (.045, 1.005, -.052), .019, .013), BONE, .01)
        S.cut(sphere(M, HP + A(.004, 0, 0), .0235), CART, .003)
        for y in (.975, .955, .935): S.cut(cap(M, (.013, y, -.12), (.013, y, .0), .0032), None, .003)
        S.add(cap(P, (-.006, .913, .058), (.006, .913, .058), .0095), CART, .002)
    bone("Hips", hip, (-.15, .84, -.1), (.15, 1.08, .085), .0032, .2)
    # skull
    def skull(P, S):
        M = mirror(P)
        S.add(ell(P, (0, 1.728, -.012), (.0665, .076, .084)), BONE); S.add(ell(P, (0, 1.69, .030), (.044, .045, .045)), BONE, .02)
        S.add(path(M, [(.006, 1.730, .078), (.032, 1.734, .070), (.056, 1.724, .044)], [.006, .0062, .006]), BONE, .018)
        S.add(path(M, [(.022, 1.677, .070), (.044, 1.681, .058), (.060, 1.690, .025), (.064, 1.692, -.004)], [.007, .0065, .0038, .0045]), BONE, .008)
        S.add(ell(P, (0, 1.661, .056), (.027, .014, .024)), BONE, .012); S.add(ell(M, (.056, 1.672, -.02), (.010, .018, .012)), BONE, .01)
        S.cut(ell(M, (.0325, 1.7075, .080), (.0195, .0185, .034)), DARK, .005)
        S.cut(smax(ell(M, (.005, 1.677, .086), (.0085, .0155, .022)), M[..., 1] - 1.695, .003), DARK, .004); S.cut(ell(M, (.071, 1.70, .03), (.012, .026, .024)), None, .012)
        S.cut(ell(P, (0, 1.73, -.012), (.0595, .069, .077)), (.30, .06, .04), .002); S.cut(cap(P, (0, 1.6, -.022), (0, 1.69, -.022), .0135), DARK, .004)
    lid = lambda P: P[..., 1] - 1.752 - .22 * P[..., 2] - .0012 * np.sin(np.arctan2(P[..., 0], P[..., 2] + .012) * 46)
    def part(s):
        def f(P, S): skull(P, S); S.c[..., :3] = np.where((np.abs(lid(P)) < .003)[..., None], A(.42, .14, .08), S.c[..., :3]); S.d = smax(S.d, s * lid(P) + .0003, .0006)
        return f
    bone("Skull", part(1), (-.08, 1.62, -.105), (.08, 1.80, .1), .0022, .16); bone("SkullCap", part(-1), (-.08, 1.70, -.105), (.08, 1.815, .1), .0022, .2)
    def jaw(P, S):
        M = mirror(P); S.add(path(M, [(.0, 1.611, .070), (.018, 1.613, .065), (.040, 1.627, .022), (.047, 1.640, .003), (.054, 1.680, -.006)], [.0095, .0092, .008, .0078, .005]), BONE, .004)
        S.add(path(M, [(0, 1.622, .071), (.016, 1.624, .065), (.033, 1.632, .034)], [.0062, .0062, .006]), BONE, .006); S.add(path(M, [(.045, 1.64, .012), (.048, 1.675, .018)], [.006, .0035]), BONE, .008)
    bone("Jaw", jaw, (-.07, 1.59, -.03), (.07, 1.7, .09), .0022, .35)
    for nm, y0, s, n in [("TeethTop", 1.6465, 1, 14), ("TeethBottom", 1.6335, -1, 14)]:
        H = Hard()
        for k in range(n):
            t = (k + .5) / n * 2 - 1; a = t * 1.42; p = A(.0285 * math.sin(a), y0, .038 + .040 * math.cos(a) ** .8 - (.0 if s > 0 else .0025)); mol = abs(t) > .5
            H.box(p, (.0054 if not mol else .0062, .0115, .0045 if not mol else .0078), "Bone", .0014, (0, math.degrees(a) * .95, 0), (.80, .74, .58))
        H.build("Bone_" + nm)

# ---------- organs ----------
def organ(name, fn, lo, hi, step=.0032, ratio=.2, mat="Organ", ao=.012):
    c = (A(*lo) + A(*hi)) / 2; sculpt("Organ_" + name, lambda P: fn(P).res(), lo, hi, step, mat, ratio, pivot=c, ao=ao)
def vein(S, P, col, f=42, seed=40, w=.10, k=1.0):
    n = np.abs(wave(P, f, seed)); h = (np.clip(1 - n / w, 0, 1) * k)[..., None]; S.c[..., :3] = S.c[..., :3] * (1 - h) + A(*col) * h; return S
def mott(S, P, a=.18, f=120, s=44): S.c[..., :3] = np.clip(S.c[..., :3] * (1 + a * wave(P, f, s)[..., None]), 0, 1); return S
def gut(S, P, pts, r, col, pinch=.0012, per=.011, k=.0015):
    pts = np.array(pts); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]); best = np.full(P.shape[:-1], 9.); arc = np.zeros(P.shape[:-1])
    for i in range(len(pts) - 1):
        a, b = pts[i], pts[i + 1]; ab = b - a; t = np.clip(((P - a) @ ab) / (ab @ ab), 0, 1); d = np.linalg.norm(P - a - t[..., None] * ab, axis=-1); m = d < best
        best = np.where(m, d, best); arc = np.where(m, L[i] + t * (L[i + 1] - L[i]), arc)
    S.add(best - r + pinch * (1 + np.cos(arc / per * 6.283)) + .0007 * wave(P, 200, 50), col, k); return S
def smooth_path(p, n):
    p = np.array(p, float); m = len(p); out = []
    for i in range(m - 1):
        a, b, c, d = p[max(i - 1, 0)], p[i], p[i + 1], p[min(i + 2, m - 1)]
        for t in np.linspace(0, 1, n, endpoint=False): out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t ** 3))
    return np.array(out + [p[-1]])
def g_organs():
    rib = lambda P: torsoH(mirror(P)) + .031     # inside the rib cage
    def lung(s):
        def f(P):
            S = Sculpt(P); Q = P * A(s, 1, 1); d = ell(Q, (.066, 1.315, -.008), (.055, .125, .075)); d = smax(d, rib(P), .008); d = smax(d, -ell(P, (-.022, 1.285, .03), (.058, .066, .05)), .012); d = smax(d, .016 - Q[..., 0], .008)
            d = smax(d, -(ell(Q, (.05, 1.17, -.0), (.09, .055, .08))), .01)
            for a, b, c in [(.5, 1.28, .9)] + ([(-.05, 1.335, 1)] if s > 0 else []):
                pl = np.abs((P[..., 1] - b) + a * P[..., 2]) ; d = smax(d, .0042 - pl, .005)
            S.add(d - .0009 * wave(P, 170, 41), (.52, .17, .16)); mott(S, P, .22, 150); return vein(S, P, (.25, .03, .05), 60, 42, .09, .7)
        return f
    organ("Lung_R", lung(1), (.008, 1.18, -.095), (.135, 1.45, .085)); organ("Lung_L", lung(-1), (-.135, 1.18, -.095), (-.008, 1.45, .085))
    def heart(P):
        S = Sculpt(P); S.add(ell(P, (-.020, 1.275, .036), (.036, .048, .031), (0, 0, -32)), (.40, .028, .028)); S.add(ell(P, (.008, 1.303, .026), (.027, .027, .025)), (.34, .02, .03), .014); S.add(ell(P, (-.022, 1.312, .024), (.022, .02, .02)), (.34, .02, .03), .012)
        S.paint(cap(P, (.012, 1.285, .06), (-.035, 1.25, .066), .005), (.62, .40, .13), .012); S.paint(path(P, [(-.012, 1.315, .05), (-.03, 1.285, .068), (-.036, 1.245, .06)], [.0024] * 3), (.55, .03, .03), .002)
        S.paint(path(P, [(-.018, 1.315, .05), (-.045, 1.29, .055), (-.05, 1.26, .05)], [.0018] * 3), (.12, .05, .22), .002); mott(S, P, .15)
        S.add(path(P, smooth_path([(-.006, 1.305, .03), (.006, 1.345, .03), (-.004, 1.372, .012), (-.014, 1.355, -.014), (-.012, 1.32, -.026)], 5), [.0115] * 21), (.60, .09, .07), .005)
        for x in (.006, -.004, -.013): S.add(cap(P, (x, 1.362, .014), (x * 1.9, 1.398, .012), .0046), (.58, .08, .07), .003)
        S.add(path(P, [(-.016, 1.315, .04), (-.02, 1.34, .03), (-.034, 1.345, .006)], [.0098] * 3), (.16, .07, .28), .005); S.add(cap(P, (.022, 1.3, .016), (.022, 1.385, .012), .0088), (.14, .06, .26), .005); return S
    organ("Heart", heart, (-.075, 1.2, -.045), (.05, 1.41, .078), .0024, .22)
    def wind(P):
        S = Sculpt(P); y = P[..., 1]; S.add(path(P, [(0, 1.565, .012), (0, 1.46, .004), (0, 1.365, -.014)], [.0095] * 3) - .0010 * np.cos(y / .0075 * 6.283), (.66, .48, .42)); M = mirror(P); S.add(cap(M, (0, 1.366, -.014), (.036, 1.332, -.016), .0072, .0055), (.62, .42, .38), .006)
        S.add(ell(P, (0, 1.566, .016), (.016, .019, .013)), (.68, .56, .5), .006); S.add(ell(M, (.014, 1.53, .016), (.010, .020, .009)), (.42, .06, .06), .004); return S
    organ("Windpipe", wind, (-.05, 1.315, -.035), (.05, 1.595, .038), .0026, .22)
    belly = lambda P: torsoH(mirror(P)) + .027
    def liver(P):
        S = Sculpt(P); d = smin(ell(P, (.052, 1.182, .010), (.070, .050, .062)), ell(P, (-.018, 1.196, .034), (.052, .028, .036)), .03); d = smax(d, belly(P), .006); d = smax(d, P[..., 1] * .9 + (P[..., 0] - .05) * .12 - 1.088 - .0, .01); d = smax(d, .004 - np.abs(P[..., 0] - .012 + .2 * (P[..., 1] - 1.19)) + np.maximum(0, .035 - P[..., 2]) * 3, .004)
        S.add(d, (.23, .032, .022)); S.add(ell(P, (.035, 1.135, .052), (.012, .024, .012)), (.10, .20, .05), .003); return mott(S, P, .14, 90)
    organ("Liver", liver, (-.08, 1.1, -.065), (.13, 1.24, .09))
    def stomach(P):
        S = Sculpt(P); S.add(path(P, smooth_path([(-.006, 1.255, -.022), (-.014, 1.212, -.008), (-.052, 1.205, .0), (-.062, 1.165, .016), (-.036, 1.130, .034), (.004, 1.132, .034), (.022, 1.142, .022)], 4), np.interp(np.linspace(0, 1, 25), [0, .15, .32, .55, .75, .9, 1], [.007, .012, .030, .030, .023, .014, .009])), (.60, .27, .22)); mott(S, P, .12); return vein(S, P, (.45, .07, .07), 50, 46, .08, .8)
    organ("Stomach", stomach, (-.105, 1.095, -.045), (.045, 1.27, .072))
    def spleen(P): S = Sculpt(P); S.add(smax(ell(P, (-.096, 1.178, -.036), (.019, .038, .026), (20, 0, -8)), belly(P) - .004, .004), (.20, .02, .05)); return mott(S, P, .2)
    organ("Spleen", spleen, (-.125, 1.13, -.075), (-.065, 1.225, .0))
    def pancreas(P): S = Sculpt(P); S.add(path(P, [(.035, 1.118, .004), (.0, 1.135, -.002), (-.045, 1.148, -.014), (-.08, 1.162, -.026)], [.0145, .0105, .0095, .006]) - .0022 * wave(P, 230, 47), (.66, .42, .22)); return mott(S, P, .15, 200)
    organ("Pancreas", pancreas, (-.095, 1.095, -.04), (.06, 1.18, .026), .0026)
    def kidney(s):
        def f(P):
            S = Sculpt(P); Q = P * A(s, 1, 1); y = 1.108 if s > 0 else 1.118; c = A(.054, y, -.042); d = ell(Q, c, (.0205, .039, .0175), (0, 0, 10)); d = smax(d, -ell(Q, c - A(.0225, 0, 0), (.0115, .0135, .02)), .008); S.add(d, (.30, .035, .025)); mott(S, P, .13)
            S.add(ell(Q, c + A(-.004, .042, .002), (.013, .0075, .008)), (.66, .44, .14), .003)
            S.add(cap(Q, c - A(.012, -.004, 0), (.006, y + .006, -.020), .0042), (.55, .05, .05), .003); S.add(cap(Q, c - A(.012, .003, -.005), (.008, y - .004, -.012), .0046), (.15, .07, .28), .003); S.add(path(Q, [c - A(.011, .008, 0), (.034, y - .06, -.030), (.026, .955, -.012)], [.0045, .0026, .0024]), (.68, .5, .36), .003); return S
        return f
    organ("Kidney_R", kidney(1), (.002, .945, -.07), (.085, 1.17, .002), .0024, .22); organ("Kidney_L", kidney(-1), (-.085, .945, -.07), (-.002, 1.17, .002), .0024, .22)
    def big(P):
        S = Sculpt(P); gut(S, P, smooth_path([(.070, .965, .030), (.083, 1.01, .022), (.086, 1.07, .018), (.078, 1.108, .030), (.035, 1.098, .055), (-.02, 1.094, .057), (-.07, 1.108, .030), (-.088, 1.07, .008), (-.085, 1.0, .006), (-.055, .962, .008), (-.015, .965, -.012), (0, .93, -.03)], 6), .0175, (.56, .27, .20), .0026, .021); mott(S, P, .12); return vein(S, P, (.40, .06, .06), 60, 48, .07, .7)
    organ("LargeGut", big, (-.12, .9, -.06), (.12, 1.14, .085))
    def small(P):
        S = Sculpt(P); pts = [(.02, 1.085, .02)]; r = np.random.RandomState(5)
        for k, y in enumerate([1.068, 1.046, 1.024, 1.002, .981]):
            w = [.046, .054, .054, .050, .040][k]; row = [(x, y + .007 * math.sin(j * 2.1 + k), .030 + .022 * math.cos(j * 1.9 + k * 1.3)) for j, x in enumerate(np.linspace(-w, w, 6))]; pts += row if k % 2 else row[::-1]
        gut(S, P, smooth_path(pts, 4), .0112, (.66, .30, .25), .0009, .0085); mott(S, P, .14, 110); return vein(S, P, (.50, .06, .06), 75, 49, .08, .8)
    organ("SmallGut", small, (-.075, .955, -.02), (.075, 1.105, .078), .0028, .24)
    def bladder(P): S = Sculpt(P); S.add(ell(P, (0, .940, .030), (.029, .025, .023)), (.66, .42, .28)); S.add(cap(P, (0, .92, .028), (0, .90, .025), .008, .005), (.6, .35, .25), .008); return vein(S, P, (.5, .1, .08), 70, 51, .08, .6)
    organ("Bladder", bladder, (-.036, .892, .0), (.036, .972, .06))
    def brain(P):
        S = Sculpt(P); d = ell(P, (0, 1.736, -.012), (.056, .060, .073)); d = smin(d, ell(mirror(P), (.022, 1.690, -.050), (.024, .017, .022)), .004); d = smax(d, .0022 - np.abs(P[..., 0]) + np.maximum(0, 1.735 - P[..., 1]) * .6, .004)
        n = np.abs(wave(P + .004 * np.stack([wave(P, 130, 52), wave(P, 130, 53), wave(P, 130, 54)], -1), 125, 55)); S.add(d + .0042 * np.clip(1 - n / .34, 0, 1), (.66, .36, .32)); g = np.clip(1 - n / .22, 0, 1)[..., None]; S.c[..., :3] = S.c[..., :3] * (1 - g * .75) + A(.30, .03, .04) * g * .75; S.add(cap(P, (0, 1.69, -.03), (0, 1.635, -.022), .0095, .0065), (.66, .5, .4), .006); return S
    organ("Brain", brain, (-.062, 1.625, -.092), (.062, 1.802, .067), .0016, .30)
    for s, n in ((1, "R"), (-1, "L")):
        def eye(P, s=s):
            S = Sculpt(P); c = EYE * A(s, 1, 1); S.add(sphere(P, c, EYER), (.86, .84, .80)); q = P - c; f = np.hypot(q[..., 0], q[..., 1]); z = -q[..., 2]; S.paint(np.maximum(f - .0098, z), (.16, .060, .016), .0012); S.paint(np.maximum(f - .0054, z), (.004, .004, .004), .0008); vein(S, P, (.5, .03, .03), 230, 56, .05, .15); S.add(path(P, [c - A(0, 0, .014), c - A(.008 * s, 0, .032)], [.0032, .0026]), (.55, .15, .12), .003); return S
        organ("Eye_" + n, eye, (.0325 * s - .0195, 1.688, .036), (.0325 * s + .0195, 1.727, .091), .0014, .3)
    # the big blood vessels beside the spine
    for nm, x, c in [("Aorta", -.008, (.56, .05, .05)), ("VenaCava", .011, (.13, .06, .26))]:
        H = Hard()
        for p in ([(x * .9, 1.32, -.028), (x, 1.24, -.030), (x, 1.15, -.006), (x, 1.03, -.002)], [(x, 1.032, -.002), (x + .028, .985, .008), (x + .06, .93, .032)], [(x, 1.032, -.002), (x - .028, .985, .008), (x - .06, .93, .032)]): H.tube(smooth_path(p, 5), .0075 if p[0][1] > 1.1 else .0052, "Organ", seg=10, color=c)
        H.build("Organ_" + nm, pivot=(x, 1.15, -.02), smooth=80)
    # torn strings and lumps that hang off and fly out
    r = np.random.RandomState(8)
    for k in range(6):
        def chunk(P, k=k):
            S = Sculpt(P); rr = np.random.RandomState(60 + k); d = ell(P, (0, 0, 0), rr.uniform(.012, .026, 3)) - .005 * wave(P, 120, 61 + k) - .003 * wave(P, 300, 71 + k); S.add(d, MEAT); S.c[..., :3] = np.clip(A(*MEAT) * (1 + .4 * np.sin((P @ N(rr.normal(size=3))) * 900)[..., None]), 0, 1); S.paint(np.abs(P[..., 1] - .01) - .002 - .004 * wave(P, 90, 81 + k), FAT, .002); return S
        sculpt(f"Gore_Chunk{k}", lambda P, c=chunk: c(P).res(), (-.045,) * 3, (.045,) * 3, .003, "Organ", .35, ao=.01)
    for nm, y, dirn in (("Chest", 1.085, -1), ("Pelvis", 1.085, 1)):
        H = Hard()
        for k in range(46):
            a = r.uniform(0, 6.283); b = A(.118 * math.cos(a), y - dirn * .006, .078 * math.sin(a) + .002); p = [b]; L = r.uniform(.02, .075) if dirn < 0 else r.uniform(.012, .035)
            for j in range(4): p.append(p[-1] + A(r.normal() * .006 - math.cos(a) * .002, dirn * L / 4, r.normal() * .006 - math.sin(a) * .002))
            w = r.uniform(.0015, .0042); H.tube(p, [w * 1.5, w * 1.1, w * .8, w * .9, w * .3], "Organ", seg=6, color=(MEAT, DARK, MEAT, (.5, .25, .15))[k % 4])
        H.build("Gore_Strings_" + nm, smooth=80)

def main(g):
    reset()
    if g == "skin": sculpt("Body_Skin", skin, (-.48, -.02, -.24), (.48, 1.34, .30), .0036, "Skin", .13, ao=.02, keep=head)
    if g == "flesh": sculpt("Body_Flesh", flesh, (-.47, -.02, -.24), (.47, 1.34, .30), .0062, "Flesh", .2, ao=.02)
    for gg, names in (("segs1", ["Head", "HeadOpen", "Chest", "Pelvis"]), ("segs2", ["UpperArm", "Forearm", "Hand"]), ("halves", ["Half_R", "Half_L"])):
        if g != gg: continue
        for n in names:
            fn, lo, hi = segment(n)
            if gg != "segs2": sculpt("Seg_" + n, fn, lo, hi, .0038, "Gore", .16, ao=.02)
            else:
                sculpt(f"Seg_{n}_R", fn, lo, hi, .0042, "Gore", .15, ao=.02); sculpt(f"Seg_{n}_L", fn, (-hi[0], lo[1], lo[2]), (-lo[0], hi[1], hi[2]), .0042, "Gore", .15, ao=.02)
    if g == "bones": g_bones()
    if g == "organs": g_organs()
    for o in bpy.data.objects:
        if any(k in o.name for k in ("Skull", "Jaw", "Teeth", "Brain", "Eye")): stretch(o, toH)
        elif g in ("bones", "organs") and not any(k in o.name for k in ("Humerus", "Radius", "Ulna", "Hand", "Chunk")): stretch(o, toT)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(CACHE, "dummy_" + g + ".blend"))
    print("[Iron]", g, len(bpy.data.objects), "objects", sum(len(o.data.polygons) for o in bpy.data.objects), "faces", flush=True)
if "--" in sys.argv and __name__ == "__main__": main(sys.argv[sys.argv.index("--") + 1])
