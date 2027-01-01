using System.Collections.Generic;
using UnityEngine;

/// <summary>An arm that grows back in layers, each one creeping from the cut to the fingers: bone, a glowing strand of DNA around it, muscle, bare skin, fur, and last the skin of the hand.</summary>
public class Regrow : MonoBehaviour
{
    public const float Seconds = 9; static readonly string[] names = { "BONE", "DNA", "MUSCLE", "SKIN", "FUR", "HAND" }; static readonly float[] from = { 0, .18f, .36f, .54f, .70f, .84f }, to = { .22f, .42f, .60f, .72f, .86f, 1 };
    const float Elbow = .365f, Wrist = .76f, Tip = 1.10f; int side, b, stage = -1; float start, turn; PlayerBody B; readonly Transform[] at = new Transform[5]; readonly List<Renderer> bone = new List<Renderer>(); SkinnedMeshRenderer muscle, skin; MaterialPropertyBlock block; Mesh dna; MeshRenderer dnaShown; GameObject stump; public string Stage => stage < 0 ? "" : names[stage]; public int StageAt => stage;
    /// <summary>How far down the arm a spot is, measured in the rest pose. The shader does the same sum.</summary>
    public static float Along(Vector3 r) => .885f - r.y + (r.y < .14f ? .9f * Mathf.Max(0, r.z + .01f) : 0);
    public static Regrow Begin(PlayerBody body, int side, Vector3 cut, GameObject stump)
    {
        var g = new GameObject("Arm growing back").AddComponent<Regrow>(); g.transform.SetParent(body.bones[0].parent, false); g.B = body; g.side = side; g.b = side == 0 ? 3 : 6; g.start = Along(cut); g.stump = stump; g.block = new MaterialPropertyBlock(); int b = g.b;
        for (int i = 0; i < 5; i++) { g.at[i] = new GameObject("Grow " + i).transform; g.at[i].SetParent(g.transform, false); }
        var pf = DummyStand.I.prefab; Transform[] Swap(Transform[] all) { var c = (Transform[])all.Clone(); for (int k = 0; k < 3; k++) c[b + k] = g.at[k]; if (c.Length > 9) for (int k = 0; k < 2; k++) c[9 + side * 2 + k] = g.at[3 + k]; return c; }
        SkinnedMeshRenderer Copy(string n, SkinnedMeshRenderer s, Mesh m, Material mat, Transform[] bones) { var r = new GameObject(n).AddComponent<SkinnedMeshRenderer>(); r.transform.SetParent(g.transform, false); r.gameObject.layer = s.gameObject.layer; r.sharedMesh = m; r.bones = Swap(bones); r.rootBone = body.bones[1]; r.localBounds = body.skin.localBounds; r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.forceMatrixRecalculationPerRender = true; return r; }
        g.muscle = Copy("New muscle", body.skin, pf.flesh.sharedMesh, pf.flesh.sharedMaterial, body.bones); g.skin = Copy("New skin", body.skin, body.skin.sharedMesh, pf.skin.sharedMaterial, body.skin.bones);
        for (int i = b; i < b + 3; i++) foreach (var r in pf.parts[i].bones) { if (!r) continue; var e = new GameObject("New bone") { layer = body.skin.gameObject.layer }; e.transform.SetParent(g.at[i - b], false); e.transform.localPosition = pf.parts[i].rb.transform.InverseTransformPoint(r.transform.position); e.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh; var z = e.AddComponent<MeshRenderer>(); z.sharedMaterial = r.sharedMaterial; z.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.bone.Add(z); }
        g.dna = new Mesh { name = "DNA" }; g.dna.MarkDynamic(); var d = new GameObject("DNA") { layer = body.skin.gameObject.layer }; d.transform.SetParent(g.transform, false); d.AddComponent<MeshFilter>().sharedMesh = g.dna; g.dnaShown = d.AddComponent<MeshRenderer>(); g.dnaShown.sharedMaterial = Resources.Load<Material>("Glow"); g.dnaShown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.Grow(0); return g;
    }
    /// <summary>The arm moves along with your real one while it grows.</summary>
    public void Pose(Vector3 s, Quaternion sq, Vector3 e, Quaternion eq, Vector3 w, Quaternion wq, Quaternion turned, Quaternion half) { at[0].SetPositionAndRotation(s, sq); at[1].SetPositionAndRotation(e, eq); at[2].SetPositionAndRotation(w, wq); at[3].SetPositionAndRotation(e, turned); at[4].SetPositionAndRotation(w, half); if (stage >= 0) Strand(); }
    float now; float Part(int k) => Mathf.Clamp01((now - from[k]) / (to[k] - from[k])); float Front(int k, float end) => now <= from[k] ? -9 : Mathf.Lerp(start, end + .03f, Part(k));
    public void Grow(float u)
    {
        now = u; int s = 0; for (int k = 0; k < 6; k++) if (u >= from[k]) s = k; if (s != stage) { stage = s; var p = Point(Mathf.Max(start, .05f)); Sfx.Play(s == 1 ? Snd.Blast : Snd.Squish, p, s == 1 ? .35f : .8f, s == 1 ? 1.8f : .7f + s * .08f); if (s == 3 && stump) foreach (var w in stump.GetComponentsInChildren<Swell>()) w.Calm = true; }
        float way = side == 0 ? 1 : -1; void Set(Renderer r, float front, float fur, float first = -9) { bool on = front > start; if (r.enabled != on) r.enabled = on; if (!on) return; block.Clear(); block.SetVector("_Grow", new Vector4(way, Mathf.Max(start - .012f, first), front, fur)); r.SetPropertyBlock(block); }
        foreach (var r in bone) Set(r, u < to[3] ? Front(0, Tip) : u < to[5] ? Tip + 1 : -9, 9); float skinned = u < from[5] ? Front(3, Wrist - .03f) : Mathf.Lerp(Wrist, Tip + .03f, Part(5)); Set(muscle, Front(2, Tip), 9, skinned - .035f); Set(skin, skinned, Mathf.Max(start, Front(4, Wrist)));
        for (int k = 0; k < 3; k++) skin.SetBlendShapeWeight((side == 0 ? 0 : 3) + k, 0); dnaShown.enabled = u > from[1] && u < to[5];
    }
    Vector3 Point(float t)
    {
        var r = PlayerBody.Rest; if (t < Elbow) return at[0].position + at[0].rotation * ((r[b + 1] - r[b]) * (t / Elbow)); if (t < Wrist) return at[1].position + at[1].rotation * ((r[b + 2] - r[b + 1]) * ((t - Elbow) / (Wrist - Elbow))); return at[2].position + at[2].rotation * (new Vector3(side == 0 ? .08f : -.08f, -.72f, .69f) * ((t - Wrist) * .72f));
    }
    readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> tri = new List<int>(); static readonly Color[] bases = { new Color(.9f, .15f, .02f), new Color(.04f, .8f, .12f), new Color(.85f, .6f, .03f), new Color(.12f, .15f, 1.1f) };
    void Strand()
    {
        if (!dnaShown.enabled) return; v.Clear(); n.Clear(); c.Clear(); tri.Clear(); turn += Time.deltaTime * 2.2f; float end = Mathf.Min(Front(1, Tip - .06f), Tip - .06f), fade = 1 - Mathf.Clamp01((now - to[4]) / .1f); float first = Mathf.Max(start, Front(2, Tip) - .02f); if (first > end - .01f) { dna.Clear(); return; } int m = Mathf.Max(2, Mathf.CeilToInt((end - first) / .008f)); Transform I = dnaShown.transform; Vector3 side0 = at[0].rotation * Vector3.forward; var a = new Vector3[2, m + 1];
        for (int i = 0; i <= m; i++) { float t = Mathf.Lerp(first, end, i / (float)m); var p = Point(t); var d = (Point(t + .006f) - Point(t - .006f)).normalized; side0 = Vector3.ProjectOnPlane(side0, d).normalized; var up = Vector3.Cross(d, side0); float g = t * 52 + turn, r = (t > Wrist ? .024f : .034f) * Mathf.Clamp01((end - t) / .03f + .15f); var o = side0 * Mathf.Cos(g) + up * Mathf.Sin(g); a[0, i] = p + o * r; a[1, i] = p - o * r; }
        for (int s = 0; s < 2; s++) for (int i = 0; i < m; i++) Tube(a[s, i], a[s, i + 1], .0034f, (s == 0 ? new Color(.02f, .45f, 1.1f) : new Color(1.0f, .03f, .55f)) * fade); for (int i = 2; i < m; i += 2) { var mid = (a[0, i] + a[1, i]) / 2; int q = i * 7 / 2 % 4; Tube(a[0, i], mid, .0022f, bases[q] * fade); Tube(mid, a[1, i], .0022f, bases[q ^ 1] * fade); }
        void Tube(Vector3 p, Vector3 q, float r, Color k) { var d = (q - p).normalized; var x = Vector3.Cross(d, Mathf.Abs(d.y) < .9f ? Vector3.up : Vector3.right).normalized; var y = Vector3.Cross(d, x); int f = v.Count; for (int j = 0; j < 4; j++) { var o = (j == 0 ? x : j == 1 ? y : j == 2 ? -x : -y) * r; v.Add(I.InverseTransformPoint(p + o)); v.Add(I.InverseTransformPoint(q + o)); n.Add(o); n.Add(o); c.Add(k); c.Add(k); int g = (j + 1) % 4; tri.Add(f + j * 2); tri.Add(f + j * 2 + 1); tri.Add(f + g * 2); tri.Add(f + g * 2); tri.Add(f + j * 2 + 1); tri.Add(f + g * 2 + 1); } }
        dna.Clear(); dna.SetVertices(v); dna.SetNormals(n); dna.SetColors(c); dna.SetTriangles(tri, 0); dna.RecalculateBounds();
    }
    void OnDestroy() { if (dna) Destroy(dna); }
}
