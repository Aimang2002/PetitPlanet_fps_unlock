using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using PetitPlanetFPSUnlocker.Model;
using PetitPlanetFPSUnlocker.Service;

namespace PetitPlanetFPSUnlocker
{
    public partial class MainForm : Form
    {
        private Point _windowLocation;
        private Size _windowSize;

        private readonly ConfigService _configService;
        private readonly Config _config;
        private readonly ProcessService _processService;

        private bool _notifyOnce = false;

        public MainForm(
            ConfigService configService,
            ProcessService processService)
        {
            InitializeComponent();
            _configService = configService;
            _config = _configService.Config;
            _processService = processService;
            SetupBindings();
            ApplyLocalization();
            L10n.LanguageChanged += OnLanguageChanged;

            // 上游 resx 里嵌的是《原神》图标；这里统一换成可执行文件自己的图标
            try {
                var exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (exeIcon != null) {
                    Icon = exeIcon;
                    NotifyIconMain.Icon = exeIcon;
                }
            }
            catch { /* 忽略：图标只是外观 */ }
        }

        private void SettingsMenuItem_Click(object sender, EventArgs e)
        {
            var settingsForm = Program.ServiceProvider.GetRequiredService<SettingsForm>();
            settingsForm.ShowDialog();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            L10n.LanguageChanged -= OnLanguageChanged;
            _configService.Save();
            _processService.OnFormClosing();
            NotifyIconMain.Visible = false;
        }

        private void OnLanguageChanged()
        {
            if (InvokeRequired) {
                Invoke(ApplyLocalization);
                return;
            }
            ApplyLocalization();
        }

        private void ApplyLocalization()
        {
            var appTitle = L10n.T("PetitPlanet FPS Unlocker", "星布谷地 FPS 解锁器");
            Text = appTitle;
            optionsToolStripMenuItem.Text = L10n.T("Options", "选项");
            SettingsMenuItem.Text = L10n.T("Settings", "设置");
            SetupMenuItem.Text = L10n.T("Setup", "路径设置");
            AboutMenuItem.Text = L10n.T("About", "关于");
            LabelFPS.Text = L10n.T("FPS:", "帧率:");
            CBAutoStart.Text = L10n.T("Start Game Automatically", "自动启动游戏");
            ToolTipMain.SetToolTip(CBAutoStart, L10n.T("This will take effect on subsequent launch", "将在下次启动时生效"));
            BtnStartGame.Text = L10n.T("Start Game", "启动游戏");
            NotifyIconMain.BalloonTipTitle = appTitle;
            NotifyIconMain.BalloonTipText = L10n.T("Minimized to tray", "已最小化到托盘");
            NotifyIconMain.Text = $@"{appTitle} (FPS: {_config.FPSTarget})";
            StartGameMenuItem.Text = L10n.T("Start Game", "启动游戏");
            ExitMenuItem.Text = L10n.T("Exit", "退出");
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            _windowLocation = Location;
            _windowSize = Size;

            NotifyConfigIssueIfNeeded();

            // 配置里的路径被判定为别的解锁器时不要自动启动：否则会立刻弹出路径设置对话框打断用户
            if (_configService.GamePathWasForeign) {
                WindowState = FormWindowState.Minimized;
            }
            else if (_config.AutoStart) {
                BtnStartGame_Click(null, null);
            }
            else if (_config.StartMinimized) {
                WindowState = FormWindowState.Minimized;
            }

            _ = CheckForUpdatesAsync(false);
        }

        /// <summary>
        /// 同目录可能放着其它解帧工具（它们仍用旧的 fps_config.json）。
        /// 这里把「路径不属于本作」和「配置已迁移」两种情况各提示一次。
        /// </summary>
        private void NotifyConfigIssueIfNeeded()
        {
            if (_configService.GamePathWasForeign) {
                NotifyIconMain.BalloonTipTitle = L10n.T("Game path ignored", "已忽略配置里的游戏路径");
                NotifyIconMain.BalloonTipText = L10n.T(
                    "The saved game path belongs to another unlocker, so it was cleared. Pick this game's path in Options → Setup.",
                    "配置里的游戏路径属于其它解帧工具，已清空。请在 选项 → 路径设置 里重新选择本作的路径。");
                NotifyIconMain.ShowBalloonTip(10000);
            }
            else if (_configService.ConfigWasMigrated) {
                NotifyIconMain.BalloonTipTitle = L10n.T("Settings moved", "配置已迁移");
                NotifyIconMain.BalloonTipText = string.Format(
                    L10n.T("Settings were moved to {0}, so this tool no longer shares one config file with other unlockers.",
                           "设置已迁移到 {0}，本工具不再与其它解帧工具共用同一个配置文件。"),
                    AppInfo.ConfigFileName);
                NotifyIconMain.ShowBalloonTip(10000);
            }
        }

