#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ApexPeaks.Editor
{
    [InitializeOnLoad]
    public class GameAssetIndexer : AssetPostprocessor
    {
        private const string CatalogPath = "Assets/Resources/GameAssetCatalog.asset";
        private const string ControllerPath = "Assets/Game/Animations/HumanoidCtrl.controller";
        private static bool isRebuilding;

        static GameAssetIndexer()
        {
            EditorApplication.delayCall += () =>
            {
                var existing = AssetDatabase.LoadAssetAtPath<GameAssetCatalog>(CatalogPath);
                if (existing == null || existing.vehicles.Count < 15 || existing.terrainMaterials.Count == 0 || existing.packMaterials.Count == 0)
                    RebuildCatalog();
            };
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (isRebuilding) return;
            foreach (var p in imported)
            {
                if (p.StartsWith("Assets/Game/Textures/") && (p.EndsWith(".jpg") || p.EndsWith(".png")))
                {
                    EditorApplication.delayCall -= RebuildCatalog;
                    EditorApplication.delayCall += RebuildCatalog;
                    break;
                }
            }
        }

        [MenuItem("ApexPeaks/Rebuild Asset Catalog")]
        public static void RebuildCatalog()
        {
            if (isRebuilding) return;
            isRebuilding = true;
            try
            {
                RebuildCatalogInternal();
            }
            finally
            {
                isRebuilding = false;
            }
        }

        private static void RebuildCatalogInternal()
        {
            Directory.CreateDirectory("Assets/Resources");
            Directory.CreateDirectory("Assets/Game/Materials");
            Directory.CreateDirectory("Assets/Game/Animations");

            var catalog = AssetDatabase.LoadAssetAtPath<GameAssetCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<GameAssetCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            // 1. Build all Pack Materials (from extracted colormaps + Poly Haven textures + Nature colors)
            catalog.packMaterials = BuildPackMaterials();

            // 2. Remap every FBX in Assets/Game to its actual textured/colored Material
            RemapAllFbxMaterials(catalog.packMaterials);

            // 3. Collect prefabs
            catalog.vehicles = CollectPrefabs("Assets/Game/Vehicles");
            catalog.characters = CollectPrefabs("Assets/Game/Characters");
            catalog.npcs = CollectPrefabs("Assets/Game/NPCs");
            catalog.roads = CollectPrefabs("Assets/Game/Roads");
            catalog.buildings = CollectPrefabs("Assets/Game/Buildings");
            catalog.shops = CollectPrefabs("Assets/Game/Shops");
            catalog.garages = CollectPrefabs("Assets/Game/Garages");
            catalog.vegetation = CollectPrefabs("Assets/Game/Vegetation");
            catalog.props = CollectPrefabs("Assets/Game/Props");

            catalog.terrainMaterials = BuildPbrMaterials();
            catalog.logoTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/UI/apex_peaks_logo.png");
            BuildAnimatorAndRig(catalog);

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ApexPeaks] Catalog rebuilt with materials: {catalog.vehicles.Count} vehicles, {catalog.npcs.Count} NPCs, {catalog.buildings.Count} buildings, {catalog.vegetation.Count} vegetation, {catalog.packMaterials.Count} pack mats, {catalog.terrainMaterials.Count} terrain PBR mats.");
        }

        private static List<NamedMaterial> BuildPackMaterials()
        {
            var list = new List<NamedMaterial>();

            // Kenney extracted colormap textures
            var texMappings = new (string key, string texFile, float smooth, float metal)[]
            {
                ("mat_vehicles",      "Vehicles_colormap.png",             0.62f, 0.30f),
                ("mat_characters",    "Characters_colormap.png",           0.30f, 0.00f),
                ("mat_npcs",          "NPCs_colormap.png",                 0.30f, 0.00f),
                ("mat_roads",         "Roads_colormap.png",                0.22f, 0.05f),
                ("mat_shops",         "Shops_colormap.png",                0.35f, 0.05f),
                ("mat_bld_com",       "Buildings_Commercial_colormap.png", 0.30f, 0.05f),
                ("mat_bld_sub",       "Buildings_Suburban_colormap.png",   0.25f, 0.02f),
                ("mat_bld_ind",       "Buildings_Industrial_colormap.png", 0.28f, 0.20f),
                ("mat_tankco",        "tankcoBanner.png",                  0.45f, 0.15f),
                ("mat_boulder_01",    "boulder_01_diff.png",               0.15f, 0.00f),
                ("mat_barrier",       "concrete_road_barrier_diff.png",    0.18f, 0.00f),
                ("mat_lamp",          "street_lamp_01_diff.png",           0.55f, 0.65f),
                ("mat_jerrycan",      "plastic_jerrycan_diff.png",         0.45f, 0.05f),
                ("mat_tyre",          "old_tyre_diff.png",                 0.12f, 0.00f),
                ("mat_fir",           "fir_sapling_branches_diff.png",     0.20f, 0.00f),
            };

            foreach (var tm in texMappings)
            {
                string texPath = $"Assets/Game/Textures/Extracted/{tm.texFile}";
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                var mat = GetOrCreateMat($"Assets/Game/Materials/{tm.key}.mat");
                if (tex != null) mat.mainTexture = tex;
                mat.color = Color.white;
                mat.SetFloat("_Glossiness", tm.smooth);
                mat.SetFloat("_Metallic", tm.metal);
                EditorUtility.SetDirty(mat);
                list.Add(new NamedMaterial { key = tm.key, material = mat });
            }

            // Solid PBR colors for Kenney Nature & Racing kit named materials
            var colorMappings = new (string key, Color col, float smooth, float metal)[]
            {
                ("leafsDark",   new Color(0.14f, 0.42f, 0.22f), 0.20f, 0.0f),
                ("leafsGreen",  new Color(0.20f, 0.56f, 0.24f), 0.22f, 0.0f),
                ("leafs",       new Color(0.24f, 0.58f, 0.25f), 0.22f, 0.0f),
                ("leafsFall",   new Color(0.82f, 0.44f, 0.14f), 0.22f, 0.0f),
                ("woodBarkDark",new Color(0.36f, 0.24f, 0.16f), 0.12f, 0.0f),
                ("woodBark",    new Color(0.45f, 0.30f, 0.19f), 0.12f, 0.0f),
                ("wood",        new Color(0.55f, 0.38f, 0.22f), 0.15f, 0.0f),
                ("rock",        new Color(0.44f, 0.45f, 0.47f), 0.15f, 0.0f),
                ("stone",       new Color(0.52f, 0.53f, 0.55f), 0.18f, 0.0f),
                ("carTire",     new Color(0.10f, 0.11f, 0.12f), 0.15f, 0.0f),
                ("glass",       new Color(0.12f, 0.20f, 0.28f), 0.88f, 0.7f),
                ("red",         new Color(0.86f, 0.16f, 0.16f), 0.65f, 0.4f),
                ("grass",       new Color(0.16f, 0.62f, 0.26f), 0.60f, 0.35f),
                ("pylon",       new Color(0.95f, 0.48f, 0.08f), 0.65f, 0.35f),
                ("grey",        new Color(0.68f, 0.71f, 0.75f), 0.45f, 0.25f),
                ("_defaultMat", new Color(0.88f, 0.89f, 0.92f), 0.45f, 0.15f),
            };

            foreach (var cm in colorMappings)
            {
                var mat = GetOrCreateMat($"Assets/Game/Materials/kenney_{cm.key}.mat");
                mat.mainTexture = null;
                mat.color = cm.col;
                mat.SetFloat("_Glossiness", cm.smooth);
                mat.SetFloat("_Metallic", cm.metal);
                EditorUtility.SetDirty(mat);
                list.Add(new NamedMaterial { key = cm.key, material = mat });
            }

            return list;
        }

        private static void RemapAllFbxMaterials(List<NamedMaterial> packMats)
        {
            var map = new Dictionary<string, Material>();
            foreach (var pm in packMats) map[pm.key] = pm.material;

            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Game" });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (mi == null) continue;

                var extMap = mi.GetExternalObjectMap();
                bool changed = false;
                Material targetColormap = null;
                if (path.Contains("/Vehicles/")) map.TryGetValue("mat_vehicles", out targetColormap);
                else if (path.Contains("/Characters/")) map.TryGetValue("mat_characters", out targetColormap);
                else if (path.Contains("/NPCs/")) map.TryGetValue("mat_npcs", out targetColormap);
                else if (path.Contains("/Roads/")) map.TryGetValue("mat_roads", out targetColormap);
                else if (path.Contains("/Shops/")) map.TryGetValue("mat_shops", out targetColormap);
                else if (path.Contains("/Buildings/Commercial/")) map.TryGetValue("mat_bld_com", out targetColormap);
                else if (path.Contains("/Buildings/Suburban/")) map.TryGetValue("mat_bld_sub", out targetColormap);
                else if (path.Contains("/Buildings/Industrial/")) map.TryGetValue("mat_bld_ind", out targetColormap);

                if (targetColormap != null)
                {
                    var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), "colormap");
                    if (!extMap.TryGetValue(key, out var cur) || cur != targetColormap)
                    {
                        mi.AddRemap(key, targetColormap);
                        changed = true;
                    }
                }

                // Remap sub-asset materials (Nature, Racing, Garages, Poly Haven)
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj is Material subMat)
                    {
                        Material replacement = null;
                        if (subMat.name == "tankco") map.TryGetValue("mat_tankco", out replacement);
                        else if (subMat.name.StartsWith("boulder_01")) map.TryGetValue("mat_boulder_01", out replacement);
                        else if (subMat.name.StartsWith("concrete_road_barrier")) map.TryGetValue("mat_barrier", out replacement);
                        else if (subMat.name.StartsWith("street_lamp_01")) map.TryGetValue("mat_lamp", out replacement);
                        else if (subMat.name.StartsWith("plastic_jerrycan")) map.TryGetValue("mat_jerrycan", out replacement);
                        else if (subMat.name.StartsWith("old_tyre")) map.TryGetValue("mat_tyre", out replacement);
                        else if (subMat.name.StartsWith("fir_sapling")) map.TryGetValue("mat_fir", out replacement);
                        else map.TryGetValue(subMat.name, out replacement);

                        if (replacement != null)
                        {
                            var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), subMat.name);
                            if (!extMap.TryGetValue(key, out var cur) || cur != replacement)
                            {
                                mi.AddRemap(key, replacement);
                                changed = true;
                            }
                        }
                    }
                }

                if (changed)
                {
                    mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                    mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
                    mi.SaveAndReimport();
                }
            }
        }

        private static Material GetOrCreateMat(string path)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static List<NamedPrefab> CollectPrefabs(string folder)
        {
            var list = new List<NamedPrefab>();
            if (!AssetDatabase.IsValidFolder(folder)) return list;

            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { folder });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go != null)
                    list.Add(new NamedPrefab { key = Path.GetFileNameWithoutExtension(path), prefab = go });
            }
            return list;
        }

        private static List<NamedMaterial> BuildPbrMaterials()
        {
            var list = new List<NamedMaterial>();
            string[] ids = { "asphalt_01", "asphalt_snow", "aerial_mud_1", "aerial_sand", "aerial_grass_rock", "aerial_rocks_02", "bicolour_gravel", "brick_crosswalk", "cobblestone_floor_01" };

            foreach (var id in ids)
            {
                string diffPath = $"Assets/Game/Textures/{id}_diff.jpg";
                if (!File.Exists(diffPath)) diffPath = $"Assets/Game/Textures/{id}_diff.png";
                var diff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
                if (diff == null) continue;

                string norPath = $"Assets/Game/Textures/{id}_nor.jpg";
                var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);
                if (nor != null)
                {
                    var ti = AssetImporter.GetAtPath(norPath) as TextureImporter;
                    if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        ti.SaveAndReimport();
                        nor = AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);
                    }
                }

                string matPath = $"Assets/Game/Materials/{id}.mat";
                var mat = GetOrCreateMat(matPath);
                mat.mainTexture = diff;
                if (nor != null)
                {
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_BumpMap", nor);
                }
                mat.SetFloat("_Glossiness", id.Contains("snow") || id.Contains("asphalt") ? 0.35f : 0.16f);
                EditorUtility.SetDirty(mat);

                list.Add(new NamedMaterial { key = id, material = mat });
            }
            return list;
        }

        private static void BuildAnimatorAndRig(GameAssetCatalog catalog)
        {
            string rigPath = "Assets/Game/Animations/UniversalHumanoid.fbx";
            var rigGo = AssetDatabase.LoadAssetAtPath<GameObject>(rigPath);
            if (rigGo == null) return;

            var mi = AssetImporter.GetAtPath(rigPath) as ModelImporter;
            if (mi != null && mi.animationType != ModelImporterAnimationType.Human)
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.SaveAndReimport();
                rigGo = AssetDatabase.LoadAssetAtPath<GameObject>(rigPath);
            }
            catalog.humanoidRigPrefab = rigGo;

            var clips = new List<AnimationClip>();
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(rigPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    clips.Add(clip);
            }
            if (clips.Count == 0) return;

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (ctrl == null)
            {
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
                var sm = ctrl.layers[0].stateMachine;

                AnimationClip idleClip = FindClip(clips, "Idle") ?? clips[0];
                AnimationClip walkClip = FindClip(clips, "Walk") ?? clips[0];
                AnimationClip runClip = FindClip(clips, "Run") ?? FindClip(clips, "Sprint") ?? walkClip;

                var sIdle = sm.AddState("Idle"); sIdle.motion = idleClip;
                var sWalk = sm.AddState("Walk"); sWalk.motion = walkClip;
                var sRun = sm.AddState("Run");   sRun.motion = runClip;
                sm.defaultState = sIdle;

                var t1 = sIdle.AddTransition(sWalk); t1.AddCondition(AnimatorConditionMode.Greater, 0.2f, "Speed"); t1.hasExitTime = false; t1.duration = 0.15f;
                var t2 = sWalk.AddTransition(sIdle); t2.AddCondition(AnimatorConditionMode.Less, 0.2f, "Speed"); t2.hasExitTime = false; t2.duration = 0.15f;
                var t3 = sWalk.AddTransition(sRun);  t3.AddCondition(AnimatorConditionMode.Greater, 5.5f, "Speed"); t3.hasExitTime = false; t3.duration = 0.15f;
                var t4 = sRun.AddTransition(sWalk);  t4.AddCondition(AnimatorConditionMode.Less, 5.5f, "Speed"); t4.hasExitTime = false; t4.duration = 0.15f;
            }
            catalog.humanoidController = ctrl;
        }

        private static AnimationClip FindClip(List<AnimationClip> clips, string keyword)
        {
            foreach (var c in clips)
                if (c.name.ToLower().Contains(keyword.ToLower())) return c;
            return null;
        }
    }
}
#endif
