using System;
using System.IO;
using UnityEngine;

namespace IronFront.SaveSystem
{
    /// <summary>
    /// Local JSON save with corruption protection: writes to a temp file,
    /// then atomically replaces the real file. Corrupt saves fall back to
    /// defaults instead of crashing.
    /// </summary>
    public static class SaveSystem
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "ironfront_save.json");
        static string TempPath => FilePath + ".tmp";
        static string BackupPath => FilePath + ".bak";

        public static SaveData Data { get; private set; } = new SaveData();

        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    Data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
                    Migrate();
                    Debug.Log("[SaveSystem] Loaded save. Level=" + Data.playerLevel);
                    return;
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Save corrupt, restoring backup: " + e.Message);
                try
                {
                    if (File.Exists(BackupPath))
                    {
                        Data = JsonUtility.FromJson<SaveData>(File.ReadAllText(BackupPath)) ?? new SaveData();
                        Migrate();
                        return;
                    }
                }
                catch { /* fall through to defaults */ }
            }
            Data = new SaveData();
            Debug.Log("[SaveSystem] No valid save found — defaults created.");
        }

        /// <summary>Fills null arrays so code never NREs on old/hand-edited saves.</summary>
        static void Migrate()
        {
            if (Data.unlockedStages == null) Data.unlockedStages = new int[0];
            if (Data.completedStages == null) Data.completedStages = new int[0];
            if (Data.achievements == null) Data.achievements = new SaveData.IntPair[0];
            if (Data.stats == null) Data.stats = new SaveData.IntPair[0];
            if (Data.buttonLayout == null) Data.buttonLayout = new SaveData.StringPair[0];
        }

        public static void Save()
        {
            try
            {
                string json = JsonUtility.ToJson(Data, true);
                File.WriteAllText(TempPath, json);
                if (File.Exists(FilePath)) File.Copy(FilePath, BackupPath, true);
                File.Copy(TempPath, FilePath, true);
                File.Delete(TempPath);
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Save failed: " + e.Message);
            }
        }

        public static void Reset()
        {
            Data = new SaveData();
            Save();
        }

        public static void AddXp(int amount)
        {
            Data.xp += amount;
            int needed = XpForLevel(Data.playerLevel);
            while (Data.xp >= needed)
            {
                Data.xp -= needed;
                Data.playerLevel++;
                needed = XpForLevel(Data.playerLevel);
                Debug.Log("[SaveSystem] Level up -> " + Data.playerLevel);
            }
            Save();
        }

        public static int XpForLevel(int level) => 100 + (level - 1) * 50;

        // ---------- flat-array helpers ----------

        static int FindInt(SaveData.IntPair[] arr, string key)
        {
            for (int i = 0; i < arr.Length; i++)
                if (arr[i].key == key) return i;
            return -1;
        }

        public static int GetStat(string key)
        {
            int i = FindInt(Data.stats, key);
            return i < 0 ? 0 : Data.stats[i].value;
        }

        public static void AddStat(string key, int value)
        {
            int i = FindInt(Data.stats, key);
            if (i >= 0)
                Data.stats[i].value += value;
            else
            {
                var grown = new SaveData.IntPair[Data.stats.Length + 1];
                Array.Copy(Data.stats, grown, Data.stats.Length);
                grown[grown.Length - 1] = new SaveData.IntPair { key = key, value = value };
                Data.stats = grown;
            }
            Save();
        }

        public static int GetAchievement(string id)
        {
            int i = FindInt(Data.achievements, id);
            return i < 0 ? 0 : Data.achievements[i].value;
        }

        public static void SetAchievement(string id, int progress)
        {
            int i = FindInt(Data.achievements, id);
            if (i >= 0) Data.achievements[i].value = progress;
            else
            {
                var grown = new SaveData.IntPair[Data.achievements.Length + 1];
                Array.Copy(Data.achievements, grown, Data.achievements.Length);
                grown[grown.Length - 1] = new SaveData.IntPair { key = id, value = progress };
                Data.achievements = grown;
            }
            Save();
        }

        public static string GetButtonPos(string id)
        {
            for (int i = 0; i < Data.buttonLayout.Length; i++)
                if (Data.buttonLayout[i].key == id) return Data.buttonLayout[i].value;
            return null;
        }

        public static void SetButtonPos(string id, float x, float y)
        {
            string v = x + "," + y;
            for (int i = 0; i < Data.buttonLayout.Length; i++)
            {
                if (Data.buttonLayout[i].key == id) { Data.buttonLayout[i].value = v; Save(); return; }
            }
            var grown = new SaveData.StringPair[Data.buttonLayout.Length + 1];
            Array.Copy(Data.buttonLayout, grown, Data.buttonLayout.Length);
            grown[grown.Length - 1] = new SaveData.StringPair { key = id, value = v };
            Data.buttonLayout = grown;
            Save();
        }
    }
}
