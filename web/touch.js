// NEON FROST (web) - touch controls. They act as one more gamepad (standard mapping), so the game needs no change.
'use strict';
const root = document.getElementById('touch');
const axes = [0, 0, 0, 0], buttons = new Array(17).fill(0);
export const touch = { on: false, index: 99, axes, buttons };
const coarse = matchMedia('(pointer: coarse)');

// [css class, button index of the standard mapping, big label, small label]
const GAME = [['b-a', 0, 'A', 'Nehmen'], ['b-b', 1, 'B', 'Rolle'], ['b-x', 2, 'X', 'Nahkampf'], ['b-y', 3, 'Y', 'Waffe'], ['b-lt', 6, 'LT', 'Fähigkeit'],
  ['b-lb', 4, 'LB', 'Item'], ['b-next', 15, '▸', 'nächstes'], ['b-start', 9, 'II', ''], ['b-map', 8, 'Karte', '']];
const MENU = [['m-up', 12, '▲', ''], ['m-down', 13, '▼', ''], ['m-left', 14, '◀', ''], ['m-right', 15, '▶', ''], ['m-ok', 0, 'A', 'OK'], ['m-back', 1, 'B', 'Zurück']];

function button(parent, [cls, idx, big, small]) {
  const el = document.createElement('div');
  el.className = 'tb ' + cls;
  el.append(big);
  if (small) { const s = document.createElement('small'); s.textContent = small; el.append(s); }
  const set = (v) => (e) => {
    e.preventDefault();
    if (v) { try { el.setPointerCapture(e.pointerId); } catch { /* pointer already gone */ } }
    buttons[idx] = v; el.classList.toggle('down', !!v);
  };
  el.addEventListener('pointerdown', set(1));
  for (const n of ['pointerup', 'pointercancel', 'lostpointercapture']) el.addEventListener(n, set(0));
  parent.append(el);
}

// stick inside a zone; `floating`: its centre is where the thumb lands
function stick(parent, cls, ax, floating, onMove) {
  const zone = document.createElement('div'), ring = document.createElement('div'), knob = document.createElement('div');
  zone.className = 'zone ' + cls; ring.className = 'ring'; knob.className = 'knob';
  ring.append(knob); zone.append(ring); parent.append(zone);
  let id = null, cx = 0, cy = 0;
  const move = (e) => {
    if (e.pointerId !== id) return;
    e.preventDefault();
    const R = ring.offsetWidth / 2 * 0.8, dx = e.clientX - cx, dy = e.clientY - cy, l = Math.hypot(dx, dy), k = l > R ? R / l : 1;
    axes[ax] = dx * k / R; axes[ax + 1] = dy * k / R;
    knob.style.transform = `translate(${dx * k}px, ${dy * k}px)`;
    if (onMove) onMove(Math.min(1, l / R));
  };
  const end = (e) => {
    if (e.pointerId !== id) return;
    id = null; axes[ax] = axes[ax + 1] = 0; knob.style.transform = '';
    ring.style.left = ring.style.top = ''; zone.classList.remove('live');
    if (onMove) onMove(0);
  };
  zone.addEventListener('pointerdown', (e) => {
    if (id !== null) return;
    e.preventDefault(); id = e.pointerId;
    try { zone.setPointerCapture(id); } catch { /* pointer already gone */ }
    zone.classList.add('live');
    const z = zone.getBoundingClientRect();
    if (floating) {
      const h = ring.offsetWidth / 2;
      cx = Math.max(z.left + h, Math.min(z.right - h, e.clientX)); cy = Math.max(z.top + h, Math.min(z.bottom - h, e.clientY));
      ring.style.left = cx - z.left - h + 'px'; ring.style.top = cy - z.top - h + 'px';
    } else { const r = ring.getBoundingClientRect(); cx = r.left + r.width / 2; cy = r.top + r.height / 2; }
    move(e);
  });
  zone.addEventListener('pointermove', move);
  for (const n of ['pointerup', 'pointercancel', 'lostpointercapture']) zone.addEventListener(n, end);
}

const game = document.createElement('div'), menu = document.createElement('div');
game.className = 't-game'; menu.className = 't-menu';
stick(game, 'z-move', 0, true);
stick(game, 'z-aim', 2, false, (f) => { buttons[7] = f > 0.6 ? 1 : 0; });       // light push aims, full push fires
GAME.forEach((b) => button(game, b));
MENU.forEach((b) => button(menu, b));
root.append(game, menu);

touch.release = () => { axes.fill(0); buttons.fill(0); root.querySelectorAll('.down').forEach((e) => e.classList.remove('down')); };
touch.mode = (playing) => {
  if (root.classList.contains('playing') === playing) return;
  touch.release();
  root.classList.toggle('playing', playing);
};
touch.enable = (on, changed) => {
  if (touch.on === on) return;
  touch.on = on; touch.release();
  document.body.classList.toggle('touch', on);
  if (changed) changed();
};
touch.wanted = () => coarse.matches || new URLSearchParams(location.search).has('touch');
root.addEventListener('contextmenu', (e) => e.preventDefault());
