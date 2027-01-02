"""Things you ride: a supercar, a helicopter and a jet, all our own designs.
Modelled at full size in metres, then shrunk so they fit on the build platform. Unity scales the same model back up when you drive it.
blender -b --python vehicles.py -- Supercar ...      (no names = all)"""
import sys, os, math, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from items import *
import items as IT

WINDOW, RED, YELLOW, GREEN, SCREEN, LIGHTS = "Window", "Red", "Yellow", "Green", "Screen", "LightStrip"

def crom(xs, ys, x):
    """A smooth line through the points, without overshooting."""
    xs = np.asarray(xs, float); ys = np.asarray(ys, float); x = np.asarray(x, float); o = np.argsort(xs); xs, ys = xs[o], ys[o]; h = np.diff(xs); d = np.diff(ys) / h; m = np.zeros(len(xs)); m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(xs) - 1): m[i] = 0 if d[i - 1] * d[i] <= 0 else 2 * d[i - 1] * d[i] / (d[i - 1] + d[i])
    i = np.clip(np.searchsorted(xs, x) - 1, 0, len(xs) - 2); t = np.clip((x - xs[i]) / h[i], 0, 1)
    return ys[i] * (2 * t ** 3 - 3 * t ** 2 + 1) + m[i] * h[i] * (t ** 3 - 2 * t ** 2 + t) + ys[i + 1] * (-2 * t ** 3 + 3 * t ** 2) + m[i + 1] * h[i] * (t ** 3 - t ** 2)

def obj(V, F, mat, name="o"):
    me = bpy.data.meshes.new(name); me.from_pydata(conv(np.array(V, float)).tolist(), [], F); me.materials.append(material(mat)); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob); return ob
def grid(f, us, vs):
    """A sheet: f(u, v) gives the points."""
    V = [f(u, v) for u in us for v in vs]; n = len(vs); return V, [[i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j] for i in range(len(us) - 1) for j in range(n - 1)]
def sheet(V, F, mat, t=.03, out=(0, 0, 0), bevel=.008, seg=2):
    """A thin panel with soft edges. out is a point inside the thing, so the thickness goes inward."""
    ob = obj(V, F, mat); me = ob.data; c = np.array(conv(A(*out))); s = sum(float(np.dot(np.array(p.normal[:]), np.array(p.center[:]) - c)) * p.area for p in me.polygons)
    if s < 0: me.flip_normals()
    m = ob.modifiers.new("s", "SOLIDIFY"); m.thickness = t; m.offset = -1; m.use_even_offset = True
    if bevel: b = ob.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = seg; b.limit_method = "ANGLE"; b.angle_limit = math.radians(50)
    apply(ob); white(ob); return ob
def white(ob):
    while ob.data.color_attributes: ob.data.color_attributes.remove(ob.data.color_attributes[0])
    c = ob.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); c.data.foreach_set("color", np.ones(len(ob.data.vertices) * 4, np.float32))
def cut(ob, *tools):
    for t in tools:
        m = ob.modifiers.new("c", "BOOLEAN"); m.operation = "DIFFERENCE"; m.object = t; m.solver = "EXACT"; apply(ob)
    white(ob); return ob
def tool(h): o = h.build("tool", weld=True); o.data.materials.clear(); return o
def both(V, F):
    """The same on the other side."""
    n = len(V); return list(V) + [(-p[0], p[1], p[2]) for p in V], list(F) + [[i + n for i in f[::-1]] for f in F]
def join(obs, name):
    obs = [o for o in obs if o]; bpy.ops.object.select_all(action="DESELECT")
    for o in obs:
        o.select_set(True)
        if not o.data.color_attributes: c = o.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); c.data.foreach_set("color", np.ones(len(o.data.vertices) * 4, np.float32))
    bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join(); o = bpy.context.view_layer.objects.active; o.name = name; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); return o
def tidy(ob, smooth=32):
    if not ob.data.color_attributes: c = ob.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); c.data.foreach_set("color", np.ones(len(ob.data.vertices) * 4, np.float32))
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4]); bm.to_mesh(ob.data); bm.free(); finish(ob, smooth); return ob
class Ride(Item):
    """Parts are given at full size."""
    def __init__(s, name, title, k, **kw): super().__init__(name, title, kind="vehicle", mass=3, full=k, **kw); s.k = k; s.marks = {}
    def add(s, obs, name, label, weld=None, smooth=32, **kw):
        obs = obs if isinstance(obs, list) else [obs]; obs = [o if isinstance(o, bpy.types.Object) else o.build("h", smooth=smooth) for o in obs]; ob = join(obs, name); tidy(ob, smooth); co = np.empty(len(ob.data.vertices) * 3); ob.data.vertices.foreach_get("co", co); ob.data.vertices.foreach_set("co", co / s.k); ob.data.update()
        t = kw.pop("terminal", None); return s.part(ob, name, label, [[x / s.k for x in w] for w in (weld or [])], terminal=[x / s.k for x in t] if t else None, **kw)
    def done(s): s.d["marks"] = list(s.marks); s.d["markAt"] = [float(x) for v in s.marks.values() for x in v]; super().done()

# ---------------------------------------------------------------- the supercar: a low wedge, 4.5 m long, front is +z
ZS = [2.27, 2.12, 1.72, 1.33, .86, .20, -.50, -1.30, -1.90, -2.22]
HW = [.66, .86, .965, .985, .945, .925, .95, 1.005, .985, .93]          # half width at the shoulder line
YB = [.20, .15, .14, .15, .15, .15, .15, .16, .22, .36]                 # bottom edge
YS = [.34, .41, .50, .55, .55, .55, .58, .64, .66, .66]                 # shoulder line
YF = [.40, .505, .700, .778, .765, .765, .80, .86, .865, .845]           # top of the fender
YC = [.405, .485, .585, .655, .745, .76, .81, .875, .885, .865]         # the middle
WF, WR, RW = 1.33, -1.32, .345                                          # wheels
def half(z): return crom(ZS, HW, z)
def body(z, v):
    """v 0 bottom .. 1 sill .. 2 shoulder .. 3 fender top .. 4 hood crease .. 5 middle"""
    w, b, s, f, c = (float(crom(ZS, q, z)) for q in (HW, YB, YS, YF, YC)); P = [(w - .13, b), (w - .035, b + .07), (w, s), (w - .085, f), (w * .56, f * .35 + c * .65 - .004), (0, c)]
    i = min(int(v), 4); t = v - i; a, d = P[i], P[i + 1]; x, y = a[0] + (d[0] - a[0]) * t, a[1] + (d[1] - a[1]) * t
    bow = math.sin(t * math.pi) * (.012 if i == 1 else .014 if i == 2 else .010 if i == 3 else .004); return (x + (bow if i < 3 else 0), y + (bow if i >= 2 else 0), z)
def zr(a, b, n): return np.linspace(a, b, n)
def vr(a, b, n=5):
    o = [a]; x = a
    while x < b - 1e-6: nx = min(math.floor(x + 1e-6) + 1, b); k = max(1, round(n * (nx - x))); o += list(np.linspace(x, nx, k + 1)[1:]); x = nx
    return o
def skin(z0, z1, v0, v1, n, mat=PAINT, t=.028, two=True, m=5, lift=0, shape=None):
    V, F = grid(lambda z, v: body(z, v) if shape is None else shape(z, v), zr(z0, z1, n), vr(v0, v1, m))
    if lift: V = [(x + lift * (1 if x > .05 else 0) * (1 if v_is(x) else 1), y + lift, z) for x, y, z in V]
    if not two: return sheet(V, F, mat, t, (0, .4, (z0 + z1) / 2))
    return [sheet(V, F, mat, t, (0, .4, (z0 + z1) / 2)), sheet([(-x, y, z) for x, y, z in V], [f[::-1] for f in F], mat, t, (0, .4, (z0 + z1) / 2))]
