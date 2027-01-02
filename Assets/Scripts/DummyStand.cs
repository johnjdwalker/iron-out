using UnityEngine;

/// <summary>Where the practice gorilla stands, with the sign that shows how he is doing.</summary>
public class DummyStand : MonoBehaviour
{
    public static DummyStand I; public GoreDummy prefab, dummy; public Sign sign; void Awake() => I = this; void Start() => Respawn();
    public GoreDummy.Kind kind; public void Respawn() => Respawn(GoreDummy.Kind.Normal);
    /// <summary>The fighter starts on the floor in front of the stand. The others stand on it.</summary>
    public void Respawn(GoreDummy.Kind k) { kind = k; if (dummy) dummy.CleanUp(); Blood.I.Clear(); var at = transform.position + Vector3.up * .035f; if (k == GoreDummy.Kind.Fighter) at = transform.position + transform.forward * .95f; dummy = Instantiate(prefab, at, transform.rotation); dummy.Become(k); dummy.Changed += Show; Show(); Sfx.Play(Snd.Snap, transform.position); }
    void Show() { if (!sign || !dummy) return; string n = kind == GoreDummy.Kind.Fighter ? "FIGHTER" : kind == GoreDummy.Kind.Frozen ? "FROZEN" : "DUMMY"; sign.Text = (dummy.Dead ? n + " DEAD" : dummy.Out ? n + "\nZZZ..." : $"{n}\n{Mathf.CeilToInt(dummy.hp)} HP") + "\n" + (dummy.lastHit == "" ? "HIT IT" : dummy.lastHit); sign.Color = dummy.Dead ? new Color(1, .25f, .2f) : new Color(.5f, 1, .6f); }
}
