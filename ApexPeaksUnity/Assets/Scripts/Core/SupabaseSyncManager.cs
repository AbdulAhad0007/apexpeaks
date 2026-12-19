using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ApexPeaks
{
    [Serializable]
    public class SupabaseConfigFile
    {
        public string supabaseUrl;
        public string publishableKey;
    }

    public class SupabaseSyncManager : MonoBehaviour
    {
        public static SupabaseSyncManager Instance { get; private set; }

        public string SupabaseUrl { get; private set; }
        public string PublishableKey { get; private set; }
        public bool IsConfigured => !string.IsNullOrEmpty(SupabaseUrl) && !string.IsNullOrEmpty(PublishableKey);
        public string LastStatus { get; private set; } = "Not synced";

        private bool syncPending;
        private float lastSyncTime;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            LoadCredentials();
        }

        private void LoadCredentials()
        {
            // 1. Read .env in project root (Editor / Windows Standalone)
            string envPath = Path.Combine(Directory.GetParent(Application.dataPath)?.FullName ?? ".", ".env");
            if (File.Exists(envPath))
            {
                foreach (var raw in File.ReadAllLines(envPath))
                {
                    string line = raw.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    if (k == "SUPABASE_URL") SupabaseUrl = v;
                    else if (k == "SUPABASE_PUBLISHABLE_KEY") PublishableKey = v;
                }
            }

            // 2. Fallback to Resources/supabase_config.json (Android APK builds)
            if (!IsConfigured)
            {
                var asset = Resources.Load<TextAsset>("supabase_config");
                if (asset != null)
                {
                    var cfg = JsonUtility.FromJson<SupabaseConfigFile>(asset.text);
                    if (cfg != null)
                    {
                        SupabaseUrl = cfg.supabaseUrl;
                        PublishableKey = cfg.publishableKey;
                    }
                }
            }
        }

        private void Update()
        {
            if (syncPending && Time.unscaledTime - lastSyncTime > 2.5f)
            {
                syncPending = false;
                StartCoroutine(SyncAllCoroutine());
            }
        }

        public void QueueSyncAll()
        {
            syncPending = true;
        }

        public void SyncAllNow()
        {
            if (!IsConfigured || SaveManager.Data == null) return;
            syncPending = false;
            StartCoroutine(SyncAllCoroutine());
        }

        public void LogTransaction(string shopType, string itemName, int cost, string worldId)
        {
            if (!IsConfigured || SaveManager.Data == null) return;
            string json = $"{{\"player_id\":\"{Esc(SaveManager.Data.playerId)}\",\"shop_type\":\"{Esc(shopType)}\",\"item_name\":\"{Esc(itemName)}\",\"cost\":{cost},\"world_id\":\"{Esc(worldId)}\"}}";
            StartCoroutine(PostRest("shop_transactions", json, upsert: false));
        }

        public void SyncMissionRow(int stageIndex, string vehicleId, int missionNumber, string missionId, bool completed, float bestVal)
        {
            if (!IsConfigured || SaveManager.Data == null) return;
            string pid = SaveManager.Data.playerId;
            string rowId = $"{pid}:{stageIndex:00}:{vehicleId}:M{missionNumber:00}";
            string json = $"{{\"id\":\"{Esc(rowId)}\",\"player_id\":\"{Esc(pid)}\",\"stage_index\":{stageIndex},\"vehicle_id\":\"{Esc(vehicleId)}\",\"mission_number\":{missionNumber},\"mission_id\":\"{Esc(missionId)}\",\"completed\":{(completed ? "true" : "false")},\"best_value\":{bestVal.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}";
            StartCoroutine(PostRest("mission_progress", json, upsert: true));
        }

        private IEnumerator SyncAllCoroutine()
        {
            lastSyncTime = Time.unscaledTime;
            var d = SaveManager.Data;
            if (!IsConfigured || d == null) yield break;

            var pn = PlayerNeedsManager.Instance;
            string worldsJson = "[" + string.Join(",", d.unlockedWorlds.ConvertAll(w => $"\"{Esc(w)}\"")) + "]";
            string vehsJson = "[" + string.Join(",", d.unlockedVehicles.ConvertAll(v => $"\"{Esc(v)}\"")) + "]";

            string profileJson =
                $"{{\"player_id\":\"{Esc(d.playerId)}\",\"player_name\":\"{Esc(d.profile.playerName)}\",\"avatar_index\":{d.profile.avatarIndex}," +
                $"\"level\":{d.profile.level},\"xp\":{d.profile.xp},\"coins\":{d.coins}," +
                $"\"hunger\":{(pn != null ? pn.hunger : 100f).ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"thirst\":{(pn != null ? pn.thirst : 100f).ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"health\":{(pn != null ? pn.health : 100f).ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"energy\":{(pn != null ? pn.energy : 100f).ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"selected_world\":\"{Esc(d.selectedWorld)}\",\"selected_vehicle\":\"{Esc(d.selectedVehicle)}\"," +
                $"\"unlocked_worlds\":{worldsJson},\"unlocked_vehicles\":{vehsJson}}}";
            yield return PostRest("player_profiles", profileJson, true);

            var s = d.stats;
            string statsJson =
                $"{{\"player_id\":\"{Esc(d.playerId)}\",\"total_distance\":{s.totalDistance.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"total_drive_time\":{s.totalDriveTime.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"max_speed_kmh\":{s.maxSpeedKmh.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"total_crashes\":{s.totalCrashes},\"missions_completed\":{s.missionsCompleted},\"total_coins_earned\":{s.totalCoinsEarned}," +
                $"\"fuel_consumed\":{s.fuelConsumed.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"refuels_done\":{s.refuelsDone},\"garage_visits\":{s.garageVisits},\"shops_visited\":{s.shopsVisited},\"food_purchased\":{s.foodPurchased}}}";
            yield return PostRest("player_statistics", statsJson, true);

            var st = d.settings;
            string settingsJson =
                $"{{\"player_id\":\"{Esc(d.playerId)}\",\"graphics_quality\":{st.graphicsQuality}," +
                $"\"master_volume\":{st.masterVolume.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"engine_volume\":{st.engineVolume.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"env_volume\":{st.envVolume.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"music_volume\":{st.musicVolume.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"steering_sensitivity\":{st.steeringSensitivity.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"camera_sensitivity\":{st.cameraSensitivity.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                $"\"sound_enabled\":{(st.soundEnabled ? "true" : "false")},\"weather_enabled\":{(st.weatherEnabled ? "true" : "false")}," +
                $"\"manual_transmission\":{(st.manualTransmission ? "true" : "false")}}}";
            yield return PostRest("player_settings", settingsJson, true);

            foreach (var u in d.upgrades)
            {
                int paintIdx = SaveManager.GetPaintIndex(u.vehicleId);
                string vid = $"{d.playerId}:{u.vehicleId}";
                string vJson =
                    $"{{\"id\":\"{Esc(vid)}\",\"player_id\":\"{Esc(d.playerId)}\",\"vehicle_id\":\"{Esc(u.vehicleId)}\"," +
                    $"\"paint_index\":{paintIdx},\"engine_lvl\":{u.engine},\"suspension_lvl\":{u.suspension}," +
                    $"\"tires_lvl\":{u.tires},\"brakes_lvl\":{u.brakes},\"nitro_lvl\":{u.nitro},\"fuel_lvl\":{u.fuel}}}";
                yield return PostRest("vehicle_progress", vJson, true);
            }
        }

        private IEnumerator PostRest(string table, string jsonBody, bool upsert)
        {
            string url = $"{SupabaseUrl.TrimEnd('/')}/rest/v1/{table}";
            using (var req = new UnityWebRequest(url, "POST"))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("apikey", PublishableKey);
                if (upsert) req.SetRequestHeader("Prefer", "resolution=merge-duplicates,return=minimal");
                else req.SetRequestHeader("Prefer", "return=minimal");

                yield return req.SendWebRequest();
                LastStatus = req.result == UnityWebRequest.Result.Success
                    ? "Synced to Supabase"
                    : $"Cloud note ({table}): {req.responseCode}";
            }
        }

        private static string Esc(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
