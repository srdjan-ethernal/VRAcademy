using System.Collections.Generic;
using UnityEngine;

internal sealed partial class PpeWorkbench
{
    private static readonly Color32 Concrete = new Color32(181, 181, 178, 255);
    private static readonly Color32 Wall = new Color32(223, 219, 208, 255);
    private static readonly Color32 Steel = new Color32(72, 83, 91, 255);
    private static readonly Color32 Mat = new Color32(68, 79, 84, 255);
    private static readonly Color32 HoverMat = new Color32(117, 161, 147, 255);
    private static readonly Color32 Glass = new Color32(180, 208, 214, 255);
    private static readonly Color32 White = new Color32(241, 243, 229, 255);
    private static readonly Color32 Safety = new Color32(231, 175, 47, 255);
    private static readonly Color32 Zinc = new Color32(165, 176, 175, 255);
    private static readonly Color32 Signal = new Color32(157, 51, 41, 255);
    private static readonly string[] RoomSigns = { "01  BRIEFING", "02  EQUIPMENT", "03  INSPECTION", "04  ENTRY CHECK", "05  RETURN" };
    private static readonly string[] RoomSignsSr = { "01  PRIPREMA", "02  OPREMA", "03  PREGLED", "04  ULAZ", "05  POVRAT" };
    private static readonly string[] Furnishings = { "BriefingDesk", "IssueCounter", "RepairBench", "CheckCounter", "ReturnCounter" };
    private readonly List<(TextMesh Label, string English, string Serbian)> roomLabels =
        new List<(TextMesh Label, string English, string Serbian)>();
    private const float Worktop = 0.94f;

    private static Vector3 ZonePosition(int zone) => new Vector3((zone - 2) * 4.12f, 0, 0);

