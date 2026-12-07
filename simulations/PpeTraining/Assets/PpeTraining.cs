using System;
using UnityEngine;

public sealed class PpeTraining : MonoBehaviour
{
    private static readonly Color Background = new Color32(248, 250, 249, 255);
    private static readonly Color Sheet = new Color32(235, 241, 238, 255);
    private static readonly Color Accent = new Color32(16, 105, 98, 255);
    private static readonly Color Caution = new Color32(185, 92, 36, 255);
    private static readonly Color Text = new Color32(19, 35, 40, 255);
    private static readonly Color Muted = new Color32(66, 88, 88, 255);
    private static readonly Color ControlFill = new Color32(222, 233, 228, 255);
    private static readonly Color ControlHover = new Color32(203, 222, 213, 255);
    private static readonly Color Divider = new Color32(200, 214, 207, 255);
    private static readonly Color TopTint = new Color32(17, 28, 34, 223);
    private static readonly Color Panel = new Color32(249, 250, 248, 248);
    private static readonly Color TopText = new Color32(229, 235, 233, 255);

    private PpeAttempt attempt = new PpeAttempt();
    private PpeWorkbench workbench;
    private PpeRoom room;
    private bool roomPicker;
    private Camera view;
    private bool serbian;
    private int choices;
    private int reviewedStations;
    private bool inspecting, inspectionOpened, overview, briefing = true, sceneDragging, sceneMoved;
    private float lensAngle;
    private int hovered = -1;
    private Vector2 look;
    private Rect taskPanel;
    private float upperBand, lowerBand;
    private GUIStyle titleStyle, bodyStyle, smallStyle, optionStyle, actionStyle, hudStyle, tagStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Open()
    {
        new GameObject("PPE Training").AddComponent<PpeTraining>();
    }

    private void Awake()
    {
        serbian = Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out var url)
            && url.Query.IndexOf("language=sr", StringComparison.OrdinalIgnoreCase) >= 0;
        foreach (var existing in FindObjectsByType<Camera>()) existing.enabled = false;
        view = new GameObject("Training camera").AddComponent<Camera>();
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color32(174, 194, 210, 255);
        view.nearClipPlane = 0.045f;
        view.farClipPlane = 55;
        view.allowMSAA = true;
        if (Screen.width >= 650) view.gameObject.AddComponent<PpeOcclusion>();
        QualitySettings.antiAliasing = 2;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.shadowCascades = 2;
        var reflection = Resources.Load<Cubemap>("WorkshopTextures/Foundry");
        if (reflection != null) Shader.SetGlobalTexture("_PpeWorkshopReflection", reflection);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = view.backgroundColor;
        RenderSettings.fogStartDistance = 14;
        RenderSettings.fogEndDistance = 46;
        var key = new GameObject("Workshop daylight").AddComponent<Light>();
        key.type = LightType.Directional;
        key.color = new Color32(252, 243, 231, 255);
        key.intensity = 1.32f;
        key.shadows = LightShadows.Soft;
        key.shadowStrength = 0.63f;
        key.shadowBias = 0.049f;
        key.shadowNormalBias = 0.24f;
        key.transform.rotation = Quaternion.LookRotation(new Vector3(-0.44f, -0.74f, -0.48f));
        RenderSettings.sun = key;
        QualitySettings.shadowDistance = 24;
        view.aspect = (float)Screen.width / Mathf.Max(Screen.height, 1);
        SelectRoom(PpeRooms.OnLoad(Application.absoluteURL));
        SyncRoomControl();
        UpdateCamera(1);
    }

    private void SelectRoom(PpeRoom next)
    {
        roomPicker = false;
        if (workbench != null && room == next) return;
        workbench?.Dispose();
        room = next;
        RenderSettings.sun.color = room.Tint(new Color32(255,239,215,255),
            new Color32(232,246,255,255), new Color32(255,230,201,255));
        workbench = new PpeWorkbench(room);
        workbench.SetLanguage(serbian);
        workbench.Show(attempt.StepIndex);
        hovered = -1;
        Debug.Log("PPE room: " + room);
    }

    private bool CanChooseRoom => attempt.StepIndex == 0 && !attempt.Answer.HasValue && !attempt.Finished;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void PpeRoomState(int selected, int editable, int sr);
#endif
    private void SyncRoomControl()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        PpeRoomState((int)room, CanChooseRoom ? 1 : 0, serbian ? 1 : 0);
