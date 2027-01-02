using System.Collections.Generic;
using UnityEngine;

/// <summary>Something you built that you can ride. This part is about getting in and out, your seat, the buttons and holding the controls.</summary>
[DefaultExecutionOrder(-200)]
public abstract partial class Vehicle : MonoBehaviour
{
    public static Vehicle Mine; public static readonly List<Vehicle> All = new List<Vehicle>(); public ItemDef def; public Rigidbody rb; public Transform model; readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>(); readonly List<Material> mine = new List<Material>();
    protected static PlayerBody P => PlayerBody.I; protected bool Driving => Mine == this; public Vector3 Home { get; private set; } public Quaternion HomeRot { get; private set; } Sign sign; Vector3 seatAt; Quaternion seatRot = Quaternion.identity; float busy; public float Hits { get; private set; }
    void OnEnable() => All.Add(this); void OnDisable() { All.Remove(this); if (Mine == this) Mine = null; }
    public Transform Part(string n) => parts.TryGetValue(n, out var t) ? t : null;
    public bool Has(string mark) => System.Array.IndexOf(def.marks, mark) >= 0;
    /// <summary>A named spot on the model, in this thing's own space.</summary>
    public Vector3 Mark(string n) { int k = System.Array.IndexOf(def.marks, n); return PartDef.V(def.markAt, k * 3) * (n.EndsWith("Axis") ? 1 : def.full); }

    /// <summary>Puts the full-size one outside, painted the way you painted the small one.</summary>
    public static Vehicle Spawn(ItemDef d, Color a, Color b)
    {
        foreach (var v in All.ToArray()) if (v.def == d) { if (Mine == v) v.GetOut(); v.gameObject.SetActive(false); Destroy(v.gameObject); }
        var pad = Outdoors.I.Pad(d.name); var g = new GameObject(d.title); g.transform.SetPositionAndRotation(pad.position, pad.rotation); var r = g.AddComponent<Rigidbody>(); Vehicle q = d.name == "Supercar" ? g.AddComponent<Car>() : d.name == "Helicopter" ? g.AddComponent<Chopper>() : g.AddComponent<Jet>(); q.def = d; q.rb = r; q.Make(a, b); return q;
    }
    void Make(Color a, Color b)
    {
        Home = transform.position; HomeRot = transform.rotation; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.maxDepenetrationVelocity = 4;
        model = Instantiate(Resources.Load<GameObject>("Parts/" + def.name), transform).transform; model.name = "Model"; model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity; model.localScale = Vector3.one * def.full; foreach (var c in model.GetComponentsInChildren<Collider>()) DestroyImmediate(c);
        var made = new Dictionary<Material, Material>(); foreach (var x in model.GetComponentsInChildren<MeshRenderer>()) { var ms = x.sharedMaterials; for (int k = 0; k < ms.Length; k++) { var m = ms[k]; if (!m.HasProperty("_BumpScale")) continue; if (!made.TryGetValue(m, out var n)) { n = made[m] = new Material(m) { name = m.name }; mine.Add(n); n.SetFloat("_BumpScale", m.GetFloat("_BumpScale") * def.full); if (m.name == "Paint") { n.SetColor("_BaseColor", a); n.SetColor("_Color2", b); } if (m.name == "Paint2") n.SetColor("_BaseColor", b); } ms[k] = n; } x.sharedMaterials = ms; }
        foreach (Transform t in model) parts[t.name] = t; Body(); sign = Sign.Make(transform, Mark("door") + Vector3.up * .55f, Quaternion.identity, .055f, new Color(1, .9f, .4f), "GRAB HERE TO GET IN"); Set();
    }
    protected BoxCollider Box(Vector3 c, Vector3 s) { var b = gameObject.AddComponent<BoxCollider>(); b.center = c; b.size = s; return b; }
    /// <summary>A button inside, pressed with a finger or a fist like the ones in the workshop.</summary>
    protected PushButton Button(Act act, Vector3 at, Quaternion rot, string word, Transform on = null, float size = .62f, string color = "Red")
    {
        var g = Instantiate(Resources.Load<GameObject>("RideButton" + color), on ? on : transform); g.transform.localPosition = at; g.transform.localRotation = rot; g.transform.localScale = Vector3.one * size; var b = g.GetComponent<PushButton>(); b.act = act; b.ride = this; Sign.Make(g.transform, new Vector3(0, .006f, -.085f), Quaternion.Euler(90, 0, 0), .040f, Color.white, word); return b;
    }
    /// <summary>The shape you bump into, the weight, and the buttons.</summary>
    protected abstract void Body(); protected virtual void Set() { } protected abstract void Drive(float dt); protected abstract void Show(float dt); protected virtual void Left() { }

