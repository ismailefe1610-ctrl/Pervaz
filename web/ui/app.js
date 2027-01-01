import { S, on, post, save, h, icon, LOGO, thumb, allWalls, toast, confirm, bindS, slider, toggle, select, color, text, cards, chips, get, put, DEFAULTS, DATA } from './core.js';
import { THEMES, SPECIALS, SCENE_NAMES, resolve, merge, byId } from '../engine/themes.js';
import { POSITIONS, CLOCK_STYLES, parseWeather } from '../engine/widgets.js';
import { Stage } from '../engine/stage.js';
import { describe, surprise } from './describe.js';
import { openEditor, pickedInEditor, slaytEkle } from './editor.js';
import { adaSayfasi } from './ada.js';
import { weatherSettings, watchers } from './hava.js';

const main = document.getElementById('main'), nav = document.getElementById('nav'); let page = '', leave = null, selected = null;
const PAGES = { galeri: ['Galeri', galeri], atolye: ['Atölye', atolye], masa: ['Masaüstü', masaustu], ada: ['Ada ve çubuk', ada], guc: ['Güç', guc], ayar: ['Ayarlar', ayarlar] };

nav.append(h('div', { class: 'logo', html: LOGO + '<span>Pervaz</span>' }), ...Object.entries(PAGES).map(([k, [t]]) => h('button', { class: 'nb', 'data-p': k, title: t, onclick: () => go(k) }, icon(k), h('span', {}, t))));
const durum = h('div', { class: 'durum' }, h('b', {}, h('span', {}, 'Bağlanıyor')), h('span', { class: 'say' }), h('button', { class: 'btn ince', onclick: () => post('pause') }, icon('dur'), 'Duraklat')); nav.append(durum);

export async function go(p, arg) { if (leave && await leave() === false) return; leave = null; page = p; main.className = ''; document.body.classList.remove('genis'); main.replaceChildren(); main.scrollTop = 0; nav.querySelectorAll('.nb').forEach(b => b.dataset.p === p ? b.setAttribute('aria-current', 'page') : b.removeAttribute('aria-current')); leave = PAGES[p][1](arg) || null; }
function edit(o) { (async () => { if (leave && await leave() === false) return; page = 'atolye'; nav.querySelectorAll('.nb').forEach(b => b.dataset.p === 'atolye' ? b.setAttribute('aria-current', 'page') : b.removeAttribute('aria-current')); main.className = 'tam'; document.body.classList.add('genis'); main.replaceChildren(); leave = openEditor(main, o, (to = 'galeri', id) => { leave = null; if (id) selected = id; go(to); }); })(); }

const full = w => { const ov = S.settings.overrides?.[w.id]; return w.builtin ? resolve(w.id, null, ov) : resolve(w.id, w, null); };
const maskOf = w => w.hasMask ? `${DATA}duvar-kagitlari/${w.id}/maske.png?${w.rev || 0}` : null;

