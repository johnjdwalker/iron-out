using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>The build platform. It shows the hologram, fills the shelves, and tells the player what to do next.</summary>
public class Shop : MonoBehaviour
{
    public static Shop I; public Transform rig, readySpot; public Transform[] shelves; public Sign board, title, mainColor, secondColor; public Renderer mainSwatch, secondSwatch; public int index; public SuitStand suitStand; public Transform tableSpot;
    public readonly List<BuildPart> parts = new List<BuildPart>(); readonly Dictionary<BuildPart, Renderer> ghosts = new Dictionary<BuildPart, Renderer>(); readonly List<GameObject> extra = new List<GameObject>(); readonly Dictionary<(BuildPart, int), GameObject> dots = new Dictionary<(BuildPart, int), GameObject>(); readonly Dictionary<BuildPart, GameObject> plugs = new Dictionary<BuildPart, GameObject>();
    public bool[] wired; public ItemDef Def => ItemDef.All[index]; public Weapon last; public int c1 = 0, c2 = 1; Material holo, glowM, wireM, beadM; string note = ""; float noteLeft; public bool Done { get; private set; } /// <summary>Everything was despawned: nothing on the shelves and no names.</summary>
    public bool Empty { get; private set; } public float Pulse => .6f + .4f * Mathf.Sin(Time.time * 5);

    static int homemade = -1; /// <summary>Do you press the parts yourself, or do they wait on the shelves?</summary>
    public static bool Homemade { get { if (homemade < 0) homemade = PlayerPrefs.GetInt("build.homemade", 1); return homemade == 1; } set { homemade = value ? 1 : 0; if (!Application.isBatchMode) { PlayerPrefs.SetInt("build.homemade", homemade); PlayerPrefs.Save(); } } }
    void Awake() => I = this;
    void Start() { holo = Resources.Load<Material>("Hologram"); glowM = Resources.Load<Material>("Glow"); wireM = Resources.Load<Material>("Wire"); beadM = Resources.Load<Material>("Bead"); Load(index); Swatches(); }
    public void Say(string s) { note = s; noteLeft = 4; }
    public void Next(int d) { Load((index + d + ItemDef.All.Length) % ItemDef.All.Length); }
    public void NextKind() { foreach (var n in ItemDef.Kinds) { int k = ItemDef.Find(n); if (k > index) { Load(k); return; } } Load(0); }
    public void Turn() { rig.Rotate(0, 45, 0); Sfx.Play(Snd.Click, rig.position); }

