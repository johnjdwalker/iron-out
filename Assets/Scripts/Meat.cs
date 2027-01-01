using System.Collections.Generic;
using UnityEngine;

/// <summary>An arm, or a slice of one, that came off. You can pick it up, and saw it into as many pieces as you like.</summary>
public class Meat : MonoBehaviour
{
    /// <summary>A stretch of upper arm, forearm or hand. Its transform sits where that part's joint would be.</summary>
    public class Seg { public Transform t; public int part; public float lo, hi; }
    public static readonly List<Meat> All = new List<Meat>(); const int Most = 18; public readonly List<Seg> segs = new List<Seg>(); public Rigidbody rb; public Grab grab; MaterialPropertyBlock block; readonly Vector4[] wounds = new Vector4[32], kinds = new Vector4[32], ends = new Vector4[32]; int count; readonly Cuts saws = new Cuts(); public Cuts Saws => saws; public bool Hangs => GetComponent<HangingArm>();
    public static Meat New(string name, Vector3 at, Quaternion rot)
    {
        var g = new GameObject(name) { layer = LayerMask.NameToLayer("Grab") }; g.transform.SetPositionAndRotation(at, rot); var m = g.AddComponent<Meat>(); m.block = new MaterialPropertyBlock(); m.rb = g.AddComponent<Rigidbody>(); m.grab = g.AddComponent<Grab>(); m.grab.rb = m.rb; m.rb.maxDepenetrationVelocity = 1.2f; m.rb.angularDamping = .6f; All.Add(m);
        for (int k = 0; All.Count > Most && k < All.Count - 1;) if (All[k].grab.Held || All[k].Hangs) k++; else { var old = All[k]; All.RemoveAt(k); old.End(); } return m;
    }
    void OnDestroy() { All.Remove(this); Saw.Grooves.RemoveAll(x => ReferenceEquals(x.meat, this)); }
    public static void Clear() { foreach (var m in All.ToArray()) if (m && !m.grab.Held && !m.Hangs) { All.Remove(m); m.End(); } }
    /// <summary>It goes away. The dummy gets the joints of his arm back first, because he still counts them as his.</summary>
    void End() { if (owner) foreach (var r in GetComponentsInChildren<Rigidbody>()) if (r != rb) { r.transform.SetParent(owner.transform, true); owner.Dry(r); } Destroy(gameObject); }
    public GoreDummy owner;
    public Seg Add(int part, Vector3 at, Quaternion rot, float lo, float hi) { var t = new GameObject("Part " + part) { layer = gameObject.layer }.transform; t.SetPositionAndRotation(at, rot); t.SetParent(transform, true); var s = new Seg { t = t, part = part, lo = lo, hi = hi }; segs.Add(s); return s; }
    public MeshRenderer Put(Seg s, Mesh mesh, Material mat, Vector3 at, Quaternion rot, bool flesh) { var z = Piece(mesh, mat, at, rot, s.t, flesh, gameObject.layer); z.SetPropertyBlock(block); return z; }
    public static MeshRenderer Piece(Mesh mesh, Material mat, Vector3 at, Quaternion rot, Transform on, bool flesh, int layer) { var e = new GameObject(flesh ? "Flesh" : "Bone") { layer = layer }; e.transform.SetPositionAndRotation(at, rot); e.transform.SetParent(on, true); e.AddComponent<MeshFilter>().sharedMesh = mesh; var z = e.AddComponent<MeshRenderer>(); z.sharedMaterial = mat; return z; }
    public void Sores(Vector4[] w, Vector4[] k, Vector4[] e, int n) { System.Array.Copy(w, wounds, 32); System.Array.Copy(k, kinds, 32); System.Array.Copy(e, ends, 32); count = n; Push(); }
    void Push() { block.SetVectorArray("_Wounds", wounds); block.SetVectorArray("_WoundKind", kinds); block.SetFloat("_WoundCount", count); block.SetVectorArray("_WoundEnd", ends); saws.Push(block); foreach (var r in GetComponentsInChildren<MeshRenderer>()) r.SetPropertyBlock(block); }
    int Slot() { int k = count < 32 ? count++ : Random.Range(0, 32); ends[k] = Vector4.zero; return k; }
    /// <summary>Gives every stretch a box that fits what is left of it.</summary>
    public void Shape()
    {
        float len = 0; foreach (var s in segs)
        {
            var old = s.t.Find("Shape"); if (old) { old.name = "Old"; old.GetComponent<Collider>().enabled = false; Destroy(old.gameObject); } var ax = Saw.Limb(s.part).normalized; var q = s.part % 3 == 2 ? Quaternion.LookRotation(Vector3.Cross(Vector3.right, ax), ax) : Quaternion.FromToRotation(Vector3.up, ax); var inv = Quaternion.Inverse(q); Vector3 lo = Vector3.one * 9, hi = -lo;
            foreach (Transform c in s.t) { if (c.name != "Flesh") continue; foreach (var v in c.GetComponent<MeshFilter>().sharedMesh.vertices) { var p = inv * (c.localPosition + c.localRotation * v); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } } if (lo.x > hi.x) continue; len += hi.y - lo.y;
            var h = new GameObject("Shape") { layer = gameObject.layer }; h.transform.SetParent(s.t, false); h.transform.localRotation = q; h.transform.localPosition = q * ((lo + hi) / 2); var b = h.AddComponent<BoxCollider>(); var z = hi - lo; b.size = new Vector3(z.x * .84f, Mathf.Max(.010f, z.y), z.z * .84f);
        }
        rb.mass = Mathf.Clamp(len * 3.2f, .3f, 2.2f); rb.ResetCenterOfMass(); rb.ResetInertiaTensor();
    }
    public void Steady() { if (rb.isKinematic) return; rb.linearVelocity *= .6f; rb.angularVelocity = Vector3.zero; }
    /// <summary>A piece on the floor comes up to the blade a little, because your fist can't go lower than the floor.</summary>
    public void Cling(Vector3 d) { if (rb.isKinematic || grab.Held) return; rb.linearVelocity = Vector3.ClampMagnitude(d / Time.fixedDeltaTime * .35f, 1.2f); }
    public void Gash(Groove g) { Saw.Open(g, saws, wounds, kinds, Slot); Steady(); Push(); }
    /// <summary>Sawn all the way: now there are two.</summary>
    public Meat Through(Groove g)
    {
        var s = g.seg; int q = segs.IndexOf(s); var w = s.t.TransformPoint(g.at); var n = s.t.TransformDirection(g.axis); foreach (var x in Saw.Grooves.ToArray()) if (ReferenceEquals(x.meat, this)) { saws.Drop(x); if (x != g) Saw.Grooves.Remove(x); } if (g.sore >= 0) kinds[g.sore].w = .45f;
        var o = New(name, w, transform.rotation); var hs = o.Add(s.part, s.t.position, s.t.rotation, g.u, s.hi); s.hi = g.u; var all = new List<Transform>(); foreach (Transform c in s.t) if (c.name is "Flesh" or "Bone") all.Add(c);
        foreach (var c in all)
        {
            bool flesh = c.name == "Flesh"; var f = c.GetComponent<MeshFilter>(); var r = c.GetComponent<MeshRenderer>(); var sw = c.GetComponent<Swell>(); Slicer.Split(f.sharedMesh, c.InverseTransformPoint(w), c.InverseTransformDirection(n), !flesh, out var low, out var high); if (sw) Destroy(sw);
            if (high) { var z = o.Put(hs, high, r.sharedMaterial, c.position, c.rotation, flesh); if (flesh) Swell.On(z, w, n); } if (low) { f.sharedMesh = low; if (flesh) Swell.On(r, w, n); } else { c.name = "Old"; Destroy(c.gameObject); }
        }
        for (int k = segs.Count - 1; k > q; k--) { segs[k].t.SetParent(o.transform, true); o.segs.Insert(1, segs[k]); segs.RemoveAt(k); }
        o.Sores(wounds, kinds, ends, count); Push(); Shape(); o.Shape(); if (!rb.isKinematic) o.rb.linearVelocity = rb.linearVelocity; o.rb.AddForce(n * .35f + Vector3.up * .25f, ForceMode.VelocityChange); for (int k = 0; k < 2; k++) Blood.I.Spray(w, n * (k * 2 - 1) + Vector3.up * .5f, 1.5f); return o;
    }
}

