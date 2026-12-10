# Building Koi Path (Android)

The owner builds the game himself from the open Unity Editor (Unity 6000.0.76f1, Windows PC, package
`com.zyerkun.koipath`). Building is not uploading: he uploads the AAB to Play Console himself.

The code behind this page: `Assets/KoiPath/Editor/AndroidBuild.cs`, `BuildOutput.cs`, `LocalAdIds.cs`.

## The three menus

All three are under Tools > KoiPath > Build.

| Menu | What it makes | Use it for |
|---|---|---|
| Android Dev APK | Development build, debug key, Google test ads, dev overlay | Quick tests on a phone |
| Android Release APK (phone test) | The real release game as an .apk, signed with the upload key, real AdMob ids from `ads.local.json`, no dev overlay | `adb install -r` on a phone |
| Android Release AAB | The same release as an app bundle | Upload to Play Console |

## Where files go

Each menu first opens a Save dialog.

- Suggested name: `KoiPath-<version>-vc<versionCode>-dev.apk`, `-release.apk` or `-release.aab`, for example
  `KoiPath-0.1.0-vc4-release.aab`. The name and the folder can be changed.
- First time the folder is `Builds/Android` under the project (`Builds` is gitignored).
- The last folder is remembered per build type (dev APK, release APK, release AAB).
- Cancel builds nothing and changes no setting.
- After a successful build the folder opens in Explorer.
- A failed build shows a dialog. The first red error in the Console says why.

## Release signing

Release builds only (Release APK and Release AAB). The Dev APK uses the debug key.

- The upload keystore is the studio's shared upload key. Its path and alias come from Project Settings > Player >
  Android > Publishing Settings (Custom Keystore). If that is empty, they come from `signing.local.json` at the
  project root (gitignored). Copy `signing.local.example.json` and fill `keystore` and `alias`.
- Unity never saves the two passwords. Type the keystore password and the key password in Publishing Settings once
  per Editor session, or set the environment variables `KOIPATH_KEYSTORE_PASS` and `KOIPATH_KEY_PASS` before
  starting Unity.
- If the passwords are empty, the build stops before building and shows a dialog with a button that opens
  Publishing Settings.
- Values the build filled in from `signing.local.json` or the environment are cleared afterwards, so they never
  reach git.
- Never put the keystore, the passwords or real ids in git, chat or docs. The agent (Claude) never types the
  passwords.

## Before a release build

- `Assets/google-services.json` must exist (download it from Firebase console > Project settings > Your apps; it is
  gitignored). Otherwise the release build stops with a message.
- `ads.local.json` at the project root holds the real AdMob ids (gitignored). Without it the release uses Google
  test ads. The ids are applied automatically before every Android build.
- Only arm64 is built (Play needs 64-bit). `Assets/KoiPath/Editor/ProjectSetup.cs` sets it
  (PlayerSettings.Android.targetArchitectures = ARM64) and its check warns when ARM64 is off.

## Version numbers

- `bundleVersion` (Version in Player Settings) stays 0.1.0 for now.
- `versionCode` (Bundle Version Code in Player Settings > Other Settings) must go up by 1 for every AAB uploaded to
  Play. Code 3 is on Play; the next AAB is code 4 (already set).
- Bump it before each new upload. The file name shows it.

## Installing on a phone

- `adb install -r <file>.apk` keeps the save data.
- Never uninstall to fix an install error: that deletes the player save.
- A phone with a debug-signed build (the Dev APK, or the agent's test APKs) cannot take a Release APK over it, and
  the other way round. Android reports `INSTALL_FAILED_UPDATE_INCOMPATIBLE` (different signature). Installing the
  other kind needs an uninstall first, which deletes the save, so decide on purpose.
- The agent's own phone-test builds use `KoiPath.EditorTools.DeviceTestBuild.BuildBoth`. It is batch only (no
  menu), uses the debug key and always shows Google test ads. It writes `Builds/KoiPath-test-release.apk`,
  `Builds/KoiPath-test-dev.apk` and `Builds/test-build-result.txt`.

## Headless builds

For scripts (batch mode):

```
Unity.exe -batchmode -quit -projectPath <project> -buildTarget Android ^
  -executeMethod KoiPath.EditorTools.AndroidBuild.ReleaseAabBatch ^
  -outputPath <file> -logFile <log>
```

- Other methods: `ReleaseApkBatch` and `DevApkBatch`.
- Without `-outputPath` the suggested name goes in `Builds/Android`.
- Exit code 0 means success, 1 means failure.
- No dialogs appear in batch mode. A problem such as missing passwords is only logged as an error.
- Release batch builds need the same keystore and passwords: use `signing.local.json` and the two environment
  variables.

## Common errors

| Problem | What to do |
|---|---|
| Android Resolver / External Dependency Manager dialog during a build | Auto-resolution prompts are off in `ProjectSettings/GvhProjectSettings.xml` (`PromptBeforeAutoResolution` False). If a dialog still appears, press Cancel or let it finish. Never Force Quit Unity. |
| `Assets/google-services.json` is missing | Download it again from Firebase and put it back in `Assets/`. |
| Passwords forgotten after restarting Unity | Type them again in Publishing Settings. If Unity shows a blocking dialog during a release build, press Cancel, never Force Quit (the passwords exist only in that Editor session). |
| versionCode already used | Play rejects the upload. Raise Bundle Version Code by 1 and build again. |
| Keystore not found | Check the path in Publishing Settings or in `signing.local.json`. |
| `INSTALL_FAILED_UPDATE_INCOMPATIBLE` | Different signing key, see Installing on a phone. Do not uninstall without deciding about the save. |
