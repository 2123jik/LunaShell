using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace LunaShell
{
    public sealed class RealtimeCablePassthrough : IDisposable
    {
        private sealed class Block
        {
            public readonly float[] L, R, Mono;
            public double Ratio, Rms;
            public bool IsBeep;
            public Block(int size) { L = new float[size]; R = new float[size]; Mono = new float[size]; }
        }

        private readonly object _lock = new object();
        private MMDevice _capDev;
        private MMDevice _renDev;
        private WasapiCapture _cap;
        private WasapiOut _out;
        private BufferedWaveProvider _convBuf;
        private ISampleProvider _convSample;
        private float[] _readFloatBuf = Array.Empty<float>();
        private BufferedWaveProvider _outBuf;
        private CableDspEngine _dsp;
        private readonly Queue<Block> _lookahead = new Queue<Block>();
        private readonly Stack<Block> _blockPool = new Stack<Block>();
        private readonly List<float> _accL = new List<float>();
        private readonly List<float> _accR = new List<float>();
        private int _accReadPos;
        private int _blockSize = 480;
        private int _sr = 48000;
        private const int LookaheadBlocks = 6;
        private bool _inBeep;
        private float[] _lastNasalTail = Array.Empty<float>();
        private float[] _mixL = Array.Empty<float>();
        private float[] _mixR = Array.Empty<float>();
        private DateTime _armedUntil = DateTime.MinValue;
        private byte[] _writeBytes = Array.Empty<byte>();

        public bool IsRunning { get { lock (_lock) return _cap != null; } }
        public int ReplacedCount { get; private set; }
        public bool AlwaysGuard { get; set; }
        public event Action<string> OnStatus;

        public static (List<AudioDeviceItem> inputs, List<AudioDeviceItem> outputs) ListDevices()
            => AudioDeviceCatalog.ListDevices();

        public void Arm(TimeSpan duration) { lock (_lock) _armedUntil = DateTime.UtcNow + duration; }

        public bool Start(string captureId, string renderId, out string message)
        {
            Stop();
            try
            {
                if (!AudioDeviceCatalog.ResolveDevices(captureId, renderId, out var capDev, out var renDev, out message))
                    return false;
                _capDev = capDev;
                _renDev = renDev;

                _cap = new WasapiCapture(capDev, false, 20);
                var wf = _cap.WaveFormat;
                _sr = wf.SampleRate;
                _convBuf = new BufferedWaveProvider(wf) { DiscardOnBufferOverflow = true, ReadFully = false };
                _convSample = _convBuf.ToSampleProvider();
                _blockSize = Math.Max(128, _sr / 100);
                _mixL = new float[_blockSize];
                _mixR = new float[_blockSize];
                _lastNasalTail = new float[_blockSize];
                _dsp = new CableDspEngine(_sr);
                _lookahead.Clear(); _blockPool.Clear(); _accL.Clear(); _accR.Clear();
                _accReadPos = 0; _inBeep = false; ReplacedCount = 0;

                var outFmt = WaveFormat.CreateIeeeFloatWaveFormat(_sr, 2);
                _outBuf = new BufferedWaveProvider(outFmt) { DiscardOnBufferOverflow = true, BufferDuration = TimeSpan.FromMilliseconds(500) };

                int renSr = _sr;
                try { renSr = renDev.AudioClient.MixFormat.SampleRate; } catch { }
                _out = new WasapiOut(renDev, AudioClientShareMode.Shared, false, 40);
                if (renSr != _sr) _out.Init(new WdlResamplingSampleProvider(_outBuf.ToSampleProvider(), renSr));
                else _out.Init(_outBuf);

                _cap.DataAvailable += OnCaptureData;
                _out.Play();
                _cap.StartRecording();
                message = $"直通运行中: {capDev.FriendlyName} → {renDev.FriendlyName} ({_sr}Hz, 60ms 前瞻)";
                AppLog.Write($"[VB-Cable] {message}");
                return true;
            }
            catch (Exception ex)
            {
                Stop();
                message = $"VB-Cable 直通启动失败: {ex.Message}";
                AppLog.Write($"[VB-Cable] {message}");
                return false;
            }
        }

        private void OnCaptureData(object sender, WaveInEventArgs e)
        {
            var cap = _cap;
            if (e.BytesRecorded <= 0 || cap == null) return;
            WaveFormat wf;
            try { wf = cap.WaveFormat; }
            catch { return; }
            if (wf == null || wf.BlockAlign <= 0) return;

            int ch = wf.Channels;
            int estSamples = (e.BytesRecorded / wf.BlockAlign) * ch;
            if (estSamples <= 0) return;

            string pendingStatus = null;
            lock (_lock)
            {
                if (_cap == null || _convBuf == null || _convSample == null) return;
                if (_readFloatBuf.Length < estSamples) _readFloatBuf = new float[estSamples];
                _convBuf.AddSamples(e.Buffer, 0, e.BytesRecorded);
                int read = _convSample.Read(_readFloatBuf, 0, estSamples);
                int frames = read / ch;
                for (int f = 0; f < frames; f++)
                {
                    int off0 = f * ch;
                    float l = _readFloatBuf[off0];
                    float r = ch > 1 ? _readFloatBuf[off0 + 1] : l;
                    _accL.Add(l);
                    _accR.Add(r);
                }

                while (_accL.Count - _accReadPos >= _blockSize)
                {
                    var blk = _blockPool.Count > 0 ? _blockPool.Pop() : new Block(_blockSize);
                    for (int i = 0; i < _blockSize; i++)
                    {
                        float l = _accL[_accReadPos + i];
                        float r = _accR[_accReadPos + i];
                        blk.L[i] = l; blk.R[i] = r; blk.Mono[i] = 0.5f * (l + r);
                    }
                    _accReadPos += _blockSize;

                    bool armed = AlwaysGuard || DateTime.UtcNow <= _armedUntil;
                    blk.Ratio = CableDspEngine.GoertzelRatio(blk.Mono, 1000f, _sr, out blk.Rms);
                    blk.IsBeep = armed && blk.Rms > 0.0012 && blk.Ratio >= 0.72;
                    if (blk.IsBeep && _lookahead.Count > 0)
                    {
                        var prev = _lookahead.Last();
                        if (!prev.IsBeep && prev.Ratio >= 0.30) prev.IsBeep = true;
                    }

                    _lookahead.Enqueue(blk);
                    if (_lookahead.Count > LookaheadBlocks)
                        pendingStatus = FlushBlockLocked(_lookahead.Dequeue()) ?? pendingStatus;
                }

                if (_accReadPos >= _blockSize * 8 || _accReadPos == _accL.Count)
                {
                    _accL.RemoveRange(0, _accReadPos);
                    _accR.RemoveRange(0, _accReadPos);
                    _accReadPos = 0;
                }
            }
            if (pendingStatus != null) OnStatus?.Invoke(pendingStatus);
        }

        private string FlushBlockLocked(Block blk)
        {
            string statusMsg = null;
            float[] outL = blk.L, outR = blk.R;
            if (blk.IsBeep)
            {
                bool entering = !_inBeep;
                if (entering)
                {
                    _dsp.BeginBeep();
                    _inBeep = true;
                    ReplacedCount++;
                    statusMsg = $"[VB-Cable] 实时拦截并替换 1kHz 哔声 (累计 {ReplacedCount} 次)";
                }
                var nasal = _dsp.RenderNasalBlock(_blockSize);
                outL = _mixL; outR = _mixR;
                for (int i = 0; i < _blockSize; i++)
                {
                    float a = entering ? 0.5f * (1f - MathF.Cos(MathF.PI * i / _blockSize)) : 1f;
                    outL[i] = blk.L[i] * (1f - a) + nasal[i] * a;
                    outR[i] = blk.R[i] * (1f - a) + nasal[i] * a;
                }
                Array.Copy(nasal, _lastNasalTail, _blockSize);
            }
            else
            {
                if (_inBeep && _lastNasalTail.Length == _blockSize)
                {
                    outL = _mixL; outR = _mixR;
                    for (int i = 0; i < _blockSize; i++)
                    {
                        float a = 0.5f * (1f - MathF.Cos(MathF.PI * i / _blockSize));
                        outL[i] = _lastNasalTail[i] * (1f - a) + blk.L[i] * a;
                        outR[i] = _lastNasalTail[i] * (1f - a) + blk.R[i] * a;
                    }
                    _inBeep = false;
                }
                _dsp.PushCleanHistory(blk.Mono);
            }

            int bytes = _blockSize * 2 * 4;
            if (_writeBytes.Length < bytes) _writeBytes = new byte[bytes];
            var floatSpan = MemoryMarshal.Cast<byte, float>(_writeBytes.AsSpan(0, bytes));
            for (int i = 0; i < _blockSize; i++)
            {
                floatSpan[i * 2] = outL[i];
                floatSpan[i * 2 + 1] = outR[i];
            }
            _outBuf?.AddSamples(_writeBytes, 0, bytes);
            _blockPool.Push(blk);
            return statusMsg;
        }

        public void Stop()
        {
            WasapiCapture cap; WasapiOut outDev; MMDevice capDev, renDev;
            lock (_lock)
            {
                cap = _cap; _cap = null; outDev = _out; _out = null;
                capDev = _capDev; _capDev = null; renDev = _renDev; _renDev = null;
                _convBuf = null; _convSample = null; _outBuf = null;
                _lookahead.Clear(); _blockPool.Clear();
            }
            try { cap?.StopRecording(); } catch { }
            try { cap?.Dispose(); } catch { }
            try { outDev?.Stop(); } catch { }
            try { outDev?.Dispose(); } catch { }
            try { capDev?.Dispose(); } catch { }
            try { renDev?.Dispose(); } catch { }
        }

        public void Dispose() => Stop();
    }
}