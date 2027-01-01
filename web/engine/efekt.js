// Son kat efektleri: sahne, fotoğraf ya da video önce bir dokuya çizilir, seçilen efektler tek geçişte üstüne uygulanır.
// Her efekt: ad, grup, varsayılan ayarları ve kaydırıcıları. g: güç, a: ikinci ayar, r/r2: renk.
export const EFEKT = {
  isima: { ad: 'Işıma', grup: 'Işık', v: { g: .5, a: .55 }, p: { g: 'Güç', a: 'Eşik' }, ne: 'Parlak yerler yumuşakça taşar.' },
  huzme: { ad: 'Işık huzmesi', grup: 'Işık', v: { g: .5, a: .25, r: '#ffe6b0' }, p: { g: 'Güç', a: 'Konum' }, ne: 'Yukarıdan süzülen güneş ışınları.' },
  sizinti: { ad: 'Işık sızıntısı', grup: 'Işık', v: { g: .45, a: .4, r: '#ff7a3a', r2: '#ff3a8a' }, p: { g: 'Güç', a: 'Hız' }, ne: 'Eski film makinelerindeki renkli ışık.' },
  fener: { ad: 'İmleç feneri', grup: 'Fare', v: { g: .6, a: .4 }, p: { g: 'Karanlık', a: 'Işığın genişliği' }, ne: 'Sahne kararır, imlecin çevresi aydınlanır.' },
  halka: { ad: 'İmleç dalgası', grup: 'Fare', v: { g: .5, a: .4 }, p: { g: 'Güç', a: 'Genişlik' }, ne: 'İmlecin çevresi su gibi dalgalanır.' },
  cam: { ad: 'Camda yağmur', grup: 'Hava', v: { g: .7, a: .45 }, p: { g: 'Yoğunluk', a: 'Damla boyu' }, ne: 'Damlalar camdan süzülür, arkasını kırar.' },
  sis: { ad: 'Sis', grup: 'Hava', v: { g: .45, a: .35, r: '#cfd8e8' }, p: { g: 'Yoğunluk', a: 'Hız' }, ne: 'Alttan yükselip süzülen sis.' },
  dalga: { ad: 'Su altı', grup: 'Hareket', v: { g: .4, a: .4 }, p: { g: 'Güç', a: 'Hız' }, ne: 'Bütün görüntü yavaşça dalgalanır.' },
  nabiz: { ad: 'Nabız', grup: 'Hareket', v: { g: .4, a: .4, m: true }, p: { g: 'Güç', a: 'Hız' }, ne: 'Görüntü nefes alır ya da müzikle atar.' },
  sars: { ad: 'El kamerası', grup: 'Hareket', v: { g: .35, a: .35 }, p: { g: 'Güç', a: 'Hız' }, ne: 'Hafif, doğal bir sallanma.' },
  ayna: { ad: 'Ayna', grup: 'Hareket', v: { g: 1, a: 0 }, p: { a: 'Dilim' }, ne: 'İkiye katlanan görüntüden kaleydoskoba.' },
  bulanik: { ad: 'Odak bulanıklığı', grup: 'Mercek', v: { g: .5, a: .5 }, p: { g: 'Güç', a: 'Net kalan yer' }, ne: 'Üst ve alt bulanıklaşır, minyatür gibi görünür.' },
  kromatik: { ad: 'Renk kayması', grup: 'Mercek', v: { g: .4 }, p: { g: 'Güç' }, ne: 'Kenarlarda kırmızı ve mavi ayrılır.' },
  keskin: { ad: 'Keskinlik', grup: 'Mercek', v: { g: .5 }, p: { g: 'Güç' }, ne: 'Ayrıntıları öne çıkarır.' },
  sinema: { ad: 'Sinema bandı', grup: 'Mercek', v: { g: .4 }, p: { g: 'Kalınlık' }, ne: 'Üstte ve altta siyah bant.' },
  gren: { ad: 'Film greni', grup: 'Eski ekran', v: { g: .35 }, p: { g: 'Güç' }, ne: 'İnce, canlı film dokusu.' },
  tarama: { ad: 'Tüplü ekran', grup: 'Eski ekran', v: { g: .5, a: .4 }, p: { g: 'Güç', a: 'Çizgi sıklığı' }, ne: 'Tarama çizgileri ve hafif kavis.' },
  bozulma: { ad: 'Yayın bozulması', grup: 'Eski ekran', v: { g: .4, a: .4 }, p: { g: 'Güç', a: 'Sıklık' }, ne: 'Ara sıra kayan ve bozulan görüntü.' },
  piksel: { ad: 'Piksel', grup: 'Eski ekran', v: { g: .35 }, p: { g: 'Boy' }, ne: 'Eski oyunlar gibi iri kareler.' },
  poster: { ad: 'Çizgi roman', grup: 'Renk', v: { g: .5, a: .5 }, p: { g: 'Renk azaltma', a: 'Çizgiler' }, ne: 'Az renk, belirgin çizgi.' },
  ikiton: { ad: 'İki renk', grup: 'Renk', v: { g: .8, r: '#1b1464', r2: '#ff9a6a' }, p: { g: 'Güç' }, ne: 'Koyular bir renge, açıklar diğerine döner.' },
  tabaka: { ad: 'Renk tabakası', grup: 'Renk', v: { g: .3, r: '#ff8a4a' }, p: { g: 'Güç' }, ne: 'Bütün sahneye tek renk katar.' }
};
export const GRUPLAR = ['Işık', 'Hava', 'Hareket', 'Mercek', 'Eski ekran', 'Renk', 'Fare'];
const v = (k, o = {}) => [k, { ...EFEKT[k].v, ...o }], g = (fx, ...e) => ({ fx, efekt: Object.fromEntries(e) });
export const GORUNUM = {
  'Eski kaset': g({ saturation: 1.15, contrast: 1.05 }, v('tarama', { g: .55 }), v('bozulma', { g: .45 }), v('kromatik', { g: .45 }), v('gren', { g: .4 })),
  'Rüya': g({ brightness: 1.06, contrast: .92, saturation: 1.1 }, v('isima', { g: .85, a: .4 }), v('bulanik', { g: .35 }), v('sizinti', { g: .3 })),
  'Siberpunk': g({ contrast: 1.12, saturation: 1.25 }, v('ikiton', { g: .5, r: '#1a0a4a', r2: '#ff4fc8' }), v('isima', { g: .7 }), v('kromatik', { g: .5 }), v('nabiz', { g: .3 })),
  'Yağmurlu cam': g({ brightness: .88, saturation: .85 }, v('cam', { g: .85 }), v('isima', { g: .35 }), v('sis', { g: .2 })),
  'Eski film': g({ saturation: .35, contrast: 1.08, hue: -8, vignette: .55 }, v('gren', { g: .7 }), v('sars', { g: .22 }), v('tabaka', { g: .25, r: '#d8a060' }), v('sizinti', { g: .3 })),
  'Su altı': g({ saturation: 1.1 }, v('dalga', { g: .6 }), v('huzme', { g: .6, r: '#a8f0ff' }), v('tabaka', { g: .35, r: '#1a8ac8' })),
  'Altın saat': g({ brightness: 1.03, saturation: 1.12 }, v('huzme', { g: .7 }), v('isima', { g: .55 }), v('tabaka', { g: .22, r: '#ffa24a' })),
  'Sinema': g({ contrast: 1.14, saturation: .9, vignette: .4 }, v('sinema'), v('gren', { g: .22 }), v('ikiton', { g: .22, r: '#0c2a3a', r2: '#ffb47a' })),
  'Piksel oyun': g({ saturation: 1.3, contrast: 1.08 }, v('piksel', { g: .4 }), v('poster', { g: .45, a: 0 }), v('tarama', { g: .25 })),
  'Çizgi roman': g({ saturation: 1.35 }, v('poster', { g: .6, a: .8 }), v('keskin', { g: .5 })),
  'Korku': g({ brightness: .72, saturation: .45, contrast: 1.15, vignette: .7 }, v('sis', { g: .6, r: '#8a98a0' }), v('gren', { g: .5 }), v('fener', { g: .55 })),
  'Minyatür': g({ saturation: 1.3, contrast: 1.06 }, v('bulanik', { g: .85 }), v('keskin', { g: .4 }))
};
export const efektler = c => Object.keys(c?.efekt || {}).filter(k => EFEKT[k] && c.efekt[k]).sort();
export const muzikIster = c => !!c?.efekt?.nabiz?.m;

