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
        private BufferedWaveProvider _convBuf;
        private ISampleProvider _convSample;
        private float[] _readFloatBuf = Array.Empty<float>();
        private readonly object _lock = new object();
        private AudioCaptureRing _ring;
        private int _sampleRate = 48000;
        private bool _capturingUtterance;
        private List<float> _utterance;
        private TaskCompletionSource<(float[] samples, int sampleRate)> _tcs;
        private CancellationTokenRegistration _tcsReg;
        private bool _speechSeen;
        private int _silentSamplesAfterSpeech;
        private double _speechThreshold = 0.006;
        private double _capturePeakRms;
        private int _captureCallbacks;
        private string _formatDesc = "未启动";

        public bool IsRunning => _cap != null;
        public event Action<float[], int> OnMonoChunk;
        public string LastDiagnostic => $"格式={_formatDesc}, 峰值RMS={_capturePeakRms:F4}, 门限={_speechThreshold:F4}, 回调={_captureCallbacks}次";

        public void Start()
        {
            if (_cap != null) return;
            try
            {
                _cap = new WasapiLoopbackCapture();
                var wf = _cap.WaveFormat;
                _sampleRate = wf.SampleRate;
                _formatDesc = $"{wf.SampleRate}Hz/{wf.Channels}ch/{wf.BitsPerSample}bit";
                _convBuf = new BufferedWaveProvider(wf) { DiscardOnBufferOverflow = true, ReadFully = false };
                _convSample = _convBuf.ToSampleProvider();
                _ring = new AudioCaptureRing(_sampleRate);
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
            if (e.BytesRecorded <= 0) return;

            float[] monoChunk;
            int sr;
            TaskCompletionSource<(float[], int)> finishTcs = null;
            CancellationTokenRegistration finishReg = default;
            float[] finishSamples = null;

            lock (_lock)
            {
                var cap = _cap;
                if (cap == null || _convBuf == null || _convSample == null) return;

                WaveFormat wf;
                try { wf = cap.WaveFormat; }
                catch { return; }
                if (wf == null || wf.BlockAlign <= 0) return;

                int ch = wf.Channels;
                int estSamples = (e.BytesRecorded / wf.BlockAlign) * ch;
                if (estSamples <= 0) return;
                if (_readFloatBuf.Length < estSamples) _readFloatBuf = new float[estSamples];

                _convBuf.AddSamples(e.Buffer, 0, e.BytesRecorded);
                int read = _convSample.Read(_readFloatBuf, 0, estSamples);
                int frameCount = read / ch;
                if (frameCount <= 0) return;

                monoChunk = new float[frameCount];
                double sqSum = 0;
                for (int f = 0; f < frameCount; f++)
                {
                    float sum = 0;
                    int baseOff = f * ch;
                    for (int c = 0; c < ch; c++) sum += _readFloatBuf[baseOff + c];
                    float m = sum / ch;
                    monoChunk[f] = m;
                    sqSum += m * m;
                }
                double rms = Math.Sqrt(sqSum / frameCount);
                sr = _sampleRate;
                _ring.Write(monoChunk);

                if (_capturingUtterance && _utterance != null)
                {
                    _captureCallbacks++;
                    if (rms > _capturePeakRms) _capturePeakRms = rms;
                    _utterance.AddRange(monoChunk);

                    if (rms > _speechThreshold) { _speechSeen = true; _silentSamplesAfterSpeech = 0; }
                    else if (_speechSeen) _silentSamplesAfterSpeech += frameCount;

                    bool trailingSilence = _speechSeen && _silentSamplesAfterSpeech >= _sampleRate;
                    bool maxReached = _utterance.Count >= _sampleRate * 12;
                    if (trailingSilence || maxReached)
                    {
                        bool hasSignal = _speechSeen || _capturePeakRms >= 0.0018;
                        finishTcs = _tcs;
                        finishReg = _tcsReg;
                        finishSamples = hasSignal ? AudioCaptureAnalyzer.TrimPreRollSilence(_utterance, _sampleRate, _speechThreshold) : Array.Empty<float>();
                        _capturingUtterance = false;
                        _utterance = null;
                        _tcs = null;
                        _tcsReg = default;
                    }
                }
            }

            try { finishReg.Dispose(); } catch { }
            finishTcs?.TrySetResult((finishSamples, sr));
            OnMonoChunk?.Invoke(monoChunk, sr);
        }

        public Task<(float[] samples, int sampleRate)> CaptureTriggeredUtteranceAsync(CancellationToken ct)
        {
            if (ct.IsCancellationRequested) return Task.FromResult((Array.Empty<float>(), _sampleRate));
            if (_cap == null) Start();
            if (_cap == null) return Task.FromResult((Array.Empty<float>(), _sampleRate));

            TaskCompletionSource<(float[], int)> prevTcs = null;
            CancellationTokenRegistration prevReg = default;
            float[] prevSamples = null;
            int sr;
            TaskCompletionSource<(float[], int)> tcs;

            lock (_lock)
            {
                if (_cap == null) return Task.FromResult((Array.Empty<float>(), _sampleRate));
                sr = _sampleRate;

                if (_capturingUtterance && _tcs != null)
                {
                    var prev = _utterance != null ? AudioCaptureAnalyzer.TrimPreRollSilence(_utterance, _sampleRate, _speechThreshold) : Array.Empty<float>();
                    prevTcs = _tcs;
                    prevReg = _tcsReg;
                    prevSamples = (_speechSeen || _capturePeakRms >= 0.0018) ? prev : Array.Empty<float>();
                    _tcs = null;
                    _tcsReg = default;
                }

                var pre = _ring.SnapshotAsList(_sampleRate * 3);
                (_speechThreshold, _capturePeakRms) = AudioCaptureAnalyzer.AnalyzePreRoll(pre, _sampleRate);
                _captureCallbacks = 0;
                _utterance = pre;
                _speechSeen = _capturePeakRms > _speechThreshold;
                _silentSamplesAfterSpeech = 0;
                _capturingUtterance = true;
                tcs = new TaskCompletionSource<(float[], int)>(TaskCreationOptions.RunContinuationsAsynchronously);
                _tcs = tcs;
            }

            try { prevReg.Dispose(); } catch { }
            prevTcs?.TrySetResult((prevSamples, sr));

            var reg = ct.Register(() =>
            {
                float[] arr = null;
                int regSr;
                bool shouldComplete = false;
                lock (_lock)
                {
                    regSr = _sampleRate;
                    if (ReferenceEquals(_tcs, tcs) && !tcs.Task.IsCompleted)
                    {
                        arr = ((_speechSeen || _capturePeakRms >= 0.0018) && _utterance != null)
                            ? AudioCaptureAnalyzer.TrimPreRollSilence(_utterance, _sampleRate, _speechThreshold)
                            : Array.Empty<float>();
                        _capturingUtterance = false;
                        _utterance = null;
                        _tcs = null;
                        _tcsReg = default;
                        shouldComplete = true;
                    }
                }
                if (shouldComplete) tcs.TrySetResult((arr, regSr));
            });

            lock (_lock)
            {
                if (ReferenceEquals(_tcs, tcs)) _tcsReg = reg;
                else try { reg.Dispose(); } catch { }
            }
            return tcs.Task;
        }

        public void Stop()
        {
            WasapiLoopbackCapture cap;
            TaskCompletionSource<(float[], int)> pendingTcs;
            CancellationTokenRegistration pendingReg;
            int sr;
            lock (_lock)
            {
                cap = _cap; _cap = null; _convBuf = null; _convSample = null;
                pendingTcs = _tcs; pendingReg = _tcsReg; sr = _sampleRate;
                _capturingUtterance = false; _utterance = null; _tcs = null; _tcsReg = default;
            }
            try { pendingReg.Dispose(); } catch { }
            pendingTcs?.TrySetResult((Array.Empty<float>(), sr));
            try { cap?.StopRecording(); } catch { }
            try { cap?.Dispose(); } catch { }
        }

        public void Dispose() => Stop();
    }
}