# Parity checklist: HTML5 -> Unity (Koi Path Puzzle)

Sources: **R** = `html5/index.html` (rules), **M** = `ui/glass-koi/glass-koi-mockup.html` (look and feel), **P** = `ui/ui-parity.md`.
A row is done only when its Proof column names a passing test or a screenshot pair. Unity owners use namespace `KoiPath.*`.

## 1. Core rules (pure C#, `KoiPath.Core`)

| id | item | where in R | Unity owner | proof |
|---|---|---|---|---|
| C1 | Board 8 cols x 11 rows, cell index `y*8+x`, dirs 0 up,1 right,2 down,3 left (`DX=[0,1,0,-1]`, `DY=[-1,0,1,0]`) | `GEN` top | `Core.Board` | `Board.cs` constants; `GoldenTests.Build_MatchesReference` |
| C2 | PRNG xorshift32 (`s^=s<<13; s^=s>>>17; s^=s<<5`), value `(s>>>0)%1000003/1000003`, seed `(seed>>>0)||1` | `GEN.rng` | `Core.XorShiftRng` | `Golden/rng.json`; `GoldenTests.Rng_MatchesReference` (passed) |
| C3 | Mirror reflect: kind 0 `d^1`, kind 1 `3-d` | `GEN.reflect` | `Core.Rules` | `solve.json` traces; `GoldenTests.TraceSolveStuckRate_MatchReference` (passed) |
| C4 | Trace from the leader: step; off board = clear; canal cell sets dir (never blocks); mirror reflects; any idle group cell (incl. own body) blocks; >N*4 steps = loop | `GEN.trace` | `Core.Rules.Trace` | `solve.json` traces; `GoldenTests.TraceSolveStuckRate_MatchReference` (passed) |
| C5 | After a group leaves: every mirror on its path flips kind once (`Set` of cells, so a mirror crossed twice flips once) | `GEN.flipsOf`, `apply` | `Core.Rules.Apply` | `solve.json` after; `GoldenTests.TraceSolveStuckRate_MatchReference` (passed) |
| C6 | DFS solver, key `alive.join('')+mk.join('')`, budget 20000 in make, 40000 for hints; order records `{i, water, mir}` | `GEN.solve` | `Core.Solver` | `solve.json`; `GoldenTests.TraceSolveStuckRate_MatchReference` (passed) |
| C7 | stuckRate: 48 random runs with `rng(seed+t)` | `GEN.stuckRate` | `Core.Generator` | `solve.json` stuckRate; `GoldenTests.TraceSolveStuckRate_MatchReference` (passed) |
| C8 | build(): canals (len 3-5, bend 60% when d>=3), mirrors, groups spread by 3-row bands, best exit dir prefers mirrors x2 + canal +1 + R()*0.5 | `GEN.build` | `Core.Generator` | `build.json` + `sort3.json`; `GoldenTests.Build_MatchesReference`, `GoldenTests.Sort3_MatchesV8` (passed; `V8Sort.cs` ports CountAndMakeRun + BinaryInsertionSort) |
| C9 | recipe(d, kind) incl. tutorials t1..t3 | `GEN.recipe` | `Core.Recipe` | `recipe.json`; `GoldenTests.Recipe_MatchesReference` (passed) |
| C10 | make(seed,d,kind): up to 400 tries, `rng(seed*1009+t*7919+17)`, bandsOk (main only), solvable, no loop, minW/minM, stuck rate in [lo,hi] else best error | `GEN.make` | `Core.Generator` | `levels.json`; `GoldenTests.Make_MatchesReference` x52 (passed) |
| C11 | Level seed `n*131+7`; daily seed `yyyymmdd` (local date) at d=5 | `getLevel`, `dailyLevel` | `Core.Levels` | `levels.json` (main + 5 dailies); `GoldenTests.Make_MatchesReference`, `GameFlowTests.DailyBoard_IsTodaysGolden_AndWinCountsTheStreak` (passed) |
| C12 | Chapter = 20 levels; RHYTHM `[0,1,1,2,-1,1,2,2,3,-1,1,2,3,3,-2,2,3,3,4,3]`; levels 1-3 tutorials; tag rest (<0) / hard (idx 19 or off>=4) | `levelMeta` | `Core.Levels` | `adaptive.json` meta_cases; `GoldenTests.LevelMetaAndAdaptive_MatchReference` (passed) |
| C13 | Difficulty `d = clamp(round(r + off*0.7), 0, 10)`; tiers Dễ/Vừa/Khá khó/Khó/Rất khó by `floor(d/2.2)`; skill10 `round(r/9*10)` | `levelD`, `tierOf` | `Core.Adaptive` | `adaptive.json`; `GoldenTests.LevelMetaAndAdaptive_MatchReference` (passed) |
| C14 | Rating r starts 1.5, clamp [0,9]. Win: +0.35 (no life lost) / +0.15 (1 lost) / 0; lossRow=0; winRow++. Lose (main only): -0.4, and -0.4 more from the 2nd loss in a row; winRow=0 | `win`, `lose` | `Core.Adaptive` | `adaptive.json` sessions; `GoldenTests.AdaptiveSessions_MatchReference` (passed) |
| C15 | Level cache: generated level stored in save, keep newest 200; next level pre-generated 300 ms after win | `getLevel`, `win` | `Core.Levels` + `Game.LevelPrefetch` | cache in `Core/Progression.GetLevel` (newest 200), prefetch 300 ms in `GameFlow`; `GameFlowTests.CleanWin_GivesStarsRatingLotusAndPrefetch` (passed) |
| C16 | Group colouring: neighbours never same/look-alike colour, greedy by neighbour count, use-count penalty | `colourFamilies` | `Core.GroupColours` | `Core/GroupColours.cs`; `GoldenTests.GroupColours_NeighboursNeverShareAColour` (passed). Look-alike pairs for the 7 koi colours are a proposal waiting for the owner (see section 8). |

