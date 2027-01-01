using UnityEngine;

/// <summary>A wet rope: the guts that stretch between two halves, or the nerve an eye hangs from.</summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GutRope : MonoBehaviour
{
    public Transform a, b; public Vector3 la, lb; public float length = .9f, radius = .012f, snap = 1.5f; public int count = 20; public float floor = -100; public bool lumpy = true;
    public System.Action onSnap; public Transform bowl; public Vector3 bowlAt; public float bowlR;   // guts rest in the lower half instead of falling through it
    /// <summary>The outside of a torn piece, so a vein can lie on it without sinking in.</summary>
    public class Shell
    {
        const int H = 20, A = 32; readonly float[,] far = new float[H, A]; readonly Vector2 mid; readonly float lo, hi; public readonly Transform t; readonly Matrix4x4 toRest, fromRest;
        public Shell(Mesh m, Transform holder, Matrix4x4 rest)   // rest: from the holder's space to the standing pose
        {
            t = holder; toRest = rest; fromRest = rest.inverse; var v = m.vertices; var b = m.bounds; var c = rest.MultiplyPoint3x4(b.center); mid = new Vector2(c.x, c.z); lo = c.y - b.extents.y; hi = c.y + b.extents.y;
            foreach (var x in v) { var p = rest.MultiplyPoint3x4(x); int h = Row(p.y), a = Col(p); far[h, a] = Mathf.Max(far[h, a], new Vector2(p.x - mid.x, p.z - mid.y).magnitude); }
        }
        int Row(float y) => Mathf.Clamp((int)((y - lo) / (hi - lo) * H), 0, H - 1); int Col(Vector3 p) => (int)((Mathf.Atan2(p.z - mid.y, p.x - mid.x) / (2 * Mathf.PI) + 1) * A) % A;
        float Far(int h, int a) => Mathf.Max(far[h, a], Mathf.Max(far[h, (a + 1) % A], far[h, (a + A - 1) % A]));
        public Vector3 Out(Vector3 w, float r)
        {
            var p = toRest.MultiplyPoint3x4(t.InverseTransformPoint(w)); if (p.y < lo || p.y > hi) return w; var d = new Vector2(p.x - mid.x, p.z - mid.y); float l = d.magnitude, f = Far(Row(p.y), Col(p)); if (l < 1e-4f || l > f + r || f == 0) return w; d *= (f + r) / l; return t.TransformPoint(fromRest.MultiplyPoint3x4(new Vector3(mid.x + d.x, p.y, mid.y + d.y)));
        }
    }
    public Shell[] shells; public bool drips; float drip; float taper = 1;
    Vector3[] p, q; Mesh mesh; Vector3[] v, n; Color[] c; const int Sides = 7;

    public static GutRope Make(Material m, Transform a, Vector3 wa, Transform b, Vector3 wb, float length, float radius, int count, Color color, bool lumpy)
    {
        var r = new GameObject("Guts").AddComponent<GutRope>(); r.GetComponent<MeshRenderer>().sharedMaterial = m; r.a = a; r.b = b; r.la = a.InverseTransformPoint(wa); r.lb = b ? b.InverseTransformPoint(wb) : wb;
        r.length = length; r.radius = radius; r.count = count; r.lumpy = lumpy; r.Build(wa, wb, color); return r;
    }
    void Build(Vector3 wa, Vector3 wb, Color color)
    {
        p = new Vector3[count]; q = new Vector3[count]; for (int i = 0; i < count; i++) p[i] = q[i] = Vector3.Lerp(wa, wb, i / (count - 1f)) + Random.insideUnitSphere * .012f;
        v = new Vector3[count * Sides]; n = new Vector3[v.Length]; c = new Color[v.Length]; var rest = new Vector3[v.Length]; var t = new int[(count - 1) * Sides * 6]; int k = 0;
        for (int i = 0; i < v.Length; i++) { float s = .8f + .35f * Mathf.PerlinNoise(i / Sides * .9f, 3); c[i] = color * s; c[i].a = 0; rest[i] = new Vector3(i % Sides * .004f, i / Sides * .03f, 5); }
        for (int i = 0; i < count - 1; i++) for (int j = 0; j < Sides; j++) { int j2 = (j + 1) % Sides, x = i * Sides + j, y = i * Sides + j2, z = x + Sides, w = y + Sides; t[k++] = x; t[k++] = z; t[k++] = y; t[k++] = y; t[k++] = z; t[k++] = w; }
        taper = b ? 1 : .35f; mesh = new Mesh { name = "Guts" }; mesh.MarkDynamic(); mesh.vertices = v; mesh.colors = c; mesh.SetUVs(1, rest); mesh.triangles = t; GetComponent<MeshFilter>().sharedMesh = mesh; Draw();
    }
    public void Tick(float dt)
    {
        if (p == null) return;
        for (int i = 0; i < count; i++) { var vel = (p[i] - q[i]) * .985f; q[i] = p[i]; p[i] += vel + Physics.gravity * dt * dt; if (p[i].y < floor + radius) { p[i].y = floor + radius; q[i] = Vector3.Lerp(q[i], p[i], .5f); } }
        if (bowl) { var c = bowl.TransformPoint(bowlAt); for (int i = 0; i < count; i++) { var o = p[i] - c; if (o.sqrMagnitude < bowlR * bowlR && o.y < 0) { p[i].y = c.y; q[i] = Vector3.Lerp(q[i], p[i], .6f); } } }
        float seg = length / (count - 1);
        if (drips && (drip -= dt) < 0) { drip = Random.Range(.5f, 1.4f); Blood.I.Drop(p[count - 1], Vector3.zero, .6f); }
        for (int it = 0; it < 14; it++)
        {
            if (a) p[0] = a.TransformPoint(la); if (b) p[count - 1] = b.TransformPoint(lb);
            for (int i = 0; i < count - 1; i++) { var d = p[i + 1] - p[i]; float l = d.magnitude; if (l < 1e-5f) continue; d *= (l - seg) / l; bool f0 = i == 0 && a, f1 = i == count - 2 && b; p[i] += d * (f0 ? 0 : f1 ? 1 : .5f); p[i + 1] -= d * (f1 ? 0 : f0 ? 1 : .5f); }
        }
        if (shells != null) foreach (var s in shells) if (s.t) for (int i = 1; i < count; i++) { var o = s.Out(p[i], radius * 1.3f); if (o != p[i]) { p[i] = o; q[i] = Vector3.Lerp(q[i], o, .7f); } }
        if (a && b && (a.TransformPoint(la) - b.TransformPoint(lb)).magnitude > length * snap) { a = null; onSnap?.Invoke(); onSnap = null; }
        Draw();
    }
    void Draw()
    {
        var up = Vector3.right;
        for (int i = 0; i < count; i++)
        {
            var d = (p[Mathf.Min(i + 1, count - 1)] - p[Mathf.Max(i - 1, 0)]).normalized; var s = Vector3.Cross(d, up); if (s.sqrMagnitude < .01f) s = Vector3.Cross(d, Vector3.forward); s.Normalize(); up = Vector3.Cross(s, d);
            float r = radius * Mathf.Lerp(1, taper, i / (count - 1f)) * (lumpy ? .82f + .32f * Mathf.Abs(Mathf.Sin(i * 1.7f)) : 1); for (int j = 0; j < Sides; j++) { float t = j * Mathf.PI * 2 / Sides; var o = s * Mathf.Cos(t) + up * Mathf.Sin(t); v[i * Sides + j] = transform.InverseTransformPoint(p[i] + o * r); n[i * Sides + j] = transform.InverseTransformDirection(o); }
        }
        mesh.vertices = v; mesh.normals = n; mesh.RecalculateBounds();
    }
    void FixedUpdate() => Tick(Time.fixedDeltaTime);
}
