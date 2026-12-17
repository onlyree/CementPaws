param([switch]$Staging)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $fx = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
    $wpf = 'WindowsBase','PresentationCore','PresentationFramework' | ForEach-Object { "/r:$fx\WPF\$_.dll" }
    $argsCsc = @('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001','/win32manifest:app.manifest','/resource:Settings.xaml,Settings.xaml','/r:System.Xaml.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Xml.dll') + $wpf
    $out = if ($Staging) { './CementPaws.next.exe' } else { '../水泥猫打字.exe' }
    if (!(Test-Path 'cat.ico')) {
        & "$fx\csc.exe" @argsCsc /out:MakeIcon.exe *.cs
        if ($LASTEXITCODE) { throw 'Compilation failed' }
        $p = Start-Process -FilePath .\MakeIcon.exe -ArgumentList '--icon' -WindowStyle Hidden -PassThru -Wait
        if ($p.ExitCode -ne 0) { throw 'Icon export failed' }
        Remove-Item -LiteralPath .\MakeIcon.exe
    }
    & "$fx\csc.exe" @argsCsc /win32icon:cat.ico "/out:$out" *.cs
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    Get-Item -LiteralPath $out | Select-Object FullName,Length
} finally { Pop-Location }


