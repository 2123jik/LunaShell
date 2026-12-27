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
    if (opt.ShowSpec)
    {
        PrintSpec();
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

    var doc = ParsePshipDocument(raw);
    var failedItems = new List<(string File, string Detail)>();
    var normalizedOps = new List<PatchOp>();

    var writeFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var deleteFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var editFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    foreach (var op in doc.Ops)
    {
        string rel = NormalizeAndValidateRepoPath(repoRoot, op.RelativePath, op.LineNumber);
        var norm = op with { RelativePath = rel };

        switch (op.Kind)
        {
            case OpKind.Write:
                if (!writeFiles.Add(rel))
                    failedItems.Add((rel, $"第 {op.LineNumber} 行: 同一补丁中重复写文件 <pship-write>"));
                if (editFiles.Contains(rel) || deleteFiles.Contains(rel))
                    failedItems.Add((rel, $"第 {op.LineNumber} 行: 同一文件不能混用 <pship-write> 与 <pship-edit>/<pship-delete>"));
                break;

            case OpKind.Delete:
                if (!deleteFiles.Add(rel))
                    failedItems.Add((rel, $"第 {op.LineNumber} 行: 同一补丁中重复删除 <pship-delete>"));
                if (writeFiles.Contains(rel) || editFiles.Contains(rel))
                    failedItems.Add((rel, $"第 {op.LineNumber} 行: 同一文件不能混用 <pship-delete> 与 <pship-write>/<pship-edit>"));
                break;

            case OpKind.Edit:
                editFiles.Add(rel);
                if (writeFiles.Contains(rel) || deleteFiles.Contains(rel))
                    failedItems.Add((rel, $"第 {op.LineNumber} 行: 同一文件不能混用 <pship-edit> 与 <pship-write>/<pship-delete>"));
                break;
        }

        if (!opt.AllowPlaceholders && op.Kind != OpKind.Delete && HasLazyPlaceholder(op.ReplaceText, out var badLine))
            failedItems.Add((rel, $"第 {op.LineNumber} 行: 检测到省略占位符 \"{badLine.Trim()}\"（禁止省略代码）"));

        normalizedOps.Add(norm);
    }

    var groups = normalizedOps.GroupBy(o => o.RelativePath, StringComparer.OrdinalIgnoreCase).ToList();
    WriteLineColor("[PatchShip 2.0] 标准 <pship-*> 协议（跨平台·原子校验·唯一匹配·快照回滚）", ConsoleColor.Cyan);
    if (!string.IsNullOrWhiteSpace(doc.Subject))
        WriteLineColor($"  Subject: {doc.Subject}", ConsoleColor.DarkGray);
    if (!string.IsNullOrWhiteSpace(doc.Branch))
        WriteLineColor($"  Branch:  {doc.Branch}", ConsoleColor.DarkGray);
    WriteLineColor($"  涉及文件 ({groups.Count}):", ConsoleColor.DarkGray);

    var pendingWrites = new List<PendingWrite>();
    var unchangedFiles = new List<string>();

    if (failedItems.Count == 0)
    {
        foreach (var group in groups)
        {
            string rel = group.Key;
            string full = Path.Combine(repoRoot, rel);
            bool exists = File.Exists(full);
            var first = group.First();

            if (first.Kind == OpKind.Delete)
            {
                if (!exists)
                {
                    unchangedFiles.Add(rel);
                    WriteLineColor($"  [SKIP]   {rel} (文件已不存在)", ConsoleColor.DarkYellow);
                }
                else
                {
                    pendingWrites.Add(new PendingWrite(rel, full, OpKind.Delete, "", false));
                    WriteLineColor($"  [OK]     {rel} (DELETE)", ConsoleColor.Green);
                }
                continue;
            }

            if (first.Kind == OpKind.Write)
            {
                var (oldContent, oldBom) = exists ? ReadTextPreserveBom(full) : ("", false);
                string newContent = exists
                    ? RestoreLineEndings(NormalizeLf(first.ReplaceText), oldContent)
                    : NormalizeLf(first.ReplaceText).Replace("\n", Environment.NewLine);

                if (exists && oldContent == newContent)
                {
                    unchangedFiles.Add(rel);
                    WriteLineColor($"  [SKIP]   {rel} (内容无变化)", ConsoleColor.DarkYellow);
                }
                else
                {
                    pendingWrites.Add(new PendingWrite(rel, full, OpKind.Write, newContent, exists && oldBom));
                    WriteLineColor($"  [OK]     {rel} ({(exists ? "OVERWRITE" : "CREATE")})", ConsoleColor.Green);
                }
                continue;
            }

            if (!exists)
            {
                failedItems.Add((rel, $"第 {first.LineNumber} 行: 文件不存在（新建请用 <pship-write path=\"{rel}\">）"));
                WriteLineColor($"  [FAIL]   {rel}", ConsoleColor.Red);
                continue;
            }

            var (content, hasBom) = ReadTextPreserveBom(full);
            int editCount = 0;
            bool fileFailed = false;
            foreach (var op in group)
            {
                editCount++;
                var (ok, next, err) = ApplySearchReplace(content, op.SearchText, op.ReplaceText);
                if (!ok)
                {
                    failedItems.Add((rel, $"第 {op.LineNumber} 行 (第 {editCount} 处修改): {err}"));
                    fileFailed = true;
                    break;
                }
                content = next;
            }

            if (fileFailed)
            {
                WriteLineColor($"  [FAIL]   {rel}", ConsoleColor.Red);
            }
            else
            {
                pendingWrites.Add(new PendingWrite(rel, full, OpKind.Edit, content, hasBom));
                WriteLineColor($"  [OK]     {rel} (EDIT x{editCount})", ConsoleColor.Green);
            }
        }
    }

    if (failedItems.Count > 0)
    {
        Console.WriteLine();
        WriteLineColor($"[FAIL] 有 {failedItems.Count} 处校验未通过（工作区与分支未被修改）：", ConsoleColor.Red);
        foreach (var (file, detail) in failedItems)
            WriteLineColor($"  - {file}: {detail}", ConsoleColor.Yellow);
        WriteLineColor("  提示: 运行 `pship --spec` 获取标准输出协议。", ConsoleColor.DarkGray);
        return 1;
    }

    if (opt.DryRun)
    {
        WriteLineColor($"\n[OK] Dry-run 通过：待写入 {pendingWrites.Count} 个，跳过 {unchangedFiles.Count} 个。", ConsoleColor.Green);
        return 0;
    }

    if (pendingWrites.Count == 0)
    {
        WriteLineColor("\n[INFO] 所有文件均无需修改。", ConsoleColor.DarkYellow);
        return 0;
    }

    if (!opt.NoPreCommit)
        AutoCommitBeforePatch(repoRoot);

    var (_, curBranchOut, _) = RunCapture("git", ["branch", "--show-current"], repoRoot);
    var curBranch = curBranchOut.Trim();
    string? targetBranch = opt.Branch ?? doc.Branch;
    if (targetBranch is null && opt.CreatePr && curBranch is "" or "main" or "master")
        targetBranch = $"patch/{DateTime.Now:yyyyMMdd-HHmmss}";

    if (!string.IsNullOrWhiteSpace(targetBranch) && !targetBranch.Equals(curBranch, StringComparison.Ordinal))
    {
        var (swCode, _, _) = RunCapture("git", ["show-ref", "--verify", "--quiet", $"refs/heads/{targetBranch}"], repoRoot);
        var switchArgs = swCode == 0 ? new[] { "switch", targetBranch } : new[] { "switch", "-c", targetBranch };
        if (RunLive("git", switchArgs, repoRoot) != 0)
            throw new InvalidOperationException($"切换分支失败: {targetBranch}");
    }

    var appliedFiles = pendingWrites.Select(w => w.RelPath).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    var untrackedBefore = GetUntrackedFiles(repoRoot);
    var backups = CaptureFileBackups(repoRoot, appliedFiles);

    foreach (var w in pendingWrites)
    {
        if (w.Kind == OpKind.Delete)
        {
            if (File.Exists(w.FullPath)) File.Delete(w.FullPath);
        }
        else
        {
            var dir = Path.GetDirectoryName(w.FullPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(w.FullPath, w.Content, new UTF8Encoding(w.HasBom));
        }
    }

    int buildExitCode = 0;
    if (!opt.NoBuild)
    {
        var sln = FindSolutionFile(repoRoot);
        if (sln is not null)
        {
            WriteLineColor($"\n[Build] dotnet build {Path.GetFileName(sln)} -c {opt.Config}", ConsoleColor.Cyan);
            var buildCode = RunLive("dotnet", ["build", sln, "-c", opt.Config], repoRoot);
            if (buildCode != 0)
            {
                if (opt.RollbackOnFail)
                {
                    RollbackChanges(repoRoot, backups, untrackedBefore);
                    WriteLineColor("\n[FAIL] 编译失败，已按字节快照无损回滚（--rollback），并阻断 commit/push。", ConsoleColor.Red);
                    return buildCode;
                }
                buildExitCode = buildCode;
                WriteLineColor("\n[WARN] 编译失败，保留改动并提交为 wip（已阻断 push/PR，随时可用 git reset --hard HEAD~1 回退）。", ConsoleColor.Yellow);
            }
            else
            {
                WriteLineColor($"[OK] 编译通过 ({opt.Config})。", ConsoleColor.Green);
            }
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
                    if (opt.RollbackOnFail)
                    {
                        RollbackChanges(repoRoot, backups, untrackedBefore);
                        WriteLineColor("\n[FAIL] PatchShip 编译失败，已按字节快照无损回滚（--rollback）。", ConsoleColor.Red);
                        return psCode;
                    }
                    if (buildExitCode == 0) buildExitCode = psCode;
                    WriteLineColor("\n[WARN] PatchShip 编译失败，保留改动并提交为 wip。", ConsoleColor.Yellow);
                }
                else
                {
                    WriteLineColor("[OK] PatchShip 编译通过（更新全局命令请重新 pack + tool update）。", ConsoleColor.Green);
                }
            }
        }
    }

    if (!opt.NoCommit && appliedFiles.Count > 0)
    {
        var (_, statusOut, _) = RunCapture("git", ["status", "--porcelain", "--", .. appliedFiles], repoRoot);
        if (string.IsNullOrWhiteSpace(statusOut))
        {
            WriteLineColor("[Info] 目标文件相对当前 HEAD 无变动，跳过 commit。", ConsoleColor.DarkYellow);
        }
        else
        {
            var autoMsg = !string.IsNullOrWhiteSpace(doc.Subject)
                ? doc.Subject!
                : (appliedFiles.Count == 1
                    ? $"chore: update {Path.GetFileName(appliedFiles[0])}"
                    : $"chore: update {Path.GetFileName(appliedFiles[0])} (+{appliedFiles.Count - 1} files)");
            var commitMsg = opt.Message ?? autoMsg;
            if (buildExitCode != 0 && !commitMsg.StartsWith("wip", StringComparison.OrdinalIgnoreCase))
                commitMsg = $"wip: {commitMsg} [build failed]";
            if (RunLive("git", ["add", "-A", "--", .. appliedFiles], repoRoot) != 0)
                throw new InvalidOperationException("git add 失败。");
            if (RunLive("git", ["commit", "-m", commitMsg, "--", .. appliedFiles], repoRoot) != 0)
                throw new InvalidOperationException("git commit 失败。");
            WriteLineColor($"[OK] 已提交 ({appliedFiles.Count} 文件): {commitMsg}", buildExitCode == 0 ? ConsoleColor.Green : ConsoleColor.Yellow);
        }
    }

    if (buildExitCode != 0)
        return buildExitCode;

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
            RunLive("gh", ["pr", "edit", "--add-reviewer", "@copilot"], repoRoot);
            if (!string.IsNullOrWhiteSpace(prOut)) Console.WriteLine(prOut.Trim());
        }
        else if (RunLive("gh", ["pr", "create", "--fill", "--reviewer", "@copilot"], repoRoot) != 0)
        {
            RunLive("gh", ["pr", "create", "--fill"], repoRoot);
        }
    }

    WriteLineColor("\n[DONE] 全部完成！", ConsoleColor.Green);
    return 0;
}

