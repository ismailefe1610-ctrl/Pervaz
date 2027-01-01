// Sahneler. Her biri katman listesi döndürür; sabit katmanlar bir kez çizilir, bu yüzden kare başına maliyet çok düşüktür.
// Katman türleri: draw (tuval), bake (bir kez çizilen gölgelendirici), fx (canlı), 'back' (arka parçacıklar burada çizilir)
import { T } from './atlas.js';
import { hex, lerp, clamp } from './gl.js';
import { rnd, sky, stars, moon, glow, hillPath, pine, forest, cottage, fir, tree, grass, vignette, vgrad, mix, rgba, blur, fbm1, noise1 } from './art.js';

// 5x7 ampul yazı tipi (mahya)
const FONT = {'A':'3a31fc631','B':'7a31f463e','C':'3a308422e','D':'7a318c63e','E':'7e10f421f','F':'7e10f4210','G':'3a30bc62e','H':'4631fc631','I':'38842108e','J':'1c4210a4c','K':'4654c5251','L':'42108421f','M':'4775ac631','N':'47359c631','O':'3a318c62e','P':'7a31f4210','R':'7a31f5251','S':'3e107043e','T':'7c8421084','U':'46318c62e','V':'46318c544','Y':'462a21084','Z':'7c222221f','W':'4631ad771','X':'462a22a31','Q':'3a318d64d','0':'3a33ae62e','1':'11842108e','2':'3a211111f','3':'78217043e','4':'8ca97c42','5':'7e1e0862e','6':'3a10f462e','7':'7c2222108','8':'3a317462e','9':'3a317842e','!':'108421004',"'":'108000000','.':'4','-':'f8000','?':'3a2111004'};
const BASE = { 'İ': 'I', 'Ş': 'S', 'Ç': 'C', 'Ğ': 'G', 'Ü': 'U', 'Ö': 'O' };
function bulbText(text) { const out = []; let x = 0; for (const ch of text.toLocaleUpperCase('tr').slice(0, 26)) { const v = FONT[BASE[ch] || ch]; if (v) { const b = parseInt(v, 16).toString(2).padStart(35, '0'); for (let i = 0; i < 35; i++) if (b[i] === '1') out.push([x + i % 5, i / 5 | 0]); if (ch === 'İ') out.push([x + 2, -1.6]); if (ch === 'Ü' || ch === 'Ö') out.push([x + 1, -1.6], [x + 3, -1.6]); if (ch === 'Ğ') out.push([x + 1, -2], [x + 2, -1.5], [x + 3, -2]); if (ch === 'Ş' || ch === 'Ç') out.push([x + 2, 7.4]); } x += v || ch !== ' ' ? 6 : 3.4; } return { pts: out, w: Math.max(1, x - 1) }; }

const C = (...a) => a.map(hex);
const lightsOnTree = (x, y, h, wide, cols, seed, n = 90) => {
  const r = rnd(seed), out = []; for (let row = 0; row < 9; row++) { const t0 = .12 + row * .1, w = h * wide * .5 * (.07 + Math.pow(t0, .92)); const m = Math.round(3 + row * 1.7); for (let k = 0; k <= m; k++) { const u = k / m * 2 - 1; out.push({ x: x + u * w * .9, y: y - h * .07 - h * .93 * (1 - t0) + h * .055 + (1 - u * u) * h * .032 + u * h * .012, s: h * (.016 + r() * .006), tile: T.dot, c: hex(cols[(k + row) % cols.length]), ph: r() * 6.28, sp: .8 + r() * 1.6, min: .3, core: true }); } } return out;
};

