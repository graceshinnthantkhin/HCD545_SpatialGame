using System;
using UnityEngine;

namespace LightsOut.Environment
{
    /// <summary>
    /// Scare level chosen on the start panel: Normal (default, for testers new to VR)
    /// or Extreme (for the demo). Remembered between sessions on the headset.
    /// </summary>
    public static class ScareSettings
    {
        const string Key = "LightsOut.ScareExtreme";

        public static event Action<bool> Changed;

        public static bool Extreme
        {
            get => PlayerPrefs.GetInt(Key, 0) == 1;
            set
            {
                if (value == Extreme) return;
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke(value);
            }
        }
    }
}
