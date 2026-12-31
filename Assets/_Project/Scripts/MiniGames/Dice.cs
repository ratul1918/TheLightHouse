namespace TheLightHouse
{
    /// <summary>One seed, one board, on every machine. A race hands every keeper the same seed.</summary>
    internal sealed class Dice
    {
        uint state;
        internal Dice(int seed)
        {
            state = unchecked((uint)seed * 2654435761u) ^ 0x9E3779B9u;
            if (state == 0) state = 1;
            for (int i = 0; i < 6; i++) Roll();
        }

        uint Roll()
        {
            state ^= state << 13;
            state ^= state >> 17;
            return state ^= state << 5;
        }

        internal int Next(int count) => (int)(Roll() % (uint)count);
        internal int Between(int low, int high) => low + Next(high - low + 1);
        internal float Range(float low, float high) => low + (high - low) * (Roll() % 65536u) / 65535f;

        internal T[] Mix<T>(T[] items)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int j = Next(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
            return items;
        }
    }
}
