// Bir tarifi ekrana koyan sahne: video/renk filtresi/kenar karartma + motor. Duvar kağıdı sayfası ve uygulama önizlemesi ortak kullanır.
import { Engine, baseId } from './engine.js';
import { Widgets } from './widgets.js';
import { efektler } from './efekt.js';
/** Video sade ise doğrudan oynatılır (en az güç); efekt, kadraj ya da boyama varsa motorun içinden geçer. */
const videoGL = (c, o) => { const b = c.base; return !!(efektler(c).length || o.mask || b.canli || b.px || b.py || (b.zoom || 1) !== 1 || b.don || b.aynaX || b.aynaY || b.sigdir); };
export class Stage {
  constructor(root, { preview = false, overlay = false, dataUrl, onError } = {}) { this.root = root; this.preview = preview; this.overlay = overlay; this.dataUrl = dataUrl; this.onError = onError; this.w = overlay ? null : new Widgets(root, { demo: preview }); this.power = { paused: false, fps: 30, scale: 1 }; root.style.overflow = 'hidden'; if (getComputedStyle(root).position === 'static') root.style.position = 'relative'; this.ro = new ResizeObserver(() => { clearTimeout(this.rt); this.rt = setTimeout(() => this.cfg && this.set(this.cfg, this.opt, true), 250); }); this.ro.observe(root); }
  size() { const d = devicePixelRatio; return [Math.max(2, Math.round(this.root.clientWidth * d)), Math.max(2, Math.round(this.root.clientHeight * d))]; }
  async set(cfg, opt = {}, resized) {
    this.w?.setItems(cfg.items);
    const seq = this.seq = (this.seq || 0) + 1; this.cfg = cfg; this.opt = opt; const video = cfg.base.type === 'video' && !this.overlay, gl = video && videoGL(cfg, opt), key = JSON.stringify([gl, baseId(cfg.base), cfg.fx.blur, opt.mahya, opt.mask, this.size()]);
    if (key === this.key && this.engine) { this.engine.apply(cfg); this.filters(); this.engine.dirty = true; return; }
    const box = document.createElement('div'), canvas = document.createElement('canvas'); box.style.cssText = 'position:absolute;inset:0;opacity:0;transition:opacity .7s'; canvas.style.cssText = 'position:absolute;inset:0;width:100%;height:100%'; let vid = null;
    if (video) { vid = document.createElement('video'); Object.assign(vid, { src: this.dataUrl(cfg.base.src), loop: true, crossOrigin: 'anonymous', muted: !cfg.base.sound, autoplay: true, playsInline: true }); vid.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;object-fit:cover' + (gl ? ';opacity:0' : ''); vid.ontimeupdate = () => { const b = this.cfg.base, s = isFinite(vid.duration) ? vid.duration || 0 : 1e6, a = Math.min(b.bas || 0, s - .3), z = b.bit && b.bit > a + .2 ? b.bit : 0; const don = () => { vid.currentTime = Math.max(0, a); }; if (z && vid.currentTime >= z || vid.currentTime < a - .3) don(); else if (z && z - vid.currentTime < .4 && !vid.paused) { clearTimeout(vid.kes); vid.kes = setTimeout(() => { if (!vid.paused && vid.currentTime > z - .12) don(); }, (z - vid.currentTime) * 1000 / vid.playbackRate); } }; if (this.cur?.vid && this.cur.vid.src === vid.src) vid.currentTime = this.cur.vid.currentTime; vid.onerror = () => this.onError?.('Video oynatılamadı. MP4 (H.264) ya da WebM dene.'); box.append(vid); }
    box.append(canvas); this.root.append(box); let e;
    try { e = new Engine(canvas, { transparent: video && !gl, overlay: this.overlay, preview: this.preview }); e.power = { ...this.power }; e.sound = this.sound; await e.load(cfg, { ...opt, size: this.size(), dataUrl: this.dataUrl, vid: gl ? vid : null }); }
    catch (x) { box.remove(); e?.destroy(); this.onError?.(x.message); console.error(x); return; }
    if (seq !== this.seq || this.dead) { box.remove(); e.destroy(); return; }
    const old = this.cur; if (this.surf) e.setSurfaces(this.surf); e.onNewYear = y => this.onNewYear?.(y); e.onLost = () => { this.key = ''; if (!this.dead && this.engine === e) setTimeout(() => this.set(this.cfg, this.opt), 800); };
    this.key = key; this.engine = e; this.cur = { box, e, vid }; this.filters(); e.setPower(this.power); e.frame(.016); if (vid) this.power.paused ? vid.pause() : vid.play().catch(() => { });
    requestAnimationFrame(() => box.style.opacity = 1); if (old) { old.e.power.paused = true; setTimeout(() => { old.e.destroy(); if (old.vid) { old.vid.pause(); old.vid.removeAttribute('src'); old.vid.load(); } old.box.remove(); }, 760); }
  }
  filters() { const f = this.cfg.fx, a = []; if (f.brightness !== 1) a.push(`brightness(${f.brightness})`); if (f.contrast !== 1) a.push(`contrast(${f.contrast})`); if (f.saturation !== 1) a.push(`saturate(${f.saturation})`); if (f.hue) a.push(`hue-rotate(${f.hue}deg)`); const { box, vid } = this.cur; box.style.filter = a.join(' ') || ''; if (vid) { vid.style.filter = f.blur ? `blur(${f.blur}px)` : ''; vid.style.scale = f.blur ? 1.05 : ''; vid.playbackRate = this.cfg.base.rate || 1; vid.volume = this.cfg.base.sound || 0; vid.muted = !this.cfg.base.sound; }
    if (f.vignette && !this.overlay) { this.vg ||= box.appendChild(document.createElement('div')); if (this.vg.parentNode !== box) box.append(this.vg); this.vg.style.cssText = `position:absolute;inset:0;background:radial-gradient(ellipse at center,transparent 45%,rgba(0,0,0,${f.vignette}) 115%)`; } else { this.vg?.remove(); this.vg = null; } }
  setPower(p) { this.power = { ...this.power, ...p }; if ('paused' in p) this.w?.pause(p.paused); this.engine?.setPower(p); const v = this.cur?.vid; if (v && 'paused' in p) p.paused ? v.pause() : v.play().catch(() => { }); }
  setSurfaces(s) { this.surf = s; this.engine?.setSurfaces(s); }
  destroy() { this.dead = true; this.w?.destroy(); this.ro.disconnect(); if (this.cur) { this.cur.e.destroy(); this.cur.vid?.pause(); this.cur.box.remove(); } }
}
