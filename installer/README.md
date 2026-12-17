# Windows 发布和兼容性记录 · v1.1.0

面向 Intel / AMD x64 的 Windows 10 1607（14393）起和 Windows 11 桌面环境。这是安装器的最低条件，不代表每个版本都验证过。Windows Server、S 模式、精简系统、ARM64 仿真与 32 位 Windows 不在本次支持范围内。请使用仍能获得安全更新的系统。

## 构建和交付

在 Windows x64 上安装 .NET Framework 4.8 或更高版本，打开 64 位 PowerShell 7，在仓库根目录执行以下命令。

~~~powershell
./installer/build-release.ps1
~~~

首次构建从微软、NuGet 和 Inno Setup 的 GitHub Releases 获取固定版本，后续重用本地缓存。构建检查 SHA-256，并验证两个 EXE 的 Authenticode 签名和发布者。哈希或签名不符时停止，请从官方来源复核。Inno Setup 7.1.1 使用便携模式。构建临时文件放在 .build 目录，缓存位于 .build/cache，均不提交。发布使用 /optimize+ /debug- /platform:x64 和微软 net48 参考程序集。src/build.ps1 单独运行仍适用于本地快速开发。

| 发布目录中的文件 | 用途 |
| --- | --- |
| 发布包/v1.1.0/portable/ | 可直接启动的 EXE 和使用说明 |
| CementPaws-Windows-x64.zip | 免安装包，仅包含上述两项。需要已有 .NET Framework 4.8 或更高版本 |
| CementPaws-Windows-x64-Lite.exe | 推荐的轻量安装包，缺少运行库时才从微软下载，超过 3 MiB 时构建失败 |
| CementPaws-Windows-x64-Setup.exe | 自带微软官方 .NET Framework 4.8 离线运行库的 Inno Setup 安装器 |
| SHA256SUMS.txt | 当前构建的文件校验值。GitHub 发布页还包含两个 Mac 文件的校验值 |

v1.1.0 轻量版是后续补充的安装器，沿用该版 ZIP 中的 EXE，校验值见发布说明。后续版本的构建清单自动包含两个安装器。GitHub Actions 在推送版本标签时重新构建三种架构。编译和打包时间会影响散列值，核验下载时请使用**同一次发布**的清单。Windows 应用和安装器目前未签名，SmartScreen、企业白名单或本地策略可能阻止运行。内嵌微软运行库的签名不涵盖桌宠和安装器。

在**没有同名快捷方式和已有安装的测试账户**下，可运行完整安装回归。此测试会真实创建、验证并卸载临时安装和当前用户的三个快捷方式。测试需要预装 4.8 或更高版本，详细安装日志位于临时目录 CementPaws-Check-* 中。

~~~powershell
./installer/build-release.ps1 -TestInstall
# 可选的下载测试从微软获取约 116 MB 的运行库并验证 SHA-256，在执行运行库前停止。
./installer/build-release.ps1 -TestDownload
# 也可以只验证已经生成的目录。可选 -PreviousExe 指向旧版免安装 EXE 的副本。
./installer/test-install.ps1 -ReleaseDir ./发布包/v1.1.0 -Lite
./installer/test-install.ps1 -ReleaseDir ./发布包/v1.1.0
~~~

## 依赖及隐私核对

