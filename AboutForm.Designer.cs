namespace PetitPlanetFPSUnlocker
{
    partial class AboutForm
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

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            LabelTitle = new Label();
            LabelDescription = new Label();
            LabelHint = new Label();
            LinkLabelRepository = new LinkLabel();
            LabelLicense = new Label();
            BtnCheckUpdate = new Button();
            SuspendLayout();
            // 
            // LabelTitle
            // 
            LabelTitle.Font = new Font("Segoe UI", 10F, FontStyle.Bold, GraphicsUnit.Point, 0);
            LabelTitle.Location = new Point(12, 12);
            LabelTitle.Name = "LabelTitle";
            LabelTitle.Size = new Size(376, 44);
            LabelTitle.TabIndex = 0;
            LabelTitle.Text = "PetitPlanet FPS Unlocker\r\nv";
            LabelTitle.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // LabelDescription
            // 
            LabelDescription.Location = new Point(12, 62);
            LabelDescription.Name = "LabelDescription";
            LabelDescription.Size = new Size(376, 22);
            LabelDescription.TabIndex = 1;
            LabelDescription.Text = "Unlocks the 60 FPS cap for 星布谷地 / PetitPlanet";
            LabelDescription.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // LabelHint
            // 
            LabelHint.ForeColor = SystemColors.GrayText;
            LabelHint.Location = new Point(12, 88);
            LabelHint.Name = "LabelHint";
            LabelHint.Size = new Size(376, 20);
            LabelHint.TabIndex = 2;
            LabelHint.Text = "Frame-rate variable located by AOB signature";
            LabelHint.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // LinkLabelRepository
            // 
            LinkLabelRepository.LinkArea = new LinkArea(0, 0);
            LinkLabelRepository.Location = new Point(12, 112);
            LinkLabelRepository.Name = "LinkLabelRepository";
            LinkLabelRepository.Size = new Size(376, 20);
            LinkLabelRepository.TabIndex = 3;
            LinkLabelRepository.TabStop = true;
            LinkLabelRepository.Text = AppInfo.RepositoryUrl;
            LinkLabelRepository.TextAlign = ContentAlignment.MiddleCenter;
            LinkLabelRepository.LinkClicked += LinkLabelRepository_LinkClicked;
            // 
            // LabelLicense
            // 
            LabelLicense.Location = new Point(12, 138);
            LabelLicense.Name = "LabelLicense";
            LabelLicense.Size = new Size(376, 20);
            LabelLicense.TabIndex = 4;
            LabelLicense.Text = "MIT License";
            LabelLicense.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // BtnCheckUpdate
            // 
            BtnCheckUpdate.Location = new Point(150, 170);
            BtnCheckUpdate.Name = "BtnCheckUpdate";
            BtnCheckUpdate.Size = new Size(100, 26);
            BtnCheckUpdate.TabIndex = 5;
            BtnCheckUpdate.Text = "Check updates";
            BtnCheckUpdate.UseVisualStyleBackColor = true;
            BtnCheckUpdate.Click += BtnCheckUpdate_Click;
            // 
            // AboutForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(400, 210);
            Controls.Add(BtnCheckUpdate);
            Controls.Add(LabelLicense);
            Controls.Add(LinkLabelRepository);
            Controls.Add(LabelHint);
            Controls.Add(LabelDescription);
            Controls.Add(LabelTitle);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "AboutForm";
            StartPosition = FormStartPosition.CenterParent;
            Text = "About";
            Load += AboutForm_Load;
            ResumeLayout(false);
        }

        #endregion

        private Label LabelTitle;
        private Label LabelDescription;
        private Label LabelHint;
        private LinkLabel LinkLabelRepository;
        private Label LabelLicense;
        private Button BtnCheckUpdate;
    }
}
