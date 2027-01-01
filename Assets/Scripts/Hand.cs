using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>One of the player's hands: picks things up, pulls triggers, and grips the dummy to tear him.</summary>
public class Hand : MonoBehaviour
{
    public bool right, bot; public Hand other; public Transform tracked; public Vector3 palm = new Vector3(0, -.03f, .01f);
    public float grip, trigger; public bool buttonA, buttonB; public Vector2 stick;
    [System.NonSerialized] public Grab held; [System.NonSerialized] public GoreDummy dummy; int dummyPart; Vector3 dummyAt; float apart; public Vector3 Velocity { get; private set; } public Vector3 Spin { get; private set; }
    InputAction aGrip, aTrigger, aA, aB, aStick; bool was; Vector3 last; Quaternion lastR; readonly Vector3[] vs = new Vector3[5]; int vi; public bool TriggerDown { get; private set; } bool trig; public bool ADown { get; private set; } bool aWas; float callTime;
    public Vector3 Palm => transform.TransformPoint(palm); public Quaternion Rot => transform.rotation; public static readonly Collider[] hits = new Collider[48];
    void OnEnable()
    {
        string h = right ? "<XRController>{RightHand}/" : "<XRController>{LeftHand}/"; aGrip = new InputAction(binding: h + "grip"); aTrigger = new InputAction(binding: h + "trigger"); aA = new InputAction(binding: h + "primaryButton"); aB = new InputAction(binding: h + "secondaryButton"); aStick = new InputAction(binding: h + "primary2DAxis");
        aStick.AddBinding(h + "thumbstick"); aA.AddBinding(h + "{PrimaryButton}"); foreach (var a in new[] { aGrip, aTrigger, aA, aB, aStick }) a.Enable(); last = transform.position; lastR = transform.rotation;
    }
    void OnDisable() { foreach (var a in new[] { aGrip, aTrigger, aA, aB, aStick }) { a.Disable(); a.Dispose(); } }
    public void Buzz(float power, float time) { var d = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(right ? UnityEngine.XR.XRNode.RightHand : UnityEngine.XR.XRNode.LeftHand); if (d.isValid) d.SendHapticImpulse(0, power, time); }

    void Update()
    {
        if (tracked && !bot) transform.rotation = tracked.rotation;
        if (!bot) { grip = aGrip.ReadValue<float>(); trigger = aTrigger.ReadValue<float>(); buttonA = aA.IsPressed(); buttonB = aB.IsPressed(); stick = aStick.ReadValue<Vector2>(); }
        bool t = trigger > .55f; TriggerDown = t && !trig; trig = t; ADown = buttonA && !aWas; aWas = buttonA;
        float dt = Mathf.Max(Time.deltaTime, .001f); vs[vi++ % 5] = (transform.position - last) / dt; last = transform.position; var s = Vector3.zero; foreach (var v in vs) s += v; Velocity = s / 5; (transform.rotation * Quaternion.Inverse(lastR)).ToAngleAxis(out float a, out var ax); lastR = transform.rotation; if (a > 180) a -= 360; if (!float.IsInfinity(ax.x)) Spin = Vector3.Lerp(Spin, Vector3.ClampMagnitude(ax * a * Mathf.Deg2Rad / dt, 25), .4f);
        bool g = was ? grip > .35f : grip > .6f; if (g && !was) Close(); if (!g && was) Open(); was = g;
        if (g && trig && !held && !dummy) { callTime += Time.deltaTime; if (callTime > .25f) { callTime = -1; Weapon.Recall(this); } } else callTime = 0;
    }
    void Close()
    {
        int n = Physics.OverlapSphereNonAlloc(Palm, .11f, hits, LayerMask.GetMask("Grab", "Dummy"), QueryTriggerInteraction.Ignore); Grab best = null; float bd = 9; GoreDummy bodyHit = null; int part = -1; float pd = 9; Vector3 at = default;
        for (int k = 0; k < n; k++)
        {
            var c = hits[k]; var p = c.ClosestPoint(Palm); float d = (p - Palm).magnitude; var gr = c.GetComponentInParent<Grab>(); if (gr) { if (!gr.locked && (gr.allow == null || gr.allow(this)) && d < bd) { bd = d; best = gr; } continue; }
            var b = c.GetComponentInParent<GoreDummy>(); if (b && d < pd) { pd = d; bodyHit = b; part = b.PartOf(c); at = p; }
        }
        if (best) best.Take(this); else if (part >= 0) { dummy = bodyHit; dummyPart = part; dummyAt = dummy.parts[part].rb.transform.InverseTransformPoint(at); dummy.Hold(part, 1); apart = other.dummy == dummy ? Wide() : 0; if (other.dummy == dummy) other.apart = apart; Buzz(.5f, .05f); }
    }
    float Wide() => Mathf.Abs(Vector3.Dot(Palm - other.Palm, dummy.parts[GoreDummy.Chest].rb.transform.right));
    static bool Side(int p) => p <= 3 || p == 6;
    void Open() { if (held) held.Drop(this); Free(); }
    void Free() { if (dummy) dummy.Hold(dummyPart, -1); dummy = null; }
    void FixedUpdate()
    {
        if (!dummy) return; var rb = dummy.parts[dummyPart].rb; var w = rb.transform.TransformPoint(dummyAt); var d = Palm - w; if (right && other.dummy == dummy && Side(dummyPart) && Side(other.dummyPart) && !(dummyPart == GoreDummy.Pelvis ^ other.dummyPart == GoreDummy.Pelvis) && Wide() - apart > .30f) { dummy.Split(Vector3.zero); Free(); other.Free(); Buzz(1, .3f); other.Buzz(1, .3f); return; }   // both hands pulling sideways rips him down the middle
        if (d.magnitude > .7f) { Free(); return; }
        rb.AddForceAtPosition(Vector3.ClampMagnitude(d * 9000 - rb.GetPointVelocity(w) * 240, 2600), w); if (d.magnitude > .05f) Buzz(Mathf.Clamp01(d.magnitude * 3), .02f);
    }
}
