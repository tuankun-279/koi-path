// Renders the locked Glass Koi SVGs (Reference/ui/glass-koi/assets) and the CSS-drawn pieces of the mockup to PNG
// sprites under Assets/KoiPath/Art/UI,
// using the Edge browser that ships with Windows in headless mode (nothing to install).
// Run from the repo root:  node Tools/Art/rasterize-svg.js
// Rerun after any change to the reference SVGs; then in Unity run Tools/KoiPath/Build Atlases.
'use strict';
const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');

const ROOT = path.resolve(__dirname, '..', '..');
const SRC = path.join(ROOT, 'Reference', 'ui', 'glass-koi', 'assets');
const OUT = path.join(ROOT, 'Assets', 'KoiPath', 'Art', 'UI');
const EDGE = [
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
  'C:/Program Files/Microsoft/Edge/Application/msedge.exe',
].find(p => fs.existsSync(p));
if (!EDGE) { console.error('Microsoft Edge not found'); process.exit(1); }

// [source svg (or inline:<name>), output folder, output name, scale of the viewBox]
// Scale is picked so the largest size the mockup shows the sprite at (on the 1080 x 1920 canvas) is not upscaled.
const JOBS = [
  // Board: koi pieces (body and tail are white, tinted by the school colour; details are drawn on top untinted)
  ['d2-koi-body.svg', 'Board', 'koi_body', 2],
  ['d2-koi-body-detail.svg', 'Board', 'koi_body_detail', 2],
  ['d2-koi-tail.svg', 'Board', 'koi_tail', 2],
  ['d2-koi-tail-detail.svg', 'Board', 'koi_tail_detail', 2],
  ['d2-fry.svg', 'Board', 'fry_body', 2],
  ['d2-fry-detail.svg', 'Board', 'fry_body_detail', 2],
  ['inline:cue_outline', 'Board', 'koi_cue_outline', 3],
  ['inline:cue_fill', 'Board', 'koi_cue_fill', 3],
  // Board: tiles
  ['g5-turntable.svg', 'Board', 'turntable', 2],
  ['g5-turn-arrows.svg', 'Board', 'turn_arrows', 2],
  ['g4-blade.svg', 'Board', 'blade', 2],
  ['g4-canal-chevron.svg', 'Board', 'canal_chevron', 2],
  ['g4-canal-ring.svg', 'Board', 'canal_ring', 2],
  ['g5-canal-exit.svg', 'Board', 'canal_exit', 2],
  // Effects
  ['g4-bubble.svg', 'Fx', 'bubble', 2],
  ['g4-drop.svg', 'Fx', 'drop', 2],
  ['g4-burst.svg', 'Fx', 'burst', 0.85],
  // Pearls (lives), lotus (win reward), chapter gift
  ['g4-life-pearl.svg', 'Common', 'life_pearl', 1.28],
  ['g4-pearl-socket.svg', 'Common', 'pearl_socket', 1.28],
  ['g4-pearl.svg', 'Common', 'pearl', 1.28],
  ['g5-lotus.svg', 'Common', 'lotus', 2],
  ['g5-gift-hints.svg', 'Common', 'gift_hints', 2],
  // Tank decoration (large, not packed into the atlas)
  ['g4-caustics.svg', 'Backgrounds', 'caustics', 1],
  ['g4-light-rays.svg', 'Backgrounds', 'light_rays', 1],
  ['g4-moss.svg', 'Backgrounds', 'moss', 2],
  ['g4-pebbles-a.svg', 'Backgrounds', 'pebbles_a', 2],
  ['g4-pebbles-b.svg', 'Backgrounds', 'pebbles_b', 2],
];
// Soft drop shadows of the koi pieces (mockup: drop-shadow 0 8px 6px fish-shadow): black silhouettes, blurred,
// with a margin so the blur is not cut. Tinted by FishShadow in Unity.
JOBS.push(['d2-koi-body.svg', 'Board', 'koi_body_shadow', 2, { shadow: 20 }]);
JOBS.push(['d2-koi-tail.svg', 'Board', 'koi_tail_shadow', 2, { shadow: 20 }]);
JOBS.push(['d2-fry.svg', 'Board', 'fry_body_shadow', 2, { shadow: 16 }]);

