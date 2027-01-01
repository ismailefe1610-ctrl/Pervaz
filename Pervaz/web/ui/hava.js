// Şehir seçimi. Şehri yalnızca kullanıcı seçer; internete uygulama çıkar, bu sayfa değil.
import { S, h, on, post, save, toast, toggle, bindS } from './core.js';
let waiting = null; on('cities', m => waiting?.(m)); export const watchers = new Set();
on('weather', m => { S.hava = m.data; watchers.forEach(f => f(m.data)); });
export function cityPicker() {
  const box = h('div', { class: 'sehir' });
  const draw = editing => {
    const c = S.settings.weather.city; if (c?.ad && !editing) { box.replaceChildren(h('div', { class: 'ay' }, h('div', {}, h('span', { class: 'et' }, c.ad), h('small', {}, S.hava ? 'Yarım saatte bir yenilenir.' : 'Hava bilgisi bekleniyor.')), h('div', { class: 'kn' }, h('button', { class: 'btn ince', onclick: () => draw(true) }, 'Değiştir'), h('button', { class: 'btn ince', onclick: () => { S.settings.weather.city = false; S.hava = null; save(true); watchers.forEach(f => f(null)); draw(); } }, 'Kapat')))); return; }
    const list = h('div', { class: 'cip' }), inp = h('input', { type: 'text', placeholder: 'Şehir ya da ilçe yaz', maxlength: '60', 'aria-label': 'Şehir' }), btn = h('button', { class: 'btn' }, 'Ara');
    box.replaceChildren(h('form', { class: 'ara2', onsubmit: e => { e.preventDefault(); const q = inp.value.trim(); if (q.length < 2) { inp.focus(); return; } btn.disabled = true; list.replaceChildren('Aranıyor'); waiting = m => { btn.disabled = false; if (m.error) { list.replaceChildren(); toast(m.error, true); return; } list.replaceChildren(...(m.list?.length ? m.list.map(x => h('button', { type: 'button', onclick: () => { S.settings.weather.city = { ad: x.ad, lat: x.lat, lon: x.lon }; S.hava = null; save(true); draw(); } }, h('b', {}, x.ad), x.yer ? ' ' + x.yer : '')) : ['Bulunamadı. Başka bir yazım dene.'])); }; post('city', { q }); } }, inp, btn), list,
      h('p', { class: 'kucuk' }, 'Yazdığın şehir ve yaklaşık konumu Open-Meteo hava servisine gönderilir. Şehir seçmezsen Pervaz internete bağlanmaz.')); if (editing) inp.focus();
  }; draw(); const f = () => { if (!box.isConnected) { watchers.delete(f); return; } if (!box.querySelector('form')) draw(); }; watchers.add(f); return box;
}
export const weatherSettings = () => [cityPicker(), toggle('Gerçek havaya göre yağsın', bindS('weather.live'), 'Şehrinde kar yağıyorsa masaüstünde de kar, yağmur varsa yağmur yağar. Hava açıkken yağış durur.'), h('p', { class: 'kucuk' }, 'Hava verisi: Open-Meteo.com')];
