using System.Collections.Generic;
using UnityEngine;

/// <summary>Shooting: every shot is traced from the barrel, kicks the gun back, throws a shell out and hurts what it hits.</summary>
public class Gun : MonoBehaviour
{
    public static int Mask => LayerMask.GetMask("Default", "Station", "Dummy", "Grab", "Debris"); public Weapon w; public int rounds; public bool quiet, dot, foregrip, light_; public readonly List<string> on = new List<string>(); public float slide; public Reload re; float next, reload, flick; bool racked = true, pulled; Transform bolt; Vector3 boltAt; Light lamp; Transform mag; Vector3 magAt; bool bWas; float pumpMin, spin, turnLeft; ItemDef D => w.def;
    public void Begin(Weapon x)
    {
        w = x; rounds = D.rounds;  var b = string.IsNullOrEmpty(D.action) ? null : x.parts.Find(p => p.def.name == D.action); if (b) { bolt = b.transform; boltAt = bolt.localPosition; } var m = x.parts.Find(p => p.def.name == "Magazine"); if (m) { mag = m.transform; magAt = mag.localPosition; }
        re = gameObject.AddComponent<Reload>(); re.Begin(this); w.grab.onGrab += () => w.grab.main.Buzz(.3f, .05f);
    }
    public Vector3 Muzzle => transform.TransformPoint(D.Muzzle + (quiet ? Vector3.forward * .15f : Vector3.zero));
    void Update()
    {
        float dt = Time.deltaTime; slide = Mathf.MoveTowards(slide, D.action == "Slide" && re.Locked ? 1 : 0, dt * 14); if (bolt && !D.pump) bolt.localPosition = boltAt + Vector3.back * slide * D.travel; if (mag && reload > 0) mag.localPosition = magAt + Vector3.down * (reload > 0 ? Mathf.Sin(Mathf.Clamp01(1 - reload / 1.1f) * Mathf.PI) * .09f : 0);
        for (int k = w.attachments.Count - 1; k >= 0; k--) { var a = w.attachments[k]; if (!a) { w.attachments.RemoveAt(k); continue; } if (a.onShelf) continue; if ((a.transform.position - transform.TransformPoint(a.def.Center)).magnitude < (a.grab.Held ? .05f : .12f)) Attach(a); }
        if (reload > 0 && (reload -= dt) <= 0) { rounds = D.rounds; racked = true; Sfx.Play(Snd.Rack, transform.position); } var h = w.grab.main; if (!h) { pulled = false; return; }
        re.Tick(h, dt); if (h.ADown && reload <= 0 && rounds < D.rounds && re.feed == Reload.Feed.None) { reload = 1.1f; Sfx.Play(Snd.Click, transform.position); } if (h.buttonB && !bWas && lamp && !(re.feed == Reload.Feed.Six && rounds > 0)) { lamp.enabled = !lamp.enabled; Sfx.Play(Snd.Click, transform.position, .5f); } bWas = h.buttonB;
        if (D.pump && !(re.Busy && D.action == "Bolt")) Pump(h, dt); if (D.fire == "web") return; if (D.heavy) { spin = Mathf.MoveTowards(spin, h.trigger > .2f ? 1 : 0, dt * 1.8f); bolt.Rotate(0, 0, spin * 1500 * dt, Space.Self); if (spin > .1f) h.Buzz(spin * .25f, .02f); } if (D.fire == "grenade" && D.action == "Cylinder" && turnLeft > 0) { float a = Mathf.Min(turnLeft, dt * 420); turnLeft -= a; bolt.Rotate(0, 0, a, Space.Self); } bool t = h.trigger > .55f; if (t && (!pulled || D.auto) && Time.time >= next && reload <= 0 && (!D.heavy || spin > .7f)) { if (re.feed == Reload.Feed.Six && re.Ready && !pulled) { if (re.Pull(h)) Shoot(h); else next = Time.time + .18f; } else if (rounds <= 0 || !re.Ready) { if (!pulled) { Sfx.Play(Snd.Empty, transform.position); h.Buzz(.2f, .02f); } } else if (racked) Shoot(h); } pulled = t;
    }
    /// <summary>Slide the front hand back and forward, or let go and it pumps itself, slower.</summary>
    void Pump(Hand h, float dt)
    {
        float s = 0; if (w.grab.second && !D.bolt) { s = Mathf.Clamp01((D.support[2] - transform.InverseTransformPoint(w.grab.second.Palm).z) / D.travel); } else if (!racked) { flick += dt; s = Mathf.Sin(Mathf.Clamp01((flick - .25f) / .45f) * Mathf.PI); }
        if (bolt) bolt.localPosition = boltAt + Vector3.back * s * D.travel; if (bolt && D.action == "Loop") bolt.localRotation = Quaternion.Euler(s * 38, 0, 0); if (racked) { pumpMin = 0; return; } if (s > .65f && pumpMin < .65f) { pumpMin = 1; Shell(); Sfx.Play(Snd.Rack, transform.position); h.Buzz(.4f, .04f); } if (pumpMin > .65f && s < .25f || (!w.grab.second || D.bolt) && flick > .75f) { racked = true; Sfx.Play(Snd.Click, transform.position); }
    }
    void Attach(BuildPart a)
    {
        w.attachments.Remove(a); Shop.I.parts.Remove(a); if (a.label) Destroy(a.label.gameObject); a.Place(transform); foreach (var c in a.GetComponentsInChildren<Collider>()) c.isTrigger = false; Destroy(a.grab); Destroy(a.grab.rb); StartCoroutine(Shop.Settle(a.transform)); Sfx.Play(Snd.Snap, a.transform.position); string n = a.def.name; on.Add(n); quiet |= n == "Suppressor"; dot |= n == "RedDot"; foregrip |= n == "Foregrip"; w.parts.Add(a);
        if (n == "Flashlight") { lamp = new GameObject("Lamp").AddComponent<Light>(); lamp.transform.SetParent(transform, false); lamp.transform.localPosition = a.def.Center + Vector3.forward * .05f; lamp.type = LightType.Spot; lamp.range = 12; lamp.spotAngle = 42; lamp.intensity = 2.2f; }
    }
    public void AttachAll() { foreach (var a in w.attachments.ToArray()) if (a) Attach(a); }
    static readonly List<Vector3> shot = new List<Vector3>();
    /// <summary>Everything but the submachine guns shoots clean through him.</summary>
    public bool Through => D.pellets == 1 && D.fire != "nail" && !(D.auto && D.damage <= 17);
    static readonly RaycastHit[] line = new RaycastHit[24];
    /// <summary>The first thing in the way that isn't the gun itself: a short gun is shorter than the run-up the ray takes.</summary>
    bool First(Vector3 from, Vector3 dir, out RaycastHit hit) { hit = default; float d = 99; int n = Physics.RaycastNonAlloc(from, dir, line, 60, Mask, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (line[i].distance < d && !line[i].collider.transform.IsChildOf(transform)) { d = line[i].distance; hit = line[i]; } return d < 99; }
    public void Shoot(Hand h)
    {
        rounds--; next = Time.time + 60 / D.rpm; if (D.pump) { racked = false; flick = 0; } else if (D.action != "Cylinder") Shell(); slide = 1; if (D.action == "Cylinder") turnLeft += 60; var m = Muzzle; var f = transform.forward; float k = (foregrip ? .72f : 1) * (quiet ? .85f : 1); w.grab.Kick(D.recoil[0] * .42f * k, D.recoil[1] * 42 * k); if (h) h.Buzz(Mathf.Clamp01(.45f + D.recoil[1] / 15), .07f); if (w.grab.second) w.grab.second.Buzz(.4f, .05f);
        Sfx.Play(quiet || D.fire == "nail" ? Snd.Quiet : D.pellets > 1 || D.bolt && D.damage > 60 ? Snd.Boom : Snd.Shot, m, quiet ? .55f : 1, D.name == "Pistol" ? 1.15f : D.name == "SMG" ? 1.25f : 1); if (!quiet && D.fire != "nail" && D.fire != "rail" && D.fire != "energy" && D.fire != "shock") { Fx.I.Flash(m, new Color(1, .75f, .4f), 9); Fx.I.Puff(m, f * 1.5f, new Color(2.2f, 1.3f, .5f), D.pump ? .22f : .13f, .05f); } Fx.I.Puff(m, f * .6f + Vector3.up * .15f, new Color(.16f, .16f, .17f), .12f, .5f); Fx.I.Sparks(m, f, quiet ? 1 : 5, new Color(1.6f, 1, .5f), 5);
        if (D.fire == "grenade") { Shot.Fire(Shot.Kind.Grenade, m, f * 15 + Vector3.up * .8f, D.damage, Color.white, transform); return; }
        if (D.fire == "energy") { var ec = D.name == "Scepter" ? new Color(.3f, .7f, 3) : new Color(3, .7f, .15f); Shot.Fire(Shot.Kind.Energy, m, f * 26, D.damage, ec, transform); Sfx.Play(Snd.Blast, m, .8f, D.name == "Scepter" ? 1 : 1.5f); return; }
        if (D.fire == "shock") { var c = new[] { new Color(2, .3f, 3), new Color(.3f, .8f, 3), new Color(3, .3f, .2f), new Color(3, 1.2f, .2f), new Color(.3f, 3, .5f), new Color(3, 2, .3f) }; for (int q = 0; q < 6; q++) Fx.I.Line(m, m + (f + Random.insideUnitSphere * .3f) * 3.2f, c[q], .03f, .28f, true); for (int q = 0; q < 18; q++) Fx.I.Puff(m + f * .2f, (f + Random.insideUnitSphere * .45f) * 7, c[q % 6], .16f, .35f); Fx.I.Flash(m, c[0], 22); Sfx.Play(Snd.Thunder, m); Boom.Push(m - f * .25f, 4.2f, D.damage, 55, f, transform); return; }
        if (D.fire == "rail") { Rail(m, f); return; }
        bool me = PlayerLife.I.ShotSelf(m, f, D, Through); if (me) return;
        Ready(m, f); float spread = D.spread * (dot ? .6f : 1); shot.Clear(); GoreDummy load = null; int into = 0; float hurt = 0; var mid = Vector3.zero;
        for (int q = 0; q < D.pellets; q++)
        {
            var dir = Quaternion.AngleAxis(Random.Range(0, 360f), f) * Quaternion.AngleAxis(Random.Range(0, spread) * (D.pellets > 1 ? 1 : .5f), transform.up) * f; if (!First(m - f * .1f, dir, out var hit)) continue;
            if (q % 3 == 0) Fx.I.Line(m, hit.point, new Color(1.2f, .9f, .5f, .5f), .004f, .05f, false); float fall = D.pellets > 1 ? Mathf.Clamp(1.25f - hit.distance / 9, .3f, 1) : 1; if (D.pellets > 1 && hit.collider.GetComponentInParent<GoreDummy>() is var gd && gd && !gd.Halved && gd.PartOf(hit.collider) is 0 or 1) { load = gd; into += gd.PartOf(hit.collider); hurt += D.damage * fall; mid += hit.point; shot.Add(hit.point); continue; } Weapon.Harmful(hit.collider, hit.point, hit.normal, dir, D.damage * fall, D.pellets > 1 ? 2.3f * fall : D.damage * .28f, D.pellets > 1 ? Harm.Pellet : Harm.Bullet, D.pellets > 1 ? .016f : D.name == "Rifle" ? .017f : .013f, true, Through); if (D.fire == "nail") Nail(hit, dir);
        }
        if (!load) return; mid /= shot.Count; int on = into * 2 > shot.Count ? 1 : 0; if (shot.Count >= 4) { load.Buckshot(on, mid, f, hurt, 2.3f * shot.Count, shot); return; } foreach (var p in shot) load.Hit(on, p, f, hurt / shot.Count, 2.3f, Harm.Pellet, .016f);
    }
    /// <summary>A monkey in the line of fire turns into a real one first, and a loud gun outside makes everybody duck.</summary>
    void Ready(Vector3 m, Vector3 f) { if (!quiet && Outdoors.I && !Outdoors.Within(m)) Walker.Alarm(m + f * 4); if (Physics.SphereCast(m - f * .1f, D.pellets > 1 ? .12f : .02f, f, out var h, 60, Mask, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<Walker>()) Walker.Real(h.collider, out _); }
    /// <summary>The rail gun goes through everything in its way.</summary>
    void Rail(Vector3 m, Vector3 f)
    {
        var c = new Color(.5f, 1.4f, 3); var at = m; var end = m + f * 40; GoreDummy did = null; for (int k = 0; k < 4; k++) { if (!Physics.Raycast(at, f, out var h, 40, Mask, QueryTriggerInteraction.Ignore)) break; if (!h.collider.transform.IsChildOf(transform)) { var d = h.collider.GetComponentInParent<GoreDummy>(); if (!d || d != did) Weapon.Harmful(h.collider, h.point, h.normal, f, D.damage, 26, Harm.Bullet, .030f, true, true); did = d; Fx.I.Sparks(h.point, h.normal, 18, c, 6); if (!d && !h.collider.attachedRigidbody && !h.collider.GetComponentInParent<Breakable>()) { end = h.point; break; } } at = h.point + f * .30f; }
        Fx.I.Line(m, end, c, .05f, .22f, false); Fx.I.Line(m, end, new Color(1.5f, 2, 2.6f), .018f, .35f, true); Fx.I.Flash(m, c, 20); Sfx.Play(Snd.Thunder, m, .8f, 1.5f);
    }
    /// <summary>The nail stays in what it hits.</summary>
    static void Nail(RaycastHit h, Vector3 dir) { var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(g.GetComponent<Collider>()); g.name = "Nail"; g.transform.SetPositionAndRotation(h.point - dir * .012f, Quaternion.FromToRotation(Vector3.up, dir)); g.transform.localScale = new Vector3(.005f, .022f, .005f); g.transform.SetParent(h.collider.transform, true); g.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Bead"); Destroy(g, 40); }
    public void Empty() { racked = false; flick = 0; }
    public void Shell()
    {
        if (D.eject == null || D.eject.Length < 3) return; var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(g.GetComponent<Collider>()); g.name = "Shell"; g.layer = LayerMask.NameToLayer("Debris"); g.transform.position = transform.TransformPoint(PartDef.V(D.eject, 0)); g.transform.rotation = transform.rotation * Quaternion.Euler(90, 0, 0); bool big = D.pellets > 1; float s = big ? .018f : .009f; g.transform.localScale = new Vector3(s, big ? .03f : .013f, s); g.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>(big ? "ShellRed" : "ShellBrass"); g.AddComponent<BoxCollider>(); var r = g.AddComponent<Rigidbody>(); r.mass = .01f; r.linearVelocity = transform.right * Random.Range(1.4f, 2.2f) + transform.up * Random.Range(.8f, 1.6f); r.angularVelocity = Random.insideUnitSphere * 25; Destroy(g, 6);
    }
}
