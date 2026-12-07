using System;
using UnityEngine;

namespace Ojas.Core
{
    /// <summary>
    /// The one owner of "the game is paused" (pause menu, app sent to the background). Freezes time; AudioManager pauses the music and loops (UI clicks still play).
    /// Other systems that change Time.timeScale (HitStop) check <see cref="IsPaused"/> so they never unpause by accident.
    /// </summary>
    public static class GamePause
    {
        public static bool IsPaused { get; private set; }

        /// <summary>Raised when the pause state changes. Argument: paused.</summary>
        public static event Action<bool> Changed;

        public static void Set(bool paused)
        {
            if (paused == IsPaused) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            Changed?.Invoke(paused);
        }

        /// <summary>Call before loading a scene: time and audio always run in a fresh scene.</summary>
        public static void Clear()
        {
            Set(false);
            Time.timeScale = 1f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsPaused = false;
            Changed = null;
        }
    }
}