    private Transform[] BuildRoom()
    {
        var hall = new GameObject("Workshop B-04").transform;
        var yard = new GameObject("Service yard").transform;
        yard.SetParent(hall, false);
        Box(yard, new Vector3(0, -0.23f, 11), new Vector3(52, 0.4f, 23), Concrete);
        Box(yard, new Vector3(-7.4f, 2.3f, 16.6f), new Vector3(13, 4.6f, 6.0f), Concrete);
        Box(yard, new Vector3(-7.4f, 4.63f, 16.6f), new Vector3(13.2f, 0.25f, 6.2f), Zinc);
        Box(yard, new Vector3(-7.4f, 3.58f, 13.57f), new Vector3(12.1f, 0.74f, 0.09f), Steel);
        for (var i = 0; i < 10; i++)
            Box(yard, new Vector3(-13.1f + i * 1.24f, 3.58f, 13.50f), new Vector3(1.13f, 0.64f, 0.03f), Glass);
        Box(yard, new Vector3(9.7f, 1.97f, 19f), new Vector3(15, 3.94f, 6.4f), Wall);
        for (var i = 0; i < 14; i++)
            Box(yard, new Vector3(3.5f + i * .93f, 1.98f, 15.76f), new Vector3(.045f, 3.92f, .05f), Zinc);
        var path = Box(yard, new Vector3(0, -0.022f, 8.6f), new Vector3(36f, .024f, 3.0f), Concrete);
        path.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor(Steel);
        for (var i = -7; i <= 7; i++)
            Box(yard, new Vector3(i * 2.3f, -0.006f, 9), new Vector3(1.08f, .002f, .048f), Paper);
        foreach (var part in yard.GetComponentsInChildren<MeshRenderer>())
            part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Box(hall, new Vector3(0, -0.14f, -1.05f), new Vector3(22.9f, 0.28f, 10.2f), Concrete);
        Box(hall, new Vector3(0, 1.12f, 4.05f), new Vector3(22.9f, 2.24f, 0.23f), Wall);
        Box(hall, new Vector3(0, 3.66f, 4.05f), new Vector3(22.9f, 0.74f, 0.23f), Wall);
        Box(hall, new Vector3(0, 4.06f, -1.05f), new Vector3(22.9f, 0.13f, 10.2f), Wall)
            .GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Box(hall, new Vector3(0, 2.01f, -6.18f), new Vector3(22.9f, 4.02f, 0.16f), Wall);
        LoadingDoor(hall);
        Box(hall, new Vector3(0, 0.115f, 3.907f), new Vector3(22.75f, 0.23f, 0.075f), Steel);
        foreach (var x in new[] { -10.86f, -6.15f, -2.05f, 2.05f, 6.15f, 10.86f })
        {
            Box(hall, new Vector3(x, 2.00f, 3.79f), new Vector3(.128f, 4.00f, .235f), Steel);
            Box(hall, new Vector3(x, .03f, 3.79f), new Vector3(.22f, .06f, .30f), Zinc);
        }
        foreach (var side in new[] { -1, 1 })
        {
            var x = side * 11.32f;
            Box(hall, new Vector3(x, 2.01f, -1.05f), new Vector3(0.22f, 4.02f, 10.1f), Wall);
            Box(hall, new Vector3(x - side * 0.121f, 0.12f, -1.05f), new Vector3(0.055f, 0.24f, 10.1f), Steel);
            Box(hall, new Vector3(x - side * 0.128f, 1.11f, -1.05f), new Vector3(0.037f, 0.13f, 10.1f), Mat);
            for (var z = -5; z <= 3; z += 2)
                Box(hall, new Vector3(x - side * 0.13f, 2f, z), new Vector3(0.14f, 4.02f, 0.13f), Zinc);
        }

        var windows = new Material(Resources.Load<Shader>("PpeOptics")) { color = new Color32(192, 213, 222, 35) };
        for (var i = -5; i <= 5; i++)
        {
            var x = i * 2.06f;
            Box(hall, new Vector3(x - 0.99f, 2.76f, 3.92f), new Vector3(0.087f, 1.22f, 0.19f), Zinc);
            Box(hall, new Vector3(x, 2.79f, 4.06f), new Vector3(1.99f, 1.18f, 0.022f), Glass)
                .GetComponent<MeshRenderer>().sharedMaterial = windows;
            Box(hall, new Vector3(x, 2.258f, 3.89f), new Vector3(2.02f, 0.052f, 0.251f), Zinc);
            Box(hall, new Vector3(x, 3.31f, 3.912f), new Vector3(2.02f, 0.079f, 0.162f), Zinc);
            Box(hall, new Vector3(x, 2.93f, 3.946f), new Vector3(2.02f, 0.022f, 0.073f), Steel);
        }

        for (var i = -4; i <= 4; i++)
        {
            var x = i * 2.57f;
            Box(hall, new Vector3(x, 3.78f, -1.08f), new Vector3(0.138f, 0.27f, 9.98f), Steel);
            Box(hall, new Vector3(x, 3.86f, -1.08f), new Vector3(0.27f, 0.047f, 9.97f), Zinc);
            Box(hall, new Vector3(x, 3.66f, -1.08f), new Vector3(0.27f, 0.047f, 9.97f), Zinc);
            Box(hall, new Vector3(x + 0.57f, 3.69f, 0.68f), new Vector3(0.22f, 0.091f, 1.69f), Steel);
            for (var side = -1; side <= 1; side += 2)
                Box(hall, new Vector3(x + 0.57f + side * .044f, 3.637f, 0.68f), new Vector3(0.068f, 0.021f, 1.58f), White);
        }
        Box(hall, new Vector3(0, 3.61f, 3.24f), new Vector3(22.63f, 0.126f, 0.32f), Steel);
        Box(hall, new Vector3(0, 3.557f, 3.07f), new Vector3(22.63f, 0.054f, 0.024f), Zinc);
        for (var i = -21; i < 22; i++)
            Box(hall, new Vector3(i * 0.5f, 3.546f, 3.24f), new Vector3(0.028f, 0.041f, 0.32f), Zinc);
        var conduit = Shape(hall, PrimitiveType.Cylinder, new Vector3(0, 2.231f, 3.89f),
            new Vector3(0.041f, 11.15f, 0.041f), Zinc);
        conduit.transform.localRotation = Quaternion.Euler(0, 0, 90);

        Box(hall, new Vector3(0, 0.002f, -1.17f), new Vector3(22.63f, 0.003f, 0.083f), Safety);
        Box(hall, new Vector3(0, 0.002f, -4.8f), new Vector3(22.63f, 0.003f, 0.072f), Safety);
        for (var i = -11; i <= 11; i++)
            Box(hall, new Vector3(i * 0.98f, 0.004f, -2.98f), new Vector3(0.47f, 0.002f, 0.036f), Paper);
        for (var i = -4; i <= 4; i++)
            Box(hall, new Vector3(i * 2.42f, 0.0025f, -0.9f), new Vector3(0.015f, 0.002f, 9.9f), Dark);

        var bays = new Transform[PpeAttempt.Steps.Length];
        for (var i = 0; i < bays.Length; i++)
        {
            var bay = new GameObject("Workshop bay " + (i + 1)).transform;
            bay.SetParent(hall, false);
            bay.localPosition = ZonePosition(i);
            bays[i] = bay;
            equipment.Place(Furnishings[i], bay, Vector3.zero, groundOnMat: false);
            BuildBayBackdrop(bay, i);
            MakeSign(bay, new Vector3(i == 0 ? .33f : 0, 2.144f, 3.867f), RoomSigns[i],
                0.057f, Mat, 1.34f, 0.16f, RoomSignsSr[i]);
            AddOutlet(bay, i % 2 == 0 ? 1.53f : -1.67f);
        }
        MakeSign(hall, new Vector3(-10.1f, 1.84f, 3.885f), "B-04", 0.085f, Steel, 0.68f, 0.19f);
        BuildExitDoor(hall);
        return bays;
    }

