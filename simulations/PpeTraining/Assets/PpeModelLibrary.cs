using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class PpeModelLibrary
{
    private readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
    private readonly Dictionary<string, Material> finishes = new Dictionary<string, Material>();
    private readonly Shader surface = Resources.Load<Shader>("PpeSurface");
    private readonly Shader optics = Resources.Load<Shader>("PpeOptics");
    private readonly PpeUvMaterials photographed = new PpeUvMaterials();
    private readonly PpeRoom room;

    public PpeModelLibrary(PpeRoom room) => this.room = room;

    private static bool IsRoomModel(string name) => name is "Helmet" or "Goggles" or "GogglesDamaged"
        or "Earmuffs" or "SafetyGlasses" or "ToolCase" or "Clipboard" or "Bench" or "WallFittings"
        or "OfficeBoard" or "DeskAccents";

    public void Dispose()
    {
        foreach (var mat in finishes.Values) UnityEngine.Object.Destroy(mat);
    }

    public Transform Place(string name, Transform parent, Vector3 center, bool groundOnMat = true, float scale = 1)
    {
        if (!models.TryGetValue(name, out var asset))
        {
            asset = Resources.Load<GameObject>((IsRoomModel(name) ? "PpeRooms/" + room + "/" : "PpeModels/") + name);
            if (asset == null) throw new InvalidOperationException("Missing PPE model: " + name);
            models.Add(name, asset);
        }

        var instance = UnityEngine.Object.Instantiate(asset, parent, false);
        instance.name = name;
        instance.transform.localPosition += center;
        instance.transform.localScale *= scale;
        var bottom = float.PositiveInfinity;
        foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>())
        {
            bottom = Mathf.Min(bottom, renderer.bounds.min.y);
            var slots = renderer.sharedMaterials;
            for (var i = 0; i < slots.Length; i++)
                slots[i] = Finish(slots[i] != null ? slots[i].name : "Polymer");
            renderer.sharedMaterials = slots;
        }
        if (groundOnMat && !float.IsPositiveInfinity(bottom))
            instance.transform.position += Vector3.up * (parent.TransformPoint(center + Vector3.down * 0.391f).y - bottom);
        return instance.transform;
    }

    private Material Finish(string name)
    {
        if (finishes.TryGetValue(name, out var cached)) return cached;
        var photographedMaterial = photographed.Create(name, surface);
        if (photographedMaterial != null)
        {
            finishes.Add(name, photographedMaterial);
            return photographedMaterial;
        }
        var material = new Material(name == "OpticalClear" ? optics : surface) { name = name };
        switch (name)
        {
            case "SafetyAmber": SetSurface(material, 240, 168, 35, 0.53f); break;
            case "AmberEdge": SetSurface(material, 171, 103, 23, 0.29f); break;
            case "Rubber": SetSurface(material, 42, 49, 52, 0.08f); break;
            case "Webbing":
                SetSurface(material, 72, 77, 81, 0.10f);
                PpeWorkbench.UseTexture(material, "Webbing", 23f, 0.79f, 0.43f);
                break;
            case "Foam": SetSurface(material, 57, 59, 61, 0.04f); break;
            case "WarningInk": SetSurface(material, 67, 69, 66, 0.09f); break;
            case "LabelStock": SetSurface(material, 221, 224, 214, 0.16f); break;
            case "FormedTeal": SetSurface(material, 38, 95, 102, 0.45f); break;
            case "BrushedMetal":
                SetSurface(material, 188, 195, 200, 0.74f);
                material.SetFloat("_Metal", 0.83f);
                break;
            case "BenchWood":
                SetSurface(material, 193, 158, 123, 0.3f);
                if (room == PpeRoom.Foundry) PpeWorkbench.UseTexture(material, "Bench", 1.13f, 0.86f, 0.33f);
                break;
            case "PowderCoat": SetSurface(material, 67, 76, 78, 0.24f); break;
            case "EnamelBlue": SetSurface(material, 47, 79, 102, 0.58f); break;
            case "StorageGray": SetSurface(material, 143, 153, 154, 0.29f); break;
            case "SignalOrange": SetSurface(material, 202, 78, 41, 0.47f); break;
            case "Paper": SetSurface(material, 230, 234, 221, 0.02f); break;
            case "StressLine": SetSurface(material, 34, 48, 53, 0.0f); break;
            case "StressLight": SetSurface(material, 228, 247, 250, 0.14f); break;
            case "FixtureWhite": SetSurface(material, 219, 224, 214, 0.25f); break;
            case "SignalRed": SetSurface(material, 165, 48, 38, 0.49f); break;
            case "Headform": SetSurface(material, 190, 176, 153, 0.14f); break;
            case "ScreenTeal":
                SetSurface(material, 37, 82, 86, 0.45f);
                material.SetFloat("_Emission", 0.20f);
                break;
            case "LightDiffuser":
                SetSurface(material, 235, 225, 196, 0.10f);
                material.SetFloat("_Emission", 0.58f);
                break;
            case "OpticalClear": material.color = new Color32(190, 206, 210, 37); break;
            default: SetSurface(material, 26, 37, 40, 0.36f); break;
        }
        if (name == "SafetyAmber") material.color = room.Tint(new Color32(242,171,56,255), new Color32(237,240,233,255), new Color32(230,81,45,255));
        if (name == "AmberEdge") material.color = room.Tint(new Color32(185,120,41,255), new Color32(175,184,184,255), new Color32(162,53,32,255));
        if (name == "EnamelBlue" || name == "FormedTeal") material.color = room.Tint(new Color32(65,100,85,255), new Color32(72,145,170,255), new Color32(85,96,68,255));
        if (name == "SignalOrange") material.color = room.Tint(new Color32(204,94,43,255), new Color32(100,169,195,255), new Color32(226,177,53,255));
        if (name == "BenchWood" && room != PpeRoom.Foundry) material.color = room == PpeRoom.Precision ? new Color32(211,226,230,255) : new Color32(67,76,65,255);
        finishes.Add(name, material);
        return material;
    }

    private static void SetSurface(Material material, byte r, byte g, byte b, float gloss)
    {
        material.color = new Color32(r, g, b, 255);
        material.SetFloat("_Gloss", gloss);
    }
}
