// =============================================================
// HARDWARE TUTOR -- builds the whole scene by code, so you don't have to.
//
// Put this ONE script on an empty GameObject in the VR template's sample
// scene and press Play. It creates:
//   * the table, an anti-static mat and the bench spawn point
//   * a floating panel (title, step, why, feedback, buttons, sensor slider,
//     project menu) that the Quest controllers can point at and click
//   * the TutorController, with every slot already filled in
//   * an "Ask the AI" panel on the left with a floating keyboard (AiTutor)
// =============================================================

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Unity.XR.CoreUtils;

public class AutoScene : MonoBehaviour
{
    [Header("Where things go, measured from where the player starts (x = right, z = forward)")]
    public Vector3 tableCenter = new Vector3(0f, 0.78f, 0.65f);
    public Vector3 panelPosition = new Vector3(0.95f, 1.25f, 0.8f);
    public Vector3 aiPanelPosition = new Vector3(-0.95f, 1.25f, 0.8f);

    [Header("AI (optional): address printed by tools/ai_server.py")]
    public string aiServerUrl = "http://localhost:8000";

    static readonly Color PanelBg = new Color(0.08f, 0.10f, 0.13f, 0.96f);
    static readonly Color CardBg = new Color(0.13f, 0.16f, 0.20f, 1f);
    static readonly Color Teal = new Color(0.25f, 0.82f, 0.79f);
    static readonly Color Muted = new Color(0.62f, 0.66f, 0.71f);

    // everything is placed relative to where the player starts (the XR Origin),
    // so the table is always in front of you, whatever the scene's layout
    Vector3 startPos;
    Quaternion startYaw = Quaternion.identity;
    Vector3 At(Vector3 local) => startPos + startYaw * local;

    [Header("Hide the VR template's demo objects (tutorial panels, sample shapes)")]
    public string[] hideTemplateObjects = { "Interactable", "UI" };

    void Awake()
    {
        // switch off the template's demo content so only the tutor is in the room.
        // Matches top-level objects whose name STARTS with an entry, e.g. "Interactables Setup".
        var hidden = new System.Collections.Generic.List<string>();
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var prefix in hideTemplateObjects)
                if (root.name.StartsWith(prefix) && root.activeSelf)
                {
                    root.SetActive(false);
                    hidden.Add(root.name);
                }
        Debug.Log("Hardware Tutor ready. Hid template objects: " + (hidden.Count > 0 ? string.Join(", ", hidden) : "none found"));

        var origin = FindFirstObjectByType<XROrigin>();
        if (origin)
        {
            startPos = origin.transform.position;                      // the rig's feet, on the floor
            startYaw = Quaternion.Euler(0, origin.transform.eulerAngles.y, 0);
        }

        // ---------- table, mat and bench ----------
        var table = Box("Table", At(tableCenter), new Vector3(1.4f, 0.05f, 0.7f), new Color(0.15f, 0.17f, 0.2f));
        Box("Anti-static mat", At(tableCenter + new Vector3(0, 0.027f, 0)), new Vector3(1.32f, 0.004f, 0.62f), new Color(0.10f, 0.17f, 0.18f));
        Box("Front edge light", At(tableCenter + new Vector3(0, 0.027f, -0.348f)), new Vector3(1.4f, 0.006f, 0.006f), Teal);

        var bench = new GameObject("Bench").transform;
        bench.position = At(tableCenter + new Vector3(0, 0.03f, -0.1f));   // parts start at the back and come forward
        bench.rotation = startYaw;                                         // forward points away from the player

        // wires get a build-safe material too
        var wireMat = PartFactory.Mat(Color.white);

