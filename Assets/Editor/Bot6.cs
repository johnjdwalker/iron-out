using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Checks for sawing, sharpening and how things sit in the hand.</summary>
public static partial class Bot
{
    /// <summary>Puts the blade on a place with the edge facing it. y is where the blade points, x is where the edge faces.</summary>
    static void Lay(Weapon w, Vector3 spot, Vector3 y, Vector3 x, Quaternion off, out Vector3 palm, out Quaternion rot, float along = .5f)
    {
        x = Vector3.ProjectOnPlane(x, y).normalized; var q = Quaternion.LookRotation(Vector3.Cross(x, y), y); var b = w.parts.Where(p => p.def.name.StartsWith("Blade")).Select(p => p.model.GetComponent<MeshFilter>().sharedMesh.bounds); float lo = b.Min(k => k.min.y), hi = b.Max(k => k.max.y); var e = w.def.EdgeAt; if (w.def.kind == "blade") e.y = Mathf.Lerp(lo, hi, along); palm = spot + q * (w.def.Grip - e); rot = q * Quaternion.Inverse(off);
    }
    static IEnumerator SawIt(Weapon w, Func<Vector3> spot, Func<Vector3> y, Vector3 x, Func<bool> done, string pic, Func<(Vector3, Vector3)> cam, float stroke = .05f)
    {
        var off = Quaternion.Inverse(R.tracked.rotation) * w.transform.rotation; Lay(w, spot() - x * .16f, y(), x, off, out var p, out var r); yield return Reach(R, p, r, .4f); off = w.grab.gripRot; Lay(w, spot() - x * .05f, y(), x, off, out p, out r); yield return Reach(R, p, r, .25f); Vector3 me = P.head.position; float t = 0; int shown = 0; string stages = ""; bool saw = false;
        while (!done() && t < 30) { t += 1 / 72f; float press = Mathf.Min(.09f, t * .12f); Lay(w, spot() + x * press, y(), x, off, out p, out r); p += y() * Mathf.Sin(t * 9) * stroke; R.tracked.rotation = r; R.transform.rotation = r * R.Roll; R.tracked.position = p - r * R.Roll * R.palm; var c = w.Cutting; if (c != null) { saw = true; string s = c.OnBone ? "bone " : "flesh "; if (!stages.EndsWith(s)) stages += s; int want = c.g.cut > .85f ? 3 : c.g.cut > .5f ? 2 : c.g.cut > .2f ? 1 : 0; if (want > shown) { shown = want; var (a, b) = cam(); Pic($"{pic}{want}", a, b, 40, 900, 900); } } if ((int)(t * 72) % 72 == 0) Debug.Log($"[Iron] t {t:0} cut {(c == null ? -1 : c.g.cut):0.00} edge {w.transform.TransformPoint(w.def.EdgeAt)} spot {spot()} held {(bool)R.held} at {(c == null ? Vector3.zero : c.g.T.TransformPoint(c.g.at))} r {c?.g.r:0.000} {c?.Info} want {p} palm {R.Palm} tracked {R.tracked.position} hand {R.transform.position} up {w.transform.up} wantup {(r * off) * Vector3.up} me {P.head.position}"); if ((P.head.position - me).magnitude > .05f) { Debug.Log($"[Iron] pushed {P.head.position - me} at {t:0.00} palm {R.Palm} want {p}"); me = P.head.position; } Film(); yield return null; }
        Check(saw && done(), $"{pic}: sawn through in {t:0.0} s, {stages.Trim()}");
    }
    static IEnumerator Saws()
    {
        // one quick slash only cuts
        foreach (var (n, part) in new[] { ("Knife", 4), ("Machete", 3) })
        {
            yield return NewDummy(); yield return Arm(n); var w = S.last; w.sharp = 1; var f = DummyStand.I.transform.forward; Vector3 Spot() { var T = D.parts[part].rb.transform; return T.TransformPoint((PlayerBody.Rest[part + 1] - PlayerBody.Rest[part]) * .5f); } var t = Spot(); var a = t + f * .62f; a.y = 0; Go(a, t); LookAt(t); yield return Wait(.2f); yield return NewDummy(); float hp = D.hp; int child = part + 1; float l0 = D.parts[part].piece.GetComponent<MeshFilter>().sharedMesh.bounds.size.y;
            yield return SawIt(w, Spot, () => (P.transform.right * -.8f - f * .6f).normalized, -f, () => D.parts[child].cut, "y_saw_" + n, () => (Spot() + f * .42f + P.transform.right * .22f + Vector3.up * .12f, Spot())); if (!D.parts[child].cut) continue; float l1 = D.parts[part].piece.GetComponent<MeshFilter>().sharedMesh.bounds.size.y; Check(l1 < l0 * .75f && D.LastEnd, $"{n}: cut in the middle, {l0 * 100:0} cm is now {l1 * 100:0} cm"); Check(D.hp < hp && !D.Dead, $"{n}: {hp:0} to {D.hp:0} hp"); yield return Reach(R, R.Palm + f * .5f + Vector3.up * .2f, R.tracked.rotation, .2f);
            var st = D.LastStump; var sw = st.GetComponent<Swell>(); Vector3 Cut() { var b = st.bounds; return new Vector3(b.center.x, b.min.y + .02f, b.center.z); } Pic($"y_cut_{n}_a", Cut() + f * .32f + P.transform.right * .10f - Vector3.up * .22f, Cut() + Vector3.up * .03f, 40, 900, 900); yield return Wait(7.5f); Check(sw.Puff > .95f, $"{n}: the end has swollen up"); Pic($"y_cut_{n}_b", Cut() + f * .32f + P.transform.right * .10f - Vector3.up * .22f, Cut() + Vector3.up * .03f, 40, 900, 900); var en = D.LastEnd.bounds.center; Pic($"y_end_{n}", en + Vector3.up * .5f + f * .3f, en, 45, 900, 900); yield return Still($"{n}: after sawing", .06f); R.grip = 0; yield return Wait(.1f);
        }
        // your own arm
        bool was = Settings.SelfHurt; foreach (bool on in new[] { false, true })
        {
            Settings.SelfHurt = on; PlayerLife.I.Heal(); yield return Arm("Knife"); var w = S.last; w.sharp = 1; Go(new Vector3(0, 0, -1.2f), new Vector3(0, 0, 3)); yield return Wait(.1f); var fwd = P.transform.forward; var rt = P.transform.right; L.grip = 0; yield return Reach(L, P.head.position + fwd * .36f - rt * .02f + Vector3.down * .30f, Quaternion.LookRotation(rt + fwd * .5f)); yield return Wait(.2f); LookAt(Vector3.Lerp(P.bones[7].position, P.bones[8].position, .6f));
            Vector3 Spot() => Vector3.Lerp(P.bones[7].position, P.bones[8].position, .62f); Vector3 Y() { var d = (P.bones[8].position - P.bones[7].position).normalized; var y = Vector3.Cross(d, Vector3.up).normalized; return Vector3.Dot(y, fwd) > 0 ? y : -y; }
            if (!on) { float stop = Time.time + 3; yield return SawOwnQuiet(w, Spot, Y, () => Time.time > stop); Check(!PlayerLife.I.Lost(L) && PlayerLife.I.hp > 99, "switched off: a knife does nothing to you"); continue; }
            Pic("y_own0", P.head.position + rt * .05f, Spot(), 40, 900, 900); Debug.Log($"[Iron] forearm {(P.bones[8].position - P.bones[7].position).magnitude:0.000} rest {(PlayerBody.Rest[8] - PlayerBody.Rest[7]).magnitude:0.000}"); yield return SawIt(w, Spot, Y, Vector3.down, () => PlayerLife.I.Lost(L), "y_own", () => (P.head.position + rt * .05f, Spot())); See("y_own_off"); Check(PlayerLife.I.From(1) == 7 && PlayerLife.I.LastArm, $"your forearm is off, the upper arm stays, {PlayerLife.I.hp:0} hp"); yield return Reach(R, R.Palm + rt * .3f, R.tracked.rotation, .2f); yield return Wait(6); LookAt(P.bones[7].position); See("y_own_puffed"); Pic("y_own_side", P.head.position + fwd * .8f - rt * .5f, P.head.position + Vector3.down * .25f, 50, 1000, 1000);
        }
        R.grip = 0; yield return Wait(.1f); PlayerLife.I.Heal(); yield return Dress("RedMender"); yield return Wait(.1f); PlayerLife.I.CutOff(L, 7, new Vector3(0, -.2f, 0), (PlayerBody.Rest[8] - PlayerBody.Rest[7]).normalized, null); Check(PlayerLife.I.Lost(L), "arm off in the red suit"); yield return Wait(5); Check(!PlayerLife.I.Lost(L) && PlayerLife.I.Grown(1) > .99f, "and it grows back"); S.suitStand.Wear(); Settings.SelfHurt = was; PlayerLife.I.Heal();
    }
    static IEnumerator SawOwnQuiet(Weapon w, Func<Vector3> spot, Func<Vector3> y, Func<bool> done) { var off = w.grab.gripRot; float t = 0; while (!done()) { t += 1 / 72f; Lay(w, spot() + Vector3.down * .02f, y(), Vector3.down, off, out var p, out var r); p += y() * Mathf.Sin(t * 9) * .05f; R.tracked.rotation = r; R.transform.rotation = r * R.Roll; R.tracked.position = p - r * R.Roll * R.palm; yield return null; } }
    /// <summary>Every blade starts dull, doesn't cut like that, and gets sharp on the grinder.</summary>
    static IEnumerator Sharpen()
    {
        var gr = UnityEngine.Object.FindAnyObjectByType<Grinder>(); foreach (var d in ItemDef.All.Where(d => !d.Suit && !d.Gun && (d.edge || d.spikes)))
        {
            yield return Arm(d.name); var w = S.last; if (!R.held) continue; Check(w.sharp < .2f && !w.Pointed, d.name + " starts dull"); if (d.name is "Knife" or "Katana") { yield return NewDummy(); var t = Chest(); var f = DummyStand.I.transform.forward; var a = t + f * .95f; a.y = 0; Go(a, t); LookAt(t); yield return Wait(.3f); yield return NewDummy(); var s = P.transform.right; yield return Reach(R, P.head.position - f * .30f + s * .45f - Vector3.up * .1f, P.transform.rotation * Quaternion.Euler(0, 50, -70)); yield return Reach(R, P.head.position - f * .40f - s * .35f - Vector3.up * .25f, P.transform.rotation * Quaternion.Euler(0, -50, -70), .16f); yield return Wait(.2f); Check(D.lastHit.Contains("DULL") && D.hp > 90, $"dull {d.name}: {D.lastHit.Replace("\n", " ")}, {D.hp:0} hp"); }
            var c = gr.wheel.position; var fr = -c; fr.y = 0; fr.Normalize(); Go(new Vector3(c.x, 0, c.z) + fr * .75f, c); yield return Wait(.2f); var off = w.grab.gripRot; var y = Vector3.Dot(gr.wheel.right, P.transform.right) > 0 ? -gr.wheel.right : gr.wheel.right; Vector3 p; Quaternion r;
            if (d.edgeKind == "round") { var q = Quaternion.LookRotation(gr.wheel.right, Vector3.up); p = c + Vector3.up * (.155f + d.radius) + q * d.Grip; r = q * Quaternion.Inverse(off); } else if (d.spikes) { var q = Quaternion.LookRotation(Vector3.Cross(Vector3.down, y), y); p = c + Vector3.up * .215f + q * (d.Grip - new Vector3(0, .3f, 0)); r = q * Quaternion.Inverse(off); } else Lay(w, c + Vector3.up * .158f, y, Vector3.down, off, out p, out r);
            yield return Reach(R, p + Vector3.up * .2f, r, .3f); yield return Reach(R, p, r, .2f); if (d.name == "Machete") Pic("y_grind", c + fr * .9f + Vector3.up * .5f, c, 50, 1000, 900); for (int k = 0; k < 72 * 7 && w.sharp < 1; k++) yield return null; Check(w.sharp >= 1, $"{d.name} gets razor sharp on the grinder ({w.sharp:0.00})"); yield return Reach(R, p + Vector3.up * .3f, r, .2f); R.grip = 0; yield return Wait(.1f); S.Despawn();
        }
    }
    static IEnumerator InHand()
    {
        foreach (var n in new[] { "Knife", "Katana", "Hammer" }) { yield return Arm(n); var w = S.last; Go(new Vector3(0, 0, -1.2f), new Vector3(0, 0, 3)); LookAt(P.head.position + new Vector3(.1f, -.25f, 1)); var rod = new Vector3(0, Mathf.Sin(R.Tilt * Mathf.Deg2Rad), Mathf.Cos(R.Tilt * Mathf.Deg2Rad)); foreach (var (way, dir) in new[] { ("up", Vector3.up), ("ahead", Vector3.forward), ("level", Vector3.zero) }) { var rot = dir == Vector3.zero ? Quaternion.identity : Quaternion.FromToRotation(rod, dir); yield return Reach(R, P.head.position + new Vector3(.16f, -.22f, .42f), rot); yield return Wait(.4f); if (dir != Vector3.zero) Check(Vector3.Angle(w.transform.up, dir) < 6, $"{n}: handle {way}, blade points {Vector3.Angle(w.transform.up, dir):0} degrees off"); var c = R.Palm; if (n != "Hammer") { Pic($"y_hand_{n}_{way}", c + new Vector3(.5f, .12f, .05f), c + Vector3.up * .05f, 50, 700, 700); if (way == "up") See("y_hand_eyes_" + n); } } R.grip = 0; yield return Wait(.1f); }
    }
}
