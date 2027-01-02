using System;
using System.Collections.Generic;
using UnityEngine;

public enum Harm { Blunt, Bullet, Pellet, Sharp, Blast, Fist, Stab }

/// <summary>The gorilla practice dummy. He holds himself up and reacts to hits; when he dies, he goes limp.</summary>
public partial class GoreDummy : MonoBehaviour
{
    [Serializable] public class Part
    {
        public string name; public int parent = -1; public Rigidbody rb; public ConfigurableJoint joint; public Renderer piece; public Renderer[] bones; public Matrix4x4 rest; public Vector3 tear; public float tough = 60;
        [NonSerialized] public bool cut, loose, seen; [NonSerialized] public float hurt, strain; [NonSerialized] public int held;
    }
    [Serializable] public class Tris { public int[] i; }
    public Part[] parts; public SkinnedMeshRenderer skin, flesh; public Tris[] skinTris, fleshTris;
    public Renderer openHead, skullCap, skull, jaw; public Transform[] organs; public int[] organPart; public GameObject[] chunks; public Renderer[] halfR, halfL;   // the two sides of him when he is ripped down the middle; the first is skin and meat
    public Material organMaterial;
    public const int Pelvis = 0, Chest = 1, Head = 2;
    public float hp = 100; public bool Dead { get; private set; } public string lastHit = ""; public event Action Changed; public float muscle = 1;
    readonly Vector4[] wounds = new Vector4[32], kinds = new Vector4[32]; int woundCount;
    class Bleed { public int part; public Vector3 local; public float left, rate, acc; }
    readonly List<Bleed> bleeds = new List<Bleed>(); readonly List<GutRope> ropes = new List<GutRope>(); readonly List<GameObject> litter = new List<GameObject>();
    Vector3 home; Quaternion homeRot; Mesh skinMesh, fleshMesh; bool ready, headGone, headOff, headOpen, jawOff; public bool Halved { get; private set; } float face, nose, noseNow; MaterialPropertyBlock block; float[] springs; readonly bool[] eyeOut = new bool[2]; Quaternion chestRel;

    void Awake() => Setup();
    public void Setup()
    {
        if (ready) return; ready = true; block = new MaterialPropertyBlock();
        home = parts[0].rb.position; homeRot = parts[0].rb.rotation; chestRel = Quaternion.Inverse(homeRot) * parts[Chest].rb.rotation;
        skinMesh = skin.sharedMesh = Instantiate(skin.sharedMesh); fleshMesh = flesh.sharedMesh = Instantiate(flesh.sharedMesh); springs = new float[parts.Length];
        for (int i = 0; i < parts.Length; i++) { var p = parts[i]; p.rb.maxDepenetrationVelocity = 2; p.rb.solverIterations = 14; p.rb.solverVelocityIterations = 4; if (p.joint) springs[i] = p.joint.slerpDrive.positionSpring; Heavy(p.rb, i <= Chest ? 1 : i == Head ? .08f : .03f); foreach (var r in p.bones) r.enabled = false; if (p.piece) p.piece.enabled = false; }
        for (int i = 0; i < organs.Length; i++) if (!organs[i].name.Contains("Eye")) organs[i].GetComponent<Renderer>().enabled = false;
        openHead.enabled = false; foreach (var x in halfR) x.enabled = false; foreach (var x in halfL) x.enabled = false; foreach (var c in chunks) c.SetActive(false);
        Push();
    }

    /// <summary>Thin parts spin too easily for the physics steps, so none of them turns more easily than this.</summary>
    static void Heavy(Rigidbody rb, float least) { var t = rb.inertiaTensor; rb.inertiaTensor = new Vector3(Mathf.Max(t.x, least), Mathf.Max(t.y, least), Mathf.Max(t.z, least)); }
    public int PartOf(Collider c) { if (jawBody && c && c.attachedRigidbody == jawBody) return Head; if (c && c.attachedRigidbody) for (int i = 0; i < parts.Length; i++) if (parts[i].rb == c.attachedRigidbody) return i; return -1; }
    Vector3 ToRest(int part, Vector3 w) => parts[part].rest.MultiplyPoint3x4(parts[part].rb.transform.InverseTransformPoint(w));
    Vector3 FromRest(int part, Vector3 r) => parts[part].rb.transform.TransformPoint(parts[part].rest.inverse.MultiplyPoint3x4(r));

    /// <summary>The one way to hurt him. Returns false if nothing was hit.</summary>
    public bool Hit(int part, Vector3 point, Vector3 dir, float damage, float impulse, Harm harm, float size = .02f, bool through = false)
    {
        if (part < 0 || Halved && part == Head && !headOff) return false; var p = parts[part]; dir.Normalize(); bool poke = harm == Harm.Bullet || harm == Harm.Stab; if (kind == Kind.Frozen) impulse *= .12f; p.rb.AddForceAtPosition(dir * impulse, point, ForceMode.Impulse); lastHit = p.name.Split('_')[0].ToUpperInvariant() + " " + Mathf.RoundToInt(damage);
        if (harm == Harm.Fist) Bruise(part, point, dir, damage); bool open = harm != Harm.Fist && (harm != Harm.Blunt || damage > 14); if (harm != Harm.Fist && !through) Wound(part, point, open ? size : size * 1.6f, harm == Harm.Blunt ? .55f : 1, !open, open ? 1 : Mathf.Clamp01(damage / 30) * .6f);
        if (open) { Blood.I.Spray(point, harm == Harm.Bullet || harm == Harm.Pellet ? -dir : Vector3.Lerp(dir, Vector3.up, .3f), Mathf.Clamp(damage / 18, .4f, 3)); Bleeding(part, point, 3 + damage * .22f, Mathf.Clamp(damage * .12f, 1.5f, 9)); }
        if (harm == Harm.Bullet || harm == Harm.Pellet)   // and out the other side
        {
            var far = point + dir * .7f; RaycastHit best = default; float bd = 9; foreach (var c in p.rb.GetComponentsInChildren<Collider>()) if (PartOf(c) == part && c.Raycast(new Ray(far, -dir), out var h, .7f) && h.distance < bd) { bd = h.distance; best = h; }
            if (through && Pierce(part, point, dir, Mathf.Max(.0125f, size * .95f), Mathf.Max(.0125f, size * .95f))) { }
            else if (bd < 9 && harm == Harm.Bullet) { Wound(part, best.point, size * 1.7f, 1, false, 1); Blood.I.Spray(best.point, dir, 1.4f); Bleeding(part, best.point, 6, 3); }
        }
        if (part == Head && !headGone) { var at = ToRest(Head, point); if ((at - new Vector3(0, 1.139f, .155f)).magnitude < .036f) { float side = parts[Head].rb.transform.InverseTransformDirection(dir).x; if (Mathf.Abs(side) < .12f) side = UnityEngine.Random.value < .5f ? 1 : -1; nose = Mathf.Clamp(nose + Mathf.Sign(side) * damage / 15, -1.15f, 1.15f); lastHit = "NOSE " + Mathf.RoundToInt(damage); Bleeding(Head, point, 16, 7); } }
        float mult = part == Head ? 2.4f : part <= Chest ? 1 : .55f; Ail(damage * mult * (harm == Harm.Fist ? .8f : .4f)); p.hurt += damage * (harm == Harm.Sharp ? 1.5f : poke ? .5f : 1);
        muscle = Mathf.Max(.25f, muscle - damage / 90 - impulse / 160);
        if (harm == Harm.Sharp && part == Head && damage > 34 && dir.y < -.75f) { Split(Vector3.zero); return true; }   // a hard chop straight down
        if (part == Head && !headGone)
        {
            if (harm == Harm.Blast || harm == Harm.Pellet && p.hurt > 62) BurstHead(dir);
            else if (!poke && harm != Harm.Fist && p.hurt > 55) OpenHead(dir);
            var at = ToRest(Head, point); float across = parts[Head].rb.transform.InverseTransformDirection(dir).x;
            if (jawHang && !jawOff) { if (at.y < 1.10f && (face += damage) > 50) RipJaw(dir); }
            else if (harm == Harm.Bullet && !jawOff && !headGone && !headOpen && Mathf.Abs(across) > .55f && at.y > 1.0f && at.y < 1.112f && at.z > -.01f) HangJaw(at.x > 0 ? 1 : -1, dir);
            else if (!headGone && at.z > .05f && at.y < 1.135f) { face += damage * (harm == Harm.Fist ? .4f : harm == Harm.Blunt ? .6f : 1); if (face > 34) BlowJaw(dir); }
            if (damage > 16 && !poke && harm != Harm.Fist) PopEye(ToRest(Head, point).x > 0 ? 0 : 1, dir); else { var r = ToRest(Head, point); if (r.z > .08f && Mathf.Abs(r.y - 1.169f) < .035f && Mathf.Abs(Mathf.Abs(r.x) - .041f) < .03f && (harm != Harm.Fist || p.hurt > 32)) PopEye(r.x > 0 ? 0 : 1, dir); }
        }
        else if (part > 0 && !p.cut && p.hurt > p.tough && !poke && harm != Harm.Blunt && harm != Harm.Fist && !(harm == Harm.Sharp && Cutting)) Sever(part, dir * 1.5f);
        Dazed(harm, part, damage); if (Street) foreach (var c in GetComponentsInChildren<Cloth>()) c.Tear(point, damage, harm); if (hp <= 0) Die(); Changed?.Invoke(); return true;
    }

