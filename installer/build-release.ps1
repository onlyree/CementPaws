# Requires x64 PowerShell 7. Build in isolation and copy only verified packages.
[CmdletBinding()]
param([string]$OutputRoot,[switch]$TestInstall,[string]$PreviousExe,[switch]$TestDownload)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
if (!$IsWindows -or ![Environment]::Is64BitProcess) { throw 'Use 64-bit PowerShell 7 on Windows x64' }
$root = Split-Path $PSScriptRoot -Parent
if (!$OutputRoot) { $OutputRoot = Join-Path $root '发布包' }
$manifest = [xml](Get-Content -LiteralPath "$root\src\app.manifest" -Raw)
$version = ([version]$manifest.assembly.assemblyIdentity.version).ToString(3)
if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne "v$version") { throw 'Tag and manifest version mismatch' }
$cache = [IO.Directory]::CreateDirectory("$root\.build\cache").FullName
$work = [IO.Directory]::CreateDirectory("$root\.build\run-$([Guid]::NewGuid().ToString('N'))").FullName
$stage = [IO.Directory]::CreateDirectory("$work\dist").FullName
$portable = [IO.Directory]::CreateDirectory("$stage\portable").FullName
$runtimeHash = '0A3A390C47E639D0F7FC65B21195FEE6B7F65B066F80F70C60FAB191D14B7E40'
$exe = '水泥猫打字.exe'
$zipName = 'CementPaws-Windows-x64.zip'
$setupName = 'CementPaws-Windows-x64-Setup.exe'
$liteName = 'CementPaws-Windows-x64-Lite.exe'

