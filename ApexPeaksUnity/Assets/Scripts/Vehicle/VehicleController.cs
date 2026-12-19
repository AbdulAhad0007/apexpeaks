using UnityEngine;

namespace ApexPeaks
{
    public enum GearMode { P, R, N, D }

    public class VehicleController : MonoBehaviour
    {
        public VehicleBuilder builder;

        public bool inputGas;
        public bool inputBrake;
        public bool inputNitro;
        public bool inputHandbrake;
        public float inputSteer;
        public GearMode gearMode = GearMode.D;
        public bool manualMode = false;
        public int manualGear = 1;
        public bool headlightsOn = true;

        public string GearDisplay => gearMode == GearMode.D ? $"D{Gear}" : gearMode.ToString();

        public float SpeedX { get; private set; }
        public float DistanceX { get; private set; }
        public float MaxDistance { get; private set; }
        public float Fuel { get; private set; }
        public float FuelMax { get; private set; }
        public float Health { get; private set; } = 100f;
        public float Nitro { get; private set; } = 100f;
        public float RpmRatio { get; private set; } = 0.1f;
        public int Gear { get; private set; } = 1;
        public bool IsNitroActive { get; private set; }
        public int RunCoins { get; private set; }
        public int RunRefuels { get; private set; }
        public int RunCrashes { get; private set; }
        public float RunMaxSpeedKmh { get; private set; }

        private VehicleDef vDef;
        private VehicleStats stats;
        private WorldDef world;
        private TerrainGenerator terrain;

        private Vector3 pos;
        private float velY;
        private float yawDeg = 90f;
        private float pitchDeg;
        private float rollDeg;
        private float wheelRotDeg;
        private float steerVisualDeg;
        private bool grounded;
        private bool active;

        private bool didGarage;
        private bool didShop;
        private float crashCooldown;

        public void Initialize(VehicleDef v, VehicleStats effectiveStats, WorldDef w, TerrainGenerator tg, Color bodyColor, bool applyCustomTint)
        {
            vDef = v;
            stats = effectiveStats;
            world = w;
            terrain = tg;
            manualMode = SaveManager.Data.settings.manualTransmission;

            if (builder == null) builder = gameObject.AddComponent<VehicleBuilder>();
            builder.Build(v, bodyColor, applyCustomTint);

            float startX = 8f;
            float startZ = w.GetRoadCenterZ(startX) - w.roadHalfWidth * 0.45f; // Start in right-hand forward lane!
            pos = new Vector3(startX, w.GetRoadElevation(startX) + 0.10f, startZ);
            yawDeg = 90f - w.GetRoadHeadingRad(startX) * Mathf.Rad2Deg;
            pitchDeg = 0f;
            rollDeg = 0f;
            SpeedX = 0f;
            velY = 0f;
            wheelRotDeg = 0f;
            steerVisualDeg = 0f;
            FuelMax = stats.fuelCap;
            Fuel = FuelMax;
            Health = 100f;
            Nitro = 100f;
            RpmRatio = 0.1f;
            Gear = 1;
            manualGear = 1;
            gearMode = GearMode.D;
            grounded = true;
            RunCoins = 0;
            RunRefuels = 0;
            RunCrashes = 0;
            RunMaxSpeedKmh = 0f;
            MaxDistance = 0f;
            DistanceX = pos.x;
            didGarage = didShop = false;
            crashCooldown = 0f;
            active = true;

            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            ProceduralAudio.Instance?.SetVehicleProfile(v.category);
        }

        public void SetActive(bool isActive) => active = isActive;

        public void RefillFuel()
        {
            Fuel = FuelMax;
            RunRefuels++;
            SaveManager.Data.stats.refuelsDone++;
            if (vDef != null)
                SaveManager.GetUpgrades(vDef.id).careerRefuels++;
        }

        public void RepairVehicle()
        {
            Health = 100f;
            didGarage = true;
        }

        public void MarkShopPurchased() => didShop = true;

