$ErrorActionPreference = "Stop"

$root = if ($PSScriptRoot) { $PSScriptRoot } else { "C:\Users\lyj\RiderProjects\LunaShell" }
$appDir = Join-Path $root "LunaShell"
$csproj = Join-Path $appDir "LunaShell.csproj"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

Stop-Process -Name "LunaShell","LunaHookBridge32" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 200

# 1. 添加 PerMonitorV2 DPI 感知清单（解决 WebView2CompositionControl + WebView2 共存报 0x8007139F）
[System.IO.File]::WriteAllText((Join-Path $appDir "app.manifest"), @'
<?xml version="1.0" encoding="utf-8"?>
<assembly manifestVersion="1.0" xmlns="urn:schemas-microsoft-com:asm.v1">
  <application xmlns="urn:schemas-microsoft-com:asm.v3">
    <windowsSettings>
      <dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true/pm</dpiAware>
      <dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2</dpiAwareness>
    </windowsSettings>
  </application>
</assembly>
'@, $utf8NoBom)

# 2. 在 LunaShell.csproj 引用 app.manifest
[xml]$xml = Get-Content $csproj -Raw -Encoding UTF8
$pg = $xml.Project.PropertyGroup | Select-Object -First 1
if (-not $pg.ApplicationManifest) {
    $n = $xml.CreateElement("ApplicationManifest")
    $n.InnerText = "app.manifest"
    $pg.AppendChild($n) | Out-Null
    $xml.Save($csproj)
}

# 3. 修复 SharedWebViewEnv.GetAsync 并发初始化竞态
$envCs = Join-Path $appDir "SharedWebViewEnv.cs"
$envText = [System.IO.File]::ReadAllText($envCs, $utf8NoBom)
$oldGetAsync = @'
        private static CoreWebView2Environment _env;
'@
$newGetAsync = @'
        private static Task<CoreWebView2Environment> _envTask;
'@
$envText = $envText.Replace($oldGetAsync, $newGetAsync)
$envText = [regex]::Replace(
    $envText,
    'public static async Task<CoreWebView2Environment> GetAsync\(\)\s*\{[\s\S]*?return _env;\s*\}',
@'
        public static Task<CoreWebView2Environment> GetAsync()
        {
            return _envTask ??= CreateEnvAsync();
        }

        private static async Task<CoreWebView2Environment> CreateEnvAsync()
        {
            Directory.CreateDirectory(UserDataFolder);
            var options = new CoreWebView2EnvironmentOptions { AreBrowserExtensionsEnabled = true };
            return await CoreWebView2Environment.CreateAsync(null, UserDataFolder, options);
        }
'@
)
[System.IO.File]::WriteAllText($envCs, $envText, $utf8NoBom)

# 4. 让 DictBrowserWindow 等 Loaded 完成后再初始化 WebView2，且失败时不锁死 _initTask
$dictCs = Join-Path $appDir "DictBrowserWindow.xaml.cs"
$dictText = [System.IO.File]::ReadAllText($dictCs, $utf8NoBom)
$dictText = [regex]::Replace(
    $dictText,
    'public async Task EnsureInitializedAsync\(\)\s*\{[\s\S]*?private async Task InitAsync\(\)\s*\{',
@'
        public async Task EnsureInitializedAsync()
        {
            _initTask ??= InitAsync();
            try
            {
                await _initTask;
            }
            catch
            {
                _initTask = null;
                throw;
            }
        }

        private Task WaitLoadedAsync()
        {
            if (IsLoaded) return Task.CompletedTask;
            var tcs = new TaskCompletionSource<bool>();
            RoutedEventHandler h = null;
            h = (_, __) => { Loaded -= h; tcs.TrySetResult(true); };
            Loaded += h;
            return tcs.Task;
        }

        private async Task InitAsync()
        {
            await WaitLoadedAsync();
'@
)
[System.IO.File]::WriteAllText($dictCs, $dictText, $utf8NoBom)

# 5. 重新发布到 out\
& (Join-Path $root "publish.ps1")