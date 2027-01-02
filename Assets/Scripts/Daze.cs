using System.Collections.Generic;
using UnityEngine;

/// <summary>Getting knocked out: enough hard hits to the head and he drops, sleeps it off, and gets back up where he lies.</summary>
public partial class GoreDummy
{
    public static readonly List<GoreDummy> Everyone = new List<GoreDummy>(); void OnEnable() => Everyone.Add(this); void OnDisable() => Everyone.Remove(this);
    /// <summary>One of the monkeys from outside.</summary>
    [System.NonSerialized] public bool Street; float daze, outLeft, stars, floorY = -99; public bool Out => outLeft > 0; public int Knockouts { get; private set; } float voicePitch = 1; Vector3 flee; float fleeing;
    public static GoreDummy Nearest(Vector3 p) { GoreDummy best = DummyStand.I ? DummyStand.I.dummy : null; float bd = best ? (best.parts[Chest].rb.position - p).sqrMagnitude : 1e9f; foreach (var g in Everyone) { if (!g.ready) continue; float d = (g.parts[Chest].rb.position - p).sqrMagnitude; if (d < bd) { bd = d; best = g; } } return best; }
    public void KnockOut(float seconds)
    {
        if (Dead || Halved) return; if (kind == Kind.Frozen) { kind = Kind.Normal; parts[Pelvis].rb.isKinematic = false; } if (!Out) { Knockouts++; Sfx.Play(Snd.Tap, parts[Head].rb.position, 1, .6f); } outLeft = Mathf.Max(outLeft, seconds); muscle = 0; daze = 0; swing = -1; fleeing = 0; Hush(); lastHit = "KNOCKED OUT"; foreach (var p in parts) if (!p.rb.isKinematic) p.rb.WakeUp(); Changed?.Invoke();
    }
    void Dazed(Harm harm, int part, float damage) { if (part != Head || harm != Harm.Fist && harm != Harm.Blunt || Dead || kind == Kind.Frozen) return; daze += damage; if (daze > 46 || harm == Harm.Blunt && damage > 30) KnockOut(Random.Range(7f, 10f)); }
    void Sleep(float dt)
    {
        daze = Mathf.Max(0, daze - dt * 5); if (Dead || !Out) return; var h = parts[Head].rb.position; if ((stars -= dt) <= 0) { stars = .09f; float a = Time.time * 5; Fx.I.Puff(h + new Vector3(Mathf.Cos(a) * .17f, .20f, Mathf.Sin(a) * .17f), Vector3.zero, new Color(2.2f, 1.7f, .3f), .035f, .35f); } if ((outLeft -= dt) > 0) return;
        outLeft = 0; muscle = .05f; hurtBefore = true; quiet = 1; lastHit = "WAKING UP"; var p = parts[Pelvis].rb.position; if (new Vector2(p.x - home.x, p.z - home.z).magnitude > .9f || Street) { float y = Street ? floorY : 0; home = new Vector3(p.x, y + .47f, p.z); } Changed?.Invoke();
    }
    /// <summary>Takes the place of a sidewalk monkey, in exactly the pose he was in.</summary>
    public void Arrive(Vector3 floor, Quaternion rot, Transform[] pose, Material fur, float voice)
    {
        transform.SetPositionAndRotation(floor, rot); for (int i = 0; i < parts.Length; i++) parts[i].rb.transform.SetPositionAndRotation(floor + rot * PlayerBody.Rest[i], rot); gameObject.SetActive(true); Setup(); floorY = floor.y; voicePitch = voice; skin.sharedMaterial = fur; home = floor + rot * PlayerBody.Rest[0]; homeRot = rot;
        for (int i = 0; i < parts.Length; i++) { var r = parts[i].rb; Heavy(r, i <= Chest ? 1 : i == Head ? .08f : .03f); r.transform.SetPositionAndRotation(pose[i].position, pose[i].rotation); r.position = pose[i].position; r.rotation = pose[i].rotation; r.linearVelocity = r.angularVelocity = Vector3.zero; } muscle = .6f; quiet = 3;
    }
    /// <summary>A street monkey that is hurt but can still move gets away from you.</summary>
    void Panic(float dt)
    {
        if (!Street || Dead || Out || Halved || muscle < .5f || parts[3].held + parts[6].held + parts[1].held + parts[0].held + parts[2].held > 0) { Gait(0, dt, Vector3.zero); return; } var you = PlayerBody.I.head.position; var d = home - you; d.y = 0; if (d.magnitude > 24) { Gait(0, dt, Vector3.zero); return; } if (fleeing <= 0) { var c = home - Outdoors.Middle; c.y = 0; var t = Vector3.Cross(Vector3.up, c.normalized); flee = Vector3.Dot(t, d) > 0 ? t : -t; } fleeing += dt; if (fleeing < .8f) return;
        { var c = home - Outdoors.Middle; c.y = 0; flee = Vector3.Cross(Vector3.up, c.normalized) * Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, c.normalized), flee)); } var w = Way(flee); if (w == Vector3.zero) { flee = -flee; return; } var off = parts[0].rb.position - home; off.y = 0; if (off.magnitude > .35f) home += off * dt * 4; home += w * (1.25f * muscle * dt); Gait(1.25f, dt, w);
    }
    float step; /// <summary>Knuckle-walking for the one that is made of real parts: the body leans and rocks over the hand that is down, and the other arm swings through with a bent elbow.</summary>
    void Gait(float v, float dt, Vector3 way)
    {
        if (v <= 0) { if (step != 0) { step = 0; for (int a = 3; a <= 6; a += 3) { Bend(a, 0); Bend(a + 1, 0); } } return; } step += dt * (v * 5.2f + 1.5f); home.y = (Street ? floorY : baseY - .47f) + .47f - .05f + Mathf.Cos(step * 2) * .015f; if (way != Vector3.zero) homeRot = Quaternion.RotateTowards(homeRot, Quaternion.LookRotation(way) * Quaternion.Euler(14, Mathf.Cos(step) * 7, Mathf.Sin(step) * 6), 240 * dt * muscle);
        for (int a = 3; a <= 6; a += 3) { Stride(step + (a == 3 ? 0 : Mathf.PI), out float sh, out float el); Bend(a, sh); Bend(a + 1, el); }
    }
    /// <summary>Shoulder and elbow through one step: back along the ground with a straight arm, then forward through the air with a bent one.</summary>
    static void Stride(float s, out float shoulder, out float elbow) { float u = Mathf.Repeat(s / (2 * Mathf.PI), 1); if (u < .58f) { float k = u / .58f; shoulder = Mathf.Lerp(-40, 14, k); elbow = -6 - 8 * Mathf.Sin(k * Mathf.PI); } else { float k = Mathf.SmoothStep(0, 1, (u - .58f) / .42f); shoulder = Mathf.Lerp(14, -40, k) + 10 * Mathf.Sin(k * Mathf.PI); elbow = -6 - 62 * Mathf.Sin(k * Mathf.PI); } }
}
