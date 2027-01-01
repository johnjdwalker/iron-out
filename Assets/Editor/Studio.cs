using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Runs physics without a headset and takes pictures, so every step can be checked.</summary>
public static class Studio
{
    public static void Setup()
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var l = tm.FindProperty("layers"); string[] n = { "Player", "Dummy", "Grab", "Hands", "Debris", "Mirror" }; for (int i = 0; i < n.Length; i++) l.GetArrayElementAtIndex(8 + i).stringValue = n[i]; tm.ApplyModifiedPropertiesWithoutUndo();
        Physics.IgnoreLayerCollision(8, 9); Physics.IgnoreLayerCollision(8, 10); Physics.IgnoreLayerCollision(8, 11); Physics.IgnoreLayerCollision(8, 12); Physics.IgnoreLayerCollision(12, 9); Physics.IgnoreLayerCollision(12, 11); AssetDatabase.SaveAssets();
    }
    public static Camera Stage(bool room = true)
    {
        foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) UnityEngine.Object.DestroyImmediate(c.gameObject);
        var cam = new GameObject("cam").AddComponent<Camera>(); cam.nearClipPlane = .02f; cam.farClipPlane = 60; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.03f, .035f, .045f); cam.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        if (!room) return cam;
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.62f, .66f, .72f); RenderSettings.ambientEquatorColor = new Color(.28f, .30f, .33f); RenderSettings.ambientGroundColor = new Color(.16f, .15f, .14f); RenderSettings.skybox = null; RenderSettings.reflectionIntensity = .6f;
        var s = new GameObject("sun").AddComponent<Light>(); s.type = LightType.Directional; s.intensity = 2.1f; var back = new GameObject("back").AddComponent<Light>(); back.type = LightType.Point; back.range = 6; back.intensity = 5; back.color = new Color(.6f, .8f, 1); back.transform.position = new Vector3(-1.3f, 2f, -1.1f); s.color = new Color(1, .96f, .9f); s.shadows = LightShadows.Soft; s.transform.rotation = Quaternion.Euler(48, 205, 0);
        var m = DummyBuilder.Mat("Concrete", "Iron/Prop", ("_BaseColor", new Color(.33f, .34f, .35f)), ("_Smooth", .35f), ("_Grain", .35f), ("_BumpScale", 9), ("_World", 1)); void Box(Vector3 p, Vector3 z) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.position = p; g.transform.localScale = z; g.GetComponent<Renderer>().sharedMaterial = m; } Box(new Vector3(0, -.05f, 0), new Vector3(8, .1f, 8)); Box(new Vector3(0, 1.5f, -1.6f), new Vector3(8, 3, .1f)); return cam;
    }
    /// <summary>Takes the mirror's own picture, which only happens by itself when a headset is drawing.</summary>
    public static void Mirror(Mirror m) { var rq = new RenderPipeline.StandardRequest { destination = m.Picture }; if (RenderPipeline.SupportsRenderRequest(m.cam, rq)) RenderPipeline.SubmitRenderRequest(m.cam, rq); else m.cam.Render(); }
    public static void Shoot(Camera cam, string name, Vector3 from, Vector3 at, float fov = 40, int w = 1100, int h = 1100)
    {
        cam.transform.position = from; cam.transform.LookAt(at); cam.fieldOfView = fov; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; var rq = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, rq)) RenderPipeline.SubmitRenderRequest(cam, rq); else cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old; cam.targetTexture = null; Directory.CreateDirectory("Shots"); File.WriteAllBytes("Shots/" + name + ".png", t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(rt); Debug.Log("[Iron] picture " + name);
    }
    public static void Run(float seconds, params Action<float>[] ticks) { Physics.simulationMode = SimulationMode.Script; const float dt = 1 / 72f; for (float t = 0; t < seconds; t += dt) { foreach (var a in ticks) a(dt); Blood.I.Tick(dt); Physics.Simulate(dt); } Physics.simulationMode = SimulationMode.FixedUpdate; }
    public static GoreDummy Spawn(Vector3 at) { var g = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(DummyBuilder.Prefab), at, Quaternion.identity); var d = g.GetComponent<GoreDummy>(); Physics.SyncTransforms(); d.Setup(); d.skin.forceMatrixRecalculationPerRender = d.flesh.forceMatrixRecalculationPerRender = true; return d; }

    public static void DummyShots()
    {
        try
        {
            Setup(); DummyBuilder.Build(); UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene); UnityEngine.Random.InitState(4); var cam = Stage(); var d = Spawn(Vector3.zero);
            Run(1.5f, d.Tick); Debug.Log($"[Iron] standing: pelvis {d.parts[0].rb.position} head {d.parts[2].rb.position}"); Shoot(cam, "u_stand", new Vector3(.7f, 1.05f, 2.3f), new Vector3(0, .68f, 0));
            var chest = d.parts[1].rb; var c0 = chest.position; var want = c0; // pulled upwards, the way two hands would
            d.Hold(1, 1); d.Hold(0, 1); float held = 0; Run(2.2f, d.Tick, dt => { held += dt; want = Vector3.MoveTowards(want, c0 + new Vector3(0, .47f, .0f), dt * .5f); chest.AddForce(Vector3.ClampMagnitude((want - chest.position) * 9000 - chest.linearVelocity * 500, 4200)); var q = Quaternion.Inverse(chest.rotation); q.ToAngleAxis(out float a, out var ax); if (a > 180) a -= 360; if (Mathf.Abs(a) > .1f) chest.AddTorque(ax * a * 8 - chest.angularVelocity * 20); var pe = d.parts[0].rb; pe.AddForce((new Vector3(0, .47f, 0) - pe.position) * 5000 - pe.linearVelocity * 400); var pq = Quaternion.Inverse(pe.rotation); pq.ToAngleAxis(out a, out ax); if (a > 180) a -= 360; if (Mathf.Abs(a) > .1f) pe.AddTorque(ax * a * 8 - pe.angularVelocity * 20); });
            Debug.Log($"[Iron] torn: {d.parts[1].cut} dead {d.Dead} marks {Blood.I.MarkCount} puddle {Blood.I.BiggestPuddle:0.00}"); Shoot(cam, "u_half", new Vector3(.75f, 1.15f, 2.4f), new Vector3(0, .82f, 0)); Shoot(cam, "u_half_close", new Vector3(.45f, 1.05f, 1.15f), new Vector3(0, .74f, 0)); Shoot(cam, "u_half_under", new Vector3(.3f, .62f, 1.0f), new Vector3(0, .95f, 0));
            d.gameObject.SetActive(false); foreach (var x in UnityEngine.Object.FindObjectsByType<GutRope>(FindObjectsInactive.Include)) UnityEngine.Object.DestroyImmediate(x.gameObject); foreach (var x in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude)) UnityEngine.Object.DestroyImmediate(x.gameObject); Blood.I.Clear(); SplitShot(cam); CheekShot(cam);
        }
        catch (Exception e) { Debug.LogError("[Iron] FAILED " + e); EditorApplication.Exit(1); }
    }
    static void Steer(Rigidbody rb, Vector3 to, Quaternion q) { rb.AddForce(Vector3.ClampMagnitude((to - rb.position) * 9000 - rb.linearVelocity * 600, 4200)); (q * Quaternion.Inverse(rb.rotation)).ToAngleAxis(out float a, out var ax); if (a > 180) a -= 360; if (Mathf.Abs(a) > .1f) rb.AddTorque(ax * a * 8 - rb.angularVelocity * 20); }
    public static void GoreShots() { try { if (Environment.GetEnvironmentVariable("IRON_BUILD") == "1") { Setup(); DummyBuilder.Build(); } UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene); UnityEngine.Random.InitState(4); var cam = Stage(); CheekShot(cam); NoseShot(cam); } catch (Exception e) { Debug.LogError("[Iron] FAILED " + e); EditorApplication.Exit(1); } }
    public static void SplitShot(Camera cam)
    {
        var d = Spawn(Vector3.zero); Run(.6f, d.Tick); var r = d.parts[1].rb; var l = d.parts[0].rb; d.Split(Vector3.zero); Vector3 r0 = r.position, l0 = l.position; float t = 0;
        Run(2.2f, d.Tick, dt => { t += dt; float s = Mathf.Min(t * .22f, .215f); Steer(r, r0 + new Vector3(s, 0, 0), Quaternion.Euler(0, 24, -7)); Steer(l, l0 + new Vector3(-s, 0, 0), Quaternion.Euler(0, -24, 7)); });
        Debug.Log($"[Iron] split: {d.Halved} dead {d.Dead} apart {r.position.x - l.position.x:0.00}"); Shoot(cam, "u_split", new Vector3(.1f, 1.1f, 2.3f), new Vector3(0, .74f, 0)); Shoot(cam, "u_split_close", new Vector3(.1f, 1.05f, 1.35f), new Vector3(0, .86f, 0)); UnityEngine.Object.DestroyImmediate(d.gameObject); foreach (var x in UnityEngine.Object.FindObjectsByType<GutRope>(FindObjectsInactive.Include)) UnityEngine.Object.DestroyImmediate(x.gameObject); foreach (var x in UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude)) UnityEngine.Object.DestroyImmediate(x.gameObject);
    }
    public static void NoseShot(Camera cam)
    {
        foreach (var x in UnityEngine.Object.FindObjectsByType<GoreDummy>(FindObjectsInactive.Include)) UnityEngine.Object.DestroyImmediate(x.gameObject); Blood.I.Clear(); var d = Spawn(Vector3.zero); Run(.6f, d.Tick); var hd = d.parts[2].rb.transform; var to = hd.TransformPoint(new Vector3(0, .139f, .17f)); var from = to + new Vector3(-.5f, .05f, .7f); var dir = (to - from).normalized;
        if (Physics.Raycast(from, dir, out var h, 2, LayerMask.GetMask("Dummy"))) { d.Hit(d.PartOf(h.collider), h.point, dir, 20, 5, Harm.Bullet, .013f); Debug.Log($"[Iron] nose shot: {d.lastHit} at {hd.InverseTransformPoint(h.point)} hp {d.hp}"); } Run(.6f, d.Tick); var p = hd.position; Shoot(cam, "u_nose", p + new Vector3(-.28f, .16f, .62f), p + new Vector3(.0f, .15f, .05f), 32);
    }
    public static void CheekShot(Camera cam)
    {
        var d = Spawn(Vector3.zero); Run(.6f, d.Tick); var from = new Vector3(.55f, 1.12f, .55f); var to = d.parts[2].rb.transform.TransformPoint(new Vector3(.055f, .108f, .082f)); var dir = (to - from).normalized; if (Physics.Raycast(from, dir, out var h, 2, LayerMask.GetMask("Dummy"))) { d.Hit(d.PartOf(h.collider), h.point, dir, 20, 5, Harm.Bullet, .013f); Debug.Log($"[Iron] cheek shot: {d.lastHit} at {h.point} hp {d.hp}"); } Run(.5f, d.Tick); var hd = d.parts[2].rb.position; Shoot(cam, "u_cheek", hd + new Vector3(.5f, .15f, .55f), hd + new Vector3(.02f, .13f, .04f), 32);
    }
}
