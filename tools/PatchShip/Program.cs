using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

try
{
    return Run(args);
}
catch (Exception ex)
{
    WriteLineColor($"[ERROR] {ex.Message}", ConsoleColor.Red);
    return 1;
}

static int Run(string[] args)
{
    var opt = ParseArgs(args);
    if (opt.ShowHelp)
    {
        PrintHelp();
        return 0;
    }

    var (rootCode, rootOut, _) = RunCapture("git", ["rev-parse", "--show-toplevel"]);
    var repoRoot = rootOut.Trim();
    if (rootCode != 0 || string.IsNullOrWhiteSpace(repoRoot))
        throw new InvalidOperationException("当前目录不在 Git 仓库内。");

    if (!opt.DryRun && !opt.NoPreCommit)
        AutoCommitBeforePatch(repoRoot);

    string raw = opt.FilePath switch
    {
        "-" => Console.In.ReadToEnd(),
        { Length: > 0 } p => File.ReadAllText(Path.GetFullPath(p), new UTF8Encoding(false)),
        _ => ReadClipboardText()
    };

    var parsed = ParsePayload(raw);
    var searchBlocks = ParseSearchReplaceBlocks(parsed.Body);
    bool isSearchReplaceMode = searchBlocks.Count > 0;

    var touchedFiles = isSearchReplaceMode
        ? searchBlocks.Select(b => b.RelativePath).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        : SplitIntoFilePatches(parsed.Body).Select(ExtractTargetPath).Where(p => p != null).Select(p => p!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    if (touchedFiles.Count == 0)
        throw new InvalidOperationException("未能从输入中解析到任何有效改动（既未发现 <<<<<<< SEARCH 块，也未发现 diff --git / --- 头部）。");

    WriteLineColor($"[PatchShip] 模式: {(isSearchReplaceMode ? "Search/Replace 块 (免行号·原子校验)" : "Unified Diff")}", ConsoleColor.Cyan);
    WriteLineColor($"  涉及文件 ({touchedFiles.Count}):", ConsoleColor.DarkGray);
    foreach (var f in touchedFiles) WriteLineColor($"    {f}", ConsoleColor.DarkGray);

    if (!string.IsNullOrWhiteSpace(parsed.Subject))
        WriteLineColor($"  Subject: {parsed.Subject}", ConsoleColor.DarkGray);
    if (!string.IsNullOrWhiteSpace(parsed.Branch))
        WriteLineColor($"  Branch:  {parsed.Branch}", ConsoleColor.DarkGray);

    var (_, curBranchOut, _) = RunCapture("git", ["branch", "--show-current"], repoRoot);
    var curBranch = curBranchOut.Trim();
    string? targetBranch = opt.Branch ?? parsed.Branch;
    if (targetBranch is null && opt.CreatePr && curBranch is "" or "main" or "master")
        targetBranch = $"patch/{DateTime.Now:yyyyMMdd-HHmmss}";

    if (!opt.DryRun && !string.IsNullOrWhiteSpace(targetBranch) && !targetBranch.Equals(curBranch, StringComparison.Ordinal))
    {
        var (swCode, _, _) = RunCapture("git", ["show-ref", "--verify", "--quiet", $"refs/heads/{targetBranch}"], repoRoot);
        var switchArgs = swCode == 0 ? new[] { "switch", targetBranch } : new[] { "switch", "-c", targetBranch };
        if (RunLive("git", switchArgs, repoRoot) != 0)
            throw new InvalidOperationException($"切换分支失败: {targetBranch}");
    }

    var appliedFiles = new List<string>();
    var skippedFiles = new List<string>();
    var failedItems = new List<(string File, string Detail)>();
    var pendingWrites = new List<(string RelPath, string FullPath, string Content, int Applied, int Skipped, bool IsCreate)>();

    if (isSearchReplaceMode)
    {
        var fileGroups = searchBlocks.GroupBy(b => b.RelativePath, StringComparer.OrdinalIgnoreCase);

        foreach (var group in fileGroups)
        {
            var relPath = group.Key;
            var fullPath = Path.Combine(repoRoot, relPath);
            bool exists = File.Exists(fullPath);
            bool allowCreate = group.Any(b => b.IsNewFile);

            if (!exists && !allowCreate)
            {
                failedItems.Add((relPath, "文件不存在"));
                WriteLineColor($"  [FAIL]   {relPath} (文件不存在)", ConsoleColor.Red);
                continue;
            }

            string content = exists ? File.ReadAllText(fullPath, new UTF8Encoding(false)) : "";
            int appliedCount = 0;
            int skippedCount = 0;
            bool groupFailed = false;
            int blockIdx = 0;

            foreach (var b in group)
            {
                blockIdx++;
                if (b.IsNewFile && string.IsNullOrEmpty(b.SearchText))
                {
                    string normCur = content.Replace("\r\n", "\n").Trim();
                    string normNew = b.ReplaceText.Replace("\r\n", "\n").Trim();
                    if (exists && normCur == normNew)
                    {
                        skippedCount++;
                    }
                    else
                    {
                        content = b.ReplaceText.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
                        appliedCount++;
                    }
                    continue;
                }

                var (success, alreadyApplied, nextContent, reason) = ApplySingleSearchReplace(content, b.SearchText, b.ReplaceText);
                if (success)
                {
                    content = nextContent;
                    appliedCount++;
                }
                else if (alreadyApplied)
                {
                    skippedCount++;
                }
                else
                {
                    groupFailed = true;
                    failedItems.Add((relPath, $"第 {blockIdx} 块: {reason}"));
                    break;
                }
            }

            if (groupFailed)
            {
                WriteLineColor($"  [FAIL]   {relPath}", ConsoleColor.Red);
            }
            else if (appliedCount > 0)
            {
                pendingWrites.Add((relPath, fullPath, content, appliedCount, skippedCount, !exists));
                appliedFiles.Add(relPath);
                WriteLineColor($"  [OK]     {relPath} (+{appliedCount} 块 / skip {skippedCount})", ConsoleColor.Green);
            }
            else
            {
                skippedFiles.Add(relPath);
                WriteLineColor($"  [SKIP]   {relPath} (已完全包含目标改动)", ConsoleColor.DarkYellow);
            }
        }

        if (failedItems.Count == 0 && !opt.DryRun)
        {
            foreach (var w in pendingWrites)
            {
                var dir = Path.GetDirectoryName(w.FullPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(w.FullPath, w.Content, new UTF8Encoding(false));
            }
        }
    }
    else
    {
        var filePatches = SplitIntoFilePatches(parsed.Body);
        foreach (var fp in filePatches)
        {
            var path = ExtractTargetPath(fp) ?? "(unknown)";
            var whole = TryApplyDiffChunk(fp, repoRoot, opt.DryRun);

            if (whole.Status == ChunkStatus.Applied)
            {
                appliedFiles.Add(path);
                WriteLineColor($"  [OK]     {path}", ConsoleColor.Green);
                continue;
            }
            if (whole.Status == ChunkStatus.Skipped)
            {
                skippedFiles.Add(path);
                WriteLineColor($"  [SKIP]   {path} (已应用)", ConsoleColor.DarkYellow);
                continue;
            }

            var hunks = SplitFilePatchIntoHunks(fp);
            if (hunks.Count <= 1)
            {
                failedItems.Add((path, whole.Error));
                WriteLineColor($"  [FAIL]   {path}", ConsoleColor.Red);
                continue;
            }

            int hOk = 0, hSkip = 0, hFail = 0;
            foreach (var h in hunks)
            {
                var res = TryApplyDiffChunk(h.Text, repoRoot, opt.DryRun);
                if (res.Status == ChunkStatus.Applied) hOk++;
                else if (res.Status == ChunkStatus.Skipped) hSkip++;
                else { hFail++; failedItems.Add((path, $"{h.Header}: {res.Error}")); }
            }

            if (hOk > 0) appliedFiles.Add(path);
            else if (hSkip > 0 && hFail == 0) skippedFiles.Add(path);

            if (hFail == 0)
                WriteLineColor($"  [OK]     {path} (hunk 级: +{hOk} / skip {hSkip})", ConsoleColor.Green);
            else
                WriteLineColor($"  [PART]   {path} (hunk 级: +{hOk} / skip {hSkip} / fail {hFail})", ConsoleColor.Red);
        }

        if (failedItems.Count > 0 && !opt.DryRun && appliedFiles.Count > 0)
            AutoRestoreFiles(repoRoot, appliedFiles);
    }

    appliedFiles = appliedFiles.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    skippedFiles = skippedFiles.Except(appliedFiles, StringComparer.OrdinalIgnoreCase).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    if (failedItems.Count > 0)
    {
        Console.WriteLine();
        WriteLineColor($"[FAIL] 有 {failedItems.Count} 处无法匹配（已确保工作区未残余半截改动）：", ConsoleColor.Red);
        foreach (var (file, detail) in failedItems)
            WriteLineColor($"  - {file}: {detail}", ConsoleColor.Yellow);
        return 1;
    }

    if (opt.DryRun)
    {
        WriteLineColor($"\n[OK] Dry-run 通过：应用 {appliedFiles.Count} 个，跳过 {skippedFiles.Count} 个。", ConsoleColor.Green);
        return 0;
    }

    var commitFiles = opt.IncludeSkipped
        ? appliedFiles.Concat(skippedFiles).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        : appliedFiles.ToList();

    if (appliedFiles.Count == 0 && skippedFiles.Count > 0 && !opt.IncludeSkipped)
    {
        WriteLineColor("\n[INFO] 所有改动在本地均已存在，无需写入。", ConsoleColor.DarkYellow);
        return 0;
    }

    if (!opt.NoBuild)
    {
        var sln = Directory.GetFiles(repoRoot, "*.sln*", SearchOption.TopDirectoryOnly)
            .FirstOrDefault(f => f.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase));
        if (sln is not null)
        {
            WriteLineColor($"\n[Build] dotnet build {Path.GetFileName(sln)} -c {opt.Config}", ConsoleColor.Cyan);
            var buildCode = RunLive("dotnet", ["build", sln, "-c", opt.Config], repoRoot);
            if (buildCode != 0)
            {
                if (isSearchReplaceMode)
                {
                    foreach (var w in pendingWrites.Where(w => w.IsCreate))
                    {
                        try { if (File.Exists(w.FullPath)) File.Delete(w.FullPath); } catch { }
                    }
                    var modified = pendingWrites.Where(w => !w.IsCreate).Select(w => w.RelPath).ToList();
                    if (modified.Count > 0) AutoRestoreFiles(repoRoot, modified);
                }
                else if (appliedFiles.Count > 0)
                {
                    AutoRestoreFiles(repoRoot, appliedFiles);
                }
                WriteLineColor("\n[FAIL] 编译失败，已自动回滚本次补丁写入，并阻断 commit/push。", ConsoleColor.Red);
                return buildCode;
            }
            WriteLineColor($"[OK] 编译通过 ({opt.Config})。", ConsoleColor.Green);
        }
    }

    if (!opt.NoCommit && commitFiles.Count > 0)
    {
        var (_, statusOut, _) = RunCapture("git", ["status", "--porcelain", "--", .. commitFiles], repoRoot);
        if (string.IsNullOrWhiteSpace(statusOut))
        {
            WriteLineColor("[Info] 目标文件相对当前 HEAD 无变动，跳过 commit。", ConsoleColor.DarkYellow);
        }
        else
        {
            var autoMsg = !string.IsNullOrWhiteSpace(parsed.Subject)
                ? parsed.Subject!
                : (commitFiles.Count == 1
                    ? $"chore: update {Path.GetFileName(commitFiles[0])}"
                    : $"chore: update {Path.GetFileName(commitFiles[0])} (+{commitFiles.Count - 1} files)");

            var commitMsg = opt.Message ?? autoMsg;
            if (RunLive("git", ["add", "-A", "--", .. commitFiles], repoRoot) != 0)
                throw new InvalidOperationException("git add 失败。");
            if (RunLive("git", ["commit", "-m", commitMsg, "--", .. commitFiles], repoRoot) != 0)
                throw new InvalidOperationException("git commit 失败。");
            WriteLineColor($"[OK] 已提交 ({commitFiles.Count} 文件): {commitMsg}", ConsoleColor.Green);
        }
    }

    if (opt.CreatePr)
    {
        WriteLineColor("\n[Push] git push -u origin HEAD", ConsoleColor.Cyan);
        if (RunLive("git", ["push", "-u", "origin", "HEAD"], repoRoot) != 0)
            throw new InvalidOperationException("git push 失败。");

        var (ghChk, _, _) = RunCapture("gh", ["--version"], repoRoot);
        if (ghChk != 0)
        {
            WriteLineColor("[Warn] 未检测到 GitHub CLI (gh)，跳过创建 PR。", ConsoleColor.Yellow);
            return 0;
        }

        var (viewCode, prOut, _) = RunCapture("gh", ["pr", "view", "--json", "url"], repoRoot);
        if (viewCode == 0)
        {
            WriteLineColor("[PR] 检测到已有 PR，召唤 Copilot 评审 ...", ConsoleColor.Cyan);
            RunLive("gh", ["pr", "edit", "--add-reviewer", "@copilot"], repoRoot);
            if (!string.IsNullOrWhiteSpace(prOut)) Console.WriteLine(prOut.Trim());
        }
        else
        {
            WriteLineColor("[PR] 创建 PR 并请求 Copilot 评审 ...", ConsoleColor.Cyan);
            if (RunLive("gh", ["pr", "create", "--fill", "--reviewer", "@copilot"], repoRoot) != 0)
                RunLive("gh", ["pr", "create", "--fill"], repoRoot);
        }
    }

    WriteLineColor("\n[DONE] 全部完成！", ConsoleColor.Green);
    return 0;
}

static void AutoCommitBeforePatch(string repoRoot)
{
    var (_, statusOut, _) = RunCapture("git", ["status", "--porcelain"], repoRoot);
    if (string.IsNullOrWhiteSpace(statusOut)) return;

    WriteLineColor("[Pre-Commit] 检测到未提交改动，先自动提交保存现场 ...", ConsoleColor.Yellow);
    if (RunLive("git", ["add", "-A"], repoRoot) != 0)
        throw new InvalidOperationException("Pre-commit git add 失败。");

    var (diffChk, _, _) = RunCapture("git", ["diff", "--cached", "--quiet"], repoRoot);
    if (diffChk != 0)
    {
        var msg = $"chore: pre-patch snapshot ({DateTime.Now:yyyy-MM-dd HH:mm:ss})";
        if (RunLive("git", ["commit", "-m", msg], repoRoot) != 0)
            throw new InvalidOperationException("Pre-commit git commit 失败。");
        WriteLineColor($"[Pre-Commit] 已自动提交: {msg}", ConsoleColor.Green);
    }
}

static void AutoRestoreFiles(string repoRoot, IEnumerable<string> files)
{
    var list = files.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    if (list.Count == 0) return;
    RunCapture("git", ["restore", "--worktree", "--", .. list], repoRoot);
}

static List<SearchReplaceBlock> ParseSearchReplaceBlocks(string text)
{
    var blocks = new List<SearchReplaceBlock>();
    var lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');

    var state = BlockParseState.Idle;
    string? currentFile = null;
    bool currentIsNewFile = false;
    string? bareCandidate = null;
    var searchLines = new List<string>();
    var replaceLines = new List<string>();

    foreach (var line in lines)
    {
        switch (state)
        {
            case BlockParseState.Idle:
            {
                if (Regex.IsMatch(line, @"^<{5,9}\s*SEARCH\s*$"))
                {
                    if (string.IsNullOrWhiteSpace(currentFile) && !string.IsNullOrWhiteSpace(bareCandidate))
                        currentFile = bareCandidate;
                    searchLines.Clear();
                    state = BlockParseState.InSearch;
                    break;
                }

                var newFileMatch = Regex.Match(line, @"^NEW_FILE:\s*([^\r\n]+)$", RegexOptions.IgnoreCase);
                if (newFileMatch.Success)
                {
                    currentFile = CleanPath(newFileMatch.Groups[1].Value);
                    currentIsNewFile = true;
                    bareCandidate = null;
                    break;
                }

                var fileMatch = Regex.Match(line, @"^(?:FILE:\s*|(?:\*{3}|#{3})\s+)([^\r\n]+)$", RegexOptions.IgnoreCase);
                if (fileMatch.Success)
                {
                    currentFile = CleanPath(fileMatch.Groups[1].Value);
                    currentIsNewFile = false;
                    bareCandidate = null;
                    break;
                }

                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) ||
                    trimmed.StartsWith("Subject:", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("Branch:", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith(">>>>>>>", StringComparison.Ordinal) ||
                    trimmed.StartsWith("=======", StringComparison.Ordinal))
                {
                    bareCandidate = null;
                }
                else
                {
                    bareCandidate = CleanPath(trimmed);
                }
                break;
            }
            case BlockParseState.InSearch:
                if (Regex.IsMatch(line, @"^={5,9}\s*$"))
                {
                    replaceLines.Clear();
                    state = BlockParseState.InReplace;
                }
                else
                {
                    searchLines.Add(line);
                }
                break;

            case BlockParseState.InReplace:
                if (Regex.IsMatch(line, @"^>{5,9}\s*REPLACE\s*$"))
                {
                    if (!string.IsNullOrWhiteSpace(currentFile))
                    {
                        blocks.Add(new SearchReplaceBlock(
                            currentFile,
                            string.Join('\n', searchLines),
                            string.Join('\n', replaceLines),
                            currentIsNewFile));
                    }
                    currentIsNewFile = false;
                    bareCandidate = null;
                    state = BlockParseState.Idle;
                }
                else
                {
                    replaceLines.Add(line);
                }
                break;
        }
    }

    return blocks;
}

static string CleanPath(string raw)
{
    var p = raw.Trim().Trim('`', '*', '#', '"');
    if (p.StartsWith("a/") || p.StartsWith("b/")) p = p[2..];
    return p;
}

static (bool Success, bool AlreadyApplied, string NewContent, string Error) ApplySingleSearchReplace(
    string source, string search, string replace)
{
    string normSource = source.Replace("\r\n", "\n");
    string normSearch = search.Replace("\r\n", "\n");
    string normReplace = replace.Replace("\r\n", "\n");

    int idx = normSource.IndexOf(normSearch, StringComparison.Ordinal);
    if (idx >= 0)
    {
        var result = normSource.Substring(0, idx) + normReplace + normSource.Substring(idx + normSearch.Length);
        return (true, false, RestoreLineEndings(result, source), "");
    }

    if (!string.IsNullOrWhiteSpace(normReplace) && normSource.Contains(normReplace.Trim(), StringComparison.Ordinal))
        return (false, true, source, "Already applied");

    var (fFound, fIdx, fLen) = FindFuzzyMatch(normSource, normSearch);
    if (fFound)
    {
        var result = normSource.Substring(0, fIdx) + normReplace + normSource.Substring(fIdx + fLen);
        return (true, false, RestoreLineEndings(result, source), "");
    }

    return (false, false, source, "未在目标文件中找到 SEARCH 指定的代码片段");
}

static (bool Found, int Index, int Length) FindFuzzyMatch(string source, string search)
{
    var sLines = search.Split('\n').Select(l => l.TrimEnd()).ToArray();
    if (sLines.Length == 0 || string.IsNullOrWhiteSpace(search)) return (false, -1, 0);

    var srcLines = source.Split('\n');
    var srcTrimmed = srcLines.Select(l => l.TrimEnd()).ToArray();

    for (int i = 0; i <= srcTrimmed.Length - sLines.Length; i++)
    {
        bool match = true;
        for (int j = 0; j < sLines.Length; j++)
        {
            if (!string.Equals(srcTrimmed[i + j], sLines[j], StringComparison.Ordinal))
            {
                match = false;
                break;
            }
        }

        if (match)
        {
            int charIndex = 0;
            for (int k = 0; k < i; k++) charIndex += srcLines[k].Length + 1;
            int length = 0;
            for (int k = 0; k < sLines.Length; k++)
            {
                length += srcLines[i + k].Length;
                if (k < sLines.Length - 1) length += 1;
            }
            return (true, charIndex, length);
        }
    }

    return (false, -1, 0);
}

static string RestoreLineEndings(string text, string sample)
{
    bool usesCrLf = sample.Contains("\r\n");
    return usesCrLf ? text.Replace("\r\n", "\n").Replace("\n", "\r\n") : text.Replace("\r\n", "\n");
}

static PatchPayload ParsePayload(string raw)
{
    if (string.IsNullOrWhiteSpace(raw))
        throw new InvalidOperationException("剪贴板或输入为空。");

    var lines = raw.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n')
        .Where(l => !l.StartsWith("```", StringComparison.Ordinal))
        .ToArray();

    string? subject = null;
    string? branch = null;
    int bodyStart = 0;

    for (int i = 0; i < lines.Length; i++)
    {
        var line = lines[i];
        if (line.StartsWith("diff --git ", StringComparison.Ordinal) ||
            line.StartsWith("--- ", StringComparison.Ordinal) ||
            line.Contains("<<<<<<< SEARCH", StringComparison.Ordinal) ||
            line.StartsWith("FILE:", StringComparison.OrdinalIgnoreCase) ||
            line.StartsWith("NEW_FILE:", StringComparison.OrdinalIgnoreCase))
        {
            bodyStart = i;
            break;
        }

        var sm = Regex.Match(line, @"^Subject:\s*(?:\[PATCH[^\]]*\]\s*)?(.+)$", RegexOptions.IgnoreCase);
        if (sm.Success && subject is null) subject = sm.Groups[1].Value.Trim();

        var bm = Regex.Match(line, @"^Branch:\s*(.+)$", RegexOptions.IgnoreCase);
        if (bm.Success && branch is null) branch = bm.Groups[1].Value.Trim();
    }

    var body = string.Join('\n', lines[bodyStart..]).TrimEnd('\n') + "\n";
    return new PatchPayload(subject, branch, body);
}

static List<string> SplitIntoFilePatches(string patchText)
{
    var lines = patchText.TrimEnd('\n').Split('\n');
    bool hasDiffGit = lines.Any(l => l.StartsWith("diff --git ", StringComparison.Ordinal));
    var blocks = new List<List<string>>();
    List<string>? current = null;

    for (int i = 0; i < lines.Length; i++)
    {
        bool isStart = hasDiffGit
            ? lines[i].StartsWith("diff --git ", StringComparison.Ordinal)
            : (lines[i].StartsWith("--- ", StringComparison.Ordinal) && i + 1 < lines.Length && lines[i + 1].StartsWith("+++ ", StringComparison.Ordinal));

        if (isStart)
        {
            if (current is { Count: > 0 }) blocks.Add(current);
            current = new List<string>();
        }
        current?.Add(lines[i]);
    }
    if (current is { Count: > 0 }) blocks.Add(current);

    return blocks.Select(b => string.Join('\n', b).TrimEnd('\n') + "\n")
        .Where(b => b.Contains("\n@@ ", StringComparison.Ordinal)).ToList();
}

static List<(string Header, string Text)> SplitFilePatchIntoHunks(string filePatch)
{
    var lines = filePatch.TrimEnd('\n').Split('\n');
    int firstHunk = Array.FindIndex(lines, l => l.StartsWith("@@ ", StringComparison.Ordinal));
    if (firstHunk < 0) return new List<(string, string)>();

    var header = string.Join('\n', lines[..firstHunk]);
    var hunks = new List<(string, string)>();
    List<string>? cur = null;

    for (int i = firstHunk; i < lines.Length; i++)
    {
        if (lines[i].StartsWith("@@ ", StringComparison.Ordinal))
        {
            if (cur is { Count: > 0 })
                hunks.Add((cur[0], header + "\n" + string.Join('\n', cur) + "\n"));
            cur = new List<string>();
        }
        cur?.Add(lines[i]);
    }
    if (cur is { Count: > 0 })
        hunks.Add((cur[0], header + "\n" + string.Join('\n', cur) + "\n"));

    return hunks;
}

static string? ExtractTargetPath(string filePatch)
{
    var lines = filePatch.Split('\n');
    foreach (var l in lines)
    {
        if (l.StartsWith("+++ ", StringComparison.Ordinal) && !l.StartsWith("+++ /dev/null", StringComparison.Ordinal))
            return StripPrefix(l[4..]);
    }
    return null;
}

static string StripPrefix(string raw)
{
    var p = raw.Trim().Trim('"');
    return (p.StartsWith("a/") || p.StartsWith("b/")) ? p[2..] : p;
}

static ChunkApplyResult TryApplyDiffChunk(string chunkText, string repoRoot, bool dryRun)
{
    var tmp = Path.Combine(Path.GetTempPath(), $"pship_{Guid.NewGuid():N}.patch");
    try
    {
        File.WriteAllText(tmp, chunkText, new UTF8Encoding(false));
        string[] baseFlags = ["--recount", "--ignore-whitespace", "--whitespace=nowarn"];
        string[] c1Flags = ["--recount", "--ignore-whitespace", "--whitespace=nowarn", "-C1"];

        var (okChk, _, okErr) = RunCapture("git", ["apply", "--check", .. baseFlags, tmp], repoRoot);
        if (okChk == 0)
        {
            if (!dryRun) RunCapture("git", ["apply", .. baseFlags, tmp], repoRoot);
            return new ChunkApplyResult(ChunkStatus.Applied, false, "");
        }

        var (revChk, _, _) = RunCapture("git", ["apply", "-R", "--check", .. baseFlags, tmp], repoRoot);
        if (revChk == 0) return new ChunkApplyResult(ChunkStatus.Skipped, false, "");

        var (c1Chk, _, c1Err) = RunCapture("git", ["apply", "--check", .. c1Flags, tmp], repoRoot);
        if (c1Chk == 0)
        {
            if (!dryRun) RunCapture("git", ["apply", .. c1Flags, tmp], repoRoot);
            return new ChunkApplyResult(ChunkStatus.Applied, true, "");
        }

        return new ChunkApplyResult(ChunkStatus.Failed, false, string.IsNullOrWhiteSpace(c1Err) ? okErr.Trim() : c1Err.Trim());
    }
    finally
    {
        try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
    }
}

static string ReadClipboardText()
{
    if (!OperatingSystem.IsWindows())
        throw new PlatformNotSupportedException("非 Windows 环境请传 -f 或 stdin。");

    for (int i = 0; i < 4; i++)
    {
        if (Win32Clipboard.OpenClipboard(IntPtr.Zero))
        {
            try
            {
                var handle = Win32Clipboard.GetClipboardData(Win32Clipboard.CF_UNICODETEXT);
                if (handle == IntPtr.Zero) return "";
                var ptr = Win32Clipboard.GlobalLock(handle);
                if (ptr == IntPtr.Zero) return "";
                try { return Marshal.PtrToStringUni(ptr) ?? ""; }
                finally { Win32Clipboard.GlobalUnlock(handle); }
            }
            finally { Win32Clipboard.CloseClipboard(); }
        }
        Thread.Sleep(30);
    }
    throw new InvalidOperationException("无法读取剪贴板。");
}

static int RunLive(string exe, IEnumerable<string> arguments, string? workDir = null)
{
    var psi = new ProcessStartInfo(exe) { WorkingDirectory = workDir ?? Environment.CurrentDirectory, UseShellExecute = false };
    foreach (var a in arguments) psi.ArgumentList.Add(a);
    using var p = Process.Start(psi) ?? throw new InvalidOperationException($"无法启动 {exe}");
    p.WaitForExit();
    return p.ExitCode;
}

static (int ExitCode, string StdOut, string StdErr) RunCapture(string exe, IEnumerable<string> arguments, string? workDir = null)
{
    var psi = new ProcessStartInfo(exe)
    {
        WorkingDirectory = workDir ?? Environment.CurrentDirectory,
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        StandardOutputEncoding = Encoding.UTF8,
        StandardErrorEncoding = Encoding.UTF8
    };
    foreach (var a in arguments) psi.ArgumentList.Add(a);
    using var p = Process.Start(psi) ?? throw new InvalidOperationException($"无法启动 {exe}");
    var outTask = p.StandardOutput.ReadToEndAsync();
    var errTask = p.StandardError.ReadToEndAsync();
    p.WaitForExit();
    return (p.ExitCode, outTask.GetAwaiter().GetResult(), errTask.GetAwaiter().GetResult());
}

static void WriteLineColor(string text, ConsoleColor color)
{
    var old = Console.ForegroundColor;
    Console.ForegroundColor = color;
    Console.WriteLine(text);
    Console.ForegroundColor = old;
}

static Options ParseArgs(string[] args)
{
    var o = new Options();
    for (int i = 0; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "-h" or "--help": o.ShowHelp = true; break;
            case "-f" or "--file": o.FilePath = i + 1 < args.Length ? args[++i] : throw new ArgumentException("缺少 -f 参数"); break;
            case "-m" or "--message": o.Message = i + 1 < args.Length ? args[++i] : throw new ArgumentException("缺少 -m 参数"); break;
            case "-b" or "--branch": o.Branch = i + 1 < args.Length ? args[++i] : throw new ArgumentException("缺少 -b 参数"); break;
            case "-c" or "--config": o.Config = i + 1 < args.Length ? args[++i] : throw new ArgumentException("缺少 -c 参数"); break;
            case "-p" or "--pr": o.CreatePr = true; break;
            case "--dry-run": o.DryRun = true; break;
            case "--no-build": o.NoBuild = true; break;
            case "--no-commit": o.NoCommit = true; break;
            case "--no-pre-commit": o.NoPreCommit = true; break;
            case "--include-skipped": o.IncludeSkipped = true; break;
            default: throw new ArgumentException($"未知参数: {args[i]}");
        }
    }
    return o;
}