// ---------- Galeri ----------
function galeri() {
  const cur = () => S.settings.desktop.current; let w = allWalls().find(x => x.id === (selected || cur())) || THEMES[0], stage, favOnly = false;
  const cam = h('div', { class: 'cam' }), ad = h('h1', {}), ac = h('p', {}), btns = h('div', { class: 'sat' }), kutu = h('div', {});
  main.append(h('div', { class: 'pencere' }, cam, h('div', { class: 'pervaz' })), h('div', { class: 'kunye' }, h('div', {}, ad, ac), btns), kutu);
  stage = new Stage(cam, { preview: true, dataUrl: s => DATA + s, onError: m => toast(m, true) });
  const hv = m => stage.w.setWeather(m && parseWeather(m)); hv(S.hava); watchers.add(hv);
  const fav = () => S.settings.playlist.items;
  const show = x => { w = x; selected = x.id; cam.style.backgroundImage = `url("${thumb(x)}")`; const c = full(x); stage.set(c, { mask: maskOf(x), mahya: c.mahya }); ad.textContent = x.name; ac.textContent = x.desc || 'Senin yaptığın duvar kağıdı.'; buttons(); };
  const buttons = () => {
    const active = cur() === w.id && !Object.values(S.settings.desktop.assign || {}).length; const per = S.settings.desktop.perMonitor && S.monitors.length > 1;
    btns.replaceChildren(h('button', { class: 'btn', title: get('general.hotkeys.special'), onclick: () => stage.engine?.action('special') }, SPECIALS[full(w).special] || 'Sürpriz'), h('button', { class: 'btn', title: get('general.hotkeys.burst'), onclick: () => stage.engine?.action('burst') }, 'Hızlı yağış'), h('button', { class: 'btn', onclick: () => edit({ wall: w }) }, icon('atolye'), 'Düzenle'),
      ...(per ? S.monitors.map(m => h('button', { class: 'btn ana', onclick: () => apply(w.id, m.id) }, m.name + "'e uygula")) : [h('button', { class: 'btn ana', disabled: active, onclick: () => apply(w.id) }, active ? 'Masaüstünde' : 'Masaüstüne uygula')]));
  };
  const card = x => h('div', { class: 'sar' }, h('button', { class: 'kart', 'aria-pressed': String(x.id === w.id), onclick: () => { show(x); grid(); main.scrollTo({ top: 0, behavior: 'smooth' }); }, ondblclick: () => apply(x.id) }, h('div', { class: 'res', style: `background-image:url("${thumb(x)}")` }), h('div', { class: 'ad' }, x.name, cur() === x.id && h('i', {}, 'Kullanılıyor'))),
    h('button', { class: 'fav' + (fav().includes(x.id) ? ' on' : ''), style: 'position:absolute', title: 'Çalma listesine ekle ya da çıkar', 'aria-label': x.name + ' çalma listesinde', 'aria-pressed': String(fav().includes(x.id)), onclick: e => { const i = fav().indexOf(x.id); i < 0 ? fav().push(x.id) : fav().splice(i, 1); save(); grid(); } }, icon('kalp')));
  const grid = () => { const mine = S.wallpapers; kutu.replaceChildren(h('h2', {}, 'Temalar'), h('div', { class: 'izgara' }, THEMES.map(card)), h('div', { class: 'sat' }, h('h2', { class: 'ara' }, 'Benim yaptıklarım'), w.builtin ? null : h('button', { class: 'btn ince', onclick: () => post('export', { id: w.id, name: w.name }) }, 'Paylaşmak için dışa aktar'), w.builtin ? null : h('button', { class: 'btn ince sil', onclick: async () => { if (await confirm('Silinsin mi?', `“${w.name}” kalıcı olarak silinecek. Paylaştığın kopyalar etkilenmez.`, 'Sil')) { post('delete', { id: w.id }); selected = null; w = THEMES[0]; } } }, 'Sil'), h('button', { class: 'btn ince', onclick: () => post('import') }, 'İçe aktar')),
    h('div', { class: 'izgara' }, h('button', { class: 'kart yeni', onclick: () => go('atolye') }, h('div', { class: 'res' }, icon('arti')), h('div', { class: 'ad' }, 'Yeni yap')), mine.map(card))); };
  show(w); grid(); galeri.refresh = () => { const n = allWalls().find(x => x.id === (selected || w.id)); if (!n || n.id !== w.id || n.rev !== w.rev) show(n || THEMES[0]); else buttons(); grid(); };
  return () => { galeri.refresh = null; watchers.delete(hv); stage.destroy(); };
}
function apply(id, monitor = null) { post('apply', { id, monitor }); toast('Masaüstüne uygulandı'); }

