using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class RaceMenu : MonoBehaviour
{
    public enum ScreenState { MainMenu, Racing, Paused, Crashed, Finished }
    public SimpleCarGame car;
    public RaceManager raceManager;
    bool Multiplayer => raceManager && raceManager.IsMultiplayer;
    [Header("Scene flow")]
    [SerializeField] bool startRaceOnSceneLoad;
    [SerializeField] string initialScene = "MenuInicial";
    [SerializeField] float crashMessageDelay = 0.8f;
    public ScreenState State { get; private set; } = ScreenState.MainMenu;
    bool instructions;
    float originalTimeScale, crashTime;
    GUIStyle title, subtitle, text, button, small, section;
    Texture2D panelTexture, buttonTexture, hoverTexture;
    // Quando o RaceUI está na cena, ele desenha as telas e o RaceMenu só cuida da lógica.
    public bool UseExternalUI { get; set; }
    public bool InstructionsOpen { get => instructions; set => instructions = value; }
    public bool CrashMessageReady => State == ScreenState.Crashed && Time.unscaledTime - crashTime >= crashMessageDelay;
    // Recarrega a pista e começa uma corrida nova com o mesmo número de jogadores.
    public void RestartRace() { if (raceManager) raceManager.RestartRace(); else RetryRace(); }

    void Awake() { originalTimeScale = Time.timeScale; }
    void Start()
    {
        bool restarting = RaceManager.ConsumeRestart();
        if (startRaceOnSceneLoad || restarting) BeginRace(); else ReturnToMenu();
    }
    void OnDestroy()
    {
        Time.timeScale = originalTimeScale;
        if (panelTexture) Destroy(panelTexture);
        if (buttonTexture) Destroy(buttonTexture);
        if (hoverTexture) Destroy(hoverTexture);
    }
    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (instructions) instructions = false;
            else if (State == ScreenState.Racing) PauseRace();
            else if (State == ScreenState.Paused) ResumeRace();
        }
        if (!UseExternalUI && keyboard.enterKey.wasPressedThisFrame && !instructions)
        {
            if (State == ScreenState.MainMenu) BeginRace();
            else if (State == ScreenState.Paused) ResumeRace();
            else if (State == ScreenState.Crashed) RetryRace();
        }
        if (State == ScreenState.Crashed && keyboard.rKey.wasPressedThisFrame) RetryRace();
    }
    public void BeginRace()
    {
        if (!car) return;
        if (raceManager)
        { State = ScreenState.Racing; instructions = false; raceManager.BeginRace(); return; }
        car.ResetRaceSession(); car.ControlsEnabled = true;
        State = ScreenState.Racing; instructions = false; Time.timeScale = 1;
    }
    public void PauseRace()
    {
        if (State != ScreenState.Racing) return;
        State = ScreenState.Paused; if (!raceManager) car.ControlsEnabled = false; Time.timeScale = 0;
        if (raceManager) raceManager.SetPaused(true);
    }
    public void ResumeRace()
    {
        if (State != ScreenState.Paused) return;
        State = ScreenState.Racing; if (!raceManager) car.ControlsEnabled = true; instructions = false; Time.timeScale = 1;
        if (raceManager) raceManager.SetPaused(false);
    }
    public void ShowCrash()
    {
        State = ScreenState.Crashed; instructions = false; crashTime = Time.unscaledTime;
        car.ControlsEnabled = false; Time.timeScale = 1; // Let explosion particles and debris finish.
        if (raceManager) raceManager.AbortForCrash();
    }
    public void RetryRace()
    {
        if (!car) return;
        if (raceManager) { BeginRace(); return; }
        car.ResetCar(); car.ControlsEnabled = true;
        State = ScreenState.Racing; instructions = false; Time.timeScale = 1;
    }
    public void ReturnToMenu()
    {
        State = ScreenState.MainMenu; instructions = false;
        if (car) car.ControlsEnabled = false;
        if (raceManager) raceManager.ReturnToMenu();
        Time.timeScale = 0;
    }
    public void ShowFinished() { State = ScreenState.Finished; instructions = false; Time.timeScale = 1; }
    public void OpenInitialScene()
    {
        if (Application.CanStreamedLevelBeLoaded(initialScene))
        { if (raceManager) raceManager.ReturnToMenu(); Time.timeScale = 1; SceneManager.LoadScene(initialScene); }
        else ReturnToMenu();
    }
    Texture2D Solid(Color color)
    {
        var texture = new Texture2D(1, 1); texture.SetPixel(0, 0, color); texture.Apply(); return texture;
    }
    void CreateStyles()
    {
        panelTexture = Solid(new Color(0.045f, 0.07f, 0.11f, 0.97f));
        buttonTexture = Solid(new Color(1f, 0.38f, 0.1f));
        hoverTexture = Solid(new Color(1f, 0.58f, 0.24f));
        title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        title.normal.textColor = Color.white;
        subtitle = new GUIStyle(title) { fontSize = 15, fontStyle = FontStyle.Normal };
        subtitle.normal.textColor = new Color(1f, 0.53f, 0.22f);
        text = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
        text.normal.textColor = new Color(0.88f, 0.92f, 0.98f);
        small = new GUIStyle(text) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
        small.normal.textColor = new Color(0.64f, 0.72f, 0.82f);
        section = new GUIStyle(text) { fontSize = 18, fontStyle = FontStyle.Bold };
        section.normal.textColor = new Color(1f, 0.58f, 0.24f);
        button = new GUIStyle(GUI.skin.button) { fontSize = 19, fontStyle = FontStyle.Bold, border = new RectOffset(0, 0, 0, 0) };
        button.normal.background = buttonTexture; button.normal.textColor = new Color(.04f, .05f, .07f);
        button.hover.background = hoverTexture; button.hover.textColor = button.normal.textColor;
        button.active.background = hoverTexture; button.active.textColor = button.normal.textColor;
        button.focused.background = hoverTexture; button.focused.textColor = button.normal.textColor;
    }
    void OnGUI()
    {
        if (UseExternalUI) return;
        if (State == ScreenState.Racing || State == ScreenState.Finished || (State == ScreenState.Crashed && Time.unscaledTime - crashTime < crashMessageDelay)) return;
        if (title == null || !panelTexture || !buttonTexture || !hoverTexture) CreateStyles();
        GUI.depth = -20;
        var previousColor = GUI.color; var previousMatrix = GUI.matrix;
        GUI.color = new Color(0, 0, 0, 0.42f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 960 * scale) / 2, (Screen.height - 540 * scale) / 2, 0), Quaternion.identity, Vector3.one * scale);
        GUI.DrawTexture(new Rect(185, 32, 590, 476), panelTexture);
        GUI.DrawTexture(new Rect(185, 32, 590, 5), buttonTexture);
        if (instructions)
        {
            GUI.Label(new Rect(215, 55, 530, 45), "COMO JOGAR", title);
            GUI.Label(new Rect(225, 117, 510, 30), "CONTROLES", section);
            GUI.Label(new Rect(225, 151, 510, 165),
                Multiplayer
                ? "J1 (tela de cima): WASD dirigir, Espaço frear, R checkpoint\nJ2 (tela de baixo): setas dirigir, Ctrl direito frear, Backspace checkpoint\nEsc  Pausar / continuar"
                : "W / ↑  Acelerar\nS / ↓  Frear e depois dar ré\nA / D ou ← / →  Virar\nEspaço  Frear     R  Último checkpoint\nEsc  Pausar / continuar", text);
            GUI.Label(new Rect(225, 315, 510, 75),
                "Complete todas as voltas passando pelos checkpoints em ordem. Espere o GO! e desvie dos barris: eles explodem!", text);
            if (GUI.Button(new Rect(225, 425, 510, 48), "VOLTAR", button)) instructions = false;
        }
        else if (State == ScreenState.Crashed)
        {
            GUI.Label(new Rect(215, 65, 530, 50), "CARRO EXPLODIU!", title);
            GUI.Label(new Rect(215, 119, 530, 30), "CUIDADO COM OS BARRIS", subtitle);
            GUI.Label(new Rect(225, 195, 510, 90), "A batida encerrou sua corrida.\nTentar novamente restaura o carro e os barris e inicia uma nova corrida.", text);
            if (GUI.Button(new Rect(225, 330, 510, 52), "TENTAR NOVAMENTE", button)) RetryRace();
            if (GUI.Button(new Rect(225, 397, 510, 48), "MENU INICIAL", button)) OpenInitialScene();
            GUI.Label(new Rect(225, 466, 510, 25), "R ou Enter também reinicia", small);
        }
        else
        {
            bool paused = State == ScreenState.Paused;
            GUI.Label(new Rect(215, 65, 530, 50), paused ? "JOGO PAUSADO" : "MINI CIRCUITO", title);
            GUI.Label(new Rect(215, 120, 530, 30), "INTERLAGOS · CORRIDA 3D", subtitle);
            GUI.Label(new Rect(225, 192, 510, 70), raceManager ? "Complete " + raceManager.TotalLaps + " voltas para vencer!\nEspere o GO! e busque um novo recorde." : "Domine as curvas, complete voltas e tente\nmelhorar seu tempo no circuito.", text);
            GUI.Label(new Rect(225, 275, 510, 50), Multiplayer ? "J1 (em cima): WASD · J2 (embaixo): setas. Desvie dos barris!" : "WASD / setas para dirigir. Desvie dos barris!", text);
            if (GUI.Button(new Rect(225, 340, 510, 52), paused ? "CONTINUAR" : "JOGAR", button))
            { if (paused) ResumeRace(); else BeginRace(); }
            if (GUI.Button(new Rect(225, 407, 510, 48), "COMO JOGAR", button)) instructions = true;
            GUI.Label(new Rect(225, 470, 510, 25), paused ? "Esc ou Enter para continuar" : "Enter para jogar", small);
        }
        GUI.matrix = previousMatrix; GUI.color = previousColor;
    }
}
