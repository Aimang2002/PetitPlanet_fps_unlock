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
        private CancellationTokenSource _cts;

        private readonly ConfigService _configService;
        private readonly Config _config;

        private const string GameExeName = "PetitPlanet.exe";

        public SetupForm(ConfigService configService)
        {
            InitializeComponent();
            _configService = configService;
            _config = _configService.Config;
        }

        private void SetupForm_Load(object sender, EventArgs e)
        {
            _cts = new();
            Task.Run(PollProcess, _cts.Token);

            LabelCurrentPath.Text = $@"Current Path: {_config.GamePath}";
            LabelResult.Text = @"Searching...";
            LabelResult.ForeColor = Color.Orange;
            Task.Run(SearchGamePath, _cts.Token);
        }

        private void SetupForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _cts.Cancel();
            _configService.Save();
        }

        private async Task PollProcess()
        {
            // System.Diagnostics.Process 打不开游戏的进程信息，所以用 Win32 枚举窗口
            while (!_cts.Token.IsCancellationRequested)
            {
                await Task.Delay(1000);
                IntPtr windowHandle = IntPtr.Zero;
                IntPtr processHandle = IntPtr.Zero;
                string processPath = string.Empty;

                Native.EnumWindows((hWnd, lParam) =>
                {
                    const int maxCount = 256;
                    StringBuilder sb = new StringBuilder(maxCount);

                    Native.GetClassName(hWnd, sb, maxCount);
                    if (sb.ToString() == "UnityWndClass")
                    {
                        Native.GetWindowThreadProcessId(hWnd, out var pid);
                        processHandle = Native.OpenProcess(
                            ProcessAccess.QUERY_LIMITED_INFORMATION |
                            ProcessAccess.TERMINATE |
                            StandardAccess.SYNCHRONIZE, false, pid);
                        var foundPath = ProcessUtils.GetProcessPath(processHandle);
                        if (!foundPath.EndsWith(GameExeName, StringComparison.OrdinalIgnoreCase))
                            return true;

                        windowHandle = hWnd;
                        processPath = foundPath;
                        return false;
                    }

                    return true;
                }, IntPtr.Zero);

                if (windowHandle == IntPtr.Zero)
                    continue;

                Native.TerminateProcess(processHandle, 0);
                Native.CloseHandle(processHandle);

                if (string.IsNullOrEmpty(processPath))
                {
                    MessageBox.Show(@$"Failed to find process path{Environment.NewLine}Please use ""Browse"" instead", @"Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                MessageBox.Show($@"Game Found!{Environment.NewLine}{processPath}", @"Success", MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                _config.GamePath = processPath;
                Invoke(Close);
            }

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
                LabelResult.Text = $@"Found {gamePaths.Count} installation of the game";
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
            var directory = Path.GetDirectoryName(selectedFile);

            if (fileName != "PetitPlanet")
            {
                MessageBox.Show(
                    $@"Please select the game exe{Environment.NewLine}{GameExeName}",
                    @"Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var dataDir = Path.Combine(directory, $"{fileName}_Data");
            if (!Directory.Exists(dataDir))
            {
                MessageBox.Show(@"That's not the right place", @"Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _config.GamePath = selectedFile;
            Close();
        }

        private void BtnConfirm_Click(object sender, EventArgs e)
        {
            var selectedPath = (string)ComboResult.SelectedItem;
            if (string.IsNullOrEmpty(selectedPath))
                return;

            _config.GamePath = selectedPath;
            Close();
        }
    }
}
