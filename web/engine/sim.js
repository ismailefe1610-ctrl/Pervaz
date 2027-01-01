// Parçacık fiziği ve biriken yüzeyler.
import { T } from './atlas.js';
import { KINDS } from './themes.js';
import { hex, clamp, lerp, VH, program } from './gl.js';
import { SNOW_VS, SNOW_FS } from './shaders.js';
const R = Math.random, F = 12; // x y z s rot vr ph tile ci vx vy age

export class Ground {
  constructor(gl) {
    this.gl = gl; this.prog = program(gl, SNOW_VS, SNOW_FS); this.list = []; this.bins = []; this.settled = []; this.kind = null; this.max = 46; this.rate = 1; this.melt = .15; this.dirty = true;
    this.TW = 512; this.TH = 128; this.data = new Float32Array(this.TW * this.TH); this.tex = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, this.tex);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.R16F, this.TW, this.TH, 0, gl.RED, gl.FLOAT, null);
    for (const k of [gl.TEXTURE_MIN_FILTER, gl.TEXTURE_MAG_FILTER]) gl.texParameteri(gl.TEXTURE_2D, k, gl.LINEAR); for (const k of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, k, gl.CLAMP_TO_EDGE);
    this.vao = gl.createVertexArray(); gl.bindVertexArray(this.vao); this.buf = gl.createBuffer(); this.inst = new Float32Array(this.TH * 8); gl.bindBuffer(gl.ARRAY_BUFFER, this.buf); gl.bufferData(gl.ARRAY_BUFFER, this.inst.byteLength, gl.DYNAMIC_DRAW);
    for (let i = 0; i < 2; i++) { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, 4, gl.FLOAT, false, 32, i * 16); gl.vertexAttribDivisor(i, 1); } gl.bindVertexArray(null);
  }
  /** surfaces: [[id,x,y,w]] sanal birimde. Aynı kimlikli yüzeyin karı korunur. */
  setSurfaces(groundY, vw, surfaces, noMain) {
    const old = new Map(this.list.map(s => [s.id, s])); this.list = []; this.vw = vw;
    const add = (id, x, y, w, main) => {
      const n = main ? Math.min(512, Math.ceil(w / 5)) : Math.max(8, Math.min(200, Math.ceil(w / 5))), o = old.get(id); if (this.list.length >= this.TH) return;
      if (o && o.h.length === n) { o.x = x; o.y = y; o.w = w; this.list.push(o); return; }
      const cap = new Float32Array(n), h = new Float32Array(n), wide = main || w > 160;
      for (let i = 0; i < n; i++) { const u = i / (n - 1) * 2 - 1, X = i * 5; cap[i] = main ? .72 + .16 * Math.sin(X * .006 + 1) + .12 * Math.sin(X * .019 + 2.4) : wide ? .5 * Math.pow(1 - Math.pow(Math.abs(u), 14), .5) + .08 * Math.sin(X * .05) : .36 * Math.pow(Math.max(0, 1 - u * u), .42); }
      if (main && this.kind === 'solid') for (let i = 0; i < n; i++) h[i] = this.max * cap[i] * .16;
      this.list.push({ id, x, y, w, h, cap, main, n, sum: 1 });
    };
    if (!noMain) add('ground', 0, groundY, vw, true); for (const [id, x, y, w] of surfaces) add(id, x, y, w, false);
    const ids = new Set(this.list.map(s => s.id)); this.settled = this.settled.filter(p => ids.has(p.sid));
    this.bins = Array.from({ length: Math.ceil(vw / 32) + 1 }, () => []); for (const s of this.list) for (let b = Math.max(0, s.x / 32 | 0); b <= Math.min(this.bins.length - 1, (s.x + s.w) / 32 | 0); b++) this.bins[b].push(s);
    this.dirty = true;
  }
  hit(x, y0, y1) { if (x < 0 || x >= this.vw) return null; const b = this.bins[x / 32 | 0]; if (!b) return null; for (const s of b) if (x >= s.x && x <= s.x + s.w) { const i = clamp(Math.round((x - s.x) / s.w * (s.n - 1)), 0, s.n - 1), t = s.y - s.h[i]; if (y1 >= t && y0 <= t + 14 + (y1 - y0)) { this.col = i; return s; } } return null; }
  deposit(s, i, mass) { const c = s.cap[i] * this.max, room = 1 - s.h[i] / (c + .01); if (room <= 0) return; const cw = s.w / (s.n - 1), v = mass * this.rate / cw * Math.min(1, room * 1.6); s.h[i] += v * .4; if (i) s.h[i - 1] += v * .3; if (i < s.n - 1) s.h[i + 1] += v * .3; this.dirty = true; }
  settle(p) { this.settled.push(p); if (this.settled.length > 650) this.settled.shift(); }
  /** Yüzeyi kazır, kaldırılan miktarı döndürür. */
  carve(x, y, r, keep, only) { let m = 0; for (const s of only || this.list) { if (Math.abs(s.y - y) > 60 || x + r < s.x || x - r > s.x + s.w) continue; const a = Math.max(0, Math.floor((x - r - s.x) / s.w * (s.n - 1))), b = Math.min(s.n - 1, Math.ceil((x + r - s.x) / s.w * (s.n - 1))); for (let i = a; i <= b; i++) { const d = Math.abs(s.x + i / (s.n - 1) * s.w - x) / r, t = keep + (1 - keep) * d * d; if (t < 1) { m += s.h[i] * (1 - t); s.h[i] *= t; this.dirty = true; } } } return m; }
  kick(x, y, r, fn) { let n = 0; for (let i = this.settled.length - 1; i >= 0; i--) { const p = this.settled[i], dx = p.x - x, dy = p.y - y; if (dx * dx + dy * dy < r * r) { this.settled.splice(i, 1); fn(p); if (++n > 24) break; } } return n; }
  step(dt) {
    this.t = (this.t || 0) + dt; if (this.t < .12) return; const k = this.t; this.t = 0;
    for (const s of this.list) { const h = s.h; for (let i = 1; i < s.n; i++) { const d = h[i] - h[i - 1]; if (d > 2.2) { h[i] -= (d - 2.2) * .3; h[i - 1] += (d - 2.2) * .3; } else if (d < -2.2) { h[i] -= (d + 2.2) * .3; h[i - 1] += (d + 2.2) * .3; } else { h[i] -= d * .012; h[i - 1] += d * .012; } }
      const m = this.melt * k * .06; if (m > 0) for (let i = 0; i < s.n; i++) h[i] = Math.max(0, h[i] - m); }
    this.dirty = true;
  }
  draw(vw, t, px, tint, shade) {
    if (this.kind !== 'solid' || !this.list.length) return; const gl = this.gl;
    if (this.dirty) { this.list.forEach((s, r) => this.data.set(s.h, r * this.TW)); gl.bindTexture(gl.TEXTURE_2D, this.tex); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, this.TW, this.list.length, gl.RED, gl.FLOAT, this.data); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, true); this.dirty = false; }
    this.list.forEach((s, r) => this.inst.set([s.x, s.y + (s.main ? 0 : 2), s.w, this.max + 10, r, s.n, s.main ? 14 : 2, s.main ? 0 : 1], r * 8));
    gl.useProgram(this.prog.p); gl.bindVertexArray(this.vao); gl.bindBuffer(gl.ARRAY_BUFFER, this.buf); gl.bufferSubData(gl.ARRAY_BUFFER, 0, this.inst, 0, this.list.length * 8);
    const u = this.prog.u; gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.tex); gl.uniform2f(u.uView, vw, VH); gl.uniform1f(u.uT, t); gl.uniform1f(u.uPx, px); gl.uniform3fv(u.uTint, tint); gl.uniform3fv(u.uShade, shade);
    gl.drawArraysInstanced(gl.TRIANGLE_STRIP, 0, 4, this.list.length); gl.bindVertexArray(null);
  }
  drawPile(b) { for (const p of this.settled) b.push(p.x, p.y, p.w, p.s, p.rot, p.tile, 0, p.c[0], p.c[1], p.c[2], p.a); }
}

