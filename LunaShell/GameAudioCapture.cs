using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Wave;

namespace LunaShell
{
    public sealed class GameAudioCapture : IDisposable
    {
        private WasapiLoopbackCapture _cap;
        private readonly object _lock = new object();
        private float[] _ring;
        private int _ringWrite;
        private int _ringCount;
        private int _sampleRate = 48000;
        private bool _capturingUtterance;
        private List<float> _utterance;
        private TaskCompletionSource<(float[] samples, int sampleRate)> _tcs;
        private bool _speechSeen;
        private int _silentSamplesAfterSpeech;
        private double _speechThreshold = 0.014;

        public bool IsRunning => _cap != null;

        public void Start()
        {
            if (_cap != null) return;
            try
            {
                _cap = new WasapiLoopbackCapture();
                _sampleRate = _cap.WaveFormat.SampleRate;
                _ring = new float[_sampleRate]; // 1000ms 环形预录缓冲，防 FlushDelay 吞字首
                _cap.DataAvailable += OnData;
                _cap.StartRecording();
            }
            catch (Exception ex)
            {
                AppLog.Write($"[AudioCapture] 启动失败: {ex.Message}");
                Stop();
            }
        }

        private void OnData(object sender, WaveInEventArgs e)
        {
            if (e.BytesRecorded <= 0 || _cap == null) return;
            var wf = _cap.WaveFormat;
            int ch = wf.Channels;
            int bytesPerSample = wf.BitsPerSample / 8;
            int frameBytes = ch * bytesPerSample;
            if (frameBytes <= 0) return;

            int frameCount = e.BytesRecorded / frameBytes;
            bool isFloat = wf.Encoding == WaveFormatEncoding.IeeeFloat;
            var monoChunk = new float[frameCount];
            double sqSum = 0;

            for (int f = 0; f < frameCount; f++)
            {
                int baseOff = f * frameBytes;
                float sum = 0;
                for (int c = 0; c < ch; c++)
                {
                    int off = baseOff + c * bytesPerSample;
                    sum += isFloat ? BitConverter.ToSingle(e.Buffer, off) : BitConverter.ToInt16(e.Buffer, off) / 32768f;
                }
                float m = sum / ch;
                monoChunk[f] = m;
                sqSum += m * m;
            }
            double rms = Math.Sqrt(sqSum / Math.Max(1, frameCount));

            TaskCompletionSource<(float[], int)> finishTcs = null;
            float[] finishSamples = null;

            lock (_lock)
            {
                foreach (float s in monoChunk)
                {
                    _ring[_ringWrite] = s;
                    _ringWrite = (_ringWrite + 1) % _ring.Length;
                    if (_ringCount < _ring.Length) _ringCount++;
                }

                if (_capturingUtterance && _utterance != null)
                {
                    _utterance.AddRange(monoChunk);
                    if (rms > _speechThreshold) { _speechSeen = true; _silentSamplesAfterSpeech = 0; }
                    else if (_speechSeen) _silentSamplesAfterSpeech += frameCount;

                    bool trailingSilence = _speechSeen && _silentSamplesAfterSpeech >= (int)(_sampleRate * 0.50);
                    bool maxReached = _utterance.Count >= _sampleRate * 5;
                    if (trailingSilence || maxReached)
                    {
                        finishTcs = _tcs;
                        finishSamples = _speechSeen ? TrimPreRollSilence(_utterance, _sampleRate, _speechThreshold) : Array.Empty<float>();
                        _capturingUtterance = false;
                        _utterance = null;
                        _tcs = null;
                    }
                }
            }
            finishTcs?.TrySetResult((finishSamples, _sampleRate));
        }

        private static float[] TrimPreRollSilence(List<float> samples, int sr, double thr)
        {
            int win = Math.Max(128, sr / 50); // 20ms
            int firstActive = 0;
            for (int i = 0; i + win <= samples.Count; i += win)
            {
                double sq = 0;
                for (int j = 0; j < win; j++) sq += samples[i + j] * samples[i + j];
                if (Math.Sqrt(sq / win) > thr * 0.85) { firstActive = i; break; }
            }
            int keepFrom = Math.Max(0, firstActive - (int)(sr * 0.12));
            return samples.GetRange(keepFrom, samples.Count - keepFrom).ToArray();
        }

        private static double EstimateFloorThreshold(List<float> preRoll, int sr)
        {
            int win = Math.Max(128, sr / 50);
            var rmsList = new List<double>();
            for (int i = 0; i + win <= preRoll.Count; i += win)
            {
                double sq = 0;
                for (int j = 0; j < win; j++) sq += preRoll[i + j] * preRoll[i + j];
                rmsList.Add(Math.Sqrt(sq / win));
            }
            if (rmsList.Count == 0) return 0.014;
            rmsList.Sort();
            double floor = rmsList[Math.Min(rmsList.Count - 1, rmsList.Count / 4)];
            return Math.Clamp(Math.Max(0.012, floor * 1.8), 0.012, 0.12);
        }

        public Task<(float[] samples, int sampleRate)> CaptureTriggeredUtteranceAsync(CancellationToken ct)
        {
            if (_cap == null) Start();
            if (_cap == null) return Task.FromResult((Array.Empty<float>(), _sampleRate));

            lock (_lock)
            {
                if (_capturingUtterance && _tcs != null)
                {
                    var prev = _utterance != null ? TrimPreRollSilence(_utterance, _sampleRate, _speechThreshold) : Array.Empty<float>();
                    _tcs.TrySetResult((_speechSeen ? prev : Array.Empty<float>(), _sampleRate));
                }

                var pre = new List<float>(_sampleRate * 3);
                int start = (_ringWrite - _ringCount + _ring.Length) % _ring.Length;
                for (int i = 0; i < _ringCount; i++)
                    pre.Add(_ring[(start + i) % _ring.Length]);

                _speechThreshold = EstimateFloorThreshold(pre, _sampleRate);
                _utterance = pre;
                _speechSeen = false;
                _silentSamplesAfterSpeech = 0;
                _capturingUtterance = true;
                _tcs = new TaskCompletionSource<(float[], int)>(TaskCreationOptions.RunContinuationsAsynchronously);
                ct.Register(() =>
                {
                    lock (_lock)
                    {
                        if (_tcs != null && !_tcs.Task.IsCompleted)
                        {
                            var arr = (_speechSeen && _utterance != null)
                                ? TrimPreRollSilence(_utterance, _sampleRate, _speechThreshold)
                                : Array.Empty<float>();
                            _capturingUtterance = false;
                            _tcs.TrySetResult((arr, _sampleRate));
                            _utterance = null;
                            _tcs = null;
                        }
                    }
                });
                return _tcs.Task;
            }
        }

        public void Stop()
        {
            try { _cap?.StopRecording(); } catch { }
            try { _cap?.Dispose(); } catch { }
            _cap = null;
        }

        public void Dispose() => Stop();
    }
}