using UnityEngine;

namespace ApexPeaks
{
    public class WeatherSystem : MonoBehaviour
    {
        private ParticleSystem ps;

        public void Configure(WeatherType type, bool enabled)
        {
            if (ps == null)
            {
                var go = new GameObject("WeatherParticles");
                go.transform.SetParent(transform, false);
                ps = go.AddComponent<ParticleSystem>();
            }

            if (!enabled || type == WeatherType.Clear || type == WeatherType.Cloudy || type == WeatherType.Fog || type == WeatherType.Night)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                return;
            }

            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 420;
            main.startLifetime = 2.5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(65f, 1f, 45f);

            var emission = ps.emission;
            emission.rateOverTime = type == WeatherType.Rain ? 180f : 110f;

            if (type == WeatherType.Snow)
            {
                main.startColor = Color.white;
                main.startSize = 0.25f;
                main.startSpeed = 7f;
            }
            else if (type == WeatherType.Rain)
            {
                main.startColor = new Color(0.73f, 0.90f, 1f, 0.72f);
                main.startSize = 0.14f;
                main.startSpeed = 24f;
            }
            else if (type == WeatherType.Sand)
            {
                main.startColor = new Color(0.95f, 0.75f, 0.54f, 0.65f);
                main.startSize = 0.30f;
                main.startSpeed = 12f;
            }
            else
            {
                main.startColor = new Color(0.84f, 0.82f, 0.81f, 0.7f);
                main.startSize = 0.22f;
                main.startSpeed = 6f;
            }

            ps.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ps.Play();
        }

        public void Follow(Vector3 targetPos)
        {
            if (ps != null)
                ps.transform.position = targetPos + new Vector3(0f, 22f, 0f);
        }
    }
}
