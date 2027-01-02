using System;
using System.Linq;
using UnityEngine;

/// <summary>Moving fingers and the bent nose: shapes the skin and the metal gloves can blend to.</summary>
public static class Shapes
{
    static readonly Vector3 WR = new Vector3(.345f, .125f, -.01f), DN = new Vector3(.10f, -.22f, .97f).normalized; static readonly Vector3 FW = Fw(), OUT = Vector3.Cross(FW, DN); const float K = 1.32f;
    static Vector3 Fw() { var f = Vector3.Cross(DN, Vector3.up).normalized; return f.x > 0 ? -f : f; }
    /// <summary>The metal gloves have their fingers spread, with gaps between them.</summary>
    public static bool Apart; public static readonly string[] Fingers = { "Index", "Grip", "Thumb" };
    static float Seg(Vector3 p, Vector3 a, Vector3 b) { var d = b - a; return (p - a - d * Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude)).magnitude; }
    /// <summary>Where a point of the right hand goes when that finger is closed by t.</summary>
    static Vector3 Curl(Vector3 p, int finger, float t)
    {
        var q = p - WR; float s = Vector3.Dot(q, DN), h = Vector3.Dot(q, OUT), o = Vector3.Dot(q, FW); if (s < .01f || s > .30f || (q - DN * .1f).magnitude > .26f) return p;
        Vector3 T(float a, float b) => (DN * a + FW * b) * K; Vector3 t0 = T(.020f, .022f), t1 = T(.055f, .050f), t2 = T(.088f, .060f); float thumb = Mathf.Min(Seg(q, t0, t1), Seg(q, t1, t2));
        float near = 9; int which = 1; for (int k = 0; k < 4; k++) { float fo = new[] { .028f, .010f, -.009f, -.027f }[k] * K, fb = new[] { .088f, .092f, .089f, .082f }[k] * K, fl = new[] { .070f, .078f, .073f, .058f }[k] * K; float d = Seg(q, DN * fb + FW * (fo * (Apart ? 1.24f : 1)), DN * (fb + fl) + FW * (fo * (Apart ? 1.80f : 1))); if (d < near) { near = d; which = k == 0 ? 0 : 1; } }
        bool isThumb = thumb < near && o > .030f;
        if (finger == 2) { if (!isThumb) return p; float a = Mathf.Clamp01(Vector3.Dot(q - t0, (t2 - t0).normalized) / (t2 - t0).magnitude * 1.5f); a = a * a * (3 - 2 * a); return WR + t0 + Quaternion.AngleAxis(-62 * a * t, DN) * (Quaternion.AngleAxis(26 * a * t, OUT) * (q - t0)); }
        if (isThumb || which != finger) return p; float b0 = .080f * K, x = s - b0; if (x <= 0) return p; const float R = .030f; float th = x / R * t * .88f, L = x / Mathf.Max(th, 1e-4f);   // the finger rolls up towards the palm
        return WR + FW * o + DN * (b0 + (L + h) * Mathf.Sin(th)) + OUT * ((L + h) * Mathf.Cos(th) - L);
    }
    public static void AddFingers(Mesh m, Vector3 toRest, string side)
    {
        var v = m.vertices; var n = m.normals; bool left = side == "L"; Vector3 F(Vector3 a) => left ? new Vector3(-a.x, a.y, a.z) : a;
        for (int f = 0; f < 3; f++) for (int step = 1; step <= 4; step++)
        {
            float t = step / 4f; var d = new Vector3[v.Length]; var dn = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) { var p = F(v[i] + toRest); if (p.x < .2f || p.y > .2f) continue; var a = Curl(p, f, t); if ((a - p).sqrMagnitude < 1e-10f) continue; d[i] = F(a - p); var nn = F(n[i]); dn[i] = F((Curl(p + nn * .002f, f, t) - a).normalized - nn); }
            m.AddBlendShapeFrame(Fingers[f] + "_" + side, step * 25, d, dn, null);
        }
    }
    static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
    static readonly Vector3 SH = new Vector3(.238f, .885f, -.005f), EL = new Vector3(.350f, .52f, -.05f);
    /// <summary>The body squeezed thinner, so no fur comes through the armor.</summary>
    public static void AddSlim(Mesh m)
    {
        var v = m.vertices; var n = m.normals; var d = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++)
        {
            float side = v[i].x < 0 ? -1 : 1; var p = new Vector3(v[i].x * side, v[i].y, v[i].z); Vector3 Off(Vector3 a, Vector3 b) { var ab = b - a; return p - a - ab * Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude); }
            var up = Off(SH, EL); var lo = Off(new Vector3(.340f, .51f, -.018f), new Vector3(.341f, .17f, 0)); var o = up.magnitude < lo.magnitude ? up : lo; float arm = Smooth(.20f, p.y < .5f ? .235f : .26f, p.x) * Smooth(0, .05f, Vector3.Dot(p - WR, (EL - WR).normalized)); var q = o * (-(.52f + .24f * Mathf.Exp(-(p.y - .50f) * (p.y - .50f) / .0049f)) * arm); q += new Vector3(-p.x, 0, -p.z) * (.21f * (1 - arm) * (1 - Smooth(.56f, .66f, p.y)) * (1 - Smooth(.24f, .28f, p.x))); q.x *= side; d[i] = q - n[i] * (Mathf.Lerp(.024f, 0, arm) * (p.x > .25f && p.y < .2f ? .30f : 1)); { var ax = (EL - WR).normalized; float k = p.x > .2f && p.y < .32f ? 1 - Smooth(.05f, .14f, Vector3.Dot(p - WR, ax)) : 0; var into = (WR - p) * .97f; into.x *= side; d[i] = Vector3.Lerp(d[i], into, k); }   // the glove covers the hand, so there is no hand under it that could poke out
        }
        m.AddBlendShapeFrame("Slim", 100, d, null, null);
    }
    /// <summary>The glove's cuff stays on the forearm while the hand bends.</summary>
    public static void SkinGlove(Mesh m, string side)
    {
        float f = side == "L" ? -1 : 1; var v = m.vertices; var w = new BoneWeight[v.Length]; var ax = (EL - WR).normalized; for (int i = 0; i < v.Length; i++) { var q = new Vector3(v[i].x * f, v[i].y, v[i].z) - WR; float a = Smooth(-.005f, .05f, Vector3.Dot(q, ax)) * (1 - Smooth(.035f, .085f, Vector3.Dot(q, DN))); w[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1 - a, boneIndex1 = 1, weight1 = a }; }
        m.boneWeights = w; m.bindposes = new[] { Matrix4x4.Translate(-new Vector3(WR.x * f, WR.y, WR.z)), Matrix4x4.Translate(-new Vector3(EL.x * f, EL.y, EL.z)) };
    }
    /// <summary>Upper and lower arm plates share one bend at the elbow, so they stay joined.</summary>
    public static void SkinElbow(Mesh m, string side)
    {
        float f = side == "L" ? -1 : 1; var v = m.vertices; var w = new BoneWeight[v.Length]; var ax = ((SH - EL).normalized - (WR - EL).normalized).normalized; for (int i = 0; i < v.Length; i++) { float a = Smooth(-.075f, .075f, Vector3.Dot(new Vector3(v[i].x * f, v[i].y, v[i].z) - EL, ax)); w[i] = new BoneWeight { boneIndex0 = 0, weight0 = a, boneIndex1 = 1, weight1 = 1 - a }; }
        m.boneWeights = w; m.bindposes = new[] { Matrix4x4.Translate(-new Vector3(SH.x * f, SH.y, SH.z)), Matrix4x4.Translate(-new Vector3(EL.x * f, EL.y, EL.z)) };
    }
    /// <summary>The fur pressed flat under clothes, so none of it comes through.</summary>
    public static Vector3 Pressed(Vector3 p, Vector3 n) { float x = Mathf.Abs(p.x); var q = new Vector3(x, p.y, p.z); var ab = EL - SH; float t = Vector3.Dot(q - SH, ab) / ab.sqrMagnitude; float arm = Smooth(.20f, .26f, x) * (1 - Smooth(.50f, .60f, t)), body = (1 - Smooth(.22f, .27f, x)) * Smooth(.40f, .46f, p.y) * (1 - Smooth(.90f, .96f, p.y)); return -n * (.020f * Mathf.Max(arm, body)); }
    public static void AddPressed(Mesh m) { var v = m.vertices; var n = m.normals; m.AddBlendShapeFrame("Pressed", 100, v.Select((p, i) => Pressed(p, n[i])).ToArray(), null, null); }
    /// <summary>A belly that gets rounder and rounder.</summary>
    public static void AddFat(Mesh m)
    {
        var v = m.vertices; var n = m.normals; Vector3 Out(Vector3 p) { float x = Mathf.Abs(p.x), a = (1 - Smooth(.235f, .30f, x)) * Mathf.Exp(-Mathf.Pow((p.y - .545f) / (p.y > .545f ? .185f : .135f), 2)); var f = new Vector3(p.x, (p.y - .56f) * .22f, p.z + .02f); return p + f.normalized * (.185f * a * Mathf.Lerp(.55f, 1.15f, Smooth(-.08f, .10f, p.z))) + Vector3.down * (.035f * a * Smooth(0, .1f, p.z)); }
        var d = new Vector3[v.Length]; var dn = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) { var p = v[i]; d[i] = Out(p) - p; if (d[i].sqrMagnitude < 1e-9f) { d[i] = default; continue; } var t = Vector3.Cross(n[i], Mathf.Abs(n[i].y) < .9f ? Vector3.up : Vector3.right).normalized; var b = Vector3.Cross(n[i], t); var c = Out(p); var q = Vector3.Cross((Out(p + t * .002f) - c) * 500, (Out(p + b * .002f) - c) * 500).normalized; /* scaled up: a product this small normalizes to zero */ if (Vector3.Dot(q, n[i]) < 0) q = -q; dn[i] = q - n[i]; }
        m.AddBlendShapeFrame("Fat", 100, d, dn, null);
    }
    /// <summary>A broken nose, pushed to one side and flattened.</summary>
    public static void AddNose(Mesh m)
    {
        var v = m.vertices; var n = m.normals; var tip = new Vector3(0, 1.139f, .158f); foreach (int s in new[] { 1, -1 })
        {
            var d = new Vector3[v.Length]; for (int i = 0; i < v.Length; i++) { var q = v[i] - tip; q.y *= .75f; float w = Mathf.Clamp01(1 - (q.magnitude - .012f) / .036f); w = w * w * (3 - 2 * w); if (w > 0) d[i] = new Vector3(s * .024f, -.004f + s * v[i].x * .35f, -.010f) * w; } m.AddBlendShapeFrame(s > 0 ? "Nose_R" : "Nose_L", 100, d, null, null);
        }
    }
}
