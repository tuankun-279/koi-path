# Glass Koi UI parity (for the HTML5 game and the Unity port)

Source: final/glass-koi/index.html (screens locked as L8 in locked.md; transitions and mechanics UI locked 2026-12-05).

## Motion
| id | trigger | what happens | duration / easing |
|---|---|---|---|
| M1 Ripple wipe | Play, Replay, Home, Quit buttons; win -> result | water circle grows from the tapped point (clip circle 0 -> 2250px), 2 ripple rings, 9 bubbles rise; switch screen; overlay fades; new screen rises 40px + fades in | grow 430ms cubic-bezier(.55,0,.75,.2); fade 300ms ease-out; enter 420ms cubic-bezier(.22,.8,.3,1) |
| M2 Koi current (next level) | "Next level" on result | 6 koi schools (leader + 2 fry) swim bottom -> top with a sine sway; a wavy tide rises behind them and covers the screen; banner "Level N / Chapter" + 3 pearls pops; tide drains upward revealing the new board | fish 900ms linear; tide in 640ms delay 330ms cubic-bezier(.45,0,.4,1); banner pop 360ms cubic-bezier(.3,1.4,.5,1), hold 440ms; tide out 560ms ease-in; total ~2.3s |
| M3 Board intro | entering play, restart, after M2 | cells fade/scale in diagonally (22ms per diagonal step), turntables spin in (-180deg, pop), canal fades, each school pops in with a ripple at its head (85ms per school, 55ms per fish), HUD drops in from top, tool bar rises | cells 320ms; turntables 520ms delay 260ms+90ms each; fish 420ms pop from 380ms; HUD 420ms; swim lines fade in at 900ms |
| M4 Clear sweep | last school leaves the board | diagonal light band sweeps the board, inner glow pulse, HUD pearls pulse, 10 bubbles, then M1 from the board centre to result | sweep 620ms cubic-bezier(.4,0,.2,1); glow 700ms; then M1 |
| M5 Combo pop | 2+ clears within 5s | small pill "Liên hoàn xN" at the exit point, rises 150px and fades | 1.1s cubic-bezier(.22,.8,.3,1) |
| M6 Life lost | blocked tap | pearl bounces, shrinks and sinks, 3 sparkles; board shake + red vignette | pearl 700ms; shake 500ms |

Reduced motion: every transition becomes an instant screen switch.

## Rules carried with the lock
- No numbers or order badges on fish groups.
- Taps allowed while other schools are swimming; undo / restart / pause wait until all swims end.

## Mechanics (locked 2026-12-05)
- Canal ("Dòng chảy"): entering a canal cell takes the flow direction; never blocks; swim line follows the flow; pulsing exit arrow on the cell after the canal end (g5-canal-exit, 1.4s sine); fish move about 2.4x faster inside the canal (animation only, rule unchanged).
- Rotating tile: g5-turntable disc + g5-turn-arrows on the two turning corners + g4-blade; flips 90deg after each school passes (520ms pop); while a school is pressed, tiles on its path show the next blade as a faint ghost and a ↻ badge.
- Tips: first board shows the tile tip at 1.5s and the canal tip at 5.2s (3.2s each); tapping a tile or the canal shows its tip again.
- Hint uses a DFS solver, never a dead-end move.
- Combo (Liên hoàn): +1 when a successful tap comes within 1.5 s of the previous successful tap; a blocked tap resets it (owner, 2026-12-05).

## Rewards (2026-12-05)
- Chapter strip (home): chapter label 48px Baloo 2 800, count 44px, strip 900x120. Gift = g5-gift-hints.svg 112px + badge "+3 [hint icon]" (primary bg, on-primary text, same as the hint-button counter). Chapter clear adds CHAPTER_GIFT_HINTS=3 to the hint counter.
- Win reward + collection currency = golden lotus "Sen vàng" (g5-lotus.svg 190px hero bob 3.4s / pop 0.9s, 150px on the reward card; g5-ic-lotus.svg 54px accent in the home chip). Never use a pearl for rewards: pearls are lives only.
