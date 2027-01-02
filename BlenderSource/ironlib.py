"""Shared tools for Iron Out's models. Everything is written in Unity's space (x right, y up, z forward, metres)."""
import bpy, bmesh, math, os
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, "..", "Assets", "Art", "Models"))
A = lambda *v: np.array(v, float)

def conv(v):
    v = np.asarray(v, float)
    return np.stack([-v[..., 0], -v[..., 2], v[..., 1]], -1)

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def material(name):
    return bpy.data.materials.get(name) or bpy.data.materials.new(name)

# ---------- distance fields ----------
def sphere(P, c, r): return np.linalg.norm(P - A(*c), axis=-1) - r
def rotm(e):
    x, y, z = np.radians(e)
    cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    return A([1,0,0],[0,cx,-sx],[0,sx,cx]) @ A([cy,0,sy],[0,1,0],[-sy,0,cy]) @ A([cz,-sz,0],[sz,cz,0],[0,0,1])
def ell(P, c, r, rot=None):
    q = P - A(*c)
    if rot is not None: q = q @ rotm(rot)
    r = A(*r)
    k0 = np.linalg.norm(q / r, axis=-1); k1 = np.linalg.norm(q / (r * r), axis=-1)
    return np.where(k1 > 1e-9, k0 * (k0 - 1) / np.maximum(k1, 1e-9), -r.min())
def cap(P, a, b, ra, rb=None):
    rb = ra if rb is None else rb
    a, b = A(*a), A(*b); ab = b - a
    t = np.clip(((P - a) @ ab) / (ab @ ab), 0, 1)
    return np.linalg.norm(P - a - t[..., None] * ab, axis=-1) - (ra + (rb - ra) * t)
def box(P, c, h, r=0.0, rot=None):
    q = P - A(*c)
    if rot is not None: q = q @ rotm(rot)
    q = np.abs(q) - (A(*h) - r)
    return np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(-1), 0) - r
def path(P, pts, rs):
    d = None
    for i in range(len(pts) - 1):
        e = cap(P, pts[i], pts[i + 1], rs[i], rs[i + 1]); d = e if d is None else np.minimum(d, e)
    return d
def mirror(P):
    Q = P.copy(); Q[..., 0] = np.abs(Q[..., 0]); return Q

class Sculpt:
    """Smoothly joins shapes, and blends their colors the same way."""
    def __init__(s, P): s.P = P; s.d = np.full(P.shape[:-1], 1e3); s.c = np.ones(P.shape[:-1] + (4,))
    def add(s, d, color=None, k=0.02):
        h = np.clip(0.5 + 0.5 * (s.d - d) / k, 0, 1)
        if color is not None:
            c = A(*(tuple(color) + (1,))[:4]); s.c = s.c * (1 - h[..., None]) + c * h[..., None]
        s.d = s.d * (1 - h) + d * h - k * h * (1 - h); return s
    def cut(s, d, color=None, k=0.01):
        h = np.clip(0.5 - 0.5 * (s.d + d) / k, 0, 1)
        if color is not None:
            c = A(*(tuple(color) + (1,))[:4]); s.c = s.c * (1 - h[..., None]) + c * h[..., None]
        s.d = s.d * (1 - h) - d * h + k * h * (1 - h); return s
    def paint(s, d, color, soft=0.01):
        h = np.clip(0.5 - d / soft, 0, 1)[..., None]; s.c = s.c * (1 - h) + A(*(tuple(color) + (1,))[:4]) * h; return s
    def res(s): return s.d, s.c

def wave(P, f, seed=0):
    """Cheap bumpy noise, about -1..1."""
    r = np.random.RandomState(seed); d = 0
    for i in range(7):
        v = r.normal(size=3); v /= np.linalg.norm(v); d = d + np.sin((P @ v) * f * (0.7 + 0.6 * r.rand()) + r.rand() * 6.28)
    return d / 4

