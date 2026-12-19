using UnityEngine;

namespace ApexPeaks
{
    public enum GameMode { Splash, Home, Worlds, Garage, Missions, Profile, Stats, Settings, Playing, Paused, Result }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameMode Mode { get; private set; } = GameMode.Splash;
        public WorldDef CurrentWorld { get; private set; }
        public VehicleDef CurrentVehicle { get; private set; }

        public TerrainGenerator terrain;
        public WeatherSystem weather;
        public NPCManager npcManager;
        public TrafficManager trafficManager;
        public VehicleController vehicle;
        public PlayerCharacterController playerChar;
        public CameraFollow camFollow;
        public ThirdPersonCamera thirdPersonCam;
        public Light sunLight;
        public bool isPlayerDriving = true;

        private float showcaseYaw = 35f;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            SaveManager.Load();
        }

        public void Boot()
        {
            QualityManager.Instance?.ApplyPreset(SaveManager.Data.settings.graphicsQuality);
            ProceduralAudio.Instance?.SetMuted(!SaveManager.Data.settings.soundEnabled);
            if (thirdPersonCam != null)
            {
                thirdPersonCam.sensitivity = SaveManager.Data.settings.cameraSensitivity;
                thirdPersonCam.distanceScale = 1f;
            }

            CurrentWorld = GameData.GetWorld(SaveManager.Data.selectedWorld);
            CurrentVehicle = GameData.GetVehicle(SaveManager.Data.selectedVehicle);
            ApplyWorld(CurrentWorld);
            ApplyVehicleShowcase(CurrentVehicle);
            ShowSplash();
        }

        private void Update()
        {
            if (Mode == GameMode.Playing)
            {
                ProceduralAudio.Instance?.UpdateEngine(vehicle.RpmRatio, isPlayerDriving, vehicle.IsNitroActive);
                Vector3 activePos = isPlayerDriving ? vehicle.transform.position : playerChar.transform.position;
                weather?.Follow(activePos);
                npcManager?.UpdateNPCs(activePos.x, Time.deltaTime);
                trafficManager?.UpdateTraffic(activePos, Time.deltaTime);
                WorldInteractionManager.Instance?.UpdatePlayerPosition(activePos);

                if (sunLight != null)
                    sunLight.transform.position = activePos + new Vector3(25f, 45f, -28f);

                if (Input.GetKeyDown(KeyCode.C)) thirdPersonCam?.CycleMode();
                if (Input.GetKeyDown(KeyCode.F)) ToggleEnterExitVehicle();
                if (Input.GetKeyDown(KeyCode.E)) InteractWithActiveZone();
                if (Input.GetKeyDown(KeyCode.R)) StartRun();
                if (Input.GetKeyDown(KeyCode.Escape)) PauseRun();
            }
            else
            {
                ProceduralAudio.Instance?.UpdateEngine(0f, false, false);
                showcaseYaw += 20f * Time.deltaTime;
                float gy = CurrentWorld != null ? CurrentWorld.GetRoadElevation(0f) : 0f;
                vehicle?.SetShowcasePose(gy, showcaseYaw);
                if (thirdPersonCam != null)
                {
                    thirdPersonCam.showcaseMode = true;
                    thirdPersonCam.showcaseY = gy;
                    thirdPersonCam.isGarage = (Mode == GameMode.Garage);
                }
            }
        }

        public void InteractWithActiveZone()
        {
            var zone = WorldInteractionManager.Instance?.ActiveZone;
            if (zone == null) return;
            vehicle.SetActive(false);
            if (playerChar != null) playerChar.isActive = false;
            Time.timeScale = 0f;
            UIManager.Instance?.OpenShopModal(zone);
        }

        public void CloseShopModal()
        {
            Time.timeScale = 1f;
            if (isPlayerDriving) vehicle.SetActive(true);
            else if (playerChar != null) playerChar.isActive = true;
            UIManager.Instance?.CloseShopModal();
        }

        public void ToggleEnterExitVehicle()
        {
            if (playerChar == null || vehicle == null) return;
            if (isPlayerDriving)
            {
                isPlayerDriving = false;
                vehicle.SetActive(false);
                playerChar.SpawnOutsideVehicle(vehicle.transform.position, vehicle.transform.right);
                if (thirdPersonCam != null)
                {
                    thirdPersonCam.isDriving = false;
                    thirdPersonCam.characterTarget = playerChar.transform;
                }
                UIManager.Instance?.ShowToast("ON FOOT • WALK TO SHOPS OR PRESS F");
            }
            else if (Vector3.Distance(playerChar.transform.position, vehicle.transform.position) < 6.0f)
            {
                isPlayerDriving = true;
                playerChar.HideInsideVehicle();
                vehicle.SetActive(true);
                if (thirdPersonCam != null)
                {
                    thirdPersonCam.isDriving = true;
                    thirdPersonCam.vehicleTarget = vehicle.transform;
                }
                UIManager.Instance?.ShowToast("ENTERED VEHICLE");
            }
            else
            {
                UIManager.Instance?.ShowToast("WALK CLOSER TO VEHICLE");
            }
        }

        public void ShowSplash()
        {
            Mode = GameMode.Splash;
            UIManager.Instance?.ShowScreen(GameMode.Splash);
        }

        public void ShowHome()
        {
            Time.timeScale = 1f;
            Mode = GameMode.Home;
            CurrentWorld = GameData.GetWorld(SaveManager.Data.selectedWorld);
            CurrentVehicle = GameData.GetVehicle(SaveManager.Data.selectedVehicle);
            ApplyWorld(CurrentWorld);
            ApplyVehicleShowcase(CurrentVehicle);
            playerChar?.HideInsideVehicle();
            UIManager.Instance?.ShowScreen(GameMode.Home);
        }

        public void ShowWorlds()   { Mode = GameMode.Worlds;   UIManager.Instance?.ShowScreen(GameMode.Worlds); }
        public void ShowGarage()   { Mode = GameMode.Garage;   UIManager.Instance?.ShowScreen(GameMode.Garage); }
        public void ShowMissions() { Mode = GameMode.Missions; UIManager.Instance?.ShowScreen(GameMode.Missions); }
        public void ShowProfile()  { Mode = GameMode.Profile;  UIManager.Instance?.ShowScreen(GameMode.Profile); }
        public void ShowStats()    { Mode = GameMode.Stats;    UIManager.Instance?.ShowScreen(GameMode.Stats); }
        public void ShowSettings() { Mode = GameMode.Settings; UIManager.Instance?.ShowScreen(GameMode.Settings); }

        public void StartRun(int preferredMission = 0)
        {
            Time.timeScale = 1f;
            Mode = GameMode.Playing;
            CurrentWorld = GameData.GetWorld(SaveManager.Data.selectedWorld);
            CurrentVehicle = GameData.GetVehicle(SaveManager.Data.selectedVehicle);

            ApplyWorld(CurrentWorld);
            var upg = SaveManager.GetUpgrades(CurrentVehicle.id);
            var stats = GameData.ComputeEffectiveStats(CurrentVehicle, upg.engine, upg.suspension, upg.tires, upg.brakes, upg.nitro, upg.fuel);
            bool hasCustomPaint = SaveManager.GetPaintIndex(CurrentVehicle.id) >= 0;
            vehicle.Initialize(CurrentVehicle, stats, CurrentWorld, terrain, GetActiveColor(CurrentVehicle), hasCustomPaint);
            MissionManager.Instance?.SelectMissionForRun(CurrentWorld.stageNumber, CurrentVehicle.id, preferredMission);

            isPlayerDriving = true;
            playerChar?.Initialize(CurrentWorld);
            if (thirdPersonCam != null)
            {
                thirdPersonCam.showcaseMode = false;
                thirdPersonCam.isDriving = true;
                thirdPersonCam.vehicleTarget = vehicle.transform;
            }

            UIManager.Instance?.ShowScreen(GameMode.Playing);
            if (MissionManager.Instance?.ActiveMission != null)
                UIManager.Instance?.ShowToast($"MISSION: {MissionManager.Instance.ActiveMission.title}");
        }

        public void PauseRun()
        {
            if (Mode != GameMode.Playing) return;
            Mode = GameMode.Paused;
            vehicle.SetActive(false);
            if (playerChar != null) playerChar.isActive = false;
            Time.timeScale = 0f;
            UIManager.Instance?.ShowPause(true);
        }

        public void ResumeRun()
        {
            if (Mode != GameMode.Paused) return;
            Time.timeScale = 1f;
            Mode = GameMode.Playing;
            if (isPlayerDriving) vehicle.SetActive(true);
            else if (playerChar != null) playerChar.isActive = true;
            UIManager.Instance?.ShowPause(false);
        }

        public void FinishRun(string reason)
        {
            if (Mode == GameMode.Result) return;
            Time.timeScale = 1f;
            Mode = GameMode.Result;
            vehicle.SetActive(false);
            playerChar?.HideInsideVehicle();

            int dist = Mathf.Max(0, Mathf.FloorToInt(vehicle.MaxDistance));
            SaveManager.SetBestIfHigher(CurrentWorld.id, dist);

            int bonus = 0;
            string tag = "RUN ENDED", title = "TRY AGAIN";
            if (reason == "finish")
            {
                bonus = 250; tag = "STAGE COMPLETE!"; title = "PEAK CONQUERED";
                ProceduralAudio.Instance?.PlayCheckpoint();
                SaveManager.AddXP(120);
                // Auto-unlock next stage
                int nextIdx = CurrentWorld.stageNumber;
                if (nextIdx < GameData.Worlds.Length)
                {
                    string nextId = GameData.Worlds[nextIdx].id;
                    if (!SaveManager.Data.unlockedWorlds.Contains(nextId))
                        SaveManager.Data.unlockedWorlds.Add(nextId);
                }
            }
            else if (reason == "flip")
            {
                tag = "CRASHED"; title = "VEHICLE DAMAGED";
                SaveManager.Data.stats.totalCrashes++;
                ProceduralAudio.Instance?.PlayCrash();
            }
            else if (reason == "fuel")
            {
                tag = "EMPTY TANK"; title = "OUT OF FUEL";
            }

            SaveManager.AddCoins(vehicle.RunCoins + bonus);
            SaveManager.AddXP(Mathf.Max(10, dist / 20));
            SaveManager.Save();

            UIManager.Instance?.ShowResult(tag, title, dist, vehicle.RunCoins, bonus);
        }

        public void ApplyWorld(WorldDef w)
        {
            terrain.BuildWorld(w);
            weather?.Configure(w.weather, SaveManager.Data.settings.weatherEnabled);
            npcManager?.Initialize(w);
            trafficManager?.Initialize(w);
            if (sunLight != null)
            {
                sunLight.color = w.sunColor;
                sunLight.intensity = w.sunIntensity;
            }
        }

        public void ApplyVehicleShowcase(VehicleDef v)
        {
            var builder = vehicle.GetComponent<VehicleBuilder>();
            if (builder == null) builder = vehicle.gameObject.AddComponent<VehicleBuilder>();
            vehicle.builder = builder;
            bool hasCustomPaint = SaveManager.GetPaintIndex(v.id) >= 0;
            builder.Build(v, GetActiveColor(v), hasCustomPaint);
        }

        public static Color GetActiveColor(VehicleDef v)
        {
            int idx = SaveManager.GetPaintIndex(v.id);
            if (idx >= 0 && idx < GameData.PaintColors.Length)
                return GameData.PaintColors[idx];
            return v.defaultColor;
        }
    }
}
