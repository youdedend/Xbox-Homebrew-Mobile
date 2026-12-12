<#
.SYNOPSIS
    Builds the XB Homebrew Vault Android APK on Windows.

.DESCRIPTION
    The APK is always signed with the fixed key of the repository
    (signing\xbvault-release.p12), so it can be installed over the published
    release. Set XBVault_KEYSTORE (plus the matching password variables) to
    use a different key.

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
# Every APK must be signed to be installable. The fixed key of the repository
# (signing\xbvault-release.p12) is used by default, so a local build can be
# installed over the published release. A different keystore can be supplied
# through the environment.
$keyProperties = Join-Path $root "signing\keystore.properties"
if (-not (Test-Path $keyProperties)) {
    Write-Error "$keyProperties was not found."
}

function Get-KeyProperty([string]$name) {
    $line = Get-Content $keyProperties | Where-Object { $_ -like "$name=*" } | Select-Object -First 1
    if (-not $line) { return "" }
    return ($line -split "=", 2)[1].Trim()
}

$keystore = $env:XBVAULT_KEYSTORE
if (-not $keystore) { $keystore = Join-Path $root "signing\xbvault-release.p12" }
if (-not (Test-Path $keystore)) {
    Write-Error "The keystore '$keystore' was not found."
}

$storePassword = $env:XBVAULT_KEYSTORE_PASSWORD
if (-not $storePassword) { $storePassword = Get-KeyProperty "AndroidSigningStorePass" }
$keyAlias = $env:XBVAULT_KEY_ALIAS
if (-not $keyAlias) { $keyAlias = Get-KeyProperty "AndroidSigningKeyAlias" }
$keyPassword = $env:XBVAULT_KEY_PASSWORD
if (-not $keyPassword) { $keyPassword = Get-KeyProperty "AndroidSigningKeyPass" }

if (-not $storePassword -or -not $keyAlias -or -not $keyPassword) {
    Write-Error "The signing information is incomplete."
}

$signArgs = @(
    "-p:AndroidKeyStore=true",
    "-p:AndroidSigningKeyStore=$keystore",
    "-p:AndroidSigningStorePass=$storePassword",
    "-p:AndroidSigningKeyAlias=$keyAlias",
    "-p:AndroidSigningKeyPass=$keyPassword",
    "-p:AndroidApkSignerAdditionalArguments=--ks-type PKCS12"
)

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
