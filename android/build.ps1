param([switch]$SkipPrepare, [switch]$Offline)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if (-not $SkipPrepare) { & (Join-Path (Split-Path -Parent $root) 'scripts/prepare-assets.ps1') -Offline:$Offline }
$sdk = $env:ANDROID_HOME
if (-not $sdk) { $sdk = $env:ANDROID_SDK_ROOT }
if (-not $sdk) { $sdk = Join-Path $env:LOCALAPPDATA 'Android\Sdk' }
$tools = Join-Path $sdk 'build-tools\36.0.0'
$platform = Join-Path $sdk 'platforms\android-34\android.jar'
if (-not $env:JAVA_HOME) { throw 'JAVA_HOME must point to JDK 17.' }
$jdk = Join-Path $env:JAVA_HOME 'bin'
$build = Join-Path $root ('build/run-' + [Guid]::NewGuid().ToString('N'))
$classes = Join-Path $build 'classes'
$dex = Join-Path $build 'dex'
$generated = Join-Path $build 'generated'
New-Item -ItemType Directory -Force -Path $build,$classes,$dex,$generated | Out-Null
function Invoke-BuildTool([string]$Program, [string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program failed with exit code $LASTEXITCODE" }
}
Invoke-BuildTool (Join-Path $tools 'aapt2.exe') @('compile','--dir',(Join-Path $root 'res'),'-o',(Join-Path $build 'resources.zip'))
Invoke-BuildTool (Join-Path $tools 'aapt2.exe') @('link','-o',(Join-Path $build 'base.apk'),'--java',$generated,'--manifest',(Join-Path $root 'AndroidManifest.xml'),'-I',$platform,'--min-sdk-version','26','--target-sdk-version','34','-A',(Join-Path $root 'assets'),(Join-Path $build 'resources.zip'))
$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Recurse -Filter '*.java' | ForEach-Object { $_.FullName })
$sources += @(Get-ChildItem -LiteralPath $generated -Recurse -Filter '*.java' | ForEach-Object { $_.FullName })
Invoke-BuildTool (Join-Path $jdk 'javac.exe') (@('-source','8','-target','8','-encoding','UTF-8','-classpath',$platform,'-d',$classes) + $sources)
Invoke-BuildTool (Join-Path $jdk 'jar.exe') @('cf',(Join-Path $build 'classes.jar'),'-C',$classes,'.')
Invoke-BuildTool (Join-Path $tools 'd8.bat') @('--lib',$platform,'--min-api','26','--output',$dex,(Join-Path $build 'classes.jar'))
Copy-Item -LiteralPath (Join-Path $build 'base.apk') -Destination (Join-Path $build 'unsigned.apk') -Force
Invoke-BuildTool (Join-Path $jdk 'jar.exe') @('uf',(Join-Path $build 'unsigned.apk'),'-C',$dex,'classes.dex')
Invoke-BuildTool (Join-Path $tools 'zipalign.exe') @('-f','4',(Join-Path $build 'unsigned.apk'),(Join-Path $build 'aligned.apk'))
Copy-Item -LiteralPath (Join-Path $build 'aligned.apk') -Destination (Join-Path $root 'build/ST-unsigned.apk') -Force
$key = Join-Path $root 'debug.keystore'
if (-not (Test-Path -LiteralPath $key)) {
    Invoke-BuildTool (Join-Path $jdk 'keytool.exe') @('-genkeypair','-keystore',$key,'-storepass','android','-keypass','android','-alias','tinyuz','-keyalg','RSA','-keysize','2048','-validity','10000','-dname','CN=ST Debug,O=Local,C=UZ')
}
Invoke-BuildTool (Join-Path $tools 'apksigner.bat') @('sign','--ks',$key,'--ks-key-alias','tinyuz','--ks-pass','pass:android','--key-pass','pass:android','--out',(Join-Path $root 'ST.apk'),(Join-Path $build 'aligned.apk'))
Invoke-BuildTool (Join-Path $tools 'apksigner.bat') @('verify','--verbose',(Join-Path $root 'ST.apk'))
