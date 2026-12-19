using System.Collections.Generic;
using UnityEngine;

namespace ApexPeaks
{
    public class TerrainGenerator : MonoBehaviour
    {
        private class CoinItem { public Vector3 pos; public GameObject go; public bool collected; }
        private class FuelItem { public Vector3 pos; public GameObject go; public bool collected; }
        private class CheckpointItem { public float x; public bool reached; }

        private readonly List<CoinItem> coins = new List<CoinItem>();
        private readonly List<FuelItem> fuels = new List<FuelItem>();
        private readonly List<CheckpointItem> checkpoints = new List<CheckpointItem>();
        private GameObject worldRoot;
        private Material skyboxMat;

        public void BuildWorld(WorldDef world)
        {
            if (worldRoot != null) Destroy(worldRoot);
            coins.Clear();
            fuels.Clear();
            checkpoints.Clear();
            WorldInteractionManager.Instance?.ClearZones();

            worldRoot = new GameObject("WorldRoot");
            worldRoot.transform.SetParent(transform, false);

            var catalog = GameAssetCatalog.Load();

            SetupHighGraphicsAtmosphere(world);
            BuildTerrainRoadAndMarkings(world, catalog);
            PopulateEnvironmentAndBuildings(world, catalog);
            SpawnInteractiveLocations(world, catalog);
            SpawnPickupsAndCheckpoints(world, catalog);
        }

        private void SetupHighGraphicsAtmosphere(WorldDef world)
        {
            // Real Procedural Skybox for high-graphics horizon & sun disc
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                if (skyboxMat == null) skyboxMat = new Material(skyShader);
                skyboxMat.SetFloat("_SunSize", world.isNight ? 0.015f : 0.045f);
                skyboxMat.SetFloat("_SunSizeConvergence", 5f);
                skyboxMat.SetFloat("_AtmosphereThickness", world.isNight ? 0.35f : 1.05f);
                skyboxMat.SetColor("_SkyTint", world.skyColor);
                skyboxMat.SetColor("_GroundColor", world.groundColor);
                skyboxMat.SetFloat("_Exposure", world.isNight ? 0.35f : 1.25f);
                RenderSettings.skybox = skyboxMat;
                if (Camera.main != null) Camera.main.clearFlags = CameraClearFlags.Skybox;
            }
            else if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = world.skyColor;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = world.fogColor;
            RenderSettings.fogDensity = world.fogDensity * 0.75f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = world.isNight ? new Color(0.18f, 0.24f, 0.38f) : Color.Lerp(world.skyColor, Color.white, 0.35f);
            RenderSettings.ambientEquatorColor = world.isNight ? new Color(0.12f, 0.16f, 0.24f) : new Color(0.60f, 0.64f, 0.68f);
            RenderSettings.ambientGroundColor = world.groundColor * 0.7f;
            DynamicGI.UpdateEnvironment();
        }

