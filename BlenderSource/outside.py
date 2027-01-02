"""Everything outside the workshop: the shed from outside, the round road, sidewalks, houses, trees, hills and the sky.
blender -b --python outside.py"""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from stations import *
import numpy as np
C = A(70, 0, 4); IN, OUT, WALK, KERB = 38.0, 46.0, 2.6, .12         # the road's middle, its two edges, sidewalk width and height
ASPH, GRASS, WHITE, SIDE, ROOF, PLANK, LEAF, BARK, PANE, SIDING, HILL = "Asphalt Grass White Sidewalk Roof Plank Leaf Bark Pane Siding Hill".split()
rs = np.random.RandomState(11)
def ringed(h, r0, r1, y, mat, seg=180, a0=0, a1=360, color=(1, 1, 1), down=0):
    """A flat ring lying on the ground, with an outer edge when it is raised."""
    V, F = [], []; n = seg + 1
    for i in range(n): a = math.radians(a0 + (a1 - a0) * i / seg); V += [C + A(r * math.cos(a), yy, r * math.sin(a)) for r, yy in ((r0, y - down), (r0, y), (r1, y), (r1, y - down))]
    for i in range(seg):
        for j in ((0, 1, 2) if down else (1,)): F.append([i * 4 + j, i * 4 + j + 1, i * 4 + 5 + j, i * 4 + 4 + j])
    return h.put(V, F, mat, color)
def ground():
    h = Hard(); ringed(h, IN, OUT, .012, ASPH); ringed(h, IN + .12, IN + .24, .016, WHITE); ringed(h, OUT - .24, OUT - .12, .016, WHITE)
    for k in range(60): ringed(h, 41.93, 42.07, .016, YELLOW, 3, k * 6, k * 6 + 3)
    ob = h.build("Road", weld=False); h = Hard()
    for a, b in ((-180 + 7.5, 180 - 7.5),): ringed(h, OUT, OUT + WALK, KERB, SIDE, 176, a, b, down=KERB + .03); [ringed(h, OUT + .02, OUT + WALK, KERB + .002, BLACK, 1, k, k + .05) for k in np.arange(a, b, 3)]
    ringed(h, IN - WALK, IN, KERB, SIDE, 176, 0, 360, down=KERB + .03); [ringed(h, IN - WALK, IN - .02, KERB + .002, BLACK, 1, k, k + .05) for k in np.arange(0, 360, 4)]; h.build("Sidewalk", weld=False)
    # the yard in front of the shop, the drive to the road, pads for the car and the helicopter, and the runway
    h = Hard(); h.box((14.0, .006, 4), (15.4, .012, 40), ASPH, 0, color=(1.25, 1.25, 1.25)); h.box((22.9, .008, 4), (4.0, .012, 11.2), ASPH, 0, color=(1.25, 1.25, 1.25)); h.box((-62, .008, 17), (160, .012, 13), ASPH, 0)
    for x in np.arange(-136, 8, 8): h.box((x, .016, 17), (4, .004, .3), WHITE, 0)
    for z in (11, 23): h.box((-62, .016, z), (160, .004, .16), WHITE, 0)
    for k in range(6): h.box((15, .016, 13.2 + k * 1.5), (4, .004, .6), WHITE, 0)
    for s in (1, -1): h.box((14, .016, 4 + s * 1.45), (5.4, .004, .10), YELLOW, 0)
    h.box((11.35, .016, 4), (.10, .004, 2.9), YELLOW, 0)
    def flat(r0, r1, at, mat, seg=48): h.put([A(*at) + A(r * math.cos(a), .016, r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, seg + 1) for r in (r0, r1)], [[i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2] for i in range(seg)], mat)
    flat(4.3, 4.55, (14, 0, -8), WHITE); [h.box((14 + x, .017, -8), (.45, .004, 3.2), WHITE, 0) for x in (-1, 1)]; h.box((14, .017, -8), (1.7, .004, .45), WHITE, 0); h.build("Yard", weld=False)
    h = Hard(); n = 24; S = np.linspace(-420, 420, n + 1); P = [(x, -.015, z) for x in S for z in S]; h.put([A(70, 0, 0) * 0 + A(*p) for p in P], [[i * (n + 1) + j, (i + 1) * (n + 1) + j, (i + 1) * (n + 1) + j + 1, i * (n + 1) + j + 1] for i in range(n) for j in range(n)], GRASS); h.build("Lawn", weld=False)
    h = Hard()          # hills all around, two rows
    for R, H, c in ((300, 46, .80), (352, 84, .62)):
        n = 90; t = np.linspace(0, 2 * math.pi, n + 1)[:-1]; e = [.45 + .55 * abs(math.sin(a * 3.1 + R) * .6 + math.sin(a * 7.3 + 1) * .3 + math.sin(a * 13.7) * .16) for a in t]; V = [A(R * math.cos(a), -2, R * math.sin(a)) for a in t] + [A((R + 22) * math.cos(a), H * q * .55, (R + 22) * math.sin(a)) for a, q in zip(t, e)] + [A((R + 50) * math.cos(a), H * q, (R + 50) * math.sin(a)) for a, q in zip(t, e)]; h.put(V, [[r * n + i, (r + 1) * n + i, (r + 1) * n + (i + 1) % n, r * n + (i + 1) % n] for r in range(2) for i in range(n)], HILL, (c, c, c))
    B(h, "Hills", smooth=180)
    V, F = [], []; n, m = 32, 12          # the sky: white carries how high it is
    h = Hard()
    for i in range(m + 1): a = math.radians(-8 + 98 * i / m); q = max(0, math.sin(a)); V += [A(math.cos(a) * math.cos(b), math.sin(a), math.cos(a) * math.sin(b)) * 440 for b in np.linspace(0, 2 * math.pi, n + 1)]
    h.put(V, [[i * (n + 1) + j, i * (n + 1) + j + 1, (i + 1) * (n + 1) + j + 1, (i + 1) * (n + 1) + j] for i in range(m) for j in range(n)], "Sky"); o = h.build("Sky", weld=False)