const HEAD = `in vec2 v; out vec4 o; uniform sampler2D uTex; uniform vec2 uV,uM; uniform float uT,uB,uBlur;
float h1(vec2 p){ p=fract(p*vec2(123.34,456.21)); p+=dot(p,p+45.32); return fract(p.x*p.y); }
float vn(vec2 p){ vec2 i=floor(p), f=fract(p); f=f*f*(3.-2.*f); return mix(mix(h1(i),h1(i+vec2(1,0)),f.x), mix(h1(i+vec2(0,1)),h1(i+vec2(1,1)),f.x), f.y); }
float fbm(vec2 p){ float a=.5,s=0.; for(int i=0;i<4;i++){ s+=a*vn(p); p=mat2(.8,.6,-.6,.8)*p*2.03+17.1; a*=.5; } return s; }
float lum(vec3 c){ return dot(c,vec3(.3,.59,.11)); }
vec3 S(vec2 p){ p=clamp(p,.001,.999); return texture(uTex,vec2(p.x,1.-p.y)).rgb; }
vec3 bul(vec2 p,float r){ vec3 c=S(p)*.16; for(int i=0;i<14;i++){ float a=float(i)*2.39996, q=sqrt((float(i)+.7)/14.)*r; c+=S(p+vec2(cos(a),sin(a))*q/vec2(uV.x/uV.y,1.))*.06; } return c; }
`;
// kaydır: uv'yi değiştirenler, renk: sonucu değiştirenler. #K gücü, #A ikinci ayar, #R #S renkler.
const UV = {
  sars: 'p+=(vec2(vn(vec2(uT*(1.+3.*#A),3.)),vn(vec2(7.,uT*(1.+3.*#A))))-.5)*.035*#K; p=(p-.5)*(1.-.03*#K)+.5;',
  nabiz: 'p=(p-.5)*(1.-.09*#K*max(uB,uN*(.5+.5*sin(uT*(.6+3.*#A)))))+.5;',
  ayna: 'if(#A<.25) p.x=.5-abs(p.x-.5); else if(#A<.5) p=.5-abs(p-.5); else { vec2 q=(p-.5)*vec2(as,1.); float n=#A<.75?6.:10., k=6.28318/n, a=atan(q.y,q.x)+uT*.02; a=abs(mod(a,k)-k*.5); p=vec2(cos(a),sin(a))*length(q)/vec2(as,1.)*.9+.5; }',
  dalga: 'p+=vec2(sin(p.y*9.+uT*(.5+2.*#A))+.5*sin(p.y*21.-uT*(.8+2.*#A)),cos(p.x*8.+uT*(.4+1.8*#A)))*.0075*#K; p=(p-.5)*(1.-.022*#K)+.5;',
  halka: '{ vec2 d=(p-uM)*vec2(as,1.); float r=length(d), R=.06+.28*#A; p+=d/max(r,.001)*sin(r*70.-uT*7.)*.011*#K*smoothstep(R,0.,r); }',
  tarama: '{ vec2 q=p*2.-1.; q*=1.+.045*#K*dot(q.yx,q.yx); p=q*.5+.5; kes=step(0.,p.x)*step(p.x,1.)*step(0.,p.y)*step(p.y,1.); }',
  bozulma: '{ float z=floor(uT*9.), an=step(1.-.1-.5*#A,h1(vec2(floor(uT*1.3),2.))); float s=floor(p.y*(14.+30.*h1(vec2(z,1.)))); boz=an*step(.72,h1(vec2(s,z)))*#K; p.x+=(h1(vec2(s,z+5.))-.5)*.14*boz; p.x+=(vn(vec2(p.y*40.,uT*8.))-.5)*.004*#K; }',
  piksel: '{ vec2 n=vec2(as,1.)*mix(230.,30.,sqrt(#K)); p=(floor(p*n)+.5)/n; }',
  cam: `{ for(int i=0;i<3;i++){ float k=float(i), sc=mix(15.,5.,#A)*(1.+k*.75); vec2 q=p*vec2(as,1.)*vec2(sc,sc*.42); float kol=floor(q.x), hz=.12+.22*h1(vec2(kol,k)); q.y-=uT*hz+h1(vec2(kol,k+9.))*7.; vec2 id=floor(q), f=fract(q)-.5; float n=h1(id+k*17.); if(n>1.-.72*#K){ float y=.28*sin(uT*.5+n*40.); vec2 m=vec2((h1(id+3.)-.5)*.5,y), d=(f-m)*vec2(1.,2.38); float r=.13+.13*fract(n*31.); float e=length(d)/r; if(e<1.){ p-=d*.055*(1.-e*e)*(.5+.5*#K); parla+=smoothstep(.5,1.,e)*.05; } float iz=smoothstep(r*.5,0.,abs(f.x-m.x))*step(f.y,y)*smoothstep(-.5,y,f.y); p.x+=(f.x-m.x)*iz*.02; net=max(net,max(iz*.9,step(e,1.))); } }
    vec2 g=p*vec2(as,1.)*mix(74.,34.,#A), id=floor(g), f=fract(g)-.5; float n=h1(id), yas=fract(uT*.05+n*9.); if(n>1.-.4*#K){ vec2 d=f-(vec2(h1(id+1.),h1(id+2.))-.5)*.5; float r=.24*sin(yas*3.14); if(length(d)<r){ p-=d*.013; net=1.; } } }`
};
const RENK = {
  bulanik: 'c=mix(c,bul(p,.022*#K),smoothstep(.1,.42,abs(p.y-#A)));',
  cam: 'c=mix(bul(p,.014*#K),c,net)+parla;',
  kromatik: '{ vec2 d=(p-.5)*.02*#K*(.35+dot(p-.5,p-.5)*3.); c.r=mix(c.r,S(p+d).r,.9); c.b=mix(c.b,S(p-d).b,.9); }',
  bozulma: 'if(boz>0.){ c.r=S(p+vec2(.012,0.)).r; c.b=S(p-vec2(.012,0.)).b; c+=(h1(vec2(floor(v.y*200.),floor(uT*20.)))-.5)*.18*boz; }',
  keskin: '{ vec2 e=1.2/uV; vec3 n=(S(p+vec2(e.x,0.))+S(p-vec2(e.x,0.))+S(p+vec2(0.,e.y))+S(p-vec2(0.,e.y)))*.25; c=clamp(c+(c-n)*2.2*#K,0.,1.); }',
  isima: '{ vec3 b=vec3(0); for(int i=0;i<20;i++){ float a=float(i)*2.39996, r=sqrt((float(i)+.5)/20.)*.075; vec3 q=S(p+vec2(cos(a),sin(a))*r/vec2(as,1.)); b+=q*smoothstep(#A*.8,#A*.8+.3,lum(q))*(1.-float(i)/26.); } c=1.-(1.-c)*(1.-clamp(b*.13*#K,0.,1.)); }',
  sis: '{ float t=uT*(.02+.12*#A); vec2 q=v*vec2(as,1.)*2.2; float n=fbm(q+vec2(t,0.)+fbm(q*.8-vec2(t*.7,t*.2))); c=mix(c,#R,clamp(smoothstep(.28,.8,n)*(.25+.95*v.y)*#K*1.15,0.,.94)); }',
  huzme: '{ vec2 d=vec2((v.x-#A)*as,v.y+.32); float a=atan(d.x,d.y), r=vn(vec2(a*12.+uT*.06,uT*.08))*.6+vn(vec2(a*29.-uT*.08,uT*.11+4.))*.4; c+=#R*pow(smoothstep(.28,.92,r),1.5)*exp(-v.y*1.5)*exp(-a*a*1.1)*#K; }',
  sizinti: '{ float t=uT*(.05+.35*#A); float a=smoothstep(.62,0.,length((v-vec2(.02+.1*sin(t),.5+.45*sin(t*.7)))*vec2(1.5,1.))), b=smoothstep(.6,0.,length((v-vec2(.98-.1*sin(t*.8+2.),.5+.45*cos(t*.6)))*vec2(1.5,1.))); vec3 l=(#R*a*(.6+.4*sin(t*2.3))+#S*b*(.6+.4*cos(t*1.9)))*#K; c=1.-(1.-c)*(1.-clamp(l,0.,1.)); }',
  poster: '{ float n=mix(14.,3.,#K); vec3 k=floor(c*n+.5)/n; vec2 e=1.6/uV; float g1=lum(S(p+vec2(e.x,0.)))-lum(S(p-vec2(e.x,0.))), g2=lum(S(p+vec2(0.,e.y)))-lum(S(p-vec2(0.,e.y))); c=k*(1.-smoothstep(.09,.34,length(vec2(g1,g2)))*#A); }',
  ikiton: 'c=mix(c,mix(#R,#S,smoothstep(.02,.92,lum(c))),#K);',
  tabaka: 'c=mix(c,#R*(lum(c)*1.25+.08),#K);',
  tarama: '{ float n=mix(140.,460.,#A); c*=1.-#K*.42*(.5+.5*sin(p.y*n*6.28318)); c*=1.+.05*#K*sin(uT*3.+p.y*4.); c*=mix(vec3(1),vec3(1.06,.97,1.06),step(.5,fract(v.x*uV.x/3.))*#K); c*=kes; }',
  fener: '{ float r=length((v-uM)*vec2(as,1.)); c*=mix(1.,.12,#K*smoothstep(.07+.12*#A,.2+.5*#A,r)); }',
  gren: 'c+=(h1(v*uV+fract(uT*7.3)*311.)-.5)*.26*#K*(1.-.45*lum(c));',
  sinema: '{ float k=.03+.14*#K; c*=step(k,v.y)*step(v.y,1.-k); }'
};
const S1 = ['sars', 'nabiz', 'ayna', 'dalga', 'halka', 'tarama', 'bozulma', 'piksel', 'cam'], S2 = ['bulanik', 'cam', 'kromatik', 'bozulma', 'keskin', 'isima', 'poster', 'ikiton', 'tabaka', 'sis', 'huzme', 'sizinti', 'tarama', 'fener', 'gren', 'sinema'];
/** Yalnızca açık efektleri içeren gölgelendirici metni. */
export function kaynak(l) {
  const f = (k, s) => `{ float K_=E${l.indexOf(k)}.x, A_=E${l.indexOf(k)}.y; ${s.replaceAll('#K', 'K_').replaceAll('#A', 'A_').replaceAll('#R', `R${l.indexOf(k)}`).replaceAll('#S', `Q${l.indexOf(k)}`)} }\n`;
  return HEAD + l.map((_, i) => `uniform vec2 E${i}; uniform vec3 R${i},Q${i};`).join('') + `uniform float uN; void main(){ vec2 p=v; float as=uV.x/uV.y, kes=1., boz=0., net=0., parla=0.;\n` + S1.filter(k => l.includes(k)).map(k => f(k, UV[k])).join('') + 'vec3 c=uBlur>0.?bul(p,uBlur):S(p);\n' + S2.filter(k => l.includes(k)).map(k => f(k, RENK[k])).join('') + 'o=vec4(clamp(c,0.,1.),1.); }';
}
