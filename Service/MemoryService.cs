using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using PetitPlanetFPSUnlocker.Model;
using PetitPlanetFPSUnlocker.Utility;

namespace PetitPlanetFPSUnlocker.Service
{
    /// <summary>
    /// 本作（星布谷地 / PetitPlanet，内部代号 hyg）的解锁机制：
    /// UnityPlayer.dll 里有个 int 全局 = UnityEngine.Application.targetFrameRate，
    /// 直接往它写值即可改变帧率上限，不需要注入代码。
    ///
    /// 定位方式：**特征码（AOB）扫描**，不绑定固定 RVA。
    /// 实测 1.0.0 的变量地址是 UnityPlayer+0x1E01E60（文件里初值 -1，运行时被写成 60），
    /// 扫描目标（限帧/帧统计代码读它的那几行）：
    ///     8B 05 ?? ?? ?? ??      mov eax, dword ptr [rip+disp]   ; 读 targetFrameRate
    ///     0F 5B C9               cvtdq2ps xmm1, xmm1             ; 帧时间累计
    ///     F3 0F 59 0D ?? ?? ?? ?? mulss xmm1, [rip+disp]
    ///     F3 0F 58 C8            addss xmm1, xmm0
    ///     F3 0F 11 4B 1C         movss [rbx+0x1C], xmm1
    ///     85 C0                  test eax, eax
    ///     7E ??                  jle  skip                        ; <=0 表示不限帧
    ///     ...
    ///     F3 0F 5E C8            divss xmm1, xmm0                 ; 算 1/fps 的帧预算
    /// 命中后取 disp32 算出变量地址，再检查该地址当前值是否在 -1..100000（像不像目标帧率）。
    /// 这样游戏更新后只要限帧代码形状没变，就不用改代码。
    /// </summary>
    public class MemoryService(ConfigService configService) : IDisposable
    {
        public const string SignatureText = "8B 05 ?? ?? ?? ?? 0F 5B C9 F3 0F 59 0D ?? ?? ?? ??";

        private static readonly byte?[] LimiterSignature =
        {
            0x8B, 0x05, null, null, null, null,             // mov eax, [rip+targetFrameRate]
            0x0F, 0x5B, 0xC9,                               // cvtdq2ps xmm1, xmm1
            0xF3, 0x0F, 0x59, 0x0D, null, null, null, null  // mulss xmm1, [rip+const]
        };

