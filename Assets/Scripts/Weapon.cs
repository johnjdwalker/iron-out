using System.Collections.Generic;
using UnityEngine;

/// <summary>A finished thing you built: swing it, throw it, call it back, or shoot it.</summary>
public class Weapon : MonoBehaviour
{
    public static readonly List<Weapon> All = new List<Weapon>();
    public ItemDef def; public Grab grab; public Rigidbody rb; public List<BuildPart> parts; public List<BuildPart> attachments; public float sharp = 1; public Gun gun; float flying, hitAgain, zap; Hand calling; Vector3 speed, lastTip; public bool taken; static Hand lastHand;
    void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
    public void Begin(ItemDef d, List<BuildPart> ps, List<BuildPart> att)
    {
        def = d; parts = ps; attachments = att; rb = gameObject.AddComponent<Rigidbody>(); rb.mass = d.mass; rb.isKinematic = true; rb.maxAngularVelocity = 45; sharp = d.edge || d.spikes ? .15f : 1; if (d.Suit) return;
        grab = gameObject.AddComponent<Grab>(); grab.rb = rb; grab.handle = true; grab.grip = d.Grip; grab.longHandle = d.kind is "hammer" or "axe" or "club" or "spear" || d.name == "TitanSword" || d.name == "Katana";
        // blades and hammers lean forward out of the fist with the edge (or the face) leading; the shield faces away
        grab.gripRot = d.Gun ? Quaternion.identity : d.kind == "shield" ? Quaternion.Euler(-30, 0, 0) : Lean(); grab.onGrab = () => { taken = true; flying = 0; lastHand = grab.main; }; grab.onRelease = Thrown;
        if (d.Gun) { var s = new GameObject("Support").transform; s.SetParent(transform, false); s.localPosition = PartDef.V(d.support, 0); grab.support = s; gun = gameObject.AddComponent<Gun>(); gun.Begin(this); if (d.fire == "web") gameObject.AddComponent<Web>().w = this; } if (d.kind == "bow") { grab.gripRot = Quaternion.identity; gameObject.AddComponent<Bow>().w = this; } if (d.kind == "bomb") { grab.gripRot = Quaternion.identity; gameObject.AddComponent<OrbBomb>().w = this; }
    }
    static Quaternion Lean() { Vector3 y = new Vector3(0, .5f, .866f), x = new Vector3(0, -.866f, .5f); return Quaternion.LookRotation(Vector3.Cross(x, y), y); }
    Vector3 Business => transform.TransformPoint(def.edge && def.edgeAt != null && def.edgeAt.Length > 2 ? def.EdgeAt : def.kind == "hammer" ? new Vector3(0, .215f, 0) : new Vector3(0, .35f, 0));
    void Thrown() { if (def.Thrown && grab.throwVel.magnitude > 2.2f) { flying = 2.2f; Sfx.Play(Snd.Whoosh, transform.position); rb.useGravity = false; if (def.kind == "spear") { rb.angularVelocity = Vector3.zero; rb.rotation = transform.rotation = Quaternion.FromToRotation(Vector3.up, grab.throwVel.normalized); } else if (def.kind == "shield") rb.angularVelocity = transform.forward * 22; else rb.angularVelocity = Vector3.Cross(Vector3.up, grab.throwVel.normalized) * 14; var d = Aim(transform.position, grab.throwVel, 28, 9); if (d != Vector3.zero) rb.linearVelocity = d * Mathf.Max(7, grab.throwVel.magnitude * 1.5f); else rb.linearVelocity = grab.throwVel * 1.5f; } }
    /// <summary>A little help: bends a throw toward the dummy or a target when it is nearly on line.</summary>
    static Vector3 Aim(Vector3 from, Vector3 v, float cone, float range)
    {
        float best = cone; var r = Vector3.zero; if (DummyStand.I && DummyStand.I.dummy) Try(DummyStand.I.dummy.parts[GoreDummy.Chest].rb.position + Vector3.up * .12f); foreach (var t in Breakable.All) if (t && t.Alive) Try(t.transform.position); return r;
        void Try(Vector3 p) { float a = Vector3.Angle(v, p - from); if (a < best && (p - from).magnitude < range) { best = a; r = (p - from).normalized; } }
    }
    /// <summary>An empty hand, squeezed, calls back the thrown weapon.</summary>
    public static void Recall(Hand h) { Weapon best = null; foreach (var w in All) if (w.def.Thrown && w.taken && w.grab && !w.grab.Held && !w.calling && (!best || lastHand == h && (w.transform.position - h.Palm).sqrMagnitude < (best.transform.position - h.Palm).sqrMagnitude)) best = w; if (!best) return; best.calling = h; best.callFor = 0; best.rb.isKinematic = false; best.flying = 0; h.Buzz(.5f, .2f); Sfx.Play(Snd.Whoosh, h.Palm); }

