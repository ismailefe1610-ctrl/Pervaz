// Tema tarifleri ve düzenlenebilir seçenek listeleri. Kullanıcının duvar kağıtları da aynı biçimi kullanır.
export const KINDS = {
  snow: { ad: 'Kar', move: 'fall', tiles: ['flake', 'flake', 'dot', 'crystal1', 'crystal2', 'crystal3'], size: [3.5, 17], vy: [48, 135], sway: 26, spin: .8, n: 620, colors: ['#ffffff'], settle: 'solid' },
  rain: { ad: 'Yağmur', move: 'rain', tiles: ['streak'], size: [2, 3.6], vy: [1350, 2100], sway: 0, spin: 0, n: 520, colors: ['#bcd4ff'], alpha: .5, settle: 'splash' },
  leaf: { ad: 'Yaprak', move: 'fall', tiles: ['maple', 'oak', 'birch', 'maple'], size: [15, 38], vy: [55, 120], sway: 70, spin: 1.9, flip: 1, n: 90, colors: ['#e0561f', '#f08c26', '#f7bd3e', '#c43c1c', '#a8531f'], settle: 'pile' },
  petal: { ad: 'Çiçek yaprağı', move: 'fall', tiles: ['petal', 'petal2'], size: [8, 21], vy: [36, 88], sway: 60, spin: 1.7, flip: 1, n: 170, colors: ['#ffd9e6', '#ffc2d6', '#ffaecb', '#fff0f5'], settle: 'pile' },
  confetti: { ad: 'Konfeti', move: 'fall', tiles: ['confetti'], size: [7, 15], vy: [80, 170], sway: 40, spin: 4, flip: 1, n: 190, colors: ['#ff4d6d', '#ffd166', '#06d6a0', '#4cc9f0', '#b57bff', '#ff9f43'], settle: 'pile' },
  candy: { ad: 'Şeker', move: 'fall', tiles: ['candy'], size: [16, 30], vy: [90, 170], sway: 14, spin: 2.2, n: 50, colors: ['#ff7a1a', '#a05bff', '#5fd35f', '#ff4d6d'], settle: 'pile' },
  heart: { ad: 'Kalp', move: 'rise', tiles: ['heart'], size: [10, 34], vy: [-34, -92], sway: 34, spin: .3, n: 70, colors: ['#ff4f77', '#ff86a4', '#ffb3c4', '#ff6fae'], settle: null },
  bubble: { ad: 'Baloncuk', move: 'rise', tiles: ['bubble'], size: [6, 34], vy: [-50, -150], sway: 22, spin: 0, n: 110, colors: ['#d8f6ff'], settle: null },
  ember: { ad: 'Kor / kıvılcım', move: 'rise', tiles: ['dot'], size: [4, 13], vy: [-50, -170], sway: 40, spin: 0, n: 150, colors: ['#ffb347', '#ff7a2a', '#ffd98a'], add: 1, flicker: 1, settle: null },
  lantern: { ad: 'Dilek feneri', move: 'rise', tiles: ['lantern'], size: [16, 46], vy: [-14, -40], sway: 16, spin: .12, n: 30, colors: ['#ffffff'], glow: '#ffb35a', settle: null },
  firefly: { ad: 'Ateş böceği', move: 'wander', tiles: ['dot'], size: [9, 26], vy: [10, 40], sway: 0, spin: 0, n: 90, colors: ['#e8ff8a', '#b8ff7a', '#fff0a0'], add: 1, pulse: 1, low: .36, settle: null },
  dust: { ad: 'Işık tozu', move: 'wander', tiles: ['dot'], size: [2.5, 9], vy: [4, 16], sway: 0, spin: 0, n: 140, colors: ['#fff2d0', '#ffffff'], add: 1, pulse: .6, alpha: .7, settle: null },
  dandelion: { ad: 'Karahindiba', move: 'wander', tiles: ['dandelion'], size: [14, 30], vy: [12, 30], drift: 34, sway: 0, spin: .4, n: 40, colors: ['#ffffff'], alpha: .85, settle: null },
  jelly: { ad: 'Denizanası', move: 'rise', tiles: ['jelly'], size: [30, 92], vy: [-9, -26], sway: 26, spin: .12, n: 12, colors: ['#ff9ad8', '#9ad8ff', '#c8a0ff'], alpha: .75, glow: '#8ab8ff', settle: null },
  star: { ad: 'Yıldız', move: 'fall', tiles: ['star5', 'glint'], size: [7, 22], vy: [30, 80], sway: 20, spin: 1, n: 110, colors: ['#ffe9a0', '#ffffff', '#ffd36e'], add: .5, settle: 'pile' }
};

