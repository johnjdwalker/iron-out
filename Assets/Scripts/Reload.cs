using System.Linq;
using UnityEngine;

/// <summary>A magazine, shell or clip: taken from the belt, held in the free hand and pushed into the gun.</summary>
public class Ammo : MonoBehaviour
{
    public string gun; public bool spent; public int left; public Grab grab; public static readonly Vector3 Small = new Vector3(.78f, .78f, .55f); Renderer[] looks;
    /// <summary>Just the looks, centered on its middle: the gun's own magazine in its own colors, or a model from the Ammo folder.</summary>
    public static GameObject Look(Reload r, out Vector3 size)
    {
        var root = new GameObject("Ammo " + r.D.name); var m = r.mag; if (!m) { var g = Instantiate(Resources.Load<GameObject>("Ammo/" + r.load), root.transform, false); g.transform.localScale = r.feed == Reload.Feed.Six ? Small : Vector3.one * (r.D.name == "Derringer" ? .62f : 1); size = Vector3.Scale(g.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size, g.transform.localScale); return root; }
        var c = new GameObject("Model"); c.transform.SetParent(root.transform, false); var mesh = m.model.GetComponent<MeshFilter>().sharedMesh; c.transform.localPosition = -mesh.bounds.center; c.AddComponent<MeshFilter>().sharedMesh = mesh; var n = c.AddComponent<MeshRenderer>(); n.sharedMaterials = m.body.sharedMaterials; var b = new MaterialPropertyBlock(); for (int i = 0; i < n.sharedMaterials.Length; i++) { m.body.GetPropertyBlock(b, i); n.SetPropertyBlock(b, i); } size = mesh.bounds.size; return root;
    }
    public static Ammo Make(Reload r, Vector3 at, Quaternion rot)
    {
        var g = Look(r, out var size); g.transform.SetPositionAndRotation(at, rot); foreach (var t in g.GetComponentsInChildren<Transform>()) t.gameObject.layer = LayerMask.NameToLayer("Grab"); var box = g.AddComponent<BoxCollider>(); box.size = Vector3.Max(size, Vector3.one * .015f); var rb = g.AddComponent<Rigidbody>(); rb.mass = .25f; var a = g.AddComponent<Ammo>(); a.gun = r.D.name; a.left = r.D.rounds; a.looks = g.GetComponentsInChildren<Renderer>(); a.grab = g.AddComponent<Grab>(); a.grab.handle = true; a.grab.grip = r.mag ? new Vector3(0, -size.y * .22f, 0) : Vector3.zero;
        a.grab.onGrab = () => { box.isTrigger = true; a.CancelInvoke(); }; a.grab.onRelease = () => { box.isTrigger = false; a.Show(true); a.Invoke(nameof(Gone), 10); }; return a;   // in your hand it never bumps the gun
    }
    public void Show(bool on) { foreach (var r in looks) r.enabled = on; }
    public void Gone() => Destroy(gameObject);
}

