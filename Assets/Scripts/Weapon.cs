using System.Collections.Generic;
using UnityEngine;

/// <summary>A finished thing you built: swing it, throw it, call it back, or shoot it.</summary>
public class Weapon : MonoBehaviour
{
    public static readonly List<Weapon> All = new List<Weapon>();
    public ItemDef def; public Grab grab; public Rigidbody rb; public List<BuildPart> parts; public List<BuildPart> attachments; public float sharp = 1; public Gun gun; float flying, hitAgain, zap; Hand calling; Vector3 speed, lastTip; public bool taken; float letGo;
    void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
    public void Begin(ItemDef d, List<BuildPart> ps, List<BuildPart> att)
    {
        def = d; parts = ps; attachments = att; rb = gameObject.AddComponent<Rigidbody>(); rb.mass = d.mass; rb.isKinematic = true; rb.maxAngularVelocity = 45; sharp = (d.edge || d.spikes) && !Claw ? .15f : 1; if (d.Suit) return; Measure();
        grab = gameObject.AddComponent<Grab>(); grab.rb = rb; grab.handle = true; grab.grip = d.Grip; grab.longHandle = d.kind is "hammer" or "axe" or "club" or "spear" || d.name == "TitanSword" || d.name is "Katana" or "TwinFang";
        // blades and hammers lean forward out of the fist with the edge (or the face) leading; the shield faces away
        grab.gripRot = d.Gun ? Quaternion.identity : d.kind == "shield" ? Quaternion.Euler(-30, 0, 0) : Lean(60); if (Claw) grab.turn = Knuckles; else if (!d.Gun && d.kind is not ("shield" or "bow" or "bomb")) grab.turn = h => Lean(h.Tilt); grab.guide = Sawing; grab.onGrab = () => { taken = true; flying = 0; }; grab.onRelease = Thrown;
        if (d.Gun) { var s = new GameObject("Support").transform; s.SetParent(transform, false); s.localPosition = PartDef.V(d.support, 0); grab.support = s; gun = gameObject.AddComponent<Gun>(); gun.Begin(this); if (d.fire == "web") gameObject.AddComponent<Web>().w = this; } if (d.kind == "bow") { grab.gripRot = Quaternion.identity; gameObject.AddComponent<Bow>().w = this; } if (d.kind == "bomb") { grab.gripRot = Quaternion.identity; gameObject.AddComponent<OrbBomb>().w = this; }
    }
    /// <summary>The handle runs through your fist the way the real controller does: hold it upright and the blade points straight up.</summary>
    static Quaternion Lean(float up) { float a = up * Mathf.Deg2Rad; Vector3 y = new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)), x = new Vector3(0, -Mathf.Cos(a), Mathf.Sin(a)); return Quaternion.LookRotation(Vector3.Cross(x, y), y); }
    /// <summary>Claws lie on the back of the hand: the blades run straight ahead past the knuckles, and the plate is on the other side from the palm.</summary>
    static Quaternion Knuckles(Hand h) { float a = Mathf.Min(h.Tilt + ClawUp, 90) * Mathf.Deg2Rad; Vector3 y = new Vector3(0, -Mathf.Cos(a), Mathf.Sin(a)), x = new Vector3(h.right ? -1 : 1, 0, 0); return Quaternion.LookRotation(Vector3.Cross(x, y), y); }
    public static float ClawUp = 30; public bool Claw => def.name == "Claws"; const float Gap = .0235f;
    /// <summary>The blades of the clawed suit: they come out of the glove of this hand and stay there until you pull them in.</summary>
    public static Weapon Spring(Hand h)
    {
        var def = ItemDef.All[ItemDef.Find("Claws")]; var from = Resources.Load<GameObject>("Parts/Claws").transform.Find("Blade"); var root = new GameObject("Suit claws"); root.transform.SetPositionAndRotation(h.Palm, h.Rot * Knuckles(h)); var d = System.Array.Find(def.parts, p => p.name == "Blade"); var t = Instantiate(from.gameObject, root.transform).transform; t.name = "Blade"; t.localPosition = d.Center; t.localRotation = Quaternion.identity; var b = t.gameObject.AddComponent<BuildPart>(); b.Begin(d); b.raw = 0; b.shaped = true; b.Look(); var gr = b.grab; var body = gr.rb; DestroyImmediate(gr); DestroyImmediate(body);
        var w = root.AddComponent<Weapon>(); w.Begin(def, new List<BuildPart> { b }, new List<BuildPart>()); w.springs = true; w.rb.useGravity = false; w.grab.sticky = true; w.grab.allow = _ => false; w.grab.onRelease = () => { if (w) Destroy(w.gameObject); }; root.transform.localScale = new Vector3(1, .05f, 1); w.grab.Take(h); Sfx.Play(Snd.Clang, h.Palm, .55f, 1.9f); Sfx.Play(Snd.Whoosh, h.Palm, .6f, 1.5f); h.Buzz(1, .08f); return w;
    }
    bool springs, goingIn; public void PullIn() { if (goingIn) return; goingIn = true; Sfx.Play(Snd.Clang, transform.position, .35f, 2.3f); if (grab.main) grab.main.Buzz(.5f, .05f); }
    void Springing() { if (!springs) return; float y = Mathf.MoveTowards(transform.localScale.y, goingIn ? .05f : 1, Time.deltaTime * 9); if (y != transform.localScale.y) transform.localScale = new Vector3(1, y, 1); if (goingIn && y <= .051f) grab.LetGo(); }
    Vector3 Business => transform.TransformPoint(def.edge && def.edgeAt != null && def.edgeAt.Length > 2 ? def.EdgeAt : def.kind == "hammer" ? new Vector3(0, .215f, 0) : new Vector3(0, .35f, 0));
    void Thrown() { letGo = Time.time; EndSaw(); if (inside) { Stick(); return; } bool slip = autoHold > 0; autoHold = 0; if (slip) return; if (def.Thrown && grab.throwVel.magnitude > (def.kind == "shield" ? 1.4f : 2.2f)) { if (def.kind == "shield") { thrower = grab.lastHand; back = Time.time + .9f; } flying = 2.2f; Sfx.Play(Snd.Whoosh, transform.position); rb.useGravity = false; if (def.Straight) { rb.angularVelocity = Vector3.zero; rb.rotation = transform.rotation = Quaternion.FromToRotation(Vector3.up, grab.throwVel.normalized); } else if (def.kind == "shield") rb.angularVelocity = transform.forward * 22; else rb.angularVelocity = Vector3.Cross(Vector3.up, grab.throwVel.normalized) * 14; var d = Aim(transform.position, grab.throwVel, 28, 9); if (d != Vector3.zero) rb.linearVelocity = d * Mathf.Max(7, grab.throwVel.magnitude * 1.5f); else rb.linearVelocity = grab.throwVel * 1.5f; } }
    /// <summary>A little help: bends a throw toward the dummy or a target when it is nearly on line.</summary>
    public static Vector3 Aim(Vector3 from, Vector3 v, float cone, float range)
    {
        float best = cone; var r = Vector3.zero; foreach (var g in GoreDummy.Everyone) Try(g.parts[GoreDummy.Chest].rb.position + Vector3.up * .12f); foreach (var w in Walker.All) if (!w.body) Try(w.Chest + Vector3.up * .12f); foreach (var t in Breakable.All) if (t && t.Alive) Try(t.transform.position); return r;
        void Try(Vector3 p) { float a = Vector3.Angle(v, p - from); if (a < best && (p - from).magnitude < range) { best = a; r = (p - from).normalized; } }
    }
    /// <summary>An empty hand, squeezed, calls back the last weapon you threw.</summary>
    public static void Recall(Hand h) { Weapon best = null; foreach (var w in All) if (w.def.Thrown && w.taken && w.grab && !w.grab.Held && !w.calling && (!best || w.letGo > best.letGo)) best = w; if (!best) return; best.Unstick(); best.calling = h; best.auto = false; best.thrower = null; best.callFor = 0; best.rb.isKinematic = false; best.flying = 0; h.Buzz(.5f, .2f); Sfx.Play(Snd.Whoosh, h.Palm); }

    float callFor;
    void FixedUpdate()
    {
        var step = Business - lastTip; speed = step.magnitude > .35f ? Vector3.zero : Vector3.Lerp(speed, step / Time.fixedDeltaTime, .5f); lastTip = Business; if (!grab) return; var butt = transform.TransformPoint(new Vector3(0, low, 0)); var s2 = butt - lastLow; lowSpeed = s2.magnitude > .35f ? Vector3.zero : Vector3.Lerp(lowSpeed, s2 / Time.fixedDeltaTime, .5f); lastLow = butt; Blade(Time.fixedDeltaTime);
        if (autoHold > 0 && grab.Held) { if (grab.main.grip > .6f) autoHold = 0; else if (Time.time > autoHold) grab.LetGo(); }   // it clings to your hand for two seconds; squeeze to keep it
        if (thrower && Time.time > back) { var h = thrower; thrower = null; if (!grab.Held && !h.held && !PlayerLife.I.Lost(h)) { calling = h; auto = true; callFor = 0; rb.isKinematic = false; flying = 0; Sfx.Play(Snd.Whoosh, transform.position); } }
        if (calling) { if (calling.held || !auto && calling.grip < .3f) { calling = null; rb.useGravity = true; return; } rb.useGravity = false; var d = calling.Palm - transform.TransformPoint(def.Grip); if (d.magnitude < .28f) { var h = calling; calling = null; rb.useGravity = true; grab.Take(h); if (auto && h.grip < .6f) autoHold = Time.time + 2; Sfx.Play(Snd.Clang, h.Palm, .5f, 1.2f); h.Buzz(.9f, .1f); return; } if ((callFor += Time.fixedDeltaTime) > .7f) { rb.position += d.normalized * 9 * Time.fixedDeltaTime; rb.linearVelocity = Vector3.zero; } else rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, d.normalized * 11, .18f); rb.angularVelocity = def.Straight ? Vector3.zero : Vector3.Lerp(rb.angularVelocity, transform.right * 12, .1f); return; }   // caught on something: it comes straight through
        if (flying > 0) { flying -= Time.fixedDeltaTime; if (flying <= 0) rb.useGravity = true; } if (transform.position.y < -3) { rb.linearVelocity = Vector3.zero; transform.position = Shop.I.readySpot.position; rb.isKinematic = true; flying = 0; rb.useGravity = true; }
    }
    void Update()
    {
        Springing();
        if (!grab || !grab.Held || def.power != "lightning" || (zap -= Time.deltaTime) > 0 || !grab.main.TriggerDown) return; zap = .55f; var from = transform.TransformPoint(def.Muzzle); var dir = grab.main.Rot * Vector3.forward; var a = Aim(from, dir, 22, 12); if (a != Vector3.zero) dir = a; grab.main.Buzz(1, .15f);
        if (Physics.Raycast(from, dir, out var h, 14, Gun.Mask, QueryTriggerInteraction.Ignore)) { Fx.I.Lightning(from, h.point); Harmful(h.collider, h.point, h.normal, dir, 30, 14, Harm.Blast, .035f, false); } else Fx.I.Lightning(from, from + dir * 7);
    }

    /// <summary>Everything that hurts or breaks something goes through here.</summary>
    public static bool Harmful(Collider c, Vector3 p, Vector3 n, Vector3 dir, float damage, float impulse, Harm kind, float size, bool mark, bool through = false)
    {
        var d = Walker.Real(c, out int part); if (d) { if (d.Street) Walker.Alarm(p); d.Hit(part, p, dir, damage, impulse, kind, size, through); Sfx.Play(kind == Harm.Blunt ? Snd.Crack : kind == Harm.Fist ? Snd.Tap : Snd.Squish, p, Mathf.Clamp01(.4f + damage / 50)); return true; }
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
        if (!grab || c.contactCount == 0 || Time.time < hitAgain || saw != null) return; float v = flying > 0 || calling ? Mathf.Max(6, c.relativeVelocity.magnitude) : grab.Held ? speed.magnitude : 0; if (v < 1.4f) return; var k = c.GetContact(0); var body = k.otherCollider.GetComponentInParent<GoreDummy>();
        if (body && grab.Held && def.edge && transform.InverseTransformPoint(k.point).y < bladeLow - .004f)   // the bottom of the knife: a bruise, not a cut
        {
            float b = Mathf.Max(lowSpeed.magnitude, v * .5f); if (b < 1.2f) return; hitAgain = Time.time + .2f; Harmful(k.otherCollider, k.point, k.normal, lowSpeed.sqrMagnitude > .2f ? lowSpeed.normalized : -k.normal, Mathf.Clamp(b * 2.6f, 4, 12), def.mass * b * .8f, Harm.Fist, .03f, false); grab.main.Buzz(.6f, .06f); return;
        }
        if (body && Pointed && (flying > 0 || grab.Held)) { var ax = Axis; var mv = flying > 0 ? -c.relativeVelocity : tipSpeed; if (flying > 0 && mv.sqrMagnitude < .1f) mv = ax; if (Vector3.Dot(mv, ax) > .55f * mv.magnitude) { Enter(body, body.PartOf(k.otherCollider), k.point, ax, Mathf.Max(v, mv.magnitude)); return; } }
        bool cut = (def.edge || def.spikes) && sharp > .45f && !(def.kind == "axe" && grab.Held && transform.InverseTransformPoint(k.point).x < 0); var dir = (flying > 0 || calling ? -k.normal : speed).normalized; float f = Mathf.Clamp(v / 6, .15f, 1.3f); hitAgain = Time.time + .16f;
        if (def.Gun) { Blunt(c, 14, def.mass, v, grab); return; }
        if (!cut) { float dmg = def.damage * (def.kind is "blade" ? .22f : def.edge && sharp < .45f ? .5f : 1); if (body && def.kind is "hammer" or "club" or "axe") v *= 1.2f; Harmful(k.otherCollider, k.point, k.normal, dir, dmg * f, def.mass * v * .9f, Harm.Blunt, .04f, false); if (body && (def.edge || def.spikes) && sharp < .45f) Dull(body); if (!body) Sfx.Play(def.kind == "club" ? Snd.Tap : Snd.Clang, k.point, f * .7f); }
        else
        {
            GoreDummy.Cutting = def.damage < 55; bool hit = Harmful(k.otherCollider, k.point, k.normal, dir, def.damage * f * sharp, def.mass * v * .5f, Harm.Sharp, def.kind is "blade" or "spear" ? .034f : .05f, false); if (hit && Claw && body) for (int s = -1; s <= 1; s += 2) body.Hit(body.PartOf(k.otherCollider), k.point + transform.forward * (s * Gap), dir, 2, 0, Harm.Sharp, .026f); GoreDummy.Cutting = false; if (!hit) Sfx.Play(Snd.Clang, k.point, f * .5f, 1.4f);
            if (body) { Ghost(body, true); passing = body; clearAt = Time.time + .28f; } // the blade goes on through
        }
        if (grab.main) grab.main.Buzz(Mathf.Clamp01(f), .07f); if (def.power == "shock" && body) { for (int q = 0; q < 2; q++) Fx.I.Lightning(k.point, k.point + Random.insideUnitSphere * .22f); Sfx.Play(Snd.Blast, k.point, .5f, 1.6f); body.Shock(); } if (def.power == "lightning" && f > .9f && body) { Fx.I.Lightning(transform.TransformPoint(def.Muzzle), k.point); }
        if (flying > 0) { back = Mathf.Min(back, Time.time + .18f); flying = 0; rb.useGravity = true; rb.linearVelocity = Vector3.Reflect(-c.relativeVelocity, k.normal) * .25f + Vector3.up * 1.6f; }
    }
    Hand thrower; float back, autoHold; bool auto;
    // ------------------------------------------------------------ sawing
    Saw saw; float sawAgain, bladeTop = -99; public Saw Cutting => saw; Vector3 Sawing(Vector3 pos, Quaternion rot) { if (saw == null) return pos; Edge(out var a, out var b); return saw.Guide(pos, rot, a, b); }
    void EndSaw() { if (saw == null) return; if (saw.g.d) { passing = saw.g.d; clearAt = Time.time + .1f; } else if (saw.g.meat) Ghost(saw.g.meat, false); saw = null; sawAgain = Time.time + .25f; hitAgain = Time.time + .2f; }
    void Dull(GoreDummy d) { if (d) d.Note(d.lastHit.StartsWith("BRUISED") ? "TOO DULL, BRUISED\nSHARPEN IT" : "TOO DULL\nSHARPEN IT"); Shop.I.Say("That blade is dull! Hold the edge on the GRINDER until it says RAZOR SHARP."); }
    /// <summary>The two ends of the cutting edge.</summary>
    void Edge(out Vector3 a, out Vector3 b) { var e = def.EdgeAt; if (def.kind is "blade" && bladeTop > bladeLow) { a = new Vector3(e.x, bladeLow + .012f, e.z); b = new Vector3(e.x, bladeTop - .03f, e.z); } else { a = e + Vector3.down * .11f; b = e + Vector3.up * .11f; } }
    // ------------------------------------------------------------ stabbing
    float low, bladeLow = -99, outFor; Vector3 tipAt, lastPoint, tipSpeed, lastLow, lowSpeed; GoreDummy inside, passing; int inPart; Vector3 inAt; bool farSide; float clearAt; public bool Inside => inside; public bool FarSide => farSide;
    public bool Pointed => grab && def.edge && def.tip != null && def.tip.Length > 2 && sharp > .45f; public Vector3 Tip => transform.TransformPoint(tipAt); Vector3 Axis => transform.TransformDirection(new Vector3(0, tipAt.y - low, 0)).normalized; public Vector3 Butt => transform.TransformPoint(new Vector3(0, low, 0));
    void Measure() { low = 9; bladeLow = 9; foreach (var p in parts) { var b = p.model.GetComponent<MeshFilter>().sharedMesh.bounds; low = Mathf.Min(low, b.min.y); if (p.def.name.StartsWith("Blade") || p.def.name == "Point") { bladeLow = Mathf.Min(bladeLow, b.min.y); bladeTop = Mathf.Max(bladeTop, b.max.y); } } if (bladeLow > 8) bladeLow = -99; tipAt = PartDef.V(def.tip, 0); }
    /// <summary>While the blade is in him the two don't bump, so nothing gets pushed around.</summary>
    void Ghost(Component d, bool on) { foreach (var b in d.GetComponentsInChildren<Collider>()) { if (b.transform.IsChildOf(transform)) continue; foreach (var a in GetComponentsInChildren<Collider>()) if (a.enabled && b.enabled) Physics.IgnoreCollision(a, b, on); } }
    bool Overlaps(GoreDummy d)
    {
        foreach (var b in d.GetComponentsInChildren<Collider>()) { if (!b.enabled || b.transform.IsChildOf(transform) || b.GetComponentInParent<Weapon>()) continue; foreach (var a in GetComponentsInChildren<Collider>()) if (a.enabled && a.bounds.Intersects(b.bounds) && Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out _)) return true; } return false;
    }
    void Blade(float dt)
    {
        if (passing && !inside && Time.time > clearAt) { if (Overlaps(passing)) clearAt = Time.time + .08f; else { Ghost(passing, false); passing = null; } }   // only once it is really out of him
        var tip = Tip; var mv = (tip - lastPoint) / dt; lastPoint = tip; if (mv.magnitude > 40) mv = Vector3.zero; tipSpeed = Vector3.Lerp(tipSpeed, mv, .6f); if (inside) { Stay(tip, dt); return; }
        if (saw != null) { if (saw.Over || !grab.Held) EndSaw(); return; } if (grab.Held && !Claw && def.edge && def.kind is "blade" or "axe" && Time.time > sawAgain && speed.magnitude < 1.5f) { Edge(out var e0, out var e1); saw = Saw.Try(this, transform.TransformPoint(e0), transform.TransformPoint(e1)); if (saw != null) { if (sharp < .45f) { Dull(saw.g.d); saw = null; sawAgain = Time.time + 1; } else { if (saw.g.d) Ghost(saw.g.d, true); else if (saw.g.meat) Ghost(saw.g.meat, true); return; } } }
        if (!Pointed || !(grab.Held || flying > 0)) return; var ax = Axis; float along = Vector3.Dot(mv, ax); if (along < .45f || along < mv.magnitude * .55f) return;
        if (Physics.Raycast(tip - ax * .05f, ax, out var h, .075f + along * dt * 1.7f, LayerMask.GetMask("Dummy"), QueryTriggerInteraction.Ignore)) { var d = h.collider.GetComponentInParent<GoreDummy>(); if (d) Enter(d, d.PartOf(h.collider), h.point, ax, along); }
    }
    /// <summary>The point goes in.</summary>
    void Enter(GoreDummy d, int part, Vector3 at, Vector3 ax, float v)
    {
        if (part < 0) return; Ghost(d, true); inside = d; passing = null; inPart = part; inAt = d.parts[part].rb.transform.InverseTransformPoint(at); farSide = false; outFor = 0; float f = Mathf.Clamp(v / 4, .4f, 1.2f); hitAgain = Time.time + .25f; d.Hit(part, at, ax, def.damage * .7f * f * sharp, Mathf.Min(def.mass * v * .3f, 4), Harm.Stab, .022f); if (Claw) for (int s = -1; s <= 1; s += 2) d.Hit(part, at + transform.forward * (s * Gap), ax, 1, 0, Harm.Stab, .019f); Sfx.Play(Snd.Squish, at); if (grab.main) grab.main.Buzz(.8f, .09f);
        if (def.power == "shock") d.Shock(); if (flying > 0 && def.kind != "spear") { rb.position += ax * .09f; transform.position = rb.position; flying = 0; rb.useGravity = true; Stick(); }   // a thrown dagger stays in; a spear goes right through
    }
    void Stay(Vector3 tip, float dt)
    {
        var b = inside.parts[inPart].rb; var p = b.transform.TransformPoint(inAt); var ax = Axis; float depth = Vector3.Dot(tip - p, ax); var side = tip - p - ax * depth; inside.Ail(dt * 1.5f);
        if (!farSide && depth > .05f) foreach (var h in Physics.RaycastAll(tip + ax * .004f, -ax, depth - .03f, LayerMask.GetMask("Dummy"), QueryTriggerInteraction.Ignore)) if (h.collider.attachedRigidbody == b) { farSide = true; inside.Pierce(inPart, h.point, ax); if (grab.main) grab.main.Buzz(.6f, .06f); break; }
        if (grab.Held && side.magnitude > .01f) Hand.Soft(b, p, side, 140);   // he goes along a little when you twist it
        bool gone = depth < -.012f || depth > tipAt.y - low + .03f || side.magnitude > .28f; if (!gone) return; Blood.I.Spray(p, depth < 0 ? -ax : ax, 1.5f); Sfx.Play(Snd.Squish, p, .6f, 1.2f); passing = inside; inside = null; clearAt = Time.time + .05f;
    }
    /// <summary>Let go of it while it is in him and it stays there.</summary>
    void Stick() { rb.linearVelocity = rb.angularVelocity = Vector3.zero; rb.isKinematic = true; transform.SetParent(inside.parts[inPart].rb.transform, true); }
    public void Unstick() { if (!transform.parent) return; transform.SetParent(null, true); rb.isKinematic = false; }
    /// <summary>Is a cutting edge touching the grindstone?</summary>
    List<Vector3> rim;
    /// <summary>The cutting edge, point by point along the real mesh, in the weapon's own space.</summary>
    public List<Vector3> Rim()
    {
        if (rim != null) return rim; rim = new List<Vector3>(); if (def.edgeKind == "round") { for (int k = 0; k <= 64; k++) { float q = k * Mathf.PI / 32; rim.Add(new Vector3(Mathf.Cos(q), Mathf.Sin(q), 0) * def.radius); } return rim; }
        if (def.spikes && !def.edge) return rim; Edge(out var a, out var b); var u = b - a; float len = u.magnitude; if (len < .01f) return rim; u /= len; const int N = 28; var best = new float[N + 1]; var at = new Vector3[N + 1]; for (int k = 0; k <= N; k++) best[k] = 9;
        foreach (var f in GetComponentsInChildren<MeshFilter>()) { var m = transform.worldToLocalMatrix * f.transform.localToWorldMatrix; foreach (var p in f.sharedMesh.vertices) { var q = m.MultiplyPoint3x4(p); float t = Vector3.Dot(q - a, u) / len; if (t < -.02f || t > 1.02f) continue; int k = Mathf.Clamp(Mathf.RoundToInt(t * N), 0, N); float d = (q - a - u * (t * len)).magnitude; if (d < best[k]) { best[k] = d; at[k] = q; } } }
        var ok = new List<int>(); for (int k = 0; k <= N; k++) if (best[k] < .03f) ok.Add(k); if (ok.Count < 2) { rim.Add(a); rim.Add(b); return rim; }
        for (int k = 0, j = 0; k <= N; k++) { while (j < ok.Count - 2 && ok[j + 1] < k) j++; int i0 = ok[j], i1 = ok[j + 1]; Vector3 On(int i) => at[i] - u * Vector3.Dot(at[i] - a, u); rim.Add(a + u * (len * k / N) + Vector3.Lerp(On(i0), On(i1), Mathf.InverseLerp(i0, i1, k)) - a); }   // where the blade has no points of its own, the line runs straight on
        for (int pass = 0; pass < 6; pass++) { var old = rim.ToArray(); for (int k = 1; k < N; k++) rim[k] = old[k] * .5f + (old[k - 1] + old[k + 1]) * .25f; } return rim;
    }
    public bool NearEdge(Vector3 wheel, Vector3 axis, float radius, float half, out Vector3 at)
    {
        at = default; Vector3 best = default; float bd = 9; void Try(Vector3 p) { var d = p - wheel; float along = Mathf.Abs(Vector3.Dot(d, axis)); if (along > half) return; float r = (d - axis * Vector3.Dot(d, axis)).magnitude; if (r < bd) { bd = r; best = p; } }
        if (def.edgeKind == "round") for (int k = 0; k < 32; k++) { float a = k * Mathf.PI / 16; Try(transform.TransformPoint(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * def.radius)); } else { if (def.name == "Pickaxe") for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 5; k++) { float x = .235f - .025f * k; Try(transform.TransformPoint(new Vector3(s * x, .335f - 1.05f * (x - .025f) * (x - .025f), 0))); } else if (def.spikes) for (int k = -5; k <= 5; k++) Try(transform.TransformPoint(new Vector3(0, .3f + .026f * k, 0))); else { Edge(out var a, out var b); for (int k = 0; k <= 12; k++) Try(transform.TransformPoint(Vector3.Lerp(a, b, k / 12f))); } }
        at = best; return bd < radius + (def.spikes ? .06f : 0);
    }
}
