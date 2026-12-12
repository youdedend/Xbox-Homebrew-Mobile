<#
.SYNOPSIS
    Builds the XB Homebrew Vault Android APK on Windows.

.EXAMPLE
    .\build\build-android.ps1 -Arch arm64 -Config Release
    .\build\build-android.ps1 -Arch both -Sign
#>
param(
    [ValidateSet("arm64", "x64", "both")]
    [string]$Arch = "arm64",
    [ValidateSet("Debug", "Release")]
    [string]$Config = "Release",
    [switch]$Sign,
    [string]$Output = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "XBVault.Android"
$targetFramework = "net10.0-android36.0"
if (-not $Output) { $Output = Join-Path $root "build\dist" }

# ── JDK ─────────────────────────────────────────────────────────────────────
function Resolve-Jdk {
    $candidates = @(
        "$env:USERPROFILE\scoop\apps\temurin21-jdk\current",
        "$env:LOCALAPPDATA\Android\Sdk\jdk-21",
        "$env:ProgramFiles\Android\Android Studio\jbr",
        "$env:ProgramFiles\dotnet\jdk-21"
    )
    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path $candidate)) { return $candidate }
    }
    if ($env:JAVA_HOME -and (Test-Path $env:JAVA_HOME)) { return $env:JAVA_HOME }
    return $null
}

$jdk = Resolve-Jdk
if (-not $jdk) {
    Write-Error "No JDK found. Install JDK 21 or set JAVA_HOME."
}
$env:JAVA_HOME = $jdk
Write-Host "JAVA_HOME = $jdk" -ForegroundColor DarkGray

# ── dotnet ──────────────────────────────────────────────────────────────────
$dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue)?.Source
if (-not $dotnet) {
    $fallback = "C:\Program Files\dotnet\dotnet.exe"
    if (Test-Path $fallback) { $dotnet = $fallback }
}
if (-not $dotnet) { Write-Error "The .NET SDK was not found (dotnet is not on PATH)." }

# ── signing ─────────────────────────────────────────────────────────────────
# Every APK must be signed to be installable. Without an explicit release
# keystore we generate a throwaway debug key so the result can be sideloaded
# right away (it just cannot upgrade an already installed build).
$signArgs = @()
if ($Sign) {
    $keystore = $env:XBVAULT_KEYSTORE
    if (-not $keystore -or -not (Test-Path $keystore)) {
        Write-Error "Signing requested but XBVault_KEYSTORE does not point to a keystore."
    }
    $signArgs = @(
        "-p:AndroidKeyStore=true",
        "-p:AndroidSigningKeyStore=$keystore",
        "-p:AndroidSigningStorePassword=$env:XBVAULT_KEYSTORE_PASSWORD",
        "-p:AndroidSigningKeyAlias=$env:XBVAULT_KEY_ALIAS",
        "-p:AndroidSigningKeyPassword=$env:XBVAULT_KEY_PASSWORD"
    )
} else {
    $debugKeystore = Join-Path $root "build\.debug.keystore"
    if (-not (Test-Path $debugKeystore)) {
        New-Item -ItemType Directory -Force -Path (Split-Path $debugKeystore) | Out-Null
        & keytool -genkeypair -v `
            -keystore $debugKeystore `
            -storepass android -keypass android `
            -alias androiddebugkey `
            -keyalg RSA -keysize 2048 -validity 10000 `
            -dname "CN=XBVault Debug,O=XBVault,C=US" | Out-Null
        Write-Host "Generated a debug keystore at $debugKeystore" -ForegroundColor DarkGray
    }
    $signArgs = @(
        "-p:AndroidKeyStore=true",
        "-p:AndroidSigningKeyStore=$debugKeystore",
        "-p:AndroidSigningStorePassword=android",
        "-p:AndroidSigningKeyAlias=androiddebugkey",
        "-p:AndroidSigningKeyPassword=android"
    )
}

function Build-Apk([string]$rid) {
    Write-Host ""
    Write-Host "▶ Building $rid ($Config)…" -ForegroundColor Green

    & $dotnet publish $project -c $Config -r $rid -f $targetFramework -p:AndroidPackageFormat=apk @signArgs
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $rid" }

    $outDir = Join-Path $project "bin\$Config\$targetFramework\$rid\publish"
    if (-not (Test-Path $outDir)) {
        $outDir = Join-Path $project "bin\$Config\$targetFramework\$rid"
    }

    $apk = Get-ChildItem -Path $outDir -Filter "*-Signed.apk" -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $apk) {
        $apk = Get-ChildItem -Path $outDir -Filter "*.apk" -ErrorAction SilentlyContinue | Select-Object -First 1
    }
    if (-not $apk) { throw "No APK produced in $outDir" }

    New-Item -ItemType Directory -Force -Path $Output | Out-Null
    $target = Join-Path $Output "XBVault-$Config-$rid.apk"
    Copy-Item $apk.FullName $target -Force
    Write-Host "✅ APK: $target" -ForegroundColor Green
}

switch ($Arch) {
    "both" { Build-Apk "android-arm64"; Build-Apk "android-x64" }
    default { Build-Apk "android-$Arch" }
}

Write-Host ""
Write-Host "Done. Artifacts are in $Output" -ForegroundColor Green
