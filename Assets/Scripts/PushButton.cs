using UnityEngine;

public enum Act { NextBuild, LastBuild, Turn, PowerUp, AutoBuild, Color1Next, Color1Last, Color2Next, Color2Last, PaintAll, NewDummy, Wear, ResetScore, NextKind, Despawn, DummyFrozen, DummyFighter, SelfHurt, Heal, DummyKind, MenuClose, Press, Window, GetOut, OutfitNext, OutfitLast, OutfitWear, HoldThings, MakeIt, ScrapIt, PartNext, PartLast, ShapeNext, ShapeLast, SizeUp, SizeDown, ThickUp, ThickDown, ReadyMade }
/// <summary>A button you press with your hand.</summary>
public class PushButton : MonoBehaviour
{
    public Act act; [System.NonSerialized] public Vehicle ride; public Transform cap; float down, again;
    void Update()
    {
        bool near = false; Hand who = null; foreach (var h in PlayerBody.Hands) if (h) { var p = transform.InverseTransformPoint(h.Palm + h.transform.forward * .07f); var q = transform.InverseTransformPoint(h.Palm); if (Inside(p) || Inside(q)) { near = true; who = h; } }
        down = Mathf.MoveTowards(down, near ? 1 : 0, Time.deltaTime * 12); cap.localPosition = Vector3.down * down * .018f; if (near && Time.time > again && down > .8f) { again = Time.time + .45f; who.Buzz(.6f, .05f); Press(); } else if (near) again = Mathf.Max(again, Time.time + (again > Time.time ? .2f : 0));
    }
    static bool Inside(Vector3 p) => new Vector2(p.x, p.z).magnitude < .060f && p.y > -.05f && p.y < .07f;
    public void Press()
    {
        Sfx.Play(Snd.Click, transform.position); var s = Shop.I;
        var m = PartMaker.I;
        switch (act) { case Act.MakeIt: m.Make(); break; case Act.ScrapIt: m.Scrap(); break; case Act.PartNext: m.NextPart(1); break; case Act.PartLast: m.NextPart(-1); break; case Act.ShapeNext: m.NextShape(1); break; case Act.ShapeLast: m.NextShape(-1); break; case Act.SizeUp: m.Bigger(1); break; case Act.SizeDown: m.Bigger(-1); break; case Act.ThickUp: m.Thicker(1); break; case Act.ThickDown: m.Thicker(-1); break; case Act.ReadyMade: m.Toggle(); break; case Act.Window: ride.Window(); break; case Act.GetOut: ride.GetOut(); break; case Act.OutfitNext: Outfits.I.Next(1); break; case Act.OutfitLast: Outfits.I.Next(-1); break; case Act.OutfitWear: Outfits.I.Wear(); break; case Act.HoldThings: Outfits.I.Toggle(); break; case Act.Press: global::Press.I.Go(); break; case Act.NextBuild: s.Next(1); break; case Act.LastBuild: s.Next(-1); break; case Act.Turn: s.Turn(); break; case Act.NextKind: s.NextKind(); break; case Act.PowerUp: s.PowerUp(); break; case Act.AutoBuild: s.AutoBuild(); break; case Act.Color1Next: s.Color1(1); break; case Act.Color1Last: s.Color1(-1); break; case Act.Color2Next: s.Color2(1); break; case Act.Color2Last: s.Color2(-1); break; case Act.PaintAll: s.PaintAll(); break; case Act.NewDummy: DummyStand.I.Respawn(); break; case Act.Despawn: s.Despawn(); break; case Act.DummyFrozen: DummyStand.I.Respawn(GoreDummy.Kind.Frozen); break; case Act.DummyFighter: DummyStand.I.Respawn(GoreDummy.Kind.Fighter); break; case Act.DummyKind: DummyStand.I.Respawn((GoreDummy.Kind)(((int)DummyStand.I.kind + 1) % 3)); break; case Act.SelfHurt: Settings.SelfHurt = !Settings.SelfHurt; break; case Act.Heal: PlayerLife.I.Heal(); break; case Act.MenuClose: GameMenu.I.Toggle(); break; case Act.Wear: s.suitStand.Wear(); break; case Act.ResetScore: Breakable.Score = 0; Breakable.Add(0); break; }
    }
}