#endif
    }

    [UnityEngine.Scripting.Preserve]
    public void ChooseRoom(string value)
    {
        if (!CanChooseRoom) return;
        foreach (var option in PpeRooms.All)
            if (value == option.ToString())
            {
                SelectRoom(option);
                break;
            }
        SyncRoomControl();
    }

    private string Say(string english, string sr) => serbian ? sr : english;

    private void Update()
    {
        if (attempt.Finished) return;
        view.aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        UpdateCamera(1f - Mathf.Exp(-Time.deltaTime * 6));
        workbench.Animate(choices, hovered, inspecting && !overview ? 0 : -1, lensAngle, Time.deltaTime);
    }

    private void UpdateCamera(float blend)
    {
        var zoom = inspecting && !overview ? workbench.LensFocus : workbench.Zone;
        var narrow = view.aspect < 0.85f;
        var retreat = Mathf.Max(0, 1.31f - view.aspect) * 2.46f;
        var stationAngle = (attempt.StepIndex % 2 == 0 ? -.57f : .58f) * (narrow ? .32f : 1f);
        var returning = attempt.StepIndex == 4;
        var destination = zoom + (inspecting
            ? new Vector3(-0.04f, 0.13f, narrow ? -.67f : -.48f)
            : new Vector3(stationAngle, 1.66f, -2.57f - retreat));
        var focus = zoom + (inspecting ? new Vector3(.01f, 0, .02f) : new Vector3(returning ? .28f : .01f,
            returning ? .79f : narrow ? 1.19f : 1.25f, .20f));
        var fieldOfView = inspecting ? (narrow ? 42f : 33f) : narrow ? 61f : 52f;
        if (overview)
        {
            destination = narrow ? new Vector3(-10.71f, 2.44f, -4.86f) : new Vector3(0, 2.65f, -5.81f);
            focus = narrow ? new Vector3(3.8f, .99f, 1.07f) : new Vector3(0, 1.07f, 1.74f);
            fieldOfView = narrow ? 73 : Mathf.Clamp(106 - (view.aspect - 1.35f) * 30, 76, 104);
        }
        var rotation = Quaternion.LookRotation(focus - destination);
        if (!inspecting) rotation *= Quaternion.Euler(look.y, look.x, 0);
        view.transform.position = Vector3.Lerp(view.transform.position, destination, blend);
        view.transform.rotation = Quaternion.Slerp(view.transform.rotation, rotation, blend);
        view.fieldOfView = Mathf.Lerp(view.fieldOfView, fieldOfView, blend);
    }

    private void ToggleChoice(int index)
    {
        var bit = 1 << index;
        if ((choices & bit) != 0) choices &= ~bit;
        else if (attempt.Current.PickCount == 1) choices = bit;
        else if (PpeAttempt.CountSelections(choices) < attempt.Current.PickCount) choices |= bit;
    }

    private void OnGUI()
    {
        MakeStyles();
        float width = Screen.width;
        float height = Screen.height;
        float inset = width < 560 ? 14 : 24;
        bool compact = width < 630 && height > 510;
        var step = attempt.Current;
        string heading = step == null ? Say("Assessment complete", "Provera je zavrsena") : overview
            ? room.Label(serbian) : Say(step.Title, step.SerbianTitle);
        var textWidth = width - inset * 2;
        upperBand = attempt.Finished ? 88 : 63;
        lowerBand = attempt.Finished ? 0 : overview ? 66 : compact ? 226 : 119;

        Paint(new Rect(0, 0, width, upperBand), attempt.Finished ? Background : TopTint);
        Paint(new Rect(0, upperBand - 1, width, 1), Divider);
        var roomRect = new Rect(inset, 10, Mathf.Min(262, textWidth - 170), 33);
        var canChooseRoom = CanChooseRoom;
        if (canChooseRoom)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (DrawButton(roomRect, (width >= 540 ? Say("Room: ", "Prostor: ") : "") + room.Label(serbian) + "  +"))
            {
                roomPicker = !roomPicker;
                sceneDragging = false;
            }
#endif
        }
        else GUI.Label(roomRect, width < 500 ? "PPE / B-04" : "B-04  /  " + room.Label(serbian), attempt.Finished ? smallStyle : hudStyle);
        if (!attempt.Finished && DrawButton(new Rect(width - inset - 158, 12, 90, 28),
            overview ? Say("Station", "Stanica") : Say("Workshop", "Radionica")))
        {
            overview = !overview;
            roomPicker = false;
            inspecting = false;
            look = Vector2.zero;
        }
        if (DrawButton(new Rect(width - inset - 60, 12, 60, 28), serbian ? "EN" : "SR"))
        {
            serbian = !serbian;
            workbench.SetLanguage(serbian);
            SyncRoomControl();
        }

        DrawProgress(inset, upperBand - 7, textWidth);

        if (roomPicker && canChooseRoom)
        {
            var w = Mathf.Min(322, textWidth);
            Paint(new Rect(inset, upperBand + 6, w, 192), Panel);
            GUI.Label(new Rect(inset + 12, upperBand + 14, w - 24, 26),
                Say("Training environment", "Prostor za obuku"), smallStyle);
            for (var i = 0; i < PpeRooms.All.Length; i++)
            {
                var choice = PpeRooms.All[i];
                if (DrawButton(new Rect(inset + 10, upperBand + 47 + i * 48, w - 20, 40),
                    ((char)('A' + i)) + "  /  " + choice.Label(serbian), primary: choice == room))
                    SelectRoom(choice);
            }
            return;
        }

        if (attempt.Finished)
        {
            GUI.Label(new Rect(inset, 43, textWidth, 33), heading, titleStyle);
            DrawResult(width, height, inset);
            return;
        }

        var start = height - lowerBand;
        taskPanel = Rect.zero;
        if (overview)
        {
            HandleScene(upperBand, start, height);
            Paint(new Rect(0, start, width, lowerBand), TopTint);
            GUI.Label(new Rect(inset, start + 15, textWidth - 172, 39), heading, hudStyle);
            if (DrawButton(new Rect(width - inset - 164, start + 12, 164, 41),
                Say("Return to station", "Nazad na stanicu"), primary: true))
            {
                overview = false;
                look = Vector2.zero;
            }
            return;
        }

        DrawBriefing(inset, Mathf.Min(compact ? 385 : 318, textWidth), heading, step);
        HandleScene(upperBand, start, height);
        if (!inspecting && !attempt.Answer.HasValue && hovered >= 0)
        {
            var viewport = view.WorldToScreenPoint(workbench.OptionPosition(hovered) + Vector3.up * 0.28f);
            var y = height - viewport.y;
            if (viewport.z > 0 && y > upperBand + 36 && y < start - 17)
            {
                var label = Say(step.Choices[hovered], step.SerbianChoices[hovered]);
                var boxWidth = Mathf.Min(textWidth, Mathf.Max(110, tagStyle.CalcSize(new GUIContent(label)).x + 20));
                var marker = new Rect(Mathf.Clamp(viewport.x - boxWidth / 2, inset, width - inset - boxWidth),
                    y - 32, boxWidth, 32);
                if (!marker.Overlaps(taskPanel))
                {
                    Paint(marker, (choices & (1 << hovered)) != 0 ? Accent : TopTint);
                    GUI.Label(marker, label, tagStyle);
                }
            }
        }

        Paint(new Rect(0, start, width, lowerBand), Background);
        Paint(new Rect(0, start, width, 1), Divider);
        if (attempt.Answer.HasValue)
        {
            DrawFeedback(step, start, width, inset);
            return;
        }

        for (var i = 0; i < step.Choices.Length; i++)
        {
            var w = compact ? textWidth : (textWidth - 16) / 3;
            var x = compact ? inset : inset + i * (w + 8);
            var y = compact ? start + 11 + i * 49 : start + 10;
            var rect = new Rect(x, y, w, 43);
            if ((choices & (1 << i)) != 0) Paint(new Rect(rect.x - 1, rect.y - 1, rect.width + 2, rect.height + 2), Accent);
            if (DrawButton(rect, (i + 1) + ".  " + Say(step.Choices[i], step.SerbianChoices[i]), enabled: !inspecting))
                ToggleChoice(i);
        }

        if (attempt.StepIndex == 2 && DrawButton(new Rect(inset, height - 57, Mathf.Min(153, textWidth - 175), 39),
            inspecting ? Say("Back to bench", "Nazad do stola") : Say("Inspect lens", "Pregledaj socivo")))
        {
            inspecting = !inspecting;
            inspectionOpened = true;
            lensAngle = 0;
            if (inspecting) briefing = false;
        }
        else if (attempt.StepIndex != 2)
        {
            GUI.Label(new Rect(inset, height - 46, textWidth - 174, 28),
                Say("Selected: ", "Izabrano: ") + PpeAttempt.CountSelections(choices) + " / " + step.PickCount, smallStyle);
        }

        var canConfirm = !inspecting && PpeAttempt.CountSelections(choices) == step.PickCount
            && (attempt.StepIndex != 2 || inspectionOpened);
        if (DrawButton(new Rect(width - inset - 164, height - 57, 164, 39),
            Say("Confirm choice", "Potvrdi izbor"), primary: true, enabled: canConfirm) && attempt.Submit(choices))
        {
            hovered = -1;
            if (choices == step.CorrectMask) reviewedStations |= 1 << attempt.StepIndex;
            SyncRoomControl();
        }
    }

    private void DrawBriefing(float inset, float width, string heading, PpeStep step)
    {
        const float y = 76;
        if (!briefing)
        {
            taskPanel = new Rect(inset, y, 116, 34);
            if (DrawButton(taskPanel, Say("Task", "Zadatak"))) briefing = true;
            return;
        }
        const float padding = 14;
        var prompt = Say(step.Prompt, step.SerbianPrompt);
        var textWidth = width - padding * 2;
        var headingHeight = titleStyle.CalcHeight(new GUIContent(heading), textWidth);
        var promptHeight = bodyStyle.CalcHeight(new GUIContent(prompt), textWidth);
        taskPanel = new Rect(inset, y, width, 49 + headingHeight + promptHeight);
        Paint(taskPanel, Panel);
        GUI.Label(new Rect(inset + padding, y + 10, textWidth - 40, 22),
            Say("STATION ", "STANICA ") + (attempt.StepIndex + 1) + " / " + PpeAttempt.Steps.Length, smallStyle);
        if (DrawButton(new Rect(taskPanel.xMax - 41, y + 7, 33, 31), "-")) briefing = false;
        GUI.Label(new Rect(inset + padding, y + 31, textWidth, headingHeight), heading, titleStyle);
        GUI.Label(new Rect(inset + padding, y + 36 + headingHeight, textWidth, promptHeight), prompt, bodyStyle);
    }

    private void HandleScene(float top, float bottom, float height)
    {
        var pointer = Event.current;
        var position = pointer.mousePosition;
        var inScene = position.y > top && position.y < bottom && !taskPanel.Contains(position);
        if (pointer.type == EventType.Repaint)
        {
            hovered = inScene && !sceneDragging && !overview && !inspecting && !attempt.Answer.HasValue
                ? ChoiceAt(position, height) : -1;
        }
        if (pointer.type == EventType.MouseDown && pointer.button == 0 && inScene)
        {
            sceneDragging = true;
            sceneMoved = false;
            pointer.Use();
        }
        if (pointer.type == EventType.MouseDrag && sceneDragging)
        {
            sceneMoved = true;
            if (inspecting) lensAngle = Mathf.Clamp(lensAngle - pointer.delta.x * 0.63f, -98, 98);
            else
            {
                look.x = Mathf.Clamp(look.x + pointer.delta.x * 0.14f, -26, 26);
                look.y = Mathf.Clamp(look.y - pointer.delta.y * 0.12f, -15, 15);
            }
            pointer.Use();
        }
        if (pointer.rawType == EventType.MouseUp && sceneDragging)
        {
            sceneDragging = false;
            if (inScene && !sceneMoved && !overview && !inspecting && !attempt.Answer.HasValue)
            {
                var picked = ChoiceAt(position, height);
                if (picked >= 0) ToggleChoice(picked);
            }
            if (pointer.type == EventType.MouseUp) pointer.Use();
        }
    }

    private int ChoiceAt(Vector2 position, float height)
    {
        var ray = view.ScreenPointToRay(new Vector3(position.x, height - position.y, 0));
        return Physics.Raycast(ray, out var hit, 14f) ? workbench.ChoiceAt(hit.transform) : -1;
    }

    private void DrawFeedback(PpeStep step, float start, float width, float inset)
    {
        var correct = attempt.Answer == step.CorrectMask;
        Paint(new Rect(inset, start + 15, 4, 25), correct ? Accent : Caution);
        GUI.Label(new Rect(inset + 12, start + 14, width - inset * 2 - 12, 25),
            correct ? Say("Correct decision", "Tacna odluka") : Say("Review this decision", "Proveri ovu odluku"), smallStyle);
        GUI.Label(new Rect(inset, start + 43, width - inset * 2 - (width > 670 ? 181 : 0), lowerBand - 48),
            Say(step.Feedback, step.SerbianFeedback), bodyStyle);

        var finalStep = attempt.StepIndex == PpeAttempt.Steps.Length - 1;
        if (DrawButton(new Rect(width - inset - 164, start + lowerBand - 49, 164, 36),
            finalStep ? Say("View result", "Prikazi rezultat") : Say("Next station", "Sledeca stanica"), primary: true)
            && attempt.Advance())
        {
            choices = 0;
            inspecting = inspectionOpened = false;
            look = Vector2.zero;
            briefing = true;
            if (!attempt.Finished) workbench.Show(attempt.StepIndex);
        }
    }

    private void DrawProgress(float x, float y, float width)
    {
        var count = PpeAttempt.Steps.Length;
        var segment = (width - (count - 1) * 5) / count;
        for (var i = 0; i < count; i++)
            Paint(new Rect(x + i * (segment + 5), y, segment, 4),
                i < attempt.StepIndex ? ((reviewedStations & (1 << i)) != 0 ? Accent : Caution) : i == attempt.StepIndex ? Accent : Divider);
    }

    private void DrawResult(float width, float height, float inset)
    {
        Paint(new Rect(0, upperBand, width, height - upperBand), Background);
        var x = inset;
        var w = width - inset * 2;
        GUI.Label(new Rect(x, upperBand + 22, w, 33), attempt.Score + "%   /   "
            + (attempt.Passed ? Say("Passed", "Polozeno") : Say("Not yet passed", "Nije polozeno")), titleStyle);

        var scoreText = Say("Correct decisions: ", "Tacne odluke: ") + attempt.CorrectCount + " / "
            + PpeAttempt.Steps.Length + ". " + Say("Pass mark: ", "Prag za prolaz: ") + PpeAttempt.PassScore + "%.";
        GUI.Label(new Rect(x, upperBand + 67, w, 44), scoreText, bodyStyle);
        for (var i = 0; i < PpeAttempt.Steps.Length; i++)
        {
            var row = PpeAttempt.Steps[i];
            var y = upperBand + 105 + i * 36;
            Paint(new Rect(x, y, w, 1), Divider);
            Paint(new Rect(x, y + 12, 8, 8), (reviewedStations & (1 << i)) != 0 ? Accent : Caution);
            GUI.Label(new Rect(x + 18, y + 5, w - 18, 28), Say(row.Title, row.SerbianTitle), bodyStyle);
        }
        GUI.Label(new Rect(x, upperBand + 300, w, 65),
            Say("Practice result only. Follow your workplace assessment and required practical training.",
                "Ovo je rezultat vezbe. Prati procenu rizika i obaveznu prakticnu obuku na radnom mestu."), bodyStyle);
        if (DrawButton(new Rect(x, upperBand + 370, 164, 39), Say("Practice again", "Ponovi vezbu"), primary: true))
        {
            attempt = new PpeAttempt();
            reviewedStations = 0;
            SelectRoom(PpeRooms.OnLoad(Application.absoluteURL));
            SyncRoomControl();
            workbench.Show(attempt.StepIndex);
            UpdateCamera(1);
        }
    }

    private static void Paint(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private bool DrawButton(Rect rect, string label, bool primary = false, bool enabled = true)
    {
        bool hovered = rect.Contains(Event.current.mousePosition);
        Paint(rect, primary && enabled ? Accent : hovered && enabled ? ControlHover : ControlFill);
        if (!enabled)
        {
            GUI.Label(rect, label, optionStyle);
            return false;
        }

        return GUI.Button(rect, label, primary ? actionStyle : optionStyle);
    }

    private static GUIStyle ButtonStyle(bool primary)
    {
        var color = primary ? Background : Text;
        return new GUIStyle
        {
            fontSize = primary ? 15 : 14,
            fontStyle = primary ? FontStyle.Bold : FontStyle.Normal,
            wordWrap = true,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(8, 8, 3, 3),
            normal = { textColor = color },
            hover = { textColor = color },
            active = { textColor = color },
            focused = { textColor = color },
        };
    }

    private void MakeStyles()
    {
        if (titleStyle != null) return;
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = Text } };
        bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, normal = { textColor = Text } };
        smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = Muted } };
        optionStyle = ButtonStyle(false);
        actionStyle = ButtonStyle(true);
        hudStyle = new GUIStyle(smallStyle) { normal = { textColor = TopText } };
        tagStyle = ButtonStyle(true);
    }
}
