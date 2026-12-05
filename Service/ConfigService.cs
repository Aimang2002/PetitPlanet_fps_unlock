using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using PetitPlanetFPSUnlocker.Model;

namespace PetitPlanetFPSUnlocker.Service
{
    public class ConfigService
    {
        private object _lock = new();

        public Config Config { get; private set; } = new();

        /// <summary>配置里的游戏路径指向别的解锁器、已被清空（UI 可据此提示一次）</summary>
        public bool GamePathWasForeign { get; private set; }

        /// <summary>旧版 fps_config.json 被本工具采纳并迁移到新文件名</summary>
        public bool ConfigWasMigrated { get; private set; }

        public ConfigService()
        {
            Load();
            Sanitize();
            L10n.SetLanguage(Config.Language);
        }

        private void Load()
        {
            var configPath = GetFullPath();
            if (File.Exists(configPath)) {
                ReadInto(configPath);
                return;
            }

            // 新文件不存在：尝试从旧版共用的 fps_config.json 迁移一次。
            // 只认领属于本工具的配置——同目录可能还放着其它解帧工具（它们仍用旧文件名）。
            var legacyPath = GetLegacyPath();
            if (!File.Exists(legacyPath))
                return;

            var legacy = TryRead(legacyPath);
            if (legacy == null)
                return;

            // 有路径但不是本作的 exe → 是别的工具的配置，原样放着，不读也不改
            if (!string.IsNullOrWhiteSpace(legacy.GamePath) && !AppInfo.IsOwnGamePath(legacy.GamePath))
                return;

            Config = legacy;
            ConfigWasMigrated = true;
            Save();
        }

        private void ReadInto(string configPath)
        {
            var config = TryRead(configPath);
            if (config != null)
                Config = config;
        }

        private static Config? TryRead(string path)
        {
            try {
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<Config>(json);
            }
            catch {
                // 配置损坏就当没有，别让工具起不来
                return null;
            }
        }

        private void Sanitize()
        {
            Config.FPSTarget = Math.Clamp(Config.FPSTarget, 1, 1000);
            Config.Priority = Math.Clamp(Config.Priority, 0, 5);
            Config.CustomResX = Math.Clamp(Config.CustomResX, 200, 7680);
            Config.CustomResY = Math.Clamp(Config.CustomResY, 200, 4320);
            Config.MonitorNum = Math.Clamp(Config.MonitorNum, 1, 100);
            Config.Language = L10n.Normalize(Config.Language);

            // 兜底：即使配置是人手拷来的，也不要用它去启动别的游戏
            if (!string.IsNullOrWhiteSpace(Config.GamePath) && !AppInfo.IsOwnGamePath(Config.GamePath)) {
                Config.GamePath = string.Empty;
                GamePathWasForeign = true;
            }
        }

        private static string GetFullPath()
        {
            return Path.Combine(AppContext.BaseDirectory, AppInfo.ConfigFileName);
        }

        private static string GetLegacyPath()
        {
            return Path.Combine(AppContext.BaseDirectory, AppInfo.LegacyConfigFileName);
        }

        public void Save()
        {
            lock (_lock) {
                var configPath = GetFullPath();
                var json = JsonSerializer.Serialize(Config, new JsonSerializerOptions { WriteIndented = true });

                bool wasHidden = false;
                if (File.Exists(configPath)) {
                    var attributes = File.GetAttributes(configPath);
                    if ((attributes & FileAttributes.Hidden) != 0) {
                        wasHidden = true;
                        File.SetAttributes(configPath, attributes & ~FileAttributes.Hidden);
                    }
                }

                try {
                    using var fs = new FileStream(configPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough);
                    using var sw = new StreamWriter(fs, Encoding.UTF8);
                    sw.Write(json);
                }
                finally {
                    if (wasHidden && File.Exists(configPath)) {
                        var attributes = File.GetAttributes(configPath);
                        File.SetAttributes(configPath, attributes | FileAttributes.Hidden);
                    }
                }
            }

        }

    }
}
