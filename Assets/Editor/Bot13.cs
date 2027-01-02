using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static partial class Bot
{
    static readonly System.Text.StringBuilder heardLog = new System.Text.StringBuilder(); static readonly Dictionary<string, AudioClip> heardClips = new Dictionary<string, AudioClip>();
    /// <summary>Starts a new film and writes down every sound in it.</summary>
    static void Roll()
    {
        foreach (var old in System.IO.Directory.GetFiles("Shots", "film_*.*")) System.IO.File.Delete(old); filmed = 0; filmW = 1280; filmFov = 50; heardLog.Clear(); heardClips.Clear(); if (!eye) Pic("film_x", Vector3.up, Vector3.forward);
        void Note(string n, AudioClip c, float v, float p) { if (filming == null || !c) return; heardClips[n] = c; heardLog.AppendLine(FormattableString.Invariant($"{filmed / 24f:0.000} {n} {v:0.00} {p:0.00}")); }
        Sfx.Heard = (s, v, p) => Note(s.ToString(), Sfx.Clip(s), v, p); GoreDummy.Spoke = id => Note("v_" + id, Resources.Load<AudioClip>("Voice/" + id), 1, 1); heardClips["Engine"] = Sfx.Clip(Snd.Engine);
    }
    static void Cut()
    {
        filming = null; Sfx.Heard = null; GoreDummy.Spoke = null; System.IO.File.WriteAllText("Shots/film_sound.txt", heardLog.ToString()); foreach (var (n, c) in heardClips) { var d = new float[c.samples * c.channels]; c.GetData(d, 0); var m = new float[c.samples]; for (int k = 0; k < m.Length; k++) m[k] = d[k * c.channels]; var b = new byte[m.Length * 4]; Buffer.BlockCopy(m, 0, b, 0, b.Length); System.IO.File.WriteAllBytes($"Shots/film_{n}.{c.frequency}.f32", b); } Debug.Log($"[Iron] filmed {filmed} frames");
    }
    /// <summary>Driving along the sidewalk with a pistol out of the window.</summary>
    static IEnumerator CarFilm()
    {
        Roll(); int mask = eye.cullingMask, all = mask | LayerMask.GetMask("Mirror"); yield return Arm("Pistol"); R.grip = 1; var pistol = S.last; yield return Build("Supercar"); var v = C; v.GetIn(); yield return Wait(.3f); R.grip = 0; yield return Wait(.1f); v.Sit(); pistol.grab.LetGo(); pistol.transform.position = pistol.rb.position = L.Palm; L.grip = 1; pistol.grab.Take(L); yield return Wait(.2f); v.Window(); yield return Wait(1.5f);
        var mid = Outdoors.Middle; mid.y = 0; Vector3 Out(float a) => new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var crowd = Walker.All.Where(q => !q.body && !q.inner).ToList(); var c0 = crowd[0].Chest - mid; c0.y = 0; float ring = c0.magnitude - 4f, a0 = 0; var f0 = Vector3.Cross(-Out(a0), Vector3.up); float sgn = Mathf.Sign(Vector3.Dot(f0, new Vector3(-Mathf.Sin(a0), 0, Mathf.Cos(a0)))); float[] ahead = { .15f, .27f, .38f, .49f, .60f, .71f }; for (int k = 0; k < crowd.Count && k < ahead.Length; k++) { crowd[k].angle = a0 + sgn * ahead[k]; crowd[k].way = k % 2 == 0 ? 1 : -1; }
        v.rb.position = mid + Out(a0) * ring + Vector3.up * .25f; v.rb.rotation = Quaternion.LookRotation(f0); v.transform.SetPositionAndRotation(v.rb.position, v.rb.rotation); yield return Wait(.5f); var g = pistol.gun; Vector3 camAt = Vector3.one * 999; Walker t = null; float since = 0; int shot = 0; float time = 0; Debug.Log($"[Iron] film: ring {ring:0.0}, {crowd.Count} monkeys, first at {(crowd[0].Chest - v.transform.position).magnitude:0.0} m");
        Vector3 V(float x, float y, float z) => v.transform.TransformPoint(new Vector3(x, y, z)); filming = () => { eye.cullingMask = all; var aim = t ? t.body ? t.body.parts[1].rb.position : t.Chest : V(-4, .8f, 7); if ((aim - camAt).magnitude > 30) camAt = aim; camAt = Vector3.Lerp(camAt, aim, .12f); if (time < 1.9f) { filmFov = 50; return (V(-2.5f, 1.35f, 3.3f), V(-.4f, .85f, -.2f)); } if (time < 4.7f) { filmFov = 64; return (V(-1.55f, 1.75f, -1.9f), Vector3.Lerp(V(-2.6f, .7f, 4), camAt, .5f)); } if (time < 7.4f) { filmFov = 72; eye.cullingMask = mask; return (P.head.position, Vector3.Lerp(g.Muzzle + g.transform.forward * 4, camAt, .5f)); } filmFov = 52; return (V(-4.9f, 1.9f, -2.6f), V(-1.2f, .6f, 1.6f)); };
        for (; time < 9.2f; time += Time.deltaTime)
        {
            var o = v.rb.position - mid; o.y = 0; float r = o.magnitude; o.Normalize(); var fw = Vector3.Cross(-o, Vector3.up); var vel = fw * 4.6f + o * ((ring - r) * 2); v.rb.linearVelocity = new Vector3(vel.x, v.rb.linearVelocity.y, vel.z); v.rb.MoveRotation(Quaternion.LookRotation(fw)); v.rb.angularVelocity = Vector3.zero;
            since += Time.deltaTime; float Z(Walker q) => v.transform.InverseTransformPoint(q.Chest).z; if (!t || t.body && since > .4f || Z(t) < -1.5f || Z(t) > 15) { var n = crowd.Where(q => !q.body && Z(q) > .3f && Z(q) < 13 && v.transform.InverseTransformPoint(q.Chest).x < 0).OrderBy(Z).FirstOrDefault(); if (n) { t = n; since = 0; } else if (t && t.body && since > 1) t = null; } bool on = t && !t.body && Z(t) < 9; var to = t ? t.body ? t.body.parts[1].rb.position : t.Chest : V(-4, 1, 6); if (t && t.body && since > .41f) to = V(-4, 1, 6); LookAt(Vector3.Lerp(P.head.position + P.head.forward * 5, to, .15f)); var dir = (to - P.head.position).normalized; if (!t) dir = P.head.forward;
            L.tracked.position = P.head.position + dir * .42f - Vector3.up * .05f; L.transform.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(g.transform.forward, to - g.Muzzle), .7f) * L.transform.rotation; L.tracked.rotation = L.transform.rotation * Quaternion.Inverse(L.Roll); g.rounds = Mathf.Max(g.rounds, 5); int beat = (int)(time * 72) % 18; L.trigger = on && since > .12f && Vector3.Angle(g.transform.forward, to - g.Muzzle) < 5 && beat < 8 ? 1 : 0; Film(); yield return null;
        }
        shot = crowd.Count(q => q.body); Check(shot > 1, $"film: {shot} monkeys shot from the car at {v.rb.linearVelocity.magnitude:0.0} m/s"); Cut(); eye.cullingMask = mask; L.trigger = L.grip = 0; v.GetOut(); yield return Wait(.3f);
    }
    /// <summary>The big guy eats donuts next to the sidewalk until he pops.</summary>
    static IEnumerator DonutFilm()
    {
        Roll(); int mask = eye.cullingMask; var w = Walker.All.First(q => !q.inner); var o = Walker.All.First(q => q != w && !q.inner); o.angle = w.angle + .035f; yield return Meet(w, 1.5f); Outfits.Holding = true; Outfits.I.Put(Array.FindIndex(Outfits.All, x => x.file == "BigGuy")); w.doing = o.doing = Walker.Doing.Stop; var away = P.head.position - w.Chest; away.y = 0; away.Normalize(); var stand = P.transform.position; stand.y = 0; Go(stand, stand + away * 3); LookAt(P.head.position + away * 3); yield return Wait(.8f);
        Mirror.Always = true; var side = P.transform.right; var face = P.transform.forward; float t0 = Time.time; bool end = false; float e0 = 0; eye.cullingMask = mask | LayerMask.GetMask("Mirror"); filming = () => { var b = P.bones[1].position; if (!end) { float u = Mathf.SmoothStep(0, 1, (Time.time - t0) / 9); filmFov = Mathf.Lerp(40, 46, u); return (b + face * 1.75f + side * Mathf.Lerp(-.5f, .75f, u) + Vector3.up * .30f, b + Vector3.up * .10f); } filmFov = 58; return (b + side * 2.7f - face * .6f + Vector3.up * .75f, b - face * .7f - Vector3.up * .1f); };
        L.tracked.position = P.head.position + P.transform.rotation * new Vector3(-.36f, -.50f, .18f); var rot = P.transform.rotation * Quaternion.Euler(-35, -30, 0); yield return Reach(R, P.head.position + P.transform.rotation * new Vector3(.25f, -.35f, .35f), rot, .2f);
        for (int k = 0; k < 20 && Outfits.I.Farts == 0; k++)
        {
            for (int j = 0; j < 200 && !Outfits.I.Item; j++) { Film(); yield return null; } w.doing = o.doing = Walker.Doing.Stop; if (Outfits.I.Fat > .85f && !end) end = true; var d = Outfits.I.Item ? Outfits.I.Item.transform.position - R.Palm : Vector3.zero; yield return Reach(R, P.head.position + P.head.rotation * new Vector3(0, -.085f, .10f) - d, rot, .25f); yield return Wait(.10f); yield return Reach(R, P.head.position + P.transform.rotation * new Vector3(.25f, -.35f, .35f), rot, .25f); yield return Wait(.15f);
        }
        end = true; e0 = Time.time; yield return Wait(3.2f); Check(Outfits.I.Farts == 1, "film: popped"); Check(w.body && w.body.Out, "film: the monkey behind is out cold"); Cut(); Mirror.Always = false; eye.cullingMask = mask; Outfits.I.Off(); yield return Wait(.3f);
    }
    static IEnumerator FatTest()
    {
        Walker.Forget(); var w = Walker.All.First(q => !q.inner); yield return Meet(w, 1.5f); var away = P.head.position - w.Chest; away.y = 0; away.Normalize(); var stand = P.transform.position; stand.y = 0; Go(stand, stand + away * 3); Outfits.I.Put(Array.FindIndex(Outfits.All, x => x.file == "BigGuy")); yield return Wait(.5f); var f = P.bones[1].forward; var fat = typeof(Outfits).GetProperty("Fat");
        void Shot(string n) { var b = P.bones[1].position; Pic("ft_" + n, b + P.transform.right * 2.2f - f * .6f + Vector3.up * .5f, b, 40, 700, 600); }
        foreach (float k in new[] { .8f, .999f, 1f, 1.01f }) { fat.SetValue(Outfits.I, k); yield return Wait(1.4f); Shot(((int)(k * 1000 + .5f)).ToString()); var skin = P.skin; Debug.Log($"[Iron] fat {k}: weights {skin.GetBlendShapeWeight(7)}"); }
        P.skin.enabled = false; Shot("noskin"); P.skin.enabled = true; var shirt = GameObject.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude).First(r => r.name.StartsWith("Worn") && r.sharedMesh.blendShapeCount > 0); shirt.enabled = false; Shot("noshirt"); shirt.enabled = true; Debug.Log($"[Iron] shirt material {string.Join(",", shirt.sharedMaterials.Select(m => m.name + "/" + m.shader.name))}"); Outfits.I.Off();
    }
    /// <summary>Close pictures of guns as they look in the game.</summary>
    static IEnumerator GunPics()
    {
        Go(new Vector3(4, 0, -4.5f), new Vector3(4, 0, -9)); foreach (var n in new[] { "Pistol", "Rifle", "AK", "Revolver", "DrumGun", "Minigun", "LMG", "Derringer", "SawedOff", "RayPistol", "Lever", "RailGun" })
        {
            S.Load(ItemDef.Find(n)); S.AutoBuild(); yield return Wait(.1f); var w = S.last; if (w.gun) w.gun.AttachAll(); w.rb.isKinematic = true; w.transform.SetPositionAndRotation(new Vector3(0, 1.35f, -2), Quaternion.LookRotation(Vector3.left + Vector3.back * .25f)); yield return Wait(.15f); var b = new Bounds(w.transform.position, Vector3.zero); bool first = true; foreach (var r in w.GetComponentsInChildren<MeshRenderer>()) { if (!r.enabled) continue; if (first) b = r.bounds; else b.Encapsulate(r.bounds); first = false; } float size = Mathf.Max(b.size.x, b.size.y * 1.3f); Pic("gp_" + n, b.center + new Vector3(.12f, .22f, -1).normalized * size * 1.55f, b.center, 36, 1000, 760); S.Despawn(); if (w) UnityEngine.Object.Destroy(w.gameObject); yield return Wait(.05f);
        }
    }
}
