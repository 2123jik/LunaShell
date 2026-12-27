using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Wave;

namespace LunaShell
{
    public sealed class GameAudioCapture : IDisposable
    {
        private static readonly Guid IeeeFloatSubFormat = new Guid("00000003-0000-0010-8000-00aa00389b71");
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
        private double _speechThreshold = 0.006;
        private double _capturePeakRms;
        private int _captureCallbacks;
        private string _formatDesc = "未启动";

        public bool IsRunning => _cap != null;
        public event Action<float[], int> OnMonoChunk;
        public string LastDiagnostic => $"格式={_formatDesc}, 峰值RMS={_capturePeakRms:F4}, 门限={_speechThreshold:F4}, 回调={_captureCallbacks}次";

        private static bool IsIeeeFloat(WaveFormat wf)
        {
            if (wf.Encoding == WaveFormatEncoding.IeeeFloat) return true;
            if (wf is WaveFormatExtensible wfe) return wfe.SubFormat == IeeeFloatSubFormat;
            return wf.BitsPerSample == 32;
        }

        public void Start()
        {
            if (_cap != null) return;
            try
            {
                _cap = new WasapiLoopbackCapture();
                var wf = _cap.WaveFormat;
                _sampleRate = wf.SampleRate;
                _formatDesc = $"{wf.SampleRate}Hz/{wf.Channels}ch/{wf.BitsPerSample}bit/{(IsIeeeFloat(wf) ? "Float" : "PCM")}";
                _ring = new float[_sampleRate]; // 1000ms 预录环形缓冲
                _ringWrite = 0;
                _ringCount = 0;
                _cap.DataAvailable += OnData;
                _cap.StartRecording();
                AppLog.Write($"[AudioCapture] 已启动 WASAPI 回环: {_formatDesc}");
            }
            catch (Exception ex)
            {
                AppLog.Write($"[AudioCapture] 启动失败: {ex.Message}");
                Stop();
            }
        }

        private void OnData(object sender, WaveInEventArgs e)
        {
            var cap = _cap;
            if (e.BytesRecorded <= 0 || cap == null) return;
            WaveFormat wf;
            try { wf = cap.WaveFormat; }
            catch { return; }
            if (wf == null) return;
            int ch = wf.Channels;
            int bps = wf.BitsPerSample / 8;
            int frameBytes = ch * bps;
            if (frameBytes <= 0) return;

            int frameCount = e.BytesRecorded / frameBytes;
            bool isFloat = IsIeeeFloat(wf);
            var monoChunk = new float[frameCount];
            double sqSum = 0;

            for (int f = 0; f < frameCount; f++)
            {
                int baseOff = f * frameBytes;
                float sum = 0;
                for (int c = 0; c < ch; c++)
                {
                    int off = baseOff + c * bps;
                    if (isFloat && bps == 4) sum += BitConverter.ToSingle(e.Buffer, off);
                    else if (bps == 4) sum += BitConverter.ToInt32(e.Buffer, off) / 2147483648f;
                    else if (bps == 2) sum += BitConverter.ToInt16(e.Buffer, off) / 32768f;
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
                    _captureCallbacks++;
                    if (rms > _capturePeakRms) _capturePeakRms = rms;
                    _utterance.AddRange(monoChunk);

                    if (rms > _speechThreshold) { _speechSeen = true; _silentSamplesAfterSpeech = 0; }
                    else if (_speechSeen) _silentSamplesAfterSpeech += frameCount;

                    bool trailingSilence = _speechSeen && _silentSamplesAfterSpeech >= (int)(_sampleRate * 1.0);
                    bool maxReached = _utterance.Count >= _sampleRate * 12;
                    if (trailingSilence || maxReached)
                    {
                        bool hasSignal = _speechSeen || _capturePeakRms >= 0.0018;
                        finishTcs = _tcs;
                        finishSamples = hasSignal ? TrimPreRollSilence(_utterance, _sampleRate, _speechThreshold) : Array.Empty<float>();
                        _capturingUtterance = false;
                        _utterance = null;
                        _tcs = null;
                    }
                }
            }
            finishTcs?.TrySetResult((finishSamples, _sampleRate));
            OnMonoChunk?.Invoke(monoChunk, _sampleRate);
        }

        private static float[] TrimPreRollSilence(List<float> samples, int sr, double thr)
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

        private static (double threshold, double peak) AnalyzePreRoll(List<float> preRoll, int sr)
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

        public Task<(float[] samples, int sampleRate)> CaptureTriggeredUtteranceAsync(CancellationToken ct)
        {
            if (_cap == null) Start();
            if (_cap == null) return Task.FromResult((Array.Empty<float>(), _sampleRate));

            lock (_lock)
            {
                if (_capturingUtterance && _tcs != null)
                {
                    var prev = _utterance != null ? TrimPreRollSilence(_utterance, _sampleRate, _speechThreshold) : Array.Empty<float>();
                    _tcs.TrySetResult(((_speechSeen || _capturePeakRms >= 0.0018) ? prev : Array.Empty<float>(), _sampleRate));
                }

                var pre = new List<float>(_sampleRate * 3);
                int start = (_ringWrite - _ringCount + _ring.Length) % _ring.Length;
                for (int i = 0; i < _ringCount; i++)
                    pre.Add(_ring[(start + i) % _ring.Length]);

                (_speechThreshold, _capturePeakRms) = AnalyzePreRoll(pre, _sampleRate);
                _captureCallbacks = 0;
                _utterance = pre;
                _speechSeen = _capturePeakRms > _speechThreshold;
                _silentSamplesAfterSpeech = 0;
                _capturingUtterance = true;
                _tcs = new TaskCompletionSource<(float[], int)>(TaskCreationOptions.RunContinuationsAsynchronously);
                ct.Register(() =>
                {
                    lock (_lock)
                    {
                        if (_tcs != null && !_tcs.Task.IsCompleted)
                        {
                            var arr = ((_speechSeen || _capturePeakRms >= 0.0018) && _utterance != null)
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
            WasapiLoopbackCapture cap;
            lock (_lock)
            {
                cap = _cap;
                _cap = null;
            }
            try { cap?.StopRecording(); } catch { }
            try { cap?.Dispose(); } catch { }
        }

        public void Dispose() => Stop();
    }
}