/** Kısa ömürlü parçacıklar: patlama, sıçrama, savrulma. */
export class Transients {
  constructor() { this.a = []; }
  add(p) { if (this.a.length < 2600) this.a.push(Object.assign({ x: 0, y: 0, vx: 0, vy: 0, g: 0, drag: 0, life: 1, t: 0, s: 8, w: 0, grow: 0, rot: 0, vr: 0, tile: 0, add: 0, c: [1, 1, 1], a: 1, front: true, aim: false }, p)); }
  step(dt, wind) { const a = this.a; let n = 0; for (let i = 0; i < a.length; i++) { const p = a[i]; p.t += dt; if (p.t >= p.life || p.y > VH + 60) continue; if (p.t > 0) { const k = Math.exp(-p.drag * dt); p.vx *= k; p.vy = p.vy * k + p.g * dt; p.x += (p.vx + (p.windy ? wind * p.windy : 0)) * dt; p.y += p.vy * dt; p.rot = p.aim ? Math.atan2(p.vy, p.vx) : p.rot + p.vr * dt; p.s += p.grow * dt; if (p.on) p.on(p, dt); } a[n++] = p; } a.length = n; }
  draw(b, front) { for (const p of this.a) if (p.front === front && p.t > 0) { const u = p.t / p.life, f = p.fade === 'in' ? Math.min(1, u * 6) * (1 - u) : u > .5 ? (1 - u) * 2 : 1, tw = p.twinkle ? .55 + .45 * Math.sin(p.t * 38 + p.twinkle) : 1; b.push(p.x, p.y, p.w ? p.w * p.s : p.s, p.s, p.rot, p.tile, p.add, p.c[0], p.c[1], p.c[2], p.a * f * tw); } }
}