def v_is(x): return True
def arch(z, r=.405): h = Hard(); h.rod((-1.4, .345, z), (1.4, .345, z), r, BLACK, seg=48, bevel=0); return tool(h)
def box(c, s, rot=None): h = Hard(); h.box(c, s, BLACK, 0, rot); return tool(h)

def roof_y(z): return float(crom([.92, .55, .18, -.20, -.55, -1.10, -1.75], [.752, .965, 1.118, 1.165, 1.150, 1.035, .893], z))
def roof_w(z): return float(crom([.92, .55, .18, -.20, -.55, -1.10, -1.75], [.80, .68, .575, .545, .54, .52, .50], z))
def base_w(z): return float(half(z)) - .105
def base_y(z): return float(crom(ZS, YF, z)) + .004
def glasshouse(z, v):
    """v 0 window sill .. 1 roof edge .. 2 middle"""
    w0, y0, w1, y1 = base_w(z), base_y(z), roof_w(z), roof_y(z); y0 = min(y0, y1)
    if v <= 1: return (w0 + (w1 - w0) * v + .018 * math.sin(v * math.pi), y0 + (y1 - y0) * v, z)
    t = v - 1; return (w1 * (1 - t), y1 + .016 * math.sin(t * math.pi / 2), z)

def wheel(x, z, s):
    """A tyre with tread, a ten-spoke rim, a brake disc and a caliper, around the axle at x."""
    h = Hard(); w = .145 if z > 0 else .165; r = RW
    prof = [(.225, -w), (.315, -w - .012), (r - .012, -w + .012), (r, -w + .045), (r, -.05), (r - .009, -.045), (r - .009, -.035), (r, -.03), (r, .03), (r - .009, .035), (r - .009, .045), (r, .05), (r, w - .045), (r - .012, w - .012), (.315, w + .012), (.225, w)]
    h.lathe(prof, RUBBER, 48, "x", (x, .345, z)); h.lathe([(.222, -w + .01), (.232, -w - .004), (.240, -w + .004), (.226, -w + .03), (.214, 0), (.226, w - .03), (.240, w - .004), (.232, w + .004), (.222, w - .01), (.205, w - .03), (.200, 0), (.205, -w + .03)], DARK, 48, "x", (x, .345, z), closed=True)
    for k in range(5):
        for d in (-11, 11):
            a = math.radians(k * 72 + d); b = math.radians(k * 72 + d * 1.7); p = lambda r, t, q: (x + s * q, .345 + r * math.sin(t), z + r * math.cos(t)); h.tube([p(.045, a, w * .55), p(.12, a, w * .66), p(.222, b, w * .80)], [.021, .017, .015], STEEL, 6, flat=.7)
    h.rod((x + s * w * .40, .345, z), (x + s * w * .74, .345, z), .052, STEEL, seg=20); h.rod((x + s * w * .74, .345, z), (x + s * w * .80, .345, z), .030, PAINT2, seg=16); h.rod((x + s * w * .1, .345, z), (x + s * w * .22, .345, z), .165, STEEL, seg=32)
    return h
def caliper(x, z, s): h = Hard(); h.box((x + s * .045, .345 + .125, z - .05), (.07, .075, .15), PAINT2, .012, (20, 0, 0)); return h

