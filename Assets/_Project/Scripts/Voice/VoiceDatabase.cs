using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse.Voice
{
    [CreateAssetMenu(fileName = "VoiceDatabase", menuName = "TheLightHouse/Voice/Voice Database")]
    public sealed class VoiceDatabase : ScriptableObject
    {
        [SerializeField] private List<VoiceLine> allLines = new();
        private readonly Dictionary<string, VoiceLine> _lookup = new(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyList<VoiceLine> AllLines => allLines;
        private static VoiceDatabase runtime;

        static ResourceRequest loading;
        internal static void Preload()
        {
            if (runtime || loading != null) return;
            loading = Resources.LoadAsync<VoiceDatabase>("VoiceDatabase");
            loading.completed += operation =>
            {
                if (!runtime) runtime = ((ResourceRequest)operation).asset as VoiceDatabase;
                loading = null;
            };
        }

        public static VoiceDatabase LoadRuntime()
        {
            if (!runtime) runtime = Resources.Load<VoiceDatabase>("VoiceDatabase");
            return runtime;
        }

        public VoiceLine FindDialogue(DialogueLine requested)
        {
            if (string.IsNullOrWhiteSpace(requested.text)) return null;
            SpeakerId? speaker = requested.speaker switch
            {
                "Daniel" => SpeakerId.DanielHale,
                "Boatman" => SpeakerId.Boatman,
                "Marta" or "Marta (recording)" or "Harbor Board Recording" => SpeakerId.Marta,
                "Thomas Crane" => SpeakerId.ThomasCrane,
                "The Drowned" => SpeakerId.TheDrowned,
                _ => null
            };
            if (speaker == null) return null;
            foreach (var line in allLines)
            {
                if (line && line.Speaker == speaker &&
                    string.Equals(line.Text.Trim(), requested.text.Trim(), StringComparison.OrdinalIgnoreCase))
                    return line;
            }
            return null;
        }

        public void InitializeLookup()
        {
            _lookup.Clear();
            if (allLines == null) return;

            foreach (var line in allLines)
            {
                if (line != null && !string.IsNullOrEmpty(line.LineId))
                {
                    _lookup[line.LineId] = line;
                }
            }
        }

        public bool TryGetLine(string id, out VoiceLine line)
        {
            if (string.IsNullOrEmpty(id))
            {
                line = null;
                return false;
            }

            if (_lookup.Count != allLines.Count)
            {
                InitializeLookup();
            }

            if (string.Equals(id, "A4_MARTA_REVEAL_001", StringComparison.OrdinalIgnoreCase))
            {
                if (_lookup.TryGetValue("A1_MARTA_001", out line)) return true;
            }

            return _lookup.TryGetValue(id, out line);
        }

        public VoiceLine GetLine(string id)
        {
            TryGetLine(id, out var line);
            return line;
        }

        public void SetLines(IEnumerable<VoiceLine> lines)
        {
            allLines.Clear();
            if (lines != null)
            {
                allLines.AddRange(lines);
            }
            InitializeLookup();
        }

        public void AddLine(VoiceLine line)
        {
            if (line == null || string.IsNullOrEmpty(line.LineId)) return;
            if (!allLines.Contains(line))
            {
                allLines.Add(line);
            }
            _lookup[line.LineId] = line;
        }

        public List<VoiceLine> GetLinesBySpeaker(SpeakerId speaker)
        {
            var result = new List<VoiceLine>();
            foreach (var line in allLines)
            {
                if (line != null && line.Speaker == speaker)
                {
                    result.Add(line);
                }
            }
            return result;
        }

        public List<VoiceLine> GetLinesByAct(int actNumber)
        {
            var prefix = $"A{actNumber}_";
            var result = new List<VoiceLine>();
            foreach (var line in allLines)
            {
                if (line != null && !string.IsNullOrEmpty(line.LineId) && line.LineId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(line);
                }
            }
            return result;
        }
    }
}
