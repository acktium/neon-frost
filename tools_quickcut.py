"""Quick trailer cut: record real bot gameplay off-screen, pick the most action-packed windows, cut to music/trailer.mp3.
usage: python tools_quickcut.py shoot [name ...] | edit | test"""
import os, sys, json, math, random, subprocess
os.environ['SDL_VIDEO_WINDOW_POS'] = '-4000,-4000'
os.environ['SDL_WINDOW_NO_ACTIVATION_WHEN_SHOWN'] = '1'
os.environ['SDL_AUDIODRIVER'] = 'dummy'
ROOT = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(ROOT, '.cache', 'quickcut')
os.makedirs(OUT, exist_ok=True)
FPS = 60
DT = 1 / 60

# name: floor, classes, seed, weather, guns, seconds, hud, mode
SCENES = {
    'walk':    dict(floor=1, cls=('tank', 'hacker'), seed=3, weather='schnee', guns=(None, None), secs=9, hud=False, mode='walk'),
    'walk2':   dict(floor=2, cls=('runner', 'medic'), seed=5, weather='bewoelkt', guns=(None, None), secs=7, hud=False, mode='walk'),
    'tree':    dict(floor=1, cls=('tank', 'hacker'), seed=3, weather='schnee', guns=(None, None), secs=6, hud=False, mode='tree'),
    'slum':    dict(floor=2, cls=('pyro', 'hacker'), seed=7, weather='schnee', guns=('flamer', 'tesla'), secs=12, hud=False, mode='fight'),
    'basar':   dict(floor=3, cls=('ghost', 'runner'), seed=4, weather='regen', guns=('shotgun', 'ricochet'), secs=12, hud=False, mode='fight'),
    'hafen':   dict(floor=5, cls=('tank', 'medic'), seed=9, weather='sturm', guns=('rocket', 'snowgun'), secs=12, hud=False, mode='fight'),
    'split':   dict(floor=4, cls=('runner', 'pyro'), seed=6, weather='sonne', guns=('smg', 'launcher'), secs=9, hud=True, mode='apart'),
    'konzern': dict(floor=8, cls=('tank', 'ghost'), seed=2, weather='klar', guns=('minigun', 'railgun'), secs=12, hud=False, mode='psycho'),
    'krampus': dict(floor=6, cls=('tank', 'pyro'), seed=1, weather='blizzard', guns=('minigun', 'rocket'), secs=11, hud=True, mode='fight'),
    'niko':    dict(floor=10, cls=('pyro', 'hacker'), seed=8, weather='schnee', guns=('giftgun', 'tesla'), secs=11, hud=True, mode='fight'),
    'logo':    dict(secs=5, mode='logo'),
}
KINDS = {'slum': ('thug', 'gunner'), 'basar': ('thug', 'gunner', 'cop'), 'hafen': ('gunner', 'guard', 'drone'),
         'konzern': ('guard', 'heavy', 'ninja', 'drone'), 'split': ('thug', 'gunner'), 'krampus': (), 'niko': ()}
ZOOM = {'slum': 1.5, 'basar': 1.5, 'hafen': 1.45, 'konzern': 1.45, 'walk': 1.3, 'walk2': 1.3, 'tree': 1.45}


def reinforce(g, name, count, rmin, rmax, rng, who=None):
    import actors as A
    kinds = KINDS.get(name) or ()
    if not kinds:
        return
    ps = [who] if who is not None else g.players
    cx = sum(p.x for p in ps) / len(ps); cy = sum(p.y for p in ps) / len(ps)
    for _ in range(count):
        try:
            a = rng.uniform(0, 6.283); d = rng.uniform(rmin, rmax)
            x, y = g.world.free_spot_near(cx + math.cos(a) * d, cy + math.sin(a) * d * 0.62, 14)
            n = A.NPC(g, {'kind': rng.choice(kinds), 'x': x / C.TILE, 'y': y / C.TILE, 'behavior': 'wander'})
            if rng.random() < 0.3:
                n.add_affix(rng.choice(list(D.AFFIXES)))
            g.npcs.append(n)
            n.alert(g, (cx, cy))
        except Exception as e:
            print('reinforce:', e)
            return



