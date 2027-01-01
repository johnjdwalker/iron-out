using System.Collections.Generic;
using UnityEngine;

/// <summary>One cut in an arm. It stays there when you stop, so you can carry on later. Without a dummy it is in your own arm.</summary>
public class Cuts
{
    readonly Vector4[] at = new Vector4[4], down = new Vector4[4], axis = new Vector4[4]; readonly Groove[] own = new Groove[4]; int count;
    public void Set(Groove g) { int i = System.Array.IndexOf(own, g); if (i < 0) { i = System.Array.FindIndex(own, x => x == null || x.cut >= 1); if (i < 0) i = 0; Drop(own[i]); own[i] = g; count = Mathf.Max(count, i + 1); } var p = g.Rest - g.down * g.r * 1.5f; at[i] = new Vector4(p.x, p.y, p.z, .0045f + .0035f * g.cut); down[i] = new Vector4(g.down.x, g.down.y, g.down.z, g.r * (.5f + 2 * g.cut) + .004f); axis[i] = new Vector4(g.axis.x, g.axis.y, g.axis.z, .10f); }
    public void Drop(Groove g) { if (g == null) return; if (g.faces) Object.Destroy(g.faces); int i = System.Array.IndexOf(own, g); if (i >= 0) { own[i] = null; at[i].w = 0; } }
    public void Clear() { foreach (var g in (Groove[])own.Clone()) Drop(g); count = 0; }
    public void Push(MaterialPropertyBlock b) { b.SetVectorArray("_CutAt", at); b.SetVectorArray("_CutDown", down); b.SetVectorArray("_CutAxis", axis); b.SetFloat("_CutCount", count); }
}
public class Groove { public GameObject faces; public HangingArm hang; public GoreDummy d; public Meat meat; public Meat.Seg seg; /// <summary>In your own arm.</summary>
    public bool Own => ReferenceEquals(d, null) && ReferenceEquals(meat, null); public int part, sore = -1; public Vector3 at, axis, down; public float r, cut, u; public Transform T => d ? d.parts[part].rb ? d.parts[part].rb.transform : null : meat ? seg.t : Own ? PlayerLife.I.Seat(part) : null; public Vector3 Rest => PlayerBody.Rest[part] + at; }

