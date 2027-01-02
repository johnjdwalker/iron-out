using System.Collections.Generic;
using UnityEngine;

/// <summary>All the blood in the workshop: sprays, drops that fall, splats, and puddles that grow where drops land.</summary>
public class Blood : MonoBehaviour
{
    public const int MaxMarks = 140;
    public Material mark, drop;
    static Blood _i;
    class Mark { public Transform t; public float size, goal; public bool puddle; }
    struct Falling { public Vector3 p, v; public float amount; }
    readonly List<Mark> marks = new List<Mark>(); readonly List<Falling> falling = new List<Falling>();
    int next; ParticleSystem spray; Mesh quad;
    public static int World = ~0;      // layers blood can land on

    public static Blood I
    {
        get
        {
            if (_i) return _i;
            _i = new GameObject("Blood").AddComponent<Blood>(); _i.mark = Resources.Load<Material>("BloodMark"); _i.drop = Resources.Load<Material>("BloodDrop"); _i.Build(); return _i;
        }
    }
    public int MarkCount => marks.Count;
    public float BiggestPuddle { get { float m = 0; foreach (var k in marks) if (k.puddle) m = Mathf.Max(m, k.goal); return m; } }

    void Build()
    {
        World = LayerMask.GetMask("Default", "Station");
        quad = new Mesh { name = "BloodQuad", vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 2, 1, 2, 3, 1 } };
        quad.RecalculateNormals();
        var g = new GameObject("Spray"); g.transform.SetParent(transform, false); spray = g.AddComponent<ParticleSystem>(); spray.Stop();
        var m = spray.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = 1; m.maxParticles = 500; m.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .9f); m.startSize = new ParticleSystem.MinMaxCurve(.003f, .0105f);
        var e = spray.emission; e.enabled = false; var sh = spray.shape; sh.enabled = false;
        var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = drop; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .022f; r.lengthScale = 1.15f;
    }

    /// <summary>Blood flies out along dir, and hits whatever is behind.</summary>
    public void Spray(Vector3 p, Vector3 dir, float amount)
    {
        dir.Normalize(); int n = Mathf.Clamp((int)(amount * 42), 4, 130);
        for (int k = 0; k < n; k++)
            spray.Emit(new ParticleSystem.EmitParams { position = p, velocity = (dir + Random.insideUnitSphere * .55f) * Random.Range(.6f, 3.6f) * Mathf.Lerp(.7f, 1.4f, amount / 3) }, 1);
        int rays = Mathf.Clamp((int)(amount * 2.2f), 1, 7);
        for (int k = 0; k < rays; k++)
            if (Physics.Raycast(p, dir + Random.insideUnitSphere * .5f + Vector3.down * .15f, out var h, 3.2f, World, QueryTriggerInteraction.Ignore))
                Splat(h.point, h.normal, Random.Range(.08f, .2f) * (1 + amount * .25f), false);
        for (int k = 0; k < rays; k++) Drop(p, (dir + Random.insideUnitSphere) * Random.Range(.3f, 1.4f), .35f);
    }

    /// <summary>One drop. It falls for real, then feeds the puddle where it lands.</summary>
    public void Drop(Vector3 p, Vector3 v, float amount) { if (falling.Count < 90) falling.Add(new Falling { p = p, v = v, amount = amount }); spray.Emit(new ParticleSystem.EmitParams { position = p, velocity = v, startSize = .0075f, startLifetime = .7f }, 1); }

    public void Splat(Vector3 p, Vector3 n, float size, bool puddle)
    {
        Mark m;
        if (marks.Count < MaxMarks)
        {
            var g = new GameObject("Blood mark"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = quad; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mark; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            m = new Mark { t = g.transform }; marks.Add(m);
        }
        else m = marks[next++ % marks.Count];
        m.puddle = puddle; m.goal = size; m.size = size * (puddle ? .4f : 1);
        m.t.SetPositionAndRotation(p + n * (.002f + .0015f * Random.value), Quaternion.LookRotation(-n, Mathf.Abs(n.y) > .9f ? Random.onUnitSphere : Vector3.up) * Quaternion.Euler(0, 0, Random.value * 360)); m.t.localScale = Vector3.one * m.size;
    }

    void Land(Vector3 p, Vector3 n, float amount)
    {
        if (n.y > .6f)
            foreach (var m in marks)
                if (m.puddle && (m.t.position - p).sqrMagnitude < Mathf.Max(.02f, m.goal * m.goal * .16f)) { m.goal = Mathf.Min(1.1f, Mathf.Sqrt(m.goal * m.goal + amount * .011f)); return; }
        Splat(p, n, n.y > .6f ? .07f + .05f * amount : .05f, n.y > .6f);
    }

    public void Tick(float dt)
    {
        for (int i = falling.Count - 1; i >= 0; i--)
        {
            var f = falling[i]; f.v += Physics.gravity * dt; var step = f.v * dt;
            if (Physics.Raycast(f.p, step, out var h, step.magnitude + .005f, World, QueryTriggerInteraction.Ignore)) { Land(h.point, h.normal, f.amount); falling.RemoveAt(i); continue; }
            f.p += step; if (f.p.y < -20) falling.RemoveAt(i); else falling[i] = f;
        }
        foreach (var m in marks) if (m.size < m.goal - .001f) { m.size = Mathf.MoveTowards(m.size, m.goal, dt * .16f); m.t.localScale = Vector3.one * m.size; }
    }
    void FixedUpdate() => Tick(Time.fixedDeltaTime);
    public void Clear() { foreach (var m in marks) if (m.t) { if (Application.isPlaying) Destroy(m.t.gameObject); else DestroyImmediate(m.t.gameObject); } marks.Clear(); falling.Clear(); }
}