public partial class GoreDummy
{
    readonly bool[] taken = new bool[9]; readonly Groove[] capOn = new Groove[9]; /// <summary>The first part of the loose arm this belongs to, or -1 while it is still on his body.</summary>
    int LooseFrom(int k) { int b = k < 6 ? 3 : 6, s = k; while (s > b && !parts[s].cut) s--; return parts[s].cut ? s : -1; }
    /// <summary>Nothing drips from a part that is gone.</summary>
    public void Dry(Rigidbody r) { bleeds.RemoveAll(b => parts[b.part].rb == r); }
    public bool Loose(int k) { int s = LooseFrom(k); return s >= 0 && !parts[s].rb.GetComponent<HangingArm>(); } public bool Taken(int k) => taken[k];
    /// <summary>An arm that came off him becomes something you can cut up.</summary>
    public Meat Loosen(int k)
    {
        int s = LooseFrom(k); if (s < 0 || taken[s]) return null; int e = s, b = k < 6 ? 3 : 6; while (e < b + 2 && !parts[e + 1].cut) e++; var rb = parts[s].rb; var m = Meat.New("His arm", rb.worldCenterOfMass, rb.rotation); litter.Add(m.gameObject); m.owner = this; m.Sores(wounds, kinds, ends, woundCount);
        if (capOn[s] != null)
        {
            var g = capOn[s]; var pf = DummyStand.I.prefab.parts[s - 1]; var off = pf.rb.transform.InverseTransformPoint(pf.piece.transform.position); Meat.Seg q = null; var all = new List<Transform>(); foreach (Transform c in rb.transform) if (c.name.StartsWith("Sawn ")) all.Add(c); foreach (var c in all) if (c.name == "Sawn " + pf.piece.name) q = m.Add(s - 1, c.position - c.rotation * off, c.rotation, g.u, 1);
            if (q != null) foreach (var c in all) { var r = c.GetComponent<MeshRenderer>(); extra.Remove(r); c.name = c.name == "Sawn " + pf.piece.name ? "Flesh" : "Bone"; c.gameObject.layer = m.gameObject.layer; c.SetParent(q.t, true); }
        }
        for (int i = s; i <= e; i++)
        {
            Reveal(i); var T = parts[i].rb.transform; var q = m.Add(i, T.position, T.rotation, 0, endAt[i]); if (parts[i].piece) { var r = parts[i].piece; var z = m.Put(q, r.GetComponent<MeshFilter>().sharedMesh, r.sharedMaterial, r.transform.position, r.transform.rotation, true); if (LastStump == r) LastStump = z; } foreach (var r in parts[i].bones) if (r) { m.Put(q, r.GetComponent<MeshFilter>().sharedMesh, r.sharedMaterial, r.transform.position, r.transform.rotation, false); r.enabled = false; }
        }
        foreach (var x in Saw.Grooves.ToArray()) if (x.d == this && x.part >= s && x.part <= e) { saws.Drop(x); Saw.Grooves.Remove(x); } Hand who = null; foreach (var h in PlayerBody.Hands) if (h && h.dummy == this && h.Holds >= s && h.Holds <= e) { h.LetGo(); who = h; }
        var v = rb.linearVelocity; for (int i = s; i <= e; i++) { taken[i] = true; parts[i].loose = true; var T = parts[i].rb; foreach (var w in T.GetComponentsInChildren<Weapon>()) w.Unstick(); foreach (var c in T.GetComponentsInChildren<Collider>()) c.enabled = false; if (parts[i].joint) Destroy(parts[i].joint); parts[i].joint = null; parts[i].cut = true; T.isKinematic = true; T.interpolation = RigidbodyInterpolation.None; } for (int i = s; i <= e; i++) parts[i].rb.transform.SetParent(m.transform, true);
        m.Shape(); m.rb.linearVelocity = v; Redraw(); Push(); if (who) m.grab.Take(who); return m;
    }
}
