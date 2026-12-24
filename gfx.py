"""NEON FROST - sprite facade: wraps sprites_world / sprites_chars with caching + safe fallbacks."""
import math
import pygame
import const as C

try:
    import sprites_world as SW
except Exception as e:  # pragma: no cover
    print('sprites_world missing:', e)
    SW = None
try:
    import sprites_chars as SC
except Exception as e:  # pragma: no cover
    print('sprites_chars missing:', e)
    SC = None

_cache = {}
_MISS = object()


def init():
    for m in (SW, SC):
        if m is not None:
            try:
                m.init()
            except Exception as e:
                print('sprite init failed:', m.__name__, e)


def _ph(w, h, col):
    s = pygame.Surface((w, h), pygame.SRCALPHA)
    s.fill(col)
    pygame.draw.rect(s, (0, 0, 0), s.get_rect(), 1)
    return s


def _get(mod, fn, args, fb):
    key = (fn, args)
    v = _cache.get(key, _MISS)
    if v is not _MISS:
        return v
    v = _MISS
    if mod is not None:
        try:
            v = getattr(mod, fn)(*args)
        except Exception:
            v = _MISS
    if v is _MISS:
        v = fb() if callable(fb) else fb
    _cache[key] = v
    return v


_FLOOR_COL = {C.T_VOID: (0, 0, 0), C.T_STREET: (52, 54, 66), C.T_SIDEWALK: (96, 98, 112), C.T_SNOW: (200, 210, 228),
              C.T_ICE: (150, 200, 230), C.T_FLOOR_HOME: (120, 90, 70), C.T_FLOOR_BAR: (60, 40, 70), C.T_FLOOR_SHOP: (110, 110, 100),
              C.T_FLOOR_OFFICE: (90, 96, 110), C.T_FLOOR_LAB: (150, 180, 180), C.T_FLOOR_VAULT: (100, 104, 116),
              C.T_FLOOR_FACTORY: (88, 84, 80), C.T_RUBBLE: (80, 76, 74), C.T_DOOR_OPEN: (70, 80, 90)}
_WALL_COL = {C.T_WALL: (120, 110, 130), C.T_WALL_STEEL: (90, 100, 120), C.T_WINDOW: (110, 190, 220),
             C.T_DOOR: (60, 160, 90), C.T_DOOR_LOCKED: (180, 60, 60)}


def floor(tid, x, y):
    if SW is not None:
        try:
            return SW.floor(tid, x, y)
        except Exception:
            pass
    return _get(None, 'floor_fb', (tid,), lambda: _ph(C.TILE, C.TILE, _FLOOR_COL.get(tid, (255, 0, 255))))


def set_district(d):
    """area D: choose the tile/prop look of a district (0..4); world.World calls it before it builds its surfaces"""
    if SW is not None:
        try:
            SW.set_theme(d)
        except Exception as e:
            print('set_district failed:', e)


def wall_top(tid, n, e, s, w, x=0, y=0):
    if SW is not None:
        try:
            return SW.wall_top(tid, n, e, s, w, x, y)
        except Exception:
            pass
    return _get(None, 'wall_top_fb', (tid,), lambda: _ph(C.TILE, C.TILE, _WALL_COL.get(tid, (255, 0, 255))))


def wall_face(tid, x, y=0):
    if SW is not None:
        try:
            return SW.wall_face(tid, x, y)
        except Exception:
            pass
    col = tuple(int(c * 0.6) for c in _WALL_COL.get(tid, (255, 0, 255)))
    return _get(None, 'wall_face_fb', (tid,), lambda: _ph(C.TILE, C.WALL_H, col))


def prop(kind, variant=0):
    if SW is not None:      # SW caches itself (per district theme)
        try:
            return SW.prop(kind, variant)
        except Exception:
            pass
    return _get(None, 'prop_fb', (kind,), lambda: _ph(36, 44, (150, 120, 90)))


def prop_glow(kind, variant=0):
    if SW is not None:
        try:
            return SW.prop_glow(kind, variant)
        except Exception:
            pass
    return None


def prop_destroyed(kind, variant=0):
    return _get(SW, 'prop_destroyed', (kind, variant), lambda: _ph(30, 16, (60, 55, 50)))


def decal(name, variant=0):
    return _get(SW, 'decal', (name, variant), lambda: _ph(20, 12, (90, 10, 20, 160)))


def shadow(w, h):
    def fb():
        s = pygame.Surface((w, h), pygame.SRCALPHA)
        pygame.draw.ellipse(s, (0, 0, 0, 90), s.get_rect())
        return s
    return _get(SW, 'shadow', (w, h), fb)


