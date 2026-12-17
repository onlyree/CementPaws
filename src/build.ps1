param(
    [switch]$Staging,
    [string]$OutputPath,
    [string]$ReferenceDir,
    [switch]$TestTools
)
$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
if (!$OutputPath) {
    $OutputPath = if ($Staging) { "$PSScriptRoot\CementPaws.next.exe" } else { "$PSScriptRoot\..\水泥猫打字.exe" }
}
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
if ($ReferenceDir) { $ReferenceDir = (Resolve-Path -LiteralPath $ReferenceDir).Path }
if (!(Test-Path "$fx\csc.exe")) { throw 'Missing Windows .NET Framework x64 compiler' }
if ((Get-ItemPropertyValue 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' Release) -lt 528040) {
    throw 'Requires .NET Framework 4.8 or newer'
}
Push-Location $PSScriptRoot
try {
    $flags = @('/nologo','/platform:x64','/optimize+','/debug-','/codepage:65001',
        '/win32manifest:app.manifest','/win32icon:cat.ico','/resource:Settings.xaml,Settings.xaml')
    $wpf = 'WindowsBase','PresentationCore','PresentationFramework'
    if ($ReferenceDir) {
        # Release builds use Microsoft's exact v4.8 API surface even on 4.8.1 hosts.
        $refs = @('mscorlib','System','System.Core','System.Xaml','System.Windows.Forms','System.Drawing','System.Xml') + $wpf
        $flags += '/noconfig','/nostdlib+'
        $flags += $refs | ForEach-Object { "/r:$ReferenceDir\$_.dll" }
    } else {
        $flags += '/r:System.Xaml.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Xml.dll'
        $flags += $wpf | ForEach-Object { "/r:$fx\WPF\$_.dll" }
    }
    $dir = [IO.Path]::GetDirectoryName($out)
    [IO.Directory]::CreateDirectory($dir) | Out-Null
    & "$fx\csc.exe" @flags /target:winexe "/out:$out" *.cs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    if ($TestTools) {
        foreach ($name in 'MenuCheck','PoseCheck','ReleaseCheck') {
            & "$fx\csc.exe" @flags /target:exe "/main:Cement.$name" "/out:$dir\$name.exe" *.cs "tests\$name.cs"
            if ($LASTEXITCODE) { throw "Compilation failed for $name" }
        }
    }
    Get-Item -LiteralPath $out | Select-Object FullName,Length
} finally { Pop-Location }
