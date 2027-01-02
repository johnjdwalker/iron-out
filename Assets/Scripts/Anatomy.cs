using System.Collections.Generic;
using UnityEngine;

/// <summary>What a bullet meets on its way through the gorilla, worked out on the untouched model, and the tunnel it leaves behind.</summary>
public static class Anatomy
{
    class Solid { public string name; public int part; public bool bone; public Vector3[] v; public int[] t; public Bounds b; public Color c; }
    public struct Span { public float a, b; public Color c; public string name; public bool bone; }
    public class Track { public Vector3 from, to, nFrom, nTo; public readonly List<Span> spans = new List<Span>(); public string Through = ""; public bool HitBone; }
    static List<Solid> all; static Vector3[] skin; static int[][] skinOf; static GoreDummy made;
    public static void Ready(GoreDummy pf)
    {
        if (all != null && made == pf) return; made = pf; all = new List<Solid>(); skin = pf.skin.sharedMesh.vertices; skinOf = System.Array.ConvertAll(pf.skinTris, x => x.i); var mid = Color.white;
        void Add(Renderer r, string n, int part, bool bone) { if (!r) return; var m = r.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; var to = pf.transform.worldToLocalMatrix * r.transform.localToWorldMatrix; var b = new Bounds(to.MultiplyPoint3x4(v[0]), Vector3.zero); for (int i = 0; i < v.Length; i++) { v[i] = to.MultiplyPoint3x4(v[i]); b.Encapsulate(v[i]); } var cs = m.colors; all.Add(new Solid { name = n, part = part, bone = bone, v = v, t = m.triangles, b = b, c = cs.Length > 0 ? cs[cs.Length / 2] : mid }); }
        for (int i = 0; i < 9; i++) foreach (var r in pf.parts[i].bones) Add(r, i == 2 ? "SKULL" : i == 1 ? "RIBS" : "BONE", i, true); for (int i = 0; i < pf.organs.Length; i++) { var o = pf.organs[i]; if (o && !o.name.Contains("Eye")) Add(o.GetComponent<Renderer>(), o.name.Replace("Organ_", "").Split('_')[0].ToUpperInvariant(), pf.organPart[i], false); }
    }
    static bool Cross(Vector3[] v, int[] t, int k, Vector3 o, Vector3 d, out float at, out Vector3 n)
    {
        at = 0; Vector3 a = v[t[k]], e = v[t[k + 1]] - a, f = v[t[k + 2]] - a; n = default; var p = Vector3.Cross(d, f); float det = Vector3.Dot(e, p); if (det > -1e-12f && det < 1e-12f) return false; det = 1 / det; var s = o - a; float u = Vector3.Dot(s, p) * det; if (u < 0 || u > 1) return false; var q = Vector3.Cross(s, e); float w = Vector3.Dot(d, q) * det; if (w < 0 || u + w > 1) return false; at = Vector3.Dot(f, q) * det; n = Vector3.Cross(e, f).normalized; return at > 0;
    }
    static readonly List<float> hits = new List<float>();
    /// <summary>Everything is in the model's own space. Null when the line misses this part's skin.</summary>
    public static Track Trace(int part, Vector3 at, Vector3 dir)
    {
        dir.Normalize(); var o = at - dir * .16f; var r = new Track(); float near = 9, far = -9; foreach (int p in part <= 1 ? new[] { 0, 1 } : new[] { part }) { var t = skinOf[p]; for (int k = 0; k < t.Length; k += 3) if (Cross(skin, t, k, o, dir, out float d, out var n) && d < 1) { if (d < near) { near = d; r.nFrom = n; } if (d > far) { far = d; r.nTo = n; } } }
        if (far - near < .012f) return null; r.from = o + dir * near; r.to = o + dir * far; if (Vector3.Dot(r.nFrom, dir) > 0) r.nFrom = -r.nFrom; if (Vector3.Dot(r.nTo, dir) < 0) r.nTo = -r.nTo; float best = 0; var ray = new Ray(o, dir);
        foreach (var s in all)
        {
            if (part <= 1 ? s.part > 1 : s.part != part) continue; if (!s.b.IntersectRay(ray)) continue; hits.Clear(); for (int k = 0; k < s.t.Length; k += 3) if (Cross(s.v, s.t, k, o, dir, out float d, out _) && d > near && d < far) hits.Add(d); hits.Sort();
            for (int k = 0; k + 1 < hits.Count; k += 2) { float len = hits[k + 1] - hits[k]; if (len < .0015f) continue; r.spans.Add(new Span { a = hits[k] - near, b = hits[k + 1] - near, c = s.c, name = s.name, bone = s.bone }); r.HitBone |= s.bone; if (len * (s.bone ? .6f : 1) > best) { best = len * (s.bone ? .6f : 1); r.Through = s.name; } }
        }
        return r;
    }
    static Material wall; static MaterialPropertyBlock plain;
    /// <summary>The wall of the tunnel: meat, and a ring of bone or organ wherever it went through one.</summary>
    public static GameObject Tube(Track t, Transform parent, Matrix4x4 toLocal, float r0, float r1, int layer)
    {
        const int N = 16; var dir = (t.to - t.from).normalized; float len = (t.to - t.from).magnitude; int R = Mathf.Clamp(Mathf.CeilToInt(len / .004f), 3, 90); var x = Vector3.Cross(dir, Mathf.Abs(dir.y) > .8f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(dir, x); var v = new List<Vector3>(); var rest = new List<Vector3>(); var c = new List<Color>(); var tri = new List<int>(); var n3 = new List<Vector3>();
        for (int i = 0; i <= R; i++) for (int k = 0; k <= N; k++)
        {
            float a = k % N * Mathf.PI * 2 / N; var s = x * Mathf.Cos(a) + y * Mathf.Sin(a); float u = i / (float)R; float rad = Mathf.Lerp(r0, r1, u); rad *= .90f + .22f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.4f + 7, Mathf.Sin(a) * 1.4f + u * len * 70); var off = s * rad;
            float lo = (Vector3.Dot(-off, t.nFrom) - .0025f) / Vector3.Dot(dir, t.nFrom), hi = len + (-Vector3.Dot(off, t.nTo) - .0025f) / Vector3.Dot(dir, t.nTo); lo = Mathf.Clamp(lo, -.02f, len * .45f); hi = Mathf.Clamp(hi, len * .55f, len + .02f);   // cut off along the skin, so nothing sticks out
            float d = Mathf.Lerp(lo, hi, u); var p = t.from + dir * d + off; var col = new Color(.19f, .012f, .012f); foreach (var q in t.spans) if (d > q.a - .001f && d < q.b + .001f) { col = q.bone ? Mathf.Min(d - q.a, q.b - d) < .003f ? new Color(.80f, .74f, .60f) : new Color(.34f, .08f, .05f) : Color.Lerp(q.c, new Color(.20f, .01f, .01f), .5f); if (q.bone) break; }
            bool solid = false, past = true, inBone = false; foreach (var q in t.spans) { if (!q.bone && d > q.a - .001f && d < q.b + .001f) solid = true; if (q.bone && d > q.a - .001f && d < q.b + .001f) inBone = true; if (d < q.b) past = false; } v.Add(toLocal.MultiplyPoint3x4(p)); n3.Add(toLocal.MultiplyVector(-s)); rest.Add(p); col.a = solid ? 1 : inBone ? .7f : past ? 0 : .4f; c.Add(col);
        }
        for (int i = 0; i < R; i++) for (int k = 0; k < N; k++) { int a = i * (N + 1) + k, b = a + N + 1; tri.Add(a); tri.Add(b); tri.Add(a + 1); tri.Add(b); tri.Add(b + 1); tri.Add(a + 1); }
        var m = new Mesh { name = "Tunnel" }; m.SetVertices(v); m.SetNormals(n3); m.SetColors(c); m.SetUVs(1, rest); m.SetTriangles(tri, 0); m.RecalculateBounds(); var g = new GameObject("Shot through") { layer = layer }; g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = m; var z = g.AddComponent<MeshRenderer>();
        if (!wall) { wall = new Material(Resources.Load<Material>("Organ")); wall.SetFloat("_Cull", 0); wall.SetFloat("_Smooth", .72f); wall.SetFloat("_Layer", 4); } z.sharedMaterial = wall; z.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
    }
}

