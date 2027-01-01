using System.Collections.Generic;
using UnityEngine;

/// <summary>Bottles that smash and targets that tip back. Both give points.</summary>
public class Breakable : MonoBehaviour
{
    public static readonly List<Breakable> All = new List<Breakable>(); public static int Score; public bool bottle; public GameObject[] shards; public static Sign board; float back, swing, swingV; Quaternion home; public bool Alive => back <= 0; Renderer[] rs; Collider[] cs; Vector3 at;
    void OnEnable() => All.Add(this); void OnDisable() => All.Remove(this); void Awake() { home = transform.localRotation; at = transform.position; rs = GetComponentsInChildren<Renderer>(); cs = GetComponentsInChildren<Collider>(); }
    public static void Add(int n) { Score += n; if (board) board.Text = "SCORE\n" + Score; }
    public void Hit(Vector3 p, Vector3 dir, float damage)
    {
        if (!Alive) return; if (!bottle) { float r = Vector3.ProjectOnPlane(p - transform.position, transform.forward).magnitude; int pts = r < .055f ? 50 : r < .12f ? 25 : r < .19f ? 15 : 10; Add(pts); swingV -= 260; Sfx.Play(Snd.Clang, p, .6f, 1.5f); Fx.I.Sparks(p, -dir, 8, new Color(1.5f, 1, .4f)); return; }
        Add(20); Sfx.Play(Snd.Glass, p); foreach (var r in rs) r.enabled = false; foreach (var c in cs) c.enabled = false; back = 5;
        for (int k = 0; k < 11; k++) { var g = Instantiate(shards[k % shards.Length], transform.position + Vector3.up * Random.Range(.02f, .22f) + Random.insideUnitSphere * .02f, Random.rotation); g.layer = LayerMask.NameToLayer("Debris"); var b = g.AddComponent<BoxCollider>(); b.size = new Vector3(.03f, .03f, .004f); var q = g.AddComponent<Rigidbody>(); q.mass = .02f; q.linearVelocity = dir * Random.Range(.5f, 3) + Random.insideUnitSphere * 1.5f + Vector3.up; q.angularVelocity = Random.insideUnitSphere * 20; Destroy(g, 4.5f); }
    }
    void Update()
    {
        if (back > 0 && (back -= Time.deltaTime) <= 0) { foreach (var r in rs) r.enabled = true; foreach (var c in cs) c.enabled = true; } if (bottle) return; swingV += (-swing * 90 - swingV * 4) * Time.deltaTime; swing += swingV * Time.deltaTime; transform.localRotation = home * Quaternion.Euler(Mathf.Clamp(swing, -70, 70), 0, 0);
    }
}
