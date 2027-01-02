using System.Collections.Generic;
using UnityEngine;

/// <summary>The dummy talks. He says hey when he sees you, cusses when you hurt him, and never says another word once he is dead.</summary>
public partial class GoreDummy
{
    public static System.Action<string> Spoke; static Dictionary<string, List<(string id, string text)>> book; static string lastLine; AudioSource voice; Sign words; float wordsLeft, quiet = 1.2f, sawAt = -99, cussAt = -99; float health = 100; int gone; bool hurtBefore;
    /// <summary>What he says right now, or nothing.</summary>
    public string Saying => wordsLeft > 0 ? saying : ""; string saying = ""; public string LastKind { get; private set; } = ""; public int Lines { get; private set; }
    public bool CanTalk => !Dead && !Out && !headGone && !headOff && !headOpen && !Halved && !parts[Chest].cut;
    static void Read() { book = new Dictionary<string, List<(string, string)>>(); foreach (var l in Resources.Load<TextAsset>("Voice/lines").text.Split('\n')) { var p = l.Trim().Split('|'); if (p.Length < 2) continue; var k = p[0].TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'); if (!book.TryGetValue(k, out var v)) book[k] = v = new List<(string, string)>(); v.Add((p[0], p[1])); } }
    /// <summary>He says one of the lines of this kind, never the same one twice in a row.</summary>
    public void Chatter(string kind) { if (CanTalk && Pick(kind, out var id, out var text)) Say(kind, id, text); }
    public static bool Pick(string kind, out string id, out string text) { id = text = ""; if (book == null) Read(); if (!book.TryGetValue(kind, out var all)) return false; var l = all[Random.Range(0, all.Count)]; for (int k = 0; k < 9 && l.id == lastLine && all.Count > 1; k++) l = all[Random.Range(0, all.Count)]; lastLine = id = l.id; text = l.text; return true; }
    void Say(string kind, string id, string text)
    {
        var head = parts[Head].rb.transform; if (!voice) { var g = new GameObject("Voice"); g.transform.SetParent(head, false); g.transform.position = FromRest(Head, new Vector3(0, 1.08f, .10f)); voice = g.AddComponent<AudioSource>(); voice.spatialBlend = .9f; voice.minDistance = 1.1f; voice.maxDistance = 25; voice.playOnAwake = false; words = Sign.Make(null, Vector3.zero, Quaternion.identity, .046f, Color.white, ""); words.name = "What he says"; litter.Add(words.gameObject); }
        Spoke?.Invoke(id); var c = Resources.Load<AudioClip>("Voice/" + id); voice.Stop(); voice.clip = c; voice.pitch = voicePitch * Random.Range(.97f, 1.03f); voice.Play(); float len = c ? c.length : 2; wordsLeft = len + .5f; quiet = len + 1; saying = text; LastKind = kind; Lines++; words.gameObject.SetActive(true); words.Text = Shop.Wrap(text, 24).Trim(); words.Color = kind is "ow" or "arm" or "mad" ? new Color(1, .55f, .4f) : Color.white;
    }
    void Hush() { if (voice && voice.isPlaying) voice.Stop(); wordsLeft = 0; if (words && words.gameObject.activeSelf) words.gameObject.SetActive(false); }
    /// <summary>Does he see you? You have to be in front of him and not too far away.</summary>
    bool Sees() { var b = PlayerBody.I; if (!b) return false; var h = parts[Head].rb.transform; var d = b.head.position - h.position; return d.magnitude < 3.6f && Vector3.Dot(d.normalized, h.forward) > .25f; }
    void Talk(float dt)
    {
        if (!CanTalk) { Hush(); return; } float now = hp - drain; int off = 0; for (int k = 3; k < 9; k++) if (parts[k].cut) off++; bool arm = off > gone; gone = off; bool hurt = arm || now < health - 1.1f; health = hurt || now > health ? now : health;
        if (hurt) { hurtBefore = true; if (Time.time > cussAt) { cussAt = Time.time + Random.Range(2.4f, 3.6f); Chatter(arm ? "arm" : "ow"); } }
        else if ((quiet -= dt) <= 0 && !Reload.Playing && Sees()) { bool back = Time.time - sawAt > 6 || Lines == 0; sawAt = Time.time; if (back || quiet < -greet) { greet = Random.Range(13f, 22f); Chatter(hurtBefore ? "mad" : "hey"); } } else if (quiet <= 0 && Sees()) sawAt = Time.time;
        if (wordsLeft > 0 && words) { var h = parts[Head].rb.transform.position + Vector3.up * .44f; var b = PlayerBody.I; words.transform.SetPositionAndRotation(h, b ? Quaternion.LookRotation(Vector3.ProjectOnPlane(h - (Reader ?? b.head.position), Vector3.up) + Vector3.forward * .001f) : Quaternion.identity); if ((wordsLeft -= dt) <= 0) words.gameObject.SetActive(false); }
    }
    /// <summary>For the videos: who reads the words.</summary>
    public static Vector3? Reader; float greet = 16;
}
