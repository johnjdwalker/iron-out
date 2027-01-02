using UnityEngine;

/// <summary>Flying in the Power Armor. Hold grip, trigger and A (X on the left): a jet comes out of that palm and pushes you the other way.</summary>
public class PalmJets : MonoBehaviour
{
    public static PalmJets I; public bool Flying { get; private set; } PlayerBody b; Rigidbody rb; readonly LineRenderer[,] flame = new LineRenderer[2, 2]; readonly Light[] glow = new Light[2]; readonly float[] power = new float[2]; float smoke;
    void Awake() { I = this; b = GetComponent<PlayerBody>(); rb = GetComponent<Rigidbody>(); }
    /// <summary>This hand is set for flying, so it does not shoot.</summary>
    public static bool Ready(Hand h) => h.trigger > .3f;
    public bool On(Hand h) => b.suit && !b.Quiet && !Vehicle.Mine && h.grip > .5f && h.trigger > .5f && h.buttonA && !h.held && !h.dummy && !PlayerLife.I.Lost(h);
    void FixedUpdate()
    {
        var want = Vector3.zero; int n = 0; foreach (var h in PlayerBody.Hands) if (On(h)) { want += h.transform.up * 8.5f; n++; }   // away from where the palm points
        if (n == 0) { if (Flying) { Flying = false; rb.useGravity = true; b.mover.locomotionEnabledLayers = 1; } return; }
        if (!Flying) { Flying = true; rb.useGravity = false; b.mover.locomotionEnabledLayers = 0; Sfx.Play(Snd.Blast, b.head.position, .7f, .7f); }   // the floor must not hold your hands while you take off
        if (n == 2) want *= .8f; rb.linearVelocity = Vector3.MoveTowards(rb.linearVelocity, want, (n == 2 ? 24 : 17) * Time.fixedDeltaTime);
    }
    void LateUpdate()
    {
        for (int k = 0; k < 2; k++)
        {
            var h = PlayerBody.Hands[k]; bool on = On(h); power[k] = Mathf.MoveTowards(power[k], on ? 1 : 0, Time.deltaTime * 9); bool show = power[k] > .01f && b.suit; if (!flame[k, 0]) { if (!show) continue; Make(k); }
            for (int q = 0; q < 2; q++) flame[k, q].enabled = show; glow[k].enabled = show; if (!show) continue; var from = b.Emitter(h); var dir = -h.transform.up; float w = power[k] * Random.Range(.85f, 1.12f);
            for (int q = 0; q < 2; q++) { float len = (q == 0 ? .46f : .25f) * w; for (int i = 0; i < 5; i++) flame[k, q].SetPosition(i, from + dir * (len * i / 4)); flame[k, q].widthMultiplier = (q == 0 ? .075f : .038f) * w; } glow[k].transform.position = from + dir * .14f; glow[k].intensity = 3.2f * w;
            if (!on) continue; h.Buzz(.35f, .03f); Sfx.Loop(k == 0 ? Snd.Jet : Snd.Jet2, from, .55f); if (Physics.Raycast(from, dir, out var hit, 1.8f, Gun.Mask, QueryTriggerInteraction.Ignore) && Random.value < Time.deltaTime * 40) Fx.I.Sparks(hit.point, hit.normal, 2, new Color(.5f, 1.2f, 2), 2.5f);
        }
        smoke -= Time.deltaTime; if (Flying && smoke <= 0) { smoke = .05f; foreach (var h in PlayerBody.Hands) if (On(h)) Fx.I.Puff(b.Emitter(h) - h.transform.up * .5f, -h.transform.up * 3 + rb.linearVelocity * .5f, new Color(.10f, .15f, .20f), .22f, .45f); }
    }
    void Make(int k)
    {
        for (int q = 0; q < 2; q++) { var l = flame[k, q] = new GameObject("Palm jet").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = Resources.Load<Material>("Glow"); l.positionCount = 5; l.numCapVertices = 5; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.widthCurve = new AnimationCurve(new Keyframe(0, .7f), new Keyframe(.25f, 1), new Keyframe(1, .05f)); l.startColor = q == 0 ? new Color(.3f, 1, 2.2f) : new Color(1.8f, 2.3f, 2.8f); l.endColor = q == 0 ? new Color(.05f, .2f, .8f) : new Color(.4f, 1, 2); }
        var g = glow[k] = new GameObject("Jet light").AddComponent<Light>(); g.transform.SetParent(transform, false); g.type = LightType.Point; g.range = 2.5f; g.color = new Color(.5f, .8f, 1);
    }
}
