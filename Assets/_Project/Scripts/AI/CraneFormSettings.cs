using UnityEngine;

namespace TheLightHouse
{
    public sealed class CraneFormSettings : ScriptableObject
    {
        [SerializeField] private bool campaignRevealEnabled = true;
        [SerializeField] private string revealBeat = "A3-B04";
        [SerializeField] private string revealScene = "Act3";
        [SerializeField] private string[] continuationScenes = { "Act4", "Act5" };
        [SerializeField, Min(0f)] private float concealmentSeconds = .36f;
        [SerializeField, Min(0f)] private float flareSeconds = .65f;
        [SerializeField, Min(0f)] private float flareMultiplier = 1.85f;

        [SerializeField, Range(0, 24)] private int mistCount = 12;
        [SerializeField, Range(0, 12)] private int reducedMistCount = 4;
        [SerializeField, Range(0f, 1f)] private float revealHumGain = .42f;

        internal int MistCount => mistCount;
        internal int ReducedMistCount => Mathf.Min(mistCount, reducedMistCount);
        internal float RevealHumGain => revealHumGain;
        internal bool CampaignRevealEnabled => campaignRevealEnabled;
        internal string RevealBeat => revealBeat;
        internal string RevealScene => revealScene;
        internal float ConcealmentSeconds => concealmentSeconds;
        internal float FlareSeconds => flareSeconds;
        internal float FlareMultiplier => flareMultiplier;
        internal bool CanRestoreIn(string scene) => scene == revealScene ||
            System.Array.IndexOf(continuationScenes, scene) >= 0;
    }
}
