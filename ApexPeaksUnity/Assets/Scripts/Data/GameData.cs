using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApexPeaks
{
    public enum SurfaceType { Asphalt, Snow, Ice, Mud, Grass, Sand, Rock, Basalt, WetRock, Gravel, Cobblestone }
    public enum WeatherType { Clear, Cloudy, Rain, Fog, Snow, Sand, Ash, Night }
    public enum PropType { Pine, Oak, Palm, Cactus, Rock, City, Village, Industrial }

    [Serializable]
    public class SurfaceDef
    {
        public SurfaceType type;
        public string name;
        public float grip;
        public float drag;
    }

    [Serializable]
    public class WorldDef
    {
        public string id;
        public int stageNumber;
        public string name;
        public string subtitle;
        public string badge;
        public int unlockCost;
        public float length;
        public float roadHalfWidth;
        public string roadMatKey;
        public string terrainMatKey;
        public SurfaceType surface;
        public WeatherType weather;
        public string weatherLabel;
        public float gripMultiplier;
        public Color skyColor;
        public Color fogColor;
        public float fogDensity;
        public Color sunColor;
        public float sunIntensity;
        public Color groundColor;
        public Color roadColor;
        public PropType propType;
        public float heightScale1;
        public float freq1;
        public float heightScale2;
        public float freq2;
        public float curveAmp;
        public float curveFreq;
        public float climbSlope;
        public float maxClimb;
        public bool isNight;

        public float GetRoadCenterZ(float x)
        {
            if (x < 30f) return 0f;
            float t = x - 30f;
            return Mathf.Sin(t * curveFreq) * curveAmp + Mathf.Cos(t * curveFreq * 0.45f) * (curveAmp * 0.5f);
        }

        public float GetRoadHeadingRad(float x)
        {
            float z1 = GetRoadCenterZ(x - 0.5f);
            float z2 = GetRoadCenterZ(x + 0.5f);
            return Mathf.Atan2(z2 - z1, 1.0f);
        }

        public float GetHeight(float x, float z = 0f)
        {
            float roadY = GetRoadElevation(x);
            float distFromRoad = Mathf.Abs(z - GetRoadCenterZ(x));
            if (distFromRoad <= roadHalfWidth + 1.5f)
                return roadY;

            // Smooth hills/valleys outside the road shoulder
            float blend = Mathf.Clamp01((distFromRoad - (roadHalfWidth + 1.5f)) / 14f);
            float hillNoise = Mathf.Sin(x * 0.045f + z * 0.07f) * (heightScale1 * 0.9f + 2.5f)
                            + Mathf.Cos(z * 0.09f - x * 0.03f) * (heightScale2 + 1.5f);
            return roadY + hillNoise * blend;
        }

        public float GetRoadElevation(float x)
        {
            if (x < 25f) return 0f;
            float t = x - 25f;
            return Mathf.Sin(t * freq1) * heightScale1
                 + Mathf.Sin(t * freq2) * heightScale2
                 + Mathf.Min(t * climbSlope, maxClimb);
        }
    }

    [Serializable]
    public class VehicleStats
    {
        public float power;
        public float torque;
        public float grip;
        public float suspension;
        public float weight;
        public float handling;
        public float braking;
        public float fuelCap;
        public float nitroPower;
        public float maxSpeed;
    }

    [Serializable]
    public class VehicleDef
    {
        public string id;
        public string modelKey;
        public string name;
        public string category;
        public int unlockCost;
        public Color defaultColor;
        public float modelScale = 1.6f;
        public float wheelBase;
        public float wheelRadius;
        public VehicleStats stats;
    }

    [Serializable]
    public class UpgradeDef
    {
        public string key;
        public string label;
        public int maxLevel;
        public int baseCost;
        public int costStep;

        public int GetCost(int currentLevel) => baseCost + currentLevel * costStep;
    }

    public static class GameData
    {
        public static readonly Dictionary<SurfaceType, SurfaceDef> Surfaces = new Dictionary<SurfaceType, SurfaceDef>
        {
            { SurfaceType.Asphalt,     new SurfaceDef { type = SurfaceType.Asphalt,     name = "Asphalt",     grip = 1.08f, drag = 0.008f } },
            { SurfaceType.Snow,        new SurfaceDef { type = SurfaceType.Snow,        name = "Snow",        grip = 0.78f, drag = 0.018f } },
            { SurfaceType.Ice,         new SurfaceDef { type = SurfaceType.Ice,         name = "Ice",         grip = 0.45f, drag = 0.004f } },
            { SurfaceType.Mud,         new SurfaceDef { type = SurfaceType.Mud,         name = "Mud",         grip = 0.62f, drag = 0.036f } },
            { SurfaceType.Grass,       new SurfaceDef { type = SurfaceType.Grass,       name = "Grass",       grip = 0.92f, drag = 0.015f } },
            { SurfaceType.Sand,        new SurfaceDef { type = SurfaceType.Sand,        name = "Sand",        grip = 0.72f, drag = 0.028f } },
            { SurfaceType.Rock,        new SurfaceDef { type = SurfaceType.Rock,        name = "Rock",        grip = 1.02f, drag = 0.010f } },
            { SurfaceType.Basalt,      new SurfaceDef { type = SurfaceType.Basalt,      name = "Basalt",      grip = 0.95f, drag = 0.014f } },
            { SurfaceType.WetRock,     new SurfaceDef { type = SurfaceType.WetRock,     name = "Wet Rock",    grip = 0.78f, drag = 0.012f } },
            { SurfaceType.Gravel,      new SurfaceDef { type = SurfaceType.Gravel,      name = "Gravel",      grip = 0.88f, drag = 0.016f } },
            { SurfaceType.Cobblestone, new SurfaceDef { type = SurfaceType.Cobblestone, name = "Cobblestone", grip = 0.96f, drag = 0.012f } },
        };

        public static readonly Color[] PaintColors =
        {
            new Color(0.86f, 0.14f, 0.22f), // Blaze Red
            new Color(0.06f, 0.48f, 0.82f), // Glacier Blue
            new Color(0.92f, 0.70f, 0.05f), // Apex Yellow
            new Color(0.11f, 0.60f, 0.30f), // Forest Green
            new Color(0.18f, 0.22f, 0.28f), // Stealth Dark
            new Color(0.84f, 0.46f, 0.08f), // Desert Sand
            new Color(0.93f, 0.94f, 0.96f), // Pearl White
        };

        public static readonly UpgradeDef[] Upgrades =
        {
            new UpgradeDef { key = "engine",     label = "Engine",     maxLevel = 5, baseCost = 120, costStep = 110 },
            new UpgradeDef { key = "suspension", label = "Suspension", maxLevel = 5, baseCost = 100, costStep = 95  },
            new UpgradeDef { key = "tires",      label = "Tires",      maxLevel = 5, baseCost = 110, costStep = 100 },
            new UpgradeDef { key = "brakes",     label = "Brakes",     maxLevel = 5, baseCost = 95,  costStep = 85  },
            new UpgradeDef { key = "nitro",      label = "Nitro",      maxLevel = 5, baseCost = 130, costStep = 115 },
            new UpgradeDef { key = "fuel",       label = "Fuel Tank",  maxLevel = 5, baseCost = 90,  costStep = 85  },
        };

        public static readonly WorldDef[] Worlds = Build20Stages();

        private static WorldDef[] Build20Stages()
        {
            return new[]
            {
                MakeWorld("stage_01", 1,  "City Beginnings",         "Modern city outskirts & shops",    0,    1200f, 6.2f, "asphalt_01",           "aerial_grass_rock", SurfaceType.Asphalt,     WeatherType.Clear,  "Clear Day",    1.00f, new Color(0.55f,0.75f,0.94f), new Color(0.75f,0.85f,0.94f), 0.0025f, new Color(1f,0.96f,0.88f), 1.35f, new Color(0.32f,0.44f,0.25f), PropType.City,       1.2f, 0.015f, 0.4f, 0.04f, 10f, 0.012f, 0.002f, 3f,  false),
                MakeWorld("stage_02", 2,  "Countryside Roads",       "Narrow village paths & farms",     150,  1350f, 4.6f, "cobblestone_floor_01", "aerial_grass_rock", SurfaceType.Cobblestone, WeatherType.Clear,  "Morning",      0.96f, new Color(0.62f,0.80f,0.92f), new Color(0.80f,0.88f,0.92f), 0.0030f, new Color(1f,0.95f,0.82f), 1.30f, new Color(0.36f,0.48f,0.26f), PropType.Village,    2.2f, 0.024f, 0.8f, 0.06f, 14f, 0.016f, 0.006f, 8f,  false),
                MakeWorld("stage_03", 3,  "Green Forest",            "Forest trails & wooden bridges",   300,  1450f, 4.4f, "aerial_mud_1",         "aerial_grass_rock", SurfaceType.Mud,         WeatherType.Rain,   "Forest Rain",  0.86f, new Color(0.42f,0.58f,0.52f), new Color(0.46f,0.60f,0.54f), 0.0055f, new Color(0.90f,1f,0.92f), 1.05f, new Color(0.22f,0.38f,0.18f), PropType.Oak,        2.8f, 0.032f, 1.1f, 0.08f, 16f, 0.018f, 0.009f, 12f, false),
                MakeWorld("stage_04", 4,  "Mountain Foothills",      "Gravel climbs & viewpoints",       450,  1500f, 5.0f, "bicolour_gravel",      "aerial_rocks_02",   SurfaceType.Gravel,      WeatherType.Cloudy, "Breezy",       0.92f, new Color(0.54f,0.70f,0.85f), new Color(0.72f,0.80f,0.88f), 0.0040f, new Color(1f,0.92f,0.82f), 1.25f, new Color(0.40f,0.44f,0.32f), PropType.Pine,       4.2f, 0.036f, 1.5f, 0.09f, 18f, 0.020f, 0.018f, 22f, false),
                MakeWorld("stage_05", 5,  "Alpine Mountains",        "Snow peaks & frozen lakes",        600,  1600f, 4.8f, "asphalt_snow",         "asphalt_snow",      SurfaceType.Snow,        WeatherType.Snow,   "Snowfall",     0.82f, new Color(0.65f,0.78f,0.90f), new Color(0.82f,0.88f,0.94f), 0.0055f, new Color(1f,0.97f,0.94f), 1.35f, new Color(0.88f,0.93f,0.97f), PropType.Pine,       5.2f, 0.040f, 1.8f, 0.10f, 20f, 0.021f, 0.024f, 30f, false),
                MakeWorld("stage_06", 6,  "Desert Highway",          "Dunes & canyon highway",           750,  1750f, 6.4f, "asphalt_01",           "aerial_sand",       SurfaceType.Sand,        WeatherType.Sand,   "Sandstorm",    0.85f, new Color(0.88f,0.68f,0.45f), new Color(0.86f,0.65f,0.44f), 0.0050f, new Color(1f,0.85f,0.66f), 1.60f, new Color(0.84f,0.60f,0.36f), PropType.Cactus,     3.6f, 0.028f, 1.2f, 0.07f, 14f, 0.014f, 0.010f, 14f, false),
                MakeWorld("stage_07", 7,  "Red Canyon",              "Narrow rocky pass & cliffs",       900,  1650f, 4.3f, "aerial_rocks_02",      "aerial_rocks_02",   SurfaceType.Rock,        WeatherType.Clear,  "Dry Heat",     0.94f, new Color(0.84f,0.52f,0.36f), new Color(0.78f,0.48f,0.34f), 0.0042f, new Color(1f,0.78f,0.58f), 1.55f, new Color(0.62f,0.32f,0.22f), PropType.Rock,       5.8f, 0.044f, 2.1f, 0.11f, 22f, 0.024f, 0.022f, 28f, false),
                MakeWorld("stage_08", 8,  "Coastal Highway",         "Sea cliffs, beaches & bridges",    1050, 1750f, 5.8f, "asphalt_01",           "aerial_sand",       SurfaceType.WetRock,     WeatherType.Rain,   "Sea Mist",     0.88f, new Color(0.45f,0.72f,0.85f), new Color(0.64f,0.80f,0.88f), 0.0040f, new Color(1f,0.96f,0.88f), 1.40f, new Color(0.44f,0.52f,0.54f), PropType.Palm,       3.0f, 0.030f, 1.0f, 0.08f, 18f, 0.018f, 0.012f, 16f, false),
                MakeWorld("stage_09", 9,  "Industrial District",     "Factories, traffic & fuel yards",  1200, 1600f, 6.6f, "asphalt_01",           "bicolour_gravel",   SurfaceType.Asphalt,     WeatherType.Fog,    "Smoggy",       0.98f, new Color(0.50f,0.52f,0.55f), new Color(0.48f,0.50f,0.54f), 0.0055f, new Color(0.95f,0.90f,0.82f), 1.15f, new Color(0.35f,0.35f,0.37f), PropType.Industrial, 1.6f, 0.020f, 0.6f, 0.05f, 12f, 0.015f, 0.005f, 8f,  false),
                MakeWorld("stage_10", 10, "Hill Station",            "Winding mountain town & cafes",    1350, 1700f, 4.7f, "cobblestone_floor_01", "aerial_grass_rock", SurfaceType.Cobblestone, WeatherType.Fog,    "Mist",         0.92f, new Color(0.58f,0.72f,0.82f), new Color(0.72f,0.80f,0.86f), 0.0058f, new Color(1f,0.95f,0.88f), 1.20f, new Color(0.30f,0.46f,0.28f), PropType.Village,    4.8f, 0.042f, 1.7f, 0.10f, 24f, 0.026f, 0.025f, 32f, false),
                MakeWorld("stage_11", 11, "Tropical Jungle",         "Dense mud & river crossings",      1500, 1650f, 4.4f, "aerial_mud_1",         "aerial_mud_1",      SurfaceType.Mud,         WeatherType.Rain,   "Monsoon",      0.78f, new Color(0.28f,0.46f,0.38f), new Color(0.34f,0.48f,0.40f), 0.0068f, new Color(0.88f,1f,0.88f), 1.00f, new Color(0.24f,0.36f,0.18f), PropType.Palm,       3.4f, 0.046f, 1.8f, 0.12f, 20f, 0.022f, 0.014f, 18f, false),
                MakeWorld("stage_12", 12, "Swamp Lands",             "Waterlogged mud & night trails",   1650, 1600f, 4.2f, "aerial_mud_1",         "aerial_mud_1",      SurfaceType.Mud,         WeatherType.Night,  "Misty Night",  0.76f, new Color(0.08f,0.12f,0.16f), new Color(0.10f,0.15f,0.18f), 0.0075f, new Color(0.55f,0.65f,0.85f), 0.55f, new Color(0.18f,0.24f,0.16f), PropType.Oak,        2.4f, 0.038f, 1.4f, 0.11f, 18f, 0.020f, 0.004f, 6f,  true),
                MakeWorld("stage_13", 13, "Rock Quarry",             "Gravel pits & steep descents",     1800, 1750f, 5.2f, "bicolour_gravel",      "aerial_rocks_02",   SurfaceType.Gravel,      WeatherType.Clear,  "Dusty",        0.90f, new Color(0.68f,0.66f,0.62f), new Color(0.72f,0.68f,0.62f), 0.0045f, new Color(1f,0.90f,0.78f), 1.45f, new Color(0.46f,0.44f,0.40f), PropType.Rock,       5.6f, 0.045f, 2.0f, 0.11f, 16f, 0.020f, 0.020f, 25f, false),
                MakeWorld("stage_14", 14, "Grand Highway",           "High-speed 4-lane expressway",     1950, 2200f, 7.6f, "asphalt_01",           "aerial_grass_rock", SurfaceType.Asphalt,     WeatherType.Clear,  "Sunny",        1.08f, new Color(0.48f,0.72f,0.96f), new Color(0.72f,0.85f,0.96f), 0.0022f, new Color(1f,0.96f,0.88f), 1.50f, new Color(0.34f,0.46f,0.26f), PropType.City,       2.0f, 0.016f, 0.5f, 0.04f, 12f, 0.010f, 0.006f, 10f, false),
                MakeWorld("stage_15", 15, "Farmland",                "Dirt tracks, barns & bridges",     2100, 1700f, 4.8f, "bicolour_gravel",      "aerial_grass_rock", SurfaceType.Grass,       WeatherType.Clear,  "Golden Hour",  0.94f, new Color(0.84f,0.70f,0.48f), new Color(0.85f,0.72f,0.56f), 0.0036f, new Color(1f,0.84f,0.58f), 1.55f, new Color(0.44f,0.48f,0.24f), PropType.Village,    2.6f, 0.026f, 0.9f, 0.07f, 15f, 0.015f, 0.008f, 12f, false),
                MakeWorld("stage_16", 16, "Volcanic Ridge",          "Basalt climbs & falling ash",      2250, 1800f, 4.6f, "aerial_rocks_02",      "aerial_rocks_02",   SurfaceType.Basalt,      WeatherType.Ash,    "Ash Fall",     0.90f, new Color(0.24f,0.10f,0.09f), new Color(0.28f,0.12f,0.10f), 0.0075f, new Color(1f,0.45f,0.25f), 1.25f, new Color(0.20f,0.17f,0.18f), PropType.Rock,       6.0f, 0.048f, 2.2f, 0.12f, 20f, 0.022f, 0.030f, 36f, false),
                MakeWorld("stage_17", 17, "Modern City",             "Night lights, skyscrapers & traffic",2400, 1900f, 7.0f, "asphalt_01",           "brick_crosswalk",   SurfaceType.Asphalt,     WeatherType.Night,  "City Night",   1.04f, new Color(0.06f,0.09f,0.16f), new Color(0.08f,0.11f,0.20f), 0.0040f, new Color(0.65f,0.75f,0.95f), 0.65f, new Color(0.22f,0.24f,0.28f), PropType.City,       1.4f, 0.014f, 0.4f, 0.04f, 14f, 0.014f, 0.004f, 6f,  true),
                MakeWorld("stage_18", 18, "Remote Mountain Village", "High-altitude snow & bridges",     2600, 1850f, 4.4f, "asphalt_snow",         "asphalt_snow",      SurfaceType.Snow,        WeatherType.Snow,   "Blizzard",     0.80f, new Color(0.56f,0.68f,0.80f), new Color(0.75f,0.82f,0.88f), 0.0068f, new Color(0.95f,0.97f,1f), 1.20f, new Color(0.84f,0.88f,0.92f), PropType.Village,    5.4f, 0.042f, 1.9f, 0.11f, 22f, 0.024f, 0.026f, 34f, false),
                MakeWorld("stage_19", 19, "Extreme Off-Road",        "Mud, boulders & steep trails",     2800, 2000f, 4.2f, "aerial_mud_1",         "aerial_rocks_02",   SurfaceType.Rock,        WeatherType.Rain,   "Storm",        0.78f, new Color(0.22f,0.26f,0.32f), new Color(0.26f,0.30f,0.35f), 0.0065f, new Color(0.82f,0.88f,0.95f), 0.90f, new Color(0.32f,0.30f,0.26f), PropType.Rock,       6.4f, 0.050f, 2.4f, 0.13f, 24f, 0.026f, 0.032f, 40f, false),
                MakeWorld("stage_20", 20, "Ultimate Expedition",     "Grand mountain-to-coast finale",   3000, 2600f, 5.4f, "asphalt_01",           "aerial_grass_rock", SurfaceType.Gravel,      WeatherType.Clear,  "Sunset",       0.95f, new Color(0.78f,0.50f,0.38f), new Color(0.78f,0.58f,0.46f), 0.0038f, new Color(1f,0.78f,0.52f), 1.45f, new Color(0.38f,0.42f,0.28f), PropType.Pine,       5.6f, 0.038f, 1.8f, 0.10f, 22f, 0.020f, 0.026f, 36f, false),
            };
        }

        private static WorldDef MakeWorld(string id, int stageNum, string name, string sub, int cost, float len, float roadHW,
            string roadMat, string terrMat, SurfaceType surf, WeatherType wth, string wLabel, float grip,
            Color sky, Color fog, float fogD, Color sun, float sunI, Color gCol, PropType prop,
            float hs1, float f1, float hs2, float f2, float cAmp, float cFreq, float climb, float maxC, bool night)
        {
            return new WorldDef
            {
                id = id, stageNumber = stageNum, name = name, subtitle = sub, badge = $"STAGE {stageNum:00}",
                unlockCost = cost, length = len, roadHalfWidth = roadHW, roadMatKey = roadMat, terrainMatKey = terrMat,
                surface = surf, weather = wth, weatherLabel = wLabel, gripMultiplier = grip,
                skyColor = sky, fogColor = fog, fogDensity = fogD, sunColor = sun, sunIntensity = sunI,
                groundColor = gCol, roadColor = new Color(0.24f, 0.25f, 0.27f), propType = prop,
                heightScale1 = hs1, freq1 = f1, heightScale2 = hs2, freq2 = f2,
                curveAmp = cAmp, curveFreq = cFreq, climbSlope = climb, maxClimb = maxC, isNight = night
            };
        }

        public static readonly VehicleDef[] Vehicles =
        {
            new VehicleDef { id = "compact_hatch",  modelKey = "hatchback-sports", name = "Compact Hatch",   category = "Compact Hatchback",       unlockCost = 0,    defaultColor = PaintColors[1], modelScale = 1.55f, wheelBase = 2.65f, wheelRadius = 0.44f, stats = new VehicleStats { power = 26f, torque = 26f, grip = 1.04f, suspension = 0.95f, weight = 0.82f, handling = 1.15f, braking = 1.10f, fuelCap = 85f,  nitroPower = 15f, maxSpeed = 34f } },
            new VehicleDef { id = "trail_suv",      modelKey = "suv",              name = "Trail SUV",       category = "Modern Off-Road SUV",     unlockCost = 0,    defaultColor = PaintColors[0], modelScale = 1.65f, wheelBase = 3.10f, wheelRadius = 0.56f, stats = new VehicleStats { power = 30f, torque = 32f, grip = 1.10f, suspension = 1.05f, weight = 1.00f, handling = 1.05f, braking = 1.00f, fuelCap = 105f, nitroPower = 18f, maxSpeed = 36f } },
            new VehicleDef { id = "city_taxi",      modelKey = "taxi",             name = "Metro Taxi",      category = "City Taxi",               unlockCost = 250,  defaultColor = PaintColors[2], modelScale = 1.60f, wheelBase = 2.90f, wheelRadius = 0.45f, stats = new VehicleStats { power = 29f, torque = 28f, grip = 1.08f, suspension = 1.00f, weight = 0.94f, handling = 1.12f, braking = 1.08f, fuelCap = 95f,  nitroPower = 16f, maxSpeed = 36f } },
            new VehicleDef { id = "premium_sedan",  modelKey = "sedan",            name = "Executive Sedan", category = "Premium Sedan",           unlockCost = 350,  defaultColor = PaintColors[4], modelScale = 1.60f, wheelBase = 2.95f, wheelRadius = 0.46f, stats = new VehicleStats { power = 32f, torque = 30f, grip = 1.08f, suspension = 1.02f, weight = 0.96f, handling = 1.10f, braking = 1.12f, fuelCap = 96f,  nitroPower = 17f, maxSpeed = 39f } },
            new VehicleDef { id = "classic_4x4",    modelKey = "tractor",          name = "Summit 4x4",      category = "Classic SUV",             unlockCost = 450,  defaultColor = PaintColors[3], modelScale = 1.55f, wheelBase = 3.00f, wheelRadius = 0.62f, stats = new VehicleStats { power = 33f, torque = 38f, grip = 1.20f, suspension = 1.18f, weight = 1.08f, handling = 0.98f, braking = 1.02f, fuelCap = 115f, nitroPower = 18f, maxSpeed = 35f } },
            new VehicleDef { id = "sports_coupe",   modelKey = "sedan-sports",     name = "Apex Coupe",      category = "Sports Coupe",            unlockCost = 550,  defaultColor = PaintColors[0], modelScale = 1.60f, wheelBase = 2.85f, wheelRadius = 0.46f, stats = new VehicleStats { power = 38f, torque = 35f, grip = 1.15f, suspension = 1.08f, weight = 0.88f, handling = 1.22f, braking = 1.20f, fuelCap = 88f,  nitroPower = 22f, maxSpeed = 44f } },
            new VehicleDef { id = "pickup_truck",   modelKey = "delivery-flat",    name = "Ridge Pickup",    category = "Pickup Truck",            unlockCost = 650,  defaultColor = PaintColors[1], modelScale = 1.65f, wheelBase = 3.35f, wheelRadius = 0.60f, stats = new VehicleStats { power = 35f, torque = 40f, grip = 1.16f, suspension = 1.18f, weight = 1.18f, handling = 0.96f, braking = 0.98f, fuelCap = 120f, nitroPower = 19f, maxSpeed = 36f } },
            new VehicleDef { id = "jeep_offroad",   modelKey = "tractor-police",   name = "Nomad Jeep",      category = "Jeep Off-Roader",         unlockCost = 750,  defaultColor = PaintColors[3], modelScale = 1.60f, wheelBase = 2.80f, wheelRadius = 0.64f, stats = new VehicleStats { power = 34f, torque = 40f, grip = 1.26f, suspension = 1.30f, weight = 0.98f, handling = 1.08f, braking = 1.04f, fuelCap = 108f, nitroPower = 19f, maxSpeed = 35f } },
            new VehicleDef { id = "delivery_van",   modelKey = "van",              name = "Cargo Van",       category = "Delivery Van",            unlockCost = 850,  defaultColor = PaintColors[5], modelScale = 1.65f, wheelBase = 3.30f, wheelRadius = 0.50f, stats = new VehicleStats { power = 30f, torque = 35f, grip = 1.08f, suspension = 0.98f, weight = 1.28f, handling = 0.92f, braking = 0.95f, fuelCap = 130f, nitroPower = 16f, maxSpeed = 33f } },
            new VehicleDef { id = "perf_sports",    modelKey = "raceCarRed",       name = "Veloce GT",       category = "Performance Sports Car",  unlockCost = 950,  defaultColor = PaintColors[0], modelScale = 2.75f, wheelBase = 2.90f, wheelRadius = 0.48f, stats = new VehicleStats { power = 46f, torque = 42f, grip = 1.24f, suspension = 1.15f, weight = 0.84f, handling = 1.28f, braking = 1.26f, fuelCap = 92f,  nitroPower = 26f, maxSpeed = 50f } },
            new VehicleDef { id = "dune_buggy",     modelKey = "raceCarOrange",    name = "Dune Buggy",      category = "Rally Buggy",             unlockCost = 1050, defaultColor = PaintColors[2], modelScale = 2.75f, wheelBase = 2.95f, wheelRadius = 0.52f, stats = new VehicleStats { power = 36f, torque = 32f, grip = 1.12f, suspension = 1.28f, weight = 0.78f, handling = 1.24f, braking = 1.12f, fuelCap = 90f,  nitroPower = 23f, maxSpeed = 42f } },
            new VehicleDef { id = "heavy_pickup",   modelKey = "truck-flat",       name = "Ironclad HD",     category = "Heavy-Duty Pickup",       unlockCost = 1150, defaultColor = PaintColors[4], modelScale = 1.65f, wheelBase = 3.65f, wheelRadius = 0.68f, stats = new VehicleStats { power = 40f, torque = 46f, grip = 1.24f, suspension = 1.26f, weight = 1.38f, handling = 0.90f, braking = 0.94f, fuelCap = 138f, nitroPower = 21f, maxSpeed = 36f } },
            new VehicleDef { id = "rally_car",      modelKey = "race",             name = "Stratos Rally",   category = "Rally Car",               unlockCost = 1250, defaultColor = PaintColors[1], modelScale = 1.60f, wheelBase = 2.85f, wheelRadius = 0.50f, stats = new VehicleStats { power = 42f, torque = 40f, grip = 1.30f, suspension = 1.35f, weight = 0.86f, handling = 1.30f, braking = 1.22f, fuelCap = 98f,  nitroPower = 24f, maxSpeed = 45f } },
            new VehicleDef { id = "monster_truck",  modelKey = "tractor-shovel",   name = "Titan Monster",   category = "Monster Truck",           unlockCost = 1400, defaultColor = PaintColors[1], modelScale = 1.85f, wheelBase = 3.55f, wheelRadius = 0.88f, stats = new VehicleStats { power = 39f, torque = 44f, grip = 1.26f, suspension = 1.42f, weight = 1.35f, handling = 0.92f, braking = 0.94f, fuelCap = 120f, nitroPower = 20f, maxSpeed = 37f } },
            new VehicleDef { id = "luxury_suv",     modelKey = "suv-luxury",       name = "Crown SUV",       category = "Luxury SUV",              unlockCost = 1550, defaultColor = PaintColors[4], modelScale = 1.65f, wheelBase = 3.25f, wheelRadius = 0.58f, stats = new VehicleStats { power = 42f, torque = 43f, grip = 1.22f, suspension = 1.24f, weight = 1.28f, handling = 1.10f, braking = 1.14f, fuelCap = 132f, nitroPower = 22f, maxSpeed = 42f } },
            new VehicleDef { id = "city_bus",       modelKey = "ambulance",        name = "Express Rescue",  category = "Utility / City Bus",      unlockCost = 1700, defaultColor = PaintColors[6], modelScale = 1.75f, wheelBase = 3.80f, wheelRadius = 0.60f, stats = new VehicleStats { power = 36f, torque = 46f, grip = 1.14f, suspension = 1.08f, weight = 1.65f, handling = 0.86f, braking = 0.92f, fuelCap = 165f, nitroPower = 16f, maxSpeed = 33f } },
            new VehicleDef { id = "electric_suv",   modelKey = "police",           name = "Volt Interceptor",category = "Electric SUV",            unlockCost = 1900, defaultColor = PaintColors[4], modelScale = 1.65f, wheelBase = 3.15f, wheelRadius = 0.56f, stats = new VehicleStats { power = 45f, torque = 50f, grip = 1.26f, suspension = 1.28f, weight = 1.12f, handling = 1.22f, braking = 1.20f, fuelCap = 155f, nitroPower = 25f, maxSpeed = 46f } },
            new VehicleDef { id = "expedition_rig", modelKey = "firetruck",        name = "Nomad Rig",       category = "Expedition Truck",        unlockCost = 2150, defaultColor = PaintColors[0], modelScale = 1.75f, wheelBase = 3.95f, wheelRadius = 0.72f, stats = new VehicleStats { power = 42f, torque = 48f, grip = 1.28f, suspension = 1.25f, weight = 1.55f, handling = 0.88f, braking = 0.94f, fuelCap = 155f, nitroPower = 22f, maxSpeed = 37f } },
            new VehicleDef { id = "cargo_truck",    modelKey = "truck",            name = "Hauler 6x6",      category = "Heavy Cargo Truck",       unlockCost = 2400, defaultColor = PaintColors[5], modelScale = 1.80f, wheelBase = 4.20f, wheelRadius = 0.74f, stats = new VehicleStats { power = 44f, torque = 54f, grip = 1.26f, suspension = 1.20f, weight = 1.85f, handling = 0.82f, braking = 0.90f, fuelCap = 190f, nitroPower = 18f, maxSpeed = 34f } },
            new VehicleDef { id = "apex_proto",     modelKey = "race-future",      name = "Apex Prototype",  category = "Special Adventure",       unlockCost = 2900, defaultColor = PaintColors[4], modelScale = 1.65f, wheelBase = 3.30f, wheelRadius = 0.66f, stats = new VehicleStats { power = 49f, torque = 50f, grip = 1.36f, suspension = 1.45f, weight = 0.92f, handling = 1.32f, braking = 1.30f, fuelCap = 140f, nitroPower = 28f, maxSpeed = 48f } },
        };

        public static WorldDef GetWorld(string id)
        {
            foreach (var w in Worlds) if (w.id == id) return w;
            return Worlds[0];
        }

        public static VehicleDef GetVehicle(string id)
        {
            foreach (var v in Vehicles) if (v.id == id) return v;
            return Vehicles[0];
        }

        public static VehicleStats ComputeEffectiveStats(VehicleDef v, int eng, int sus, int tir, int brk, int nit, int fue)
        {
            return new VehicleStats
            {
                power      = v.stats.power * (1f + eng * 0.12f),
                torque     = v.stats.torque * (1f + eng * 0.10f),
                maxSpeed   = v.stats.maxSpeed * (1f + eng * 0.08f),
                suspension = v.stats.suspension * (1f + sus * 0.10f),
                grip       = v.stats.grip * (1f + tir * 0.10f),
                handling   = v.stats.handling * (1f + tir * 0.06f),
                braking    = v.stats.braking * (1f + brk * 0.12f),
                nitroPower = v.stats.nitroPower * (1f + nit * 0.16f),
                fuelCap    = v.stats.fuelCap * (1f + fue * 0.18f),
                weight     = v.stats.weight,
            };
        }

        public static VehicleStats ComputeEffectiveStats(VehicleDef v, int eng, int sus, int tir, int nit, int fue)
            => ComputeEffectiveStats(v, eng, sus, tir, 0, nit, fue);
    }
}
