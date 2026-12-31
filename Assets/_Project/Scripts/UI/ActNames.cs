namespace TheLightHouse
{
    /// <summary>The five acts, named once. Every screen that names one asks here.</summary>
    public static class ActNames
    {
        static readonly string[] Names = { "First Light", "Night Watch", "The Storm", "The Keeper’s Trail", "Until Dawn" };
        static readonly string[] Numerals = { "I", "II", "III", "IV", "V" };
        public static int Count => Names.Length;
        public static string Name(int act) => act >= 1 && act <= Names.Length ? Names[act - 1] : "";
        public static string Numeral(int act) => act >= 1 && act <= Names.Length ? Numerals[act - 1] : "";
        /// <summary>The act number in a scene name such as Act3, or nought.</summary>
        public static int Of(string scene) => scene is { Length: 4 } && scene.StartsWith("Act", System.StringComparison.Ordinal) && scene[3] is >= '1' and <= '5' ? scene[3] - '0' : 0;
        public static string Full(int act) => $"Act {Numeral(act)} · {Name(act)}";
    }
}