def Supercar():
    it = Ride("Supercar", "WEDGE SUPERCAR", 5.0, colors=["Orange", "Black"]); ar, af = arch(WR, .415), arch(WF, .385)
    # ---- the tub: floor, cabin, wheel wells, axles, dash and seats
    h = Hard(); h.box((0, .165, -.02), (1.66, .05, 4.05), DARK, .01); h.box((0, .24, -2.02), (1.3, .20, .30), BLACK, .02); [h.box((s * .70, .22, .15), (.30, .17, 1.75), DARK, .02) for s in (1, -1)]; h.box((0, .29, .15), (.26, .24, 1.6), BLACK, .03)
    h.box((0, .47, -.66), (1.62, .62, .06), BLACK, .01); h.box((0, .44, .95), (1.60, .52, .05), BLACK, .01)
    for z in (WF, WR): h.rod((-.78, .345, z), (.78, .345, z), .028, STEEL, seg=12); [h.rod((s * .58, .25, z + q), (s * .74, .335, z), .016, STEEL, seg=8) for s in (1, -1) for q in (-.14, .14)]; [h.tube([(s * .56 + .035 * math.cos(t), .36 + .004 * t, z + .11 + .035 * math.sin(t)) for t in np.linspace(0, 38, 90)], .007, YELLOW, 5) for s in (1, -1)]
    for z, r in ((WF, .41), (WR, .42)):        # dark wells, so you never see through the car
        for s in (1, -1): h.lathe([(r, -.20), (r, .17), (r - .012, .17), (r - .012, -.19), (0, -.19), (0, -.20)], BLACK, 28, "x", (s * .76, .345, z) , arc=(-92, 92)) if s > 0 else h.lathe([(r, .20), (r, -.17), (r - .012, -.17), (r - .012, .19), (0, .19), (0, .20)], BLACK, 28, "x", (s * .76, .345, z), arc=(-92, 92))
    tub = h.build("tub")
    it.add([tub, caliper(.80, WF, 1).build("c"), caliper(-.80, WF, -1).build("c"), caliper(.80, WR, 1).build("c"), caliper(-.80, WR, -1).build("c")], "Chassis", "CHASSIS", base=True)
    # ---- engine behind the seats
    h = Hard(); h.box((0, .47, -1.12), (.42, .28, .62), DARK, .03); h.box((0, .66, -1.12), (.16, .07, .58), STEEL, .02)
    for s in (1, -1):
        h.box((s * .20, .63, -1.12), (.17, .10, .60), PAINT2, .025, (0, 0, -s * 28)); [h.tube([(s * .07, .70, -1.36 + k * .12), (s * .14, .735, -1.36 + k * .12), (s * .22, .69, -1.36 + k * .12)], .020, STEEL, 8) for k in range(5)]; [h.tube([(s * .27, .55, -1.36 + k * .12), (s * .36, .46, -1.38 + k * .11), (s * .34, .36, -1.5)], .018, COPPER, 8) for k in range(5)]
    h.rod((0, .46, -1.44), (0, .46, -1.72), .13, DARK, r2=.09, seg=20); it.add(h, "Engine", "V10 ENGINE", [(.20, .40, -.82), (-.20, .40, -.82)], gadget=False, hot=False)
    # ---- seats
    def seat(x):
        h = Hard(); h.box((x, .27, -.02), (.44, .10, .48), LEATHER, .03, (6, 0, 0)); [h.box((x + s * .20, .31, -.02), (.07, .12, .46), BLACK, .03, (6, 0, 0)) for s in (1, -1)]; h.box((x, .57, -.38), (.42, .60, .09), LEATHER, .03, (-20, 0, 0)); [h.box((x + s * .195, .58, -.35), (.07, .52, .12), BLACK, .03, (-20, 0, 0)) for s in (1, -1)]; h.box((x, .895, -.50), (.22, .15, .07), BLACK, .025, (-16, 0, 0)); [h.box((x + s * .055, .60, -.325), (.035, .44, .03), PAINT, .008, (-20, 0, 0)) for s in (1, -1)]; return h
    it.add([seat(-.38), seat(.38)], "Seats", "SEATS", [(-.38, .24, .18), (.38, .24, .18)])
    # ---- dash
    V, F = grid(lambda x, v: (x, [.50, .70, .765, .745][v], [.56, .52, .66, .90][v] + .06 * abs(x)), np.linspace(-.78, .78, 17), range(4)); d = sheet(V, F, BLACK, .03, (0, .5, 1.2), .01); h = Hard(); h.box((-.38, .735, .60), (.34, .13, .05), BLACK, .02, (-18, 0, 0)); h.box((-.38, .738, .572), (.28, .095, .008), SCREEN, .002, (-18, 0, 0)); h.box((0, .60, .545), (.26, .17, .02), SCREEN, .004, (-10, 0, 0)); [h.rod((x, .705, .555), (x, .705, .530), .032, DARK, seg=18) for x in (-.06, .06)]
    for a in np.linspace(-120, 120, 13): r = math.radians(a + 90); h.box((-.38 + .040 * math.cos(r), .742 + .038 * math.sin(r), .565), (.004, .010, .004), LIGHTS if a < 80 else RED, 0, (-18, 0, a))
    h.box((-.49, .738, .566), (.045, .030, .004), GLOW, 0, (-18, 0, 0)); h.box((-.27, .738, .566), (.045, .030, .004), GLOW, 0, (-18, 0, 0)); h.box((0, .625, .533), (.20, .006, .003), GLOW, 0, (-10, 0, 0)); h.box((0, .585, .527), (.14, .006, .003), GLOW, 0, (-10, 0, 0)); h.rod((-.38, .67, .58), (-.38, .635, .42), .028, DARK, seg=14); h.box((0, .435, .18), (.20, .05, .50), DARK, .02); h.box((0, .47, .22), (.03, .06, .05), PAINT2, .01)
    it.add([d, h], "Dash", "DASHBOARD", [(.55, .55, .62), (-.55, .55, .62)], gadget=True, terminal=(.0, .60, .53))
    # ---- steering wheel: turned toward the driver
    R = .175; ax = A(0, .30, -1.) / math.hypot(.30, 1); C = A(-.38, .640, .405); up = A(0, 1, .30) / math.hypot(.30, 1); rt = A(1, 0, 0); h = Hard(); p = lambda a, r, q=0: C + (rt * math.cos(a) + up * math.sin(a)) * r + ax * q; T = np.linspace(0, 2 * math.pi, 41); sq = lambda a: R * (1 - .10 * max(0, -math.sin(a)) ** 6)
    V = []; h.tube([p(a, sq(a)) for a in T], .0165, LEATHER, 10); [h.tube([p(math.radians(a), .03), p(math.radians(a), R * .6, -.006), p(math.radians(a), R * .97)], [.022, .015, .014], DARK, 8, flat=.6) for a in (0, 180, 270)]; h.rod(C - ax * .02, C + ax * .022, .052, BLACK, seg=24); h.rod(C + ax * .022, C + ax * .026, .026, PAINT2, seg=6); h.tube([p(a, sq(a), .001) for a in np.linspace(math.radians(84), math.radians(96), 5)], .0175, PAINT, 10)
    it.add(h, "SteeringWheel", "STEERING WHEEL", [C - ax * .02], smooth=50); it.marks.update(wheel=C / 5, wheelAxis=ax, seat=A(-.38, .93, -.20) / 5)
    # ---- nose: bumper, splitter, big dark intakes, slanted lights
    nose = skin(1.77, 2.27, 0, 3, 8, m=4) + [skin(2.02, 2.27, 3, 5, 5, two=False, m=5)]; V, F = grid(lambda z, v: (-body(z, v)[0], *body(z, v)[1:]), zr(2.02, 2.27, 5), vr(3, 5, 5)); nose.append(sheet(V, F, PAINT, .028, (0, .3, 1.9)))
    V, F = grid(lambda x, v: (x, [.165, .22, .33, .402][v], 2.27 + [.0, .045, .03, 0][v] - .10 * (abs(x) / .68) ** 3), np.linspace(-.655, .655, 21), range(4)); front = sheet(V, F, PAINT, .03, (0, .3, 1.9), .006); cut(front, box((.40, .255, 2.25), (.40, .105, .4), (0, 0, 6)), box((-.40, .255, 2.25), (.40, .105, .4), (0, 0, -6)))
    nose = [cut(o, af) for o in nose]; h = Hard(); h.box((0, .25, 2.13), (1.25, .18, .05), BLACK, 0); [h.box((s * .40, .235 + k * .03, 2.20), (.40, .006, .06), BLACK, .001, (0, 0, s * 6)) for s in (1, -1) for k in range(3)]; h.box((0, .145, 2.19), (1.50, .018, .24), BLACK, .006); [h.box((s * .76, .175, 2.06), (.018, .07, .30), BLACK, .005, (0, -s * 12, 0)) for s in (1, -1)]; h.rod((0, .345, 2.292), (0, .345, 2.303), .030, PAINT2, seg=6)
    for s in (1, -1):        # three slanted light blades in a dark pocket
        pk = [(s * .50, .478, 2.095), (s * .80, .520, 1.985), (s * .875, .617, 1.72), (s * .66, .570, 1.90)]; n = A(s * .22, .9, .38); n = n / np.linalg.norm(n); V = [A(*q) + n * .010 for q in pk] + [A(*q) - n * .03 for q in pk]; h.put(V, [[0, 1, 2, 3], [7, 6, 5, 4]] + [[i, i + 4, (i + 1) % 4 + 4, (i + 1) % 4] for i in range(4)], BLACK)
        for k in range(3): a = A(*pk[0]) * (1 - .30 * k - .10) + A(*pk[1]) * (.30 * k + .10); b = A(*pk[3]) * (1 - .30 * k - .25) + A(*pk[2]) * (.30 * k + .25); h.tube([a + n * .015, (a + b) / 2 + n * .019, b + n * .015], .0085, LIGHTS, 6)
    it.add(nose + [front, h], "Nose", "FRONT BUMPER", [(.60, .46, 1.98), (-.60, .46, 1.98)], hot=True)
    # ---- hood with two creases and two vents
    V, F = grid(lambda z, x: (x * (float(half(z)) - .088), 0, z), zr(.875, 2.01, 15), np.linspace(-1, 1, 25))
    def hood(z, q): v = 5 - 2 * abs(q); x, y, _ = body(z, v); return (math.copysign(x, q) if q else 0, y + .002, z)
    V, F = grid(hood, zr(.875, 2.01, 15), [-1, -.9, -.8, -.7, -.6, -.5, -.42, -.34, -.25, -.12, 0, .12, .25, .34, .42, .5, .6, .7, .8, .9, 1]); o = sheet(V, F, PAINT, .028, (0, .2, 1.4)); cut(o, box((.30, .66, 1.42), (.20, .4, .30), (0, 10, 0)), box((-.30, .66, 1.42), (.20, .4, .30), (0, -10, 0))); h = Hard(); [h.box((s * .30, .600, 1.42), (.26, .01, .36), BLACK, 0, (8, s * 10, 0)) for s in (1, -1)]; [h.box((s * .30, .628 - .008 * k, 1.34 + k * .075), (.20, .008, .055), BLACK, .002, (-22, s * 10, 0)) for s in (1, -1) for k in range(3)]
    it.add([o, h], "Hood", "HOOD", [(.45, .715, .95), (-.45, .715, .95)], hot=True)
    # ---- front fenders
    for s, n in ((1, "R"), (-1, "L")):
        V, F = grid(lambda z, v: (s * body(z, v)[0], *body(z, v)[1:]), zr(.875, 1.755, 15), vr(0, 3, 5)); o = cut(sheet(V, F, PAINT, .028, (0, .4, 1.3)), af); h = Hard(); h.lathe([(.376, -.012), (.402, -.012), (.402, .012), (.376, .012)], BLACK, 40, "x", (s * .955, .345, WF), closed=True, arc=(-98, 98)); [h.box((s * .965, .34 + k * .045, .925), (.03, .012, .07), BLACK, .003, (0, 0, s * 20)) for k in range(4)]
        it.add([o, h], "Fender" + n, ("RIGHT" if s > 0 else "LEFT") + " FENDER", [(s * .90, .66, .95)], hot=True)
    # ---- doors: from the sill to the window, with the glass as its own part on the driver's side
    for s, n in ((1, "R"), (-1, "L")):
        V, F = grid(lambda z, v: (s * body(z, v)[0], *body(z, v)[1:]), zr(-.545, .855, 15), vr(.9, 2.93, 6)); o = sheet(V, F, PAINT, .05, (0, .4, .2)); h = Hard()
        for q, (w, y) in enumerate(((.060, .46), (.045, .34))): h.box((s * .880, y, .12), (.03, w, 1.05), BLACK if q else LEATHER, .012)
        h.box((s * .850, .565, .16), (.07, .045, .62), LEATHER, .015); h.box((s * .872, .70, .15), (.03, .07, 1.2), BLACK, .01); h.box((s * .958, .665, -.33), (.02, .025, .17), BLACK, .006, (0, 0, s * 22)); h.rod((s * .855, .52, .46), (s * .842, .52, .46), .075, DARK, seg=24)
        h.tube([(s * .90, .765, .74), (s * 1.02, .80, .72)], .014, BLACK, 8); h.box((s * 1.085, .825, .70), (.17, .095, .07), PAINT, .025, (0, s * 10, 0)); h.box((s * 1.085, .825, .663), (.145, .072, .004), STEEL, .002, (0, s * 10, 0))
        it.add([o, h], "Door" + n, ("RIGHT" if s > 0 else "LEFT") + " DOOR", [(s * .94, .60, .80), (s * .94, .32, .80)], hot=True)
        V, F = grid(lambda z, v: (s * (glasshouse(z, v)[0] - .012), glasshouse(z, v)[1] - .004 * 0, z), zr(-.50, .80, 11), np.linspace(.0, .93, 6)); o = sheet(V, F, WINDOW, .008, (0, .7, 0), 0); it.add(o, "Window" + n, ("RIGHT" if s > 0 else "LEFT") + " WINDOW", [(s * .84, .79, .30)])
    it.marks.update(windowButton=A(-.845, .595, .34) / 5, door=A(-1.0, .62, -.30) / 5)
    # ---- rear quarters with a deep side intake
    for s, n in ((1, "R"), (-1, "L")):
        V, F = grid(lambda z, v: (s * body(z, v)[0], *body(z, v)[1:]), zr(-2.20, -.565, 24), vr(0, 3.55, 5)); o = sheet(V, F, PAINT, .03, (0, .4, -1.4)); cut(o, ar, box((s * .98, .50, -.74), (.30, .30, .26), (0, 0, s * 8))); h = Hard(); h.box((s * .84, .50, -.76), (.02, .34, .30), BLACK, 0, (0, s * 25, 0)); [h.box((s * .925, .41 + k * .065, -.73), (.07, .010, .24), BLACK, .002, (0, 0, s * 12)) for k in range(4)]; h.lathe([(.405, -.014), (.437, -.014), (.437, .014), (.405, .014)], BLACK, 40, "x", (s * .985, .345, WR), closed=True, arc=(-98, 98))
        it.add([o, h], "Quarter" + n, ("RIGHT" if s > 0 else "LEFT") + " REAR PANEL", [(s * .80, .82, -.70), (s * .80, .82, -1.9)], hot=True)
    h = Hard(); h.box((.90, .22, .12), (.09, .12, 1.72), BLACK, .02); h.box((-.90, .22, .12), (.09, .12, 1.72), BLACK, .02); [h.box((s * .955, .165, .12), (.07, .015, 1.72), PAINT2, .004) for s in (1, -1)]; it.add(h, "Skirts", "SIDE SKIRTS", [(.90, .20, .85), (-.90, .20, .85)])
    # ---- roof with pillars, engine cover with slats
    V, F = grid(lambda z, x: (x * roof_w(z), roof_y(z) + .016 * (1 - x * x) + .003, z), zr(.16, -.56, 9), np.linspace(-1, 1, 15)); o = [sheet(V, F, PAINT, .035, (0, .5, -.2), .01)]
    h = Hard(); [h.tube([glasshouse_(z, .98, s) for z in np.linspace(.90, .12, 9)] + [glasshouse_(z, .99, s) for z in np.linspace(.0, -.56, 6)] + [glasshouse_(z, .99, s) for z in np.linspace(-.66, -1.6, 7)], .024, PAINT, 8, flat=1.2) for s in (1, -1)]; [h.tube([glasshouse_(-.53, v, s) for v in np.linspace(0, 1, 5)], .034, PAINT, 8) for s in (1, -1)]; h.box((0, 1.128, .10), (.16, .03, .05), BLACK, .01); h.box((0, 1.075, .17), (.21, .055, .02), BLACK, .008, (-15, 0, 0)); h.box((0, 1.075, .158), (.19, .042, .004), STEEL, .001, (-15, 0, 0)); it.add(o + [h], "Roof", "ROOF", [(.50, 1.13, .12), (-.50, 1.13, .12)], hot=True)
    V, F = grid(lambda z, x: (x * (roof_w(z) + .02) * (1 + .18 * (.9 - z) / .8), roof_y(z) + .020 * (1 - x * x) , z), zr(.92, .165, 10), np.linspace(-1, 1, 13)); it.add(sheet(V, F, WINDOW, .008, (0, .5, 0), 0), "Windshield", "WINDSHIELD", [(.0, .765, .93)])
    o = []
    for k in range(6): z = -.66 - k * .175; w = roof_w(z) - .02; h = Hard(); h.box((0, roof_y(z) - .018, z - .05), (w * 2, .016, .165), BLACK, .005, (13 - k * 1.2, 0, 0)); o.append(h)
    V, F = grid(lambda z, v: (glasshouse(z, v)[0], glasshouse(z, v)[1], z), zr(-.60, -1.72, 9), np.linspace(0, .97, 4)); V2, F2 = both(V, F); o.append(sheet(V[:], F, PAINT, .025, (0, .6, -1.1))); o.append(sheet([(-x, y, z) for x, y, z in V], [f[::-1] for f in F], PAINT, .025, (0, .6, -1.1)))
    V, F = grid(lambda z, x: (x * .58, body(z, 5)[1] + .003, z), zr(-1.68, -2.20, 6), np.linspace(-1, 1, 11)); o.append(sheet(V, F, PAINT, .028, (0, .4, -1.9))); it.add(o, "EngineCover", "ENGINE COVER", [(.45, .86, -1.75), (-.45, .86, -1.75)], hot=True)
    # ---- tail: light blades, mesh, diffuser, four exhausts
    V, F = grid(lambda x, v: (x, [.37, .50, .66, .835][v] + .012 * (1 - (x / .9) ** 2), -2.215 - [.03, .075, .055, 0][v] + .07 * (abs(x) / .92) ** 3), np.linspace(-.915, .915, 25), range(4)); o = sheet(V, F, PAINT, .03, (0, .5, -1.9), .006); cut(o, box((0, .60, -2.25), (1.42, .155, .5)))
    h = Hard(); h.box((0, .60, -2.17), (1.50, .20, .04), BLACK, 0); [h.box((0, .535 + .022 * k, -2.20), (1.40, .005, .03), DARK, 0) for k in range(7)]
    for s in (1, -1):
        for k in range(3): h.tube([(s * (.36 + .125 * k), .66, -2.235), (s * (.42 + .125 * k), .60, -2.25), (s * (.36 + .125 * k), .54, -2.235)], .010, "GemRed", 6)
    h.box((0, .27, -2.12), (1.42, .20, .26), BLACK, .02, (-14, 0, 0)); [h.box((x, .235, -2.18), (.016, .17, .34), BLACK, .004, (-14, 0, 0)) for x in (-.55, -.33, -.11, .11, .33, .55)]
    for x in (-.155, -.055, .055, .155): h.lathe([(.030, 0), (.046, 0), (.048, .01), (.048, .12), (.030, .12)], STEEL, 20, "z", (x, .435, -2.36), closed=True); h.rod((x, .435, -2.31), (x, .435, -2.30), .031, "Void", seg=16)
    it.add([o, h], "Tail", "REAR BUMPER", [(.85, .70, -2.12), (-.85, .70, -2.12)], hot=True)
    h = Hard(); N = 21; W = lambda t: (t * .90, 1.03 - .03 * abs(t) ** 3, -2.06 - .06 * abs(t) ** 2); [h.put([A(*W(t)) + A(0, y, z) for t in np.linspace(-1, 1, N) for y, z in ((.0, .13), (.020, .06), (.026, -.06), (.045, -.13), (.030, -.13), (.004, -.02))], [[i * 6 + j, i * 6 + (j + 1) % 6, (i + 1) * 6 + (j + 1) % 6, (i + 1) * 6 + j] for i in range(N - 1) for j in range(6)] + [[0, 1, 2, 3, 4, 5][::-1], [(N - 1) * 6 + j for j in range(6)]], PAINT2)]
    for s in (1, -1): h.box((s * .90, 1.01, -2.12), (.016, .13, .30), PAINT2, .006); h.box((s * .52, .94, -2.07), (.022, .17, .13), BLACK, .006, (-12, 0, s * 8))
    it.add(h, "Wing", "REAR WING", [(.52, .87, -2.05), (-.52, .87, -2.05)], hot=True)
    for z, a in ((WF, "F"), (WR, "B")):
        for s, n in ((1, "R"), (-1, "L")): it.add(wheel(s * .845, z, s), "Wheel" + a + n, ("FRONT" if a == "F" else "REAR") + (" RIGHT" if s > 0 else " LEFT") + " WHEEL", [(s * .74, .345, z)], smooth=40)
    it.d["wires"] = [("Dash", "Battery")]; h = Hard(); h.box((.42, .46, 1.35), (.26, .18, .19), BLACK, .015); h.box((.42, .555, 1.35), (.24, .015, .17), RED, .004); [h.rod((.42 + q, .56, 1.35), (.42 + q, .59, 1.35), .014, STEEL if q > 0 else COPPER, seg=10) for q in (-.08, .08)]; it.add(h, "Battery", "CAR BATTERY", gadget=True, terminal=(.42, .60, 1.35))
    for o in [o for o in bpy.data.objects if o.name.startswith("tool")]: bpy.data.objects.remove(o)
    it.done()
