using UnityEngine;
using UnityEngine.InputSystem;

// Force-based arcade car. Ray suspension replaces the old ground/no-ground switch.
[RequireComponent(typeof(Rigidbody))]
public class SimpleCarGame : MonoBehaviour
{
    [Header("References")]
    public Transform followCamera;
    public Transform[] checkpoints;
    [SerializeField] LayerMask groundLayers = 1;
    [Header("Engine (m/s and m/s squared)")]
    public float acceleration = 20f;
    public float maxSpeed = 36f;
    [SerializeField] float reverseSpeed = 8f, brakeDeceleration = 28f, coastDeceleration = 0.65f;
    [Header("Steering and grip")]
    public float steering = 105f;
    [SerializeField] float lowSpeedSteerAngle = 32f, highSpeedSteerAngle = 9f, wheelbase = 2.5f;
    [SerializeField] float lateralGrip = 8f, maximumGripAcceleration = 24f;
    [SerializeField] float steeringResponse = 9f, throttleResponse = 3f, brakeResponse = 6f;
    [Header("Rigidbody and ray suspension (no WheelColliders)")]
    [SerializeField] Vector3 centerOfMass = new Vector3(0, -0.25f, 0);
    [SerializeField] float rideHeight = 0.63f, suspensionTravel = 0.45f;
    [SerializeField] float suspensionSpring = 180f, suspensionDamper = 22f;
    [SerializeField] float alignmentSpring = 35f, alignmentDamper = 8f;
    [Header("Camera")]
    [SerializeField] Vector3 cameraOffset = new Vector3(0, 4.5f, -8f);
    [SerializeField] float cameraSmoothTime = 0.16f, cameraRotationResponse = 8f;
    [Header("Race")]
    [SerializeField] float checkpointHalfWidth = 7f, checkpointHeightTolerance = 3f;
    [Header("Frame pacing")]
    [SerializeField] int targetFrameRate = 120;
    [SerializeField] bool useVSync = true;
    [SerializeField] float physicsStep = 0.016666667f;

