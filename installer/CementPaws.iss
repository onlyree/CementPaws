; Build using installer/build-release.ps1, which verifies all inputs.
#ifndef Payload
  #error Supply the verified payload with installer/build-release.ps1
#endif
#define Pet "水泥猫打字"
#define Runtime "NDP48-x86-x64-AllOS-ENU.exe"

[Setup]
AppId=CementPaws.Desktop
AppName={#Pet}
AppVersion={#Version}
VersionInfoVersion={#Version}.0
AppPublisher=onlyree
AppPublisherURL=https://github.com/onlyree/CementPaws
AppSupportURL=https://github.com/onlyree/CementPaws/issues
DefaultDirName={localappdata}\Programs\CementPaws
PrivilegesRequired=lowest
MinVersion=10.0.14393
; A 32-bit bootstrapper can explain the x64 restriction on x86 Windows.
SetupArchitecture=x86
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
AppMutex=Local\CementPawsDesktop-v1
SetupMutex=Local\CementPawsSetup-v1
DisableProgramGroupPage=yes
DisableDirPage=yes
DisableReadyPage=yes
UsePreviousAppDir=yes
UsePreviousTasks=yes
UninstallDisplayIcon={app}\{#Pet}.exe
SetupIconFile=..\src\cat.ico
WizardStyle=modern
#ifdef Lite
OutputBaseFilename=CementPaws-Windows-x64-Lite
#else
OutputBaseFilename=CementPaws-Windows-x64-Setup
#endif
Compression=lzma2
SolidCompression=no
CloseApplications=yes
RestartApplications=no
SetupLogging=no

[Languages]
Name: "zh"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Messages]
OnlyOnTheseArchitectures=水泥猫需要 Intel 或 AMD 的 x64 版 Windows 10 或 Windows 11。当前系统架构不符合要求（%1）。
WinVersionTooLowError=水泥猫需要 Windows 10 1607（内部版本 14393）或更高版本。%n请先更新 Windows。%n%1 %2

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"
Name: "startup"; Description: "登录 Windows 后自动启动"; Flags: unchecked

[Files]
#if !defined(CheckRuntime) && !defined(Lite)
Source: "{#Cache}\{#Runtime}"; Flags: dontcopy nocompression
#endif
Source: "{#Payload}\{#Pet}.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Payload}\使用说明.md"; DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
Type: files; Name: "{userdesktop}\{#Pet}.lnk"; Tasks: not desktopicon
Type: files; Name: "{userstartup}\{#Pet}.lnk"; Tasks: not startup

[Icons]
Name: "{userprograms}\{#Pet}"; Filename: "{app}\{#Pet}.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\{#Pet}"; Filename: "{app}\{#Pet}.exe"; WorkingDir: "{app}"; Tasks: desktopicon
Name: "{userstartup}\{#Pet}"; Filename: "{app}\{#Pet}.exe"; WorkingDir: "{app}"; Tasks: startup

[Run]
Filename: "{app}\{#Pet}.exe"; Description: "启动水泥猫打字"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
const
  NetKey = 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full';
  RequiredRelease = 528040;

function FrameworkReady: Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM32, NetKey, 'Release', Release) and (Release >= RequiredRelease);
  if not Result then
    Result := RegQueryDWordValue(HKLM64, NetKey, 'Release', Release) and (Release >= RequiredRelease);
end;

function RuntimeResult(Started: Boolean; Code: Integer; Ready: Boolean; var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not Started then begin
    if Code = 1223 then
      Result := '已取消管理员授权。安装微软 .NET Framework 4.8 需要管理员协助。请授权后重试。'
    else
      Result := Format('无法启动微软安装程序（错误 %d）。请联系管理员，检查系统策略和权限。', [Code]);
    exit;
  end;
  case Code of
    0: if not Ready then
         Result := '未检测到 .NET Framework 4.8。请先重启，再运行此安装包。若仍失败，请从微软官网修复运行环境。';
    1641, 3010: begin
      NeedsRestart := True;
      Result := '微软运行环境需要重启。请保存工作，重启后重新打开此安装包，继续安装水泥猫。';
    end;
    1602, 1223: Result := '已取消安装微软运行环境。水泥猫需要 .NET Framework 4.8 或更高版本。';
    1618: Result := '另一个安装程序正在运行，请等它完成后重试。';
    5100: Result := '系统不满足 .NET Framework 4.8 的安装条件。请安装 Windows 更新并重启后再试。';
  else
    Result := Format('微软 .NET Framework 4.8 安装失败（错误 %d）。请检查系统更新和磁盘空间，或联系管理员。', [Code]);
  end;
end;

#ifdef Lite
var
  RuntimePage: TDownloadWizardPage;

procedure InitializeWizard;
begin
  RuntimePage := CreateDownloadPage('正在下载微软 .NET Framework 4.8',
    '约 116 MB。下载完成并通过校验后，系统会请求管理员授权。', nil);
  RuntimePage.ShowBaseNameInsteadOfUrl := True;
end;

function DownloadRuntime: String;
begin
  Result := '';
  RuntimePage.Clear;
  RuntimePage.Add('{#RuntimeURL}', '{#Runtime}', '{#RuntimeHash}');
  RuntimePage.Show;
  try
    try
      RuntimePage.Download;
    except
      if RuntimePage.AbortedByUser then
        Result := '已取消下载，未安装水泥猫。可重新尝试或改用离线安装包。'
      else
        Result := '微软运行库下载或校验失败。请检查网络后重试，也可在 GitHub 发布页下载离线版 CementPaws-Windows-x64-Setup.exe。';
    end;
  finally
    RuntimePage.Hide;
  end;
end;
#endif

#ifdef CheckDownload
// A separate test executable downloads and verifies the real file. It never runs it.
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := DownloadRuntime;
  if Result = '' then begin
    SaveStringToFile(ExpandConstant('{src}\download.ok'), 'OK', False);
    Result := 'Download verified. Stopping before installation.';
  end;
end;
#else
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  FileName: String;
  Code: Integer;
  Started: Boolean;
  Previous, Current: Int64;
begin
  Result := '';
  if GetPackedVersion(ExpandConstant('{app}\{#Pet}.exe'), Previous) and
     StrToVersion('{#Version}.0', Current) and (Previous > Current) then begin
    Result := '本机已经安装更新版本。为保护现有设置，请使用相同或更高版本的安装包。';
    exit;
  end;
  if FrameworkReady then exit;
  if not WizardSilent then
#ifdef Lite
    if MsgBox('这台电脑缺少 .NET Framework 4.8。是否从微软下载约 116 MB 的运行库并请求管理员授权安装？',
#else
    if MsgBox('需要先安装微软 .NET Framework 4.8，系统将请求管理员授权。继续吗？',
#endif
              mbConfirmation, MB_YESNO) <> IDYES then begin
      Result := '水泥猫需要 .NET Framework 4.8。可请管理员先安装该运行环境，再重试。';
      exit;
    end;
  if WizardSilent and not IsAdmin then begin
    Result := '静默安装缺少管理员权限。请先部署 .NET Framework 4.8，或交互式运行安装程序。';
    exit;
  end;
  try
#ifdef Lite
    Result := DownloadRuntime;
    if Result <> '' then exit;
#else
    ExtractTemporaryFile('{#Runtime}');
#endif
    FileName := ExpandConstant('{tmp}\{#Runtime}');
    if CompareText(GetSHA256OfFile(FileName), '{#RuntimeHash}') <> 0 then begin
      Result := '微软运行环境校验失败，已停止安装。请重新获取完整的安装包。';
      exit;
    end;
    Code := -1;
    Started := ShellExec('runas', FileName, '/q /norestart', ExpandConstant('{tmp}'),
                         SW_SHOWNORMAL, ewWaitUntilTerminated, Code);
    Result := RuntimeResult(Started, Code, FrameworkReady, NeedsRestart);
    Log(Format('Framework installer result: %d', [Code]));
  except
    Result := '无法解压或启动微软运行环境。请检查临时目录权限和剩余空间，或重新下载安装包。';
  end;
end;

#endif

#ifdef CheckRuntime
// Compiled only into the isolated test runner. Never install or modify .NET here.
function CheckResult(Started: Boolean; Code: Integer; Ready, ExpectOK, ExpectRestart: Boolean): Boolean;
var
  Restart: Boolean;
  MessageText: String;
begin
  Restart := False;
  MessageText := RuntimeResult(Started, Code, Ready, Restart);
  Result := ((MessageText = '') = ExpectOK) and (Restart = ExpectRestart);
end;

function InitializeSetup: Boolean;
begin
  Result := False;
  if CheckResult(True, 0, True, True, False) and
     CheckResult(True, 0, False, False, False) and
     CheckResult(True, 3010, True, False, True) and
     CheckResult(True, 1641, False, False, True) and
     CheckResult(False, 1223, False, False, False) and
     CheckResult(False, 5, False, False, False) and
     CheckResult(True, 1602, False, False, False) and
     CheckResult(True, 1603, False, False, False) and
     CheckResult(True, 1618, False, False, False) and
     CheckResult(True, 5100, False, False, False) then
    SaveStringToFile(ExpandConstant('{src}\runtime.ok'), 'OK', False);
end;
#endif
