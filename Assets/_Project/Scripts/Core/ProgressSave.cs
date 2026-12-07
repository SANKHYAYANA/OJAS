using System;
using System.IO;
using UnityEngine;

namespace Ojas.Core
{
    /// <summary>
    /// Level progress (which levels are unlocked and finished, and the last level played), saved as a small JSON file.
    /// Writes are atomic (temp file, then replace). A corrupt file is backed up and progress starts fresh; nothing here
    /// ever throws into gameplay. Levels are recognised by scene name "Level_NN".
    /// </summary>
    public static class ProgressSave
    {
        [Serializable]
        private sealed class Data
        {
            public int version = 1;
            public int highestUnlocked = 1;
            public string lastScene = "";
            public int completedMask;
        }

        /// <summary>The main menu scene (Results and the pause menu go back to it).</summary>
        public const string MainMenuScene = "MainMenu";

        private const string FileName = "progress.json";
        private static Data data;

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>Highest level number the player may start (at least 1).</summary>
        public static int HighestUnlocked { get { Ensure(); return Mathf.Max(1, data.highestUnlocked); } }

        /// <summary>Scene of the level to continue, or empty if none.</summary>
        public static string LastScene { get { Ensure(); return data.lastScene ?? ""; } }

        public static bool IsCompleted(int levelNumber)
        {
            Ensure();
            return levelNumber >= 1 && levelNumber <= 31 && (data.completedMask & (1 << (levelNumber - 1))) != 0;
        }

        public static bool IsUnlocked(int levelNumber) => levelNumber >= 1 && levelNumber <= HighestUnlocked;

        /// <summary>"Level_07" -> 7; anything else -> 0.</summary>
        public static int LevelNumberOf(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith("Level_")) return 0;
            return int.TryParse(sceneName.Substring(6), out int n) && n > 0 ? n : 0;
        }

        public static string SceneOf(int levelNumber) => levelNumber < 10 ? "Level_0" + levelNumber : "Level_" + levelNumber;

        public static void RecordStarted(string sceneName)
        {
            int n = LevelNumberOf(sceneName);
            if (n <= 0) return; // test scenes don't count
            Ensure();
            data.lastScene = sceneName;
            if (n > data.highestUnlocked) data.highestUnlocked = n;
            Save();
        }

        public static void RecordCompleted(string sceneName)
        {
            int n = LevelNumberOf(sceneName);
            if (n <= 0 || n > 31) return;
            Ensure();
            data.completedMask |= 1 << (n - 1);
            if (n + 1 > data.highestUnlocked) data.highestUnlocked = n + 1;
            // Continue goes on to the next level once it exists.
            string next = SceneOf(n + 1);
            if (Application.CanStreamedLevelBeLoaded(next)) data.lastScene = next;
            Save();
        }

        /// <summary>Forgets all progress (dev menu / settings).</summary>
        public static void ResetAll()
        {
            data = new Data();
            Save();
        }

        private static void Ensure()
        {
            if (data != null) return;
            string path = FilePath;
            try
            {
                if (File.Exists(path))
                {
                    data = JsonUtility.FromJson<Data>(File.ReadAllText(path));
                    if (data == null || data.version < 1) throw new InvalidDataException("empty or unknown save");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[ProgressSave] Save file could not be read (" + e.Message + "); backing it up and starting fresh.");
                try { File.Copy(path, path + ".corrupt", true); } catch (Exception) { /* backup is best effort */ }
                data = null;
            }
            if (data == null) data = new Data();
        }

        private static void Save()
        {
            string path = FilePath, tmp = path + ".tmp";
            try
            {
                File.WriteAllText(tmp, JsonUtility.ToJson(data));
                if (File.Exists(path))
                {
                    try { File.Replace(tmp, path, null); }
                    catch (Exception) { File.Copy(tmp, path, true); File.Delete(tmp); } // platforms without Replace
                }
                else File.Move(tmp, path);
            }
            catch (Exception e)
            {
                Debug.LogError("[ProgressSave] Could not save progress: " + e.Message);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => data = null;
    }
}
