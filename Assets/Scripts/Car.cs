using System.Collections.Generic;
using UnityEngine;

/// <summary>The supercar. You turn the wheel with your hands, the right trigger drives, the left one stops, and it drifts when you turn hard.</summary>
public class Car : Vehicle
{
    public override string Help => "Turn the wheel with your hands. Right trigger drives, left trigger stops and then backs up. The red button on your left opens the window.";
    class Wheel { public Transform t; public Vector3 at; public bool front, left; public float squash, spin, slip; public bool down; public Vector3 touch; public TrailRenderer mark; public Quaternion turn = Quaternion.identity; public Vector3 rest; }
    readonly List<Wheel> wheels = new List<Wheel>(); const float R = .345f, Rest = .16f, Mass = 1100; public float Angle { get; private set; } public float Steer { get; private set; } public float Speed => Vector3.Dot(rb.linearVelocity, transform.forward); public float Slide { get; private set; } public bool Drifting { get; private set; } Transform rim; Vector3 hub, axis; float open, wantOpen, smoke, flipped; public int Marks { get; private set; }
    readonly Dictionary<Hand, float> grips = new Dictionary<Hand, float>(); public int Gripped => grips.Count; public override bool WindowOpen => open > .95f;
    protected override void Body()
    {
        rb.mass = Mass; rb.linearDamping = .02f; rb.angularDamping = .25f; Box(new Vector3(0, .50f, 0), new Vector3(1.86f, .52f, 4.4f)); Box(new Vector3(0, .96f, -.35f), new Vector3(1.1f, .38f, 1.5f)); rb.centerOfMass = new Vector3(0, .22f, -.05f); rb.inertiaTensor = new Vector3(1500, 1750, 420); rb.inertiaTensorRotation = Quaternion.identity; rb.maxAngularVelocity = 5;
        foreach (var n in new[] { "WheelFL", "WheelFR", "WheelBL", "WheelBR" }) { var t = Part(n); var w = new Wheel { t = t, front = n[5] == 'F', left = n[6] == 'L', rest = t.localPosition, at = transform.InverseTransformPoint(t.position) }; w.at.y = R; wheels.Add(w); var g = new GameObject("Tire mark"); g.transform.SetParent(transform, false); g.transform.rotation = Quaternion.Euler(90, 0, 0); var m = w.mark = g.AddComponent<TrailRenderer>(); m.alignment = LineAlignment.TransformZ; m.time = 14; m.minVertexDistance = .25f; m.widthMultiplier = .24f; m.sharedMaterial = Resources.Load<Material>("TireMark"); m.emitting = false; m.startColor = m.endColor = new Color(.012f, .012f, .014f, .8f); m.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        rim = Part("SteeringWheel"); hub = Mark("wheel"); axis = Mark("wheelAxis").normalized; Button(Act.Window, Mark("windowButton"), Quaternion.Euler(0, 0, -90) * Quaternion.Euler(0, -90, 0), "WINDOW"); Button(Act.GetOut, new Vector3(0, .475f, .06f), Quaternion.Euler(-12, 0, 0), "GET OUT", null, .7f, "Yellow");
    }
    public override void Window() { wantOpen = wantOpen > .5f ? 0 : 1; }
    protected override bool Busy(Hand h) => grips.ContainsKey(h);
    /// <summary>Where a hand is around the steering wheel, in degrees.</summary>
    float Around(Hand h, out float off) { var d = Local(h) - hub; float along = Vector3.Dot(d, axis); var flat = d - axis * along; var up = Vector3.ProjectOnPlane(Vector3.up, axis).normalized; off = new Vector2(along, flat.magnitude - .175f).magnitude; return Vector3.SignedAngle(up, flat, axis); }
    void Turn(float dt)
    {
        foreach (var h in PlayerBody.Hands)
        {
            if (!Driving || !Empty(h)) { grips.Remove(h); continue; } float a = Around(h, out float off); if (!grips.ContainsKey(h)) { if (off < .11f) { grips[h] = a; h.Buzz(.5f, .05f); } } else if (off > .30f) grips.Remove(h);
        }
        if (grips.Count > 0) { float sum = 0; foreach (var h in PlayerBody.Hands) if (grips.TryGetValue(h, out float was)) { float a = Around(h, out _); sum += Mathf.DeltaAngle(was, a); grips[h] = a; } Angle = Mathf.Clamp(Angle - sum / grips.Count, -220, 220); }
        else Angle = Mathf.MoveTowards(Angle, 0, dt * (30 + Mathf.Abs(Speed) * 14));   // let go and it runs back by itself
        Steer = Mathf.Clamp(Angle / 130, -1, 1) * Mathf.Lerp(34, 17, Mathf.InverseLerp(6, 30, Mathf.Abs(Speed)));
    }
    protected override void Drive(float dt)
    {
        Turn(dt); float gas = Gas, stop = Brake, v = Speed; bool back = stop > .1f && v < 1f && gas < .1f; float hard = Mathf.InverseLerp(13, 24, Mathf.Abs(Steer)) * Mathf.InverseLerp(7, 13, Mathf.Abs(v)); Slide = 0; int down = 0; bool parked = !Driving;
        foreach (var w in wheels)
        {
            var top = transform.TransformPoint(w.at + Vector3.up * .30f); var up = transform.up; w.down = false; float len = .30f + Rest + R; RaycastHit hit = default; if (!Physics.Raycast(top, -up, out hit, len, 1, QueryTriggerInteraction.Ignore) || hit.rigidbody == rb) { w.squash = Mathf.MoveTowards(w.squash, 0, dt); w.slip = 0; continue; }
            float was = w.squash; w.squash = len - hit.distance; w.down = true; down++; w.touch = hit.point; float load = Mathf.Clamp(Mass / 4 * 9.81f * (w.squash / Rest) * 1.0f + (w.squash - was) / dt * 2600, 0, 16000); rb.AddForceAtPosition(up * load, top);
            var fwd = Vector3.ProjectOnPlane((w.front ? Quaternion.AngleAxis(Steer, up) : Quaternion.identity) * transform.forward, hit.normal).normalized; var side = Vector3.Cross(hit.normal, fwd); var pv = rb.GetPointVelocity(hit.point); float across = Vector3.Dot(pv, side), along = Vector3.Dot(pv, fwd);
            float mu = w.front ? 1.25f : Mathf.Lerp(1.30f, .70f + .1f * (1 - gas), hard * Mathf.Clamp01(gas + .35f)); if (!w.front && Drifting) mu = Mathf.Min(mu, .86f); float most = load * mu, grip = Mathf.Clamp(-across * Mass / 4 / dt * .55f, -most, most); w.slip = Mathf.Abs(across); if (!w.front) Slide = Mathf.Max(Slide, w.slip);
            float push = 0; if (!w.front) { if (gas > .05f && v < 31) push = gas * Mass * 9.2f / 2 * Mathf.Lerp(1, .35f, Mathf.InverseLerp(14, 31, v)); if (back && v > -6) push = -stop * Mass * 5 / 2; } if (stop > .05f && !back && Mathf.Abs(along) > .05f) push -= Mathf.Sign(along) * stop * Mass * 13 / 4; if (parked || gas < .05f && !back) push -= Mathf.Clamp(along * Mass / 4 / dt * .3f, -Mass * (parked ? 7 : .7f) / 4, Mass * (parked ? 7 : .7f) / 4);
            push = Mathf.Clamp(push, -most, most); rb.AddForceAtPosition(side * grip + fwd * push, hit.point + up * (w.front ? .16f : .12f)); w.spin += (along + (!w.front ? gas * hard * 9 : 0)) / R * Mathf.Rad2Deg * dt;
        }
        Drifting = down > 2 && Slide > (Drifting ? 1.2f : 2.1f) && Mathf.Abs(v) > 4; if (down > 1) { rb.AddForce(-transform.up * v * v * 1.1f); if (Drifting) rb.AddTorque(transform.up * (Steer * Mathf.Deg2Rad * 1.5f - transform.InverseTransformDirection(rb.angularVelocity).y * .55f) * 1500); }   // you can hold a slide by steering into it
        flipped = Vector3.Dot(transform.up, Vector3.up) < .35f && rb.linearVelocity.magnitude < 1.5f ? flipped + dt : 0; if (flipped > 1.6f) { flipped = 0; var f = Vector3.ProjectOnPlane(transform.forward, Vector3.up); rb.position += Vector3.up * .8f; rb.rotation = Quaternion.LookRotation(f.sqrMagnitude < .01f ? Vector3.forward : f); rb.angularVelocity = Vector3.zero; }
    }
    protected override void Show(float dt)
    {
        foreach (var w in wheels)
        {
            float drop = w.squash - Rest; w.t.localPosition = w.rest + Vector3.up * (Mathf.Clamp(drop, -Rest, .10f) / def.full); w.t.localRotation = Quaternion.Euler(0, w.front ? Steer : 0, 0) * Quaternion.Euler(w.spin % 360, 0, 0); bool mark = w.down && (w.slip > 2.1f || !w.front && Drifting || Brake > .8f && Mathf.Abs(Speed) > 9); w.mark.transform.position = w.touch + Vector3.up * .025f; w.mark.transform.rotation = Quaternion.Euler(90, 0, 0); if (mark && !w.mark.emitting) Marks++; w.mark.emitting = mark;
            if (mark && !w.front && (smoke -= dt) <= 0) { smoke = .022f; Fx.I.Smoke(w.touch + Vector3.up * .12f, rb.linearVelocity * .25f + Vector3.up * .5f + Random.insideUnitSphere * .5f, Random.Range(.7f, 1.3f), Random.Range(.9f, 1.5f)); }
        }
        var c = hub / def.full; rim.localPosition = Quaternion.AngleAxis(-Angle, axis) * (Rim0 - c) + c; rim.localRotation = Quaternion.AngleAxis(-Angle, axis);
        open = Mathf.MoveTowards(open, wantOpen, dt / .9f); var win = Part("WindowL"); if (open > 0 && open < 1) Sfx.Loop(Snd.Motor, transform.TransformPoint(Mark("door")), .35f); if (win) { if (win0 == null) win0 = win.localPosition; win.localPosition = win0.Value + new Vector3(.03f, -.34f, 0) * (open / def.full); foreach (var r in win.GetComponentsInChildren<Renderer>()) r.enabled = open < .97f; }
        if (Driving) { float v = Mathf.Abs(Speed), gear = Mathf.Repeat(v, 9) / 9; Sfx.Loop(Snd.Engine, transform.TransformPoint(new Vector3(0, .6f, -1.1f)), .30f + .35f * Gas, .75f + gear * .75f + v * .018f + Gas * .25f); } if (Drifting || Brake > .8f && Mathf.Abs(Speed) > 9) Sfx.Loop(Snd.Skid, transform.position, Mathf.Clamp01(Slide / 7 + .15f) * .6f, .85f + Mathf.Abs(Speed) * .01f);
    }
    Vector3? rim0, win0; Vector3 Rim0 { get { rim0 ??= rim.localPosition; return rim0.Value; } }
    /// <summary>For testing: turns the wheel without hands.</summary>
    public void Force(float a) { Angle = a; }
}