const P = (kind, amount = .5, o = {}) => ({ kind, amount, size: 1, speed: 1, wind: .15, opacity: 1, color: '', ...o });
export const BLANK = {
  fx: { brightness: 1, contrast: 1, saturation: 1, hue: 0, blur: 0, vignette: 0, parallax: .5, zoom: 0 },
  particles: [], ground: { on: true, max: 46, rate: 1, melt: .15 },
  garland: { on: false, style: 'bulbs', mode: 'twinkle', palette: 'renkli', speed: 1 },
  extras: [], items: [], play: { fight: .5, talk: .5 }, terrain: { kind: 'yok', h: .16 }, special: 'gust', sound: 'none', mask: { water: 1, sway: 1, glow: 1, akis: 0, yon: 90, hiz: .3 }, efekt: {}, visualizer: { on: false, style: 'bars', color: '#ffffff', height: .22 }
};
/** Nesne: tür, konum (0..1), boy, seçenekler. Yerde duranlarda y önemsizdir. */
let no = 0; const N = (type, x, s, o = {}, ek = {}) => ({ id: 'h' + ++no, type, x, y: .9, s, o, ...ek }), K = (x, kiyafet, govde = 'kar', s = .9, ek = {}) => N('karakter', x, s, { govde, kiyafet }, ek);
const theme = (id, ad, aciklama, scene, o) => ({ id, name: ad, desc: aciklama, builtin: true, base: { type: 'scene', scene }, ...BLANK, ...o, fx: { ...BLANK.fx, ...o.fx }, ground: { ...BLANK.ground, ...o.ground }, garland: { ...BLANK.garland, ...o.garland } });

