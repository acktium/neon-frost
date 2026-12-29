"""NEON FROST - UI: title, intro, loadout select, campfire rest stop, pause, game over, victory, HUD.

Every screen: update(dt, mgr) -> result or None ; draw(frame, glow, ui, t).
frame = opaque background layer, glow = additive emissive layer, ui = crisp SRCALPHA layer.
Art (sprites_chars / sprites_world) and audio are imported lazily; placeholders are used until they exist.
"""
import os
import math
import time
import random
import datetime
import importlib

import pygame

from const import W, H, TOTAL_FLOORS
import persist
import data
from inputs import (CONTROLS_HELP, KEY_ACTIONS, bind_key, controls_help_kb,
                    key_label, keybind_reset_preview, keybinds, reset_keybinds)

ROOT = os.path.dirname(os.path.abspath(__file__))
SAVE_PATH = os.path.join(ROOT, '.cache', 'save.json')
SECRETS = {'santa': False}

CYAN = (80, 220, 255)
MAGENTA = (255, 70, 200)
AMBER = (255, 190, 90)
WHITE = (235, 240, 255)
DIM = (172, 182, 208)
RED = (255, 70, 80)
GREEN = (110, 255, 150)
PANEL = (10, 14, 28)
SRCA = pygame.SRCALPHA


# ================================================================ persistence
def load_secrets():
    d = persist.load_dict(SAVE_PATH)   # korrupt -> .bad + .bak statt vergessen
    if isinstance(d, dict) and isinstance(d.get('secrets'), dict):
        for k, v in d['secrets'].items():
            SECRETS[k] = bool(v)


def save_secrets():
    persist.write_dict(SAVE_PATH, {'secrets': SECRETS})


load_secrets()


# ================================================================ lazy modules / audio
_MODS = {}
_MOD_RETRY = {}


def _lazy(name):
    m = _MODS.get(name)
    if m is not None:
        return m
    now = time.time()
    if now < _MOD_RETRY.get(name, 0):
        return None
    try:
        m = importlib.import_module(name)
        _MODS[name] = m
        return m
    except Exception:
        _MOD_RETRY[name] = now + 1.5
        return None


def _sfx(name):
    try:
        a = _lazy('audio')
        if a is not None:
            a.play(name)
    except Exception:
        pass


# ================================================================ fonts / text / panels
_FONTS = {}
_FONT_PATH = {}
_TEXT = {}
_PANELS = {}
_WRAP = {}
_GLYPH_OK = {}
_GLYPH_FB = {'←': '<', '→': '->', '↑': '^', '↓': 'v', '∞': 'oo', '✓': 'ok', '–': '-', '…': '...', '▲': '^', '▼': 'v'}


def _font_path(mono):
    if mono not in _FONT_PATH:
        # Mitgelieferte OFL-Schriften zuerst: gleiches Schriftbild auf
        # Windows, Linux und Web statt Zufall durch Systemschriften.
        _name = 'mono.ttf' if mono else 'ui.ttf'
        p = next((q for q in (os.path.join(ROOT, 'fonts', _name),
                              os.path.join(ROOT, 'web', 'fonts', _name))
                  if os.path.isfile(q)), None)
        if p is None:
            names = ('consolas', 'lucidaconsole', 'couriernew') if mono else ('bahnschrift', 'segoeui', 'verdana', 'arial', 'consolas')
            for n in names:
                try:
                    p = pygame.font.match_font(n)
                except Exception:
                    p = None
                if p:
                    break
        _FONT_PATH[mono] = p
    return _FONT_PATH[mono]


def font(size, bold=False, mono=False):
    # Textgroesse wirkt hier zentral: _render, _wrap (Messung) und alle
    # direkten font()-Stellen sehen dieselbe echte Groesse, der Cache-
    # Schluessel enthaelt sie, ein Stufenwechsel wirkt sofort.
    try:
        import settings as _settings
        size = _settings.text_size(size)
    except Exception:
        pass
    key = (size, bold, mono)
    f = _FONTS.get(key)
    if f is None:
        if not pygame.font.get_init():
            pygame.font.init()
        try:
            f = pygame.font.Font(_font_path(mono), int(size))
        except Exception:
            f = pygame.font.Font(None, int(size))
        if bold:
            try:
                f.set_bold(True)
            except Exception:
                pass
        _FONTS[key] = f
    return f


def _sanitize(string, f, fkey):
    if string.isascii():
        return string
    for ch in set(string):
        if ord(ch) > 255:
            ok = _GLYPH_OK.get((fkey, ch))
            if ok is None:
                try:      # a missing glyph renders exactly like another missing glyph (the "tofu" box)
                    a, b = f.render(ch, True, (255, 255, 255)), f.render('\uffff', True, (255, 255, 255))
                    ok = a.get_size() != b.get_size() or pygame.image.tobytes(a, 'RGBA') != pygame.image.tobytes(b, 'RGBA')
                except Exception:
                    ok = False
                _GLYPH_OK[(fkey, ch)] = ok
            if not ok:
                string = string.replace(ch, _GLYPH_FB.get(ch, '?'))
    return string


def _render_raw(string, size, color, bold=False, shadow=True, mono=False):
    f = font(size, bold, mono)
    string = _sanitize(string, f, (bold, mono))
    base = f.render(string, True, color)
    if not shadow:
        return base
    sh = f.render(string, True, (0, 0, 0))
    out = pygame.Surface((base.get_width() + 2, base.get_height() + 2), SRCA)
    sh.set_alpha(190)
    out.blit(sh, (2, 2))
    out.blit(sh, (1, 1))
    out.blit(base, (0, 0))
    return out


def _render(string, size, color, bold=False, shadow=True, mono=False):
    try:
        import settings as _settings
        _eff = _settings.text_size(size)
    except Exception:
        _eff = size
    key = (string, _eff, color, bold, shadow, mono)
    s = _TEXT.get(key)
    if s is None:
        if len(_TEXT) > 3500:
            _TEXT.clear()
        s = _render_raw(string, size, color, bold, shadow, mono)
        _TEXT[key] = s
    return s


def _render_fit(string, maxw, size, color, bold=False, min_size=9):
    """Render at size, shrinking only until the whole truth fits maxw.

    Fixed HUD lines used to clip the reward at the panel edge instead of
    getting one step smaller; min_size keeps it readable and the text-size
    option still scales the result through font()."""
    while size > min_size and font(size, bold).size(string)[0] + 2 > maxw:
        size -= 1
    return _render(string, size, color, bold, True)


def text(surface, string, pos, size=18, color=(255, 255, 255), anchor='topleft', shadow=True, bold=False):
    """Cached text rendering. Returns the rect it was drawn to."""
    if type(string) is not str:
        string = str(string)
    if type(color) is not tuple:
        color = tuple(color)[:3]
    s = _render(string, size, color, bold, shadow)
    r = s.get_rect()
    setattr(r, anchor, (int(pos[0]), int(pos[1])))
    surface.blit(s, r)
    return r


def _glow_text(glow, string, center, size, color, k=0.45, bold=True):
    """Draws a dimmed copy of a text into the glow layer so it blooms."""
    s = _render(string, size, _mul(color, k), bold, False)
    glow.blit(s, s.get_rect(center=(int(center[0]), int(center[1]))))


def _blit_a(surface, s, pos, alpha):
    if alpha >= 255:
        surface.blit(s, pos)
    elif alpha > 0:
        s.set_alpha(alpha)
        surface.blit(s, pos)
        s.set_alpha(255)


