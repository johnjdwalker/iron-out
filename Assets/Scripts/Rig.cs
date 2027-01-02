using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

/// <summary>Fits a real person into the gorilla. It starts you in the right place, and gives you gorilla arms: reaching down goes further, so you can touch the ground standing or sitting.</summary>
[DefaultExecutionOrder(-100)]
public class Rig : MonoBehaviour
{
    public Transform head; public Transform[] controllers; public Hand[] hands; public GorillaLocomotion.Player mover;
    public const float EyeHeight = .84f; Vector3 start, lastHead; bool placed, floor; static readonly List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();
    void Awake() => start = transform.position;
    void Update()
    {
        if (hands[0].bot) return;
        if (!floor) { SubsystemManager.GetSubsystems(inputs); foreach (var s in inputs) if (s.running) floor = s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor) || floor; }
        var hmd = InputSystem.GetDevice<XRHMD>(); bool live = hmd != null && hmd.isTracked.isPressed; var p = head.localPosition;
        if (Vehicle.Mine) { if (live && (p - lastHead).magnitude > .35f) Vehicle.Mine.Sit(); lastHead = head.localPosition; for (int k = 0; k < 2; k++) { hands[k].tracked.SetPositionAndRotation(controllers[k].position, controllers[k].rotation); hands[k].transform.position = controllers[k].position; } return; }   // sitting down your hands are exactly where they are
        if (live && !placed) { placed = true; Place(); }
        else if (live && (p - lastHead).magnitude > .35f) Shift(transform.TransformPoint(lastHead));   // the headset was recentered: you stay where you were
        lastHead = head.localPosition; Reach();
    }
    /// <summary>Puts you at the start, facing the bench.</summary>
    public void Place() { transform.rotation = Quaternion.Euler(0, -head.localEulerAngles.y, 0); Shift(new Vector3(start.x, EyeHeight + .03f, start.z)); }
    void Shift(Vector3 eyes) { transform.position += eyes - head.position; var rb = GetComponent<Rigidbody>(); rb.position = transform.position; rb.rotation = transform.rotation; rb.linearVelocity = Vector3.zero; lastHead = head.localPosition; Reach(); foreach (var h in hands) h.transform.position = h.tracked.position; mover.InitializeValues(); }
    void Reach() { for (int k = 0; k < 2; k++) { var c = controllers[k]; var p = c.position; p.y = head.position.y - Down(head.position.y - p.y); hands[k].tracked.SetPositionAndRotation(p, c.rotation); } }
    /// <summary>Near your chest the hands are exactly where yours are. Lower down they go twice as far until they reach the ground, and from there they push exactly as far as you do.</summary>
    public static float Down(float d) => d < .30f ? d : d < .56f ? .30f + (d - .30f) * 2 : .82f + (d - .56f);
}