function Get-PinnedFile([string]$Name,[string]$Url,[string]$Hash,[string]$Publisher) {
    $path = Join-Path $cache $Name
    if (!(Test-Path -LiteralPath $path)) {
        Write-Host "Downloading $Name"
        $temp = Join-Path $work $Name
        Invoke-WebRequest -Uri $Url -OutFile $temp -MaximumRetryCount 3 -RetryIntervalSec 4 -TimeoutSec 240
        if ((Get-FileHash $temp).Hash -ne $Hash) { throw "Unexpected download hash: $Name" }
        Copy-Item -LiteralPath $temp -Destination $path
    }
    if ((Get-FileHash $path).Hash -ne $Hash) { throw "Unexpected cached hash: $Name" }
    if ($Publisher) {
        $sig = Get-AuthenticodeSignature -LiteralPath $path
        if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.GetNameInfo('SimpleName',$false) -ne $Publisher) {
            throw "Invalid signature: $Name ($($sig.Status))"
        }
    }
    return $path
}
$runtimeURL = 'https://download.microsoft.com/download/f/3/a/f3a6af84-da23-40a5-8d1c-49cc10c8e76f/NDP48-x86-x64-AllOS-ENU.exe'
$null = Get-PinnedFile 'NDP48-x86-x64-AllOS-ENU.exe' $runtimeURL $runtimeHash 'Microsoft Corporation'
$inno = Get-PinnedFile 'innosetup-7.1.1-x64.exe' 'https://github.com/jrsoftware/issrc/releases/download/is-7_1_1/innosetup-7.1.1-x64.exe' '8A5A6711C3766A6E5FB74F280BA0E3551E719CE94538D901FDBD1F8F9920B3F0' 'Pyrsys B.V.'
$refs = Get-PinnedFile 'net48.nupkg' 'https://api.nuget.org/v3-flatcontainer/microsoft.netframework.referenceassemblies.net48/1.0.3/microsoft.netframework.referenceassemblies.net48.1.0.3.nupkg' '8A7E348538E7EB91351696911689F49E3D4F63F8BAB517432BBE159B8B1104A2'
[IO.Compression.ZipFile]::ExtractToDirectory($refs,"$work\refs")
$p = Start-Process -FilePath $inno -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /SP- /NORESTART /PORTABLE=1 /CURRENTUSER /NOICONS /DIR=""$work\Inno""" -WindowStyle Hidden -Wait -PassThru
if ($p.ExitCode) { throw 'Inno Setup portable extraction failed' }
$iscc = "$work\Inno\iscc.exe"
& "$root\src\build.ps1" -OutputPath "$work\$exe" -ReferenceDir "$work\refs\build\.NETFramework\v4.8" -TestTools
if ((Get-Item "$work\$exe").VersionInfo.FileVersion.Trim() -ne "$version.0") { throw 'Assembly and manifest version mismatch' }

Push-Location $work
try {
    $p = Start-Process -FilePath "$work\$exe" -ArgumentList '--test' -WorkingDirectory $work -WindowStyle Hidden -PassThru -Wait
    if ($p.ExitCode) {
        Get-Content "$env:LOCALAPPDATA\CementPaws\logs\error.log" -Tail 1 -ErrorAction SilentlyContinue
        throw 'Desktop smoke test failed'
    }
    Get-Content preview\test.txt
    foreach ($tool in 'ReleaseCheck','MenuCheck','PoseCheck') {
        & "$work\$tool.exe"
        if ($LASTEXITCODE) { throw "$tool failed" }
    }
} finally { Pop-Location }

Copy-Item -LiteralPath "$work\$exe","$root\使用说明.md" -Destination $portable
[IO.Compression.ZipFile]::CreateFromDirectory($portable,"$stage\$zipName",[IO.Compression.CompressionLevel]::Optimal,$false,[Text.Encoding]::UTF8)
[IO.Compression.ZipFile]::ExtractToDirectory("$stage\$zipName","$work\解压 检查")
foreach ($file in $exe,'使用说明.md') {
    if ((Get-FileHash "$work\解压 检查\$file").Hash -ne (Get-FileHash "$portable\$file").Hash) { throw 'ZIP mismatch' }
}
$defines = @("-DPayload=$portable","-DCache=$cache","-DVersion=$version","-DRuntimeHash=$runtimeHash","-DRuntimeURL=$runtimeURL")
& $iscc -Q @defines "-O$stage" "$PSScriptRoot\CementPaws.iss"
if ($LASTEXITCODE -or !(Test-Path "$stage\$setupName")) { throw 'Installer build failed' }
& $iscc -Q @defines '-DLite' "-O$stage" "$PSScriptRoot\CementPaws.iss"
if ($LASTEXITCODE -or (Get-Item "$stage\$liteName").Length -gt 3MB) { throw 'Lite installer failed or exceeds 3 MiB' }
if ($TestDownload) {
    & $iscc -Q @defines '-DLite' '-DCheckDownload' "-O$work" '-FCheckDownload' "$PSScriptRoot\CementPaws.iss"
    if ($LASTEXITCODE) { throw 'Download check failed to compile' }
    $p = Start-Process -FilePath "$work\CheckDownload.exe" -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -WindowStyle Hidden -Wait -PassThru
    if (!(Test-Path "$work\download.ok")) { throw 'Could not download and verify Microsoft runtime' }
    Write-Host 'Microsoft runtime downloaded and verified without running it'
}
& $iscc -Q @defines '-DCheckRuntime' "-O$work" '-FRuntimeCheck' "$PSScriptRoot\CementPaws.iss"
if ($LASTEXITCODE) { throw 'Runtime checks failed to compile' }
$p = Start-Process -FilePath "$work\RuntimeCheck.exe" -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -WorkingDirectory $work -WindowStyle Hidden -Wait -PassThru
if (!(Test-Path "$work\runtime.ok")) { throw 'Runtime result simulation failed' }
Write-Host 'Simulated runtime results: OK'
if ($TestInstall) {
    & "$PSScriptRoot\test-install.ps1" -ReleaseDir $stage -PreviousExe $PreviousExe -Lite
    & "$PSScriptRoot\test-install.ps1" -ReleaseDir $stage -PreviousExe $PreviousExe
}
$zipName,$setupName,$liteName | ForEach-Object {
    (Get-FileHash "$stage\$_").Hash.ToLowerInvariant() + '  ' + $_
} | Set-Content "$stage\SHA256SUMS.txt" -Encoding ascii
$dest = [IO.Directory]::CreateDirectory((Join-Path $OutputRoot "v$version")).FullName
$destPortable = [IO.Directory]::CreateDirectory("$dest\portable").FullName
Copy-Item -LiteralPath "$portable\$exe","$portable\使用说明.md" -Destination $destPortable -Force
Copy-Item -LiteralPath "$stage\$zipName","$stage\$setupName","$stage\$liteName","$stage\SHA256SUMS.txt" -Destination $dest -Force
Write-Host "Release v$version ready in $dest"
Get-Content "$dest\SHA256SUMS.txt"