        private void BuildTerrainRoadAndMarkings(WorldDef world, GameAssetCatalog catalog)
        {
            float startX = -45f;
            float endX = world.length + 140f;
            float stepX = 3.0f;
            int rowsX = Mathf.FloorToInt((endX - startX) / stepX);

            // Wide valley/terrain grid with a cleanly depressed flat roadbed so terrain NEVER pokes onto the road!
            float hw = world.roadHalfWidth;
            float[] zOffsets = { -68f, -40f, -20f, -hw - 3.6f, -hw - 0.5f, 0f, hw + 0.5f, hw + 3.6f, 20f, 40f, 68f };
            int colsZ = zOffsets.Length;

            var tVerts = new Vector3[(rowsX + 1) * colsZ];
            var tUVs = new Vector2[(rowsX + 1) * colsZ];
            var tTris = new int[rowsX * (colsZ - 1) * 6];

            var rVerts = new Vector3[(rowsX + 1) * 2];
            var rUVs = new Vector2[(rowsX + 1) * 2];
            var rTris = new int[rowsX * 6];

            // Sidewalks on both sides (+0.18m high concrete curbs)
            var swLVerts = new Vector3[(rowsX + 1) * 2];
            var swRVerts = new Vector3[(rowsX + 1) * 2];
            var swUVs = new Vector2[(rowsX + 1) * 2];

            // White edge stripes + Yellow center line
            var lineLVerts = new Vector3[(rowsX + 1) * 2];
            var lineRVerts = new Vector3[(rowsX + 1) * 2];
            var centerVerts = new Vector3[(rowsX + 1) * 2];

            for (int ix = 0; ix <= rowsX; ix++)
            {
                float x = startX + ix * stepX;
                float rcZ = world.GetRoadCenterZ(x);
                float roadY = world.GetRoadElevation(x);

                for (int iz = 0; iz < colsZ; iz++)
                {
                    float zOff = zOffsets[iz];
                    float z = rcZ + zOff;
                    // Strictly depress terrain bed underneath road + sidewalks so zero terrain stones appear on road!
                    float y = (Mathf.Abs(zOff) <= hw + 3.65f) ? (roadY - 0.35f) : world.GetHeight(x, z);

                    int vIdx = ix * colsZ + iz;
                    tVerts[vIdx] = new Vector3(x, y, z);
                    tUVs[vIdx] = new Vector2(x * 0.16f, z * 0.16f);

                    if (ix < rowsX && iz < colsZ - 1)
                    {
                        int a = vIdx, b = vIdx + 1, c = vIdx + colsZ, d = vIdx + colsZ + 1;
                        int ti = (ix * (colsZ - 1) + iz) * 6;
                        tTris[ti] = a; tTris[ti + 1] = c; tTris[ti + 2] = b;
                        tTris[ti + 3] = b; tTris[ti + 4] = c; tTris[ti + 5] = d;
                    }
                }

                // Road ribbon
                rVerts[ix * 2] = new Vector3(x, roadY + 0.02f, rcZ - hw);
                rVerts[ix * 2 + 1] = new Vector3(x, roadY + 0.02f, rcZ + hw);
                rUVs[ix * 2] = new Vector2(x * 0.25f, 0f);
                rUVs[ix * 2 + 1] = new Vector2(x * 0.25f, 2f);

                // Sidewalks
                swLVerts[ix * 2] = new Vector3(x, roadY + 0.18f, rcZ - hw - 3.4f);
                swLVerts[ix * 2 + 1] = new Vector3(x, roadY + 0.18f, rcZ - hw);
                swRVerts[ix * 2] = new Vector3(x, roadY + 0.18f, rcZ + hw);
                swRVerts[ix * 2 + 1] = new Vector3(x, roadY + 0.18f, rcZ + hw + 3.4f);
                swUVs[ix * 2] = new Vector2(x * 0.3f, 0f);
                swUVs[ix * 2 + 1] = new Vector2(x * 0.3f, 1f);

                // Crisp road stripes
                lineLVerts[ix * 2] = new Vector3(x, roadY + 0.04f, rcZ - hw + 0.25f);
                lineLVerts[ix * 2 + 1] = new Vector3(x, roadY + 0.04f, rcZ - hw + 0.45f);
                lineRVerts[ix * 2] = new Vector3(x, roadY + 0.04f, rcZ + hw - 0.45f);
                lineRVerts[ix * 2 + 1] = new Vector3(x, roadY + 0.04f, rcZ + hw - 0.25f);
                centerVerts[ix * 2] = new Vector3(x, roadY + 0.04f, rcZ - 0.12f);
                centerVerts[ix * 2 + 1] = new Vector3(x, roadY + 0.04f, rcZ + 0.12f);

                if (ix < rowsX)
                {
                    int a = ix * 2, b = a + 1, c = a + 2, d = a + 3;
                    int ti = ix * 6;
                    rTris[ti] = a; rTris[ti + 1] = c; rTris[ti + 2] = b;
                    rTris[ti + 3] = b; rTris[ti + 4] = c; rTris[ti + 5] = d;
                }
            }

            Material terrMat = catalog != null ? catalog.GetTerrainMaterial(world.terrainMatKey) : null;
            terrMat = terrMat != null ? new Material(terrMat) { color = Color.Lerp(Color.white, world.groundColor, 0.15f) }
                                      : new Material(Shader.Find("Standard")) { color = world.groundColor };
            CreateMeshObj("Terrain", worldRoot.transform, tVerts, tUVs, tTris, terrMat);

            Material roadMat = catalog != null ? catalog.GetTerrainMaterial(world.roadMatKey) : null;
            roadMat = roadMat != null ? new Material(roadMat) : new Material(Shader.Find("Standard")) { color = world.roadColor };
            CreateMeshObj("Road", worldRoot.transform, rVerts, rUVs, rTris, roadMat);

            Material swMat = catalog != null ? catalog.GetTerrainMaterial("cobblestone_floor_01") : null;
            swMat = swMat != null ? new Material(swMat) : new Material(Shader.Find("Standard")) { color = new Color(0.65f, 0.66f, 0.68f) };
            CreateMeshObj("SidewalkL", worldRoot.transform, swLVerts, swUVs, rTris, swMat);
            CreateMeshObj("SidewalkR", worldRoot.transform, swRVerts, swUVs, rTris, swMat);

            var whiteLineMat = new Material(Shader.Find("Standard")) { color = new Color(0.95f, 0.96f, 0.98f) };
            var yellowLineMat = new Material(Shader.Find("Standard")) { color = new Color(0.98f, 0.78f, 0.10f) };
            CreateMeshObj("EdgeLineL", worldRoot.transform, lineLVerts, swUVs, rTris, whiteLineMat);
            CreateMeshObj("EdgeLineR", worldRoot.transform, lineRVerts, swUVs, rTris, whiteLineMat);
            CreateMeshObj("CenterLine", worldRoot.transform, centerVerts, swUVs, rTris, yellowLineMat);

            if (world.stageNumber == 5 || world.stageNumber == 8 || world.stageNumber == 12)
            {
                var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
                water.name = "WaterPlane";
                water.transform.SetParent(worldRoot.transform, false);
                water.transform.position = new Vector3(world.length * 0.5f, -1.6f, 34f);
                water.transform.localScale = new Vector3(world.length * 0.12f, 1f, 8f);
                var wMat = new Material(Shader.Find("Standard")) { color = new Color(0.10f, 0.45f, 0.65f) };
                wMat.SetFloat("_Glossiness", 0.92f);
                water.GetComponent<Renderer>().material = wMat;
                Destroy(water.GetComponent<Collider>());
            }
        }

