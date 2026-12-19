using System.Collections.Generic;
using UnityEngine;

namespace ApexPeaks
{
    public class TrafficManager : MonoBehaviour
    {
        public class TrafficVehicle
        {
            public GameObject root;
            public float x;
            public float z;
            public float laneOffset;
            public float speed;
            public float dir;
            public bool active;
        }

        [Header("Pooling Settings")]
        public int poolSize = 10;
        public float spawnDistance = 125f;
        public float despawnDistance = 55f;

        private readonly List<TrafficVehicle> pool = new List<TrafficVehicle>();
        private WorldDef currentWorld;
        private Transform poolParent;

        private static readonly string[] TrafficKeys = { "sedan", "taxi", "suv", "delivery", "van", "truck", "police", "ambulance" };

        public void Initialize(WorldDef world)
        {
            currentWorld = world;
            if (poolParent != null) Destroy(poolParent.gameObject);
            pool.Clear();

            poolParent = new GameObject("TrafficPool").transform;
            poolParent.SetParent(transform, false);

            var catalog = GameAssetCatalog.Load();
            for (int i = 0; i < poolSize; i++)
            {
                var tv = CreateTrafficVehicle(i, catalog);
                tv.root.SetActive(false);
                tv.active = false;
                pool.Add(tv);
            }

            // Pre-populate visible traffic along the starting highway so the road is alive immediately
            float[] initialXs = { 34f, 62f, 88f, 118f, 150f, 185f };
            for (int i = 0; i < initialXs.Length && i < pool.Count; i++)
            {
                SpawnTrafficAt(initialXs[i], oncoming: (i % 2 == 1));
            }
        }

        public void UpdateTraffic(Vector3 playerPos, float dt)
        {
            if (currentWorld == null) return;

            int activeCount = 0;
            foreach (var tv in pool)
            {
                if (!tv.active) continue;
                if (tv.x < playerPos.x - despawnDistance || tv.x > playerPos.x + spawnDistance + 55f)
                {
                    tv.active = false;
                    tv.root.SetActive(false);
                    continue;
                }

                activeCount++;

                // Maintain safe spacing from vehicles ahead AND from the player in the same lane
                float effectiveSpeed = tv.speed;
                foreach (var other in pool)
                {
                    if (other == tv || !other.active || Mathf.Abs(other.laneOffset - tv.laneOffset) > 1.2f) continue;
                    float dx = (other.x - tv.x) * tv.dir;
                    if (dx > 0f && dx < 14f)
                        effectiveSpeed = Mathf.Min(effectiveSpeed, dx < 7f ? 0f : other.speed * 0.65f);
                }

                float playerWorldLane = playerPos.z - currentWorld.GetRoadCenterZ(playerPos.x);
                if (Mathf.Abs(playerWorldLane - tv.laneOffset) < 2.3f)
                {
                    float dxP = (playerPos.x - tv.x) * tv.dir;
                    if (dxP > 0f && dxP < 16f)
                        effectiveSpeed = dxP < 8f ? 0f : Mathf.Min(effectiveSpeed, 4f);
                }

                tv.x += tv.dir * effectiveSpeed * dt;
                tv.z = currentWorld.GetRoadCenterZ(tv.x) + tv.laneOffset;
                float y = currentWorld.GetHeight(tv.x, tv.z);
                float nextY = currentWorld.GetHeight(tv.x + 2.2f * tv.dir, currentWorld.GetRoadCenterZ(tv.x + 2.2f * tv.dir) + tv.laneOffset);
                float slopeDeg = -Mathf.Atan2(nextY - y, 2.2f) * Mathf.Rad2Deg;
                float headingDeg = currentWorld.GetRoadHeadingRad(tv.x) * Mathf.Rad2Deg;
                float yaw = (tv.dir >= 0f ? 90f : -90f) - headingDeg;

                tv.root.transform.position = new Vector3(tv.x, y + 0.02f, tv.z);
                tv.root.transform.rotation = Quaternion.Euler(slopeDeg, yaw, 0f);
            }

            if (activeCount < Mathf.Min(7, poolSize) && Random.value < 0.09f)
            {
                bool oncoming = Random.value > 0.40f;
                SpawnTrafficAt(playerPos.x + (oncoming ? spawnDistance : -30f), oncoming);
            }
        }

        public bool CheckPlayerCollision(ref Vector3 playerPos, out Vector3 pushDir)
        {
            pushDir = Vector3.zero;
            foreach (var tv in pool)
            {
                if (!tv.active) continue;
                Vector3 delta = playerPos - new Vector3(tv.x, playerPos.y, tv.z);
                float dx = Mathf.Abs(delta.x);
                float dz = Mathf.Abs(delta.z);
                if (dx < 3.2f && dz < 2.0f)
                {
                    pushDir = new Vector3(delta.x, 0f, delta.z).normalized;
                    if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector3.forward;
                    playerPos += pushDir * 0.45f;
                    tv.speed = 0f;
                    return true;
                }
            }
            return false;
        }

        private void SpawnTrafficAt(float x, bool oncoming)
        {
            if (x < 12f || x > currentWorld.length - 35f) return;
            foreach (var tv in pool)
            {
                if (tv.active) continue;
                foreach (var other in pool)
                {
                    if (other.active && Mathf.Abs(other.x - x) < 18f) return;
                }

                tv.active = true;
                tv.x = x;
                tv.dir = oncoming ? -1f : 1f;
                // Strictly separated right-hand / left-hand traffic lanes!
                tv.laneOffset = oncoming ? currentWorld.roadHalfWidth * 0.50f : -currentWorld.roadHalfWidth * 0.50f;
                tv.z = currentWorld.GetRoadCenterZ(x) + tv.laneOffset;
                tv.speed = Random.Range(8.5f, 13.5f);
                tv.root.transform.position = new Vector3(tv.x, currentWorld.GetHeight(tv.x, tv.z), tv.z);
                tv.root.SetActive(true);
                break;
            }
        }

        private TrafficVehicle CreateTrafficVehicle(int idx, GameAssetCatalog catalog)
        {
            if (catalog != null)
            {
                string key = TrafficKeys[idx % TrafficKeys.Length];
                var prefab = catalog.GetVehicle(key);
                if (prefab != null)
                {
                    var holder = new GameObject($"Traffic_{key}_{idx}");
                    holder.transform.SetParent(poolParent, false);
                    var inst = Instantiate(prefab, holder.transform);
                    inst.transform.localScale = Vector3.one * 1.6f;

                    Material vehMat = catalog.GetPackMaterial("mat_vehicles");
                    if (vehMat != null)
                    {
                        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                            r.sharedMaterial = vehMat;
                    }

                    // Align mesh nose along +Z and rest wheels on y = 0
                    var renderers = inst.GetComponentsInChildren<Renderer>(true);
                    if (renderers.Length > 0)
                    {
                        Bounds b = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                        if (b.size.x > b.size.z * 1.12f)
                        {
                            inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                            b = renderers[0].bounds;
                            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                        }
                        inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                    }
                    return new TrafficVehicle { root = holder };
                }
            }

            var root = new GameObject($"TrafficCar_{idx}");
            root.transform.SetParent(poolParent, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0, 0.9f, 0);
            body.transform.localScale = new Vector3(1.85f, 1.0f, 4.0f);
            Destroy(body.GetComponent<Collider>());
            return new TrafficVehicle { root = root };
        }
    }
}
