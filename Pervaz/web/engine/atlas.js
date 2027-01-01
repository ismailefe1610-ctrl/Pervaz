// Küçük parçacık resimleri tek dokuda (8x8 hücre, 128px). Renk çizim anında verildiği için çoğu beyaz/gri tonludur.
export const GRID = 8, T = {
  dot: 0, flake: 1, crystal1: 2, crystal2: 3, crystal3: 4, maple: 5, oak: 6, birch: 7, petal: 8, petal2: 9, bubble: 10, heart: 11, confetti: 12, glint: 13,
  streak: 14, ring: 15, bat1: 16, bat2: 17, bat3: 18, puff: 19, bulb: 20, lantern: 21, fish: 22, gull1: 23, gull2: 24, star5: 25, pumpkin: 26, fanus: 27, dandelion: 28, spark: 29, jelly: 30, comet: 31, wheel: 32, note: 33, candy: 34, square: 35
};
const C = 128;

function crystal(g, arms, seedStyle) {
  g.strokeStyle = '#fff'; g.lineCap = 'round';
  for (let i = 0; i < 6; i++) {
    g.save(); g.rotate(i * Math.PI / 3); g.lineWidth = 5; g.beginPath(); g.moveTo(0, 0); g.lineTo(0, -54); g.stroke();
    g.lineWidth = 3.6;
    for (const [d, l] of arms) { g.beginPath(); g.moveTo(-l, -d - l * .7); g.lineTo(0, -d); g.lineTo(l, -d - l * .7); g.stroke(); }
    if (seedStyle) { g.beginPath(); g.arc(0, -56, 4.5, 0, 7); g.fillStyle = '#fff'; g.fill(); }
    g.restore();
  }
  g.beginPath(); for (let i = 0; i < 6; i++) { const a = i * Math.PI / 3 + .52; g[i ? 'lineTo' : 'moveTo'](Math.cos(a) * 13, Math.sin(a) * 13); } g.closePath(); g.lineWidth = 3; g.stroke();
}
function leafShade(g) { // tek yönlü ışık + damar
  g.globalCompositeOperation = 'source-atop'; const l = g.createLinearGradient(-40, -40, 40, 40); l.addColorStop(0, 'rgba(255,255,255,.35)'); l.addColorStop(.5, 'rgba(255,255,255,0)'); l.addColorStop(1, 'rgba(0,0,0,.42)');
  g.fillStyle = l; g.fillRect(-64, -64, 128, 128); g.globalCompositeOperation = 'source-over';
}
function veins(g, list) { g.strokeStyle = 'rgba(60,20,0,.35)'; g.lineWidth = 2; g.beginPath(); for (const [a, b, c, d] of list) { g.moveTo(a, b); g.lineTo(c, d); } g.stroke(); }
function radial(g, stops, r = 62) { const q = g.createRadialGradient(0, 0, 0, 0, 0, r); for (const [o, c] of stops) q.addColorStop(o, c); g.fillStyle = q; g.fillRect(-64, -64, 128, 128); }
function bat(g, up) {
  g.fillStyle = '#fff'; g.beginPath(); g.moveTo(0, -8);
  const y = -34 * up, m = -14 * up;
  for (const s of [1, -1]) { g.moveTo(0, -6); g.quadraticCurveTo(s * 18, m - 14, s * 34, y - 8); g.quadraticCurveTo(s * 52, y - 2, s * 60, y + 16); g.quadraticCurveTo(s * 48, y + 14, s * 42, y + 26); g.quadraticCurveTo(s * 32, y * .5 + 18, s * 24, y * .4 + 30); g.quadraticCurveTo(s * 14, 12, 0, 22); }
  g.fill(); g.beginPath(); g.ellipse(0, 2, 8, 15, 0, 0, 7); g.arc(0, -13, 8, 0, 7); g.fill();
  g.beginPath(); g.moveTo(-8, -14); g.lineTo(-7, -27); g.lineTo(-1, -19); g.moveTo(8, -14); g.lineTo(7, -27); g.lineTo(1, -19); g.fill();
}
const draw = {
  dot: g => radial(g, [[0, '#fff'], [.25, 'rgba(255,255,255,.72)'], [.55, 'rgba(255,255,255,.2)'], [1, 'rgba(255,255,255,0)']]),
  flake: g => radial(g, [[0, '#fff'], [.5, 'rgba(255,255,255,.95)'], [.75, 'rgba(255,255,255,.45)'], [1, 'rgba(255,255,255,0)']], 58),
  crystal1: g => crystal(g, [[18, 12], [34, 13]]), crystal2: g => crystal(g, [[26, 18], [42, 8]], true), crystal3: g => crystal(g, [[14, 9], [27, 14], [40, 9]]),
  maple: g => {
    g.fillStyle = '#e8e8e8'; g.beginPath(); const half = [[0, -58], [7, -38], [20, -44], [17, -22], [30, -32], [34, -24], [54, -24], [44, -10], [50, -3], [28, 12], [31, 22], [4, 18]];
    half.forEach(([x, y], i) => g[i ? 'lineTo' : 'moveTo'](x, y)); for (const [x, y] of [...half].reverse()) g.lineTo(-x, y); g.closePath(); g.lineJoin = 'round'; g.lineWidth = 4; g.strokeStyle = '#e8e8e8'; g.stroke(); g.fill();
    g.strokeStyle = '#b89a80'; g.lineWidth = 4; g.beginPath(); g.moveTo(0, 14); g.quadraticCurveTo(3, 36, -4, 56); g.stroke(); veins(g, [[0, 16, 0, -46], [0, 8, 38, -18], [0, 8, -38, -18], [0, 2, 22, 14], [0, 2, -22, 14]]); leafShade(g);
  },
  oak: g => {
    g.fillStyle = '#e4e4e4'; g.beginPath(); g.moveTo(0, -56); for (const s of [1, -1]) { g.moveTo(0, -56); g.bezierCurveTo(s * 16, -56, s * 18, -42, s * 13, -36); g.bezierCurveTo(s * 32, -38, s * 34, -18, s * 20, -14); g.bezierCurveTo(s * 42, -12, s * 38, 14, s * 19, 12); g.bezierCurveTo(s * 32, 20, s * 20, 38, 0, 38); }
    g.fill(); g.strokeStyle = '#b89a80'; g.lineWidth = 4; g.beginPath(); g.moveTo(0, 36); g.lineTo(2, 58); g.stroke(); veins(g, [[0, 36, 0, -46], [0, -10, 20, -26], [0, -10, -20, -26], [0, 14, 24, 0], [0, 14, -24, 0]]); leafShade(g);
  },
  birch: g => {
    g.fillStyle = '#eaeaea'; g.beginPath(); g.moveTo(0, -56); g.bezierCurveTo(34, -28, 36, 18, 0, 38); g.bezierCurveTo(-36, 18, -34, -28, 0, -56); g.fill();
    g.strokeStyle = '#b89a80'; g.lineWidth = 3.5; g.beginPath(); g.moveTo(0, 36); g.quadraticCurveTo(2, 48, -5, 58); g.stroke(); veins(g, [[0, 36, 0, -46], [0, -22, 16, -34], [0, -22, -16, -34], [0, 0, 22, -14], [0, 0, -22, -14], [0, 20, 20, 8], [0, 20, -20, 8]]); leafShade(g);
  },
  petal: g => { const q = g.createLinearGradient(0, -50, 0, 50); q.addColorStop(0, '#fff'); q.addColorStop(1, '#d8b8c4'); g.fillStyle = q; g.beginPath(); g.moveTo(0, 50); g.bezierCurveTo(-46, 20, -38, -40, -8, -48); g.lineTo(0, -38); g.lineTo(8, -48); g.bezierCurveTo(38, -40, 46, 20, 0, 50); g.fill(); },
  petal2: g => { const q = g.createLinearGradient(-30, 0, 34, 0); q.addColorStop(0, '#d4b0be'); q.addColorStop(.6, '#fff'); g.fillStyle = q; g.beginPath(); g.moveTo(-6, 50); g.bezierCurveTo(-30, 10, -20, -44, 6, -50); g.bezierCurveTo(34, -30, 26, 26, -6, 50); g.fill(); },
  bubble: g => {
    radial(g, [[0, 'rgba(255,255,255,.03)'], [.72, 'rgba(255,255,255,.08)'], [.88, 'rgba(255,255,255,.55)'], [.95, 'rgba(255,255,255,.2)'], [1, 'rgba(255,255,255,0)']], 60);
    g.fillStyle = 'rgba(255,255,255,.9)'; g.beginPath(); g.ellipse(-22, -26, 11, 6, -.8, 0, 7); g.fill(); g.fillStyle = 'rgba(255,255,255,.35)'; g.beginPath(); g.ellipse(24, 28, 9, 4, -.8, 0, 7); g.fill();
  },
  heart: g => { g.fillStyle = '#fff'; g.beginPath(); g.moveTo(0, 46); g.bezierCurveTo(-70, 0, -46, -52, -18, -44); g.bezierCurveTo(-6, -40, 0, -28, 0, -24); g.bezierCurveTo(0, -28, 6, -40, 18, -44); g.bezierCurveTo(46, -52, 70, 0, 0, 46); g.fill(); leafShade(g); g.fillStyle = 'rgba(255,255,255,.75)'; g.beginPath(); g.ellipse(-24, -24, 9, 6, -.7, 0, 7); g.fill(); },
  confetti: g => { const q = g.createLinearGradient(-30, -40, 30, 40); q.addColorStop(0, '#fff'); q.addColorStop(1, '#bbb'); g.fillStyle = q; g.fillRect(-26, -44, 52, 88); },
  glint: g => { radial(g, [[0, 'rgba(255,255,255,.9)'], [.1, 'rgba(255,255,255,.35)'], [.35, 'rgba(255,255,255,.05)'], [1, 'rgba(255,255,255,0)']]); g.fillStyle = '#fff'; for (let i = 0; i < 2; i++) { g.rotate(Math.PI / 2); g.beginPath(); g.moveTo(0, -62); g.quadraticCurveTo(1.5, -3, 5, 0); g.quadraticCurveTo(1.5, 3, 0, 62); g.quadraticCurveTo(-1.5, 3, -5, 0); g.quadraticCurveTo(-1.5, -3, 0, -62); g.fill(); } },
  streak: g => { const q = g.createLinearGradient(0, -62, 0, 62); q.addColorStop(0, 'rgba(255,255,255,0)'); q.addColorStop(.8, 'rgba(255,255,255,.8)'); q.addColorStop(1, 'rgba(255,255,255,0)'); const m = g.createLinearGradient(-60, 0, 60, 0); m.addColorStop(0, 'rgba(0,0,0,0)'); m.addColorStop(.5, '#000'); m.addColorStop(1, 'rgba(0,0,0,0)'); g.fillStyle = q; g.fillRect(-60, -62, 120, 124); g.globalCompositeOperation = 'destination-in'; g.fillStyle = m; g.fillRect(-64, -64, 128, 128); g.globalCompositeOperation = 'source-over'; },
  ring: g => radial(g, [[0, 'rgba(255,255,255,0)'], [.7, 'rgba(255,255,255,0)'], [.86, 'rgba(255,255,255,.9)'], [1, 'rgba(255,255,255,0)']], 60),
  bat1: g => bat(g, 1), bat2: g => bat(g, .15), bat3: g => bat(g, -.75),
  puff: g => { for (let i = 0; i < 9; i++) { const a = i * 2.4, r = i ? 22 : 0, x = Math.cos(a) * r, y = Math.sin(a) * r, q = g.createRadialGradient(x, y, 0, x, y, 38); q.addColorStop(0, 'rgba(255,255,255,.3)'); q.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = q; g.fillRect(-64, -64, 128, 128); } },
  bulb: g => { g.fillStyle = '#3a4a3c'; g.fillRect(-9, -58, 18, 20); const q = g.createRadialGradient(-6, 0, 2, 0, 6, 46); q.addColorStop(0, '#fff'); q.addColorStop(.45, '#eee'); q.addColorStop(1, '#8a8a8a'); g.fillStyle = q; g.beginPath(); g.moveTo(-12, -40); g.bezierCurveTo(-40, -6, -26, 34, 0, 54); g.bezierCurveTo(26, 34, 40, -6, 12, -40); g.fill(); },
  lantern: g => { const q = g.createLinearGradient(0, -52, 0, 52); q.addColorStop(0, '#9a4a20'); q.addColorStop(.55, '#ffb45a'); q.addColorStop(1, '#fff3c4'); g.fillStyle = q; g.beginPath(); g.moveTo(-26, -40); g.quadraticCurveTo(0, -62, 26, -40); g.quadraticCurveTo(44, 0, 26, 50); g.lineTo(-26, 50); g.quadraticCurveTo(-44, 0, -26, -40); g.fill(); g.strokeStyle = 'rgba(120,50,10,.45)'; g.lineWidth = 2.5; for (const x of [-14, 0, 14]) { g.beginPath(); g.moveTo(x * .8, -48); g.quadraticCurveTo(x * 1.9, 0, x, 50); g.stroke(); } },
  fish: g => { g.fillStyle = '#fff'; g.beginPath(); g.moveTo(54, 0); g.bezierCurveTo(30, -26, -10, -24, -34, -2); g.lineTo(-58, -20); g.quadraticCurveTo(-48, 0, -58, 20); g.lineTo(-34, 2); g.bezierCurveTo(-10, 24, 30, 26, 54, 0); g.fill(); leafShade(g); g.fillStyle = '#123'; g.beginPath(); g.arc(34, -5, 4, 0, 7); g.fill(); },
  gull1: g => { g.strokeStyle = '#fff'; g.lineWidth = 7; g.lineCap = 'round'; g.beginPath(); g.moveTo(-56, -6); g.quadraticCurveTo(-28, -34, 0, 6); g.quadraticCurveTo(28, -34, 56, -6); g.stroke(); },
  gull2: g => { g.strokeStyle = '#fff'; g.lineWidth = 7; g.lineCap = 'round'; g.beginPath(); g.moveTo(-54, 20); g.quadraticCurveTo(-26, -14, 0, 0); g.quadraticCurveTo(26, -14, 54, 20); g.stroke(); },
  star5: g => { g.fillStyle = '#fff'; g.beginPath(); for (let i = 0; i < 10; i++) { const a = -Math.PI / 2 + i * Math.PI / 5, r = i % 2 ? 23 : 56; g[i ? 'lineTo' : 'moveTo'](Math.cos(a) * r, Math.sin(a) * r); } g.fill(); },
  pumpkin: g => {
    g.fillStyle = '#4c7a2e'; g.fillRect(-6, -54, 12, 20); for (const [x, w, c] of [[-26, 28, '#d9621a'], [26, 28, '#d9621a'], [-13, 26, '#ec7a22'], [13, 26, '#ec7a22'], [0, 20, '#f78f34']]) { g.fillStyle = c; g.beginPath(); g.ellipse(x, 6, w, 40, 0, 0, 7); g.fill(); }
    g.fillStyle = '#ffe27a'; g.beginPath(); g.moveTo(-30, -4); g.lineTo(-18, -20); g.lineTo(-8, -4); g.moveTo(30, -4); g.lineTo(18, -20); g.lineTo(8, -4); g.moveTo(-34, 12); g.lineTo(-20, 20); g.lineTo(-12, 13); g.lineTo(0, 21); g.lineTo(12, 13); g.lineTo(20, 20); g.lineTo(34, 12); g.quadraticCurveTo(0, 50, -34, 12); g.fill();
  },
  fanus: g => { g.strokeStyle = '#caa04a'; g.lineWidth = 4; g.beginPath(); g.arc(0, -52, 7, 0, 7); g.stroke(); g.fillStyle = '#b8862e'; g.beginPath(); g.moveTo(-20, -28); g.quadraticCurveTo(0, -56, 20, -28); g.fill(); g.fillRect(-24, -30, 48, 6); const q = g.createRadialGradient(0, 4, 2, 0, 4, 38); q.addColorStop(0, '#fff8d8'); q.addColorStop(.5, '#ffcf66'); q.addColorStop(1, '#d9822b'); g.fillStyle = q; g.beginPath(); g.moveTo(-22, -24); g.lineTo(22, -24); g.lineTo(30, 6); g.lineTo(18, 36); g.lineTo(-18, 36); g.lineTo(-30, 6); g.fill(); g.strokeStyle = '#a8741f'; g.lineWidth = 3; g.beginPath(); for (const x of [-10, 10]) { g.moveTo(x, -24); g.lineTo(x * 1.4, 6); g.lineTo(x * .8, 36); } g.moveTo(-30, 6); g.lineTo(30, 6); g.stroke(); g.fillStyle = '#b8862e'; g.fillRect(-20, 35, 40, 7); g.beginPath(); g.moveTo(-6, 42); g.lineTo(6, 42); g.lineTo(0, 60); g.fill(); },
  dandelion: g => { g.strokeStyle = 'rgba(255,255,255,.85)'; g.lineWidth = 2; g.beginPath(); for (let i = 0; i < 13; i++) { const a = -Math.PI + i * Math.PI / 12; g.moveTo(0, -4); g.lineTo(Math.cos(a) * 42, -4 + Math.sin(a) * 42); } g.moveTo(0, -4); g.lineTo(0, 48); g.stroke(); g.fillStyle = '#e8d8b0'; g.beginPath(); g.ellipse(0, 50, 4, 8, 0, 0, 7); g.fill(); },
  spark: g => { const q = g.createLinearGradient(-62, 0, 62, 0); q.addColorStop(0, 'rgba(255,255,255,0)'); q.addColorStop(.85, '#fff'); q.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = q; g.beginPath(); g.moveTo(-62, 0); g.quadraticCurveTo(30, -12, 60, 0); g.quadraticCurveTo(30, 12, -62, 0); g.fill(); },
  jelly: g => { g.strokeStyle = 'rgba(255,255,255,.35)'; g.lineWidth = 3; for (let i = -3; i <= 3; i++) { g.beginPath(); g.moveTo(i * 9, -6); g.bezierCurveTo(i * 13, 16, i * 5, 34, i * 11, 60); g.stroke(); } const q = g.createRadialGradient(0, -14, 4, 0, -18, 42); q.addColorStop(0, 'rgba(255,255,255,.75)'); q.addColorStop(.7, 'rgba(255,255,255,.35)'); q.addColorStop(1, 'rgba(255,255,255,.8)'); g.fillStyle = q; g.beginPath(); g.moveTo(-40, -8); g.bezierCurveTo(-42, -72, 42, -72, 40, -8); g.quadraticCurveTo(26, 2, 13, -6); g.quadraticCurveTo(0, 3, -13, -6); g.quadraticCurveTo(-26, 2, -40, -8); g.fill(); },
  comet: g => { const q = g.createLinearGradient(-62, 0, 58, 0); q.addColorStop(0, 'rgba(255,255,255,0)'); q.addColorStop(1, 'rgba(255,255,255,.9)'); g.fillStyle = q; g.beginPath(); g.moveTo(-62, 0); g.lineTo(52, -5); g.arc(54, 0, 5, -1.6, 1.6); g.lineTo(-62, 0); g.fill(); g.translate(52, 0); g.globalAlpha = .7; const r = g.createRadialGradient(0, 0, 0, 0, 0, 11); r.addColorStop(0, '#fff'); r.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = r; g.fillRect(-12, -12, 24, 24); },
  wheel: g => { g.fillStyle = '#1c2026'; g.beginPath(); g.arc(0, 0, 58, 0, 7); g.fill(); g.fillStyle = '#c9d2da'; g.beginPath(); g.arc(0, 0, 32, 0, 7); g.fill(); g.fillStyle = '#4a545e'; for (let i = 0; i < 5; i++) { g.rotate(Math.PI * 2 / 5); g.beginPath(); g.arc(0, -19, 7, 0, 7); g.fill(); } g.strokeStyle = '#3a424c'; g.lineWidth = 8; for (let i = 0; i < 12; i++) { g.rotate(Math.PI / 6); g.beginPath(); g.moveTo(0, -58); g.lineTo(0, -48); g.stroke(); } },
  note: g => { g.fillStyle = '#fff'; g.beginPath(); g.ellipse(-16, 34, 16, 12, -.4, 0, 7); g.fill(); g.fillRect(-4, -46, 7, 80); g.beginPath(); g.moveTo(3, -46); g.quadraticCurveTo(34, -30, 28, 2); g.quadraticCurveTo(24, -18, 3, -22); g.fill(); },
  candy: g => { g.fillStyle = '#fff'; g.beginPath(); g.moveTo(-24, 0); g.lineTo(-56, -20); g.lineTo(-50, 0); g.lineTo(-56, 20); g.moveTo(24, 0); g.lineTo(56, -20); g.lineTo(50, 0); g.lineTo(56, 20); g.fill(); g.beginPath(); g.arc(0, 0, 28, 0, 7); g.fill(); g.strokeStyle = 'rgba(0,0,0,.25)'; g.lineWidth = 7; g.beginPath(); g.arc(-14, 0, 26, -.9, .9); g.stroke(); leafShade(g); },
  square: g => { g.fillStyle = '#fff'; g.fillRect(-64, -64, 128, 128); }
};

export function buildAtlas() {
  const c = document.createElement('canvas'); c.width = c.height = GRID * C; const g = c.getContext('2d');
  for (const [name, i] of Object.entries(T)) {
    g.save(); g.beginPath(); g.rect((i % GRID) * C, (i / GRID | 0) * C, C, C); g.clip(); // source-atop komşu hücreye taşmasın
    g.translate((i % GRID) * C + 64, (i / GRID | 0) * C + 64); draw[name](g); g.restore();
  }
  return c;
}
