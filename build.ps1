#Requires -Version 5.1
<#
.SYNOPSIS
  Build Data Broker Fingerprint: publish a self-contained win-x64 EXE.

.DESCRIPTION
  Intermediate obj/bin are written under %LOCALAPPDATA%\DataBrokerFingerprint\build\
  (see Directory.Build.props) so NuGet restore works on cloud/UNC drives.

.EXAMPLE
  .\build.ps1
  .\build.ps1 -Clean -Run
  .\build.ps1 -Zip
#>
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$Version = "1.0.0",
    [switch]$Clean,
    [switch]$Run,
    [switch]$Zip,
    [switch]$Test
)

$ErrorActionPreference = "Stop"
$Root = $PSScriptRoot
Set-Location $Root

$Sln = Join-Path $Root "DataBrokerFingerprint.slnx"
$Proj = Join-Path $Root "src\DataBrokerFingerprint\DataBrokerFingerprint.csproj"
$Artifacts = Join-Path $Root "artifacts"
$PublishDir = Join-Path $Artifacts "publish\$Runtime"
$DistDir = Join-Path $Root "dist"
$LocalBuildRoot = Join-Path $env:LOCALAPPDATA "DataBrokerFingerprint\build"

function Write-Step([string]$Message) {
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Invoke-DotNet([string[]]$DotNetArgs) {
    Write-Host ("    dotnet " + ($DotNetArgs -join " ")) -ForegroundColor DarkGray
    & dotnet @DotNetArgs
    if ($LASTEXITCODE -ne 0) {
        throw ("dotnet " + ($DotNetArgs -join " ") + " failed ($LASTEXITCODE)")
    }
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET SDK is required. Install from https://dotnet.microsoft.com/download"
}

if ($Clean) {
    Write-Step "Cleaning local intermediates and artifacts"
    if (Test-Path $LocalBuildRoot) { Remove-Item -Recurse -Force $LocalBuildRoot }
    if (Test-Path $Artifacts) { Remove-Item -Recurse -Force $Artifacts }
    if (Test-Path $DistDir) { Remove-Item -Recurse -Force $DistDir }
}

Write-Step "Restore"
Invoke-DotNet @("restore", $Sln)

Write-Step "Build $Configuration"
Invoke-DotNet @("build", $Sln, "-c", $Configuration, "--no-restore")

if ($Test) {
    Write-Step "Test"
    Invoke-DotNet @("test", $Sln, "-c", $Configuration, "--no-build", "--verbosity", "minimal")
}

Write-Step "Publish self-contained $Runtime"
New-Item -ItemType Directory -Force -Path $PublishDir | Out-Null
Invoke-DotNet @(
    "publish", $Proj,
    "-c", $Configuration,
    "-r", $Runtime,
    "--self-contained", "true",
    "-p:PublishSingleFile=true",
    "-p:IncludeNativeLibrariesForSelfExtract=true",
    "-p:EnableCompressionInSingleFile=true",
    "-p:Version=$Version",
    "-o", $PublishDir
)

New-Item -ItemType Directory -Force -Path $DistDir | Out-Null
$exeName = "DataBrokerFingerprint.exe"
$srcExe = Join-Path $PublishDir $exeName
$dstExe = Join-Path $DistDir $exeName
Copy-Item -Force $srcExe $dstExe
Write-Host "    $dstExe" -ForegroundColor Green

if ($Zip) {
    $zip = Join-Path $DistDir "DataBrokerFingerprint-$Version-$Runtime.zip"
    if (Test-Path $zip) { Remove-Item -Force $zip }
    Compress-Archive -Path $dstExe -DestinationPath $zip
    Write-Host "    $zip" -ForegroundColor Green
}

if ($Run) {
    Write-Step "Launch"
    Start-Process $dstExe
}

Write-Step "Done"