/// <summary>Reloading by hand. Magazine guns: A drops it, push a new one in, pull the slide or handle back. What is left in a magazine stays in it, and a round stays in the chamber. Shotguns take shells one by one. Revolvers, break guns and bolt guns open first.</summary>
public partial class Reload : MonoBehaviour
{
    public enum Feed { None, Mag, Shell, Quick, Six, Break } int waiting;
    public Gun g; public Weapon w; public ItemDef D; public Feed feed; public BuildPart mag; public string load; public bool In = true, Rack, Open; public bool Riding { get; private set; } public bool Ready => feed == Feed.None || (In || g.rounds > 0) && !Rack && !Open && !Riding && !Spinning; public bool Locked => g.rounds == 0 && !Rack; public bool Busy => Rack || Open || open > 0 || pull > 0;
    Vector3 magAt, way, boltAt, handleAt, hinge; Transform bolt, handle; BuildPart[] tip = new BuildPart[0]; float open, pull, from; Hand puller; bool back; Sign hint; bool canRack;
    public Vector3 Way => way; public Vector3 MagSeat => transform.TransformPoint(magAt); public Vector3 Port { get; private set; } public Vector3 PortAt => transform.TransformPoint(Port);
    /// <summary>Where the free hand takes hold to load the first round.</summary>
    public Vector3 Anchor => handle ? handle.position + transform.right * .02f : bolt ? transform.TransformPoint(bolt.localPosition + new Vector3(0, 0, D.action == "Bolt" ? 0 : -bolt.GetComponent<BuildPart>().model.GetComponent<MeshFilter>().sharedMesh.bounds.extents.z + .025f)) : transform.position;
    static Bounds Box(BuildPart p) => p.model.GetComponent<MeshFilter>().sharedMesh.bounds;
    public void Begin(Gun gun)
    {
        g = gun; w = g.w; D = w.def; BuildPart Part(string n) => w.parts.Find(p => p.def.name == n); mag = Part("Magazine") ?? (D.name == "RailGun" ? Part("Cell") : null); var act = string.IsNullOrEmpty(D.action) ? null : Part(D.action); if (act) { bolt = act.transform; boltAt = act.def.Center; } bool ej = D.eject != null && D.eject.Length > 2; var e = ej ? PartDef.V(D.eject, 0) : Vector3.zero;
        if (mag) { feed = Feed.Mag; magAt = Box(mag).center; way = magAt.x < -.05f ? Vector3.left : magAt.y > .01f ? Vector3.up : Vector3.down; canRack = ej && !D.heavy; }
        else if (D.fire is "energy" or "shock" or "web") { feed = Feed.None; return; }
        else if (D.pump && !D.bolt || D.action is "Loop" || D.fire == "grenade") { feed = Feed.Shell; load = D.fire == "grenade" ? "Grenade" : D.action == "Loop" ? "Round" : "Shell"; Port = D.fire == "grenade" ? boltAt : new Vector3(0, e.y - .03f, e.z); }
        else if (D.action == "Cylinder") BeginCylinder();
        else if (D.action is "Slide" or "Bolt") { feed = Feed.Quick; load = "Clip"; Port = new Vector3(0, .055f, e.z); canRack = true; }
        else { feed = Feed.Break; load = "Shell"; tip = w.parts.Where(p => p.def.name is "Barrel" or "Foreend").ToArray(); var b = Box(Part("Barrel")); hinge = new Vector3(0, b.min.y, b.min.z + .035f); Port = new Vector3(0, b.center.y + .03f, b.min.z - .02f); }
        if (canRack && D.action != "Slide" && D.action != "Bolt") { handleAt = new Vector3(Mathf.Abs(e.x) < .01f ? .022f : e.x, e.y > 0 ? e.y : .02f, e.z + .012f); var h = Instantiate(Resources.Load<GameObject>("Ammo/ChargeHandle"), transform, false); h.name = "Charge handle"; handle = h.transform; handle.localPosition = handleAt; foreach (Transform t in h.GetComponentsInChildren<Transform>()) t.gameObject.layer = gameObject.layer; }
        hint = Sign.Make(transform, new Vector3(0, .105f, D.Grip.z), Quaternion.identity, .0125f, new Color(.4f, 1, .9f), ""); g.w.grab.onRelease += () => { if (hint) hint.Text = ""; Stop(); };
    }
    void Stop() { if (puller && puller.rack == this) puller.rack = null; puller = null; back = false; if (Riding) Ride(false, 0, null); }
    string Say(Hand h)
    {
        string a = h.right ? "A" : "X", pullIt = D.action == "Slide" ? "PULL THE SLIDE BACK" : D.action == "Bolt" ? "PULL THE BOLT BACK" : "PULL THE HANDLE BACK"; if (feed == Feed.Six) return SayCylinder(a, h.right ? "B" : "Y"); if (Rack) return pullIt; if (!In) return "NEW MAG IS ON YOUR BELT"; if (Open) return feed == Feed.Break && g.rounds > 0 ? a + " OR A FLICK UP CLOSES IT" : "AMMO IS ON YOUR BELT"; if (g.rounds > 0) return ""; return feed == Feed.Mag ? a + " DROPS THE MAG" : feed is Feed.Quick or Feed.Break ? a + " OPENS IT" : "PUSH IN AMMO FROM YOUR BELT";
    }
    /// <summary>Every frame while you hold the gun.</summary>
    public void Tick(Hand h, float dt)
    {
        var f = h.other; if (hint) hint.Text = Say(h);
        if (feed == Feed.Six) TickCylinder(h, f, dt); if (feed == Feed.Break) { openFor = Open ? openFor + dt : 0; if (openFor > .5f && Vector3.Dot(h.Spin, transform.right) < -7) Shut(h); }
        if (h.ADown && !puller) { if (feed == Feed.Six) { if (Open) Shut(h); else if (!Spinning) OpenUp(); } else if (feed == Feed.Mag && In && !Riding) DropMag(); else if (feed is Feed.Quick or Feed.Break && !Rack) { if (Open) { Open = false; Sfx.Play(Snd.Click, transform.position); } else if (g.rounds < D.rounds) OpenUp(); } else { Sfx.Play(Snd.Click, transform.position, .4f); h.Buzz(.2f, .03f); } }
        var a = f.held ? f.held.GetComponent<Ammo>() : null; if (a && (a.spent || a.gun != D.name)) a = null;
        if (feed == Feed.Mag && !In) Push(a, f); else if (a && (feed == Feed.Shell && g.rounds < D.rounds || feed is Feed.Six or Feed.Break && Open && !Full || feed == Feed.Quick && Open) && (a.transform.position - PortAt).magnitude < .085f)
        {
            Use(a, f); Sfx.Play(Snd.Snap, transform.position, .8f, 1.3f); h.Buzz(.4f, .04f); f.Buzz(.6f, .05f); if (feed == Feed.Six) Chamber(); else if (feed == Feed.Break) g.rounds++; else if (feed == Feed.Shell) { if (g.rounds++ == 0 && D.pump) g.Empty(); } else { Open = false; waiting = D.rounds; if (canRack) Rack = true; else g.rounds = D.rounds; }
        }
        if (puller)
        {
            float z = transform.InverseTransformPoint(puller.Palm).z; pull = Mathf.Clamp01((from - z) / .055f); if (pull > .9f && !back) { back = true; Sfx.Play(Snd.Rack, transform.position); puller.Buzz(.7f, .05f); h.Buzz(.4f, .04f); }
            if (puller.rack != this || back && pull < .25f) { if (back) { Rack = false; g.rounds = waiting; Sfx.Play(Snd.Click, transform.position, 1, .8f); h.Buzz(.6f, .05f); } if (puller.rack == this) puller.rack = null; puller = null; back = false; }
        }
        else pull = Mathf.MoveTowards(pull, 0, dt * 14);
    }
    void DropMag() { var a = Ammo.Make(this, MagSeat + transform.TransformDirection(way) * .05f, transform.rotation); bool one = canRack && g.rounds > 0 && !Rack; a.left = Rack ? waiting : Mathf.Max(0, g.rounds - (one ? 1 : 0)); a.spent = a.left == 0; a.grab.rb.linearVelocity = w.rb.linearVelocity + transform.TransformDirection(way) * 1.1f; a.grab.locked = a.spent; foreach (var c in GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(a.GetComponent<Collider>(), c); a.Invoke(nameof(Ammo.Gone), a.spent ? 8 : 25); In = false; Rack = false; g.rounds = one ? 1 : 0; mag.gameObject.SetActive(false); Sfx.Play(Snd.Click, transform.position); w.grab.main.Buzz(.4f, .05f); }
    void OpenUp() { int n = feed == Feed.Break ? D.rounds - g.rounds : 0; Open = true; if (feed == Feed.Six) Dump(); else if (feed != Feed.Break) g.rounds = 0; for (int k = 0; k < n; k++) g.Shell(); Sfx.Play(Snd.Rack, transform.position); w.grab.main.Buzz(.4f, .05f); }
    void Use(Ammo a, Hand f) { f.LetGo(); a.gameObject.SetActive(false); Destroy(a.gameObject); }
    /// <summary>Close to the opening, the magazine runs on rails: it follows your hand in until it clicks.</summary>
    void Push(Ammo a, Hand f)
    {
        if (!a) { if (Riding) Ride(false, 0, null); return; } var d = transform.InverseTransformPoint(a.transform.position) - magAt; float along = Vector3.Dot(d, way), side = (d - way * along).magnitude; if (!Riding) { if (side < .055f && along > -.03f && along < .12f) f.Buzz(.3f, .03f); else return; } else if (side > .10f || along > .16f) { Ride(false, 0, a); return; }
        if (along < .022f) { Ride(false, 0, a); Use(a, f); mag.gameObject.SetActive(true); mag.transform.localPosition = mag.def.Center; In = true; Sfx.Play(Snd.Snap, transform.position, 1, .8f); w.grab.main.Buzz(.7f, .06f); f.Buzz(.7f, .06f); if (canRack && g.rounds == 0) { Rack = true; waiting = a.left; } else g.rounds += a.left; return; } Ride(true, along, a);
    }
    void Ride(bool on, float along, Ammo a) { Riding = on; if (a) a.Show(!on); if (!In) mag.gameObject.SetActive(on); mag.transform.localPosition = mag.def.Center + way * along; }
    /// <summary>An empty hand closing on the slide. True when it took hold.</summary>
    public bool Take(Hand h) { if (!Rack || puller || h.held || (h.Palm - Anchor).magnitude > .13f) return false; puller = h; h.rack = this; from = transform.InverseTransformPoint(h.Palm).z; back = false; h.Buzz(.4f, .04f); Sfx.Play(Snd.Click, transform.position, .5f); return true; }
    void LateUpdate()
    {
        if (!g || feed == Feed.None) return; open = Mathf.MoveTowards(open, Open ? 1 : 0, Time.deltaTime * 7); float s = Mathf.Max(pull, open);
        if (handle) handle.localPosition = handleAt + Vector3.back * .05f * Mathf.Max(pull, g.slide); else if (bolt && D.action is "Slide" or "Bolt") { if (s > 0) bolt.localPosition = boltAt + Vector3.back * D.travel * Mathf.Max(s, D.action == "Slide" ? g.slide : 0); } else if (feed == Feed.Six) DrawCylinder(); if (feed == Feed.Six) bolt.localPosition = boltAt + new Vector3(-.034f, -.006f, 0) * open;
        foreach (var p in tip) { var q = Quaternion.Euler(28 * open, 0, 0); p.transform.localRotation = q; p.transform.localPosition = hinge + q * (p.def.Center - hinge); }
    }
}

/// <summary>The belt on your waist. It always carries what the gun in your hand takes, on the side of your free hand.</summary>
public class AmmoBelt : MonoBehaviour
{
    public static AmmoBelt I; PlayerBody B; Reload now; bool right; readonly Transform[] slots = new Transform[3]; readonly float[] back = new float[3]; Transform belt;
    public static void Put(PlayerBody b) { I = b.gameObject.AddComponent<AmmoBelt>(); I.B = b; I.belt = Instantiate(Resources.Load<GameObject>("Ammo/Belt"), b.bones[0], false).transform; I.belt.name = "Ammo belt"; I.belt.localPosition = new Vector3(0, .115f, 0); foreach (var t in I.belt.GetComponentsInChildren<Transform>()) t.gameObject.layer = b.gameObject.layer; }
    static Reload Of(Hand h) { var g = h.held && h.held.main == h ? h.held.GetComponent<Gun>() : null; return g && g.re && g.re.feed != Reload.Feed.None ? g.re : null; }
    void LateUpdate()
    {
        belt.localScale = B.suit ? new Vector3(1.15f, 1, 1.17f) : Vector3.one; var r = Of(B.right); bool free = false; if (r) free = false; else if (r = Of(B.left)) free = true; if (r != now || free != right) Fill(r, free); for (int k = 0; k < 3; k++) if (back[k] > 0 && (back[k] -= Time.deltaTime) <= 0 && slots[k]) slots[k].gameObject.SetActive(true);
    }
    void Fill(Reload r, bool side)
    {
        now = r; right = side; for (int k = 0; k < 3; k++) { if (slots[k]) Destroy(slots[k].gameObject); slots[k] = null; back[k] = 0; if (!r) continue; float t = (30 + 26 * k) * Mathf.Deg2Rad * (side ? 1 : -1); var g = Ammo.Look(r, out var size); slots[k] = g.transform; g.transform.SetParent(belt, false); bool lie = !r.mag && r.load != "Clip"; g.transform.localRotation = Quaternion.Euler(0, t * Mathf.Rad2Deg + (r.mag ? 90 : 0), 0) * (lie ? Quaternion.Euler(-90, 0, 0) : Quaternion.identity); float tall = lie ? size.z : size.y; g.transform.localPosition = new Vector3(.207f * Mathf.Sin(t), .008f + Mathf.Max(.006f, tall * .5f - .045f), .165f * Mathf.Cos(t)); foreach (var q in g.GetComponentsInChildren<Transform>()) q.gameObject.layer = B.gameObject.layer; }
    }
    public Vector3 Slot(int k) => slots[k].position; public bool Has => now;
    /// <summary>The free hand closes at the belt: it comes away with one.</summary>
    public bool Give(Hand h)
    {
        if (!now || h.right != right || h.held) return false; int best = -1; float bd = .15f; for (int k = 0; k < 3; k++) if (slots[k] && back[k] <= 0) { float d = (slots[k].position - h.Palm).magnitude; if (d < bd) { bd = d; best = k; } } if (best < 0) return false;
        var a = Ammo.Make(now, slots[best].position, h.Rot); a.grab.Take(h); slots[best].gameObject.SetActive(false); back[best] = .7f; Sfx.Play(Snd.Tap, h.Palm, .6f, 1.5f); return true;
    }
}
