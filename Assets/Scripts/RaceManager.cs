using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public class RaceManager : MonoBehaviour
{
    public enum RaceState { Countdown, Racing, Finished }
    // Progresso individual de cada jogador. No modo solo existe apenas um.
    public class Racer
    {
        public SimpleCarGame Car { get; internal set; }
        public Rigidbody Body { get; internal set; }
        public int Index { get; internal set; }
        public int PlayerNumber => Index + 1;
        internal readonly List<double> lapTimes = new List<double>();
        public IReadOnlyList<double> LapTimes => lapTimes;
        public int CompletedLaps => lapTimes.Count;
        public int NextCheckpoint { get; internal set; }
        public double CurrentLapTime { get; internal set; }
        public double LastLapTime { get; internal set; }
        public double BestLapTime { get; internal set; }
        public double FinishTime { get; internal set; }
        public int FinishPlace { get; internal set; }
        public bool Finished => FinishPlace > 0;
        public bool LapInvalid { get; internal set; }
        public bool NewLapRecord { get; internal set; }
        public bool Exploded { get; internal set; }
        public float RespawnRemaining => Exploded ? Mathf.Max(0, respawnAt - Time.time) : 0;
        public bool InvalidNotice => LapInvalid || Time.time < invalidNoticeUntil;
        public bool CheckpointPending => pendingNoticeUntil > Time.time;
        internal float invalidNoticeUntil, pendingNoticeUntil, suppressTriggersUntil, respawnAt;
        internal Vector3 resetPosition;
        internal Quaternion resetRotation;
        internal void Clear()
        {
            lapTimes.Clear(); NextCheckpoint = 0; FinishPlace = 0;
            CurrentLapTime = LastLapTime = BestLapTime = FinishTime = 0;
            LapInvalid = NewLapRecord = Exploded = false;
            invalidNoticeUntil = pendingNoticeUntil = suppressTriggersUntil = respawnAt = 0;
        }
    }
    public static RaceManager Instance { get; private set; }
    public static bool RestartPending { get; private set; }
    [Header("References")]
    [SerializeField] SimpleCarGame car;
    [Tooltip("Carros dos outros jogadores (J2 = elemento 0). Ficam desligados no modo solo.")]
    [SerializeField] SimpleCarGame[] extraCars = new SimpleCarGame[0];
    [SerializeField] RaceMenu menu;
    [SerializeField] InterlagosTrack track;
    [SerializeField] CheckpointTrigger[] checkpoints;
    [SerializeField] CheckpointTrigger finishLine;
    [Header("Race settings")]
    [SerializeField, Min(1)] int totalLaps = 3;
    [SerializeField, Min(0.1f)] float countdownSeconds = 3f;
    [SerializeField] string recordId = "Interlagos-v1";
    [Header("Multiplayer (tela dividida)")]
    [Tooltip("Ao dar Play direto nesta cena (sem passar pelo menu inicial), usa este número de jogadores.")]
    [SerializeField, Range(1, GameSession.MaxPlayers)] int playersWhenTestingScene = 1;
    [Tooltip("Ligado: J1 em cima e J2 embaixo. Desligado: lado a lado.")]
    [SerializeField] bool splitTopBottom = true;
    [Tooltip("No modo 2 jogadores, quem explode volta ao último checkpoint depois deste tempo.")]
    [SerializeField, Min(0.5f)] float respawnDelay = 2.5f;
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
    public double TotalTime { get; private set; }
    public double SavedBestLap { get; private set; }
    public double SavedBestRace { get; private set; }
    public bool NewRaceRecord { get; private set; }
    public float CountdownRemaining { get; private set; }
    public string CountdownLabel => State == RaceState.Countdown ? Mathf.CeilToInt(CountdownRemaining).ToString() : goRemaining > 0 ? "GO!" : "";
    public IReadOnlyList<Racer> Racers => racers;
    public int PlayerCount => racers.Count;
    public bool IsMultiplayer => racers.Count > 1;
    public Racer Winner { get { foreach (var r in racers) if (r.FinishPlace == 1) return r; return null; } }
    // Atalhos para o jogador 1: mantêm o modo solo e as verificações antigas funcionando.
    public SimpleCarGame Car => car;
    Racer Main => racers.Count > 0 ? racers[0] : null;
    public int CompletedLaps => Main != null ? Main.CompletedLaps : 0;
    public int CurrentLap => CurrentLapOf(Main);
    public int NextCheckpoint => Main != null ? Main.NextCheckpoint : 0;
    public double CurrentLapTime { get => Main != null ? Main.CurrentLapTime : 0; private set { if (Main != null) Main.CurrentLapTime = value; } }
    public double LastLapTime => Main != null ? Main.LastLapTime : 0;
    public double BestLapTime => Main != null ? Main.BestLapTime : 0;
    public bool NewLapRecord => Main != null && Main.NewLapRecord;
    public bool LapInvalid => Main != null && Main.LapInvalid;
    public bool InvalidNotice => Main != null && Main.InvalidNotice;
    public bool CheckpointPending => Main != null && Main.CheckpointPending;
    public IReadOnlyList<double> LapTimes => Main != null ? Main.LapTimes : (IReadOnlyList<double>)Array.Empty<double>();
    public bool CanReceiveCheckpoints => CanReceive(Main);
    public float CountdownDuration => countdownSeconds;
    public Transform FinishLineTransform => finishLine ? finishLine.transform : null;
    readonly List<Racer> racers = new List<Racer>();
    int finishedCount;
    float goRemaining, suppressTriggersUntil;
    string LapKey => "Race." + recordId + ".BestLap";
    string RaceKey => "Race." + recordId + "." + totalLaps + ".BestRace";

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        totalLaps = Mathf.Max(1, totalLaps);
        BuildRacers();
        LoadRecords();
    }
    void OnDestroy() { if (Instance == this) Instance = null; }
    void OnValidate() { totalLaps = Mathf.Max(1, totalLaps); countdownSeconds = Mathf.Max(.1f, countdownSeconds); }
    void LoadRecords()
    {
        SavedBestLap = PlayerPrefs.GetFloat(LapKey, 0);
        SavedBestRace = PlayerPrefs.GetFloat(RaceKey, 0);
    }
    // Liga os carros dos jogadores escolhidos, define os controles e divide a tela.
    void BuildRacers()
    {
        racers.Clear();
        int wanted = GameSession.ChosenInMenu ? GameSession.PlayerCount : playersWhenTestingScene;
        if (car) AddRacer(car);
        Transform mainCamera = car ? car.followCamera : null;
        foreach (var extra in extraCars)
        {
            if (!extra || extra == car) continue;
            bool use = car && racers.Count < wanted;
            extra.gameObject.SetActive(use);
            if (extra.followCamera && extra.followCamera != mainCamera) extra.followCamera.gameObject.SetActive(use);
            if (use) AddRacer(extra);
        }
        bool split = racers.Count > 1;
        foreach (var r in racers)
        {
            r.Car.SetRaceManager(this);
            r.Car.Controls = !split ? SimpleCarGame.ControlScheme.WasdAndArrows
                : r.Index == 0 ? SimpleCarGame.ControlScheme.Wasd : SimpleCarGame.ControlScheme.Arrows;
            var cam = r.Car.followCamera ? r.Car.followCamera.GetComponent<Camera>() : null;
            if (cam) cam.rect = Viewport(r.Index, racers.Count);
        }
    }
    void AddRacer(SimpleCarGame driver)
    {
        var r = new Racer { Car = driver, Body = driver.GetComponent<Rigidbody>(), Index = racers.Count };
        r.resetPosition = r.Body.position; r.resetRotation = r.Body.rotation;
        racers.Add(r);
    }
    Rect Viewport(int index, int count)
    {
        if (count <= 1) return new Rect(0, 0, 1, 1);
        return splitTopBottom ? new Rect(0, index == 0 ? .5f : 0, 1, .5f) : new Rect(index == 0 ? 0 : .5f, 0, .5f, 1);
    }
    public Rect ViewportOf(Racer r) => r == null ? new Rect(0, 0, 1, 1) : Viewport(r.Index, racers.Count);
    public Racer RacerAt(int index) => index >= 0 && index < racers.Count ? racers[index] : null;
    public Racer RacerFor(SimpleCarGame driver) { foreach (var r in racers) if (r.Car == driver) return r; return null; }
    public Racer RacerFor(Rigidbody rb) { if (!rb) return null; foreach (var r in racers) if (r.Body == rb) return r; return null; }
    public int CurrentLapOf(Racer r) => r == null ? 1 : Mathf.Min(r.CompletedLaps + 1, totalLaps);
    // Posição ao vivo: mais voltas e checkpoints na frente; empate decide quem está mais perto do próximo.
    public int LivePlaceOf(Racer r)
    {
        if (r == null) return 1;
        if (r.Finished) return r.FinishPlace;
        int place = 1;
        foreach (var other in racers) if (other != r && IsAhead(other, r)) place++;
        return place;
    }
    bool IsAhead(Racer a, Racer b)
    {
        if (a.Finished || b.Finished) return a.Finished && (!b.Finished || a.FinishPlace < b.FinishPlace);
        int gates = checkpoints != null ? checkpoints.Length + 1 : 1;
        int pa = a.CompletedLaps * gates + a.NextCheckpoint, pb = b.CompletedLaps * gates + b.NextCheckpoint;
        if (pa != pb) return pa > pb;
        return DistanceToNextGate(a) < DistanceToNextGate(b);
    }
    float DistanceToNextGate(Racer r)
    {
        CheckpointTrigger gate = checkpoints != null && r.NextCheckpoint < checkpoints.Length ? checkpoints[r.NextCheckpoint] : finishLine;
        return gate && r.Body ? Vector3.Distance(r.Body.position, gate.transform.position) : 0;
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
            TotalTime += dt;
            goRemaining = Mathf.Max(0, goRemaining - dt);
            foreach (var r in racers)
            {
                if (!r.Finished) r.CurrentLapTime += dt;
                if (r.Exploded && Time.time >= r.respawnAt) RespawnAfterExplosion(r);
            }
        }
    }
    public void BeginRace()
    {
        if (!car || checkpoints == null || checkpoints.Length == 0 || !finishLine)
        { Debug.LogError("Assign the car, ordered checkpoints and finish line to RaceManager.", this); return; }
        if (racers.Count == 0) BuildRacers();
        foreach (var r in racers)
        {
            r.Car.ResetRaceSession(); r.Car.ClearDriveInput(); r.Car.ControlsEnabled = false;
            r.Body = r.Car.GetComponent<Rigidbody>();
            r.Body.linearVelocity = r.Body.angularVelocity = Vector3.zero; r.Body.isKinematic = true;
            r.Clear(); r.resetPosition = r.Body.position; r.resetRotation = r.Body.rotation;
            IgnoreOtherCars(r, false);
        }
        TotalTime = 0; NewRaceRecord = false; finishedCount = 0;
        goRemaining = 0; CountdownRemaining = countdownSeconds;
        IsActive = true; IsPaused = IsCrashed = false; Time.timeScale = 1;
        LoadRecords(); ResetTriggers(); SetState(RaceState.Countdown);
    }
    void StartDriving()
    {
        foreach (var r in racers) { r.Body.isKinematic = false; r.Car.ControlsEnabled = true; }
        goRemaining = 1f;
        SetState(RaceState.Racing);
    }
    void SetState(RaceState value) { State = value; StateChanged?.Invoke(value); }
    public void SetPaused(bool value)
    {
        if (!IsActive || State == RaceState.Finished || IsCrashed) return;
        IsPaused = value;
        foreach (var r in racers) r.Car.ControlsEnabled = !value && State == RaceState.Racing && !r.Finished && !r.Exploded;
        ActivityChanged?.Invoke();
    }
    // Modo solo: a explosão encerra a corrida (tela "CARRO EXPLODIU!").
    public void AbortForCrash()
    {
        IsCrashed = true;
        foreach (var r in racers) { r.Car.ControlsEnabled = false; r.LapInvalid = false; r.invalidNoticeUntil = r.pendingNoticeUntil = 0; }
        ResetTriggers(); ActivityChanged?.Invoke();
    }
    // Modo 2 jogadores: a explosão só tira aquele carro por alguns segundos.
    // Retorna falso no modo solo, para o menu mostrar a tela de batida.
    public bool HandleCarExploded(SimpleCarGame exploded)
    {
        if (!IsMultiplayer) return false;
        var r = RacerFor(exploded);
        if (r == null) return false;
        r.Exploded = true; r.respawnAt = Time.time + respawnDelay;
        r.LapInvalid = false; r.invalidNoticeUntil = r.pendingNoticeUntil = 0;
        ActivityChanged?.Invoke();
        return true;
    }
    void RespawnAfterExplosion(Racer r)
    {
        r.Exploded = false;
        var damage = r.Car.GetComponent<CarExplosion>();
        if (damage) damage.RestoreCar(false);
        r.Body.isKinematic = false;
        r.Car.TeleportTo(r.resetPosition, r.resetRotation);
        r.Car.ControlsEnabled = IsActive && State == RaceState.Racing && !IsPaused && !r.Finished;
        ResetTriggersFor(r); ActivityChanged?.Invoke();
    }
    public void ReturnToMenu()
    {
        IsActive = false; IsPaused = IsCrashed = false;
        foreach (var r in racers) if (r.Car) r.Car.ControlsEnabled = false;
        ActivityChanged?.Invoke();
    }
    bool CanReceive(Racer r) => r != null && IsActive && State == RaceState.Racing && !IsPaused && !IsCrashed
        && !r.Finished && !r.Exploded && r.Car && r.Car.ControlsEnabled && r.Body && !r.Body.isKinematic
        && Time.time >= suppressTriggersUntil && Time.time >= r.suppressTriggersUntil;
    public bool CanReceiveCheckpointsFor(Racer r) => CanReceive(r);
    public void ReceiveCheckpoint(CheckpointTrigger gate) => ReceiveCheckpoint(gate, Main);
    public void ReceiveCheckpoint(CheckpointTrigger gate, Racer r)
    {
        if (!CanReceive(r)) return;
        if (gate == finishLine)
        {
            // The starting crossing is harmless. An incomplete circuit never counts.
            if (r.NextCheckpoint == 0 && !r.LapInvalid) return;
            if (r.NextCheckpoint != checkpoints.Length)
            {
                // A turn around the line must not erase accepted checkpoints or poison the lap.
                r.invalidNoticeUntil = Time.time + 3; ActivityChanged?.Invoke(); return;
            }
            CompleteLap(r); return;
        }
        int index = gate.Index;
        if (index < 0 || index >= checkpoints.Length || checkpoints[index] != gate) return;
        if (index < r.NextCheckpoint) return; // Already accepted; cannot farm progress in reverse.
        if (index != r.NextCheckpoint)
        { r.pendingNoticeUntil = Time.time + 3; ActivityChanged?.Invoke(); return; }
        r.NextCheckpoint++;
        r.LapInvalid = false; r.invalidNoticeUntil = r.pendingNoticeUntil = 0;
        r.resetPosition = gate.transform.position + gate.transform.forward * 4f + Vector3.up * .65f;
        r.resetRotation = gate.transform.rotation;
        ActivityChanged?.Invoke();
    }
    void CompleteLap(Racer r)
    {
        r.LastLapTime = r.CurrentLapTime; r.lapTimes.Add(r.LastLapTime);
        if (r.BestLapTime <= 0 || r.LastLapTime < r.BestLapTime) r.BestLapTime = r.LastLapTime;
        // Preserve a valid best lap even if a later lap ends in a barrel collision.
        if (SavedBestLap <= 0 || r.LastLapTime < SavedBestLap)
        {
            SavedBestLap = r.LastLapTime; r.NewLapRecord = true;
            PlayerPrefs.SetFloat(LapKey, (float)r.LastLapTime); PlayerPrefs.Save();
        }
        r.NextCheckpoint = 0; r.CurrentLapTime = 0; r.LapInvalid = false;
        r.invalidNoticeUntil = r.pendingNoticeUntil = 0;
        r.resetPosition = finishLine.transform.position + finishLine.transform.forward * 4f + Vector3.up * .65f;
        r.resetRotation = finishLine.transform.rotation;
        LapCompleted?.Invoke();
        if (r.CompletedLaps < totalLaps) return;
        // Este jogador terminou a corrida.
        r.FinishPlace = ++finishedCount; r.FinishTime = TotalTime;
        if (r.FinishPlace == 1)
        {
            NewRaceRecord = SavedBestRace <= 0 || TotalTime < SavedBestRace;
            if (NewRaceRecord) { SavedBestRace = TotalTime; PlayerPrefs.SetFloat(RaceKey, (float)TotalTime); }
        }
        PlayerPrefs.Save();
        r.Car.ClearDriveInput(); r.Car.ControlsEnabled = false;
        r.Body.linearVelocity = r.Body.angularVelocity = Vector3.zero; r.Body.isKinematic = true;
        // O carro parado na chegada não vira obstáculo para quem ainda está correndo.
        if (IsMultiplayer) IgnoreOtherCars(r, true);
        if (finishedCount < racers.Count) { ActivityChanged?.Invoke(); return; }
        goRemaining = 0; SetState(RaceState.Finished);
        if (menu) menu.ShowFinished();
    }
    void IgnoreOtherCars(Racer racer, bool ignore)
    {
        if (racers.Count < 2) return;
        var mine = racer.Car.GetComponentsInChildren<Collider>(true);
        foreach (var other in racers)
        {
            if (other == racer) continue;
            var theirs = other.Car.GetComponentsInChildren<Collider>(true);
            foreach (var a in mine) foreach (var b in theirs)
                if (a && b && !a.isTrigger && !b.isTrigger) Physics.IgnoreCollision(a, b, ignore);
        }
    }
    public void ResetAtLastCheckpoint() => ResetAtLastCheckpoint(Main);
    public void ResetAtLastCheckpoint(Racer r)
    {
        if (r == null || !IsActive || State != RaceState.Racing || IsPaused || IsCrashed || r.Finished || r.Exploded) return;
        r.Car.TeleportTo(r.resetPosition, r.resetRotation); ResetTriggersFor(r);
        r.invalidNoticeUntil = r.pendingNoticeUntil = 0; r.LapInvalid = false; ActivityChanged?.Invoke();
        // Timer and checkpoint order are preserved, so resetting never grants a lap.
    }
    void ResetTriggers()
    {
        suppressTriggersUntil = Time.time + Time.fixedDeltaTime * 2;
        foreach (var r in racers) r.suppressTriggersUntil = suppressTriggersUntil;
        if (checkpoints != null) foreach (var gate in checkpoints) if (gate) gate.ResetCrossing();
        if (finishLine) finishLine.ResetCrossing();
    }
    void ResetTriggersFor(Racer r)
    {
        r.suppressTriggersUntil = Time.time + Time.fixedDeltaTime * 2;
        if (checkpoints != null) foreach (var gate in checkpoints) if (gate) gate.ResetCrossing(r.Body);
        if (finishLine) finishLine.ResetCrossing(r.Body);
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
