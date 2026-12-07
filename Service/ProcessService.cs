using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using PetitPlanetFPSUnlocker.Model;
using PetitPlanetFPSUnlocker.Utility;

namespace PetitPlanetFPSUnlocker.Service
{
    /// <summary>
    /// 游戏进程的识别与接管。
    ///
    /// 识别**不再依赖固定进程名**：以前写死 `ProcessName == "PetitPlanet"`，把配置里的
    /// GamePath 换成别的文件名（例如游戏自带的 anselintegrationtestapp.exe）后，进程名
    /// 也跟着变，工具就永远匹配不到、连报错都没有。现在改成按 Unity 窗口类枚举候选进程，
    /// 再用「配置路径 / 同名 exe / 同目录 exe / 旧版进程名」四条规则筛选，最后靠
    /// UnityPlayer.dll 里的特征码确认——命中才写内存。
    /// </summary>
    public class ProcessService
    {
        /// <summary>没有配置路径时兜底用的旧版进程名</summary>
        private const string LegacyProcessName = "PetitPlanet";

        private const string UnityWindowClass = "UnityWndClass";

        /// <summary>启动游戏后多久还没接管成功就提示一次，避免"看起来在跑但没生效"</summary>
        private const int AttachTimeoutSeconds = 20;

        private readonly CancellationTokenSource _cts = new();
        private IntPtr _gameHandle = IntPtr.Zero;
        private int _gamePid = 0;

        private readonly Config _config;
        private readonly MemoryService _memoryService;
        private readonly GameDisplayService _gameDisplayService;
        private readonly DesktopModeService _desktopModeService;
        private DateTime _gameStartedAt = DateTime.MinValue;

        // 启动后等待接管的起点；接管成功或提示过之后清空
        private DateTime _awaitingAttachSince = DateTime.MinValue;
        // 上一次挂载失败的消息，避免每秒弹一次同样的错误框
        private string _lastAttachError = string.Empty;
        private int _lastAttachErrorPid;

        public ProcessService(ConfigService configService, MemoryService memoryService, GameDisplayService gameDisplayService, DesktopModeService desktopModeService)
        {
            _config = configService.Config;
            _memoryService = memoryService;
            _gameDisplayService = gameDisplayService;
            _desktopModeService = desktopModeService;

            _ = Task.Run(UnlockerPoll, _cts.Token);
        }

