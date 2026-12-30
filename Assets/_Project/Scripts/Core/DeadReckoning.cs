using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// A second watch for keepers who have seen the dawn. No chart, a thirstier
    /// lamp and a restless house. Story, devices and saves stay the same.
    /// </summary>
    internal static class DeadReckoning
    {
        const string Finished = "watch.dawn-seen", Chosen = "watch.dead-reckoning";
        internal const float FuelUse = 1.25f;
        static string Account => KeeperProfile.Account ?? "offline";
        static string Key(string name) => name + "." + Account;
        internal static bool Unlocked => PlayerPrefs.GetInt(Key(Finished), 0) == 1;
        internal static bool Active => Unlocked && PlayerPrefs.GetInt(Key(Chosen), 0) == 1;
        internal static void SawDawn() => PlayerPrefs.SetInt(Key(Finished), 1);
        internal static void Choose(bool value) => PlayerPrefs.SetInt(Key(Chosen), value && Unlocked ? 1 : 0);
    }
}
