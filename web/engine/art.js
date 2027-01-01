// Canvas2D ile çizilen sahne parçaları. Hepsi sanal birimle (yükseklik 1080) çalışır.
import { mulberry, lerp, clamp } from './gl.js';
export const rnd = mulberry;

export function noise1(seed) { const r = mulberry(seed), a = Array.from({ length: 512 }, r); return x => { const i = Math.floor(x), f = x - i, u = f * f * (3 - 2 * f); return lerp(a[i & 511], a[(i + 1) & 511], u); }; }
export function fbm1(seed, oct = 5) { const n = noise1(seed); return x => { let a = .5, s = 0, f = 1; for (let i = 0; i < oct; i++) { s += a * n(x * f + i * 37.7); f *= 2.03; a *= .5; } return s; }; }
export function mix(a, b, t) { const p = c => [1, 3, 5].map(i => parseInt(c.slice(i, i + 2), 16)), x = p(a), y = p(b); return '#' + x.map((v, i) => Math.round(lerp(v, y[i], t)).toString(16).padStart(2, '0')).join(''); }
export function rgba(c, a) { return `rgba(${parseInt(c.slice(1, 3), 16)},${parseInt(c.slice(3, 5), 16)},${parseInt(c.slice(5, 7), 16)},${a})`; }
export function vgrad(g, y0, y1, stops) { const q = g.createLinearGradient(0, y0, 0, y1); stops.forEach((s, i) => Array.isArray(s) ? q.addColorStop(s[0], s[1]) : q.addColorStop(i / (stops.length - 1), s)); return q; }
export function glow(g, x, y, r, c, a = 1) { const q = g.createRadialGradient(x, y, 0, x, y, r); q.addColorStop(0, rgba(c, a)); q.addColorStop(.35, rgba(c, a * .38)); q.addColorStop(1, rgba(c, 0)); g.fillStyle = q; g.fillRect(x - r, y - r, r * 2, r * 2); }

export function sky(g, A, stops) { g.fillStyle = vgrad(g, 0, A.H, stops); g.fillRect(-A.M, -A.M, A.W + 2 * A.M, A.H + 2 * A.M); }
export function stars(g, A, n, yMax, seed = 7, a = .8) {
  const r = rnd(seed); for (let i = 0; i < n * A.W / 1920; i++) { const x = r() * (A.W + 2 * A.M) - A.M, y = Math.pow(r(), 1.25) * yMax, s = .5 + Math.pow(r(), 5) * 1.7; g.fillStyle = `rgba(${215 + r() * 40 | 0},${222 + r() * 30 | 0},255,${(.25 + r() * .75) * a * (1 - y / yMax * .6)})`; g.beginPath(); g.arc(x, y, s, 0, 7); g.fill(); }
}
export function moon(g, x, y, r, { c = '#fdf6e0', shade = '#cfc7b4', halo = '#9db8ff', phase = 0, bg = null, craters = true } = {}) {
  glow(g, x, y, r * 6, halo, .32); glow(g, x, y, r * 2.4, c, .35);
  g.save(); g.beginPath(); g.arc(x, y, r, 0, 7); g.clip(); const q = g.createRadialGradient(x - r * .35, y - r * .35, r * .1, x, y, r * 1.1); q.addColorStop(0, '#ffffff'); q.addColorStop(.5, c); q.addColorStop(1, shade); g.fillStyle = q; g.fillRect(x - r, y - r, 2 * r, 2 * r);
  if (craters) { const R = rnd(11); g.filter = `blur(${r * .035 * A_K}px)`; for (let i = 0; i < 26; i++) { const a = R() * 7, d = Math.sqrt(R()) * r * .9, s = r * (.05 + R() * R() * .3); g.fillStyle = rgba(shade, .16 + R() * .3); g.beginPath(); g.ellipse(x + Math.cos(a) * d, y + Math.sin(a) * d, s, s * (.7 + R() * .3), R() * 3, 0, 7); g.fill(); } g.filter = 'none'; }
  g.restore();
}
let A_K = 1; export function setPixelScale(k) { A_K = k; } // ctx.filter piksel cinsinden çalışır
export function blur(g, px) { g.filter = px ? `blur(${px * A_K}px)` : 'none'; }

export function hillPath(g, A, y, amp, freq, seed, oct = 4) {
  const f = fbm1(seed, oct), h = x => y - (f(x * freq + 50) - .47) * 2 * amp;
  g.beginPath(); g.moveTo(-A.M, A.H + A.M); for (let x = -A.M; x <= A.W + A.M; x += 4) g.lineTo(x, h(x)); g.lineTo(A.W + A.M, h(A.W + A.M)); g.lineTo(A.W + A.M, A.H + A.M); g.closePath(); return h;
}

