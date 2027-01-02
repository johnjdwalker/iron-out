using System;
using UnityEngine;

/// <summary>Anything a hand can pick up. It is pulled along by the hand, so heavy things lag and everything still bumps into the world.</summary>
public class Grab : MonoBehaviour
{
    public Rigidbody rb; public bool handle; public Vector3 grip; public Quaternion gripRot = Quaternion.identity; public Transform support; public bool longHandle;
    [NonSerialized] public Hand main, second, lastHand; public Func<Hand, Quaternion> turn; public Func<Vector3, Quaternion, Vector3> guide; public Action onGrab, onRelease; public Func<Hand, bool> allow; public bool locked, sticky;
    Vector3 offP, secondP; Quaternion offR; Vector3 kickP, kickPV, kickR, kickRV; [NonSerialized] public Vector3 throwVel; int layer;
    float stuck; public bool Held => main;
    void Awake() { if (!rb) rb = GetComponent<Rigidbody>(); rb.maxAngularVelocity = 40; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; }

    public void Take(Hand h)
    {
        if (main && main != h && (support || longHandle)) { second = h; h.held = this; secondP = transform.InverseTransformPoint(h.Palm); h.Buzz(.3f, .03f); return; }
        if (main) Drop(main); main = lastHand = h; h.held = this; rb.isKinematic = false; transform.SetParent(null, true);
        if (handle) { if (turn != null) gripRot = turn(h); offR = gripRot; offP = -(gripRot * grip); if (longHandle) { float y = Mathf.Clamp(transform.InverseTransformPoint(h.Palm).y, grip.y - .12f, grip.y + .12f); offP = -(gripRot * new Vector3(grip.x, y, grip.z)); } }
        else { offR = Quaternion.Inverse(h.Rot) * transform.rotation; offP = Quaternion.Inverse(h.Rot) * (transform.position - h.Palm); }
        h.Buzz(.4f, .04f); onGrab?.Invoke();
    }
    public void Drop(Hand h)
    {
        h.held = null; if (h == second) { second = null; return; }
        if (second) { var o = second; second = null; main = null; if (longHandle) { Take(o); return; } o.held = null; }
        main = null; if (!rb.isKinematic) { rb.linearVelocity = throwVel = h.Velocity * 1.15f; rb.angularVelocity = h.Spin; } onRelease?.Invoke();
    }
    public void LetGo() { if (main) { if (second) Drop(second); Drop(main); } }
    /// <summary>Recoil: pushes back and tips up, then settles. Two hands hold it steadier.</summary>
    public void Kick(float back, float up) { float k = second ? .45f : 1; kickPV += Vector3.back * back * k; kickRV += new Vector3(-up * k, UnityEngine.Random.Range(-.35f, .35f) * up * k, 0); }

    /// <summary>In a vehicle things you hold stay exactly in your hand, however fast you go, and do not bump into the car.</summary>
    public void Ride(bool on) { riding = on; rb.detectCollisions = !on; rb.interpolation = on ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate; if (!on && !rb.isKinematic) rb.linearVelocity = Vector3.zero; } bool riding;
    void LateUpdate()
    {
        bool want = Vehicle.Mine && main; if (want != riding) Ride(want); if (!riding || rb.isKinematic) return; Goal(out var pos, out var rot); transform.SetPositionAndRotation(pos, rot); rb.position = pos; rb.rotation = rot; rb.linearVelocity = Vehicle.Mine.rb.GetPointVelocity(pos); rb.angularVelocity = Vector3.zero;
    }
    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime; kickPV += (-kickP * 420 - kickPV * 26) * dt; kickP += kickPV * dt; kickRV += (-kickR * 260 - kickRV * 21) * dt; kickR += kickRV * dt;
        if (!main || rb.isKinematic || riding) return; Goal(out var pos, out var aim);
        float slow = Mathf.Lerp(1, second ? .6f : .32f, Mathf.InverseLerp(1, 9, rb.mass)); // weight
        var v = (pos - rb.position) / dt * slow; rb.linearVelocity = Vector3.ClampMagnitude(v, 30); (aim * Quaternion.Inverse(rb.rotation)).ToAngleAxis(out float ang, out var ax); if (ang > 180) ang -= 360; if (!float.IsInfinity(ax.x)) rb.angularVelocity = ax * (ang * Mathf.Deg2Rad / dt * slow);
        float gap = (pos - rb.position).magnitude; stuck = gap > .12f ? stuck + dt : 0; if (stuck > .3f) { stuck = 0; rb.position = pos; rb.rotation = aim; rb.linearVelocity = rb.angularVelocity = Vector3.zero; } else if (gap > 1.2f) LetGo();   // caught behind something: bring it back to the hand
    }
    /// <summary>Where the thing should be right now: in the hand, turned with it, with the recoil on top.</summary>
    void Goal(out Vector3 pos, out Quaternion aim)
    {
        var rot = main.Rot * offR; pos = main.Palm + main.Rot * offP;
        if (second)
        {
            var a = handle ? transform.InverseTransformPoint(main.Palm) : secondP; var local = (support ? support.localPosition : secondP) - (handle ? grip : a); if (longHandle) local = Vector3.up * Mathf.Sign(secondP.y - a.y); var world = second.Palm - main.Palm;
            if (local.sqrMagnitude > .0001f && world.sqrMagnitude > .0009f) { rot = Quaternion.FromToRotation(rot * local, world) * rot; pos = main.Palm + rot * Quaternion.Inverse(offR) * offP; }
        }
        aim = rot * Quaternion.Euler(kickR); pos += rot * kickP; if (handle) { var g = rot * grip; pos += g - aim * grip; }
        if (guide != null) pos = guide(pos, aim);
    }
    void OnDestroy() { if (second) second.held = null; if (main) main.held = null; }
}
