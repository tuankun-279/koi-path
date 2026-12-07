Before any task in this repo, read the studio skill `studio-skills-first` (the account skill, or
`tuankun-279/studio-skills/skills/studio-skills-first/SKILL.md` on GitHub) and load the skills it names.

# Game repo rules

This repo started from `unity-mobile-game-template` (Unity 6000.0.76f1, Android first). Rename the namespace
`StudioTemplate` and the asmdefs to the game name on day 1, then edit this file for the game.

## Rules

- **English only** in code, comments, logs, commit messages and docs. Talk to the owner in Vietnamese.
- **PC first.** Every change to the game (code, scenes, prefabs, art import, tests, Android builds) is made on the
  Windows PC. Mac and phone are for showing, testing and Xcode builds.
- **UI in prefabs.** No layout built at runtime; runtime code fills text, toggles objects and listens to buttons.
  Text is TextMeshPro. Colours come from the theme (`ThemeRole` + `GameTheme`), never hard-coded.
- **Texts through `Loc.T(key)`**, English as the fallback.
- **Plans before code.** A new feature or system change gets a short plan and the owner's approval first. A direct
  order approves that part only.
- **Approvals before publishing.** Never publish, roll out, submit a form, or change a store listing, a Play Games
  config or a production service without the owner's yes. Production releases need it every time.
- **Tracking from the first build.** The player-tracking event set (`GameAnalytics.Log`) and the daily-players
  check-in (`Ranks`, endpoint `CheckIn`) ship in build 1. See `templates/new-game-checklist.md`, section 3.
- **No secrets in git.** No keystore, `google-services.json`, service-account key, client secret or filled VALUES
  table. Keep the filled VALUES table (`docs/console-setup/README.md`) outside the repo. Use the placeholders
  (`<PACKAGE_ID>`, `<UGS_PROJECT_ID>`, ...) in docs.
- **Verify, then report.** Compile, run the tests, play in the Editor, and say plainly what was not checked.
- Move or rename assets only with `AssetDatabase.MoveAsset` so GUIDs survive.

## Where things are

| Path | What |
|---|---|
| `Assets/Game/Scripts/Theme` | `Theme`, `GameTheme`, `SystemTheme`, `ThemeRole`, `ThemeSprite` |
| `Assets/Game/Scripts/UI` | `SafeAreaFitter`, `ResponsiveScaler`, `UIRoot`, `UIScreen`, `Tweener` |
| `Assets/Game/Scripts/Localization` | `Loc` (`Loc.T`, `Loc.Register`), `LocText` |
| `Assets/Game/Scripts/Services` | `Haptics`, `AppReview`, `AppUpdates`, `CrashReports`, `GameAnalytics`, `AdsConfig`, `AdsGate`, `RewardedAds`, `CloudSave`, `Ranks` |
| `Assets/Game/Scripts/Data` | `RemoteContent` (manifest and content download, cache, built-in fallback) |
| `Assets/Game/Editor` | `PlayGamesBuildCheck`, `AndroidReleaseFixes`, `AtlasBuilder`, `UIAssetImporter`, `ScreenSizes` |
| `Assets/Game/Tests/Editor` | EditMode tests |
| `Tools/GetGooglePackages.ps1` | Downloads the Firebase packages into `GooglePackages/` |
| `Tools/PlayUpload` | `upload_play.py`: upload an AAB to a Play testing track |
| `Tools/CloudCode` | UGS module `GameRanks`, `deploy.ps1`, board and policy files in `Deploy/` |
| `docs/console-setup` | Play Console, Unity Dashboard, Firebase/AdMob guides, VALUES table, board templates |
| `templates` | New-game checklist, privacy policy, store listing, local Claude settings |