    void Topple() { var a = UnityEngine.Random.insideUnitCircle.normalized; if (!parts[Pelvis].rb.isKinematic) { parts[Pelvis].rb.AddForce(new Vector3(a.x, 0, a.y) * 1.3f, ForceMode.VelocityChange); parts[Chest].rb.AddForce(new Vector3(a.x, 0, a.y) * 1.6f, ForceMode.VelocityChange); } }   // so he does not stay draped over his stand
    public void Die() { if (Dead) return; Dead = true; hp = 0; muscle = 0; Topple(); foreach (var p in parts) if (!p.rb.isKinematic) p.rb.WakeUp(); Changed?.Invoke(); }

    class Spot { public int part, slot, stage, organ = -1; public float hole; public Vector3 at; public float power; } readonly List<Spot> spots = new List<Spot>(); public int SpotStage { get; private set; } public string Shows { get; private set; } = "";
    /// <summary>A punch bruises. Punch the same place again and the skin splits, and after that it opens up: to the organ behind it, or to the bone where there is no organ.</summary>
    void Bruise(int part, Vector3 w, Vector3 dir, float damage)
    {
        if (part == Head && headGone || Halved && part <= (headOff ? Chest : Head)) return; var r = ToRest(part, w); Spot s = null; float near = part == Head ? .17f : part <= Chest ? .115f : .10f; foreach (var x in spots) { float d = (x.at - r).magnitude; if ((x.part == part || x.part <= Chest && part <= Chest) && d < near) { near = d; s = x; } }   // real punches never land on exactly the same place
        if (s == null) { s = new Spot { part = part, at = r, slot = Slot() }; spots.Add(s); if (spots.Count > 26) spots.RemoveAt(0); } else if (s.stage < 2) s.at = Vector3.Lerp(s.at, r, .4f);
        pounded[part] += damage; if (s.stage == 2 && part == Head) skullPower += damage; s.power += damage; if (s.stage < 2 && pounded[part] > (part == Head ? 46 : 85)) s.power = Mathf.Max(s.power, 42); bool body = part <= Chest; int stage = s.power < 24 ? 0 : s.power < 42 ? 1 : 2; SpotStage = stage; float k = Mathf.Clamp01(s.power / 24);
        if (stage == 0) { wounds[s.slot] = new Vector4(s.at.x, s.at.y, s.at.z, body ? .040f : .030f); kinds[s.slot] = new Vector4(0, 1, 0, .55f + .45f * k); Shows = ""; lastHit = "BRUISED " + lastHit; }
        else if (stage == 1) { wounds[s.slot] = new Vector4(s.at.x, s.at.y, s.at.z, body ? .034f : .024f); kinds[s.slot] = new Vector4(.42f, 0, 1, 1); Shows = "MUSCLE"; }
        else
        {
            if (s.stage < 2) { pounded[part] = 0; s.hole = body ? .070f : part == Head ? .046f : .040f; if (body) Look(s); }
            int o = s.organ >= 0 && organs[s.organ] && !organs[s.organ].GetComponent<Rigidbody>() ? s.organ : -1; Shows = o >= 0 ? OrganName(o) : part == Head ? "SKULL" : "BONE"; float grow = Mathf.Clamp01((s.power - 42) / 40); wounds[s.slot] = new Vector4(s.at.x, s.at.y, s.at.z, s.hole + grow * (body ? .018f : .008f)); kinds[s.slot] = new Vector4(1, 0, .6f, s.organ < 0 ? 0 : 2); Reveal(part); if (o >= 0) Reveal(organPart[o]); lastHit = Shows + " SHOWING";
        }
        if (stage > s.stage) { s.stage = stage; Blood.I.Spray(w, Vector3.Lerp(-dir, Vector3.down, .3f), stage); Bleeding(part, w, 6 + 6 * stage, 2 + 2 * stage); Sfx.Play(stage == 2 ? Snd.Crack : Snd.Squish, w); if (stage == 2) Chunks(w, -dir, 1); } Push();
        if (part == Head && !headOpen && skullPower > 8) { lastHit = "SKULL CRACKING"; Sfx.Play(Snd.Crack, w, .7f, 1.2f); if (skullPower > 42) { OpenHead(dir); lastHit = "BRAIN SHOWING"; } }   // the skull shows first, and only then does it give way
    }
    readonly float[] pounded = new float[9]; float skullPower; public bool HeadOpen => headOpen && !headGone; string OrganName(int o) => organs[o].name.Replace("Organ_", "").Split('_')[0].ToUpperInvariant();
    /// <summary>Makes sure there is something to see in a hole: the organ or the bone closest behind it, with the hole moved and made bigger to fit.</summary>
    void Look(Spot s)
    {
        s.organ = OrganBehind(s.at); var inward = (new Vector3(s.at.x * .5f, s.at.y, 0) - s.at).normalized; Vector3 at = s.at, goal = default; float best = 9; int which = -1;
        void Try(Vector3 p, int o) { var q = p - at; float deep = Vector3.Dot(q, inward), off = (q - inward * deep).magnitude, d = off * 1.6f + Mathf.Abs(deep) * .5f + (deep < -.01f ? 1 : 0); if (d < best) { best = d; goal = p; which = o; } }
        if (s.organ < 0) for (int i = 0; i <= Chest; i++) foreach (var b in parts[i].bones) { if (!b) continue; var m = parts[i].rest * parts[i].rb.transform.worldToLocalMatrix * b.transform.localToWorldMatrix; var v = b.GetComponent<MeshFilter>().sharedMesh.vertices; for (int k = 0; k < v.Length; k += 3) Try(m.MultiplyPoint3x4(v[k]), -1); }
        if (s.organ >= 0 || best > .045f) for (int i = 0; i < organs.Length; i++) { var o = organs[i]; if (!o || organPart[i] == Head || s.organ >= 0 && i != s.organ || o.GetComponent<Rigidbody>()) continue; var move = o.localPosition + parts[organPart[i]].tear; var v = o.GetComponent<MeshFilter>().sharedMesh.vertices; for (int k = 0; k < v.Length; k += 3) Try(v[k] + move, i); }
        if (best > 8) return; s.organ = which; var side = goal - at; side -= inward * Vector3.Dot(side, inward); s.at += Vector3.ClampMagnitude(side * .7f, .06f); s.hole = Mathf.Min(.098f, s.hole + side.magnitude * .35f);
    }
    /// <summary>The organ still in him behind this spot, or -1. One that was pulled out doesn't count.</summary>
    int OrganBehind(Vector3 r)
    {
        var q = Vector3.MoveTowards(r, new Vector3(r.x * .5f, r.y, 0), .055f); int best = -1; float bd = .035f;
        for (int i = 0; i < organs.Length; i++) { var o = organs[i]; if (!o || organPart[i] == Head || o.GetComponent<Rigidbody>()) continue; var b = o.GetComponent<MeshFilter>().sharedMesh.bounds; b.center += o.localPosition + parts[organPart[i]].tear; float d = Mathf.Sqrt(b.SqrDistance(q)) + (b.center - q).magnitude * .05f; if (d < bd) { bd = d; best = i; } }
        return best;
    }

