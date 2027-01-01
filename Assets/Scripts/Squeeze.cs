using UnityEngine;

/// <summary>An organ in your hand. Pull the trigger of that hand and it gets squashed; all the way, and it bursts.</summary>
public class Squeeze : MonoBehaviour
{
    public Grab grab; public string called; GoreDummy d; float tight, full, born, drip; Vector3 mid; public float Tight => tight; public Vector3 Middle => transform.TransformPoint(mid); bool armed;
    public void Begin(GoreDummy owner, string name, Rigidbody rb)
    {
        d = owner; called = name; born = Time.time; mid = GetComponent<MeshFilter>().sharedMesh.bounds.center; foreach (var c in GetComponents<Collider>()) c.isTrigger = false; grab = gameObject.AddComponent<Grab>(); grab.rb = rb; grab.handle = true; grab.grip = mid; gameObject.layer = LayerMask.NameToLayer("Grab");
        grab.onGrab = () => { armed = false; Ghost(true); }; grab.onRelease = () => Ghost(false);   // it slides out of him without pushing him around
    }
    void Ghost(bool on) { foreach (var c in GetComponents<Collider>()) c.isTrigger = on; }
    void Update()
    {
        if (!grab) return; var h = grab.main; float want = 0; if (h) { if (h.trigger < .3f) armed = true; if (armed) want = h.trigger; }
        tight = Mathf.MoveTowards(tight, want, Time.deltaTime * 7); float beat = called == "HEART" && Time.time - born < 20 ? Mathf.Pow(Mathf.Max(0, Mathf.Sin((Time.time - born) * 6.5f)), 6) * .07f : 0; transform.localScale = new Vector3(1 + tight * .22f + beat, 1 - tight * .42f + beat, 1 + tight * .22f + beat);
        if (h && tight > .1f) { h.Buzz(tight * .6f, .02f); if ((drip -= Time.deltaTime * (1 + tight * 8)) < 0) { drip = .35f; Blood.I.Drop(Middle + Random.insideUnitSphere * .03f, Random.insideUnitSphere * .4f, .8f); } }
        full = tight > .88f ? full + Time.deltaTime : 0; if (full < .1f) return; h.Buzz(1, .2f); grab.LetGo(); grab = null; if (d) d.Smush(this); else Destroy(gameObject);
    }
}
