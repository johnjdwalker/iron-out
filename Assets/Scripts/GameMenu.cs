using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>The settings menu. The menu button or Y on the left hand opens it in front of you, and you press the lines with your hand.</summary>
public class GameMenu : MonoBehaviour
{
    public static GameMenu I; public GameObject panel; public Sign hurt, dummy, hold, title; InputAction open;
    void Awake() { I = this; panel.SetActive(false); open = new InputAction("Menu", InputActionType.Button); open.AddBinding("<XRController>{LeftHand}/menu"); open.AddBinding("<XRController>{LeftHand}/menuButton"); open.AddBinding("<XRController>{LeftHand}/secondaryButton"); open.AddBinding("<Keyboard>/m"); open.Enable(); }
    void OnDestroy() => open.Dispose();
    void Update() { if (open.WasPressedThisFrame() && !(PlayerBody.I.left.held && !panel.activeSelf)) Toggle(); if (panel.activeSelf) { Words(); if ((panel.transform.position - PlayerBody.I.head.position).magnitude > 2.5f) Toggle(); } }
    public void Toggle()
    {
        bool on = !panel.activeSelf; panel.SetActive(on); Sfx.Play(Snd.Click, PlayerBody.I.head.position); if (!on) return; var h = PlayerBody.I.head; var f = h.forward; f.y = 0; f = f.sqrMagnitude < .01f ? Vector3.forward : f.normalized; panel.transform.SetPositionAndRotation(h.position + f * .52f + Vector3.down * .10f, Quaternion.LookRotation(-f)); Words();
    }
    void Words() { hurt.Text = "HURT MYSELF: " + (Settings.SelfHurt ? "ON" : "OFF"); hurt.Color = Settings.SelfHurt ? new Color(1, .35f, .25f) : Color.white; if (hold) { hold.Text = "HOLDABLE OBJECTS: " + (Outfits.Holding ? "ON" : "OFF"); hold.Color = Outfits.Holding ? new Color(.5f, 1, .6f) : Color.white; } if (title) title.Text = Levels.Line; dummy.Text = "DUMMY: " + DummyStand.I.kind.ToString().ToUpperInvariant(); }
}