def sculpt(name, fn, lo, hi, step, mat="Fur", ratio=1.0, pivot=(0, 0, 0), ao=0.03, keep=None):
    lo, hi = A(*lo), A(*hi)
    n = np.ceil((hi - lo) / step).astype(int) + 1
    ax = [lo[i] + np.arange(n[i]) * step for i in range(3)]
    # a rough pass first, then only the blocks the surface can pass through are worked out finely
    B = 4; m = -(-n // B); D = np.empty(n, np.float64)
    cen = np.stack(np.meshgrid(*[lo[i] + (np.arange(m[i]) * B + (B - 1) / 2) * step for i in range(3)], indexing="ij"), -1).reshape(-1, 3)
    R = np.concatenate([fn(cen[i:i + 60000])[0] for i in range(0, len(cen), 60000)]).reshape(m)
    D[...] = np.repeat(np.repeat(np.repeat(R, B, 0), B, 1), B, 2)[:n[0], :n[1], :n[2]]
    near = np.repeat(np.repeat(np.repeat(np.abs(R) < step * B * 1.9, B, 0), B, 1), B, 2)[:n[0], :n[1], :n[2]]
    J = np.argwhere(near); val = np.empty(len(J))
    for i in range(0, len(J), 60000): val[i:i + 60000] = fn(lo + J[i:i + 60000] * step)[0]
    D[near] = val
    S = D < 0
    if not S.any(): raise RuntimeError("nothing in " + name)
    corners = [(a, b, c) for a in (0, 1) for b in (0, 1) for c in (0, 1)]
    sl = lambda M, o: M[o[0]:n[0] - 1 + o[0], o[1]:n[1] - 1 + o[1], o[2]:n[2] - 1 + o[2]]
    cnt = sum(sl(S, o).astype(int) for o in corners); act = (cnt > 0) & (cnt < 8)
    I = np.argwhere(act); idx = np.full(act.shape, -1); idx[act] = np.arange(len(I))
    acc = np.zeros((len(I), 3)); num = np.zeros(len(I))
    for o in corners:
        for k in range(3):
            if o[k]: continue
            q = list(o); q[k] = 1
            d0 = sl(D, o)[act]; d1 = sl(D, q)[act]; m = (d0 < 0) != (d1 < 0)
            t = np.where(m, d0 / np.where(m, d0 - d1, 1), 0)
            p = np.tile(np.array(o, float), (len(I), 1)); p[:, k] = t
            acc += p * m[:, None]; num += m
    V = lo + (I + acc / num[:, None]) * step
    F = []
    for k in range(3):
        u, v = (k + 1) % 3, (k + 2) % 3
        s0 = [slice(1, -1)] * 3; s0[k] = slice(0, -1); s1 = list(s0); s1[k] = slice(1, None)
        a, b = S[tuple(s0)], S[tuple(s1)]
        E = np.argwhere(a != b); inside = a[a != b]
        off = np.zeros(3, int); off[u] = 1; off[v] = 1; E = E + off
        def cell(du, dv):
            c = E.copy(); c[:, u] -= du; c[:, v] -= dv; return idx[c[:, 0], c[:, 1], c[:, 2]]
        q = np.stack([cell(1, 1), cell(0, 1), cell(0, 0), cell(1, 0)], 1)
        q[~inside] = q[~inside][:, ::-1]; F.append(q)
    F = np.concatenate(F); F = F[(F >= 0).all(1)]
    def grad(V, e=step * 0.3):
        g = np.stack([fn(V + A(*[e * (i == j) for j in range(3)]))[0] - fn(V - A(*[e * (i == j) for j in range(3)]))[0] for i in range(3)], -1) / (2 * e)
        return g
    for _ in range(3):
        g = grad(V); d = fn(V)[0]; l = np.maximum((g * g).sum(-1), 0.2)
        mv = -d / l; V = V + g * np.clip(mv, -step * 0.5, step * 0.5)[:, None] * 0.8
    d, C = fn(V); C = C.copy()
    g = grad(V); N = g / np.maximum(np.linalg.norm(g, axis=-1, keepdims=True), 1e-6)
    occ = sum(np.clip(1 - fn(V + N * h)[0] / h, 0, 1) for h in (ao * .4, ao, ao * 2.2)) / 3
    C[:, :3] = np.clip(C[:, :3] * (1 - 0.75 * occ[:, None]), 0, 1)
    # space conversion flips handedness, so faces are turned round
    me = bpy.data.meshes.new(name); me.from_pydata(conv(V - A(*pivot)).tolist(), [], F[:, ::-1].tolist())
    col = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); col.data.foreach_set("color", C.astype(np.float32).ravel())
    me.materials.append(material(mat))
    ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob); ob.location = conv(A(*pivot))
    if ratio < 1:
        m = ob.modifiers.new("dec", "DECIMATE"); m.ratio = ratio
        if keep:      # spend more of the triangles where this shape is, such as the face
            w = np.clip(1 - keep(mirror(V)) / .02, 0, 1); g = ob.vertex_groups.new(name="k")
            for q in range(1, 6): g.add([int(x) for x in np.flatnonzero(np.round(w * 5) == q)], q / 5, "REPLACE")
            m.vertex_group = "k"; m.invert_vertex_group = True; m.vertex_group_factor = 1.5
        apply(ob); ob.vertex_groups.clear()
    finish(ob, smooth=180); return ob

