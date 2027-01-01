// Masaüstünde çalışan sayfa. Kararları uygulama (PowerGuard) verir, burası sadece uygular.
import { Stage } from './engine/stage.js';
import { resolve, merge } from './engine/themes.js';
import { WIDGET_DEFAULTS, parseWeather, sky } from './engine/widgets.js';
import { muzikIster } from './engine/efekt.js';
import { Ambient } from './engine/sound.js';

const overlay = new URLSearchParams(location.search).has('katman'), host = window.chrome?.webview, post = m => host?.postMessage(m), DATA = 'https://veri.pervaz.example/', $ = id => document.getElementById(id);
if (overlay) document.body.className = 'k';
const sound = new Ambient(), stage = new Stage($('s'), { overlay, dataUrl: s => DATA + s, onError: m => post({ t: 'log', text: m }) }), widgets = stage.w; let weather = null;
stage.sound = { boom: p => sound.boom(p), thunder: () => sound.thunder(), whale: () => sound.whale(), engine: s => sound.engine(s) };
stage.onNewYear = y => widgets?.greet(y);
globalThis.pervaz = stage; let conf = null, power = { paused: false, fps: 30, scale: 1 }, relief = 1, slow = 0, calm = 0, wait = 40;

function config(m) {
  conf = m; let c = resolve(m.id, m.recipe, m.over); const s = m.settings || {}, d = s.desktop || {};
  c = realSky(c, s.weather); if (overlay) c = { ...c, particles: c.particles.slice(0, 1).map(p => ({ ...p, amount: p.amount * (d.overlayAmount ?? .45) })), extras: [], efekt: {}, garland: { ...c.garland, on: false }, visualizer: { ...c.visualizer, on: false } };
  const mask = m.recipe?.hasMask ? `${DATA}duvar-kagitlari/${m.id}/maske.png?${m.recipe.rev || 0}` : null;
  stage.set(c, { mask, mahya: c.mahya }); const so = s.sound || {}; if (!overlay) { sound.set(so.on && m.primary ? c.sound : 'none', so.on && m.primary ? so.volume ?? .4 : 0); widgets.setGlobal(merge(WIDGET_DEFAULTS, s.widgets || {}), m.id); night(); ritim(); }
  const W = t => !overlay && widgets.has(t); post({ t: 'need', media: W('muzik') || W('dalga') || !overlay && !!d.muzikRenk, sistem: W('sistem'), audio: !overlay && (W('dalga') || c.base.scene === 'ipek' && c.base.type === 'scene' || d.muzikRenk && d.muzikVur !== false || c.visualizer.on || muzikIster(c) || (c.garland.on && !!c.garland.music)) });
}
/** "Şarkının rengine bürünsün": kapaktaki iki renk alt köşelerden sahneye yayılır. */
let parca = null, vurus = 0;
function ritim() { const d = conf?.settings?.desktop || {}, on = !overlay && d.muzikRenk && parca?.caliyor, el = $('m'); if (!el) return; if (on) { el.style.setProperty('--a', parca.a); el.style.setProperty('--b', parca.b); } el.style.opacity = on ? (d.muzikGuc ?? .5) * .8 : 0; }
/** "Gerçek havaya göre yağsın": dışarıda ne yağıyorsa masaüstünde de o yağar. */
function realSky(c, set) {
  if (!set?.live || !weather) return c; const k = sky(weather.kod)[0], heavy = [55, 65, 67, 75, 82, 86, 95, 96, 99].includes(weather.kod), kind = k === 'kar' ? 'snow' : k === 'yagmur' || k === 'firtina' ? 'rain' : null, rest = c.particles.filter(p => p.kind !== 'snow' && p.kind !== 'rain');
  if (!kind) return { ...c, particles: rest }; const old = c.particles.find(p => p.kind === kind), p = { size: 1, speed: 1, opacity: 1, color: '', wind: Math.min(.6, weather.ruz / 70), ...old, kind, amount: heavy ? .85 : .45 }; return { ...c, particles: [p, ...rest].slice(0, 4), extras: k === 'firtina' && !c.extras.includes('lightning') ? [...c.extras, 'lightning'] : c.extras };
}
function night() { const n = conf?.settings?.desktop?.night, h = new Date().getHours(), on = n?.on && (n.from > n.to ? h >= n.from || h < n.to : h >= n.from && h < n.to); $('n').style.opacity = on ? n.level ?? .35 : 0; }
if (!overlay) setInterval(night, 60000);

