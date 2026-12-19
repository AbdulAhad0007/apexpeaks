using System;
using System.Collections.Generic;
using UnityEngine;

namespace ApexPeaks
{
    [Serializable]
    public class NamedPrefab
    {
        public string key;
        public GameObject prefab;
    }

    [Serializable]
    public class NamedMaterial
    {
        public string key;
        public Material material;
    }

    [CreateAssetMenu(fileName = "GameAssetCatalog", menuName = "ApexPeaks/Game Asset Catalog")]
    public class GameAssetCatalog : ScriptableObject
    {
        public List<NamedPrefab> vehicles = new List<NamedPrefab>();
        public List<NamedPrefab> characters = new List<NamedPrefab>();
        public List<NamedPrefab> npcs = new List<NamedPrefab>();
        public List<NamedPrefab> roads = new List<NamedPrefab>();
        public List<NamedPrefab> buildings = new List<NamedPrefab>();
        public List<NamedPrefab> shops = new List<NamedPrefab>();
        public List<NamedPrefab> garages = new List<NamedPrefab>();
        public List<NamedPrefab> vegetation = new List<NamedPrefab>();
        public List<NamedPrefab> props = new List<NamedPrefab>();
        public List<NamedMaterial> terrainMaterials = new List<NamedMaterial>();
        public List<NamedMaterial> packMaterials = new List<NamedMaterial>();

        public GameObject humanoidRigPrefab;
        public RuntimeAnimatorController humanoidController;
        public Texture2D logoTexture;

        private static GameAssetCatalog cached;
        public static GameAssetCatalog Load()
        {
            if (cached == null)
                cached = Resources.Load<GameAssetCatalog>("GameAssetCatalog");
            return cached;
        }

        public GameObject Find(List<NamedPrefab> list, string key)
        {
            if (list == null) return null;
            foreach (var item in list)
                if (item.key == key && item.prefab != null) return item.prefab;
            return null;
        }

        public GameObject GetVehicle(string key) => Find(vehicles, key);
        public GameObject GetCharacter(string key) => Find(characters, key);
        public GameObject GetProp(string key) => Find(props, key);
        public GameObject GetVegetation(string key) => Find(vegetation, key);
        public GameObject GetGarage(string key) => Find(garages, key);
        public GameObject GetRoad(string key) => Find(roads, key);
        public GameObject GetShop(string key) => Find(shops, key);
        public GameObject GetBuilding(string key) => Find(buildings, key);

        public Material GetTerrainMaterial(string key)
        {
            foreach (var m in terrainMaterials)
                if (m.key == key && m.material != null) return m.material;
            return null;
        }

        public Material GetPackMaterial(string key)
        {
            foreach (var m in packMaterials)
                if (m.key == key && m.material != null) return m.material;
            return null;
        }
    }
}