def _panel_surf(w, h, color, alpha, border):
    key = (w, h, color, alpha, border)
    s = _PANELS.get(key)
    if s is None:
        if len(_PANELS) > 400:
            _PANELS.clear()
        s = pygame.Surface((max(1, w), max(1, h)), SRCA)
        # Premium glass: vertical falloff + top light, never a flat debug box.
        for yy in range(max(1,h)):
            k=yy/max(1,h-1); f=1.18-0.42*k
            s.fill((min(255,int(color[0]*f)),min(255,int(color[1]*f)),min(255,int(color[2]*f)),alpha),(0,yy,w,1))
        s.fill((255,255,255,34),(1,1,max(0,w-2),1))
        s.fill((0,0,0,72),(1,max(0,h-2),max(0,w-2),1))
        if border:
            b = (border[0], border[1], border[2])
            pygame.draw.rect(s, b + (82,), (0, 0, w, h), 1)
            L = max(3, min(12, w // 3, h // 3))
            for (cx, cy, dx, dy) in ((0, 0, 1, 1), (w - 1, 0, -1, 1), (0, h - 1, 1, -1), (w - 1, h - 1, -1, -1)):
                pygame.draw.line(s, b + (255,), (cx, cy), (cx + dx * L, cy), 2)
                pygame.draw.line(s, b + (255,), (cx, cy), (cx, cy + dy * L), 2)
        _PANELS[key] = s
    return s


def panel(surface, rect, color=(10, 14, 28), alpha=190, border=(80, 220, 255)):
    r = pygame.Rect(rect)
    surface.blit(_panel_surf(r.w, r.h, tuple(color)[:3], int(alpha), tuple(border)[:3] if border else None), r.topleft)
    return r


def _backdrop(frame, glow, rect, color=(6, 8, 18), alpha=170, border=None):
    """Cheap text backdrop: darkens the background layers instead of blending a big panel into the ui layer."""
    r = pygame.Rect(rect)
    frame.blit(_panel_surf(r.w, r.h, color, alpha, border), r.topleft)
    k = 255 - alpha
    glow.fill((k, k, k), r, special_flags=pygame.BLEND_RGB_MULT)
    return r


def _wrap(string, size, maxw, bold=False):
    try:
        import settings as _settings
        _eff = _settings.text_size(size)
    except Exception:
        _eff = size
    key = (string, _eff, maxw, bold)
    out = _WRAP.get(key)
    if out is None:
        if len(_WRAP) > 800:
            _WRAP.clear()
        f = font(size, bold)
        out, cur = [], ''
        for word in string.split(' '):
            while f.size(word)[0] > maxw and len(word) > 4:
                cut = max(3, len(word) * maxw // max(1, f.size(word)[0]))
                while cut > 3 and f.size(word[:cut] + '-') [0] > maxw: cut -= 1
                if cur: out.append(cur); cur = ''
                out.append(word[:cut] + '-'); word = word[cut:]
            test = word if not cur else cur + ' ' + word
            if not cur or f.size(test)[0] <= maxw:
                cur = test
            else:
                out.append(cur)
                cur = word
        if cur:
            out.append(cur)
        _WRAP[key] = out
    return out


def _draw_typed(ui, lines, chars, x, y, size, color, line_h, bold=False):
    left = int(chars)
    for s in lines:
        if left <= 0:
            break
        if left >= len(s):
            ui.blit(_render(s, size, color, bold), (x, y))
        else:
            surf = _render_raw(s[:left], size, color, bold, True)
            ui.blit(surf, (x, y))
            ui.fill(color, (x + surf.get_width() + 2, y + size // 4, max(3, size // 3), size - size // 3))
        left -= len(s)
        y += line_h
    return y


def _lerp(a, b, k):
    return (int(a[0] + (b[0] - a[0]) * k), int(a[1] + (b[1] - a[1]) * k), int(a[2] + (b[2] - a[2]) * k))


def _mul(c, k):
    return (min(255, int(c[0] * k)), min(255, int(c[1] * k)), min(255, int(c[2] * k)))


def _vgrad(w, h, stops):
    col = pygame.Surface((1, h), 0, 32)
    for y in range(h):
        k = y / max(1, h - 1)
        for i in range(len(stops) - 1):
            if stops[i][0] <= k <= stops[i + 1][0]:
                a, b = stops[i], stops[i + 1]
                col.set_at((0, y), _lerp(a[1], b[1], (k - a[0]) / max(1e-6, b[0] - a[0])))
                break
    return pygame.transform.scale(col, (w, h))


def _ease_out(x):
    x=max(0.0,min(1.0,x)); return 1.0-(1.0-x)**3

def _reveal(age, delay=0.0, dur=0.7):
    return _ease_out((age-delay)/max(0.01,dur))

def _letterbox(ui, amount):
    h=int(54*max(0.0,min(1.0,amount)))
    if h>0:
        ui.fill((2,3,8,235),(0,0,W,h)); ui.fill((2,3,8,235),(0,H-h,W,h))
        ui.fill((80,220,255,90),(0,h,W,1)); ui.fill((255,70,200,70),(0,H-h-1,W,1))

_BANDS={}
def _cinematic_band(w,h,alpha=205):
    key=(w,h,alpha); s=_BANDS.get(key)
    if s is None:
        s=pygame.Surface((w,h),SRCA)
        for x in range(w):
            edge=min(1.0,min(x,w-1-x)/max(1,w*0.22)); edge=edge*edge*(3-2*edge)
            for y in range(h):
                v=1.0-abs(y/(max(1,h-1))-0.5)*1.15
                s.set_at((x,y),(4,7,17,int(alpha*edge*max(0.18,v))))
        _BANDS[key]=s
    return s

def _tracked(ui,string,center,size,color,spacing=4,bold=True):
    parts=[_render(ch,size,color,bold) for ch in string]
    total=sum(x.get_width() for x in parts)+spacing*max(0,len(parts)-1)
    x=center[0]-total//2
    for part in parts:
        ui.blit(part,(x,center[1]-part.get_height()//2)); x+=part.get_width()+spacing
    return total

def _radial(size, color, power=2.0):
    n = 48
    s = pygame.Surface((n, n), 0, 32)
    for y in range(n):
        for x in range(n):
            d = math.hypot((x - (n - 1) / 2) / (n / 2), (y - (n - 1) / 2) / (n / 2))
            k = max(0.0, 1.0 - d) ** power
            s.set_at((x, y), (int(color[0] * k), int(color[1] * k), int(color[2] * k)))
    return pygame.transform.smoothscale(s, size)


# ================================================================ art access with placeholders
_ART = {}
_DERIVED = {}
_FB_CLASS_COLOR = {'runner': (80, 220, 255), 'hacker': (120, 255, 140), 'tank': (255, 160, 70), 'medic': (255, 120, 150),
                   'ghost': (180, 140, 255), 'pyro': (255, 110, 60), 'santa': (255, 70, 70)}
_SKIN = {'big': (178, 124, 86), 'small': (240, 202, 172)}
_HAIR = {'big': (44, 28, 20), 'small': (26, 22, 30)}


def _class_color(cls):
    m = _lazy('sprites_chars')
    if m is not None:
        try:
            c = m.CLASS_COLOR[cls]
            return (int(c[0]), int(c[1]), int(c[2]))
        except Exception:
            pass
    return _FB_CLASS_COLOR.get(cls, CYAN)


def _art(key, modname, getter, fallback):
    ent = _ART.get(key)
    if ent is not None and ent[1]:
        return ent[0]
    now = time.time()
    if ent is not None and now < ent[2]:
        return ent[0]
    surf = None
    m = _lazy(modname)
    if m is not None:
        try:
            surf = getter(m)
            if not isinstance(surf, pygame.Surface):
                surf = None
        except Exception:
            surf = None
    if surf is not None:
        _ART[key] = (surf, True, 0)
    else:
        _ART[key] = (ent[0] if ent is not None else fallback(), False, now + 1.5)
    return _ART[key][0]


def _derived(src, kind, param, make):
    key = (id(src), kind, param)
    ent = _DERIVED.get(key)
    if ent is not None and ent[0] is src:
        return ent[1]
    if len(_DERIVED) > 600:
        _DERIVED.clear()
    out = make(src)
    _DERIVED[key] = (src, out)
    return out


def _fb_portrait(brother, cls):
    s = pygame.Surface((128, 128), SRCA)
    col = _FB_CLASS_COLOR.get(cls, CYAN)
    s.blit(_vgrad(128, 128, [(0, (14, 18, 40)), (1, _mul(col, 0.28))]), (0, 0))
    skin, hair = _SKIN.get(brother, _SKIN['big']), _HAIR.get(brother, _HAIR['big'])
    big = brother == 'big'
    pygame.draw.ellipse(s, _mul(col, 0.45), (8 if big else 16, 94, 112 if big else 96, 80))
    pygame.draw.ellipse(s, col, (8 if big else 16, 94, 112 if big else 96, 80), 3)
    pygame.draw.rect(s, _mul(skin, 0.8), (54, 80, 20, 22))
    pygame.draw.ellipse(s, skin, (38, 30, 52, 64))
    if big:
        rr = random.Random(4)
        for _ in range(26):
            a = rr.uniform(math.pi, 2 * math.pi)
            r = rr.uniform(18, 30)
            pygame.draw.circle(s, _mul(hair, rr.uniform(0.8, 1.5)), (int(64 + math.cos(a) * r), int(52 + math.sin(a) * r * 0.9)), 7)
        pygame.draw.arc(s, _mul(hair, 0.9), (46, 70, 36, 26), math.pi * 1.1, math.pi * 1.9, 4)   # beard
    else:
        pygame.draw.ellipse(s, hair, (36, 24, 56, 34))
        pygame.draw.rect(s, skin, (42, 46, 44, 16))
    for ex in (52, 76):
        pygame.draw.circle(s, (20, 20, 30), (ex, 60), 3)
    pygame.draw.line(s, _mul(skin, 0.6), (56, 78), (72, 78), 2)
    pygame.draw.rect(s, col, (0, 0, 128, 128), 2)
    return s


def _fb_hero(brother, cls, facing):
    s = pygame.Surface((56, 64), SRCA)
    col = _FB_CLASS_COLOR.get(cls, CYAN)
    skin, hair = _SKIN.get(brother, _SKIN['big']), _HAIR.get(brother, _HAIR['big'])
    big = brother == 'big'
    top = 8 if big else 14
    pygame.draw.ellipse(s, (0, 0, 0, 90), (12, 54, 32, 9))
    pygame.draw.rect(s, (30, 32, 48), (20, 44, 7, 16))
    pygame.draw.rect(s, (30, 32, 48), (29, 44, 7, 16))
    pygame.draw.rect(s, _mul(col, 0.6), (16, top + 16, 24, 62 - top - 32), 0, 5)
    pygame.draw.rect(s, col, (16, top + 16, 24, 62 - top - 32), 2, 5)
    pygame.draw.circle(s, skin, (28, top + 9), 9)
    if big:
        for dx in (-7, -3, 2, 6):
            pygame.draw.circle(s, hair, (28 + dx, top + 3), 5)
    else:
        pygame.draw.ellipse(s, hair, (19, top - 1, 18, 9))
    ex = 3 if facing == 'right' else -3 if facing == 'left' else 0
    if facing != 'up':
        pygame.draw.rect(s, (20, 20, 30), (25 + ex, top + 8, 2, 2))
        pygame.draw.rect(s, (20, 20, 30), (30 + ex, top + 8, 2, 2))
    return s


def _fb_icon(name):
    s = pygame.Surface((28, 28), SRCA)
    rr = random.Random(str(name))
    col = (rr.randint(110, 255), rr.randint(110, 255), rr.randint(110, 255))
    if name == 'credits':
        pygame.draw.circle(s, (255, 205, 80), (14, 14), 10)
        pygame.draw.circle(s, (160, 110, 30), (14, 14), 10, 2)
        pygame.draw.rect(s, (160, 110, 30), (13, 8, 2, 12))
        return s
    if name == 'mod':
        pygame.draw.polygon(s, (230, 230, 230), [(14, 2), (25, 8), (25, 20), (14, 26), (3, 20), (3, 8)])
        pygame.draw.polygon(s, (90, 90, 90), [(14, 2), (25, 8), (25, 20), (14, 26), (3, 20), (3, 8)], 2)
        pygame.draw.circle(s, (120, 120, 120), (14, 14), 5)
        return s
    pygame.draw.rect(s, (18, 22, 40), (1, 1, 26, 26), 0, 5)
    pygame.draw.rect(s, col, (1, 1, 26, 26), 2, 5)
    t = font(13, True).render(str(name)[:2].upper(), True, col)
    s.blit(t, t.get_rect(center=(14, 14)))
    return s


def _fb_prop(name):
    if name == 'xmas_tree':
        s = pygame.Surface((64, 96), SRCA)
        pygame.draw.rect(s, (70, 44, 26), (28, 82, 8, 12))
        for i, (y, hw) in enumerate(((14, 14), (34, 20), (56, 27))):
            pygame.draw.polygon(s, (16 + i * 4, 92 - i * 10, 52), [(32, y - 10), (32 - hw, y + 28), (32 + hw, y + 28)])
            pygame.draw.line(s, (220, 232, 250), (32 - hw + 4, y + 26), (32 - 4, y + 4), 2)
        rr = random.Random(2)
        for _ in range(14):
            y = rr.randint(16, 80)
            hw = int((y - 4) * 0.32)
            pygame.draw.circle(s, rr.choice(((255, 80, 80), (255, 210, 90), (90, 200, 255), (255, 120, 220))), (32 + rr.randint(-hw, hw), y), 2)
        pygame.draw.polygon(s, (255, 225, 110), [(32, 0), (35, 7), (42, 8), (36, 12), (38, 19), (32, 15), (26, 19), (28, 12), (22, 8), (29, 7)])
        return s
    s = pygame.Surface((40, 56), SRCA)
    pygame.draw.rect(s, (52, 44, 44), (6, 16, 28, 38), 0, 3)
    for y in (22, 36, 48):
        pygame.draw.line(s, (86, 70, 62), (6, y), (33, y), 2)
    pygame.draw.ellipse(s, (255, 140, 40), (7, 11, 26, 11))
    pygame.draw.ellipse(s, (255, 220, 120), (12, 13, 16, 6))
    pygame.draw.rect(s, (30, 26, 28), (6, 16, 28, 38), 2, 3)
    return s


def _portrait(brother, cls):
    return _art(('portrait', brother, cls), 'sprites_chars', lambda m: m.hero_portrait(brother, cls), lambda: _fb_portrait(brother, cls))


def _hero(brother, cls, facing='down', frame=0):
    return _art(('hero', brother, cls, facing, frame), 'sprites_chars', lambda m: m.hero(brother, cls, facing, frame),
                lambda: _fb_hero(brother, cls, facing))


def _icon(name):
    return _art(('icon', name), 'sprites_chars', lambda m: m.icon(name), lambda: _fb_icon(name))


def _prop(name):
    return _art(('prop', name), 'sprites_world', lambda m: m.prop(name), lambda: _fb_prop(name))


def _scaled(src, size, smooth=False):
    size = (int(size[0]), int(size[1]))
    return _derived(src, 'scale', (size, smooth),
                    lambda s: (pygame.transform.smoothscale if smooth else pygame.transform.scale)(s, size))


def _tinted(src, color, scale=1):
    def make(s):
        o = s.copy()
        o.fill((color[0], color[1], color[2], 255), special_flags=pygame.BLEND_RGBA_MULT)
        if scale != 1:
            o = pygame.transform.scale(o, (int(o.get_width() * scale), int(o.get_height() * scale)))
        return o
    return _derived(src, 'tint', (color, scale), make)


def _dimmed(src, alpha):
    def make(s):
        o = s.copy()
        o.fill((255, 255, 255, alpha), special_flags=pygame.BLEND_RGBA_MULT)
        return o
    return _derived(src, 'dim', alpha, make)


def _fb_logo(glow=False):
    f = font(118, True)
    k = 0.55 if glow else 1.0
    a = f.render('NEON', True, _mul((90, 230, 255), k))
    b = f.render('FROST', True, _mul((235, 245, 255), k))
    w, h = a.get_width() + 30 + b.get_width(), a.get_height()
    s = pygame.Surface((w + 12, h + 16), SRCA)
    if not glow:
        for off, c in (((0, 4), (255, 60, 200)), ((9, 1), (60, 120, 255))):
            g1 = f.render('NEON', True, c)
            g2 = f.render('FROST', True, c)
            g1.set_alpha(120)
            g2.set_alpha(120)
            s.blit(g1, off)
            s.blit(g2, (off[0] + a.get_width() + 30, off[1]))
    s.blit(a, (5, 2))
    s.blit(b, (5 + a.get_width() + 30, 2))
    s.fill(_mul((255, 70, 200), k), (5, h + 4, w, 3))
    return s


def _logo():
    return _art(('logo',), 'sprites_chars', lambda m: m.logo(), lambda: _fb_logo(False))


def _logo_glow():
    return _art(('logo_glow',), 'sprites_chars', lambda m: m.logo_glow(), lambda: _fb_logo(True))


def preload():
    """Optional: warm the art caches (logo, portraits, icons) during a loading screen. Never raises."""
    try:
        _logo()
        _logo_glow()
        for b in data.BROTHERS:
            for c in data.CLASSES:
                _portrait(b, c)
        for k in list(data.WEAPONS) + list(data.ITEMS) + ['credits', 'mod']:
            _icon(k)
        for n in ('fire_barrel', 'xmas_tree'):
            _prop(n)
    except Exception:
        pass


# ================================================================ skyline
class _Layer:
    __slots__ = ('fs', 'gs', 'y0', 'margin', 'wins', 'idx')


_COOL = ((110, 190, 255), (150, 220, 255), (90, 240, 220), (190, 165, 255), (170, 200, 240))
_WARM = (255, 205, 120)
_NEONS = ((255, 70, 200), (80, 230, 255), (255, 200, 80), (120, 255, 160), (255, 90, 90))
_SIGNS = ('BAR', 'HOTEL', 'NUDELN', '24H', 'KLINIK', 'PFAND', 'RAMEN', 'CYBER', 'KINO', 'NEON', 'OPEN', 'TAXI')


class Skyline:
    """Procedural parallax megacity at night. set_lit(0..1) switches more windows on (never off)."""
    #         y0   y1   tmin tmax margin body          haze  bw-range  cell
    SPECS = ((270, 525, 285, 420, 14, (17, 19, 40), 0.45, 34, 80, 6, 8),
             (370, 615, 385, 520, 30, (12, 14, 30), 0.75, 50, 120, 9, 12),
             (490, 720, 505, 610, 54, (8, 9, 21), 1.0, 80, 170, 13, 18))

    def __init__(self, seed=7, lit=0.32, warm=0.16):
        rng = random.Random(seed)
        self.lit = -1.0
        self.sky = _vgrad(W, H, [(0, (3, 4, 12)), (0.45, (9, 10, 30)), (0.75, (30, 20, 58)), (1, (54, 30, 72))])
        for _ in range(150):
            c = rng.randint(60, 170)
            self.sky.set_at((rng.randint(0, W - 1), rng.randint(0, 330)), (c, c, min(255, c + 30)))
        moon = _radial((260, 260), (70, 78, 110), 2.5)
        self.sky.blit(moon, (-18, -14), special_flags=pygame.BLEND_RGB_ADD)
        pygame.draw.circle(self.sky, (196, 206, 232), (112, 116), 30)
        pygame.draw.circle(self.sky, (170, 180, 212), (102, 108), 7)
        pygame.draw.circle(self.sky, (176, 186, 216), (124, 126), 5)
        self.dawn = _vgrad(W, H, [(0, (26, 36, 88)), (0.3, (96, 74, 140)), (0.52, (236, 120, 120)), (0.68, (255, 176, 100)), (1, (255, 214, 150))])
        self.dawn_glow = _vgrad(W, 330, [(0, (0, 0, 0)), (0.6, (90, 40, 16)), (1, (150, 84, 30))])
        self.sky_cur = self.sky.copy()
        self.glow_cur = pygame.Surface((W, 330), 0, 32)
        self._sun = 0.0
        self.layers = []
        for (y0, y1, tmin, tmax, margin, body, haze, bwa, bwb, cw, ch) in self.SPECS:
            self.layers.append(self._build(rng, y0, y1, tmin, tmax, margin, body, haze, bwa, bwb, cw, ch, warm))
        self.fg = self._build_fg(rng)
        self._build_tower()
        self.set_lit(lit)

    def _build(self, rng, y0, y1, tmin, tmax, margin, body, haze, bwa, bwb, cw, ch, warm):
        w, h = W + 2 * margin, y1 - y0
        fs = pygame.Surface((w, h), SRCA)
        gs = pygame.Surface((w, h), SRCA)
        wins = []
        unlit = (body[0] + 8, body[1] + 9, body[2] + 15)
        edge = (body[0] + 7, body[1] + 8, body[2] + 14)
        snowc = _lerp(body, (214, 226, 248), haze * 0.75)
        ww, wh = cw - 3, ch - 4
        x = -rng.randint(0, 20)
        while x < w:
            bw = rng.randint(bwa, bwb)
            top = rng.randint(tmin, tmax) - y0
            fs.fill(body, (x, top, bw, h - top))
            gs.fill((0, 0, 0), (x, top, bw, h - top))
            fs.fill(edge, (x, top, 2, h - top))
            fs.fill(snowc, (x, top, bw, max(1, int(3 * haze))))
            if rng.random() < 0.35 and bw > 40:
                ins, bh = bw // 5, rng.randint(6, 14)
                if top - bh > 0:
                    fs.fill(body, (x + ins, top - bh, bw - 2 * ins, bh))
                    gs.fill((0, 0, 0), (x + ins, top - bh, bw - 2 * ins, bh))
                    fs.fill(snowc, (x + ins, top - bh, bw - 2 * ins, max(1, int(2 * haze))))
            if rng.random() < 0.45:
                ax, ah = x + rng.randint(4, max(5, bw - 6)), rng.randint(8, 14)
                if top - ah > 2:
                    fs.fill(body, (ax, top - ah, 2, ah))
                    gs.fill((0, 0, 0), (ax, top - ah, 2, ah))
                    fs.fill((255, 60, 60), (ax - 1, top - ah - 2, 4, 3))
                    gs.fill((190, 40, 40), (ax - 1, top - ah - 2, 4, 3))
            sign = None
            if haze > 0.6 and rng.random() < 0.45 and bw > 50:
                word, ncol = rng.choice(_SIGNS), rng.choice(_NEONS)
                f = font(11 if haze < 1 else 15, True)
                ts = f.render(word, True, ncol)
                if ts.get_width() + 10 < bw:
                    sx, sy = x + (bw - ts.get_width()) // 2, top + rng.randint(8, 36)
                    sign = pygame.Rect(sx - 4, sy - 2, ts.get_width() + 8, ts.get_height() + 4)
                    fs.fill((6, 6, 14), sign)
                    gs.fill((0, 0, 0), sign)
                    pygame.draw.rect(fs, ncol, sign, 1)
                    pygame.draw.rect(gs, _mul(ncol, 0.7), sign, 1)
                    fs.blit(ts, (sx, sy))
                    gs.blit(f.render(word, True, _mul(ncol, 0.75)), (sx, sy))
                    sign = sign.inflate(4, 4)
            main = rng.choice(_COOL)
            dens = rng.choice((0.3, 0.5, 0.7, 0.9))
            for wy in range(top + 6, h - 2, ch):
                for wx in range(x + 5, x + bw - ww - 3, cw):
                    if rng.random() > dens or (sign is not None and sign.colliderect((wx, wy, ww, wh))):
                        continue
                    r = rng.random()
                    is_warm = r < warm
                    c = _WARM if is_warm else (255, 90, 200) if r < warm + 0.04 else main
                    c = _mul(c, haze * rng.uniform(0.55, 1.0))
                    thr = rng.random() * (0.55 if is_warm else 1.0)
                    wins.append((thr, wx, wy, ww, wh, c, _mul(c, 0.6)))
                    fs.fill(unlit, (wx, wy, ww, wh))
            x += bw
        wins.sort(key=lambda a: a[0])
        L = _Layer()
        L.fs, L.gs, L.y0, L.margin, L.wins, L.idx = fs, gs, y0, margin, wins, 0
        return L

    def _build_fg(self, rng):
        margin, y0 = 90, 622
        w, h = W + 2 * margin, H - y0
        fs = pygame.Surface((w, h), SRCA)
        gs = pygame.Surface((w, h), SRCA)
        body = (4, 5, 11)
        x = -rng.randint(0, 40)
        while x < w:
            bw, top = rng.randint(130, 320), rng.randint(26, 74)
            for s, c in ((fs, body), (gs, (0, 0, 0))):
                s.fill(c, (x, top, bw, h - top))
            fs.fill((176, 192, 222), (x - 3, top - 5, bw + 6, 6))
            fs.fill((232, 240, 255), (x - 3, top - 5, bw + 6, 2))
            gs.fill((0, 0, 0), (x - 3, top - 5, bw + 6, 6))
            if rng.random() < 0.7:
                cx = x + rng.randint(10, bw - 30)
                for s, c in ((fs, body), (gs, (0, 0, 0))):
                    s.fill(c, (cx, top - 24, 16, 24))
                fs.fill((220, 230, 250), (cx - 2, top - 27, 20, 4))
            if rng.random() < 0.6:
                ax = x + rng.randint(10, bw - 10)
                for s, c in ((fs, body), (gs, (0, 0, 0))):
                    s.fill(c, (ax, max(0, top - 44), 2, 44))
                    s.fill(c, (ax - 7, max(0, top - 36), 16, 2))
            x += bw + rng.randint(0, 50)
        L = _Layer()
        L.fs, L.gs, L.y0, L.margin, L.wins, L.idx = fs, gs, y0, margin, [], 0
        return L

    def _build_tower(self):
        w, h = 180, 440
        fs = pygame.Surface((w, h), SRCA)
        gs = pygame.Surface((w, h), SRCA)
        body = (24, 26, 54)
        poly = [(58, h), (72, 46), (108, 46), (122, h)]
        pygame.draw.polygon(fs, body, poly)
        pygame.draw.polygon(gs, (0, 0, 0), poly)
        for s, c in ((fs, body), (gs, (0, 0, 0))):
            s.fill(c, (84, 22, 12, 26))
            s.fill(c, (89, 4, 2, 20))
        pygame.draw.line(fs, (40, 44, 84), (72, 46), (58, h), 2)
        for y in range(60, h, 9):
            k = (y - 46) / (h - 46)
            x0 = int(72 - 14 * k) + 5
            x1 = int(108 + 14 * k) - 5
            for xx in (x0 + 4, (x0 + x1) // 2, x1 - 6):
                c = (60, 130, 170) if (y // 9 + xx) % 3 else (26, 40, 70)
                fs.fill(c, (xx, y, 3, 5))
                if c[0] > 40:
                    gs.fill(_mul(c, 0.5), (xx, y, 3, 5))
        for y in (150, 250, 350):
            fs.fill((34, 38, 74), (52, y, 76, 4))
        sign = pygame.Rect(18, 84, 144, 34)
        fs.fill((10, 8, 18), sign)
        gs.fill((0, 0, 0), sign)
        pygame.draw.rect(fs, (255, 70, 80), sign, 2)
        pygame.draw.rect(gs, (170, 40, 50), sign, 2)
        f = font(24, True)
        ts = f.render('POLARIS', True, (255, 230, 230))
        fs.blit(ts, ts.get_rect(center=sign.center))
        tg = f.render('POLARIS', True, (190, 70, 80))
        gs.blit(tg, tg.get_rect(center=sign.center))
        self.tower, self.tower_g = fs, gs

    def set_lit(self, level):
        if level <= self.lit:
            return
        for L in self.layers:
            wins, i, n = L.wins, L.idx, len(L.wins)
            while i < n and wins[i][0] < level:
                wn = wins[i]
                r = (wn[1], wn[2], wn[3], wn[4])
                L.fs.fill(wn[5], r)
                L.gs.fill(wn[6], r)
                i += 1
            L.idx = i
        self.lit = level

    def draw(self, frame, glow, t, yoff=0, sunrise=0.0, fg=True):
        # Statisches Komposit cachen: Parallax bewegt sich nur um wenige px,
        # gecachtes Komposit statt vieler grosser Alpha-Blits pro Frame.
        s = math.sin(t * 0.07)
        tx, ty = 1046 + int(s * 7), 96 + yoff
        key = (tx, yoff, fg, int(min(1.0, max(0.0, sunrise)) * 24),
               tuple(int(-L.margin + s * L.margin * 0.9) for L in self.layers),
               int(-self.fg.margin + s * self.fg.margin * 0.9) if fg else 0, self.lit)
        cache = getattr(self, '_comp', None)
        if cache is None:
            cache = self._comp = [None, pygame.Surface((W, H)), pygame.Surface((W, H))]
        if cache[0] != key:
            cache[0] = key
            cf, cg = cache[1], cache[2]
            cg.fill((0, 0, 0))
            if sunrise > 0.004:
                if abs(sunrise - self._sun) > 0.008:
                    self._sun = sunrise
                    self.sky_cur.blit(self.sky, (0, 0))
                    self.dawn.set_alpha(int(255 * min(1.0, sunrise)))
                    self.sky_cur.blit(self.dawn, (0, 0))
                    self.glow_cur.fill((0, 0, 0))
                    self.dawn_glow.set_alpha(int(210 * min(1.0, sunrise)))
                    self.glow_cur.blit(self.dawn_glow, (0, 0))
                cf.blit(self.sky_cur, (0, 0))
                cg.blit(self.glow_cur, (0, 290 + yoff))
            else:
                cf.blit(self.sky, (0, 0))
            cf.blit(self.tower, (tx, ty))
            cg.blit(self.tower_g, (tx, ty))
            for L, ox in zip(self.layers, key[4]):
                cf.blit(L.fs, (ox, L.y0 + yoff))
                cg.blit(L.gs, (ox, L.y0 + yoff))
            if fg:
                cf.blit(self.fg.fs, (key[5], self.fg.y0 + yoff))
                cg.blit(self.fg.gs, (key[5], self.fg.y0 + yoff))
        frame.blit(cache[1], (0, 0))
        glow.blit(cache[2], (0, 0), special_flags=pygame.BLEND_RGB_MAX)
        b = 0.5 + 0.5 * math.sin(t * 2.6)
        pygame.draw.circle(frame, (int(120 + 135 * b), 40, 40), (tx + 90, ty + 4), 4)
        pygame.draw.circle(glow, (int(60 + 195 * b), int(30 * b), int(30 * b)), (tx + 90, ty + 4), 8)


_SHARED = {}


def _shared_sky(key='title', seed=7, lit=0.32):
    s = _SHARED.get(key)
    if s is None:
        s = _SHARED[key] = Skyline(seed, lit)
    return s


class _Snow:
    def __init__(self, n=80, seed=3):
        r = random.Random(seed)
        self.f = [(r.uniform(0, W), r.uniform(0, H), r.uniform(26, 80), r.uniform(0, 6.28), r.choice((1, 2, 2, 3))) for _ in range(n)]

    def draw(self, surf, t, wind=-10.0):
        sin = math.sin
        for x0, y0, sp, ph, sz in self.f:
            c = 140 + sz * 34
            surf.fill((c, c, min(255, c + 14)), (int((x0 + wind * t * sp * 0.02 + sin(t * 0.8 + ph) * 14) % W), int((y0 + sp * t) % H), sz, sz))


# ================================================================ menu helpers
class _Menu:
    def __init__(self, entries):
        self.entries = list(entries)
        self.sel = 0
        self.rects = []

    def update(self, m):
        n = len(self.entries)
        mouse = getattr(m, 'mouse', None)
        if mouse and self.rects:
            for i, r in enumerate(self.rects):
                if r.collidepoint(mouse):
                    if self.sel != i:
                        self.sel = i; _sfx('ui_move')
                    if getattr(m, 'fire_p', False):
                        _sfx('ui_select'); return i
                    break
        if m.up_p:
            self.sel = (self.sel - 1) % n
            _sfx('ui_move')
        if m.down_p:
            self.sel = (self.sel + 1) % n
            _sfx('ui_move')
        if m.confirm_p:
            _sfx('ui_select')
            return self.sel
        return None

    def draw(self, ui, glow, cx, y, t, size=30, step=52, color=CYAN, width=340):
        self.rects = [pygame.Rect(cx - width // 2, y + i * step - step // 2 + 4, width, step - 8) for i in range(len(self.entries))]
        for i, e in enumerate(self.entries):
            cy = y + i * step
            if i == self.sel:
                r = pygame.Rect(cx - width // 2, cy - step // 2 + 4, width, step - 8)
                ui.blit(_cinematic_band(r.width,r.height,248),r.topleft)
                ui.fill(color+(210,),(r.left,r.top,3,r.height)); ui.fill(color+(120,),(r.right-3,r.top,3,r.height))
                k = 0.5 + 0.5 * math.sin(t * 5)
                off = int(4 * k)
                pygame.draw.polygon(ui, color, [(r.left + 14 + off, cy - 7), (r.left + 24 + off, cy), (r.left + 14 + off, cy + 7)])
                pygame.draw.polygon(ui, color, [(r.right - 14 - off, cy - 7), (r.right - 24 - off, cy), (r.right - 14 - off, cy + 7)])
                text(ui, e, (cx, cy), size, WHITE, 'center', bold=True)
                if glow is not None:
                    pygame.draw.rect(glow, _mul(color, 0.35 + 0.2 * k), r, 2)
            else:
                text(ui, e, (cx, cy), size, DIM, 'center')


def _draw_controls(ui, t, y0=150):
    cols = (('kb', 'Tastatur + Maus', CYAN), ('pad', 'Controller', MAGENTA))
    for k, (key, title, col) in enumerate(cols):
        x, w = 50 + k * 600, 580
        rows = controls_help_kb() if key == 'kb' else CONTROLS_HELP.get(key, [])
        panel(ui, (x, y0, w, 62 + len(rows) * 32), PANEL, 225, col)
        text(ui, title, (x + w // 2, y0 + 10), 26, col, 'midtop', bold=True)
        ui.fill(col + (120,), (x + 20, y0 + 46, w - 40, 1))
        for i, (a, b) in enumerate(rows):
            yy = y0 + 56 + i * 32
            text(ui, a, (x + 24, yy), 19, AMBER, bold=True)
            text(ui, b, (x + 196, yy), 19, WHITE)
    nrow = max(len(controls_help_kb()), len(CONTROLS_HELP.get('pad', [])), 12)
    bw = 220
    panel(ui, (W // 2 - bw // 2, y0 + 62 + nrow * 32 + 8, bw, 34), PANEL, 215, None)
    text(ui, 'Esc / B: Zurück',
         (W // 2, y0 + 62 + nrow * 32 + 14), 18, (200, 208, 230), 'midtop')


def _draw_stats(ui, stats, cx, y, col=CYAN, w=380):
    items = list((stats or {}).items())
    if not items:
        return y
    panel(ui, (cx - w // 2, y, w, 16 + 30 * len(items)), PANEL, 200, col)
    for i, (k, v) in enumerate(items):
        yy = y + 10 + i * 30
        text(ui, str(k), (cx - w // 2 + 20, yy), 20, DIM)
        text(ui, str(v), (cx + w // 2 - 20, yy), 20, WHITE, 'topright', bold=True)
    return y + 16 + 30 * len(items)


class _Typewriter:
    def __init__(self, lines, size, maxw, cps=44.0, hold=1.4, end_hold=None):
        self.size = size
        self.blocks = [_wrap(str(l), size, maxw) for l in lines]
        self.n = [sum(len(s) for s in b) for b in self.blocks]
        self.i, self.chars, self.wait = 0, 0.0, 0.0
        self.cps, self.hold, self.end_hold = cps, hold, end_hold
        self.done = not self.blocks

    def update(self, dt, confirm):
        if self.done:
            return
        n = self.n[self.i]
        if self.chars < n:
            before = int(self.chars)
            self.chars = n if confirm else min(n, self.chars + self.cps * dt)
            if int(self.chars) // 4 != before // 4:
                _sfx('speech_blip')
        else:
            self.wait += dt
            last = self.i + 1 >= len(self.blocks)
            hold = self.end_hold if last else self.hold
            if confirm or (hold is not None and self.wait >= hold):
                if last:
                    self.done = True
                else:
                    self.i += 1
                    self.chars = self.wait = 0.0

    def draw(self, ui, x, y, col=WHITE, dim=(150, 160, 190), gap=14):
        lh = int(self.size * 1.32)
        for bi in range(min(self.i + 1, len(self.blocks))):
            cur = bi == self.i
            y = _draw_typed(ui, self.blocks[bi], self.chars if cur else 10 ** 9, x, y, self.size, col if cur else dim, lh) + gap
        return y


# ================================================================ C: profile / statistics / end-of-run summary
_STAR_PTS = {}


def _star(surf, cx, cy, r, col):
    pts = _STAR_PTS.get(r)
    if pts is None:
        pts = _STAR_PTS[r] = [(math.sin(i * math.pi / 5) * (r if i % 2 == 0 else r * 0.45), -math.cos(i * math.pi / 5) * (r if i % 2 == 0 else r * 0.45))
                              for i in range(10)]
    pygame.draw.polygon(surf, col, [(cx + x, cy + y) for x, y in pts])


def _draw_profile(ui, glow, t):
    """statistics page (title screen): lifetime numbers from profile.json, two columns"""
    text(ui, 'STATISTIK', (W // 2, 58), 48, WHITE, 'center', bold=True)
    try:
        prof = _lazy('meta')
        pages = prof.pages()
        nwin = prof.wins()
    except Exception:
        pages, nwin = [], 0
    for i in range(min(nwin, 12)):
        _star(ui, W // 2 - (min(nwin, 12) - 1) * 13 + i * 26, 98, 9, (255, 214, 110))
    for k, (title, rows) in enumerate(pages[:2]):
        col = (CYAN, MAGENTA)[k]
        x, w, y0 = 50 + k * 600, 580, 122
        panel(ui, (x, y0, w, 62 + 13 * 34), PANEL, 225, col)
        text(ui, title, (x + w // 2, y0 + 10), 26, col, 'midtop', bold=True)
        ui.fill(col + (120,), (x + 20, y0 + 46, w - 40, 1))
        for i, (a, b) in enumerate(rows[:13]):
            yy = y0 + 58 + i * 34
            text(ui, a, (x + 24, yy), 19, DIM)
            text(ui, str(b), (x + w - 24, yy), 19 if len(str(b)) < 34 else 16, WHITE, 'topright', bold=True)
    panel(ui, (W // 2 - 110, 638, 220, 34), PANEL, 215, None)
    text(ui, 'Esc / B: Zurück', (W // 2, 644), 18, (200, 208, 230), 'midtop')


def _draw_summary(ui, glow, summary, cx, y, col=CYAN, w=470, t=0.0):
    """end-of-run rows [(label, value, record)] with 'Neuer Rekord!' markers; returns the y below the panel"""
    rows = list((summary or {}).get('rows') or [])
    if not rows:
        return y
    panel(ui, (cx - w // 2, y, w, 14 + 28 * len(rows)), PANEL, 205, col)
    for i, row in enumerate(rows):
        k, v, rec = (tuple(row) + (False, False))[:3]
        yy = y + 9 + i * 28
        text(ui, str(k), (cx - w // 2 + 20, yy), 19, DIM)
        text(ui, str(v), (cx + w // 2 - 20, yy), 19, (255, 226, 150) if rec else WHITE, 'topright', bold=True)
        if rec:
            a = 0.75 + 0.25 * math.sin(t * 5)
            _star(ui, cx + w // 2 + 18, yy + 11, 8, _mul((255, 214, 110), a))
            text(ui, 'Neuer Rekord!', (cx + w // 2 + 32, yy + 1), 17, _mul((255, 214, 110), a), bold=True)
    return y + 14 + 28 * len(rows)


class ContinueScreen:
    """continue a saved run: every saved brother is taken by whoever presses Enter / A (keyboard or controller)"""

    def __init__(self, mgr=None, info=None):
        self.sky = _shared_sky()
        self.info = dict(info or {})
        self.players = list(self.info.get('players') or [])
        self.devs = [None] * len(self.players)
        self.count = 0.0
        self.age = 0.0
        # Fortsetzen ehrlich: Kopfzeile, Start-LP und Wahrheitszeilen aus
        # meta.continue_preview (dieselbe Rechnung wie restore/load_floor).
        self.preview = {}
        try:
            self.preview = _lazy('meta').continue_preview(self.info) or {}
        except Exception:
            self.preview = {}

    def update(self, dt, mgr):
        self.age += dt
        if self.age < 0.15:
            return None
        if not self.players:
            return 'back'
        devs = list(mgr.devices)
        for i, d in enumerate(self.devs):
            if d is not None and d not in devs:
                self.devs[i] = None
        for dev in devs:
            inp = mgr.get(dev)
            if dev in self.devs:
                i = self.devs.index(dev)
                if inp.back_p:
                    self.devs[i] = None
                    _sfx('ui_back')
                elif (inp.left_p or inp.right_p) and len(self.devs) > 1:
                    self.devs[0], self.devs[1] = self.devs[1], self.devs[0]      # take the other brother
                    self.count = 0.0                                             # countdown restarts: nobody is swapped unnoticed
                    _sfx('ui_move')
            elif inp.confirm_p and None in self.devs:
                self.devs[self.devs.index(None)] = dev
                _sfx('powerup')
            elif inp.back_p and not any(self.devs):
                _sfx('ui_back')
                return 'back'
        if all(d is not None for d in self.devs):
            self.count += dt
            if self.count >= 1.5:
                return {'devices': list(self.devs)}
        else:
            self.count = 0.0
        return None

    def draw(self, frame, glow, ui, t):
        self.sky.draw(frame, glow, t)
        text(ui, 'WEITER GEHT\'S', (W // 2, 44), 38, WHITE, 'center', bold=True)
        ui.fill(CYAN + (160,), (W // 2 - 250, 72, 250, 2))
        ui.fill(MAGENTA + (160,), (W // 2, 72, 250, 2))
        _head = self.preview.get('header') or ('Ebene %s   ·   Spielzeit %s' % (
            self.info.get('floor', '?'), self.info.get('label', '').split(', ')[-1]))
        _hs = next((z for z in (22, 20, 18, 16) if _render(_head, z, AMBER, True).get_width() <= W - 40), 16)
        text(ui, _head, (W // 2, 104), _hs, AMBER, 'center', bold=True)
        n = len(self.players)
        for i, q in enumerate(self.players[:2]):
            w, h = 480, 300
            x = W // 2 - w // 2 if n == 1 else (130 + i * 540)
            y = 150
            cls, bro = q.get('cls'), q.get('brother')
            c = data.CLASSES.get(cls, {})
            col = _class_color(cls)
            _backdrop(frame, glow, (x, y, w, h), PANEL, 232, col)
            pygame.draw.rect(glow, _mul(col, 0.4), (x, y, w, h), 2)
            ui.blit(_scaled(_portrait(bro, cls), (128, 128)), (x + 18, y + 20))
            pygame.draw.rect(ui, col, (x + 17, y + 19, 130, 130), 1)
            text(ui, data.BROTHERS.get(bro, {}).get('name', str(bro)), (x + 166, y + 18), 40, WHITE, bold=True)
            text(ui, c.get('name', str(cls)), (x + 166, y + 68), 26, col, bold=True)
            _pv = (self.preview.get('players') or [None, None])[i] or {}
            _hp = _pv.get('hp', q.get('hp', 0)); _maxhp = _pv.get('maxhp', q.get('maxhp', 0))
            _start = _pv.get('start_hp', _hp)
            text(ui, 'LP %d / %d%s' % (_hp, _maxhp, '  →  Start %d' % _start if _start != _hp else ''),
                 (x + 166, y + 104), 18, (255, 150, 150))
            _sub = '%d Implantate · %d Items' % (_pv.get('mods', len(q.get('mods') or [])), _pv.get('items', 0))
            if _pv.get('max_shield'):
                _sub += ' · Schild %d/%d' % (_pv.get('shield', 0), _pv['max_shield'])
            text(ui, _sub, (x + 166, y + 128), 18, (200, 208, 230))
            gx = x + 18
            for gun in (q.get('guns') or [])[:2]:
                wk = gun.get('key')
                if wk in data.WEAPONS:
                    ui.blit(_icon(wk), (gx, y + 166))
                    r = text(ui, data.WEAPONS[wk]['name'], (gx + 34, y + 170), 17, WHITE)
                    gx = r.right + 22
            if q.get('melee') in data.WEAPONS:
                ui.blit(_icon(q['melee']), (x + 18, y + 198))
                text(ui, data.WEAPONS[q['melee']]['name'], (x + 52, y + 202), 17, (210, 218, 240))
            d = self.devs[i] if i < len(self.devs) else None
            if d is None:
                a = int(150 + 105 * math.sin(t * 3.2))
                sf = _render('Enter / A drücken: %s übernehmen' % data.BROTHERS.get(bro, {}).get('name', ''), 22, (CYAN, MAGENTA)[i], True)
                _blit_a(ui, sf, (x + w // 2 - sf.get_width() // 2, y + 238), a)
                text(ui, 'Tastatur + Maus oder Controller', (x + w // 2, y + 274), 16, DIM, 'center')
            else:
                try:
                    lab = self._label(d)
                except Exception:
                    lab = str(d)
                panel(ui, (x + 18, y + 230, w - 36, 36), (14, 60, 34), 235, GREEN)
                text(ui, lab, (x + w // 2, y + 248), 20, GREEN, 'center', bold=True)
                if n > 1:
                    text(ui, 'Links / Rechts: Bruder tauschen    Esc / B: Abgeben', (x + w // 2, y + 282), 15, DIM, 'center')
        _truth = self.preview.get('lines') or []
        if _truth:
            panel(ui, (W // 2 - 500, 458, 1000, 54), PANEL, 225, (50, 70, 110))
            for _i, _ln in enumerate(_truth[:2]):
                text(ui, _ln, (W // 2, 472 + _i * 24), 16, (190, 200, 225), 'center')
        if self.devs and all(d is not None for d in self.devs):
            k = min(1.0, self.count / 1.5)
            panel(ui, (W // 2 - 260, 522, 520, 26), PANEL, 220, AMBER)
            ui.fill(AMBER, (W // 2 - 256, 526, int(512 * k), 18))
            text(ui, 'Es geht weiter ...', (W // 2, 568), 20, AMBER, 'center', bold=True)
        else:
            panel(ui, (W // 2 - 330, 522, 660, 36), PANEL, 170, None)
            text(ui, 'Jeder nimmt sich einen Bruder - die Geräte dürfen andere sein als beim letzten Mal.', (W // 2, 540), 16, (190, 200, 225), 'center')
            text(ui, 'Esc / B: Zurück zum Hauptmenü', (W // 2, 590), 16, DIM, 'center')

    def _label(self, dev):
        if dev == 'kb':
            return 'Tastatur + Maus'
        return 'Controller %d' % (int(str(dev)[3:]) + 1)


# ================================================================ title
class TitleScreen:
    KONAMI = ['up', 'up', 'down', 'down', 'left', 'right', 'left', 'right']

    def __init__(self, note=None):
        self.sky = _shared_sky()
        self.snow = _Snow(70)
        self.save = None                # C: savegame of a running game (profile.save_info())
        self.wins = 0
        try:
            prof = _lazy('meta')
            self.save = prof.save_info()
            self.wins = prof.wins()
        except Exception:
            pass
        self.acts = (['continue'] if self.save else []) + ['play', 'settings', 'stats', 'controls', 'quit']
        names = {'continue': 'Fortsetzen (%s)' % (self.save or {}).get('label', ''), 'play': 'Neues Spiel' if self.save else 'Spielen',
                 'settings': 'Einstellungen', 'stats': 'Statistik', 'controls': 'Steuerung', 'quit': 'Beenden'}
        self.menu = _Menu([names[a] for a in self.acts])
        self.ask = _Menu(['Nein, zurück', 'Ja, löschen und neu beginnen'])
        self.pause_opts = None
        self.note = str(note) if note else None
        self.state = 'menu'
        self.seq = []
        self.secret_t = 0.0
        self.age = 0.0
        self.tip0 = random.randrange(max(1, len(data.TIPS)))
        today = datetime.date.today()
        self.xmas = today.month == 12 and 24 <= today.day <= 26

    def update(self, dt, mgr):
        self.age += dt
        self.secret_t = max(0.0, self.secret_t - dt)
        m = mgr.menu()
        if self.age < 0.15:
            return None
        if self.state == 'settings':
            if self.pause_opts is None:
                self.pause_opts = PauseMenu(); self.pause_opts.state = 'options'; self.pause_opts.first = False
            self.pause_opts.update(dt, mgr)
            # confirm_reset_keys/confirm_graphics sind Unter-Dialoge der Einstellungen,
            # kein Verlassen: erst 'menu' schliesst sie wirklich.
            if self.pause_opts.state == 'menu':
                self.state = 'menu'; self.pause_opts = None
            return None
        if self.state in ('controls', 'stats'):
            if m.back_p or m.confirm_p or m.pause_p:
                self.state = 'menu'
                _sfx('ui_back')
            return None
        if self.state == 'confirm':             # a running savegame would be lost
            if m.back_p or m.pause_p:
                self.state = 'menu'
                _sfx('ui_back')
                return None
            r = self.ask.update(m)
            if r == 0:
                self.state = 'menu'
            elif r == 1:
                return 'play'
            return None
        for k in ('up', 'down', 'left', 'right'):
            if getattr(m, k + '_p'):
                self.seq.append(k)
        del self.seq[:-8]
        if self.seq == self.KONAMI:
            self.seq = []
            SECRETS['santa'] = True
            save_secrets()
            _sfx('jingle')
            self.secret_t = 6.0
        r = self.menu.update(m)
        act = self.acts[r] if r is not None else None
        if act == 'continue':
            return 'continue'
        if act == 'play':
            if self.save:
                self.state = 'confirm'
                self.ask.sel = 0
                return None
            return 'play'
        if act == 'settings':
            self.state = 'settings'; self.pause_opts = None
        elif act in ('controls', 'stats'):
            self.state = act
        elif act == 'quit':
            return 'quit'
        return None

    def draw(self, frame, glow, ui, t):
        self.sky.draw(frame, glow, t)
        # Searchlights + foreground roofline: depth without muddy giant sprites.
        _fr=_reveal(self.age,0.2,1.2)
        if _fr>0:
            for _x,_ph,_col in ((190,0.0,(70,190,255)),(1090,2.1,(255,80,200))):
                _ang=-1.25+math.sin(t*0.22+_ph)*0.34; _len=620
                _tip=(_x+math.cos(_ang)*_len,690+math.sin(_ang)*_len)
                _perp=(_ang+1.5708); _w=34
                _pts=[(_x,690),(_tip[0]+math.cos(_perp)*_w,_tip[1]+math.sin(_perp)*_w),(_tip[0]-math.cos(_perp)*_w,_tip[1]-math.sin(_perp)*_w)]
                pygame.draw.polygon(glow,tuple(int(c*0.10*_fr) for c in _col),_pts)
            frame.fill((3,4,10,238),(0,H-34,W,34)); frame.fill((190,220,255,110),(0,H-34,W,2))
        self.snow.draw(frame, t)
        if self.state == 'settings':
            if self.pause_opts is None:
                self.pause_opts = PauseMenu(); self.pause_opts.state = 'options'; self.pause_opts.first = False
            self.pause_opts.draw(frame, glow, ui, t)
            return
        if self.state == 'controls':
            text(ui, 'STEUERUNG', (W // 2, 70), 52, WHITE, 'center', bold=True)
            _draw_controls(ui, t, 130)
            return
        if self.state == 'stats':
            _draw_profile(ui, glow, t)
            return
        if self.state == 'confirm':
            try:
                _lines = _lazy('meta').overwrite_preview(self.save)['lines']
            except Exception:
                _lines = [(self.save or {}).get('label', ''), 'Er wird beim Start des neuen Spiels gelöscht.']
            panel(ui, (W // 2 - 420, 150, 840, 420), PANEL, 235, AMBER)
            text(ui, 'Laufenden Spielstand überschreiben?', (W // 2, 192), 32, AMBER, 'center', bold=True)
            for _i, _ln in enumerate(_lines):
                text(ui, _ln, (W // 2, 240 + _i * 30), 17 if len(_ln) > 72 else 18, WHITE if _i == 0 else DIM, 'center')
            self.ask.draw(ui, glow, W // 2, 480, t, 24, 50, AMBER, 560)
            return
        logo = _logo()
        lg = _logo_glow()
        if logo.get_width() > 900 or logo.get_height() > 220:
            k = min(900 / logo.get_width(), 220 / logo.get_height())
            lg = _scaled(lg, (lg.get_width() * k, lg.get_height() * k), True)
            logo = _scaled(logo, (logo.get_width() * k, logo.get_height() * k), True)
        rev=_reveal(self.age,0.0,0.85); sub_rev=_reveal(self.age,0.35,0.65)
        scale=0.93+0.07*rev
        if scale<0.999:
            logo=_scaled(logo,(logo.get_width()*scale,logo.get_height()*scale),True)
            lg=_scaled(lg,(lg.get_width()*scale,lg.get_height()*scale),True)
        cy = 150 + int(math.sin(t * 1.3) * 3) + int((1-rev)*18)
        _blit_a(glow, lg, lg.get_rect(center=(W // 2, cy)).topleft, int(255*rev))
        _blit_a(ui, logo, logo.get_rect(center=(W // 2, cy)).topleft, int(255*rev))
        if sub_rev>0:
            ss=_render('Singleplayer oder Koop - eine Stadt, mehrere Jahre',26,(205,220,245),False)
            _blit_a(ui,ss,(W//2-ss.get_width()//2,249+int((1-sub_rev)*10)),int(255*sub_rev))
            lw=int(180*sub_rev); ui.fill(CYAN+(150,),(W//2-lw,286,lw,2)); ui.fill(MAGENTA+(130,),(W//2,286,lw,2))
        if self.xmas:
            text(ui, 'Frohe Weihnachten!', (W // 2 - (150 if self.wins else 0), 298), 22, AMBER, 'center', bold=True)
            _glow_text(glow, 'Frohe Weihnachten!', (W // 2 - 1 - (150 if self.wins else 0), 297), 22, AMBER, 0.6)
        if self.wins:                           # C: Sieg-Stern next to the brothers' names
            wx = W // 2 + (150 if self.xmas else 0)
            lab = 'Lemar + Lian: %d× geschafft' % self.wins
            sw = _render(lab, 20, (255, 225, 150), True).get_width()
            _star(ui, wx - sw // 2 - 16, 298, 10, (255, 214, 110))
            _star(glow, wx - sw // 2 - 16, 298, 12, (120, 90, 30))
            text(ui, lab, (wx + 8, 298), 20, (255, 225, 150), 'center', bold=True)
        n = len(self.menu.entries)
        step = 56 if n <= 3 else 46
        wide = 600 if self.save else 420
        menu_rev=_reveal(self.age,0.5,0.7); yoff=int((1-menu_rev)*26)
        if menu_rev>0:
            _backdrop(frame, glow, (W // 2 - wide // 2, 330+yoff, wide, 26 + n * step), (6, 8, 18), int(195*menu_rev), (50, 70, 110))
            self.menu.draw(ui, glow, W // 2, 343 + step // 2 + yoff, t, 30 if n <= 3 else 25, step, CYAN, wide - 60)
        if self.secret_t > 0 or (self.note and self.age < 7.0):
            a = int(255 * min(1.0, self.secret_t if self.secret_t > 0 else 7.0 - self.age))
            secret = self.secret_t > 0
            s = _render('Geheimklasse freigeschaltet: Der Alte in Rot' if secret else self.note, 24 if secret else 21,
                        (255, 215, 130) if secret else (170, 255, 195), True)
            bg = _panel_surf(s.get_width() + 50, 46, (40, 10, 14) if secret else (10, 34, 24), 225, (255, 90, 90) if secret else GREEN)
            _blit_a(ui, bg, (W // 2 - bg.get_width() // 2, 598), a)
            _blit_a(ui, s, (W // 2 - s.get_width() // 2, 609), a)
            if secret:
                pygame.draw.rect(glow, (int(150 * a / 255), int(50 * a / 255), 40), (W // 2 - bg.get_width() // 2, 598, bg.get_width(), 46), 2)
        elif SECRETS.get('santa'):
            text(ui, 'Geheimklasse aktiv: Der Alte in Rot', (W - 16, 14), 15, (255, 150, 150), 'topright')
        if data.TIPS:
            tip = data.TIPS[(self.tip0 + int(t / 6.0)) % len(data.TIPS)]
            panel(ui, (150, 664, W - 300, 36), PANEL, 150, None)
            text(ui, 'Tipp: ' + tip, (W // 2, 682), 17, (190, 200, 225), 'center')
        text(ui, 'Enter / A: Auswählen', (16, H - 10), 14, DIM, 'bottomleft')
        _letterbox(ui, 0.85-0.5*_reveal(self.age,0.15,1.4))


# ================================================================ intro
class IntroScreen:
    def __init__(self, lines):
        self.sky = _shared_sky()
        self.snow = _Snow(60, 5)
        self.tw = _Typewriter(list(lines or []), 28, 960, hold=1.3, end_hold=3.5)
        self.age = 0.0

    def update(self, dt, mgr):
        self.age += dt
        m = mgr.menu()
        if self.age < 0.15:
            return None
        if m.back_p or m.pause_p:
            return 'done'
        self.tw.update(dt, m.confirm_p)
        return 'done' if self.tw.done else None

    def draw(self, frame, glow, ui, t):
        self.sky.draw(frame, glow, t)
        self.snow.draw(frame, t)
        frame.blit(_cinematic_band(1120,470,205),(80,105))
        self.tw.draw(ui, 150, 150)
        text(ui, 'Enter / A: Weiter     Esc / B: Überspringen', (W - 24, H - 16), 16, DIM, 'bottomright'); _letterbox(ui,0.72)


# ================================================================ select

# Klassenwahl ehrlich: Waffenwerte aus data.WEAPONS, Startwaffen aus
# data.start_guns (dieselbe Quelle wie Player), Faehigkeit/Passiv werden
# nie abgeschnitten - die Schrift schrumpft, bis alles auf die Karte passt.
def _weapon_special(key):
    """Spezialwirkung je Waffe (nicht je Typ): Schneekanone friert erst
    nach 3 Treffern, Eiszapfen sofort; Zuckerstange/Querschlaeger/
    Bescherung fehlten frueher ganz. Zahlen aus data.BAL."""
    b = data.BAL
    return {
        'shotgun': 'zerlegt Türen', 'tranq': 'schläfert Menschen ein',
        'launcher': 'Granaten prallen %s× ab' % _num(b['bounce_nade_bounces']),
        'bat': 'betäubt %s s' % _num(b['melee_stun_s']),
        'baton': 'betäubt %s s' % _num(b['melee_stun_s']),
        'hammer': 'reißt Wände/Türen ein', 'katana': 'wehrt Kugeln ab',
        'rifle': 'durchschlägt Gegner',
        'railgun': 'Strahl durch Wände, max. %s Ziele' % _num(b['rail_max']),
        'rocket': 'Rakete sprengt Wände',
        'minigun': 'Anlauf %s s' % _num(b['spinup_s']),
        'snowgun': '3 Treffer frieren ein',
        'iceblade': 'friert sofort ein',
        'flamer': 'setzt in Brand',
        'tesla': 'Blitz bis %s Ziele, je -20%%' % _num(b['chain_max']),
        'ricochet': 'Sägeblätter prallen %s× ab' % _num(b['saw_bounces']),
        'giftgun': 'explodiert, %s%% Beute' % _num(b['gift_loot_chance'] * 100),
        'chainsaw': 'sägt, überhitzt',
        'candycane': 'Kills heilen %s LP' % _num(b['lifesteal_heal']),
    }.get(key, '')

def _num(v):
    try:
        f = float(v)
    except (TypeError, ValueError):
        return '?'
    if f != f or f in (float('inf'), float('-inf')):
        return '?'
    return ('%g' % f).replace('.', ',')

def weapon_truth(key, kurz=False):
    """Echte Startwaffen-Werte als eine Zeile (Schaden/Tempo/Magazin/
    Munition/Reichweite/Geraeusch), statt nur des Namens auf der Karte."""
    w = data.WEAPONS.get(key)
    if not w:
        return ''
    dtype = data.dtype_truth(w.get('dtype'))
    special = _weapon_special(key)
    noise = 'Laut %s\u00a0m' % _num(round((w.get('noise') or 0) / 48.0, 1))
    if w.get('melee'):
        parts = ['%s Schaden' % _num(w.get('dmg')), '%s/s' % _num(w.get('rate')),
                 'Reichweite %s\u00a0m' % _num(round((w.get('reach') or 0) / 48.0, 1)),
                 'Bogen %s°' % _num(w.get('arc')), dtype, noise]
    else:
        pellets = int(w.get('pellets') or 1)
        dmg = ('%s×%d Schaden · max. %s' % (_num(w.get('dmg')), pellets,
               _num((w.get('dmg') or 0) * pellets)) if pellets > 1
               else '%s Schaden' % _num(w.get('dmg')))
        ammo = 'Munition ∞' if w.get('ammo') is None else 'Munition %s gesamt' % _num(w.get('ammo'))
        parts = [dmg, '%s/s' % _num(w.get('rate')),
                 'Magazin %s' % _num(w.get('mag')),
                 'Nachladen %s\u00a0s' % _num(w.get('reload')), ammo,
                 'Reichweite %s\u00a0m' % _num(round((w.get('range') or 0) / 48.0, 1)),
                 dtype, noise]
    if special:
        parts.append(special)
    if kurz:
        # Karten-Hierarchie: Schaden, Tempo, Magazin/Reichweite, Spezial.
        # Volle Wahrheit bleibt weapon_truth(key) ohne kurz.
        keep = parts[:3] + ([special] if special else [])
        return ' · '.join(x for x in keep if x)
    return ' · '.join(x for x in parts if x)

def class_card_plan(cls, w=580):
    """Layout-Plan der Klassenkarte: alle Texte vollstaendig, Hoehe ehrlich.

    Faehigkeits- und Passivtext werden nie mit [:n] abgeschnitten; stattdessen
    waehlt der Plan die groesste Schrift (16..13 bzw. 16..14), mit der die
    ganze Karte in die verfuegbare Hoehe passt. 'fits' sagt ehrlich, ob das
    gelungen ist (Test prueft alle Klassen inkl. Geheim-Klasse)."""
    c = data.CLASSES.get(cls) or {}
    entries = list(data.start_guns(cls))
    if c.get('melee') in data.WEAPONS:
        entries.append(c['melee'])
    n = max(1, len(entries))
    colw = (w - 36 - (n - 1) * 12) // n
    items = []
    for it in c.get('items') or []:
        if it not in [x[0] for x in items]:
            items.append((it, (c.get('items') or []).count(it)))
    # Hoehen ab Start-Sektion (relativ): Kopfzeile, Waffen, Items, dann
    # Faehigkeit + Passiv mit je Kopfzeile. Ziel: alles bis 452 (Karte 506,
    # Bereit-Balken ab 458), Start-Sektion beginnt bei 148. Waffen-Schrift
    # darf auf 11 schrumpfen (Koerperwerte brauchen Platz), Text nie.
    best = None
    for wf in (12, 11):
        weapons = []
        for key in entries:
            lines = _wrap(weapon_truth(key, kurz=True), wf, colw)
            weapons.append({'key': key, 'name': data.WEAPONS[key]['name'],
                            'lines': lines, 'colw': colw})
        weapon_lines = max([len(x['lines']) for x in weapons] or [0])
        base = 18 + (24 + weapon_lines * (wf + 2)) + 24
        avail = 452 - 148 - base
        for af in (16, 15, 14, 13):
            alines = _wrap(c.get('adesc') or '', af, w - 36)
            for pf in (16, 15, 14):
                plines = _wrap(c.get('passive') or '', pf, w - 36)
                need = 30 + len(alines) * (af + 4) + 30 + len(plines) * (pf + 4)
                cand = (148 + base + need, wf, weapons, weapon_lines,
                        af, alines, pf, plines)
                if best is None or cand[0] < best[0]:
                    best = cand
                if need <= avail:
                    return {'entries': entries, 'weapons': weapons, 'items': items,
                            'ability_font': af, 'ability_lines': alines,
                            'passive_font': pf, 'passive_lines': plines,
                            'weapon_font': wf,
                            'weapon_lines': weapon_lines, 'fits': True,
                            'height': 148 + base + need}
    height, wf, weapons, weapon_lines, af, alines, pf, plines = best
    return {'entries': entries, 'weapons': weapons, 'items': items,
            'ability_font': af, 'ability_lines': alines,
            'passive_font': pf, 'passive_lines': plines,
            'weapon_font': wf,
            'weapon_lines': weapon_lines, 'fits': False,
            'height': height}

class SelectScreen:
    def __init__(self, mgr=None):
        self.sky = _shared_sky()
        self.slots = [None, None]
        self.seq = 0
        self.count = 0.0
        self.age = 0.0
        self.heat_max = 0               # C: Heiligabend-Modus, one level more with every win (profile.json)
        self.heat = 0
        self.gold = True
        self.cwins = {}
        self.season='dynamic'
        self.select_msg = ''
        try:
            import settings; self.season=settings.get('season','dynamic')
        except Exception: pass
        try:
            prof = _lazy('meta')
            self.heat_max = prof.heat_unlocked()
            self.heat = prof.get_opt('heat', 0) or 0
            self.gold = bool(prof.get_opt('gold', True))
            self.cwins = dict(prof.get().get('wins_by_class') or {})
        except Exception:
            pass

    def _extras(self, inp):
        """Q / Y: Heiligabend-Modus, M / Back: Goldspur - only after the first win.

        Nur uebernehmen, wenn das Profil es gespeichert hat; sonst bleibt
        die Anzeige beim alten Wert und sagt das ehrlich statt Erfolg zu
        spielen, der beim naechsten Start wieder weg ist."""
        if self.heat_max <= 0:
            return
        try:
            if inp.switch_p:
                target = (self.heat + 1) % (self.heat_max + 1)
                if _lazy('meta').set_opt('heat', target):
                    self.heat = target
                    self.select_msg = ''
                    _sfx('ui_move')
                else:
                    self.select_msg = 'Nicht gespeichert – Heiligabend-Modus bleibt wie vorher.'
                    _sfx('ui_back')
            if inp.map_p:
                target = not self.gold
                if _lazy('meta').set_opt('gold', target):
                    self.gold = target
                    self.select_msg = ''
                    _sfx('ui_move')
                else:
                    self.select_msg = 'Nicht gespeichert – Goldspur bleibt wie vorher.'
                    _sfx('ui_back')
        except Exception:
            self.select_msg = 'Nicht gespeichert – Auswahl bleibt wie vorher.'
            _sfx('ui_back')

    def _classes(self):
        return list(data.CLASS_ORDER) + (['santa'] if SECRETS.get('santa') and 'santa' in data.CLASSES else [])

    def update(self, dt, mgr):
        self.age += dt
        if self.age < 0.15:
            return None
        devs = list(mgr.devices)
        for i, s in enumerate(self.slots):
            if s is not None and s['dev'] not in devs:
                self.slots[i] = None
        ncls = len(self._classes())
        had_any = any(s is not None for s in self.slots)
        for dev in devs:
            inp = mgr.get(dev)
            idx = next((i for i, s in enumerate(self.slots) if s is not None and s['dev'] == dev), None)
            if idx is None:
                if inp.confirm_p and None in self.slots:
                    i = self.slots.index(None)
                    o = self.slots[1 - i]
                    bro = 'big' if o is None else ('small' if o['brother'] == 'big' else 'big')
                    self.seq += 1
                    try:
                        label = mgr.label(dev)
                    except Exception:
                        label = str(dev)
                    self.slots[i] = {'dev': dev, 'brother': bro, 'cls_i': 0 if o is None else (o['cls_i'] + 1) % ncls,
                                     'ready': False, 'seq': self.seq, 'label': label}
                    _sfx('ui_select')
                elif inp.back_p and not had_any:
                    _sfx('ui_back')
                    return 'back'
                continue
            s = self.slots[idx]
            if s['ready']:
                if inp.back_p:
                    s['ready'] = False
                    _sfx('ui_back')
                continue
            self._extras(inp)
            if getattr(inp,'hack_next_p',False):
                try:
                    import settings
                    _season, _saved = settings.cycle_ok(
                        'season', [k for k, _ in settings.SEASONS], 1)
                    self.season = _season
                    if _saved:
                        self.select_msg = ''
                        _sfx('ui_move')
                    else:
                        self.select_msg = 'Nicht gespeichert – Jahreszeit bleibt wie vorher.'
                        _sfx('ui_back')
                except Exception:
                    self.select_msg = 'Nicht gespeichert – Jahreszeit bleibt wie vorher.'
                    _sfx('ui_back')
            if inp.left_p:
                s['cls_i'] = (s['cls_i'] - 1) % ncls
                _sfx('ui_move')
            if inp.right_p:
                s['cls_i'] = (s['cls_i'] + 1) % ncls
                _sfx('ui_move')
            if inp.up_p or inp.down_p:
                s['brother'] = 'small' if s['brother'] == 'big' else 'big'
                o = self.slots[1 - idx]
                if o is not None:
                    o['brother'] = 'small' if s['brother'] == 'big' else 'big'
                _sfx('ui_move')
            if inp.confirm_p:
                s['ready'] = True
                _sfx('powerup')
            elif inp.back_p:
                self.slots[idx] = None
                _sfx('ui_back')
        joined = [s for s in self.slots if s is not None]
        if joined and all(s['ready'] for s in joined):
            self.count += dt
            if self.count >= 1.5:
                cl = self._classes()
                joined.sort(key=lambda s: s['seq'])
                return {'players': [{'dev': s['dev'], 'brother': s['brother'], 'cls': cl[s['cls_i'] % len(cl)], 'season': self.season} for s in joined], 'season': self.season}
        else:
            self.count = 0.0
        return None

    def _card(self, frame, ui, glow, i, x, y, w, h, t):
        s = self.slots[i]
        pcol = (CYAN, MAGENTA)[i]
        if s is None:
            _backdrop(frame, glow, (x, y, w, h), PANEL, 160, (70, 80, 110))
            text(ui, 'SPIELER %d' % (i + 1), (x + w // 2, y + 150), 34, (90, 100, 130), 'center', bold=True)
            a = int(150 + 105 * math.sin(t * 3.2))
            sf = _render('Enter / A drücken zum Beitreten', 26, pcol, True)
            _blit_a(ui, sf, (x + w // 2 - sf.get_width() // 2, y + 226), a)
            text(ui, 'Tastatur + Maus oder Controller', (x + w // 2, y + 290), 17, DIM, 'center')
            if i == 1:
                text(ui, 'Singleplayer: allein bereit drücken - kein zweiter Spieler nötig.', (x + w // 2, y + 318), 16, (110, 120, 150), 'center')
            return
        classes = self._classes()
        cls = classes[s['cls_i'] % len(classes)]
        c = data.CLASSES[cls]
        col = _class_color(cls)
        plan = class_card_plan(cls, w)
        _backdrop(frame, glow, (x, y, w, h), PANEL, 232, col)
        pygame.draw.rect(glow, _mul(col, 0.4), (x, y, w, h), 2)
        text(ui, 'SPIELER %d' % (i + 1), (x + 18, y + 8), 18, pcol, bold=True)
        text(ui, s['label'], (x + w - 18, y + 10), 16, DIM, 'topright')
        bro = s['brother']
        ui.blit(_scaled(_portrait(bro, cls), (88, 88)), (x + 18, y + 32))
        pygame.draw.rect(ui, col, (x + 17, y + 31, 90, 90), 1)
        bx = x + 124
        b = data.BROTHERS.get(bro, {'name': bro, 'nick': ''})
        r = text(ui, b['name'], (bx, y + 28), 36, WHITE, bold=True)
        text(ui, b['nick'], (r.right + 12, y + 48), 19, DIM)
        if not s['ready']:
            hx = x + w - 150
            pygame.draw.polygon(ui, DIM, [(hx, y + 40), (hx + 6, y + 30), (hx + 12, y + 40)])
            pygame.draw.polygon(ui, DIM, [(hx, y + 44), (hx + 6, y + 54), (hx + 12, y + 44)])
            text(ui, 'Bruder tauschen', (hx + 18, y + 33), 15, DIM)
        k = int(3 * (0.5 + 0.5 * math.sin(t * 5))) if not s['ready'] else 0
        pygame.draw.polygon(ui, col, [(bx + 10 - k, y + 78), (bx - k, y + 88), (bx + 10 - k, y + 98)])
        r = text(ui, c['name'], (bx + 22, y + 70), 28, col, bold=True)
        pygame.draw.polygon(ui, col, [(r.right + 10 + k, y + 78), (r.right + 20 + k, y + 88), (r.right + 10 + k, y + 98)])
        nw = int(self.cwins.get(cls, 0) or 0)       # C: medals = wins with this class
        for j in range(min(nw, 5)):
            _star(ui, r.right + 44 + j * 20, y + 88, 8, (255, 214, 110))
        if nw > 5:
            text(ui, '×%d' % nw, (r.right + 44 + 5 * 20, y + 78), 16, (255, 214, 110), bold=True)
        for j, (lab, val, frac, bc) in enumerate((('LP', '%s LP' % _num(c['hp']), c['hp'] / 150.0, (255, 95, 100)),
                                                   ('Tempo', '%s m/s' % _num(round(c['speed'] / 48.0, 1)),
                                                    (c['speed'] - 170) / 100.0, (90, 235, 215)))):
            yy = y + 106 + j * 20
            text(ui, lab, (bx, yy), 15, DIM)
            ui.fill((30, 34, 54, 230), (bx + 58, yy + 5, 170, 9))
            ui.fill(bc, (bx + 58, yy + 5, int(170 * max(0.05, min(1.0, frac))), 9))
            text(ui, str(val), (bx + 238, yy), 15, WHITE, bold=True)
        # Startausruestung mit echten Werten; Strassendoc: Pistole + Sandmaennchen.
        yy = y + 148
        ui.fill(col + (90,), (x + 18, yy - 6, w - 36, 1))
        text(ui, 'STARTAUSRÜSTUNG', (x + 18, yy), 13, DIM, bold=True)
        gx = x + 18
        for wp in plan['weapons']:
            ui.blit(_icon(wp['key']), (gx, yy + 18))
            text(ui, wp['name'], (gx + 34, yy + 21), 17, WHITE)
            ly = yy + 44
            for ln in wp['lines']:
                text(ui, ln, (gx, ly), plan.get('weapon_font', 12), (190, 200, 225))
                ly += plan.get('weapon_font', 12) + 2
            gx += wp['colw'] + 12
        iy = yy + 44 + plan['weapon_lines'] * (plan.get('weapon_font', 12) + 2) + 2
        if plan['items']:
            gx = x + 18
            for it, n in plan['items']:
                nm = data.ITEMS.get(it, {}).get('name', it) + (' x%d' % n if n > 1 else '')
                ui.blit(_icon(it), (gx, iy))
                r = text(ui, nm, (gx + 34, iy + 3), 16, (210, 218, 240))
                gx = r.right + 22
        else:
            text(ui, 'Keine Items', (x + 18, iy + 3), 16, (100, 108, 135))
        yy = iy + 26
        ui.fill(col + (90,), (x + 18, yy - 6, w - 36, 1))
        text(ui, 'FÄHIGKEIT', (x + 18, yy + 3), 13, DIM, bold=True)
        text(ui, c['aname'], (x + 104, yy - 2), 21, col, bold=True)
        text(ui, 'Basis-Abklingzeit %s s' % _num(c.get('cd', 0)), (x + w - 18, yy + 2), 14, DIM, 'topright')
        ly = yy + 28
        for ln in plan['ability_lines']:
            text(ui, ln, (x + 18, ly), plan['ability_font'], WHITE)
            ly += plan['ability_font'] + 4
        yy = ly + 4
        ui.fill(col + (90,), (x + 18, yy - 6, w - 36, 1))
        text(ui, 'PASSIV', (x + 18, yy + 2), 13, DIM, bold=True)
        ly = yy + 22
        for ln in plan['passive_lines']:
            text(ui, ln, (x + 18, ly), plan['passive_font'], (205, 214, 238))
            ly += plan['passive_font'] + 4
        if s['ready']:
            panel(ui, (x + 18, y + h - 48, w - 36, 36), (14, 60, 34), 235, GREEN)
            text(ui, 'BEREIT', (x + w // 2, y + h - 30), 22, GREEN, 'center', bold=True)
            pygame.draw.rect(glow, (30, 110, 60), (x + 18, y + h - 48, w - 36, 36), 2)
        else:
            text(ui, 'Links / Rechts: Klasse    Enter / A: Bereit    Esc / B: Verlassen', (x + w // 2, y + h - 30), 15, DIM, 'center')

    def draw(self, frame, glow, ui, t):
        self.sky.draw(frame, glow, t)
        ui.fill((4, 6, 14, 120), (0, 0, W, H))  # Menue-Hierarchie: Stadt tritt zurueck
        text(ui, 'SINGLEPLAYER ODER KOOP?', (W // 2, 44), 38, WHITE, 'center', bold=True)
        ui.fill(CYAN + (160,), (W // 2 - 250, 72, 250, 2))
        ui.fill(MAGENTA + (160,), (W // 2, 72, 250, 2))
        self._card(frame, ui, glow, 0, 50, 92, 580, 506, t)
        self._card(frame, ui, glow, 1, 650, 92, 580, 506, t)
        joined = [s for s in self.slots if s is not None]
        if joined and all(s['ready'] for s in joined):
            k = min(1.0, self.count / 1.5)
            panel(ui, (W // 2 - 260, 604, 520, 24), PANEL, 220, AMBER)
            ui.fill(AMBER, (W // 2 - 256, 607, int(512 * k), 18))
            glow.fill((90, 60, 20), (W // 2 - 256, 607, int(512 * k), 18))
            text(ui, 'Es geht los ...', (W // 2, 616), 17, AMBER, 'center', bold=True)
        elif joined:
            panel(ui, (W // 2 - 200, 604, 400, 28), PANEL, 205, None)
            text(ui, 'Alle bereit? Dann geht es los.', (W // 2, 618), 18, (190, 200, 225), 'center')
        else:
            panel(ui, (W // 2 - 200, 604, 400, 28), PANEL, 205, None)
            text(ui, 'Esc / B: Zurück zum Hauptmenü', (W // 2, 618), 18, (190, 200, 225), 'center')
        try:
            import settings; sname=settings.season_name(self.season)
        except Exception: sname=self.season
        ui.fill((8,12,26,242),(210,632,860,36)); pygame.draw.rect(ui,(70,120,170),(210,632,860,36),1)
        if self.select_msg:
            text(ui,self.select_msg,(W//2,650),16,(255,200,120),'center',bold=True)
        else:
            text(ui,'Jahreszeit: %s  ·  X / Steuerkreuz ↑↓ wechseln'%sname,(W//2,650),16,(190,230,255),'center',bold=True)
        ui.fill((8,12,26,238),(36,670,W-72,34))
        if self.heat_max > 0:
            lab = 'Q / Y:  Heiligabend-Modus %s' % ('+%d  (Gegner +%d %% Leben)' % (self.heat, self.heat * 15) if self.heat else 'aus')
            r = text(ui, lab, (60, 682), 16, (255, 214, 110) if self.heat else DIM, 'midleft', bold=bool(self.heat))
            for j in range(self.heat):
                _star(ui, r.right + 16 + j * 18, 682, 7, (255, 214, 110))
            text(ui, 'M / Back:  Goldspur %s' % ('an' if self.gold else 'aus'), (W - 60, 682), 16, (255, 214, 110) if self.gold else DIM, 'midright')



class SeasonCutscene:
    """Skippable story animation between floors: seasons/years pass over the neon city."""
    LINES={'winter':('Winter','Schnee auf den Neonlichtern. Die Stadt hält den Atem an.'),
      'spring':('Frühling','Regen wäscht die Straßen blank. Irgendwo wächst etwas Neues.'),
      'summer':('Sommer','Warme Nächte, offene Fenster, Sirenen wie Musik.'),
      'autumn':('Herbst','Nebel frisst die Türme. Die Stadt erinnert sich an alles.')}
    COLORS={'winter':(150,210,255),'spring':(140,255,190),'summer':(255,205,120),'autumn':(255,150,90)}
    def __init__(self,floor_done,season='winter',year=1,solo=False):
        self.floor=floor_done; self.season=season if season in self.LINES else 'winter'; self.year=year; self.solo=solo
        self.age=0.0; self.sky=Skyline(seed=31+floor_done,lit=min(1,.25+.08*floor_done),warm=.35); self.snow=_Snow(90,19)
    def update(self,dt,mgr):
        self.age+=dt; m=mgr.menu()
        if self.age>0.25 and (m.back_p or m.pause_p or m.confirm_p): return 'done'
        return 'done' if self.age>7.0 else None
    def draw(self,frame,glow,ui,t):
        self.sky.draw(frame,glow,t)
        col=self.COLORS[self.season]; name,line=self.LINES[self.season]
        # animated season particles / leaves / rain / heat motes, scaled by graphics option
        try:
            import settings; pm=settings.graphics()['particle_mult']
        except Exception: pm=.7
        n=int(90*pm)
        for i in range(n):
            x=(i*137+int(t*(18+i%5*7)))%W; y=(i*89+int(t*(35+i%7*9)))%H
            if self.season=='winter': frame.fill((230,242,255),(x,y,3,3))
            elif self.season=='autumn': frame.fill((255,140+i%60,50),(x,y,5,3))
            elif self.season=='spring': pygame.draw.line(frame,(130,190,255),(x,y),(x-3,y+12),1)
            elif self.season=='summer': frame.fill((255,214,130),(x,y,3,3))
            glow.fill(_mul(col,.35),(x,y,2,2))
        panel(ui,(190,470,900,150),PANEL,220,col)
        text(ui,'%s · Jahr %d'%(name,self.year),(W//2,515),42,col,'center',bold=True)
        text(ui,line,(W//2,562),22,WHITE,'center')
        who='Du gehst weiter.' if self.solo else 'Die Brüder gehen weiter.'
        text(ui,'Ebene %d geschafft. %s Die Stadt verändert sich.'%(self.floor,who),(W//2,594),18,DIM,'center')
        text(ui,'Enter / A / Esc: Überspringen',(W-24,H-16),16,DIM,'bottomright')

# ================================================================ rest stop (campfire)

def mod_truth(key, player):
    """Wahrheitszeile zur Upgrade-Karte: Wirkung am aktuellen Bruder,
    aus denselben BAL-Zahlen wie actors/game - kein Werbetext.
    Jeder der 20 Mods hat eine Zeile; unbekannt bleibt leer."""
    player = player or {}
    mods = player.get('mods') or []
    bal = data.BAL
    def num(v):
        return float(v) if isinstance(v, (int, float)) and not isinstance(v, bool) else None
    def de(v, stellen=1):
        return ('%.*f' % (stellen, v)).replace('.', ',')
    hp, mx = num(player.get('hp')), num(player.get('maxhp'))
    cls = data.CLASSES.get(player.get('cls') or '', {})
    if key not in data.MODS:
        return ''
    if key == 'hp' and hp is not None and mx:
        add = bal['hp_mod']
        return 'Jetzt %d/%d \u2192 %d/%d Leben' % (round(hp), round(mx), round(min(mx + add, hp + add)), round(mx + add))
    if key == 'shield':
        cur = num(player.get('shield')) or 0.0
        gain = max(0.0, bal['shield_pool'] - cur)
        if gain:
            return 'Sofort +%d Schild (auf %d) \u00b7 nach %d s Ruhe +%s/s' % (
                round(gain), round(cur + gain), bal['shield_delay'],
                de(bal['shield_rate']))
        return 'Schild %d bleibt \u00b7 laedt bis %d nach (+%s/s)' % (
            round(cur), bal['shield_pool'], de(bal['shield_rate']))
    if key == 'second' and mx:
        return '1\u00d7 je Ebene: statt Boden %d Leben + %s s unverwundbar' % (
            round(mx * bal['second_frac']), de(bal['second_invuln_s']))
    if key == 'armor':
        if player.get('cls') == 'tank' or 'brother' in mods:
            return 'Erlittener Schaden \u00d70,80 \u00b7 zusammen h\u00f6chstens -%d%%' % round(bal['dr_cap'] * 100)
        return 'Erlittener Schaden \u00d70,80'
    if key == 'cool' and cls.get('cd'):
        cd = float(cls['cd'])
        return 'F\u00e4higkeit %s s \u2192 %s s Wartezeit' % (de(cd), de(cd / bal['cool_cdr']))
    if key == 'dodge':
        cd = 0.9 * (0.6 if player.get('cls') == 'runner' else 1.0)
        return 'Rolle %s s \u2192 %s s \u00b7 wehrt Kugeln ab' % (de(cd, 2), de(cd * bal['dodge_cd_mult'], 2))
    if key == 'melee':
        return '+40% Schaden \u00b7 +30% Reichweite'
    if key == 'ammo':
        return '20% Sch\u00fcsse gratis \u00b7 Munition +50%'
    if key == 'crit':
        return '20%% \u00d72 Schaden \u00b7 Gesamtbonus h\u00f6chstens \u00d7%s' % de(bal['dmg_cap'])
    if key == 'vamp':
        return '%d LP je Nahkampf-Kill, h\u00f6chstens alle %d s' % (bal['vamp_heal'], bal['killheal_cd'])
    if key == 'regen':
        return 'Nach %d s ohne Treffer: +%s LP/s bis %d%%' % (
            bal['regen_delay'], de(bal['regen_rate']), round(bal['regen_cap'] * 100))
    if key == 'boom':
        return 'Radius +35%% \u00b7 Kill: 20%% Explosion (%d Schaden)' % bal['boom_kill_dmg']
    if key == 'frost':
        return 'Direkte Treffer: %s s auf %d%% Tempo \u00b7 10%% Einfrieren %d s' % (
            de(bal['frost_slow_s']), round(bal['frost_slow_mult'] * 100),
            bal['frost_freeze_s'])
    if key == 'magnet':
        return 'Credits aus %d statt %d px \u00b7 +25%%, Rest-Cent bleibt' % (
            bal['magnet_range'], bal['credit_range'])
    if key == 'brother':
        return 'Bruder unter %d px: +20%% Schaden, -15%% Schaden' % bal['brother_range']
    if key == 'drone':
        return '%d Schaden alle %s s \u00b7 Ziel bis %d px, Sichtlinie' % (
            bal['drone_dmg'], de(bal['drone_cd'], 2), bal['drone_range'])
    if key == 'thorns':
        return 'Nahkampf-Angreifer bekommt %d Schock' % bal['thorns_dmg']
    if key == 'ricochet':
        return 'Normale/Schlaf-/Frostkugeln: 1 Abpraller'
    if key == 'berserk' and mx:
        return 'Aktiv unter %d Leben: +50%% Schaden, +20%% Tempo' % round(mx * bal['berserk_frac'])
    if key == 'speed' and cls.get('speed'):
        return 'Tempo %d \u2192 %d' % (cls['speed'], round(cls['speed'] * bal['speed_mult']))
    # hp/second/berserk ohne Lebenswerte, cool/speed ohne Klasse:
    # ehrlich die Mod-Beschreibung statt einer erfundenen Zahl.
    return data.MODS[key]['desc']



class RestScreen:
    GROUND_Y = 470

    def __init__(self, floor_done, players, dialogue, offers, stats, season='winter', entscheidung=None):
        self.floor = int(floor_done or 0); self.season=season if season in ('winter','spring','summer','autumn') else 'winter'
        self.players = list(players or [])
        self.dialogue = [(d[0], str(d[1])) for d in (dialogue or [])]
        self.offers = [[k for k in (o or []) if k in data.MODS] for o in (offers or [])]
        while len(self.offers) < len(self.players):
            self.offers.append([])
        self.stats = dict(stats or {})
        self.sky = Skyline(seed=11 + self.floor, lit=min(1.0, 0.06 + 0.1 * self.floor), warm=min(0.5, 0.2 + 0.03 * self.floor))
        self.snow = _Snow(110, 9)
        self.entscheidung = entscheidung; self.votes = [None] * len(self.players); self.vote_cur = [0] * len(self.players)
        self.phase = 'talk' if self.dialogue else ('entscheidung' if entscheidung else 'choose')
        self.di, self.dchars, self.dwait = 0, 0.0, 0.0
        n = len(self.players)
        self.cur = [min(1, max(0, len(self.offers[i]) - 1)) for i in range(n)]
        self.chosen = [None] * n
        self.lock = 0.4
        self.out_t = 0.0
        self.age = 0.0
        self.cls = {'big': 'runner', 'small': 'runner'}
        for p in self.players:
            if p.get('brother') in self.cls:
                self.cls[p['brother']] = p.get('cls', 'runner')
        if n == 1:
            b = self.players[0].get('brother', 'big')
            self.cls['small' if b == 'big' else 'big'] = 'medic' if self.cls[b] != 'medic' else 'runner'
        g = _vgrad(W, H - self.GROUND_Y, [(0, (40, 48, 82)), (0.4, (28, 34, 60)), (1, (14, 17, 32))])
        rr = random.Random(21)
        for _ in range(26):
            c = rr.randint(4, 12)
            pygame.draw.ellipse(g, (44 + c, 52 + c, 86 + c), (rr.randint(-60, W), rr.randint(26, 230), rr.randint(120, 320), rr.randint(8, 22)))
        for _ in range(420):
            c = rr.randint(70, 150)
            g.set_at((rr.randint(0, W - 1), rr.randint(22, H - self.GROUND_Y - 1)), (c, c + 8, min(255, c + 40)))
        g.fill((9, 11, 22), (0, 0, W, 20))
        g.fill((176, 192, 224), (0, 0, W, 5))
        g.fill((232, 240, 255), (0, 0, W, 2))
        for xx in range(0, W, 160):
            g.fill((20, 23, 40), (xx, 5, 3, 15))
        self.ground = g
        self.pool = [_radial((820, 250), _mul((120, 62, 20), k)) for k in (0.72, 0.86, 1.0)]
        self.halo = [_radial((560, 560), _mul((150, 80, 26), k), 2.2) for k in (0.72, 0.86, 1.0)]
        self.tree_halo = _radial((300, 300), (60, 42, 16), 2.0)

    # ---------------------------------------------------------- logic
    def _result(self):
        return {'choices': list(self.chosen), 'entscheidung': self.entscheidung, 'votes': list(self.votes)}

    def update(self, dt, mgr):
        self.age += dt
        m = mgr.menu()
        if self.age < 0.15:
            return None
        if self.phase == 'talk':
            txt = self.dialogue[self.di][1]
            if m.back_p or m.pause_p:
                self.phase = 'entscheidung' if self.entscheidung else 'choose'
            elif self.dchars < len(txt):
                before = int(self.dchars)
                self.dchars = len(txt) if m.confirm_p else min(len(txt), self.dchars + 34 * dt)
                if int(self.dchars) // 4 != before // 4:
                    _sfx('speech_blip')
            else:
                self.dwait += dt
                if m.confirm_p or self.dwait > 3.0:
                    self.di += 1
                    self.dchars = self.dwait = 0.0
                    if self.di >= len(self.dialogue):
                        self.phase = 'entscheidung' if self.entscheidung else 'choose'
        elif self.phase == 'entscheidung':
            devs = list(mgr.devices); pending = False
            for i, p in enumerate(self.players):
                inp = mgr.get(p.get('dev')) if p.get('dev') in devs else m
                if self.votes[i] is None:
                    if inp.left_p or inp.right_p or inp.up_p or inp.down_p:
                        self.vote_cur[i] = 1 - self.vote_cur[i]; _sfx('ui_move')
                    if inp.confirm_p:
                        self.votes[i] = self.vote_cur[i]; _sfx('powerup')
                    else: pending = True
                elif inp.back_p:
                    self.votes[i] = None; pending = True; _sfx('ui_back')
            if not pending: self.phase = 'choose'
        elif self.phase == 'choose':
            self.lock = max(0.0, self.lock - dt)
            devs = list(mgr.devices)
            pending = False
            for i, p in enumerate(self.players):
                offers = self.offers[i]
                if not offers:
                    continue
                inp = mgr.get(p.get('dev')) if p.get('dev') in devs else m
                if self.chosen[i] is None:
                    if inp.left_p or inp.up_p:
                        self.cur[i] = (self.cur[i] - 1) % len(offers)
                        _sfx('ui_move')
                    if inp.right_p or inp.down_p:
                        self.cur[i] = (self.cur[i] + 1) % len(offers)
                        _sfx('ui_move')
                    if inp.confirm_p and self.lock <= 0:
                        self.chosen[i] = offers[self.cur[i]]
                        _sfx('powerup')
                    else:
                        pending = True
                elif inp.back_p:
                    self.chosen[i] = None
                    pending = True
                    _sfx('ui_back')
            if not pending:
                self.phase = 'out'
        else:
            self.out_t += dt
            if self.out_t >= 1.6:
                return self._result()
        return None

    # ---------------------------------------------------------- drawing
    def _scene(self, frame, glow, t):
        gy = self.GROUND_Y
        self.sky.draw(frame, glow, t, yoff=-150, fg=False)
        frame.blit(self.ground, (0, gy))
        glow.fill((0, 0, 0), (0, gy, W, H - gy))
        fl = 0.5 + 0.25 * math.sin(t * 11.0) * math.sin(t * 7.3) + 0.25 * math.sin(t * 3.1)
        vi = max(0, min(2, int(fl * 3)))
        fx, base = 640, 618
        frame.blit(self.pool[vi], (fx - 410, base - 135), special_flags=pygame.BLEND_RGB_ADD)
        # tree only in winter; other seasons keep the fire, not Christmas
        tree = _prop('xmas_tree') if self.season=='winter' else None
        ts = _scaled(tree, (tree.get_width() * 2, tree.get_height() * 2)) if tree else pygame.Surface((2,2),pygame.SRCALPHA)
        tx, tb = 960, 604
        frame.blit(ts, (tx - ts.get_width() // 2, tb - ts.get_height()))
        glow.blit(self.tree_halo, (tx - 150, tb - ts.get_height() // 2 - 150), special_flags=pygame.BLEND_RGB_ADD)
        rr = random.Random(5)
        th = ts.get_height()
        for k in range(12 if tree else 0):
            yy = rr.uniform(0.15, 0.85)
            hw = yy * ts.get_width() * 0.36
            c = _NEONS[k % len(_NEONS)]
            b = 0.45 + 0.55 * (0.5 + 0.5 * math.sin(t * (1.5 + k * 0.37) + k))
            px, py = int(tx + rr.uniform(-hw, hw)), int(tb - th + yy * th)
            glow.fill(_mul(c, b), (px - 2, py - 2, 5, 5))
            frame.fill(_mul(c, 0.5 + 0.5 * b), (px - 1, py - 1, 3, 3))
        # brothers
        _bros=[(self.players[0].get('brother','big'),640,'right')] if len(self.players)==1 else [('big',540,'right'),('small',742,'left')]
        for bro, bx, facing in _bros:
            hs = _hero(bro, self.cls.get(bro, 'runner'), facing, 0)
            sc = _scaled(hs, (hs.get_width() * 2, hs.get_height() * 2))
            bob = int(math.sin(t * 1.6 + (0 if bro == 'big' else 1.7)) * 1.5)
            frame.blit(sc, (bx - sc.get_width() // 2, 620 - sc.get_height() + bob))
        # barrel + fire
        barrel = _prop('fire_barrel')
        bs = _scaled(barrel, (barrel.get_width() * 2, barrel.get_height() * 2))
        frame.blit(bs, (fx - bs.get_width() // 2, base - bs.get_height()))
        ftop = base - bs.get_height() + 26
        for k in range(6):
            ph = t * (7 + k * 1.3) + k * 2.1
            hgt = 16 + 14 * (0.5 + 0.5 * math.sin(ph)) + 5 * math.sin(ph * 2.3)
            ox = (k - 2.5) * 5 + math.sin(ph * 0.7) * 2
            c = ((255, 110, 30), (255, 170, 50), (255, 225, 120))[k % 3]
            pts = [(fx + ox - 5, ftop), (fx + ox + 5, ftop), (fx + ox + math.sin(ph * 1.7) * 4, ftop - hgt)]
            pygame.draw.polygon(frame, c, pts)
            pygame.draw.polygon(glow, _mul(c, 0.7), pts)
        for k in range(9):
            ph = (t * 0.45 + k / 9.0) % 1.0
            sx = fx + math.sin(k * 12.9 + t * 1.7) * (6 + 30 * ph)
            sy = ftop - 20 - ph * 170
            c = _mul((255, 190, 90), 1.0 - ph)
            frame.fill(c, (int(sx), int(sy), 2, 2))
            glow.fill(c, (int(sx) - 1, int(sy) - 1, 3, 3))
        glow.blit(self.halo[vi], (fx - 280, ftop - 290), special_flags=pygame.BLEND_RGB_ADD)
        if self.season=='winter': self.snow.draw(frame, t)

    def _bubble(self, ui, t):
        spk, txt = self.dialogue[self.di]
        big = spk == 'big'
        col = AMBER if big else CYAN
        lines = _wrap(txt, 21, 400)
        f = font(21)
        bw = max(120, max(f.size(l)[0] for l in lines) + 34)
        bh = 34 + len(lines) * 28 + 10
        hx = 640 if len(self.players)==1 else (540 if big else 742)
        bx = max(20, min(W - bw - 20, hx - bw // 2 + (-70 if big else 70)))
        by = 470 - bh
        panel(ui, (bx, by, bw, bh), (12, 14, 26), 235, col)
        pygame.draw.polygon(ui, (12, 14, 26, 235), [(hx - 9, by + bh - 1), (hx + 9, by + bh - 1), (hx, by + bh + 13)])
        pygame.draw.lines(ui, col, False, [(hx - 9, by + bh - 1), (hx, by + bh + 13), (hx + 9, by + bh - 1)], 1)
        text(ui, data.BROTHERS.get(spk, {}).get('name', str(spk)), (bx + 16, by + 8), 16, col, bold=True)
        _draw_typed(ui, lines, self.dchars, bx + 16, by + 32, 21, WHITE, 28)

    def _cards(self, ui, glow, t):
        n = len(self.players)
        for i, p in enumerate(self.players):
            offers = self.offers[i]
            if n == 1:
                ax, aw, cw, gap = W // 2 - 430, 860, 270, 25
            else:
                ax, aw, cw, gap = (24 if i == 0 else 656), 600, 190, 15
            pcol = tuple(p.get('color') or (CYAN, MAGENTA)[i % 2])[:3]
            nm = p.get('name') or data.BROTHERS.get(p.get('brother'), {}).get('name', 'Spieler %d' % (i + 1))
            done = self.chosen[i] is not None
            ui.fill((8,12,26,235),(ax+70,100,aw-140,32)); pygame.draw.rect(ui,pcol,(ax+70,100,aw-140,32),1)
            text(ui, '%s - %s' % (nm, 'Upgrade gewählt' if done else 'wähle ein Cyber-Upgrade'), (ax + aw // 2, 116), 19,
                 GREEN if done else pcol, 'center', bold=True)
            for j, key in enumerate(offers):
                mod = data.MODS[key]
                mc = tuple(mod.get('color', CYAN))
                cx, cy, ch = ax + j * (cw + gap), 136-(10 if j==self.cur[i] and not done else 0), 204
                sel = j == self.cur[i]
                picked = self.chosen[i] == key
                faded = done and not picked
                ui.fill((0,0,0,120),(cx+6,cy+10,cw,ch))
                panel(ui, (cx, cy, cw, ch), (14, 18, 34) if not sel else (22, 28, 50), 170 if faded else 246,
                      GREEN if picked else mc if sel else (70, 80, 110))
                ic = _tinted(_icon('mod'), mc, 1.5)
                ui.blit(_dimmed(ic, 90) if faded else ic, (cx + cw // 2 - ic.get_width() // 2, cy + 10))
                ly = cy + 58
                for ln in _wrap(mod['name'], 17, cw - 16, True)[:2]:
                    text(ui, ln, (cx + cw // 2, ly), 17, _mul(mc, 0.5) if faded else mc, 'midtop', bold=True)
                    ly += 21
                ly += 4
                _truth = mod_truth(key, p)
                _dl = _wrap(mod['desc'], 15, cw - 20); _df = 15
                if len(_dl) > (4 if _truth else 5):
                    _df = 13; _dl = _wrap(mod['desc'], _df, cw - 20)[:(5 if _truth else 6)]
                for ln in _dl:
                    text(ui, ln, (cx + cw // 2, ly), _df, (110, 116, 140) if faded else (215, 222, 242), 'midtop')
                    ly += 18 if _df == 15 else 15
                if _truth:
                    pygame.draw.line(ui, (70, 80, 110), (cx + 12, cy + ch - 40), (cx + cw - 12, cy + ch - 40), 1)
                    for _ti, _tl in enumerate(_wrap(_truth, 13, cw - 16, True)[:2]):
                        text(ui, _tl, (cx + cw // 2, cy + ch - 36 + _ti * 16), 13,
                             (110, 116, 140) if faded else AMBER, 'midtop', bold=True)
                if picked:
                    text(ui, 'GEWÄHLT', (cx + cw // 2, cy + ch + 4), 16, GREEN, 'midtop', bold=True)
                    pygame.draw.rect(glow, (30, 120, 60), (cx, cy, cw, ch), 2)
                elif sel and not done:
                    k = 0.5 + 0.5 * math.sin(t * 6)
                    pygame.draw.rect(ui, pcol, (cx - 3, cy - 3, cw + 6, ch + 6), 2)
                    pygame.draw.rect(glow, _mul(pcol, 0.3 + 0.3 * k), (cx - 3, cy - 3, cw + 6, ch + 6), 2)
                    my = cy + ch + 8 + int(3 * k)
                    pygame.draw.polygon(ui, pcol, [(cx + cw // 2 - 9, my + 10), (cx + cw // 2 + 9, my + 10), (cx + cw // 2, my)])
            if not offers:
                text(ui, 'Kein Upgrade verfügbar', (ax + aw // 2, 220), 18, DIM, 'center')

    def draw(self, frame, glow, ui, t):
        self._scene(frame, glow, t)
        for bro, bx in ([(self.players[0].get('brother','big'),640)] if len(self.players)==1 else [('big',540),('small',742)]):
            text(ui, data.BROTHERS.get(bro, {}).get('name', bro), (bx, 628), 15, (170, 176, 200), 'midtop')
        if self.phase == 'talk':
            text(ui, 'Ebene %d geschafft' % self.floor, (W // 2, 40), 30, AMBER, 'center', bold=True)
            text(ui, 'Ein Moment am Feuer.', (W // 2, 74), 17, (200, 190, 170), 'center')
            if self.di < len(self.dialogue):
                self._bubble(ui, t)
            text(ui, 'Enter / A: Weiter     Esc / B: Überspringen', (W - 24, H - 16), 16, DIM, 'bottomright'); _letterbox(ui,0.72)
        else:
            text(ui, 'Ebene %d geschafft' % self.floor, (W // 2, 36), 38, AMBER, 'center', bold=True)
            _glow_text(glow, 'Ebene %d geschafft' % self.floor, (W // 2 - 1, 35), 38, AMBER, 0.4)
            if self.stats:
                text(ui, '     '.join('%s: %s' % (k, v) for k, v in self.stats.items()), (W // 2, 80), 19, (220, 226, 245), 'center')
            if self.phase == 'entscheidung' and self.entscheidung:
                e = self.entscheidung
                text(ui, 'Entscheidung der Brüder', (W // 2, 118), 26, AMBER, 'center', bold=True)
                for j, ln in enumerate(_wrap(e['frage'], 21, 900)):
                    text(ui, ln, (W // 2, 154 + j * 28), 21, WHITE, 'center')
                _dir = _lazy('direktor')
                _prev = []
                if _dir is not None:
                    try:
                        _prev = _dir.choice_preview(e, credits=self.stats.get('Credits'), players=self.players)
                    except Exception:
                        _prev = []
                for j, key in enumerate(('a', 'b')):
                    x = W // 2 - 430 + j * 450
                    sel = any(self.votes[i] is None and self.vote_cur[i] == j for i in range(len(self.players)))
                    panel(ui, (x, 214, 410, 186), (22, 28, 50) if sel else (14, 18, 34), 246, AMBER if sel else (70, 80, 110))
                    for k, ln in enumerate(_wrap(e[key], 19, 380, True)[:2]):
                        text(ui, ln, (x + 205, 234 + k * 24), 19, WHITE, 'center', bold=True)
                    for k, ln in enumerate(_wrap(e['d' + key], 15, 380)[:2]):
                        text(ui, ln, (x + 205, 286 + k * 19), 15, DIM, 'center')
                    if j < len(_prev):
                        for k, ln in enumerate(_wrap(_prev[j].get('immediate', ''), 14, 380, True)[:2]):
                            text(ui, ln, (x + 205, 330 + k * 18), 14, AMBER, 'center', bold=True)
                        for k, ln in enumerate(_wrap(_prev[j].get('longterm', ''), 13, 380)[:2]):
                            text(ui, ln, (x + 205, 368 + k * 16), 13, (170, 220, 200), 'center')
                for i, p in enumerate(self.players):
                    nm = p.get('name') or data.BROTHERS.get(p.get('brother'), {}).get('name', 'Spieler')
                    text(ui, '%s: %s' % (nm, 'gewählt' if self.votes[i] is not None else 'Links/Rechts + Enter/A'), (W // 2, 412 + i * 24), 16, CYAN if i == 0 else MAGENTA, 'center')
                _rule = _dir.choice_vote_rule(len(self.players)) if _dir is not None else ''
                if _rule:
                    panel(ui, (W // 2 - 450, 458, 900, 30), (8, 12, 26), 235, (70, 80, 110))
                    text(ui, _rule, (W // 2, 473), 15, WHITE, 'center')
                text(ui, 'Zurück / B: Stimme ändern', (W - 24, H - 16), 16, DIM, 'bottomright')
            elif self.phase == 'choose':
                self._cards(ui, glow, t)
                text(ui, 'Links / Rechts: Auswahl     Enter / A: Nehmen', (W - 24, H - 16), 16, DIM, 'bottomright')
            else:
                a = int(255 * min(1.0, self.out_t / 0.5))
                s = _render('Weiter in die Nacht ...', 44, WHITE, True)
                _blit_a(ui, s, (W // 2 - s.get_width() // 2, 220), a)
                fade = _panel_surf(W, H, (0, 0, 0), 255, None)
                _blit_a(ui, fade, (0, 0), int(200 * max(0.0, (self.out_t - 0.9) / 0.7)))


# ================================================================ pause
class PauseMenu:
    # Alle Einstellungen bleiben ueber ihre globale Zeilennummer adressierbar;
    # die Kategorien sind nur die lesbare Ansicht darauf. So kann keine
    # Einstellung beim Sortieren verloren gehen oder doppelt auftauchen.
    OPT_CATEGORIES = (
        ('Bild & Split', (0, 1, 2, 3, 4, 5, 25, 51)),
        ('Grafik', (6, 7, 8, 9, 10, 11, 12, 13, 14, 16, 17)),
        ('Welt', (15, 18, 19, 46, 47, 48, 50)),
        ('Ton', (20, 21, 22, 44)),
        ('Steuerung', (23, 24, 45, 49, 26, 27, 28, 29, 30, 31, 32, 33)),
        ('Tasten', (34, 35, 36, 37, 38, 39, 40, 41, 42, 43)),
    )
    # Zeilen 26..42 = KEY_ACTIONS in Reihenfolge, 43 = Belegung zuruecksetzen.
    BIND_ROW0 = 26
    RESET_ROW = 43
    OPT_HELP = {
        0: 'Kamera näher oder weiter. Im Spiel geht das auch mit + und −.',
        1: 'Dynamisch teilt das Bild nur bei Abstand, sonst bleibt eine gemeinsame Kamera.',
        2: 'Wer links sitzt: HUD-Seite und Bildhälfte im Split folgen dieser Wahl.',
        3: 'Wie ruhig das Bild beim Teilen und Zusammenführen überblendet.',
        4: 'Im Split etwas weiter herauszoomen, damit beide mehr Umgebung sehen.',
        5: 'Größeres Fadenkreuz, wenn das normale im Neon untergeht.',
        6: 'Zeigt erst genau, welche zehn Werte das Preset ändert. Abbrechen ist vorausgewählt; Komfort, Ton und Steuerung bleiben.',
        7: 'Stärke der Lichtquellen und ihrer Höfe.',
        8: 'Schatten unter Figuren, Props und Gebäuden.',
        9: 'Schnee, Regen, Funken und andere Partikel. Niedrig hilft schwachen PCs.',
        10: 'Neon-Glühen und Spiegelungen auf nassem Boden.',
        11: 'Nur das Bild wird weiter oder enger; Gegner und Regeln ändern sich nicht.',
        12: 'Bloom, Vignette und Farb-Look über dem fertigen Bild.',
        13: 'Nebel, Wetterstimmung und atmosphärische Schichten.',
        14: 'Intern kleiner rendern und hochskalieren: schneller, aber weicher.',
        15: 'Dynamisch lässt ein Jahr vergehen; fest gilt ab der nächsten Ebene.',
        16: 'Wie stark Gebäude und Figuren räumlich aus der Draufsicht treten.',
        17: 'Vorberechnete Lichtpools unter Laternen, Neon und festen Orten.',
        18: 'Aus ist ehrlich aus: kein Wackeln und kein Kamera-Kick.',
        19: 'Aus entfernt Vollbild-Blitze; Warnungen bleiben schwach sichtbar.',
        20: 'Gesamtpegel. 0 % ist ehrlich stumm, kein Sprung zurück auf laut.',
        21: 'Musikpegel zusätzlich zum Gesamtpegel.',
        22: 'Effekte und Stadtgeräusche zusätzlich zum Gesamtpegel.',
        23: 'Nur Pad und zweite Tastatur. Aus heißt ehrlich keine Zielhilfe.',
        24: 'Größer schluckt Stick-Drift, kleiner reagiert früher.',
        25: '60 ist der Standard. Höher nur mit passendem Monitor und genug PC-Leistung; F3 zeigt die echte Rate.',
        43: 'Zeigt erst genau, welche eigenen Tasten auf WASD-Standard zurückgehen. Abbrechen ist vorausgewählt.',
        44: 'Wichtige Geräusche als Text mit Richtung, auch bei stumm. Aus ist das bisherige Bild.',
        45: 'Controller-Vibration. Aus ist ehrlich aus, Normal wie bisher.',
        46: 'Normal ist das bisherige Spiel. Sanft/Stark: weniger Schaden von Gegnern, schneller aufhelfen, mehr Leben beim Aufstehen.',
        47: 'Raute feindlich · Doppelraute Elite/Gefahr · Haken verbündet · Quadrat neutral · Punkt Zivil.',
        48: 'Normal ist das bisherige Bild. Groß/Sehr groß macht kleine HUD- und Menüschrift lesbarer, Titel wachsen nur gedämpft.',
        49: 'Halten ist bisher. Tippen: einmal drücken startet Aufhelfen/Hacken, erneut drücken bricht ab; Weggehen bricht auch ab.',
        50: 'Normal ist bisher. Durchsichtig/Minimal macht nur Panel-Hintergründe leichter; Text, Balken, Boss und Warnungen bleiben lesbar.',
        51: 'Draufsicht bis Fernsicht: Die Welt neigt sich leicht in 3D, Fassaden wachsen. Im Spiel: mittlere Maustaste + hoch/runter oder Bild hoch/runter, Pos1 = Normal.',
    }
    for _i, (_a, _lab, _d) in enumerate(KEY_ACTIONS):
        OPT_HELP[BIND_ROW0 + _i] = 'Enter/Klick, dann Taste drücken. Esc bricht ab; belegte Taste wird getauscht.'

    def __init__(self, game=None):
        self.game = game
        self.menu = _Menu(['Weiter', 'Optionen', 'Steuerung', 'Ebene neu starten', 'Zum Hauptmenü'])
        self.confirm = _Menu(['Ebene wirklich neu starten', 'Abbrechen'])
        self.confirm.sel = 1        # sichere Vorauswahl: Abbrechen
        self.confirm_menu = _Menu(['Zum Hauptmenü verlassen', 'Abbrechen'])
        self.confirm_menu.sel = 1   # sichere Vorauswahl: Abbrechen
        self.confirm_reset_keys = _Menu(['Abbrechen', 'Alle Tasten zurücksetzen'])
        self.confirm_reset_keys.sel = 0   # sichere Vorauswahl: Abbrechen
        self.reset_keys_preview = None
        self.confirm_graphics = _Menu(['Abbrechen', 'Preset übernehmen'])
        self.confirm_graphics.sel = 0     # sichere Vorauswahl: Abbrechen
        self.graphics_preview = None
        self.opt_msg = ''
        self.opt_msg_row = None
        self.leave_target = 'menu'  # 'menu' oder 'quit' (Fenster schliessen)
        self.opt = _Menu(['']*52+['Zurück'])
        self.bind_row = None      # Zeile, die gerade auf eine Taste wartet
        self.bind_msg = ''
        self.n_opt = len(self.opt.entries) - 1          # rows that change a setting; the last row is 'Zurück'
        self.opt_cat = 0
        self.opt_tab_focus = False
        self.opt_tab_rects = []
        self.opt_rects = []
        self.state = 'menu'
        self.first = True
        self._opt_labels()

    def open_leave(self, target='menu'):
        # Verlassen ist nie ein stiller Klick: erst der Dialog mit den
        # exakten Folgen (meta.quit_preview), Abbrechen vorausgewaehlt.
        self.leave_target = 'quit' if target == 'quit' else 'menu'
        self.confirm_menu.entries[0] = ('Spiel beenden' if self.leave_target == 'quit'
                                        else 'Zum Hauptmenü verlassen')
        self.confirm_menu.sel = 1
        self.state = 'confirm_menu'
        return None

    def _visible_opt_rows(self):
        return self.OPT_CATEGORIES[self.opt_cat][1]

    def _set_opt_category(self, index, focus_tabs=False):
        self.opt_cat = int(index) % len(self.OPT_CATEGORIES)
        self.opt_tab_focus = bool(focus_tabs)
        self.opt.sel = self._visible_opt_rows()[0]
        self._opt_labels()
        _sfx('ui_move')

    def _opt_labels(self):
        e = self.opt.entries
        try:
            import settings
            B = data.BROTHERS
            big, small = B['big']['name'], B['small']['name']
            e[0] = 'Zoom:  %.2f×' % settings.get('zoom')
            e[1] = 'Bildschirm:  %s' % settings.screen_name()
            e[2] = 'Sitzplatz:  %s links · %s rechts' % ((small, big) if settings.get('seat') == 'small' else (big, small))
            e[3] = 'Übergang:  %s' % {k: n for k, n, _ in settings.BLENDS}.get(settings.get('blend'), 'Normal')
            e[4] = 'Zoom im Split:  %s' % dict(settings.SPLITZOOMS).get(settings.get('splitzoom'), 'Eine Stufe weiter')
            e[5] = 'Fadenkreuz:  %s' % dict(settings.CROSSES).get(settings.get('cross'), 'Normal')
            e[6]='Grafik-Preset:  %s'%settings.graphics_name()
            for i,(key,lab) in enumerate((('gfx_light','Licht'),('gfx_shadow','Schatten'),('gfx_particles','Partikel/Wetter'),('gfx_neon','Neon/Reflexionen'),('gfx_view','Sichtdistanz (nur Bild)'),('gfx_post','Nachbearbeitung'),('gfx_atmosphere','Atmosphäre'))):
                e[7+i]='%s:  %s'%(lab,settings.GFX_LEVELS[int(settings.get(key,2))])
            e[14]='Render-Skalierung:  %d%%'%int(float(settings.get('gfx_scale',1))*100)
            e[15]='Jahreszeit (ab nächster Ebene):  %s'%settings.season_name()
            e[16]='2.5D-Tiefe:  %s'%settings.GFX_LEVELS[int(settings.get('gfx_depth',3))]
            e[17]='Pre-baked Licht:  %s'%settings.GFX_LEVELS[int(settings.get('gfx_prebaked',3))]
            e[18]='Bildschirmwackeln:  %s'%settings.COMFORT_LEVELS[int(settings.get('shake_level',2))]
            e[19]='Blitze:  %s'%settings.COMFORT_LEVELS[int(settings.get('flash_level',2))]
            e[20]='Gesamtlautstärke:  %d%%'%(int(settings.get('vol_master',10))*10)
            e[21]='Musik:  %d%%'%(int(settings.get('vol_music',10))*10)
            e[22]='Effekte:  %d%%'%(int(settings.get('vol_sfx',10))*10)
            e[23]='Zielhilfe (Pad/Tastatur 2):  %s'%settings.AIM_LEVELS[int(settings.get('aim_level',2))]
            e[24]='Stick-Deadzone:  %s'%settings.DEADZONE_LEVELS[int(settings.get('deadzone_level',1))]
            e[25]='Bildrate:  %d FPS'%settings.frame_cap()
            _binds = keybinds()
            for _i, (_a, _lab, _d) in enumerate(KEY_ACTIONS):
                _row = self.BIND_ROW0 + _i
                e[_row] = '%s:  %s' % (_lab, 'Taste drücken … (Esc bricht ab)'
                                       if self.bind_row == _row else key_label(_binds[_a]))
            _own = keybind_reset_preview()['count']
            e[self.RESET_ROW] = ('Tastenbelegung:  Zurücksetzen · %d eigene' % _own
                                 if _own else 'Tastenbelegung:  Standard')
            e[44]='Geräusch-Hinweise:  %s'%settings.CAPTION_LEVELS[int(settings.get('caption_level',0))]
            e[45]='Vibration:  %s'%settings.RUMBLE_LEVELS[int(settings.get('rumble_level',2))]
            e[46]='Unterstützung:  %s'%settings.ASSIST_LEVELS[int(settings.get('assist_level',0))]
            e[47]='Feindzeichen:  %s'%settings.MARKER_LEVELS[int(settings.get('marker_level',1))]
            e[48]='Textgröße:  %s'%settings.TEXT_LEVELS[int(settings.get('text_level',0))]
            e[49]='Interaktion:  %s'%settings.HOLD_LEVELS[int(settings.get('hold_level',0))]
            e[50]='HUD-Deckkraft:  %s'%settings.HUD_LEVELS[int(settings.get('hud_level',0))]
            import tilt as _tilt_ui
            e[51]='Kamera-Neigung:  %s'%_tilt_ui.tilt_name(settings.get('cam_tilt'))
        except Exception:
            e[0:52]=['Zoom','Bildschirm','Sitzplatz','Übergang','Zoom im Split','Fadenkreuz','Grafik-Preset','Licht','Schatten','Partikel','Neon','Sichtdistanz (nur Bild)','Nachbearbeitung','Atmosphäre','Render-Skalierung','Jahreszeit','2.5D-Tiefe','Vorberechnetes Licht','Bildschirmwackeln','Blitze','Gesamtlautstärke','Musik','Effekte','Zielhilfe','Stick-Deadzone','Bildrate']+[lab for _a, lab, _d in KEY_ACTIONS]+['Tastenbelegung zurücksetzen','Geräusch-Hinweise','Vibration','Unterstützung','Feindzeichen','Textgröße','Interaktion','HUD-Deckkraft','Kamera-Neigung']

    def _opt_change(self, row, d):
        self._opt_labels()
        before = self.opt.entries[row] if 0 <= row < len(self.opt.entries) else ''
        ok = True
        handled = False       # Dialog/Taste/Reset meldet selbst
        try:
            import settings
            if row == 0:
                z = settings.get('zoom')
                ok = settings.set('zoom', settings.zoom_step(z, d if d else 0))
            elif row == 1:
                _, ok = settings.cycle_ok('screen', [k for k, _ in settings.SCREENS], d)
            elif row == 2:
                _, ok = settings.cycle_ok('seat', settings.SEATS, d)
            elif row == 3:
                _, ok = settings.cycle_ok('blend', [k for k, _, _ in settings.BLENDS], d)
            elif row == 4:
                _, ok = settings.cycle_ok('splitzoom', [k for k, _ in settings.SPLITZOOMS], d)
            elif row == 5:
                _, ok = settings.cycle_ok('cross', [k for k, _ in settings.CROSSES], d)
            elif row == 6:
                # Nie still ueberschreiben: ein Preset ersetzt zehn
                # eigene Werte auf einmal, also erst exakte Vorschau,
                # Abbrechen vorausgewaehlt. Aus 'Eigene' geht links
                # runter und rechts rauf (graphics_preset_candidate).
                handled = True
                self.graphics_preview = settings.graphics_preset_preview(
                    settings.graphics_preset_candidate(d))
                self.opt_msg_row = row
                if not self.graphics_preview['ok']:
                    self.opt_msg = 'Unbekanntes Preset, nichts geändert.'
                elif (self.graphics_preview['count'] == 0
                      and not self.graphics_preview['label_change']):
                    self.opt_msg = 'Bereits %s, nichts geändert.' % settings.graphics_name()
                else:
                    self.opt_msg = ''
                    self.confirm_graphics.sel = 0
                    self.state = 'confirm_graphics'
            elif 7 <= row <= 13:
                key=('gfx_light','gfx_shadow','gfx_particles','gfx_neon','gfx_view','gfx_post','gfx_atmosphere')[row-7]
                ok = settings.set_graphics_option(key,(int(settings.get(key,2))+d)%4)
            elif row == 14:
                cur=float(settings.get('gfx_scale',1)); opts=list(settings.GFX_SCALES)
                ok = settings.set_graphics_option('gfx_scale',opts[(opts.index(cur)+d)%len(opts)] if cur in opts else 1.0)
            elif row == 15:
                _, ok = settings.cycle_ok('season',[k for k,_ in settings.SEASONS],d)
            elif row in (16,17):
                key='gfx_depth' if row==16 else 'gfx_prebaked'
                ok = settings.set_graphics_option(key,(int(settings.get(key,3))+d)%4)
            elif row in (18,19):
                # Komfort, kein Grafik-Preset: Preset-Wechsel setzt das nie zurueck.
                key='shake_level' if row==18 else 'flash_level'
                ok = settings.set(key,(int(settings.get(key,2))+d)%3)
            elif row in (20,21,22):
                # Lautstaerke 0..100 % in 10er-Schritten, nicht umlaufend:
                # links an der 0 bleibt stumm statt auf 100 zu springen.
                key=('vol_master','vol_music','vol_sfx')[row-20]
                ok = settings.set(key,max(0,min(10,int(settings.get(key,10))+d)))
                if ok:
                    settings.apply_audio()
            elif row == 23:
                ok = settings.set('aim_level',(int(settings.get('aim_level',2))+d)%4)
            elif row == 24:
                ok = settings.set('deadzone_level',(int(settings.get('deadzone_level',1))+d)%3)
            elif self.BIND_ROW0 <= row < self.BIND_ROW0 + len(KEY_ACTIONS):
                # Kein Zyklus: Enter/Klick/←→ startet das Warten auf die Taste.
                handled = True
                self.bind_row = row
                self.bind_msg = ''
            elif row == self.RESET_ROW:
                # Nie still loeschen: erst exakte Vorschau, Abbrechen
                # vorausgewaehlt. Bereits Standard ist ein ehrliches Nichts.
                handled = True
                self.reset_keys_preview = keybind_reset_preview()
                if self.reset_keys_preview['count'] == 0:
                    self.bind_msg = 'Bereits Standard, nichts geändert.'
                else:
                    self.confirm_reset_keys.sel = 0
                    self.state = 'confirm_reset_keys'
            elif row == 44:
                ok = settings.set('caption_level',(int(settings.get('caption_level',0))+d)%3)
            elif row == 45:
                ok = settings.set('rumble_level',(int(settings.get('rumble_level',2))+d)%3)
            elif row == 46:
                # Unterstuetzung, kein Grafik-Preset; Zyklus wie andere Stufen.
                ok = settings.set('assist_level',(int(settings.get('assist_level',0))+d)%3)
            elif row == 47:
                # Feindzeichen, kein Grafik-Preset; Aus stellt das alte
                # Bild wieder her, Formen ist der neue Standard.
                ok = settings.set('marker_level',(int(settings.get('marker_level',1))+d)%3)
            elif row == 48:
                # Textgroesse, kein Grafik-Preset; Normal = bisheriges
                # Bild, Zyklus wie andere Stufen.
                ok = settings.set('text_level',(int(settings.get('text_level',0))+d)%3)
            elif row == 49:
                # Interaktion Halten/Tippen, kein Grafik-Preset; Halten
                # ist das bisherige Verhalten.
                ok = settings.set('hold_level',(int(settings.get('hold_level',0))+d)%2)
            elif row == 50:
                # HUD-Deckkraft, kein Grafik-Preset; Normal ist das
                # bisherige Bild, Warnungen bleiben stark.
                ok = settings.set('hud_level',(int(settings.get('hud_level',0))+d)%3)
            elif row == 51:
                import tilt as _tilt_ui
                _cur = _tilt_ui.clamp_tilt(settings.get('cam_tilt'))
                _tgt = _tilt_ui.tilt_step(_cur, d if d else 1)
                ok = settings.set('cam_tilt', _tgt)
                if ok and self.game is not None:
                    _cs = getattr(self.game, '_cs', None)
                    if isinstance(_cs, dict):
                        _cs['tilt_t'] = _tgt
                    self.game.cam_tilt = _tgt
            elif row == 25:
                # Bildrate nicht umlaufend: links an 60 bleibt der ruhige
                # Standard statt auf 180 zu springen, rechts endet bei 180.
                ok = settings.set('fps_level', max(0, min(len(settings.FPS_CAPS)-1,
                                                     int(settings.get('fps_level',0))+d)))
        except Exception:
            ok = False
        self._opt_labels()
        if handled:
            _sfx('ui_move')
        elif not ok:
            # settings.set rollt zurueck; Anzeige zeigt den alten Wert.
            # Das muss dastehen statt wie ein Erfolg zu klingen.
            self.opt_msg = 'Nicht gespeichert – Einstellung bleibt wie vorher.'
            self.opt_msg_row = row
            _sfx('ui_back')
        elif 0 <= row < len(self.opt.entries) and self.opt.entries[row] == before:
            self.opt_msg = 'Bereits am Anschlag, nichts geändert.'
            self.opt_msg_row = row
            _sfx('ui_back')
        else:
            self.opt_msg = ''
            self.opt_msg_row = None
            _sfx('ui_move')

    def _update_options(self, m):
        if self.bind_row is not None:
            # Warten auf die neue Taste: alles andere ist in diesem Moment
            # keine Menue-Eingabe (auch Esc ist nur Abbruch, kein Zurueck).
            name = getattr(m, 'key_p', None)
            if name:
                row, self.bind_row = self.bind_row, None
                if name == 'escape':
                    self.bind_msg = 'Abgebrochen, Belegung bleibt.'
                    _sfx('ui_back')
                else:
                    ok, self.bind_msg = bind_key(KEY_ACTIONS[row - self.BIND_ROW0][0], name)
                    _sfx('ui_move' if ok else 'ui_back')
                self._opt_labels()
            return
        if m.back_p or m.pause_p:
            self.state = 'menu'
            _sfx('ui_back')
            return
        mouse = getattr(m, 'mouse', None)
        if mouse and getattr(m, 'fire_p', False):
            for i, r in enumerate(self.opt_tab_rects):
                if r.collidepoint(mouse):
                    if i != self.opt_cat or self.opt_tab_focus:
                        self._set_opt_category(i)
                    return
        rows = list(self._visible_opt_rows()) + [self.n_opt]
        if self.opt_tab_focus:
            if m.left_p or m.right_p:
                self._set_opt_category(self.opt_cat + (1 if m.right_p else -1), focus_tabs=True)
            elif m.down_p or m.confirm_p:
                self.opt_tab_focus = False
                self.opt.sel = rows[0]
                _sfx('ui_move')
            elif m.up_p:
                self.opt_tab_focus = False
                self.opt.sel = rows[-1]
                _sfx('ui_move')
            return
        if self.opt.sel not in rows:
            self.opt.sel = rows[0]
        if mouse and self.opt_rects:
            for row, r in zip(rows, self.opt_rects):
                if r.collidepoint(mouse):
                    if self.opt.sel != row:
                        self.opt.sel = row
                        _sfx('ui_move')
                    if getattr(m, 'fire_p', False):
                        if row == self.n_opt:
                            self.state = 'menu'
                            _sfx('ui_back')
                        else:
                            self._opt_change(row, 1)
                        return
                    break
        if self.opt.sel < self.n_opt and (m.left_p or m.right_p):
            self._opt_change(self.opt.sel, 1 if m.right_p else -1)
            return
        i = rows.index(self.opt.sel)
        if m.up_p:
            if i == 0:
                self.opt_tab_focus = True
            else:
                self.opt.sel = rows[i-1]
            _sfx('ui_move')
        elif m.down_p:
            if i == len(rows)-1:
                self.opt_tab_focus = True
            else:
                self.opt.sel = rows[i+1]
            _sfx('ui_move')
        elif m.confirm_p:
            if self.opt.sel == self.n_opt:
                self.state = 'menu'
                _sfx('ui_back')
            else:
                self._opt_change(self.opt.sel, 1)

    def update(self, dt, mgr):
        if self.first:
            self.first = False
            return None
        m = mgr.menu()
        if self.state == 'controls':
            if m.back_p or m.confirm_p or m.pause_p:
                self.state = 'menu'
                _sfx('ui_back')
            return None
        if self.state == 'options':
            self._update_options(m)
            return None
        if self.state == 'confirm_reset_keys':
            if m.back_p or m.pause_p:
                self.state = 'options'
                self.bind_msg = 'Abgebrochen, Belegung bleibt.'
                self._opt_labels()
                _sfx('ui_back')
                return None
            r = self.confirm_reset_keys.update(m)
            if r == 0:
                self.state = 'options'
                self.bind_msg = 'Abgebrochen, Belegung bleibt.'
                self._opt_labels()
                _sfx('ui_back')
            elif r == 1:
                _n = keybind_reset_preview()['count']
                reset_keybinds()
                self.state = 'options'
                if keybind_reset_preview()['count'] == 0:
                    self.bind_msg = ('%d Tasten zurückgesetzt.' % _n if _n
                                     else 'Bereits Standard, nichts geändert.')
                else:
                    self.bind_msg = 'Nicht gespeichert, Belegung bleibt.'
                self._opt_labels()
            return None
        if self.state == 'confirm_graphics':
            if m.back_p or m.pause_p:
                self.state = 'options'
                self.opt_msg = 'Abgebrochen, Grafik bleibt.'; self.opt_msg_row = 6
                self._opt_labels()
                _sfx('ui_back')
                return None
            r = self.confirm_graphics.update(m)
            if r == 0:
                self.state = 'options'
                self.opt_msg = 'Abgebrochen, Grafik bleibt.'; self.opt_msg_row = 6
                self._opt_labels()
                _sfx('ui_back')
            elif r == 1:
                import settings
                prev = self.graphics_preview or {}
                target = prev.get('name')
                ok = bool(target) and settings.apply_graphics_preset(target)
                self.state = 'options'
                if ok and settings.get('graphics') == target:
                    self.opt_msg = ('Preset %s übernommen: %d Werte geändert.'
                                    % (settings.graphics_name(target),
                                       prev.get('count', 0)))
                else:
                    self.opt_msg = 'Nicht gespeichert, Grafik bleibt.'
                self.opt_msg_row = 6
                self._opt_labels()
            return None
        if self.state == 'confirm_restart':
            if m.back_p or m.pause_p:
                self.state = 'menu'
                _sfx('ui_back')
                return None
            r = self.confirm.update(m)
            if r == 0:
                return 'restart'
            if r == 1:
                self.state = 'menu'
                _sfx('ui_back')
            return None
        if self.state == 'confirm_menu':
            if m.back_p or m.pause_p:
                self.state = 'menu'
                _sfx('ui_back')
                return None
            r = self.confirm_menu.update(m)
            if r == 0:
                ok = True
                try:
                    ok = bool(_lazy('meta').quit_preview(self.game)['ok'])
                except Exception:
                    ok = not (self.game is not None and self.game.players
                              and all(q.downed for q in self.game.players))
                if ok:
                    return self.leave_target
                self.state = 'menu'      # beide unten: kein Ausweg ueber die Pause
                _sfx('ui_back')
            elif r == 1:
                self.state = 'menu'
                _sfx('ui_back')
            return None
        if m.pause_p or m.back_p:
            _sfx('ui_back')
            return 'resume'
        r = self.menu.update(m)
        if r == 0:
            return 'resume'
        if r == 1:
            self.state = 'options'
            self.opt_tab_focus = False
            if self.opt.sel not in self._visible_opt_rows():
                self.opt.sel = self._visible_opt_rows()[0]
            self._opt_labels()
        elif r == 2:
            self.state = 'controls'
        elif r == 3:
            if self.game is not None:
                self.state = 'confirm_restart'
                self.confirm.sel = 1
                return None
            return 'restart'
        elif r == 4:
            if self.game is not None:
                return self.open_leave('menu')
            return 'menu'
        return None

    def _draw_options(self, ui, t):
        # lighter veil: the players see zoom / split change behind the menu
        ui.blit(_panel_surf(W, H, (4, 6, 14), 70, None), (0, 0))
        panel(ui, (210, 34, 860, 652), PANEL, 228, CYAN)
        text(ui, 'OPTIONEN', (W // 2, 58), 30, CYAN, 'center', bold=True)
        ui.fill(MAGENTA + (200,), (W // 2 - 90, 76, 180, 2))

        self.opt_tab_rects = []
        tab_gap, tab_x, tab_y = 8, 234, 88
        tab_w = (812 - tab_gap * (len(self.OPT_CATEGORIES) - 1)) // len(self.OPT_CATEGORIES)
        for i, (name, _rows) in enumerate(self.OPT_CATEGORIES):
            r = pygame.Rect(tab_x + i*(tab_w+tab_gap), tab_y, tab_w, 38)
            self.opt_tab_rects.append(r)
            active = i == self.opt_cat
            if active:
                ui.blit(_cinematic_band(r.width, r.height, 248), r.topleft)
            pygame.draw.rect(ui, CYAN if active else (62, 72, 104), r, 2 if active else 1)
            if active and self.opt_tab_focus:
                k = 0.5 + 0.5 * math.sin(t * 6)
                pygame.draw.rect(ui, MAGENTA, r.inflate(4, 4), 2)
                text(ui, '‹', (r.left+12, r.centery), 24, MAGENTA, 'center', bold=True)
                text(ui, '›', (r.right-12, r.centery), 24, MAGENTA, 'center', bold=True)
            _ts = 16
            while _ts > 10 and font(_ts, active).size(name)[0] > r.width - 12:
                _ts -= 1
            text(ui, name, r.center, _ts, WHITE if active else DIM, 'center', bold=active)

        rows = list(self._visible_opt_rows()) + [self.n_opt]
        if self.opt.sel not in rows:
            self.opt.sel = rows[0]
        self.opt_rects = []
        y0 = 148
        # 12 Einstellungen + Zurueck muessen ueber der Hilfezeile (578)
        # enden: Schritt adaptiv statt fester 38 px mit Ueberlauf.
        step = 38 if len(rows) <= 12 else max(30, (560 - y0) // max(1, len(rows) - 1))
        row_h = min(34, step - 4)
        for i, row in enumerate(rows):
            cy = y0 + i*step
            r = pygame.Rect(250, cy-row_h//2, 780, row_h)
            self.opt_rects.append(r)
            selected = row == self.opt.sel and not self.opt_tab_focus
            if selected:
                ui.blit(_cinematic_band(r.width, r.height, 248), r.topleft)
                ui.fill(CYAN+(215,), (r.left, r.top, 3, r.height))
                ui.fill(CYAN+(130,), (r.right-3, r.top, 3, r.height))
                k = 0.5 + 0.5 * math.sin(t * 5)
                off = int(4*k)
                pygame.draw.polygon(ui, CYAN, [(r.left+14+off, cy-7), (r.left+24+off, cy), (r.left+14+off, cy+7)])
                pygame.draw.polygon(ui, CYAN, [(r.right-14-off, cy-7), (r.right-24-off, cy), (r.right-14-off, cy+7)])
            label = self.opt.entries[row]
            if row == self.n_opt:
                text(ui, label, (W//2, cy), 21, WHITE if selected else DIM, 'center', bold=selected)
            elif ':  ' in label:
                name, value = label.split(':  ', 1)
                # Lange Zeilen (z. B. Jahreszeit) bei grosser Textstufe
                # einpassen statt Name und Wert uebereinander zu legen.
                _fs = 20
                while _fs > 11 and (font(_fs, selected).size(name)[0]
                                    + font(_fs, selected).size(value)[0] > r.width - 120):
                    _fs -= 1
                text(ui, name, (r.left+44, cy), _fs, WHITE if selected else DIM, 'midleft', bold=selected)
                text(ui, value, (r.right-44, cy), _fs, AMBER if selected else (190, 198, 220), 'midright', bold=selected)
            else:
                text(ui, label, (r.left+44, cy), 20, WHITE if selected else DIM, 'midleft', bold=selected)

        panel(ui, (250, 578, 780, 54), (8, 12, 26), 205, (62, 72, 104))
        if self.opt_tab_focus:
            help_text = 'Kategorie wählen: ← → wechseln, ↓ zu den Einstellungen.'
        elif self.opt.sel == self.n_opt:
            help_text = 'Zurück zur Pause beziehungsweise zum Titel.'
        elif self.bind_row is not None:
            help_text = 'Jetzt die neue Taste drücken. Esc bricht ab, ohne etwas zu ändern.'
        elif self.bind_msg and self.BIND_ROW0 <= self.opt.sel <= self.RESET_ROW:
            help_text = self.bind_msg
        elif self.opt_msg and self.opt.sel == self.opt_msg_row:
            help_text = self.opt_msg
        else:
            help_text = self.OPT_HELP.get(self.opt.sel, '')
        # Erklaerzeile umbricht in der echten Schriftgroesse (Messung ueber
        # font(), das die Textstufe kennt) statt aus dem Panel zu laufen.
        _hl = _wrap(help_text, 16, 740)[:2]
        for _i, _ln in enumerate(_hl):
            text(ui, _ln, (W//2, 605 + (_i - (len(_hl)-1)/2) * 24), 16, (205, 214, 238), 'center')
        _foot = '↑ Kategorie · ↑↓ Auswahl · ←→ ändern · Enter/A/Klick: weiter · Esc/B: zurück'
        _fs = 15
        while _fs > 10 and font(_fs).size(_foot)[0] > 800:
            _fs -= 1
        text(ui, _foot, (W//2, 656), _fs, DIM, 'center')

    def draw(self, frame, glow, ui, t):
        if self.state == 'options':
            self._draw_options(ui, t)
            return
        if self.state in ('confirm_restart', 'confirm_menu', 'confirm_reset_keys', 'confirm_graphics'):
            ui.blit(_panel_surf(W, H, (4, 6, 14), 175, None), (0, 0))
            if self.state == 'confirm_graphics':
                title, menu = 'GRAFIK-PRESET ÜBERNEHMEN?', self.confirm_graphics
                try:
                    lines = list((self.graphics_preview or {})['lines'])
                except Exception:
                    lines = ['Das Preset ersetzt eigene Grafikwerte.']
            elif self.state == 'confirm_reset_keys':
                title, menu = 'TASTEN ZURÜCKSETZEN?', self.confirm_reset_keys
                try:
                    lines = list((self.reset_keys_preview
                                  or keybind_reset_preview())['lines'])
                except Exception:
                    lines = ['Eigene Tasten gehen auf den Standard zurück.']
            elif self.state == 'confirm_restart':
                title, menu = 'EBENE NEU STARTEN?', self.confirm
                try:
                    lines = list(self.game.restart_preview()['lines'])
                except Exception:
                    lines = ['Zurück an den Anfang dieser Ebene.']
            else:
                title = 'SPIEL BEENDEN?' if self.leave_target == 'quit' else 'ZUM HAUPTMENÜ?'
                menu = self.confirm_menu
                try:
                    lines = list(_lazy('meta').quit_preview(self.game)['lines'])
                except Exception:
                    lines = ['Gespeichert wird nur am Lagerfeuer.',
                             'Alles seitdem geht verloren.']
            # Schrift schrumpft statt Wahrheit abzuschneiden (bis alle
            # 14 Tasten einzeln im Dialog stehen koennen).
            _fs = 19
            while True:
                wrapped = []
                for ln in lines:
                    wrapped += _wrap(ln, _fs, 700)
                _lh = _fs + 8
                ph = 118 + len(wrapped) * _lh + 118
                if ph <= 680 or _fs <= 14:
                    break
                _fs -= 1
            panel(ui, (W // 2 - 400, 360 - ph // 2, 800, ph), PANEL, 238, AMBER)
            text(ui, title, (W // 2, 360 - ph // 2 + 42), 32, AMBER, 'center', bold=True)
            yy = 360 - ph // 2 + 86
            for ln in wrapped:
                text(ui, ln, (W // 2, yy), _fs, WHITE, 'center')
                yy += _lh
            menu.draw(ui, glow, W // 2, yy + 34, t, 24, 48, AMBER, 460)
            return
        ui.blit(_panel_surf(W, H, (4, 6, 14), 175, None), (0, 0))
        if self.state == 'controls':
            text(ui, 'STEUERUNG', (W // 2, 60), 48, WHITE, 'center', bold=True)
            _draw_controls(ui, t, 110)
            return
        panel(ui, (W // 2 - 230, 130, 460, 450), PANEL, 235, CYAN)
        _tracked(ui,'PAUSE',(W//2,190),58,CYAN,10,True); _letterbox(ui,0.55)
        ui.fill(MAGENTA + (200,), (W // 2 - 120, 230, 240, 2))
        self.menu.draw(ui, None, W // 2, 290, t, 26, 56, CYAN, 380)


# ================================================================ game over
class GameOverScreen:
    def __init__(self, stats, summary=None, preview=None):
        self.stats = dict(stats or {})
        self.summary = summary if isinstance(summary, dict) and summary.get('rows') else None
        # Game Over ehrlich: 'Nochmal' ist ein neuer Lauf ab Ebene 1,
        # kein Ebenen-Retry; Spielstand/Backup sind schon geloescht
        # (meta.retry_preview, dieselbe Rechnung wie start_run).
        self.preview = preview if isinstance(preview, dict) and preview.get('lines') else None
        self.sky = _shared_sky('dark', 5, 0.03)
        self.snow = _Snow(70, 13)
        self.menu = _Menu(['Neuer Lauf (Ebene 1)', 'Hauptmenü'])
        self.age = 0.0

    def update(self, dt, mgr):
        self.age += dt
        if self.age < 0.5:
            return None
        r = self.menu.update(mgr.menu())
        if r == 0:
            return 'retry'
        if r == 1:
            return 'menu'
        return None

    def draw(self, frame, glow, ui, t):
        self.sky.draw(frame, glow, t)
        self.snow.draw(frame, t)
        k = 0.6 + 0.4 * math.sin(t * 1.4)
        frame.fill(_mul(_WARM, 0.6 + 0.4 * k), (986, 566, 9, 12))      # one window is still lit
        glow.fill(_mul(_WARM, 0.5 * k + 0.3), (983, 563, 15, 18))
        frame.fill((205, 150, 160), special_flags=pygame.BLEND_RGB_MULT)
        j = int(math.sin(t * 23) * 2) if int(t * 3) % 5 == 0 else 0
        text(ui, 'ERLOSCHEN', (W // 2 + 4 + j, 88), 88, (60, 200, 230), 'center', shadow=False, bold=True)
        text(ui, 'ERLOSCHEN', (W // 2, 86), 88, (255, 60, 70), 'center', bold=True)
        _glow_text(glow, 'ERLOSCHEN', (W // 2 - 1, 85), 88, (255, 60, 70), 0.4)
        if self.summary:
            y = _draw_summary(ui, glow, self.summary, W // 2, 146, (255, 90, 100), t=t)
            if self.summary.get('profile'):
                text(ui, self.summary['profile'], (W // 2, y + 20), 17, (200, 208, 230), 'center')
                y += 26
        else:
            y = _draw_stats(ui, self.stats, W // 2, 152, (255, 90, 100))
        lines = list(self.preview['lines']) if self.preview else [
            'Neuer Lauf startet auf Ebene 1 mit neuem Layout.',
            'Profil-Statistik und Stadtgedächtnis bleiben.']
        ty = max(y + 28, 360)
        # Schrift schrumpft statt Wahrheit abzuschneiden: Platz fuer
        # Zitat + Menue bleibt immer reserviert.
        size = 17
        while size > 13:
            wrapped = []
            for ln in lines:
                wrapped += _wrap(ln, size, 920)
            if ty + len(wrapped) * (size + 7) + 132 <= H:
                break
            size -= 1
        else:
            wrapped = []
            for ln in lines:
                wrapped += _wrap(ln, size, 920)
        step = size + 7
        panel(ui, (W // 2 - 480, ty - 15, 960, len(wrapped) * step + 22), PANEL, 205, (255, 90, 100))
        for ln in wrapped:
            text(ui, ln, (W // 2, ty), size, (225, 232, 248), 'center')
            ty += step
        text(ui, 'Solange einer aufsteht, brennt das Licht weiter.', (W // 2, ty + 15), 20, AMBER, 'center', bold=True)
        self.menu.draw(ui, glow, W // 2, ty + 54, t, 25, 48, AMBER, 430)


# ================================================================ victory
class VictoryScreen:
    def __init__(self, stats, lines, summary=None):
        self.stats = dict(stats or {})
        self.summary = summary if isinstance(summary, dict) and summary.get('rows') else None
        # Sieg ehrlich: Lauf ist gebucht, Spielstand/Backup geloescht,
        # Bestzeit-Vergleich und Freischaltung stehen da (meta.victory_preview,
        # von end_run mit dem Stand vor dem Sieg gerechnet).
        _vic = (summary or {}).get('victory') if isinstance(summary, dict) else None
        self.preview = _vic if isinstance(_vic, dict) and _vic.get('lines') else None
        self.sky = Skyline(seed=7, lit=0.22, warm=0.3)
        self.snow = _Snow(60, 17)
        self.tw = _Typewriter(list(lines or []), 28, 900, hold=1.9, end_hold=2.6)
        self.age = 0.0
        self.end_t = 0.0
        self.phase = 'text'

    def update(self, dt, mgr):
        self.age += dt
        m = mgr.menu()
        self.sky.set_lit(0.22 + 0.8 * min(1.0, self.age / 16.0))
        if self.age < 0.3:
            return None
        if self.phase == 'text':
            self.tw.update(dt, m.confirm_p)
            if self.tw.done:
                self.phase = 'end'
        else:
            self.end_t += dt
            if self.end_t > 0.8 and (m.confirm_p or m.back_p):
                _sfx('ui_select')
                return 'menu'
        return None

    def draw(self, frame, glow, ui, t):
        k = min(1.0, self.age / 24.0)
        sun = k * k * (3 - 2 * k)
        self.sky.draw(frame, glow, t, sunrise=sun)
        self.snow.draw(frame, t, wind=-4.0)
        if self.phase == 'text':
            _backdrop(frame, glow, (150, 110, 980, 440), (6, 8, 18), 185, AMBER)
            self.tw.draw(ui, 190, 140, (255, 244, 225), (190, 186, 190))
            text(ui, 'Enter / A: Weiter', (W - 24, H - 16), 16, (60, 50, 60), 'bottomright', shadow=False)
        else:
            a = int(255 * min(1.0, self.end_t / 0.8))
            s = _render('Frohe Weihnachten!', 84, (255, 214, 130), True)
            _blit_a(ui, s, (W // 2 - s.get_width() // 2, 70), a)
            if a >= 255:
                _glow_text(glow, 'Frohe Weihnachten!', (W // 2 - 1, 70 + s.get_height() // 2 - 1), 84, (255, 214, 130), 0.4)
            if self.summary:
                y = _draw_summary(ui, glow, self.summary, W // 2, 176, AMBER, t=t)
                if self.summary.get('profile'):
                    _star(ui, W // 2 - 250, y + 22, 9, (255, 214, 110))
                    _star(ui, W // 2 + 250, y + 22, 9, (255, 214, 110))
                    text(ui, self.summary['profile'], (W // 2, y + 22), 18, (255, 236, 190), 'center', bold=True)
                    y += 30
                for ln in (self.summary.get('unlocks') or [])[:2]:
                    text(ui, ln, (W // 2, y + 22), 18, GREEN, 'center', bold=True)
                    y += 26
            else:
                y = _draw_stats(ui, self.stats, W // 2, 200, AMBER)
            lines = list(self.preview['lines']) if self.preview else [
                'Spielstand und Backup sind gelöscht – dieser Lauf lässt sich nicht fortsetzen.',
                'Weiter im Hauptmenü: Neuer Lauf startet auf Ebene 1 · Profil und Stadtgedächtnis bleiben.']
            ty = y + 34
            size = 17
            while size > 13:
                wrapped = []
                for ln in lines:
                    wrapped += _wrap(ln, size, 920)
                if ty + len(wrapped) * (size + 7) + 64 <= H:
                    break
                size -= 1
            else:
                wrapped = []
                for ln in lines:
                    wrapped += _wrap(ln, size, 920)
            step = size + 7
            _backdrop(frame, glow, (W // 2 - 480, ty - 15, 960, len(wrapped) * step + 22), (6, 8, 18), 190, AMBER)
            panel(ui, (W // 2 - 480, ty - 15, 960, len(wrapped) * step + 22), PANEL, 205, AMBER)
            for ln in wrapped:
                text(ui, ln, (W // 2, ty), size, (255, 240, 220), 'center')
                ty += step
            text(ui, 'Ein Spiel für zwei Brüder - gebaut an Heiligabend', (W // 2, ty + 14), 20, WHITE, 'center')
            if self.end_t > 0.8 and int(t * 1.5) % 2 == 0:
                text(ui, 'Enter / A: Zurück zum Hauptmenü', (W // 2, ty + 42), 17, (230, 220, 200), 'center')


# ================================================================ HUD
PW, PH = 344, 146  # Waerme-Zeile + echte Item-Wirkung statt nur Icon/Anzahl
_BARBG = (28, 32, 50, 225)


def _hud_panel_alpha(base, urgent=False):
    """Panel-Hintergrund-Alpha nach HUD-Deckkraft. Normal gibt exakt
    den bisherigen Wert zurueck; Durchsichtig/Minimal erleichtern nur
    den Hintergrund, Text/Balken bleiben voll. Dringendes (Bruder am
    Boden) bleibt auch bei Minimal stark genug zum Lesen."""
    try:
        import settings
        mult = settings.access()['hud_alpha']
    except Exception:
        mult = 1.0
    if urgent:
        mult = max(mult, 0.85)
    return max(0, min(255, int(round(base * mult))))


def _chip(brother, cls, col):
    src = _portrait(brother, cls)

    def make(s):
        o = pygame.Surface((46, 46), SRCA)
        o.blit(pygame.transform.smoothscale(s, (44, 44)), (1, 1))
        pygame.draw.rect(o, col, (0, 0, 46, 46), 1)
        return o
    return _derived(src, 'chip', col, make)


_HUD_SCRATCH = []


def _hud_scratch():
    if not _HUD_SCRATCH:
        _HUD_SCRATCH.append(pygame.Surface((PW, PH + 4), SRCA))
    return _HUD_SCRATCH[0]


def _waerme_line(p):
    """(Text, Farbe) fuer die Waerme-Zeile: Wert, Stufe, Trend-Pfeil als Form,
    Sekunden bis zur naechsten Stufe, echte Wirkung, Quelle, Stadt-Waerme.
    Zu lange Zeilen verlieren zuerst Stadt, dann Quelle - nie den Wert."""
    info = p.get('waerme_info')
    if not info:
        wv = p.get('waerme')
        if wv is None:
            return None
        return ('Wärme %d' % int(max(0.0, min(100.0, float(wv)))), DIM)
    arrow = {1: ' \u2191', -1: ' \u2193'}.get(info.get('trend'), '')
    parts = ['Wärme %d %s%s' % (info['value'], info['label'], arrow)]
    if info.get('next_label') and info.get('next_s') is not None:
        ns = int(info['next_s'])
        parts.append('%s in %s' % (info['next_label'],
                                   '%ds' % ns if ns < 600 else '%dmin' % (ns // 60)))
    if info.get('tempo_pct') and info.get('cdr_pct'):
        parts.append('%+d%%/%+d%%' % (info['tempo_pct'], info['cdr_pct']))  # Tempo/Faehigkeit, LIESMICH
    elif info.get('cdr_pct'):
        parts.append('Fäh. %+d%%' % info['cdr_pct'])
    elif info.get('tempo_pct'):
        parts.append('Tempo %+d%%' % info['tempo_pct'])
    if info.get('quelle'):
        parts.append(info['quelle'])
    if info.get('stadt') is not None:
        parts.append('Stadt %d' % info['stadt'])
    col = {'warm': (255, 205, 150), 'kuehl': (190, 205, 225),
           'kalt': (150, 205, 255), 'erfroren': (120, 180, 255)}.get(info.get('stufe'), DIM)
    while len(parts) > 1 and _render(' · '.join(parts), 12, col, True).get_width() > 328:
        parts.pop()
    return (' · '.join(parts), col)


def _item_line(p):
    """(Text, Farbe) der echten Item-Wirkung; game.item_preview rechnet."""
    info = p.get('item_info') or {}
    if not p.get('item') or not info.get('text'):
        return None
    txt = 'Item: %s' % info['text']
    col = (190, 245, 205) if info.get('usable') else (255, 190, 110)
    for size in (12, 11, 10):
        if _render(txt, size, col, True).get_width() <= 328:
            return txt, col, size
    return txt, col, 10


def _hud_player(ui, p, i, t, dx=0, dy=0):
    mirror = i == 1
    x0 = (W - 12 - PW if mirror else 12) + dx
    y0 = H - 12 - PH + dy
    col = p.get('color') or (CYAN, MAGENTA)[i]
    if type(col) is not tuple or len(col) != 3:
        col = tuple(col)[:3]
    blit = ui.blit
    fill = ui.fill
    blit(_panel_surf(PW, PH, PANEL, _hud_panel_alpha(165, bool(p.get('downed'))), col), (x0, y0))
    if mirror:
        def X(x, w):
            return x0 + PW - x - w
    else:
        def X(x, w):
            return x0 + x
    blit(_chip(p.get('brother', 'big'), p.get('cls', 'runner'), col), (X(8, 46), y0 + 8))
    ns = _render(p.get('name', ''), 17, col, True)
    nw = ns.get_width()
    blit(ns, (X(62, nw), y0 + 4))
    buffs = p.get('buffs')
    if buffs:  # Buff-Chips mit Restsekunden + Balken statt nur Namen (Ablauf war unsichtbar)
        _bx0 = 62 + nw + 8
        _shown = 0
        for _b in buffs:
            _bn, _bs, _bf = (_b[0], _b[1], _b[2]) if isinstance(_b, (tuple, list)) else (_b, None, None)
            _bc = {'Glühwein': (255, 130, 130), 'Stim': AMBER, 'Getarnt': (180, 160, 255),
                   'Brand': (255, 120, 60), 'Eingefroren': (170, 225, 255),
                   'Betäubt': (210, 170, 255), 'Schlaf': (160, 255, 160),
                   'Langsam': (140, 200, 255), 'Blutet': (255, 80, 90),
                   'Dunkel': (150, 170, 255), 'Halbdunkel': (200, 200, 170),
                   'Hell': (255, 220, 120), 'Flasche': (120, 220, 190),
                   'Schleicht': (150, 190, 255),
                   'In Deckung': (140, 230, 180),
                   'Niederschlag': (170, 240, 255)}.get(_bn, AMBER)
            _bt = _bn if _bs is None else '%s %ds' % (_bn, _bs)
            _bsurf = _render(_bt, 11, _bc, True)
            _bw2 = _bsurf.get_width() + 4
            if _bx0 + _bw2 > 338:
                _rest = len(buffs) - _shown
                if _rest > 0:
                    _os = _render('+%d' % _rest, 11, DIM, True)
                    blit(_os, (X(338 - _os.get_width(), _os.get_width()), y0 + 7))
                break
            _shown += 1
            blit(_bsurf, (X(_bx0 + 2, _bsurf.get_width()), y0 + 7))
            if _bf is not None:
                fill(_BARBG, (X(_bx0, _bw2), y0 + 21, _bw2, 3))
                _fw2 = int(_bw2 * max(0.0, min(1.0, float(_bf))))
                if _fw2 > 0:
                    fill(_bc, (X(_bx0, _bw2) + (_bw2 - _fw2 if mirror else 0), y0 + 21, _fw2, 3))
                if _bs is not None and _bs <= 3 and math.sin(t * 10) > 0:  # laeuft gleich ab: Rahmen statt nur Farbe
                    pygame.draw.rect(ui, (255, 255, 255), (X(_bx0, _bw2), y0 + 6, _bw2, 18), 1)
            _bx0 += _bw2 + 5
    mods = p.get('mods')
    if mods:
        M = data.MODS
        for k, mk in enumerate(mods[:8]):
            mc = M.get(mk)
            fill(mc['color'] if mc else DIM, (X(8 + (k % 4) * 12, 10), y0 + 60 + (k // 4) * 12, 10, 10))
        if len(mods) > 8:
            _os = _render('+%d' % (len(mods) - 8), 10, DIM, True)
            blit(_os, (X(8, _os.get_width()), y0 + 84))
    maxhp = p.get('maxhp') or 1
    hp = p.get('hp', 0)
    bw = 272
    bx = X(62, bw)
    if p.get('downed'):
        pul = math.sin(t * 9) > 0
        # Bodenlage ehrlich (game.downed_hud): Titel/Zeile/Balken sagen,
        # was als Naechstes passiert -- Chip/Setback/Schluss mit Sekunden
        # oder Bruder-Entfernung und echtem Aufhelfen-Fortschritt.
        _di = p.get('downed_info') or {}
        msg = _di.get('title') or 'AM BODEN · Bruder muss helfen'
        s = _render(msg, 17, (255, 90, 90) if pul else (255, 190, 190), True)
        if s.get_width() > bw:      # langer Titel bleibt im Panel statt darueber
            s = _render(msg, 15, (255, 90, 90) if pul else (255, 190, 190), True)
        blit(s, (X(62, s.get_width()), y0 + 30))
        fill(_BARBG, (bx, y0 + 60, bw, 14))
        fw = int(bw * max(0.0, min(1.0, _di.get('frac', p.get('revive_frac', 0.0)))))
        if fw:
            fill((230, 40, 50), (bx + bw - fw if mirror else bx, y0 + 60, fw, 14))
        if _di.get('hp_frac') is not None:
            s = _render('%d%% Leben' % round(_di['hp_frac'] * 100), 11, (255, 255, 255), True)
            blit(s, (bx + (bw - s.get_width()) // 2, y0 + 61))
        s = _render(_di.get('line') or 'Interagieren halten zum Aufhelfen', 13, DIM, False)
        blit(s, (X(62, s.get_width()), y0 + 82))
        _wl = _waerme_line(p)
        if _wl:
            _ws = _render(_wl[0], 12, _wl[1], True)
            blit(_ws, (X(8, _ws.get_width()), y0 + 104))
        _il = _item_line(p)
        if _il:
            _is = _render(_il[0], _il[2], _il[1], True)
            blit(_is, (X(8, _is.get_width()), y0 + 128))
        return
    by = y0 + 27
    frac = max(0.0, min(1.0, hp / maxhp))
    fill(_BARBG, (bx, by, bw, 15))
    fw = int(bw * frac)
    if frac > 0.5:
        hc = (80, 225, 120)
    elif frac > 0.3:
        hc = (240, 200, 70)
    else:
        k = 0.5 + 0.5 * math.sin(t * 10)
        hc = (255, int(50 + 90 * k), int(50 + 60 * k))
        pygame.draw.rect(ui, hc, (bx - 2, by - 2, bw + 4, 19), 1)
    _hx=bx + bw - fw if mirror else bx
    for _seg in range(0,fw,19):
        _k=_seg/max(1,bw); fill((min(255,int(hc[0]*(1.12-0.25*_k))),min(255,int(hc[1]*(1.12-0.25*_k))),min(255,int(hc[2]*(1.12-0.25*_k)))),(_hx+_seg,by,min(17,fw-_seg),15))
    if fw>2: fill((255,255,255,150),(_hx,by,fw,2))
    sh = p.get('shield') or 0
    sh_max = p.get('shield_max') or 0
    sh_delay = p.get('shield_delay') or 0
    if sh > 0 or sh_max > 0:  # leerer Emitter bleibt sichtbar: Spur + Wartezeit statt Verschwinden
        tw = int(bw * min(1.0, max(sh, sh_max) / maxhp))
        if tw > 0:
            fill((38, 64, 104), (bx + bw - tw if mirror else bx, by, tw, 4))
        sw = int(bw * min(1.0, sh / maxhp))
        if sw > 0:
            fill((110, 175, 255), (bx + bw - sw if mirror else bx, by, sw, 4))
        if sh_delay > 0:  # weisser Fortschritt in der Spur: gleich laedt er wieder
            dw = int(tw * max(0.0, min(1.0, float(p.get('shield_delay_frac') or 0.0))))
            if dw > 0:
                fill((235, 245, 255), (bx + bw - dw if mirror else bx, by + 3, dw, 1))
        _sh_txt = '%d/%d +%d' % (hp, maxhp, sh)
        if sh_delay > 0:
            _sh_txt += ' \u00b7 Schild %ds' % int(math.ceil(sh_delay))
        elif p.get('shield_charging'):
            _sh_txt += ' \u00b7 Schild l\u00e4dt'
        hs = _render(_sh_txt, 13, (255, 255, 255), True)
    else:
        hs = _render('%d/%d' % (hp, maxhp), 13, (255, 255, 255), True)
    blit(hs, (bx + (bw - hs.get_width()) // 2, by))
    # row 2: gun
    W_ = data.WEAPONS
    gun = p.get('gun')
    ry = y0 + 46
    if gun:
        ic = _icon(gun)
        blit(ic, (X(62, 28), ry))
        gs = _render(W_[gun]['name'] if gun in W_ else str(gun), 16, WHITE, False)
        blit(gs, (X(96, gs.get_width()), ry + 5))
        _gi = p.get('gun_info') or {}
        _state_txt = None
        if _gi.get('state') in ('leer', 'magazin_leer', 'reserve_leer'):
            _state_txt = ('· ' + _gi['text'], (255, 140, 110))
        elif p.get('charge_s') is not None and p['charge_s'] > 0:
            _state_txt = ('· lädt %.1fs' % p['charge_s']).replace('.', ','), (140, 220, 255)
        elif _gi.get('reload_in') is not None and 0 < _gi['reload_in'] <= 2.2 \
                and (_gi.get('mag') or 0) > 0:
            _state_txt = ('· Nachladen in %.1fs' % _gi['reload_in']).replace('.', ','), DIM
        if _state_txt:
            _ss = _render(_state_txt[0], 12, _state_txt[1], True)
            _sx = X(96, gs.get_width()) + (gs.get_width() + 6 if not mirror
                                           else -6 - _ss.get_width())
            # nie unter die Magazin-Zahl rechts (gespiegelt: links) laufen
            _fits = (_sx + _ss.get_width() <= x0 + 230) if not mirror else (_sx >= x0 + 114)
            if x0 <= _sx and _sx + _ss.get_width() <= x0 + 344 and _fits:
                blit(_ss, (_sx, ry + 8))
        ammo = p.get('ammo')
        mag = p.get('mag')
        if mag is not None:             # B: big number = magazine, small = reserve, bar = magazine / reload progress
            rl = p.get('reload') or 0.0
            rs = _render('/ ' + ('∞' if ammo is None else str(max(0, int(ammo - mag)))), 15, WHITE, True)
            as_ = _render(str(max(0, int(mag))), 26, RED if (mag <= 0 or rl > 0) else AMBER, True)
            tw_ = as_.get_width() + 5 + rs.get_width()
            xl_ = X(334 - tw_, tw_)         # one block, so 'magazine / reserve' reads the same in the mirrored panel
            blit(as_, (xl_, ry - 3))
            blit(rs, (xl_ + as_.get_width() + 5, ry + 9))
            if rl > 0:  # Nachlade-Sekunden statt nur roter Zahl raten
                _rls = _render(('%.1fs' % max(0.0, float(p.get('reload_s') or 0.0))).replace('.', ','), 13, (255, 140, 110), True)
                blit(_rls, (X(334 - tw_ - 6 - _rls.get_width(), _rls.get_width()), ry + 7))
            bw_ = 98
            bx_ = X(236, bw_)
            frac_ = (1.0 - rl) if rl > 0 else min(1.0, mag / max(1, p.get('magsize') or 1))
            fw_ = int(bw_ * max(0.0, min(1.0, frac_)))
            fill((28, 32, 50), (bx_, ry + 27, bw_, 4))
            if fw_ > 0:
                fill((255, 110, 90) if rl > 0 else AMBER, (bx_ + bw_ - fw_ if mirror else bx_, ry + 27, fw_, 4))
        elif ammo is None:
            as_ = _render('∞', 20, AMBER, True)
            blit(as_, (X(334 - as_.get_width(), as_.get_width()), ry + 2))
        else:
            as_ = _render(str(int(ammo)), 20, AMBER if ammo > 0 else RED, True)
            blit(as_, (X(334 - as_.get_width(), as_.get_width()), ry + 2))
        _ch = p.get('charge')
        if _ch is not None:  # Spinup/Rail-Ladung als Fuellung im Waffen-Icon, Rahmen = bereit
            _ch = max(0.0, min(1.0, float(_ch)))
            _chh = int(28 * _ch)
            if _chh > 0:
                fill((90, 220, 255, 150), (X(62, 28), ry + 28 - _chh, 28, _chh))
            if _ch >= 1.0:
                pygame.draw.rect(ui, (160, 240, 255), (X(62, 28), ry, 28, 28), 2)
    else:
        gs = _render('Keine Schusswaffe', 15, DIM, False)
        blit(gs, (X(62, gs.get_width()), ry + 5))
    # row 3: melee, 2nd gun, item, ability
    ry = y0 + 78
    melee = p.get('melee')
    if melee:
        blit(_icon(melee), (X(62, 28), ry))
    gun2 = p.get('gun2')
    if gun2:
        blit(_dimmed(_icon(gun2), 140), (X(92, 28), ry))
        _g2 = p.get('gun2_info') or {}
        if _g2:
            _g2s = _render(_g2.get('ammo_text', ''), 11,
                           (255, 120, 100) if _g2.get('empty') else WHITE, True)
            _g2x = X(92, 28) + (28 - _g2s.get_width()) // 2
            fill((8, 10, 20, 190), (_g2x - 2, ry - 12, _g2s.get_width() + 4, 12))
            blit(_g2s, (_g2x, ry - 12))
            if _g2.get('empty'):
                _lx = X(92, 28)
                pygame.draw.line(ui, (255, 90, 70), (_lx + 4, ry + 4), (_lx + 24, ry + 24), 3)
                pygame.draw.line(ui, (255, 90, 70), (_lx + 24, ry + 4), (_lx + 4, ry + 24), 3)
            elif (_g2.get('reload_s') or 0) > 0:
                pygame.draw.rect(ui, (255, 170, 80), (X(92, 28), ry, 28, 28), 2)
    item = p.get('item')
    if item:
        fill((40, 46, 70, 200), (X(126, 32), ry - 2, 32, 32))
        blit(_icon(item), (X(128, 28), ry))
        cs = _render('x%d' % p.get('item_count', 1), 14, WHITE, True)
        blit(cs, (X(162, cs.get_width()), ry + 8))
        if not (p.get('item_info') or {}).get('usable', True):
            # Form statt nur Farbe: wirkungsloses Item wird nicht verbraucht.
            _ix = X(126, 32)
            pygame.draw.line(ui, (255, 170, 80), (_ix + 3, ry + 27),
                             (_ix + 29, ry + 1), 3)
    # Rolle/Nahkampf/Sprunghieb: bisher unsichtbare Abklingzeiten als Form+Balken.
    # Rollen-Balken unter den Icons (Chevron = bereit, Fuellung = laeuft noch),
    # Nahkampf-Icon dunkelt von oben ab, Sprunghieb-Fenster = pulsierender Rahmen.
    _dg = p.get('dodge')
    if _dg is not None:
        _dg = max(0.0, min(1.0, float(_dg)))
        fill(_BARBG, (X(62, 124), ry + 27, 124, 4))
        _dw = int(124 * _dg)
        if _dw > 0:
            _dc = (140, 240, 255) if _dg >= 1.0 else (90, 150, 190)
            if _dg >= 1.0:
                _k = 0.75 + 0.25 * math.sin(t * 6)
                _dc = tuple(int(c * _k) for c in _dc)
            fill(_dc, (X(62, 124) + (124 - _dw if mirror else 0), ry + 27, _dw, 4))
        if _dg >= 1.0:  # Doppel-Chevron: bereit auch ohne Farbe lesbar
            _cx = X(62, 124) + (116 if mirror else 2)
            _dir = -1 if mirror else 1
            for _o in (0, 6):
                pygame.draw.polygon(ui, (10, 30, 40),
                    [(_cx + _dir * _o, ry + 26), (_cx + _dir * (_o + 5), ry + 29), (_cx + _dir * _o, ry + 32)])
    _mc = p.get('melee_cd')
    if melee and _mc is not None and _mc < 1.0:
        _mh = int(28 * (1.0 - max(0.0, min(1.0, float(_mc)))))
        if _mh > 0:
            fill((8, 10, 20, 190), (X(62, 28), ry, 28, _mh))
    _saw = p.get('saw')
    if melee and _saw:  # Saege-Hitze steigt im Icon, Sperre = dunkel + X statt Raetseln
        _heat = max(0.0, min(1.0, float(_saw.get('heat', 0.0))))
        _lock = max(0.0, min(1.0, float(_saw.get('lock', 0.0))))
        if _lock > 0:
            fill((8, 10, 20, 200), (X(62, 28), ry, 28, 28))
            _lx = X(62, 28)
            pygame.draw.line(ui, (255, 90, 70), (_lx + 4, ry + 4), (_lx + 24, ry + 24), 3)
            pygame.draw.line(ui, (255, 90, 70), (_lx + 24, ry + 4), (_lx + 4, ry + 24), 3)
            fill((255, 90, 70), (X(62, 28) + (28 - int(28 * _lock) if mirror else 0), ry + 25, int(28 * _lock), 3))
        elif _heat > 0:
            _hh = int(28 * _heat)
            fill((255, 120, 50, 170), (X(62, 28), ry + 28 - _hh, 28, _hh))
            if _heat >= 0.75 and math.sin(t * 12) > 0:
                pygame.draw.rect(ui, (255, 90, 70), (X(62, 28), ry, 28, 28), 2)
    if melee and (p.get('dash_win') or 0) > 0:
        _k = 0.6 + 0.4 * math.sin(t * 14)
        pygame.draw.rect(ui, (int(255 * _k), int(210 * _k), int(70 * _k)), (X(60, 32), ry - 2, 32, 32), 2)
    ab = p.get('ability', 1.0)
    ready = ab >= 1.0
    _an_txt = p.get('ability_name', '')
    if not ready and p.get('ability_s') is not None:  # echte Restsekunden (CDR eingerechnet)
        _an_txt += ' \u00b7 %ds' % int(math.ceil(max(0.0, float(p.get('ability_s') or 0.0))))
    _qh = p.get('quickhack') or {}
    _ab_info = p.get('ability_info') or {}
    _ab_blocked = ready and _ab_info and not _ab_info.get('usable', True)
    _an_col = (255, 190, 90) if _qh.get('state') == 'unaffordable' or _ab_blocked else \
        DIM if _qh.get('state') in ('no_target', 'downed') else col if ready else DIM
    _an_size = 13
    while _an_size > 10 and _render(_an_txt, _an_size, _an_col, True).get_width() > 138:
        _an_size -= 1
    an = _render(_an_txt, _an_size, _an_col,
                 ready and not _ab_blocked and _qh.get('state') not in ('no_target', 'downed'))
    blit(an, (X(196, an.get_width()), ry - 2))
    fill(_BARBG, (X(196, 138), ry + 18, 138, 8))
    aw = int(138 * max(0.0, min(1.0, ab)))
    if ready:
        k = 0.75 + 0.25 * math.sin(t * 6)
        ac = (int(col[0] * k), int(col[1] * k), int(col[2] * k))
    else:
        ac = (col[0] // 2, col[1] // 2, col[2] // 2)
    fill(ac, (X(196, 138) + (138 - aw if mirror else 0), ry + 18, aw, 8))
    if _ab_blocked:  # Form statt nur Farbe: Druck verbraucht keine Abklingzeit
        _ax = X(196, 138)
        pygame.draw.line(ui, (255, 170, 80), (_ax + 3, ry + 25), (_ax + 135, ry + 19), 3)
    wv = p.get('waerme')
    if wv is not None:  # Waerme: Balken mit Schwellen-Strichen (18/40/70) + Zeile mit Wert/Stufe/Trend
        wc = (255, 170, 90) if wv >= 70 else (230, 200, 140) if wv >= 40 else (140, 200, 255) if wv >= 18 else (90, 150, 255)
        fill(_BARBG, (X(196, 138), ry + 27, 138, 4))
        ww = int(138 * max(0.0, min(1.0, wv / 100.0)))
        fill(wc, (X(196, 138) + (138 - ww if mirror else 0), ry + 27, ww, 4))
        for _thr in (18, 40, 70):  # Stufen-Grenzen sichtbar statt raten, wann kalt beginnt
            _tx = X(196, 138) + (138 - int(138 * _thr / 100.0) if mirror else int(138 * _thr / 100.0))
            fill((245, 248, 255), (_tx, ry + 26, 1, 5))
        _wl = _waerme_line(p)
        if _wl:
            _ws = _render(_wl[0], 12, _wl[1], True)
            blit(_ws, (X(8, _ws.get_width()), ry + 36))
    rv = p.get('ram')
    if rv is not None:  # Netzlaeufer: RAM-Balken mit Kosten-Segment des Vorschau-Ziels
        _rx = X(196, 138)
        fill(_BARBG, (_rx, ry + 31, 138, 3))
        rw = int(138 * max(0.0, min(1.0, rv / 10.0)))
        fill((220, 90, 255), (_rx + (138 - rw if mirror else 0), ry + 31, rw, 3))
        _cost = _qh.get('cost')
        if _cost:
            _cw = int(138 * min(1.0, float(_cost) / 10.0))
            if _qh.get('affordable'):
                _cx = _rx + (138 - rw if mirror else max(0, rw - _cw))
                fill((255, 240, 255), (_cx, ry + 31, min(_cw, rw), 3))
            else:
                _cx = _rx + (138 - _cw if mirror else rw)
                _mw = max(1, _cw - rw)
                fill((255, 190, 90, 190), (_cx, ry + 31, _mw, 3))
                pygame.draw.rect(ui, (255, 190, 90), (_cx, ry + 30, _mw, 5), 1)
        for _tick in range(1, 10):       # 1-RAM-Teilung: Kosten sind abzaehlbar
            _tx = _rx + int(138 * _tick / 10.0)
            fill((10, 8, 22, 210), (_tx, ry + 31, 1, 3))
    _il = _item_line(p)
    if _il:
        _is = _render(_il[0], _il[2], _il[1], True)
        blit(_is, (X(8, _is.get_width()), y0 + 128))


def draw_hud(ui, hud, t):
    """In-game HUD on the ui layer. See module docs for the hud dict."""
    blit = ui.blit
    fill = ui.fill
    split = bool(hud.get('split'))
    players = hud.get('players') or ()
    seat = hud.get('seat') or (0, 1)                  # option 'Sitzplatz': seat[0] = index of the brother sitting left
    fade = hud.get('fade') or {}
    _ban=hud.get('banner')
    if _ban and _ban[2]<3.5: _letterbox(ui,0.62*min(1.0,_ban[2]/0.5,(3.5-_ban[2])/0.8))
    pcols = hud.get('pcolors') or ()
    for slot in range(min(2, len(players))):
        i = seat[slot] if (len(players) == 2 and len(seat) == 2 and 0 <= seat[slot] < 2) else slot
        fa = fade.get('p%d' % i, 1.0)
        x0 = W - 12 - PW if slot == 1 else 12
        y0 = H - 12 - PH
        if fa < 0.97:                                 # a brother / target is under the panel: draw it see-through
            sc = _hud_scratch()
            sc.fill((0, 0, 0, 0))
            _hud_player(sc, players[i], slot, t, -x0, -(y0 - 4))
            if i < len(pcols):
                sc.fill(tuple(pcols[i])[:3] + (235,), (0, 0, PW, 3))
            sc.set_alpha(int(255 * fa))
            blit(sc, (x0, y0 - 4))
        else:
            _hud_player(ui, players[i], slot, t)
            if i < len(pcols):                        # strip in the brother's marker colour (same as his split half)
                fill(tuple(pcols[i])[:3] + (235,), (x0, y0 - 4, PW, 3))
    # ---- missions + lift (top-left): progress, distance, reward and
    # the real reason the lift is closed / who is still missing.
    ms_all = hud.get('missions') or ()
    # Hierarchie: offene Auftraege zuerst, max. 2 Zeilen, Rest als Zaehler.
    _rank = {'open': 0, 'failed': 1, 'done': 2}
    ms_sorted = sorted(ms_all, key=lambda m: _rank.get(m.get('state', 'done' if m.get('done') else 'open'), 0))
    ms = ms_sorted[:2]
    ms_hidden = len(ms_sorted) - len(ms)
    exit_open = hud.get('exit_open')
    ex = hud.get('mission_exit') or {}
    if (ms_all or exit_open or ex) and not (_ban and _ban[2] < 3.5):  # Banner zuerst, Panel danach
        dlines = ()
        for m in ms:
            if m.get('state', 'done' if m.get('done') else 'open') == 'open' and m.get('desc'):
                _dl = _wrap(m['desc'], 13, 282)
                dlines = _dl[:2]
                if len(_dl) > 2:
                    dlines[-1] = dlines[-1].rstrip(' .') + ' …'
                break
        h = 12 + 36 * len(ms) + ((2 + 16 * len(dlines)) if dlines else 0) + (18 if ms_hidden else 0) + 34
        mfa = fade.get('missions', 1.0)
        if _ban and _ban[2] < 3.5:
            mfa = min(mfa, 0.30)  # Banner spricht zuerst, Panel tritt zurueck
        panel = _panel_surf(340, h, PANEL, _hud_panel_alpha(205, bool(exit_open)),
                            (90, 150, 100) if exit_open else (70, 90, 130))
        if mfa < 0.97:
            _blit_a(ui, panel, (12, 12), int(255 * mfa))
        else:
            blit(panel, (12, 12))
        y = 18
        shown = False
        for m in ms:
            state = m.get('state', 'done' if m.get('done') else 'open')
            if state == 'done':
                fill((70, 200, 110), (22, y + 3, 13, 13))
                pygame.draw.lines(ui, (10, 40, 20), False,
                                  ((24, y + 10), (27, y + 13), (33, y + 5)), 2)
                title_col, detail_col = (120, 200, 140), (105, 175, 125)
            elif state == 'failed':
                fill((150, 45, 45), (22, y + 3, 13, 13))
                pygame.draw.lines(ui, (255, 225, 225), False,
                                  ((24, y + 5), (33, y + 14)), 2)
                pygame.draw.lines(ui, (255, 225, 225), False,
                                  ((33, y + 5), (24, y + 14)), 2)
                title_col, detail_col = (255, 150, 140), (230, 130, 120)
            else:
                pygame.draw.rect(ui, (255, 220, 90), (22, y + 3, 13, 13), 2)
                pygame.draw.circle(ui, (255, 220, 90), (28, y + 9), 2)
                title_col, detail_col = WHITE, DIM
            s = _render_fit(m.get('title', ''), 298, 15, title_col, True, min_size=11)
            blit(s, (42, y), (0, 0, 298, 22))
            if state == 'done':
                fill((110, 220, 140, 220), (42, y + 10, min(298, s.get_width()), 1))
            bits = [m['detail']] if m.get('detail') else []
            if m.get('dist_m') is not None:
                bits.append('%dm' % m['dist_m'])
            if m.get('reward_text'):
                bits.append(m['reward_text'])
            if bits:
                blit(_render_fit(' · '.join(bits), 298, 12, detail_col, False, min_size=9),
                     (42, y + 19), (0, 0, 298, 18))
            y += 36
            if not shown and state == 'open' and dlines:
                shown = True
                for ln in dlines:
                    blit(_render(ln, 13, DIM, False), (42, y - 3), (0, 0, 298, 20))
                    y += 16
                y += 2
        if ms_hidden:
            blit(_render('+ %d weitere Aufträge' % ms_hidden, 12, DIM, False), (42, y - 2), (0, 0, 298, 18))
            y += 18
        line = ex.get('line') or ('→ Zum Aufzug!' if exit_open else '')
        if line:
            fy = y + 3
            if exit_open:
                pygame.draw.polygon(ui, (90, 255, 140),
                                    ((24, fy + 12), (30, fy + 2), (36, fy + 12)))
                fill((90, 255, 140), (28, fy + 10, 4, 7))
                col = (150, 255, 180)
            else:
                pygame.draw.rect(ui, (170, 180, 205), (23, fy + 7, 14, 10), 2)
                pygame.draw.arc(ui, (170, 180, 205), (25, fy, 10, 12), 0, 3.15, 2)
                col = (190, 200, 225)
            blit(_render(line, 14, col, True), (44, fy), (0, 0, 296, 20))
            if ex.get('holding'):
                fill((35, 55, 45), (44, fy + 21, 292, 5))
                fill((90, 255, 140), (44, fy + 21,
                                      int(292 * max(0.0, min(1.0, ex.get('frac', 0.0)))), 5))
    # ---- district / floor (top-centre)
    head = _render('%s · Ebene %d/%d' % (hud.get('district', ''), hud.get('floor', 1), TOTAL_FLOORS), 16, (215, 222, 245), True)
    ln = hud.get('level_name')
    sub = _render(ln, 13, DIM, False) if ln else None
    _ban0=hud.get('banner')
    if not (_ban0 and _ban0[2] < 3.5):
        if split:
            blit(head, (628 - head.get_width(), 8))
            if sub: blit(sub, (628 - sub.get_width(), 28))
        else:
            blit(head, (640 - head.get_width() // 2, 8))
            if sub: blit(sub, (640 - sub.get_width() // 2, 28))
    # ---- credits / continues (top-right)
    blit(_panel_surf(170, 58, PANEL, _hud_panel_alpha(205), (120, 100, 50)), (W - 182, 10))
    blit(_icon('credits'), (W - 46, 13))
    cs = _render(str(hud.get('credits', 0)), 20, AMBER, True)
    blit(cs, (W - 52 - cs.get_width(), 15))
    ks = _render('Klon-Chips: %d' % hud.get('continues', 0), 14, (190, 200, 225), False)
    blit(ks, (W - 20 - ks.get_width(), 44))
    # ---- boss
    boss = hud.get('boss')
    if boss and not (_ban and _ban[2] < 3.5):  # kein Doppel mit dem Ebenen-Banner
        bw, bx = (290, 334) if split else (520, 380)
        by = 78
        # Dark plate: name, numeric health, state and next threshold stay
        # readable over the arena instead of floating over bright neon.
        blit(_panel_surf(bw + 16, 88, PANEL, _hud_panel_alpha(218, True),
                         (150, 70, 80)), (bx - 8, by - 30))
        ns = _render(boss.get('name', ''), 19, (255, 110, 110), True)
        blit(ns, (bx, by - 25), (0, 0, bw - 118, 24))
        hs = _render(boss.get('hp_text', ''), 14, (255, 220, 220), True)
        blit(hs, (bx + bw - hs.get_width(), by - 23))
        fill((20, 8, 12, 230), (bx - 2, by - 2, bw + 4, 18))
        fr = boss.get('frac')
        if fr is None:
            fr = boss.get('hp', 0) / (boss.get('maxhp') or 1)
        fr = max(0.0, min(1.0, fr))
        for _seg in range(0,int(bw*fr),5): fill((225,40+int(45*_seg/max(1,bw)),60),(bx+_seg,by,min(4,int(bw*fr)-_seg),14))
        fill((255, 130, 140), (bx, by, int(bw * fr), 3))
        for k in range(1, 10):
            fill((20, 8, 12), (bx + bw * k // 10, by, 1, 14))
        # Real thresholds as shapes, not only colour: amber diamond =
        # summon, orange bar = rage, blue shield tick = phase 3.
        for th in boss.get('thresholds') or ():
            tx = bx + int(bw * max(0.0, min(1.0, th.get('frac', 0.0))))
            if th.get('kind') == 'summon':
                pygame.draw.polygon(ui, (255, 190, 70),
                                    ((tx, by + 1), (tx + 5, by + 7),
                                     (tx, by + 13), (tx - 5, by + 7)))
                fill((255, 190, 70), (tx, by, 1, 14))
            elif th.get('kind') == 'phase3':
                fill((110, 170, 255), (tx - 1, by - 5, 3, 23))
                pygame.draw.polygon(ui, (110, 170, 255),
                                    ((tx - 5, by - 8), (tx + 5, by - 8),
                                     (tx, by - 2)))
            else:
                fill((255, 120, 50), (tx - 1, by - 4, 3, 22))
        pygame.draw.rect(ui, (255, 90, 100), (bx - 2, by - 2, bw + 4, 18), 1)
        _bcol = {'guard': (140, 190, 255), 'rest': (140, 255, 180),
                 'attack': (255, 180, 110), 'stun': (210, 170, 255)}.get(
                     boss.get('state'), (235, 220, 220))
        blit(_render(boss.get('line', ''), 14, _bcol, True),
             (bx, by + 19), (0, 0, bw, 20))
        blit(_render(boss.get('next', ''), 13, (190, 200, 225), False),
             (bx, by + 38), (0, 0, bw, 18))
    # ---- toasts
    msgs = hud.get('messages')
    if msgs:
        y = (H - PH - 22) if split else (H - 14)
        for k in range(len(msgs) - 1, max(-1, len(msgs) - 4), -1):
            txt, col, age = msgs[k]
            if age < 0 or age >= 4.0:  # age<0: gestaffelter Hinweis wartet noch
                continue
            if type(col) is not tuple:
                col = tuple(col)[:3]
            lim = 600 if split else 548
            lines = _wrap(txt, 16, lim, True)[:2]
            if len(_wrap(txt, 16, lim, True)) > 2:
                lines[-1] = lines[-1].rstrip(' .') + ' …'
            s = _render(lines[0], 16, col, True)
            w = max(_render(ln, 16, col, True).get_width() for ln in lines)
            h = 20 * len(lines)
            cw = min(w, lim)
            x = (22 if split else 640 - cw // 2) + int((1-_ease_out(age/0.28))*18)
            y -= h + 6
            a = 255 if age < 3.0 else int(255 * (4.0 - age))
            bg = _panel_surf(cw + 20, h + 4, PANEL, _hud_panel_alpha(188), None)
            if a < 255:
                bg.set_alpha(a)
                s.set_alpha(a)
                blit(bg, (x - 10, y - 2))
                for li, ln in enumerate(lines): blit(_render(ln, 16, col, True), (x, y + li * 20))
                bg.set_alpha(255)
                s.set_alpha(255)
            else:
                blit(bg, (x - 10, y - 2))
                for li, ln in enumerate(lines): blit(_render(ln, 16, col, True), (x, y + li * 20))
    # ---- Geraeusch-Hinweise (Barrierefreiheit): unten mittig, ueber den Panels
    caps = hud.get('captions')
    if caps:
        cy = H - PH - 34
        for txt, age in reversed(caps[-3:]):
            if age >= 2.6:
                continue
            s = _render(txt, 15, (220, 235, 255), True)
            cw = s.get_width() + 18
            a = 255 if age < 2.0 else int(255 * (2.6 - age) / 0.6)
            bg = _panel_surf(cw, 24, (8, 12, 24), 200, (90, 140, 190))
            bg.set_alpha(a); s.set_alpha(a)
            blit(bg, (640 - cw // 2, cy - 24)); blit(s, (640 - s.get_width() // 2, cy - 20))
            bg.set_alpha(255); s.set_alpha(255)
            cy -= 28
    # ---- banner: cinematic lower-third language, scene stays visible
    ban = hud.get('banner')
    if ban:
        title, subt, age = ban
        if age < 3.5:
            a = int(255 * min(1.0, age / 0.45, (3.5 - age) / 0.8))
            cx = 320 if split else 640
            bw = 600 if split else 980
            by = 118 if split else 104
            band=_cinematic_band(bw,150 if not split else 124,248)
            _blit_a(ui,band,(cx-bw//2,by),a); _blit_a(ui,band,(cx-bw//2,by),int(a*0.55))
            # district as tracked eyebrow, level name as the authored title
            eyebrow=title.upper()
            _tracked(ui,eyebrow,(cx,by+28),15 if not split else 13,(150,220,255),5,True)
            main=(subt or title)
            ts=_render(main,54 if not split else 38,WHITE,True)
            if ts.get_width()>bw-90:
                ts=_scaled(ts,(bw-90,ts.get_height()*(bw-90)/ts.get_width()),True)
            rise=int((1-_ease_out(age/0.65))*14)
            _blit_a(ui,ts,(cx-ts.get_width()//2,by+48+rise),a)
            line_w=int(230*_ease_out(age/0.8)); yy=by+(122 if not split else 104)
            ui.fill(CYAN+(int(a*0.9),),(cx-line_w,yy,line_w,2)); ui.fill(MAGENTA+(int(a*0.8),),(cx,yy,line_w,2))
