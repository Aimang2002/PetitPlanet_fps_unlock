# PetitPlanet FPS Unlocker

<https://github.com/AizawaHikaru233/PetitPlanet_fps_unlock> · **[中文说明](README.zh-CN.md)** · **[网页版介绍](docs/index.html)**

![Overview](docs/preview.png)

Unlocks the 60 FPS cap in **PetitPlanet / 星布谷地** (PC).

Fork of [genshin-fps-unlock](https://github.com/34736384/genshin-fps-unlock) (MIT) — the UI is kept as-is,
the unlock backend is rewritten for this game. No code injection, no file patching: it writes one integer
inside the running game process and keeps it applied.

## Features

- **FPS unlock** — raises `Application.targetFrameRate`; the variable is located by **AOB signature scan**
  at runtime, not by a hard-coded offset, so small game updates usually keep working
- **Keeps the value applied** — the game rewrites it back to 60 (e.g. after logging in), the tool re-applies it
  every 250 ms
- **Power saving** — drops to 10 FPS when the game is not the foreground window
- **Process priority**, tray icon, auto-close, start minimized
- **Launch options** — resolution, borderless/exclusive fullscreen, monitor selection
  (Unity switches `-screen-width/-screen-height/-screen-fullscreen/-window-mode/-monitor`)
- **Attaches to an already running game** — you don't have to start the game from the tool
- **Update check** — asks the GitHub Releases API for the latest tag (7-day throttle, silent when offline; no
  telemetry). The About dialog shows the repository link and a *Check updates* button

## Requirements

| | |
|---|---|
| OS | Windows 10 / 11 x64 |
| Runtime | [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (the exe does **not** bundle it) |
| Rights | Administrator — the app re-launches itself elevated, writing into the game process needs it |
| Game | tested with `1.0.0` (2026-12) |
| Server | **CN client only** — the global/OS build is untested and may not work |

## Usage

1. Run `PetitPlanetFPSUnlocker.exe`.
2. `Options → Setup` — the install path is detected from the miHoYo launcher registry
   (`HKCU\Software\miHoYo\HYP\standalone\1_0\hyg_cn\*\hyg_cn\GameInstallPath`), or browse to `PetitPlanet.exe`.
3. Pick an FPS value and press **Start Game** (or start the game yourself; the tool attaches within a second).
4. `Options → Settings` for power saving / priority / launch options.

Settings are saved to `fps_config.json` next to the exe.

## How it works

The game limits itself through Unity's target frame rate. At runtime the tool scans `UnityPlayer.dll` for the
frame-statistics code that consumes it (version 1.0.0, variable at `UnityPlayer+0x1E01E60`):

```
8B 05 ?? ?? ?? ??        mov  eax, dword ptr [rip+disp]   ; targetFrameRate
0F 5B C9                 cvtdq2ps xmm1, xmm1
F3 0F 59 0D ?? ?? ?? ??  mulss xmm1, dword ptr [rip+disp]
F3 0F 58 C8              addss xmm1, xmm0
F3 0F 11 4B 1C           movss dword ptr [rbx+0x1C], xmm1  ; frame time accumulator
85 C0                    test eax, eax
7E ??                    jle  skip                        ; <= 0 means unlimited
...
F3 0F 5E C8              divss xmm1, xmm0                 ; frame budget = 1/fps
```

The `disp32` gives the address of the variable. The tool validates it (current value must be in -1..100000),
then writes the requested value. If the signature does not match, it refuses to run instead of writing to an
unverified address — a wrong address would crash the game.

The ceiling is the current display refresh rate (vsync stays on).

## Known limitations

- **No HDR / mobile-UI switches.** Those options of the original unlocker are game-specific and were removed.
- **No vsync toggle** (yet) — the refresh rate is the hard ceiling.
- The signature is game-build dependent: after a big update the tool may refuse to run until it is re-checked.
- Unofficial tool. It only writes one integer in memory and does not modify game files or saves; still, no one can
  guarantee that the game's anti-cheat will never care. Use at your own risk.

## Build

```powershell
dotnet publish -c ReleaseMin -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=none `
  -o dist
```

`--shot <file.png>` renders the main window, the settings dialog and the About dialog to PNGs (self-check helper;
independent of the desktop state).

## Disclaimer

- This is an **unofficial third-party tool**. It is **not affiliated with, endorsed by, or authorized by
  miHoYo / HoYoverse** or the game's developer.
- Using this tool or any third-party plugin **may lead to a ban or other penalties** on your account. You use it
  at your own risk, and you are responsible for complying with the game's terms of service.
- Verified **only on the CN client**. The global (OS) build has not been tested and may not work, or may be
  detected differently.
- The tool writes a single integer into the running game process; it does not modify game files, saves or
  network traffic. That does not guarantee it stays functional or undetected in future versions.
- The authors are not liable for any direct or indirect consequence of using this tool.

## Credits

- Upstream: [genshin-fps-unlock](https://github.com/34736384/genshin-fps-unlock) by 34736384 (MIT) — the WinForms
  UI, config handling and the general approach are taken from there.
- The application icon is taken from the game executable so the tool is recognizable; it is miHoYo artwork and
  is not covered by the MIT license. Replace `Resources/icon.ico` if you redistribute this.

## License

MIT — see [LICENSE](LICENSE).