# ---------- hard surfaces ----------
def apply(ob):
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    ob.modifiers.clear(); ob.data = me

def finish(ob, smooth=35):
    me = ob.data; n = len(me.polygons)
    me.polygons.foreach_set("use_smooth", [True] * n)
    if smooth < 180:
        bm = bmesh.new(); bm.from_mesh(me)
        for e in bm.edges: e.smooth = len(e.link_faces) != 2 or e.calc_face_angle(0) < math.radians(smooth)
        bm.to_mesh(me); bm.free()
    while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
    uv = me.uv_layers.new(name="UV")
    co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3) + np.array(ob.location)
    nor = np.empty(n * 3); me.polygons.foreach_get("normal", nor); nor = np.abs(nor.reshape(-1, 3))
    vi = np.empty(len(me.loops), int); me.loops.foreach_get("vertex_index", vi)
    tot = np.empty(n, int); me.polygons.foreach_get("loop_total", tot)
    dom = np.repeat(nor.argmax(1), tot); p = co[vi]
    U = np.where((dom == 0)[:, None], p[:, [1, 2]], np.where((dom == 1)[:, None], p[:, [0, 2]], p[:, [0, 1]]))
    uv.data.foreach_set("uv", U.astype(np.float32).ravel())

class Hard:
    """Collects boxes, rods and turned shapes into one object with sharp, slightly rounded edges."""
    def __init__(s): s.v, s.f, s.m, s.c, s.mats = [], [], [], [], []
    def put(s, V, F, mat, color=(1, 1, 1)):
        if mat not in s.mats: s.mats.append(mat)
        o = len(s.v); s.v += [tuple(x) for x in V]; s.f += [[i + o for i in f] for f in F]
        s.m += [s.mats.index(mat)] * len(F); s.c += [color] * len(V); return s
    def bm(s, bm, mat, M=None, t=(0, 0, 0), color=(1, 1, 1)):
        bm.verts.index_update(); V = np.array([v.co[:] for v in bm.verts])
        if M is not None: V = V @ M.T
        s.put(V + A(*t), [[v.index for v in f.verts] for f in bm.faces], mat, color); bm.free(); return s
    def box(s, c, size, mat, bevel=0.004, rot=None, color=(1, 1, 1), taper=None):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
        for v in bm.verts:
            v.co = [v.co[i] * size[i] for i in range(3)]
            if taper and v.co.y * (1 if taper[0] > 0 else -1) > 0: v.co.x *= abs(taper[0]); v.co.z *= taper[1]
        if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, min(size) * .45), segments=2, profile=.6, affect="EDGES")
        return s.bm(bm, mat, None if rot is None else rotm(rot), c, color)
    def lathe(s, prof, mat, seg=24, axis="y", t=(0, 0, 0), color=(1, 1, 1), arc=None, closed=False, twist=0):
        """prof: list of (radius, height)"""
        V, F = [], []; n = len(prof); full = arc is None; a0, a1 = arc or (0, 360); cols = seg if full else seg + 1
        for i in range(cols):
            a = math.radians(a0 + (a1 - a0) * i / seg + twist)
            for r, h in prof:
                p = (r * math.cos(a), h, r * math.sin(a)); V.append(p if axis == "y" else (p[0], p[2], p[1]) if axis == "z" else (p[1], p[0], p[2]))
        for i in range(seg):
            j = (i + 1) % cols
            for k in range(n if closed else n - 1):
                k2 = (k + 1) % n; F.append([i * n + k, i * n + k2, j * n + k2, j * n + k])
        return s.put(np.array(V) + A(*t), F, mat, color)
    def rod(s, a, b, r, mat, r2=None, seg=16, bevel=None, color=(1, 1, 1)):
        a, b = A(*a), A(*b); d = b - a; L = np.linalg.norm(d); d = d / L; r2 = r if r2 is None else r2
        u = np.cross(d, A(0, 1, 0) if abs(d[1]) < .9 else A(1, 0, 0)); u /= np.linalg.norm(u); w = np.cross(u, d)
        e = min(r, r2) * .15 if bevel is None else bevel
        prof = [(0, 0), (r - e, 0), (r, e), (r2, L - e), (r2 - e, L), (0, L)]
        V, F = [], []; n = len(prof)
        for i in range(seg):
            t = 2 * math.pi * i / seg
            for q, h in prof: V.append(a + d * h + (u * math.cos(t) + w * math.sin(t)) * q)
        for i in range(seg):
            j = (i + 1) % seg
            for k in range(n - 1): F.append([i * n + k, i * n + k + 1, j * n + k + 1, j * n + k])
        return s.put(V, F, mat, color)
    def tube(s, pts, r, mat, seg=8, color=(1, 1, 1), flat=1.0, closed=False):
        pts = [A(*p) for p in pts]
        if closed and np.linalg.norm(pts[0] - pts[-1]) > 1e-4: pts.append(pts[0])
        V, F = [], []; rs = r if hasattr(r, "__len__") else [r] * len(pts); up = None
        for i, p in enumerate(pts):
            d = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]; d /= np.linalg.norm(d)
            if up is None: up = A(0, 1, 0) if abs(d[1]) < .9 else A(1, 0, 0)
            u = np.cross(d, up); u /= np.linalg.norm(u); up = np.cross(u, d)
            for j in range(seg):
                t = 2 * math.pi * j / seg; V.append(p + (u * math.cos(t) * flat + up * math.sin(t)) * rs[i])
        for i in range(len(pts) - 1):
            for j in range(seg): k = (j + 1) % seg; F.append([i * seg + j, i * seg + k, (i + 1) * seg + k, (i + 1) * seg + j])
        F.append(list(range(seg))[::-1]); F.append([(len(pts) - 1) * seg + j for j in range(seg)])
        return s.put(V, F, mat, color)
    def build(s, name, pivot=(0, 0, 0), smooth=35, bevel=0, weld=True):
        V = np.array(s.v, float)
        me = bpy.data.meshes.new(name); me.from_pydata(conv(V - A(*pivot)).tolist(), [], s.f)
        for m in s.mats: me.materials.append(material(m))
        me.polygons.foreach_set("material_index", s.m)
        col = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        col.data.foreach_set("color", np.array([tuple(c) + (1,) if len(c) == 3 else c for c in s.c], np.float32).ravel())
        bm = bmesh.new(); bm.from_mesh(me)
        if weld: bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        bmesh.ops.dissolve_degenerate(bm, dist=1e-6, edges=bm.edges); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob); ob.location = conv(A(*pivot))
        if bevel:
            m = ob.modifiers.new("b", "BEVEL"); m.width = bevel; m.segments = 2; m.limit_method = "ANGLE"; apply(ob)
        finish(ob, smooth); return ob

