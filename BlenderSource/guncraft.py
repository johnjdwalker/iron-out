"""Makes the guns look moulded instead of stacked from boxes: every bigger shape of one material in a part is melted
together as one soft solid with round edges, slots are really cut in, and small details stay crisp."""
from ironlib import *
import ironlib

BIG = .0085; CUT = "Void"
METAL = ("Steel", "Gold", "Copper")

def chaikin(pts, n=2, cut=.22):
    """Rounds the corners of a closed outline."""
    P = [np.array(p, float) for p in pts]
    for _ in range(n):
        Q = []
        for i, a in enumerate(P):
            b = P[(i + 1) % len(P)]; L = np.linalg.norm(b - a); t = min(cut, .012 / max(L, 1e-6)); Q += [a + (b - a) * t, b - (b - a) * t]
        P = Q
    return [tuple(p) for p in P]
def spline(pts, n=5):
    """A smooth line through the points."""
    P = [A(*p) for p in pts]; P = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]; out = []
    for i in range(1, len(P) - 2):
        a, b, c, d = P[i - 1:i + 3]
        for t in np.linspace(0, 1, n, endpoint=False): out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [P[-2]]
def poly2(u, v, pts):
    """Signed distance to a flat outline."""
    d = np.full(u.shape, 1e9); s = np.ones(u.shape); n = len(pts)
    for i in range(n):
        ax, ay = pts[i]; bx, by = pts[i - 1]; ex, ey = bx - ax, by - ay; wx, wy = u - ax, v - ay
        t = np.clip((wx * ex + wy * ey) / max(ex * ex + ey * ey, 1e-12), 0, 1); d = np.minimum(d, (wx - ex * t) ** 2 + (wy - ey * t) ** 2)
        c1, c2, c3 = v >= ay, v < by, ex * wy > ey * wx; s = np.where((c1 & c2 & c3) | (~c1 & ~c2 & ~c3), -s, s)
    return s * np.sqrt(d)
def slab(d2, w, r):
    """Gives a flat shape thickness, with round edges."""
    a, b = d2 + r, w + r; return np.sqrt(np.maximum(a, 0) ** 2 + np.maximum(b, 0) ** 2) + np.minimum(np.maximum(a, b), 0) - r

