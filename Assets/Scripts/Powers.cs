using System.Collections.Generic;
using UnityEngine;

/// <summary>Explosions, and the shock wave from the gem gauntlet.</summary>
public static class Boom
{
    static readonly Collider[] near = new Collider[160];
    public static void At(Vector3 p, float radius, float damage, Transform not = null)
    {
        Fx.I.Flash(p, new Color(1, .7f, .35f), 30); for (int k = 0; k < 26; k++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); Fx.I.Puff(p + d * .08f, d * Random.Range(1f, 4f), k < 12 ? new Color(2.4f, 1.1f, .25f) : new Color(.10f, .10f, .11f), Random.Range(.2f, .5f), k < 12 ? .28f : 1.1f); } Fx.I.Sparks(p, Vector3.up, 60, new Color(2, 1.1f, .4f), 8); Sfx.Play(Snd.Boom, p, 1, .7f);
        Push(p, radius, damage, 30, Vector3.zero, not);
    }
    /// <summary>Hurts and throws everything close. With a direction it only reaches forward.</summary>
    public static void Push(Vector3 p, float radius, float damage, float force, Vector3 way, Transform not)
    {
        int n = Physics.OverlapSphereNonAlloc(p, radius, near, Gun.Mask, QueryTriggerInteraction.Ignore); var seen = new HashSet<Object>();
        for (int k = 0; k < n; k++)
        {
            var c = near[k]; if (not && c.transform.IsChildOf(not)) continue; var q = c.bounds.center; if (way != Vector3.zero && Vector3.Angle(way, q - p) > 42) continue; var rb = c.attachedRigidbody; Object id = rb ? rb : c.GetComponentInParent<Breakable>(); if (!id || !seen.Add(id)) continue; var g = c.GetComponentInParent<Grab>(); if (g && g.Held) continue;
            var d = way != Vector3.zero ? (way + Vector3.up * .25f).normalized : (q - p + Vector3.up * .15f).normalized; float f = Mathf.Clamp01(1.15f - (q - p).magnitude / radius); if (f <= 0) continue; if (Physics.Linecast(p, q, out var wall, 1) && wall.collider != c && !wall.collider.GetComponentInParent<Breakable>()) continue; Weapon.Harmful(c, q, -d, d, damage * f, force * f, Harm.Blast, .05f, false);
        }
        foreach (var h in PlayerBody.Hands) if (h) h.Buzz(Mathf.Clamp01(1.4f - (h.transform.position - p).magnitude / 4), .2f);
    }
}

/// <summary>Things that fly: grenades, energy bolts and arrows.</summary>
public class Shot : MonoBehaviour
{
    public enum Kind { Grenade, Energy, Arrow } Kind kind; Vector3 v; float damage, life; Color color; Transform from;
    public static Shot Fire(Kind k, Vector3 at, Vector3 v, float damage, Color c, Transform from)
    {
        var g = new GameObject(k.ToString()); g.transform.SetPositionAndRotation(at, Quaternion.LookRotation(v)); var s = g.AddComponent<Shot>(); s.kind = k; s.v = v; s.damage = damage; s.color = c; s.from = from; s.life = k == Kind.Arrow ? 12 : 5;
        void Piece(PrimitiveType t, Vector3 p, Vector3 size, string m, bool tint) { var o = GameObject.CreatePrimitive(t); Object.Destroy(o.GetComponent<Collider>()); o.transform.SetParent(g.transform, false); o.transform.localPosition = p; o.transform.localScale = size; if (t == PrimitiveType.Cylinder) o.transform.localRotation = Quaternion.Euler(90, 0, 0); var r = o.GetComponent<Renderer>(); r.sharedMaterial = Resources.Load<Material>(m); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (tint) { var b = new MaterialPropertyBlock(); b.SetColor("_Color", c); r.SetPropertyBlock(b); } }
        if (k == Kind.Grenade) Piece(PrimitiveType.Capsule, Vector3.zero, new Vector3(.036f, .034f, .036f), "ShellBrass", false); else if (k == Kind.Energy) { Piece(PrimitiveType.Sphere, Vector3.zero, new Vector3(.035f, .035f, .22f), "Glow", true); } else Arrow(Piece);
        return s;
    }
    public static void Arrow(System.Action<PrimitiveType, Vector3, Vector3, string, bool> piece) { piece(PrimitiveType.Cylinder, new Vector3(0, 0, -.30f), new Vector3(.007f, .30f, .007f), "Bead", false); piece(PrimitiveType.Sphere, Vector3.zero, new Vector3(.012f, .012f, .05f), "Glow", true); piece(PrimitiveType.Cube, new Vector3(0, 0, -.55f), new Vector3(.03f, .0015f, .06f), "ShellRed", false); piece(PrimitiveType.Cube, new Vector3(0, 0, -.55f), new Vector3(.0015f, .03f, .06f), "ShellRed", false); }
    void Update()
    {
        float dt = Time.deltaTime; if ((life -= dt) < 0) { Destroy(gameObject); return; } if (v == Vector3.zero) return; if (kind != Kind.Energy) v += Physics.gravity * dt * (kind == Kind.Arrow ? .35f : 1); var step = v * dt;
        if (Physics.Raycast(transform.position, v, out var h, step.magnitude + .02f, Gun.Mask, QueryTriggerInteraction.Ignore) && !(from && h.collider.transform.IsChildOf(from)))
        {
            var dir = v.normalized; if (kind == Kind.Grenade) { Boom.At(h.point + h.normal * .05f, 1.7f, damage, from); Destroy(gameObject); return; }
            Weapon.Harmful(h.collider, h.point, h.normal, dir, damage, kind == Kind.Arrow ? 7 : 16, kind == Kind.Arrow ? Harm.Bullet : Harm.Blast, kind == Kind.Arrow ? .012f : .034f, kind == Kind.Energy); if (kind == Kind.Energy) { Fx.I.Sparks(h.point, h.normal, 22, color, 5); Fx.I.Flash(h.point, color, 8); Destroy(gameObject); return; }
            transform.position = h.point + dir * .07f; transform.SetParent(h.collider.transform, true); v = Vector3.zero; Sfx.Play(Snd.Tap, h.point); return;   // the arrow stays in
        }
        transform.position += step; transform.rotation = Quaternion.LookRotation(v);
    }
}