def glasshouse_(z, v, s): p = glasshouse(z, v); return (s * p[0], p[1], p[2])


# ---------------------------------------------------------------- shared by the two aircraft
def shell(f, us, a0, a1, n, mat, t=.03, cuts=(), inside=(0, 1, 0), bevel=.008):
    """A panel of a round body. f(z) gives the middle height, half width, half height and how square it is; angle 0 is straight up, positive to the right."""
    def P(z, a): y, w, h, e = f(z); c, s_ = math.cos(math.radians(a)), math.sin(math.radians(a)); q = 2 / e; return (w * math.copysign(abs(s_) ** q, s_), y + h * math.copysign(abs(c) ** q, c), z)
    V, F = grid(P, us, np.linspace(a0, a1, n)); o = sheet(V, F, mat, t, inside, bevel); return cut(o, *cuts) if cuts else o
def foil(h, pts, mat, color=(1, 1, 1)):
    """A wing: a list of (leading edge point, chord, thickness, direction of thickness)."""
    prof = [(0, 0), (.06, .5), (.25, .95), (.5, .85), (.8, .35), (1, .03), (.8, -.25), (.5, -.6), (.25, -.7), (.06, -.42)]; V = []
    for p, c, t, up in pts: V += [A(*p) + A(0, 0, -c * u) + A(*up) * t * w for u, w in prof]
    n = len(prof); return h.put(V, [[i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j] for i in range(len(pts) - 1) for j in range(n)] + [list(range(n))[::-1], [(len(pts) - 1) * n + j for j in range(n)]], mat, color)
