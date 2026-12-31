param([string]$ExecutablePath = (Join-Path $PSScriptRoot 'ST.exe'))
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath $ExecutablePath).Path
if ([IO.Path]::GetFileName($exe) -notin @('ST.exe','STDesktop.exe')) { throw 'Select ST.exe or STDesktop.exe.' }
$programs = [Environment]::GetFolderPath([Environment+SpecialFolder]::Programs)
if (-not $programs) { throw 'Start menu folder not found.' }
New-Item -ItemType Directory -Path $programs -Force | Out-Null
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut((Join-Path $programs 'ST.lnk'))
$shortcut.TargetPath = $exe
$shortcut.Arguments = '--settings'
$shortcut.WorkingDirectory = Split-Path -Parent $exe
$icon = Join-Path (Split-Path -Parent $exe) 'st.ico'
if (Test-Path -LiteralPath $icon) { $shortcut.IconLocation = "$icon,0" }
else { $shortcut.IconLocation = "$exe,0" }
$shortcut.Description = 'ST - Speech to Text sozlamalari'
$shortcut.Save()
$result = Start-Process -FilePath $exe -ArgumentList @('--set-shortcut-id', ('"' + (Join-Path $programs 'ST.lnk') + '"')) -WindowStyle Hidden -Wait -PassThru
if ($result.ExitCode -ne 0) { throw 'Could not set the ST shortcut identity.' }
Write-Host "Start shortcut: $programs\ST.lnk"
