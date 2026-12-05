using System.Collections.Generic;
using UnityEngine;
using IronFront.SaveSystem;

namespace IronFront.Missions
{
    /// <summary>
    /// 3 chapters x 20 stages = 60 stages. Objectives differ per stage
    /// (kills, survival, loot, placement) and unlock progressively.
    /// </summary>
    public class ChapterManager : MonoBehaviour
    {
        public const int ChapterCount = 3;
        public const int StagesPerChapter = 20;
        public const int TotalStages = ChapterCount * StagesPerChapter;

        public static ChapterManager Instance { get; private set; }

        readonly List<StageData> _stages = new List<StageData>();

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Destroy() is illegal in EditMode (EditMode tests add this
                // component), and Unity turns that error log into a test fail.
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            BuildStages();
        }

        void BuildStages()
        {
            _stages.Clear();
            for (int chapter = 0; chapter < ChapterCount; chapter++)
            {
                for (int i = 0; i < StagesPerChapter; i++)
                {
                    int index = chapter * StagesPerChapter + i;
                    _stages.Add(CreateStage(index, chapter, i));
                }
            }
        }

        StageData CreateStage(int index, int chapter, int within)
        {
            // Rotating objective types keep stages genuinely different.
            StageData.ObjectiveType type = (StageData.ObjectiveType)(index % 4);
            int target = 2 + (within / 4) + chapter * 2;
            int reward = 50 + within * 10 + chapter * 40;
            return new StageData
            {
                stageIndex = index,
                chapter = chapter,
                name = "Chapter " + (chapter + 1) + " — Stage " + (within + 1),
                objective = type,
                targetValue = target,
                xpReward = reward,
                difficulty = 1f + chapter * 0.5f + within * 0.05f
            };
        }

        public IReadOnlyList<StageData> Stages
        {
            get
            {
                // Belt and braces for EditMode tests: never expose an empty list
                // even if Awake has not run in this lifecycle.
                if (_stages.Count == 0) BuildStages();
                return _stages;
            }
        }

        public bool IsUnlocked(int stageIndex)
        {
            if (stageIndex <= 0) return true;
            return SaveSystem.SaveSystem.Data.unlockedStages != null &&
                   System.Array.IndexOf(SaveSystem.SaveSystem.Data.unlockedStages, stageIndex - 1) >= 0;
        }

        public bool IsCompleted(int stageIndex)
        {
            return SaveSystem.SaveSystem.Data.completedStages != null &&
                   System.Array.IndexOf(SaveSystem.SaveSystem.Data.completedStages, stageIndex) >= 0;
        }

        public void CompleteStage(int stageIndex)
        {
            var data = SaveSystem.SaveSystem.Data;
            var completed = new List<int>(data.completedStages ?? new int[0]);
            if (!completed.Contains(stageIndex)) completed.Add(stageIndex);
            data.completedStages = completed.ToArray();

            var unlocked = new List<int>(data.unlockedStages ?? new int[0]);
            if (!unlocked.Contains(stageIndex)) unlocked.Add(stageIndex);
            data.unlockedStages = unlocked.ToArray();

            SaveSystem.SaveSystem.AddXp(_stages[stageIndex].xpReward);
            SaveSystem.SaveSystem.Save();
            Debug.Log("[ChapterManager] Stage " + stageIndex + " completed. +" + _stages[stageIndex].xpReward + " XP");
        }

        /// <summary>Check a stage objective against match stats.</summary>
        public bool CheckObjective(int stageIndex, int kills, int placement, int lootCollected, bool survived)
        {
            StageData s = _stages[stageIndex];
            return s.objective switch
            {
                StageData.ObjectiveType.Kills => kills >= s.targetValue,
                StageData.ObjectiveType.Survival => survived,
                StageData.ObjectiveType.Loot => lootCollected >= s.targetValue,
                StageData.ObjectiveType.Placement => placement <= Mathf.Max(1, 20 - s.targetValue),
                _ => false
            };
        }
    }

    [System.Serializable]
    public class StageData
    {
        public int stageIndex;
        public int chapter;
        public string name;
        public ObjectiveType objective;
        public int targetValue;
        public int xpReward;
        public float difficulty;

        public enum ObjectiveType { Kills, Survival, Loot, Placement }
    }
}
