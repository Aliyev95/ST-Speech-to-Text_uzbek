param([switch]$Offline)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$cache = Join-Path $root '.cache/node'
$version = 'v26.15.1'
$name = "node-$version-win-x64"
$expected = 'd2547f11d5f9b9d227c73ae32ce7c47ea9acfdf1fe77421268909c5e0c37de1e'
$zip = Join-Path $cache ($name + '.zip')
New-Item -ItemType Directory -Path $cache -Force | Out-Null
$valid = (Test-Path -LiteralPath $zip -PathType Leaf) -and
    ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant() -eq $expected)
if (-not $valid) {
    if ($Offline) { throw 'Node.js archive is missing or invalid in the cache.' }
    $part = $zip + '.' + [Guid]::NewGuid().ToString('N') + '.part'
    try {
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -Uri "https://nodejs.org/dist/$version/$name.zip" -OutFile $part -UseBasicParsing
        if ((Get-FileHash -LiteralPath $part -Algorithm SHA256).Hash.ToLowerInvariant() -ne $expected) {
            throw 'Node.js archive SHA-256 mismatch.'
        }
        Move-Item -LiteralPath $part -Destination $zip -Force
    } finally { if (Test-Path -LiteralPath $part) { Remove-Item -LiteralPath $part -Force } }
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    foreach ($file in @('node.exe','LICENSE')) {
        $entry = $archive.GetEntry("$name/$file")
        if ($null -eq $entry) { throw "Missing Node.js archive entry: $file" }
        $destination = Join-Path $cache $file
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $destination, $true)
    }
} finally { $archive.Dispose() }
Write-Host 'Node.js Windows x64 runtime verified and prepared.'
