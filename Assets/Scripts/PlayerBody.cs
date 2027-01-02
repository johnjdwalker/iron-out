using System.Collections.Generic;
using UnityEngine;

/// <summary>The player's own body. It is the same gorilla as the dummy, with arms that follow the hands, and it can wear a suit.</summary>
public class PlayerBody : MonoBehaviour
{
    public static PlayerBody I; [System.NonSerialized] public Transform mirrorHead; float pulseWait; public static Hand[] Hands = new Hand[2]; public Transform head, bodyCollider; public Hand left, right; public Transform[] bones; public SkinnedMeshRenderer skin; public GorillaLocomotion.Player mover; public Weapon suit; public Vector3 start; bool turned; float[] fireAgain = new float[2]; readonly List<(BuildPart p, Vector3 at, Quaternion rot)> worn = new List<(BuildPart, Vector3, Quaternion)>(); Quaternion yaw = Quaternion.identity; readonly float[,] curl = new float[2, 3]; readonly SkinnedMeshRenderer[] gloves = new SkinnedMeshRenderer[2]; Material fur; float beam, beamWait, beamTick; LineRenderer[] big; Light beamLight;
    static readonly Vector3 SH = new Vector3(.238f, .885f, -.005f), EL = new Vector3(.350f, .52f, -.05f), WR = new Vector3(.345f, .125f, -.01f), Eye = new Vector3(0, 1.169f, .10f); public static readonly Vector3[] Rest = { new Vector3(0, .47f, 0), new Vector3(0, .58f, -.03f), new Vector3(0, 1, -.02f), SH, EL, WR, F(SH), F(EL), F(WR) };
    static Vector3 F(Vector3 v) => new Vector3(-v.x, v.y, v.z);
    void Awake() { I = this; Hands = new[] { left, right }; start = transform.position; if (head) yaw = Quaternion.Euler(0, head.eulerAngles.y, 0); mirrorHead = new GameObject("Mirror head").transform; mirrorHead.SetParent(bones[0].parent, false); if (!GetComponent<PlayerLife>()) gameObject.AddComponent<PlayerLife>(); AmmoBelt.Put(this); gameObject.AddComponent<PalmJets>(); }
    void Update()
    {
        float s = right.stick.x; if (Mathf.Abs(s) > .7f && !turned && !Vehicle.Mine) { turned = true; mover.Turn(Mathf.Sign(s) * 45); } if (Mathf.Abs(s) < .3f) turned = false;
        if (transform.position.y < -6 && !Vehicle.Mine) { GetComponent<Rigidbody>().linearVelocity = Vector3.zero; GetComponent<Rig>().Place(); }
        Beams();
    }
    public void LateUpdate() { Pose(Time.deltaTime); KeepBeams(); }
    public void Pose(float dt)
    {
        var ride = Vehicle.Mine ? Vehicle.Mine.transform.rotation : Quaternion.identity; if (Vehicle.Mine) { var lk = Quaternion.Inverse(ride) * head.rotation; yaw = ride * Quaternion.Slerp(Quaternion.Inverse(ride) * yaw, Quaternion.Euler(0, Mathf.Clamp(Mathf.DeltaAngle(0, lk.eulerAngles.y), -50, 50) * .5f, 0), 1 - Mathf.Exp(-dt * 30)); } else { float want = head.eulerAngles.y; yaw = Quaternion.Slerp(yaw, Quaternion.Euler(0, want, 0), 1 - Mathf.Exp(-dt * 9)); } var neck = head.position + head.rotation * new Vector3(0, -.07f, -.09f); var root = neck - yaw * (Eye + new Vector3(0, -.07f, -.09f)); if (bodyCollider) bodyCollider.position = new Vector3(head.position.x, head.position.y, head.position.z) + yaw * new Vector3(0, 0, -.08f);
        for (int i = 0; i < 2; i++) bones[i].SetPositionAndRotation(root + yaw * Rest[i], yaw); bones[2].SetPositionAndRotation(root + yaw * Rest[2], yaw); mirrorHead.SetPositionAndRotation(bones[2].position, Quaternion.Slerp(yaw, head.rotation, .9f)); bones[2].localScale = Vector3.one * .01f; // no head in front of your own eyes
        Arm(3, right, 1, root, dt); Arm(6, left, -1, root, dt);
    }
    /// <summary>Extra bones in your own skin only: one turns the forearm little by little, one sits halfway in the bend of the wrist. Without them the skin under the wrist folds into itself.</summary>
    public Transform[] twist; readonly float[] ease = new float[2]; public readonly float[] Turned = new float[2];
    void Arm(int b, Hand h, float side, Vector3 root, float dt)
    {
        var hr = h.transform.rotation; var wrist = h.transform.position - hr * new Vector3(0, -.01f, .085f); var s = root + yaw * Rest[b]; var d = wrist - s; float L1 = (Rest[b + 1] - Rest[b]).magnitude, L2 = (Rest[b + 2] - Rest[b + 1]).magnitude, D = Mathf.Max(d.magnitude, .05f); var n = d / D; var pole = yaw * new Vector3(side * .55f, -.45f, -.7f); pole = Vector3.ProjectOnPlane(pole, n).normalized; int gi = side > 0 ? 0 : 1; pole = Quaternion.AngleAxis(ease[gi], n) * pole; Vector3 e;   // the elbow swings along a little when you turn your hand
        if (D >= L1 + L2 - .002f) e = s + n * D * L1 / (L1 + L2); else { float a = (L1 * L1 - L2 * L2 + D * D) / (2 * D); e = s + n * a + pole * Mathf.Sqrt(Mathf.Max(0, L1 * L1 - a * a)); }
        Quaternion Look(Vector3 dir, Vector3 p) => Quaternion.LookRotation(dir, Vector3.ProjectOnPlane(p, dir)); var rp = new Vector3(side * .2f, 0, -1); bones[b].SetPositionAndRotation(s, Look(e - s, pole) * Quaternion.Inverse(Look(Rest[b + 1] - Rest[b], rp))); var fd = (wrist - e).normalized; var from = Vector3.ProjectOnPlane(pole, fd).normalized; var rest = Rest[b + 2] - Rest[b + 1]; var hq = hr * Quaternion.Inverse(Quaternion.Euler(12, 0, 0)); var fingers = new Vector3(side * .08f, -.72f, .69f); var flat = Quaternion.FromToRotation(hq * fingers, fd) * hq * Quaternion.FromToRotation(rest, fingers); float full = Vector3.SignedAngle(from, Vector3.ProjectOnPlane(flat * Vector3.ProjectOnPlane(rp, rest), fd), fd);   // how far the hand is turned, as if the wrist were straight
        full = Mathf.DeltaAngle(-55 * side, full) - 55 * side; ease[gi] = Mathf.Lerp(ease[gi], Mathf.Clamp((full + ease[gi]) * .35f, -45, 45), 1 - Mathf.Exp(-14 * dt)); float roll = full * .6f; Turned[gi] = full;   // the forearm turns along with the hand, so the wrist does not wring
        bones[b + 1].SetPositionAndRotation(e, Look(wrist - e, Quaternion.AngleAxis(roll, fd) * from) * Quaternion.Inverse(Look(Rest[b + 2] - Rest[b + 1], rp))); bones[b + 2].SetPositionAndRotation(wrist, hr * Quaternion.Inverse(Quaternion.Euler(12, 0, 0)));
        int g = side > 0 ? 0 : 1; float grown = PlayerLife.I ? PlayerLife.I.Grown(g) : 1; int first = PlayerLife.I ? PlayerLife.I.From(g) : b; var root2 = bones[first].position; Vector3 r0 = bones[b].position, r1 = bones[b + 1].position, r2 = bones[b + 2].position; if (grown < 1) PlayerLife.I.Place(g, root2, bones[first].rotation); for (int k = 0; k < 3; k++) { bool off = b + k >= first && grown < 1; bones[b + k].localScale = Vector3.one * (off ? .001f : 1); if (off) bones[b + k].position = root2; } if (twist != null && twist.Length == 4) { var q = Quaternion.AngleAxis(full - roll, fd) * bones[b + 1].rotation; var qs = suit ? bones[b + 1].rotation : q; twist[g * 2].SetPositionAndRotation(bones[b + 1].position, qs);   // inside a suit the arm stays with the metal
            twist[g * 2 + 1].SetPositionAndRotation(bones[b + 2].position, Quaternion.Slerp(qs, bones[b + 2].rotation, .5f)); if (grown < 1) PlayerLife.I.Pose(g, r0, bones[b].rotation, r1, bones[b + 1].rotation, r2, bones[b + 2].rotation, q, Quaternion.Slerp(q, bones[b + 2].rotation, .5f)); twist[g * 2].localScale = twist[g * 2 + 1].localScale = bones[b + 1].localScale; }   // an arm that was pulled off grows back out of the shoulder
        bool palm = suit && !Quiet && Free(h); bool hold = h.held || h.dummy; float[] goal = { hold ? Mathf.Lerp(.70f, .95f, h.trigger) : Mathf.Max(h.trigger, h.grip * .8f), hold ? .9f : h.grip, hold || h.buttonA || h.buttonB ? .85f : h.grip * .4f }; if (palm) goal[0] = goal[1] = goal[2] = 0;   // the hand opens to shoot out of the palm
        for (int f = 0; f < 3; f++) { curl[g, f] = Mathf.MoveTowards(curl[g, f], goal[f], dt * 10); skin.SetBlendShapeWeight(g * 3 + f, suit ? 0 : curl[g, f] * 100); if (gloves[g]) gloves[g].SetBlendShapeWeight(f, curl[g, f] * 100); }
    }
    /// <summary>Every piece goes onto the bone it covers, so the suit bends with you.</summary>
    public void Wear(Weapon w)
    {
        if (suit) TakeOff(); suit = w; foreach (var p in w.parts)
        {
            if (!p) continue; worn.Add((p, p.transform.localPosition, p.transform.localRotation)); string n = p.def.name; bool r = n.EndsWith("R"); int b = n.StartsWith("Belly") ? 0 : n.StartsWith("Shoulder") || n.StartsWith("Arm") ? (r ? 3 : 6) : n.StartsWith("Gauntlet") ? (r ? 4 : 7) : n.StartsWith("Glove") || n.StartsWith("Blaster") ? (r ? 5 : 8) : 1;
            bool hide = n == "Frame", top = n is "Helmet" or "Face" or "Mask" or "Eyes" or "Hood"; if (top) p.Layer("Mirror"); foreach (var q in p.GetComponentsInChildren<Renderer>()) q.enabled = !hide; foreach (var c in p.GetComponentsInChildren<Collider>()) c.enabled = false; p.transform.SetParent(top ? mirrorHead : bones[b], false); p.transform.localPosition = p.def.Center - Rest[top ? 2 : b];   // you only see your own helmet in the mirror
            p.transform.localRotation = Quaternion.identity;
            if (n.StartsWith("Glove")) { var g = new GameObject("Moving glove").AddComponent<SkinnedMeshRenderer>(); g.transform.SetParent(p.model, false); g.sharedMesh = p.model.GetComponent<MeshFilter>().sharedMesh; g.sharedMaterials = p.body.sharedMaterials; g.bones = new[] { bones[b], bones[b - 1] }; g.rootBone = bones[b]; g.localBounds = new Bounds(Vector3.zero, Vector3.one * .7f); var mb = new MaterialPropertyBlock(); for (int m = 0; m < g.sharedMaterials.Length; m++) { p.body.GetPropertyBlock(mb, m); g.SetPropertyBlock(mb, m); } p.body.enabled = false; gloves[r ? 0 : 1] = g; }
            if (n.StartsWith("Arm") || n.StartsWith("Gauntlet")) Sleeve(p, r ? 3 : 6); // the same glove, with fingers that follow yours
        }
        skin.SetBlendShapeWeight(6, 100); if (!fur) fur = skin.sharedMaterial; skin.sharedMaterial = Resources.Load<Material>("Undersuit"); foreach (var l in w.GetComponentsInChildren<LineRenderer>()) l.enabled = false; foreach (Transform t in w.transform) if (t.name == "Weld") t.gameObject.SetActive(false); Sfx.Play(Snd.Power, head.position); left.Buzz(.8f, .4f); right.Buzz(.8f, .4f);
    }
    readonly List<GameObject> sleeves = new List<GameObject>();
    /// <summary>The arm pieces bend together at the elbow, so there is never a gap between them.</summary>
    void Sleeve(BuildPart p, int b)
    {
        var s = new GameObject("Bending sleeve").AddComponent<SkinnedMeshRenderer>(); s.transform.SetParent(p.model, false); s.sharedMesh = p.model.GetComponent<MeshFilter>().sharedMesh; s.sharedMaterials = p.body.sharedMaterials; s.bones = new[] { bones[b], bones[b + 1] }; s.rootBone = bones[b + 1]; s.localBounds = new Bounds(Vector3.zero, Vector3.one * 1.1f);
        var mb = new MaterialPropertyBlock(); for (int m = 0; m < s.sharedMaterials.Length; m++) { p.body.GetPropertyBlock(mb, m); s.SetPropertyBlock(mb, m); } p.body.enabled = false; sleeves.Add(s.gameObject);
    }
    public void TakeOff()
    {
        if (!suit) return; beam = 0; foreach (var c in claws) if (c && c.grab) c.grab.LetGo(); skin.SetBlendShapeWeight(6, 0); skin.sharedMaterial = fur; foreach (var g in gloves) if (g) Destroy(g.gameObject); gloves[0] = gloves[1] = null; foreach (var s in sleeves) if (s) Destroy(s); sleeves.Clear(); foreach (var (p, at, rot) in worn) if (p) { if (p.transform.parent == mirrorHead) p.Layer("Grab"); p.transform.SetParent(suit.transform, false); p.transform.localPosition = at; p.transform.localRotation = rot; foreach (var q in p.GetComponentsInChildren<Renderer>()) q.enabled = true; foreach (var c in p.GetComponentsInChildren<Collider>()) c.enabled = true; } foreach (var l in suit.GetComponentsInChildren<LineRenderer>()) l.enabled = true; foreach (Transform t in suit.transform) t.gameObject.SetActive(true); worn.Clear(); suit = null; Sfx.Play(Snd.Snap, head.position);
    }
    static bool Free(Hand h) => h.grip > .5f && !h.held && !h.dummy;
    /// <summary>Right grip and A: right hand. Left grip and X: left hand. Both grips and A: the big one out of the chest.</summary>
    void Beams()
    {
        beamWait -= Time.deltaTime; if (!suit) { if (big != null) foreach (var b in big) b.enabled = false; if (beamLight) beamLight.enabled = false; return; }
        if (Quiet) { pulseWait -= Time.deltaTime; if (big != null) foreach (var b in big) b.enabled = false; if (beamLight) beamLight.enabled = false; if (suit.def.power == "claw") { Claws(right); Claws(left); } if (suit.def.power == "pulse" && pulseWait <= 0 && (right.ADown && Free(right) || left.ADown && Free(left))) Pulse(); return; }
        for (int k = 0; k < 2; k++) if (late[k] > 0) { var who = k == 0 ? right : left; if (PalmJets.Ready(who)) late[k] = 0; else if ((late[k] -= Time.deltaTime) <= 0) Blast(who, k == 0 ? 1 : 0); }   // a moment to see whether the trigger comes too: then you fly
        if (right.ADown && Free(right) && !PalmJets.Ready(right)) { if (Free(left) && !PalmJets.Ready(left)) { if (beamWait <= 0) { beam = 1.3f; beamWait = 2.2f; Sfx.Play(Snd.Power, head.position, .8f, 1.5f); Sfx.Play(Snd.Blast, head.position, 1, .6f); } } else late[0] = .07f; } if (left.ADown && Free(left) && !PalmJets.Ready(left)) late[1] = .07f;
        if (big == null) { big = new LineRenderer[2]; for (int k = 0; k < 2; k++) { var l = big[k] = new GameObject("Chest beam").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = Resources.Load<Material>("Glow"); l.positionCount = 2; l.numCapVertices = 6; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.startColor = l.endColor = k == 0 ? new Color(.25f, .9f, 1.9f) : new Color(1.6f, 2.2f, 2.6f); } beamLight = new GameObject("Beam light").AddComponent<Light>(); beamLight.transform.SetParent(transform, false); beamLight.type = LightType.Point; beamLight.range = 6; beamLight.color = new Color(.5f, .8f, 1); beamLight.intensity = 3.5f; }
        bool on = beam > 0; foreach (var b in big) b.enabled = on; beamLight.enabled = on; if (!on) return; beam -= Time.deltaTime; var core = suit.parts.Find(p => p && p.def.name == "Core"); var from = core ? core.transform.position + bones[1].forward * .03f : bones[1].position; var look = head.position + head.forward * (Physics.Raycast(head.position + head.forward * .25f, head.forward, out var seen, 22, Gun.Mask, QueryTriggerInteraction.Ignore) ? Mathf.Max(seen.distance + .25f, .8f) : 22); var dir = (look - from).normalized; var to = from + dir * 22;   // it lands on what you look at
        bool hit = Physics.SphereCast(from, .05f, dir, out var h, 22, Gun.Mask, QueryTriggerInteraction.Ignore); if (hit) to = from + dir * (h.distance + .05f); float w = Mathf.Clamp01(beam * 6) * Mathf.Clamp01((1.3f - beam) * 9) * (1 + .12f * Mathf.Sin(Time.time * 70)); for (int k = 0; k < 2; k++) { big[k].SetPosition(0, from); big[k].SetPosition(1, to); big[k].widthMultiplier = (k == 0 ? .17f : .075f) * w; } beamLight.transform.position = to - dir * .2f; left.Buzz(.8f, .03f); right.Buzz(.8f, .03f); GetComponent<Rigidbody>().AddForce(-dir * 2.2f, ForceMode.Acceleration);
        if (hit && (beamTick -= Time.deltaTime) <= 0) { beamTick = .09f; Weapon.Harmful(h.collider, h.point, h.normal, dir, 13, 15, Harm.Blast, .06f, true); Fx.I.Sparks(h.point, h.normal, 14, new Color(.5f, 1.3f, 2), 5); }
    }
    readonly Weapon[] claws = new Weapon[2]; public Weapon ClawsOut(Hand h) => claws[h.right ? 0 : 1];
    /// <summary>A pops the claws out of the right glove and back in, X does the left.</summary>
    void Claws(Hand h) { int k = h.right ? 0 : 1; if (!h.ADown || PlayerLife.I.Lost(h)) return; if (claws[k]) claws[k].PullIn(); else if (!h.held && !h.dummy && !h.own && !h.eyeOf) claws[k] = Weapon.Spring(h); }
    /// <summary>The cat suit, the healing suit and the clawed suit have no beams.</summary>
    readonly float[] late = new float[2]; public bool Quiet => suit && suit.def.power is "pulse" or "mend" or "claw";
    /// <summary>The cat suit lets out everything it soaked up.</summary>
    void Pulse()
    {
        pulseWait = 1.4f; float c = PlayerLife.I.charge; PlayerLife.I.charge = 0; var p = bones[1].position + bones[1].up * .2f; var k = new Color(1.3f, .35f, 2.6f); Fx.I.Flash(p, k, 24); for (int q = 0; q < 28; q++) { var d = Quaternion.Euler(0, q * 360f / 28, 0) * Vector3.forward; Fx.I.Puff(p + d * .3f, d * 6, k, .22f, .35f); if (q % 3 == 0) Fx.I.Line(p + d * .25f, p + d * 2.2f, k, .02f, .25f, true); }
        Boom.Push(p, 2.8f, 12 + c * .4f, 30 + c * .6f, Vector3.zero, transform); Sfx.Play(Snd.Blast, p, 1, .6f); Sfx.Play(Snd.Thunder, p, .5f, 1.3f);
    }
    readonly List<(LineRenderer l, Hand h)> shots = new List<(LineRenderer, Hand)>();
    /// <summary>The round light in the middle of the metal palm.</summary>
    public Vector3 Emitter(Hand h) { var n = h.right ? "BlasterR" : "BlasterL"; foreach (var p in suit.parts) if (p && p.def.name == n) return p.GetComponentInChildren<Renderer>().bounds.center - h.transform.up * .012f; return h.Palm - h.transform.up * .035f; }
    /// <summary>A beam stays stuck to the palm while you move.</summary>
    void KeepBeams() { for (int k = shots.Count - 1; k >= 0; k--) if (!shots[k].l || !suit) shots.RemoveAt(k); else shots[k].l.SetPosition(0, Emitter(shots[k].h)); }
    void Blast(Hand h, int k)
    {
        if (Time.time < fireAgain[k]) return; fireAgain[k] = Time.time + .45f; var dir = -h.transform.up; var from = Emitter(h); var help = Weapon.Aim(from, dir, 13, 14); if (help != Vector3.zero) dir = help; var c = new Color(.4f, 1.3f, 2.4f); var to = from + dir * 20; if (Physics.Raycast(from, dir, out var hit, 25, Gun.Mask, QueryTriggerInteraction.Ignore)) { to = hit.point; Weapon.Harmful(hit.collider, hit.point, hit.normal, dir, 24, 32, Harm.Blast, .05f, true); Fx.I.Sparks(hit.point, hit.normal, 30, c, 5); }
        shots.Add((Fx.I.Line(from, to, c, .045f, .14f, false), h)); shots.Add((Fx.I.Line(from, to, new Color(.7f, 1, 1.5f), .012f, .22f, true), h)); Fx.I.Flash(from, new Color(.5f, .8f, 1), 12); Sfx.Play(Snd.Blast, from); h.Buzz(1, .12f); GetComponent<Rigidbody>().AddForce(-dir * 1.1f, ForceMode.VelocityChange);
    }
}
