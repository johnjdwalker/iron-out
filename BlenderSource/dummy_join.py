"""Joins the dummy's groups, saves dummy.blend and Dummy.fbx.  -- shot <name>  renders one picture instead."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ironlib import *
from mathutils import Vector
CACHE = os.path.join(HERE, "cache"); SHOTS = os.path.normpath(os.path.join(HERE, "..", "Shots")); os.makedirs(SHOTS, exist_ok=True)
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

def join():
    reset()
    for g in ("skin", "flesh", "segs1", "segs2", "halves", "bones", "organs"):
        with bpy.data.libraries.load(os.path.join(CACHE, f"dummy_{g}.blend")) as (a, b): b.objects = list(a.objects)
        for o in b.objects: bpy.context.collection.objects.link(o)
    import bmesh                     # bones and brain in the middle also come as two sawn halves
    for o in list(bpy.data.objects):
        if not any(k in o.name for k in ("Skull", "Jaw", "Teeth", "Hips", "Sternum", "Brain")): continue
        for side, sg in (("R", -1), ("L", 1)):
            q = o.copy(); q.data = o.data.copy(); q.name = f"Saw{side}_" + o.name.split("_", 1)[1]; bpy.context.collection.objects.link(q); bm = bmesh.new(); bm.from_mesh(q.data)
            cut = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(-q.location.x, 0, 0), plane_no=(sg, 0, 0), clear_inner=True)["geom_cut"]; ed = [e for e in cut if isinstance(e, bmesh.types.BMEdge)]
            if ed: bmesh.ops.triangulate(bm, faces=bmesh.ops.holes_fill(bm, edges=ed, sides=0)["faces"])
            if len(bm.faces): bm.to_mesh(q.data)
            else: bpy.data.objects.remove(q)
            bm.free()
    for o in bpy.data.objects:       # one shared material per name
        for s in o.material_slots: s.material = material(s.material.name.split(".")[0])
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "dummy.blend")); export("Dummy")

LOOK = {"Skin": (.72, 0, 0), "Flesh": (.42, .3, .25), "Gore": (.34, .45, .1), "Bone": (.42, .2, 0), "Organ": (.22, .65, .2)}
def looks():
    for n, (rough, coat, sss) in LOOK.items():
        m = bpy.data.materials.get(n)
        if not m: continue
        m.use_nodes = True; t = m.node_tree; t.nodes.clear(); o = t.nodes.new("ShaderNodeOutputMaterial"); p = t.nodes.new("ShaderNodeBsdfPrincipled"); v = t.nodes.new("ShaderNodeVertexColor"); v.layer_name = "Col"
        t.links.new(v.outputs[0], p.inputs["Base Color"]); t.links.new(p.outputs[0], o.inputs[0]); p.inputs["Roughness"].default_value = rough; p.inputs["Coat Weight"].default_value = coat; p.inputs["Coat Roughness"].default_value = .12
        nz = t.nodes.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 260 if n == "Skin" else 130; nz.inputs["Detail"].default_value = 3
        tc = t.nodes.new("ShaderNodeTexCoord"); t.links.new(tc.outputs["Object"], nz.inputs["Vector"]); b = t.nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = .12 if n == "Skin" else .25; b.inputs["Distance"].default_value = .002; t.links.new(nz.outputs[0], b.inputs["Height"]); t.links.new(b.outputs[0], p.inputs["Normal"])
        if n in ("Skin", "Gore"):    # short fur: streaks that run down the body (alpha: 1 fur, .5 bare skin, 0 meat)
            new, lk = t.nodes.new, t.links.new
            def rng(src, a, b, c, d):
                q = new("ShaderNodeMapRange"); [setattr(q.inputs[k + 1], "default_value", x) for k, x in enumerate((a, b, c, d))]; lk(src, q.inputs[0]); return q.outputs[0]
            mp = new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1, 1, .16); lk(tc.outputs["Object"], mp.inputs["Vector"])
            fz = new("ShaderNodeTexNoise"); fz.inputs["Scale"].default_value = 330; fz.inputs["Detail"].default_value = 4; fz.inputs["Distortion"].default_value = .6; lk(mp.outputs[0], fz.inputs["Vector"])
            fur = rng(v.outputs[1], .5, 1, 0, 1); lk(rng(v.outputs[1], 0, .5, .32, .78), p.inputs["Roughness"]); p.inputs["Coat Weight"].default_value = 0
            mx = new("ShaderNodeMix"); mx.inputs[2].default_value = 1; lk(fur, mx.inputs[0]); lk(rng(fz.outputs[0], .3, .7, .25, 1.9), mx.inputs[3])
            vm = new("ShaderNodeVectorMath"); vm.operation = "SCALE"; lk(v.outputs[0], vm.inputs[0]); lk(mx.outputs[0], vm.inputs["Scale"]); lk(vm.outputs[0], p.inputs["Base Color"])
            b2 = new("ShaderNodeBump"); b2.inputs["Distance"].default_value = .006; lk(fz.outputs[0], b2.inputs["Height"]); lk(fur, b2.inputs["Strength"]); lk(b.outputs[0], b2.inputs["Normal"]); lk(b2.outputs[0], p.inputs["Normal"])

def shot(name):
    bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, "dummy.blend")); looks(); sc = bpy.context.scene
    obs = list(bpy.data.objects); show = lambda f: [setattr(o, "hide_render", not f(o.name)) for o in obs]
    cam_at, look_at, scale, size = (1.1, 1.25, 4), (0, .92, 0), 2.0, (900, 1500)
    col = bpy.context.collection
    def dup(pred, dx):
        for o in obs:
            if pred(o.name): d = o.copy(); col.objects.link(d); d.hide_render = False; d.location = o.location + Vector(conv(A(dx, 0, 0)))
    bones = lambda n: n.startswith("Bone_"); organs = lambda n: n.startswith("Organ_")
    dy = lambda n: n.startswith("Bone_Vert") or n.startswith("Bone_Disc")
    top = lambda n: any(k in n for k in ("Head", "Chest", "UpperArm", "Forearm", "Hand", "Neck", "Rib", "Sternum", "Clav", "Scap", "Humerus", "Radius", "Ulna", "Skull", "Jaw", "Teeth", "Lung", "Heart", "Windpipe", "Liver", "Stomach", "Spleen", "Brain", "Eye", "Pancreas", "Aorta")) and "Pelvis" not in n
    if name == "lineup":
        show(lambda n: False); dup(lambda n: n == "Body_Skin" or "Eye" in n, 1.62); dup(lambda n: n == "Body_Flesh" or "Eye" in n, .54); dup(lambda n: bones(n) or organs(n), -.54); dup(bones, -1.62)
        cam_at, look_at, scale, size = (0, 1.3, 6), (0, .66, .0), 4.35, (1800, 720)
    if name == "hero": show(lambda n: n == "Body_Skin" or "Eye" in n); cam_at, look_at, scale, size = (1.3, 1.1, 3), (0, .66, .03), 1.5, (1000, 1000)
    if name == "face": show(lambda n: n == "Body_Skin" or "Eye" in n); cam_at, look_at, scale, size = (.7, 1.25, 3), (0, 1.12, 0), .55, (1000, 1000)
    if name == "skull": show(lambda n: (bones(n) and n != "Bone_SkullCap") or "Eye" in n or "Brain" in n); cam_at, look_at, scale, size = (1.3, 2.0, 3), (0, 1.10, 0), .62, (1000, 1000)
    if name == "brain":
        show(lambda n: n in ("Body_SkinX", "Seg_HeadOpen", "Seg_Chest", "Bone_Skull", "Bone_Jaw", "Organ_Brain") or "Teeth" in n or "Eye" in n or "UpperArm" in n and n.startswith("Seg")); cam_at, look_at, scale, size = (1.1, 2.1, 3), (0, 1.14, 0), .62, (1000, 1000)
    if name == "organs":
        show(lambda n: (organs(n) and "Eye" not in n) or (bones(n) and not any(k in n for k in ("Rib", "Sternum", "Clav", "Hand", "Radius", "Ulna", "Humerus", "Jaw", "Teeth", "Skull")))); cam_at, look_at, scale, size = (.5, .9, 4), (0, .80, 0), 1.05, (900, 1050)
        for o in obs:
            if "Lung" in o.name: o.location += Vector(conv(A(.05 if "_R" in o.name else -.05, .01, 0)))
    if name == "back": show(lambda n: bones(n) or "Kidney" in n); cam_at, look_at, scale, size = (1, 1, -4), (0, .7, 0), 1.35, (1000, 1000)
    if name == "cut":
        show(lambda n: (n.startswith("Seg_") and "Open" not in n) or bones(n) or organs(n) or n.startswith("Gore_Strings"))
        for o in obs:
            if top(o.name): o.location += Vector(conv(A(0, .34, 0)))
        cam_at, look_at, scale, size = (1.0, 1.1, 3.4), (0, .8, 0), 1.45, (1000, 1000)
    c = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); col.objects.link(c); c.data.type = "ORTHO"; c.data.ortho_scale = scale * (1 if size[0] >= size[1] else 1)
    c.location = Vector(conv(A(*cam_at))); c.rotation_euler = (Vector(conv(A(*look_at))) - c.location).to_track_quat("-Z", "Y").to_euler(); sc.camera = c
    if name == 'under': pass
    for p, e, s, k in [((2.5, 3.2, 3), 190, 1.6, (1, .95, .88)), ((-3, 1.6, 2), 60, 2, (.7, .82, 1)), ((-1.0, 2.6, -3), 160, 1.5, (1, .9, .8))]:
        if name == "back": p = (p[0], p[1], -p[2])
        l = bpy.data.objects.new("l", bpy.data.lights.new("l", "AREA")); l.data.energy = e; l.data.size = s; l.data.color = k; col.objects.link(l); l.location = Vector(conv(A(*p))); l.rotation_euler = (Vector(conv(A(0, 1, 0))) - l.location).to_track_quat("-Z", "Y").to_euler()
    w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.05, .055, .065, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .8; sc.world = w
    sc.render.engine = "CYCLES"; sc.cycles.device = "CPU"; sc.cycles.samples = int(os.environ.get("IRON_SAMPLES", "24")); sc.cycles.max_bounces = 3
    try: sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"
    except Exception as ex: sc.cycles.use_denoising = False; print("no denoise", ex)
    sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
    k = float(os.environ.get("IRON_SCALE", "0.6")); sc.render.resolution_x, sc.render.resolution_y = int(size[0] * k), int(size[1] * k); sc.render.filepath = os.path.join(SHOTS, "dummy_" + name + ".png"); bpy.ops.render.render(write_still=True)
if args and args[0] == "shot":
    for n in args[1:]: shot(n)
else: join()