## 2. Game flow (`KoiPath.Game`, state machine, no visuals)

| id | item | where | proof |
|---|---|---|---|
| G1 | 3 lives (pearls) per attempt; blocked tap = -1 life, combo reset, blocked cell flash; 0 lives = lose after 650 ms | R `tap`, M `blocked` | `GameFlowTests.BlockedTaps_CostPearls_ThenLoseAfter650ms_AndLowerTheRating` (passed) |
| G2 | Taps allowed while other groups swim; undo / restart / pause wait until all swims end | P rules, M `tapGroup` | `GameFlowTests.TapsAreAllowedWhileOtherSchoolsSwim_PauseWaits`, `GameFlowTests.Undo_CostsAPearl_WaitsForSwims_AndRestoresTurntables` (passed) |
| G3 | Combo "Liên hoàn": +1 if this successful tap is < 1.5 s after the previous successful tap (tap to tap), else 1; best combo shown on win | R `tap`, M `tapGroup` | `GameFlowTests.Combo_IsTapToTap1point5s_AndABlockedTapResetsIt`, `CleanWin_GivesStarsRatingLotusAndPrefetch` (passed) |
| G4 | Stuck check after each tap: groups left but none can leave -> stuck sheet after 900 ms (Undo -1 life if lives>1, Retry, Hint) | R `stuck` | `GameFlowTests.StuckSheet_After900ms_WhenNoSchoolCanLeave` (passed) |
| G5 | Undo: pops last tap, restores alive + mirror kinds; see X1 for cost | R `undo` | `GameFlowTests.Undo_CostsAPearl_WaitsForSwims_AndRestoresTurntables`, `FreeUndoPolicy_IsOneSwitch` (passed; X1 switch = `RulesPolicy.UndoCostsLife`) |
| G6 | Hint: real solver first move, ring on that group; -1 hint (free on level 1 and 3rd retry); "board stuck, undo" toast if unsolvable | R `showHint` | `GameFlowTests.Hint_SpendsOne_AndNoHintsSheetOffersTheDaily`, `TutorialLevel1_ShowsAFreeHintAfter400ms`, `ThirdTry_GivesAFreeHint` (passed) |
| G7 | Hint sources: start 3; win streak 3 and 5 +1; daily first clear +1; chapter end (n%20==0 first time) +3 (CHAPTER_GIFT_HINTS); 3rd retry of a main level = 1 free hint shown | R `win`,`retry`, M const | `GameFlowTests.ThirdTry_GivesAFreeHint`, `ChapterEnd_GivesThreeHintsOnce`, `Daily_StreakFreezeAndHistory`; `GoldenTests.AdaptiveSessions_MatchReference` (passed) |
| G8 | No-hints sheet lists the 4 ways to earn hints (+ daily button if open) | R `noHints` | state part only: `NoHints` event with `DailyOpen`/`DailyButton`, `GameFlowTests.Hint_SpendsOne_AndNoHintsSheetOffersTheDaily` (passed); the sheet UI is still to do |
| G9 | Win: stars = lives left; save best; lvl = max(lvl,n+1); rewards list; next-tier text; rest-level text | R `win` | `GameFlowTests.CleanWin_GivesStarsRatingLotusAndPrefetch`, `WinCard_Comes1point6sAfterTheLastTap_WhenSwimsAreSlow` (passed); result texts are UI, still to do |
| G10 | Daily: streak, freeze (+1 per 7-day streak, max 2), missed days use freezes, history 30 days | R `checkStreak`, `win` | `GameFlowTests.Daily_StreakFreezeAndHistory`, `DailyBoard_IsTodaysGolden_AndWinCountsTheStreak` (passed) |
| G11 | Save: key/version, fields `v,lvl,stars,r,lossRow,winRow,hints,cache,daily{done,streak,freeze,seen,hist,frz},dailyLv,sound,vib,motion,nests,tips,tries` -> `SafeFileStore` DTO v1 | R `fresh` | `GameFlowTests.Save_RoundTripsWithReferenceFieldNames` (passed; `SaveCodec` + `SaveStore` on `SafeFileStore`, new field `lotus`) |
| G12 | Settings: sound, vibration, motion (reduced motion = instant transitions), difficulty meter `tier · skill10/10`, reset progress (confirm) | R `settings` | state part only: `GameFlow.SetSound`/`SetVibration`/`SetMotion`/`TierKey`/`Skill10`/`ResetProgress`, `GameFlowTests.ResetProgress_StartsFresh` (passed); the settings UI is still to do |
| G13 | Pause sheet: continue / retry / settings / home | R `pause` | state part only: `Paused` event, `GameFlowTests.TapsAreAllowedWhileOtherSchoolsSwim_PauseWaits` (passed); the pause sheet UI is still to do |
| G14 | Haptics: blocked 40 ms, lose 60-60-60, vib toggle-on 30 ms | R `buzz` | `Timing.HapticBlocked`/`HapticLose`/`HapticVibOn`, checked in `GameFlowTests.BlockedTaps_CostPearls_ThenLoseAfter650ms_AndLowerTheRating` (passed); the device vibration call is still to do |

