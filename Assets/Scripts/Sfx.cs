using System;
using System.Collections.Generic;
using UnityEngine;

public enum Snd { Clang, Tap, Shot, Quiet, Boom, Squish, Crack, Glass, Snap, Weld, Grind, Spray, Click, Power, Thunder, Blast, Whoosh, Hiss, Rack, Empty, Jet, Jet2, Engine, Skid, Rotor, Fart, Coin, LevelUp, Crash, Motor }

/// <summary>Every sound in the game is worked out here when it starts, so there are no sound files.</summary>
public class Sfx : MonoBehaviour
{
    const int Rate = 24000; static Sfx i; readonly Dictionary<Snd, AudioClip> clips = new Dictionary<Snd, AudioClip>(); AudioSource[] pool; int next; readonly Dictionary<Snd, (AudioSource s, float until)> loops = new Dictionary<Snd, (AudioSource, float)>();
    static Sfx I { get { if (!i) { i = new GameObject("Sounds").AddComponent<Sfx>(); i.Make(); } return i; } }
    /// <summary>For the videos: what was heard, and the sounds themselves.</summary>
    public static Action<Snd, float, float> Heard; public static AudioClip Clip(Snd s) => I.clips[s];
    static AudioSource Source(Transform t) { var g = new GameObject("Sound"); g.transform.SetParent(t); var s = g.AddComponent<AudioSource>(); s.spatialBlend = 1; s.minDistance = .7f; s.maxDistance = 30; s.playOnAwake = false; return s; }
    public static void Play(Snd s, Vector3 p, float vol = 1, float pitch = 1)
    {
        if (!Application.isPlaying) return; Heard?.Invoke(s, vol, pitch); var a = I.pool[I.next++ % I.pool.Length]; a.transform.position = p; a.clip = I.clips[s]; a.volume = Mathf.Clamp01(vol); a.pitch = pitch * UnityEngine.Random.Range(.94f, 1.06f); a.Play();
    }
    /// <summary>Call every frame while it should go on; it stops by itself.</summary>
    public static void Loop(Snd s, Vector3 p, float vol = 1, float pitch = 1)
    {
        if (!Application.isPlaying) return; if (!I.loops.TryGetValue(s, out var l)) { l.s = Source(I.transform); l.s.clip = I.clips[s]; l.s.loop = true; } l.until = Time.time + .1f; l.s.transform.position = p; l.s.volume = vol; l.s.pitch = pitch; if (!l.s.isPlaying) l.s.Play(); I.loops[s] = l;
    }
    void Update() { foreach (var l in loops.Values) if (l.s.isPlaying && Time.time > l.until) l.s.Stop(); }
    void Make() { pool = new AudioSource[16]; for (int k = 0; k < pool.Length; k++) pool[k] = Source(transform); foreach (Snd s in Enum.GetValues(typeof(Snd))) clips[s] = Synth(s); }

