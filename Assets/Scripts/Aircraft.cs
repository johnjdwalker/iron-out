using UnityEngine;

/// <summary>The helicopter: right trigger up, left trigger down, the stick tilts it the way you push. Let go and it hovers.</summary>
public class Chopper : Vehicle
{
    public override string Help => "Hold the stick between your knees and push it where you want to go. Right trigger goes up, left trigger goes down. Push a thumbstick sideways to turn."; readonly Held stick = new Held(), lever = new Held(); float spin; Vector3 tilt; public float Spin => spin; public bool Ground { get; private set; } Transform main, tail; Vector3 main0, tail0, stick0;
    protected override void Body()
    {
        rb.mass = 900; rb.angularDamping = 1; rb.linearDamping = .05f; Box(new Vector3(0, 1.15f, .1f), new Vector3(1.35f, 1.3f, 3.5f)); Box(new Vector3(0, 1.5f, -3.2f), new Vector3(.4f, .5f, 3f)); foreach (int s in new[] { 1, -1 }) Box(new Vector3(s * .92f, .07f, .1f), new Vector3(.10f, .13f, 3.0f)); rb.centerOfMass = new Vector3(0, .7f, 0); rb.inertiaTensor = new Vector3(1800, 1900, 900); rb.inertiaTensorRotation = Quaternion.identity; rb.maxAngularVelocity = 4;
        main = Part("Rotor"); tail = Part("TailRotor"); main0 = main.localPosition; tail0 = tail.localPosition; stick0 = Part("Stick").localPosition; Button(Act.GetOut, new Vector3(-.10f, .985f, 1.13f), Quaternion.Euler(-72, 0, 0), "GET OUT", null, .7f, "Yellow");
    }
    protected override void Drive(float dt)
    {
        spin = Mathf.MoveTowards(spin, Driving ? 1 : 0, dt / (Driving ? 2.2f : 5)); var s = stick.Read(this, Mark("stick") + Vector3.up * .30f, .22f, .16f); var l = lever.Read(this, Mark("lever") + new Vector3(0, .22f, .35f), .17f, .16f); tilt = Vector3.Lerp(tilt, new Vector3(s.x, 0, s.z), 1 - Mathf.Exp(-8 * dt)); Ground = Physics.Raycast(rb.position + Vector3.up * .5f, Vector3.down, .75f, 1, QueryTriggerInteraction.Ignore); rb.useGravity = spin < .8f; if (spin < .8f) return;
        float turn = Driving ? Mathf.Abs(P.right.stick.x) > Mathf.Abs(P.left.stick.x) ? P.right.stick.x : P.left.stick.x : 0; if (Mathf.Abs(turn) < .15f) turn = 0; var flat = Quaternion.LookRotation(Vector3.ProjectOnPlane(rb.rotation * Vector3.forward, Vector3.up)); float up = Driving ? Mathf.Clamp(Gas - Brake + l.y, -1, 1) : -.35f; if (Ground && up <= 0) { tilt = Vector3.zero; turn = 0; }
        var want = flat * new Vector3(tilt.x * 15, 0, tilt.z * (tilt.z > 0 ? 27 : 14)) + Vector3.up * up * (up > 0 ? 8 : 6); var v = rb.linearVelocity; var flatV = Vector3.MoveTowards(new Vector3(v.x, 0, v.z), new Vector3(want.x, 0, want.z), 11 * dt); rb.linearVelocity = new Vector3(flatV.x, Mathf.MoveTowards(v.y, want.y, 10 * dt), flatV.z);
        Face(flat * Quaternion.Euler(tilt.z * 17, 0, -tilt.x * 20), new Vector3(0, (turn * 75 + tilt.x * Mathf.Max(0, tilt.z) * 35) * Mathf.Deg2Rad, 0), 5, dt);
    }
    /// <summary>Turns toward a slope while it keeps turning around at its own pace.</summary>
    void Face(Quaternion want, Vector3 yaw, float k, float dt) { (want * Quaternion.Inverse(rb.rotation)).ToAngleAxis(out float a, out var ax); if (a > 180) a -= 360; if (float.IsInfinity(ax.x)) { a = 0; ax = Vector3.up; } rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, ax * (a * Mathf.Deg2Rad * k) + yaw, 1 - Mathf.Exp(-10 * dt)); }
    float turnA; protected override void Show(float dt)
    {
        turnA += dt * spin * 1250; main.localRotation = Quaternion.Euler(0, turnA % 360, 0); var c = Mark("rotor") / def.full; main.localPosition = c + main.localRotation * (main0 - c); tail.localRotation = Quaternion.Euler(turnA * 1.7f % 360, 0, 0); c = Mark("tail") / def.full; tail.localPosition = c + tail.localRotation * (tail0 - c); var st = Part("Stick"); st.localRotation = Quaternion.Euler(tilt.z * 16, 0, -tilt.x * 16); c = Mark("stick") / def.full; st.localPosition = c + st.localRotation * (stick0 - c);
        if (spin > .05f) Sfx.Loop(Snd.Rotor, transform.TransformPoint(new Vector3(0, 2, 0)), .55f * spin, .55f + .5f * spin); if (spin > .7f && rb.position.y < 5 && Random.value < dt * 30) { var q = Random.insideUnitCircle.normalized * 2.4f; Fx.I.Puff(new Vector3(rb.position.x + q.x, .1f, rb.position.z + q.y), new Vector3(q.x, .3f, q.y) * 1.6f, new Color(.07f, .065f, .05f), .7f, .6f); }
    }
}
/// <summary>The jet: hold the right trigger to speed up down the runway, pull the stick back to take off. It flies where its nose points.</summary>
public class Jet : Vehicle
{
    public override string Help => "Hold the right trigger to speed up, and pull the stick back to take off. Push the stick sideways to roll and turn. Left trigger brakes."; readonly Held stick = new Held(); public float Speed { get; private set; } public bool Ground { get; private set; } Vector3 s; Vector3 stick0; readonly LineRenderer[] fire = new LineRenderer[2]; float burn; const float Lift = 19;
    protected override void Body()
    {
        rb.mass = 1400; rb.angularDamping = 2; rb.linearDamping = 0; Box(new Vector3(0, 1.45f, 0), new Vector3(1.2f, .8f, 8.6f)); Box(new Vector3(0, 1.32f, -1.2f), new Vector3(6.4f, .12f, 2f)); var slick = new PhysicsMaterial { dynamicFriction = 0, staticFriction = 0, frictionCombine = PhysicsMaterialCombine.Minimum }; foreach (var (x, z) in new[] { (0f, 3.05f), (1.06f, -.85f), (-1.06f, -.85f) }) { var c = gameObject.AddComponent<SphereCollider>(); c.center = new Vector3(x, .25f, z); c.radius = .25f; c.sharedMaterial = slick; } rb.centerOfMass = new Vector3(0, .9f, .3f); rb.inertiaTensor = new Vector3(4200, 4600, 1800); rb.inertiaTensorRotation = Quaternion.identity; rb.maxAngularVelocity = 4; stick0 = Part("Stick").localPosition;
        Button(Act.GetOut, new Vector3(.19f, 1.475f, 2.05f), Quaternion.Euler(-76, 0, 0), "GET OUT", null, .55f, "Yellow"); for (int k = 0; k < 2; k++) { var l = fire[k] = new GameObject("Afterburner").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.useWorldSpace = false; l.sharedMaterial = Resources.Load<Material>("Glow"); l.positionCount = 5; l.numCapVertices = 5; l.widthCurve = new AnimationCurve(new Keyframe(0, .8f), new Keyframe(.2f, 1), new Keyframe(1, .05f)); l.startColor = new Color(.9f, 1.3f, 2.6f); l.endColor = new Color(1.4f, .45f, .05f); l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
    }
    protected override void Left() { s = Vector3.zero; }
    protected override void Drive(float dt)
    {
        var q = stick.Read(this, Mark("stick") + Vector3.up * .30f, .22f, .15f); s = Vector3.Lerp(s, new Vector3(q.x, 0, q.z), 1 - Mathf.Exp(-9 * dt)); var fwd = rb.rotation * Vector3.forward; Ground = Physics.Raycast(rb.position + rb.rotation * Vector3.up * .8f, Vector3.down, 1.0f, 1, QueryTriggerInteraction.Ignore); float v = Vector3.Dot(rb.linearVelocity, fwd); burn = Mathf.MoveTowards(burn, Gas, dt * 2);
        if (!Driving && Ground) { Speed = v; rb.useGravity = true; rb.linearVelocity = Vector3.MoveTowards(rb.linearVelocity, new Vector3(0, rb.linearVelocity.y, 0), 9 * dt); return; }
        Speed = v; if (Ground || v < air - 6) air = v; float goal = air + (Gas * Mathf.Lerp(Ground ? 19 : 12, 3, Mathf.InverseLerp(15, 48, v)) - Brake * (Ground ? 14 : 11) - (Ground ? .6f : v > 27 && Gas < .1f ? 1.5f : 0)) * dt; if (!Ground) goal -= fwd.y * 4 * dt; goal = air = Mathf.Clamp(goal, Ground ? 0 : 9, 50); float lift = Mathf.Clamp01(goal / Lift); rb.useGravity = false;
        var away = rb.position - Outdoors.Middle; away.y = 0; float side = 0; if (away.magnitude > Outdoors.Edge * .72f && Vector3.Dot(fwd, away) > 0) side = Mathf.Sign(Vector3.SignedAngle(fwd, -away, Vector3.up)) * 55;   // near the hills it turns back by itself
        if (Ground && !(goal > Lift * .75f && s.z < -.15f))
        {
            var flat = Quaternion.LookRotation(Vector3.ProjectOnPlane(fwd, Vector3.up)); Rate((flat * Quaternion.Inverse(rb.rotation)), 6, Vector3.up * (s.x * Mathf.Clamp01(goal / 4) * 50 + side * Mathf.Clamp01(goal / 9)), dt); rb.linearVelocity = flat * Vector3.forward * goal + Vector3.up * Mathf.Min(rb.linearVelocity.y - 9.81f * dt, 0);
        }
        else
        {
            var e = rb.rotation; var right = e * Vector3.right; float bank = Mathf.Asin(Mathf.Clamp(right.y, -1, 1)) * Mathf.Rad2Deg; var w = right * (s.z * 62) + fwd * Mathf.Clamp((-s.x * 68 - bank) * 3, -130, 130); if ((e * Vector3.up).y < 0) w += fwd * 90; if (!stick.On) w += right * (fwd.y * 55); w += Vector3.up * (-right.y * 60 + side);   // leaning to a side turns it; let go and it flies level
            if (rb.position.y > 130) w += right * Mathf.Max(0, fwd.y) * 90; rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, w * Mathf.Deg2Rad, 1 - Mathf.Exp(-7 * dt)); var want = fwd * goal + Vector3.down * ((1 - lift) * 14); rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, want, 1 - Mathf.Exp(-4 * dt));
        }
    }
    void Rate(Quaternion d, float k, Vector3 yaw, float dt) { d.ToAngleAxis(out float a, out var ax); if (a > 180) a -= 360; if (float.IsInfinity(ax.x)) { a = 0; ax = Vector3.up; } rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, ax * (a * Mathf.Deg2Rad * k) + yaw * Mathf.Deg2Rad, 1 - Mathf.Exp(-10 * dt)); }
    protected override void Show(float dt)
    {
        for (int k = 0; k < 2; k++) { bool on = Driving; fire[k].enabled = on; if (!on) continue; var p = Mark(k == 0 ? "jetR" : "jetL"); float n = (.35f + 1.9f * burn) * Random.Range(.88f, 1.1f); for (int i = 0; i < 5; i++) fire[k].SetPosition(i, p + new Vector3(0, 0, .25f - n * i / 4)); fire[k].widthMultiplier = .22f + .12f * burn; }
        if (Driving) Sfx.Loop(Snd.Jet, transform.TransformPoint(new Vector3(0, 1.4f, -4)), .35f + .5f * burn, .7f + .5f * burn + Speed * .006f); var st = Part("Stick"); st.localRotation = Quaternion.Euler(s.z * 16, 0, -s.x * 16); var c = Mark("stick") / def.full; st.localPosition = c + st.localRotation * (stick0 - c); var g = Part("Gear"); if (g) { float h = rb.position.y; gear = Mathf.MoveTowards(gear, h > 6 ? 1 : 0, dt / 1.2f); g0 ??= g.localPosition; g.localPosition = g0.Value + Vector3.up * (gear * .85f / def.full); g.localScale = new Vector3(1, 1 - gear * .55f, 1); }
    }
    float gear, air; Vector3? g0;
}
