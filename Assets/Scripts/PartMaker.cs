using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>The part maker: pick what the metal should look like and how big, and the press stamps it out of a glowing block. It makes the parts for what you are building, or any shape you like.</summary>
public class PartMaker : MonoBehaviour
{
    public static PartMaker I; public Sign part, shape, size, thick, words, ready; public Transform bin; public int Shape { get; private set; } public int Size { get; private set; } = 20; public int Thick { get; private set; } = 3; string note = ""; float noteLeft; int own; Metal last; BuildPart lastPart; GameObject ghost; (int, int, int) ghostOf = (-1, 0, 0); MaterialPropertyBlock block;
    void Awake() => I = this; public void Say(string s) { note = s; noteLeft = 5; }
    /// <summary>The parts of this build that nobody has made yet.</summary>
    public List<BuildPart> Missing => Shop.I.Done || Shop.I.Empty ? new List<BuildPart>() : Shop.I.parts.Where(p => !p.made).ToList();
    /// <summary>The part this metal is meant for, or nothing when you are making your own thing.</summary>
    public BuildPart Goal { get { var m = Missing; return m.Count == 0 || own >= m.Count ? null : m[own]; } }
    public void NextPart(int d) { int n = Missing.Count + 1; own = ((Mathf.Min(own, n - 1) + d) % n + n) % n; }
    public void NextShape(int d) { int n = ShapeMesh.Names.Length; Shape = (Shape + d + n) % n; }
    public void Bigger(int d) => Size = Mathf.Clamp(Size + d * 5, 5, 60);
    public void Thicker(int d) => Thick = Mathf.Clamp(Thick + d, 1, 12);
    Press P => Press.I; Vector3 Bed => P.top.position;
    bool OnBed(Vector3 c) => Mathf.Abs(c.y - Bed.y - .1f) < .4f && new Vector2(c.x - Bed.x, c.z - Bed.z).magnitude < .36f;
    bool Full => P.part || Metal.All.Any(m => !m.grab.Held && OnBed(m.Size.center)) || Shop.I.parts.Any(p => p.made && !p.onShelf && !p.placed && !p.grab.Held && OnBed(p.body.bounds.center));

    /// <summary>MAKE IT: a glowing block drops on the press, and the ram comes down.</summary>
    public void Make()
    {
        if (P.Busy) return; if (Full) { Say("Take the last one off the PRESS first, or push SCRAP IT."); Sfx.Play(Snd.Empty, transform.position); return; } if (Metal.All.Count >= 40) { Say("That's a lot of metal! Scrap some first."); return; }
        var sh = (MetalShape)Shape; var goal = Goal; var mesh = ShapeMesh.Make(sh, Size * .01f, Thick * .01f); var s = mesh.bounds.size; float top = s.y; Destroy(mesh); var lump = Metal.Make(MetalShape.SquareBar, .16f, .09f, Bed + Vector3.up * .05f, P.transform.rotation); lump.heat = 1; lump.rb.isKinematic = true; lump.grab.locked = true; lump.name = "Raw metal"; Sfx.Play(Snd.Tap, Bed);
        P.Stamp(Bed.y + Mathf.Min(top, .2f), () =>
        {
            if (lump) { lump.gameObject.SetActive(false); Destroy(lump.gameObject); }
            if (goal && !goal.made)
            {
                var (need, cm) = ShapeMesh.Closest(goal.Mesh); if (need == sh && cm == Size) { goal.Made(Bed); lastPart = goal; last = null; own = 0; Levels.Add(2, "MADE"); Say(goal.shaped ? $"{goal.def.label} is ready. Put it on the platform." : $"{goal.def.label} is still rough and glowing. Push PRESS once more, or hammer it on the ANVIL."); return; }
                Say($"That's not right for the {goal.def.label}. It has to be a {ShapeMesh.Names[(int)need]}, {cm} cm. Push SCRAP IT, or use this for something else.");
            }
            else Say("Nice piece! Hold two pieces together, let go, and weld them with the TORCH.");
            last = Metal.Make(sh, Size * .01f, Thick * .01f, Bed + Vector3.up * (top / 2 + .001f), P.transform.rotation); last.heat = .9f; last.rb.isKinematic = true; lastPart = null;
        });
    }
    /// <summary>SCRAP IT: the piece you just made goes away, and you can try again.</summary>
    public void Scrap()
    {
        if (P.Busy) return; var m = Metal.All.FirstOrDefault(x => OnBed(x.Size.center)) ?? (last && last.pieces == 1 ? last : null); if (m) { m.Scrap(); last = null; Sfx.Play(Snd.Crack, Bed, .7f); Say("Scrapped. Pick a shape and try again."); return; }
        if (lastPart && !lastPart.placed && lastPart.made && !Shop.I.Done && Shop.I.parts.Contains(lastPart)) { if (P.part == lastPart) P.part = null; lastPart.Unmake(); lastPart = null; Sfx.Play(Snd.Crack, Bed, .7f); Say("Scrapped. Make it again."); return; } Say("There is nothing to scrap. You can also throw metal in the SCRAP BIN.");
    }
    public void Toggle() { Shop.Homemade = !Shop.Homemade; if (!Shop.I.Done && !Shop.I.Empty && !Shop.I.parts.Any(p => p.placed)) Shop.I.Load(Shop.I.index); own = 0; Say(Shop.Homemade ? "You make the parts yourself now." : "The parts are ready on the shelves now."); }

