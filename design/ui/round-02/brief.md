# Logo design, round 02: brief

Round 02 of the Koi Path logo design. Rules from the game-ui skill: 5 directions, completely different from each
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

## Round 01

Round 01 was 5 quick sketches with no locked fish. It got feedback from the owner. Its art must not be reused.

## Locked

- The koi sprites L1-L6 in `design/ui/locked/koi/` (see `design/ui/locked.md`), used byte for byte.
- The Glass Koi palette tokens (`Reference/ui/glass-koi/ui-tokens.css`).

## Open

Composition, gate and water art, medium, shape language, ornament, motion.

## Deliverables per direction

- `index.html`, 600x600, transparent background.
  - `?bg=1` shows a background.
  - `?still=1` shows a frozen key frame.
- The direction's own art in `assets/`.
- Shots in `round-02/shots`.

## Checks

- `node tools/check-directions.mjs round-02` must print `OK`.
- Review against the game-ui standards.
- Composite onto the real Unity Home capture.