let odak = false, odakT; /** Odak sayacı çalışırken sahne bulanıklaşır, geçiş bitince tamamen durur. */
function odakla(on) { const s = $('s'); clearTimeout(odakT); s.style.transition = 'filter 1.6s ease'; s.style.filter = on ? 'blur(14px) brightness(.62) saturate(.8)' : 'none'; if (on) odakT = setTimeout(() => { odak = true; applyPower(); }, 1700); else { odak = false; applyPower(); setTimeout(() => { if (!odak) s.style.filter = ''; }, 1700); } }
function applyPower() { stage.setPower({ paused: power.paused || odak, fps: power.fps, scale: power.scale * relief }); sound.pause(power.paused); }
// Akıllı kalite: ekran kartı yetişemiyorsa çözünürlüğü kademeli düşür.
setInterval(() => { const e = stage.engine; if (!e || power.paused || conf?.settings?.power?.adaptive === false) return; slow = e.fpsReal < power.fps * .62 || e.cost > 14 ? slow + 1 : 0; if (slow >= 4 && relief > .5) { relief *= .8; slow = 0; calm = 0; applyPower(); post({ t: 'log', text: `akilli kalite: cozunurluk %${Math.round(relief * 100)}` }); }
  else if (relief < 1 && !slow && ++calm > wait) { relief = Math.min(1, relief / .8); calm = 0; wait = Math.min(1200, wait * 2); applyPower(); } }, 3000); // rahatlayınca geri yükselt

host?.addEventListener('message', ({ data: m }) => {
  switch (m.t) {
    case 'config': config(m); break;
    case 'weather': { const was = weather?.kod; weather = parseWeather(m.data); widgets?.setWeather(weather); if (conf?.settings?.weather?.live && was !== weather?.kod) config(conf); break; }
    case 'odak': odakla(m.on); break;
    case 'media': parca = m.d; widgets?.setMedia(m.d); ritim(); break;
    case 'sistem': widgets?.setSystem(m); break;
    case 'not': widgets?.setNote(m.metin); break;
    case 'env': stage.setSurfaces(m); break;
    case 'power': power = { paused: m.paused, fps: m.fps, scale: m.scale }; applyPower(); break;
    case 'cursor': { const x = m.x / devicePixelRatio, y = m.y / devicePixelRatio, u = m.click && widgets?.button(x, y); widgets?.hover(x, y); if (u) { post({ t: 'medya', c: u.dataset.m }); break; } } stage.engine?.cursor(m.x / (innerWidth * devicePixelRatio), m.y / (innerHeight * devicePixelRatio), m.click && conf?.settings?.desktop?.click !== false); break;
    case 'action': if (stage.engine && !power.paused) { if (overlay && m.name !== 'burst') return; stage.engine.action(m.name); } break;
    case 'audio': if (stage.engine) stage.engine.bands = m.b; widgets?.bands(m.b); if (parca?.caliyor && conf?.settings?.desktop?.muzikRenk && conf.settings.desktop.muzikVur !== false) { const q = (m.b[1] + m.b[2] + m.b[3] + m.b[4]) / 4; vurus += (q - vurus) * .3; $('m').style.opacity = ((conf.settings.desktop.muzikGuc ?? .5) * (.55 + .7 * vurus)).toFixed(2); } break;
  }
});
post({ t: 'ready' });
