namespace PetitPlanetFPSUnlocker
{
    partial class SettingsForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            LabelAutoSave = new Label();
            TabCtrlSettings = new TabControl();
            TabGeneral = new TabPage();
            ComboLanguage = new ComboBox();
            LabelLanguage = new Label();
            ComboPriority = new ComboBox();
            LabelPriority = new Label();
            CBPowerSave = new CheckBox();
            CBAutoClose = new CheckBox();
            CBStartMinimized = new CheckBox();
            TabLaunchOptions = new TabPage();
            InputMonitorNum = new NumericUpDown();
            LabelMonitor = new Label();
            ComboFullscreenMode = new ComboBox();
            LabelWindowMode = new Label();
            InputResY = new NumericUpDown();
            LabelX = new Label();
            InputResX = new NumericUpDown();
            LabelCustomRes = new Label();
            CBBorderless = new CheckBox();
            CBCustomRes = new CheckBox();
            CBFullscreen = new CheckBox();
            ToolTipSettings = new ToolTip(components);
            TabCtrlSettings.SuspendLayout();
            TabGeneral.SuspendLayout();
            TabLaunchOptions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)InputMonitorNum).BeginInit();
            ((System.ComponentModel.ISupportInitialize)InputResY).BeginInit();
            ((System.ComponentModel.ISupportInitialize)InputResX).BeginInit();
            SuspendLayout();
            // 
            // LabelAutoSave
            // 
            LabelAutoSave.AutoSize = true;
            LabelAutoSave.Font = new Font("Segoe UI", 9F, FontStyle.Bold, GraphicsUnit.Point, 0);
            LabelAutoSave.Location = new Point(12, 9);
            LabelAutoSave.Name = "LabelAutoSave";
            LabelAutoSave.Size = new Size(219, 15);
            LabelAutoSave.TabIndex = 0;
            LabelAutoSave.Text = "All settings will be saved automatically";
            // 
            // TabCtrlSettings
            // 
            TabCtrlSettings.Controls.Add(TabGeneral);
            TabCtrlSettings.Controls.Add(TabLaunchOptions);
            TabCtrlSettings.Location = new Point(12, 27);
            TabCtrlSettings.Name = "TabCtrlSettings";
            TabCtrlSettings.SelectedIndex = 0;
            TabCtrlSettings.Size = new Size(260, 222);
            TabCtrlSettings.TabIndex = 1;
            // 
            // TabGeneral
            // 
            TabGeneral.Controls.Add(ComboLanguage);
            TabGeneral.Controls.Add(LabelLanguage);
            TabGeneral.Controls.Add(ComboPriority);
            TabGeneral.Controls.Add(LabelPriority);
            TabGeneral.Controls.Add(CBPowerSave);
            TabGeneral.Controls.Add(CBAutoClose);
            TabGeneral.Controls.Add(CBStartMinimized);
            TabGeneral.Location = new Point(4, 24);
            TabGeneral.Name = "TabGeneral";
            TabGeneral.Padding = new Padding(3);
            TabGeneral.Size = new Size(252, 194);
            TabGeneral.TabIndex = 0;
            TabGeneral.Text = "General";
            TabGeneral.UseVisualStyleBackColor = true;
            // 
            // ComboPriority
            // 
            ComboPriority.FormattingEnabled = true;
            ComboPriority.Items.AddRange(new object[] { "Realtime", "High", "Above Normal", "Normal", "Below Normal", "Low" });
            ComboPriority.Location = new Point(125, 102);
            ComboPriority.Name = "ComboPriority";
            ComboPriority.Size = new Size(121, 23);
            ComboPriority.TabIndex = 5;
            ComboPriority.Text = "Normal";
            // 
            // LabelPriority
            // 
            LabelPriority.AutoSize = true;
            LabelPriority.Location = new Point(3, 105);
            LabelPriority.Name = "LabelPriority";
            LabelPriority.Size = new Size(48, 15);
            LabelPriority.TabIndex = 4;
            LabelPriority.Text = "Priority";
            // 
            // LabelLanguage
            // 
            LabelLanguage.AutoSize = true;
            LabelLanguage.Location = new Point(3, 136);
            LabelLanguage.Name = "LabelLanguage";
            LabelLanguage.Size = new Size(60, 15);
            LabelLanguage.TabIndex = 6;
            LabelLanguage.Text = "Language";
            // 
            // ComboLanguage
            // 
            ComboLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
            ComboLanguage.FormattingEnabled = true;
            ComboLanguage.Items.AddRange(new object[] { "Follow System", "简体中文", "English" });
            ComboLanguage.Location = new Point(125, 133);
            ComboLanguage.Name = "ComboLanguage";
            ComboLanguage.Size = new Size(121, 23);
            ComboLanguage.TabIndex = 7;
            ComboLanguage.SelectedIndexChanged += ComboLanguage_SelectedIndexChanged;
            // 
            // CBPowerSave
            // 
            CBPowerSave.AutoSize = true;
            CBPowerSave.Location = new Point(6, 56);
            CBPowerSave.Name = "CBPowerSave";
            CBPowerSave.Size = new Size(97, 19);
            CBPowerSave.TabIndex = 3;
            CBPowerSave.Text = "Power Saving";
            ToolTipSettings.SetToolTip(CBPowerSave, "Sets fps to 10 upon losing focus (e.g. tabbing out of game)");
            CBPowerSave.UseVisualStyleBackColor = true;
            // 
            // CBAutoClose
            // 
            CBAutoClose.AutoSize = true;
            CBAutoClose.Location = new Point(6, 31);
            CBAutoClose.Name = "CBAutoClose";
            CBAutoClose.Size = new Size(84, 19);
            CBAutoClose.TabIndex = 2;
            CBAutoClose.Text = "Auto Close";
            ToolTipSettings.SetToolTip(CBAutoClose, "Unlocker will exit upon game closing");
            CBAutoClose.UseVisualStyleBackColor = true;
            // 
            // CBStartMinimized
            // 
            CBStartMinimized.AutoSize = true;
            CBStartMinimized.Location = new Point(6, 6);
            CBStartMinimized.Name = "CBStartMinimized";
            CBStartMinimized.Size = new Size(167, 19);
            CBStartMinimized.TabIndex = 1;
            CBStartMinimized.Text = "Start Minimized (Unlocker)";
            ToolTipSettings.SetToolTip(CBStartMinimized, "Unlocker will minimized to tray on startup");
            CBStartMinimized.UseVisualStyleBackColor = true;
            // 
            // TabLaunchOptions
            // 
            TabLaunchOptions.Controls.Add(InputMonitorNum);
            TabLaunchOptions.Controls.Add(LabelMonitor);
            TabLaunchOptions.Controls.Add(ComboFullscreenMode);
            TabLaunchOptions.Controls.Add(LabelWindowMode);
            TabLaunchOptions.Controls.Add(InputResY);
            TabLaunchOptions.Controls.Add(LabelX);
            TabLaunchOptions.Controls.Add(InputResX);
            TabLaunchOptions.Controls.Add(LabelCustomRes);
            TabLaunchOptions.Controls.Add(CBBorderless);
            TabLaunchOptions.Controls.Add(CBCustomRes);
            TabLaunchOptions.Controls.Add(CBFullscreen);
            TabLaunchOptions.Location = new Point(4, 24);
            TabLaunchOptions.Name = "TabLaunchOptions";
            TabLaunchOptions.Padding = new Padding(3);
            TabLaunchOptions.Size = new Size(252, 194);
            TabLaunchOptions.TabIndex = 1;
            TabLaunchOptions.Text = "Launch Options";
            TabLaunchOptions.UseVisualStyleBackColor = true;
            // 
            // InputMonitorNum
            // 
            InputMonitorNum.Location = new Point(111, 128);
            InputMonitorNum.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            InputMonitorNum.Maximum = new decimal(new int[] { 8, 0, 0, 0 });
            InputMonitorNum.Name = "InputMonitorNum";
            InputMonitorNum.Size = new Size(135, 23);
            InputMonitorNum.TabIndex = 10;
            InputMonitorNum.Value = new decimal(new int[] { 1, 0, 0, 0 });
            // 
            // LabelMonitor
            // 
            LabelMonitor.AutoSize = true;
            LabelMonitor.Location = new Point(6, 130);
            LabelMonitor.Name = "LabelMonitor";
            LabelMonitor.Size = new Size(56, 15);
            LabelMonitor.TabIndex = 9;
            LabelMonitor.Text = "Monitor: ";
            // 
            // ComboFullscreenMode
            // 
            ComboFullscreenMode.FormattingEnabled = true;
            ComboFullscreenMode.Items.AddRange(new object[] { "Borderless", "Exclusive" });
            ComboFullscreenMode.Location = new Point(111, 90);
            ComboFullscreenMode.Name = "ComboFullscreenMode";
            ComboFullscreenMode.Size = new Size(135, 23);
            ComboFullscreenMode.TabIndex = 8;
            ComboFullscreenMode.Text = "Borderless";
            // 
            // LabelWindowMode
            // 
            LabelWindowMode.AutoSize = true;
            LabelWindowMode.Location = new Point(6, 93);
            LabelWindowMode.Name = "LabelWindowMode";
            LabelWindowMode.Size = new Size(97, 15);
            LabelWindowMode.TabIndex = 7;
            LabelWindowMode.Text = "Fullscreen Mode:";
            // 
            // InputResY
            // 
            InputResY.Location = new Point(191, 61);
            InputResY.Maximum = new decimal(new int[] { 4320, 0, 0, 0 });
            InputResY.Minimum = new decimal(new int[] { 200, 0, 0, 0 });
            InputResY.Name = "InputResY";
            InputResY.Size = new Size(55, 23);
            InputResY.TabIndex = 6;
            InputResY.Value = new decimal(new int[] { 1080, 0, 0, 0 });
            // 
            // LabelX
            // 
            LabelX.AutoSize = true;
            LabelX.Location = new Point(172, 63);
            LabelX.Name = "LabelX";
            LabelX.Size = new Size(13, 15);
            LabelX.TabIndex = 5;
            LabelX.Text = "x";
            // 
            // InputResX
            // 
            InputResX.Location = new Point(111, 61);
            InputResX.Maximum = new decimal(new int[] { 7680, 0, 0, 0 });
            InputResX.Minimum = new decimal(new int[] { 200, 0, 0, 0 });
            InputResX.Name = "InputResX";
            InputResX.Size = new Size(55, 23);
            InputResX.TabIndex = 4;
            InputResX.Value = new decimal(new int[] { 1920, 0, 0, 0 });
            // 
            // LabelCustomRes
            // 
            LabelCustomRes.AutoSize = true;
            LabelCustomRes.Location = new Point(6, 63);
            LabelCustomRes.Name = "LabelCustomRes";
            LabelCustomRes.Size = new Size(69, 15);
            LabelCustomRes.TabIndex = 3;
            LabelCustomRes.Text = "Resolution: ";
            // 
            // CBCustomRes
            // 
            CBCustomRes.AutoSize = true;
            CBCustomRes.Location = new Point(6, 31);
            CBCustomRes.Name = "CBCustomRes";
            CBCustomRes.Size = new Size(127, 19);
            CBCustomRes.TabIndex = 2;
            CBCustomRes.Text = "Custom Resolution";
            CBCustomRes.UseVisualStyleBackColor = true;
            CBCustomRes.CheckStateChanged += LaunchOptionsChanged;

            // 
            // CBBorderless
            // 
            CBBorderless.AutoSize = true;
            CBBorderless.Location = new Point(111, 6);
            CBBorderless.Name = "CBBorderless";
            CBBorderless.Size = new Size(120, 19);
            CBBorderless.TabIndex = 11;
            CBBorderless.Text = "Borderless window";
            CBBorderless.UseVisualStyleBackColor = true;
            CBBorderless.CheckStateChanged += LaunchOptionsChanged;
            // 
            // CBFullscreen
            // 
            CBFullscreen.AutoSize = true;
            CBFullscreen.Location = new Point(6, 6);
            CBFullscreen.Name = "CBFullscreen";
            CBFullscreen.Size = new Size(79, 19);
            CBFullscreen.TabIndex = 1;
            CBFullscreen.Text = "Fullscreen";
            CBFullscreen.UseVisualStyleBackColor = true;
            CBFullscreen.CheckStateChanged += LaunchOptionsChanged;
            // 
            // ToolTipSettings
            // 
            ToolTipSettings.AutoPopDelay = 5000;
            ToolTipSettings.InitialDelay = 500;
            ToolTipSettings.ReshowDelay = 500;
            // 
            // SettingsForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(284, 261);
            Controls.Add(TabCtrlSettings);
            Controls.Add(LabelAutoSave);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "SettingsForm";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Settings";
            FormClosing += SettingsForm_FormClosing;
            Load += SettingsForm_Load;
            TabCtrlSettings.ResumeLayout(false);
            TabGeneral.ResumeLayout(false);
            TabGeneral.PerformLayout();
            TabLaunchOptions.ResumeLayout(false);
            TabLaunchOptions.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)InputMonitorNum).EndInit();
            ((System.ComponentModel.ISupportInitialize)InputResY).EndInit();
            ((System.ComponentModel.ISupportInitialize)InputResX).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label LabelAutoSave;
        private TabControl TabCtrlSettings;
        private TabPage TabGeneral;
        private TabPage TabLaunchOptions;
        private ComboBox ComboPriority;
        private Label LabelPriority;
        private ComboBox ComboLanguage;
        private Label LabelLanguage;
        private CheckBox CBPowerSave;
        private CheckBox CBAutoClose;
        private CheckBox CBStartMinimized;
        private NumericUpDown InputResY;
        private Label LabelX;
        private NumericUpDown InputResX;
        private Label LabelCustomRes;
        private CheckBox CBBorderless;
        private CheckBox CBCustomRes;
        private CheckBox CBFullscreen;
        private NumericUpDown InputMonitorNum;
        private Label LabelMonitor;
        private ComboBox ComboFullscreenMode;
        private Label LabelWindowMode;
        private ToolTip ToolTipSettings;
    }
}
