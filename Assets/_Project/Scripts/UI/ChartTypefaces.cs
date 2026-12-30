using UnityEngine;
namespace TheLightHouse
{
    public sealed class ChartTypefaces : ScriptableObject
    {
        public Font heading;

        static Font Load(string path)
        {
            var set = Resources.Load<ChartTypefaces>(path);
            return set && set.heading ? set.heading : Resources.Load<Font>("Interface/Inter") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        /// <summary>The title screen's lettering, for legacy labels.</summary>
        internal static Font Display => Load("Charts/typefaces");
        internal static Font Serif => Load("Interface/EntrySerif");
        internal static Font Hand => Load("Interface/KeeperHand");
    }
}
