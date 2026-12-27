using System;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

namespace LunaShell
{
    public sealed class RealtimeBeepGuard : IDisposable
    {
        private readonly object _lock = new object();
        private uint _targetPid;
        private DateTime _armedUntil = DateTime.MinValue;
        private DateTime _mutedAt = DateTime.MinValue;
        private DateTime _muteHoldUntil = DateTime.MinValue;
        private bool _isMuted;
        private int _hitStreak;
        private AudioSessionControl _cachedSession;
        private DateTime _lastSessionProbeAt = DateTime.MinValue;
        private float _targetFreqHz = 1000f;

        public bool IsMuted { get { lock (_lock) return _isMuted; } }

        public void BindPid(uint pid)
        {
            lock (_lock)
            {
                if (_targetPid == pid) return;
                SetMutedLocked(false);
                ReleaseSessionLocked();
                _targetPid = pid;
                _lastSessionProbeAt = DateTime.MinValue;
                _hitStreak = 0;
            }
        }

        public void Arm(TimeSpan duration, float targetFreqHz = 1000f)
        {
            lock (_lock)
            {
                _targetFreqHz = targetFreqHz > 200f ? targetFreqHz : 1000f;
                _armedUntil = DateTime.UtcNow + duration;
                _hitStreak = 0;
            }
        }

        public void ProcessChunk(float[] mono, int sampleRate)
        {
            if (mono == null || mono.Length < 64) return;
            lock (_lock)
            {
                if (_targetPid == 0) return;

                var now = DateTime.UtcNow;
                if (now > _armedUntil)
                {
                    if (_isMuted) SetMutedLocked(false);
                    _hitStreak = 0;
                    return;
                }

                if (_isMuted)
                {
                    if (now >= _muteHoldUntil || (now - _mutedAt).TotalMilliseconds > 450)
                    {
                        SetMutedLocked(false);
                        _hitStreak = 0;
                    }
                    return;
                }

                double sumSq = 0;
                for (int i = 0; i < mono.Length; i++) sumSq += mono[i] * mono[i];
                double rms = Math.Sqrt(sumSq / mono.Length);
                double ratio = GoertzelToneRatio(mono, sampleRate, _targetFreqHz, sumSq);

                if (rms > 0.0015 && ratio >= 0.78)
                {
                    _hitStreak++;
                    if (_hitStreak >= 2)
                    {
                        _muteHoldUntil = now.AddMilliseconds(280);
                        SetMutedLocked(true);
                    }
                }
                else
                {
                    _hitStreak = 0;
                }
            }
        }

        private static double GoertzelToneRatio(float[] x, int sr, float freq, double sumSq)
        {
            if (sumSq < 1e-10) return 0;
            double w = 2.0 * Math.PI * freq / sr;
            double coeff = 2.0 * Math.Cos(w);
            double s1 = 0, s2 = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double s0 = x[i] + coeff * s1 - s2;
                s2 = s1;
                s1 = s0;
            }
            double power = s1 * s1 + s2 * s2 - coeff * s1 * s2;
            return (2.0 * power) / (x.Length * sumSq + 1e-9);
        }

        private void SetMutedLocked(bool mute)
        {
            if (_isMuted == mute) return;
            try
            {
                var session = EnsureSessionLocked();
                if (session != null)
                {
                    session.SimpleAudioVolume.Mute = mute;
                    _isMuted = mute;
                    if (mute) _mutedAt = DateTime.UtcNow;
                    AppLog.Write(mute ? "[RealtimeBeep] 检测到 1kHz 哔声，已瞬时静音游戏进程" : "[RealtimeBeep] 哔声结束，已恢复游戏音量");
                }
            }
            catch (COMException)
            {
                ReleaseSessionLocked();
                _isMuted = false;
            }
            catch { _isMuted = false; }
        }

        private AudioSessionControl EnsureSessionLocked()
        {
            if (_cachedSession != null)
            {
                try
                {
                    if ((int)_cachedSession.State != 2) return _cachedSession;
                }
                catch { }
                ReleaseSessionLocked();
            }
            if (_targetPid == 0) return null;

            var now = DateTime.UtcNow;
            if ((now - _lastSessionProbeAt).TotalMilliseconds < 500) return null;
            _lastSessionProbeAt = now;

            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = device.AudioSessionManager.Sessions;
            AudioSessionControl found = null;
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if (found == null && s.GetProcessID == _targetPid)
                    found = s;
                else
                    s.Dispose();
            }
            _cachedSession = found;
            return found;
        }

        private void ReleaseSessionLocked()
        {
            try { _cachedSession?.Dispose(); } catch { }
            _cachedSession = null;
        }

        public void Dispose()
        {
            lock (_lock)
            {
                SetMutedLocked(false);
                ReleaseSessionLocked();
                _targetPid = 0;
            }
        }
    }
}