def export(name):
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="OFF",
        add_leaf_bones=False, bake_anim=False, colors_type="LINEAR", object_types={"MESH"})
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == "MESH")
    print(f"[Iron] {name}: {len(bpy.data.objects)} objects, {tris} triangles", flush=True)

def preview(name, view=(0.6, 0.35, 1), colors=None, size=(900, 900), hide=()):
    """A quick picture, to check the shape. Not used by the game."""
    sc = bpy.context.scene; sc.render.engine = "BLENDER_WORKBENCH"; sc.render.resolution_x, sc.render.resolution_y = size
    sh = sc.display.shading; sh.light = "STUDIO"; sh.color_type = "VERTEX"; sh.show_cavity = True; sh.show_backface_culling = False
    for o in bpy.data.objects:
        o.hide_render = any(o.name.startswith(h) for h in hide)
        if o.type == "MESH" and o.data.color_attributes: o.data.color_attributes.active_color_index = 0
    pts = np.concatenate([np.array([(o.matrix_world @ v.co)[:] for v in o.data.vertices]) for o in bpy.data.objects if o.type == "MESH" and not o.hide_render])
    c = (pts.min(0) + pts.max(0)) / 2; r = np.linalg.norm(pts - c, axis=1).max()
    from mathutils import Vector
    d = Vector(conv(A(*view))).normalized(); cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); bpy.context.collection.objects.link(cam)
    cam.data.type = "ORTHO"; cam.data.ortho_scale = r * 2.05; cam.data.clip_end = 1000; cam.location = Vector(c) + d * (r * 3 + 1); cam.rotation_euler = d.to_track_quat("Z", "Y").to_euler()
    sc.camera = cam; out = os.environ.get("IRON_SHOTS", HERE); sc.render.filepath = os.path.join(out, name + ".png"); bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)
