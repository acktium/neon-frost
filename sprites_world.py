"""NEON FROST - procedural environment art (floors, walls, props, decals).

Everything is generated in code at init() - no asset files.  Never calls convert().
API: init, floor, wall_top, wall_face, prop, prop_glow, prop_destroyed, decal, shadow
"""
import math
import random

import numpy as np
import pygame

from const import *  # noqa: F401,F403

_floors, _tops, _faces, _props, _glows, _wrecks, _decals, _shadows = {}, {}, {}, {}, {}, {}, {}, {}
_ready = False
OUT = (16, 14, 30)
SNOW = (226, 234, 248)
SNOW_HI = (250, 252, 255)
SNOW_SH = (168, 188, 228)
CYAN = (70, 235, 255)
MAGENTA = (255, 70, 210)
AMBER = (255, 184, 70)
GREEN = (90, 255, 150)
RED = (255, 64, 72)


# ------------------------------------------------------------------ helpers
def _S(w, h):
    return pygame.Surface((w, h), pygame.SRCALPHA)


def _cl(v):
    return 0 if v < 0 else 255 if v > 255 else int(v)


def _m(c, f):
    return (_cl(c[0] * f), _cl(c[1] * f), _cl(c[2] * f))


def _a(c, d):
    return (_cl(c[0] + d), _cl(c[1] + d), _cl(c[2] + d))


def _mix(a, b, t):
    return (_cl(a[0] + (b[0] - a[0]) * t), _cl(a[1] + (b[1] - a[1]) * t), _cl(a[2] + (b[2] - a[2]) * t))


def _hash(x, y=0):
    h = (int(x) * 73856093 ^ int(y) * 19349663) & 0xFFFFFFFF
    h ^= h >> 13
    h = (h * 0x5BD1E995) & 0xFFFFFFFF
    h ^= h >> 15
    return h


def _from_arr(arr):
    h, w = arr.shape[:2]
    return pygame.image.frombuffer(np.ascontiguousarray(arr, dtype=np.uint8).tobytes(), (w, h), 'RGBA').copy()