    void Update()
    {
        noteLeft -= Time.deltaTime; var g = Goal; part.Text = g ? g.def.label : "MY OWN SHAPE"; part.Color = g ? new Color(1, .72f, .25f) : new Color(.6f, 1, .7f); shape.Text = ShapeMesh.Names[Shape]; size.Text = (MetalShape)Shape is MetalShape.Circle or MetalShape.Ball or MetalShape.Ring or MetalShape.Star or MetalShape.SquarePlate or MetalShape.Triangle ? $"{Size} cm WIDE" : $"{Size} cm LONG"; thick.Text = (MetalShape)Shape == MetalShape.Ball ? "ROUND" : $"{Thick} cm THICK"; ready.Text = Shop.Homemade ? "READY-MADE\nPARTS: OFF" : "READY-MADE\nPARTS: ON"; string s;
        if (noteLeft > 0) s = note; else if (g) { var (need, cm) = ShapeMesh.Closest(g.Mesh); bool a = need == (MetalShape)Shape, b = cm == Size; s = $"{g.def.label}: needs a {ShapeMesh.Names[(int)need]}{(a ? " (OK)" : "")}, {cm} cm{(b ? " (OK)" : "")}. " + (a && b ? "Push MAKE IT!" : ""); } else s = "Pick a shape and a size, then push MAKE IT."; words.Text = Shop.Wrap(s, 34);
        foreach (var m in Metal.All) if (!m.grab.Held && !m.grab.locked) { var d = m.Size.center - bin.position; if (new Vector2(d.x, d.z).magnitude < .26f && d.y > 0 && d.y < .56f) { m.Scrap(); Sfx.Play(Snd.Clang, bin.position, .5f, .7f); Say("Scrapped."); break; } } Hologram();
    }
    /// <summary>Shows on the press what you are going to get.</summary>
    void Hologram()
    {
        bool on = !P.Busy && !Full && PlayerBody.I && (PlayerBody.I.head.position - Bed).magnitude < 3.2f; if (!ghost) { ghost = new GameObject("Shape hologram", typeof(MeshFilter), typeof(MeshRenderer)); var r = ghost.GetComponent<MeshRenderer>(); r.sharedMaterial = Resources.Load<Material>("Hologram"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; block = new MaterialPropertyBlock(); } ghost.SetActive(on); if (!on) return;
        if (ghostOf != (Shape, Size, Thick)) { ghostOf = (Shape, Size, Thick); var f = ghost.GetComponent<MeshFilter>(); if (f.sharedMesh) Destroy(f.sharedMesh); f.sharedMesh = ShapeMesh.Make((MetalShape)Shape, Size * .01f, Thick * .01f); }
        ghost.transform.SetPositionAndRotation(Bed + Vector3.up * (ghost.GetComponent<MeshFilter>().sharedMesh.bounds.extents.y + .004f), P.transform.rotation); var g = Goal; bool good = true; if (g) { var (need, cm) = ShapeMesh.Closest(g.Mesh); good = need == (MetalShape)Shape && cm == Size; } block.SetColor("_Color", (good ? new Color(.4f, 2.2f, .9f) : new Color(.4f, 1.2f, 2.8f)) * Shop.I.Pulse); ghost.GetComponent<MeshRenderer>().SetPropertyBlock(block);
    }
}
