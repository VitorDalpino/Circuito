using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Run in Play mode after GO. Uses actual trigger physics; test records use an isolated key.
public static class RaceSystemVerification
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static void Set(object target, string field, object value) { target.GetType().GetField(field, Private).SetValue(target, value); }
    static void TimeValue(RaceManager race, string property, double value)
    { typeof(RaceManager).GetProperty(property).GetSetMethod(true).Invoke(race, new object[] { value }); }
    static void Check(bool condition, string description, List<string> report)
    { if (!condition) throw new Exception("FAILED: " + description); report.Add("PASS: " + description); }
    static void Crossing(SimpleCarGame car, CheckpointTrigger gate, bool reverse = false, bool overturned = false)
    {
        var body = car.GetComponent<Rigidbody>();
        Vector3 direction = gate.transform.forward * (reverse ? -1 : 1);
        Quaternion orientation = gate.transform.rotation * (overturned ? Quaternion.Euler(0, 0, 180) : Quaternion.identity);
        car.TeleportTo(gate.transform.position - direction * 5 + Vector3.up * .65f, orientation);
        gate.ResetCrossing();
        for (int i = 0; i < 45; i++)
        {
            if (body.isKinematic) break;
            if (overturned) { body.rotation = orientation; body.angularVelocity = Vector3.zero; }
            body.linearVelocity = direction * 18;
            Physics.Simulate(Time.fixedDeltaTime);
        }
        if (!body.isKinematic) body.linearVelocity = body.angularVelocity = Vector3.zero;
    }
    public static string Run()
    {
        if (!Application.isPlaying) throw new Exception("Enter Play mode first.");
        var race = RaceManager.Instance; var car = race.Car;
        var checkpoints = (CheckpointTrigger[])typeof(RaceManager).GetField("checkpoints", Private).GetValue(race);
        var finish = (CheckpointTrigger)typeof(RaceManager).GetField("finishLine", Private).GetValue(race);
        string originalId = (string)typeof(RaceManager).GetField("recordId", Private).GetValue(race);
        int originalLaps = race.TotalLaps;
        var originalMode = Physics.simulationMode;
        string id = "Verification-" + Guid.NewGuid().ToString("N");
        var report = new List<string>();
        try
        {
            Set(race, "recordId", id); Set(race, "totalLaps", 3);
            race.BeginRace();
            Check(race.State == RaceManager.RaceState.Countdown && !car.ControlsEnabled && car.GetComponent<Rigidbody>().isKinematic, "Countdown locks car", report);
            Check(race.TotalTime == 0 && race.CountdownLabel == "3", "Countdown starts at 3 with zero race time", report);
            typeof(RaceManager).GetMethod("StartDriving", Private).Invoke(race, null);
            Set(race, "suppressTriggersUntil", -1f);
            Physics.simulationMode = SimulationMode.Script;
            Crossing(car, finish);
            Check(race.CompletedLaps == 0, "Starting line does not grant a lap", report);
            Crossing(car, checkpoints[0], true);
            Check(race.NextCheckpoint == 0, "Actual reverse trigger crossing rejected", report);
            Crossing(car, checkpoints[1], false, true);
            Check(race.NextCheckpoint == 0 && !race.InvalidNotice && !race.CheckpointPending, "Overturned car does not produce false checkpoint warnings", report);
            Crossing(car, checkpoints[1]);
            Check(!race.LapInvalid && race.CheckpointPending && race.NextCheckpoint == 0, "Missing checkpoint gives recoverable notice without granting progress", report);
            Crossing(car, finish);
            Check(race.CompletedLaps == 0 && !race.LapInvalid, "Incomplete circuit never counts as a lap", report);
            Set(race, "suppressTriggersUntil", -1f);
            Crossing(car, checkpoints[0]);
            Check(race.NextCheckpoint == 1, "Actual forward trigger accepted", report);
            Check(!race.InvalidNotice && !race.CheckpointPending, "Correcting the missing checkpoint clears the warning", report);
            Crossing(car, checkpoints[2]);
            Crossing(car, finish);
            Check(race.NextCheckpoint == 1 && race.CompletedLaps == 0 && race.InvalidNotice, "Manoeuvring across finish preserves accepted checkpoints", report);
            TimeValue(race, "TotalTime", 12.345); TimeValue(race, "CurrentLapTime", 12.345);
            race.ResetAtLastCheckpoint();
            Check(race.NextCheckpoint == 1 && race.TotalTime == 12.345 && race.CurrentLapTime == 12.345, "Reset preserves order and times", report);
            Check(!race.InvalidNotice && !race.CheckpointPending, "Recovering the car clears obsolete warnings", report);
            Check(Vector3.Distance(car.transform.position, checkpoints[0].transform.position + checkpoints[0].transform.forward * 4 + Vector3.up * .65f) < .01f, "Reset restores last accepted checkpoint", report);
            race.SetPaused(true);
            var oldTotal = race.TotalTime;
            typeof(RaceManager).GetMethod("Update", Private).Invoke(race, null);
            Check(!car.ControlsEnabled && race.TotalTime == oldTotal, "Pause blocks input and timer", report);
            race.SetPaused(false); Set(race, "suppressTriggersUntil", -1f);
            for (int lap = 0; lap < 3; lap++)
            {
                for (int g = lap == 0 ? 1 : 0; g < checkpoints.Length; g++) Crossing(car, checkpoints[g]);
                Check(race.NextCheckpoint == checkpoints.Length, "All ordered triggers accepted for lap " + (lap + 1), report);
                TimeValue(race, "CurrentLapTime", 60 + lap); TimeValue(race, "TotalTime", 60 + lap * 61.5);
                Crossing(car, finish);
                Check(race.CompletedLaps == lap + 1, "Finish counts valid lap " + (lap + 1), report);
                Check(race.LastLapTime == 60 + lap && race.BestLapTime == 60 && car.CompletedLaps == lap + 1 && car.BestLapTime == 60,
                    "Last and best lap synchronized with car for lap " + (lap + 1), report);
                if (lap < 2)
                {
                    var hud = UnityEngine.Object.FindAnyObjectByType<RaceHUD>();
                    var history = (TMPro.TMP_Text)typeof(RaceHUD).GetField("historyText", Private).GetValue(hud);
                    Check(history.text.Contains(RaceManager.FormatTime(60 + lap)) && history.text.Contains(RaceManager.FormatTime(60)),
                        "HUD immediately displays last and best lap " + (lap + 1), report);
                    Check(PlayerPrefs.GetFloat("Race." + id + ".BestLap") == 60, "Best lap saved before race ends " + (lap + 1), report);
                }
            }
            Check(race.State == RaceManager.RaceState.Finished && !car.ControlsEnabled && car.GetComponent<Rigidbody>().isKinematic, "Victory locks car after exactly 3 laps", report);
            var finalTime = race.TotalTime;
            typeof(RaceManager).GetMethod("Update", Private).Invoke(race, null);
            Check(race.TotalTime == finalTime && race.LapTimes.Count == 3, "Result freezes total and contains each lap", report);
            Check(race.NewLapRecord && race.NewRaceRecord && PlayerPrefs.GetFloat("Race." + id + ".BestLap") == 60, "First victory saves isolated records", report);
            race.BeginRace(); typeof(RaceManager).GetMethod("StartDriving", Private).Invoke(race, null);
            Set(race, "suppressTriggersUntil", -1f);
            for (int lap = 0; lap < 3; lap++)
            {
                foreach (var gate in checkpoints) race.ReceiveCheckpoint(gate);
                TimeValue(race, "CurrentLapTime", 80); TimeValue(race, "TotalTime", 80 * (lap + 1));
                race.ReceiveCheckpoint(finish);
            }
            Check(!race.NewLapRecord && !race.NewRaceRecord && race.SavedBestLap == 60 && race.SavedBestRace == 183, "Slower victory keeps previous records", report);
            Check(RaceManager.FormatTime(61.234) == "01:01.234", "Time format mm:ss.mmm", report);
            race.BeginRace(); typeof(RaceManager).GetMethod("StartDriving", Private).Invoke(race, null);
            Set(race, "suppressTriggersUntil", -1f);
            race.ReceiveCheckpoint(checkpoints[2]);
            var barrel = UnityEngine.Object.FindFirstObjectByType<ExplosiveBarrel>();
            var damage = car.GetComponent<CarExplosion>();
            damage.TryExplode(barrel);
            race.ReceiveCheckpoint(checkpoints[0]);
            double crashTime = race.TotalTime;
            typeof(RaceManager).GetMethod("Update", Private).Invoke(race, null);
            var menu = UnityEngine.Object.FindFirstObjectByType<RaceMenu>();
            var warning = (TMPro.TMP_Text)typeof(RaceHUD).GetField("invalidText", Private).GetValue(UnityEngine.Object.FindFirstObjectByType<RaceHUD>());
            Check(race.IsCrashed && damage.IsDestroyed && race.TotalTime == crashTime && race.NextCheckpoint == 0, "Explosion rejects queued checkpoint events and freezes timer", report);
            Check(!race.InvalidNotice && !race.CheckpointPending && !warning.gameObject.activeSelf, "Explosion hides checkpoint warning immediately", report);
            menu.RetryRace();
            Check(!damage.IsDestroyed && !barrel.Detonated && race.State == RaceManager.RaceState.Countdown && race.NextCheckpoint == 0 && !warning.gameObject.activeSelf, "Retry restores car and barrels with clean countdown and no stale warning", report);
            return string.Join("\n", report);
        }
        finally
        {
            Physics.simulationMode = originalMode;
            PlayerPrefs.DeleteKey("Race." + id + ".BestLap"); PlayerPrefs.DeleteKey("Race." + id + ".3.BestRace"); PlayerPrefs.Save();
            Set(race, "recordId", originalId); Set(race, "totalLaps", originalLaps);
            UnityEngine.Object.FindFirstObjectByType<RaceMenu>().ReturnToMenu();
        }
    }
}
