// Sahne gölgelendiricileri. "bake" olanlar bir kez çizilip dokuya kaydedilir, diğerleri düşük çözünürlükte canlı çizilir.
const NOISE = `
in vec2 v; out vec4 o; uniform vec2 uSize, uOff; uniform float uT, uBoost; uniform float P[8]; uniform vec3 C[5]; uniform sampler2D uTex;
float h1(vec2 p){ p=fract(p*vec2(123.34,456.21)); p+=dot(p,p+45.32); return fract(p.x*p.y); }
float vn(vec2 p){ vec2 i=floor(p), f=fract(p); f=f*f*f*(f*(f*6.-15.)+10.); return mix(mix(h1(i),h1(i+vec2(1,0)),f.x), mix(h1(i+vec2(0,1)),h1(i+vec2(1,1)),f.x), f.y); }
const mat2 R=mat2(.8,.6,-.6,.8);
float fbm(vec2 p){ float a=.5,s=0.; for(int i=0;i<5;i++){ s+=a*vn(p); p=R*p*2.03+17.1; a*=.5; } return s; }
float rfbm(vec2 p){ float a=.5,s=0.,w=1.; for(int i=0;i<6;i++){ float n=1.-abs(vn(p)*2.-1.); n*=n; s+=a*n*w; w=clamp(n*1.6,0.,1.); p=R*p*2.05+9.7; a*=.5; } return s; }
`;
export const FX = {
  // P: taban y, yükseklik, frekans, tohum, kar miktarı, ışık yönü, pus. C: kaya, kar, gölge, pus
  mountains: NOISE + `
  float rd(float x,float s){ return 1.-abs(vn(vec2(x,s))*2.-1.); }
  float ridge(float x){ float q=x*P[2]+P[3]*7.; float n=rd(q,P[3])*.62+rd(q*2.3+4.,P[3]+2.)*.25+rd(q*5.1,P[3]+5.)*.1+rd(q*12.,P[3]+9.)*.035+rd(q*31.,3.)*.012; return P[0]-P[1]*n*(.62+.5*vn(vec2(q*.6,P[3]+4.))); }
  void main(){ vec2 p=v*uSize+uOff; float r=ridge(p.x); float d=p.y-r; if(d<-1.5){ o=vec4(0); return; }
    float al=smoothstep(-1.2,1.2,d);
    vec2 q=vec2(p.x*P[2]*3.4+(ridge(p.x)-P[0])*.0016, d*P[2]*1.35)+P[3]; q.x+=(fbm(q*1.7)-.5)*.42;
    float e=.035; float a=rfbm(q), b=rfbm(q+vec2(e*P[5],-e*.6)); float slope=(ridge(p.x+22.)-ridge(p.x-22.))*.022*P[5]*exp(-d/140.);
    float light=clamp(.5+(a-b)*5.5+slope*.38,0.,1.);
    float alt=1.-clamp(d/(P[1]*.95),0.,1.); float s=smoothstep(.36,.6, alt*.75*P[4]+a*.42-(1.-light)*.14);
    vec3 rock=mix(C[2],C[0],light); vec3 snow=mix(C[2]*1.25,C[1],smoothstep(.12,.8,light));
    vec3 c=mix(rock,snow,s); c=mix(c,C[3],pow(clamp((p.y-(P[0]-P[1]*.75))/(P[1]*1.05),0.,1.),1.5)*P[6]);
    o=vec4(c*al,al); }`,
  // C: gök üst, orta, alt. P0: ufuk
  clouds: NOISE + ` // P: yoğunluk, ölçek, üst y, alt y, hız, güneş x, güneş y. C: aydınlık, gölge, kenar
  void main(){ vec2 p=v*uSize+uOff; vec2 q=vec2(p.x*P[1]*.55+uT*P[4], p.y*P[1]*1.5); vec2 w=vec2(fbm(q+3.1),fbm(q+8.7));
    float n=fbm(q+w*1.1), n2=fbm(q+w*1.1+vec2(.05*clamp((P[5]-p.x)/420.,-1.,1.),-.09)); float band=smoothstep(P[2]-120.,P[2]+80.,p.y)*(1.-smoothstep(P[3]-140.,P[3],p.y));
    float d=smoothstep(1.-P[0],1.-P[0]+.34,n+.22)*band; float lit=clamp(.5+(n-n2)*4.5,0.,1.);
    float sun=exp(-distance(p,vec2(P[5],P[6]))/420.);
    vec3 c=mix(C[1],C[0],lit*.8+sun*.35); c+=C[2]*sun*(1.-d)*.9; d*=.92; o=vec4(c*d,d); }`,
  aurora: NOISE + ` // P: taban y, boy, parlaklık. C: alt, orta, üst
  float cur(vec2 p,float i,out float hgt){ float x=p.x*.0011+i*3.7; float l=P[0]-i*70.+ (fbm(vec2(x*1.4+uT*.018,i*5.+uT*.022))-.5)*430.; float up=l-p.y;
    float ray=.42+.58*vn(vec2(x*34.+fbm(vec2(x*5.,uT*.05))*5.,uT*.12+i*9.)); ray*=.6+.4*vn(vec2(x*110.-uT*.1,i)); float tall=P[1]*(.5+.8*vn(vec2(x*3.-uT*.03,i+2.)));
    hgt=clamp(up/tall,0.,1.); float patchy=smoothstep(.2,.62,fbm(vec2(x*1.1-uT*.015,i*7.+uT*.01))); return (up<0.?exp(up/34.):exp(-up/tall*2.4))*ray*patchy; }
  void main(){ vec2 p=v*uSize+uOff; vec3 s=vec3(0); for(float i=0.;i<3.;i++){ float h; float a=cur(p,i,h); vec3 c=mix(C[0],C[1],smoothstep(0.,.35,h)); c=mix(c,C[2],smoothstep(.25,.85,h)); s+=c*a*(1.-i*.2); }
    s*=P[2]*(1.+uBoost); s=1.-exp(-s*1.5); o=vec4(s, 0.); }`,
  fog: NOISE + ` // P: üst y, alt y, yoğunluk, hız, ölçek. C: renk
  void main(){ vec2 p=v*uSize+uOff; float t=uT*P[3]; vec2 q=vec2(p.x*P[4],p.y*P[4]*2.6); float n=fbm(q+vec2(t,0.)+fbm(q*.7-vec2(t*.6,0.)));
    float b=smoothstep(P[0],mix(P[0],P[1],.55),p.y)*(1.-smoothstep(mix(P[0],P[1],.8),P[1]+40.,p.y)*.35); float a=clamp(smoothstep(.3,.85,n)*b*P[2],0.,1.); o=vec4(C[0]*a,a); }`,
  silk: NOISE + ` // P: orta y, genlik, parlaklık, 7: müziğin ritmi. C: 0-3 kurdele renkleri, 4 zemin
  void main(){ vec2 p=v*uSize+uOff; float x=p.x*.001, t=uT; vec3 s=vec3(0); float bas=P[7];
    for(int n=0;n<7;n++){ float i=float(n), k=i/6.; float y=P[0]+(k-.5)*P[1]*1.5+sin(x*(1.75+.21*i)+t*(.085+.013*i)+i*1.9)*P[1]*(.62-.05*i)+sin(x*3.4-t*.06+i*2.6)*P[1]*.17*(1.+bas);
      float w=85.+95.*(.5+.5*sin(x*2.3+t*.07+i*1.3)); float d=(p.y-y)/w; float ince=.72+.28*sin(d*46.+sin(x*7.+i)*2.6)*exp(-abs(d)*.5);
      float kenar=exp(-abs(d)*13.), govde=d>0.?exp(-d*1.15)*.42:exp(d*9.)*.3; int a=n%4, b=(n+1)%4; vec3 c=mix(C[a],C[b],.5+.5*sin(x*1.6+i*1.1+t*.045)); float yan=.5+.5*sin(x*1.15+i*.9-t*.05);
      s+=c*(kenar*(.55+.75*yan)+govde*ince*(.35+.65*yan))*(1.+bas*1.5); }
    s=1.-exp(-s*P[2]*(1.+uBoost*.5)); vec3 z=C[4]*(1.25-.75*length((v-.5)*vec2(1.1,1.3))); o=vec4(z+s+(h1(p)-.5)*.012,1); }`,
  nebula: NOISE + ` // C: boşluk, renk1, renk2, renk3. P: tohum, yoğunluk
  void main(){ vec2 p=(v*uSize+uOff)*.00135+P[0]; vec2 a=vec2(fbm(p*1.4),fbm(p*1.4+5.2)); vec2 b=vec2(fbm(p*1.7+3.*a+1.7),fbm(p*1.7+3.*a+8.3)); float n=fbm(p*1.6+2.6*b);
    float band=exp(-pow((v.y-.5+(v.x-.5)*.55+(a.x-.5)*.5)*2.3,2.)); float d=smoothstep(.28,.85,n)*band*P[1];
    vec3 c=C[0]; c+=C[1]*d*1.1; c+=C[2]*smoothstep(.45,.95,b.x)*band*P[1]*.95; c+=C[3]*pow(smoothstep(.62,1.15,n*b.y*2.1),2.)*band*P[1]*.62; c=c/(1.+max(max(c.r,c.g),c.b)*.55); c*=1.-.62*smoothstep(.48,.78,fbm(p*4.+a*2.))*band;
    vec2 g=(v*uSize+uOff)/3.2; vec2 id=floor(g); float s=h1(id); float st=step(.9968-band*.004,s)*smoothstep(.75,.0,length(fract(g)-.5)); c+=st*mix(vec3(.7,.8,1.),vec3(1.,.88,.72),h1(id+7.))*(.35+h1(id+3.)*.75);
    o=vec4(c,1); }`,
  godrays: NOISE + ` // P: x, güç. C: renk
  void main(){ vec2 p=v*uSize+uOff; vec2 d=p-vec2(P[0],-420.); float a=atan(d.x,d.y); float r=vn(vec2(a*13.+uT*.05,uT*.09))*.6+vn(vec2(a*31.-uT*.07,uT*.13+4.))*.4; r=pow(smoothstep(.3,.95,r),1.6);
    float f=exp(-p.y/620.)*exp(-pow(a*1.35,2.)); vec2 q=p*.011; float ca=0.; for(int i=0;i<3;i++){ q+=vec2(sin(q.y*1.3+uT*.5),cos(q.x*1.1+uT*.42))*.8; ca+=abs(sin(q.x)*sin(q.y)); } ca=pow(ca/3.,3.)*exp(-p.y/160.)*.9;
    o=vec4(C[0]*(r*f+ca)*P[1],0.); }`,
  // uTex: önceki katmanların birleşimi. P: ufuk y, dalga, koyuluk, parıltı x, parıltı gücü, ölçek. C: su rengi, parıltı rengi
  reflect: NOISE + `
  void main(){ vec2 p=v*uSize+uOff; float d=p.y-P[0]; if(d<0.){ o=vec4(0); return; } float k=d/(1080.-P[0]+1.); float per=1./(.02+k*.9);
    vec2 q=vec2((p.x-uSize.x*.5)*.0042*pow(per,.82)*P[5], log(d+14.)*15.*P[5]); float t=uT*.55; float n=vn(q+vec2(t*.6,-t*1.7))+.55*vn(q*2.3+vec2(-t,-t*2.6)); n=n/1.55-.5; float n2=vn(q*vec2(1.7,1.4)+vec2(t*.9,t*1.4)+9.)-.5;
    vec2 s=vec2(p.x+(n*70.+n2*26.)*P[1]*(.25+k), P[0]-d*1.02+(n*150.)*P[1]*(.12+k)); s.y=min(s.y,P[0]-1.);
    vec3 c=texture(uTex,(s-uOff)/uSize).rgb; c=mix(c,C[0],P[2]*(.45+.55*k)+.0); c*=1.+n*.42*P[1];
    float gl=exp(-pow((p.x-P[3])/(42.+d*.62),2.)); float sp=smoothstep(.16,.36,n+n2*.45)*gl*P[4]; c+=C[1]*(sp*1.15+gl*P[4]*.13);
    float al=smoothstep(0.,2.5,d); o=vec4(c*al,al); }`,
  gradient: NOISE + ` // Hareketli renk geçişi (kendi duvar kağıdın için)
  void main(){ vec2 p=v*vec2(uSize.x/uSize.y,1.); float t=uT*.05*P[0]; vec2 q=p+vec2(vn(p*1.6+t),vn(p*1.6-t+7.))*.9; float a=vn(q*1.3+vec2(t,0.)), b=vn(q*1.5-vec2(0.,t*1.2)+3.);
    vec3 c;
    if(P[1]<.5){ c=mix(C[0],C[1],smoothstep(.2,.8,a)); c=mix(c,C[2],smoothstep(.35,.85,b)); }
    else if(P[1]<1.5){ float y=v.y+(a-.5)*.22+(b-.5)*.1; c=mix(C[0],C[1],smoothstep(.02,.6,y)); c=mix(c,C[2],smoothstep(.52,1.,y)); }
    else if(P[1]<2.5){ c=C[0]; for(int i=0;i<6;i++){ float k=float(i)/5.; float y=.24+k*.62+.05*sin(p.x*(2.2+k*1.6)+t*(5.+k*4.)+k*9.)+.03*sin(p.x*5.1-t*6.+k*4.); vec3 w=k<.5?mix(C[0],C[1],.25+k*1.5):mix(C[1],C[2],(k-.5)*2.); c=mix(c,w,smoothstep(0.,.004,v.y-y)); c*=1.-.16*smoothstep(-.05,0.,v.y-y)*(1.-smoothstep(0.,.004,v.y-y)); } }
    else if(P[1]>4.5){ vec2 q=(v-.5)*vec2(uSize.x/uSize.y,1.); float r=length(q)*2.2+fbm(q*2.+t)*.5-t*.8; float k=.5+.5*sin(r*6.283), m=.5+.5*sin(r*3.14+1.); c=mix(C[0],mix(C[1],C[2],m),smoothstep(.1,.95,k)*.85); c*=1.-.35*dot(q,q); }
    else if(P[1]>3.5){ vec2 w=vec2(fbm(p*1.5+t*.6),fbm(p*1.5-t*.5+5.)); vec2 z=vec2(fbm(p*1.6+3.2*w+1.7),fbm(p*1.6+3.2*w+8.)); float n=fbm(p*1.3+2.8*z); c=mix(C[0],C[1],smoothstep(.25,.7,n)); c=mix(c,C[2],smoothstep(.5,.85,z.x*n*1.9)); c+=pow(smoothstep(.55,.9,n),2.)*C[2]*.35; }
    else { c=C[0]; for(int i=0;i<9;i++){ float k=float(i); vec2 g=vec2((.5+.52*sin(k*2.4+t*(.9+.13*k)))*uSize.x/uSize.y,.5+.5*cos(k*1.7+t*(.7+.11*k))); float r=.16+.13*fract(k*.37); c=mix(c,mod(k,2.)<1.?C[1]:C[2],smoothstep(r*2.1,0.,distance(p,g))*.62); } }
    c+=(h1(v*uSize)-.5)/160.; o=vec4(c,1); }`
};