/// <summary>Saws through an arm: push the edge on it and draw the blade back and forth. Flesh first, then the bone, then the rest.</summary>
public class Saw
{
    public readonly Groove g; readonly Weapon w; float last, sound; bool has; public static readonly List<Groove> Grooves = new List<Groove>(); const float Bone0 = .36f, Bone1 = .64f; public bool OnBone => !g.hang && g.cut > Bone0 && g.cut < Bone1;
    Saw(Weapon w, Groove g) { this.w = w; this.g = g; }
    static void Closest(Vector3 a, Vector3 b, Vector3 c, Vector3 d, out Vector3 p, out Vector3 q, out float t)
    {
        Vector3 u = b - a, v = d - c, r = a - c; float A = u.sqrMagnitude, E = v.sqrMagnitude, F = Vector3.Dot(v, r), C = Vector3.Dot(u, r), B = Vector3.Dot(u, v), den = A * E - B * B; float s = den > 1e-9f ? Mathf.Clamp01((B * F - C * E) / den) : .5f; t = Mathf.Clamp01((B * s + F) / E); s = Mathf.Clamp01((B * t - C) / A); p = a + u * s; q = c + v * t;
    }
    /// <summary>From the start of a part to its end: shoulder to elbow, elbow to wrist, wrist to fingertips.</summary>
    public static Vector3 Limb(int p) => p % 3 == 2 ? new Vector3(p == 5 ? .08f : -.08f, -.72f, .69f).normalized * .24f : PlayerBody.Rest[p + 1] - PlayerBody.Rest[p];
    /// <summary>Does this blade lie on an arm?</summary>
    public static Saw Try(Weapon w, Vector3 a, Vector3 b)
    {
        Saw Look(GoreDummy d, Meat m, Meat.Seg sg, int part)
        {
            var T = d ? d.parts[part].rb.transform : m ? sg.t : PlayerLife.I.Seat(part); var L = Limb(part); float len = L.magnitude; bool paw = part % 3 == 2; Vector3 c0 = T.position, c1 = T.position + T.rotation * L; Closest(a, b, c0, c1, out var p, out var q, out float u); if ((p - q).magnitude > .11f || u < (m ? .02f : paw ? .12f : .10f) || u > (m ? .98f : paw ? .86f : .96f) || Mathf.Abs(Vector3.Dot((b - a).normalized, (c1 - c0).normalized)) > .8f) return null;
            var old = Grooves.Find(x => ReferenceEquals(x.d, d) && ReferenceEquals(x.meat, m) && x.part == part && Mathf.Abs(x.u - u) * L.magnitude < .05f); if (old == null && (d ? u > d.Left(part) || d.Taken(part) : m ? u < sg.lo + .014f / len || u > sg.hi - .014f / len : !PlayerLife.I.CanSaw(w.grab.main.other, part, u * len))) return null; if (old != null && old.cut < .06f) { Grooves.Remove(old); (d ? d.Saws : m ? m.Saws : PlayerLife.I.Saws).Drop(old); old = null; } var g = old; if (g == null) { g = new Groove { d = d, meat = m, seg = sg, part = part, u = u, axis = L.normalized }; Slicer.Girth(DummyStand.I.prefab.parts[part].piece.GetComponent<MeshFilter>().sharedMesh, L * u, g.axis, out g.at, out g.r); }
            var toward = Quaternion.Inverse(T.rotation) * (p - T.position) - g.at; toward -= g.axis * Vector3.Dot(toward, g.axis); if (paw) { var bd = T.InverseTransformDirection((b - a).normalized); toward -= bd * Vector3.Dot(toward, bd); } var face = T.InverseTransformDirection(w.transform.right * Mathf.Sign(w.def.EdgeAt.x + .0001f)); var into = Vector3.Cross(g.axis, T.InverseTransformDirection((b - a).normalized)).normalized; if (Vector3.Dot(into, face) < 0) into = -into; if (Vector3.Dot(into, face) < .55f) return null; if (old == null && paw) Slicer.Thick(DummyStand.I.prefab.parts[part].piece.GetComponent<MeshFilter>().sharedMesh, L * u, g.axis, into, ref g.at, ref g.r);   // the flat of the blade does not saw
            if (old == null) { if (toward.magnitude > g.r + (m ? .060f : .030f) || Vector3.Dot(toward, into) > g.r * .5f) return null; g.down = into; Grooves.Add(g); if (Grooves.Count > 24) Grooves.RemoveAt(0); } else if (Vector3.Dot(into, g.down) < .6f || toward.magnitude > g.r + (m ? .060f : .02f)) return null; return new Saw(w, g);
        }
        Grooves.RemoveAll(x => x.cut >= 1 || !x.d && !ReferenceEquals(x.d, null) || !x.meat && !ReferenceEquals(x.meat, null)); var dm = DummyStand.I ? DummyStand.I.dummy : null; if (dm) for (int k = 3; k < 9; k++) { if (!dm.parts[k].rb) continue; var s = Look(dm, null, null, k); if (s == null) continue; if (!dm.Loose(k)) return s; if (w.sharp < .45f) return s; var m = dm.Loosen(k); if (!m) return s; var sg = m.segs.Find(x => x.part == k); return sg == null ? null : Look(null, m, sg, k); }
        for (int q = Meat.All.Count - 1; q >= 0; q--) { var m = Meat.All[q]; if (!m || m.Hangs || (m.transform.position - a).sqrMagnitude > .6f) continue; for (int k = 0; k < m.segs.Count; k++) { var s = Look(null, m, m.segs[k], m.segs[k].part); if (s != null) return s; } }
        var h = w.grab.main; if (Settings.SelfHurt && h && !w.grab.second && !h.other.held) for (int k = h.right ? 6 : 3, e = k + 3; k < e; k++) { var s = Look(null, null, null, k); if (s != null) return s; } return null;
    }
    public bool Over { get; private set; } public string Info = "";
    /// <summary>Moves the blade to where the cut lets it be. It sinks in only as fast as you saw.</summary>
    public Vector3 Guide(Vector3 pos, Quaternion rot, Vector3 a, Vector3 b)
    {
        var T = g.T; if (!T || Over) { Over = true; return pos; } var G = T.position + T.rotation * g.at; var ax = T.TransformDirection(g.axis); var dn = T.TransformDirection(g.down); Vector3 e0 = pos + rot * a, e1 = pos + rot * b, ed = (e1 - e0).normalized; float x = Mathf.Clamp(Vector3.Dot(G - e0, ed), 0, (e1 - e0).magnitude); var q = e0 + ed * x - G; float s = Vector3.Dot(q, dn), along = Vector3.Dot(q, ax), deep = -g.r + 2 * g.r * g.cut + .004f; if (Vector3.Dot(rot * Vector3.right * Mathf.Sign(a.x + .0001f), dn) < .35f || s < -g.r - (g.meat ? .11f : .035f) || Mathf.Abs(along) > .17f || q.magnitude > .28f) { Debug.Log($"[Iron] saw left: s {s:0.000} along {along:0.000} q {q.magnitude:0.000} r {g.r:0.000} cut {g.cut:0.00}"); Over = true; return pos; }
        Info = $"s {s:0.000} deep {deep:0.000} along {along:0.000}"; if (g.d) g.d.Steady(g.part); else if (g.meat) g.meat.Steady(); float slide = Vector3.Dot(G - pos, ed), d = has ? Mathf.Abs(slide - last) : 0; last = slide; has = true; pos -= ax * along; bool press = s > deep - (g.meat ? .09f : .014f); if (g.meat && press && s < deep) g.meat.Cling(dn * (s - deep)); if (s > deep) pos -= dn * (s - deep); if (press && d > .0006f && d < .16f) Stroke(d, G + dn * deep, ed); return pos;
    }
    void Stroke(float d, Vector3 at, Vector3 ed)
    {
        bool bone = OnBone; float was = g.cut; g.cut = Mathf.Min(1, g.cut + d * w.sharp * (bone ? .22f : .46f)); float more = g.cut - was; var h = w.grab.main; if (h) h.Buzz(bone ? .8f : .4f, .02f); sound -= d;
        if (sound < 0) { sound = bone ? .09f : .13f; if (bone) { Sfx.Play(Snd.Grind, at, .55f, 1.5f); Fx.I.Puff(at, Vector3.up * .15f + Random.insideUnitSphere * .2f, new Color(.55f, .48f, .36f), .05f, .5f); } else Sfx.Play(Snd.Squish, at, .55f, Random.Range(.8f, 1.1f)); Blood.I.Drop(at, ed * Random.Range(-.8f, .8f) + Vector3.up * .3f, 1); if (Random.value < .4f) Blood.I.Spray(at, ed * Mathf.Sign(Random.value - .5f) + Vector3.up * .4f, .6f); if (was >= Bone0 && was - more * 3 < Bone0) Sfx.Play(Snd.Crack, at, .5f, 1.3f); }
        if (g.d) g.d.Gash(g, more); else if (g.meat) g.meat.Gash(g); else PlayerLife.I.Gash(g, more); if (!g.hang && !g.meat && g.cut >= .5f && g.cut < 1) { Sfx.Play(Snd.Crack, at, 1, .8f); Sfx.Play(Snd.Squish, at, .8f, .7f); if (h) h.Buzz(1, .2f); if (g.d) g.d.Crack(g); else PlayerLife.I.CutOff(h.other, g.part, g.at, g.axis, null, g); } if (g.cut < 1) return; Over = true; Sfx.Play(Snd.Crack, at); Sfx.Play(Snd.Squish, at, 1, .8f); if (h) h.Buzz(1, .25f); if (g.d) g.d.SawOff(g); else if (g.meat) g.meat.Through(g); else PlayerLife.I.Sever(h.other, g);
    }
    /// <summary>Where the cut is in the skin, and how wide it is open.</summary>
    public static void Open(Groove g, Cuts cuts, Vector4[] wounds, Vector4[] kinds, System.Func<int> slot)
    {
        if (!g.faces) { var r = DummyStand.I.prefab.parts[g.part].piece; var off = DummyStand.I.prefab.parts[g.part].rb.transform.InverseTransformPoint(r.transform.position); g.faces = new GameObject("Inside the cut"); g.faces.transform.SetParent(g.T, false); g.faces.transform.localPosition = off; g.faces.AddComponent<MeshFilter>().sharedMesh = Slicer.Faces(r.GetComponent<MeshFilter>().sharedMesh, g.at - off, g.axis, .0075f, g.d || g.meat || PlayerLife.I.Stumped(g.part) ? .94f : Mathf.Lerp(.9f, .7f, (g.part is 4 or 7 ? g.u - .5f : 0) / .4f)); g.faces.AddComponent<MeshRenderer>().sharedMaterial = r.sharedMaterial; } cuts.Set(g);
        if (g.sore < 0) g.sore = slot(); var o = g.Rest - g.down * g.r; wounds[g.sore] = new Vector4(o.x, o.y, o.z, .018f + .020f * g.cut); kinds[g.sore] = new Vector4(0, 1, .25f, .9f);
    }
}

