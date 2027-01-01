using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Checks for the 0.4 update.</summary>
public static partial class Bot
{
    static float shake; static string shakiest;
    /// <summary>Watches him for a second while nobody moves. The number is how much the worst part changes speed from one step to the next, in m/s.</summary>
    static IEnumerator Still(string what, float limit = .03f, float seconds = 1)
    {
        var ps = D.parts; var v = ps.Select(p => p.rb.linearVelocity).ToArray(); var w = ps.Select(p => p.rb.angularVelocity).ToArray(); var sum = new float[ps.Length]; int n = (int)(seconds * 72);
        for (int k = 0; k < n; k++) { yield return null; for (int i = 0; i < ps.Length; i++) { if (ps[i].rb.isKinematic) continue; var a = ps[i].rb.linearVelocity; var b = ps[i].rb.angularVelocity; sum[i] += (a - v[i]).magnitude + (b - w[i]).magnitude * .1f; v[i] = a; w[i] = b; } }
        int m = Array.IndexOf(sum, sum.Max()); shake = sum[m] / n; shakiest = ps[m].name; Check(shake < limit, $"{what}: shakes {shake:0.000} ({shakiest})");
    }
    static IEnumerator TakePart(Hand h, int part)
    {
        var c = D.parts[part].rb.GetComponentsInChildren<Collider>().First(x => D.PartOf(x) == part && x.enabled).bounds.center; var f = DummyStand.I.transform.forward; if (D.Dead) f = Vector3.ProjectOnPlane(P.head.position - c, Vector3.up).normalized; var a = c + f * .6f; a.y = 0; Go(a, c); LookAt(c); yield return Wait(.15f); h.grip = 0; var rot = P.transform.rotation; yield return Reach(h, c + f * .3f, rot, .2f); c = D.parts[part].rb.GetComponentsInChildren<Collider>().First(x => D.PartOf(x) == part && x.enabled).bounds.center; yield return Reach(h, c + f * .03f, rot, .2f); h.grip = 1; yield return Wait(.1f);
    }
    static IEnumerator Shake()
    {
        yield return NewDummy(); yield return Wait(1); yield return Still("standing");
        foreach (int arm in new[] { 3, 4, 5, 6 }) { yield return NewDummy(); yield return Wait(.5f); D.Sever(arm, Vector3.right); yield return Wait(1.5f); yield return Still($"lost his {D.parts[arm].name}"); }
        foreach (int p in new[] { 5, 4, 3, 2, 1, 0 })
        {
            yield return NewDummy(); yield return Wait(.5f); yield return TakePart(R, p); int got = R.dummy ? Array.FindIndex(D.parts, x => x.held > 0) : -1; yield return Wait(.6f); yield return Still($"alive, holding his {D.parts[p].name} (got {got})");
            yield return Reach(R, R.Palm + Vector3.up * .08f + P.transform.right * .06f, R.Rot, .3f); yield return Wait(.6f); yield return Still($"alive, pulling his {D.parts[p].name}", .05f); R.grip = 0; yield return Wait(.1f);
        }
        foreach (int p in new[] { 5, 4, 2, 1 })
        {
            yield return NewDummy(); yield return Wait(.3f); D.Die(); yield return Wait(2); yield return TakePart(R, p); yield return Reach(R, R.Palm + Vector3.up * .3f, R.Rot, .6f); yield return Wait(1.2f); yield return Still($"limp, lifted by his {D.parts[p].name} ({(R.dummy ? "held" : "slipped")})", .05f); R.grip = 0; yield return Wait(.1f);
        }
        foreach (int p in new[] { 3, 5 }) { yield return NewDummy(); yield return Wait(.3f); yield return TakePart(R, 4); D.Sever(p == 3 ? 3 : 5, Vector3.zero); yield return Wait(1.2f); yield return Still($"holding his arm after {D.parts[p].name} came off"); R.grip = 0; yield return Wait(.1f); }
    }
}
