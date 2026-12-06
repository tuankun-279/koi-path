# Reference (frozen, read-only)

The Unity port of **Koi Path Puzzle** must match these files. Never edit them; a change needs the owner's yes and a new copy.

| file | what | version / sha256 |
|---|---|---|
| `html5/index.html` | Gameplay spec: rules, generator, solver, adaptive difficulty, save, daily, hints, texts (duck-themed build, art is NOT used) | "lumi-ducks-complete" Dec 3 2026 (artifact P2uP8uoMwYPQDjNRjH7gTo), `977f1d39a3b810e930e4b3c3a47879dc4d4c2c60976743489d26c15566803e3d` |
| `ui/glass-koi/glass-koi-mockup.html` | Visual + feel spec: Glass Koi screens, HUD, motion, mechanics UI, combo, tips (mock level only, its rules are a simplified copy) | L8 in `ui/locked.md`, `a9fe9681ebbd88ad33d5940625061a556d383ff5fa00d11e06ce8a2487df53b2` (artifact YNbJoSDCpGVVXNVwUEJAZN) |
| `ui/glass-koi/ui-tokens.css` | Palette and role tokens (light + dark) -> ThemeRole values | L9 |
| `ui/glass-koi/assets/*.svg`, `ui/koi/*` | Locked art (L1-L7, L10-L47) | sha256 in `ui/locked.md` (C2PA metadata stripped; all 44 SVG hashes verified 2026-12-06) |
| `ui/locked.md`, `ui/ui-parity.md` | Owner lock log and motion/mechanics parity table | copied 2026-12-06 |
| `parity.md` | One row per item to port, with its Unity owner and proof | living checklist |
| `tools/export-golden.js` | `node Reference/tools/export-golden.js Reference/html5/index.html Assets/KoiPath/Tests/Golden` | produced the JSON in `Assets/KoiPath/Tests/Golden` with Node v22.23.5 |

Rule of thumb: **rules and numbers come from `html5/index.html`, look and feel from the Glass Koi mockup.** Where they disagree, `parity.md` "Conflicts" says which wins.

`screens/` holds the Glass Koi reference shots (`<screen>-<theme>-<w>x<h>.jpg`, screens home/play/result/popup, 1080x1920 and 720x1600), taken with Playwright from the mockup (`?bare=1&screen=..&theme=..`, 2.5 s after load). Note: at 2.5 s the play-screen intro can still draw turntables above the popup; compare the popup card itself.
The koi sprites `d2-*.svg` (L1-L6) are also copied into `ui/glass-koi/assets/` because the mockup loads them from there.
