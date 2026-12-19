using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ApexPeaks
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        private Canvas canvas;
        private Font font;
        private Sprite roundedSprite;
        private Sprite circleSprite;

        private GameObject splashPanel, homePanel, worldsPanel, garagePanel, missionsPanel, profilePanel, statsPanel, settingsPanel;
        private GameObject hudPanel, drivingControlsPanel, walkControlsPanel, shopModal, pausePanel, resultPanel, resetConfirmModal, briefingModal;

        private Image splashFill;
        private float splashTimer;

        private Text coinsText, homeSubText, homeProfileText;
        private Text hudDistText, hudBestText, hudCoinsText, hudSpeedText, hudGearText, hudWorldText, hudNeedsText, hudMissionText, toastText;
        private Image fuelFill, nitroFill, rpmFill, healthFill, progFill;
        private Button interactBtn;
        private Text interactBtnText;

        private Text resTagText, resTitleText, resDistText, resCoinsText, resBonusText;

        private float toastTimer;
        private int garageIdx;
        private int missionStagePage = 1;
        private int worldPage = 0;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            roundedSprite = CreateRoundedSprite(64, 16);
            circleSprite = CreateRoundedSprite(64, 32);
            BuildUI();
        }

        private static Sprite CreateRoundedSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            var cols = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = x < radius ? radius - x : (x >= size - radius ? x - (size - 1 - radius) : 0);
                    int dy = y < radius ? radius - y : (y >= size - radius ? y - (size - 1 - radius) : 0);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    byte alpha = dist <= radius ? (byte)255 : (byte)(dist < radius + 1.5f ? 120 : 0);
                    cols[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            tex.SetPixels32(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        private void Update()
        {
            if (GameManager.Instance == null) return;

            if (GameManager.Instance.Mode == GameMode.Splash)
            {
                splashTimer += Time.unscaledDeltaTime;
                float pct = Mathf.Clamp01(splashTimer / 1.6f);
                if (splashFill != null) splashFill.fillAmount = pct;
                if (pct >= 1f) GameManager.Instance.ShowHome();
                return;
            }

            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastText != null) toastText.gameObject.SetActive(false);
            }

            if (GameManager.Instance.Mode == GameMode.Playing)
            {
                var v = GameManager.Instance.vehicle;
                var w = GameManager.Instance.CurrentWorld;
                if (v == null || w == null) return;

                bool driving = GameManager.Instance.isPlayerDriving;
                if (drivingControlsPanel != null) drivingControlsPanel.SetActive(driving);
                if (walkControlsPanel != null) walkControlsPanel.SetActive(!driving);

                hudDistText.text = $"{Mathf.Max(0, Mathf.FloorToInt(v.DistanceX))}m";
                hudBestText.text = $"BEST {SaveManager.GetBest(w.id)}m";
                hudCoinsText.text = $"● {SaveManager.Data.coins + v.RunCoins}";
                hudWorldText.text = $"{w.badge}: {w.name} • {w.weatherLabel}";
                hudSpeedText.text = $"{Mathf.RoundToInt(Mathf.Abs(v.SpeedX) * 3.2f)}";
                hudGearText.text = v.GearDisplay;

                if (hudMissionText != null && MissionManager.Instance != null)
                    hudMissionText.text = MissionManager.Instance.GetActiveProgressText(v);

                if (PlayerNeedsManager.Instance != null)
                {
                    var pn = PlayerNeedsManager.Instance;
                    hudNeedsText.text = $"FOOD {Mathf.RoundToInt(pn.hunger)}%  •  WATER {Mathf.RoundToInt(pn.thirst)}%  •  ENERGY {Mathf.RoundToInt(pn.energy)}%";
                }

                fuelFill.fillAmount = Mathf.Clamp01(v.Fuel / Mathf.Max(1f, v.FuelMax));
                nitroFill.fillAmount = Mathf.Clamp01(v.Nitro / 100f);
                rpmFill.fillAmount = Mathf.Clamp01(v.RpmRatio);
                healthFill.fillAmount = Mathf.Clamp01(v.Health / 100f);
                progFill.fillAmount = Mathf.Clamp01(v.DistanceX / Mathf.Max(1f, w.length));

                var zone = WorldInteractionManager.Instance?.ActiveZone;
                if (interactBtn != null)
                {
                    interactBtn.gameObject.SetActive(zone != null);
                    if (zone != null && interactBtnText != null)
                        interactBtnText.text = $"ENTER {zone.title} (E)";
                }
            }
        }

        public void ShowToast(string msg)
        {
            if (toastText == null) return;
            toastText.text = msg;
            toastText.gameObject.SetActive(true);
            toastTimer = 2.0f;
        }

        public void ShowPause(bool show) => pausePanel.SetActive(show);

        public void ShowResult(string tag, string title, int dist, int coins, int bonus)
        {
            hudPanel.SetActive(false);
            resultPanel.SetActive(true);
            resTagText.text = tag;
            resTitleText.text = title;
            resDistText.text = $"DISTANCE\n{dist}m";
            resCoinsText.text = $"COINS\n+{coins}";
            resBonusText.text = $"BONUS\n+{bonus}";
        }

        public void OpenLevelBriefing()
        {
            briefingModal.SetActive(true);
            ClearChildren(briefingModal.transform);

            var w = GameData.GetWorld(SaveManager.Data.selectedWorld);
            var v = GameData.GetVehicle(SaveManager.Data.selectedVehicle);

            var card = MakeCard(briefingModal.transform, "BriefingCard", new Color(0.05f, 0.08f, 0.14f, 0.96f), new Color(0.97f, 0.45f, 0.09f, 0.7f));
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.12f, 0.08f), new Vector2(0.88f, 0.92f));

            var title = MakeText(card.transform, $"{w.badge}: {w.name}  •  {v.name}", 26, TextAnchor.MiddleCenter, Color.white);
            SetRect(title.rectTransform, new Vector2(0.05f, 0.87f), new Vector2(0.95f, 0.96f));

            int doneCnt = MissionManager.Instance != null ? MissionManager.Instance.CountCompletedForVehicle(w.stageNumber, v.id) : 0;
            var sub = MakeText(card.transform, $"SELECT MISSION FOR THIS CAR ({doneCnt}/10 COMPLETED)", 16, TextAnchor.MiddleCenter, new Color(0.98f, 0.62f, 0.22f));
            SetRect(sub.rectTransform, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.87f));

            var list = MissionManager.Instance != null ? MissionManager.Instance.GetMissionsForStage(w.stageNumber) : new List<MissionDef>();
            for (int i = 0; i < list.Count && i < 10; i++)
            {
                var m = list[i];
                bool done = MissionManager.Instance.IsCompleted(w.stageNumber, v.id, m.missionNumber);
                int col = i % 2;
                int row = i / 2;
                float x0 = 0.04f + col * 0.47f;
                float y1 = 0.78f - row * 0.122f;

                Color btnBg = done ? new Color(0.09f, 0.34f, 0.19f, 0.95f) : new Color(0.10f, 0.15f, 0.24f, 0.95f);
                string status = done ? "DONE" : $"+{m.coinReward}";
                var captured = m;
                MakeButton(card.transform, $"M{m.missionNumber:00}: {m.title} — {m.description.Replace(w.name + ": ", "")} [{status}]", btnBg,
                    new Vector2(x0, y1 - 0.105f), new Vector2(x0 + 0.45f, y1), () =>
                    {
                        ProceduralAudio.Instance?.PlayClick();
                        briefingModal.SetActive(false);
                        GameManager.Instance.StartRun(captured.missionNumber);
                    }, 13);
            }

            MakeButton(card.transform, "BACK", new Color(0.20f, 0.26f, 0.36f), new Vector2(0.18f, 0.04f), new Vector2(0.42f, 0.13f),
                () => briefingModal.SetActive(false), 16);
            MakeButton(card.transform, "START NEXT MISSION ▶", new Color(0.97f, 0.45f, 0.09f), new Vector2(0.46f, 0.04f), new Vector2(0.82f, 0.13f), () =>
            {
                ProceduralAudio.Instance?.PlayClick();
                briefingModal.SetActive(false);
                GameManager.Instance.StartRun(0);
            }, 18);
        }

        public void OpenShopModal(WorldZone zone)
        {
            shopModal.SetActive(true);
            ClearChildren(shopModal.transform);

            var card = MakeCard(shopModal.transform, "ShopCard", new Color(0.06f, 0.09f, 0.14f, 0.96f), new Color(0.97f, 0.45f, 0.09f, 0.6f));
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.18f, 0.10f), new Vector2(0.82f, 0.90f));

            var title = MakeText(card.transform, zone.title, 30, TextAnchor.MiddleCenter, new Color(0.98f, 0.56f, 0.12f));
            SetRect(title.rectTransform, new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.96f));

            var bal = MakeText(card.transform, $"Balance: {SaveManager.Data.coins} Coins", 18, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.1f));
            SetRect(bal.rectTransform, new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.84f));

            var items = new List<ShopItem>();
            foreach (var it in ShopManager.Catalog)
                if (it.shopType == zone.shopType) items.Add(it);

            for (int i = 0; i < items.Count && i < 6; i++)
            {
                var item = items[i];
                float y1 = 0.72f - i * 0.105f;
                string desc = item.name;
                if (item.hungerRestore > 0) desc += $"  (+{item.hungerRestore:0} Food)";
                if (item.thirstRestore > 0) desc += $"  (+{item.thirstRestore:0} Water)";
                if (item.energyRestore > 0) desc += $"  (+{item.energyRestore:0} Energy)";

                var lbl = MakeText(card.transform, desc, 18, TextAnchor.MiddleLeft, Color.white);
                SetRect(lbl.rectTransform, new Vector2(0.06f, y1 - 0.08f), new Vector2(0.66f, y1));

                var captured = item;
                MakeButton(card.transform, $"BUY • {item.cost}", new Color(0.14f, 0.62f, 0.34f),
                    new Vector2(0.68f, y1 - 0.075f), new Vector2(0.94f, y1 - 0.005f), () =>
                    {
                        if (ShopManager.Instance.PurchaseItem(captured))
                        {
                            if (captured.shopType == ShopType.PetrolStation) GameManager.Instance.vehicle.RefillFuel();
                            else if (captured.shopType == ShopType.Garage) GameManager.Instance.vehicle.RepairVehicle();
                            else GameManager.Instance.vehicle.MarkShopPurchased();
                            bal.text = $"Balance: {SaveManager.Data.coins} Coins";
                        }
                    });
            }

            MakeButton(card.transform, "CLOSE", new Color(0.70f, 0.18f, 0.18f),
                new Vector2(0.32f, 0.04f), new Vector2(0.68f, 0.13f), () => GameManager.Instance.CloseShopModal());
        }

        public void CloseShopModal() => shopModal.SetActive(false);

        public void ShowScreen(GameMode mode)
        {
            splashPanel.SetActive(mode == GameMode.Splash);
            homePanel.SetActive(mode == GameMode.Home);
            worldsPanel.SetActive(mode == GameMode.Worlds);
            garagePanel.SetActive(mode == GameMode.Garage);
            missionsPanel.SetActive(mode == GameMode.Missions);
            profilePanel.SetActive(mode == GameMode.Profile);
            statsPanel.SetActive(mode == GameMode.Stats);
            settingsPanel.SetActive(mode == GameMode.Settings);
            hudPanel.SetActive(mode == GameMode.Playing);
            shopModal.SetActive(false);
            briefingModal.SetActive(false);
            pausePanel.SetActive(false);
            resultPanel.SetActive(false);
            if (resetConfirmModal != null) resetConfirmModal.SetActive(false);

            coinsText.gameObject.SetActive(mode != GameMode.Splash && mode != GameMode.Playing);
            coinsText.text = $"● {SaveManager.Data.coins} COINS";

            if (mode == GameMode.Splash)
            {
                splashTimer = 0f;
            }
            else if (mode == GameMode.Home)
            {
                var w = GameData.GetWorld(SaveManager.Data.selectedWorld);
                var v = GameData.GetVehicle(SaveManager.Data.selectedVehicle);
                int done = MissionManager.Instance != null ? MissionManager.Instance.CountCompletedForVehicle(w.stageNumber, v.id) : 0;
                homeSubText.text = $"{w.badge}: {w.name}  •  {v.name}  ({done}/10 Missions)";
                homeProfileText.text = $"{SaveManager.Data.profile.playerName}  •  Lv {SaveManager.Data.profile.level} ({SaveManager.Data.profile.xp} XP)";
            }
            else if (mode == GameMode.Worlds) RebuildWorlds();
            else if (mode == GameMode.Garage) RebuildGarage();
            else if (mode == GameMode.Missions) RebuildMissions();
            else if (mode == GameMode.Profile) RebuildProfile();
            else if (mode == GameMode.Stats) RebuildStats();
            else if (mode == GameMode.Settings) RebuildSettings();
        }

        private void BuildUI()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var cgo = new GameObject("Canvas");
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();

            // SPLASH
            splashPanel = MakePanel(cgo.transform, "SplashPanel", new Color(0.03f, 0.05f, 0.10f, 0.96f));
            var cat = GameAssetCatalog.Load();
            if (cat != null && cat.logoTexture != null)
            {
                var logoGo = new GameObject("Logo");
                logoGo.transform.SetParent(splashPanel.transform, false);
                var raw = logoGo.AddComponent<RawImage>();
                raw.texture = cat.logoTexture;
                SetRect(logoGo.GetComponent<RectTransform>(), new Vector2(0.36f, 0.66f), new Vector2(0.64f, 0.88f));
            }
            var spLogo = MakeText(splashPanel.transform, "APEX PEAKS", 68, TextAnchor.MiddleCenter, Color.white);
            SetRect(spLogo.rectTransform, new Vector2(0.1f, 0.44f), new Vector2(0.9f, 0.66f));
            var spTag = MakeText(splashPanel.transform, "OPEN WORLD DRIVING & LIFE SIMULATOR", 20, TextAnchor.MiddleCenter, new Color(0.98f, 0.56f, 0.12f));
            SetRect(spTag.rectTransform, new Vector2(0.15f, 0.39f), new Vector2(0.85f, 0.46f));
            splashFill = MakeBar(splashPanel.transform, new Vector2(0.30f, 0.27f), new Vector2(0.70f, 0.30f), new Color(0.98f, 0.50f, 0.10f));
            MakeButton(splashPanel.transform, "TAP TO CONTINUE", new Color(0.12f, 0.18f, 0.28f), new Vector2(0.38f, 0.13f), new Vector2(0.62f, 0.22f), () => GameManager.Instance.ShowHome());

            // Shared Coins badge
            coinsText = MakeText(cgo.transform, "● 250 COINS", 20, TextAnchor.UpperRight, new Color(1f, 0.84f, 0.1f));
            SetRect(coinsText.rectTransform, new Vector2(0.72f, 0.91f), new Vector2(0.97f, 0.97f));

            // HOME
            homePanel = MakePanel(cgo.transform, "HomePanel", new Color(0.02f, 0.04f, 0.08f, 0.20f));
            var profPill = MakeCard(homePanel.transform, "ProfilePill", new Color(0.05f, 0.08f, 0.14f, 0.80f), new Color(1, 1, 1, 0.15f));
            SetRect(profPill.GetComponent<RectTransform>(), new Vector2(0.03f, 0.90f), new Vector2(0.45f, 0.97f));
            homeProfileText = MakeText(profPill.transform, "Driver • Lv 1", 17, TextAnchor.MiddleLeft, Color.white);
            SetRect(homeProfileText.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));

            var title = MakeText(homePanel.transform, "APEX PEAKS", 62, TextAnchor.MiddleLeft, Color.white);
            SetRect(title.rectTransform, new Vector2(0.04f, 0.68f), new Vector2(0.62f, 0.86f));
            homeSubText = MakeText(homePanel.transform, "STAGE 01 • Trail SUV", 20, TextAnchor.MiddleLeft, new Color(0.98f, 0.68f, 0.26f));
            SetRect(homeSubText.rectTransform, new Vector2(0.04f, 0.60f), new Vector2(0.68f, 0.68f));

            MakeButton(homePanel.transform, "PLAY / SELECT MISSION", new Color(0.97f, 0.45f, 0.09f), new Vector2(0.04f, 0.22f), new Vector2(0.36f, 0.34f), () =>
            {
                ProceduralAudio.Instance?.PlayClick();
                OpenLevelBriefing();
            }, 19);
            MakeButton(homePanel.transform, "WORLD MAP (20)", new Color(0.09f, 0.14f, 0.23f, 0.92f), new Vector2(0.04f, 0.12f), new Vector2(0.22f, 0.20f), () => { ProceduralAudio.Instance?.PlayClick(); GameManager.Instance.ShowWorlds(); });
            MakeButton(homePanel.transform, "GARAGE (20 CARS)", new Color(0.09f, 0.14f, 0.23f, 0.92f), new Vector2(0.23f, 0.12f), new Vector2(0.41f, 0.20f), () =>
            {
                ProceduralAudio.Instance?.PlayClick();
                garageIdx = System.Array.FindIndex(GameData.Vehicles, x => x.id == SaveManager.Data.selectedVehicle);
                if (garageIdx < 0) garageIdx = 0;
                GameManager.Instance.ShowGarage();
            });
            MakeButton(homePanel.transform, "MISSIONS (200)", new Color(0.09f, 0.14f, 0.23f, 0.92f), new Vector2(0.42f, 0.12f), new Vector2(0.60f, 0.20f), () => { ProceduralAudio.Instance?.PlayClick(); GameManager.Instance.ShowMissions(); });
            MakeButton(homePanel.transform, "PROFILE", new Color(0.09f, 0.14f, 0.23f, 0.92f), new Vector2(0.04f, 0.03f), new Vector2(0.22f, 0.105f), () => { ProceduralAudio.Instance?.PlayClick(); GameManager.Instance.ShowProfile(); });
            MakeButton(homePanel.transform, "STATISTICS", new Color(0.09f, 0.14f, 0.23f, 0.92f), new Vector2(0.23f, 0.03f), new Vector2(0.41f, 0.105f), () => { ProceduralAudio.Instance?.PlayClick(); GameManager.Instance.ShowStats(); });
            MakeButton(homePanel.transform, "SETTINGS", new Color(0.09f, 0.14f, 0.23f, 0.92f), new Vector2(0.42f, 0.03f), new Vector2(0.60f, 0.105f), () => { ProceduralAudio.Instance?.PlayClick(); GameManager.Instance.ShowSettings(); });

            // SUB SCREENS
            worldsPanel = MakePanel(cgo.transform, "WorldsPanel", new Color(0.03f, 0.05f, 0.10f, 0.90f));
            garagePanel = MakePanel(cgo.transform, "GaragePanel", new Color(0.03f, 0.05f, 0.10f, 0.25f));
            missionsPanel = MakePanel(cgo.transform, "MissionsPanel", new Color(0.03f, 0.05f, 0.10f, 0.92f));
            profilePanel = MakePanel(cgo.transform, "ProfilePanel", new Color(0.03f, 0.05f, 0.10f, 0.92f));
            statsPanel = MakePanel(cgo.transform, "StatsPanel", new Color(0.03f, 0.05f, 0.10f, 0.92f));
            settingsPanel = MakePanel(cgo.transform, "SettingsPanel", new Color(0.03f, 0.05f, 0.10f, 0.92f));

            BuildHUD(cgo.transform);

            briefingModal = MakePanel(cgo.transform, "BriefingModal", new Color(0.01f, 0.02f, 0.05f, 0.86f));
            shopModal = MakePanel(cgo.transform, "ShopModal", new Color(0.01f, 0.02f, 0.05f, 0.86f));
            toastText = MakeText(cgo.transform, "", 22, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.1f));
            SetRect(toastText.rectTransform, new Vector2(0.20f, 0.72f), new Vector2(0.80f, 0.79f));
            toastText.gameObject.SetActive(false);

            pausePanel = MakePanel(cgo.transform, "PausePanel", new Color(0.02f, 0.04f, 0.08f, 0.86f));
            var pt = MakeText(pausePanel.transform, "PAUSED", 44, TextAnchor.MiddleCenter, Color.white);
            SetRect(pt.rectTransform, new Vector2(0.3f, 0.68f), new Vector2(0.7f, 0.80f));
            MakeButton(pausePanel.transform, "RESUME", new Color(0.97f, 0.45f, 0.09f), new Vector2(0.36f, 0.52f), new Vector2(0.64f, 0.62f), () => GameManager.Instance.ResumeRun());
            MakeButton(pausePanel.transform, "RESTART", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.36f, 0.39f), new Vector2(0.64f, 0.49f), () => { Time.timeScale = 1f; GameManager.Instance.StartRun(); });
            MakeButton(pausePanel.transform, "SETTINGS", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.36f, 0.26f), new Vector2(0.64f, 0.36f), () => { Time.timeScale = 1f; GameManager.Instance.ShowSettings(); });
            MakeButton(pausePanel.transform, "MAIN MENU", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.36f, 0.13f), new Vector2(0.64f, 0.23f), () => { Time.timeScale = 1f; GameManager.Instance.ShowHome(); });

            resultPanel = MakePanel(cgo.transform, "ResultPanel", new Color(0.02f, 0.04f, 0.08f, 0.90f));
            resTagText = MakeText(resultPanel.transform, "RUN COMPLETE", 20, TextAnchor.MiddleCenter, new Color(0.97f, 0.45f, 0.09f));
            SetRect(resTagText.rectTransform, new Vector2(0.25f, 0.76f), new Vector2(0.75f, 0.82f));
            resTitleText = MakeText(resultPanel.transform, "FINISH!", 44, TextAnchor.MiddleCenter, Color.white);
            SetRect(resTitleText.rectTransform, new Vector2(0.2f, 0.65f), new Vector2(0.8f, 0.76f));
            resDistText = MakeText(resultPanel.transform, "0m", 22, TextAnchor.MiddleCenter, Color.white);
            SetRect(resDistText.rectTransform, new Vector2(0.2f, 0.48f), new Vector2(0.4f, 0.62f));
            resCoinsText = MakeText(resultPanel.transform, "+0", 22, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.1f));
            SetRect(resCoinsText.rectTransform, new Vector2(0.4f, 0.48f), new Vector2(0.6f, 0.62f));
            resBonusText = MakeText(resultPanel.transform, "+0", 22, TextAnchor.MiddleCenter, new Color(0.22f, 0.74f, 0.97f));
            SetRect(resBonusText.rectTransform, new Vector2(0.6f, 0.48f), new Vector2(0.8f, 0.62f));
            MakeButton(resultPanel.transform, "DRIVE AGAIN", new Color(0.97f, 0.45f, 0.09f), new Vector2(0.35f, 0.34f), new Vector2(0.65f, 0.44f), () => GameManager.Instance.StartRun());
            MakeButton(resultPanel.transform, "GARAGE", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.35f, 0.22f), new Vector2(0.65f, 0.31f), () => GameManager.Instance.ShowGarage());
            MakeButton(resultPanel.transform, "HOME", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.35f, 0.10f), new Vector2(0.65f, 0.19f), () => GameManager.Instance.ShowHome());
        }

        private void BuildHUD(Transform root)
        {
            hudPanel = MakePanel(root, "HudPanel", new Color(0, 0, 0, 0));

            // Sleek Top-Left Telemetry Card
            var topLeft = MakeCard(hudPanel.transform, "TopLeftCard", new Color(0.04f, 0.07f, 0.12f, 0.82f), new Color(1, 1, 1, 0.12f));
            SetRect(topLeft.GetComponent<RectTransform>(), new Vector2(0.02f, 0.86f), new Vector2(0.33f, 0.98f));
            hudDistText = MakeText(topLeft.transform, "0m", 22, TextAnchor.MiddleLeft, Color.white);
            SetRect(hudDistText.rectTransform, new Vector2(0.04f, 0.48f), new Vector2(0.34f, 0.95f));
            hudBestText = MakeText(topLeft.transform, "BEST 0m", 14, TextAnchor.MiddleCenter, new Color(0.70f, 0.82f, 0.95f));
            SetRect(hudBestText.rectTransform, new Vector2(0.34f, 0.48f), new Vector2(0.68f, 0.95f));
            hudCoinsText = MakeText(topLeft.transform, "● 0", 18, TextAnchor.MiddleRight, new Color(1f, 0.84f, 0.1f));
            SetRect(hudCoinsText.rectTransform, new Vector2(0.68f, 0.48f), new Vector2(0.96f, 0.95f));
            hudNeedsText = MakeText(topLeft.transform, "FOOD 100% • WATER 100% • ENERGY 100%", 12, TextAnchor.MiddleLeft, new Color(0.62f, 0.95f, 0.74f));
            SetRect(hudNeedsText.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.46f));

            // Top-Center Stage + Active Mission Banner
            var topMid = MakeCard(hudPanel.transform, "TopMidCard", new Color(0.04f, 0.07f, 0.12f, 0.82f), new Color(0.97f, 0.45f, 0.09f, 0.35f));
            SetRect(topMid.GetComponent<RectTransform>(), new Vector2(0.34f, 0.85f), new Vector2(0.73f, 0.98f));
            hudWorldText = MakeText(topMid.transform, "STAGE 01", 14, TextAnchor.MiddleCenter, Color.white);
            SetRect(hudWorldText.rectTransform, new Vector2(0.03f, 0.62f), new Vector2(0.97f, 0.96f));
            progFill = MakeBar(topMid.transform, new Vector2(0.04f, 0.46f), new Vector2(0.96f, 0.58f), new Color(0.97f, 0.45f, 0.09f));
            hudMissionText = MakeText(topMid.transform, "MISSION OBJECTIVE", 14, TextAnchor.MiddleCenter, new Color(1f, 0.84f, 0.25f));
            SetRect(hudMissionText.rectTransform, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.42f));

            // Top-Right Action Pills
            MakeButton(hudPanel.transform, "CAM", new Color(0.06f, 0.10f, 0.16f, 0.88f), new Vector2(0.75f, 0.90f), new Vector2(0.82f, 0.97f), () => GameManager.Instance.thirdPersonCam?.CycleMode());
            MakeButton(hudPanel.transform, "↻", new Color(0.06f, 0.10f, 0.16f, 0.88f), new Vector2(0.83f, 0.90f), new Vector2(0.89f, 0.97f), () => GameManager.Instance.StartRun());
            MakeButton(hudPanel.transform, "❚❚", new Color(0.06f, 0.10f, 0.16f, 0.88f), new Vector2(0.90f, 0.90f), new Vector2(0.97f, 0.97f), () => GameManager.Instance.PauseRun());

            // Shop / Petrol Station / Garage Interact prompt
            interactBtn = MakeButton(hudPanel.transform, "ENTER SHOP (E)", new Color(0.96f, 0.50f, 0.08f), new Vector2(0.35f, 0.75f), new Vector2(0.65f, 0.83f), () => GameManager.Instance.InteractWithActiveZone(), 17);
            interactBtnText = interactBtn.GetComponentInChildren<Text>();
            interactBtn.gameObject.SetActive(false);

            // DRIVING CONTROLS & DIGITAL DASHBOARD
            drivingControlsPanel = MakePanel(hudPanel.transform, "DrivingControls", new Color(0, 0, 0, 0));

            MakeHoldButton(drivingControlsPanel.transform, "◀", new Color(0.07f, 0.11f, 0.18f, 0.86f), new Vector2(0.03f, 0.05f), new Vector2(0.13f, 0.22f),
                down => GameManager.Instance.vehicle.inputSteer = down ? -1f : 0f);
            MakeHoldButton(drivingControlsPanel.transform, "▶", new Color(0.07f, 0.11f, 0.18f, 0.86f), new Vector2(0.14f, 0.05f), new Vector2(0.24f, 0.22f),
                down => GameManager.Instance.vehicle.inputSteer = down ? 1f : 0f);

            MakeButton(drivingControlsPanel.transform, "EXIT CAR", new Color(0.16f, 0.23f, 0.34f, 0.92f), new Vector2(0.03f, 0.24f), new Vector2(0.13f, 0.31f), () => GameManager.Instance.ToggleEnterExitVehicle(), 14);
            MakeButton(drivingControlsPanel.transform, "GEAR", new Color(0.85f, 0.42f, 0.08f, 0.92f), new Vector2(0.14f, 0.24f), new Vector2(0.24f, 0.31f), () =>
            {
                var v = GameManager.Instance.vehicle;
                v.gearMode = (GearMode)(((int)v.gearMode + 1) % 4);
                ProceduralAudio.Instance?.PlayGearShift();
            }, 14);
            MakeButton(drivingControlsPanel.transform, "LIGHTS", new Color(0.14f, 0.22f, 0.33f, 0.92f), new Vector2(0.76f, 0.24f), new Vector2(0.86f, 0.31f), () => GameManager.Instance.vehicle.headlightsOn = !GameManager.Instance.vehicle.headlightsOn, 14);
            MakeButton(drivingControlsPanel.transform, "HORN", new Color(0.14f, 0.22f, 0.33f, 0.92f), new Vector2(0.87f, 0.24f), new Vector2(0.97f, 0.31f), () => ProceduralAudio.Instance?.PlayHorn(), 14);

            var dash = MakeCard(drivingControlsPanel.transform, "Dashboard", new Color(0.04f, 0.07f, 0.12f, 0.90f), new Color(1, 1, 1, 0.14f));
            SetRect(dash.GetComponent<RectTransform>(), new Vector2(0.29f, 0.03f), new Vector2(0.68f, 0.20f));
            hudSpeedText = MakeText(dash.transform, "0", 42, TextAnchor.MiddleCenter, Color.white);
            SetRect(hudSpeedText.rectTransform, new Vector2(0.03f, 0.22f), new Vector2(0.26f, 0.92f));
            var kmhLbl = MakeText(dash.transform, "KM/H", 11, TextAnchor.LowerCenter, new Color(0.65f, 0.74f, 0.85f));
            SetRect(kmhLbl.rectTransform, new Vector2(0.03f, 0.05f), new Vector2(0.26f, 0.26f));

            hudGearText = MakeText(dash.transform, "D1", 26, TextAnchor.MiddleCenter, new Color(0.98f, 0.56f, 0.12f));
            SetRect(hudGearText.rectTransform, new Vector2(0.27f, 0.18f), new Vector2(0.41f, 0.84f));

            fuelFill   = MakeBar(dash.transform, new Vector2(0.56f, 0.73f), new Vector2(0.96f, 0.87f), new Color(0.13f, 0.77f, 0.37f));
            nitroFill  = MakeBar(dash.transform, new Vector2(0.56f, 0.53f), new Vector2(0.96f, 0.67f), new Color(0.22f, 0.74f, 0.97f));
            rpmFill    = MakeBar(dash.transform, new Vector2(0.56f, 0.33f), new Vector2(0.96f, 0.47f), new Color(0.97f, 0.45f, 0.09f));
            healthFill = MakeBar(dash.transform, new Vector2(0.56f, 0.13f), new Vector2(0.96f, 0.27f), new Color(0.92f, 0.25f, 0.25f));

            SetRect(MakeText(dash.transform, "FUEL", 10, TextAnchor.MiddleRight, new Color(0.75f, 0.85f, 0.95f)).rectTransform, new Vector2(0.42f, 0.71f), new Vector2(0.54f, 0.89f));
            SetRect(MakeText(dash.transform, "NOS",  10, TextAnchor.MiddleRight, new Color(0.75f, 0.85f, 0.95f)).rectTransform, new Vector2(0.42f, 0.51f), new Vector2(0.54f, 0.69f));
            SetRect(MakeText(dash.transform, "RPM",  10, TextAnchor.MiddleRight, new Color(0.75f, 0.85f, 0.95f)).rectTransform, new Vector2(0.42f, 0.31f), new Vector2(0.54f, 0.49f));
            SetRect(MakeText(dash.transform, "HLTH", 10, TextAnchor.MiddleRight, new Color(0.75f, 0.85f, 0.95f)).rectTransform, new Vector2(0.42f, 0.11f), new Vector2(0.54f, 0.29f));

            MakeHoldButton(drivingControlsPanel.transform, "HB", new Color(0.55f, 0.15f, 0.15f, 0.88f), new Vector2(0.70f, 0.05f), new Vector2(0.76f, 0.16f), down => GameManager.Instance.vehicle.inputHandbrake = down);
            MakeHoldButton(drivingControlsPanel.transform, "BRAKE", new Color(0.78f, 0.18f, 0.18f, 0.88f), new Vector2(0.77f, 0.05f), new Vector2(0.86f, 0.22f), down => GameManager.Instance.vehicle.inputBrake = down);
            MakeHoldButton(drivingControlsPanel.transform, "NITRO", new Color(0.05f, 0.48f, 0.68f, 0.88f), new Vector2(0.70f, 0.17f), new Vector2(0.76f, 0.28f), down => GameManager.Instance.vehicle.inputNitro = down);
            MakeHoldButton(drivingControlsPanel.transform, "GAS", new Color(0.12f, 0.64f, 0.30f, 0.92f), new Vector2(0.87f, 0.05f), new Vector2(0.97f, 0.22f), down => GameManager.Instance.vehicle.inputGas = down);

            // ON-FOOT WALKING CONTROLS
            walkControlsPanel = MakePanel(hudPanel.transform, "WalkControls", new Color(0, 0, 0, 0));
            MakeHoldButton(walkControlsPanel.transform, "▲", new Color(0.10f, 0.15f, 0.24f, 0.86f), new Vector2(0.09f, 0.18f), new Vector2(0.16f, 0.28f), d => GameManager.Instance.playerChar.moveInput.y = d ? 1f : 0f);
            MakeHoldButton(walkControlsPanel.transform, "▼", new Color(0.10f, 0.15f, 0.24f, 0.86f), new Vector2(0.09f, 0.05f), new Vector2(0.16f, 0.15f), d => GameManager.Instance.playerChar.moveInput.y = d ? -1f : 0f);
            MakeHoldButton(walkControlsPanel.transform, "◀", new Color(0.10f, 0.15f, 0.24f, 0.86f), new Vector2(0.02f, 0.11f), new Vector2(0.09f, 0.21f), d => GameManager.Instance.playerChar.moveInput.x = d ? -1f : 0f);
            MakeHoldButton(walkControlsPanel.transform, "▶", new Color(0.10f, 0.15f, 0.24f, 0.86f), new Vector2(0.16f, 0.11f), new Vector2(0.23f, 0.21f), d => GameManager.Instance.playerChar.moveInput.x = d ? 1f : 0f);

            MakeHoldButton(walkControlsPanel.transform, "RUN", new Color(0.85f, 0.45f, 0.08f, 0.88f), new Vector2(0.75f, 0.06f), new Vector2(0.85f, 0.17f), d => GameManager.Instance.playerChar.runPressed = d);
            MakeButton(walkControlsPanel.transform, "JUMP", new Color(0.14f, 0.55f, 0.30f, 0.88f), new Vector2(0.86f, 0.06f), new Vector2(0.97f, 0.17f), () => GameManager.Instance.playerChar.jumpPressed = true);
            MakeButton(walkControlsPanel.transform, "ENTER CAR (F)", new Color(0.18f, 0.45f, 0.78f, 0.94f), new Vector2(0.78f, 0.19f), new Vector2(0.97f, 0.28f), () => GameManager.Instance.ToggleEnterExitVehicle());
        }

        private void RebuildWorlds()
        {
            ClearChildren(worldsPanel.transform);
            MakeButton(worldsPanel.transform, "← BACK", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.03f, 0.90f), new Vector2(0.15f, 0.97f), () => GameManager.Instance.ShowHome());
            var header = MakeText(worldsPanel.transform, $"WORLD MAP — STAGES ({worldPage * 6 + 1}-{Mathf.Min(20, (worldPage + 1) * 6)} / 20)", 24, TextAnchor.MiddleCenter, Color.white);
            SetRect(header.rectTransform, new Vector2(0.20f, 0.90f), new Vector2(0.76f, 0.97f));

            MakeButton(worldsPanel.transform, "◀ PREV", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.32f, 0.03f), new Vector2(0.47f, 0.10f), () => { worldPage = (worldPage + 3) % 4; RebuildWorlds(); });
            MakeButton(worldsPanel.transform, "NEXT ▶", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.53f, 0.03f), new Vector2(0.68f, 0.10f), () => { worldPage = (worldPage + 1) % 4; RebuildWorlds(); });

            int start = worldPage * 6;
            for (int slot = 0; slot < 6; slot++)
            {
                int idx = start + slot;
                if (idx >= GameData.Worlds.Length) break;
                var w = GameData.Worlds[idx];
                int col = slot % 3;
                int row = slot / 3;
                float x0 = 0.05f + col * 0.31f;
                float y1 = 0.86f - row * 0.38f;
                float y0 = y1 - 0.33f;

                bool unlocked = SaveManager.Data.unlockedWorlds.Contains(w.id);
                bool selected = SaveManager.Data.selectedWorld == w.id;
                Color bg = selected ? new Color(0.24f, 0.15f, 0.08f, 0.95f) : new Color(0.08f, 0.12f, 0.19f, 0.94f);
                var card = MakeCard(worldsPanel.transform, w.id, bg, selected ? new Color(0.97f, 0.45f, 0.09f) : new Color(1, 1, 1, 0.12f));
                SetRect(card.GetComponent<RectTransform>(), new Vector2(x0, y0), new Vector2(x0 + 0.285f, y1));

                var nameTxt = MakeText(card.transform, $"{w.badge} • {w.name}", 18, TextAnchor.UpperLeft, Color.white);
                SetRect(nameTxt.rectTransform, new Vector2(0.07f, 0.56f), new Vector2(0.93f, 0.90f));
                var infoTxt = MakeText(card.transform, $"{w.subtitle}\n{w.weatherLabel} • {w.length:0}m • Best: {SaveManager.GetBest(w.id)}m", 13, TextAnchor.MiddleLeft, new Color(0.75f, 0.82f, 0.90f));
                SetRect(infoTxt.rectTransform, new Vector2(0.07f, 0.32f), new Vector2(0.93f, 0.60f));

                string label = unlocked ? (selected ? "SELECTED" : "SELECT") : $"UNLOCK ({w.unlockCost})";
                var captured = w;
                MakeButton(card.transform, label, selected ? new Color(0.18f, 0.25f, 0.35f) : new Color(0.97f, 0.45f, 0.09f),
                    new Vector2(0.07f, 0.08f), new Vector2(0.93f, 0.28f), () =>
                    {
                        if (SaveManager.Data.unlockedWorlds.Contains(captured.id))
                        {
                            SaveManager.Data.selectedWorld = captured.id;
                            SaveManager.Save();
                            RebuildWorlds();
                        }
                        else if (SaveManager.Data.coins >= captured.unlockCost)
                        {
                            SaveManager.Data.coins -= captured.unlockCost;
                            SaveManager.Data.unlockedWorlds.Add(captured.id);
                            SaveManager.Data.selectedWorld = captured.id;
                            SaveManager.Save();
                            coinsText.text = $"● {SaveManager.Data.coins} COINS";
                            RebuildWorlds();
                        }
                    });
            }
        }

        private void RebuildGarage()
        {
            ClearChildren(garagePanel.transform);
            var v = GameData.Vehicles[garageIdx];
            bool unlocked = SaveManager.Data.unlockedVehicles.Contains(v.id);
            bool selected = SaveManager.Data.selectedVehicle == v.id;
            var upg = SaveManager.GetUpgrades(v.id);
            var eff = GameData.ComputeEffectiveStats(v, upg.engine, upg.suspension, upg.tires, upg.brakes, upg.nitro, upg.fuel);
            GameManager.Instance.ApplyVehicleShowcase(v);

            MakeButton(garagePanel.transform, "← BACK", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.03f, 0.90f), new Vector2(0.15f, 0.97f), () => GameManager.Instance.ShowHome());
            MakeButton(garagePanel.transform, "‹", new Color(0.12f, 0.18f, 0.28f), new Vector2(0.06f, 0.18f), new Vector2(0.12f, 0.27f), () => { garageIdx = (garageIdx - 1 + GameData.Vehicles.Length) % GameData.Vehicles.Length; RebuildGarage(); });
            MakeButton(garagePanel.transform, "›", new Color(0.12f, 0.18f, 0.28f), new Vector2(0.48f, 0.18f), new Vector2(0.54f, 0.27f), () => { garageIdx = (garageIdx + 1) % GameData.Vehicles.Length; RebuildGarage(); });

            var vTitle = MakeText(garagePanel.transform, $"{garageIdx + 1}/20 • {v.category.ToUpper()}\n{v.name}", 22, TextAnchor.MiddleCenter, Color.white);
            SetRect(vTitle.rectTransform, new Vector2(0.13f, 0.16f), new Vector2(0.47f, 0.29f));

            for (int i = 0; i < GameData.PaintColors.Length; i++)
            {
                int ci = i;
                MakeButton(garagePanel.transform, "", GameData.PaintColors[i], new Vector2(0.13f + i * 0.048f, 0.10f), new Vector2(0.17f + i * 0.048f, 0.15f), () =>
                {
                    SaveManager.SetPaintIndex(v.id, ci);
                    RebuildGarage();
                });
            }

            string selLabel = unlocked ? (selected ? "SELECTED" : "SELECT VEHICLE") : $"BUY ({v.unlockCost})";
            MakeButton(garagePanel.transform, selLabel, selected ? new Color(0.18f, 0.25f, 0.35f) : new Color(0.97f, 0.45f, 0.09f), new Vector2(0.17f, 0.02f), new Vector2(0.43f, 0.085f), () =>
            {
                if (unlocked) { SaveManager.Data.selectedVehicle = v.id; SaveManager.Save(); RebuildGarage(); }
                else if (SaveManager.Data.coins >= v.unlockCost)
                {
                    SaveManager.Data.coins -= v.unlockCost;
                    SaveManager.Data.unlockedVehicles.Add(v.id);
                    SaveManager.Data.selectedVehicle = v.id;
                    SaveManager.Save();
                    coinsText.text = $"● {SaveManager.Data.coins} COINS";
                    RebuildGarage();
                }
            });

            var side = MakeCard(garagePanel.transform, "Upgrades", new Color(0.05f, 0.08f, 0.14f, 0.92f), new Color(1, 1, 1, 0.15f));
            SetRect(side.GetComponent<RectTransform>(), new Vector2(0.64f, 0.05f), new Vector2(0.97f, 0.87f));

            var statsTxt = MakeText(side.transform, $"SPD {(eff.maxSpeed * 3.2f):0}  PWR {eff.power:0}  GRP {eff.grip:0.0}  BRK {eff.braking:0.0}", 14, TextAnchor.MiddleCenter, new Color(0.38f, 0.80f, 0.98f));
            SetRect(statsTxt.rectTransform, new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.96f));

            int[] lvls = { upg.engine, upg.suspension, upg.tires, upg.brakes, upg.nitro, upg.fuel };
            for (int i = 0; i < GameData.Upgrades.Length; i++)
            {
                var def = GameData.Upgrades[i];
                int lvl = lvls[i];
                int cost = def.GetCost(lvl);
                float y1 = 0.84f - i * 0.135f;
                var lbl = MakeText(side.transform, $"{def.label} (Lv {lvl}/{def.maxLevel})", 15, TextAnchor.MiddleLeft, Color.white);
                SetRect(lbl.rectTransform, new Vector2(0.06f, y1 - 0.09f), new Vector2(0.62f, y1));

                int capturedI = i;
                string btnLbl = lvl >= def.maxLevel ? "MAX" : $"{cost}";
                MakeButton(side.transform, btnLbl, (unlocked && lvl < def.maxLevel && SaveManager.Data.coins >= cost) ? new Color(0.97f, 0.45f, 0.09f) : new Color(0.2f, 0.25f, 0.32f),
                    new Vector2(0.64f, y1 - 0.085f), new Vector2(0.94f, y1 - 0.005f), () =>
                    {
                        if (!unlocked || lvl >= def.maxLevel || SaveManager.Data.coins < cost) return;
                        SaveManager.Data.coins -= cost;
                        if (capturedI == 0) upg.engine++;
                        else if (capturedI == 1) upg.suspension++;
                        else if (capturedI == 2) upg.tires++;
                        else if (capturedI == 3) upg.brakes++;
                        else if (capturedI == 4) upg.nitro++;
                        else upg.fuel++;
                        SaveManager.Save();
                        coinsText.text = $"● {SaveManager.Data.coins} COINS";
                        ProceduralAudio.Instance?.PlayCoin();
                        RebuildGarage();
                    });
            }
        }

        private void RebuildMissions()
        {
            ClearChildren(missionsPanel.transform);
            var v = GameData.GetVehicle(SaveManager.Data.selectedVehicle);
            int doneForCar = MissionManager.Instance != null ? MissionManager.Instance.CountCompletedForVehicle(missionStagePage, v.id) : 0;

            MakeButton(missionsPanel.transform, "← BACK", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.03f, 0.90f), new Vector2(0.15f, 0.97f), () => GameManager.Instance.ShowHome());
            var header = MakeText(missionsPanel.transform, $"STAGE {missionStagePage:00} • {v.name} ({doneForCar}/10 DONE) • TOTAL {SaveManager.Data.completedMissions.Count}", 21, TextAnchor.MiddleCenter, Color.white);
            SetRect(header.rectTransform, new Vector2(0.16f, 0.90f), new Vector2(0.84f, 0.97f));

            MakeButton(missionsPanel.transform, "◀ PREV STAGE", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.24f, 0.03f), new Vector2(0.44f, 0.10f), () => { missionStagePage = missionStagePage > 1 ? missionStagePage - 1 : 20; RebuildMissions(); });
            MakeButton(missionsPanel.transform, "NEXT STAGE ▶", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.56f, 0.03f), new Vector2(0.76f, 0.10f), () => { missionStagePage = missionStagePage < 20 ? missionStagePage + 1 : 1; RebuildMissions(); });

            var list = MissionManager.Instance != null ? MissionManager.Instance.GetMissionsForStage(missionStagePage) : new List<MissionDef>();
            for (int i = 0; i < list.Count && i < 10; i++)
            {
                var m = list[i];
                bool done = MissionManager.Instance.IsCompleted(missionStagePage, v.id, m.missionNumber);
                int col = i % 2;
                int row = i / 2;
                float x0 = 0.06f + col * 0.455f;
                float y1 = 0.85f - row * 0.145f;
                var card = MakeCard(missionsPanel.transform, m.id, done ? new Color(0.08f, 0.28f, 0.16f, 0.94f) : new Color(0.09f, 0.13f, 0.20f, 0.94f),
                    done ? new Color(0.2f, 0.8f, 0.4f, 0.5f) : new Color(1, 1, 1, 0.12f));
                SetRect(card.GetComponent<RectTransform>(), new Vector2(x0, y1 - 0.125f), new Vector2(x0 + 0.425f, y1));

                var captured = m;
                MakeButton(card.transform, $"{m.id}: {m.title}\n{m.description} [{(done ? "DONE" : $"+{m.coinReward}")}]",
                    new Color(0, 0, 0, 0), new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f), () =>
                    {
                        SaveManager.Data.selectedWorld = $"stage_{missionStagePage:00}";
                        SaveManager.Save();
                        GameManager.Instance.StartRun(captured.missionNumber);
                    }, 13);
            }
        }

        private void RebuildProfile()
        {
            ClearChildren(profilePanel.transform);
            MakeButton(profilePanel.transform, "← BACK", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.03f, 0.90f), new Vector2(0.15f, 0.97f), () => GameManager.Instance.ShowHome());
            var header = MakeText(profilePanel.transform, "DRIVER PROFILE & SUPABASE SYNC", 26, TextAnchor.MiddleCenter, Color.white);
            SetRect(header.rectTransform, new Vector2(0.18f, 0.90f), new Vector2(0.76f, 0.97f));

            var p = SaveManager.Data.profile;
            var s = SaveManager.Data.stats;

            var nameLbl = MakeText(profilePanel.transform, "DRIVER NAME:", 18, TextAnchor.MiddleLeft, new Color(0.75f, 0.85f, 0.95f));
            SetRect(nameLbl.rectTransform, new Vector2(0.15f, 0.76f), new Vector2(0.35f, 0.83f));

            var inputGo = MakeCard(profilePanel.transform, "NameInput", new Color(0.12f, 0.17f, 0.25f), new Color(1, 1, 1, 0.2f));
            SetRect(inputGo.GetComponent<RectTransform>(), new Vector2(0.36f, 0.76f), new Vector2(0.65f, 0.83f));
            var inTxt = MakeText(inputGo.transform, p.playerName, 20, TextAnchor.MiddleLeft, Color.white);
            inTxt.supportRichText = false;
            SetRect(inTxt.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
            var inp = inputGo.AddComponent<InputField>();
            inp.textComponent = inTxt;
            inp.text = p.playerName;
            inp.onEndEdit.AddListener(val =>
            {
                if (!string.IsNullOrWhiteSpace(val)) { p.playerName = val.Trim(); SaveManager.Save(); }
            });

            MakeButton(profilePanel.transform, $"AVATAR #{p.avatarIndex + 1} (SWITCH)", new Color(0.97f, 0.45f, 0.09f), new Vector2(0.67f, 0.76f), new Vector2(0.86f, 0.83f), () =>
            {
                p.avatarIndex = (p.avatarIndex + 1) % 4;
                SaveManager.Save();
                GameManager.Instance.playerChar?.RefreshAppearance();
                RebuildProfile();
            });

            var needs = PlayerNeedsManager.Instance;
            string cloud = SupabaseSyncManager.Instance != null ? SupabaseSyncManager.Instance.LastStatus : "Offline";
            string summary =
                $"Level: {p.level}   |   XP: {p.xp} / {p.level * 200}\n" +
                $"Vehicles Owned: {SaveManager.Data.unlockedVehicles.Count} / 20   |   Stages Unlocked: {SaveManager.Data.unlockedWorlds.Count} / 20\n" +
                $"Missions Completed: {SaveManager.Data.completedMissions.Count}   |   Coins Earned: {s.totalCoinsEarned}\n" +
                $"Total Distance Driven: {s.totalDistance:0} m   |   Cloud Status: {cloud}\n" +
                (needs != null ? $"Hunger: {needs.hunger:0}%   |   Thirst: {needs.thirst:0}%   |   Health: {needs.health:0}%   |   Energy: {needs.energy:0}%" : "");

            var box = MakeCard(profilePanel.transform, "SummaryBox", new Color(0.07f, 0.11f, 0.18f, 0.94f), new Color(1, 1, 1, 0.15f));
            SetRect(box.GetComponent<RectTransform>(), new Vector2(0.15f, 0.24f), new Vector2(0.86f, 0.70f));
            var sumTxt = MakeText(box.transform, summary, 19, TextAnchor.MiddleCenter, Color.white);
            SetRect(sumTxt.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));

            MakeButton(profilePanel.transform, "SYNC ALL DATA TO SUPABASE NOW", new Color(0.12f, 0.56f, 0.34f), new Vector2(0.32f, 0.10f), new Vector2(0.68f, 0.19f), () =>
            {
                SupabaseSyncManager.Instance?.SyncAllNow();
                ShowToast("SYNCING ALL DATA TO SUPABASE...");
            });
        }

        private void RebuildStats()
        {
            ClearChildren(statsPanel.transform);
            MakeButton(statsPanel.transform, "← BACK", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.03f, 0.90f), new Vector2(0.15f, 0.97f), () => GameManager.Instance.ShowHome());
            var header = MakeText(statsPanel.transform, "LIVE DRIVING STATISTICS", 28, TextAnchor.MiddleCenter, Color.white);
            SetRect(header.rectTransform, new Vector2(0.20f, 0.90f), new Vector2(0.80f, 0.97f));

            var s = SaveManager.Data.stats;
            var rows = new (string label, string val)[]
            {
                ("Total Distance",      $"{s.totalDistance:0} m"),
                ("Total Drive Time",    $"{(s.totalDriveTime / 60f):0.1} min"),
                ("Max Speed",           $"{s.maxSpeedKmh:0} km/h"),
                ("Total Crashes",       $"{s.totalCrashes}"),
                ("Missions Completed",  $"{s.missionsCompleted}"),
                ("Vehicles Unlocked",   $"{SaveManager.Data.unlockedVehicles.Count} / 20"),
                ("Stages Unlocked",     $"{SaveManager.Data.unlockedWorlds.Count} / 20"),
                ("Coins Earned",        $"{s.totalCoinsEarned}"),
                ("Fuel Consumed",       $"{s.fuelConsumed:0.0} L"),
                ("Refuels / Garages",   $"{s.refuelsDone} / {s.garageVisits}"),
            };

            for (int i = 0; i < rows.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float x0 = 0.08f + col * 0.44f;
                float y1 = 0.84f - row * 0.145f;
                var card = MakeCard(statsPanel.transform, rows[i].label, new Color(0.08f, 0.12f, 0.20f, 0.94f), new Color(1, 1, 1, 0.12f));
                SetRect(card.GetComponent<RectTransform>(), new Vector2(x0, y1 - 0.12f), new Vector2(x0 + 0.40f, y1));
                var lTxt = MakeText(card.transform, rows[i].label, 16, TextAnchor.MiddleLeft, new Color(0.70f, 0.80f, 0.92f));
                SetRect(lTxt.rectTransform, new Vector2(0.06f, 0.1f), new Vector2(0.60f, 0.9f));
                var vTxt = MakeText(card.transform, rows[i].val, 22, TextAnchor.MiddleRight, new Color(0.98f, 0.56f, 0.12f));
                SetRect(vTxt.rectTransform, new Vector2(0.58f, 0.1f), new Vector2(0.94f, 0.9f));
            }
        }

        private void RebuildSettings()
        {
            ClearChildren(settingsPanel.transform);
            MakeButton(settingsPanel.transform, "← BACK", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.03f, 0.90f), new Vector2(0.15f, 0.97f), () => GameManager.Instance.ShowHome());
            var header = MakeText(settingsPanel.transform, "SETTINGS", 30, TextAnchor.MiddleCenter, Color.white);
            SetRect(header.rectTransform, new Vector2(0.25f, 0.90f), new Vector2(0.75f, 0.97f));

            var st = SaveManager.Data.settings;
            string[] qLabels = { "LOW (30 FPS)", "MEDIUM (60 FPS)", "HIGH (60 FPS + SHADOWS + MSAA)" };

            MakeButton(settingsPanel.transform, $"GRAPHICS: {qLabels[st.graphicsQuality]}", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.22f, 0.74f), new Vector2(0.78f, 0.83f), () =>
            {
                int next = (st.graphicsQuality + 1) % 3;
                QualityManager.Instance?.ApplyPreset(next);
                SaveManager.Save();
                RebuildSettings();
            });
            MakeButton(settingsPanel.transform, $"SOUND: {(st.soundEnabled ? "ON" : "OFF")}", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.22f, 0.62f), new Vector2(0.78f, 0.71f), () =>
            {
                st.soundEnabled = !st.soundEnabled;
                ProceduralAudio.Instance?.SetMuted(!st.soundEnabled);
                SaveManager.Save();
                RebuildSettings();
            });
            MakeButton(settingsPanel.transform, $"WEATHER PARTICLES: {(st.weatherEnabled ? "ON" : "OFF")}", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.22f, 0.50f), new Vector2(0.78f, 0.59f), () =>
            {
                st.weatherEnabled = !st.weatherEnabled;
                SaveManager.Save();
                RebuildSettings();
            });
            MakeButton(settingsPanel.transform, $"TRANSMISSION: {(st.manualTransmission ? "MANUAL (Q/E)" : "AUTOMATIC")}", new Color(0.14f, 0.21f, 0.32f), new Vector2(0.22f, 0.38f), new Vector2(0.78f, 0.47f), () =>
            {
                st.manualTransmission = !st.manualTransmission;
                GameManager.Instance.vehicle.manualMode = st.manualTransmission;
                SaveManager.Save();
                RebuildSettings();
            });
            MakeButton(settingsPanel.transform, "RESET ALL PROGRESS", new Color(0.70f, 0.16f, 0.16f), new Vector2(0.30f, 0.22f), new Vector2(0.70f, 0.31f), () =>
            {
                resetConfirmModal.SetActive(true);
            });

            var info = MakeText(settingsPanel.transform, "Apex Peaks v2.5 • Supabase Cloud Save Active • CC0 Assets by Kenney, Quaternius & Poly Haven", 14, TextAnchor.MiddleCenter, new Color(0.65f, 0.72f, 0.82f));
            SetRect(info.rectTransform, new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.14f));

            resetConfirmModal = MakePanel(settingsPanel.transform, "ResetConfirm", new Color(0.02f, 0.04f, 0.08f, 0.94f));
            var msg = MakeText(resetConfirmModal.transform, "Reset ALL coins, unlocks, missions & stats?", 24, TextAnchor.MiddleCenter, Color.white);
            SetRect(msg.rectTransform, new Vector2(0.2f, 0.55f), new Vector2(0.8f, 0.70f));
            MakeButton(resetConfirmModal.transform, "YES, RESET", new Color(0.78f, 0.18f, 0.18f), new Vector2(0.30f, 0.38f), new Vector2(0.48f, 0.48f), () =>
            {
                SaveManager.Reset();
                GameManager.Instance.ShowHome();
            });
            MakeButton(resetConfirmModal.transform, "CANCEL", new Color(0.18f, 0.25f, 0.35f), new Vector2(0.52f, 0.38f), new Vector2(0.70f, 0.48f), () => resetConfirmModal.SetActive(false));
            resetConfirmModal.SetActive(false);
        }

        // UI helpers with rounded corners & outlines
        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        private static GameObject MakePanel(Transform parent, string name, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return go;
        }

        private GameObject MakeCard(Transform parent, string name, Color bg, Color border)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = bg;
            var outl = go.AddComponent<Outline>();
            outl.effectColor = border;
            outl.effectDistance = new Vector2(1.5f, -1.5f);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return go;
        }

        private Text MakeText(Transform parent, string text, int size, TextAnchor align, Color color)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.alignment = align; t.color = color;
            t.fontStyle = FontStyle.Bold;
            return t;
        }

        private Button MakeButton(Transform parent, string label, Color bg, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction onClick, int fontSize = 16)
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = bg;
            var outl = go.AddComponent<Outline>();
            outl.effectColor = new Color(1, 1, 1, 0.14f);
            outl.effectDistance = new Vector2(1f, -1f);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            SetRect(go.GetComponent<RectTransform>(), min, max);
            if (!string.IsNullOrEmpty(label))
            {
                var txt = MakeText(go.transform, label, fontSize, TextAnchor.MiddleCenter, Color.white);
                SetRect(txt.rectTransform, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f));
            }
            return btn;
        }

        private void MakeHoldButton(Transform parent, string label, Color bg, Vector2 min, Vector2 max, System.Action<bool> onState)
        {
            var go = new GameObject("Hold_" + label);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = bg;
            var outl = go.AddComponent<Outline>();
            outl.effectColor = new Color(1, 1, 1, 0.22f);
            outl.effectDistance = new Vector2(1.5f, -1.5f);
            SetRect(go.GetComponent<RectTransform>(), min, max);
            var txt = MakeText(go.transform, label, 18, TextAnchor.MiddleCenter, Color.white);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one);

            var trig = go.AddComponent<EventTrigger>();
            var pd = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            pd.callback.AddListener(_ => onState(true));
            trig.triggers.Add(pd);
            var pu = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            pu.callback.AddListener(_ => onState(false));
            trig.triggers.Add(pu);
            var pe = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            pe.callback.AddListener(_ => onState(false));
            trig.triggers.Add(pe);
        }

        private Image MakeBar(Transform parent, Vector2 min, Vector2 max, Color fillColor)
        {
            var bg = new GameObject("BarBG");
            bg.transform.SetParent(parent, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.sprite = roundedSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(1, 1, 1, 0.14f);
            SetRect(bg.GetComponent<RectTransform>(), min, max);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(bg.transform, false);
            var fi = fill.AddComponent<Image>();
            fi.sprite = roundedSprite;
            fi.color = fillColor;
            fi.type = Image.Type.Filled;
            fi.fillMethod = Image.FillMethod.Horizontal;
            fi.fillAmount = 1f;
            SetRect(fill.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            return fi;
        }

        private static void SetRect(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
    }
}
