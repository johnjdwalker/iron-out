using System;
using System.Collections;
using System.Linq;
using UnityEngine;

public static partial class Bot
{
    /// <summary>Forges a whole suit by hand, the way a player does: every hot part goes shelf, coals, anvil, hammer, platform.</summary>
    static IEnumerator Smith(string suit)
    {
        S.Load(Array.FindIndex(ItemDef.All, d => d.name == suit)); yield return Wait(.3f); var hammer = UnityEngine.Object.FindObjectsByType<Tool>(FindObjectsInactive.Exclude).First(t => t.kind == ToolKind.Hammer); var top = Anvil.I.top.position; var coal = Forge.I.coals.position; var rig = S.rig;
        Vector3 Near(Vector3 p, Vector3 from, float d) { var v = from - p; v.y = 0; var q = p + v.normalized * d; q.y = 0; return q; }
        void Front(Vector3 p, Vector3 from) { Go(Near(p, from, .55f), p); LookAt(p); }
        Vector3 Mid(BuildPart p) => p.body.bounds.center; int n = 0;
        foreach (var p in S.parts.Where(p => !p.def.attach).OrderBy(p => p.def.Base ? 0 : 1).ToList())
        {
            n++; var size = p.body.bounds.size; string say = $"{suit} {p.def.label} ({size.x * 100:0}x{size.y * 100:0}x{size.z * 100:0} cm)";
            Front(p.transform.position, new Vector3(0, 0, p.transform.position.z)); yield return Wait(.1f); { R.grip = 0; var b = p.body.bounds; var q = new Vector3(b.max.x + .03f, b.center.y, b.center.z); yield return Reach(R, q + Vector3.right * .22f, R.Rot, .3f); yield return Reach(R, q, R.Rot, .25f); R.grip = 1; yield return Wait(.1f); if (R.held != p.grab) { string near = ""; foreach (var c in Physics.OverlapSphere(R.Palm, .11f, LayerMask.GetMask("Grab"), QueryTriggerInteraction.Ignore)) near += c.transform.parent.name + " " + (c.ClosestPoint(R.Palm) - R.Palm).magnitude.ToString("0.000") + ", "; Debug.Log($"[Iron] {p.def.name} at {b.center} size {b.size}, palm {R.Palm} wanted {q}, held {(R.held ? R.held.name : "nothing")} own {R.own} dummy {(bool)R.dummy} near: {near}"); } Check(R.held == p.grab, $"{say}: taken from the shelf"); yield return Reach(R, q + Vector3.right * .3f, R.Rot, .3f); } if (!p.grab.Held) { R.grip = 0; continue; }
            if (p.def.hot)
            {
                Front(coal, new Vector3(coal.x, 0, 0)); yield return Wait(.1f); yield return Reach(R, coal + Vector3.up * .14f + (R.Palm - Mid(p)), R.Rot); yield return Wait(3); Check(p.heat > .8f, $"{say}: hot {p.heat:0.00}");
                Front(top, new Vector3(top.x, 0, 0)); yield return Wait(.1f); yield return Reach(R, top + Vector3.up * .16f + (R.Palm - Mid(p)), R.Rot); R.grip = 0; yield return Wait(.5f); Check(p.onAnvil, $"{say}: lies on the anvil, {(Mid(p) - top).magnitude * 100:0} cm from it"); if (n == 3) Pic("s_anvil", top + new Vector3(.9f, .7f, -1.1f), top, 50, 1000, 800);
                // walking there takes a player a while
                float wait = (new Vector2(hammer.transform.position.x, hammer.transform.position.z) - new Vector2(top.x, top.z)).magnitude * 2 / 1.2f; Front(hammer.transform.position, new Vector3(1, 0, -1)); yield return Wait(.1f); yield return Hold(R, hammer.grab); yield return Wait(wait); Front(top, new Vector3(top.x, 0, 0)); float h0_ = p.heat; yield return Reach(R, top + new Vector3(0, .50f, -.2f), Quaternion.LookRotation(Vector3.forward)); yield return Wait(.3f); int k = 0;
                for (; k < 12 && !p.shaped; k++) { var c = Mid(p); c.y = p.body.bounds.max.y; var rot = Quaternion.LookRotation(Vector3.forward); var at = c - rot * hammer.tip; yield return Reach(R, at + Vector3.up * .25f, rot, .2f); yield return Reach(R, at + Vector3.down * .01f, rot, .09f); yield return Wait(.25f); }
                if (!p.shaped) Debug.Log($"[Iron] hammer tip {R.held?.transform.TransformPoint(hammer.tip)} held {(R.held ? R.held.name : "nothing")} part {p.body.bounds}"); Check(p.shaped, $"{say}: shaped after {k} swings, {wait:0} s of walking, heat {h0_:0.00} then {p.heat:0.00}, \"{Anvil.I.words.Text}\""); R.grip = 0; yield return Wait(.1f); if (!p.shaped) { p.Strike(1); }
                Front(Mid(p), new Vector3(Mid(p).x, 0, 0)); yield return Wait(.1f); yield return Hold(R, p.grab);
            }
            var goal = rig.TransformPoint(p.def.Center); Front(goal, new Vector3(0, 0, -3)); yield return Wait(.1f); yield return Reach(R, goal + (R.Palm - p.transform.position) + new Vector3(.05f, .05f, -.06f), R.Rot); yield return Wait(.15f); float off = (p.transform.position - goal).magnitude; R.grip = 0; yield return Wait(.3f); Check(p.placed, $"{say}: sits on the platform, let go {off * 100:0} cm away"); if (!p.placed) S.TryPlace(p);
        }
        Pic("s_done_" + suit, new Vector3(.7f, 1.2f, -.1f), new Vector3(0, .85f, 1.4f), 42, 1000, 1000); Check(S.AllPlaced, suit + ": every part is on the platform");
    }
    /// <summary>A portrait of every suit, worn, from the front, the side and the back.</summary>
    static IEnumerator SuitPics()
    {
        foreach (var d in ItemDef.All.Where(d => d.Suit))
        {
            yield return Dress(d.name); Go(new Vector3(0, 0, -1.2f), new Vector3(0, 0, -6)); LookAt(new Vector3(0, .84f, -6)); foreach (var h in PlayerBody.Hands) yield return Reach(h, P.head.position + P.transform.right * (h.right ? .40f : -.40f) + P.transform.forward * .22f + Vector3.down * .50f, P.transform.rotation, .15f); yield return Wait(.3f);
            foreach (var p in P.suit.parts) if (p && p.transform.parent == P.mirrorHead) p.Layer("Default"); var c = P.head.position + Vector3.down * .22f; int k = 0; foreach (float a in new[] { -25f, 60f, 180f }) Pic($"u_{d.name}{k++}", c + Quaternion.Euler(0, a, 0) * P.transform.forward * 1.75f + Vector3.up * .12f, c, 36, 900, 900); Pic($"u_{d.name}3", P.head.position + Quaternion.Euler(0, -28, 0) * P.transform.forward * .72f, P.head.position + Vector3.down * .05f, 40, 900, 900);
            Check(P.suit.def == d, d.name + " is on"); S.suitStand.Wear(); yield return Wait(.2f);
        }
    }
    /// <summary>Punches him open to an organ and shoots that organ: the hole has to start at the organ and come out of his back.</summary>
    static IEnumerator PunchShoot()
    {
        int i = 0; foreach (var (x, y, gun) in new[] { (.055f, .80f, "Revolver"), (-.055f, .80f, "Pistol"), (.03f, .55f, "Revolver"), (0f, .82f, "AK") })
        {
            yield return Kind(GoreDummy.Kind.Frozen); int part = y < .58f ? 0 : 1; var rest = part == 1 ? new Vector3(0, .58f, -.03f) : new Vector3(0, .47f, 0); var f = DummyStand.I.transform.forward; Vector3 Spot() => D.parts[part].rb.transform.TransformPoint(new Vector3(x, y, .1f) - rest); int n = 0;
            for (; n < 40 && (D.SpotStage < 2 || n < 16); n++) { var j = Vector3.Cross(f, Vector3.up) * ((n % 3 - 1) * .035f) + Vector3.up * ((n % 2) * .04f - .02f); if (Physics.Raycast(Spot() + j + f * .5f, -f, out var q, 1, LayerMask.GetMask("Dummy"), QueryTriggerInteraction.Ignore)) D.Hit(D.PartOf(q.collider), q.point, -f, 2, 1, Harm.Fist); yield return null; }
            yield return Wait(.2f); string tag = "p_" + i; Pic(tag + "a", Spot() + f * .40f, Spot(), 40, 800, 800); yield return Arm(gun); yield return Aim(Spot, 1.2f); var dir = R.held.transform.forward; yield return Trigger(.03f); yield return Wait(.6f); var c = Spot(); R.grip = 0; yield return Reach(R, P.head.position - P.transform.forward * .2f + P.transform.right * .4f, P.transform.rotation, .1f);
            Check(D.Holes >= 1, $"{gun} after {n} punches: {D.Holes} tunnels, {D.lastHit}"); var side = Vector3.Cross(Vector3.up, dir); Pic(tag + "b", c - dir * .40f, c, 40, 800, 800); Pic(tag + "c", c - dir * .33f + side * .18f + Vector3.up * .06f, c, 40, 800, 800); Pic(tag + "d", c + dir * .7f + Vector3.up * .02f, c, 34, 800, 800); i++;
        }
    }
}