        private void PopulateEnvironmentAndBuildings(WorldDef world, GameAssetCatalog catalog)
        {
            var lampPrefab = catalog != null ? catalog.GetProp("street_lamp_01") ?? catalog.GetRoad("light-curved") : null;
            var barrierPrefab = catalog != null ? catalog.GetProp("concrete_road_barrier") ?? catalog.GetRoad("construction-barrier") : null;

            for (float x = 16f; x < world.length + 40f; x += 14f)
            {
                float rcZ = world.GetRoadCenterZ(x);
                float roadY = world.GetRoadElevation(x);
                float heading = world.GetRoadHeadingRad(x) * Mathf.Rad2Deg;

                // Streetlights along both city/village/highway roads
                if (lampPrefab != null && ((int)x % 28 == 16))
                {
                    float lz = rcZ - world.roadHalfWidth - 0.6f;
                    var lamp = SpawnGrounded(lampPrefab, new Vector3(x, roadY + 0.18f, lz), Quaternion.Euler(0f, -heading, 0f),
                        lampPrefab.name.Contains("street_lamp") ? 1.15f : 3.2f, catalog);
                    if (world.isNight && lamp != null)
                    {
                        var pl = new GameObject("LampLight").AddComponent<Light>();
                        pl.transform.SetParent(lamp.transform, false);
                        pl.transform.localPosition = new Vector3(0f, 4.2f, 0.5f);
                        pl.type = LightType.Point;
                        pl.range = 24f;
                        pl.intensity = 2.4f;
                        pl.color = new Color(1f, 0.85f, 0.55f);
                    }
                }

                // Roadside barriers only on sharp curves
                if (barrierPrefab != null && Mathf.Abs(rcZ) > 7f && ((int)x % 28 == 0))
                {
                    float bz = rcZ + (rcZ > 0 ? world.roadHalfWidth + 0.35f : -world.roadHalfWidth - 0.35f);
                    SpawnGrounded(barrierPrefab, new Vector3(x, roadY + 0.18f, bz), Quaternion.Euler(0f, -heading, 0f),
                        barrierPrefab.name.Contains("concrete") ? 1.0f : 2.5f, catalog);
                }

                // Buildings, trees & props STRICTLY outside the sidewalk (never near the asphalt!)
                foreach (float side in new[] { -1f, 1f })
                {
                    float sx = x + Random.Range(-2f, 2f);
                    float exactRcZ = world.GetRoadCenterZ(sx);
                    bool isUrban = world.propType == PropType.City || world.propType == PropType.Village || world.propType == PropType.Industrial;
                    float distOut = world.roadHalfWidth + (isUrban ? Random.Range(6.5f, 14f) : Random.Range(7.5f, 24f));
                    float pz = exactRcZ + side * distOut;
                    float py = world.GetHeight(sx, pz);

                    GameObject prefab = PickBiomePrefab(world.propType, catalog);
                    if (prefab != null)
                    {
                        float sc = GetPrefabScale(prefab.name);
                        float rotY = isUrban ? (side > 0 ? 180f : 0f) - world.GetRoadHeadingRad(sx) * Mathf.Rad2Deg : Random.Range(0f, 360f);
                        SpawnGrounded(prefab, new Vector3(sx, py, pz), Quaternion.Euler(0f, rotY, 0f), sc, catalog);
                    }
                }
            }
        }

