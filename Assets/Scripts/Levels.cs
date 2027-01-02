using UnityEngine;

/// <summary>Build points and your level. Everything you build gives points, and the levels go up to 300.</summary>
public class Levels : MonoBehaviour
{
    public const int Most = 300; public static Levels I; public Sign board; Sign pop; float show; static int points = -1;
    public static int Points { get { if (points < 0) points = PlayerPrefs.GetInt("build.points", 0); return points; } set { points = Mathf.Max(0, value); PlayerPrefs.SetInt("build.points", points); PlayerPrefs.Save(); } }
    /// <summary>All the points you need to be at this level. Each level takes a little more than the one before.</summary>
    public static int Needed(int level) { int n = Mathf.Clamp(level, 1, Most) - 1; return n * 20 + n * (n - 1); }
    public static int Level { get { int lo = 1, hi = Most; while (lo < hi) { int m = (lo + hi + 1) / 2; if (Needed(m) <= Points) lo = m; else hi = m - 1; } return lo; } }
    /// <summary>What a build is worth: every part, weld and wire counts. Letting the machine build it gives a quarter.</summary>
    public static int Worth(ItemDef d, bool machine) { int n = 10 + d.wires.Length / 2 * 5; foreach (var p in d.parts) n += 10 + p.Welds * 3 + (p.hot ? 10 : 0); return machine ? Mathf.Max(5, n / 4) : n; }
    public static string Line => Level >= Most ? $"LEVEL {Most}   MAX!" : $"LEVEL {Level}   {Points - Needed(Level)} / {Needed(Level + 1) - Needed(Level)} POINTS";
    void Awake() { I = this; Words(); }
    void Words() { if (board) board.Text = $"LEVEL {Level}\n" + (Level >= Most ? "MAX LEVEL!" : $"{Points - Needed(Level)} / {Needed(Level + 1) - Needed(Level)}\nBUILD POINTS"); }
    public static void Add(int n, string why) { int was = Level; Points += n; int now = Level; if (!I) return; I.Words(); var at = PlayerBody.I ? PlayerBody.I.head.position : Vector3.zero; Sfx.Play(now > was ? Snd.LevelUp : Snd.Coin, at, .8f); I.Pop(now > was ? $"LEVEL {now}!\n+{n} BUILD POINTS" : $"+{n} BUILD POINTS", now > was); }
    void Pop(string s, bool up) { if (!pop) pop = Sign.Make(transform, Vector3.zero, Quaternion.identity, .045f, Color.white, ""); pop.Text = s; pop.Color = up ? new Color(.5f, 1, .6f) : new Color(1, .82f, .3f); pop.gameObject.SetActive(true); show = up ? 3.2f : 2; Put(1); }
    void Put(float k) { var h = PlayerBody.I.head; var at = h.position + h.forward * .9f + h.up * .16f; pop.transform.position = Vector3.Lerp(pop.transform.position, at, k); pop.transform.rotation = Quaternion.LookRotation(pop.transform.position - h.position, Vector3.up); }
    void LateUpdate() { if (show <= 0) return; show -= Time.deltaTime; if (show <= 0) { pop.gameObject.SetActive(false); return; } Put(Vehicle.Mine ? 1 : 1 - Mathf.Exp(-Time.deltaTime * 6)); }
}
