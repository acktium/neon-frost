import os, sys, time
sys.argv += ['--window']
import pygame, const as C
import audio
audio.pre_init(); pygame.init()
import fx
r = fx.create(fullscreen=False, vsync=False)
import gfx; gfx.init()
if '--audio' in sys.argv: audio.init()
import inputs, ui
from game import Game
mgr = inputs.InputManager(r.to_internal)
g = Game([{'dev': 'kb', 'brother': 'big', 'cls': 'tank'}, {'dev': 'pad9', 'brother': 'small', 'cls': 'hacker'}], mgr, 5)
frame = pygame.Surface((C.W, C.H)); glow = pygame.Surface((C.W, C.H)); uis = pygame.Surface((C.W, C.H), pygame.SRCALPHA); occ = pygame.Surface((320, 180))
T = [0, 0, 0, 0, 0]
N = 150
for i in range(N):
    ev = pygame.event.get(); mgr.update(ev, 1/60)
    t0 = time.perf_counter(); g.update(1/60)
    t1 = time.perf_counter(); frame.fill((0,0,0)); glow.fill((0,0,0)); uis.fill((0,0,0,0)); kw = g.draw(frame, glow, uis, occ); lights = kw.pop('lights')
    t2 = time.perf_counter(); ui.draw_hud(uis, g.hud(), i/60)
    t3 = time.perf_counter(); r.render(frame, glow, uis, occ, lights, **kw)
    t4 = time.perf_counter()
    if i > 20:
        for k, v in enumerate((t1-t0, t2-t1, t3-t2, t4-t3)): T[k] += v
print('update %.1f draw %.1f hud %.1f render %.1f ms' % tuple(x / (N-21) * 1000 for x in T[:4]), 'lights', len(lights))
