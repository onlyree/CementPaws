# 水泥猫打字 · CementPaws

一只戴圆眼镜的灰猫。你打字，它伸爪敲键盘。你歇一会儿，它会抖耳朵、打哈欠，也能趴在屏幕下沿偷偷探头。

[下载最新版本](https://github.com/onlyree/CementPaws/releases/latest)　·　[Windows 详细说明](使用说明.md)　·　[构建记录](https://github.com/onlyree/CementPaws/actions)

<img src="./水泥猫小动作.gif" width="360" alt="水泥猫的眼镜歪了一下，摸头后眯眼冒爱心，随后在屏幕下沿探头和翻书">

## 选一个版本

| 电脑 | 下载 | 打开方式 |
| --- | --- | --- |
| Windows 10 1607 起 / 11 x64 | [轻量安装包（推荐，约 2 MB）](https://github.com/onlyree/CementPaws/releases/latest/download/CementPaws-Windows-x64-Lite.exe) | 已有 .NET Framework 4.8 或更高版本时可离线安装。缺少时会询问是否从微软下载运行库 |
| 缺少运行库且无法联网 | [离线安装包](https://github.com/onlyree/CementPaws/releases/latest/download/CementPaws-Windows-x64-Setup.exe) | 内含微软官方运行库，约 118 MB |
| 同平台免安装版 | [Windows ZIP](https://github.com/onlyree/CementPaws/releases/latest/download/CementPaws-Windows-x64.zip) | 解压后双击“水泥猫打字.exe”，需要 .NET Framework 4.8 或更高版本 |
| macOS 13 及以上，M 系列 | [Apple 芯片 ZIP](https://github.com/onlyree/CementPaws/releases/latest/download/CementPaws-macOS-Apple-Silicon.zip) | 解压后把 CementPaws.app 拖入“应用程序”并打开 |
| macOS 13 及以上，Intel | [Intel ZIP](https://github.com/onlyree/CementPaws/releases/latest/download/CementPaws-macOS-Intel.zip) | 同上 |

两种安装包安装同一个桌宠，均可选桌面图标和登录自启。仅补装运行库时需要管理员授权。

Windows 面向 Intel / AMD x64，暂不提供 x86 和 Windows ARM64 安装包。Windows 程序与安装器未做发布者签名，下载后请核对校验值。升级前请从托盘退出旧版。详见[安装测试记录与兼容性清单](installer/README.md)。

Mac 版自带 .NET 运行环境。点屏幕左上角的苹果菜单，打开“关于本机”即可查看芯片或处理器。发布页提供各文件的 SHA-256 校验值。

## 第一次在 Mac 上使用

1. 这个版本采用临时签名，尚无 Apple Developer ID 签名或 Apple 公证。若 macOS 提示无法验证开发者，请先确认来源和校验值，参阅 [Apple 的安全打开说明](https://support.apple.com/zh-cn/102445)。
2. 点击菜单栏猫头或右键点击猫咪，打开“水泥猫设置”。需要跨应用打字同步时，在“隐私与安全性 → 输入监控”中允许水泥猫，并按系统提示重新打开。详见 [Apple 输入监控设置](https://support.apple.com/zh-hans/guide/mac-help/mchl4cedafb6/mac)。
3. 不授权键盘时仍可以摸头、戳脸、投喂、读书和探头。打碟功能需 macOS 14.2 或更新版本，首次启用需单独允许系统音频访问。

## 和它玩

| 操作 | 会发生什么 |
| --- | --- |
| 敲键盘、点鼠标 | 猫爪跟着动。快速连打会触发爱心、烟花或彩带 |
| 点眼镜、戳脸、来回摸头 | 镜框会歪，猫会脸红、眯眼，头顶冒出爱心 |
| 双击猫咪 | 摆出餐盘。滚轮或点箭头翻页，可选草莓、火鸡面、鲫鱼饼、彩虹雪葩和四种饮料 |
| 切换模式 | 跟音乐打碟、戴耳机打游戏、在任务栏或 Dock 上方读书和探头 |
| 打开设置 | 调整毛色、键盘配色、大小、饮食、飘字和特效。每天按本地时间在 07:17 和 19:17 触发彩蛋 |

拖动猫咪调整位置。启用鼠标穿透后，从 Windows 通知区域或 Mac 菜单栏的猫头打开设置。点“回到主屏右下角”可找回猫咪。

## 隐私和平台差异

- 桌宠本地运行。键盘动画使用物理按键位置，不读取输入法文本或剪贴板，不写入按键历史。分享屏幕前建议打开隐私模式或暂停同步，避免键名和爪子落点暴露输入。
- Windows 使用 Raw Input。Mac 版读取瞬时按键状态，特别短的按键可能漏掉，键盘图案沿用原版布局。触控板滚动和按键声的表现可能不同。
- 打碟只用音量强弱驱动动画。Windows 查询播放设备的峰值，Mac 通过 [Core Audio](https://developer.apple.com/documentation/CoreAudio/capturing-system-audio-with-core-audio-taps) 在内存中计算峰值，不保存音频。
- 设置和位置保存在本机。两种平台分别设置，默认不跨设备同步。

## 从源码构建

- Windows 在安装了 .NET Framework 4.8 的 64 位系统中，用 PowerShell 运行 `./src/build.ps1`。发布版使用 PowerShell 7 运行 `./installer/build-release.ps1`，详见[发布和测试](installer/README.md)。
- Mac 在安装 .NET 8 SDK、Xcode 命令行工具和 macOS 15 或更新 SDK 的机器上运行 `bash mac/build.sh`。脚本按当前架构创建 `.app`、做临时签名、渲染测试图，输出到 `mac/dist`。
- 两端共用 `src` 中的世界状态、猫咪绘图、投喂和特效。Windows 使用 WPF，Mac 使用 Avalonia 和原生系统接口。发布流程在三个独立运行器上构建并验证。自动测试不代替真实用户的输入授权、声音和多屏测试。
