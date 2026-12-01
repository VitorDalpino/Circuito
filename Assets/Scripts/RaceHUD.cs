using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RaceHUD : MonoBehaviour
{
    [Header("Race")]
    [SerializeField] RaceManager race;
    [Tooltip("0 = jogador 1, 1 = jogador 2. Na tela dividida cada jogador tem o seu HUD.")]
    [SerializeField, Min(0)] int playerIndex;
    [Header("HUD and countdown")]
    [SerializeField] GameObject hudPanel;
    [SerializeField] TMP_Text lapText, timerText, historyText, speedText, countdownText, invalidText;
    [Header("Result")]
    [SerializeField] GameObject resultPanel;
    [SerializeField] TMP_Text resultSummary, lapListText, recordsText;
    [SerializeField] Button restartButton, exitButton;
    [Header("Split screen (optional)")]
    [SerializeField] TMP_Text controlsHint;
    [SerializeField] RectTransform resultCard;
    float refreshIn;
    readonly StringBuilder builder = new StringBuilder();
    RaceManager.Racer Racer => race ? race.RacerAt(playerIndex) : null;
    string ResetKey => race && race.IsMultiplayer && playerIndex > 0 ? "Backspace" : "R";
    static string Place(int place) => place + "º LUGAR";
    void OnEnable()
    {
        if (!race) return;
        race.StateChanged += OnStateChanged;
        race.ActivityChanged += RefreshNow;
        race.LapCompleted += RefreshNow;
        restartButton.onClick.AddListener(race.RestartRace);
        exitButton.onClick.AddListener(race.ExitRace);
    }
    void OnDisable()
    {
        if (!race) return;
        race.StateChanged -= OnStateChanged;
        race.ActivityChanged -= RefreshNow;
        race.LapCompleted -= RefreshNow;
        restartButton.onClick.RemoveListener(race.RestartRace);
        exitButton.onClick.RemoveListener(race.ExitRace);
    }
    void Start()
    {
        // HUD de um jogador que não está na corrida (ex.: J2 no modo solo) fica desligado.
        if (race && Racer == null) { gameObject.SetActive(false); return; }
        FitToPlayerView();
        ShowPlayerControls();
        RefreshNow();
    }
    // Na tela dividida, o HUD é desenhado só na metade da tela do próprio jogador.
    void FitToPlayerView()
    {
        var canvas = GetComponent<Canvas>();
        var r = Racer;
        if (!canvas || r == null || !race.IsMultiplayer || !r.Car.followCamera) return;
        var cam = r.Car.followCamera.GetComponent<Camera>();
        if (!cam) return;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = Mathf.Max(cam.nearClipPlane + .05f, .5f);
    }
    // Mostra só as teclas do próprio jogador na linha de ajuda do HUD.
    void ShowPlayerControls()
    {
        if (!controlsHint || !race.IsMultiplayer) return;
        controlsHint.text = playerIndex == 0 ? "J1: WASD · Espaço: frear · R: recuperar · Esc: pausa"
            : "J2: setas · Ctrl direito: frear · Backspace: recuperar · Esc: pausa";
    }
    // O painel de resultado foi feito para tela cheia; na meia tela ele encolhe para caber.
    void FitResultCard()
    {
        if (!resultCard || !race.IsMultiplayer) return;
        Canvas.ForceUpdateCanvases();
        float available = ((RectTransform)transform).rect.height - 24;
        resultCard.localScale = Vector3.one * Mathf.Clamp(available / resultCard.rect.height, .3f, 1f);
    }
    void OnStateChanged(RaceManager.RaceState state)
    {
        if (state == RaceManager.RaceState.Finished) BuildResult();
        refreshIn = 0;
        RefreshUI();
    }
    void RefreshNow() { refreshIn = 0; RefreshUI(); }
    void Update()
    {
        if (!race) return;
        refreshIn -= Time.unscaledDeltaTime;
        if (refreshIn > 0) return;
        refreshIn = .1f;
        RefreshUI();
    }
    void RefreshUI()
    {
        var r = Racer;
        if (!race || r == null) return;
        bool multi = race.IsMultiplayer;
        bool visible = race.IsActive && !race.IsPaused && !race.IsCrashed;
        bool driving = visible && race.State != RaceManager.RaceState.Finished;
        bool waiting = multi && r.Finished && race.State != RaceManager.RaceState.Finished;
        hudPanel.SetActive(driving);
        resultPanel.SetActive(visible && race.State == RaceManager.RaceState.Finished);
        string big = waiting ? Place(r.FinishPlace) + "!" : r.Exploded ? "BOOM!" : race.CountdownLabel;
        countdownText.gameObject.SetActive(driving && big.Length > 0);
        countdownText.text = big;
        invalidText.gameObject.SetActive(driving && (waiting || r.Exploded || r.InvalidNotice || r.CheckpointPending));
        invalidText.text = waiting ? "Você terminou! Esperando o outro jogador..."
            : r.Exploded ? "Carro explodiu! Voltando em " + Mathf.CeilToInt(r.RespawnRemaining) + "s"
            : r.InvalidNotice ? "Volta incompleta · Falta o checkpoint " + (r.NextCheckpoint + 1)
            : "Checkpoint " + (r.NextCheckpoint + 1) + " pendente · Recupere o carro com " + ResetKey;
        if (!driving) return;
        lapText.text = (multi ? "J" + r.PlayerNumber + " · " + race.LivePlaceOf(r) + "º  " : "") + "VOLTA " + race.CurrentLapOf(r) + "/" + race.TotalLaps;
        double raceTime = r.Finished ? r.FinishTime : race.TotalTime;
        timerText.text = "CORRIDA  " + RaceManager.FormatTime(raceTime) + "\nVOLTA       " + RaceManager.FormatTime(r.CurrentLapTime);
        historyText.text = "Última: " + (r.LastLapTime > 0 ? RaceManager.FormatTime(r.LastLapTime) : "--:--.---")
            + "    Melhor: " + (race.SavedBestLap > 0 ? RaceManager.FormatTime(race.SavedBestLap) : "--:--.---");
        speedText.text = Mathf.RoundToInt(r.Car.SpeedKmh) + " <size=20>km/h</size>";
    }
    void BuildResult()
    {
        FitResultCard();
        var r = Racer;
        if (r == null) return;
        double finish = r.FinishTime > 0 ? r.FinishTime : race.TotalTime;
        if (race.IsMultiplayer)
        {
            var winner = race.Winner;
            bool won = r.FinishPlace == 1;
            resultSummary.text = (won ? "VITÓRIA!" : Place(r.FinishPlace))
                + "\n<size=25>Jogador " + r.PlayerNumber + (won ? " venceu a corrida" : " · Vencedor: Jogador " + (winner != null ? winner.PlayerNumber : 1)) + "</size>"
                + "\n<size=34>" + RaceManager.FormatTime(finish) + "</size>";
        }
        else resultSummary.text = "VITÓRIA!\n<size=25>" + race.TotalLaps + " voltas concluídas</size>\n<size=34>" + RaceManager.FormatTime(finish) + "</size>";
        builder.Clear();
        for (int i = 0; i < r.LapTimes.Count; i++)
            builder.Append("Volta ").Append(i + 1).Append("     ").Append(RaceManager.FormatTime(r.LapTimes[i])).Append('\n');
        lapListText.text = builder.ToString();
        lapListText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(190, r.LapTimes.Count * 32 + 12));
        recordsText.text = "MELHOR VOLTA\n" + RaceManager.FormatTime(r.BestLapTime)
            + "\n\nRECORDE DE VOLTA\n" + RaceManager.FormatTime(race.SavedBestLap)
            + (r.NewLapRecord ? "\n<color=#FF9B42>Novo recorde!</color>" : "")
            + "\n\nRECORDE DE CORRIDA (" + race.TotalLaps + ")\n" + RaceManager.FormatTime(race.SavedBestRace)
            + (race.NewRaceRecord && r.FinishPlace == 1 ? "\n<color=#FF9B42>Novo recorde!</color>" : "");
    }
}
