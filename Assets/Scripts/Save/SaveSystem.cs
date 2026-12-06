using System;
using System.IO;
using UnityEngine;
using NaitikAndNitish.Core;

namespace NaitikAndNitish.Save
{
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }
        
        private const string SAVE_FOLDER = "Saves";
        private const string SAVE_EXTENSION = ".json";
        private const int MAX_SAVE_SLOTS = 3;
        
        private string savePath;
        
        public event Action<string> OnSaveComplete;
        public event Action<string> OnLoadComplete;
        public event Action<string> OnSaveFailed;
        public event Action<string> OnLoadFailed;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            savePath = Path.Combine(Application.persistentDataPath, SAVE_FOLDER);
            if (!Directory.Exists(savePath))
                Directory.CreateDirectory(savePath);
        }
        
        public void SaveGame(int slot, SaveData data)
        {
            try
            {
                data.timestamp = DateTime.Now.Ticks;
                string json = JsonUtility.ToJson(data, true);
                string filePath = GetSaveFilePath(slot);
                File.WriteAllText(filePath, json);
                
                // Also save metadata
                SaveMetadata(slot, data);
                
                Debug.Log($"[SaveSystem] Game saved to slot {slot}: {filePath}");
                OnSaveComplete?.Invoke($"Slot {slot}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Save failed: {e.Message}");
                OnSaveFailed?.Invoke(e.Message);
            }
        }
        
        public SaveData LoadGame(int slot)
        {
            try
            {
                string filePath = GetSaveFilePath(slot);
                if (!File.Exists(filePath))
                {
                    OnLoadFailed?.Invoke($"Save slot {slot} not found");
                    return null;
                }
                
                string json = File.ReadAllText(filePath);
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                
                // Version migration
                data = MigrateSaveData(data);
                
                Debug.Log($"[SaveSystem] Game loaded from slot {slot}");
                OnLoadComplete?.Invoke($"Slot {slot}");
                return data;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Load failed: {e.Message}");
                OnLoadFailed?.Invoke(e.Message);
                return null;
            }
        }
        
        public SaveSlotInfo[] GetSaveSlots()
        {
            SaveSlotInfo[] slots = new SaveSlotInfo[MAX_SAVE_SLOTS];
            
            for (int i = 0; i < MAX_SAVE_SLOTS; i++)
            {
                string metaPath = GetMetaFilePath(i);
                if (File.Exists(metaPath))
                {
                    try
                    {
                        string json = File.ReadAllText(metaPath);
                        slots[i] = JsonUtility.FromJson<SaveSlotInfo>(json);
                    }
                    catch
                    {
                        slots[i] = new SaveSlotInfo { slot = i, isEmpty = true };
                    }
                }
                else
                {
                    slots[i] = new SaveSlotInfo { slot = i, isEmpty = true };
                }
            }
            return slots;
        }
        
        public void DeleteSave(int slot)
        {
            string filePath = GetSaveFilePath(slot);
            string metaPath = GetMetaFilePath(slot);
            
            if (File.Exists(filePath)) File.Delete(filePath);
            if (File.Exists(metaPath)) File.Delete(metaPath);
            
            Debug.Log($"[SaveSystem] Save slot {slot} deleted");
        }
        
        public void AutoSave(SaveData data)
        {
            SaveGame(0, data); // Slot 0 = autosave
        }
        
        private string GetSaveFilePath(int slot) => Path.Combine(savePath, $"save_slot_{slot}{SAVE_EXTENSION}");
        private string GetMetaFilePath(int slot) => Path.Combine(savePath, $"save_slot_{slot}_meta{SAVE_EXTENSION}");
        
        private void SaveMetadata(int slot, SaveData data)
        {
            SaveSlotInfo info = new SaveSlotInfo
            {
                slot = slot,
                isEmpty = false,
                timestamp = data.timestamp,
                day = data.worldTime.day,
                time = data.worldTime.GetTimeString(),
                location = data.currentLocation.ToString(),
                fineProgress = $"{data.fineFund}/50000",
                activeCharacter = data.activeCharacter.ToString(),
                ending = data.chosenEnding.ToString()
            };
            
            string json = JsonUtility.ToJson(info, true);
            File.WriteAllText(GetMetaFilePath(slot), json);
        }
        
        private SaveData MigrateSaveData(SaveData data)
        {
            if (string.IsNullOrEmpty(data.version))
            {
                data.version = "1.0";
            }
            // Future migrations go here
            return data;
        }
    }
    
    [Serializable]
    public class SaveSlotInfo
    {
        public int slot;
        public bool isEmpty = true;
        public long timestamp;
        public int day;
        public string time;
        public string location;
        public string fineProgress;
        public string activeCharacter;
        public string ending;
        
        public DateTime GetDateTime() => new DateTime(timestamp);
        public string GetDisplayName() => isEmpty ? $"Slot {slot + 1} [Empty]" : $"Slot {slot + 1} - Day {day} {time} - {location}";
    }
}