def setup_gl():
    global pygame, C, R, G, B, D, ui, frame, glow, uis, occ
    import pygame, const as C
    pygame.init()
    import fx
    R = fx.create(fullscreen=False, vsync=False)
    assert R.is_gl and tuple(R.window_size) == (C.W, C.H), (R.is_gl, R.window_size)
    import gfx
    gfx.init()
    import ui, data as D, game as G
    _sm = pygame.display.set_mode
    pygame.display.set_mode = lambda *a, **k: pygame.display.get_surface()   # tools_bot opens a dummy window on import
    try:
        import tools_bot as B
    finally:
        pygame.display.set_mode = _sm
        os.environ.pop('SDL_VIDEODRIVER', None)
    try:
        ui.preload()
    except Exception:
        pass
    frame = pygame.Surface((C.W, C.H)); glow = pygame.Surface((C.W, C.H))
    uis = pygame.Surface((C.W, C.H), pygame.SRCALPHA); occ = pygame.Surface((320, 180))


def ff_open(path):
    return subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', '%dx%d' % (C.W, C.H),
                             '-r', str(FPS), '-i', '-', '-vf', 'vflip', '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '15',
                             '-pix_fmt', 'yuv420p', '-g', '20', path], stdin=subprocess.PIPE)


def grab(pipe):
    pipe.stdin.write(R.ctx.screen.read(viewport=(0, 0, C.W, C.H), components=3, alignment=1))


def hostile(n):
    return (not getattr(n, 'dead', False)) and getattr(n, 'faction', '') in ('gang', 'corp', 'law', 'psycho') and getattr(n, 'hp', 0) > 0


def clusters(g):
    hs = [n for n in g.npcs if hostile(n)]
    out = []
    for n in hs:
        cnt = sum(1 for o in hs if abs(o.x - n.x) < 320 and abs(o.y - n.y) < 320)
        out.append((cnt, n))
    out.sort(key=lambda a: -a[0])
    return out