def shed():
    """The workshop seen from outside: boards, a tin roof, a big open door on the road side."""
    h = Hard(); X0, X1, Z0, Z1, T = -6.62, 6.62, -13.62, 7.62, 3.45; g = np.random.RandomState(3)
    def boards(a, b, fixed, along, hole=None, tri=False):
        n = int(round((b - a) / .30)); w = (b - a) / n
        for k in range(n):
            u = a + (k + .5) * w; top = T + (2.05 * (1 - abs(u) / 6.62) if tri else 0); c = .82 + .25 * g.rand(); lo = 2.62 if hole and hole[0] < u < hole[1] else 0
            P, S = ((u, (top + lo) / 2, fixed), (w - .012, top - lo, .05)) if along == "x" else ((fixed, (top + lo) / 2, u), (.05, top - lo, w - .012)); h.box(P, S, PLANK, .006, color=(c, c, c))
    boards(X0, X1, Z1, "x", tri=True); boards(X0, X1, Z0, "x", tri=True); boards(Z0, Z1, X0, "z"); boards(Z0, Z1, X1, "z", (3.0, 5.0))
    for x in (X0, X1):
        for z in (Z0, Z1): h.box((x, T / 2, z), (.20, T, .20), WHITE, .01)
    for s in (1, -1):          # the roof: tin sheets with ribs
        L = math.hypot(7.2, 2.25); ang = math.degrees(math.atan2(2.25, 7.2)); h.box((s * 3.55, T + 1.06, -3), (L, .06, 22.6), ROOF, 0, (0, 0, -s * ang)); [h.box((s * 3.55, T + 1.10, z), (L, .05, .05), ROOF, 0, (0, 0, -s * ang), (.8, .8, .8)) for z in np.arange(-14.1, 8.3, .8)]
    h.box((0, T + 2.19, -3), (.5, .07, 22.7), ROOF, .01, color=(.8, .8, .8)); [h.box((X1 + .05, 1.31, z), (.14, 2.62, .16), WHITE, .01) for z in (2.95, 5.05)]; h.box((X1 + .05, 2.68, 4), (.14, .16, 2.42), WHITE, .01)
    h.box((X1 + .10, 1.34, 6.25), (.07, 2.60, 2.10), DARK, .01); h.box((X1 + .10, 2.80, 5.1), (.06, .07, 4.6), STEEL, .005); [h.box((X1 + .145, 1.34, 6.25 + k * .5), (.03, 2.5, .05), STEEL, .004) for k in (-1.9, -.6, .6, 1.9)]; h.box((X1 + .16, 1.25, 5.42), (.05, .30, .04), YELLOW, .01)
    h.box((X1 + .12, 3.17, 4), (.06, .52, 2.9), DARK, .01); [h.box((X1 + .16, 3.17 + s * .25, 4), (.02, .02, 2.9), CYAN, 0) for s in (1, -1)]
    for z in (-3.0, -8.5): h.box((X1 + .03, 1.75, z), (.05, 1.1, 1.7), WHITE, .01); h.box((X1 + .05, 1.75, z), (.04, .96, 1.56), PANE, 0); h.box((X1 + .07, 1.75, z), (.03, .96, .05), WHITE, 0); h.box((X1 + .07, 1.75, z), (.03, .05, 1.56), WHITE, 0)
    h.box((6.31, 1.31, 2.97), (.62, 2.62, .06), DARK, .005); h.box((6.31, 1.31, 5.03), (.62, 2.62, .06), DARK, .005); h.box((6.31, 2.65, 4), (.62, .06, 2.1), DARK, .005); h.box((6.3, .004, 4), (.66, .02, 2.0), STEEL, .002); B(h, "Shed")
    h = Hard(); h.box((0, 2.90, 0), (2, .56, .10), WALL, .01); h.box((0, 2.63, .012), (2, .05, .05), YELLOW, .006); B(h, "DoorTop")          # closes the wall over the door, inside
