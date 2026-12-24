"""Synthetic test scene for fx.py - renders ~120 frames, prints ms/frame, saves previews."""
import math
import sys
import time

import pygame

import fx
from const import W, H

pygame.init()
r = fx.create(fullscreen=False, vsync=False)
print("renderer:", type(r).__name__, "| gl:", r.is_gl, "| window:", r.window_size, "| gpu:", getattr(r, "gpu", "?"))
suffix = "" if r.is_gl else "_soft"

# ---------------------------------------------------------------- scene
frame = pygame.Surface((W, H))
for y in range(0, H, 24):
    for x in range(0, W + 48, 48):
        ox = 24 if (y // 24) % 2 else 0
        c = 150 + ((x * 7 + y * 13) % 40)
        pygame.draw.rect(frame, (c, c - 10, c - 20), (x - ox, y, 46, 22))
pygame.draw.rect(frame, (235, 240, 250), (40, 300, 200, 150))    # snow patch
pygame.draw.rect(frame, (255, 0, 0), (0, 0, 120, 80))            # RED top-left
pygame.draw.rect(frame, (0, 0, 255), (W - 120, H - 80, 120, 80))  # BLUE bottom-right
pygame.draw.rect(frame, (0, 255, 0), (W - 120, 0, 120, 80))       # GREEN top-right

occ = pygame.Surface((W // 4, H // 4), 0, 24)
occ.fill((0, 0, 0))
walls = [(300, 200, 96, 96), (560, 420, 192, 48), (900, 180, 48, 240), (160, 480, 144, 48), (1000, 540, 96, 96)]
for wr in walls:
    pygame.draw.rect(frame, (120, 124, 135), wr)
    pygame.draw.rect(frame, (170, 175, 190), wr, 3)
    pygame.draw.rect(occ, (255, 255, 255), (wr[0] // 4, wr[1] // 4, wr[2] // 4, wr[3] // 4))

glow = pygame.Surface((W, H))
glow.fill((0, 0, 0))
pygame.draw.line(glow, (255, 40, 200), (420, 120), (760, 120), 4)
pygame.draw.line(glow, (40, 255, 240), (120, 620), (480, 660), 3)
pygame.draw.circle(glow, (255, 200, 60), (820, 600), 8)
pygame.draw.rect(glow, (60, 120, 255), (905, 185, 38, 6))

ui = pygame.Surface((W, H), pygame.SRCALPHA)
font = pygame.font.Font(None, 36)
ui.blit(font.render("NEON FROST  fx test  HP 100  AMMO 24/96", True, (255, 255, 255)), (140, 20))
pygame.draw.rect(ui, (0, 0, 0, 140), (20, H - 60, 300, 40), border_radius=6)
pygame.draw.rect(ui, (80, 255, 120, 255), (26, H - 54, 200, 28), border_radius=4)
small = pygame.font.Font(None, 20)
ui.blit(small.render("crisp small text 0123456789", True, (255, 240, 120)), (340, H - 48))


def lights_at(t):
    return [
        (220 + math.sin(t) * 40, 260, 320, (255, 180, 120), 1.2, -1),
        (700, 330, 300, (80, 200, 255), 1.3, -1),
        (1100, 300, 280, (255, 60, 180), 1.2, -1),
        (420, 600, 260, (120, 255, 140), 1.0, 0),      # view 0 only (left half in split mode)
        (860, 620, 260, (255, 220, 100), 1.1, 1),      # view 1 only (right half in split mode)
        (348, 248, 200, (255, 255, 255), 0.8, -1),     # lamp INSIDE a wall block
    ]


def run(n, shot, **kw):
    t0 = time.perf_counter()
    for i in range(n):
        for e in pygame.event.get():
            if e.type == pygame.QUIT:
                return 0.0
        t = i / 60.0
        r.render(frame, glow, ui, occ, lights_at(t), time=t + 3.0, **kw)
    if r.is_gl:
        r.ctx.finish()
    ms = (time.perf_counter() - t0) * 1000.0 / n
    r.screenshot(shot)
    return ms


n = 120 if r.is_gl else 30
ms1 = run(n, "_preview_fx%s.png" % suffix)
ms2 = run(n // 3, "_preview_fx%s_split.png" % suffix, split_x=640, hurt=0.6)
ms3 = run(n // 3, "_preview_fx%s_rain.png" % suffix, snow=0.0, rain=0.9, storm=0.8, wind=0.5, fog=0.3,
          ambient=(0.24, 0.27, 0.38), future_unknown_kwarg=1)
ms4 = run(n // 3, "_preview_fx%s_sun.png" % suffix, snow=0.3, sun=1.0, clouds=0.7, wind=0.2,
          ambient=(0.62, 0.60, 0.58))
print("avg ms/frame normal: %.2f  split: %.2f  rain+storm: %.2f  sun+clouds: %.2f" % (ms1, ms2, ms3, ms4))
if "--extra" in sys.argv:
    run(5, "_preview_fx%s_menu.png" % suffix, lighting=False)
    run(20, "_preview_fx%s_blizzard.png" % suffix, snow=1.0, storm=1.0, wind=0.6, fog=0.4)
    r.toggle_fullscreen()
    run(20, "_preview_fx%s_fs.png" % suffix)
    ws = r.window_size
    print("fullscreen window:", ws, "center ->", r.to_internal((ws[0] / 2, ws[1] / 2)))
    r.toggle_fullscreen()
    run(5, "_preview_fx%s_menu2.png" % suffix, lighting=False)
    print("back to window:", r.window_size)
print("to_internal((640,360)) =", r.to_internal((640, 360)))
pygame.quit()
