using System.Collections.Generic;
using UnityEngine;

/// <summary>A monkey out on the sidewalk. He walks on his knuckles, one hand after the other, and each hand stays where he put it until he lifts it again. The moment something hits him, a real one takes his place.</summary>
public class Walker : MonoBehaviour
{
    public enum Doing { Walk, Stop, Wave, Scared, Duck, Flee } public static readonly List<Walker> All = new List<Walker>();
    public SkinnedMeshRenderer skin; public Transform[] bones; public Collider[] shapes; public int[] shapePart; public Renderer[] extras; public Doing doing; public float angle, lane = 47, way = 1, speed = .8f; public bool inner; public int Plants { get; private set; } public float Slip { get; private set; }
    float left, pace, phase, drop = .10f, lean = 14, aimed, robbed = -99, hello = -99, tired, off, shake, handAt; bool given, shouted; Transform token; readonly Vector3[] wrist = new Vector3[2], from = new Vector3[2], to = new Vector3[2]; readonly Quaternion[] palm = { Quaternion.identity, Quaternion.identity }; readonly bool[] down = new bool[2]; Quaternion yaw = Quaternion.identity; float follow; Vector3 root; AudioSource voice; Sign words; float wordsLeft, pitch; string next; float nextIn; public GoreDummy body; float gone; public string Saying => wordsLeft > 0 ? words.Text.Replace("\n", " ") : "";
    static Vector3 You => PlayerBody.I.head.position; static readonly Vector3 Pivot = new Vector3(0, .62f, 0); const float Ground = .12f; public bool Here => skin.enabled; public Vector3 Chest => bones[1].position; public Vector3 HeadAt => bones[2].position + Vector3.up * .18f;
    void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this);
    void Start() { pitch = Random.Range(.9f, 1.22f); pace = speed; phase = Random.value; left = Random.Range(5, 20f); Snap(); }
    Vector3 Spot(float a, float r) => Outdoors.Middle + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r + Vector3.up * Ground; Vector3 Ahead => new Vector3(-Mathf.Sin(angle), 0, Mathf.Cos(angle)) * way;
    void Snap() { root = Spot(angle, lane); yaw = Quaternion.LookRotation(Ahead); for (int i = 0; i < 2; i++) { wrist[i] = from[i] = to[i] = Flat(i, 0); palm[i] = yaw; down[i] = true; } Pose(); }
    Vector3 Flat(int i, float ahead) { var w = PlayerBody.Rest[i == 0 ? 5 : 8]; return root + yaw * new Vector3(w.x * .80f, w.y, w.z + .05f + ahead); }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f); var o = Outdoors.I; bool seen = !o || o.ShowsOut; if (body) { Away(dt); return; } skin.forceRenderingOff = !seen; foreach (var e in extras) e.forceRenderingOff = !seen; if (!seen || dt <= 0 || !PlayerBody.I) return; float far = (You - root).magnitude;
        Decide(dt, far); Move(dt); Pose(); Speak(dt); Cars();
    }
    // ------------------------------------------------------------ what he does
    void Decide(float dt, float far)
    {
        left -= dt; tired -= dt; if (next != null && (nextIn -= dt) <= 0) { Say(next); next = null; }
        bool gun = Pointed(far); aimed = gun ? Mathf.Min(.7f, aimed + dt) : Mathf.Max(0, aimed - dt * .5f);
        switch (doing)
        {
            case Doing.Walk: if (aimed > .22f) { Scare(); break; } if (far < 4.2f && Time.time - hello > 45 && !Armed) { hello = Time.time; Set(Doing.Wave, 3.2f); Say("hey"); } else if (left <= 0) Set(Doing.Stop, Random.Range(1.5f, 4)); break;
            case Doing.Stop: case Doing.Wave: if (aimed > .22f) Scare(); else if (left <= 0) Set(Doing.Walk, Random.Range(8, 30f)); break;
            case Doing.Scared: if (aimed > .1f) left = Mathf.Max(left, 1.2f); handAt += dt; if (!given && handAt > 1.9f && far < 7) Give(); if (left <= 0) { Set(Doing.Flee, 7); way = Vector3.Dot(Ahead, root - You) > 0 ? way : -way; } break;
            case Doing.Duck: if (left <= 0) { Set(Doing.Flee, Random.Range(6, 11f)); way = Vector3.Dot(Ahead, root - You) > 0 ? way : -way; } break;
            case Doing.Flee: if (left <= 0) Set(Doing.Walk, Random.Range(10, 30f)); break;
        }
    }
    void Set(Doing d, float time) { if (doing != d) follow = 0; doing = d; left = time; }
    static Gun InHand(Hand h) => h && h.held ? h.held.GetComponent<Gun>() : null; static bool Armed => InHand(PlayerBody.I.left) || InHand(PlayerBody.I.right);
    bool Pointed(float far) { if (far > 14) return false; foreach (var h in PlayerBody.Hands) { var g = InHand(h); if (!g) continue; var d = Chest + Vector3.up * .15f - g.Muzzle; float along = Vector3.Dot(d, g.transform.forward); if (along > .1f && (d - g.transform.forward * along).magnitude < .34f + along * .03f && !Physics.Linecast(g.Muzzle, g.Muzzle + d * .9f, 1, QueryTriggerInteraction.Ignore)) return true; } return false; }
    void Scare() { Set(Doing.Scared, 3); handAt = 0; given = Time.time - robbed < 60; shake = 1; Say("scared"); }
    /// <summary>He hands over his build points: a gold coin comes out of his hand and flies to you.</summary>
    void Give() { given = true; robbed = Time.time; int n = Random.Range(3, 9) * 5; Say("robbed"); var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(c.GetComponent<Collider>()); c.name = "Build points"; c.transform.localScale = new Vector3(.11f, .008f, .11f); c.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Coin"); c.AddComponent<Coin>().Go(wrist[0] + yaw * new Vector3(0, .10f, .10f), n); }
    /// <summary>Something loud and bad happened here. Whoever sees it shouts, and everyone close by ducks.</summary>
    public static void Alarm(Vector3 at, Walker not = null)
    {
        Walker who = null; float bd = 32; foreach (var w in All) { if (w == not || w.body) continue; float d = (w.root - at).magnitude; if (d < bd) { bd = d; who = w; } } if (!who) return; bool fresh = Time.time > quietTill; if (fresh) { quietTill = Time.time + 14; who.Say("duck", .35f); }
        foreach (var w in All) if (w != not && !w.body && (w.root - at).magnitude < 42 && w.doing != Doing.Duck) { float wait = w == who ? 1.1f : .5f + (w.root - who.root).magnitude / 30; w.StartCoroutine(w.Drop(wait)); }
    }
    static float quietTill; public static void Forget() => quietTill = 0; System.Collections.IEnumerator Drop(float wait) { yield return new WaitForSeconds(wait); if (!body) { Set(Doing.Duck, Random.Range(4.5f, 7.5f)); shake = 1; } }

    // ------------------------------------------------------------ walking
    void Move(float dt)
    {
        bool go = doing is Doing.Walk or Doing.Flee; float want = !go ? 0 : doing == Doing.Flee ? 2.5f : speed; pace = Mathf.MoveTowards(pace, want, dt * (want > pace ? 2.2f : 3.5f)); float r = lane; off = Mathf.MoveTowards(off, 0, dt * .25f);
        foreach (var w in All) if (w != this && !w.body && w.inner == inner) { var d = w.root - root; if (d.sqrMagnitude < 4 && Vector3.Dot(d, Ahead) > 0 && Mathf.Abs(w.lane + w.off - lane - off) < .8f) { off = Mathf.Clamp(off + Mathf.Sign(lane + off - w.lane - w.off + (way > 0 ? .01f : -.01f)) * dt * .9f, -.4f, .4f); if (Vector3.Dot(w.Ahead, Ahead) > 0) pace = Mathf.Min(pace, w.pace * .9f); } }
        angle += way * pace * dt / r; if (!inner) { float a = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, 180)); if (a < 11 && Mathf.Sign(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, 180)) == Mathf.Sign(way)) way = -way; }   // the sidewalk is open where your driveway is
        root = Spot(angle, r + off); var face = Ahead; if (doing is Doing.Wave or Doing.Scared) { face = You - root; face.y = 0; } float turn = Quaternion.Angle(yaw, Quaternion.LookRotation(face)); yaw = Quaternion.RotateTowards(yaw, Quaternion.LookRotation(face), (doing == Doing.Flee ? 340 : 200) * dt * Mathf.Clamp01(turn / 25 + .15f)); bool stepping = pace > .05f || turn > 12 && doing is Doing.Wave or Doing.Walk;
        bool low = doing is Doing.Scared or Doing.Duck; float run = Mathf.Clamp01((pace - .8f) / 1.7f), reach = pace < .05f ? 0 : Mathf.Lerp(.20f, .33f, Mathf.Max(run, Mathf.Clamp01(pace))) , duty = Mathf.Lerp(.60f, .50f, run), f = pace < .05f ? 1.1f : pace * duty / (2 * reach); if (stepping || phase % .5f > .03f && !low) phase = Mathf.Repeat(phase + f * dt, 1);
        drop = Mathf.Lerp(drop, low ? .315f : pace > .05f ? Mathf.Lerp(.085f, .13f, run) : .055f, 1 - Mathf.Exp(-dt * 9)); lean = Mathf.Lerp(lean, doing == Doing.Duck ? 40 : doing == Doing.Scared ? -4 : pace > .05f ? Mathf.Lerp(13, 27, run) : 7, 1 - Mathf.Exp(-dt * 7)); shake = Mathf.MoveTowards(shake, low ? 1 : 0, dt); follow = Mathf.MoveTowards(follow, 1, dt * 2.2f);
        for (int i = 0; i < 2; i++)
        {
            if (Free(i, out var hp, out var hr)) { float k = 1 - Mathf.Exp(-dt * 11); wrist[i] = Vector3.Lerp(wrist[i], hp, k); palm[i] = Quaternion.Slerp(palm[i], hr, k); down[i] = false; from[i] = wrist[i]; continue; }
            float u = Mathf.Repeat(phase + i * .5f, 1);
            if (u < duty) { if (!down[i]) { down[i] = true; to[i] = Flat(i, reach); to[i].y = root.y + PlayerBody.Rest[5].y; Plants++; } if (follow >= 1) Slip = Mathf.Max(Slip, (wrist[i] - to[i]).magnitude * (u > .08f && pace > .3f ? 1 : 0)); wrist[i] = Vector3.Lerp(wrist[i], to[i], 1 - Mathf.Exp(-dt * 40)); palm[i] = Quaternion.Slerp(palm[i], yaw, 1 - Mathf.Exp(-dt * 30)); }
            else { if (down[i]) { down[i] = false; from[i] = wrist[i]; } float s = (u - duty) / (1 - duty), e = Mathf.SmoothStep(0, 1, s); var goal = Flat(i, reach + pace * (1 - s) * (1 - duty) / Mathf.Max(f, .1f)); goal.y = root.y + PlayerBody.Rest[5].y; wrist[i] = Vector3.Lerp(from[i], goal, e) + Vector3.up * (Mathf.Sin(s * Mathf.PI) * Mathf.Lerp(.085f, .15f, run)); palm[i] = yaw * Quaternion.Euler(Mathf.Sin(s * Mathf.PI) * 48, 0, 0); }   // the fingers hang down while the hand swings through
        }
    }
    /// <summary>A hand that is busy with something other than walking: up in the air, over his head, waving or holding out points.</summary>
    bool Free(int i, out Vector3 at, out Quaternion rot)
    {
        float s = i == 0 ? 1 : -1, t = Time.time; var b = root + Vector3.down * drop; var tremble = new Vector3(Mathf.Sin(t * 41 + i), Mathf.Sin(t * 37 + i * 2), Mathf.Sin(t * 43)) * .007f * shake; at = default; rot = yaw;
        if (doing == Doing.Scared) { bool give = i == 0 && handAt > 1.3f && handAt < 3.4f && Time.time - robbed < 3.4f || i == 0 && !given && handAt > 1.3f; at = b + yaw * (give ? new Vector3(.17f, .87f, .47f) : new Vector3(s * .36f, 1.28f, .13f)) + tremble; rot = yaw * (give ? Quaternion.Euler(0, 0, 180) : Quaternion.Euler(-88, 0, s * 8)); return true; }
        if (doing == Doing.Duck) { at = bones[2].position + yaw * (Quaternion.Euler(lean, 0, 0) * new Vector3(s * .155f, .235f, -.05f)) + tremble; rot = yaw * Quaternion.Euler(18, s * -58, s * -18); return true; }
        if (doing == Doing.Wave && i == 0 && left < 2.9f && left > .5f) { at = b + yaw * new Vector3(.40f + Mathf.Sin(t * 9) * .07f, 1.25f, .10f); rot = yaw * Quaternion.Euler(-86, 0, 0) * Quaternion.Euler(0, Mathf.Sin(t * 9) * -16, 0); return true; }
        return false;
    }
    void Pose()
    {
        float run = Mathf.Clamp01(pace), a = phase * 2 * Mathf.PI, bob = Mathf.Cos(a * 2 - 1.9f) * .017f * run, roll = Mathf.Sin(a + .4f) * 4.5f * run, twist = Mathf.Cos(a) * 9 * run; var b = root + Vector3.up * (bob - drop) + yaw * new Vector3(Mathf.Sin(a + .4f) * -.022f * run, 0, 0); var q = yaw * Quaternion.Euler(lean, twist * -.35f, roll); var qc = q * Quaternion.Euler(lean * .15f, twist, -roll * .4f);
        bones[0].SetPositionAndRotation(b + yaw * Pivot + q * (PlayerBody.Rest[0] - Pivot), q); var chest = b + yaw * Pivot + q * (PlayerBody.Rest[1] - Pivot); bones[1].SetPositionAndRotation(chest, qc); var look = yaw * Quaternion.Euler(doing == Doing.Duck ? 42 : lean * .25f, doing == Doing.Stop ? Mathf.Sin(Time.time * .9f + pitch * 50) * 48 : 0, 0); if (doing is Doing.Scared or Doing.Wave) { var d = You - bones[2].position; if (d.sqrMagnitude > .01f) look = Quaternion.RotateTowards(qc, Quaternion.LookRotation(d), 55); }
        bones[2].SetPositionAndRotation(chest + qc * (PlayerBody.Rest[2] - PlayerBody.Rest[1]), Quaternion.Slerp(bones[2].rotation, look, 1 - Mathf.Exp(-Time.deltaTime * 9))); for (int i = 0; i < 2; i++) Arm(i, chest, qc);
    }
    void Arm(int i, Vector3 chest, Quaternion qc)
    {
        int b = 3 + i * 3; float side = i == 0 ? 1 : -1; var R = PlayerBody.Rest; var s = chest + qc * (R[b] - R[1]); float L1 = (R[b + 1] - R[b]).magnitude, L2 = (R[b + 2] - R[b + 1]).magnitude; var w = wrist[i]; var d = w - s; if (d.magnitude > (L1 + L2) * 1.03f) { w = s + d.normalized * (L1 + L2) * 1.03f; d = w - s; } float D = Mathf.Max(d.magnitude, .12f); var n = d / D; bool up = d.y > 0; var pole = Vector3.ProjectOnPlane(yaw * (up ? new Vector3(side, -.6f, -.1f) : new Vector3(side * .55f, -.1f, -1)), n).normalized;
        Vector3 e; if (D >= L1 + L2 - .002f) e = s + n * D * L1 / (L1 + L2); else { float a = (L1 * L1 - L2 * L2 + D * D) / (2 * D); e = s + n * a + pole * Mathf.Sqrt(Mathf.Max(0, L1 * L1 - a * a)); } Quaternion Look(Vector3 v, Vector3 p) => Quaternion.LookRotation(v, Vector3.ProjectOnPlane(p, v)); var rp = new Vector3(side * .2f, 0, -1); var hp = Vector3.Slerp(pole, palm[i] * rp, .5f);
        bones[b].SetPositionAndRotation(s, Look(e - s, pole) * Quaternion.Inverse(Look(R[b + 1] - R[b], rp))); bones[b + 1].SetPositionAndRotation(e, Look(w - e, hp) * Quaternion.Inverse(Look(R[b + 2] - R[b + 1], rp))); bones[b + 2].SetPositionAndRotation(w, palm[i]);
    }

    // ------------------------------------------------------------ talking
    public void Say(string kind, float wait) { next = kind; nextIn = wait; }
    public void Say(string kind)
    {
        if (!GoreDummy.Pick(kind, out var id, out var text)) return; if (!voice) { var g = new GameObject("Voice"); g.transform.SetParent(bones[2], false); voice = g.AddComponent<AudioSource>(); voice.spatialBlend = .9f; voice.minDistance = 2.2f; voice.maxDistance = 60; voice.playOnAwake = false; words = Sign.Make(transform, Vector3.zero, Quaternion.identity, .06f, Color.white, ""); }
        GoreDummy.Spoke?.Invoke(id); var c = Resources.Load<AudioClip>("Voice/" + id); voice.Stop(); voice.clip = c; voice.pitch = pitch; voice.Play(); wordsLeft = (c ? c.length / pitch : 2) + .7f; words.gameObject.SetActive(true); words.Text = Shop.Wrap(text, 24).Trim(); words.Color = kind == "hey" ? Color.white : new Color(1, .75f, .35f); Said = kind;
    }
    public string Said { get; private set; } = ""; void Speak(float dt) { if (wordsLeft <= 0 || !words) return; var h = HeadAt + Vector3.up * .30f; var d = Vector3.ProjectOnPlane(h - You, Vector3.up); float size = Mathf.Clamp(d.magnitude / 3.5f, 1, 4); words.transform.localScale = Vector3.one * size; words.transform.SetPositionAndRotation(h + Vector3.up * size * .06f, d.sqrMagnitude > .001f ? Quaternion.LookRotation(d) : yaw); if ((wordsLeft -= dt) <= 0) words.gameObject.SetActive(false); }

    // ------------------------------------------------------------ getting hurt
    public int PartOf(Collider c) { for (int k = 0; k < shapes.Length; k++) if (shapes[k] == c) return shapePart[k]; return 1; }
    /// <summary>The real dummy at this collider. A monkey from the sidewalk turns into one.</summary>
    public static GoreDummy Real(Collider c, out int part) { var d = c.GetComponentInParent<GoreDummy>(); if (d) { part = d.PartOf(c); return d; } var w = c.GetComponentInParent<Walker>(); if (!w || w.body) { part = -1; return null; } part = w.PartOf(c); return w.Become(); }
    static GoreDummy spare; static readonly List<Walker> bodies = new List<Walker>();
    /// <summary>One is always made ahead of time, so there is no stutter when you hit somebody.</summary>
    public static void Spare() { if (spare || !DummyStand.I) return; spare = Instantiate(DummyStand.I.prefab, new Vector3(70, 1, -90), Quaternion.identity); spare.name = "Sidewalk monkey"; spare.Street = true; spare.gameObject.SetActive(false); }
    public GoreDummy Become()
    {
        if (body) return body; Spare(); while (bodies.Count > 2) bodies[0].Return(); body = spare; spare = null; body.hp = 55; body.Arrive(root, yaw, bones, skin.sharedMaterial, pitch); bodies.Add(this); gone = 0; skin.enabled = false; foreach (var e in extras) e.enabled = false; foreach (var s in shapes) s.enabled = false; if (words) words.gameObject.SetActive(false); wordsLeft = 0; if (voice) voice.Stop(); Hats(true); StartCoroutine(Later()); Physics.SyncTransforms(); return body;
    }
    System.Collections.IEnumerator Later() { yield return new WaitForSeconds(1.2f); Spare(); }
    /// <summary>What he wears goes along with the real one.</summary>
    void Hats(bool on)
    {
        if (!on) return; foreach (var e in extras) { if (!e.name.StartsWith("Wear")) continue; string n = e.name.Substring(5);
            if (e is SkinnedMeshRenderer s) { int k = System.Array.IndexOf(bones, s.bones[0]); Cloth.Wear(body.parts[k].rb.transform, s.sharedMesh, s.sharedMaterials, -PlayerBody.Rest[k], Quaternion.identity, n); continue; }
            int b = System.Array.IndexOf(bones, e.transform.parent); if (b >= 0) Cloth.Wear(body.parts[b].rb.transform, e.GetComponent<MeshFilter>().sharedMesh, e.sharedMaterials, e.transform.localPosition, e.transform.localRotation, n); }
    }
    void Away(float dt) { gone += dt; if (!body) { Return(); return; } float far = (You - body.parts[1].rb.position).magnitude; bool held = PlayerBody.I.left.dummy == body || PlayerBody.I.right.dummy == body; if (!held && (gone > 25 && far > 32 || gone > 150 && far > 12)) Return(); }
    /// <summary>After a while somebody new walks in, somewhere you can't see.</summary>
    public void Return()
    {
        if (body) body.CleanUp(); body = null; bodies.Remove(this); skin.enabled = true; foreach (var e in extras) e.enabled = true; foreach (var s in shapes) s.enabled = true; var p = You - Outdoors.Middle; float best = -1, at = angle; for (int k = 0; k < 8; k++) { float a = Random.Range(-Mathf.PI * .92f, Mathf.PI * .92f); float d = (Spot(a, lane) - You).magnitude; if (d > best) { best = d; at = a; } } angle = at; doing = Doing.Walk; left = Random.Range(8, 25f); aimed = 0; off = 0; robbed = hello = -99; Snap();
    }
    /// <summary>A car or plane that is about to run into him.</summary>
    void Cars()
    {
        foreach (var v in Vehicle.All) { if (!v || (v.transform.position - root).sqrMagnitude > 64) continue; var vel = v.rb.linearVelocity; float s = vel.magnitude; if (s < 1.5f) continue; if (!v.Touches(Chest, .30f + s * .035f) && !v.Touches(bones[0].position, .30f + s * .035f)) continue; var rel = Chest - v.transform.position; if (Vector3.Dot(rel, vel) < 0) continue; Struck(shapes[0], Chest - vel.normalized * .15f, vel, s); return; }
        foreach (var v in Vehicle.All) if (v && v.rb.linearVelocity.magnitude > 4 && doing is Doing.Walk or Doing.Stop && (v.transform.position - root).magnitude < 9) { var vel = v.rb.linearVelocity; var d = root - v.transform.position; if (Vector3.Dot(d.normalized, vel.normalized) > .93f) { Set(Doing.Flee, 3); if (Time.time - robbed > 2) Say("car"); } }
    }
    public void Struck(Collider c, Vector3 at, Vector3 vel, float v) { int p = PartOf(c); var g = Become(); Vehicle.Ram(g, p, at, vel, v); if (v > 6) Alarm(at, this); }
}

/// <summary>Build points on their way to you.</summary>
public class Coin : MonoBehaviour
{
    Vector3 from; int worth; float t; public void Go(Vector3 at, int n) { from = at; worth = n; transform.position = at; Sfx.Play(Snd.Coin, at, .7f); }
    void Update() { t += Time.deltaTime; transform.Rotate(0, 0, 420 * Time.deltaTime, Space.Self); var you = PlayerBody.I.head.position + Vector3.down * .25f; float u = Mathf.Clamp01((t - .9f) / .7f); transform.position = Vector3.Lerp(from + Vector3.up * Mathf.Min(t, .5f) * .12f, you, u * u); transform.rotation = Quaternion.Euler(90, t * 300, 0); if (u >= 1) { Levels.Add(worth, "ROBBED"); Destroy(gameObject); } }
}
