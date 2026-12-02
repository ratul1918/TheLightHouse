namespace TheLightHouse
{
    public static class NetworkRuntimeState
    {
        public static string Status{get;private set;}="Offline";
        public static float StormIntensity{get;private set;}
        public static float ServerPressureMultiplier{get;private set;}=1f;
        public static long LastSequence{get;private set;}
        public static float LatencyMilliseconds{get;private set;}
        public static string CloudStatus { get; private set; } = "Local";
        public static int CloudRevision { get; private set; }
        public static long AppliedStormSequence { get; private set; }
        public static int ConnectionNumber { get; private set; }
        internal static void RecordStormSequence(long seq) => AppliedStormSequence = seq;
        public static string LastMessageType { get; private set; }
        internal static void SetCloudStatus(string status, int revision) { CloudStatus = status; CloudRevision = revision; }
        public static bool ServerInfluenceEnabled{get;private set;}
        public static event System.Action<string,string,long> DirectorMessage;
        public static void SetStatus(string value, bool connected)
        {
            if (connected && Status != value) ConnectionNumber++;
            Status = value;
            GameEvents.RaiseServerConnectionChanged(new(value, connected));
        }
        public static void SetStorm(float value,long sequence){StormIntensity=value;GameEvents.RaiseServerStormState(new(value,sequence));}
        public static void RaiseDirectorMessage(string type,string payload,long sequence){LastSequence=sequence;LastMessageType=type;DirectorMessage?.Invoke(type,payload,sequence);}
        internal static void SetLatency(float value) => LatencyMilliseconds = UnityEngine.Mathf.Max(0f, value);
        public static void SetDirectorState(float pressure,float latency,bool active){ServerPressureMultiplier=pressure;LatencyMilliseconds=latency;ServerInfluenceEnabled=active;}
    }
}
