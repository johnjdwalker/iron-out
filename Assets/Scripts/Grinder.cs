using UnityEngine;

/// <summary>Hold a blade's edge on the spinning stone to sharpen it.</summary>
public class Grinder : MonoBehaviour
{
    public Transform wheel; public Sign words; float left;
    void Update()
    {
        left -= Time.deltaTime; if (left < 0) words.Text = ""; bool busy = false;
        foreach (var w in Weapon.All) if (w && w.grab && w.grab.Held && (w.def.edge || w.def.spikes) && w.NearEdge(wheel.position, wheel.right, .165f, .30f, out var at))
        {
            busy = true; if (w.sharp < 1) { w.sharp = Mathf.Min(1, w.sharp + Time.deltaTime / 4.5f); words.Text = w.sharp >= 1 ? "RAZOR SHARP!" : $"SHARP {Mathf.RoundToInt(w.sharp * 100)}%"; left = 1.5f; } Fx.I.Sparks(at, -transform.forward * .2f + Vector3.down * .5f + transform.forward, 5, new Color(1.8f, 1, .4f), 4); w.grab.main.Buzz(.35f, .02f); Sfx.Loop(Snd.Grind, at, .8f);
        }
        wheel.Rotate((busy ? 700 : 1100) * Time.deltaTime, 0, 0, Space.Self);
    }
}