// Kullanıcının fotoğrafı: boyalı bölgeleri dalgalandırır / sallar / ışıldatır.
export const PHOTO_FS = `in vec2 v; out vec4 o; uniform sampler2D uTex,uMask; uniform vec2 uView; uniform float uAsp,uT,uZoom,uHasMask; uniform vec2 uPan; uniform vec3 uAmt; uniform vec4 uAk,uDon; uniform vec2 uGec; uniform float uSig;
float h1(vec2 p){ p=fract(p*vec2(123.34,456.21)); p+=dot(p,p+45.32); return fract(p.x*p.y); }
float vn(vec2 p){ vec2 i=floor(p), f=fract(p); f=f*f*(3.-2.*f); return mix(mix(h1(i),h1(i+vec2(1,0)),f.x), mix(h1(i+vec2(0,1)),h1(i+vec2(1,1)),f.x), f.y); }
// uDon: döndürülmüş kadraj (cos, sin, en, boy); uAk: akış yönü, gücü ve hız; uGec: slayt geçişi (tür, ilerleme)
void main(){ vec2 dn=(v-.5)*uView; dn=vec2(dn.x*uDon.x+dn.y*uDon.y,dn.y*uDon.x-dn.x*uDon.y)/abs(uDon.zw)*sign(uDon.zw); float va=abs(uDon.z/uDon.w); vec2 s=va>uAsp?vec2(1.,uAsp/va):vec2(va/uAsp,1.), kap=dn*s+.5; float bos=0.;
  if(uSig>.5){ s=va>uAsp?vec2(va/uAsp,1.):vec2(1.,uAsp/va); } vec2 uv=dn*s/uZoom+.5+uPan; vec3 glow=vec3(0);
  if(uSig>.5){ vec2 t=abs(uv-.5)-.5; bos=smoothstep(-.0008,.0008,max(t.x,t.y)); }
  if(uHasMask>.5){ vec3 m=texture(uMask,uv).rgb; vec2 q=uv*vec2(uAsp,1.); vec2 d=vec2(0);
    if(m.r>.004){ float t=uT*.9; float n=vn(q*vec2(26.,70.)+vec2(t*.7,-t*1.6))+.5*vn(q*vec2(60.,140.)+vec2(-t,-t*2.2)); d+=vec2((n-.75)*.011,(n-.75)*.007)*m.r*uAmt.x; }
    if(m.g>.004){ float ph=vn(q*3.)*6.; d+=vec2(sin(uT*1.15+q.x*5.+q.y*3.5+ph)*.0065+sin(uT*2.1+q.y*11.+ph)*.0022, cos(uT*.9+q.x*7.+ph)*.0018)*m.g*uAmt.y; }
    uv+=d; if(m.b>.004){ vec3 g=texture(uTex,uv).rgb; float f=vn(q*8.+vec2(uT*.55,-uT*.4))*.75+vn(q*19.+vec2(-uT*.9,uT*.7))*.45; glow=g*smoothstep(.12,.85,dot(g,vec3(.3,.59,.11)))*m.b*f*(.8+.2*sin(uT*1.4))*uAmt.z; } }
  vec3 c=texture(uTex,uv).rgb;
  if(uHasMask>.5&&uAk.z>0.){ float mr=texture(uMask,uv).r; if(mr>.02){ float f1=fract(uT*uAk.w), f2=fract(uT*uAk.w+.5); vec2 yn=uAk.xy*uAk.z*.09*mr/vec2(uAsp,1.); c=mix(c,mix(texture(uTex,uv-yn*(f1-.5)).rgb,texture(uTex,uv-yn*(f2-.5)).rgb,abs(1.-2.*f1)),smoothstep(.02,.25,mr)); } }
  c+=glow; if(bos>0.){ vec3 b=vec3(0); for(int i=0;i<16;i++){ float a=float(i)*2.39996, r=sqrt((float(i)+.5)/16.)*.09; b+=textureLod(uTex,clamp((kap-.5)*.86+.5+vec2(cos(a),sin(a))*r,0.,1.),4.).rgb; } c=mix(c,b/16.*.55,bos); }
  float a=uGec.y; if(a<1.){ if(uGec.x>2.5) a=smoothstep(0.,.16,a*1.16-vn(v*vec2(9.,6.))); else if(uGec.x>1.5) a=smoothstep(0.,.12,a*1.35-length((v-.5)*vec2(uView.x/uView.y,1.))); else if(uGec.x>.5) a=smoothstep(0.,.2,a*1.2-v.x); }
  o=vec4(c,1)*a; }`;

