# Logo design, round 04: brief

Round 04 of the Koi Path logo design. Same rules as round 03: 5 directions, completely different from each other
in the open axes, no shared art, locked parts used exactly.

## Game and look

- **Game:** Koi Path, a calm puzzle. A leader koi with a chain of fry swims straight in the direction of its nose.
- **Look:** Glass Koi, light theme only (the owner dropped dark mode on 2026-12-06).

## Part being designed

Icon-only logo for the top of the Home screen. No letters, no text.

- Home canvas: 1080x1920.
- Logo box: at most 300x240 px, centred near y=285, above the tagline.
- Must read at 96 px (app icon scale).

## Owner decision (2026-12-06)

This decision starts round 04.

- "bỏ ý tưởng về vũ môn đi, dùng ref A bậc thang lưới và cho tôi vài thiết kế logo từ đó"
  Gloss: drop the Dragon Gate idea, use round-03 A Grid Steps as the reference and give me some logo designs from
  it.

The decision is logged in `design/ui/locked.md` as row C1. It is a **reference**, not a locked final.

## What changes in round 04

- The **Dragon Gate is dropped**: no gate and no leap.
- Every variation keeps the **core of round-03 A**: one school (leader koi plus fry, one colour) climbing a
  **staircase zig-zag of right-angle turns over grid cells**.
- The leader may be **exiting the grid edge with its chevron cue**, as a school leaves the board in the game.
- Because the owner chose a reference, the five variations **share that core composition**. They differ in
  **frame, medium, shape, ornament and motion**.
- Round-03 A is shown **beside them for comparison**.

## Earlier rounds

- Rounds 01, 02 and 03 art files must not be reused.

## Locked

- The koi sprites L1-L6 in `design/ui/locked/koi/` (see `design/ui/locked.md`), used byte for byte.
- The Glass Koi palette tokens (`Reference/ui/glass-koi/ui-tokens.css`).

## Open

Frame, medium, shape language, ornament, motion. The staircase-school composition is fixed by C1.

## Deliverables per direction

- `index.html`, 600x600, transparent background.
  - `?bg=1` shows a background.
  - `?still=1` shows a frozen key frame.
- The direction's own art in `assets/`.
- Shots in `round-04/shots`.

## Checks

- `node tools/check-directions.mjs round-04` must print `OK`.
- `node verify-locked.mjs`, run from `design/ui`, must pass.
- Review against the game-ui standards.
- Composite onto the real Unity Home capture.
