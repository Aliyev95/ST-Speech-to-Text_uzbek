param(
    [ValidatePattern('^\d+\.\d+\.\d+(-[A-Za-z0-9.-]+)?$')]
    [string]$Version = '0.8.1-preview',
    [switch]$Offline
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'prepare-assets.ps1') -Offline:$Offline
& (Join-Path $PSScriptRoot 'prepare-node.ps1') -Offline:$Offline
& (Join-Path $root 'windows/build.ps1') -SkipPrepare
$artifacts = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Path $artifacts -Force | Out-Null
$stage = Join-Path $artifacts ('windows-work-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
try {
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
    $name = "ST-Windows-$Version-x64.zip"
    $zip = Join-Path $artifacts $name
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText(($zip + '.sha256'), "$hash  $name" + [Environment]::NewLine, [Text.Encoding]::ASCII)
    Write-Host "Windows package: $zip"
}
finally {
    $resolved = (Resolve-Path -LiteralPath $stage).Path
    $parent = (Resolve-Path -LiteralPath $artifacts).Path
    if ((Split-Path -Parent $resolved) -ne $parent -or (Split-Path -Leaf $resolved) -notmatch '^windows-work-[a-f0-9]{32}$') {
        throw 'Unexpected staging path.'
    }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
