param([switch]$SkipPrepare, [switch]$Offline)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $SkipPrepare) { & (Join-Path $root 'scripts/prepare-assets.ps1') -Offline:$Offline }
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw '.NET Framework 4.x C# compiler not found.' }
if (-not (Get-Command node -ErrorAction SilentlyContinue)) { throw 'Node.js 24+ must be on PATH.' }
$nodeVersion = & node --version
if ($nodeVersion -notmatch '^v(\d+)' -or [int]$Matches[1] -lt 24) { throw 'Node.js 24+ is required.' }
$build = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Path $build -Force | Out-Null
$sources = @('AssemblyInfo.cs','Dictation.cs','InlineInput.cs','RecordingIndicator.cs','Settings.cs','SettingsWindow.cs','TrayStyle.cs','ShellIdentity.cs','LanguagePacks.cs') |
    ForEach-Object { Join-Path $PSScriptRoot $_ }
$exe = Join-Path $build 'ST.exe'
$icon = Join-Path $PSScriptRoot 'st.ico'
$logo = Join-Path $PSScriptRoot 'st-android-brand.png'
& $compiler /nologo /codepage:65001 /target:winexe /optimize+ /reference:System.Windows.Forms.dll /reference:System.Drawing.dll "/win32icon:$icon" "/resource:$logo,STLogo" "/out:$exe" @sources
if ($LASTEXITCODE -ne 0) { throw 'C# compilation failed.' }
foreach ($name in @('st.ico','live-worker.js','language-id.js','text-formats.js','tinyasr.wasm','uz.tzf.gz','en-ru-uk.tzf.gz','silero_vad.onnx.gz','tinylid.bin.gz')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination (Join-Path $build $name) -Force
}
& node (Join-Path $PSScriptRoot 'text-formats.js')
if ($LASTEXITCODE -ne 0) { throw 'Text format tests failed.' }
& node (Join-Path $PSScriptRoot 'language-id.js')
if ($LASTEXITCODE -ne 0) { throw 'Language ID tests failed.' }
& node (Join-Path $PSScriptRoot 'test-worker.cjs') $build
if ($LASTEXITCODE -ne 0) { throw 'Worker smoke test failed.' }
Write-Host "Windows build: $exe"
