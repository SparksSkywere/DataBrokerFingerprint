#Requires -Version 5.1
# Build Data Broker Fingerprint: EXE, MSI, and dist packages.
#
#   .\build.ps1
#   .\build.ps1 -Clean
#   .\build.ps1 -Test
#   .\build.ps1 -Run
#   .\build.ps1 -Zip
#
[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [switch]$Clean,
    [switch]$Run,
    [switch]$Zip,
    [switch]$Test
)

$ErrorActionPreference = "Stop"
$Root = $PSScriptRoot
Set-Location $Root

$Sln = Join-Path $Root "DataBrokerFingerprint.slnx"
$AppProj = Join-Path $Root "src\DataBrokerFingerprint\DataBrokerFingerprint.csproj"
$MsiProj = Join-Path $Root "installer\wix\DataBrokerFingerprint.Installer\DataBrokerFingerprint.Installer.wixproj"
$PayloadDir = Join-Path $Root "artifacts\payload"
$DistDir = Join-Path $Root "dist"
$InstallerDir = Join-Path $Root "installer"
$IconSrc = Join-Path $Root "assets\installer.ico"
$AppIcon = Join-Path $Root "src\DataBrokerFingerprint\Assets\app.ico"
$LocalBuild = Join-Path $env:LOCALAPPDATA "DataBrokerFingerprint\build"
$script:WroteGlobalJson = $false

function Write-Step([string]$Message) {
    Write-Host ""
    Write-Host ("==> " + $Message) -ForegroundColor Cyan
}

function Invoke-DotNet([string[]]$DotNetArgs) {
    Write-Host ("    dotnet " + ($DotNetArgs -join " ")) -ForegroundColor DarkGray
    & dotnet @DotNetArgs
    if ($LASTEXITCODE -ne 0) {
        throw ("dotnet " + ($DotNetArgs -join " ") + " failed ($LASTEXITCODE)")
    }
}

function Copy-Verified([string]$From, [string]$To) {
    if (-not (Test-Path $From)) { throw "Missing source: $From" }
    $destDir = Split-Path $To
    if ($destDir -and -not (Test-Path $destDir)) {
        New-Item -ItemType Directory -Path $destDir -Force | Out-Null
    }
    $last = $null
    foreach ($attempt in 1..5) {
        try {
            Copy-Item -LiteralPath $From -Destination $To -Force
            Start-Sleep -Milliseconds 200
            if ((Test-Path $To) -and ((Get-Item -LiteralPath $To).Length -gt 0)) { return }
            $last = "copy produced an empty or missing file"
        }
        catch {
            $last = $_.Exception.Message
            Start-Sleep -Milliseconds (300 * $attempt)
        }
    }
    throw ("Failed to copy {0} -> {1}: {2}" -f $From, $To, $last)
}

function Find-Output([string]$Name, [string[]]$SearchRoots) {
    foreach ($search in $SearchRoots) {
        if (-not (Test-Path $search)) { continue }
        $hit = Get-ChildItem $search -Recurse -Filter $Name -File -ErrorAction SilentlyContinue |
            Sort-Object LastWriteTime -Descending |
            Select-Object -First 1
        if ($hit) { return $hit }
    }
    return $null
}

function Test-SdkBroken([string]$Version) {
    $props = Join-Path ${env:ProgramFiles} "dotnet\sdk\$Version\Sdks\Microsoft.SourceLink.GitHub\build\Microsoft.SourceLink.GitHub.props"
    if (-not (Test-Path $props)) { return $false }
    try {
        $bytes = [IO.File]::ReadAllBytes($props)
        return ($bytes.Length -eq 0) -or ($bytes[0] -eq 0)
    }
    catch {
        return $true
    }
}

function Select-WorkingSdk {
    $current = (& dotnet --version 2>$null)
    if (-not $current) { return }
    $currentBase = ($current -split "-")[0]
    if (-not (Test-SdkBroken $currentBase)) { return }

    $ok = @()
    foreach ($line in (& dotnet --list-sdks)) {
        if ($line -notmatch "^(\d+\.\d+\.\d+)") { continue }
        $ver = $Matches[1]
        if (-not (Test-SdkBroken $ver)) { $ok += $ver }
    }
    $pick = ($ok | Where-Object { $_ -like "10.*" } | Select-Object -Last 1)
    if (-not $pick) { $pick = $ok | Select-Object -Last 1 }
    if (-not $pick) {
        Write-Host "Installed SDK $current looks damaged; build may fail." -ForegroundColor Yellow
        return
    }

    Write-Host ("Using .NET SDK {0} (installed SDK {1} is damaged)." -f $pick, $current) -ForegroundColor Yellow
    $gj = Join-Path $Root "global.json"
    if (-not (Test-Path $gj)) {
        $json = "{`n  `"sdk`": {`n    `"version`": `"$pick`",`n    `"rollForward`": `"disable`"`n  }`n}`n"
        Set-Content -Path $gj -Value $json -Encoding utf8
        $script:WroteGlobalJson = $true
    }
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET SDK is required. Install from https://dotnet.microsoft.com/download"
}
if (-not (Test-Path $AppProj)) { throw "Project not found: $AppProj" }
if (-not (Test-Path $AppIcon)) { throw "App icon missing: $AppIcon" }

