using System.Collections.Generic;
using UnityEngine;

namespace ApexPeaks
{
    public class VehicleBuilder : MonoBehaviour
    {
        public List<Transform> WheelTransforms { get; private set; } = new List<Transform>();
        public List<Transform> FrontWheelTransforms { get; private set; } = new List<Transform>();
        public Transform DriverHead { get; private set; }
        public GameObject HeadlightObject { get; private set; }
        public Renderer BrakeLightRenderer { get; private set; }
        public Renderer ReverseLightRenderer { get; private set; }

        private Transform currentRoot;
        private readonly List<Quaternion> wheelBaseRot = new List<Quaternion>();

        public void Build(VehicleDef v, Color bodyColor, bool applyCustomTint = false)
        {
            if (currentRoot != null) Destroy(currentRoot.gameObject);
            WheelTransforms.Clear();
            FrontWheelTransforms.Clear();
            wheelBaseRot.Clear();
            DriverHead = null;
            HeadlightObject = null;
            BrakeLightRenderer = null;
            ReverseLightRenderer = null;

            // Measure & align strictly in local zeroed space so parent yaw NEVER causes crab-walking!
            Vector3 savedPos = transform.position;
            Quaternion savedRot = transform.rotation;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            var root = new GameObject("VehicleMesh").transform;
            root.SetParent(transform, false);
            currentRoot = root;

            var catalog = GameAssetCatalog.Load();
            GameObject prefab = catalog != null ? catalog.GetVehicle(v.modelKey) : null;

            if (prefab != null)
                BuildFromPrefab(prefab, v, bodyColor, applyCustomTint, root, catalog);
            else
                BuildFallbackMesh(v, bodyColor, root);

            transform.SetPositionAndRotation(savedPos, savedRot);
        }

        private void BuildFromPrefab(GameObject prefab, VehicleDef v, Color bodyColor, bool applyCustomTint, Transform root, GameAssetCatalog catalog)
        {
            var inst = Instantiate(prefab, root);
            inst.name = v.modelKey;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localScale = Vector3.one * v.modelScale;
            inst.transform.localRotation = Quaternion.identity;

            // Ensure materials are textured & colored
            ApplyCatalogMaterials(inst, catalog, bodyColor, applyCustomTint);

            // Step 1: Align longest horizontal axis along +Z (forward)
            var renderers = inst.GetComponentsInChildren<Renderer>(true);
            Bounds b = CalculateBounds(renderers, Vector3.zero);
            if (b.size.x > b.size.z * 1.12f)
            {
                inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                b = CalculateBounds(renderers, Vector3.zero);
            }

            // Step 2: Check front wheels vs rear wheels along Z so nose ALWAYS points +Z (never reversed!)
            float frontZ = 0f, backZ = 0f;
            bool hasF = false, hasB = false;
            foreach (var r in renderers)
            {
                string n = r.name.ToLower();
                if (n.Contains("front") && n.Contains("wheel")) { frontZ = r.bounds.center.z; hasF = true; }
                else if (n.Contains("back") && n.Contains("wheel") && (n.Contains("left") || n.Contains("right"))) { backZ = r.bounds.center.z; hasB = true; }
            }
            if (hasF && hasB && frontZ < backZ)
            {
                inst.transform.localRotation *= Quaternion.Euler(0f, 180f, 0f);
                b = CalculateBounds(renderers, Vector3.zero);
            }

            // Step 3: Center vehicle on local (0, 0) and rest wheels flush on y = 0
            inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            b = CalculateBounds(renderers, Vector3.zero);

            // Wrap ground wheels cleanly around their center pivots
            foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLower();
                if (n.Contains("wheel") && (n.Contains("left") || n.Contains("right")))
                {
                    var r = t.GetComponent<Renderer>();
                    if (r != null)
                    {
                        var pivot = new GameObject(t.name + "_Pivot").transform;
                        pivot.SetParent(t.parent, false);
                        pivot.position = r.bounds.center;
                        pivot.rotation = Quaternion.identity;
                        t.SetParent(pivot, true);
                        WheelTransforms.Add(pivot);
                        wheelBaseRot.Add(pivot.localRotation);
                        if (n.Contains("front")) FrontWheelTransforms.Add(pivot);
                    }
                }
            }

            // Visible seated driver inside cabin
            var driverPivot = new GameObject("SeatedDriver").transform;
            driverPivot.SetParent(root, false);
            driverPivot.localPosition = new Vector3(-0.30f, Mathf.Max(0.55f, b.size.y * 0.36f), 0.05f);

            GameObject charPrefab = null;
            if (catalog != null && catalog.characters.Count > 0)
            {
                int avatarIdx = SaveManager.Data != null ? SaveManager.Data.profile.avatarIndex : 0;
                charPrefab = catalog.characters[Mathf.Abs(avatarIdx) % catalog.characters.Count].prefab;
            }

            if (charPrefab != null)
            {
                var drv = Instantiate(charPrefab, driverPivot);
                drv.transform.localPosition = Vector3.zero;
                drv.transform.localScale = Vector3.one * 0.56f;
                var charMat = catalog.GetPackMaterial("mat_characters");
                if (charMat != null)
                {
                    foreach (var rr in drv.GetComponentsInChildren<Renderer>(true))
                        rr.sharedMaterial = charMat;
                }
                DriverHead = FindChildLike(drv.transform, "head") ?? drv.transform;
            }
            else
            {
                var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.transform.SetParent(driverPivot, false);
                head.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                head.transform.localScale = Vector3.one * 0.28f;
                head.GetComponent<Renderer>().material = MakeMat(new Color(0.88f, 0.72f, 0.58f), 0f, 0.7f);
                Destroy(head.GetComponent<Collider>());
                DriverHead = head.transform;
            }

