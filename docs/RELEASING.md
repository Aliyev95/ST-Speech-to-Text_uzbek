# Build and release checklist

## Before publishing

1. Review the application license in `LICENSE` and the component attributions in `THIRD_PARTY_NOTICES.md`.
2. Check that `git status --short` contains no keys, credentials, generated builds, recordings or personal files.
3. Build and test both platforms from a clean checkout. The first build needs internet access to obtain the pinned models.
4. Test dictation with a real microphone and a supported text field. Verify Android accessibility behavior on a real device.
5. Review the Node.js version and its security updates before each Windows release.

## Create local packages

On Windows, install .NET Framework 4.x, Node.js 24+, JDK 17, Android SDK platform 34 and build-tools 36.0.0. Set `JAVA_HOME` and `ANDROID_HOME`.

```powershell
.\scripts\package.ps1
```

This produces a Windows x64 ZIP, a debug-signed Android APK and an aligned unsigned Android APK under `artifacts/`. The Windows ZIP includes the Node.js runtime and its license. Use `-Offline` after both model and Node archives are cached.

## Sign Android for distribution

Keep the release keystore outside the repository and back it up securely. Do not commit it. The debug APK is only for testing and may have a different signing identity from an installed build.

Provide `ST_KEYSTORE_PASSWORD` and, if needed, `ST_KEY_PASSWORD` securely in the current environment, then run

```powershell
.\scripts\sign-android.ps1 -UnsignedApk .\artifacts\ST-Android-0.8.0-preview-unsigned.apk -OutputApk .\artifacts\ST-Android-0.8.0-preview.apk -KeystorePath C:\private\release.jks -KeyAlias release
```

Use the same release signing identity for future updates. A different key cannot normally update an existing installation. Do not uninstall an existing app without considering its local data.

The first public preview uses the certificate fingerprint recorded in `RELEASE_NOTES_0.8.0.md`. Back up the private signing key and its password securely. If distributing through Google Play later, decide how the app signing key will be managed before enrolling in Play App Signing.

## GitHub

Create a repository from this directory only. Review the initial commit before pushing. Create a version tag and a GitHub Release, then attach the Windows ZIP and the release-signed APK. Keep debug and unsigned APKs out of public releases. No script in this project uploads to GitHub.

## Optional GitHub Actions

The CI workflow is provided as `docs/ci-workflow.yml`. To enable it, copy it to `.github/workflows/ci.yml` and commit it with an account or token that has permission to modify workflows. The workflow builds and smoke-tests both platforms with read-only repository permissions.
