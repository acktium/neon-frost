// NEON FROST (web) - browser side: loading, WebGL2 passes, WebAudio, input, frame loop.
// The game itself is the unchanged Python code, see web/py/web_boot.py.
'use strict';
import { touch } from './touch.js';
const W = 1280, H = 720;
const $ = (id) => document.getElementById(id);
const canvas = $('game');
const query = new URLSearchParams(location.search);
const phone = matchMedia('(pointer: coarse)').matches || query.has('touch');
let pyodide = null;

const NF = globalThis.NF = {
  mode: (playing) => touch.mode(playing),
  load: (k) => { try { return localStorage.getItem('neonfrost/' + k) || ''; } catch { return ''; } },
  save: (k, v) => { try { localStorage.setItem('neonfrost/' + k, v); } catch (e) { console.warn('save', e); } },
  erase: (k) => { try { localStorage.removeItem('neonfrost/' + k); } catch { /* private mode */ } },
  stats: { step: [], interval: [] },
};

// ============================================================ WebGL2: the passes of fx.GLRenderer.render
NF.gl = (() => {
  let gl, P, MAXL, prog = {}, tex = {}, src = {}, half;
  function compile(vs, fs, name) {
    const conv = (s) => s.trim()
      .replace('#version 330 core', '#version 300 es\nprecision highp float;\nprecision highp int;\nprecision highp sampler2D;\n' +
        'vec4 bgra(sampler2D s, vec2 uv) { return texture(s, uv).bgra; }')
      .replace(/texture\((u_frame|u_glow|u_ui|u_occ),/g, 'bgra($1,');      // pygame surfaces are BGRA in memory
    const sh = (type, s) => {
      const o = gl.createShader(type);
      gl.shaderSource(o, s); gl.compileShader(o);
      if (!gl.getShaderParameter(o, gl.COMPILE_STATUS)) throw new Error('shader ' + name + ': ' + gl.getShaderInfoLog(o));
      return o;
    };
    const p = gl.createProgram();
    gl.attachShader(p, sh(gl.VERTEX_SHADER, vs.trim().replace('#version 330 core', '#version 300 es')));
    gl.attachShader(p, sh(gl.FRAGMENT_SHADER, conv(fs)));
    gl.bindAttribLocation(p, 0, 'in_pos');
    gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error('link ' + name + ': ' + gl.getProgramInfoLog(p));
    const u = {};
    for (let i = 0; i < gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS); i++) {
      const n = gl.getActiveUniform(p, i).name.replace('[0]', '');
      u[n] = gl.getUniformLocation(p, n);
    }
    return { p, u };
  }
  function texture(w, h, float) {
    const t = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, t);
    for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR],
      [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
    gl.texStorage2D(gl.TEXTURE_2D, 1, float && half ? gl.RGBA16F : gl.RGBA8, w, h);
    return t;
  }
  function target(w, h, float) {
    const t = texture(w, h, float), f = gl.createFramebuffer();
    gl.bindFramebuffer(gl.FRAMEBUFFER, f);
    gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0);
    return { t, f, w, h };
  }
  const bind = (unit, t) => { gl.activeTexture(gl.TEXTURE0 + unit); gl.bindTexture(gl.TEXTURE_2D, t); };
  function draw(pr, dst, set) {
    gl.bindFramebuffer(gl.FRAMEBUFFER, dst ? dst.f : null);
    if (dst) gl.viewport(0, 0, dst.w, dst.h);
    gl.useProgram(pr.p);
    set(pr.u);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
  }
  function upload(unit, t, ptr, pitch, w, h) {
    bind(unit, t);
    const heap = pyodide._module.HEAPU8;
    gl.pixelStorei(gl.UNPACK_ROW_LENGTH, pitch);
    gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, w, h, gl.RGBA, gl.UNSIGNED_BYTE, heap.subarray(ptr, ptr + pitch * h * 4));
  }
  function setup() {
    gl = canvas.getContext('webgl2', { alpha: false, antialias: false, depth: false, stencil: false, powerPreference: 'high-performance' });
    if (!gl) throw new Error('Dieser Browser unterstützt WebGL 2 nicht.');
    half = !!gl.getExtension('EXT_color_buffer_float') || !!gl.getExtension('EXT_color_buffer_half_float');
    gl.disable(gl.BLEND); gl.disable(gl.DEPTH_TEST); gl.disable(gl.CULL_FACE);
    prog = {};
    for (const k of ['light', 'bright', 'down', 'blur', 'comp', 'present']) prog[k] = compile(src.vs, src[k], k);
    gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
    gl.enableVertexAttribArray(0);
    gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
    tex = { frame: texture(W, H), glow: texture(W, H), ui: texture(W, H), occ: texture(W / 4, H / 4),
      light: target(400, 225, true), b2: target(W / 2, H / 2, true), b4a: target(W / 4, H / 4, true), b4b: target(W / 4, H / 4, true),
      b8a: target(W / 8, H / 8, true), b8b: target(W / 8, H / 8, true), scene: target(W, H, false) };
  }
  canvas.addEventListener('webglcontextlost', (e) => e.preventDefault());
  canvas.addEventListener('webglcontextrestored', () => setup());
  return {
    init(json, params, maxLights) { src = JSON.parse(json); P = params; MAXL = maxLights; setup(); },
    render(buf, frame, glow, ui, occ) {
      if (gl.isContextLost()) return;
      const v = new Float32Array(pyodide._module.HEAPU8.buffer, buf, P + MAXL * 8);
      const lw = v[0], lh = v[1], n = v[2], split = v[3], lit = v[4];
      const cols = Math.min(W, lw + 2), rows = Math.min(H, lh + 2);        // only the part the zoomed camera shows
      upload(0, tex.frame, frame, W, cols, rows);
      upload(1, tex.glow, glow, W, cols, rows);
      upload(2, tex.ui, ui, W, W, H);
      upload(3, tex.occ, occ, W / 4, W / 4, H / 4);
      if (lit > 0.5) {
        draw(prog.light, tex.light, (u) => {
          gl.uniform1i(u.u_occ, 3); gl.uniform2f(u.u_res, W, H); gl.uniform2f(u.u_view, lw, lh);
          gl.uniform1i(u.u_nl, n); gl.uniform1f(u.u_split, split); gl.uniform1f(u.u_shadow, v[33]);
          gl.uniform4fv(u.u_lpos, v.subarray(P, P + MAXL * 4)); gl.uniform4fv(u.u_lcol, v.subarray(P + MAXL * 4, P + MAXL * 8));
        });
      }
      bind(4, tex.light.t);
      const common = (u) => {
        gl.uniform1i(u.u_frame, 0); gl.uniform1i(u.u_glow, 1); gl.uniform1i(u.u_light, 4);
        gl.uniform2f(u.u_res, W, H); gl.uniform2f(u.u_view, lw, lh);
        gl.uniform3f(u.u_ambient, v[5], v[6], v[7]); gl.uniform1f(u.u_lighting, lit);
      };
      draw(prog.bright, tex.b2, common);
      const down = (s, d) => { bind(7, s.t); draw(prog.down, d, (u) => { gl.uniform1i(u.u_tex, 7); gl.uniform2f(u.u_texel, 1 / s.w, 1 / s.h); }); };
      const blur = (s, d, x, y) => { bind(7, s.t); draw(prog.blur, d, (u) => { gl.uniform1i(u.u_tex, 7); gl.uniform2f(u.u_dir, x, y); }); };
      down(tex.b2, tex.b4a); blur(tex.b4a, tex.b4b, 1 / tex.b4a.w, 0); blur(tex.b4b, tex.b4a, 0, 1 / tex.b4a.h);
      down(tex.b4a, tex.b8a); blur(tex.b8a, tex.b8b, 1 / tex.b8a.w, 0); blur(tex.b8b, tex.b8a, 0, 1 / tex.b8a.h);
      bind(5, tex.b4a.t); bind(6, tex.b8a.t);
      bind(7, null);
      draw(prog.comp, tex.scene, (u) => {
        common(u);
        gl.uniform1i(u.u_bloom4, 5); gl.uniform1i(u.u_bloom8, 6);
        gl.uniform1f(u.u_time, v[8]); gl.uniform2f(u.u_shake, v[9], v[10]);
        gl.uniform1f(u.u_flash, v[11]); gl.uniform3f(u.u_flash_col, v[12], v[13], v[14]);
        ['u_hurt', 'u_snow', 'u_aberr', 'u_desat', 'u_split', 'u_split_a', 'u_split_o', 'u_split_w', 'u_rain', 'u_storm', 'u_fog',
          'u_clouds', 'u_sun', 'u_slant'].forEach((k, i) => gl.uniform1f(u[k], v[15 + i]));
        gl.uniform4f(u.u_ph, v[29], v[30], v[31], v[32]);
        gl.uniform1f(u.u_depth, v[34]); gl.uniform1f(u.u_prebaked, v[35]);
        gl.uniform1f(u.u_post, v[36]); gl.uniform1f(u.u_neon, v[37]);
        gl.uniform4f(u.u_cam, v[38], v[39], v[40], v[41]); gl.uniform1f(u.u_tilt, v[42]);
      });
      const b = layout();
      gl.bindFramebuffer(gl.FRAMEBUFFER, null);
      gl.viewport(0, 0, canvas.width, canvas.height);
      gl.clearColor(0, 0, 0, 1); gl.clear(gl.COLOR_BUFFER_BIT);
      gl.viewport(b.x, b.y, b.w, b.h);
      bind(5, tex.scene.t);
      draw(prog.present, null, (u) => {
        gl.uniform1i(u.u_scene, 5); gl.uniform1i(u.u_ui, 2); gl.uniform2f(u.u_res, W, H); gl.uniform1f(u.u_scale, b.s);
      });
    },
  };
})();