    void Wound(int part, Vector3 w, float size, float depth, bool bruise, float strength)
    {
        if (part == Head && headGone) return; var r = ToRest(part, w); float cheek = 0; if (part == Head && !bruise && size < .03f && Mathf.Abs(r.x) > .028f && r.y > 1.065f && r.y < 1.145f && r.z > -.03f) { size = .031f; depth = .58f; cheek = 1; } // a small shot to the cheek opens the skin and shows the muscle
        if (part == Head && (r - new Vector3(0, 1.139f, .155f)).magnitude < .036f) { if (bruise) size = .03f; else if (size < .05f) { size = .027f; depth = .40f; cheek = 1; r = new Vector3(r.x * .5f, 1.142f, .167f); } } // the nose: skin off, muscle and gristle showing
        int slot = Slot();
        for (int i = 0; i < woundCount - 1 && slot == woundCount - 1; i++) if (!bruise && size < .04f && kinds[i].y < .5f && ((Vector3)wounds[i] - r).magnitude < size * .7f) { woundCount--; slot = i; size = Mathf.Min(.085f, Mathf.Sqrt(size * size + wounds[i].w * wounds[i].w)); break; }
        wounds[slot] = new Vector4(r.x, r.y, r.z, size); kinds[slot] = new Vector4(depth, bruise ? 1 : 0, strength, cheek); if (bruise) kinds[slot].w = Mathf.Clamp(strength * 1.3f, .08f, 1); if (!bruise && depth * size > .012f) Reveal(part); Push();
    }
    void Bleeding(int part, Vector3 w, float seconds, float rate) { if (bleeds.Count > 14) bleeds.RemoveAt(0); bleeds.Add(new Bleed { part = part, local = parts[part].rb.transform.InverseTransformPoint(w), left = seconds, rate = rate }); }
    void Reveal(int part)
    {
        if (parts[part].seen) return; parts[part].seen = true; foreach (var r in parts[part].bones) if (r) r.enabled = true;
        for (int i = 0; i < organs.Length; i++) if (organs[i] && (organPart[i] == part || part == Head && organs[i].name.Contains("Throat"))) organs[i].GetComponent<Renderer>().enabled = true;
    }
    void Push()
    {
        block.SetVectorArray("_Wounds", wounds); block.SetVectorArray("_WoundKind", kinds); block.SetFloat("_WoundCount", woundCount); block.SetVectorArray("_WoundEnd", ends); block.SetVectorArray("_DentAt", dentAt); block.SetVectorArray("_DentTo", dentTo); block.SetFloat("_DentCount", Mathf.Min(dents, 4)); foreach (var h in holes) if (h.tube) h.tube.GetComponent<MeshRenderer>().SetPropertyBlock(block); foreach (var o in organs) if (o) o.GetComponent<Renderer>().SetPropertyBlock(block); saws.Push(block); foreach (var g in Saw.Grooves) if (g.d == this && g.faces) g.faces.GetComponent<MeshRenderer>().SetPropertyBlock(block); skin.SetPropertyBlock(block); flesh.SetPropertyBlock(block); foreach (var p in parts) { if (p.piece) p.piece.SetPropertyBlock(block); foreach (var x in p.bones) if (x) x.SetPropertyBlock(block); } openHead.SetPropertyBlock(block); foreach (var x in chin) if (x) x.SetPropertyBlock(block); halfR[0].SetPropertyBlock(block); halfL[0].SetPropertyBlock(block); foreach (var x in extra) if (x) x.SetPropertyBlock(block);
    }
    /// <summary>Parts that were torn stop bending and show their cut ends instead.</summary>
    void Redraw()
    {
        var a = new List<int>(); var b = new List<int>();
        for (int i = 0; i < parts.Length; i++) { bool gone = i == Head && headGone || taken[i]; bool torn = parts[i].loose || gone || Halved && i <= (headOff ? Chest : Head); if (!torn && !(i == Head && headOpen)) { a.AddRange(skinTris[i].i); b.AddRange(fleshTris[i].i); } if (parts[i].piece) parts[i].piece.enabled = parts[i].loose && !gone && !(Halved && i <= (headOff ? Chest : Head)) && !(i == Head && headOpen); }
        openHead.enabled = headOpen && !headGone; skinMesh.triangles = a.ToArray(); fleshMesh.triangles = b.ToArray();
    }

