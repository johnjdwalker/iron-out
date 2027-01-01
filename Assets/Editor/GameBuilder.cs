using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Puts the game together: materials, the parts you build with, the player and the workshop.</summary>
public static class GameBuilder
{
    public const string Scene = "Assets/Scenes/Workshop.unity"; const string Res = "Assets/Art/Resources/", Models = "Assets/Art/Models/", Props = "Assets/Art/Generated/Props/";

    // name: color, metal, smoothness, bump, color variation, glow
    static readonly Dictionary<string, (Color c, float m, float s, float b, float g, Color e)> Look = new Dictionary<string, (Color, float, float, float, float, Color)>
    {
        ["Steel"] = (C(.55f, .56f, .58f), 1, .70f, .0003f, .10f, default), ["DarkSteel"] = (C(.13f, .135f, .15f), 1, .56f, .0003f, .12f, default), ["Paint"] = (C(.36f, .37f, .39f), .6f, .72f, .0001f, .03f, default), ["Paint2"] = (C(.36f, .37f, .39f), .6f, .70f, .0001f, .03f, default), ["Cloth"] = (C(.5f, .47f, .42f), 0, .15f, .0007f, .12f, default),
        ["Wood"] = (C(.25f, .11f, .045f), 0, .42f, .0005f, .45f, default), ["Leather"] = (C(.16f, .07f, .035f), 0, .40f, .0006f, .2f, default), ["Rubber"] = (C(.025f, .025f, .028f), 0, .32f, .0004f, .1f, default), ["Gold"] = (C(.75f, .48f, .14f), 1, .74f, .0002f, .06f, default), ["Copper"] = (C(.75f, .32f, .15f), 1, .7f, .0002f, .1f, default),
        ["Glow"] = (C(.3f, .85f, 1), 0, .7f, 0, 0, new Color(.9f, 2.6f, 3.4f)), ["Black"] = (C(.02f, .02f, .022f), .3f, .5f, .0002f, .05f, default), ["Glass"] = (C(.1f, .15f, .2f), 0, .95f, 0, 0, default), ["Red"] = (C(.6f, .02f, .015f), 0, .62f, .0001f, .04f, default), ["Blue"] = (C(.02f, .1f, .5f), 0, .62f, .0001f, .04f, default), ["Void"] = (C(.002f, .002f, .002f), 0, .05f, 0, 0, default), ["RedDot"] = (C(1, .02f, .02f), 0, .7f, 0, 0, new Color(4, .1f, .1f)),
        ["Wall"] = (C(.24f, .25f, .275f), .1f, .35f, .0008f, .25f, default), ["Concrete"] = (C(.25f, .25f, .26f), 0, .42f, .0009f, .4f, default), ["Cyan"] = (C(.1f, .6f, .7f), 0, .6f, 0, 0, new Color(.15f, 1.5f, 1.9f)), ["Yellow"] = (C(.75f, .50f, .03f), 0, .5f, .0001f, .06f, default), ["Green"] = (C(.05f, .35f, .10f), 0, .5f, .0001f, .06f, default), ["Screen"] = (C(.008f, .016f, .028f), 0, .25f, 0, 0, new Color(.004f, .012f, .02f)),
        ["LightStrip"] = (C(1, 1, 1), 0, .5f, 0, 0, new Color(3, 3.1f, 3.3f)), ["Brick"] = (C(.28f, .10f, .06f), 0, .25f, .0012f, .45f, default), ["Ember"] = (C(.5f, .1f, .02f), 0, .3f, .001f, .5f, new Color(3.2f, .75f, .10f)), ["Card"] = (C(.75f, .73f, .68f), 0, .25f, .0001f, .05f, default), ["Stone"] = (C(.33f, .32f, .31f), 0, .12f, .0010f, .3f, default), ["GlassGreen"] = (C(.03f, .20f, .06f), .1f, .93f, 0, 0, default), ["GlassBrown"] = (C(.18f, .07f, .015f), .1f, .93f, 0, 0, default), ["Fur"] = (C(.05f, .05f, .06f), 0, .2f, .001f, .2f, default),
    };
    static Color C(float r, float g, float b) => new Color(r, g, b);
    static Material Prop(string name)
    {
        name = name.Split('.')[0].Split(' ')[0]; if (!Look.TryGetValue(name, out var k)) { Debug.LogError("[Iron] FAILED no look for material " + name); k = Look["Steel"]; } var m = At(Props + name + ".mat", "Iron/Prop"); m.SetColor("_BaseColor", k.c); m.SetColor("_Color2", k.c); m.SetFloat("_Split", name == "Paint" || name == "Cloth" ? 1 : 0); m.SetFloat("_Metallic", k.m); m.SetFloat("_Smooth", k.s); m.SetFloat("_Bump", k.b); m.SetFloat("_Grain", k.g); m.SetColor("_Glow", k.e); if (name == "Wood") m.SetVector("_Stretch", new Vector4(.15f, 1, 1, 0)); if (name is "Concrete" or "Wall") { m.SetFloat("_World", 1); m.SetFloat("_BumpScale", 14); } return m;
    }
    static Material At(string path, string shader) { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)); var s = Shader.Find(shader); if (!s) throw new System.Exception("no shader " + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, path); } m.shader = s; m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }

    public static void Materials()
    {
        At(Res + "Glow.mat", "Iron/Glow").SetColor("_Color", Color.white); var soft = At(Res + "SoftGlow.mat", "Iron/Glow"); soft.SetColor("_Color", Color.white); soft.SetFloat("_Soft", 1); var holo = At(Res + "Hologram.mat", "Iron/Glow"); holo.SetColor("_Color", new Color(.10f, .45f, 1.1f)); holo.SetFloat("_Rim", 1);
        At(Res + "BulletHole.mat", "Iron/Hole"); At(Res + "Letters.mat", "Iron/Text"); void P(string n, Color c, float me, float sm) { var m = At(Res + n + ".mat", "Iron/Prop"); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", me); m.SetFloat("_Smooth", sm); m.SetFloat("_Grain", .05f); }
        P("Wire", Color.white, 0, .5f); P("Bead", C(.45f, .44f, .43f), 1, .55f); P("Undersuit", C(.035f, .037f, .042f), .5f, .45f); P("ShellBrass", C(.75f, .50f, .16f), 1, .75f); P("ShellRed", C(.55f, .02f, .015f), 0, .5f);
    }

    static GameObject Load(string model) { string p = Models + model + ".fbx"; DummyBuilder.ImportSettings(p); return AssetDatabase.LoadAssetAtPath<GameObject>(p); }
    static Mesh Keep(Mesh m, string path) { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)); m.name = System.IO.Path.GetFileNameWithoutExtension(path); var old = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (old) { EditorUtility.CopySerialized(m, old); return old; } AssetDatabase.CreateAsset(m, path); return m; }

    /// <summary>One prefab for each thing you can build, with every part as its own child.</summary>
    public static void Parts()
    {
        System.IO.Directory.CreateDirectory(Res + "Parts"); foreach (var def in ItemDef.All)
        {
            var src = Load("Item_" + def.name); var root = new GameObject(def.name); foreach (var d in def.parts)
            {
                var f = src.GetComponentsInChildren<MeshFilter>().FirstOrDefault(x => x.name == d.name); if (!f) throw new System.Exception($"{def.name} has no part {d.name}"); var l = f.transform.localToWorldMatrix; if ((l.GetColumn(0) - new Vector4(1, 0, 0, 0)).magnitude + (l.GetColumn(1) - new Vector4(0, 1, 0, 0)).magnitude + ((Vector3)l.GetColumn(3)).magnitude > .001f) throw new System.Exception($"{def.name}/{d.name} is turned or moved: {l}");
                var g = new GameObject(d.name); g.transform.SetParent(root.transform); g.transform.localPosition = d.Center; var b = new GameObject("Model"); b.transform.SetParent(g.transform); b.transform.localPosition = -d.Center; var mesh = f.sharedMesh; if (d.name.StartsWith("Glove")) { mesh = Object.Instantiate(mesh); Shapes.AddFingers(mesh, Vector3.zero, d.name.Substring(5)); Shapes.SkinGlove(mesh, d.name.Substring(5)); mesh = Keep(mesh, $"Assets/Art/Generated/{def.name}_{d.name}.asset"); }
                b.AddComponent<MeshFilter>().sharedMesh = mesh; b.AddComponent<MeshRenderer>().sharedMaterials = f.GetComponent<MeshRenderer>().sharedMaterials.Select(m => Prop(m.name)).ToArray(); var k = b.AddComponent<MeshCollider>(); k.convex = true; k.sharedMesh = f.sharedMesh;
            }
            PrefabUtility.SaveAsPrefabAsset(root, Res + "Parts/" + def.name + ".prefab"); Object.DestroyImmediate(root);
        }
        Debug.Log($"[Iron] {ItemDef.All.Length} builds made, {ItemDef.All.Sum(d => d.parts.Length)} parts");
    }

    static Dictionary<string, (Mesh m, Material[] s)> shop; static Transform world;
    static GameObject Put(string name, Vector3 at, float turn = 0, Transform under = null, bool solid = true, bool still = true)
    {
        var (m, s) = shop[name]; var g = new GameObject(name); g.transform.SetParent(under ? under : world, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, turn, 0); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterials = s; if (solid) g.AddComponent<MeshCollider>().sharedMesh = m; if (still) GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic); return g;
    }
    /// <summary>Writing on a surface: normal points at the reader, up is the top of the letters.</summary>
    static Sign Words(Transform on, Vector3 at, Vector3 normal, Vector3 up, float height, Color c, string text, TextAnchor anchor = TextAnchor.MiddleCenter) => Sign.Make(on, at, Quaternion.LookRotation(-normal, up), height, c, text, anchor);
    static PushButton Button(Transform on, Vector3 at, Quaternion tilt, string color, Act act, string label, Vector3 labelUp)
    {
        var g = new GameObject("Button " + act); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localRotation = tilt; Put("ButtonYellowBase", Vector3.zero, 0, g.transform, false); var cap = Put("Button" + color, Vector3.zero, 0, g.transform, false, false); var b = g.AddComponent<PushButton>(); b.act = act; b.cap = cap.transform; Words(g.transform, labelUp * .072f + Vector3.up * .006f, Vector3.up, labelUp, .022f, Color.white, label); return b;
    }
    static void Wall(Vector3 c, Vector3 size, string n) { var g = new GameObject(n); g.transform.SetParent(world, false); g.transform.localPosition = c; g.AddComponent<BoxCollider>().size = size; }
    static Light Lamp(string n, Vector3 at, Color c, float power, float range, Transform under = null) { var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(under ? under : world, false); l.transform.localPosition = at; l.type = LightType.Point; l.color = c; l.intensity = power; l.range = range; return l; }

    public static void Workshop()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); world = new GameObject("Workshop").transform; shop = Load("Workshop").GetComponentsInChildren<MeshFilter>().ToDictionary(f => f.name, f => (f.sharedMesh, f.GetComponent<MeshRenderer>().sharedMaterials.Select(m => Prop(m.name)).ToArray()));
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = C(.78f, .82f, .90f); RenderSettings.ambientEquatorColor = C(.50f, .52f, .56f); RenderSettings.ambientGroundColor = C(.26f, .25f, .25f); RenderSettings.skybox = null; RenderSettings.fog = false; RenderSettings.reflectionIntensity = .7f;
        // the room: 8 by 14 metres, workshop in front, shooting range behind you
        for (int x = -3; x <= 3; x += 2) for (int z = -9; z <= 3; z += 2) { Put("Floor", new Vector3(x, 0, z), 0, null, false); Put("Ceiling", new Vector3(x, 3.2f, z), 0, null, false).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; }
        for (int x = -3; x <= 3; x += 2) { Put(x % 4 == 1 || x % 4 == -3 ? "WallA" : "WallB", new Vector3(x, 0, 4), 180, null, false); Put("WallB", new Vector3(x, 0, -10), 0, null, false); } for (int z = -9; z <= 3; z += 2) { Put((z & 2) == 0 ? "WallA" : "WallB", new Vector3(-4, 0, z), 90, null, false); Put((z & 2) == 0 ? "WallB" : "WallA", new Vector3(4, 0, z), -90, null, false); }
        Wall(new Vector3(0, -.5f, -3), new Vector3(10, 1, 16), "Floor shape"); Wall(new Vector3(0, 3.6f, -3), new Vector3(10, 1, 16), "Ceiling shape"); Wall(new Vector3(-4.5f, 1.6f, -3), new Vector3(1, 4, 16), "Wall shape"); Wall(new Vector3(4.5f, 1.6f, -3), new Vector3(1, 4, 16), "Wall shape"); Wall(new Vector3(0, 1.6f, 4.5f), new Vector3(10, 4, 1), "Wall shape"); Wall(new Vector3(0, 1.6f, -10.5f), new Vector3(10, 4, 1), "Wall shape");
        foreach (float x in new[] { -3.86f, 3.86f }) foreach (float z in new[] { -3.0f, 3.86f }) Put("Pillar", new Vector3(x, 0, z)); foreach (float x in new[] { -3f, -1f, 1f, 3f }) Put("Tape", new Vector3(x, .002f, -3.95f), 0, null, false);
        var sun = new GameObject("Light").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.25f; sun.color = C(1, .97f, .92f); sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(62, 24, 0); Lamp("Ceiling light", new Vector3(0, 2.6f, 1.2f), C(.85f, .93f, 1), 5, 6); Lamp("Range light", new Vector3(-1.2f, 2.5f, -7), C(1, .93f, .82f), 6, 7);
        Words(world, new Vector3(0, 2.75f, 3.88f), Vector3.back, Vector3.up, .42f, new Color(.45f, .95f, 1), "IRON OUT"); Words(world, new Vector3(-1.2f, 2.62f, -9.88f), Vector3.forward, Vector3.up, .26f, new Color(1, .75f, .3f), "SHOOTING RANGE");

        new GameObject("Blood").AddComponent<Blood>(); var player = Player();
        // the build platform in the middle
        var s = new GameObject("Shop").AddComponent<Shop>(); var plat = Put("Platform", new Vector3(0, 0, 1.4f)).transform; s.rig = new GameObject("Rig").transform; s.rig.SetParent(plat, false); s.readySpot = new GameObject("Ready").transform; s.readySpot.SetParent(plat, false); s.readySpot.localPosition = new Vector3(0, .95f, 0); Lamp("Platform light", new Vector3(0, .35f, 0), C(.35f, .8f, 1), 1.2f, 2.2f, plat);
        var con = Put("Console", new Vector3(-.98f, 0, .40f), 150).transform; var tilt = Quaternion.Euler(22, 0, 0); var acts = new[] { (Act.LastBuild, "Cyan", "LAST BUILD"), (Act.NextBuild, "Cyan", "NEXT BUILD"), (Act.Turn, "Yellow", "TURN"), (Act.AutoBuild, "Red", "BUILD IT\nFOR ME"), (Act.PowerUp, "Green", "POWER UP") };
        for (int k = 0; k < 5; k++) Button(con, new Vector3(.30f - k * .15f, .738f, 0) + tilt * new Vector3(0, .006f, .035f), tilt, acts[k].Item2, acts[k].Item1, acts[k].Item3, Vector3.back);
        var brd = new GameObject("Board").transform; brd.SetParent(world, false); brd.localPosition = new Vector3(1.25f, 0, 2.95f); brd.localRotation = Quaternion.LookRotation(new Vector3(-1.15f, 0, -3.4f)); Put("BoardStand", new Vector3(0, 0, -.05f), 0, brd); Put("Board", new Vector3(0, 1.52f, 0), 0, brd); s.board = Words(brd, new Vector3(.53f, 1.83f, .035f), Vector3.forward, Vector3.up, .066f, new Color(.6f, 1, 1), "", TextAnchor.UpperLeft);
        s.shelves = new[] { -.75f, 1.47f }.Select(z => Put("Shelf", new Vector3(-3.93f, 0, z), 90).transform).ToArray();
        // tools
        var table = Put("Table", new Vector3(1.55f, 0, .55f), -65).transform; var tools = Load("Tools").GetComponentsInChildren<MeshFilter>().ToDictionary(f => f.name); var kinds = new[] { ("SmithHammer", ToolKind.Hammer, new Vector3(0, -.078f, .185f), "HAMMER"), ("Torch", ToolKind.Torch, new Vector3(0, -.03f, .215f), "WELDING TORCH"), ("WireGun", ToolKind.Wire, new Vector3(0, .018f, .165f), "WIRE GUN"), ("Sprayer", ToolKind.Sprayer, new Vector3(0, .02f, .115f), "PAINT SPRAYER") };
        for (int k = 0; k < 4; k++)
        {
            var (n, kind, tip, word) = kinds[k]; var f = tools[n]; var g = new GameObject(n) { layer = LayerMask.NameToLayer("Grab") }; var b = f.sharedMesh.bounds; var at = new Vector3(.45f - k * .30f, .630f - (kind == ToolKind.Hammer ? b.min.x : b.min.y), .0f); g.transform.SetParent(table, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, 180, kind == ToolKind.Hammer ? 90 : 0); g.transform.SetParent(null, true);
            g.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; g.AddComponent<MeshRenderer>().sharedMaterials = f.GetComponent<MeshRenderer>().sharedMaterials.Select(m => Prop(m.name)).ToArray(); var c = g.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size; var rb = g.AddComponent<Rigidbody>(); rb.mass = 1.1f; rb.isKinematic = true; var gr = g.AddComponent<Grab>(); gr.rb = rb; gr.handle = true; var t = g.AddComponent<Tool>(); t.kind = kind; t.tip = tip; t.grab = gr; Words(table, new Vector3(at.x, .628f, .222f), Vector3.up, Vector3.back, .024f, Color.white, word);
        }
        // forge, anvil, grinder
        var forge = Put("Forge", new Vector3(-2.75f, 0, 3.55f), 180).AddComponent<Forge>(); forge.coals = new GameObject("Coals").transform; forge.coals.SetParent(forge.transform, false); forge.coals.localPosition = new Vector3(0, .62f, 0); forge.fire = Lamp("Fire", new Vector3(0, .85f, .1f), C(1, .45f, .12f), 4, 3.5f, forge.transform); Words(forge.transform, new Vector3(0, 1.52f, .265f), Vector3.forward, Vector3.up, .06f, new Color(1, .6f, .2f), "FORGE");
        var anvil = Put("Anvil", new Vector3(-1.45f, 0, 3.05f), 180).AddComponent<Anvil>(); anvil.top = new GameObject("Top").transform; anvil.top.SetParent(anvil.transform, false); anvil.top.localPosition = new Vector3(0, .648f, 0); anvil.words = Words(anvil.transform, new Vector3(0, 1.28f, 0), Vector3.forward, Vector3.up, .10f, new Color(.4f, 1, .6f), ""); var ring = new GameObject("Ring").AddComponent<LineRenderer>(); ring.transform.SetParent(anvil.transform, false); ring.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Res + "Glow.mat"); ring.loop = true; ring.positionCount = 36; ring.widthMultiplier = .007f; ring.enabled = false; ring.shadowCastingMode = ShadowCastingMode.Off; anvil.ring = ring;
        var gd = Put("Grinder", new Vector3(2.85f, 0, 3.35f), 180).AddComponent<Grinder>(); gd.wheel = Put("GrinderWheel", new Vector3(0, .72f, 0), 0, gd.transform, false, false).transform; gd.words = Words(gd.transform, new Vector3(0, 1.10f, 0), Vector3.forward, Vector3.up, .08f, new Color(1, .8f, .3f), ""); Words(gd.transform, new Vector3(0, .50f, .07f), Vector3.forward, Vector3.up, .05f, Color.white, "GRINDER");
        // paint
        var desk = Put("PaintDesk", new Vector3(3.72f, 0, 1.75f), -90).transform; Vector3 up = new Vector3(0, .99f, -.139f); s.mainSwatch = Put("Swatch", new Vector3(.22f, 1.02f, -.13f), 0, desk, false, false).GetComponent<Renderer>(); s.secondSwatch = Put("Swatch", new Vector3(-.22f, 1.02f, -.13f), 0, desk, false, false).GetComponent<Renderer>();
        s.mainColor = Words(desk, new Vector3(.22f, .895f, -.118f), Vector3.forward, Vector3.up, .032f, Color.white, "MAIN"); s.secondColor = Words(desk, new Vector3(-.22f, .895f, -.118f), Vector3.forward, Vector3.up, .032f, Color.white, "SECOND");
        Button(desk, new Vector3(.33f, .636f, .03f), Quaternion.identity, "Cyan", Act.Color1Last, "<", Vector3.back); Button(desk, new Vector3(.19f, .636f, .03f), Quaternion.identity, "Cyan", Act.Color1Next, ">", Vector3.back); Button(desk, new Vector3(0, .636f, .08f), Quaternion.identity, "Green", Act.PaintAll, "PAINT IT", Vector3.back); Button(desk, new Vector3(-.19f, .636f, .03f), Quaternion.identity, "Yellow", Act.Color2Last, "<", Vector3.back); Button(desk, new Vector3(-.33f, .636f, .03f), Quaternion.identity, "Yellow", Act.Color2Next, ">", Vector3.back);
        // the suit stand
        var su = Put("DummySign", new Vector3(3.45f, 0, .55f), -90).transform; var st = new GameObject("Suit stand").AddComponent<SuitStand>(); st.transform.SetParent(world, false); st.transform.localPosition = new Vector3(3.15f, .03f, -.35f); st.transform.localRotation = Quaternion.Euler(0, -90, 0); var disc = Put("Platform", new Vector3(0, -.03f, 0), 0, st.transform, false); disc.transform.localScale = new Vector3(.5f, .6f, .5f); st.sign = Words(su, new Vector3(0, 1.16f, .024f), Vector3.forward, Vector3.up, .045f, new Color(.6f, 1, 1), "BUILD A SUIT\nAND WEAR IT"); Button(su, new Vector3(0, .88f, .012f), Quaternion.Euler(90, 0, 0), "Green", Act.Wear, "WEAR", Vector3.back); s.suitStand = st;
        // the practice dummy
        var ds = Put("DummyStand", new Vector3(2.35f, 0, -2.35f), -52).AddComponent<DummyStand>(); ds.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DummyBuilder.Prefab).GetComponent<GoreDummy>(); var sg = Put("DummySign", new Vector3(3.45f, 0, -1.75f), -75).transform; ds.sign = Words(sg, new Vector3(0, 1.16f, .024f), Vector3.forward, Vector3.up, .06f, Color.green, "DUMMY"); Button(sg, new Vector3(0, .88f, .012f), Quaternion.Euler(90, 0, 0), "Red", Act.NewDummy, "NEW DUMMY", Vector3.back);
        // the range
        Put("Counter", new Vector3(-2.2f, 0, -3.5f), 180); Put("Counter", new Vector3(-.2f, 0, -3.5f), 180); Put("BottleRail", new Vector3(-1.2f, 0, -6)); Put("BottleRail", new Vector3(-1.2f, 0, -7.3f)).transform.localScale = new Vector3(1, 1.5f, 1); var shards = Enumerable.Range(0, 3).Select(k => { var g = Put("Shard" + k, new Vector3(0, -5, 0), 0, null, false, false); return g; }).ToArray();
        for (int row = 0; row < 2; row++) for (int k = 0; k < 6; k++) { var g = Put(k % 2 == row ? "BottleA" : "BottleB", new Vector3(-2.0f + k * .32f, row == 0 ? .527f : .79f, row == 0 ? -6 : -7.3f), 0, null, false, false); var c = g.AddComponent<CapsuleCollider>(); c.center = new Vector3(0, .12f, 0); c.height = .24f; c.radius = .036f; var b = g.AddComponent<Breakable>(); b.bottle = true; b.shards = shards; }
        foreach (var (x, y, z) in new[] { (-3.1f, 1.3f, -8.4f), (-1.2f, 1.75f, -9.2f), (.7f, 1.3f, -8.4f) }) { Put("TargetPost", new Vector3(x, y, z), 0, null, false).transform.localScale = new Vector3(1, y / 1.3f, 1); var g = Put("Target", new Vector3(x, y, z), 0, null, false, false); var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(.64f, .64f, .03f); g.AddComponent<Breakable>(); }
        var score = Put("DummySign", new Vector3(.95f, 0, -3.3f), 20).transform; Words(score, new Vector3(0, 1.16f, .024f), Vector3.forward, Vector3.up, .09f, new Color(1, .8f, .3f), "SCORE\n0").gameObject.AddComponent<ScoreSign>(); Button(score, new Vector3(0, .88f, .012f), Quaternion.Euler(90, 0, 0), "Yellow", Act.ResetScore, "RESET", Vector3.back);
        Put("Crate", new Vector3(3.5f, 0, -4.6f), 12); Put("Crate", new Vector3(3.45f, 0, -5.2f), -8); Put("Crate", new Vector3(3.48f, .5f, -4.9f), 30);

        System.IO.Directory.CreateDirectory("Assets/Scenes"); EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Scene); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) }; Debug.Log($"[Iron] workshop saved, {Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include).Length} pieces");
    }

    /// <summary>You: the same gorilla as the dummy, moved with Gorilla Tag movement.</summary>
    static GameObject Player()
    {
        int layer = LayerMask.NameToLayer("Player"); var root = new GameObject("Player") { layer = layer }; root.transform.position = new Vector3(0, .05f, -.75f); var rb = root.AddComponent<Rigidbody>(); rb.mass = 30; rb.constraints = RigidbodyConstraints.FreezeRotation; rb.interpolation = RigidbodyInterpolation.None; rb.collisionDetectionMode = CollisionDetectionMode.Continuous; rb.linearDamping = 0;
        GameObject Child(string n, Vector3 at) { var g = new GameObject(n) { layer = layer }; g.transform.SetParent(root.transform, false); g.transform.localPosition = at; return g; }
        void Track(GameObject g, string dev, bool head) { var t = g.AddComponent<TrackedPoseDriver>(); InputAction A(string n, string type, params string[] paths) { var a = new InputAction(n, InputActionType.Value, expectedControlType: type); foreach (var p in paths) a.AddBinding(dev + p); return a; } t.positionInput = new InputActionProperty(head ? A("Position", "Vector3", "/centerEyePosition") : A("Position", "Vector3", "/devicePosition")); t.rotationInput = new InputActionProperty(head ? A("Rotation", "Quaternion", "/centerEyeRotation") : A("Rotation", "Quaternion", "/pointerRotation")); t.ignoreTrackingState = true; }
        var head = Child("Head", new Vector3(0, 1.1f, 0)); head.tag = "MainCamera"; var cam = head.AddComponent<Camera>(); cam.nearClipPlane = .03f; cam.farClipPlane = 40; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = C(.02f, .02f, .03f); cam.fieldOfView = 80; head.AddComponent<AudioListener>(); cam.GetUniversalAdditionalCameraData().renderPostProcessing = false; var hs = head.AddComponent<SphereCollider>(); hs.radius = .11f; Track(head, "<XRHMD>", true);
        var body = Child("Body", new Vector3(0, 1.1f, 0)); var cap = body.AddComponent<CapsuleCollider>(); cap.radius = .15f; cap.height = 1.0f; cap.center = new Vector3(0, -.55f, 0); var slick = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/Art/Generated/Slick.asset"); if (!slick) { slick = new PhysicsMaterial { dynamicFriction = .6f, staticFriction = .6f }; AssetDatabase.CreateAsset(slick, "Assets/Art/Generated/Slick.asset"); } cap.sharedMaterial = hs.sharedMaterial = slick;
        var lc = Child("Left controller", new Vector3(-.28f, .78f, .34f)); Track(lc, "<XRController>{LeftHand}", false); var rc = Child("Right controller", new Vector3(.28f, .78f, .34f)); Track(rc, "<XRController>{RightHand}", false); var lh = Child("Left hand", lc.transform.localPosition).AddComponent<Hand>(); var rh = Child("Right hand", rc.transform.localPosition).AddComponent<Hand>(); rh.right = true; lh.other = rh; rh.other = lh; lh.tracked = lc.transform; rh.tracked = rc.transform;
        var mv = root.AddComponent<GorillaLocomotion.Player>(); mv.headCollider = hs; mv.bodyCollider = cap; mv.leftHandFollower = lh.transform; mv.rightHandFollower = rh.transform; mv.leftHandTransform = lc.transform; mv.rightHandTransform = rc.transform; mv.velocityHistorySize = 8; mv.maxArmLength = 1.5f; mv.unStickDistance = 1; mv.velocityLimit = .3f; mv.maxJumpSpeed = 6.5f; mv.jumpMultiplier = 1.1f; mv.minimumRaycastDistance = .05f; mv.defaultSlideFactor = .03f; mv.defaultPrecision = .995f; mv.locomotionEnabledLayers = 1;
        // the body, made from the dummy's own skin
        var holder = new GameObject("Gorilla").transform; holder.SetParent(root.transform, false); var bones = PlayerBody.Rest.Select((p, i) => { var b = new GameObject("Bone " + i).transform; b.SetParent(holder, false); b.localPosition = p; return b; }).ToArray(); var mesh = Object.Instantiate(AssetDatabase.LoadAssetAtPath<Mesh>(DummyBuilder.Gen + "/Body_Skin_Rig.asset")); mesh.ClearBlendShapes(); Shapes.AddFingers(mesh, Vector3.zero, "R"); Shapes.AddFingers(mesh, Vector3.zero, "L"); Shapes.AddSlim(mesh); mesh = Keep(mesh, DummyBuilder.Gen + "/Player_Skin.asset");
        var sk = new GameObject("Skin") { layer = layer }.AddComponent<SkinnedMeshRenderer>(); sk.transform.SetParent(holder, false); sk.sharedMesh = mesh; sk.bones = bones; sk.rootBone = bones[1]; sk.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.5f); sk.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(DummyBuilder.Gen + "/Skin.mat"); var pb = root.AddComponent<PlayerBody>(); pb.head = head.transform; pb.bodyCollider = body.transform; pb.left = lh; pb.right = rh; pb.bones = bones; pb.skin = sk; pb.mover = mv; return root;
    }

    [MenuItem("Iron Out/Build everything")]
    public static void All() { try { Physics.simulationMode = SimulationMode.FixedUpdate; Time.fixedDeltaTime = 1 / 72f; Studio.Setup(); Materials(); Parts(); Workshop(); AssetDatabase.SaveAssets(); } catch (System.Exception e) { Debug.LogError("[Iron] FAILED " + e); if (Application.isBatchMode) EditorApplication.Exit(1); } }

    /// <summary>The file you install on the headset.</summary>
    public static void Apk() { System.IO.Directory.CreateDirectory("Builds"); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = "Builds/IronOut.apk", target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android }); Debug.Log($"[Iron] apk {r.summary.result} {r.summary.totalSize / 1048576} MB, {r.summary.totalErrors} errors"); if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1); }
}
