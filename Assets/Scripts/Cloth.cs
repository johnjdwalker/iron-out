using System.Collections.Generic;
using UnityEngine;

/// <summary>A shirt or vest on a real body: it gets bloody and torn where something hits it, so you see the wound through it.</summary>
public class Cloth : MonoBehaviour
{
    Mesh mesh; Vector3[] v; Color[] col; bool dark;
    public static void Wear(Transform on, Mesh from, Material[] mats, Vector3 at, Quaternion rot, string name)
    {
        var g = new GameObject("Worn " + name); g.transform.SetParent(on, false); g.transform.localPosition = at; g.transform.localRotation = rot; var c = g.AddComponent<Cloth>(); c.mesh = Instantiate(from); c.v = c.mesh.vertices; var n = c.mesh.normals; bool tight = name is not ("Hat" or "Glasses" or "Goggles" or "Brim" or "Propeller"); if (tight) for (int k = 0; k < c.v.Length; k++) c.v[k] += n[k] * .010f; c.mesh.vertices = c.v; c.mesh.boneWeights = null; c.col = c.mesh.colors; if (c.col.Length != c.v.Length) c.col = null; c.mesh.RecalculateBounds(); g.AddComponent<MeshFilter>().sharedMesh = c.mesh; g.AddComponent<MeshRenderer>().sharedMaterials = mats;
    }
    public void Tear(Vector3 world, float damage, Harm harm)
    {
        var p = transform.InverseTransformPoint(world); if (mesh.bounds.SqrDistance(p) > .01f) return; float hole = harm is Harm.Fist or Harm.Blunt ? damage > 22 ? .035f : 0 : Mathf.Clamp(.016f + damage * .0005f, .018f, .06f), stain = Mathf.Clamp(.03f + damage * .0012f, .03f, .12f); bool any = false;
        if (col != null) { for (int k = 0; k < v.Length; k++) { float d = (v[k] - p).magnitude; if (d > stain * 1.5f) continue; float s = Mathf.Clamp01(1.5f - d / stain); any = true; col[k] = Color.Lerp(col[k], new Color(.20f, .008f, .006f, col[k].a), s * .92f); } if (any) mesh.colors = col; }
        if (hole > 0) for (int s = 0; s < mesh.subMeshCount; s++) { var t = mesh.GetTriangles(s); var keep = new List<int>(t.Length); for (int k = 0; k < t.Length; k += 3) { var c = (v[t[k]] + v[t[k + 1]] + v[t[k + 2]]) / 3; if ((c - p).sqrMagnitude > hole * hole) { keep.Add(t[k]); keep.Add(t[k + 1]); keep.Add(t[k + 2]); } } if (keep.Count != t.Length) mesh.SetTriangles(keep, s); }
    }
    void OnDestroy() { if (mesh) Destroy(mesh); }
}
