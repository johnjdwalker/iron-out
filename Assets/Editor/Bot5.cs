using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Checks for everything new in 0.4.</summary>
public static partial class Bot
{
    static void Press(Act a) => UnityEngine.Object.FindObjectsByType<PushButton>(FindObjectsInactive.Include).First(b => b.act == a).Press();
    static IEnumerator Kind(GoreDummy.Kind k) { DummyStand.I.Respawn(k); yield return Wait(.5f); }
    static IEnumerator Dress(string n) { S.Load(ItemDef.Find(n)); S.AutoBuild(); yield return Wait(.1f); S.suitStand.Wear(); Check(P.suit && P.suit.def.name == n, n + " is on"); yield return Wait(.1f); }
    /// <summary>Names on the shelves that sit on top of each other.</summary>
    static int Overlaps(out int count)
    {
        var s = UnityEngine.Object.FindObjectsByType<Sign>(FindObjectsInactive.Exclude).Where(x => x.transform.position.x < -3 && x.Text != "").ToArray(); count = s.Length; int n = 0; for (int i = 0; i < s.Length; i++) for (int j = i + 1; j < s.Length; j++) { var a = s[i].GetComponent<Renderer>().bounds; var b = s[j].GetComponent<Renderer>().bounds; a.Expand(-.004f); if (a.Intersects(b)) { n++; if (n < 3) Debug.Log($"[Iron] overlap '{s[i].Text}' and '{s[j].Text}' at {a.center}"); } } return n;
    }
    static IEnumerator Names()
    {
        int worst = 0; string who = ""; for (int k = 0; k < ItemDef.All.Length; k++) { S.Load(k); yield return Wait(.03f); int o = Overlaps(out int c); if (o > worst) { worst = o; who = S.Def.name; } if (c < S.parts.Count) Check(false, $"{S.Def.name}: {c} names for {S.parts.Count} parts"); } Check(worst == 0, $"no names overlap on the shelves for {ItemDef.All.Length} builds (worst {worst} {who})");
        foreach (var n in new[] { "Shield", "Suit", "Rifle", "NightClaw", "Knife", "Shield" }) { S.Load(ItemDef.Find(n)); yield return Wait(.05f); S.AutoBuild(); yield return Wait(.05f); int o = Overlaps(out int c); Check(o == 0, $"{n} built: {c} names left, {o} on top of each other"); }
        S.Load(ItemDef.Find("Shield")); yield return Wait(.1f); Pic("x_names", new Vector3(-1.6f, 1.2f, .36f), new Vector3(-4, .85f, .36f), 70);
        S.AutoBuild(); yield return Wait(.1f); Press(Act.Despawn); yield return Wait(.15f); foreach (var x in UnityEngine.Object.FindObjectsByType<Sign>(FindObjectsInactive.Exclude)) if (x.transform.position.x < -3 && x.Text != "") Debug.Log($"[Iron] sign still there: '{x.Text}' at {x.transform.position} under {x.transform.parent?.name}"); int left = S.Labels.Count(); Check(left == 0 && S.Empty && !Weapon.All.Any(w => w && !w.def.Suit), $"DESPAWN clears it all: {left} names, {Weapon.All.Count(w => w && !w.def.Suit)} things"); Pic("x_despawned", new Vector3(.6f, 1.6f, -1.6f), new Vector3(-.3f, .9f, 2), 75);
        Press(Act.PowerUp); Press(Act.Despawn); yield return Wait(.1f); Press(Act.NextBuild); yield return Wait(.1f); Check(!S.Empty && S.parts.Count > 0, "and NEXT BUILD brings parts back"); S.Load(ItemDef.Find("Knife")); Press(Act.Despawn); yield return Wait(.1f); Press(Act.AutoBuild); yield return Wait(.1f); Check(S.last, "BUILD IT FOR ME works after DESPAWN");
    }
    /// <summary>Opens the hand while it is still moving, the way people throw.</summary>
    static IEnumerator Throw(Hand h, Vector3 palm, Quaternion rot, float t, bool open) { var a = h.tracked.position; var ra = h.tracked.rotation; int n = (int)(t * 72); for (int k = 1; k <= n + 3; k++) { float f = k / (float)n; h.tracked.rotation = Quaternion.Slerp(ra, rot, f); h.transform.rotation = h.tracked.rotation * h.Roll; h.tracked.position = Vector3.LerpUnclamped(a, palm - rot * h.Roll * h.palm, f); if (k == n && open) h.grip = 0; yield return null; } }
    static IEnumerator Leftovers()
    {
        Press(Act.Despawn); yield return Wait(.1f);
        foreach (var n in new[] { "Suit", "Tyrant", "NightClaw", "RedMender", "BadgerClaw" })
        {
            yield return Arm("Hammer"); R.grip = 0; yield return Wait(.3f); yield return Arm("Knife"); var keep = S.last; S.Load(ItemDef.Find(n)); S.AutoBuild(); yield return Wait(.1f); int before = Weapon.All.Count(w => w && !w.def.Suit); S.suitStand.Wear(); yield return Wait(.15f); var rest = Weapon.All.Where(w => w && !w.def.Suit).ToArray(); Check(P.suit && rest.Length == 1 && rest[0] == keep, $"{n}: {before} things before, {rest.Length} after, and the knife in your hand stays"); R.grip = 0; S.suitStand.Wear(); yield return Wait(.1f);
        }
    }
    static IEnumerator ShieldBack()
    {
        foreach (bool keep in new[] { false, true })
        {
            yield return NewDummy(); yield return Arm("Shield"); var w = S.last; var f = DummyStand.I.transform.forward; var t = Chest(); var a = t + f * 2.2f; a.y = 0; Go(a, t); LookAt(t); yield return Wait(.2f); var s = P.transform.right; yield return Reach(R, P.head.position + f * .1f + s * .2f, P.transform.rotation); yield return Throw(R, P.head.position - f * .55f + s * .1f, P.transform.rotation, .10f, true); yield return Wait(.12f); Check(R.held == null, $"shield is thrown at {w.grab.throwVel.magnitude:0.0} m/s"); float far = 0, took = 0; while (!R.held && took < 5) { far = Mathf.Max(far, (w.transform.position - R.Palm).magnitude); took += 1 / 72f; yield return null; }
            Check(R.held == w.grab, $"it comes back by itself after {took:0.0} s, went {far:0.0} m"); if (keep) { R.grip = 1; yield return Wait(3); Check(R.held == w.grab, "squeeze and you keep it"); R.grip = 0; yield return Wait(.15f); Check(!R.held, "and then it drops when you let go"); }
            else { yield return Wait(1.5f); Check(R.held == w.grab, "it clings to the open hand for a moment"); yield return Wait(.9f); Check(!R.held, "then it lets go by itself"); yield return Wait(2); Check(!R.held, "and does not come back after that"); }
        }
    }
    static IEnumerator Stabs()
    {
        foreach (var n in new[] { "Knife", "Dagger", "Machete", "Katana", "Spear" })
        {
            yield return NewDummy(); yield return Arm(n); if (!R.held) { Check(false, n + " not held"); continue; } var w = S.last; w.sharp = 1; var f = DummyStand.I.transform.forward; var t = D.parts[1].rb.position + Vector3.up * .05f; float reach = (w.Tip - w.transform.TransformPoint(w.def.Grip)).magnitude; var a = t + f * (reach + .75f); a.y = 0; Go(a, t); LookAt(t); yield return Wait(.3f);
            var rot = Quaternion.LookRotation(Vector3.up, -f); for (int k = 0; k < 2; k++) { var ax = (w.Tip - w.Butt).normalized; rot = Quaternion.FromToRotation(ax, -f) * R.tracked.rotation; yield return Reach(R, t + f * (reach + .30f), rot, .3f); yield return Wait(.15f); }
            yield return NewDummy(); var off = w.Tip - R.Palm; Vector3 PalmFor(Vector3 tip) => tip - off; yield return Reach(R, PalmFor(t + f * .25f), rot, .2f); off = w.Tip - R.Palm; float hp = D.hp; yield return Reach(R, PalmFor(t - f * .05f), rot, .28f); Check(w.Inside, $"{n} goes in: {D.lastHit}"); yield return Wait(.3f); yield return Still($"{n} held in him", .05f); Check(w.Inside, n + " stays in while you hold it"); Pic("x_stab_" + n, t + f * .55f + P.transform.right * .75f + Vector3.up * .2f, t, 50, 900, 800);
            if (n == "Spear") { yield return Reach(R, PalmFor(t - f * .34f), rot, .3f); yield return Wait(.1f); Check(w.FarSide, "spear comes out of his back"); Pic("x_spear", t + P.transform.right * 1.3f + Vector3.up * .15f, t, 55, 1100, 900); Pic("x_spear_back", t - f * .9f + P.transform.right * .55f + Vector3.up * .15f, t, 55, 900, 900); }
            Check(D.hp < hp && D.hp > 50 && !D.Dead, $"{n}: {hp:0} to {D.hp:0} hp"); yield return Reach(R, PalmFor(t + f * .35f), rot, .35f); yield return Wait(.3f); Check(!w.Inside, n + " comes out again"); yield return Still($"after the {n}", .06f); R.grip = 0; yield return Wait(.1f);
        }
        // thrown spear flies through him
        yield return NewDummy(); yield return Arm("Spear"); { var w = S.last; w.sharp = 1; var f = DummyStand.I.transform.forward; var t = Chest(); var a = t + f * 2.4f; a.y = 0; Go(a, t); LookAt(t); yield return Wait(.2f); var s = P.transform.right; var rot = Quaternion.FromToRotation((w.Tip - w.Butt).normalized, -f) * R.tracked.rotation; yield return Reach(R, P.head.position + f * .15f + s * .2f, rot); rot = Quaternion.FromToRotation((w.Tip - w.Butt).normalized, -f) * R.tracked.rotation; yield return Throw(R, P.head.position - f * .5f + s * .1f, rot, .10f, true); float hp = D.hp, far = 9; for (int k = 0; k < 72; k++) { far = Mathf.Min(far, Vector3.Dot(w.Tip - t, f)); yield return null; } Check(far < -.35f && D.hp < hp, $"thrown spear goes through him: {-far:0.00} m past, hp {D.hp:0}, {D.lastHit}"); }
        // the bottom of the knife
        foreach (var n in new[] { "Knife", "Katana" })
        {
            yield return NewDummy(); yield return Arm(n); var w = S.last; w.sharp = 1; var f = DummyStand.I.transform.forward; var t = D.parts[1].rb.position + Vector3.up * .05f; float back = (w.Butt - w.transform.TransformPoint(w.def.Grip)).magnitude; var a = t + f * .85f; a.y = 0; Go(a, t); LookAt(t); yield return Wait(.3f); var rot = R.tracked.rotation; for (int k = 0; k < 2; k++) { rot = Quaternion.FromToRotation((w.Butt - w.Tip).normalized, -f) * R.tracked.rotation; yield return Reach(R, t + f * (back + .30f), rot, .3f); yield return Wait(.15f); }
            yield return NewDummy(); float hp = D.hp; yield return Reach(R, t + f * (back + .02f), rot, .12f); yield return Reach(R, t + f * (back + .35f), rot, .2f); Check(D.hp < hp && !w.Inside && D.lastHit.Contains("BRUISE"), $"bottom of the {n}: {D.lastHit}, hp {D.hp:0}"); R.grip = 0; yield return Wait(.1f);
        }
    }
    static IEnumerator Slow()
    {
        yield return NewDummy(); yield return Arm("Pistol"); yield return Aim(Chest, 1.6f); float last = D.hp, most = 0; R.trigger = 1; yield return null; R.trigger = 0; for (int k = 0; k < 100; k++) { most = Mathf.Max(most, last - D.hp); last = D.hp; yield return null; } Check(D.hp < 100 && most < 1.5f, $"health runs out little by little: 100 to {D.hp:0}, never more than {most:0.00} at once"); int shots = 1; for (; shots < 40 && !D.Dead; shots++) { yield return Aim(Chest, 1.6f); if (S.last.gun.rounds == 0) S.last.gun.rounds = 10; yield return Trigger(); yield return Wait(.2f); } yield return Wait(.5f); Check(D.Dead && shots >= 5, $"{shots} pistol shots to the chest to drop him"); R.grip = 0; yield return Wait(.1f);
    }
    static IEnumerator PalmBeam()
    {
        yield return NewDummy(); yield return Dress("Suit"); var f = DummyStand.I.transform.forward; var t = Chest(); var a = t + f * 1.9f; a.y = 0; Go(a, t); LookAt(t); yield return Wait(.3f);
        foreach (var h in new[] { R, L }) { var palm = P.head.position - f * .42f + P.transform.right * (h.right ? .2f : -.2f) + Vector3.down * .15f; var rot = Quaternion.LookRotation(Vector3.up, f); yield return Reach(h, palm, rot * Quaternion.Inverse(h.Roll)); h.grip = 1; yield return Wait(.15f); float hp = D.hp; h.buttonA = true; yield return Wait(.05f); h.buttonA = false; Pic("x_palm_" + (h.right ? "R" : "L"), h.Palm + P.transform.right * (h.right ? .6f : -.6f) - f * .25f + Vector3.up * .12f, h.Palm - f * .12f, 50, 900, 800); if (h.right) See("x_palm_eyes"); yield return Wait(.5f); Check(D.hp < hp, $"{(h.right ? "right" : "left")} palm up like STOP hits him: {hp:0} to {D.hp:0}, palm faces {Vector3.Angle(-h.transform.up, t - h.Palm):0} degrees off"); h.grip = 0; yield return Wait(.3f); }
        S.suitStand.Wear(); yield return Wait(.1f);
    }
    static IEnumerator HeadBits()
    {
        yield return NewDummy(); yield return Arm("Shotgun"); yield return Aim(() => HeadAt(new Vector3(0, 1.17f, .05f)), 1.4f); int b0 = D.Bits; R.trigger = 1; yield return Wait(.05f); var c = HeadAt(new Vector3(0, 1.17f, .05f)); var f = DummyStand.I.transform.forward; Pic("x_bits1", c + f * 1.1f + P.transform.right * .5f + Vector3.up * .1f, c, 60, 1100, 1000); yield return Wait(.1f); Pic("x_bits2", c + f * 1.1f + P.transform.right * .5f + Vector3.up * .1f, c, 60, 1100, 1000); R.trigger = 0; yield return Wait(1.5f); var big = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude).Where(m => m.name == "Bit").Select(m => { var b = m.sharedMesh.bounds.size; return Mathf.Max(b.x, Mathf.Max(b.y, b.z)); }).OrderByDescending(x => x).ToArray() is var sz && sz.Length > 0 ? sz[0] : 0; Debug.Log("[Iron] bits cm: " + string.Join(" ", UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude).Where(m => m.name == "Bit").OrderByDescending(m => m.sharedMesh.bounds.size.magnitude).Take(6).Select(m => $"{m.sharedMesh.bounds.size * 100:0} {m.GetComponent<Renderer>().sharedMaterial.name}"))); Check(D.Bits - b0 > 20 && big < .20f, $"head goes into {D.Bits - b0} pieces, biggest {big * 100:0} cm"); Pic("x_bits3", D.parts[1].rb.position + f * 1.2f + Vector3.up * .8f, D.parts[1].rb.position, 60, 1100, 1000); R.grip = 0; yield return Wait(.1f);
    }
    static IEnumerator Kinds()
    {
        yield return Kind(GoreDummy.Kind.Frozen); yield return Wait(.5f); var h0 = D.parts[2].rb.position; yield return Arm("Shotgun"); yield return Aim(() => HeadAt(new Vector3(0, 1.17f, .05f)), 1.4f); yield return Trigger(); yield return Wait(2); float moved = (D.parts[1].rb.position - (h0 + D.parts[1].rb.position - D.parts[2].rb.position)).magnitude; Check(D.Dead && D.parts[1].rb.position.y > .5f && moved < .12f, $"frozen one stands without a head: chest {D.parts[1].rb.position.y:0.00} m up, moved {moved:0.00}"); yield return Still("frozen without a head"); Pic("x_frozen", D.parts[1].rb.position + DummyStand.I.transform.forward * 1.6f + Vector3.up * .3f, D.parts[1].rb.position, 50, 900, 1000); R.grip = 0; yield return Wait(.1f);
        yield return Arm("Hammer"); { var t = Chest(); var f = DummyStand.I.transform.forward; var a = t + f * .95f; a.y = 0; Go(a, t); LookAt(t); yield return Wait(.3f); var c0 = D.parts[1].rb.position; var s = P.transform.right; yield return Reach(R, P.head.position - f * .30f + s * .45f - Vector3.up * .1f, P.transform.rotation * Quaternion.Euler(0, 50, -70)); yield return Reach(R, P.head.position - f * .40f - s * .35f - Vector3.up * .25f, P.transform.rotation * Quaternion.Euler(0, -50, -70), .16f); yield return Wait(1); Check((D.parts[1].rb.position - c0).magnitude < .12f, $"hammer does not move him: {(D.parts[1].rb.position - c0).magnitude:0.00} m"); R.grip = 0; yield return Wait(.1f); }
        PlayerLife.I.Heal(); yield return Kind(GoreDummy.Kind.Fighter); Go(new Vector3(0, 0, -1.9f), D.parts[1].rb.position); foreach (var h in PlayerBody.Hands) { h.grip = 0; yield return Reach(h, P.head.position + P.transform.right * (h.right ? .35f : -.35f) + Vector3.down * .45f, P.transform.rotation, .1f); } float d0 = (D.parts[1].rb.position - P.head.position).magnitude; bool pic = false; float low = 100; for (int k = 0; k < 72 * 9; k++) { LookAt(D.parts[2].rb.position); low = Mathf.Min(low, PlayerLife.I.hp); if (k % 4 == 0 && D.Info != "") { Debug.Log($"[Iron] punch {D.Punches}: {D.Info}"); D.Info = ""; } if (!pic && D.Landed > 0) { pic = true; Pic("x_fight", (P.head.position + D.parts[1].rb.position) / 2 + P.transform.right * 1.7f + Vector3.up * .2f, (P.head.position + D.parts[1].rb.position) / 2, 55, 1200, 900); See("x_fight_eyes"); } yield return null; }
        Check(D.Landed > 0 && low < 100, $"fighter comes from {d0:0.0} m, throws {D.Punches}, lands {D.Landed}, you drop to {low:0} hp"); Check(D.parts[2].rb.position.y > .8f, $"he stays on his feet, head {D.parts[2].rb.position.y:0.00} m"); 
        D.hp = 1; D.Ail(5); yield return Wait(2.5f); Check(D.Dead && D.parts[2].rb.position.y < .7f, $"and he can be beaten, head {D.parts[2].rb.position.y:0.00} m"); PlayerLife.I.hp = 4; int downs = PlayerLife.I.downs; PlayerLife.I.Hurt(9, P.head.position); yield return Wait(.2f); Check(PlayerLife.I.downs == downs + 1 && PlayerLife.I.hp > 99, "knocked out: you wake up at the bench with full health"); yield return NewDummy();
    }
    static IEnumerator RipOwn(float pull)
    {
        foreach (var h in PlayerBody.Hands) h.grip = 0; var c = P.head.position + P.transform.forward * .32f + Vector3.down * .28f; yield return Reach(L, c - P.transform.right * .12f, P.transform.rotation); yield return Wait(.1f); var mid = Vector3.Lerp(P.bones[7].position, P.bones[8].position, .5f); yield return Reach(R, mid + Vector3.up * .02f, P.transform.rotation); R.grip = 1; yield return Wait(.08f); Debug.Log($"[Iron] own arm: palm to arm {(R.Palm - mid).magnitude:0.00}, has it {R.own}"); var from = R.Palm; yield return Reach(R, from + P.transform.right * pull + Vector3.up * .05f, P.transform.rotation, .5f); yield return Wait(.5f);
    }
    static IEnumerator Self()
    {
        bool was = Settings.SelfHurt; PlayerLife.I.Heal(); yield return NewDummy(); Go(new Vector3(0, 0, -1.2f), new Vector3(0, 0, 3)); LookAt(P.head.position + new Vector3(0, -.3f, 1)); yield return Wait(.2f);
        GameMenu.I.Toggle(); yield return Wait(.1f); Check(GameMenu.I.panel.activeSelf, "menu opens"); See("x_menu"); Settings.SelfHurt = false; Press(Act.SelfHurt); Check(Settings.SelfHurt, "the switch turns it on"); Press(Act.SelfHurt); Check(!Settings.SelfHurt, "and off"); { var b = UnityEngine.Object.FindObjectsByType<PushButton>(FindObjectsInactive.Exclude).First(x => x.act == Act.SelfHurt); yield return Reach(R, b.transform.position - P.transform.forward * .20f, P.transform.rotation); yield return Reach(R, b.transform.position - P.transform.forward * .07f, P.transform.rotation, .25f); yield return Wait(.2f); Check(Settings.SelfHurt, "a finger can press it"); yield return Reach(R, b.transform.position - P.transform.forward * .25f, P.transform.rotation); } GameMenu.I.Toggle(); Settings.SelfHurt = false;
        yield return RipOwn(.34f); Check(!PlayerLife.I.Lost(L) && PlayerLife.I.hp > 99, "switched off: your arm stays on"); Settings.SelfHurt = true; yield return RipOwn(.08f); Check(!PlayerLife.I.Lost(L), "a small tug does nothing"); yield return RipOwn(.34f); Check(PlayerLife.I.Lost(L) && R.held, $"a real pull takes your arm off and you hold it, {PlayerLife.I.hp:0} hp"); LookAt(R.Palm); See("x_own_arm"); Pic("x_own_arm_side", P.head.position + P.transform.forward * 1.1f - P.transform.right * .6f, P.head.position + Vector3.down * .25f, 55, 1000, 1000); R.grip = 0; yield return Wait(.2f); PlayerLife.I.Heal();
        // with the red suit
        yield return Dress("RedMender"); Go(new Vector3(0, 0, -1.2f), new Vector3(0, 0, 3)); yield return Wait(.1f); yield return RipOwn(.34f); Check(PlayerLife.I.Lost(L), "it works in the red suit too"); R.grip = 0; yield return Wait(12); Check(!PlayerLife.I.Lost(L) && PlayerLife.I.Grown(1) > .99f, $"and the arm grows back by itself, {PlayerLife.I.hp:0} hp");
        yield return Arm("Knife"); S.last.sharp = 1; var w = S.last; Go(new Vector3(0, 0, -1.2f), new Vector3(0, 0, 3)); yield return Wait(.2f); PlayerLife.I.Heal(); var belly = P.bones[0].position + P.bones[0].up * .08f; var rot = R.tracked.rotation; for (int k = 0; k < 2; k++) { rot = Quaternion.FromToRotation((w.Tip - w.Butt).normalized, -P.transform.forward) * R.tracked.rotation; yield return Reach(R, belly + P.transform.forward * .5f, rot, .3f); yield return Wait(.1f); } var off = w.Tip - R.Palm; yield return Reach(R, belly + P.transform.forward * .02f - off, rot, .3f); yield return Wait(.05f); Check(PlayerLife.I.Wounds > 0 && PlayerLife.I.hp < 100, $"you can stab yourself: {PlayerLife.I.hp:0} hp, {PlayerLife.I.Wounds} wounds"); Pic("x_self_stab", P.head.position + P.transform.forward * .9f + P.transform.right * .7f, belly, 50, 1000, 1000); yield return Reach(R, belly + P.transform.forward * .5f, rot, .3f); R.grip = 0; yield return Wait(5); Check(PlayerLife.I.hp > 99 && PlayerLife.I.Wounds == 0, "and the suit heals it");
        PlayerLife.I.Hurt(20, P.head.position); float with = 100 - PlayerLife.I.hp; PlayerLife.I.Heal(); S.suitStand.Wear(); PlayerLife.I.Hurt(20, P.head.position); float without = 100 - PlayerLife.I.hp; Check(with < without * .5f, $"red suit protects you: a hit costs {with:0} instead of {without:0}"); PlayerLife.I.Heal(); Settings.SelfHurt = was;
    }
    static IEnumerator Cat()
    {
        yield return NewDummy(); yield return Dress("NightClaw"); var f = DummyStand.I.transform.forward; var t = Chest(); var a = t + f * .72f; a.y = 0; Go(a, t); LookAt(t); yield return Wait(.3f); var rot = To(Vector3.zero, -f); float hp = D.hp; yield return Reach(R, t + f * .42f, rot, .2f); yield return Reach(R, t + f * .05f, rot, .11f); yield return Reach(R, t + f * .42f, rot, .2f); yield return Wait(.2f); Check(D.hp < hp, $"claws: {hp:0} to {D.hp:0}, {D.lastHit}"); Pic("x_claws", t + f * .9f + P.transform.right * .4f, t, 45, 900, 900); PlayerLife.I.Hurt(20, P.head.position); float c = PlayerLife.I.charge; Check(c > 5, $"suit soaks up the hit: charge {c:0}"); hp = D.hp; R.grip = 1; yield return Wait(.1f); R.buttonA = true; yield return Wait(.05f); R.buttonA = false; Side("x_pulse"); yield return Wait(.5f); Check(PlayerLife.I.charge == 0 && D.hp < hp, $"and lets it out: {hp:0} to {D.hp:0}"); R.grip = 0; PlayerLife.I.Heal(); S.suitStand.Wear(); yield return Wait(.1f);
    }
    static IEnumerator MirrorTest()
    {
        foreach (var n in new[] { "", "NightClaw", "RedMender", "BadgerClaw", "Suit" })
        {
            if (n != "") yield return Dress(n); var g = Mirror.I.transform; var at = g.position + g.forward * 1.15f; at.y = 0; Go(at, g.position); LookAt(g.position + Vector3.up * .02f); yield return Wait(.2f); foreach (var h in PlayerBody.Hands) yield return Reach(h, P.head.position + P.transform.right * (h.right ? .32f : -.32f) + P.transform.forward * .2f + Vector3.down * .22f, P.transform.rotation, .15f); yield return Wait(.2f); Check(Mirror.I.On, "mirror is on up close"); Studio.Mirror(Mirror.I); var c = P.head; Pic("x_mirror_" + (n == "" ? "plain" : n), c.position, g.position, 75, 1000, 1100); if (n != "") { Pic("x_suit_" + n, P.head.position + P.transform.forward * .9f + P.transform.right * .5f, P.head.position + Vector3.down * .25f, 60, 1000, 1000); S.suitStand.Wear(); yield return Wait(.1f); }
        }
        Go(new Vector3(0, 0, 0), new Vector3(0, 0, 3)); LookAt(P.head.position + Vector3.forward); yield return Wait(.1f); Check(!Mirror.I.On, "and off when you look away");
    }
}