/// <summary>Hold the trigger and a web sticks to what you point at. Loose things come to you, and walls pull you.</summary>
public class Web : MonoBehaviour
{
    public Weapon w; Rigidbody stuck; Vector3 at; bool on, was; float len; LineRenderer line; static readonly Color White = new Color(.9f, .92f, .95f); public bool On => on;
    void Update()
    {
        var h = w.grab.main; bool pull = h && h.trigger > .55f; var m = w.transform.TransformPoint(w.def.Muzzle); if (!line) { line = new GameObject("Web").AddComponent<LineRenderer>(); line.transform.SetParent(transform, false); line.sharedMaterial = Resources.Load<Material>("Wire"); line.widthMultiplier = .009f; line.positionCount = 9; line.startColor = line.endColor = White; line.enabled = false; }
        if (pull && !was && Physics.Raycast(m, w.transform.forward, out var hit, 16, Gun.Mask, QueryTriggerInteraction.Ignore)) { stuck = hit.rigidbody; at = stuck ? stuck.transform.InverseTransformPoint(hit.point) : hit.point; len = hit.distance; on = true; if (stuck && stuck.isKinematic) { var g = stuck.GetComponent<Grab>(); if (g && g.Held) stuck = null; } Sfx.Play(Snd.Whoosh, m, .8f, 1.5f); Fx.I.Puff(hit.point, hit.normal * .2f, White, .12f, .5f); h.Buzz(.6f, .06f); var d = hit.collider.GetComponentInParent<Breakable>(); if (d) { d.Hit(hit.point, w.transform.forward, 5); on = false; } }
        if (!pull) on = false; was = pull; line.enabled = on; if (!on) return; var e = End; for (int k = 0; k < 9; k++) { float t = k / 8f; line.SetPosition(k, Vector3.Lerp(m, e, t) + Vector3.up * Mathf.Sin(t * 19 + Time.time * 14) * .012f * Mathf.Sin(t * Mathf.PI)); }
    }
    Vector3 End => stuck ? stuck.transform.TransformPoint(at) : at;
    void FixedUpdate()
    {
        if (!on) return; var m = w.transform.TransformPoint(w.def.Muzzle); var d = m - End; float l = d.magnitude; if (l < .25f) return; d /= l;
        if (stuck && !stuck.isKinematic) stuck.AddForceAtPosition(d * Mathf.Min(420, stuck.mass * 70 + 40), End); else if (!stuck) { var me = PlayerBody.I.GetComponent<Rigidbody>(); me.AddForce((-d * 15 + Vector3.up * 5) * (me.linearVelocity.magnitude < 6.5f ? 1 : 0), ForceMode.Acceleration); }
    }
}

