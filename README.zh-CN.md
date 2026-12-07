<div align="center">

<img src="docs/icon.png" width="88" alt="PetitPlanet FPS Unlocker">

# PetitPlanet FPS Unlocker

**解锁《星布谷地》PC 端的 60 帧上限**

<sub>只写一个整数 · 不注入 · 不改游戏文件 · 特征码定位</sub>

<img alt="version" src="https://img.shields.io/badge/version-1.2.1-4EA1FF?style=flat-square">
<img alt="platform" src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-24292f?style=flat-square&logo=windows&logoColor=white">
<img alt="runtime" src="https://img.shields.io/badge/.NET-8%20Desktop%20Runtime-512BD4?style=flat-square&logo=dotnet&logoColor=white">
<img alt="verified" src="https://img.shields.io/badge/verified-CN%20client%20only-F0B429?style=flat-square">
<img alt="license" src="https://img.shields.io/badge/license-MIT-3fb950?style=flat-square">

[**下载最新版**](https://github.com/AizawaHikaru233/PetitPlanet_fps_unlock/releases) · [English](README.md) · [工作原理](#工作原理) · [免责声明](#免责声明)

</div>

---

| 实测帧率 | 改动范围 | 定位方式 |
| :---: | :---: | :---: |
| **60 → 240 fps**<br><sub>PresentMon，4K / 240 Hz</sub> | **1 个整数**<br><sub>`Application.targetFrameRate`</sub> | **AOB 特征码**<br><sub>不依赖固定偏移</sub> |

> [!WARNING]
> 本工具为**非官方第三方工具**，与米哈游及《星布谷地》官方无任何关联。使用第三方插件**存在封号风险**，风险自负；
> 目前**仅在国服客户端验证生效**，国际服未测试。完整条款见 [免责声明](#免责声明)。

## 功能

| | |
| --- | --- |
| **解除帧率上限** | 改写 Unity 的目标帧率；游戏在登录等时机会写回 60，工具每 250 ms 重新写回 |
| **特征码定位** | 运行时扫描 `UnityPlayer.dll` 的限帧代码反推变量地址，游戏小更新不必重编 |
| **不认进程名** | 按「路径设置」里的 exe 识别游戏（Unity 窗口 + 同名/同目录/同文件），改名后的主程序（如 `anselintegrationtestapp.exe`）同样能用 |
| **安全边界** | 命中后先校验值域（-1..100000）再写入；特征码不匹配直接拒绝运行，不盲写地址 |
| **后台降帧** | 游戏失焦时降到 10 fps，回到游戏自动恢复；另有进程优先级、托盘、自动关闭、最小化启动 |
| **启动参数** | 无边框窗口化 / 无边框 / 独占全屏、指定显示器；「无边框窗口化」与「全屏」互斥 |
| **自定义分辨率** | 全屏与窗口化均可用：全屏走临时切换桌面显示模式（自动选该分辨率下最高刷新率），窗口化走启动后改窗口 |
| **自动挂载** | 先开游戏再开工具也行，检测到进程即接管 |
| **更新检测** | 查询 GitHub Releases 最新版本，同一版本 7 天内只提醒一次；断网时静默 |

## 与上游的差异

本仓库是 [AizawaHikaru233/PetitPlanet_fps_unlock](https://github.com/AizawaHikaru233/PetitPlanet_fps_unlock) 的 fork，
在上游 v1.1.1 的基础上修掉了一批「改了路径就不工作、而且不报错」的问题：

| 问题 | 现象 | 修复 |
| --- | --- | --- |
| **识别写死进程名** | 把路径指向游戏自带的 `anselintegrationtestapp.exe`（与 `PetitPlanet.exe` 同一二进制、改名启动）后，既不报错也不解锁 | 改按「路径设置」里的 exe + Unity 窗口 + 特征码确认来识别，不再看进程名 |
| **挂载失败静默** | 匹配不到进程时每秒空转，界面、托盘、配置全都正常，看不出没生效 | 启动后 20 秒未接管会明确提示；游戏在接管前退出也会报错 |
| **失败后不再重试** | 一次挂载失败就让后台轮询永久退出，只能重启工具 | 记录错误（同因去重）后继续重试 |
| **路径设置会杀游戏** | Setup 自动检测到 Unity 窗口后 `TerminateProcess` 直接结束游戏，且不匹配分支漏 `CloseHandle` | 只读路径、不结束进程，句柄正确释放 |
| **只认 `PetitPlanet.exe`** | 浏览按钮强制文件名，改名后的主程序选不了 | 改为校验「与 `<名字>_Data` 同目录 / 目录内有 `UnityPlayer.dll`」 |
| **`app.info` 目录写死** | 改名启动时找不到 `PetitPlanet_Data`，注册表反查失败 | 按 exe 名推导数据目录，保留官方名兜底 |
| **游戏目录检查用 CWD** | 从别处启动时漏判"工具被放进游戏目录" | 改为检查自身所在目录，并识别 `UnityPlayer.dll` |
| **配置归属校验写死**（随上游 v1.1.1 合并） | 会把改名后的路径当成"别的解帧工具"清空 | 按 `app.info` 的产品名 / Unity 目录结构判断归属 |

## 界面

<p align="center">
  <img src="docs/settings.png" width="45%" alt="Settings 界面">
  &nbsp;&nbsp;
  <img src="docs/about.png" width="45%" alt="About 界面">
</p>

## 工作原理

游戏通过 Unity 的目标帧率自我限帧。工具在 `UnityPlayer.dll` 里扫描读取这个变量的限帧代码：

```asm
8B 05 ?? ?? ?? ??        mov  eax, dword ptr [rip+disp]   ; targetFrameRate
0F 5B C9                 cvtdq2ps xmm1, xmm1             ; 帧时间累计
F3 0F 59 0D ?? ?? ?? ??  mulss xmm1, dword ptr [rip+disp]
F3 0F 58 C8              addss xmm1, xmm0
F3 0F 11 4B 1C           movss dword ptr [rbx+0x1C], xmm1
85 C0                    test eax, eax
7E ??                    jle  skip                        ; <= 0 表示不限帧
F3 0F 5E C8              divss xmm1, xmm0                 ; 1/fps 帧预算
```

命中后用 `disp32` 算出变量地址，先校验当前值是否落在 -1..100000（像不像目标帧率），再写入设定值。
**特征码不匹配时直接拒绝运行**——写错地址会让游戏崩溃。

天花板是当前显示器刷新率：垂直同步仍然开着。

## 快速开始

| 项 | 要求 |
| --- | --- |
| 系统 | Windows 10 / 11 x64 |
| 运行时 | [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)（exe **不内置**） |
| 权限 | 管理员（程序会自行提权） |
| 游戏 | 1.0.0（2026-12）实测 |
| 服务器 | **仅国服客户端**；国际服未测试 |

1. 运行 `PetitPlanetFPSUnlocker.exe`
2. `Options → Setup`：从启动器注册表
   `HKCU\Software\miHoYo\HYP\standalone\1_0\hyg_cn\*\hyg_cn\GameInstallPath` 自动识别安装目录，也可手动选择 `PetitPlanet.exe`
3. 填入帧率，点 **Start Game**；或自行先启动游戏，工具会自动挂载
4. `Options → Settings` 调整后台降帧 / 优先级 / 启动参数

配置保存在 exe 同目录的 `PetitPlanetFPSUnlocker.json`，因此和其它解帧工具放在同一目录也不会互相覆盖。旧版的 `fps_config.json` 会在首次启动时迁移一次——仅当它记录的游戏路径属于本作。

## 已知限制

- **全屏自定义分辨率 = 临时切换桌面显示模式**：本作的无边框全屏窗口完全跟随桌面模式切换（实测），
  工具在游戏启动后把桌面切到目标分辨率——同一分辨率有多档刷新率时自动选最高的，避免把垂直同步
  天花板一起拉低——游戏或工具退出时显式重放原模式。显示器不支持的分辨率会提示后按原分辨率启动。
- **窗口化自定义分辨率**：本作启动约 6 秒后会用「游戏内显示设置」把自己再应用一次（分辨率 + 全屏模式），
  并且无视 Unity 的 `-screen-width` / `-screen-height` 和 `Screenmanager` 那套 PlayerPrefs。工具的做法是在启动前把游戏
  临时标记为窗口化，等那次应用过去后再把游戏窗口改成目标尺寸，游戏退出时还原你的设置。
- **「无边框窗口化」会临时改写游戏的显示偏好**：走的是 Unity 原生 `-popupwindow`，与「无边框窗口化」搭配的
  `自定义分辨率` 即可无标题栏跑在更小的分辨率上。工具或游戏退出时恢复你的设置；若工具被强杀，游戏下次会以窗口化启动，
  进游戏图像设置改回即可。
- **没有 HDR / 手机 UI 开关**：原版解锁器的这两项对本作无效（或需要注入调用游戏函数），已移除
- **不能关垂直同步**（暂未实现），上限受显示器刷新率限制
- 特征码与游戏构建相关：大版本更新后可能需要重新核对
- 非官方工具，无法保证未来版本仍然安全可用

## 免责声明

> [!IMPORTANT]
> **请在使用前完整阅读本节。**

- 本工具为**非官方第三方工具**，与米哈游（miHoYo / HoYoverse）及《星布谷地》官方**没有任何关联**，
  未获其授权或认可。
- 使用本工具或任何第三方插件**可能导致账号被封禁或处罚**，风险由使用者自行承担；
  请自行阅读并遵守游戏用户协议。
- 目前**仅在国服（CN）客户端验证生效**；国际服（OS）未验证，可能无效或触发不同检测。
- 工具只在运行中的游戏进程内写入一个整数，不修改游戏文件、不读写存档；但不保证未来版本仍然安全可用。
- 因使用本工具造成的任何直接或间接后果，与作者无关。

## 构建

```powershell
dotnet publish -c ReleaseMin -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=none `
  -o dist
```

`--shot <file.png>` 会把主界面、设置、关于三个窗口渲染成 PNG（自检用，与桌面状态无关）。

## 致谢与许可

- 界面与整体思路来自 [genshin-fps-unlock](https://github.com/34736384/genshin-fps-unlock)（MIT，作者 34736384）
- 程序图标取自游戏本体，便于识别；图标属米哈游美术资源，不在 MIT 授权范围内，重新分发请替换 `Resources/icon.ico`
- 本项目以 [MIT](LICENSE) 许可发布
