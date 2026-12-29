"""NEON FROST (web) - connects the unchanged game with the browser. Loaded by web/host.js before main_web.

Python draws into plain pygame surfaces as on the PC. This module replaces the platform parts of pygame that need a real
window (events, keyboard, mouse, gamepads, music, clock) and hands the finished surfaces to WebGL.
The shaders come from fx.py, so there is only one source for the look of the game."""
import json
import os
import sys
import time

os.environ['PYGAME_HIDE_SUPPORT_PROMPT'] = '1'

import numpy as np
import pygame
from js import NF

ROOT = os.path.dirname(os.path.abspath(__file__))
FONT_UI = os.path.join(ROOT, 'fonts', 'ui.ttf')
FONT_MONO = os.path.join(ROOT, 'fonts', 'mono.ttf')
PERSIST = tuple(n + suf for n in ('settings.json', 'profile.json', 'savegame.json', 'stadtgedaechtnis.json', 'direktor.json', os.path.join('.cache', 'save.json')) for suf in ('', '.bak', '.bad'))


# ================================================================ pygame platform parts
def _init():                                  # no display: the wasm build has no off-screen driver and surfaces do not need one
    pygame.font.init()
    return (2, 0)


pygame.init = _init
pygame.quit = lambda: None
pygame.mouse.set_visible = lambda v: True
pygame.event.set_grab = lambda v: None
pygame.key.get_focused = lambda: bool(NF.input.focused)

_MONO = ('consolas', 'lucidaconsole', 'couriernew', 'dejavusansmono')


def _match_font(name, bold=False, italic=False):
    return FONT_MONO if str(name).split(',')[0] in _MONO else FONT_UI


def _sys_font(name, size, bold=False, italic=False):
    f = pygame.font.Font(_match_font(name), int(size))
    if bold:
        f.set_bold(True)
    return f


pygame.font.match_font = _match_font
pygame.font.SysFont = _sys_font

# browser KeyboardEvent.code (physical key) is used for everything except letters, so WASD follows the printed letters
_CODES = {'Space': pygame.K_SPACE, 'Enter': pygame.K_RETURN, 'NumpadEnter': pygame.K_KP_ENTER, 'Escape': pygame.K_ESCAPE,
          'Backspace': pygame.K_BACKSPACE, 'Tab': pygame.K_TAB, 'ShiftLeft': pygame.K_LSHIFT, 'ShiftRight': pygame.K_RSHIFT,
          'ArrowUp': pygame.K_UP, 'ArrowDown': pygame.K_DOWN, 'ArrowLeft': pygame.K_LEFT, 'ArrowRight': pygame.K_RIGHT,
          'NumpadAdd': pygame.K_KP_PLUS, 'NumpadSubtract': pygame.K_KP_MINUS, 'PageUp': pygame.K_PAGEUP,
          'PageDown': pygame.K_PAGEDOWN, 'F3': pygame.K_F3, 'Delete': pygame.K_DELETE}


class _Keys:
    """like the result of pygame.key.get_pressed()"""

    def __init__(self):
        self.down = {}                        # code -> pygame key

    def __getitem__(self, k):
        return k in self.down.values()


_keys = _Keys()
_buttons = [False, False, False]
_mouse = (640.0, 360.0)


def _keycode(code, char):
    if code in _CODES:
        return _CODES[code]
    if len(char) == 1 and ord(char.lower()) < 256:
        return ord(char.lower())
    if code.startswith('Key'):
        return ord(code[3:].lower())
    return 0


def _event_get(*a, **k):
    """translate what host.js collected since the last frame"""
    global _mouse
    out = []
    raw = NF.input.drain()
    if raw:
        for kind, a, b in json.loads(raw):
            if kind == 'kd':
                key = _keycode(a, b)
                if a not in _keys.down:
                    _keys.down[a] = key
                    out.append(pygame.event.Event(pygame.KEYDOWN, key=key, unicode=b if len(b) == 1 else '', mod=0, scancode=0))
            elif kind == 'ku':
                key = _keys.down.pop(a, None)
                if key is not None:
                    out.append(pygame.event.Event(pygame.KEYUP, key=key, unicode='', mod=0, scancode=0))
            elif kind == 'mb':
                if 0 <= a <= 2:
                    _buttons[a] = bool(b)
            elif kind == 'wh':
                out.append(pygame.event.Event(pygame.MOUSEWHEEL, x=0, y=a, flipped=False, which=0))
            elif kind == 'blur':
                _keys.down.clear()
                _buttons[:] = [False, False, False]
            elif kind == 'pads':
                out.append(pygame.event.Event(pygame.JOYDEVICEADDED, device_index=0, guid=''))
    _mouse = (NF.input.x, NF.input.y)
    return out


