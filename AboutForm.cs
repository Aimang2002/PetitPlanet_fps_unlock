using System;
using System.Diagnostics;
using System.Windows.Forms;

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
            LabelTitle.Text += AppInfo.CurrentVersion.ToString(3);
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
                        @"无法获取版本信息（网络问题，或仓库还没有发布 Release）。",
                        @"Check updates", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!UpdateChecker.IsNewer(info)) {
                    MessageBox.Show(this,
                        $@"已是最新版本 v{AppInfo.CurrentVersion}。",
                        @"Check updates", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var result = MessageBox.Show(this,
                    $@"发现新版本 {info.Tag}（当前 v{AppInfo.CurrentVersion}）。{Environment.NewLine}是否打开下载页？",
                    @"Check updates", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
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
