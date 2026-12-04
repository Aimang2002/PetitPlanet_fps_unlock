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
    public class ProcessService
    {
        private readonly CancellationTokenSource _cts = new();
        private IntPtr _gameHandle = IntPtr.Zero;
        private int _gamePid = 0;

        private readonly Config _config;
        private readonly MemoryService _memoryService;
        private readonly GameDisplayService _gameDisplayService;
        private readonly DesktopModeService _desktopModeService;
        private DateTime _gameStartedAt = DateTime.MinValue;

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

                await Task.Delay(1000, _cts.Token);

                // 也支持"先开游戏、后开工具"：只要进程在，就挂上去
                Process? process;
                try {
                    process = Process.GetProcesses().FirstOrDefault(x => x.ProcessName == ProcessName);
                }
                catch {
                    continue;
                }
                if (process == null) {
                    // 游戏没起来（或已退出），别把显示状态留在修改后的样子
                    _gameDisplayService.Restore();
                    _desktopModeService.Restore();
                    continue;
                }

                while (!ProcessUtils.IsWindowDrawing(process.MainWindowHandle) && !_cts.IsCancellationRequested && !process.HasExited)
                    await Task.Delay(1000, _cts.Token);

                var gamePath = _config.GamePath;
                if (string.IsNullOrWhiteSpace(gamePath) || !File.Exists(gamePath)) {
                    // 没配置过路径（或路径已失效）时，直接从进程拿 exe 路径
                    try {
                        gamePath = process.MainModule?.FileName ?? string.Empty;
                    }
                    catch {
                        gamePath = string.Empty;
                    }
                    if (!string.IsNullOrWhiteSpace(gamePath))
                        _config.GamePath = gamePath;
                }

                if (!_memoryService.Start(process.Id, gamePath)) {
                    MessageBox.Show(_memoryService.LastError + Environment.NewLine + Environment.NewLine +
                                    L10n.T("Please verify the game path (PetitPlanet.exe) in Options → Setup.",
                                           "请在 选项 → 路径设置 里确认游戏路径（PetitPlanet.exe）。"),
                        L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                _memoryService.SetPriority(_config.Priority);

                // 自定义分辨率：等游戏自己那次设置应用完，再把窗口改到目标尺寸
                if (_gameDisplayService.HasPendingRestore && _config.UseCustomRes)
                    _ = Task.Run(() => ApplyCustomWindowSizeAsync(process));

                while (!process.HasExited && !_cts.IsCancellationRequested) {
                    _memoryService.Update();
                    await Task.Delay(250, _cts.Token);
                }

                _memoryService.OnGameExit();
                _gameDisplayService.Restore();
                _desktopModeService.Restore();

                if (_gameHandle != IntPtr.Zero && _config.AutoClose) {
                    Application.Exit();
                }

                await Task.Delay(5000, _cts.Token);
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

        private const string ProcessName = "PetitPlanet";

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
