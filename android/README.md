# ST for Android

Install the Android APK, open ST, grant microphone permission and enable the ST accessibility service in Android settings. Keep your preferred keyboard selected.

Focus a text field, then drag the blue microphone upward to lock dictation. Tap the lock or microphone to finish. The floating button can be repositioned while idle. Dragging it to the screen edge collapses it into a handle that can restore it.

Speech is processed on-device. The service inserts text into supported fields. Password fields are excluded, and some apps may block accessibility-based input. Android 8.0 or newer and a WebView with WebAssembly support are required.

## Build

Install JDK 17, Android SDK platform 34 and build-tools 36.0.0. Set `JAVA_HOME` and `ANDROID_HOME` (or `ANDROID_SDK_ROOT`). From the repository root run

```powershell
.\android\build.ps1
node .\android\test-engine.cjs
```

The build generates a local debug signing key if needed and produces `android/ST.apk` plus `android/build/ST-unsigned.apk`. The debug key is ignored by Git. Release signing requires your own key. See [release instructions](../docs/RELEASING.md).