// letterbox in device pixels; also keeps the canvas resolution in step with the window
function layout() {
  const r = Math.min(window.devicePixelRatio || 1, phone ? 1.5 : 2);   // Android: weniger GPU-Last, Bild bleibt 1280x720
  const cw = Math.max(1, Math.round(canvas.clientWidth * r)), ch = Math.max(1, Math.round(canvas.clientHeight * r));
  if (canvas.width !== cw || canvas.height !== ch) { canvas.width = cw; canvas.height = ch; }
  const s = Math.min(cw / W, ch / H), w = Math.round(W * s), h = Math.round(H * s);
  return { s, w, h, x: (cw - w) >> 1, y: (ch - h) >> 1, r };
}

// ============================================================ WebAudio
NF.audio = (() => {
  let ctx, master, buffers = {}, voices = [], loops = {}, el = null, elGain = null, elVol = 1, playing = false, stopTimer = 0;
  const FILES = {};
  function loop(name) {
    let l = loops[name];
    if (!l && buffers[name]) {
      l = loops[name] = { g: ctx.createGain(), src: null };
      l.g.gain.value = 0; l.g.connect(master);
    }
    return l;
  }
  function glide(name, v, tau) {
    const l = loop(name);
    if (!l) return;
    clearTimeout(l.timer);
    if (v > 0 && !l.src) {
      l.src = ctx.createBufferSource(); l.src.buffer = buffers[name][0]; l.src.loop = true; l.src.connect(l.g); l.src.start();
    }
    l.g.gain.setTargetAtTime(v, ctx.currentTime, tau);
    if (v <= 0 && l.src) l.timer = setTimeout(() => { l.src.stop(); l.src.disconnect(); l.src = null; }, tau * 7000);
  }
  return {
    async load(progress) {
      ctx = new AudioContext({ sampleRate: 44100 });
      master = ctx.createGain(); master.connect(ctx.destination);
      if (query.has('mute')) master.gain.value = 0;
      el = new Audio(); el.loop = true; el.preload = 'auto';
      elGain = ctx.createGain(); elGain.gain.value = 0;
      ctx.createMediaElementSource(el).connect(elGain).connect(master);
      const [idx, bin] = await Promise.all([fetch('sounds.json').then((r) => r.json()), fetch('sounds.bin').then((r) => r.arrayBuffer())]);
      let done = 0;
      await Promise.all(Object.entries(idx).map(async ([name, parts]) => {
        const got = await Promise.all(parts.map(([o, n]) => ctx.decodeAudioData(bin.slice(o, o + n)).catch(() => null)));
        if (got.some((x) => x)) buffers[name] = got.filter((x) => x);
        progress(++done / Object.keys(idx).length);
      }));
    },
    resume: () => ctx && ctx.resume(),
    suspend: () => ctx && ctx.suspend(),
    state: () => ({ ctx: ctx && ctx.state, sounds: Object.keys(buffers).length, track: el && el.src, trackPlaying: !!el && !el.paused,
      trackGain: elGain && elGain.gain.value, trackPos: el && el.currentTime, loops: Object.keys(loops).filter((k) => loops[k].src), played: NF.audio.played }),
    played: 0,
    variants: () => Object.fromEntries(Object.entries(buffers).map(([k, v]) => [k, v.length])),
    sfx(name, i, l, r) {
      const b = buffers[name] && buffers[name][i];
      if (!b || ctx.state !== 'running') return;
      if (voices.length >= 24) voices.shift().stop();
      const s = ctx.createBufferSource(), gl = ctx.createGain(), gr = ctx.createGain(), m = ctx.createChannelMerger(2);
      s.buffer = b; gl.gain.value = l; gr.gain.value = r;
      s.connect(gl).connect(m, 0, 0); s.connect(gr).connect(m, 0, 1); m.connect(master);
      s.onended = () => { m.disconnect(); const k = voices.indexOf(s); if (k >= 0) voices.splice(k, 1); };
      voices.push(s); s.start(); NF.audio.played++;
    },
    synth(name, vol) {                                     // built-in loops, one at a time
      for (const k of Object.keys(loops)) if (k.startsWith('trk_') && k !== 'trk_' + name) glide(k, 0, 0.35);
      if (name) glide('trk_' + name, vol, 0.35);
    },
    ambience: (name, v) => glide(name, v, 0.5),
    trackLoad(file) {
      clearTimeout(stopTimer); el.pause(); playing = false;
      el.src = FILES[file] || 'music/' + file;
    },
    trackVolume(v) { elVol = v; if (playing) elGain.gain.setTargetAtTime(v, ctx.currentTime, 0.1); },
    trackPlay(start, fade) {
      clearTimeout(stopTimer);
      playing = true;
      if (start > 0) el.currentTime = start;
      elGain.gain.cancelScheduledValues(ctx.currentTime);
      elGain.gain.setValueAtTime(0, ctx.currentTime);
      elGain.gain.setTargetAtTime(elVol, ctx.currentTime, Math.max(0.01, fade / 3000));
      el.play().catch((e) => { if (e.name !== 'AbortError') console.warn('music', e.message); });
    },
    trackStop(fade) {
      playing = false; clearTimeout(stopTimer);
      if (!fade) { el.pause(); return; }
      elGain.gain.cancelScheduledValues(ctx.currentTime);
      elGain.gain.setTargetAtTime(0, ctx.currentTime, fade / 4000);
      stopTimer = setTimeout(() => el.pause(), fade * 1.2);
    },
    trackPos: () => (playing ? Math.round(el.currentTime * 1000) : -1),
  };
})();

