using System.Collections.Generic;
using UnityEngine;

internal sealed partial class PpeWorkbench
{
    private static readonly Color32 Dark = new Color32(35, 53, 60, 255);
    private static readonly Color32 Mint = new Color32(112, 222, 181, 255);
    private static readonly Color32 Paper = new Color32(222, 233, 228, 255);

    private const int OptionsPerBay = 3;
    private const float GearScale = 0.39f;
    private const float RestHeight = Worktop + 0.169f;
    private readonly Transform[,] options = new Transform[PpeAttempt.Steps.Length, OptionsPerBay];
    private readonly MeshRenderer[,] pads = new MeshRenderer[PpeAttempt.Steps.Length, OptionsPerBay];
    private int stationIndex;
    private readonly Dictionary<Color32, Material> materials = new Dictionary<Color32, Material>();
    private readonly Shader shader = Resources.Load<Shader>("PpeSurface");
    private readonly PpeModelLibrary equipment;
    private readonly PpeRoom room;
    private Transform hall;
    private readonly List<Object> owned = new List<Object>();
    private readonly Dictionary<PrimitiveType, Mesh> primitives = new Dictionary<PrimitiveType, Mesh>();
    public Vector3 Zone => ZonePosition(stationIndex);
    public Vector3 LensFocus => Zone + RestPosition(stationIndex, 0) + new Vector3(0, .04f, -.09f);