/** Katmanlı çam ağacı. snow: kar rengi ya da null. */
export function pine(g, x, y, h, c, { snow = null, dark = null, seed = 1, wide = .42, lights = null } = {}) {
  const r = rnd(seed), tiers = Math.max(6, Math.round(h / 26)), dk = dark || mix(c, '#000000', .35);
  g.fillStyle = mix(c, '#1a0f08', .6); g.fillRect(x - h * .018, y - h * .12, h * .036, h * .13);
  for (let i = tiers - 1; i >= 0; i--) {
    const t = i / tiers, ty = y - h * .07 - h * .93 * (1 - t) , w = h * wide * .5 * (.07 + Math.pow(t, .92)) * (.86 + r() * .28), th = h * (.93 / tiers) * 2.15, n = 4 + Math.round(t * 5);
    const top = ty - th * .1, bot = ty + th * .62, pts = [];
    for (let k = 0; k <= n * 2; k++) { const u = k / (n * 2) * 2 - 1, droop = Math.abs(u); pts.push([x + u * w * (k % 2 ? .93 : 1.03), bot + (k % 2 ? -th * .16 : th * .1 * r()) - droop * th * .22 + (droop > .9 ? -th * .04 : 0)]); }
    const q = g.createLinearGradient(x - w, 0, x + w, 0); q.addColorStop(0, dk); q.addColorStop(.35, mix(c, dk, .25)); q.addColorStop(.62, c); q.addColorStop(1, mix(c, dk, .5));
    g.fillStyle = q; g.beginPath(); g.moveTo(x, top - th * .35); for (const [a, b] of pts) g.lineTo(a, b); g.closePath(); g.fill();
    if (snow) { g.fillStyle = snow; g.beginPath(); g.moveTo(x, top - th * .4); g.lineTo(x + w * .98, bot - th * .24); for (let k = 0; k <= 8; k++) { const u = 1 - k / 4, yy = bot - th * (.3 + .27 * (1 - Math.abs(u))) + (k % 2 ? th * .13 : 0) - (r() * th * .07); g.lineTo(x + u * w * .9, yy); } g.closePath(); g.globalAlpha = .93; g.fill(); g.globalAlpha = 1; }
  }
}
/** Yakın plan ladin: dal dal, iğne iğne çizilir. */
export function fir(g, x, y, h, c, { snow = null, seed = 1, wide = .46, warm = null } = {}) {
  const r = rnd(seed), rows = Math.max(12, Math.round(h / 21)), dk = mix(c, '#020a14', .62), lt = mix(c, warm || '#ffffff', .3); g.lineCap = 'round';
  g.fillStyle = '#2a1812'; g.beginPath(); g.moveTo(x - h * .02, y + 4); g.lineTo(x - h * .008, y - h * .6); g.lineTo(x + h * .008, y - h * .6); g.lineTo(x + h * .024, y + 4); g.fill();
  const branch = (bx, by, len, dir, dep) => { // dep: 0 arka .. 1 ön
    const ex = bx + dir * len, droop = len * (.3 + r() * .16), n = Math.max(5, Math.round(len / 3.4)), nl = Math.min(19, 5 + len * .17); const pt = u => [bx + (ex - bx) * u, by + droop * (u * .5 + u * u * .62) - (u > .8 ? (u - .8) * len * .3 : 0)];
    for (let pass = 0; pass < 2; pass++) for (let i = 0; i <= n; i++) { const u = i / n, [px, py] = pt(u), k = (1 - u * .55) * nl; g.strokeStyle = pass ? mix(mix(dk, c, .35 + dep * .5), lt, clamp((dir > 0 ? .1 : .32) * r() * 1.8)) : mix(dk, c, dep * .28); g.lineWidth = pass ? 1.5 : 2.6; g.beginPath(); for (const s of [-1, 1]) { const a = (dir > 0 ? .5 : 2.64) + s * dir * (pass ? .55 : .95) + (r() - .5) * .5; g.moveTo(px, py); g.lineTo(px + Math.cos(a) * k, py + Math.sin(a) * k * .95 + (pass ? -1 : 3)); } g.stroke(); }
    if (snow && r() < .93) { g.strokeStyle = snow; const a = pt(.16 + r() * .16), b = pt(.95); g.lineWidth = 2.6 + len * .034 * (.7 + r() * .7); const m = pt(.6); g.beginPath(); g.moveTo(a[0], a[1] - 2); g.quadraticCurveTo(m[0], m[1] - 6 - len * .03, b[0], b[1] - 2); g.stroke(); g.lineWidth *= .62; for (let i = 0; i < 3; i++) { const q = pt(.35 + r() * .55); g.beginPath(); g.moveTo(q[0], q[1] - 2); g.lineTo(q[0] + dir * (5 + r() * 9), q[1] + 4 + r() * 5); g.stroke(); } }
  };
  for (let i = 0; i < rows; i++) { const t = 1 - i / rows, by = y - h * .1 - h * .88 * (1 - t), w = h * wide * .5 * (.05 + Math.pow(t, .9)) * (.88 + r() * .22), m = 2 + Math.round(t * 4); for (let k = 0; k < m; k++) { const dep = k / Math.max(1, m - 1), sc = 1 - dep * .62; branch(x, by + (r() - .5) * h * .012 + dep * h * .012, w * sc, 1, dep); branch(x, by + (r() - .5) * h * .012 + dep * h * .012, w * sc, -1, dep); } }
  g.strokeStyle = mix(c, dk, .3); g.lineWidth = h * .008; g.beginPath(); g.moveTo(x, y - h * .9); g.lineTo(x, y - h); g.stroke();
}
export function forest(g, A, { y, h, c, seed = 1, gap = 30, snow = null, vary = .5, groundAt = null, skip = null, wide = .42 }) {
  const r = rnd(seed), list = []; for (let x = -A.M - 20; x < A.W + A.M + 20; x += gap * (.55 + r() * .9)) list.push([x, h * (1 - vary + r() * vary * 1.3), r()]);
  list.sort((a, b) => a[1] - b[1]); for (const [x, hh, s] of list) { if (skip && skip(x)) continue; (hh > 118 ? fir : pine)(g, x, (groundAt ? groundAt(x) : y) + 6, hh, mix(c, '#000000', s * .18), { snow, seed: s * 1e6 | 0, wide }); }
}

