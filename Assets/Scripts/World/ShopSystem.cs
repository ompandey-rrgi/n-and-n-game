using System.Collections.Generic;
using UnityEngine;
using NaitikAndNitish.Core;
using NaitikAndNitish.Player;

namespace NaitikAndNitish.World
{
    public class ShopInventory : MonoBehaviour
    {
        [Header("Shop Info")]
        [SerializeField] private string shopName = "Ammu-Nation";
        [SerializeField] private string shopID = "ammunation";
        [SerializeField] private List<ShopItem> itemsForSale = new List<ShopItem>();
        [SerializeField] private List<string> buybackItems = new List<string>(); // Items shop buys
        
        [Header("Discounts")]
        [SerializeField] private float charismaDiscountPerLevel = 0.02f; // 2% per charisma level
        [SerializeField] private float reputationDiscount = 0.1f; // 10% for high rep
        
        private void Awake()
        {
            if (itemsForSale.Count == 0)
                SetupDefaultInventory();
        }
        
        private void SetupDefaultInventory()
        {
            // Weapons
            itemsForSale.Add(new ShopItem
            {
                itemID = "pistol_9mm",
                displayName = "9mm Pistol",
                description = "Standard semi-auto pistol. Reliable and accurate.",
                price = 15000,
                category = ShopCategory.Weapon,
                slot = EquipmentSlot.Weapon,
                iconName = "pistol_icon",
                stats = new ItemStats { damage = 25, range = 30, fireRate = 0.5f }
            });
            
            itemsForSale.Add(new ShopItem
            {
                itemID = "smg_mp5",
                displayName = "MP5 SMG",
                description = "Submachine gun. High fire rate, good for close quarters.",
                price = 35000,
                category = ShopCategory.Weapon,
                slot = EquipmentSlot.Weapon,
                iconName = "smg_icon",
                stats = new ItemStats { damage = 18, range = 25, fireRate = 0.1f }
            });
            
            itemsForSale.Add(new ShopItem
            {
                itemID = "stun_gun",
                displayName = "Stun Gun",
                description = "Non-lethal takedown tool. Recharges after use.",
                price = 8000,
                category = ShopCategory.Gadget,
                slot = EquipmentSlot.Gadget,
                iconName = "stun_icon",
                stats = new ItemStats { stunDuration = 5f, rechargeTime = 10f }
            });
            
            // Defensive
            itemsForSale.Add(new ShopItem
            {
                itemID = "body_armor",
                displayName = "Body Armor",
                description = "Kevlar vest. Absorbs damage before health.",
                price = 12000,
                category = ShopCategory.Armor,
                slot = EquipmentSlot.Armor,
                iconName = "armor_icon",
                stats = new ItemStats { armor = 50, maxArmor = 50 }
            });
            
            itemsForSale.Add(new ShopItem
            {
                itemID = "heavy_armor",
                displayName = "Heavy Tactical Armor",
                description = "Maximum protection. Reduces movement speed.",
                price = 25000,
                category = ShopCategory.Armor,
                slot = EquipmentSlot.Armor,
                iconName = "heavy_armor_icon",
                stats = new ItemStats { armor = 100, maxArmor = 100, speedPenalty = 0.2f }
            });
            
            // Gadgets
            itemsForSale.Add(new ShopItem
            {
                itemID = "smoke_grenade",
                displayName = "Smoke Grenade",
                description = "Creates obscuring smoke cloud. 3 uses.",
                price = 3000,
                category = ShopCategory.Gadget,
                slot = EquipmentSlot.Consumable,
                iconName = "smoke_icon",
                stats = new ItemStats { radius = 5f, duration = 15f, uses = 3 },
                maxStack = 5
            });
            
            itemsForSale.Add(new ShopItem
            {
                itemID = "flashbang",
                displayName = "Flashbang",
                description = "Blinds and deafens enemies. 2 uses.",
                price = 2500,
                category = ShopCategory.Gadget,
                slot = EquipmentSlot.Consumable,
                iconName = "flash_icon",
                stats = new ItemStats { radius = 8f, duration = 3f, uses = 2 },
                maxStack = 3
            });
            
            // Outfits
            itemsForSale.Add(new ShopItem
            {
                itemID = "camo_suit",
                displayName = "Camouflage Suit",
                description = "Reduces detection range. Essential for stealth.",
                price = 15000,
                category = ShopCategory.Outfit,
                slot = EquipmentSlot.Outfit,
                iconName = "camo_icon",
                stats = new ItemStats { stealthBonus = 3, detectionReduction = 0.5f }
            });
            
            itemsForSale.Add(new ShopItem
            {
                itemID = "tactical_vest",
                displayName = "Tactical Vest",
                description = "Extra ammo capacity and quick reload.",
                price = 10000,
                category = ShopCategory.Outfit,
                slot = EquipmentSlot.Outfit,
                iconName = "vest_icon",
                stats = new ItemStats { ammoBonus = 2, reloadSpeed = 0.3f }
            });
            
            // Consumables
            itemsForSale.Add(new ShopItem
            {
                itemID = "medkit",
                displayName = "Medkit",
                description = "Restores 75 health instantly.",
                price = 2000,
                category = ShopCategory.Consumable,
                slot = EquipmentSlot.Consumable,
                iconName = "medkit_icon",
                stats = new ItemStats { healAmount = 75 },
                maxStack = 10
            });
            
            itemsForSale.Add(new ShopItem
            {
                itemID = "stamina_boost",
                displayName = "Energy Drink",
                description = "Restores 50 stamina and increases regen briefly.",
                price = 500,
                category = ShopCategory.Consumable,
                slot = EquipmentSlot.Consumable,
                iconName = "energy_icon",
                stats = new ItemStats { staminaRestore = 50, regenBoost = 2f, boostDuration = 30f },
                maxStack = 10
            });
            
            // Tools
            itemsForSale.Add(new ShopItem
            {
                itemID = "lockpick",
                displayName = "Lockpick Set",
                description = "Open locked doors and containers. 10 uses.",
                price = 1000,
                category = ShopCategory.Tool,
                slot = EquipmentSlot.Consumable,
                iconName = "lockpick_icon",
                stats = new ItemStats { uses = 10 },
                maxStack = 3
            });
            
            itemsForSale.Add(new ShopItem
            {
                itemID = "crowbar",
                displayName = "Crowbar",
                description = "Force open doors and crates. Melee weapon.",
                price = 800,
                category = ShopCategory.Tool,
                slot = EquipmentSlot.Weapon,
                iconName = "crowbar_icon",
                stats = new ItemStats { damage = 30, breakChance = 0.1f }
            });
            
            itemsForSale.Add(new ShopItem
            {
                itemID = "hacking_tool",
                displayName = "Hacking Device",
                description = "Bypass electronic locks and cameras. 5 uses.",
                price = 12000,
                category = ShopCategory.Gadget,
                slot = EquipmentSlot.Gadget,
                iconName = "hack_icon",
                stats = new ItemStats { uses = 5, hackSpeed = 1.5f },
                maxStack = 2
            });
        }
        
