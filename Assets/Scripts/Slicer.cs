using System.Collections.Generic;
using UnityEngine;

/// <summary>Cuts a closed mesh in two with a flat cut, and fills both ends: skin, fat and muscle, or bone with marrow in the middle.</summary>
public static class Slicer
{
    class Half
    {
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(), r = new List<Vector3>(); public readonly List<Color> c = new List<Color>(); public readonly List<int> t = new List<int>(); readonly Dictionary<int, int> map = new Dictionary<int, int>();
        public int Add(Vector3 a, Vector3 b, Vector3 rest, Color k) { v.Add(a); n.Add(b); r.Add(rest); c.Add(k); return v.Count - 1; }
        public int Old(int i, Vector3[] V, Vector3[] N, List<Vector3> R, Color[] C) { if (!map.TryGetValue(i, out int q)) map[i] = q = Add(V[i], N[i], R[i], C[i]); return q; }
        public Mesh Make(string name) { if (t.Count == 0) return null; var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetUVs(1, r); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }
    }
    static readonly float[] fleshAt = { 1, .95f, .86f, .5f, 0 }, boneAt = { 1, .62f, .5f, 0 };
    static readonly Color[] fleshIs = { new Color(.16f, .03f, .02f, 0), new Color(.66f, .44f, .22f, 0), new Color(.44f, .035f, .03f, 0), new Color(.36f, .02f, .02f, 0), new Color(.24f, .012f, .012f, 0) }, boneIs = { new Color(.80f, .72f, .55f, 0), new Color(.74f, .64f, .46f, 0), new Color(.40f, .06f, .045f, 0), new Color(.26f, .02f, .02f, 0) };
    /// <summary>low is the side the normal points away from. Either one is null when nothing is left on that side.</summary>
    public static void Cut(Mesh m, Vector3 p, Vector3 normal, bool bone, out Mesh low, out Mesh high)
    {
        var V = m.vertices; var N = m.normals; var C = m.colors; if (C.Length != V.Length) { C = new Color[V.Length]; System.Array.Fill(C, Color.white); } var R = new List<Vector3>(); m.GetUVs(1, R); while (R.Count < V.Length) R.Add(Vector3.zero); var T = m.triangles; var a = new Half(); var b = new Half(); var D = new float[V.Length]; for (int i = 0; i < V.Length; i++) { D[i] = Vector3.Dot(V[i] - p, normal); if (Mathf.Abs(D[i]) < 1e-5f) D[i] = 1e-5f; }
        var ends = new List<(Vector3 p, Vector3 r)>();
        for (int i = 0; i < T.Length; i += 3)
        {
            int x = T[i], y = T[i + 1], z = T[i + 2]; int s = (D[x] > 0 ? 1 : 0) + (D[y] > 0 ? 1 : 0) + (D[z] > 0 ? 1 : 0); if (s == 0 || s == 3) { var h = s == 0 ? a : b; h.t.Add(h.Old(x, V, N, R, C)); h.t.Add(h.Old(y, V, N, R, C)); h.t.Add(h.Old(z, V, N, R, C)); continue; }
            bool up = s == 1; while (D[x] > 0 != up || D[y] > 0 == up || D[z] > 0 == up) { int q = x; x = y; y = z; z = q; }   // x is alone on its side
            var one = up ? b : a; var two = up ? a : b; var (p1, n1, r1, c1) = Between(x, y); var (p2, n2, r2, c2) = Between(x, z); one.t.Add(one.Old(x, V, N, R, C)); one.t.Add(one.Add(p1, n1, r1, c1)); one.t.Add(one.Add(p2, n2, r2, c2)); int k1 = two.Add(p1, n1, r1, c1), k2 = two.Add(p2, n2, r2, c2), oy = two.Old(y, V, N, R, C), oz = two.Old(z, V, N, R, C); two.t.AddRange(new[] { k1, oy, oz, k1, oz, k2 }); ends.Add((p1, r1)); ends.Add((p2, r2));
        }
        (Vector3, Vector3, Vector3, Color) Between(int i, int j) { if (V[i].x > V[j].x || V[i].x == V[j].x && (V[i].y > V[j].y || V[i].y == V[j].y && V[i].z > V[j].z)) (i, j) = (j, i); float f = D[i] / (D[i] - D[j]); return (Vector3.Lerp(V[i], V[j], f), Vector3.Lerp(N[i], N[j], f).normalized, Vector3.Lerp(R[i], R[j], f), Color.Lerp(C[i], C[j], f)); }   // always in the same order, so neighbours get exactly the same point
        // every closed outline gets its own lid
        var id = new Dictionary<Vector3, int>(); var root = new List<int>(); int Id(Vector3 q) { if (!id.TryGetValue(q, out int i)) { id[q] = i = root.Count; root.Add(i); } return i; } int Root(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
        for (int i = 0; i < ends.Count; i += 2) root[Root(Id(ends[i].p))] = Root(Id(ends[i + 1].p)); var mid = new Dictionary<int, (Vector3 p, Vector3 r, int n)>(); foreach (var e in ends) { int k = Root(Id(e.p)); mid.TryGetValue(k, out var s); mid[k] = (s.p + e.p, s.r + e.r, s.n + 1); }
        var at = bone ? boneAt : fleshAt; var tint = bone ? boneIs : fleshIs;
        for (int i = 0; i < ends.Count; i += 2)
        {
            var s = mid[Root(Id(ends[i].p))]; var cp = s.p / s.n; var cr = s.r / s.n; var (p1, r1) = ends[i]; var (p2, r2) = ends[i + 1]; if (Vector3.Dot(Vector3.Cross(p1 - cp, p2 - cp), normal) < 0) { (p1, p2) = (p2, p1); (r1, r2) = (r2, r1); }
            foreach (var h in new[] { a, b }) { var n = h == a ? normal : -normal; int l1 = -1, l2 = -1; for (int k = 0; k < at.Length; k++) { int j1 = h.Add(Vector3.Lerp(cp, p1, at[k]), n, Vector3.Lerp(cr, r1, at[k]), tint[k]), j2 = h.Add(Vector3.Lerp(cp, p2, at[k]), n, Vector3.Lerp(cr, r2, at[k]), tint[k]); if (k > 0) h.t.AddRange(h == a ? new[] { l1, l2, j1, l2, j2, j1 } : new[] { l1, j1, l2, l2, j1, j2 }); l1 = j1; l2 = j2; } }
        }
        low = a.Make(m.name); high = b.Make(m.name);
    }
    /// <summary>The outline of a cut, in order around it.</summary>
    public static List<(Vector3, Color)> Rim(Mesh m, Vector3 p, Vector3 n)
    {
        var v = m.vertices; var c = m.colors; var t = m.triangles; var all = new Dictionary<Vector3Int, (Vector3, Color)>(); for (int i = 0; i < t.Length; i += 3) for (int k = 0; k < 3; k++) { int a = t[i + k], b = t[i + (k + 1) % 3]; float x = Vector3.Dot(v[a] - p, n), y = Vector3.Dot(v[b] - p, n); if (x > 0 == y > 0) continue; var q = Vector3.Lerp(v[a], v[b], x / (x - y)); all[Vector3Int.RoundToInt(q * 250)] = (q, c.Length > 0 ? c[a] : Color.white); }
        var mid = Vector3.zero; foreach (var e in all.Values) mid += e.Item1; mid /= Mathf.Max(1, all.Count); var ux = Vector3.Cross(n, Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right).normalized; var uy = Vector3.Cross(n, ux); var l = new List<(Vector3, Color)>(all.Values); float Turn(Vector3 q) => Mathf.Atan2(Vector3.Dot(q - mid, uy), Vector3.Dot(q - mid, ux)); l.Sort((a, b) => Turn(a.Item1).CompareTo(Turn(b.Item1))); return l;
    }
    /// <summary>Cuts for good. Bone stands out a little from the flesh on both ends.</summary>
    public static void Split(Mesh m, Vector3 p, Vector3 n, bool bone, out Mesh low, out Mesh high) { if (!bone) { Cut(m, p, n, false, out low, out high); return; } Cut(m, p + n * .005f, n, true, out low, out var x); if (x) Object.Destroy(x); Cut(m, p - n * .005f, n, true, out x, out high); if (x) Object.Destroy(x); }
    /// <summary>Only the two cut faces, a little apart: what you see when you look into a cut that is not through yet.</summary>
    public static Mesh Faces(Mesh m, Vector3 p, Vector3 normal, float gap, float size = .9f)
    {
        Cut(m, p, normal, false, out var low, out var high); var o = new Half(); foreach (var (h, side) in new[] { (low, -1f), (high, 1f) }) { if (!h) continue; var v = h.vertices; var n = h.normals; var c = h.colors; var r = new List<Vector3>(); h.GetUVs(1, r); var t = h.triangles; for (int i = 0; i < t.Length; i += 3) { bool lid = true; for (int k = 0; k < 3; k++) lid &= Mathf.Abs(Vector3.Dot(v[t[i + k]] - p, normal)) < 2e-5f && Vector3.Dot(n[t[i + k]], normal) * side < -.99f; if (lid) for (int k = 0; k < 3; k++) { int q = t[i + k]; o.t.Add(o.Add(p + (v[q] - p) * size + normal * (side * gap), n[q], r[q] + normal * (side * .03f), c[q])); } } Object.Destroy(h); } return o.Make("Cut faces");
    }
    /// <summary>A hand is flat, so it is measured the way the blade goes through it.</summary>
    public static void Thick(Mesh m, Vector3 p, Vector3 axis, Vector3 down, ref Vector3 middle, ref float half) { float lo = 9, hi = -9; foreach (var v in m.vertices) { var q = v - middle; if (Mathf.Abs(Vector3.Dot(v - p, axis)) > .010f || (v - p).magnitude > .11f) continue; float d = Vector3.Dot(q, down); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d); } if (hi <= lo) return; middle += down * ((lo + hi) / 2); half = Mathf.Max((hi - lo) / 2, .008f); }
    /// <summary>The middle and the thickness of a limb at one place.</summary>
    public static void Girth(Mesh m, Vector3 p, Vector3 axis, out Vector3 middle, out float radius)
    {
        var s = Vector3.zero; int n = 0; var near = new List<Vector3>(); foreach (var v in m.vertices) { float d = Vector3.Dot(v - p, axis); if (Mathf.Abs(d) > .014f || (v - p).magnitude > .11f) continue; var q = v - axis * d; near.Add(q); s += q; n++; } if (n < 6) { middle = p; radius = .045f; return; } middle = s / n; radius = 0; foreach (var q in near) radius += (q - middle).magnitude; radius = Mathf.Min(radius / n * 1.08f, .07f);
    }
}

