# ST for Windows

Run `ST.exe` from the extracted Windows x64 package. Keep the files together. The package includes a pinned Node.js runtime for the local TinyASR worker. To add ST to the current user's Start menu, run:

```powershell
.\register-start-menu.ps1 -ExecutablePath (Join-Path (Get-Location) 'ST.exe')
```
1. Focus a text field.
2. Press Ctrl+Alt+D and speak.
3. Press Ctrl+Alt+D again to finish. Use the × button on the floating indicator to cancel.
4. Right-click the ST tray icon for settings, language selection, the last transcript and exit.

Settings has a sidebar for the shortcut, startup, languages, model downloads and microphone. Changes take effect after selecting Save. The Start menu shortcut opens Settings. Startup is controlled per user in Settings.

The app can download language packs from the settings. The default is Uzbek. Automatic language detection currently covers Uzbek, Russian and English. Some elevated or protected fields may reject text input.

## Build

Install Node.js 24+ and use the Windows .NET Framework 4.x C# compiler.

```powershell
.\windows\build.ps1
```

Run from the repository root. The script prepares model assets and writes `windows/build/`. Use `-Offline` after the model cache is populated. The build directory needs Node.js on PATH unless a bundled `node.exe` is placed beside ST.exe.

Tests cover text formatting, language selection and worker startup. A real microphone and target application are needed for end-to-end dictation testing.
