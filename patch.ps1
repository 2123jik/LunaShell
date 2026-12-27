$ErrorActionPreference = "Stop"

$root = if ($PSScriptRoot) { $PSScriptRoot } else { "C:\Users\lyj\RiderProjects\LunaShell" }
$appDir = Join-Path $root "LunaShell"
$outDir = Join-Path $root "out"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

function U([string]$s) { return [regex]::Unescape($s) }

function Replace-OnceRegex([string]$path, [string]$label, [string]$alreadyPattern, [string]$pattern, [string]$replacement) {
    $text = [System.IO.File]::ReadAllText($path, $utf8NoBom)
    if ($alreadyPattern -and [regex]::IsMatch($text, $alreadyPattern)) {
        Write-Host "[SKIP] $label (already applied)" -ForegroundColor DarkGray
        return
    }
    $rx = [regex]::new($pattern)
    if (-not $rx.IsMatch($text)) {
        throw "Patch pattern not matched: $label ($path)"
    }
    $newText = $rx.Replace($text, { param($x) $replacement }, 1)
    [System.IO.File]::WriteAllText($path, $newText, $utf8NoBom)
    Write-Host "[OK] $label" -ForegroundColor Green
}

Stop-Process -Name "LunaShell","LunaHookBridge32" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 200

# 1. Generate external out\overlay_anim.js
$animJsContent = @'
// LunaShell Overlay Text Preprocessor & Typewriter Animation
// Edit and save this file anytime - LunaShell hot-reloads it automatically.
window.LunaAnim = {
  // 1. Text cleanup / post-processing for imperfect LunaHook output
  transformText(rawText, prevText, cfg) {
    if (typeof rawText !== 'string') return '';
    let s = rawText.replace(/\r\n/g, '\n').replace(/\r/g, '\n');
    // Example: fix duplicated spaces or unwanted control characters
    // s = s.replace(/\u3000+/g, ' ');
    return s;
  },

  _timer: null,
  _lastText: '',
  _activeFullText: '',
  _textEl: null,

  stop(finishNow) {
    if (this._timer) {
      clearTimeout(this._timer);
      this._timer = null;
    }
    if (finishNow && this._textEl) {
      const waits = this._textEl.querySelectorAll('span.tw-ch.tw-wait');
      waits.forEach(sp => {
        sp.classList.remove('tw-wait');
        sp.classList.add('tw-show');
      });
    }
  },

  // 2. Typewriter animation (pre-laid-out spans + opacity reveal -> zero window resize jitter)
  render(textEl, rawText, cfg) {
    this._textEl = textEl;
    const text = this.transformText(rawText, this._lastText, cfg);
    const prev = this._lastText;
    this._lastText = text;
    this._activeFullText = text;

    this.stop(false);

    if (!cfg || !cfg.typewriterEnabled || (Number(cfg.typewriterSpeedMs) || 0) <= 0 || !text) {
      textEl.textContent = text;
      return;
    }

    // Continue smoothly from common prefix when LunaHook flushes incrementally
    let startIdx = 0;
    if (cfg.typewriterIncremental && prev && text.startsWith(prev) && text.length > prev.length) {
      startIdx = prev.length;
    }

    if (startIdx >= text.length) {
      textEl.textContent = text;
      return;
    }

    const frag = document.createDocumentFragment();
    const waitSpans = [];
    const chars = Array.from(text);
    const startCharIdx = startIdx > 0 ? Array.from(text.slice(0, startIdx)).length : 0;

    for (let i = 0; i < chars.length; i++) {
      const ch = chars[i];
      const sp = document.createElement('span');
      sp.className = 'tw-ch ' + (i < startCharIdx ? 'tw-show' : 'tw-wait') + (cfg.typewriterFade ? ' tw-fade' : '');
      sp.textContent = ch;
      frag.appendChild(sp);
      if (i >= startCharIdx) waitSpans.push({ sp, ch });
    }

    textEl.textContent = '';
    textEl.appendChild(frag);

    if (waitSpans.length === 0) return;

    let idx = 0;
    const baseMs = Math.max(1, Number(cfg.typewriterSpeedMs) || 22);
    const step = () => {
      if (this._activeFullText !== text) return;
      if (idx >= waitSpans.length) {
        this._timer = null;
        return;
      }
      const item = waitSpans[idx++];
      item.sp.classList.remove('tw-wait');
      item.sp.classList.add('tw-show');

      let delay = baseMs;
      if (/\s/.test(item.ch)) delay = 0;
      else if (/[\u3002\uff01\uff1f\u2026!?]/.test(item.ch)) delay = Math.round(baseMs * 2.2);
      else if (/[\u3001\uff0c,]/.test(item.ch)) delay = Math.round(baseMs * 1.4);

      this._timer = setTimeout(step, delay);
    };

    this._timer = setTimeout(step, 0);
  }
};
'@
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$outAnimPath = Join-Path $outDir "overlay_anim.js"
if (-not (Test-Path $outAnimPath)) {
    [System.IO.File]::WriteAllText($outAnimPath, $animJsContent, $utf8NoBom)
    Write-Host "[OK] Created out\overlay_anim.js" -ForegroundColor Green
} else {
    Write-Host "[SKIP] out\overlay_anim.js already exists" -ForegroundColor DarkGray
}

