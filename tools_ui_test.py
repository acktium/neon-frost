"""Headless UI test: drives every ui.py screen with a scripted fake input manager, saves preview PNGs, prints timings."""
import os
import sys
import time
import tempfile

os.environ['SDL_VIDEODRIVER'] = 'dummy'
os.environ['SDL_AUDIODRIVER'] = 'dummy'
import pygame

pygame.init()
pygame.display.set_mode((64, 64))

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, ROOT)
import data
import ui
from inputs import PlayerInput

# never touch the real save file from the test
ui.SAVE_PATH = os.path.join(tempfile.mkdtemp(prefix='neonfrost_ui_'), 'save.json')
ui.SECRETS['santa'] = False

W, H = 1280, 720
DT = 1 / 60.0
frame = pygame.Surface((W, H))
glow = pygame.Surface((W, H))
uis = pygame.Surface((W, H), pygame.SRCALPHA)
TIMES = {}
FAILED = []


class FakeMgr:
    def __init__(self, devices=('kb',)):
        self.devices = list(devices)
        self.state = {}
        self.begin()

    def begin(self):
        self.state = {d: PlayerInput() for d in self.devices}

    def press(self, dev, *buttons):
        st = self.state.get(dev)
        if st is None:
            return
        for b in buttons:
            setattr(st, b + '_p', True)

    def get(self, dev):
        return self.state.get(dev) or PlayerInput()

    def menu(self):
        m = PlayerInput()
        for st in self.state.values():
            for k in ('up_p', 'down_p', 'left_p', 'right_p', 'confirm_p', 'back_p', 'pause_p', 'any_p'):
                if getattr(st, k):
                    setattr(m, k, True)
        return m

    def label(self, dev):
        return 'Tastatur + Maus' if dev == 'kb' else 'Controller %d' % (int(dev[3:]) + 1)

    def connected(self, dev):
        return dev in self.devices

    def rumble(self, *a, **k):
        pass


def composite(name):
    comp = frame.copy()
    comp.blit(glow, (0, 0), special_flags=pygame.BLEND_RGB_ADD)
    comp.blit(uis, (0, 0))
    pygame.image.save(comp, os.path.join(ROOT, '_preview_ui_%s.png' % name))


def run(name, screen, script, max_frames=900, snaps=None, mgr=None, hooks=None, bg=None):
    """script: {frame: [(dev, button), ...]} ; snaps: {frame: png-name} ; hooks: {frame: callable(mgr)}"""
    mgr = mgr or FakeMgr()
    snaps = snaps or {}
    samples, res = [], None
    for f in range(max_frames):
        mgr.begin()
        if hooks and f in hooks:
            hooks[f](mgr)
            mgr.begin()
        for dev, b in script.get(f, ()):
            mgr.press(dev, b)
        res = screen.update(DT, mgr)
        frame.fill((0, 0, 0))
        if bg is not None:
            frame.blit(bg, (0, 0))
        glow.fill((0, 0, 0))
        uis.fill((0, 0, 0, 0))
        t0 = time.perf_counter()
        screen.draw(frame, glow, uis, f * DT)
        d = (time.perf_counter() - t0) * 1000
        samples.append(d)
        if f in snaps:
            composite(snaps[f])
        if res is not None:
            break
    TIMES.setdefault(name, []).extend(samples)
    return res


def expect(name, got, want):
    ok = want(got) if callable(want) else got == want
    print('%-28s %s -> %r' % (name, 'OK  ' if ok else 'FAIL', got))
    if not ok:
        FAILED.append(name)