    float callFor;
    void FixedUpdate()
    {
        var step = Business - lastTip; speed = step.magnitude > .35f ? Vector3.zero : Vector3.Lerp(speed, step / Time.fixedDeltaTime, .5f); lastTip = Business; if (!grab) return;
        if (calling) { if (calling.held || calling.grip < .3f) { calling = null; rb.useGravity = true; return; } rb.useGravity = false; var d = calling.Palm - transform.TransformPoint(def.Grip); if (d.magnitude < .28f) { var h = calling; calling = null; rb.useGravity = true; grab.Take(h); Sfx.Play(Snd.Clang, h.Palm, .5f, 1.2f); h.Buzz(.9f, .1f); return; } if ((callFor += Time.fixedDeltaTime) > .7f) { rb.position += d.normalized * 9 * Time.fixedDeltaTime; rb.linearVelocity = Vector3.zero; } else rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, d.normalized * 11, .18f); rb.angularVelocity = def.kind == "spear" ? Vector3.zero : Vector3.Lerp(rb.angularVelocity, transform.right * 12, .1f); return; }   // caught on something: it comes straight through
        if (flying > 0) { flying -= Time.fixedDeltaTime; if (flying <= 0) rb.useGravity = true; } if (transform.position.y < -3) { rb.linearVelocity = Vector3.zero; transform.position = Shop.I.readySpot.position; rb.isKinematic = true; flying = 0; rb.useGravity = true; }
    }
    void Update()
    {
        if (!grab || !grab.Held || def.power != "lightning" || (zap -= Time.deltaTime) > 0 || !grab.main.TriggerDown) return; zap = .55f; var from = transform.TransformPoint(def.Muzzle); var dir = grab.main.Rot * Vector3.forward; var a = Aim(from, dir, 22, 12); if (a != Vector3.zero) dir = a; grab.main.Buzz(1, .15f);
        if (Physics.Raycast(from, dir, out var h, 14, Gun.Mask, QueryTriggerInteraction.Ignore)) { Fx.I.Lightning(from, h.point); Harmful(h.collider, h.point, h.normal, dir, 30, 14, Harm.Blast, .035f, false); } else Fx.I.Lightning(from, from + dir * 7);
    }

    /// <summary>Everything that hurts or breaks something goes through here.</summary>
    public static bool Harmful(Collider c, Vector3 p, Vector3 n, Vector3 dir, float damage, float impulse, Harm kind, float size, bool mark)
    {
        var d = c.GetComponentInParent<GoreDummy>(); if (d) { d.Hit(d.PartOf(c), p, dir, damage, impulse, kind, size); Sfx.Play(kind == Harm.Blunt ? Snd.Crack : Snd.Squish, p, Mathf.Clamp01(.4f + damage / 50)); return true; }
        var b = c.GetComponentInParent<Breakable>(); if (b) { b.Hit(p, dir, damage); return true; }
        if (c.attachedRigidbody && !c.attachedRigidbody.isKinematic) c.attachedRigidbody.AddForceAtPosition(dir * impulse, p, ForceMode.Impulse); if (mark) { Fx.I.Sparks(p, n, 7, new Color(1.5f, 1, .5f)); Fx.I.Hole(p, n, c.attachedRigidbody ? c.transform : null); } return false;
    }
    static float bluntAgain;
    public static bool Blunt(Collision c, float damage, float mass, float speed, Grab g)
    {
        if (Time.time < bluntAgain || speed < 1.3f || c.contactCount == 0) return false; var k = c.GetContact(0); bluntAgain = Time.time + .12f; float f = Mathf.Clamp(speed / 5, .2f, 1.5f); var dir = -k.normal; bool flesh = Harmful(k.otherCollider, k.point, k.normal, dir, damage * f, mass * speed * .9f, Harm.Blunt, .035f + .004f * mass, false);
        if (!flesh) Sfx.Play(Snd.Tap, k.point, f); if (g.main) g.main.Buzz(Mathf.Clamp01(f), .05f); return flesh;
    }
    void OnCollisionEnter(Collision c)
    {
        if (!grab || c.contactCount == 0 || Time.time < hitAgain) return; float v = flying > 0 || calling ? Mathf.Max(6, c.relativeVelocity.magnitude) : grab.Held ? speed.magnitude : 0; if (v < 1.4f) return; var k = c.GetContact(0); var body = k.otherCollider.GetComponentInParent<GoreDummy>();
        bool cut = (def.edge || def.spikes) && sharp > .45f && !(def.kind == "axe" && grab.Held && transform.InverseTransformPoint(k.point).x < 0); var dir = (flying > 0 || calling ? -k.normal : speed).normalized; float f = Mathf.Clamp(v / 6, .15f, 1.3f); hitAgain = Time.time + .16f;
        if (def.Gun) { Blunt(c, 14, def.mass, v, grab); return; }
        if (!cut) { float dmg = def.damage * (def.kind is "blade" ? .22f : def.edge && sharp < .45f ? .5f : 1); if (body && def.kind is "hammer" or "club" or "axe") v *= 1.2f; Harmful(k.otherCollider, k.point, k.normal, dir, dmg * f, def.mass * v * .9f, Harm.Blunt, .04f, false); if (!body) Sfx.Play(def.kind == "club" ? Snd.Tap : Snd.Clang, k.point, f * .7f); }
        else
        {
            bool hit = Harmful(k.otherCollider, k.point, k.normal, dir, def.damage * f * sharp, def.mass * v * .5f, Harm.Sharp, def.kind is "blade" or "spear" ? .034f : .05f, false); if (!hit) Sfx.Play(Snd.Clang, k.point, f * .5f, 1.4f);
            if (body) foreach (var a in GetComponentsInChildren<Collider>()) foreach (var b in body.GetComponentsInChildren<Collider>()) { Physics.IgnoreCollision(a, b); through = .28f; cutting = body; } // the blade goes on through
        }
        if (grab.main) grab.main.Buzz(Mathf.Clamp01(f), .07f); if (def.power == "shock" && body) { for (int q = 0; q < 2; q++) Fx.I.Lightning(k.point, k.point + Random.insideUnitSphere * .22f); Sfx.Play(Snd.Blast, k.point, .5f, 1.6f); body.Shock(); } if (def.power == "lightning" && f > .9f && body) { Fx.I.Lightning(transform.TransformPoint(def.Muzzle), k.point); }
        if (flying > 0) { flying = 0; rb.useGravity = true; rb.linearVelocity = Vector3.Reflect(-c.relativeVelocity, k.normal) * .25f + Vector3.up * 1.6f; }
    }
    float through; GoreDummy cutting;
    void LateUpdate() { if (through > 0 && (through -= Time.deltaTime) <= 0 && cutting) foreach (var a in GetComponentsInChildren<Collider>()) foreach (var b in cutting.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(a, b, false); }
    /// <summary>Is a cutting edge touching the grindstone?</summary>
    public bool NearEdge(Vector3 wheel, Vector3 axis, float radius, float half, out Vector3 at)
    {
        at = default; Vector3 best = default; float bd = 9; void Try(Vector3 p) { var d = p - wheel; float along = Mathf.Abs(Vector3.Dot(d, axis)); if (along > half) return; float r = (d - axis * Vector3.Dot(d, axis)).magnitude; if (r < bd) { bd = r; best = p; } }
        if (def.edgeKind == "round") for (int k = 0; k < 32; k++) { float a = k * Mathf.PI / 16; Try(transform.TransformPoint(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * def.radius)); } else { float len = def.name == "Katana" ? .34f : def.name == "Knife" ? .08f : .13f; var e = def.spikes ? new Vector3(0, .3f, 0) : def.EdgeAt; for (int k = -5; k <= 5; k++) Try(transform.TransformPoint(e + Vector3.up * len * k / 5)); }
        at = best; return bd < radius + (def.spikes ? .06f : 0);
    }
}
