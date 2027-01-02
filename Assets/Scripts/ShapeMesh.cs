using System.Collections.Generic;
using UnityEngine;

public enum MetalShape { SquarePlate, LongPlate, Circle, Triangle, Star, Ring, SquareBar, RoundBar, Pipe, Ball, Spike }
/// <summary>Makes the mesh for a piece of metal in any size, with round edges. Long things lie along x, plates lie flat.</summary>
public static class ShapeMesh
{
    public static readonly string[] Names = { "SQUARE PLATE", "LONG PLATE", "CIRCLE", "TRIANGLE", "STAR", "RING", "SQUARE BAR", "ROUND BAR", "PIPE", "BALL", "SPIKE" };
    static List<Vector3> v, n; static List<Vector2> uv; static List<int> t;
    static void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc)
    {
        var f = Vector3.Cross(b - a, c - a); if (f.sqrMagnitude < 1e-14f) return; if (Vector3.Dot(f, na + nb + nc) < 0) { (b, c) = (c, b); (nb, nc) = (nc, nb); f = -f; } int k = v.Count; v.Add(a); v.Add(b); v.Add(c); n.Add(na); n.Add(nb); n.Add(nc); t.Add(k); t.Add(k + 1); t.Add(k + 2);
        foreach (var p in new[] { a, b, c }) uv.Add(Mathf.Abs(f.y) >= Mathf.Abs(f.x) && Mathf.Abs(f.y) >= Mathf.Abs(f.z) ? new Vector2(p.x, p.z) : Mathf.Abs(f.x) > Mathf.Abs(f.z) ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
    }
    static void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd) { Tri(a, b, c, na, nb, nc); Tri(a, c, d, na, nc, nd); }
    /// <summary>A flat outline (x, z) with thickness. Every corner of the outline is a real edge, with a small round bevel above and below.</summary>
    static void Slab(List<Vector2> o, float h, float e)
    {
        float small = 9; for (int i = 0; i < o.Count; i++) { var a = o[i]; var b = o[(i + 1) % o.Count]; small = Mathf.Min(small, Mathf.Abs(a.x * b.y - a.y * b.x) / (b - a).magnitude); } e = Mathf.Min(e, h * .4f, small * .3f); float k = 1 - e / small; var prof = new (float s, float y)[] { (k, -h / 2), (1 - (1 - k) * .29f, -h / 2 + e * .29f), (1, -h / 2 + e), (1, h / 2 - e), (1 - (1 - k) * .29f, h / 2 - e * .29f), (k, h / 2) };
        for (int i = 0; i < o.Count; i++)
        {
            Vector2 a = o[i], b = o[(i + 1) % o.Count]; var d = b - a; var side = new Vector3(d.y, 0, -d.x).normalized; if (Vector3.Dot(side, new Vector3(a.x + b.x, 0, a.y + b.y)) < 0) side = -side; Vector3 P(Vector2 q, int j) => new Vector3(q.x * prof[j].s, prof[j].y, q.y * prof[j].s);
            var ns = new[] { Vector3.down, (side + Vector3.down).normalized, side, side, (side + Vector3.up).normalized, Vector3.up }; for (int j = 0; j < 5; j++) Quad(P(a, j), P(b, j), P(b, j + 1), P(a, j + 1), ns[j], ns[j], ns[j + 1], ns[j + 1]);
            Tri(new Vector3(0, h / 2, 0), P(a, 5), P(b, 5), Vector3.up, Vector3.up, Vector3.up); Tri(new Vector3(0, -h / 2, 0), P(a, 0), P(b, 0), Vector3.down, Vector3.down, Vector3.down);
        }
    }
    /// <summary>A shape turned on a lathe from (radius, height). Smooth sections bend evenly; the others keep their edges.</summary>
    static void Lathe(Vector2[] p, int seg, bool along, bool closed, bool smooth)
    {
        int m = p.Length; Vector2 Nor(int i) { var d = p[(i + 1) % m] - p[i % m]; return new Vector2(d.y, -d.x).normalized; }
        for (int i = 0; i < (closed ? m : m - 1); i++)
        {
            Vector2 a = p[i], b = p[(i + 1) % m], na = Nor(i), nb = na; if (smooth) { na = closed || i > 0 ? (Nor((i + m - 1) % m) + na).normalized : new Vector2(0, -1); nb = closed || i < m - 2 ? (Nor((i + 1) % m) + nb).normalized : new Vector2(0, 1); }
            for (int k = 0; k < seg; k++) { float q = k * 2 * Mathf.PI / seg, r = (k + 1) * 2 * Mathf.PI / seg; Vector3 At(Vector2 s, float g) => along ? new Vector3(s.y, s.x * Mathf.Cos(g), s.x * Mathf.Sin(g)) : new Vector3(s.x * Mathf.Cos(g), s.y, s.x * Mathf.Sin(g)); Quad(At(a, q), At(a, r), At(b, r), At(b, q), At(na, q), At(na, r), At(nb, r), At(nb, q)); }
        }
    }
    static Vector2[] Rod(float r, float l, float e) => new[] { new Vector2(0, -l / 2), new Vector2(r - e, -l / 2), new Vector2(r - e * .29f, -l / 2 + e * .29f), new Vector2(r, -l / 2 + e), new Vector2(r, l / 2 - e), new Vector2(r - e * .29f, l / 2 - e * .29f), new Vector2(r - e, l / 2), new Vector2(0, l / 2) };
    /// <summary>s is how long or wide it is, h how thick, both in metres.</summary>
    public static Mesh Make(MetalShape shape, float s, float h)
    {
        v = new List<Vector3>(); n = new List<Vector3>(); uv = new List<Vector2>(); t = new List<int>(); var o = new List<Vector2>(); const float E = .004f; float r = s / 2; h = Mathf.Min(h, shape is MetalShape.SquarePlate or MetalShape.LongPlate or MetalShape.Circle or MetalShape.Triangle or MetalShape.Star ? s : s * .8f);
        void Rect(float w, float d) { o.Add(new Vector2(-w, -d)); o.Add(new Vector2(w, -d)); o.Add(new Vector2(w, d)); o.Add(new Vector2(-w, d)); }
        switch (shape)
        {
            case MetalShape.SquarePlate: Rect(r, r); Slab(o, h, E); break; case MetalShape.LongPlate: Rect(r, r * .35f); Slab(o, h, E); break; case MetalShape.SquareBar: Rect(r, h / 2); Slab(o, h, E); break;
            case MetalShape.Triangle: for (int k = 0; k < 3; k++) { float a = (90 + k * 120) * Mathf.Deg2Rad; o.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * .577f); } Slab(o, h, E); break;
            case MetalShape.Star: for (int k = 0; k < 10; k++) { float a = (90 + k * 36) * Mathf.Deg2Rad; o.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (k % 2 == 0 ? r : r * .45f)); } Slab(o, h, E); break;
            case MetalShape.Circle: Lathe(Rod(r, h, Mathf.Min(E, h * .4f, r * .4f)), 48, false, false, false); break; case MetalShape.RoundBar: Lathe(Rod(h / 2, s, Mathf.Min(E, h * .2f)), 28, true, false, false); break;
            case MetalShape.Pipe: { float q = h / 2, i = q * .74f; Lathe(new[] { new Vector2(i, -r), new Vector2(q, -r), new Vector2(q, r), new Vector2(i, r) }, 32, true, true, false); break; }
            case MetalShape.Ring: { h = Mathf.Min(h, r * .8f); var c = new Vector2[12]; for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6; c[k] = new Vector2(r - h / 2 + Mathf.Cos(a) * h / 2, Mathf.Sin(a) * h / 2); } Lathe(c, 48, false, true, true); break; }
            case MetalShape.Ball: { var c = new Vector2[17]; for (int k = 0; k < 17; k++) { float a = (-90 + k * 11.25f) * Mathf.Deg2Rad; c[k] = new Vector2(k is 0 or 16 ? 0 : Mathf.Cos(a) * r, Mathf.Sin(a) * r); } Lathe(c, 32, false, false, true); break; }
            default: Lathe(new[] { new Vector2(0, -r), new Vector2(h / 2, -r), new Vector2(h / 2, -r + .004f), new Vector2(.0006f, r), new Vector2(0, r) }, 28, true, false, false); break;
        }
        var m = new Mesh { name = Names[(int)shape] }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); var c4 = new Color[v.Count]; System.Array.Fill(c4, Color.white); m.colors = c4; m.SetTriangles(t, 0); m.RecalculateBounds(); m.RecalculateTangents(); return m;
    }
    /// <summary>What a finished part has to be cut from: the closest simple shape, and its length to the next 5 cm.</summary>
    public static (MetalShape shape, int cm) Closest(Mesh m)
    {
        var b = m.bounds; var s = b.size; int a = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2, c = -1; for (int k = 0; k < 3; k++) if (k != a && (c < 0 || s[k] < s[c])) c = k; int mid = 3 - a - c; int cm = Mathf.Clamp(Mathf.RoundToInt(s[a] * 20) * 5, 5, 60); bool bar = s[c] > s[mid] * .62f && s[a] > s[mid] * 1.5f, lump = !bar && s[c] > s[mid] * .62f; int i = bar ? c : a, j = mid; float far = 0;
        foreach (var p in m.vertices) { var q = p - b.center; far = Mathf.Max(far, new Vector2(q[i] / Mathf.Max(s[i] / 2, .001f), q[j] / Mathf.Max(s[j] / 2, .001f)).magnitude); } bool round = far < 1.13f;
        return (bar ? round ? MetalShape.RoundBar : MetalShape.SquareBar : lump ? round ? MetalShape.Ball : MetalShape.SquareBar : s[a] > s[mid] * 1.45f ? MetalShape.LongPlate : round ? MetalShape.Circle : MetalShape.SquarePlate, cm);
    }
}