    /// <summary>A hand that holds something shoots with its trigger, so that trigger does not drive.</summary>
    protected static float Pedal(Hand h) => h.held || h.dummy || h.grip > .5f && h.buttonA ? 0 : h.trigger; protected float Gas => Driving ? Pedal(P.right) : 0; protected float Brake => Driving ? Pedal(P.left) : 0;
    protected static bool Empty(Hand h) => h && h.grip > .5f && !h.held && !h.dummy && !h.own; protected Vector3 Local(Hand h) => transform.InverseTransformPoint(h.Palm);

    public void GetIn()
    {
        if (Mine == this) return; if (Mine) Mine.GetOut(); Mine = this; busy = Time.time + .6f; var r = P.GetComponent<Rigidbody>(); r.isKinematic = true; r.interpolation = RigidbodyInterpolation.None; P.mover.enabled = false; foreach (var c in P.GetComponentsInChildren<Collider>()) if (c.transform == P.transform || c.gameObject.layer == P.gameObject.layer) c.enabled = false; Sit(); sign.gameObject.SetActive(false); Sfx.Play(Snd.Snap, P.head.position, .8f, .6f); foreach (var h in PlayerBody.Hands) { h.Buzz(.6f, .1f); if (h.held) h.held.Ride(true); } Shop.I.Say("You're in. " + Help);
    }
    public abstract string Help { get; }
    /// <summary>Moves you so that your eyes are where the driver's eyes should be, looking ahead.</summary>
    public void Sit() { var t = P.transform; t.rotation = transform.rotation * Quaternion.Euler(0, -P.head.localEulerAngles.y, 0); t.position += transform.TransformPoint(Mark("seat")) - P.head.position; seatRot = Quaternion.Inverse(transform.rotation) * t.rotation; seatAt = transform.InverseTransformPoint(t.position); }
    public void GetOut()
    {
        if (Mine != this) return; Mine = null; busy = Time.time + 1.2f; Left(); var d = Mark("door"); var side = transform.TransformPoint(new Vector3(d.x + Mathf.Sign(d.x) * .75f, d.y, d.z)); var flat = Vector3.ProjectOnPlane(transform.forward, Vector3.up); if (flat.sqrMagnitude < .01f) flat = Vector3.forward;
        P.transform.rotation = Quaternion.LookRotation(flat) * Quaternion.Euler(0, -P.head.localEulerAngles.y, 0); float y = Physics.Raycast(side + Vector3.up * .8f, Vector3.down, out var hit, 400, 1 | 1 << 14, QueryTriggerInteraction.Ignore) ? hit.point.y : 0; if (side.y - y < 2.6f) side.y = y + Rig.EyeHeight + .04f; P.transform.position += side - P.head.position;
        var r = P.GetComponent<Rigidbody>(); foreach (var c in P.GetComponentsInChildren<Collider>(true)) if (c.transform == P.transform || c.gameObject.layer == P.gameObject.layer) c.enabled = true; r.position = P.transform.position; r.rotation = P.transform.rotation; r.isKinematic = false; r.linearVelocity = rb.linearVelocity * .5f; r.useGravity = true; foreach (var h in PlayerBody.Hands) { if (!h.bot && h.tracked) h.transform.position = h.tracked.position; if (h.held) h.held.Ride(false); } P.mover.enabled = true; P.mover.InitializeValues(); sign.gameObject.SetActive(true); Sfx.Play(Snd.Snap, P.head.position, .8f, .5f);
    }
    protected virtual void Update()
    {
        if (Driving) { P.transform.SetPositionAndRotation(transform.TransformPoint(seatAt), transform.rotation * seatRot); foreach (var h in PlayerBody.Hands) if (h.bot) h.transform.position = h.tracked.position; return; }
        var w = transform.TransformPoint(Mark("door")); var to = w - P.head.position; bool near = !Mine && new Vector2(to.x, to.z).magnitude < 2.6f; sign.gameObject.SetActive(near); if (!near) return; var look = Vector3.ProjectOnPlane(sign.transform.position - P.head.position, Vector3.up); if (look.sqrMagnitude > .001f) sign.transform.rotation = Quaternion.LookRotation(look);
        sign.transform.position = new Vector3(w.x, Mathf.Min(w.y + .35f, P.head.position.y + .45f), w.z); if (Time.time < busy) return; foreach (var h in PlayerBody.Hands) if (Empty(h)) { var q = h.Palm - w; if (new Vector2(q.x, q.z).magnitude < .42f && Mathf.Abs(q.y) < 1.3f) { GetIn(); return; } }
    }
    protected virtual void LateUpdate() => Show(Time.deltaTime);
    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime; Drive(dt); var c = Outdoors.Middle; var p = rb.position - c; p.y = 0; if (p.magnitude > Outdoors.Edge) { var n = p.normalized; var v = rb.linearVelocity; float o = Vector3.Dot(v, n); if (o > 0) rb.linearVelocity = v - n * o; rb.position -= n * (p.magnitude - Outdoors.Edge) * .2f; } if (rb.position.y > 150 && rb.linearVelocity.y > 0) rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        if (rb.position.y < -5) Back();
    }
    BoxCollider[] hull; /// <summary>Is this spot inside the body of it, or this close to it?</summary>
    public bool Touches(Vector3 w, float r) { hull ??= GetComponents<BoxCollider>(); var p = transform.InverseTransformPoint(w); foreach (var b in hull) if (b && b.enabled && !b.isTrigger) { var q = p - b.center; var e = b.size / 2; if ((q - new Vector3(Mathf.Clamp(q.x, -e.x, e.x), Mathf.Clamp(q.y, -e.y, e.y), Mathf.Clamp(q.z, -e.z, e.z))).magnitude < r) return true; } return false; }
    /// <summary>Back to where it started.</summary>
    public void Back() { rb.linearVelocity = rb.angularVelocity = Vector3.zero; rb.position = Home + Vector3.up * .2f; rb.rotation = HomeRot; transform.SetPositionAndRotation(rb.position, rb.rotation); Left(); }
    float crashed; void OnCollisionEnter(Collision c)
    {
        float v = c.relativeVelocity.magnitude; if (c.contactCount == 0) return; var k = c.GetContact(0); var w = k.otherCollider.GetComponentInParent<Walker>(); var g = w ? null : k.otherCollider.GetComponentInParent<GoreDummy>();
        if (w) { if (v > 1.5f) { Hits++; w.Struck(k.otherCollider, k.point, rb.linearVelocity, v); } return; } if (g) { Ram(g, g.PartOf(k.otherCollider), k.point, rb.linearVelocity, v); return; }
        if (v < 4 || Time.time < crashed) return; crashed = Time.time + .35f; Sfx.Play(Snd.Crash, k.point, Mathf.Clamp01(v / 16)); Fx.I.Sparks(k.point, k.normal, 30, new Color(2, 1.2f, .4f), 5); if (Driving) foreach (var h in PlayerBody.Hands) h.Buzz(1, .15f);
    }
    /// <summary>What a car does to a monkey.</summary>
    public static void Ram(GoreDummy g, int part, Vector3 at, Vector3 way, float v) { if (part < 0 || v < 2) return; var d = (way.normalized + Vector3.up * .35f).normalized; g.Hit(part, at, d, Mathf.Clamp(v * 2.6f, 6, 60), Mathf.Min(v * 7, 130), Harm.Blunt, .04f); if (v > 4) g.KnockOut(9); foreach (var p in g.parts) if (!p.rb.isKinematic && !p.cut) p.rb.AddForce(d * Mathf.Min(v * .55f, 11), ForceMode.VelocityChange); Sfx.Play(Snd.Tap, at, 1, .5f); }
    void OnDestroy() { if (Mine == this) GetOut(); foreach (var m in mine) Destroy(m); }

    // ------------------------------------------------------------ holding the controls
    /// <summary>A stick you hold: how far the hand has moved since it took hold, from -1 to 1 each way.</summary>
    protected class Held
    {
        public Hand h; Vector3 from; public Vector3 at; public bool On => h;
        public Vector3 Read(Vehicle v, Vector3 top, float reach, float full)
        {
            if (h && !Empty(h)) h = null; if (v.Driving && !h) foreach (var q in PlayerBody.Hands) if (Empty(q) && (v.Local(q) - top).magnitude < reach && !v.Busy(q)) { h = q; from = v.Local(q); q.Buzz(.5f, .05f); } if (!v.Driving) h = null; return h ? Vector3.ClampMagnitude((v.Local(h) - from) / full, 1) : Vector3.zero;
        }
    }
    protected virtual bool Busy(Hand h) => false; public virtual void Window() { } public virtual bool WindowOpen => false;
}
