using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class MainMenuSceneSetup
{
    const string GamePath = "Assets/Scenes/MiniCircuito.unity";
    const string MenuPath = "Assets/Scenes/MenuInicial.unity";
    static TMP_FontAsset font;
    static readonly Color Navy = new Color(.04f, .065f, .10f);
    static readonly Color Orange = new Color(1f, .48f, .16f);
    [MenuItem("Tools/Mini Circuito/Create Initial Menu Scene")]
    public static void Create()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play first.");
        var current = EditorSceneManager.GetActiveScene();
        if (current.isDirty) EditorSceneManager.SaveScene(current);
        var game = current.path == GamePath ? current : EditorSceneManager.OpenScene(GamePath);
        var raceMenu = Object.FindAnyObjectByType<RaceMenu>();
        var config = new SerializedObject(raceMenu);
        config.FindProperty("startRaceOnSceneLoad").boolValue = true;
        config.FindProperty("initialScene").stringValue = "MenuInicial";
        config.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(game); EditorSceneManager.SaveScene(game);
        var menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
        camera.tag = "MainCamera"; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Navy;
        camera.cullingMask = 0;
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (!font) throw new System.InvalidOperationException("TMP essential font missing.");
        var root = new GameObject("Menu Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
        var frame = Panel("Frame", root.transform, Vector2.zero, new Vector2(1160, 640), new Color(.06f, .095f, .145f));
        frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * .5f;
        Panel("Accent", frame, new Vector2(0, 0), new Vector2(1160, 5), Orange);
        var title = Text("Title", frame, new Vector2(44, -36), new Vector2(1070, 70), 54, "MINI CIRCUITO", Color.white);
        Text("Subtitle", frame, new Vector2(47, -114), new Vector2(1000, 40), 22, "INTERLAGOS · CORRIDA 3D", Orange);
        var home = Panel("Home", frame, new Vector2(0, -180), new Vector2(1160, 435), Color.clear);
        Text("Welcome", home, new Vector2(48, -5), new Vector2(420, 110), 28, "Domine as curvas.\nSupere os obstáculos.\nCruze a chegada!", Color.white);
        var start = Button("Start", home, new Vector2(48, -146), "JOGAR / START");
        var instructions = Button("Instructions", home, new Vector2(48, -219), "COMO JOGAR");
        var exit = Button("Exit", home, new Vector2(48, -292), "SAIR");
        Text("Objective", home, new Vector2(550, -5), new Vector2(550, 91), 24,
            "<color=#FF9B42>OBJETIVO</color>\nComplete as voltas indicadas no HUD\ne vença a corrida no menor tempo.", Color.white);
        Text("Rules", home, new Vector2(550, -123), new Vector2(550, 118), 24,
            "<color=#FF9B42>REGRAS</color>\nEspere o GO! para acelerar.\nPasse pelos checkpoints em ordem.\nCruzar a chegada de ré não conta volta.", Color.white);
        Text("Challenges", home, new Vector2(550, -273), new Vector2(550, 91), 24,
            "<color=#FF9B42>DESAFIOS</color>\nControle a velocidade nas curvas\ne evite barreiras e barris explosivos.", Color.white);
        var how = Panel("How to play", frame, new Vector2(0, -180), new Vector2(1160, 435), Color.clear);
        Text("Controls", how, new Vector2(48, -5), new Vector2(490, 280), 24,
            "<color=#FF9B42>CONTROLES</color>\n\nW / ↑ · Acelerar\nS / ↓ · Frear e depois dar ré\nA / D ou ← / → · Virar\nEspaço · Frear\nR · Recuperar no último checkpoint\nEsc · Pausar / continuar", Color.white);
        Text("Race instructions", how, new Vector2(550, -5), new Vector2(550, 310), 24,
            "<color=#FF9B42>COMO VENCER</color>\n\nA largada tem contagem 3, 2, 1, GO!\nComplete todos os checkpoints de cada volta.\nAo terminar a última volta, veja seus tempos\ne tente bater os recordes.\n\nBateu em um barril? O carro explode!\nTentar novamente inicia uma nova corrida.", Color.white);
        var back = Button("Back", how, new Vector2(48, -330), "VOLTAR");
        how.gameObject.SetActive(false);
        var status = Text("Status", frame, new Vector2(48, -596), new Vector2(1060, 32), 18, "Enter para jogar · Como jogar para consultar os controles", new Color(.66f, .75f, .86f));
        var controller = new GameObject("Main Menu").AddComponent<MainMenuController>();
        var data = new SerializedObject(controller);
        Set(data, "homePanel", home.gameObject); Set(data, "instructionsPanel", how.gameObject);
        Set(data, "startButton", start); Set(data, "instructionsButton", instructions); Set(data, "backButton", back); Set(data, "exitButton", exit); Set(data, "statusText", status);
        data.ApplyModifiedPropertiesWithoutUndo();
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EditorSceneManager.SaveScene(menuScene, MenuPath);
        var build = new System.Collections.Generic.List<EditorBuildSettingsScene> {
            new EditorBuildSettingsScene(MenuPath, true), new EditorBuildSettingsScene(GamePath, true) };
        foreach (var scene in EditorBuildSettings.scenes)
            if (scene.path != MenuPath && scene.path != GamePath) build.Add(new EditorBuildSettingsScene(scene.path, false));
        EditorBuildSettings.scenes = build.ToArray(); AssetDatabase.SaveAssets();
    }
    static void Set(SerializedObject obj, string name, Object value) { obj.FindProperty(name).objectReferenceValue = value; }
    static RectTransform Panel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var rect = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); Place(rect, position, size); rect.GetComponent<Image>().color = color;
        rect.GetComponent<Image>().raycastTarget = false; return rect;
    }
    static TMP_Text Text(string name, Transform parent, Vector2 position, Vector2 size, float fontSize, string content, Color color)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false); Place(text.rectTransform, position, size);
        text.font = font; text.fontSize = fontSize; text.color = color; text.text = content; text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap; return text;
    }
    static Button Button(string name, Transform parent, Vector2 position, string content)
    {
        var rect = Panel(name, parent, position, new Vector2(420, 58), Orange);
        var image = rect.GetComponent<Image>(); image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var label = Text("Label", rect, new Vector2(0, -5), new Vector2(420, 48), 24, content, Navy); label.alignment = TextAlignmentOptions.Center;
        return button;
    }
    static void Place(RectTransform rect, Vector2 position, Vector2 size)
    { rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1); rect.anchoredPosition = position; rect.sizeDelta = size; }
}
