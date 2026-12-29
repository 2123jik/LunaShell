using System;
using System.Linq;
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
        public string speaker { get; set; } = "";
        public string text { get; set; } = "";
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
        public Engine DefaultEngine;
        public bool HasPreProcess;
        public bool HasProcess;
        public bool HasPostProcess;
        public string PrevRaw = "";
        public string PrevText = "";
        public string PrevSpeaker = "";
        public string PendingSpeaker = "";
        public DateTime LastErrorLog = DateTime.MinValue;
    }

    public static class TextScriptDefaults
    {
        public const string DefaultScriptContent = @"// LunaShell 裸文本处理默认模板 & 规则示范文档（保存即热重载，入库前执行）
// 约定：
//   - default.js 只保留通用、稳妥的默认逻辑与示范注释，不混入特定游戏规则；
//   - 每个游戏的特殊处理（如 BGI 历史窗口回文、引擎控制符、线程噪声），
//     请在「游戏管理 -> 属性/配置 -> 专属脚本 -> 编辑」中单独创建 scripts/games/game_<id>.js！
//
// 输入 ctx 字段：
//   ctx.raw                本次 Hook 到的原始裸文本 (string)
//   ctx.hookName           Hook 函数名 (string)
//   ctx.hookCode           Hook 代码 (string)
//   ctx.exe                游戏进程文件名 (string)
//   ctx.gameTitle          游戏库标题 (string)
//   ctx.prevRaw            上一条原始裸文本 (string)
//   ctx.prevText           上一条入库最终台词 (string)
//   ctx.prevSpeaker        上一条入库说话人 (string)
//   ctx.speakerHint        来自「人名线程」的说话人提示 (string)
//   ctx.autoExtractSpeaker 是否开启智能提取说话人 (bool)
//   ctx.state              当前游戏会话持久对象 (object，可跨句缓存状态)
//
// 返回值：
//   { drop: true }                          丢弃本条（不入库、不上屏）
//   { speaker: '角色名', text: '最终台词' } 正常入库并上屏
function process(ctx) {
  if (!ctx || typeof ctx.raw !== 'string') return { drop: true };
  let s = ctx.raw.replace(/\r\n/g, '\n').replace(/\r/g, '\n').trim();
  if (!s) return { drop: true };

  // =========================================================================
  // 通用安全默认逻辑
  // =========================================================================

  // 通用 1：若 Hook 在上一句完整引号后直接追加下一句，剥离已显示过的上一句前缀
  if (ctx.prevRaw) {
    let prev = ctx.prevRaw.replace(/\r\n/g, '\n').replace(/\r/g, '\n').trim();
    if (prev.length >= 2 && /[」』]$/.test(prev) && s.startsWith(prev) && s.length > prev.length) {
      let rest = s.slice(prev.length).trim();
      if (rest) s = rest;
    }
  }

  const fmt = t => t.replace(/([」』])\s*([「『])/g, '$1\n$2');

  // =========================================================================
  // 示范规则文档（默认全部注释掉，按需复制到单个游戏的专属脚本中启用）
  // =========================================================================

  // --- 示范 1：拦截历史窗口 (Backlog) 重绘爆发/回文串（如 BGI 引擎） ---
  // const segs = s.match(/(?:[^\s「『」』]{1,18})?[「『][^「『」』]+[」』]/g) || [];
  // if (segs.length >= 3) {
  //   const recent = Array.isArray(ctx.state.recent) ? ctx.state.recent : [];
  //   const seen = new Set();
  //   let dupCount = 0, recentHits = 0;
  //   for (const seg of segs) {
  //     const key = seg.trim();
  //     if (key.length < 8) continue;
  //     if (seen.has(key)) dupCount++;
  //     seen.add(key);
  //     if (recent.includes(key)) recentHits++;
  //   }
  //   if (dupCount >= 1 || recentHits >= 2) return { drop: true };
  // }
  //
  // // 配合示范 1 在 return 前记录已读台词：
  // const recordRecent = (sp, tx) => {
  //   const list = Array.isArray(ctx.state.recent) ? ctx.state.recent : [];
  //   if (tx && tx.length >= 8) list.push(tx.trim());
  //   if (sp && tx && (sp + tx).length >= 8) list.push((sp + tx).trim());
  //   if (list.length > 80) list.splice(0, list.length - 80);
  //   ctx.state.recent = list;
  // };

  // --- 示范 2：清洗特定引擎的控制符 / 注音标记 ---
  // s = s.replace(/<ruby=[^>]*>([^<]+)<\/ruby>/g, '$1');
  // s = s.replace(/\[r\]|%n|\\n/g, '\n');

  // --- 示范 3：按 HookCode 或正则过滤菜单 / UI 噪声 ---
  // if (ctx.hookCode === 'HS-4@123456') return { drop: true };
  // if (/^(セーブ|ロード|コンフィグ|バックログ)$/.test(s)) return { drop: true };

  // --- 示范 4：强制丢弃异常长说话人 / 修正错别字人名映射 ---
  // const nameMap = { '悠月？': '悠月' };
  // if (ctx.speakerHint && nameMap[ctx.speakerHint]) ctx.speakerHint = nameMap[ctx.speakerHint];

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

    // 2. 拆分 '说话人「台词」' / '说话人\n「台词」' / '说话人：「台词」'
    m = s.match(/^([^\n「『【\[〔＜<（(。！？…、,.!?]{1,22}?)[：:\s\u3000]*([「『][\s\S]+)$/);
    if (m) {
      ctx.state.pendingSpeaker = '';
      return { speaker: m[1].trim(), text: fmt(m[2].trim()) };
    }

    // 3. 拆分 '说话人：台词'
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

        public const string GameScriptTemplate = @"// 游戏专属脚本（自动与 scripts/default.js 串联执行，保存即热重载）
// 执行管线：
//   1. preProcess(ctx)            -> 预处理裸文本（清洗控制符/注音/多轮回文），返回 { text } 或 { drop: true }
//   2. default.js 的 process(ctx) -> 自动复用通用去重、滚动重叠剥离、说话人提取
//   3. postProcess(ctx)           -> 后处理最终结果（改人名映射、格式化、过滤），返回 { speaker, text } 或 { drop: true }
//
// 如需完全绕过 default.js 自行接管，直接定义 function process(ctx) { ... } 即可。

function preProcess(ctx) {
  return { text: ctx.raw };
}

// function postProcess(ctx) {
//   return { speaker: ctx.speaker, text: ctx.text };
// }
";

        public static string CleanSpeakerName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var lines = raw.Replace("\r\n", "\n").Replace("\r", "\n")
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim())
                .Where(l => l.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (lines.Length == 0) return "";
            string s = lines.Length == 1 ? lines[0] : lines[^1];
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