public partial class GoreDummy
{
    readonly float[] sawn = { 1, 1, 1, .96f, .96f, .88f, .96f, .96f, .88f }, endAt = { 1, 1, 1, 1, 1, 1, 1, 1, 1 }; readonly List<Renderer> extra = new List<Renderer>(); public float Left(int part) => sawn[part]; public Renderer LastStump { get; private set; } public Renderer LastEnd { get; private set; }
    readonly Cuts saws = new Cuts(); public Cuts Saws => saws; /// <summary>An arm with a blade in it does not swing around.</summary>
    public void Steady(int i) { for (int k = i < 6 ? 3 : 6, e = k + 3; k < e; k++) { var b = parts[k].rb; if (b && !b.isKinematic && !parts[k].cut) { b.linearVelocity *= .8f; b.angularVelocity *= .8f; } } }
    /// <summary>A place to keep a wound. When all are taken an old small one makes room, never a hole you punched or a cut you are sawing.</summary>
    int Slot() { if (woundCount < wounds.Length) { ends[woundCount] = Vector4.zero; return woundCount++; } int k = 0; for (int t = 0; t < 60; t++) { k = Random.Range(0, wounds.Length); int q = k; if (!spots.Exists(s => s.slot == q) && !Saw.Grooves.Exists(g => g.d == this && g.sore == q) && ends[q].w == 0) break; } ends[k] = Vector4.zero; return k; }
    public void Note(string s) { lastHit = s; Changed?.Invoke(); }
    public void Gash(Groove g, float more) { if (!g.hang) Saw.Open(g, saws, wounds, kinds, Slot); if (g.cut > .1f) Reveal(g.part); if (parts[g.part].rb) Steady(g.part); Ail(more * 12); Push(); string s = g.hang ? "HANGING ON\nCUT THE REST" : g.cut is > .36f and < .64f ? "SAWING BONE" : "SAWING FLESH"; if (lastHit != s) Note(s); }
    /// <summary>The last bit is cut and it falls.</summary>
    public void SawOff(Groove g)
    {
        if (!g.hang) Crack(g); if (!g.hang) return; var rb = g.hang.GetComponent<Rigidbody>(); g.hang.Release(); var at = g.T.TransformPoint(g.at); var n = g.T.TransformDirection(g.axis); rb.AddForce((Vector3.down + n * .5f) * rb.mass * .5f, ForceMode.Impulse); Blood.I.Spray(at, n, 3); Blood.I.Spray(at, -n + Vector3.up, 2); Chunks(at, n, 1); Ail(6); if (g.part % 3 != 2) Loosen(g.part + 1); Note("SAWN OFF");
    }
    /// <summary>The bone gives way exactly where it was sawn, and the arm hangs down.</summary>
    public void Crack(Groove g)
    {
        int i = g.part, c = i + 1; var t = parts[i].rb.transform; var at = t.TransformPoint(g.at); var n = t.TransformDirection(g.axis); Reveal(i); parts[i].loose = true; Rigidbody host; bool child = i % 3 != 2 && !parts[c].cut; Meat meat = null; Meat.Seg seg = null;
        if (child) { Reveal(c); var p = parts[c]; if (p.joint) Destroy(p.joint); p.joint = null; p.cut = p.loose = true; host = p.rb; } else { meat = Meat.New("His arm", at, t.rotation); seg = meat.Add(i, t.position, t.rotation, g.u, endAt[i]); host = meat.rb; litter.Add(meat.gameObject); }
        Redraw(); saws.Drop(g); if (g.sore >= 0) kinds[g.sore].w = .45f;
        var ps = new List<Renderer> { parts[i].piece }; ps.AddRange(parts[i].bones); foreach (var r in ps)
        {
            if (!r) continue; var f = r.GetComponent<MeshFilter>(); bool flesh = r == parts[i].piece; Slicer.Split(f.sharedMesh, r.transform.InverseTransformPoint(at), r.transform.InverseTransformDirection(n), !flesh, out var low, out var high); f.sharedMesh = low; if (flesh && low) { Swell.On(r, at, n); LastStump = r; }
            if (!high) continue; if (meat) { var z = meat.Put(seg, high, r.sharedMaterial, r.transform.position, r.transform.rotation, flesh); if (flesh) { Swell.On(z, at, n); LastEnd = z; } continue; } var e = new GameObject("Sawn " + r.name) { layer = host.gameObject.layer }; e.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); e.transform.SetParent(host.transform, true); e.AddComponent<MeshFilter>().sharedMesh = high; var q = e.AddComponent<MeshRenderer>(); q.sharedMaterial = r.sharedMaterial; extra.Add(q); if (flesh) { Swell.On(q, at, n); LastEnd = q; }
        }
        foreach (var k in t.GetComponentsInChildren<CapsuleCollider>())
        {
            if (k.attachedRigidbody != parts[i].rb) continue; var up = k.transform.up * (k.height / 2 - k.radius); Vector3 a = k.transform.position - up, b = k.transform.position + up; if (Vector3.Dot(b - a, n) < 0) (a, b) = (b, a); float r = k.radius; void Set(CapsuleCollider cc, Vector3 p, Vector3 q) { var d = q - p; cc.transform.SetPositionAndRotation((p + q) / 2, d.sqrMagnitude > 1e-6f ? Quaternion.FromToRotation(Vector3.up, d) : Quaternion.identity); cc.radius = r; cc.height = d.magnitude + 2 * r; }
            if (!meat && Vector3.Dot(b - at, n) > 0) { var s = new GameObject("Shape") { layer = host.gameObject.layer }; var cc = s.AddComponent<CapsuleCollider>(); var p = a + Vector3.Project(at - a, b - a) + n * r; Set(cc, Vector3.Dot(b - p, n) > 0 ? p : b, b); s.transform.SetParent(host.transform, true); } var e = a + Vector3.Project(at - a, b - a) - n * r; Set(k, a, Vector3.Dot(e - a, n) > 0 ? e : a);
        }
        if (i % 3 == 2) foreach (var k in t.GetComponentsInChildren<BoxCollider>()) if (k.attachedRigidbody == parts[i].rb) { k.enabled = false; var low = parts[i].piece.GetComponent<MeshFilter>().sharedMesh; if (!low) continue; var b = t.gameObject.AddComponent<BoxCollider>(); b.center = t.InverseTransformPoint(parts[i].piece.transform.TransformPoint(low.bounds.center)); b.size = low.bounds.size * .8f; break; }
        if (meat) { meat.Sores(wounds, kinds, ends, woundCount); meat.Shape(); } else capOn[c] = g; endAt[i] = g.u; sawn[i] = g.u - .04f; HangingArm.On(host, g, block); Blood.I.Spray(at, n, 2); Bleeding(i, at, 16, 9); if (child) Bleeding(c, at, 12, 6); Ail(4); Push(); Note("HANGING ON\nCUT THE REST");
    }
}
