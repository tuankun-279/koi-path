# Tutorial plan: words to hands (PLAN ONLY, no visual change yet)

Status: waiting for the owner. Source rules: `game-ui` FTUE (`references/ftue.md`): hand or ring first, zero text
inside the level, colour is never the only signal, one idea per early level, no interstitial in levels 1-5.

## What exists today

| Card (key) | Where / when | Text now | Can a picture replace it? |
|---|---|---|---|
| `t1` (`Tut1`) | Level 1, bottom card (`PlayHud.TutorialText`); auto hint after 0.4 s (`Timing.TutorialAutoHint`) | "Tap a school of koi: the leader swims straight... blocked tap costs 1 pearl" | Yes, mostly. The hint hand (`BoardView.HintHand`) and glow already exist: keep the auto hint as the whole lesson, hand taps the leader, school swims out. "Blocked costs a pearl" is shown by the pearl pulse when it happens (no words). |
| `t2` (`Tut2`) | Level 2, turntable | "A turntable turns koi 90 degrees... order matters" | Yes. Ring on the turntable, one looping 90 degree turn of a ghost koi, hand taps the school that goes through it. |
| `t3` (`Tut3`) | Level 3, current | "Current carries koi to the arrow" | Yes. Ring on the current, a ghost koi slides along the water to the arrow. |
| `t4` (`Tut4`) | Level 4, first level that can get stuck | "You can get stuck... use Undo or Hint" | Partly. Pulse the Undo and Hint buttons with a ring (no text); the first real stuck state already opens the stuck modal. |
| `tile`, `canal` tips | Bubble on the first turntable/current cell, shown up to `Timing.TipAutoShows` times | Short sentences | Redundant once t2/t3 are picture-only; keep only as a silent ring pulse. |
| Floats `Blocked` / `Loop`, toasts, combo pill | In level | Words | Blocked/Loop: a shake plus a red ring on the blocker (no words). Combo number is a number: allowed. |

Result, stuck, no-hints and settings screens keep their text (menus are allowed words, all through `Loc.T`).

## Proposed behaviour (after approval)

1. Every card gets a visible target (hand or ring) and moves on by itself when the player does the step (event
   `tutorial_step` `done`, already sent on the first move; `shown` is sent when the card appears).
2. Dim everything except the target for the first move of levels 1-3.
3. Level 1 cannot be failed: no pearl loss on a blocked tap.
4. Shape marks on pieces that differ only by colour (colour-blind check, grayscale test).
5. Remote-config the timings (auto hint delay, number of tip showings).

## What the owner must approve visually (game-ui: 5 directions per round)

One round, exactly 5 directions that differ completely, no art shared between them. Cheap mockups first (HTML or
procedural, not final art). Direction ideas for the hand/ring language:

1. Finger hand + soft gold ring (closest to today's hint hand).
2. Ghost koi performing the move (the animal shows the route), no hand.
3. Dim-and-spotlight (everything dark except the target) with a pulsing dot.
4. Arrow trail drawn on the water from the leader to the exit.
5. Comic-style two-frame loop (before and after) on the target only.

Parts to approve: hand/ring look, ghost koi look, dim strength, the Undo/Hint pulse, the blocked shake. Anything the
owner locks is reused as the exact file, never redrawn (`lock.md`). Final art only after a pick
(`chatgpt-art-pipeline`); the mockups and the final check (`audit-ui.mjs`: no text node on the board except numbers;
watch level 1 on a phone with sound off) are done on the PC.

## Open questions for the owner

- Zero words in levels 1-3 really, or keep a one-line label under the hand?
- Keep the two floating words `Blocked` and `Loop` or replace with shake and ring?
- `feature_unlocked`: the game shows every feature from the start (no staged reveal), so there is nothing to send
  yet. Do you want helpers, daily and streak revealed one per level from level 6 (FTUE section 2)? That is a GDD
  change; plan first.