// Pieces the mockup draws with CSS (gradients, borders, inset shadows), rendered as white sprites to tint.
// [html:<markup>, folder, name, scale, { w, h }]. 9-slice sprites are rendered at scale 1 so their borders are canvas px.
const HTML = [
  // Board tile (.tiles i): 86 px, radius 28, 150deg gradient tile-a -> tile-b (b/a alpha ~0.38), 1.5 px tile-line border
  ['<div style="width:86px;height:86px;border-radius:28px;background:linear-gradient(150deg,#fff,rgba(255,255,255,.38))"></div>', 'Board', 'tile', 2, { w: 86, h: 86 }],
  ['<div style="box-sizing:border-box;width:86px;height:86px;border-radius:28px;border:1.5px solid #fff"></div>', 'Board', 'tile_line', 2, { w: 86, h: 86 }],
  // School glow (.glow): radial, full at the centre, gone at 68 %
  ['<div style="width:168px;height:168px;border-radius:50%;background:radial-gradient(circle,#fff 0%,rgba(255,255,255,0) 68%)"></div>', 'Board', 'glow', 1.5, { w: 168, h: 168 }],
  // Turntable tube shade (.mirror::before)
  ['<div style="width:92px;height:92px;border-radius:50%;background:radial-gradient(circle,#fff,rgba(255,255,255,0) 72%)"></div>', 'Board', 'tube', 2, { w: 92, h: 92 }],
  // Plain disc and ripple ring (.ring: 6 px stroke on 160 px)
  ['<div style="width:64px;height:64px;border-radius:50%;background:#fff"></div>', 'Common', 'circle', 2, { w: 64, h: 64 }],
  ['<div style="box-sizing:border-box;width:160px;height:160px;border-radius:50%;border:6px solid #fff"></div>', 'Fx', 'ring', 1.5, { w: 160, h: 160 }],
  // Swirl (.swirl): ring with the top and left quarters open
  ['<div style="box-sizing:border-box;width:150px;height:150px;border-radius:50%;border:8px solid #fff;border-top-color:transparent;border-left-color:transparent"></div>', 'Fx', 'swirl', 1.5, { w: 150, h: 150 }],
  // Turn badge glyph (the mockup uses the text arrow U+21BB)
  ['<svg xmlns="http://www.w3.org/2000/svg" width="40" height="40" viewBox="0 0 40 40"><path d="M29.5 12.5 A12 12 0 1 0 32 22" fill="none" stroke="#fff" stroke-width="4.2" stroke-linecap="round"/><path d="M31.5 5.5 L30.5 14 L22.5 12" fill="none" stroke="#fff" stroke-width="4.2" stroke-linecap="round" stroke-linejoin="round"/></svg>', 'Board', 'turn_glyph', 3, { w: 40, h: 40 }],
  // Board inner shade (#board::after) and the red vignette on a blocked tap (.redv), 9-sliced
  ['<div style="width:300px;height:300px;border-radius:44px;box-shadow:inset 0 10px 34px #fff,inset 0 0 70px #fff"></div>', 'Board', 'board_inner', 1, { w: 300, h: 300 }],
  ['<div style="width:400px;height:400px;border-radius:44px;box-shadow:inset 0 0 120px 10px #fff"></div>', 'Board', 'vignette', 1, { w: 400, h: 400 }],
  // Light band of the clear sweep (M4)
  ['<div style="width:240px;height:64px;background:linear-gradient(90deg,rgba(255,255,255,0),#fff 50%,rgba(255,255,255,0))"></div>', 'Fx', 'band', 1, { w: 240, h: 64 }],
  // Tide of the next-level koi current (M2): wavy crest (fill) and its ripple line, tinted water-top and ripple
  ['<svg xmlns="http://www.w3.org/2000/svg" width="1160" height="124" viewBox="0 0 1160 124"><path d="M0 70 C120 20 240 20 360 62 S600 110 720 64 S960 18 1160 60 V124 H0Z" fill="#fff"/></svg>', 'Backgrounds', 'wave_fill', 1, { w: 1160, h: 124 }],
  ['<svg xmlns="http://www.w3.org/2000/svg" width="1160" height="124" viewBox="0 0 1160 124"><path d="M0 76 C140 34 260 40 380 70 S620 104 740 72 S980 34 1160 70" fill="none" stroke="#fff" stroke-width="8" stroke-linecap="round"/></svg>', 'Backgrounds', 'wave_line', 1, { w: 1160, h: 124 }],
  // Rounded shapes for frames and cards, 9-sliced (radius in the name's FixedBorder entry)
  ['<div style="width:240px;height:240px;border-radius:84px;background:#fff"></div>', 'Common', 'ui_frame', 1, { w: 240, h: 240 }],
  ['<div style="box-sizing:border-box;width:240px;height:240px;border-radius:84px;border:4px solid #fff"></div>', 'Common', 'ui_frame_line', 1, { w: 240, h: 240 }],
  ['<div style="width:160px;height:160px;border-radius:44px;background:#fff"></div>', 'Common', 'ui_board', 1, { w: 160, h: 160 }],
  ['<div style="box-sizing:border-box;width:182px;height:182px;border-radius:55px;border:11px solid #fff"></div>', 'Common', 'ui_board_rim', 1, { w: 182, h: 182 }],
  ['<div style="box-sizing:border-box;width:176px;height:176px;border-radius:52px;border:8px solid #fff"></div>', 'Common', 'ui_board_rim_in', 1, { w: 176, h: 176 }],
  ['<div style="width:140px;height:140px;border-radius:70px;background:#fff"></div>', 'Common', 'ui_pill', 1, { w: 140, h: 140 }],
  ['<div style="box-sizing:border-box;width:140px;height:140px;border-radius:70px;border:3px solid #fff"></div>', 'Common', 'ui_pill_line', 1, { w: 140, h: 140 }],
  // Tick for cleared days on the daily streak (reference drawDaily check path)
  ['<svg xmlns="http://www.w3.org/2000/svg" width="96" height="96" viewBox="0 0 24 24" fill="none" stroke="#fff" stroke-width="3.4" stroke-linecap="round" stroke-linejoin="round"><path d="M5 12l5 5 9-10"/></svg>', 'Icons', 'ic_check', 4 / 3, { w: 96, h: 96 }],
  // Soft drop shadow under glass panels and buttons (box-shadow 0 22px 54px), 9-sliced
  ['<div style="width:300px;height:300px;padding:70px;box-sizing:border-box"><div style="width:160px;height:160px;border-radius:60px;background:#fff;filter:blur(22px)"></div></div>', 'Common', 'ui_shadow', 1, { w: 300, h: 300 }],
];
for (const j of HTML) JOBS.push(j);

