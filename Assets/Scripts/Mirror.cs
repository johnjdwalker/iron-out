using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>A real mirror. A second camera stands where your reflection's eyes would be and looks back through the glass. It only works while you are near it.</summary>
public class Mirror : MonoBehaviour
{
    public static Mirror I; public Renderer glass; public Vector2 size = new Vector2(.9f, 1.7f); public Camera cam; public bool On { get; private set; } public RenderTexture Picture { get; private set; } SkinnedMeshRenderer twin; MaterialPropertyBlock block, wounds; static readonly int Tex = Shader.PropertyToID("_MainTex"), Lit = Shader.PropertyToID("_Lit");
    /// <summary>For the videos, so you can be seen from outside.</summary>
    public static bool Always;
    void Awake() { I = this; block = new MaterialPropertyBlock(); wounds = new MaterialPropertyBlock(); }
    void Start()
    {
        Picture = new RenderTexture(576, 1088, 24) { antiAliasing = 2, name = "Mirror" }; cam = new GameObject("Mirror camera").AddComponent<Camera>(); cam.transform.SetParent(transform, false); cam.enabled = false; cam.targetTexture = Picture; cam.stereoTargetEye = StereoTargetEyeMask.None; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.02f, .02f, .03f); cam.cullingMask = ~LayerMask.GetMask("Player"); cam.depth = -5; var u = cam.GetUniversalAdditionalCameraData(); u.renderShadows = false; u.renderPostProcessing = false; u.allowXRRendering = false;
        var p = PlayerBody.I; var copy = Instantiate(p.skin.gameObject, p.skin.transform.parent); copy.name = "Your reflection"; copy.layer = LayerMask.NameToLayer("Mirror"); twin = copy.GetComponent<SkinnedMeshRenderer>(); var b = p.skin.bones; for (int k = 0; k < b.Length; k++) if (b[k] == p.bones[2]) b[k] = p.mirrorHead; twin.bones = b; twin.enabled = false;
        // your eyes, the same ones he has
        var pf = DummyStand.I.prefab; foreach (var o in pf.organs) { if (!o || !o.name.Contains("Eye")) continue; var g = new GameObject("Your " + o.name) { layer = copy.layer }; g.transform.SetParent(p.mirrorHead, false); g.transform.localPosition = pf.transform.InverseTransformPoint(o.position) - PlayerBody.Rest[2]; g.transform.localRotation = Quaternion.Inverse(pf.transform.rotation) * o.rotation; g.transform.localScale = o.lossyScale; g.AddComponent<MeshFilter>().sharedMesh = o.GetComponent<MeshFilter>().sharedMesh; g.AddComponent<MeshRenderer>().sharedMaterials = o.GetComponent<MeshRenderer>().sharedMaterials; }
    }
    void LateUpdate()
    {
        var p = PlayerBody.I; var e = transform.InverseTransformPoint(p.head.position); On = Always || e.z > .06f && e.z < 4.5f && Mathf.Abs(e.x) < 3.5f && Vector3.Dot(p.head.forward, (transform.position - p.head.position).normalized) > .25f; cam.enabled = twin.enabled = On; block.SetFloat(Lit, On ? 1 : 0); block.SetTexture(Tex, Picture); glass.SetPropertyBlock(block); if (!On) return;
        twin.sharedMaterial = p.skin.sharedMaterial; for (int k = 0; k < twin.sharedMesh.blendShapeCount; k++) twin.SetBlendShapeWeight(k, p.skin.GetBlendShapeWeight(k)); p.skin.GetPropertyBlock(wounds); twin.SetPropertyBlock(wounds); Aim(e);
    }
    /// <summary>Lines the picture up with the edges of the glass, seen from the reflected eye.</summary>
    void Aim(Vector3 e) { float n = Mathf.Max(e.z, .06f); cam.transform.localPosition = new Vector3(e.x, e.y, -n); cam.transform.localRotation = Quaternion.identity; cam.nearClipPlane = n; cam.farClipPlane = n + 14; cam.projectionMatrix = Matrix4x4.Frustum(-size.x / 2 - e.x, size.x / 2 - e.x, -size.y / 2 - e.y, size.y / 2 - e.y, n, n + 14); }
    void OnDestroy() { if (Picture) Picture.Release(); }
}
