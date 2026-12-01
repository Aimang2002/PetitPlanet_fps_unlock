using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace PetitPlanetFPSUnlocker
{
    internal sealed class UpdateInfo(string tag, Version version, string url)
    {
        public string Tag { get; } = tag;
        public Version Version { get; } = version;
        public string? Url { get; } = url;
    }

    /// <summary>
    /// 用 GitHub Releases API 查最新版本。没有 release、断网、被墙、限流都只会返回 null，
    /// 不弹错误——更新提示属于增值功能，不能影响启动。
    /// </summary>
    internal static class UpdateChecker
    {
        private static readonly HttpClient Http = CreateClient();

        private static HttpClient CreateClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("PetitPlanetFPSUnlocker/" + AppInfo.CurrentVersion);
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return client;
        }

        public static async Task<UpdateInfo?> CheckAsync(CancellationToken cancellationToken = default)
        {
            try {
                using var response = await Http.GetAsync(AppInfo.ReleasesApiUrl, cancellationToken);
                if (!response.IsSuccessStatusCode) {
                    // 404 = 还没发过 release，属于正常情况
                    return null;
                }

                var json = await response.Content.ReadAsStringAsync(cancellationToken);
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;

                var tag = root.TryGetProperty("tag_name", out var tagElement) ? tagElement.GetString() ?? "" : "";
                var url = root.TryGetProperty("html_url", out var urlElement) && urlElement.GetString() is { Length: > 0 } html
                    ? html
                    : AppInfo.ReleasesUrl;

                if (!TryParseVersion(tag, out var version))
                    return null;

                return new UpdateInfo(tag, version, url);
            }
            catch {
                // 断网 / 超时 / JSON 变了：静默失败
                return null;
            }
        }

        /// <summary>支持 "1.2.3" / "v1.2.3" / "v1.2.3-beta" 这几种 tag</summary>
        public static bool TryParseVersion(string? text, out Version version)
        {
            version = new Version(0, 0, 0);
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var value = text.Trim();
            if (value.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                value = value.Substring(1);

            var dash = value.IndexOfAny(new[] { '-', '+' });
            if (dash >= 0)
                value = value.Substring(0, dash);

            if (!Version.TryParse(value, out var parsed))
                return false;

            version = parsed;
            return true;
        }

        public static bool IsNewer(UpdateInfo info) => info.Version > AppInfo.CurrentVersion;
    }
}
