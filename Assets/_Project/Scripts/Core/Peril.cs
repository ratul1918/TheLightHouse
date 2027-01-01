namespace TheLightHouse
{
    /// <summary>
    /// What the difficulty in Options changes on the island. It never changes how much a blow hurts:
    /// Story gives more time and warning, Nightmare takes them away.
    /// </summary>
    static class Peril
    {
        static int Level => GameSettingsManager.Instance ? UnityEngine.Mathf.Clamp(GameSettingsManager.Instance.CurrentOptions.difficulty, 0, 2) : 1;
        static float Of(float story, float survival, float nightmare) => Level switch { 0 => story, 2 => nightmare, _ => survival };

        /// <summary>How far off Crane hears a sound.</summary>
        internal static float Hearing => Of(.7f, 1, 1.4f);
        /// <summary>How long he goes on looking.</summary>
        internal static float Search => Of(.65f, 1, 1.7f);
        /// <summary>The time he gives on the first meeting.</summary>
        internal static float Grace => Of(1.35f, 1, .7f);
        /// <summary>Seconds before he speaks again on seeing Daniel. Less speech is less warning.</summary>
        internal static float Silence => Of(.7f, 1, 4);
        /// <summary>How long the dead reach before they close their hands.</summary>
        internal static float Reach => Of(1.4f, 1, .8f);
        /// <summary>Time between one of the dead and the next.</summary>
        internal static float Between => Of(1.5f, 1, .75f);
        /// <summary>How long the house lets him stand still.</summary>
        internal static float Patience => Of(1.6f, 1, .6f);
    }
}
