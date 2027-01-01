// WebGL2 yardımcıları: program, doku, sprite yığını. Koordinatlar "sanal birim": yükseklik her zaman 1080.
export const VH = 1080;

export function createGL(canvas, transparent) {
  const gl = canvas.getContext('webgl2', { alpha: transparent, premultipliedAlpha: true, antialias: false, depth: false, stencil: false, powerPreference: 'low-power', preserveDrawingBuffer: false });
  if (!gl) throw new Error('WebGL2 kullanılamıyor');
  gl.enable(gl.BLEND); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
  gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, true);
  return gl;
}

export function program(gl, vs, fs) {
  const p = gl.createProgram();
  for (const [type, src] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
    const s = gl.createShader(type); gl.shaderSource(s, '#version 300 es\nprecision highp float;\n' + src); gl.compileShader(s);
    if (!gl.getShaderParameter(s, gl.COMPILE_STATUS) && !gl.isContextLost()) throw new Error(gl.getShaderInfoLog(s) + '\n' + src.slice(0, 300));
    gl.attachShader(p, s);
  }
  gl.linkProgram(p);
  if (!gl.getProgramParameter(p, gl.LINK_STATUS) && !gl.isContextLost()) throw new Error(gl.getProgramInfoLog(p));
  const u = {}, n = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS) || 0;
  for (let i = 0; i < n; i++) { const a = gl.getActiveUniform(p, i); u[a.name.replace('[0]', '')] = gl.getUniformLocation(p, a.name); }
  return { p, u };
}

export function texture(gl, src, { mip = false, repeat = false } = {}) {
  const t = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, t);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, src);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, mip ? gl.LINEAR_MIPMAP_LINEAR : gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, repeat ? gl.REPEAT : gl.CLAMP_TO_EDGE);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
  if (mip) gl.generateMipmap(gl.TEXTURE_2D);
  return t;
}

export function target(gl, w, h) {
  w = Math.max(2, w | 0); h = Math.max(2, h | 0);
  const tex = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, tex);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, w, h, 0, gl.RGBA, gl.UNSIGNED_BYTE, null);
  for (const k of [gl.TEXTURE_MIN_FILTER, gl.TEXTURE_MAG_FILTER]) gl.texParameteri(gl.TEXTURE_2D, k, gl.LINEAR);
  for (const k of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, k, gl.CLAMP_TO_EDGE);
  const fb = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, fb);
  gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, tex, 0);
  gl.bindFramebuffer(gl.FRAMEBUFFER, null);
  return { tex, fb, w, h };
}

// Tam ekran üçgen. v: 0..1, y aşağı doğru artar (tuval gibi).
export const FULL_VS = `out vec2 v; void main(){ vec2 p=vec2((gl_VertexID<<1)&2, gl_VertexID&2); v=vec2(p.x,1.-p.y); gl_Position=vec4(p*2.-1.,0,1); }`;

const SPRITE_VS = `
layout(location=0) in vec4 a; layout(location=1) in vec4 b; layout(location=2) in vec4 c;
uniform vec2 uView; uniform vec2 uGrid; out vec2 v; out vec4 col; flat out float add;
void main(){
  vec2 q=vec2(gl_VertexID&1, gl_VertexID>>1); vec2 d=(q-.5)*a.zw; float s=sin(b.x), k=cos(b.x);
  vec2 p=a.xy+vec2(d.x*k-d.y*s, d.x*s+d.y*k);
  gl_Position=vec4(p.x/uView.x*2.-1., 1.-p.y/uView.y*2., 0,1);
  float t=b.y; vec2 cell=vec2(mod(t,uGrid.x), floor(t/uGrid.x)); v=(cell+mix(vec2(.015),vec2(.985),q))/uGrid;
  add=b.z; col=c; }`;
const SPRITE_FS = `in vec2 v; in vec4 col; flat in float add; uniform sampler2D uTex; out vec4 o;
void main(){ vec4 t=texture(uTex,v); t.rgb*=col.rgb; t*=col.a; o=vec4(t.rgb, t.a*(1.-add)); }`;

/** Aynı dokudan çok sayıda parçayı tek çizim çağrısında çizer. */
export class Batch {
  constructor(gl, cap = 4096) {
    this.gl = gl; this.prog = program(gl, SPRITE_VS, SPRITE_FS); this.data = new Float32Array(cap * 12); this.cap = cap; this.n = 0;
    this.vao = gl.createVertexArray(); gl.bindVertexArray(this.vao);
    this.buf = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, this.buf); gl.bufferData(gl.ARRAY_BUFFER, this.data.byteLength, gl.DYNAMIC_DRAW);
    for (let i = 0; i < 3; i++) { gl.enableVertexAttribArray(i); gl.vertexAttribPointer(i, 4, gl.FLOAT, false, 48, i * 16); gl.vertexAttribDivisor(i, 1); }
    gl.bindVertexArray(null);
  }
  begin(tex, vw, gx = 1, gy = 1) { this.tex = tex; this.vw = vw; this.gx = gx; this.gy = gy; this.n = 0; }
  push(x, y, w, h, rot, tile, add, r, g, b, a) {
    if (this.n >= this.cap) this.flush();
    const d = this.data; let i = this.n++ * 12;
    d[i++] = x; d[i++] = y; d[i++] = w; d[i++] = h; d[i++] = rot; d[i++] = tile; d[i++] = add; d[i++] = 0; d[i++] = r; d[i++] = g; d[i++] = b; d[i] = a;
  }
  flush() {
    if (!this.n) return; const gl = this.gl;
    gl.useProgram(this.prog.p); gl.bindVertexArray(this.vao); gl.bindBuffer(gl.ARRAY_BUFFER, this.buf);
    gl.bufferSubData(gl.ARRAY_BUFFER, 0, this.data, 0, this.n * 12);
    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.tex);
    gl.uniform2f(this.prog.u.uView, this.vw, VH); gl.uniform2f(this.prog.u.uGrid, this.gx, this.gy);
    gl.drawArraysInstanced(gl.TRIANGLE_STRIP, 0, 4, this.n); gl.bindVertexArray(null); this.n = 0;
  }
}

export function mulberry(seed) { let a = seed >>> 0; return () => { a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
export const clamp = (v, a = 0, b = 1) => v < a ? a : v > b ? b : v;
export const lerp = (a, b, t) => a + (b - a) * t;
export function hex(c) { const n = parseInt(c.slice(1), 16); return [(n >> 16 & 255) / 255, (n >> 8 & 255) / 255, (n & 255) / 255]; }
