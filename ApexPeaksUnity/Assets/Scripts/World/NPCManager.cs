using System.Collections.Generic;
using UnityEngine;

namespace ApexPeaks
{
    public class NPCManager : MonoBehaviour
    {
        private class PooledNPC
        {
            public GameObject root;
            public float x;
            public float zOffset;
            public float dir;
            public float speed;
            public float idleTimer;
            public float walkPhase;
            public Transform leftLeg;
            public Transform rightLeg;
            public Animator anim;
            public bool active;
        }

        [Header("Pooling Limits")]
        public int poolSize = 20;
        public float spawnAhead = 105f;
        public float despawnBehind = 45f;

        private readonly List<PooledNPC> pool = new List<PooledNPC>();
        private WorldDef currentWorld;
        private Transform poolParent;

        public void Initialize(WorldDef world)
        {
            currentWorld = world;
            if (poolParent != null) Destroy(poolParent.gameObject);
            pool.Clear();

            poolParent = new GameObject("NPCPool").transform;
            poolParent.SetParent(transform, false);

            var catalog = GameAssetCatalog.Load();
            for (int i = 0; i < poolSize; i++)
            {
                var npc = CreateNPCObject(i, catalog);
                npc.root.SetActive(false);
                npc.active = false;
                pool.Add(npc);
            }

            // Immediately populate sidewalks near start so world feels alive at frame 1
            for (int i = 0; i < 14 && i < pool.Count; i++)
            {
                SpawnNear(18f + i * 8.5f);
            }
        }

        public void UpdateNPCs(float playerX, float dt)
        {
            if (currentWorld == null) return;

            int activeCount = 0;
            foreach (var npc in pool)
            {
                if (!npc.active) continue;
                if (npc.x < playerX - despawnBehind || npc.x > playerX + spawnAhead + 45f)
                {
                    npc.active = false;
                    npc.root.SetActive(false);
                    continue;
                }

                activeCount++;
                if (npc.idleTimer > 0f)
                {
                    npc.idleTimer -= dt;
                    if (npc.anim != null) npc.anim.SetFloat("Speed", 0f);
                    if (npc.leftLeg != null) npc.leftLeg.localRotation = Quaternion.identity;
                    if (npc.rightLeg != null) npc.rightLeg.localRotation = Quaternion.identity;
                }
                else
                {
                    npc.x += npc.dir * npc.speed * dt;
                    if (npc.anim != null) npc.anim.SetFloat("Speed", npc.speed);
                    if (npc.leftLeg != null && npc.rightLeg != null)
                    {
                        npc.walkPhase += dt * npc.speed * 4.5f;
                        float swing = Mathf.Sin(npc.walkPhase) * 26f;
                        npc.leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
                        npc.rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                    }
                    if (Random.value < 0.004f)
                        npc.idleTimer = Random.Range(1.2f, 3.0f);
                }

                float roadZ = currentWorld.GetRoadCenterZ(npc.x);
                float worldZ = roadZ + npc.zOffset;
                float y = currentWorld.GetRoadElevation(npc.x) + 0.18f; // Stand neatly on raised sidewalk!
                float roadHeading = currentWorld.GetRoadHeadingRad(npc.x) * Mathf.Rad2Deg;

                npc.root.transform.position = new Vector3(npc.x, y, worldZ);
                npc.root.transform.rotation = Quaternion.Euler(0f, (npc.dir >= 0f ? 90f : -90f) - roadHeading, 0f);
            }

            if (activeCount < Mathf.Min(14, poolSize) && Random.value < 0.25f)
            {
                SpawnNear(playerX + Random.Range(24f, spawnAhead));
            }
        }

        private void SpawnNear(float x)
        {
            if (x < 10f || x > currentWorld.length - 15f) return;
            foreach (var npc in pool)
            {
                if (npc.active) continue;
                npc.active = true;
                npc.x = x;
                float side = Random.value > 0.5f ? 1f : -1f;
                npc.zOffset = side * (currentWorld.roadHalfWidth + Random.Range(1.1f, 2.2f));
                npc.dir = Random.value > 0.5f ? 1f : -1f;
                npc.speed = Random.Range(1.3f, 2.2f);
                npc.idleTimer = Random.value < 0.25f ? Random.Range(0.8f, 2.2f) : 0f;

                float worldZ = currentWorld.GetRoadCenterZ(npc.x) + npc.zOffset;
                npc.root.transform.position = new Vector3(npc.x, currentWorld.GetRoadElevation(npc.x) + 0.18f, worldZ);
                npc.root.SetActive(true);
                break;
            }
        }

        private PooledNPC CreateNPCObject(int idx, GameAssetCatalog catalog)
        {
            if (catalog != null && catalog.npcs.Count > 0)
            {
                var prefab = catalog.npcs[idx % catalog.npcs.Count].prefab;
                if (prefab != null)
                {
                    var holder = new GameObject($"NPC_{idx}");
                    holder.transform.SetParent(poolParent, false);

                    var inst = Instantiate(prefab, holder.transform);
                    inst.transform.localScale = Vector3.one * 0.92f;
                    var npcMat = catalog.GetPackMaterial("mat_npcs");
                    if (npcMat != null)
                    {
                        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                            r.sharedMaterial = npcMat;
                    }

                    // Ground character feet cleanly at y = 0
                    var rends = inst.GetComponentsInChildren<Renderer>(true);
                    if (rends.Length > 0)
                    {
                        Bounds b = rends[0].bounds;
                        for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                        inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                    }

                    return new PooledNPC
                    {
                        root = holder,
                        leftLeg = FindChildLike(inst.transform, "leg-left"),
                        rightLeg = FindChildLike(inst.transform, "leg-right"),
                        anim = inst.GetComponentInChildren<Animator>()
                    };
                }
            }

            var root = new GameObject($"NPC_{idx}");
            root.transform.SetParent(poolParent, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0, 0.95f, 0);
            Destroy(body.GetComponent<Collider>());
            return new PooledNPC { root = root };
        }

        private static Transform FindChildLike(Transform root, string key)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.ToLower().Contains(key)) return t;
            return null;
        }
    }
}
