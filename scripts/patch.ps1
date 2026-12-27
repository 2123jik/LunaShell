$ErrorActionPreference = "Stop"

$srcRoot = if ($PSScriptRoot) { $PSScriptRoot } else { "C:\Users\lyj\Documents" }
$destRoot = "C:\Users\lyj\RiderProjects\LunaShell"

if (-not (Test-Path (Join-Path $srcRoot "LunaShell\LunaShell.csproj"))) {
    Write-Host "错误: 在 $srcRoot 下找不到 LunaShell\LunaShell.csproj" -ForegroundColor Red
    exit 1
}

# 1. 停止正在运行的进程
Stop-Process -Name "LunaShell","LunaHookBridge32" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

New-Item -ItemType Directory -Force -Path $destRoot | Out-Null

# 2. 复制源码项目（跳过 bin/obj）
function Copy-Project($name) {
    $src = Join-Path $srcRoot $name
    $dst = Join-Path $destRoot $name
    if (-not (Test-Path $src)) { return }
    New-Item -ItemType Directory -Force -Path $dst | Out-Null
    Get-ChildItem -Path $src -Force | Where-Object { $_.Name -notin @("bin", "obj", ".vs", ".idea") } | ForEach-Object {
        Copy-Item -Path $_.FullName -Destination (Join-Path $dst $_.Name) -Recurse -Force
    }
    Write-Host "已迁移项目: $dst" -ForegroundColor Green
}

Copy-Project "LunaShell"
Copy-Project "LunaHookBridge32"

# 3. 迁移 out 运行数据（LunaHook DLL / config.json / webview_data / logs）
$srcOut = Join-Path $srcRoot "out"
$dstOut = Join-Path $destRoot "out"
if (Test-Path $srcOut) {
    Copy-Item -Path $srcOut -Destination $dstOut -Recurse -Force
    Write-Host "已迁移运行目录与词典缓存: $dstOut" -ForegroundColor Green
}

# 4. 迁移辅助脚本（如有）
$scriptsDst = Join-Path $destRoot "scripts"
New-Item -ItemType Directory -Force -Path $scriptsDst | Out-Null
foreach ($ps in @("build_lunashell.ps1", "patch.ps1", "upgrade_ux.ps1", "upgrade_idea.ps1")) {
    $p = Join-Path $srcRoot $ps
    if (Test-Path $p) { Copy-Item -Path $p -Destination (Join-Path $scriptsDst $ps) -Force }
}

# 5. 给 LunaShell.csproj 添加 Rider F5 调试资源自动同步
$appCsproj = Join-Path $destRoot "LunaShell\LunaShell.csproj"
[xml]$xml = Get-Content $appCsproj -Raw -Encoding UTF8
if (-not ($xml.Project.Target | Where-Object { $_.Name -eq "CopyLunaAssets" })) {
    $target = $xml.CreateElement("Target")
    $target.SetAttribute("Name", "CopyLunaAssets")
    $target.SetAttribute("AfterTargets", "Build")
    $target.SetAttribute("Condition", "Exists('`$(MSBuildProjectDirectory)\..\out\LunaHook')")

    $ig = $xml.CreateElement("ItemGroup")
    $d1 = $xml.CreateElement("_LunaHookDlls")
    $d1.SetAttribute("Include", "`$(MSBuildProjectDirectory)\..\out\LunaHook\*.dll")
    $d2 = $xml.CreateElement("_BridgeFiles")
    $d2.SetAttribute("Include", "`$(MSBuildProjectDirectory)\..\out\LunaHookBridge32.*")
    $ig.AppendChild($d1) | Out-Null
    $ig.AppendChild($d2) | Out-Null
    $target.AppendChild($ig) | Out-Null

    $c1 = $xml.CreateElement("Copy")
    $c1.SetAttribute("SourceFiles", "@(_LunaHookDlls)")
    $c1.SetAttribute("DestinationFolder", "`$(TargetDir)LunaHook")
    $c1.SetAttribute("SkipUnchangedFiles", "true")
    $c1.SetAttribute("Condition", "'`$(TargetDir)' != '`$(MSBuildProjectDirectory)\..\out\'")

    $c2 = $xml.CreateElement("Copy")
    $c2.SetAttribute("SourceFiles", "@(_BridgeFiles)")
    $c2.SetAttribute("DestinationFolder", "`$(TargetDir)")
    $c2.SetAttribute("SkipUnchangedFiles", "true")
    $c2.SetAttribute("Condition", "'`$(TargetDir)' != '`$(MSBuildProjectDirectory)\..\out\'")

    $c3 = $xml.CreateElement("Copy")
    $c3.SetAttribute("SourceFiles", "`$(MSBuildProjectDirectory)\..\out\config.json")
    $c3.SetAttribute("DestinationFolder", "`$(TargetDir)")
    $c3.SetAttribute("Condition", "!Exists('`$(TargetDir)config.json') And Exists('`$(MSBuildProjectDirectory)\..\out\config.json')")

    $target.AppendChild($c1) | Out-Null
    $target.AppendChild($c2) | Out-Null
    $target.AppendChild($c3) | Out-Null
    $xml.Project.AppendChild($target) | Out-Null
    $xml.Save($appCsproj)
}

# 6. 生成标准解决方案 LunaShell.sln / .slnx
dotnet new sln -n "LunaShell" -o $destRoot --force | Out-Null
$slnFile = Get-ChildItem -Path $destRoot -Filter "LunaShell.sln*" | Select-Object -First 1
if (-not $slnFile) { throw "解决方案文件生成失败" }

dotnet sln $slnFile.FullName add (Join-Path $destRoot "LunaShell\LunaShell.csproj") | Out-Null
dotnet sln $slnFile.FullName add (Join-Path $destRoot "LunaHookBridge32\LunaHookBridge32.csproj") | Out-Null
Write-Host "已生成 Rider 解决方案: $($slnFile.FullName)" -ForegroundColor Cyan

# 7. 生成 .gitignore 和一键发布脚本 publish.ps1
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

[System.IO.File]::WriteAllText((Join-Path $destRoot ".gitignore"), @'
bin/
obj/
.vs/
.idea/
*.user
out/webview_data/
out/logs/
out/config.json
out/*.exe
out/*.dll
out/*.pdb
out/*.json
'@, $utf8NoBom)

[System.IO.File]::WriteAllText((Join-Path $destRoot "publish.ps1"), @'
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$out = Join-Path $root "out"
Stop-Process -Name "LunaShell","LunaHookBridge32" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 200

$sc = if (Test-Path "C:\Program Files (x86)\dotnet\shared\Microsoft.NETCore.App") { "false" } else { "true" }
dotnet publish (Join-Path $root "LunaHookBridge32\LunaHookBridge32.csproj") -c Release -r win-x86 --self-contained $sc -o $out
dotnet publish (Join-Path $root "LunaShell\LunaShell.csproj") -c Release -r win-x64 --self-contained false -o $out
Write-Host "已发布到: $(Join-Path $out 'LunaShell.exe')" -ForegroundColor Green
'@, $utf8NoBom)

# 8. 在新目录重新发布一次验证能直接编译通过
& (Join-Path $destRoot "publish.ps1")

Write-Host ""
Write-Host "迁移完成！用 JetBrains Rider 打开以下文件即可开发/调试：" -ForegroundColor Green
Write-Host "  $($slnFile.FullName)" -ForegroundColor Yellow
Write-Host "确认新目录一切正常后，再手动删除 $srcRoot 下的旧文件即可。" -ForegroundColor DarkGray