            float halfLen = Mathf.Max(1.6f, b.extents.z);
            float halfW = Mathf.Max(0.55f, b.extents.x * 0.55f);
            AttachLights(root, halfLen, Mathf.Max(0.52f, b.size.y * 0.35f), halfW);
        }

        private static void ApplyCatalogMaterials(GameObject inst, GameAssetCatalog catalog, Color bodyColor, bool applyCustomTint)
        {
            if (catalog == null) return;
            Material vehMat = catalog.GetPackMaterial("mat_vehicles");

            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null) continue;
                    string mn = m.name.Replace(" (Instance)", "");
                    if (mn == "colormap" && vehMat != null)
                    {
                        mats[i] = applyCustomTint ? new Material(vehMat) { color = Color.Lerp(Color.white, bodyColor, 0.32f) } : vehMat;
                        changed = true;
                    }
                    else
                    {
                        var pack = catalog.GetPackMaterial(mn);
                        if (pack != null)
                        {
                            mats[i] = (applyCustomTint && mn == "red") ? new Material(pack) { color = bodyColor } : pack;
                            changed = true;
                        }
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static Bounds CalculateBounds(Renderer[] renderers, Vector3 fallback)
        {
            if (renderers == null || renderers.Length == 0) return new Bounds(fallback, Vector3.one);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private void AttachLights(Transform root, float halfLen, float lightY, float xSpan)
        {
            var hlGroup = new GameObject("Headlights");
            hlGroup.transform.SetParent(root, false);
            HeadlightObject = hlGroup;

            var frontMat = MakeEmissive(new Color(1f, 0.97f, 0.80f));
            var rearMat = MakeEmissive(new Color(0.85f, 0.12f, 0.12f));

            foreach (float xOff in new[] { -xSpan, xSpan })
            {
                CreateBox("HL", root, new Vector3(xOff, lightY, halfLen), new Vector3(0.24f, 0.14f, 0.08f), frontMat);
                var spot = new GameObject("HeadlightSpot").AddComponent<Light>();
                spot.transform.SetParent(hlGroup.transform, false);
                spot.transform.localPosition = new Vector3(xOff, lightY, halfLen + 0.15f);
                spot.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                spot.type = LightType.Spot;
                spot.range = 44f;
                spot.spotAngle = 54f;
                spot.intensity = 2.8f;

                var tl = CreateBox("TL", root, new Vector3(xOff, lightY, -halfLen), new Vector3(0.28f, 0.14f, 0.08f), rearMat);
                if (xOff < 0f) BrakeLightRenderer = tl.GetComponent<Renderer>();
                else ReverseLightRenderer = tl.GetComponent<Renderer>();
            }
        }

        public void AnimateWheels(float spinDeg, float steerDeg)
        {
            for (int i = 0; i < WheelTransforms.Count; i++)
            {
                var wt = WheelTransforms[i];
                if (wt == null) continue;
                bool isFront = FrontWheelTransforms.Contains(wt);
                wt.localRotation = wheelBaseRot[i] * Quaternion.Euler(spinDeg, isFront ? steerDeg : 0f, 0f);
            }
        }

        private void BuildFallbackMesh(VehicleDef v, Color bodyColor, Transform root)
        {
            var bodyMat = MakeMat(bodyColor, 0.45f, 0.32f);
            var glassMat = MakeMat(new Color(0.06f, 0.09f, 0.16f), 0.85f, 0.15f);
            var tireMat = MakeMat(new Color(0.07f, 0.09f, 0.12f), 0.1f, 0.92f);

            CreateBox("Chassis", root, new Vector3(0, 0.85f, 0), new Vector3(2.0f, 0.9f, 4.2f), bodyMat);
            CreateBox("Cabin", root, new Vector3(0, 1.6f, -0.2f), new Vector3(1.8f, 0.72f, 2.2f), glassMat);

            foreach (float x in new[] { -1.05f, 1.05f })
            foreach (float z in new[] { -1.4f, 1.4f })
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                w.transform.SetParent(root, false);
                w.transform.localPosition = new Vector3(x, v.wheelRadius, z);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                w.transform.localScale = new Vector3(v.wheelRadius * 2f, 0.25f, v.wheelRadius * 2f);
                w.GetComponent<Renderer>().material = tireMat;
                Destroy(w.GetComponent<Collider>());
                WheelTransforms.Add(w.transform);
                wheelBaseRot.Add(w.transform.localRotation);
                if (z > 0f) FrontWheelTransforms.Add(w.transform);
            }
            AttachLights(root, 2.15f, 0.85f, 0.6f);
        }

        private static Transform FindChildLike(Transform root, string key)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.ToLower().Contains(key)) return t;
            return null;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            Destroy(go.GetComponent<Collider>());
            return go;
        }

        private static Material MakeMat(Color c, float metal, float smooth)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Glossiness", 1f - smooth);
            return m;
        }

        private static Material MakeEmissive(Color c)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * 1.4f);
            return m;
        }
    }
}
