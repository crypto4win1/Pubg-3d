using System;

namespace IronFront.SaveSystem
{
    /// <summary>
    /// Serializable save payload. Versioned so future builds can migrate.
    /// JsonUtility cannot serialize Dictionary — key/value pairs are stored
    /// as flat arrays instead.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        // Generic string->int pair for stats/achievements.
        [Serializable]
        public class IntPair { public string key; public int value; }

        // Generic string->string pair for button layout overrides.
        [Serializable]
        public class StringPair { public string key; public string value; }

        public int version = 1;
        public int playerLevel = 1;
        public int xp = 0;
        public int[] unlockedStages = new int[0];
        public int[] completedStages = new int[0];
        public IntPair[] achievements = new IntPair[0];
        public IntPair[] stats = new IntPair[0];

        // Settings
        public float masterVolume = 0.8f;
        public float musicVolume = 0.6f;
        public float sfxVolume = 0.9f;
        public float cameraSensitivity = 1.0f;
        public float joystickSensitivity = 1.0f;
        public int graphicsTier = 1; // 0 Performance, 1 Balanced, 2 High
        public float buttonScale = 1.0f;
        public float buttonOpacity = 0.85f;
        public bool nightVisionOn = false;

        // Button layout overrides (id -> "x,y" anchored position)
        public StringPair[] buttonLayout = new StringPair[0];
    }
}
