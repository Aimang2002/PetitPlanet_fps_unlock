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

        /// <summary>当前版本（来自程序集版本，改 csproj 的 Version 即可，不用两处改）</summary>
        public static Version CurrentVersion { get; } = ReadAssemblyVersion();

        private static Version ReadAssemblyVersion()
        {
            var version = typeof(AppInfo).Assembly.GetName().Version ?? new Version(1, 0, 0);
            return new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
        }
    }
}
