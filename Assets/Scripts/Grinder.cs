using UnityEngine;

/// <summary>Hold a blade's edge on the spinning stone to sharpen it.</summary>
public class Grinder : MonoBehaviour
{
    public Transform wheel; public Sign words; float left; LineRenderer faint, line, spark; Weapon now; float shown, run;
    LineRenderer Line(float w, Color c) { var l = new GameObject("Sharp line").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = Resources.Load<Material>("Glow"); l.widthMultiplier = w; l.startColor = l.endColor = c; l.numCapVertices = 2; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.enabled = false; return l; }
    public bool LineOn => line && line.enabled; public float LineLength { get; private set; }
    /// <summary>A thin white line creeps along the edge as far as it is sharp, and a bright glint keeps running over it.</summary>
    void Edge()
    {
        if (!line) { faint = Line(.0011f, new Color(.30f, .32f, .36f)); line = Line(.0024f, new Color(2.2f, 2.2f, 2.3f)); spark = Line(.0052f, new Color(3.4f, 3.4f, 3.6f)); } shown -= Time.deltaTime; bool on = now && shown > 0; if (!on) { faint.enabled = line.enabled = spark.enabled = false; return; } var r = now.Rim(); if (r.Count < 2) return;
        run = Mathf.Repeat(run + Time.deltaTime * 1.1f, 1.25f); Draw(faint, r, 0, 1); Draw(line, r, 0, Mathf.Clamp01(now.sharp)); Draw(spark, r, Mathf.Clamp01(run - .10f) * now.sharp, Mathf.Clamp01(run) * now.sharp); float s = 0; for (int k = 1; k < line.positionCount; k++) s += (line.GetPosition(k) - line.GetPosition(k - 1)).magnitude; LineLength = s;
    }
    void Draw(LineRenderer l, System.Collections.Generic.List<Vector3> r, float a, float b)
    {
        l.enabled = b > a + .004f; if (!l.enabled) return; int n = r.Count - 1; l.positionCount = n + 1; for (int k = 0; k <= n; k++) { float t = Mathf.Lerp(a, b, k / (float)n) * n; int i = Mathf.Min((int)t, n - 1); l.SetPosition(k, now.transform.TransformPoint(Vector3.Lerp(r[i], r[i + 1], t - i))); }
    }
    void Update()
    {
        left -= Time.deltaTime; if (left < 0) words.Text = ""; bool busy = false;
        foreach (var w in Weapon.All) if (w && w.grab && w.grab.Held && (w.def.edge || w.def.spikes) && w.NearEdge(wheel.position, wheel.right, .165f, .30f, out var at))
        {
            busy = true; if (w.sharp < 1) { w.sharp = Mathf.Min(1, w.sharp + Time.deltaTime / 4.5f); words.Text = w.sharp >= 1 ? "RAZOR SHARP!" : $"SHARP {Mathf.RoundToInt(w.sharp * 100)}%"; left = 1.5f; } Fx.I.Sparks(at, -transform.forward * .2f + Vector3.down * .5f + transform.forward, 5, new Color(1.8f, 1, .4f), 4); now = w; shown = .9f; w.grab.main.Buzz(.35f, .02f); Sfx.Loop(Snd.Grind, at, .8f);
        }
        Edge(); wheel.Rotate((busy ? 700 : 1100) * Time.deltaTime, 0, 0, Space.Self);
    }
}