def _tex(w, h, base, amp=6, seed=0, blotch=0, q=2):
    r = np.random.RandomState(seed & 0x7FFFFFFF)
    n = r.randint(-amp, amp + 1, (h, w)).astype(np.int16)
    if blotch:
        b = r.randint(-blotch, blotch + 1, (h // 4 + 2, w // 4 + 2)).astype(np.int16)
        n += np.repeat(np.repeat(b, 4, 0), 4, 1)[:h, :w]
        b = r.randint(-blotch, blotch + 1, (h // 8 + 2, w // 8 + 2)).astype(np.int16)
        n += np.repeat(np.repeat(b, 8, 0), 8, 1)[3:h + 3, 3:w + 3]
    n = (n // q) * q
    arr = np.empty((h, w, 4), np.uint8)
    for i in range(3):
        arr[:, :, i] = np.clip(base[i] + n, 0, 255)
    arr[:, :, 3] = 255
    return _from_arr(arr)


def _bp(s, x, y, c, t=0.5):
    if 0 <= x < s.get_width() and 0 <= y < s.get_height():
        o = s.get_at((x, y))
        s.set_at((x, y), (_cl(o[0] + (c[0] - o[0]) * t), _cl(o[1] + (c[1] - o[1]) * t),
                          _cl(o[2] + (c[2] - o[2]) * t), o[3]))


def _shade(s, rect, d):
    """add (d>0) or subtract brightness in rect"""
    if d >= 0:
        s.fill((d, d, d, 0), rect, special_flags=pygame.BLEND_RGBA_ADD)
    else:
        s.fill((-d, -d, -d, 0), rect, special_flags=pygame.BLEND_RGBA_SUB)


def _crack(s, rs, col, x, y, n, hi=None, wrap=True):
    w, h = s.get_size()
    dx, dy = rs.choice(((1, 0), (0, 1), (1, 1), (-1, 1)))
    for i in range(n):
        if wrap:
            px, py = x % w, y % h
        else:
            px, py = x, y
            if not (0 <= px < w and 0 <= py < h):
                break
        s.set_at((px, py), col)
        if hi and 0 <= px + 1 < w and 0 <= py + 1 < h and i % 2:
            _bp(s, px + 1, py + 1, hi, 0.5)
        if rs.random() < 0.35:
            dx, dy = rs.choice(((1, 0), (0, 1), (1, 1), (-1, 1), (1, -1)))
        x += dx
        y += dy
        if rs.random() < 0.08 and n > 8:
            _crack(s, rs, col, x, y, n // 3, None, wrap)


def _snow_blob(s, rs, cx, cy, rx, ry):
    W, H = s.get_size()
    bl = [(cx + rs.randint(-rx // 2, rx // 2), cy + rs.randint(-ry // 2, ry // 2),
           max(2, rx - rs.randint(0, rx // 2)), max(2, ry - rs.randint(0, ry // 2))) for _ in range(6)]
    for (x, y, a, b) in bl:
        pygame.draw.ellipse(s, SNOW_SH, (x - a + 1, y - b + 1, a * 2, b * 2))
    for (x, y, a, b) in bl:
        pygame.draw.ellipse(s, SNOW, (x - a, y - b, a * 2, max(2, b * 2 - 1)))
    for (x, y, a, b) in bl[:3]:
        if a > 3 and b > 2:
            s.fill(SNOW_HI, (x - a + 2, y - b + 1, a, 1))
            s.fill((206, 218, 242), (x - a // 2, y + b // 2 - 1, a, 1))
    for _ in range(rx * 2):
        s.set_at(((cx + rs.randint(-rx - 2, rx + 2)) % W, (cy + rs.randint(-ry - 2, ry + 2)) % H),
                 rs.choice((SNOW, SNOW, SNOW_HI, SNOW_SH)))


def _snow_cap(s, x, y, w, rs, hmax=3):
    """lumpy snow strip sitting on top of a horizontal edge at row y (grows upward)."""
    hgt = rs.randint(1, hmax)
    for i in range(w):
        if rs.random() < 0.4:
            hgt = max(1, min(hmax, hgt + rs.choice((-1, 1))))
        hh = hgt if 1 < i < w - 2 else 1
        for k in range(hh):
            s.set_at((x + i, y - k), SNOW_HI if k == hh - 1 else SNOW)
        s.set_at((x + i, y + 1), SNOW_SH)


_FONT = {
    'A': '.###./#...#/#...#/#####/#...#/#...#/#...#', 'B': '####./#...#/#...#/####./#...#/#...#/####.',
    'C': '.####/#..../#..../#..../#..../#..../.####', 'D': '####./#...#/#...#/#...#/#...#/#...#/####.',
    'E': '#####/#..../#..../####./#..../#..../#####', 'F': '#####/#..../#..../####./#..../#..../#....',
    'G': '.####/#..../#..../#.###/#...#/#...#/.####', 'H': '#...#/#...#/#...#/#####/#...#/#...#/#...#',
    'I': '.###./..#../..#../..#../..#../..#../.###.', 'K': '#...#/#..#./#.#../##.../#.#../#..#./#...#',
    'L': '#..../#..../#..../#..../#..../#..../#####', 'M': '#...#/##.##/#.#.#/#.#.#/#...#/#...#/#...#',
    'N': '#...#/##..#/#.#.#/#.#.#/#..##/#...#/#...#', 'O': '.###./#...#/#...#/#...#/#...#/#...#/.###.',
    'P': '####./#...#/#...#/####./#..../#..../#....', 'R': '####./#...#/#...#/####./#.#../#..#./#...#',
    'S': '.####/#..../#..../.###./....#/....#/####.', 'T': '#####/..#../..#../..#../..#../..#../..#..',
    'U': '#...#/#...#/#...#/#...#/#...#/#...#/.###.', 'W': '#...#/#...#/#...#/#.#.#/#.#.#/##.##/#...#',
    'X': '#...#/.#.#./.#.#./..#../.#.#./.#.#./#...#', '2': '.###./#...#/....#/...#./..#../.#.../#####',
    '4': '...#./..##./.#.#./#..#./#####/...#./...#.', '\u00d6': '#...#/.###./#...#/#...#/#...#/#...#/.###.',
    '\u00dc': '#...#/...../#...#/#...#/#...#/#...#/.###.', '0': '.###./#..##/#.#.#/#.#.#/##..#/#...#/.###.',
    '1': '..#../.##../..#../..#../..#../..#../.###.', '!': '..#../..#../..#../..#../..#../...../..#..',
}


def _tw(txt, sc=1):
    return (len(txt) * 6 - 1) * sc


def _text(surfs, txt, x, y, col, sc=1):
    if not isinstance(surfs, (list, tuple)):
        surfs = (surfs,)
    for ch in txt:
        g = _FONT.get(ch)
        if g:
            for r, row in enumerate(g.split('/')):
                for c, px in enumerate(row):
                    if px == '#':
                        for s in surfs:
                            s.fill(col, (x + c * sc, y + r * sc, sc, sc))
        x += 6 * sc


def _kanji(surfs, x, y, sc, col, rs):
    """fake CJK-looking glyph in a 9x9 cell."""
    def bar(x0, y0, w, h):
        for s in surfs:
            s.fill(col, (x + x0 * sc, y + y0 * sc, w * sc, h * sc))
    rows = rs.sample((0, 2, 4, 6, 8), rs.randint(2, 3))
    for r in rows:
        x0 = rs.choice((0, 0, 1, 2))
        bar(x0, r, 9 - x0 - rs.choice((0, 0, 1)), 1)
    bar(rs.choice((2, 4, 4, 6)), rs.choice((0, 1)), 1, rs.choice((7, 8, 9)))
    if rs.random() < 0.6:
        bar(0, rs.choice((2, 4)), 1, 5)
        bar(8, rs.choice((2, 4)), 1, 5)
    if rs.random() < 0.6:
        for i in range(4):
            bar(3 - i if rs.random() < 2 else i, 5 + i, 1, 1)
            bar(5 + i, 5 + i, 1, 1)
    if rs.random() < 0.4:
        bar(1, 1, 1, 1)
        bar(7, 1, 1, 1)


# ------------------------------------------------------------------ floors
_NVAR = {T_STREET: 8}


def _bevel_grid(s, cw, ch, dark, light, off=0):
    w, h = s.get_size()
    for x in range(0, w, cw):
        s.fill(dark, ((x + off) % w, 0, 1, h))
        for y in range(0, h, 2):
            _bp(s, (x + off + 1) % w, y, light, 0.35)
    for y in range(0, h, ch):
        s.fill(dark, (0, (y + off) % h, w, 1))
        for x in range(0, w, 2):
            _bp(s, x, (y + off + 1) % h, light, 0.35)


def _streak(s, rs, c, t=0.22):
    x0 = rs.randrange(4, 42)
    for i in range(rs.randint(2, 4)):
        x = x0 + i * 2
        y0 = rs.randrange(0, 22)
        for y in range(y0, y0 + rs.randrange(12, 26)):
            if (x + y) & 1:
                _bp(s, x, y % 48, c, t)


def _mk_floor(t, v):
    rs = random.Random(t * 1000 + v * 17 + 3)
    R = rs.randrange
    sd = t * 977 + v * 131 + 5
    if t == T_STREET:
        s = _tex(48, 48, (62, 64, 88), 7, sd, 4)
        for _ in range(60):
            s.set_at((R(48), R(48)), rs.choice(((90, 92, 116), (42, 44, 62), (76, 78, 104))))
        if v in (1, 6):
            _crack(s, rs, (44, 44, 64), R(48), R(48), 22, (80, 82, 106))
        if v in (0, 2, 3):
            _streak(s, rs, rs.choice((CYAN, MAGENTA, AMBER)))
        if v == 2:
            _snow_blob(s, rs, R(10, 38), R(10, 38), R(4, 8), R(3, 5))
        if v == 4:  # worn lane dash
            for y in range(20, 27):
                for x in range(6, 42):
                    edge = y in (20, 26) or x in (6, 41)
                    if rs.random() < (0.6 if edge else 0.96):
                        _bp(s, x, y, (216, 208, 150) if (x + y) % 5 else (196, 188, 136), 0.85)
            for _ in range(3):
                wx_, wy_ = R(8, 38), R(20, 26)
                for k in range(R(3, 7)):
                    _bp(s, wx_ + k, wy_ + (k // 3), (62, 64, 88), 0.8)
        elif v == 5:  # manhole
            pygame.draw.circle(s, (30, 30, 46), (24, 24), 15)
            pygame.draw.circle(s, (92, 96, 120), (24, 24), 13)
            pygame.draw.circle(s, (56, 58, 80), (24, 24), 11)
            for i in range(-10, 11, 4):
                hw = int(math.sqrt(max(0, 100 - i * i)))
                s.fill((84, 88, 112), (24 - hw, 24 + i, hw * 2, 2))
                s.fill((34, 34, 52), (24 - hw, 25 + i, hw * 2, 1))
            pygame.draw.arc(s, (150, 156, 180), (11, 11, 26, 26), 1.6, 3.2, 1)
            pygame.draw.circle(s, (30, 30, 46), (24, 24), 3)
            pygame.draw.circle(s, (110, 114, 138), (24, 24), 2)
            for a in range(20, 110, 7):
                r = math.radians(a - 20)
                s.set_at((int(24 + 15 * math.cos(r)), int(24 + 15 * math.sin(r))), SNOW)
                s.set_at((int(24 + 16 * math.cos(r)), int(24 + 16 * math.sin(r))), SNOW_HI)
        elif v == 6:  # tyre tracks through slush
            for bx in (9, 31):
                for y in range(48):
                    for x in range(bx, bx + 8):
                        _bp(s, x, y, (38, 40, 58), 0.55)
                    if y % 4 < 2:
                        s.set_at((bx + 1 + (y // 2) % 2, y), (84, 88, 112))
                        s.set_at((bx + 5 + (y // 2) % 2, y), (84, 88, 112))
                    if rs.random() < 0.6:
                        s.set_at((bx - 1 - R(2), y), rs.choice((SNOW, SNOW_SH)))
                    if rs.random() < 0.6:
                        s.set_at((bx + 8 + R(2), y), rs.choice((SNOW, SNOW_SH)))
        elif v == 7:
            _snow_blob(s, rs, 24, 24, 15, 11)
            _snow_blob(s, rs, R(8, 40), R(8, 40), 6, 4)
        for _ in range(8):
            s.set_at((R(48), R(48)), SNOW_SH)
    elif t == T_SIDEWALK:
        s = _tex(48, 48, (112, 114, 140), 6, sd, 4)
        for by in range(0, 48, 16):
            off = 12 if (by // 16) & 1 else 0
            for bx in range(-12, 48, 24):
                _shade(s, pygame.Rect(bx + off, by, 24, 16).clip(s.get_rect()), rs.choice((-10, -5, 0, 0, 5, 9)))
                s.fill((64, 64, 88), ((bx + off) % 48, by, 1, 16))
                for y in range(by + 1, by + 16, 2):
                    _bp(s, (bx + off + 1) % 48, y, (160, 162, 186), 0.4)
            s.fill((64, 64, 88), (0, by + 15, 48, 1))
            for x in range(0, 48, 2):
                _bp(s, x, by, (160, 162, 186), 0.35)
        if v in (1, 4):
            _crack(s, rs, (58, 58, 82), R(48), R(48), 26, (150, 152, 176))
        if v in (2, 5):
            for _ in range(1 if v == 2 else 3):
                _snow_blob(s, rs, R(8, 40), R(8, 40), R(4, 8), R(2, 5))
        if v == 4:  # drain grate
            s.fill((34, 34, 52), (14, 18, 20, 12))
            for x in range(16, 33, 4):
                s.fill((96, 100, 124), (x, 19, 2, 10))
                s.fill((14, 14, 26), (x + 2, 19, 2, 10))
            pygame.draw.rect(s, (130, 134, 158), (14, 18, 20, 12), 1)
        for _ in range(14):
            x, y = R(48), R(48)
            s.set_at((x, y), rs.choice((SNOW, SNOW_SH, (84, 84, 108))))
        for by in (15, 31, 47):  # snow packed in seams
            for x in range(48):
                if rs.random() < 0.1:
                    s.set_at((x, by), SNOW_SH if rs.random() < 0.7 else SNOW)
    elif t == T_SNOW:
        s = _tex(48, 48, (220, 229, 246), 4, sd, 3)
        for _ in range(rs.randint(3, 5)):
            cx, cy, rx, ry = R(48), R(48), R(5, 11), R(3, 6)
            for ox in (-48, 0, 48):
                for oy in (-48, 0, 48):
                    pygame.draw.ellipse(s, (198, 212, 240), (cx + ox - rx, cy + oy - ry, rx * 2, ry * 2))
                    pygame.draw.ellipse(s, (228, 236, 250), (cx + ox - rx + 2, cy + oy - ry + 2, rx * 2 - 2, ry * 2 - 2))
                    pygame.draw.arc(s, (176, 194, 232), (cx + ox - rx, cy + oy - ry, rx * 2, ry * 2), 1.5, 3.3, 1)
        for _ in range(40):
            s.set_at((R(48), R(48)), rs.choice((SNOW_HI, SNOW_HI, (200, 214, 240), (184, 200, 236))))
        if v == 4:  # footprints
            for i in range(4):
                fx, fy = 14 + (i % 2) * 12 + R(3), 4 + i * 11
                pygame.draw.ellipse(s, (160, 180, 222), (fx, fy, 6, 9))
                pygame.draw.ellipse(s, (138, 160, 210), (fx + 1, fy + 1, 4, 5))
                s.fill(SNOW_HI, (fx + 6, fy + 2, 1, 6))
        elif v == 5:  # frozen grass tufts + stones
            for _ in range(4):
                x, y = R(4, 44), R(6, 44)
                for k in range(-2, 3):
                    pygame.draw.line(s, rs.choice(((70, 110, 96), (96, 132, 110), (58, 86, 90))), (x + k, y), (x + k * 2, y - R(3, 7)))
                s.set_at((x, y - 5), SNOW_HI)
            for _ in range(2):
                x, y = R(6, 40), R(6, 40)
                pygame.draw.ellipse(s, (64, 66, 90), (x, y, 7, 5))
                pygame.draw.ellipse(s, (118, 122, 148), (x, y, 5, 3))
                s.fill(SNOW_HI, (x + 1, y - 1, 4, 1))
        elif v == 3:
            for i in range(4):  # wind ripple
                y = 5 + i * 11 + R(4)
                x0 = R(4, 20)
                for x in range(x0, x0 + R(12, 24)):
                    yy_ = y + int(1.5 * math.sin(x * 0.4 + i))
                    _bp(s, x % 48, yy_ % 48, (190, 206, 238), 0.7)
                    _bp(s, x % 48, (yy_ + 1) % 48, SNOW_HI, 0.8)
    elif t == T_ICE:
        s = _tex(48, 48, (126, 184, 218), 4, sd, 3)
        px = pygame.surfarray.pixels3d(s)
        xx, yy = np.mgrid[0:48, 0:48]
        band = ((xx + yy * 2 + v * 7) % 48)
        sheen = np.where(band < 5, 26, np.where(band < 8, 12, np.where((band > 22) & (band < 25), 14, 0)))
        sheen = np.where((xx + yy) % 2 == 0, sheen, sheen // 2)
        px[...] = np.clip(px.astype(np.int16) + sheen[:, :, None], 0, 255).astype(np.uint8)
        del px
        if v in (1, 3):
            cx, cy = R(4, 30), R(4, 34)
            pygame.draw.ellipse(s, (108, 166, 206), (cx, cy, R(8, 16), R(5, 9)), 1)
        nck = (0, 1, 1, 0, 2, 1)[v % 6]
        for _ in range(nck):
            _crack(s, rs, (196, 228, 246), R(6, 30), R(6, 30), R(10, 22), (98, 154, 198), wrap=False)
        for _ in range(26):
            s.set_at((R(48), R(48)), rs.choice(((236, 248, 255), (164, 214, 238), (96, 150, 196))))
        if v in (2, 5):
            _snow_blob(s, rs, R(8, 40), R(8, 40), R(4, 8), R(2, 4))
        if v == 4:
            for _ in range(5):
                x, y = R(4, 44), R(4, 44)
                pygame.draw.circle(s, (170, 220, 242), (x, y), 2, 1)
                s.set_at((x - 1, y - 1), SNOW_HI)
    elif t == T_FLOOR_HOME:
        s = _tex(48, 48, (146, 102, 76), 5, sd, 0)
        for row in range(4):
            y = row * 12
            _shade(s, (0, y, 48, 12), rs.choice((-12, -6, 0, 5, 10)))
            jx = R(6, 42)
            _shade(s, (jx, y, 48 - jx, 12), rs.choice((-8, -4, 4, 8)))
            for _ in range(7):  # grain
                gx, gy, gl = R(48), y + R(1, 11), R(5, 16)
                for x in range(gx, gx + gl):
                    _bp(s, x % 48, gy, (96, 62, 48), 0.45)
            if rs.random() < 0.5:
                kx, ky = R(6, 42), y + R(3, 9)
                pygame.draw.ellipse(s, (98, 62, 48), (kx, ky, 5, 3))
                s.set_at((kx + 2, ky + 1), (70, 44, 38))
            s.fill((78, 50, 44), (0, y + 11, 48, 1))
            for x in range(0, 48, 2):
                _bp(s, x, y, (190, 144, 108), 0.4)
            s.fill((78, 50, 44), (jx, y, 1, 11))
            s.set_at(((jx + 2) % 48, y + 2), (60, 40, 40))
            s.set_at(((jx + 2) % 48, y + 8), (60, 40, 40))
            s.set_at(((jx - 2) % 48, y + 2), (60, 40, 40))
            s.set_at(((jx - 2) % 48, y + 8), (60, 40, 40))
        if v in (3, 5):
            for _ in range(60):
                _bp(s, R(8, 40), R(8, 40), (176, 140, 110), 0.4)
        if v == 4:
            _crack(s, rs, (70, 44, 40), R(48), R(48), 14, wrap=False)
    elif t == T_FLOOR_BAR:
        s = _tex(48, 48, (50, 40, 76), 4, sd, 3)
        for ty in range(2):
            for tx in range(2):
                _shade(s, (tx * 24, ty * 24, 24, 24), rs.choice((-6, 0, 0, 6)) + (5 if (tx + ty) & 1 else 0))
                for i in range(4, 14):  # gloss
                    if i % 2:
                        _bp(s, tx * 24 + i, ty * 24 + 16 - i + 3, (120, 104, 160), 0.35)
                        _bp(s, tx * 24 + i + 3, ty * 24 + 16 - i + 3, (96, 84, 136), 0.25)
        _bevel_grid(s, 24, 24, (24, 18, 42), (104, 90, 146))
        _streak(s, rs, MAGENTA if v % 2 else CYAN, 0.3)
        if v in (2, 3, 5):
            _streak(s, rs, rs.choice((CYAN, AMBER, MAGENTA)), 0.26)
        if v == 4:
            pygame.draw.ellipse(s, (36, 28, 58), (R(6, 26), R(6, 30), 14, 8))  # spilled drink
            _streak(s, rs, AMBER, 0.3)
        if v == 5:
            _crack(s, rs, (22, 16, 38), R(48), R(48), 16, (96, 84, 136))
        for _ in range(10):
            s.set_at((R(48), R(48)), (130, 110, 170))
    elif t == T_FLOOR_SHOP:
        s = _tex(48, 48, (198, 204, 218), 4, sd, 2)
        for ty in range(2):
            for tx in range(2):
                r = (tx * 24, ty * 24, 24, 24)
                if (tx + ty) & 1:
                    s.blit(_tex(24, 24, (70, 128, 146), 4, sd + tx * 7 + ty * 3, 2), r[:2])
                _shade(s, r, rs.choice((-5, 0, 0, 4)))
                for i in range(3, 9):
                    _bp(s, tx * 24 + i, ty * 24 + 11 - i, (255, 255, 255), 0.3)
        _bevel_grid(s, 24, 24, (54, 70, 96), (236, 240, 250))
        for _ in range(4 + v * 2):
            x, y = R(48), R(48)
            for k in range(R(2, 6)):
                _bp(s, (x + k) % 48, (y + k // 2) % 48, (60, 70, 90), 0.35)
        if v in (3, 5):
            pygame.draw.ellipse(s, (150, 160, 180), (R(4, 28), R(4, 32), 12, 7), 1)
        if v == 4:
            _crack(s, rs, (60, 74, 98), R(48), R(48), 18)
        for _ in range(8):
            s.set_at((R(48), R(48)), (120, 130, 150))
    elif t == T_FLOOR_OFFICE:
        s = _tex(48, 48, (92, 100, 128), 5, sd, 3)
        for ty in range(2):
            for tx in range(2):
                d = (tx + ty) & 1
                _shade(s, (tx * 24, ty * 24, 24, 24), 6 if d else -4)
                for i in range(1, 24, 2):  # weave direction alternates
                    for k in range(24):
                        if (k + i // 2) % 4 != 0:
                            x, y = (tx * 24 + k, ty * 24 + i) if d else (tx * 24 + i, ty * 24 + k)
                            _bp(s, x, y, (66, 72, 100), 0.28)
        for i in range(0, 48, 24):
            for k in range(48):
                _bp(s, i, k, (56, 60, 86), 0.6)
                _bp(s, k, i, (56, 60, 86), 0.6)
        if v in (2, 5):
            cx, cy = R(8, 36), R(8, 36)
            pygame.draw.ellipse(s, (78, 82, 104), (cx, cy, 12, 8))
            pygame.draw.ellipse(s, (86, 92, 116), (cx + 2, cy + 1, 7, 4))
        if v == 3:
            s.fill((60, 200, 230), (22, 22, 4, 4))
            pygame.draw.rect(s, (40, 44, 66), (20, 20, 8, 8), 1)  # floor socket
        if v == 4:
            for _ in range(5):
                x, y = R(48), R(48)
                s.fill((210, 214, 226), (x, y, 2, 1))
        for _ in range(30):
            s.set_at((R(48), R(48)), rs.choice(((120, 128, 156), (70, 76, 102))))
    elif t == T_FLOOR_LAB:
        r = np.random.RandomState(sd)
        yy, xx = np.mgrid[0:48, 0:48].astype(np.float32)
        d1 = np.full((48, 48), 1e9, np.float32)
        d2 = d1.copy()
        idx = np.zeros((48, 48), np.int32)
        for j in range(-1, 6):
            for i in range(-1, 5):
                cx, cy = i * 16 + (8 if j & 1 else 0), j * 12
                d = np.sqrt((xx - cx) ** 2 + ((yy - cy) * 1.155) ** 2)
                cid = (i % 3) + (j % 4) * 3
                closer = d < d1
                d2 = np.where(closer, d1, np.minimum(d2, d))
                idx = np.where(closer, cid, idx)
                d1 = np.where(closer, d, d1)
        edge = d2 - d1
        rf = np.random.RandomState(9001)
        tint = rf.randint(-8, 9, 12)
        teal = rf.rand(12) < 0.26
        n = (r.randint(-4, 5, (48, 48)) // 2) * 2
        arr = np.empty((48, 48, 4), np.int16)
        base = np.where(teal[idx][:, :, None], np.array((120, 200, 204)), np.array((208, 222, 230)))
        arr[:, :, :3] = base + (tint[idx] + n)[:, :, None]
        hl = (edge >= 1.6) & (edge < 3.0) & ((yy * 1.155 + xx) % 48 < 30)
        arr[:, :, :3] += np.where(hl, 14, 0)[:, :, None]
        dk = (edge >= 1.6) & (edge < 2.6) & ~hl
        arr[:, :, :3] -= np.where(dk, 16, 0)[:, :, None]
        e = edge < 1.6
        arr[:, :, 0] = np.where(e, 58, arr[:, :, 0])
        arr[:, :, 1] = np.where(e, 150, arr[:, :, 1])
        arr[:, :, 2] = np.where(e, 164, arr[:, :, 2])
        arr[:, :, 3] = 255
        s = _from_arr(np.clip(arr, 0, 255))
        if v in (3, 5):
            _crack(s, rs, (90, 120, 140), R(48), R(48), 16)
        if v == 4:
            pygame.draw.ellipse(s, (130, 220, 190), (R(6, 30), R(6, 34), 11, 6))
            pygame.draw.ellipse(s, (190, 250, 220), (R(10, 30), R(10, 34), 4, 2))
        for _ in range(8):
            _bp(s, R(48), R(48), (120, 140, 160), 0.5)
    elif t == T_FLOOR_VAULT:
        s = _tex(48, 48, (102, 112, 138), 5, sd, 3)
        for y in range(3, 46, 6):  # diamond tread
            for x in range(3, 46, 6):
                o = ((x // 6 + y // 6) & 1)
                for k in range(4):
                    px_, py_ = (x + k, y + k) if o else (x + 3 - k, y + k)
                    s.set_at((px_, py_), (140, 150, 176))
                    _bp(s, px_ + 1, py_ + 1, (60, 66, 92), 0.6)
        s.fill((50, 54, 78), (0, 0, 48, 1))
        s.fill((50, 54, 78), (0, 0, 1, 48))
        s.fill((150, 160, 186), (1, 1, 47, 1))
        s.fill((150, 160, 186), (1, 1, 1, 47))
        s.fill((72, 78, 104), (0, 47, 48, 1))
        s.fill((72, 78, 104), (47, 0, 1, 48))
        for cx, cy in ((4, 4), (43, 4), (4, 43), (43, 43)):
            s.fill((56, 60, 84), (cx, cy, 3, 3))
            s.set_at((cx, cy), (190, 198, 220))
            s.set_at((cx + 1, cy + 1), (120, 128, 152))
        for _ in range(3 + v):
            x, y = R(48), R(48)
            for k in range(R(4, 12)):
                _bp(s, (x + k) % 48, (y + k // 3) % 48, (176, 186, 210), 0.5)
        if v == 4:  # vent grate
            s.fill((30, 32, 50), (12, 14, 24, 20))
            for y in range(16, 33, 4):
                s.fill((120, 130, 156), (13, y, 22, 2))
                s.fill((70, 76, 100), (13, y + 1, 22, 1))
            pygame.draw.rect(s, (160, 170, 196), (12, 14, 24, 20), 1)
        if v == 5:
            pygame.draw.ellipse(s, (60, 62, 84), (R(6, 26), R(8, 30), 16, 9))
            _streak(s, rs, CYAN, 0.2)
        if v in (1, 3):
            _streak(s, rs, CYAN, 0.14)
    elif t == T_FLOOR_FACTORY:
        s = _tex(48, 48, (120, 118, 130), 7, sd, 5)
        s.fill((74, 72, 88), (0, 0, 48, 1))
        s.fill((74, 72, 88), (0, 0, 1, 48))
        for k in range(1, 48, 2):
            _bp(s, k, 1, (156, 154, 166), 0.4)
            _bp(s, 1, k, (156, 154, 166), 0.4)
        for _ in range(50):
            s.set_at((R(48), R(48)), rs.choice(((148, 146, 158), (86, 84, 98), (100, 98, 112))))
        if v in (1, 5):
            _crack(s, rs, (88, 86, 100), R(48), R(48), 20, (140, 138, 150))
        if v == 2:
            cx, cy = R(6, 30), R(6, 32)
            pygame.draw.ellipse(s, (86, 82, 98), (cx, cy, R(10, 18), R(6, 10)))
            pygame.draw.ellipse(s, (54, 50, 70), (cx + 3, cy + 2, 7, 4))
            s.set_at((cx + 5, cy + 2), (150, 120, 180))
        if v in (4, 5):  # hazard stripe band
            for y in range(4, 13):
                for x in range(48):
                    if rs.random() < 0.9:
                        c = (226, 186, 48) if ((x + y) // 6) % 2 else (36, 34, 46)
                        _bp(s, x, y, c, 0.85)
            s.fill((60, 56, 60), (0, 3, 48, 1))
            s.fill((60, 56, 60), (0, 13, 48, 1))
        if v == 3:
            for k in range(0, 48, 2):  # painted guide line
                _bp(s, 23, k, (230, 230, 236), 0.6)
                _bp(s, 24, k + 1, (230, 230, 236), 0.6)
    elif t == T_RUBBLE:
        s = _tex(48, 48, (74, 68, 84), 9, sd, 6)
        for _ in range(9 + v):
            x, y, w, h = R(-2, 44), R(-2, 44), R(4, 12), R(3, 8)
            c = rs.choice(((126, 122, 140), (112, 108, 128), (132, 80, 86), (116, 70, 84), (98, 100, 122)))
            pts = [(x + R(2), y + R(2)), (x + w - R(2), y + R(3)), (x + w, y + h - R(2)), (x + R(3), y + h)]
            pygame.draw.polygon(s, (36, 32, 48), [(p[0] + 1, p[1] + 2) for p in pts])
            pygame.draw.polygon(s, c, pts)
            pygame.draw.line(s, _a(c, 34), pts[0], pts[1])
            pygame.draw.line(s, _m(c, 0.62), pts[2], pts[3])
        for _ in range(2):  # rebar
            x, y = R(4, 40), R(4, 40)
            pygame.draw.line(s, (40, 34, 44), (x, y + 1), (x + R(8, 16), y + R(-5, 6) + 1))
            pygame.draw.line(s, (150, 96, 70), (x, y), (x + R(6, 14), y + R(-5, 6)))
        for _ in range(60):
            s.set_at((R(48), R(48)), rs.choice(((150, 146, 160), (44, 40, 56), (120, 116, 132), (140, 90, 90))))
        if v in (2, 4):
            _snow_blob(s, rs, R(8, 40), R(8, 40), 4, 3)
    elif t == T_DOOR_OPEN:
        s = _tex(48, 48, (92, 100, 126), 5, sd, 3)
        pygame.draw.rect(s, (40, 44, 66), (5, 5, 38, 38), 2)
        pygame.draw.rect(s, (146, 156, 182), (7, 7, 34, 34), 1)
        pygame.draw.rect(s, (60, 66, 92), (4, 4, 40, 40), 1)
        for a in range(4):  # worn hazard corner ticks
            cx, cy = (2 if a % 2 == 0 else 40), (2 if a < 2 else 40)
            for k in range(6):
                for j in range(6):
                    if ((k + j) // 2) % 2 and rs.random() < 0.85:
                        s.set_at((cx + k, cy + j), (226, 186, 48))
                    elif rs.random() < 0.85:
                        s.set_at((cx + k, cy + j), (36, 34, 46))
        for y in range(11, 36, 5):  # tread plate
            for x in range(11, 36, 5):
                o = ((x // 5 + y // 5) & 1)
                for k in range(3):
                    px_, py_ = (x + k, y + k) if o else (x + 2 - k, y + k)
                    s.set_at((px_, py_), (136, 146, 174))
                    _bp(s, px_ + 1, py_ + 1, (52, 58, 84), 0.6)
        s.fill((30, 32, 50), (0, 23, 5, 2))  # door track stubs
        s.fill((30, 32, 50), (43, 23, 5, 2))
        s.fill((30, 32, 50), (23, 0, 2, 5))
        s.fill((30, 32, 50), (23, 43, 2, 5))
        for _ in range(4 + v * 2):
            x, y = R(48), R(48)
            for k in range(R(3, 9)):
                _bp(s, (x + k) % 48, y, (168, 178, 204), 0.45)
        if v in (1, 4):
            for _ in range(10):
                s.set_at((R(48), R(48)), SNOW)
    else:
        s = _S(48, 48)
        s.fill((0, 0, 0, 255))
    return s


def floor(tile_id, x=0, y=0):
    if not _ready:
        init()
    lst = _floors.get(tile_id)
    if lst is None:
        return _placeholder(48, 48) if tile_id != T_VOID else _floors[T_VOID][0]
    h = _hash(x, y)
    if tile_id in _THEMED_FLOORS.get(_theme, ()):
        return _tfloor(_theme, tile_id, h)
    n = len(lst)
    if n <= 4:
        return lst[h % n]
    if h % 6 == 0:
        return lst[4 + (h // 6) % (n - 4)]
    return lst[(h // 6) % 4]


# ------------------------------------------------------------------ walls
def _rim(s, n, e, so, w, base, width=3):
    lt, dk = _a(base, 34), _m(base, 0.62)
    if not n:
        s.fill(lt, (0, 0, 48, width))
        s.fill(_a(lt, 20), (0, 1, 48, 1))
    if not w:
        s.fill(lt, (0, 0, width, 48))
        s.fill(_a(lt, 20), (1, 0, 1, 48))
    if not so:
        s.fill(dk, (0, 48 - width, 48, width))
    if not e:
        s.fill(dk, (48 - width, 0, width, 48))
    if not n:
        s.fill(OUT, (0, 0, 48, 1))
    if not w:
        s.fill(OUT, (0, 0, 1, 48))
    if not so:
        s.fill(OUT, (0, 47, 48, 1))
    if not e:
        s.fill(OUT, (47, 0, 1, 48))


def _mk_top(t, n, e, so, w):
    code = n * 8 + e * 4 + so * 2 + w
    rs = random.Random(t * 100 + code)
    R = rs.randrange
    sd = t * 311 + code * 17
    if t == T_WALL:
        s = _tex(48, 48, (122, 116, 140), 6, sd, 4)
        l, tp, r, b = (0 if w else 4), (0 if n else 4), (48 if e else 44), (48 if so else 44)
        sn = _tex(48, 48, (224, 232, 248), 4, sd + 1, 3)
        s.blit(sn, (l, tp), (l, tp, r - l, b - tp))
        # ragged snow edge
        for i in range(48):
            if not n and rs.random() < 0.5:
                s.fill((126, 120, 144), (i, tp, 1, R(1, 3)))
            if not so and rs.random() < 0.5:
                k = R(1, 3)
                s.fill((112, 106, 130), (i, b - k, 1, k))
            if not w and rs.random() < 0.5:
                s.fill((126, 120, 144), (l, i, R(1, 3), 1))
            if not e and rs.random() < 0.5:
                k = R(1, 3)
                s.fill((112, 106, 130), (r - k, i, k, 1))
        # parapet shadow onto the snow (light from top-left)
        if not n:
            for x in range(l, r):
                _bp(s, x, tp + 2, SNOW_SH, 0.7)
                _bp(s, x, tp + 3, SNOW_SH, 0.35)
        if not w:
            for y in range(tp, b):
                _bp(s, l + 2, y, SNOW_SH, 0.7)
                _bp(s, l + 3, y, SNOW_SH, 0.35)
        for _ in range(3):  # drift dimples
            cx, cy, rx, ry = R(8, 34), R(8, 36), R(4, 8), R(2, 5)
            pygame.draw.arc(s, (190, 206, 238), (cx, cy, rx * 2, ry * 2), 1.4, 3.4, 1)
            pygame.draw.arc(s, SNOW_HI, (cx + 1, cy + 1, rx * 2, ry * 2), 4.4, 6.2, 1)
        for _ in range(16):
            s.set_at((R(l + 2, r - 2), R(tp + 2, b - 2)), rs.choice((SNOW_HI, (196, 210, 240))))
        _rim(s, n, e, so, w, (124, 118, 142), 3)
        # brick joints on the parapet
        for i in range(5, 48, 8):
            if not n:
                s.set_at((i, 2), (82, 76, 102))
            if not so:
                s.set_at((i, 45), (52, 48, 70))
                s.set_at((i, 46), (52, 48, 70))
            if not w:
                s.set_at((2, i), (82, 76, 102))
            if not e:
                s.set_at((45, i), (52, 48, 70))
                s.set_at((46, i), (52, 48, 70))
    elif t == T_WALL_STEEL:
        s = _tex(48, 48, (112, 124, 152), 5, sd, 3)
        for i in range(0, 96, 3):  # brushed diagonal sheen
            for k in range(0, 48, 2):
                if 14 < (i % 48) < 26:
                    _bp(s, (i - k) % 48, k, (170, 182, 208), 0.25)
        s.fill((62, 70, 98), (0, 23, 48, 1))
        s.fill((62, 70, 98), (23, 0, 1, 48))
        s.fill((160, 172, 200), (0, 24, 48, 1))
        s.fill((160, 172, 200), (24, 0, 1, 48))
        _rim(s, n, e, so, w, (108, 120, 148), 4)
        for i in range(6, 48, 12):
            for (cond, px_, py_) in ((not n, i, 5), (not so, i, 41), (not w, 5, i), (not e, 41, i)):
                if cond:
                    s.fill((52, 58, 84), (px_, py_, 3, 3))
                    s.set_at((px_, py_), (206, 214, 236))
                    s.set_at((px_ + 1, py_ + 1), (130, 140, 168))
        for (cx, cy) in ((11, 11), (35, 11), (11, 35), (35, 35)):
            s.fill((52, 58, 84), (cx, cy, 3, 3))
            s.set_at((cx, cy), (206, 214, 236))
        for _ in range(2):
            x, y = R(8, 40), R(8, 40)
            pygame.draw.ellipse(s, SNOW_SH, (x - 3, y - 1, 9, 5))
            pygame.draw.ellipse(s, SNOW, (x - 4, y - 2, 8, 4))
        for _ in range(14):
            s.set_at((R(3, 45), R(3, 45)), rs.choice((SNOW, SNOW_SH)))
    else:
        horiz = (e or w) or not (n or so)
        if t == T_WINDOW:
            s = _tex(48, 48, (70, 80, 108), 5, sd, 3)
            g = _tex(48, 48, (112, 196, 228), 4, sd + 2, 2)
            if horiz:
                s.blit(g, (0, 17), (0, 17, 48, 14))
                s.fill((34, 40, 62), (0, 16, 48, 1))
                s.fill((34, 40, 62), (0, 31, 48, 1))
                s.fill((200, 240, 252), (0, 18, 48, 1))
                s.fill((70, 140, 180), (0, 29, 48, 2))
                for x in (0, 23, 24, 47):
                    s.fill((50, 58, 84), (x, 16, 1, 16))
                for i in range(5, 20):
                    _bp(s, i + 4, 30 - (i - 5), (240, 252, 255), 0.5)
                    _bp(s, i + 30, 30 - (i - 5), (240, 252, 255), 0.35)
                _snow_cap(s, 0, 15, 48, rs, 2)
                s.fill((120, 132, 162), (0, 8, 48, 1))
                s.fill((44, 50, 74), (0, 39, 48, 1))
            else:
                s.blit(g, (17, 0), (17, 0, 14, 48))
                s.fill((34, 40, 62), (16, 0, 1, 48))
                s.fill((34, 40, 62), (31, 0, 1, 48))
                s.fill((200, 240, 252), (18, 0, 1, 48))
                s.fill((70, 140, 180), (29, 0, 2, 48))
                for y in (0, 23, 24, 47):
                    s.fill((50, 58, 84), (16, y, 16, 1))
                for i in range(5, 16):
                    _bp(s, 30 - (i - 5), i + 4, (240, 252, 255), 0.5)
                    _bp(s, 30 - (i - 5), i + 28, (240, 252, 255), 0.35)
                s.fill((120, 132, 162), (8, 0, 1, 48))
                s.fill((44, 50, 74), (39, 0, 1, 48))
                for y in range(48):
                    if rs.random() < 0.7:
                        s.fill(SNOW, (14 - R(2), y, 2, 1))
            _rim(s, n, e, so, w, (74, 84, 112), 3)
        else:
            locked = t == T_DOOR_LOCKED
            lc = RED if locked else GREEN
            s = _tex(48, 48, (96, 104, 130), 5, sd, 3)
            if horiz:
                s.fill((30, 32, 50), (2, 20, 44, 8))
                s.fill(_m(lc, 0.6), (4, 22, 40, 4))
                s.fill(lc, (5, 23, 38, 2))
                s.fill((255, 255, 255), (8, 23, 12, 1))
                for x in (12, 24, 36):
                    s.fill((58, 64, 90), (x, 3, 1, 16))
                    s.fill((150, 160, 188), (x + 1, 3, 1, 16))
                    s.fill((58, 64, 90), (x, 29, 1, 16))
                    s.fill((150, 160, 188), (x + 1, 29, 1, 16))
                s.fill((226, 186, 48), (0, 12, 48, 2))
                s.fill((226, 186, 48), (0, 34, 48, 2))
                for x in range(0, 48, 8):
                    s.fill((36, 34, 46), (x, 12, 4, 2))
                    s.fill((36, 34, 46), (x + 4, 34, 4, 2))
            else:
                s.fill((30, 32, 50), (20, 2, 8, 44))
                s.fill(_m(lc, 0.6), (22, 4, 4, 40))
                s.fill(lc, (23, 5, 2, 38))
                s.fill((255, 255, 255), (23, 8, 1, 12))
                for y in (12, 24, 36):
                    s.fill((58, 64, 90), (3, y, 16, 1))
                    s.fill((150, 160, 188), (3, y + 1, 16, 1))
                    s.fill((58, 64, 90), (29, y, 16, 1))
                    s.fill((150, 160, 188), (29, y + 1, 16, 1))
                s.fill((226, 186, 48), (12, 0, 2, 48))
                s.fill((226, 186, 48), (34, 0, 2, 48))
                for y in range(0, 48, 8):
                    s.fill((36, 34, 46), (12, y, 2, 4))
                    s.fill((36, 34, 46), (34, y + 4, 2, 4))
            if locked:  # padlock plate
                s.fill((24, 22, 36), (17, 15, 14, 18))
                pygame.draw.rect(s, (150, 160, 188), (17, 15, 14, 18), 1)
                pygame.draw.rect(s, RED, (21, 18, 6, 6), 1)
                s.fill((24, 22, 36), (22, 22, 4, 2))
                s.fill(RED, (19, 23, 10, 7))
                s.fill((255, 200, 200), (19, 23, 10, 1))
                s.fill((60, 10, 20), (23, 25, 2, 3))
            for _ in range(8):
                s.set_at((R(2, 46), R(2, 46)), rs.choice((SNOW, (150, 160, 188), (60, 66, 92))))
            _rim(s, n, e, so, w, (98, 106, 132), 2)
    return s


def wall_top(tile_id, n=False, e=False, s=False, w=False, x=0, y=0):
    if not _ready:
        init()
    if tile_id == T_WALL:
        return _themed_top(tile_id, n, e, s, w, x, y)
    r = _tops.get((tile_id, bool(n), bool(e), bool(s), bool(w)))
    return r if r is not None else _placeholder(48, 48)


def _face_fx(s, rs, icicles=True, snow=True, ici_n=None):
    H = WALL_H
    for y, d in ((0, -14), (1, -6), (H - 4, -6), (H - 3, -10), (H - 2, -16), (H - 1, -24)):
        _shade(s, (0, y, 48, 1), d)
    if icicles:
        for _ in range(rs.randint(2, 6) if ici_n is None else ici_n):
            x, ln = rs.randrange(1, 46), rs.randint(3, 9)
            for k in range(ln):
                s.set_at((x, k), (214, 236, 252) if k < ln - 1 else (160, 200, 236))
                if k < ln * 0.5:
                    s.set_at((x + 1, k), (150, 190, 232))
            s.set_at((x, 0), SNOW_HI)
    if snow:
        hgt = rs.randint(1, 3)
        for x in range(48):
            if rs.random() < 0.35:
                hgt = max(0, min(4, hgt + rs.choice((-1, 1))))
            for k in range(hgt):
                s.set_at((x, H - 1 - k), SNOW_HI if k == hgt - 1 else (SNOW if k else SNOW_SH))


def _mk_face(t, v):
    rs = random.Random(t * 50 + v)
    R = rs.randrange
    sd = t * 53 + v * 7 + 900
    H = WALL_H
    if t == T_WALL:
        if v in (0, 1, 4, 5):  # bricks
            s = _tex(48, H, (104, 70, 92), 6, sd, 3)
            for row in range(5):
                y = row * 6
                off = 6 if row & 1 else 0
                for bx in range(off - 12, 48, 12):
                    rc = pygame.Rect(bx, y, 12, 6).clip(s.get_rect())
                    _shade(s, rc, rs.choice((-12, -6, 0, 0, 6, 12)))
                    if rs.random() < 0.12:
                        s.fill(rs.choice(((84, 62, 96), (124, 76, 84))), rc)
                    s.fill((56, 40, 62), (bx % 48, y, 1, 6))
                    for k in range(bx + 2, bx + 11, 2):
                        _bp(s, k % 48, y, (150, 108, 124), 0.45)
                s.fill((56, 40, 62), (0, y + 5, 48, 1))
        else:  # concrete panels
            s = _tex(48, H, (90, 90, 116), 6, sd, 4)
            s.fill((54, 54, 78), (0, 0, 1, H))
            s.fill((54, 54, 78), (24, 0, 1, H))
            for y in range(0, H, 2):
                _bp(s, 1, y, (130, 130, 156), 0.5)
                _bp(s, 25, y, (130, 130, 156), 0.5)
            for cx in (5, 19, 29, 43):
                for cy in (5, H - 8):
                    s.fill((50, 50, 72), (cx, cy, 2, 2))
                    s.set_at((cx, cy), (140, 140, 166))
            for _ in range(3):  # water stains
                x = R(48)
                for y in range(R(2, 8), R(12, H)):
                    _bp(s, x, y, (60, 60, 84), 0.35)
            _crack(s, rs, (52, 52, 76), R(48), R(4, 20), 12, wrap=False)
        if v == 1:  # pipe
            s.fill((30, 28, 44), (0, 12, 48, 6))
            s.fill((70, 150, 150), (0, 13, 48, 4))
            s.fill((150, 220, 214), (0, 13, 48, 1))
            s.fill((40, 96, 104), (0, 16, 48, 1))
            for x in (8, 34):
                s.fill((30, 28, 44), (x, 11, 5, 8))
                s.fill((120, 128, 150), (x + 1, 12, 3, 6))
                s.fill((200, 206, 224), (x + 1, 12, 3, 1))
            for k in range(18, 24):
                _bp(s, 21, k, (60, 40, 50), 0.5)
        elif v == 3:  # vent
            s.fill((26, 24, 40), (12, 7, 24, 16))
            s.fill((74, 78, 104), (13, 8, 22, 14))
            for y in range(9, 21, 3):
                s.fill((30, 30, 48), (14, y, 20, 2))
                s.fill((150, 156, 182), (14, y - 1, 20, 1))
            for k in range(23, 29):
                _bp(s, 18, k, (50, 46, 66), 0.5)
                _bp(s, 27, k, (50, 46, 66), 0.4)
            for c in ((13, 8), (34, 8), (13, 21), (34, 21)):
                s.set_at(c, (200, 206, 224))
        elif v == 4:  # poster
            s.fill((30, 26, 44), (15, 5, 18, 21))
            s.fill((224, 214, 190), (16, 6, 16, 19))
            s.fill(MAGENTA, (18, 8, 12, 6))
            s.fill((255, 220, 240), (20, 10, 4, 2))
            s.fill(CYAN, (18, 16, 12, 1))
            s.fill((60, 56, 80), (18, 19, 10, 1))
            s.fill((60, 56, 80), (18, 21, 7, 1))
            s.fill((104, 70, 92), (29, 22, 3, 3))
            for k in range(6):
                _bp(s, 16 + R(16), 6 + R(19), (150, 140, 130), 0.6)
        elif v == 5:  # graffiti tag
            c = rs.choice((CYAN, MAGENTA, GREEN))
            pts = [(6, 20), (10, 8), (15, 19), (20, 8), (25, 19), (31, 9), (36, 15), (42, 10)]
            pygame.draw.lines(s, _m(c, 0.45), False, [(p[0] + 1, p[1] + 1) for p in pts], 2)
            pygame.draw.lines(s, c, False, pts, 2)
            pygame.draw.circle(s, AMBER, (38, 21), 3, 1)
            for x, ln in ((10, 6), (25, 8), (31, 5)):
                for k in range(ln):
                    _bp(s, x, 20 + k, c, 0.7)
        _face_fx(s, rs, True, v != 3)
    elif t == T_WALL_STEEL:
        s = _tex(48, H, (84, 94, 124), 5, sd, 3)
        for x in (0, 24):
            s.fill((44, 50, 76), (x, 0, 1, H))
            for y in range(0, H, 2):
                _bp(s, x + 1, y, (140, 152, 182), 0.5)
        s.fill((44, 50, 76), (0, 14, 48, 1))
        s.fill((126, 138, 168), (0, 15, 48, 1))
        for cx in (4, 12, 20, 28, 36, 44):
            for cy in (4, 10, 19):
                s.fill((46, 52, 78), (cx - 1, cy, 3, 3))
                s.set_at((cx - 1, cy), (190, 200, 226))
                s.set_at((cx, cy + 1), (110, 120, 150))
        if v in (1, 4):  # hazard band
            for y in range(H - 8, H - 3):
                for x in range(48):
                    s.set_at((x, y), (214, 176, 46) if ((x + y) // 5) % 2 else (34, 32, 44))
        if v == 2:
            s.fill((24, 26, 42), (30, 5, 12, 7))
            s.fill(CYAN, (31, 6, 10, 1))
            s.fill((40, 140, 170), (31, 8, 7, 1))
            s.fill((40, 140, 170), (31, 10, 9, 1))
        if v == 3:
            for i in range(10):
                _bp(s, 8 + i, 6 + i // 2, (170, 180, 208), 0.6)
                _bp(s, 30 + i, 20 + i // 3, (170, 180, 208), 0.5)
        if v == 5:
            s.fill((24, 26, 42), (6, 17, 14, 9))
            for y in range(18, 25, 2):
                s.fill((110, 120, 150), (7, y, 12, 1))
        _face_fx(s, rs, True, v % 2 == 0, 2)
    elif t == T_WINDOW:
        s = _tex(48, H, (64, 72, 100), 5, sd, 2)
        warm = v in (0, 1, 3, 4)
        for y in range(3, H - 4):  # glass w/ interior glow gradient
            f = (y - 3) / (H - 8)
            c = _mix((255, 214, 130), (214, 120, 70), f) if warm else _mix((70, 110, 160), (40, 60, 110), f)
            s.fill(c, (2, y, 44, 1))
        for x in range(2, 46):
            for y in range(3, H - 4):
                if (x * 7 + y * 13) % 11 == 0:
                    _bp(s, x, y, (255, 240, 200) if warm else (120, 170, 210), 0.3)
        if warm and v in (1, 4):  # silhouettes: shelf / lamp / plant
            s.fill((120, 64, 50), (6, 14, 14, 2))
            s.fill((96, 50, 46), (8, 9, 3, 5))
            s.fill((96, 50, 46), (13, 11, 4, 3))
            pygame.draw.polygon(s, (255, 250, 220), ((34, 6), (40, 6), (42, 12), (32, 12)))
            s.fill((120, 64, 50), (36, 12, 2, 12))
        elif warm and v == 3:  # christmas lights in window
            for i, x in enumerate(range(5, 44, 5)):
                s.fill((RED, GREEN, AMBER, CYAN)[i % 4], (x, 6 + (i % 2) * 2, 2, 2))
                s.set_at((x + 1, 5 + (i % 2) * 2), (60, 50, 60))
        elif not warm:
            s.fill((60, 200, 230), (30, 16, 8, 5))
            s.fill((200, 250, 255), (31, 17, 5, 1))
        for i in range(0, 20):  # diagonal reflections
            for off, tt in ((8, 0.45), (11, 0.3), (30, 0.35)):
                _bp(s, off + i // 2 + 6, H - 6 - i, (236, 248, 255), tt)
        s.fill((34, 40, 62), (0, 0, 48, 3))
        s.fill((110, 122, 152), (0, 1, 48, 1))
        s.fill((34, 40, 62), (0, H - 5, 48, 5))
        s.fill((120, 132, 162), (0, H - 5, 48, 1))
        for x in (0, 1, 23, 24, 46, 47):
            s.fill((40, 46, 70) if x in (0, 24, 47) else (104, 116, 146), (x, 0, 1, H))
        _face_fx(s, rs, True, True, 2)
    elif t in (T_DOOR, T_DOOR_LOCKED):
        locked = t == T_DOOR_LOCKED
        lc = RED if locked else GREEN
        s = _tex(48, H, (88, 96, 124), 5, sd, 3)
        s.fill((34, 38, 58), (0, 0, 48, 6))
        s.fill(_m(lc, 0.55), (6, 1, 36, 4))
        s.fill(lc, (7, 2, 34, 2))
        s.fill((255, 255, 255), (10, 2, 10, 1))
        for x in (3, 26):  # two leaves with inset panels
            s.fill((60, 66, 92), (x, 8, 19, H - 11))
            s.fill((104, 114, 142), (x + 1, 9, 17, H - 13))
            s.fill((150, 160, 188), (x + 1, 9, 17, 1))
            s.fill((150, 160, 188), (x + 1, 9, 1, H - 13))
            s.fill((54, 90, 120), (x + 4, 11, 11, 6))
            s.fill((120, 190, 220), (x + 4, 11, 11, 1))
            _bp(s, x + 6, 15, (220, 240, 250), 0.6)
            _bp(s, x + 7, 14, (220, 240, 250), 0.6)
            _bp(s, x + 8, 13, (220, 240, 250), 0.6)
            for y in range(20, H - 5, 2):
                s.fill((70, 78, 104), (x + 4, y, 11, 1))
        s.fill((20, 20, 34), (23, 6, 2, H - 6))
        s.fill((226, 186, 48), (0, H - 4, 48, 2))
        for x in range(0, 48, 8):
            s.fill((36, 34, 46), (x + (v % 2) * 4, H - 4, 4, 2))
        s.fill((34, 38, 58), (0, 6, 2, H))
        s.fill((34, 38, 58), (46, 6, 2, H))
        if locked:  # keypad
            s.fill((20, 20, 34), (36, 12, 9, 13))
            s.fill(RED, (37, 13, 7, 3))
            s.fill((255, 190, 190), (38, 14, 3, 1))
            for ky in range(3):
                for kx in range(3):
                    s.set_at((38 + kx * 2, 18 + ky * 2), (170, 180, 204))
            pygame.draw.rect(s, RED, (9, 20, 6, 5))
            pygame.draw.rect(s, RED, (10, 17, 4, 4), 1)
        else:
            s.fill(GREEN, (21, 16, 1, 3))
            s.fill(GREEN, (26, 16, 1, 3))
        _face_fx(s, rs, v % 2 == 0, False, 2)
    else:
        s = _placeholder(48, H)
    return s


def wall_face(tile_id, x=0, y=0):
    if not _ready:
        init()
    if tile_id == T_WALL and _theme:
        r = _themed_face(x, y)
        if r is not None:
            return r
    lst = _faces.get(tile_id)
    if not lst:
        return _placeholder(48, WALL_H)
    h = _hash(x, 7919)
    if tile_id == T_WALL:  # plain variants common, decorated ones rarer
        return lst[(1, 3, 4, 5)[(h // 3) % 4]] if h % 3 == 0 else lst[(0, 2, 0, 2, 0)[(h // 3) % 5]]
    return lst[h % len(lst)]


# ------------------------------------------------------------------ props
class _P:
    def __init__(self, w, h, seed):
        self.w, self.h = w, h
        self.s = _S(w, h)
        self.g = _S(w, h)
        self.rs = random.Random(seed)
        self.seed = seed

    def rc(self, c, r):
        self.s.fill(c, r)

    def ln(self, c, a, b, w=1):
        pygame.draw.line(self.s, c, a, b, w)

    def px(self, c, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.s.set_at((x, y), c)

    def G(self, c, r):
        self.s.fill(c, r)
        self.g.fill(c, r)

    def Gc(self, c, p, r, w=0):
        pygame.draw.circle(self.s, c, p, r, w)
        pygame.draw.circle(self.g, c, p, r, w)

    def Gl(self, c, a, b, w=1):
        pygame.draw.line(self.s, c, a, b, w)
        pygame.draw.line(self.g, c, a, b, w)

    def Gpoly(self, c, pts):
        pygame.draw.polygon(self.s, c, pts)
        pygame.draw.polygon(self.g, c, pts)

    def led(self, c, x, y, w=2, h=2):
        self.G(c, (x, y, w, h))
        self.G(_mix(c, (255, 255, 255), 0.6), (x, y, 1, 1))

    def box(self, x, y, w, h, c):
        s = self.s
        s.fill(c, (x, y, w, h))
        s.fill(_a(c, 30), (x, y, w, 1))
        s.fill(_a(c, 18), (x, y, 1, h))
        s.fill(_m(c, 0.68), (x + w - 1, y, 1, h))
        s.fill(_m(c, 0.6), (x, y + h - 1, w, 1))

    def box3(self, x, y, w, h, th, c):
        """block with lit top face (th px) and darker front face."""
        s = self.s
        top, fr = _a(_m(c, 1.12), 16), _m(c, 0.8)
        s.fill(top, (x, y, w, th))
        s.fill(_a(top, 26), (x, y, w, 1))
        s.fill(_a(top, 14), (x, y, 1, th))
        s.fill(_m(top, 0.82), (x + w - 1, y, 1, th))
        s.fill(fr, (x, y + th, w, h - th))
        s.fill(_a(fr, 26), (x, y + th, w, 1))
        s.fill(_a(fr, 10), (x, y + th, 1, h - th))
        s.fill(_m(fr, 0.7), (x + w - 1, y + th, 1, h - th))
        s.fill(_m(fr, 0.6), (x, y + h - 2, w, 2))

    def cyl(self, x, y, w, h, c, th=6):
        s = self.s
        for i in range(w):
            t = i / max(1, w - 1)
            f = 1.22 - 0.85 * abs(t - 0.3)
            dy = int(round((th / 2) * math.sqrt(max(0.0, 1 - (2 * t - 1) ** 2))))
            pygame.draw.line(s, _m(c, f), (x + i, y + th // 2), (x + i, y + h - th // 2 - 1 + dy))
        pygame.draw.ellipse(s, _a(_m(c, 1.15), 18), (x, y, w, th))
        pygame.draw.ellipse(s, _m(c, 0.7), (x, y, w, th), 1)

    def snow(self, x, y, w, hmax=3):
        _snow_cap(self.s, x, y, w, self.rs, hmax)

    def rivets(self, pts, c=(200, 206, 226)):
        for (x, y) in pts:
            self.px(c, x, y)
            self.px((40, 40, 60), x + 1, y + 1)


def _finish(P, noise=6):
    s, w, h = P.s, P.w, P.h
    rgb = pygame.surfarray.pixels3d(s)
    ga = pygame.surfarray.array_alpha(P.g)
    r = np.random.RandomState(P.seed & 0xFFFF)
    n = (r.randint(-noise, noise + 1, (w, h)) // 2) * 2
    n[ga > 0] = 0
    rgb[...] = np.clip(rgb.astype(np.int16) + n[:, :, None], 0, 255).astype(np.uint8)
    del rgb
    return _outline(s), (P.g if ga.any() else None)


def _outline(s, col=OUT):
    w, h = s.get_size()
    mask = pygame.mask.from_surface(s, 60)
    ol = mask.to_surface(_S(w, h), setcolor=col + (255,), unsetcolor=None)
    out = _S(w, h)
    for d in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        out.blit(ol, d)
    out.blit(s, (0, 0))
    return out


def p_crate(P, v):
    c = ((160, 114, 72), (72, 112, 146), (120, 126, 96))[v % 3]
    P.box3(2, 9, 32, 33, 11, c)
    for x in (10, 18, 26):
        P.ln(_m(c, 0.86), (x, 10), (x, 19))
        P.ln(_m(c, 0.55), (x, 22), (x, 39))
    fr = _m(c, 0.64)
    for r in ((2, 20, 32, 3), (2, 37, 32, 3), (2, 20, 3, 20), (31, 20, 3, 20)):
        P.rc(fr, r)
    P.rc(_a(fr, 30), (2, 20, 32, 1))
    P.ln(fr, (5, 23), (30, 36), 2)
    P.ln(_a(fr, 26), (5, 22), (30, 35))
    P.rivets(((3, 21), (32, 21), (3, 38), (32, 38)))
    if v % 3 == 1:
        P.rc((230, 230, 236), (12, 26, 12, 7))
        P.rc(CYAN, (13, 27, 10, 1))
        P.rc((40, 40, 60), (13, 29, 8, 1))
        P.rc((40, 40, 60), (13, 31, 5, 1))
    elif v % 3 == 2:
        _text(P.s, 'X', 15, 26, (230, 200, 60))
    P.snow(4, 9, 18)


def p_barrel(P, v):
    c = (196, 52, 56)
    P.cyl(3, 6, 26, 37, c, 8)
    for y in (16, 30):
        for i in range(26):
            _bp(P.s, 3 + i, y + (1 if 4 < i < 22 else 0), (90, 20, 34), 0.6)
            _bp(P.s, 3 + i, y - 1 + (1 if 4 < i < 22 else 0), (255, 130, 120), 0.35)
    for i in range(26):  # hazard band
        for y in range(20, 27):
            yy = y + (1 if 4 < i < 22 else 0)
            col = (236, 196, 50) if ((i + y) // 4) % 2 else (30, 28, 40)
            t = i / 25
            P.px(_m(col, 1.15 - 0.7 * abs(t - 0.3)), 3 + i, yy)
    pygame.draw.polygon(P.s, (30, 28, 40), ((16, 19), (21, 28), (11, 28)))
    pygame.draw.polygon(P.s, (250, 220, 70), ((16, 21), (19, 27), (13, 27)))
    P.rc((30, 28, 40), (16, 23, 1, 2))
    P.px((30, 28, 40), 16, 26)
    P.rc((60, 20, 30), (18, 8, 4, 2))
    P.px((240, 160, 150), 18, 8)
    P.snow(8, 7, 10, 2)


def p_fire_barrel(P, v):
    c = (120, 84, 72)
    P.cyl(4, 16, 24, 31, c, 8)
    for _ in range(40):
        x, y = P.rs.randrange(5, 27), P.rs.randrange(22, 44)
        _bp(P.s, x, y, P.rs.choice(((170, 96, 60), (70, 50, 54), (90, 60, 56))), 0.6)
    for y in (26, 37):
        for i in range(24):
            _bp(P.s, 4 + i, y + (1 if 4 < i < 20 else 0), (50, 34, 40), 0.7)
    pygame.draw.ellipse(P.s, (30, 20, 26), (6, 17, 20, 6))
    for (x, y) in ((9, 31), (15, 33), (21, 30), (12, 40), (19, 41)):
        P.G((255, 150, 50), (x, y, 2, 2))
        P.G((255, 230, 140), (x, y, 1, 1))
    for i, (cx, top, wd) in enumerate(((16, 1, 9), (11, 6, 6), (21, 5, 6))):
        P.Gpoly((255, 96, 36), ((cx - wd, 20), (cx - wd // 2, top + 8), (cx, top), (cx + wd // 2, top + 7), (cx + wd, 20)))
    for (cx, top, wd) in ((16, 6, 6), (11, 10, 4), (21, 10, 4)):
        P.Gpoly((255, 176, 50), ((cx - wd, 20), (cx - wd // 2, top + 6), (cx, top), (cx + wd // 2, top + 6), (cx + wd, 20)))
    P.Gpoly((255, 240, 150), ((12, 20), (14, 14), (16, 10), (18, 14), (20, 20)))
    P.Gpoly((255, 255, 230), ((14, 20), (16, 15), (18, 20)))
    for (x, y) in ((8, 3), (24, 1), (19, 0), (6, 9)):
        P.G((255, 200, 90), (x, y, 1, 1))


def p_streetlamp(P, v):
    s = P.s
    c = (70, 76, 104)
    P.rc(c, (22, 16, 4, 90))
    P.rc(_a(c, 40), (22, 16, 1, 90))
    P.rc(_m(c, 0.6), (25, 16, 1, 90))
    for y in (40, 70):
        P.rc(_a(c, 20), (21, y, 6, 2))
        P.rc(_m(c, 0.6), (21, y + 2, 6, 1))
    P.box(18, 100, 12, 8, _m(c, 0.9))
    P.box(20, 96, 8, 4, c)
    P.rc((226, 186, 48), (22, 84, 4, 6))
    P.rc((30, 28, 40), (22, 86, 4, 2))
    # arm + head
    P.rc(c, (10, 10, 28, 3))
    P.rc(_a(c, 40), (10, 10, 28, 1))
    P.rc(c, (22, 12, 4, 6))
    for hx in (3, 31):
        P.box(hx, 6, 14, 6, (56, 60, 86))
        P.G((200, 250, 255), (hx + 1, 12, 12, 3))
        P.G((255, 255, 255), (hx + 3, 12, 8, 2))
        P.G((120, 230, 255), (hx + 2, 15, 10, 1))
        P.snow(hx + 1, 5, 12, 2)
    P.led(MAGENTA, 23, 20, 2, 2)
    # small holo banner
    P.rc((30, 28, 44), (27, 28, 9, 16))
    P.G(MAGENTA if v % 2 == 0 else CYAN, (28, 29, 7, 1))
    P.G(MAGENTA if v % 2 == 0 else CYAN, (28, 42, 7, 1))
    for i, y in enumerate((32, 35, 38)):
        P.G((AMBER, CYAN, MAGENTA)[(i + v) % 3], (29, y, 5 - i, 1))
    del s


_SIGNS = (('BAR', MAGENTA, CYAN), ('RAMEN', AMBER, RED), ('24H', CYAN, MAGENTA), ('PFAND', GREEN, AMBER),
          ('D\u00d6NER', AMBER, GREEN), ('GL\u00dcHWEIN', (255, 90, 110), AMBER), (None, CYAN, MAGENTA), (None, MAGENTA, AMBER))


def p_neon_sign(P, v):
    txt, c1, c2 = _SIGNS[v % len(_SIGNS)]
    P.rc((60, 64, 90), (26, 26, 4, 13))
    P.rc((110, 116, 146), (26, 26, 1, 13))
    P.rc((44, 46, 70), (22, 37, 12, 2))
    P.box(1, 1, 54, 26, (30, 28, 50))
    P.rc((20, 18, 36), (3, 3, 50, 22))
    for r in ((3, 3, 50, 1), (3, 24, 50, 1), (3, 3, 1, 22), (52, 3, 1, 22)):
        P.G(c2, r)
    for cx, cy in ((3, 3), (52, 3), (3, 24), (52, 24)):
        P.G((255, 255, 255), (cx, cy, 1, 1))
    hot = _mix(c1, (255, 255, 255), 0.55)
    if txt is None:
        rs = random.Random(77 + v)
        for i in range(2):
            x = 8 + i * 22
            _kanji((P.s, P.g), x, 5, 2, c1, rs)
        P.G(c2, (5, 9, 1, 10))
        P.G(c2, (50, 9, 1, 10))
    else:
        sc = 2 if _tw(txt, 2) <= 46 else 1
        x = 28 - _tw(txt, sc) // 2
        if sc == 2:
            _text((P.s, P.g), txt, x, 7, c1, 2)
            for ch_i in range(len(txt)):
                P.G(hot, (x + ch_i * 12, 7, 2, 2)) if False else None
        else:
            _text((P.s, P.g), txt, x + 1, 11, _m(c1, 0.5))
            _text((P.s, P.g), txt, x, 10, hot)
            P.G(c1, (x, 19, _tw(txt), 1))
            P.G(c1, (x, 7, _tw(txt), 1))
            for k in range(x, x + _tw(txt), 4):
                P.G(c2, (k, 21, 2, 1))
                P.G(c2, (k + 1, 5, 2, 1))
    _snow_cap(P.s, 3, 0, 48, P.rs, 2)


def p_vending(P, v):
    c = ((196, 56, 70), (50, 110, 190), (40, 150, 140))[v % 3]
    P.box3(2, 3, 36, 59, 7, c)
    P.rc((24, 22, 40), (5, 13, 22, 30))
    for row in range(4):
        y = 15 + row * 7
        P.G((180, 240, 255), (6, y, 20, 5))
        for i in range(5):
            cc = ((255, 80, 90), (255, 200, 60), (80, 220, 120), (240, 240, 250), (255, 120, 220))[(i + row * 2 + v) % 5]
            P.G(cc, (7 + i * 4, y + 1, 3, 4))
            P.G((255, 255, 255), (7 + i * 4, y + 1, 1, 1))
        P.rc((70, 76, 104), (6, y + 5, 20, 1))
    P.rc((30, 28, 46), (29, 13, 7, 22))
    P.G(GREEN, (30, 15, 5, 3))
    for k in range(3):
        P.rc((150, 156, 182), (30, 20 + k * 3, 2, 2))
        P.rc((150, 156, 182), (33, 20 + k * 3, 2, 2))
    P.rc((12, 12, 24), (31, 30, 3, 1))
    P.led(RED, 34, 32, 1, 1)
    P.rc((20, 18, 34), (5, 47, 30, 9))
    P.rc((50, 54, 80), (7, 49, 26, 5))
    P.rc((90, 96, 124), (7, 49, 26, 1))
    P.G(_mix(c, (255, 255, 255), 0.6), (5, 11, 31, 1))
    _text(P.s, 'COLA' if False else ('SODA', 'H2O', 'TEE')[v % 3][:4].replace('2', '2'), 8, 57, (30, 28, 46)) if False else None
    P.snow(4, 3, 30)


def p_atm(P, v):
    c = (84, 96, 132)
    P.box3(2, 4, 32, 50, 8, c)
    P.rc((22, 22, 40), (5, 14, 26, 18))
    P.G((40, 170, 210), (6, 15, 24, 16))
    P.G((150, 240, 255), (8, 17, 12, 1))
    P.G((20, 110, 160), (8, 20, 18, 1))
    P.G((20, 110, 160), (8, 23, 14, 1))
    P.G(AMBER, (8, 26, 8, 3))
    P.G(GREEN, (20, 26, 8, 3))
    P.rc((40, 44, 68), (6, 35, 15, 11))
    for ky in range(3):
        for kx in range(4):
            P.rc((170, 178, 204), (7 + kx * 3 + (kx > 2), 36 + ky * 3, 2, 2))
    P.rc((14, 14, 26), (24, 36, 8, 2))
    P.led(GREEN, 24, 40, 2, 1)
    P.rc((14, 14, 26), (24, 43, 8, 3))
    P.rc((220, 226, 210), (25, 44, 6, 1))
    _text((P.s, P.g), 'ATM', 10, 5, CYAN)
    P.rc((226, 186, 48), (2, 50, 32, 2))
    for x in range(2, 34, 6):
        P.rc((36, 34, 46), (x, 50, 3, 2))


def p_terminal(P, v):
    c = (70, 78, 110)
    P.box3(4, 22, 28, 24, 8, c)
    P.rc((30, 32, 52), (8, 34, 20, 10))
    for y in (36, 39, 42):
        P.rc((90, 96, 124), (10, y, 16, 1))
    P.box(3, 3, 30, 20, (40, 44, 68))
    P.G((16, 60, 50), (5, 5, 26, 16))
    rs = P.rs
    for i, y in enumerate(range(6, 20, 2)):
        P.G((90, 255, 160) if i != 3 else AMBER, (6, y, rs.randint(6, 22), 1))
    P.G((220, 255, 230), (6, 18, 3, 1))
    for k in range(6):  # keyboard on the top face
        P.rc((150, 158, 188), (7 + k * 4, 25, 3, 1))
        P.rc((150, 158, 188), (8 + k * 4, 27, 3, 1))
    P.led(RED, 28, 24, 2, 1)
    P.rc((24, 24, 40), (15, 23, 6, 1))


def p_mainframe(P, v):
    c = (52, 58, 88)
    P.box3(2, 4, 84, 66, 10, c)
    rs = P.rs
    for i in range(3):
        x = 5 + i * 27
        P.rc((24, 24, 44), (x, 17, 24, 46))
        P.rc((90, 98, 130), (x, 17, 24, 1))
        if i == 1:
            P.G((20, 70, 110), (x + 2, 20, 20, 16))
            for k in range(6):
                hh = rs.randint(2, 12)
                P.G(CYAN, (x + 4 + k * 3, 34 - hh, 2, hh))
            P.G((200, 250, 255), (x + 3, 21, 8, 1))
            for k in range(4):
                P.rc((70, 76, 104), (x + 2, 40 + k * 5, 20, 3))
                P.led((GREEN, AMBER, GREEN, RED)[k], x + 18, 41 + k * 5, 2, 1)
                P.led(CYAN, x + 3, 41 + k * 5, 1, 1)
        else:
            for k in range(9):
                y = 19 + k * 5
                P.rc((60, 66, 96), (x + 2, y, 20, 3))
                P.rc((100, 108, 140), (x + 2, y, 20, 1))
                for j in range(4):
                    if rs.random() < 0.75:
                        P.led(rs.choice((GREEN, GREEN, CYAN, AMBER, RED)), x + 3 + j * 3, y + 1, 2, 1)
                P.rc((20, 20, 36), (x + 16, y + 1, 5, 1))
    for i in range(0, 84, 6):  # top vents
        P.rc((30, 32, 54), (4 + i, 7, 4, 4))
        P.rc((110, 118, 150), (4 + i, 6, 4, 1))
    P.G(MAGENTA, (2, 14, 84, 1))
    for cx, cc in ((10, (200, 60, 60)), (16, (60, 120, 220)), (70, (230, 190, 60)), (78, (60, 200, 120))):
        P.ln(cc, (cx, 63), (cx + 2, 69), 2)  # cables
    P.snow(40, 4, 10, 1) if False else None


def p_server(P, v):
    c = (48, 52, 80)
    P.box3(3, 3, 34, 60, 7, c)
    rs = P.rs
    P.rc((20, 20, 38), (6, 12, 28, 48))
    for k in range(9):
        y = 13 + k * 5
        P.rc((66, 72, 104), (7, y, 26, 4))
        P.rc((110, 118, 150), (7, y, 26, 1))
        for j in range(3):
            if rs.random() < 0.8:
                P.led(rs.choice((GREEN, GREEN, AMBER, CYAN)), 8 + j * 3, y + 2, 2, 1)
        for j in range(5):
            P.rc((24, 24, 44), (19 + j * 3, y + 1, 2, 2))
    P.G(CYAN, (4, 10, 32, 1))
    for x in range(8, 32, 4):
        P.rc((28, 30, 52), (x, 5, 2, 3))


def p_safe(P, v):
    c = (84, 96, 122)
    P.box3(3, 6, 34, 37, 8, c)
    P.box(6, 16, 28, 24, (104, 116, 144))
    P.rc((60, 68, 96), (8, 18, 24, 20))
    P.rc((120, 132, 160), (8, 18, 24, 1))
    pygame.draw.circle(P.s, (30, 30, 48), (20, 28), 7)
    pygame.draw.circle(P.s, (200, 180, 100), (20, 28), 6)
    pygame.draw.circle(P.s, (120, 104, 60), (20, 28), 6, 1)
    pygame.draw.circle(P.s, (60, 64, 90), (20, 28), 3)
    for a in range(0, 360, 45):
        r = math.radians(a)
        P.px((70, 56, 40), int(20 + 5 * math.cos(r)), int(28 + 5 * math.sin(r)))
    P.px((255, 244, 190), 18, 25)
    P.rc((200, 206, 226), (29, 24, 2, 8))
    P.rc((40, 42, 64), (31, 24, 1, 8))
    P.rc((40, 42, 64), (6, 20, 2, 4))
    P.rc((40, 42, 64), (6, 32, 2, 4))
    P.rivets(((5, 15), (34, 15), (5, 40), (34, 40), (5, 8), (34, 8)))
    P.led(RED if v % 2 == 0 else GREEN, 10, 19, 2, 2)
    P.rc((226, 186, 48), (11, 9, 18, 3))
    for x in range(11, 29, 6):
        P.rc((36, 34, 46), (x, 9, 3, 3))


def p_generator(P, v):
    c = (196, 160, 50)
    P.box3(3, 14, 58, 40, 10, c)
    P.rc((40, 40, 60), (6, 27, 24, 20))
    for y in range(29, 46, 3):
        P.rc((110, 112, 136), (7, y, 22, 1))
        P.rc((20, 20, 36), (7, y + 1, 22, 1))
    P.rc((50, 54, 80), (34, 27, 24, 14))
    pygame.draw.circle(P.s, (20, 20, 36), (41, 34), 5)
    P.Gc((255, 230, 150), (41, 34), 4)
    P.Gl(RED, (41, 34), (44, 31))
    P.led(GREEN, 49, 29, 3, 2)
    P.led(AMBER, 49, 33, 3, 2)
    P.led(RED, 49, 37, 3, 2)
    for x in range(34, 58, 6):
        P.rc((36, 34, 46), (x, 44, 3, 6))
    P.rc((236, 196, 50), (34, 43, 24, 1))
    # coils on top
    for cx in (12, 24):
        P.cyl(cx, 4, 10, 16, (170, 96, 60), 4)
        for y in (9, 12, 15):
            P.rc((230, 150, 90), (cx + 1, y, 8, 1))
        P.G((160, 230, 255), (cx + 3, 3, 4, 2))
    P.G((255, 255, 255), (20, 2, 3, 1))
    P.G(CYAN, (22, 1, 3, 1))
    P.cyl(44, 2, 8, 18, (70, 74, 100), 4)
    P.rc((20, 20, 34), (46, 3, 4, 2))
    P.rc((30, 28, 40), (3, 52, 58, 2))
    P.rivets(((5, 26), (59, 26), (5, 50), (59, 50)))
    _text(P.s, '!', 36, 16, (36, 34, 46))


def p_turret(P, v):
    P.cyl(8, 26, 24, 16, (60, 66, 96), 8)
    for x in (6, 30):
        P.rc((40, 44, 68), (x, 38, 4, 4))
    P.rc((226, 186, 48), (10, 36, 20, 2))
    for x in range(10, 30, 5):
        P.rc((36, 34, 46), (x, 36, 2, 2))
    pygame.draw.ellipse(P.s, (30, 30, 48), (9, 12, 22, 20))
    pygame.draw.ellipse(P.s, (92, 100, 134), (10, 12, 20, 18))
    pygame.draw.ellipse(P.s, (140, 150, 184), (12, 13, 11, 8))
    pygame.draw.ellipse(P.s, (92, 100, 134), (14, 15, 10, 8))
    P.rc((36, 38, 60), (15, 22, 4, 18))
    P.rc((36, 38, 60), (21, 22, 4, 18))
    P.rc((110, 118, 150), (15, 22, 1, 18))
    P.rc((110, 118, 150), (21, 22, 1, 18))
    P.rc((12, 12, 22), (15, 39, 4, 2))
    P.rc((12, 12, 22), (21, 39, 4, 2))
    P.G(RED, (16, 18, 8, 3))
    P.G((255, 200, 200), (17, 18, 3, 1))
    P.rc((60, 66, 96), (28, 8, 1, 6))
    P.led(RED, 28, 6, 1, 2)


def p_camera(P, v):
    c = (70, 76, 104)
    P.rc(c, (9, 12, 3, 27))
    P.rc(_a(c, 40), (9, 12, 1, 27))
    P.rc(_m(c, 0.7), (6, 37, 9, 2))
    P.box(3, 4, 15, 8, (200, 206, 222))
    P.rc((140, 146, 170), (3, 9, 15, 3))
    P.rc((20, 20, 36), (14, 5, 4, 6))
    P.rc((60, 110, 160), (15, 6, 2, 3))
    P.px((220, 240, 255), 15, 6)
    P.led(RED, 4, 6, 2, 2)
    P.rc(c, (8, 11, 5, 2))
    P.snow(4, 4, 10, 1)


def p_table(P, v):
    c = (140, 98, 72) if v % 2 == 0 else (84, 92, 124)
    for x in (4, 36):
        P.rc(_m(c, 0.55), (x, 20, 4, 15))
        P.rc(_m(c, 0.8), (x, 20, 1, 15))
    P.box3(2, 6, 40, 17, 13, c)
    for y in (10, 14):
        for x in range(4, 40):
            if (x * 3 + y) % 7:
                _bp(P.s, x, y, _m(c, 0.7), 0.3)
    P.cyl(8, 6, 7, 8, (220, 224, 236), 3)  # mug
    P.rc((120, 70, 50), (10, 7, 3, 1))
    P.cyl(28, 1, 5, 12, (60, 150, 110), 2)  # bottle
    P.rc((60, 150, 110), (29, 0, 3, 2)) if False else P.px((200, 255, 220), 29, 4)
    P.rc((236, 236, 226), (17, 9, 8, 6))
    P.rc((150, 150, 160), (18, 11, 5, 1))
    P.rc((150, 150, 160), (18, 13, 4, 1))


def p_chair(P, v):
    c = (120, 70, 110) if v % 2 == 0 else (70, 110, 130)
    P.box(4, 2, 16, 14, _m(c, 0.85))
    P.rc(_a(c, 20), (6, 4, 12, 9))
    for y in (6, 9):
        P.rc(_m(c, 0.8), (6, y, 12, 1))
    P.box3(3, 15, 18, 9, 5, c)
    for x in (4, 18):
        P.rc((40, 40, 62), (x, 24, 2, 7))
    P.rc((100, 104, 130), (4, 24, 1, 7))


def p_bed(P, v):
    c = ((70, 90, 160), (150, 60, 90), (60, 130, 120))[v % 3]
    P.box3(2, 2, 40, 10, 5, (110, 78, 62))
    P.box3(2, 10, 40, 52, 44, (214, 216, 230))
    P.box(7, 13, 30, 11, (240, 242, 250))
    P.rc((200, 206, 226), (9, 21, 26, 2))
    P.rc(c, (3, 27, 38, 27))
    P.rc(_a(c, 30), (3, 27, 38, 2))
    for y in range(31, 54, 6):
        for x in range(5, 40, 6):
            P.rc(_a(c, 22), (x + (y // 6 % 2) * 3, y, 2, 2))
    P.ln(_m(c, 0.7), (8, 30), (16, 50))
    P.ln(_m(c, 0.7), (28, 29), (32, 52))
    P.rc(_m(c, 0.62), (3, 54, 38, 6))
    P.rc(_m(c, 0.8), (3, 54, 38, 1))
    P.rc((60, 44, 44), (3, 60, 4, 2))
    P.rc((60, 44, 44), (37, 60, 4, 2))


def p_sofa(P, v):
    c = ((104, 62, 140), (150, 64, 70), (56, 110, 120))[v % 3]
    P.box3(2, 3, 52, 18, 6, _m(c, 0.9))
    P.box3(2, 14, 9, 20, 6, c)
    P.box3(45, 14, 9, 20, 6, c)
    P.box3(11, 17, 34, 16, 9, _a(c, 14))
    P.rc(_m(c, 0.6), (27, 17, 1, 15))
    P.rc(_a(c, 44), (12, 18, 14, 1))
    P.rc(_a(c, 44), (29, 18, 14, 1))
    for x in (17, 22, 34, 39):
        P.px(_m(c, 0.6), x, 12)
    P.box(14, 10, 9, 8, (230, 190, 80))  # cushion
    P.rc((180, 130, 50), (16, 12, 5, 4))
    for x in (4, 50):
        P.rc((30, 28, 44), (x, 34, 3, 1))


def p_shelf(P, v):
    c = (124, 88, 68) if v % 2 == 0 else (76, 84, 114)
    P.box3(2, 3, 36, 60, 5, c)
    rs = P.rs
    for k in range(4):
        y = 10 + k * 13
        P.rc((30, 26, 42), (4, y, 32, 11))
        P.rc(_a(c, 24), (4, y + 11, 32, 2))
        x = 5
        while x < 33:
            w = rs.randint(2, 6)
            h = rs.randint(5, 10)
            cc = rs.choice(((190, 70, 80), (70, 130, 200), (230, 190, 80), (80, 170, 120), (200, 200, 214), (150, 90, 170), (60, 200, 210)))
            if x + w > 35:
                break
            P.rc(cc, (x, y + 11 - h, w, h))
            P.rc(_a(cc, 50), (x, y + 11 - h, 1, h))
            P.rc(_m(cc, 0.6), (x + w - 1, y + 11 - h, 1, h))
            if w > 3:
                P.rc(_m(cc, 0.5), (x + 1, y + 13 - h, w - 2, 1))
            x += w + rs.choice((0, 0, 1, 2))


def p_plant(P, v):
    P.cyl(7, 28, 14, 14, (176, 100, 76), 4)
    P.rc((50, 36, 40), (9, 29, 10, 2))
    rs = P.rs
    P.rc((60, 90, 60), (13, 16, 2, 14))
    for i in range(11):
        a = -math.pi * (0.08 + 0.84 * i / 10)
        ln = rs.randint(9, 15)
        ex, ey = 14 + math.cos(a) * ln, 22 + math.sin(a) * ln * 0.95
        g = rs.choice(((44, 140, 84), (36, 112, 76), (70, 170, 96)))
        pygame.draw.polygon(P.s, g, ((14, 22), (int((14 + ex) / 2 - 2), int((22 + ey) / 2 - 2)), (int(ex), int(ey)), (int((14 + ex) / 2 + 2), int((22 + ey) / 2 + 1))))
        P.ln(_a(g, 40), (14, 22), (int(ex), int(ey)))
    if v % 2:
        for (x, y) in ((8, 10), (19, 8), (14, 5)):
            P.rc(MAGENTA, (x, y, 2, 2))
            P.px((255, 220, 250), x, y)


def p_bar_counter(P, v):
    c = (96, 60, 70)
    P.box3(1, 10, 46, 32, 12, c)
    for x in range(3, 46):
        if x % 9 == 0:
            P.rc(_m(c, 0.6), (x, 23, 1, 17))
    P.rc((30, 26, 44), (1, 10, 46, 1))
    P.rc(_a(c, 70), (1, 11, 46, 1))
    P.G(MAGENTA if v % 2 == 0 else CYAN, (2, 23, 44, 2))
    P.G((255, 220, 250), (4, 23, 14, 1))
    P.rc((226, 190, 110), (1, 38, 46, 1))
    rs = P.rs
    for i, x in enumerate((5, 12, 30, 38)):
        cc = ((70, 170, 110), (200, 150, 60), (90, 140, 220), (200, 70, 90))[i]
        h = (11, 9, 12, 8)[i]
        P.rc(cc, (x, 15 - h, 4, h))
        P.rc(_a(cc, 60), (x, 15 - h, 1, h))
        P.rc(_m(cc, 0.8), (x + 1, 13 - h, 2, 2))
        P.rc((236, 236, 226), (x, 18 - h, 4, 2))
    P.rc((200, 230, 250), (20, 12, 4, 5))  # glass
    P.rc(AMBER, (21, 14, 2, 3))
    P.px((255, 255, 255), 20, 12)
    del rs


def p_lab_tank(P, v):
    c = (80, 90, 122)
    liq = ((70, 230, 150), (80, 200, 255), (255, 110, 220))[v % 3]
    P.cyl(4, 50, 28, 13, c, 6)
    for i in range(24):
        t = i / 23
        f = 1.1 - 0.7 * abs(t - 0.3)
        P.Gl(_m(liq, f * 0.85), (6 + i, 12), (6 + i, 52))
    P.G(_mix(liq, (255, 255, 255), 0.7), (9, 13, 2, 36))
    P.G(_mix(liq, (255, 255, 255), 0.35), (12, 13, 1, 30))
    # specimen
    dk = _m(liq, 0.4)
    pygame.draw.ellipse(P.s, dk, (13, 22, 10, 12))
    pygame.draw.ellipse(P.g, dk, (13, 22, 10, 12))
    P.G(dk, (15, 33, 2, 9))
    P.G(dk, (19, 33, 2, 7))
    P.G(dk, (11, 27, 3, 2))
    P.G((255, 255, 255), (16, 25, 1, 1))
    P.G((255, 255, 255), (20, 25, 1, 1))
    for (x, y) in ((24, 44), (22, 36), (25, 28), (8, 46), (23, 18)):
        P.G((240, 255, 250), (x, y, 1, 1))
    P.cyl(4, 2, 28, 12, c, 6)
    P.led(GREEN, 8, 57, 2, 2)
    P.led(AMBER, 12, 57, 2, 2)
    P.rc((30, 30, 50), (18, 56, 10, 4))
    P.G(liq, (19, 57, 6, 1))
    P.rc((40, 44, 68), (16, 0, 4, 3))


def p_desk(P, v):
    c = (104, 110, 140) if v % 2 == 0 else (136, 100, 78)
    P.box3(2, 14, 44, 24, 11, c)
    P.rc((36, 36, 58), (5, 26, 14, 11))
    P.rc(_m(c, 0.6), (24, 28, 20, 1))
    P.rc(_m(c, 0.6), (24, 33, 20, 1))
    P.rc((210, 214, 230), (32, 30, 4, 1))
    P.rc((210, 214, 230), (32, 35, 4, 1))
    P.box(14, 1, 22, 15, (36, 38, 60))
    P.G((30, 90, 150), (16, 3, 18, 11))
    P.G(CYAN, (17, 4, 10, 1))
    P.G((120, 200, 255), (17, 6, 14, 1))
    P.G((120, 200, 255), (17, 8, 8, 1))
    P.G(AMBER, (17, 11, 5, 2))
    P.rc((36, 38, 60), (22, 16, 6, 2))
    P.rc((60, 64, 90), (16, 19, 14, 4))
    for x in range(17, 29, 2):
        P.px((170, 178, 204), x, 20)
        P.px((170, 178, 204), x + 1, 22)
    P.rc((240, 240, 232), (36, 17, 8, 6))
    P.rc((150, 150, 164), (37, 19, 5, 1))
    P.cyl(5, 13, 6, 8, (230, 90, 90), 3)


def p_locker(P, v):
    c = ((70, 110, 140), (120, 80, 80), (90, 110, 90))[v % 3]
    P.box3(2, 3, 32, 60, 6, c)
    for x in (4, 18):
        P.box(x, 11, 14, 49, _a(c, 10))
        for y in (14, 17, 20):
            P.rc(_m(c, 0.5), (x + 3, y, 8, 1))
            P.rc(_a(c, 50), (x + 3, y + 1, 8, 1))
        P.rc((200, 206, 226), (x + 10, 34, 2, 5))
        P.rc((40, 42, 64), (x + 12, 34, 1, 5))
        P.rc((230, 230, 220), (x + 3, 26, 6, 4))
        P.rc((60, 60, 80), (x + 4, 27, 4, 1))
    P.rc(MAGENTA, (6, 44, 5, 5))
    P.rc((255, 220, 250), (7, 45, 2, 2))
    for k in range(5):
        _bp(P.s, 22 + k, 50 + k // 2, (40, 40, 60), 0.6)
    P.rc((30, 28, 44), (2, 61, 32, 2))


_CARS = ((200, 56, 70), (60, 130, 200), (220, 180, 60), (80, 84, 110))


def p_car(P, v):
    c = _CARS[v % len(_CARS)]
    s = P.s
    for x in (14, 64):  # hover pads
        P.rc((30, 30, 48), (x, 48, 22, 5))
        P.G(CYAN, (x + 2, 52, 18, 3))
        P.G((220, 255, 255), (x + 5, 52, 12, 1))
        P.G((40, 150, 200), (x + 4, 55, 14, 1))
    body = [(4, 34), (11, 27), (89, 27), (96, 35), (96, 45), (92, 50), (8, 50), (3, 45)]
    pygame.draw.polygon(s, c, body)
    pygame.draw.polygon(s, _a(c, 34), [(11, 27), (89, 27), (92, 30), (8, 30)])
    pygame.draw.polygon(s, _m(c, 0.66), [(3, 43), (96, 43), (96, 45), (92, 50), (8, 50), (3, 45)])
    cab = [(22, 28), (31, 12), (70, 12), (82, 28)]
    pygame.draw.polygon(s, _m(c, 0.9), cab)
    pygame.draw.polygon(s, _a(c, 44), [(31, 12), (70, 12), (71, 14), (30, 14)])
    for win in ([(27, 27), (34, 16), (49, 16), (49, 27)], [(52, 27), (52, 16), (68, 16), (77, 27)]):
        pygame.draw.polygon(s, (36, 50, 84), win)
        pygame.draw.polygon(s, (84, 140, 190), [(win[0][0] + 2, 26), (win[1][0] + 1, 18), (win[2][0] - 2, 18), (win[3][0] - 3, 26)])
    for i in range(8):
        _bp(s, 36 + i, 25 - i, (220, 240, 255), 0.7)
        _bp(s, 38 + i, 25 - i, (220, 240, 255), 0.4)
        _bp(s, 58 + i, 25 - i, (220, 240, 255), 0.6)
    P.ln(_m(c, 0.55), (50, 28), (50, 46))
    P.ln(_m(c, 0.55), (26, 30), (24, 46))
    P.ln(_m(c, 0.55), (78, 30), (79, 46))
    P.rc((230, 234, 244), (44, 33, 4, 1))
    P.rc((230, 234, 244), (70, 33, 4, 1))
    P.G(MAGENTA if v % 2 == 0 else CYAN, (8, 40, 84, 1))
    P.G((255, 248, 200), (92, 35, 4, 5))
    P.G((255, 255, 255), (93, 36, 3, 2))
    P.G((255, 50, 60), (3, 36, 3, 6))
    P.G((255, 170, 170), (4, 37, 1, 2))
    P.rc((30, 30, 48), (84, 44, 10, 3))
    P.rc((30, 30, 48), (5, 46, 8, 2))
    P.rc((40, 40, 60), (58, 9, 2, 3))
    P.led(RED, 58, 8, 2, 1)
    _snow_cap(s, 31, 12, 40, P.rs, 4)
    _snow_cap(s, 6, 28, 16, P.rs, 2)
    _snow_cap(s, 82, 27, 10, P.rs, 2)
    for _ in range(12):
        P.px(SNOW, P.rs.randrange(10, 90), P.rs.randrange(30, 42))


def p_dumpster(P, v):
    c = (50, 120, 96) if v % 2 == 0 else (70, 96, 150)
    P.box3(3, 8, 50, 33, 12, c)
    P.rc(_m(c, 0.7), (3, 13, 50, 1))
    P.rc(_a(c, 50), (3, 14, 50, 1))
    for x in (10, 20, 30, 40, 48):
        P.rc(_m(c, 0.6), (x, 22, 2, 17))
        P.rc(_a(c, 16), (x - 1, 22, 1, 17))
    P.rc((230, 230, 220), (22, 26, 8, 8))
    pygame.draw.polygon(P.s, (40, 150, 90), ((26, 27), (29, 32), (23, 32)))
    rs = P.rs
    for _ in range(24):
        _bp(P.s, rs.randrange(4, 52), rs.randrange(30, 40), (60, 50, 50), 0.5)
    c2 = rs.choice((MAGENTA, CYAN))
    pygame.draw.lines(P.s, c2, False, ((34, 34), (37, 26), (40, 34), (43, 26), (46, 33)), 1)
    for x in (5, 47):
        P.rc((30, 30, 46), (x, 41, 5, 3))
        P.rc((100, 104, 130), (x + 1, 41, 2, 1))
    P.rc((40, 40, 60), (1, 16, 3, 4))
    P.rc((40, 40, 60), (52, 16, 3, 4))
    P.snow(5, 8, 44, 4)
    P.rc((40, 36, 50), (36, 4, 7, 5))  # trash bag poking out
    P.px((110, 104, 130), 37, 5)


def p_bench(P, v):
    c = (130, 90, 66)
    for x in (5, 39):
        P.rc((40, 44, 66), (x, 14, 4, 12))
        P.rc((100, 106, 136), (x, 14, 1, 12))
    for i, y in enumerate((5, 9, 13)):
        P.box(2, y, 44, 4, _a(c, 12 - i * 8))
    P.rc(_m(c, 0.6), (2, 17, 44, 2))
    for x in (6, 40):
        for y in (6, 10, 14):
            P.px((220, 224, 240), x, y)
    P.snow(4, 5, 26, 3)
    P.snow(34, 5, 8, 2)


def p_hydrant(P, v):
    c = (210, 60, 60)
    P.cyl(5, 9, 10, 17, c, 4)
    pygame.draw.ellipse(P.s, _a(c, 30), (4, 5, 12, 7))
    P.rc(c, (8, 3, 4, 3))
    P.rc(_m(c, 0.7), (2, 14, 3, 5))
    P.rc(_m(c, 0.8), (15, 14, 3, 5))
    P.rc((220, 224, 240), (2, 15, 1, 3))
    P.rc(_m(c, 0.6), (4, 24, 12, 3))
    P.rc(_a(c, 30), (4, 24, 12, 1))
    P.rc((240, 200, 70), (8, 15, 4, 4))
    P.px((60, 40, 30), 9, 16)
    P.snow(6, 4, 8, 2)


def p_xmas_tree(P, v):
    s, rs = P.s, P.rs
    P.rc((96, 62, 50), (29, 78, 6, 9))
    P.rc((130, 88, 66), (29, 78, 2, 9))
    P.cyl(23, 84, 18, 11, (170, 60, 66), 4)
    P.rc((240, 210, 90), (23, 89, 18, 1))
    tiers = ((54, 82, 29), (40, 68, 24), (25, 53, 18), (11, 36, 12))
    for (y0, y1, hw) in tiers:
        pts = [(32, y0)]
        n = hw // 3
        for i in range(n + 1):
            x = 32 + hw - i * (2 * hw) / n
            pts.append((int(x), y1 - (0 if i % 2 == 0 else 4)))
        pygame.draw.polygon(s, (22, 92, 66), pts)
        pygame.draw.polygon(s, (36, 128, 80), [(32, y0)] + [p for p in pts[1:] if p[0] <= 34] + [(32, y1 - 3)])
        pygame.draw.polygon(s, (16, 66, 58), [(32 + 2, y1 - 9), (32 + hw - 2, y1 - 1), (32 - hw + 6, y1 - 1)]) if False else None
    for _ in range(520):  # needle dither
        x, y = rs.randrange(3, 61), rs.randrange(11, 82)
        o = s.get_at((x, y))
        if o[3] and o[1] > o[0] + 30:
            s.set_at((x, y), rs.choice(((16, 70, 56), (50, 150, 92), (28, 104, 70), (70, 170, 104))))
    for (y0, y1, hw) in tiers:  # shadow under each tier + snow on branch tips
        for x in range(32 - hw + 3, 32 + hw - 2):
            for k in (1, 2):
                o = s.get_at((x, min(95, y1 + k)))
                if o[3] and o[1] > o[0] + 30:
                    s.set_at((x, y1 + k), (12, 54, 50))
        n = hw // 3
        for i in range(0, n + 1, 2):
            x = int(32 + hw - i * (2 * hw) / n)
            x = max(4, min(58, x - 2))
            P.rc(SNOW, (x, y1 - 3, 5, 2))
            P.rc(SNOW_HI, (x + 1, y1 - 4, 3, 1))
            P.rc(SNOW_SH, (x + 1, y1 - 1, 3, 1))
        for k in range(0, y1 - y0, 3):  # snow along left slope
            x = int(32 - hw * k / (y1 - y0))
            if rs.random() < 0.6:
                P.rc(SNOW_HI, (x, y0 + k, 2, 1))
    cols = (RED, AMBER, CYAN, MAGENTA, GREEN)
    k = 0
    for (y0, y1, hw) in tiers:  # garlands of fairy lights
        for i in range(0, hw * 2 - 6, 4):
            t = i / (hw * 2 - 6)
            x = int(32 - hw + 4 + i)
            y = int(y1 - 12 + 6 * math.sin(t * math.pi) + (t - 0.5) * 6)
            if s.get_at((x, y))[3]:
                P.G(cols[(k + v) % 5], (x, y, 2, 2))
                P.G((255, 255, 255), (x, y, 1, 1))
                k += 1
    for (x, y, cc) in ((24, 60, (220, 50, 60)), (42, 74, (230, 190, 60)), (36, 46, (60, 150, 230)), (18, 76, (230, 190, 60)),
                       (28, 30, (220, 50, 60)), (44, 58, (200, 70, 200)), (33, 66, (220, 50, 60)), (37, 26, (230, 190, 60))):
        pygame.draw.circle(s, _m(cc, 0.6), (x, y + 1), 3)
        pygame.draw.circle(s, cc, (x, y), 3)
        P.px((255, 255, 255), x - 1, y - 1)
        P.px((16, 60, 50), x, y - 4)
    star = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        r = 8 if i % 2 == 0 else 3.4
        star.append((32 + math.cos(a) * r, 9 + math.sin(a) * r))
    P.Gpoly((255, 214, 70), star)
    P.Gc((255, 250, 200), (32, 9), 2)
    # gifts at the base
    for (x, y, w, h, cc, rb) in ((8, 84, 11, 10, (200, 50, 70), (250, 220, 90)), (46, 86, 10, 8, (60, 120, 210), (240, 240, 250))):
        P.box(x, y, w, h, cc)
        P.rc(rb, (x + w // 2 - 1, y, 2, h))
        P.rc(rb, (x, y + h // 2 - 1, w, 1))
        P.rc(rb, (x + w // 2 - 3, y - 2, 6, 2))


def p_snowman(P, v):
    s = P.s

    def ball(cx, cy, r):
        pygame.draw.circle(s, (176, 194, 232), (cx, cy), r)
        pygame.draw.circle(s, (226, 234, 248), (cx - 1, cy - 1), r - 1)
        pygame.draw.circle(s, (250, 252, 255), (cx - r // 3, cy - r // 3), max(1, r // 2))
        for a in range(20, 80, 12):
            rr = math.radians(a)
            P.px((150, 172, 220), int(cx + (r - 1) * math.cos(rr)), int(cy + (r - 1) * math.sin(rr)))
    P.ln((90, 60, 50), (8, 30), (2, 22), 1)
    P.ln((90, 60, 50), (4, 25), (2, 27), 1)
    P.ln((90, 60, 50), (32, 30), (38, 23), 1)
    P.ln((90, 60, 50), (36, 25), (38, 27), 1)
    ball(20, 42, 12)
    ball(20, 27, 9)
    ball(20, 15, 7)
    P.rc((30, 28, 44), (13, 7, 14, 2))
    P.rc((30, 28, 44), (15, 1, 10, 7))
    P.rc((60, 58, 80), (15, 1, 2, 7))
    P.rc(RED, (15, 5, 10, 2))
    P.rc((30, 28, 44), (17, 13, 2, 2))
    P.rc((30, 28, 44), (22, 13, 2, 2))
    P.rc((255, 140, 50), (20, 16, 6, 2))
    P.rc((255, 190, 110), (20, 16, 3, 1))
    for i, x in enumerate((16, 18, 20, 22, 24)):
        P.px((30, 28, 44), x, 19 + (1 if i in (1, 2, 3) else 0))
    P.rc((200, 50, 70), (13, 21, 14, 3))
    P.rc((240, 100, 110), (13, 21, 14, 1))
    P.rc((200, 50, 70), (23, 23, 4, 8))
    P.rc((150, 30, 60), (23, 29, 4, 1))
    for y in (28, 33, 40):
        P.rc((30, 28, 44), (19, y, 2, 2))
    if v % 2:
        P.led(RED, 20, 16, 2, 2)


def p_gift(P, v):
    c, rb = (((206, 50, 70), (250, 220, 90)), ((50, 130, 210), (240, 240, 250)), ((60, 170, 100), (230, 60, 80)), ((150, 70, 190), (250, 220, 90)))[v % 4]
    P.box3(3, 7, 18, 16, 6, c)
    P.rc(rb, (11, 7, 3, 16))
    P.rc(_m(rb, 0.8), (11, 13, 3, 10))
    P.rc(_m(rb, 0.8), (3, 17, 18, 2))
    P.rc(rb, (3, 9, 18, 2))
    pygame.draw.ellipse(P.s, rb, (5, 2, 7, 6))
    pygame.draw.ellipse(P.s, rb, (12, 2, 7, 6))
    P.rc(_m(rb, 0.7), (7, 4, 3, 2))
    P.rc(_m(rb, 0.7), (14, 4, 3, 2))
    P.rc(_a(rb, 30), (11, 4, 3, 3))
    for (x, y) in ((6, 15), (17, 21), (7, 21), (17, 15)):
        P.px(_a(c, 60), x, y)


def p_elevator(P, v):
    s = P.s
    pygame.draw.rect(s, (40, 44, 68), (1, 1, 94, 94), border_radius=8)
    s.blit(_tex(84, 84, (62, 68, 98), 5, 4242, 3), (6, 6))
    pygame.draw.rect(s, (30, 32, 52), (6, 6, 84, 84), 2)
    pygame.draw.rect(s, (96, 104, 136), (1, 1, 94, 94), 1, border_radius=8)
    for r, c in (((9, 9, 78, 2), CYAN), ((9, 85, 78, 2), CYAN), ((9, 9, 2, 78), CYAN), ((85, 9, 2, 78), CYAN)):
        P.G(c, r)
    for (x, y) in ((9, 9), (85, 9), (9, 85), (85, 85)):
        P.G((255, 255, 255), (x, y, 2, 2))
    for cx, cy in ((14, 14), (70, 14), (14, 70), (70, 70)):  # hazard corners
        for k in range(12):
            for j in range(12):
                if ((k + j) // 3) % 2:
                    P.px((226, 186, 48), cx + k, cy + j)
                else:
                    P.px((36, 34, 46), cx + k, cy + j)
    pygame.draw.circle(s, (30, 32, 52), (48, 48), 30)
    pygame.draw.circle(s, (74, 82, 114), (48, 48), 28)
    P.Gc(CYAN, (48, 48), 28, 2)
    pygame.draw.circle(s, (50, 56, 84), (48, 48), 23)
    for i, y in enumerate((30, 42, 54)):  # chevrons pointing up
        c = (AMBER, (255, 214, 120), AMBER)[i]
        for k in range(4):
            P.Gl(c, (34, y + 10 + k), (48, y + k))
            P.Gl(c, (48, y + k), (62, y + 10 + k))
    for a in range(0, 360, 30):
        r = math.radians(a)
        P.G((200, 250, 255), (int(48 + 25.5 * math.cos(r)), int(48 + 25.5 * math.sin(r)), 1, 1))
    for x in range(20, 76, 8):
        P.rc((30, 32, 52), (x, 3, 4, 2))
        P.rc((30, 32, 52), (x, 91, 4, 2))


def p_cell_door(P, v):
    for x in (1, 40):
        P.box3(x, 2, 7, 53, 5, (76, 84, 116))
        for y in range(10, 52, 6):
            P.led(CYAN if v % 2 == 0 else RED, x + 2, y, 3, 2)
        P.rc((226, 186, 48), (x, 50, 7, 2))
    c = CYAN if v % 2 == 0 else RED
    for x in range(11, 38, 5):
        P.G(_m(c, 0.75), (x, 8, 3, 46))
        P.G((255, 255, 255), (x + 1, 8, 1, 46))
        for y in range(8, 54, 7):
            P.G(c, (x - 1, y + (x % 3), 5, 1))
    for y in range(8, 54):
        for x in range(8, 40):
            if (x + y) % 2 == 0 and P.s.get_at((x, y))[3] == 0:
                P.s.set_at((x, y), c + (70,))
    P.G(c, (8, 6, 32, 2))
    P.G(c, (8, 53, 32, 2))


def p_pedestal(P, v):
    c = (96, 104, 136)
    P.box3(6, 12, 20, 14, 4, _m(c, 0.85))
    P.box3(3, 3, 26, 12, 8, c)
    P.G(CYAN if v % 2 == 0 else AMBER, (3, 11, 26, 1))
    pygame.draw.ellipse(P.s, (40, 44, 68), (8, 4, 16, 6))
    pygame.draw.ellipse(P.s, CYAN if v % 2 == 0 else AMBER, (8, 4, 16, 6), 1)
    pygame.draw.ellipse(P.g, CYAN if v % 2 == 0 else AMBER, (8, 4, 16, 6), 1)
    P.rc((30, 30, 48), (5, 25, 22, 2))
    P.rivets(((5, 17), (24, 17)))


# kind: (w, h, fn, n_variants)
_PROP_DEF = {
    'crate': (36, 44, p_crate, 3), 'barrel': (32, 44, p_barrel, 1), 'fire_barrel': (32, 46, p_fire_barrel, 1),
    'streetlamp': (48, 110, p_streetlamp, 2), 'neon_sign': (56, 40, p_neon_sign, 8), 'vending': (40, 64, p_vending, 3),
    'atm': (36, 56, p_atm, 1), 'terminal': (36, 48, p_terminal, 1), 'mainframe': (88, 72, p_mainframe, 1),
    'server': (40, 64, p_server, 2), 'safe': (40, 44, p_safe, 2), 'generator': (64, 56, p_generator, 1),
    'turret': (40, 44, p_turret, 1), 'camera': (20, 40, p_camera, 1), 'table': (44, 36, p_table, 2),
    'chair': (24, 32, p_chair, 2), 'bed': (44, 64, p_bed, 3), 'sofa': (56, 36, p_sofa, 3), 'shelf': (40, 64, p_shelf, 2),
    'plant': (28, 44, p_plant, 2), 'bar_counter': (48, 44, p_bar_counter, 2), 'lab_tank': (36, 64, p_lab_tank, 3),
    'desk': (48, 40, p_desk, 2), 'locker': (36, 64, p_locker, 3), 'car': (100, 60, p_car, 4),
    'dumpster': (56, 46, p_dumpster, 2), 'bench': (48, 28, p_bench, 1), 'hydrant': (20, 28, p_hydrant, 1),
    'xmas_tree': (64, 96, p_xmas_tree, 2), 'snowman': (40, 56, p_snowman, 2), 'gift': (24, 24, p_gift, 4),
    'elevator': (96, 96, p_elevator, 1), 'cell_door': (48, 56, p_cell_door, 2), 'pedestal': (32, 28, p_pedestal, 2),
}
_WRECKABLE = ('crate', 'barrel', 'generator', 'turret', 'car', 'vending', 'snowman', 'table', 'terminal', 'server',
              'camera', 'mainframe')


def _mk_prop(kind, v):
    w, h, fn, nv = _PROP_DEF[kind]
    P = _P(w, h, _hash(len(kind) * 31 + ord(kind[0]) * 7 + ord(kind[-1]), v) & 0xFFFFFF)
    try:
        fn(P, v)
        surf, glow = _finish(P, 3 if kind in ('snowman', 'elevator') else 6)
    except Exception:  # never let one sprite kill the game
        surf, glow = _placeholder(w, h), None
    _props[(kind, v)] = surf
    _glows[(kind, v)] = glow


def _vkey(kind, variant):
    d = _PROP_DEF.get(kind)
    if d is None:
        return None
    try:
        return (kind, int(variant) % d[3])
    except Exception:
        return (kind, 0)


def prop(kind, variant=0):
    if not _ready:
        init()
    if (_theme, kind) in _THEME_PROPS:
        return _themed_prop(kind, variant)[0]
    k = _vkey(kind, variant)
    if k is None:
        return _placeholder(32, 32)
    if k not in _props:
        _mk_prop(*k)
    return _props[k]


def prop_glow(kind, variant=0):
    if not _ready:
        init()
    if (_theme, kind) in _THEME_PROPS:
        return _themed_prop(kind, variant)[1]
    k = _vkey(kind, variant)
    if k is None:
        return None
    if k not in _props:
        _mk_prop(*k)
    return _glows.get(k)


def _debris_pile(seed, w=30, h=16, cols=((110, 112, 136), (76, 80, 104), (140, 100, 80), (60, 60, 80))):
    rs = random.Random(seed)
    s = _S(w, h)
    for _ in range(9):
        x, y, ww, hh = rs.randrange(1, w - 9), rs.randrange(3, h - 6), rs.randrange(4, 9), rs.randrange(3, 6)
        c = rs.choice(cols)
        pts = [(x + rs.randrange(2), y + rs.randrange(2)), (x + ww, y + rs.randrange(2)), (x + ww - rs.randrange(2), y + hh), (x, y + hh - rs.randrange(2))]
        pygame.draw.polygon(s, c, pts)
        pygame.draw.line(s, _a(c, 40), pts[0], pts[1])
        pygame.draw.line(s, _m(c, 0.6), pts[2], pts[3])
    for _ in range(14):
        s.set_at((rs.randrange(1, w - 1), rs.randrange(h - 6, h - 1)), rs.choice(cols))
    return _outline(s)


def _mk_wreck(kind, v):
    if kind not in _WRECKABLE:
        return _debris_pile(_hash(len(kind), v))
    src = prop(kind, v)
    w, h = src.get_size()
    rs = random.Random(_hash(len(kind) + 99, v))
    keep = {'car': 0.86, 'snowman': 0.42, 'mainframe': 0.6, 'vending': 0.5, 'server': 0.5, 'camera': 0.5,
            'table': 0.7, 'crate': 0.5, 'barrel': 0.45, 'turret': 0.5}.get(kind, 0.6)
    nh = max(12, int(h * keep))
    out = _S(w, nh)
    out.blit(src, (0, 0), (0, h - nh, w, nh))
    amp = max(3, int(nh * (0.18 if kind == 'car' else 0.4)))
    cut = rs.randint(0, amp)
    for x in range(w):  # jagged broken top edge
        if rs.random() < 0.5:
            cut = max(0, min(amp, cut + rs.choice((-3, -2, -1, 1, 2, 3))))
        out.fill((0, 0, 0, 0), (x, 0, 1, cut + (2 if kind != 'car' else 0)))
    if kind == 'car':
        out.fill((0, 0, 0, 0), (0, nh - 9, w, 9))  # no hover pads: it dropped to the ground
    rgb = pygame.surfarray.pixels3d(out)
    if kind == 'snowman':
        pass
    else:
        f = rgb.astype(np.float32)
        grey = f.mean(axis=2, keepdims=True)
        f = (f * 0.45 + grey * 0.55) * 0.5 + np.array((16, 12, 18), np.float32)
        r = np.random.RandomState(_hash(len(kind), v) & 0xFFFF)
        f += (r.randint(-8, 9, (w, nh)) // 3 * 3)[:, :, None]
        rgb[...] = np.clip(f, 0, 255).astype(np.uint8)
    del rgb
    for _ in range(max(3, w // 8)):  # holes, soot, bent metal
        x, y = rs.randrange(2, w - 4), rs.randrange(nh // 3, nh - 3)
        if out.get_at((x, y))[3]:
            if kind == 'snowman':
                out.set_at((x, y), (30, 28, 44))
            else:
                pygame.draw.circle(out, (18, 14, 24), (x, y), rs.randint(1, 3))
                out.set_at((x - 1, y - 2), (120, 110, 120))
    if kind == 'snowman':
        out.fill((255, 140, 50), (w // 2 + 6, nh - 5, 6, 2))
        out.fill((30, 28, 44), (4, nh - 7, 9, 5))
        out.fill(RED, (4, nh - 4, 9, 1))
        out.fill((200, 50, 70), (w // 2 - 8, nh - 12, 10, 2))
    else:
        for _ in range(w // 5):  # scattered chunks
            x, y = rs.randrange(1, w - 5), nh - rs.randrange(2, 6)
            c = rs.choice(((70, 66, 80), (96, 92, 108), (50, 46, 60)))
            out.fill(c, (x, y, rs.randint(2, 4), 2))
            out.set_at((x, y), _a(c, 40))
        if kind in ('generator', 'car', 'barrel', 'vending', 'mainframe', 'server', 'terminal', 'turret'):
            for _ in range(4):  # still-glowing embers
                x, y = rs.randrange(3, w - 3), rs.randrange(nh // 3, nh - 2)
                if out.get_at((x, y))[3]:
                    out.set_at((x, y), (255, 150, 50))
    return _outline(out)


def prop_destroyed(kind, variant=0):
    if not _ready:
        init()
    k = _vkey(kind, variant) or (str(kind), 0)
    if k not in _wrecks:
        try:
            _wrecks[k] = _mk_wreck(*k) if k[0] in _PROP_DEF else _debris_pile(7)
        except Exception:
            _wrecks[k] = _debris_pile(7)
    return _wrecks[k]


# ------------------------------------------------------------------ decals / shadows
def _mk_decal(name, v):
    rs = random.Random(_hash(len(name) * 13 + ord(name[0]), v))
    R = rs.randrange
    if name == 'blood':
        s = _S(40, 40)
        for _ in range(7 + v * 2):
            a, d = rs.random() * 6.28, rs.random() * 9
            r = rs.randint(2, 7 - int(d / 3))
            pygame.draw.circle(s, (124, 14, 30, 220), (int(20 + math.cos(a) * d), int(20 + math.sin(a) * d * 0.8)), r)
        for _ in range(5):
            a, d = rs.random() * 6.28, rs.random() * 6
            pygame.draw.circle(s, (164, 24, 40, 230), (int(19 + math.cos(a) * d), int(19 + math.sin(a) * d * 0.8)), rs.randint(1, 4))
        for _ in range(14 + v * 4):
            a, d = rs.random() * 6.28, 8 + rs.random() * 11
            x, y = int(20 + math.cos(a) * d), int(20 + math.sin(a) * d * 0.8)
            s.fill((124, 14, 30, 210), (x, y, rs.choice((1, 1, 2)), rs.choice((1, 1, 2))))
        for _ in range(4):
            s.set_at((16 + R(6), 15 + R(5)), (230, 90, 100, 230))
        return s
    if name == 'scorch':
        r = np.random.RandomState(4711 + v)
        yy, xx = np.mgrid[0:96, 0:96].astype(np.float32)
        ang = np.arctan2(yy - 48, xx - 48)
        d = np.sqrt((xx - 48) ** 2 + (yy - 48) ** 2) / (40 + 6 * np.sin(ang * 7 + v) + 3 * np.sin(ang * 13))
        a = np.clip(1.15 - d, 0, 1) ** 0.8 * 215
        a = a * (0.8 + 0.2 * r.rand(96, 96))
        a = (a // 18) * 18
        dit = ((xx + yy) % 2) * 10
        arr = np.zeros((96, 96, 4), np.float32)
        core = np.clip(1 - d * 2.2, 0, 1)
        arr[:, :, 0] = 20 + 34 * core
        arr[:, :, 1] = 16 + 18 * core
        arr[:, :, 2] = 24 + 8 * core
        arr[:, :, 3] = np.clip(a - dit * (a < 200), 0, 255)
        s = _from_arr(np.clip(arr, 0, 255))
        for _ in range(26):
            a2, dd = rs.random() * 6.28, 30 + rs.random() * 16
            s.fill((22, 18, 26, 170), (int(48 + math.cos(a2) * dd), int(48 + math.sin(a2) * dd), 2, 2))
        return s
    if name == 'oil':
        s = _S(48, 32)
        pygame.draw.ellipse(s, (18, 16, 30, 200), (4, 6, 38, 20))
        pygame.draw.ellipse(s, (18, 16, 30, 200), (16, 3, 26, 16))
        pygame.draw.ellipse(s, (18, 16, 30, 200), (8, 14, 22, 15))
        pygame.draw.ellipse(s, (60, 40, 110, 210), (12, 9, 22, 10), 1)
        pygame.draw.ellipse(s, (40, 120, 140, 210), (14, 11, 16, 6), 1)
        pygame.draw.ellipse(s, (150, 110, 60, 200), (20, 7, 16, 8), 1)
        for i in range(6):
            s.set_at((12 + i, 12 - i // 2), (190, 200, 230, 230))
        for _ in range(8):
            s.fill((18, 16, 30, 190), (R(2, 46), R(2, 30), 2, 1))
        return s
    if name == 'snow_footprint':
        s = _S(12, 18)
        pygame.draw.ellipse(s, (150, 172, 220, 190), (2, 1, 8, 11))
        pygame.draw.ellipse(s, (124, 150, 206, 200), (3, 2, 6, 8))
        s.fill((150, 172, 220, 190), (3, 13, 6, 4))
        s.fill((124, 150, 206, 200), (4, 14, 4, 2))
        for y in (4, 7):
            s.fill((160, 182, 226, 200), (4, y, 4, 1))
        s.fill((250, 252, 255, 200), (10, 3, 1, 8))
        return s
    if name == 'shell':
        s = _S(7, 5)
        s.fill((120, 90, 30, 255), (0, 1, 7, 3))
        s.fill((226, 186, 80, 255), (1, 1, 5, 2))
        s.fill((255, 240, 170, 255), (2, 1, 2, 1))
        s.fill((90, 60, 30, 255), (6, 1, 1, 3))
        return s
    if name == 'glass_shards':
        s = _S(34, 30)
        for _ in range(11):
            x, y = R(3, 28), R(3, 24)
            pts = [(x, y), (x + R(2, 7), y + R(-2, 3)), (x + R(0, 4), y + R(2, 6))]
            pygame.draw.polygon(s, rs.choice(((150, 220, 245, 200), (200, 240, 255, 220), (110, 180, 220, 190))), pts)
            pygame.draw.line(s, (240, 252, 255, 255), pts[0], pts[1])
            pygame.draw.line(s, (60, 100, 150, 220), pts[1], pts[2])
        for _ in range(12):
            s.set_at((R(34), R(30)), (230, 248, 255, 240))
        return s
    if name == 'robot_parts':
        s = _S(38, 30)
        pygame.draw.ellipse(s, (16, 14, 26, 120), (3, 10, 32, 18))
        P = [((6, 12, 9, 6), (110, 118, 146)), ((20, 8, 11, 7), (84, 92, 122)), ((14, 19, 8, 5), (130, 60, 60)), ((26, 18, 7, 6), (110, 118, 146))]
        for r, c in P:
            s.fill(OUT + (255,), (r[0] - 1, r[1] - 1, r[2] + 2, r[3] + 2))
            s.fill(c + (255,), r)
            s.fill(_a(c, 44) + (255,), (r[0], r[1], r[2], 1))
            s.fill(_m(c, 0.6) + (255,), (r[0], r[1] + r[3] - 1, r[2], 1))
        pygame.draw.circle(s, OUT + (255,), (11, 23), 4)
        pygame.draw.circle(s, (150, 156, 182, 255), (11, 23), 3)
        pygame.draw.circle(s, (50, 54, 80, 255), (11, 23), 1)
        pygame.draw.lines(s, (200, 60, 60, 255), False, ((16, 14), (19, 17), (17, 21), (22, 25)))
        pygame.draw.lines(s, (60, 130, 220, 255), False, ((27, 15), (31, 12), (34, 16)))
        s.fill(CYAN + (255,), (23, 10, 3, 2))
        s.fill((255, 200, 80, 255), (30, 25, 1, 1))
        for _ in range(8):
            s.fill((90, 96, 124, 255), (R(2, 36), R(8, 28), 1, 1))
        return s
    return None


def decal(name, variant=0):
    if not _ready:
        init()
    try:
        v = int(variant) % (3 if name == 'blood' else 1)
    except Exception:
        v = 0
    k = (name, v)
    if k not in _decals:
        d = None
        try:
            d = _mk_decal(name, v)
        except Exception:
            d = None
        _decals[k] = d if d is not None else _placeholder(16, 16)
    return _decals[k]


def shadow(w, h):
    w, h = max(2, int(w)), max(2, int(h))
    s = _shadows.get((w, h))
    if s is None:
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        d = ((xx - (w - 1) / 2) / (w / 2)) ** 2 + ((yy - (h - 1) / 2) / (h / 2)) ** 2
        a = np.clip(1.0 - d, 0, 1) ** 0.6 * 130
        arr = np.zeros((h, w, 4), np.float32)
        arr[:, :, 0], arr[:, :, 1], arr[:, :, 2] = 8, 8, 22
        arr[:, :, 3] = a
        s = _from_arr(arr)
        _shadows[(w, h)] = s
    return s


_ph = {}


def _placeholder(w, h):
    s = _ph.get((w, h))
    if s is None:
        s = _S(w, h)
        s.fill((255, 0, 255, 255))
        s.fill((0, 0, 0, 255), (0, 0, w // 2, h // 2))
        s.fill((0, 0, 0, 255), (w // 2, h // 2, w - w // 2, h - h // 2))
        _ph[(w, h)] = s
    return s


# ------------------------------------------------------------------ init
def init():
    global _ready
    if _ready:
        return
    _ready = True
    void = _S(48, 48)
    void.fill((0, 0, 0, 255))
    _floors[T_VOID] = [void]
    for t in FLOOR_TILES:
        lst = []
        for v in range(_NVAR.get(t, 6)):
            try:
                lst.append(_mk_floor(t, v))
            except Exception:
                lst.append(_placeholder(48, 48))
        _floors[t] = lst
    for t in TALL_TILES:
        for code in range(16):
            n, e, so, w = bool(code & 8), bool(code & 4), bool(code & 2), bool(code & 1)
            try:
                _tops[(t, n, e, so, w)] = _mk_top(t, n, e, so, w)
            except Exception:
                _tops[(t, n, e, so, w)] = _placeholder(48, 48)
        lst = []
        for v in range(6):
            try:
                lst.append(_mk_face(t, v))
            except Exception:
                lst.append(_placeholder(48, WALL_H))
        _faces[t] = lst
    for kind, d in _PROP_DEF.items():
        for v in range(d[3]):
            _mk_prop(kind, v)
    for kind in _WRECKABLE:
        for v in range(_PROP_DEF[kind][3]):
            prop_destroyed(kind, v)
    prop_destroyed('chair')
    for nm in ('scorch', 'oil', 'snow_footprint', 'shell', 'glass_shards', 'robot_parts'):
        decal(nm)
    for v in range(3):
        decal('blood', v)
    for sz in ((28, 12), (36, 14), (48, 18), (80, 28)):
        shadow(*sz)


# ------------------------------------------------------------------ district themes (round 2, area D)
# theme = district index 0..4 (set by world.World via gfx.set_district). Themed tiles and props are built lazily
# on first use and cached per theme, so init() time does not grow.
_theme = 0
_tfl, _ttop, _tface, _tprop = {}, {}, {}, {}
_THEMED_FLOORS = {0: (T_STREET, T_SIDEWALK), 1: (T_STREET, T_SIDEWALK, T_SNOW), 2: (T_STREET, T_SIDEWALK, T_ICE),
                  3: (T_STREET, T_SIDEWALK), 4: (T_STREET, T_SIDEWALK, T_SNOW, T_ICE)}
_TOPCOL = {0: ((108, 70, 54), (76, 84, 102), (92, 78, 66), (70, 92, 88)),
           1: ((152, 56, 54), (36, 98, 108), (118, 58, 130), (170, 118, 44)),
           2: ((160, 62, 46), (42, 92, 142), (58, 122, 88), (198, 128, 42), (110, 116, 130)),
           3: ((34, 46, 80), (40, 54, 88)),
           4: ((70, 22, 30), (60, 20, 36))}


def set_theme(d):
    global _theme
    try:
        _theme = max(0, min(4, int(d)))
    except Exception:
        _theme = 0


def _block_ci(d, x, y):
    if d == 2:
        return _hash(x // 4, y // 3) % 5
    return _hash(x // 7 + 3, y // 7 + 11) % len(_TOPCOL[d])


def _mk_tfloor(d, t, v):
    rs = random.Random(d * 9000 + t * 100 + v)
    R = rs.randrange
    sd = d * 7001 + t * 131 + v * 17
    if d == 0:  # Unterstadt: the base set, but broken and dirty
        src = _floors[t]
        s = src[v % len(src)].copy()
        if t == T_STREET:
            s.fill((14, 14, 10, 0), special_flags=pygame.BLEND_RGBA_SUB)
            _crack(s, rs, (30, 30, 46), R(48), R(48), 16 + v * 4, (84, 84, 104))
            if v == 4:  # patched asphalt
                x, y, w, h = R(4, 20), R(4, 20), R(14, 24), R(12, 22)
                s.fill((16, 16, 14, 0), (x, y, w, h), special_flags=pygame.BLEND_RGBA_SUB)
                pygame.draw.rect(s, (36, 36, 52), (x, y, w, h), 1)
            if v == 5:  # oily puddle with a neon glint
                cx, cy = R(14, 34), R(14, 34)
                pygame.draw.ellipse(s, (26, 28, 48), (cx - 11, cy - 6, 22, 12))
                pygame.draw.ellipse(s, (40, 46, 80), (cx - 9, cy - 4, 18, 8))
                s.fill((120, 200, 240), (cx - 4, cy - 2, 6, 1))
                s.fill((230, 90, 200), (cx, cy + 1, 4, 1))
        else:
            s.fill((10, 10, 6, 0), special_flags=pygame.BLEND_RGBA_SUB)
            _crack(s, rs, (40, 40, 56), R(48), R(48), 18, (120, 120, 140))
            if v == 5:  # missing slab corner: dirt
                x, y = R(2, 30), R(2, 30)
                pygame.draw.polygon(s, (50, 44, 48), ((x, y), (x + R(8, 16), y + 2), (x + R(4, 12), y + R(8, 14))))
            if v == 4:  # trampled newspaper
                s.fill((150, 148, 140), (R(6, 28), R(6, 30), 11, 8))
    elif d == 1:  # Neon-Basar
        if t == T_STREET:  # wet cobblestone
            base = (84, 74, 104)
            s = _tex(48, 48, (30, 26, 44), 3, sd, 2)
            for row in range(6):
                off = (row % 2) * 6
                for col in range(-1, 5):
                    x, y = col * 12 + off, row * 8
                    c = _a(base, rs.randint(-12, 12))
                    pygame.draw.rect(s, c, (x + 1, y + 1, 10, 6), border_radius=2)
                    s.fill(_a(c, 34), (x + 3, y + 1, 5, 1))
                    s.fill(_m(c, 0.66), (x + 2, y + 6, 8, 1))
                    if x + 12 > 48:  # wrap the stone that crosses the right edge
                        pygame.draw.rect(s, c, (x - 47, y + 1, 10, 6), border_radius=2)
            for _ in range(2 if v < 4 else 4):  # neon reflected in the wet stones
                _streak(s, rs, rs.choice((MAGENTA, CYAN, AMBER, MAGENTA)), 0.34)
            if v == 5:
                pygame.draw.ellipse(s, (36, 30, 66), (10, 16, 28, 16))
                s.fill((255, 120, 220), (18, 21, 10, 1))
                s.fill((110, 230, 255), (20, 26, 8, 1))
        elif t == T_SIDEWALK:  # warm mosaic tiles
            s = _tex(48, 48, (98, 76, 88), 5, sd, 4)
            _bevel_grid(s, 8, 8, (56, 40, 54), (136, 108, 112))
            for _ in range(1 + v % 2):
                gx, gy = R(6) * 8, R(6) * 8
                s.fill(rs.choice(((44, 124, 130), (196, 150, 60), (150, 60, 110), (220, 200, 170))), (gx + 2, gy + 2, 5, 5))
            if v == 4:
                _snow_blob(s, rs, R(12, 36), R(12, 36), 7, 4)
        else:  # trampled slush instead of deep snow
            s = _floors[T_SNOW][v % len(_floors[T_SNOW])].copy()
            s.fill((34, 40, 26, 0), special_flags=pygame.BLEND_RGBA_SUB)
            for _ in range(5):
                x, y = R(4, 40), R(4, 40)
                pygame.draw.ellipse(s, (120, 116, 150), (x, y, R(5, 10), R(3, 6)))
            _streak(s, rs, rs.choice((MAGENTA, AMBER)), 0.2)
    elif d == 2:  # Frosthafen
        if t == T_STREET:  # concrete quay slabs
            s = _tex(48, 48, (92, 100, 110), 5, sd, 5)
            s.fill((54, 60, 72), (0, 0, 48, 1))
            s.fill((54, 60, 72), (0, 0, 1, 48))
            s.fill((122, 130, 140), (1, 1, 47, 1))
            if v in (1, 3):
                _crack(s, rs, (56, 62, 74), R(48), R(48), 20, (126, 134, 144))
            if v in (0, 2):  # rust run-off and frost
                _streak(s, rs, (150, 84, 40), 0.3)
                _snow_blob(s, rs, R(10, 38), R(10, 38), R(4, 8), R(2, 4))
            if v == 4:  # hazard stripes
                for x in range(-48, 48, 12):
                    pygame.draw.polygon(s, (214, 176, 40), ((x, 30), (x + 6, 30), (x + 18, 18), (x + 12, 18)))
                s.fill((40, 40, 48), (0, 17, 48, 1))
                s.fill((40, 40, 48), (0, 30, 48, 1))
            if v == 5:  # mooring ring / drain
                pygame.draw.rect(s, (40, 46, 58), (12, 14, 24, 20))
                for x in range(14, 35, 4):
                    s.fill((110, 120, 134), (x, 15, 2, 18))
                pygame.draw.rect(s, (130, 138, 150), (12, 14, 24, 20), 1)
        elif t == T_SIDEWALK:  # steel checker plate
            s = _tex(48, 48, (74, 86, 100), 4, sd, 2)
            for y in range(0, 48, 6):
                for x in range(0, 48, 6):
                    if (x // 6 + y // 6) % 2:
                        pygame.draw.line(s, (128, 142, 158), (x + 1, y + 4), (x + 4, y + 1))
                    else:
                        pygame.draw.line(s, (48, 56, 70), (x + 1, y + 1), (x + 4, y + 4))
            s.fill((40, 46, 58), (0, 0, 48, 1))
            s.fill((40, 46, 58), (0, 0, 1, 48))
            for p in ((3, 3), (44, 3), (3, 44), (44, 44)):
                s.set_at(p, (190, 200, 214))
            if v % 3 == 0:
                _snow_blob(s, rs, R(10, 38), R(10, 38), R(5, 9), R(3, 5))
            if v == 4:
                _streak(s, rs, (170, 96, 44), 0.35)
        else:  # dark frozen water with floes
            s = _tex(48, 48, (18, 36, 60), 4, sd, 4)
            for _ in range(3 + v % 3):
                cx, cy, r = R(6, 42), R(6, 42), R(5, 11)
                pts = [(cx + int(math.cos(a * 1.05) * r * rs.uniform(0.7, 1.1)), cy + int(math.sin(a * 1.05) * r * rs.uniform(0.5, 0.9)))
                       for a in range(6)]
                pygame.draw.polygon(s, (176, 208, 232), pts)
                pygame.draw.polygon(s, (232, 244, 252), pts, 1)
            for _ in range(6):
                x, y = R(48), R(48)
                s.fill((60, 100, 140), (x, y, R(3, 9), 1))
    elif d == 3:  # Konzernviertel
        if t == T_STREET:  # polished dark stone
            s = _tex(48, 48, (46, 52, 76), 3, sd, 2, 1)
            s.fill((78, 90, 124), (0, 0, 48, 1))
            s.fill((78, 90, 124), (0, 0, 1, 48))
            s.fill((30, 34, 52), (0, 47, 48, 1))
            s.fill((30, 34, 52), (47, 0, 1, 48))
            for i in range(-48, 48):  # gloss band
                for k, tt in ((0, 0.10), (1, 0.16), (2, 0.10), (14, 0.07)):
                    _bp(s, i + k + v * 7, (47 - i) % 48, (190, 220, 255), tt) if 0 <= i + k + v * 7 < 48 else None
            if v == 4:  # light strip set into the stone
                s.fill((20, 26, 40), (4, 22, 40, 4))
                s.fill((150, 230, 255), (5, 23, 38, 2))
            if v == 5:
                pygame.draw.rect(s, (70, 82, 112), (12, 12, 24, 24), 1)
                pygame.draw.rect(s, (60, 70, 100), (16, 16, 16, 16), 1)
        else:  # pale stone slabs with inlays
            s = _tex(48, 48, (146, 154, 174), 4, sd, 3)
            _bevel_grid(s, 24, 24, (96, 104, 128), (196, 204, 222))
            if v in (1, 4):
                s.fill((90, 200, 230), (0, 23, 48, 1))
            if v == 2:
                _snow_blob(s, rs, R(12, 36), R(12, 36), 6, 3)
            if v == 5:
                pygame.draw.rect(s, (104, 112, 136), (14, 14, 20, 20), 1)
    else:  # Nordpol-Tower: everything is indoors
        if t == T_STREET:  # red carpet with gold pattern
            s = _tex(48, 48, (112, 24, 38), 5, sd, 3)
            for y in range(0, 48, 16):
                for x in range(0, 48, 16):
                    for k in range(4):
                        s.set_at((x + 8 - k, y + 4 + k), (214, 170, 80))
                        s.set_at((x + 8 + k, y + 4 + k), (214, 170, 80))
                        s.set_at((x + 8 - k, y + 12 - k), (170, 120, 60))
                        s.set_at((x + 8 + k, y + 12 - k), (170, 120, 60))
                    s.set_at((x, y), (176, 60, 70))
            for y in range(0, 48, 2):
                _shade(s, (0, y, 48, 1), -5)
            if v == 4:
                s.fill((214, 170, 80), (0, 23, 48, 1))
                s.fill((150, 104, 50), (0, 24, 48, 1))
        elif t == T_SIDEWALK:  # marble checker
            s = _S(48, 48)
            for j in range(2):
                for i in range(2):
                    c = (176, 168, 156) if (i + j) % 2 == 0 else (52, 48, 62)
                    s.blit(_tex(24, 24, c, 4, sd + i * 3 + j * 7, 3), (i * 24, j * 24))
                    s.fill(_a(c, 26), (i * 24, j * 24, 24, 1))
                    s.fill(_m(c, 0.7), (i * 24 + 23, j * 24, 1, 24))
            for _ in range(3):  # veins
                x, y = R(48), R(48)
                for k in range(R(6, 14)):
                    _bp(s, (x + k) % 48, (y + k // 2 + (k % 3 == 0)) % 48, (224, 220, 214), 0.45)
        elif t == T_SNOW:  # workshop planks
            s = _tex(48, 48, (132, 92, 58), 6, sd, 4)
            for y in range(0, 48, 12):
                s.fill((72, 46, 32), (0, y, 48, 1))
                s.fill((166, 122, 80), (0, y + 1, 48, 1))
                x = (y * 7 + v * 11) % 48
                s.fill((72, 46, 32), (x, y, 1, 12))
                s.set_at(((x + 3) % 48, y + 3), (60, 40, 30))
                s.set_at(((x + 45) % 48, y + 3), (60, 40, 30))
            if v == 4:  # wood shavings and a lost toy block
                s.fill((210, 60, 60), (R(8, 36), R(8, 36), 5, 5))
            if v == 5:
                for x in range(-48, 48, 12):
                    pygame.draw.polygon(s, (220, 220, 220), ((x, 28), (x + 6, 28), (x + 14, 20), (x + 8, 20)))
                    pygame.draw.polygon(s, (200, 40, 50), ((x + 6, 28), (x + 12, 28), (x + 20, 20), (x + 14, 20)))
        else:  # panorama glass floor: the city far below
            s = _tex(48, 48, (10, 12, 30), 2, sd, 2)
            for _ in range(5):  # streets of light
                if rs.random() < 0.5:
                    y = R(48)
                    for x in range(0, 48, 3):
                        s.set_at((x, y), rs.choice(((255, 190, 90), (255, 220, 150), (120, 90, 40))))
                else:
                    x = R(48)
                    for y in range(0, 48, 3):
                        s.set_at((x, y), rs.choice(((90, 220, 255), (255, 80, 200), (60, 80, 120))))
            for _ in range(26):
                s.set_at((R(48), R(48)), rs.choice(((255, 200, 110), (120, 230, 255), (255, 90, 200), (255, 255, 230))))
            for i in range(48):
                _bp(s, i, 47 - i, (150, 190, 255), 0.14)
                _bp(s, (i + 9) % 48, 47 - i, (150, 190, 255), 0.08)
            pygame.draw.rect(s, (96, 110, 140), (0, 0, 48, 48), 1)
            s.fill((170, 184, 210), (1, 1, 46, 1))
    return s


def _tfloor(d, t, h):
    v = 4 + (h // 13) % 2 if h % 13 == 0 else (h // 6) % 4      # the two special variants stay rare
    k = (d, t, v)
    s = _tfl.get(k)
    if s is None:
        try:
            s = _mk_tfloor(d, t, v)
        except Exception as e:
            print('themed floor failed', k, e)
            s = _floors[t][0]
        _tfl[k] = s
    return s


def _mk_ttop(d, n, e, so, w, ci):
    code = n * 8 + e * 4 + so * 2 + w
    rs = random.Random(d * 5000 + code * 10 + ci)
    R = rs.randrange
    base = _TOPCOL[d][ci % len(_TOPCOL[d])]
    s = _tex(48, 48, base, 5, d * 911 + code * 13 + ci, 3)
    if d in (0, 2):  # corrugated iron / container roofs
        step = 4 if d == 0 else 6
        for x in range(0, 48, step):
            s.fill(_a(base, 24), (x, 0, 1, 48))
            s.fill(_m(base, 0.7), (x + step // 2, 0, 1, 48))
        if d == 0:
            for _ in range(4):  # rust and a tarp patch
                x, y = R(4, 40), R(4, 40)
                pygame.draw.ellipse(s, (140, 76, 40), (x, y, R(4, 9), R(3, 7)))
            if code % 3 == 0:
                pygame.draw.rect(s, (40, 80, 120), (R(6, 20), R(6, 20), 18, 14))
        else:
            s.fill(_m(base, 0.6), (0, 23, 48, 1))
            for p in ((4, 4), (43, 4), (4, 43), (43, 43)):
                s.fill((220, 224, 232), (p[0], p[1], 2, 2))
        if rs.random() < 0.7:
            _snow_blob(s, rs, R(10, 38), R(10, 38), R(5, 11), R(3, 7))
    elif d == 1:  # glazed roof tiles
        for y in range(0, 48, 8):
            s.fill(_a(base, 30), (0, y, 48, 1))
            s.fill(_m(base, 0.58), (0, y + 7, 48, 1))
            for x in range((y // 8 % 2) * 4, 48, 8):
                s.fill(_m(base, 0.68), (x, y + 1, 1, 6))
        if rs.random() < 0.5:
            _snow_blob(s, rs, R(10, 38), R(10, 38), R(4, 8), R(3, 5))
    elif d == 3:  # glass roof with steel frame
        for k in (0, 24):
            s.fill((150, 166, 198), (k, 0, 2, 48))
            s.fill((150, 166, 198), (0, k, 48, 2))
        for i in range(48):
            _bp(s, i, 47 - i, (160, 200, 255), 0.22)
            _bp(s, (i + 6) % 48, 47 - i, (160, 200, 255), 0.12)
        if code % 2:
            s.fill((110, 200, 240), (R(4, 18), R(4, 18), 3, 2))
    else:  # tower: lacquered wall crown with gold inlay
        pygame.draw.rect(s, (200, 156, 70), (6, 6, 36, 36), 1)
        for p in ((6, 6), (41, 6), (6, 41), (41, 41), (24, 24)):
            s.fill((240, 206, 110), (p[0] - 1, p[1] - 1, 2, 2))
    _rim(s, n, e, so, w, base if d != 3 else (120, 136, 170), 3)
    return s


def _mk_tface(d, v, ci):
    H = WALL_H
    rs = random.Random(d * 300 + v * 7 + ci)
    R = rs.randrange
    sd = d * 77 + v * 5 + ci
    if d == 1:  # coloured plaster, cloth banners, paper lanterns
        base = ((150, 96, 84), (96, 110, 124), (140, 84, 120), (160, 130, 84))[ci % 4]
        s = _tex(48, H, base, 6, sd, 4)
        s.fill(_m(base, 0.6), (0, H - 6, 48, 6))
        if v in (1, 4):
            c = rs.choice((MAGENTA, CYAN, AMBER, RED))
            x = R(6, 30)
            s.fill(_m(c, 0.75), (x, 2, 12, 20))
            s.fill(c, (x, 2, 12, 2))
            for y in (8, 12, 16):
                s.fill((250, 240, 220), (x + 3, y, 6, 1))
        if v in (2, 5):
            for x in (10, 34):
                pygame.draw.line(s, (40, 30, 30), (x, 0), (x, 6))
                pygame.draw.ellipse(s, (230, 60, 50), (x - 4, 6, 9, 11))
                pygame.draw.ellipse(s, (255, 170, 90), (x - 2, 8, 5, 7))
                s.fill((210, 170, 70), (x - 2, 6, 5, 1))
        if v == 3:
            s.fill((36, 26, 30), (14, 6, 20, 14))
            s.fill((255, 196, 110), (16, 8, 16, 10))
            s.fill((36, 26, 30), (23, 8, 1, 10))
        _face_fx(s, rs, True, True, 2)
    elif d == 2:  # container sides
        base = _TOPCOL[2][ci % 5]
        s = _tex(48, H, _m(base, 0.82), 5, sd, 3)
        for x in range(0, 48, 6):
            s.fill(_a(base, 10), (x, 0, 2, H))
            s.fill(_m(base, 0.56), (x + 3, 0, 1, H))
        s.fill(_m(base, 0.5), (0, 0, 48, 2))
        s.fill(_m(base, 0.5), (0, H - 3, 48, 3))
        if v in (1, 4):
            _text((s,), rs.choice(('NF', 'K7', 'HX', '42', 'XM')), 8, 9, (236, 236, 228), 2)
        if v in (2, 5):
            for _ in range(3):
                x = R(4, 44)
                for y in range(R(4, 12), H - 3):
                    _bp(s, x, y, (120, 60, 30), 0.5)
        if v == 3:
            for x in range(4, 44, 8):
                pygame.draw.polygon(s, (220, 190, 50), ((x, H - 4), (x + 4, H - 4), (x + 8, H - 10), (x + 4, H - 10)))
        _face_fx(s, rs, True, True, 3)
    elif d == 3:  # glass curtain wall with lit offices
        s = _tex(48, H, (30, 40, 70), 3, sd, 2)
        for i in range(4):
            x = i * 12
            lit = _hash(v * 5 + i, ci + 3) % 3 == 0
            c = (176, 214, 250) if lit else (44, 60, 100)
            s.fill(c, (x + 1, 3, 10, 10))
            s.fill(_m(c, 0.8) if lit else (38, 52, 88), (x + 1, 15, 10, 10))
            s.fill(_a(c, 30), (x + 1, 3, 10, 1))
            if lit:
                s.fill((60, 70, 90), (x + 3, 8, 3, 5))
            for k in range(8):
                _bp(s, x + 2 + k, 12 - k, (220, 236, 255), 0.18)
            s.fill((150, 164, 196), (x, 0, 1, H))
        s.fill((150, 164, 196), (0, 13, 48, 2))
        s.fill((188, 200, 226), (0, 0, 48, 2))
        _face_fx(s, rs, False, True, 0)
    elif d == 4:  # wood panelling, candy-cane pilasters, garlands
        base = (104, 60, 44)
        s = _tex(48, H, base, 5, sd, 3)
        for x in range(0, 48, 12):
            s.fill((66, 36, 28), (x, 4, 1, H - 8))
            s.fill((140, 88, 60), (x + 1, 4, 1, H - 8))
        s.fill((214, 170, 80), (0, 3, 48, 1))
        s.fill((60, 20, 26), (0, H - 5, 48, 5))
        s.fill((214, 170, 80), (0, H - 6, 48, 1))
        if v in (1, 4):  # candy-cane pilaster
            for y in range(4, H - 6):
                for x in range(20, 28):
                    s.set_at((x, y), (236, 236, 240) if ((x + y) // 4) % 2 else (214, 40, 52))
            s.fill((255, 255, 255), (21, 4, 1, H - 10))
            s.fill((120, 20, 30), (27, 4, 1, H - 10))
        if v in (2, 5):  # garland with baubles
            for x in range(48):
                y = 8 + int(4 * math.sin(x / 48 * math.pi))
                s.fill((30, 110, 60), (x, y, 1, 3))
                if x % 8 == 4:
                    s.fill(rs.choice((RED, AMBER, CYAN)), (x, y + 2, 2, 2))
        if v == 3:  # framed picture window: night sky
            s.fill((200, 156, 70), (12, 6, 24, 14))
            s.fill((14, 18, 44), (13, 7, 22, 12))
            for _ in range(7):
                s.set_at((R(14, 34), R(8, 18)), (255, 220, 150))
        _face_fx(s, rs, False, False)
    else:
        return None
    return s


def _themed_top(tile_id, n, e, so, w, x, y):
    d = _theme
    ci = _block_ci(d, x, y)
    k = (d, bool(n), bool(e), bool(so), bool(w), ci)
    s = _ttop.get(k)
    if s is None:
        try:
            s = _mk_ttop(d, bool(n), bool(e), bool(so), bool(w), ci)
        except Exception as ex:
            print('themed top failed', k, ex)
            s = _tops.get((tile_id, bool(n), bool(e), bool(so), bool(w))) or _placeholder(48, 48)
        _ttop[k] = s
    return s


def _themed_face(x, y):
    d = _theme
    ci = _block_ci(d, x, y)
    h = _hash(x, 7919 + y)
    v = (1, 3, 4, 5, 2)[(h // 3) % 5] if h % 3 == 0 else (0, 2, 0)[(h // 3) % 3]
    if d == 3:
        v = h % 6
    k = (d, v, ci)
    if k not in _tface:
        try:
            _tface[k] = _mk_tface(d, v, ci)
        except Exception as ex:
            print('themed face failed', k, ex)
            _tface[k] = None
    return _tface[k]


# ---- themed props: same footprint and sprite size as the base prop, different look
def tp_lamp_basar(P, v):  # wooden pole with paper lanterns
    c = (104, 68, 50)
    P.rc(c, (22, 14, 4, 92))
    P.rc(_a(c, 34), (22, 14, 1, 92))
    P.rc(_m(c, 0.6), (25, 14, 1, 92))
    P.box(19, 100, 10, 8, _m(c, 0.8))
    P.rc(c, (6, 12, 36, 3))
    P.rc(_a(c, 34), (6, 12, 36, 1))
    for i, hx in enumerate((10, 38)):
        P.ln((40, 30, 30), (hx, 15), (hx, 20))
        col = ((236, 60, 50), (255, 150, 60), (240, 70, 170))[(v + i) % 3]
        pygame.draw.ellipse(P.s, col, (hx - 6, 20, 13, 16))
        pygame.draw.ellipse(P.g, _m(col, 0.9), (hx - 6, 20, 13, 16))
        pygame.draw.ellipse(P.s, (255, 226, 150), (hx - 3, 23, 7, 10))
        pygame.draw.ellipse(P.g, (255, 226, 150), (hx - 3, 23, 7, 10))
        P.rc((214, 170, 70), (hx - 3, 19, 7, 2))
        P.rc((214, 170, 70), (hx - 3, 35, 7, 2))
        P.rc((200, 40, 40), (hx, 37, 1, 5))
    P.rc((230, 220, 200), (27, 44, 8, 18))
    for y in (47, 51, 55):
        P.rc((150, 40, 40), (29, y, 4, 2))
    P.snow(7, 11, 34, 2)


def tp_lamp_hafen(P, v):  # lattice mast with sodium floodlights
    c = (88, 96, 108)
    for y in range(20, 100, 10):
        P.ln(_m(c, 0.8), (20, y), (27, y + 10))
        P.ln(_m(c, 0.8), (27, y), (20, y + 10))
    P.rc(c, (19, 16, 2, 86))
    P.rc(c, (27, 16, 2, 86))
    P.rc(_a(c, 36), (19, 16, 1, 86))
    P.box(15, 100, 18, 8, (60, 64, 74))
    for x in range(15, 33, 6):
        P.rc((220, 180, 40), (x, 104, 3, 3))
    P.box(4, 4, 40, 12, (50, 54, 66))
    for hx in (6, 19, 32):
        P.G((255, 176, 70), (hx, 7, 10, 7))
        P.G((255, 232, 170), (hx + 2, 9, 6, 3))
    P.led(RED, 23, 1, 2, 2)
    P.snow(5, 3, 38, 2)


def tp_lamp_konzern(P, v):  # slim light pillar
    c = (190, 198, 214)
    P.rc(c, (22, 40, 4, 62))
    P.rc((240, 244, 252), (22, 40, 1, 62))
    P.rc(_m(c, 0.6), (25, 40, 1, 62))
    P.box(17, 100, 14, 8, (120, 128, 148))
    P.G((120, 200, 255), (20, 8, 8, 34))
    P.G((214, 238, 255), (22, 6, 4, 36))
    P.G((255, 255, 255), (23, 8, 2, 32))
    P.rc((60, 70, 96), (19, 4, 10, 3))
    P.rc((60, 70, 96), (19, 41, 10, 2))
    P.G((90, 220, 255), (14, 60, 20, 1))
    P.G((90, 220, 255), (16, 64, 16, 1))
    P.led((255, 60, 60), 23, 72, 2, 2)


def tp_lamp_tower(P, v):  # candy-cane column with a golden star lamp
    for y in range(22, 102):
        for x in range(20, 28):
            P.px((238, 238, 242) if ((x + y) // 5) % 2 else (212, 38, 52), x, y)
    P.rc((255, 255, 255), (21, 22, 1, 80))
    P.rc((130, 24, 34), (27, 22, 1, 80))
    P.box(16, 100, 16, 8, (190, 150, 70))
    P.box(17, 18, 14, 5, (190, 150, 70))
    P.Gpoly((255, 214, 110), ((24, 0), (27, 7), (34, 8), (29, 12), (31, 18), (24, 15), (17, 18), (19, 12), (14, 8), (21, 7)))
    P.Gc((255, 250, 220), (24, 10), 3)
    for i, y in enumerate((38, 58, 78)):
        P.rc((30, 110, 60), (19, y, 10, 3))
        P.led((AMBER, RED, CYAN)[(i + v) % 3], 23, y + 2, 2, 2)


def tp_car_tower(P, v):  # toy-factory cart loaded with presents
    body = ((196, 44, 54), (40, 130, 80), (60, 96, 180), (200, 150, 50))[v % 4]
    P.box3(8, 26, 84, 26, 8, body)
    P.rc((214, 170, 80), (8, 40, 84, 2))
    for x in (20, 74):
        pygame.draw.circle(P.s, (30, 28, 40), (x, 52), 7)
        pygame.draw.circle(P.s, (214, 170, 80), (x, 52), 3)
    rs = P.rs
    x = 12
    while x < 80:
        w, h = rs.randint(12, 20), rs.randint(10, 20)
        c = rs.choice(((220, 60, 70), (60, 160, 220), (240, 200, 80), (90, 200, 120), (230, 230, 236)))
        P.box(x, 28 - h, w, h, c)
        P.rc((250, 240, 220) if c[0] < 225 else (200, 40, 50), (x + w // 2 - 1, 28 - h, 2, h))
        P.rc((250, 240, 220) if c[0] < 225 else (200, 40, 50), (x, 28 - h // 2 - 1, w, 2))
        x += w + 1
    P.led(AMBER, 10, 30, 3, 3)
    P.led(RED, 87, 30, 3, 3)


def tp_dumpster_tower(P, v):  # big open toy crate
    P.box3(4, 14, 48, 30, 8, (150, 100, 60))
    P.rc((90, 56, 36), (4, 30, 48, 2))
    for i, x in enumerate((8, 20, 32, 42)):
        c = ((220, 60, 70), (60, 160, 220), (240, 200, 80), (90, 200, 120))[(i + v) % 4]
        P.box(x, 8 + (i % 2) * 3, 9, 9, c)
    _text((P.s,), 'TOYS', 12, 33, (240, 226, 190), 1)


_THEME_PROPS = {(1, 'streetlamp'): tp_lamp_basar, (2, 'streetlamp'): tp_lamp_hafen, (3, 'streetlamp'): tp_lamp_konzern,
                (4, 'streetlamp'): tp_lamp_tower, (4, 'car'): tp_car_tower, (4, 'dumpster'): tp_dumpster_tower}


def _themed_prop(kind, variant):
    fn = _THEME_PROPS.get((_theme, kind))
    if fn is None:
        return None
    d = _PROP_DEF[kind]
    try:
        v = int(variant) % d[3]
    except Exception:
        v = 0
    k = (_theme, kind, v)
    r = _tprop.get(k)
    if r is None:
        P = _P(d[0], d[1], _hash(_theme * 97 + len(kind), v) & 0xFFFFFF)
        try:
            fn(P, v)
            r = _finish(P, 4)
        except Exception as ex:
            print('themed prop failed', k, ex)
            r = (_props.get((kind, v)) or _placeholder(d[0], d[1]), _glows.get((kind, v)))
        _tprop[k] = r
    return r
