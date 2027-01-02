using System.Collections.Generic;
using UnityEngine;

/// <summary>A piece of metal you made yourself. Hold it against another one and let go: magnets keep it there until you weld them together.</summary>
public class Metal : MonoBehaviour
{
    public static readonly List<Metal> All = new List<Metal>(); public Grab grab; public Rigidbody rb; public float heat; public int pieces = 1; readonly List<Renderer> skins = new List<Renderer>(); readonly HashSet<Collider> spikes = new HashSet<Collider>(); float shown = -1, hitAgain; Color tint = Color.white; bool painted;
    /// <summary>A place where two pieces touch.</summary>
    class Seam { public Metal a, b; public Vector3 at; public float done; public GameObject dot; }
    static readonly List<Seam> seams = new List<Seam>(); static readonly int Heat = Shader.PropertyToID("_Heat"), BaseC = Shader.PropertyToID("_BaseColor"), Col = Shader.PropertyToID("_Color"); static GameObject hint;
    void OnEnable() => All.Add(this); void OnDisable() { All.Remove(this); Forget(); }
    void Forget() { foreach (var s in seams.ToArray()) if (s.a == this || s.b == this) Drop(s); }
    static void Drop(Seam s) { if (s.dot) Destroy(s.dot); seams.Remove(s); }

    public static Metal Make(MetalShape shape, float size, float thick, Vector3 at, Quaternion rot)
    {
        var g = new GameObject("Metal " + ShapeMesh.Names[(int)shape]) { layer = LayerMask.NameToLayer("Grab") }; g.transform.SetPositionAndRotation(at, rot); var m = ShapeMesh.Make(shape, size, thick); var body = new GameObject("Piece") { layer = g.layer }; body.transform.SetParent(g.transform, false); body.AddComponent<MeshFilter>().sharedMesh = m; var r = body.AddComponent<MeshRenderer>(); r.sharedMaterial = Resources.Load<GameObject>("Parts/Shield").transform.Find("Plate").GetComponentInChildren<MeshRenderer>().sharedMaterial;
        float t = m.bounds.size.y; if (shape == MetalShape.Ring) for (int k = 0; k < 10; k++) { float a = k * 36; var c = new GameObject("Shape") { layer = g.layer }; c.transform.SetParent(body.transform, false); c.transform.localRotation = Quaternion.Euler(0, a, 0); c.transform.localPosition = c.transform.localRotation * new Vector3(0, 0, size / 2 - t / 2); var b = c.AddComponent<CapsuleCollider>(); b.direction = 0; b.radius = t / 2; b.height = Mathf.PI * (size - t) / 10 + t; } else { var c = body.AddComponent<MeshCollider>(); c.sharedMesh = m; c.convex = true; }
        var s = m.bounds.size; float fill = shape switch { MetalShape.Ball => .52f, MetalShape.Spike => .27f, MetalShape.Pipe => .36f, MetalShape.Ring or MetalShape.Star => .35f, MetalShape.Triangle => .5f, _ => .85f }; var w = g.AddComponent<Metal>(); w.rb = g.AddComponent<Rigidbody>(); w.rb.mass = Mathf.Clamp(s.x * s.y * s.z * fill * 2600, .25f, 7); w.grab = g.AddComponent<Grab>(); w.grab.rb = w.rb; w.skins.Add(r); if (shape == MetalShape.Spike) foreach (var c in g.GetComponentsInChildren<Collider>()) w.spikes.Add(c);
        w.grab.onGrab = w.Forget; w.grab.onRelease = w.Settle; w.Look(); return w;
    }
    void Look() { shown = heat; var k = new MaterialPropertyBlock(); k.SetFloat(Heat, heat); if (painted) k.SetColor(BaseC, tint); foreach (var r in skins) if (r) r.SetPropertyBlock(k); }
    public void Paint(Color c) { if (painted && tint == c) return; painted = true; tint = c; Look(); }
    public Bounds Size { get { var b = skins[0].bounds; foreach (var r in skins) b.Encapsulate(r.bounds); return b; } }

