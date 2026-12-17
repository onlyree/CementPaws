# Exercise the real installer only on a profile without an existing installation.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ReleaseDir,
    [string]$PreviousExe,
    [switch]$Lite
)
$ErrorActionPreference = 'Stop'
$release = (Resolve-Path -LiteralPath $ReleaseDir).Path
$variant = if ($Lite) { 'Lite' } else { 'Setup' }
$setup = Join-Path $release "CementPaws-Windows-x64-$variant.exe"
Write-Host "Testing $variant installer"
$exe = '水泥猫打字.exe'
$key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\CementPaws.Desktop_is1'
$links = @('Programs','DesktopDirectory','Startup') | ForEach-Object {
    Join-Path ([Environment]::GetFolderPath($_)) '水泥猫打字.lnk'
}
if ((Test-Path $key) -or (Test-Path "$env:LOCALAPPDATA\Programs\CementPaws")) { throw 'Existing installation, use a clean profile' }
foreach ($link in $links) { if (Test-Path -LiteralPath $link) { throw "Existing shortcut: $link" } }
if ((Get-ItemPropertyValue 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' Release) -lt 528040) {
    throw 'Use a separate VM for the missing runtime test'
}
$id = [Guid]::NewGuid().ToString('N')
$work = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP "CementPaws-Check-$id")).FullName
$target = Join-Path $work '中文 路径'
$installed = Join-Path $target $exe
$uninstall = Join-Path $target 'unins000.exe'
$expected = (Get-FileHash -LiteralPath (Join-Path $release "portable\$exe")).Hash
$shell = New-Object -ComObject Shell.Application
# NTFS may expand RUNNER~1 in a shortcut. Compare the Unicode, long names
# of the actual existing targets instead of the spelling of the TEMP variable.
if (!('CementPaws.Tests.Paths' -as [type])) {
    Add-Type -Namespace CementPaws.Tests -Name Paths -MemberDefinition @'
[System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
public static extern uint GetLongPathName(string path, System.Text.StringBuilder output, uint capacity);
'@
}
function Get-LongFileName([string]$Path) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Missing shortcut target: $Path" }
    $buffer = [Text.StringBuilder]::new(32768)
    $n = [CementPaws.Tests.Paths]::GetLongPathName($Path,$buffer,$buffer.Capacity)
    if (!$n -or $n -ge $buffer.Capacity) { throw "Cannot resolve shortcut target: $Path" }
    return $buffer.ToString()
}
function Invoke-Package([string]$File,[string]$ArgLine,[string]$Step) {
    $log = Join-Path $work "$Step.log"
    $proc = Start-Process -FilePath $File -ArgumentList "/SP- /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /LOG=""$log"" $ArgLine" -WindowStyle Hidden -PassThru -Wait
    if ($Lite -and (Select-String -LiteralPath $log -Pattern 'NDP48-x86-x64-AllOS-ENU.exe|download.microsoft.com|Framework installer result' -Quiet)) {
        throw 'Unexpected runtime access on a computer with .NET Framework already installed'
    }
    if ($proc.ExitCode -ne 0) {
        Get-Content -LiteralPath $log -Tail 12 -ErrorAction SilentlyContinue
        throw "$Step failed, exit $($proc.ExitCode)"
    }
}
function Confirm-Install([bool]$Desktop,[bool]$Startup) {
    if ((Get-FileHash -LiteralPath $installed).Hash -ne $expected) { throw 'Wrong installed file' }
    if (!(Test-Path -LiteralPath "$target\使用说明.md")) { throw 'Missing instructions' }
    if ((Get-ItemPropertyValue $key DisplayVersion) -ne (Get-Item $setup).VersionInfo.ProductVersion.Trim()) { throw 'Wrong uninstall registration' }
    $wanted = @($true,$Desktop,$Startup)
    for ($i=0; $i -lt 3; $i++) {
        if ((Test-Path -LiteralPath $links[$i]) -ne $wanted[$i]) { throw "Wrong shortcut state: $i" }
        if ($wanted[$i]) {
            $folder = $shell.NameSpace([IO.Path]::GetDirectoryName($links[$i]))
            $item = $folder.ParseName([IO.Path]::GetFileName($links[$i]))
            $actual = $item.GetLink.Path
            if ((Get-LongFileName $actual) -ne (Get-LongFileName $installed)) {
                throw "Wrong shortcut $i target [$actual], expected [$installed]"
            }
        }
    }
}
try {
    Invoke-Package $setup "/DIR=""$target""" 'initial'
    Confirm-Install $true $false
    Write-Host 'Initial install, default desktop and Start menu, startup off: OK'
    $p = Start-Process -FilePath $installed -WorkingDirectory $work -ArgumentList '--test' -WindowStyle Hidden -PassThru -Wait
    if ($p.ExitCode -ne 0) { throw 'Installed application test failed' }
    Write-Host 'Installed application in a path with spaces and Chinese characters: OK'
    if ($PreviousExe) {
        Copy-Item -LiteralPath $PreviousExe -Destination $installed -Force
        if ((Get-FileHash -LiteralPath $installed).Hash -eq $expected) { throw 'Expected a different previous executable' }
    }
    Invoke-Package $setup '/TASKS="desktopicon,startup"' 'upgrade'
    Confirm-Install $true $true
    Write-Host 'In-place installation, previous directory, optional startup shortcut: OK'
    Invoke-Package $setup '/TASKS=""' 'opt-out'
    Confirm-Install $false $false
    Write-Host 'Optional shortcuts removed, Start menu retained: OK'
    Invoke-Package $setup '/TASKS="desktopicon,startup"' 'restore'
    Confirm-Install $true $true
} finally {
    # Never run an uninstaller from the registry or a previously existing folder.
    if (Test-Path -LiteralPath $uninstall) { Invoke-Package $uninstall '' 'remove' }
}
foreach ($path in @($key,$installed,$uninstall,"$target\使用说明.md") + $links) {
    if (Test-Path -LiteralPath $path) { throw "Uninstall left registered files: $path" }
}
Write-Host 'Uninstall, shortcuts and registry cleanup: OK'