// Kar yüzeyi: yükseklik dokudan okunur, her yüzey bir satır.
export const SNOW_VS = `layout(location=0) in vec4 a; layout(location=1) in vec4 b; uniform vec2 uView; out vec2 p; flat out vec4 s; flat out vec2 e;
void main(){ vec2 q=vec2(gl_VertexID&1, gl_VertexID>>1); p=vec2(q.x*a.z, mix(-a.w, b.z, q.y)); s=vec4(b.x,b.y,a.z,b.w); e=a.xy; vec2 w=a.xy+p; gl_Position=vec4(w.x/uView.x*2.-1., 1.-w.y/uView.y*2.,0,1); }`;
export const SNOW_FS = `in vec2 p; flat in vec4 s; flat in vec2 e; out vec4 o; uniform sampler2D uH; uniform vec3 uTint,uShade; uniform float uT,uPx;
float h1(vec2 p){ p=fract(p*vec2(123.34,456.21)); p+=dot(p,p+45.32); return fract(p.x*p.y); }
void main(){ float u=clamp(p.x/s.z,0.,1.); vec2 ts=vec2(textureSize(uH,0)); float cx=(.5+u*(s.y-1.))/ts.x, ry=(s.x+.5)/ts.y; float h=texture(uH,vec2(cx,ry)).r; float hl=texture(uH,vec2(cx-2./ts.x,ry)).r, hr=texture(uH,vec2(cx+2./ts.x,ry)).r;
  vec2 w=e+p; float d=h+p.y; if(h<.15) discard; float al=smoothstep(-uPx,uPx,d)*smoothstep(.15,3.,h); float edge=s.w>0.?smoothstep(0.,7.,min(p.x,s.z-p.x)):1.;
  float lit=clamp(.62+(hr-hl)*-.05,0.,1.); vec3 c=mix(uShade,uTint,exp(-d*.045)*.75+.25*lit); c+=smoothstep(4.5,0.,d)*.16*lit;
  vec2 g=floor(w/3.); float r=h1(g); c+=step(.9925,r)*(.5+.5*sin(uT*2.2+r*4000.))*.4; c+=(h1(floor(w*1.5))-.5)*.025; al*=edge; o=vec4(min(c,1.)*al,al); }`;