        public bool StartGame()
        {
            if (!File.Exists(_config.GamePath)) {
                MessageBox.Show(L10n.T("Game path is invalid.", "游戏路径无效。"), L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            if (IsGameRunning()) {
                MessageBox.Show(L10n.T("An instance of the game is already running.", "游戏已在运行中。"), L10n.T("Error", "错误"), MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return false;
            }

            if (_gameHandle != IntPtr.Zero) {
                Native.CloseHandle(_gameHandle);
                _gameHandle = IntPtr.Zero;
            }

            STARTUPINFO si = new();
            var gameFolder = Path.GetDirectoryName(_config.GamePath);

            // 需要游戏以窗口方式运行时，得先改它自己的显示设置：
            // 只靠启动参数/PlayerPrefs 会被它启动约 6 秒后自己那次应用覆盖掉。
            var wantWindowedDisplay = !_config.Fullscreen && (_config.UseCustomRes || _config.BorderlessWindowed);
            if (wantWindowedDisplay &&
                !_gameDisplayService.PrepareWindowed(
                    _config.GamePath,
                    _config.UseCustomRes ? _config.CustomResX : 0,
                    _config.UseCustomRes ? _config.CustomResY : 0,
                    out var displayError)) {
                MessageBox.Show(displayError, L10n.T("Display mode", "显示模式"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!Native.CreateProcess(_config.GamePath, BuildCommandLine(), IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, gameFolder, ref si, out var pi)) {
                _gameDisplayService.Restore();
                MessageBox.Show(
                    L10n.T($"CreateProcess failed ({Marshal.GetLastWin32Error()}){Environment.NewLine} {Marshal.GetLastPInvokeErrorMessage()}",
                           $"创建游戏进程失败 ({Marshal.GetLastWin32Error()}){Environment.NewLine} {Marshal.GetLastPInvokeErrorMessage()}"),
                    L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            _gamePid = pi.dwProcessId;
            _gameHandle = pi.hProcess;
            _gameStartedAt = DateTime.UtcNow;

            // 从这一刻开始等接管；超时还没挂上就提示，不再静默失败
            _awaitingAttachSince = DateTime.UtcNow;
            _lastAttachError = string.Empty;
            _lastAttachErrorPid = 0;

            Native.CloseHandle(pi.hThread);

            // 全屏 + 自定义分辨率：启动后立刻把桌面切到目标分辨率（自动选最高刷新率的模式）。
            // 放在 CreateProcess 之后是为了避开 UnlockerPoll 的空转分支（游戏进程不在时会把
            // 显示状态还原）；本作的无边框全屏窗口会跟随桌面模式，切换晚于进程创建也来得及
            // （它自己那次显示设置应用在 T+6s，且运行中也跟随桌面模式切换，实测）。
            if (_config.Fullscreen && _config.UseCustomRes &&
                !_desktopModeService.Switch(_config.CustomResX, _config.CustomResY, _config.MonitorNum, out var modeError)) {
                MessageBox.Show(modeError, L10n.T("Display mode", "显示模式"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            return true;
        }

        public void OnFormClosing()
        {
            _cts.Cancel();
            _gameDisplayService.Restore();
            _desktopModeService.Restore();
            if (_gameHandle != IntPtr.Zero)
                Native.CloseHandle(_gameHandle);
            _memoryService.Dispose();
        }

        private bool IsGameRunning()
        {
            if (_gameHandle == IntPtr.Zero)
                return false;

            if (!Native.GetExitCodeProcess(_gameHandle, out var exitCode))
                return false;

            return exitCode == 259; // STILL_ACTIVE
        }

        private async Task UnlockerPoll()
        {
            while (!_cts.IsCancellationRequested) {
                if (!await DelayAsync(1000))
                    return;

                var candidates = FindGameCandidates(_config.GamePath);
                if (candidates.Count == 0) {
                    // 按窗口识别时，进程起来到窗口出现之间有若干秒空档；这段时间**不能**还原显示状态，
                    // 否则刚在 StartGame 里切好的桌面模式/游戏窗口偏好会被立刻撤销。
                    if (_awaitingAttachSince == DateTime.MinValue) {
                        // 没有在等接管的进程：外部启动的游戏已退出，还原显示状态
                        _gameDisplayService.Restore();
                        _desktopModeService.Restore();
                    }
                    else if (!IsGameRunning()) {
                        // 工具启动的进程已经退出，且始终没挂上：还原并明确报错，别静默
                        _gameDisplayService.Restore();
                        _desktopModeService.Restore();
                        ReportLaunchedGameExited();
                    }

                    CheckAttachTimeout();
                    continue;
                }

                // 等窗口真正开始绘制：Unity 会先建窗口再出画面，太早挂载读到的是没初始化的状态
                var ready = candidates.Where(x => ProcessUtils.IsWindowDrawing(x.Window)).ToList();
                if (ready.Count == 0) {
                    CheckAttachTimeout();
                    continue;
                }

                if (TryAttach(ready) is not { } attached)
                    continue;

                Process? process;
                try {
                    process = Process.GetProcessById(attached.Pid);
                }
                catch {
                    process = null;
                }

                if (process == null) {
                    _memoryService.OnGameExit();
                    continue;
                }

                _memoryService.SetPriority(_config.Priority);

                _awaitingAttachSince = DateTime.MinValue;
                _lastAttachError = string.Empty;
                _lastAttachErrorPid = 0;

                // 自定义分辨率：等游戏自己那次设置应用完，再把窗口改到目标尺寸
                if (_gameDisplayService.HasPendingRestore && _config.UseCustomRes)
                    _ = Task.Run(() => ApplyCustomWindowSizeAsync(process));

                while (!_cts.IsCancellationRequested) {
                    _memoryService.Update();
                    if (process.HasExited)
                        break;
                    if (!await DelayAsync(250))
                        break;
                }

                _memoryService.OnGameExit();
                _gameDisplayService.Restore();
                _desktopModeService.Restore();

                if (_gameHandle != IntPtr.Zero && _config.AutoClose) {
                    Application.Exit();
                    return;
                }

                if (!await DelayAsync(5000))
                    return;
            }
        }

        /// <summary>
        /// 枚举所有 Unity 顶层窗口，按配置路径筛出"这是我们的游戏"的候选进程，按可信度排序。
        /// 排序是为了：配置路径精确命中的优先于同目录的同名副本，避免误挂别的 Unity 游戏。
        /// 静态方法，方便脱离轮询单独验证识别规则。
        /// </summary>
        private static List<GameCandidate> FindGameCandidates(string? gamePath)
        {
            var configuredPath = gamePath ?? string.Empty;
            var configuredName = configuredPath.Length == 0 ? string.Empty : Path.GetFileNameWithoutExtension(configuredPath);
            var configuredDir = configuredPath.Length == 0 ? string.Empty : Path.GetDirectoryName(configuredPath) ?? string.Empty;

            var candidates = new List<GameCandidate>();
            var seenPids = new HashSet<int>();

            Native.EnumWindows((hWnd, _) => {
                if (!Native.IsWindowVisible(hWnd))
                    return true;

                var className = new StringBuilder(64);
                Native.GetClassName(hWnd, className, className.Capacity);
                if (className.ToString() != UnityWindowClass)
                    return true;

                Native.GetWindowThreadProcessId(hWnd, out var rawPid);
                if (rawPid == 0 || !seenPids.Add((int)rawPid))
                    return true;

                var path = ProcessUtils.GetProcessPath((int)rawPid);
                if (path.Length == 0)
                    return true; // 拿不到映像路径就无法确认身份，跳过

                var exeName = Path.GetFileNameWithoutExtension(path);
                var exeDir = Path.GetDirectoryName(path) ?? string.Empty;

                var rank = MatchRank(path, exeName, exeDir, configuredPath, configuredName, configuredDir);
                if (rank == int.MaxValue)
                    return true;

                candidates.Add(new GameCandidate((int)rawPid, hWnd, path, rank));
                return true;
            }, IntPtr.Zero);

            return candidates.OrderBy(x => x.Rank).ToList();
        }

        /// <summary>越小越可信；int.MaxValue 表示不是我们的游戏</summary>
        private static int MatchRank(string path, string exeName, string exeDir, string configuredPath, string configuredName, string configuredDir)
        {
            // 1. 配置里写的那个文件本身
            if (configuredPath.Length > 0 && path.Equals(configuredPath, StringComparison.OrdinalIgnoreCase))
                return 0;

            // 2. 与配置同名的 exe（换了目录也能认）
            if (configuredName.Length > 0 && exeName.Equals(configuredName, StringComparison.OrdinalIgnoreCase))
                return 1;

            // 3. 与配置同目录的 exe：用启动器直接开游戏时，跑的是同目录的另一个主程序
            if (configuredDir.Length > 0 && exeDir.Equals(configuredDir, StringComparison.OrdinalIgnoreCase))
                return 2;

            // 4. 旧版兜底：没配路径时仍然认 PetitPlanet
            if (exeName.Equals(LegacyProcessName, StringComparison.OrdinalIgnoreCase))
                return 3;

            return int.MaxValue;
        }

        /// <summary>
        /// 按优先级依次尝试挂载：OpenProcess → 找 UnityPlayer.dll → 特征码命中 → 值域校验。
        /// 只有特征码真命中才算挂上，所以候选里混进别的 Unity 游戏也不会被误写。
        /// </summary>
        private GameCandidate? TryAttach(List<GameCandidate> candidates)
        {
            var lastError = string.Empty;
            var lastPid = 0;

            foreach (var candidate in candidates) {
                if (_cts.IsCancellationRequested)
                    return null;

                if (_memoryService.Start(candidate.Pid, candidate.Path))
                    return candidate;

                lastError = _memoryService.LastError;
                lastPid = candidate.Pid;
            }

            // 同一个进程的同一种失败只报一次，避免每秒刷屏
            if (lastError.Length > 0 && (lastPid != _lastAttachErrorPid || lastError != _lastAttachError)) {
                _lastAttachErrorPid = lastPid;
                _lastAttachError = lastError;
                // 已经把具体原因告诉用户了，不必再叠加一条"超时没接管"的提示
                _awaitingAttachSince = DateTime.MinValue;
                MessageBox.Show(
                    lastError + Environment.NewLine + Environment.NewLine +
                    L10n.T("Please verify the game path (PetitPlanet.exe) in Options → Setup.",
                           "请在 选项 → 路径设置 里确认游戏路径（PetitPlanet.exe）。"),
                    L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return null;
        }

        /// <summary>启动游戏后一直没接管成功：明确告诉用户，别再静默</summary>
        private void CheckAttachTimeout()
        {
            if (_awaitingAttachSince == DateTime.MinValue)
                return;

            if ((DateTime.UtcNow - _awaitingAttachSince).TotalSeconds < AttachTimeoutSeconds)
                return;

            _awaitingAttachSince = DateTime.MinValue;

            MessageBox.Show(
                L10n.T(
                    $"The game was started, but it could not be hooked within {AttachTimeoutSeconds} seconds.{Environment.NewLine}{Environment.NewLine}" +
                    $"Make sure the path in Options → Setup points to the game's own executable (the .exe next to the <name>_Data folder), " +
                    $"and that the game window is actually visible.{Environment.NewLine}{Environment.NewLine}" +
                    $"Current path:{Environment.NewLine}{_config.GamePath}",
                    $"游戏已启动，但 {AttachTimeoutSeconds} 秒内没能接管。{Environment.NewLine}{Environment.NewLine}" +
                    $"请确认 选项 → 路径设置 指向的是游戏自己的主程序（与 <名字>_Data 文件夹同目录的那个 exe），" +
                    $"并且游戏窗口确实显示出来了。{Environment.NewLine}{Environment.NewLine}" +
                    $"当前路径：{Environment.NewLine}{_config.GamePath}"),
                L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        /// <summary>工具启动的游戏在接管前就退出了：多半是路径或启动参数不对</summary>
        private void ReportLaunchedGameExited()
        {
            _awaitingAttachSince = DateTime.MinValue;

            MessageBox.Show(
                L10n.T(
                    $"The game process exited before it could be hooked.{Environment.NewLine}{Environment.NewLine}" +
                    $"Check that the path in Options → Setup is the game's own executable (the .exe next to the <name>_Data folder), " +
                    $"and that it starts correctly when launched on its own.{Environment.NewLine}{Environment.NewLine}" +
                    $"Current path:{Environment.NewLine}{_config.GamePath}",
                    $"游戏进程在接管前就退出了。{Environment.NewLine}{Environment.NewLine}" +
                    $"请确认 选项 → 路径设置 指向的是游戏自己的主程序（与 <名字>_Data 文件夹同目录的那个 exe），" +
                    $"并且这个程序单独启动时能正常进入游戏。{Environment.NewLine}{Environment.NewLine}" +
                    $"当前路径：{Environment.NewLine}{_config.GamePath}"),
                L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private async Task<bool> DelayAsync(int milliseconds)
        {
            try {
                await Task.Delay(milliseconds, _cts.Token);
                return true;
            }
            catch (OperationCanceledException) {
                return false;
            }
        }

        /// <summary>
        /// 本作启动约 6 秒后会用「游戏内显示设置」把自己的分辨率再应用一次，
        /// 在那之前对窗口做的任何尺寸改动都会被覆盖（实测：1.7s 改 → 6.9s 被改回；
        /// 11s 改 → 稳定保持）。所以这里等它应用完再动手，必要时补几次。
        /// </summary>
        private async Task ApplyCustomWindowSizeAsync(Process process)
        {
            var targetWidth = _config.CustomResX;
            var targetHeight = _config.CustomResY;
            if (targetWidth <= 0 || targetHeight <= 0)
                return;

            var startedAt = _gameStartedAt == DateTime.MinValue ? DateTime.UtcNow : _gameStartedAt;
            var lastSize = string.Empty;
            var stableSince = DateTime.UtcNow;

            try {
                // 窗口出现 + 尺寸稳定 2.5 秒 + 距启动至少 7 秒，才算游戏自己应用完了
                while (!_cts.IsCancellationRequested && !process.HasExited) {
                    var (width, height) = GameDisplayService.GetClientSize(process);
                    if (width > 0) {
                        var size = $"{width}x{height}";
                        if (size != lastSize) {
                            lastSize = size;
                            stableSince = DateTime.UtcNow;
                        }
                        else if ((DateTime.UtcNow - startedAt).TotalSeconds >= 7 &&
                                 (DateTime.UtcNow - stableSince).TotalSeconds >= 2.5) {
                            break;
                        }
                    }
                    await Task.Delay(300, _cts.Token);
                }

                for (var attempt = 0; attempt < 3; attempt++) {
                    if (_cts.IsCancellationRequested || process.HasExited)
                        return;

                    if (GameDisplayService.SetClientSize(process, targetWidth, targetHeight)) {
                        await Task.Delay(2500, _cts.Token);
                        var (width, height) = GameDisplayService.GetClientSize(process);
                        if (width == targetWidth && height == targetHeight)
                            return;
                    }
                    await Task.Delay(1000, _cts.Token);
                }
            }
            catch (OperationCanceledException) {
                // 工具正在退出，正常路径
            }
            catch {
                // 窗口操作失败不影响帧率解锁，静默忽略
            }
        }

        private sealed record GameCandidate(int Pid, IntPtr Window, string Path, int Rank);

        private string BuildCommandLine()
        {
            string commandLine = $"{_config.GamePath} ";

            // -screen-width/-screen-height 本作不认（实测），分辨率由 GameDisplayService 改窗口实现；
            // 这两个参数保留只为兼容其它 Unity 构建
            if (_config.UseCustomRes)
                commandLine += $"-screen-width {_config.CustomResX} -screen-height {_config.CustomResY} ";

            // 窗口化 + 自定义分辨率时用无边框窗口（-popupwindow 是 Unity 原生开关，实测生效）
            if (_config.BorderlessWindowed && !_config.Fullscreen)
                commandLine += "-popupwindow ";

            commandLine += $"-screen-fullscreen {(_config.Fullscreen ? 1 : 0)} ";
            if (_config.Fullscreen)
                commandLine += $"-window-mode {(_config.IsExclusiveFullscreen ? "exclusive" : "borderless")} ";

            commandLine += $"-monitor {_config.MonitorNum} ";
            commandLine += $"{_config.AdditionalCommandLine} ";
            return commandLine;
        }
    }
}
