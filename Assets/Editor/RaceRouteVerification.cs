using System;
using System.Reflection;
using UnityEngine;

// Drives the continuous route using real car forces, rather than teleporting between gates.
public static class RaceRouteVerification
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    public static string Run()
    {
        if (!Application.isPlaying) throw new Exception("Enter Play mode first.");
        var race = RaceManager.Instance; var car = race.Car;
        var track = UnityEngine.Object.FindAnyObjectByType<InterlagosTrack>();
        var body = car.GetComponent<Rigidbody>();
        var fixedUpdate = (Action)Delegate.CreateDelegate(typeof(Action), car, typeof(SimpleCarGame).GetMethod("FixedUpdate", Private));
        var mode = Physics.simulationMode;
        string originalRecordId = (string)typeof(RaceManager).GetField("recordId", Private).GetValue(race);
        string testRecordId = "RouteVerification-" + Guid.NewGuid().ToString("N");
        var obstacles = UnityEngine.Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsSortMode.None);
        var obstacleStates = new bool[obstacles.Length];
        int count = track.SampleCount, samplesPerPoint = count / track.waypoints.Count;
        Vector3[] path = new Vector3[count];
        for (int i = 0; i < count; i++) path[i] = track.transform.TransformPoint(track.Evaluate(i / samplesPerPoint, i % samplesPerPoint / (float)samplesPerPoint));
        int progress = 0, lastProgress = -1, lastCheckpoint = 0;
        float maxOffset = 0, simulated = 0;
        string checkpoints = "";
        try
        {
            typeof(RaceManager).GetField("recordId", Private).SetValue(race, testRecordId);
            race.BeginRace();
            typeof(RaceManager).GetMethod("StartDriving", Private).Invoke(race, null);
            typeof(RaceManager).GetField("suppressTriggersUntil", Private).SetValue(race, -1f);
            for (int i = 0; i < obstacles.Length; i++) { obstacleStates[i] = obstacles[i].gameObject.activeSelf; obstacles[i].gameObject.SetActive(false); }
            Physics.simulationMode = SimulationMode.Script;
            for (int step = 0; step < 24000 && race.CompletedLaps < 1; step++)
            {
                float nearest = float.MaxValue; int candidate = progress;
                for (int i = Mathf.Max(0, progress - 3); i <= progress + 12; i++)
                {
                    float distance = Vector3.ProjectOnPlane(body.position - path[i % count], Vector3.up).sqrMagnitude;
                    if (distance < nearest) { nearest = distance; candidate = i; }
                }
                progress = Mathf.Max(progress, candidate);
                maxOffset = Mathf.Max(maxOffset, Mathf.Sqrt(nearest));
                float speed = Vector3.Dot(body.linearVelocity, body.rotation * Vector3.forward);
                int ahead = Mathf.Clamp(Mathf.RoundToInt((5 + Mathf.Abs(speed) * .25f) / (track.CircuitLength / count)), 3, 10);
                Vector3 local = Quaternion.Inverse(body.rotation) * (path[(progress + ahead) % count] - body.position);
                float heading = Mathf.Atan2(local.x, Mathf.Max(.1f, local.z)) * Mathf.Rad2Deg;
                float targetSpeed = Mathf.Clamp(20f / (1 + Mathf.Abs(heading) / 12f), 6f, 20f);
                float wheelAngle = Mathf.Atan2(5f * local.x, Mathf.Max(1, local.x * local.x + local.z * local.z)) * Mathf.Rad2Deg;
                float maxAngle = Mathf.Lerp(32, 9, Mathf.Clamp01(Mathf.Abs(speed) / car.maxSpeed));
                car.SetDriveInput(speed < targetSpeed ? 1 : 0, Mathf.Clamp(wheelAngle / maxAngle, -1, 1), speed > targetSpeed + 1 ? .5f : 0);
                fixedUpdate(); Physics.Simulate(Time.fixedDeltaTime);
                simulated += Time.fixedDeltaTime;
                // Controlled clock keeps the test deterministic while actual trigger callbacks complete the lap.
                if (race.CompletedLaps == 0)
                {
                    typeof(RaceManager).GetProperty("TotalTime").GetSetMethod(true).Invoke(race, new object[] { (double)simulated });
                    typeof(RaceManager).GetProperty("CurrentLapTime").GetSetMethod(true).Invoke(race, new object[] { (double)simulated });
                }
                if (race.NextCheckpoint != lastCheckpoint)
                { checkpoints += race.NextCheckpoint + "@" + progress + " "; lastCheckpoint = race.NextCheckpoint; }
                if (step % 1200 == 1199)
                {
                    if (progress == lastProgress) throw new Exception("Driver stuck at sample " + progress + "; checkpoint " + race.NextCheckpoint);
                    lastProgress = progress;
                }
                if (progress > count + 20 && race.CompletedLaps == 0)
                    throw new Exception("Route completed but lap missing: next checkpoint=" + race.NextCheckpoint + "; events=" + checkpoints + "; max offset=" + maxOffset);
            }
            if (race.CompletedLaps != 1 || race.LastLapTime <= 0 || race.BestLapTime <= 0)
                throw new Exception("Lap not counted; progress=" + progress + "; checkpoint=" + race.NextCheckpoint + "; events=" + checkpoints);
            return "PASS: Continuous route, all checkpoints and finish; last=" + race.LastLapTime.ToString("F3")
                + "; best=" + race.BestLapTime.ToString("F3") + "; max offset=" + maxOffset.ToString("F2") + "; events=" + checkpoints;
        }
        finally
        {
            Physics.simulationMode = mode; car.ClearDriveInput();
            PlayerPrefs.DeleteKey("Race." + testRecordId + ".BestLap"); PlayerPrefs.DeleteKey("Race." + testRecordId + "." + race.TotalLaps + ".BestRace"); PlayerPrefs.Save();
            typeof(RaceManager).GetField("recordId", Private).SetValue(race, originalRecordId);
            for (int i = 0; i < obstacles.Length; i++) if (obstacles[i]) obstacles[i].gameObject.SetActive(obstacleStates[i]);
            UnityEngine.Object.FindAnyObjectByType<RaceMenu>().ReturnToMenu();
        }
    }
}
