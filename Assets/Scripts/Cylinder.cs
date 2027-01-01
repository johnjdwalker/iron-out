using UnityEngine;

/// <summary>The revolver's cylinder. Every chamber is empty, loaded or fired. You load one round at a time, and a spin decides which one comes up.</summary>
public partial class Reload
{
    public static float Game = -99; public static bool Playing => Time.time - Game < .5f; public int[] cham; public int at; float turn, goal, spinFrom, spinTime = -1, spinLong = 1, openFor, said; int ticked; Transform[] brass; string news = ""; public enum Turn { None, You, Him } public Turn who; public bool Spinning => spinTime >= 0; float Step => 360f / cham.Length;
    public int Live { get { int n = 0; foreach (int c in cham) if (c == 1) n++; return n; } }
    Vector3 Cup(int i) { float a = i * Step * Mathf.Deg2Rad, r = D.name == "SnubRevolver" ? .0112f : .0125f; return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, Box(bolt.GetComponent<BuildPart>()).min.z + .0160f); }
    void BeginCylinder()
    {
        feed = Feed.Six; load = "Round"; cham = new int[D.rounds]; brass = new Transform[D.rounds]; Port = boltAt + new Vector3(-.034f, -.006f, -.03f); turn = goal = 90;
        for (int i = 0; i < cham.Length; i++) { cham[i] = 1; var b = Instantiate(Resources.Load<GameObject>("Ammo/Round"), bolt, false); b.name = "Chamber " + i; b.transform.localPosition = Cup(i); b.transform.localScale = Ammo.Small; foreach (var t in b.GetComponentsInChildren<Transform>()) t.gameObject.layer = gameObject.layer; brass[i] = b.transform; }
    }
    /// <summary>What the trigger does: the cylinder turns one place, and the hammer falls on whatever is there. True when it goes off.</summary>
    public bool Pull(Hand h)
    {
        at = (at + 1) % cham.Length; goal -= Step; bool bang = cham[at] == 1; g.rounds = Live; if (bang) cham[at] = 2; else { Sfx.Play(Snd.Empty, transform.position); h.Buzz(.35f, .04f); } Chance(h, bang); return bang;
    }
    public void Spin(Hand h, float power)
    {
        if (Spinning) return; int n = cham.Length; at = Random.Range(0, n); spinFrom = turn; float to = 90 - at * Step; goal = to + 360 * Mathf.Floor((turn - to) / 360) - 360 * Mathf.RoundToInt(Mathf.Lerp(2, 6, power)); spinTime = 0; spinLong = Mathf.Lerp(1.1f, 2.2f, power); ticked = 0; h.Buzz(.5f, .1f); Sfx.Play(Snd.Rack, transform.position, .6f, 1.5f);
        if (Live > 0 && Live < n && DummyStand.I.dummy && !DummyStand.I.dummy.Dead) { who = Turn.You; news = ""; DummyStand.I.dummy.Chatter("roulette"); } else who = Turn.None;
    }
    void TickCylinder(Hand h, Hand f, float dt)
    {
        if (who != Turn.None) Game = Time.time; g.rounds = Live; openFor = Open ? openFor + dt : 0; said -= dt; if (said < 0) news = "";
        if (h.BDown) Spin(h, .7f); var c = transform.TransformPoint(bolt.localPosition); if (!f.held && !f.dummy && (f.Fingers - c).magnitude < .085f) { var v = f.Velocity - h.Velocity; v -= transform.forward * Vector3.Dot(v, transform.forward); if (v.magnitude > .6f) Spin(h, Mathf.InverseLerp(.6f, 2.5f, v.magnitude)); }   // brush it with your other hand
        if (openFor > .5f && Mathf.Abs(Vector3.Dot(h.Spin, transform.forward)) > 8) Shut(h);   // a flick of the wrist
    }
    void Shut(Hand h) { Open = false; Sfx.Play(Snd.Click, transform.position); Sfx.Play(Snd.Snap, transform.position, .6f, 1.4f); h.Buzz(.6f, .04f); }
    /// <summary>It swings out and everything in it drops to the floor.</summary>
    void Dump() { Open = true; who = Turn.None; for (int i = 0; i < cham.Length; i++) { if (cham[i] == 0) continue; var b = Instantiate(brass[i].gameObject, brass[i].position, brass[i].rotation); b.name = "Case"; b.SetActive(true); foreach (var r in b.GetComponentsInChildren<Renderer>()) r.enabled = true; if (cham[i] == 2) b.transform.localScale = Vector3.Scale(b.transform.localScale, new Vector3(1, 1, .72f)); foreach (var t in b.GetComponentsInChildren<Transform>()) t.gameObject.layer = LayerMask.NameToLayer("Debris"); var x = b.AddComponent<CapsuleCollider>(); x.direction = 2; x.radius = .006f; x.height = .06f; var rb = b.AddComponent<Rigidbody>(); rb.mass = .01f; rb.linearVelocity = w.rb.linearVelocity - transform.forward * Random.Range(.25f, .5f) + Random.insideUnitSphere * .15f; rb.angularVelocity = Random.insideUnitSphere * 12; Destroy(b, 8); cham[i] = 0; } g.rounds = 0; }
    /// <summary>One round goes into one chamber, and the cylinder stays open for the next.</summary>
    bool Chamber() { for (int k = 1; k <= cham.Length; k++) { int i = (at + k) % cham.Length; if (cham[i] != 0) continue; cham[i] = 1; g.rounds = Live; return true; } return false; }
    public bool Full => cham != null ? System.Array.IndexOf(cham, 0) < 0 : g.rounds >= D.rounds;

    /// <summary>Who is the gun pointed at, close up?</summary>
    Turn Target() { var m = g.Muzzle; var f = transform.forward; if (PlayerLife.I.AtHead(m, f)) return Turn.You; return Physics.Raycast(m - f * .02f, f, out var hit, 1.3f, LayerMask.GetMask("Dummy"), QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<GoreDummy>() is var d && d && !d.Dead && d.PartOf(hit.collider) == GoreDummy.Head ? Turn.Him : Turn.None; }
    /// <summary>The game: your turn, his turn, until it goes off.</summary>
    void Chance(Hand h, bool bang)
    {
        if (who == Turn.None) return; var t = Target(); var d = DummyStand.I.dummy; if (!d || d.Dead) { who = Turn.None; return; } if (t == Turn.None) { if (bang) { who = Turn.None; Tell("THAT WAS THE BULLET"); } return; }
        if (bang) { who = Turn.None; if (t == Turn.Him) { Tell("HE LOST. YOU WIN!"); d.Lose(); } else Tell("YOU LOST"); return; } if (t != who) return; who = t == Turn.You ? Turn.Him : Turn.You; Tell("CLICK!"); d.Chatter(t == Turn.You ? "yourclick" : "hisclick");
    }
    void Tell(string s) { news = s; said = 1.6f; }
    string SayCylinder(string a, string b)
    {
        if (news != "" && !Open) return news; if (Open) return Full ? a + " CLOSES IT" : Live == 0 ? "PUSH IN ONE BULLET FROM YOUR BELT" : $"{Live} IN. {a} CLOSES IT"; if (Spinning) return "..."; if (who == Turn.You) return "YOUR TURN: POINT IT AT YOUR HEAD"; if (who == Turn.Him) return "HIS TURN: POINT IT AT HIS HEAD"; if (Live == 0) return a + " OPENS IT"; return Live < cham.Length && System.Array.IndexOf(cham, 2) < 0 ? b + " SPINS IT" : "";
    }
    void DrawCylinder()
    {
        if (Spinning) { spinTime += Time.deltaTime; float u = Mathf.Clamp01(spinTime / spinLong), e = 1 - (1 - u) * (1 - u) * (1 - u); turn = Mathf.Lerp(spinFrom, goal, e); int n = (int)((spinFrom - turn) / Step); if (n != ticked) { ticked = n; Sfx.Play(Snd.Tap, transform.position, .35f, 2.1f); if (w.grab.main) w.grab.main.Buzz(.15f, .01f); } if (u >= 1) { spinTime = -1; turn = goal; Sfx.Play(Snd.Click, transform.position, .7f, 1.2f); } }
        else turn = Mathf.MoveTowards(turn, goal, Time.deltaTime * 620); bolt.localRotation = Quaternion.Euler(0, 0, turn); for (int i = 0; i < brass.Length; i++) { bool on = cham[i] != 0 && open > .1f; if (brass[i].gameObject.activeSelf != on) brass[i].gameObject.SetActive(on); }   // closed, you can't see where the bullet is
    }
}

public partial class GoreDummy
{
    /// <summary>He lost at roulette: one through the head, at no distance at all.</summary>
    public void Lose() { hp = 0; drain = 0; Die(); Changed?.Invoke(); }
}