        public void SetShowcasePose(float y, float yaw)
        {
            active = false;
            transform.position = new Vector3(0f, y + 0.05f, 0f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private void Update()
        {
            if (!active || vDef == null || world == null) return;

            float dt = Mathf.Min(0.05f, Time.deltaTime);
            if (crashCooldown > 0f) crashCooldown -= dt;

            bool gas = inputGas || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            bool brake = inputBrake || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            bool handbrake = inputHandbrake || Input.GetKey(KeyCode.B);
            bool nitro = inputNitro || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.Space);

            float kbSteer = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                          - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float steerSens = SaveManager.Data != null ? SaveManager.Data.settings.steeringSensitivity : 1f;
            float steer = Mathf.Clamp((inputSteer + kbSteer) * steerSens, -1f, 1f);

            if (Input.GetKeyDown(KeyCode.L)) headlightsOn = !headlightsOn;
            if (Input.GetKeyDown(KeyCode.G))
            {
                gearMode = (GearMode)(((int)gearMode + 1) % 4);
                ProceduralAudio.Instance?.PlayGearShift();
            }
            if (Input.GetKeyDown(KeyCode.H)) ProceduralAudio.Instance?.PlayHorn();
            if (manualMode)
            {
                if (Input.GetKeyDown(KeyCode.E)) { manualGear = Mathf.Min(6, manualGear + 1); ProceduralAudio.Instance?.PlayGearShift(); }
                if (Input.GetKeyDown(KeyCode.Q)) { manualGear = Mathf.Max(1, manualGear - 1); ProceduralAudio.Instance?.PlayGearShift(); }
            }

            if (builder != null)
            {
                if (builder.HeadlightObject != null) builder.HeadlightObject.SetActive(headlightsOn);
                if (builder.BrakeLightRenderer != null)
                    builder.BrakeLightRenderer.material.color = (brake || handbrake) ? new Color(1f, 0.1f, 0.1f) : new Color(0.55f, 0.08f, 0.08f);
                if (builder.ReverseLightRenderer != null)
                    builder.ReverseLightRenderer.material.color = (gearMode == GearMode.R) ? Color.white : new Color(0.45f, 0.45f, 0.45f);
                if (builder.DriverHead != null)
                    builder.DriverHead.localRotation = Quaternion.Euler(0f, steer * 24f, 0f);
            }

            float radYaw = yawDeg * Mathf.Deg2Rad;
            Vector3 fwd = new Vector3(Mathf.Sin(radYaw), 0f, Mathf.Cos(radYaw));
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

            float halfWB = vDef.wheelBase * 0.5f;
            float halfTrack = 1.0f;
            Vector3 pFL = pos + fwd * halfWB - right * halfTrack;
            Vector3 pFR = pos + fwd * halfWB + right * halfTrack;
            Vector3 pRL = pos - fwd * halfWB - right * halfTrack;
            Vector3 pRR = pos - fwd * halfWB + right * halfTrack;

            float hFL = world.GetHeight(pFL.x, pFL.z);
            float hFR = world.GetHeight(pFR.x, pFR.z);
            float hRL = world.GetHeight(pRL.x, pRL.z);
            float hRR = world.GetHeight(pRR.x, pRR.z);

            float avgGround = (hFL + hFR + hRL + hRR) * 0.25f;
            float frontAvg = (hFL + hFR) * 0.5f;
            float rearAvg = (hRL + hRR) * 0.5f;
            float leftAvg = (hFL + hRL) * 0.5f;
            float rightAvg = (hFR + hRR) * 0.5f;

            float targetPitch = -Mathf.Atan2(frontAvg - rearAvg, vDef.wheelBase) * Mathf.Rad2Deg;
            float targetRoll = Mathf.Atan2(leftAvg - rightAvg, halfTrack * 2f) * Mathf.Rad2Deg;

            SurfaceDef surf = GameData.Surfaces[world.surface];
            float distFromRoad = Mathf.Abs(pos.z - world.GetRoadCenterZ(pos.x));
            bool onRoad = distFromRoad <= world.roadHalfWidth;
            float surfaceGrip = onRoad ? surf.grip : surf.grip * 0.78f;
            float grip = surfaceGrip * world.gripMultiplier * stats.grip;

            velY -= 26f * dt;
            if (pos.y <= avgGround + 0.25f && velY <= 2.5f)
            {
                if (pos.y < avgGround)
                {
                    if (velY < -10f && crashCooldown <= 0f)
                    {
                        Health = Mathf.Max(10f, Health - Mathf.Abs(velY) * 0.8f);
                        RunCrashes++;
                        SaveManager.Data.stats.totalCrashes++;
                        crashCooldown = 1.0f;
                        ProceduralAudio.Instance?.PlayCrash();
                    }
                    pos.y = avgGround;
                    velY = 0f;
                }
                grounded = true;
                float suspRate = 10f * stats.suspension;
                pitchDeg = Mathf.Lerp(pitchDeg, targetPitch, 1f - Mathf.Exp(-suspRate * dt));
                rollDeg = Mathf.Lerp(rollDeg, targetRoll - steer * Mathf.Clamp(SpeedX * 0.25f, -5f, 5f), 1f - Mathf.Exp(-suspRate * dt));
            }
            else
            {
                grounded = false;
                pitchDeg = Mathf.Lerp(pitchDeg, 0f, dt * 1.5f);
                rollDeg = Mathf.Lerp(rollDeg, 0f, dt * 2.5f);
            }

            IsNitroActive = nitro && Nitro > 1f && Fuel > 0f && gearMode == GearMode.D;
            if (IsNitroActive) Nitro = Mathf.Max(0f, Nitro - 26f * dt);
            else Nitro = Mathf.Min(100f, Nitro + 7.5f * dt);

            float healthFactor = Mathf.Lerp(0.45f, 1f, Health / 100f);
            if (grounded && Fuel > 0f)
            {
                if (gearMode == GearMode.P || handbrake)
                {
                    SpeedX = Mathf.MoveTowards(SpeedX, 0f, 36f * stats.braking * dt);
                }
                else if (gearMode == GearMode.R)
                {
                    if (gas) SpeedX -= (stats.power * 0.45f * grip * healthFactor / stats.weight) * dt;
                    if (brake) SpeedX = Mathf.MoveTowards(SpeedX, 0f, 28f * stats.braking * grip * dt);
                }
                else if (gearMode == GearMode.D)
                {
                    if (gas) SpeedX += (stats.power * 0.72f * grip * healthFactor / stats.weight) * dt;
                    if (brake) SpeedX = Mathf.MoveTowards(SpeedX, 0f, 30f * stats.braking * grip * dt);
                }

                SpeedX -= Mathf.Sin(-targetPitch * Mathf.Deg2Rad) * 10.5f * dt;
                SpeedX *= Mathf.Pow(1f - surf.drag * (onRoad ? 1.5f : 2.6f), dt * 6f);
            }

            if (IsNitroActive) SpeedX += stats.nitroPower * 0.9f * dt;

            float maxSpd = stats.maxSpeed + (IsNitroActive ? 10f : 0f);
            SpeedX = Mathf.Clamp(SpeedX, -14f, maxSpd);

            float steerTurnFactor = Mathf.Clamp(Mathf.Abs(SpeedX) / 5.5f, 0f, 1f);
            float turnSign = SpeedX >= -0.2f ? 1f : -1f;
            yawDeg += 56f * stats.handling * steer * steerTurnFactor * turnSign * dt;

            radYaw = yawDeg * Mathf.Deg2Rad;
            fwd = new Vector3(Mathf.Sin(radYaw), 0f, Mathf.Cos(radYaw));
            pos += fwd * (SpeedX * dt);
            pos.y += velY * dt;

            if (pos.x < -12f) { pos.x = -12f; SpeedX = Mathf.Max(0f, SpeedX); }

            float roadZ = world.GetRoadCenterZ(pos.x);
            if (Mathf.Abs(pos.z - roadZ) > 40f)
            {
                pos.z = roadZ + Mathf.Sign(pos.z - roadZ) * 40f;
                SpeedX *= 0.85f;
            }

            float centerG = world.GetHeight(pos.x, pos.z);
            if (pos.y < centerG) { pos.y = centerG; if (velY < 0f) velY = 0f; }

            // Traffic vehicle collision check
            var tm = GameManager.Instance?.trafficManager;
            if (tm != null && tm.CheckPlayerCollision(ref pos, out _) && crashCooldown <= 0f)
            {
                SpeedX *= 0.35f;
                Health = Mathf.Max(10f, Health - 8f);
                RunCrashes++;
                SaveManager.Data.stats.totalCrashes++;
                crashCooldown = 1.1f;
                ProceduralAudio.Instance?.PlayCrash();
                UIManager.Instance?.ShowToast("TRAFFIC COLLISION!");
            }

            // Fuel consumption
            float drain = (gas ? 3.2f : 0.6f) + (IsNitroActive ? 2.2f : 0f);
            float prevFuel = Fuel;
            Fuel = Mathf.Max(0f, Fuel - drain * dt);
            SaveManager.Data.stats.fuelConsumed += (prevFuel - Fuel);

            // Gear & RPM
            float spdRatio = Mathf.Clamp01(Mathf.Abs(SpeedX) / Mathf.Max(10f, stats.maxSpeed));
            if (manualMode) Gear = manualGear;
            else Gear = Mathf.Clamp(Mathf.FloorToInt(spdRatio * 6f) + 1, 1, 6);
            RpmRatio = Mathf.Clamp01(0.14f + (spdRatio * 6f - (Gear - 1)) * 0.72f + (gas ? 0.14f : 0f));

            float moved = Mathf.Abs(SpeedX * dt);
            SaveManager.Data.stats.totalDistance += moved;
            SaveManager.Data.stats.totalDriveTime += dt;
            float kmh = Mathf.Abs(SpeedX) * 3.2f;
            if (kmh > RunMaxSpeedKmh) RunMaxSpeedKmh = kmh;
            if (kmh > SaveManager.Data.stats.maxSpeedKmh) SaveManager.Data.stats.maxSpeedKmh = kmh;

            DistanceX = pos.x;
            if (pos.x > MaxDistance) MaxDistance = pos.x;

            transform.position = pos;
            transform.rotation = Quaternion.Euler(pitchDeg, yawDeg, rollDeg);

            wheelRotDeg += (SpeedX / Mathf.Max(0.3f, vDef.wheelRadius)) * Mathf.Rad2Deg * dt;
            steerVisualDeg = Mathf.Lerp(steerVisualDeg, steer * 26f, dt * 12f);
            if (builder != null)
                builder.AnimateWheels(wheelRotDeg, steerVisualDeg);

            if (terrain != null)
            {
                int gained = terrain.CheckCoins(pos);
                if (gained > 0) { RunCoins += gained; ProceduralAudio.Instance?.PlayCoin(); }

                if (terrain.CheckFuel(pos))
                {
                    RefillFuel();
                    UIManager.Instance?.ShowToast($"FUEL REFILLED! ({RunRefuels}x)");
                    ProceduralAudio.Instance?.PlayFuel();
                }

                if (terrain.CheckCheckpoints(pos.x))
                {
                    RunCoins += 40;
                    UIManager.Instance?.ShowToast("CHECKPOINT! +40");
                    ProceduralAudio.Instance?.PlayCheckpoint();
                }
            }

            bool finished = pos.x >= world.length;
            MissionManager.Instance?.EvaluateGameplayProgress(
                world.stageNumber, vDef.id, MaxDistance, RunRefuels, RunCrashes, RunMaxSpeedKmh,
                RunCoins, didGarage, didShop, finished);

            if (finished)
            {
                GameManager.Instance.FinishRun("finish");
                return;
            }

            if (Fuel <= 0f && Mathf.Abs(SpeedX) < 0.8f)
                GameManager.Instance.FinishRun("fuel");
        }
    }
}