/** Sıcak ışıklı kır evi. */
export function cottage(g, x, y, w, { wall = '#5b3a2c', roof = '#3a2a35', snow = '#eef3ff', light = '#ffc561', chimney = true, seed = 3, flip = 1 } = {}) {
  const r = rnd(seed), h = w * .5, rh = w * .46; g.save(); g.translate(x, y); g.scale(flip, 1);
  glow(g, 0, -h * .4, w * 1.5, light, .28);
  g.fillStyle = vgrad(g, -h, 0, [mix(wall, '#000000', .1), mix(wall, '#000000', .45)]); g.fillRect(-w / 2, -h, w, h + 8);
  g.strokeStyle = 'rgba(0,0,0,.22)'; g.lineWidth = w * .008; for (let i = 1; i < 8; i++) { g.beginPath(); g.moveTo(-w / 2, -h * i / 8); g.lineTo(w / 2, -h * i / 8); g.stroke(); }
  if (chimney) { g.fillStyle = mix(wall, '#2a1a20', .5); g.fillRect(w * .2, -h - rh * .95, w * .11, rh * .7); g.fillStyle = snow; g.beginPath(); g.roundRect(w * .185, -h - rh * 1.02, w * .14, w * .045, w * .02); g.fill(); }
  g.fillStyle = mix(wall, '#000000', .28); g.beginPath(); g.moveTo(-w * .5, -h); g.lineTo(0, -h - rh); g.lineTo(w * .5, -h); g.fill();
  // çatı saçakları + kar
  g.lineJoin = 'round'; g.strokeStyle = roof; g.lineWidth = w * .05; g.beginPath(); g.moveTo(-w * .6, -h + rh * .16); g.lineTo(0, -h - rh); g.lineTo(w * .6, -h + rh * .16); g.stroke();
  if (snow) {
    g.fillStyle = vgrad(g, -h - rh * 1.2, -h + rh * .2, [snow, mix(snow, '#8fa6d6', .4)]); g.beginPath(); g.moveTo(-w * .64, -h + rh * .17); g.quadraticCurveTo(-w * .3, -h - rh * .62, 0, -h - rh * 1.17); g.quadraticCurveTo(w * .3, -h - rh * .62, w * .64, -h + rh * .17);
    for (let i = 0; i <= 12; i++) { const t = i / 12, px = lerp(w * .62, -w * .62, t), k = 1 - Math.abs(px) / (w * .62); g.lineTo(px, lerp(-h + rh * .2, -h - rh * .93, k) + (i % 2 ? w * .028 : 0) + r() * w * .012); } g.closePath(); g.fill();
  }
  const win = (wx, wy, ww, wh, round) => {
    glow(g, wx, wy, ww * 2.6, light, .5); g.fillStyle = '#2a1712'; g.beginPath(); g.roundRect(wx - ww / 2 - ww * .1, wy - wh / 2 - ww * .1, ww * 1.2, wh + ww * .2, round ? ww * .6 : ww * .06); g.fill();
    const q = g.createRadialGradient(wx, wy + wh * .2, 1, wx, wy, wh); q.addColorStop(0, '#fff4cf'); q.addColorStop(.6, light); q.addColorStop(1, mix(light, '#b04a10', .5)); g.fillStyle = q; g.beginPath(); g.roundRect(wx - ww / 2, wy - wh / 2, ww, wh, round ? ww * .5 : ww * .03); g.fill();
    g.strokeStyle = '#3b2119'; g.lineWidth = ww * .08; g.beginPath(); g.moveTo(wx, wy - wh / 2); g.lineTo(wx, wy + wh / 2); g.moveTo(wx - ww / 2, wy); g.lineTo(wx + ww / 2, wy); g.stroke(); if (snow) { g.fillStyle = snow; g.beginPath(); g.roundRect(wx - ww * .68, wy + wh / 2 + ww * .04, ww * 1.36, ww * .16, ww * .08); g.fill(); }
  };
  win(-w * .27, -h * .5, w * .17, h * .4); win(w * .27, -h * .5, w * .17, h * .4); win(0, -h - rh * .32, w * .15, h * .32, true);
  g.fillStyle = '#2f1a13'; g.beginPath(); g.roundRect(-w * .075, -h * .68, w * .15, h * .7, [w * .07, w * .07, 0, 0]); g.fill(); g.fillStyle = mix(wall, '#c0552a', .55); g.beginPath(); g.roundRect(-w * .06, -h * .64, w * .12, h * .66, [w * .06, w * .06, 0, 0]); g.fill();
  if (snow) { g.fillStyle = snow; g.beginPath(); g.ellipse(0, 6, w * .62, w * .035, 0, 0, 7); g.fill(); }
  g.restore();
}

