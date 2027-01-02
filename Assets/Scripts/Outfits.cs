using System.Collections.Generic;
using UnityEngine;

/// <summary>Clothes you pick at the mirror. The builder comes with a hammer and the big guy with a donut; both can be put away with B, or switched off in the menu.</summary>
public class Outfits : MonoBehaviour
{
    public static Outfits I; public Sign sign, button; public static readonly (string file, string name)[] All = { ("Military", "ARMY"), ("Gangster", "GANGSTER"), ("Nerd", "NERD"), ("Builder", "CONSTRUCTION"), ("BigGuy", "BIG GUY") };
    public int pick; public int On { get; private set; } = -1; public float Fat { get; private set; } public int Farts { get; private set; } public Grab Item { get; private set; } readonly List<GameObject> worn = new List<GameObject>(); SkinnedMeshRenderer belly; float again, chew, fatNow; bool away; int bites; static PlayerBody P => PlayerBody.I;
    /// <summary>The menu line HOLDABLE OBJECTS.</summary>
    public static bool Holding { get => PlayerPrefs.GetInt("hold.things", 1) == 1; set { PlayerPrefs.SetInt("hold.things", value ? 1 : 0); PlayerPrefs.Save(); } }
    void Awake() { I = this; Words(); } void Words() { if (sign) sign.Text = All[pick].name + (On == pick ? "\nYOU WEAR IT" : "\nOUTFIT"); if (button) button.Text = On == pick ? "TAKE OFF" : "WEAR"; }
    public void Next(int d) { pick = (pick + d + All.Length) % All.Length; Words(); } public void Toggle() { Holding = !Holding; away = false; if (!Holding) Drop(); }
    public void Wear() { if (On == pick) Off(); else Put(pick); }
    public void Put(int k)
    {
        Off(); if (P.suit) Shop.I.suitStand.Wear(); pick = On = k; away = false; again = 0; var pf = Resources.Load<GameObject>("Outfits/" + All[k].file); int mirror = LayerMask.NameToLayer("Mirror");
        foreach (Transform t in pf.transform)
        {
            string n = t.name; bool top = n is "Hat" or "Glasses" or "Goggles" or "Brim" or "Propeller"; var g = Instantiate(t.gameObject); g.name = "Worn " + n; worn.Add(g); if (top) g.layer = mirror; var mesh = g.GetComponent<MeshFilter>().sharedMesh; var mats = g.GetComponent<MeshRenderer>().sharedMaterials;
            if (n.StartsWith("Arm")) { int b = n.EndsWith("R") ? 3 : 6; DestroyImmediate(g.GetComponent<MeshRenderer>()); var s = g.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = mesh; s.sharedMaterials = mats; s.bones = new[] { P.bones[b], P.bones[b + 1] }; s.rootBone = P.bones[b + 1]; s.localBounds = new Bounds(Vector3.zero, Vector3.one * 1.1f); g.transform.SetParent(P.bones[b].parent, false); continue; }
            int bone = top ? 2 : 1; g.transform.SetParent(top ? P.mirrorHead : P.bones[1], false); g.transform.localPosition = -PlayerBody.Rest[bone]; g.transform.localRotation = Quaternion.identity;
            if (mesh.blendShapeCount > 0) { DestroyImmediate(g.GetComponent<MeshRenderer>()); belly = g.AddComponent<SkinnedMeshRenderer>(); belly.sharedMesh = mesh; belly.sharedMaterials = mats; belly.localBounds = new Bounds(new Vector3(0, .7f, 0), Vector3.one * 1.4f); }
        }
        Fat = All[k].file == "BigGuy" ? .22f : 0; Words(); Sfx.Play(Snd.Whoosh, P.head.position, .6f, .8f);
    }
    public void Off() { if (On < 0) return; On = -1; Drop(); foreach (var g in worn) if (g) Destroy(g); worn.Clear(); belly = null; Fat = 0; Words(); Sfx.Play(Snd.Whoosh, P.head.position, .5f, 1.1f); }
    void Drop() { if (!Item) return; Item.LetGo(); Destroy(Item.gameObject); Item = null; again = Time.time + .4f; }
    void Update()
    {
        if (!P) return; if (On >= 0 && P.suit) { Off(); return; } fatNow = Mathf.MoveTowards(fatNow, Fat, Time.deltaTime * (Fat > fatNow ? .5f : 3)); float wob = fatNow * 100 + (chew > 0 ? Mathf.Sin(Time.time * 22) * 2.5f : 0); if (P.skin.sharedMesh.blendShapeCount > 7) P.skin.SetBlendShapeWeight(7, Mathf.Max(0, wob)); if (P.skin.sharedMesh.blendShapeCount > 8) P.skin.SetBlendShapeWeight(8, On >= 0 ? 100 : 0); if (belly) belly.SetBlendShapeWeight(0, Mathf.Max(0, wob)); if (chew > 0) chew -= Time.deltaTime;
        var h = P.right; bool has = On >= 0 && All[On].file is "Builder" or "BigGuy"; if (!has) return; if (h.BDown && Holding && (!h.held || h.held == Item)) { away = !away; if (away) Drop(); }
        if (Item && (Vehicle.Mine || PlayerLife.I.Lost(h) || !Item.Held)) Drop(); if (!Item && !away && Holding && !Vehicle.Mine && !h.held && !h.dummy && h.grip < .4f && Time.time > again && !PlayerLife.I.Lost(h)) Make(h); if (Item && All[On].file == "BigGuy") Eat(h);
    }
    void Make(Hand h)
    {
        GameObject g; if (All[On].file == "Builder") { Tool from = null; foreach (var t in FindObjectsByType<Tool>(FindObjectsSortMode.None)) if (t.kind == ToolKind.Hammer) from = t; if (!from) return; g = Instantiate(from.gameObject); g.name = "Your hammer"; }
        else { g = Instantiate(Resources.Load<GameObject>("Outfits/Donut")); g.name = "Donut"; bites = 0; Bitten(g); }
        Item = g.GetComponent<Grab>(); g.transform.position = Item.rb.position = h.Palm; Item.sticky = true; Item.Take(h);
    }
    void Bitten(GameObject g) { foreach (Transform t in g.transform) t.gameObject.SetActive(t.name.EndsWith(bites.ToString())); }
    void Eat(Hand h)
    {
        var mouth = P.head.position + P.head.rotation * new Vector3(0, -.085f, .065f); if (chew > 0 || (Item.transform.position - mouth).magnitude > .17f) return; chew = .55f; bites++; Sfx.Play(Snd.Squish, mouth, .7f, 1.5f); h.Buzz(.5f, .08f); for (int k = 0; k < 8; k++) Fx.I.Puff(mouth, Random.insideUnitSphere * .5f + P.head.forward * .4f, new Color(.5f, .28f, .10f), .012f, .5f); Fat += .13f;
        if (bites > 2) { Drop(); again = Time.time + 1.3f; } else Bitten(Item.gameObject); if (Fat > 1.0f) Pop();
    }
    /// <summary>Too many donuts: one enormous fart. Whoever stands close passes out.</summary>
    public void Pop()
    {
        Farts++; Fat = .22f; var at = P.bones[0].position; var back = -P.bones[1].forward; Sfx.Play(Snd.Fart, at, 1, .8f); Sfx.Play(Snd.Fart, at, .8f, 1.25f); for (int k = 0; k < 26; k++) Fx.I.Smoke(at + back * .15f, (back * 1.4f + Random.insideUnitSphere) * Random.Range(.5f, 2f), Random.Range(.25f, .6f), Random.Range(1.2f, 2.6f), new Color(.42f, .50f, .10f, .5f)); foreach (var h in PlayerBody.Hands) h.Buzz(1, .5f); if (!Vehicle.Mine) P.GetComponent<Rigidbody>().AddForce(Vector3.up * 2.4f - back * 1.2f, ForceMode.VelocityChange);
        foreach (var w in Walker.All.ToArray()) if (!w.body && (w.Chest - at).magnitude < 3.4f) w.Become().KnockOut(9); foreach (var g in GoreDummy.Everyone.ToArray()) if ((g.parts[GoreDummy.Chest].rb.position - at).magnitude < 3.4f) g.KnockOut(9); Shop.I.Say("PFFFFT!");
    }
}
