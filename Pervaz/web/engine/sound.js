// Ortam sesleri: hiçbir ses dosyası yok, hepsi anında üretilir.
export class Ambient {
  constructor() { this.kind = 'none'; this.vol = 0; }
  set(kind, vol) { if (kind === this.kind && Math.abs(vol - this.vol) < .001) return; const re = kind !== this.kind; this.kind = kind; this.vol = vol; if (vol <= 0 || (kind === 'none' && !this.ctx)) { this.stop(); return; } if (!this.ctx) { this.ctx = new AudioContext(); this.out = this.ctx.createGain(); this.out.gain.value = 0; this.out.connect(this.ctx.destination); this.noiseBuf(); } this.ctx.resume(); this.out.gain.setTargetAtTime(vol * vol, this.ctx.currentTime, .6); if (re || !this.nodes) this.build(); }
  noiseBuf() { const c = this.ctx, b = this.buf = c.createBuffer(1, c.sampleRate * 5, c.sampleRate), d = b.getChannelData(0); let p = 0; for (let i = 0; i < d.length; i++) { const w = Math.random() * 2 - 1; p = (p + .035 * w) / 1.035; d[i] = p * 2.6 + w * .12; } for (let i = 0; i < 4000; i++) { const f = i / 4000; d[d.length - 4000 + i] = d[d.length - 4000 + i] * (1 - f) + d[i] * f; } }
  noise(type, f, q, g, lfoRate = 0, lfoDepth = 0, gRate = 0, gDepth = 0) { const c = this.ctx, s = c.createBufferSource(), fl = c.createBiquadFilter(), gn = c.createGain(); s.buffer = this.buf; s.loop = true; s.playbackRate.value = .9 + Math.random() * .2; fl.type = type; fl.frequency.value = f; fl.Q.value = q; gn.gain.value = g; s.connect(fl).connect(gn).connect(this.bus); s.start(0, Math.random() * 4); this.nodes.push(s); if (lfoRate) this.lfo(lfoRate, lfoDepth, fl.frequency); if (gRate) this.lfo(gRate, gDepth, gn.gain); }
  lfo(rate, depth, param) { const o = this.ctx.createOscillator(), g = this.ctx.createGain(); o.frequency.value = rate; g.gain.value = depth; o.connect(g).connect(param); o.start(); this.nodes.push(o); }
  tone(f0, f1, dur, vol, type = 'sine', when = 0, pan = 0) { if (!this.ctx || this.ctx.state !== 'running') return; const c = this.ctx, t = c.currentTime + when, o = c.createOscillator(), g = c.createGain(), p = c.createStereoPanner(); o.type = type; o.frequency.setValueAtTime(f0, t); o.frequency.exponentialRampToValueAtTime(Math.max(20, f1), t + dur); g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(vol, t + dur * .15); g.gain.exponentialRampToValueAtTime(.0001, t + dur); p.pan.value = pan; o.connect(g).connect(p).connect(this.out); o.start(t); o.stop(t + dur + .05); }
  burst(f, dur, vol, type = 'lowpass', when = 0, pan = 0) { if (!this.ctx || this.ctx.state !== 'running') return; const c = this.ctx, t = c.currentTime + when, s = c.createBufferSource(), fl = c.createBiquadFilter(), g = c.createGain(), p = c.createStereoPanner(); s.buffer = this.buf; fl.type = type; fl.frequency.setValueAtTime(f, t); fl.frequency.exponentialRampToValueAtTime(Math.max(40, f * .25), t + dur); g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(.0001, t + dur); p.pan.value = pan; s.connect(fl).connect(g).connect(p).connect(this.out); s.start(t, Math.random() * 3, dur + .1); }
  build() {
    this.clear(); const c = this.ctx; this.bus = c.createGain(); this.bus.gain.value = 0; this.bus.gain.setTargetAtTime(1, c.currentTime, .8); this.bus.connect(this.out); this.nodes = []; const R = Math.random, every = (min, max, fn) => { const go = () => { this.timers.push(setTimeout(() => { if (c.state === 'running') fn(); go(); }, (min + R() * (max - min)) * 1000)); if (this.timers.length > 60) this.timers.splice(0, 30); }; go(); };
    switch (this.kind) {
      case 'wind': this.noise('bandpass', 420, .8, .55, .07, 220, .11, .3); this.noise('bandpass', 900, 3, .12, .13, 380, .19, .1); break;
      case 'rain': this.noise('highpass', 1400, .4, .5); this.noise('lowpass', 500, .3, .35, 0, 0, .09, .08); break;
      case 'waves': this.noise('lowpass', 620, .3, .5, .085, 380, .085, .42); this.noise('highpass', 2300, .3, .1, 0, 0, .085, .09); break;
      case 'night': this.noise('lowpass', 260, .3, .3); every(.5, 1.6, () => { const f = 4100 + R() * 500, p = R() * 2 - 1; for (let i = 0; i < 4; i++) this.tone(f, f, .045, .05, 'sine', i * .065, p); }); break;
      case 'birds': this.noise('lowpass', 400, .3, .16, 0, 0, .1, .06); every(1.2, 5, () => { const n = 2 + R() * 5 | 0, f = 2200 + R() * 1900, p = R() * 2 - 1; for (let i = 0; i < n; i++) this.tone(f * (1 + R() * .3), f * (.8 + R() * .5), .08 + R() * .1, .07, 'sine', i * .14, p); }); break;
      case 'leaves': this.noise('bandpass', 2400, .5, .16, .12, 900, .15, .11); this.noise('bandpass', 420, .7, .24, .06, 160, .1, .14); break;
      case 'fire': this.noise('lowpass', 340, .4, .6, 0, 0, .5, .14); every(.05, .5, () => this.burst(1800 + R() * 3500, .02 + R() * .05, .14 + R() * .3, 'bandpass', 0, R() - .5)); break;
      case 'space': for (const [f, g] of [[55, .12], [82.6, .07], [110.4, .045], [164.6, .025]]) { const o = c.createOscillator(), n = c.createGain(); o.frequency.value = f; n.gain.value = g; o.connect(n).connect(this.bus); o.start(); this.nodes.push(o); this.lfo(.03 + R() * .06, g * .6, n.gain); } this.noise('bandpass', 260, 1.4, .14, .04, 130); break;
      case 'deep': this.noise('lowpass', 210, 1, .8, .05, 80); every(1.5, 6, () => { for (let i = 0; i < 4 + R() * 6; i++) this.tone(300 + R() * 400, 800 + R() * 700, .07, .035, 'sine', i * .07 + R() * .04, R() - .5); }); break;
    }
  }
  thunder() { this.burst(900, .3, .5, 'lowpass', .25); this.burst(260, 3.2, 1.1, 'lowpass', .4); }
  boom(pan) { this.burst(500, .7, .55, 'lowpass', .28, pan * .7); this.burst(5000, .9, .05, 'highpass', .55, pan * .7); }
  whale() { this.tone(180, 95, 3, .16); this.tone(110, 240, 2.4, .12, 'sine', 3.4); this.tone(220, 130, 2.6, .1, 'sine', 6.4); }
  engine(sec) { for (let i = 0; i < sec * 11; i++) this.tone(62 + Math.random() * 6, 48, .1, .05, 'sawtooth', i / 11); }
  clear() { for (const t of this.timers || []) clearTimeout(t); this.timers = []; for (const n of this.nodes || []) try { n.stop(); } catch { } this.nodes = null; this.bus?.disconnect(); }
  pause(p) { if (this.ctx) p ? this.ctx.suspend() : this.ctx.resume(); }
  stop() { this.vol = 0; if (!this.ctx) return; this.clear(); this.ctx.close(); this.ctx = null; }
}