/** Dallanan ağaç; tips dizisine dal uçlarını yazar. */
export function tree(g, x, y, len, ang, wd, c, { seed = 5, spread = .5, shrink = .76, depth = 9, twist = .22, tips = null, minLen = 6 } = {}) {
  const r = rnd(seed); g.strokeStyle = c; g.lineCap = 'round';
  const go = (x, y, len, ang, wd, d) => {
    const bx = x + Math.cos(ang) * len, by = y + Math.sin(ang) * len, cx = (x + bx) / 2 + (r() - .5) * len * twist * 1.4, cy = (y + by) / 2 + (r() - .5) * len * twist;
    g.lineWidth = Math.max(.7, wd); g.beginPath(); g.moveTo(x, y); g.quadraticCurveTo(cx, cy, bx, by); g.stroke();
    if (tips && d < 4) tips.push([bx, by, d]); if (d <= 0 || len < minLen) return;
    const n = r() < .22 ? 3 : 2; for (let i = 0; i < n; i++) go(bx, by, len * shrink * (.78 + r() * .4), ang + (i / (n - 1) - .5) * 2 * spread * (.55 + r() * .8) + (r() - .5) * twist, wd * .68, d - 1);
  }; go(x, y, len, ang, wd, depth);
}
export function grass(g, A, y, h, cols, seed, gap = 5) { const r = rnd(seed); for (let x = -A.M; x < A.W + A.M; x += gap * (.4 + r())) { const hh = h * (.35 + r() * .8), b = (r() - .5) * h * .7; g.strokeStyle = cols[r() * cols.length | 0]; g.lineWidth = 1 + r() * 2.4; const yy = typeof y === 'function' ? y(x) : y; g.beginPath(); g.moveTo(x, yy + 8); g.quadraticCurveTo(x + b * .2, yy - hh * .6, x + b, yy - hh); g.stroke(); } }
export function vignette(g, A, a = .5, c = '#000000') { const q = g.createRadialGradient(A.W / 2, A.H * .45, A.H * .35, A.W / 2, A.H * .5, Math.max(A.W, A.H) * .72); q.addColorStop(0, rgba(c, 0)); q.addColorStop(1, rgba(c, a)); g.fillStyle = q; g.fillRect(-A.M, -A.M, A.W + 2 * A.M, A.H + 2 * A.M); }
