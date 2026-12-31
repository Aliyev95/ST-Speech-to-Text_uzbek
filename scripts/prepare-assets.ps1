param([switch]$Offline)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$cache = Join-Path $root '.cache/models'
$runtime = Join-Path $root 'vendor/runtime'
$windows = Join-Path $root 'windows'
$android = Join-Path $root 'android/assets'
$revision = '0b8ad96c026b90e3d47e20fa2b3d7b0c87a68239'
$models = @(
    @{ Id='uz'; Bytes=34192838; Sha='28593eb4d94907077162a508c3953913e25ee1ae7e1c49888812e86e4a955546'; Raw='1d792a998e99f902e9fb5222efcbf9c0672bcd933f7b547f796dc5e29586058a' },
    @{ Id='en-ru-uk'; Bytes=33400935; Sha='5215d4e6c90b9c119f1267862d83833ba5b6ea9c28c5df4ebefe4265e26f2f53'; Raw='78ab8bfdf294829dcc804ec9403283bb9ce4e69483ea59812c49ea5934b7ee69' }
)
function Assert-Hash([string]$Path, [string]$Expected) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Missing file: $Path" }
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $Expected) {
        throw "SHA-256 mismatch: $Path"
    }
}
function Expand-Gzip([string]$Source, [string]$Destination) {
    $inputStream = [IO.File]::OpenRead($Source)
    try {
        $gzip = New-Object IO.Compression.GZipStream($inputStream, [IO.Compression.CompressionMode]::Decompress)
        try {
            $outputStream = [IO.File]::Create($Destination)
            try { $gzip.CopyTo($outputStream) } finally { $outputStream.Dispose() }
        } finally { $gzip.Dispose() }
    } finally { $inputStream.Dispose() }
}
function Compress-Gzip([string]$Source, [string]$Destination) {
    $inputStream = [IO.File]::OpenRead($Source)
    try {
        $outputStream = [IO.File]::Create($Destination)
        try {
            $gzip = New-Object IO.Compression.GZipStream($outputStream, [IO.Compression.CompressionMode]::Compress)
            try { $inputStream.CopyTo($gzip) } finally { $gzip.Dispose() }
        } finally { $outputStream.Dispose() }
    } finally { $inputStream.Dispose() }
}
New-Item -ItemType Directory -Path $cache,$android -Force | Out-Null
Assert-Hash (Join-Path $runtime 'tinyasr.wasm') 'feaf674f85b66ff80243397f3c10f103d5eef92ffae277490601ea45af2eb0e7'
Assert-Hash (Join-Path $runtime 'silero_vad.onnx') 'f6f4407b41e05e277e7f5cfd9b9ae957b1dfe763c6076a934734c0b448e09b31'
Assert-Hash (Join-Path $runtime 'tinylid.bin') 'fd4535843d26625a3267b5ca269e145007c62188da718672930bb409653e64bc'
foreach ($model in $models) {
    $file = Join-Path $cache ($model.Id + '.tzf.gz')
    $valid = (Test-Path -LiteralPath $file -PathType Leaf) -and
        ((Get-Item -LiteralPath $file).Length -eq $model.Bytes) -and
        ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant() -eq $model.Sha)
    if (-not $valid) {
        if ($Offline) { throw "Missing or invalid cached model: $file" }
        $part = $file + '.' + [Guid]::NewGuid().ToString('N') + '.part'
        try {
            [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
            $url = "https://huggingface.co/TelegramMessenger/TinyASR/resolve/$revision/models/$($model.Id).tzf.gz"
            Invoke-WebRequest -Uri $url -OutFile $part -UseBasicParsing -MaximumRedirection 5
            if ((Get-Item -LiteralPath $part).Length -ne $model.Bytes) { throw "Size mismatch: $part" }
            Assert-Hash $part $model.Sha
            Move-Item -LiteralPath $part -Destination $file -Force
        } finally { if (Test-Path -LiteralPath $part) { Remove-Item -LiteralPath $part -Force } }
    }
    Copy-Item -LiteralPath $file -Destination (Join-Path $windows ($model.Id + '.tzf.gz')) -Force
    $raw = Join-Path $android ($model.Id + '.tzf')
    Expand-Gzip $file $raw
    Assert-Hash $raw $model.Raw
}
foreach ($name in @('tinyasr.wasm','silero_vad.onnx','tinylid.bin')) {
    Copy-Item -LiteralPath (Join-Path $runtime $name) -Destination (Join-Path $android $name) -Force
}
Copy-Item -LiteralPath (Join-Path $runtime 'tinyasr.wasm') -Destination (Join-Path $windows 'tinyasr.wasm') -Force
Compress-Gzip (Join-Path $runtime 'silero_vad.onnx') (Join-Path $windows 'silero_vad.onnx.gz')
Compress-Gzip (Join-Path $runtime 'tinylid.bin') (Join-Path $windows 'tinylid.bin.gz')
Write-Host 'ST assets verified and prepared.'
