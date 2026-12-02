#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace TheLightHouse
{
    [RequireComponent(typeof(AudioListener))]
    public sealed class AudioEvidenceCapture : MonoBehaviour
    {
        float[] samples;
        int count, channels, rate;
        readonly object sampleLock = new();

        public void Begin(float seconds)
        {
            rate = AudioSettings.outputSampleRate;
            lock (sampleLock)
            {
                samples = new float[Mathf.CeilToInt(rate * seconds * 8)];
                count = channels = 0;
            }
        }

        void OnAudioFilterRead(float[] data, int channelCount)
        {
            lock (sampleLock)
            {
                if (samples == null || count + data.Length > samples.Length) return;
                channels = channelCount;
                Array.Copy(data, 0, samples, count, data.Length);
                count += data.Length;
            }
        }

        public (int Samples, float Peak) End(string path)
        {
            lock (sampleLock)
            {
                if (count == 0) return (0, 0);
                using var writer = new BinaryWriter(File.Create(path));
                writer.Write(new[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + count * 2);
                writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)channels);
                writer.Write(rate);
                writer.Write(rate * channels * 2);
                writer.Write((short)(channels * 2));
                writer.Write((short)16);
                writer.Write(new[] { 'd', 'a', 't', 'a' });
                writer.Write(count * 2);
                float peak = 0;
                for (int i = 0; i < count; i++)
                {
                    peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
                    writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue));
                }
                samples = null;
                return (count, peak);
            }
        }
    }
}
#endif