pygame.event.get = _event_get
pygame.key.get_pressed = lambda: _keys
pygame.mouse.get_pressed = lambda n=3: tuple(_buttons)
pygame.mouse.get_pos = lambda: _mouse


# ---------------------------------------------------------------- gamepads (standard mapping of the Gamepad API)
_BTN = {pygame.CONTROLLER_BUTTON_A: 0, pygame.CONTROLLER_BUTTON_B: 1, pygame.CONTROLLER_BUTTON_X: 2, pygame.CONTROLLER_BUTTON_Y: 3,
        pygame.CONTROLLER_BUTTON_LEFTSHOULDER: 4, pygame.CONTROLLER_BUTTON_RIGHTSHOULDER: 5, pygame.CONTROLLER_BUTTON_BACK: 8,
        pygame.CONTROLLER_BUTTON_START: 9, pygame.CONTROLLER_BUTTON_LEFTSTICK: 10, pygame.CONTROLLER_BUTTON_RIGHTSTICK: 11,
        pygame.CONTROLLER_BUTTON_DPAD_UP: 12, pygame.CONTROLLER_BUTTON_DPAD_DOWN: 13, pygame.CONTROLLER_BUTTON_DPAD_LEFT: 14,
        pygame.CONTROLLER_BUTTON_DPAD_RIGHT: 15}
_AX = {pygame.CONTROLLER_AXIS_LEFTX: 0, pygame.CONTROLLER_AXIS_LEFTY: 1, pygame.CONTROLLER_AXIS_RIGHTX: 2, pygame.CONTROLLER_AXIS_RIGHTY: 3}
_pads = {}                # index -> (axes, button values), read once per frame


class _Pad:
    def __init__(self, idx):
        self.idx = idx

    def as_joystick(self):
        return self

    def get_instance_id(self):
        return self.idx

    def get_axis(self, a):
        axes, btn = _pads[self.idx]           # KeyError = unplugged, InputManager drops the pad then
        if a in _AX:
            return axes[_AX[a]] * 32767.0
        return btn[6 if a == pygame.CONTROLLER_AXIS_TRIGGERLEFT else 7] * 32767.0

    def get_button(self, b):
        return _pads[self.idx][1][_BTN[b]] > 0.5

    def rumble(self, low, high, ms):
        NF.input.rumble(self.idx, float(low), float(high), int(ms))


class _Controllers:
    """stands in for pygame._sdl2.controller inside inputs.py"""
    init = staticmethod(lambda: None)
    set_eventstate = staticmethod(lambda v: None)
    get_count = staticmethod(lambda: len(_pads))
    is_controller = staticmethod(lambda i: True)
    Controller = staticmethod(lambda i: _Pad(sorted(_pads)[i]))


def _read_pads():
    raw = NF.input.pads()
    if raw:
        _pads.clear()
        for idx, axes, btn in json.loads(raw):
            _pads[idx] = (axes, btn)
    elif _pads:
        _pads.clear()


# ---------------------------------------------------------------- music files (pygame.mixer.music)
class _Music:
    def load(self, path):
        NF.audio.trackLoad(os.path.basename(path))

    def play(self, loops=0, start=0.0, fade_ms=0):
        NF.audio.trackPlay(float(start), int(fade_ms))

    def set_volume(self, v):
        NF.audio.trackVolume(float(v))

    def stop(self):
        NF.audio.trackStop(0)

    def fadeout(self, ms):
        NF.audio.trackStop(int(ms))

    def get_pos(self):
        return NF.audio.trackPos()


class _Mixer:
    music = _Music()
    get_init = staticmethod(lambda: None)


pygame.mixer = _Mixer()
sys.modules.pop('pygame.mixer', None)


# ---------------------------------------------------------------- clock: the browser drives the frames (requestAnimationFrame)
class _NextFrame:
    def __await__(self):
        yield


class WebClock:
    def __init__(self):
        self.last = time.perf_counter()
        self.raw = 0
        self.avg = 1 / 60.0

    async def tick_async(self, fps=0):
        self.raw = (time.perf_counter() - self.last) * 1000.0
        await _NextFrame()
        now = time.perf_counter()
        d = now - self.last
        self.last = now
        self.avg += (d - self.avg) * 0.05
        _read_pads()
        _persist()
        return d * 1000.0

    def get_rawtime(self):
        return self.raw

    def get_fps(self):
        return 1.0 / max(1e-4, self.avg)


pygame.time.Clock = WebClock

