"""NEON FROST - UI: title, intro, loadout select, campfire rest stop, pause, game over, victory, HUD.

Every screen: update(dt, mgr) -> result or None ; draw(frame, glow, ui, t).
frame = opaque background layer, glow = additive emissive layer, ui = crisp SRCALPHA layer.
Art (sprites_chars / sprites_world) and audio are imported lazily; placeholders are used until they exist.
"""
import os
import json
import math
import time
import random
import datetime
import importlib

import pygame

from const import W, H, TOTAL_FLOORS
import data
from inputs import CONTROLS_HELP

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
    try:
        with open(SAVE_PATH, 'r', encoding='utf-8') as fh:
            d = json.load(fh)
        if isinstance(d, dict):
            for k, v in (d.get('secrets') or {}).items():
                SECRETS[k] = bool(v)
    except Exception:
        pass


def save_secrets():
    try:
        os.makedirs(os.path.dirname(SAVE_PATH), exist_ok=True)
        with open(SAVE_PATH, 'w', encoding='utf-8') as fh:
            json.dump({'secrets': SECRETS}, fh)
    except Exception:
        pass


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
_GLYPH_FB = {'←': '<', '→': '->', '∞': 'oo', '✓': 'ok', '–': '-', '…': '...', '▲': '^', '▼': 'v'}


