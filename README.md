# ST — Speech to Text

<img src="assets/st-logo.png" width="88" alt="ST logo">

ST is a local voice-dictation application for Windows and Android, powered by TinyASR. Speech is processed on the device. The interface defaults to Uzbek.

[O‘zbekcha qo‘llanma](README.uz.md) · [Build and release notes](docs/RELEASING.md)

[Visit the ST website](https://aliyev95.github.io/ST-Speech-to-Text_uzbek/) · [Download the latest release](https://github.com/Aliyev95/ST-Speech-to-Text_uzbek/releases)

## Platforms

| Platform | Use |
| --- | --- |
| [Windows](windows/README.md) | Press Ctrl+Alt+D to start or stop dictation in the focused text field. |
| [Android](android/README.md) | Enable the ST accessibility service, then use the floating microphone with your preferred keyboard. |

Both versions support Uzbek writing options and downloadable language packs. Windows automatic language detection currently checks Uzbek, Russian and English. Android checks the installed language models. Some applications restrict text insertion.

## Build from source

Use Windows with PowerShell, .NET Framework 4.x C# compiler, Node.js 24 or newer, JDK 17, Android SDK platform 34 and build-tools 36.0.0. Set `JAVA_HOME` and `ANDROID_HOME` for Android. See the platform guides for details.

```powershell
.\scripts\prepare-assets.ps1
.\windows\build.ps1 -SkipPrepare
.\android\build.ps1 -SkipPrepare
node .\android\test-engine.cjs
```

The preparation script downloads two pinned TinyASR model packs and verifies their SHA-256 hashes. Subsequent builds can use `-Offline` with the cached models. Runtime files are verified against the hashes documented in [third-party notices](THIRD_PARTY_NOTICES.md).

## Package for review

```powershell
.\scripts\package.ps1
```

This builds both platforms, runs smoke tests and creates local files in `artifacts/`. The Android debug APK is for testing. Sign the unsigned APK with your own release key before distributing it. See [release instructions](docs/RELEASING.md).

## Licensing

The ST application source is offered under [Apache-2.0](LICENSE). Third-party components retain their respective licenses. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) and `licenses/`.

ST is an independent application using TinyASR. It is not affiliated with Telegram.
