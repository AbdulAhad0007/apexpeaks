using UnityEngine;

namespace ApexPeaks
{
    public static class AutoBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeGame()
        {
            if (GameManager.Instance != null) return;

            var root = new GameObject("ApexPeaksRoot");

            // Camera
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            var camFollow = cam.gameObject.GetComponent<CameraFollow>();
            if (camFollow == null) camFollow = cam.gameObject.AddComponent<CameraFollow>();
            var tpCam = cam.gameObject.GetComponent<ThirdPersonCamera>();
            if (tpCam == null) tpCam = cam.gameObject.AddComponent<ThirdPersonCamera>();
            camFollow.enabled = false; // Replace side-view with third-person rear-follow camera

            // Directional Sun Light
            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun == null)
            {
                var lgo = new GameObject("Directional Light");
                sun = lgo.AddComponent<Light>();
                sun.type = LightType.Directional;
                lgo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            }

            // Core Systems
            var gm = root.AddComponent<GameManager>();
            gm.terrain = root.AddComponent<TerrainGenerator>();
            gm.weather = root.AddComponent<WeatherSystem>();
            gm.npcManager = root.AddComponent<NPCManager>();
            gm.trafficManager = root.AddComponent<TrafficManager>();
            gm.camFollow = camFollow;
            gm.thirdPersonCam = tpCam;
            gm.sunLight = sun;
            sun.shadows = LightShadows.Soft;

            var vgo = new GameObject("PlayerVehicle");
            gm.vehicle = vgo.AddComponent<VehicleController>();

            var pgo = new GameObject("PlayerCharacter");
            gm.playerChar = pgo.AddComponent<PlayerCharacterController>();

            root.AddComponent<ProceduralAudio>();
            root.AddComponent<PlayerNeedsManager>();
            root.AddComponent<ShopManager>();
            root.AddComponent<MissionManager>();
            root.AddComponent<WorldInteractionManager>();
            root.AddComponent<QualityManager>();
            root.AddComponent<SupabaseSyncManager>();
            root.AddComponent<UIManager>();

            gm.Boot();
        }
    }
}
