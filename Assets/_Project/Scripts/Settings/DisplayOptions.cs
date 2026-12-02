using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TheLightHouse
{
    [Serializable]
    internal struct DisplayOptions : IEquatable<DisplayOptions>
    {
        const string PrefsKey = "TheLightHouse_Display";
        public int width, height;
        public FullScreenMode mode;

        public DisplayOptions(int width, int height, FullScreenMode mode)
        {
            this.width = width;
            this.height = height;
            this.mode = mode;
        }

        internal Vector2Int Size => new(width, height);
        internal static DisplayOptions Current => new(Screen.width, Screen.height, Screen.fullScreenMode);
        internal static List<FullScreenMode> Modes
        {
            get
            {
                bool windows = Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor;
                bool mac = Application.platform is RuntimePlatform.OSXPlayer or RuntimePlatform.OSXEditor;
                var modes = new List<FullScreenMode> { FullScreenMode.Windowed, FullScreenMode.FullScreenWindow };
                if (windows || mac) modes.Add(FullScreenMode.MaximizedWindow);
                if (windows && Screen.resolutions.Length > 0) modes.Add(FullScreenMode.ExclusiveFullScreen);
                return modes;
            }
        }

        internal static List<Vector2Int> Sizes(FullScreenMode mode)
        {
            var sizes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).ToList();
            if (mode != FullScreenMode.ExclusiveFullScreen)
            {
                sizes.Add(Current.Size);
                int maxWidth = Screen.currentResolution.width;
                int maxHeight = Screen.currentResolution.height;
                sizes.AddRange(new Vector2Int[]
                {
                    new(1280, 720), new(1600, 900), new(1920, 1080), new(1920, 1200),
                    new(2560, 1440), new(2560, 1080), new(3440, 1440), new(3840, 2160)
                }.Where(size => size.x <= maxWidth && size.y <= maxHeight));
            }
            return sizes.Where(size => size.x > 0 && size.y > 0).Distinct()
                .OrderBy(size => size.x).ThenBy(size => size.y).ToList();
        }

        internal static void RestoreSaved()
        {
            if (!Application.isPlaying || !TryLoad(out var saved) || !Modes.Contains(saved.mode)) return;
            if (saved.mode == FullScreenMode.ExclusiveFullScreen && !Sizes(saved.mode).Contains(saved.Size)) return;
            if (!saved.Equals(Current)) saved.Apply();
        }

        internal static bool TryLoad(out DisplayOptions saved)
        {
            saved = default;
            if (!PlayerPrefs.HasKey(PrefsKey)) return false;
            try { saved = JsonUtility.FromJson<DisplayOptions>(PlayerPrefs.GetString(PrefsKey)); }
            catch (ArgumentException) { return false; }
            return saved.width > 0 && saved.height > 0;
        }

        internal void Save()
        {
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        internal void Apply() => Screen.SetResolution(width, height, mode);
        public bool Equals(DisplayOptions other) => width == other.width && height == other.height && mode == other.mode;
    }
}
