using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>One of the player's hands: picks things up, pulls triggers, and grips the dummy to tear him.</summary>
public class Hand : MonoBehaviour
{
    public bool right, bot; public Hand other; public Transform tracked; public Vector3 palm = new Vector3(0, -.03f, .01f);
    public float grip, trigger; public bool buttonA, buttonB; public Vector2 stick;
    [System.NonSerialized] public Grab held; [System.NonSerialized] public GoreDummy dummy; int dummyPart; public int Holds => dummyPart; Vector3 dummyAt, span; public Vector3 Velocity { get; private set; } public Vector3 Spin { get; private set; }
    /// <summary>How far the real handle in your fist stands up from where the controller points, in degrees. Measured from the controller itself.</summary>
    public float Tilt { get; private set; } = 60; InputAction aHold, aPoint; InputAction aGrip, aTrigger, aA, aB, aStick; bool was; Vector3 last; Quaternion lastR; readonly Vector3[] vs = new Vector3[5]; int vi; public bool TriggerDown { get; private set; } bool trig; public bool ADown { get; private set; } public bool BDown { get; private set; } bool aWas, bWas; float callTime;
    public Vector3 Palm => transform.TransformPoint(palm); /* A held controller is a fist with the palm facing inward, so the hand is rolled a quarter turn from where the controller points. */ public Quaternion Roll => Quaternion.Euler(0, 0, right ? -90 : 90); public Quaternion Rot => transform.rotation * Quaternion.Inverse(Roll); public static readonly Collider[] hits = new Collider[48];
    void OnEnable()
    {
        string h = right ? "<XRController>{RightHand}/" : "<XRController>{LeftHand}/"; aGrip = new InputAction(binding: h + "grip"); aTrigger = new InputAction(binding: h + "trigger"); aA = new InputAction(binding: h + "primaryButton"); aB = new InputAction(binding: h + "secondaryButton"); aStick = new InputAction(binding: h + "primary2DAxis");
        aHold = new InputAction(binding: h + "deviceRotation", expectedControlType: "Quaternion"); aPoint = new InputAction(binding: h + "pointerRotation", expectedControlType: "Quaternion"); aStick.AddBinding(h + "thumbstick"); aA.AddBinding(h + "{PrimaryButton}"); foreach (var a in new[] { aGrip, aTrigger, aA, aB, aStick, aHold, aPoint }) a.Enable(); last = transform.position; lastR = transform.rotation;
    }
    void OnDisable() { foreach (var a in new[] { aGrip, aTrigger, aA, aB, aStick, aHold, aPoint }) { a.Disable(); a.Dispose(); } }
    public void Buzz(float power, float time) { var d = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(right ? UnityEngine.XR.XRNode.RightHand : UnityEngine.XR.XRNode.LeftHand); if (d.isValid) d.SendHapticImpulse(0, power, time); }

