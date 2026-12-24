"""Scripted combat + split-screen screenshots in a real window."""
import sys, time, math
sys.argv += ['--window', '--demo']
import pygame, inputs, main as M
SHOT = set()
class Scripted(inputs.InputManager):
    def __init__(self, to_internal=None):
        super().__init__(to_internal); self.n = 0; self.t0 = time.time()
    def update(self, events, dt):
        self.n += 1
        el = time.time() - self.t0
        for mark in ():
            if el > mark and mark not in SHOT:
                SHOT.add(mark)
                pygame.event.post(pygame.event.Event(pygame.KEYDOWN, key=pygame.K_F12, mod=0))
        for d in ('kb', 'pad9'):
            s = inputs.PlayerInput()
            s.fire = True
            s.melee = d == 'pad9'
            s.ability_p = self.n % 90 == 30
            s.item_p = self.n % 120 == 60
            if d == 'kb':
                s.mouse = AIM[0]
            else:
                s.has_aim = False
            self.state[d] = s
    def rumble(self, *a, **k): pass
AIM = [(700, 300)]
inputs.InputManager = Scripted
import game as G
orig = G.Game.update
def upd(self, dt):
    if not hasattr(self, '_tp') and self.time > 1.2:
        self._tp = 1
        import os
        fl = int(os.environ.get('NF_FLOOR', '1'))
        if fl != self.floor:
            self.load_floor(fl)
        if os.environ.get('NF_WEATHER'):
            self.weather.force(os.environ['NF_WEATHER'])
            for k in self.weather.KEYS:
                self.weather.cur[k] = self.weather.STATES[self.weather.state][k]
        best = None
        for n in self.npcs:
            if n.kind in ('thug', 'gunner'):
                cnt = sum(1 for o in self.npcs if o.kind in ('thug', 'gunner', 'guard') and abs(o.x - n.x) < 300 and abs(o.y - n.y) < 300)
                if best is None or cnt > best[0]: best = (cnt, n)
        n = self.boss or (best[1] if best else self.npcs[0])
        for i, p in enumerate(self.players):
            p.x, p.y = self.world.free_spot_near(n.x - 130 + i * 30, n.y + 40 * i, p.r)
            p.guns = [p.new_gun('tesla' if i else 'flamer')]
            p.add_item('grenade', 5); p.item_sel = 'grenade'
            p.maxhp = p.hp = 900
        self._n = n
    if hasattr(self, '_n'):
        p = self.players[0]
        AIM[0] = (p.sx + (self._n.x - p.x), p.sy - 22 + (self._n.y - p.y))
    if False:
        self._sp = 1
        p = self.players[1]
        p.x, p.y = self.world.free_spot_near(min(self.world.pw - 200, self.players[0].x + 1500), min(self.world.ph - 200, self.players[0].y + 700), p.r)
    for mark in (2.6, 4.3):
        if self.total_time > mark and mark not in SHOT:
            SHOT.add(mark)
            pygame.event.post(pygame.event.Event(pygame.KEYDOWN, key=pygame.K_F12, mod=0))
    return orig(self, dt)
G.Game.update = upd
M.main()
