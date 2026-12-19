using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApexPeaks
{
    public enum MissionType
    {
        Distance,
        RefuelMinFinish,   // e.g. Refuel at least 2 times and finish
        RefuelMaxFinish,   // e.g. Refuel AT MOST 2 times and finish!
        CarCareerRefuels,  // e.g. Refuel this car 10 times across drives!
        SpeedTarget,       // Reach target speed km/h
        NoCrashDistance,   // Drive target distance with 0 crashes
        CoinRun,           // Collect coins in single run
        GarageVisit,       // Visit & service at roadside garage
        ShopPurchase,      // Buy food/drink at diner or cafe
        StageComplete      // Complete full route
    }

    [Serializable]
    public class MissionDef
    {
        public string id;
        public int stageIndex;
        public int missionNumber; // 1..10
        public string title;
        public string description;
        public MissionType type;
        public float targetValue;
        public int coinReward;
        public int xpReward;
    }

    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        public readonly List<MissionDef> TemplateMissions = new List<MissionDef>();
        public MissionDef ActiveMission { get; private set; }
        public int ActiveStageIndex { get; private set; } = 1;
        public string ActiveVehicleId { get; private set; } = "trail_suv";

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            BuildAllStageTemplates();
        }

        private void BuildAllStageTemplates()
        {
            TemplateMissions.Clear();
            for (int s = 1; s <= 20; s++)
            {
                string wName = GameData.Worlds[s - 1].name;
                AddMission(s, 1,  "First Drive",         $"{wName}: Drive {400 + s * 40}m",                             MissionType.Distance,         400 + s * 40);
                AddMission(s, 2,  "2-Stop Refuel",       $"{wName}: Refuel at least 2 times & finish stage",           MissionType.RefuelMinFinish,  2);
                AddMission(s, 3,  "Eco Fuel (Max 2)",    $"{wName}: Complete stage refueling AT MOST 2 times",         MissionType.RefuelMaxFinish,  2);
                AddMission(s, 4,  "10x Tank Master",     $"{wName}: Refuel this car 10 times total",                   MissionType.CarCareerRefuels, 10);
                AddMission(s, 5,  "Speed Challenge",     $"{wName}: Reach {90 + s} km/h in this car",                  MissionType.SpeedTarget,      90 + s);
                AddMission(s, 6,  "Zero-Crash Run",      $"{wName}: Drive {650 + s * 50}m with 0 crashes",             MissionType.NoCrashDistance,  650 + s * 50);
                AddMission(s, 7,  "Coin Collector",      $"{wName}: Collect {(8 + s / 2)} coins in one drive",         MissionType.CoinRun,          (8 + s / 2) * 10);
                AddMission(s, 8,  "Garage Pit Stop",     $"{wName}: Visit roadside Apex Garage & repair",              MissionType.GarageVisit,      1);
                AddMission(s, 9,  "Diner & Cafe Stop",   $"{wName}: Buy food or coffee at a roadside shop",            MissionType.ShopPurchase,     1);
                AddMission(s, 10, "Stage Champion",      $"{wName}: Finish the entire route in this car",              MissionType.StageComplete,    1);
            }
        }

        private void AddMission(int stage, int num, string title, string desc, MissionType type, float target)
        {
            TemplateMissions.Add(new MissionDef
            {
                id = $"S{stage:00}_M{num:00}",
                stageIndex = stage,
                missionNumber = num,
                title = title,
                description = desc,
                type = type,
                targetValue = target,
                coinReward = 80 + stage * 20 + num * 15,
                xpReward = 40 + stage * 10 + num * 8
            });
        }

        public static string KeyFor(int stageIndex, string vehicleId, int missionNumber)
            => $"S{stageIndex:00}_{vehicleId}_M{missionNumber:00}";

        public bool IsCompleted(int stageIndex, string vehicleId, int missionNumber)
            => SaveManager.Data.completedMissions.Contains(KeyFor(stageIndex, vehicleId, missionNumber));

        public List<MissionDef> GetMissionsForStage(int stageIndex)
            => TemplateMissions.FindAll(m => m.stageIndex == stageIndex);

        public int CountCompletedForVehicle(int stageIndex, string vehicleId)
        {
            int c = 0;
            for (int m = 1; m <= 10; m++)
                if (IsCompleted(stageIndex, vehicleId, m)) c++;
            return c;
        }

        public void SelectMissionForRun(int stageIndex, string vehicleId, int preferredMissionNumber = 0)
        {
            ActiveStageIndex = stageIndex;
            ActiveVehicleId = vehicleId;
            var list = GetMissionsForStage(stageIndex);
            if (preferredMissionNumber >= 1 && preferredMissionNumber <= list.Count)
            {
                ActiveMission = list[preferredMissionNumber - 1];
                return;
            }
            // Auto-pick first incomplete mission for this (stage, car)
            foreach (var m in list)
            {
                if (!IsCompleted(stageIndex, vehicleId, m.missionNumber))
                {
                    ActiveMission = m;
                    return;
                }
            }
            ActiveMission = list[list.Count - 1];
        }

        public void EvaluateGameplayProgress(int stageIndex, string vehicleId, float distanceMeters, int runRefuels,
            int runCrashes, float maxSpeedKmh, int runCoins, bool garageVisited, bool shopBought, bool stageFinished)
        {
            var upg = SaveManager.GetUpgrades(vehicleId);
            foreach (var m in TemplateMissions)
            {
                if (m.stageIndex != stageIndex || IsCompleted(stageIndex, vehicleId, m.missionNumber))
                    continue;

                bool done = m.type switch
                {
                    MissionType.Distance         => distanceMeters >= m.targetValue,
                    MissionType.RefuelMinFinish  => stageFinished && runRefuels >= m.targetValue,
                    MissionType.RefuelMaxFinish  => stageFinished && runRefuels <= m.targetValue,
                    MissionType.CarCareerRefuels => upg.careerRefuels >= m.targetValue,
                    MissionType.SpeedTarget      => maxSpeedKmh >= m.targetValue,
                    MissionType.NoCrashDistance  => runCrashes == 0 && distanceMeters >= m.targetValue,
                    MissionType.CoinRun          => runCoins >= m.targetValue,
                    MissionType.GarageVisit      => garageVisited,
                    MissionType.ShopPurchase     => shopBought,
                    MissionType.StageComplete    => stageFinished,
                    _ => false
                };

                if (done)
                    CompleteMission(stageIndex, vehicleId, m);
            }
        }

        private void CompleteMission(int stageIndex, string vehicleId, MissionDef def)
        {
            string key = KeyFor(stageIndex, vehicleId, def.missionNumber);
            if (SaveManager.Data.completedMissions.Contains(key)) return;

            SaveManager.Data.completedMissions.Add(key);
            SaveManager.Data.stats.missionsCompleted++;
            SaveManager.AddCoins(def.coinReward);
            SaveManager.AddXP(def.xpReward);
            SupabaseSyncManager.Instance?.SyncMissionRow(stageIndex, vehicleId, def.missionNumber, def.id, true, def.targetValue);

            UIManager.Instance?.ShowToast($"MISSION DONE: {def.title} (+{def.coinReward})");
            ProceduralAudio.Instance?.PlayCheckpoint();

            // Advance active mission indicator to next incomplete one
            SelectMissionForRun(stageIndex, vehicleId);
        }

        public string GetActiveProgressText(VehicleController v)
        {
            if (ActiveMission == null || v == null) return "";
            var upg = SaveManager.GetUpgrades(ActiveVehicleId);
            string prog = ActiveMission.type switch
            {
                MissionType.Distance => $"{Mathf.FloorToInt(v.MaxDistance)}/{ActiveMission.targetValue:0}m",
                MissionType.RefuelMinFinish => $"{v.RunRefuels}/{ActiveMission.targetValue:0} Refuels + Finish",
                MissionType.RefuelMaxFinish => v.RunRefuels <= ActiveMission.targetValue
                    ? $"{v.RunRefuels}/{ActiveMission.targetValue:0} Refuels (OK)"
                    : $"FAILED ({v.RunRefuels}>{ActiveMission.targetValue:0} Refuels)",
                MissionType.CarCareerRefuels => $"{upg.careerRefuels}/{ActiveMission.targetValue:0} Car Refuels",
                MissionType.SpeedTarget => $"{v.RunMaxSpeedKmh:0}/{ActiveMission.targetValue:0} km/h",
                MissionType.NoCrashDistance => v.RunCrashes == 0
                    ? $"{Mathf.FloorToInt(v.MaxDistance)}/{ActiveMission.targetValue:0}m (Clean)"
                    : "Crashed! Restart for Clean Run",
                MissionType.CoinRun => $"{v.RunCoins / 10}/{(int)(ActiveMission.targetValue / 10)} Coins",
                MissionType.GarageVisit => "Visit Roadside Garage",
                MissionType.ShopPurchase => "Buy Food/Drink at Shop",
                MissionType.StageComplete => $"{Mathf.FloorToInt(v.MaxDistance)}/{GameData.GetWorld(SaveManager.Data.selectedWorld).length:0}m Finish",
                _ => ""
            };
            return $"[{ActiveMission.id}] {ActiveMission.title}: {prog}";
        }
    }
}
