using UnityEngine;

namespace ApexPeaks
{
    public class QualityManager : MonoBehaviour
    {
        public static QualityManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void ApplyPreset(int level)
        {
            SaveManager.Data.settings.graphicsQuality = Mathf.Clamp(level, 0, 2);
            SaveManager.Save(false);

            QualitySettings.vSyncCount = 0;
            if (level == 0)
            {
                Application.targetFrameRate = 30;
                QualitySettings.shadowDistance = 30f;
                QualitySettings.antiAliasing = 0;
                QualitySettings.shadows = ShadowQuality.HardOnly;
                if (GameManager.Instance?.npcManager != null) GameManager.Instance.npcManager.poolSize = 10;
                if (GameManager.Instance?.trafficManager != null) GameManager.Instance.trafficManager.poolSize = 5;
            }
            else if (level == 1)
            {
                Application.targetFrameRate = 60;
                QualitySettings.shadowDistance = 65f;
                QualitySettings.antiAliasing = 2;
                QualitySettings.shadows = ShadowQuality.All;
                if (GameManager.Instance?.npcManager != null) GameManager.Instance.npcManager.poolSize = 16;
                if (GameManager.Instance?.trafficManager != null) GameManager.Instance.trafficManager.poolSize = 8;
            }
            else
            {
                Application.targetFrameRate = 60;
                QualitySettings.shadowDistance = 120f;
                QualitySettings.antiAliasing = 4;
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowResolution = ShadowResolution.High;
                if (GameManager.Instance?.npcManager != null) GameManager.Instance.npcManager.poolSize = 20;
                if (GameManager.Instance?.trafficManager != null) GameManager.Instance.trafficManager.poolSize = 10;
            }
        }
    }
}