export const THEMES = [
  theme('yilbasi', 'Yılbaşı Gecesi', 'Kar simgelerin üstüne birikir, Noel Baba geçer, gece yarısı havai fişek patlar.', 'yilbasi', { particles: [P('snow', .55)], ground: { max: 58 }, garland: { on: true }, extras: ['sleigh', 'midnight', 'smoke'], items: [N('teleferik', .14, .95, { x2: .62, y2: .2, kabin: 'bufe', yazi: 'ÇAY', adet: 2, hiz: 1, direk: true }, { y: .42 }), N('cam', .115, 1), N('hediye', .175, .7), K(.27, 'nine'), K(.36, 'cayci'), K(.45, 'klasik', 'kar', 1), K(.54, 'yazilimci'), K(.63, 'tatilci')], special: 'plow', sound: 'wind' }),
  theme('ipek', 'İpek', 'Işıktan kurdeleler yavaşça akar, müzik çalınca ritimle parlar.', 'ipek', { particles: [P('dust', .22, { color: '#cfdcff' })], ground: { on: false }, items: [N('saat', .5, 1, { stil: 'ince', renk: '#ffffff', renk2: '#a9c4ff', saniye: false, tarih: true, h24: true }, { y: .24 }), N('muzik', .5, 1, { stil: 'kart', cam: 'sivi', renk: '#ffffff' }, { y: .8 })], special: 'meteorshower', sound: 'none', fx: { parallax: .3 } }),
  theme('kuzey', 'Kuzey Işıkları', 'Donmuş gölün üstünde dans eden ışıklar ve hafif kar.', 'kuzey', { particles: [P('snow', .28, { speed: .75 })], ground: { max: 40 }, extras: ['meteors'], items: [N('igloo', .2, 1), N('kampates', .335, .8), K(.42, 'bere'), K(.5, 'nine', 'kar', .85)], special: 'plow', sound: 'wind' }),
  theme('sonbahar', 'Sonbahar Ormanı', 'Yapraklar süzülür, simgelerin üstünde birikir. Süpürge aracı hepsini savurur.', 'sonbahar', { particles: [P('leaf', .5), P('dust', .35)], ground: { max: 34 }, items: [N('cit', .13, .9), K(.27, 'cayci', 'yaprak'), K(.37, 'bere', 'yaprak', .8), K(.72, 'klasik', 'yaprak'), N('kabak', .8, .7)], special: 'sweeper', sound: 'leaves' }),
  theme('sakura', 'Sakura Baharı', 'Kiraz çiçekleri arasında sakin bir bahar günü.', 'sakura', { particles: [P('petal', .55)], ground: { max: 22 }, extras: ['gulls'], items: [K(.24, 'nine', 'cim', .85), K(.34, 'asci', 'cim'), N('balon', .17, .55, { renk: '#e8708a' }, { y: .4 })], special: 'gust', sound: 'birds' }),
  theme('cadilar', 'Cadılar Bayramı', 'Perili ev, yarasalar, titreyen balkabakları ve süpürgeli cadı.', 'cadilar', { particles: [P('ember', .22), P('leaf', .16, { color: '#7a4a3a' })], ground: { max: 18 }, garland: { on: true, style: 'pumpkin', mode: 'fade', palette: 'turuncu' }, extras: ['bats', 'lightning'], items: [N('kabak', .16, .8), K(.25, 'cadi', 'kabak'), K(.35, 'korsan', 'kabak', .85), K(.76, 'klasik', 'kabak'), N('kabak', .84, .6)], special: 'witch', sound: 'night' }),
  theme('yagmur', 'Yağmurlu Şehir', 'Neon ışıkları ıslak zemine yansır, damlalar görev çubuğunda sıçrar.', 'yagmur', { particles: [P('rain', .55, { wind: .22 })], ground: { on: true }, extras: ['lightning'], items: [N('lamba', .2, 1), N('lamba', .8, 1), N('trafik', .5, .8, { adet: 5, hiz: 1, yon: 'iki', far: true })], special: 'storm', sound: 'rain' }),
  theme('gunbatimi', 'Gün Batımı', 'Palmiyeler, martılar ve parıldayan deniz.', 'gunbatimi', { particles: [P('dust', .3)], extras: ['gulls'], items: [N('semsiye', .2, .95), K(.31, 'tatilci', 'kum'), K(.4, 'korsan', 'kum', .85), K(.7, 'asci', 'kum', .8)], special: 'dolphins', sound: 'waves' }),
  theme('uzay', 'Derin Uzay', 'Bulutsular, halkalı gezegen ve kayan yıldızlar.', 'uzay', { particles: [P('dust', .3, { color: '#bcd0ff' })], extras: ['meteors'], items: [N('roket', .16, .9), K(.27, 'astronot', 'tas'), K(.36, 'yazilimci', 'tas', .8), N('ufo', .72, .7, {}, { y: .34 })], special: 'meteorshower', sound: 'space', fx: { parallax: .8 } }),
  theme('derin', 'Derin Deniz', 'Işık huzmeleri, balık sürüleri ve ara sıra geçen dev balina.', 'derin', { particles: [P('bubble', .5), P('jelly', .4)], extras: ['fish'], items: [N('denizalti', .7, .75, {}, { y: .5 }), K(.24, 'korsan', 'su'), K(.34, 'tatilci', 'su', .8)], special: 'whale', sound: 'deep' }),
  theme('atesbocegi', 'Ateş Böcekleri', 'Mehtaplı çayırda yanıp sönen ışıklar. Fareyi takip ederler.', 'atesbocegi', { particles: [P('firefly', .6), P('dandelion', .25)], items: [N('cadir', .2, .95), N('kampates', .32, .85), K(.41, 'bere', 'cim', .85), K(.24, 'cayci', 'cim', .8)], special: 'formation', sound: 'night' }),
  theme('ramazan', 'Ramazan Geceleri', 'Minareler arasında mahya, asılı fanuslar ve hilal.', 'ramazan', { particles: [P('lantern', .3), P('dust', .3)], garland: { on: true, style: 'fanus', mode: 'fade', palette: 'altin' }, extras: ['meteors'], items: [K(.22, 'davulcu', 'kum'), K(.32, 'cayci', 'kum', .85), N('lamba', .14, .9), N('fener', .86, .7, {}, { y: .36 })], special: 'lanterns', sound: 'none' }),
  theme('ask', 'Sevgililer Günü', 'Pembe gökyüzü, balonlar ve kalpler.', 'ask', { particles: [P('heart', .45), P('dust', .25)], extras: ['gulls'], items: [N('donmedolap', .16, 1.1, { renk: '#e8608a', hiz: 1 }), K(.34, 'klasik', 'seker'), K(.42, 'nine', 'seker', .88), N('balon', .78, .6, { renk: '#ff7aa8' }, { y: .5 })], special: 'hearts', sound: 'none' })
];
export const byId = id => THEMES.find(t => t.id === id);

