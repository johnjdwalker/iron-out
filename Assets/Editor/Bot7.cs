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
        foreach (var n in new[] { "Pistol", "AK", "Shotgun", "Double", "Sniper", "LMG", "PDW", "Broomhandle", "GrenadeLauncher", "Minigun", "Derringer", "RailGun" }) foreach (bool left in n == "Pistol" ? new[] { false, true } : new[] { false })
        {
            S.Despawn(); var h = left ? L : R; var f = h.other; f.grip = 0; yield return Arm(n); var g = S.last.gun; if (left) { R.grip = 0; yield return Wait(.1f); g.w.grab.Take(L); L.grip = 1; } var r = g.re; var fwd = P.transform.forward; var rt = P.transform.right * (left ? -1 : 1); yield return Reach(h, P.head.position + fwd * .36f + rt * .06f - Vector3.up * .22f, P.transform.rotation, .3f); yield return Wait(.2f); string who = n + (left ? " in the left hand" : "");
            void Shot(string s) { if (n is "Pistol" or "AK" or "Revolver" or "Double" && !left) Pic($"z_{n}_{s}", P.head.position + fwd * .75f - rt * .55f + Vector3.up * .05f, r.transform.position - Vector3.up * .05f, 50, 800, 800); }
            g.rounds = 0; yield return Wait(.3f); h.buttonA = true; yield return Wait(.05f); h.buttonA = false; yield return Wait(.15f); if (r.feed == Reload.Feed.Mag) Check(!r.In, who + ": A drops the mag"); if (r.feed is Reload.Feed.Quick or Reload.Feed.Break) Check(r.Open, who + ": A opens it"); Shot("open"); if (!left && n == "Pistol") See("z_eyes");
            h.trigger = 1; yield return Wait(.1f); h.trigger = 0; yield return TakeAmmo(f); Check(f.held && f.held.GetComponent<Ammo>(), who + ": ammo from the belt"); Shot("belt"); int want = r.feed is Reload.Feed.Shell or Reload.Feed.Break ? 2 : 1; for (int k = 0; k < want; k++) { if (k > 0) yield return TakeAmmo(f); yield return Insert(f, r); yield return Wait(.15f); }
            bool rack = r.Rack; Shot("in"); if (rack) { Check(g.rounds == 0, who + ": not ready before you pull it back"); yield return PullBack(f, r); } f.grip = 0; if (r.feed == Reload.Feed.Break) { Check(r.Open && g.rounds == 2, who + ": two shells, one by one"); h.buttonA = true; yield return Wait(.05f); h.buttonA = false; } yield return Wait(1); Check(!r.Rack && r.Ready && g.rounds == (want == 2 ? 2 : g.w.def.rounds), $"{who}: loaded, {g.rounds} rounds{(rack ? ", pulled back by hand" : "")}"); int was = g.rounds; h.trigger = 1; yield return Wait(g.w.def.heavy ? 1.2f : .1f); h.trigger = 0; Check(g.rounds < was, who + ": shoots again"); h.grip = 0; yield return Wait(.2f);
        }
    }
    /// <summary>The videos: stabbing with a knife, a katana and a spear, and then reloading the pistol.</summary>
    static IEnumerator StabFilm()
    {
        foreach (var old in System.IO.Directory.GetFiles("Shots", "film_*.png")) System.IO.File.Delete(old); filmed = 0;
        foreach (var n in new[] { "Knife", "Katana", "Spear" })
        {
            S.Despawn(); yield return NewDummy(); yield return Arm(n); var w = S.last; w.sharp = 1; var f = DummyStand.I.transform.forward; var t = D.parts[1].rb.position + Vector3.up * .05f; float reach = (w.Tip - w.transform.TransformPoint(w.def.Grip)).magnitude; var a = t + f * (reach + .75f); a.y = 0; Go(a, t); LookAt(t); yield return Wait(.3f);
            var rot = Quaternion.identity; for (int k = 0; k < 2; k++) { rot = Quaternion.FromToRotation((w.Tip - w.Butt).normalized, -f) * R.tracked.rotation; yield return Reach(R, t + f * (reach + .30f), rot, .3f); yield return Wait(.15f); }
            yield return NewDummy(); var rt = P.transform.right; var off = w.Tip - R.Palm; Vector3 At(float d, float up = 0, float x = 0) => t + f * d + Vector3.up * up + rt * x - off; yield return Reach(R, At(.25f), rot, .2f); off = w.Tip - R.Palm;
            float wide = n == "Spear" ? 1.5f : n == "Katana" ? 1.45f : .85f; var eye = t + f * (n == "Spear" ? .35f : .5f) + rt * wide + Vector3.up * .22f; var look = t + f * (n == "Spear" ? .15f : n == "Katana" ? .36f : .14f); filming = () => (eye, look); yield return Wait(.35f); float hp = D.hp;
            if (n == "Spear") { yield return Reach(R, At(-.05f), rot, .3f); yield return Wait(.3f); yield return Reach(R, At(-.38f), rot, .5f); yield return Wait(.5f); var back = t - f * 1.0f + rt * .75f + Vector3.up * .2f; filming = () => (back, t - f * .1f); yield return Wait(1.1f); filming = () => (eye, look); Check(w.FarSide, "film: the spear comes out of his back"); yield return Reach(R, At(.3f), rot, .6f); yield return Wait(.9f); }
            else foreach (var (up, x) in n == "Knife" ? new[] { (0f, 0f), (-.13f, .03f), (.07f, -.05f) } : new[] { (0f, 0f) }) { yield return Reach(R, At(.25f, up, x), rot, .25f); yield return Reach(R, At(-.06f, up, x), rot, .2f); Check(w.Inside, $"film: {n} goes in"); yield return Wait(n == "Katana" ? .6f : .4f); yield return Reach(R, At(.3f, up, x), rot, .35f); yield return Wait(.35f); }
            if (n == "Knife") { var c = t + f * .55f + rt * .28f + Vector3.up * .05f; filming = () => (c, t - Vector3.up * .09f); yield return Wait(1.3f); } filming = null; Debug.Log($"[Iron] film: {n} {hp:0} to {D.hp:0} hp"); R.grip = 0; yield return Wait(.1f);
        }
        Debug.Log($"[Iron] filmed {filmed} frames of stabbing");
        S.Despawn(); yield return NewDummy(); yield return Arm("Pistol"); { var g = S.last.gun; var r = g.re; var f = P.transform.forward; var rt = P.transform.right; Go(new Vector3(0, 0, .9f), new Vector3(0, 0, -3)); yield return Wait(.3f); f = P.transform.forward; rt = P.transform.right; yield return Reach(R, P.head.position + f * .40f + rt * .03f - Vector3.up * .20f, P.transform.rotation, .3f); yield return Reach(L, P.head.position + f * .15f - rt * .32f - Vector3.up * .45f, P.transform.rotation, .2f); var c = P.head.position + f * .95f - rt * .50f - Vector3.up * .05f; var at = P.head.position + f * .22f - rt * .02f - Vector3.up * .33f; filming = () => (c, at); yield return Wait(.3f);
            g.rounds = 2; for (int k = 0; k < 2; k++) { R.trigger = 1; yield return Wait(.08f); R.trigger = 0; yield return Wait(.3f); } yield return Wait(.3f); R.buttonA = true; yield return Wait(.05f); R.buttonA = false; yield return Wait(.5f); yield return TakeAmmo(L); yield return Wait(.15f); yield return Insert(L, r); yield return Wait(.25f); yield return PullBack(L, r); yield return Reach(L, P.head.position + f * .15f - rt * .32f - Vector3.up * .45f, P.transform.rotation, .3f); Check(r.Ready && g.rounds == 17, "film: loaded again"); for (int k = 0; k < 3; k++) { R.trigger = 1; yield return Wait(.08f); R.trigger = 0; yield return Wait(.22f); } yield return Wait(.5f); filming = null; R.grip = 0; }
        Debug.Log($"[Iron] filmed {filmed} frames in all");
    }
}