static PatchDoc ParsePshipDocument(string raw)
{
    var lines = NormalizeLf(raw).Split('\n');
    const string P = "pship";

    var rxSubject = new Regex($@"^<{P}-subject>(.*)</{P}-subject>$", RegexOptions.Compiled);
    var rxBranch = new Regex($@"^<{P}-branch>(.*)</{P}-branch>$", RegexOptions.Compiled);
    var rxWriteOpen = new Regex($@"^<{P}-write\s+path=""([^""]+)""\s*>$", RegexOptions.Compiled);
    var rxWriteClose = $"</{P}-write>";
    var rxEditOpen = new Regex($@"^<{P}-edit\s+path=""([^""]+)""\s*>$", RegexOptions.Compiled);
    var rxEditClose = $"</{P}-edit>";
    var rxSearchOpen = $"<{P}-search>";
    var rxSearchClose = $"</{P}-search>";
    var rxReplaceOpen = $"<{P}-replace>";
    var rxReplaceClose = $"</{P}-replace>";
    var rxDelete = new Regex($@"^<{P}-delete\s+path=""([^""]+)""\s*(?:/>|>\s*</{P}-delete>)$", RegexOptions.Compiled);

    var state = ParseState.Idle;
    string? subject = null;
    string? branch = null;
    var ops = new List<PatchOp>();

    string curFile = "";
    int curStartLine = 0;
    int curEditPairs = 0;
    var bufA = new List<string>();
    var bufB = new List<string>();

    for (int i = 0; i < lines.Length; i++)
    {
        string line = lines[i];
        string trimmed = line.Trim();
        int ln = i + 1;

        switch (state)
        {
            case ParseState.Idle:
            {
                if (rxSubject.Match(trimmed) is { Success: true } ms)
                {
                    subject ??= ms.Groups[1].Value.Trim();
                }
                else if (rxBranch.Match(trimmed) is { Success: true } mb)
                {
                    branch ??= mb.Groups[1].Value.Trim();
                }
                else if (rxWriteOpen.Match(trimmed) is { Success: true } mw)
                {
                    curFile = mw.Groups[1].Value;
                    curStartLine = ln;
                    bufA.Clear();
                    state = ParseState.InWrite;
                }
                else if (rxEditOpen.Match(trimmed) is { Success: true } me)
                {
                    curFile = me.Groups[1].Value;
                    curStartLine = ln;
                    curEditPairs = 0;
                    state = ParseState.InEditExpectSearchOrEnd;
                }
                else if (rxDelete.Match(trimmed) is { Success: true } md)
                {
                    ops.Add(new PatchOp(OpKind.Delete, md.Groups[1].Value, "", "", ln));
                }
                else if (trimmed.StartsWith($"<{P}-", StringComparison.Ordinal) || trimmed.StartsWith($"</{P}-", StringComparison.Ordinal))
                {
                    throw new FormatException($"第 {ln} 行标签格式错误: \"{trimmed}\"（运行 `pship --spec` 查看标准格式）。");
                }
                // 标签外普通散文/外层 Markdown 围栏直接忽略，整条回复可原样复制
                break;
            }

            case ParseState.InWrite:
                if (trimmed == rxWriteClose)
                {
                    ops.Add(new PatchOp(OpKind.Write, curFile, "", string.Join('\n', bufA), curStartLine));
                    state = ParseState.Idle;
                }
                else
                {
                    bufA.Add(line);
                }
                break;

            case ParseState.InEditExpectSearchOrEnd:
                if (string.IsNullOrEmpty(trimmed)) continue;
                if (trimmed == rxSearchOpen)
                {
                    bufA.Clear();
                    state = ParseState.InSearch;
                }
                else if (trimmed == rxEditClose)
                {
                    if (curEditPairs == 0)
                        throw new FormatException($"第 {ln} 行错误: <{P}-edit path=\"{curFile}\"> 内没有任何 <{P}-search>/<{P}-replace> 块。");
                    state = ParseState.Idle;
                }
                else
                {
                    throw new FormatException($"第 {ln} 行错误: 在 <{P}-edit path=\"{curFile}\"> 内期望 <{P}-search> 或 {rxEditClose}，实际收到 \"{trimmed}\"。");
                }
                break;

            case ParseState.InSearch:
                if (trimmed == rxSearchClose)
                {
                    if (bufA.Count == 0 || bufA.All(string.IsNullOrWhiteSpace))
                        throw new FormatException($"第 {ln} 行错误: <{P}-search> 块不能为空。");
                    state = ParseState.InEditExpectReplace;
                }
                else if (trimmed == rxSearchOpen || trimmed == rxReplaceOpen || trimmed == rxEditClose ||
                         rxWriteOpen.IsMatch(trimmed) || rxEditOpen.IsMatch(trimmed))
                {
                    throw new FormatException($"第 {ln} 行错误: <{P}-search> 未闭合即遇到 \"{trimmed}\"。");
                }
                else
                {
                    bufA.Add(line);
                }
                break;

            case ParseState.InEditExpectReplace:
                if (string.IsNullOrEmpty(trimmed)) continue;
                if (trimmed == rxReplaceOpen)
                {
                    bufB.Clear();
                    state = ParseState.InReplace;
                }
                else
                {
                    throw new FormatException($"第 {ln} 行错误: {rxSearchClose} 后必须紧跟 {rxReplaceOpen}，实际收到 \"{trimmed}\"。");
                }
                break;

            case ParseState.InReplace:
                if (trimmed == rxReplaceClose)
                {
                    string s = string.Join('\n', bufA);
                    string r = string.Join('\n', bufB);
                    if (s == r)
                        throw new FormatException($"第 {curStartLine} 行错误: {curFile} 的 search 与 replace 内容完全相同。");
                    ops.Add(new PatchOp(OpKind.Edit, curFile, s, r, curStartLine));
                    curEditPairs++;
                    state = ParseState.InEditExpectSearchOrEnd;
                }
                else if (trimmed == rxSearchOpen || trimmed == rxReplaceOpen || trimmed == rxEditClose ||
                         rxWriteOpen.IsMatch(trimmed) || rxEditOpen.IsMatch(trimmed))
                {
                    throw new FormatException($"第 {ln} 行错误: <{P}-replace> 未闭合即遇到 \"{trimmed}\"。");
                }
                else
                {
                    bufB.Add(line);
                }
                break;
        }
    }

    if (state != ParseState.Idle)
        throw new FormatException($"检测到未闭合的 <{P}-*> 标签（状态: {state}，起始于第 {curStartLine} 行，输出可能被截断）。");

    if (ops.Count == 0)
        throw new FormatException($"未检测到任何 <{P}-write> / <{P}-edit> / <{P}-delete> 标签（运行 `pship --spec` 查看标准格式）。");

    return new PatchDoc(subject, branch, ops);
}