    private void BuildExitDoor(Transform hall)
    {
        var door = new GameObject("East personnel door").transform;
        door.SetParent(hall, false);
        door.localPosition = new Vector3(11.19f, 0, 2.24f);
        door.localRotation = Quaternion.Euler(0, 90, 0);
        Box(door, new Vector3(0, 1.061f, .003f), new Vector3(1.07f, 2.122f, .065f), Steel);
        Box(door, new Vector3(0, 1.044f, -.035f), new Vector3(.98f, 2.066f, .035f), OfficePaint);
        Box(door, new Vector3(0, .119f, -.059f), new Vector3(.931f, .184f, .015f), Aluminum);
        Box(door, new Vector3(.332f, 1.033f, -.065f), new Vector3(.075f, .135f, .026f), Zinc);
        Box(door, new Vector3(.276f, 1.051f, -.09f), new Vector3(.164f, .032f, .041f), Steel);
        MakeSign(door, new Vector3(0, 2.251f, .005f), "EXIT", .051f, new Color32(32, 113, 71, 255), .75f, .15f, "IZLAZ");
    }

    private void LoadingDoor(Transform hall)
    {
        var door = new GameObject("Loading end wall").transform;
        door.SetParent(hall, false);
        door.localPosition = new Vector3(3.35f, 0, -6.02f);
        door.localRotation = Quaternion.Euler(0, 180, 0);
        Box(door, new Vector3(0, 1.37f, 0), new Vector3(3.13f, 2.74f, .098f), Zinc);
        for (var i = 0; i < 24; i++)
            Box(door, new Vector3(0, 0.05f + i * .112f, -.057f), new Vector3(3.04f, .012f, .036f), Steel);
        foreach (var x in new[] { -1.58f, 1.58f })
        {
            Box(door, new Vector3(x, 1.37f, -.062f), new Vector3(.128f, 2.74f, .15f), Steel);
            Box(door, new Vector3(x * 1.12f, .40f, -.27f), new Vector3(.102f, .8f, .112f), Safety);
        }
        Box(door, new Vector3(0, 2.93f, -.069f), new Vector3(3.34f, .36f, .38f), Steel);
        MakeSign(door, new Vector3(0, 3.31f, -.04f), "GOODS IN", .051f, Steel, 1.22f, .17f, "PRIJEM ROBE");
    }

    private void BuildBayBackdrop(Transform bay, int zone)
    {
        switch (zone)
        {
            case 0:
                BuildOffice(bay);
                break;
            case 1:
                equipment.Place("LockerBank", bay, new Vector3(-.53f, 0, 3.32f), groundOnMat: false);
                Put(bay, "RealRack", new Vector3(1.43f, 0, 3.34f), 180, .97f);
                Put(bay, "RealCart", new Vector3(-1.24f, 0, 1.32f), 160, .77f);
                Put(bay, "RealGloves", new Vector3(1.36f, Worktop, .26f), -22);
                Put(bay, "Helmet", new Vector3(1.46f, 1.909f, 3.32f), -19, .207f);
                break;
            case 2:
                Rack(bay, -.47f, 3.49f, Signal);
                Put(bay, "RealRack", new Vector3(.67f, 0, 3.42f), 180);
                Put(bay, "RealChest", new Vector3(-1.58f, 0, 1.55f), 154);
                equipment.Place("InspectionLamp", bay, new Vector3(-0.67f, Worktop, 0.43f), groundOnMat: false);
                Box(bay, new Vector3(-1.10f, .015f, -1.01f), new Vector3(1.07f, .028f, .67f), Dark);
                break;
            case 3:
                equipment.Place("GuardedMachine", bay, new Vector3(0.64f, 0, 2.89f), groundOnMat: false, scale: 1.28f)
                    .localRotation = Quaternion.Euler(0, -12, 0);
                equipment.Place("FitHeadform", bay, new Vector3(-1.62f, Worktop, 0.348f), groundOnMat: false);
                equipment.Place("Earmuffs", bay, new Vector3(-1.62f, Worktop + 0.32f, 0.365f), groundOnMat: false, scale: 0.20f);
                foreach (var side in new[] { -1, 1 })
                {
                    Box(bay, new Vector3(side * 1.43f, 0.401f, 2.13f), new Vector3(0.094f, 0.76f, 0.101f), Safety);
                    Box(bay, new Vector3(side * 1.43f, 0.66f, 2.72f), new Vector3(0.065f, 0.053f, 1.12f), Safety);
                }
                for (var i = -4; i <= 4; i++)
                {
                    var stripe = Box(bay, new Vector3(i * 0.272f, 0.006f, 1.98f), new Vector3(0.13f, 0.004f, 0.28f), Safety);
                    stripe.transform.localRotation = Quaternion.Euler(0, -35, 0);
                }
                break;
            default:
                equipment.Place("ReturnSink", bay, new Vector3(-1.10f, 0, 3.39f), groundOnMat: false);
                Rack(bay, 0.65f, 3.45f, Mat);
                Put(bay, "RealRack", new Vector3(1.79f, 0, 3.44f), 180);
                break;
        }
    }