static void PrintHelp()
{
    Console.WriteLine("""
        PatchShip (pship) v5 - 改前自动提交保存现场 + NEW_FILE + .slnx 自动编译 + 原子校验/回滚

        用法:
          pship                      改前自动提交脏文件 -> 剪贴板补丁 -> 编译 -> 提交
          pship -p                   同上，并推送到远程分支 + 创建 GitHub PR 叫 @copilot 评审
          pship --dry-run            仅模拟匹配，不改动文件
          pship --no-pre-commit      跳过改动前的自动快照提交
          pship --include-skipped    把已包含改动的文件也一并纳入本次 commit/push
          pship -m "msg"             覆盖提交信息
          pship -b branch            指定分支
        """);
}

enum BlockParseState { Idle, InSearch, InReplace }
enum ChunkStatus { Applied, Skipped, Failed }
sealed record ChunkApplyResult(ChunkStatus Status, bool ReducedContext, string Error);
sealed record PatchPayload(string? Subject, string? Branch, string Body);
sealed record SearchReplaceBlock(string RelativePath, string SearchText, string ReplaceText, bool IsNewFile = false);

sealed class Options
{
    public string? FilePath;
    public string? Message;
    public string? Branch;
    public string Config = "Debug";
    public bool DryRun;
    public bool NoBuild;
    public bool NoCommit;
    public bool NoPreCommit;
    public bool CreatePr;
    public bool IncludeSkipped;
    public bool ShowHelp;
}

static class Win32Clipboard
{
    public const uint CF_UNICODETEXT = 13;
    [DllImport("user32.dll", SetLastError = true)] public static extern bool OpenClipboard(IntPtr hWndNewOwner);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool CloseClipboard();
    [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr GetClipboardData(uint uFormat);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern IntPtr GlobalLock(IntPtr hMem);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool GlobalUnlock(IntPtr hMem);
}