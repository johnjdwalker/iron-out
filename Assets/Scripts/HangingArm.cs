using System.Collections.Generic;
using UnityEngine;

/// <summary>An arm that is sawn more than halfway: it cracks, bends down and hangs on a strap of flesh, like a branch before it snaps. Saw the strap to get it off.</summary>
public class HangingArm : MonoBehaviour
{
    Groove g; Rigidbody rb; Transform on; Vector3 p0, spin; Quaternion q0, off = Quaternion.identity; LayerMask old; readonly List<(Vector3 p, Color c)> rim = new List<(Vector3, Color)>(); float deepest; Mesh mesh; GameObject strap; public float Bend => Quaternion.Angle(Quaternion.identity, off); const int Rows = 5;
    public static HangingArm On(Rigidbody rb, Groove g, MaterialPropertyBlock look)
    {
        var h = rb.gameObject.AddComponent<HangingArm>(); h.g = g; h.rb = rb; h.on = g.T; var inv = Quaternion.Inverse(h.on.rotation); h.p0 = inv * (rb.transform.position - h.on.position); h.q0 = inv * rb.transform.rotation; if (!rb.isKinematic) rb.linearVelocity = rb.angularVelocity = Vector3.zero; rb.isKinematic = true; h.old = rb.excludeLayers; rb.excludeLayers = ~0;
        var pf = DummyStand.I.prefab.parts[g.part]; var shift = pf.rb.transform.InverseTransformPoint(pf.piece.transform.position); foreach (var (p, c) in Slicer.Rim(pf.piece.GetComponent<MeshFilter>().sharedMesh, g.at - shift, g.axis)) { h.rim.Add((p + shift, c)); h.deepest = Mathf.Max(h.deepest, Vector3.Dot(p + shift - g.at, g.down)); }
        h.strap = new GameObject("Strap of flesh"); h.mesh = new Mesh { name = "Strap" }; h.mesh.MarkDynamic(); h.strap.AddComponent<MeshFilter>().sharedMesh = h.mesh; var r = h.strap.AddComponent<MeshRenderer>(); r.sharedMaterial = pf.piece.sharedMaterial; r.SetPropertyBlock(look); g.hang = h; h.Follow(0); return h;
    }
    void LateUpdate() { if (g.d) Follow(Time.deltaTime); else if (!on) Destroy(strap); }
    public void Follow(float dt)
    {
        if (!on || !rb) return; Vector3 ax = on.rotation * g.axis, dn = on.rotation * g.down; float p = Mathf.Clamp01((g.cut - .5f) / .42f); var dir = (ax + dn * (.40f + 1.35f * p) + Vector3.down * (.35f + .95f * p)).normalized; float gap = Vector3.Dot(dir, dn); if (gap < .22f) dir = (dir + dn * (.22f - gap)).normalized;
        if (dt > 0) { dt = Mathf.Min(dt, .03f); (Quaternion.FromToRotation(ax, dir) * Quaternion.Inverse(off)).ToAngleAxis(out float a, out var v); if (a > 180) a -= 360; if (!float.IsInfinity(v.x)) spin += v * (a * 85 * dt); spin *= Mathf.Exp(-5.5f * dt); float s = spin.magnitude; if (s > .01f) off = Quaternion.AngleAxis(s * dt, spin / s) * off; }   // it swings a little before it settles
        var hinge = on.position + on.rotation * (g.at + g.down * (deepest * .92f)); transform.SetPositionAndRotation(hinge + off * (on.position + on.rotation * p0 - hinge), off * on.rotation * q0); Stretch(hinge);
    }
    void Stretch(Vector3 hinge)
    {
        float limit = deepest * (2 * g.cut - 1); int n = rim.Count; var v = new List<Vector3>(); var c = new List<Color>(); var r = new List<Vector3>(); var t = new List<int>(); var mid = on.position + on.rotation * (g.at + g.down * ((limit + deepest) / 2)); Color red = new Color(.34f, .02f, .018f, 0), dark = new Color(.16f, .008f, .008f, 0);
        for (int layer = 0; layer < 2; layer++)
        {
            int first = v.Count; for (int i = 0; i < n; i++) { var q = rim[i].p; if (layer == 1) { q = g.at + (q - g.at) * .72f; q -= g.axis * Vector3.Dot(q - g.at, g.axis); } var a = on.position + on.rotation * q; var b = hinge + off * (a - hinge); for (int k = 0; k < Rows; k++) { float u = k / (Rows - 1f), pinch = Mathf.Sin(u * Mathf.PI); var w = Vector3.Lerp(a, b, u); w = Vector3.Lerp(w, mid + off * Vector3.zero, pinch * (layer == 0 ? .16f : .30f)) ; v.Add(w); c.Add(layer == 0 ? Color.Lerp(rim[i].c, red, .35f + .65f * pinch) : Color.Lerp(red, dark, pinch)); r.Add(PlayerBody.Rest[g.part] + q + g.axis * (.02f * u)); } }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; if (Vector3.Dot(rim[i].p - g.at, g.down) < limit || Vector3.Dot(rim[j].p - g.at, g.down) < limit || (rim[i].p - rim[j].p).magnitude > .03f) continue; for (int k = 0; k < Rows - 1; k++) { int p = first + i * Rows + k, q = first + j * Rows + k; t.AddRange(new[] { p, q, p + 1, q, q + 1, p + 1, p, p + 1, q, q, p + 1, q + 1 }); } }
        }
        mesh.Clear(); mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(1, r); mesh.SetTriangles(t, 0); var nn = new Vector3[v.Count]; for (int i = 0; i < nn.Length; i++) nn[i] = (v[i] - mid).normalized; mesh.normals = nn; mesh.RecalculateBounds();
    }
    /// <summary>The last of it is cut: now it really falls.</summary>
    public void Release() { if (strap) Destroy(strap); g.hang = null; if (rb) { rb.excludeLayers = old; rb.isKinematic = false; } Destroy(this); }
    void OnDestroy() { if (strap) Destroy(strap); }
}
