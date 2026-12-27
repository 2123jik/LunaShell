using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace LunaShell
{
    public sealed record AudioDeviceItem(string Id, string Name) { public override string ToString() => Name; }

    public sealed class RealtimeCablePassthrough : IDisposable
    {
        private sealed class Block
        {
            public float[] L, R, Mono;
            public double Ratio, Rms;
            public bool IsBeep;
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
        private readonly List<float> _accL = new List<float>();
        private readonly List<float> _accR = new List<float>();
        private int _blockSize = 480;
        private int _sr = 48000;
        private const int LookaheadBlocks = 6; // 60ms 前瞻，连第 1ms 哔声都能提前拦截
        private bool _inBeep;
        private float[] _lastNasalTail = Array.Empty<float>();
        private DateTime _armedUntil = DateTime.MinValue;
        private byte[] _writeBytes = Array.Empty<byte>();

        public bool IsRunning { get { lock (_lock) return _cap != null; } }
        public int ReplacedCount { get; private set; }
        public bool AlwaysGuard { get; set; }
        public event Action<string> OnStatus;

        public static (List<AudioDeviceItem> inputs, List<AudioDeviceItem> outputs) ListDevices()
        {
            var ins = new List<AudioDeviceItem>();
            var outs = new List<AudioDeviceItem>();
            using var en = new MMDeviceEnumerator();
            foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
                using (d) ins.Add(new AudioDeviceItem(d.ID, d.FriendlyName));
            foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                using (d) outs.Add(new AudioDeviceItem(d.ID, d.FriendlyName));
            return (ins, outs);
        }

        public void Arm(TimeSpan duration) { lock (_lock) _armedUntil = DateTime.UtcNow + duration; }

        public bool Start(string captureId, string renderId, out string message)
        {
            Stop();
            try
            {
                using var en = new MMDeviceEnumerator();
                MMDevice capDev = null;
                if (!string.IsNullOrEmpty(captureId))
                {
                    try
                    {
                        var d = en.GetDevice(captureId);
                        if (d.State == DeviceState.Active) capDev = d;
                        else d.Dispose();
                    }
                    catch { }
                }
                if (capDev == null)
                {
                    foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
                    {
                        if (capDev == null && d.FriendlyName.IndexOf("CABLE Output", StringComparison.OrdinalIgnoreCase) >= 0)
                            capDev = d;
                        else
                            d.Dispose();
                    }
                }
                if (capDev == null) { message = "未找到 CABLE Output 输入设备，请确认 VB-Cable 已安装并启用"; return false; }
                _capDev = capDev;

                MMDevice renDev = null;
                if (!string.IsNullOrEmpty(renderId))
                {
                    try
                    {
                        var d = en.GetDevice(renderId);
                        if (d.State == DeviceState.Active && d.FriendlyName.IndexOf("CABLE", StringComparison.OrdinalIgnoreCase) < 0)
                            renDev = d;
                        else
                            d.Dispose();
                    }
                    catch { }
                }
                if (renDev == null)
                {
                    try
                    {
                        var def = en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                        if (def.State == DeviceState.Active && def.FriendlyName.IndexOf("CABLE", StringComparison.OrdinalIgnoreCase) < 0)
                            renDev = def;
                        else
                            def.Dispose();
                    }
                    catch { }
                }
                if (renDev == null)
                {
                    foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                    {
                        if (renDev == null && d.FriendlyName.IndexOf("CABLE", StringComparison.OrdinalIgnoreCase) < 0)
                            renDev = d;
                        else
                            d.Dispose();
                    }
                }
                if (renDev == null) { Stop(); message = "未找到可用的真实扬声器/耳机输出设备"; return false; }
                _renDev = renDev;

                _cap = new WasapiCapture(capDev, false, 20);
                var wf = _cap.WaveFormat;
                _sr = wf.SampleRate;
                _convBuf = new BufferedWaveProvider(wf) { DiscardOnBufferOverflow = true, ReadFully = false };
                _convSample = _convBuf.ToSampleProvider();
                _blockSize = Math.Max(128, _sr / 100); // 10ms 帧块
                _dsp = new CableDspEngine(_sr);
                _lookahead.Clear(); _accL.Clear(); _accR.Clear(); _inBeep = false; ReplacedCount = 0;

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
            var convBuf = _convBuf;
            var convSample = _convSample;
            if (e.BytesRecorded <= 0 || cap == null || convBuf == null || convSample == null) return;
            WaveFormat wf;
            try { wf = cap.WaveFormat; }
            catch { return; }
            if (wf == null || wf.BlockAlign <= 0) return;

            int ch = wf.Channels;
            int estSamples = (e.BytesRecorded / wf.BlockAlign) * ch;
            if (estSamples <= 0) return;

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
                    _accL.Add(l); _accR.Add(r);
                }

                while (_accL.Count >= _blockSize)
                {
                    var blk = new Block { L = new float[_blockSize], R = new float[_blockSize], Mono = new float[_blockSize] };
                    for (int i = 0; i < _blockSize; i++)
                    {
                        blk.L[i] = _accL[i]; blk.R[i] = _accR[i];
                        blk.Mono[i] = 0.5f * (_accL[i] + _accR[i]);
                    }
                    _accL.RemoveRange(0, _blockSize);
                    _accR.RemoveRange(0, _blockSize);

                    bool armed = AlwaysGuard || DateTime.UtcNow <= _armedUntil;
                    blk.Ratio = CableDspEngine.GoertzelRatio(blk.Mono, 1000f, _sr, out blk.Rms);
                    blk.IsBeep = armed && blk.Rms > 0.0012 && blk.Ratio >= 0.72;

                    // 回溯前瞻队列末尾一块，提前吃掉哔声刚起音的前 2~5ms 边缘，做到 0ms 漏音
                    if (blk.IsBeep && _lookahead.Count > 0)
                    {
                        var prev = _lookahead.Last();
                        if (!prev.IsBeep && prev.Ratio >= 0.30) prev.IsBeep = true;
                    }

                    _lookahead.Enqueue(blk);
                    if (_lookahead.Count > LookaheadBlocks) FlushBlock(_lookahead.Dequeue());
                }
            }
        }

        private void FlushBlock(Block blk)
        {
            float[] outL = blk.L, outR = blk.R;
            if (blk.IsBeep)
            {
                bool entering = !_inBeep;
                if (entering) { _dsp.BeginBeep(); _inBeep = true; ReplacedCount++; OnStatus?.Invoke($"[VB-Cable] 实时拦截并替换 1kHz 哔声 (累计 {ReplacedCount} 次)"); }
                var nasal = _dsp.RenderNasalBlock(_blockSize);
                outL = new float[_blockSize]; outR = new float[_blockSize];
                for (int i = 0; i < _blockSize; i++)
                {
                    float a = entering ? 0.5f * (1f - MathF.Cos(MathF.PI * i / _blockSize)) : 1f;
                    outL[i] = blk.L[i] * (1f - a) + nasal[i] * a;
                    outR[i] = blk.R[i] * (1f - a) + nasal[i] * a;
                }
                _lastNasalTail = nasal;
            }
            else
            {
                if (_inBeep && _lastNasalTail.Length == _blockSize)
                {
                    outL = new float[_blockSize]; outR = new float[_blockSize];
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
        }

        public void Stop()
        {
            WasapiCapture cap;
            WasapiOut outDev;
            MMDevice capDev, renDev;
            lock (_lock)
            {
                cap = _cap; _cap = null;
                outDev = _out; _out = null;
                capDev = _capDev; _capDev = null;
                renDev = _renDev; _renDev = null;
                _convBuf = null; _convSample = null;
                _outBuf = null;
                _lookahead.Clear();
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