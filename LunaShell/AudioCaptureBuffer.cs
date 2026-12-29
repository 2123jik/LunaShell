using System;
using System.Collections.Generic;

namespace LunaShell
{
    internal sealed class AudioCaptureRing
    {
        private readonly float[] _ring;
        private int _write;
        private int _count;

        public AudioCaptureRing(int capacity)
        {
            _ring = new float[Math.Max(1, capacity)];
        }

        public void Write(float[] samples)
        {
            int len = samples.Length;
            if (len == 0) return;
            if (len >= _ring.Length)
            {
                Array.Copy(samples, len - _ring.Length, _ring, 0, _ring.Length);
                _write = 0;
                _count = _ring.Length;
                return;
            }
            int first = Math.Min(len, _ring.Length - _write);
            Array.Copy(samples, 0, _ring, _write, first);
            if (len > first)
                Array.Copy(samples, first, _ring, 0, len - first);
            _write = (_write + len) % _ring.Length;
            _count = Math.Min(_ring.Length, _count + len);
        }

        public List<float> SnapshotAsList(int initialCapacity)
        {
            var list = new List<float>(Math.Max(initialCapacity, _count));
            if (_count == 0) return list;
            int start = (_write - _count + _ring.Length) % _ring.Length;
            int first = Math.Min(_count, _ring.Length - start);
            for (int i = 0; i < first; i++) list.Add(_ring[start + i]);
            for (int i = 0; i < _count - first; i++) list.Add(_ring[i]);
            return list;
        }
    }

    internal static class AudioCaptureAnalyzer
    {
        public static float[] TrimPreRollSilence(List<float> samples, int sr, double thr)
        {
            int win = Math.Max(128, sr / 50);
            int firstActive = 0;
            for (int i = 0; i + win <= samples.Count; i += win)
            {
                double sq = 0;
                for (int j = 0; j < win; j++) sq += samples[i + j] * samples[i + j];
                if (Math.Sqrt(sq / win) > thr * 0.75) { firstActive = i; break; }
            }
            int keepFrom = Math.Max(0, firstActive - (int)(sr * 0.12));
            return samples.GetRange(keepFrom, samples.Count - keepFrom).ToArray();
        }

        public static (double threshold, double peak) AnalyzePreRoll(List<float> preRoll, int sr)
        {
            int win = Math.Max(128, sr / 50);
            var rmsList = new List<double>();
            double peak = 0;
            for (int i = 0; i + win <= preRoll.Count; i += win)
            {
                double sq = 0;
                for (int j = 0; j < win; j++) sq += preRoll[i + j] * preRoll[i + j];
                double r = Math.Sqrt(sq / win);
                rmsList.Add(r);
                if (r > peak) peak = r;
            }
            if (rmsList.Count == 0) return (0.004, peak);
            rmsList.Sort();
            double floor = rmsList[Math.Min(rmsList.Count - 1, rmsList.Count / 4)];
            double thr = Math.Clamp(Math.Max(0.0025, floor * 1.45), 0.0025, 0.05);
            return (thr, peak);
        }
    }
}