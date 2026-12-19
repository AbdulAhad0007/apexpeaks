using UnityEngine;

namespace ApexPeaks
{
    public class ProceduralAudio : MonoBehaviour
    {
        public static ProceduralAudio Instance { get; private set; }

        private AudioSource sfxSource;
        private AudioSource engineSource;
        private AudioSource envSource;
        private bool muted;
        private float basePitch = 0.65f;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            engineSource = gameObject.AddComponent<AudioSource>();
            engineSource.loop = true;
            engineSource.volume = 0f;
            engineSource.clip = CreateToneClip(75f, 1.0f, true);
            engineSource.Play();

            envSource = gameObject.AddComponent<AudioSource>();
            envSource.loop = true;
            envSource.volume = 0f;
            envSource.clip = CreateNoiseClip(1.2f);
            envSource.Play();
        }

        public void SetMuted(bool m)
        {
            muted = m;
            if (m)
            {
                if (engineSource != null) engineSource.volume = 0f;
                if (envSource != null) envSource.volume = 0f;
            }
        }

        public void SetVehicleProfile(string category)
        {
            string c = (category ?? "").ToLower();
            if (c.Contains("electric")) basePitch = 1.15f;
            else if (c.Contains("sports") || c.Contains("rally")) basePitch = 0.85f;
            else if (c.Contains("truck") || c.Contains("bus") || c.Contains("rig")) basePitch = 0.45f;
            else basePitch = 0.65f;
        }

        public void UpdateEngine(float rpmRatio, bool active, bool nitroOn)
        {
            float master = SaveManager.Data != null ? SaveManager.Data.settings.masterVolume : 1f;
            float engVol = SaveManager.Data != null ? SaveManager.Data.settings.engineVolume : 0.8f;
            float envVol = SaveManager.Data != null ? SaveManager.Data.settings.envVolume : 0.6f;

            if (engineSource != null)
            {
                if (muted || !active)
                {
                    engineSource.volume = Mathf.Lerp(engineSource.volume, 0f, Time.deltaTime * 8f);
                }
                else
                {
                    float targetPitch = basePitch + rpmRatio * 1.4f + (nitroOn ? 0.35f : 0f);
                    float targetVol = (nitroOn ? 0.20f : 0.08f + rpmRatio * 0.06f) * master * engVol;
                    engineSource.pitch = Mathf.Lerp(engineSource.pitch, targetPitch, Time.deltaTime * 10f);
                    engineSource.volume = Mathf.Lerp(engineSource.volume, targetVol, Time.deltaTime * 8f);
                }
            }

            if (envSource != null)
            {
                float targetEnv = (muted || !active) ? 0.015f * master * envVol : 0.045f * master * envVol;
                envSource.volume = Mathf.Lerp(envSource.volume, targetEnv, Time.deltaTime * 4f);
            }
        }

        public void PlayCoin()       => PlayClip(980f, 0.10f, 0.22f);
        public void PlayFuel()       => PlayClip(520f, 0.16f, 0.24f);
        public void PlayCheckpoint() => PlayClip(740f, 0.22f, 0.26f);
        public void PlayCrash()      => PlayClip(95f,  0.30f, 0.36f);
        public void PlayClick()      => PlayClip(600f, 0.05f, 0.14f);
        public void PlayGearShift()  => PlayClip(320f, 0.06f, 0.12f);
        public void PlayHorn()       => PlayClip(390f, 0.24f, 0.28f);

        private void PlayClip(float freq, float duration, float vol)
        {
            if (muted || sfxSource == null) return;
            float master = SaveManager.Data != null ? SaveManager.Data.settings.masterVolume : 1f;
            sfxSource.PlayOneShot(CreateToneClip(freq, duration, false), vol * master);
        }

        private static AudioClip CreateToneClip(float freq, float duration, bool saw)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(128, Mathf.FloorToInt(sampleRate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = saw ? 1f : (1f - (float)i / samples);
                float phase = (t * freq) % 1f;
                float wave = saw ? (phase * 2f - 1f) : Mathf.Sin(t * freq * Mathf.PI * 2f);
                data[i] = wave * env * 0.5f;
            }
            var clip = AudioClip.Create("Tone", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseClip(float duration)
        {
            int sampleRate = 16000;
            int samples = Mathf.FloorToInt(sampleRate * duration);
            float[] data = new float[samples];
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float n = Random.Range(-1f, 1f) * 0.15f;
                prev = prev * 0.92f + n * 0.08f; // Soft wind/ambience lowpass
                data[i] = prev;
            }
            var clip = AudioClip.Create("Ambience", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