## 3. Screens (UI prefabs, Glass Koi look). Screenshot pairs at 1080x1920 and 720x1600.

| id | screen | layout from | content from | proof |
|---|---|---|---|---|
| S1 | Home: logo, chips (stars, golden lotus, streak), tank with koi, chapter strip (48/44 px, gift box +3 hints), Play button, bottom sheet (daily, collection, settings...) | M `#home` | R `drawHome` | |
| S2 | Play: level chip (level + chapter), pause, groups-left chip, pearl lives chip, board in glass rim, tools Undo / Hint (counter) / Restart | M `#play` | R play | |
| S3 | Result (win): lotus hero, "Tuyệt vời!", pearls kept, reward card (golden lotus, hint rewards), Next / Replay / Home | M `#result` | R `win` | |
| S4 | Out of lives popup | M modal 'lives' | R `lose` (see X2) | |
| S5 | Stuck sheet, no-hints sheet, pause sheet, settings, reset confirm | M modal style | R | |
| S6 | Daily screen: streak number, 7-day strip (done / today / freeze), play button | M style (no locked layout) | R `drawDaily` | |
| S7 | Level transition = M2 koi current with banner "Màn N / Chương" (+ tag: tutorial / rest / tier) | P M2 | R `goLevel` texts | |
| S8 | First-time tips: tile tip 1.5 s, canal tip 5.2 s, 3.2 s each; tap tile/canal shows it again; tutorial texts t1..t4 rewritten for koi (X6) | M `tipAt` | R `TIPS` | |

## 4. Board visuals and motion

