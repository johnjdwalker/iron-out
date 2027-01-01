using UnityEngine;

/// <summary>Words on a board, label or screen.</summary>
public class Sign : MonoBehaviour
{
    public TextMesh mesh; static Material shared; static Font font;
    public string Text { get => mesh ? mesh.text : ""; set { Ready(); if (mesh.text != value) mesh.text = value; } }
    public Color Color { set { Ready(); mesh.color = value; } }
    void Awake() => Ready();
    bool done;
    void Ready()
    {
        if (done && mesh) return; done = true; if (!mesh) mesh = GetComponent<TextMesh>(); if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); mesh.font = font;
        if (!shared) { shared = new Material(Resources.Load<Material>("Letters")); shared.mainTexture = font.material.mainTexture; } GetComponent<MeshRenderer>().sharedMaterial = shared;
    }
    public static Sign Make(Transform parent, Vector3 at, Quaternion rot, float height, Color c, string text, TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        var g = new GameObject("Sign"); g.transform.SetParent(parent, false); g.transform.localPosition = at; g.transform.localRotation = rot; var t = g.AddComponent<TextMesh>(); t.fontSize = 64; t.characterSize = height * .155f; t.anchor = anchor; t.alignment = anchor == TextAnchor.UpperLeft || anchor == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center; t.color = c; t.text = text; t.fontStyle = FontStyle.Bold; var s = g.AddComponent<Sign>(); s.mesh = t; return s;
    }
}
