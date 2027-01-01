using UnityEngine;

/// <summary>Where the practice gorilla stands, with the sign that shows how he is doing.</summary>
public class DummyStand : MonoBehaviour
{
    public static DummyStand I; public GoreDummy prefab, dummy; public Sign sign; void Awake() => I = this; void Start() => Respawn();
    public void Respawn() { if (dummy) dummy.CleanUp(); Blood.I.Clear(); dummy = Instantiate(prefab, transform.position + Vector3.up * .035f, transform.rotation); dummy.Changed += Show; Show(); Sfx.Play(Snd.Snap, transform.position); }
    void Show() { if (!sign || !dummy) return; sign.Text = (dummy.Dead ? "DUMMY DEAD" : $"DUMMY\n{Mathf.CeilToInt(dummy.hp)} HP") + "\n" + (dummy.lastHit == "" ? "HIT IT" : dummy.lastHit); sign.Color = dummy.Dead ? new Color(1, .25f, .2f) : new Color(.5f, 1, .6f); }
}