// ---------- Atölye ----------
const DUZEN = [['Kardan adam mahallesi', 'yilbasi', 'karlı köyde 5 kardan adam, 2 ev, çam ağacı ve hediyeler'], ['Teleferikli dağ', 'kuzey', 'kuzey ışıkları altında kar, teleferik, 3 kardan adam, dağ evi ve neon saat'], ['Şehir trafiği', 'yagmur', 'neon şehirde yağmur, trafik, sokak lambası ve dijital saat'], ['Kumsal tatili', 'gunbatimi', 'gün batımında sahil, 3 kumdan adam, şemsiye, palmiye ve balon'], ['Lunapark gecesi', 'atesbocegi', 'gece çayırında dönme dolap, tren, 2 karakter ve ateş böceği'], ['Ay üssü', 'uzay', 'uzayda roket, ufo, 3 astronot ve kokpit saat'], ['Hava masası', 'sonbahar', 'sonbahar ormanında hava durumu, takvim ve saat'], ['Denizaltı keşfi', 'derin', 'deniz altı, denizaltı, 2 korsan ve kabarcık']];
function atolye() {
  const inp = h('input', { type: 'text', placeholder: 'Örneğin: karlı köyde 3 kardan adam, teleferik ve neon saat', maxlength: '120', 'aria-label': 'Hayalindeki duvar kağıdı' });
  const make = t => { const r = describe(t); if (!r.matched) toast('Tam anlayamadım, en yakın sahneyle başladım. Kar, orman, uzay, deniz gibi kelimeler kullanabilirsin.'); edit({ recipe: r }); };
  main.append(h('h1', {}, 'Kendi duvar kağıdını yap'), h('p', {}, 'Ne istediğini yaz, sahneyi kurayım. Ya da kendi fotoğrafını getir, istediğin yerini fırçayla canlandır.'),
    h('form', { class: 'tarif', onsubmit: e => { e.preventDefault(); if (inp.value.trim()) make(inp.value); else inp.focus(); } }, inp, h('button', { class: 'btn ana' }, 'Oluştur'), h('button', { class: 'btn', type: 'button', onclick: () => { const t = surprise(); inp.value = t; make(t); } }, icon('zar'), 'Şaşırt beni')),
    h('p', { style: 'font-size:12.5px;margin-bottom:26px' }, 'Bu özellik internetsiz çalışır: cümlendeki sahneyi, renkleri, havayı ve nesneleri (kardan adam, ev, teleferik, trafik, saat gibi) tanır, hepsini sahneye yerleştirir.'),
    h('h2', {}, 'Ya da şuradan başla'), h('div', { class: 'basla' },
      h('button', { onclick: () => post('pick', { kind: 'image' }) }, icon('foto'), h('b', {}, 'Fotoğraf'), h('span', {}, 'Suyu dalgalandır, saçı salla, ışıkları parlat.')), h('button', { onclick: () => post('pick', { kind: 'video' }) }, icon('video'), h('b', {}, 'Video'), h('span', {}, 'MP4 ya da WebM. Kırp, renklendir, efekt ekle, suyunu dalgalandır.')), h('button', { onclick: () => post('pick', { kind: 'slayt' }) }, icon('foto'), h('b', {}, 'Slayt gösterisi'), h('span', {}, 'Birkaç fotoğraf seç, sırayla ve geçişle değişsin.')),
      h('button', { onclick: () => edit({ recipe: { ...describe('mor ve turuncu renk geçişi, ışık tozu'), name: 'Renk geçişim' } }) }, icon('renk'), h('b', {}, 'Renk geçişi'), h('span', {}, 'Üç renk seç, yavaşça birbirine aksın.')), h('button', { onclick: () => edit({ recipe: { ...describe('gece'), name: 'Yeni sahnem' }, tab: 'arka' }) }, icon('sahne'), h('b', {}, 'Hazır sahne'), h('span', {}, 'On iki sahneden birini al, içini değiştir.'))),
    h('h2', {}, 'Hazır düzenler'), h('p', {}, 'Birini aç, içindekileri sürükleyip kendine göre yerleştir.'), h('div', { class: 'mini genis' }, DUZEN.map(([t, k, q]) => h('button', { style: `background-image:url("thumbs/${k}.jpg")`, onclick: () => edit({ recipe: { ...describe(q), name: t } }) }, h('span', {}, t)))),
    h('p', { style: 'margin-top:22px' }, 'Dosyaları pencereye sürükleyip bırakabilirsin.'));
  if (matchMedia('(min-width:900px)').matches) inp.focus();
}
on('slayt', m => { if (!m.srcs?.length || slaytEkle(m.srcs)) return; edit({ recipe: { ...describe(''), name: 'Slaytım', base: { type: 'image', src: m.srcs[0], liste: m.srcs.slice(1), sure: 60, gecis: 'erime' }, particles: [], garland: { ...describe('').garland, on: false }, extras: [], special: 'fireworks', sound: 'none' }, tab: 'arka' }); });
on('picked', m => pickedInEditor(m) || edit({ recipe: { ...describe(''), name: m.name, base: { type: m.kind, src: m.src }, particles: [], garland: { ...describe('').garland, on: false }, extras: [], special: 'fireworks', sound: 'none' }, tab: 'hazir' }));