// ============================================================ input
NF.input = (() => {
  let q = [], active = false;
  const inp = {
    x: W / 2, y: H / 2, focused: true,
    start() { active = true; },
    drain() { if (!q.length) return ''; const s = JSON.stringify(q); q = []; return s; },
    pads() {
      const out = [];
      for (const p of (navigator.getGamepads ? navigator.getGamepads() : [])) {
        if (!p || !p.connected || p.buttons.length < 16 || p.axes.length < 4) continue;
        out.push([p.index, Array.from(p.axes).slice(0, 4), p.buttons.map((b) => b.value)]);
      }
      if (touch.on) out.push([touch.index, touch.axes, touch.buttons]);
      return out.length ? JSON.stringify(out) : '';
    },
    rumble(i, low, high, ms) {
      if (i === touch.index) { if (navigator.vibrate) navigator.vibrate(Math.min(ms, 60)); return; }
      const p = navigator.getGamepads()[i];
      if (p && p.vibrationActuator) p.vibrationActuator.playEffect('dual-rumble', { duration: ms, strongMagnitude: low, weakMagnitude: high }).catch(() => {});
    },
  };
  const padsChanged = () => q.push(['pads', 0, 0]);
  inp.showTouch = () => touch.enable(true, padsChanged);
  addEventListener('touchstart', () => { if (active) inp.showTouch(); }, { passive: true });
  canvas.addEventListener('touchstart', (e) => e.preventDefault(), { passive: false });      // no simulated mouse clicks
  const move = (e) => {
    const b = layout(), r = canvas.getBoundingClientRect();
    inp.x = Math.min(W - 1, Math.max(0, ((e.clientX - r.left) * b.r - b.x) / b.s));
    inp.y = Math.min(H - 1, Math.max(0, ((e.clientY - r.top) * b.r - b.y) / b.s));
  };
  addEventListener('keydown', (e) => {
    if (e.isTrusted) touch.enable(false, padsChanged);                   // a real keyboard: hide the touch controls
    if (!active || e.ctrlKey || e.metaKey || e.altKey) return;          // browser shortcuts stay browser shortcuts
    if (!/^F([124-9]|1[0-2])$/.test(e.code)) e.preventDefault();
    if (!e.repeat) q.push(['kd', e.code, e.key]);
  });
  addEventListener('keyup', (e) => { if (active) q.push(['ku', e.code, '']); });
  addEventListener('mousemove', move);
  canvas.addEventListener('mousedown', (e) => { move(e); if (active) { e.preventDefault(); canvas.focus(); q.push(['mb', e.button, 1]); } });
  addEventListener('mouseup', (e) => { if (active) q.push(['mb', e.button, 0]); });
  canvas.addEventListener('contextmenu', (e) => e.preventDefault());
  canvas.addEventListener('wheel', (e) => { e.preventDefault(); if (active) q.push(['wh', e.deltaY < 0 ? 1 : -1, 0]); }, { passive: false });
  const blur = () => { inp.focused = false; touch.release(); q.push(['blur', 0, 0]); };
  addEventListener('blur', blur);
  addEventListener('focus', () => { inp.focused = true; });
  addEventListener('gamepadconnected', () => q.push(['pads', 0, 0]));
  addEventListener('gamepaddisconnected', () => q.push(['pads', 0, 0]));
  return inp;
})();

