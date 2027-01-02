using UnityEngine;

/// <summary>The pressing machine: lay a glowing part on it and push the button. One squeeze does what the hammer needs many hits for.</summary>
public class Press : MonoBehaviour
{
    public static Press I; public Transform ram, top; public Sign words; public BuildPart part; public float up = .98f; float t = -1, wordsLeft, stop; bool done; void Awake() => I = this; public bool Busy => t >= 0; System.Action stamp;
    /// <summary>One squeeze for the part maker: does its work when the ram is all the way down.</summary>
    public void Stamp(float down, System.Action work) { if (Busy) return; stamp = work; t = 0; done = false; stop = down; Sfx.Play(Snd.Hiss, ram.position, 1, .7f); }
    public void Say(string s) { words.Text = s; wordsLeft = 1.6f; }
    public void Go() { if (Busy) return; if (part && part.heat < .15f) { Say("TOO COLD\nHEAT IT FIRST"); Sfx.Play(Snd.Click, top.position, 1, .6f); return; } t = 0; done = false; stop = part ? part.body.bounds.max.y : top.position.y + .01f; Sfx.Play(Snd.Hiss, ram.position, 1, .7f); if (!part) Say("LAY A GLOWING\nPART ON IT"); }
    void Update()
    {
        if ((wordsLeft -= Time.deltaTime) < 0) words.Text = part ? part.heat < .15f ? "TOO COLD" : "PUSH THE\nBUTTON" : ""; if (part && !part.onAnvil) part = null;
        if (!part && !Busy) foreach (var p in Shop.I.parts) if (p.def.hot && !p.shaped && !p.placed && !p.onShelf && !p.onAnvil && !p.grab.Held && Mathf.Abs(p.body.bounds.center.y - top.position.y - .1f) < .5f && new Vector2(p.body.bounds.center.x - top.position.x, p.body.bounds.center.z - top.position.z).magnitude < .42f) { part = p; p.onAnvil = true; p.grab.rb.isKinematic = true; p.transform.SetPositionAndRotation(top.position, p.shelfRot); var b = p.body.bounds; p.transform.position += new Vector3(top.position.x - b.center.x, top.position.y - b.min.y, top.position.z - b.center.z); Sfx.Play(Snd.Tap, top.position); break; }
        float y = up; if (t >= 0)
        {
            t += Time.deltaTime; float low = Mathf.Min(up, stop - transform.position.y); y = t < .45f ? Mathf.Lerp(up, low, t * t / .2025f) : t < .95f ? low : Mathf.Lerp(low, up, (t - .95f) / .9f);
            if (!done && t >= .45f) { done = true; Sfx.Play(Snd.Clang, top.position, 1, .55f); Sfx.Play(Snd.Boom, top.position, .35f, 1.6f); foreach (var h in PlayerBody.Hands) if (h && (h.transform.position - top.position).magnitude < 1.6f) h.Buzz(.9f, .15f); if (stamp != null) { for (int k = -1; k <= 1; k += 2) Fx.I.Sparks(top.position + transform.right * (k * .2f) + Vector3.up * .03f, transform.right * k + Vector3.up * .3f, 30, new Color(1.8f, .9f, .3f)); var w = stamp; stamp = null; w(); } else if (part) { for (int k = -1; k <= 1; k += 2) Fx.I.Sparks(top.position + transform.right * (k * .2f) + Vector3.up * .03f, transform.right * k + Vector3.up * .3f, 30, new Color(1.8f, .9f, .3f)); var p = part; p.Strike(1); p.onAnvil = false; part = null; Say("PERFECT SHAPE"); Shop.I.Say($"{p.def.label} is shaped. Carry it to the platform."); } }
            if (t > 1.85f) { t = -1; Sfx.Play(Snd.Hiss, ram.position, .5f, 1.3f); }
        }
        ram.localPosition = new Vector3(0, y, 0);
    }
}