// ---------- Masaüstü ----------
const bolum = (t, p, ...k) => h('section', { class: 'bolum' }, h('h2', {}, t), p && h('p', {}, p), ...k);
function masaustu() {
  const redraw = () => { const y = main.scrollTop; go('masa'); main.scrollTop = y; }, cd = get('widgets.countdown.mode'), ck = get('widgets.clock.on');
  main.append(h('h1', {}, 'Masaüstü'), h('p', { style: 'margin-bottom:20px' }, 'Değişiklikler anında masaüstüne yansır.'),
    bolum('Etkileşim', '', toggle('Simgelerin üstünde biriksin', bindS('desktop.iconSnow'), 'Kar ve yapraklar masaüstü simgelerinin tepesine tutunur.'), toggle('Fareye tepki versin', bindS('desktop.mouse'), 'Parçacıklar imleçten kaçar, sahne hafifçe kayar.'), toggle('Boş yere tıklayınca patlasın', bindS('desktop.click'))),
    bolum('Ön katman', 'Karı masaüstünden çıkarıp açık pencerelerin önüne getirir. Kar, pencerelerin üst kenarlarında birikir; tıklamaların altındaki pencereye geçer.', toggle('Pencerelerin önünde de yağsın', bindS('desktop.overlay'), 'Ek bir çizim katmanı açar, biraz daha fazla güç harcar. Tam ekran uygulamalarda kendini kapatır.', redraw), get('desktop.overlay') && slider('Ön katman yoğunluğu', bindS('desktop.overlayAmount'), { min: .1, max: 1 })),
    bolum('Müzik', 'Müzik kartı, plak ve ekolayzeri duvar kağıdına eklemek için Düzenle’ye bas, “Müzik ve sistem” rafına bak.', toggle('Sahne şarkının rengine bürünsün', bindS('desktop.muzikRenk'), 'Kapaktaki renkler bütün duvar kağıtlarında alttan sahneye yayılır.', redraw), get('desktop.muzikRenk') && [slider('Güç', bindS('desktop.muzikGuc'), { min: .1, max: 1 }), toggle('Ritimle parlasın', bindS('desktop.muzikVur'))]),
    bolum('Hava durumu', 'Havayı masaüstüne koymak için galeride bir duvar kağıdının Düzenle düğmesine bas, “Hava ve bilgi” rafından birini ekle.', weatherSettings()),
    bolum('Saat', 'Bu saat bütün duvar kağıtlarında görünür. Bir duvar kağıdına kendi saatini yerleştirdiysen orada o görünür.', toggle('Saati göster', bindS('widgets.clock.on'), '', redraw), ck && [select('Görünüm', bindS('widgets.clock.style'), CLOCK_STYLES), select('Yer', bindS('widgets.clock.pos'), POSITIONS), slider('Boyut', bindS('widgets.clock.size'), { min: .4, max: 2, step: .05 }), color('Renk', bindS('widgets.clock.color')), color('İkinci renk', bindS('widgets.clock.color2')), toggle('Saniye', bindS('widgets.clock.seconds')), toggle('Tarih', bindS('widgets.clock.date')), toggle('24 saat', bindS('widgets.clock.h24'))]),
    bolum('Geri sayım', '', select('Neye sayılsın?', bindS('widgets.countdown.mode'), { yilbasi: 'Yılbaşına (aralıkta, Yılbaşı temasıyla)', ozel: 'Kendi günüme', kapali: 'Gösterme' }, '', redraw), cd === 'ozel' && [text('Başlık', bindS('widgets.countdown.title'), { max: 40 }), text('Gün ve saat', bindS('widgets.countdown.date'), { type: 'datetime-local' })], cd !== 'kapali' && [select('Yer', bindS('widgets.countdown.pos'), POSITIONS), slider('Boyut', bindS('widgets.countdown.size'), { min: .4, max: 2, step: .05 }), color('Renk', bindS('widgets.countdown.color'))]),
    bolum('Ses', 'Sesler uygulamanın içinde üretilir, dosya indirilmez.', toggle('Ortam sesi', bindS('sound.on'), 'Her temanın kendi sesi var: rüzgâr, yağmur, dalga, kuşlar.', redraw), get('sound.on') && slider('Ses düzeyi', bindS('sound.volume'))),
    bolum('Gece karartması', '', toggle('Gece loşlaştır', bindS('desktop.night.on'), '', redraw), get('desktop.night.on') && [select('Başlangıç', bindS('desktop.night.from'), Array.from({ length: 24 }, (_, i) => [i, `${i}:00`])), select('Bitiş', bindS('desktop.night.to'), Array.from({ length: 24 }, (_, i) => [i, `${i}:00`])), slider('Karartma', bindS('desktop.night.level'), { max: .8 })]),
    S.monitors.length > 1 && bolum('Ekranlar', `${S.monitors.length} ekran bulundu.`, toggle('Her ekranda ayrı duvar kağıdı', bindS('desktop.perMonitor'), 'Açınca galeride her ekran için ayrı bir uygula düğmesi görünür.')));
}

