using System.Collections.Generic;
using UnityEngine;

/// <summary>What the dummy is like: he just stands there, he is frozen solid, or he comes for you. Also how his head comes apart.</summary>
public partial class GoreDummy
{
    public enum Kind { Normal, Frozen, Fighter }
    public Kind kind; float drain; int shownHp = 100;
    /// <summary>A frozen dummy stays up no matter what you do to him, even without a head.</summary>
    public bool Stiff => kind == Kind.Frozen && !Halved; public bool Limp => (Dead || Out) && !Stiff;
    /// <summary>A knife only cuts: to take an arm off with it you have to saw.</summary>
    public static bool Cutting; public void Become(Kind k) { kind = k; if (k == Kind.Frozen) parts[Pelvis].rb.isKinematic = true; baseY = home.y; }

    /// <summary>Health runs out little by little, never all at once.</summary>
    public void Ail(float x) { if (!Dead) drain += x; }
    void Drain(float dt)
    {
        if (Dead || drain <= 0) return; float s = Mathf.Min(drain, Mathf.Max(8, drain * 1.4f) * dt); drain -= s; hp = Mathf.Max(0, hp - s); if (hp <= 0) Die(); int n = Mathf.CeilToInt(hp); if (n != shownHp) { shownHp = n; Changed?.Invoke(); }
    }
    /// <summary>A blade comes out of the other side of him.</summary>
    public void Pierce(int part, Vector3 at, Vector3 dir) { Wound(part, at, .024f, 1, false, 1); Blood.I.Spray(at, dir, 2); Bleeding(part, at, 9, 4); Ail(3); lastHit = "RIGHT THROUGH"; Changed?.Invoke(); }

    // ------------------------------------------------------------ fighting
    float baseY, walking, walk, swing = -1, cool = 1.5f, calm; int arm = 3; bool landed; public int Punches { get; private set; } public int Landed { get; private set; } public int Blocked { get; private set; } [System.NonSerialized] public float Near = 9; [System.NonSerialized] public string Info = ""; public Vector3 Home => home;
    public void Calm(float s) { calm = s; swing = -1; }
    bool Arm(int a) => !parts[a].cut && !parts[a + 1].cut && !parts[a + 2].cut;
    /// <summary>Turns a joint toward an angle forward (minus) or back (plus).</summary>
    void Bend(int i, float x, float y = 0) { var j = parts[i].joint; if (j) j.targetRotation = Quaternion.Inverse(Quaternion.Euler(x, y, 0)); }
    void Think(float dt)
    {
        var me = PlayerBody.I; if (!me) return; var r = parts[Pelvis].rb; calm -= dt; cool -= dt; var to = me.head.position - home; to.y = 0; float d = to.magnitude; if (d < .01f) return; to /= d;
        float twist = swing < 0 ? 0 : (swing < .36f ? -14 : swing < .74f ? 38 : 0) * (arm == 3 ? -1 : 1); homeRot = Quaternion.RotateTowards(homeRot, Quaternion.LookRotation(to) * Quaternion.Euler(walking * 13, twist + walking * Mathf.Cos(walk) * 7, walking * Mathf.Sin(walk) * 6), (swing < 0 ? 170 : 420) * dt * muscle);   // he throws his shoulder into it
        var off = r.position - home; off.y = 0; if (off.magnitude > .35f) home += off * dt * 4;   // knocked back: he starts again from there
        bool go = false; if (calm <= 0 && swing < 0) { float s = d > .56f ? 1 : d < .42f ? -1 : 0; var way = s == 0 ? Vector3.zero : Way(to * s); if (way != Vector3.zero) { go = true; home += way * (.85f * muscle * dt); } }
        walk += go ? dt * 6.2f : 0; walking = Mathf.MoveTowards(walking, go ? 1 : 0, dt * 3); home.y = baseY + walking * (-.045f + Mathf.Cos(walk * 2) * .014f);
        if (calm <= 0 && swing < 0 && cool <= 0 && d < .66f && muscle > .45f) { arm = arm == 3 ? 6 : 3; if (!Arm(arm)) arm = 9 - arm; if (Arm(arm)) { swing = 0; landed = false; Punches++; } else cool = 1; }
        foreach (int a in new[] { 3, 6 })
        {
            float sh, el; if (swing >= 0 && a == arm) { if (swing < .40f) { sh = Mathf.Lerp(-30, 35, swing / .40f); el = -95; } else if (swing < .66f) { float u = (swing - .40f) / .14f; sh = Mathf.Lerp(35, -88, u); el = Mathf.Lerp(-95, -4, u); } else { sh = -40; el = -70; } }
            else if (d < 1.4f) { sh = -38; el = -85; } else { sh = 0; el = -8; if (go) Stride(walk + (a == 3 ? 0 : Mathf.PI), out sh, out el); } Bend(a, sh); Bend(a + 1, el);
        }
        if (swing < 0) return; swing += dt; if (swing > .95f) { swing = -1; cool = Random.Range(.7f, 1.5f); return; } if (landed || swing < .42f || swing > .72f) return;
        var hand = parts[arm + 2].rb; var fist = hand.transform.TransformPoint(new Vector3(0, -.065f, .06f)); foreach (var h in PlayerBody.Hands) if (h && Stops(h, fist)) { landed = true; Blocked++; h.Buzz(.9f, .1f); Sfx.Play(h.held ? Snd.Clang : Snd.Tap, fist); hand.AddForce(-to * 5, ForceMode.Impulse); return; }
        Vector3 lo = me.bones[0].position, hi = me.head.position, on = lo + Vector3.ClampMagnitude(Vector3.Project(fist - lo, hi - lo), (hi - lo).magnitude); if (Vector3.Dot(fist - lo, hi - lo) < 0) on = lo; Near = Mathf.Min(Near, (fist - on).magnitude); Info = $"d {d:0.00} fist {Vector3.Dot(fist - home, to):0.00} ahead, {Vector3.Dot(fist - home, Vector3.Cross(Vector3.up, to)):0.00} side, {fist.y - lo.y:0.00} above your chest, head {hi.y - lo.y:0.00}, near {(fist - on).magnitude:0.00}"; if ((fist - on).magnitude > .27f) return;
        landed = true; Landed++; PlayerLife.I.Hurt(9 * Mathf.Lerp(.5f, 1, muscle), fist); Sfx.Play(Snd.Tap, fist, 1, .55f); me.GetComponent<Rigidbody>().AddForce((to + Vector3.up * .3f) * 1.3f, ForceMode.VelocityChange);
    }
    static bool Stops(Hand h, Vector3 fist)
    {
        if (!h.held) return h.grip > .5f && (h.Palm - fist).magnitude < .15f; var w = h.held.GetComponent<Weapon>(); if (!w) return false; foreach (var c in w.GetComponentsInChildren<Collider>()) if (c.enabled && (c.ClosestPoint(fist) - fist).magnitude < .11f) return true; return false;
    }
    static readonly float[] turns = { 0, 35, -35, 70, -70, 105, -105 };
    /// <summary>The way to go, around the tables and signs.</summary>
    Vector3 Way(Vector3 dir) { var p = new Vector3(home.x, .5f, home.z); foreach (float t in turns) { var q = Quaternion.Euler(0, t, 0) * dir; if (!Physics.SphereCast(p, .23f, q, out _, .32f, 1 | 1 << 14, QueryTriggerInteraction.Ignore)) return q; } return Vector3.zero; }

