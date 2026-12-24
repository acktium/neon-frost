"""Integration test of main.py's state machine with a scripted input manager (real window, ~25 s)."""
import sys, time
sys.argv += ['--window']
import pygame, inputs, main as M

SHOT = set()

class Scripted(inputs.InputManager):
    def __init__(self, to_internal=None):
        super().__init__(to_internal)
        self.n = 0
        self.t0 = time.time()
    @property
    def devices(self):
        return ['kb', 'pad0']
    def update(self, events, dt):
        self.n += 1
        el = time.time() - self.t0
        for mark in (14, 22, 29):
            if el > mark and mark not in SHOT:
                SHOT.add(mark)
                pygame.event.post(pygame.event.Event(pygame.KEYDOWN, key=pygame.K_F12, mod=0))
        for d in ('kb', 'pad0'):
            s = inputs.PlayerInput()
            if self.n % 20 == (0 if d == 'kb' else 10):
                s.confirm_p = s.interact_p = s.any_p = True
            if d == 'kb':
                s.mouse = (700, 300)
                s.mx = 1 if (self.n // 60) % 2 else -1
            s.fire = self.n % 3 == 0
            self.state[d] = s
        if el > float(sys.argv[1] if len(sys.argv) > 1 and sys.argv[1][0].isdigit() else 22):
            pygame.event.post(pygame.event.Event(pygame.QUIT))
    def rumble(self, *a, **k):
        pass
inputs.InputManager = Scripted

# shortcut: make the first floor finish quickly to exercise rest screen + next floor
import game as G
orig_update = G.Game.update
def fast_update(self, dt):
    import os
    end = os.environ.get('NF_END')
    if end == 'victory' and self.time > 1.0:
        self.floor = 10
    if end == 'gameover' and self.time > 2.0:
        self.continues = 0
        for p in self.players:
            p.downed = True
        return orig_update(self, dt)
    if self.time > 3.0 and not self.exit_open:
        for m in self.missions:
            self.complete(m)
    if self.exit_open:
        for p in self.players:
            p.x, p.y = self.exit[0] + 4 * p.idx, self.exit[1]
    return orig_update(self, dt)
G.Game.update = fast_update
M.main()
print('FLOW OK')