def seatat(x, y, z, mat=LEATHER):
    h = Hard(); h.box((x, y + .05, z), (.46, .10, .48), mat, .03); h.box((x, y + .40, z - .27), (.44, .66, .09), mat, .03, (-10, 0, 0)); h.box((x, y + .80, z - .345), (.24, .16, .08), BLACK, .03, (-10, 0, 0)); [h.box((x + s * .10, y + .42, z - .215), (.045, .58, .015), RED, .004, (-10, 0, 0)) for s in (1, -1)]; h.box((x, y - .10, z), (.34, .22, .36), DARK, .02); return h
def stick(c):
    h = Hard(); x, y, z = c; h.lathe([(.055, 0), (.045, .04), (.028, .07), (.022, .08), (0, .08)], RUBBER, 18, "y", (x, y, z)); h.tube([(x, y + .06, z), (x, y + .20, z), (x, y + .30, z - .02)], .014, DARK, 10); h.tube([(x, y + .28, z - .016), (x, y + .36, z - .028), (x, y + .43, z - .026)], [.022, .025, .021], BLACK, 12); h.rod((x, y + .425, z - .03), (x, y + .447, z - .03), .010, RED, seg=12); h.box((x, y + .37, z + .004), (.016, .035, .014), RED, .003); return h
def dials(h, pts, r, tilt):
    for k, (x, y, z) in enumerate(pts):
        n = A(*(rotm((tilt, 0, 0)) @ A(0, 0, -1))); c = A(x, y, z); h.rod(c, c + n * .012, r, DARK, seg=24); h.rod(c + n * .010, c + n * .0135, r * .86, SCREEN, seg=24); a = .7 + k * 1.3; u = A(*(rotm((tilt, 0, 0)) @ A(math.cos(a), math.sin(a), 0))); h.tube([c + n * .015, c + n * .015 + u * r * .7], .0035, [GREEN, RED, GLOW][k % 3], 5)

