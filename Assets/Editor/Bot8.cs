using System;
using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>What Jd found in 0.4: eyes that dangled from nothing, rips that went the wrong way, punches that showed nothing.</summary>
public static partial class Bot
{
    static IEnumerator Dangle()
    {
        foreach (var n in new[] { "straight", "eyes out first", "jaw hanging" })
        {
            yield return NewDummy(); yield return Arm("Shotgun"); var head = D.parts[2].rb; if (n == "eyes out first") { D.PopEye(0, Vector3.zero); D.PopEye(1, Vector3.zero); yield return Wait(.6f); Check(D.Nerve(0), "eyes hang on their nerves"); } if (n == "jaw hanging") { D.HangJaw(1, Vector3.right); yield return Wait(.5f); }
            yield return Aim(() => HeadAt(new Vector3(0, 1.17f, .05f)), 1.4f); yield return Trigger(); Check(D.Dangling == 0, $"{n}: nothing is tied to the head that is gone ({D.Dangling})"); yield return Wait(2.5f); Check(D.EyeAt(0).y < .2f && D.EyeAt(1).y < .2f, $"{n}: both eyes are on the floor, {D.EyeAt(0).y:0.00} and {D.EyeAt(1).y:0.00} m up"); var c = D.parts[1].rb.position; Pic("a_eyes_" + n.Split(' ')[0], c + DummyStand.I.transform.forward * 1.5f + Vector3.up * .6f, c, 60, 1000, 900); R.grip = 0; yield return Wait(.1f);
        }
    }
    /// <summary>Takes hold of him at two places and pulls left and right.</summary>
    static IEnumerator Open(string who, Vector3 a, Vector3 b, Vector3 pull, bool halves)
    {
        var c = D.parts[1].rb; var fwd = c.transform.forward; if (D.Limp) fwd = Vector3.ProjectOnPlane(P.head.position - c.position, Vector3.up).normalized; var x = c.transform.right; Vector3 W(Vector3 q) { var p = c.transform.TransformPoint(q - new Vector3(0, .58f, -.03f)); if (D.Limp && Physics.Raycast(p + Vector3.up * .5f, Vector3.down, out var hit, 1, LayerMask.GetMask("Dummy"), QueryTriggerInteraction.Ignore)) p = hit.point; return p; } var at = c.position + fwd * .62f; at.y = 0; Go(at, c.position); LookAt(c.position); yield return Wait(.2f); var h1 = Vector3.Dot(x, P.transform.right) > 0 ? L : R; var h2 = h1.other;
        yield return Reach(h1, W(a) + fwd * .15f, P.transform.rotation, .2f); yield return Reach(h2, W(b) + fwd * .15f, P.transform.rotation, .2f); yield return Reach(h1, W(a), P.transform.rotation, .15f); yield return Reach(h2, W(b), P.transform.rotation, .15f); h1.grip = h2.grip = 1; yield return Wait(.12f); bool both = h1.dummy && h2.dummy; int cut0 = D.parts.Count(q => q.cut); var p1 = h1.tracked.position; var p2 = h2.tracked.position; var dir = c.transform.TransformDirection(pull); float worst = 0;
        for (int k = 0; k < 170 && !D.Halved && D.parts.Count(q => q.cut) == cut0; k++) { float u = Mathf.Min(k / 70f, 1); h1.tracked.position = p1 - dir * u; h2.tracked.position = p2 + dir * u; worst = Mathf.Max(worst, Hand.Sideways(D)); yield return null; }
        string cut = string.Join(" ", D.parts.Where(q => q.cut).Select(q => q.name)); Check(both && (halves ? D.Halved : !D.Halved && cut != ""), $"{who}: {(D.Halved ? "split left and right" : "came apart at " + cut)}, held {both}, {worst * 100:0} cm sideways"); R.grip = L.grip = 0; yield return Wait(.15f);
    }
    static IEnumerator Middle()
    {
        var side = new Vector3(.30f, 0, 0);
        foreach (var (n, a, b) in new[] { ("chest", new Vector3(-.11f, .80f, .12f), new Vector3(.11f, .80f, .12f)), ("belly", new Vector3(-.11f, .50f, .13f), new Vector3(.11f, .50f, .13f)), ("belly and chest", new Vector3(-.12f, .48f, .12f), new Vector3(.12f, .78f, .12f)), ("shoulders", new Vector3(-.24f, .87f, .04f), new Vector3(.24f, .87f, .04f)), ("shoulder and chest", new Vector3(-.24f, .87f, .04f), new Vector3(.10f, .78f, .12f)) })
            foreach (var k in new[] { GoreDummy.Kind.Normal, GoreDummy.Kind.Frozen }) { yield return Kind(k); yield return Open($"{k}, {n}", a, b, side, true); }
        yield return NewDummy(); D.Die(); yield return Wait(1.5f); yield return Open("lying down", new Vector3(-.11f, .78f, .12f), new Vector3(.11f, .78f, .12f), side, true);
        foreach (var n in new[] { "no head", "open head", "head torn off" })
        {
            yield return Kind(GoreDummy.Kind.Frozen); if (n == "no head") D.BurstHead(Vector3.back); else if (n == "open head") D.OpenHead(Vector3.back); else D.Sever(2, Vector3.up); yield return Wait(1.2f); yield return Open(n, new Vector3(-.11f, .80f, .12f), new Vector3(.11f, .80f, .12f), side, true); yield return Wait(.1f); var c = D.parts[1].rb.position; var f = DummyStand.I.transform.forward; Pic("a_half_" + n.Replace(' ', '_'), c + f * 1.3f + Vector3.up * .5f, c + Vector3.up * .05f, 60, 1000, 1000);
        }
        yield return NewDummy(); yield return Open("up and down", new Vector3(-.05f, .42f, .13f), new Vector3(.05f, .80f, .12f), new Vector3(0, .28f, 0), false);
    }
    /// <summary>Punches him all over and looks into every hole.</summary>
    static IEnumerator Holes()
    {
        int i = 0; foreach (float y in new[] { .42f, .54f, .68f, .84f }) foreach (float t in new[] { 0f, 40, -40, 90, -90, 180 })
        {
            yield return Kind(GoreDummy.Kind.Frozen); var c = D.parts[y < .58f ? 0 : 1].rb.transform; int part = y < .58f ? 0 : 1; var out_ = Quaternion.AngleAxis(t, Vector3.up) * DummyStand.I.transform.forward; var mid = D.parts[0].rb.transform.TransformPoint(new Vector3(0, y - .47f, 0)); if (!Physics.Raycast(mid + out_ * .6f, -out_, out var h, 1, LayerMask.GetMask("Dummy"), QueryTriggerInteraction.Ignore)) continue; int p = D.PartOf(h.collider); int n = 0;
            for (; n < 14 && D.SpotStage < 2; n++) { var j = Vector3.Cross(out_, Vector3.up) * ((n % 3 - 1) * .045f) + Vector3.up * ((n % 2) * .05f - .025f); if (Physics.Raycast(mid + j + out_ * .6f, -out_, out var q, 1, LayerMask.GetMask("Dummy"), QueryTriggerInteraction.Ignore)) D.Hit(D.PartOf(q.collider), q.point, -out_, 7, 3, Harm.Fist); yield return null; }
            yield return Wait(.1f); Check(D.SpotStage == 2, $"{y:0.00} m, {t:0} degrees: open after {n} punches around one place, {D.Shows}"); Pic($"a_hole{i++:00}", h.point + out_ * .42f + Vector3.up * .06f, h.point, 42, 500, 500);
        }
    }
    static IEnumerator Tap(Action<bool> b) { b(true); yield return Wait(.05f); b(false); yield return Wait(.12f); }
    /// <summary>One bullet, a spin, and then your turn and his turn until it goes off.</summary>
    static IEnumerator Slices()
    {
        bool was = Settings.SelfHurt; Settings.SelfHurt = true; PlayerLife.I.Heal(); Meat.Clear(); yield return NewDummy(); yield return Arm("Knife"); var w = S.last; w.sharp = 1; Go(new Vector3(0, 0, -1.2f), new Vector3(0, 0, 3)); yield return Wait(.1f); var fwd = P.transform.forward; var rt = P.transform.right; L.grip = 0; yield return Reach(L, P.head.position + fwd * .36f - rt * .02f + Vector3.down * .30f, Quaternion.LookRotation(rt + fwd * .5f)); yield return Wait(.2f); var life = PlayerLife.I;
        Vector3 Dir(int k) => life.Seat(k).rotation * Saw.Limb(k); Vector3 Y(int k) { var d = Dir(k).normalized; var y = Vector3.Cross(d, Vector3.up).normalized; return Vector3.Dot(y, fwd) > 0 ? y : -y; } int n0 = 0; yield return Wait(.1f);
        // slice after slice: fingers, hand, and up the forearm into the upper arm
        foreach (var (part, u) in new[] { (8, .60f), (8, .25f), (7, .80f), (7, .60f), (7, .40f), (6, .70f) })
        {
            Vector3 Spot() => life.Seat(part).position + Dir(part) * u; LookAt(Spot()); n0 = Meat.All.Count; string q = $"c_slice{part}{u * 100:0}"; var way = part == 6 ? Vector3.ProjectOnPlane(rt, Dir(6)).normalized : Vector3.down; yield return SawIt(w, Spot, () => part == 6 ? Vector3.Cross(Dir(6).normalized, way) * Mathf.Sign(Vector3.Dot(Vector3.Cross(Dir(6), way), fwd)) : Y(part), way, () => Meat.All.Count > n0 && life.Hanging(L) == null, q, () => (P.head.position + rt * .05f, Spot()), .05f, false);
            Check(life.Lost(L) && (life.From(1) == part || life.From(1) == part + 1), $"cut at {part} {u:0.00}: {Meat.All.Count} pieces, {life.hp:0} hp, downs {life.downs}, from {life.From(1)} lost {life.Lost(L)}"); yield return Reach(R, R.Palm + Vector3.up * .15f, R.tracked.rotation, .15f); yield return Wait(.3f); Pic(q + "_eye", P.head.position, Spot(), 50, 900, 900);
        }
        yield return Wait(1f); LookAt(P.head.position + fwd * .35f + Vector3.down * .8f); Pic("c_slices_floor", P.head.position, P.head.position + fwd * .35f + Vector3.down * .8f, 60, 1100, 900); Check(Meat.All.Count == 6, $"{Meat.All.Count} slices lie on the floor"); foreach (var m in Meat.All) Check(m.transform.position.y > -.02f && m.transform.position.y < .4f, $"  {m.segs.Count} part(s), {m.rb.mass:0.0} kg, {m.transform.position.y:0.00} m up");
        yield return Reach(R, P.head.position + rt * .5f, R.tracked.rotation, .3f); R.grip = 0; yield return Wait(.1f); life.Heal(); Meat.Clear(); yield return Wait(.2f);
        // only the hand
        yield return Arm("Knife"); w = S.last; w.sharp = 1; Go(new Vector3(0, 0, -1.2f), new Vector3(0, 0, 3)); yield return Wait(.1f); yield return Reach(L, P.head.position + fwd * .36f - rt * .02f + Vector3.down * .30f, Quaternion.LookRotation(rt + fwd * .5f)); yield return Wait(.2f); { Vector3 Spot() => life.Seat(8).position + Dir(8) * .35f; LookAt(Spot()); yield return SawIt(w, Spot, () => Y(8), Vector3.down, () => life.Lost(L) && life.Hanging(L) == null, "c_hand", () => (P.head.position + rt * .05f, Spot()), .05f, false); Check(life.From(1) == 8, "only the hand came off"); yield return Reach(R, R.Palm + rt * .8f + Vector3.up * .2f, R.tracked.rotation, .2f); R.grip = 0; yield return Wait(.5f); Pic("c_hand_off", P.head.position, Spot(), 45, 900, 900); float t0 = Time.time; while (!life.Growing(L) && Time.time < t0 + 40) yield return null; Check(life.Growing(L), $"starts growing after {Time.time - t0:0} s"); foreach (float at in new[] { 1.5f, 3f, 5.5f, 8f }) { float t1 = Time.time; while (life.Lost(L) && life.Grown(1) * Regrow.Seconds < at && Time.time < t1 + 12) yield return null; Pic($"c_hand_grow{at * 10:0}", P.head.position, Spot(), 45, 900, 900); } yield return Wait(2); Check(!life.Lost(L), "and the hand is whole again"); Pic("c_hand_new", P.head.position, Spot(), 45, 900, 900); }
        // a pulled off arm on the floor, his and yours
        foreach (bool his in new[] { false, true })
        {
            Meat.Clear(); yield return NewDummy(); yield return Arm("Machete"); w = S.last; w.sharp = 1; Go(new Vector3(0, 0, -1.2f), new Vector3(0, 0, 3)); yield return Wait(.1f); var c = P.transform.position + fwd * .55f; Meat m = null; int part;
            if (!his) { life.CutOff(L, 6, Saw.Limb(6) * .14f, Saw.Limb(6).normalized, null); m = Meat.All[^1]; m.rb.position = m.transform.position = new Vector3(c.x, .12f, c.z); m.rb.rotation = m.transform.rotation = Quaternion.LookRotation(fwd, rt) ; part = 7; }
            else { D.Sever(6, Vector3.zero); foreach (int k in new[] { 6, 7, 8 }) { var b = D.parts[k].rb; b.linearVelocity = Vector3.zero; } var d0 = new Vector3(c.x, .25f, c.z) - D.parts[7].rb.position; foreach (int k in new[] { 6, 7, 8 }) D.parts[k].rb.position += d0; part = 7; }
            yield return Wait(1.5f); string tag = his ? "his" : "own"; foreach (var (pt, u) in new[] { (7, .5f), (8, .4f), (6, .6f) })
            {
                part = pt; Transform Seg() { foreach (var x in Meat.All) foreach (var g in x.segs) if (g.part == part && g.lo < u && g.hi > u) return g.t; return his ? D.parts[part].rb.transform : null; } Vector3 Spot() => Seg().position + Seg().rotation * Saw.Limb(part) * u; Vector3 Yy() { var d = (Seg().rotation * Saw.Limb(part)).normalized; var y = Vector3.Cross(d, Vector3.up).normalized; return Vector3.Dot(y, fwd) > 0 ? y : -y; }
                var s0 = Spot(); var st = s0 - fwd * .42f; st.y = 0; R.tracked.position = R.transform.position += Vector3.up * .2f; Go(st, new Vector3(s0.x, 0, s0.z)); LookAt(s0); yield return Wait(.2f); n0 = Meat.All.Count; int want = his && n0 == 0 ? 2 : n0 + 1; yield return SawIt(w, Spot, Yy, Vector3.down, () => Meat.All.Count >= want, $"c_floor_{tag}{part}", () => (Spot() + Vector3.up * .45f - fwd * .25f, Spot()), .05f, false, .06f); yield return Reach(R, R.Palm + Vector3.up * .25f, R.tracked.rotation, .2f); yield return Wait(.4f);
            }
            var mid = Vector3.zero; foreach (var x in Meat.All) mid += x.transform.position / Meat.All.Count; Pic("c_floor_" + tag, mid + Vector3.up * .8f - fwd * .4f, mid, 50, 1100, 900); Check(Meat.All.Count == 4, $"{tag} arm on the floor is now in {Meat.All.Count} pieces"); var pick = Meat.All[0]; R.grip = 0; yield return Wait(.1f); yield return Hold(R, pick.grab); Check(R.held && R.held.GetComponent<Meat>(), "a piece can be picked up"); R.grip = 0; yield return Wait(.1f); life.Heal();
        }
        Settings.SelfHurt = was; life.Heal(); Meat.Clear();
    }
    static IEnumerator ClawTest()
    {
        foreach (var suit in new[] { false, true }) foreach (var left in new[] { false, true })
        {
            var h = left ? L : R; string n = (suit ? "suit" : "item") + (left ? " left" : " right"); yield return NewDummy(); R.grip = L.grip = 0; yield return Wait(.1f); if (suit && !P.suit) yield return Dress("BadgerClaw"); var f = DummyStand.I.transform.forward; var t = Chest(); var a = t + f * 1.15f; a.y = 0;
            if (!suit) { yield return Arm("Claws"); if (left) { var g = S.last.grab; R.grip = 0; yield return Wait(.05f); g.rb.isKinematic = true; g.transform.position = L.Palm; g.rb.position = L.Palm; Physics.SyncTransforms(); L.grip = 1; yield return Wait(.1f); if (L.held != g) { g.Take(L); } } Go(a, t); LookAt(t); yield return Wait(.2f); }
            else { Go(a, t); LookAt(t); yield return Wait(.2f); h.buttonA = true; yield return Wait(.05f); h.buttonA = false; yield return Wait(.4f); }
            var w = h.held ? h.held.GetComponent<Weapon>() : null; Check(w && w.Claw, n + ": claws on the hand"); if (!w) continue; var side = P.transform.right * (left ? -1 : 1); var aim = Quaternion.LookRotation(-f); yield return Reach(h, t + f * .75f + Vector3.up * .05f + side * .1f, aim, .3f); yield return Wait(.3f); var c = h.Palm; string q = (suit ? "s" : "i") + (left ? "L" : "R"); Pic("c_claw_" + q + "_eye", P.head.position, c - f * .1f, 50, 900, 800); Pic("c_claw_" + q + "_side", c + side * .55f + Vector3.up * .12f, c - f * .06f, 50, 900, 800); Pic("c_claw_" + q + "_top", c + Vector3.up * .55f + f * .15f, c - f * .06f, 50, 900, 800);
            Debug.Log($"[Iron] {n}: blades {Vector3.Angle(w.transform.up, -f):0} degrees off straight ahead"); float hp = D.hp; var ax = (w.Tip - w.Butt).normalized; var tipOff = w.Tip - h.Palm; yield return Reach(h, t + f * .12f - tipOff, aim, .2f); yield return Reach(h, t - f * .07f - tipOff, aim, .14f); Check(w.Inside, $"{n}: a punch stabs him, {hp:0} to {D.hp:0}, {D.lastHit}"); yield return Wait(.2f); Pic("c_claw_" + q + "_in", t + f * .25f + side * .75f + Vector3.up * .2f, t + f * .1f, 50, 900, 800); yield return Still(n + " in him", .06f); yield return Reach(h, t + f * .3f - tipOff, aim, .3f); yield return Wait(.3f); Check(!w.Inside, n + ": and out again"); Pic("c_claw_" + q + "_holes", t + f * .6f, t, 40, 900, 800);
            hp = D.hp; yield return Reach(h, t + f * .05f - tipOff + side * .35f, aim, .25f); yield return Reach(h, t + f * .02f - tipOff - side * .3f, aim, .16f); yield return Wait(.2f); Check(D.hp < hp, $"{n}: a swing slashes him, {hp:0} to {D.hp:0}, {D.lastHit}"); yield return Reach(h, t + f * .75f + side * .2f, aim, .3f);
            if (suit) { h.grip = 1; yield return Wait(.1f); h.grip = 0; yield return Wait(.1f); Check(h.held && h.held.sticky, n + ": they stay out when you open your hand"); h.buttonA = true; yield return Wait(.05f); h.buttonA = false; yield return Wait(.4f); Check(!h.held, n + ": and go back in"); }
        }
        L.buttonA = true; yield return Wait(.05f); L.buttonA = false; yield return Wait(.3f); S.suitStand.Wear(); yield return Wait(.2f); Check(!L.held && !P.suit, "taking the suit off takes the claws along"); L.grip = R.grip = 0;
    }
    static IEnumerator Roulette()
    {
        bool was = Settings.SelfHurt; Settings.SelfHurt = true; PlayerLife.I.Heal();
        foreach (var n in new[] { "Revolver", "SnubRevolver" })
        {
            S.Despawn(); yield return Kind(GoreDummy.Kind.Normal); yield return Arm(n); var g = S.last.gun; var r = g.re; int size = g.w.def.rounds; var fwd = P.transform.forward; var rt = P.transform.right; yield return Reach(R, P.head.position + fwd * .36f + rt * .06f - Vector3.up * .22f, P.transform.rotation, .3f); Check(r.feed == Reload.Feed.Six && r.Live == size, $"{n}: starts full, {r.Live}"); int spent = g.rounds; R.trigger = 1; yield return Wait(.1f); R.trigger = 0; yield return Wait(.3f); Check(r.Live == size - 1, n + ": shoots");
            yield return Tap(b => R.buttonA = b); yield return Wait(.3f); Check(r.Open && r.Live == 0, n + ": A opens it and it is empty"); yield return TakeAmmo(L); Check(L.held && L.held.GetComponent<Ammo>(), n + ": a bullet from the belt"); var cy = r.transform; void Shot(string s) => Pic($"c_{n}_{s}", cy.position - cy.forward * .22f - cy.right * .10f + cy.up * .10f, cy.position + cy.up * .015f - cy.right * .02f, 40, 800, 800); Shot("bullet"); yield return Insert(L, r); yield return Wait(.15f); Check(r.Open && r.Live == 1 && g.rounds == 1, $"{n}: one bullet in, still open, {r.Live}"); Shot("one"); See($"c_{n}_eyes"); yield return TakeAmmo(L); yield return Insert(L, r); yield return Wait(.15f); Check(r.Live == 2, n + ": and a second one"); Shot("two");
            yield return Tap(b => R.buttonA = b); yield return Wait(.3f); yield return Tap(b => R.buttonA = b); yield return Wait(.3f); yield return TakeAmmo(L); yield return Insert(L, r); L.grip = 0; yield return Reach(L, P.head.position + fwd * .2f - rt * .35f - Vector3.up * .35f, P.transform.rotation, .2f); yield return Tap(b => R.buttonA = b); yield return Wait(.3f); Check(!r.Open && r.Live == 1, n + ": closed on one");
            var c = r.transform.TransformPoint(new Vector3(0, .02f, .033f)); yield return Reach(L, c - rt * .10f + Vector3.up * .10f - fwd * .06f, P.transform.rotation, .2f); yield return Reach(L, c - rt * .05f - Vector3.up * .16f - fwd * .06f, P.transform.rotation, .12f); Check(r.Spinning, n + ": a brush of the other hand spins it"); yield return Wait(2.6f); Check(!r.Spinning && r.who == Reload.Turn.You, n + ": and the game is on"); var seen = new System.Collections.Generic.HashSet<int>(); for (int k = 0; k < 14; k++) { yield return Tap(b => R.buttonB = b); yield return Wait(2.1f); seen.Add(r.at); } Check(seen.Count >= 3, $"{n}: B spins it, {seen.Count} different places in 14 spins");
        }
        foreach (bool mine in new[] { false, true })
        {
            S.Despawn(); PlayerLife.I.Heal(); yield return Kind(GoreDummy.Kind.Frozen); yield return Arm("Revolver"); var g = S.last.gun; var r = g.re; for (int k = 0; k < 6; k++) r.cham[k] = k == 2 ? 1 : 0; yield return Tap(b => R.buttonB = b); yield return Wait(2.4f); var skull = HeadAt(new Vector3(0, 1.20f, .08f)); var f = DummyStand.I.transform.forward; var a = skull + f * .75f; a.y = 0; Go(a, skull); yield return Wait(.2f); r.at = mine ? 5 : 0; int clicks = 0, downs = PlayerLife.I.downs; bool over = false;   // where the bullet is, so both ends are tried
            for (int t = 0; t < 6 && !over; t++)
            {
                bool me = t % 2 == 0; LookAt(HeadAt(new Vector3(0, 1.17f, .1f))); yield return Wait(.1f); Check(r.who == (me ? Reload.Turn.You : Reload.Turn.Him), $"turn {t + 1}: {(me ? "yours" : "his")}"); var goal = me ? P.mirrorHead.TransformPoint(new Vector3(0, .18f, .03f)) : HeadAt(new Vector3(0, 1.20f, .05f)); var from = me ? P.head.position + P.transform.right * .38f + Vector3.up * .01f : goal + f * .40f; var gripToMuzzle = (g.w.def.Muzzle - g.w.def.Grip).y; for (int k = 0; k < 3; k++) { var q = To(from, goal); yield return Reach(R, from - q * Vector3.up * gripToMuzzle, q, .25f); } if (t == 0) See("c_my_turn"); if (t == 1) Pic("c_his_turn", P.head.position + P.transform.right * .7f, skull, 50, 900, 900); R.trigger = 1; yield return Wait(.06f); R.trigger = 0; yield return Wait(.15f); if (r.Live == 1) { clicks++; yield return Wait(.3f); continue; } over = true;
                if (me) { Check(PlayerLife.I.Dying, $"it goes off on you after {clicks} clicks"); yield return Wait(1.2f); Check(PlayerLife.I.downs == downs + 1 && PlayerLife.I.HeadHole, "you wake up at the bench with a hole through your skull"); R.grip = 0; yield return Wait(.1f); var mi = Mirror.I.transform; var eye = mi.position + mi.forward * .8f; eye.y = 0; Go(eye, mi.position); LookAt(new Vector3(mi.position.x, P.head.position.y, mi.position.z)); yield return Wait(.4f); foreach (float u in new[] { 0f, 50, 90 }) { P.head.rotation = Quaternion.AngleAxis(u, Vector3.up) * Quaternion.LookRotation(-mi.forward); yield return Wait(.15f); See("c_skull" + u); } }
                else { Check(D.Dead && D.Holes == 1, $"it goes off on him after {clicks} clicks: {D.lastHit}"); Pic("c_he_lost", skull + f * .6f + P.transform.right * .3f, skull, 45, 900, 900); }
            }
            Check(over && clicks == (mine ? 2 : 1), $"{(mine ? "you" : "he")} lost after {clicks} clicks"); R.grip = 0; yield return Wait(.1f);
        }
        // switched off, nothing happens to you
        Settings.SelfHurt = false; PlayerLife.I.Heal(); S.Despawn(); yield return Arm("Pistol"); { var goal = P.mirrorHead.TransformPoint(new Vector3(0, .18f, .03f)); var from = P.head.position + P.transform.right * .38f; for (int k = 0; k < 3; k++) yield return Reach(R, from, To(from, goal), .2f); int downs = PlayerLife.I.downs; yield return Trigger(); yield return Wait(1); Check(PlayerLife.I.hp > 99 && PlayerLife.I.downs == downs && !PlayerLife.I.HeadHole, "HURT MYSELF off: nothing happens to you"); } Settings.SelfHurt = was; R.grip = 0; yield return Wait(.1f);
    }
    static IEnumerator ThroughHim()
    {
        int i = 0; foreach (var (gun, spot) in new[] { ("Revolver", new Vector3(.01f, .80f, .1f)), ("Revolver", new Vector3(.055f, .70f, .1f)), ("Pistol", new Vector3(-.03f, .52f, .1f)), ("Pistol", new Vector3(.02f, 1.215f, .1f)), ("AK", new Vector3(.07f, .84f, .1f)), ("Revolver", new Vector3(.295f, .70f, -.02f)), ("SMG", new Vector3(-.03f, .52f, .1f)) })
        {
            yield return Kind(GoreDummy.Kind.Frozen); yield return Arm(gun); bool head = spot.y > 1, arm = spot.x > .2f; int part = head ? 2 : arm ? 3 : spot.y > .58f ? 1 : 0; var rest = head ? new Vector3(0, 1, -.02f) : arm ? PlayerBody.Rest[3] : part == 1 ? new Vector3(0, .58f, -.03f) : new Vector3(0, .47f, 0); Vector3 At() => D.parts[part].rb.transform.TransformPoint(spot - rest); yield return Aim(At, 1.3f); var dir = R.held.transform.forward; yield return Trigger(.03f); yield return Wait(.7f); Check(gun == "SMG" ? D.Holes == 0 : D.Holes >= 1 && D.WentThrough != "", $"{gun}: {D.Holes} tunnels, through the {D.WentThrough}, {D.hp:0} hp"); var c = At(); R.grip = 0; yield return Reach(R, P.head.position - P.transform.forward * .2f + P.transform.right * .4f, P.transform.rotation, .1f);
            Vector3 mid = D.parts[part].rb.GetComponentsInChildren<Collider>().First(x => D.PartOf(x) == part).bounds.center; Pic($"b_in{i}", c - dir * .42f, c, 30, 700, 700); Pic($"b_in{i}s", c - dir * .36f + P.transform.right * .09f + Vector3.up * .05f, c, 30, 700, 700); Pic($"b_out{i}", c + dir * .75f + Vector3.up * .02f, c, 30, 700, 700); i++;
        }
        foreach (var gun in new[] { "Shotgun", "SawedOff" })
        {
            yield return Kind(GoreDummy.Kind.Frozen); yield return Arm(gun); Vector3 At() => D.parts[0].rb.transform.TransformPoint(new Vector3(0, .06f, .1f)); yield return Aim(At, 1.3f); var dir = R.held.transform.forward; for (int k = 1; k < 3; k++) { yield return Trigger(.03f); yield return Wait(1.3f); Check(k == 1 ? D.Dent > .02f && D.Holes == 0 : D.Holes == 1, $"{gun} shot {k}: dent {D.Dent * 100:0.0} cm, {D.Holes} holes, {D.lastHit}, {D.hp:0} hp"); Check(!D.parts.Any(p => p.cut), "and he stays in one piece"); var c = At(); Pic($"b_{gun}{k}", c - dir * .55f, c, 42, 900, 900); if (k == 1) Pic($"b_{gun}{k}p", c + P.transform.right * .55f - dir * .1f, c, 42, 900, 900); Pic($"b_{gun}{k}s", c - dir * .42f + P.transform.right * .24f + Vector3.up * .06f, c, 42, 900, 900); Pic($"b_{gun}{k}o", c + dir * .85f, c, 42, 900, 900); } R.grip = 0; yield return Wait(.1f);
        }
    }
    static IEnumerator Blow(Vector3 at, Vector3 from) { var rot = To(Vector3.zero, -from); yield return Reach(R, at + from * .40f, rot, .14f); R.grip = 1; yield return Reach(R, at + from * .04f, rot, .11f); yield return Reach(R, at + from * .40f, rot, .12f); }
    static IEnumerator BrainOut()
    {
        foreach (bool left in new[] { false, true })
        {
            string who = left ? "left hand" : "right hand"; var h = left ? L : R; yield return Kind(GoreDummy.Kind.Frozen); var f = DummyStand.I.transform.forward; Vector3 Skull() => HeadAt(new Vector3(0, 1.20f, .11f)); var a = Skull() + f * .66f; a.y = 0; Go(a, Skull()); LookAt(Skull()); yield return Wait(.3f); int n = 0, first = 0;
            for (; n < 40 && !D.HeadOpen; n++) { yield return Blow(Skull() + P.transform.right * ((n % 3 - 1) * .035f), f); if (first == 0 && D.Shows == "SKULL") { first = n + 1; Check(!D.HeadOpen, $"{who}: the skull shows after {first} punches"); Pic("a_skull", Skull() + f * .5f + P.transform.right * .15f, Skull(), 40, 900, 900); } } R.grip = 0; Check(first > 0 && n > first + 1 && D.HeadOpen, $"{who}: and it opens after {n}"); yield return Wait(.3f); int b = D.Find("Brain"); Pic("a_brain", Skull() + f * .45f + Vector3.up * .35f, D.OrganAt(b), 40, 900, 900);
            yield return Out(h, b, "BRAIN", who);
        }
        foreach (bool half in new[] { true, false }) { var h = half ? R : L; yield return Kind(GoreDummy.Kind.Frozen); int b = D.Find("Heart"); Check(D.OrganNear(D.OrganAt(b), .1f) < 0, "the heart is safe inside him"); if (half) D.Split(Vector3.zero); else D.Sever(1, Vector3.up); yield return Wait(2); yield return Out(h, b, "HEART", half ? "ripped down the middle" : "ripped at the waist"); }
    }
    static IEnumerator Out(Hand h, int b, string n, string who)
    {
        h.grip = h.trigger = 0; var at = D.OrganAt(b); var away = Vector3.ProjectOnPlane(P.head.position - at, Vector3.up).normalized; var a = at + away * .5f; a.y = 0; Go(a, at); LookAt(at); yield return Wait(.2f); at = D.OrganAt(b); var rot = P.transform.rotation; yield return Reach(h, at + Vector3.up * .15f + away * .05f, rot, .3f); at = D.OrganAt(b); yield return Reach(h, at + Vector3.up * .03f, rot, .2f); h.grip = 1; yield return Wait(.1f); var q = h.held ? h.held.GetComponent<Squeeze>() : null; Check(q && q.called == n, $"{who}: the hand has the {n.ToLower()}"); if (!q) { h.grip = 0; yield break; }
        var up = P.head.position + P.transform.forward * .34f - Vector3.up * .12f; yield return Reach(h, up, rot, .6f); yield return Wait(.3f); LookAt(q.Middle); Check((q.Middle - h.Palm).magnitude < .08f, $"{who}: it comes out with the hand"); See("a_" + n + (h.right ? "_r" : "_l")); h.other.trigger = 1; yield return Wait(.3f); Check(q && q.Tight < .05f, $"{who}: the other trigger does nothing"); h.other.trigger = 0; h.trigger = .6f; yield return Wait(.3f); Check(q && q.Tight > .5f, $"{who}: half a trigger squashes it"); See("a_" + n + "_squash"); h.trigger = 1; yield return Wait(.22f); See("a_" + n + "_burst"); yield return Wait(.3f); Check(!q && !h.held, $"{who}: smushed, {D.lastHit}"); h.trigger = h.grip = 0; yield return Wait(.2f);
    }
}