    /// <summary>Takes away the parts, their names and the hologram.</summary>
    void Clear()
    {
        foreach (var l in labels) if (l) Destroy(l.gameObject); labels.Clear(); foreach (var p in parts) if (p) { p.grab.LetGo(); Destroy(p.gameObject); } foreach (var g in extra) if (g) Destroy(g); foreach (var g in ghosts.Values) if (g) Destroy(g.gameObject); foreach (var g in dots.Values) if (g) Destroy(g); foreach (var g in plugs.Values) if (g) Destroy(g);
        parts.Clear(); extra.Clear(); ghosts.Clear(); dots.Clear(); plugs.Clear();
    }
    static readonly Color Todo = new Color(1, .62f, .2f); readonly List<Sign> labels = new List<Sign>(); public IEnumerable<Sign> Labels => labels.Where(l => l);
    /// <summary>The DESPAWN button: clears the build, all the names, and every finished thing you are not holding or wearing.</summary>
    public void Despawn() { Tidy(); Metal.Clear(); Clear(); Done = false; Empty = true; last = null; wired = new bool[0]; if (title) title.Text = ""; Sfx.Play(Snd.Hiss, rig.position); Fx.I.Flash(rig.position + Vector3.up * .4f, new Color(.4f, .8f, 1), 8); }
    /// <summary>Removes the finished things you left lying around. What you hold or wear stays.</summary>
    public void Tidy()
    {
        bool mine = false; Meat.Clear(); foreach (var w in Weapon.All.ToArray()) { if (!w || w.def.Suit || w.grab && w.grab.Held) continue; mine |= w == last; Fx.I.Puff(w.transform.position, Vector3.up * .3f, new Color(.3f, .6f, .9f), .25f, .5f); Destroy(w.gameObject); }
        if (mine && Done) { Clear(); last = null; Done = false; Empty = true; }
    }
    public void Load(int k)
    {
        Clear(); Empty = false; index = k; Done = false; var def = Def; wired = new bool[def.wires.Length / 2]; var root = Instantiate(Resources.Load<GameObject>("Parts/" + def.name)); var b = new Bounds(); bool first = true;
        foreach (var d in def.parts) { var t = root.transform.Find(d.name); var q = t.gameObject.AddComponent<BuildPart>(); q.Begin(d); parts.Add(q); if (d.attach) continue; if (first) { b = q.body.bounds; first = false; } else b.Encapsulate(q.body.bounds); }
        rig.localRotation = Quaternion.Euler(0, def.Gun ? 90 : 180, 0); rig.localPosition = new Vector3(0, def.Suit ? .09f : .88f - b.center.y, 0);
        foreach (var p in parts)
        {
            var g = new GameObject("Hologram " + p.def.name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(rig, false); g.transform.localPosition = p.def.Center + p.model.localPosition; g.GetComponent<MeshFilter>().sharedMesh = p.model.GetComponent<MeshFilter>().sharedMesh; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterials = Enumerable.Repeat(holo, p.body.sharedMaterials.Length).ToArray(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.enabled = !p.def.attach; ghosts[p] = r;
        }
        Shelve(); foreach (var p in parts) { p.transform.SetParent(null, true); if (Homemade && !p.def.gadget && !p.def.attach) { p.made = false; p.gameObject.SetActive(false); if (p.label) p.label.Color = Todo; } } Destroy(root); c1 = System.Array.FindIndex(ItemDef.Colors, c => c.Item1.Equals(def.colors[0], System.StringComparison.OrdinalIgnoreCase)); c2 = System.Array.FindIndex(ItemDef.Colors, c => c.Item1.Equals(def.colors[1], System.StringComparison.OrdinalIgnoreCase)); Swatches(); if (title) title.Text = def.title; Sfx.Play(Snd.Click, rig.position);
    }
    /// <summary>Lays the parts out on the shelves, each lying flat, with its name under it.</summary>
    void Shelve()
    {
        float[] level = { .80f, 1.28f, .32f }; int row = 0; float x = -1; const float end = 1f; float least = .34f; while (least > .14f && Rows(least) > shelves.Length * 3) least -= .02f;   // many small parts move closer together, so none ever share a place
        foreach (var p in parts.OrderBy(p => p.def.attach))
        {
            var mb = p.model.GetComponent<MeshFilter>().sharedMesh.bounds; var s = mb.size; int lo = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2, sm = -1; for (int k = 0; k < 3; k++) if (k != lo && (sm < 0 || s[k] < s[sm])) sm = k; int mi = 3 - lo - sm; Vector3 ax(int k) => k == 0 ? Vector3.right : k == 1 ? Vector3.up : Vector3.forward;
            float w = Mathf.Max(s[lo] + .05f, least); if (x + w > end) { row++; x = -1; } var shelf = shelves[Mathf.Min(row / 3, shelves.Length - 1)]; var q = Quaternion.Inverse(Quaternion.LookRotation(ax(mi), ax(sm))); var mid = p.model.localPosition + mb.center; float h = s[sm] * (sm == 1 ? .8f : 1.16f) / 2;
            p.shelfRot = shelf.rotation * q; p.shelfAt = shelf.TransformPoint(new Vector3(x + w / 2, level[row % 3] + h + .004f, .21f)) - p.shelfRot * mid; p.transform.SetPositionAndRotation(p.shelfAt, p.shelfRot); p.grab.rb.position = p.shelfAt; p.grab.rb.rotation = p.shelfRot;
            labels.Add(p.label = Sign.Make(shelf, new Vector3(x + w / 2, level[row % 3] - .025f, .436f), Quaternion.Euler(0, 180, 0), Mathf.Min(.046f, (w - .02f) / p.def.label.Length * 1.5f), Color.white, p.def.label)); x += w;
        }
    }
    int Rows(float least) { int r = 1; float x = -1; foreach (var p in parts.OrderBy(p => p.def.attach)) { var s = p.model.GetComponent<MeshFilter>().sharedMesh.bounds.size; float w = Mathf.Max(Mathf.Max(s.x, Mathf.Max(s.y, s.z)) + .05f, least); if (x + w > 1) { r++; x = -1; } x += w; } return r; }
    public void Swatches()
    {
        if (!mainColor) return; var (n, a) = ItemDef.Colors[c1]; var (m, b) = ItemDef.Colors[c2]; mainColor.Text = "MAIN: " + n; secondColor.Text = "SECOND: " + m; var k = new MaterialPropertyBlock(); k.SetColor("_BaseColor", a); mainSwatch.SetPropertyBlock(k); k.SetColor("_BaseColor", b); secondSwatch.SetPropertyBlock(k);
    }
    public void Color1(int d) { c1 = (c1 + d + ItemDef.Colors.Length) % ItemDef.Colors.Length; Swatches(); } public void Color2(int d) { c2 = (c2 + d + ItemDef.Colors.Length) % ItemDef.Colors.Length; Swatches(); }
    public Color A => ItemDef.Colors[c1].Item2; public Color B => ItemDef.Colors[c2].Item2;
    public void PaintAll() { var on = Done && last ? last.parts : parts.Where(p => p.placed).ToList(); foreach (var p in on) if (p) { p.Paint(A, B); Fx.I.Puff(p.transform.position, Vector3.up * .3f, A, .25f, .6f); } Sfx.Play(Snd.Hiss, rig.position); if (on.Count == 0) Say("Put some parts on the platform first, then paint them."); }

    BuildPart P(string n) => parts.Find(p => p.def.name == n);
    public bool AllPlaced => parts.All(p => p.placed || p.def.attach); public bool AllWelded => parts.All(p => p.def.attach || p.Welded); public bool AllWired => wired.All(w => w);
    public bool Ready => !Done && !Empty && AllPlaced && AllWelded && AllWired;

    void Update()
    {
        if (Done || Empty) { Words(); return; } BuildPart want = Wanted();
        foreach (var p in parts)
        {
            if (p.placed || p.def.attach) continue; var at = rig.TransformPoint(p.def.Center); float d = (p.transform.position - at).magnitude; var g = ghosts[p]; g.enabled = true; var b = new MaterialPropertyBlock(); b.SetColor("_Color", p.grab.Held && d < .3f ? new Color(.4f, 2.4f, .9f) : p == want ? new Color(.5f, 1.5f, 3.4f) * Pulse : new Color(.10f, .45f, 1.1f)); g.SetPropertyBlock(b); if (p.label) p.label.Color = !p.made ? Color.Lerp(Todo, new Color(1, 1, .3f), p == want ? Pulse : 0) : p == want ? Color.Lerp(Color.white, new Color(.2f, 1, 1), Pulse) : Color.white;
            if (!p.made) continue; if (!p.onShelf && d < (p.grab.Held ? .07f : Mathf.Clamp(p.body.bounds.extents.magnitude * .9f, .22f, .38f))) TryPlace(p); else if (!p.onShelf && !p.grab.Held && p.transform.position.y < -1) Home(p);
        }
        Words();
    }
    void Home(BuildPart p) { p.grab.rb.isKinematic = true; p.onShelf = true; p.transform.SetPositionAndRotation(p.shelfAt, p.shelfRot); }
    float told; public bool TryPlace(BuildPart p)
    {
        if (!p.shaped) { if (Time.time > told) { told = Time.time + 4; Say($"{p.def.label} is still rough. Heat it in the FORGE, then hammer it on the ANVIL."); } return false; }
        p.Place(rig); ghosts[p].enabled = false; Sfx.Play(Snd.Snap, p.transform.position); Fx.I.Sparks(p.transform.position, Vector3.up, 8, new Color(.4f, .8f, 1)); if (p.label) p.label.Color = new Color(.35f, .9f, .4f);
        for (int k = 0; k < p.def.Welds; k++) dots[(p, k)] = Dot(p.def.Weld(k), .016f, new Color(3, 1.9f, .2f)); return true;
    }
    GameObject Dot(Vector3 local, float size, Color c) { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(rig, false); g.transform.localPosition = local; g.transform.localScale = Vector3.one * size; var r = g.GetComponent<Renderer>(); r.sharedMaterial = glowM; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var b = new MaterialPropertyBlock(); b.SetColor("_Color", c); r.SetPropertyBlock(b); return g; }

    /// <summary>The torch is held here. Returns true while it is melting something.</summary>
    public bool Weld(Vector3 tip, float dt)
    {
        foreach (var p in parts) if (p.placed) for (int k = 0; k < p.welds.Length; k++)
        {
            if (p.welds[k] >= 1) continue; var at = rig.TransformPoint(p.def.Weld(k)); if ((at - tip).magnitude > .055f) continue; p.welds[k] += dt / 1.1f; if (p.welds[k] < 1) return true;
            Destroy(dots[(p, k)]); for (int j = 0; j < 4; j++) { var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(b.GetComponent<Collider>()); b.name = "Weld"; b.transform.SetParent(rig, false); b.transform.localPosition = p.def.Weld(k) + new Vector3((j - 1.5f) * .0045f, 0, 0); b.transform.localScale = new Vector3(.007f, .009f, .007f); b.GetComponent<Renderer>().sharedMaterial = beadM; extra.Add(b); } Sfx.Play(Snd.Snap, at, .6f, 1.4f); return true;
        }
        return false;
    }
    /// <summary>The plug closest to the wire gun, if there is one.</summary>
    public BuildPart Plug(Vector3 tip) { BuildPart best = null; float bd = .07f; foreach (var p in parts) { if (!p.placed || !p.def.gadget || System.Array.IndexOf(Def.wires, p.def.name) < 0) continue; float d = (rig.TransformPoint(p.def.Terminal) - tip).magnitude; if (d < bd) { bd = d; best = p; } } return best; }
    public Vector3 PlugAt(BuildPart p) => rig.TransformPoint(p.def.Terminal);
    public bool Connect(BuildPart a, BuildPart b)
    {
        for (int k = 0; k < wired.Length; k++)
        {
            string x = Def.wires[k * 2], y = Def.wires[k * 2 + 1]; if (wired[k] || !(x == a.def.name && y == b.def.name || x == b.def.name && y == a.def.name)) continue; wired[k] = true;
            var g = new GameObject("Wire"); g.transform.SetParent(rig, false); var l = g.AddComponent<LineRenderer>(); l.useWorldSpace = false; l.sharedMaterial = wireM; l.widthMultiplier = .0045f; l.numCapVertices = 3; Vector3 p = a.def.Terminal, q = b.def.Terminal; float sag = Mathf.Min(.05f, (p - q).magnitude * .2f); var o = new Vector3(p.x + q.x, 0, p.z + q.z); o = o.sqrMagnitude < 1e-5f ? Vector3.forward : o.normalized; l.positionCount = 12; for (int j = 0; j < 12; j++) { float t = j / 11f; l.SetPosition(j, Vector3.Lerp(p, q, t) + o * Mathf.Sin(t * Mathf.PI) * sag); }
            l.startColor = l.endColor = k % 2 == 0 ? new Color(.7f, .05f, .04f) : new Color(.9f, .7f, .05f); extra.Add(g); Fx.I.Sparks(PlugAt(b), Vector3.up, 14, new Color(.5f, .9f, 1)); Sfx.Play(Snd.Snap, PlugAt(b)); return true;
        }
        Say("Those two don't go together. Look at the board to see what to connect."); return false;
    }
    /// <summary>Power up: the parts become one real thing you can pick up.</summary>
    static string Loading(Reload r, ItemDef d) => r == null || r.feed == Reload.Feed.None ? "Pick it up by the grip and pull the trigger! A charges it up again." : "The ammo is on your belt! " + (r.feed == Reload.Feed.Mag ? "A drops the mag. Push a new one in" + (d.eject == null || d.eject.Length < 3 || d.heavy ? "." : d.action == "Slide" ? ", then pull the slide back." : ", then pull the handle back.") : r.feed == Reload.Feed.Shell ? "Push them in one by one." : r.feed == Reload.Feed.Six ? "A opens it. Push in one bullet or more, A closes it, and B or your other hand spins it. One bullet and a spin: Russian roulette with the dummy!" : r.feed == Reload.Feed.Break ? "A opens it. Push in the shells one by one, then A or a flick up closes it." : "A opens it, then push the ammo in." + (d.action == "Slide" ? " Pull the slide back." : d.action == "Bolt" ? " Pull the bolt back." : "")) + (d.parts.Any(p => p.attach) ? " B is the flashlight." : "");
    public void PowerUp()
    {
        if (Empty) { Say("Nothing to power up. Press NEXT BUILD to pick something to build."); return; } if (Done) { Say("That one is finished. Press NEXT BUILD to start another."); return; } if (!Ready) { Sfx.Play(Snd.Empty, rig.position); Say("Not ready yet. " + Step()); return; }
        Done = true; Levels.Add(Levels.Worth(Def, machine), "BUILT"); foreach (var g in dots.Values) if (g) Destroy(g); foreach (var g in plugs.Values) if (g) Destroy(g); foreach (var g in ghosts.Values) g.enabled = false; var def = Def; var root = new GameObject(def.title); root.transform.SetPositionAndRotation(rig.position, rig.rotation); foreach (var w in Weapon.All.ToArray()) if (w && !w.def.Suit && !(w.grab && w.grab.Held) && Vector3.ProjectOnPlane(w.transform.position - rig.position, Vector3.up).magnitude < .6f) { w.gameObject.SetActive(false); Destroy(w.gameObject); }   // one left on the stand makes room, or the two would sit inside each other
        last = root.AddComponent<Weapon>(); var mine = parts.Where(p => p.placed).ToList(); foreach (var p in mine) p.grab.rb.interpolation = RigidbodyInterpolation.None; Physics.SyncTransforms();
        foreach (var g in extra) if (g) g.transform.SetParent(root.transform, true); foreach (var p in mine) { p.transform.SetParent(root.transform, true); Destroy(p.grab); Destroy(p.grab.rb); foreach (var c in p.GetComponentsInChildren<Collider>()) c.isTrigger = false; }
        StartCoroutine(Settle(root.transform)); extra.Clear(); last.Begin(def, mine, parts.Where(p => p.def.attach).ToList()); foreach (var p in mine) if (p.label) { labels.Remove(p.label); Destroy(p.label.gameObject); } parts.RemoveAll(p => p.placed); if (def.Suit) { suitStand.Put(last); last = null; }
        if (def.Vehicle) { Vehicle.Spawn(def, A, B); var toy = last; last = null; Empty = false; StartCoroutine(Model(toy)); }
        Sfx.Play(Snd.Power, rig.position); Fx.I.Flash(rig.position + Vector3.up * .3f, new Color(.4f, .8f, 1), 12); Fx.I.Sparks(rig.position, Vector3.up, 60, new Color(.5f, .9f, 1), 4);
    }
    /// <summary>The little one stays on the platform to look at; the big one is outside.</summary>
    System.Collections.IEnumerator Model(Weapon w) { yield return null; if (w) { last = w; if (w.grab) w.grab.locked = true; } }
    /// <summary>The parts' own bodies go away at the end of the frame; after that the joined shape has to be put in place once more.</summary>
    public static System.Collections.IEnumerator Settle(Transform t) { yield return null; if (!t) yield break; foreach (var c in t.GetComponentsInChildren<Collider>()) if (c.enabled) { c.enabled = false; c.enabled = true; } Physics.SyncTransforms(); }
    /// <summary>Skips the work, for when you only want to play with it.</summary>
    bool machine; public void AutoBuild()
    {
        if (Done) { Load(index); return; } if (Empty) Load(index); int mine = parts.Count(p => !p.def.attach && p.placed), all = Mathf.Max(1, parts.Count(p => !p.def.attach)); machine = mine < all; foreach (var p in parts) { if (p.def.attach) continue; if (!p.made) { p.made = true; p.gameObject.SetActive(true); } if (!p.shaped) p.Strike(1); p.heat = 0; if (!p.placed) TryPlace(p); for (int k = 0; k < p.welds.Length; k++) { p.welds[k] = Mathf.Min(p.welds[k], .999f); while (p.welds[k] < 1) Weld(rig.TransformPoint(p.def.Weld(k)), .2f); } p.Paint(A, B); }
        for (int k = 0; k < wired.Length; k++) if (!wired[k]) Connect(P(Def.wires[k * 2]), P(Def.wires[k * 2 + 1])); PowerUp(); machine = false;
    }

    BuildPart Wanted() => parts.Find(p => !p.placed && p.def.Base) ?? parts.Find(p => !p.placed && !p.def.attach && p.grab.Held) ?? parts.Find(p => !p.placed && !p.def.attach);
    public string Step()
    {
        var p = Wanted(); if (p && !p.made) { var (sh, cm) = ShapeMesh.Closest(p.Mesh); return $"Make the {p.def.label} at the PART MAKER: a {ShapeMesh.Names[(int)sh]}, {cm} cm."; } if (p) return p.shaped ? $"Get the {p.def.label} and put it on the blue hologram." : p.onAnvil && global::Press.I && global::Press.I.part == p && p.heat > .15f ? "Push the green PRESS button." : p.onAnvil && p.heat >= .15f ? "Hit it with the HAMMER. It hangs on the anvil. Hits count double when the ring is small." : p.heat > .5f ? $"The {p.def.label} is glowing. Put it on the ANVIL or in the PRESS." : $"Get the {p.def.label} and hold it in the FORGE until it glows.";
        int w = parts.Sum(q => q.welds.Count(x => x < 1)); if (w > 0) return $"Hold the TORCH on the yellow dots. {w} left."; for (int k = 0; k < wired.Length; k++) if (!wired[k]) return $"Use the WIRE GUN. Connect the {P(Def.wires[k * 2]).def.label} to the {P(Def.wires[k * 2 + 1]).def.label}."; return "Everything is in place. Press POWER UP!";
    }
    public static string Wrap(string s, int n) { var o = new System.Text.StringBuilder(); int c = 0; foreach (var w in s.Split(' ')) { if (c + w.Length > n) { o.Append('\n'); c = 0; } o.Append(w).Append(' '); c += w.Length + 1; } return o.ToString(); }
    void Words()
    {
        foreach (var p in parts) { bool need = false; if (!Done && AllPlaced && p.placed && p.def.gadget) for (int k = 0; k < wired.Length; k++) if (!wired[k] && (Def.wires[k * 2] == p.def.name || Def.wires[k * 2 + 1] == p.def.name)) need = true; if (need && !plugs.ContainsKey(p)) plugs[p] = Dot(p.def.Terminal, .020f, new Color(.2f, 2.6f, 3)); else if (!need && plugs.TryGetValue(p, out var g)) { Destroy(g); plugs.Remove(p); } }
        if (Empty) { noteLeft -= Time.deltaTime; if (board) board.Text = "ALL CLEAR\n\n" + Wrap(noteLeft > 0 ? note : "Press NEXT BUILD or LAST BUILD to pick something to build.", 30); return; } if (!board) return; noteLeft -= Time.deltaTime; var d = Def; string s;
        if (Done) s = d.Vehicle ? "The real one is OUTSIDE! Go out of the door next to the paint desk, walk up to it, and GRAB the door to get in." : d.Suit && d.power == "pulse" ? "Your suit is on the stand. Press WEAR. Your open hands are claws! It soaks up hits: hold GRIP and press A or X to let it all out in one big pulse." : d.Suit && d.power == "claw" ? "Your suit is on the stand. Press WEAR. A pops the claws out of your right glove and X out of the left. Press again to pull them in. Punch to stab, swing to slash. It heals you and grows back an arm you lose." : d.Suit && d.power == "mend" ? "Your suit is on the stand. Press WEAR. It protects you, heals you, and grows back an arm you lose. Turn on HURT MYSELF in the menu (Y) to try it." : d.Suit ? "Your suit is on the stand. Press WEAR. Hold GRIP and press A: the beam comes out of your PALM, so hold your hand up like STOP. X is the left hand. Hold BOTH grips and press A for the chest beam!" : d.Gun ? Loading(last && last.gun ? last.gun.re : null, d) : (d.edge || d.spikes) && last && last.sharp < .95f ? "It's dull! Hold the edge on the GRINDER until it's sharp, then try it on the dummy." : d.kind == "shield" ? "Throw it! It flies back to your hand by itself. Squeeze GRIP to keep it, or it lets go after 2 seconds." : d.Thrown ? "Try it on the dummy! Throw it, then squeeze an empty hand to call it back." + (d.power == "lightning" ? " Trigger shoots lightning." : "") : d.name == "Claws" ? "Hold GRIP and they sit on your fist. Punch to stab him, swing to slash him. Build another one for your other hand!" : "Done! Try it on the dummy.";
        else s = Step(); int total = parts.Count(p => !p.def.attach), have = parts.Count(p => p.placed); board.Text = $"{d.title}   {(Done ? "FINISHED" : $"{have} / {total} PARTS")}\n\n" + Wrap(noteLeft > 0 ? note : s, 30);
    }
}
