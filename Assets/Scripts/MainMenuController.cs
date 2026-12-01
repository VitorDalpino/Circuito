using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Scene transition")]
    [SerializeField] string gameScene = "MiniCircuito";
    [Header("Menu references")]
    [SerializeField] GameObject homePanel, instructionsPanel;
    [SerializeField] Button startButton, instructionsButton, backButton, exitButton;
    [Tooltip("Botão 2 JOGADORES (tela dividida no mesmo PC). Opcional.")]
    [SerializeField] Button twoPlayersButton;
    [SerializeField] TMP_Text statusText;
    bool loading;
    void Awake() { Time.timeScale = 1; }
    void Start() { Focus(startButton); }
    void OnEnable()
    {
        startButton.onClick.AddListener(StartGame);
        if (twoPlayersButton) twoPlayersButton.onClick.AddListener(StartTwoPlayers);
        instructionsButton.onClick.AddListener(ShowInstructions);
        backButton.onClick.AddListener(ShowHome);
        exitButton.onClick.AddListener(ExitGame);
    }
    void OnDisable()
    {
        startButton.onClick.RemoveListener(StartGame);
        if (twoPlayersButton) twoPlayersButton.onClick.RemoveListener(StartTwoPlayers);
        instructionsButton.onClick.RemoveListener(ShowInstructions);
        backButton.onClick.RemoveListener(ShowHome);
        exitButton.onClick.RemoveListener(ExitGame);
    }
    void Update()
    {
        var k = Keyboard.current;
        if (loading || k == null) return;
        if (homePanel.activeSelf)
        {
            // Enter confirma o botão selecionado (EventSystem); só inicia direto se nada estiver selecionado.
            bool focused = EventSystem.current && EventSystem.current.currentSelectedGameObject;
            if ((k.enterKey.wasPressedThisFrame && !focused) || k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) StartGame();
            else if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) StartTwoPlayers();
        }
        if (k.escapeKey.wasPressedThisFrame && instructionsPanel.activeSelf) ShowHome();
    }
    public void StartGame() => StartRace(1);
    public void StartTwoPlayers() => StartRace(2);
    void StartRace(int players)
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded(gameScene))
        { statusText.text = "Não foi possível abrir a pista. Verifique a lista de cenas."; return; }
        GameSession.Choose(players);
        loading = true; Time.timeScale = 1;
        startButton.interactable = instructionsButton.interactable = exitButton.interactable = false;
        if (twoPlayersButton) twoPlayersButton.interactable = false;
        statusText.text = players > 1 ? "Carregando a pista para 2 jogadores..." : "Carregando a pista...";
        SceneManager.LoadSceneAsync(gameScene, LoadSceneMode.Single);
    }
    public void ShowInstructions() { if (loading) return; homePanel.SetActive(false); instructionsPanel.SetActive(true); Focus(backButton); }
    public void ShowHome() { if (loading) return; instructionsPanel.SetActive(false); homePanel.SetActive(true); Focus(startButton); }
    // Deixa um botão selecionado para dar para navegar com as setas e confirmar com Enter.
    static void Focus(Button button) { if (button && EventSystem.current) EventSystem.current.SetSelectedGameObject(button.gameObject); }
    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
