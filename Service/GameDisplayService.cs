using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace PetitPlanetFPSUnlocker.Service
{
    /// <summary>
    /// 窗口化自定义分辨率。
    ///
    /// 本作（Unity 2022.3.43f1 + miHoYo 自定义 player）实测行为：
    ///   · 启动后约 6 秒，游戏会把「自己的显示设置」应用一次：全屏模式 + 分辨率。
    ///     这次应用会无视 -screen-width/-screen-height，也会覆盖 PlayerPrefs 里的 Screenmanager 值。
    ///   · 之后它不再主动改；但在它应用之前做的任何尺寸/模式改动都会被覆盖。
    ///
    /// 因此可行做法（已实测通过，见 README「自定义分辨率」）：
    ///   1. 启动前把偏好写成「窗口化」：Screenmanager Fullscreen mode = 3（Windowed），
    ///      并把游戏自己设置存储 GeneralLocalData_22_v1 里 SaveDataItems 的 key 403 置 1。
    ///      只写 Screenmanager 时，游戏在 T+6.3s 仍会拉回无边框全屏。
    ///   2. 启动后等它应用完（尺寸稳定 ~2.5s 且已过启动期），再 SetWindowPos 改客户区尺寸。
    ///      在 1.7s 改会被覆盖，在 11s 改则稳定保持。
    ///   3. 退出后把偏好还原，避免影响用户平时直接启动游戏。
    /// </summary>
    public sealed class GameDisplayService : IDisposable
    {
        private const string FallbackSubKey = @"Software\miHoYo\星布谷地";
        private const string LocalDataJsonRegex = @"^GeneralLocalData_22_v1_h\d+$";
        // 游戏自己那份「全屏 = 1 / 窗口化 = 0」的标志（实测：在游戏内切全屏会 0→1）
        private const string LocalDataFullscreenRegex = @"^GeneralLocalData_1005_h\d+$";
        private const int FullscreenModeWindowed = 3; // Unity FullScreenMode: Exclusive=0 / FullScreenWindow=1 / Maximized=2 / Windowed=3
        private const int LocalDataWindowedKey = 403;

        // 这些值的名字带 Unity 的哈希后缀（_h123456789），运行时按前缀匹配
        private const string ModeName = "Screenmanager Fullscreen mode";
        private const string UseNativeName = "Screenmanager Resolution Use Native";
        private const string WidthName = "Screenmanager Resolution Width";
        private const string HeightName = "Screenmanager Resolution Height";
        private const string WindowWidthName = "Screenmanager Resolution Window Width";
        private const string WindowHeightName = "Screenmanager Resolution Window Height";

        private sealed record SavedValue(string Name, RegistryValueKind Kind, object Value);

        private readonly object _gate = new();
        private readonly List<SavedValue> _saved = new();
        private bool _hasPendingRestore;

        public GameDisplayService()
        {
            // 兜底：工具被关掉时尽量把游戏偏好还原
            AppDomain.CurrentDomain.ProcessExit += (_, _) => Restore();
        }

        public bool HasPendingRestore
        {
            get { lock (_gate) return _hasPendingRestore; }
        }

        /// <summary>
        /// 把游戏偏好改成「窗口化 + 目标分辨率」。不改显示器、不改游戏文件。
        /// </summary>
        public bool PrepareWindowed(string gamePath, int width, int height, out string error)
        {
            lock (_gate) {
                error = string.Empty;

                var subKey = ResolveSubKey(gamePath);
                if (subKey == null) {
                    error = L10n.T(
                        $"Cannot find the game settings in the registry (Software\\miHoYo\\...).\r\nStart the game once manually, then try again.",
                        $"注册表里找不到游戏设置（Software\\miHoYo\\...）。\r\n请先手动启动一次游戏，再回来重试。");
                    return false;
                }

                using var key = Registry.CurrentUser.OpenSubKey(subKey, writable: true);
                if (key == null) {
                    error = L10n.T($"Cannot open HKCU\\{subKey} for writing.", $"无法写入 HKCU\\{subKey}。");
                    return false;
                }

                var modeValue = FindValue(key, ModeName);
                var jsonValue = FindValue(key, null, LocalDataJsonRegex);
                if (modeValue == null || jsonValue == null) {
                    error = L10n.T(
                        "The game has not stored its display settings yet.\r\nStart the game once manually (let it reach the title screen), then try again.",
                        "游戏还没有写入过显示设置。\r\n请先手动启动一次游戏（进到标题界面即可），再回来重试。");
                    return false;
                }

                try {
                    if (!_hasPendingRestore) {
                        // 只在第一次准备时记录原始值，避免连续启动把自定义状态当成"原状"
                        _saved.Clear();
                        _savedSubKey = subKey;
                        foreach (var name in new[] {
                                     ModeName, UseNativeName, WidthName, HeightName, WindowWidthName, WindowHeightName })
                        {
                            var found = FindValue(key, name);
                            if (found != null)
                                _saved.Add(new SavedValue(found, key.GetValueKind(found), key.GetValue(found)!));
                        }
                        _saved.Add(new SavedValue(jsonValue, key.GetValueKind(jsonValue), key.GetValue(jsonValue)!));

                        var fullscreenValue = FindValue(key, null, LocalDataFullscreenRegex);
                        if (fullscreenValue != null)
                            _saved.Add(new SavedValue(fullscreenValue, key.GetValueKind(fullscreenValue), key.GetValue(fullscreenValue)!));
                    }

                    // width/height 为 0 表示只切窗口化、不改分辨率（保留游戏自己的尺寸）
                    if (width > 0 && height > 0) {
                        SetDword(key, WidthName, width);
                        SetDword(key, HeightName, height);
                        SetDword(key, WindowWidthName, width);
                        SetDword(key, WindowHeightName, height);
                        SetDword(key, UseNativeName, 0);
                    }
                    SetDword(key, ModeName, FullscreenModeWindowed);

                    var localFullscreen = FindValue(key, null, LocalDataFullscreenRegex);
                    if (localFullscreen != null)
                        key.SetValue(localFullscreen, 0, RegistryValueKind.DWord);

                    if (!PatchLocalDataWindowedFlag(key, jsonValue, out var jsonError)) {
                        error = jsonError;
                        RestoreLocked();
                        return false;
                    }

                    _hasPendingRestore = true;
                    return true;
                }
                catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or System.IO.IOException) {
                    error = L10n.T($"Failed to write the game settings: {ex.Message}",
                                   $"写入游戏设置失败：{ex.Message}");
                    RestoreLocked();
                    return false;
                }
            }
        }

        /// <summary>还原启动前备份的游戏显示设置</summary>
        public void Restore()
        {
            lock (_gate) RestoreLocked();
        }

        public void Dispose() => Restore();

        private void RestoreLocked()
        {
            if (!_hasPendingRestore)
                return;
            _hasPendingRestore = false;

            try {
                var subKey = _savedSubKey;
                if (subKey == null)
                    return;
                using var key = Registry.CurrentUser.OpenSubKey(subKey, writable: true);
                if (key == null)
                    return;
                foreach (var saved in _saved) {
                    if (saved.Value == null) {
                        key.DeleteValue(saved.Name, throwOnMissingValue: false);
                        continue;
                    }
                    key.SetValue(saved.Name, saved.Value, saved.Kind);
                }
            }
            catch {
                // 还原失败就算了，用户的游戏偏好顶多是窗口化
            }
            finally {
                _saved.Clear();
                _savedSubKey = null;
            }
        }

        private string? _savedSubKey;

        // ---------- JSON：把 SaveDataItems 里 key 403 置 1（窗口化） ----------

        private bool PatchLocalDataWindowedFlag(RegistryKey key, string valueName, out string error)
        {
            error = string.Empty;
            if (key.GetValue(valueName) is not byte[] raw) {
                error = L10n.T("Unexpected local-data value.", "本地设置值格式异常。");
                return false;
            }

            var text = Encoding.UTF8.GetString(raw);
            var pattern = new Regex($@"(""key"":\s*{LocalDataWindowedKey},\s*""value"":\s*)(\d+)");
            if (!pattern.IsMatch(text)) {
                error = L10n.T(
                    "The game's local settings no longer contain the expected display flag (key 403).\r\nThis usually means the game was updated; the tool needs an update too.",
                    "游戏的本地设置里找不到预期的显示标志（key 403）。\r\n通常是游戏版本更新了，工具需要同步适配。");
                return false;
            }

            var patched = pattern.Replace(text, "${1}1");
            if (patched == text)
                return true; // 已经是窗口化

            key.SetValue(valueName, Encoding.UTF8.GetBytes(patched), RegistryValueKind.Binary);
            return true;
        }

        // ---------- 注册表辅助 ----------

        private static string? ResolveSubKey(string gamePath)
        {
            // 优先从 app.info 读公司/产品名：<GameDir>\<exe 名>_Data\app.info，两行分别是 company / product
            // 数据目录名跟着 exe 名走（改名启动时是 anselintegrationtestapp_Data），所以两套都试
            try {
                if (!string.IsNullOrWhiteSpace(gamePath)) {
                    var dir = System.IO.Path.GetDirectoryName(gamePath);
                    if (!string.IsNullOrWhiteSpace(dir)) {
                        var exeName = System.IO.Path.GetFileNameWithoutExtension(gamePath);
                        var info = FindAppInfo(dir, exeName);
                        if (info != null) {
                            var lines = System.IO.File.ReadAllLines(info);
                            if (lines.Length >= 2 && !string.IsNullOrWhiteSpace(lines[0]) && !string.IsNullOrWhiteSpace(lines[1])) {
                                var candidate = $@"Software\{lines[0].Trim()}\{lines[1].Trim()}";
                                using var probe = Registry.CurrentUser.OpenSubKey(candidate);
                                if (probe != null)
                                    return candidate;
                            }
                        }
                    }
                }
            }
            catch {
                // 读不到就退回固定路径
            }

            using var fallback = Registry.CurrentUser.OpenSubKey(FallbackSubKey);
            return fallback != null ? FallbackSubKey : null;
        }

        /// <summary>找 app.info：先按 exe 名推数据目录，找不到再退回官方目录名</summary>
        private static string? FindAppInfo(string gameDir, string? exeName)
        {
            var names = new List<string>();
            if (!string.IsNullOrWhiteSpace(exeName))
                names.Add(exeName + "_Data");
            if (!names.Contains("PetitPlanet_Data"))
                names.Add("PetitPlanet_Data");

            foreach (var name in names) {
                var info = System.IO.Path.Combine(gameDir, name, "app.info");
                if (System.IO.File.Exists(info))
                    return info;
            }

            return null;
        }

        private static string? FindValue(RegistryKey key, string? prefix, string? regex = null)
        {
            var rx = regex != null ? new Regex(regex) : null;
            foreach (var name in key.GetValueNames()) {
                if (rx != null) {
                    if (rx.IsMatch(name))
                        return name;
                    continue;
                }
                if (prefix == null)
                    continue;
                // Screenmanager XXX_h123456：前缀完全相同 + 哈希后缀
                // 注意不能只用 StartsWith，会误命中 "Screenmanager Resolution Width Default_h..."
                if (Regex.IsMatch(name, "^" + Regex.Escape(prefix) + @"_h\d+$"))
                    return name;
            }
            return null;
        }

        private static void SetDword(RegistryKey key, string prefix, int value)
        {
            var name = FindValue(key, prefix);
            if (name == null)
                return;
            key.SetValue(name, value, RegistryValueKind.DWord);
        }

        // ---------- 窗口尺寸 ----------

        private const uint SWP_SHOWWINDOW = 0x0040;
        private const int GWL_STYLE = -16;
        private const int WS_POPUP = unchecked((int)0x80000000);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder name, int count);
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int index);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);
        private const int SM_CXSCREEN = 0;
        private const int SM_CYSCREEN = 1;

        public static IntPtr FindGameWindow(Process process)
        {
            var found = IntPtr.Zero;
            try {
                EnumWindows((hWnd, _) => {
                    GetWindowThreadProcessId(hWnd, out var pid);
                    if (pid != (uint)process.Id)
                        return true;
                    var cls = new StringBuilder(64);
                    GetClassName(hWnd, cls, cls.Capacity);
                    if (cls.ToString() != "UnityWndClass" || !IsWindowVisible(hWnd))
                        return true;
                    found = hWnd;
                    return false;
                }, IntPtr.Zero);
            }
            catch {
                // 进程退出等情况忽略
            }
            return found;
        }

        /// <summary>当前客户区尺寸；拿不到返回 (0,0)</summary>
        public static (int Width, int Height) GetClientSize(Process process)
        {
            var hWnd = FindGameWindow(process);
            if (hWnd == IntPtr.Zero)
                return (0, 0);
            if (!GetClientRect(hWnd, out var client))
                return (0, 0);
            return (client.Right - client.Left, client.Bottom - client.Top);
        }

        public static bool IsFullscreenWindow(Process process)
        {
            var hWnd = FindGameWindow(process);
            if (hWnd == IntPtr.Zero)
                return false;
            // 无边框窗口（WS_POPUP）和全屏窗口样式相同，只能靠尺寸区分：
            // 客户区铺满整个屏幕才算全屏，"无边框窗口化"是有明确尺寸的窗口
            if ((GetWindowLong(hWnd, GWL_STYLE) & WS_POPUP) == 0)
                return false;
            if (!GetClientRect(hWnd, out var client))
                return false;
            var screenWidth = GetSystemMetrics(SM_CXSCREEN);
            var screenHeight = GetSystemMetrics(SM_CYSCREEN);
            return client.Right - client.Left >= screenWidth - 8 && client.Bottom - client.Top >= screenHeight - 8;
        }

        /// <summary>
        /// 把游戏窗口客户区改成 width x height（外框差值自动补偿）。
        /// 必须在游戏自己那次设置应用之后调用，否则会被覆盖。
        /// </summary>
        public static bool SetClientSize(Process process, int width, int height)
        {
            var hWnd = FindGameWindow(process);
            if (hWnd == IntPtr.Zero)
                return false;
            if (!GetWindowRect(hWnd, out var window) || !GetClientRect(hWnd, out var client))
                return false;
            if (IsFullscreenWindow(process)) {
                // 还在全屏状态：先不动，等调用方稍后重试
                return false;
            }

            var frameWidth = (window.Right - window.Left) - (client.Right - client.Left);
            var frameHeight = (window.Bottom - window.Top) - (client.Bottom - client.Top);
            return SetWindowPos(hWnd, IntPtr.Zero, window.Left, window.Top, width + frameWidth, height + frameHeight, SWP_SHOWWINDOW);
        }
    }
}