# ---------------------------------------------------------------- settings, profile and savegame live in localStorage
_stamps = {}
_persist_n = 0


def _restore():
    os.makedirs(os.path.join(ROOT, '.cache'), exist_ok=True)
    for name in PERSIST:
        raw = NF.load(name.replace(os.sep, '/'))
        p = os.path.join(ROOT, name)
        if raw:
            try:
                mt, _, text = raw.partition('\n')
                with open(p, 'w', encoding='utf-8') as f:
                    f.write(text)
                os.utime(p, (float(mt), float(mt)))
            except Exception as e:
                print('restore', name, e)
        _stamps[name] = _stat(p)


def _stat(p):
    try:
        s = os.stat(p)
        return s.st_mtime_ns, s.st_size
    except OSError:
        return None


def _persist(force=False):
    global _persist_n
    _persist_n += 1
    if not force and _persist_n % 30:
        return
    for name in PERSIST:
        p = os.path.join(ROOT, name)
        st = _stat(p)
        if st == _stamps.get(name):
            continue
        _stamps[name] = st
        key = name.replace(os.sep, '/')
        try:
            if st is None:
                NF.erase(key)
            else:
                with open(p, encoding='utf-8') as f:
                    NF.save(key, '%r\n%s' % (os.path.getmtime(p), f.read()))
        except Exception as e:
            print('persist', name, e)


# ================================================================ drawing layers
_STD = (0xff0000, 0xff00, 0xff, 0xff000000)
_RECT = pygame.Rect
_native_blit = pygame.Surface.blit
_fast = None                 # web/blit/blit.wasm, set by host.js


class Layer(pygame.Surface):
    """The big picture layers of main.py. Larger blits with transparency go to web/blit (SIMD), the rest to pygame.
    Subsurfaces of a layer are layers too, so the split views profit as well."""

    def blit(self, source, dest=(0, 0), area=None, special_flags=0):
        w, h = source.get_size()
        fl = source.get_flags()
        if (_fast is None or w * h < 500 or special_flags not in (0, 1) or not fl & 0x10000 or fl & 0x4000
                or source.get_masks() != _STD):       # small, other modes, no per-pixel alpha, RLE or an unusual format
            return _native_blit(self, source, dest, area, special_flags)
        ga = 255
        if special_flags == 0:
            ga = source.get_alpha()
            if ga is None:
                ga = 255
        x, y = dest[0], dest[1]
        x, y = int(x), int(y)
        sx = sy = 0
        if area is not None:
            a = _RECT(area)
            if a.x < 0 or a.y < 0 or a.w < 0 or a.h < 0:
                return _native_blit(self, source, dest, area, special_flags)
            sx, sy = a.x, a.y
            w, h = min(a.w, w - sx), min(a.h, h - sy)
        cx, cy, cw, ch = self.get_clip()
        if x < cx:
            sx += cx - x
            w -= cx - x
            x = cx
        if y < cy:
            sy += cy - y
            h -= cy - y
            y = cy
        w, h = min(w, cx + cw - x), min(h, cy + ch - y)
        if w <= 0 or h <= 0 or ga <= 0:
            return _RECT(x, y, 0, 0)
        dp, sp = self.get_pitch(), source.get_pitch()
        _fast(self._pixels_address + y * dp + x * 4, dp, source._pixels_address + sy * sp + sx * 4, sp, w, h,
              2 if special_flags else (1 if self.get_flags() & 0x10000 else 0), ga)
        return _RECT(x, y, w, h)