        private void SpawnInteractiveLocations(WorldDef world, GameAssetCatalog catalog)
        {
            // Place shops & stations starting right near the player (`45m`, `95m`, `145m`...) so immediately visible!
            var specs = new (float xPos, string title, ShopType type, string modelKey, float scale, Color signCol)[]
            {
                (55f,  "PETROL STATION", ShopType.PetrolStation, "pitsOffice",    7.8f, new Color(0.95f, 0.25f, 0.18f)),
                (105f, "APEX GARAGE",    ShopType.Garage,        "pitsGarage",    7.8f, new Color(0.98f, 0.52f, 0.10f)),
                (160f, "ROADSIDE DINER", ShopType.Restaurant,    "com_building-a",7.2f, new Color(0.88f, 0.30f, 0.15f)),
                (220f, "MOUNTAIN CAFE",  ShopType.Cafe,          "com_building-b",7.2f, new Color(0.20f, 0.65f, 0.85f)),
                (285f, "BARBER SHOP",    ShopType.Barber,        "com_building-c",7.2f, new Color(0.32f, 0.48f, 0.90f)),
                (350f, "STYLE BOUTIQUE", ShopType.Clothing,      "com_building-d",7.2f, new Color(0.76f, 0.30f, 0.78f)),
                (420f, "SUPERMARKET",    ShopType.Supermarket,   "com_building-e",7.2f, new Color(0.16f, 0.72f, 0.38f)),
                (490f, "CAR WASH",       ShopType.CarWash,       "pitsGarage",    7.2f, new Color(0.15f, 0.75f, 0.85f)),
                (680f, "PETROL STATION", ShopType.PetrolStation, "pitsOffice",    7.8f, new Color(0.95f, 0.25f, 0.18f)),
                (880f, "APEX GARAGE",    ShopType.Garage,        "pitsGarage",    7.8f, new Color(0.98f, 0.52f, 0.10f)),
                (1080f,"PETROL STATION", ShopType.PetrolStation, "pitsOffice",    7.8f, new Color(0.95f, 0.25f, 0.18f)),
            };

            foreach (var s in specs)
            {
                if (s.xPos > world.length - 45f) continue;
                float rcZ = world.GetRoadCenterZ(s.xPos);
                float z = rcZ + world.roadHalfWidth + 6.8f;
                float y = world.GetRoadElevation(s.xPos);
                float heading = world.GetRoadHeadingRad(s.xPos) * Mathf.Rad2Deg;

                GameObject prefab = catalog != null
                    ? (catalog.GetGarage(s.modelKey) ?? catalog.GetBuilding(s.modelKey) ?? catalog.GetBuilding("com_building-a"))
                    : null;

                if (prefab != null)
                {
                    SpawnGrounded(prefab, new Vector3(s.xPos, y + 0.15f, z), Quaternion.Euler(0f, 180f - heading, 0f), s.scale, catalog);
                }

                // Glowing bay pad on sidewalk edge + colored roadside sign pillar
                Vector3 zonePos = new Vector3(s.xPos, y + 0.2f, rcZ + world.roadHalfWidth + 1.4f);
                var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pad.name = $"ZonePad_{s.title}";
                pad.transform.SetParent(worldRoot.transform, false);
                pad.transform.position = zonePos;
                pad.transform.localScale = new Vector3(3.8f, 0.06f, 3.8f);
                var bMat = new Material(Shader.Find("Standard")) { color = s.signCol };
                bMat.EnableKeyword("_EMISSION");
                bMat.SetColor("_EmissionColor", s.signCol * 0.9f);
                pad.GetComponent<Renderer>().material = bMat;
                Destroy(pad.GetComponent<Collider>());

                // Tall sign board so driver can spot shops from far away
                MakeBox(worldRoot.transform, new Vector3(s.xPos, y + 3.2f, rcZ + world.roadHalfWidth + 3.2f), new Vector3(2.8f, 1.1f, 0.25f), bMat);

                WorldInteractionManager.Instance?.RegisterZone(s.title, s.type, zonePos, 11.0f);
            }
        }

