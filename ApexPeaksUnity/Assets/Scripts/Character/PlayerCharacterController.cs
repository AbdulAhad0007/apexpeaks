using UnityEngine;

namespace ApexPeaks
{
    public class PlayerCharacterController : MonoBehaviour
    {
        public float walkSpeed = 4.6f;
        public float runSpeed = 8.4f;
        public float jumpForce = 7.2f;
        public bool isActive = false;

        public Vector2 moveInput;
        public bool runPressed;
        public bool jumpPressed;

        private Transform modelRoot;
        private Animator anim;
        private Transform leftLeg, rightLeg, leftArm, rightArm;
        private float velY;
        private bool grounded = true;
        private float animPhase;
        private WorldDef currentWorld;
        private int loadedCharIndex = -1;

        public void Initialize(WorldDef world)
        {
            currentWorld = world;
            EnsureModelBuilt();
            gameObject.SetActive(false);
            isActive = false;
        }

        public void RefreshAppearance()
        {
            if (modelRoot != null)
            {
                Destroy(modelRoot.gameObject);
                modelRoot = null;
            }
            EnsureModelBuilt();
        }

        public void SpawnOutsideVehicle(Vector3 vehiclePos, Vector3 vehicleRight)
        {
            EnsureModelBuilt();
            Vector3 spawn = vehiclePos - vehicleRight * 2.5f;
            if (currentWorld != null)
                spawn.y = currentWorld.GetHeight(spawn.x, spawn.z);
            transform.position = spawn;
            transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            velY = 0f;
            grounded = true;
            isActive = true;
            gameObject.SetActive(true);
        }

        public void HideInsideVehicle()
        {
            isActive = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!isActive || currentWorld == null) return;
            float dt = Time.deltaTime;

            float h = moveInput.x;
            float v = moveInput.y;
            if (Mathf.Abs(h) < 0.05f && Mathf.Abs(v) < 0.05f)
            {
                h = Input.GetAxisRaw("Horizontal");
                v = Input.GetAxisRaw("Vertical");
            }

            bool run = runPressed || Input.GetKey(KeyCode.LeftShift);
            bool jump = jumpPressed || Input.GetKeyDown(KeyCode.Space);
            jumpPressed = false;

            Transform camT = Camera.main != null ? Camera.main.transform : null;
            Vector3 camFwd = camT != null ? camT.forward : Vector3.forward;
            Vector3 camRight = camT != null ? camT.right : Vector3.right;
            camFwd.y = 0f; camRight.y = 0f;
            camFwd.Normalize(); camRight.Normalize();

            Vector3 dir = (camFwd * v + camRight * h);
            float mag = Mathf.Clamp01(dir.magnitude);
            float spd = run ? runSpeed : walkSpeed;