    static AudioClip Synth(Snd s)
    {
        float len = s switch { Snd.Clang => 1.1f, Snd.Boom or Snd.Thunder => 1.4f, Snd.Shot => .55f, Snd.Power => 1.5f, Snd.Weld or Snd.Grind or Snd.Spray => 1, Snd.Blast => .7f, Snd.Hiss => 1.2f, Snd.Glass => .6f, Snd.Jet or Snd.Jet2 or Snd.Skid or Snd.Engine or Snd.Rotor or Snd.Motor => 1, Snd.Fart => .95f, Snd.Coin => .5f, Snd.LevelUp => 1.3f, Snd.Crash => .9f, _ => .22f };
        int n = (int)(len * Rate); var d = new float[n]; var r = new System.Random((int)s + 3); float lp = 0, lp2 = 0, ph = 0; double N() => r.NextDouble() * 2 - 1;
        float Tone(float t, float f, float k) => Mathf.Sin(6.2832f * f * t) * Mathf.Exp(-t * k);
        for (int k = 0; k < n; k++)
        {
            float t = k / (float)Rate, w = (float)N(), v; lp += (w - lp) * .12f; lp2 += (w - lp2) * .02f;
            switch (s)
            {
                case Snd.Clang: v = Tone(t, 1130, 6) * .35f + Tone(t, 1870, 8) * .28f + Tone(t, 2950, 11) * .22f + Tone(t, 4210, 16) * .18f + w * Mathf.Exp(-t * 90) * .5f; break;
                case Snd.Tap: v = Tone(t, 210, 38) * .7f + lp * Mathf.Exp(-t * 60) * .9f; break;
                case Snd.Shot: v = w * Mathf.Exp(-t * 42) * .9f + lp * Mathf.Exp(-t * 11) * 1.1f + Tone(t, 88, 14) * .7f; break;
                case Snd.Quiet: v = lp * Mathf.Exp(-t * 34) * 1.2f + w * Mathf.Exp(-t * 120) * .22f; break;
                case Snd.Boom: v = w * Mathf.Exp(-t * 26) + lp * Mathf.Exp(-t * 6) * 1.5f + Tone(t, 54, 7); break;
                case Snd.Thunder: v = (lp2 * 5 + lp) * Mathf.Exp(-t * 3) * (1 + .5f * Mathf.Sin(t * 41)) + w * Mathf.Exp(-t * 30) * .9f; break;
                case Snd.Squish: v = lp * Mathf.Exp(-t * 16) * (1 + Mathf.Sin(t * 190 + 6 * Mathf.Sin(t * 50))) * .9f; break;
                case Snd.Crack: v = (r.NextDouble() < .05 ? w * 1.4f : lp * .5f) * Mathf.Exp(-t * 20); break;
                case Snd.Glass: v = Tone(t, 3300, 14) * .25f + Tone(t, 5170, 18) * .2f + Tone(Mathf.Max(0, t - .06f), 4400, 20) * .2f + w * Mathf.Exp(-t * 24) * .5f * (r.NextDouble() < .35 ? 1.4f : .3f); break;
                case Snd.Snap: v = Tone(t, 620, 42) * .5f + Tone(Mathf.Max(0, t - .035f), 930, 34) * .55f; break;
                case Snd.Weld: ph += (90 + 50 * (float)N()) / Rate; v = (Mathf.Repeat(ph, 1) < .5f ? .28f : -.28f) * (float)r.NextDouble() + w * (r.NextDouble() < .3 ? .5f : .06f); break;
                case Snd.Grind: v = w * .25f + Mathf.Sin(6.2832f * 410 * t) * .12f + Mathf.Sin(6.2832f * 1270 * t) * w * .5f; break;
                case Snd.Spray: v = (w - lp) * .22f; break;
                case Snd.Click: v = Tone(t, 1500, 95) * .6f + w * Mathf.Exp(-t * 300) * .5f; break;
                case Snd.Empty: v = Tone(t, 900, 130) * .5f; break;
                case Snd.Power: v = Mathf.Sin(6.2832f * (110 + 330 * t * t) * t) * .35f * Mathf.Sin(t / len * Mathf.PI) + Tone(Mathf.Max(0, t - 1.0f), 880, 6) * (t > 1 ? .5f : 0) + Tone(Mathf.Max(0, t - 1.0f), 1320, 6) * (t > 1 ? .3f : 0); break;
                case Snd.Blast: v = Mathf.Sin(6.2832f * (900 - 1000 * t) * t) * Mathf.Exp(-t * 7) * .5f + lp * Mathf.Exp(-t * 9); break;
                case Snd.Whoosh: v = lp * Mathf.Sin(t / len * Mathf.PI) * .9f; break;
                case Snd.Hiss: v = (w - lp) * .35f * Mathf.Exp(-t * 3); break;
                case Snd.Jet: case Snd.Jet2: v = lp * 1.1f + lp2 * 3.2f + (w - lp) * .10f + Mathf.Sin(6.2832f * (s == Snd.Jet ? 180 : 210) * t) * .07f; break;
                case Snd.Engine: { float f = 60, q = 0; for (int o = 1; o < 9; o++) q += Mathf.Sin(6.2832f * f * o * t + o * o) / o * (o % 2 == 0 ? .9f : .55f); v = q * .42f * (.8f + .2f * Mathf.Sin(6.2832f * 30 * t)) + lp * .28f; break; }   // whole numbers of turns in a second, so it joins up
                case Snd.Skid: v = (Mathf.Sin(6.2832f * (940 * t) + 5 * lp2 * 9) * .3f + Mathf.Sin(6.2832f * 1270 * t + 7 * lp2 * 9) * .2f) * (.7f + .6f * lp) + (w - lp) * .10f; break;
                case Snd.Rotor: { float u = Mathf.Repeat(t * 12, 1); v = (lp * 1.6f + lp2 * 5) * (Mathf.Exp(-u * 5) + .18f) + Mathf.Sin(6.2832f * 72 * t) * .12f; break; }
                case Snd.Motor: v = Mathf.Sin(6.2832f * 240 * t) * .16f + Mathf.Sin(6.2832f * 480 * t) * .08f + w * .05f; break;
                case Snd.Fart: { float f = 92 - 34 * t / len + 9 * Mathf.Sin(t * 47) + 5 * Mathf.Sin(t * 111); ph += f / Rate; float u = Mathf.Repeat(ph, 1); v = (u < .32f ? Mathf.Sin(u / .32f * Mathf.PI) * 1.3f : -.18f) * (.75f + .25f * Mathf.Sin(t * 31)) * Mathf.Min(1, t * 30) * Mathf.Clamp01((len - t) * 5) + lp * .35f * Mathf.Clamp01((len - t) * 5); break; }
                case Snd.Coin: v = Tone(t, 1320, 16) * .4f + Tone(Mathf.Max(0, t - .07f), 1980, 9) * (t > .07f ? .5f : 0); break;
                case Snd.LevelUp: { v = 0; float[] notes = { 523, 659, 784, 1047 }; for (int q = 0; q < 4; q++) { float u = t - q * .12f; if (u > 0) v += Tone(u, notes[q], q == 3 ? 3 : 7) * .36f + Tone(u, notes[q] * 2, 9) * .12f; } break; }
                case Snd.Crash: v = w * Mathf.Exp(-t * 18) * .9f + lp * Mathf.Exp(-t * 7) * 1.3f + Tone(t, 170, 9) * .4f + Tone(t, 1430, 12) * .2f + (r.NextDouble() < .03 ? w : 0) * Mathf.Exp(-t * 4) * .8f; break;
                default: v = w * Mathf.Exp(-t * 70) * .6f + (t > .09f ? w * Mathf.Exp(-(t - .09f) * 80) * .7f : 0); break;     // rack
            }
            d[k] = (float)Math.Tanh(v * 1.1f);
        }
        if (s is Snd.Weld or Snd.Grind or Snd.Spray or Snd.Jet or Snd.Jet2 or Snd.Skid or Snd.Rotor or Snd.Motor or Snd.Engine) for (int k = 0; k < 600; k++) d[k] = Mathf.Lerp(d[n - 600 + k], d[k], k / 600f); // joins end to start
        var c = AudioClip.Create(s.ToString(), n, 1, Rate, false); c.SetData(d, 0); return c;
    }
}