def _char_fb(name):
    w, h = (112, 128) if name == 'krampus' else (128, 144) if name == 'nikolaus' else (56, 64)
    def fb():
        s = pygame.Surface((w, h), pygame.SRCALPHA)
        col = (90 + hash(name) % 150, 90 + hash(name + 'g') % 150, 90 + hash(name + 'b') % 150)
        pygame.draw.ellipse(s, col, (w // 2 - 12, h - 40, 24, 36))
        pygame.draw.circle(s, (230, 200, 170), (w // 2, h - 46), 9)
        return s
    return fb


def char(name, facing, frame):
    return _get(SC, 'char', (name, facing, frame), _char_fb(name))


def char_glow(name, facing, frame):
    return _get(SC, 'char_glow', (name, facing, frame), None)


def _white(src):
    m = pygame.mask.from_surface(src)
    return m.to_surface(setcolor=(255, 255, 255, 150), unsetcolor=(0, 0, 0, 0))


def char_white(name, facing, frame):
    return _get(None, 'char_white', (name, facing, frame), lambda: _white(char(name, facing, frame)))


def civilian(i, facing, frame):
    return _get(SC, 'civilian_variant', (i, facing, frame), lambda: char('civilian', facing, frame))


def corpse(name):
    return _get(SC, 'corpse', (name,), lambda: _ph(40, 20, (90, 30, 40)))


def hero(brother, cls, facing, frame):
    return _get(SC, 'hero', (brother, cls, facing, frame), lambda: char(cls, facing, frame))


def hero_glow(brother, cls, facing, frame):
    return _get(SC, 'hero_glow', (brother, cls, facing, frame), lambda: char_glow(cls, facing, frame))


def hero_white(brother, cls, facing, frame):
    return _get(None, 'hero_white', (brother, cls, facing, frame), lambda: _white(hero(brother, cls, facing, frame)))


def hero_corpse(brother, cls):
    return _get(SC, 'hero_corpse', (brother, cls), lambda: corpse(cls))


def weapon(name):
    return _get(SC, 'weapon', (name,), lambda: _ph(24, 8, (60, 60, 70)))


def weapon_glow(name):
    return _get(SC, 'weapon_glow', (name,), None)


def weapon_rot(name, angle, glow=False):
    """Weapon sprite rotated to `angle` (radians); returns (surface, pivot offset from surface topleft)."""
    step = int(round(angle / (math.pi * 2) * 32)) % 32
    key = ('wrot', name, step, glow)
    v = _cache.get(key, _MISS)
    if v is not _MISS:
        return v
    base = weapon_glow(name) if glow else weapon(name)
    if base is None:
        _cache[key] = None
        return None
    a = step / 32 * math.pi * 2
    flip = math.cos(a) < 0
    src = pygame.transform.flip(base, False, True) if flip else base
    w, h = src.get_size()
    # put the pivot (left-centre) at the centre of a padded canvas so rotation keeps it fixed
    pad = pygame.Surface((w * 2, h * 2 + 2), pygame.SRCALPHA)
    pad.blit(src, (w, (h * 2 + 2) // 2 - h // 2))
    rot = pygame.transform.rotate(pad, -math.degrees(a))
    v = (rot, (rot.get_width() // 2, rot.get_height() // 2))
    _cache[key] = v
    return v


def icon(name):
    return _get(SC, 'icon', (name,), lambda: _ph(28, 28, (200, 200, 90)))


def icon_tinted(name, color):
    def fb():
        s = icon(name).copy()
        t = pygame.Surface(s.get_size(), pygame.SRCALPHA)
        t.fill((*color, 255))
        s.blit(t, (0, 0), special_flags=pygame.BLEND_RGBA_MULT)
        return s
    return _get(None, 'icon_tint', (name, tuple(color)), fb)


def marker(name):
    def fb():
        s = pygame.Surface((24, 24), pygame.SRCALPHA)
        col = {'p1': (80, 230, 255), 'p2': (255, 80, 220), 'objective': (255, 220, 60), 'exit': (90, 255, 120),
               'downed': (255, 60, 60), 'alert': (255, 60, 60), 'question': (255, 220, 60)}.get(name, (255, 255, 255))
        pygame.draw.polygon(s, col, [(4, 4), (20, 4), (12, 20)])
        return s
    return _get(SC, 'marker', (name,), fb)


def hat_santa():
    def fb():
        s = pygame.Surface((22, 16), pygame.SRCALPHA)
        pygame.draw.polygon(s, (220, 30, 40), [(2, 13), (11, 1), (20, 13)])
        pygame.draw.rect(s, (245, 245, 250), (1, 12, 20, 4))
        pygame.draw.circle(s, (245, 245, 250), (12, 2), 2)
        return s
    return _get(SC, 'hat_santa', (), fb)


def head_top(name):
    try:
        return SC.HEAD_TOP.get(name)
    except Exception:
        return None


def class_color(cls):
    try:
        return tuple(SC.CLASS_COLOR[cls])
    except Exception:
        return {'runner': (80, 230, 255), 'hacker': (220, 90, 255), 'tank': (255, 150, 60), 'medic': (90, 255, 170),
                'ghost': (120, 160, 255), 'pyro': (255, 220, 60), 'santa': (255, 70, 70)}.get(cls, (255, 255, 255))


def char_size(name):
    return char(name, 'down', 0).get_size()