    /// <summary>The closest the two come to each other.</summary>
    static float Gap(Metal a, Metal b, out Vector3 at)
    {
        at = default; float best = 9; foreach (var x in a.GetComponentsInChildren<Collider>()) foreach (var y in b.GetComponentsInChildren<Collider>())
        {
            var near = x.bounds; near.Expand(.06f); if (!near.Intersects(y.bounds)) continue; var p = x.ClosestPoint(y.bounds.center); var q = p; for (int k = 0; k < 10; k++) { q = y.ClosestPoint(p); p = x.ClosestPoint(q); } float d = (p - q).magnitude; if (d < best) { best = d; at = (p + q) / 2; }
        }
        return best;
    }
    public const float Reach = .022f;
    /// <summary>Let go of: if it touches another piece it stays exactly there, ready for the torch.</summary>
    void Settle()
    {
        bool stays = false; foreach (var o in All) { if (o == this || o.grab.Held || Gap(this, o, out var at) > Reach) continue; stays = true; Still(o); seams.Add(new Seam { a = this, b = o, at = at, dot = Dot(at) }); }
        if (!stays) return; Still(this); Sfx.Play(Snd.Snap, transform.position, .7f); if (PartMaker.I) PartMaker.I.Say("Now hold the TORCH on the yellow dot to weld them together.");
    }
    static void Still(Metal m) { if (!m.rb.isKinematic) m.rb.linearVelocity = m.rb.angularVelocity = Vector3.zero; m.rb.isKinematic = true; }
    static GameObject Dot(Vector3 at) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); DestroyImmediate(g.GetComponent<Collider>()); g.name = "Weld here"; g.transform.position = at; g.transform.localScale = Vector3.one * .022f; var r = g.GetComponent<Renderer>(); r.sharedMaterial = Resources.Load<Material>("Glow"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var k = new MaterialPropertyBlock(); k.SetColor(Col, new Color(3, 1.9f, .2f)); r.SetPropertyBlock(k); return g; }
    public static int Open => seams.Count; public static Vector3 Spot(int k) => seams[k].at;
    /// <summary>The torch is held here. Returns true while it melts something.</summary>
    public static bool Weld(Vector3 tip, Vector3 dir, float dt)
    {
        foreach (var s in seams) { if ((s.at - tip - dir * Mathf.Clamp(Vector3.Dot(s.at - tip, dir), 0, .12f)).magnitude > .05f) continue; s.done += dt / 1.1f; s.a.heat = Mathf.Max(s.a.heat, .09f); s.b.heat = Mathf.Max(s.b.heat, .09f); if (s.done >= 1) Join(s); return true; } return false;
    }
    static void Join(Seam s)
    {
        Metal a = s.a, b = s.b; var at = s.at; Drop(s); var bead = Resources.Load<Material>("Bead"); for (int j = 0; j < 7; j++) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); DestroyImmediate(g.GetComponent<Collider>()); g.name = "Weld"; float q = j * 2.4f; g.transform.position = at + (j == 0 ? Vector3.zero : new Vector3(Mathf.Cos(q), Mathf.Sin(q * 1.7f) * .5f, Mathf.Sin(q)) * .008f); g.transform.localScale = new Vector3(.010f, .008f, .010f); g.transform.SetParent(a.transform, true); g.GetComponent<Renderer>().sharedMaterial = bead; }
        Sfx.Play(Snd.Snap, at, .8f, 1.3f); if (a == b) return; foreach (var o in seams.ToArray()) { if (o.a == b) o.a = a; if (o.b == b) o.b = a; if (o.a == o.b) o.done = Mathf.Max(o.done, .01f); }
        var kids = new List<Transform>(); foreach (Transform k in b.transform) kids.Add(k); foreach (var k in kids) k.SetParent(a.transform, true); a.skins.AddRange(b.skins); foreach (var c in b.spikes) a.spikes.Add(c); b.skins.Clear(); a.pieces += b.pieces; a.rb.mass = Mathf.Min(a.rb.mass + b.rb.mass, 9); b.gameObject.SetActive(false); Destroy(b.gameObject);
        a.grab.LetGo(); Still(a); a.Look(); a.StartCoroutine(Shop.Settle(a.transform)); Levels.Add(3, "WELDED"); if (PartMaker.I) PartMaker.I.Say("Welded! Pick it up, or add another piece.");
    }
    void Update()
    {
        if (heat > 0) { heat = Mathf.Max(0, heat - Time.deltaTime / 22); if (Mathf.Abs(heat - shown) > .01f || heat == 0) Look(); } if (transform.position.y < -3) { Destroy(gameObject); return; }
        if (!grab.Held) return; Metal near = null; Vector3 at = default; foreach (var o in All) if (o != this && Gap(this, o, out var p) < Reach) { near = o; at = p; break; } if (near) { if (!hint) hint = Dot(at); hint.SetActive(true); hint.transform.position = at; hintAt = Time.frameCount; }
    }
    static int hintAt; void LateUpdate() { if (hint && hint.activeSelf && Time.frameCount > hintAt + 1) hint.SetActive(false); }
    public static void Clear() { foreach (var m in All.ToArray()) if (!m.grab.Held) m.Scrap(); }
    public void Scrap() { grab.LetGo(); Fx.I.Puff(transform.position, Vector3.up * .4f, new Color(.5f, .5f, .55f), .25f, .5f); Fx.I.Sparks(transform.position, Vector3.up, 14, new Color(1.6f, .8f, .3f)); gameObject.SetActive(false); Destroy(gameObject); }
    void OnCollisionEnter(Collision c)
    {
        if (!grab || c.contactCount == 0) return; float v = grab.Held ? grab.main.Velocity.magnitude : c.relativeVelocity.magnitude; var k = c.GetContact(0);
        if (spikes.Contains(k.thisCollider) && v > 1.3f && Time.time > hitAgain && k.otherCollider.GetComponentInParent<GoreDummy>()) { hitAgain = Time.time + .2f; float f = Mathf.Clamp(v / 5, .3f, 1.2f); Weapon.Harmful(k.otherCollider, k.point, k.normal, -k.normal, (18 + rb.mass * 3) * f, rb.mass * v * .5f, Harm.Stab, .022f, false); if (grab.main) grab.main.Buzz(.8f, .06f); return; }
        if (grab.Held) Weapon.Blunt(c, 9 + rb.mass * 5, rb.mass, v, grab); else if (c.relativeVelocity.magnitude > .8f && Time.time > hitAgain) { hitAgain = Time.time + .15f; Sfx.Play(Snd.Clang, k.point, Mathf.Clamp(c.relativeVelocity.magnitude * .08f, .05f, .5f), Mathf.Lerp(1.7f, .8f, rb.mass / 6)); }
    }
}