def house(name, w, d, floors, c, shop=False):
    h = Hard(); H = 2.9 * floors; h.box((0, H / 2, 0), (w, H, d), SIDING, .02, color=c); h.box((0, .12, 0), (w + .12, .24, d + .12), "Stone", .01)
    for y in np.arange(.5, H, .32): h.box((0, y, 0), (w + .025, .018, d + .025), SIDING, 0, color=tuple(.75 * q for q in c))
    for x in (-w / 2, w / 2): [h.box((x, H / 2, z), (.14, H, .14), WHITE, .01) for z in (-d / 2, d / 2)]
    if shop:
        h.box((0, H + .2, 0), (w + .3, .5, d + .3), DARK, .02); h.box((0, 1.35, d / 2 + .02), (w * .86, 2.0, .06), PANE, .01); [h.box((x, 1.35, d / 2 + .05), (.08, 2.1, .06), WHITE, .01) for x in np.linspace(-w * .43, w * .43, 5)]; h.box((0, 2.72, d / 2 + .55), (w * .95, .08, 1.1), RED, .01, (12, 0, 0)); [h.box((x, 2.725, d / 2 + .55), (w * .05, .085, 1.11), WHITE, .0, (12, 0, 0)) for x in np.linspace(-w * .42, w * .42, 7)]; h.box((0, H - .35, d / 2 + .06), (w * .7, .6, .08), YELLOW, .02)
    else:
        P = [(-w / 2 - .45, H - .15), (0, H + w * .33), (w / 2 + .45, H - .15), (w / 2 + .45, H - .02), (0, H + w * .33 + .16), (-w / 2 - .45, H - .02)]; prism(h, P, -d / 2 - .4, d / 2 + .4, ROOF); prism(h, [(-w / 2, H - .01), (w / 2, H - .01), (0, H + w * .30)], -d / 2, d / 2, SIDING, color=c)
        h.box((w * .24, 1.05, d / 2 + .03), (.95, 2.1, .08), RED if floors == 1 else BARK, .015); h.box((w * .24, 1.1, d / 2 + .02), (1.15, 2.3, .06), WHITE, .01); h.rod((w * .24 + .34, 1.02, d / 2 + .07), (w * .24 + .34, 1.02, d / 2 + .12), .035, GOLD, seg=10); h.box((w * .24, .10, d / 2 + .5), (1.5, .2, 1.0), "Stone", .01); h.box((-w * .32, H + w * .24, -d * .2), (.6, 1.3, .6), BRICK, .01)
    for f in range(1 if shop else 0, floors):
        for s, z in ((1, d / 2), (-1, -d / 2)):
            for x in (np.linspace(-w * .32, w * .32, 3) if f or s < 0 else (-w * .24,)): y = 1.6 + f * 2.9; h.box((x, y, z + s * .03), (1.25, 1.35, .07), WHITE, .01); h.box((x, y, z + s * .05), (1.08, 1.18, .06), PANE, 0); h.box((x, y, z + s * .07), (.05, 1.18, .05), WHITE, 0); h.box((x, y, z + s * .07), (1.08, .05, .05), WHITE, 0)
        for s in (1, -1): y = 1.6 + f * 2.9; h.box((s * (w / 2 + .03), y, 0), (.07, 1.35, 1.25), WHITE, .01); h.box((s * (w / 2 + .05), y, 0), (.06, 1.18, 1.08), PANE, 0)
    B(h, name)
def blob(h, c, r, mat, seed, col):
    """A leafy clump: a ball with an uneven surface."""
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1); q = np.random.RandomState(seed); d = q.rand(3) * 9
    for v in bm.verts: k = 1 + .16 * math.sin(v.co.x * 5 + d[0]) * math.sin(v.co.y * 5 + d[1]) + .10 * math.sin(v.co.z * 9 + d[2]) + .10 * (q.rand() - .5); v.co = v.co * (r * k); v.co.y *= .86
    h.bm(bm, mat, None, c, col)