def world_bg():
    s = pygame.Surface((W, H))
    s.fill((46, 52, 70))
    for x in range(0, W, 48):
        for y in range(0, H, 48):
            if (x // 48 + y // 48) % 2:
                s.fill((56, 62, 84), (x, y, 48, 48))
    s.fill((200, 210, 230), (300, 200, 400, 140))
    return s


def main():
    kb, p0 = 'kb', 'pad0'
    # ---------------- title: konami, controls page, play / quit
    ts = ui.TitleScreen()
    seq = ['up', 'up', 'down', 'down', 'left', 'right', 'left', 'right']
    script = {20 + i * 4: [(kb, b)] for i, b in enumerate(seq)}
    script.update({80: [(kb, 'down')], 90: [(kb, 'confirm')], 150: [(kb, 'back')], 170: [(kb, 'up')], 200: [(kb, 'confirm')]})
    r = run('title', ts, script, snaps={10: 'title', 70: 'title_secret', 120: 'title_controls'})
    expect('title play', r, 'play')
    expect('title konami', ui.SECRETS['santa'], True)
    r = run('title', ui.TitleScreen(), {20: [(kb, 'up')], 30: [(kb, 'confirm')]})
    expect('title quit', r, 'quit')
    ui.SECRETS['santa'] = False
    # ---------------- intro
    r = run('intro', ui.IntroScreen(data.INTRO), {60: [(kb, 'confirm')], 70: [(kb, 'confirm')]}, max_frames=3000, snaps={400: 'intro'})
    expect('intro auto', r, 'done')
    r = run('intro', ui.IntroScreen(data.INTRO), {f: [(kb, 'confirm')] for f in range(20, 400, 6)})
    expect('intro skip', r, 'done')
    # ---------------- select: 1 player
    mgr = FakeMgr(['kb', 'pad0'])
    r = run('select', ui.SelectScreen(mgr), {20: [(kb, 'confirm')], 30: [(kb, 'right')], 34: [(kb, 'right')], 40: [(kb, 'confirm')],
                                              50: [(kb, 'back')], 60: [(kb, 'confirm')]}, mgr=mgr, snaps={45: 'select1'})
    expect('select 1p', r, {'players': [{'dev': 'kb', 'brother': 'big', 'cls': 'tank'}]})
    # select: back
    mgr = FakeMgr(['kb', 'pad0'])
    r = run('select', ui.SelectScreen(mgr), {20: [(p0, 'confirm')], 30: [(p0, 'back')], 40: [(p0, 'back')]}, mgr=mgr)
    expect('select back', r, 'back')
    # select: 2 players, brother swap, santa unlocked, disconnect + rejoin
    ui.SECRETS['santa'] = True
    mgr = FakeMgr(['kb', 'pad0'])

    def unplug(m):
        m.devices = ['kb']

    def replug(m):
        m.devices = ['kb', 'pad0']
    script = {20: [(p0, 'confirm')], 26: [(kb, 'confirm')], 34: [(kb, 'up')], 40: [(kb, 'left')], 44: [(kb, 'left')],
              50: [(p0, 'right')], 56: [(p0, 'right')], 60: [(p0, 'right')], 130: [(p0, 'confirm')],
              160: [(p0, 'confirm')], 170: [(kb, 'confirm')]}
    r = run('select', ui.SelectScreen(mgr), script, mgr=mgr, snaps={90: 'select2', 185: 'select2_ready'}, hooks={100: unplug, 120: replug})
    expect('select 2p', r, lambda g: isinstance(g, dict) and len(g['players']) == 2 and
           {p['brother'] for p in g['players']} == {'big', 'small'} and g['players'][0]['dev'] == 'kb' and
           g['players'][0]['brother'] == 'big' and g['players'][0]['cls'] == 'santa')
    print('   ->', r)
    ui.SECRETS['santa'] = False
    # ---------------- rest: 2 players
    P1 = {'dev': 'kb', 'brother': 'big', 'cls': 'tank', 'name': 'Kai', 'hp': 80, 'maxhp': 150, 'mods': ['hp']}
    P2 = {'dev': 'pad0', 'brother': 'small', 'cls': 'ghost', 'name': 'Milo', 'hp': 40, 'maxhp': 85, 'mods': []}
    stats = {'Zeit': '4:12', 'Kills': 17, 'Credits': 230}
    mgr = FakeMgr(['kb', 'pad0'])
    script = {f: [(kb, 'confirm')] for f in range(300, 360, 10)}
    script.update({420: [(kb, 'right')], 430: [(p0, 'left')], 460: [(kb, 'confirm')], 475: [(kb, 'back')], 485: [(kb, 'left')],
                   490: [(kb, 'left')], 500: [(kb, 'confirm')], 540: [(p0, 'confirm')]})
    r = run('rest', ui.RestScreen(5, [P1, P2], data.CAMPFIRE[4], [['drone', 'brother', 'ammo'], ['hp', 'boom', 'second']], stats),
            script, mgr=mgr, max_frames=2500, snaps={130: 'rest_talk', 290: 'rest_talk2', 450: 'rest_choose2', 510: 'rest_chosen'})
    expect('rest 2p', r, lambda g: isinstance(g, dict) and g.get('choices') == ['drone', 'hp'])
    print('   ->', r)
    mgr = FakeMgr(['kb'])
    r = run('rest', ui.RestScreen(1, [P1], data.CAMPFIRE[0], [['speed', 'crit', 'vamp']], stats),
            {30: [(kb, 'back')], 100: [(kb, 'right')], 120: [(kb, 'confirm')]}, mgr=mgr, snaps={90: 'rest_choose1'})
    expect('rest 1p', r, {'choices': ['vamp']})
    r = run('rest', ui.RestScreen(9, [P1], [], [[]], {}), {}, mgr=FakeMgr(['kb']), snaps={20: 'rest_floor9'})
    expect('rest no offers', r, {'choices': [None]})
    # ---------------- pause
    bg = world_bg()
    r = run('pause', ui.PauseMenu(), {0: [(kb, 'pause')], 20: [(kb, 'down')], 25: [(kb, 'down')], 30: [(kb, 'confirm')], 60: [(kb, 'back')],
                                      70: [(kb, 'down')], 80: [(kb, 'confirm')]}, bg=bg, snaps={10: 'pause', 45: 'pause_controls'})
    expect('pause restart', r, 'restart')
    r = run('pause', ui.PauseMenu(), {10: [(kb, 'pause')]}, bg=bg)
    expect('pause resume', r, 'resume')
    r = run('pause', ui.PauseMenu(), {10: [(kb, 'up')], 20: [(kb, 'confirm')]}, bg=bg)
    expect('pause menu', r, 'menu')
    # ---------------- game over
    gstats = {'Ebene': '4 / 10', 'Zeit': '12:40', 'Kills': 63, 'Credits': 410}
    r = run('gameover', ui.GameOverScreen(gstats), {300: [(kb, 'confirm')]}, snaps={200: 'gameover'})
    expect('gameover retry', r, 'retry')
    r = run('gameover', ui.GameOverScreen(gstats), {60: [(kb, 'down')], 70: [(kb, 'confirm')]})
    expect('gameover menu', r, 'menu')
    # ---------------- victory
    r = run('victory', ui.VictoryScreen(gstats, data.OUTRO), {2390: [(kb, 'confirm')]}, max_frames=2400,
            snaps={300: 'victory_text', 900: 'victory_mid', 2300: 'victory_end'})
    expect('victory', r, 'menu')
    # ---------------- HUD
    def player(i, **kw):
        base = [dict(name='Kai', brother='big', cls='tank', color=(255, 160, 70), hp=112, maxhp=150, shield=25, gun='shotgun', ammo=17,
                     gun2='rifle', melee='hammer', item='medkit', item_count=2, ability=0.45, ability_name='Rammbock',
                     mods=['hp', 'armor', 'boom', 'crit', 'regen'], downed=False, bleed=1.0, buffs=['Glühwein 12s']),
                dict(name='Milo', brother='small', cls='ghost', color=(180, 140, 255), hp=20, maxhp=85, shield=0, gun='pistol', ammo=None,
                     gun2=None, melee='katana', item=None, item_count=0, ability=1.0, ability_name='Tarnfeld',
                     mods=['speed', 'dodge', 'crit', 'vamp', 'cool', 'frost', 'second', 'magnet'], downed=False, bleed=1.0, buffs=[])][i]
        base.update(kw)
        return base
    missions = [{'title': 'Hacke das Mainframe', 'desc': 'Im Serverraum im Norden', 'done': True},
                {'title': 'Befreie die Geisel', 'desc': 'Zelle im Keller, Wachen tragen die Karte', 'done': False},
                {'title': 'Zerstöre 3 Generatoren (1/3)', 'desc': '', 'done': False}]
    hud1 = {'players': [player(0)], 'credits': 230, 'continues': 2, 'floor': 3, 'district': 'Neon-Basar', 'level_name': 'Lichtermarkt',
            'missions': missions, 'exit_open': False, 'boss': None,
            'messages': [('Schlüsselkarte aufgehoben', (120, 255, 160), 0.5), ('+35 Credits', (255, 220, 100), 3.4)],
            'weather': 'Schnee', 'split': False, 'banner': ('NEON-BASAR', 'Ebene 3 - Lichtermarkt', 1.2)}
    hud2 = {'players': [player(0), player(1)], 'credits': 12345, 'continues': 0, 'floor': 6, 'district': 'Frosthafen', 'level_name': 'Krampus-Werft',
            'missions': [dict(m, done=True) for m in missions], 'exit_open': True, 'boss': {'name': 'KRAMPUS MK.IV', 'hp': 620, 'maxhp': 900},
            'messages': [('Cyberpsycho gesichtet!', (255, 90, 90), 0.2), ('Milo: Mod installiert - Frostkern', (170, 230, 255), 1.0),
                         ('Ein sehr langer Hinweistext, der zeigt, wie breite Meldungen in der Mitte zwischen den Panels aussehen', (255, 255, 255), 2.0)],
            'weather': 'Sturm', 'split': False, 'banner': None}
    hud3 = dict(hud2, split=True, players=[player(0, downed=True, bleed=0.6, hp=0), player(1, gun=None, hp=60)],
                banner=('FROSTHAFEN', 'Ebene 6 - Krampus-Werft', 0.8), exit_open=False, missions=missions)

    class HudScreen:
        def __init__(self, hud):
            self.hud = hud

        def update(self, dt, mgr):
            return None

        def draw(self, frame, glow, uil, t):
            ui.draw_hud(uil, self.hud, t)
    for nm, hd in (('hud1', hud1), ('hud2', hud2), ('hud_split', hud3)):
        run('draw_hud', HudScreen(hd), {}, max_frames=400, bg=bg, snaps={200: nm})
    print('hud                          OK')
    # ---------------- timings
    print('\n--- average draw ms (worst frame) ---')
    limits = {'draw_hud': 1.5}
    for name, smp in TIMES.items():
        smp = sorted(smp)
        worst = smp[-1]
        raw = sum(smp) / len(smp)
        keep = smp[:max(1, int(len(smp) * 0.97))]      # steady state: drop one-time cache fills (art / font generation)
        avg = sum(keep) / len(keep)
        med = smp[len(smp) // 2]
        lim = limits.get(name, 8.0)
        print('%-10s avg %6.3f ms  median %6.3f  raw-avg %6.3f  worst %7.2f  limit %.1f  %s' % (name, avg, med, raw, worst, lim, 'OK' if min(avg, med) < lim else 'TOO SLOW'))
        if min(avg, med) >= lim:
            FAILED.append('time ' + name)
    print('\nFAILED: %s' % FAILED if FAILED else '\nALL OK')
    return 1 if FAILED else 0


if __name__ == '__main__':
    sys.exit(main())