    private void AddNotice(Transform bay, float x, string title, string titleSr)
    {
        Box(bay, new Vector3(x, 1.505f, 3.697f), new Vector3(0.576f, 0.753f, 0.012f), Paper);
        MakeSign(bay, new Vector3(x, 1.771f, 3.684f), title, 0.034f, Steel, 0.517f, 0.082f, titleSr);
        for (var i = 0; i < 5; i++)
        {
            Box(bay, new Vector3(x - 0.205f, 1.64f - i * .083f, 3.686f), new Vector3(0.025f, 0.02f, 0.003f), Safety);
            Box(bay, new Vector3(x - 0.036f, 1.64f - i * .083f, 3.681f), new Vector3(0.26f + 0.06f * (i % 2), 0.011f, 0.003f), Steel);
        }
    }

    private void AddOutlet(Transform bay, float x)
    {
        Box(bay, new Vector3(x, 1.77f, 3.89f), new Vector3(.026f, .85f, .035f), Zinc);
        Box(bay, new Vector3(x, 1.34f, 3.872f), new Vector3(.15f, .093f, .037f), Paper);
        for (var i = -1; i <= 1; i += 2)
        {
            var socket = Shape(bay, PrimitiveType.Cylinder, new Vector3(x + .036f * i, 1.34f, 3.850f),
                new Vector3(.050f, .003f, .050f), Steel);
            socket.transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (var pin = -1; pin <= 1; pin += 2)
                Box(bay, new Vector3(x + .036f * i + .011f * pin, 1.34f, 3.846f), new Vector3(.004f, .008f, .001f), Dark);
        }
    }

    private void Rack(Transform bay, float x, float z, Color32 bin)
    {
        foreach (var side in new[] { -1, 1 })
            Box(bay, new Vector3(x + side * 0.513f, 0.938f, z), new Vector3(0.067f, 1.876f, 0.528f), Zinc);
        Box(bay, new Vector3(x, 0.938f, z + 0.248f), new Vector3(1.02f, 1.876f, 0.041f), Steel);
        for (var level = 0; level < 4; level++)
        {
            var y = 0.17f + level * 0.413f;
            Box(bay, new Vector3(x, y, z), new Vector3(1.02f, 0.044f, 0.526f), Zinc);
            for (var i = -1; i <= 1; i++)
            {
                var slot = x + i * 0.306f;
                if (i == 1 && level % 2 == 1) continue;
                if (level == 3 && i == 0)
                {
                    equipment.Place("ToolCase", bay, new Vector3(slot, y + .117f, z), groundOnMat: false, scale: .16f);
                    continue;
                }
                if (bin.Equals(Signal) && level == 1 && i == 0)
                    equipment.Place("QuarantineBin", bay, new Vector3(slot, y + .025f, z), groundOnMat: false, scale: .62f);
                else
                    equipment.Place("StockBin", bay, new Vector3(slot, y + .023f, z), groundOnMat: false, scale: .68f);
            }
        }
    }

    public void SetLanguage(bool serbian)
    {
        foreach (var sign in roomLabels)
            sign.Label.text = serbian ? sign.Serbian : sign.English;
    }

    private void MakeSign(Transform parent, Vector3 position, string label, float size, Color32 plate, float width, float height,
        string labelSr = null)
    {
        Box(parent, position, new Vector3(width, height, 0.018f), plate);
        var sign = new GameObject(label);
        sign.transform.SetParent(parent, false);
        sign.transform.localPosition = position + Vector3.back * 0.012f;
        var text = sign.AddComponent<TextMesh>();
        text.text = label;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 64;
        var letters = Mathf.Max(label.Length, labelSr?.Length ?? 0);
        text.characterSize = Mathf.Min(size * 0.45f, width / (letters * 2.8f));
        text.fontStyle = FontStyle.Bold;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = White;
        sign.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
        if (labelSr != null) roomLabels.Add((text, label, labelSr));
    }
}