/// <summary>A cut end that slowly puffs up and goes red and purple.</summary>
public class Swell : MonoBehaviour
{
    Mesh mesh; Vector3[] v, go; Color[] c; float[] near; float age, next; public float Puff { get; private set; } [System.NonSerialized] public bool Calm; const float Time8 = 7;
    public static Swell On(Renderer r, Vector3 world, Vector3 normal)
    {
        var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) return null; var s = r.gameObject.AddComponent<Swell>(); s.mesh = Instantiate(f.sharedMesh); s.mesh.MarkDynamic(); f.sharedMesh = s.mesh; var p = r.transform.InverseTransformPoint(world); var n = r.transform.InverseTransformDirection(normal); s.v = s.mesh.vertices; s.c = s.mesh.colors; s.go = new Vector3[s.v.Length]; s.near = new float[s.v.Length];
        for (int i = 0; i < s.v.Length; i++) { var q = s.v[i] - p; float d = Vector3.Dot(q, n); float k = Mathf.Clamp01(1 - Mathf.Abs(d) / .065f); k *= k * (3 - 2 * k); var o = q - n * d; float rad = Mathf.Clamp01(o.magnitude / .045f); s.near[i] = k * rad; s.go[i] = o.normalized * (.0135f * k * rad * (.75f + .5f * Mathf.PerlinNoise(s.v[i].x * 60 + 5, s.v[i].z * 60 + s.v[i].y * 30 + 5))) ; } return s;
    }
    void Update()
    {
        if (!Calm && age >= Time8 || Calm && Puff <= 0 || (next -= Time.deltaTime) > 0) { age += Time.deltaTime; return; } next = .1f; age += Time.deltaTime; Puff = Calm ? Mathf.Max(0, Puff - .06f) : Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / Time8)); var a = new Vector3[v.Length]; var k = new Color[v.Length]; var sore = new Color(.34f, .05f, .09f); for (int i = 0; i < v.Length; i++) { a[i] = v[i] + go[i] * Puff; float al = c[i].a; k[i] = Color.Lerp(c[i], sore, near[i] * Puff * (al > .01f ? .75f : .25f)); k[i].a = Mathf.Lerp(al, al * .55f, near[i] * Puff); } mesh.vertices = a; mesh.colors = k;
    }
}