# ---------------------------------------------------------------- the helicopter: 8 m long, nose is +z
HF = lambda z: tuple(float(crom([2.05, 1.95, 1.55, .9, .1, -.7, -1.35, -1.75], q, z)) for q in ([.95, .96, 1.02, 1.10, 1.14, 1.20, 1.32, 1.40], [.03, .26, .58, .74, .77, .72, .48, .25], [.03, .24, .52, .68, .72, .62, .40, .24], [2, 2.1, 2.2, 2.5, 2.7, 2.6, 2.3, 2]))
TF = lambda z: tuple(float(crom([-1.70, -3.2, -4.7], q, z)) for q in ([1.41, 1.48, 1.56], [.245, .165, .10], [.235, .165, .11], [2, 2, 2]))
def Helicopter():
    it = Ride("Helicopter", "HELICOPTER", 8.6, colors=["Blue", "Gold"]); IN = (0, 1.1, 0)
    h = Hard(); h.box((0, .50, .35), (1.15, .06, 2.1), DARK, .02); [h.box((s * .36, .44, .1), (.08, .09, 2.5), DARK, .01) for s in (1, -1)]; h.box((0, .95, -.62), (1.20, .95, .05), BLACK, .02)
    low = [shell(HF, zr(1.98, -1.74, 24), 112, 248, 17, PAINT2, .03, inside=IN)]; it.add([h] + low, "Hull", "HULL", base=True)
    # nose ring, sides and doors with a big open window, roof
    glass = lambda z, a: 1
    for s, n in ((1, "R"), (-1, "L")):
        a0, a1 = (88, 113) if s > 0 else (-113, -88); nose = shell(HF, zr(1.98, .86, 10), a0, a1, 6, PAINT, .03, inside=IN); back = shell(HF, zr(-.40, -1.74, 10), *((20, 113) if s > 0 else (-113, -20)), 14, PAINT, .03, inside=IN); h = Hard(); [h.box((s * .665, 1.16 + .045 * k, -.95), (.10, .012, .36), BLACK, .003, (0, s * 14, 0)) for k in range(5)]; it.add([nose, back, h], "Side" + n, ("RIGHT" if s > 0 else "LEFT") + " SIDE", [(s * .60, 1.05, -.75), (s * .62, .95, 1.2)], hot=True)
        d = shell(HF, zr(.84, -.38, 10), a0, a1, 6, PAINT, .045, inside=IN); h = Hard(); R_ = lambda z, a: (lambda y, w, k, e: (s * w * abs(math.sin(math.radians(a))) ** (2 / e), y + k * math.copysign(abs(math.cos(math.radians(a))) ** (2 / e), math.cos(math.radians(a))), z))(*HF(z)); [h.tube([R_(z, a) for a in np.linspace(38, 90, 8)], .022, PAINT, 8) for z in (.83, -.37)]; h.tube([R_(z, 38) for z in np.linspace(.83, -.37, 8)], .022, PAINT, 8); h.box((s * .775, 1.02, -.18), (.03, .03, .16), BLACK, .008); it.add([d, h], "Door" + n, ("RIGHT" if s > 0 else "LEFT") + " DOOR", [(s * .74, .98, .80)], hot=True)
    roof = shell(HF, zr(.40, -.95, 12), -36, 36, 13, PAINT, .035, inside=IN); h = Hard(); h.box((0, 1.98, -.42), (.52, .26, 1.15), PAINT, .09); h.box((0, 1.98, .16), (.36, .15, .04), BLACK, .02); [h.box((s * .262, 1.99, -.45), (.02, .12, .5), BLACK, .008) for s in (1, -1)]; [h.rod((s * .15, 1.97, -.95), (s * .17, 2.0, -1.20), .075, STEEL, r2=.085, seg=20) for s in (1, -1)]; [h.rod((s * .17, 2.0, -1.19), (s * .17, 2.0, -1.205), .066, "Void", seg=16) for s in (1, -1)]; it.add([roof, h], "EngineDeck", "ENGINE", [(.45, 1.72, .1), (-.45, 1.72, .1)], hot=True)
    wind = shell(HF, zr(1.99, .41, 14), -87, 87, 27, WINDOW, .010, inside=IN, bevel=0); it.add(wind, "Windshield", "WINDSHIELD", [(0, 1.45, 1.55)])
    h = Hard(); [h.tube([(s * HF(z)[1] * abs(math.sin(math.radians(a))) ** (2 / HF(z)[3]), HF(z)[0] + HF(z)[2] * math.cos(math.radians(a)) ** (2 / HF(z)[3]), z) for z in zr(1.985, .41, 14)], .017, PAINT, 8) for s, a in ((1, 45), (-1, 45), (1, 1))]; it.add(h, "Frame", "WINDOW FRAME", [(.0, 1.60, 1.35)])
    # cabin
    it.add([seatat(-.34, .68, .02), seatat(.34, .68, .02)], "Seats", "SEATS", [(-.34, .56, .2), (.34, .56, .2)]); h = Hard(); h.box((0, .80, 1.22), (.95, .32, .10), BLACK, .03, (-16, 0, 0)); h.box((0, .62, 1.10), (.24, .36, .30), BLACK, .03); dials(h, [(-.36 + .18 * k, .86, 1.165) for k in range(5)], .066, -16); dials(h, [(-.36 + .18 * k, .735, 1.20) for k in range(5)], .045, -16); h.box((0, .66, .945), (.18, .16, .01), SCREEN, .003); [h.box((x, .70 - .04 * k, .938), (.03, .010, .006), [GREEN, YELLOW, RED][k], 0) for x in (-.05, 0, .05) for k in range(3)]; it.add(h, "Panel", "FLIGHT PANEL", gadget=True, terminal=(0, .60, .94))
    it.add(stick((-.34, .53, .56)), "Stick", "FLIGHT STICK", [(-.34, .55, .60)], smooth=45); h = Hard(); h.box((-.62, .58, .10), (.06, .08, .30), DARK, .015); h.tube([(-.62, .60, -.02), (-.62, .72, .16), (-.62, .80, .30)], .016, DARK, 10); h.tube([(-.62, .78, .255), (-.62, .84, .39)], .024, BLACK, 12); it.add(h, "Lever", "LIFT LEVER", [(-.62, .58, .22)], smooth=45)
    # tail
    tail = shell(TF, zr(-1.70, -4.7, 14), -180, 180, 25, PAINT, .02, inside=(0, 1.5, -3)); h = Hard(); foil(h, [((0, 1.55, -4.22), .62, .045, (1, 0, 0)), ((0, 2.45, -4.72), .36, .03, (1, 0, 0))], PAINT); foil(h, [((0, 1.45, -4.35), .42, .035, (1, 0, 0)), ((0, 1.02, -4.62), .24, .025, (1, 0, 0))], PAINT2); foil(h, [((-.72, 1.52, -3.72), .26, .022, (0, 1, 0)), ((0, 1.52, -3.60), .36, .03, (0, 1, 0)), ((.72, 1.52, -3.72), .26, .022, (0, 1, 0))], PAINT2); h.rod((0, 2.47, -4.95), (0, 2.50, -4.95), .03, "GemRed", seg=12); h.rod((.02, 1.62, -4.62), (.18, 1.62, -4.62), .05, DARK, seg=16); it.add([tail, h], "TailBoom", "TAIL", [(.15, 1.55, -1.76), (-.15, 1.55, -1.76)], hot=True)
    def blade_(h, a, r0, r1, c, axis, C, mat, tip):
        u = A(0, math.cos(a), math.sin(a)) if axis == "x" else A(math.cos(a), 0, math.sin(a)); n = A(1, 0, 0) if axis == "x" else A(0, 1, 0); w = np.cross(n, u); sec = [(0, .0), (.25, .5), (.55, .35), (1, 0), (.55, -.25), (.25, -.3)]
        for (q0, q1, m) in ((r0, r0 + (r1 - r0) * .9, mat), (r0 + (r1 - r0) * .9, r1, tip)): h.put([A(*C) + u * q + w * (c * (x - .3)) + n * (y * c * .16 + .05 * (q / r1) ** 2 * (axis != "x")) for q in (q0, q1) for x, y in sec], [[i, (i + 1) % 6, 6 + (i + 1) % 6, 6 + i] for i in range(6)] + [[5, 4, 3, 2, 1, 0], [6, 7, 8, 9, 10, 11]], m)
    h = Hard(); C = (0, 2.34, -.38); h.rod((0, 2.05, -.38), (0, 2.40, -.38), .045, STEEL, seg=16); h.rod((0, 2.28, -.38), (0, 2.40, -.38), .13, DARK, seg=24); h.rod((0, 2.14, -.38), (0, 2.17, -.38), .12, STEEL, seg=24)
    for k in range(4): a = k * math.pi / 2; u = A(math.cos(a), 0, math.sin(a)); h.box(A(*C) + u * .24, (.30, .05, .09), STEEL, .01, (0, -math.degrees(a), 0)); h.rod(A(0, 2.17, -.38) + u * .11, A(*C) + u * .26 + A(0, -.03, 0), .010, STEEL, seg=8); blade_(h, a, .34, 3.55, .24, "y", C, BLACK, YELLOW)
    it.add(h, "Rotor", "MAIN ROTOR", [(.05, 2.10, -.38)]); h = Hard(); T = (.20, 1.62, -4.62); h.rod((.14, 1.62, -4.62), (.26, 1.62, -4.62), .06, DARK, seg=18); [blade_(h, k * math.pi / 2, .05, .56, .11, "x", T, BLACK, RED) for k in range(4)]; it.add(h, "TailRotor", "TAIL ROTOR", [(.14, 1.66, -4.62)])
    h = Hard()
    for s in (1, -1): h.tube([(s * .92, .06, -1.35), (s * .92, .045, 0), (s * .92, .05, 1.35), (s * .92, .16, 1.70), (s * .92, .27, 1.84)], .038, DARK, 12); [h.tube([(s * .92, .07, z), (s * .80, .36, z), (s * .42, .50, z), (0, .50, z)], .028, STEEL, 10) for z in (.85, -.65)]; h.box((s * .96, .20, .1), (.16, .022, .9), DARK, .006)
    it.add(h, "Skids", "LANDING SKIDS", [(.45, .49, .85), (-.45, .49, -.65)], hot=True); h = Hard(); h.box((.0, .62, -.45), (.30, .20, .22), BLACK, .02); h.box((0, .725, -.45), (.28, .015, .20), YELLOW, .004); it.add(h, "Battery", "BATTERY", gadget=True, terminal=(0, .75, -.45)); it.d["wires"] = [("Panel", "Battery")]
    it.marks.update(seat=A(-.34, 1.36, .12) / it.k, stick=A(-.34, .56, .56) / it.k, lever=A(-.62, .60, -.02) / it.k, door=A(-.80, 1.02, -.1) / it.k, rotor=A(*C) / it.k, tail=A(*T) / it.k); it.done()

