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

        /// <summary>本工具负责启动/挂载的游戏主程序名（用于校验配置里的路径归属）</summary>
        public static readonly string[] GameExeNames = { "PetitPlanet.exe" };

        /// <summary>配置文件放在 exe 同目录；文件名带工具名，避免与其它解锁器共存时互相覆盖</summary>
        public const string ConfigFileName = "PetitPlanetFPSUnlocker.json";

        /// <summary>旧版共用的配置名：只在首次启动时按归属迁移一次，绝不改写它</summary>
        public const string LegacyConfigFileName = "fps_config.json";

        /// <summary>判断这个路径是不是本工具的目标游戏</summary>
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

            foreach (var name in GameExeNames) {
                if (string.Equals(fileName, name, StringComparison.OrdinalIgnoreCase))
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
