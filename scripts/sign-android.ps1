param(
    [Parameter(Mandatory=$true)][string]$UnsignedApk,
    [Parameter(Mandatory=$true)][string]$OutputApk,
    [Parameter(Mandatory=$true)][string]$KeystorePath,
    [Parameter(Mandatory=$true)][string]$KeyAlias
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot)).TrimEnd([IO.Path]::DirectorySeparatorChar)
$key = (Resolve-Path -LiteralPath $KeystorePath).Path
if ($key.StartsWith($root + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Store the release keystore outside the repository.'
}
if (-not $env:ST_KEYSTORE_PASSWORD) { throw 'Set ST_KEYSTORE_PASSWORD in the current environment.' }
if (Test-Path -LiteralPath $OutputApk) { throw 'Output APK already exists. Choose a new output path.' }
$sdk = $env:ANDROID_HOME
if (-not $sdk) { $sdk = $env:ANDROID_SDK_ROOT }
if (-not $sdk) { $sdk = Join-Path $env:LOCALAPPDATA 'Android/Sdk' }
$signer = Join-Path $sdk 'build-tools/36.0.0/apksigner.bat'
$arguments = @('sign','--ks',$key,'--ks-key-alias',$KeyAlias,'--ks-pass','env:ST_KEYSTORE_PASSWORD')
if ($env:ST_KEY_PASSWORD) { $arguments += @('--key-pass','env:ST_KEY_PASSWORD') }
$arguments += @('--out',$OutputApk,$UnsignedApk)
& $signer @arguments
if ($LASTEXITCODE -ne 0) { throw 'APK signing failed.' }
& $signer verify --verbose $OutputApk
if ($LASTEXITCODE -ne 0) { throw 'APK signature verification failed.' }
