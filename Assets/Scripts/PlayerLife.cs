using System.Collections.Generic;
using UnityEngine;

/// <summary>What you picked in the menu.</summary>
public static class Settings
{
    /// <summary>Stab yourself and pull your own arms off. Off until you turn it on.</summary>
    public static bool SelfHurt { get => PlayerPrefs.GetInt("self.hurt", 0) == 1; set { PlayerPrefs.SetInt("self.hurt", value ? 1 : 0); PlayerPrefs.Save(); } }
}

/// <summary>Your own health. A suit protects you, and the red one heals you and grows your arms back.</summary>
public class PlayerLife : MonoBehaviour
{
    public static PlayerLife I; public float hp = 100, charge; public int downs; float since = 99, flash, dripIn; readonly float[] lost = new float[2], grow = { 1, 1 }; readonly bool[] stabbed = new bool[2]; readonly Vector4[] wounds = new Vector4[32], kinds = new Vector4[32]; int count; MaterialPropertyBlock block, tint; Renderer veil; Sign sign; readonly List<GameObject> arms = new List<GameObject>();
    PlayerBody B => PlayerBody.I; public bool Mender => B.suit && B.suit.def.power is "mend" or "claw"; public int Wounds => count; public GameObject LastArm => arms.Count > 0 ? arms[^1] : null;
    void Awake() { I = this; block = new MaterialPropertyBlock(); tint = new MaterialPropertyBlock(); }
    static int Side(Hand h) => h.right ? 0 : 1; public bool Lost(Hand h) => lost[Side(h)] > 0; public float Grown(int side) => grow[side];

    public void Hurt(float d, Vector3 at, bool self = false)
    {
        if (B.suit) { d *= Mender ? .3f : .45f; if (!self) charge = Mathf.Min(60, charge + d * 3); } hp -= d; if (Mender) hp = Mathf.Max(5, hp); since = 0; flash = Mathf.Max(flash, .35f + d / 40); B.left.Buzz(.7f, .1f); B.right.Buzz(.7f, .1f); if (hp <= 0) Down();
    }
    /// <summary>Knocked out: you wake up back at the bench, and he waits a little.</summary>
    readonly Vector4[] ends = new Vector4[32]; Anatomy.Track shot; GameObject skull; float dying, show; public bool HeadHole => skull; public bool Dying => dying > 0;
    /// <summary>Is a gun pointed at your own head?</summary>
    public bool AtHead(Vector3 m, Vector3 f) { var c = B.mirrorHead.TransformPoint(new Vector3(0, .17f, .03f)); var d = c - m; float t = Vector3.Dot(d, f); return d.magnitude < .55f && t > -.05f && (d - f * t).magnitude < .10f; }
    /// <summary>You shot yourself. Only counts with HURT MYSELF on.</summary>
    public bool ShotSelf(Vector3 m, Vector3 f, ItemDef gun, bool through)
    {
        bool head = AtHead(m, f); Vector3 at = m; int bone = -1; if (!head) { for (int k = 0; k < 30 && bone < 0; k++) { at = m + f * (k * .02f); if (Inside(at, null, out int b) > .01f && b <= 1) bone = b; } if (bone < 0) return false; } if (dying > 0) return true;
        if (!Settings.SelfHurt) { Shop.I.Say("That would have hit you! Turn on HURT MYSELF in the menu (Y) to make it count."); return true; } flash = 1.6f; B.left.Buzz(1, .4f); B.right.Buzz(1, .4f);
        if (!head) { Mark(bone, at, gun.pellets > 1 ? .045f : .022f); Blood.I.Spray(at, -f, 3); Sfx.Play(Snd.Squish, at); Hurt(Mathf.Min(70, gun.damage * Mathf.Min(gun.pellets, 5) * .8f), at, true); return true; }
        Anatomy.Ready(DummyStand.I.prefab); var h = B.mirrorHead; shot = Anatomy.Trace(2, h.InverseTransformPoint(m) + PlayerBody.Rest[2], h.InverseTransformDirection(f)); Sfx.Play(Snd.Squish, m, 1, .7f); Sfx.Play(Snd.Crack, m); if (shot != null) for (int k = 0; k < 3; k++) Blood.I.Spray(h.TransformPoint(shot.to - PlayerBody.Rest[2]), f, 3); hp = 1; dying = .8f; return true;
    }
    /// <summary>The hole stays a while after you wake up, so you can look at it in the mirror.</summary>
    void Skull()
    {
        if (shot == null) return; float r = .0135f; int a = Slot(), b = Slot(); wounds[a] = new Vector4(shot.from.x, shot.from.y, shot.from.z, r * 1.35f); wounds[b] = new Vector4(shot.to.x, shot.to.y, shot.to.z, r * 1.8f); kinds[a] = kinds[b] = new Vector4(1, 0, 1, 0); ends[a] = new Vector4(shot.to.x, shot.to.y, shot.to.z, r); ends[b] = Vector4.zero;
        skull = Anatomy.Tube(shot, B.mirrorHead, Matrix4x4.Translate(-PlayerBody.Rest[2]), r * 1.02f, r * 1.06f, LayerMask.NameToLayer("Mirror")); show = 60; shot = null; Push(); Shop.I.Say("It went right through your skull! You are back at the bench. Look in the mirror.");
    }
    void Down() { downs++; Heal(); flash = 1.6f; B.left.LetGo(); B.right.LetGo(); GetComponent<Rig>().Place(); if (DummyStand.I.dummy) DummyStand.I.dummy.Calm(4); Shop.I.Say("You got knocked out! You are back at the bench with full health."); Sfx.Play(Snd.Boom, B.head.position, .6f, .5f); }
    public void Heal() { hp = 100; count = 0; show = 0; if (skull) Destroy(skull); skull = null; for (int k = 0; k < 2; k++) { if (hanging[k] != null && hanging[k].hang) Destroy(hanging[k].hang.gameObject); hanging[k] = null; Whole(k); } Mend(); Push(); }