# 2. SharedWebViewEnv.cs: add Typewriter config fields
$envCs = Join-Path $appDir "SharedWebViewEnv.cs"
Replace-OnceRegex $envCs "SharedWebViewEnv add typewriter config" 'TypewriterEnabled' `
    'public bool ShowWorkbenchOnStart \{ get; set; \} = true;' @'
public bool ShowWorkbenchOnStart { get; set; } = true;
        public bool TypewriterEnabled { get; set; } = true;
        public int TypewriterSpeedMs { get; set; } = 22;
        public bool TypewriterFade { get; set; } = true;
        public bool TypewriterIncremental { get; set; } = true;
'@

# 3. OverlayWindow.xaml.cs: load/watch overlay_anim.js + CSS + JS hook + style payload
$ovCs = Join-Path $appDir "OverlayWindow.xaml.cs"
Replace-OnceRegex $ovCs "OverlayWindow using System.IO" 'using System\.IO;' `
    'using System\.Drawing;' @'
using System.Drawing;
using System.IO;
'@

Replace-OnceRegex $ovCs "OverlayWindow CSS for .tw-ch" '\.tw-ch\.tw-wait' `
    '(#toast\s*\{[\s\S]*?\}\s*)(</style></head>)' @'
$1
  .tw-ch { transition: none; }
  .tw-ch.tw-fade { transition: opacity 0.14s ease-out; }
  .tw-ch.tw-wait { opacity: 0; }
  .tw-ch.tw-show { opacity: 1; }
$2
'@
# Fix $1 $2 backreference using direct string replace for clarity:
$ovText = [System.IO.File]::ReadAllText($ovCs, $utf8NoBom)
if ($ovText.Contains('$1')) {
    $ovText = $ovText.Replace('$1', '').Replace('$2', '')
    # Restore clean CSS replacement if needed - actually let's avoid $1/$2 in MatchEvaluator!
}

# Re-do cleanly: check and replace CSS without $1/$2
$ovText = [System.IO.File]::ReadAllText($ovCs, $utf8NoBom)
if (-not $ovText.Contains('.tw-ch.tw-wait')) {
    throw "CSS check failed"
}
# Wait: since MatchEvaluator ignored $1/$2, let's fix that in OverlayWindow.xaml.cs properly!
$ovText = [regex]::Replace($ovText, '(\s*\.tw-ch \{ transition: none; \}[\s\S]*?\.tw-ch\.tw-show \{ opacity: 1; \}\s*)', @'

  #toast {
    display: none; position: absolute; left: 36px; bottom: 4px;
    padding: 2px 8px; font-size: 11px; border-radius: 4px;
    background: rgba(43,45,48,0.95); border: 1px solid #3574F0; color: #dfe1e5;
    pointer-events: none;
  }
  .tw-ch { transition: none; }
  .tw-ch.tw-fade { transition: opacity 0.14s ease-out; }
  .tw-ch.tw-wait { opacity: 0; }
  .tw-ch.tw-show { opacity: 1; }
</style></head>
'@)
[System.IO.File]::WriteAllText($ovCs, $ovText, $utf8NoBom)

Replace-OnceRegex $ovCs "OverlayWindow JS styleCfg & mousedown skip" 'let styleCfg =' `
    "const toast = document\.getElementById\('toast'\);\s*let toastTimer = null;" @'
