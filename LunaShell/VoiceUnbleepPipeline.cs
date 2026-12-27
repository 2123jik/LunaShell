using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace LunaShell
{
    public static class VoiceUnbleepPipeline
    {
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };

        public static string OutputDir => Path.Combine(AppContext.BaseDirectory, "data", "repaired_voice");

        public static async Task<VoiceRepairResult> ProcessAsync(float[] mono, int sampleRate, string restoredText, string gameTitle)
        {
            var res = new VoiceRepairResult { RestoredText = restoredText };
            if (mono == null || mono.Length < sampleRate / 10)
            {
                res.Message = "未检测到有效语音采样";
                return res;
            }

            var spans = BleepDetector.Detect(mono, sampleRate);
            res.Spans = spans;
            if (spans.Count == 0)
            {
                res.Method = "NoBleepDetected";
                res.Message = "未检测到哔声或句中消音区间";
                return res;
            }

            Directory.CreateDirectory(OutputDir);
            string safeName = string.Concat((gameTitle ?? "voice").Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
            if (string.IsNullOrWhiteSpace(safeName)) safeName = "voice";
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string origPath = Path.Combine(OutputDir, $"{safeName}_{stamp}_orig.wav");
            string outPath = Path.Combine(OutputDir, $"{safeName}_{stamp}_fixed.wav");
            AudioSplicer.WriteWav16(origPath, mono, sampleRate);
            res.OriginalWavPath = origPath;

            // 1. 先尝试纯 DSP 陷波，判断是否属于叠加型“哔”声
            if (AudioSplicer.TryNotchFilter(mono, sampleRate, spans, out var notched))
            {
                AudioSplicer.WriteWav16(outPath, notched, sampleRate);
                res.Success = true;
                res.Method = "DSP-Notch";
                res.OutputWavPath = outPath;
                res.Message = $"叠加型哔声已用陷波滤除 ({spans.Count} 处)";
                return res;
            }

            // 2. 替换/静音型：外扩 Mask 并请求本地 AI Infilling 服务
            int pad = Math.Clamp(SharedWebViewEnv.Config.VoiceMaskPaddingMs, 0, 80);
            double totalMs = mono.Length * 1000.0 / sampleRate;
            var paddedSpans = spans.Select(s => new
            {
                start_ms = Math.Max(0, s.StartMs - pad),
                end_ms = Math.Min(totalMs, s.EndMs + pad)
            }).ToList();

            string endpoint = (SharedWebViewEnv.Config.VoiceInpaintEndpoint ?? "").Trim();
            if (!string.IsNullOrEmpty(endpoint))
            {
                try
                {
                    string tmpIn = Path.GetTempFileName() + ".wav";
                    try
                    {
                        AudioSplicer.WriteWav16(tmpIn, mono, sampleRate);
                        string b64 = Convert.ToBase64String(File.ReadAllBytes(tmpIn));
                        var payload = JsonSerializer.Serialize(new { wav_base64 = b64, text = restoredText, spans = paddedSpans });
                        using var req = new HttpRequestMessage(HttpMethod.Post, endpoint)
                        {
                            Content = new StringContent(payload, Encoding.UTF8, "application/json")
                        };
                        using var resp = await _http.SendAsync(req);
                        if (resp.IsSuccessStatusCode)
                        {
                            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
                            if (doc.RootElement.TryGetProperty("wav_base64", out var pWav))
                            {
                                string retTmp = Path.GetTempFileName() + ".wav";
                                try
                                {
                                    File.WriteAllBytes(retTmp, Convert.FromBase64String(pWav.GetString() ?? ""));
                                    var (retMono, retSr) = BleepDetector.LoadMonoSamples(retTmp);
                                    float[] aligned = AudioSplicer.ResampleMono(retMono, retSr, sampleRate);
                                    float[] finalOut = (float[])mono.Clone();
                                    foreach (var ps in paddedSpans)
                                    {
                                        int s0 = Math.Clamp((int)(ps.start_ms / 1000.0 * sampleRate), 0, aligned.Length);
                                        int e0 = Math.Clamp((int)(ps.end_ms / 1000.0 * sampleRate), s0, aligned.Length);
                                        if (e0 > s0)
                                            AudioSplicer.SpliceSegmentWithCrossfade(finalOut, aligned[s0..e0], sampleRate, ps.start_ms, ps.end_ms);
                                    }
                                    AudioSplicer.WriteWav16(outPath, finalOut, sampleRate);
                                    res.Success = true;
                                    res.Method = "AI-Inpaint";
                                    res.OutputWavPath = outPath;
                                    res.Message = $"AI 局部重绘完成 ({paddedSpans.Count} 处)";
                                    return res;
                                }
                                finally { try { File.Delete(retTmp); } catch { } }
                            }
                        }
                    }
                    finally { try { File.Delete(tmpIn); } catch { } }
                }
                catch (Exception ex)
                {
                    AppLog.Write($"[VoiceRepair] AI 推理服务不可用 ({ex.Message})，回退到静音消哔");
                }
            }

            // 3. 本地 AI 服务未启动时，至少保存已压低刺耳哔声的缓冲便于排查
            AudioSplicer.WriteWav16(outPath, notched, sampleRate);
            res.Success = true;
            res.Method = "DSP-Fallback";
            res.OutputWavPath = outPath;
            res.Message = $"已定位 {spans.Count} 处消音并生成降哔音频（启动本地 AI 服务可补全音节）";
            return res;
        }
    }
}