            if (mag > 0.05f)
            {
                dir.Normalize();
                transform.position += dir * (spd * mag * dt);
                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-12f * dt));
            }

            // Animate via Animator if UniversalHumanoid is loaded, else fallback limb animation
            if (anim != null)
            {
                anim.SetFloat("Speed", mag > 0.05f ? spd * mag : 0f);
            }
            else if (leftLeg != null)
            {
                if (mag > 0.05f)
                {
                    animPhase += dt * (run ? 13f : 8f);
                    float swing = Mathf.Sin(animPhase) * (run ? 38f : 24f);
                    leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
                    rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                    leftArm.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 0f);
                    rightArm.localRotation = Quaternion.Euler(swing * 0.7f, 0f, 0f);
                }
                else
                {
                    leftLeg.localRotation = Quaternion.Lerp(leftLeg.localRotation, Quaternion.identity, dt * 10f);
                    rightLeg.localRotation = Quaternion.Lerp(rightLeg.localRotation, Quaternion.identity, dt * 10f);
                    leftArm.localRotation = Quaternion.Lerp(leftArm.localRotation, Quaternion.identity, dt * 10f);
                    rightArm.localRotation = Quaternion.Lerp(rightArm.localRotation, Quaternion.identity, dt * 10f);
                }
            }

            // Gravity & 3D terrain ground check
            velY -= 19.6f * dt;
            if (grounded && jump)
            {
                velY = jumpForce;
                grounded = false;
            }

            Vector3 p = transform.position;
            p.y += velY * dt;
            float groundY = currentWorld.GetHeight(p.x, p.z);
            if (p.y <= groundY)
            {
                p.y = groundY;
                velY = 0f;
                grounded = true;
            }
            transform.position = p;
        }

        private void EnsureModelBuilt()
        {
            int avatarIdx = SaveManager.Data != null ? SaveManager.Data.profile.avatarIndex : 0;
            if (modelRoot != null && loadedCharIndex == avatarIdx) return;

            if (modelRoot != null) Destroy(modelRoot.gameObject);
            loadedCharIndex = avatarIdx;
            anim = null;
            leftLeg = rightLeg = leftArm = rightArm = null;

            var catalog = GameAssetCatalog.Load();
            if (catalog != null && catalog.characters.Count > 0)
            {
                int idx = Mathf.Abs(avatarIdx) % catalog.characters.Count;
                var prefab = catalog.characters[idx].prefab;
                if (prefab != null)
                {
                    var inst = Instantiate(prefab, transform);
                    inst.name = "CharacterModel";
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.identity;
                    inst.transform.localScale = Vector3.one * 0.88f;
                    modelRoot = inst.transform;
                    leftLeg = FindChildLike(modelRoot, "leg-left");
                    rightLeg = FindChildLike(modelRoot, "leg-right");
                    leftArm = FindChildLike(modelRoot, "arm-left");
                    rightArm = FindChildLike(modelRoot, "arm-right");
                    return;
                }
            }

            if (catalog != null && catalog.humanoidRigPrefab != null)
            {
                var inst = Instantiate(catalog.humanoidRigPrefab, transform);
                inst.name = "CharacterModel";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                modelRoot = inst.transform;
                anim = inst.GetComponentInChildren<Animator>();
                if (anim != null && catalog.humanoidController != null)
                    anim.runtimeAnimatorController = catalog.humanoidController;
                return;
            }

            BuildFallbackMesh();
        }

        private static Transform FindChildLike(Transform root, string part)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.ToLower().Contains(part)) return t;
            return null;
        }

        private void BuildFallbackMesh()
        {
            modelRoot = new GameObject("CharacterMesh").transform;
            modelRoot.SetParent(transform, false);

            var skin = new Material(Shader.Find("Standard")) { color = new Color(0.88f, 0.72f, 0.58f) };
            var jacket = new Material(Shader.Find("Standard")) { color = new Color(0.16f, 0.45f, 0.85f) };
            var pants = new Material(Shader.Find("Standard")) { color = new Color(0.14f, 0.18f, 0.25f) };

            MakePart(PrimitiveType.Cube, modelRoot, new Vector3(0, 1.15f, 0), new Vector3(0.46f, 0.64f, 0.28f), jacket);
            MakePart(PrimitiveType.Sphere, modelRoot, new Vector3(0, 1.66f, 0), new Vector3(0.32f, 0.34f, 0.32f), skin);

            leftLeg = new GameObject("LeftLeg").transform; leftLeg.SetParent(modelRoot, false); leftLeg.localPosition = new Vector3(-0.12f, 0.82f, 0);
            MakePart(PrimitiveType.Cube, leftLeg, new Vector3(0, -0.40f, 0), new Vector3(0.17f, 0.80f, 0.19f), pants);

            rightLeg = new GameObject("RightLeg").transform; rightLeg.SetParent(modelRoot, false); rightLeg.localPosition = new Vector3(0.12f, 0.82f, 0);
            MakePart(PrimitiveType.Cube, rightLeg, new Vector3(0, -0.40f, 0), new Vector3(0.17f, 0.80f, 0.19f), pants);

            leftArm = new GameObject("LeftArm").transform; leftArm.SetParent(modelRoot, false); leftArm.localPosition = new Vector3(-0.32f, 1.40f, 0);
            MakePart(PrimitiveType.Cube, leftArm, new Vector3(0, -0.28f, 0), new Vector3(0.14f, 0.56f, 0.14f), jacket);

            rightArm = new GameObject("RightArm").transform; rightArm.SetParent(modelRoot, false); rightArm.localPosition = new Vector3(0.32f, 1.40f, 0);
            MakePart(PrimitiveType.Cube, rightArm, new Vector3(0, -0.28f, 0), new Vector3(0.14f, 0.56f, 0.14f), jacket);
        }

        private static void MakePart(PrimitiveType pt, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(pt);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = mat;
            Destroy(go.GetComponent<Collider>());
        }
    }
}
