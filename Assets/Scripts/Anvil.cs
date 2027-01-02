using UnityEngine;

/// <summary>Lay a glowing part here and hit it. A hit while the ring is small counts double.</summary>
public class Anvil : MonoBehaviour
{
    public static Anvil I; public Transform top; public Sign words; public LineRenderer ring; public BuildPart part; float wordsLeft; void Awake() => I = this;
    float Size => Mathf.Lerp(.24f, .05f, Mathf.Repeat(Time.time, 1.15f) / 1.15f);
    void Update()
    {
        wordsLeft -= Time.deltaTime; if (wordsLeft < 0) words.Text = !part ? "" : part.heat < .15f ? "TOO COLD\nHEAT IT IN THE FORGE" : "HIT IT"; if (part && !part.onAnvil) part = null;
        if (!part) foreach (var p in Shop.I.parts) if (p.def.hot && !p.shaped && !p.placed && !p.onShelf && !p.grab.Held && Over(p)) { part = p; p.onAnvil = true; p.grab.rb.isKinematic = true; p.transform.SetPositionAndRotation(top.position, p.shelfRot); var b = p.body.bounds; p.transform.position += new Vector3(top.position.x - b.center.x, top.position.y - b.min.y, top.position.z - b.center.z); Sfx.Play(Snd.Tap, top.position); break; }
        ring.enabled = part && part.heat >= .15f; if (!ring.enabled) return; float r = Size; var c = r < .115f ? new Color(.3f, 2.2f, .5f) : new Color(.2f, 1.2f, 2); ring.startColor = ring.endColor = c; var at = part.body.bounds.center; at.y = part.body.bounds.max.y + .01f; for (int k = 0; k < ring.positionCount; k++) { float a = k * Mathf.PI * 2 / ring.positionCount; ring.SetPosition(k, at + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r)); }
    }
    /// <summary>A part that is let go anywhere over the anvil lies down on it, also a wide chest plate.</summary>
    bool Over(BuildPart p) { var d = p.body.bounds.center - top.position; return new Vector2(d.x, d.z).magnitude < .48f && d.y > -.35f && d.y < .65f; }
    public void Say(string s) { words.Text = s; wordsLeft = 1.1f; }
    public bool Hit(Vector3 tip, Hand h)
    {
        if (!part || (part.body.bounds.ClosestPoint(tip) - tip).magnitude > .10f) return false; if (part.heat < .15f) { Say("TOO COLD"); Sfx.Play(Snd.Clang, tip, .6f, 1.3f); h.Buzz(.3f, .05f); return true; }
        bool clean = Size < .115f; Sfx.Play(Snd.Clang, tip, 1, clean ? 1.1f : .9f); Fx.I.Sparks(tip, Vector3.up, clean ? 40 : 18, new Color(1.8f, .9f, .3f)); h.Buzz(.9f, .07f); part.heat = Mathf.Max(0, part.heat - .05f); if (part.Strike(clean ? .36f : .18f)) { Say("PERFECT SHAPE"); var p = part; p.onAnvil = false; part = null; Shop.I.Say($"{p.def.label} is shaped. Carry it to the platform."); } else Say(clean ? "CLEAN X2" : "HIT"); return true;
    }
}
