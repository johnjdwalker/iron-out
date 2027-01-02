using System.Collections.Generic;
using UnityEngine;

/// <summary>Sparks, flashes, smoke, lightning and bullet holes.</summary>
public class Fx : MonoBehaviour
{
    static Fx i; ParticleSystem sparks, puffs; Material glow, soft, hole; Light flash; float flashLeft; readonly List<(LineRenderer l, float left, float width)> bolts = new List<(LineRenderer, float, float)>(); readonly Queue<GameObject> holes = new Queue<GameObject>(); Mesh quad;
    public static Fx I { get { if (!i) { i = new GameObject("Effects").AddComponent<Fx>(); i.Make(); } return i; } }
    void Make()
    {
        glow = Resources.Load<Material>("Glow"); soft = Resources.Load<Material>("SoftGlow"); hole = Resources.Load<Material>("BulletHole"); sparks = System("Sparks", glow, 1, true); puffs = System("Puffs", soft, -.06f, false);
        flash = new GameObject("Flash").AddComponent<Light>(); flash.transform.SetParent(transform); flash.type = LightType.Point; flash.range = 5; flash.enabled = false;
        var g = GameObject.CreatePrimitive(PrimitiveType.Quad); quad = g.GetComponent<MeshFilter>().sharedMesh; Destroy(g);
    }
    ParticleSystem System(string n, Material m, float gravity, bool streak)
    {
        var g = new GameObject(n); g.transform.SetParent(transform); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var a = p.main; a.loop = false; a.playOnAwake = false; a.simulationSpace = ParticleSystemSimulationSpace.World; a.gravityModifier = gravity; a.maxParticles = 400; var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
        var c = p.colorOverLifetime; c.enabled = true; var k = new Gradient(); k.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(1, .5f, .25f), 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); c.color = k;
        var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; if (streak) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .035f; r.lengthScale = 1; var q = p.collision; q.enabled = true; q.type = ParticleSystemCollisionType.World; q.mode = ParticleSystemCollisionMode.Collision3D; q.bounce = .4f; q.dampen = .4f; q.lifetimeLoss = .2f; q.collidesWith = 1; q.quality = ParticleSystemCollisionQuality.Medium; } return p;
    }
    public void Sparks(Vector3 p, Vector3 dir, int n, Color c, float speed = 3) { for (int k = 0; k < n; k++) sparks.Emit(new ParticleSystem.EmitParams { position = p, velocity = (dir + Random.insideUnitSphere * .8f) * speed * Random.Range(.3f, 1.2f), startColor = c, startSize = Random.Range(.002f, .006f), startLifetime = Random.Range(.15f, .7f) }, 1); }
    public void Puff(Vector3 p, Vector3 v, Color c, float size, float life = .5f) => puffs.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startColor = c, startSize = size, startLifetime = life }, 1);
    ParticleSystem smoke; /// <summary>Thick white smoke that hides what is behind it, like tires make.</summary>
    public void Smoke(Vector3 p, Vector3 v, float size, float life, Color? c = null) { if (!smoke) { smoke = System("Smoke", Resources.Load<Material>("SmokePuff"), -.03f, false); var g = smoke.sizeOverLifetime; g.enabled = true; g.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .35f, 1, 1)); var k = smoke.colorOverLifetime; var q = new Gradient(); q.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.55f, .12f), new GradientAlphaKey(0, 1) }); k.color = q; } smoke.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startColor = c ?? new Color(.85f, .85f, .87f), startSize = size, startLifetime = life, rotation = Random.value * 360 }, 1); }
    public void Flash(Vector3 p, Color c, float power) { flash.transform.position = p; flash.color = c; flash.intensity = power; flash.enabled = true; flashLeft = .06f; }
    public LineRenderer Line(Vector3 a, Vector3 b, Color c, float width, float life, bool jagged)
    {
        var l = new GameObject("Bolt").AddComponent<LineRenderer>(); l.transform.SetParent(transform); l.sharedMaterial = glow; l.startColor = l.endColor = c; l.widthMultiplier = width; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; int n = jagged ? 14 : 2; l.positionCount = n; float d = (b - a).magnitude;
        for (int k = 0; k < n; k++) l.SetPosition(k, Vector3.Lerp(a, b, k / (n - 1f)) + (jagged && k > 0 && k < n - 1 ? Random.insideUnitSphere * d * .055f : Vector3.zero)); bolts.Add((l, life, width)); return l;
    }
    public void Lightning(Vector3 a, Vector3 b) { var c = new Color(.45f, .8f, 1, 1); for (int k = 0; k < 3; k++) Line(a, b, c, k == 0 ? .022f : .008f, .16f + .06f * k, true); Flash(a, c, 14); Sparks(b, Vector3.up, 24, c, 4); Sfx.Play(Snd.Thunder, a); }
    public void Hole(Vector3 p, Vector3 n, Transform on)
    {
        var g = holes.Count < 60 ? new GameObject("Bullet hole", typeof(MeshFilter), typeof(MeshRenderer)) : holes.Dequeue(); if (!g) g = new GameObject("Bullet hole", typeof(MeshFilter), typeof(MeshRenderer)); g.GetComponent<MeshFilter>().sharedMesh = quad; g.GetComponent<MeshRenderer>().sharedMaterial = hole; holes.Enqueue(g); g.transform.SetParent(on ? on : transform, true); g.transform.SetPositionAndRotation(p + n * .002f, Quaternion.LookRotation(-n) * Quaternion.Euler(0, 0, Random.value * 360)); g.transform.localScale = Vector3.one * .028f; var s = g.transform.lossyScale; g.transform.localScale = new Vector3(.028f * .028f / s.x, .028f * .028f / s.y, .028f);
    }
    void Update()
    {
        if (flashLeft > 0 && (flashLeft -= Time.deltaTime) <= 0) flash.enabled = false;
        for (int k = bolts.Count - 1; k >= 0; k--) { var b = bolts[k]; b.left -= Time.deltaTime; if (b.left <= 0) { Destroy(b.l.gameObject); bolts.RemoveAt(k); } else { b.l.widthMultiplier = b.width * Mathf.Clamp01(b.left / .12f); bolts[k] = b; } }
    }
}