| id | item | from | proof |
|---|---|---|---|
| V1 | Koi leader + fry chain per group, tinted by group colour, small same-colour nose tip shows direction, NO numbers/badges | M, L1-L7 | |
| V2 | Faint grid, no coloured lane or glow under fish | M | |
| V3 | Swim: speed from M `swimOut` (T0 = cost/17 + 0.12 s, ease `p^1.35`), canal cells cost 0.42 (visual only), bubbles every 70 ms, splash at exit | M | |
| V4 | Turntable (g5-turntable + g5-turn-arrows + g4-blade), flips 90° when the school passes it (520 ms pop); hold on a group = ghost of next blade + ↻ on tiles on its path | M, P | |
| V5 | Canal "Dòng chảy": glass canal, chevrons, pulsing exit arrow g5-canal-exit (1.4 s sine); swim line follows the flow | M, P | |
| V6 | Motion M1-M6 with durations/easings from `ui/ui-parity.md` (M5 combo pop: 1.1 s, rises 150 px; trigger is the 1.5 s rule, not "5 s") | P | |
| V7 | Hint ring on the hinted group | M `showHint` | |
| V8 | Dark/light tokens -> ThemeRole | `ui-tokens.css` | |

## 5. Services

| id | item | proof |
|---|---|---|
| A1 | Firebase (google-services.json placed by owner), Analytics events (names to be defined, R has none) | |
| A2 | UMP consent before ads | |
| A3 | Interstitial `level_clear_interstitial` only after the first clear of a main level; never after daily, out-of-lives retry, replay, tutorials, or during transition/chapter card | |
| A4 | Remote Config defaults = the 6 ad keys in remote-config-v1.json (ads off) | |

## 6. JS -> C# traps found in R

- `dirs.sort(() => R() - .5)` in `build()`: a random comparator. Output and the number of `R()` calls depend on V8's TimSort path for arrays < 64 (CountAndMakeRun, which reverses a strictly descending first run, then BinaryInsertionSort). Port that path exactly for this call; `sort3.json` pins it (output + number of `R()` calls) and `build.json` catches drift.
- `Math.round(r + off*0.7)` hits .5 often (r starts 1.5): use `JsMath.Round`, never `Math.Round`.
- `[...new Set(cells)]` keeps first-seen order; `seen` key is string concat of alive flags + mirror kinds (kinds can be -1, so "-1" appears in the key).
- `Int8Array`/`Int16Array` wrap: values stay small, use `sbyte`/`short` or `int` consistently.
- Doubles everywhere in rating and stuck rate (`r` sums of 0.35, 0.15, 0.4): use `double`.
- `colourFamilies` sorts with `Array.sort` (stable): use `StableSort`.
- Daily/day keys use local time (`new Date()`), freeze math uses noon-anchored day numbers.

## 7. Conflicts between R and M (default chosen; owner can change)