        // ---------- UI needs an EventSystem that understands XR controllers ----------
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<XRUIInputModule>();
        }

        // ---------- the floating step panel (right of the table) ----------
        var panel = MakePanel("Tutor Panel", At(panelPosition), new Vector2(760, 1040));

        // project menu: a 2-column grid of buttons
        var menu = Ui("Project menu", panel);
        var grid = menu.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(336, 64);
        grid.spacing = new Vector2(16, 12);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        var template = MakeButton(menu, "Project", CardBg, Color.white, 26);
        template.gameObject.SetActive(false);                          // TutorController clones it per project

        var title = Text(panel, "", 38, Color.white, true);
        var step = Text(panel, "", 32, Color.white, true);
        var why = Text(panel, "", 26, Muted, false);
        var feedback = Text(panel, "", 28, Teal, false);

        // buttons: Done / Build again, and Auto-build for recording
        var row = Ui("Buttons", panel);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 16; h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = true;
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 72;
        var next = MakeButton(row, "Done", Teal, new Color(0.03f, 0.07f, 0.08f), 30);
        var auto = MakeButton(row, "Auto-build", CardBg, Color.white, 28);

        // sensor slider (shown only for projects with a sensor, once built)
        var sensorRow = Ui("Sensor", panel);
        var sv = sensorRow.gameObject.AddComponent<VerticalLayoutGroup>();
        sv.spacing = 8; sv.childControlWidth = sv.childControlHeight = true; sv.childForceExpandHeight = false;
        var sensorLabel = Text(sensorRow, "Sensor", 24, Muted, false);
        var slider = MakeSlider(sensorRow);

        // ---------- the tutor itself, every slot filled ----------
        var tutor = gameObject.AddComponent<TutorController>();
        tutor.bench = bench;
        tutor.wireMaterial = wireMat;
        tutor.titleText = title; tutor.stepText = step; tutor.whyText = why; tutor.feedbackText = feedback;
        tutor.nextButton = next; tutor.nextLabel = next.GetComponentInChildren<TMP_Text>();
        tutor.autoButton = auto;
        tutor.projectButtonParent = menu; tutor.projectButtonPrefab = template;
        tutor.sensorRow = sensorRow.gameObject; tutor.sensorSlider = slider; tutor.sensorLabel = sensorLabel;
        tutor.speaker = gameObject.AddComponent<AudioSource>();

        BuildAiPanel(tutor);
    }

    // ---------- "Ask the AI" panel with a floating keyboard (left of the table) ----------
    void BuildAiPanel(TutorController tutor)
    {
        var panel = MakePanel("AI Panel", At(aiPanelPosition), new Vector2(760, 1020));
        var ai = gameObject.AddComponent<AiTutor>();
        ai.tutor = tutor;
        ai.client = gameObject.AddComponent<PlanClient>();
        ai.client.serverUrl = aiServerUrl;

        Text(panel, "Ask the AI tutor", 38, Color.white, true);
        Text(panel, "Describe any project. The AI plans it with parts from the library, and every wire is safety-checked.", 24, Muted, false);

        // the typed idea, in a dark box
        var box = Ui("Idea box", panel);
        box.gameObject.AddComponent<Image>().color = CardBg;
        var boxLayout = box.gameObject.AddComponent<HorizontalLayoutGroup>();
        boxLayout.padding = new RectOffset(20, 20, 16, 16);
        boxLayout.childControlWidth = boxLayout.childControlHeight = true;
        box.gameObject.AddComponent<LayoutElement>().minHeight = 84;
        ai.inputText = Text(box, "", 30, Color.white, false);

        // keyboard: 3 letter rows + a row for space / delete / clear
        var keys = Ui("Keyboard", panel);
        var kv = keys.gameObject.AddComponent<VerticalLayoutGroup>();
        kv.spacing = 6; kv.childControlWidth = kv.childControlHeight = true; kv.childForceExpandHeight = false;
        foreach (var letters in new[] { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" })
        {
            var row = KeyRow(keys);
            foreach (char ch in letters)
            {
                string key = char.ToLower(ch).ToString();
                Key(row, ch.ToString(), 62).onClick.AddListener(() => ai.Type(key));
            }
        }
        var last = KeyRow(keys);
        Key(last, "space", 300).onClick.AddListener(() => ai.Type(" "));
        Key(last, "delete", 140).onClick.AddListener(ai.Backspace);
        Key(last, "clear", 140).onClick.AddListener(ai.Clear);

        // quick ideas: typing in VR is slow, so offer a few one-tap ideas
        var quick = Ui("Quick ideas", panel);
        var qg = quick.gameObject.AddComponent<GridLayoutGroup>();
        qg.cellSize = new Vector2(336, 56); qg.spacing = new Vector2(16, 10);
        qg.constraint = GridLayoutGroup.Constraint.FixedColumnCount; qg.constraintCount = 2;
        foreach (var idea in new[] { "a door alarm", "a night light", "a reaction time game", "a tiny weather station" })
        {
            string s = idea;
            MakeButton(quick, idea, CardBg, Teal, 24).onClick.AddListener(() => ai.SetIdea(s));
        }

        var planRow = Ui("Plan row", panel);
        var pr = planRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        pr.childControlWidth = pr.childControlHeight = true; pr.childForceExpandWidth = true;
        planRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 72;
        MakeButton(planRow, "Plan it", Teal, new Color(0.03f, 0.07f, 0.08f), 30).onClick.AddListener(ai.Submit);

        ai.statusText = Text(panel, "", 26, Muted, false);
    }

    RectTransform KeyRow(Transform parent)
    {
        var row = Ui("Row", parent);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 6; h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = false;
        return row;
    }

    static Button Key(Transform row, string label, float width)
    {
        var b = MakeButton(row, label, CardBg, Color.white, 26);
        var le = b.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = width; le.preferredHeight = 58;
        return b;
    }

    // a world-space panel facing the player, with a dark background and a vertical layout
    RectTransform MakePanel(string name, Vector3 position, Vector2 size)
    {
        var canvasGo = new GameObject(name, typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        canvasGo.AddComponent<TrackedDeviceGraphicRaycaster>();        // lets controller rays click it
        var crt = (RectTransform)canvasGo.transform;
        crt.sizeDelta = size;
        crt.localScale = Vector3.one * 0.001f;                         // 760 px -> 0.76 m wide
        crt.position = position;
        // turn the panel's back to the player's start point, which makes its front face the player
        var toPanel = position - new Vector3(startPos.x, position.y, startPos.z);
        crt.rotation = Quaternion.LookRotation(toPanel);

        var panel = Ui("Panel", crt);
        panel.anchorMin = Vector2.zero; panel.anchorMax = Vector2.one; panel.offsetMin = panel.offsetMax = Vector2.zero;
        panel.gameObject.AddComponent<Image>().color = PanelBg;
        var col = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        col.padding = new RectOffset(36, 36, 32, 32);
        col.spacing = 18;
        col.childControlWidth = col.childControlHeight = true;
        col.childForceExpandWidth = true; col.childForceExpandHeight = false;
        return panel;
    }

    // ---------- small builders ----------
    GameObject Box(string name, Vector3 pos, Vector3 size, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetPositionAndRotation(pos, startYaw);
        go.transform.localScale = size;
        PartFactory.Paint(go, color);                       // build-safe material (no pink on Quest)
        return go;
    }

    static RectTransform Ui(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static TextMeshProUGUI Text(Transform parent, string text, float size, Color color, bool bold)
    {
        var t = Ui("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.enableWordWrapping = true;
        return t;
    }

    static Button MakeButton(Transform parent, string label, Color bg, Color fg, float size)
    {
        var go = TMP_DefaultControls.CreateButton(new TMP_DefaultControls.Resources());
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = bg;
        var t = go.GetComponentInChildren<TMP_Text>();
        t.text = label; t.color = fg; t.fontSize = size; t.fontStyle = FontStyles.Bold;
        return go.GetComponent<Button>();
    }

    static Slider MakeSlider(Transform parent)
    {
        var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
        go.transform.SetParent(parent, false);
        go.AddComponent<LayoutElement>().preferredHeight = 44;
        go.transform.Find("Background").GetComponent<Image>().color = CardBg;
        go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = Teal;
        go.transform.Find("Handle Slide Area/Handle").GetComponent<Image>().color = Color.white;
        return go.GetComponent<Slider>();
    }
}
