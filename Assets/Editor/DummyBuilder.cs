using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Turns the Blender dummy into a prefab with bones, joints, organs and skin that bends.</summary>
public static class DummyBuilder
{
    public const string Model = "Assets/Art/Models/Dummy.fbx", Gen = "Assets/Art/Generated", Prefab = "Assets/Prefabs/Dummy.prefab";
    static readonly Vector3 SH = new Vector3(.238f, .885f, -.005f), EL = new Vector3(.350f, .52f, -.05f), WR = new Vector3(.345f, .125f, -.01f);
    static readonly string[] Names = { "Pelvis", "Chest", "Head", "UpperArm_R", "Forearm_R", "Hand_R", "UpperArm_L", "Forearm_L", "Hand_L" };
    static readonly int[] Parent = { -1, 0, 1, 1, 3, 4, 1, 6, 7 }; static readonly float[] Mass = { 16, 18, 5, 4, 3, 1.2f, 4, 3, 1.2f }, Spring = { 0, 900, 220, 420, 300, 120, 420, 300, 120 }, Tough = { 999, 120, 75, 62, 52, 40, 62, 52, 40 };
    static Vector3 M(Vector3 v, int i) => i >= 6 ? new Vector3(-v.x, v.y, v.z) : v;
    static Vector3 Joint(int i) => i switch { 0 => new Vector3(0, .47f, 0), 1 => new Vector3(0, .58f, -.03f), 2 => new Vector3(0, 1.0f, -.02f), 3 or 6 => M(SH, i), 4 or 7 => M(EL, i), _ => M(WR, i) };