static string NormalizeAndValidateRepoPath(string repoRoot, string rawPath, int lineNum)
{
    var cleaned = rawPath.Trim().Replace('\\', '/');
    if (string.IsNullOrWhiteSpace(cleaned))
        throw new FormatException($"第 {lineNum} 行路径为空。");
    if (cleaned.StartsWith('/') || Regex.IsMatch(cleaned, @"^[A-Za-z]:"))
        throw new FormatException($"第 {lineNum} 行路径必须是仓库相对路径: \"{rawPath}\"");
    if (cleaned.IndexOfAny(['`', '"', '\'', '*', '?', '<', '>', '|']) >= 0)
        throw new FormatException($"第 {lineNum} 行路径含非法字符: \"{rawPath}\"");
    if (cleaned.Split('/').Any(seg => seg is "" or "." or ".."))
        throw new FormatException($"第 {lineNum} 行路径不允许空段、'.' 或 '..': \"{rawPath}\"");

    var rootFull = Path.GetFullPath(repoRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                   + Path.DirectorySeparatorChar;
    var targetFull = Path.GetFullPath(Path.Combine(repoRoot, cleaned));
    var cmp = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    if (!targetFull.StartsWith(rootFull, cmp))
        throw new FormatException($"第 {lineNum} 行安全拦截: 路径越界仓库根目录 -> \"{rawPath}\"");

    return Path.GetRelativePath(repoRoot, targetFull).Replace('\\', '/');
}

static (bool Ok, string NewContent, string Error) ApplySearchReplace(string source, string search, string replace)
{
    string normSource = NormalizeLf(source);
    string normSearch = NormalizeLf(search);
    string normReplace = NormalizeLf(replace);

    // 1. 精确匹配（唯一）
    int exact = normSource.IndexOf(normSearch, StringComparison.Ordinal);
    if (exact >= 0)
    {
        if (normSource.IndexOf(normSearch, exact + 1, StringComparison.Ordinal) >= 0)
            return (false, source, "匹配到多处完全相同片段，请增加上下行使其唯一");
        string res = string.Concat(normSource.AsSpan(0, exact), normReplace, normSource.AsSpan(exact + normSearch.Length));
        return (true, RestoreLineEndings(res, source), "");
    }

    // 2. 忽略行尾空白（唯一）
    var trimEnd = FindLineNormalizedMatch(normSource, normSearch, trimStartAlso: false);
    if (trimEnd.MatchCount > 1)
        return (false, source, $"忽略行尾空白后匹配到 {trimEnd.MatchCount} 处，请增加上下文");
    if (trimEnd.MatchCount == 1)
    {
        string res = string.Concat(normSource.AsSpan(0, trimEnd.Index), normReplace, normSource.AsSpan(trimEnd.Index + trimEnd.Length));
        return (true, RestoreLineEndings(res, source), "");
    }

    // 3. 整体缩进平移匹配（唯一；兼容 2空格 / 4空格 / Tab 差异）
    var indent = FindLineNormalizedMatch(normSource, normSearch, trimStartAlso: true);
    if (indent.MatchCount > 1)
        return (false, source, $"忽略缩进后匹配到 {indent.MatchCount} 处，请增加上下文");
    if (indent.MatchCount == 1)
    {
        string adj = ReindentReplace(normReplace, normSearch, indent.MatchedSlice);
        string res = string.Concat(normSource.AsSpan(0, indent.Index), adj, normSource.AsSpan(indent.Index + indent.Length));
        return (true, RestoreLineEndings(res, source), "");
    }

    return (false, source, $"未找到匹配片段{BuildClosestLineHint(normSource, normSearch)}");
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

    int count = 0, firstIdx = -1, firstLen = 0;
    string firstSlice = "";

    for (int i = 0; i <= srcNorm.Length - sNorm.Length; i++)
    {
        bool ok = true;
        for (int j = 0; j < sNorm.Length; j++)
        {
            if (!string.Equals(srcNorm[i + j], sNorm[j], StringComparison.Ordinal))
            {
                ok = false;
                break;
            }
        }
        if (!ok) continue;
        count++;
        if (count == 1)
        {
            int charIdx = 0;
            for (int k = 0; k < i; k++) charIdx += srcLines[k].Length + 1;
            int len = 0;
            for (int k = 0; k < sNorm.Length; k++)
            {
                len += srcLines[i + k].Length;
                if (k < sNorm.Length - 1) len += 1;
            }
            firstIdx = charIdx;
            firstLen = len;
            firstSlice = source.Substring(charIdx, len);
        }
        if (count > 1) break;
    }

    return (count, firstIdx, firstLen, firstSlice);
}

static string ReindentReplace(string normReplace, string normSearch, string matchedSlice)
{
    if (string.IsNullOrEmpty(normReplace)) return normReplace;
    var sLines = normSearch.Split('\n');
    var mLines = matchedSlice.Split('\n');
    string sBase = "", mBase = "";
    for (int i = 0; i < sLines.Length && i < mLines.Length; i++)
    {
        if (!string.IsNullOrWhiteSpace(sLines[i]))
        {
            sBase = GetLeadingWhitespace(sLines[i]);
            mBase = GetLeadingWhitespace(mLines[i]);
            break;
        }
    }
    if (sBase == mBase) return normReplace;

    var rLines = normReplace.Split('\n');
    int dedentDelta = (sBase.Length > mBase.Length && sBase.All(c => c == ' ') && mBase.All(c => c == ' '))
        ? sBase.Length - mBase.Length : 0;

    for (int i = 0; i < rLines.Length; i++)
    {
        if (string.IsNullOrWhiteSpace(rLines[i])) { rLines[i] = ""; continue; }
        if (rLines[i].StartsWith(sBase, StringComparison.Ordinal))
            rLines[i] = mBase + rLines[i][sBase.Length..];
        else if (dedentDelta > 0)
        {
            int lead = 0;
            while (lead < rLines[i].Length && rLines[i][lead] == ' ') lead++;
            rLines[i] = rLines[i][Math.Min(dedentDelta, lead)..];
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

static string BuildClosestLineHint(string normSource, string normSearch)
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
            return $"（最接近第 {i + 1} 行，锚点存在但上下文不一致）";
    }
    string prefix = anchor[..Math.Min(18, anchor.Length)];
    for (int i = 0; i < srcLines.Length; i++)
    {
        if (srcLines[i].TrimStart().StartsWith(prefix, StringComparison.Ordinal))
            return $"（最接近第 {i + 1} 行: \"{srcLines[i].Trim()[..Math.Min(60, srcLines[i].Trim().Length)]}\"）";
    }
    return "";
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

static void PrintSpec()
{
    const string P = "pship";
    Console.WriteLine(
        $"PatchShip 输出协议（唯一标准，适用于任意模型与 Windows/macOS/Linux）：\n\n" +
        $"可选说明头（各最多一次）：\n" +
        $"  <{P}-subject>Conventional Commit 说明</{P}-subject>\n" +
        $"  <{P}-branch>可选分支名</{P}-branch>\n\n" +
        $"1) 小/中文件优先整文件输出（新建或覆写，错误率最低）：\n" +
        $"  <{P}-write path=\"src/Foo.cs\">\n" +
        $"  完整文件内容（不要省略任何行）\n" +
        $"  </{P}-write>\n\n" +
        $"2) 大文件局部修改（可包含多组 search/replace，search 必须唯一命中 1 处）：\n" +
        $"  <{P}-edit path=\"src/Big.xaml\">\n" +
        $"  <{P}-search>\n" +
        $"  原文逐字片段\n" +
        $"  </{P}-search>\n" +
        $"  <{P}-replace>\n" +
        $"  替换后完整片段\n" +
        $"  </{P}-replace>\n" +
        $"  </{P}-edit>\n\n" +
        $"3) 删除文件：\n" +
        $"  <{P}-delete path=\"src/Old.cs\" />\n\n" +
        $"规则：路径用仓库相对路径（正斜杠）；禁止省略占位注释；标签必须成对闭合；不要对代码内容做任何 XML/JSON 转义。");
}

static void PrintHelp()
{
    Console.WriteLine("""
        PatchShip 2.0 (pship) - 跨平台 <pship-*> 标准协议 + 原子校验 + 快照无损回滚

        用法:
          pship                       读取剪贴板（支持 Windows / macOS / Linux）-> 校验 -> 构建 -> 提交
          pship --spec                打印发给任意 AI 的标准输出协议
          pship -f <file|->           从文件或 stdin 读取
          pship -p                    推送远程并创建/更新 GitHub PR（请求 @copilot 评审）
          pship --dry-run             仅校验匹配情况，不触碰分支和磁盘
          pship --no-pre-commit       跳过改动前自动快照提交
          pship --no-build            跳过 dotnet build 验证
          pship --no-commit           只改文件不自动提交
          pship --rollback            编译失败时回滚改动（默认保留并提交为 wip）
          pship --allow-placeholders  允许省略占位符（默认严禁）
          pship -m "msg"              覆盖提交信息
          pship -b branch             指定目标分支
        """);
}

static string ReadClipboardText()
{
    if (OperatingSystem.IsWindows())
    {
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
        throw new InvalidOperationException("无法读取 Windows 剪贴板。");
    }

    if (OperatingSystem.IsMacOS())
    {
        var (code, text, err) = RunCapture("pbpaste", []);
        if (code == 0) return text;
        throw new InvalidOperationException($"pbpaste 读取剪贴板失败: {err}");
    }

    if (OperatingSystem.IsLinux())
    {
        (string exe, string[] args)[] candidates =
        [
            ("wl-paste", ["-n"]),
            ("xclip", ["-selection", "clipboard", "-o"]),
            ("xsel", ["--clipboard", "--output"])
        ];
        foreach (var (exe, cmdArgs) in candidates)
        {
            try
            {
                var (code, text, _) = RunCapture(exe, cmdArgs);
                if (code == 0) return text;
            }
            catch { }
        }
        throw new InvalidOperationException("无法读取 Linux 剪贴板（请安装 wl-clipboard / xclip / xsel，或改用 -f <file|->）。");
    }

    throw new PlatformNotSupportedException("当前系统不支持直接读剪贴板，请使用 -f <file> 或 -f - (stdin)。");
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

static string? FindSolutionFile(string repoRoot)
{
    var slns = Directory.GetFiles(repoRoot, "*.sln*", SearchOption.TopDirectoryOnly)
        .Where(f => f.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
        .ToList();
    if (slns.Count == 0) return null;
    var repoName = Path.GetFileName(repoRoot);
    return slns.FirstOrDefault(s => Path.GetFileNameWithoutExtension(s).Equals(repoName, StringComparison.OrdinalIgnoreCase)) ?? slns[0];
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
            case "--spec": o.ShowSpec = true; break;
            case "-f" or "--file": o.FilePath = i + 1 < args.Length ? args[++i] : throw new ArgumentException("缺少 -f 参数"); break;
            case "-m" or "--message": o.Message = i + 1 < args.Length ? args[++i] : throw new ArgumentException("缺少 -m 参数"); break;
            case "-b" or "--branch": o.Branch = i + 1 < args.Length ? args[++i] : throw new ArgumentException("缺少 -b 参数"); break;
            case "-c" or "--config": o.Config = i + 1 < args.Length ? args[++i] : throw new ArgumentException("缺少 -c 参数"); break;
            case "-p" or "--pr": o.CreatePr = true; break;
            case "--dry-run": o.DryRun = true; break;
            case "--no-build": o.NoBuild = true; break;
            case "--no-commit": o.NoCommit = true; break;
            case "--no-pre-commit": o.NoPreCommit = true; break;
            case "--rollback": o.RollbackOnFail = true; break;
            case "--allow-placeholders": o.AllowPlaceholders = true; break;
            default: throw new ArgumentException($"未知参数: {args[i]}");
        }
    }
    return o;
}

enum ParseState { Idle, InWrite, InEditExpectSearchOrEnd, InSearch, InEditExpectReplace, InReplace }
enum OpKind { Write, Edit, Delete }

sealed record PatchDoc(string? Subject, string? Branch, List<PatchOp> Ops);
sealed record PatchOp(OpKind Kind, string RelativePath, string SearchText, string ReplaceText, int LineNumber);
sealed record PendingWrite(string RelPath, string FullPath, OpKind Kind, string Content, bool HasBom);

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
    public bool RollbackOnFail;
    public bool CreatePr;
    public bool AllowPlaceholders;
    public bool ShowHelp;
    public bool ShowSpec;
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