- 原版通过 Framework64 的 csc.exe 直接编译，未显式锁定 4.8 参考程序集。发布版显式声明 .NET Framework 4.8 和 x64，使用 [Microsoft.NETFramework.ReferenceAssemblies.net48 1.0.3](https://www.nuget.org/packages/Microsoft.NETFramework.ReferenceAssemblies.net48/1.0.3) 限定 API。无第三方 Windows 应用运行时 DLL。WPF、Windows Forms、System.Drawing、XML、User32 和 Core Audio 均来自 Framework 或 Windows。Mac 工程独立使用 .NET 8 与 Avalonia。
- 键鼠包按 64 位 RAWINPUTHEADER 的 24 字节偏移解析。安装器使用 [x64os](https://jrsoftware.org/ishelp/topic_archidentifiers.htm) 检查原生系统架构。不能仅将编译器切换到 AnyCPU 来兼容 x86。
- 设置 XAML 和原图标嵌入 EXE。猫咪、食物、键盘和动作由原有代码绘制，按键音在内存合成。预览图、GIF、源码和测试工具无需配送。没有开发机路径或需要单独分发的字体。微软雅黑、Segoe UI、Emoji 和符号依赖系统字体及字形回退，缺少中文字体或较新 Emoji 的机器需实际检查显示。
- 键鼠事件仅驱动即时动画及其配套音效。当前动作短暂保留键位、鼠标状态和特效，不读取输入法文本与剪贴板，不写入或上传按键和鼠标历史。屏幕共享仍能看到键名和爪子位置，建议使用隐私模式或暂停。自定义飘字、偏好和位置保存在 %LOCALAPPDATA%\CementPaws\prefs.xml。
- 未处理异常、设置读写和部分设备错误写入 %LOCALAPPDATA%\CementPaws\logs\error.log。约 256 KiB 轮转，保留一份 .1。仅记录 UTC、版本、固定类别、异常类型、错误码和程序方法名，不记录异常消息、参数或路径。无法写日志时跳过。致命 UI 异常提示重启并退出。
- 每个桌面会话只运行一个常规实例，重复打开会唤回已有桌宠，兼容旧版唤回事件。升级前先退出旧版，避免启动旧副本。按当前用户安装至 %LOCALAPPDATA%\Programs\CementPaws。安装版沿用 AppId 和目录，拒绝覆盖更高版本。卸载保留用户设置、日志和系统共享的 .NET Framework。

## 安装判断

遵循[微软版本检测规则](https://learn.microsoft.com/dotnet/framework/install/how-to-determine-which-versions-are-installed)，检查 HKLM 两个注册表视图中的 v4\Full\Release 是否至少为 528040。已有 4.8 或更高版本时跳过运行库，普通安装不请求管理员权限。轻量版仅在缺失且用户同意时通过 HTTPS 从微软下载（管理员静默部署除外），使用 [Inno Setup 下载页](https://jrsoftware.org/ishelp/topic_isxfunc_createdownloadpage.htm)显示进度并验证构建时固定的 SHA-256。取消或下载、校验失败时停止，可改用离线版。离线版缺失运行库时从包中提取[微软 4.8 离线运行库](https://dotnet.microsoft.com/download/dotnet-framework/net48)，两种安装器在执行前都再次核对哈希，仅对运行库请求管理员权限。非管理员静默部署缺少运行库时停止，避免无人值守时等待 UAC。

按照[微软部署返回码](https://learn.microsoft.com/dotnet/framework/deployment/deployment-guide-for-developers)处理取消、失败、安装冲突和重启。返回 0 后再次检查注册表。3010 或 1641 会阻止继续复制应用并标记需要重启，请保存工作，重启后重新运行安装包。不强制重启，不自动提权运行桌宠。系统最低版本参见[微软系统要求](https://learn.microsoft.com/dotnet/framework/get-started/system-requirements)。

## 验证清单

| 项目 | 结果和边界 |
| --- | --- |
| Windows 11 22H2 x64，22621.819，Release 533320 | 本机普通权限通过。已有 4.8.1，验证了跳过运行库的路径 |
| 安装、覆盖和卸载 | 本机静默安装在中文和空格路径。默认桌面及开始菜单、默认不自启、可选自启、取消快捷方式、原目录覆盖、放入旧 EXE 后更新和卸载清理均通过。已检查快捷方式目标，未重启登录 |
| UI 与原素材 | 本机改造前后 5 个设置页加 2 个游戏设置状态的 PNG 逐个 SHA-256 相同。原始 XAML、图标和绘图代码未改 |
| 真实双屏和 DPI | 本机 WPF 系统缩放 150%，2560×1600 和 3840×2160，真实隐藏窗口在两屏分别缩放至 40%、100%、180%，读书、探头贴边和返回通过。保留系统 DPI 感知，异倍率副屏可能由系统缩放 |
| 模拟几何 | 4 种工作区 × 6 个倍率（100%–300%）× 3 种猫咪大小共 72 组通过，含负坐标及小屏，未模拟实际驱动 |
| 应用回归 | 104 个键位布局，合成键鼠事件、暂停、隐私模式，Raw Input 注册与解除，菜单、设置、投喂、互动、192 帧动作连续性、独立命名空间双进程唤回、设置序列化不含输入、日志脱敏及轮转通过 |
| 运行库返回码 | 独立 Inno 测试程序模拟了成功、成功但复查失败、取消授权、权限拒绝、安装冲突、失败和两种重启码共 10 例。没有卸载或重装本机 .NET |
| GitHub 运行器 | 每次构建结果见 [Actions](https://github.com/onlyree/CementPaws/actions)。Windows 云端运行器不能代替消费版 Windows 实机 |

### 仍需在其他设备或虚拟机验证

- [ ] Windows 10 1607 / 1809 干净快照，在确实缺少 4.8 时断网安装。分别验证管理员凭据、取消 UAC、失败不落地、重启后重新安装、注册表复查。禁止在日常电脑上删除系统 .NET 或伪造注册表来模拟。
- [ ] Windows 10 22H2 原生 4.8 以及其他 Windows 11 版本，检查正常双击安装、默认安装目录、托盘、启动和重启登录后只出现一个实例。
- [ ] 实际 x86、ARM64 和旧系统应被安装器拒绝。检查非中文系统的汉字、Emoji 和受限账户策略。
- [ ] 100% / 125% / 200% 实际异倍率屏幕间拖动、插拔、切主屏、任务栏移动、睡眠恢复、低分辨率设置滚动。检查所有模式和独占全屏。
- [ ] 在真实键鼠、不同输入法、音频设备切换和受管终端上人工验证响应。用测试内容核查日志和网络，避免输入真实敏感数据。
- [ ] 已安装并运行时尝试升级和卸载，检查提示。验证拒绝降级、磁盘空间不足、损坏包、配置只读和异常断电恢复。

## 现代 .NET 迁移评估

可以在单独分支验证 [ .NET 10 LTS](https://dotnet.microsoft.com/platform/support/policy/dotnet-core) 的 net10.0-windows WPF 工程，保留 WinForms 托盘、现有嵌入 XAML 和原生接口。使用 [win-x64 自包含发布](https://learn.microsoft.com/dotnet/core/deploying/deploy-with-cli) 可免装系统 Framework，代价是免安装包增大，每个架构分别发布，运行时安全更新需随应用重新打包。WPF 与反射依赖需要[关闭裁剪](https://learn.microsoft.com/dotnet/core/deploying/trimming/incompatibilities)。应重测 XAML 资源加载、DPI 和字体、Raw Input 布局、托盘、音频及旧设置兼容性，再考虑单文件打包。此次仅评估，Windows 项目保留 .NET Framework 4.8。
