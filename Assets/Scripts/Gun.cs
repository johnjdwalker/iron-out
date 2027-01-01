using System.Collections.Generic;
using UnityEngine;

/// <summary>Shooting: every shot is traced from the barrel, kicks the gun back, throws a shell out and hurts what it hits.</summary>
public class Gun : MonoBehaviour
{
    public static int Mask => LayerMask.GetMask("Default", "Dummy", "Grab", "Debris"); public Weapon w; public int rounds; public bool quiet, dot, foregrip, light_; public readonly List<string> on = new List<string>(); float next, reload, slide, flick; bool racked = true, pulled; Transform bolt; Vector3 boltAt; Light lamp; Transform mag; Vector3 magAt; bool bWas; float pumpMin; ItemDef D => w.def;
    public void Begin(Weapon x)
    {
        w = x; rounds = D.rounds; var b = string.IsNullOrEmpty(D.action) ? null : x.parts.Find(p => p.def.name == D.action); if (b) { bolt = b.transform; boltAt = bolt.localPosition; } var m = x.parts.Find(p => p.def.name == "Magazine"); if (m) { mag = m.transform; magAt = mag.localPosition; }
        w.grab.onGrab += () => w.grab.main.Buzz(.3f, .05f);
    }
    public Vector3 Muzzle => transform.TransformPoint(D.Muzzle + (quiet ? Vector3.forward * .15f : Vector3.zero));
    void Update()
    {
        float dt = Time.deltaTime; slide = Mathf.MoveTowards(slide, rounds == 0 && D.action == "Slide" ? 1 : 0, dt * 14); if (bolt && !D.pump) bolt.localPosition = boltAt + Vector3.back * slide * D.travel; if (mag) mag.localPosition = magAt + Vector3.down * (reload > 0 ? Mathf.Sin(Mathf.Clamp01(1 - reload / 1.1f) * Mathf.PI) * .09f : 0);
        for (int k = w.attachments.Count - 1; k >= 0; k--) { var a = w.attachments[k]; if (!a) { w.attachments.RemoveAt(k); continue; } if (a.onShelf) continue; if ((a.transform.position - transform.TransformPoint(a.def.Center)).magnitude < (a.grab.Held ? .05f : .12f)) Attach(a); }
        if (reload > 0 && (reload -= dt) <= 0) { rounds = D.rounds; racked = true; Sfx.Play(Snd.Rack, transform.position); } var h = w.grab.main; if (!h) { pulled = false; return; }
        if (h.ADown && reload <= 0 && rounds < D.rounds) { reload = 1.1f; Sfx.Play(Snd.Click, transform.position); } if (h.buttonB && !bWas && lamp) { lamp.enabled = !lamp.enabled; Sfx.Play(Snd.Click, transform.position, .5f); } bWas = h.buttonB;
        if (D.pump) Pump(h, dt); bool t = h.trigger > .55f; if (t && (!pulled || D.auto) && Time.time >= next && reload <= 0) { if (rounds <= 0) { if (!pulled) { Sfx.Play(Snd.Empty, transform.position); h.Buzz(.2f, .02f); } } else if (racked) Shoot(h); } pulled = t;
    }
    /// <summary>Slide the front hand back and forward, or let go and it pumps itself, slower.</summary>
    void Pump(Hand h, float dt)
    {
        float s = 0; if (w.grab.second) { s = Mathf.Clamp01((D.support[2] - transform.InverseTransformPoint(w.grab.second.Palm).z) / D.travel); } else if (!racked) { flick += dt; s = Mathf.Sin(Mathf.Clamp01((flick - .25f) / .45f) * Mathf.PI); }
        if (bolt) bolt.localPosition = boltAt + Vector3.back * s * D.travel; if (racked) { pumpMin = 0; return; } if (s > .65f && pumpMin < .65f) { pumpMin = 1; Shell(); Sfx.Play(Snd.Rack, transform.position); h.Buzz(.4f, .04f); } if (pumpMin > .65f && s < .25f || !w.grab.second && flick > .75f) { racked = true; Sfx.Play(Snd.Click, transform.position); }
    }
    void Attach(BuildPart a)
    {
        w.attachments.Remove(a); Shop.I.parts.Remove(a); if (a.label) Destroy(a.label.gameObject); a.Place(transform); foreach (var c in a.GetComponentsInChildren<Collider>()) c.isTrigger = false; Destroy(a.grab); Destroy(a.grab.rb); StartCoroutine(Shop.Settle(a.transform)); Sfx.Play(Snd.Snap, a.transform.position); string n = a.def.name; on.Add(n); quiet |= n == "Suppressor"; dot |= n == "RedDot"; foregrip |= n == "Foregrip"; w.parts.Add(a);
        if (n == "Flashlight") { lamp = new GameObject("Lamp").AddComponent<Light>(); lamp.transform.SetParent(transform, false); lamp.transform.localPosition = a.def.Center + Vector3.forward * .05f; lamp.type = LightType.Spot; lamp.range = 12; lamp.spotAngle = 42; lamp.intensity = 2.2f; }
    }
    public void AttachAll() { foreach (var a in w.attachments.ToArray()) if (a) Attach(a); }
    public void Shoot(Hand h)
    {
        rounds--; next = Time.time + 60 / D.rpm; if (D.pump) { racked = false; flick = 0; } else Shell(); slide = 1; var m = Muzzle; var f = transform.forward; float k = (foregrip ? .72f : 1) * (quiet ? .85f : 1); w.grab.Kick(D.recoil[0] * .42f * k, D.recoil[1] * 42 * k); if (h) h.Buzz(Mathf.Clamp01(.45f + D.recoil[1] / 15), .07f); if (w.grab.second) w.grab.second.Buzz(.4f, .05f);
        Sfx.Play(quiet ? Snd.Quiet : D.pump ? Snd.Boom : Snd.Shot, m, quiet ? .55f : 1, D.name == "Pistol" ? 1.15f : D.name == "SMG" ? 1.25f : 1); if (!quiet) { Fx.I.Flash(m, new Color(1, .75f, .4f), 9); Fx.I.Puff(m, f * 1.5f, new Color(2.2f, 1.3f, .5f), D.pump ? .22f : .13f, .05f); } Fx.I.Puff(m, f * .6f + Vector3.up * .15f, new Color(.16f, .16f, .17f), .12f, .5f); Fx.I.Sparks(m, f, quiet ? 1 : 5, new Color(1.6f, 1, .5f), 5);
        float spread = D.spread * (dot ? .6f : 1);
        for (int q = 0; q < D.pellets; q++)
        {
            var dir = Quaternion.AngleAxis(Random.Range(0, 360f), f) * Quaternion.AngleAxis(Random.Range(0, spread) * (D.pellets > 1 ? 1 : .5f), transform.up) * f; if (!Physics.Raycast(m - f * .1f, dir, out var hit, 60, Mask, QueryTriggerInteraction.Ignore)) continue; if (hit.collider.transform.IsChildOf(transform)) continue;
            if (q % 3 == 0) Fx.I.Line(m, hit.point, new Color(1.2f, .9f, .5f, .5f), .004f, .05f, false); float fall = D.pellets > 1 ? Mathf.Clamp(1.25f - hit.distance / 9, .3f, 1) : 1; Weapon.Harmful(hit.collider, hit.point, hit.normal, dir, D.damage * fall, D.pellets > 1 ? 2.3f * fall : D.damage * .28f, D.pellets > 1 ? Harm.Pellet : Harm.Bullet, D.pellets > 1 ? .016f : D.name == "Rifle" ? .017f : .013f, true);
        }
    }
    void Shell()
    {
        if (D.eject == null || D.eject.Length < 3) return; var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(g.GetComponent<Collider>()); g.name = "Shell"; g.layer = LayerMask.NameToLayer("Debris"); g.transform.position = transform.TransformPoint(PartDef.V(D.eject, 0)); g.transform.rotation = transform.rotation * Quaternion.Euler(90, 0, 0); float s = D.pump ? .018f : .009f; g.transform.localScale = new Vector3(s, D.pump ? .03f : .013f, s); g.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>(D.pump ? "ShellRed" : "ShellBrass"); g.AddComponent<BoxCollider>(); var r = g.AddComponent<Rigidbody>(); r.mass = .01f; r.linearVelocity = transform.right * Random.Range(1.4f, 2.2f) + transform.up * Random.Range(.8f, 1.6f); r.angularVelocity = Random.insideUnitSphere * 25; Destroy(g, 6);
    }
}