        private const uint Access = 0x0400 /*QUERY_INFORMATION*/ | 0x0010 /*VM_READ*/ | 0x0020 /*VM_WRITE*/ | 0x0008 /*VM_OPERATION*/;
        private const uint MEM_COMMIT = 0x1000;
        private const uint PAGE_GUARD = 0x100;
        private const uint PAGE_NOACCESS = 0x01;

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORY_BASIC_INFORMATION
        {
            public IntPtr BaseAddress;
            public IntPtr AllocationBase;
            public uint AllocationProtect;
            public IntPtr RegionSize;
            public uint State;
            public uint Protect;
            public uint Type;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualQueryEx(IntPtr process, IntPtr address, out MEMORY_BASIC_INFORMATION info, IntPtr length);

        private IntPtr _handle = IntPtr.Zero;
        private IntPtr _address = IntPtr.Zero;
        private uint _pid;

        public bool Attached => _handle != IntPtr.Zero && _address != IntPtr.Zero;
        public string LastError { get; private set; } = string.Empty;
        public int LastWritten { get; private set; } = -999;
        public string LocatedBy { get; private set; } = string.Empty;

        public bool Start(int pid, string gamePath)
        {
            Detach();
            LastError = string.Empty;
            _pid = (uint)pid;

            _handle = Native.OpenProcess(Access, false, _pid);
            if (_handle == IntPtr.Zero) {
                LastError = $@"无法打开游戏进程 (pid {pid})，错误码 {Marshal.GetLastWin32Error()}。请以管理员身份运行本工具。";
                return false;
            }

            var moduleBase = ProcessUtils.GetModuleBase(_handle, "UnityPlayer.dll");
            if (moduleBase == IntPtr.Zero) {
                LastError = @"在游戏进程里找不到 UnityPlayer.dll 模块。";
                Detach();
                return false;
            }

            var moduleSize = GetModuleImageSize(moduleBase);
            if (moduleSize <= 0) {
                LastError = @"读取不到 UnityPlayer.dll 的映像大小。";
                Detach();
                return false;
            }

            var address = LocateBySignature(moduleBase, moduleSize);
            if (address == IntPtr.Zero) {
                LastError = $@"特征码没命中，可能这版游戏改了限帧代码：

  {SignatureText}

  在 UnityPlayer.dll 里没找到这段（也可能是本工具还没适配新版本）。
  请把 Player.log / 游戏版本号反馈出来，按 README 的「怎么找的」重新取样。";
                Detach();
                return false;
            }

            _address = address;
            LocatedBy = "AOB 特征码";
            return true;
        }

        /// <summary>定位成功后每次 Update 都保证值等于目标（游戏会在某些时机自己写回 60）</summary>
        public void Update()
        {
            if (!Attached)
                return;

            var config = configService.Config;
            var target = config.FPSTarget;
            if (config.UsePowerSave) {
                var foreground = Native.GetForegroundWindow();
                Native.GetWindowThreadProcessId(foreground, out var foregroundPid);
                if (foregroundPid != _pid)
                    target = config.BackgroundFPS;
            }

            target = Math.Clamp(target, 1, 1000);
            if (target == LastWritten && ReadInt(_address) == target)
                return;

            WriteInt(_address, target);
            LastWritten = target;
        }

        public void SetPriority(int priorityIndex)
        {
            if (_handle == IntPtr.Zero)
                return;

            // 0 Realtime / 1 High / 2 Above Normal / 3 Normal / 4 Below Normal / 5 Low
            uint cls = priorityIndex switch
            {
                0 => 0x00000100, // REALTIME_PRIORITY_CLASS
                1 => 0x00000080, // HIGH_PRIORITY_CLASS
                2 => 0x00008000, // ABOVE_NORMAL_PRIORITY_CLASS
                3 => 0x00000020, // NORMAL_PRIORITY_CLASS
                4 => 0x00004000, // BELOW_NORMAL_PRIORITY_CLASS
                _ => 0x00000040, // IDLE_PRIORITY_CLASS
            };
            Native.SetPriorityClass(_handle, cls);
        }

        public void OnGameExit() => Detach();

        private void Detach()
        {
            if (_handle != IntPtr.Zero) {
                Native.CloseHandle(_handle);
                _handle = IntPtr.Zero;
            }
            _address = IntPtr.Zero;
            _pid = 0;
            LastWritten = -999;
            LocatedBy = string.Empty;
        }

        // ---------- 特征码扫描 ----------

        private int GetModuleImageSize(IntPtr moduleBase)
        {
            var header = new byte[0x400];
            if (!Native.ReadProcessMemory(_handle, moduleBase, header, header.Length, out var read) || read < 0x200)
                return 0;
            if (header[0] != (byte)'M' || header[1] != (byte)'Z')
                return 0;

            var peOffset = BitConverter.ToInt32(header, 0x3C);
            if (peOffset <= 0 || peOffset + 0x18 + 0x40 > header.Length)
                return 0;
            if (header[peOffset] != (byte)'P' || header[peOffset + 1] != (byte)'E')
                return 0;

            // OptionalHeader.SizeOfImage：PE32 / PE32+ 都在 +0x38
            return BitConverter.ToInt32(header, peOffset + 0x18 + 0x38);
        }

        private IntPtr LocateBySignature(IntPtr moduleBase, int moduleSize)
        {
            const int ChunkSize = 1 << 20;
            var pattern = LimiterSignature;
            var buffer = new byte[ChunkSize + pattern.Length];
            var baseAddress = (ulong)moduleBase.ToInt64();
            var endAddress = baseAddress + (ulong)moduleSize;
            var cursor = baseAddress;

            while (cursor < endAddress) {
                MEMORY_BASIC_INFORMATION info;
                if (VirtualQueryEx(_handle, new IntPtr((long)cursor), out info, new IntPtr(Marshal.SizeOf<MEMORY_BASIC_INFORMATION>())) == IntPtr.Zero)
                    break;

                var regionBase = (ulong)info.BaseAddress.ToInt64();
                var regionSize = (ulong)info.RegionSize.ToInt64();
                if (regionSize == 0 || regionBase + regionSize <= cursor)
                    break;

                var readable = info.State == MEM_COMMIT && (info.Protect & (PAGE_GUARD | PAGE_NOACCESS)) == 0;
                if (readable) {
                    var position = regionBase;
                    var regionEnd = regionBase + regionSize;
                    while (position < regionEnd) {
                        var blockSize = (int)Math.Min((ulong)ChunkSize, regionEnd - position);
                        var want = (int)Math.Min((ulong)(blockSize + pattern.Length - 1), regionEnd - position);

                        if (Native.ReadProcessMemory(_handle, new IntPtr((long)position), buffer, want, out var read) && read >= blockSize) {
                            for (var i = 0; i + pattern.Length <= read; i++) {
                                if (i >= blockSize)
                                    break; // 跨块部分留给下一块
                                if (!MatchesAt(buffer, i, pattern))
                                    continue;

                                var matchAddress = position + (ulong)i;
                                var displacement = BitConverter.ToInt32(buffer, i + 2);
                                var target = (ulong)((long)matchAddress + 6 + displacement);

                                if (target < baseAddress || target >= endAddress)
                                    continue;

                                var current = ReadInt(new IntPtr((long)target));
                                if (current is >= -1 and <= 100000)
                                    return new IntPtr((long)target);
                            }
                        }

                        position += (ulong)blockSize;
                    }
                }

                cursor = regionBase + regionSize;
            }

            return IntPtr.Zero;
        }

        private static bool MatchesAt(byte[] buffer, int offset, byte?[] pattern)
        {
            for (var i = 0; i < pattern.Length; i++) {
                var expected = pattern[i];
                if (expected.HasValue && buffer[offset + i] != expected.Value)
                    return false;
            }
            return true;
        }

        // ---------- 读写 ----------

        private int? ReadInt(IntPtr address)
        {
            var buffer = new byte[4];
            if (Native.ReadProcessMemory(_handle, address, buffer, buffer.Length, out var read) && read == buffer.Length)
                return BitConverter.ToInt32(buffer, 0);
            return null;
        }

        private void WriteInt(IntPtr address, int value)
        {
            var buffer = BitConverter.GetBytes(value);
            Native.WriteProcessMemory(_handle, address, buffer, buffer.Length, out _);
        }

        public void Dispose()
        {
            Detach();
        }
    }
}
