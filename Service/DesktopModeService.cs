using System;
using System.Runtime.InteropServices;

namespace PetitPlanetFPSUnlocker.Service
{
    /// <summary>
    /// 全屏自定义分辨率：临时切换桌面显示模式。
    ///
    /// 实测（2026-12-04，1.0.0，2560x1440@240 显示器）：本作的无边框全屏窗口完全跟随桌面
    /// 模式切换——运行中把桌面切到 1920x1080，游戏窗口 1 秒内跟随，且 8 秒内不会自己改回。
    /// 因此全屏跑自定义分辨率不需要动游戏：启动前把桌面切过去，退出时恢复。
    ///
    /// 两个实测出来的坑：
    ///   · 同一分辨率在模式列表里有多档刷新率（1080p 有 50/60/120/165/200/240Hz），
    ///     必须选最高刷新率的那个模式——否则垂直同步天花板会跟着分辨率一起被拉低；
    ///   · 恢复时不能传空 DEVMODE（那是 no-op），必须显式重放切换前保存的当前模式。
    /// </summary>
    public sealed class DesktopModeService : IDisposable
    {
        private const int ENUM_CURRENT_SETTINGS = -1;
        private const int DISP_CHANGE_SUCCESSFUL = 0;

        private readonly object _gate = new();
        private DEVMODE _saved;
        private string? _deviceName;
        private bool _switched;

        public bool IsSwitched { get { lock (_gate) return _switched; } }

        public DesktopModeService()
        {
            // 兜底：工具被强杀/正常退出时尽量把桌面模式还原
            AppDomain.CurrentDomain.ProcessExit += (_, _) => Restore();
        }

        /// <summary>
        /// 把 monitorNum 显示器临时切到 width x height（自动选该分辨率下刷新率最高的模式）。
        /// monitorNum 从 1 开始，与 Unity -monitor 一致。
        /// </summary>
        public bool Switch(int width, int height, int monitorNum, out string error)
        {
            lock (_gate) {
                error = string.Empty;

                var device = ResolveDevice(monitorNum);

                var current = NewDevMode();
                if (!EnumDisplaySettings(device, ENUM_CURRENT_SETTINGS, ref current)) {
                    error = L10n.T("Failed to read the current display mode.", "读取当前显示模式失败。");
                    return false;
                }

                var best = FindBestMode(device, width, height);
                if (best == null) {
                    error = L10n.T(
                        $"The display does not support {width}x{height}. Starting with the original resolution.",
                        $"显示器不支持 {width}x{height}，将按原分辨率启动。");
                    return false;
                }

                var mode = best.Value;
                var rc = ChangeDisplaySettingsEx(device, ref mode, IntPtr.Zero, 0, IntPtr.Zero);
                if (rc != DISP_CHANGE_SUCCESSFUL) {
                    error = L10n.T(
                        $"Failed to switch the display mode (error {rc}). Starting with the original resolution.",
                        $"切换显示模式失败（错误码 {rc}），将按原分辨率启动。");
                    return false;
                }

                _saved = current;
                _deviceName = device;
                _switched = true;
                return true;
            }
        }

        /// <summary>重放切换前保存的显示模式；没切过就是 no-op</summary>
        public void Restore()
        {
            lock (_gate) {
                if (!_switched)
                    return;
                var mode = _saved;
                var device = _deviceName;
                _switched = false;
                _deviceName = null;
                ChangeDisplaySettingsEx(device, ref mode, IntPtr.Zero, 0, IntPtr.Zero);
            }
        }

        public void Dispose() => Restore();

        /// <summary>monitorNum(1-based) → EnumDisplayDevices 索引；取不到就退回主屏（null）</summary>
        private static string? ResolveDevice(int monitorNum)
        {
            var index = Math.Max(0, monitorNum - 1);
            for (var i = 0; i <= index; i++) {
                var device = new DISPLAY_DEVICE();
                if (EnumDisplayDevices(null, (uint)i, ref device, 0) == 0)
                    return null;
                if (i == index && (device.StateFlags & 1 /* DISPLAY_DEVICE_ATTACHED_TO_DESKTOP */) != 0)
                    return device.DeviceName;
            }
            return null;
        }

        private static DEVMODE? FindBestMode(string? device, int width, int height)
        {
            DEVMODE? best = null;
            for (var i = 0; ; i++) {
                var mode = NewDevMode();
                if (!EnumDisplaySettings(device, i, ref mode))
                    break;
                if (mode.dmPelsWidth != width || mode.dmPelsHeight != height)
                    continue;
                if (best == null || mode.dmDisplayFrequency > best.Value.dmDisplayFrequency)
                    best = mode;
            }
            return best;
        }

        private static DEVMODE NewDevMode()
        {
            var mode = new DEVMODE();
            mode.dmSize = (short)Marshal.SizeOf<DEVMODE>();
            return mode;
        }

        // ---------- Win32 ----------

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;

            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;

            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;

            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;

            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;

            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAY_DEVICE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceKey;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool EnumDisplaySettings(string? lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int ChangeDisplaySettingsEx(string? lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, int dwflags, IntPtr lParam);
    }
}
