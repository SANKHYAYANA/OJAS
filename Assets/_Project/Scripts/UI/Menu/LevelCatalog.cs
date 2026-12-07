using System;
using UnityEngine;

namespace Ojas.UI.Menu
{
    /// <summary>The levels the menus list, in order (number, title, scene). Built by OJAS/Build/Main Menu and Pause.</summary>
    [CreateAssetMenu(menuName = "OJAS/Level Catalog", fileName = "LevelCatalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public int number;
            public string title;
            public string scene;
        }

        public Entry[] levels = new Entry[0];

        /// <summary>First level that isn't finished yet and can be played; the last level if all are done.</summary>
        public string FirstUnfinishedScene()
        {
            if (levels == null || levels.Length == 0) return null;
            for (int i = 0; i < levels.Length; i++)
            {
                if (Ojas.Core.ProgressSave.IsCompleted(levels[i].number)) continue;
                if (Ojas.Core.ProgressSave.IsUnlocked(levels[i].number)) return levels[i].scene;
                break;
            }
            int last = levels.Length - 1;
            while (last > 0 && !Ojas.Core.ProgressSave.IsUnlocked(levels[last].number)) last--;
            return levels[last].scene;
        }
    }
}