# ================================================================ renderer
class WebRenderer:
    """same interface as fx.GLRenderer; the passes themselves run in host.js"""
    is_gl = True
    fullscreen = False
    # order of the scalar parameters in the shared buffer (host.js reads them by index)
    P = 45

    def __init__(self):
        import fx
        self.fx = fx
        n = fx.MAX_LIGHTS
        self.buf = np.zeros(self.P + n * 8, dtype='f4')
        self._lpos = self.buf[self.P:self.P + n * 4].reshape(n, 4)
        self._lcol = self.buf[self.P + n * 4:].reshape(n, 4)
        self._last_time = None
        self._ph = [0.0, 0.0, 0.0, 0.0]
        src = {'vs': fx._VS, 'light': fx._FS_LIGHT, 'bright': fx._FS_BRIGHT, 'down': fx._FS_DOWN, 'blur': fx._FS_BLUR,
               'comp': fx._FS_COMP, 'present': fx._FS_PRESENT}
        NF.gl.init(json.dumps(src), self.P, n)

    def to_internal(self, pos):
        return pos

    def handle_resize(self, event=None):
        pass

    def toggle_fullscreen(self):
        pass

    def screenshot(self, path):
        return False

    def render(self, frame, glow, ui, occ, lights, *, ambient=(0.3, 0.32, 0.46), split_x=None, time=0.0, shake=(0.0, 0.0),
               flash=0.0, flash_color=(1, 1, 1), hurt=0.0, snow=1.0, wind=0.3, aberration=1.0, desaturate=0.0, lighting=True,
               rain=0.0, storm=0.0, fog=0.0, clouds=0.0, sun=0.0, view=None, split_a=1.0, split_o=0.5, split_w=1.0, **kwargs):
        W, H = self.fx.W, self.fx.H
        lw, lh = (W, H) if not view else (max(64, min(W, int(view[0]))), max(36, min(H, int(view[1]))))
        c01 = lambda v: min(max(float(v), 0.0), 1.0)
        split = float(split_x) if split_x is not None else -1.0
        # weather phases: same integration as fx.GLRenderer.render
        dt = 0.0 if self._last_time is None else time - self._last_time
        if dt < 0.0 or dt > 0.25:
            dt = 1.0 / 60.0
        self._last_time = time
        storm = c01(storm)
        weff = float(wind) * (1.0 + 1.5 * storm)
        ph = self._ph
        ph[0] = (ph[0] + dt * (1.0 + 1.2 * storm)) % 1000.0
        ph[1] = (ph[1] + dt * weff * (1.0 + 1.2 * storm)) % 1000.0
        ph[2] = (ph[2] + dt * ((0.9 if wind >= 0 else -0.9) + 2.2 * weff)) % 1000.0
        ph[3] = (ph[3] + dt * (0.035 + 0.06 * weff)) % 1000.0
        slant = max(-1.3, min(1.3, weff * (0.30 + 0.5 * storm)))
        n = self.fx.GLRenderer._pack_lights(self, lights, lw, lh) if lighting else 0
        fc = flash_color
        if max(fc) > 1.0:
            fc = (fc[0] / 255.0, fc[1] / 255.0, fc[2] / 255.0)
        self.buf[:38] = (lw, lh, n, split, 1.0 if lighting else 0.0, ambient[0], ambient[1], ambient[2], float(time) % 3600.0,
                         shake[0], shake[1], flash, fc[0], fc[1], fc[2], hurt, c01(snow), aberration, desaturate,
                         split * W / lw if split >= 0.0 else -1.0, c01(split_a), c01(split_o), c01(split_w), c01(rain), storm,
                         c01(fog), c01(clouds), c01(sun), slant, ph[0], ph[1], ph[2], ph[3],
                         float(kwargs.get('shadow', 0.8) or 0.0), float(kwargs.get('depth', 0.8) or 0.0),
                         float(kwargs.get('prebaked', 0.85) or 0.0),
                         float(kwargs.get('post', 0.8) if kwargs.get('post') is not None else 0.8),
                         float(kwargs.get('neon', 1.0) or 0.0))
        _cam = kwargs.get('cam') or (0.0, 0.0, 0.0, 0.0)
        self.buf[38:43] = (float(_cam[0]), float(_cam[1]), float(_cam[2]), float(_cam[3]),
                           max(0.0, min(1.0, float(kwargs.get('tilt', 0.55) or 0.0))))
        NF.gl.render(self.buf.ctypes.data, frame._pixels_address, glow._pixels_address, ui._pixels_address, occ._pixels_address)


# ================================================================ start
_coro = None
_steps = 0


def prepare(argv):
    """everything that can be done before the player clicks 'start'"""
    global _coro, _fast
    _fast = NF.blit
    sys.path.insert(0, ROOT)
    os.chdir(ROOT)
    sys.argv = ['main.py'] + list(argv)
    _restore()
    if '--phone' in sys.argv and not os.path.exists(os.path.join(ROOT, 'settings.json')):
        import settings
        settings.set('zoom', settings.ZOOMS[-1])          # small display: start with the closest camera
    import fx
    fx.create = lambda fullscreen=True, vsync=True: WebRenderer()
    import inputs
    inputs._ctl = _Controllers
    for m in ('sprites_world', 'sprites_chars', 'ui', 'levelgen', 'game'):
        __import__(m)
    import main_web
    _coro = main_web.main()


def step():
    """one frame; False when the game has ended"""
    global _steps
    try:
        _coro.send(None)
        _steps += 1
        if _steps % 6 == 0:                                   # touch controls: game buttons or menu buttons
            v = _coro.cr_frame.f_locals
            NF.mode(v['state'] == 'play' and v['pause'] is None)
        return True
    except StopIteration:
        _persist(True)
        return False


def flush():
    _persist(True)
