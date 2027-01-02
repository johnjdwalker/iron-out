using System.Collections.Generic;
using UnityEngine;

/// <summary>The world outside the workshop. It only draws what you can see: from inside that is what shows through the door.</summary>
public class Outdoors : MonoBehaviour
{
    public static Outdoors I; public static readonly Vector3 Middle = new Vector3(70, 0, 4); public const float Edge = 265, In = 38, Out = 46; public Transform[] pads; public Transform outside, inside, sky; readonly List<Renderer> far = new List<Renderer>(), near = new List<Renderer>(); bool showFar = true, showNear = true; static readonly Plane[] planes = new Plane[6]; public bool ShowsOut => showFar; public bool ShowsIn => showNear;
    public static bool Within(Vector3 p) => Mathf.Abs(p.x) < 6.4f && p.z > -13.4f && p.z < 7.4f && p.y < 3.4f;
    void Awake() { I = this; } void Start() { foreach (var r in outside.GetComponentsInChildren<Renderer>()) far.Add(r); foreach (var r in inside.GetComponentsInChildren<Renderer>()) near.Add(r); }
    public Transform Pad(string n) { foreach (var p in pads) if (p.name == n) return p; return pads[0]; }
    void LateUpdate()
    {
        var c = PlayerBody.I ? PlayerBody.I.head.GetComponent<Camera>() : null; if (!c) return; var p = c.transform.position; sky.position = new Vector3(p.x, 0, p.z); bool home = Within(p); GeometryUtility.CalculateFrustumPlanes(c, planes); bool door = GeometryUtility.TestPlanesAABB(planes, new Bounds(new Vector3(6.3f, 1.3f, 4), new Vector3(1.2f, 2.9f, 2.6f)));
        bool o = Always || !home || door, i = Always || home || door && p.x > 6 && (p - new Vector3(6.3f, 1.3f, 4)).magnitude < 26; if (o != showFar) { showFar = o; foreach (var r in far) if (r) r.forceRenderingOff = !o; } if (i != showNear) { showNear = i; foreach (var r in near) if (r) r.forceRenderingOff = !i; }
    }
    /// <summary>For the videos and pictures: show everything.</summary>
    public static bool Always;
}