    public static Material Mat(string name, string shader, params (string, object)[] set)
    {
        System.IO.Directory.CreateDirectory(Gen); System.IO.Directory.CreateDirectory("Assets/Art/Resources"); string path = (name.StartsWith("Blood") || name == "Organ" ? "Assets/Art/Resources/" : Gen + "/") + name + ".mat"; var s = Shader.Find(shader); if (!s) throw new System.Exception("no shader " + shader);
        var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, path); } m.shader = s; m.enableInstancing = true;
        foreach (var (k, v) in set) if (v is Color c) m.SetColor(k, c); else if (v is Vector4 q) m.SetVector(k, q); else m.SetFloat(k, System.Convert.ToSingle(v)); EditorUtility.SetDirty(m); return m;
    }
    public static void ImportSettings(string path, bool collide = false)
    {
        var i = (ModelImporter)AssetImporter.GetAtPath(path); if (!i) throw new System.Exception("missing " + path); if (i.isReadable && i.materialImportMode == ModelImporterMaterialImportMode.ImportViaMaterialDescription) return;
        i.isReadable = true; i.importAnimation = false; i.animationType = ModelImporterAnimationType.None; i.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; i.importNormals = ModelImporterNormals.Import; i.importTangents = ModelImporterTangents.None; i.indexFormat = ModelImporterIndexFormat.Auto; i.importBlendShapes = i.importCameras = i.importLights = false; i.SaveAndReimport();
    }
    static Mesh Save(Mesh m, string name) { string p = Gen + "/" + name + ".asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(p); m.name = name; if (old) { EditorUtility.CopySerialized(m, old); return old; } AssetDatabase.CreateAsset(m, p); return m; }
    static float S(float e, float x) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(x / e * .5f + .5f));
    static BoneWeight Weigh(Vector3 p)
    {
        var q = new Vector3(Mathf.Abs(p.x), p.y, p.z); int s = p.x >= 0 ? 3 : 6; var w = new float[9];
        float arm = S(.035f, q.x - (.205f + .05f * Mathf.Clamp(.85f - q.y, 0, .3f))), el = S(.045f, Vector3.Dot(q - EL, (WR - SH).normalized)), wr = S(.022f, Vector3.Dot(q - WR, new Vector3(.08f, -.72f, .69f)) + .01f);
        float waist = S(.07f, q.y - .575f), neck = S(.04f, q.y - 1.005f + .25f * q.z); w[s] = arm * (1 - el); w[s + 1] = arm * el * (1 - wr); w[s + 2] = arm * el * wr; w[2] = (1 - arm) * neck; w[1] = (1 - arm) * (1 - neck) * waist; w[0] = (1 - arm) * (1 - neck) * (1 - waist);
        var o = Enumerable.Range(0, 9).OrderByDescending(i => w[i]).Take(4).ToArray(); float t = o.Sum(i => w[i]); return new BoneWeight { boneIndex0 = o[0], weight0 = w[o[0]] / t, boneIndex1 = o[1], weight1 = w[o[1]] / t, boneIndex2 = o[2], weight2 = w[o[2]] / t, boneIndex3 = o[3], weight3 = w[o[3]] / t };
    }
    /// <summary>Copies meshes into the dummy's own space and joins them into one.</summary>
    static Mesh Join(IEnumerable<MeshFilter> fs, string name, Vector3 origin)
    {
        var c = new List<CombineInstance>(); foreach (var f in fs) for (int k = 0; k < f.sharedMesh.subMeshCount; k++) c.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = k, transform = Matrix4x4.Translate(-origin) * f.transform.localToWorldMatrix });
        // the index size must be chosen first: changing it later throws the triangles away
        var m = new Mesh { indexFormat = c.Sum(x => x.mesh.vertexCount) < 65000 ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(c.ToArray(), true, true); var rest = m.vertices.Select(v => v + origin).ToList(); m.uv = null; m.uv2 = null; m.SetUVs(1, rest); m.tangents = null;
        if (m.triangles.Length == 0) throw new System.Exception(name + " has no triangles"); m.RecalculateBounds(); m.Optimize(); return Save(m, name);
    }

    [MenuItem("Iron Out/Build dummy")]
    public static GameObject Build()
    {
        ImportSettings(Model); var src = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model)); src.transform.position = Vector3.zero;
        const string throat = "Assets/Art/Models/Throat.fbx"; ImportSettings(throat); var src2 = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(throat)); var all = src.GetComponentsInChildren<MeshFilter>().Concat(src2.GetComponentsInChildren<MeshFilter>()).ToList(); { var one = src2.GetComponentInChildren<MeshFilter>(); one.name = "Organ_Throat"; Debug.Log("[Iron] throat " + one.GetComponent<Renderer>().bounds + " windpipe " + all.First(f => f.name == "Organ_Windpipe").GetComponent<Renderer>().bounds); } MeshFilter F(string n) => all.First(f => f.name == n); Debug.Log("[Iron] heart at " + F("Organ_Heart").GetComponent<Renderer>().bounds.center + " hand " + F("Seg_Hand_R").GetComponent<Renderer>().bounds.center + " colors " + F("Body_Skin").sharedMesh.colors.Length + " alpha " + F("Body_Skin").sharedMesh.colors.Min(c => c.a));
        var skinM = Mat("Skin", "Iron/Flesh", ("_Layer", 0), ("_Smooth", .35f), ("_Cull", 2), ("_Bump", .0006f)); var fleshM = Mat("Flesh", "Iron/Flesh", ("_Layer", 1), ("_Smooth", .66f), ("_Cull", 0), ("_BumpScale", 140), ("_Bump", .0009f)); var goreM = Mat("Gore", "Iron/Flesh", ("_Layer", 3), ("_Smooth", .74f), ("_Cull", 0), ("_Bump", .0010f), ("_BumpScale", 170));
        var boneM = Mat("Bone", "Iron/Flesh", ("_Layer", 2), ("_Bone", 1), ("_Smooth", .5f), ("_BumpScale", 300), ("_Bump", .0003f)); var organM = Mat("Organ", "Iron/Flesh", ("_Layer", 2), ("_Smooth", .80f), ("_BumpScale", 150), ("_Bump", .0006f)); Mat("BloodMark", "Iron/Blood", ("_Drop", 0)); Mat("BloodDrop", "Iron/Blood", ("_Drop", 1));
        int layer = LayerMask.NameToLayer("Dummy"); var root = new GameObject("Dummy"); var d = root.AddComponent<GoreDummy>(); d.parts = new GoreDummy.Part[9]; var bones = new Transform[9];
        for (int i = 0; i < 9; i++)
        {
            var g = new GameObject(Names[i]) { layer = layer }; g.transform.SetParent(root.transform); g.transform.position = Joint(i); bones[i] = g.transform; var rb = g.AddComponent<Rigidbody>(); rb.mass = Mass[i]; rb.linearDamping = .1f; rb.angularDamping = .6f; rb.interpolation = RigidbodyInterpolation.Interpolate; Shape(i, g);
            var p = d.parts[i] = new GoreDummy.Part { name = Names[i], parent = Parent[i], rb = rb, rest = Matrix4x4.Translate(Joint(i)), tear = Joint(i), tough = Tough[i] };
            if (i == 0) continue; var j = p.joint = g.AddComponent<ConfigurableJoint>(); j.connectedBody = bones[Parent[i]].GetComponent<Rigidbody>(); j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited;
            float lim = i switch { 1 => 32, 2 => 48, 3 or 6 => 95, 4 or 7 => 100, _ => 65 }; j.lowAngularXLimit = new SoftJointLimit { limit = -lim }; j.highAngularXLimit = new SoftJointLimit { limit = lim }; j.angularYLimit = new SoftJointLimit { limit = lim * .7f }; j.angularZLimit = new SoftJointLimit { limit = lim * .7f };
            j.rotationDriveMode = RotationDriveMode.Slerp; j.slerpDrive = new JointDrive { positionSpring = Spring[i], positionDamper = Spring[i] * .07f, maximumForce = 1200 }; j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = .03f; j.enablePreprocessing = false;
        }
        Renderer Put(string name, Mesh m, Transform to, Material mat, Vector3 at) { var g = new GameObject(name) { layer = layer }; g.transform.SetParent(to); g.transform.position = at; g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; return r; }
        // skin and muscle that bend
        SkinnedMeshRenderer Skinned(string n, Material mat, out GoreDummy.Tris[] sets)
        {
            var m = Object.Instantiate(Join(new[] { F(n) }, n, Vector3.zero)); var v = m.vertices; var bw = v.Select(Weigh).ToArray(); m.boneWeights = bw; m.bindposes = bones.Select(b => b.worldToLocalMatrix).ToArray(); Shapes.AddNose(m); var t = m.triangles; var s = Enumerable.Range(0, 9).Select(_ => new List<int>()).ToArray();
            for (int k = 0; k < t.Length; k += 3) foreach (int b in new[] { bw[t[k]].boneIndex0, bw[t[k + 1]].boneIndex0, bw[t[k + 2]].boneIndex0 }.Distinct()) { s[b].Add(t[k]); s[b].Add(t[k + 1]); s[b].Add(t[k + 2]); }
            sets = s.Select(l => new GoreDummy.Tris { i = l.ToArray() }).ToArray(); m = Save(m, n + "_Rig"); var g = new GameObject(n) { layer = layer }; g.transform.SetParent(root.transform); var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = m; r.bones = bones; r.rootBone = bones[1]; r.sharedMaterial = mat; r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.2f); return r;
        }
        d.skin = Skinned("Body_Skin", skinM, out d.skinTris); d.flesh = Skinned("Body_Flesh", fleshM, out d.fleshTris); d.flesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        for (int i = 0; i < 9; i++) d.parts[i].piece = Put("Piece", Join(new[] { F("Seg_" + Names[i]) }, "Piece_" + Names[i], Joint(i)), bones[i], goreM, Joint(i));
        d.openHead = Put("OpenHead", Join(new[] { F("Seg_HeadOpen") }, "Piece_HeadOpen", Joint(2)), bones[2], goreM, Joint(2));
        // skeleton, one mesh for each part of the body
        var groups = new Dictionary<string, List<MeshFilter>>(); foreach (var f in all.Where(f => f.name.StartsWith("Bone_")))
        {
            var n = f.name; var c = f.GetComponent<Renderer>().bounds.center; string side = c.x > 0 ? "_R" : "_L"; string g = n.Contains("SkullCap") ? "Head/Cap" : n.Contains("Skull") || n.Contains("TeethTop") ? "Head/Skull" : n.Contains("Jaw") || n.Contains("TeethBottom") ? "Head/Jaw" : n.Contains("Humerus") ? "UpperArm" + side : n.Contains("Radius") || n.Contains("Ulna") ? "Forearm" + side : n.Contains("Bone_Hand") ? "Hand" + side : n.Contains("Hips") ? "Pelvis" : n.Contains("Vertebra") || n.Contains("Disc") ? (c.y > 1.0f ? "Head" : c.y > .575f ? "Chest" : "Pelvis") : "Chest";
            if (!groups.ContainsKey(g)) groups[g] = new List<MeshFilter>(); groups[g].Add(f);
        }
        var per = Enumerable.Range(0, 9).Select(_ => new List<Renderer>()).ToArray(); foreach (var kv in groups) { int i = System.Array.IndexOf(Names, kv.Key.Split('/')[0]); var o = kv.Key.Contains('/') ? kv.Value[0].GetComponent<Renderer>().bounds.center : Joint(i); var r = Put("Bones " + kv.Key.Replace('/', ' '), Join(kv.Value, "Bones_" + kv.Key.Replace('/', '_'), o), bones[i], boneM, o); per[i].Add(r); if (kv.Key.EndsWith("Cap")) d.skullCap = r; if (kv.Key.EndsWith("/Skull")) d.skull = r; if (kv.Key.EndsWith("Jaw")) d.jaw = r; }
        for (int i = 0; i < 9; i++) d.parts[i].bones = per[i].ToArray();
        // the two sides for when he is ripped down the middle; everything hangs on the chest until then
        Renderer[] Half(string s) { var mine = all.Where(f => f.name.StartsWith("Saw" + s + "_")).ToList(); foreach (var f in all.Where(f => f.name.StartsWith("Bone_"))) { if (new[] { "Skull", "Jaw", "Teeth", "Hips", "Sternum", "Humerus", "Radius", "Ulna", "Bone_Hand" }.Any(f.name.Contains)) continue; float x = f.GetComponent<Renderer>().bounds.center.x; if ((x > .01f) == (s == "R")) mine.Add(f); } return new[] { Put("Half " + s, Join(new[] { F("Seg_Half_" + s) }, "Half_" + s, Joint(1)), bones[1], goreM, Joint(1)), Put("Half bones " + s, Join(mine.Where(f => !f.name.Contains("Brain")), "HalfBones_" + s, Joint(1)), bones[1], boneM, Joint(1)), Put("Half brain " + s, Join(mine.Where(f => f.name.Contains("Brain")), "HalfBrain_" + s, Joint(1)), bones[1], organM, Joint(1)) }; }
        d.halfR = Half("R"); d.halfL = Half("L");
        var org = new List<Transform>(); var op = new List<int>(); foreach (var f in all.Where(f => f.name.StartsWith("Organ_"))) { var n = f.name; var c = f.GetComponent<Renderer>().bounds.center; int i = n.Contains("Brain") || n.Contains("Eye") ? 2 : n.Contains("Gut") || n.Contains("Kidney") || n.Contains("Bladder") ? 0 : 1; if (n.Contains("Eye")) c = new Vector3(Mathf.Sign(c.x) * .0406f, 1.169f, .11f); org.Add(Put(n, Join(new[] { f }, n, c), bones[i], organM, c).transform); op.Add(i); if (n.Contains("Windpipe")) { var wm = org[^1].GetComponent<MeshFilter>().sharedMesh; var v = wm.vertices; var t = wm.triangles; var keep = new List<int>(); for (int k = 0; k < t.Length; k += 3) if (v[t[k]].y + c.y < .94f) { keep.Add(t[k]); keep.Add(t[k + 1]); keep.Add(t[k + 2]); } wm.triangles = keep.ToArray(); wm.RecalculateBounds(); } }   // the throat has its own model
        d.organs = org.ToArray(); d.organPart = op.ToArray(); d.organMaterial = organM; d.chunks = all.Where(f => f.name.StartsWith("Gore_Chunk")).Select(f => Put(f.name, Join(new[] { f }, f.name, Vector3.zero), root.transform, organM, Vector3.zero).gameObject).ToArray();
        Object.DestroyImmediate(src); Object.DestroyImmediate(src2); System.IO.Directory.CreateDirectory("Assets/Prefabs"); var pf = PrefabUtility.SaveAsPrefabAsset(root, Prefab); Object.DestroyImmediate(root); AssetDatabase.SaveAssets(); Debug.Log("[Iron] dummy prefab built, " + org.Count + " organs"); return pf;
    }
    static void Shape(int i, GameObject g)
    {
        void Cap(Vector3 a, Vector3 b, float r) { var c = new GameObject("Shape") { layer = g.layer }; c.transform.SetParent(g.transform); c.transform.SetPositionAndRotation((a + b) / 2, Quaternion.FromToRotation(Vector3.up, b - a)); var k = c.AddComponent<CapsuleCollider>(); k.radius = r; k.height = (b - a).magnitude + r * 2; }
        void Box(Vector3 c, Vector3 s, float pitch) { var o = new GameObject("Shape") { layer = g.layer }; o.transform.SetParent(g.transform); o.transform.SetPositionAndRotation(c, Quaternion.Euler(pitch, 0, 0)); o.AddComponent<BoxCollider>().size = s; }
        switch (i)
        {
            case 0: Cap(new Vector3(-.05f, .47f, 0), new Vector3(.05f, .47f, 0), .135f); break; case 1: Cap(new Vector3(0, .66f, .01f), new Vector3(0, .86f, 0), .155f); Cap(new Vector3(-.12f, .86f, -.01f), new Vector3(.12f, .86f, -.01f), .085f); break; case 2: Cap(new Vector3(0, 1.20f, .0f), new Vector3(0, 1.17f, .0f), .115f); Cap(new Vector3(0, 1.10f, .04f), new Vector3(0, 1.10f, .09f), .060f); break;
            case 3: case 6: Cap(M(SH + new Vector3(.02f, -.04f, 0), i), M(EL + new Vector3(0, .05f, 0), i), .066f); break; case 4: case 7: Cap(M(EL, i), M(WR + new Vector3(0, .03f, 0), i), .048f); break; default: Box(M(WR + new Vector3(.0f, -.065f, .115f), i), new Vector3(.12f, .045f, .22f), 12); break;
        }
    }
}
