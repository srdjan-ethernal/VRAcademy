using UnityEngine;
using UnityEngine.Rendering;

internal sealed partial class PpeWorkbench
{
    private static readonly Color32 Carpet = new Color32(132, 142, 143, 255);
    private static readonly Color32 Aluminum = new Color32(116, 124, 127, 255);
    private static readonly Color32 OfficePaint = new Color32(218, 218, 210, 255);
    private static readonly Color32 CeilingTile = new Color32(226, 229, 223, 255);
    private static readonly Color32 OfficeBlue = new Color32(54, 76, 91, 255);

    private void BuildOffice(Transform office)
    {
        Box(office, new Vector3(-.60f, .004f, .40f), new Vector3(4.76f, .009f, 6.63f), Carpet);
        Box(office, new Vector3(-.60f, .015f, -2.89f), new Vector3(4.76f, .012f, .055f), Aluminum);
        Box(office, new Vector3(-.55f, .48f, 3.806f), new Vector3(4.72f, .958f, .071f), OfficePaint);
        Box(office, new Vector3(-.55f, .12f, 3.753f), new Vector3(4.72f, .162f, .05f), OfficeBlue);
        Box(office, new Vector3(-.55f, .956f, 3.764f), new Vector3(4.71f, .044f, .089f), Aluminum);
        AddOfficeCeiling(office);
        AddDivider(office);

        Put(office, "RealDesk", new Vector3(-.52f, .012f, 2.76f), 180);
        Put(office, "RealLaptop", new Vector3(-.86f, .81f, 2.54f), 178, .56f);
        Put(office, "RealNotebook", new Vector3(.14f, .807f, 2.51f), 192, .67f);
        Put(office, "RealChair", new Vector3(-.18f, .012f, 1.76f), 168);
        Put(office, "RealClock", new Vector3(-1.98f, 1.36f, 3.85f));
        Put(office, "RealNotebook", new Vector3(-1.43f, .952f, .22f), -7, .56f);

        equipment.Place("OfficeBoard", office, new Vector3(.25f, 0, 3.67f), groundOnMat: false);
        equipment.Place("DeskAccents", office, new Vector3(-.45f, .813f, 2.68f), groundOnMat: false);
        for (var i = 0; i < 10; i++)
            Box(office, new Vector3(-1.95f, 2.34f + i * .066f, 3.765f), new Vector3(1.45f, .012f, .09f), CeilingTile)
                .transform.localRotation = Quaternion.Euler(22, 0, 0);
    }

    private void AddOfficeCeiling(Transform office)
    {
        for (var x = 0; x < 7; x++)
        for (var z = 0; z < 5; z++)
        {
            bool lightPanel = x == 2 && (z == 1 || z == 3);
            Box(office, new Vector3(-2.75f + x * .66f, 3.11f, -.84f + z * .94f),
                new Vector3(.655f, .036f, .934f), lightPanel ? White : CeilingTile)
                .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        Box(office, new Vector3(-.78f, 3.132f, -.34f), new Vector3(4.62f, .065f, .10f), Aluminum)
            .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    private void AddDivider(Transform office)
    {
        const float edge = 1.785f;
        var glazing = new Material(Resources.Load<Shader>("PpeOptics")) { color = new Color32(201, 218, 223, 32) };
        owned.Add(glazing);
        Box(office, new Vector3(edge, .336f, 1.41f), new Vector3(.105f, .672f, 4.73f), OfficePaint);
        for (var i = 0; i < 4; i++)
        {
            var z = -.91f + i * 1.174f;
            Box(office, new Vector3(edge, 1.90f, z), new Vector3(.088f, 2.46f, .048f), Aluminum);
            Box(office, new Vector3(edge, 1.86f, z + .588f), new Vector3(.024f, 2.35f, 1.15f), Glass)
                .GetComponent<MeshRenderer>().sharedMaterial = glazing;
            Box(office, new Vector3(edge - .021f, 1.24f, z + .588f), new Vector3(.016f, .042f, 1.139f), OfficeBlue);
        }
        Box(office, new Vector3(edge, 1.86f, 3.795f), new Vector3(.084f, 2.45f, .05f), Aluminum);
        foreach (var y in new[] { .69f, 3.052f })
            Box(office, new Vector3(edge, y, 1.44f), new Vector3(.107f, .066f, 4.734f), Aluminum);
    }

    private void AddOfficeWallBoard(Transform office)
    {
        var board = new GameObject("Dispatch documents").transform;
        board.SetParent(office, false);
        board.localPosition = new Vector3(.33f, 0, -.005f);
        Box(board, new Vector3(0, 1.487f, 3.788f), new Vector3(2.22f, 1.115f, .095f), Aluminum);
        Box(board, new Vector3(0, 1.487f, 3.732f), new Vector3(2.13f, 1.024f, .036f), OfficeBlue);
        for (var i = -1; i <= 1; i++)
            AddNotice(board, i * .681f, i == 0 ? "ORDER B-04" : i > 0 ? "AREA PLAN" : "RISKS",
                i == 0 ? "NALOG B-04" : i > 0 ? "PLAN ZONE" : "RIZICI");
    }

    private Transform Put(Transform parent, string asset, Vector3 center, float yaw = 0, float scale = 1)
    {
        var model = equipment.Place(asset, parent, center, groundOnMat: false, scale: scale);
        model.localRotation = Quaternion.Euler(0, yaw, 0) * model.localRotation;
        return model;
    }
}