    public PpeWorkbench(PpeRoom room)
    {
        this.room = room;
        equipment = new PpeModelLibrary(room);
        var bays = BuildRoom();
        var shadowMesh = new Mesh { name = "Equipment contact shadow" };
        shadowMesh.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) };
        shadowMesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        shadowMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        var contactMaterial = new Material(Resources.Load<Shader>("PpeContact"));
        owned.Add(shadowMesh);
        owned.Add(contactMaterial);
        for (var bayIndex = 0; bayIndex < bays.Length; bayIndex++)
        {
            var bay = bays[bayIndex];
            AddContactShadow(bay, shadowMesh, contactMaterial, new Vector3(0, 0.006f, 0.09f), new Vector3(1.96f, 1, 0.68f));
            for (var i = 0; i < OptionsPerBay; i++)
            {
                var rest = RestPosition(bayIndex, i);
                var floor = IsFloorOption(bayIndex, i);
                var level = floor ? 0.007f : Worktop + 0.007f;
                pads[bayIndex, i] = Box(bay, new Vector3(rest.x, level, rest.z), floor
                    ? new Vector3(.44f, .012f, .48f) : new Vector3(.54f, .012f, .43f), Mat)
                    .GetComponent<MeshRenderer>();
                AddContactShadow(bay, shadowMesh, contactMaterial, new Vector3(rest.x, level + .007f, rest.z),
                    new Vector3(.24f, 1, .19f));

                var item = PpeAttempt.Steps[bayIndex].Props[i];
                var pivot = new GameObject(item.ToString()).transform;
                pivot.SetParent(bay, false);
                pivot.localPosition = rest;
                pivot.localScale = Vector3.one * GearScale;
                var hitBox = pivot.gameObject.AddComponent<BoxCollider>();
                hitBox.size = floor ? new Vector3(1.15f, 1.69f, 1.15f) : new Vector3(1.44f, .89f, 1.14f);
                hitBox.center = floor ? Vector3.up * .39f : Vector3.down * .10f;
                pivot.localRotation = RestRotation(bayIndex, i);
                CreateProp(pivot, item);
                options[bayIndex, i] = pivot;
            }
        }
    }

    public void Dispose()
    {
        hall.gameObject.SetActive(false);
        Object.Destroy(hall.gameObject);
        equipment.Dispose();
        foreach (var material in materials.Values) Object.Destroy(material);
        foreach (var value in owned) Object.Destroy(value);
    }

    private static void AddContactShadow(Transform bay, Mesh mesh, Material material, Vector3 position, Vector3 scale)
    {
        var shadow = new GameObject("Soft contact shadow");
        shadow.transform.SetParent(bay, false);
        shadow.transform.localPosition = position;
        shadow.transform.localScale = scale;
        shadow.AddComponent<MeshFilter>().sharedMesh = mesh;
        shadow.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    public void Show(int zone)
    {
        for (var i = 0; i < OptionsPerBay; i++)
        {
            var prop = options[stationIndex, i];
            prop.localPosition = RestPosition(stationIndex, i);
            prop.localRotation = RestRotation(stationIndex, i);
            pads[stationIndex, i].sharedMaterial = MaterialFor(Mat);
        }
        stationIndex = zone;
    }

    public int ChoiceAt(Transform target)
    {
        for (var i = 0; i < OptionsPerBay; i++)
            if (options[stationIndex, i] == target) return i;
        return -1;
    }

    public Vector3 OptionPosition(int index) => options[stationIndex, index].position;

    public void Animate(int choices, int hovered, int focused, float lensAngle, float dt)
    {
        for (var i = 0; i < OptionsPerBay; i++)
        {
            bool active = (choices & (1 << i)) != 0;
            pads[stationIndex, i].sharedMaterial = MaterialFor(active ? Mint : hovered == i ? HoverMat : Mat);
            var prop = options[stationIndex, i];
            var destination = RestPosition(stationIndex, i);
            if (focused == i) destination += new Vector3(0, 0.124f, -0.115f);
            else if (active && !IsFloorOption(stationIndex, i)) destination += new Vector3(0, 0.014f, -0.021f);
            prop.localPosition = Vector3.Lerp(prop.localPosition, destination, dt * 9);
            var rotation = focused == i ? Quaternion.Euler(-11, lensAngle, 0) : RestRotation(stationIndex, i);
            prop.localRotation = Quaternion.Slerp(prop.localRotation, rotation, dt * 8);
        }
    }

    private static bool IsFloorOption(int zone, int i) => zone == 4 && i == 2;
    private static Vector3 RestPosition(int zone, int i)
    {
        if (IsFloorOption(zone, i)) return new Vector3(1.63f, .166f, -.74f);
        if (zone == 4) return new Vector3(i == 0 ? -.78f : .19f, RestHeight, -.03f);
        return new Vector3((i - 1) * .81f, RestHeight, 0);
    }
    private static Quaternion RestRotation(int zone, int i) =>
        Quaternion.Euler(0, 11 * Mathf.Sin(zone * 2.4f + i * 1.76f), 0);

    private void CreateProp(Transform root, PpeProp prop)
    {
        switch (prop)
        {
            case PpeProp.Helmet:
                equipment.Place("Helmet", root, Vector3.zero, scale: .54f);
                break;
            case PpeProp.Clipboard:
                equipment.Place("Clipboard", root, Vector3.zero, scale: .69f);
                break;
            case PpeProp.Glasses:
                equipment.Place("SafetyGlasses", root, Vector3.zero, scale: .33f);
                break;
            case PpeProp.Goggles:
                equipment.Place("Goggles", root, Vector3.zero, scale: .36f);
                break;
            case PpeProp.DamagedGoggles:
                equipment.Place("GogglesDamaged", root, Vector3.zero, scale: .36f);
                break;
            case PpeProp.Earmuffs:
                equipment.Place("Earmuffs", root, Vector3.zero, scale: .42f);
                break;
            case PpeProp.ProtectionKit:
                equipment.Place("SafetyGlasses", root, new Vector3(0, 0, -0.29f), scale: .33f);
                equipment.Place("Earmuffs", root, new Vector3(0, 0, 0.23f), scale: .42f);
                break;
            case PpeProp.Toolbox:
                equipment.Place("ToolCase", root, Vector3.zero, scale: .82f);
                break;
            case PpeProp.MarkedBin:
                equipment.Place("WasteBin", root, Vector3.zero, scale: 1 / GearScale);
                break;
            case PpeProp.RejectTray:
                equipment.Place("QuarantineBin", root, Vector3.zero, scale: 1.8f);
                break;
            case PpeProp.StorageShelf:
                equipment.Place("ReturnTray", root, Vector3.zero, scale: .84f / GearScale);
                equipment.Place("SafetyGlasses", root, new Vector3(-.24f, .13f, 0), scale: .33f);
                break;
            default:
                equipment.Place("CareKit", root, Vector3.zero, scale: 1 / GearScale);
                break;
        }
    }

    private GameObject Box(Transform parent, Vector3 pos, Vector3 scale, Color32 color) =>
        Shape(parent, PrimitiveType.Cube, pos, scale, color);

    private GameObject Shape(Transform parent, PrimitiveType kind, Vector3 pos, Vector3 scale, Color32 color)
    {
        if (!primitives.TryGetValue(kind, out var mesh))
        {
            var sample = GameObject.CreatePrimitive(kind);
            mesh = sample.GetComponent<MeshFilter>().sharedMesh;
            primitives.Add(kind, mesh);
            Object.Destroy(sample);
        }
        var item = new GameObject(kind.ToString());
        item.transform.SetParent(parent, false);
        item.transform.localPosition = pos;
        item.transform.localScale = scale;
        item.AddComponent<MeshFilter>().sharedMesh = mesh;
        item.AddComponent<MeshRenderer>().sharedMaterial = MaterialFor(color);
        return item;
    }

    private Material MaterialFor(Color32 color)
    {
        if (!materials.TryGetValue(color, out var mat))
        {
            mat = new Material(shader) { color = color };
            if (color.Equals(Concrete)) UseTexture(mat, "Concrete", 0.39f, 0.74f, 0.45f);
            if (color.Equals(Wall)) UseTexture(mat, "Plaster", 0.72f, 0.37f, 0.4f);
            if (color.Equals(Carpet)) UseTexture(mat, "OfficeCarpet", .83f, .88f, .38f);
            if (color.Equals(Glass) || color.Equals(Zinc) || color.Equals(Steel))
            {
                mat.SetFloat("_Gloss", color.Equals(Glass) ? 0.84f : 0.55f);
                mat.SetFloat("_Metal", color.Equals(Zinc) ? 0.68f : 0.08f);
            }
            if (color.Equals(White)) mat.SetFloat("_Emission", 0.46f);
            if (color.Equals(OfficeBlue) || color.Equals(Steel))
                mat.color = room.Tint(color, new Color32(82,135,151,255), new Color32(86,94,73,255));
            if (color.Equals(Wall) && room == PpeRoom.Precision)
            {
                mat.color = new Color32(234,239,237,255);
                mat.SetFloat("_TextureMix", .05f);
            }
            materials.Add(color, mat);
        }
        return mat;
    }

    internal static void UseTexture(Material mat, string name, float scale, float strength, float relief)
    {
        var tex = Resources.Load<Texture2D>("WorkshopTextures/" + name);
        if (tex == null) return;
        mat.EnableKeyword("PPE_TEXTURED");
        mat.SetTexture("_Albedo", tex);
        mat.SetTexture("_SurfaceNormal", Resources.Load<Texture2D>("WorkshopTextures/" + name + "Normal"));
        mat.SetTexture("_RoughnessMap", Resources.Load<Texture2D>("WorkshopTextures/" + name + "Rough"));
        mat.SetFloat("_TextureScale", scale);
        mat.SetFloat("_TextureMix", strength);
        mat.SetFloat("_Relief", relief);
    }
}
