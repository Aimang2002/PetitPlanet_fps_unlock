using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using PetitPlanetFPSUnlocker.Model;
using PetitPlanetFPSUnlocker.Service;
using PetitPlanetFPSUnlocker.Utility;

namespace PetitPlanetFPSUnlocker
{
    public partial class SetupForm : Form
    {
        private readonly CancellationTokenSource _cts = new();

        private readonly ConfigService _configService;
        private readonly Config _config;

        private const string GameExeName = "PetitPlanet.exe";

        public SetupForm(ConfigService configService)
        {
            InitializeComponent();
            _configService = configService;
            _config = _configService.Config;
            ApplyLocalization();
        }

        private void ApplyLocalization()
        {
            Text = L10n.T("Setup", "路径设置");
            LabelSelect.Text = L10n.T("Select", "选择");
            LabelHint.Text = L10n.T(
                $"If your game is not listed above, you can either:{Environment.NewLine}1. Open the game now and the unlocker will try to find it's location{Environment.NewLine}2. Use the browse button below",
                $"如果上方未列出你的游戏，你可以：{Environment.NewLine}1. 现在启动游戏，解锁器将自动检测游戏路径{Environment.NewLine}2. 点击下方的浏览按钮手动选择");
            BtnBrowse.Text = L10n.T("Browse", "浏览");
            BtnConfirm.Text = L10n.T("Confirm", "确认");
            BrowseDialog.Filter = L10n.T("Executable Files (*.exe)|*.exe", "可执行文件 (*.exe)|*.exe");
            BrowseDialog.Title = L10n.T("Select the game executable", "选择游戏主程序");
        }

        private void SetupForm_Load(object sender, EventArgs e)
        {
            Task.Run(PollProcess, _cts.Token);

            LabelCurrentPath.Text = L10n.T($"Current Path: {_config.GamePath}", $"当前路径: {_config.GamePath}");
            LabelResult.Text = L10n.T("Searching...", "正在搜索...");
            LabelResult.ForeColor = Color.Orange;
            Task.Run(SearchGamePath, _cts.Token);
        }

        private void SetupForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _cts.Cancel();
            _configService.Save();
        }