export const SPECIALS = { plow: 'Kar küreyici', sweeper: 'Yaprak süpürme aracı', gust: 'Rüzgâr fırtınası', witch: 'Uçan cadı', storm: 'Şimşek fırtınası', dolphins: 'Yunuslar', meteorshower: 'Meteor yağmuru', whale: 'Dev balina', formation: 'Işıktan kalp', lanterns: 'Dilek fenerleri', hearts: 'Kalp patlaması', fireworks: 'Havai fişek' };
export const EXTRAS = { sleigh: 'Noel Baba geçişi', midnight: 'Gece yarısı havai fişek (31 Aralık)', smoke: 'Baca dumanı', fireworks: 'Ara sıra havai fişek', meteors: 'Kayan yıldızlar', bats: 'Yarasalar', gulls: 'Kuşlar', fish: 'Balık sürüsü', lightning: 'Şimşek' };
export const SOUNDS = { none: 'Yok', wind: 'Kış rüzgârı', rain: 'Yağmur', waves: 'Dalgalar', night: 'Gece ve cırcır böcekleri', birds: 'Kuşlar', leaves: 'Hışırtılı orman', fire: 'Şömine', space: 'Uzay uğultusu', deep: 'Su altı' };
export const GARLANDS = { bulbs: 'Ampul', star5: 'Yıldız', heart: 'Kalp', pumpkin: 'Balkabağı', fanus: 'Fanus', lantern: 'Fener' };
export const GARLAND_MODES = { twinkle: 'Parıltı', chase: 'Koşan ışık', fade: 'Yavaş geçiş', steady: 'Sabit' };
export const PALETTES = { renkli: ['#ff4f4f', '#ffc83d', '#4fe06a', '#4fb4ff', '#d77bff'], altin: ['#ffd27a', '#ffe6ad', '#ffbf52'], buz: ['#bfe6ff', '#ffffff', '#8ac6ff'], turuncu: ['#ff8a24', '#a05bff', '#ffb347'], pembe: ['#ff6f9f', '#ffc2d6', '#ff9ac0'] };
const names = { yilbasi: 'Yılbaşı köyü', ipek: 'İpek kurdeleler', kuzey: 'Kutup gölü', sonbahar: 'Sonbahar ormanı', sakura: 'Sakura', cadilar: 'Perili ev', yagmur: 'Neon şehir', gunbatimi: 'Gün batımı', uzay: 'Uzay', derin: 'Deniz altı', atesbocegi: 'Gece çayırı', ramazan: 'Ramazan gecesi', ask: 'Pembe gökyüzü' };
export const SCENE_NAMES = names;

const isObj = v => v && typeof v === 'object' && !Array.isArray(v);
export function merge(a, b) { if (!isObj(b)) return b === undefined ? a : b; const o = { ...(isObj(a) ? a : {}) }; for (const k in b) if (b[k] !== null && b[k] !== undefined) o[k] = merge(o[k], b[k]); return o; }
/** Host'tan gelen {id, recipe, over} üçlüsünü tam tarife çevirir. */
export function resolve(id, recipe, over) { const base = recipe ? merge(BLANK, recipe) : (byId(id) || THEMES[0]); return over ? merge(base, over) : base; }
