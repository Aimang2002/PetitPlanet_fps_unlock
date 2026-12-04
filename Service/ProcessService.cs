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

        public ProcessService(ConfigService configService, MemoryService memoryService)
        {
            _config = configService.Config;
            _memoryService = memoryService;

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

            if (!Native.CreateProcess(_config.GamePath, BuildCommandLine(), IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, gameFolder, ref si, out var pi)) {
                MessageBox.Show(
                    L10n.T($"CreateProcess failed ({Marshal.GetLastWin32Error()}){Environment.NewLine} {Marshal.GetLastPInvokeErrorMessage()}",
                           $"创建游戏进程失败 ({Marshal.GetLastWin32Error()}){Environment.NewLine} {Marshal.GetLastPInvokeErrorMessage()}"),
                    L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            _gamePid = pi.dwProcessId;
            _gameHandle = pi.hProcess;

            Native.CloseHandle(pi.hThread);
            return true;
        }

        public void OnFormClosing()
        {
            _cts.Cancel();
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
                if (process == null)
                    continue;

                while (!ProcessUtils.IsWindowDrawing(process.MainWindowHandle) && !_cts.IsCancellationRequested)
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

                while (!process.HasExited && !_cts.IsCancellationRequested) {
                    _memoryService.Update();
                    await Task.Delay(250, _cts.Token);
                }

                _memoryService.OnGameExit();

                if (_gameHandle != IntPtr.Zero && _config.AutoClose) {
                    Application.Exit();
                }

                await Task.Delay(5000, _cts.Token);
            }
        }

        private const string ProcessName = "PetitPlanet";

        private string BuildCommandLine()
        {
            string commandLine = $"{_config.GamePath} ";

            // 本作 UnityPlayer 里保留了 screen-* / window-mode / monitor 这些开关（无 popupwindow）
            if (_config.UseCustomRes)
                commandLine += $"-screen-width {_config.CustomResX} -screen-height {_config.CustomResY} ";

            commandLine += $"-screen-fullscreen {(_config.Fullscreen ? 1 : 0)} ";
            if (_config.Fullscreen)
                commandLine += $"-window-mode {(_config.IsExclusiveFullscreen ? "exclusive" : "borderless")} ";

            commandLine += $"-monitor {_config.MonitorNum} ";
            commandLine += $"{_config.AdditionalCommandLine} ";
            return commandLine;
        }
    }
}
