using UnityEngine;

/// <summary>One part of something being built: it can be hot, hammered into shape, put in place, welded and painted.</summary>
public class BuildPart : MonoBehaviour
{
    public PartDef def; public Transform model; public Renderer body; public Grab grab; public bool placed, shaped = true, wired; public float heat, raw; public float[] welds; public Sign label; public Vector3 shelfAt; public Quaternion shelfRot; public bool onShelf = true; public bool onAnvil; /// <summary>False until the part maker has pressed it out of metal.</summary>
    public bool made = true;
    public Color? main, second; MaterialPropertyBlock block; float shownHeat = -1;
    static readonly int Heat = Shader.PropertyToID("_Heat"), BaseC = Shader.PropertyToID("_BaseColor"), Second = Shader.PropertyToID("_Color2");
    public void Begin(PartDef d)
    {
        def = d; model = transform.GetChild(0); body = model.GetComponent<Renderer>(); welds = new float[d.Welds]; shaped = !d.hot; raw = d.hot ? 1 : 0; var rb = gameObject.AddComponent<Rigidbody>(); rb.mass = .6f; rb.isKinematic = true; grab = gameObject.AddComponent<Grab>(); grab.rb = rb; Layer("Grab"); grab.onGrab = () => { onShelf = onAnvil = false; }; Look();
    }
    public Mesh Mesh => model.GetComponent<MeshFilter>().sharedMesh;
    /// <summary>It comes out of the press and lies on the bed. Parts that still have to be forged come out glowing and rough.</summary>
    public void Made(Vector3 bed)
    {
        made = true; gameObject.SetActive(true); onShelf = false; grab.rb.isKinematic = true; if (!shaped) heat = 1; Look(); transform.SetPositionAndRotation(bed, shelfRot); var b = body.bounds; transform.position += new Vector3(bed.x - b.center.x, bed.y - b.min.y + .002f, bed.z - b.center.z); grab.rb.position = transform.position; grab.rb.rotation = transform.rotation;
    }
    public void Unmake() { grab.LetGo(); made = false; onShelf = true; onAnvil = false; heat = 0; if (def.hot) { shaped = false; raw = 1; } grab.rb.isKinematic = true; transform.SetPositionAndRotation(shelfAt, shelfRot); Look(); gameObject.SetActive(false); }
    public void Layer(string n) { int l = LayerMask.NameToLayer(n); foreach (var t in GetComponentsInChildren<Transform>()) t.gameObject.layer = l; }
    public bool Welded { get { foreach (var w in welds) if (w < 1) return false; return true; } }
    public void Paint(Color? a, Color? b) { if (a != null) main = a; if (b != null) second = b; Look(); }
    public void Look()
    {
        block ??= new MaterialPropertyBlock(); var ms = body.sharedMaterials; shownHeat = heat; model.localScale = Vector3.Lerp(Vector3.one, new Vector3(1.16f, .80f, 1.10f), raw);
        for (int i = 0; i < ms.Length; i++)
        {
            block.Clear(); block.SetFloat(Heat, heat); string n = ms[i].name; var bare = new Color(.36f, .37f, .39f);
            if (n is "Paint" or "Cloth" or "Weave") { block.SetColor(BaseC, main ?? (n == "Cloth" ? new Color(.5f, .47f, .42f) : bare)); block.SetColor(Second, second ?? bare * .8f); } else if (n == "Paint2") block.SetColor(BaseC, second ?? bare); body.SetPropertyBlock(block, i);
        }
    }
    void Update() { if (heat > 0 && !(Forge.I && Forge.I.Near(transform.position))) heat = Mathf.Max(0, heat - Time.deltaTime / (onAnvil ? 150 : 45)); if (Mathf.Abs(heat - shownHeat) > .01f) Look(); }
    /// <summary>A hammer blow on the anvil. Returns true when the part is finished.</summary>
    public bool Strike(float amount) { raw = Mathf.Max(0, raw - amount); if (raw <= .01f) { raw = 0; shaped = true; } Look(); return shaped; }
    public void Place(Transform rig) { placed = true; onAnvil = onShelf = false; grab.LetGo(); grab.locked = true; grab.rb.isKinematic = true; transform.SetParent(rig, true); transform.localPosition = def.Center; transform.localRotation = Quaternion.identity; foreach (var c in GetComponentsInChildren<Collider>()) c.isTrigger = true; }
}