    Rigidbody body;
    Vector3 spawn, previousRacePosition, cameraVelocity;
    Quaternion spawnRotation;
    float targetThrottle, targetTurn, targetBrake, throttle, turn, brake;
    int nextCheckpoint, laps, previousVSync, previousTargetFrameRate;
    float lapTime, bestTime, hudRefresh, previousPhysicsStep;
    bool resetRequested, externalDrive, pacingApplied;
    GUIStyle heading, label;
    readonly GUIContent speedText = new GUIContent(), timeText = new GUIContent();
    static readonly Vector3[] SuspensionPoints = {
        new Vector3(-0.72f, 0, 1.2f), new Vector3(0.72f, 0, 1.2f),
        new Vector3(-0.72f, 0, -1.2f), new Vector3(0.72f, 0, -1.2f)
    };
    RaceManager.Racer RaceProgress => raceManager ? raceManager.RacerFor(this) : null;
    public int CompletedLaps => RaceProgress != null ? RaceProgress.CompletedLaps : laps;
    public int NextCheckpoint => RaceProgress != null ? RaceProgress.NextCheckpoint : nextCheckpoint;
    public float BestLapTime => RaceProgress != null ? (float)RaceProgress.BestLapTime : bestTime;
    public float CurrentLapTime => RaceProgress != null ? (float)RaceProgress.CurrentLapTime : lapTime;
    public float SpeedKmh => body ? body.linearVelocity.magnitude * 3.6f : 0;
    // Acelerador (-1 a 1) e freio (0 a 1) já suavizados, para o HUD.
    public float ThrottleInput => throttle;
    public float BrakeInput => brake;
    public float SteerInput => turn;
    float shakeTime, shakeDuration, shakeStrength;
    Vector3 shakeOffset;
    // Faz a câmera deste carro tremer (usado na explosão).
    public void Shake(float strength, float seconds) { shakeStrength = strength; shakeDuration = shakeTime = seconds; }
    public bool ControlsEnabled { get; set; } = true;
    // WasdAndArrows: modo solo. Wasd: jogador 1. Arrows: jogador 2 (tela dividida).
    public enum ControlScheme { WasdAndArrows, Wasd, Arrows }
    [Header("Controls")]
    [SerializeField] ControlScheme controls = ControlScheme.WasdAndArrows;
    public ControlScheme Controls { get => controls; set => controls = value; }
    void ReadKeyboard(Keyboard k)
    {
        if (k == null) { targetThrottle = targetTurn = targetBrake = 0; return; }
        bool wasd = controls != ControlScheme.Arrows, arrows = controls != ControlScheme.Wasd;
        float up = (wasd && k.wKey.isPressed) || (arrows && k.upArrowKey.isPressed) ? 1 : 0;
        float down = (wasd && k.sKey.isPressed) || (arrows && k.downArrowKey.isPressed) ? 1 : 0;
        float right = (wasd && k.dKey.isPressed) || (arrows && k.rightArrowKey.isPressed) ? 1 : 0;
        float left = (wasd && k.aKey.isPressed) || (arrows && k.leftArrowKey.isPressed) ? 1 : 0;
        targetThrottle = up - down; targetTurn = right - left;
        // Solo e J1 freiam no Espaço e voltam ao checkpoint no R.
        // J2 freia no Ctrl direito (ou Shift direito / 0 do numérico) e volta no Backspace.
        bool player2 = controls == ControlScheme.Arrows;
        bool brakeKey = player2 ? k.rightCtrlKey.isPressed || k.rightShiftKey.isPressed || k.numpad0Key.isPressed : k.spaceKey.isPressed;
        targetBrake = brakeKey ? 1 : 0;
        bool resetKey = player2 ? k.backspaceKey.wasPressedThisFrame || k.numpadPeriodKey.wasPressedThisFrame : k.rKey.wasPressedThisFrame;
        if (resetKey) resetRequested = true;
    }
    [Header("Race integration (optional)")]
    [SerializeField] RaceManager raceManager;
    public void SetRaceManager(RaceManager manager) { raceManager = manager; }

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.centerOfMass = centerOfMass;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.constraints = RigidbodyConstraints.None;
        body.linearDamping = 0; body.angularDamping = 0.5f;
        body.solverIterations = 10; body.solverVelocityIterations = 4;
        spawn = body.position; spawnRotation = body.rotation; previousRacePosition = spawn;
        previousVSync = QualitySettings.vSyncCount;
        previousTargetFrameRate = Application.targetFrameRate;
        previousPhysicsStep = Time.fixedDeltaTime;
        QualitySettings.vSyncCount = useVSync ? 1 : 0;
        Application.targetFrameRate = targetFrameRate;
        Time.fixedDeltaTime = Mathf.Clamp(physicsStep, 0.008333333f, 0.02f);
        pacingApplied = true;
        UpdateHud();
    }
    void OnDestroy()
    {
        if (!pacingApplied) return;
        QualitySettings.vSyncCount = previousVSync;
        Application.targetFrameRate = previousTargetFrameRate;
        Time.fixedDeltaTime = previousPhysicsStep;
    }
    void Update()
    {
        if (!ControlsEnabled) { targetThrottle = targetTurn = targetBrake = 0; return; }
        if (!externalDrive)
        {
            ReadKeyboard(Keyboard.current);
        }
        hudRefresh -= Time.unscaledDeltaTime;
        if (hudRefresh <= 0) { UpdateHud(); hudRefresh = 0.1f; }
    }
    // Allows physics verification and external driving input.
    public void SetDriveInput(float accelerator, float direction, float braking = 0)
    {
        externalDrive = true;
        targetThrottle = Mathf.Clamp(accelerator, -1, 1);
        targetTurn = Mathf.Clamp(direction, -1, 1);
        targetBrake = Mathf.Clamp01(braking);
    }
    public void ClearDriveInput() { externalDrive = false; targetThrottle = targetTurn = targetBrake = 0; }
    void FixedUpdate()
    {
        if (!ControlsEnabled) return;
        if (resetRequested || body.position.y < spawn.y - 30f)
        { var progress = RaceProgress; if (raceManager && progress != null) raceManager.ResetAtLastCheckpoint(progress); else ResetCar(); resetRequested = false; }
        float dt = Time.fixedDeltaTime;
        throttle = Mathf.MoveTowards(throttle, targetThrottle, throttleResponse * dt);
        turn = Mathf.MoveTowards(turn, targetTurn, steeringResponse * dt);
        brake = Mathf.MoveTowards(brake, targetBrake, brakeResponse * dt);
        if (!raceManager) { lapTime += dt; CheckRaceProgress(body.position); }
        Vector3 up = body.rotation * Vector3.up, normal = Vector3.zero;
        int contacts = 0;
        for (int i = 0; i < SuspensionPoints.Length; i++)
        {
            Vector3 point = body.position + body.rotation * SuspensionPoints[i];
            if (!Physics.Raycast(point, -up, out RaycastHit hit, rideHeight + suspensionTravel, groundLayers, QueryTriggerInteraction.Ignore)) continue;
            contacts++; normal += hit.normal;
            float verticalSpeed = Vector3.Dot(body.GetPointVelocity(point), hit.normal);
            float lift = (rideHeight - hit.distance) * suspensionSpring - verticalSpeed * suspensionDamper + Mathf.Max(0, -Vector3.Dot(Physics.gravity, hit.normal));
            body.AddForceAtPosition(hit.normal * Mathf.Clamp(lift, 0, 90f) * 0.25f, point, ForceMode.Acceleration);
        }
        if (contacts == 0) return;
        normal.Normalize();
        Vector3 forward = Vector3.ProjectOnPlane(body.rotation * Vector3.forward, normal).normalized;
        Vector3 right = Vector3.Cross(normal, forward);
        float speed = Vector3.Dot(body.linearVelocity, forward), sideways = Vector3.Dot(body.linearVelocity, right);
        body.AddForce(-right * Mathf.Clamp(sideways * lateralGrip, -maximumGripAcceleration, maximumGripAcceleration), ForceMode.Acceleration);
        bool changingDirection = throttle * speed < -0.5f;
        float requestedBrake = Mathf.Max(brake, changingDirection ? Mathf.Abs(throttle) : 0);
        float engine = changingDirection ? 0 : throttle * acceleration;
        float limit = throttle < 0 ? reverseSpeed : maxSpeed;
        if (Mathf.Abs(speed) >= limit && engine * speed > 0) engine = 0;
        // Cap total braking once: separately capping coast and brake overshoots zero and jitters at rest.
        float deceleration = Mathf.Min(coastDeceleration + brakeDeceleration * requestedBrake, Mathf.Abs(speed) / dt);
        body.AddForce(forward * (engine * (1 - brake) - Mathf.Sign(speed) * deceleration), ForceMode.Acceleration);
        if (Mathf.Abs(speed) > maxSpeed) body.AddForce(-forward * Mathf.Sign(speed) * (Mathf.Abs(speed) - maxSpeed) * 4f, ForceMode.Acceleration);
        float angle = Mathf.Lerp(lowSpeedSteerAngle, highSpeedSteerAngle, Mathf.Clamp01(Mathf.Abs(speed) / Mathf.Max(1, maxSpeed)));
        float desiredYaw = speed / Mathf.Max(0.5f, wheelbase) * Mathf.Tan(turn * angle * Mathf.Deg2Rad);
        desiredYaw = Mathf.Clamp(desiredYaw, -steering * Mathf.Deg2Rad, steering * Mathf.Deg2Rad);
        Vector3 angular = body.angularVelocity;
        float yaw = Vector3.Dot(angular, normal);
        Vector3 alignment = Vector3.Cross(up, normal) * alignmentSpring - (angular - normal * yaw) * alignmentDamper;
        body.AddTorque(alignment + normal * (desiredYaw - yaw) * steeringResponse, ForceMode.Acceleration);
    }
    void CheckRaceProgress(Vector3 position)
    {
        if (checkpoints == null || checkpoints.Length == 0) { previousRacePosition = position; return; }
        Transform gate = checkpoints[nextCheckpoint];
        if (!gate) { previousRacePosition = position; return; }
        float before = Vector3.Dot(previousRacePosition - gate.position, gate.forward), after = Vector3.Dot(position - gate.position, gate.forward);
        // Swept, forward crossing catches fast cars and rejects reverse crossings/teleports.
        if (before < 0 && after >= 0 && (position - previousRacePosition).sqrMagnitude < 100f)
        {
            Vector3 crossing = Vector3.Lerp(previousRacePosition, position, -before / (after - before));
            Vector3 local = gate.InverseTransformPoint(crossing);
            if (Mathf.Abs(local.x) <= checkpointHalfWidth && Mathf.Abs(local.y) <= checkpointHeightTolerance)
            {
                nextCheckpoint++;
                if (nextCheckpoint == checkpoints.Length)
                {
                    nextCheckpoint = 0; laps++;
                    if (bestTime == 0 || lapTime < bestTime) bestTime = lapTime;
                    lapTime = 0;
                }
            }
        }
        previousRacePosition = position;
    }
    void LateUpdate()
    {
        if (!followCamera || Time.deltaTime <= 0) return;
        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Quaternion headingRotation = Quaternion.LookRotation(flatForward.sqrMagnitude > 0.01f ? flatForward : Vector3.forward);
        Vector3 desired = transform.position + headingRotation * cameraOffset;
        if (shakeOffset != Vector3.zero) followCamera.position -= followCamera.rotation * shakeOffset;
        followCamera.position = Vector3.SmoothDamp(followCamera.position, desired, ref cameraVelocity, cameraSmoothTime, Mathf.Infinity, Time.deltaTime);
        Vector3 lookAt = transform.position + flatForward * 4f + Vector3.up * 0.7f;
        Quaternion rotation = Quaternion.LookRotation(lookAt - followCamera.position, Vector3.up);
        followCamera.rotation = Quaternion.Slerp(followCamera.rotation, rotation, 1 - Mathf.Exp(-cameraRotationResponse * Time.deltaTime));
        // Tremor (explosão): um deslocamento à parte, para não atrapalhar a suavização da câmera.
        shakeOffset = Vector3.zero;
        if (shakeTime > 0)
        {
            shakeTime -= Time.deltaTime;
            float k = Mathf.Clamp01(shakeTime / Mathf.Max(.01f, shakeDuration));
            shakeOffset = new Vector3(Mathf.PerlinNoise(Time.time * 30, 1) - .5f, Mathf.PerlinNoise(2, Time.time * 30) - .5f, 0) * 2 * shakeStrength * k * k;
            followCamera.position += followCamera.rotation * shakeOffset;
        }
    }
    public void ResetCar()
    {
        var damage = GetComponent<CarExplosion>();
        if (damage) damage.RestoreCar();
        if (!body) body = GetComponent<Rigidbody>();
        TeleportTo(spawn, spawnRotation);
        nextCheckpoint = 0; lapTime = 0;
    }
    public void TeleportTo(Vector3 position, Quaternion rotation)
    {
        if (!body) body = GetComponent<Rigidbody>();
        transform.SetPositionAndRotation(position, rotation);
        body.position = position; body.rotation = rotation;
        body.linearVelocity = body.angularVelocity = Vector3.zero;
        throttle = turn = brake = targetThrottle = targetTurn = targetBrake = 0;
        resetRequested = false; cameraVelocity = Vector3.zero; previousRacePosition = position;
        if (followCamera) { followCamera.position = position + rotation * cameraOffset; followCamera.LookAt(position + rotation * Vector3.forward * 4 + Vector3.up); }
        Physics.SyncTransforms();
    }
    public void ResetRaceSession()
    {
        laps = 0; bestTime = 0; ResetCar(); UpdateHud();
    }
    void UpdateHud()
    {
        speedText.text = "Velocidade: " + Mathf.RoundToInt(SpeedKmh) + " km/h   Voltas: " + laps;
        timeText.text = "Tempo: " + lapTime.ToString("0.0") + "s   Melhor: " + (bestTime > 0 ? bestTime.ToString("0.0") + "s" : "--");
    }
    void OnGUI()
    {
        if (!ControlsEnabled || raceManager) return;
        if (heading == null)
        {
            heading = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold }; heading.normal.textColor = Color.white;
            label = new GUIStyle(GUI.skin.label) { fontSize = 16 }; label.normal.textColor = Color.white;
        }
        GUI.Box(new Rect(16, 16, 380, 174), GUIContent.none);
        GUI.Label(new Rect(30, 25, 350, 34), "MINI CIRCUITO · INTERLAGOS", heading);
        GUI.Label(new Rect(30, 64, 350, 28), speedText, label);
        GUI.Label(new Rect(30, 94, 350, 28), timeText, label);
        GUI.Label(new Rect(30, 124, 350, 28), "WASD / Setas: dirigir   Espaço: frear", label);
        GUI.Label(new Rect(30, 152, 350, 28), "R: reiniciar   S: frear / dar ré", label);
    }
}