        public List<ShopItem> GetItemsForSale()
        {
            return new List<ShopItem>(itemsForSale);
        }
        
        public ShopItem GetItem(string itemID)
        {
            return itemsForSale.Find(i => i.itemID == itemID);
        }
        
        public int GetPrice(string itemID, NaitikAndNitish.Player.CharacterController buyer)
        {
            var item = GetItem(itemID);
            if (item == null) return -1;
            
            float price = item.price;
            
            // Charisma discount
            int charisma = buyer.Stats.GetStat(StatType.Charisma);
            price *= 1f - (charisma - 1) * charismaDiscountPerLevel;
            
            // Reputation discount (would check specific shop rep)
            // if (GetShopReputation(buyer) > 50) price *= 1f - reputationDiscount;
            
            // Silver Tongue skill
            if (buyer.Skills.HasSkill(SkillType.SilverTongue))
                price *= 0.9f;
            
            return Mathf.RoundToInt(price);
        }
        
        public bool CanAfford(string itemID, NaitikAndNitish.Player.CharacterController buyer)
        {
            int price = GetPrice(itemID, buyer);
            CharacterType charType = buyer is NaitikController ? CharacterType.Naitik : CharacterType.Nitish;
            int cash = charType == CharacterType.Naitik ? GameManager.Instance.NCash : GameManager.Instance.N2Cash;
            return cash >= price;
        }
        
        public bool PurchaseItem(string itemID, NaitikAndNitish.Player.CharacterController buyer)
        {
            int price = GetPrice(itemID, buyer);
            if (price < 0) return false;
            
            CharacterType charType = buyer is NaitikController ? CharacterType.Naitik : CharacterType.Nitish;
            
            if (!GameManager.Instance.SpendCash(charType, price))
                return false;
            
            var item = GetItem(itemID);
            buyer.AddItem(item.itemID, item.displayName, 1);
            
            GameManager.Instance.UIManager.ShowNotification($"Purchased {item.displayName} for ₹{price}", 2f);
            return true;
        }
        
        public int SellItem(string itemID, NaitikAndNitish.Player.CharacterController seller, int quantity = 1)
        {
            if (!seller.HasItem(itemID, quantity)) return 0;
            
            var item = GetItem(itemID);
            if (item == null) return 0;
            
            // Sell at 50% price
            int sellPrice = Mathf.RoundToInt(item.price * 0.5f * quantity);
            
            seller.RemoveItem(itemID, quantity);
            CharacterType charType = seller is NaitikController ? CharacterType.Naitik : CharacterType.Nitish;
            GameManager.Instance.AddCash(charType, sellPrice);
            
            GameManager.Instance.UIManager.ShowNotification($"Sold {quantity}x {item.displayName} for ₹{sellPrice}", 2f);
            return sellPrice;
        }
    }
    
    [System.Serializable]
    public class ShopItem
    {
        public string itemID;
        public string displayName;
        public string description;
        public int price;
        public ShopCategory category;
        public EquipmentSlot slot;
        public string iconName;
        public ItemStats stats;
        public int maxStack = 1;
        public bool isRestricted = false; // Requires license/level
        public int minLevelRequired = 1;
    }
    
    [System.Serializable]
    public class ItemStats
    {
        // Weapon stats
        public int damage;
        public float range;
        public float fireRate;
        public float reloadSpeed;
        
        // Armor stats
        public int armor;
        public int maxArmor;
        public float speedPenalty;
        
        // Gadget stats
        public float radius;
        public float duration;
        public int uses;
        public float stunDuration;
        public float rechargeTime;
        public float hackSpeed;
        
        // Outfit stats
        public int stealthBonus;
        public float detectionReduction;
        public int ammoBonus;
        
        // Consumable stats
        public int healAmount;
        public int staminaRestore;
        public float regenBoost;
        public float boostDuration;
    }
    
    public enum ShopCategory
    {
        Weapon,
        Armor,
        Gadget,
        Outfit,
        Consumable,
        Tool,
        Vehicle
    }
}