        private GameObject SpawnGrounded(GameObject prefab, Vector3 pos, Quaternion rot, float scale, GameAssetCatalog catalog)
        {
            var holder = new GameObject(prefab.name);
            holder.transform.SetParent(worldRoot.transform, false);
            holder.transform.position = pos;
            holder.transform.rotation = rot;

            var inst = Instantiate(prefab, holder.transform);
            inst.transform.localScale = Vector3.one * scale;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;

            ApplyMaterials(inst, prefab.name, catalog);

            var rends = inst.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                inst.transform.position += new Vector3(0f, pos.y - b.min.y, 0f);
            }
            return holder;
        }

        private static void ApplyMaterials(GameObject inst, string key, GameAssetCatalog catalog)
        {
            if (catalog == null) return;
            Material defaultMat = null;
            if (key.StartsWith("com_")) defaultMat = catalog.GetPackMaterial("mat_bld_com");
            else if (key.StartsWith("sub_")) defaultMat = catalog.GetPackMaterial("mat_bld_sub");
            else if (key.StartsWith("ind_")) defaultMat = catalog.GetPackMaterial("mat_bld_ind");
            else if (key.Contains("road") || key.Contains("light-curved") || key.Contains("construction")) defaultMat = catalog.GetPackMaterial("mat_roads");

            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    string mn = m.name.Replace(" (Instance)", "");
                    if (mn == "colormap" && defaultMat != null) { mats[i] = defaultMat; changed = true; }
                    else if (mn == "tankco") { var tm = catalog.GetPackMaterial("mat_tankco"); if (tm != null) { mats[i] = tm; changed = true; } }
                    else if (mn.StartsWith("boulder_01")) { var pm = catalog.GetPackMaterial("mat_boulder_01"); if (pm != null) { mats[i] = pm; changed = true; } }
                    else if (mn.StartsWith("concrete_road_barrier")) { var pm = catalog.GetPackMaterial("mat_barrier"); if (pm != null) { mats[i] = pm; changed = true; } }
                    else if (mn.StartsWith("street_lamp_01")) { var pm = catalog.GetPackMaterial("mat_lamp"); if (pm != null) { mats[i] = pm; changed = true; } }
                    else if (mn.StartsWith("plastic_jerrycan")) { var pm = catalog.GetPackMaterial("mat_jerrycan"); if (pm != null) { mats[i] = pm; changed = true; } }
                    else if (mn.StartsWith("fir_sapling")) { var pm = catalog.GetPackMaterial("mat_fir"); if (pm != null) { mats[i] = pm; changed = true; } }
                    else
                    {
                        var pack = catalog.GetPackMaterial(mn);
                        if (pack != null) { mats[i] = pack; changed = true; }
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private void SpawnPickupsAndCheckpoints(WorldDef world, GameAssetCatalog catalog)
        {
            var coinMat = new Material(Shader.Find("Standard")) { color = new Color(0.98f, 0.80f, 0.08f) };
            coinMat.EnableKeyword("_EMISSION");
            coinMat.SetColor("_EmissionColor", new Color(0.75f, 0.52f, 0.02f) * 0.6f);

            for (float x = 28f; x < world.length - 25f; x += 24f)
            {
                if (Random.value < 0.72f)
                {
                    float z = world.GetRoadCenterZ(x) - world.roadHalfWidth * 0.45f;
                    float y = world.GetRoadElevation(x) + 1.1f;
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.name = "Coin";
                    go.transform.SetParent(worldRoot.transform, false);
                    go.transform.position = new Vector3(x, y, z);
                    go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    go.transform.localScale = new Vector3(1.1f, 0.12f, 1.1f);
                    go.GetComponent<Renderer>().material = coinMat;
                    Destroy(go.GetComponent<Collider>());
                    coins.Add(new CoinItem { pos = new Vector3(x, y, z), go = go });
                }
            }

            var jerryPrefab = catalog != null ? catalog.GetProp("plastic_jerrycan") : null;
            for (float x = 90f; x < world.length - 40f; x += 140f)
            {
                float z = world.GetRoadCenterZ(x) - world.roadHalfWidth * 0.45f;
                float y = world.GetRoadElevation(x) + 0.1f;
                GameObject go = jerryPrefab != null
                    ? SpawnGrounded(jerryPrefab, new Vector3(x, y, z), Quaternion.identity, 2.0f, catalog)
                    : GameObject.CreatePrimitive(PrimitiveType.Cube);
                if (jerryPrefab == null)
                {
                    go.transform.SetParent(worldRoot.transform, false);
                    go.transform.position = new Vector3(x, y + 0.5f, z);
                    Destroy(go.GetComponent<Collider>());
                }
                fuels.Add(new FuelItem { pos = new Vector3(x, y + 0.5f, z), go = go });
            }

            var cpMat = new Material(Shader.Find("Standard")) { color = new Color(0.22f, 0.74f, 0.97f) };
            cpMat.EnableKeyword("_EMISSION");
            cpMat.SetColor("_EmissionColor", new Color(0.01f, 0.52f, 0.78f));
            for (float x = 300f; x < world.length; x += 300f)
            {
                CreateArch(world, x, cpMat, 6.4f);
                checkpoints.Add(new CheckpointItem { x = x });
            }

            var finMat = new Material(Shader.Find("Standard")) { color = new Color(0.98f, 0.80f, 0.08f) };
            finMat.EnableKeyword("_EMISSION");
            finMat.SetColor("_EmissionColor", new Color(0.92f, 0.35f, 0.05f));
            CreateArch(world, world.length, finMat, 8.2f);
        }

        private void Update()
        {
            float rot = 150f * Time.deltaTime;
            foreach (var c in coins)
                if (!c.collected && c.go != null) c.go.transform.Rotate(0f, 0f, rot, Space.Self);
        }

        public int CheckCoins(Vector3 p)
        {
            int gained = 0;
            foreach (var c in coins)
            {
                if (!c.collected && Vector3.Distance(p, c.pos) < 3.2f)
                {
                    c.collected = true;
                    c.go.SetActive(false);
                    gained += 10;
                }
            }
            return gained;
        }

        public bool CheckFuel(Vector3 p)
        {
            foreach (var f in fuels)
            {
                if (!f.collected && Vector3.Distance(p, f.pos) < 3.4f)
                {
                    f.collected = true;
                    f.go.SetActive(false);
                    return true;
                }
            }
            return false;
        }

        public bool CheckCheckpoints(float px)
        {
            foreach (var cp in checkpoints)
            {
                if (!cp.reached && px >= cp.x)
                {
                    cp.reached = true;
                    return true;
                }
            }
            return false;
        }

        private GameObject PickBiomePrefab(PropType pt, GameAssetCatalog catalog)
        {
            if (catalog == null) return null;
            string[] keys = pt switch
            {
                PropType.City => new[] { "com_building-a", "com_building-b", "com_building-c", "com_building-skyscraper-a", "com_building-skyscraper-b", "tree_detailed" },
                PropType.Village => new[] { "sub_building-type-a", "sub_building-type-b", "sub_building-type-c", "sub_building-type-d", "tree_oak", "plant_bushDetailed" },
                PropType.Industrial => new[] { "ind_building-a", "ind_building-b", "ind_building-c", "ind_chimney-large", "ind_detail-tank" },
                PropType.Palm => new[] { "tree_palmDetailedTall", "tree_palmBend", "plant_bushDetailed" },
                PropType.Cactus => new[] { "cactus_tall", "cactus_short", "rock_tallA" },
                PropType.Rock => new[] { "boulder_01", "rock_07", "rock_largeA", "rock_tallA" },
                PropType.Oak => new[] { "tree_detailed", "tree_oak", "tree_oak_fall", "plant_bushDetailed" },
                _ => new[] { "tree_pineTallA_detailed", "tree_pineDefaultA", "fir_sapling", "rock_largeA" }
            };
            for (int tries = 0; tries < 3; tries++)
            {
                string k = keys[Random.Range(0, keys.Length)];
                var found = catalog.GetBuilding(k) ?? catalog.GetVegetation(k) ?? catalog.GetProp(k);
                if (found != null) return found;
            }
            return null;
        }

        private static float GetPrefabScale(string name)
        {
            if (name.Contains("com_building") || name.Contains("ind_")) return 7.0f;
            if (name.Contains("sub_building")) return 6.0f;
            if (name.Contains("boulder_01") || name.Contains("rock_07") || name.Contains("fir_sapling")) return 1.8f;
            return 4.2f;
        }

        private void CreateArch(WorldDef world, float x, Material mat, float h)
        {
            float rcZ = world.GetRoadCenterZ(x);
            float y = world.GetRoadElevation(x);
            float heading = world.GetRoadHeadingRad(x) * Mathf.Rad2Deg;
            float hw = world.roadHalfWidth;

            var arch = new GameObject($"Arch_{x}");
            arch.transform.SetParent(worldRoot.transform, false);
            arch.transform.position = new Vector3(x, y, rcZ);
            arch.transform.rotation = Quaternion.Euler(0f, -heading, 0f);

            MakeBox(arch.transform, new Vector3(0f, h * 0.5f, -hw + 0.4f), new Vector3(0.45f, h, 0.45f), mat);
            MakeBox(arch.transform, new Vector3(0f, h * 0.5f,  hw - 0.4f), new Vector3(0.45f, h, 0.45f), mat);
            MakeBox(arch.transform, new Vector3(0f, h, 0f), new Vector3(0.55f, 0.9f, hw * 2f), mat);
        }

        private static void MakeBox(Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            Destroy(go.GetComponent<Collider>());
        }

        private static void CreateMeshObj(string name, Transform parent, Vector3[] verts, Vector2[] uvs, int[] tris, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            var mesh = new Mesh { vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mf.mesh = mesh;
            mr.material = mat;
        }
    }
}
