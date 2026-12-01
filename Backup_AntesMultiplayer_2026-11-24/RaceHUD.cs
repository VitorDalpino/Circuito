using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RaceHUD : MonoBehaviour
{
    [Header("Race")]
    [SerializeField] RaceManager race;
    [Header("HUD and countdown")]
    [SerializeField] GameObject hudPanel;
    [SerializeField] TMP_Text lapText, timerText, historyText, speedText, countdownText, invalidText;
    [Header("Result")]
    [SerializeField] GameObject resultPanel;
    [SerializeField] TMP_Text resultSummary, lapListText, recordsText;
    [SerializeField] Button restartButton, exitButton;
    float refreshIn;
    readonly StringBuilder builder = new StringBuilder();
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
        if (!race) return;
        bool visible = race.IsActive && !race.IsPaused && !race.IsCrashed;
        bool driving = visible && race.State != RaceManager.RaceState.Finished;
        hudPanel.SetActive(driving);
        resultPanel.SetActive(visible && race.State == RaceManager.RaceState.Finished);
        countdownText.gameObject.SetActive(driving && race.CountdownLabel.Length > 0);
        invalidText.gameObject.SetActive(driving && (race.InvalidNotice || race.CheckpointPending));
        invalidText.text = race.InvalidNotice ? "Volta incompleta · Falta o checkpoint " + (race.NextCheckpoint + 1)
            : "Checkpoint " + (race.NextCheckpoint + 1) + " pendente · Recupere o carro com R";
        if (!driving) return;
        lapText.text = "VOLTA " + race.CurrentLap + "/" + race.TotalLaps;
        timerText.text = "CORRIDA  " + RaceManager.FormatTime(race.TotalTime) + "\nVOLTA       " + RaceManager.FormatTime(race.CurrentLapTime);
        historyText.text = "Última: " + (race.LastLapTime > 0 ? RaceManager.FormatTime(race.LastLapTime) : "--:--.---")
            + "    Melhor: " + (race.SavedBestLap > 0 ? RaceManager.FormatTime(race.SavedBestLap) : "--:--.---");
        speedText.text = Mathf.RoundToInt(race.Car.SpeedKmh) + " <size=20>km/h</size>";
        countdownText.text = race.CountdownLabel;
    }
    void BuildResult()
    {
        resultSummary.text = "VITÓRIA!\n<size=25>" + race.TotalLaps + " voltas concluídas</size>\n<size=34>" + RaceManager.FormatTime(race.TotalTime) + "</size>";
        builder.Clear();
        for (int i = 0; i < race.LapTimes.Count; i++)
            builder.Append("Volta ").Append(i + 1).Append("     ").Append(RaceManager.FormatTime(race.LapTimes[i])).Append('\n');
        lapListText.text = builder.ToString();
        lapListText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(190, race.LapTimes.Count * 32 + 12));
        recordsText.text = "MELHOR VOLTA\n" + RaceManager.FormatTime(race.BestLapTime)
            + "\n\nRECORDE DE VOLTA\n" + RaceManager.FormatTime(race.SavedBestLap)
            + (race.NewLapRecord ? "\n<color=#FF9B42>Novo recorde!</color>" : "")
            + "\n\nRECORDE DE CORRIDA (" + race.TotalLaps + ")\n" + RaceManager.FormatTime(race.SavedBestRace)
            + (race.NewRaceRecord ? "\n<color=#FF9B42>Novo recorde!</color>" : "");
    }
}
