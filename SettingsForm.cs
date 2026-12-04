using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using PetitPlanetFPSUnlocker.Model;
using PetitPlanetFPSUnlocker.Service;

namespace PetitPlanetFPSUnlocker
{
    public partial class SettingsForm : Form
    {
        private readonly ConfigService _configService;
        private readonly Config _config;
        private bool _isUpdatingLanguage;

        public SettingsForm(ConfigService configService)
        {
            InitializeComponent();
            _configService = configService;
            _config = _configService.Config;

            SetupBindings();
            ApplyLocalization();
        }

        private void SetupBindings()
        {
            // General
            CBStartMinimized.DataBindings.Add("Checked", _config, "StartMinimized", true, DataSourceUpdateMode.OnPropertyChanged);
            CBAutoClose.DataBindings.Add("Checked", _config, "AutoClose", true, DataSourceUpdateMode.OnPropertyChanged);
            CBPowerSave.DataBindings.Add("Checked", _config, "UsePowerSave", true, DataSourceUpdateMode.OnPropertyChanged);
            ComboPriority.DataBindings.Add("SelectedIndex", _config, "Priority", true, DataSourceUpdateMode.OnPropertyChanged);

            // Launch Options
            CBFullscreen.DataBindings.Add("Checked", _config, "Fullscreen", true, DataSourceUpdateMode.OnPropertyChanged);
            CBCustomRes.DataBindings.Add("Checked", _config, "UseCustomRes", true, DataSourceUpdateMode.OnPropertyChanged);
            InputResX.DataBindings.Add("Value", _config, "CustomResX", true, DataSourceUpdateMode.OnPropertyChanged);
            InputResY.DataBindings.Add("Value", _config, "CustomResY", true, DataSourceUpdateMode.OnPropertyChanged);
            ComboFullscreenMode.DataBindings.Add("SelectedIndex", _config, "IsExclusiveFullscreen", true, DataSourceUpdateMode.OnPropertyChanged);
            InputMonitorNum.DataBindings.Add("Value", _config, "MonitorNum", true, DataSourceUpdateMode.OnPropertyChanged);
        }

        private void ApplyLocalization()
        {
            _isUpdatingLanguage = true;
            try
            {
                Text = L10n.T("Settings", "设置");
                LabelAutoSave.Text = L10n.T("All settings will be saved automatically", "所有设置将自动保存");
                TabGeneral.Text = L10n.T("General", "常规");
                TabLaunchOptions.Text = L10n.T("Launch Options", "启动选项");

                CBStartMinimized.Text = L10n.T("Start Minimized (Unlocker)", "启动时最小化（解锁器）");
                ToolTipSettings.SetToolTip(CBStartMinimized, L10n.T("Unlocker will minimized to tray on startup", "解锁器启动时将最小化到托盘"));

                CBAutoClose.Text = L10n.T("Auto Close", "自动关闭");
                ToolTipSettings.SetToolTip(CBAutoClose, L10n.T("Unlocker will exit upon game closing", "游戏关闭时自动退出解锁器"));

                CBPowerSave.Text = L10n.T("Power Saving", "省电模式");
                ToolTipSettings.SetToolTip(CBPowerSave, L10n.T("Sets fps to 10 upon losing focus (e.g. tabbing out of game)", "游戏失去焦点（如切出窗口）时将帧率降至 10"));

                LabelPriority.Text = L10n.T("Priority", "进程优先级");
                UpdateComboItemsPreserveSelection(ComboPriority, new[]
                {
                    L10n.T("Realtime", "实时"),
                    L10n.T("High", "高"),
                    L10n.T("Above Normal", "高于正常"),
                    L10n.T("Normal", "正常"),
                    L10n.T("Below Normal", "低于正常"),
                    L10n.T("Low", "低")
                });

                LabelLanguage.Text = L10n.T("Language", "语言");
                ComboLanguage.Items[0] = L10n.T("Follow System", "跟随系统");
                ComboLanguage.SelectedIndex = L10n.ToIndex(_config.Language);

                CBFullscreen.Text = L10n.T("Fullscreen", "全屏");
                CBCustomRes.Text = L10n.T("Custom Resolution", "自定义分辨率");
                LabelCustomRes.Text = L10n.T("Resolution:", "分辨率:");
                LabelWindowMode.Text = L10n.T("Fullscreen Mode:", "全屏模式:");
                UpdateComboItemsPreserveSelection(ComboFullscreenMode, new[]
                {
                    L10n.T("Borderless", "无边框"),
                    L10n.T("Exclusive", "独占全屏")
                });
                LabelMonitor.Text = L10n.T("Monitor:", "显示器:");
            }
            finally
            {
                _isUpdatingLanguage = false;
            }
        }

        private static void UpdateComboItemsPreserveSelection(ComboBox combo, string[] items)
        {
            var idx = combo.SelectedIndex;
            for (int i = 0; i < items.Length && i < combo.Items.Count; i++)
                combo.Items[i] = items[i];
            if (idx >= 0 && combo.SelectedIndex != idx)
                combo.SelectedIndex = idx;
        }

        private void ComboLanguage_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (_isUpdatingLanguage)
                return;

            _config.Language = L10n.FromIndex(ComboLanguage.SelectedIndex);
            L10n.SetLanguage(_config.Language);
            _configService.Save();
            ApplyLocalization();
        }

        private void UpdateControlState()
        {
            InputResX.Enabled = _config.UseCustomRes;
            InputResY.Enabled = _config.UseCustomRes;
            ComboFullscreenMode.Enabled = _config.Fullscreen;
        }

        public void LaunchOptionsChanged(object sender, EventArgs e)
        {
            UpdateControlState();
        }

        private void SettingsForm_Load(object sender, EventArgs e)
        {
            UpdateControlState();
        }

        private void SettingsForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _configService.Save();
        }
    }
}