public partial class GoreDummy
{
    readonly Vector4[] ends = new Vector4[32], dentAt = new Vector4[4], dentTo = new Vector4[4]; int dents; class Hole { public int part; public GameObject tube; public float low, high; } readonly List<Hole> holes = new List<Hole>(); public string WentThrough { get; private set; } = ""; public int Holes => holes.Count; public float Dent => dents > 0 ? dentTo[(dents - 1) % 4].x : 0;
    /// <summary>Right through: in on one side, out on the other, and you can look through it.</summary>
    public bool Pierce(int part, Vector3 w, Vector3 dir, float r0, float r1)
    {
        if (part == Head && (headGone || headOpen) || Halved && part <= Head) return false; var r = ToRest(part, w); var q = parts[part].rest.MultiplyVector(parts[part].rb.transform.InverseTransformVector(dir)); Anatomy.Ready(DummyStand.I.prefab); var t = Anatomy.Trace(part, r, q); if (t == null) return false; WentThrough = t.Through;
        float end = Mathf.Min(r0, r1); int a = Slot(); wounds[a] = new Vector4(t.from.x, t.from.y, t.from.z, r0 * 1.35f); kinds[a] = new Vector4(1, 0, 1, 0); ends[a] = new Vector4(t.to.x, t.to.y, t.to.z, end); int b = Slot(); wounds[b] = new Vector4(t.to.x, t.to.y, t.to.z, r1 * 1.7f); kinds[b] = new Vector4(1, 0, 1, 0); ends[b] = Vector4.zero;
        var tube = Anatomy.Tube(t, parts[part].rb.transform, parts[part].rest.inverse, end * 1.02f, end * 1.06f, gameObject.layer == 0 ? LayerMask.NameToLayer("Dummy") : gameObject.layer); holes.Add(new Hole { part = part, tube = tube, low = Mathf.Min(t.from.y, t.to.y), high = Mathf.Max(t.from.y, t.to.y) }); if (holes.Count > 20) { Destroy(holes[0].tube); holes.RemoveAt(0); }
        Reveal(part); if (part <= Chest) Reveal(1 - part); var o = FromRest(part, t.to); Blood.I.Spray(w, -dir, 1.5f); Blood.I.Spray(o, dir, 2.5f); Bleeding(part, w, 9, 4); Bleeding(part, o, 12, 6); if (t.HitBone) { Sfx.Play(Snd.Crack, w, .8f); Chunks(o, dir, 1); } if (t.Through != "") lastHit = "THROUGH THE " + t.Through; Push(); return true;
    }
    /// <summary>A tunnel goes away with the part it is in.</summary>
    void Close(System.Predicate<Hole> which) { foreach (var h in holes) if (which(h) && h.tube) Destroy(h.tube); holes.RemoveAll(which); }
    /// <summary>A load of shot in the body. The first one dents him and strips the skin, the next one at the same place goes through.</summary>
    public void Buckshot(int part, Vector3 w, Vector3 dir, float damage, float impulse, List<Vector3> pellets)
    {
        dir.Normalize(); if (kind == Kind.Frozen) impulse *= .12f; parts[part].rb.AddForceAtPosition(dir * impulse, w, ForceMode.Impulse); var r = ToRest(part, w); int old = -1; for (int k = 0; k < Mathf.Min(dents, 4); k++) if (((Vector3)dentAt[k] - r).magnitude < .15f) old = k; lastHit = parts[part].name.ToUpperInvariant() + " " + Mathf.RoundToInt(damage); Blood.I.Spray(w, -dir, 3); Bleeding(part, w, 16, 9);
        if (old >= 0) { var hit = FromRest(part, (Vector3)dentAt[old]); if (Pierce(part, Vector3.Lerp(w, hit, .6f), dir, .030f, .034f)) { dentTo[old].x *= .6f; Chunks(w + dir * .25f, dir, 4); Blood.I.Spray(w + dir * .25f, dir, 3); Sfx.Play(Snd.Crack, w); Sfx.Play(Snd.Squish, w, 1, .7f); Push(); } }
        else
        {
            int k = dents++ % 4; dentAt[k] = new Vector4(r.x, r.y, r.z, .105f); dentTo[k] = new Vector4(.046f, 0, 0, 0); int s = Slot(); wounds[s] = new Vector4(r.x, r.y, r.z, .050f); kinds[s] = new Vector4(.40f, 0, 1, 1); ends[s] = Vector4.zero; int n = 0; foreach (var p in pellets) { var q = ToRest(part, p); if ((q - r).magnitude < .035f || n++ > 4) continue; s = Slot(); wounds[s] = new Vector4(q.x, q.y, q.z, .012f); kinds[s] = new Vector4(.42f, 0, 1, 1); ends[s] = Vector4.zero; }
            Sfx.Play(Snd.Squish, w, 1, .8f); Sfx.Play(Snd.Crack, w, .6f, .8f); Chunks(w, -dir, 2); lastHit = "DENTED"; Push();
        }
        muscle = Mathf.Max(.25f, muscle - damage / 130); Ail(damage * .4f); if (hp <= 0) Die(); Changed?.Invoke();
    }
}