        /// <summary>启动时静默检查更新；About 里的按钮走 manual=true，会明确回显结果</summary>
        private async Task CheckForUpdatesAsync(bool manual)
        {
            var info = await UpdateChecker.CheckAsync();

            if (info == null) {
                if (manual) {
                    MessageBox.Show(
                        L10n.T("Failed to fetch version info (network error, or no Release published yet).", "无法获取版本信息（网络问题，或仓库还没有发布 Release）。"),
                        L10n.T("Check updates", "检查更新"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return;
            }

            if (!UpdateChecker.IsNewer(info)) {
                if (manual) {
                    MessageBox.Show(
                        L10n.T($"Already on the latest version v{AppInfo.CurrentVersion}.", $"已是最新版本 v{AppInfo.CurrentVersion}。"),
                        L10n.T("Check updates", "检查更新"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return;
            }

            if (!manual && IsRecentlyNotified(info.Tag))
                return;

            _config.LastNotifiedVersion = info.Tag;
            _config.LastNotifyUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            var result = MessageBox.Show(
                L10n.T($"New version {info.Tag} found (current v{AppInfo.CurrentVersion}).{Environment.NewLine}Open download page?",
                       $"发现新版本 {info.Tag}（当前 v{AppInfo.CurrentVersion}）。{Environment.NewLine}是否打开下载页？"),
                L10n.T("PetitPlanet FPS Unlocker", "星布谷地 FPS 解锁器"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Information);

            if (result == DialogResult.Yes) {
                try {
                    Process.Start(new ProcessStartInfo(info.Url ?? AppInfo.ReleasesUrl) { UseShellExecute = true });
                }
                catch {
                    // 打不开浏览器就算了
                }
            }
        }

        private bool IsRecentlyNotified(string tag)
        {
            if (!string.Equals(_config.LastNotifiedVersion, tag, StringComparison.OrdinalIgnoreCase))
                return false;

            var elapsed = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - _config.LastNotifyUnixSeconds;
            return elapsed is >= 0 and < 7 * 24 * 3600;
        }

        private void SetupBindings()
        {
            InputFPS.DataBindings.Add("Value", _config, "FPSTarget", true, DataSourceUpdateMode.OnPropertyChanged);
            SliderFPS.DataBindings.Add("Value", _config, "FPSTarget", true, DataSourceUpdateMode.OnPropertyChanged);
            CBAutoStart.DataBindings.Add("Checked", _config, "AutoStart", true, DataSourceUpdateMode.OnPropertyChanged);
        }

        private void SetupMenuItem_Click(object sender, EventArgs e)
        {
            ShowSetupForm();
        }

        private void BtnStartGame_Click(object sender, EventArgs e)
        {
            if (!File.Exists(_config.GamePath))
                ShowSetupForm();

            if (_processService.StartGame())
                WindowState = FormWindowState.Minimized;
        }

        private void ShowSetupForm()
        {
            var setupForm = Program.ServiceProvider.GetRequiredService<SetupForm>();
            setupForm.ShowDialog();
        }

        private void ExitMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Minimized)
                NotifyAndHide();
        }

        private void NotifyAndHide()
        {
            if (!_notifyOnce) {
                NotifyIconMain.Visible = true;
                NotifyIconMain.Text = $@"{L10n.T("PetitPlanet FPS Unlocker", "星布谷地 FPS 解锁器")} (FPS: {_config.FPSTarget})";
                NotifyIconMain.ShowBalloonTip(500);
                _notifyOnce = true;
            }

            ShowInTaskbar = false;
            Hide();
        }

        private void NotifyIconMain_DoubleClick(object sender, EventArgs e)
        {
            RestoreFromTray();
        }

        private void AboutMenuItem_Click(object sender, EventArgs e)
        {
            var aboutForm = new AboutForm();
            aboutForm.ShowDialog();
        }

        private void StartGameMenuItem_Click(object sender, EventArgs e)
        {
            BtnStartGame_Click(sender, e);
        }

        public void RestoreFromTray()
        {
            if (InvokeRequired) {
                Invoke(RestoreFromTray);
                return;
            }

            WindowState = FormWindowState.Normal;
            ShowInTaskbar = true;
            TopMost = true;
            Show();
            Activate();
            TopMost = false;
            
            Location = _windowLocation;
            Size = _windowSize;
        }
    }
}