# ---------------------------------------------------------------- the jet: 9.5 m long
JF = lambda z: tuple(float(crom([5.0, 4.6, 3.6, 2.6, 1.4, 0, -1.6, -3.2, -4.3], q, z)) for q in ([1.28, 1.29, 1.33, 1.38, 1.40, 1.40, 1.40, 1.42, 1.44], [.02, .12, .30, .42, .52, .60, .62, .58, .46], [.02, .10, .24, .34, .40, .42, .42, .40, .36], [2, 2, 2.1, 2.3, 2.5, 2.7, 2.7, 2.5, 2.1]))
def canopy(z): return float(crom([3.15, 2.7, 2.1, 1.4, .7, .25], [1.66, 1.95, 2.17, 2.20, 2.06, 1.86], z)), float(crom([3.15, 2.7, 2.1, 1.4, .7, .25], [.06, .24, .33, .35, .30, .10], z))
def Jet():
    it = Ride("Jet", "SKY JET", 10.5, colors=["Silver", "Red"]); IN = (0, 1.35, 0); hole = box((0, 1.85, 1.68), (.66, .9, 2.55))
    h = Hard(); h.box((0, 1.06, 1.7), (.62, .04, 2.5), DARK, .01); [h.box((s * .335, 1.38, 1.68), (.03, .62, 2.55), BLACK, .01) for s in (1, -1)]; h.box((0, 1.40, .42), (.62, .66, .04), BLACK, .01)
    it.add([shell(JF, zr(2.95, -4.25, 26), 100, 260, 17, PAINT, .03, inside=IN), h], "Belly", "BELLY", base=True)
    it.add([shell(JF, zr(4.99, 2.99, 14), -180, 180, 27, PAINT, .03, inside=(0, 1.32, 3.6)), Hard().rod((0, 1.28, 4.97), (0, 1.28, 5.45), .012, DARK, r2=.005, seg=10)], "Nose", "NOSE CONE", [(.30, 1.5, 3.02), (-.30, 1.5, 3.02)], hot=True)
    it.add(shell(JF, zr(2.95, -4.25, 26), -99, 99, 23, PAINT, .03, (hole,), IN), "Body", "MAIN BODY", [(.45, 1.55, 2.4), (-.45, 1.55, 2.4)], hot=True)
    def CP(z, v): y, w = canopy(z); b = JF(z)[0] + JF(z)[2] - .05; t = v * math.pi; return (w * math.cos(t) * -1, b + (y - b) * max(0, math.sin(t)) ** .8, z)
    V, F = grid(CP, zr(3.13, .27, 20), np.linspace(.0, 1, 19)); it.add(sheet(V, F, WINDOW, .010, (0, 1.6, 1.6), 0), "Canopy", "CANOPY", [(0, 1.90, 2.86)]); h = Hard(); [h.tube([CP(z, v) for v in np.linspace(0, 1, 15)], .020, PAINT, 8) for z in (2.35, .55)]; [h.tube([CP(z, v) for z in zr(3.10, .30, 16)], .020, PAINT, 8) for v in (0, 1)]; it.add(h, "CanopyFrame", "CANOPY FRAME", [(.25, 1.76, 2.35)])
    # air intakes, wings, tail
    for s, n in ((1, "R"), (-1, "L")):
        V, F = grid(lambda z, a: (s * (.66 + .24 * math.copysign(abs(math.cos(a)) ** .6, math.cos(a)) * (1 if z > -1 else max(.2, 1 - (-1 - z) / 3))), 1.34 + .30 * math.copysign(abs(math.sin(a)) ** .6, math.sin(a)) * (1 if z > -1 else max(.3, 1 - (-1 - z) / 3.4)), z + .16 * math.sin(a) * (z > 1.2)), zr(1.30, -3.6, 14), np.linspace(0, 2 * math.pi, 25)); o = sheet(V, F, PAINT, .03, (s * .66, 1.34, -1)); h = Hard(); h.box((s * .66, 1.34, .9), (.40, .52, .04), "Void", 0); it.add([o, h], "Intake" + n, ("RIGHT" if s > 0 else "LEFT") + " AIR INTAKE", [(s * .55, 1.66, .9)], hot=True)
        h = Hard(); U = (0, 1, 0); foil(h, [((s * .70, 1.33, .75), 3.35, .10, U), ((s * 1.5, 1.31, -.05), 2.35, .07, U), ((s * 3.3, 1.27, -1.75), .75, .035, U)], PAINT); foil(h, [((s * .55, 1.50, 2.15), .95, .035, U), ((s * 1.25, 1.52, 1.62), .36, .018, U)], PAINT2); foil(h, [((s * 1.95, 1.305, -.53), 1.97, .066, U), ((s * 2.25, 1.298, -.81), 1.71, .060, U)], PAINT2); h.rod((s * 3.34, 1.27, -1.55), (s * 3.34, 1.27, -2.75), .05, DARK, r2=.03, seg=14); h.rod((s * 3.34, 1.27, -1.55), (s * 3.34, 1.27, -1.25), .05, PAINT2, r2=.008, seg=14); h.rod((s * 3.385, 1.27, -1.9), (s * 3.40, 1.27, -1.9), .025, "GemRed" if s < 0 else "GemGreen", seg=10); it.add(h, "Wing" + n, ("RIGHT" if s > 0 else "LEFT") + " WING", [(s * .80, 1.42, .2), (s * .80, 1.42, -1.8)], hot=True)
        h = Hard(); k = A(s * .94, .34, 0); foil(h, [((s * .46, 1.72, -2.55), 1.65, .06, k), ((s * .82, 2.72, -3.50), .78, .03, k)], PAINT); foil(h, [((s * .735, 2.49, -3.28), .98, .037, k), ((s * .785, 2.63, -3.41), .86, .034, k)], PAINT2); foil(h, [((s * .55, 1.42, -3.35), 1.05, .04, U), ((s * 1.60, 1.40, -4.05), .50, .02, U)], PAINT); it.add(h, "Tail" + n, ("RIGHT" if s > 0 else "LEFT") + " TAIL FIN", [(s * .50, 1.76, -2.9)], hot=True)
        h = Hard(); C = (s * .24, 1.43, 0); h.lathe([(.235, -4.05), (.25, -4.05), (.245, -4.35), (.19, -4.78), (.175, -4.78), (.215, -4.35)], DARK, 28, "z", C, closed=True); [h.box((C[0] + .222 * math.cos(a), C[1] + .222 * math.sin(a), -4.55), (.012, .075, .42), STEEL, .003, (0, 0, math.degrees(a))) for a in np.linspace(0, 6.283, 15)[:-1]]; h.rod((C[0], C[1], -4.10), (C[0], C[1], -4.14), .22, "Ember", seg=24); ring(h, .08, .10, -4.20, .03, DARK, seg=20, at=C); it.add(h, "Engine" + n, ("RIGHT" if s > 0 else "LEFT") + " JET ENGINE", [(s * .24, 1.69, -4.1)])
    it.add(seatat(0, 1.20, 1.22, BLACK), "Seat", "PILOT SEAT", [(0, 1.10, 1.3)]); h = Hard(); h.box((0, 1.56, 2.12), (.60, .30, .10), BLACK, .03, (-14, 0, 0)); h.box((0, 1.42, 2.10), (.20, .42, .16), BLACK, .02); dials(h, [(-.20, 1.60, 2.06), (0, 1.62, 2.055), (.20, 1.60, 2.06)], .070, -14); h.box((0, 1.475, 2.085), (.20, .10, .01), SCREEN, .003, (-14, 0, 0)); [h.box((-.24 + .06 * k, 1.475, 2.085), (.030, .018, .012), [GREEN, YELLOW, RED, GREEN, YELLOW, RED, GREEN, RED, GREEN][k], 0, (-14, 0, 0)) for k in (0, 1, 7, 8)]; h.box((0, 1.76, 2.16), (.14, .10, .006), WINDOW, 0, (-30, 0, 0)); it.add(h, "Panel", "FLIGHT PANEL", gadget=True, terminal=(0, 1.44, 2.05))
    it.add(stick((0, 1.08, 1.70)), "Stick", "FLIGHT STICK", [(0, 1.10, 1.74)], smooth=45); h = Hard(); h.box((-.27, 1.30, 1.45), (.07, .10, .50), DARK, .015); h.tube([(-.27, 1.34, 1.40), (-.27, 1.44, 1.42)], .012, STEEL, 8); h.box((-.27, 1.46, 1.43), (.05, .05, .11), BLACK, .015); it.add(h, "Throttle", "THROTTLE", [(-.27, 1.27, 1.6)], smooth=45)
    h = Hard()
    for x, z, r in ((0, 3.05, .19), (.95, -.85, .25), (-.95, -.85, .25)): h.tube([(x * .86, 1.15, z), (x, .62, z), (x, r, z)], .045 if x else .035, STEEL, 12); h.tube([(x * .8, 1.10, z + .45), (x, .55, z)], .02, STEEL, 8); w = .075 if x else .05; h.lathe([(.06, -w), (r - .02, -w), (r, -w * .6), (r, w * .6), (r - .02, w), (.06, w)], RUBBER, 28, "x", (x + (.11 if x > 0 else -.11 if x < 0 else 0), r, z)); h.lathe([(0, -w - .004), (r * .6, -w - .004), (r * .62, 0), (r * .6, w + .004), (0, w + .004)], STEEL, 20, "x", (x + (.11 if x > 0 else -.11 if x < 0 else 0), r, z))
    it.add(h, "Gear", "LANDING GEAR", [(.90, 1.05, -.85), (-.90, 1.05, -.85)], hot=True); h = Hard(); h.box((0, 1.20, .68), (.26, .16, .20), BLACK, .015); h.box((0, 1.285, .68), (.24, .015, .18), RED, .004); it.add(h, "Battery", "BATTERY", gadget=True, terminal=(0, 1.31, .68)); it.d["wires"] = [("Panel", "Battery")]
    it.marks.update(seat=A(0, 1.90, 1.32) / it.k, stick=A(0, 1.11, 1.70) / it.k, lever=A(-.27, 1.34, 1.40) / it.k, door=A(-.60, 1.75, 1.5) / it.k, jetR=A(.24, 1.43, -4.78) / it.k, jetL=A(-.24, 1.43, -4.78) / it.k)
    for o in [o for o in bpy.data.objects if o.name.startswith("tool")]: bpy.data.objects.remove(o)
    it.done()