function ada() { return adaSayfasi(main, () => { const y = main.scrollTop; go('ada'); main.scrollTop = y; }); }

// ---------- Güç ----------
function guc() {
  const redraw = () => { const y = main.scrollTop; go('guc'); main.scrollTop = y; }, b = h('div', { class: 'tuket' }); const P = 'power.';
  const apps = h('textarea', { rows: '3', spellcheck: 'false', placeholder: 'valorant-win64-shipping.exe', 'aria-label': 'Uygulama listesi', style: 'width:100%;background:var(--cam2);border:1px solid var(--cizgi);border-radius:8px;color:inherit;font:13px Consolas,monospace;padding:10px', oninput: () => { put(P + 'apps', apps.value.split(/[\n,;]+/).map(x => x.trim()).filter(Boolean)); save(); } }); apps.value = get(P + 'apps').join('\n');
  main.append(h('h1', {}, 'Güç'), h('p', {}, 'Masaüstünü görmediğin anda çizim tamamen durur. Aşağıdaki sayılar Pervaz’ın şu anki gerçek tüketimi; bu pencerenin payı da dahil.'), b,
    bolum('Çalışma düzeyi', '', cards([['eco', 'Tasarruf', 'Saniyede 20 kare, %70 çözünürlük'], ['balanced', 'Dengeli', 'Saniyede 30 kare, tam çözünürlük'], ['quality', 'Kalite', 'Saniyede 60 kare, en akıcı'], ['custom', 'Özel', 'Kendin belirle']], bindS(P + 'profile'), redraw), get(P + 'profile') === 'custom' && [slider('Kare hızı', bindS(P + 'fps'), { min: 10, max: 144, step: 1, fmt: v => v + ' FPS' }), slider('Çözünürlük', bindS(P + 'scale'), { min: .4, max: 1, step: .05 })], toggle('Akıllı kalite', bindS(P + 'adaptive'), 'Ekran kartı zorlanırsa çözünürlüğü kendiliğinden düşürür.'), toggle('Yük koruması', bindS(P + 'yuk'), 'İşlemci oyun gibi bir işle dolunca duvar yavaşlar, müzik ışığı durur. Boşalınca geri gelir.')),
    bolum('Ne zaman dursun?', '', select('Oyun ya da tam ekran video açıkken', bindS(P + 'onFullscreen'), { pause: 'Dursun', none: 'Devam etsin' }), S.monitors.length > 1 && toggle('Oyun açıkken diğer ekranlarda da dursun', bindS(P + 'gameAllScreens')), select('Pencereler masaüstünü kapatınca', bindS(P + 'onCovered'), { pause: 'Dursun', slow: 'Yavaşlasın', none: 'Devam etsin' }), select('Pille çalışırken', bindS(P + 'onBattery'), { eco: 'Tasarrufa geçsin', pause: 'Dursun', none: 'Değişmesin' }), select('Bilgisayara dokunmadığımda', bindS(P + 'idleMinutes'), { 0: 'Devam etsin', 5: '5 dakika sonra dursun', 15: '15 dakika sonra dursun', 30: '30 dakika sonra dursun' }), h('p', { style: 'margin-top:8px' }, 'Ekran kilitliyken ya da kapalıyken her zaman durur.')),
    bolum('Bu uygulamalar açıkken dursun', 'Her satıra bir uygulama adı yaz.', apps));
  const upd = () => { const s = S.status; b.replaceChildren(...(s ? [['%' + String(s.cpu).replace('.', ','), 'işlemci'], [s.mem + ' MB', 'bellek'], [s.paused ? 'Durdu' : s.fps + ' FPS', s.paused ? s.reason : 'masaüstü çizimi']] : [['…', 'ölçülüyor']]).map(([a, t]) => h('div', {}, h('b', {}, a), t))); }; upd(); guc.upd = upd; return () => { guc.upd = null; };
}