    // ------------------------------------------------------------ bits
    static Material shardBone; public int Bits { get; private set; }
    /// <summary>Breaks a piece of him into small bits that fly apart. Every bit is cut out of the real mesh.</summary>
    void Shatter(Renderer r, int n, Vector3 from, Vector3 dir, float force)
    {
        if (!r) return; var m = r.GetComponent<MeshFilter>().sharedMesh; var v = m.vertices; var nm = m.normals; var col = m.colors; var rest = new List<Vector3>(); m.GetUVs(1, rest); var t = m.triangles; if (t.Length == 0) return;
        var seed = new Vector3[n]; for (int k = 0; k < n; k++) { float far = -1; for (int q = 0; q < 8; q++) { var c = v[t[Random.Range(0, t.Length)]]; float near = 9; for (int j = 0; j < k; j++) near = Mathf.Min(near, (seed[j] - c).sqrMagnitude); if (near > far) { far = near; seed[k] = c; } } }   // spread out, so no bit is much bigger than the others
        var bit = new List<int>[n]; for (int k = 0; k < n; k++) bit[k] = new List<int>();
        for (int i = 0; i < t.Length; i += 3) { var c = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3; int best = 0; float bd = 99; for (int k = 0; k < n; k++) { float d = (seed[k] - c).sqrMagnitude; if (d < bd) { bd = d; best = k; } } bit[best].Add(t[i]); bit[best].Add(t[i + 1]); bit[best].Add(t[i + 2]); }
        var mat = r.sharedMaterial; if (r.name.StartsWith("Bones")) { if (!shardBone) { shardBone = new Material(mat); shardBone.SetFloat("_Cull", 0); } mat = shardBone; }
        foreach (var b in bit)
        {
            if (b.Count < 9) continue; var map = new Dictionary<int, int>(); var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nc = new List<Color>(); var nr = new List<Vector3>(); var nt = new int[b.Count]; for (int i = 0; i < b.Count; i++) { int a = b[i]; if (!map.TryGetValue(a, out int q)) { q = map[a] = nv.Count; nv.Add(v[a]); nn.Add(nm[a]); if (col.Length > 0) nc.Add(col[a]); if (rest.Count > 0) nr.Add(rest[a]); } nt[i] = q; }
            var mid = Vector3.zero; foreach (var p in nv) mid += p; mid /= nv.Count; for (int i = 0; i < nv.Count; i++) nv[i] -= mid; var q2 = new Mesh { name = "Bit" }; q2.SetVertices(nv); q2.SetNormals(nn); if (nc.Count > 0) q2.SetColors(nc); if (nr.Count > 0) q2.SetUVs(1, nr); q2.SetTriangles(nt, 0); q2.RecalculateBounds();
            var g = new GameObject("Bit") { layer = LayerMask.NameToLayer("Debris") }; g.transform.SetPositionAndRotation(r.transform.TransformPoint(mid), r.transform.rotation); g.AddComponent<MeshFilter>().sharedMesh = q2; g.AddComponent<MeshRenderer>().sharedMaterial = mat; var e = q2.bounds.extents; var s = g.AddComponent<BoxCollider>(); s.center = q2.bounds.center; s.size = Vector3.Max(e * 1.7f, Vector3.one * .008f);
            var rb = g.AddComponent<Rigidbody>(); rb.mass = .05f; rb.angularDamping = .6f; rb.maxDepenetrationVelocity = 1.5f; var away = (g.transform.position - from).normalized; rb.linearVelocity = (away * 1.5f + dir.normalized * 1.3f + Vector3.up * .8f + Random.insideUnitSphere * .8f) * force; rb.angularVelocity = Random.insideUnitSphere * 18; litter.Add(g); Bits++;
        }
    }
}