    /// <summary>Tears a part off where it joins its parent.</summary>
    public void Sever(int child, Vector3 kick)
    {
        var p = parts[child]; if (p.cut || p.parent < 0) return; p.cut = true; if (child == Chest) Close(h => h.part <= Chest && h.low < .60f && h.high > .56f); if (child == Head) headOff = true; var q = parts[p.parent]; if (p.joint) { if (Application.isPlaying) Destroy(p.joint); else DestroyImmediate(p.joint); p.joint = null; }
        p.loose = q.loose = true; Reveal(child); Reveal(p.parent);
        var at = FromRest(child, p.tear); var at2 = FromRest(p.parent, p.tear); Ring(p.tear, child == Chest ? .12f : .045f);
        if (child == Chest) { Vein(Chest, new Vector3(.10f, .585f, .10f), .17f); Vein(Chest, new Vector3(-.13f, .590f, .02f), .11f); Vein(Pelvis, new Vector3(-.09f, .565f, .13f), .20f); Vein(Pelvis, new Vector3(.17f, .565f, .03f), .15f); }
        p.rb.AddForce(kick * p.rb.mass, ForceMode.Impulse); Blood.I.Spray(at, kick + Vector3.up, 3); Blood.I.Spray(at2, Vector3.up * .6f - kick, 3); Bleeding(child, at, 14, 9); Bleeding(p.parent, at2, 18, 11); Chunks(at, kick, child == Chest ? 5 : 2);
        if (child == Chest) Spill();
        if (child <= Head) hp = 0; else Ail(16); Redraw(); if (hp <= 0) Die(); Changed?.Invoke();
    }
    /// <summary>One loose vein: it starts at the torn edge and hangs down the outside, lying on the skin instead of going through it.</summary>
    void Vein(int part, Vector3 from, float length)
    {
        var t = parts[part].rb.transform; var shell = new GutRope.Shell((Halved ? (part == Chest ? halfR : halfL)[0] : parts[part].piece).GetComponent<MeshFilter>().sharedMesh, t, parts[part].rest); var w = shell.Out(FromRest(part, from), .002f);
        var r = GutRope.Make(organMaterial, t, w, null, w + Vector3.down * length * .4f, length, .0040f, 14, new Color(.13f, .008f, .028f), false); r.shells = new[] { shell }; r.drips = true; if (Physics.Raycast(w, Vector3.down, out var h, 3, Blood.World, QueryTriggerInteraction.Ignore)) r.floor = h.point.y; ropes.Add(r);
    }
    /// <summary>Rips him down the middle, from the top of his head to the bottom. His right side takes over the chest body and his left side the pelvis body.</summary>
    public void Split(Vector3 kick)
    {
        if (!CanSplit) return; Close(h => h.part <= Head); RipJaw(kick); parts[Pelvis].rb.isKinematic = false; var c = parts[Chest].rb; var pe = parts[Pelvis].rb; var hd = parts[Head].rb; Halved = true;
        void Gone(UnityEngine.Object o) { if (!o) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
        Gone(parts[Chest].joint); if (!headOff) Gone(parts[Head].joint); foreach (int a in new[] { 3, 6 }) if (!parts[a].cut) { var j = parts[a].joint; if (a == 6) j.connectedBody = null; }
        var m = c.transform.localToWorldMatrix * parts[Chest].rest.inverse; var rot = c.transform.rotation; foreach (int k in headOff ? new[] { Pelvis } : new[] { Pelvis, Head }) { var rb = parts[k].rb; var at = m.MultiplyPoint3x4(parts[k].tear); rb.transform.SetPositionAndRotation(at, rot); rb.position = at; rb.rotation = rot; rb.linearVelocity = rb.angularVelocity = Vector3.zero; }
        foreach (int k in headOff ? new[] { Pelvis, Chest } : new[] { Pelvis, Chest, Head }) { var p = parts[k]; p.joint = null; p.cut = p.loose = true; foreach (var x in p.bones) if (x) x.enabled = false; foreach (var x in p.rb.GetComponentsInChildren<Collider>()) if (PartOf(x) == k) x.enabled = false; }
        if (!headOff) { hd.isKinematic = true; hd.transform.SetParent(c.transform, true); } foreach (var x in halfR) { x.enabled = true; } foreach (var x in halfL) { x.enabled = true; x.transform.SetParent(pe.transform, true); } if (headOff || headOpen) { float top = headOff ? .995f : 1.205f; foreach (var x in halfR) Trim(x, Chest, top); foreach (var x in halfL) Trim(x, Pelvis, top); }
        for (int s = 1; s >= -1; s -= 2)
        {
            int k = s > 0 ? Chest : Pelvis; var rb = parts[k].rb; rb.mass = 19; rb.maxDepenetrationVelocity = .6f; rb.automaticCenterOfMass = true; rb.automaticInertiaTensor = true; var i = parts[k].rest.inverse; void Cap(Vector3 a, Vector3 b, float r) { var g = new GameObject("Shape") { layer = rb.gameObject.layer }; g.transform.SetParent(rb.transform, false); g.transform.localPosition = i.MultiplyPoint3x4((a + b) / 2); g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a); var q = g.AddComponent<CapsuleCollider>(); q.radius = r; q.height = (b - a).magnitude + 2 * r; }
            Cap(new Vector3(.072f * s, .41f, 0), new Vector3(.085f * s, .87f, 0), .066f); if (!headOff) Cap(new Vector3(.052f * s, 1.08f, .04f), new Vector3(.052f * s, headOpen ? 1.15f : 1.21f, 0), .048f); var at = m.MultiplyPoint3x4(new Vector3(.02f * s, .8f, .05f)); rb.AddForce((rot * Vector3.right * s * .8f + kick) * rb.mass, ForceMode.Impulse);
            Blood.I.Spray(at, rot * Vector3.forward + Vector3.up, 3); Blood.I.Spray(m.MultiplyPoint3x4(new Vector3(0, 1.15f, .1f)), rot * Vector3.forward, 2); Bleeding(k, at, 20, 10); Bleeding(k, m.MultiplyPoint3x4(new Vector3(.01f * s, .42f, .05f)), 22, 9);
        }
        foreach (int a in new[] { 3, 6 }) if (!parts[a].cut) { parts[a].loose = true; Reveal(a); if (a == 6) { var j = parts[a].joint; j.autoConfigureConnectedAnchor = false; j.connectedBody = pe; j.connectedAnchor = parts[Pelvis].rest.inverse.MultiplyPoint3x4(parts[a].tear); parts[a].parent = Pelvis; } }
        for (int i = 0; i < organs.Length; i++)
        {
            var o = organs[i]; if (!o || o.GetComponent<Rigidbody>() || headOff && organPart[i] == Head) continue; var at = o.localPosition + parts[organPart[i]].tear; if (o.name.Contains("Brain")) { o.GetComponent<Renderer>().enabled = false; continue; }
            bool right = Mathf.Abs(at.x) > .012f ? at.x > 0 : o.name.Contains("LargeGut") || o.name.Contains("Windpipe") || o.name.Contains("Throat"); int k = right ? Chest : Pelvis; o.SetParent(parts[k].rb.transform, false); o.localPosition = parts[k].rest.inverse.MultiplyPoint3x4(at); o.localRotation = Quaternion.identity; organPart[i] = k; o.GetComponent<Renderer>().enabled = true; if (o.name.Contains("SmallGut")) Free(i, parts[k].rb.transform, .07f);
        }
        var g1 = GutRope.Make(organMaterial, c.transform, FromRest(Chest, new Vector3(.03f, .56f, .05f)), pe.transform, FromRest(Pelvis, new Vector3(-.03f, .54f, .05f)), .75f, .0145f, 26, new Color(.66f, .30f, .25f), true); g1.floor = Floor(c.position); g1.onSnap = () => Blood.I.Spray(pe.position, Vector3.up, 2); ropes.Add(g1);
        Vein(Chest, new Vector3(.012f, .87f, .14f), .24f); Vein(Pelvis, new Vector3(-.012f, .66f, .17f), .17f); Chunks(m.MultiplyPoint3x4(new Vector3(0, .8f, .1f)), rot * Vector3.forward, 4); hp = 0; lastHit = "RIPPED IN HALF"; Redraw(); Push(); Die(); Changed?.Invoke();
    }
    public bool CanSplit => !Halved && !parts[Chest].cut;
    /// <summary>Takes away everything above a height: the halves are modelled with a head, and he may have lost his.</summary>
    void Trim(Renderer r, int part, float top)
    {
        var f = r.GetComponent<MeshFilter>(); var m = f.sharedMesh = Instantiate(f.sharedMesh); var v = m.vertices; var up = new bool[v.Length]; for (int i = 0; i < v.Length; i++) up[i] = ToRest(part, r.transform.TransformPoint(v[i])).y > top;
        for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); var k = new List<int>(t.Length); for (int i = 0; i < t.Length; i += 3) if (!up[t[i]] && !up[t[i + 1]] && !up[t[i + 2]]) { k.Add(t[i]); k.Add(t[i + 1]); k.Add(t[i + 2]); } m.SetTriangles(k, s); }
    }
    public bool NearJoint(int part, Vector3 w, float d) => (FromRest(part, parts[part].tear) - w).magnitude < d;
    float Floor(Vector3 p) => Physics.Raycast(p, Vector3.down, out var h, 3, Blood.World, QueryTriggerInteraction.Ignore) ? h.point.y : home.y - 2;
    void Ring(Vector3 r, float w) // a bloody band around the tear
    {
        for (int k = 0; k < 4 && woundCount < wounds.Length; k++) { float a = k * Mathf.PI / 2 + .6f; wounds[woundCount] = new Vector4(r.x + Mathf.Cos(a) * w, r.y, r.z + Mathf.Sin(a) * w, w > .1f ? .058f : .04f); kinds[woundCount++] = new Vector4(0, 1, 1, 0); } Push();
    }
    void Spill()
    {
        var c = parts[Chest].rb.transform; var pe = parts[Pelvis].rb.transform; float floor = home.y - 2;
        if (Physics.Raycast(pe.position, Vector3.down, out var h, 3, Blood.World, QueryTriggerInteraction.Ignore)) floor = h.point.y;
        var gut = new Color(.66f, .30f, .25f); Vector3[] up = { new Vector3(.03f, .60f, .05f), new Vector3(-.05f, .60f, .04f), new Vector3(.07f, .59f, .0f) }, dn = { new Vector3(.05f, .54f, .05f), new Vector3(-.04f, .55f, .07f), new Vector3(-.07f, .53f, .02f) };
        for (int k = 0; k < 3; k++) { var r = GutRope.Make(organMaterial, c, FromRest(Chest, up[k]), pe, FromRest(Pelvis, dn[k]), .66f + .12f * k, k == 2 ? .009f : .0155f, 24, k == 2 ? new Color(.5f, .05f, .05f) : gut, k != 2); r.floor = floor; r.bowl = pe; r.bowlAt = pe.InverseTransformPoint(FromRest(Pelvis, new Vector3(0, .535f, .02f))); r.bowlR = .16f; var at = pe; r.onSnap = () => Blood.I.Spray(at.position, Vector3.up, 2); ropes.Add(r); }
        for (int i = 0; i < organs.Length; i++)
        {
            if (!organs[i]) continue; var n = organs[i].name; if (n.Contains("SmallGut") || n.Contains("Kidney_L")) Free(i, pe, .09f); else if (n.Contains("Stomach") || n.Contains("Liver") || n.Contains("Spleen") || n.Contains("Pancreas")) Free(i, c, .10f);
        }
    }
    /// <summary>An organ becomes its own soft-hanging body. With leash 0 it drops off completely.</summary>
    Rigidbody Free(int i, Transform to, float leash)
    {
        var o = organs[i]; if (!o || o.GetComponent<Rigidbody>()) return o ? o.GetComponent<Rigidbody>() : null; var rn = o.GetComponent<Renderer>(); rn.enabled = true; o.SetParent(null, true); litter.Add(o.gameObject); o.gameObject.layer = LayerMask.NameToLayer("Debris");
        var mf = o.GetComponent<MeshFilter>().sharedMesh.bounds; var col = o.gameObject.AddComponent<SphereCollider>(); col.center = mf.center; col.radius = Mathf.Min(mf.extents.x, Mathf.Min(mf.extents.y, mf.extents.z)) * .95f;
        var rb = o.gameObject.AddComponent<Rigidbody>(); rb.mass = .35f; rb.linearDamping = .6f; rb.angularDamping = 2; rb.maxDepenetrationVelocity = 1;
        if (leash > 0) { var j = o.gameObject.AddComponent<ConfigurableJoint>(); j.connectedBody = to.GetComponent<Rigidbody>(); j.anchor = mf.center; j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Limited; j.linearLimit = new SoftJointLimit { limit = leash }; j.linearLimitSpring = new SoftJointLimitSpring { spring = 260, damper = 14 }; j.breakForce = 130; }
        return rb;
    }
    // ------------------------------------------------------------ taking things out of him
    /// <summary>Can your hand get at it? The brain once the skull is open, the rest once he is ripped apart or opened up right there.</summary>
    bool Exposed(int i)
    {
        var o = organs[i]; if (!o || o.name.Contains("Eye") || o.name.Contains("SmallGut") || o.name.Contains("LargeGut") || o.name.Contains("Throat") || o.name.Contains("Windpipe")) return false; if (o.GetComponent<Rigidbody>()) return true; if (o.name.Contains("Brain")) return headOpen && !headGone; if (organPart[i] == Head) return false; if (Halved || parts[Chest].cut) return true; return spots.Exists(s => s.stage == 2 && s.organ == i);
    }
    public Vector3 OrganAt(int i) => organs[i].TransformPoint(organs[i].GetComponent<MeshFilter>().sharedMesh.bounds.center); public int Find(string n) => Organ(n);
    /// <summary>The organ closest to your hand that can be taken, or -1. The heart and the brain go first.</summary>
    public int OrganNear(Vector3 p, float reach)
    {
        int best = -1; float bd = reach; for (int i = 0; i < organs.Length; i++) { if (!organs[i]) continue; if (!Exposed(i) || organs[i].GetComponent<Squeeze>() is var q && q && q.grab.Held) continue; float d = (OrganAt(i) - p).magnitude; if (d > reach) continue; if (organs[i].name.Contains("Heart") || organs[i].name.Contains("Brain")) d -= .04f; if (d < bd) { bd = d; best = i; } } return best;
    }
    /// <summary>Your hand closes on it. It comes along, still tied on by a few veins until those tear.</summary>
    public Grab TakeOrgan(int i)
    {
        var o = organs[i]; var q = o.GetComponent<Squeeze>(); if (q) return q.grab; bool fresh = !o.GetComponent<Rigidbody>(); var from = o.parent; var at = OrganAt(i); var rb = Free(i, from, 0); foreach (var j in o.GetComponents<Joint>()) Destroy(j); q = o.gameObject.AddComponent<Squeeze>(); q.Begin(this, OrganName(i), rb); if (!fresh || !from) return q.grab;
        for (int k = 0; k < 2; k++) { var r = GutRope.Make(organMaterial, from, at - Vector3.up * .01f + from.right * (k * .014f - .007f), o, at, .16f + .03f * k, k == 0 ? .0036f : .0024f, 9, new Color(.42f, .03f, .035f), false); r.snap = 1.7f; r.floor = Floor(at); r.onSnap = () => { if (o) { Blood.I.Spray(OrganAt(i), Vector3.up, 2); Sfx.Play(Snd.Squish, OrganAt(i), 1, .8f); } }; ropes.Add(r); }
        Blood.I.Spray(at, Vector3.up, 2); Sfx.Play(Snd.Squish, at, 1, .9f); Bleeding(organPart[i] == Head ? Head : Halved || parts[Chest].cut ? organPart[i] : Chest, at, 10, 7); lastHit = OrganName(i) + " PULLED OUT"; hp = 0; Die(); Changed?.Invoke(); return q.grab;
    }
    /// <summary>It bursts in your fist.</summary>
    public void Smush(Squeeze q)
    {
        int i = Array.FindIndex(organs, o => o == q.transform); var c = q.Middle; var r = q.GetComponent<Renderer>(); foreach (var g in ropes) if (g && (g.a == q.transform || g.b == q.transform)) { g.a = g.a == q.transform ? null : g.a; g.b = g.b == q.transform ? null : g.b; g.onSnap = null; }
        Shatter(r, 12, c, Vector3.down * .2f, .55f); for (int k = 0; k < 6; k++) Blood.I.Spray(c, UnityEngine.Random.insideUnitSphere + Vector3.up * .3f, 2.5f); Chunks(c, Vector3.down * .3f, 3); Sfx.Play(Snd.Squish, c, 1, .7f); Sfx.Play(Snd.Squish, c, 1, 1.3f); lastHit = q.called + " SMUSHED"; if (i >= 0) { organs[i].gameObject.SetActive(false); Destroy(organs[i].gameObject); organs[i] = null; } Changed?.Invoke();
    }
    int Organ(string n) => Array.FindIndex(organs, o => o && o.name.Contains(n));

    readonly Rigidbody[] eyeBody = new Rigidbody[2]; readonly GutRope[] nerve = new GutRope[2]; readonly Vector3[] socket = new Vector3[2]; readonly bool[] eyeHeld = new bool[2]; public bool EyeOut(int s) => eyeOut[s]; public bool Nerve(int s) => nerve[s] && nerve[s].a;
    public Vector3 EyeAt(int s) { int i = Organ(s == 0 ? "Eye_R" : "Eye_L"); return eyeBody[s] ? eyeBody[s].position : i < 0 ? Vector3.one * 999 : organs[i].position; }
    /// <summary>The eye closest to your fingers, or -1.</summary>
    public int EyeNear(Vector3 p, float reach) { int best = -1; for (int s = 0; s < 2; s++) { if (eyeHeld[s] || headGone && !eyeBody[s]) continue; float d = (EyeAt(s) - p).magnitude; if (d < reach) { reach = d; best = s; } } return best; }
    /// <summary>Your fingers have the eye. It slides out, the nerve stretches behind it, and then it tears off.</summary>
    public void HoldEye(int s, Vector3 p, Quaternion r)
    {
        if (!eyeOut[s]) { if ((p - EyeAt(s)).magnitude < .028f) return; PopEye(s, Vector3.zero); Ail(5); lastHit = "EYE PULLED OUT"; parts[Head].rb.AddForce(parts[Head].rb.transform.forward * 1.6f, ForceMode.Impulse); if (hp <= 0) Die(); Changed?.Invoke(); }
        var b = eyeBody[s]; if (!b) return; if (!eyeHeld[s]) { eyeHeld[s] = true; var j = b.GetComponent<ConfigurableJoint>(); if (j) Destroy(j); b.isKinematic = true; if (nerve[s]) { nerve[s].snap = 2.5f; nerve[s].onSnap = () => { Blood.I.Spray(EyeAt(s), Vector3.up, 2); if (!headGone) Bleeding(Head, parts[Head].rb.transform.TransformPoint(socket[s]), 14, 8); Sfx.Play(Snd.Squish, EyeAt(s), 1, .8f); }; } }
        b.transform.position = b.position = Vector3.MoveTowards(b.position, p, .05f); if (Nerve(s)) { var at = parts[Head].rb.transform.TransformPoint(socket[s]); var d = b.position - at; if (d.magnitude > .15f) parts[Head].rb.AddForceAtPosition(d.normalized * Mathf.Min(60, (d.magnitude - .15f) * 320), at); }
    }
    public void DropEye(int s, Vector3 v)
    {
        if (!eyeHeld[s]) return; eyeHeld[s] = false; var b = eyeBody[s]; if (!b) return; b.isKinematic = false; b.linearVelocity = v; if (Nerve(s) && !headGone) Hang(s);
    }
    void Hang(int s) { var j = eyeBody[s].gameObject.AddComponent<ConfigurableJoint>(); j.connectedBody = parts[Head].rb; j.autoConfigureConnectedAnchor = false; j.anchor = Vector3.zero; j.connectedAnchor = socket[s]; j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Limited; j.linearLimit = new SoftJointLimit { limit = .15f }; j.breakForce = 25; }
    /// <summary>Electricity: every muscle jumps.</summary>
    public void Shock() { foreach (var p in parts) if (p.rb && !p.rb.isKinematic) p.rb.AddForce(UnityEngine.Random.insideUnitSphere * p.rb.mass * 2.2f, ForceMode.Impulse); }

    public void PopEye(int side, Vector3 dir, bool tied = true)
    {
        if (eyeOut[side]) return; eyeOut[side] = true; int i = Organ(side == 0 ? "Eye_R" : "Eye_L"); if (i < 0) return; var head = parts[Head].rb.transform; var at = organs[i].position; var rb = Free(i, head, 0); var f = head.forward; eyeBody[side] = rb; socket[side] = head.InverseTransformPoint(at);
        rb.mass = .05f; rb.position += f * .03f; rb.transform.position += f * .03f; rb.AddForce((f * 1.3f + Vector3.up * .5f + UnityEngine.Random.insideUnitSphere * .4f) * .05f, ForceMode.Impulse); Blood.I.Spray(at, f, 1); Bleeding(Head, at, 8, 4);
        if (tied && !headGone) { var r = GutRope.Make(organMaterial, head, at - f * .012f, organs[i], organs[i].position, .15f, .0028f, 9, new Color(.5f, .09f, .08f), false); r.snap = 1.6f; ropes.Add(r); nerve[side] = r; Hang(side); }
        Wound(Head, at, .025f, 1, false, 1);
    }
    /// <summary>A heavy blow: the top of the skull comes off and the brain shows.</summary>
    public void OpenHead(Vector3 dir)
    {
        if (headOpen || headGone) return; if (jawHang) { RipJaw(dir); foreach (float x in new[] { -.035f, 0, .035f }) Wound(Head, FromRest(Head, new Vector3(x, 1.062f, .08f)), .052f, 1, false, 1); } headOpen = true; Close(h => h.part == Head); Reveal(Head); Loose(skullCap, .3f, dir + Vector3.up * 1.5f); var top = FromRest(Head, new Vector3(0, 1.26f, 0)); Blood.I.Spray(top, dir + Vector3.up, 3); Bleeding(Head, top, 16, 9); Chunks(top, dir, 3); Redraw(); hp = 0; Die();
    }
    Rigidbody jawBody; bool jawHang; GutRope jawString, jawThread; public bool JawHangs => jawHang && !jawOff; public bool JawOff => jawOff; public Vector3 JawTip => jawBody ? jawBody.transform.TransformPoint(jawTip) : Vector3.zero; Vector3 jawTip; public const float JawOpen = 24;
    /// <summary>How far the loose jaw hangs open, in degrees.</summary>
    public float JawAngle => jawBody ? Vector3.SignedAngle(parts[Head].rb.transform.forward, jawBody.transform.forward, parts[Head].rb.transform.right) : 0;
    static bool InJaw(Vector3 r) => r.y < 1.083f + (.15f - r.z) * .10f + Mathf.Sin(r.x * 190) * .0025f && r.z > .012f && r.y > 1.003f + Mathf.Max(0, .075f - r.z) * .85f;
    void Mark(Vector3 r, float size, Vector4 kind) { int k = Slot(); wounds[k] = new Vector4(r.x, r.y, r.z, size); kinds[k] = kind; }
    /// <summary>A shot from the side breaks one hinge. That side hangs on a string of muscle, and the other side still holds.</summary>
    public void HangJaw(int s, Vector3 dir)
    {
        if (jawHang || jawOff || headGone || headOpen) return; jawHang = true; Reveal(Head); var head = parts[Head].rb; var jm = jaw.GetComponent<MeshFilter>().sharedMesh.bounds; var mid = ToRest(Head, jaw.transform.TransformPoint(jm.center)); var ex = jm.extents; var hinge = new Vector3(-s * ex.x * .85f, 1.074f, mid.z - ex.z * .7f);   // low, so the chin drops forward and not into the neck
        var loose = new Vector3(s * ex.x * .88f, mid.y + ex.y * .45f, mid.z - ex.z * .55f);
        var g = new GameObject("Loose jaw") { layer = gameObject.layer == 0 ? LayerMask.NameToLayer("Dummy") : gameObject.layer }; g.transform.SetPositionAndRotation(FromRest(Head, hinge), head.transform.rotation); g.transform.SetParent(transform, true); jaw.transform.SetParent(g.transform, true); jawTip = new Vector3(0, mid.y - ex.y * .5f, mid.z + ex.z) - hinge;
        Flap(g.transform, skin, skinMesh, ref skinTris[Head].i, hinge); Flap(g.transform, flesh, fleshMesh, ref fleshTris[Head].i, hinge); var box = g.AddComponent<BoxCollider>(); box.center = new Vector3(0, mid.y - ex.y * .30f, mid.z + ex.z * .64f) - hinge; box.size = new Vector3(ex.x * 1.5f, .040f, ex.z * 1.9f); foreach (var c in GetComponentsInChildren<Collider>(true)) if (c != box) Physics.IgnoreCollision(c, box);
        jawBody = g.AddComponent<Rigidbody>(); jawBody.mass = .45f; jawBody.angularDamping = 3; jawBody.linearDamping = .2f; jawBody.solverIterations = 20; jawBody.maxDepenetrationVelocity = 2; jawBody.interpolation = RigidbodyInterpolation.Interpolate; jawBody.linearVelocity = head.linearVelocity; var j = g.AddComponent<ConfigurableJoint>(); j.connectedBody = head; j.anchor = Vector3.zero; j.axis = Vector3.right; j.secondaryAxis = Vector3.up; j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited; j.lowAngularXLimit = new SoftJointLimit { limit = -JawOpen }; j.highAngularXLimit = new SoftJointLimit { limit = 2 }; j.angularYLimit = new SoftJointLimit { limit = 9 }; j.angularZLimit = new SoftJointLimit { limit = 17 }; j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = .01f; j.enablePreprocessing = false;
        g.AddComponent<JawFlap>().owner = this; var up = FromRest(Head, loose + new Vector3(-s * .006f, .028f, -.004f)); jawString = GutRope.Make(organMaterial, head.transform, up, g.transform, FromRest(Head, loose), .085f, .0052f, 10, new Color(.48f, .05f, .045f), true); jawThread = GutRope.Make(organMaterial, head.transform, up + head.transform.forward * .022f, g.transform, FromRest(Head, loose + new Vector3(0, -.004f, .03f)), .095f, .0021f, 10, new Color(.55f, .12f, .10f), false); jawString.snap = jawThread.snap = 9; ropes.Add(jawString); ropes.Add(jawThread);
        for (int k = 0; k < 4; k++) Mark(new Vector3(s * (.060f - k * .018f), 1.088f, .035f + k * .032f), .024f, new Vector4(0, 1, 1, 0));   // blood along the tear
        foreach (var q in new[] { new Vector3(-s * ex.x, mid.y - ex.y * .05f, mid.z - ex.z * .25f), new Vector3(-s * ex.x * .9f, mid.y - ex.y * .30f, mid.z + ex.z * .15f), new Vector3(-s * ex.x * .62f, mid.y - ex.y * .35f, mid.z + ex.z * .6f) }) Mark(q, .021f, new Vector4(1, 0, .6f, 0));   // the side that holds: bone through the skin
        var at = FromRest(Head, loose); Blood.I.Spray(at, dir, 2); Blood.I.Spray(at, Vector3.down, 1); Bleeding(Head, at, 22, 9); Chunks(at, dir, 1); lastHit = "JAW HANGING"; Redraw(); Push();
    }
    /// <summary>Moves the chin's own skin and muscle from the head onto the loose jaw.</summary>
    void Flap(Transform to, SkinnedMeshRenderer from, Mesh m, ref int[] tris, Vector3 origin)
    {
        var rest = new List<Vector3>(); m.GetUVs(1, rest); var n = m.normals; var col = m.colors; var keep = new List<int>(); var map = new Dictionary<int, int>(); var t = new List<int>(); var v = new List<Vector3>(); var vn = new List<Vector3>(); var vc = new List<Color>(); var vr = new List<Vector3>();
        for (int i = 0; i < tris.Length; i += 3)
        {
            if (!InJaw((rest[tris[i]] + rest[tris[i + 1]] + rest[tris[i + 2]]) / 3)) { keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]); continue; }
            for (int k = 0; k < 3; k++) { int a = tris[i + k]; if (!map.TryGetValue(a, out int b)) { b = map[a] = v.Count; v.Add(rest[a] - origin); vn.Add(n[a]); vc.Add(col[a]); vr.Add(rest[a]); } t.Add(b); }
        }
        tris = keep.ToArray(); var q = new Mesh { name = "Chin" }; q.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; q.SetVertices(v); q.SetNormals(vn); q.SetColors(vc); q.SetUVs(1, vr); q.SetTriangles(t, 0); q.RecalculateBounds(); var g = new GameObject("Chin " + from.name) { layer = to.gameObject.layer }; g.transform.SetParent(to, false); g.AddComponent<MeshFilter>().sharedMesh = q; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = from.sharedMaterial; chin.Add(r);
    }
    readonly List<Renderer> chin = new List<Renderer>();
    /// <summary>The last side lets go and the jaw drops. The muscle stays hanging from his head.</summary>
    public void RipJaw(Vector3 v)
    {
        if (!jawHang || jawOff) return; jawOff = true; var at = jawBody.position; var j = jawBody.GetComponent<ConfigurableJoint>(); if (j) Destroy(j); jawBody.transform.SetParent(null, true); foreach (var t in jawBody.GetComponentsInChildren<Transform>()) t.gameObject.layer = LayerMask.NameToLayer("Debris"); litter.Add(jawBody.gameObject); jawBody.angularDamping = .5f; jawBody.AddForce((v.normalized * .8f + Vector3.down * .4f) * jawBody.mass, ForceMode.Impulse); jawString.b = jawThread.b = null; for (int i = 0; i < parts.Length; i++) parts[i].bones = Array.FindAll(parts[i].bones, x => x != jaw);
        Blood.I.Spray(at, v + Vector3.down, 3); Blood.I.Spray(JawTip, Vector3.down, 1.5f); Bleeding(Head, at, 18, 11); Sfx.Play(Snd.Squish, at, 1, .8f); Sfx.Play(Snd.Crack, at, .8f); lastHit = "JAW RIPPED OFF"; Ail(6); if (hp <= 0) Die(); Changed?.Invoke();
    }
    /// <summary>The lower face is shot away: the jaw flies off and the skull and top teeth show.</summary>
    public void BlowJaw(Vector3 dir)
    {
        if (jawOff || headGone) return; if (jawHang) { RipJaw(dir); return; } jawOff = true; var c = new Vector3(0, 1.062f, .095f); var w = FromRest(Head, c); Reveal(Head); Loose(jaw, .3f, dir * .8f + Vector3.down * .3f + UnityEngine.Random.insideUnitSphere * .6f);
        foreach (float x in new[] { -.035f, 0, .035f }) Wound(Head, FromRest(Head, c + new Vector3(x, x == 0 ? -.004f : .006f, x == 0 ? .01f : -.02f)), x == 0 ? .058f : .046f, 1, false, 1);
        Blood.I.Spray(w, dir, 3); Blood.I.Spray(w, Vector3.down + dir * .4f, 2); Bleeding(Head, w, 20, 12); Chunks(w, dir, 2);
    }
    /// <summary>A shotgun up close: nothing above the neck is left.</summary>
    public void BurstHead(Vector3 dir)
    {
        if (headGone) return; Close(h => h.part == Head); RipJaw(dir); var c = FromRest(Head, new Vector3(0, 1.17f, .02f)); Reveal(Head); PopEye(0, dir, false); PopEye(1, dir, false); LetGo(dir);
        Shatter(headOpen ? openHead : parts[Head].piece, 28, c, dir, 1); Shatter(skull, 14, c, dir, 1.1f); if (!headOpen) Shatter(skullCap, 7, c, dir, 1.3f); if (!jawOff) Shatter(jaw, 4, c, dir, .9f); int b = Organ("Brain"); if (b >= 0) { var br = organs[b].GetComponent<Renderer>(); Shatter(br, 12, c, dir, .8f); br.enabled = false; }
        headGone = headOff = true; bleeds.RemoveAll(x => x.part == Head); parts[Head].cut = true; parts[Chest].loose = true; Reveal(Chest); foreach (var r in parts[Head].bones) if (r) r.enabled = false; foreach (var k in parts[Head].rb.GetComponentsInChildren<Collider>()) if (PartOf(k) == Head) k.enabled = false; Chunks(c, dir, 9);
        for (int k = 0; k < 4; k++) Blood.I.Spray(c, dir + UnityEngine.Random.insideUnitSphere * .9f + Vector3.up * .5f, 3); Ring(new Vector3(0, .99f, 0), .07f); Bleeding(Chest, FromRest(Chest, new Vector3(0, 1.0f, 0)), 20, 13); Redraw(); hp = 0; Die();
    }
    /// <summary>The head is about to be gone, so nothing may stay tied to it: eyes fly off and strings of flesh drop.</summary>
    void LetGo(Vector3 dir)
    {
        var head = parts[Head].rb.transform; float floor = Floor(head.position);
        for (int s = 0; s < 2; s++) { var e = eyeBody[s]; if (!e) continue; var j = e.GetComponent<ConfigurableJoint>(); if (j) Destroy(j); if (!eyeHeld[s]) { e.WakeUp(); e.linearVelocity = dir.normalized * 1.6f + Vector3.up * 1.2f + head.right * (s == 0 ? .7f : -.7f) + UnityEngine.Random.insideUnitSphere * .5f; } }
        foreach (var r in ropes) if (r && (r.a == head || r.b == head)) { if (r.a == head) r.a = null; if (r.b == head) r.b = null; r.onSnap = null; r.floor = floor; }
        foreach (var w in head.GetComponentsInChildren<Weapon>()) w.Unstick(); foreach (Transform t in head) if (t.name == "Nail") Destroy(t.gameObject); foreach (var a in head.GetComponentsInChildren<Shot>()) Destroy(a.gameObject);
    }
    /// <summary>Strings of flesh that are tied to a head that isn't there any more.</summary>
    public int Dangling { get { if (!headGone) return 0; int n = 0; var head = parts[Head].rb.transform; foreach (var r in ropes) if (r && (r.a == head || r.b == head)) n++; for (int s = 0; s < 2; s++) { var j = eyeBody[s] ? eyeBody[s].GetComponent<ConfigurableJoint>() : null; if (j && j.connectedBody == parts[Head].rb) n++; } return n; } }
    void Loose(Renderer r, float mass, Vector3 v)
    {
        if (!r || !r.transform.IsChildOf(transform)) return; r.enabled = true; r.transform.SetParent(null, true); r.gameObject.layer = LayerMask.NameToLayer("Debris"); var c = r.gameObject.AddComponent<MeshCollider>(); c.convex = true; c.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
        var rb = r.gameObject.AddComponent<Rigidbody>(); rb.mass = mass; rb.linearVelocity = v; rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 9; litter.Add(r.gameObject); for (int i = 0; i < parts.Length; i++) parts[i].bones = Array.FindAll(parts[i].bones, x => x != r);
    }
    void Chunks(Vector3 at, Vector3 dir, int n)
    {
        for (int k = 0; k < n && litter.Count < 130; k++) { var g = Instantiate(chunks[UnityEngine.Random.Range(0, chunks.Length)]); g.SetActive(true); g.layer = LayerMask.NameToLayer("Debris"); g.transform.SetPositionAndRotation(at + UnityEngine.Random.insideUnitSphere * .05f, UnityEngine.Random.rotation); g.transform.localScale = Vector3.one * UnityEngine.Random.Range(.5f, 1.15f); g.AddComponent<SphereCollider>().radius = .014f; var rb = g.AddComponent<Rigidbody>(); rb.mass = .06f; rb.linearVelocity = (dir + UnityEngine.Random.insideUnitSphere + Vector3.up) * UnityEngine.Random.Range(.6f, 2f); litter.Add(g); }
    }

    bool Under(int i, int root) { while (i >= 0) { if (i == root) return true; if (parts[i].cut) return false; i = parts[i].parent; } return false; }
    public void Hold(int part, int delta) { parts[part].held += delta; }

    public void Tick(float dt)
    {
        if (!ready) return; Drain(dt); Sleep(dt); Talk(dt); bool limp = Limp;
        if (!limp)
        {
            if (Street) Panic(dt); else if (kind == Kind.Fighter) Think(dt); muscle = Stiff ? 1 : Mathf.MoveTowards(muscle, 1, dt * .55f); var r = parts[Pelvis].rb; float k = Mathf.Lerp(.25f, 1, muscle);
            r.AddForce(Vector3.ClampMagnitude((home - r.position) * 5200 * k - r.linearVelocity * 420, 2600)); r.AddForce(-Physics.gravity * 34 * k * .9f); Upright(r, homeRot, 520 * k, dt); if (!parts[Chest].cut) Upright(parts[Chest].rb, homeRot * chestRel, 380 * k, dt);
        }
        if (Mathf.Abs(noseNow - nose) > .002f) { noseNow = Mathf.Lerp(noseNow, nose, 1 - Mathf.Exp(-dt * 30)); foreach (var r in new[] { skin, flesh }) { r.SetBlendShapeWeight(0, Mathf.Max(0, noseNow) * 100); r.SetBlendShapeWeight(1, Mathf.Max(0, -noseNow) * 100); } }
        bool wide = Hand.Sideways(this) > .05f;   // hands going apart left and right open him down the middle, never at the waist
        for (int i = 1; i < parts.Length; i++)
        {
            var p = parts[i]; if (!p.joint) continue; var d = p.joint.slerpDrive; d.positionSpring = springs[i] * (limp ? .0f : muscle * muscle * Strong); d.positionDamper = limp ? 1.2f : springs[i] * .07f * Strong; p.joint.slerpDrive = d;
            if (wide && (i <= Head || i == 3 || i == 6)) { p.strain = 0; continue; } bool a = false, b = false; for (int q = 0; q < parts.Length; q++) if (parts[q].held > 0) { if (Under(q, i)) a = true; else b = true; } // ripped by pulling both sides, or against his own weight
            if (a && (b || !limp && i != Chest) && !((i == 3 || i == 6) && parts[3].held > 0 && parts[6].held > 0)) { p.strain += (p.joint.currentForce.magnitude > (i == Chest ? 1500 : 1100) && Hand.Tug(this) > (a && b ? .28f : .18f) ? 1 : -2) * dt; p.strain = Mathf.Max(0, p.strain); if (p.strain > .45f) Sever(i, Vector3.zero); } else p.strain = 0;
        }
        for (int i = bleeds.Count - 1; i >= 0; i--)
        {
            var b = bleeds[i]; b.left -= dt; b.acc += dt * b.rate * Mathf.Clamp01(b.left / 4); if (b.acc >= 1) { b.acc = 0; Blood.I.Drop(parts[b.part].rb.transform.TransformPoint(b.local) + UnityEngine.Random.insideUnitSphere * .012f, parts[b.part].rb.GetPointVelocity(parts[b.part].rb.position) * .5f, .8f); }
            if (b.left <= 0) bleeds.RemoveAt(i);
        }
        if (!Application.isPlaying) foreach (var r in ropes) r.Tick(dt);
    }
    /// <summary>Turns him back upright. The push is worked out for where he will be after this step, so it can never overshoot and make him shake.</summary>
    static void Upright(Rigidbody rb, Quaternion want, float k, float dt)
    {
        (want * Quaternion.Inverse(rb.rotation)).ToAngleAxis(out float a, out var ax); if (a > 180) a -= 360; if (float.IsInfinity(ax.x)) { a = 0; ax = Vector3.up; } float c = k * .09f; var t = rb.inertiaTensor; float i = Mathf.Min(t.x, Mathf.Min(t.y, t.z));
        rb.AddTorque(Vector3.ClampMagnitude((ax * (a * Mathf.Deg2Rad * k) - rb.angularVelocity * (c + k * dt)) / (1 + (c * dt + k * dt * dt) / i), 260));
    }
    void FixedUpdate() => Tick(Time.fixedDeltaTime);
    float Strong => kind == Kind.Frozen ? 3 : kind == Kind.Fighter ? 1.7f : 1;
    public void CleanUp() { foreach (var w in GetComponentsInChildren<Weapon>()) w.Unstick(); foreach (var r in ropes) if (r) Destroy(r.gameObject); foreach (var g in litter) if (g) Destroy(g); Destroy(gameObject); }
}
