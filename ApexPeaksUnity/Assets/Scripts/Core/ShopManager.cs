using System;
using UnityEngine;

namespace ApexPeaks
{
    public enum ShopType
    {
        Restaurant,
        Cafe,
        Barber,
        Clothing,
        Supermarket,
        PetrolStation,
        Garage,
        CarWash
    }

    [Serializable]
    public class ShopItem
    {
        public string name;
        public int cost;
        public float hungerRestore;
        public float thirstRestore;
        public float energyRestore;
        public ShopType shopType;
    }

    public class ShopManager : MonoBehaviour
    {
        public static ShopManager Instance { get; private set; }

        public static readonly ShopItem[] Catalog =
        {
            // Restaurant
            new ShopItem { shopType = ShopType.Restaurant, name = "Burger",     cost = 25, hungerRestore = 35f },
            new ShopItem { shopType = ShopType.Restaurant, name = "Pizza",      cost = 40, hungerRestore = 50f },
            new ShopItem { shopType = ShopType.Restaurant, name = "Sandwich",   cost = 18, hungerRestore = 25f },
            new ShopItem { shopType = ShopType.Restaurant, name = "Fries",      cost = 15, hungerRestore = 20f },
            new ShopItem { shopType = ShopType.Restaurant, name = "Rice Meal",  cost = 35, hungerRestore = 45f },

            // Cafe
            new ShopItem { shopType = ShopType.Cafe, name = "Water",      cost = 8,  thirstRestore = 30f },
            new ShopItem { shopType = ShopType.Cafe, name = "Juice",      cost = 15, thirstRestore = 40f, energyRestore = 10f },
            new ShopItem { shopType = ShopType.Cafe, name = "Coffee",     cost = 20, thirstRestore = 25f, energyRestore = 35f },
            new ShopItem { shopType = ShopType.Cafe, name = "Soft Drink", cost = 12, thirstRestore = 35f },

            // Barber
            new ShopItem { shopType = ShopType.Barber, name = "Classic Fade", cost = 30 },
            new ShopItem { shopType = ShopType.Barber, name = "Trim & Beard", cost = 45 },
            new ShopItem { shopType = ShopType.Barber, name = "Hair Color",   cost = 55 },

            // Clothing
            new ShopItem { shopType = ShopType.Clothing, name = "Racing Jacket", cost = 80 },
            new ShopItem { shopType = ShopType.Clothing, name = "Trail Hoodie",  cost = 65 },
            new ShopItem { shopType = ShopType.Clothing, name = "Cargo Pants",   cost = 50 },

            // Supermarket
            new ShopItem { shopType = ShopType.Supermarket, name = "Snack Pack", cost = 20, hungerRestore = 25f, thirstRestore = 15f },
            new ShopItem { shopType = ShopType.Supermarket, name = "Energy Bar", cost = 16, hungerRestore = 15f, energyRestore = 30f },

            // Car Wash & Garage
            new ShopItem { shopType = ShopType.CarWash, name = "Full Wash",    cost = 25 },
            new ShopItem { shopType = ShopType.Garage,  name = "Full Repair",  cost = 50 },
            new ShopItem { shopType = ShopType.PetrolStation, name = "Full Refuel", cost = 35 },
        };

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        public bool PurchaseItem(ShopItem item)
        {
            if (item == null || SaveManager.Data.coins < item.cost)
            {
                UIManager.Instance?.ShowToast("NOT ENOUGH COINS");
                return false;
            }

            SaveManager.Data.coins -= item.cost;
            SaveManager.Data.stats.shopsVisited++;

            if (PlayerNeedsManager.Instance != null)
            {
                if (item.hungerRestore > 0f)
                {
                    PlayerNeedsManager.Instance.Eat(item.hungerRestore);
                    SaveManager.Data.stats.foodPurchased++;
                }
                if (item.thirstRestore > 0f) PlayerNeedsManager.Instance.Drink(item.thirstRestore);
                if (item.energyRestore > 0f) PlayerNeedsManager.Instance.Rest(item.energyRestore);
            }

            if (item.shopType == ShopType.PetrolStation)
            {
                SaveManager.Data.stats.refuelsDone++;
                UIManager.Instance?.ShowToast("TANK REFILLED!");
                ProceduralAudio.Instance?.PlayFuel();
            }
            else if (item.shopType == ShopType.Garage)
            {
                SaveManager.Data.stats.garageVisits++;
                UIManager.Instance?.ShowToast("VEHICLE REPAIRED!");
                ProceduralAudio.Instance?.PlayCheckpoint();
            }
            else
            {
                UIManager.Instance?.ShowToast($"PURCHASED: {item.name}");
                ProceduralAudio.Instance?.PlayCoin();
            }

            SupabaseSyncManager.Instance?.LogTransaction(item.shopType.ToString(), item.name, item.cost, SaveManager.Data.selectedWorld);
            SaveManager.AddXP(10);
            SaveManager.Save();
            return true;
        }
    }
}
