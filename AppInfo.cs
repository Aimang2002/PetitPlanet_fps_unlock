using System;

namespace PetitPlanetFPSUnlocker
{
    /// <summary>应用级常量（仓库地址、版本号）集中在这里，改仓库时只需要改这一处。</summary>
    internal static class AppInfo
    {
        public const string RepositoryUrl = "https://github.com/AizawaHikaru233/PetitPlanet_fps_unlock";

        public const string ReleasesApiUrl =
            "https://api.github.com/repos/AizawaHikaru233/PetitPlanet_fps_unlock/releases/latest";

        public const string ReleasesUrl =
            "https://github.com/AizawaHikaru233/PetitPlanet_fps_unlock/releases";

        /// <summary>本工具负责启动/挂载的游戏主程序名（官方文件名；改名后的副本另按归属校验）</summary>
        public static readonly string[] GameExeNames = { "PetitPlanet.exe" };

        /// <summary>本作的 app.info 产品名：公司名 + 产品名，兼容国际服写法</summary>
        private const string GameCompany = "miHoYo";

        private static readonly string[] GameProductNames = { "星布谷地", "PetitPlanet", "Petit Planet" };

        /// <summary>配置文件放在 exe 同目录；文件名带工具名，避免与其它解锁器共存时互相覆盖</summary>
        public const string ConfigFileName = "PetitPlanetFPSUnlocker.json";

        /// <summary>旧版共用的配置名：只在首次启动时按归属迁移一次，绝不改写它</summary>
        public const string LegacyConfigFileName = "fps_config.json";

        /// <summary>
        /// 判断这个路径是不是本工具的目标游戏。
        ///
        /// 不能只看文件名：本作自带一个与 PetitPlanet.exe 完全相同的
        /// anselintegrationtestapp.exe（Ansel 集成测试入口），玩家会拿它当主程序启动。
        /// 只看文件名会把这种合法路径当成"别的解帧工具的配置"直接清空。
        ///
        /// 判定顺序：
        ///   1. 官方文件名 → 是；
        ///   2. 同目录里能找到本作的 app.info（公司 miHoYo + 产品名星布谷地）→ 是；
        ///   3. 同目录有 UnityPlayer.dll（改名后的游戏目录）→ 是；
        ///   4. 其它一律不是。
        /// 第 2 步是决定性的：别的米哈游 Unity 游戏（原神/绝区零）产品名不同，会被排除。
        /// </summary>
        public static bool IsOwnGamePath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            string fileName;
            try {
                fileName = System.IO.Path.GetFileName(path);
            }
            catch {
                return false;
            }

            if (!fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                return false;

            foreach (var name in GameExeNames) {
                if (string.Equals(fileName, name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            try {
                var directory = System.IO.Path.GetDirectoryName(path);
                if (string.IsNullOrWhiteSpace(directory))
                    return false;

                var exeName = System.IO.Path.GetFileNameWithoutExtension(fileName);
                var appInfo = ReadAppInfo(directory, exeName);
                if (appInfo != null)
                    return IsGameAppInfo(appInfo.Value.Company, appInfo.Value.Product);

                // 没有 app.info（精简过 / 被删过）时，退回"看起来像 Unity 游戏目录"的判断
                return System.IO.File.Exists(System.IO.Path.Combine(directory, "UnityPlayer.dll"));
            }
            catch {
                // 路径里有非法字符、无权限读取等：保守地认为不是
                return false;
            }
        }

        /// <summary>
        /// 自动挂载时的严格判定：只认官方文件名，或 app.info 明确写着本作的那种。
        ///
        /// 比 <see cref="IsOwnGamePath"/> 严格，因为这里没有"用户明确选过这个路径"这层信任：
        /// 退回"目录里有 UnityPlayer.dll"会放过其它 Unity 游戏，而在自动挂载场景下
        /// 猜错就是往别人进程里写内存。
        /// </summary>
        public static bool LooksLikeOurGame(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            try {
                var fileName = System.IO.Path.GetFileName(path);
                if (fileName.Length == 0)
                    return false;

                foreach (var name in GameExeNames) {
                    if (string.Equals(fileName, name, StringComparison.OrdinalIgnoreCase))
                        return true;
                }

                var directory = System.IO.Path.GetDirectoryName(path);
                if (string.IsNullOrWhiteSpace(directory))
                    return false;

                var exeName = System.IO.Path.GetFileNameWithoutExtension(fileName);
                var appInfo = ReadAppInfo(directory, exeName);
                return appInfo != null && IsGameAppInfo(appInfo.Value.Company, appInfo.Value.Product);
            }
            catch {
                return false;
            }
        }

        private static (string Company, string Product)? ReadAppInfo(string directory, string exeName)
        {
            var candidates = new[]
            {
                System.IO.Path.Combine(directory, exeName + "_Data", "app.info"),
                System.IO.Path.Combine(directory, "PetitPlanet_Data", "app.info"),
            };

            foreach (var candidate in candidates) {
                if (!System.IO.File.Exists(candidate))
                    continue;

                var lines = System.IO.File.ReadAllLines(candidate);
                if (lines.Length >= 2 && !string.IsNullOrWhiteSpace(lines[0]) && !string.IsNullOrWhiteSpace(lines[1]))
                    return (lines[0].Trim(), lines[1].Trim());
            }

            return null;
        }

        private static bool IsGameAppInfo(string company, string product)
        {
            if (!string.Equals(company, GameCompany, StringComparison.OrdinalIgnoreCase))
                return false;

            foreach (var name in GameProductNames) {
                if (string.Equals(product, name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        /// <summary>当前版本（来自程序集版本，改 csproj 的 Version 即可，不用两处改）</summary>
        public static Version CurrentVersion { get; } = ReadAssemblyVersion();

        private static Version ReadAssemblyVersion()
        {
            var version = typeof(AppInfo).Assembly.GetName().Version ?? new Version(1, 0, 0);
            return new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
        }
    }
}