// ---------- Ayarlar ----------
function hotkey(label, path, help) {
  const b = h('button', { class: 'btn tus', onclick: () => { b.classList.add('dinle'); b.textContent = 'Tuşlara bas'; const f = e => { e.preventDefault(); if (['Control', 'Shift', 'Alt', 'Meta'].includes(e.key)) return; off(); if (e.key === 'Escape') return draw(); if (e.key === 'Backspace' || e.key === 'Delete') { put(path, ''); save(); return draw(); } const k = e.code.replace(/^Key|^Digit/, ''); if (!/^([A-Z0-9]|F\d{1,2})$/.test(k) || !(e.ctrlKey || e.altKey)) { toast('Ctrl ya da Alt ile bir harf, rakam veya F tuşu kullan.', true); return draw(); } put(path, [e.ctrlKey && 'Ctrl', e.altKey && 'Alt', e.shiftKey && 'Shift', k].filter(Boolean).join('+')); save(); draw(); }; const off = () => { removeEventListener('keydown', f, true); removeEventListener('blur', off); b.classList.remove('dinle'); draw(); }; addEventListener('keydown', f, true); addEventListener('blur', off); } }); const draw = () => b.textContent = get(path) || 'Atanmadı'; draw();
  return h('div', { class: 'ay' }, h('div', {}, h('span', { class: 'et' }, label), h('small', {}, help)), h('div', { class: 'kn' }, b));
}
function ayarlar() {
  const redraw = () => { const y = main.scrollTop; go('ayar'); main.scrollTop = y; }, n = S.settings.playlist.items.length, updBox = h('div', { style: 'margin-top:10px' });
  const drawUpd = () => {
    const u = S.update || { durum: 'bosta', mevcut: S.version }; const busy = u.durum === 'kontrol' || u.durum === 'indiriliyor' || u.durum === 'kuruluyor';
    const msg = u.durum === 'kontrol' ? 'Güncellemeler denetleniyor…' : u.durum === 'guncel' ? `Pervaz güncel (${u.mevcut || S.version}).` : u.durum === 'var' ? `Yeni sürüm hazır: ${u.yeni} (mevcut: ${u.mevcut || S.version})` : u.durum === 'indiriliyor' ? `Yeni sürüm indiriliyor (%${u.yuzde || 0})…` : u.durum === 'kuruluyor' ? 'Güncelleme kuruluyor, Pervaz yeniden başlatılacak…' : u.durum === 'hata' ? (u.hata || 'Güncelleme denetlenemedi.') : `Mevcut sürüm: ${u.mevcut || S.version}`;
    updBox.replaceChildren(h('div', { class: 'sat' }, h('button', { class: 'btn', disabled: busy, onclick: () => post('guncelleKontrol') }, u.durum === 'kontrol' ? 'Denetleniyor…' : 'Güncellemeleri denetle'), u.durum === 'var' && h('button', { class: 'btn ana', onclick: () => post('guncelleKur') }, 'İndir ve güncelle')), h('p', { style: 'margin-top:10px;font-size:12.5px' }, msg), u.durum === 'var' && u.notlar && h('p', { style: 'margin-top:6px;font-size:12px;opacity:.85;white-space:pre-line' }, u.notlar));
  };
  drawUpd(); ayarlar.upd = drawUpd;
  main.append(h('h1', { style: 'margin-bottom:20px' }, 'Ayarlar'),
    bolum('Genel', '', toggle('Duvar kağıdı açık', bindS('general.enabled'), 'Kapatınca Windows’un kendi duvar kağıdı geri gelir.'), toggle('Windows ile birlikte başlasın', bindS('general.autostart'))),
    bolum('Güncelleme', '', toggle('Otomatik güncelle', bindS('general.autoUpdate'), 'GitHub üzerinden yeni sürüm çıktığında kendi kendine indirip kurar; ayarların ve duvar kağıtların korunur.'), updBox),
    bolum('Kendiliğinden değişsin', '', toggle('Mevsime göre tema', bindS('general.seasonal'), 'Yılbaşı, Ramazan, Cadılar Bayramı gibi günleri takvimden bilir ve temayı değiştirir.'), toggle('Çalma listesi', bindS('playlist.enabled'), n ? `Galeride kalple işaretlediğin ${n} duvar kağıdı sırayla gelir.` : 'Galeride kalple işaretlediklerin sırayla gelir. Şu an işaretli yok, bütün temalar döner.', redraw), get('playlist.enabled') && [select('Ne sıklıkta', bindS('playlist.minutes'), { 5: '5 dakikada bir', 15: '15 dakikada bir', 30: 'Yarım saatte bir', 60: 'Saatte bir', 180: '3 saatte bir', 1440: 'Günde bir' }), toggle('Karışık sıra', bindS('playlist.shuffle')), h('button', { class: 'btn ince', onclick: () => post('next') }, 'Sıradakine geç')]),
    bolum('Kısayollar', 'Değiştirmek için düğmeye bas, sonra yeni tuşlara. Silmek için geri tuşu.', hotkey('Hızlı yağış', 'general.hotkeys.burst', '20 saniye boyunca yoğunlaşır.'), hotkey('Tema sürprizi', 'general.hotkeys.special', 'Kar küreyici, cadı, balina, meteor yağmuru…'), hotkey('Duraklat', 'general.hotkeys.pause', 'Bir daha basınca devam eder.'), hotkey('Sonraki duvar kağıdı', 'general.hotkeys.next', 'Çalma listesindeki sıradakine geçer.')),
    bolum('Bakım', '', h('div', { class: 'sat' }, h('button', { class: 'btn', onclick: () => post('openData') }, 'Dosyalarımın klasörünü aç'), h('button', { class: 'btn sil', onclick: async () => { if (await confirm('Ayarlar sıfırlansın mı?', 'Kısayollar, güç ayarları ve temalarda yaptığın değişiklikler ilk hâline döner. Kendi yaptığın duvar kağıtları silinmez.', 'Sıfırla')) post('reset'); } }, 'Ayarları sıfırla')), h('p', { style: 'margin-top:16px;font-size:12.5px' }, `Pervaz ${S.version}. Hiçbir veri toplamaz. İnternete yalnızca hava durumu (Open-Meteo) ve açıksa güncelleme kontrolü (GitHub) için bağlanır.`)));
  return () => { ayarlar.upd = null; };
}

