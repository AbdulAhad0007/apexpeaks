using UnityEngine;

namespace ApexPeaks
{
    public class PlayerNeedsManager : MonoBehaviour
    {
        public static PlayerNeedsManager Instance { get; private set; }

        [Range(0f, 100f)] public float hunger = 100f;
        [Range(0f, 100f)] public float thirst = 100f;
        [Range(0f, 100f)] public float health = 100f;
        [Range(0f, 100f)] public float energy = 100f;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.Mode != GameMode.Playing)
                return;

            float dt = Time.deltaTime;
            // Gentle, non-punishing decay
            hunger = Mathf.Max(0f, hunger - 0.14f * dt);
            thirst = Mathf.Max(0f, thirst - 0.22f * dt);
            energy = Mathf.Max(0f, energy - 0.10f * dt);

            if (hunger <= 5f || thirst <= 5f)
                health = Mathf.Max(15f, health - 0.25f * dt);
        }

        public void Eat(float amount)
        {
            hunger = Mathf.Min(100f, hunger + amount);
            health = Mathf.Min(100f, health + amount * 0.25f);
        }

        public void Drink(float amount)
        {
            thirst = Mathf.Min(100f, thirst + amount);
            energy = Mathf.Min(100f, energy + amount * 0.2f);
        }

        public void Rest(float amount)
        {
            energy = Mathf.Min(100f, energy + amount);
            health = Mathf.Min(100f, health + amount * 0.15f);
        }

        public void RestoreAll()
        {
            hunger = 100f;
            thirst = 100f;
            health = 100f;
            energy = 100f;
        }
    }
}