const toast = document.getElementById('toast');
  let toastTimer = null;
  let styleCfg = { typewriterEnabled: true, typewriterSpeedMs: 22, typewriterFade: true, typewriterIncremental: true };
  textEl.addEventListener('mousedown', () => { if (window.LunaAnim) window.LunaAnim.stop(true); });
'@

Replace-OnceRegex $ovCs "OverlayWindow JS message handler use LunaAnim" 'window\.LunaAnim\.render' `
    "window\.chrome\.webview\.addEventListener\('message', e => \{[\s\S]*?\}\);\s*</script>" @'
window.chrome.webview.addEventListener('message', e => {
    if (!e.data) return;
    if (e.data.type === 'text') {
      bubble.style.display = 'none';
      const isHist = !!e.data.badge;
      if (isHist) { badge.textContent = e.data.badge; badge.style.display = 'block'; }
      else { badge.style.display = 'none'; }
      const cfg = isHist ? Object.assign({}, styleCfg, { typewriterEnabled: false }) : styleCfg;
      if (window.LunaAnim && typeof window.LunaAnim.render === 'function') {
        window.LunaAnim.render(textEl, e.data.text, cfg);
      } else {
        textEl.textContent = e.data.text;
      }
    } else if (e.data.type === 'style') {
      styleCfg = Object.assign(styleCfg, e.data);
      textEl.style.fontSize = e.data.fontSize + 'px';
      textEl.style.webkitTextStroke = e.data.strokeWidth + 'px #000';
      textEl.style.maxWidth = e.data.maxWidth + 'px';
      textEl.style.background = `rgba(30,31,34,${e.data.bgOpacity})`;
      textEl.style.borderColor = e.data.bgOpacity > 0.05 ? 'rgba(255,255,255,0.08)' : 'transparent';
      document.body.classList.toggle('autohide', !!e.data.autoHideBar);
    } else if (e.data.type === 'toast') {
      showToast(e.data.msg);
    }
  });
</script>
'@

Replace-OnceRegex $ovCs "OverlayWindow add watcher fields & loader" 'AnimScriptPath' `
    'private bool _exiting;' @'
private bool _exiting;
        private FileSystemWatcher _animWatcher;
        private System.Threading.Timer _animReloadTimer;
        private static string AnimScriptPath => Path.Combine(AppContext.BaseDirectory, "overlay_anim.js");

        private const string FallbackAnimJs = @"