// ============================================================ loading and frame loop
const status = (text, f) => { $('status').textContent = text; if (f !== undefined) $('bar').style.width = Math.round(f * 100) + '%'; };

function fail(e) {
  console.error(e);
  NF.error = String(e && e.message || e);
  $('overlay').hidden = false; $('buttons').hidden = true; $('error').hidden = false;
  $('error').textContent = NF.error.split('\n').slice(-6).join('\n');
  status('Das Spiel konnte nicht weiterlaufen. Seite neu laden hilft meist.');
}

async function boot() {
  status('Python wird geladen …', 0.05);
  const { loadPyodide } = await import('./pyodide/pyodide.mjs');
  const audio = NF.audio.load((f) => { NF.audioProgress = f; }).catch((e) => console.warn('audio', e));
  pyodide = globalThis.PYO = await loadPyodide({ indexURL: new URL('pyodide/', location.href).href });
  status('Bibliotheken werden geladen …', 0.35);
  NF.blit = await fetch('blit.wasm').then((r) => r.arrayBuffer())
    .then((b) => WebAssembly.instantiate(b, { env: { memory: pyodide._module.memory } }))
    .then((m) => m.instance.exports.blit);
  await pyodide.loadPackage(['numpy', 'pygame-ce'], { messageCallback: () => {} });
  status('Spiel wird geladen …', 0.6);
  const zip = await fetch('game.zip').then((r) => { if (!r.ok) throw new Error('game.zip fehlt'); return r.arrayBuffer(); });
  pyodide.unpackArchive(zip, 'zip', { extractDir: '/game' });
  await audio;
  status('Die Stadt wird aufgebaut …', 0.75);
  await new Promise((r) => setTimeout(r, 30));
  const argv = [...(query.has('demo') ? ['--demo'] : []), ...(phone ? ['--phone'] : [])];
  pyodide.globals.set('ARGV', pyodide.toPy(argv));
  pyodide.runPython('import sys; sys.path.insert(0, "/game"); import web_boot; web_boot.prepare(ARGV)');
  const step = pyodide.runPython('web_boot.step');
  step();                                                   // sprites, fonts and the title screen
  status('Bereit', 1);
  $('buttons').hidden = false;
  NF.ready = true;
  return step;
}