// ---------- Uygulamadan gelenler ----------
let booted = false;
async function sorBaslangic() { const on = await confirm('Pervaz bilgisayarla birlikte açılsın mı?', 'Açılırsa duvar kağıdın, ada ve çubuk oturum açar açmaz hazır olur. Bunu sonra Ayarlar sayfasından değiştirebilirsin.', 'Evet, açılsın', 'Hayır, ben açarım', 'ana'); put('general.autostart', on); put('general.baslangicSoruldu', true); save(true); }
on('init', m => { S.settings = merge(DEFAULTS, m.settings || {}); S.settings.playlist.items = m.settings?.playlist?.items || []; S.wallpapers = m.wallpapers; S.monitors = m.monitors; S.version = m.version; if (!booted) { booted = true; go('galeri'); if (!S.settings.general.baslangicSoruldu) sorBaslangic(); } else if (page === 'galeri') galeri.refresh?.(); else if (page !== 'atolye') go(page); });
on('settings', m => { S.settings = merge(DEFAULTS, m.settings); galeri.refresh?.(); if (m.yenile && (page === 'ada' || page === 'masa')) { const y = main.scrollTop; go(page); main.scrollTop = y; } });
on('git', m => { if (m.sayfa === 'duzenle') edit({ wall: allWalls().find(x => x.id === S.settings.desktop.current) || THEMES[0] }); else go('ada').then(() => { if (m.sayfa === 'cubuk') [...main.querySelectorAll('h2')].find(x => x.textContent === 'Cam çubuk')?.scrollIntoView(); }); });
on('saved', m => { S.wallpapers = m.wallpapers; if (m.imported) { toast('Duvar kağıdı eklendi'); selected = m.id; go('galeri'); } else galeri.refresh?.(); });
on('toast', m => toast(m.text)); on('error', m => toast(m.text, true));
on('guncelle', m => { S.update = m; ayarlar.upd?.(); if (m.bildir) { if (m.durum === 'guncel') toast(`Pervaz güncel (${m.mevcut}).`); else if (m.durum === 'var') toast(`Yeni sürüm bulundu: ${m.yeni}`); else if (m.durum === 'indiriliyor') toast(`Pervaz ${m.yeni} indiriliyor…`); else if (m.durum === 'kuruluyor') toast('Güncelleme kuruluyor, Pervaz yeniden başlatılacak…'); else if (m.durum === 'hata' && m.hata) toast(m.hata, true); } });
on('status', s => { S.status = s; const [b, say, btn] = durum.children; durum.classList.toggle('dur', s.paused); b.firstChild.textContent = s.paused ? s.reason : 'Çalışıyor'; say.textContent = `%${String(s.cpu).replace('.', ',')} işlemci, ${s.mem} MB`; btn.replaceChildren(icon(s.userPaused ? 'oynat' : 'dur'), s.userPaused ? 'Devam et' : 'Duraklat'); guc.upd?.(); });
// sürükle-bırak
let dn = 0; addEventListener('dragenter', e => { e.preventDefault(); dn++; document.body.classList.add('birak'); }); addEventListener('dragover', e => e.preventDefault()); addEventListener('dragleave', () => { if (--dn <= 0) { dn = 0; document.body.classList.remove('birak'); } });
addEventListener('drop', e => { e.preventDefault(); dn = 0; document.body.classList.remove('birak'); const f = e.dataTransfer.files; if (f.length && window.chrome?.webview?.postMessageWithAdditionalObjects) chrome.webview.postMessageWithAdditionalObjects({ t: 'drop' }, [f[0]]); });
addEventListener('contextmenu', e => { if (!e.target.closest('input,textarea')) e.preventDefault(); });
addEventListener('duzenle', e => edit(e.detail));
post('ready');
