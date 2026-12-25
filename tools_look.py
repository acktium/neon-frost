"""Look at the real game without disturbing anyone: renders through the real GL pipeline in an OFF-SCREEN window that
never takes focus, no sound, and saves PNG stills. A bot plays both brothers (invulnerable).
usage:  python tools_look.py OUT.png [floor=1] [seed=1] [weather=schnee] [secs=3] [mode=walk|fight|apart|tree|still]
                             [hud=1] [cls=tank,hacker] [guns=flamer,tesla] [n=1] [gap=0.5] [zoom=1.3] [enemies=6]
                             [seat=big|small] [screen=dyn|split|never] [blend=fast|normal|soft] [splitzoom=0|1|2]
                             [cross=normal|big] [every=1] [mouse=x,y] [bro=big,small] [at=0.5]
  seat .. cross = the options of Pause > Optionen, only for this run (settings.json is never written);
  every=1 draws every frame (needed to see the split blend); mouse = mouse position of the keyboard player (crosshair);
  bro = which brother player 1 / player 2 is; at = second at which mode=apart separates the brothers (default: at once)
  mode: walk = bot walks to the objectives, fight = start next to an enemy group (or the boss) with reinforcements,
        apart = brothers at two different places (split-screen), tree = at the Christmas tree, still = nobody moves
  n > 1 writes OUT_0.png, OUT_1.png ... 'gap' seconds apart.   Look at the PNGs with the Read tool."""
import os, sys, math, random
os.environ['SDL_VIDEO_WINDOW_POS'] = '-4000,-4000'
os.environ['SDL_WINDOW_NO_ACTIVATION_WHEN_SHOWN'] = '1'
os.environ['SDL_AUDIODRIVER'] = 'dummy'
import pygame
import const as C


