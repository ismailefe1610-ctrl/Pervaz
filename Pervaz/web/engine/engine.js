// Pervaz görüntü motoru: bir tarif alır, bir tuvale çizer. Hem masaüstünde hem uygulamanın önizlemesinde aynı kod çalışır.
import { VH, createGL, program, texture, target, FULL_VS, Batch, clamp, lerp, hex } from './gl.js';
import { buildAtlas, T } from './atlas.js';
import { FX, PHOTO_FS } from './shaders.js';
import { SCENES } from './scenes.js';
import { setPixelScale } from './art.js';
import { Ground, Transients, Particles } from './sim.js';
import { Events } from './specials.js';
import { KINDS, PALETTES } from './themes.js';
import { Props } from './props.js';
import { kaynak, efektler, EFEKT } from './efekt.js';

const M = 36; // paralaks payı
const LAYER_FS = `in vec2 v; out vec4 o; uniform sampler2D uTex; uniform vec4 uMap; uniform float uAdd,uA; void main(){ vec4 t=texture(uTex, v*uMap.xy+uMap.zw)*uA; o=vec4(t.rgb,t.a*(1.-uAdd)); }`;
const LAYER_VS = FULL_VS;

export class Engine {
  constructor(canvas, { transparent = false, overlay = false, preview = false } = {}) {
    this.canvas = canvas; this.overlay = overlay; this.preview = preview; this.transparent = transparent || overlay; const gl = this.gl = createGL(canvas, this.transparent);
    this.batch = new Batch(gl); this.atlas = texture(gl, Engine.atlasCanvas ||= buildAtlas(), { mip: true }); this.layerProg = program(gl, LAYER_VS, LAYER_FS); this.progs = {};
    this.t = Math.random() * 40; this.mouse = { x: 0, y: 0, vx: 0, vy: 0, on: false, px: 0, py: 0, tx: 0, ty: 0 }; this.power = { paused: false, fps: 30, scale: 1 }; this.layers = []; this.parts = []; this.tr = new Transients(); this.burst = 0; this.running = true; this.surf = null; this.bands = null; this.quality = 1;
    canvas.addEventListener('webglcontextlost', e => { e.preventDefault(); this.lost = true; this.onLost?.(); });
  }

  // ---------- Kurulum ----------
  async load(cfg, opt = {}) {
    this.cfg = cfg; this.opt = opt; this.resize(); const key = JSON.stringify([baseId(cfg.base), cfg.fx.blur, opt.mahya]);
    if (key !== this.baseKey) { this.baseKey = key; this.freeLayers(); this.tr.a = []; this.target = null; if (this.ev) { this.ev.list = []; this.ev.bolts = []; this.ev.next = {}; this.ev.gust = 0; } if (this.ground) { this.ground.settled = []; this.ground.list = []; this.surfKey = ''; } this.scene = { layers: [], lights: [] }; if (!this.overlay) { if (cfg.base.type === 'scene') this.buildScene(cfg.base.scene); else if (cfg.base.type === 'gradient') this.scene.layers = [this.fxLayer({ fx: 'gradient', res: .25, fps: 20, depth: 0, P: [cfg.base.speed ?? 1, cfg.base.style ?? 0], C: (cfg.base.colors || ['#1b2a6b', '#7a3fa0', '#ff8a6a']).map(hex) })]; else if (cfg.base.type === 'image') await this.loadPhoto(cfg); else if (opt.vid) this.loadVideo(opt); } }
    this.apply(cfg);
  }
  /** Tarifin canlı değişebilen kısımları (kaydırıcılar) */
  apply(cfg) {
    this.cfg = cfg; const g = this.ground ||= new Ground(this.gl), solid = cfg.particles.some(p => KINDS[p.kind]?.settle === 'solid'); this.ev ||= new Events(this);
    const kind = solid ? 'solid' : 'pile'; if (g.kind !== kind) { g.kind = kind; g.list = []; g.settled = []; this.surfKey = ''; } g.max = cfg.ground.max; g.rate = cfg.ground.rate; g.melt = cfg.ground.melt;
    const keep = this.parts; this.parts = cfg.particles.slice(0, 6).filter(p => KINDS[p.kind]).map((p, i) => { const o = keep.find(x => x && x.k === KINDS[p.kind] && x.vw === this.vw && x.cfg.size === p.size); if (o) { keep[keep.indexOf(o)] = null; o.set(p, this.quality); return o; } return new Particles(p, this.vw, this.quality); });
    this.buildGarland(); this.applySurfaces(); (this.props ||= new Props(this)).set(this.overlay ? [] : cfg.items, cfg.play, this.overlay ? null : cfg.terrain); this.dirty = true; this.sakin = 0;
  }
  freeLayers() { const gl = this.gl; this.dropFlats(); this.view = ''; for (const l of this.scene?.layers || []) { if (l.tex) gl.deleteTexture(l.tex); if (l.rt) { gl.deleteTexture(l.rt.tex); gl.deleteFramebuffer(l.rt.fb); } if (l.src) { gl.deleteTexture(l.src.tex); gl.deleteFramebuffer(l.src.fb); } } for (const f of [this.photo, this.sonraki]) if (f) { gl.deleteTexture(f.tex); if (f.mask) gl.deleteTexture(f.mask); } this.photo = this.sonraki = null; this.slaytNo = (this.slaytNo || 0) + 1; }
  prog(name) { return this.progs[name] ||= program(this.gl, FULL_VS, FX[name]); }