export class Particles {
  constructor(cfg, vw, quality) { this.k = KINDS[cfg.kind] || KINDS.snow; this.vw = vw; this.cap = Math.min(2400, Math.ceil(this.k.n * 2 * Math.min(1.6, vw / 1920) * 2.4) + 8); this.d = new Float32Array(this.cap * F); this.n = 0; this.set(cfg, quality); for (let i = 0; i < this.cap; i++) this.spawn(i, true); this.n = this.want(0); }
  set(cfg, quality = 1) { this.cfg = cfg; this.q = quality; this.cols = (cfg.color ? [cfg.color] : this.k.colors).map(hex); this.tiles = this.k.tiles.map(t => T[t]); this.glow = this.k.glow && hex(this.k.glow); }
  want(burst) { return Math.min(this.cap, Math.round(this.k.n * this.cfg.amount * 2 * Math.min(1.6, this.vw / 1920) * this.q * (1 + burst * 1.4))); }
  spawn(i, any) {
    const d = this.d, o = i * F, k = this.k, z = R(), big = Math.pow(z, 2.1), mv = k.move; d[o + 2] = z; d[o + 3] = lerp(k.size[0], k.size[1], big) * this.cfg.size; d[o + 4] = R() * 6.28; d[o + 5] = (R() - .5) * 2 * k.spin; d[o + 6] = R() * 6.28;
    d[o + 7] = this.tiles[k.tiles.length > 3 && k.move === 'fall' && k.settle === 'solid' ? (d[o + 3] < 9 ? (R() * 3 | 0) : (R() * this.tiles.length | 0)) : R() * this.tiles.length | 0]; d[o + 8] = R() * this.cols.length | 0; d[o + 9] = d[o + 10] = 0; d[o + 11] = R() * 10;
    const pad = 120; d[o] = R() * (this.vw + pad * 2) - pad; d[o + 1] = any ? R() * VH : mv === 'rise' ? VH + 30 + R() * 80 : -40 - R() * 120;
    if (mv === 'wander') { d[o + 1] = k.low ? VH * (1 - Math.pow(R(), 1.4) * (1 - k.low)) : R() * VH; if (!any) d[o + 11] = 0; }
  }
  step(dt, w) { // w: {wind, burst, mouse, ground, tr, t, target}
    const want = this.want(w.burst); while (this.n < want) this.spawn(this.n++, false); if (this.n > want) this.n = Math.max(want, this.n - Math.ceil(300 * dt));
    const d = this.d, k = this.k, mv = k.move, sp = this.cfg.speed * (mv === 'fall' ? 1 + w.burst * .7 : 1), wind = (w.wind + this.cfg.wind * 260) * (mv === 'rise' ? .35 : mv === 'wander' ? .25 : 1), m = w.mouse, mr = 150, t = w.t, vw = this.vw, solid = k.settle === 'solid', dense = Math.max(.35, this.cfg.amount * 2);
    for (let i = 0; i < this.n; i++) {
      const o = i * F, z = d[o + 2]; let vx, vy = lerp(k.vy[0], k.vy[1], z) * sp; const y0 = d[o + 1];
      if (mv === 'wander') { const a = d[o + 6] + t * .25; vx = Math.sin(a * 1.7 + z * 9) * vy + Math.sin(a * .6) * vy * .8 + wind * .2 + (k.drift || 0); vy = Math.cos(a * 1.3 + z * 5) * vy * .8;
        if (w.target) { const p = w.target(i, this.n); const dx = p[0] - d[o], dy = p[1] - d[o + 1]; vx = vx * .12 + dx * 2; vy = vy * .12 + dy * 2; } else if (k.pulse && m.on && k.low) { const dx = m.x - d[o], dy = m.y - d[o + 1], q = Math.hypot(dx, dy); if (q < 420 && q > 46) { vx += dx / q * 46; vy += dy / q * 46; } } }
      else if (mv === 'rain') vx = wind * 2.6 * (.6 + z * .5); else vx = wind * (.45 + z * .6) + Math.sin(t * (.5 + z * .5) + d[o + 6]) * k.sway * (.4 + z * .6);
      if (m.on && mv !== 'rain') { const dx = d[o] - m.x, dy = d[o + 1] - m.y, q = dx * dx + dy * dy; if (q < mr * mr) { const f = 1 - Math.sqrt(q) / mr; d[o + 9] += (m.vx * .5 + dx * 2.2) * f * dt * 6; d[o + 10] += (m.vy * .5 + dy * 2.2) * f * dt * 6; } }
      const dr = Math.exp(-2.4 * dt); d[o + 9] *= dr; d[o + 10] *= dr;
      d[o] += (vx + d[o + 9]) * dt; const y1 = d[o + 1] = y0 + (vy + d[o + 10]) * dt; d[o + 4] += d[o + 5] * dt * sp; d[o + 11] += dt;
      if (d[o] < -130) d[o] += vw + 250; else if (d[o] > vw + 130) d[o] -= vw + 250;
      if (mv === 'rise') { if (y1 < -70) this.spawn(i, false); continue; } if (mv === 'wander') { if (y1 < -40 || y1 > VH + 40) this.spawn(i, false); continue; }
      if (k.settle && w.ground && z > .3) {
        const s = w.ground.hit(d[o], y0, y1);
        if (s) {
          if (solid) { const f = d[o + 3]; w.ground.deposit(s, w.ground.col, Math.max(f * f, 24) * (.085 / dense) * (s.main ? 1 : 1.5) * (1 + w.burst * 2.2)); this.spawn(i, false); }
          else if (k.settle === 'splash') { if (R() < (s.main ? .5 : .8)) { const n = 1 + R() * 2 | 0; for (let q = 0; q < n; q++) w.tr.add({ x: d[o], y: s.y - 2, vx: (R() - .5) * 150 + wind * .2, vy: -60 - R() * 150, g: 700, life: .28 + R() * .16, s: 2 + R() * 2.6, tile: T.flake, c: this.cols[0], a: .75 }); if (s.main && R() < .5) w.tr.add({ x: d[o], y: s.y + 2, s: 5, w: 2.6, grow: 34, life: .3, tile: T.ring, c: this.cols[0], a: .4 }); } this.spawn(i, false); }
          else if (s.main || w.ground.settled.filter(q => q.sid === s.id).length < 7) { const h = s.h[w.ground.col], sz = d[o + 3]; w.ground.settle({ sid: s.id, x: d[o], y: s.y - h * .8 - sz * .16, s: sz * (.45 + R() * .3), w: sz * (.8 + R() * .3), rot: (R() - .5) * 1.1, tile: d[o + 7], c: this.cols[d[o + 8]], a: this.cfg.opacity }); w.ground.deposit(s, w.ground.col, sz * 1.5); this.spawn(i, false); }
        }
      }
      if (y1 > VH + 50) this.spawn(i, false);
    }
  }
  draw(b, front, t, wind) {
    const d = this.d, k = this.k, al = (k.alpha || 1) * this.cfg.opacity, rain = k.move === 'rain', slope = rain ? Math.atan2(-(wind + this.cfg.wind * 260) * 2.3, 1700) : 0;
    for (let i = 0; i < this.n; i++) {
      const o = i * F, z = d[o + 2]; if ((z >= .5) !== front) continue; const c = this.cols[d[o + 8]] || this.cols[0], s = d[o + 3]; let w = s, h = s, a = al * (.45 + .55 * z), rot = d[o + 4];
      if (rain) { h = 50 + z * 100; w = s * 2.4; rot = slope; a = al * (.25 + z * .75); } if (k.flip) w *= .22 + .78 * Math.abs(Math.cos(t * (1.1 + z) + d[o + 6])); if (k.move === 'rise' && !k.flicker) rot = Math.sin(t * .8 + d[o + 6]) * k.spin;
      if (k.pulse) { const q = .5 + .5 * Math.sin(t * (1 + z) + d[o + 6] * 3); a *= 1 - k.pulse + k.pulse * q * q; a *= Math.min(1, d[o + 11]); } if (k.flicker) a *= .6 + .4 * Math.sin(t * 9 + d[o + 6] * 7);
      if (this.glow) b.push(d[o], d[o + 1], s * 3.2, s * 3.2, 0, T.dot, 1, this.glow[0], this.glow[1], this.glow[2], .34 * a);
      if (k.pulse === 1) b.push(d[o], d[o + 1], s * 2.6, s * 2.6, 0, T.dot, 1, c[0], c[1], c[2], a * .28);
      b.push(d[o], d[o + 1], w, h, rot, d[o + 7], k.add || 0, c[0], c[1], c[2], a);
    }
  }
}