        /// <summary>
        /// 等用户把游戏开起来，自动记下它的路径。
        /// 注意：这里**只读路径、不结束游戏**——旧版"找到就 TerminateProcess"会直接把玩家
        /// 正在跑的游戏杀掉，是上游遗留的破坏性行为。
        /// </summary>
        private async Task PollProcess()
        {
            // System.Diagnostics.Process 打不开游戏的进程信息，所以用 Win32 枚举窗口
            while (!_cts.Token.IsCancellationRequested)
            {
                try { await Task.Delay(1000, _cts.Token); }
                catch (OperationCanceledException) { return; }

                var processPath = FindRunningGamePath();
                if (processPath == null)
                    continue;

                _config.GamePath = processPath;
                _configService.Save();

                Invoke(() =>
                {
                    MessageBox.Show(this,
                        L10n.T($"Game Found!{Environment.NewLine}{processPath}", $"已找到游戏！{Environment.NewLine}{processPath}"),
                        L10n.T("Success", "成功"), MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    Close();
                });
                return;
            }
        }

        /// <summary>枚举 Unity 窗口，返回第一个"数据目录与 exe 同名"的游戏路径</summary>
        private static string? FindRunningGamePath()
        {
            string? found = null;

            Native.EnumWindows((hWnd, lParam) =>
            {
                var className = new StringBuilder(256);
                Native.GetClassName(hWnd, className, className.Capacity);
                if (className.ToString() != "UnityWndClass")
                    return true;

                Native.GetWindowThreadProcessId(hWnd, out var pid);
                if (pid == 0)
                    return true;

                var processHandle = Native.OpenProcess(ProcessAccess.QUERY_LIMITED_INFORMATION, false, pid);
                if (processHandle == IntPtr.Zero)
                    return true;

                try {
                    var path = ProcessUtils.GetProcessPath(processHandle);
                    if (path.Length == 0)
                        return true;

                    // Unity 的数据目录名 = exe 名 + "_Data"，用这个确认它确实是游戏主程序
                    var directory = Path.GetDirectoryName(path) ?? string.Empty;
                    var dataDir = Path.Combine(directory, Path.GetFileNameWithoutExtension(path) + "_Data");
                    if (!Directory.Exists(dataDir))
                        return true;

                    found = path;
                    return false;
                }
                finally {
                    Native.CloseHandle(processHandle);
                }
            }, IntPtr.Zero);

            return found;
        }

        private void SearchGamePath()
        {
            // 米哈游新版启动器（HYP standalone）：
            // HKCU\Software\miHoYo\HYP\standalone\1_0\hyg_cn\<随机名>\hyg_cn\GameInstallPath
            List<string> gamePaths = new();

            foreach (var root in new[] { @"SOFTWARE\miHoYo\HYP\standalone\1_0\hyg_cn",
                                         @"SOFTWARE\Cognosphere\HYP\standalone\1_0\hyg_cn" })
            {
                using var abcKey = Registry.CurrentUser.OpenSubKey(root);
                if (abcKey == null)
                    continue;

                foreach (var installKeyName in abcKey.GetSubKeyNames())
                {
                    using var bizKey = abcKey.OpenSubKey(installKeyName + @"\hyg_cn");
                    var installPath = bizKey?.GetValue("GameInstallPath") as string;
                    if (string.IsNullOrEmpty(installPath))
                        continue;

                    var exe = Path.Combine(installPath.Replace('/', '\\'), GameExeName);
                    if (File.Exists(exe) && !gamePaths.Contains(exe))
                        gamePaths.Add(exe);
                }
            }

            // 兜底：老结构 HKCU\Software\miHoYo\HYP\1_1\hyg_cn\GameInstallPath
            using (var legacy = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\miHoYo\HYP\1_1\hyg_cn"))
            {
                if (legacy?.GetValue("GameInstallPath") is string installPath) {
                    var exe = Path.Combine(installPath.Replace('/', '\\'), GameExeName);
                    if (File.Exists(exe) && !gamePaths.Contains(exe))
                        gamePaths.Add(exe);
                }
            }

            Invoke(() =>
            {
                LabelResult.ForeColor = gamePaths.Count > 0 ? Color.Green : Color.Red;
                LabelResult.Text = L10n.T(
                    $"Found {gamePaths.Count} installation of the game",
                    $"共找到 {gamePaths.Count} 个游戏安装路径");
                ComboResult.Items.Clear();
                ComboResult.Items.AddRange(gamePaths.ToArray());
                if (gamePaths.Count > 0)
                    ComboResult.SelectedIndex = 0;
            });
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            if (BrowseDialog.ShowDialog() != DialogResult.OK)
                return;

            var selectedFile = BrowseDialog.FileName;
            var fileName = Path.GetFileNameWithoutExtension(selectedFile);
            var directory = Path.GetDirectoryName(selectedFile) ?? string.Empty;

            // 只要求"像 Unity 游戏的主程序"：与 <exe 名>_Data 同目录，或目录里有 UnityPlayer.dll。
            // 不再写死必须是 PetitPlanet.exe —— 游戏自带的 anselintegrationtestapp.exe 完全等价。
            if (!Directory.Exists(Path.Combine(directory, fileName + "_Data")) &&
                !File.Exists(Path.Combine(directory, "UnityPlayer.dll")))
            {
                MessageBox.Show(
                    L10n.T($"Please select the game exe{Environment.NewLine}(the .exe next to the <name>_Data folder)",
                           $"请选择游戏主程序{Environment.NewLine}（与 <名字>_Data 文件夹同目录的那个 exe）"),
                    L10n.T("Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _config.GamePath = selectedFile;
            Close();
        }

        private void BtnConfirm_Click(object sender, EventArgs e)
        {
            var selectedPath = ComboResult.SelectedItem as string;
            if (string.IsNullOrEmpty(selectedPath))
                return;

            _config.GamePath = selectedPath;
            Close();
        }
    }
}