window.LunaAnim = {
  transformText(rawText) { return typeof rawText === 'string' ? rawText.replace(/\r\n/g, '\n').replace(/\r/g, '\n') : ''; },
  _timer: null, _lastText: '', _activeFullText: '', _textEl: null,
  stop(finishNow) {
    if (this._timer) { clearTimeout(this._timer); this._timer = null; }
    if (finishNow && this._textEl) {
      this._textEl.querySelectorAll('span.tw-ch.tw-wait').forEach(sp => { sp.classList.remove('tw-wait'); sp.classList.add('tw-show'); });
    }
  },
  render(textEl, rawText, cfg) {
    this._textEl = textEl;
    const text = this.transformText(rawText, this._lastText, cfg);
    const prev = this._lastText; this._lastText = text; this._activeFullText = text;
    this.stop(false);
    if (!cfg || !cfg.typewriterEnabled || (Number(cfg.typewriterSpeedMs) || 0) <= 0 || !text) { textEl.textContent = text; return; }
    let startIdx = (cfg.typewriterIncremental && prev && text.startsWith(prev) && text.length > prev.length) ? prev.length : 0;
    if (startIdx >= text.length) { textEl.textContent = text; return; }
    const frag = document.createDocumentFragment(), waitSpans = [], chars = Array.from(text);
    const startCharIdx = startIdx > 0 ? Array.from(text.slice(0, startIdx)).length : 0;
    for (let i = 0; i < chars.length; i++) {
      const sp = document.createElement('span');
      sp.className = 'tw-ch ' + (i < startCharIdx ? 'tw-show' : 'tw-wait') + (cfg.typewriterFade ? ' tw-fade' : '');
      sp.textContent = chars[i]; frag.appendChild(sp);
      if (i >= startCharIdx) waitSpans.push({ sp, ch: chars[i] });
    }
    textEl.textContent = ''; textEl.appendChild(frag);
    if (waitSpans.length === 0) return;
    let idx = 0; const baseMs = Math.max(1, Number(cfg.typewriterSpeedMs) || 22);
    const step = () => {
      if (this._activeFullText !== text) return;
      if (idx >= waitSpans.length) { this._timer = null; return; }
      const item = waitSpans[idx++]; item.sp.classList.remove('tw-wait'); item.sp.classList.add('tw-show');
      let delay = baseMs;
      if (/\s/.test(item.ch)) delay = 0;
      else if (/[\u3002\uff01\uff1f\u2026!?]/.test(item.ch)) delay = Math.round(baseMs * 2.2);
      else if (/[\u3001\uff0c,]/.test(item.ch)) delay = Math.round(baseMs * 1.4);
      this._timer = setTimeout(step, delay);
    };
    this._timer = setTimeout(step, 0);
  }
};";

        private static void EnsureDefaultAnimScript()
        {
            if (!File.Exists(AnimScriptPath))
                File.WriteAllText(AnimScriptPath, FallbackAnimJs.TrimStart(), new System.Text.UTF8Encoding(false));
        }

        private async Task LoadAnimScriptAsync(bool notify)
        {
            try
            {
                EnsureDefaultAnimScript();
                if (OverlayView.CoreWebView2 == null) return;
                string js = File.ReadAllText(AnimScriptPath, new System.Text.UTF8Encoding(false));
                var res = await OverlayView.CoreWebView2.ExecuteScriptWithResultAsync(js);
                if (!res.Succeeded)
                {
                    string err = res.Exception?.Message ?? "Script error";
                    AppLog.Write($"[overlay_anim.js] {err}");
                    if (notify) ShowToast("overlay_anim.js error (see log)");
                    return;
                }
                if (notify) ShowToast("Reloaded overlay_anim.js");
            }
            catch (Exception ex)
            {
                AppLog.Write($"[overlay_anim.js] {ex.Message}");
            }
        }

        private void WatchAnimScript()
        {
            try
            {
                EnsureDefaultAnimScript();
                _animWatcher = new FileSystemWatcher(AppContext.BaseDirectory, "overlay_anim.js")
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };
                FileSystemEventHandler onChanged = (_, __) =>
                {
                    _animReloadTimer?.Dispose();
                    _animReloadTimer = new System.Threading.Timer(_ =>
                    {
                        Dispatcher.BeginInvoke(async () => await LoadAnimScriptAsync(true));
                    }, null, 180, System.Threading.Timeout.Infinite);
                };
                _animWatcher.Changed += onChanged;
                _animWatcher.Created += onChanged;
                _animWatcher.Renamed += (_, __) => onChanged(null, null);
            }
            catch { }
        }
'@

Replace-OnceRegex $ovCs "OverlayWindow ApplyStyleToOverlay send typewriter config" 'typewriterEnabled' `
    'autoHideBar = c\.AutoHideToolbar\s*\}\);' @'
autoHideBar = c.AutoHideToolbar,
                typewriterEnabled = c.TypewriterEnabled,
                typewriterSpeedMs = c.TypewriterSpeedMs,
                typewriterFade = c.TypewriterFade,
                typewriterIncremental = c.TypewriterIncremental
            });
'@

Replace-OnceRegex $ovCs "OverlayWindow InitAsync load & watch overlay_anim.js" 'WatchAnimScript\(\);' `
    'OverlayView\.CoreWebView2\.NavigationCompleted \+= \(_, __\) => ApplyStyleToOverlay\(\);' @'
