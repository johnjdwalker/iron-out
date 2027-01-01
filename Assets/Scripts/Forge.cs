using UnityEngine;

/// <summary>Hold metal over the coals and it starts to glow.</summary>
public class Forge : MonoBehaviour
{
    public static Forge I; public Transform coals; public Light fire; void Awake() => I = this;
    public bool Near(Vector3 p) { var d = p - coals.position; return d.y > -.15f && d.y < .5f && new Vector2(d.x, d.z).magnitude < .45f; }
    void Update()
    {
        fire.intensity = 3 + Mathf.PerlinNoise(Time.time * 7, 0) * 2.5f; if (Random.value < Time.deltaTime * 9) Fx.I.Sparks(coals.position + new Vector3(Random.Range(-.3f, .3f), 0, Random.Range(-.15f, .15f)), Vector3.up, 1, new Color(1.6f, .6f, .15f), 1.2f);
        foreach (var p in Shop.I.parts) if (p.def.hot && !p.placed && !p.onShelf && Near(p.transform.position)) { p.heat = Mathf.Min(1, p.heat + Time.deltaTime / 2.6f); if (p.grab.main) p.grab.main.Buzz(.08f, .02f); }
    }
}