def _font_path(mono):
    if mono not in _FONT_PATH:
        names = ('consolas', 'lucidaconsole', 'couriernew') if mono else ('bahnschrift', 'segoeui', 'verdana', 'arial', 'consolas')
        p = None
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
    key = (string, size, color, bold, shadow, mono)
    s = _TEXT.get(key)
    if s is None:
        if len(_TEXT) > 3500:
            _TEXT.clear()
        s = _render_raw(string, size, color, bold, shadow, mono)
        _TEXT[key] = s
    return s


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
        s.fill((color[0], color[1], color[2], alpha))
        if border:
            b = (border[0], border[1], border[2])
            pygame.draw.rect(s, b + (150,), (0, 0, w, h), 1)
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
    key = (string, size, maxw, bold)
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

    def update(self, m):
        n = len(self.entries)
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
        for i, e in enumerate(self.entries):
            cy = y + i * step
            if i == self.sel:
                r = pygame.Rect(cx - width // 2, cy - step // 2 + 4, width, step - 8)
                panel(ui, r, (16, 30, 52), 200, color)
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
        rows = CONTROLS_HELP.get(key, [])
        panel(ui, (x, y0, w, 62 + len(rows) * 32), PANEL, 225, col)
        text(ui, title, (x + w // 2, y0 + 10), 26, col, 'midtop', bold=True)
        ui.fill(col + (120,), (x + 20, y0 + 46, w - 40, 1))
        for i, (a, b) in enumerate(rows):
            yy = y0 + 56 + i * 32
            text(ui, a, (x + 24, yy), 19, AMBER, bold=True)
            text(ui, b, (x + 196, yy), 19, WHITE)
    nrow = max(len(CONTROLS_HELP.get(cols[0][0], [])), len(CONTROLS_HELP.get('pad', [])), 12)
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
        text(ui, 'Ebene %s   ·   Spielzeit %s' % (self.info.get('floor', '?'), self.info.get('label', '').split(', ')[-1]),
             (W // 2, 104), 22, AMBER, 'center', bold=True)
        n = len(self.players)
        for i, q in enumerate(self.players[:2]):
            w, h = 480, 330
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
            text(ui, 'LP %d / %d' % (q.get('hp', 0), q.get('maxhp', 0)), (x + 166, y + 104), 18, (255, 150, 150))
            text(ui, '%d Implantate' % len(q.get('mods') or []), (x + 166, y + 128), 18, (200, 208, 230))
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
                _blit_a(ui, sf, (x + w // 2 - sf.get_width() // 2, y + 252), a)
                text(ui, 'Tastatur + Maus oder Controller', (x + w // 2, y + 296), 16, DIM, 'center')
            else:
                try:
                    lab = self._label(d)
                except Exception:
                    lab = str(d)
                panel(ui, (x + 18, y + 244, w - 36, 36), (14, 60, 34), 235, GREEN)
                text(ui, lab, (x + w // 2, y + 262), 20, GREEN, 'center', bold=True)
                if n > 1:
                    text(ui, 'Links / Rechts: Bruder tauschen    Esc / B: Abgeben', (x + w // 2, y + 302), 15, DIM, 'center')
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
        self.acts = (['continue'] if self.save else []) + ['play', 'stats', 'controls', 'quit']
        names = {'continue': 'Fortsetzen (%s)' % (self.save or {}).get('label', ''), 'play': 'Neues Spiel' if self.save else 'Spielen',
                 'stats': 'Statistik', 'controls': 'Steuerung', 'quit': 'Beenden'}
        self.menu = _Menu([names[a] for a in self.acts])
        self.ask = _Menu(['Nein, zurück', 'Ja, neues Spiel beginnen'])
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
        if act in ('controls', 'stats'):
            self.state = act
        elif act == 'quit':
            return 'quit'
        return None

    def draw(self, frame, glow, ui, t):
        self.sky.draw(frame, glow, t)
        self.snow.draw(frame, t)
        if self.state == 'controls':
            text(ui, 'STEUERUNG', (W // 2, 70), 52, WHITE, 'center', bold=True)
            _draw_controls(ui, t, 130)
            return
        if self.state == 'stats':
            _draw_profile(ui, glow, t)
            return
        if self.state == 'confirm':
            panel(ui, (W // 2 - 330, 210, 660, 300), PANEL, 235, AMBER)
            text(ui, 'Laufenden Spielstand überschreiben?', (W // 2, 258), 32, AMBER, 'center', bold=True)
            text(ui, (self.save or {}).get('label', ''), (W // 2, 304), 22, WHITE, 'center')
            text(ui, 'Er wird gelöscht, sobald das neue Spiel beginnt.', (W // 2, 336), 17, DIM, 'center')
            self.ask.draw(ui, glow, W // 2, 396, t, 24, 50, AMBER, 460)
            return
        logo = _logo()
        lg = _logo_glow()
        if logo.get_width() > 900 or logo.get_height() > 220:
            k = min(900 / logo.get_width(), 220 / logo.get_height())
            lg = _scaled(lg, (lg.get_width() * k, lg.get_height() * k), True)
            logo = _scaled(logo, (logo.get_width() * k, logo.get_height() * k), True)
        cy = 150 + int(math.sin(t * 1.3) * 3)
        glow.blit(lg, lg.get_rect(center=(W // 2, cy)))
        ui.blit(logo, logo.get_rect(center=(W // 2, cy)))
        text(ui, 'Singleplayer oder Koop - eine Stadt, mehrere Jahre', (W // 2, 262), 26, (205, 220, 245), 'center')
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
        _backdrop(frame, glow, (W // 2 - wide // 2, 330, wide, 26 + n * step), (6, 8, 18), 185, (50, 70, 110))
        self.menu.draw(ui, glow, W // 2, 343 + step // 2, t, 30 if n <= 3 else 25, step, CYAN, wide - 60)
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
        _backdrop(frame, glow, (110, 120, 1060, 440), (6, 8, 18), 185, (60, 90, 130))
        self.tw.draw(ui, 150, 150)
        text(ui, 'Enter / A: Weiter     Esc / B: Überspringen', (W - 24, H - 16), 16, DIM, 'bottomright')


# ================================================================ select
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
        """Q / Y: Heiligabend-Modus, M / Back: Goldspur - only after the first win"""
        if self.heat_max <= 0:
            return
        try:
            if inp.switch_p:
                self.heat = (self.heat + 1) % (self.heat_max + 1)
                _lazy('meta').set_opt('heat', self.heat)
                _sfx('ui_move')
            if inp.map_p:
                self.gold = not self.gold
                _lazy('meta').set_opt('gold', self.gold)
                _sfx('ui_move')
        except Exception:
            pass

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
                    import settings; self.season=settings.cycle('season',[k for k,_ in settings.SEASONS],1); _sfx('ui_move')
                except Exception: pass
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
        _backdrop(frame, glow, (x, y, w, h), PANEL, 232, col)
        pygame.draw.rect(glow, _mul(col, 0.4), (x, y, w, h), 2)
        text(ui, 'SPIELER %d' % (i + 1), (x + 18, y + 10), 18, pcol, bold=True)
        text(ui, s['label'], (x + w - 18, y + 12), 16, DIM, 'topright')
        bro = s['brother']
        ui.blit(_scaled(_portrait(bro, cls), (128, 128)), (x + 18, y + 42))
        pygame.draw.rect(ui, col, (x + 17, y + 41, 130, 130), 1)
        bx = x + 166
        b = data.BROTHERS.get(bro, {'name': bro, 'nick': ''})
        r = text(ui, b['name'], (bx, y + 36), 40, WHITE, bold=True)
        text(ui, b['nick'], (r.right + 12, y + 56), 20, DIM)
        if not s['ready']:
            hx = x + w - 150
            pygame.draw.polygon(ui, DIM, [(hx, y + 62), (hx + 6, y + 52), (hx + 12, y + 62)])
            pygame.draw.polygon(ui, DIM, [(hx, y + 66), (hx + 6, y + 76), (hx + 12, y + 66)])
            text(ui, 'Bruder tauschen', (hx + 18, y + 55), 15, DIM)
        k = int(3 * (0.5 + 0.5 * math.sin(t * 5))) if not s['ready'] else 0
        pygame.draw.polygon(ui, col, [(bx + 10 - k, y + 96), (bx - k, y + 106), (bx + 10 - k, y + 116)])
        r = text(ui, c['name'], (bx + 22, y + 88), 30, col, bold=True)
        pygame.draw.polygon(ui, col, [(r.right + 10 + k, y + 96), (r.right + 20 + k, y + 106), (r.right + 10 + k, y + 116)])
        nw = int(self.cwins.get(cls, 0) or 0)       # C: medals = wins with this class
        for j in range(min(nw, 5)):
            _star(ui, r.right + 44 + j * 20, y + 106, 8, (255, 214, 110))
        if nw > 5:
            text(ui, '×%d' % nw, (r.right + 44 + 5 * 20, y + 96), 16, (255, 214, 110), bold=True)
        for j, (lab, val, frac, bc) in enumerate((('LP', c['hp'], c['hp'] / 150.0, (255, 95, 100)),
                                                   ('Tempo', c['speed'], (c['speed'] - 170) / 100.0, (90, 235, 215)))):
            yy = y + 132 + j * 22
            text(ui, lab, (bx, yy), 15, DIM)
            ui.fill((30, 34, 54, 230), (bx + 58, yy + 5, 170, 9))
            ui.fill(bc, (bx + 58, yy + 5, int(170 * max(0.05, min(1.0, frac))), 9))
            text(ui, str(val), (bx + 238, yy), 15, WHITE, bold=True)
        yy = y + 186
        ui.fill(col + (90,), (x + 18, yy - 6, w - 36, 1))
        text(ui, 'STARTAUSRÜSTUNG', (x + 18, yy), 13, DIM, bold=True)
        gx = x + 18
        for wk in (c.get('gun'), c.get('melee')):
            if wk and wk in data.WEAPONS:
                ui.blit(_icon(wk), (gx, yy + 20))
                text(ui, data.WEAPONS[wk]['name'], (gx + 34, yy + 24), 18, WHITE)
                gx += 262
        gx = x + 18
        items = c.get('items') or []
        if items:
            seen = []
            for it in items:
                if it not in seen:
                    seen.append(it)
            for it in seen:
                n = items.count(it)
                nm = data.ITEMS.get(it, {}).get('name', it) + (' x%d' % n if n > 1 else '')
                ui.blit(_icon(it), (gx, yy + 54))
                r = text(ui, nm, (gx + 34, yy + 58), 17, (210, 218, 240))
                gx = r.right + 22
        else:
            text(ui, 'Keine Items', (gx, yy + 58), 16, (100, 108, 135))
        yy = y + 284
        ui.fill(col + (90,), (x + 18, yy - 6, w - 36, 1))
        text(ui, 'FÄHIGKEIT', (x + 18, yy + 3), 13, DIM, bold=True)
        r = text(ui, c['aname'], (x + 104, yy - 2), 21, col, bold=True)
        text(ui, 'Abklingzeit %gs' % c.get('cd', 0), (x + w - 18, yy + 2), 14, DIM, 'topright')
        ly = yy + 28
        _al = _wrap(c['adesc'], 16, w - 40)
        _af = 16 if len(_al) <= 3 else 14
        if len(_al) > 3: _al = _wrap(c['adesc'], _af, w - 40)[:4]
        for ln in _al:
            text(ui, ln, (x + 18, ly), _af, WHITE)
            ly += 21 if _af == 16 else 17
        yy = y + 384
        ui.fill(col + (90,), (x + 18, yy - 6, w - 36, 1))
        text(ui, 'PASSIV', (x + 18, yy + 2), 13, DIM, bold=True)
        ly = yy + 22
        for ln in _wrap(c['passive'], 16, w - 40)[:3]:
            text(ui, ln, (x + 18, ly), 16, (205, 214, 238))
            ly += 21
        if s['ready']:
            panel(ui, (x + 18, y + h - 48, w - 36, 36), (14, 60, 34), 235, GREEN)
            text(ui, 'BEREIT', (x + w // 2, y + h - 30), 22, GREEN, 'center', bold=True)
            pygame.draw.rect(glow, (30, 110, 60), (x + 18, y + h - 48, w - 36, 36), 2)
        else:
            text(ui, 'Links / Rechts: Klasse    Enter / A: Bereit    Esc / B: Verlassen', (x + w // 2, y + h - 30), 15, DIM, 'center')

    def draw(self, frame, glow, ui, t):
        self.sky.draw(frame, glow, t)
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
        panel(ui,(W//2-430,636,860,28),PANEL,242,CYAN)
        text(ui,'Jahreszeit: %s  ·  X / Steuerkreuz ↑↓ wechseln'%sname,(W//2,650),16,(190,230,255),'center',bold=True)
        panel(ui,(36,668,W-72,28),PANEL,242,None)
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
            text(ui, '%s - %s' % (nm, 'Upgrade gewählt' if done else 'wähle ein Cyber-Upgrade'), (ax + aw // 2, 116), 19,
                 GREEN if done else pcol, 'center', bold=True)
            for j, key in enumerate(offers):
                mod = data.MODS[key]
                mc = tuple(mod.get('color', CYAN))
                cx, cy, ch = ax + j * (cw + gap), 136, 204
                sel = j == self.cur[i]
                picked = self.chosen[i] == key
                faded = done and not picked
                panel(ui, (cx, cy, cw, ch), (14, 18, 34) if not sel else (22, 28, 50), 170 if faded else 246,
                      GREEN if picked else mc if sel else (70, 80, 110))
                ic = _tinted(_icon('mod'), mc, 1.5)
                ui.blit(_dimmed(ic, 90) if faded else ic, (cx + cw // 2 - ic.get_width() // 2, cy + 10))
                ly = cy + 58
                for ln in _wrap(mod['name'], 17, cw - 16, True)[:2]:
                    text(ui, ln, (cx + cw // 2, ly), 17, _mul(mc, 0.5) if faded else mc, 'midtop', bold=True)
                    ly += 21
                ly += 4
                _dl = _wrap(mod['desc'], 15, cw - 20); _df = 15
                if len(_dl) > 5:
                    _df = 13; _dl = _wrap(mod['desc'], _df, cw - 20)[:6]
                for ln in _dl:
                    text(ui, ln, (cx + cw // 2, ly), _df, (110, 116, 140) if faded else (215, 222, 242), 'midtop')
                    ly += 18 if _df == 15 else 15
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
            text(ui, 'Enter / A: Weiter     Esc / B: Überspringen', (W - 24, H - 16), 16, DIM, 'bottomright')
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
                for j, key in enumerate(('a', 'b')):
                    x = W // 2 - 430 + j * 450
                    sel = any(self.votes[i] is None and self.vote_cur[i] == j for i in range(len(self.players)))
                    panel(ui, (x, 230, 410, 150), (22, 28, 50) if sel else (14, 18, 34), 246, AMBER if sel else (70, 80, 110))
                    for k, ln in enumerate(_wrap(e[key], 19, 380, True)[:2]):
                        text(ui, ln, (x + 205, 248 + k * 24), 19, WHITE, 'center', bold=True)
                    for k, ln in enumerate(_wrap(e['d' + key], 15, 380)[:3]):
                        text(ui, ln, (x + 205, 306 + k * 19), 15, DIM, 'center')
                for i, p in enumerate(self.players):
                    nm = p.get('name') or data.BROTHERS.get(p.get('brother'), {}).get('name', 'Spieler')
                    text(ui, '%s: %s' % (nm, 'gewählt' if self.votes[i] is not None else 'Links/Rechts + Enter/A'), (W // 2, 410 + i * 24), 16, CYAN if i == 0 else MAGENTA, 'center')
                text(ui, 'Einigkeit stärkt Vertrauen. Streit bleibt in der Stadt sichtbar.', (W - 24, H - 16), 16, DIM, 'bottomright')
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
    def __init__(self):
        self.menu = _Menu(['Weiter', 'Optionen', 'Steuerung', 'Ebene neu starten', 'Zum Hauptmenü'])
        self.opt = _Menu(['']*18+['Zurück'])
        self.n_opt = len(self.opt.entries) - 1          # rows that change a setting; the last row is 'Zurück'
        self.state = 'menu'
        self.first = True
        self._opt_labels()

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
        except Exception:
            e[0:18]=['Zoom','Bildschirm','Sitzplatz','Übergang','Zoom im Split','Fadenkreuz','Grafik-Preset','Licht','Schatten','Partikel','Neon','Sichtdistanz (nur Bild)','Nachbearbeitung','Atmosphäre','Render-Skalierung','Jahreszeit','2.5D-Tiefe','Vorberechnetes Licht']

    def _opt_change(self, row, d):
        try:
            import settings
            if row == 0:
                z = settings.get('zoom')
                settings.set('zoom', settings.zoom_step(z, d if d else 0))
            elif row == 1:
                settings.cycle('screen', [k for k, _ in settings.SCREENS], d)
            elif row == 2:
                settings.cycle('seat', settings.SEATS, d)
            elif row == 3:
                settings.cycle('blend', [k for k, _, _ in settings.BLENDS], d)
            elif row == 4:
                settings.cycle('splitzoom', [k for k, _ in settings.SPLITZOOMS], d)
            elif row == 5:
                settings.cycle('cross', [k for k, _ in settings.CROSSES], d)
            elif row == 6:
                cur=settings.get('graphics'); opts=[k for k,_ in settings.GRAPHICS_PRESETS if k!='custom']
                settings.apply_graphics_preset(opts[(opts.index(cur)+d)%len(opts)] if cur in opts else 'high')
            elif 7 <= row <= 13:
                key=('gfx_light','gfx_shadow','gfx_particles','gfx_neon','gfx_view','gfx_post','gfx_atmosphere')[row-7]
                settings.set_graphics_option(key,(int(settings.get(key,2))+d)%4)
            elif row == 14:
                cur=float(settings.get('gfx_scale',1)); opts=list(settings.GFX_SCALES)
                settings.set_graphics_option('gfx_scale',opts[(opts.index(cur)+d)%len(opts)] if cur in opts else 1.0)
            elif row == 15:
                settings.cycle('season',[k for k,_ in settings.SEASONS],d)
            elif row in (16,17):
                key='gfx_depth' if row==16 else 'gfx_prebaked'
                settings.set_graphics_option(key,(int(settings.get(key,3))+d)%4)
            _sfx('ui_move')
        except Exception:
            pass
        self._opt_labels()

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
            if m.back_p or m.pause_p:
                self.state = 'menu'
                _sfx('ui_back')
                return None
            if self.opt.sel < self.n_opt and (m.left_p or m.right_p):
                self._opt_change(self.opt.sel, 1 if m.right_p else -1)
            r = self.opt.update(m)
            if r == self.n_opt:
                self.state = 'menu'
            elif r is not None:
                self._opt_change(r, 1)
            return None
        if m.pause_p or m.back_p:
            _sfx('ui_back')
            return 'resume'
        r = self.menu.update(m)
        if r == 0:
            return 'resume'
        if r == 1:
            self.state = 'options'
            self.opt.sel = 0
            self._opt_labels()
        elif r == 2:
            self.state = 'controls'
        elif r == 3:
            return 'restart'
        elif r == 4:
            return 'menu'
        return None

    def draw(self, frame, glow, ui, t):
        if self.state == 'options':               # lighter veil: the players see zoom / split change behind the menu
            ui.blit(_panel_surf(W, H, (4, 6, 14), 70, None), (0, 0))
            panel(ui, (W // 2 - 330, 42, 660, 650), PANEL, 225, CYAN)
            text(ui, 'OPTIONEN · GRAFIK · JAHRESZEIT', (W // 2, 72), 30, CYAN, 'center', bold=True)
            ui.fill(MAGENTA + (200,), (W // 2 - 120, 94, 240, 2))
            self.opt.draw(ui, None, W // 2, 114, t, 18, 27, CYAN, 610)
            text(ui, '← → ändern · Niedrig hilft schwachen PCs · Jahreszeit wirkt ab nächster Ebene', (W // 2, 652), 15, DIM, 'center')
            text(ui, 'Sitzplatz = wer links sitzt · Sichtdistanz ändert nur das Bild, nicht die Gegner', (W // 2, 674), 13, DIM, 'center')
            return
        ui.blit(_panel_surf(W, H, (4, 6, 14), 175, None), (0, 0))
        if self.state == 'controls':
            text(ui, 'STEUERUNG', (W // 2, 60), 48, WHITE, 'center', bold=True)
            _draw_controls(ui, t, 110)
            return
        panel(ui, (W // 2 - 230, 130, 460, 450), PANEL, 235, CYAN)
        text(ui, 'PAUSE', (W // 2, 190), 60, CYAN, 'center', bold=True)
        ui.fill(MAGENTA + (200,), (W // 2 - 120, 230, 240, 2))
        self.menu.draw(ui, None, W // 2, 290, t, 26, 56, CYAN, 380)


# ================================================================ game over
class GameOverScreen:
    def __init__(self, stats, summary=None):
        self.stats = dict(stats or {})
        self.summary = summary if isinstance(summary, dict) and summary.get('rows') else None
        self.sky = _shared_sky('dark', 5, 0.03)
        self.snow = _Snow(70, 13)
        self.menu = _Menu(['Nochmal versuchen', 'Hauptmenü'])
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
        text(ui, 'ERLOSCHEN', (W // 2 + 4 + j, 112), 100, (60, 200, 230), 'center', shadow=False, bold=True)
        text(ui, 'ERLOSCHEN', (W // 2, 110), 100, (255, 60, 70), 'center', bold=True)
        _glow_text(glow, 'ERLOSCHEN', (W // 2 - 1, 109), 100, (255, 60, 70), 0.4)
        if self.summary:
            y = _draw_summary(ui, glow, self.summary, W // 2, 184, (255, 90, 100), t=t)
            if self.summary.get('profile'):
                text(ui, self.summary['profile'], (W // 2, y + 20), 17, (200, 208, 230), 'center')
                y += 26
        else:
            y = _draw_stats(ui, self.stats, W // 2, 190, (255, 90, 100))
        text(ui, 'Solange einer aufsteht, brennt das Licht weiter.', (W // 2, max(y + 34, 400)), 24, AMBER, 'center', bold=True)
        self.menu.draw(ui, glow, W // 2, max(y + 100, 480), t, 28, 56, AMBER, 400)


# ================================================================ victory
class VictoryScreen:
    def __init__(self, stats, lines, summary=None):
        self.stats = dict(stats or {})
        self.summary = summary if isinstance(summary, dict) and summary.get('rows') else None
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
            _backdrop(frame, glow, (W // 2 - 330, y + 20, 660, 92), (6, 8, 18), 190, AMBER)
            text(ui, 'Ein Spiel für zwei Brüder - gebaut an Heiligabend', (W // 2, y + 46), 22, WHITE, 'center')
            if self.end_t > 0.8 and int(t * 1.5) % 2 == 0:
                text(ui, 'Enter / A: Zurück zum Hauptmenü', (W // 2, y + 86), 17, (230, 220, 200), 'center')


# ================================================================ HUD
PW, PH = 344, 112
_BARBG = (28, 32, 50, 225)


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


def _hud_player(ui, p, i, t, dx=0, dy=0):
    mirror = i == 1
    x0 = (W - 12 - PW if mirror else 12) + dx
    y0 = H - 12 - PH + dy
    col = p.get('color') or (CYAN, MAGENTA)[i]
    if type(col) is not tuple or len(col) != 3:
        col = tuple(col)[:3]
    blit = ui.blit
    fill = ui.fill
    blit(_panel_surf(PW, PH, PANEL, 165, col), (x0, y0))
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
    if buffs:
        bs = _render(' '.join(buffs), 12, AMBER, True)
        blit(bs, (X(62 + nw + 8, bs.get_width()), y0 + 9), (0, 0, 262 - nw, 20) if not mirror else None)
    mods = p.get('mods')
    if mods:
        M = data.MODS
        for k, mk in enumerate(mods[:8]):
            mc = M.get(mk)
            fill(mc['color'] if mc else DIM, (X(8 + (k % 4) * 12, 10), y0 + 60 + (k // 4) * 12, 10, 10))
    maxhp = p.get('maxhp') or 1
    hp = p.get('hp', 0)
    bw = 272
    bx = X(62, bw)
    if p.get('downed'):
        pul = math.sin(t * 9) > 0
        solo = p.get('solo')
        msg = ('AM BODEN - Klon-Chip rettet dich' if p.get('continues',0)>0 else 'AM BODEN - kein Klon-Chip mehr') if solo else 'AM BODEN - Bruder muss helfen!'
        s = _render(msg, 17, (255, 90, 90) if pul else (255, 190, 190), True)
        blit(s, (X(62, s.get_width()), y0 + 30))
        fill(_BARBG, (bx, y0 + 60, bw, 14))
        fw = int(bw * max(0.0, min(1.0, p.get('revive_frac', 0.0))))
        if fw:
            fill((230, 40, 50), (bx + bw - fw if mirror else bx, y0 + 60, fw, 14))
        s = _render('Klon-Chip lädt ...' if solo and p.get('continues',0)>0 else ('Eine Ebene zurück oder Schluss' if solo else 'Interagieren halten zum Aufhelfen'), 13, DIM, False)
        blit(s, (X(62, s.get_width()), y0 + 82))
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
    fill(hc, (bx + bw - fw if mirror else bx, by, fw, 15))
    sh = p.get('shield') or 0
    if sh > 0:
        sw = int(bw * min(1.0, sh / maxhp))
        fill((110, 175, 255), (bx + bw - sw if mirror else bx, by, sw, 4))
        hs = _render('%d/%d +%d' % (hp, maxhp, sh), 13, (255, 255, 255), True)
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
    item = p.get('item')
    if item:
        fill((40, 46, 70, 200), (X(126, 32), ry - 2, 32, 32))
        blit(_icon(item), (X(128, 28), ry))
        cs = _render('x%d' % p.get('item_count', 1), 14, WHITE, True)
        blit(cs, (X(162, cs.get_width()), ry + 8))
    ab = p.get('ability', 1.0)
    ready = ab >= 1.0
    an = _render(p.get('ability_name', ''), 13, col if ready else DIM, ready)
    blit(an, (X(196, an.get_width()), ry - 2))
    fill(_BARBG, (X(196, 138), ry + 18, 138, 8))
    aw = int(138 * max(0.0, min(1.0, ab)))
    if ready:
        k = 0.75 + 0.25 * math.sin(t * 6)
        ac = (int(col[0] * k), int(col[1] * k), int(col[2] * k))
    else:
        ac = (col[0] // 2, col[1] // 2, col[2] // 2)
    fill(ac, (X(196, 138) + (138 - aw if mirror else 0), ry + 18, aw, 8))


def draw_hud(ui, hud, t):
    """In-game HUD on the ui layer. See module docs for the hud dict."""
    blit = ui.blit
    fill = ui.fill
    split = bool(hud.get('split'))
    players = hud.get('players') or ()
    seat = hud.get('seat') or (0, 1)                  # option 'Sitzplatz': seat[0] = index of the brother sitting left
    fade = hud.get('fade') or {}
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
    # ---- missions (top-left)
    ms = hud.get('missions') or ()
    exit_open = hud.get('exit_open')
    if ms:
        all_done = True
        nd = 0
        for m in ms:
            if not m.get('done'):
                all_done = False
                nd += 1
        dlines = ()
        if not all_done:
            for m in ms:
                if (not m.get('done')) and m.get('desc'):
                    dlines = _wrap(m['desc'], 13, 252)[:2]      # the hint of the next open mission, never cut off
                    break
        h = 12 + 22 * len(ms) + ((2 + 16 * len(dlines)) if dlines else 0) + (28 if all_done and exit_open else 0)
        mfa = fade.get('missions', 1.0)
        if mfa < 0.97:
            _blit_a(ui, _panel_surf(300, h, PANEL, 205, (70, 90, 130)), (12, 12), int(255 * mfa))
        else:
            blit(_panel_surf(300, h, PANEL, 205, (70, 90, 130)), (12, 12))
        y = 18
        shown = False
        for m in ms:
            if m.get('done'):
                fill((70, 200, 110), (22, y + 4, 12, 12))
                pygame.draw.lines(ui, (10, 40, 20), False, ((24, y + 10), (27, y + 13), (32, y + 6)), 2)
                s = _render(m.get('title', ''), 15, (120, 200, 140), False)
                blit(s, (42, y), (0, 0, 258, 24))
                fill((110, 220, 140, 220), (42, y + 10, min(258, s.get_width()), 1))
                y += 22
            else:
                pygame.draw.rect(ui, (200, 210, 235), (22, y + 4, 12, 12), 1)
                blit(_render(m.get('title', ''), 15, WHITE, True), (42, y), (0, 0, 258, 24))
                y += 22
                if not shown and m.get('desc'):
                    shown = True
                    for ln in dlines:
                        blit(_render(ln, 13, DIM, False), (42, y - 3), (0, 0, 258, 20))
                        y += 16
                    y += 2
        if all_done and exit_open:
            k = 0.5 + 0.5 * math.sin(t * 6)
            s = _render('→ Zum Aufzug!', 19, (255, int(170 + 60 * k) // 10 * 10, 90), True)
            blit(s, (22 + int(k * 4), y + 2))
    elif exit_open:
        blit(_panel_surf(300, 34, PANEL, 150, (70, 90, 130)), (12, 12))
        blit(_render('→ Zum Aufzug!', 19, AMBER, True), (22, 18))
    # ---- district / floor (top-centre)
    head = _render('%s · Ebene %d/%d' % (hud.get('district', ''), hud.get('floor', 1), TOTAL_FLOORS), 16, (215, 222, 245), True)
    ln = hud.get('level_name')
    sub = _render(ln, 13, DIM, False) if ln else None
    if split:
        blit(head, (628 - head.get_width(), 8))
        if sub:
            blit(sub, (628 - sub.get_width(), 28))
    else:
        blit(head, (640 - head.get_width() // 2, 8))
        if sub:
            blit(sub, (640 - sub.get_width() // 2, 28))
    # ---- credits / continues (top-right)
    blit(_panel_surf(170, 58, PANEL, 205, (120, 100, 50)), (W - 182, 10))
    blit(_icon('credits'), (W - 46, 13))
    cs = _render(str(hud.get('credits', 0)), 20, AMBER, True)
    blit(cs, (W - 52 - cs.get_width(), 15))
    ks = _render('Klon-Chips: %d' % hud.get('continues', 0), 14, (190, 200, 225), False)
    blit(ks, (W - 20 - ks.get_width(), 44))
    # ---- boss
    boss = hud.get('boss')
    if boss:
        bw, bx = (290, 334) if split else (520, 380)
        by = 78
        ns = _render(boss.get('name', ''), 19, (255, 110, 110), True)
        blit(ns, (bx + bw // 2 - ns.get_width() // 2, by - 24) if not split else (bx + bw - ns.get_width(), by - 22))
        fill((20, 8, 12, 230), (bx - 2, by - 2, bw + 4, 18))
        fr = max(0.0, min(1.0, boss.get('hp', 0) / (boss.get('maxhp') or 1)))
        fill((225, 40, 60), (bx, by, int(bw * fr), 14))
        fill((255, 130, 140), (bx, by, int(bw * fr), 3))
        for k in range(1, 10):
            fill((20, 8, 12), (bx + bw * k // 10, by, 1, 14))
        pygame.draw.rect(ui, (255, 90, 100), (bx - 2, by - 2, bw + 4, 18), 1)
    # ---- toasts
    msgs = hud.get('messages')
    if msgs:
        y = (H - PH - 22) if split else (H - 14)
        for k in range(len(msgs) - 1, max(-1, len(msgs) - 5), -1):
            txt, col, age = msgs[k]
            if age >= 4.0:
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
            x = 22 if split else 640 - cw // 2
            y -= h + 6
            a = 255 if age < 3.0 else int(255 * (4.0 - age))
            bg = _panel_surf(cw + 20, h + 4, PANEL, 150, None)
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
    # ---- banner
    ban = hud.get('banner')
    if ban:
        title, subt, age = ban
        if age < 3.5:
            a = int(255 * min(1.0, age / 0.35, (3.5 - age) / 0.7))
            cx = 320 if split else 640
            ts = _render(title, 40 if split else 58, WHITE, True)
            bw = min(600 if split else 1100, max(ts.get_width() + 80, 360))
            bg = _panel_surf(bw, 112 if not split else 92, (6, 8, 18), 150, CYAN)
            _blit_a(ui, bg, (cx - bw // 2, 140), a)
            _blit_a(ui, ts, (cx - ts.get_width() // 2, 148), a)
            if subt:
                ss = _render(subt, 18 if split else 22, AMBER, True)
                _blit_a(ui, ss, (cx - ss.get_width() // 2, 198 if split else 216), a)
