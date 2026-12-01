using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class RaceManager : MonoBehaviour
{
    public enum RaceState { Countdown, Racing, Finished }
    public static RaceManager Instance { get; private set; }
    public static bool RestartPending { get; private set; }
    [Header("References")]
    [SerializeField] SimpleCarGame car;
    [SerializeField] RaceMenu menu;
    [SerializeField] InterlagosTrack track;
    [SerializeField] CheckpointTrigger[] checkpoints;
    [SerializeField] CheckpointTrigger finishLine;
    [Header("Race settings")]
    [SerializeField, Min(1)] int totalLaps = 3;
    [SerializeField, Min(0.1f)] float countdownSeconds = 3f;
    [SerializeField] string recordId = "Interlagos-v1";
    [Header("Checkpoint coverage")]
    [SerializeField, Min(0)] float checkpointRunoffAllowance = 5f;
    public event Action<RaceState> StateChanged;
    public event Action LapCompleted;
    public event Action ActivityChanged;
    public RaceState State { get; private set; } = RaceState.Countdown;
    public bool IsActive { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsCrashed { get; private set; }
    public int TotalLaps => totalLaps;
    public int CompletedLaps => lapTimes.Count;
    public int CurrentLap => Mathf.Min(CompletedLaps + 1, totalLaps);
    public int NextCheckpoint => nextCheckpoint;
    public double TotalTime { get; private set; }
    public double CurrentLapTime { get; private set; }
    public double LastLapTime { get; private set; }
    public double BestLapTime { get; private set; }
    public double SavedBestLap { get; private set; }
    public double SavedBestRace { get; private set; }
    public bool NewLapRecord { get; private set; }
    public bool NewRaceRecord { get; private set; }
    public bool LapInvalid { get; private set; }
    public bool InvalidNotice => LapInvalid || Time.time < invalidNoticeUntil;
    public bool CheckpointPending => pendingNoticeUntil > Time.time;
    public bool CanReceiveCheckpoints => IsActive && State == RaceState.Racing && !IsPaused && !IsCrashed
        && car && car.ControlsEnabled && body && !body.isKinematic && Time.time >= suppressTriggersUntil;
    public float CountdownRemaining { get; private set; }
    public string CountdownLabel => State == RaceState.Countdown ? Mathf.CeilToInt(CountdownRemaining).ToString() : goRemaining > 0 ? "GO!" : "";
    public IReadOnlyList<double> LapTimes => lapTimes;
    public SimpleCarGame Car => car;
    readonly List<double> lapTimes = new List<double>();
    Rigidbody body;
    int nextCheckpoint;
    float goRemaining, suppressTriggersUntil, invalidNoticeUntil, pendingNoticeUntil;
    Vector3 resetPosition;
    Quaternion resetRotation;
    string LapKey => "Race." + recordId + ".BestLap";
    string RaceKey => "Race." + recordId + "." + totalLaps + ".BestRace";

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        totalLaps = Mathf.Max(1, totalLaps);
        if (car) body = car.GetComponent<Rigidbody>();
        LoadRecords();
    }
    void OnDestroy() { if (Instance == this) Instance = null; }
    void OnValidate() { totalLaps = Mathf.Max(1, totalLaps); countdownSeconds = Mathf.Max(.1f, countdownSeconds); }
    void LoadRecords()
    {
        SavedBestLap = PlayerPrefs.GetFloat(LapKey, 0);
        SavedBestRace = PlayerPrefs.GetFloat(RaceKey, 0);
    }
    void Update()
    {
        if (!IsActive || IsPaused || IsCrashed) return;
        float dt = Time.deltaTime;
        if (State == RaceState.Countdown)
        {
            CountdownRemaining = Mathf.Max(0, CountdownRemaining - dt);
            if (CountdownRemaining <= 0) StartDriving();
        }
        else if (State == RaceState.Racing)
        {
            TotalTime += dt; CurrentLapTime += dt;
            goRemaining = Mathf.Max(0, goRemaining - dt);
        }
    }
    public void BeginRace()
    {
        if (!car || checkpoints == null || checkpoints.Length == 0 || !finishLine)
        { Debug.LogError("Assign the car, ordered checkpoints and finish line to RaceManager.", this); return; }
        car.ResetRaceSession(); car.ClearDriveInput(); car.ControlsEnabled = false;
        body = car.GetComponent<Rigidbody>(); body.linearVelocity = body.angularVelocity = Vector3.zero; body.isKinematic = true;
        resetPosition = body.position; resetRotation = body.rotation;
        lapTimes.Clear(); TotalTime = CurrentLapTime = LastLapTime = BestLapTime = 0;
        NewLapRecord = NewRaceRecord = LapInvalid = false;
        invalidNoticeUntil = pendingNoticeUntil = 0;
        nextCheckpoint = 0; goRemaining = 0; CountdownRemaining = countdownSeconds;
        IsActive = true; IsPaused = IsCrashed = false; Time.timeScale = 1;
        LoadRecords(); ResetTriggers(); SetState(RaceState.Countdown);
    }
    void StartDriving()
    {
        body.isKinematic = false; car.ControlsEnabled = true; goRemaining = 1f;
        SetState(RaceState.Racing);
    }
    void SetState(RaceState value) { State = value; StateChanged?.Invoke(value); }
    public void SetPaused(bool value)
    {
        if (!IsActive || State == RaceState.Finished || IsCrashed) return;
        IsPaused = value; car.ControlsEnabled = !value && State == RaceState.Racing;
        ActivityChanged?.Invoke();
    }
    public void AbortForCrash()
    {
        IsCrashed = true; car.ControlsEnabled = false;
        LapInvalid = false; invalidNoticeUntil = pendingNoticeUntil = 0;
        ResetTriggers(); ActivityChanged?.Invoke();
    }
    public void ReturnToMenu()
    {
        IsActive = false; IsPaused = IsCrashed = false;
        if (car) car.ControlsEnabled = false;
        ActivityChanged?.Invoke();
    }
    public void ReceiveCheckpoint(CheckpointTrigger gate)
    {
        if (!CanReceiveCheckpoints) return;
        if (gate == finishLine)
        {
            // The starting crossing is harmless. An incomplete circuit never counts.
            if (nextCheckpoint == 0 && !LapInvalid) return;
            if (nextCheckpoint != checkpoints.Length)
            {
                // A turn around the line must not erase accepted checkpoints or poison the lap.
                invalidNoticeUntil = Time.time + 3; ActivityChanged?.Invoke(); return;
            }
            CompleteLap(); return;
        }
        int index = gate.Index;
        if (index < 0 || index >= checkpoints.Length || checkpoints[index] != gate) return;
        if (index < nextCheckpoint) return; // Already accepted; cannot farm progress in reverse.
        if (index != nextCheckpoint)
        { pendingNoticeUntil = Time.time + 3; ActivityChanged?.Invoke(); return; }
        nextCheckpoint++;
        LapInvalid = false; invalidNoticeUntil = pendingNoticeUntil = 0;
        resetPosition = gate.transform.position + gate.transform.forward * 4f + Vector3.up * .65f;
        resetRotation = gate.transform.rotation;
        ActivityChanged?.Invoke();
    }
    void CompleteLap()
    {
        LastLapTime = CurrentLapTime; lapTimes.Add(LastLapTime);
        if (BestLapTime <= 0 || LastLapTime < BestLapTime) BestLapTime = LastLapTime;
        // Preserve a valid best lap even if a later lap ends in a barrel collision.
        if (SavedBestLap <= 0 || LastLapTime < SavedBestLap)
        {
            SavedBestLap = LastLapTime; NewLapRecord = true;
            PlayerPrefs.SetFloat(LapKey, (float)LastLapTime); PlayerPrefs.Save();
        }
        nextCheckpoint = 0; CurrentLapTime = 0; LapInvalid = false;
        invalidNoticeUntil = pendingNoticeUntil = 0;
        resetPosition = finishLine.transform.position + finishLine.transform.forward * 4f + Vector3.up * .65f;
        resetRotation = finishLine.transform.rotation;
        LapCompleted?.Invoke();
        if (CompletedLaps < totalLaps) return;
        NewRaceRecord = SavedBestRace <= 0 || TotalTime < SavedBestRace;
        if (NewRaceRecord) { SavedBestRace = TotalTime; PlayerPrefs.SetFloat(RaceKey, (float)TotalTime); }
        PlayerPrefs.Save();
        car.ClearDriveInput(); car.ControlsEnabled = false;
        body.linearVelocity = body.angularVelocity = Vector3.zero; body.isKinematic = true;
        goRemaining = 0; SetState(RaceState.Finished);
        if (menu) menu.ShowFinished();
    }
    public void ResetAtLastCheckpoint()
    {
        if (!IsActive || State != RaceState.Racing || IsPaused || IsCrashed) return;
        car.TeleportTo(resetPosition, resetRotation); ResetTriggers();
        invalidNoticeUntil = pendingNoticeUntil = 0; LapInvalid = false; ActivityChanged?.Invoke();
        // Timer and checkpoint order are preserved, so resetting never grants a lap.
    }
    void ResetTriggers()
    {
        suppressTriggersUntil = Time.time + Time.fixedDeltaTime * 2;
        foreach (var gate in checkpoints) if (gate) gate.ResetCrossing();
        if (finishLine) finishLine.ResetCrossing();
    }
    public void RestartRace()
    {
        RestartPending = true; Time.timeScale = 1;
        SceneManager.LoadScene(gameObject.scene.name);
    }
    public static bool ConsumeRestart()
    { bool pending = RestartPending; RestartPending = false; return pending; }
    public void ExitRace()
    {
        Time.timeScale = 1;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    public static string FormatTime(double seconds)
    {
        if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return "--:--.---";
        long ms = (long)Math.Floor(seconds * 1000 + .0001);
        return string.Format("{0:00}:{1:00}.{2:000}", ms / 60000, ms / 1000 % 60, ms % 1000);
    }
    // Also called by the track builder, preserving integration after waypoint edits.
    public void Configure(SimpleCarGame driver, RaceMenu raceMenu, InterlagosTrack circuit)
    { car = driver; menu = raceMenu; track = circuit; car.SetRaceManager(this); BindTrackCheckpoints(); }
    [ContextMenu("Bind checkpoints from track")]
    public void BindTrackCheckpoints()
    {
        if (!car || car.checkpoints == null || car.checkpoints.Length < 2) return;
        var gates = car.checkpoints; checkpoints = new CheckpointTrigger[gates.Length - 1];
        for (int i = 0; i < gates.Length; i++)
        {
            var gate = gates[i].GetComponent<CheckpointTrigger>();
            if (!gate) gate = gates[i].gameObject.AddComponent<CheckpointTrigger>();
            var box = gates[i].GetComponent<BoxCollider>();
            if (!box) box = gates[i].gameObject.AddComponent<BoxCollider>();
            gates[i].gameObject.layer = 0; box.isTrigger = true;
            // Cover the legal runoff as well as asphalt; a wide hairpin line must not miss a gate.
            box.center = Vector3.up * 1.5f; box.size = new Vector3((track ? track.Width : 12) + checkpointRunoffAllowance * 2, 8, 4);
            gate.Configure(this, i);
            if (i < checkpoints.Length) checkpoints[i] = gate; else finishLine = gate;
        }
    }
}
