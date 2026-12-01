using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Creates editable scene objects, not a runtime-generated UI.
public static class RaceSceneSetup
{
    static TMP_FontAsset font;
    static readonly Color Navy = new Color(.045f, .07f, .11f, .96f);
    static readonly Color Orange = new Color(1f, .48f, .16f);
    [MenuItem("Tools/Mini Circuito/Configure Race System")]
    public static void Configure()
    {
        if (Application.isPlaying) { Debug.LogWarning("Stop Play mode first."); return; }
        // Com 2 jogadores há dois carros na cena: mantém o J1 que o RaceManager já usa.
        var existingManager = Object.FindFirstObjectByType<RaceManager>();
        var car = existingManager && existingManager.Car ? existingManager.Car : Object.FindFirstObjectByType<SimpleCarGame>();
        var menu = Object.FindFirstObjectByType<RaceMenu>();
        var track = Object.FindFirstObjectByType<InterlagosTrack>();
        if (!car || !menu || !track) throw new System.InvalidOperationException("Car, menu and track must exist in the scene.");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (!font) throw new System.InvalidOperationException("Import TMP Essential Resources before configuring the race.");
        var manager = Object.FindFirstObjectByType<RaceManager>();
        if (!manager) manager = new GameObject("Race Manager").AddComponent<RaceManager>();
        Undo.RecordObject(car, "Configure race"); Undo.RecordObject(menu, "Configure race");
        manager.Configure(car, menu, track); menu.raceManager = manager;
        EditorUtility.SetDirty(manager); EditorUtility.SetDirty(car); EditorUtility.SetDirty(menu);
        var old = GameObject.Find("Race Canvas");
        if (old) Object.DestroyImmediate(old);
        var root = new GameObject("Race Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
        var hud = root.AddComponent<RaceHUD>();
        var panel = Panel("HUD", root.transform, new Vector2(24, -24), new Vector2(500, 212), new Vector2(0, 1));
        var lap = Text("Lap", panel, new Vector2(20, -14), new Vector2(250, 42), 30, Orange); lap.text = "VOLTA 1/3";
        var speed = Text("Speed", panel, new Vector2(330, -14), new Vector2(150, 42), 32, Color.white); speed.alignment = TextAlignmentOptions.Right;
        var timer = Text("Timers", panel, new Vector2(20, -64), new Vector2(460, 66), 26, Color.white);
        var history = Text("Lap history", panel, new Vector2(20, -144), new Vector2(470, 30), 19, Color.white);
        var hint = Text("Controls", panel, new Vector2(20, -181), new Vector2(470, 26), 17, new Color(.65f, .74f, .85f));
        hint.text = "WASD / setas · Espaço: frear · R: recuperar · Esc: pausa";
        var countdown = Text("Countdown", root.transform, Vector2.zero, new Vector2(600, 170), 108, Orange);
        Center(countdown.rectTransform); countdown.alignment = TextAlignmentOptions.Center;
        var invalid = Text("Invalid lap", root.transform, new Vector2(0, -112), new Vector2(700, 66), 25, Orange);
        Center(invalid.rectTransform); invalid.alignment = TextAlignmentOptions.Center;
        invalid.text = "Volta inválida · Complete uma nova volta em ordem";
        var backdrop = Panel("Result", root.transform, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
        Stretch(backdrop); backdrop.GetComponent<Image>().color = new Color(0, 0, 0, .65f);
        var card = Panel("Result card", backdrop, Vector2.zero, new Vector2(900, 620), new Vector2(.5f, .5f)); Center(card);
        var summary = Text("Victory", card, new Vector2(25, -20), new Vector2(850, 145), 43, Orange); summary.alignment = TextAlignmentOptions.Center;
        var header = Text("Lap list heading", card, new Vector2(50, -182), new Vector2(365, 36), 22, Orange); header.text = "TEMPOS DE CADA VOLTA";
        var scrollGo = new GameObject("Lap times scroll", typeof(RectTransform), typeof(ScrollRect));
        scrollGo.transform.SetParent(card, false); var scrollRect = scrollGo.GetComponent<RectTransform>();
        Place(scrollRect, new Vector2(50, -226), new Vector2(370, 266), new Vector2(0, 1));
        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D)).GetComponent<RectTransform>();
        viewport.GetComponent<Image>().color = Color.clear;
        viewport.SetParent(scrollRect, false); Stretch(viewport);
        var lapList = Text("Lap times", viewport, new Vector2(0, -2), new Vector2(365, 266), 24, Color.white);
        var scroll = scrollGo.GetComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = lapList.rectTransform;
        scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 25;
        var records = Text("Records", card, new Vector2(465, -183), new Vector2(405, 327), 21, Color.white);
        var restart = Button("Restart", card, new Vector2(50, -535), "REINICIAR");
        var exit = Button("Exit", card, new Vector2(465, -535), "SAIR");
        var data = new SerializedObject(hud);
        Set(data, "race", manager); Set(data, "hudPanel", panel.gameObject); Set(data, "lapText", lap); Set(data, "timerText", timer);
        Set(data, "historyText", history); Set(data, "speedText", speed); Set(data, "countdownText", countdown); Set(data, "invalidText", invalid);
        Set(data, "resultPanel", backdrop.gameObject); Set(data, "resultSummary", summary); Set(data, "lapListText", lapList); Set(data, "recordsText", records);
        Set(data, "restartButton", restart); Set(data, "exitButton", exit); data.ApplyModifiedPropertiesWithoutUndo();
        panel.gameObject.SetActive(false); countdown.gameObject.SetActive(false); invalid.gameObject.SetActive(false); backdrop.gameObject.SetActive(false);
        var eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (!eventSystem) eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<EventSystem>();
        if (!eventSystem.GetComponent<InputSystemUIInputModule>()) eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        var oldInput = eventSystem.GetComponent<StandaloneInputModule>(); if (oldInput) Object.DestroyImmediate(oldInput);
        var scene = manager.gameObject.scene;
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        int existing = scenes.FindIndex(s => s.path == scene.path);
        if (existing < 0) scenes.Add(new EditorBuildSettingsScene(scene.path, true)); else scenes[existing].enabled = true;
        EditorBuildSettings.scenes = scenes.ToArray();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("Race configured: 3 laps, countdown, ordered triggers, TMP Canvas and result screen.");
    }
    static void Set(SerializedObject obj, string name, Object value) { obj.FindProperty(name).objectReferenceValue = value; }
    static RectTransform Panel(string name, Transform parent, Vector2 position, Vector2 size, Vector2 anchor)
    {
        var rect = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); Place(rect, position, size, anchor); rect.GetComponent<Image>().color = Navy; return rect;
    }
    static TMP_Text Text(string name, Transform parent, Vector2 position, Vector2 size, float fontSize, Color color)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false); Place(text.rectTransform, position, size, new Vector2(0, 1));
        text.font = font; text.fontSize = fontSize; text.color = color; text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap; text.overflowMode = TextOverflowModes.Overflow; return text;
    }
    static Button Button(string name, Transform parent, Vector2 position, string label)
    {
        var rect = Panel(name, parent, position, new Vector2(385, 54), new Vector2(0, 1));
        var image = rect.GetComponent<Image>(); image.color = Orange;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var colors = button.colors; colors.highlightedColor = new Color(1, .85f, .7f); button.colors = colors;
        var text = Text("Label", rect, Vector2.zero, Vector2.zero, 23, Navy); text.text = label; Stretch(text.rectTransform); text.alignment = TextAlignmentOptions.Center;
        return button;
    }
    static void Place(RectTransform rect, Vector2 position, Vector2 size, Vector2 anchor)
    { rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(0, 1); rect.anchoredPosition = position; rect.sizeDelta = size; }
    static void Center(RectTransform rect)
    { rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); }
    static void Stretch(RectTransform rect)
    { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
}
