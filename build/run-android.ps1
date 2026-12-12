<#
.SYNOPSIS
    Builds the Android APK, installs it on the connected device or emulator
    and launches it.

.EXAMPLE
    .\build\run-android.ps1 -Arch arm64
#>
param(
    [ValidateSet("arm64", "x64")]
    [string]$Arch = "arm64",
    [ValidateSet("Debug", "Release")]
    [string]$Config = "Debug",
    [string]$Package = "io.github.marcelofrau.xbvault"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "XBVault.Android"
$targetFramework = "net10.0-android36.0"

# JDK
$candidates = @(
    "$env:USERPROFILE\scoop\apps\temurin21-jdk\current",
    "$env:LOCALAPPDATA\Android\Sdk\jdk-21",
    "$env:ProgramFiles\dotnet\jdk-21"
)
foreach ($candidate in $candidates) {
    if ($candidate -and (Test-Path $candidate)) { $env:JAVA_HOME = $candidate; break }
}
if (-not $env:JAVA_HOME) { Write-Error "No JDK found — install JDK 21 or set JAVA_HOME." }

$rid = "android-$Arch"
Write-Host "▶ Building $rid ($Config)…" -ForegroundColor Green
dotnet build $project -c $Config -r $rid -f $targetFramework
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed" }

$outDir = Join-Path $project "bin\$Config\$targetFramework\$rid\publish"
if (-not (Test-Path $outDir)) { $outDir = Join-Path $project "bin\$Config\$targetFramework\$rid" }
$apk = Get-ChildItem -Path $outDir -Filter "*.apk" | Select-Object -First 1
if (-not $apk) { throw "No APK produced in $outDir" }

Write-Host "▶ Installing $($apk.Name)" -ForegroundColor Green
adb install -r -d $apk.FullName
if ($LASTEXITCODE -ne 0) { adb install -r $apk.FullName }

Write-Host "▶ Launching $Package" -ForegroundColor Green
adb shell monkey -p $Package -c android.intent.category.LAUNCHER 1 | Out-Null

Write-Host ""
Write-Host "Logs:  adb logcat --regex=XBVault"
Write-Host "Stop:  adb shell am force-stop $Package"