| id | R (rules build) | M (Glass Koi) | default for Unity |
|---|---|---|---|
| X1 | Undo costs 1 life, needs lives > 1 | Undo free | **R** (rules come from R) — ask owner |
| X2 | Out of lives: free retry (same board), lose lowers difficulty | Popup "wait for lives or watch an ad", Ad / Friends buttons | **R** behaviour in M's popup look; no rewarded ad, no lives timer (build 1 is interstitial only) — ask owner |
| X3 | Map screen + "Bản đồ" buttons | no map | **No map** (owner: no level-select). Map buttons become Home |
| X4 | Board 8x11 | mock level 9x12, frame 900x1200 | **8x11** rules; cell size fits the frame (scale 100 px cells into the rim) |
| X5 | 8-colour duck palette + look-alike pairs + shape symbols | 7 `--group-*` colours, no symbols | **M colours**, R algorithm; look-alike pairs to define for the 7 koi colours; no symbols (no badges rule) |
| X6 | Duck texts (vịt, bụi cỏ, kênh nước, tổ sen, quác) | Koi texts (cá, ô xoay, dòng chảy) | **Koi texts**: every duck string rewritten with M wording |
| X7 | STEP 0.3 s per cell | ~17 cells/s curve | **M** speed (owner OK'd faster swim) |
| X8 | Win reward art: lotus + stars | Golden lotus "Sen vàng", pearls are lives only | **M** |

## 8. Port notes (Unity, 2026-12-06)

- Status: steps 1-3 done on branch `port/unity` (Unity project, `KoiPath.Core`, `KoiPath.Game` state machine). EditMode 169/169 passed in Unity 6000.0.76f1 on the PC. Screens, board view, motion and services are not started.
- Golden JSON doubles are read with an exact parser (`Tests/Editor/ExactDouble.cs`) because Mono's `double.Parse` can be one ulp off (seen on `rng.json` seed 2 value 45). The vectors are unchanged.
- Known difference (safety only): the stuck sheet and the win card check the board again when their timer fires, so an undo inside the delay never shows a stale sheet. The reference fires them without a second check.
- Known difference: first-time tips (tile, canal) are marked as seen when they actually show, not when the board starts, so a fast retry does not lose them.
- Owner rule applied: a blocked tap resets the combo (the reference keeps it).
- Waiting for the owner: X1 and X2 (reference rules used, switch in `Game/RulesPolicy.cs`); X5 look-alike pairs for the koi palette, proposal in `Core/GroupColours.cs`: amber/red-orange, pink/red-orange, pink/violet, mint/blue, blue/violet, blue/slate; golden lotus reward given +1 on the first clear of a main level only (not on replays, not for the daily) in `Core/Progression.cs`.

## 9. Owner decisions after the port (2026-12-07)

| # | Decision (owner's words) | Change from R | Where |
|---|---|---|---|
| O1 | "bỏ phần đó đi vì độ khó chỉ thuộc về tầng logic không đưa ra cho người chơi biết": difficulty is logic only and never shown | Removed the Settings difficulty meter (G12), the "rest / hard level" tag on the level chip, the win-card lines "next pond is harder / easier / a rest level" and the lose-card line "the next ponds will be a little easier". The adaptive rules (C13) are unchanged and still pass the golden tests | `SettingsPanel`, `PlayHud`, `ResultView`, `PlayModals`, `GameTextTests.NoTextShowsDifficulty` |
| O2 | "thêm chế độ ngôn ngữ EN nữa": English as a second language | R is Vietnamese only. English is the source text of every key; the phone's language picks the default (Vietnamese -> vi, anything else -> en); Settings has a Language row (Tiếng Việt / English) and the choice is kept. Singular English forms for counts of 1 | `Loc`, `GameText`, `SettingsPanel`, `GameTextTests.EveryText_HasEnglishAndVietnamese` |
| O3 | "chưa đi nước tiếp theo đã bấm được hint thứ 2 rồi, phải để người chơi đi nước tiếp rồi mới cho bấm hint tiếp"; the hint was also not clear enough | R let the player spend a second hint on the same board. Now, while a hint is showing, the Hint button is off and dimmed and nothing is spent; any successful move or an undo ends the hint (restart starts a fresh board). The hint is stronger: the school's cells glow pale gold and pulse, its swim line glows, the turntables on its path show their preview, and a finger taps the leader until the move | `GameFlow.CanHint`, `PlaySession.ClearHint`, `BoardView.DrawHint`, `PlayHud`, `GameFlowTests.Hint_WaitsForAMove_BeforeTheNextOne`, `GameFlowTests.Hint_EndsOnUndo` |
| O4 | "khi bấm vào dòng nước hoặc xoay thì hiện ra dòng chữ và nó che mất màn hình ... làm một cái nút để có thể tắt đi trong setting" | R showed each mechanic tip once by itself and again on every tap of a turntable or current, in a bubble next to the cell. Now: each tip shows by itself only the first 2 times; a plain tap shows nothing and holding the cell for 0.5 s shows it; the bubble sits above the board with a thin pointer line to the cell, closes on any tap and after 2.5 s. New Settings switch "In-game tips" / "Hướng dẫn trong màn" (on by default): off hides all tip bubbles and the tutorial cards (and the level 1 auto hint) on tutorial levels already finished | `GameFlow.HoldCell`, `GameFlow.SetTips`, `SaveData.TipsOn`, `Timing.TipAutoShows`, `PlayHud.ShowTip`, `SettingsPanel`, `GameFlowTests.MechanicTips_ShowTwice_ThenOnHoldOnly`, `GameFlowTests.TipsOff_HidesTipsAndFinishedTutorialCards` |
| O5 | "ngày phải giữ nguyên từ t2 - CN và có dấu tích đánh hiện đã xong": the streak strip is a fixed week | R showed seven days around today (four before, two after) with "Today" in place of its weekday. Now the strip is the local calendar week Monday to Sunday (T2..CN / Mon..Sun), always in that order and always with weekday labels; cleared days are filled teal with a white tick, streak-saver days show the saver, today has an orange ring (filled too once cleared), missed and future days are empty glass circles. The week rolls over on Monday | `DailyStreak.WeekStart`, `DailyStreak.Mark`, `DailyWeek`, `GameFlowTests.StreakWeek_StartsOnMonday_AndRollsOverAfterSunday`, `GameFlowTests.StreakWeek_MarksDoneSavedAndEmptyDays` |
