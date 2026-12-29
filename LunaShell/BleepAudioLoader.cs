using System;
using System.Collections.Generic;
using NAudio.Vorbis;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace LunaShell
{
    internal static class BleepAudioLoader
    {
        public static (float[] mono, int sampleRate) LoadMonoSamples(string audioPath)
        {
            WaveStream stream = audioPath.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase)
                ? new VorbisWaveReader(audioPath)
                : new AudioFileReader(audioPath);
            using (stream)
            {
                ISampleProvider sp = (ISampleProvider)stream;
                int sr = sp.WaveFormat.SampleRate;
                int ch = sp.WaveFormat.Channels;
                if (ch == 2)
                    sp = new StereoToMonoSampleProvider(sp) { LeftVolume = 0.5f, RightVolume = 0.5f };

                var list = new List<float>(sr * 4);
                int readCh = ch == 2 ? 1 : ch;
                float[] buf = new float[sr * readCh];
                int read;
                while ((read = sp.Read(buf, 0, buf.Length)) > 0)
                {
                    if (readCh == 1)
                    {
                        for (int i = 0; i < read; i++) list.Add(buf[i]);
                    }
                    else
                    {
                        for (int i = 0; i < read; i += readCh)
                        {
                            float sum = 0;
                            for (int c = 0; c < readCh; c++) sum += buf[i + c];
                            list.Add(sum / readCh);
                        }
                    }
                }
                return (list.ToArray(), sr);
            }
        }
    }
}