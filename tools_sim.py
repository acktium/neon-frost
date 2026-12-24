"""Headless smoke test: plays the game with random inputs across all floors and renders views. No window."""
import os
import sys
import random
import time
import math
os.environ['SDL_VIDEODRIVER'] = 'dummy'
os.environ['SDL_AUDIODRIVER'] = 'dummy'
import pygame
pygame.init()
pygame.display.set_mode((64, 64))
import const as C
import gfx
gfx.init()
import inputs
import game as G
import ui


class FakeMgr:
    def __init__(self):
        self.devices = ['kb', 'pad0']
        self.st = {d: inputs.PlayerInput() for d in self.devices}

    def get(self, dev):
        return self.st.get(dev, inputs.NEUTRAL)

    def menu(self):
        return inputs.PlayerInput()

    def label(self, dev):
        return dev

    def rumble(self, *a):
        pass

    def randomize(self, rng, g):
        for d in self.devices:
            s = inputs.PlayerInput()
            a = rng.random() * math.tau
            if rng.random() < 0.8:
                s.mx, s.my = math.cos(a), math.sin(a)
            s.has_aim = d != 'kb'
            s.ax, s.ay = math.cos(a * 3), math.sin(a * 3)
            if d == 'kb':
                s.mouse = (rng.randrange(1280), rng.randrange(720))
            s.fire = rng.random() < 0.6
            s.fire_p = rng.random() < 0.2
            s.melee = rng.random() < 0.3
            s.melee_p = rng.random() < 0.15
            s.dodge_p = rng.random() < 0.05
            s.interact = rng.random() < 0.7
            s.interact_p = rng.random() < 0.2
            s.ability_p = rng.random() < 0.08
            s.switch_p = rng.random() < 0.03
            s.item_p = rng.random() < 0.04
            s.item_next_p = rng.random() < 0.04
            s.map_p = rng.random() < 0.01
            self.st[d] = s


def run(seed, classes, floors, frames):
    rng = random.Random(seed)
    random.seed(seed)
    mgr = FakeMgr()
    cfg = [{'dev': 'kb', 'brother': 'big', 'cls': classes[0]}]
    if len(classes) > 1:
        cfg.append({'dev': 'pad0', 'brother': 'small', 'cls': classes[1]})
    g = G.Game(cfg, mgr, seed)
    frame = pygame.Surface((C.W, C.H))
    glow = pygame.Surface((C.W, C.H))
    uis = pygame.Surface((C.W, C.H), pygame.SRCALPHA)
    occ = pygame.Surface((C.W // 4, C.H // 4))
    tu = td = 0
    n = 0
    for fl in floors:
        if fl != g.floor:
            g.load_floor(fl)
        g.continues = 99
        # give random gear
        import data as D
        for p in g.players:
            p.guns = [p.new_gun(rng.choice(D.GUNS)), p.new_gun(rng.choice(D.GUNS))]
            p.melee = rng.choice(D.MELEES)
            for it in D.USABLE:
                p.add_item(it, 3)
            p.add_mod(g, rng.choice(list(D.MODS)))
        for i in range(frames):
            if i % 7 == 0:
                mgr.randomize(rng, g)
            if i % 400 == 200:      # teleport players near something interesting
                tg = rng.choice(g.npcs) if g.npcs and rng.random() < 0.7 else rng.choice(g.props)
                for k, p in enumerate(g.players):
                    if k == 0 or rng.random() < 0.5:
                        p.x, p.y = g.world.free_spot_near(tg.x + rng.uniform(-80, 80), tg.y + rng.uniform(-80, 80), p.r)
            if i == frames - 200:
                for m in g.missions:
                    g.complete(m)
                for p in g.players:
                    p.downed = False
                    p.hp = p.maxhp
                    p.x, p.y = g.exit[0] + 5, g.exit[1]
            t0 = time.perf_counter()
            res = g.update(1 / 60)
            t1 = time.perf_counter()
            frame.fill((0, 0, 0)); glow.fill((0, 0, 0)); uis.fill((0, 0, 0, 0))
            kw = g.draw(frame, glow, uis, occ)
            ui.draw_hud(uis, g.hud(), g.time)
            t2 = time.perf_counter()
            tu += t1 - t0
            td += t2 - t1
            n += 1
            pass
            if res in ('level_done', 'victory'):
                break
            if res == 'gameover':
                g.continues = 99
        g.offers()
        g.stats()
    return tu / n * 1000, td / n * 1000, g, (frame, glow, uis)


if __name__ == '__main__':
    quick = '--quick' in sys.argv
    combos = [(['tank', 'hacker'], 1), (['runner', 'medic'], 2), (['ghost', 'pyro'], 3), (['santa'], 4)]
    for classes, seed in combos[:1 if quick else 4]:
        u, d, g, layers = run(seed, classes, [1, 3] if quick else range(1, 11), 500 if quick else 1300)
        print(classes, 'update %.2f ms  draw %.2f ms' % (u, d))
    frame, glow, uis = layers
    out = frame.copy()
    out.blit(glow, (0, 0), special_flags=pygame.BLEND_RGB_ADD)
    out.blit(uis, (0, 0))
    pygame.image.save(out, '_preview_game.png')
    print('SIM OK')
