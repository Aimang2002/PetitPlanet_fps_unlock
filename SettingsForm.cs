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

        public SettingsForm(ConfigService configService)
        {
            InitializeComponent();
            _configService = configService;
            _config = _configService.Config;

            SetupBindings();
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
