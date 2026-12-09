using System;
using System.Collections.Generic;
using UnityEngine;

namespace NaitikAndNitish.Core
{
    [Serializable]
    public class CharacterStats
    {
        public int strength = 1;
        public int stealth = 1;
        public int intelligence = 1;
        public int driving = 1;
        public int charisma = 1;
        
        public int GetStat(StatType type) => type switch
        {
            StatType.Strength => strength,
            StatType.Stealth => stealth,
            StatType.Intelligence => intelligence,
            StatType.Driving => driving,
            StatType.Charisma => charisma,
            _ => 1
        };
        
        public void AddStat(StatType type, int amount)
        {
            switch (type)
            {
                case StatType.Strength: strength = Mathf.Clamp(strength + amount, 1, 10); break;
                case StatType.Stealth: stealth = Mathf.Clamp(stealth + amount, 1, 10); break;
                case StatType.Intelligence: intelligence = Mathf.Clamp(intelligence + amount, 1, 10); break;
                case StatType.Driving: driving = Mathf.Clamp(driving + amount, 1, 10); break;
                case StatType.Charisma: charisma = Mathf.Clamp(charisma + amount, 1, 10); break;
            }
        }
        
        public int TotalPoints => strength + stealth + intelligence + driving + charisma;
    }

    [Serializable]
    public class CharacterSkills
    {
        public bool silentTakedown = false;
        public bool quickHands = false;
        public bool silverTongue = false;
        public bool leadFoot = false;
        public bool ghost = false;
        
        public bool masterChef = false;
        public bool professor = false;
        public bool lawyerUp = false;
        public bool insideMan = false;
        public bool ghostNitish = false;
        
        public bool HasSkill(SkillType skill) => skill switch
        {
            SkillType.SilentTakedown => silentTakedown,
            SkillType.QuickHands => quickHands,
            SkillType.SilverTongue => silverTongue,
            SkillType.LeadFoot => leadFoot,
            SkillType.Ghost => ghost,
            SkillType.MasterChef => masterChef,
            SkillType.Professor => professor,
            SkillType.LawyerUp => lawyerUp,
            SkillType.InsideMan => insideMan,
            SkillType.GhostNitish => ghostNitish,
            _ => false
        };
        
        public void UnlockSkill(SkillType skill)
        {
            switch (skill)
            {
                case SkillType.SilentTakedown: silentTakedown = true; break;
                case SkillType.QuickHands: quickHands = true; break;
                case SkillType.SilverTongue: silverTongue = true; break;
                case SkillType.LeadFoot: leadFoot = true; break;
                case SkillType.Ghost: ghost = true; break;
                case SkillType.MasterChef: masterChef = true; break;
                case SkillType.Professor: professor = true; break;
                case SkillType.LawyerUp: lawyerUp = true; break;
                case SkillType.InsideMan: insideMan = true; break;
                case SkillType.GhostNitish: ghostNitish = true; break;
            }
        }
    }

    [Serializable]
    public class InventoryItem
    {
        public string itemID;
        public string displayName;
        public int quantity;
        public bool isEquipped;
        
        public InventoryItem(string id, string name, int qty = 1)
        {
            itemID = id;
            displayName = name;
            quantity = qty;
        }
    }

    [Serializable]
    public class JobData
    {
        public JobType jobType;
        public string jobName;
        public string description;
        public int basePay;
        public int reputationRequired;
        public StatType primaryStat;
        public int statLevelRequired;
        public bool isUnlocked;
        public bool isPrisonJob;
        public List<string> requiredItems = new List<string>();
    }

    [Serializable]
    public class EquipmentData
    {
        public string equipmentID;
        public string displayName;
        public string description;
        public int cost;
        public EquipmentSlot slot;
        public int armorBonus;
        public int stealthBonus;
        public int damageBonus;
        public bool isConsumable;
        public int maxStack;
    }

    public enum EquipmentSlot
    {
        Weapon,
        Armor,
        Gadget,
        Outfit,
        Consumable
    }

    [Serializable]
    public class WorldTime
    {
        public int day = 1;           // 1 = Monday, 7 = Sunday
        public int hour = 6;          // 0-23
        public int minute = 0;        // 0-59
        public float timeScale = 1f;  // 1 min real = 1 hour game (24 min = 1 day)
        
        public TimeOfDay GetTimeOfDay()
        {
            if (hour >= 4 && hour < 6) return TimeOfDay.EarlyMorning;
            if (hour >= 6 && hour < 10) return TimeOfDay.Morning;
            if (hour >= 10 && hour < 14) return TimeOfDay.Midday;
            if (hour >= 14 && hour < 18) return TimeOfDay.Afternoon;
            if (hour >= 18 && hour < 22) return TimeOfDay.Evening;
            return TimeOfDay.Night;
        }
        
        public string GetTimeString()
        {
            return $"{hour:D2}:{minute:D2}";
        }
        
        public string GetDayName()
        {
            string[] days = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
            return days[(day - 1) % 7];
        }
        
        public bool IsWeekend => day % 7 == 6 || day % 7 == 0; // Saturday/Sunday
        public bool IsHeistDay => day % 7 == 6; // Saturday
    }

    [Serializable]
    public class SaveData
    {
        public string version = "1.0";
        public long timestamp;
        
        // Game state
        public GameState currentState;
        public CharacterType activeCharacter;
        public WorldTime worldTime;
        public LocationType currentLocation;
        public Vector3Serializable playerPosition;
        public QuaternionSerializable playerRotation;
        
        // Economy
        public int fineFund = 0;        // Shared money for Nitish's fine
        public int naitikCash = 0;      // Personal spending
        public int nitishCash = 0;      // Personal spending (prison)
        public int bankBalance = 0;     // Safe storage
        
        // Characters
        public CharacterStats naitikStats;
        public CharacterStats nitishStats;
        public CharacterSkills naitikSkills;
        public CharacterSkills nitishSkills;
        public List<InventoryItem> naitikInventory;
        public List<InventoryItem> nitishInventory;
        public List<string> naitikEquipped;
        public List<string> nitishEquipped;
        
        // Progression
        public int currentDay = 1;
        public bool finePaid = false;
        public bool nitishReleased = false;
        public bool heistPrepared = false;
        public EndingType chosenEnding = EndingType.None;
        public Dictionary<string, int> jobReputation = new Dictionary<string, int>();
        public Dictionary<string, bool> flags = new Dictionary<string, bool>();
        
        // World state
        public List<string> unlockedLocations = new List<string>();
        public List<string> completedJobs = new List<string>();
    }

    [Serializable]
    public struct Vector3Serializable
    {
        public float x, y, z;
        public Vector3Serializable(Vector3 v) { x = v.x; y = v.y; z = v.z; }
        public Vector3 ToVector3() => new Vector3(x, y, z);
        public static implicit operator Vector3(Vector3Serializable v) => v.ToVector3();
        public static implicit operator Vector3Serializable(Vector3 v) => new Vector3Serializable(v);
    }

    [Serializable]
    public struct QuaternionSerializable
    {
        public float x, y, z, w;
        public QuaternionSerializable(Quaternion q) { x = q.x; y = q.y; z = q.z; w = q.w; }
        public Quaternion ToQuaternion() => new Quaternion(x, y, z, w);
        public static implicit operator Quaternion(QuaternionSerializable q) => q.ToQuaternion();
        public static implicit operator QuaternionSerializable(Quaternion q) => new QuaternionSerializable(q);
    }
}

[System.Serializable]
public class ItemStats
{
    public int damage = 10;
    public float range = 2f;
    public float fireRate = 1f;
    public int breakChance = 5; // percent chance to break on use
}