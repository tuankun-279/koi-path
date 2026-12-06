// Renders the locked Glass Koi SVGs (Reference/ui/glass-koi/assets) to PNG sprites under Assets/KoiPath/Art/UI,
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
for (const [src, folder, name, scale] of JOBS) {
  const svg = src.startsWith('inline:') ? INLINE[src.slice(7)] : fs.readFileSync(path.join(SRC, src), 'utf8');
  const vb = viewBox(svg);
  const w = Math.round(vb.w * scale), h = Math.round(vb.h * scale);
  const svgFile = path.join(tmp, name + '.svg');
  fs.writeFileSync(svgFile, svg);
  const html = path.join(tmp, name + '.html');
  fs.writeFileSync(html, `<!DOCTYPE html><html><head><style>html,body{margin:0;padding:0;background:transparent;overflow:hidden}` +
    `img{display:block;width:${w}px;height:${h}px}</style></head><body><img src="${name}.svg"></body></html>`);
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