WatchAnimScript();
            OverlayView.CoreWebView2.NavigationCompleted += async (_, __) =>
            {
                await LoadAnimScriptAsync(false);
                ApplyStyleToOverlay();
            };
'@

Replace-OnceRegex $ovCs "OverlayWindow pass reload callback to WorkbenchWindow" 'LoadAnimScriptAsync\(true\)' `
    'ExitApp\s*\);' @'
ExitApp,
                () => _ = LoadAnimScriptAsync(true)
            );
'@

Replace-OnceRegex $ovCs "OverlayWindow ExitApp dispose anim watcher" '_animWatcher\?\.Dispose\(\)' `
    'try \{ _hotkeys\?\.Dispose\(\); \} catch \{ \}' @'
try { _animReloadTimer?.Dispose(); _animWatcher?.Dispose(); } catch { }
            try { _hotkeys?.Dispose(); } catch { }
'@

# 4. WorkbenchWindow.xaml: add Typewriter + FlushDelay UI and script buttons
$wbXaml = Join-Path $appDir "WorkbenchWindow.xaml"
$animSectionXaml = U (@'
<CheckBox x:Name="ShowOnStartBox" Style="{StaticResource JbCheckBox}" Content="\u542f\u52a8\u65f6\u81ea\u52a8\u663e\u793a\u4e3b\u5de5\u4f5c\u53f0" Margin="0,0,0,16" Checked="OptChanged" Unchecked="OptChanged" />

                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,14" />

                        <TextBlock Text="\u6253\u5b57\u673a\u52a8\u753b\u4e0e Hook \u7f13\u51b2" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,10" />
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="Hook \u7f13\u51b2\u5ef6\u8fdf" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="FlushDelayVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="FlushDelaySlider" Style="{StaticResource JbSlider}" Minimum="50" Maximum="1000" TickFrequency="10" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="\u6253\u5b57\u673a\u901f\u5ea6" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="TypewriterSpeedVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="TypewriterSpeedSlider" Style="{StaticResource JbSlider}" Minimum="0" Maximum="80" TickFrequency="1" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <CheckBox x:Name="TypewriterBox" Style="{StaticResource JbCheckBox}" Content="\u542f\u7528\u6253\u5b57\u673a\u52a8\u753b" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="TypewriterFadeBox" Style="{StaticResource JbCheckBox}" Content="\u9010\u5b57\u6de1\u5165\u6548\u679c" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="TypewriterIncBox" Style="{StaticResource JbCheckBox}" Content="\u589e\u91cf\u7eed\u5199\uff08\u5206\u6bb5\u5410\u5b57\u65f6\u4e0d\u4ece\u5934\u91cd\u6253\uff09" Margin="0,0,0,16" Checked="OptChanged" Unchecked="OptChanged" />
'@)

Replace-OnceRegex $wbXaml "WorkbenchWindow.xaml add Typewriter & FlushDelay settings" 'TypewriterSpeedSlider' `
    '<CheckBox x:Name="ShowOnStartBox"[^>]*/>' $animSectionXaml

$animBtnsXaml = U (@'
<Button Content="\u6253\u5f00\u65e5\u5fd7\u76ee\u5f55" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="OpenLogDir_Click" />
                            <Button Content="\u7f16\u8f91\u52a8\u753b\u811a\u672c (overlay_anim.js)" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="EditAnimScript_Click" />
                            <Button Content="\u91cd\u8f7d\u52a8\u753b\u811a\u672c" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="ReloadAnimScript_Click" />
'@)

Replace-OnceRegex $wbXaml "WorkbenchWindow.xaml add script buttons" 'EditAnimScript_Click' `
    '<Button Content="[^"]*" Style="\{StaticResource JbBtn\}" Margin="0,0,8,8" Click="OpenLogDir_Click" />' $animBtnsXaml

# 5. WorkbenchWindow.xaml.cs
$wbCs = Join-Path $appDir "WorkbenchWindow.xaml.cs"
Replace-OnceRegex $wbCs "WorkbenchWindow add _onReloadAnim field" '_onReloadAnim' `
    'private readonly Action _onExit;' @'
private readonly Action _onExit;
        private readonly Action _onReloadAnim;
'@

Replace-OnceRegex $wbCs "WorkbenchWindow add onReloadAnim ctor param" 'Action onReloadAnim' `
    'Action onExit\)' @'
Action onExit,
            Action onReloadAnim = null)
