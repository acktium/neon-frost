"""NEON FROST - procedural character / weapon / icon / UI art (no asset files).

Everything is drawn pixel by pixel in code. Call init() once (works without a display).
"""
import math
import random
from types import SimpleNamespace

import pygame

import const

SA = pygame.SRCALPHA
OUT = (14, 12, 26)
WHITE = (240, 244, 250)
SKINS = [(236, 188, 150), (205, 150, 110), (150, 100, 72), (250, 212, 184), (118, 80, 60), (224, 172, 130)]
SKIN_BIG = (198, 142, 102)   # Lemar: lightskin, braun
SKIN_SMALL = (244, 204, 172) # Lian: der andere, heller
HAIR_BIG = (38, 28, 26)      # Lemar: dunkle Locken
HAIR_SMALL = (62, 48, 42)


def S(w, h):
    return pygame.Surface((int(w), int(h)), SA)


def lit(c, f=1.28):
    return tuple(min(255, int(v * f + 14)) for v in c[:3])


def drk(c, f=0.7):
    return tuple(max(0, int(v * f)) for v in c[:3])


def mix(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def _part(s, x, y, w, h, c, r=2, ol=True, sh=True):
    x, y, w, h = int(x), int(y), int(w), int(h)
    if w <= 0 or h <= 0:
        return
    r = max(0, min(r, w // 2, h // 2))
    if ol:
        pygame.draw.rect(s, OUT, (x - 1, y - 1, w + 2, h + 2), border_radius=(r + 1 if r else 0))
    pygame.draw.rect(s, c, (x, y, w, h), border_radius=r)
    if sh and w >= 3 and h >= 3:
        hl, sd = lit(c), drk(c)
        s.fill(hl, (x + r, y, max(1, w - 2 * r - 1), 1))
        s.fill(hl, (x, y + r, 1, max(1, h - 2 * r - 1)))
        s.fill(sd, (x + w - 1, y + r + 1, 1, max(1, h - 2 * r - 1)))
        s.fill(sd, (x + r + 1, y + h - 1, max(1, w - 2 * r - 1), 1))
        if w >= 7:
            s.fill(drk(c, .87), (x + w - 2, y + r + 1, 1, max(1, h - 2 * r - 2)))


class Cv:
    """canvas with a colour layer and an emissive layer"""

    def __init__(self, w, h):
        self.s = S(w, h)
        self.g = S(w, h)
        self.w, self.h = w, h

    def part(self, x, y, w, h, c, r=2, ol=True, sh=True):
        _part(self.s, x, y, w, h, c, r, ol, sh)

    def multi(self, parts):
        for (x, y, w, h, c, r) in parts:
            if w > 0 and h > 0:
                rr = max(0, min(r, int(w) // 2, int(h) // 2))
                pygame.draw.rect(self.s, OUT, (int(x) - 1, int(y) - 1, int(w) + 2, int(h) + 2),
                                 border_radius=(rr + 1 if rr else 0))
        for (x, y, w, h, c, r) in parts:
            _part(self.s, x, y, w, h, c, r, ol=False)

    def rect(self, x, y, w, h, c):
        if w > 0 and h > 0:
            self.s.fill(c, (int(x), int(y), int(w), int(h)))

    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.s.set_at((int(x), int(y)), c)

    def em(self, x, y, w, h, c):
        if w > 0 and h > 0:
            self.s.fill(c, (int(x), int(y), int(w), int(h)))
            self.g.fill(c, (int(x), int(y), int(w), int(h)))

    def line(self, a, b, c, w=1):
        pygame.draw.line(self.s, c, a, b, w)

    def eline(self, a, b, c, w=1):
        pygame.draw.line(self.s, c, a, b, w)
        pygame.draw.line(self.g, c, a, b, w)

    def ell(self, x, y, w, h, c, ol=True, sh=True):
        x, y, w, h = int(x), int(y), int(w), int(h)
        if ol:
            pygame.draw.ellipse(self.s, OUT, (x - 1, y - 1, w + 2, h + 2))
        pygame.draw.ellipse(self.s, drk(c, .8) if sh else c, (x, y, w, h))
        if sh and w > 4 and h > 4:
            pygame.draw.ellipse(self.s, c, (x, y, w - 2, h - 2))
            pygame.draw.ellipse(self.s, lit(c, 1.15), (x + w // 6, y + h // 6, max(2, w // 3), max(2, h // 3)))

    def eell(self, x, y, w, h, c):
        pygame.draw.ellipse(self.s, c, (int(x), int(y), int(w), int(h)))
        pygame.draw.ellipse(self.g, c, (int(x), int(y), int(w), int(h)))

    def poly(self, pts, c, ol=True):
        pygame.draw.polygon(self.s, c, pts)
        if ol:
            pygame.draw.polygon(self.s, OUT, pts, 1)

    def epoly(self, pts, c):
        pygame.draw.polygon(self.s, c, pts)
        pygame.draw.polygon(self.g, c, pts)

    def finish(self, flip=False, outline=True):
        s, g = self.s, self.g
        if outline:
            s = _outline(s)
        has = True
        try:   # keep only emissive pixels that are still visible
            a = pygame.surfarray.pixels3d(s)
            b = pygame.surfarray.pixels3d(g)
            ga = pygame.surfarray.pixels_alpha(g)
            ga[(a != b).any(axis=2)] = 0
            has = bool(ga.any())
            del a, b, ga
        except Exception:
            has = pygame.mask.from_surface(g).count() > 0
        if flip:
            s = pygame.transform.flip(s, True, False)
            g = pygame.transform.flip(g, True, False)
        return s, (g if has else None)


def _outline(s, col=OUT):
    m = pygame.mask.from_surface(s, 1)
    o = m.to_surface(S(*s.get_size()), setcolor=col, unsetcolor=(0, 0, 0, 0))
    out = S(*s.get_size())
    for d in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        out.blit(o, d)
    out.blit(s, (0, 0))
    return out


# =====================================================================================
# humanoid rig
# =====================================================================================
def _eyes(c, hx, hy, hw, col=(34, 26, 44)):
    c.rect(hx + 3, hy + 6, 2, 2, col)
    c.rect(hx + hw - 5, hy + 6, 2, 2, col)
    c.px(hx + 3, hy + 6, (250, 250, 255))
    c.px(hx + hw - 5, hy + 6, (250, 250, 255))


def _head(c, k, spec):
    G = spec.get
    hx, hy, hw, hh, f = k.hx, k.hy, k.hw, k.hh, k.f
    cx = hx + hw // 2
    skin = G('skin', SKINS[0])
    hair = G('hair')
    hs = G('hairstyle', 'short')
    hat = G('hat')
    hatc = G('hatc', (200, 40, 50))
    face = G('face', ())
    visc = G('visc', (80, 240, 255))
    headc = G('headc', skin)
    hl = lit(hair, 1.5) if hair else None
    if hat == 'hood':
        c.part(hx - 2, hy - 2, hw + 4, hh + 3, hatc, r=6)
    if hat == 'hood_down':
        if f == 'down':
            c.part(hx - 2, hy + hh - 5, hw + 4, 6, hatc, r=3)
        elif f == 'right':
            c.part(hx - 4, hy + hh - 6, 9, 8, hatc, r=3)
    if hat == 'santa':
        pts = [(hx, hy + 2), (hx + 3, hy - 5), (hx + hw - 1, hy - 7), (hx + hw + 4, hy - 2), (hx + hw, hy + 2)]
        if f == 'right':
            pts = [(hx + hw, hy + 2), (hx + hw - 3, hy - 5), (hx + 1, hy - 7), (hx - 4, hy - 2), (hx, hy + 2)]
        c.poly(pts, hatc)
        c.line((hx + 4, hy - 4), (hx + hw - 3, hy - 5), lit(hatc))
        if f == 'right':
            c.part(hx - 7, hy - 3, 5, 5, WHITE, r=2)
        else:
            c.part(hx + hw + 2, hy - 3, 5, 5, WHITE, r=2)
    c.part(hx, hy, hw, hh, headc, r=4)
    # ---- hair
    if hair and hat not in ('fullhelm',):
        if f == 'down':
            if hs in ('short', 'long', 'bun', 'quiff'):
                c.part(hx, hy, hw, 5, hair, r=3, ol=False)
                c.rect(hx, hy + 4, 2, 3, hair)
                c.rect(hx + hw - 2, hy + 4, 2, 3, drk(hair, .85))
                c.px(hx + 4, hy + 5, hair)
                c.px(hx + 8, hy + 5, hair)
            if hs == 'quiff':
                c.part(hx + 2, hy - 2, hw - 4, 4, hair, r=2)
                c.rect(hx + 4, hy - 1, 4, 1, hl)
                c.px(hx + 9, hy + 1, hl)
                c.rect(hx + 5, hy + 5, 4, 1, hair)
            if hs == 'long':
                c.part(hx - 1, hy + 3, 3, hh + 1, hair, r=1)
                c.part(hx + hw - 2, hy + 3, 3, hh + 1, drk(hair, .85), r=1)
            if hs == 'bun':
                c.part(cx - 3, hy - 4, 6, 5, hair, r=2)
            if hs == 'mohawk':
                c.part(cx - 2, hy - 6, 4, 10, hair, r=1)
                c.em(cx - 1, hy - 5, 2, 8, lit(hair))
            if hs == 'curly':
                c.multi([(hx - 1, hy - 3, hw + 2, 8, hair, 4), (hx, hy - 5, 5, 5, hair, 2),
                         (hx + 5, hy - 6, 5, 5, hair, 2), (hx + 10, hy - 5, 4, 5, hair, 2),
                         (hx - 2, hy, 3, 6, hair, 1), (hx + hw - 1, hy, 3, 6, hair, 1)])
                for dx, dy in ((2, -2), (5, 0), (8, -3), (11, -1), (3, 2), (7, 3), (10, 2), (0, 3), (13, 3), (6, -4)):
                    c.px(hx + dx, hy + dy, hl)
                for dx, dy in ((4, -1), (9, 0), (1, 1), (12, 1), (6, 1)):
                    c.px(hx + dx, hy + dy, drk(hair, .6))
        elif f == 'up':
            if hs in ('short', 'long', 'bun', 'quiff'):
                c.part(hx, hy, hw, hh - 2, hair, r=4, ol=False)
                for i in range(3, hw - 2, 3):
                    c.rect(hx + i, hy + 3, 1, hh - 7, drk(hair, .8))
            if hs == 'quiff':
                c.part(hx + 2, hy - 2, hw - 4, 4, hair, r=2)
                c.rect(hx + 2, hy + hh - 4, hw - 4, 2, mix(hair, skin, .45))
            if hs == 'long':
                c.part(hx - 1, hy + 1, hw + 2, hh + 4, hair, r=4)
                for i in range(2, hw, 3):
                    c.rect(hx + i, hy + 4, 1, hh - 2, drk(hair, .8))
            if hs == 'bun':
                c.part(cx - 3, hy - 4, 6, 5, hair, r=2)
            if hs == 'mohawk':
                c.part(cx - 2, hy - 6, 4, hh + 3, hair, r=1)
                c.em(cx - 1, hy - 5, 2, hh, lit(hair))
            if hs == 'curly':
                c.multi([(hx - 1, hy - 3, hw + 2, hh, hair, 5), (hx, hy - 5, 5, 5, hair, 2),
                         (hx + 5, hy - 6, 5, 5, hair, 2), (hx + 10, hy - 5, 4, 5, hair, 2),
                         (hx - 2, hy, 3, 7, hair, 1), (hx + hw - 1, hy, 3, 7, hair, 1)])
                for dx, dy in ((2, -2), (5, 0), (8, -3), (11, -1), (3, 3), (7, 2), (10, 4), (1, 6), (12, 7), (6, -4),
                               (5, 6), (8, 8), (3, 9), (10, 9)):
                    c.px(hx + dx, hy + dy, hl)
                for dx, dy in ((4, -1), (9, 0), (2, 4), (11, 2), (6, 4), (7, 7), (4, 8)):
                    c.px(hx + dx, hy + dy, drk(hair, .6))
        else:
            if hs in ('short', 'long', 'bun', 'quiff'):
                c.part(hx, hy, hw, 5, hair, r=3, ol=False)
                c.rect(hx, hy + 4, hw // 2, hh - 7, hair)
                c.rect(hx + 2, hy + 4, 1, hh - 8, drk(hair, .8))
            if hs == 'quiff':
                c.part(hx + 4, hy - 2, hw - 4, 4, hair, r=2)
                c.rect(hx + 7, hy - 1, 4, 1, hl)
                c.rect(hx + 1, hy + hh - 4, hw // 2 - 2, 2, mix(hair, skin, .45))
            if hs == 'long':
                c.part(hx - 1, hy + 2, hw // 2 + 1, hh + 3, hair, r=2)
            if hs == 'bun':
                c.part(hx - 3, hy + 1, 5, 5, hair, r=2)
            if hs == 'mohawk':
                c.part(hx + 1, hy - 6, hw - 3, 8, hair, r=2)
                c.em(hx + 2, hy - 5, hw - 5, 5, lit(hair))
            if hs == 'curly':
                c.multi([(hx - 1, hy - 3, hw + 1, 8, hair, 4), (hx, hy - 5, 5, 5, hair, 2),
                         (hx + 5, hy - 6, 5, 5, hair, 2), (hx + 9, hy - 4, 4, 5, hair, 2),
                         (hx - 2, hy, hw // 2 + 1, hh - 5, hair, 3)])
                for dx, dy in ((2, -2), (5, 0), (8, -3), (11, -1), (3, 2), (7, 3), (0, 4), (2, 6), (4, 5), (6, -4)):
                    c.px(hx + dx, hy + dy, hl)
                for dx, dy in ((4, -1), (9, 0), (1, 2), (3, 4)):
                    c.px(hx + dx, hy + dy, drk(hair, .6))
    # ---- default face
    covered = any(a in face for a in ('goggles', 'visor', 'shades', 'gasmask', 'eyes', 'robot', 'skull'))
    if f == 'down':
        if not covered and hat != 'fullhelm':
            _eyes(c, hx, hy, hw)
            if hair and 'cybereye' not in face:
                c.rect(hx + 3, hy + 5, 2, 1, mix(hair, skin, .25))
                c.rect(hx + hw - 5, hy + 5, 2, 1, mix(hair, skin, .25))
        if not any(a in face for a in ('gasmask', 'mask', 'beard', 'robot', 'skull')) and hat != 'fullhelm':
            c.rect(cx - 1, hy + 10, 3, 1, drk(skin, .62))
            c.px(cx, hy + 8, drk(skin, .8))
    elif f == 'right':
        if not covered and hat != 'fullhelm':
            c.rect(hx + hw - 4, hy + 6, 2, 2, (34, 26, 44))
            c.px(hx + hw - 4, hy + 6, (250, 250, 255))
        if hat != 'fullhelm' and not any(a in face for a in ('gasmask', 'robot', 'skull')):
            c.px(hx + hw - 1, hy + 8, drk(skin, .85))
            c.rect(hx + hw - 3, hy + 10, 2, 1, drk(skin, .62))
    # ---- hats
    if hat == 'beanie':
        c.part(hx - 1, hy - 2, hw + 2, 7 if f != 'up' else 10, hatc, r=3)
        c.rect(hx, hy + 2 if f != 'up' else hy + 5, hw, 2, lit(hatc, 1.15))
        for i in range(1, hw, 2):
            c.px(hx + i, hy + 3 if f != 'up' else hy + 6, drk(hatc, .8))
        c.part(cx - 2, hy - 5, 4, 4, G('pomc', WHITE), r=2)
    elif hat == 'hood':
        if f == 'down':
            c.part(hx - 1, hy - 1, hw + 2, 5, hatc, r=3, ol=False)
            c.rect(hx - 1, hy + 3, 2, hh - 3, hatc)
            c.rect(hx + hw - 1, hy + 3, 2, hh - 3, drk(hatc, .8))
            c.rect(hx + 1, hy + 4, hw - 2, 1, drk(hatc, .6))
        elif f == 'up':
            c.part(hx - 1, hy - 1, hw + 2, hh + 2, hatc, r=5, ol=False)
            c.rect(cx, hy + 2, 1, hh - 3, drk(hatc, .75))
        else:
            c.part(hx - 1, hy - 1, hw - 3, hh + 2, hatc, r=4, ol=False)
            c.part(hx - 1, hy - 1, hw + 1, 5, hatc, r=3, ol=False)
            c.rect(hx + hw - 5, hy + 4, 1, hh - 5, drk(hatc, .6))
    elif hat == 'hood_down' and f == 'up':
        c.part(hx - 1, hy + hh - 5, hw + 2, 9, hatc, r=4)
        c.rect(hx + 2, hy + hh - 2, hw - 4, 3, drk(hatc, .65))
    elif hat == 'helmet':
        if f == 'down':
            c.part(hx - 1, hy - 1, hw + 2, 7, hatc, r=4)
            c.rect(hx - 1, hy + 5, 2, 5, hatc)
            c.rect(hx + hw - 1, hy + 5, 2, 5, drk(hatc, .8))
        elif f == 'up':
            c.part(hx - 1, hy - 1, hw + 2, hh, hatc, r=4)
        else:
            c.part(hx - 1, hy - 1, hw + 2, 7, hatc, r=4)
            c.part(hx - 1, hy + 4, hw // 2 + 1, hh - 5, hatc, r=2, ol=False)
    elif hat == 'fullhelm':
        c.part(hx - 1, hy - 1, hw + 2, hh + 1, hatc, r=5)
        c.rect(hx + 1, hy + hh - 3, hw - 2, 1, drk(hatc, .6))
        if f == 'up':
            c.rect(cx - 2, hy + 5, 4, 5, drk(hatc, .7))
    elif hat == 'cap':
        c.part(hx - 1, hy - 2, hw + 2, 6 if f != 'up' else 8, hatc, r=2)
        if f == 'down':
            c.part(hx - 2, hy + 3, hw + 4, 2, drk(hatc, .6), r=0)
            c.rect(cx - 1, hy - 1, 3, 3, G('badge', (240, 200, 80)))
        elif f == 'right':
            c.part(hx + hw - 4, hy + 3, 7, 2, drk(hatc, .6), r=0)
    elif hat == 'santa':
        c.part(hx - 1, hy, hw + 2, 4, WHITE, r=2)
    elif hat == 'elf':
        pts = [(hx - 1, hy + 2), (cx - 1, hy - 9), (cx + 3, hy - 10), (hx + hw + 1, hy + 2)]
        c.poly(pts, hatc)
        c.part(hx - 1, hy, hw + 2, 3, (220, 40, 50), r=1)
        c.em(cx + 2, hy - 12, 3, 3, (255, 220, 90))
    # ---- face gear
    dk = (26, 26, 38)
    if f == 'down':
        if 'stubble' in face:
            c.rect(hx + 2, hy + 10, hw - 4, 3, mix(skin, (70, 60, 66), .4))
            c.rect(hx + 1, hy + 9, 1, 3, mix(skin, (70, 60, 66), .4))
            c.rect(hx + hw - 2, hy + 9, 1, 3, mix(skin, (70, 60, 66), .4))
            c.rect(cx - 1, hy + 10, 3, 1, drk(skin, .5))
        if 'beard' in face:
            bc = G('beardc', WHITE)
            c.part(hx, hy + 8, hw, hh - 4, bc, r=4)
            c.rect(hx + 2, hy + 8, hw - 4, 2, lit(bc, 1.05))
            c.rect(cx - 1, hy + 10, 3, 1, (150, 60, 60))
            c.px(cx - 3, hy + hh + 2, drk(bc, .8))
            c.px(cx + 2, hy + hh + 1, drk(bc, .8))
        if 'mask' in face:
            mc = G('maskc', dk)
            c.rect(hx + 1, hy + 8, hw - 2, hh - 9, mc)
            c.rect(hx + 2, hy + 10, hw - 4, 1, lit(mc, 1.3))
        if 'skull' in face:
            c.part(hx + 1, hy + 4, hw - 2, hh - 5, (225, 225, 215), r=3, ol=False)
            c.rect(hx + 3, hy + 6, 3, 3, dk)
            c.rect(hx + hw - 6, hy + 6, 3, 3, dk)
            c.em(hx + 4, hy + 7, 1, 1, (255, 60, 60))
            c.em(hx + hw - 5, hy + 7, 1, 1, (255, 60, 60))
            c.px(cx, hy + 9, dk)
            for i in range(3, hw - 3, 2):
                c.px(hx + i, hy + 11, dk)
        if 'goggles' in face:
            c.rect(hx, hy + 5, hw, 4, dk)
            c.em(hx + 2, hy + 6, 4, 2, visc)
            c.em(hx + hw - 6, hy + 6, 4, 2, visc)
            c.px(hx + 2, hy + 6, lit(visc, 1.4))
            c.px(hx + hw - 6, hy + 6, lit(visc, 1.4))
        if 'goggles_up' in face:
            c.rect(hx, hy + 1, hw, 4, dk)
            c.em(hx + 2, hy + 2, 4, 2, visc)
            c.em(hx + hw - 6, hy + 2, 4, 2, visc)
            c.px(hx + 2, hy + 2, lit(visc, 1.4))
            c.px(hx + hw - 6, hy + 2, lit(visc, 1.4))
        if 'headband' in face:
            c.rect(hx, hy + 2, hw, 2, dk)
            c.em(cx - 2, hy + 2, 4, 1, visc)
        if 'neckmask' in face:
            c.part(hx + 2, hy + hh - 2, hw - 4, 4, (30, 30, 44), r=1)
        if 'neckgas' in face:
            c.part(cx - 4, hy + hh - 1, 8, 6, (60, 62, 72), r=2)
            c.rect(cx - 2, hy + hh + 1, 4, 3, (30, 30, 36))
            c.part(cx - 7, hy + hh + 1, 3, 4, (120, 122, 130), r=1)
        if 'visor' in face:
            c.rect(hx, hy + 5, hw, 4, dk)
            c.em(hx + 1, hy + 6, hw - 2, 2, visc)
            c.em(hx + 2, hy + 6, 3, 1, lit(visc, 1.5))
        if 'shades' in face:
            c.rect(hx + 1, hy + 5, hw - 2, 1, dk)
            c.em(hx + 1, hy + 6, 5, 2, visc)
            c.em(hx + hw - 6, hy + 6, 5, 2, visc)
            c.px(hx + 2, hy + 6, lit(visc, 1.5))
        if 'gasmask' in face:
            c.part(hx + 1, hy + 8, hw - 2, hh - 7, (50, 52, 60), r=3)
            c.part(hx - 2, hy + 10, 4, 5, (110, 112, 120), r=1)
            c.part(hx + hw - 2, hy + 10, 4, 5, (110, 112, 120), r=1)
            c.rect(cx - 1, hy + 11, 3, 3, (30, 30, 36))
            c.em(hx + 2, hy + 5, 4, 3, visc)
            c.em(hx + hw - 6, hy + 5, 4, 3, visc)
            c.px(hx + 2, hy + 5, lit(visc, 1.5))
        if 'eyes' in face:
            c.em(hx + 3, hy + 6, 2, 2, visc)
            c.em(hx + hw - 5, hy + 6, 2, 2, visc)
        if 'robot' in face:
            c.rect(hx + 1, hy + 4, hw - 2, 5, dk)
            c.em(hx + 2, hy + 5, 3, 3, visc)
            c.em(hx + hw - 5, hy + 5, 3, 3, visc)
            c.px(hx + 2, hy + 5, lit(visc, 1.6))
            c.px(hx + hw - 5, hy + 5, lit(visc, 1.6))
        if 'glasses' in face:
            c.rect(hx + 2, hy + 5, 4, 1, dk)
            c.rect(hx + hw - 6, hy + 5, 4, 1, dk)
            c.rect(hx + 2, hy + 8, 4, 1, dk)
            c.rect(hx + hw - 6, hy + 8, 4, 1, dk)
            c.px(hx + 6, hy + 6, dk)
            c.px(hx + 7, hy + 6, dk)
            c.em(hx + 2, hy + 6, 1, 1, (170, 230, 255))
            c.em(hx + hw - 6, hy + 6, 1, 1, (170, 230, 255))
        if 'cybereye' in face:
            c.rect(hx + 2, hy + 5, 4, 4, (90, 92, 104))
            c.em(hx + 3, hy + 6, 2, 2, (255, 60, 40))
        if 'tape' in face:
            c.rect(hx + 2, hy + 9, hw - 4, 3, (170, 170, 180))
        if 'moustache' in face:
            c.rect(cx - 3, hy + 9, 7, 2, G('beardc', (60, 40, 30)))
    elif f == 'up':
        if any(a in face for a in ('goggles', 'gasmask')):
            c.rect(hx, hy + 6, hw, 2, dk)
        if 'goggles_up' in face:
            c.rect(hx, hy + 2, hw, 2, dk)
        if 'headband' in face:
            c.rect(hx, hy + 2, hw, 2, dk)
            c.part(cx - 1, hy + 3, 3, 6, dk, r=1)
        if 'shades' in face:
            c.rect(hx, hy + 6, 2, 1, dk)
            c.rect(hx + hw - 2, hy + 6, 2, 1, dk)
    else:
        fx = hx + hw
        if 'stubble' in face:
            c.rect(fx - 7, hy + 10, 6, 3, mix(skin, (70, 60, 66), .4))
            c.rect(fx - 3, hy + 10, 2, 1, drk(skin, .5))
        if 'beard' in face:
            bc = G('beardc', WHITE)
            c.part(fx - 8, hy + 8, 9, hh - 4, bc, r=3)
            c.rect(fx - 3, hy + 10, 2, 1, (150, 60, 60))
        if 'mask' in face:
            c.rect(fx - 7, hy + 8, 7, hh - 9, G('maskc', dk))
        if 'skull' in face:
            c.part(fx - 7, hy + 4, 7, hh - 5, (225, 225, 215), r=2, ol=False)
            c.rect(fx - 5, hy + 6, 3, 3, dk)
            c.em(fx - 4, hy + 7, 1, 1, (255, 60, 60))
            c.px(fx - 2, hy + 11, dk)
            c.px(fx - 4, hy + 11, dk)
        if 'goggles' in face:
            c.rect(hx, hy + 6, hw, 2, dk)
            c.rect(fx - 6, hy + 5, 6, 4, dk)
            c.em(fx - 4, hy + 6, 4, 2, visc)
        if 'goggles_up' in face:
            c.rect(hx, hy + 2, hw, 2, dk)
            c.rect(fx - 6, hy + 1, 6, 4, dk)
            c.em(fx - 4, hy + 2, 4, 2, visc)
        if 'headband' in face:
            c.rect(hx, hy + 2, hw, 2, dk)
            c.em(fx - 3, hy + 2, 3, 1, visc)
            c.part(hx - 4, hy + 3, 4, 2, dk, r=0)
        if 'neckmask' in face:
            c.part(hx + 3, hy + hh - 2, hw - 4, 4, (30, 30, 44), r=1)
        if 'neckgas' in face:
            c.part(fx - 5, hy + hh - 1, 7, 6, (60, 62, 72), r=2)
            c.part(fx + 1, hy + hh + 1, 3, 4, (120, 122, 130), r=1)
        if 'visor' in face:
            c.rect(fx - 9, hy + 5, 9, 4, dk)
            c.em(fx - 7, hy + 6, 7, 2, visc)
        if 'shades' in face:
            c.rect(hx + 3, hy + 6, hw - 3, 1, dk)
            c.em(fx - 6, hy + 6, 6, 2, visc)
        if 'gasmask' in face:
            c.rect(hx, hy + 6, hw, 2, dk)
            c.part(fx - 6, hy + 8, 7, hh - 7, (50, 52, 60), r=2)
            c.part(fx - 1, hy + 10, 4, 5, (110, 112, 120), r=1)
            c.em(fx - 5, hy + 5, 4, 3, visc)
        if 'eyes' in face:
            c.em(fx - 4, hy + 6, 2, 2, visc)
        if 'robot' in face:
            c.rect(fx - 7, hy + 4, 7, 5, dk)
            c.em(fx - 5, hy + 5, 3, 3, visc)
        if 'glasses' in face:
            c.rect(fx - 5, hy + 5, 4, 1, dk)
            c.rect(fx - 5, hy + 8, 4, 1, dk)
            c.rect(hx + 3, hy + 6, hw - 8, 1, dk)
        if 'cybereye' in face:
            c.rect(fx - 6, hy + 5, 5, 4, (90, 92, 104))
            c.em(fx - 4, hy + 6, 2, 2, (255, 60, 40))
        if 'tape' in face:
            c.rect(fx - 6, hy + 9, 6, 3, (170, 170, 180))
        if 'moustache' in face:
            c.rect(fx - 4, hy + 9, 4, 2, G('beardc', (60, 40, 30)))


def _back_item(c, k, spec):
    back = spec.get('back')
    if not back:
        return
    kind, col = back
    cx, ty, tw, hip, f = k.cx, k.ty, k.tw, k.hip, k.f
    if f == 'down':
        if kind == 'pack':
            c.part(cx - tw + 1, ty - 3, 2 * tw - 2, 6, col, r=2)
        elif kind == 'tank':
            c.part(cx + 4, ty - 7, 7, 10, col, r=3)
            c.rect(cx + 6, ty - 9, 3, 2, (150, 150, 160))
        elif kind == 'katana':
            c.line((cx + 4, ty + 3), (cx + 12, ty - 7), (40, 40, 56), 3)
            c.line((cx + 5, ty + 2), (cx + 12, ty - 7), (200, 60, 80), 1)
            c.eline((cx - tw - 5, hip + 6), (cx - tw - 2, hip + 1), col, 2)
        elif kind == 'deck':
            c.line((cx + 9, ty + 1), (cx + 9, ty - 13), (130, 130, 150), 1)
            c.em(cx + 8, ty - 15, 3, 3, col)
            c.part(cx - tw + 2, ty - 2, 2 * tw - 4, 4, (50, 50, 66), r=1)
    elif f == 'up':
        if kind == 'pack':
            c.part(cx - 7, ty + 1, 14, 14, col, r=3)
            c.part(cx - 6, ty + 1, 12, 5, lit(col, 1.1), r=2, ol=False)
            c.rect(cx - 5, ty + 6, 10, 1, drk(col, .6))
            c.part(cx - 4, ty + 9, 8, 4, drk(col, .8), r=1)
        elif kind == 'tank':
            c.part(cx - 5, ty - 2, 10, 19, col, r=4)
            c.rect(cx - 5, ty + 5, 10, 2, (240, 210, 60))
            c.rect(cx - 5, ty + 9, 10, 1, drk(col, .6))
            c.part(cx - 2, ty - 5, 4, 3, (160, 160, 170), r=1)
            c.line((cx + 5, ty + 2), (cx + 9, ty + 8), (60, 60, 70), 1)
        elif kind == 'katana':
            c.line((cx + 10, ty - 6), (cx - 9, hip + 4), (36, 36, 52), 4)
            c.eline((cx + 5, ty), (cx - 9, hip + 4), col, 1)
            c.line((cx + 10, ty - 6), (cx + 6, ty - 1), (200, 60, 80), 2)
            c.rect(cx + 4, ty - 1, 4, 2, (220, 200, 120))
        elif kind == 'deck':
            c.part(cx - 6, ty + 3, 12, 10, (50, 50, 66), r=1)
            c.em(cx - 4, ty + 5, 2, 2, col)
            c.em(cx - 1, ty + 5, 2, 2, (90, 255, 140))
            c.em(cx - 4, ty + 9, 8, 1, col)
            c.line((cx + 5, ty + 3), (cx + 8, ty - 13), (130, 130, 150), 1)
            c.em(cx + 7, ty - 15, 3, 3, col)
    else:
        x0 = k.x0
        if kind == 'pack':
            c.part(x0 - 6, ty + 1, 8, 14, col, r=3)
            c.rect(x0 - 5, ty + 6, 5, 1, drk(col, .6))
        elif kind == 'tank':
            c.part(x0 - 7, ty - 2, 8, 19, col, r=3)
            c.rect(x0 - 7, ty + 5, 7, 2, (240, 210, 60))
            c.part(x0 - 5, ty - 5, 4, 3, (160, 160, 170), r=1)
        elif kind == 'katana':
            c.line((x0 + 1, ty - 7), (x0 - 5, hip + 5), (36, 36, 52), 3)
            c.eline((x0 - 1, ty + 1), (x0 - 5, hip + 5), col, 1)
            c.line((x0 + 1, ty - 7), (x0, ty - 3), (200, 60, 80), 2)
        elif kind == 'deck':
            c.part(x0 - 5, ty + 3, 6, 10, (50, 50, 66), r=1)
            c.em(x0 - 4, ty + 5, 2, 2, col)
            c.line((x0 - 3, ty + 3), (x0 - 5, ty - 13), (130, 130, 150), 1)
            c.em(x0 - 6, ty - 15, 3, 3, col)


def _humanoid(spec, facing, frame):
    cw, ch = 56, 64
    c = Cv(cw, ch)
    f = 'right' if facing == 'left' else facing
    G = spec.get
    b = G('bulk', 0)
    leg = G('leg', 17)
    th = G('th', 19)
    hw = G('hw', 14)
    hh = G('hh', 14)
    step = (0, 1, 0, -1)[frame]
    bob = (0, 0, -1, 0)[frame]
    cx, fy = 28, 60
    hip = fy - leg
    ty = hip - th + 2 + bob
    hy = ty - hh + 2
    tw = G('tw', 9) + b
    skin = G('skin', SKINS[0])
    top = G('top', (90, 90, 110))
    legc = G('legs', (50, 52, 70))
    boots = G('boots', (36, 36, 48))
    armc = G('arm', top)
    glove = G('glove', skin)
    coat = G('coat', 0)
    top2 = G('top2', drk(top, .6))
    armor = G('armor')
    aw = 5 + (1 if b >= 2 else 0)
    al = th - 5
    lw = 6 + (1 if b >= 2 else 0)
    H = th + coat
    k = SimpleNamespace(c=c, cx=cx, ty=ty, hy=hy, hx=cx - hw // 2, hw=hw, hh=hh, tw=tw, th=th, hip=hip, fy=fy,
                        f=f, frame=frame, step=step, bob=bob, aw=aw, al=al, H=H, x0=0, sw=0, ax=0, spec=spec)
    extra = G('extra')
    if f != 'right':
        up = f == 'up'
        if not up:
            _back_item(c, k, spec)
        for sgn in (-1, 1):
            d = -step * sgn
            off = 1 if d > 0 else (-3 if d < 0 else 0)
            x = cx - lw if sgn < 0 else cx + 1
            col = legc if d >= 0 else drk(legc, .82)
            c.part(x, hip - 2, lw, leg - 2 + off, col, r=1)
            c.rect(x + lw - 2, hip, 1, leg - 6 + off, drk(col, .85))
            c.part(x - (1 if sgn < 0 else 0), fy - 4 + off, lw + 1, 4, boots, r=1)
        # torso
        c.part(cx - tw, ty, 2 * tw, H, top, r=3)
        c.rect(cx + tw - 4, ty + 3, 2, H - 5, drk(top, .87))
        if not up:
            c.rect(cx, ty + 2, 1, H - 3, drk(top, .55))
            c.rect(cx - 3, ty, 6, 2, top2)
            c.rect(cx - 6, ty + 9, 3, 1, drk(top, .7))
        else:
            c.rect(cx, ty + 3, 1, H - 6, drk(top, .78))
        if coat:
            c.rect(cx - tw + 1, ty + H - 2, 2 * tw - 2, 1, top2)
        if G('belt'):
            c.rect(cx - tw, hip - 3, 2 * tw, 2, G('belt'))
            if not up:
                c.rect(cx - 1, hip - 4, 3, 4, (236, 200, 80))
        if armor:
            if not up:
                c.part(cx - tw + 2, ty + 3, 2 * tw - 4, 8, armor, r=2)
                c.rect(cx - tw + 3, ty + 12, 2 * tw - 6, 1, drk(armor, .7))
                c.rect(cx - 3, ty + 13, 6, 3, drk(armor, .85))
            else:
                c.part(cx - tw + 2, ty + 3, 2 * tw - 4, 10, armor, r=2)
                c.rect(cx - 1, ty + 4, 2, 8, drk(armor, .7))
        # arms
        for sgn in (-1, 1):
            d = step * sgn
            dy = 2 if d > 0 else (-2 if d < 0 else 0)
            x = cx - tw - aw + 2 if sgn < 0 else cx + tw - 2
            c.multi([(x, ty + 1, aw, al + dy, armc if sgn < 0 else drk(armc, .9), 2),
                     (x, ty + al + dy, aw, 4, glove, 1)])
            if G('cuff'):
                c.rect(x, ty + al + dy - 1, aw, 2, G('cuff'))
            if armor:
                c.part(x - (1 if sgn < 0 else 0), ty - 1, aw + 1, 6, armor, r=2)
        _head(c, k, spec)
        if up:
            _back_item(c, k, spec)
    else:
        sw = tw + 3
        x0 = cx - sw // 2
        k.x0, k.sw = x0, sw
        k.hx = cx - hw // 2 + 1
        c.part(cx - 2 + step * 3, ty + 2, 4, al, drk(armc, .68), r=2)   # far arm
        for near in (0, 1):
            sg = 1 if near else -1
            off = step * 4 * sg
            lift = 3 if (frame == 2 and near) else 0
            if frame == 0:
                off = 1 if near else -1
            if frame == 2:
                off = 2 if near else -1
            col = legc if near else drk(legc, .72)
            bc = boots if near else drk(boots, .75)
            lx = cx - lw // 2 + off
            c.multi([(cx - lw // 2 + off // 2, hip - 2, lw, 9, col, 1),
                     (lx, hip + 5, lw, leg - 9 - lift, col, 1),
                     (lx, fy - 4 - lift, lw + 2, 4, bc, 1)])
        _back_item(c, k, spec)
        c.part(x0, ty, sw, H, top, r=3)
        c.rect(x0 + sw - 3, ty + 3, 2, H - 5, drk(top, .87))
        if coat:
            c.rect(x0 + 1, ty + H - 2, sw - 2, 1, top2)
        if G('belt'):
            c.rect(x0, hip - 3, sw, 2, G('belt'))
        if armor:
            c.part(x0 + 3, ty + 3, sw - 3, 8, armor, r=2)
        _head(c, k, spec)
        ax = cx - 3 - step * 3
        c.multi([(ax, ty + 2, 5, al, armc, 2), (ax, ty + al + 1, 5, 4, glove, 1)])
        if G('cuff'):
            c.rect(ax, ty + al, 5, 2, G('cuff'))
        if armor:
            c.part(ax - 1, ty, 7, 6, armor, r=2)
        k.ax = ax
    if extra:
        extra(c, k)
    s, g = c.finish(flip=(facing == 'left'))
    return s, g, k


# ---------------------------------------------------------------- per-character extras
def _x_runner(c, k):
    sc, sc2 = (255, 150, 40), (230, 90, 30)
    wave = (0, 2, 1, -1)[k.frame]
    if k.f == 'down':
        c.part(k.cx - 6, k.ty - 2, 12, 4, sc, r=1)
        c.part(k.cx + 2, k.ty + 1, 4, 8 + wave, sc2, r=1)
        c.rect(k.cx - k.tw + 1, k.ty + 12, 2 * k.tw - 2, 1, (200, 250, 255))
        c.em(k.cx - 6, k.ty + 6, 3, 1, (80, 240, 255))
    elif k.f == 'up':
        c.part(k.cx - 6, k.ty - 2, 12, 4, sc, r=1)
        c.part(k.cx - 5, k.ty + 1, 4, 9 + wave, sc2, r=1)
        c.rect(k.cx - k.tw + 1, k.ty + 12, 2 * k.tw - 2, 1, (200, 250, 255))
    else:
        c.part(k.x0, k.ty - 2, k.sw, 4, sc, r=1)
        c.part(k.x0 - 4 - abs(wave), k.ty + 1 + wave, 5 + abs(wave), 3, sc2, r=1)
        c.rect(k.x0 + 1, k.ty + 12, k.sw - 2, 1, (200, 250, 255))


def _x_hacker(c, k):
    m = (255, 70, 220)
    if k.f == 'down':
        c.rect(k.cx - 5, k.ty + 11, 10, 4, drk(k.spec['top'], .75))
        c.em(k.cx - 4, k.ty + 6, 2, 1, m)
        c.em(k.cx + 3, k.ty + 6, 2, 1, (90, 255, 160))
        c.rect(k.cx - 3, k.ty + 2, 1, 5, WHITE)
        c.rect(k.cx + 2, k.ty + 2, 1, 5, WHITE)
    elif k.f == 'right':
        c.em(k.x0 + 4, k.ty + 12, 3, 1, m)


def _x_tank(c, k):
    o, o2, mt = (236, 128, 34), (180, 84, 20), (84, 88, 102)
    if k.f == 'right':
        ax = k.ax - 1
        c.multi([(ax - 1, k.ty - 2, 10, 9, o, 3), (ax, k.ty + 6, 8, 9, mt, 1), (ax - 1, k.ty + 13, 10, 8, o, 2)])
        c.em(ax + 2, k.ty + 1, 3, 3, (255, 220, 90))
        c.rect(ax + 1, k.ty + 9, 6, 1, drk(mt, .6))
        for i in (1, 4, 7):
            c.rect(ax + i, k.ty + 21, 2, 3, o2)
        c.em(ax + 2, k.ty + 16, 4, 1, (255, 220, 90))
    else:
        sgn = -1 if k.f == 'down' else 1
        d = k.step * sgn
        dy = 2 if d > 0 else (-2 if d < 0 else 0)
        x = k.cx - k.tw - k.aw - 2 if sgn < 0 else k.cx + k.tw - 3
        c.multi([(x, k.ty - 3, 11, 10, o, 3), (x + 2, k.ty + 6, 8, 8 + dy, mt, 1),
                 (x, k.ty + 12 + dy, 11, 9, o, 2)])
        c.em(x + 4, k.ty, 3, 3, (255, 220, 90))
        c.rect(x + 3, k.ty + 9, 6, 1, drk(mt, .6))
        c.em(x + 3, k.ty + 15 + dy, 5, 1, (255, 220, 90))
        for i in (1, 5, 9):
            c.rect(x + i, k.ty + 21 + dy, 2, 3, o2)
        if k.f == 'down':
            c.rect(k.cx + 2, k.ty + 5, 5, 1, (255, 200, 60))
            c.rect(k.cx + 2, k.ty + 7, 5, 1, (255, 200, 60))


def _x_medic(c, k):
    gr = (60, 230, 110)

    def cross(x, y):
        c.rect(x - 1, y - 1, 5, 5, WHITE)
        c.em(x + 1, y - 1, 1, 5, gr)
        c.em(x - 1, y + 1, 5, 1, gr)
    if k.f == 'down':
        cross(k.cx + k.tw, k.ty + 5)
        c.em(k.cx - 6, k.ty + 6, 1, 3, gr)
        c.em(k.cx - 7, k.ty + 7, 3, 1, gr)
        c.rect(k.cx - k.tw + 1, k.ty + k.H - 5, 2 * k.tw - 2, 1, (40, 190, 170))
    elif k.f == 'up':
        cross(k.cx - 1, k.ty + 4)
        c.rect(k.cx - k.tw + 1, k.ty + k.H - 5, 2 * k.tw - 2, 1, (40, 190, 170))
    else:
        cross(k.ax + 1, k.ty + 6)
        cross(k.x0 - 4, k.ty + 9)


def _x_ghost(c, k):
    cy = (80, 240, 255)
    if k.f == 'down':
        c.rect(k.cx - k.tw + 1, k.ty + 8, 2 * k.tw - 2, 1, (60, 64, 84))
        c.em(k.cx - 1, k.hip - 3, 3, 1, cy)
        c.line((k.cx - k.tw + 2, k.ty + 2), (k.cx + k.tw - 3, k.ty + 12), (90, 40, 56), 1)
        c.em(k.cx - 6, k.ty + 5, 2, 1, cy)
    elif k.f == 'right':
        c.em(k.x0 + 5, k.hip - 3, 3, 1, cy)


def _x_pyro(c, k):
    r_, bl = (210, 50, 40), (40, 40, 48)
    if k.f != 'right':
        for i in range(0, 2 * k.tw - 2, 4):
            c.rect(k.cx - k.tw + 1 + i, k.ty + 13, 2, 2, bl)
        c.rect(k.cx - k.tw + 1, k.ty + 8, 2 * k.tw - 2, 2, r_)
        for sgn in (-1, 1):
            x = k.cx - k.tw - k.aw + 2 if sgn < 0 else k.cx + k.tw - 2
            c.rect(x, k.ty + 8, k.aw, 2, r_)
        if k.f == 'down':
            c.em(k.cx - 6, k.ty + 11, 2, 2, (255, 140, 40))
    else:
        c.rect(k.x0 + 1, k.ty + 8, k.sw - 2, 2, r_)
        for i in range(0, k.sw - 2, 4):
            c.rect(k.x0 + 1 + i, k.ty + 13, 2, 2, bl)
        c.rect(k.ax, k.ty + 8, 5, 2, r_)


def _x_santa(c, k):
    w = WHITE
    if k.f != 'right':
        c.part(k.cx - k.tw, k.ty + k.H - 3, 2 * k.tw, 3, w, r=1)
        if k.f == 'down':
            c.rect(k.cx - 1, k.ty + 12, 3, k.H - 15, w)
            c.em(k.cx - 6, k.ty + 12, 2, 2, (90, 255, 140))
        else:
            c.part(k.cx - 8, k.ty + 2, 15, 14, (150, 100, 60), r=5)
            c.rect(k.cx - 5, k.ty + 2, 9, 2, (220, 200, 90))
            c.em(k.cx + 2, k.ty + 9, 2, 2, (90, 255, 140))
    else:
        c.part(k.x0, k.ty + k.H - 3, k.sw, 3, w, r=1)
        c.part(k.x0 - 6, k.ty + 2, 8, 14, (150, 100, 60), r=4)
        c.rect(k.x0 + k.sw - 2, k.ty + 10, 2, k.H - 13, w)


def _x_scarf(col):
    def fn(c, k):
        if k.f == 'right':
            c.part(k.x0, k.ty - 1, k.sw, 3, col, r=1)
        else:
            c.part(k.cx - 6, k.ty - 1, 12, 3, col, r=1)
            if k.f == 'down':
                c.part(k.cx - 5, k.ty + 1, 3, 7, drk(col, .85), r=1)
    return fn


def _x_hobo(c, k):
    p1, p2 = (120, 80, 50), (70, 90, 70)
    if k.f != 'right':
        c.rect(k.cx - 7, k.ty + 9, 4, 4, p1)
        c.rect(k.cx + 3, k.ty + 15, 4, 3, p2)
        c.px(k.cx - 6, k.ty + 10, OUT)
        for i in range(0, 2 * k.tw - 2, 3):
            c.px(k.cx - k.tw + 1 + i, k.ty + k.H - 1, OUT)
    else:
        c.rect(k.x0 + 2, k.ty + 10, 4, 4, p1)
        for i in range(0, k.sw - 2, 3):
            c.px(k.x0 + 1 + i, k.ty + k.H - 1, OUT)


def _x_merchant(c, k):
    ap = (60, 150, 110)
    if k.f == 'down':
        c.part(k.cx - 6, k.ty + 6, 12, k.H - 6, ap, r=1)
        c.rect(k.cx - 4, k.ty + 13, 8, 1, drk(ap, .7))
        c.rect(k.cx - 6, k.ty + 2, 1, 4, ap)
        c.rect(k.cx + 5, k.ty + 2, 1, 4, ap)
        c.em(k.cx - 1, k.ty + 9, 2, 2, (255, 220, 90))
    elif k.f == 'up':
        c.rect(k.cx - k.tw + 1, k.ty + 12, 2 * k.tw - 2, 1, ap)
        c.rect(k.cx - 1, k.ty + 12, 3, 4, ap)
    else:
        c.part(k.x0 + k.sw - 4, k.ty + 6, 4, k.H - 6, ap, r=1)


def _x_scientist(c, k):
    if k.f == 'down':
        c.rect(k.cx - 3, k.ty + 2, 6, 5, (90, 130, 170))
        c.rect(k.cx - 1, k.ty + 2, 2, 6, (200, 40, 50))
        c.rect(k.cx + 3, k.ty + 8, 4, 3, (240, 240, 250))
        c.em(k.cx + 4, k.ty + 9, 2, 1, (80, 200, 255))
        c.rect(k.cx - 7, k.ty + 9, 3, 1, (60, 60, 200))
    elif k.f == 'right':
        c.rect(k.x0 + k.sw - 3, k.ty + 2, 3, 5, (90, 130, 170))


def _x_thug(c, k):
    st = (200, 200, 215)
    if k.f != 'right':
        for sgn in (-1, 1):
            x = k.cx - k.tw - k.aw + 2 if sgn < 0 else k.cx + k.tw - 2
            c.poly([(x, k.ty), (x + 2, k.ty - 4), (x + 4, k.ty)], st)
            c.rect(x, k.ty + k.al - 4, k.aw, 1, st)
        if k.f == 'down':
            c.rect(k.cx - 6, k.ty + 3, 4, 1, st)
            c.rect(k.cx + 3, k.ty + 3, 4, 1, st)
            c.em(k.cx - 6, k.ty + 9, 3, 3, (255, 60, 200))
            c.rect(k.cx - 2, k.ty + 2, 4, 6, (220, 220, 220))
        else:
            c.em(k.cx - 4, k.ty + 5, 8, 1, (255, 60, 200))
            c.em(k.cx - 1, k.ty + 4, 2, 8, (255, 60, 200))
            c.em(k.cx - 3, k.ty + 9, 6, 1, (255, 60, 200))
    else:
        c.poly([(k.ax, k.ty + 1), (k.ax + 2, k.ty - 4), (k.ax + 4, k.ty + 1)], st)
        c.rect(k.ax, k.ty + k.al - 3, 5, 1, st)


def _x_gunner(c, k):
    if k.f == 'down':
        c.rect(k.cx - 5, k.ty + 11, 10, 4, drk(k.spec['top'], .72))
        c.rect(k.cx - 3, k.ty + 2, 1, 5, (230, 230, 230))
        c.rect(k.cx + 2, k.ty + 2, 1, 5, (230, 230, 230))
        c.line((k.cx - k.tw + 1, k.ty + 3), (k.cx + k.tw - 2, k.ty + 16), (110, 90, 50), 2)
    elif k.f == 'up':
        c.line((k.cx + k.tw - 2, k.ty + 3), (k.cx - k.tw + 1, k.ty + 16), (110, 90, 50), 2)
        c.em(k.cx - 3, k.ty + 6, 2, 2, (255, 60, 60))


def _x_cop(c, k):
    bl, rd, gold = (60, 140, 255), (255, 60, 60), (240, 200, 80)
    if k.f == 'down':
        c.em(k.hx + 2, k.hy, k.hw - 4, 1, bl)
        c.rect(k.cx + 3, k.ty + 4, 3, 3, gold)
        c.rect(k.cx - 7, k.ty + 4, 5, 1, WHITE)
        c.em(k.cx - k.tw - 2, k.ty - 1, 3, 2, bl)
        c.em(k.cx + k.tw, k.ty - 1, 3, 2, rd)
        for i in (-6, -2, 3):
            c.rect(k.cx + i, k.hip - 2, 2, 3, (30, 30, 40))
    elif k.f == 'up':
        c.em(k.hx + 2, k.hy + 9, k.hw - 4, 1, bl)
        c.em(k.cx - k.tw - 2, k.ty - 1, 3, 2, rd)
        c.em(k.cx + k.tw, k.ty - 1, 3, 2, bl)
        c.rect(k.cx - 6, k.ty + 6, 12, 3, WHITE)
        for i in range(-5, 6, 2):
            c.px(k.cx + i, k.ty + 7, (30, 40, 90))
    else:
        c.em(k.hx + 3, k.hy, k.hw - 5, 1, bl)
        c.em(k.ax + 1, k.ty, 3, 2, bl)
        c.rect(k.x0 + k.sw - 3, k.ty + 5, 2, 2, gold)


def _x_guard(c, k):
    rd = (255, 50, 50)
    if k.f == 'down':
        c.em(k.cx - 1, k.ty + 6, 3, 2, rd)
        c.rect(k.cx - 6, k.hip - 2, 3, 4, (30, 30, 36))
        c.rect(k.cx + 4, k.hip - 2, 3, 4, (30, 30, 36))
        c.rect(k.hx + 3, k.hy - 1, k.hw - 6, 2, (180, 30, 40))
    elif k.f == 'up':
        c.em(k.cx - 3, k.ty + 15, 6, 1, rd)
        c.rect(k.hx + 3, k.hy - 1, k.hw - 6, 2, (180, 30, 40))
    else:
        c.rect(k.hx + 2, k.hy - 1, k.hw - 3, 2, (180, 30, 40))


def _x_heavy(c, k):
    og, rd = (255, 170, 50), (190, 40, 40)
    if k.f != 'right':
        for sgn in (-1, 1):
            x = k.cx - k.tw - k.aw + 1 if sgn < 0 else k.cx + k.tw - 3
            c.part(x, k.ty - 4, k.aw + 3, 9, (96, 100, 112), r=3)
            c.rect(x + 1, k.ty + 2, k.aw + 1, 1, rd)
        if k.f == 'down':
            c.em(k.cx - 2, k.ty + 5, 4, 3, og)
            c.rect(k.cx - 8, k.ty + 13, 16, 1, rd)
            for i in (-7, -3, 2, 6):
                c.rect(k.cx + i, k.hip - 2, 2, 3, (40, 40, 46))
        else:
            c.part(k.cx - 7, k.ty + 1, 14, 13, (60, 62, 74), r=2)
            c.em(k.cx - 5, k.ty + 4, 3, 3, og)
            c.em(k.cx + 2, k.ty + 4, 3, 3, og)
            for i in range(-5, 6, 2):
                c.rect(k.cx + i, k.ty + 9, 1, 3, (30, 30, 38))
    else:
        c.part(k.x0 - 5, k.ty + 1, 6, 13, (60, 62, 74), r=2)
        c.part(k.ax - 2, k.ty - 3, 9, 9, (96, 100, 112), r=3)
        c.rect(k.ax - 1, k.ty + 3, 7, 1, rd)


def _x_ninja(c, k):
    rd = (220, 40, 60)
    w = (0, 2, 1, -1)[k.frame]
    if k.f == 'down':
        c.rect(k.hx - 1, k.hy + 2, k.hw + 2, 2, rd)
        c.rect(k.cx - k.tw + 1, k.hip - 4, 2 * k.tw - 2, 2, rd)
        c.part(k.cx + 3, k.hip - 3, 3, 7 + w, rd, r=1)
        c.line((k.cx - k.tw + 2, k.ty + 2), (k.cx + k.tw - 3, k.ty + 13), (60, 64, 90), 1)
    elif k.f == 'up':
        c.rect(k.hx - 1, k.hy + 2, k.hw + 2, 2, rd)
        c.part(k.cx - 1, k.hy + 3, 3, 8 + w, rd, r=1)
        c.part(k.cx + 2, k.hy + 3, 3, 6 - w, drk(rd, .8), r=1)
        c.rect(k.cx - k.tw + 1, k.hip - 4, 2 * k.tw - 2, 2, rd)
    else:
        c.rect(k.hx - 1, k.hy + 2, k.hw + 1, 2, rd)
        c.part(k.hx - 7 - abs(w), k.hy + 2 + w, 7 + abs(w), 2, rd, r=0)
        c.rect(k.x0, k.hip - 4, k.sw, 2, rd)


def _x_elfbot(c, k):
    gold, rd = (240, 200, 80), (220, 40, 50)
    hx, hy, hw = k.hx, k.hy, k.hw
    if k.f != 'right':
        c.poly([(hx - 1, hy + 4), (hx - 5, hy + 2), (hx - 1, hy + 8)], (150, 156, 170))
        c.poly([(hx + hw, hy + 4), (hx + hw + 4, hy + 2), (hx + hw, hy + 8)], (120, 126, 140))
        if k.f == 'down':
            c.rect(k.cx - 1, k.ty + 3, 2, 2, gold)
            c.rect(k.cx - 1, k.ty + 7, 2, 2, gold)
            c.rect(k.cx - k.tw + 1, k.ty, 2 * k.tw - 2, 2, rd)
            c.rect(hx + 3, hy + 9, hw - 6, 1, (30, 30, 40))
            for i in range(3, hw - 3, 2):
                c.px(hx + i, hy + 9, WHITE)
        else:
            c.part(k.cx - 2, k.ty + 3, 5, 5, (90, 94, 108), r=1)
            c.em(k.cx - 1, k.ty + 4, 3, 1, (255, 60, 40))
            c.rect(k.cx - k.tw + 1, k.ty, 2 * k.tw - 2, 2, rd)
    else:
        c.poly([(hx + 2, hy + 4), (hx - 3, hy + 2), (hx + 2, hy + 8)], (150, 156, 170))
        c.rect(k.x0 + 1, k.ty, k.sw - 2, 2, rd)


def _x_hostage(c, k):
    rope = (200, 170, 110)
    if k.f != 'right':
        for y in (6, 9, 12):
            c.rect(k.cx - k.tw - k.aw + 2, k.ty + y, 2 * (k.tw + k.aw) - 4, 1, rope)
            for i in range(0, 2 * (k.tw + k.aw) - 4, 3):
                c.px(k.cx - k.tw - k.aw + 2 + i, k.ty + y, drk(rope, .7))
        if k.f == 'down':
            c.rect(k.cx + 3, k.ty + 3, 5, 2, (40, 40, 50))
    else:
        for y in (6, 9, 12):
            c.rect(k.x0, k.ty + y, k.sw, 1, rope)


def _civ_extra(i):
    cols = [(220, 60, 70), (240, 200, 70), (70, 200, 220), (230, 230, 240), (160, 90, 220), (80, 220, 130),
            (220, 60, 70), (80, 240, 255)]
    sc = _x_scarf(cols[i % 8])

    def fn(c, k):
        sc(c, k)
        top = k.spec['top']
        if k.f != 'right':
            if k.f == 'down':
                for y in (5, 9, 13):
                    c.px(k.cx + 2, k.ty + y, lit(top, 1.5))
                c.rect(k.cx - 7, k.ty + 13, 4, 1, drk(top, .65))
                c.rect(k.cx + 4, k.ty + 13, 4, 1, drk(top, .65))
            if i % 3 == 1:
                c.part(k.cx - k.tw - k.aw - 1 if k.f == 'down' else k.cx + k.tw + k.aw - 6, k.ty + k.al + 4, 7, 8,
                       (200, 170, 120), r=1)
        else:
            c.rect(k.x0 + 3, k.ty + 13, 4, 1, drk(top, .65))
            if i % 3 == 1:
                c.part(k.ax - 1, k.ty + k.al + 5, 7, 8, (200, 170, 120), r=1)
    return fn


CIV_SPECS = [
    dict(top=(150, 96, 60), legs=(50, 56, 84), hat='beanie', hatc=(200, 50, 60), hair=(60, 40, 30), coat=4,
         skin=SKINS[0], glove=(60, 50, 50)),
    dict(top=(60, 110, 90), legs=(40, 40, 52), hair=(30, 28, 36), hairstyle='long', coat=6, skin=SKINS[1],
         glove=(230, 220, 200), boots=(90, 50, 40)),
    dict(top=(60, 84, 150), legs=(70, 60, 56), hat='beanie', hatc=(240, 200, 70), pomc=(240, 120, 40),
         hair=(120, 70, 30), coat=3, skin=SKINS[3], glove=(40, 40, 50)),
    dict(top=(170, 50, 70), legs=(36, 36, 50), hair=(230, 200, 120), hairstyle='bun', coat=7, skin=SKINS[5],
         glove=(30, 30, 40), boots=(60, 30, 40)),
    dict(top=(110, 112, 126), legs=(46, 50, 60), hat='hood', hatc=(110, 112, 126), hair=(40, 30, 30), coat=2,
         skin=SKINS[2], glove=(70, 70, 80)),
    dict(top=(130, 70, 160), legs=(50, 50, 90), hat='beanie', hatc=(70, 200, 200), hair=(200, 80, 40),
         hairstyle='long', coat=5, skin=SKINS[0], glove=(240, 240, 240), boots=(230, 230, 236)),
    dict(top=(206, 180, 130), legs=(60, 44, 40), hat='cap', hatc=(60, 60, 70), badge=(60, 60, 70),
         hair=(150, 150, 150), coat=6, skin=SKINS[4], glove=(60, 40, 30), face=('glasses',)),
    dict(top=(40, 44, 60), legs=(90, 90, 110), hair=(255, 90, 200), hairstyle='short', coat=4, skin=SKINS[3],
         glove=(40, 44, 60), boots=(200, 60, 160)),
]
for _i, _s in enumerate(CIV_SPECS):
    _s['extra'] = _civ_extra(_i)

SPECS = {
    'runner': dict(top=(40, 170, 204), top2=(240, 240, 250), legs=(44, 48, 76), boots=(236, 236, 244),
                   hair=(70, 44, 34), face=('goggles',), visc=(255, 190, 60), glove=(40, 44, 60),
                   cuff=(240, 240, 250), extra=_x_runner),
    'hacker': dict(top=(122, 64, 186), legs=(34, 34, 50), boots=(60, 60, 80), hat='hood', hatc=(122, 64, 186),
                   face=('visor',), visc=(255, 70, 220), back=('deck', (255, 70, 220)), skin=SKINS[3],
                   glove=(30, 30, 40), extra=_x_hacker),
    'tank': dict(top=(74, 80, 98), legs=(54, 56, 66), boots=(40, 40, 46), bulk=3, armor=(110, 116, 132),
                 hair=(230, 230, 230), hairstyle='mohawk', face=('stubble', 'cybereye'), skin=SKINS[2],
                 glove=(40, 40, 46), belt=(40, 40, 46), extra=_x_tank),
    'medic': dict(top=(232, 238, 238), top2=(40, 190, 170), legs=(34, 130, 124), boots=(240, 240, 240),
                  coat=5, hair=(236, 200, 110), hairstyle='bun', back=('pack', (40, 170, 156)),
                  glove=(120, 220, 230), cuff=(40, 190, 170), skin=SKINS[0], extra=_x_medic),
    'ghost': dict(top=(40, 42, 62), legs=(32, 34, 50), boots=(22, 22, 32), hat='hood', hatc=(48, 50, 72),
                  face=('mask', 'eyes'), maskc=(22, 22, 32), visc=(80, 240, 255), back=('katana', (80, 240, 255)),
                  glove=(22, 22, 32), tw=8, extra=_x_ghost),
    'pyro': dict(top=(232, 190, 44), legs=(210, 164, 36), boots=(50, 50, 58), hat='hood', hatc=(232, 190, 44),
                 face=('gasmask',), visc=(255, 130, 40), back=('tank', (210, 50, 40)), glove=(50, 50, 58),
                 bulk=1, extra=_x_pyro),
    'santa': dict(top=(204, 34, 44), legs=(170, 26, 36), boots=(28, 28, 34), bulk=2, coat=4, hat='santa',
                  hatc=(204, 34, 44), face=('beard', 'shades'), visc=(80, 255, 230), belt=(28, 28, 34),
                  glove=(28, 28, 34), cuff=WHITE, hair=WHITE, skin=SKINS[0], extra=_x_santa),
    'civilian': CIV_SPECS[0],
    'hobo': dict(top=(96, 86, 62), legs=(70, 64, 60), boots=(60, 44, 36), coat=6, hat='beanie', hatc=(90, 96, 110),
                 pomc=(90, 96, 110), face=('beard',), beardc=(170, 166, 160), skin=SKINS[1],
                 glove=(120, 60, 50), extra=_x_hobo),
    'merchant': dict(top=(214, 160, 70), legs=(80, 60, 50), boots=(50, 36, 30), bulk=1, hat='cap',
                     hatc=(220, 90, 40), badge=(255, 230, 120), face=('moustache',), hair=(50, 36, 30),
                     skin=SKINS[1], extra=_x_merchant),
    'scientist': dict(top=(236, 238, 244), top2=(150, 200, 230), legs=(60, 64, 80), boots=(40, 40, 50), coat=8,
                      hair=(170, 170, 180), face=('glasses',), skin=SKINS[3], glove=(120, 190, 230),
                      extra=_x_scientist),
    'thug': dict(top=(66, 46, 62), top2=(200, 200, 215), legs=(60, 80, 130), boots=(30, 30, 36),
                 hair=(80, 255, 120), hairstyle='mohawk', skin=SKINS[0], face=('stubble',), glove=(30, 30, 36),
                 bulk=1, extra=_x_thug),
    'gunner': dict(top=(130, 40, 44), legs=(70, 76, 60), boots=(40, 36, 30), hat='hood', hatc=(130, 40, 44),
                   face=('skull',), glove=(30, 30, 36), extra=_x_gunner),
    'cop': dict(top=(44, 64, 136), legs=(34, 44, 90), boots=(24, 24, 34), armor=(30, 40, 84), hat='helmet',
                hatc=(36, 50, 110), face=('visor',), visc=(90, 170, 255), belt=(24, 24, 34), glove=(24, 24, 34),
                skin=SKINS[0], extra=_x_cop),
    'guard': dict(top=(54, 54, 68), legs=(44, 44, 56), boots=(24, 24, 30), armor=(176, 34, 44), hat='fullhelm',
                  hatc=(46, 46, 60), face=('visor',), visc=(255, 50, 50), belt=(24, 24, 30), glove=(24, 24, 30),
                  extra=_x_guard),
    'heavy': dict(top=(78, 82, 94), legs=(60, 62, 72), boots=(34, 34, 40), bulk=3, armor=(110, 114, 126),
                  hat='fullhelm', hatc=(90, 94, 106), face=('visor',), visc=(255, 170, 50), belt=(34, 34, 40),
                  glove=(34, 34, 40), extra=_x_heavy),
    'ninja': dict(top=(34, 42, 72), legs=(30, 36, 60), boots=(18, 18, 30), hat='fullhelm', hatc=(34, 42, 72),
                  face=('visor',), visc=(80, 240, 255), glove=(18, 18, 30), tw=8, back=('katana', (80, 240, 255)),
                  extra=_x_ninja),
    'elfbot': dict(top=(50, 160, 80), legs=(170, 40, 50), boots=(40, 110, 60), leg=8, th=12, hw=12, hh=11, tw=6,
                   hat='elf', hatc=(50, 160, 80), headc=(170, 176, 190), face=('robot',), visc=(255, 60, 40),
                   glove=(150, 156, 170), arm=(150, 156, 170), belt=(30, 30, 36), extra=_x_elfbot),
    'hostage': dict(top=(226, 124, 40), legs=(206, 108, 34), boots=(70, 60, 56), hair=(90, 60, 40),
                    hairstyle='short', face=('tape',), skin=SKINS[5], extra=_x_hostage),
}

# ---------------------------------------------------------------- the two brothers
BROTHERS = ('big', 'small')
HERO_FACE = {'runner': ('goggles_up',), 'hacker': ('shades',), 'tank': (), 'medic': (),
             'ghost': ('headband', 'neckmask'), 'pyro': ('goggles_up', 'neckgas'), 'santa': ()}


def _hero_spec(brother, cls):
    sp = dict(SPECS.get(cls, SPECS['runner']))
    face = HERO_FACE.get(cls, ())
    if sp.get('hat') in ('hood', 'fullhelm', 'helmet'):
        sp['hat'] = 'hood_down'
    if 'glove' not in sp:
        sp['glove'] = None
    if brother == 'small':
        sp.update(skin=SKIN_SMALL, hair=HAIR_SMALL, hairstyle='quiff', tw=8, bulk=max(0, sp.get('bulk', 0) - 1))
    else:
        sp.update(skin=SKIN_BIG, hair=HAIR_BIG, hairstyle='curly', leg=19, th=21, tw=sp.get('tw', 9) + 1)
        face = face + (('beard',) if cls == 'santa' else ('stubble',))
    if sp['glove'] is None:
        sp['glove'] = sp['skin']
    sp['face'] = face
    return sp


# =====================================================================================
# special creatures
# =====================================================================================
def _drone(facing, frame):
    c = Cv(56, 64)
    f = 'right' if facing == 'left' else facing
    bob = (0, -1, 0, 1)[frame]
    cx, cy = 28, 24 + bob
    body, body2, metal = (70, 76, 96), (46, 50, 66), (140, 146, 164)
    rot = (16, 10, 16, 6)[frame]
    side = f == 'right'
    arms = ((-17, -8), (17, -8), (-17, 6), (17, 6)) if not side else ((-14, -8), (14, -8), (-8, 4), (10, 4))
    for (ax, ay) in arms:
        c.line((cx, cy), (cx + ax, cy + ay), OUT, 5)
    for (ax, ay) in arms:
        c.line((cx, cy), (cx + ax, cy + ay), body2, 3)
    for (ax, ay) in arms:
        c.part(cx + ax - 2, cy + ay - 3, 5, 6, metal, r=1)
        pygame.draw.ellipse(c.s, (200, 220, 240, 130), (cx + ax - rot // 2, cy + ay - 5, rot, 3))
        pygame.draw.ellipse(c.s, (235, 245, 255, 220), (cx + ax - rot // 4, cy + ay - 5, max(2, rot // 2), 2))
        c.px(cx + ax, cy + ay - 4, OUT)
    c.line((cx - 9, cy + 9), (cx - 12, cy + 16), metal, 1)
    c.line((cx + 9, cy + 9), (cx + 12, cy + 16), metal, 1)
    c.rect(cx - 14, cy + 16, 6, 1, metal)
    c.rect(cx + 9, cy + 16, 6, 1, metal)
    if not side:
        c.ell(cx - 11, cy - 8, 22, 18, body)
        c.part(cx - 8, cy - 9, 16, 5, body2, r=2)
        c.rect(cx - 6, cy - 8, 12, 1, lit(body2))
        if f == 'down':
            c.ell(cx - 6, cy - 3, 12, 11, (26, 26, 36), sh=False)
            c.eell(cx - 4, cy - 1, 8, 7, (255, 50, 40))
            c.eell(cx - 2, cy, 4, 3, (255, 190, 150))
            c.em(cx - 10, cy + 1, 2, 2, (80, 200, 255))
            c.em(cx + 8, cy + 1, 2, 2, (80, 200, 255))
            c.part(cx - 2, cy + 9, 4, 5, (40, 40, 52), r=1)
        else:
            for i in range(-6, 7, 3):
                c.rect(cx + i, cy - 2, 2, 7, (30, 32, 44))
            c.em(cx - 1, cy + 6, 3, 2, (255, 50, 40))
            c.em(cx - 10, cy + 1, 2, 2, (80, 200, 255))
            c.em(cx + 8, cy + 1, 2, 2, (80, 200, 255))
    else:
        c.ell(cx - 12, cy - 7, 24, 16, body)
        c.part(cx - 8, cy - 9, 15, 5, body2, r=2)
        c.ell(cx + 3, cy - 3, 10, 10, (26, 26, 36), sh=False)
        c.eell(cx + 6, cy - 1, 6, 6, (255, 50, 40))
        c.eell(cx + 8, cy, 3, 3, (255, 190, 150))
        c.em(cx - 10, cy, 2, 2, (80, 200, 255))
        for i in range(-7, 1, 3):
            c.rect(cx + i, cy - 1, 2, 5, (30, 32, 44))
        c.part(cx + 4, cy + 8, 7, 3, (40, 40, 52), r=1)
    return c.finish(flip=(facing == 'left'))


def _reindeer(facing, frame):
    c = Cv(56, 64)
    f = 'right' if facing == 'left' else facing
    fur, fur2, belly, hoof = (150, 104, 66), (116, 78, 50), (214, 190, 160), (40, 34, 36)
    metal, cy_, red = (150, 156, 172), (80, 240, 255), (255, 50, 40)
    step = (0, 1, 0, -1)[frame]
    bob = (0, 0, -1, 0)[frame]
    fy = 60

    def antler(x, y, sgn, col=metal):
        segs = (((x, y), (x + sgn * 4, y - 8)), ((x + sgn * 4, y - 8), (x + sgn * 9, y - 12)),
                ((x + sgn * 3, y - 6), (x + sgn * 1, y - 13)), ((x + sgn * 6, y - 10), (x + sgn * 6, y - 15)))
        for a, b in segs:
            c.line(a, b, OUT, 4)
        for i, (a, b) in enumerate(segs):
            c.line(a, b, col, 2 if i < 2 else 1)
        c.em(x + sgn * 9 - 1, y - 13, 2, 2, cy_)
        c.em(x + sgn * 1, y - 14, 1, 2, cy_)
        c.em(x + sgn * 6, y - 16, 1, 2, cy_)

    if f == 'right':
        by = 34 + bob
        for (lx, sg) in ((14, 1), (34, -1)):
            off = step * 3 * sg
            c.multi([(lx + off, by + 10, 4, fy - by - 13, fur2, 1), (lx + off, fy - 4, 5, 4, hoof, 1)])
        c.part(6, by + 1, 4, 5, belly, r=2)
        c.ell(8, by - 1, 34, 17, fur)
        c.rect(14, by + 12, 20, 2, belly)
        c.part(15, by + 2, 10, 7, metal, r=1)
        c.em(17, by + 4, 6, 1, cy_)
        c.em(17, by + 6, 3, 1, red)
        c.part(26, by - 1, 8, 9, (190, 40, 50), r=1)
        c.rect(26, by + 6, 8, 1, (240, 200, 80))
        for (lx, sg) in ((11, -1), (37, 1)):
            off = step * 3 * sg
            lift = 2 if (frame == 2 and sg > 0) else 0
            c.multi([(lx + off, by + 10, 5, fy - by - 13 - lift, fur, 1), (lx + off, fy - 4 - lift, 6, 4, hoof, 1)])
        c.poly([(34, by + 2), (40, by - 10), (47, by - 8), (43, by + 8)], fur)
        antler(39, by - 17, -1, drk(metal, .8))
        c.part(38, by - 17, 13, 10, fur, r=3)
        c.part(46, by - 13, 8, 6, fur2, r=2)
        c.eell(51, by - 13, 4, 4, red)
        c.px(52, by - 13, (255, 200, 190))
        c.rect(44, by - 14, 2, 2, (30, 24, 30))
        c.px(44, by - 14, WHITE)
        c.poly([(38, by - 15), (34, by - 19), (40, by - 17)], fur2)
        c.rect(38, by - 6, 8, 2, (190, 40, 50))
        c.em(41, by - 4, 2, 2, (255, 220, 90))
        antler(42, by - 17, 1)
    else:
        up = f == 'up'
        by = 30 + bob
        hy = by - 14 if not up else by - 10
        for sgn in (-1, 1):
            d = step * sgn
            off = 1 if d > 0 else (-2 if d < 0 else 0)
            x = 28 + sgn * 8 - 2
            c.multi([(x, by + 12, 5, fy - by - 16 + off, fur2 if sgn > 0 else fur, 1), (x, fy - 4 + off, 5, 4, hoof, 1)])
        if not up:
            c.ell(15, by - 6, 26, 26, fur)
            c.ell(20, by + 6, 16, 12, belly, ol=False)
            c.rect(20, by + 2, 16, 2, (190, 40, 50))
            c.em(27, by + 3, 2, 3, (255, 220, 90))
            antler(23, hy + 1, -1)
            antler(32, hy + 1, 1)
            c.poly([(20, hy + 3), (14, hy), (21, hy + 7)], fur2)
            c.poly([(35, hy + 3), (41, hy), (34, hy + 7)], fur2)
            c.part(20, hy, 16, 14, fur, r=5)
            c.part(23, hy + 9, 10, 8, fur2, r=3)
            c.eell(25, hy + 11, 6, 5, red)
            c.px(26, hy + 12, (255, 200, 190))
            c.rect(22, hy + 6, 2, 2, (30, 24, 30))
            c.rect(32, hy + 6, 2, 2, (30, 24, 30))
            c.px(22, hy + 6, WHITE)
            c.px(32, hy + 6, WHITE)
            c.em(27, hy + 2, 2, 1, cy_)
        else:
            antler(23, hy + 3, -1)
            antler(32, hy + 3, 1)
            c.poly([(20, hy + 5), (14, hy + 2), (21, hy + 9)], fur2)
            c.poly([(35, hy + 5), (41, hy + 2), (34, hy + 9)], fur2)
            c.part(21, hy + 1, 14, 12, fur, r=5)
            c.ell(15, by - 4, 26, 26, fur)
            c.part(19, by, 18, 10, (190, 40, 50), r=2)
            c.rect(19, by + 8, 18, 1, (240, 200, 80))
            c.part(24, by + 12, 8, 6, metal, r=1)
            c.em(26, by + 14, 4, 1, cy_)
            c.part(26, by + 18, 5, 5, belly, r=2)
    return c.finish(flip=(facing == 'left'))


def _chain(c, a, b, col=(170, 174, 190)):
    n = max(2, int(math.hypot(b[0] - a[0], b[1] - a[1]) // 4))
    for i in range(n + 1):
        x = a[0] + (b[0] - a[0]) * i / n
        y = a[1] + (b[1] - a[1]) * i / n
        c.rect(x - 2, y - 2, 4, 4, OUT)
        c.rect(x - 1, y - 1, 2, 2, col if i % 2 else drk(col, .7))


def _krampus(facing, frame):
    c = Cv(112, 128)
    f = 'right' if facing == 'left' else facing
    fur, fur2, metal, metal2 = (92, 56, 52), (64, 40, 40), (96, 100, 118), (60, 62, 78)
    horn, bone, red, og = (206, 194, 160), (232, 224, 196), (255, 50, 36), (255, 170, 50)
    step = (0, 1, 0, -1)[frame]
    bob = (0, 0, -2, 0)[frame]
    cx, fy = 56, 122
    ty = 42 + bob

    def horn_front(sgn, hy):
        pts = [(cx + sgn * 6, hy + 8), (cx + sgn * 13, hy + 3), (cx + sgn * 24, hy - 2), (cx + sgn * 29, hy - 14),
               (cx + sgn * 33, hy - 2), (cx + sgn * 28, hy + 8), (cx + sgn * 14, hy + 12)]
        c.poly(pts, horn if sgn < 0 else drk(horn, .85))
        for i, t in enumerate((14, 19, 24, 28)):
            c.line((cx + sgn * t, hy + 9 - i * 2), (cx + sgn * (t + 1), hy + 1 - i * 3), drk(horn, .6), 1)

    if f != 'right':
        up = f == 'up'
        c.line((cx + 14, ty + 44), (cx + 34, ty + 60 + step * 2), OUT, 5)
        c.line((cx + 14, ty + 44), (cx + 34, ty + 60 + step * 2), fur2, 3)
        c.poly([(cx + 32, ty + 56 + step * 2), (cx + 40, ty + 60 + step * 2), (cx + 34, ty + 66 + step * 2)], red)
        for sgn in (-1, 1):
            d = -step * sgn
            off = 2 if d > 0 else (-6 if d < 0 else 0)
            x = cx - 23 if sgn < 0 else cx + 5
            c.multi([(x, ty + 38, 18, 22, fur, 5), (x + 3, ty + 56, 12, fy - ty - 64 + off, metal, 2),
                     (x - 1, fy - 9 + off, 20, 9, (36, 30, 36), 3)])
            c.rect(x + 5, ty + 60, 2, max(1, fy - ty - 72 + off), metal2)
            c.em(x + 9, ty + 58, 2, 6, red)
            c.rect(x + 8, fy - 9 + off, 2, 5, OUT)
        c.part(cx - 30, ty, 60, 46, fur, r=12)
        for i in range(-26, 27, 5):
            c.line((cx + i, ty + 34), (cx + i - 2, ty + 43), fur2, 1)
            c.line((cx + i + 2, ty + 4), (cx + i, ty + 9), fur2, 1)
        if not up:
            c.part(cx - 19, ty + 8, 38, 24, metal, r=5)
            c.rect(cx - 1, ty + 9, 2, 22, metal2)
            for j in range(3):
                c.em(cx - 16, ty + 12 + j * 6, 9, 2, red)
                c.em(cx + 7, ty + 12 + j * 6, 9, 2, red)
            c.ell(cx - 6, ty + 13, 12, 12, (30, 26, 36), sh=False)
            c.eell(cx - 4, ty + 15, 8, 8, og)
            c.eell(cx - 2, ty + 17, 4, 4, (255, 240, 200))
            _chain(c, (cx - 28, ty + 4), (cx - 9, ty + 20))
            _chain(c, (cx + 9, ty + 30), (cx + 24, ty + 42))
            _chain(c, (cx + 28, ty + 4), (cx + 9, ty + 20))
            _chain(c, (cx - 9, ty + 30), (cx - 24, ty + 42))
            c.part(cx - 5, ty + 36, 10, 8, (200, 170, 60), r=2)
            c.rect(cx - 2, ty + 38, 4, 4, OUT)
        else:
            for i in (-10, -4, 3, 9):
                c.line((cx + i, ty + 6), (cx + i + (i // 3), ty - 22), (120, 90, 60), 2)
                c.line((cx + i, ty - 8), (cx + i + 5, ty - 16), (120, 90, 60), 1)
            c.part(cx - 20, ty + 2, 40, 36, (160, 116, 64), r=5)
            for j in range(0, 34, 4):
                c.rect(cx - 19, ty + 4 + j, 38, 1, (110, 76, 40))
            for i in range(-16, 18, 6):
                c.rect(cx + i, ty + 3, 1, 34, (110, 76, 40))
            c.part(cx - 21, ty + 1, 42, 4, (190, 140, 80), r=2)
            _chain(c, (cx - 28, ty + 6), (cx - 22, ty + 30))
            _chain(c, (cx + 28, ty + 6), (cx + 22, ty + 30))
        for sgn in (-1, 1):
            d = step * sgn
            dy = 3 if d > 0 else (-3 if d < 0 else 0)
            x = cx - 46 if sgn < 0 else cx + 30
            c.multi([(x, ty + 4, 16, 30 + dy, fur if sgn < 0 else drk(fur, .88), 6),
                     (x - 1, ty + 30 + dy, 18, 16, metal, 3)])
            c.em(x + 3, ty + 35 + dy, 10, 2, red)
            c.rect(x + 2, ty + 40 + dy, 12, 1, metal2)
            for i in (0, 6, 12):
                c.poly([(x + i - 1, ty + 46 + dy), (x + i + 4, ty + 46 + dy), (x + i + 2, ty + 57 + dy)], bone)
            px_ = x - 3 if sgn < 0 else x - 1
            c.poly([(px_ + 4, ty), (px_ + 7, ty - 11), (px_ + 10, ty)], bone)
            c.poly([(px_ + 11, ty), (px_ + 14, ty - 8), (px_ + 17, ty)], bone)
            c.part(px_, ty - 2, 20, 13, metal, r=5)
            c.rect(px_ + 3, ty + 7, 14, 1, metal2)
            c.em(px_ + 8, ty + 2, 4, 2, red)
        hy = ty - 26
        horn_front(-1, hy)
        horn_front(1, hy)
        c.part(cx - 14, hy, 28, 30, fur2, r=9)
        if not up:
            c.poly([(cx - 14, hy + 8), (cx - 22, hy + 12), (cx - 13, hy + 15)], fur)
            c.poly([(cx + 13, hy + 8), (cx + 21, hy + 12), (cx + 12, hy + 15)], fur)
            c.part(cx - 9, hy + 14, 18, 14, fur, r=4)
            c.epoly([(cx - 11, hy + 8), (cx - 3, hy + 12), (cx - 4, hy + 14), (cx - 11, hy + 12)], red)
            c.epoly([(cx + 10, hy + 8), (cx + 2, hy + 12), (cx + 3, hy + 14), (cx + 10, hy + 12)], red)
            c.em(cx - 8, hy + 10, 2, 2, (255, 230, 120))
            c.em(cx + 6, hy + 10, 2, 2, (255, 230, 120))
            c.rect(cx - 2, hy + 16, 2, 2, OUT)
            c.rect(cx + 1, hy + 16, 2, 2, OUT)
            c.rect(cx - 7, hy + 21, 14, 5, (40, 14, 20))
            for i in (-7, -3, 1, 5):
                c.poly([(cx + i, hy + 21), (cx + i + 2, hy + 21), (cx + i + 1, hy + 25)], bone, ol=False)
            c.part(cx - 2, hy + 24, 5, 12 + (frame % 2), (214, 40, 70), r=2)
            c.part(cx - 4, hy + 2, 8, 5, metal, r=1)
            c.em(cx - 1, hy + 3, 2, 2, og)
        else:
            for i in range(-10, 12, 4):
                c.line((cx + i, hy + 6), (cx + i, hy + 24), fur, 1)
            c.part(cx - 5, hy + 10, 10, 8, metal, r=2)
            c.em(cx - 3, hy + 13, 6, 2, red)
    else:
        c.line((cx - 14, ty + 40), (cx - 34, ty + 58 + step * 2), OUT, 5)
        c.line((cx - 14, ty + 40), (cx - 34, ty + 58 + step * 2), fur2, 3)
        c.poly([(cx - 32, ty + 54 + step * 2), (cx - 41, ty + 58 + step * 2), (cx - 34, ty + 64 + step * 2)], red)
        c.part(cx - 2 + step * 5, ty + 8, 14, 38, drk(fur, .7), r=5)
        for near in (0, 1):
            sg = 1 if near else -1
            off = step * 9 * sg
            if frame == 0:
                off = 3 if near else -4
            lift = 5 if (frame == 2 and near) else 0
            col = fur if near else drk(fur, .72)
            mc = metal if near else drk(metal, .72)
            x = cx - 9 + off
            c.multi([(cx - 10 + off // 2, ty + 38, 20, 22, col, 5), (x + 2, ty + 56, 13, fy - ty - 64 - lift, mc, 2),
                     (x, fy - 9 - lift, 24, 9, (36, 30, 36), 3)])
            if near:
                c.em(x + 8, ty + 58, 2, 6, red)
        for i in (-27, -22, -17):
            c.line((cx + i, ty + 6), (cx + i - 3, ty - 22), (120, 90, 60), 2)
        c.part(cx - 34, ty + 2, 18, 36, (160, 116, 64), r=4)
        for j in range(0, 34, 4):
            c.rect(cx - 33, ty + 4 + j, 16, 1, (110, 76, 40))
        c.part(cx - 20, ty, 42, 46, fur, r=12)
        for i in range(-16, 18, 5):
            c.line((cx + i, ty + 34), (cx + i - 2, ty + 43), fur2, 1)
        c.part(cx + 4, ty + 8, 18, 24, metal, r=5)
        for j in range(3):
            c.em(cx + 9, ty + 12 + j * 6, 11, 2, red)
        _chain(c, (cx - 18, ty + 6), (cx + 2, ty + 38))
        hy = ty - 26
        hx = cx - 6
        pts = [(hx + 8, hy + 6), (hx + 2, hy - 2), (hx - 10, hy - 6), (hx - 22, hy + 2), (hx - 26, hy + 14),
               (hx - 20, hy + 6), (hx - 10, hy + 3), (hx + 2, hy + 12)]
        c.poly(pts, horn)
        for i, t in enumerate((-2, -8, -14, -19)):
            c.line((hx + t, hy - 2 + i), (hx + t + 2, hy + 6 + i), drk(horn, .6), 1)
        c.part(hx, hy, 26, 30, fur2, r=9)
        c.part(hx + 14, hy + 13, 22, 13, fur, r=4)
        c.epoly([(hx + 14, hy + 8), (hx + 24, hy + 12), (hx + 23, hy + 14), (hx + 14, hy + 12)], red)
        c.em(hx + 18, hy + 10, 2, 2, (255, 230, 120))
        c.rect(hx + 33, hy + 15, 2, 2, OUT)
        c.rect(hx + 18, hy + 21, 17, 4, (40, 14, 20))
        for i in (19, 23, 27, 31):
            c.poly([(hx + i, hy + 21), (hx + i + 2, hy + 21), (hx + i + 1, hy + 25)], bone, ol=False)
        c.part(hx + 28, hy + 24, 5, 11 + (frame % 2), (214, 40, 70), r=2)
        c.poly([(hx + 3, hy + 8), (hx - 6, hy + 11), (hx + 4, hy + 15)], fur)
        ax = cx - 6 - step * 5
        c.multi([(ax, ty + 4, 16, 30, fur, 6), (ax - 1, ty + 30, 18, 16, metal, 3)])
        c.em(ax + 3, ty + 35, 10, 2, red)
        for i in (0, 6, 12):
            c.poly([(ax + i - 1, ty + 46), (ax + i + 4, ty + 46), (ax + i + 3, ty + 57)], bone)
        c.poly([(ax + 3, ty), (ax + 6, ty - 11), (ax + 9, ty)], bone)
        c.poly([(ax + 10, ty), (ax + 13, ty - 8), (ax + 16, ty)], bone)
        c.part(ax - 2, ty - 2, 20, 13, metal, r=5)
        c.em(ax + 6, ty + 2, 4, 2, red)
    return c.finish(flip=(facing == 'left'))


def _nikolaus(facing, frame):
    c = Cv(128, 144)
    f = 'right' if facing == 'left' else facing
    red, red2, wh, gold = (196, 34, 44), (140, 22, 34), (232, 236, 244), (236, 196, 76)
    metal, metal2, dark = (104, 110, 128), (66, 70, 88), (34, 36, 48)
    cy_, yl = (90, 240, 255), (255, 230, 120)
    step = (0, 1, 0, -1)[frame]
    bob = (0, 0, -2, 0)[frame]
    cx, fy = 64, 138
    ty = 46 + bob

    def reactor(x, y, r=11):
        c.ell(x - r - 2, y - r - 2, 2 * r + 4, 2 * r + 4, gold)
        c.ell(x - r, y - r, 2 * r, 2 * r, dark, sh=False)
        c.eell(x - r + 2, y - r + 2, 2 * r - 4, 2 * r - 4, cy_)
        c.eell(x - r + 5, y - r + 5, 2 * r - 10, 2 * r - 10, (230, 255, 255))
        for a in range(0, 360, 60):
            dx, dy = math.cos(math.radians(a + frame * 15)), math.sin(math.radians(a + frame * 15))
            c.line((x + dx * 5, y + dy * 5), (x + dx * (r - 2), y + dy * (r - 2)), dark, 1)

    def head(hx, hy, mode):
        c.poly([(hx - 15, hy + 8), (hx - 8, hy - 10), (hx + 8, hy - 14), (hx + 20, hy - 6), (hx + 15, hy + 8)], red)
        c.line((hx - 6, hy - 7), (hx + 8, hy - 11), lit(red), 1)
        c.line((hx + 18, hy - 6), (hx + 23, hy + 2), metal, 2)
        c.ell(hx + 19, hy, 8, 8, wh)
        c.em(hx + 22, hy + 3, 2, 2, cy_)
        c.part(hx - 14, hy + 6, 28, 22, metal, r=6)
        c.part(hx - 17, hy + 4, 34, 7, wh, r=3)
        if mode == 'down':
            c.rect(hx - 11, hy + 13, 22, 6, dark)
            c.em(hx - 10, hy + 14, 8, 4, yl)
            c.em(hx + 2, hy + 14, 8, 4, yl)
            c.em(hx - 8, hy + 15, 3, 2, (255, 255, 240))
            c.em(hx + 4, hy + 15, 3, 2, (255, 255, 240))
            c.part(hx - 12, hy + 21, 24, 14, wh, r=5)
            for i in range(-9, 10, 4):
                c.rect(hx + i, hy + 24, 2, 9, (170, 176, 190))
            c.rect(hx - 4, hy + 21, 8, 2, dark)
        elif mode == 'up':
            c.rect(hx - 8, hy + 14, 16, 8, metal2)
            for i in range(-6, 7, 4):
                c.rect(hx + i, hy + 15, 2, 6, dark)
            c.em(hx - 2, hy + 24, 4, 2, (255, 60, 40))
        else:
            c.rect(hx, hy + 13, 14, 6, dark)
            c.em(hx + 4, hy + 14, 10, 4, yl)
            c.em(hx + 9, hy + 15, 3, 2, (255, 255, 240))
            c.part(hx + 1, hy + 21, 15, 14, wh, r=5)
            for i in range(3, 14, 4):
                c.rect(hx + i, hy + 24, 2, 9, (170, 176, 190))

    def cannon_down(x, y, dy):
        c.multi([(x, y, 20, 26 + dy, red, 6), (x - 1, y + 22 + dy, 22, 14, metal, 3)])
        c.part(x - 2, y + 20 + dy, 24, 5, wh, r=2)
        for i in (1, 8, 15):
            c.part(x + i, y + 36 + dy, 5, 12, metal2, r=1)
            c.rect(x + i + 1, y + 46 + dy, 3, 2, dark)
        c.part(x, y + 42 + dy, 20, 3, gold, r=1)
        c.em(x + 7, y + 27 + dy, 6, 3, cy_)

    if f != 'right':
        up = f == 'up'
        for sx in (-26, 20):
            c.part(cx + sx, ty - 14, 8, 22, metal2, r=2)
            c.part(cx + sx - 1, ty - 16, 10, 4, dark, r=1)
            c.em(cx + sx + 2, ty - 15, 4, 2, (255, 140, 50))
        for sgn in (-1, 1):
            d = -step * sgn
            off = 2 if d > 0 else (-7 if d < 0 else 0)
            x = cx - 28 if sgn < 0 else cx + 8
            c.multi([(x + 2, ty + 46, 16, 18, metal, 3), (x, ty + 60, 20, fy - ty - 72 + off, red, 4),
                     (x - 3, fy - 13 + off, 26, 13, dark, 4)])
            c.part(x - 1, ty + 58, 22, 5, wh, r=2)
            c.part(x - 3, fy - 15 + off, 26, 4, wh, r=2)
            c.rect(x + 14, ty + 66, 3, max(1, fy - ty - 84 + off), red2)
            c.em(x + 8, ty + 50, 4, 3, cy_)
            if not up:
                for i in (2, 9, 16):
                    c.rect(x + i, fy - 5 + off, 4, 3, metal)
        c.part(cx - 22, ty + 42, 44, 10, metal2, r=3)
        c.part(cx - 34, ty, 68, 48, red, r=14)
        c.rect(cx + 24, ty + 8, 5, 32, red2)
        c.part(cx - 35, ty + 40, 70, 7, wh, r=3)
        c.part(cx - 34, ty + 32, 68, 6, dark, r=1)
        if not up:
            c.part(cx - 4, ty + 2, 8, 30, wh, r=2)
            c.part(cx - 9, ty + 30, 18, 10, gold, r=2)
            c.rect(cx - 5, ty + 33, 10, 4, dark)
            reactor(cx, ty + 17)
            for sx in (-27, 18):
                c.part(cx + sx, ty + 8, 9, 12, metal2, r=1)
                for j in range(3):
                    c.em(cx + sx + 2, ty + 10 + j * 3, 5, 1, (255, 60, 40))
            c.em(cx - 28, ty + 34, 4, 2, (90, 255, 140))
            c.em(cx + 24, ty + 34, 4, 2, (255, 60, 40))
        else:
            c.part(cx - 20, ty - 4, 40, 34, (150, 104, 60), r=10)
            c.part(cx - 16, ty - 6, 32, 6, gold, r=2)
            for i, col in enumerate(((90, 255, 140), (255, 60, 40), cy_, yl)):
                c.part(cx - 15 + i * 8, ty + 6, 6, 8, dark, r=1)
                c.em(cx - 14 + i * 8, ty + 7, 4, 3, col)
                c.part(cx - 15 + i * 8, ty + 18, 6, 8, dark, r=1)
                c.em(cx - 14 + i * 8, ty + 19, 4, 3, col)
        for sgn in (-1, 1):
            d = step * sgn
            dy = 3 if d > 0 else (-3 if d < 0 else 0)
            x = cx - 54 if sgn < 0 else cx + 34
            cannon_down(x, ty + 8, dy)
            px_ = x - 3 if sgn < 0 else x - 1
            c.part(px_, ty - 6, 24, 18, red if sgn < 0 else drk(red, .9), r=7)
            c.part(px_ - 1, ty + 8, 26, 5, wh, r=2)
            c.em(px_ + 9, ty - 1, 6, 3, yl)
        head(cx, ty - 30, f)
    else:
        for sx in (-30, -20):
            c.part(cx + sx, ty - 14, 8, 22, metal2, r=2)
            c.part(cx + sx - 1, ty - 16, 10, 4, dark, r=1)
            c.em(cx + sx + 2, ty - 15, 4, 2, (255, 140, 50))
        for near in (0, 1):
            sg = 1 if near else -1
            off = step * 10 * sg
            if frame == 0:
                off = 4 if near else -5
            lift = 6 if (frame == 2 and near) else 0
            rc = red if near else drk(red, .7)
            mc = metal if near else drk(metal, .7)
            x = cx - 10 + off
            c.multi([(cx - 8 + off // 2, ty + 46, 16, 18, mc, 3), (x, ty + 60, 20, fy - ty - 72 - lift, rc, 4),
                     (x - 2, fy - 13 - lift, 30, 13, dark, 4)])
            c.part(x - 1, ty + 58, 22, 5, wh if near else drk(wh, .7), r=2)
            c.part(x - 2, fy - 15 - lift, 30, 4, wh if near else drk(wh, .7), r=2)
        c.part(cx - 40, ty - 2, 22, 36, (150, 104, 60), r=8)
        c.part(cx - 38, ty - 4, 18, 5, gold, r=2)
        c.part(cx - 16, ty + 42, 32, 10, metal2, r=3)
        c.part(cx - 26, ty, 54, 48, red, r=14)
        c.rect(cx + 18, ty + 8, 5, 32, red2)
        c.part(cx - 27, ty + 40, 56, 7, wh, r=3)
        c.part(cx - 26, ty + 32, 54, 6, dark, r=1)
        c.ell(cx + 18, ty + 8, 14, 22, gold)
        c.eell(cx + 22, ty + 11, 9, 16, cy_)
        c.eell(cx + 25, ty + 15, 4, 8, (230, 255, 255))
        head(cx + 4, ty - 30, 'right')
        ax = cx - 12 - step * 4
        c.part(ax + 12, ty + 16, 38, 16, metal, r=3)
        for j in (0, 5, 10):
            c.part(ax + 46, ty + 17 + j, 16, 4, metal2, r=1)
            c.rect(ax + 60, ty + 18 + j, 2, 2, dark)
        c.part(ax + 42, ty + 14, 5, 20, gold, r=1)
        c.part(ax + 54, ty + 15, 3, 18, gold, r=1)
        c.em(ax + 22, ty + 22, 12, 3, cy_)
        c.part(ax, ty - 6, 26, 26, red, r=9)
        c.part(ax - 1, ty + 14, 28, 5, wh, r=2)
        c.em(ax + 9, ty + 1, 8, 4, yl)
    return c.finish(flip=(facing == 'left'))


# =====================================================================================
# weapons
# =====================================================================================
def _weapons():
    out, glow = {}, {}
    gm, gm2, dk = (124, 130, 150), (80, 84, 104), (40, 40, 54)
    wood = (150, 96, 56)

    def fin(name, c):
        out[name], glow[name] = c.finish()

    c = Cv(20, 12)
    c.multi([(2, 6, 5, 5, dk, 1), (2, 3, 16, 4, gm, 1)])
    c.rect(4, 5, 12, 1, gm2)
    c.rect(8, 7, 2, 2, gm2)
    c.em(15, 2, 2, 1, (255, 80, 60))
    c.rect(17, 4, 1, 2, dk)
    fin('pistol', c)

    c = Cv(28, 14)
    c.multi([(11, 8, 4, 6, dk, 1), (3, 7, 4, 5, dk, 1), (1, 4, 20, 5, gm2, 1), (20, 5, 7, 2, gm, 0)])
    c.rect(4, 5, 12, 1, lit(gm2))
    c.rect(1, 3, 5, 2, dk)
    c.rect(8, 6, 3, 1, (80, 240, 255))
    c.rect(17, 3, 2, 1, gm)
    fin('smg', c)

    c = Cv(36, 12)
    c.multi([(1, 5, 9, 5, wood, 2), (8, 3, 12, 5, gm2, 1), (19, 3, 16, 2, gm, 0), (19, 6, 16, 2, gm, 0),
             (20, 7, 9, 3, wood, 1)])
    c.rect(2, 7, 6, 1, drk(wood))
    for i in range(21, 29, 2):
        c.px(i, 8, drk(wood, .6))
    c.rect(11, 4, 2, 1, (255, 170, 50))
    fin('shotgun', c)

    c = Cv(40, 12)
    c.multi([(1, 5, 9, 4, dk, 1), (5, 7, 4, 4, dk, 1), (9, 4, 16, 5, gm2, 1), (14, 8, 4, 4, dk, 1),
             (24, 5, 15, 2, gm, 0), (12, 1, 10, 3, dk, 1), (24, 4, 7, 4, gm2, 1)])
    c.em(21, 2, 1, 1, (255, 60, 60))
    c.em(12, 2, 1, 1, (80, 240, 255))
    c.em(11, 6, 4, 1, (80, 240, 255))
    c.rect(37, 4, 2, 4, dk)
    fin('rifle', c)

    c = Cv(40, 16)
    ol = (88, 110, 70)
    c.multi([(9, 10, 4, 5, dk, 1), (2, 4, 30, 8, ol, 2), (0, 3, 5, 10, drk(ol, .7), 1), (30, 3, 5, 10, drk(ol, .8), 1)])
    c.poly([(35, 4), (39, 8), (35, 11)], (214, 50, 44))
    c.rect(14, 5, 12, 1, lit(ol))
    c.rect(18, 4, 2, 8, (240, 210, 60))
    c.rect(22, 4, 2, 8, dk)
    c.part(12, 1, 8, 3, dk, r=1)
    c.rect(18, 2, 2, 1, (255, 60, 60))
    fin('rocket', c)

    c = Cv(44, 16)
    c.multi([(3, 9, 5, 6, dk, 1), (1, 4, 16, 8, gm2, 2), (10, 10, 9, 6, (150, 130, 50), 3), (16, 3, 26, 2, gm, 0),
             (16, 7, 26, 2, gm, 0), (16, 11, 26, 2, gm, 0), (24, 2, 3, 12, dk, 1), (38, 2, 3, 12, dk, 1),
             (5, 1, 9, 2, dk, 1)])
    c.rect(17, 5, 24, 2, gm2)
    c.rect(17, 9, 24, 2, gm2)
    c.rect(4, 6, 3, 2, (255, 170, 50))
    c.rect(12, 12, 5, 1, (220, 200, 90))
    fin('minigun', c)

    c = Cv(24, 10)
    c.multi([(2, 5, 4, 5, dk, 1), (1, 3, 12, 3, (70, 90, 80), 1), (12, 4, 11, 1, gm, 0)])
    c.rect(5, 1, 6, 2, (90, 255, 140))
    c.rect(4, 1, 1, 2, gm)
    c.rect(11, 1, 1, 2, gm)
    c.px(22, 4, (90, 255, 140))
    fin('tranq', c)

    c = Cv(34, 16)
    wb, bl = (232, 238, 248), (70, 150, 240)
    c.multi([(4, 10, 5, 6, bl, 1), (1, 6, 24, 7, wb, 3), (22, 7, 8, 5, bl, 1), (29, 6, 4, 7, (255, 150, 40), 1)])
    c.ell(8, 0, 12, 9, (170, 220, 255))
    c.rect(11, 2, 5, 3, (230, 250, 255))
    c.rect(4, 8, 16, 1, bl)
    c.px(32, 9, dk)
    fin('snowgun', c)

    c = Cv(40, 16)
    c.multi([(3, 9, 4, 6, dk, 1), (10, 9, 14, 6, (204, 50, 40), 3), (1, 4, 22, 5, gm2, 1), (22, 5, 14, 3, gm, 0),
             (34, 3, 4, 7, dk, 1)])
    c.rect(12, 11, 10, 1, (240, 210, 60))
    c.line((24, 12), (30, 8), gm2, 1)
    c.em(38, 5, 2, 3, (255, 160, 40))
    c.em(39, 6, 1, 1, (255, 240, 160))
    c.rect(6, 5, 3, 1, (255, 120, 40))
    fin('flamer', c)

    c = Cv(44, 10)
    c.multi([(0, 4, 9, 3, (40, 36, 56), 1), (9, 2, 2, 7, (220, 190, 90), 0)])
    for i in range(1, 8, 2):
        c.px(i, 5, (200, 60, 90))
    pygame.draw.polygon(c.s, OUT, [(11, 3), (38, 2), (43, 3), (40, 7), (11, 7)])
    c.epoly([(11, 4), (38, 3), (42, 4), (39, 6), (11, 6)], (80, 240, 255))
    c.eline((12, 4), (37, 3), (220, 255, 255), 1)
    fin('katana', c)

    c = Cv(36, 12)
    c.multi([(0, 5, 12, 3, (50, 44, 50), 1), (11, 4, 10, 5, (70, 60, 70), 1), (20, 2, 15, 8, (84, 72, 84), 3)])
    for i in (1, 4, 7):
        c.px(i, 6, (200, 200, 210))
    for x in (22, 26, 30):
        c.em(x, 2, 2, 8, (255, 60, 200))
    for x in (24, 28, 32):
        c.poly([(x - 1, 2), (x, 0), (x + 1, 2)], (220, 220, 230), ol=False)
        c.poly([(x - 1, 9), (x, 11), (x + 1, 9)], (220, 220, 230), ol=False)
    c.rect(13, 6, 6, 1, (90, 255, 140))
    fin('bat', c)

    # ---- extended arsenal
    c = Cv(46, 12)
    blu = (80, 160, 255)
    c.multi([(0, 5, 9, 4, dk, 1), (5, 7, 4, 4, dk, 1), (8, 3, 13, 6, gm2, 1), (20, 2, 25, 2, gm, 0),
             (20, 8, 25, 2, gm, 0)])
    c.rect(21, 4, 23, 4, (30, 34, 60))
    for x in range(22, 44, 4):
        c.em(x, 4, 2, 4, blu)
    c.em(22, 5, 22, 1, (200, 230, 255))
    c.em(10, 5, 6, 2, blu)
    c.rect(12, 1, 6, 2, dk)
    fin('railgun', c)

    c = Cv(36, 16)
    vio, cop = (190, 96, 255), (206, 136, 76)
    c.multi([(3, 10, 5, 6, dk, 1), (1, 4, 17, 8, gm2, 2), (17, 6, 10, 4, gm, 0)])
    for x in (18, 21, 24):
        c.part(x, 3, 2, 10, cop, r=0)
    c.rect(4, 6, 8, 2, (50, 40, 90))
    c.em(5, 6, 5, 2, vio)
    pygame.draw.ellipse(c.s, OUT, (25, 2, 11, 12))
    c.eell(26, 3, 9, 10, vio)
    c.eell(28, 5, 4, 5, (240, 220, 255))
    c.em(34, 4, 1, 1, (240, 220, 255))
    fin('tesla', c)

    c = Cv(36, 16)
    olv = (96, 112, 80)
    c.multi([(0, 5, 8, 4, wood, 1), (6, 8, 4, 6, dk, 1), (7, 4, 8, 5, gm2, 1), (22, 3, 12, 6, gm2, 1),
             (32, 2, 3, 8, dk, 1)])
    c.ell(12, 3, 12, 12, olv)
    c.rect(17, 8, 2, 2, dk)
    for (x, y) in ((17, 4), (14, 7), (20, 7), (17, 11)):
        c.rect(x, y, 2, 2, (220, 190, 80))
    c.rect(23, 4, 8, 1, lit(gm2))
    fin('launcher', c)

    c = Cv(34, 14)
    c.multi([(3, 8, 5, 6, dk, 1), (1, 4, 20, 6, gm2, 1), (9, 2, 6, 3, dk, 1)])
    c.rect(3, 6, 10, 1, (255, 170, 50))
    pygame.draw.circle(c.s, OUT, (26, 7), 7)
    pygame.draw.circle(c.s, (200, 206, 220), (26, 7), 6)
    for a in range(0, 360, 45):
        x, y = 26 + math.cos(math.radians(a)) * 6, 7 + math.sin(math.radians(a)) * 6
        c.px(int(round(x)), int(round(y)), OUT)
    pygame.draw.circle(c.s, (130, 136, 156), (26, 7), 4)
    c.em(25, 6, 3, 3, (255, 170, 50))
    c.px(23, 3, WHITE)
    fin('ricochet', c)

    c = Cv(38, 16)
    grn, cr = (50, 160, 90), (220, 44, 54)
    c.multi([(3, 10, 5, 6, grn, 1), (1, 5, 10, 7, grn, 2), (10, 4, 22, 9, WHITE, 1), (31, 2, 6, 13, grn, 2)])
    for x in range(10, 32, 6):
        pygame.draw.polygon(c.s, cr, [(x, 12), (x + 3, 12), (x + 6, 4), (x + 3, 4)])
    c.rect(10, 4, 22, 1, lit(WHITE))
    c.rect(32, 2, 4, 2, (236, 200, 80))
    c.rect(32, 13, 4, 2, (236, 200, 80))
    c.part(3, 0, 7, 5, cr, r=1)
    c.rect(6, 0, 1, 5, (236, 200, 80))
    c.rect(3, 2, 7, 1, (236, 200, 80))
    fin('giftgun', c)

    c = Cv(44, 18)
    c.multi([(0, 7, 30, 3, (110, 76, 50), 1), (27, 1, 16, 16, gm, 2)])
    for x in (2, 6, 10):
        c.rect(x, 7, 2, 3, dk)
    c.rect(29, 3, 12, 2, (240, 200, 60))
    c.rect(29, 13, 12, 2, (240, 200, 60))
    for x in (30, 34, 38):
        c.rect(x, 3, 2, 2, dk)
        c.rect(x, 13, 2, 2, dk)
    c.rect(40, 5, 2, 8, drk(gm, .7))
    c.rect(33, 7, 4, 4, gm2)
    fin('hammer', c)

    c = Cv(30, 10)
    yl = (255, 230, 70)
    c.multi([(0, 3, 9, 4, dk, 1), (9, 2, 2, 6, gm, 0), (11, 3, 15, 4, (56, 58, 76), 1)])
    for i in (2, 5):
        c.px(i, 4, gm)
    for x in range(12, 25, 3):
        c.em(x, 3, 1, 4, yl)
    c.em(26, 2, 2, 6, yl)
    c.em(28, 4, 1, 2, (255, 255, 220))
    c.em(23, 1, 1, 1, yl)
    c.em(25, 8, 1, 1, yl)
    fin('baton', c)

    c = Cv(44, 12)
    pb = (170, 226, 255)
    c.multi([(0, 5, 8, 3, (50, 60, 90), 1), (8, 3, 2, 7, (200, 220, 240), 0)])
    pts = [(10, 6), (14, 2), (19, 4), (25, 1), (31, 4), (37, 2), (43, 6), (37, 8), (31, 10), (25, 8), (19, 10), (13, 9)]
    c.epoly(pts, pb)
    pygame.draw.polygon(c.s, OUT, pts, 1)
    pygame.draw.polygon(c.g, (0, 0, 0, 0), pts, 1)
    c.eline((12, 6), (40, 6), (236, 250, 255), 1)
    c.eline((20, 5), (25, 3), (236, 250, 255), 1)
    fin('iceblade', c)

    c = Cv(42, 14)
    cr = (224, 40, 54)
    pygame.draw.lines(c.s, OUT, False, [(1, 8), (32, 8), (38, 6), (39, 3), (36, 1), (33, 3)], 6)
    pygame.draw.lines(c.s, WHITE, False, [(1, 8), (32, 8), (38, 6), (39, 3), (36, 1), (33, 3)], 4)
    for x in range(3, 40, 6):
        for dy in range(-3, 9):
            for dx in range(3):
                px, py = x + dx + (dy // 2), 3 + dy + 2
                if 0 <= px < 42 and 0 <= py < 14 and c.s.get_at((px, py))[:3] == WHITE:
                    c.s.set_at((px, py), cr)
    fin('candycane', c)

    c = Cv(44, 16)
    og = (236, 128, 34)
    c.multi([(4, 1, 11, 3, dk, 1), (1, 4, 18, 10, og, 2), (18, 5, 24, 7, (196, 202, 216), 3)])
    c.rect(3, 6, 6, 4, dk)
    c.rect(11, 6, 5, 2, (255, 220, 90))
    c.rect(20, 7, 20, 3, (130, 136, 156))
    for x in range(19, 42, 3):
        c.px(x, 4, (230, 230, 240))
        c.px(x + 1, 12, (230, 230, 240))
        c.px(x, 5, OUT)
        c.px(x + 1, 11, OUT)
    c.rect(4, 12, 12, 1, drk(og))
    fin('chainsaw', c)

    out['fist'] = S(4, 4)
    glow['fist'] = None
    return out, glow


# =====================================================================================
# icons / markers
# =====================================================================================
FONT5 = {
    '1': ["..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###."],
    '2': [".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####"],
    '!': ["..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.."],
    '?': [".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.."],
    'E': ["#####", "#....", "#....", "####.", "#....", "#....", "#####"],
    'A': [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
}


def _glyph(s, ch, x, y, col, sc=1):
    for j, row in enumerate(FONT5.get(ch, [])):
        for i, v in enumerate(row):
            if v == '#':
                s.fill(col, (x + i * sc, y + j * sc, sc, sc))


def _icons(weapons):
    ic = {}
    for name, w in weapons.items():
        if name == 'fist':
            c = Cv(28, 28)
            c.multi([(9, 14, 10, 12, (60, 60, 80), 2), (6, 5, 16, 12, SKINS[0], 4), (4, 10, 5, 6, SKINS[0], 2)])
            for x in (10, 14, 18):
                c.rect(x, 6, 1, 6, drk(SKINS[0], .7))
            c.rect(9, 16, 10, 2, (80, 240, 255))
            ic[name] = c.finish()[0]
            continue
        r = pygame.transform.rotate(w, 35 if w.get_width() > 26 else 20)
        r = r.subsurface(r.get_bounding_rect()).copy()
        mx = max(r.get_size())
        if mx > 26:
            kk = 26 / mx
            r = pygame.transform.scale(r, (max(1, int(r.get_width() * kk)), max(1, int(r.get_height() * kk))))
        s = S(28, 28)
        s.blit(r, ((28 - r.get_width()) // 2, (28 - r.get_height()) // 2))
        ic[name] = _outline(s)

    def fin(name, c):
        ic[name] = c.finish()[0]

    c = Cv(28, 28)
    c.part(3, 7, 22, 17, (236, 240, 244), r=3)
    c.part(10, 3, 8, 5, (190, 196, 204), r=2)
    c.rect(12, 5, 4, 2, OUT)
    c.rect(12, 10, 4, 11, (226, 40, 50))
    c.rect(8, 14, 12, 4, (226, 40, 50))
    c.rect(4, 21, 20, 2, (190, 196, 204))
    fin('medkit', c)

    c = Cv(28, 28)
    c.ell(6, 9, 16, 17, (70, 110, 70))
    for y in (13, 17, 21):
        c.rect(7, y, 14, 1, (40, 70, 44))
    for x in (11, 16):
        c.rect(x, 10, 1, 15, (40, 70, 44))
    c.part(11, 4, 7, 6, (150, 156, 170), r=1)
    c.part(17, 5, 5, 3, (190, 196, 210), r=1)
    pygame.draw.circle(c.s, (236, 200, 80), (22, 11), 3, 1)
    fin('grenade', c)

    c = Cv(28, 28)
    c.part(7, 8, 14, 16, (50, 60, 90), r=3)
    c.part(9, 4, 10, 5, (150, 156, 170), r=1)
    c.rect(10, 12, 8, 8, (80, 200, 255))
    c.poly([(15, 12), (11, 17), (14, 17), (12, 21), (17, 15), (14, 15)], (255, 255, 255), ol=False)
    c.rect(13, 5, 2, 2, (255, 60, 60))
    c.rect(4, 14, 3, 1, (80, 200, 255))
    c.rect(21, 14, 3, 1, (80, 200, 255))
    fin('emp', c)

    c = Cv(28, 28)
    c.part(8, 12, 12, 14, (60, 130, 80), r=3)
    c.part(12, 6, 4, 7, (60, 130, 80), r=1)
    c.rect(9, 17, 10, 5, (220, 190, 120))
    c.rect(10, 14, 2, 8, lit((60, 130, 80), 1.4))
    c.part(12, 4, 4, 3, (230, 230, 220), r=1)
    c.poly([(14, 0), (17, 3), (15, 5), (12, 4), (11, 2)], (255, 150, 40), ol=False)
    c.rect(13, 2, 2, 2, (255, 240, 140))
    fin('molotov', c)

    c = Cv(28, 28)
    c.part(3, 7, 22, 14, (240, 200, 70), r=2)
    c.rect(4, 10, 20, 3, (40, 40, 50))
    c.part(6, 15, 6, 4, (220, 220, 230), r=1)
    c.rect(15, 15, 7, 1, (255, 60, 60))
    c.rect(15, 17, 5, 1, (80, 240, 255))
    c.rect(20, 8, 3, 1, (255, 250, 200))
    fin('keycard', c)

    c = Cv(28, 28)
    gb = (176, 108, 54)
    c.multi([(4, 10, 20, 5, gb, 2), (9, 9, 10, 10, gb, 2), (8, 17, 5, 9, gb, 2), (15, 17, 5, 9, gb, 2),
             (9, 1, 10, 9, gb, 4)])
    c.rect(11, 4, 2, 2, OUT)
    c.rect(15, 4, 2, 2, OUT)
    c.rect(12, 7, 4, 1, WHITE)
    c.rect(13, 11, 2, 2, (226, 40, 50))
    c.rect(13, 15, 2, 2, (60, 200, 90))
    c.rect(4, 13, 3, 1, WHITE)
    c.rect(21, 13, 3, 1, WHITE)
    c.rect(8, 23, 5, 1, WHITE)
    c.rect(15, 23, 5, 1, WHITE)
    fin('cookie', c)

    c = Cv(28, 28)
    pygame.draw.rect(c.s, OUT, (19, 12, 7, 10), border_radius=3)
    pygame.draw.rect(c.s, (200, 60, 60), (20, 13, 5, 8), 2, border_radius=2)
    c.part(5, 10, 16, 15, (200, 60, 60), r=3)
    c.rect(6, 11, 14, 3, (120, 20, 50))
    c.rect(7, 16, 12, 1, WHITE)
    c.rect(12, 18, 2, 4, WHITE)
    c.rect(10, 19, 6, 1, WHITE)
    for x, y in ((8, 6), (9, 4), (8, 2), (13, 7), (14, 5), (13, 3), (14, 1), (18, 6), (17, 4), (18, 2)):
        c.px(x, y, (236, 240, 250))
    fin('gluehwein', c)

    c = Cv(28, 28)
    c.line((5, 23), (9, 19), (200, 204, 216), 1)
    c.poly([(8, 16), (12, 20), (21, 11), (17, 7)], (220, 230, 240))
    c.poly([(10, 16), (12, 18), (17, 13), (15, 11)], (90, 255, 140), ol=False)
    c.line((19, 9), (23, 5), (150, 156, 170), 2)
    c.line((21, 3), (25, 7), (150, 156, 170), 2)
    c.line((15, 5), (23, 13), (150, 156, 170), 1)
    fin('stim', c)

    c = Cv(28, 28)
    c.poly([(14, 2), (24, 6), (23, 16), (14, 26), (5, 16), (4, 6)], (60, 130, 220))
    c.poly([(14, 5), (21, 8), (20, 15), (14, 22)], (40, 96, 180), ol=False)
    c.poly([(14, 5), (7, 8), (8, 15), (14, 22)], (90, 170, 250), ol=False)
    c.rect(13, 8, 2, 10, (200, 240, 255))
    c.rect(10, 12, 8, 2, (200, 240, 255))
    fin('shield', c)

    c = Cv(28, 28)
    c.part(6, 6, 16, 16, (40, 50, 60), r=2)
    for i in (8, 12, 16, 20):
        c.rect(i, 3, 2, 3, (220, 190, 90))
        c.rect(i, 22, 2, 3, (220, 190, 90))
        c.rect(3, i, 3, 2, (220, 190, 90))
        c.rect(22, i, 3, 2, (220, 190, 90))
    c.rect(10, 10, 8, 8, (255, 70, 220))
    c.rect(12, 12, 4, 4, (255, 210, 250))
    fin('datachip', c)

    c = Cv(28, 28)
    c.ell(4, 4, 20, 20, (236, 196, 60))
    pygame.draw.circle(c.s, (170, 120, 30), (14, 14), 7, 1)
    c.rect(13, 8, 2, 12, (255, 250, 190))
    for y in (10, 13, 16):
        c.rect(10, y, 7, 2, (255, 250, 190))
    c.px(8, 7, WHITE)
    c.px(9, 6, WHITE)
    fin('credits', c)

    c = Cv(28, 28)
    c.part(3, 10, 22, 14, (84, 104, 70), r=2)
    c.part(3, 8, 22, 4, (64, 80, 54), r=1)
    c.rect(11, 13, 6, 4, (236, 200, 80))
    for x in (6, 10, 14, 18):
        c.part(x, 2, 3, 7, (220, 180, 70), r=1)
        c.rect(x, 2, 3, 2, (200, 100, 60))
    c.rect(4, 20, 20, 1, (64, 80, 54))
    fin('ammo', c)

    c = Cv(28, 28)       # cyber implant chip, light grey so the game can tint it
    lg, mg = (226, 230, 238), (160, 166, 180)
    for i in (7, 11, 15, 19):
        c.rect(i, 2, 2, 4, mg)
        c.rect(i, 22, 2, 4, mg)
        c.rect(2, i, 4, 2, mg)
        c.rect(22, i, 4, 2, mg)
    c.part(5, 5, 18, 18, lg, r=3)
    c.rect(8, 8, 12, 12, mg)
    c.rect(10, 10, 8, 8, (250, 252, 255))
    c.rect(12, 12, 4, 4, mg)
    c.rect(13, 13, 2, 2, (250, 252, 255))
    c.px(7, 7, (110, 116, 130))
    c.rect(8, 20, 5, 1, (250, 252, 255))
    fin('mod', c)
    return ic


def _markers():
    mk = {}

    def chev(col, ch):
        c = Cv(24, 24)
        c.poly([(3, 2), (21, 2), (21, 13), (12, 22), (3, 13)], col)
        c.poly([(5, 4), (19, 4), (19, 5), (5, 5)], lit(col, 1.3), ol=False)
        _glyph(c.s, ch, 10, 6, OUT)
        return c.finish()[0]
    mk['p1'] = chev((70, 230, 255), '1')
    mk['p2'] = chev((255, 80, 220), '2')
    c = Cv(24, 24)
    c.poly([(12, 1), (22, 12), (12, 23), (2, 12)], (255, 220, 60))
    c.poly([(12, 4), (19, 12), (12, 12)], (255, 240, 150), ol=False)
    _glyph(c.s, '!', 10, 8, OUT)
    mk['objective'] = c.finish()[0]
    c = Cv(24, 24)
    c.poly([(2, 9), (12, 9), (12, 3), (22, 12), (12, 21), (12, 15), (2, 15)], (80, 240, 130))
    c.rect(4, 10, 9, 1, (190, 255, 210))
    mk['exit'] = c.finish()[0]
    c = Cv(24, 24)
    c.ell(2, 2, 20, 20, (220, 40, 50))
    c.rect(10, 5, 4, 14, WHITE)
    c.rect(5, 10, 14, 4, WHITE)
    mk['downed'] = c.finish()[0]
    c = Cv(24, 24)
    c.part(8, 1, 8, 14, (255, 60, 50), r=3)
    c.part(8, 18, 8, 5, (255, 60, 50), r=2)
    c.rect(10, 3, 2, 8, (255, 170, 160))
    mk['alert'] = c.finish()[0]
    c = Cv(24, 24)
    _glyph(c.s, '?', 5, 2, (255, 220, 60), 3)
    mk['question'] = _outline(c.finish()[0])
    c = Cv(24, 24)
    c.part(2, 3, 20, 13, WHITE, r=4)
    c.poly([(6, 15), (6, 21), (12, 15)], WHITE)
    c.rect(7, 14, 4, 2, WHITE)
    for x in (6, 11, 16):
        c.rect(x, 8, 3, 3, (50, 50, 70))
    mk['talk'] = c.finish()[0]
    c = Cv(24, 24)
    c.part(2, 2, 20, 20, (60, 62, 80), r=4)
    c.part(4, 3, 16, 15, (214, 218, 230), r=3)
    _glyph(c.s, 'E', 7, 4, (30, 30, 44), 2)
    mk['key_e'] = c.finish()[0]
    c = Cv(24, 24)
    c.ell(2, 2, 20, 20, (60, 200, 90))
    _glyph(c.s, 'A', 7, 5, WHITE, 2)
    mk['btn_a'] = c.finish()[0]
    return mk


def _hat_santa():
    c = Cv(22, 16)
    red = (210, 36, 46)
    c.poly([(3, 11), (6, 3), (13, 1), (19, 6), (18, 11)], red)
    c.line((7, 4), (12, 3), lit(red), 1)
    c.rect(14, 6, 3, 4, drk(red, .8))
    c.part(17, 5, 5, 5, WHITE, r=2)
    c.part(1, 10, 20, 5, WHITE, r=2)
    c.rect(3, 13, 16, 1, (190, 200, 220))
    return c.finish()[0]


# =====================================================================================
# portraits (bust of a brother in a class outfit)
# =====================================================================================
def _portrait(brother, name):
    col = CLASS_COLOR.get(name, (200, 200, 200))
    sp = _hero_spec(brother, name)
    G = sp.get
    big = brother != 'small'
    c = Cv(64, 64)
    s = c.s
    rnd = random.Random(sum(map(ord, name)) + (7 if big else 0))
    for y in range(64):
        s.fill(mix(drk(col, .12), drk(col, .5), y / 63), (0, y, 64, 1))
    for y in range(40, 64, 4):
        s.fill(mix(drk(col, .5), col, .25), (0, y, 64, 1))
    for i in range(-6, 8):
        pygame.draw.line(s, mix(drk(col, .5), col, .25), (32 + i * 3, 40), (32 + i * 14, 63))
    for i in range(9):
        h = rnd.randint(8, 26)
        s.fill(drk(col, .22), (i * 8 - 2, 40 - h, 7, h))
        for _ in range(3):
            s.fill(mix(col, WHITE, .3), (i * 8 + rnd.randint(-1, 3), 40 - h + rnd.randint(2, max(3, h - 2)), 1, 1))
    pygame.draw.circle(s, mix(drk(col, .5), col, .5), (32, 28), 22)
    pygame.draw.circle(s, mix(drk(col, .6), col, .8), (32, 28), 19, 1)
    for _ in range(14):
        s.fill(WHITE, (rnd.randint(2, 61), rnd.randint(2, 44), 1, 1))
    skin = G('skin')
    top = G('top')
    visc = G('visc', (80, 240, 255))
    face = G('face', ())
    hat = G('hat')
    hatc = G('hatc', top)
    hair = G('hair')
    hl = lit(hair, 1.5)
    dk = (26, 26, 38)
    # back items
    if name == 'hacker':
        c.line((52, 46), (55, 12), (150, 150, 170), 1)
        c.em(54, 9, 3, 3, visc)
    if name == 'ghost':
        c.line((54, 8), (44, 46), (40, 40, 56), 4)
        c.line((55, 9), (51, 22), (200, 60, 80), 2)
        c.eline((49, 26), (45, 44), visc, 1)
    if name == 'pyro':
        c.part(47, 28, 12, 30, (210, 50, 40), r=4)
        c.rect(47, 38, 12, 3, (240, 210, 60))
        c.part(51, 24, 4, 5, (160, 160, 170), r=1)
    if name == 'medic':
        c.part(10, 38, 44, 14, (40, 170, 156), r=4)
    # shoulders
    sw = (54 if big else 46) + G('bulk', 0) * 2
    c.part(32 - sw // 2, 46, sw, 22, top, r=8)
    c.rect(32 + sw // 2 - 8, 50, 5, 14, drk(top, .85))
    c.rect(32, 52, 1, 12, drk(top, .55))
    if hat == 'hood_down':
        c.multi([(10, 41, 16, 10, hatc, 4), (38, 41, 16, 10, drk(hatc, .88), 4)])
    # neck + head
    hx0, hw0 = (18, 28) if big else (20, 24)
    c.part(26, 38, 12, 12, drk(skin, .85), r=2)
    c.part(hx0, 13, hw0, 31 if big else 30, skin, r=8 if big else 10)
    c.rect(hx0 + hw0 - 5, 20, 3, 18, drk(skin, .88))
    c.part(hx0 - 3, 25, 4, 7, skin, r=2)
    c.part(hx0 + hw0 - 1, 25, 4, 7, drk(skin, .85), r=2)
    if not big:
        c.px(hx0 - 2, 32, (236, 200, 80))
    # eyes / brows / nose / mouth
    if 'shades' not in face:
        for ex in (23, 35):
            c.rect(ex, 26, 6, 3, WHITE)
            c.rect(ex + 2, 26, 3, 3, (70, 50, 40) if not big else (60, 90, 120))
            c.rect(ex + 3, 27, 1, 1, OUT)
            c.px(ex + 2, 26, WHITE)
            c.rect(ex - 1, 23 if big else 22, 8, 2, hair)
    c.rect(31, 28, 2, 6, drk(skin, .85))
    c.rect(30, 33, 4, 1, drk(skin, .7))
    if big:
        c.part(hx0 + 2, 33, hw0 - 4, 11, mix(skin, (70, 60, 70), .38), r=5, ol=False)
        c.rect(27, 35, 10, 2, mix(skin, (70, 60, 70), .5))
        c.rect(28, 37, 8, 1, drk(skin, .45))
        c.rect(29, 38, 6, 1, mix(skin, (200, 110, 100), .5))
        c.rect(34, 36, 3, 1, drk(skin, .45))
    else:
        c.rect(28, 37, 8, 1, drk(skin, .5))
        c.rect(29, 38, 6, 1, mix(skin, (220, 110, 100), .5))
        c.rect(35, 36, 2, 1, drk(skin, .5))
    # hair: Lemar (big) Locken, Lian (small) Quiff
    if not big:
        c.part(17, 9, 30, 11, hair, r=6)
        c.part(21, 4, 22, 9, hair, r=4)
        for i in range(23, 42, 3):
            c.line((i, 6), (i + 3, 17), hl, 1)
        c.rect(18, 18, 3, 8, hair)
        c.rect(43, 18, 3, 8, drk(hair, .8))
        c.rect(21, 19, 6, 2, hair)
    else:
        parts = [(15, 6, 34, 15, hair, 7)]
        for (bx, by) in ((14, 9), (19, 3), (26, 1), (33, 2), (40, 4), (44, 9), (13, 15), (46, 15), (22, 6), (36, 7)):
            parts.append((bx, by, 8, 8, hair, 4))
        c.multi(parts)
        c.rect(17, 20, 4, 6, hair)
        c.rect(43, 20, 4, 6, hair)
        for _ in range(34):
            x, y = rnd.randint(15, 47), rnd.randint(3, 19)
            if s.get_at((x, y))[:3] in (hair, lit(hair), drk(hair), drk(hair, .87)):
                c.rect(x, y, 2, 1, hl)
                c.px(x + 1, y + 1, drk(hair, .5))
        c.rect(22, 20, 4, 2, hair)
        c.rect(30, 20, 5, 1, hair)
    if hat == 'santa':
        c.poly([(18, 14), (22, 0), (40, -2), (54, 10), (46, 14)], hatc)
        c.line((24, 3), (40, 1), lit(hatc), 1)
        c.part(50, 8, 9, 9, WHITE, r=4)
        c.part(15, 11, 34, 8, WHITE, r=3)
        c.rect(17, 17, 30, 1, (190, 200, 220))
    if 'beard' in face:
        c.part(16, 31, 32, 24, WHITE, r=10)
        c.rect(27, 37, 10, 2, (160, 60, 70))
        for i in range(20, 46, 4):
            c.rect(i, 44, 1, 7, (190, 200, 220))
        c.part(22, 32, 20, 4, lit(WHITE), r=2)
    if 'goggles_up' in face:
        c.rect(hx0, 14, hw0, 7, dk)
        c.part(20, 13, 11, 8, (60, 60, 80), r=3)
        c.part(33, 13, 11, 8, (60, 60, 80), r=3)
        c.em(22, 15, 7, 4, visc)
        c.em(35, 15, 7, 4, visc)
        c.em(23, 15, 2, 2, (255, 250, 220))
        c.em(36, 15, 2, 2, (255, 250, 220))
    if 'headband' in face:
        c.rect(hx0, 17, hw0, 4, dk)
        c.em(29, 18, 6, 2, visc)
    if 'shades' in face:
        c.rect(hx0, 24, hw0, 2, dk)
        c.part(20, 23, 11, 7, dk, r=2)
        c.part(33, 23, 11, 7, dk, r=2)
        c.em(21, 24, 9, 5, visc)
        c.em(34, 24, 9, 5, visc)
        c.em(22, 25, 3, 1, (255, 230, 255))
        c.em(35, 25, 3, 1, (255, 230, 255))
    if 'neckmask' in face:
        c.part(23, 41, 18, 8, (30, 30, 44), r=3)
        c.rect(25, 44, 14, 1, (60, 60, 84))
    if 'neckgas' in face:
        c.part(23, 43, 18, 12, (60, 62, 72), r=4)
        c.part(28, 46, 8, 7, (30, 30, 36), r=3)
        c.part(17, 46, 7, 8, (120, 122, 130), r=2)
        c.part(40, 46, 7, 8, (120, 122, 130), r=2)
    # class details on the torso
    if name == 'runner':
        c.part(18, 42, 28, 8, (255, 150, 40), r=3)
        c.rect(20, 45, 24, 1, (230, 90, 30))
        c.part(38, 48, 8, 14, (230, 90, 30), r=2)
        c.rect(9, 58, 46, 2, (200, 250, 255))
    if name == 'hacker':
        c.rect(27, 50, 1, 12, WHITE)
        c.rect(36, 50, 1, 12, WHITE)
        c.em(12, 57, 6, 1, visc)
        c.em(46, 57, 6, 1, (90, 255, 160))
    if name == 'tank':
        c.part(1, 40, 20, 24, (236, 128, 34), r=7)
        c.em(7, 46, 6, 5, (255, 220, 90))
        c.rect(4, 56, 14, 2, (180, 84, 20))
        c.part(22, 50, 22, 14, (110, 116, 132), r=3)
        c.part(44, 42, 18, 12, (110, 116, 132), r=5)
        c.rect(30, 54, 8, 1, (255, 200, 60))
        c.rect(30, 57, 8, 1, (255, 200, 60))
    if name == 'medic':
        c.rect(28, 47, 8, 3, (40, 190, 170))
        c.part(42, 51, 11, 11, WHITE, r=2)
        c.em(46, 52, 3, 9, (60, 230, 110))
        c.em(43, 55, 9, 3, (60, 230, 110))
        c.rect(21, 50, 2, 14, (40, 170, 156))
        c.rect(41, 50, 2, 14, (40, 170, 156))
    if name == 'ghost':
        c.line((12, 52), (50, 62), (90, 40, 56), 2)
        c.em(16, 57, 5, 2, visc)
    if name == 'pyro':
        c.rect(6, 56, 52, 3, (210, 50, 40))
        for i in range(8, 56, 8):
            c.rect(i, 60, 4, 4, dk)
    if name == 'santa':
        c.part(4, 44, 56, 6, WHITE, r=3)
        if not big:
            c.rect(30, 50, 4, 14, WHITE)
        c.em(12, 55, 3, 3, (90, 255, 140))
        c.em(48, 55, 3, 3, (255, 220, 90))
    s2, _g = c.finish(outline=False)
    big_s = pygame.transform.scale(s2, (128, 128))
    pygame.draw.rect(big_s, OUT, (0, 0, 128, 128), 6)
    pygame.draw.rect(big_s, col, (1, 1, 126, 126), 3)
    pygame.draw.rect(big_s, lit(col, 1.5), (2, 2, 124, 124), 1)
    for (x, y) in ((0, 0), (118, 0), (0, 118), (118, 118)):
        pygame.draw.rect(big_s, col, (x, y, 10, 10))
        pygame.draw.rect(big_s, OUT, (x + 3, y + 3, 4, 4))
    return big_s


# =====================================================================================
# logo
# =====================================================================================
LETTERS = {
    'N': [[(0, 6), (0, 0), (4, 6), (4, 0)]],
    'E': [[(4, 0), (0, 0), (0, 6), (4, 6)], [(0, 3), (3, 3)]],
    'O': [[(1, 0), (3, 0), (4, 1), (4, 5), (3, 6), (1, 6), (0, 5), (0, 1), (1, 0)]],
    'F': [[(4, 0), (0, 0), (0, 6)], [(0, 3), (3, 3)]],
    'R': [[(0, 6), (0, 0), (3, 0), (4, 1), (4, 2), (3, 3), (0, 3)], [(2, 3), (4, 6)]],
    'S': [[(4, 1), (3, 0), (1, 0), (0, 1), (0, 2), (1, 3), (3, 3), (4, 4), (4, 5), (3, 6), (1, 6), (0, 5)]],
    'T': [[(0, 0), (4, 0)], [(2, 0), (2, 6)]],
}


def _logo():
    W_, H_ = 720, 200
    s = S(W_, H_)
    g = S(W_, H_)
    rnd = random.Random(2412)
    ux, uy = 13, 16
    lw_ = 4 * ux
    gap = 16
    total = 9 * lw_ + 8 * gap + 26
    x = (W_ - total) // 2
    y0 = 44
    cyan, mag = (70, 235, 255), (255, 70, 215)
    strokes = []
    for ch in "NEON FROST":
        if ch == ' ':
            x += 26
            continue
        strokes.append((ch, x, cyan if len(strokes) < 4 else mag))
        x += lw_ + gap

    def draw(surf, col, w, dx=0, dy=0, shade=None):
        for ch, lx, base in strokes:
            cc = col if col else (shade(base) if shade else base)
            for poly in LETTERS[ch]:
                pts = [(lx + px_ * ux + dx, y0 + py * uy + dy) for px_, py in poly]
                for a, b in zip(pts, pts[1:]):
                    pygame.draw.line(surf, cc, a, b, w)
                for p in pts:
                    pygame.draw.circle(surf, cc, p, max(1, w // 2))
    draw(s, (10, 8, 22), 22, 3, 4)
    draw(s, (30, 26, 50), 18)
    draw(s, None, 14, shade=lambda b: drk(b, .45))
    draw(s, None, 9)
    draw(g, None, 9)
    draw(s, None, 3, -1, -1, shade=lambda b: mix(b, (255, 255, 255), .75))
    draw(g, None, 3, -1, -1, shade=lambda b: mix(b, (255, 255, 255), .75))
    pygame.draw.line(s, (30, 26, 50), (60, 166), (660, 166), 8)
    for surf in (s, g):
        pygame.draw.line(surf, mag, (62, 166), (350, 166), 4)
        pygame.draw.line(surf, cyan, (370, 166), (658, 166), 4)
    pygame.draw.line(s, (255, 230, 250), (62, 165), (350, 165), 1)
    pygame.draw.line(s, (230, 255, 255), (370, 165), (658, 165), 1)
    # frost: snow caps and icicles
    tmp = S(W_, H_)
    draw(tmp, (255, 255, 255), 14)
    m = pygame.mask.from_surface(tmp, 1)
    ice, ice2 = (236, 246, 255), (170, 214, 250)
    tops, bots = {}, {}
    for xx in range(W_):
        for yy in range(H_):
            if m.get_at((xx, yy)):
                tops[xx] = yy
                break
        for yy in range(H_ - 1, 0, -1):
            if m.get_at((xx, yy)):
                bots[xx] = yy
                break
    hgt = 3
    for xx in sorted(tops):
        hgt = max(2, min(6, hgt + rnd.choice((-1, 0, 0, 1))))
        yy = tops[xx]
        s.fill(ice, (xx, yy - hgt + 2, 1, hgt))
        s.fill(ice2, (xx, yy + 2, 1, 1))
        g.fill((0, 0, 0, 0), (xx, yy - hgt + 2, 1, hgt + 1))
    for xx in range(60, 660):
        if rnd.random() < .8:
            s.fill(ice, (xx, 161, 1, rnd.choice((1, 2, 2))))
    xx = 40
    while xx < W_ - 40:
        xx += rnd.randint(5, 14)
        if xx in bots and bots[xx] > 120:
            ln = rnd.randint(5, 14)
            yb = bots[xx] - 1
            pygame.draw.polygon(s, ice2, [(xx - 2, yb), (xx + 2, yb), (xx, yb + ln)])
            pygame.draw.line(s, ice, (xx - 1, yb), (xx, yb + ln - 3))
        if 62 < xx < 658 and rnd.random() < .6:
            ln = rnd.randint(5, 22)
            pygame.draw.polygon(s, ice2, [(xx - 2, 169), (xx + 2, 169), (xx, 169 + ln)])
            pygame.draw.line(s, ice, (xx - 1, 169), (xx, 169 + ln - 3))
    m2 = pygame.mask.from_surface(s, 1)
    for _ in range(30):
        fx, fy_ = rnd.randint(8, W_ - 9), rnd.randint(6, H_ - 8)
        if m2.get_at((fx, fy_)):
            continue
        r = rnd.choice((1, 2, 2, 3, 4))
        cc = rnd.choice((ice, ice2, (200, 240, 255)))
        pygame.draw.line(s, cc, (fx - r, fy_), (fx + r, fy_))
        pygame.draw.line(s, cc, (fx, fy_ - r), (fx, fy_ + r))
        if r >= 3:
            pygame.draw.line(s, cc, (fx - r + 1, fy_ - r + 1), (fx + r - 1, fy_ + r - 1))
            pygame.draw.line(s, cc, (fx - r + 1, fy_ + r - 1), (fx + r - 1, fy_ - r + 1))
    return s, g


# =====================================================================================
# public API
# =====================================================================================
CLASS_COLOR = {
    'runner': (60, 220, 255), 'hacker': (200, 80, 255), 'tank': (255, 150, 40), 'medic': (70, 235, 170),
    'ghost': (120, 140, 255), 'pyro': (255, 210, 50), 'santa': (255, 60, 70),
}
HEAD_TOP = {}
SIZES = {'krampus': (112, 128), 'nikolaus': (128, 144)}
ROBOTS = ('drone', 'elfbot', 'krampus', 'nikolaus')
CIVILIAN_VARIANTS = len(CIV_SPECS)

_chars = {}
_glows = {}
_whites = {}
_heroes = {}
_hero_glows = {}
_hero_corpses = {}
_civs = {}
_corpses = {}
_weapons_c = {}
_weapon_glow = {}
_icons_c = {}
_markers_c = {}
_portraits = {}
_misc = {}
_ready = False


def _placeholder(w=56, h=64):
    key = ('ph', w, h)
    if key not in _misc:
        s = S(w, h)
        pygame.draw.rect(s, (255, 0, 255), (w // 4, h // 4, max(1, w // 2), max(1, h // 2)))
        pygame.draw.rect(s, OUT, (w // 4, h // 4, max(1, w // 2), max(1, h // 2)), 1)
        _misc[key] = s
    return _misc[key]


def _gen_char(name, facing, frame):
    if name == 'drone':
        return _drone(facing, frame)
    if name == 'reindeer':
        return _reindeer(facing, frame)
    if name == 'krampus':
        return _krampus(facing, frame)
    if name == 'nikolaus':
        return _nikolaus(facing, frame)
    s, g, k = _humanoid(SPECS[name], facing, frame)
    if facing == 'down' and frame == 0:
        HEAD_TOP[name] = (k.cx, k.hy)
    return s, g


def _corpse_humanoid(src, seed):
    rnd = random.Random(seed)
    rot = pygame.transform.rotate(src, 90)
    rot.fill((200, 200, 214, 255), special_flags=pygame.BLEND_RGBA_MULT)
    sz = max(src.get_size())
    out = S(sz, sz)
    pygame.draw.ellipse(out, (120, 12, 28, 220), (int(sz * .18), int(sz * .44), int(sz * .6), int(sz * .3)))
    pygame.draw.ellipse(out, (160, 20, 36, 230), (int(sz * .26), int(sz * .5), int(sz * .36), int(sz * .16)))
    for _ in range(6):
        out.fill((120, 12, 28, 220), (rnd.randint(6, sz - 8), rnd.randint(sz // 2 - 6, sz - 14), 2, 2))
    out.blit(rot, ((sz - rot.get_width()) // 2, (sz - rot.get_height()) // 2 + 4))
    return out


def _make_corpse(name):
    w, h = char_size(name)
    rnd = random.Random(sum(map(ord, name)))
    if name in ROBOTS:
        src = _chars[(name, 'down', 0)]
        out = S(w, h)
        cx, cy = w // 2, h // 2
        pygame.draw.ellipse(out, (20, 18, 26, 150), (int(w * .1), int(h * .42), int(w * .8), int(h * .36)))
        bs = 8 if w <= 56 else 16
        tiles = []
        for ty in range(0, h - bs + 1, bs):
            for tx in range(0, w - bs + 1, bs):
                sub = src.subsurface(pygame.Rect(tx, ty, bs, bs))
                if pygame.mask.from_surface(sub).count() > bs * bs * .35:
                    tiles.append(sub)
        rnd.shuffle(tiles)
        tmp = S(w, h)
        for t in tiles:
            a = rnd.random() * 6.283
            d = rnd.random() ** .7
            x = cx + math.cos(a) * d * w * .34 - bs // 2
            y = cy + h * .08 + math.sin(a) * d * h * .14 - bs // 2
            tmp.blit(pygame.transform.rotate(t, rnd.choice((0, 90, 180, 270))), (int(x), int(y)))
        tmp.fill((170, 170, 180, 255), special_flags=pygame.BLEND_RGBA_MULT)
        out.blit(_outline(tmp), (0, 0))
        for _ in range(5):
            x, y = cx + rnd.randint(-w // 4, w // 4), cy + rnd.randint(-2, h // 6)
            out.fill((255, 200, 80), (x, y, 2, 1))
            out.fill((255, 250, 200), (x + 1, y - 1, 1, 1))
        return out
    if name == 'reindeer':
        src = pygame.transform.flip(_chars[(name, 'right', 0)], False, True)
        out = S(w, h)
        pygame.draw.ellipse(out, (20, 18, 26, 120), (6, 30, 44, 22))
        out.blit(src, (0, 6))
        return out
    return _corpse_humanoid(_chars[(name, 'down', 0)], sum(map(ord, name)))


def init():
    """generate and cache all art. deterministic, needs only pygame.init()."""
    global _ready, _weapons_c, _weapon_glow, _icons_c, _markers_c
    if _ready:
        return
    # the two brothers in every class outfit
    for bro in BROTHERS:
        for cls in const.PLAYER_CLASSES:
            sp = _hero_spec(bro, cls)
            for facing in const.FACINGS:
                for frame in range(4):
                    try:
                        s, g, k = _humanoid(sp, facing, frame)
                        if facing == 'down' and frame == 0:
                            HEAD_TOP['hero_' + bro] = (k.cx, k.hy - (3 if bro == 'small' else 1))
                            if bro == 'big':
                                HEAD_TOP[cls] = HEAD_TOP['hero_big']
                    except Exception:
                        s, g = _placeholder(), None
                    _heroes[(bro, cls, facing, frame)] = s
                    _hero_glows[(bro, cls, facing, frame)] = g
                    if bro == 'big':
                        _chars[(cls, facing, frame)] = s
                        _glows[(cls, facing, frame)] = g
    HEAD_TOP.setdefault('hero_big', (28, 9))
    HEAD_TOP.setdefault('hero_small', (28, 11))
    for name in const.NPC_KINDS:
        for facing in const.FACINGS:
            for frame in range(4):
                try:
                    s, g = _gen_char(name, facing, frame)
                except Exception:      # never let art crash the game
                    s, g = _placeholder(*SIZES.get(name, (56, 64))), None
                _chars[(name, facing, frame)] = s
                _glows[(name, facing, frame)] = g
    for name in const.PLAYER_CLASSES + const.NPC_KINDS:
        HEAD_TOP.setdefault(name, (SIZES.get(name, (56, 64))[0] // 2, 12))
    HEAD_TOP['drone'] = (28, 12)
    HEAD_TOP['reindeer'] = (28, 16)
    HEAD_TOP['krampus'] = (56, 16)
    HEAD_TOP['nikolaus'] = (64, 6)
    for i, sp in enumerate(CIV_SPECS):
        for facing in const.FACINGS:
            for frame in range(4):
                if i == 0:
                    _civs[(i, facing, frame)] = _chars[('civilian', facing, frame)]
                else:
                    _civs[(i, facing, frame)] = _humanoid(sp, facing, frame)[0]
    _weapons_c, _weapon_glow = _weapons()
    _icons_c = _icons(_weapons_c)
    _markers_c = _markers()
    for bro in BROTHERS:
        for cls in const.PLAYER_CLASSES:
            try:
                _portraits[(bro, cls)] = _portrait(bro, cls)
            except Exception:
                _portraits[(bro, cls)] = _placeholder(128, 128)
    _misc['hat'] = _hat_santa()
    try:
        _misc['logo'], _misc['logo_glow'] = _logo()
    except Exception:
        _misc['logo'], _misc['logo_glow'] = S(720, 200), S(720, 200)
    for name in const.NPC_KINDS:
        try:
            _corpses[name] = _make_corpse(name)
        except Exception:
            _corpses[name] = _placeholder(*char_size(name))
    for bro in BROTHERS:
        for cls in const.PLAYER_CLASSES:
            _hero_corpses[(bro, cls)] = _corpse_humanoid(_heroes[(bro, cls, 'down', 0)], sum(map(ord, cls)))
            if bro == 'big':
                _corpses[cls] = _hero_corpses[(bro, cls)]
    _ready = True


def _key(name, facing, frame):
    if facing not in const.FACINGS:
        facing = 'down'
    return (name, facing, int(frame) % 4)


def _white_of(key, s):
    if key not in _whites:
        _whites[key] = pygame.mask.from_surface(s, 1).to_surface(S(*s.get_size()), setcolor=(255, 255, 255, 255),
                                                               unsetcolor=(0, 0, 0, 0))
    return _whites[key]


def char(name, facing='down', frame=0):
    if not _ready:
        init()
    return _chars.get(_key(name, facing, frame)) or _placeholder(*char_size(name))


def char_size(name):
    return SIZES.get(name, (56, 64))


def char_glow(name, facing='down', frame=0):
    if not _ready:
        init()
    return _glows.get(_key(name, facing, frame))


def char_white(name, facing='down', frame=0):
    k = _key(name, facing, frame)
    return _white_of(k, char(*k))


def corpse(name):
    if not _ready:
        init()
    return _corpses.get(name) or _placeholder()


def _hkey(brother, class_name, facing, frame):
    if brother not in BROTHERS:
        brother = 'big'
    if class_name not in const.PLAYER_CLASSES:
        class_name = 'runner'
    if facing not in const.FACINGS:
        facing = 'down'
    return (brother, class_name, facing, int(frame) % 4)


def hero(brother, class_name, facing='down', frame=0):
    """brother: 'big' (older, light skin, short dark hair) or 'small' (younger, curls)."""
    if not _ready:
        init()
    return _heroes.get(_hkey(brother, class_name, facing, frame)) or _placeholder()


def hero_glow(brother, class_name, facing='down', frame=0):
    if not _ready:
        init()
    return _hero_glows.get(_hkey(brother, class_name, facing, frame))


def hero_white(brother, class_name, facing='down', frame=0):
    k = _hkey(brother, class_name, facing, frame)
    return _white_of(('hero',) + k, hero(*k))


def hero_corpse(brother, class_name):
    if not _ready:
        init()
    k = _hkey(brother, class_name, 'down', 0)
    return _hero_corpses.get(k[:2]) or _placeholder(64, 64)


def hero_portrait(brother, class_name):
    if not _ready:
        init()
    k = _hkey(brother, class_name, 'down', 0)
    return _portraits.get(k[:2]) or _placeholder(128, 128)


def portrait(class_name):
    return hero_portrait('big', class_name)


def civilian_variant(i, facing='down', frame=0):
    if not _ready:
        init()
    if facing not in const.FACINGS:
        facing = 'down'
    return _civs[(int(i) % len(CIV_SPECS), facing, int(frame) % 4)]


def hat_santa():
    if not _ready:
        init()
    return _misc['hat']


def weapon(name):
    if not _ready:
        init()
    return _weapons_c.get(name) or _placeholder(20, 12)


def weapon_glow(name):
    if not _ready:
        init()
    return _weapon_glow.get(name)


def icon(name):
    if not _ready:
        init()
    return _icons_c.get(name) or _placeholder(28, 28)


def logo():
    if not _ready:
        init()
    return _misc['logo']


def logo_glow():
    if not _ready:
        init()
    return _misc['logo_glow']


def marker(name):
    if not _ready:
        init()
    return _markers_c.get(name) or _placeholder(24, 24)


# ---------------------------------------------------------------- round 2, area C: extra NPC kinds (generated by init())
def _x_zombie(c, k):
    if k.f != 'up':
        c.rect(k.cx - 5, k.ty + 3, 3, 4, (120, 20, 30))
        c.rect(k.cx + 2, k.ty + 9, 4, 3, (120, 20, 30))
        c.em(k.cx - 3, k.hy + 5, 2, 1, (190, 255, 120))
        c.em(k.cx + 2, k.hy + 5, 2, 1, (190, 255, 120))
    c.rect(k.cx - 6, k.ty + 12, 2, 3, (70, 110, 80))


def _x_cross(c, k):
    if k.f == 'down':
        c.rect(k.cx - 1, k.ty + 3, 2, 6, (230, 40, 50))
        c.rect(k.cx - 3, k.ty + 5, 6, 2, (230, 40, 50))
    c.rect(k.cx - 7, k.ty + 10, 14, 1, (230, 232, 240))


def _x_stripes(c, k):
    c.em(k.cx - 7, k.ty + 9, 14, 1, (255, 230, 90))
    c.em(k.cx - 7, k.ty + 13, 14, 1, (255, 230, 90))


def _x_apron(c, k):
    if k.f == 'down':
        c.rect(k.cx - 4, k.ty + 5, 8, 10, (236, 236, 240))
        c.rect(k.cx - 1, k.ty + 2, 2, 3, (236, 236, 240))


def _x_dj(c, k):
    if k.f != 'up':
        c.em(k.cx - 8, k.hy + 3, 2, 5, (255, 60, 200))
        c.em(k.cx + 6, k.hy + 3, 2, 5, (255, 60, 200))
    c.em(k.cx - 6, k.ty + 8, 12, 1, (60, 230, 255))


try:
    SPECS.update({
        'zombie': dict(top=(150, 190, 180), top2=(110, 150, 140), legs=(96, 120, 116), boots=(70, 84, 80),
                       hair=(60, 80, 70), hairstyle='short', skin=(132, 176, 128), glove=(132, 176, 128), extra=_x_zombie),
        'swat': dict(top=(30, 34, 48), legs=(26, 28, 40), boots=(16, 16, 22), bulk=2, armor=(40, 46, 70), hat='fullhelm',
                     hatc=(26, 30, 44), face=('visor',), visc=(90, 170, 255), belt=(16, 16, 22), glove=(16, 16, 22),
                     extra=_x_cop),
        'sani': dict(top=(240, 120, 40), top2=(236, 236, 240), legs=(230, 232, 240), boots=(60, 60, 70), hat='cap',
                     hatc=(240, 120, 40), hair=(90, 50, 30), skin=SKINS[3], glove=(120, 190, 230), extra=_x_cross),
        'fireman': dict(top=(60, 56, 70), legs=(52, 50, 62), boots=(24, 24, 30), bulk=2, hat='helmet', hatc=(230, 60, 40),
                        face=('moustache',), hair=(60, 40, 30), skin=SKINS[0], glove=(230, 200, 60), belt=(230, 200, 60),
                        extra=_x_stripes),
        'barkeeper': dict(top=(40, 40, 52), legs=(30, 30, 40), boots=(20, 20, 26), bulk=1, hair=(40, 30, 30),
                          hairstyle='short', face=('moustache',), skin=SKINS[2], extra=_x_apron),
        'bouncer': dict(top=(24, 24, 30), legs=(28, 28, 36), boots=(14, 14, 18), bulk=3, hair=(30, 24, 24),
                        hairstyle='short', face=('shades',), skin=SKINS[4], glove=(24, 24, 30), belt=(90, 90, 100)),
        'dj': dict(top=(150, 60, 220), top2=(60, 230, 255), legs=(40, 40, 60), boots=(240, 240, 250), hat='hood',
                   hatc=(150, 60, 220), face=('shades',), skin=SKINS[5], extra=_x_dj),
        'fixer': dict(top=(120, 30, 60), legs=(30, 30, 40), boots=(20, 20, 26), coat=7, hair=(240, 80, 160),
                      hairstyle='short', face=('shades',), skin=SKINS[3], glove=(20, 20, 26)),
        'merc': dict(top=(84, 96, 70), legs=(64, 72, 56), boots=(30, 30, 30), bulk=1, armor=(60, 70, 50), hat='cap',
                     hatc=(60, 70, 50), face=('headband',), hair=(200, 60, 40), skin=SKINS[1], belt=(30, 30, 30),
                     glove=(30, 30, 30), back=('katana', (255, 190, 60))),
        'streetdoc': dict(top=(70, 150, 140), top2=(236, 238, 244), legs=(50, 60, 70), boots=(30, 34, 40), coat=8,
                          hair=(200, 200, 210), face=('glasses',), skin=SKINS[2], glove=(120, 230, 200), extra=_x_cross),
        'dealer': dict(top=(90, 70, 50), legs=(50, 44, 40), boots=(30, 24, 20), coat=9, bulk=1, hat='cap', hatc=(50, 44, 40),
                       face=('stubble',), hair=(40, 30, 26), skin=SKINS[0], glove=(30, 24, 20), belt=(200, 170, 60)),
        'drunk_santa': dict(top=(200, 40, 46), top2=(240, 240, 244), legs=(180, 36, 42), boots=(24, 20, 20), bulk=3,
                            face=('beard',), beardc=(240, 240, 244), skin=SKINS[0], belt=(24, 20, 20), glove=(240, 240, 244)),
    })
except Exception as _e:      # never let art definitions break the import
    print('extra npc specs failed:', _e)


# ---------------------------------------------------------------- round 3, area E: new kinds as tinted copies of existing sprites
_ALIASES_E = {'armorer': ('dealer', (150, 195, 255)), 'maxtac': ('swat', (255, 90, 90)), 'terminator': ('swat', (150, 170, 210))}
_init_before_e = init


def init():
    _init_before_e()
    try:
        for new, (src, tint) in _ALIASES_E.items():
            for (name, facing, frame), surf in list(_chars.items()):
                if name == src and (new, facing, frame) not in _chars:
                    t = surf.copy()
                    t.fill((tint[0], tint[1], tint[2], 255), special_flags=pygame.BLEND_RGBA_MULT)
                    _chars[(new, facing, frame)] = t
            if src in _corpses:
                _corpses.setdefault(new, _corpses[src])
            if src in HEAD_TOP:
                HEAD_TOP.setdefault(new, HEAD_TOP[src])
    except Exception as _e2:
        print('alias sprites failed:', _e2)