ALL = [Supercar, Helicopter, Jet]
IT.LOOK.update(Window=(.05, .07, .09, 0, .05), Yellow=(.75, .50, .03, 0, .4), Green=(.05, .35, .10, 0, .4), Screen=(.01, .02, .03, 0, .3), LightStrip=(1, 1, 1, 0, .3), GemRed=(1, .05, .03, 0, .2))
def shots(name, colors):
    """Three renders from around it."""
    from mathutils import Vector
    look(colors)
    for m in bpy.data.materials:
        p = m.node_tree.nodes.get("Principled BSDF")
        if m.name in ("LightStrip", "GemRed", "Glow"): p.inputs["Emission Color"].default_value = (*IT.LOOK[m.name][:3], 1); p.inputs["Emission Strength"].default_value = 4
        if m.name == "Window": p.inputs["Alpha"].default_value = .35
    sc = bpy.context.scene; obs = [o for o in bpy.data.objects if o.type == "MESH"]; pts = np.concatenate([np.array([(o.matrix_world @ v.co)[:] for v in o.data.vertices]) for o in obs]); c = (pts.min(0) + pts.max(0)) / 2; r = np.linalg.norm(pts - c, axis=1).max()
    for v, e, s, k in (((2, 2.5, 2.5), 32, 1.2, (1, .95, .88)), ((-2.5, 1, 1.5), 20, 1.5, (.75, .85, 1)), ((0, 2.5, -3), 30, 1, (1, .9, .8))):
        l = bpy.data.objects.new("l", bpy.data.lights.new("l", "AREA")); l.data.energy = e * r * r * 9; l.data.size = s * r * 2; l.data.color = k; sc.collection.objects.link(l); l.location = Vector(c) + Vector(conv(A(*v))) * r * 1.3; l.rotation_euler = (Vector(c) - l.location).to_track_quat("-Z", "Y").to_euler()
    w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.12, .13, .15, 1); sc.world = w; sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = int(os.environ.get("IRON_SAMPLES", "8")); sc.cycles.max_bounces = 4; sc.cycles.use_denoising = True; sc.view_settings.look = "AgX - Medium High Contrast"; k = int(os.environ.get("IRON_PX", "640")); sc.render.resolution_x = k; sc.render.resolution_y = k * 5 // 8
    for n, v in (("a", (1.1, .45, 1.5)), ("b", (-1.3, .6, -1.5)), ("c", (-1.9, .25, .1))):
        d = Vector(conv(A(*v))).normalized(); cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); cam.data.lens = 60; cam.location = Vector(c) + d * r * 3.9; cam.rotation_euler = d.to_track_quat("Z", "Y").to_euler(); sc.camera = cam; sc.render.filepath = os.path.normpath(os.path.join(HERE, "..", "Shots", f"ride_{name}_{n}.png")); bpy.ops.render.render(write_still=True)
if __name__ == "__main__":
    want = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for f in ALL:
        if want and f.__name__ not in want: continue
        reset(); f(); d = json.load(open(os.path.join(INFO, f.__name__ + ".json")))
        for o in bpy.data.objects:
            if o.type == "MESH" and os.environ.get("IRON_COUNT"): print(o.name, sum(len(p.vertices) - 2 for p in o.data.polygons))
        if not os.environ.get("IRON_NOPIC"): shots(f.__name__, d["colors"])