def shoot(name):
    sc = SCENES[name]
    path = os.path.join(OUT, name + '.mp4')
    pipe = ff_open(path)
    scores = []
    n = int(sc['secs'] * FPS)
    if sc['mode'] == 'logo':
        scr = ui.TitleScreen()
        logo, lg = ui._logo(), ui._logo_glow()
        k = min(980 / logo.get_width(), 250 / logo.get_height())
        logo = pygame.transform.smoothscale(logo, (int(logo.get_width() * k), int(logo.get_height() * k)))
        lg = pygame.transform.smoothscale(lg, (int(lg.get_width() * k), int(lg.get_height() * k)))
        for i in range(n):
            t = i * DT
            pygame.event.pump()
            frame.fill((0, 0, 0)); glow.fill((0, 0, 0)); uis.fill((0, 0, 0, 0))
            scr.sky.draw(frame, glow, t + 20)
            scr.snow.draw(frame, t + 20)
            a = min(1.0, t / 0.25)
            cy = 300
            if a >= 1:
                glow.blit(lg, lg.get_rect(center=(C.W // 2, cy)))
            uis.blit(logo, logo.get_rect(center=(C.W // 2, cy)))
            ui.text(uis, 'Ein Weihnachts-Koop für zwei Brüder', (C.W // 2, cy + 150), 34, (215, 228, 250), 'center')
            if t > 1.0:
                ui.text(uis, 'Jetzt spielbar.  Tastatur + Controller.  Ein Sofa.', (C.W // 2, cy + 205), 24, (255, 200, 110), 'center', bold=True)
            R.render(frame, glow, uis, occ, [], time=t)
            grab(pipe); scores.append(0)
        pipe.stdin.close(); pipe.wait()
        json.dump({'scores': scores, 'event': None}, open(os.path.join(OUT, name + '.json'), 'w'))
        return
    floor, seed = sc['floor'], sc['seed']
    random.seed(seed * 7 + floor)
    mgr = B.FakeMgr()
    cfg = [{'dev': 'kb', 'brother': 'big', 'cls': sc['cls'][0]}, {'dev': 'pad0', 'brother': 'small', 'cls': sc['cls'][1]}]
    g = G.Game(cfg, mgr, seed)
    if floor != 1:
        g.load_floor(floor)
    g.continues = 9
    try:
        g.toasts.clear()
    except Exception:
        pass
    w = sc['weather']
    g.weather.force(w)
    for k in g.weather.KEYS:
        g.weather.cur[k] = g.weather.STATES[w][k]
    for p, key in zip(g.players, sc['guns']):
        if key:
            gun = p.new_gun(key)
            if gun.get('ammo') is not None:
                gun['ammo'] = 9999
            p.guns = [gun]
            try:
                p.gun_i = 0
            except Exception:
                pass
        p.maxhp = p.hp = 2000
    mode = sc['mode']
    cl = clusters(g)
    kai, milo = g.players
    def put(p, x, y):
        p.x, p.y = g.world.free_spot_near(x, y, p.r)
    if mode in ('fight', 'psycho', 'apart'):
        tgt = g.boss if g.boss is not None else (cl[0][1] if cl else None)
        if tgt is not None:
            put(kai, tgt.x - 150, tgt.y + 60); put(milo, tgt.x - 110, tgt.y + 110)
            if g.boss is not None:
                try:
                    g.boss.aggro = True
                except Exception:
                    pass
        if mode == 'apart' and cl:
            far = max(cl, key=lambda a: math.hypot(a[1].x - kai.x, a[1].y - kai.y) + 60 * a[0])[1]
            put(milo, far.x - 120, far.y + 70)
        if mode == 'psycho':
            for c_, n_ in cl[:40]:
                if 150 < math.hypot(n_.x - kai.x, n_.y - kai.y) < 520:
                    try:
                        n_.make_psycho(g)
                    except TypeError:
                        n_.make_psycho()
                    except Exception:
                        pass
                    break
    if mode == 'tree':
        tr = g.tree
        if tr is not None:
            put(kai, tr.x - 70, tr.y + 70); put(milo, tr.x + 60, tr.y + 80)
            g.npcs = [q for q in g.npcs if not (hostile(q) and math.hypot(q.x - tr.x, q.y - tr.y) < 900)]
    brains = [B.Brain(p, random.Random(seed * 31 + i)) for i, p in enumerate(g.players)]
    goal = ('none', None, None)
    event = None
    rng = random.Random(seed * 13 + floor)
    centers = []
    if mode in ('fight', 'psycho'):
        reinforce(g, name, 7, 190, 360, rng)
        try:
            for k in range(3):
                x, y = g.world.free_spot_near(kai.x + rng.uniform(-260, 260), kai.y + rng.uniform(-170, 170), 14)
                g.props.append(G.Prop({'kind': 'barrel', 'x': x / C.TILE, 'y': y / C.TILE}))
        except Exception as e:
            print('barrel:', e)
    elif mode == 'apart':
        reinforce(g, name, 4, 170, 300, rng, kai); reinforce(g, name, 4, 170, 300, rng, milo)
    pre = int((0.6 if mode != 'walk' else 1.5) * FPS)
    for i in range(-pre, n):
        pygame.event.pump()
        if mode == 'tree':
            for p in g.players:
                st = mgr.st[p.dev] = __import__('inputs').PlayerInput()
                st.has_aim = True
                if g.tree is not None:
                    d = math.hypot(g.tree.x - p.x, g.tree.y - 20 - p.y) or 1
                    st.ax, st.ay = (g.tree.x - p.x) / d, (g.tree.y - 20 - p.y) / d
            if i == int(2.2 * FPS):
                g.all_done(); event = i
        else:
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
        if mode in ('fight', 'psycho') and i > 0 and i % 130 == 0:
            reinforce(g, name, 4, 330, 450, rng)
        elif mode == 'apart' and i > 0 and i % 150 == 0:
            reinforce(g, name, 2, 200, 300, rng, kai); reinforce(g, name, 2, 200, 300, rng, milo)
        r = g.update(DT)
        for p in g.players:
            p.hp = p.maxhp
        if i < 0:
            continue
        frame.fill((0, 0, 0)); glow.fill((0, 0, 0)); uis.fill((0, 0, 0, 0))
        kw = dict(g.draw(frame, glow, uis, occ))
        lights = kw.pop('lights')
        kw.setdefault('time', g.time)
        if sc['hud']:
            try:
                ui.draw_hud(uis, g.hud(), g.time)
            except Exception:
                pass
        else:
            uis.fill((0, 0, 0, 0))
        R.render(frame, glow, uis, occ, lights, **kw)
        grab(pipe)
        try:
            centers.append((sum(p.sx for p in g.players) / 2, sum(p.sy for p in g.players) / 2 - 16))
        except Exception:
            centers.append((640, 360))
        try:
            fl = float(kw.get('flash', 0) if not isinstance(kw.get('flash', 0), (tuple, list)) else kw.get('flash')[0])
        except Exception:
            fl = 0.0
        scores.append(round(len(g.bullets) + 0.2 * len(getattr(g, 'particles', ())) + 25 * fl + (8 if kw.get('split_x') is not None else 0), 2))
        if r in ('gameover', 'victory', 'level_done'):
            break
    pipe.stdin.close(); pipe.wait()
    json.dump({'scores': scores, 'event': event, 'centers': centers}, open(os.path.join(OUT, name + '.json'), 'w'))
    print('%-8s frames %d mean action %.1f max %.1f' % (name, len(scores), sum(scores) / max(1, len(scores)), max(scores or [0])), flush=True)


# ---------------------------------------------------------------- edit
def caption(key, text, size=40, y=612, color=(255, 255, 255), sub=None):
    import pygame, ui
    s = pygame.Surface((1280, 720), pygame.SRCALPHA)
    if text:
        f = ui.font(size, True)
        img = f.render(text, True, color)
        band = pygame.Surface((1280, img.get_height() + 60), pygame.SRCALPHA)
        for yy in range(band.get_height()):
            a = int(150 * math.sin(math.pi * yy / band.get_height()) ** 0.8)
            pygame.draw.line(band, (0, 0, 8, a), (0, yy), (1280, yy))
        s.blit(band, (0, y - band.get_height() // 2))
        ol = f.render(text, True, (0, 0, 0))
        cx = 640 - img.get_width() // 2; cy = y - img.get_height() // 2
        for dx in (-3, -2, 0, 2, 3):
            for dy in (-3, -2, 0, 2, 3):
                s.blit(ol, (cx + dx, cy + dy))
        s.blit(img, (cx, cy))
    p = os.path.join(OUT, 'txt_%s.png' % key)
    pygame.image.save(s, p)
    return p


def best_window(name, n, used, prefer_event=False):
    d = json.load(open(os.path.join(OUT, name + '.json')))
    sc = d['scores']
    if prefer_event and d.get('event') is not None:
        return max(0, min(len(sc) - n, d['event'] - int(0.45 * n)))
    best = (-1, 0)
    cum = [0.0]
    for v in sc:
        cum.append(cum[-1] + v)
    u = used.setdefault(name, [])
    for s in range(215 if name in ('krampus', 'niko', 'split') else 0, max(1, len(sc) - n), 3):
        if any(s < b and s + n > a for a, b in u):
            continue
        m = (cum[min(len(sc), s + n)] - cum[s]) / n + 0.6 * max(sc[s:s + max(1, n // 3)] or [0]) / 10
        if m > best[0]:
            best = (m, s)
    u.append((best[1], best[1] + n))
    return best[1]


def edit():
    import pygame
    pygame.init(); pygame.display.set_mode((64, 64), pygame.HIDDEN)
    import ui
    used = {}
    cuts = []     # t0, t1, clip, text, opts
    def seg(t0, t1, clip, text=None, **o):
        cuts.append((t0, t1, clip, text, o))
    seg(0.00, 2.55, 'walk', 'Heiligabend.', dim=0.45, fadein=1.2, calm=True, size=46, y=360)
    seg(2.55, 6.87, 'walk', 'POLARIS hat der Unterstadt den Strom abgedreht.', calm=True, size=34)
    seg(6.87, 10.43, 'walk2', 'Zwei Brüder holen das Licht zurück.', calm=True, size=38)
    seg(10.43, 13.61, 'slum', None, flash=True)
    seg(13.61, 14.51, 'basar', None, flash=True)
    seg(14.51, 15.44, 'hafen', None, flash=True)
    seg(15.44, 18.84, 'konzern', '22 Waffen. Jede anders.', flash=True)
    seg(18.84, 22.24, 'hafen', 'Wetter, das mitkämpft.')
    seg(22.24, 25.85, 'split', 'Getrennt? Der Bildschirm teilt sich.', flash=True)
    seg(25.85, 28.50, 'konzern', 'Cyber-Mods. Elite-Gegner. Cyberpsychos.', flash=True, size=36)
    seg(28.50, 32.42, 'krampus', 'Und K.R.A.M.P.U.S. wartet schon.', fadeout=0.25)
    hits = [32.42, 33.27, 34.12, 35.12, 36.39]
    for a, b in ((36.39, 39.44), (39.44, 42.84), (42.84, 46.24)):
        hits += [a + (b - a) * k / 4 for k in range(1, 5)]
    hits += [46.24 + 0.63, 47.50]
    order = ['niko', 'slum', 'basar', 'krampus', 'hafen', 'konzern', 'split', 'niko', 'basar', 'slum', 'hafen', 'krampus', 'konzern', 'niko',
             'slum', 'basar', 'hafen', 'krampus', 'niko', 'konzern']
    big = {32.42, 39.44, 42.84, 46.24}
    for i in range(len(hits) - 1):
        seg(hits[i], hits[i + 1], order[i % len(order)], None, flash=any(abs(hits[i] - h) < 0.01 for h in big))
    seg(47.50, 49.65, 'tree', 'Frohe Weihnachten, Bruder.', event=True, size=38)
    seg(49.65, 54.00, 'logo', None, flash=True, fadeout=0.7, start=0)
    parts = []
    for i, (t0, t1, clip, text, o) in enumerate(cuts):
        n = round(t1 * FPS) - round(t0 * FPS)
        if 'start' in o:
            s = o['start']
        elif o.get('calm'):
            s = used.get('_calm_' + clip, 20); used['_calm_' + clip] = s + n
        else:
            s = best_window(clip, n, used, o.get('event', False))
        vf = []
        z = ZOOM.get(clip, 1.0)
        if z > 1.0:
            cen = json.load(open(os.path.join(OUT, clip + '.json'))).get('centers') or []
            win = cen[s:s + n] or [(640, 360)]
            cx = sum(c[0] for c in win) / len(win); cy = sum(c[1] for c in win) / len(win)
            cw = int(1280 / z) // 2 * 2; ch = int(720 / z) // 2 * 2
            x0 = int(max(0, min(1280 - cw, cx - cw / 2))); y0 = int(max(0, min(720 - ch, cy - ch / 2)))
            vf.append('crop=%d:%d:%d:%d,scale=1280:720:flags=lanczos' % (cw, ch, x0, y0))
        if o.get('dim'):
            vf.append('eq=brightness=-%.2f:saturation=0.7' % o['dim'])
        if o.get('flash'):
            vf.append('fade=t=in:s=0:n=7:c=white')
        if o.get('fadein'):
            vf.append('fade=t=in:s=0:n=%d' % int(o['fadein'] * FPS))
        if o.get('fadeout'):
            k = int(o['fadeout'] * FPS)
            vf.append('fade=t=out:s=%d:n=%d' % (n - k, k))
        chain = ','.join(vf) if vf else 'null'
        out = os.path.join(OUT, 'seg_%02d.mp4' % i)
        cmd = ['ffmpeg', '-y', '-loglevel', 'error', '-ss', '%.4f' % (s / FPS), '-i', os.path.join(OUT, clip + '.mp4')]
        if text:
            png = caption('%02d' % i, text, o.get('size', 40), o.get('y', 612))
            fi = min(0.3, (n / FPS) * 0.2)
            cmd += ['-loop', '1', '-framerate', str(FPS), '-i', png, '-filter_complex',
                    '[0:v]%s[v];[1:v]format=rgba,fade=t=in:st=%.2f:d=%.2f:alpha=1,fade=t=out:st=%.2f:d=0.25:alpha=1[t];[v][t]overlay=0:0[o]'
                    % (chain, 0.12, fi, n / FPS - 0.3), '-map', '[o]']
        else:
            cmd += ['-vf', chain]
        cmd += ['-frames:v', str(n), '-r', str(FPS), '-c:v', 'libx264', '-preset', 'medium', '-crf', '19', '-pix_fmt', 'yuv420p', '-an', out]
        subprocess.run(cmd, check=True)
        parts.append(out)
    lst = os.path.join(OUT, 'list.txt')
    open(lst, 'w').write(''.join("file '%s'\n" % p.replace('\\', '/') for p in parts))
    final = os.path.join(ROOT, 'NEON_FROST_Trailer.mp4')
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'concat', '-safe', '0', '-i', lst, '-i', os.path.join(ROOT, 'music', 'trailer.mp3'),
                    '-c:v', 'copy', '-af', 'apad', '-c:a', 'aac', '-b:a', '192k', '-t', '54.0', '-movflags', '+faststart', final], check=True)
    print(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'format=duration:stream=codec_name,width,height,r_frame_rate',
                          '-of', 'default=nw=1', final], capture_output=True, text=True).stdout)
    # contact sheet: one frame per cut (30% into the segment)
    ts = [c[0] + (c[1] - c[0]) * 0.35 for c in cuts]
    sel = '+'.join('eq(n\\,%d)' % round(t * FPS) for t in ts)
    for k in range(0, len(ts), 12):
        sub = '+'.join('eq(n\\,%d)' % round(t * FPS) for t in ts[k:k + 12])
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', final, '-vf', "select='%s',scale=400:-1,tile=4x3" % sub, '-frames:v', '1',
                        os.path.join(OUT, 'sheet_%d.png' % (k // 12))], check=True)
    print('cuts', len(cuts), 'final', final)


if __name__ == '__main__':
    cmd = sys.argv[1] if len(sys.argv) > 1 else 'test'
    if cmd == 'edit':
        edit()
    else:
        setup_gl()
        names = sys.argv[2:] or [k for k in SCENES]
        for nm in names:
            try:
                shoot(nm)
            except Exception:
                import traceback; traceback.print_exc()
