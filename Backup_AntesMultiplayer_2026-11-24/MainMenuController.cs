using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Scene transition")]
    [SerializeField] string gameScene = "MiniCircuito";
    [Header("Menu references")]
    [SerializeField] GameObject homePanel, instructionsPanel;
    [SerializeField] Button startButton, instructionsButton, backButton, exitButton;
    [SerializeField] TMP_Text statusText;
    bool loading;
    void Awake() { Time.timeScale = 1; }
    void OnEnable()
    {
        startButton.onClick.AddListener(StartGame);
        instructionsButton.onClick.AddListener(ShowInstructions);
        backButton.onClick.AddListener(ShowHome);
        exitButton.onClick.AddListener(ExitGame);
    }
    void OnDisable()
    {
        startButton.onClick.RemoveListener(StartGame);
        instructionsButton.onClick.RemoveListener(ShowInstructions);
        backButton.onClick.RemoveListener(ShowHome);
        exitButton.onClick.RemoveListener(ExitGame);
    }
    void Update()
    {
        if (loading || Keyboard.current == null) return;
        if (Keyboard.current.enterKey.wasPressedThisFrame && homePanel.activeSelf) StartGame();
        if (Keyboard.current.escapeKey.wasPressedThisFrame && instructionsPanel.activeSelf) ShowHome();
    }
    public void StartGame()
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded(gameScene))
        { statusText.text = "Não foi possível abrir a pista. Verifique a lista de cenas."; return; }
        loading = true; Time.timeScale = 1;
        startButton.interactable = instructionsButton.interactable = exitButton.interactable = false;
        statusText.text = "Carregando a pista...";
        SceneManager.LoadSceneAsync(gameScene, LoadSceneMode.Single);
    }
    public void ShowInstructions() { if (loading) return; homePanel.SetActive(false); instructionsPanel.SetActive(true); }
    public void ShowHome() { if (loading) return; instructionsPanel.SetActive(false); homePanel.SetActive(true); }
    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
