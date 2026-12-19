using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApexPeaks
{
    [Serializable]
    public class WorldZone
    {
        public string title;
        public ShopType shopType;
        public Vector3 position;
        public float radius = 9.0f;
    }

    public class WorldInteractionManager : MonoBehaviour
    {
        public static WorldInteractionManager Instance { get; private set; }

        public readonly List<WorldZone> Zones = new List<WorldZone>();
        public WorldZone ActiveZone { get; private set; }

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void ClearZones()
        {
            Zones.Clear();
            ActiveZone = null;
        }

        public void RegisterZone(string title, ShopType type, Vector3 pos, float radius = 9.5f)
        {
            Zones.Add(new WorldZone
            {
                title = title,
                shopType = type,
                position = pos,
                radius = radius
            });
        }

        public void UpdatePlayerPosition(Vector3 pos)
        {
            WorldZone nearest = null;
            float bestDist = float.MaxValue;
            foreach (var z in Zones)
            {
                float d = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(z.position.x, z.position.z));
                if (d <= z.radius && d < bestDist)
                {
                    bestDist = d;
                    nearest = z;
                }
            }
            ActiveZone = nearest;
        }
    }
}
