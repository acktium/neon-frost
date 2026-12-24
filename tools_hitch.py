import os, sys, time
os.environ['SDL_VIDEODRIVER'] = 'dummy'
import pygame, const as C
import audio
audio.pre_init(); pygame.init(); pygame.display.set_mode((64, 64))
import gfx; gfx.init()
audio.init()
import inputs, ui
from game import Game
class M:
    devices = ['kb']
    def get(self, d): return inputs.NEUTRAL
    def rumble(self, *a): pass
g = Game([{'dev': 'kb', 'brother': 'big', 'cls': 'tank'}, {'dev': 'pad9', 'brother': 'small', 'cls': 'hacker'}], M(), 5)
frame = pygame.Surface((C.W, C.H)); glow = pygame.Surface((C.W, C.H)); uis = pygame.Surface((C.W, C.H), pygame.SRCALPHA); occ = pygame.Surface((320, 180))
worst = []
for i in range(400):
    t0 = time.perf_counter()
    if i == 100:
        p = g.players[0]
        # find a wall near the player
        import world
        for r in range(1, 12):
            tx, ty = int(p.x // 48) + r, int(p.y // 48)
            if g.world.tile(tx, ty) == C.T_WALL:
                g.explode(tx * 48, ty * 48 + 24, 120, 80, p); break
        g.float_text(p.x, p.y, '123!', (255, 255, 0), 15)
    if i == 150:
        q = g.players[1]
        q.x, q.y = g.world.free_spot_near(min(g.world.pw - 200, g.players[0].x + 1500), min(g.world.ph - 200, g.players[0].y + 700), q.r)
    g.update(1/60)
    t1 = time.perf_counter()
    kw = g.draw(frame, glow, uis, occ); ui.draw_hud(uis, g.hud(), i/60)
    t2 = time.perf_counter()
    worst.append((t2 - t0, i, t1 - t0, t2 - t1))
worst.sort(reverse=True)
for w in worst[:4]: print('frame %d total %.1f ms (update %.1f draw %.1f)' % (w[1], w[0]*1000, w[2]*1000, w[3]*1000))
