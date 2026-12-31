param([switch]$Offline)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'prepare-assets.ps1') -Offline:$Offline
& (Join-Path $PSScriptRoot 'prepare-node.ps1') -Offline:$Offline
& (Join-Path $root 'windows/build.ps1') -SkipPrepare
& (Join-Path $root 'android/build.ps1') -SkipPrepare
& node (Join-Path $root 'android/test-engine.cjs')
if ($LASTEXITCODE -ne 0) { throw 'Android engine smoke test failed.' }
$artifacts = Join-Path $root 'artifacts'
$stage = Join-Path $artifacts ('work-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage -Force | Out-Null
foreach ($file in @('ST.exe','st.ico','live-worker.js','language-id.js','text-formats.js','tinyasr.wasm','uz.tzf.gz','en-ru-uk.tzf.gz','silero_vad.onnx.gz','tinylid.bin.gz')) {
    Copy-Item -LiteralPath (Join-Path $root ("windows/build/" + $file)) -Destination (Join-Path $stage $file)
}
Copy-Item -LiteralPath (Join-Path $root '.cache/node/node.exe') -Destination (Join-Path $stage 'node.exe')
Copy-Item -LiteralPath (Join-Path $root '.cache/node/LICENSE') -Destination (Join-Path $stage 'NODE-LICENSE.txt')
Copy-Item -LiteralPath (Join-Path $root 'windows/README.md') -Destination (Join-Path $stage 'README.md')
Copy-Item -LiteralPath (Join-Path $root 'windows/register-start-menu.ps1') -Destination (Join-Path $stage 'register-start-menu.ps1')
foreach ($file in @('LICENSE','THIRD_PARTY_NOTICES.md')) {
    Copy-Item -LiteralPath (Join-Path $root $file) -Destination (Join-Path $stage $file)
}
Copy-Item -LiteralPath (Join-Path $root 'licenses') -Destination (Join-Path $stage 'licenses') -Recurse
$zip = Join-Path $artifacts 'ST-Windows-0.8.0-preview-x64.zip'
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
Copy-Item -LiteralPath (Join-Path $root 'android/ST.apk') -Destination (Join-Path $artifacts 'ST-Android-0.8.0-preview-debug.apk') -Force
Copy-Item -LiteralPath (Join-Path $root 'android/build/ST-unsigned.apk') -Destination (Join-Path $artifacts 'ST-Android-0.8.0-preview-unsigned.apk') -Force
$checksums = foreach ($name in @('ST-Windows-0.8.0-preview-x64.zip','ST-Android-0.8.0-preview-debug.apk','ST-Android-0.8.0-preview-unsigned.apk')) {
    $hash = (Get-FileHash -LiteralPath (Join-Path $artifacts $name) -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $name"
}
[IO.File]::WriteAllLines((Join-Path $artifacts 'SHA256SUMS.txt'), [string[]]$checksums, [Text.Encoding]::ASCII)
$stagePath = (Resolve-Path -LiteralPath $stage).Path
$artifactPath = (Resolve-Path -LiteralPath $artifacts).Path
if ((Split-Path -Parent $stagePath) -ne $artifactPath -or (Split-Path -Leaf $stagePath) -notmatch '^work-[a-f0-9]{32}$') {
    throw 'Unexpected temporary package path.'
}
Remove-Item -LiteralPath $stagePath -Recurse -Force
Write-Host "Review artifacts: $artifacts"
Write-Host 'The debug APK is for testing. Sign the unsigned APK with your release key before publishing.'
