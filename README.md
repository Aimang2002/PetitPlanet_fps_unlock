<div align="center">

<img src="docs/icon.png" width="88" alt="PetitPlanet FPS Unlocker">

# PetitPlanet FPS Unlocker

**Unlocks the 60 FPS cap in *PetitPlanet* (PC)**

<sub>Writes one integer · no injection · no file edits · signature-based locating</sub>

<img alt="version" src="https://img.shields.io/badge/version-1.2.1-4EA1FF?style=flat-square">
<img alt="platform" src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-24292f?style=flat-square&logo=windows&logoColor=white">
<img alt="runtime" src="https://img.shields.io/badge/.NET-8%20Desktop%20Runtime-512BD4?style=flat-square&logo=dotnet&logoColor=white">
<img alt="verified" src="https://img.shields.io/badge/verified-CN%20client%20only-F0B429?style=flat-square">
<img alt="license" src="https://img.shields.io/badge/license-MIT-3fb950?style=flat-square">

[**Download**](https://github.com/AizawaHikaru233/PetitPlanet_fps_unlock/releases) · [中文说明](README.zh-CN.md) · [How it works](#how-it-works) · [Disclaimer](#disclaimer)

</div>

---

| Measured | Footprint | Locating |
| :---: | :---: | :---: |
| **60 → 240 fps**<br><sub>PresentMon, 4K / 240 Hz</sub> | **1 integer**<br><sub>`Application.targetFrameRate`</sub> | **AOB signature**<br><sub>no fixed offsets</sub> |

> [!WARNING]
> This is an **unofficial third-party tool**, not affiliated with miHoYo or the game's developer. Using third-party
> plugins **may get your account banned** — use at your own risk. Verified **on the CN client only**; the global
> build is untested. Full terms: [Disclaimer](#disclaimer).

## Features

| | |
| --- | --- |
| **FPS unlock** | Rewrites Unity's target frame rate. The game writes 60 back (e.g. after login); the tool re-applies your value every 250 ms |
| **Signature locating** | Scans the limiter code in `UnityPlayer.dll` at runtime and derives the variable address — small game updates don't need a rebuild |
| **No hardcoded process name** | The game is identified from the exe in *Options → Setup* (Unity window + same file / same name / same folder), so a renamed main executable such as `anselintegrationtestapp.exe` works too |
| **Safety boundary** | The address is validated (-1..100000) before writing; if the signature doesn't match the tool refuses to run instead of writing blindly |
| **Power saving** | Drops to 10 fps when the game loses focus, restores on return; plus process priority, tray icon, auto-close, start minimized |
| **Launch options** | Borderless window / borderless fullscreen / exclusive fullscreen and monitor selection; borderless window and fullscreen are mutually exclusive |
| **Custom resolution** | Works in fullscreen and windowed mode. Fullscreen: temporarily switches the desktop display mode (picks the highest refresh rate available for that resolution) and restores it on exit. Windowed: resizes the game window after the game applies its own settings |
| **Auto attach** | Start the game first if you like; the tool takes over as soon as the process appears |
| **Update check** | Queries the latest GitHub release, at most one reminder per version per 7 days, silent when offline |

## Changes from upstream

This repository is a fork of
[AizawaHikaru233/PetitPlanet_fps_unlock](https://github.com/AizawaHikaru233/PetitPlanet_fps_unlock) and fixes a
class of "point it at a different exe and it silently stops working" bugs on top of upstream v1.1.1:

| Issue | Symptom | Fix |
| --- | --- | --- |
| **Hardcoded process name** | Pointing the path at the game's own `anselintegrationtestapp.exe` (same binary as `PetitPlanet.exe`, started under a different name) left the tool doing nothing, with no error at all | The game is identified from the exe in *Options → Setup* plus a Unity window and a matching signature — the process name is not consulted |
| **Silent attach failures** | When no process matched, the poll spun every second while the UI, tray and config all looked fine | A 20-second attach timeout is reported, and a game that exits before being hooked is reported too |
| **No retry after a failure** | One failed attach killed the background poll for good; only a restart helped | The error is reported once per cause and the poll keeps retrying |
| **Setup killed the game** | Auto-detection called `TerminateProcess` on the Unity window it found, and leaked the handle on the mismatch path | It now only reads the path; handles are released properly |
| **`PetitPlanet.exe` only** | The Browse button rejected any other file name | It validates "has a `<name>_Data` folder beside it / folder contains `UnityPlayer.dll`" instead |
| **Hardcoded `app.info` folder** | A renamed executable had no `PetitPlanet_Data`, so the registry lookup failed | The data folder is derived from the exe name, falling back to the official one |
| **Game-folder check used the CWD** | Launching from elsewhere missed the "don't put the tool in the game folder" guard | It checks the tool's own directory and also recognises `UnityPlayer.dll` |
| **Hardcoded config ownership check** (merged from upstream v1.1.1) | A renamed path was treated as "another unlocker" and silently cleared | Ownership is decided from `app.info`'s product name and the Unity folder layout |

## Screenshots

<p align="center">
  <img src="docs/settings.png" width="45%" alt="Settings dialog">
  &nbsp;&nbsp;
  <img src="docs/about.png" width="45%" alt="About dialog">
</p>

## How it works

The game limits itself through Unity's target frame rate. At runtime the tool scans `UnityPlayer.dll` for the code
that consumes it:

```asm
8B 05 ?? ?? ?? ??        mov  eax, dword ptr [rip+disp]   ; targetFrameRate
0F 5B C9                 cvtdq2ps xmm1, xmm1             ; frame time accumulator
F3 0F 59 0D ?? ?? ?? ??  mulss xmm1, dword ptr [rip+disp]
F3 0F 58 C8              addss xmm1, xmm0
F3 0F 11 4B 1C           movss dword ptr [rbx+0x1C], xmm1
85 C0                    test eax, eax
7E ??                    jle  skip                        ; <= 0 means unlimited
F3 0F 5E C8              divss xmm1, xmm0                 ; frame budget = 1/fps
```

The `disp32` gives the address of the variable. The tool validates it (current value must be in -1..100000), then
writes the requested value. **If the signature doesn't match it refuses to run** — writing to a wrong address would
crash the game.

The ceiling is the current display refresh rate: vsync stays on.

## Quick start

| | |
| --- | --- |
| OS | Windows 10 / 11 x64 |
| Runtime | [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (the exe does **not** bundle it) |
| Rights | Administrator (the app re-launches itself elevated) |
| Game | tested with 1.0.0 (2026-12) |
| Server | **CN client only**; the global build is untested |

1. Run `PetitPlanetFPSUnlocker.exe`
2. `Options → Setup` — the install path is detected from the launcher registry
   (`HKCU\Software\miHoYo\HYP\standalone\1_0\hyg_cn\*\hyg_cn\GameInstallPath`), or browse to `PetitPlanet.exe`
3. Set the frame rate and press **Start Game** — or start the game yourself; the tool attaches automatically
4. `Options → Settings` for power saving, priority and launch options

Settings live in `PetitPlanetFPSUnlocker.json` next to the exe, so this tool can sit in the same folder as other unlockers without overwriting their config. An existing `fps_config.json` is migrated once on first launch, but only when its game path belongs to this game.

## Limitations

- **Fullscreen custom resolution = temporary desktop display-mode switch**: the game's borderless-fullscreen window
  follows desktop mode changes (verified live). Right after the game process is created the tool switches the desktop
  to the requested resolution — picking the highest refresh rate available for it, so the vsync ceiling doesn't drop
  along with the resolution — and explicitly replays the saved original mode when the game or the tool exits.
  If the display doesn't support the requested resolution, the tool warns and starts at the original one.
- **Windowed custom resolution**: about 6 seconds after launch the game applies its own display settings
  (resolution + fullscreen mode) and ignores Unity's `-screen-width` / `-screen-height` as well as the `Screenmanager`
  PlayerPrefs. The unlocker therefore marks the game as *windowed* in its own settings right before launch, waits for that
  pass, then resizes the game window to the requested size, and restores your settings when the game exits.
- **"Borderless window" temporarily rewrites the game's display preference**: it uses Unity's own `-popupwindow`, and it is
  mutually exclusive with "Fullscreen". Combined with "Custom Resolution" you get a frameless window at a smaller
  resolution. Your settings are restored when the game (or the unlocker) exits; if the tool is force-killed, the game will
  start windowed once — just change it back in the in-game graphics settings.
- **No HDR / mobile-UI switches**: those options of the original unlocker have no effect here (or need to call game
  functions), so they were removed
- **No vsync toggle** (yet) — the refresh rate is the hard ceiling
- The signature is build-dependent: after a large update it may need re-checking
- Unofficial tool — no guarantee that it stays safe or functional in future versions

## Disclaimer

> [!IMPORTANT]
> **Please read this section before using the tool.**

- This is an **unofficial third-party tool**. It is **not affiliated with, endorsed by, or authorized by** miHoYo /
  HoYoverse or the game's developer.
- Using this tool or any third-party plugin **may lead to a ban or other penalties** on your account. You use it at
  your own risk, and you are responsible for following the game's terms of service.
- Verified **on the CN client only**. The global (OS) build has not been tested and may not work, or may be detected
  differently.
- The tool writes a single integer into the running game process; it does not modify game files, saves or network
  traffic. That does not guarantee it stays functional or undetected in future versions.
- The authors are not liable for any direct or indirect consequence of using this tool.

## Build

```powershell
dotnet publish -c ReleaseMin -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=none `
  -o dist
```

`--shot <file.png>` renders the main window, the settings dialog and the About dialog to PNGs (self-check helper,
independent of the desktop state).

## Credits & license

- UI and general approach based on [genshin-fps-unlock](https://github.com/34736384/genshin-fps-unlock) (MIT, by 34736384)
- The icon is taken from the game executable for recognizability; it is miHoYo artwork and not covered by the MIT
  license — replace `Resources/icon.ico` if you redistribute
- Released under the [MIT license](LICENSE)
