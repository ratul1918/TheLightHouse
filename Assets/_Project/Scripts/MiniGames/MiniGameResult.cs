using System;

namespace TheLightHouse
{
    [Serializable]
    internal sealed class MiniGameResult
    {
        public string eventId = Guid.NewGuid().ToString("D");
        public string sessionId;
        public string gameId;
        public string mode;
        public string outcome;
        public int attempt;
        public int score;
        public float durationSeconds;
    }
}
