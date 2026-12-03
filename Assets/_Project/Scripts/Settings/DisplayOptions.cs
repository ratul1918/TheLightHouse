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
        internal static Vector2Int DesktopSize
        {
            get
            {
                var monitor = Screen.mainWindowDisplayInfo;
                if (monitor.width > 0 && monitor.height > 0)
                    return new Vector2Int(monitor.width, monitor.height);
                var desktop = Screen.currentResolution;
                return new Vector2Int(desktop.width, desktop.height);
            }
        }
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
                var desktopSize = DesktopSize;
                sizes.Add(Current.Size);
                sizes.Add(desktopSize);
                sizes.Add(RecommendSize(desktopSize));
                sizes.AddRange(new Vector2Int[]
                {
                    new(1280, 720), new(1366, 768), new(1440, 900), new(1600, 900), new(1920, 1080), new(1920, 1200),
                    new(2560, 1080), new(2560, 1440), new(2560, 1600), new(3440, 1440), new(3840, 2160)
                }.Where(size => size.x <= desktopSize.x && size.y <= desktopSize.y));
            }
            return sizes.Where(size => size.x > 0 && size.y > 0).Distinct()
                .OrderBy(size => size.x).ThenBy(size => size.y).ToList();
        }

        internal static void RestoreSaved()
        {
            if (!Application.isPlaying) return;
            bool desktopPlayer = Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.OSXPlayer;
            if (desktopPlayer && Array.Exists(Environment.GetCommandLineArgs(), arg =>
                arg is "-screen-width" or "-screen-height" or "-screen-fullscreen" or "-window-mode"))
                return;

            var desktop = DesktopSize;
            if (TryLoad(out var saved) && Modes.Contains(saved.mode) && saved.FitsDisplay(desktop))
            {
                if (!saved.Equals(Current)) saved.Apply();
                return;
            }

            if (!desktopPlayer) return;
            var size = RecommendSize(desktop);
            var recommended = new DisplayOptions(size.x, size.y, FullScreenMode.FullScreenWindow);
            if (size.x > 0 && size.y > 0 && !recommended.Equals(Current))
                recommended.Apply();
        }

        bool FitsDisplay(Vector2Int desktop)
        {
            if (mode != FullScreenMode.ExclusiveFullScreen && width <= desktop.x && height <= desktop.y)
                return true;

            foreach (var resolution in Screen.resolutions)
                if (resolution.width == width && resolution.height == height)
                    return true;
            return false;
        }

        internal static Vector2Int RecommendSize(Vector2Int desktop)
        {
            if (desktop.x <= 0 || desktop.y <= 0) return desktop;
            var limit = desktop.x >= desktop.y * 2f ? new Vector2Int(2560, 1080) : new Vector2Int(1920, 1200);
            float scale = Mathf.Min(1f, limit.x / (float)desktop.x, limit.y / (float)desktop.y);
            if (scale >= 1f) return desktop;
            return new Vector2Int(2 * Mathf.FloorToInt(desktop.x * scale / 2f), 2 * Mathf.FloorToInt(desktop.y * scale / 2f));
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
