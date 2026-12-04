using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PetitPlanetFPSUnlocker.Model
{
    public class Config
    {
        public string GamePath { get; set; } = "";

        public bool AutoStart { get; set; }
        public bool AutoClose { get; set; }
        public bool Fullscreen { get; set; } = true;
        public bool BorderlessWindowed { get; set; }
        public bool UseCustomRes { get; set; }
        public bool IsExclusiveFullscreen { get; set; }
        public bool StartMinimized { get; set; }
        public bool UsePowerSave { get; set; }

        public int FPSTarget { get; set; } = 240;
        public int BackgroundFPS { get; set; } = 10;
        public int CustomResX { get; set; } = 1920;
        public int CustomResY { get; set; } = 1080;
        public int MonitorNum { get; set; } = 1;
        public int Priority { get; set; } = 3;
        public string AdditionalCommandLine { get; set; } = "";
        public string Language { get; set; } = "auto";

        /// <summary>上次提示过的版本 tag（同一版本 7 天内不再打扰）</summary>
        public string LastNotifiedVersion { get; set; } = "";
        public long LastNotifyUnixSeconds { get; set; }
    }
}