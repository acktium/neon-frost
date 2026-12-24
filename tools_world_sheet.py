"""Throwaway: contact sheet of all environment art -> _preview_world.png (+ optional crops)."""
import os
import sys
import time
import traceback

os.environ.setdefault('SDL_VIDEODRIVER', 'dummy')
import pygame

pygame.init()
from const import *
import sprites_world as sw

# strict pass: surface raw exceptions that init() would swallow into placeholders
errs = 0
for name, fn, args in ([('floor', sw._mk_floor, (t, v)) for t in FLOOR_TILES for v in range(sw._NVAR.get(t, 6))]
                       + [('top', sw._mk_top, (t, bool(c & 8), bool(c & 4), bool(c & 2), bool(c & 1))) for t in TALL_TILES for c in range(16)]
                       + [('face', sw._mk_face, (t, v)) for t in TALL_TILES for v in range(6)]):
    try:
        fn(*args)
    except Exception:
        errs += 1
        print('ERR', name, args)
        traceback.print_exc()
for kind, d in sw._PROP_DEF.items():
    for v in range(d[3]):
        try:
            P = sw._P(d[0], d[1], 1)
            d[2](P, v)
            sw._finish(P)
        except Exception:
            errs += 1
            print('ERR prop', kind, v)
            traceback.print_exc()
missing = [k for k in PROP_KINDS if k not in sw._PROP_DEF]
print('strict errors:', errs, 'missing props:', missing)

t0 = time.perf_counter()
sw.init()
print('init() %.3f s' % (time.perf_counter() - t0))

SW, SH = 1500, 1420
sheet = pygame.Surface((SW, SH), pygame.SRCALPHA)
sheet.fill((24, 22, 40, 255))
# floors
for i, t in enumerate(FLOOR_TILES):
    ox, oy = 4 + (i % 5) * 296, 4 + (i // 5) * 200
    for ty in range(4):
        for tx in range(6):
            sheet.blit(sw.floor(t, tx + i * 9, ty + i * 5), (ox + tx * 48, oy + ty * 48))
# wall mock-up
M = ["................",
     ".WWWGGWDWWLWWSS.",
     ".W............S.",
     ".W..WWW..G....S.",
     ".W..W.W..G..SSS.",
     ".WWWW.WDWW..S...",
     "................"]
ch = {'W': T_WALL, 'S': T_WALL_STEEL, 'G': T_WINDOW, 'D': T_DOOR, 'L': T_DOOR_LOCKED}
wx, wy = 4, 640


def tall(x, y):
    return 0 <= y < len(M) and 0 <= x < len(M[0]) and M[y][x] in ch


for y, row in enumerate(M):
    for x, c in enumerate(row):
        t = T_SIDEWALK if y < 3 else (T_STREET if x < 9 else T_SNOW)
        sheet.blit(sw.floor(t, x, y), (wx + x * 48, wy + y * 48))
for y, row in enumerate(M):
    for x, c in enumerate(row):
        if c in ch:
            t = ch[c]
            if not tall(x, y + 1):
                sheet.blit(sw.wall_face(t, x), (wx + x * 48, wy + y * 48 + 48 - WALL_H))
            sheet.blit(sw.wall_top(t, tall(x, y - 1), tall(x + 1, y), tall(x, y + 1), tall(x - 1, y)), (wx + x * 48, wy + y * 48 - WALL_H))
# all wall faces
for i, t in enumerate(TALL_TILES):
    for v in range(6):
        sheet.blit(sw._faces[t][v], (790 + v * 50, 640 + i * 34))
# decals
dx = 790
for nm, v in (('blood', 0), ('blood', 1), ('blood', 2), ('scorch', 0), ('oil', 0), ('snow_footprint', 0), ('shell', 0), ('glass_shards', 0), ('robot_parts', 0)):
    d = sw.decal(nm, v)
    pygame.draw.rect(sheet, (200, 210, 235), (dx, 830, d.get_width(), 50))
    pygame.draw.rect(sheet, (70, 72, 96), (dx, 880, d.get_width(), 50))
    sheet.blit(d, (dx, 832))
    sheet.blit(d, (dx, 882))
    dx += d.get_width() + 6
sheet.blit(sw.shadow(48, 18), (1100, 660))
sheet.blit(sw.shadow(80, 28), (1160, 660))
# props (+ glow strip + wrecks)
py0 = 990
for yy in range(py0, SH, 48):
    for xx in range(0, SW, 48):
        sheet.blit(sw.floor(T_SNOW if yy < py0 + 240 else T_STREET, xx // 48, yy // 48), (xx, yy))
x, base = 6, py0 + 116
rowi = 0
for kind in PROP_KINDS:
    for v in range(sw._PROP_DEF.get(kind, (0, 0, 0, 1))[3]):
        s = sw.prop(kind, v)
        if x + s.get_width() > SW - 4:
            x = 6
            rowi += 1
            base += 106 if rowi != 1 else 112
        sheet.blit(s, (x, base - s.get_height()))
        x += s.get_width() + 5
# glows + wrecks row
x = 6
base = SH - 6
pygame.draw.rect(sheet, (10, 10, 18), (0, SH - 106, SW, 106))
for kind in PROP_KINDS:
    g = sw.prop_glow(kind, 0)
    if g is not None and kind not in ('elevator', 'streetlamp'):
        if x + g.get_width() < 760:
            sheet.blit(g, (x, base - g.get_height()))
            x += g.get_width() + 4
x = 770
pygame.draw.rect(sheet, (200, 210, 235), (764, SH - 106, SW, 106))
for kind in sw._WRECKABLE + ('chair',):
    s = sw.prop_destroyed(kind, 0)
    sheet.blit(s, (x, base - s.get_height()))
    x += s.get_width() + 5

big = pygame.transform.scale(sheet, (SW * 2, SH * 2))
here = os.path.dirname(os.path.abspath(__file__))
pygame.image.save(big, os.path.join(here, '_preview_world.png'))
if len(sys.argv) > 1:  # crops for close inspection
    out = sys.argv[1]
    crops = {'floors_a': (0, 0, 890, 610), 'floors_b': (890, 0, 610, 610), 'floors_c': (0, 400, 900, 210),
             'walls': (0, 600, 1500, 380), 'props_a': (0, 980, 750, 440), 'props_b': (750, 980, 750, 440)}
    for nm, r in crops.items():
        pygame.image.save(big.subsurface((r[0] * 2, r[1] * 2, r[2] * 2, r[3] * 2)), os.path.join(out, 'crop_%s.png' % nm))
print('saved')
