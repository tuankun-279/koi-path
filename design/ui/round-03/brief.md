# Logo design, round 03: brief

Round 03 of the Koi Path logo design. Rules from the game-ui skill: 5 directions, completely different from each
other, no shared art, locked parts used exactly.

## Game and look

- **Game:** Koi Path, a calm puzzle. A leader koi with a chain of fry swims straight in the direction of its nose.
- **Look:** Glass Koi, light theme only (the owner dropped dark mode on 2026-12-06).

## Part being designed

Icon-only logo for the top of the Home screen. No letters, no text.

- Home canvas: 1080x1920.
- Logo box: at most 300x240 px, centred near y=285, above the tagline.
- Must read at 96 px (app icon scale).

## Owner words (2026-12-06)

- "logo thiết kế chỉ hình không chữ"
  Gloss: the logo is image only, no text.
- "dùng /game-ui cho logo nào rõ hình cá trong game và kiểu cho cá nhảy vượt vũ môn"
  Gloss: use /game-ui; the fish must clearly be the in-game koi; theme: the carp leaping over the Dragon Gate.
- "có thể nào thể hiện rõ hơn việc game là puzzle arrow không bằng cách vẽ đàn cá đi theo đàn zic zac không"
  Gloss: show more clearly that the game is an arrow-path puzzle by drawing the school of fish travelling together
  along a zig-zag. This feedback starts round 03.

## What changes in round 03

- Each direction shows **one school**: a leader koi plus 3 to 5 fry, all in one colour.
- The school travels along a **zig-zag path with right-angle turns**.
- The **Dragon Gate leap from round 02 stays**, at the end of the path.
- The zig-zag must **not read as a letter** (for example Z, N, S or W) at 96 px.

## Earlier rounds

- Round 01 was 5 quick sketches with no locked fish. Its art must not be reused.
- Round 02 is **not picked yet**. It stays visible for comparison. Its art must not be reused either.

## Locked

- The koi sprites L1-L6 in `design/ui/locked/koi/` (see `design/ui/locked.md`), used byte for byte.
- The Glass Koi palette tokens (`Reference/ui/glass-koi/ui-tokens.css`).

## Open

Composition, path, gate and water art, medium, shape language, ornament, motion.

## Deliverables per direction

- `index.html`, 600x600, transparent background.
  - `?bg=1` shows a background.
  - `?still=1` shows a frozen key frame.
- The direction's own art in `assets/`.
- Shots in `round-03/shots`.

## Checks

- `node tools/check-directions.mjs round-03` must print `OK`.
- Review against the game-ui standards.
- Composite onto the real Unity Home capture.