  buildScene(name) {
    const gl = this.gl, k = this.k, A = { W: this.vw, H: VH, M, opt: this.opt }, s = this.scene = (SCENES[name] || SCENES.yilbasi)(A); s.lights ||= [];
    const w = Math.ceil((this.vw + 2 * M) * k), h = Math.ceil((VH + 2 * M) * k); this.lw = w; this.lh = h; setPixelScale(k);
    const c = document.createElement('canvas'); c.width = w; c.height = h; const g = c.getContext('2d');
    s.layers = s.layers.map(l => { if (l === 'back') return l; if (l.draw) { g.setTransform(1, 0, 0, 1, 0, 0); g.clearRect(0, 0, w, h); g.setTransform(k, 0, 0, k, M * k, M * k); g.globalAlpha = 1; g.globalCompositeOperation = 'source-over'; g.filter = 'none'; l.draw(g); return { depth: l.depth, bob: l.bob, tex: texture(gl, c) }; }
      const f = this.fxLayer(l); if (l.bake) { this.runFx(f, 0); f.fx = null; } return f; });
    c.width = c.height = 0;
  }
  fxLayer(l) { const r = l.bake ? 1 : Math.min(1, l.res * (this.preview ? 1.5 : 1)); const o = { ...l, rt: target(this.gl, (this.vw + 2 * M) * this.k * r, (VH + 2 * M) * this.k * r), last: -9 }; if (l.fx === 'reflect') o.src = target(this.gl, (this.vw + 2 * M) * this.k * .6, (VH + 2 * M) * this.k * .6); return o; }
  runFx(l, t) {
    if (l.ritim) { const b = this.bands, q = b ? (b[1] + b[2] + b[3] + b[4] + b[5]) / 5 : 0; l.rt0 = (l.rt0 || 0) + (q - (l.rt0 || 0)) * (q > (l.rt0 || 0) ? .45 : .12); l.P[7] = l.rt0; }
    const gl = this.gl; if (l.src) { gl.bindFramebuffer(gl.FRAMEBUFFER, l.src.fb); gl.viewport(0, 0, l.src.w, l.src.h); gl.clearColor(0, 0, 0, 1); gl.clear(gl.COLOR_BUFFER_BIT); for (const q of this.scene.layers) { if (q === l) break; if (q !== 'back') this.blit(q.tex || q.rt.tex, [1, 0 - 1, 0, 1], q.add ? 1 : 0); } }
    const p = this.prog(l.fx), u = p.u; gl.bindFramebuffer(gl.FRAMEBUFFER, l.rt.fb); gl.viewport(0, 0, l.rt.w, l.rt.h); gl.disable(gl.BLEND); gl.useProgram(p.p);
    gl.uniform2f(u.uSize, this.vw + 2 * M, VH + 2 * M); gl.uniform2f(u.uOff, -M, -M); gl.uniform1f(u.uT, t); gl.uniform1f(u.uBoost, this.burst + (this.ev?.boost || 0)); const pf = l.pf ||= new Float32Array(8); pf.fill(0); for (let i = 0; i < (l.P?.length || 0); i++) pf[i] = l.P[i] || 0; gl.uniform1fv(u.P, pf); gl.uniform3fv(u.C, l.cf ||= new Float32Array((l.C || [[0, 0, 0]]).flat()));
    if (l.src) { gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, l.src.tex); gl.uniform1i(u.uTex, 0); }
    gl.drawArrays(gl.TRIANGLES, 0, 3); gl.enable(gl.BLEND); gl.bindFramebuffer(gl.FRAMEBUFFER, null); l.last = this.clock || 0;
  }
  // FBO dokuları y yönünde ters durur; map[1] < 0 ise çevrilir.
  blit(tex, map, add = 0, a = 1) { const gl = this.gl, u = this.layerProg.u; gl.useProgram(this.layerProg.p); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, tex); gl.uniform4f(u.uMap, ...map); gl.uniform1f(u.uAdd, add); gl.uniform1f(u.uA, a); gl.drawArrays(gl.TRIANGLES, 0, 3); }

  async loadPhoto(cfg) { const no = this.slaytNo; this.sira = 0; this.slaytT = 0; const f = await this.foto(cfg, cfg.base.src); if (no !== this.slaytNo) { this.gl.deleteTexture(f.tex); return; } this.photo = f; if (this.opt.mask) await this.setMask(this.opt.mask); }
  /** Videoyu doku olarak alır: efektler, kadraj ve boyama videoda da çalışır. */
  loadVideo(opt) { const c = document.createElement('canvas'); c.width = c.height = 2; this.photo = { tex: texture(this.gl, c), asp: 16 / 9, mask: null, vid: opt.vid }; if (opt.mask) this.setMask(opt.mask); }
  async foto(cfg, src) {
    const img = await loadImage(this.opt.dataUrl(src)); const max = Math.min(this.gl.getParameter(this.gl.MAX_TEXTURE_SIZE), Math.ceil(Math.max(this.vw, VH) * this.k * 1.35), 4096), s = Math.min(1, max / Math.max(img.width, img.height)), c = document.createElement('canvas'); c.width = Math.round(img.width * s); c.height = Math.round(img.height * s); const g = c.getContext('2d'); if (cfg.fx.blur) { g.filter = `blur(${cfg.fx.blur * c.height / 1080}px)`; const o = cfg.fx.blur * 2 * c.height / 1080; g.drawImage(img, -o, -o, c.width + 2 * o, c.height + 2 * o); } else g.drawImage(img, 0, 0, c.width, c.height);
    const f = { tex: texture(this.gl, c, { mip: true }), asp: c.width / c.height, mask: null }; c.width = c.height = 0; return f;
  }
  /** Slayt gösterisi: sıradaki fotoğraf arkada hazırlanır, sonra seçilen geçişle üste gelir. */
  slayt(dt) {
    const b = this.cfg.base, l = b.liste; if (b.type !== 'image' || !l?.length || this.slaytYuk) return; const hepsi = [b.src, ...l];
    if (this.sonraki) { this.gecisT += dt / (b.gecisSure || 1.6); if (this.gecisT >= 1) { const gl = this.gl; gl.deleteTexture(this.photo.tex); if (this.photo.mask) gl.deleteTexture(this.photo.mask); this.photo = this.sonraki; this.sonraki = null; this.slaytT = 0; if (this.sira === 0 && this.opt.mask) this.setMask(this.opt.mask); } return; }
    if (b.dur && !this.sira) { this.slaytT = 0; return; } this.slaytT = (this.slaytT || 0) + dt; if (!b.dur && this.slaytT < (this.preview ? Math.min(6, b.sure || 60) : b.sure || 60)) return;
    let n = b.dur ? 0 : (this.sira + 1) % hepsi.length; if (!b.dur && b.karisik && hepsi.length > 2) do n = Math.random() * hepsi.length | 0; while (n === this.sira); this.slaytYuk = true; const no = this.slaytNo;
    this.foto(this.cfg, hepsi[n]).then(f => { if (no !== this.slaytNo) { this.gl.deleteTexture(f.tex); return; } this.sira = n; this.sonraki = f; this.gecisT = 0; this.gecisTur = b.gecis === 'karisik' ? Math.random() * 4 | 0 : ({ erime: 0, perde: 1, daire: 2, doku: 3 })[b.gecis] || 0; }, () => { this.sira = n; this.slaytT = 0; }).finally(() => { this.slaytYuk = false; });
  }
  async setMask(src) { if (!this.photo) return; const s = typeof src === 'string' ? await loadImage(src) : src; if (this.photo.mask) this.gl.deleteTexture(this.photo.mask); this.gl.pixelStorei(this.gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); this.photo.mask = texture(this.gl, s); this.gl.pixelStorei(this.gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, true); this.sakin = 0; }

  buildGarland() {
    const q = this.cfg.garland; this.bulbs = []; this.wire = []; if (!q.on || this.overlay) return; const cols = (PALETTES[q.palette] || PALETTES.renkli).map(hex), n = Math.max(3, Math.round(this.vw / 330)), span = this.vw / n, big = q.style !== 'bulbs'; let idx = 0;
    for (let s = 0; s < n; s++) { const sag = 34 + (s * 37 % 5) * 6, m = big ? 5 : 9; let px, py; for (let i = 0; i <= 26; i++) { const u = i / 26, x = (s + u) * span, y = 2 + sag * 4 * u * (1 - u); if (i) this.wire.push([(px + x) / 2, (py + y) / 2, Math.hypot(x - px, y - py) + 1, Math.atan2(y - py, x - px)]); px = x; py = y; } for (let i = 0; i < m; i++) { const u = (i + .5) / m, x = (s + u) * span, y = 2 + sag * 4 * u * (1 - u), slope = sag * 4 * (1 - 2 * u) / span; this.bulbs.push([x, y, cols[idx % cols.length], idx, Math.atan(slope) * .4]); idx++; } }
  }

  // ---------- Dış dünya ----------
  setPower(p) { const was = this.power; this.power = { ...was, ...p }; if (was.scale !== this.power.scale) this.resize(); this.quality = clamp(.45 + this.power.scale * .55, .4, 1); for (const x of this.parts) x.q = this.quality; this.start(); }
  setSurfaces(s) { this.surf = s; this.sakin = 0; this.applySurfaces(); } // {w,h,ground,surfaces} fiziksel piksel
  applySurfaces() {
    const s = this.surf, k = s ? VH / s.h : 1; this.groundY = s ? s.ground * k : VH - (this.preview ? 0 : 48); const on = this.cfg.ground.on, list = on && s ? s.surfaces.map(([id, x, y, w]) => [id, x * k, y * k, w * k]) : [];
    const key = JSON.stringify([this.groundY, list, on, this.vw]); if (key === this.surfKey) return; this.surfKey = key; if (on) this.ground.setSurfaces(this.groundY, this.vw, list, false); else { this.ground.list = []; this.ground.bins = []; this.ground.settled = []; }
  }
  cursor(x, y, click) { if (this.sakin > 30 && this.loop) { this.next = 0; this.schedule(0); } this.sakin = 0; const m = this.mouse; m.nx = x * this.vw; m.ny = y * VH; m.on = true; m.idle = 0; if (click) this.click(m.nx, m.ny); }
  click(x, y) { if (this.props?.poke(x, y)) return; const p = this.parts[0]; if (!p) return; const k = p.k, solid = k.settle === 'solid'; for (let i = 0; i < 22; i++) { const a = Math.random() * 6.283, v = 90 + Math.random() * 260; this.tr.add({ x, y, vx: Math.cos(a) * v, vy: Math.sin(a) * v - 60, g: k.move === 'rise' || k.move === 'wander' ? -30 : 260, drag: 1.6, life: 1 + Math.random() * .8, s: lerp(k.size[0], k.size[1], .25 + Math.random() * .5), tile: solid ? T.flake : p.tiles[Math.random() * p.tiles.length | 0], c: p.cols[Math.random() * p.cols.length | 0], add: k.add || 0, vr: (Math.random() - .5) * 8 }); } }
  action(name) { this.sakin = 0; if (name === 'burst') { this.burstT = 20; if (this.cfg.extras.includes('sleigh')) this.ev.next.sleigh = Math.min(this.ev.next.sleigh ?? 9, 3); } else if (name === 'special') { this.ev.special(this.cfg.special); if (this.cfg.special === 'plow' && this.cfg.base.scene === 'kuzey') this.boostT = 12; } else if (name === 'newyear') this.ev.newYear(new Date().getFullYear() + 1); else this.ev.special(name); }
  resize() { const c = this.canvas, r = this.opt?.size || [c.clientWidth * devicePixelRatio || 1920, c.clientHeight * devicePixelRatio || 1080]; const s = this.power.scale; const vw = VH * r[0] / r[1]; c.width = Math.max(2, Math.round(r[0] * s)); c.height = Math.max(2, Math.round(r[1] * s)); this.view = ''; this.sakin = 0; if (this.vw && Math.abs(vw - this.vw) > 1) this.baseKey = ''; this.vw = vw; this.k ||= clamp(r[1] / VH, .3, 1.5); }

  // ---------- Döngü ----------
  start() { if (!this.running || this.power.paused || this.lost) { this.stopLoop(); return; } if (this.loop) return; this.loop = true; this.sakin = 0; this.lastT = performance.now(); this.next = 0; this.schedule(0); }
  stopLoop() { this.loop = false; clearTimeout(this.timer); cancelAnimationFrame(this.raf); }
  schedule(ms) { clearTimeout(this.timer); cancelAnimationFrame(this.raf); const ask = () => { this.raf = requestAnimationFrame(n => this.tick(n)); }; if (ms > 4) this.timer = setTimeout(ask, ms); else ask(); }
  tick(now) {
    if (!this.loop) return; const step = 1000 / this.power.fps; if (now < this.next - 3) { this.schedule(this.next - now - 14); return; } // kare hakkı henüz gelmedi
    this.next = Math.max(this.next + step, now + step * .5); const dt = Math.min(.1, (now - this.lastT) / 1000); this.lastT = now; const t0 = performance.now(); this.frame(dt); const cost = performance.now() - t0;
    this.cost = lerp(this.cost ?? cost, cost, .05); this.fpsReal = this.sakin > 30 ? this.power.fps : lerp(this.fpsReal ?? this.power.fps, 1 / Math.max(dt, .001), .08); // duran görüntüde seyrek uyan
    this.schedule(this.sakin > 30 ? 90 : this.next - now - cost - 14);
  }
  destroy() { this.running = false; this.stopLoop(); this.gl.getExtension('WEBGL_lose_context')?.loseContext(); }

  frame(dt) {
    if (!this.cfg || !this.ground) return; const { gl, batch: b, cfg, mouse: m } = this; this.t += dt; this.clock = this.t; const t = this.t;
    if (m.nx !== undefined) { m.vx = lerp(m.vx, clamp((m.nx - m.x) / Math.max(dt, .01), -1800, 1800), .5); m.vy = lerp(m.vy, clamp((m.ny - m.y) / Math.max(dt, .01), -1800, 1800), .5); m.x = m.nx; m.y = m.ny; m.idle = (m.idle || 0) + dt; if (m.idle > 6) m.on = false; }
    const tx = m.nx === undefined ? 0 : (m.x / this.vw - .5) * 2, ty = m.nx === undefined ? 0 : (m.y / VH - .5) * 2, e = 1 - Math.exp(-dt * 3); m.px += (tx - m.px) * e; m.py += (ty - m.py) * e;
    this.burstT = Math.max(0, (this.burstT || 0) - dt); this.burst += ((this.burstT > 0 ? 1 : 0) - this.burst) * Math.min(1, dt * 1.2); this.boostT = Math.max(0, (this.boostT || 0) - dt); this.ev.boost += ((this.boostT > 0 ? 1.2 : 0) - this.ev.boost) * Math.min(1, dt);
    const wind = Math.sin(t * .13) * 22 + Math.sin(t * .37 + 2) * 14 + this.ev.gust; this.wind = wind;
    // fizik
    const w = { wind, burst: this.burst, mouse: m, ground: cfg.ground.on ? this.ground : null, tr: this.tr, t, target: this.target }; for (const p of this.parts) p.step(dt, w); this.ground.step(dt); this.tr.step(dt, wind); this.ev.step(dt); this.props.step(dt);
    if (m.on && cfg.ground.on && !this.overlay && Math.abs(m.y - this.groundY) < 60 && Math.abs(m.vx) > 60) { if (this.ground.kind === 'solid') { const got = this.ground.carve(m.x, this.groundY, 34, .4, [this.ground.list[0]].filter(Boolean)); for (let i = 0; i < Math.min(6, got / 8); i++) this.tr.add({ x: m.x, y: this.groundY - 10, vx: m.vx * .35 + (Math.random() - .5) * 160, vy: -90 - Math.random() * 200, g: 600, life: .9, s: 4 + Math.random() * 7, tile: T.flake }); } else this.ground.kick(m.x, this.groundY - 14, 46, p => this.tr.add({ x: p.x, y: p.y, vx: m.vx * .4 + (Math.random() - .5) * 120, vy: -160 - Math.random() * 220, g: 260, drag: .8, life: 2.4, s: p.s * 1.6, w: p.w / p.s, vr: (Math.random() - .5) * 9, tile: p.tile, c: p.c })); }
    this.slayt(dt); const ef = this.overlay ? [] : efektler(cfg), son = ef.length > 0 || !!this.photo?.vid && cfg.fx.blur > 0, W = this.canvas.width, H = this.canvas.height; if (son) { if (!this.son || this.son.w !== W || this.son.h !== H) { this.sonSil(); this.son = target(gl, W, H); } } else if (this.son) this.sonSil();
    if (this.duragan(ef, tx, ty)) { this.sakin = (this.sakin || 0) + 1; if (this.sakin > 3) return; } else this.sakin = 0; // hiçbir şey kıpırdamıyorsa son kare ekranda kalır
    // canlı katmanlar kendi hızlarında yenilenir
    for (const l of this.scene.layers) if (l.fx && t - l.last >= 1 / (l.fps * (this.power.fps < 25 ? .7 : 1)) - .004) this.runFx(l, t);
    gl.bindFramebuffer(gl.FRAMEBUFFER, son ? this.son.fb : null); gl.viewport(0, 0, W, H); gl.clearColor(0, 0, 0, this.transparent ? 0 : 1); gl.clear(gl.COLOR_BUFFER_BIT);
    const par = cfg.fx.parallax * .95, zoom = cfg.fx.zoom ? 1 + cfg.fx.zoom * .06 * (1 + Math.sin(t * .05)) : 1; let backDone = false; const back = () => { if (backDone) return; backDone = true; b.begin(this.atlas, this.vw, 8, 8); this.ev.draw(false); this.tr.draw(b, false); for (const p of this.parts) p.draw(b, false, t, wind); b.flush(); };
    if (this.photo) { this.drawPhoto(t, par, this.photo); if (this.sonraki) this.drawPhoto(t, par, this.sonraki, this.gecisT * this.gecisT * (3 - 2 * this.gecisT)); }
    const view = `${(m.px * par).toFixed(3)},${(m.py * par).toFixed(3)},${zoom.toFixed(4)}`; this.still = view === this.view ? (this.still || 0) + 1 : 0; this.view = view; if (!this.still) this.flat = null; else if (this.still === 8) this.flatten(par, zoom);
    for (const l of this.flat || this.scene.layers) { if (l === 'back') { back(); continue; } if (l.flat) { gl.disable(gl.BLEND); if (l.over) gl.enable(gl.BLEND); this.blit(l.flat.tex, [1, -1, 0, 1]); gl.enable(gl.BLEND); } else this.drawLayer(l, par, zoom, t); }
    back(); b.begin(this.atlas, this.vw, 8, 8);
    for (const q of this.scene.lights) { const f = q.min + (1 - q.min) * (.5 + .5 * Math.sin(t * q.sp + q.ph)), d = (q.depth ?? .62) * par, x = q.x - m.px * M * d, y = q.y - m.py * M * d * .6, a = f * (q.a ?? 1); if (q.core) { const hl = q.s * (q.halo || 4.4); b.push(x, y, hl, hl, 0, T.dot, 1, q.c[0], q.c[1], q.c[2], a * .36); b.push(x, y, q.s, q.s, 0, T.flake, 0, lerp(q.c[0], 1, .35), lerp(q.c[1], 1, .35), lerp(q.c[2], 1, .35), .35 + a * .65); } else b.push(x, y, q.s, q.s, 0, q.tile, q.add ?? 1, q.c[0], q.c[1], q.c[2], a); }
    this.drawGarland(b, t); if (cfg.visualizer.on && !this.overlay) this.drawBars(b); this.props.draw();
    for (const p of this.parts) p.draw(b, true, t, wind); if (this.ground.kind === 'pile') this.ground.drawPile(b); b.flush();
    this.ground.draw(this.vw, t, VH / this.canvas.height, this.scene.tint || [.965, .98, 1], this.scene.shade || [.66, .75, .93]);
    b.begin(this.atlas, this.vw, 8, 8); this.tr.draw(b, true); this.ev.draw(true); b.flush(); if (son) this.bitir(ef, t, dt);
  }
  /** Parçacıksız, efektsiz, hareketsiz fotoğraf ya da boş ön katman: yeniden çizmeye gerek yok. */
  duragan(ef, tx, ty) {
    const c = this.cfg, f = this.photo, m = this.mouse, k = c.mask, par = c.fx.parallax * .95;
    if (!(f || this.overlay) || this.scene.layers.length || this.scene.lights.length || f?.vid || this.sonraki || ef.length || this.parts.length || this.tr.a.length || this.ev.list.length || this.ev.bolts.length || this.ev.flash > .001 || this.props.list.length) return false;
    if (f && (c.fx.zoom || f.mask && (k.water || k.sway || k.glow || k.akis))) return false;
    if (!this.overlay && (c.garland.on || c.visualizer.on) || this.ground.settled.length) return false;
    return (Math.abs(tx - m.px) + Math.abs(ty - m.py)) * par < .001;
  }
  sonSil() { if (this.son) { this.gl.deleteTexture(this.son.tex); this.gl.deleteFramebuffer(this.son.fb); this.son = null; } }
  /** Seçilen efektler tek geçişte uygulanır; gölgelendirici yalnızca açık olanları içerir. */
  bitir(ef, t, dt) {
    const gl = this.gl, ad = 'son:' + ef.join(), m = this.mouse, c = this.cfg; if (!this.progs[ad]) { for (const k of Object.keys(this.progs)) if (k.startsWith('son:')) { gl.deleteProgram(this.progs[k].p); delete this.progs[k]; } this.progs[ad] = program(gl, FULL_VS, kaynak(ef)); }
    const { p, u } = this.progs[ad], B = this.bands, bas = B ? Math.min(1, (B[0] + B[1] + B[2] + B[3]) / 3) : 0; this.vurus = lerp(this.vurus || 0, bas, bas > (this.vurus || 0) ? .5 : 1 - Math.exp(-dt * 7)); this.fx0 = lerp(this.fx0 ?? .5, m.on ? m.x / this.vw : .5, 1 - Math.exp(-dt * 8)); this.fy0 = lerp(this.fy0 ?? .5, m.on ? m.y / VH : .5, 1 - Math.exp(-dt * 8));
    gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.viewport(0, 0, this.canvas.width, this.canvas.height); gl.disable(gl.BLEND); gl.useProgram(p); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.son.tex); gl.uniform1i(u.uTex, 0); gl.uniform2f(u.uV, this.canvas.width, this.canvas.height); gl.uniform2f(u.uM, this.fx0, this.fy0); gl.uniform1f(u.uT, t % 3600); const mz = !!c.efekt?.nabiz?.m; gl.uniform1f(u.uB, mz ? this.vurus : 0); gl.uniform1f(u.uN, mz ? 0 : 1); gl.uniform1f(u.uBlur, this.photo?.vid ? c.fx.blur / 1080 * 1.6 : 0);
    ef.forEach((k, i) => { const e = c.efekt[k], v = EFEKT[k].v; gl.uniform2f(u['E' + i], e.g ?? v.g, e.a ?? v.a ?? 0); if (u['R' + i]) gl.uniform3fv(u['R' + i], hex(e.r || v.r || '#ffffff')); if (u['Q' + i]) gl.uniform3fv(u['Q' + i], hex(e.r2 || v.r2 || '#ffffff')); }); gl.drawArrays(gl.TRIANGLES, 0, 3); gl.enable(gl.BLEND);
  }
  drawLayer(l, par, zoom, t) { const m = this.mouse, W = this.vw + 2 * M, H = VH + 2 * M, ox = m.px * M * l.depth * par, oy = m.py * M * l.depth * par * .6 + (l.bob ? Math.sin(t * .35 + l.bob) * l.bob : 0), sx = this.vw / W / zoom, sy = VH / H / zoom, cx = (M + ox) / W + this.vw / W * (1 - 1 / zoom) / 2, cy = (M + oy) / H + VH / H * (1 - 1 / zoom) / 2; if (l.tex) this.blit(l.tex, [sx, sy, cx, cy]); else this.blit(l.rt.tex, [sx, -sy, cx, 1 - cy], l.add ? 1 : 0); }
  /** Fare durunca art arda gelen sabit katmanları tek dokuda birleştirir: kare başına çizilen piksel sayısı birkaç kat azalır. */
  flatten(par, zoom) {
    const gl = this.gl, out = []; let run = [], n = 0; const w = this.canvas.width, h = this.canvas.height; this.flats ||= []; if (this.flats.length && (this.flats[0].w !== w || this.flats[0].h !== h)) this.dropFlats();
    const end = () => { if (run.length < 2) out.push(...run); else { const f = this.flats[n] ||= target(gl, w, h); n++; gl.bindFramebuffer(gl.FRAMEBUFFER, f.fb); gl.viewport(0, 0, w, h); gl.clearColor(0, 0, 0, 0); gl.clear(gl.COLOR_BUFFER_BIT); for (const l of run) this.drawLayer(l, par, zoom, 0); out.push({ flat: f, over: out.length > 0 }); } run = []; };
    for (const l of this.scene.layers) if (l !== 'back' && !l.fx && !l.bob) run.push(l); else { end(); out.push(l); } end();
    gl.bindFramebuffer(gl.FRAMEBUFFER, this.son ? this.son.fb : null); gl.viewport(0, 0, w, h); this.flat = out;
  }
  dropFlats() { for (const f of this.flats || []) { this.gl.deleteTexture(f.tex); this.gl.deleteFramebuffer(f.fb); } this.flats = []; this.flat = null; }
  drawPhoto(t, par, f, gec = 1) { const gl = this.gl, p = this.progs.photo ||= program(gl, FULL_VS, PHOTO_FS), u = p.u, c = this.cfg, q = c.base, aci = (q.don || 0) * Math.PI / 180, ca = Math.cos(aci), sa = Math.sin(aci), dw = this.vw * Math.abs(ca) + VH * Math.abs(sa), dh = this.vw * Math.abs(sa) + VH * Math.abs(ca), ak = (c.mask.yon ?? 90) * Math.PI / 180, kb = c.fx.zoom, z = 1 + par * .05 + kb * .14 * (.5 + .5 * Math.sin(t * .06)); gl.useProgram(p.p); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, f.tex); const vd = f.vid; if (vd && vd.readyState >= 2 && vd.currentTime !== f.an) { f.an = vd.currentTime; f.asp = vd.videoWidth / vd.videoHeight || f.asp; gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, vd); } gl.uniform4f(u.uDon, ca, sa, dw * (q.aynaX ? -1 : 1), dh * (q.aynaY ? -1 : 1)); gl.uniform1f(u.uSig, q.sigdir ? 1 : 0); gl.uniform2f(u.uGec, this.gecisTur || 0, gec); gl.uniform4f(u.uAk, Math.cos(ak), Math.sin(ak), c.mask.akis || 0, .12 + .6 * (c.mask.hiz ?? .3)); gl.uniform1i(u.uTex, 0); gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, f.mask); gl.uniform1i(u.uMask, 1); gl.activeTexture(gl.TEXTURE0); gl.uniform1f(u.uHasMask, f.mask ? 1 : 0); gl.uniform2f(u.uView, this.vw, VH); gl.uniform1f(u.uAsp, f.asp); gl.uniform1f(u.uT, t); const fz = Math.max(q.sigdir ? .3 : 1, c.base.zoom || 1), va = dw / dh, sg = q.sigdir, sx = (va > f.asp ? (sg ? va / f.asp : 1) : (sg ? 1 : va / f.asp)) / (z * fz), sy = (va > f.asp ? (sg ? 1 : f.asp / va) : (sg ? f.asp / va : 1)) / (z * fz), lx = Math.abs(1 - sx) / 2, ly = Math.abs(1 - sy) / 2; gl.uniform1f(u.uZoom, z * fz); gl.uniform2f(u.uPan, clamp((c.base.px || 0) * 2 * lx * (sx > 1 ? -1 : 1) + this.mouse.px * .018 * par + kb * .02 * Math.sin(t * .043), -lx, lx), clamp((c.base.py || 0) * 2 * ly * (sy > 1 ? -1 : 1) + this.mouse.py * .014 * par + kb * .014 * Math.cos(t * .051), -ly, ly)); gl.uniform3f(u.uAmt, c.mask.water, c.mask.sway, c.mask.glow); gl.drawArrays(gl.TRIANGLES, 0, 3); }
  drawGarland(b, t) {
    const q = this.cfg.garland; if (!q.on || this.overlay) return; const tile = q.style === 'bulbs' ? T.bulb : T[q.style], n = this.bulbs.length, sp = q.speed, own = q.style === 'pumpkin' || q.style === 'fanus' || q.style === 'lantern', S = q.style === 'bulbs' ? 27 : own ? 46 : 32;
    for (const [x, y, l, r] of this.wire) b.push(x, y, l, 2.2, r, T.square, 0, .06, .09, .09, .92);
    for (const [x, y, c, i, r] of this.bulbs) { let f = 1; if (q.mode === 'twinkle') f = .3 + .7 * Math.pow(.5 + .5 * Math.sin(t * sp * (1.1 + (i * 7 % 5) * .32) + i * 2.4), 1.4); else if (q.mode === 'chase') f = (i + Math.floor(t * 3 * sp)) % 3 ? .2 : 1; else if (q.mode === 'fade') f = .5 + .5 * Math.sin(t * sp * .9 + i * .5); if (this.bands) f = Math.max(f * .5, this.bands[(i * 3) % 24]); const sw = Math.sin(t * .9 + i) * .05 + clamp(this.wind / 2600, -.3, .3), yy = y + S * .42; b.push(x, yy + 4, S * 5, S * 5, 0, T.dot, 1, c[0], c[1], c[2], f * .42); const k = own ? .72 + f * .28 : .34 + f * .66; if (own) b.push(x, yy, S, S, r - sw, tile, 0, k, k, k, 1); else { b.push(x, yy, S * .82, S, r - sw, tile, 0, c[0] * k, c[1] * k, c[2] * k, 1); b.push(x, yy + 3, S * .8, S * .8, 0, T.dot, 1, 1, 1, .9, f * .5); } }
  }
  drawBars(b) { const v = this.cfg.visualizer, c = hex(v.color || '#ffffff'), n = 32, B = this.bands, H = VH * v.height; if (!B) return; if (v.style === 'ring') { const cx = this.vw / 2, cy = 470, r = 170; for (let i = 0; i < 96; i++) { const j = i % 64 < 32 ? i % 32 : 31 - i % 32, h = 6 + B[j] * H, a = i / 96 * 6.283 - 1.57; b.push(cx + Math.cos(a) * (r + h / 2), cy + Math.sin(a) * (r + h / 2), h, 6, a, T.square, 0, c[0], c[1], c[2], .8); } return; } const m = v.style === 'mirror' ? 64 : 32, w = Math.min(this.vw * .62, 1400) / m; for (let i = 0; i < m; i++) { const j = m === 64 ? (i < 32 ? 31 - i : i - 32) : i, h = 5 + B[j] * H, x = this.vw / 2 + (i - m / 2 + .5) * w, y = this.groundY - 90; b.push(x, y - h / 2, w * .62, h, 0, T.square, 0, c[0], c[1], c[2], .78); b.push(x, y - h, w * 2.4, w * 2.4, 0, T.dot, 1, c[0], c[1], c[2], B[j] * .5); } }
  snapshot(w = 640, h = 360, q = .85) { this.sakin = 0; this.frame(.016); const c = document.createElement('canvas'); c.width = w; c.height = h; c.getContext('2d').drawImage(this.canvas, 0, 0, w, h); return c.toDataURL('image/jpeg', q); }
}
/** Arka planın kimliği: konum ve yakınlık gibi canlı ayarlar kimliği değiştirmez. */
export const baseId = ({ px, py, zoom, don, aynaX, aynaY, sigdir, rate, sound, bas, bit, sure, gecis, gecisSure, karisik, dur, ...b }) => b;
export function loadImage(src) { return new Promise((ok, no) => { const i = new Image(); i.crossOrigin = 'anonymous'; i.onload = () => ok(i); i.onerror = () => no(new Error('Görsel açılamadı')); i.src = src; }); }