/// <summary>Hold the bow in one hand, take the string with the other, pull back and let go. The trigger works with one hand.</summary>
public class Bow : MonoBehaviour
{
    public Weapon w; public Transform nock; LineRenderer line; GameObject arrow; float draw, wait; bool had; bool trig; public float Draw => draw;
    void Start()
    {
        nock = new GameObject("String") { layer = LayerMask.NameToLayer("Grab") }.transform; nock.SetParent(transform, false); nock.localPosition = w.def.Support; nock.gameObject.AddComponent<SphereCollider>().radius = .018f; w.grab.support = nock; line = new GameObject("Bow string").AddComponent<LineRenderer>(); line.transform.SetParent(transform, false); line.useWorldSpace = false; line.positionCount = 3; line.widthMultiplier = .003f; line.sharedMaterial = Resources.Load<Material>("Wire"); line.startColor = line.endColor = new Color(.85f, .85f, .8f);
        arrow = new GameObject("Arrow"); arrow.transform.SetParent(transform, false); Shot.Arrow((t, p, s, m, tint) => { var o = GameObject.CreatePrimitive(t); Destroy(o.GetComponent<Collider>()); o.transform.SetParent(arrow.transform, false); o.transform.localPosition = p; o.transform.localScale = s; if (t == PrimitiveType.Cylinder) o.transform.localRotation = Quaternion.Euler(90, 0, 0); o.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>(m); }); arrow.SetActive(false); Strings(w.def.Support);
    }
    void Strings(Vector3 n) { var t = PartDef.V(w.def.tip, 0); line.SetPosition(0, t); line.SetPosition(1, n); line.SetPosition(2, new Vector3(t.x, -t.y, t.z)); }
    void Update()
    {
        var h = w.grab.main; var s = w.grab.second; wait -= Time.deltaTime; var rest = w.def.Support; if (!h) { had = false; draw = 0; nock.localPosition = rest; arrow.SetActive(false); Strings(rest); return; }
        if (s) { float d = Mathf.Clamp(rest.z - transform.InverseTransformPoint(s.Palm).z, 0, .46f); if (Mathf.Abs(d - draw) > .012f) s.Buzz(.15f + d, .02f); draw = d; had = true; } else if (had) { had = false; if (draw > .07f) Loose(h, draw); draw = 0; }
        bool t = h.trigger > .55f; if (!s && t && !trig && wait <= 0) Loose(h, .30f); trig = t; var n = rest + Vector3.back * draw; nock.localPosition = n; Strings(n); arrow.SetActive(s); arrow.transform.localPosition = n + Vector3.forward * .60f;
    }
    void Loose(Hand h, float d) { wait = .6f; Shot.Fire(Shot.Kind.Arrow, transform.TransformPoint(w.def.Muzzle) + transform.forward * .1f, transform.forward * (7 + d * 62), w.def.damage * (.35f + d * 2.2f), new Color(.5f, 1.6f, 2.4f), transform); Sfx.Play(Snd.Whoosh, transform.position, 1, 1.3f); Sfx.Play(Snd.Snap, transform.position, .7f, .7f); h.Buzz(.8f, .07f); }
}

/// <summary>Pull the trigger to light it, then throw. It comes back to the platform after it goes off.</summary>
public class OrbBomb : MonoBehaviour
{
    public Weapon w; float fuse = -1, tick; public bool Lit => fuse > 0;
    void Update()
    {
        var h = w.grab.main; if (fuse < 0) { if (h && h.TriggerDown) { fuse = 3; tick = 0; h.Buzz(.7f, .08f); Sfx.Play(Snd.Click, transform.position); } return; }
        fuse -= Time.deltaTime; if ((tick -= Time.deltaTime) < 0) { tick = Mathf.Lerp(.07f, .45f, fuse / 3); Sfx.Play(Snd.Click, transform.position, .8f, 1.8f); Fx.I.Flash(w.transform.TransformPoint(w.def.Muzzle), new Color(1, .1f, .05f), 3); if (h) h.Buzz(.3f, .03f); } if (fuse > 0) return;
        fuse = -1; w.grab.LetGo(); Boom.At(transform.position + Vector3.up * .05f, w.def.radius, w.def.damage, transform); w.rb.linearVelocity = w.rb.angularVelocity = Vector3.zero; w.rb.isKinematic = true; transform.position = w.rb.position = Shop.I.readySpot.position;
    }
}