    void Update()
    {
        if (tracked && !bot) transform.rotation = tracked.rotation * Roll;
        if (!bot) { grip = aGrip.ReadValue<float>(); trigger = aTrigger.ReadValue<float>(); buttonA = aA.IsPressed(); buttonB = aB.IsPressed(); stick = aStick.ReadValue<Vector2>(); Quaternion rod = aHold.ReadValue<Quaternion>(), aim = aPoint.ReadValue<Quaternion>(); if (Quaternion.Dot(rod, rod) > .9f && Quaternion.Dot(aim, aim) > .9f) { var d = Quaternion.Inverse(aim) * (rod * Vector3.forward); float up = Mathf.Atan2(d.y, d.z) * Mathf.Rad2Deg; if (Mathf.Abs(d.x) < .35f && up > 30 && up < 95) Tilt = up; } }
        if (PlayerLife.I && PlayerLife.I.Lost(this)) { grip = trigger = 0; buttonA = buttonB = false; } bool t = trigger > .55f; TriggerDown = t && !trig; trig = t; ADown = buttonA && !aWas; aWas = buttonA; BDown = buttonB && !bWas; bWas = buttonB;
        float dt = Mathf.Max(Time.deltaTime, .001f); if ((transform.position - last).sqrMagnitude > .09f) { last = transform.position; System.Array.Clear(vs, 0, 5); } vs[vi++ % 5] = (transform.position - last) / dt; last = transform.position; var s = Vector3.zero; foreach (var v in vs) s += v; Velocity = s / 5; (transform.rotation * Quaternion.Inverse(lastR)).ToAngleAxis(out float a, out var ax); lastR = transform.rotation; if (a > 180) a -= 360; if (!float.IsInfinity(ax.x)) Spin = Vector3.Lerp(Spin, Vector3.ClampMagnitude(ax * a * Mathf.Deg2Rad / dt, 25), .4f);
        bool g = was ? grip > .35f : grip > .6f; if (g && !was && !held) Close(); if (!g && was) Open(); was = g;
        if (own) PlayerLife.I.PullOwn(this); if (g && trig && !held && !dummy && !own && !rack && !buttonA && !Vehicle.Mine) { callTime += Time.deltaTime; if (callTime > .25f) { callTime = -1; Weapon.Recall(this); } } else callTime = 0;
    }
    [System.NonSerialized] public bool own; public void LetGo() { if (held) held.LetGo(); Free(); }
    public Vector3 Fingers => transform.TransformPoint(palm + new Vector3(0, -.005f, .085f)); [System.NonSerialized] public GoreDummy eyeOf; int eye;
    /// <summary>The gun whose slide this hand is pulling.</summary>
    [System.NonSerialized] public Reload rack;
    void Close()
    {
        var gun = other.held ? other.held.GetComponent<Gun>() : null; if (gun && gun.re && gun.re.Take(this)) return; if (AmmoBelt.I && AmmoBelt.I.Give(this)) return;
        var victim = GoreDummy.Nearest(Palm); if (victim && (eye = victim.EyeNear(Fingers, .075f)) >= 0) { eyeOf = victim; Buzz(.5f, .05f); Sfx.Play(Snd.Squish, Fingers, .5f, 1.4f); return; }
        int o = victim ? victim.OrganNear(Vector3.Lerp(Palm, Fingers, .35f), other.dummy == victim ? .05f : .075f) : -1; if (o >= 0) { victim.TakeOrgan(o).Take(this); Buzz(.7f, .08f); return; }
        int n = Physics.OverlapSphereNonAlloc(Palm, .11f, hits, LayerMask.GetMask("Grab", "Dummy"), QueryTriggerInteraction.Ignore); Grab best = null; float bd = 9; GoreDummy bodyHit = null; int part = -1; float pd = 9; Vector3 at = default;
        for (int k = 0; k < n; k++)
        {
            var c = hits[k]; var p = c.ClosestPoint(Palm); float d = (p - Palm).magnitude; var gr = c.GetComponentInParent<Grab>(); if (gr) { d += (c.bounds.center - Palm).magnitude * .12f; /* of two things lying side by side you get the one your hand is on */ if (!gr.locked && (gr.allow == null || gr.allow(this)) && d < bd) { bd = d; best = gr; } continue; }
            var b = c.GetComponentInParent<GoreDummy>(); if (!b && !best && c.GetComponentInParent<Walker>()) { b = Walker.Real(c, out int wp); if (b && d < pd) { pd = d; bodyHit = b; part = wp; at = p; } continue; } if (b && d < pd) { pd = d; bodyHit = b; part = b.PartOf(c); at = p; }
        }
        if (best) best.Take(this); else if (part >= 0) { dummy = bodyHit; dummyPart = part; dummyAt = dummy.parts[part].rb.transform.InverseTransformPoint(at); dummy.Hold(part, 1); effort = Vector3.zero; if (other.dummy == dummy) span = other.span = Span(); Buzz(.5f, .05f); } else own = PlayerLife.I.TakeOwn(this);
    }
    float tearing; /// <summary>From the left hand to the right, seen from his chest.</summary>
    Vector3 Span() { var r = right ? this : other; return dummy.parts[GoreDummy.Chest].rb.transform.InverseTransformDirection(r.Palm - r.other.Palm); }
    bool OnArm => dummyPart is 3 or 6; bool OnBody => dummyPart <= GoreDummy.Head || OnArm && (other.OnArm || dummy.NearJoint(dummyPart, dummy.parts[dummyPart].rb.transform.TransformPoint(dummyAt), .15f));
    /// <summary>How far your hands have gone apart to his left and right since you took hold, or 0 when you pull some other way.</summary>
    public static float Sideways(GoreDummy d)
    {
        var h = PlayerBody.Hands[0]; if (!h || h.dummy != d || h.other.dummy != d || !d.CanSplit || !h.OnBody || !h.other.OnBody) return 0; var now = h.Span(); var g = now - h.span; float s = g.x * Mathf.Sign(now.x); return s > Mathf.Abs(g.y) ? s : 0;
    }
    void Open() { if (held && !held.sticky) held.Drop(this); Free(); }
    void LateUpdate() { if (eyeOf) { eyeOf.HoldEye(eye, Fingers, Rot); if (eyeOf.Nerve(eye)) Buzz(.25f, .02f); } }
    void Free() { own = false; rack = null; if (eyeOf) eyeOf.DropEye(eye, Velocity); eyeOf = null; if (dummy) dummy.Hold(dummyPart, -1); dummy = null; }
    /// <summary>A soft push toward a place that can never overshoot, however light the thing is.</summary>
    public static void Soft(Rigidbody rb, Vector3 w, Vector3 d, float most) { if (rb.isKinematic) return; float dt = Time.fixedDeltaTime; var t = rb.inertiaTensor; float m = 1 / (1 / rb.mass + (w - rb.worldCenterOfMass).sqrMagnitude / Mathf.Min(t.x, Mathf.Min(t.y, t.z))); rb.AddForceAtPosition(Vector3.ClampMagnitude(d * (.2f * m / (dt * dt)) - rb.GetPointVelocity(w) * (.3f * m / dt), most), w); }
    Vector3 effort;
    /// <summary>Draws a body part to the hand. Light parts are pulled softly enough that they never overshoot; the longer you pull, the harder it gets.</summary>
    void Pull(Rigidbody rb, Vector3 w, Vector3 d)
    {
        float dt = Time.fixedDeltaTime; var t = rb.inertiaTensor; float m = 1 / (1 / rb.mass + (w - rb.worldCenterOfMass).sqrMagnitude / Mathf.Min(t.x, Mathf.Min(t.y, t.z))), k = Mathf.Min(9000, .3f * m / (dt * dt)), c = Mathf.Min(600, .6f * m / dt);
        effort = d.magnitude > .04f ? Vector3.ClampMagnitude(effort + d * 9000 * dt, 1900) : Vector3.Lerp(effort, Vector3.zero, dt * 6); rb.AddForceAtPosition(Vector3.ClampMagnitude(d * k + effort - rb.GetPointVelocity(w) * c, 2600), w);
    }
    float punchAgain; public float Punched { get; private set; }
    /// <summary>How far your hands are ahead of what they hold, added up: a light tug is not enough to tear anything.</summary>
    public static float Tug(GoreDummy d) { float s = 0; foreach (var h in PlayerBody.Hands) if (h && h.dummy == d) s += (h.Palm - d.parts[h.dummyPart].rb.transform.TransformPoint(h.dummyAt)).magnitude; return s; }
    /// <summary>A fast empty hand is a punch. It counts once, then the hand has to slow down or pull back.</summary>
    void Punch()
    {
        if (held || dummy || eyeOf || own || rack || Time.time < punchAgain || PlayerLife.I.Lost(this)) return; float v = Velocity.magnitude; if (v < 1.5f) return; int n = Physics.OverlapSphereNonAlloc(Palm + transform.forward * .05f, .075f, hits, LayerMask.GetMask("Dummy"), QueryTriggerInteraction.Ignore); Component any = null; Collider on = null; float bd = 9; var me = Palm; Vector3 at = default;
        for (int k = 0; k < n; k++) { Component b = hits[k].GetComponentInParent<GoreDummy>(); if (!b) b = hits[k].GetComponentInParent<Walker>(); if (!b) continue; var p = hits[k].ClosestPoint(me); float d = (p - me).magnitude; if (d < bd) { bd = d; any = b; on = hits[k]; at = p; } }
        if (!any || Vector3.Dot(Velocity, on.bounds.center - me) < 0) return; var dir = Velocity / v; if (bd < .01f && on.Raycast(new Ray(me - dir * .4f, dir), out var h, .6f)) at = h.point; var who = Walker.Real(on, out int onPart); if (!who) return; if (who.Street) Walker.Alarm(at); punchAgain = Time.time + .22f; Punched = Mathf.Clamp(v * 2.4f, 3.5f, 12) * (PlayerBody.I && PlayerBody.I.suit ? 1.6f : 1);
        if (PlayerBody.I.suit && PlayerBody.I.suit.def.power == "pulse" && grip < .5f)   // the cat suit's claws: three cuts side by side
        {
            var s = transform.right * .022f; int w = who.PartOf(on); who.Hit(w, at, dir, Punched * 1.5f, v * 1.5f, Harm.Sharp, .020f); who.Hit(w, at + s, dir, 2, 0, Harm.Sharp, .018f); who.Hit(w, at - s, dir, 2, 0, Harm.Sharp, .018f); Sfx.Play(Snd.Squish, at); Buzz(.9f, .07f); return;
        }
        who.Hit(who.PartOf(on), at, dir, Punched, Mathf.Min(v * 3.2f, 22), Harm.Fist); Sfx.Play(Snd.Tap, at, .9f, .6f); Buzz(Mathf.Clamp01(.3f + v / 7), .07f);
    }
    void FixedUpdate()
    {
        Punch();
        if (!dummy) return; var rb = dummy.parts[dummyPart].rb; var w = rb.transform.TransformPoint(dummyAt); var d = Palm - w; if (right) { float stretch = Sideways(dummy); if (stretch > .15f) { float b = Mathf.Clamp01(stretch * 2); Buzz(b, .02f); other.Buzz(b, .02f); } tearing = stretch > .33f ? tearing + Time.fixedDeltaTime : 0; if (tearing > .25f) { tearing = 0; dummy.Split(Vector3.zero); Free(); other.Free(); Buzz(1, .3f); other.Buzz(1, .3f); return; } }   // pulling hard sideways with both hands, and keeping it up, rips him down the middle
        if (d.magnitude > .7f) { Free(); return; }
        Pull(rb, w, d); if (d.magnitude > .05f) Buzz(Mathf.Clamp01(d.magnitude * 3), .02f);
    }
}