def main():
    out = sys.argv[1]
    a = dict(floor='1', seed='1', weather='', secs='3', mode='walk', hud='1', cls='tank,hacker', guns='', n='1', gap='0.5', zoom='', enemies='6',
             seat='', screen='', blend='', splitzoom='', cross='', every='0', mouse='', bro='big,small', at='')
    a.update(x.split('=', 1) for x in sys.argv[2:])
    pygame.init()
    try:                                            # options only for this run: never write the players' settings.json
        import settings
        settings.get('zoom')                        # load the real file first, then detach from it
        settings.PATH =os.path.join(os.environ.get('TEMP', '.'), 'neonfrost_look_settings.json')
        for k in ('seat', 'screen', 'blend', 'cross'):
            if a[k]:
                settings.set(k, a[k], save=False)
        if a['splitzoom']:
            settings.set('splitzoom', int(a['splitzoom']), save=False)
    except Exception as e:
        print('settings:', e)
    import fx
    R = fx.create(fullscreen=False, vsync=False)
    import gfx
    gfx.init()
    import ui, data as D, inputs, game as G, actors as A, present
    _sm = pygame.display.set_mode
    pygame.display.set_mode = lambda *q, **k: pygame.display.get_surface()      # tools_bot opens a dummy window on import
    try:
        import tools_bot as B
    finally:
        pygame.display.set_mode = _sm
        os.environ.pop('SDL_VIDEODRIVER', None)
    floor, seed = int(a['floor']), int(a['seed'])
    random.seed(seed * 7 + floor)
    mgr = B.FakeMgr()
    cls = a['cls'].split(',')
    bro = a['bro'].split(',')
    g = G.Game([{'dev': 'kb', 'brother': bro[0], 'cls': cls[0]}, {'dev': 'pad0', 'brother': bro[-1], 'cls': cls[-1]}], mgr, seed)
    if floor != 1:
        g.load_floor(floor)
    try:
        g.toasts.clear()
    except Exception:
        pass
    if a['zoom']:
        g.zoom = float(a['zoom'])
    if a['weather']:
        w = a['weather']
        g.weather.force(w)
        for k in g.weather.KEYS:
            g.weather.cur[k] = g.weather.STATES[w][k]
    for p, key in zip(g.players, [k for k in a['guns'].split(',') if k]):
        gun = p.new_gun(key)
        if gun.get('ammo') is not None:
            gun['ammo'] = 9999
        p.guns = [gun]
        p.gi = 0
    for p in g.players:
        p.maxhp = p.hp = 5000
    kai, milo = g.players[0], g.players[-1]
    mode = a['mode']

    def hostile(n):
        return (not getattr(n, 'dead', False)) and getattr(n, 'faction', '') in ('gang', 'corp', 'law', 'psycho')

    def put(p, x, y):
        p.x, p.y = g.world.free_spot_near(x, y, p.r)
    hs = [n for n in g.npcs if hostile(n)]
    cl = sorted(hs, key=lambda n: -sum(1 for o in hs if abs(o.x - n.x) < 320 and abs(o.y - n.y) < 320))
    rng = random.Random(seed)
    if mode in ('fight', 'apart'):
        tgt = g.boss if g.boss is not None else (cl[0] if cl else None)
        if tgt is not None:
            put(kai, tgt.x - 150, tgt.y + 60); put(milo, tgt.x - 110, tgt.y + 110)
            if g.boss is not None:
                g.boss.aggro = True
        far = max(cl, key=lambda n: math.hypot(n.x - kai.x, n.y - kai.y)) if (mode == 'apart' and cl) else None
        if far is not None and not a['at']:
            put(milo, far.x - 120, far.y + 70)
        kinds = [k for k in ('thug', 'gunner', 'guard') if k in D.NPCS]
        for _ in range(int(a['enemies']) if g.boss is None else 0):
            try:
                ang, d = rng.uniform(0, 6.283), rng.uniform(190, 340)
                x, y = g.world.free_spot_near(kai.x + math.cos(ang) * d, kai.y + math.sin(ang) * d * 0.6, 14)
                n = A.NPC(g, {'kind': rng.choice(kinds), 'x': x / C.TILE, 'y': y / C.TILE, 'behavior': 'wander'})
                g.npcs.append(n); n.alert(g, (kai.x, kai.y))
            except Exception as e:
                print('spawn:', e); break
    elif mode == 'tree' and getattr(g, 'tree', None) is not None:
        put(kai, g.tree.x - 70, g.tree.y + 70); put(milo, g.tree.x + 60, g.tree.y + 80)
    brains = [B.Brain(p, random.Random(seed * 31 + i)) for i, p in enumerate(g.players)]
    frame = pygame.Surface((C.W, C.H)); glow = pygame.Surface((C.W, C.H))
    uis = pygame.Surface((C.W, C.H), pygame.SRCALPHA); occ = pygame.Surface((C.W // 4, C.H // 4))
    n, gap = int(a['n']), float(a['gap'])
    marks = [int((float(a['secs']) + i * gap) * 60) for i in range(n)]
    goal = ('none', None, None)
    shot = 0
    every = a['every'] == '1'
    at_i = int(float(a['at']) * 60) if a['at'] else -1
    mouse = tuple(int(q) for q in a['mouse'].split(',')) if a['mouse'] else None
    for i in range(marks[-1] + 1):
        pygame.event.pump()
        if i == at_i and mode == 'apart' and far is not None:
            put(milo, far.x - 120, far.y + 70)
        if mode != 'still' and mode != 'tree':
            alive = [p for p in g.players if not p.downed]
            leader = alive[0] if alive else g.players[0]
            if i % 6 == 0:
                try:
                    goal = B.pick_goal(g, leader)
                except Exception:
                    pass
            for b in brains:
                try:
                    mgr.st[b.p.dev] = b.step(g, goal, leader if mode != 'apart' else b.p)
                except Exception:
                    pass
        if mouse is not None:
            try:
                mgr.st['kb'].mouse = mouse
            except Exception:
                pass
        r = g.update(1 / 60)
        for p in g.players:
            p.hp = p.maxhp
        draw = every or i in marks or i + 1 in marks or i % 20 == 0       # keep draw-side state (camera easing, p.sx) warm
        if draw:
            frame.fill((0, 0, 0)); glow.fill((0, 0, 0)); uis.fill((0, 0, 0, 0))
            lights, kw = present.draw_game(g, frame, glow, uis, occ, g.total_time, a['hud'] == '1', False)
            kw = dict(kw); kw.setdefault('time', g.total_time)
            R.render(frame, glow, uis, occ, lights, **kw)
        if i in marks:
            path = out if n == 1 else out.replace('.png', '_%d.png' % shot)
            R.screenshot(path)
            print('saved', path, 'floor', g.floor, 'game t=%.1f' % g.time, 'split', getattr(g, 'split', None))
            shot += 1
        if r in ('gameover', 'victory', 'level_done'):
            print('ended early:', r); break


if __name__ == '__main__':
    main()