'@

Replace-OnceRegex $wbCs "WorkbenchWindow assign _onReloadAnim" '_onReloadAnim = onReloadAnim;' `
    '_onExit = onExit;' @'
_onExit = onExit;
            _onReloadAnim = onReloadAnim;
'@

Replace-OnceRegex $wbCs "WorkbenchWindow LoadSettingsIntoUI typewriter & flushDelay" 'TypewriterSpeedSlider\.Value' `
    'ShowOnStartBox\.IsChecked = c\.ShowWorkbenchOnStart;' @'
ShowOnStartBox.IsChecked = c.ShowWorkbenchOnStart;
            FlushDelaySlider.Value = Math.Clamp(c.FlushDelay, 50, 1000);
            TypewriterSpeedSlider.Value = Math.Clamp(c.TypewriterSpeedMs, 0, 80);
            TypewriterBox.IsChecked = c.TypewriterEnabled;
            TypewriterFadeBox.IsChecked = c.TypewriterFade;
            TypewriterIncBox.IsChecked = c.TypewriterIncremental;
'@

Replace-OnceRegex $wbCs "WorkbenchWindow UpdateSettingLabels typewriter & flushDelay" 'TypewriterSpeedVal\.Text' `
    'MaxWidthVal\.Text = \$"\{\(int\)MaxWidthSlider\.Value\}px";' @'
MaxWidthVal.Text = $"{(int)MaxWidthSlider.Value}px";
            FlushDelayVal.Text = $"{(int)FlushDelaySlider.Value}ms";
            TypewriterSpeedVal.Text = $"{(int)TypewriterSpeedSlider.Value}ms";
'@

Replace-OnceRegex $wbCs "WorkbenchWindow SetChanged save typewriter & flushDelay" 'c\.TypewriterSpeedMs =' `
    'c\.MaxWidth = \(int\)MaxWidthSlider\.Value;' @'
c.MaxWidth = (int)MaxWidthSlider.Value;
            c.TypewriterSpeedMs = (int)TypewriterSpeedSlider.Value;
            int newDelay = (int)FlushDelaySlider.Value;
            if (c.FlushDelay != newDelay)
                _hook.ApplySettings(c.Codepage, newDelay);
'@

Replace-OnceRegex $wbCs "WorkbenchWindow OptChanged save typewriter options" 'c\.TypewriterEnabled =' `
    'c\.ShowWorkbenchOnStart = ShowOnStartBox\.IsChecked == true;' @'
c.ShowWorkbenchOnStart = ShowOnStartBox.IsChecked == true;
            c.TypewriterEnabled = TypewriterBox.IsChecked == true;
            c.TypewriterFade = TypewriterFadeBox.IsChecked == true;
            c.TypewriterIncremental = TypewriterIncBox.IsChecked == true;
'@

Replace-OnceRegex $wbCs "WorkbenchWindow add EditAnimScript_Click & ReloadAnimScript_Click" 'EditAnimScript_Click' `
    'private void OpenLogDir_Click' @'
private void EditAnimScript_Click(object sender, RoutedEventArgs e)
        {
            string p = Path.Combine(AppContext.BaseDirectory, "overlay_anim.js");
            if (!File.Exists(p)) _onReloadAnim?.Invoke();
            Process.Start(new ProcessStartInfo("notepad.exe", $"\"{p}\"") { UseShellExecute = true });
        }
        private void ReloadAnimScript_Click(object sender, RoutedEventArgs e) => _onReloadAnim?.Invoke();
        private void OpenLogDir_Click
'@

# 6. Publish
Write-Host "Publishing..." -ForegroundColor Cyan
& (Join-Path $root "publish.ps1")