class Soft(Hard):
    def __init__(s): super().__init__(); s.soft = {}; s.cuts = []; s.pins = []
    def melt(s, mat, fn, lo, hi, color=(1, 1, 1), k=.005): s.soft.setdefault(mat, []).append((fn, A(*lo), A(*hi), color, k)); return s
    def box(s, c, size, mat, bevel=0.004, rot=None, color=(1, 1, 1), taper=None):
        m = min(size); R = np.linalg.norm(size) / 2
        if mat == CUT and sorted(size)[1] >= .005:
            h = np.array(size) / 2; h[int(np.argmin(size))] = .0032; s.cuts.append((lambda P: box(P, c, h, .0012, rot), A(*c) - R, A(*c) + R)); return s
        if m >= BIG and mat not in ("Black", "Glow", "Glass", CUT) and not taper:
            r = min(.20 * m, .004) if mat in METAL else min((.38 if mat in ('Paint2', 'Wood') else .27) * m, .012); n = int(np.argmax(size)); o = [i for i in range(3) if i != n]
            h = np.array(size) / 2; M = np.eye(3) if rot is None else rotm(rot); e = np.abs(M) @ h
            def fn(P):                                  # round along its length, with a tighter edge at the two ends
                q = np.abs((P - A(*c)) @ M); x = q[..., o[0]] - h[o[0]] + r; y = q[..., o[1]] - h[o[1]] + r
                return slab(np.sqrt(np.maximum(x, 0) ** 2 + np.maximum(y, 0) ** 2) + np.minimum(np.maximum(x, y), 0) - r, q[..., n] - h[n], min(r, .0028))
            return s.melt(mat, fn, A(*c) - e, A(*c) + e, color)
        return super().box(c, size, mat, max(bevel, min(.28 * m, .003)) if bevel else 0, rot, color, taper)
    def prism(s, pts, z0, z1, mat, plane, color=(1, 1, 1)):
        w = abs(z1 - z0) / 2; c = (z0 + z1) / 2; P2 = chaikin(pts); u = [p[0] for p in P2]; v = [p[1] for p in P2]
        if w < .005:
            import items; return items.flat(s, P2, z0, z1, mat, plane, color)
        r = w * (.25 if mat in METAL else .62 if mat == "Paint2" else .42)
        # "xy": outline (x, y) pulled along z.  "zy": outline (z, y) pulled along x
        if plane == "zy": fn = lambda P: slab(poly2(P[..., 2], P[..., 1], P2), np.abs(P[..., 0] - c) - w, r); lo, hi = (c - w, min(v), min(u)), (c + w, max(v), max(u))
        elif plane == "xy": fn = lambda P: slab(poly2(P[..., 0], P[..., 1], P2), np.abs(P[..., 2] - c) - w, min(r, .004)); lo, hi = (min(u), min(v), c - w), (max(u), max(v), c + w)
        else: fn = lambda P: slab(poly2(P[..., 0], P[..., 2], P2), np.abs(P[..., 1] - c) - w, r); lo, hi = (min(u), c - w, min(v)), (max(u), c + w, max(v))
        return s.melt(mat, fn, lo, hi, color)
    def grip(s, z, y, w, l, lean, mat):
        """A handle made for fingers: round back, a swell for the palm, three dents in front and a foot."""
        t = math.radians(lean); ax = A(0, -math.cos(t), -math.sin(t)); fw = A(0, -math.sin(t), math.cos(t)); o = A(0, y, z)
        def fn(P):
            Q = P - o; a = Q @ ax; f = Q @ fw; x = Q[..., 0]; q = a / l
            hw = w / 2 * (1.0 + .10 * np.exp(-((q - .45) / .22) ** 2) + .08 * np.clip((q - .8) / .2, 0, 1)); back = .0225 + .0035 * np.exp(-((q - .42) / .20) ** 2) - .003 * np.exp(-((q - .12) / .10) ** 2)
            front = .0225 + .0016 * np.cos((q - .16) * 2 * math.pi / .245) * ((q > .05) & (q < .92)) + .003 * np.clip((q - .86) / .14, 0, 1)
            m = (front - back) / 2; hf = (front + back) / 2; g = np.stack([x / hw, (f - m) / hf], -1); n = (np.abs(g) ** 2.5).sum(-1) ** (1 / 2.5); d = (n - 1) * np.minimum(hw, hf)
            e = np.abs(a - l * .5 + .006) - (l * .5 + .006); return slab(d, e, .005)
        e = o + ax * l; s.melt(mat, fn, np.minimum(o, e) - A(w * .62, .020, .030), np.maximum(o, e) + A(w * .62, .020, .030), k=.008)
        for k in range(10):                             # fine ridges round the back of the hand, laid on the real surface
            a = l * (.27 + k * .056); pts = []
            for u in np.linspace(-1.75, 1.75, 15):
                v = A(math.sin(u), 0, 0) - fw * math.cos(u); q = np.linspace(.004, .04, 181); d = fn(o + ax * a + v * q[:, None]); pts.append(o + ax * a + v * q[int(np.argmax(d > 0))])
            Hard.tube(s, pts, [.0002] + [.0010] * 13 + [.0002], "Black", seg=5)
        s.pins.append((o + ax * l * .16 + fw * .002, 0)); return s
    def guard(s, z0, z1, y): s.pins += [(A(0, y + .012, z0 - .008), 1), (A(0, y + .012, z1 + .009), 1), (A(0, y + .0135, z0 - .022), 2)]
    def rail(s, z0, z1, y, mat):
        n = max(int((z1 - z0) / .010), 1); p = (z1 - z0) / n; pts = [(z0, y - .003), (z0, y + .002)]
        for k in range(n): z = z0 + k * p; pts += [(z + p * .22, y + .002), (z + p * .30, y + .0066), (z + p * .36, y + .0072), (z + p * .78, y + .0072), (z + p * .84, y + .0066), (z + p * .92, y + .002)]
        import items; return items.flat(s, pts + [(z1, y + .002), (z1, y - .003)], -.0105, .0105, mat, "zy")
    def curved(s, pts, w, d, mat):
        """A magazine: one smooth bent box along (y, z) points, with two long grooves pressed in each side."""
        C = [(p[1], p[2]) for p in spline([(0, *p) for p in pts], 3)]
        def fn(P):
            y, z = P[..., 1], P[..., 2]; best = np.full(y.shape, 1e9); side = np.zeros(y.shape); over = np.zeros(y.shape)
            for i in range(len(C) - 1):
                a, b = np.array(C[i]), np.array(C[i + 1]); e = b - a; L = np.linalg.norm(e); e = e / L; u = y - a[0]; v = z - a[1]; t = u * e[0] + v * e[1]; g = u * e[1] - v * e[0]; tc = np.clip(t, 0, L); dd = (t - tc) ** 2 + g * g; m = dd < best
                best = np.where(m, dd, best); side = np.where(m, g, side); over = np.where(m, np.maximum(-t if i == 0 else -1, t - L if i == len(C) - 2 else -1), over)
            hw = w / 2 - .0009 * (np.exp(-((np.abs(side) - d * .20) / .0022) ** 2)); r = min(w, d) * .30; x = np.abs(P[..., 0]) - hw + r; q = np.abs(side) - d / 2 + r
            return slab(np.sqrt(np.maximum(x, 0) ** 2 + np.maximum(q, 0) ** 2) + np.minimum(np.maximum(x, q), 0) - r, over, .002)
        Y = [c[0] for c in C]; Z = [c[1] for c in C]; return s.melt(mat, fn, (-w / 2, min(Y) - .01, min(Z) - d / 2 - .01), (w / 2, max(Y) + .01, max(Z) + d / 2 + .01))
    def rod(s, a, b, r, mat, r2=None, seg=16, bevel=None, color=(1, 1, 1)):
        r2 = r if r2 is None else r2; L = np.linalg.norm(A(*b) - A(*a)); seg = max(seg, 12 if r < .005 else 20 if r < .009 else 32)
        if bevel == 0 or r2 < .002: return super().rod(a, b, r, mat, r2, seg, bevel, color)
        a, b = A(*a), A(*b); d = (b - a) / L; u = np.cross(d, A(0, 1, 0) if abs(d[1]) < .9 else A(1, 0, 0)); u /= np.linalg.norm(u); w = np.cross(u, d); e = min(min(r, r2) * .28, .003, L * .45) if bevel is None else min(bevel * 1.3, L * .45)
        q = [(1 - math.sin(t), 1 - math.cos(t)) for t in (0, math.pi / 6, math.pi / 3, math.pi / 2)]; prof = [(0, 0)] + [(r - e * p[0], e * p[1]) for p in q[::1]]; prof = [(0, 0)] + [(r - e * (1 - math.sin(t)), e * (1 - math.cos(t))) for t in (0, .52, 1.05, 1.571)] + [(r2 - e * (1 - math.sin(t)), L - e * (1 - math.cos(t))) for t in (1.571, 1.05, .52, 0)] + [(0, L)]
        V, F = [], []; n = len(prof)
        for i in range(seg):
            t = 2 * math.pi * i / seg; V += [a + d * h + (u * math.cos(t) + w * math.sin(t)) * p for p, h in prof]
        for i in range(seg): j = (i + 1) % seg; F += [[i * n + k, i * n + k + 1, j * n + k + 1, j * n + k] for k in range(n - 1)]
        return s.put(V, F, mat, color)
    def lathe(s, prof, mat, seg=24, axis="y", t=(0, 0, 0), color=(1, 1, 1), arc=None, closed=False, twist=0):
        big = max(p[0] for p in prof); return super().lathe(prof, mat, seg if arc else max(seg, 24 if big < .012 else 36), axis, t, color, arc, closed, twist)
    def tube(s, pts, r, mat, seg=8, color=(1, 1, 1), flat=1.0, closed=False):
        if 3 <= len(pts) <= 11 and not hasattr(r, "__len__") and not closed: pts = spline(pts)
        return super().tube(pts, r, mat, max(seg, 10 if r is None or hasattr(r, "__len__") or r > .002 else 6), color, flat, closed)
    def build(s, name, pivot=(0, 0, 0), smooth=35, bevel=0, weld=True):
        obs = []; fns = {}
        for mat, L in s.soft.items():
            lo = np.min([x[1] for x in L], 0) - .006; hi = np.max([x[2] for x in L], 0) + .006
            cuts = [c for c in s.cuts if (c[1] < hi).all() and (c[2] > lo).all()]
            def fn(P, L=L, cuts=cuts):
                S = Sculpt(P)
                for f, a, b, col, k in L: S.add(f(P), col, k)
                for c in cuts: S.cut(c[0](P), (.05, .05, .055), .0012)
                return S.res()
            ext = hi - lo; step = .0014 if ext.max() < .30 else .0017; ob = sculpt("soft", fn, lo, hi, step, mat, pivot=(0, 0, 0), ao=.008)
            q = len(ob.data.polygons); want = min(max(q * step * step * 42000, 380), 3600) + 90 * len(cuts)
            if want < q * 2: m = ob.modifiers.new("d", "DECIMATE"); m.ratio = want / (q * 2); apply(ob)
            fns[mat] = fn; obs.append(ob)
        for p, kind in s.pins:                                # screws, set where the surface really is
            for mat, fn in fns.items():
                x = np.linspace(.045, 0, 226); d = fn(np.stack([x, np.full(226, p[1]), np.full(226, p[2])], -1))[0]; k = np.flatnonzero(d < 0)
                if len(k) and x[k[0]] > .006:
                    if kind == 2:                       # the safety lever
                        for g in (1, -1): X = g * x[k[0]]; Hard.rod(s, (X - g * .002, p[1], p[2]), (X + g * .0022, p[1], p[2]), .0046, "Black", seg=18, bevel=.0006); Hard.box(s, (X + g * .0022, p[1] + .0008, p[2] + .0065), (.0022, .0042, .0150), "Black", .001, (-8, 0, 0))
                        break
                    for g in (1, -1): Hard.rod(s, (g * (x[k[0]] - .002), p[1], p[2]), (g * (x[k[0]] + .0004), p[1], p[2]), .0023, "DarkSteel", seg=14, bevel=.0005); Hard.box(s, (g * (x[k[0]] + .0004), p[1], p[2]), (.0004, .0030, .0007), "Void", 0, (35, 0, 0))
                    break
        if s.v:
            ob = super().build("hard", (0, 0, 0), 40, 0, weld); m = ob.modifiers.new("w", "WEIGHTED_NORMAL"); m.keep_sharp = True; m.weight = 90; apply(ob); obs.append(ob)
        normals = []
        for ob in obs:
            me = ob.data; co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3); vi = np.empty(len(me.loops), int); me.loops.foreach_get("vertex_index", vi)
            if ob.name.startswith("hard"): N = np.empty(len(me.loops) * 3); me.corner_normals.foreach_get("vector", N); normals.append(N.reshape(-1, 3)); continue
            mat = me.materials[0].name; fn = fns[mat]; V = np.stack([-co[:, 0], co[:, 2], -co[:, 1]], -1); e = .0006; g = np.stack([fn(V + A(*[e * (i == j) for j in range(3)]))[0] - fn(V - A(*[e * (i == j) for j in range(3)]))[0] for i in range(3)], -1); g /= np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9); finish(ob, 180); normals.append(conv(g)[vi])
        one = obs[0]
        if len(obs) > 1:
            bpy.ops.object.select_all(action="DESELECT")
            for o in obs: o.select_set(True)
            bpy.context.view_layer.objects.active = one; bpy.ops.object.join()
        me = one.data; me.normals_split_custom_set(np.concatenate(normals).tolist()); one.name = name; me.name = name; return one
