using System.Collections.Generic;
using UnityEngine;

public enum ToolKind { Hammer, Torch, Wire, Sprayer }
/// <summary>Hammer, torch, wire gun and paint sprayer. They go back to the table when dropped.</summary>
public class Tool : MonoBehaviour
{
    public ToolKind kind; public Vector3 tip; public Grab grab; Vector3 home; Quaternion homeR; float away, hitAgain; BuildPart from; LineRenderer line; Vector3 lastTip; public Vector3 TipSpeed { get; private set; } public Vector3 Tip => transform.TransformPoint(tip);
    void Start() { home = transform.position; homeR = transform.rotation; lastTip = Tip; grab.onRelease = () => { away = 0; Cut(); }; }
    void Cut() { from = null; if (line) Destroy(line.gameObject); line = null; }
    void Update()
    {
        TipSpeed = (Tip - lastTip) / Mathf.Max(Time.deltaTime, .001f); lastTip = Tip;
        if (!grab.Held) { if ((transform.position - home).sqrMagnitude > .01f && (away += Time.deltaTime) > 15 || transform.position.y < -1) { away = 0; grab.rb.linearVelocity = grab.rb.angularVelocity = Vector3.zero; grab.rb.isKinematic = true; transform.SetPositionAndRotation(home, homeR); } return; }
        var h = grab.main; bool on = h.trigger > .4f; var f = transform.forward;
        switch (kind)
        {
            case ToolKind.Torch: if (!on) break; Fx.I.Puff(Tip, f * .5f, new Color(.25f, .55f, 1.6f), .03f, .09f); if (Shop.I.Weld(Tip + f * .02f, Time.deltaTime) || Metal.Weld(Tip, f, Time.deltaTime)) { Fx.I.Sparks(Tip + f * .02f, Vector3.up - f * .5f, 4, new Color(1.6f, 1.1f, .5f)); Fx.I.Flash(Tip, new Color(.6f, .8f, 1), Random.Range(3, 9f)); Sfx.Loop(Snd.Weld, Tip, .8f); h.Buzz(.25f, .02f); } else Sfx.Loop(Snd.Spray, Tip, .25f); break;
            case ToolKind.Wire:
                var p = Shop.I.Plug(Tip); if (on && !from && p) { from = p; line = new GameObject("Loose wire").AddComponent<LineRenderer>(); line.sharedMaterial = Resources.Load<Material>("Wire"); line.widthMultiplier = .0045f; line.startColor = line.endColor = new Color(.8f, .1f, .05f); Sfx.Play(Snd.Click, Tip); h.Buzz(.4f, .05f); }
                if (from) { if (!from.placed) { Cut(); break; } line.SetPosition(0, Shop.I.PlugAt(from)); line.SetPosition(1, Tip); if (p && p != from) { if (Shop.I.Connect(from, p)) h.Buzz(.7f, .08f); Cut(); } else if (!on) Cut(); } break;
            case ToolKind.Sprayer: if (!on) break; var c = Shop.I.A; Fx.I.Puff(Tip, f * 1.2f + Random.insideUnitSphere * .15f, c * 1.2f, .05f, .3f); Sfx.Loop(Snd.Spray, Tip, .7f); foreach (var q in Physics.SphereCastAll(Tip, .04f, f, .55f, LayerMask.GetMask("Grab"), QueryTriggerInteraction.Collide)) { var b = q.collider.GetComponentInParent<BuildPart>(); if (b && (b.main != c || b.second != Shop.I.B)) b.Paint(c, Shop.I.B); var mt = q.collider.GetComponentInParent<Metal>(); if (mt) mt.Paint(c); } break;
            case ToolKind.Hammer: if (Time.time > hitAgain && TipSpeed.magnitude > .7f && Anvil.I && Anvil.I.Hit(Tip, h)) hitAgain = Time.time + .22f; break;
        }
    }
    void OnCollisionEnter(Collision c) { if (kind != ToolKind.Hammer || !grab.Held) return; Weapon.Blunt(c, 26, 1.1f, TipSpeed.magnitude, grab); }
}
