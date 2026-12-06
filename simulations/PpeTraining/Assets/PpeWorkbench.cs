using System.Collections.Generic;
using UnityEngine;

internal sealed partial class PpeWorkbench
{
    private static readonly Color32 Metal = new Color32(76, 111, 119, 255);
    private static readonly Color32 Dark = new Color32(35, 53, 60, 255);
    private static readonly Color32 Mint = new Color32(112, 222, 181, 255);
    private static readonly Color32 Amber = new Color32(255, 187, 90, 255);
    private static readonly Color32 Paper = new Color32(222, 233, 228, 255);

    private const int OptionsPerBay = 3;
    private const float GearScale = 0.39f;
    private const float RestHeight = Worktop + 0.169f;
    private readonly Transform[,] options = new Transform[PpeAttempt.Steps.Length, OptionsPerBay];
    private readonly MeshRenderer[,] pads = new MeshRenderer[PpeAttempt.Steps.Length, OptionsPerBay];
    private int stationIndex;
    private readonly Dictionary<Color32, Material> materials = new Dictionary<Color32, Material>();
    private readonly Shader shader = Resources.Load<Shader>("PpeSurface");
    private readonly PpeModelLibrary equipment = new PpeModelLibrary();
    private readonly Dictionary<PrimitiveType, Mesh> primitives = new Dictionary<PrimitiveType, Mesh>();
    public Vector3 Zone => ZonePosition(stationIndex);

    public PpeWorkbench()
    {
        var bays = BuildRoom();
        var shadowMesh = new Mesh { name = "Equipment contact shadow" };
        shadowMesh.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) };
        shadowMesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        shadowMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        var contactMaterial = new Material(Resources.Load<Shader>("PpeContact"));
        for (var bayIndex = 0; bayIndex < bays.Length; bayIndex++)
        {
            var bay = bays[bayIndex];
            AddContactShadow(bay, shadowMesh, contactMaterial, new Vector3(0, 0.006f, 0.09f), new Vector3(1.96f, 1, 0.68f));
            for (var i = 0; i < OptionsPerBay; i++)
            {
                var x = Position(i);
                pads[bayIndex, i] = Box(bay, new Vector3(x, Worktop + 0.007f, 0), new Vector3(0.72f, 0.012f, 0.58f), Mat)
                    .GetComponent<MeshRenderer>();
                AddContactShadow(bay, shadowMesh, contactMaterial, new Vector3(x, Worktop + 0.014f, 0.011f),
                    new Vector3(0.34f, 1, 0.247f));

                var item = PpeAttempt.Steps[bayIndex].Props[i];
                var pivot = new GameObject(item.ToString()).transform;
                pivot.SetParent(bay, false);
                pivot.localPosition = RestPosition(i);
                pivot.localScale = Vector3.one * GearScale;
                var hitBox = pivot.gameObject.AddComponent<BoxCollider>();
                hitBox.size = new Vector3(1.89f, 1.06f, 1.46f);
                hitBox.center = Vector3.down * 0.10f;
                pivot.localRotation = RestRotation(bayIndex, i);
                CreateProp(pivot, item);
                options[bayIndex, i] = pivot;
            }
        }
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
            prop.localPosition = RestPosition(i);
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
            var destination = RestPosition(i);
            if (focused == i) destination += new Vector3(0, 0.16f, -0.13f);
            else if (active) destination += new Vector3(0, 0.04f, -0.072f);
            prop.localPosition = Vector3.Lerp(prop.localPosition, destination, dt * 9);
            var rotation = focused == i ? Quaternion.Euler(-11, lensAngle, 0) : RestRotation(stationIndex, i);
            prop.localRotation = Quaternion.Slerp(prop.localRotation, rotation, dt * 8);
        }
    }

    private static float Position(int i) => (i - 1) * 0.963f;
    private static Vector3 RestPosition(int i) => new Vector3(Position(i), RestHeight, 0);
    private static Quaternion RestRotation(int zone, int i) =>
        Quaternion.Euler(0, 11 * Mathf.Sin(zone * 2.4f + i * 1.76f), 0);

    private void CreateProp(Transform root, PpeProp prop)
    {
        switch (prop)
        {
            case PpeProp.Helmet:
                equipment.Place("Helmet", root, Vector3.zero);
                break;
            case PpeProp.Clipboard:
                equipment.Place("Clipboard", root, Vector3.zero);
                break;
            case PpeProp.Glasses:
                equipment.Place("SafetyGlasses", root, Vector3.zero);
                break;
            case PpeProp.Goggles:
                equipment.Place("Goggles", root, Vector3.zero);
                break;
            case PpeProp.DamagedGoggles:
                equipment.Place("GogglesDamaged", root, Vector3.zero);
                break;
            case PpeProp.Earmuffs:
                equipment.Place("Earmuffs", root, Vector3.zero);
                break;
            case PpeProp.ProtectionKit:
                equipment.Place("SafetyGlasses", root, new Vector3(0, 0, -0.31f));
                equipment.Place("Earmuffs", root, new Vector3(0, 0, 0.48f));
                break;
            case PpeProp.Toolbox:
                equipment.Place("ToolCase", root, Vector3.zero);
                break;
            case PpeProp.MarkedBin:
                Shape(root, PrimitiveType.Cylinder, new Vector3(0, -0.05f, 0), new Vector3(0.85f, 0.32f, 0.85f), Metal);
                Shape(root, PrimitiveType.Cylinder, new Vector3(0, 0.3f, 0), new Vector3(0.93f, 0.06f, 0.93f), Dark);
                Box(root, new Vector3(0, 0, -0.43f), new Vector3(0.22f, 0.16f, 0.02f), Paper);
                break;
            case PpeProp.RejectTray:
                equipment.Place("QuarantineBin", root, Vector3.zero, scale: 2.55f);
                break;
            case PpeProp.StorageShelf:
                Box(root, new Vector3(0, 0, 0.25f), new Vector3(1.39f, 0.94f, 0.14f), Metal);
                for (var i = -1; i <= 1; i++) Box(root, new Vector3(0, i * 0.33f, 0), new Vector3(1.39f, 0.065f, 0.57f), Mint);
                Box(root, new Vector3(-0.62f, 0, 0), new Vector3(0.12f, 0.88f, 0.56f), Metal);
                Box(root, new Vector3(0.62f, 0, 0), new Vector3(0.12f, 0.88f, 0.56f), Metal);
                break;
            default:
                Box(root, Vector3.zero, new Vector3(1.45f, 0.13f, 0.77f), Metal);
                Shape(root, PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0), new Vector3(0.45f, 0.12f, 0.45f), Amber);
                Shape(root, PrimitiveType.Cylinder, new Vector3(0, 0.24f, 0), new Vector3(0.23f, 0.008f, 0.23f), Dark);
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
            if (color.Equals(Glass) || color.Equals(Zinc) || color.Equals(Steel))
            {
                mat.SetFloat("_Gloss", color.Equals(Glass) ? 0.84f : 0.55f);
                mat.SetFloat("_Metal", color.Equals(Zinc) ? 0.68f : 0.08f);
            }
            if (color.Equals(White)) mat.SetFloat("_Emission", 0.46f);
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
