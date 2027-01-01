using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>Reloading, and the stabbing video.</summary>
public static partial class Bot
{
    static IEnumerator TakeAmmo(Hand f) { f.grip = 0; yield return Wait(.05f); int k = 1; yield return Reach(f, AmmoBelt.I.Slot(k) + P.transform.forward * .12f + Vector3.up * .10f, P.transform.rotation, .3f); yield return Reach(f, AmmoBelt.I.Slot(k) + P.transform.forward * .03f, P.transform.rotation, .2f); f.grip = 1; yield return Wait(.12f); }
    /// <summary>Takes a round of ammo to the gun, or a magazine from outside the opening all the way in.</summary>
    static IEnumerator Insert(Hand f, Reload r)
    {
        var a = f.held ? f.held.GetComponent<Ammo>() : null; if (!a) yield break; var rot = r.transform.rotation; var off = rot * a.grab.grip; if (r.feed != Reload.Feed.Mag) { yield return Reach(f, r.PortAt + rot * new Vector3(r.D.action == "Cylinder" ? -.10f : 0, .10f, -.10f) + off, rot, .35f); yield return Reach(f, r.PortAt + off, rot, .25f); yield break; }
        var way = rot * r.Way; yield return Reach(f, r.MagSeat + way * .22f + off, rot, .4f); yield return Reach(f, r.MagSeat + way * .09f + off, rot, .25f); yield return Reach(f, r.MagSeat - way * .01f + off, rot, .35f);
    }
    static IEnumerator PullBack(Hand f, Reload r) { f.grip = 0; var back = -r.transform.forward; yield return Reach(f, r.Anchor + Vector3.up * .10f + r.transform.right * .03f, P.transform.rotation, .3f); yield return Reach(f, r.Anchor + Vector3.up * .035f, P.transform.rotation, .2f); f.grip = 1; yield return Wait(.12f); yield return Reach(f, f.Palm + back * .09f, P.transform.rotation, .25f); yield return Wait(.1f); f.grip = 0; yield return Wait(.15f); }
    static IEnumerator Reloads()
    {
        foreach (var n in new[] { "Pistol", "AK", "Revolver", "Shotgun", "Double", "Sniper", "LMG", "PDW", "Broomhandle", "GrenadeLauncher", "Minigun", "Derringer", "RailGun" }) foreach (bool left in n == "Pistol" ? new[] { false, true } : new[] { false })
        {
            S.Despawn(); var h = left ? L : R; var f = h.other; f.grip = 0; yield return Arm(n); var g = S.last.gun; if (left) { R.grip = 0; yield return Wait(.1f); g.w.grab.Take(L); L.grip = 1; } var r = g.re; var fwd = P.transform.forward; var rt = P.transform.right * (left ? -1 : 1); yield return Reach(h, P.head.position + fwd * .36f + rt * .06f - Vector3.up * .22f, P.transform.rotation, .3f); yield return Wait(.2f); string who = n + (left ? " in the left hand" : "");
            void Shot(string s) { if (n is "Pistol" or "AK" or "Revolver" or "Double" && !left) Pic($"z_{n}_{s}", P.head.position + fwd * .75f - rt * .55f + Vector3.up * .05f, r.transform.position - Vector3.up * .05f, 50, 800, 800); }
            g.rounds = 0; yield return Wait(.3f); h.buttonA = true; yield return Wait(.05f); h.buttonA = false; yield return Wait(.15f); if (r.feed == Reload.Feed.Mag) Check(!r.In, who + ": A drops the mag"); if (r.feed == Reload.Feed.Quick) Check(r.Open, who + ": A opens it"); Shot("open"); if (!left && n == "Pistol") See("z_eyes");
            h.trigger = 1; yield return Wait(.1f); h.trigger = 0; yield return TakeAmmo(f); Check(f.held && f.held.GetComponent<Ammo>(), who + ": ammo from the belt"); Shot("belt"); int want = r.feed == Reload.Feed.Shell ? 2 : 1; for (int k = 0; k < want; k++) { if (k > 0) yield return TakeAmmo(f); yield return Insert(f, r); yield return Wait(.15f); }
            bool rack = r.Rack; Shot("in"); if (rack) { Check(g.rounds == 0, who + ": not ready before you pull it back"); yield return PullBack(f, r); } f.grip = 0; yield return Wait(1); Check(!r.Rack && r.Ready && g.rounds == (want == 2 ? 2 : g.w.def.rounds), $"{who}: loaded, {g.rounds} rounds{(rack ? ", pulled back by hand" : "")}"); int was = g.rounds; h.trigger = 1; yield return Wait(g.w.def.heavy ? 1.2f : .1f); h.trigger = 0; Check(g.rounds < was, who + ": shoots again"); h.grip = 0; yield return Wait(.2f);
        }
    }
    static IEnumerator StabFilm() { yield break; }
}
