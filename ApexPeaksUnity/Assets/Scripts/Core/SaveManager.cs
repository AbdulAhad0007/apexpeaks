using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApexPeaks
{
    [Serializable]
    public class UpgradeEntry
    {
        public string vehicleId;
        public int engine, suspension, tires, nitro, fuel, brakes;
        public int careerRefuels;
    }

    [Serializable]
    public class PaintEntry
    {
        public string vehicleId;
        public int colorIndex;
    }

    [Serializable]
    public class BestEntry
    {
        public string worldId;
        public int bestMeters;
    }

    [Serializable]
    public class PlayerProfileData
    {
        public string playerName = "Driver";
        public int avatarIndex = 0;
        public int level = 1;
        public int xp = 0;
    }

    [Serializable]
    public class PlayerStatsData
    {
        public float totalDistance = 0f;
        public float totalDriveTime = 0f;
        public float maxSpeedKmh = 0f;
        public int totalCrashes = 0;
        public int missionsCompleted = 0;
        public int totalCoinsEarned = 250;
        public float fuelConsumed = 0f;
        public int refuelsDone = 0;
        public int garageVisits = 0;
        public int shopsVisited = 0;
        public int foodPurchased = 0;
    }

    [Serializable]
    public class SettingsData
    {
        public int graphicsQuality = 2; // 0=Low, 1=Med, 2=High
        public float masterVolume = 1f;
        public float engineVolume = 0.8f;
        public float envVolume = 0.6f;
        public float musicVolume = 0.5f;
        public float steeringSensitivity = 1f;
        public float cameraSensitivity = 1f;
        public bool soundEnabled = true;
        public bool weatherEnabled = true;
        public bool manualTransmission = false;
    }

    [Serializable]
    public class SaveData
    {
        public string playerId = "";
        public int coins = 250;
        public string selectedWorld = "stage_01";
        public string selectedVehicle = "trail_suv";
        public List<string> unlockedWorlds = new List<string> { "stage_01" };
        public List<string> unlockedVehicles = new List<string> { "compact_hatch", "trail_suv" };
        public List<string> completedMissions = new List<string>();
        public List<UpgradeEntry> upgrades = new List<UpgradeEntry>();
        public List<PaintEntry> paints = new List<PaintEntry>();
        public List<BestEntry> bests = new List<BestEntry>();
        public PlayerProfileData profile = new PlayerProfileData();
        public PlayerStatsData stats = new PlayerStatsData();
        public SettingsData settings = new SettingsData();
    }

    public static class SaveManager
    {
        private const string SaveKey = "APEX_PEAKS_UNITY_SAVE_V3";
        public static SaveData Data { get; private set; }

        public static void Load()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try
                {
                    Data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
                    if (Data == null) Data = new SaveData();
                    if (Data.profile == null) Data.profile = new PlayerProfileData();
                    if (Data.stats == null) Data.stats = new PlayerStatsData();
                    if (Data.settings == null) Data.settings = new SettingsData();
                }
                catch { Data = new SaveData(); }
            }
            else
            {
                Data = new SaveData();
            }

            if (string.IsNullOrEmpty(Data.playerId))
            {
                Data.playerId = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
                PlayerPrefs.Save();
            }
        }

        public static void Save(bool syncCloud = true)
        {
            try
            {
                PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
                PlayerPrefs.Save();
                if (syncCloud) SupabaseSyncManager.Instance?.QueueSyncAll();
            }
            catch { }
        }

        public static void Reset()
        {
            string pid = Data != null ? Data.playerId : Guid.NewGuid().ToString("N");
            Data = new SaveData { playerId = pid };
            Save(true);
        }

        public static void AddXP(int amount)
        {
            Data.profile.xp += amount;
            int needed = Data.profile.level * 200;
            while (Data.profile.xp >= needed)
            {
                Data.profile.xp -= needed;
                Data.profile.level++;
                needed = Data.profile.level * 200;
            }
            Save();
        }

        public static void AddCoins(int amount)
        {
            Data.coins += amount;
            if (amount > 0) Data.stats.totalCoinsEarned += amount;
            Save();
        }

        public static UpgradeEntry GetUpgrades(string vehicleId)
        {
            foreach (var u in Data.upgrades)
                if (u.vehicleId == vehicleId) return u;
            var created = new UpgradeEntry { vehicleId = vehicleId };
            Data.upgrades.Add(created);
            return created;
        }

        public static int GetPaintIndex(string vehicleId)
        {
            foreach (var p in Data.paints)
                if (p.vehicleId == vehicleId) return p.colorIndex;
            return -1;
        }

        public static void SetPaintIndex(string vehicleId, int idx)
        {
            foreach (var p in Data.paints)
            {
                if (p.vehicleId == vehicleId) { p.colorIndex = idx; Save(); return; }
            }
            Data.paints.Add(new PaintEntry { vehicleId = vehicleId, colorIndex = idx });
            Save();
        }

        public static int GetBest(string worldId)
        {
            foreach (var b in Data.bests)
                if (b.worldId == worldId) return b.bestMeters;
            return 0;
        }

        public static void SetBestIfHigher(string worldId, int meters)
        {
            foreach (var b in Data.bests)
            {
                if (b.worldId == worldId)
                {
                    if (meters > b.bestMeters) { b.bestMeters = meters; Save(); }
                    return;
                }
            }
            Data.bests.Add(new BestEntry { worldId = worldId, bestMeters = meters });
            Save();
        }
    }
}
