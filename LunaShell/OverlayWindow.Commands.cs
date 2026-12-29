using System.Collections.Generic;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private List<PaletteCommand> BuildCommands() => new List<PaletteCommand>
        {
            new PaletteCommand { Icon = "🎮", Title = "游戏库（转区启动 / VNDB / 封面）", Subtitle = "管理游戏与专属文本脚本", Shortcut = SharedWebViewEnv.GetHotkey("open_workbench"), Keywords = "game library vndb le launch", Run = () => _wbWin.SwitchPage("games") },
            new PaletteCommand { Icon = "🔌", Title = "Hook 工作台（附加游戏 / 线程）", Subtitle = "管理进程注入与 HookCode", Keywords = "hook attach game", Run = () => _wbWin.SwitchPage("hook") },
            new PaletteCommand { Icon = "📜", Title = "台词数据库 (SQLite Backlog)", Subtitle = "搜索 / 导出 / 回看历史句", Keywords = "history backlog log db sqlite", Run = () => _wbWin.SwitchPage("history") },
            new PaletteCommand { Icon = "⛶", Title = "用 Magpie 缩放 / 切换全屏游戏", Subtitle = "启动 Magpie 并对游戏窗口触发缩放", Shortcut = SharedWebViewEnv.GetHotkey("toggle_magpie"), Keywords = "magpie scale fullscreen", Run = ToggleMagpieScaling },
            new PaletteCommand { Icon = "🌐", Title = "打开多标签内置浏览器 (VNDB / Bangumi)", Subtitle = "新窗口浏览 VNDB / Bangumi（记住密码 + 高清原图）", Keywords = "browser web vndb bangumi tab", Run = () => WebBrowserWindow.OpenUrl("https://vndb.org/") },
            new PaletteCommand { Icon = "📖", Title = "打开零AI分屏查词浏览器", Subtitle = "Yomitan + Google纯网页", Shortcut = SharedWebViewEnv.GetHotkey("toggle_dict"), Keywords = "dict browser search yomitan", Run = () => _ = DoLookupAsync("") },
            new PaletteCommand { Icon = "⚙", Title = "打开设置中心（外观/动画/LE/快捷键）", Subtitle = "自定义全局快捷键与转区启动器", Keywords = "settings config font hotkey le", Run = () => _wbWin.SwitchPage("settings") },
            new PaletteCommand { Icon = "◫", Title = "显示 / 隐藏悬浮原文窗", Subtitle = "切换游戏内悬浮显示", Shortcut = SharedWebViewEnv.GetHotkey("toggle_overlay"), Keywords = "overlay toggle hide show", Run = ToggleOverlay },
            new PaletteCommand { Icon = "➡", Title = "切换悬浮窗鼠标穿透", Subtitle = "防止误点悬浮窗遮挡游戏操作", Shortcut = SharedWebViewEnv.GetHotkey("toggle_passthrough"), Keywords = "passthrough click through", Run = ToggleClickThrough },
            new PaletteCommand { Icon = "⏯", Title = "暂停 / 恢复 Hook 捕获", Subtitle = "临时冻结当前台词显示", Shortcut = SharedWebViewEnv.GetHotkey("toggle_pause_hook"), Keywords = "pause resume hook", Run = TogglePauseHook },
            new PaletteCommand { Icon = "📷", Title = "截图", Subtitle = "发送自定义截图快捷键", Shortcut = SharedWebViewEnv.GetHotkey("screenshot"), Keywords = "screenshot shot", Run = SendScreenshotSafe },
            new PaletteCommand { Icon = "⧉", Title = "复制当前台词", Subtitle = "复制最终台词到剪贴板", Shortcut = SharedWebViewEnv.GetHotkey("copy_line"), Keywords = "copy", Run = CopyCurrentLine },
            new PaletteCommand { Icon = "🔁", Title = "重跑当前句文本脚本", Subtitle = "用当前游戏 JS 脚本重新处理最近裸文本", Shortcut = SharedWebViewEnv.GetHotkey("reprocess_line"), Keywords = "reprocess script test", Run = ReprocessLastLine },
            new PaletteCommand { Icon = "🧩", Title = "打开文本脚本编辑器与沙盒", Subtitle = "针对当前游戏编辑并测试裸文本处理脚本", Shortcut = SharedWebViewEnv.GetHotkey("edit_game_script"), Keywords = "script js edit sandbox", Run = EditCurrentGameScript },
            new PaletteCommand { Icon = "⏮", Title = "回到最新台词", Subtitle = "退出历史回看状态", Shortcut = SharedWebViewEnv.GetHotkey("latest_line"), Keywords = "latest reset backlog", Run = JumpToLatestLine },
            new PaletteCommand { Icon = "📌", Title = "切换悬浮窗置顶", Subtitle = "开关 Topmost", Shortcut = SharedWebViewEnv.GetHotkey("toggle_topmost"), Keywords = "topmost pin", Run = ToggleTopmost },
            new PaletteCommand { Icon = "⌖", Title = "重置悬浮窗位置", Subtitle = "将悬浮窗移回主屏底部居中", Keywords = "reset position move", Run = ResetPosition },
            new PaletteCommand { Icon = "⏻", Title = "退出 LunaShell", Subtitle = "断开 Hook 并干净退出", Keywords = "exit quit close", Run = ExitApp }
        };
    }
}