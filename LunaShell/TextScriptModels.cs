using System;
using System.Text.RegularExpressions;
using Jint;

namespace LunaShell
{
    public class TextScriptInput
    {
        public string raw { get; set; } = "";
        public string hookName { get; set; } = "";
        public string hookCode { get; set; } = "";
        public string exe { get; set; } = "";
        public string gameTitle { get; set; } = "";
        public string prevRaw { get; set; } = "";
        public string prevText { get; set; } = "";
        public string prevSpeaker { get; set; } = "";
        public string speakerHint { get; set; } = "";
        public bool autoExtractSpeaker { get; set; } = true;
    }

    public class TextProcessResult
    {
        public bool drop { get; set; }
        public string speaker { get; set; } = "";
        public string text { get; set; } = "";
    }

    internal class ScriptRuntime
    {
        public Engine Engine;
        public string PrevRaw = "";
        public string PrevText = "";
        public string PrevSpeaker = "";
        public string PendingSpeaker = "";
        public DateTime LastErrorLog = DateTime.MinValue;
    }

    public static class TextScriptDefaults
    {
        public const string DefaultScriptContent = @"// LunaShell 每游戏裸文本编辑管道（保存即热重载，入库前执行）
// ctx = { raw, hookName, hookCode, exe, gameTitle, prevRaw, prevText, prevSpeaker, speakerHint, state }
// 返回：{ drop: false, speaker: '', text: '...' } 或 { drop: true } 丢弃本条
function process(ctx) {
  if (!ctx || typeof ctx.raw !== 'string') return { drop: true };
  let s = ctx.raw.replace(/\r\n/g, '\n').replace(/\r/g, '\n').trim();
  if (!s) return { drop: true };

  // 若游戏/Hook 在上一句完整引号后直接追加下一句，剥离已显示过的上一句前缀
  if (ctx.prevRaw) {
    let prev = ctx.prevRaw.replace(/\r\n/g, '\n').replace(/\r/g, '\n').trim();
    if (prev.length >= 2 && /[」』]$/.test(prev) && s.startsWith(prev) && s.length > prev.length) {
      let rest = s.slice(prev.length).trim();
      if (rest) s = rest;
    }
  }

  const fmt = t => t.replace(/([」』])\s*([「『])/g, '$1\n$2');

  if (ctx.autoExtractSpeaker !== false) {
    // 0. 独立括号人名行（如【真帆】），暂存并等待下一句正文
    let solo = s.match(/^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]$/);
    if (solo && !/[。！？!?]/.test(solo[1])) {
      ctx.state.pendingSpeaker = solo[1].trim();
      return { drop: true };
    }

    // 1. 拆分【说话人】/ [说话人] / 〔说话人〕/ ＜说话人＞ 与台词
    let m = s.match(/^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]\s*([\s\S]+)$/);
    if (m) {
      ctx.state.pendingSpeaker = '';
      return { speaker: m[1].trim(), text: fmt(m[2].trim()) };
    }

    // 2. 拆分 “说话人「台词」” / “说话人\n「台词」” / “说话人：「台词」”
    m = s.match(/^([^\n「『【\[〔＜<（(。！？…、,.!?]{1,22}?)[：:\s\u3000]*([「『][\s\S]+)$/);
    if (m) {
      ctx.state.pendingSpeaker = '';
      return { speaker: m[1].trim(), text: fmt(m[2].trim()) };
    }

    // 3. 拆分 “说话人：台词”
    m = s.match(/^([^\s\n「『【\[〔＜<：:。！？…、,.!?]{1,18})[：:]\s*([^\n][\s\S]*)$/);
    if (m && !/^https?$/i.test(m[1]) && !/^\d+$/.test(m[1])) {
      ctx.state.pendingSpeaker = '';
      return { speaker: m[1].trim(), text: fmt(m[2].trim()) };
    }
  }

  // 4. 若来自专用人名线程或上一条独立人名行，自动附着说话人
  let sp = (ctx.speakerHint || ctx.state.pendingSpeaker || '').trim();
  ctx.state.pendingSpeaker = '';
  return { speaker: sp, text: fmt(s) };
}
";

        public static string CleanSpeakerName(string raw)
        {
            string s = (raw ?? "").Replace("\r", "").Replace("\n", " ").Trim();
            if (string.IsNullOrEmpty(s)) return "";
            var m = Regex.Match(s, @"^[【\[〔＜<]\s*(.+?)\s*[】\]〕＞>]$");
            if (m.Success) s = m.Groups[1].Value.Trim();
            return s.Trim('：', ':', '　', ' ');
        }

        internal static bool TryExtractSpeakerFallback(string text, ScriptRuntime rt, out string speaker, out string cleanText, out bool drop)
        {
            speaker = "";
            cleanText = text;
            drop = false;
            string s = (text ?? "").Replace("\r\n", "\n").Replace("\r", "\n").Trim();
            if (string.IsNullOrEmpty(s)) { drop = true; return true; }

            var mSolo = Regex.Match(s, @"^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]$");
            if (mSolo.Success && !Regex.IsMatch(mSolo.Groups[1].Value, @"[。！？!?]"))
            {
                rt.PendingSpeaker = mSolo.Groups[1].Value.Trim();
                drop = true;
                return true;
            }

            var mBracket = Regex.Match(s, @"^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]\s*([\s\S]+)$");
            if (mBracket.Success)
            {
                speaker = mBracket.Groups[1].Value.Trim();
                cleanText = mBracket.Groups[2].Value.Trim();
                rt.PendingSpeaker = "";
                return true;
            }

            var mQuote = Regex.Match(s, @"^([^\n「『【\[〔＜<（(。！？…、,.!?]{1,22}?)[：:\s\u3000]*([「『][\s\S]+)$");
            if (mQuote.Success)
            {
                speaker = mQuote.Groups[1].Value.Trim();
                cleanText = mQuote.Groups[2].Value.Trim();
                rt.PendingSpeaker = "";
                return true;
            }

            var mColon = Regex.Match(s, @"^([^\s\n「『【\[〔＜<：:。！？…、,.!?]{1,18})[：:]\s*([^\n][\s\S]*)$");
            if (mColon.Success && !mColon.Groups[1].Value.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !Regex.IsMatch(mColon.Groups[1].Value, @"^\d+$"))
            {
                speaker = mColon.Groups[1].Value.Trim();
                cleanText = mColon.Groups[2].Value.Trim();
                rt.PendingSpeaker = "";
                return true;
            }

            if (!string.IsNullOrEmpty(rt.PendingSpeaker))
            {
                speaker = rt.PendingSpeaker;
                cleanText = s;
                rt.PendingSpeaker = "";
                return true;
            }
            return false;
        }
    }
}