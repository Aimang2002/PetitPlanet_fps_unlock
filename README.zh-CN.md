# PetitPlanet FPS Unlocker

<https://github.com/AizawaHikaru233/PetitPlanet_fps_unlock> · [English](README.md) · [网页版介绍](docs/index.html)

![Overview](docs/preview.png)

解锁《星布谷地》PC 版的 60 帧上限。

界面沿用 [genshin-fps-unlock](https://github.com/34736384/genshin-fps-unlock)（MIT），解锁后端针对本作重写。
不注入代码、不修改游戏文件：只向运行中的游戏进程写入一个整数，并持续保持。

## 功能

- **解除帧率上限**：改写 `Application.targetFrameRate`，游戏在登录等时机会写回 60，工具每 250 ms 重新写回
- **特征码定位**：运行时在 `UnityPlayer.dll` 里扫限帧代码，用 `disp32` 反推变量地址，不写死偏移
- **后台降帧**：游戏不在前台时降到 10 fps，回到游戏恢复；另有进程优先级、托盘图标、自动关闭、最小化启动
- **启动参数**：分辨率、无边框 / 独占全屏、指定显示器（Unity 自带开关）
- **自动挂载**：先开游戏再开工具也行，检测到进程就开始接管
- **更新检测**：查询 GitHub Releases 最新版本，7 天内只提醒一次；断网或未发版时静默，不打扰启动

## 环境要求

| 项 | 要求 |
|---|---|
| 系统 | Windows 10 / 11 x64 |
| 运行时 | [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)（exe **不内置**） |
| 权限 | 管理员（程序会自行提权，写入游戏进程需要） |
| 游戏 | 1.0.0（2026-12）实测 |
| 服务器 | **仅国服客户端验证**；国际服未测试，可能无效 |

## 使用

1. 运行 `PetitPlanetFPSUnlocker.exe`
2. `Options → Setup`：从米哈游启动器注册表
   （`HKCU\Software\miHoYo\HYP\standalone\1_0\hyg_cn\*\hyg_cn\GameInstallPath`）自动识别安装目录，
   也可以手动选到 `PetitPlanet.exe`
3. 填帧率、点 **Start Game**；或者自己先开游戏，工具会自动挂上
4. `Options → Settings` 里调后台降帧 / 优先级 / 启动参数

配置保存在 exe 同目录的 `fps_config.json`。

## 工作原理

游戏通过 Unity 的目标帧率自我限帧。工具在 `UnityPlayer.dll` 里扫描读取这个变量的限帧代码：

```
8B 05 ?? ?? ?? ??        mov  eax, dword ptr [rip+disp]   ; targetFrameRate
0F 5B C9                 cvtdq2ps xmm1, xmm1             ; 帧时间累计
F3 0F 59 0D ?? ?? ?? ??  mulss xmm1, dword ptr [rip+disp]
F3 0F 58 C8              addss xmm1, xmm0
F3 0F 11 4B 1C           movss dword ptr [rbx+0x1C], xmm1
85 C0                    test eax, eax
7E ??                    jle  skip                        ; <= 0 表示不限帧
```

命中后用 `disp32` 算出变量地址，先校验其当前值在 -1..100000（像不像目标帧率），再写入设定值。
**特征码不匹配时直接拒绝运行**，不会盲写地址——写错地址会让游戏崩溃。

天花板是当前显示器刷新率：垂直同步仍然开着。

## 已知限制

- **没有 HDR / 手机 UI 开关**：原版解锁器的这两个功能对本作无效（或需要注入调用游戏函数），已移除
- **不能关垂直同步**（暂未实现），所以上限受刷新率限制
- 特征码与游戏构建相关：大版本更新后可能需要重新核对，工具会拒绝运行而不是乱写
- 非官方工具：只写内存、不改文件与存档，但无法保证未来版本仍然安全可用

## 免责声明

- 本工具为**非官方第三方工具**，与米哈游（miHoYo / HoYoverse）及《星布谷地》官方**没有任何关联**，
  未获其授权或认可。
- 使用本工具或任何第三方插件**可能导致账号被封禁或处罚**，风险由使用者自行承担；
  请自行阅读并遵守游戏用户协议。
- 目前**仅在国服（CN）客户端验证生效**；国际服未验证，可能无效或触发不同检测。
- 工具只在运行中的游戏进程内写入一个整数，不修改游戏文件、不读写存档；但不保证未来版本仍然安全可用。
- 因使用本工具造成的任何直接或间接后果，与作者无关。

## 构建

```powershell
dotnet publish -c ReleaseMin -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=none `
  -o dist
```

`--shot <file.png>` 会把主界面、设置、关于三个窗口渲染成 PNG（自检用，与桌面状态无关）。

## 致谢

- 上游：[genshin-fps-unlock](https://github.com/34736384/genshin-fps-unlock)（MIT，作者 34736384）——
  WinForms 界面、配置处理与整体思路来自该项目
- 程序图标取自游戏本体，便于识别；图标属米哈游美术资源，不在 MIT 授权范围内。
  如需重新分发，请替换 `Resources/icon.ico`

## 许可证

MIT，见 [LICENSE](LICENSE)。
