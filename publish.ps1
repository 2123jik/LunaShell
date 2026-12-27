$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$out = Join-Path $root "out"
Stop-Process -Name "LunaShell","LunaHookBridge32" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 200

$sc = if (Test-Path "C:\Program Files (x86)\dotnet\shared\Microsoft.NETCore.App") { "false" } else { "true" }
dotnet publish (Join-Path $root "LunaHookBridge32\LunaHookBridge32.csproj") -c Release -r win-x86 --self-contained $sc -o $out
dotnet publish (Join-Path $root "LunaShell\LunaShell.csproj") -c Release -r win-x64 --self-contained false -o $out
Write-Host "已发布到: $(Join-Path $out 'LunaShell.exe')" -ForegroundColor Green