    void Push() { block.SetVectorArray("_Wounds", wounds); block.SetVectorArray("_WoundKind", kinds); block.SetFloat("_WoundCount", count); block.SetVectorArray("_WoundEnd", ends); saws.Push(block); foreach (var g in Saw.Grooves) if (g.Own && g.faces) g.faces.GetComponent<MeshRenderer>().SetPropertyBlock(block); B.skin.SetPropertyBlock(block); foreach (var s in stump) if (s) foreach (var r in s.GetComponentsInChildren<MeshRenderer>()) r.SetPropertyBlock(block); block.SetFloat("_Near", 1); foreach (var r in inside) if (r) r.SetPropertyBlock(block); block.SetFloat("_Near", 0); }   // what is under the skin only shows where you are cut
    void Mark(int bone, Vector3 w, float size) { int k = Slot(); var r = B.bones[bone].InverseTransformPoint(w) + PlayerBody.Rest[bone]; wounds[k] = new Vector4(r.x, r.y, r.z, size); kinds[k] = new Vector4(.42f, 0, 1, 1); Push(); }

    void Update()
    {
        float dt = Time.deltaTime; if (dying > 0 && (dying -= dt) <= 0) { Down(); Skull(); } show -= dt; since += dt; bool m = Mender; if (hp < 100 && since > (m ? .6f : 4)) hp = Mathf.Min(100, hp + (m ? 14 : 5) * dt);
        if (count > 0 && show <= 0 && since > (m ? 1 : 15)) { if (skull) { Destroy(skull); skull = null; for (int k = 0; k < count; k++) ends[k].w = 0; } float f = Mathf.Exp(-dt * (m ? 1.1f : .3f)); bool any = false; for (int k = 0; k < count; k++) { wounds[k].w *= f; if (wounds[k].w > .004f) any = true; } if (!any) { count = 0; Mend(); } Push(); }   // wounds close up
        for (int k = 0; k < 2; k++) { if (lost[k] > 0 && growing[k]) { grow[k] += dt / Regrow.Seconds; if (grow[k] < 1) growing[k].Grow(grow[k]); else { Whole(k); if (B.suit) Sfx.Play(Snd.Power, Shoulder(k), .6f, 1.4f); (k == 0 ? B.right : B.left).Buzz(.8f, .3f); } } else if (lost[k] > 0) { if (!Busy(k)) lost[k] += dt; if (lost[k] < 5 && (dripIn -= dt) < 0) { dripIn = .09f; Blood.I.Drop(Stub(k) + Random.insideUnitSphere * .02f, Random.insideUnitSphere * .6f, .9f); } if (lost[k] > (m ? 1.5f : 25)) { if (hanging[k] != null && hanging[k].hang) Sever(k == 0 ? B.right : B.left, hanging[k]); grow[k] = .0001f; growing[k] = Regrow.Begin(B, k, cutAt[k], stump[k]); } } }
        Inner(count > 0 && !B.suit);
        if (Settings.SelfHurt) { Stab(B.right, B.left); Stab(B.left, B.right); } Show(dt);
    }
    readonly Regrow[] growing = new Regrow[2]; readonly Vector3[] cutAt = new Vector3[2]; public Regrow Growing(Hand h) => growing[Side(h)];
    void Whole(int k) { if (growing[k]) Destroy(growing[k].gameObject); growing[k] = null; lost[k] = 0; grow[k] = 1; if (stump[k]) Destroy(stump[k]); stump[k] = null; from[k] = k == 0 ? 3 : 6; }
    public void Pose(int k, Vector3 s, Quaternion sq, Vector3 e, Quaternion eq, Vector3 w, Quaternion wq, Quaternion turned, Quaternion half) { if (growing[k]) growing[k].Pose(s, sq, e, eq, w, wq, turned, half); }
    Vector3 Stub(int k) => B.bones[from[k]].position; Vector3 Shoulder(int k) => B.bones[k == 0 ? 3 : 6].position;
    /// <summary>The closest spot on your own body: which bone, and how deep inside it the point is.</summary>
    float Inside(Vector3 p, Hand skip, out int bone)
    {
        float best = -9; int on = 0; void Try(Vector3 a, Vector3 b, float r, int k) { var ab = b - a; float d = r - (p - a - ab * Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f))).magnitude; if (d > best) { best = d; on = k; } }
        var bs = B.bones; var up = bs[1].up; Try(bs[0].position, bs[1].position, .135f, 0); Try(bs[1].position, bs[1].position + up * .30f, .15f, 1); foreach (int k in new[] { 3, 6 }) { if (skip && Side(skip) == (k == 3 ? 0 : 1) || lost[k == 3 ? 0 : 1] > 0) continue; Try(bs[k].position, bs[k + 1].position, .06f, k); Try(bs[k + 1].position, bs[k + 2].position, .05f, k + 1); } bone = on; return best;
    }
    void Stab(Hand h, Hand o)
    {
        int s = Side(h); var w = h.held ? h.held.GetComponent<Weapon>() : null; if (!w || !w.Pointed || w.Cutting != null || Time.time - Mathf.Max(sawnAt[0], sawnAt[1]) < 2.5f) { stabbed[s] = false; return; } var tip = w.Tip; float d = Inside(tip, h, out int bone);
        if (!stabbed[s] && d > .012f) { stabbed[s] = true; Mark(bone, tip, .026f); Blood.I.Spray(tip, -w.transform.up, 2); Sfx.Play(Snd.Squish, tip); h.Buzz(1, .15f); Hurt(Mathf.Clamp(w.def.damage * .35f, 8, 20), tip, true); } else if (stabbed[s] && d < -.02f) { stabbed[s] = false; Blood.I.Spray(tip, w.transform.up, 1); }
    }
    readonly Vector3[] holdAt = new Vector3[2]; readonly int[] holdBone = new int[2]; readonly float[] pulling = new float[2];
    /// <summary>Your hand closes on your other arm.</summary>
    public bool TakeOwn(Hand h)
    {
        if (!Settings.SelfHurt || Lost(h.other) || h.other.own) return false; int b = h.right ? 6 : 3; float best = .13f; int bone = -1; for (int k = b; k < b + 2; k++) { Vector3 a = B.bones[k].position, c = B.bones[k + 1].position - a, p = h.Palm - a; float u = Mathf.Clamp(Vector3.Dot(p, c) / c.sqrMagnitude, k == b ? .25f : 0, .9f), d = (p - c * u).magnitude; if (d < best) { best = d; bone = k; } }
        if (bone < 0) return false; int s = Side(h); holdBone[s] = bone; holdAt[s] = B.bones[bone].InverseTransformPoint(h.Palm); pulling[s] = 0; h.Buzz(.5f, .05f); return true;
    }
    /// <summary>Pull away and keep pulling, and it comes off.</summary>
    public void PullOwn(Hand h)
    {
        int s = Side(h); if (!Settings.SelfHurt || Lost(h.other)) { h.own = false; return; } float d = (h.Palm - B.bones[holdBone[s]].TransformPoint(holdAt[s])).magnitude; if (d > .08f) h.Buzz(Mathf.Clamp01(d * 3), .02f); if (d > .65f) { h.own = false; return; } pulling[s] = d > .20f ? pulling[s] + Time.deltaTime : 0; if (pulling[s] > .3f) Rip(h);
    }
    void Rip(Hand h)
    {
        var o = h.other; int b = o.right ? 3 : 6; h.own = false; var L = PlayerBody.Rest[b + 1] - PlayerBody.Rest[b]; CutOff(o, b, L * .14f, L.normalized, h);
    }
    readonly int[] from = { 3, 6 }; readonly GameObject[] stump = new GameObject[2]; public int From(int side) => from[side];
    public void Place(int side, Vector3 p, Quaternion q) { if (stump[side]) stump[side].transform.SetPositionAndRotation(p, q); if (hanging[side] != null && hanging[side].hang) hanging[side].hang.Follow(Time.deltaTime); }
    /// <summary>Your arm comes off at this place. The end stays on you, and the rest becomes something you can pick up.</summary>
    readonly Groove[] hanging = new Groove[2]; public Groove Hanging(Hand h) => hanging[Side(h)];
    /// <summary>The strap it was hanging on is cut too.</summary>
    public void Sever(Hand o, Groove g) { int k = Side(o); if (!g.hang) { CutOff(o, g.part, g.at, g.axis, null); return; } var rb = g.hang.GetComponent<Rigidbody>(); var gr = rb.GetComponent<Grab>(); gr.allow = null; g.hang.Release(); hanging[k] = null; lost[k] = .01f; var T = Seat(g.part); var w = T.position + T.rotation * g.at; var n = T.rotation * g.axis; rb.AddForce(n * .5f, ForceMode.VelocityChange); for (int q = 0; q < 3; q++) Blood.I.Spray(w, n + Random.insideUnitSphere * .7f, 3); Ache(8, w); }
    public void CutOff(Hand o, int seg, Vector3 at, Vector3 axis, Hand taker, Groove half = null)
    {
        int k = Side(o), b = o.right ? 3 : 6; bool again = lost[k] > 0; if (growing[k]) return; o.LetGo(); foreach (var x in Saw.Grooves.ToArray()) if (x.Own && x.part >= b && x.part < b + 3) { saws.Drop(x); if (x != half) Saw.Grooves.Remove(x); }
        var pf = DummyStand.I.prefab; var T = Seat(seg); var w = T.position + T.rotation * at; var n = T.rotation * axis; var old = again ? stump[k] : null; int last = again ? from[k] : b + 2; float end = again ? endAt[k] : 1, u = Vector3.Dot(at, Saw.Limb(seg).normalized) / Saw.Limb(seg).magnitude; var g = Meat.New("Your arm", w, T.rotation);
        var s = new GameObject("Stump"); s.transform.SetParent(transform, false); s.transform.SetPositionAndRotation(T.position, T.rotation); var at3 = new Vector3[9]; var q3 = new Quaternion[9]; at3[seg] = T.position; q3[seg] = T.rotation; for (int i = seg + 1; i < b + 3; i++) { q3[i] = q3[i - 1]; at3[i] = at3[i - 1] + q3[i - 1] * (PlayerBody.Rest[i] - PlayerBody.Rest[i - 1]); }   // it goes limp: no gaps at the joints
        for (int i = seg; i <= last; i++)
        {
            var piece = g.Add(i, at3[i], q3[i], i == seg ? u : 0, i == last ? end : 1); var src = new List<(Mesh m, Material mat, Vector3 at, bool flesh)>();
            if (again && i == last) foreach (Transform c in old.transform) src.Add((c.GetComponent<MeshFilter>().sharedMesh, c.GetComponent<MeshRenderer>().sharedMaterial, c.localPosition, c.name == "Flesh"));   // what is left from the cut before
            else { var inv = pf.parts[i].rb.transform.worldToLocalMatrix; void From(Renderer r, bool flesh) { if (r) src.Add((r.GetComponent<MeshFilter>().sharedMesh, r.sharedMaterial, inv.MultiplyPoint3x4(r.transform.position), flesh)); } From(pf.parts[i].piece, true); foreach (var r in pf.parts[i].bones) From(r, false); }
            foreach (var (mesh, mat, off, flesh) in src)
            {
                var p = at3[i] + q3[i] * off; var m = mesh; if (i == seg) { Slicer.Split(mesh, Quaternion.Inverse(q3[i]) * (w - p), Quaternion.Inverse(q3[i]) * n, !flesh, out var low, out m); if (low) { var z = Meat.Piece(low, mat, p, q3[i], s.transform, flesh, 0); if (flesh) Swell.On(z, w, n); } }
                if (m) { var z = g.Put(piece, m, mat, p, q3[i], flesh); if (flesh && i == seg) Swell.On(z, w, n); }
            }
        }
        if (old) Destroy(old); stump[k] = s; from[k] = seg; endAt[k] = u; cutAt[k] = PlayerBody.Rest[seg] + at; g.Shape(); arms.RemoveAll(x => !x); arms.Add(g.gameObject); if (taker) g.grab.Take(taker); if (half != null) { hanging[k] = half; g.grab.allow = _ => false; HangingArm.On(g.rb, half, block); } lost[k] = .01f; grow[k] = 0; for (int q = 0; q < count; q++) if (wounds[q].x * (k == 0 ? 1 : -1) > .2f) wounds[q].w = 0; Push(); for (int q = 0; q < 3; q++) Blood.I.Spray(w, n + Random.insideUnitSphere * .7f, 3); Sfx.Play(Snd.Crack, w); Sfx.Play(Snd.Squish, w, 1, .8f); B.left.Buzz(1, .4f); B.right.Buzz(1, .4f); Ache(again ? 4 : half != null ? 12 : 20, w);
    }
    readonly float[] endAt = { 1, 1 }, sawnAt = { -99, -99 }; /// <summary>Losing an arm hurts, but it never knocks you out.</summary>
    void Ache(float d, Vector3 at) => Hurt(Mathf.Min(d, Mathf.Max(0, hp - 8)), at, true);
    /// <summary>Where a part of your arm is now. The end that is left after a cut has a place of its own.</summary>
    public Transform Seat(int part) { int k = part < 6 ? 0 : 1; return stump[k] && part == from[k] ? stump[k].transform : B.bones[part]; } public bool Stumped(int part) => part >= 3 && stump[part < 6 ? 0 : 1] && part == from[part < 6 ? 0 : 1];
    /// <summary>Is there still arm here to cut? After a cut you can go on higher up, slice after slice.</summary>
    public bool CanSaw(Hand h, int part, float along) { int k = Side(h); if (lost[k] <= 0) return true; if (hanging[k] != null || growing[k]) return false; return part < from[k] || part == from[k] && along < endAt[k] * Saw.Limb(part).magnitude - .018f; }
    /// <summary>It waits with growing back while you hold a blade to it.</summary>
    bool Busy(int k) { if (!Settings.SelfHurt || Time.time - sawnAt[k] > 20) return false; var h = k == 0 ? B.left : B.right; var w = h.held ? h.held.GetComponent<Weapon>() : null; return w && w.def.edge && (h.Palm - Stub(k)).magnitude < .75f; }
    int Slot() { int k = count < wounds.Length ? count++ : Random.Range(0, wounds.Length); ends[k] = Vector4.zero; return k; }
    readonly Cuts saws = new Cuts(); public Cuts Saws => saws; void Mend() { saws.Clear(); Saw.Grooves.RemoveAll(x => x.Own && !x.hang); } float ache; public void Gash(Groove g, float more) { int side = g.part < 6 ? 0 : 1; if (lost[side] > 0) lost[side] = .01f; sawnAt[side] = Time.time; if (g.sore >= count) g.sore = -1; if (!g.hang) Saw.Open(g, saws, wounds, kinds, Slot); Push(); since = 0; ache += more * 12; if (ache > 4) { Ache(lost[side] > 0 ? ache * .3f : ache, Seat(g.part).position); ache = 0; } }
    SkinnedMeshRenderer inner; readonly List<Renderer> inside = new List<Renderer>();
    /// <summary>What is under your own skin: the same muscle and bones the dummy has. It is only drawn while you have a wound.</summary>
    void Inner(bool on)
    {
        if (!inner) { if (!on) return; var pf = DummyStand.I.prefab; inner = new GameObject("Your muscle").AddComponent<SkinnedMeshRenderer>(); inner.transform.SetParent(B.skin.transform.parent, false); inner.sharedMesh = pf.flesh.sharedMesh; inner.bones = B.bones; inner.rootBone = B.bones[1]; inner.localBounds = B.skin.localBounds; inner.sharedMaterial = pf.flesh.sharedMaterial; inner.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; inside.Add(inner); for (int i = 0; i < 9; i++) { if (i is 2 or 5 or 8) continue; foreach (var r in pf.parts[i].bones) { if (!r) continue; var e = new GameObject("Your bone"); e.transform.SetParent(B.bones[i], false); e.transform.localPosition = pf.parts[i].rb.transform.InverseTransformPoint(r.transform.position); e.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh; var z = e.AddComponent<MeshRenderer>(); z.sharedMaterial = r.sharedMaterial; inside.Add(z); } } Push(); }
        foreach (var r in inside) r.enabled = on;
    }

    void Show(float dt)
    {
        int layer = LayerMask.NameToLayer("Player"); if (!veil) { var g = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(g.GetComponent<Collider>()); g.name = "Hurt"; g.layer = layer; g.transform.SetParent(B.head, false); g.transform.localPosition = new Vector3(0, 0, .2f); g.transform.localScale = Vector3.one * 1.4f; veil = g.GetComponent<Renderer>(); veil.sharedMaterial = Resources.Load<Material>("Glow"); veil.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; sign = Sign.Make(B.head, new Vector3(0, -.19f, .55f), Quaternion.identity, .034f, Color.white, ""); sign.gameObject.layer = layer; }
        flash = Mathf.Max(0, flash - dt * 1.2f); veil.enabled = flash > .01f; if (veil.enabled) { tint.SetColor("_Color", new Color(.45f, .01f, .005f) * Mathf.Min(1, flash)); veil.SetPropertyBlock(tint); } string up = growing[0] ? growing[0].Stage : growing[1] ? growing[1].Stage : ""; bool low = hp < 99.5f || up != ""; if (sign.gameObject.activeSelf != low) sign.gameObject.SetActive(low); if (low) { sign.Text = up != "" ? "GROWING " + up : $"YOU  {Mathf.CeilToInt(hp)} HP"; sign.Color = Color.Lerp(new Color(1, .15f, .1f), new Color(.6f, 1, .6f), hp / 100); }
    }
}