function run(step) {
  let last = performance.now(), due = 0;
  const S = NF.stats;
  const tick = (now) => {
    requestAnimationFrame(tick2);
    if (now < due - 2) return;                              // displays above 60 Hz: the game runs at 60
    due = Math.max(due + 1000 / 60, now);
    const t0 = performance.now();
    if (!step()) { NF.ended = true; location.reload(); return; }
    const t1 = performance.now();
    S.step.push(t1 - t0); S.interval.push(now - last); last = now;
    if (S.step.length > 3600) { S.step.shift(); S.interval.shift(); }
  };
  const tick2 = (now) => { if (NF.ended || NF.error) return; try { tick(now); } catch (e) { fail(e); } };
  requestAnimationFrame(tick2);
}

const canFull = !!document.documentElement.requestFullscreen;             // not on the iPhone
async function fullscreen() {
  try {
    await document.documentElement.requestFullscreen({ navigationUI: 'hide' });
    if (phone && screen.orientation && screen.orientation.lock) await screen.orientation.lock('landscape').catch(() => {});
    if (navigator.keyboard && navigator.keyboard.lock) await navigator.keyboard.lock(['Escape']);
  } catch { /* the window is fine too */ }
}
document.addEventListener('fullscreenchange', () => document.body.classList.toggle('full', !!document.fullscreenElement));
if (canFull) $('fullbtn').onclick = fullscreen; else $('fullbtn').remove();

boot().then((step) => {
  const go = async (full) => {
    NF.audio.resume();
    if (touch.wanted()) NF.input.showTouch();
    if (navigator.wakeLock) navigator.wakeLock.request('screen').catch(() => {});
    if (full) await fullscreen();
    $('overlay').hidden = true;
    canvas.focus();
    NF.input.start();
    run(step);
  };
  if (!canFull || phone) $('startfull').hidden = true;          // a phone always starts in full screen if it can
  $('start').onclick = () => go(phone && canFull);
  $('startfull').onclick = () => go(true);
  if (query.has('autostart')) go(false);
}).catch(fail);

document.addEventListener('visibilitychange', () => {
  if (document.hidden) { NF.audio.suspend(); if (pyodide && NF.ready) { try { pyodide.runPython('web_boot.flush()'); } catch { /* closing */ } } } else {
    NF.audio.resume();
    if (touch.on && navigator.wakeLock) navigator.wakeLock.request('screen').catch(() => {});
  }
});