for (const f of fs.readdirSync(SRC)) {
  const m = /^g[45]-ic-(.+)\.svg$/.exec(f);
  if (m) JOBS.push([f, 'Icons', 'ic_' + m[1], 4 / 3]);
}

// The direction cue (nose tip) is inline SVG in the mockup: a chevron with a thick badge-coloured outline and a thin
// school-coloured stroke. Two white layers so each can take its own colour.
const INLINE = {
  cue_outline: '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 44 30"><path d="M6 24 L22 7 L38 24" fill="none" stroke="#fff" stroke-width="13" stroke-linecap="round" stroke-linejoin="round"/></svg>',
  cue_fill: '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 44 30"><path d="M6 24 L22 7 L38 24" fill="none" stroke="#fff" stroke-width="7" stroke-linecap="round" stroke-linejoin="round"/></svg>',
};

const tmp = fs.mkdtempSync(path.join(require('os').tmpdir(), 'koi-svg-'));
const profile = path.join(tmp, 'profile');

function viewBox(svg) {
  const m = /viewBox="([^"]+)"/.exec(svg);
  const v = m[1].trim().split(/[\s,]+/).map(Number);
  return { w: v[2], h: v[3] };
}

let n = 0;
for (const [src, folder, name, scale, opt = {}] of JOBS) {
  const html = path.join(tmp, name + '.html');
  const head = '<!DOCTYPE html><html><head><style>html,body{margin:0;padding:0;background:transparent;overflow:hidden}';
  let w, h;
  if (src.startsWith('<')) {
    // CSS-drawn piece, laid out at its CSS size and zoomed by scale
    w = Math.round(opt.w * scale); h = Math.round(opt.h * scale);
    fs.writeFileSync(html, `${head} body>*{display:block;zoom:${scale}}</style></head><body>${src}</body></html>`);
  } else {
    const svg = src.startsWith('inline:') ? INLINE[src.slice(7)] : fs.readFileSync(path.join(SRC, src), 'utf8');
    const vb = viewBox(svg);
    w = Math.round(vb.w * scale); h = Math.round(vb.h * scale);
    fs.writeFileSync(path.join(tmp, name + '.svg'), svg);
    const pad = opt.shadow ? opt.shadow * 2 : 0;
    const filter = opt.shadow ? `filter:brightness(0) invert(1) blur(${opt.shadow / 2}px);` : '';
    fs.writeFileSync(html, `${head} img{display:block;margin:${pad}px;width:${w}px;height:${h}px;${filter}}</style></head>` +
      `<body><img src="${name}.svg"></body></html>`);
    w += pad * 2; h += pad * 2;
  }
  const dir = path.join(OUT, folder);
  fs.mkdirSync(dir, { recursive: true });
  const png = path.join(dir, name + '.png');
  execFileSync(EDGE, ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1',
    '--default-background-color=00000000', `--user-data-dir=${profile}`, `--window-size=${w},${h}`,
    `--screenshot=${png}`, 'file:///' + html.replace(/\\/g, '/')], { stdio: 'ignore' });
  if (!fs.existsSync(png)) { console.error('failed: ' + name); process.exit(1); }
  n++;
  console.log(`${folder}/${name}.png ${w}x${h}`);
}
fs.rmSync(tmp, { recursive: true, force: true });
console.log(`${n} sprites written to ${path.relative(ROOT, OUT)}`);
