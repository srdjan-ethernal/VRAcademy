using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

internal sealed class PpeUvMaterials
{
    [Serializable]
    private sealed class MaterialList
    {
        [Preserve] public MaterialEntry[] materials = Array.Empty<MaterialEntry>();
    }

    [Serializable]
    private sealed class MaterialEntry
    {
        [Preserve] public string name = "", color = "", normal = "", packed = "", occlusion = "";
        [Preserve] public float[] rgb = { 1, 1, 1 };
        [Preserve] public float metal, roughness = 1, occlusionStrength, normalScale = 1;
    }

    private const string Folder = "RealWorkshopMaterials/";
    private readonly Dictionary<string, MaterialEntry> entries = new Dictionary<string, MaterialEntry>();

    public PpeUvMaterials()
    {
        var json = Resources.Load<TextAsset>(Folder + "Materials");
        if (json == null) return;
        foreach (var entry in JsonUtility.FromJson<MaterialList>(json.text).materials)
            entries.Add(entry.name, entry);
    }

    public Material Create(string name, Shader shader)
    {
        if (!entries.TryGetValue(name, out var entry)) return null;
        var material = new Material(shader) { name = name };
        material.EnableKeyword("PPE_UV_TEXTURED");
        SetTexture(material, "_UvColor", entry.color);
        SetTexture(material, "_UvNormal", entry.normal);
        SetTexture(material, "_UvArm", entry.packed);
        SetTexture(material, "_UvAO", string.IsNullOrEmpty(entry.occlusion) ? entry.packed : entry.occlusion);
        material.SetVector("_UvTint", new Vector4(entry.rgb[0], entry.rgb[1], entry.rgb[2], 1));
        material.SetVector("_UvFactors", new Vector4(string.IsNullOrEmpty(entry.normal) ? 0 : entry.normalScale,
            entry.roughness, entry.metal, entry.occlusionStrength));
        return material;
    }

    private static void SetTexture(Material material, string property, string name)
    {
        if (!string.IsNullOrEmpty(name))
            material.SetTexture(property, Resources.Load<Texture2D>(Folder + name));
    }
}