$env:MSBuildEnableWorkloadResolver = "false"
Select-WorkingSdk

try {
    $csprojText = Get-Content $AppProj -Raw
    $AppVersion = "1.0.0"
    if ($csprojText -match "<Version>([^<]+)</Version>") {
        $AppVersion = $Matches[1].Trim()
    }

    Write-Host ""
    Write-Host "=== Data Broker Fingerprint - EXE + MSI ===" -ForegroundColor Cyan
    Write-Host ("Root:          " + $Root)
    Write-Host ("Version:       " + $AppVersion)
    Write-Host ("Configuration: " + $Configuration)
    Write-Host ("Runtime:       " + $Runtime)
    Write-Host ("SDK:           " + (& dotnet --version))
    Write-Host "Publisher:     Skywere Industries"
    Write-Host ""

    if ($Clean) {
        Write-Step "Cleaning"
        foreach ($p in @($PayloadDir, $DistDir, $LocalBuild)) {
            if (Test-Path $p) {
                Remove-Item $p -Recurse -Force -ErrorAction SilentlyContinue
                Write-Host ("    removed " + $p) -ForegroundColor DarkGray
            }
        }
    }

    Write-Step ("Sync icon and installer version " + $AppVersion)
    New-Item -ItemType Directory -Path (Split-Path $IconSrc) -Force | Out-Null
    Copy-Item $AppIcon $IconSrc -Force
    Write-Host "    app.ico -> assets\installer.ico" -ForegroundColor DarkGray
    foreach ($wxs in @(
        (Join-Path $Root "installer\wix\DataBrokerFingerprint.Installer\Package.wxs")
    )) {
        if (-not (Test-Path $wxs)) { continue }
        $text = Get-Content $wxs -Raw
        $updated = [regex]::Replace($text, 'Version="\d+\.\d+\.\d+"', ('Version="{0}"' -f $AppVersion), 1)
        if ($updated -ne $text) {
            Set-Content -Path $wxs -Value $updated -Encoding UTF8 -NoNewline
            Write-Host ("    synced " + (Split-Path $wxs -Leaf)) -ForegroundColor DarkGray
        }
    }

    $objDir = Join-Path $LocalBuild "obj\DataBrokerFingerprint"
    if (Test-Path $objDir) {
        Get-ChildItem $objDir -Recurse -Filter "apphost.exe" -ErrorAction SilentlyContinue |
            Remove-Item -Force -ErrorAction SilentlyContinue
    }

    if ($Test) {
        Write-Step "Test"
        Invoke-DotNet @("test", $Sln, "-c", $Configuration, "--verbosity", "minimal")
    }

    if (Test-Path $PayloadDir) { Remove-Item $PayloadDir -Recurse -Force }
    New-Item -ItemType Directory -Path $PayloadDir -Force | Out-Null
    New-Item -ItemType Directory -Path $DistDir -Force | Out-Null
    New-Item -ItemType Directory -Path $InstallerDir -Force | Out-Null

    Write-Step ("Publish self-contained single-file (" + $Runtime + ")")
    Invoke-DotNet @(
        "publish", $AppProj,
        "-c", $Configuration,
        "-r", $Runtime,
        "--self-contained", "true",
        "-p:PublishSingleFile=true",
        "-p:IncludeNativeLibrariesForSelfExtract=true",
        "-p:EnableCompressionInSingleFile=true",
        "-p:DebugType=none",
        "-p:DebugSymbols=false",
        "-p:EnableSourceLink=false",
        "-p:EnableSourceControlManagerQueries=false",
        "-p:Version=$AppVersion",
        "-o", $PayloadDir
    )

    $publishedExe = Join-Path $PayloadDir "DataBrokerFingerprint.exe"
    if (-not (Test-Path $publishedExe)) { throw "Missing DataBrokerFingerprint.exe after publish." }

    Get-ChildItem $PayloadDir -Filter "*.pdb" -Recurse -ErrorAction SilentlyContinue |
        Remove-Item -Force -ErrorAction SilentlyContinue

    $iconDstDir = Join-Path $PayloadDir "Assets"
    New-Item -ItemType Directory -Path $iconDstDir -Force | Out-Null
    Copy-Item $AppIcon (Join-Path $iconDstDir "app.ico") -Force
    Copy-Item $AppIcon (Join-Path $PayloadDir "app.ico") -Force
    $payloadMb = [math]::Round(((Get-ChildItem $PayloadDir -Recurse -File | Measure-Object Length -Sum).Sum / 1MB), 1)
    Write-Host ("    payload " + $payloadMb + " MB") -ForegroundColor DarkGray

    Write-Step "EXE"
    $portableDir = Join-Path $DistDir "portable"
    if (Test-Path $portableDir) { Remove-Item $portableDir -Recurse -Force }
    foreach ($stale in @(
        (Join-Path $DistDir "DataBrokerFingerprint-Setup.exe"),
        (Join-Path $InstallerDir "DataBrokerFingerprint-Setup.exe")
    )) {
        if (Test-Path $stale) { Remove-Item $stale -Force }
    }
    Copy-Verified $publishedExe (Join-Path $DistDir "DataBrokerFingerprint.exe")
    Write-Host "    dist\DataBrokerFingerprint.exe" -ForegroundColor DarkGray

    Write-Step "MSI (Windows Installer)"
    Get-ChildItem (Join-Path $Root "installer\wix\DataBrokerFingerprint.Installer\bin") -Recurse -Filter "*.msi" -ErrorAction SilentlyContinue |
        Remove-Item -Force -ErrorAction SilentlyContinue
    Invoke-DotNet @("build", $MsiProj, "-c", $Configuration, "-p:PayloadDir=$PayloadDir", "--no-incremental")

    $msi = Find-Output "DataBrokerFingerprint.msi" @(
        (Join-Path $Root "installer\wix\DataBrokerFingerprint.Installer"),
        $LocalBuild
    )
    if (-not $msi) { throw "DataBrokerFingerprint.msi was not produced." }
    Copy-Verified $msi.FullName (Join-Path $DistDir "DataBrokerFingerprint.msi")
    Copy-Verified $msi.FullName (Join-Path $InstallerDir "DataBrokerFingerprint.msi")
    $msiMb = [math]::Round(($msi.Length / 1MB), 1)
    Write-Host ("    dist\DataBrokerFingerprint.msi  (" + $msiMb + " MB)") -ForegroundColor DarkGray

    $readme = @(
        ("Data Broker Fingerprint " + $AppVersion),
        "Skywere Industries",
        "",
        "This folder is the full distribution.",
        "",
        "DataBrokerFingerprint.exe    self-contained EXE, no install, no .NET runtime required",
        "DataBrokerFingerprint.msi    Windows Installer (folder + Start Menu + Desktop shortcuts)",
        "",
        "Default install folder:  Program Files\DataBrokerFingerprint",
        "Start Menu:              Skywere Industries \ Data Broker Fingerprint",
        "",
        "  DataBrokerFingerprint.exe",
        "  msiexec /i DataBrokerFingerprint.msi",
        "",
        "Build",
        "-----",
        "From the repo:  .\build.ps1"
    ) -join "`r`n"
    Set-Content -Path (Join-Path $DistDir "README.txt") -Value $readme -Encoding UTF8

    if ($Zip) {
        Write-Step "Zip"
        $zipPath = Join-Path $DistDir ("DataBrokerFingerprint-" + $AppVersion + "-" + $Runtime + ".zip")
        if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
        Compress-Archive -Path (Join-Path $DistDir "DataBrokerFingerprint.exe"), (Join-Path $DistDir "README.txt") `
            -DestinationPath $zipPath -Force
        Write-Host ("    " + $zipPath) -ForegroundColor DarkGray
    }

    Write-Step "Restage dist"
    Copy-Verified $publishedExe (Join-Path $DistDir "DataBrokerFingerprint.exe")
    Copy-Verified $msi.FullName (Join-Path $DistDir "DataBrokerFingerprint.msi")

    $exeItem = Get-Item -LiteralPath (Join-Path $DistDir "DataBrokerFingerprint.exe")
    $exeMb = [math]::Round(($exeItem.Length / 1MB), 1)
    Write-Host ""
    Write-Host "=== Build succeeded ===" -ForegroundColor Green
    Write-Host ("  dist\DataBrokerFingerprint.exe          EXE  (" + $exeMb + " MB)")
    Write-Host "  dist\DataBrokerFingerprint.msi          Windows Installer"
    Write-Host "  dist\README.txt"
    Write-Host ""
    Write-Host "Install:"
    Write-Host "  .\dist\DataBrokerFingerprint.exe"
    Write-Host "  msiexec /i .\dist\DataBrokerFingerprint.msi"
    Write-Host ""

    if ($Run) {
        Write-Step "Launch EXE"
        Start-Process -FilePath (Join-Path $DistDir "DataBrokerFingerprint.exe")
    }
}
finally {
    if ($script:WroteGlobalJson) {
        Remove-Item (Join-Path $Root "global.json") -Force -ErrorAction SilentlyContinue
    }
}
