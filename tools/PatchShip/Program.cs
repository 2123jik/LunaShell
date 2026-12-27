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

    string raw = opt.FilePath switch
    {
        "-" => Console.In.ReadToEnd(),
        { Length: > 0 } p => File.ReadAllText(Path.GetFullPath(p), new UTF8Encoding(false)),
        _ => ReadClipboardText()
    };

    if (string.IsNullOrWhiteSpace(raw))
        throw new InvalidOperationException("剪贴板或输入为空。");

    var (subject, branch, srBlocks, diffText) = ParseInput(raw);
    bool isSearchReplaceMode = srBlocks.Count > 0;

    if (!isSearchReplaceMode && string.IsNullOrWhiteSpace(diffText))
        throw new InvalidOperationException("未能从输入中解析到任何有效改动（既未发现 <<<<<<< SEARCH 块，也未发现 diff --git / --- 头部）。");

    var appliedFiles = new List<string>();
    var skippedFiles = new List<string>();
    var failedItems = new List<(string File, string Detail)>();

    var pendingSrOps = new List<PendingFileOp>();
    var validDiffPatches = new List<(string Path, string PatchText, bool WholeFile)>();

    if (isSearchReplaceMode)
    {
        // 占位符偷懒拦截
        if (!opt.AllowPlaceholders)
        {
            foreach (var b in srBlocks)
            {
                if (HasLazyPlaceholder(b.ReplaceText, out var badLine))
                    failedItems.Add((b.RelativePath, $"检测到模型偷懒占位符 \"{badLine.Trim()}\"（如确认需要可加 --allow-placeholders）"));
            }
        }

        var normalizedGroups = srBlocks
            .Select(b => b with { RelativePath = NormalizeAndValidateRepoPath(repoRoot, b.RelativePath) })
            .GroupBy(b => b.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ToList();

        WriteLineColor($"[PatchShip] 模式: Search/Replace 块 (3级匹配·缩进自适应·原子校验)", ConsoleColor.Cyan);
        WriteLineColor($"  涉及文件 ({normalizedGroups.Count}):", ConsoleColor.DarkGray);
        foreach (var g in normalizedGroups) WriteLineColor($"    {g.Key}", ConsoleColor.DarkGray);
        PrintMeta(subject, branch);

        if (failedItems.Count == 0)
        {
            foreach (var group in normalizedGroups)
            {
                var relPath = group.Key;
                var fullPath = Path.Combine(repoRoot, relPath);
                bool exists = File.Exists(fullPath);

                if (group.All(b => b.Op == FileOpKind.Delete))
                {
                    if (!exists)
                    {
                        skippedFiles.Add(relPath);
                        WriteLineColor($"  [SKIP]   {relPath} (文件已不存在，无需删除)", ConsoleColor.DarkYellow);
                    }
                    else
                    {
                        pendingSrOps.Add(new PendingFileOp(relPath, fullPath, FileOpKind.Delete, "", false, !exists));
                        appliedFiles.Add(relPath);
                        WriteLineColor($"  [OK]     {relPath} (DELETE)", ConsoleColor.Green);
                    }
                    continue;
                }

                bool allowCreate = group.Any(b => b.Op == FileOpKind.Create);
                if (!exists && !allowCreate)
                {
                    failedItems.Add((relPath, "文件不存在（若要新建请使用 NEW_FILE:）"));
                    WriteLineColor($"  [FAIL]   {relPath} (文件不存在)", ConsoleColor.Red);
                    continue;
                }

                var (content, hasBom) = exists ? ReadTextPreserveBom(fullPath) : ("", false);
                int appliedCount = 0;
                int skippedCount = 0;
                bool groupFailed = false;
                int blockIdx = 0;

                foreach (var b in group)
                {
                    blockIdx++;
                    if (b.Op == FileOpKind.Delete)
                    {
                        groupFailed = true;
                        failedItems.Add((relPath, $"第 {blockIdx} 块: 同一文件内混用删除与其他操作"));
                        break;
                    }

                    if (b.Op == FileOpKind.Create && string.IsNullOrEmpty(b.SearchText))
                    {
                        string normCur = NormalizeLf(content).Trim();
                        string normNew = NormalizeLf(b.ReplaceText).Trim();
                        if (exists && normCur == normNew)
                        {
                            skippedCount++;
                        }
                        else
                        {
                            content = NormalizeLf(b.ReplaceText).Replace("\n", Environment.NewLine);
                            appliedCount++;
                        }
                        continue;
                    }

                    if (b.Op == FileOpKind.Modify && string.IsNullOrEmpty(b.SearchText))
                    {
                        groupFailed = true;
                        failedItems.Add((relPath, $"第 {blockIdx} 块: 修改已有文件时 SEARCH 块不能为空"));
                        break;
                    }

                    var res = ApplySingleSearchReplace(content, b.SearchText, b.ReplaceText);
                    if (res.Status == MatchStatus.Matched)
                    {
                        content = res.NewContent;
                        appliedCount++;
                    }
                    else if (res.Status == MatchStatus.AlreadyApplied)
                    {
                        skippedCount++;
                    }
                    else
                    {
                        groupFailed = true;
                        failedItems.Add((relPath, $"第 {blockIdx} 块: {res.Error}"));
                        break;
                    }
                }

                if (groupFailed)
                {
                    WriteLineColor($"  [FAIL]   {relPath}", ConsoleColor.Red);
                }
                else if (appliedCount > 0)
                {
                    pendingSrOps.Add(new PendingFileOp(relPath, fullPath, exists ? FileOpKind.Modify : FileOpKind.Create, content, hasBom, !exists));
                    appliedFiles.Add(relPath);
                    WriteLineColor($"  [OK]     {relPath} (+{appliedCount} 块 / skip {skippedCount})", ConsoleColor.Green);
                }
                else
                {
                    skippedFiles.Add(relPath);
                    WriteLineColor($"  [SKIP]   {relPath} (已完全包含目标改动)", ConsoleColor.DarkYellow);
                }
            }
        }
    }
    else
    {
        var filePatches = SplitIntoFilePatches(diffText!);
        if (filePatches.Count == 0)
            throw new InvalidOperationException("未能从 Diff 中解析到任何有效文件补丁。");

        var targets = new List<(string Path, string RawPatch)>();
        foreach (var fp in filePatches)
        {
            var rawPath = ExtractTargetPath(fp) ?? throw new InvalidOperationException("Diff 块缺少目标文件路径头。");
            var safePath = NormalizeAndValidateRepoPath(repoRoot, rawPath);
            targets.Add((safePath, fp));
        }

        WriteLineColor($"[PatchShip] 模式: Unified Diff (预检校验)", ConsoleColor.Cyan);
        WriteLineColor($"  涉及文件 ({targets.Count}):", ConsoleColor.DarkGray);
        foreach (var t in targets) WriteLineColor($"    {t.Path}", ConsoleColor.DarkGray);
        PrintMeta(subject, branch);

        foreach (var (path, fp) in targets)
        {
            var whole = CheckDiffChunk(fp, repoRoot);
            if (whole.Status == ChunkStatus.Applied)
            {
                appliedFiles.Add(path);
                validDiffPatches.Add((path, fp, true));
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
                var res = CheckDiffChunk(h.Text, repoRoot);
                if (res.Status == ChunkStatus.Applied)
                {
                    hOk++;
                    validDiffPatches.Add((path, h.Text, false));
                }
                else if (res.Status == ChunkStatus.Skipped)
                {
                    hSkip++;
                }
                else
                {
                    hFail++;
                    failedItems.Add((path, $"{h.Header}: {res.Error}"));
                }
            }

            if (hFail == 0)
            {
                if (hOk > 0) appliedFiles.Add(path);
                else skippedFiles.Add(path);
                WriteLineColor(hOk > 0
                    ? $"  [OK]     {path} (hunk 级: +{hOk} / skip {hSkip})"
                    : $"  [SKIP]   {path} (已应用)", hOk > 0 ? ConsoleColor.Green : ConsoleColor.DarkYellow);
            }
            else
            {
                WriteLineColor($"  [PART]   {path} (hunk 级: +{hOk} / skip {hSkip} / fail {hFail})", ConsoleColor.Red);
            }
        }
    }

    appliedFiles = appliedFiles.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    skippedFiles = skippedFiles.Except(appliedFiles, StringComparer.OrdinalIgnoreCase).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    // 校验阶段有任何失败，直接终止（未碰任何分支、未提交、未写盘）
    if (failedItems.Count > 0)
    {
        Console.WriteLine();
        WriteLineColor($"[FAIL] 有 {failedItems.Count} 处校验未通过（工作区与分支未被修改）：", ConsoleColor.Red);
        foreach (var (file, detail) in failedItems)
            WriteLineColor($"  - {file}: {detail}", ConsoleColor.Yellow);
        return 1;
    }

    if (opt.DryRun)
    {
        WriteLineColor($"\n[OK] Dry-run 通过：待应用 {appliedFiles.Count} 个，跳过 {skippedFiles.Count} 个。", ConsoleColor.Green);
        return 0;
    }

    if (appliedFiles.Count == 0 && skippedFiles.Count > 0 && !opt.IncludeSkipped)
    {
        WriteLineColor("\n[INFO] 所有改动在本地均已存在，无需写入。", ConsoleColor.DarkYellow);
        return 0;
    }

    // --- 到这里才开始真正修改 Git 状态和磁盘 ---
    if (!opt.NoPreCommit)
        AutoCommitBeforePatch(repoRoot);

    var (_, curBranchOut, _) = RunCapture("git", ["branch", "--show-current"], repoRoot);
    var curBranch = curBranchOut.Trim();
    string? targetBranch = opt.Branch ?? branch;
    if (targetBranch is null && opt.CreatePr && curBranch is "" or "main" or "master")
        targetBranch = $"patch/{DateTime.Now:yyyyMMdd-HHmmss}";

    if (!string.IsNullOrWhiteSpace(targetBranch) && !targetBranch.Equals(curBranch, StringComparison.Ordinal))
    {
        var (swCode, _, _) = RunCapture("git", ["show-ref", "--verify", "--quiet", $"refs/heads/{targetBranch}"], repoRoot);
        var switchArgs = swCode == 0 ? new[] { "switch", targetBranch } : new[] { "switch", "-c", targetBranch };
        if (RunLive("git", switchArgs, repoRoot) != 0)
            throw new InvalidOperationException($"切换分支失败: {targetBranch}");
    }

    var untrackedBefore = GetUntrackedFiles(repoRoot);
    var backups = CaptureFileBackups(repoRoot, appliedFiles);

    if (isSearchReplaceMode)
    {
        foreach (var op in pendingSrOps)
        {
            if (op.Kind == FileOpKind.Delete)
            {
                if (File.Exists(op.FullPath)) File.Delete(op.FullPath);
            }
            else
            {
                var dir = Path.GetDirectoryName(op.FullPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(op.FullPath, op.Content, new UTF8Encoding(op.HasBom));
            }
        }
    }
    else
    {
        foreach (var (path, chunk, _) in validDiffPatches)
        {
            if (!ApplyDiffChunkActual(chunk, repoRoot, out var err))
            {
                RollbackChanges(repoRoot, backups, untrackedBefore);
                throw new InvalidOperationException($"应用 Diff 失败 ({path}): {err}（已自动回滚）");
            }
        }
    }

    if (!opt.NoBuild)
    {
        var sln = FindSolutionFile(repoRoot);
        if (sln is not null)
        {
            WriteLineColor($"\n[Build] dotnet build {Path.GetFileName(sln)} -c {opt.Config}", ConsoleColor.Cyan);
            var buildCode = RunLive("dotnet", ["build", sln, "-c", opt.Config], repoRoot);
            if (buildCode != 0)
            {
                RollbackChanges(repoRoot, backups, untrackedBefore);
                WriteLineColor("\n[FAIL] 编译失败，已自动回滚本次补丁写入（含新建文件），并阻断 commit/push。", ConsoleColor.Red);
                return buildCode;
            }
            WriteLineColor($"[OK] 编译通过 ({opt.Config})。", ConsoleColor.Green);
        }

        if (appliedFiles.Any(f => f.StartsWith("tools/PatchShip/", StringComparison.OrdinalIgnoreCase)))
        {
            var psProj = Path.Combine(repoRoot, "tools", "PatchShip", "PatchShip.csproj");
            if (File.Exists(psProj))
            {
                WriteLineColor($"\n[Build] dotnet build {Path.GetFileName(psProj)} -c {opt.Config}", ConsoleColor.Cyan);
                var psCode = RunLive("dotnet", ["build", psProj, "-c", opt.Config], repoRoot);
                if (psCode != 0)
                {
                    RollbackChanges(repoRoot, backups, untrackedBefore);
                    WriteLineColor("\n[FAIL] PatchShip 编译失败，已自动回滚本次补丁写入。", ConsoleColor.Red);
                    return psCode;
                }
                WriteLineColor("[OK] PatchShip 编译通过（如需更新全局 pship 命令请重新 pack + tool update）。", ConsoleColor.Green);
            }
        }
    }

    var commitFiles = opt.IncludeSkipped
        ? appliedFiles.Concat(skippedFiles).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        : appliedFiles.ToList();

    if (!opt.NoCommit && commitFiles.Count > 0)
    {
        var (_, statusOut, _) = RunCapture("git", ["status", "--porcelain", "--", .. commitFiles], repoRoot);
        if (string.IsNullOrWhiteSpace(statusOut))
        {
            WriteLineColor("[Info] 目标文件相对当前 HEAD 无变动，跳过 commit。", ConsoleColor.DarkYellow);
        }
        else
        {
            var autoMsg = !string.IsNullOrWhiteSpace(subject)
                ? subject!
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

static void PrintMeta(string? subject, string? branch)
{
    if (!string.IsNullOrWhiteSpace(subject))
        WriteLineColor($"  Subject: {subject}", ConsoleColor.DarkGray);
    if (!string.IsNullOrWhiteSpace(branch))
        WriteLineColor($"  Branch:  {branch}", ConsoleColor.DarkGray);
}

static string? FindSolutionFile(string repoRoot)
{
    var slns = Directory.GetFiles(repoRoot, "*.sln*", SearchOption.TopDirectoryOnly)
        .Where(f => f.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
        .ToList();
    if (slns.Count == 0) return null;

    var repoName = Path.GetFileName(repoRoot);
    return slns.FirstOrDefault(s => Path.GetFileNameWithoutExtension(s).Equals(repoName, StringComparison.OrdinalIgnoreCase))
           ?? slns[0];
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

static HashSet<string> GetUntrackedFiles(string repoRoot)
{
    var (_, outStr, _) = RunCapture("git", ["ls-files", "--others", "--exclude-standard"], repoRoot);
    return outStr.Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(l => l.Trim().Replace('\\', '/'))
        .ToHashSet(StringComparer.OrdinalIgnoreCase);
}

static Dictionary<string, byte[]?> CaptureFileBackups(string repoRoot, IEnumerable<string> relPaths)
{
    var backups = new Dictionary<string, byte[]?>(StringComparer.OrdinalIgnoreCase);
    foreach (var rel in relPaths.Distinct(StringComparer.OrdinalIgnoreCase))
    {
        var full = Path.Combine(repoRoot, rel);
        backups[full] = File.Exists(full) ? File.ReadAllBytes(full) : null;
    }
    return backups;
}

static void RollbackChanges(string repoRoot, Dictionary<string, byte[]?> backups, HashSet<string> untrackedBefore)
{
    var untrackedNow = GetUntrackedFiles(repoRoot);
    foreach (var f in untrackedNow.Except(untrackedBefore, StringComparer.OrdinalIgnoreCase))
    {
        var full = Path.Combine(repoRoot, f);
        try { if (File.Exists(full)) File.Delete(full); } catch { }
    }

    foreach (var (full, origBytes) in backups)
    {
        try
        {
            if (origBytes is null)
            {
                if (File.Exists(full)) File.Delete(full);
            }
            else
            {
                var dir = Path.GetDirectoryName(full);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(full, origBytes);
            }
        }
        catch { }
    }
}

static (string? Subject, string? Branch, List<SearchReplaceBlock> Blocks, string? DiffText) ParseInput(string raw)
{
    var lines = NormalizeLf(raw).Split('\n');
    string? subject = null;
    string? branch = null;

    // 仅在真正进入补丁前提取元数据头
    for (int i = 0; i < lines.Length; i++)
    {
        var l = lines[i];
        if (l.StartsWith("diff --git ", StringComparison.Ordinal) ||
            Regex.IsMatch(l, @"^\s*<{5,9}\s*SEARCH"))
        {
            break;
        }
        var sm = Regex.Match(l, @"^\s*(?:\*{0,2})Subject:(?:\*{0,2})\s*(?:\[PATCH[^\]]*\]\s*)?(.+)$", RegexOptions.IgnoreCase);
        if (sm.Success && subject is null) subject = sm.Groups[1].Value.Trim();

        var bm = Regex.Match(l, @"^\s*(?:\*{0,2})Branch:(?:\*{0,2})\s*(.+)$", RegexOptions.IgnoreCase);
        if (bm.Success && branch is null) branch = bm.Groups[1].Value.Trim();
    }

    var srBlocks = ParseSearchReplaceBlocks(lines);
    if (srBlocks.Count > 0)
        return (subject, branch, srBlocks, null);

    // Diff 模式：只清理第0列裸 ``` 围栏，绝不破坏 hunk 内部（带 ' '/'+'/'-' 前缀的）md 代码块
    var diffLines = new List<string>();
    int diffStart = Array.FindIndex(lines, l =>
        l.StartsWith("diff --git ", StringComparison.Ordinal) ||
        l.StartsWith("--- ", StringComparison.Ordinal));

    if (diffStart >= 0)
    {
        for (int i = diffStart; i < lines.Length; i++)
        {
            if (lines[i].StartsWith("```", StringComparison.Ordinal)) continue;
            diffLines.Add(lines[i]);
        }
    }

    var diffText = diffLines.Count > 0 ? string.Join('\n', diffLines).TrimEnd('\n') + "\n" : null;
    return (subject, branch, srBlocks, diffText);
}

static bool IsDirectiveOrBlankLine(string line) =>
    string.IsNullOrWhiteSpace(line) ||
    Regex.IsMatch(line, @"^\s*(?:(?://|#)\s*)?(?:\*{0,2})(?:FILE|NEW_FILE|CREATE_FILE|DELETE_FILE|REMOVE_FILE):(?:\*{0,2})\s*.+$", RegexOptions.IgnoreCase);

static List<SearchReplaceBlock> ParseSearchReplaceBlocks(string[] lines)
{
    var blocks = new List<SearchReplaceBlock>();
    var state = BlockParseState.Idle;
    string? currentFile = null;
    var currentOp = FileOpKind.Modify;
    bool awaitingNewFileFence = false;
    string? bareCandidate = null;
    int searchStartLine = 0;

    var searchLines = new List<string>();
    var replaceLines = new List<string>();
    var fenceLines = new List<string>();

    void ProcessIdleLine(string line, int lineNum, out bool enterSearch, out bool enterFence)
    {
        enterSearch = false;
        enterFence = false;

        if (awaitingNewFileFence && Regex.IsMatch(line, @"^\s*```"))
        {
            fenceLines.Clear();
            awaitingNewFileFence = false;
            enterFence = true;
            return;
        }

        if (Regex.IsMatch(line, @"^\s*```"))
        {
            bareCandidate = null;
            return;
        }

        var searchStart = Regex.Match(line, @"^\s*<{5,9}\s*SEARCH(?:\s+(.+?))?\s*$");
        if (searchStart.Success)
        {
            awaitingNewFileFence = false;
            if (searchStart.Groups[1].Success)
            {
                var inlinePath = CleanPath(searchStart.Groups[1].Value);
                if (IsPlausibleFilePath(inlinePath, allowSpaces: true))
                {
                    currentFile = inlinePath;
                    currentOp = FileOpKind.Modify;
                }
            }
            else if (string.IsNullOrWhiteSpace(currentFile) && !string.IsNullOrWhiteSpace(bareCandidate))
            {
                currentFile = bareCandidate;
                currentOp = FileOpKind.Modify;
            }

            if (string.IsNullOrWhiteSpace(currentFile))
                throw new InvalidOperationException($"第 {lineNum} 行发现 <<<<<<< SEARCH 块，但前面缺少有效的文件路径声明（如 FILE: path/to/file）。");

            searchLines.Clear();
            searchStartLine = lineNum;
            enterSearch = true;
            return;
        }

        var newFileMatch = Regex.Match(line, @"^\s*(?:(?://|#)\s*)?(?:\*{0,2})(?:NEW_FILE|CREATE_FILE):(?:\*{0,2})\s*(.+)$", RegexOptions.IgnoreCase);
        if (newFileMatch.Success)
        {
            currentFile = CleanPath(newFileMatch.Groups[1].Value);
            currentOp = FileOpKind.Create;
            awaitingNewFileFence = true;
            bareCandidate = null;
            return;
        }

        var delFileMatch = Regex.Match(line, @"^\s*(?:(?://|#)\s*)?(?:\*{0,2})(?:DELETE_FILE|REMOVE_FILE):(?:\*{0,2})\s*(.+)$", RegexOptions.IgnoreCase);
        if (delFileMatch.Success)
        {
            var delPath = CleanPath(delFileMatch.Groups[1].Value);
            if (!string.IsNullOrWhiteSpace(delPath))
                blocks.Add(new SearchReplaceBlock(delPath, "", "", FileOpKind.Delete));
            currentFile = null;
            currentOp = FileOpKind.Modify;
            awaitingNewFileFence = false;
            bareCandidate = null;
            return;
        }

        var fileMatch = Regex.Match(line, @"^\s*(?:(?:\/\/|#)\s*FILE:\s*|(?:\*{0,2})FILE:(?:\*{0,2})\s*|(?:\*{3}|#{2,6})\s+)(.+)$", RegexOptions.IgnoreCase);
        if (fileMatch.Success)
        {
            var cand = CleanPath(fileMatch.Groups[1].Value);
            if (IsPlausibleFilePath(cand, allowSpaces: true))
            {
                currentFile = cand;
                currentOp = FileOpKind.Modify;
                awaitingNewFileFence = false;
                bareCandidate = null;
            }
            return;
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
            awaitingNewFileFence = false;
            var cand = CleanPath(trimmed);
            bareCandidate = IsPlausibleFilePath(cand, allowSpaces: false) ? cand : null;
        }
    }

    for (int i = 0; i < lines.Length; i++)
    {
        var line = lines[i];
        int lineNum = i + 1;

        switch (state)
        {
            case BlockParseState.Idle:
            {
                ProcessIdleLine(line, lineNum, out bool enterSearch, out bool enterFence);
                if (enterSearch) state = BlockParseState.InSearch;
                else if (enterFence) state = BlockParseState.InNewFileFence;
                break;
            }

            case BlockParseState.InNewFileFence:
                if (Regex.IsMatch(line, @"^\s*```\s*$"))
                {
                    if (fenceLines.Any(l => Regex.IsMatch(l, @"^\s*<{5,9}\s*SEARCH")) &&
                        fenceLines.Any(l => Regex.IsMatch(l, @"^\s*>{5,9}\s*REPLACE\s*$")))
                    {
                        var inner = ParseSearchReplaceBlocks([$"NEW_FILE: {currentFile}", .. fenceLines]);
                        blocks.AddRange(inner);
                    }
                    else if (!string.IsNullOrWhiteSpace(currentFile))
                    {
                        blocks.Add(new SearchReplaceBlock(currentFile, "", string.Join('\n', fenceLines), FileOpKind.Create));
                    }
                    currentOp = FileOpKind.Modify;
                    bareCandidate = null;
                    state = BlockParseState.Idle;
                }
                else
                {
                    fenceLines.Add(line);
                }
                break;

            case BlockParseState.InSearch:
                if (Regex.IsMatch(line, @"^\s*={5,9}\s*$"))
                {
                    replaceLines.Clear();
                    state = BlockParseState.InReplace;
                }
                else if (Regex.IsMatch(line, @"^\s*<{5,9}\s*SEARCH(?:\s+.+?)?\s*$") &&
                         searchLines.All(IsDirectiveOrBlankLine))
                {
                    WriteLineColor($"  [Heal] 自动忽略第 {searchStartLine} 行多余的 <<<<<<< SEARCH 标记。", ConsoleColor.Yellow);
                    var replay = searchLines.ToArray();
                    searchLines.Clear();
                    state = BlockParseState.Idle;
                    foreach (var rl in replay)
                    {
                        ProcessIdleLine(rl, searchStartLine, out _, out _);
                    }
                    i--; // 在 Idle 状态下重新处理当前行
                }
                else
                {
                    searchLines.Add(line);
                }
                break;

            case BlockParseState.InReplace:
                if (Regex.IsMatch(line, @"^\s*>{5,9}\s*REPLACE\s*$"))
                {
                    blocks.Add(new SearchReplaceBlock(
                        currentFile!,
                        string.Join('\n', searchLines),
                        string.Join('\n', replaceLines),
                        currentOp));
                    currentOp = FileOpKind.Modify;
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

    if (state != BlockParseState.Idle)
        throw new InvalidOperationException($"检测到未闭合的 SEARCH/REPLACE 或代码块（起始于第 {searchStartLine} 行，输出可能被截断）。");

    return blocks;
}

static bool HasLazyPlaceholder(string text, out string matchedLine)
{
    foreach (var line in NormalizeLf(text).Split('\n'))
    {
        if (Regex.IsMatch(line,
            @"^\s*(?://|#|/\*|<!--)\s*(?:\.{3,}\s*(?:\*/|-->)?$|\.{0,3}\s*(?:existing\s+code|unchanged|rest\s+of\s+(?:the\s+)?(?:file|code)|omitted|省略|其余(?:代码)?(?:保持)?不变|此处省略|代码略).*$)",
            RegexOptions.IgnoreCase))
        {
            matchedLine = line;
            return true;
        }
    }
    matchedLine = "";
    return false;
}

static bool IsPlausibleFilePath(string path, bool allowSpaces = true)
{
    if (string.IsNullOrWhiteSpace(path) || path.Length > 260) return false;
    if (path.IndexOfAny(['。', '，', '！', '？', '：', '；', '（', '）', '<', '>', '|', '?', '*']) >= 0) return false;
    if (!allowSpaces && (path.Contains(' ') || path.Any(c => c > 0x7F))) return false;
    if (path.Contains(' ') && !path.Contains('/')) return false;
    return path.Contains('/') || path.Contains('.') ||
           path.Equals("Dockerfile", StringComparison.OrdinalIgnoreCase) ||
           path.Equals("Makefile", StringComparison.OrdinalIgnoreCase);
}

static string CleanPath(string raw)
{
    var p = raw.Trim();
    p = p.Trim('`', '*', '"', '\'', ' ');
    p = p.Trim('`', '*', '"', '\'', ' ');
    if (p.EndsWith(':') && p.Length > 2) p = p[..^1].Trim();
    if (p.StartsWith("a/", StringComparison.Ordinal) || p.StartsWith("b/", StringComparison.Ordinal) ||
        p.StartsWith("a\\", StringComparison.Ordinal) || p.StartsWith("b\\", StringComparison.Ordinal))
        p = p[2..];
    return p.Replace('\\', '/');
}

static string NormalizeAndValidateRepoPath(string repoRoot, string rawPath)
{
    var cleaned = CleanPath(rawPath).TrimStart('/');
    if (string.IsNullOrWhiteSpace(cleaned))
        throw new InvalidOperationException($"无效的空路径: '{rawPath}'");

    var rootFull = Path.GetFullPath(repoRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                   + Path.DirectorySeparatorChar;
    var targetFull = Path.GetFullPath(Path.Combine(repoRoot, cleaned));

    var cmp = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    if (!targetFull.StartsWith(rootFull, cmp))
        throw new InvalidOperationException($"安全拦截：路径越界仓库根目录 -> '{rawPath}'");

    return Path.GetRelativePath(repoRoot, targetFull).Replace('\\', '/');
}

static SearchMatchResult ApplySingleSearchReplace(string source, string search, string replace)
{
    string normSource = NormalizeLf(source);
    string normSearch = NormalizeLf(search);
    string normReplace = NormalizeLf(replace);

    // 1. 精确匹配 + 唯一性校验
    int exactIdx = normSource.IndexOf(normSearch, StringComparison.Ordinal);
    if (exactIdx >= 0)
    {
        if (normSource.IndexOf(normSearch, exactIdx + 1, StringComparison.Ordinal) >= 0)
            return new(MatchStatus.Failed, source, "在目标文件中找到多处完全相同的 SEARCH 匹配，请补充更多上下文");

        var result = string.Concat(normSource.AsSpan(0, exactIdx), normReplace, normSource.AsSpan(exactIdx + normSearch.Length));
        return new(MatchStatus.Matched, RestoreLineEndings(result, source), "");
    }

    // 2. 行尾空白忽略匹配 + 唯一性校验
    var trimEndMatch = FindLineNormalizedMatch(normSource, normSearch, trimStartAlso: false);
    if (trimEndMatch.MatchCount > 1)
        return new(MatchStatus.Failed, source, $"在目标文件中找到 {trimEndMatch.MatchCount} 处模糊匹配，请补充更多上下文");
    if (trimEndMatch.MatchCount == 1)
    {
        var result = string.Concat(normSource.AsSpan(0, trimEndMatch.Index), normReplace, normSource.AsSpan(trimEndMatch.Index + trimEndMatch.Length));
        return new(MatchStatus.Matched, RestoreLineEndings(result, source), "");
    }

    // 3. 缩进自适应匹配（忽略行首缩进差异，按原文件缩进平移 REPLACE）
    var indentMatch = FindLineNormalizedMatch(normSource, normSearch, trimStartAlso: true);
    if (indentMatch.MatchCount > 1)
        return new(MatchStatus.Failed, source, $"在目标文件中找到 {indentMatch.MatchCount} 处缩进忽略匹配，请补充更多上下文");
    if (indentMatch.MatchCount == 1)
    {
        var adjustedReplace = ReindentReplace(normReplace, normSearch, indentMatch.MatchedSlice);
        var result = string.Concat(normSource.AsSpan(0, indentMatch.Index), adjustedReplace, normSource.AsSpan(indentMatch.Index + indentMatch.Length));
        return new(MatchStatus.Matched, RestoreLineEndings(result, source), "");
    }

    // 4. 所有匹配均失败后，才谨慎判断是否已应用（严防删行子集或短行误判跳过）
    var nonEmptyMatch = FindNonEmptyLineMatch(normSource, normSearch);
    if (nonEmptyMatch.MatchCount == 1)
    {
        var adjustedReplace = ReindentReplace(normReplace, normSearch, nonEmptyMatch.MatchedSlice);
        var result = string.Concat(normSource.AsSpan(0, nonEmptyMatch.Index), adjustedReplace, normSource.AsSpan(nonEmptyMatch.Index + nonEmptyMatch.Length));
        return new(MatchStatus.Matched, RestoreLineEndings(result, source), "");
    }

    // 5. 所有匹配均失败后，才谨慎判断是否已应用（严防删行子集或短行误判跳过）
    if (IsSafelyAlreadyApplied(normSource, normSearch, normReplace))
        return new(MatchStatus.AlreadyApplied, source, "");

    var hint = BuildClosestMatchHint(normSource, normSearch);
    return new(MatchStatus.Failed, source, $"未在目标文件中找到 SEARCH 指定的代码片段{hint}");
}

static (int MatchCount, int Index, int Length, string MatchedSlice) FindNonEmptyLineMatch(string source, string search)
{
    var sNonEmpty = search.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToArray();
    if (sNonEmpty.Length < 2) return (0, -1, 0, "");

    var srcLines = source.Split('\n');
    var srcNonEmpty = new List<(int OrigLineIdx, string Trimmed)>(srcLines.Length);
    for (int i = 0; i < srcLines.Length; i++)
    {
        var t = srcLines[i].Trim();
        if (t.Length > 0) srcNonEmpty.Add((i, t));
    }

    int matchCount = 0, firstIdx = -1, firstLen = 0;
    string firstSlice = "";

    for (int i = 0; i <= srcNonEmpty.Count - sNonEmpty.Length; i++)
    {
        bool ok = true;
        for (int j = 0; j < sNonEmpty.Length; j++)
        {
            if (!string.Equals(srcNonEmpty[i + j].Trimmed, sNonEmpty[j], StringComparison.Ordinal))
            {
                ok = false;
                break;
            }
        }
        if (!ok) continue;

        matchCount++;
        if (matchCount == 1)
        {
            int startLine = srcNonEmpty[i].OrigLineIdx;
            int endLine = srcNonEmpty[i + sNonEmpty.Length - 1].OrigLineIdx;
            int charIndex = 0;
            for (int k = 0; k < startLine; k++) charIndex += srcLines[k].Length + 1;
            int length = 0;
            for (int k = startLine; k <= endLine; k++)
            {
                length += srcLines[k].Length;
                if (k < endLine) length += 1;
            }
            firstIdx = charIndex;
            firstLen = length;
            firstSlice = source.Substring(charIndex, length);
        }
        if (matchCount > 1) break;
    }

    return (matchCount, firstIdx, firstLen, firstSlice);
}

static string BuildClosestMatchHint(string normSource, string normSearch)
{
    var anchor = normSearch.Split('\n')
        .Select(l => l.Trim())
        .Where(l => l.Length >= 8)
        .OrderByDescending(l => l.Length)
        .FirstOrDefault();
    if (string.IsNullOrEmpty(anchor)) return "";

    var srcLines = normSource.Split('\n');
    for (int i = 0; i < srcLines.Length; i++)
    {
        if (srcLines[i].Contains(anchor, StringComparison.Ordinal))
            return $"（锚点 \"{anchor[..Math.Min(40, anchor.Length)]}\" 在第 {i + 1} 行附近，其余上下文存在差异）";
    }

    string prefix = anchor[..Math.Min(20, anchor.Length)];
    for (int i = 0; i < srcLines.Length; i++)
    {
        if (srcLines[i].TrimStart().StartsWith(prefix, StringComparison.Ordinal))
            return $"（最接近第 {i + 1} 行: \"{srcLines[i].Trim()[..Math.Min(60, srcLines[i].Trim().Length)]}\"）";
    }
    return "";
}

static bool IsSafelyAlreadyApplied(string normSource, string normSearch, string normReplace)
{
    var trimmedReplace = normReplace.Trim();
    if (string.IsNullOrWhiteSpace(trimmedReplace)) return false;

    // 如果 REPLACE 是 SEARCH 的子集（例如删除某几行），绝不能仅凭文件包含 REPLACE 就跳过
    if (normSearch.Contains(trimmedReplace, StringComparison.Ordinal)) return false;

    int lineCount = trimmedReplace.Split('\n').Length;
    if (lineCount < 2 && trimmedReplace.Length < 40) return false;

    if (normSource.Contains(trimmedReplace, StringComparison.Ordinal)) return true;

    var trimmedCheck = FindLineNormalizedMatch(normSource, normReplace, trimStartAlso: true);
    return trimmedCheck.MatchCount == 1;
}

static (int MatchCount, int Index, int Length, string MatchedSlice) FindLineNormalizedMatch(
    string source, string search, bool trimStartAlso)
{
    var sLines = search.Split('\n');
    if (sLines.Length == 0 || string.IsNullOrWhiteSpace(search)) return (0, -1, 0, "");

    string Norm(string l) => trimStartAlso ? l.Trim() : l.TrimEnd();
    var sNorm = sLines.Select(Norm).ToArray();
    var srcLines = source.Split('\n');
    var srcNorm = srcLines.Select(Norm).ToArray();

    int matchCount = 0;
    int firstIdx = -1;
    int firstLen = 0;
    string firstSlice = "";

    for (int i = 0; i <= srcNorm.Length - sNorm.Length; i++)
    {
        bool match = true;
        for (int j = 0; j < sNorm.Length; j++)
        {
            if (!string.Equals(srcNorm[i + j], sNorm[j], StringComparison.Ordinal))
            {
                match = false;
                break;
            }
        }

        if (match)
        {
            matchCount++;
            if (matchCount == 1)
            {
                int charIndex = 0;
                for (int k = 0; k < i; k++) charIndex += srcLines[k].Length + 1;
                int length = 0;
                for (int k = 0; k < sNorm.Length; k++)
                {
                    length += srcLines[i + k].Length;
                    if (k < sNorm.Length - 1) length += 1;
                }
                firstIdx = charIndex;
                firstLen = length;
                firstSlice = source.Substring(charIndex, length);
            }
            if (matchCount > 1) break;
        }
    }

    return (matchCount, firstIdx, firstLen, firstSlice);
}

static string ReindentReplace(string normReplace, string normSearch, string matchedSourceSlice)
{
    if (string.IsNullOrEmpty(normReplace)) return normReplace;

    var searchLines = normSearch.Split('\n');
    var srcLines = matchedSourceSlice.Split('\n');

    string searchBaseIndent = "";
    string srcBaseIndent = "";
    for (int i = 0; i < searchLines.Length && i < srcLines.Length; i++)
    {
        if (!string.IsNullOrWhiteSpace(searchLines[i]))
        {
            searchBaseIndent = GetLeadingWhitespace(searchLines[i]);
            srcBaseIndent = GetLeadingWhitespace(srcLines[i]);
            break;
        }
    }

    if (searchBaseIndent == srcBaseIndent) return normReplace;

    var rLines = normReplace.Split('\n');
    int dedentDelta = (searchBaseIndent.Length > srcBaseIndent.Length &&
                       searchBaseIndent.All(c => c == ' ') &&
                       srcBaseIndent.All(c => c == ' '))
        ? searchBaseIndent.Length - srcBaseIndent.Length
        : 0;
    for (int i = 0; i < rLines.Length; i++)
    {
        if (string.IsNullOrWhiteSpace(rLines[i]))
        {
            rLines[i] = "";
            continue;
        }
        if (rLines[i].StartsWith(searchBaseIndent, StringComparison.Ordinal))
            rLines[i] = srcBaseIndent + rLines[i][searchBaseIndent.Length..];
        else if (dedentDelta > 0)
        {
            int leadSpaces = 0;
            while (leadSpaces < rLines[i].Length && rLines[i][leadSpaces] == ' ') leadSpaces++;
            int trim = Math.Min(dedentDelta, leadSpaces);
            rLines[i] = rLines[i][trim..];
        }
    }
    return string.Join('\n', rLines);
}

static string GetLeadingWhitespace(string line)
{
    int i = 0;
    while (i < line.Length && (line[i] == ' ' || line[i] == '\t')) i++;
    return line[..i];
}

static string NormalizeLf(string text) => text.Replace("\r\n", "\n").Replace("\r", "\n");

static string RestoreLineEndings(string text, string sample)
{
    bool usesCrLf = sample.Contains("\r\n", StringComparison.Ordinal);
    return usesCrLf ? text.Replace("\r\n", "\n").Replace("\n", "\r\n") : text.Replace("\r\n", "\n");
}

static (string Content, bool HasBom) ReadTextPreserveBom(string fullPath)
{
    var bytes = File.ReadAllBytes(fullPath);
    bool hasBom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
    var content = hasBom
        ? Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3)
        : new UTF8Encoding(false).GetString(bytes);
    return (content, hasBom);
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
        .Where(b => b.Contains("\n@@ ", StringComparison.Ordinal) ||
                    b.Contains("\nnew file mode ", StringComparison.Ordinal) ||
                    b.Contains("\ndeleted file mode ", StringComparison.Ordinal) ||
                    b.Contains("\nrename from ", StringComparison.Ordinal))
        .ToList();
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
            return CleanPath(l[4..]);
    }
    foreach (var l in lines)
    {
        if (l.StartsWith("--- ", StringComparison.Ordinal) && !l.StartsWith("--- /dev/null", StringComparison.Ordinal))
            return CleanPath(l[4..]);
    }
    foreach (var l in lines)
    {
        if (l.StartsWith("rename to ", StringComparison.Ordinal))
            return CleanPath(l["rename to ".Length..]);
    }
    return null;
}

static ChunkApplyResult CheckDiffChunk(string chunkText, string repoRoot)
{
    var tmp = Path.Combine(Path.GetTempPath(), $"pship_{Guid.NewGuid():N}.patch");
    try
    {
        File.WriteAllText(tmp, chunkText, new UTF8Encoding(false));
        string[] baseFlags = ["--recount", "--ignore-whitespace", "--whitespace=nowarn"];
        string[] c1Flags = ["--recount", "--ignore-whitespace", "--whitespace=nowarn", "-C1"];

        var (okChk, _, okErr) = RunCapture("git", ["apply", "--check", .. baseFlags, tmp], repoRoot);
        if (okChk == 0) return new(ChunkStatus.Applied, false, "");

        var (revChk, _, _) = RunCapture("git", ["apply", "-R", "--check", .. baseFlags, tmp], repoRoot);
        if (revChk == 0) return new(ChunkStatus.Skipped, false, "");

        var (c1Chk, _, c1Err) = RunCapture("git", ["apply", "--check", .. c1Flags, tmp], repoRoot);
        if (c1Chk == 0) return new(ChunkStatus.Applied, true, "");

        return new(ChunkStatus.Failed, false, string.IsNullOrWhiteSpace(c1Err) ? okErr.Trim() : c1Err.Trim());
    }
    finally
    {
        try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
    }
}

static bool ApplyDiffChunkActual(string chunkText, string repoRoot, out string error)
{
    var tmp = Path.Combine(Path.GetTempPath(), $"pship_{Guid.NewGuid():N}.patch");
    try
    {
        File.WriteAllText(tmp, chunkText, new UTF8Encoding(false));
        string[] baseFlags = ["--recount", "--ignore-whitespace", "--whitespace=nowarn"];
        string[] c1Flags = ["--recount", "--ignore-whitespace", "--whitespace=nowarn", "-C1"];

        var (okChk, _, _) = RunCapture("git", ["apply", "--check", .. baseFlags, tmp], repoRoot);
        if (okChk == 0)
        {
            var (code, _, err) = RunCapture("git", ["apply", .. baseFlags, tmp], repoRoot);
            error = err.Trim();
            return code == 0;
        }

        var (c1Code, _, c1Err) = RunCapture("git", ["apply", .. c1Flags, tmp], repoRoot);
        error = c1Err.Trim();
        return c1Code == 0;
    }
    finally
    {
        try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
    }
}

static string ReadClipboardText()
{
    if (!OperatingSystem.IsWindows())
        throw new PlatformNotSupportedException("非 Windows 环境请传 -f <文件> 或 -f - (stdin)。");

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
            case "--allow-placeholders": o.AllowPlaceholders = true; break;
            default: throw new ArgumentException($"未知参数: {args[i]}");
        }
    }
    return o;
}

static void PrintHelp()
{
    Console.WriteLine("""
        PatchShip (pship) - 先校验后落盘 + 缩进自适应 + 偷懒占位符拦截 + 编译失败全回滚

        用法:
          pship                       读取剪贴板补丁 -> 全量校验 -> pre-commit -> 落盘 -> 编译 -> 提交
          pship -f <file|->           从文件或 stdin 读取补丁
          pship -p                    推送远程并创建/更新 GitHub PR（请求 @copilot 评审）
          pship --dry-run             仅校验匹配情况，不触碰分支、不提交、不写文件
          pship --no-pre-commit       跳过改动前自动快照提交
          pship --no-build            跳过 dotnet build 验证
          pship --no-commit           只改文件不自动提交
          pship --include-skipped     把已包含改动的文件也一并纳入 commit
          pship --allow-placeholders  允许代码块中包含 "// ... existing code ..." 类占位符
          pship -m "msg"              覆盖提交信息
          pship -b branch             指定目标分支
        """);
}

enum BlockParseState { Idle, InSearch, InReplace, InNewFileFence }
enum FileOpKind { Modify, Create, Delete }
enum MatchStatus { Matched, AlreadyApplied, Failed }
enum ChunkStatus { Applied, Skipped, Failed }

sealed record SearchReplaceBlock(string RelativePath, string SearchText, string ReplaceText, FileOpKind Op);
sealed record PendingFileOp(string RelPath, string FullPath, FileOpKind Kind, string Content, bool HasBom, bool IsNewFile);
sealed record SearchMatchResult(MatchStatus Status, string NewContent, string Error);
sealed record ChunkApplyResult(ChunkStatus Status, bool ReducedContext, string Error);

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
    public bool AllowPlaceholders;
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