def things():
    for k in range(3):
        h = Hard(); q = np.random.RandomState(k + 20); H = 2.2 + .5 * k; h.tube([(0, -.1, 0), (.05, H * .5, .03), (.02, H, -.03)], [.20, .14, .11], BARK, 9); [h.tube([(0, H * .8, 0), (math.cos(a) * .8, H + .5, math.sin(a) * .8)], [.08, .04], BARK, 6) for a in q.rand(4) * 6.28]
        blob(h, (0, H + 1.0, 0), 1.35, LEAF, k, (1, 1, 1)); [blob(h, (math.cos(a) * 1.0, H + .45 + q.rand() * .7, math.sin(a) * 1.0), .78 + .25 * q.rand(), LEAF, k * 9 + i, tuple([.78 + .3 * q.rand()] * 3)) for i, a in enumerate(np.linspace(0, 5.3, 5))]; B(h, f"Tree{k}", smooth=60)
    h = Hard(); blob(h, (0, .42, 0), .52, LEAF, 5, (.9, .9, .9)); blob(h, (.45, .34, .1), .42, LEAF, 6, (1.05, 1.05, 1.05)); blob(h, (-.42, .32, -.05), .40, LEAF, 7, (.8, .8, .8)); B(h, "Bush", smooth=60)
    h = Hard(); h.lathe([(0, 0), (.16, 0), (.15, .12), (.07, .3), (.055, 4.3), (0, 4.3)], DARK, 12); h.tube([(0, 4.2, 0), (0, 4.6, .25), (0, 4.65, 1.0)], .04, DARK, 8); h.box((0, 4.63, 1.15), (.24, .09, .55), DARK, .02); h.box((0, 4.58, 1.15), (.18, .02, .45), LIGHT, .004); B(h, "StreetLamp")
    h = Hard(); h.lathe([(0, 0), (.17, 0), (.17, .05), (.12, .07), (.12, .48), (.15, .50), (.15, .55), (.10, .66), (.04, .72), (.03, .77), (0, .77)], RED, 18); [h.rod((s * .10, .40, 0), (s * .19, .40, 0), .05, YELLOW, seg=10) for s in (1, -1)]; h.rod((0, .40, .10), (0, .40, .20), .065, YELLOW, seg=10); B(h, "Hydrant", smooth=45)
    h = Hard(); [h.box((0, .45, -.14 + k * .14), (1.6, .035, .11), WOOD, .008) for k in range(3)]; [h.box((0, .64 + k * .15, -.235 - k * .02), (1.6, .11, .03), WOOD, .008, (8, 0, 0)) for k in range(2)]; [h.box((x, .22, z), (.06, .44, .06), DARK, .008) for x in (-.68, .68) for z in (-.17, .15)]; [h.box((x, .62, -.25), (.05, .5, .04), DARK, .006, (8, 0, 0)) for x in (-.68, .68)]; B(h, "Bench")
    h = Hard(); h.rod((0, 0, 0), (0, 3.2, 0), .05, STEEL, seg=12); h.put([(0, 3.1, -.0), (0, 2.5, 0), (1.3, 2.62, .12), (1.3, 2.98, .12)], [[0, 1, 2, 3], [3, 2, 1, 0]], "GemOrange"); B(h, "WindSock")
    h = Hard(); [h.box((x, .5, 0), (.10, 1.0, .05), WHITE, .006) for x in np.arange(-.9, 1, .3)]; [h.box((0, y, -.04), (2.0, .08, .03), WHITE, .004) for y in (.28, .75)]; B(h, "Fence")
if __name__ == "__main__":
    reset(); ground()
    for n in ("Road", "Lawn", "Hills"):          # open sheets: every face has to look up
        me = bpy.data.objects[n].data; bm = bmesh.new(); bm.from_mesh(me); bm.normal_update(); bad = [f for f in bm.faces if f.normal.z < 0]; bmesh.ops.reverse_faces(bm, faces=bad); bm.to_mesh(me); bm.free(); print("[Iron]", n, len(bad), "faces turned")
    shed(); house("HouseA", 7, 6, 1, (1.0, .95, .80)); house("HouseB", 7.5, 6.5, 2, (.62, .80, 1.0)); house("HouseC", 8, 6, 2, (1.0, .72, .62)); house("Store", 9, 6.5, 2, (.85, .85, .9), True); things(); export("Outside")
