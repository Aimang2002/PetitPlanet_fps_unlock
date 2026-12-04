using System;
using System.Diagnostics;
using System.Windows.Forms;
using PetitPlanetFPSUnlocker.Service;

namespace PetitPlanetFPSUnlocker
{
    public partial class AboutForm : Form
    {
        public AboutForm()
        {
            InitializeComponent();
        }

        private void AboutForm_Load(object sender, EventArgs e)
        {
            Text = L10n.T("About", "关于");
            LabelTitle.Text = $"{L10n.T("PetitPlanet FPS Unlocker", "星布谷地 FPS 解锁器")}\r\nv{AppInfo.CurrentVersion.ToString(3)}";
            LabelDescription.Text = L10n.T("Unlocks the 60 FPS cap for 星布谷地 / PetitPlanet", "解锁《星布谷地》60 帧上限");
            LabelHint.Text = L10n.T("Frame-rate variable located by AOB signature", "通过特征码 (AOB) 自动定位帧率变量");
            LabelLicense.Text = L10n.T("MIT License", "MIT 开源协议");
            BtnCheckUpdate.Text = L10n.T("Check updates", "检查更新");
            LinkLabelRepository.LinkArea = new LinkArea(0, LinkLabelRepository.Text.Length);
        }

        private void LinkLabelRepository_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            OpenUrl(AppInfo.RepositoryUrl);
        }

        private async void BtnCheckUpdate_Click(object sender, EventArgs e)
        {
            BtnCheckUpdate.Enabled = false;
            try {
                var info = await UpdateChecker.CheckAsync();
                if (info == null) {
                    MessageBox.Show(this,
                        L10n.T("Failed to fetch version info (network error, or no Release published yet).",
                               "无法获取版本信息（网络问题，或仓库还没有发布 Release）。"),
                        L10n.T("Check updates", "检查更新"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!UpdateChecker.IsNewer(info)) {
                    MessageBox.Show(this,
                        L10n.T($"Already on the latest version v{AppInfo.CurrentVersion}.",
                               $"已是最新版本 v{AppInfo.CurrentVersion}。"),
                        L10n.T("Check updates", "检查更新"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var result = MessageBox.Show(this,
                    L10n.T($"New version {info.Tag} found (current v{AppInfo.CurrentVersion}).{Environment.NewLine}Open download page?",
                           $"发现新版本 {info.Tag}（当前 v{AppInfo.CurrentVersion}）。{Environment.NewLine}是否打开下载页？"),
                    L10n.T("Check updates", "检查更新"), MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (result == DialogResult.Yes)
                    OpenUrl(info.Url ?? AppInfo.ReleasesUrl);
            }
            finally {
                BtnCheckUpdate.Enabled = true;
            }
        }

        private static void OpenUrl(string url)
        {
            try {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch {
                // 没有浏览器/被策略拦截：忽略
            }
        }
    }
}