export const SCENES = {
  yilbasi(A) {
    const { W, H } = A, tx = W * .765, ty = 965, th = 700;
    const roofs = [[.1, 880, 205, '#6b3f2c', 1], [.29, 868, 170, '#4d4358', -1], [.44, 846, 128, '#6d4634', 1], [.93, 858, 165, '#584052', -1], [.60, 838, 104, '#5a3c33', -1]];
    return {
      lights: [...lightsOnTree(tx, ty, th, .56, ['#ffd27a', '#ff5a4d', '#5fd0ff', '#ffd27a', '#7dff9a', '#ff8ad0'], 4), { x: tx, y: ty - th - 2, s: 130, tile: T.glint, c: hex('#ffe08a'), ph: 0, sp: 1.3, min: .7 }, { x: tx, y: ty - th - 2, s: 34, tile: T.star5, c: hex('#ffd95e'), ph: 0, sp: .3, min: .95, add: 0 }],
      smoke: [[W * .1 + 205 * .255, 880 - 205 * .97], [W * .29 - 170 * .255, 868 - 170 * .97]],
      layers: [
        { depth: .05, draw: g => { sky(g, A, [[0, '#0a1030'], [.35, '#1a2456'], [.62, '#3b4480'], [.8, '#7a6a9e'], [1, '#c79aa6']]); stars(g, A, 420, 620, 7, .95); moon(g, W * .2, 190, 58); } },
        { fx: 'mountains', bake: true, depth: .12, P: [790, 430, .0017, 3.3, 1.35, 1, .8, 0], C: C('#4a5488', '#c4cdf0', '#232c5c', '#6f6d9f') },
        { depth: .22, draw: g => { const h = hillPath(g, A, 735, 60, .0021, 21); g.fillStyle = vgrad(g, 660, 900, ['#5d679c', '#8f93c0']); g.fill(); forest(g, A, { groundAt: h, h: 78, c: '#2c3a68', seed: 5, gap: 17, snow: 'rgba(190,203,240,.5)' }); } },
        'back',
        { depth: .4, draw: g => { const h = hillPath(g, A, 815, 45, .0017, 33); g.fillStyle = vgrad(g, 760, 960, ['#a7b2dc', '#7682b8']); g.fill(); forest(g, A, { groundAt: h, h: 165, c: '#1f3156', seed: 9, gap: 44, snow: '#c4d0f2', skip: x => x > W * .36 && x < W * .68 }); for (const [x, y, w, c, f] of roofs.slice(2)) cottage(g, W * x, y, w, { wall: c, flip: f, seed: w }); } },
        { depth: .62, draw: g => { const h = hillPath(g, A, 905, 34, .0014, 45); g.fillStyle = vgrad(g, 860, 1080, ['#dbe3fa', '#8d9ccd']); g.fill();
          for (const [x, y, w, c, f] of roofs.slice(0, 2)) { cottage(g, W * x, y + 24, w * 1.25, { wall: c, flip: f, seed: w }); g.save(); g.globalCompositeOperation = 'source-atop'; glow(g, W * x, y + 50, w * 1.4, '#ffb14d', .33); g.restore(); }
          fir(g, W * .192, 925, 270, '#2f5a72', { snow: '#e2eaff', seed: 3 }); fir(g, W * .372, 912, 205, '#2f5a72', { snow: '#dfe8ff', seed: 8 }); fir(g, -6, 950, 350, '#28506a', { snow: '#dbe5ff', seed: 12 });
          glow(g, tx, ty - 260, 520, '#ffb765', .3); fir(g, tx, ty + 14, th, '#2f7d5c', { snow: 'rgba(236,243,255,.92)', seed: 77, wide: .62, warm: '#ffe0a0' });
          g.save(); g.globalCompositeOperation = 'source-atop'; g.scale(1, .22); glow(g, tx, ty / .22, 430, '#ffcb80', .75); g.restore();
          const gifts = [[-150, 62, '#c8323a', '#ffe08a'], [-92, 46, '#2f7fc1', '#fff'], [112, 58, '#2f9e63', '#ffd35c'], [168, 42, '#a9459c', '#ffe9a8'], [62, 38, '#e0a030', '#c8323a']];
          for (const [dx, s, a, b] of gifts) { const x = tx + dx, y = ty + 22; g.fillStyle = 'rgba(40,50,100,.3)'; g.beginPath(); g.ellipse(x, y + 2, s * .75, s * .14, 0, 0, 7); g.fill(); g.fillStyle = vgrad(g, y - s, y, [a, mix(a, '#000000', .35)]); g.fillRect(x - s / 2, y - s * .8, s, s * .8); g.fillStyle = b; g.fillRect(x - s * .08, y - s * .8, s * .16, s * .8); g.fillRect(x - s * .56, y - s * .92, s * 1.12, s * .2); g.strokeStyle = b; g.lineWidth = s * .09; g.beginPath(); g.ellipse(x - s * .16, y - s * 1.02, s * .16, s * .1, .5, 0, 7); g.ellipse(x + s * .16, y - s * 1.02, s * .16, s * .1, -.5, 0, 7); g.stroke(); } } },
        { depth: .95, draw: g => { hillPath(g, A, 1035, 26, .0016, 61); g.fillStyle = vgrad(g, 1000, 1110, ['#f3f6ff', '#a8b5de']); g.fill(); vignette(g, A, .42, '#050a22'); } }
      ]
    };
  },

  kuzey(A) {
    const { W, H } = A, hz = 742;
    return {
      layers: [
        { depth: .04, draw: g => { sky(g, A, [[0, '#050a1c'], [.4, '#0b1c38'], [.7, '#174050'], [1, '#2a6a68']]); stars(g, A, 650, 700, 12, 1); } },
        { fx: 'aurora', res: .3, fps: 15, depth: .06, add: true, P: [560, 330, 1.25], C: C('#3dffa2', '#23d6c0', '#8a4dff') },
        { fx: 'mountains', bake: true, depth: .12, P: [hz + 10, 400, .0016, 5.4, 1.3, -1, .5, 0], C: C('#2c4a66', '#b8dbe6', '#0e2036', '#2b6470') },
        { depth: .16, draw: g => { g.save(); g.beginPath(); g.rect(-50, 0, W + 100, hz + 1); g.clip(); const h = hillPath(g, A, hz - 6, 26, .0028, 8); g.fillStyle = '#0c2430'; g.fill(); forest(g, A, { groundAt: h, h: 72, c: '#0c2a34', seed: 15, gap: 13 }); g.restore(); } },
        { fx: 'reflect', res: .6, fps: 24, depth: .16, P: [hz, .34, .3, W * .5, 0, .8], C: C('#071a2c', '#b8fff0') },
        'back',
        { depth: .5, draw: g => { for (const [x0, dir] of [[0, 1], [W, -1]]) { g.fillStyle = vgrad(g, 850, 1080, ['#a9cbd8', '#4d7488']); g.beginPath(); g.moveTo(x0 - dir * 40, 830); g.bezierCurveTo(x0 + dir * W * .16, 838, x0 + dir * W * .25, 930, x0 + dir * W * .4, 1120); g.lineTo(x0 - dir * 40, 1120); g.fill(); }
          const put = [[.015, 900, 430], [.065, 890, 330], [.115, 915, 390], [.165, 925, 250], [.21, 955, 300], [.985, 895, 450], [.93, 892, 320], [.885, 915, 400], [.83, 930, 260], [.79, 965, 210]]; for (const [x, y, h] of put) fir(g, W * x, y + 20, h, '#1d5a5c', { snow: 'rgba(196,234,236,.85)', seed: h, wide: .42 }); } },
        { depth: .95, draw: g => { hillPath(g, A, 1048, 22, .0021, 19); g.fillStyle = vgrad(g, 1010, 1110, ['#d9eef2', '#7fa5b5']); g.fill(); vignette(g, A, .5, '#01060f'); } }
      ]
    };
  },

  sonbahar(A) {
    const { W, H } = A, cols = ['#d9541e', '#ef8a24', '#f5b638', '#c23a1c', '#e8a13a'];
    const canopy = (g, x, y, rx, ry, seed, dark, n = 900) => { const r = rnd(seed), bl = Array.from({ length: 8 }, (_, i) => { const a = i / 8 * 6.28 + r(), d = .3 + r() * .55; return [x + Math.cos(a) * d * rx, y + Math.sin(a) * d * ry, .42 + r() * .26]; }); bl.push([x, y, .7]); for (let i = 0; i < n; i++) { const q = bl[r() * bl.length | 0], a = r() * 6.28, d = Math.sqrt(r()) * q[2], px = q[0] + Math.cos(a) * d * rx, py = q[1] + Math.sin(a) * d * ry, lit = clamp(.55 - (py - y) / ry * .4 + (px - x) / rx * .12 + (r() - .5) * .35); g.fillStyle = mix(mix(cols[r() * cols.length | 0], '#5a1f10', 1 - lit), '#ffe08a', clamp(lit - .72) * 1.4); g.globalAlpha = .9 - dark * .2; g.beginPath(); g.ellipse(px, py, 5 + r() * 9, 3 + r() * 6, r() * 3, 0, 7); g.fill(); } g.globalAlpha = 1; };
    return {
      layers: [
        { depth: .04, draw: g => { sky(g, A, [[0, '#f0b264'], [.35, '#f9d28c'], [.65, '#fde6b8'], [1, '#f2c98f']]); glow(g, W * .6, 330, 760, '#fff3cf', .95); glow(g, W * .6, 330, 160, '#ffffff', .8); } },
        { fx: 'mountains', bake: true, depth: .08, P: [720, 330, .0015, 21, .1, 1, 1, 0], C: C('#dfa877', '#f6d9a8', '#b97f63', '#f6d6a0') },
        { depth: .16, draw: g => { for (const [y, c, s, hh] of [[655, '#dba067', 3, 95], [715, '#c67d46', 4, 125]]) { const h = hillPath(g, A, y, 46, .0021, s * 9); g.fillStyle = c; g.fill(); const r = rnd(s); for (let x = -40; x < W + 40; x += 13 + r() * 18) { const cc = mix(mix(cols[r() * 5 | 0], c, .62), '#ffe6b0', r() * .22), z = hh * (.35 + r() * .45); g.fillStyle = cc; g.beginPath(); g.ellipse(x, h(x) - z * .4, z * .34, z * .55, 0, 0, 7); g.fill(); } } } },
        { fx: 'fog', res: .25, fps: 12, depth: .2, P: [560, 860, .62, .012, .0016], C: C('#fff0cc') },
        'back',
        { depth: .42, draw: g => { const h = hillPath(g, A, 830, 40, .0016, 71); g.fillStyle = vgrad(g, 780, 980, ['#b4622c', '#7a3416']); g.fill(); const xs = [.05, .17, .3, .43, .72, .84, .96]; xs.forEach((x, i) => { const X = W * x, y = h(X) + 10, s = .8 + (i * 37 % 10) / 22; tree(g, X, y, 105 * s, -1.57, 15 * s, '#4a2414', { seed: i + 3, depth: 4, spread: .34, shrink: .7 }); canopy(g, X, y - 325 * s, 150 * s, 170 * s, i + 40, .4, 1500); }); } },
        { depth: .62, draw: g => { hillPath(g, A, 925, 30, .0013, 5); g.fillStyle = vgrad(g, 880, 1090, ['#c06a26', '#6b2a12']); g.fill(); const r = rnd(9);
          g.save(); g.globalCompositeOperation = 'source-atop'; g.fillStyle = vgrad(g, 890, 1080, ['#f3cf90', '#c98f4e']); g.beginPath(); g.moveTo(W * .575, 880); g.bezierCurveTo(W * .56, 930, W * .68, 960, W * .5, 1100); g.lineTo(W * .8, 1100); g.bezierCurveTo(W * .78, 980, W * .6, 940, W * .592, 880); g.fill(); g.restore();
          for (let i = 0; i < 1500; i++) { const y = 905 + Math.pow(r(), .8) * 190, x = r() * (W + 80) - 40; g.fillStyle = mix(cols[r() * 5 | 0], r() < .4 ? '#6b2a12' : '#ffdf90', r() * .5); g.beginPath(); g.ellipse(x, y, 3 + (y - 890) * .03, 2 + (y - 890) * .014, r() * 3, 0, 7); g.fill(); } } },
        { depth: .9, draw: g => { for (const [x, s, sd] of [[-.012, 1.2, 4], [1.005, 1.35, 7]]) { const q = g.createLinearGradient(W * x - 60 * s, 0, W * x + 60 * s, 0); q.addColorStop(0, '#2a120a'); q.addColorStop(.5, '#54290f'); q.addColorStop(1, '#2a120a'); g.fillStyle = q; g.beginPath(); g.moveTo(W * x - 75 * s, 1120); g.bezierCurveTo(W * x - 38 * s, 900, W * x - 42 * s, 400, W * x - 34 * s, -40); g.lineTo(W * x + 34 * s, -40); g.bezierCurveTo(W * x + 40 * s, 400, W * x + 36 * s, 900, W * x + 80 * s, 1120); g.fill(); const d = x < .5 ? -.35 : -2.8; tree(g, W * x, 330, 150 * s, d, 22 * s, '#3a1a0c', { seed: sd, depth: 5, spread: .5 }); tree(g, W * x, 130, 170 * s, d * 1.02, 20 * s, '#3a1a0c', { seed: sd + 2, depth: 5 }); canopy(g, W * x + (x < .5 ? 190 : -190), 70, 340, 190, sd + 60, 0, 3600); } vignette(g, A, .34, '#3a1000'); } }
      ]
    };
  },

  sakura(A) {
    const { W, H } = A;
    const blossom = (g, tips, seed, n = 7, sz = 1) => { const r = rnd(seed); for (const [x, y, d] of tips) for (let i = 0; i < n; i++) { const a = r() * 6.28, q = Math.pow(r(), .6) * 34 * sz, px = x + Math.cos(a) * q, py = y + Math.sin(a) * q * .8, s = (5 + r() * 7) * sz; g.fillStyle = ['#ffd3e2', '#ffb6cf', '#ff9dbd', '#fff0f5', '#f889ae'][r() * 5 | 0]; g.globalAlpha = .92; for (let k = 0; k < 5; k++) { const b = a + k * 1.257; g.beginPath(); g.ellipse(px + Math.cos(b) * s * .55, py + Math.sin(b) * s * .55, s * .55, s * .38, b, 0, 7); g.fill(); } g.fillStyle = '#d9456f'; g.globalAlpha = .6; g.beginPath(); g.arc(px, py, s * .16, 0, 7); g.fill(); } g.globalAlpha = 1; };
    const pagoda = (g, x, y, s) => { const red = '#a63a42', roof = '#3b3450'; for (let i = 0; i < 5; i++) { const w = s * (1 - i * .14), yy = y - i * s * .42; g.fillStyle = vgrad(g, yy - s * .3, yy, [mix(red, '#ffd0b0', .2), red]); g.fillRect(x - w * .3, yy - s * .3, w * .6, s * .3); g.fillStyle = '#ffe3b0'; for (let k = -1; k <= 1; k++) g.fillRect(x + k * w * .17 - w * .045, yy - s * .22, w * .09, s * .15); g.fillStyle = roof; g.beginPath(); g.moveTo(x - w * .62, yy - s * .27); g.quadraticCurveTo(x - w * .3, yy - s * .32, x - w * .2, yy - s * .46); g.lineTo(x + w * .2, yy - s * .46); g.quadraticCurveTo(x + w * .3, yy - s * .32, x + w * .62, yy - s * .27); g.quadraticCurveTo(x, yy - s * .23, x - w * .62, yy - s * .27); g.fill(); } g.fillStyle = '#c9a14a'; g.fillRect(x - s * .014, y - s * 2.62, s * .028, s * .5); g.fillStyle = '#6d5a72'; g.fillRect(x - s * .5, y - 2, s, s * .1); };
    return {
      layers: [
        { depth: .04, draw: g => { sky(g, A, [[0, '#7fb2e6'], [.4, '#bcd3f0'], [.7, '#fbd9e2'], [1, '#ffe9dc']]); glow(g, W * .3, 520, 700, '#fff1e2', .8); } },
        { fx: 'clouds', bake: true, depth: .06, P: [.42, .0034, 60, 560, 0, W * .3, 480], C: C('#ffffff', '#d9c6e0', '#ffd9c4') },
        { depth: .1, draw: g => { const cx = W * .37, py = 235, by = 800, hw = 760; const edge = s => { g.bezierCurveTo(cx + s * 130, py + 40, cx + s * 300, 560, cx + s * hw, by); }; g.fillStyle = vgrad(g, py, by, ['#7d8fc4', '#a9b3da', '#ecd0e0']); g.beginPath(); g.moveTo(cx - hw, by); g.bezierCurveTo(cx - 300, 560, cx - 130, py + 40, cx - 62, py + 6); g.quadraticCurveTo(cx - 30, py + 12, cx, py + 4); g.quadraticCurveTo(cx + 34, py + 12, cx + 62, py + 6); edge(1); g.fill();
          g.save(); g.clip(); g.fillStyle = '#fbfcff'; g.beginPath(); g.moveTo(cx - 400, py - 20); g.lineTo(cx + 400, py - 20); g.lineTo(cx + 260, 400); const f = fbm1(6, 5); for (let x = cx + 300; x >= cx - 300; x -= 3) { const t = Math.abs((x * .031) % 2 - 1); g.lineTo(x, 330 + Math.abs(x - cx) * .22 + (f(x * .02 + 90) - .4) * 150 + t * 44); } g.fill(); const q = g.createLinearGradient(cx - 200, 0, cx + 420, 0); q.addColorStop(.3, 'rgba(90,105,170,0)'); q.addColorStop(1, 'rgba(80,92,160,.5)'); g.fillStyle = q; g.fillRect(cx - hw, py - 20, 2 * hw, 700); g.restore(); } },
        { fx: 'fog', res: .25, fps: 10, depth: .13, P: [560, 860, .85, .008, .0013], C: C('#fff3f4') },
        { depth: .2, draw: g => { for (const [y, c, s, am] of [[735, '#b7b9da', 4, 46], [775, '#98a8c4', 6, 34], [815, '#7d98a4', 8, 30]]) { const h = hillPath(g, A, y, am, .0023, s); g.fillStyle = c; g.fill(); const r = rnd(s); for (let x = -40; x < W + 40; x += 12 + r() * 24) { g.fillStyle = mix(r() < .55 ? '#f7b4cc' : c, '#ffffff', r() * .3); const z = 12 + r() * 24; g.beginPath(); g.ellipse(x, h(x) - z * .3, z, z * .72, 0, 0, 7); g.fill(); } } } },
        'back',
        { depth: .4, draw: g => { const h = hillPath(g, A, 885, 34, .0018, 14); g.fillStyle = vgrad(g, 840, 1000, ['#86ab84', '#4f7d68']); g.fill(); pagoda(g, W * .665, h(W * .665) + 8, 205); for (const [x, s, k] of [[.1, .85, 2], [.24, .62, 3], [.52, .6, 4], [.79, .8, 5], [.93, .95, 6]]) { const tips = [], X = W * x, y = h(X) + 10; tree(g, X, y, 90 * s, -1.57, 17 * s, '#5b3a3c', { seed: k, depth: 6, spread: .55, tips }); blossom(g, tips, k + 9, 8, s * 1.25); } grass(g, A, h, 12, ['#9cc08e', '#6f9d78', '#b9d3a0'], 4, 5); } },
        { depth: .9, draw: g => { const tips = []; tree(g, W + 46, 430, 260, -2.72, 40, '#3e2529', { seed: 21, depth: 6, spread: .42, shrink: .7, tips, twist: .3 }); tree(g, W + 40, 150, 190, 3.05, 24, '#3e2529', { seed: 5, depth: 6, spread: .45, shrink: .7, tips }); const t2 = []; tree(g, -46, 70, 190, .22, 24, '#3e2529', { seed: 33, depth: 6, spread: .5, tips: t2 }); blossom(g, tips.filter((_, i) => i % 3 === 0), 3, 7, 1.2); blossom(g, t2.filter((_, i) => i % 3 === 0), 8, 7, 1.1); vignette(g, A, .16, '#5a2040'); } }
      ]
    };
  },

  cadilar(A) {
    const { W, H } = A, mx = W * .63, my = 400;
    const pumpkins = [[.09, 1000, 62], [.155, 1020, 44], [.885, 1005, 72], [.955, 1025, 50], [.42, 1016, 38]];
    return {
      lights: [...pumpkins.map(([x, y, s], i) => ({ x: W * x, y: y - s * .45, s: s * 3.4, tile: T.dot, c: hex('#ff8a24'), ph: i * 2, sp: 3.4 + i * .5, min: .45, a: .5, depth: .7 })), ...[[.0, -236, 26], [-52, -150, 20], [46, -150, 20], [96, -92, 16]].map(([dx, dy, s], i) => ({ x: W * .33 + dx, y: 742 + dy, s: s * 4, tile: T.dot, c: hex('#ffb03a'), ph: i, sp: 1.7 + i, min: .5, a: .35, depth: .35 }))],
      layers: [
        { depth: .04, draw: g => { sky(g, A, [[0, '#0d0719'], [.35, '#2a1140'], [.62, '#6b2350'], [.82, '#c4502f'], [1, '#f08a34']]); stars(g, A, 260, 480, 3, .7); moon(g, mx, my, 205, { c: '#ffd9a0', shade: '#d98a4a', halo: '#ff9a4a' }); } },
        { fx: 'clouds', res: .4, fps: 8, depth: .07, P: [.4, .0026, 200, 700, .006, mx, my], C: C('#7a3a5c', '#1c0c2a', '#ff9a4a') },
        { depth: .18, draw: g => { hillPath(g, A, 760, 70, .0017, 12); g.fillStyle = vgrad(g, 680, 900, ['#3a1638', '#5c2038']); g.fill(); const h = hillPath(g, A, 805, 40, .0024, 15); g.fillStyle = '#2a1030'; g.fill(); forest(g, A, { groundAt: h, h: 92, c: '#231030', seed: 6, gap: 20 }); } },
        'back',
        { depth: .35, draw: g => { const cx = W * .33, by = 748; g.fillStyle = vgrad(g, 640, 1080, ['#1d0b26', '#120818']); g.beginPath(); g.moveTo(cx - 520, 1120); g.bezierCurveTo(cx - 300, 900, cx - 190, 745, cx - 120, by); g.lineTo(cx + 150, by); g.bezierCurveTo(cx + 230, 760, cx + 330, 930, cx + 600, 1120); g.fill();
          const k = '#150820', box = (x, y, w, h) => { g.fillStyle = k; g.fillRect(cx + x, by - y - h, w, h + 6); }, roof = (x, y, w, h) => { g.fillStyle = '#0d0516'; g.beginPath(); g.moveTo(cx + x - w * .62, by - y + 4); g.quadraticCurveTo(cx + x - w * .16, by - y - h * .35, cx + x, by - y - h); g.quadraticCurveTo(cx + x + w * .16, by - y - h * .35, cx + x + w * .62, by - y + 4); g.fill(); };
          box(-88, 0, 170, 130); box(-28, 120, 56, 160); roof(0, 280, 72, 120); box(-108, 0, 50, 190); roof(-83, 190, 66, 100); box(60, 0, 66, 110); roof(93, 110, 90, 74); roof(-20, 128, 150, 60); g.strokeStyle = '#0d0516'; g.lineWidth = 3; for (const [x, y] of [[0, 400], [-83, 290], [93, 184]]) { g.beginPath(); g.moveTo(cx + x, by - y + 6); g.lineTo(cx + x, by - y - 26); g.moveTo(cx + x - 8, by - y - 14); g.lineTo(cx + x + 8, by - y - 14); g.stroke(); }
          const win = (x, y, w, h) => { glow(g, cx + x, by - y, w * 2.6, '#ff9a2a', .55); g.fillStyle = vgrad(g, by - y - h / 2, by - y + h / 2, ['#ffe39a', '#ff9a2a']); g.beginPath(); g.moveTo(cx + x - w / 2, by - y + h / 2); g.lineTo(cx + x - w / 2, by - y - h * .1); g.quadraticCurveTo(cx + x, by - y - h * .8, cx + x + w / 2, by - y - h * .1); g.lineTo(cx + x + w / 2, by - y + h / 2); g.fill(); g.strokeStyle = k; g.lineWidth = 2.4; g.beginPath(); g.moveTo(cx + x, by - y - h * .5); g.lineTo(cx + x, by - y + h / 2); g.moveTo(cx + x - w / 2, by - y); g.lineTo(cx + x + w / 2, by - y); g.stroke(); };
          win(0, 236, 22, 36); win(-83, 150, 18, 30); win(-50, 76, 20, 32); win(46, 76, 20, 32); win(94, 62, 18, 28); win(0, 150, 16, 26); g.fillStyle = '#2b0f1e'; g.beginPath(); g.roundRect(cx - 15, by - 48, 30, 54, [15, 15, 0, 0]); g.fill();
          for (const [x, y, s] of [[-250, 885, 1], [-300, 935, .8], [270, 880, 1], [330, 930, 1.1], [205, 835, .7]]) { g.fillStyle = '#1c0d26'; g.save(); g.translate(cx + x, y); g.rotate((x % 7) * .03); g.beginPath(); g.roundRect(-16 * s, -46 * s, 32 * s, 54 * s, [16 * s, 16 * s, 0, 0]); g.fill(); g.restore(); } } },
        { fx: 'fog', res: .25, fps: 14, depth: .45, P: [720, 1080, .72, .02, .002], C: C('#a45c78') },
        { depth: .7, draw: g => { hillPath(g, A, 1010, 26, .0019, 77); g.fillStyle = vgrad(g, 970, 1090, ['#1a0a1e', '#08040c']); g.fill(); grass(g, A, x => 1014, 26, ['#140818', '#0c0510', '#241028'], 5, 7); tree(g, W * .02, 1050, 215, -1.42, 50, '#0c0511', { seed: 15, depth: 8, spread: .62, twist: .5, shrink: .74 }); tree(g, W * .985, 1050, 180, -1.75, 40, '#0c0511', { seed: 28, depth: 8, spread: .6, twist: .55, shrink: .74 });
          for (const [x, y, s] of pumpkins) { const X = W * x; glow(g, X, y - s * .4, s * 2.2, '#ff7a1a', .4); g.fillStyle = '#3f5a24'; g.fillRect(X - s * .07, y - s * 1.06, s * .14, s * .24); for (const [dx, w, c] of [[-.42, .4, '#a03c0c'], [.42, .4, '#a03c0c'], [-.2, .4, '#cf5a14'], [.2, .4, '#cf5a14'], [0, .32, '#ea7a22']]) { g.fillStyle = c; g.beginPath(); g.ellipse(X + dx * s, y - s * .42, w * s, s * .5, 0, 0, 7); g.fill(); } g.fillStyle = '#ffe27a'; g.beginPath(); for (const d of [-1, 1]) { g.moveTo(X + d * s * .48, y - s * .46); g.lineTo(X + d * s * .28, y - s * .74); g.lineTo(X + d * s * .12, y - s * .46); } g.moveTo(X - s * .54, y - s * .32); g.lineTo(X - s * .3, y - s * .22); g.lineTo(X - s * .16, y - s * .32); g.lineTo(X, y - s * .2); g.lineTo(X + s * .16, y - s * .32); g.lineTo(X + s * .3, y - s * .22); g.lineTo(X + s * .54, y - s * .32); g.quadraticCurveTo(X, y + s * .16, X - s * .54, y - s * .32); g.fill(); } vignette(g, A, .5, '#05010a'); } }
      ]
    };
  },

  yagmur(A) {
    const { W, H } = A, hz = 800, r0 = rnd(2), neon = ['#ff3d8b', '#38e1ff', '#ffb03a', '#a05bff', '#3dffb0'], signs = [];
    const city = (g, seed, yb, hMin, hMax, w0, col, lit, sg) => {
      const r = rnd(seed); for (let x = -60; x < W + 60;) { const w = w0 * (.6 + r() * .9), h = lerp(hMin, hMax, Math.pow(r(), 1.6)), y = yb - h; g.fillStyle = vgrad(g, y, yb, [mix(col, '#0a0e22', .25), mix(col, '#ff5fa0', .12)]); g.fillRect(x, y, w, h + 4); if (r() < .4) g.fillRect(x + w * .2, y - h * .09, w * .6, h * .1); if (r() < .35) { g.fillRect(x + w * .48, y - 58, 3, 60); sg && signs.push({ x: x + w * .49, y: y - 58, s: 20, tile: T.dot, c: hex('#ff4040'), ph: r() * 6, sp: 2.2, min: .1 }); }
        const cw = w0 * .085, ch = cw * 1.35; for (let yy = y + ch; yy < yb - ch * 1.5; yy += ch * 1.75) for (let xx = x + cw; xx < x + w - cw * 1.4; xx += cw * 1.75) if (r() < lit) { g.fillStyle = r() < .72 ? `rgba(255,${190 + r() * 50 | 0},${110 + r() * 60 | 0},${.35 + r() * .6})` : `rgba(140,210,255,${.3 + r() * .5})`; g.fillRect(xx, yy, cw, ch); }
        if (sg && r() < .5) { const c = neon[r() * 5 | 0], sw = w * .16, sh = 60 + r() * 90, sx = x + w * (.12 + r() * .6), sy = y + 40 + r() * Math.max(10, h - sh - 130); glow(g, sx + sw / 2, sy + sh / 2, sh * 1.5, c, .5); g.strokeStyle = c; g.lineWidth = 4; g.fillStyle = rgba(c, .3); g.beginPath(); g.roundRect(sx, sy, sw, sh, 6); g.fill(); g.stroke(); g.fillStyle = '#fff'; for (let k = 0; k < 4; k++) g.fillRect(sx + sw * .28, sy + sh * (.14 + k * .2), sw * .44, sh * .08); signs.push({ x: sx + sw / 2, y: sy + sh / 2, s: sh * 2.4, tile: T.dot, c: hex(c), ph: r() * 6, sp: .7 + r() * 3, min: .55, a: .3 }); } x += w + r() * 5; }
    };
    const S = {
      lights: signs, layers: [
        { depth: .04, draw: g => { sky(g, A, [[0, '#0a0d24'], [.4, '#1c1f4a'], [.72, '#53306e'], [1, '#a8487a']]); } },
        { fx: 'clouds', res: .35, fps: 6, depth: .05, P: [.62, .0021, -100, 620, .008, W * .5, 900], C: C('#5a4684', '#12142e', '#ff5f9a') },
        { depth: .1, draw: g => { blur(g, 1.4); city(g, 5, hz, 170, 480, 88, '#2b2d62', .3, false); blur(g, 0); glow(g, W * .5, hz, 700, '#ff5f9a', .26); } },
        { depth: .2, draw: g => { city(g, 14, hz, 120, 560, 140, '#171a3e', .4, true); g.fillStyle = '#0b0d22'; g.fillRect(-50, hz - 26, W + 100, 30); for (let x = 60; x < W; x += 210) { g.fillStyle = '#0a0c1e'; g.fillRect(x - 2.5, hz - 120, 5, 120); g.beginPath(); g.roundRect(x - 4, hz - 124, 44, 6, 3); g.fill(); glow(g, x + 34, hz - 112, 70, '#ffd08a', .8); } } },
        { fx: 'reflect', res: .6, fps: 24, depth: .2, P: [hz, .85, .34, W * .5, 0, 1.5], C: C('#0a0c20', '#ffd08a') },
        'back',
        { depth: .8, draw: g => { g.fillStyle = '#060818'; g.fillRect(-50, 1052, W + 100, 80); g.fillStyle = '#0c1024'; for (let x = -40; x < W + 60; x += 74) g.fillRect(x, 966, 7, 100); g.beginPath(); g.roundRect(-60, 960, W + 120, 12, 6); g.fill(); g.fillRect(-60, 1010, W + 120, 6); g.fillStyle = 'rgba(160,190,255,.35)'; g.fillRect(-60, 960, W + 120, 2); vignette(g, A, .5, '#02030c'); } }
      ]
    }; return S;
  },

  gunbatimi(A) {
    const { W, H } = A, hz = 640, sx = W * .56;
    const palm = (g, x, y, h, lean, s) => { g.strokeStyle = '#1b0d1e'; g.lineCap = 'round'; const tx = x + lean, ty = y - h; for (let i = 0; i < 26; i++) { const t = i / 25, px = lerp(x, tx, t * t), py = lerp(y, ty, t); g.fillStyle = '#1b0d1e'; g.beginPath(); g.ellipse(px, py, (17 - t * 8) * s, h / 36, 0, 0, 7); g.fill(); } for (let i = 0; i < 13; i++) { const a = -3.5 + i * .325 + (i % 3) * .06, L = (235 + (i * 53 % 60)) * s, up = -Math.sin(a), ex = tx + Math.cos(a) * L, ey = ty - up * L * .3 + 100 * s * (1.05 - up * .75), cx = tx + Math.cos(a) * L * .5, cy = ty - (.38 + up * .55) * L * .62; g.lineWidth = 4.4 * s; g.beginPath(); g.moveTo(tx, ty); g.quadraticCurveTo(cx, cy, ex, ey); g.stroke(); for (let k = 2; k < 44; k++) { const t = k / 44, u = 1 - t, px = u * u * tx + 2 * u * t * cx + t * t * ex, py = u * u * ty + 2 * u * t * cy + t * t * ey, dx = 2 * u * (cx - tx) + 2 * t * (ex - cx), dy = 2 * u * (cy - ty) + 2 * t * (ey - cy), an = Math.atan2(dy, dx), l = 62 * s * Math.pow(Math.sin(t * 2.75 + .3), .8); g.lineWidth = 2.6 * s; for (const sd of [-1, 1]) { const b = an + sd * .75, qx = px + Math.cos(b) * l, qy = py + Math.sin(b) * l * .8 + l * .34; g.beginPath(); g.moveTo(px, py); g.quadraticCurveTo(px + Math.cos(b) * l * .6, py + Math.sin(b) * l * .5, qx, qy); g.stroke(); } } } g.fillStyle = '#2a1420'; for (const [a, b] of [[-9, 8], [8, 10], [0, 16]]) { g.beginPath(); g.arc(tx + a * s, ty + b * s, 10 * s, 0, 7); g.fill(); } };
    return {
      layers: [
        { depth: .03, draw: g => { sky(g, A, [[0, '#2b2358'], [.2, '#6a3a7c'], [.38, '#c95a72'], [.52, '#ff9360'], [.6, '#ffd08a'], [1, '#ffd08a']]); glow(g, sx, hz - 70, 820, '#ffc46a', .8); glow(g, sx, hz - 70, 260, '#fff0b8', .9); g.fillStyle = vgrad(g, hz - 160, hz + 10, ['#fffbe0', '#ffd46a']); g.beginPath(); g.arc(sx, hz - 70, 86, 0, 7); g.fill(); } },
        { fx: 'clouds', res: .5, fps: 6, depth: .05, P: [.47, .0022, 30, 600, .004, sx, hz - 60], C: C('#ffb27a', '#6a3a78', '#ffcf7a') },
        { depth: .08, draw: g => { g.save(); g.beginPath(); g.rect(-50, 0, W + 100, hz + 1); g.clip(); for (const [x, w, h, c] of [[.12, 420, 74, '#8a4a72'], [.27, 260, 48, '#a85a72'], [.93, 480, 92, '#7a4070']]) { const f = fbm1(x * 100, 4); g.fillStyle = c; g.beginPath(); g.moveTo(W * x - w, hz + 2); for (let i = 0; i <= 40; i++) { const t = i / 40; g.lineTo(W * x - w + t * 2 * w, hz + 2 - Math.sin(t * Math.PI) * h * (.55 + f(t * 6) * .9)); } g.fill(); } g.restore(); } },
        { fx: 'reflect', res: .75, fps: 30, depth: .08, P: [hz, .75, .26, sx, 1.1, 1], C: C('#5a2f66', '#ffe0a0') },
        'back',
        { depth: .7, draw: g => { g.fillStyle = vgrad(g, 960, 1090, ['#5a2c40', '#2a1226']); g.beginPath(); g.moveTo(-50, 985); g.bezierCurveTo(W * .2, 950, W * .32, 1040, W * .56, 1058); g.bezierCurveTo(W * .75, 1075, W * .85, 1030, W + 50, 1040); g.lineTo(W + 50, 1130); g.lineTo(-50, 1130); g.fill(); g.strokeStyle = 'rgba(255,214,170,.35)'; g.lineWidth = 3; g.stroke(); palm(g, W * .075, 1010, 560, 95, 1.1); palm(g, W * .16, 1020, 400, 60, .82); palm(g, W * .975, 1070, 470, -90, .95); vignette(g, A, .36, '#1a0a26'); } }
      ]
    };
  },

  uzay(A) {
    const { W, H } = A, px = W * .73, py = 400, pr = 205; const r = rnd(17), tw = []; for (let i = 0; i < 46; i++) tw.push({ x: r() * W, y: r() * H, s: 12 + Math.pow(r(), 3) * 46, tile: T.glint, c: hex(['#bcd4ff', '#ffffff', '#ffdcb0'][r() * 3 | 0]), ph: r() * 6.28, sp: .4 + r() * 1.7, min: .15, a: .85, depth: .06 + r() * .12 });
    return {
      lights: tw.filter(t => Math.hypot(t.x - px, (t.y - py) * 1.2) > pr * 1.9),
      layers: [
        { fx: 'nebula', bake: true, depth: .05, P: [3.7, 1.15], C: C('#04050f', '#2a3f9e', '#a0286e', '#ffb27a') },
        'back',
        { depth: .3, draw: g => {
          glow(g, px, py, pr * 2.1, '#5a8cff', .3); g.save(); g.translate(px, py); g.rotate(-.35);
          const ring = (a0, a1) => { for (let i = 0; i < 46; i++) { const t = i / 46, R = pr * (1.36 + t * .86), n = noise1(4)(t * 24); if (t > .55 && t < .62) continue; g.strokeStyle = `rgba(${220 - t * 50 | 0},${200 - t * 30 | 0},${190 + t * 40 | 0},${(.18 + n * .6) * (1 - t * .5)})`; g.lineWidth = pr * .02; g.beginPath(); g.ellipse(0, 0, R, R * .24, 0, a0, a1); g.stroke(); } };
          ring(Math.PI, 2 * Math.PI); g.save(); g.beginPath(); g.arc(0, 0, pr, 0, 7); g.clip(); const n = fbm1(8, 5); for (let y = -pr; y < pr; y += 1.5) { const v = n(y * .022 + 5), c = mix(mix('#c98a5a', '#f2d3a4', clamp(v * 1.7 - .3)), '#7a4a6a', clamp(.75 - v * 1.5)); g.fillStyle = c; g.beginPath(); g.moveTo(-pr, y + 2); for (let x = -pr; x <= pr; x += 20) g.lineTo(x, y + Math.sin(x * .02 + v * 14) * 3.4); g.lineTo(pr, y + 6); g.lineTo(-pr, y + 6); g.fill(); }
          const s = g.createRadialGradient(-pr * .5, -pr * .45, pr * .1, -pr * .18, -pr * .1, pr * 1.28); s.addColorStop(0, 'rgba(255,246,220,.4)'); s.addColorStop(.42, 'rgba(20,10,40,0)'); s.addColorStop(.86, 'rgba(5,4,20,.9)'); s.addColorStop(1, 'rgba(3,3,14,.98)'); g.fillStyle = s; g.fillRect(-pr, -pr, 2 * pr, 2 * pr); g.fillStyle = 'rgba(5,4,20,.34)'; g.beginPath(); g.ellipse(0, -pr * .2, pr * 1.8, pr * .1, 0, 0, 7); g.fill(); g.restore(); ring(0, Math.PI); g.restore();
          const m = [W * .16, 235, 46]; glow(g, m[0], m[1], 130, '#9ac0ff', .25); moon(g, ...m, { c: '#c9d3e6', shade: '#5a6480', halo: '#6a8cff' }); const q = g.createRadialGradient(m[0] - 26, m[1] - 20, 8, m[0] - 8, m[1] - 4, 62); q.addColorStop(.3, 'rgba(4,5,16,0)'); q.addColorStop(.85, 'rgba(4,5,16,.92)'); g.fillStyle = q; g.beginPath(); g.arc(m[0], m[1], 47, 0, 7); g.fill(); } },
        { depth: .85, draw: g => { const h = hillPath(g, A, 1005, 62, .0024, 90, 5); g.fillStyle = vgrad(g, 930, 1090, ['#2c2444', '#0c0a1c']); g.fill(); g.save(); g.clip(); const r = rnd(4); for (let i = 0; i < 26; i++) { const x = r() * W, y = h(x) + 24 + r() * 70, s = 12 + r() * 46; g.fillStyle = 'rgba(6,5,18,.55)'; g.beginPath(); g.ellipse(x, y, s, s * .24, 0, 0, 7); g.fill(); g.strokeStyle = 'rgba(150,140,210,.32)'; g.lineWidth = 2; g.beginPath(); g.ellipse(x, y + 1, s, s * .24, 0, .1, 3); g.stroke(); } g.restore(); g.strokeStyle = 'rgba(160,150,230,.4)'; g.lineWidth = 2; hillPath(g, A, 1005, 62, .0024, 90, 5); g.stroke(); vignette(g, A, .45, '#010108'); } }
      ]
    };
  },

  derin(A) {
    const { W, H } = A;
    const kelp = (g, x, h, s, c) => { const r = rnd(s); g.strokeStyle = c; g.lineCap = 'round'; let px = x, py = 1100; const ph = r() * 6; for (let i = 1; i <= 30; i++) { const t = i / 30, nx = x + Math.sin(t * 5 + ph) * 26 * t, ny = 1100 - h * t; g.lineWidth = 8 * (1 - t) + 2; g.beginPath(); g.moveTo(px, py); g.lineTo(nx, ny); g.stroke(); g.fillStyle = c; g.beginPath(); g.ellipse(nx + (i % 2 ? 19 : -19) * (1 - t * .5), ny, 22 * (1 - t * .5), 6, (i % 2 ? -.5 : .5), 0, 7); g.fill(); px = nx; py = ny; } };
    const coral = (g, x, y, s, c, seed) => { const r = rnd(seed), k = seed % 3; if (k === 0) tree(g, x, y, 42 * s, -1.57, 15 * s, c, { seed, depth: 6, spread: .6, shrink: .8, twist: .3 }); else if (k === 1) { for (let i = 0; i < 9; i++) { const X = x + (i - 4) * 17 * s, h = (60 + r() * 90) * s; g.fillStyle = vgrad(g, y - h, y, [mix(c, '#ffffff', .25), mix(c, '#04203a', .4)]); g.beginPath(); g.roundRect(X - 9 * s, y - h, 18 * s, h + 10, 9 * s); g.fill(); g.fillStyle = 'rgba(0,20,40,.4)'; g.beginPath(); g.ellipse(X, y - h + 7 * s, 6 * s, 3.4 * s, 0, 0, 7); g.fill(); } } else { const q = g.createRadialGradient(x - 20 * s, y - 62 * s, 5, x, y - 25 * s, 92 * s); q.addColorStop(0, mix(c, '#ffffff', .35)); q.addColorStop(1, mix(c, '#04203a', .6)); g.fillStyle = q; g.beginPath(); g.ellipse(x, y - 18 * s, 84 * s, 62 * s, 0, 0, 7); g.fill(); g.strokeStyle = 'rgba(255,255,255,.2)'; g.lineWidth = 3 * s; for (let i = 0; i < 9; i++) { g.beginPath(); g.arc(x + (r() - .5) * 110 * s, y - 24 * s + (r() - .5) * 60 * s, 15 * s, r() * 6, r() * 6 + 3); g.stroke(); } } };
    return {
      layers: [
        { depth: .03, draw: g => { sky(g, A, [[0, '#4fd0e0'], [.16, '#1f9ac4'], [.45, '#0d5a94'], [.75, '#073260'], [1, '#041a3a']]); glow(g, W * .45, -60, 820, '#d8fff4', .75); } },
        { depth: .1, draw: g => { blur(g, 3); hillPath(g, A, 850, 150, .0022, 4); g.fillStyle = vgrad(g, 720, 1080, ['#0f5486', '#073056']); g.fill(); blur(g, 0); } },
        { depth: .22, draw: g => { hillPath(g, A, 930, 120, .0026, 13); g.fillStyle = vgrad(g, 820, 1080, ['#0b3e6a', '#052244']); g.fill(); for (let i = 0; i < 13; i++) kelp(g, W * (.03 + i * .079), 210 + (i * 73 % 170), i + 3, '#0c4a6a'); } },
        { fx: 'godrays', res: .3, fps: 20, depth: .1, add: true, P: [W * .45, .62], C: C('#a8f4ff') },
        'back',
        { depth: .55, draw: g => { hillPath(g, A, 1010, 62, .0021, 31); g.fillStyle = vgrad(g, 940, 1090, ['#1c5a7a', '#06223c']); g.fill(); const cs = ['#ff6f7d', '#ffa552', '#c86bff', '#ff5fae', '#ffd05a', '#4fe0c0']; const r = rnd(8); for (let i = 0; i < 17; i++) { const x = W * (i + .5) / 17 + (r() - .5) * 60, edge = Math.abs(x / W - .5) * 2; coral(g, x, 1035 + r() * 20, .55 + edge * .75 + r() * .25, mix(cs[i % 6], '#0d4a78', .26), i + 5); } for (const x of [.015, .06, .94, .985]) kelp(g, W * x, 470 - Math.abs(x - .5) * 120, x * 100 | 0, '#0f6a5e'); } },
        { depth: .9, draw: g => { hillPath(g, A, 1064, 20, .003, 50); g.fillStyle = vgrad(g, 1040, 1100, ['#c9b98a', '#5a6a70']); g.globalAlpha = .75; g.fill(); g.globalAlpha = 1; vignette(g, A, .5, '#010c1e'); } }
      ]
    };
  },

  atesbocegi(A) {
    const { W, H } = A;
    return {
      layers: [
        { depth: .04, draw: g => { sky(g, A, [[0, '#071426'], [.4, '#0e2f42'], [.7, '#1f5a58'], [1, '#4d8a68']]); stars(g, A, 420, 600, 21, .9); moon(g, W * .72, 230, 74, { c: '#f4fbe8', shade: '#b9cdb4', halo: '#8adfc4' }); } },
        { depth: .12, draw: g => { hillPath(g, A, 700, 70, .0017, 5); g.fillStyle = vgrad(g, 620, 850, ['#2a6660', '#1a4a4a']); g.fill(); const h = hillPath(g, A, 760, 40, .0022, 9); g.fillStyle = '#164244'; g.fill(); forest(g, A, { groundAt: h, h: 130, c: '#123a3e', seed: 5, gap: 24 }); } },
        { fx: 'fog', res: .25, fps: 12, depth: .2, P: [600, 960, .6, .01, .0016], C: C('#8fd8b8') },
        { depth: .35, draw: g => { for (const [x, s, k] of [[.07, 1.1, 3], [.21, .8, 6], [.83, .9, 9], [.95, 1.2, 12]]) { const X = W * x; tree(g, X, 930, 150 * s, -1.57, 34 * s, '#0a2226', { seed: k, depth: 4, spread: .42 }); const r = rnd(k); for (let i = 0; i < 1500; i++) { const a = r() * 6.28, d = Math.sqrt(r()) * (.72 + .3 * Math.sin(a * 5 + k) + .12 * Math.sin(a * 11)); g.fillStyle = mix('#0d3030', '#2a6a52', r() * .7); g.beginPath(); g.ellipse(X + Math.cos(a) * d * 210 * s, 930 - 450 * s + Math.sin(a) * d * 180 * s, 6 + r() * 8, 4 + r() * 5, r() * 3, 0, 7); g.fill(); } } } },
        'back',
        { depth: .55, draw: g => { const h = hillPath(g, A, 925, 34, .0016, 22); g.fillStyle = vgrad(g, 880, 1090, ['#1b5244', '#07201e']); g.fill(); grass(g, A, h, 74, ['#1f6a4c', '#17543f', '#2c8058', '#114236'], 8, 3.4); const r = rnd(5); for (let i = 0; i < 90; i++) { const x = r() * W, y = h(x) - 20 - r() * 46, c = ['#ffd6f0', '#fff3b0', '#c8e6ff', '#ffb0b8'][r() * 4 | 0]; g.fillStyle = mix(c, '#1b5244', .3); for (let k = 0; k < 5; k++) { g.beginPath(); g.ellipse(x + Math.cos(k * 1.257) * 5, y + Math.sin(k * 1.257) * 5, 4.4, 3, k * 1.257, 0, 7); g.fill(); } } } },
        { depth: .95, draw: g => { grass(g, A, 1092, 190, ['#06201c', '#08302a', '#041814'], 3, 4.6); vignette(g, A, .5, '#010a0a'); } }
      ]
    };
  },

  ramazan(A) {
    const { W, H } = A, cx = W * .52, by = 850, gold = '#ffcf7a', L = [];
    const dome = (g, x, y, r, c, squash = .92) => { g.fillStyle = c; g.beginPath(); g.ellipse(x, y, r, r * squash, 0, Math.PI, 0); g.fill(); g.fillStyle = gold; g.fillRect(x - 1.5, y - r * squash - r * .32, 3, r * .34); g.beginPath(); g.arc(x, y - r * squash - r * .36, r * .07 + 2, .6, 5.4); g.lineWidth = 2.4; g.strokeStyle = gold; g.stroke(); };
    const minaret = (g, x, y, h, w, c) => { g.fillStyle = vgrad(g, y - h, y, [c, mix(c, '#ffb35a', .16)]); g.fillRect(x - w / 2, y - h, w, h); for (const t of [.5, .76]) { g.fillStyle = mix(c, '#ffd08a', .3); g.beginPath(); g.moveTo(x - w * 1.25, y - h * t); g.lineTo(x + w * 1.25, y - h * t); g.lineTo(x + w * .6, y - h * t + w * 1.1); g.lineTo(x - w * .6, y - h * t + w * 1.1); g.fill(); g.fillStyle = gold; g.globalAlpha = .9; g.fillRect(x - w * 1.2, y - h * t - 3, w * 2.4, 3); g.globalAlpha = 1; glow(g, x, y - h * t, w * 5, gold, .45); } g.fillStyle = mix(c, '#4a6a90', .5); g.beginPath(); g.moveTo(x - w * .62, y - h); g.lineTo(x, y - h - w * 5.4); g.lineTo(x + w * .62, y - h); g.fill(); g.fillStyle = gold; g.fillRect(x - 1.2, y - h - w * 6.4, 2.4, w * 1.1); };
    // Mahya: iki minare arasına ampullerle yazı
    const m0 = cx - 330, m1 = cx + 330, my = by - 500; { const { pts, w } = bulbText(A.opt.mahya || 'HOŞ GELDİN RAMAZAN'), st = Math.min(8.4, (m1 - m0 - 50) / w), x0 = cx - w * st / 2; pts.forEach(([a, b], i) => { const x = x0 + a * st, u = (x - m0) / (m1 - m0); L.push({ x, y: my + 6 + Math.sin(u * Math.PI) * 26 + b * st * 1.12, s: st * .92, halo: 2.3, tile: T.dot, c: hex('#ffd98a'), ph: (i * 7.3) % 6.28, sp: .9, min: .78, core: true, depth: .3 }); }); }
    return {
      lights: L, layers: [
        { depth: .04, draw: g => { sky(g, A, [[0, '#0a1138'], [.35, '#1c2a6a'], [.62, '#54488e'], [.8, '#b0688a'], [1, '#f0a070']]); stars(g, A, 460, 640, 31, 1); const x = W * .17, y = 215, r = 92; glow(g, x, y, 480, '#ffe9b0', .3); const c = document.createElement('canvas'); c.width = c.height = 400; const q = c.getContext('2d'); q.fillStyle = '#fff1c4'; q.beginPath(); q.arc(200, 200, 184, 0, 7); q.fill(); q.globalCompositeOperation = 'destination-out'; q.beginPath(); q.arc(272, 172, 158, 0, 7); q.fill(); g.drawImage(c, x - r, y - r, 2 * r, 2 * r); } },
        { depth: .12, draw: g => { hillPath(g, A, 770, 40, .0015, 3); g.fillStyle = vgrad(g, 720, 880, ['#6a4c86', '#a0607e']); g.fill(); const r = rnd(4); for (let x = -40; x < W + 40;) { const w = 24 + r() * 46, h = 34 + r() * 92; g.fillStyle = mix('#53407a', '#7a5082', r()); g.fillRect(x, 800 - h, w, h + 90); for (let k = 0; k < 5; k++) if (r() < .6) { g.fillStyle = `rgba(255,205,130,${.4 + r() * .5})`; g.fillRect(x + 5 + r() * (w - 14), 806 - h + r() * h * .8, 4, 6); } x += w + 1; } for (const [x, s] of [[.1, .36], [.86, .42]]) { minaret(g, W * x - 90 * s, 800, 330 * s, 15 * s, '#54407a'); minaret(g, W * x + 90 * s, 800, 330 * s, 15 * s, '#54407a'); g.fillStyle = '#54407a'; g.fillRect(W * x - 75 * s, 800 - 90 * s, 150 * s, 100 * s); dome(g, W * x, 800 - 88 * s, 68 * s, '#5c4684'); } } },
        { depth: .3, draw: g => { const c = '#2a2456', l = '#3a3270'; glow(g, cx, by - 130, 620, '#ffb35a', .34); for (const [x, h] of [[-330, 560], [330, 560], [-500, 430], [500, 430]]) minaret(g, cx + x, by + 10, h, 25, c);
          g.strokeStyle = 'rgba(255,220,150,.28)'; g.lineWidth = 1.5; for (const o of [-5, 82]) { g.beginPath(); g.moveTo(m0, my + o - 4); g.quadraticCurveTo(cx, my + 50 + o, m1, my + o - 4); g.stroke(); }
          for (const [x, y, r] of [[-205, 100, 58], [205, 100, 58], [-120, 150, 66], [120, 150, 66], [-275, 74, 40], [275, 74, 40]]) { g.fillStyle = c; g.fillRect(cx + x - r, by - y, 2 * r, y + 10); dome(g, cx + x, by - y + 2, r, l); } g.fillStyle = c; g.fillRect(cx - 145, by - 236, 290, 250); g.fillRect(cx - 320, by - 74, 640, 90); dome(g, cx, by - 232, 142, vgrad(g, by - 370, by - 230, ['#56509a', '#322b66']), .94);
          for (let i = 0; i < 13; i++) { const x = cx - 132 + i * 22; g.fillStyle = gold; g.beginPath(); g.roundRect(x - 5, by - 226, 10, 20, [5, 5, 0, 0]); g.fill(); } for (const [y, n, sp, w, h] of [[-150, 5, 50, 20, 40], [-62, 11, 54, 24, 48]]) for (let i = 0; i < n; i++) { const x = cx + (i - (n - 1) / 2) * sp; glow(g, x, by + y + h / 2, w * 1.7, gold, .32); g.fillStyle = vgrad(g, by + y, by + y + h, ['#fff0c0', '#ffae4a']); g.beginPath(); g.moveTo(x - w / 2, by + y + h); g.lineTo(x - w / 2, by + y + h * .3); g.quadraticCurveTo(x, by + y - h * .22, x + w / 2, by + y + h * .3); g.lineTo(x + w / 2, by + y + h); g.fill(); } } },
        'back',
        { depth: .55, draw: g => { g.fillStyle = '#181640'; const r = rnd(12); g.fillRect(-50, 900, W + 100, 230); for (let x = -50; x < W + 50;) { const w = 70 + r() * 80, h = 40 + r() * 80, y = 910 - h; g.fillStyle = mix('#1c1a48', '#2a2258', r()); g.fillRect(x, y, w, h + 200); g.fillStyle = mix('#5a3050', '#3a2450', r()); g.beginPath(); g.moveTo(x - 6, y); g.lineTo(x + w / 2, y - 26 - r() * 14); g.lineTo(x + w + 6, y); g.fill(); for (let k = 0; k < 6; k++) if (r() < .55) { const wx = x + 10 + (k % 3) * (w - 20) / 3, wy = y + 16 + (k / 3 | 0) * 40; glow(g, wx + 6, wy + 9, 26, '#ffc06a', .35); g.fillStyle = '#ffcf80'; g.beginPath(); g.roundRect(wx, wy, 12, 19, [6, 6, 0, 0]); g.fill(); } x += w + 3; } g.fillStyle = vgrad(g, 985, 1090, ['rgba(12,10,36,0)', '#0c0a24']); g.fillRect(-50, 980, W + 100, 150); vignette(g, A, .4, '#050418'); } }
      ]
    };
  },

  ipek(A) {
    return { layers: [{ fx: 'silk', res: .5, fps: 30, depth: .04, ritim: true, P: [640, 250, 1.05], C: C('#5b8cff', '#a56bff', '#ff8f6b', '#ffd9b0', '#04060f') }, 'back', { depth: .06, draw: g => vignette(g, A, .4, '#010207') }] };
  },

  ask(A) {
    const { W, H } = A;
    const balloon = (g, x, y, s, a, b) => { const q = g.createRadialGradient(x - s * .3, y - s * .35, s * .1, x, y, s * 1.1); q.addColorStop(0, mix(a, '#ffffff', .5)); q.addColorStop(.6, a); q.addColorStop(1, mix(a, '#4a1040', .45)); const shape = () => { g.beginPath(); g.moveTo(x, y + s * 1.18); g.bezierCurveTo(x - s * 1.55, y + s * .1, x - s * 1.1, y - s * 1.15, x - s * .42, y - s * .98); g.bezierCurveTo(x - s * .16, y - s * .92, x, y - s * .72, x, y - s * .6); g.bezierCurveTo(x, y - s * .72, x + s * .16, y - s * .92, x + s * .42, y - s * .98); g.bezierCurveTo(x + s * 1.1, y - s * 1.15, x + s * 1.55, y + s * .1, x, y + s * 1.18); }; shape(); g.fillStyle = q; g.fill(); g.save(); shape(); g.clip(); g.strokeStyle = rgba(b, .55); g.lineWidth = s * .12; for (const k of [-.75, -.3, .3, .75]) { g.beginPath(); g.moveTo(x, y + s * 1.18); g.quadraticCurveTo(x + k * s * 1.5, y, x + k * s * .8, y - s * 1.1); g.stroke(); } g.restore(); g.strokeStyle = '#5a2a3a'; g.lineWidth = 1.6; for (const d of [-1, 1]) { g.beginPath(); g.moveTo(x + d * s * .15, y + s * 1.04); g.lineTo(x + d * s * .11, y + s * 1.42); g.stroke(); } g.fillStyle = '#7a4326'; g.beginPath(); g.roundRect(x - s * .14, y + s * 1.42, s * .28, s * .2, s * .04); g.fill(); glow(g, x, y + s * 1.24, s * .3, '#ffd27a', .8); };
    return {
      layers: [
        { depth: .03, draw: g => { sky(g, A, [[0, '#5a3a8c'], [.3, '#b0589e'], [.55, '#f5829a'], [.75, '#ffb59a'], [1, '#ffe0b8']]); glow(g, W * .5, 760, 780, '#ffe9c0', .85); stars(g, A, 160, 330, 5, .6); } },
        { fx: 'clouds', res: .5, fps: 6, depth: .06, P: [.5, .002, 60, 860, .006, W * .5, 740], C: C('#ffd9d2', '#b86aa8', '#ffd59a') },
        { depth: .16, draw: g => { for (const [y, c, s, a] of [[830, '#c0689a', 4, 60], [885, '#9a4c8a', 7, 46]]) { hillPath(g, A, y, a, .0017, s); g.fillStyle = c; g.fill(); } } },
        { depth: .22, bob: 9, draw: g => { balloon(g, W * .72, 330, 88, '#ff4f77', '#ffd0dc'); balloon(g, W * .9, 540, 44, '#ff8a5a', '#fff0d0'); } }, { depth: .3, bob: -12, draw: g => { balloon(g, W * .2, 420, 66, '#c850b0', '#ffd6f4'); balloon(g, W * .43, 230, 36, '#ff6f8f', '#fff'); } },
        'back',
        { depth: .6, draw: g => { const h = hillPath(g, A, 965, 30, .0016, 14); g.fillStyle = vgrad(g, 930, 1090, ['#6a2f6c', '#2e1238']); g.fill(); grass(g, A, h, 40, ['#7a3a78', '#4e2256', '#93508a'], 2, 4); const x = W * .335, y = h(x) + 6; tree(g, x - 150, y + 10, 118, -1.5, 30, '#2a1030', { seed: 4, depth: 7, spread: .52 }); const r = rnd(6); for (let i = 0; i < 1000; i++) { const t = r() * 6.28, d = Math.sqrt(r()) * 13.5, hx = Math.pow(Math.sin(t), 3) * 16, hy = -(13 * Math.cos(t) - 5 * Math.cos(2 * t) - 2 * Math.cos(3 * t) - Math.cos(4 * t)); g.fillStyle = mix(['#ff4f77', '#ff7f9a', '#e8336a', '#ffb0bc'][r() * 4 | 0], '#5a1a4a', r() * .4); g.beginPath(); g.ellipse(x - 142 + hx * d * .92, y - 330 + hy * d * .86, 8 + r() * 8, 6 + r() * 6, r() * 3, 0, 7); g.fill(); }
          g.fillStyle = '#1c0a24'; g.fillRect(x + 20, y - 40, 130, 7); g.fillRect(x + 32, y - 38, 6, 42); g.fillRect(x + 132, y - 38, 6, 42); g.fillRect(x + 20, y - 72, 130, 6); for (const [dx, hh, f] of [[70, 62, 1], [100, 54, -1]]) { g.beginPath(); g.arc(x + dx + f * 3, y - 42 - hh, 13, 0, 7); g.fill(); g.beginPath(); g.moveTo(x + dx - 17, y - 36); g.quadraticCurveTo(x + dx - 15, y - 34 - hh * .82, x + dx, y - 30 - hh * .82); g.quadraticCurveTo(x + dx + 15, y - 34 - hh * .82, x + dx + 17, y - 36); g.fill(); } g.beginPath(); g.ellipse(x + 91, y - 97, 10, 21, .25, 0, 7); g.fill(); vignette(g, A, .3, '#2a0a30'); } }
      ]
    };
  }
};
