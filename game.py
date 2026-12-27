"""NEON FROST - the game: level setup, combat, missions, weather, rendering of the world."""
import os
import math
import random
import pygame
import const as C
import data as D
import gfx
import levelgen
import music
from world import World, NONBLOCK_PROPS, SOLID, T
from actors import Player, NPC, COMBAT_KINDS, ang_diff, facing_of

try:
    import audio
except Exception as _e:  # pragma: no cover
    print('audio missing:', _e)
    audio = None

TAU = math.tau
W, H = C.W, C.H
PROP_HP = {'crate': 22, 'barrel': 8, 'fire_barrel': 60, 'vending': 90, 'atm': 90, 'terminal': 50, 'server': 70, 'generator': 130,
           'turret': 85, 'camera': 12, 'table': 40, 'chair': 15, 'bed': 50, 'sofa': 50, 'shelf': 50, 'plant': 10, 'bar_counter': 90,
           'lab_tank': 45, 'desk': 45, 'locker': 60, 'car': 170, 'dumpster': 160, 'bench': 50, 'hydrant': 80, 'snowman': 8,
           'streetlamp': 1e9, 'neon_sign': 1e9, 'mainframe': 1e9, 'safe': 1e9, 'xmas_tree': 1e9, 'elevator': 1e9, 'gift': 1e9,
           'cell_door': 60, 'pedestal': 1e9}
BULLET_STOP = frozenset(('crate', 'barrel', 'vending', 'atm', 'server', 'mainframe', 'generator', 'turret', 'locker', 'shelf', 'car',
                         'dumpster', 'lab_tank', 'safe', 'snowman', 'terminal', 'fire_barrel', 'bar_counter'))
PROP_LIGHT = {  # dx, dy, radius, color, intensity
    'streetlamp': (0, -10, 250, (255, 205, 150), 0.95), 'neon_sign': (0, -6, 190, None, 0.95), 'fire_barrel': (0, -10, 210, (255, 150, 60), 1.1),
    'vending': (0, 0, 130, (120, 220, 255), 0.7), 'atm': (0, 0, 100, (120, 255, 160), 0.5), 'terminal': (0, 0, 110, (90, 255, 200), 0.55),
    'mainframe': (0, 0, 170, (110, 160, 255), 0.7), 'server': (0, 0, 80, (90, 140, 255), 0.35), 'xmas_tree': (0, -20, 250, (255, 190, 110), 1.2),
    'elevator': (0, 0, 190, (90, 255, 140), 0.0), 'lab_tank': (0, 0, 120, (90, 255, 170), 0.6), 'generator': (0, 0, 120, (255, 200, 90), 0.5),
    'car': (0, 0, 110, (255, 80, 60), 0.35), 'gift': (0, 0, 70, (255, 220, 120), 0.45), 'turret': (0, -6, 90, (255, 60, 60), 0.5),
}
NEON_COLORS = [(255, 60, 200), (60, 230, 255), (255, 190, 60), (120, 255, 120), (255, 80, 80), (170, 110, 255)]
SHOT_SFX = {'pistol': 'shoot_pistol', 'smg': 'shoot_smg', 'shotgun': 'shoot_shotgun', 'rifle': 'shoot_rifle', 'railgun': 'shoot_rifle',
            'rocket': 'shoot_rocket', 'launcher': 'shoot_rocket', 'minigun': 'shoot_minigun', 'tranq': 'shoot_tranq', 'snowgun': 'shoot_snow',
            'flamer': 'flame', 'tesla': 'emp', 'ricochet': 'shoot_tranq', 'giftgun': 'shoot_snow'}
LOOT_ITEMS = ['medkit', 'medkit', 'grenade', 'emp', 'molotov', 'cookie', 'cookie', 'gluehwein', 'stim', 'shield', 'keycard']

_fonts = {}
_texts = {}


def font(size, bold=True):
    k = (size, bold)
    if k not in _fonts:
        try:
            _fonts[k] = pygame.font.SysFont('consolas,couriernew,dejavusansmono', size, bold=bold)
        except Exception:
            _fonts[k] = pygame.font.Font(None, size + 4)
    return _fonts[k]


def text_surf(s, size=14, color=(255, 255, 255)):
    k = (s, size, color)
    v = _texts.get(k)
    if v is None:
        if len(_texts) > 1500:
            _texts.clear()
        f = font(size)
        base = f.render(s, False, color)
        v = pygame.Surface((base.get_width() + 2, base.get_height() + 2), pygame.SRCALPHA)
        sh = f.render(s, False, (0, 0, 0))
        for o in ((0, 1), (2, 1), (1, 0), (1, 2)):
            v.blit(sh, o)
        v.blit(base, (1, 1))
        _texts[k] = v
    return v


class Bullet:
    __slots__ = ('x', 'y', 'vx', 'vy', 'dmg', 'dtype', 'owner', 'faction', 'life', 'r', 'color', 'special', 'bounces', 'hit', 'px', 'py', 'kb')

    def __init__(self, owner, x, y, ang, speed, dmg, dtype, faction, color, life, r, special, bounces, kb):
        self.x, self.y = x, y
        self.px, self.py = x, y
        self.vx, self.vy = math.cos(ang) * speed, math.sin(ang) * speed
        self.dmg, self.dtype, self.owner, self.faction = dmg, dtype, owner, faction
        self.life, self.r, self.color, self.special, self.bounces = life, r, color, special, bounces
        self.hit = None
        self.kb = kb


class Prop:
    def __init__(self, spec):
        self.kind = spec['kind']
        self.x, self.y = spec['x'] * T, spec['y'] * T
        self.variant = spec.get('variant') or 0
        self.tag = spec.get('tag')
        self.room = spec.get('room')
        self.hp = PROP_HP.get(self.kind, 50)
        self.dead = False
        self.used = False
        self.blocking = self.kind not in NONBLOCK_PROPS
        self.cells = []
        self.cd = random.random()
        self.ally = False
        self.ally_t = 0.0
        self.disabled = 0.0
        self.ang = math.pi / 2
        self.flash = 0.0
        self.faction = 'corp'
        self.r = 16
        self.is_player = False
        self.flat = self.kind == 'elevator'
        s = gfx.prop(self.kind, self.variant)
        self.w, self.h = s.get_size()
        self.base = self.y + (T * 0.4 if not self.flat else T)


class Weather:
    STATES = {
        'schnee':   dict(snow=.8, rain=0, storm=0, fog=.15, clouds=.3, sun=0, wind=.25, amb=1.0, dur=(60, 90), name='Schneefall', hint=''),
        'bewoelkt': dict(snow=.12, rain=0, storm=0, fog=.35, clouds=.8, sun=0, wind=.2, amb=.94, dur=(40, 55), name='Wolken ziehen auf', hint=''),
        'regen':    dict(snow=0, rain=.7, storm=.1, fog=.25, clouds=.6, sun=0, wind=.4, amb=.88, dur=(45, 60), name='Eisregen', hint='dämpft Schritte, löscht Feuer'),
        'sturm':    dict(snow=0, rain=1, storm=.9, fog=.3, clouds=.9, sun=0, wind=.9, amb=.74, dur=(32, 42), name='Gewitter', hint='Blitz-Ring am Boden = weggehen'),
        'blizzard': dict(snow=1, rain=0, storm=1, fog=.5, clouds=.8, sun=0, wind=1.0, amb=.84, dur=(32, 42), name='Schneesturm', hint='Böen nehmen kurz die Sicht'),
        'sonne':    dict(snow=.08, rain=0, storm=0, fog=.04, clouds=.25, sun=1, wind=.1, amb=1.38, dur=(45, 60), name='Die Sonne bricht durch', hint='Läden 15 % billiger'),
        'klar':     dict(snow=.03, rain=0, storm=0, fog=.08, clouds=.1, sun=0, wind=.08, amb=1.12, dur=(40, 55), name='Sternklare Nacht', hint='Gegner sehen weiter'),
        'nebel':    dict(snow=0, rain=.08, storm=0, fog=.82, clouds=.75, sun=0, wind=.12, amb=.82, dur=(45, 65), name='Neon-Nebel', hint='kurze Sicht, Neon blüht auf'),
        'fruehling':dict(snow=0, rain=.38, storm=.05, fog=.28, clouds=.55, sun=.25, wind=.3, amb=1.02, dur=(45, 65), name='Frühlingsregen', hint='nasse Straßen spiegeln Neon'),
        'sommer':   dict(snow=0, rain=.12, storm=.08, fog=.12, clouds=.3, sun=.75, wind=.22, amb=1.22, dur=(45, 70), name='Warme Neon-Nacht', hint='die Stadt schläft nicht'),
        'herbst':   dict(snow=0, rain=.45, storm=.12, fog=.55, clouds=.8, sun=.05, wind=.55, amb=.86, dur=(40, 60), name='Herbststurm', hint='Blätter, Regen, Sirenen fern'),
    }
    NEXT = {'schnee': ['bewoelkt', 'bewoelkt', 'blizzard', 'klar'], 'bewoelkt': ['regen', 'schnee', 'sonne'], 'regen': ['sturm', 'sturm', 'bewoelkt'],
            'sturm': ['sonne', 'sonne', 'bewoelkt'], 'blizzard': ['schnee', 'sonne'], 'sonne': ['bewoelkt', 'schnee', 'klar'],
            'klar': ['schnee', 'bewoelkt'], 'nebel':['bewoelkt','regen','klar'], 'fruehling':['bewoelkt','regen','sonne'], 'sommer':['klar','sonne','regen'], 'herbst':['nebel','regen','bewoelkt']}
    KEYS = ('snow', 'rain', 'storm', 'fog', 'clouds', 'sun', 'wind', 'amb')
    # calm pass: gusts fade over 1.5 s, last 4 s, come every 10-15 s and never take the brothers' own surroundings
    GUST_FADE, GUST_LEN, GUST_PAUSE = 1.5, 4.0, (10.0, 15.0)
    GUST_FOG, GUST_DARK, GUST_SIGHT = 0.72, 0.22, 0.6       # picture fog ceiling, darkening, enemy sight loss at full gust
    BOLT_EVERY, BOLT_FLASH = (10.0, 17.0), 0.6             # sheet lightning (screen flash) in a thunderstorm
    MIN_INTENSE_GAP = 3                                    # calm weathers between two storms / blizzards

    def __init__(self, rng):
        self.rng = rng
        self.state = 'schnee'
        self.cur = {k: self.STATES['schnee'][k] for k in self.KEYS}
        self.t = rng.uniform(22, 34)
        self.since_intense = 0
        self.bolt = rng.uniform(6, 10)
        self.thunder = 0.0
        self.flash = 0.0
        self.announce = None
        self.move_mult = self.sight_mult = self.noise_mult = 1.0
        self.forced = None
        self.gust = 0.0            # 0..1 blizzard white-out pulse, eased (fades in and out over GUST_FADE s)
        self.gust_lin = 0.0        # the linear ramp behind it
        self.gust_t = 8.0
        self.told = set()          # weather kinds already announced in this run: one short toast per kind
        self.chain_mult = 1.0      # rain: shock chains reach further (combat code may read this)
        self.shop_mult = 1.0       # sun: shop discount (events.py applies it to priced pickups)
        self.season='winter'; self.year=1; self.season_mode='dynamic'

    SEASON_POOLS={'winter':('schnee','schnee','bewoelkt','klar','blizzard'),'spring':('fruehling','regen','bewoelkt','sonne','nebel'),
                  'summer':('sommer','klar','sonne','regen','sturm'),'autumn':('herbst','nebel','regen','bewoelkt','sturm')}
    SEASON_NAMES={'winter':'Winter','spring':'Frühling','summer':'Sommer','autumn':'Herbst'}
    def set_season(self, mode, floor):
        self.season_mode=mode if mode in ('dynamic','winter','spring','summer','autumn') else 'dynamic'
        order=('winter','spring','summer','autumn')
        self.season=order[(max(1,floor)-1)%4] if self.season_mode=='dynamic' else self.season_mode
        self.year=(max(1,floor)-1)//4+1 if self.season_mode=='dynamic' else 1
        if not self.forced:
            self.state=self.rng.choice(self.SEASON_POOLS[self.season]); self.t=self.rng.uniform(35,60)
            for k in self.KEYS: self.cur[k]=self.STATES[self.state][k]
        return self.season,self.year
    def force(self, state):
        self.forced = state
        self.state = state
        self.t = 9999

    def update(self, dt, g):
        self.t -= dt
        gm = getattr(self, '_gmod', None)       # take the gust's picture changes out again before blending
        if gm:
            for k, dv in gm.items():
                self.cur[k] -= dv
            self._gmod = None
        if self.t <= 0 and not self.forced:
            pool=set(self.SEASON_POOLS.get(getattr(self,'season','winter'),()))
            opts = [o for o in self.NEXT[self.state] if o in pool] or list(pool)
            if self.since_intense < self.MIN_INTENSE_GAP:
                opts = [o for o in opts if o not in ('sturm', 'blizzard')] or ['bewoelkt']
            self.state = self.rng.choice(opts)
            self.since_intense = 0 if self.state in ('sturm', 'blizzard') else self.since_intense + 1
            st = self.STATES[self.state]
            self.t = self.rng.uniform(*st['dur'])
            if self.state not in self.told:
                self.told.add(self.state)
                self.announce = (st['name'], st['hint'])
        tgt = self.STATES[self.state]
        f = min(1.0, dt / 5.0)
        for k in self.KEYS:
            self.cur[k] += (tgt[k] - self.cur[k]) * f
        c = self.cur
        self.move_mult = 1.0 - 0.1 * min(c['snow'], c['storm'])
        self.sight_mult = 1.0 - 0.28 * c['storm'] - 0.08 * c['rain'] - 0.06 * c['fog']
        self.noise_mult = 1.0 - 0.3 * c['rain'] - 0.2 * c['storm']
        indoor = getattr(g, 'indoor', False)
        if self.state == 'klar' and not indoor:
            self.sight_mult *= 1.0 + 0.3 * (1.0 - c['clouds'])      # clear night: they see further
        self.chain_mult = 1.0 + 0.5 * c['rain']
        self.shop_mult = 0.85 if (self.state == 'sonne' and c['sun'] > 0.5) else 1.0
        # blizzard gusts: every few seconds the white-out takes almost all sight for a moment
        want = 0.0
        if self.state == 'blizzard' and c['snow'] > 0.7 and not indoor:
            self.gust_t -= dt
            if self.gust_t <= -self.GUST_LEN:
                self.gust_t = self.rng.uniform(*self.GUST_PAUSE)
            want = 1.0 if self.gust_t <= 0 else 0.0
        step = dt / self.GUST_FADE
        self.gust_lin += max(-step, min(step, want - self.gust_lin))
        gl = max(0.0, min(1.0, self.gust_lin))
        self.gust = gl * gl * (3.0 - 2.0 * gl)
        if self.gust > 0.01:
            self.sight_mult *= 1.0 - self.GUST_SIGHT * self.gust
            self.noise_mult *= 1.0 - 0.4 * self.gust
            self._gmod = {'amb': -self.GUST_DARK * self.gust * c['amb'], 'fog': max(0.0, self.GUST_FOG - c['fog']) * self.gust}
            for k, dv in self._gmod.items():
                c[k] += dv
        if self.flash > 0:
            self.flash -= dt * 2.2
        if self.state == 'sturm' and c['storm'] > 0.5:
            self.bolt -= dt
            if self.bolt <= 0:
                self.bolt = self.rng.uniform(*self.BOLT_EVERY)
                self.flash = self.BOLT_FLASH
                self.thunder = self.rng.uniform(0.2, 0.9)
        if self.thunder > 0:
            self.thunder -= dt
            if self.thunder <= 0:
                g.sfx('thunder', None, None, 0.8)
        if audio and hasattr(audio, 'ambience'):
            try:
                audio.ambience('amb_wind', min(1.0, 0.15 + c['wind'] * 0.5 + c['snow'] * 0.15))
                audio.ambience('amb_rain', c['rain'] * 0.7)
                audio.ambience('amb_storm', c['storm'] * 0.6)
            except Exception:
                pass


# big map: place kind -> (letter, colour, German name); unknown kinds are drawn generically by their name
_MAP_ICONS = {'shop': ('$', (255, 200, 80), 'Laden'), 'bar': ('B', (255, 90, 200), 'Bar'), 'club': ('C', (200, 110, 255), 'Club'),
              'clinic': ('+', (110, 255, 170), 'Klinik'), 'police': ('P', (90, 150, 255), 'Polizei'), 'polizeifestung': ('F', (255, 70, 70), 'Polizei-Festung'),
              'vault': ('T', (255, 230, 120), 'Tresor'), 'lab': ('L', (110, 230, 255), 'Labor'),
              'office': ('K', (150, 175, 215), 'Konzern-Büro'), 'factory': ('F', (200, 160, 120), 'Fabrik'),
              'hideout': ('G', (255, 90, 90), 'Gang-Versteck'), 'arena': ('☠', (255, 70, 70), 'Boss')}


def _map_icon(ui, x, y, ch, col, r=7):
    x, y = int(x), int(y)
    ui.fill((6, 8, 16), (x - r - 1, y - r - 1, 2 * r + 2, 2 * r + 2))
    pygame.draw.rect(ui, col, (x - r, y - r, 2 * r, 2 * r), 1)
    s = text_surf(ch, 11, col)
    ui.blit(s, (x - s.get_width() // 2 + 1, y - s.get_height() // 2))


def _screen_mode():
    """'dyn' | 'split' | 'never' from settings.json (A)"""
    try:
        import settings
        return settings.get('screen')
    except Exception:
        return 'dyn'


def _default_zoom():
    try:
        import settings
        return float(settings.get('zoom'))
    except Exception:
        return 1.35


def _opt(key, default=None):
    """one value from settings.json; never raises (A)"""
    try:
        import settings
        return settings.get(key, default)
    except Exception:
        return default


def _seat_order(players):
    """(index of the brother seated LEFT, index of the one seated RIGHT) from the option 'Sitzplatz' (A)"""
    if len(players) == 2 and getattr(players[1], 'brother', None) == _opt('seat', 'big'):
        return (1, 0)
    return (0, 1)


_CUE = {}


def _cue_frame(w, h, col):
    """soft inner edge glow in a brother's colour for one half of the picture: four thin strips [(surface, (x, y))]
    (cached; A)"""
    key = ('f', w, h, col)
    s = _CUE.get(key)
    if s is None:
        full = pygame.Surface((w, h), pygame.SRCALPHA)
        n = 24
        for i in range(n):
            a = int(150 * (1.0 - i / float(n)) ** 2.0)
            if a > 0:
                pygame.draw.rect(full, (col[0], col[1], col[2], a), (i, i, w - 2 * i, h - 2 * i), 1)
        s = _CUE[key] = [(full.subsurface(r).copy(), (r[0], r[1])) for r in
                         ((0, 0, w, n), (0, h - n, w, n), (0, n, n, h - 2 * n), (w - n, n, n, h - 2 * n))]
    return s


def _cue_tag(name, col):
    """big name tag for the moment the picture splits (cached; A)"""
    key = ('t', name, col)
    s = _CUE.get(key)
    if s is None:
        t = font(44).render(name.upper(), True, col)
        sh = font(44).render(name.upper(), True, (4, 6, 14))
        w, h = t.get_width() + 56, t.get_height() + 12
        s = pygame.Surface((w, h), pygame.SRCALPHA)
        pygame.draw.rect(s, (6, 8, 18, 205), (0, 0, w, h), 0, 10)
        pygame.draw.rect(s, (col[0], col[1], col[2], 230), (0, 0, w, h), 2, 10)
        s.blit(sh, (30, 8))
        s.blit(t, (28, 6))
        _CUE[key] = s
    return s


def _cross_sprite(col, big, pad):
    """crosshair / aim marker with a dark outline and a centre dot (cached; A). pad = gamepad variant (open ring)"""
    key = ('x', col, bool(big), bool(pad))
    s = _CUE.get(key)
    if s is None:
        k = 1.45 if big else 1.0
        R = int(round((9 if pad else 8) * k))            # ring radius
        g0, g1 = int(round(5 * k)), int(round(15 * k))   # tick from .. to
        th = 3 if not big else 4                         # line thickness
        c = g1 + 4
        s = pygame.Surface((2 * c + 1, 2 * c + 1), pygame.SRCALPHA)
        dark = (4, 6, 14, 235)
        ticks = (((c - g1, c), (c - g0, c)), ((c + g0, c), (c + g1, c)), ((c, c - g1), (c, c - g0)), ((c, c + g0), (c, c + g1)))
        if pad:                                          # diagonal ticks: reads differently from the mouse crosshair
            d0, d1 = int(g0 * 0.75), int(g1 * 0.75)
            ticks = tuple(((c + sx * d0, c + sy * d0), (c + sx * d1, c + sy * d1)) for sx, sy in ((-1, -1), (1, -1), (-1, 1), (1, 1)))
        pygame.draw.circle(s, dark, (c, c), R + 2, th + 3)
        for a, b in ticks:
            pygame.draw.line(s, dark, a, b, th + 3)
        pygame.draw.circle(s, dark, (c, c), 4 if not big else 5)
        pygame.draw.circle(s, col, (c, c), R + 1, th - 1)
        for a, b in ticks:
            pygame.draw.line(s, col, a, b, th - 1)
        pygame.draw.circle(s, (255, 255, 255), (c, c), 2 if not big else 3)
        _CUE[key] = s
    return s


def _gang_calm(n):
    """a member of a named gang (events_gangs.py) that is no target for auto-aim, drone or ally turret: the gang is
    neutral / warning and he is not fighting, or it is friendly (toll paid, or the brothers' side in the gang war)"""
    gg = getattr(n, 'gang', None)
    if not isinstance(gg, dict) or n.psycho or getattr(n, 'provoked', False):
        return False
    st = gg.get('state')
    return st != 'hostile' and (n.state != 'combat' or st == 'friendly')


def _keep_in_view(game, dt):
    """screen mode 'Nie geteilt': nobody can walk out of the shared picture - he is stopped softly at its edge"""
    if len(game.players) != 2 or len(game.views) != 1 or _screen_mode() != 'never' or game._cs.get('world') is not game.world:
        return                      # (the view still belongs to the previous floor until the first frame is drawn)
    v = game.views[0]
    x0, x1, y0, y1 = v.camx + 26, v.camx + v.vw - 26, v.camy + 64, v.camy + v.vh - 30
    for p in game.players:
        nx, ny = min(max(p.x, x0), x1), min(max(p.y, y0), y1)
        if nx != p.x or ny != p.y:
            game._cs['edge'][p.idx] = game.total_time
            mx, my = (nx - p.x) * 0.5, (ny - p.y) * 0.5
            m = max(abs(mx), abs(my))
            if m > 12.0:                                  # soft stop only: never a jump, never through a wall
                mx, my = mx * 12.0 / m, my * 12.0 / m
            p.x, p.y = game.world.move(p.x, p.y, mx, my, p.r * 0.8)[:2]


_DRONE = {}


def _drone_sprite(color):
    """small hovering companion drone (mod 'drone'): (sprite, glow) cached per colour"""
    key = tuple(color)
    d = _DRONE.get(key)
    if d is None:
        s = pygame.Surface((22, 14), pygame.SRCALPHA)
        pygame.draw.line(s, (150, 160, 180), (1, 3), (8, 3), 1)
        pygame.draw.line(s, (150, 160, 180), (13, 3), (20, 3), 1)
        pygame.draw.line(s, (60, 66, 82), (4, 3), (7, 7), 2)
        pygame.draw.line(s, (60, 66, 82), (17, 3), (14, 7), 2)
        pygame.draw.ellipse(s, (38, 42, 56), (5, 5, 12, 8))
        pygame.draw.ellipse(s, (92, 100, 122), (6, 5, 10, 4))
        pygame.draw.rect(s, key, (9, 8, 4, 3))
        g = pygame.Surface((22, 14))
        pygame.draw.rect(g, key, (9, 8, 4, 3))
        pygame.draw.circle(g, tuple(c // 3 for c in key), (11, 9), 5)
        g.set_colorkey((0, 0, 0))
        d = _DRONE[key] = (s, g)
    return d


def _drone_pos(game, p):
    t = game.time
    return p.x + math.cos(t * 1.1 + p.idx * 2.4) * 24 - math.cos(p.ang) * 10, p.y - 4 + math.sin(t * 1.7 + p.idx) * 8


class View:
    # camx/camy/ox/vw/vh are LOGICAL world px (ox = x offset of this view inside the layers); z = zoom (screen px per
    # world px), sox = screen x of the view's left edge; vid = index of the player it follows (-1 = shared),
    # side = 0 left / 1 right half (-1 shared). World-anchored things on the ui layer: ((wx - camx) * z + sox, (wy - camy) * z)
    __slots__ = ('camx', 'camy', 'ox', 'vw', 'vh', 'vid', 'frame', 'glow', 'z', 'sox', 'side')


# =====================================================================================================
class Game:
    def __init__(self, cfg_players, mgr, seed=None):
        self.mgr = mgr
        self.seed = seed if seed is not None else random.randrange(1 << 30)
        self.rng = random.Random(self.seed)
        self.n_players = len(cfg_players)
        self.players = [Player(self, i, c) for i, c in enumerate(cfg_players)]
        self.credits = 30
        self.solo = self.n_players == 1
        self.chips_max = 3 if self.solo else getattr(D, 'CHIPS_MAX', 2)  # solo: one extra chip, nobody can pick you up
        self.continues = self.chips_max
        self.setbacks = 0                 # B6: how often the run was thrown back one floor
        self.chip_bought = False          # B6: the one purchasable chip of this run is gone
        self.no_offer = set()             # B6: floors replayed after a setback (their campfire gives no second mod)
        self.floor = 0
        self.time = 0.0
        self.total_time = 0.0
        self.total_kills = 0
        self.total_credits = 0
        self.weather = Weather(self.rng)
        try:
            import settings as _settings
            self.season_mode=(cfg_players[0].get('season') if cfg_players else None) or _settings.get('season','dynamic')
            self.graphics=_settings.graphics()
        except Exception:
            self.season_mode='dynamic'; self.graphics={}
        self.split = False
        self.views = []
        self.result = None
        self.xmas = False
        try:
            import datetime
            d = datetime.date.today()
            self.xmas = d.month == 12 and 20 <= d.day <= 27
        except Exception:
            pass
        for sz in (11, 12, 13, 14, 15):
            text_surf('0', sz)
        # --- extension points (round 2): other modules register callables here instead of editing shared functions
        self.zoom = _default_zoom()       # A: camera zoom the players chose (settings.json); 1.0 = old wide view
        self.indoor = False               # D: set per floor in load_floor; True = no sky weather
        self.update_hooks = []            # fn(game, dt), called every frame in update() after the weather
        self.floor_hooks = []             # fn(game), called at the end of load_floor()
        self.draw_hooks = {'ground': [], 'top': []}   # fn(game, view): after the floor / after all actors of a view
        self.soundscape = None
        try:
            import soundscape
            self.soundscape = soundscape.Soundscape(self)
        except Exception as e:  # pragma: no cover
            print('soundscape missing:', e)
        # optional extension modules; each has attach(game) and registers its hooks there
        for modname in ('combat_fx', 'events', 'districts', 'stadtleben', 'direktor', 'atmosphaere'):
            if not os.path.exists(os.path.join(os.path.dirname(os.path.abspath(__file__)), modname + '.py')):
                continue
            try:
                __import__(modname).attach(self)
            except Exception as e:
                print('extension %s failed to attach: %r' % (modname, e))
        self.load_floor(1)

    # ------------------------------------------------------------------ setup
    def load_floor(self, n):
        self.floor = n
        self.indoor = False               # D sets this from the level; hooks may read it
        lv = None
        for attempt in range(5):
            try:
                lv = levelgen.generate(n, self.seed + n * 7919 + attempt * 13, self.n_players)
                break
            except Exception as e:  # pragma: no cover
                print('levelgen failed', e)
        if lv is None:
            raise RuntimeError('level generation failed')
        self.level = lv
        self.district = lv.get('district', (n - 1) // 2)
        self.indoor = bool(lv.get('indoor', False))      # D: Nordpol-Tower floors are inside the building
        self.world = World(lv)
        self.time = 0.0
        self.props, self.npcs, self.pickups, self.bullets = [], [], [], []
        self.particles, self.floats, self.zones, self.flashes, self.rings, self.beams = [], [], [], [], [], []
        self.toasts = []
        self.prop_at = {}
        self.alarm = self.wanted = self.combat_t = 0.0
        self.violence = []
        self.power_on = False
        self.exit_open = False
        self.exit_t = 0.0
        self.shake_v = 0.0
        self.flash_v = 0.0
        self.flash_col = (1, 1, 1)
        self.kills = 0
        self.secret_found = False
        self.secret_shown = False
        self.psycho_announced = False
        self.boss = None
        self.banner_t = 0.0
        self.revive_all_t = 0.0
        self.active = []
        self.path_budget = 4
        self.done_t = 0.0
        self.music_cur = None
        if getattr(self, 'soundscape', None) is not None:
            self.soundscape.reset()
        for spec in lv.get('props', []):
            try:
                p = Prop(spec)
            except Exception:
                continue
            self.props.append(p)
            if p.blocking:
                tx, ty = int(spec['x']), int(spec['y'])
                cells = [(tx, ty)]
                if p.kind in ('car', 'mainframe'):
                    cells = [(int(spec['x'] - 0.5), ty), (int(spec['x'] + 0.5), ty)]
                for c in cells:
                    if 0 <= c[0] < self.world.w and 0 <= c[1] < self.world.h and not self.world.solid(*c):
                        self.world.block[c[1]][c[0]] += 1
                        self.prop_at[c] = p
                        p.cells.append(c)
        self.lights_static = []
        self.tree = next((q for q in self.props if q.kind == 'xmas_tree'), None)
        for p in self.props:
            self.add_prop_light(p)
        ex, ey = lv['exit']
        self.exit = (ex * T, ey * T)
        self.missions = [dict(m, done=False) for m in lv.get('missions', [])]
        mtags = {m['tag']: m for m in self.missions}
        for spec in lv.get('npcs', []):
            if spec['kind'] not in D.NPCS:
                continue
            n_ = NPC(self, spec)
            n_.x, n_.y = self.world.free_spot_near(n_.x, n_.y, n_.r * 0.75)
            n_.home = (n_.x, n_.y)
            m = mtags.get(n_.tag)
            if m and m['type'] in ('kill', 'boss'):
                n_.target_mark = True
                if m['type'] == 'kill':
                    n_.maxhp *= 2.2
                    n_.hp = n_.maxhp
                    n_.name = 'Ziel: ' + n_.name
                    n_.add_affix(random.choice(['schild', 'panzer', 'tarn']))
            elif n_.kind in COMBAT_KINDS and n_.kind != 'cop' and random.random() < 0.05 + 0.03 * n:
                n_.add_affix(random.choice(list(D.AFFIXES)))
            if n_.boss:
                self.boss = n_
            if n_.kind == 'reindeer':
                n_.faction = 'civil'
            self.npcs.append(n_)
        # cyberpsycho
        n_psy = 0 if n < 2 or n in C.BOSS_FLOORS else (1 if n < 8 else 2)
        if n == 2 and random.random() < 0.3:
            n_psy = 0
        sx, sy = lv['start'][0] * T, lv['start'][1] * T
        cands = [q for q in self.npcs if q.kind in ('thug', 'gunner', 'heavy', 'ninja', 'guard') and not q.target_mark
                 and math.hypot(q.x - sx, q.y - sy) > 900]
        random.shuffle(cands)
        for q in cands[:n_psy]:
            q.make_psycho(self)
        for it in lv.get('items', []):
            pk_ = self.add_pickup(it['kind'], it['x'] * T, it['y'] * T, it.get('price', 0))
            if pk_['kind'] == 'credits' and not pk_['val']:
                pk_['val'] = 15 + 4 * self.floor
        for i, p in enumerate(self.players):
            p.x, p.y = self.world.free_spot_near(sx + (i * 2 - 1) * 16 * (self.n_players - 1), sy, p.r)
            p.vx = p.vy = p.kvx = p.kvy = 0
            p.downed = False
            p.hp = max(p.hp, p.maxhp * 0.5)
            p.second_used = False
            p.cloak = 0
            p.invuln = 2.0
            p.burn = p.freeze = p.stun = 0
            p.last_hit = -99.0        # g.time restarts at 0 on every floor
            p.boss_touch_t = -9.0
        self.weather.forced = None
        self.season,self.year=self.weather.set_season(getattr(self,'season_mode','dynamic'),n)
        if self.weather.t > 900:          # forced weather (9999); 900 also catches a clock pinned high by an older indoor rule
            self.weather.state = 'schnee'
            self.weather.t = 20
        self.banner_t = 0.0
        self.cam = [sx - W / 2, sy - H / 2]
        self.cams = [[sx - W / 2, sy - H / 2], [sx - W / 2, sy - H / 2]]
        self.split = False
        self.show_map = False
        name = lv.get('name') or C.DISTRICTS[self.district][0]
        self.level_name = name
        self.update_objectives()
        if not self.missions:
            self.exit_open = True
        self.toast('%s, Jahr %d - %s' % (Weather.SEASON_NAMES[self.season],self.year,'die Stadt hat sich verändert' if self.season_mode=='dynamic' else 'eine lange Nacht in dieser Jahreszeit'),(170,225,255))
        if self.solo and n==1:
            self.toast('Singleplayer: 3 Klon-Chips, kleinere Festungen, Hacking schneller und sicherer.',(160,255,190))
        if n == 1:
            self.toast('Aufträge stehen oben links - gelbe Pfeile zeigen den Weg.', (255, 230, 140))
            self.toast('Klassen-Fähigkeit: F oder Shift (Tastatur), LT (Controller).', (160, 255, 190))
        for hook in list(getattr(self, 'floor_hooks', ())):
            try:
                hook(self)
            except Exception as e:
                self._hook_err(hook, e)

    def add_prop_light(self, p):
        L = PROP_LIGHT.get(p.kind)
        if not L:
            return
        col = L[3] or NEON_COLORS[p.variant % len(NEON_COLORS)]
        p.light = [p.x + L[0], p.base - 20 + L[1], L[2], col, L[4], p]
        self.lights_static.append(p.light)

    def add_pickup(self, kind, x, y, price=0, ammo=None, mod=None, sure=False):
        thin_val = 0
        if not price and not sure and kind in ('medkit', 'cookie', 'gluehwein', 'shield') \
                and random.random() > D.BAL['heal_loot_keep']:
            # B3: free healing is scarce - most of it turns into ammo or a few credits (shops still sell it)
            if random.random() < 0.5:
                kind = 'ammo'
            else:
                kind, thin_val = 'credits', 8 + 3 * getattr(self, 'floor', 1)
        if kind == 'mod' and not price:       # B: cyber-mods are rare and special (psychos, bosses, rarely elites)
            if getattr(self, '_mod_ok', 0) > 0:
                self._mod_ok -= 1
            elif random.random() > 0.1:
                kind = random.choice(LOOT_ITEMS)
        if kind == 'mod' and mod is None:
            mod = random.choice(list(D.MODS))
        if kind in D.WEAPONS and not D.WEAPONS[kind]['melee'] and ammo is None:
            ammo = D.WEAPONS[kind]['ammo']
        val = thin_val
        if kind == 'datachip':            # vault loot: stolen data, sold on the spot
            kind, val = 'credits', 60 + 12 * getattr(self, 'floor', 1)
        pk = {'kind': kind, 'x': x, 'y': y, 'price': price, 'ammo': ammo, 'mod': mod, 't': random.random() * 6, 'val': val}
        self.pickups.append(pk)
        return pk

    def drop_credits(self, x, y, amount):
        if amount <= 0:
            return
        pk = self.add_pickup('credits', x + random.uniform(-12, 12), y + random.uniform(-12, 12))
        pk['val'] = amount

    # ------------------------------------------------------------------ small helpers
    def other(self, p):
        for o in self.players:
            if o is not p:
                return o
        return None

    def sfx(self, name, x=None, y=None, vol=1.0):
        if audio is None:
            return
        try:
            pan = 0.0
            if x is not None and self.views:
                v = self.views[0]
                cx = v.camx + v.vw / 2
                d = min(math.hypot(x - (q.x), y - (q.y)) for q in self.players)
                if d > 900:
                    return
                vol *= max(0.15, 1 - d / 900)
                pan = max(-1.0, min(1.0, (x - cx) / 640)) if not self.split else 0.0
            audio.play(name, vol, pan)
        except Exception:
            pass

    def toast(self, text, color=(255, 255, 255)):
        key = text.split(':',1)[0][:28]
        self.toasts = [t for t in self.toasts if t[0].split(':',1)[0][:28] != key]
        self.toasts.append([text, color, 0.0])
        if len(self.toasts) > 5:
            self.toasts.pop(0)

    def shake(self, v):
        self.shake_v = min(10, max(self.shake_v, v * 0.6))      # calmer picture (players' wish 21:15)

    def flash(self, v, col=(1, 1, 1)):
        if v > self.flash_v:
            self.flash_v = v
            self.flash_col = col

    def puff(self, x, y, color, n=4, glow=False, up=False, speed=90, life=0.5, size=3):
        if len(self.particles) > 700:
            return
        for _ in range(n):
            a = random.random() * TAU
            s = random.random() * speed
            self.particles.append([x, y, math.cos(a) * s, math.sin(a) * s - (40 if up else 0), life * (0.5 + random.random() * 0.7), life,
                                   color, size, glow])

    def ring(self, x, y, r, color):
        self.rings.append([x, y, r, color, 0.0])

    def light_flash(self, x, y, r, color, t=0.12, intensity=1.6):
        self.flashes.append([x, y, r, color, t, t, intensity])

    def float_text(self, x, y, s, color=(255, 255, 255), size=14):
        if len(self.floats) < 60:
            self.floats.append([x + random.uniform(-8, 8), y, s, color, 0.0, size])

    def near_player(self, x, y, r):
        for p in self.players:
            if abs(p.x - x) < r and abs(p.y - y) < r:
                return True
        return False

    def violence_near(self, x, y, r):
        for vx, vy, t in self.violence:
            if abs(vx - x) < r and abs(vy - y) < r:
                return True
        return False

    def noise(self, x, y, radius, src=None, quiet=False):
        radius *= self.weather.noise_mult
        if not quiet:
            self.violence.append([x, y, 1.5])
            if len(self.violence) > 12:
                self.violence.pop(0)
        for n in self.active:
            if n.dead or n.state == 'combat' or n.st['flee'] or n.faction in ('civil', 'ally') or n.sleep > 0:
                continue
            d = math.hypot(n.x - x, n.y - y)
            if d < radius:
                if quiet:
                    if n.hostile_to_players(self) or (n.faction == 'corp' and self.world.restricted_px(x, y)):
                        if abs(ang_diff(math.atan2(y - n.y, x - n.x), n.ang)) > 1.6:   # heard behind
                            n.ang = math.atan2(y - n.y, x - n.x)
                elif n.faction in ('gang', 'corp', 'psycho') or (n.faction == 'law'):
                    if n.state != 'search':
                        n.state = 'search'
                        n.search_t = 6.0
                        n.path = None
                    n.goal = (x, y)

    def crime(self, victim):
        ev = getattr(self, 'events', None)      # area C: star-based wanted system lives in events.py
        if ev is not None:
            try:
                ev.on_crime(victim)
                return
            except Exception as e:
                print('events.on_crime failed:', e)
        if self.wanted <= 0:
            self.toast('Verbrechen beobachtet - die Polizei sucht euch!', (255, 120, 120))
        self.wanted = 25.0

    def npc_enemies(self, a, b):
        fa, fb = a.faction, b.faction
        if getattr(a, 'gang', None) is not None or getattr(b, 'gang', None) is not None or getattr(a, 'war', False):      # E: gang wars
            try:
                r = self.events.gangs.enemies(a, b)
                if r is not None:
                    return r
            except Exception:
                pass
        if fa == fb:
            return False
        if fa == 'psycho' or fb == 'psycho':
            return not (a.st['flee'] and fa != 'psycho')
        if fa == 'ally':      # allies only fight who is really hostile to the brothers (not neutrals busy with someone else)
            return not b.st['flee'] and fb in ('gang', 'corp', 'law') and b.hostile_to_players(self)
        if fb == 'ally':
            return not a.st['flee'] and fa in ('gang', 'corp', 'law') and a.hostile_to_players(self)
        if a.st['flee'] or b.st['flee']:
            return False
        pair = {fa, fb}
        return pair == {'gang', 'law'} or pair == {'gang', 'corp'}

    def bullet_hits(self, b, a):
        if a is b.owner:
            return False
        f, af = b.faction, a.faction
        if f in ('player', 'ally'):
            return af not in ('player', 'ally')
        if f == 'psycho':
            return True
        if f == 'civil':                # armed neutrals (bouncer, unhired merc, bribed guard) never hit the brothers by accident
            return af == 'psycho' or (af in ('player', 'ally') and bool(getattr(b.owner, 'provoked', False)))
        if af in ('player', 'ally', 'psycho'):
            return True
        return (f == 'gang' and af in ('corp', 'law')) or (f in ('corp', 'law') and af == 'gang')

    def nearest_enemy(self, p, rng):
        best, bd = None, rng
        for n in self.active:
            if n.dead or n.faction in ('civil', 'ally') or n.st['flee']:
                continue
            if _gang_calm(n):               # E: named gangs are no targets while neutral, paid or on the brothers' war side
                continue
            if not (n.state == 'combat' or n.faction in ('gang', 'psycho') or n.boss):
                continue
            d = math.hypot(n.x - p.x, n.y - p.y)
            if d < bd and self.world.los(p.x, p.y, n.x, n.y):
                best, bd = n, d
        return best

    def aim_assist(self, p, ang, cone):
        best, bs = None, cone
        for n in self.active:
            if n.dead or n.faction in ('civil', 'ally') or (n.st['flee'] and not n.target_mark):
                continue
            if _gang_calm(n):
                continue
            if not (n.state == 'combat' or n.faction in ('gang', 'psycho') or n.boss or n.alerted):
                continue
            dx, dy = n.x - p.x, n.y - p.y
            d = math.hypot(dx, dy)
            if d > 520 or d < 4:
                continue
            da = abs(ang_diff(math.atan2(dy, dx), ang)) + d / 4000
            if da < bs and self.world.los(p.x, p.y, n.x, n.y):
                best, bs = n, da
        if best:
            return math.atan2(best.y - 14 - (p.y - 22), best.x - p.x)
        return ang

    def open_doors_near(self, a):
        w = self.world
        tx, ty = int(a.x // T), int(a.y // T)
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            t = w.tile(tx + dx, ty + dy)
            if t == C.T_DOOR or t == C.T_DOOR_OPEN or (t == C.T_DOOR_LOCKED and not a.is_player and a.faction in ('corp', 'law') and not getattr(getattr(self,'events',None),'door_lock_t',0)>0):
                cx, cy = (tx + dx) * T + T / 2, (ty + dy) * T + T / 2
                if abs(a.x - cx) < T * 0.9 and abs(a.y - cy) < T * 0.9:
                    if w.open_door(tx + dx, ty + dy, unlock=False) or (t == C.T_DOOR_LOCKED and self._npc_door(tx + dx, ty + dy)):
                        self.sfx('door_open', cx, cy, 0.4)

    def _npc_door(self, tx, ty):
        w = self.world
        w.door_orig[(tx, ty)] = C.T_DOOR_LOCKED
        w.set_tile(tx, ty, C.T_DOOR_OPEN)
        w.door_timer[(tx, ty)] = 1.2
        return True

    # ------------------------------------------------------------------ combat
    def spawn_bullet(self, owner, x, y, ang, speed, dmg, dtype, faction, color=None, life=1.2, r=4, special=None, bounces=0, kb=120):
        if len(self.bullets) > 420:
            return None
        b = Bullet(owner, x, y, ang, speed, dmg, dtype, faction, color or D.DTYPE_COLOR.get(dtype, (255, 255, 200)), life, r, special, bounces, kb)
        self.bullets.append(b)
        return b

    def fire_weapon(self, owner, key, ang, mult=1.0, dtype=None):
        w = D.WEAPONS[key]
        isp = owner.is_player
        dt_ = dtype or w['dtype']
        ox, oy = owner.x + math.cos(ang) * 22, owner.y - 22 + math.sin(ang) * 22
        if self.world.solid_px(ox, oy + 22):
            ox, oy = owner.x, owner.y - 22
        fac = owner.faction
        sp = w['special']
        col = w['color'] if dtype is None else D.DTYPE_COLOR[dtype]
        self.light_flash(ox, oy + 16, 130 if isp else 100, col, 0.07, 1.2 if isp else 0.8)
        if getattr(self, 'cfx', None):
            self.cfx.on_fire(self, owner, key, ox, oy, ang, col)
        if isp:
            self.sfx(SHOT_SFX.get(key, 'shoot_pistol'), owner.x, owner.y, 0.7)
            self.noise(owner.x, owner.y, w['noise'], owner)
            if key in ('shotgun', 'rocket', 'railgun', 'launcher'):
                self.shake(4)
                self.mgr.rumble(owner.dev, 0.6, 120)
        else:
            self.sfx('enemy_shot' if key not in ('shotgun', 'rifle') else SHOT_SFX[key], owner.x, owner.y, 0.5)
        if sp == 'rail':
            x1, y1 = ox + math.cos(ang) * w['range'], oy + math.sin(ang) * w['range']
            self.beams.append([ox, oy, x1, y1, col, 0.25, 0.25, 5])
            if isp:                     # the beam also goes through crates, barrels, turrets ...
                for pr in self.props:
                    if pr.dead or pr.kind not in BULLET_STOP:
                        continue
                    px, py = pr.x - ox, pr.y - (oy + 22)
                    t = px * math.cos(ang) + py * math.sin(ang)
                    if 0 < t < w['range'] and abs(-px * math.sin(ang) + py * math.cos(ang)) < 22:
                        self.hurt_prop(pr, w['dmg'] * mult, owner)
            on_line = []
            for a in self.targets_for(owner):
                if isp and a.faction == 'civil' and not a.psycho:
                    continue            # spares bystanders
                # distance of actor to the segment
                px, py = a.x - ox, a.y - 14 - oy
                t = px * math.cos(ang) + py * math.sin(ang)
                if 0 < t < w['range'] and abs(-px * math.sin(ang) + py * math.cos(ang)) < a.r + 8:
                    on_line.append((t, id(a), a))
            # B2: the beam loses power with every body and behind a wall, and stops after a few targets
            on_line.sort()
            bal = D.BAL
            power = 1.0
            for i, (t, _, a) in enumerate(on_line[:bal['rail_max'] if isp else 99]):
                k = power
                if isp and not self.world.los(owner.x, owner.y, a.x, a.y):
                    k *= bal['rail_wall']
                self.hurt(a, w['dmg'] * mult * k, dt_, owner, math.cos(ang) * 300, math.sin(ang) * 300)
                if isp:
                    power *= bal['rail_falloff']
            return
        if sp == 'chain':
            hit = set()
            cx, cy, cur_ang = ox, oy, ang
            chain_m = getattr(self.weather, 'chain_mult', 1.0)      # rain: shock chains reach further
            rng = w['range'] * chain_m
            for i in range(4):
                best, bd = None, rng
                for a in self.targets_for(owner):
                    if a in hit or (isp and a.faction == 'civil' and not a.psycho):
                        continue
                    dx, dy = a.x - cx, a.y - 14 - cy
                    d = math.hypot(dx, dy)
                    if d < bd and (i > 0 or abs(ang_diff(math.atan2(dy, dx), cur_ang)) < 0.5) and self.world.los(cx, cy + 14, a.x, a.y):
                        best, bd = a, d
                if best is None and isp:        # no enemy in reach: the arc grabs a machine, barrel or crate
                    pb, pd = None, rng
                    for pr in self.props:
                        if pr.dead or pr.hp > 1e8 or pr.kind not in BULLET_STOP or pr in hit:
                            continue
                        dx, dy = pr.x - cx, pr.y - 14 - cy
                        d = math.hypot(dx, dy)
                        if d < pd and (i > 0 or abs(ang_diff(math.atan2(dy, dx), cur_ang)) < 0.45):
                            pb, pd = pr, d
                    if pb is not None:
                        hx, hy, _, _ = self.world.raycast(cx, cy + 14, math.atan2(pb.y - 14 - cy, pb.x - cx), pd)
                        if math.hypot(hx - cx, hy - (cy + 14)) > pd - 40:
                            self.beams.append([cx, cy, pb.x, pb.y - 24, col, 0.14, 0.14, 3, True])
                            self.hurt_prop(pb, w['dmg'] * mult, owner)
                            hit.add(pb)
                            cx, cy = pb.x, pb.y - 14
                            rng = 190 * chain_m
                            continue
                if best is None:
                    if i == 0:
                        hx, hy, _, _ = self.world.raycast(ox, oy + 16, ang, rng * 0.7)
                        self.beams.append([ox, oy, hx, hy - 16, col, 0.12, 0.12, 2, True])
                    break
                self.beams.append([cx, cy, best.x, best.y - 14, col, 0.14, 0.14, 3, True])
                self.hurt(best, w['dmg'] * mult * (0.8 ** i), dt_, owner, 0, 0)
                hit.add(best)
                cx, cy = best.x, best.y - 14
                rng = 190 * chain_m
            return
        speed = w['speed']
        spread = w['spread']
        life = w['range'] / max(1, speed)
        dmg = w['dmg'] * mult
        if not isp:
            speed = min(speed * D.CALM['proj_mult'], D.CALM['proj_cap'])      # calm pass: slow enough to see and side-step
            spread += 3
            life = D.CALM['proj_range'] / speed
        special, bounces, r = None, 0, 4
        if sp == 'pierce':
            special = 'pierce'
        elif sp == 'rocket':
            special, r = 'rocket', 6
        elif sp == 'bounce_nade':
            special, bounces, r, life = 'nade', 3, 6, 1.15
        elif sp == 'sleep':
            special = 'sleep'
        elif sp == 'freeze':
            special = 'freeze'
        elif sp == 'flame':
            special, r = 'flame', 7
        elif sp == 'ricochet':
            special, bounces, r = 'saw', 4, 6
        elif sp == 'gift':
            special, r = 'gift', 7
        if isp and owner.has('ricochet') and bounces == 0 and special in (None, 'pierce'):
            bounces = 1
        n_pel = w['pellets']
        if not isp and n_pel > 1:           # calm pass: enemy shotguns throw 4 heavy pellets instead of 7 light ones
            n_pel = (n_pel + 1) // 2
            dmg *= 1.4
            spread *= 0.75
        for _ in range(n_pel):
            a = ang + math.radians(random.uniform(-spread, spread))
            s = speed * (random.uniform(0.85, 1.1) if w['pellets'] > 1 or sp == 'flame' else 1)
            b = self.spawn_bullet(owner, ox, oy, a, s, dmg, dt_, fac, col, life, r, special, bounces, w['kb'])
            if b and sp == 'breach':
                b.special = 'breach'

    def targets_for(self, owner):
        """actors an attack of `owner` can hurt"""
        out = []
        if owner.is_player or owner.faction == 'ally':
            for n in self.active:
                if not n.dead and n.faction != 'ally':
                    out.append(n)
        else:
            for p in (self.players if (owner.faction != 'civil' or getattr(owner, 'provoked', False)) else ()):
                if not p.downed:
                    out.append(p)
            for n in self.active:
                if n is not owner and not n.dead and (owner.faction == 'psycho' or self.npc_enemies(owner, n)):
                    out.append(n)
        return out

    def melee_attack(self, owner, key, ang, mult=1.0, dtype=None):
        w = D.WEAPONS[key]
        dt_ = dtype or w['dtype']
        isp = owner.is_player
        reach = w['reach'] + owner.r
        if isp and owner.has('melee'):
            reach *= 1.3
        lunge = isp and getattr(owner, 'lunge', False)
        if lunge:
            reach *= 1.45
        owner.swing = 0.16
        owner.swing_key = key
        half = math.radians(w['arc']) / 2
        if isp and getattr(self, 'cfx', None):      # B7: every swing of a brother is visible, also into thin air
            self.cfx.on_swing(self, owner, ang, reach, half, w['color'])
        self.sfx('katana' if dt_ == 'blade' else 'melee_swing', owner.x, owner.y, 0.5)
        if isp and w['noise'] > 100:
            self.noise(owner.x, owner.y, w['noise'], owner)
        hit_any = False
        for a in self.targets_for(owner):
            dx, dy = a.x - owner.x, a.y - owner.y
            d = math.hypot(dx, dy)
            if d < reach + a.r and (d < 20 or abs(ang_diff(math.atan2(dy, dx), ang)) < half):
                if not self.world.los(owner.x, owner.y, a.x, a.y):
                    continue
                hit_any = True
                kb = w['kb'] * (2.0 if lunge else 1) + (240 if lunge else 0)
                dealt = self.hurt(a, w['dmg'] * mult, dt_, owner, dx / (d or 1) * kb, dy / (d or 1) * kb, melee=True, special=w['special'])
                if not isp and 'vampir' in getattr(owner, 'affixes', ()):
                    owner.hp = min(owner.maxhp, owner.hp + dealt * 0.5)
                if not isp and 'frost' in getattr(owner, 'affixes', ()):
                    a.chill = 2.0
        if hit_any:
            self.sfx('melee_hit', owner.x, owner.y, 0.6)
            if isp:
                self.shake(2.5)
        # props + tiles in front
        fx, fy = owner.x + math.cos(ang) * reach * 0.75, owner.y + math.sin(ang) * reach * 0.75
        tile_dmg = {'demolish': 80, 'saw': 9, 'breach': 30}.get(w['special'], 0)
        for px, py in ((fx, fy), (owner.x + math.cos(ang) * 26, owner.y + math.sin(ang) * 26)):
            tx, ty = int(px // T), int(py // T)
            t = self.world.tile(tx, ty)
            if t in (C.T_WINDOW, C.T_DOOR, C.T_DOOR_LOCKED):
                if t == C.T_DOOR_LOCKED and not tile_dmg:      # light melee: last resort, slow and very loud (no soft-lock)
                    if isp:
                        if getattr(self, 'cfx', None):
                            self.cfx.locked(self, tx, ty, owner)
                        self.world.damage_tile(tx, ty, max(2.0, w['dmg'] * 0.18), True)
                        self.sfx('door_bash', px, py, 0.6)
                        self.noise(px, py, 420, owner)
                    break
                self.world.damage_tile(tx, ty, max(tile_dmg, w['dmg'] * 0.6), bool(tile_dmg))
                if t != C.T_WINDOW:
                    self.sfx('door_bash', px, py, 0.6)
                    if isp:
                        self.noise(px, py, 260, owner)
                break
            if t == C.T_WALL and tile_dmg and isp:
                self.world.damage_tile(tx, ty, tile_dmg)
                break
            pr = self.prop_at.get((tx, ty))
            if pr and not pr.dead and isp:
                self.hurt_prop(pr, w['dmg'] * mult, owner)
                break
        if w['special'] == 'demolish' and isp:
            self.ring(fx, fy, 60, (255, 200, 120))
            self.shake(5)

    def hurt(self, t, dmg, dtype, src=None, kx=0, ky=0, dot=False, melee=False, special=None):
        """central damage function; returns the damage dealt"""
        if t.dead:
            return 0
        if isinstance(t, Prop):
            self.hurt_prop(t, dmg, src)
            return dmg
        if t.is_player:
            if t.invuln > 0 or t.downed:
                return 0
            if t is src and dtype == 'fire' and t.cls == 'pyro':
                return 0
            dmg0 = dmg
            if t.cls == 'tank':
                dmg *= 0.75
            if t.has('armor'):
                dmg *= 0.8
            if t.has('brother'):
                o = self.other(t)
                if o and not o.downed and math.hypot(o.x - t.x, o.y - t.y) < 260:
                    dmg *= 0.85
            dmg = max(dmg, dmg0 * (1.0 - D.BAL['dr_cap']))      # B3: stacked armour has diminishing returns
            if dtype == 'explosive':
                dmg *= 0.5 if t.cls == 'pyro' else 1.0
            if src is not None and getattr(src, 'is_player', False) and src is not t:
                if melee or dot or dtype in ('fire', 'tranq', 'cryo'):
                    return 0        # friendly fire: only bullets and explosions, at 25%
                dmg *= 0.25
            if t.shield > 0:
                ab = min(t.shield, dmg)
                t.shield -= ab
                dmg -= ab
            t.hp -= dmg
            t.last_hit = self.time
            if not dot and not melee and src is not None and not getattr(src, 'is_player', False) and getattr(src, 'affixes', None):
                if 'vampir' in src.affixes:         # elite affixes also work for ranged elites
                    src.hp = min(src.maxhp, src.hp + dmg * 0.5)
                if 'frost' in src.affixes:
                    t.chill = max(t.chill, 2.0)
            if not dot:
                t.hurt_t = 0.5
                t.flash = 0.1
                t.knock(kx * 0.6, ky * 0.6)
                self.sfx('hurt', t.x, t.y, 0.7)
                self.mgr.rumble(t.dev, 0.7, 160)
                self.shake(3)
                if dtype == 'fire':
                    t.burn = max(t.burn, 1.5)
                    t.burn_src = src
                if melee and t.has('thorns') and src is not None and not src.dead:
                    self.hurt(src, 14, 'shock', t)
            if t.hp <= 0:
                if t.has('second') and not t.second_used:
                    t.second_used = True
                    t.hp = t.maxhp * 0.4
                    t.invuln = 1.5
                    self.toast('%s: Zweites Herz schlägt an!' % t.name, (255, 120, 180))
                    self.sfx('revive', t.x, t.y)
                else:
                    t.hp = 0
                    t.downed = True
                    t.revive = 0
                    t.cloak = 0
                    self.sfx('downed', t.x, t.y)
                    self.toast('%s ist am Boden!' % t.name, (255, 90, 90))
            return dmg
        # ---------------- NPC
        n = t
        mult = D.DTYPES[dtype][D.BODY[n.body]]
        if getattr(src, 'psycho', False) and (n.faction == 'civil' or n.st['flee']):
            dmg *= 1.85       # residents are in real danger, not background decoration
            src.psycho_rampage = True
        if n.psycho and not dot:
            if getattr(n, 'psycho_dodge_t', 0) > 0 and not melee:
                dmg *= 0.35   # Sandevistan window: announced, short, melee still lands
                if random.random() < 0.5:
                    self.float_text(n.x, n.y - 58, 'AUSGEWICHEN', (120, 240, 255), 11)
            elif getattr(n, 'psycho_ability', '') == 'schockwelle' and dtype not in ('explosive', 'shock'):
                dmg *= 0.84   # plated heavy psycho: shock/explosive are the counter
        srcp = src is not None and getattr(src, 'is_player', False)
        n.killed_by_player = bool(srcp)
        ally_src = src is not None and not srcp and getattr(src, 'faction', None) == 'ally'
        if ally_src:
            # B4: allies never start a war with neutrals (police that is not hunting the brothers, calm guards, bystanders) ...
            if not n.psycho and (n.faction == 'civil' or n.st['flee'] or (n.faction in ('law', 'corp') and not n.hostile_to_players(self))):
                return 0
            dmg *= D.BAL['ally_dmg']        # ... and they help, they do not carry the fight
        if n.boss and not dot and getattr(n, 'b_guard', None):
            dmg *= D.BAL['boss_guard_dr']   # B5: shield elves alive - most of the damage is absorbed
            if self.time - getattr(n, 'guard_msg', -9.0) > 1.2:
                n.guard_msg = self.time
                self.float_text(n.x, n.y - 70, 'ABGESCHIRMT - erst die Wichtel!', (110, 170, 255), 14)
                self.puff(n.x, n.y - 24, (110, 170, 255), 6, glow=True)
        if n.freeze > 0 and (melee or dtype in ('blunt', 'blade', 'explosive')) and not n.boss:
            mult *= 3.0
            n.freeze = 0
            self.puff(n.x, n.y - 20, (190, 230, 255), 14, glow=True, speed=220)
            self.sfx('glass', n.x, n.y, 0.7)
            self.float_text(n.x, n.y - 54, 'ZERSPLITTERT!', (190, 230, 255), 13)
        if n.sleep > 0:
            mult *= 2.0
        if srcp and n.state != 'combat' and not n.st['flee'] and not dot and not n.boss:
            mult *= 3.0 if (src.cls == 'ghost' or special == 'deflect') else 2.0
            self.float_text(n.x, n.y - 54, 'HINTERHALT!', (255, 230, 120), 13)
        if dtype == 'tranq':
            if n.body != 'robot' and not n.boss and not n.psycho:
                n.sleep = 14.0 if n.body == 'flesh' else 7.0
                n.state = 'calm'
                n.target = None
                self.float_text(n.x, n.y - 50, 'zzz', (160, 255, 160))
            else:
                self.float_text(n.x, n.y - 50, 'IMMUN', (160, 160, 160), 12)
            n.flash = 0.08
            if n.sleep <= 0:
                n.on_hit(self, src)
            return 0
        dmg *= mult
        if n.shield > 0 and not dot:
            ab = min(n.shield, dmg)
            n.shield -= ab
            dmg -= ab
            self.puff(n.x, n.y - 20, (110, 170, 255), 3, glow=True)
        n.hp -= dmg
        n.last_hit = self.time
        if not dot:
            n.flash = 0.13
            if not n.boss:
                kq = 1.5 if n.body == 'flesh' else 0.8 if n.body == 'armor' else 1.15
                n.knock(kx * kq, ky * kq)
            if getattr(self, 'cfx', None):          # number, particles by body type, stagger, hit sound, hit-stop
                self.cfx.on_hit(self, n, dmg, mult, dtype, src, kx, ky, melee)
            else:
                col = (255, 235, 90) if mult > 1.25 else (150, 150, 160) if mult < 0.75 else (255, 255, 255)
                if dmg >= 1:
                    self.float_text(n.x, n.y - 44, ('%d!' if mult > 1.25 else '%d') % round(dmg), col, 15 if mult > 1.25 else 13)
                self.puff(n.x, n.y - 18, (200, 30, 40) if n.body == 'flesh' else (255, 200, 90), 3, glow=n.body != 'flesh')
            # status effects
            if dtype == 'fire':
                # the flamethrower builds the burn up puff by puff, other fire sets it at once
                n.burn = min(2.0, max(n.burn, 0.0) + 0.12) if special == 'flame' else max(n.burn, 2.5)
                n.burn_src = src
            elif dtype == 'cryo' or (srcp and src.has('frost') and random.random() < 0.1):
                if n.boss or n.psycho:
                    n.slow = 2.0
                else:
                    n.chill += 0.9
                    if n.chill > 2.2 or (special == 'freeze' and melee) or dtype != 'cryo':     # Frostkern proc freezes
                        n.freeze = 4.0
                        n.chill = 0
                        self.sfx('freeze', n.x, n.y, 0.6)
            elif dtype == 'shock':
                n.stun = max(n.stun, (1.1 if n.body == 'robot' else 0.45) * (0.3 if n.boss else 1) * (0.4 if ally_src else 1))
            if srcp and src.has('frost'):
                n.slow = 1.5
            if special == 'stun' and not n.boss:
                n.stun = max(n.stun, D.BAL['ally_stun'] if ally_src else 0.7)
            n.on_hit(self, src)
        if n.hp <= 0:
            self.kill(n, src, melee)
        return dmg

    def kill(self, n, src, melee=False):
        n.dead = True
        if getattr(self, 'cfx', None):
            self.cfx.pre_kill(self, n, src, melee)      # body is thrown back, death effects, kill confirm
        srcp = src is not None and getattr(src, 'is_player', False)
        robot = n.body == 'robot'
        self.sfx('robot_death' if robot else 'npc_death', n.x, n.y, 0.7)
        self.puff(n.x, n.y - 16, (255, 190, 80) if robot else (190, 20, 30), 12, glow=robot, speed=160)
        try:
            self.world.stamp(gfx.decal('robot_parts' if robot else 'blood', random.randrange(3)), n.x, n.y + 4)
            if not n.boss and n.kind != 'drone':
                self.world.stamp(gfx.corpse(n.kind), n.x, n.y)
        except Exception:
            pass
        if n.faction != 'civil' or n.psycho:
            self.kills += 1
            self.total_kills += 1
        lo, hi = n.st['credits']
        cr = random.randint(lo, hi) if hi else 0
        if n.psycho:
            cr += 60
            if random.random() < 0.4:           # implants stay special: about 2 of 5 psychos carry a usable one
                self._mod_ok = 1
                self.add_pickup('mod', n.x, n.y)
                self.toast('Cyberpsycho ausgeschaltet! Er hinterlässt ein Implantat.', (255, 220, 90))
            else:
                cr += 60 + 15 * self.floor
                self.add_pickup(self.random_weapon(2), n.x, n.y)
                self.toast('Cyberpsycho ausgeschaltet! Sein Implantat ist durchgebrannt - Waffe und Credits bleiben.', (255, 220, 90))
            self.sfx('mission_done', None, None, 0.7)
        if cr:
            self.drop_credits(n.x, n.y, cr)
        if n.drops:
            self.add_pickup(n.drops, n.x + 10, n.y + 6)
        elif n.kind in COMBAT_KINDS:
            r = random.random()
            early = self.floor <= D.BAL['early_floors']         # B7: the first floors give a little more ammo and enemy guns
            am = D.BAL['early_ammo'] if early else 0.16
            if r < am:
                self.add_pickup('ammo', n.x, n.y + 8)
            elif r < am + 0.06:
                self.add_pickup(random.choice(LOOT_ITEMS), n.x, n.y + 8)
            elif r < am + (0.15 if early else 0.11) and n.weapon and n.weapon not in ('fist', 'pistol'):
                self.add_pickup(n.weapon, n.x, n.y + 8)
            elif n.affixes and r < 0.5:
                self.add_pickup(self.random_weapon(1), n.x, n.y + 8)
            elif n.affixes and r > 0.975:       # elites very rarely carry an implant
                self._mod_ok = 1
                self.add_pickup('mod', n.x, n.y + 8)
        if 'feuer' in n.affixes:
            self.explode(n.x, n.y, 75, 22, n)
        if 'frost' in n.affixes:
            self.ring(n.x, n.y, 120, (170, 230, 255))
            for p in self.players:
                if math.hypot(p.x - n.x, p.y - n.y) < 120:
                    p.chill = 3.0
        if srcp:
            src.kills += 1
            if melee and not src.downed and self.total_time - getattr(src, 'killheal_t', -99.0) >= D.BAL['killheal_cd']:
                heal_ = 0                   # B3: heal-on-kill is small and at most once every 2 s (no saw-through-a-crowd refill)
                if src.has('vamp'):
                    heal_ += D.BAL['vamp_heal']
                if D.WEAPONS[src.melee]['special'] == 'lifesteal':
                    heal_ += D.BAL['lifesteal_heal']
                if heal_ and src.hp < src.maxhp:
                    src.killheal_t = self.total_time
                    src.hp = min(src.maxhp, src.hp + heal_)
                    self.float_text(src.x, src.y - 56, '+%d' % heal_, (220, 60, 90), 12)
            if src.has('boom') and random.random() < 0.2:
                self.explode(n.x, n.y, 70, 30, src)
        if n.boss:
            self._mod_ok = 1            # a boss always leaves exactly one implant
            self.boss_dead(n)
            self._mod_ok = 0
        if n.faction in ('civil','law') and srcp and not n.psycho and not getattr(n,'crime_hostile',False):
            self.crime(n)
        if getattr(src, 'psycho', False) and (n.faction == 'civil' or n.st['flee']):
            src.psycho_kills = getattr(src, 'psycho_kills', 0) + 1
            src.psycho_rampage = True
            ev = getattr(self, 'events', None)
            if ev is not None and hasattr(ev, 'on_psycho_kill'):
                try: ev.on_psycho_kill(src, n)
                except Exception as e: print('events.on_psycho_kill failed:', e)
        self.check_missions()

    def random_weapon(self, bonus=0):
        tier = 1
        r = random.random() + self.floor * 0.035 + bonus * 0.15
        if r > 1.0:
            tier = 3
        elif r > 0.6:
            tier = 2
        pool = [k for k, w in D.WEAPONS.items() if w['tier'] == tier] or ['smg']
        return random.choice(pool)

    def hurt_prop(self, p, dmg, src=None):
        if p.dead or p.hp > 1e8:
            if p.kind == 'safe' and not p.used and dmg >= 45:
                self.open_safe(p, None)
            return
        p.hp -= dmg
        p.flash = 0.08
        if p.hp > 0:
            return
        p.dead = True
        for c in p.cells:
            self.world.block[c[1]][c[0]] = max(0, self.world.block[c[1]][c[0]] - 1)
            if self.prop_at.get(c) is p:
                del self.prop_at[c]
        if getattr(p, 'light', None) in self.lights_static:
            self.lights_static.remove(p.light)
        self.puff(p.x, p.base - 16, (150, 120, 90), 10, speed=150)
        k = p.kind
        if k in ('barrel', 'car'):
            self.explode(p.x, p.base - 14, 120 if k == 'barrel' else 140, 60, src)
        elif k == 'generator':
            self.explode(p.x, p.base - 14, 80, 25, src)
            self.check_missions()
        elif k == 'crate':
            self.sfx('wall_break', p.x, p.y, 0.5)
            r = random.random()
            if r < 0.3:
                self.drop_credits(p.x, p.y, random.randint(4, 14))
            elif r < 0.45:
                self.add_pickup('ammo', p.x, p.y)
            elif r < 0.55:
                self.add_pickup(random.choice(LOOT_ITEMS), p.x, p.y)
        elif k == 'snowman':
            self.puff(p.x, p.base - 20, (240, 245, 255), 16, speed=140)
            if random.random() < 0.5:
                self.add_pickup('cookie', p.x, p.y)
        elif k in ('vending', 'atm'):
            self.drop_credits(p.x, p.y + 20, random.randint(8, 20))
            self.sfx('robot_death', p.x, p.y, 0.5)
        elif k in ('turret', 'camera', 'terminal', 'server'):
            self.sfx('robot_death', p.x, p.y, 0.6)
            self.puff(p.x, p.base - 20, (255, 220, 120), 10, glow=True)
        else:
            self.sfx('wall_break', p.x, p.y, 0.4)

    def explode(self, x, y, radius, dmg, src=None, hurt_tiles=True, dtype='explosive'):
        srcp = src is not None and getattr(src, 'is_player', False)
        if srcp and src.has('boom'):
            radius *= 1.35
        self.sfx('explosion_big' if radius > 110 else 'explosion', x, y, 1.0)
        self.shake(min(14, radius / 10))
        self.light_flash(x, y, radius * 3, (255, 190, 100), 0.35, 2.2)
        self.ring(x, y, radius, (255, 200, 120))
        self.puff(x, y, (255, 200, 90), 14, glow=True, speed=radius * 2.4, life=0.5, size=4)      # calm pass: fewer particles
        self.puff(x, y, (90, 85, 85), 8, speed=radius * 1.2, life=0.9, size=5)
        if getattr(self, 'cfx', None):
            self.cfx.on_explode(self, x, y, radius)
        try:
            sc = gfx.decal('scorch')
            self.world.stamp(sc, x, y, 170)
        except Exception:
            pass
        self.noise(x, y, 600, src)
        w = self.world
        if hurt_tiles:
            tr = int(radius // T) + 1
            cx, cy = int(x // T), int(y // T)
            for ty in range(cy - tr, cy + tr + 1):
                for tx in range(cx - tr, cx + tr + 1):
                    d = math.hypot(tx * T + T / 2 - x, ty * T + T / 2 - y)
                    if d < radius + 10:
                        if w.tile(tx, ty) in (C.T_WALL, C.T_WINDOW, C.T_DOOR, C.T_DOOR_LOCKED):
                            w.damage_tile(tx, ty, 60 + 160 * (1 - d / (radius + 10)), True)
        for p in self.props:
            if not p.dead and abs(p.x - x) < radius + 20 and abs(p.y - y) < radius + 20:
                d = math.hypot(p.x - x, p.y - y)
                if d < radius + 16:
                    if p.kind == 'barrel' and p.hp < 1e8:
                        p.hp = 0.01
                        self.zones.append([p.x, p.y, 0, 0.12 + random.random() * 0.15, src, 'fuse', p])
                    else:
                        self.hurt_prop(p, dmg * (1 - d / (radius + 40)) * 1.5, src)
        for a in list(self.players) + self.active:
            if a.dead or (a is src and not srcp):
                continue
            if src is not None and not srcp and not a.is_player and a.faction == src.faction:
                continue
            d = math.hypot(a.x - x, a.y - y)
            if d < radius + a.r:
                f = 1 - 0.6 * d / (radius + a.r)
                ffk = 1.0 if (not a.is_player or (srcp and a is not src)) else 0.45      # brother: 25% in hurt(); own blast: 45%
                self.hurt(a, dmg * f * ffk, dtype, src, (a.x - x) / (d or 1) * 420, (a.y - y) / (d or 1) * 420)

    def emp(self, x, y, src):
        self.sfx('emp', x, y, 1.0)
        self.ring(x, y, 210, (140, 200, 255))
        self.light_flash(x, y, 420, (140, 200, 255), 0.3, 2.0)
        for n in self.active:
            if not n.dead and math.hypot(n.x - x, n.y - y) < 210 and n.body == 'robot':
                n.stun = 1.5 if n.boss else 5.0
                self.hurt(n, 30, 'shock', src)
        for p in self.props:
            if not p.dead and math.hypot(p.x - x, p.y - y) < 230 and p.kind in ('turret', 'camera'):
                p.disabled = 20.0
        self.unlock_doors(x, y, 190)

    def unlock_doors(self, x, y, radius):
        w = self.world
        n = 0
        tr = int(radius // T) + 1
        cx, cy = int(x // T), int(y // T)
        for ty in range(cy - tr, cy + tr + 1):
            for tx in range(cx - tr, cx + tr + 1):
                if w.tile(tx, ty) == C.T_DOOR_LOCKED and math.hypot(tx * T + T / 2 - x, ty * T + T / 2 - y) < radius:
                    w.set_tile(tx, ty, C.T_DOOR)
                    n += 1
        return n

    def charge_step(self, p, dt):
        a = p.ang
        sp = 640
        nx, ny = p.x + math.cos(a) * 30, p.y + math.sin(a) * 30
        tx, ty = int(nx // T), int(ny // T)
        t = self.world.tile(tx, ty)
        if t in (C.T_WALL, C.T_WINDOW, C.T_DOOR, C.T_DOOR_LOCKED):
            self.world.damage_tile(tx, ty, 999)
            self.shake(6)
        pr = self.prop_at.get((tx, ty))
        if pr and not pr.dead:
            self.hurt_prop(pr, 200, p)
        p.x, p.y, hx, hy = self.world.move(p.x, p.y, math.cos(a) * sp * dt, math.sin(a) * sp * dt, p.r * 0.8)
        p.vx, p.vy = math.cos(a) * 200, math.sin(a) * 200
        self.puff(p.x, p.y - 10, (255, 170, 80), 2, glow=True)
        for n in self.active:
            if not n.dead and n.faction != 'ally' and math.hypot(n.x - p.x, n.y - p.y) < 34 + n.r and n.flash <= 0:
                self.hurt(n, 45, 'blunt', p, math.cos(a) * 700, math.sin(a) * 700, melee=True)

    def boss_crush(self, b):
        w = self.world
        r = b.r
        for ty in range(int((b.y - r) // T), int((b.y + r) // T) + 1):
            for tx in range(int((b.x - r) // T), int((b.x + r) // T) + 1):
                t = w.tile(tx, ty)
                if t in (C.T_WALL, C.T_WINDOW, C.T_DOOR, C.T_DOOR_LOCKED):
                    w.damage_tile(tx, ty, 999)
                pr = self.prop_at.get((tx, ty))
                if pr and not pr.dead:
                    self.hurt_prop(pr, 999, b)
        # bosses fly over props collision-wise but must not get stuck in steel
        if not w.box_free(b.x, b.y, r * 0.7, True):
            b.x, b.y = w.free_spot_near(b.x, b.y, r * 0.7)

    def boss_intro(self, b):
        self.sfx('boss_roar', None, None, 1.0)
        self.shake(8)
        self.toast('%s erwacht!' % b.name, (255, 90, 90))

    def boss_summon(self, b, n):
        self.sfx('alarm', None, None, 0.6)
        self.toast('%s ruft Verstärkung!' % b.name, (255, 160, 90))
        for i in range(n + (1 if self.n_players > 1 else 0)):
            x = y = None
            for _try in range(10):          # calm pass: adds arrive away from the brothers and need a moment to boot up
                a = random.random() * TAU
                rr = 170 + 12 * _try
                x, y = self.world.free_spot_near(b.x + math.cos(a) * rr, b.y + math.sin(a) * rr, 10)
                if all(math.hypot(p.x - x, p.y - y) > 260 for p in self.players):
                    break
            q = NPC(self, {'kind': 'elfbot' if (b.kind == 'nikolaus' or i % 2) else 'thug', 'x': x / T, 'y': y / T, 'behavior': 'wander'})
            q.alerted = q.provoked = True
            q.faction = b.faction           # adds fight for their boss, not against him (thugs are 'gang' by default)
            q.stun = 1.6 + 0.3 * i
            q.summoned = True
            self.npcs.append(q)
            self.ring(x, y, 44, (255, 90, 90))

    def boss_dead(self, b):
        self.shake(16)
        self.flash(1.0)
        for i in range(6):
            a = random.random() * TAU
            self.zones.append([b.x + math.cos(a) * 60, b.y + math.sin(a) * 60, 0, 0.2 + i * 0.22, None, 'boom', None])
        self.drop_credits(b.x, b.y, 150)
        self.add_pickup('mod', b.x - 30, b.y + 20)
        self.add_pickup('mod', b.x + 30, b.y + 20)
        self.add_pickup(self.random_weapon(3), b.x, b.y + 40)
        cmax = getattr(self,'chips_max',getattr(D, 'CHIPS_MAX', 2))
        if self.continues < cmax:           # B6: a boss repairs ONE used chip - never more than the two of a run
            self.continues += 1
            self.toast('%s ist Schrott! Ein Klon-Chip ist repariert (%d/%d).' % (b.name, self.continues, cmax), (255, 220, 90))
        else:
            self.toast('%s ist Schrott!' % b.name, (255, 220, 90))
        for n in self.npcs:
            if not n.dead and n.kind == 'elfbot' and n.provoked:
                n.stun = 99

    def buy_chip(self, price):
        """B6: the one clone chip a run can buy back (street doc). True = bought; False = nothing happened (a float text says why)."""
        cmax = getattr(self,'chips_max',getattr(D, 'CHIPS_MAX', 2))
        p = next((q for q in self.players if not q.downed), self.players[0])
        why = None
        if getattr(self, 'chip_bought', False):
            why = 'Nur ein Chip pro Lauf'
        elif self.continues >= cmax:
            why = 'Chips sind voll (%d)' % cmax
        elif self.credits < price:
            why = 'Zu teuer! (%d Cr)' % price
        if why:
            self.sfx('deny', p.x, p.y)
            self.float_text(p.x, p.y - 60, why, (255, 150, 120))
            return False
        self.credits -= price
        self.continues += 1
        self.chip_bought = True
        self.sfx('buy', p.x, p.y)
        self.toast('Klon-Chip gekauft (%d/%d) - mehr gibt es in diesem Lauf nicht.' % (self.continues, cmax), (255, 220, 120))
        return True

    def can_buy_chip(self):
        return (not getattr(self, 'chip_bought', False)) and self.continues < getattr(self,'chips_max',getattr(D, 'CHIPS_MAX', 2))

    def setback(self):
        """B6: both brothers down, no chip left - the run is thrown back ONE floor (new layout, 60 % health, half the credits).
        Returns True if it happened; False = no setback left (or floor 1): game over."""
        if getattr(self, 'setbacks', 0) >= getattr(D, 'SETBACKS_MAX', 2) or self.floor <= 1:
            return False
        self.setbacks = getattr(self, 'setbacks', 0) + 1
        target = self.floor - 1
        lost = self.credits - self.credits // 2
        self.credits //= 2
        self.seed += 100003 * self.setbacks         # the floor comes back with a new layout
        if not hasattr(self, 'no_offer'):
            self.no_offer = set()
        self.no_offer.add(target)
        self.load_floor(target)                     # resets boss, missions, alarm ...; telemetry wraps it and logs the new floor
        for p in self.players:
            p.downed = False
            p.revive = 0
            p.hp = p.maxhp * 0.6
            p.shield = 0.0
            p.invuln = 3.0
            p.acd = 0.0
        left = getattr(D, 'SETBACKS_MAX', 2) - self.setbacks
        self.flash(1.0)
        self.sfx('revive', None, None, 0.8)
        self.toast('Zurückgeworfen auf Ebene %d' % target, (255, 120, 120))
        self.toast('Kein Klon-Chip mehr: %d Credits verloren. %s' % (
            lost, ('Das geht noch %d mal gut.' % left) if left else 'Beim nächsten Mal ist Schluss.'), (255, 200, 150))
        return True

    def psycho_seen(self, n):
        if not self.psycho_announced:
            self.psycho_announced = True
            self.toast('WARNUNG: CYBERPSYCHO in der Nähe!', (255, 60, 60))
            self.sfx('alarm', None, None, 0.7)
            self.flash(0.3, (1, 0.1, 0.1))

    # ------------------------------------------------------------------ abilities + items
    def use_ability(self, p):
        ab = p.cdef['ability']
        p.acd = p.cdef['cd']
        a = p.ang
        if not getattr(p, 'ab_hint', True):         # B7: the first use explains what the ability is for
            p.ab_hint = True
            hint = getattr(D, 'ABILITY_HINT', {}).get(p.cls)
            if hint:
                self.toast('%s - %s' % (p.name, hint), (160, 255, 190))
        if ab == 'dash':
            self.sfx('ability_dash', p.x, p.y)
            x0, y0 = p.x, p.y
            bosses = [n for n in self.active if n.boss and not n.dead]
            for _ in range(11):
                nx, ny = p.x + math.cos(a) * 17, p.y + math.sin(a) * 17
                hitb = next((n for n in bosses if math.hypot(n.x - nx, n.y - ny) < n.r + p.r), None)
                if hitb is not None:                # B5: no free pass through a boss - the courier bounces off and he answers
                    hitb.b_punish = True
                    p.knock(-math.cos(a) * 260, -math.sin(a) * 260)
                    self.float_text(p.x, p.y - 62, 'ABGEPRALLT!', (255, 170, 110), 15)
                    self.ring(nx, ny, 40, (255, 170, 110))
                    break
                if self.world.box_free(nx, ny, p.r * 0.8):
                    p.x, p.y = nx, ny
                else:
                    break
            p.invuln = max(p.invuln, 0.35)
            self.beams.append([x0, y0 - 20, p.x, p.y - 20, (90, 240, 255), 0.3, 0.3, 6])
            for n in self.active:
                if n.dead or n.faction == 'ally':
                    continue
                # distance to dash segment
                px, py = n.x - x0, n.y - y0
                t = max(0, min(1, (px * (p.x - x0) + py * (p.y - y0)) / (((p.x - x0) ** 2 + (p.y - y0) ** 2) or 1)))
                if math.hypot(x0 + (p.x - x0) * t - n.x, y0 + (p.y - y0) * t - n.y) < 34 and not n.st['flee']:
                    self.hurt(n, 22, 'shock', p)
        elif ab == 'hack':
            HR = 380                    # generous radius; every hacked system gets a visible data beam
            hcol = (220, 90, 255)
            self.sfx('hack_done', p.x, p.y)
            self.ring(p.x, p.y, HR, hcol)
            self.ring(p.x, p.y, HR * 0.5, (255, 170, 255))
            self.light_flash(p.x, p.y, 420, hcol, 0.3, 1.6)

            def beam(x1, y1, x0=None, y0=None):
                self.beams.append([p.x if x0 is None else x0, (p.y - 24) if y0 is None else y0, x1, y1, hcol, 0.5, 0.5, 3, True])
                self.puff(x1, y1, hcol, 7, glow=True, speed=130)
            cnt = 0
            w_ = self.world
            tr = int(HR // T) + 1
            cx_, cy_ = int(p.x // T), int(p.y // T)
            for ty in range(cy_ - tr, cy_ + tr + 1):
                for tx in range(cx_ - tr, cx_ + tr + 1):
                    if w_.tile(tx, ty) == C.T_DOOR_LOCKED and math.hypot(tx * T + T / 2 - p.x, ty * T + T / 2 - p.y) < HR:
                        w_.set_tile(tx, ty, C.T_DOOR)
                        beam(tx * T + T / 2, ty * T + T / 2 - 20)
                        self.float_text(tx * T + T / 2, ty * T - 10, 'ENTRIEGELT', hcol, 12)
                        cnt += 1
            for pr in self.props:
                if pr.dead or math.hypot(pr.x - p.x, pr.y - p.y) > HR:
                    continue
                c0 = cnt
                if pr.kind == 'turret' and not pr.ally:
                    pr.ally = True
                    pr.disabled = 0
                    cnt += 1
                elif pr.kind == 'camera' and pr.disabled < 900:
                    pr.disabled = 999
                    cnt += 1
                elif pr.kind == 'safe' and not pr.used:
                    self.open_safe(pr, p)
                    cnt += 1
                elif pr.kind == 'atm' and not pr.used:
                    pr.used = True
                    self.drop_credits(pr.x, pr.y + 26, 40 + 8 * self.floor)
                    cnt += 1
                elif pr.kind == 'vending' and not pr.used:
                    pr.used = True
                    self.add_pickup(random.choice(LOOT_ITEMS), pr.x, pr.y + 30)
                    cnt += 1
                if cnt > c0:
                    beam(pr.x, pr.y - 24)
            hacked = []
            for n in self.active:
                if n.dead or n.body != 'robot' or n.faction == 'ally':
                    continue
                d = math.hypot(n.x - p.x, n.y - p.y)
                src_ = None
                if d > HR:              # chain: the hack jumps from a hacked robot to one more nearby
                    src_ = next((q for q in hacked if math.hypot(q.x - n.x, q.y - n.y) < 230), None)
                    if src_ is None or getattr(src_, 'chained', False):
                        continue
                    src_.chained = True
                if n.boss:
                    n.stun = 1.5
                    cnt += 1                # a stunned boss is a successful hack: full cooldown, correct message
                elif n.kind != 'reindeer':
                    n.faction = 'ally'          # robots, drones and Wichtel-bots switch sides
                    n.follow = p
                    n.target = None
                    n.state = 'calm'
                    n.provoked = n.alerted = False
                    n.stun = 0.6
                    n.name = 'Gehackt: ' + n.st['name']
                    n.ally_life = D.BAL['hack_life']        # B4: the override burns out after a while (NPC.update)
                    hacked.append(n)
                    cnt += 1
                if src_ is None:
                    beam(n.x, n.y - 16)
                else:
                    beam(n.x, n.y - 16, src_.x, src_.y - 16)
            self.float_text(p.x, p.y - 60, ('HACK: %d Systeme' % cnt) if cnt else 'HACK: nichts in Reichweite', (220, 90, 255), 15)
            if not cnt:
                p.acd = min(p.acd, 2.0)     # an empty hack costs almost no cooldown
        elif ab == 'charge':
            self.sfx('ability_charge', p.x, p.y)
            p.charge_t = 0.42
            p.invuln = max(p.invuln, 0.55)
            self.noise(p.x, p.y, 350, p)
        elif ab == 'heal':
            self.sfx('ability_heal', p.x, p.y)
            self.ring(p.x, p.y, 260, (90, 255, 170))
            for o in self.players:
                if math.hypot(o.x - p.x, o.y - p.y) < 260:
                    hv = D.BAL['heal_ability']
                    if o.downed:
                        self.do_revive(o, 0.4)
                    else:
                        o.hp = min(o.maxhp, o.hp + hv)
                        o.burn = 0
                    self.puff(o.x, o.y - 20, (90, 255, 170), 14, glow=True, up=True)
                    self.float_text(o.x, o.y - 56, '+%d' % hv, (90, 255, 170))
        elif ab == 'cloak':
            self.sfx('ability_cloak', p.x, p.y)
            p.cloak = 6.0
            p.ambush = True
            self.float_text(p.x, p.y - 62, 'GETARNT - nächster Treffer x3', (170, 150, 255), 14)
            self.ring(p.x, p.y, 70, (150, 130, 255))
            self.puff(p.x, p.y - 20, (120, 160, 255), 12, glow=True)
            for n in self.active:
                if n.target is p:
                    n.target = None
                    n.state = 'search'
                    n.search_t = 3.0
        elif ab == 'nade':
            self.sfx('ability_grenade', p.x, p.y)
            self.spawn_bullet(p, p.x, p.y - 22, a, 480, 65, 'explosive', 'player', (255, 200, 80), 0.85, 6, 'nade', 3)
        elif ab == 'gifts':
            self.sfx('ability_gift', p.x, p.y)
            self.sfx('jingle', None, None, 0.6)
            for i in range(3):
                an = a + (i - 1) * 1.2 + math.pi
                x, y = self.world.free_spot_near(p.x + math.cos(an) * 50, p.y + math.sin(an) * 50, 8)
                self.add_pickup(random.choice(['medkit', 'ammo', 'cookie', 'gluehwein', 'shield']), x, y)
            for i in range(5):
                self.spawn_bullet(p, p.x, p.y - 22, a + (i - 2) * 0.3, 430, 40, 'explosive', 'player', (255, 80, 80), 0.8, 7, 'gift', 1)

    def use_item(self, p, key):
        a = p.ang
        if key == 'medkit':
            if p.hp >= p.maxhp:
                self.sfx('deny', p.x, p.y, 0.4)
                return
            p.hp = min(p.maxhp, p.hp + D.BAL['heal_medkit'])
            self.sfx('heal', p.x, p.y)
            self.float_text(p.x, p.y - 56, '+%d' % D.BAL['heal_medkit'], (90, 255, 170))
        elif key == 'cookie':
            p.hp = min(p.maxhp, p.hp + D.BAL['heal_cookie'])
            self.sfx('heal', p.x, p.y, 0.6)
            self.float_text(p.x, p.y - 56, '+%d Mmmh.' % D.BAL['heal_cookie'], (255, 200, 140))
        elif key == 'gluehwein':
            p.hp = min(p.maxhp, p.hp + D.BAL['heal_wine'])
            p.buff_wine = 20.0
            p.chill = p.freeze = 0
            self.sfx('powerup', p.x, p.y)
            self.float_text(p.x, p.y - 56, 'Prost! +40% Schaden', (255, 120, 120))
        elif key == 'stim':
            p.buff_stim = 15.0
            self.sfx('powerup', p.x, p.y)
        elif key == 'shield':
            if p.shield >= D.BAL['shield_cell_cap']:
                self.sfx('deny', p.x, p.y, 0.4)
                return
            p.shield = min(D.BAL['shield_cell_cap'], p.shield + D.BAL['shield_cell'])
            self.float_text(p.x, p.y - 56, '+%d Schild' % D.BAL['shield_cell'], (110, 170, 255))
            self.sfx('powerup', p.x, p.y)
        elif key in ('grenade', 'emp', 'molotov'):
            col = {'grenade': (255, 200, 80), 'emp': (140, 200, 255), 'molotov': (255, 120, 40)}[key]
            self.spawn_bullet(p, p.x, p.y - 22, a, 470, 70, 'explosive', 'player', col, 0.8, 6,
                              {'grenade': 'nade', 'emp': 'empnade', 'molotov': 'molotov'}[key], 3)
            self.sfx('melee_swing', p.x, p.y, 0.6)
        elif key == 'keycard':
            self.toast('Schlüsselkarte: an verschlossener Tür oder Safe Interagieren drücken.', (200, 220, 255))
            return
        else:
            return
        p.use_up(key)

    def do_revive(self, o, frac=0.4):
        o.downed = False
        o.hp = o.maxhp * frac
        o.invuln = 2.5
        o.revive = 0
        self.sfx('revive', o.x, o.y)
        self.puff(o.x, o.y - 20, (255, 255, 200), 16, glow=True, up=True)
        self.toast('%s steht wieder!' % o.name, (160, 255, 190))

    # ------------------------------------------------------------------ interaction
    def interact(self, p, inp, dt):
        w = self.world
        best = None     # (dist, kind, obj, label, hold)
        o = self.other(p)
        if o and o.downed and math.hypot(o.x - p.x, o.y - p.y) < 64:
            best = (0, 'revive', o, 'Bruder aufhelfen', 1.1 if p.cls == 'medic' else 2.2)
        if best is None:
            bd = 46
            for pk in self.pickups:
                if pk['kind'] in ('credits', 'ammo') and not pk['price']:
                    continue
                d = math.hypot(pk['x'] - p.x, pk['y'] - p.y)
                if d < bd:
                    bd = d
                    best = (d, 'pickup', pk, self.pickup_label(pk, p), 0)
            for pr in self.props:
                if pr.dead or abs(pr.x - p.x) > 90 or abs(pr.y - p.y) > 90:
                    continue
                lab = None
                ev_ = getattr(self, 'events', None)     # E: gambling machine, donation box
                if ev_ is not None:
                    try:
                        lab = ev_.prop_label(pr, p)
                    except Exception as e:
                        print('events.prop_label failed:', e)
                if lab is None:
                    lab = self.prop_action(pr, p)
                if lab is None:
                    continue
                d = math.hypot(pr.x - p.x, pr.y - p.y) - (20 if pr.kind in ('mainframe', 'xmas_tree', 'car') else 0)
                if d < 62 and (best is None or d < best[0] + 6 and best[1] != 'pickup'):
                    best = (d, 'prop', pr, lab[0], lab[1])
            for n in self.active:
                if n.dead or abs(n.x - p.x) > 60 or abs(n.y - p.y) > 60:
                    continue
                lab = None
                if n.kind == 'hostage' and n.faction != 'ally':
                    lab = 'Befreien'
                elif n.kind == 'hobo' and n.state == 'calm':
                    lab = 'Lebkuchen schenken' if p.items.get('cookie') else '10 Credits spenden'
                elif n.kind == 'reindeer' and n.faction != 'ally':
                    lab = 'Lebkuchen füttern' if p.items.get('cookie') else 'Streicheln (mag Lebkuchen...)'
                elif n.kind in ('merchant', 'civilian') and n.state == 'calm':
                    lab = 'Reden'
                ev = getattr(self, 'events', None)      # area C: services, bribes, jobs
                if ev is not None and n.faction != 'ally':
                    try:
                        lab = ev.npc_label(n, p, lab)
                    except Exception as e:
                        print('events.npc_label failed:', e)
                if lab and (best is None or best[1] not in ('pickup', 'revive')):
                    best = (math.hypot(n.x - p.x, n.y - p.y), 'npc', n, lab, 0)
            if best is None:
                tx, ty = int(p.x // T), int(p.y // T)
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    if w.tile(tx + dx, ty + dy) == C.T_DOOR_LOCKED:
                        cx, cy = (tx + dx) * T + T / 2, (ty + dy) * T + T / 2
                        if abs(cx - p.x) < 52 and abs(cy - p.y) < 52:
                            if p.cls == 'hacker':
                                best = (0, 'door', (tx + dx, ty + dy), 'Tür hacken', 0.35)
                            elif p.items.get('keycard'):
                                best = (0, 'door', (tx + dx, ty + dy), 'Mit Schlüsselkarte öffnen', 0)
                            else:
                                best = (0, 'door', (tx + dx, ty + dy), 'Verschlossen (Karte, Hack, Gewalt...)', -1)
                            break
        if best is None:
            p.hold_t = 0
            p.hold_target = None
            return
        _, kind, obj, label, hold = best
        ox, oy = (obj['x'], obj['y'] - 30) if kind == 'pickup' else (obj[0] * T + T / 2, obj[1] * T - 20) if kind == 'door' \
            else (obj.x, obj.y - (70 if kind != 'prop' else min(100, obj.h) + 6))
        desc = self.pickup_desc(obj) if kind == 'pickup' else ''
        p.prompt = (label, ox, oy, 0.0, desc)
        if hold < 0:
            if inp.interact_p:
                self.sfx('door_locked', p.x, p.y, 0.6)
            return
        key = id(obj) if kind != 'door' else obj
        if hold > 0:
            if inp.interact:
                if p.hold_target != key:
                    p.hold_target = key
                    p.hold_t = 0
                p.hold_t += dt
                p.prompt = (label, ox, oy, min(1.0, p.hold_t / hold), desc)
                if kind == 'prop' and int(p.hold_t * 2) != int((p.hold_t - dt) * 2):
                    self.sfx('hack_tick', p.x, p.y, 0.5)
                    if obj.kind == 'safe':
                        self.noise(p.x, p.y, 330, p)
                if p.hold_t >= hold:
                    p.hold_t = 0
                    p.hold_target = None
                    self.do_interact(p, kind, obj)
            else:
                p.hold_t = 0
        elif inp.interact_p:
            self.do_interact(p, kind, obj)

    def pickup_label(self, pk, p):
        k = pk['kind']
        if k in D.WEAPONS:
            w = D.WEAPONS[k]
            s = '%s [%s]' % (w['name'], D.DTYPE_NAME[w['dtype']])
        elif k == 'mod':
            s = 'Cyber-Mod: ' + D.MODS[pk['mod']]['name']
        else:
            s = 'Munition' if k == 'ammo' else D.ITEMS.get(k, {'name': k})['name']
        if pk['price']:
            s = 'Kaufen (%d Cr): %s' % (pk['price'], s)
        return s

    def pickup_desc(self, pk):
        k = pk['kind']
        if k in D.WEAPONS:
            return D.WEAPONS[k]['desc']
        if k == 'mod':
            return D.MODS[pk['mod']]['desc']
        return D.ITEMS.get(k, {}).get('desc', '')

    def prop_action(self, pr, p):
        k = pr.kind
        if k == 'safe' and not pr.used:
            if p.cls == 'hacker':
                return ('Safe hacken', 0.4)
            if p.items.get('keycard'):
                return ('Safe mit Karte öffnen', 0)
            return ('Safe knacken (laut!)', 5.0)
        if k == 'mainframe' and not pr.used and pr.tag:
            return ('Mainframe hacken', 1.2 if p.cls == 'hacker' else 5.0)
        if k == 'terminal':
            ev=getattr(self,'events',None)
            if ev is not None and hasattr(ev,'terminal_action'):
                a=ev.terminal_action(pr,p)
                if a: return a
            if not pr.used:
                return ('Terminal anzapfen', 0.4 if p.cls == 'hacker' else 2.5)
        if k == 'xmas_tree' and not pr.used:
            return ('Unter den Baum schauen', 0)
        if k == 'vending' and not pr.used:
            return ('Automat (15 Cr)', 0)
        if k == 'atm' and not pr.used:
            return ('Geldautomat hacken', 0.4) if p.cls == 'hacker' else ('Geldautomat aufbrechen (Verbrechen!)', 3.0)
        return None

    def open_safe(self, pr, p):
        if pr.used:
            return
        pr.used = True
        self.sfx('mission_done', pr.x, pr.y, 0.8)
        self.puff(pr.x, pr.base - 20, (255, 230, 120), 14, glow=True)
        self.drop_credits(pr.x, pr.y + 30, random.randint(25, 50))
        for m in self.missions:
            if m['tag'] == pr.tag and not m['done']:
                self.complete(m)

    def do_interact(self, p, kind, obj):
        if kind == 'revive':
            self.do_revive(obj)
        elif kind == 'pickup':
            self.take_pickup(p, obj)
        elif kind == 'door':
            if p.cls != 'hacker':
                p.use_up('keycard')
            self.world.set_tile(obj[0], obj[1], C.T_DOOR)
            self.sfx('hack_done', p.x, p.y, 0.6)
        elif kind == 'prop':
            k = obj.kind
            ev_ = getattr(self, 'events', None)         # E: gambling machine, donation box
            if ev_ is not None:
                try:
                    if ev_.prop_interact(obj, p):
                        return
                except Exception as e:
                    print('events.prop_interact failed:', e)
            if k == 'safe':
                if p.cls != 'hacker' and p.items.get('keycard'):
                    p.use_up('keycard')
                elif p.cls != 'hacker':
                    self.alarm_on(obj.x, obj.y, 'Der Safe löst Alarm aus!')
                self.open_safe(obj, p)
            elif k == 'mainframe':
                obj.used = True
                self.sfx('hack_done', p.x, p.y)
                for m in self.missions:
                    if m['tag'] == obj.tag and not m['done']:
                        self.complete(m)
                self.alarm_on(obj.x, obj.y, 'Hack entdeckt - Sicherheitskräfte unterwegs!')
            elif k == 'terminal':
                ev=getattr(self,'events',None)
                if ev is not None and hasattr(ev,'terminal_hack') and ev.terminal_hack(obj,p):
                    return
                obj.used = True
                self.sfx('hack_done', p.x, p.y)
                self.drop_credits(obj.x, obj.y + 30, random.randint(12, 30))
                n = 0
                for pr in self.props:
                    if pr.kind in ('camera', 'turret') and not pr.dead and math.hypot(pr.x - obj.x, pr.y - obj.y) < 600:
                        pr.disabled = 60 if p.cls != 'hacker' else 999
                        n += 1
                self.secret_shown = True
                self.toast('Terminal: %d Sicherheitssysteme aus. Geheimraum auf der Karte markiert (M).' % n, (120, 255, 200))
            elif k == 'xmas_tree':
                obj.used = True
                self.sfx('jingle', None, None, 0.9)
                self.toast('Frohe Weihnachten! Unter dem Baum liegt etwas für euch.', (255, 210, 120))
                for i, q in enumerate(self.players):
                    q.hp = min(q.maxhp, q.hp + 30)
                    x, y = self.world.free_spot_near(obj.x + (i * 2 - 1) * 40, obj.y + 50, 8)
                    self.add_pickup(self.random_weapon(1) if i == 0 else random.choice(['medkit', 'shield', 'gluehwein']), x, y)
                x, y = self.world.free_spot_near(obj.x, obj.y + 70, 8)
                self.add_pickup('cookie', x, y)
                self.puff(obj.x, obj.base - 60, (255, 220, 120), 30, glow=True, speed=160, life=1.0)
            elif k == 'vending':
                if self.credits >= 15:
                    self.credits -= 15
                    self.sfx('buy', p.x, p.y)
                    self.add_pickup(random.choice(LOOT_ITEMS[:10]), obj.x, obj.y + 34)
                    if random.random() < 0.25:
                        obj.used = True
                else:
                    self.sfx('deny', p.x, p.y)
            elif k == 'atm':
                obj.used = True
                self.sfx('credits', p.x, p.y)
                self.drop_credits(obj.x, obj.y + 28, 45 if p.cls == 'hacker' else 28)
                if p.cls != 'hacker':
                    self.crime(None)
        elif kind == 'npc':
            n = obj
            ev = getattr(self, 'events', None)
            if ev is not None and n.kind != 'hostage':
                try:
                    if ev.npc_interact(n, p):
                        return
                except Exception as e:
                    print('events.npc_interact failed:', e)
            if n.kind == 'hostage':
                n.faction = 'ally'
                n.follow = p
                n.say('hostage', 1, True)
                self.sfx('revive', n.x, n.y, 0.7)
                for m in self.missions:
                    if m['tag'] == n.tag and not m['done']:
                        self.complete(m)
            elif n.kind == 'hobo':
                if p.items.get('cookie'):
                    p.use_up('cookie')
                elif self.credits >= 10:
                    self.credits -= 10
                else:
                    self.sfx('deny', p.x, p.y)
                    return
                self.sfx('credits', n.x, n.y, 0.6)
                n.say('hobo', 1, True)
                self.secret_shown = True
                self.toast('"Danke, Junge. Schau mal auf deine Karte (M) - da ist ein vermauerter Raum."', (255, 210, 150))
                for q in self.players:
                    q.hp = min(q.maxhp, q.hp + 10)
            elif n.kind == 'reindeer':
                if p.items.get('cookie'):
                    p.use_up('cookie')
                    n.faction = 'ally'
                    n.follow = p
                    n.weapon = 'bat'
                    n.dmg = 1.6
                    n.st = dict(n.st, flee=False)
                    n.say('rudi', 1, True)
                    self.sfx('jingle', None, None, 0.7)
                    self.toast('Rudi schließt sich euch an!', (255, 120, 120))
                else:
                    n.say('rudi', 1, True)
            else:
                n.bark = None
                n.say('merchant' if n.kind == 'merchant' else ('civil_hope' if self.power_on else 'civil_idle'), 1, True)
                self.sfx('speech_blip', n.x, n.y, 0.5)

    def take_pickup(self, p, pk):
        if pk['price'] > self.credits:
            self.sfx('deny', p.x, p.y)
            self.float_text(p.x, p.y - 60, 'Zu teuer!', (255, 120, 120))
            return
        k = pk['kind']
        if k in D.WEAPONS and D.WEAPONS[k]['melee'] and p.melee == k:
            self.sfx('deny', p.x, p.y)
            self.float_text(p.x, p.y - 60, 'Hast du schon', (255, 200, 120))
            return
        if k == 'ammo' and not self.give_ammo(p):
            self.sfx('deny', p.x, p.y)
            self.float_text(p.x, p.y - 60, 'Munition voll', (255, 200, 120))
            return
        if pk['price']:
            self.credits -= pk['price']
            self.sfx('buy', p.x, p.y)
        else:
            self.sfx('pickup', p.x, p.y)
        if k in D.WEAPONS:
            w = D.WEAPONS[k]
            if w['melee']:
                if p.melee != 'fist':
                    self.add_pickup(p.melee, p.x, p.y + 4)
                p.melee = k
            else:
                same = [g_ for g_ in p.guns if g_['key'] == k]
                if same:
                    if same[0]['ammo'] is not None:
                        same[0]['ammo'] += int((pk['ammo'] or 0) * (1.5 if p.has('ammo') else 1))      # Mag-Schmied: all sources
                elif len(p.guns) < 2:
                    p.guns.append({'key': k, 'ammo': pk['ammo']})
                    p.gi = len(p.guns) - 1
                else:
                    old = p.guns[p.gi]
                    if old['ammo'] is None or old['ammo'] > 0:
                        self.add_pickup(old['key'], p.x, p.y + 4, ammo=old['ammo'])
                    p.guns[p.gi] = {'key': k, 'ammo': pk['ammo']}
                p.spin = 0
            self.float_text(p.x, p.y - 60, w['name'], w['color'])
            self.toast('%s: %s - %s' % (p.name, w['name'], w['desc']), w['color'])
        elif k == 'mod':
            mk = pk['mod']
            if mk in p.mods or (mk == 'brother' and self.n_players < 2):      # never install a mod twice: swap for one he lacks
                pool = [q for q in D.MODS if q not in p.mods and not (q == 'brother' and self.n_players < 2)]
                if pool:
                    mk = random.choice(pool)
            m = D.MODS[mk]
            p.add_mod(self, mk)
            self.sfx('powerup', p.x, p.y)
            self.toast('%s installiert %s: %s' % (p.name, m['name'], m['desc']), m['color'])
        elif k in D.ITEMS:
            p.add_item(k)
            self.float_text(p.x, p.y - 60, '+ ' + D.ITEMS[k]['name'], (220, 255, 220))
        if pk in self.pickups:
            self.pickups.remove(pk)

    def alarm_on(self, x, y, msg=None):
        if self.alarm <= 0:
            self.sfx('alarm', None, None, 0.7)
            if msg:
                self.toast(msg, (255, 110, 90))
        self.alarm = 14.0
        for n in self.npcs:
            if not n.dead and n.faction == 'corp' and math.hypot(n.x - x, n.y - y) < 700:
                n.alert(self, (x, y), spread=False)

    # ------------------------------------------------------------------ missions
    def complete(self, m):
        if m['done']:
            return
        m['done'] = True
        self.sfx('mission_done', None, None, 0.9)
        self.toast('Auftrag erledigt: ' + m['title'], (120, 255, 160))
        self.credits += 25
        self.total_credits += 25
        try:
            self.update_objectives()      # markers of finished safes / hacks / rescues vanish at once
        except Exception:
            pass
        if all(q['done'] for q in self.missions):
            self.all_done()

    def all_done(self):
        self.exit_open = True
        self.power_on = True
        self.sfx('hope', None, None, 0.9)
        self.flash(0.5, (1.0, 0.85, 0.6))
        self.toast('Der Strom ist zurück! Die Lichter gehen an. Ab zum Aufzug!', (255, 220, 140))
        for L in self.lights_static:
            if L[5].kind == 'elevator':
                L[4] = 1.3
        for n in self.npcs:
            if not n.dead and n.faction == 'civil' and random.random() < 0.5:
                n.bark = None
                n.say('civil_hope', 1, True)
        if self.floor >= C.TOTAL_FLOORS or self.floor in C.BOSS_FLOORS:
            self.weather.force('sonne')
            self.weather.announce = ('Die Sonne bricht durch', '')

    def check_missions(self):
        for m in self.missions:
            if m['done']:
                continue
            t = m['type']
            if t in ('kill', 'boss'):
                tg = [n for n in self.npcs if n.tag == m['tag']]
                if tg and all(n.dead for n in tg):
                    self.complete(m)
            elif t == 'destroy':
                tg = [p for p in self.props if p.tag == m['tag'] and p.kind == 'generator']
                if tg and all(p.dead for p in tg):
                    self.complete(m)
            elif t == 'rescue':
                tg = [n for n in self.npcs if n.tag == m['tag']]
                if tg and all(n.dead for n in tg):
                    m['title'] += ' (gescheitert)'
                    self.complete(m)
        self.update_objectives()

    def update_objectives(self):
        obj = []
        for m in self.missions:
            if m['done']:
                continue
            pos = None
            for n in self.npcs:
                if n.tag == m['tag'] and not n.dead:
                    pos = n
                    break
            if pos is None:
                for p in self.props:
                    if p.tag == m['tag'] and not p.dead and not p.used:
                        pos = p
                        break
            if pos is not None:
                obj.append(pos)
        self.objectives = obj

    # ------------------------------------------------------------------ update
    def update(self, dt):
        self.time += dt
        self.total_time += dt
        self.banner_t += dt
        w = self.world
        self.path_budget = 5
        self.weather.update(dt, self)
        # Sichtdistanz ist reine Grafik und darf die Gegner-Sicht nicht verändern.
        if self.soundscape is not None:
            self.soundscape.update(dt)
        if self.weather.announce:
            nm, hint = self.weather.announce
            self.toast('Wetter: ' + nm + (' - ' + hint if hint else ''), (190, 220, 255))
            self.weather.announce = None
        if self.weather.flash > 0.5:
            self.flash(self.weather.flash * 0.7, (0.8, 0.85, 1.0))
        for hook in self.update_hooks:
            try:
                hook(self, dt)
            except Exception as e:
                self._hook_err(hook, e)
        for k in ('alarm', 'wanted', 'combat_t'):
            v = getattr(self, k)
            if v > 0:
                setattr(self, k, v - dt)
        self.violence = [[x, y, t - dt] for x, y, t in self.violence if t > dt]
        # active npc set
        pl = self.players
        act = []
        for n in self.npcs:
            if n.dead:
                continue
            for p in pl:
                if abs(n.x - p.x) < 980 and abs(n.y - p.y) < 720:
                    act.append(n)
                    break
        # Rampaging psychos stay simulated with nearby residents/law, even far from the brothers:
        # escaped psychos really endanger the city instead of freezing off-screen.
        _ramp = [n for n in self.npcs if getattr(n, 'psycho', False) and not n.dead
                 and (getattr(n, 'psycho_rampage', False) or getattr(n, 'ev_freed', False))]
        for n in _ramp:
            if n not in act:
                act.append(n)
            for o in self.npcs:
                if o is not n and not o.dead and o not in act and abs(o.x - n.x) < 760 and abs(o.y - n.y) < 620:
                    act.append(o)
        self.active = act
        if self.time % 10 < dt:
            self.npcs = [n for n in self.npcs if not n.dead]
        # players
        for p in pl:
            p.update(self, self.mgr.get(p.dev), dt)
        # all down?
        if all(p.downed for p in pl):
            self.revive_all_t += dt
            if self.revive_all_t > 1.6:
                self.revive_all_t = 0
                if self.continues > 0:
                    self.continues -= 1
                    can_back = self.floor > 1 and getattr(self, 'setbacks', 0) < getattr(D, 'SETBACKS_MAX', 2)
                    self.toast(('Klon-Chip verbraucht - noch %d übrig. %s' % (self.continues,'Steh auf!' if self.solo else 'Steht auf, Brüder!')) if self.continues
                               else ('Letzter Klon-Chip verbraucht - danach geht es eine Ebene zurück!' if can_back
                                     else 'Letzter Klon-Chip verbraucht - danach ist Schluss!'), (255, 200, 120))
                    self.flash(0.8)
                    for p in pl:
                        self.do_revive(p, 0.7)
                        p.invuln = 3.5
                        self.ring(p.x, p.y, 220, (255, 255, 220))
                        for n in self.active:
                            d = math.hypot(n.x - p.x, n.y - p.y)
                            if d < 230 and not n.boss:
                                n.stun = 2.5
                                n.knock((n.x - p.x) / (d or 1) * 700, (n.y - p.y) / (d or 1) * 700)
                    for b in self.bullets:
                        if b.faction not in ('player', 'ally'):
                            b.life = 0
                elif self.setback():        # B6: no chip left - thrown back one floor instead of game over (at most twice)
                    return None
                else:
                    return 'gameover'
        else:
            self.revive_all_t = 0
        # npcs
        for n in act:
            n.update(self, dt)
        # separation
        for i, a in enumerate(act):
            if a.boss:
                continue
            for b in act[i + 1:]:
                dx, dy = b.x - a.x, b.y - a.y
                if abs(dx) < 22 and abs(dy) < 22 and not b.boss:
                    d = math.hypot(dx, dy) or 1
                    if d < 22:
                        push = (22 - d) * 0.5
                        ax, ay = dx / d * push, dy / d * push
                        a.x, a.y, _, _ = w.move(a.x, a.y, -ax, -ay, a.r * 0.75, a.flying)
                        b.x, b.y, _, _ = w.move(b.x, b.y, ax, ay, b.r * 0.75, b.flying)
        w.update_doors(dt, [(a.x, a.y) for a in pl] + [(a.x, a.y) for a in act])
        self.update_props(dt)
        self.update_bullets(dt)
        self.update_zones(dt)
        self.update_pickups(dt)
        # world changes
        if w.changed:
            for tx, ty, t in w.changed:
                cx, cy = tx * T + T / 2, ty * T + T / 2
                if t == C.T_WINDOW:
                    self.sfx('glass', cx, cy, 0.7)
                    self.puff(cx, cy - 10, (170, 230, 255), 10, glow=True, speed=160)
                    w.stamp(gfx.decal('glass_shards'), cx, cy)
                    self.noise(cx, cy, 260)
                else:
                    self.sfx('wall_break', cx, cy, 0.8)
                    self.puff(cx, cy - 10, (150, 140, 150), 14, speed=170, life=0.8, size=5)
                    self.noise(cx, cy, 380)
            w.changed = []
        # secret room discovery
        if not self.secret_found:
            for p in pl:
                r = w.room_px(p.x, p.y)
                if r and r.get('kind') == 'secret':
                    self.secret_found = True
                    self.sfx('jingle', None, None, 0.8)
                    self.toast('Geheimraum entdeckt!', (255, 220, 120))
        # exit
        if self.exit_open:
            alive = [p for p in pl if not p.downed]
            downed = [p for p in pl if p.downed]
            if downed and alive and all(math.hypot(p.x - self.exit[0], p.y - self.exit[1]) < 62 for p in alive):
                self.exit_t = 0
                if self.time - getattr(self,'_exit_down_toast_t',-99) > 4:
                    self._exit_down_toast_t = self.time
                    self.toast('Erst deinen Bruder aufhelfen - der Aufzug wartet.', (255,190,120))
            elif alive and all(math.hypot(p.x - self.exit[0], p.y - self.exit[1]) < 62 for p in alive):
                self.exit_t += dt
                if self.exit_t > 1.2:
                    self.sfx('level_done', None, None, 0.9)
                    return 'victory' if self.floor >= C.TOTAL_FLOORS else 'level_done'
            else:
                self.exit_t = 0
        # effects
        for a in self.particles:
            a[0] += a[2] * dt
            a[1] += a[3] * dt
            a[2] *= 1 - 2.5 * dt
            a[3] *= 1 - 2.5 * dt
            a[4] -= dt
        self.particles = [a for a in self.particles if a[4] > 0]
        for f in self.floats:
            f[4] += dt
            f[1] -= 28 * dt
        self.floats = [f for f in self.floats if f[4] < 0.9]
        for f in self.flashes:
            f[4] -= dt
        self.flashes = [f for f in self.flashes if f[4] > 0]
        for r in self.rings:
            r[4] += dt
        self.rings = [r for r in self.rings if r[4] < 0.35]
        for b in self.beams:
            b[5] -= dt
        self.beams = [b for b in self.beams if b[5] > 0]
        for t_ in self.toasts:
            t_[2] += dt
        self.toasts = [t_ for t_ in self.toasts if t_[2] < 5.0]
        self.shake_v = max(0.0, self.shake_v - 30 * dt)
        self.flash_v = max(0.0, self.flash_v - 2.0 * dt)
        # music
        if audio:
            want = 'boss' if (self.boss and self.boss.aggro and not self.boss.dead) else 'combat' if self.combat_t > 0 else 'explore'
            if want == 'explore' and self.tree is not None and self.near_player(self.tree.x, self.tree.y, 320 if self.music_cur == 'xmas' else 230):
                want = 'xmas'
            if want != self.music_cur:
                self.music_cur = want
                music.play(want, self.district)
        return None

    def update_props(self, dt):
        for p in self.props:
            if p.dead:
                continue
            if p.flash > 0:
                p.flash -= dt
            if p.disabled > 0:
                p.disabled -= dt
                continue
            k = p.kind
            if k == 'turret':
                p.cd -= dt
                tgt, bd = None, 330
                if p.ally:
                    for n in self.active:
                        if not n.dead and (n.faction in ('corp', 'gang', 'psycho') or (n.faction=='law' and (self.wanted>0 or getattr(n,'ev_fortress_guard',False)))) and not n.st['flee'] and not _gang_calm(n):
                            d = math.hypot(n.x - p.x, n.y - p.y)
                            if d < bd and self.world.los(p.x, p.y, n.x, n.y):
                                tgt, bd = n, d
                else:
                    for q in self.players:
                        if q.downed or q.cloak > 0:
                            continue
                        d = math.hypot(q.x - p.x, q.y - p.y)
                        if d < bd and (self.alarm > 0 or self.world.restricted_px(q.x, q.y) or self.floor >= 9) and self.world.los(p.x, p.y, q.x, q.y):
                            tgt, bd = q, d
                if tgt:
                    want = math.atan2(tgt.y - 14 - (p.y - 20), tgt.x - p.x)
                    p.ang += max(-3 * dt, min(3 * dt, ang_diff(want, p.ang)))
                    if p.cd <= 0 and abs(ang_diff(want, p.ang)) < 0.2:
                        p.cd = 0.32 if p.ally else D.CALM['turret_cd']      # calm pass: hostile sentry guns fire slower, slower shots
                        self.spawn_bullet(p, p.x + math.cos(p.ang) * 20, p.y - 20 + math.sin(p.ang) * 20, p.ang + random.uniform(-.06, .06),
                                          430 if p.ally else D.CALM['turret_speed'],
                                          (6 + self.floor * 0.4) * (1.0 if p.ally else 1.6), 'kinetic', 'ally' if p.ally else 'corp',
                                          (255, 90, 90) if not p.ally else (120, 255, 200), 1.2 if p.ally else 1.9)
                        self.sfx('turret_shot', p.x, p.y, 0.4)
            elif k == 'camera':
                if self.alarm <= 0:
                    for q in self.players:
                        if not q.downed and q.cloak <= 0 and math.hypot(q.x - p.x, q.y - p.y) < 190 and self.world.los(p.x, p.y, q.x, q.y) \
                                and (self.world.restricted_px(q.x, q.y) or self.wanted > 0):
                            p.cd -= dt * (0.45 if getattr(self.events,'sensor_blind_t',0)>0 else 2) if hasattr(self,'events') else dt*2
                            if p.cd <= -1.2:
                                p.cd = 1
                                self.alarm_on(p.x, p.y, 'Kamera hat euch erfasst - ALARM!')
                            break
                    else:
                        p.cd = min(1, p.cd + dt)

    def update_bullets(self, dt):
        w = self.world
        actors = list(self.players) + self.active
        keep = []
        for b in self.bullets:
            b.life -= dt
            dead = b.life <= 0
            if b.special == 'nade' or b.special in ('empnade', 'molotov', 'gift'):
                f = 1 - 1.2 * dt
                b.vx *= f
                b.vy *= f
            steps = 2 if abs(b.vx) + abs(b.vy) > 1000 else 1
            sdt = dt / steps
            for _ in range(steps):
                if dead:
                    break
                b.px, b.py = b.x, b.y
                b.x += b.vx * sdt
                b.y += b.vy * sdt
                gy = b.y + 20          # bullets fly at chest height; ground position is lower
                tx, ty = int(b.x // T), int(gy // T)
                t = w.tile(tx, ty)
                hit_tile = t in SOLID
                pr = None
                if not hit_tile:
                    pr = self.prop_at.get((tx, ty))
                    if pr is not None and (pr.dead or pr.kind not in BULLET_STOP or pr is b.owner or (b.owner is not None and getattr(b.owner, 'flying', False))):
                        pr = None
                if hit_tile or pr is not None:
                    if hit_tile and t == C.T_WINDOW:
                        w.damage_tile(tx, ty, 99)
                        continue
                    if b.special == 'flame':
                        if pr is not None and b.faction in ('player', 'ally'):      # fire lights barrels and burns crates
                            if pr.kind == 'barrel' and pr.hp < 1e8:
                                if pr.hp > 0.02:
                                    pr.hp = 0.01
                                    self.zones.append([pr.x, pr.y, 0, 0.4, b.owner, 'fuse', pr])
                            elif pr.kind in ('crate', 'snowman', 'shelf', 'dumpster', 'car'):
                                self.hurt_prop(pr, b.dmg * 2.0, b.owner)
                        dead = True
                        break
                    if hit_tile and b.owner is not None and b.owner.is_player:
                        dmg_t = {'breach': 14, 'rocket': 0, 'saw': 6}.get(b.special, 2.5 if b.dtype == 'kinetic' else 4)
                        if t in (C.T_DOOR, C.T_DOOR_LOCKED) or (t == C.T_WALL and b.special in ('breach', 'saw')):
                            tool_ = b.special in ('breach', 'saw')
                            w.damage_tile(tx, ty, dmg_t, tool_)
                            if t == C.T_DOOR_LOCKED and not tool_ and b.special not in ('rocket', 'nade', 'gift', 'empnade', 'molotov') \
                                    and getattr(self, 'cfx', None):
                                self.cfx.locked(self, tx, ty, b.owner)
                    if pr is not None and b.special not in ('nade', 'empnade', 'molotov') and (b.faction in ('player', 'ally') or pr.kind in ('barrel', 'crate')):
                        self.hurt_prop(pr, b.dmg, b.owner)
                    if b.bounces > 0:
                        b.bounces -= 1
                        ptx, pty = int(b.px // T), int((b.py + 20) // T)
                        if ptx != tx and (pty == ty or not w.solid(ptx, ty)):
                            b.vx = -b.vx
                        elif pty != ty:
                            b.vy = -b.vy
                        else:
                            b.vx, b.vy = -b.vx, -b.vy
                        b.x, b.y = b.px, b.py
                        if b.special == 'saw':
                            self.sfx('glass', b.x, b.y, 0.15)
                        continue
                    dead = True
                    self.puff(b.px, b.py, b.color, 3, glow=True, speed=70, life=0.25, size=2)
                    break
                if b.special == 'nade' and b.life > 0.12:      # grenades bounce past; EMP + Molotov go off on a direct hit
                    continue
                for a in actors:
                    if a.dead or (b.hit is not None and a in b.hit):
                        continue
                    dx, dy = a.x - b.x, (a.y - 18) - b.y
                    rr = a.r + b.r + 3
                    if abs(dx) > rr or abs(dy) > rr + 8:
                        continue
                    if not self.bullet_hits(b, a):
                        # friendly fire: a brother's bullets and rockets hit the other brother (25% damage, see hurt)
                        if not (a.is_player and b.faction == 'player' and a is not b.owner and b.owner is not None
                                and b.owner.is_player and b.special not in ('flame', 'sleep', 'freeze', 'nade', 'empnade', 'molotov', 'gift') and b.dmg > 7.5):
                            continue
                    if a.is_player:
                        if a.downed:
                            continue
                        if a.invuln > 0 and a.dodge_t <= 0 and a.charge_t <= 0:
                            continue
                        if (a.swing > 0 and D.WEAPONS[a.swing_key]['special'] == 'deflect') or (a.dodge_t > 0 and a.has('dodge')):
                            b.vx, b.vy = -b.vx * 1.3, -b.vy * 1.3
                            b.faction = 'player'
                            b.owner = a
                            b.life = 1.0
                            b.color = (140, 255, 230)
                            self.sfx('katana', a.x, a.y, 0.5)
                            break
                        if a.dodge_t > 0:
                            continue
                    sp = math.hypot(b.vx, b.vy) or 1
                    if b.special in ('rocket', 'gift', 'nade', 'empnade', 'molotov'):      # direct hit = goes off right there
                        dead = True
                        break
                    fall = min(1.0, 0.3 + 1.1 * b.life / 0.36) if b.special == 'flame' else 1.0   # flames are strong only up close
                    self.hurt(a, b.dmg * fall, b.dtype, b.owner, b.vx / sp * b.kb, b.vy / sp * b.kb,
                              special=b.special if b.special in ('freeze', 'flame') else None)
                    if b.special in ('pierce', 'saw', 'flame'):
                        if b.hit is None:
                            b.hit = set()
                        b.hit.add(a)
                        if b.special == 'flame' and len(b.hit) >= 2:      # a puff does not burn through a whole crowd
                            dead = True
                            break
                        continue
                    dead = True
                    b.special = None if b.special not in ('rocket', 'gift', 'nade', 'empnade', 'molotov') else b.special
                    break
            if dead:
                sp_ = b.special
                if sp_ == 'rocket':
                    self.explode(b.x, b.y + 16, 105, b.dmg, b.owner)
                elif sp_ == 'nade':
                    self.explode(b.x, b.y + 16, 95, b.dmg, b.owner)
                elif sp_ == 'gift':
                    self.explode(b.x, b.y + 16, 80, b.dmg, b.owner, hurt_tiles=random.random() < 0.5)
                    self.puff(b.x, b.y, random.choice(NEON_COLORS), 14, glow=True, speed=200)
                    if random.random() < 0.25:
                        self.add_pickup(random.choice(['cookie', 'ammo', 'medkit']), *self.world.free_spot_near(b.x, b.y + 16, 8))
                elif sp_ == 'empnade':
                    self.emp(b.x, b.y + 16, b.owner)
                elif sp_ == 'molotov':
                    self.sfx('glass', b.x, b.y, 0.6)
                    self.zones.append([b.x, b.y + 16, 85, 6.0, b.owner, 'fire', None])
                continue
            if b.special == 'rocket' and random.random() < 0.6:
                self.puff(b.x, b.y, (255, 180, 80), 1, glow=True, speed=20, life=0.3)
            keep.append(b)
        self.bullets = keep

    def update_zones(self, dt):
        keep = []
        for z in self.zones:
            z[3] -= dt
            kind = z[5]
            if kind == 'fire':
                if random.random() < dt * 30:
                    a, r = random.random() * TAU, random.random() * z[2]
                    self.puff(z[0] + math.cos(a) * r, z[1] + math.sin(a) * r * 0.8, (255, 140 + random.randrange(80), 40), 1, glow=True, up=True, speed=30, life=0.6, size=4)
                if int(z[3] * 4) != int((z[3] + dt) * 4):
                    for a in list(self.players) + self.active:
                        if not a.dead and math.hypot(a.x - z[0], a.y - z[1]) < z[2]:
                            if a.is_player and (a.cls == 'pyro' or z[4] is not None and getattr(z[4], 'is_player', False) and a is not z[4]):
                                continue
                            self.hurt(a, 7, 'fire', z[4], dot=True)
                            a.burn = max(a.burn, 1.0)
                            a.burn_src = z[4]
            if z[3] <= 0:
                if kind == 'fuse' and z[6] is not None and not z[6].dead:
                    z[6].hp = 1
                    self.hurt_prop(z[6], 99, z[4])
                elif kind == 'boom':
                    self.explode(z[0], z[1], 90, 0, None, hurt_tiles=False)
                continue
            keep.append(z)
        self.zones = keep

    def update_pickups(self, dt):
        keep = []
        for pk in self.pickups:
            pk['t'] += dt
            k = pk['kind']
            if k in ('credits', 'ammo') and not pk['price']:
                got = False
                for p in self.players:
                    if p.downed:
                        continue
                    d = math.hypot(p.x - pk['x'], p.y - pk['y'])
                    rng = 150 if (k == 'credits' and p.has('magnet')) else 70
                    if d < 24:
                        if k == 'credits':
                            v = int(pk['val'] * (1.25 if p.has('magnet') else 1)) or 5
                            self.credits += v
                            self.total_credits += v
                            self.sfx('credits', p.x, p.y, 0.5)
                            self.float_text(p.x, p.y - 50, '+%d Cr' % v, (255, 230, 100), 12)
                        else:
                            if not self.give_ammo(p):
                                continue
                            self.sfx('pickup', p.x, p.y, 0.6)
                        got = True
                        break
                    if d < rng and pk['t'] > 0.4:
                        pk['x'] += (p.x - pk['x']) / d * 330 * dt
                        pk['y'] += (p.y - pk['y']) / d * 330 * dt
                if got:
                    continue
            keep.append(pk)
        self.pickups = keep
        # gift props: touch to open
        for pr in self.props:
            if pr.kind == 'gift' and not pr.dead:
                for p in self.players:
                    if not p.downed and abs(p.x - pr.x) < 26 and abs(p.y - pr.y) < 26:
                        pr.dead = True
                        if getattr(pr, 'light', None) in self.lights_static:
                            self.lights_static.remove(pr.light)
                        self.sfx('pickup', pr.x, pr.y)
                        self.puff(pr.x, pr.y - 8, random.choice(NEON_COLORS), 12, glow=True, speed=130)
                        r = random.random()
                        if r < 0.3:
                            self.drop_credits(pr.x, pr.y, random.randint(15, 40))
                        elif r < 0.6:
                            self.add_pickup(random.choice(LOOT_ITEMS), pr.x, pr.y)
                        elif r < 0.85:
                            self.add_pickup(self.random_weapon(1), pr.x, pr.y)
                        else:
                            self.add_pickup('mod', pr.x, pr.y)
                        break

    def give_ammo(self, p):
        any_ = False
        for gun in p.guns:
            mx = D.WEAPONS[gun['key']]['ammo']
            if gun['ammo'] is not None and mx:
                add = int(mx * (0.6 if p.has('ammo') else 0.4))
                if gun['ammo'] < mx * 2:
                    gun['ammo'] = min(mx * 2, gun['ammo'] + add)
                    any_ = True
        if any_:
            self.float_text(p.x, p.y - 50, '+ Munition', (240, 200, 120), 12)
        return any_

    def apply_choice(self, idx, mod):
        if 0 <= idx < len(self.players) and mod in D.MODS:
            self.players[idx].add_mod(self, mod)

    def offers(self):
        out = []
        if self.floor in getattr(self, 'no_offer', ()):     # B6: a floor replayed after a setback gives no second implant
            return [[] for _ in self.players]
        for p in self.players:
            pool = [m for m in D.MODS if m not in p.mods and not (m == 'brother' and self.n_players < 2)]
            random.shuffle(pool)
            out.append(pool[:3])
        return out

    def stats(self):
        t = int(self.total_time)
        return {'Zeit': '%d:%02d' % (t // 60, t % 60), 'Ausgeschaltet': self.total_kills, 'Credits': self.credits,
                'Ebene': '%d / %d' % (self.floor, C.TOTAL_FLOORS)}

    # ==================================================================== rendering
    def compute_views(self):
        """camera: eased zoom, calm split-screen (one blend value k: 0 = shared picture, 1 = two centred halves)"""
        alive = self.players
        w = self.world
        ww, wh = w.pw, w.ph
        rt = pygame.time.get_ticks()
        cs = self.__dict__.get('_cs')
        if cs is None:
            cs = self._cs = {'z': max(1.0, min(2.0, float(self.zoom))), 'zu': self.zoom, 'fast': 0.0, 'k': 0.0, 'want': False,
                             'since': -99.0, 'order': (0, 1), 'tt': self.total_time, 'rt': rt, 'world': None, 'c': None,
                             'pc': [[0.0, 0.0], [0.0, 0.0]], 'note': -9999, 'edge': {}}
            try:
                self.update_hooks.append(_keep_in_view)
            except Exception:
                pass
        dt = self.total_time - cs['tt']
        if dt <= 0:                                   # paused (options menu): real time
            dt = (rt - cs['rt']) / 1000.0
        jump = dt > 0.25                              # long gap since the last picture: do not ease, be there
        dt = max(0.0, min(0.1, dt))
        cs['tt'], cs['rt'] = self.total_time, rt
        fresh = cs['world'] is not w
        cs['world'] = w
        now = self.total_time
        two = len(alive) == 2
        dx = dy = 0.0
        if two:
            dx, dy = abs(alive[0].x - alive[1].x), abs(alive[0].y - alive[1].y)
        boss = getattr(self, 'boss', None)
        bossf = bool(boss is not None and getattr(boss, 'aggro', False) and not boss.dead)
        mode = _screen_mode() if two else 'never'
        # ---- zoom (self.zoom = what the players chose; eased; in a boss arena it opens up before anything splits)
        zt = max(1.0, min(2.0, float(self.zoom)))
        if getattr(self, 'horror_zoom', 0):
            zt = max(zt, min(2.0, float(self.horror_zoom)))   # horror room: camera close, eased below
        zuser = zt
        if self.zoom != cs['zu']:
            cs['zu'] = self.zoom
            cs['fast'] = 0.45
            cs['note'] = rt
        cs['fast'] = max(0.0, cs['fast'] - dt)
        rate = 2.6 if getattr(self, 'horror_zoom', 0) else 14.0
        if two and mode != 'split' and (bossf or mode == 'never'):
            if not cs['want']:
                zfit = min(W * 0.60 / max(1.0, dx), H * 0.48 / max(1.0, dy))
                if zfit < zt:
                    zt = max(1.0, zfit)
            if cs['fast'] <= 0:
                rate = 3.5
        z = zt if fresh else cs['z'] + (zt - cs['z']) * min(1.0, dt * rate)
        if abs(zt - z) < 0.004:
            z = zt
        cs['z'] = z
        LW0 = max(640, min(W, int(round(W / z / 16.0)) * 16))      # picture width without the split zoom-out
        LH0 = LW0 * H // W
        # ---- split decision: strong hysteresis + minimum time in each state
        want = cs['want']
        if not two:
            want = False
        elif mode == 'never':                         # switched to 'Nie geteilt' while apart: stay split until they have met
            want = bool(want and (dx > 0.50 * LW0 or dy > 0.34 * LH0))
        elif mode == 'split':
            want = True
        else:
            VW, VH = (W, H) if bossf else (LW0, LH0)
            since = now - cs['since']
            if want:
                if since > (6.0 if bossf else 2.5) and dx < 0.50 * VW and dy < 0.34 * VH:
                    want = False
            elif (since > 2.5 and (dx > 0.80 * VW or dy > 0.62 * VH)) or dx > 0.90 * VW or dy > 0.78 * VH:
                want = True
        if fresh:
            want = two and mode == 'split'
            cs['k'] = 1.0 if want else 0.0
            cs['want'] = want
            cs['since'] = now - 99.0
        seat = _seat_order(alive)                     # option 'Sitzplatz': (left brother, right brother)
        pc = cs['pc']
        if want != cs['want']:
            cs['want'] = want
            cs['since'] = now
            if want and cs['k'] <= 0.0:
                a, b = alive
                # the halves follow the direction in which the brothers separate; vertical / unclear: the seating order
                if abs(a.x - b.x) > 0.10 * LW0 and dx > dy * 0.6:
                    cs['order'] = (1, 0) if a.x > b.x else (0, 1)
                else:
                    cs['order'] = seat
                # owner cue: who walked away? (the eased centre lags behind him) - the divider grows from his height
                c0 = cs['c'] or [0.0, 0.0]
                far = a if abs(a.x - c0[0]) + abs(a.y - c0[1]) >= abs(b.x - c0[0]) + abs(b.y - c0[1]) else b
                cs['wipe'] = max(0.0, min(1.0, (far.y - 20 - (c0[1] - LH0 / 2.0)) / float(LH0)))
                cs['cue'] = now
        if two and mode == 'split' and cs['order'] != seat:      # 'Immer geteilt': the seating order, always
            cs['order'] = seat
            pc[0], pc[1] = pc[1], pc[0]
            cs['cue'] = now
        bt = 0.55
        try:
            import settings
            bt = float(settings.blend_time())
        except Exception:
            pass
        k = cs['k']
        k = min(1.0, k + dt / bt) if want else max(0.0, k - dt / bt)
        if jump:
            k = 1.0 if want else 0.0
        cs['k'] = k
        e = k * k * (3.0 - 2.0 * k)
        self.split = k > 0.0 and two
        self.split_a = e
        # ---- split zoom-out: while split the world is shown some zoom steps further out, eased with the blend
        zs = z
        if self.split:
            try:
                import settings
                zs = z if getattr(self, 'horror_zoom', 0) else min(z, settings.zoom_out(zuser, int(_opt('splitzoom', 1))))
            except Exception:
                zs = z
        ze = z + (zs - z) * e
        LW = max(640, min(W, int(round(W / ze / 16.0)) * 16))
        LH = LW * H // W
        HW = LW // 2
        zf = W / float(LW)
        # ---- cameras. The camera may leave the map a little so that corners and the lift are never under the HUD
        mt, mb, mxx = 100.0 / zf, 138.0 / zf, 16.0 / zf

        def clampcam(cx, cy, vw, vh):
            lo, hi = T - mxx, ww - vw - T + mxx
            cx = max(lo, min(hi, cx)) if hi > lo else (ww - vw) / 2
            lo, hi = T - C.WALL_H - mt, wh - vh - T + mb
            cy = max(lo, min(hi, cy)) if hi > lo else (wh - vh) / 2
            return cx, cy
        f = 1.0 - 0.82 ** (dt * 60.0)
        f2 = 1.0 - (0.76 if bt < 0.4 else 0.80 if bt < 0.7 else 0.85) ** (dt * 60.0)      # option 'Übergang'
        if jump or fresh:
            f = f2 = 1.0
        cx = sum(p.x for p in alive) / len(alive)
        cy = sum(p.y for p in alive) / len(alive) - 20
        if len(alive) == 1:
            cx += math.cos(alive[0].ang) * 50
            cy += math.sin(alive[0].ang) * 40
        c = cs['c']
        if fresh or c is None:
            c = cs['c'] = [cx, cy]
        else:
            c[0] += (cx - c[0]) * f
            c[1] += (cy - c[1]) * f
        sx0, sy0 = clampcam(c[0] - LW / 2, c[1] - LH / 2, LW, LH)
        self.cam = [sx0, sy0]
        views = []
        if self.split:
            order = cs['order']
            for s in (0, 1):
                p = alive[order[s]]
                tx, ty = p.x + math.cos(p.ang) * 30, p.y - 20 + math.sin(p.ang) * 30
                q = pc[s]
                q[0] += (tx - q[0]) * f2
                q[1] += (ty - q[1]) * f2
                qx, qy = clampcam(q[0] - HW / 2, q[1] - LH / 2, HW, LH)
                bx = sx0 + s * HW                       # the part of the shared picture this half shows at k = 0
                v = View()
                v.vw, v.vh, v.ox, v.vid, v.side, v.z, v.sox = HW, LH, s * HW, p.idx, s, zf, s * (W // 2)
                v.camx, v.camy = int(round(bx + (qx - bx) * e)), int(round(sy0 + (qy - sy0) * e))
                self.cams[s] = [qx, qy]
                views.append(v)
        else:
            v = View()
            v.vw, v.vh, v.ox, v.vid, v.side, v.z, v.sox = LW, LH, 0, -1, -1, zf, 0
            v.camx, v.camy = int(round(sx0)), int(round(sy0))
            views.append(v)
            for i, p in enumerate(alive[:2]):
                pc[i][0], pc[i][1] = p.x, p.y - 20
                self.cams[i] = list(clampcam(p.x - HW / 2, p.y - 20 - LH / 2, HW, LH))
        self.views = views
        for p in alive:
            v = views[0]
            if len(views) == 2:
                own, oth = (views[0], views[1]) if views[0].vid == p.idx else (views[1], views[0])
                v = own
                if not (0 <= p.x - own.camx <= own.vw) and 0 <= p.x - oth.camx <= oth.vw:
                    v = oth                              # during the blend he may still be in the other half
            p.sx = (p.x - v.camx) * v.z + v.sox
            p.sy = (p.y - 22 - v.camy) * v.z + 22        # actors aim from (sx, sy - 22) = his chest on screen

    def world_at(self, sx, sy):
        """world point under a screen position (1280x720 space) - the inverse of the camera"""
        vs = self.views
        if not vs:
            return 0.0, 0.0
        v = vs[1] if (len(vs) == 2 and sx >= vs[1].sox) else vs[0]
        return (sx - v.sox) / v.z + v.camx, sy / v.z + v.camy

    def draw(self, frame, glow, ui, occ):
        """draws the world into the layers; returns kwargs for fx.render"""
        self.compute_views()
        occ.fill((0, 0, 0))
        lights = []
        for v in self.views:
            rect = pygame.Rect(v.ox, 0, v.vw, v.vh)
            v.frame = frame.subsurface(rect)
            v.glow = glow.subsurface(rect)
            ui.set_clip((v.sox, 0, int(v.vw * v.z + 0.5), H))
            self.draw_view(v, ui, lights)
            self.world.draw_occ(occ, v.camx, v.camy, v.ox, v.vw, v.vh) if getattr(self,'graphics',{}).get('shadow',2)>0 else None
        ui.set_clip(None)
        self.draw_overlay(ui)
        wc = self.weather.cur
        try:
            import settings as _settings; gfx=_settings.graphics(); self.graphics=gfx
        except Exception: gfx={}
        amb = C.DISTRICTS[self.district][1]
        k = wc['amb'] * (0.95 if self.power_on else 0.74)
        sun = wc['sun']
        snow, wind, rain, storm, fog, clouds = wc['snow'], wc['wind'], wc['rain'], wc['storm'], wc['fog'], wc['clouds']
        if getattr(self, 'indoor', False):               # inside a building: nothing falls from the sky
            snow = rain = storm = clouds = sun = 0.0
            fog = min(fog, 0.10)
            wind = 0.0
        season_tint={'winter':(0.92,1.0,1.12),'spring':(0.95,1.08,1.0),'summer':(1.12,1.02,0.88),'autumn':(1.08,0.92,0.82)}.get(getattr(self,'season','winter'),(1,1,1))
        atmo=gfx.get('atmosphere_mult',0.8)
        amb = tuple(min(1.0, amb[i] * k * (1+(season_tint[i]-1)*atmo) + (sun * (0.12 if i==0 else 0.08 if i==1 else 0))) for i in range(3))
        if getattr(self,'horror_dark',0): amb=tuple(a*0.62 for a in amb)
        pm=gfx.get('particle_mult',0.7); snow*=pm; rain*=pm; storm*=pm; fog=min(1.0,fog*(0.55+0.45*atmo)); clouds*=pm
        lights=sorted(lights,key=lambda l:-(l[4]*l[2]))[:(8,18,32,44)[gfx.get('light',2)]]
        lights=[(l[0],l[1],l[2],l[3],l[4]*gfx.get('neon_mult',1.0))+tuple(l[5:]) for l in lights]
        hurt = max((p.hurt_t * 1.4 + (0.5 if p.hp < p.maxhp * 0.3 and not p.downed else 0)) for p in self.players)
        alld = all(p.downed for p in self.players)
        sh = self.shake_v
        lw = sum(v.vw for v in self.views)
        csd = self.__dict__.get('_cs') or {}
        params = dict(lights=lights, ambient=amb, split_x=(lw // 2 if self.split else None), split_a=getattr(self, 'split_a', 1.0),
                    split_o=csd.get('wipe', 0.5), split_w=csd.get('k', 1.0),
                    view=(lw, self.views[0].vh), time=self.total_time,
                    shake=(random.uniform(-sh, sh), random.uniform(-sh, sh)) if sh > 0.3 else (0.0, 0.0),
                    flash=min(1.0, self.flash_v), flash_color=self.flash_col, hurt=min(1.0, hurt),
                    snow=snow, wind=wind, rain=rain, storm=storm, fog=fog, clouds=clouds, sun=sun,
                    aberration=(1.0 + (1.5 if self.psycho_near() else 0))*gfx.get('post_mult',0.8), desaturate=(0.85 if alld else 0.0)*max(0.35,gfx.get('post_mult',0.8)), lighting=gfx.get('light',2)>0, render_scale=gfx.get('scale',1.0), shadow=gfx.get('shadow_mult',0.8), post=gfx.get('post_mult',0.8), neon=gfx.get('neon_mult',1.0), depth=gfx.get('depth_mult',0.8), prebaked=gfx.get('prebaked_mult',0.85))
        atmo_mod=getattr(self,'atmosphaere',None)
        return atmo_mod.render_adjust(params) if atmo_mod is not None else params

    def _hook_err(self, hook, e):
        """a broken extension must never crash the game: report once, then drop it"""
        try:
            print('hook %s failed: %r' % (getattr(hook, '__name__', hook), e))
            for lst in (self.update_hooks, self.floor_hooks, self.draw_hooks['ground'], self.draw_hooks['top']):
                if hook in lst:
                    lst.remove(hook)
        except Exception:
            pass

    def psycho_near(self):
        for n in self.active:
            if n.psycho and n.state == 'combat':
                return True
        return False

    def draw_view(self, v, ui, lights):
        fr, gl = v.frame, v.glow
        cx, cy, vw, vh, ox = v.camx, v.camy, v.vw, v.vh, v.ox
        zm, sox = v.z, v.sox
        svw = int(vw * zm + 0.5)
        w = self.world
        if cx < 0 or cy < 0 or cx + vw > w.pw or cy + vh > w.ph:      # beyond the map: deliberate dark backdrop
            fr.fill((6, 8, 15))
            for gx in range(-((cx + cy) % 64), vw + vh, 64):
                pygame.draw.line(fr, (10, 13, 23), (gx, 0), (gx - vh, vh), 9)
            pygame.draw.rect(fr, (30, 44, 70), (-cx - 3, -cy - 3, w.pw + 6, w.ph + 6), 3)
        w.draw_floor(fr, cx, cy)
        tm = self.time
        # 2.5D depth layer (pre-baked look, option-scaled): wall drop shadows, warm/cool light pools,
        # vertical neon reflection streaks on wet ground. Gameplay stays flat and readable.
        try:
            import settings as _st; _gfx = _st.graphics()
        except Exception:
            _gfx = {}
        _depth = _gfx.get('depth_mult', 0.8); _pre = _gfx.get('prebaked_mult', 0.85)
        if _depth > 0:
            _cache=getattr(self,'_prebake_cache',None)
            if _cache is None: _cache=self._prebake_cache={}
            _sh=_cache.get(('shadow',vw,vh))
            if _sh is None: _sh=_cache[('shadow',vw,vh)]=pygame.Surface((vw, vh), pygame.SRCALPHA)
            _sh.fill((0,0,0,0))
            _a = int(78 * _depth)
            for _ty in range(max(0, int(cy // T) - 1), min(w.h, int((cy + vh) // T) + 2)):
                for _tx in range(max(0, int(cx // T) - 1), min(w.w, int((cx + vw) // T) + 2)):
                    if w.tile(_tx, _ty) in C.TALL_TILES and w.tile(_tx, _ty + 1) not in C.TALL_TILES:
                        pygame.draw.ellipse(_sh, (3, 5, 18, _a), (_tx * T - cx + 4, _ty * T - cy + T - 8, T + 18, 26))
            fr.blit(_sh, (0, 0))
        if _pre > 0:
            for L in self.lights_static:
                lx, ly, lr, col, inten = L[0], L[1], L[2], L[3], L[4]
                if inten <= 0 or lx < cx - lr or lx > cx + vw + lr or ly < cy - lr or ly > cy + vh + lr:
                    continue
                px, py = lx - cx, ly - cy
                pw_, ph_ = int(lr * 1.15), int(lr * 0.46)
                _cache=getattr(self,'_prebake_cache',None)
                if _cache is None: _cache=self._prebake_cache={}
                _key=('pool',pw_,ph_,tuple(col),round(_pre,2),round(min(1.0,inten),2))
                pool=_cache.get(_key)
                if pool is None:
                    if len(_cache)>500: _cache.clear()
                    pool=pygame.Surface((pw_, ph_), pygame.SRCALPHA)
                    for _i in range(7, 0, -1):
                        _f = _i / 7
                        pygame.draw.ellipse(pool, (col[0], col[1], col[2], int(13 * _pre * min(1.0, inten) * (1.15 - _f))),
                                            (pw_ * (1 - _f) / 2, ph_ * (1 - _f) / 2, pw_ * _f, ph_ * _f))
                    _cache[_key]=pool
                gl.blit(pool, (px - pw_ // 2, py - ph_ // 2 + 18))
                if L[5].kind in ('neon_sign', 'streetlamp', 'xmas_tree'):
                    for i in range(5):
                        yy = py + 16 + i * 13
                        ww = max(3, int((26 - i * 4) * _pre))
                        pygame.draw.line(gl, tuple(int(c * 0.42 * _pre) for c in col), (px - ww, yy), (px + ww, yy), 2)
        for hook in self.draw_hooks['ground']:
            try:
                hook(self, v)
            except Exception as e:
                self._hook_err(hook, e)
        # --- ground level: zones, exit glow, boss marks
        for z in self.zones:
            if z[5] == 'fire':
                pygame.draw.circle(gl, (90, 40, 10), (z[0] - cx, z[1] - cy), int(z[2] * min(1, z[3])), 0)
        if self.boss and not self.boss.dead:
            b = self.boss
            for m in b.b_marks:
                r = 85
                pygame.draw.circle(gl, (140, 30, 20), (m[0] - cx, m[1] - cy), r, 3)
                pygame.draw.circle(gl, (110, 20, 10), (m[0] - cx, m[1] - cy), int(r * max(0, 1 - m[2] / 1.6)))
            if b.b_mode == 'charge' and b.b_timer < 0.75:
                pygame.draw.line(gl, (150, 30, 20), (b.x - cx, b.y - cy), (b.x - cx + math.cos(b.b_ang) * 500, b.y - cy + math.sin(b.b_ang) * 500), 10)
            elif b.b_mode == 'sweep':
                pygame.draw.circle(gl, (150, 60, 20), (b.x - cx, b.y - cy), 150, 4)
            elif b.b_mode == 'laser' and b.b_timer < 0.7:
                pygame.draw.line(gl, (40, 110, 110), (b.x - cx, b.y - 10 - cy), (b.x - cx + math.cos(b.b_ang) * 700, b.y - 10 - cy + math.sin(b.b_ang) * 700), 3)
        # --- sorted layer
        items = []
        for sy, strip, dy in w.strip_items(cx, cy, vw, vh):
            items.append((sy, 0, strip, dy))
        x0, x1, y0, y1 = cx - 80, cx + vw + 80, cy - 40, cy + vh + 130
        for p in self.props:
            if x0 < p.x < x1 and y0 < p.y < y1:
                if p.flat:
                    self.draw_prop(v, p)
                else:
                    items.append((p.base, 1, p, 0))
        for pk in self.pickups:
            if x0 < pk['x'] < x1 and y0 < pk['y'] < y1:
                items.append((pk['y'] + 6, 3, pk, 0))
        for n in self.active:
            if x0 < n.x < x1 and y0 < n.y < y1 + 60:
                items.append((n.y, 2, n, 0))
        for p in self.players:
            if x0 < p.x < x1 and y0 < p.y < y1:
                items.append((p.y + 0.1, 2, p, 0))
        items.sort(key=lambda i: i[0])
        blit = fr.blit
        for it in items:
            k = it[1]
            if k == 0:
                blit(it[2], (0, it[3]), (cx, 0, vw, T + C.WALL_H))
            elif k == 1:
                self.draw_prop(v, it[2])
            elif k == 2:
                self.draw_actor(v, it[2], ui)
            else:
                self.draw_pickup(v, it[2])
        # --- bullets, beams, particles, rings
        for b in self.bullets:
            bx, by = b.x - cx, b.y - cy
            if -20 < bx < vw + 20 and -20 < by < vh + 20:
                if b.special in ('nade', 'empnade', 'molotov', 'gift', 'rocket', 'saw'):
                    pygame.draw.circle(fr, (40, 40, 50), (bx, by), b.r)
                    pygame.draw.circle(gl, b.color, (bx, by), b.r - 2)
                    if b.special == 'saw':
                        pygame.draw.circle(fr, (210, 220, 230), (bx, by), b.r, 2)
                elif b.special == 'flame':
                    r = int(4 + (1 - max(0, b.life) * 2) * 8)
                    pygame.draw.circle(gl, (200, 90 + random.randrange(60), 20), (bx, by), max(3, r))
                else:
                    sp = math.hypot(b.vx, b.vy) or 1
                    ln = 7 + sp / 90
                    ex, ey = bx - b.vx / sp * ln, by - b.vy / sp * ln
                    pygame.draw.line(gl, b.color, (bx, by), (ex, ey), 3 if b.r > 4 else 2)
                    pygame.draw.line(fr, (255, 255, 255), (bx, by), ((bx + ex) / 2, (by + ey) / 2), 2)
        for b in self.beams:
            f = b[5] / b[6]
            col = tuple(int(c * f) for c in b[4])
            if len(b) > 8:      # jagged lightning
                pts = [(b[0] - cx, b[1] - cy)]
                n = 6
                for i in range(1, n):
                    t = i / n
                    pts.append((b[0] + (b[2] - b[0]) * t - cx + random.uniform(-9, 9), b[1] + (b[3] - b[1]) * t - cy + random.uniform(-9, 9)))
                pts.append((b[2] - cx, b[3] - cy))
                pygame.draw.lines(gl, col, False, pts, b[7])
            else:
                pygame.draw.line(gl, col, (b[0] - cx, b[1] - cy), (b[2] - cx, b[3] - cy), max(1, int(b[7] * f)))
                pygame.draw.line(fr, (255, 255, 255), (b[0] - cx, b[1] - cy), (b[2] - cx, b[3] - cy), 1)
        for a in self.particles:
            px, py = a[0] - cx, a[1] - cy
            if 0 <= px < vw and 0 <= py < vh:
                s = a[7] if a[4] > a[5] * 0.4 else max(1, a[7] - 1)
                (gl if a[8] else fr).fill(a[6], (px, py, s, s))
        for r in self.rings:
            f = r[4] / 0.35
            col = tuple(int(c * (1 - f)) for c in r[3])
            pygame.draw.circle(gl, col, (r[0] - cx, r[1] - cy), max(2, int(r[2] * (0.3 + 0.7 * f))), 4)
        # --- lights for this view
        cxm, cym = cx + vw / 2, cy + vh / 2
        cand = []
        for L in self.lights_static:
            lx, ly, lr = L[0], L[1], L[2]
            if L[4] <= 0 or lx < cx - lr or lx > cx + vw + lr or ly < cy - lr or ly > cy + vh + lr:
                continue
            inten = L[4]
            k = L[5].kind
            if k == 'fire_barrel':
                inten *= 0.85 + 0.2 * math.sin(tm * 11 + lx) * math.sin(tm * 7.3)
            elif k == 'neon_sign':
                if math.sin(tm * 3 + lx * 0.37) > 0.97:
                    inten *= 0.4
            elif k == 'xmas_tree':
                inten *= (1.0 if self.power_on or L[5].used else 0.55) * (0.9 + 0.1 * math.sin(tm * 3))
            elif k == 'streetlamp' and not self.power_on:
                inten *= 0.72 + (0.2 * (math.sin(tm * 17 + lx) > 0.6) if int(lx) % 5 == 0 else 0)
            cand.append((abs(lx - cxm) + abs(ly - cym), (lx - cx + ox, ly - cy, lr, L[3], inten, v.side)))
        cand.sort(key=lambda c: c[0])
        budget = (4,7,10,12)[_gfx.get('light',2)] if self.split else (6,11,16,20)[_gfx.get('light',2)]
        for _, L in cand[:budget]:
            lights.append(L)
        for p in self.players:
            lights.append((p.x - cx + ox, p.y - 16 - cy, 145 if p.idx in getattr(self,'horror_players',set()) else 210, (190, 210, 255), 0.62 if not p.downed else 0.3, v.side))
            if not p.downed and p.has('drone'):
                dpx, dpy = _drone_pos(self, p)
                lights.append((dpx - cx + ox, dpy - cy, 64, p.color, 0.5, v.side))
        for f in self.flashes[:8]:
            lights.append((f[0] - cx + ox, f[1] - cy, f[2], f[3], min(1.0, f[6] * 0.55) * f[4] / f[5], v.side))      # calmer: flashes never white-out snow
        nb = 0
        for b in self.bullets:
            if nb >= 6:
                break
            if b.dtype in ('energy', 'fire', 'explosive') and 0 < b.x - cx < vw and 0 < b.y - cy < vh:
                nb += 1
                lights.append((b.x - cx + ox, b.y + 14 - cy, 80, b.color, 0.7, v.side))
        for z in self.zones:
            if z[5] == 'fire':
                lights.append((z[0] - cx + ox, z[1] - cy, 230, (255, 140, 50), 1.1, v.side))
        for hook in self.draw_hooks['top']:
            try:
                hook(self, v)
            except Exception as e:
                self._hook_err(hook, e)
        # --- world-space ui: floats, prompts, markers
        for f in self.floats:
            s = text_surf(f[2], f[5], f[3])
            ui.blit(s, ((f[0] - cx) * zm + sox - s.get_width() // 2, (f[1] - cy) * zm))
        for p in self.players:
            if p.prompt and (not self.split or p.idx == v.vid or v.vid == -1):
                label, px, py, prog, desc = p.prompt
                btn = 'E' if p.dev == 'kb' else 'A'
                s = text_surf('[%s] %s' % (btn, label), 14, (255, 255, 255))
                bx, by = int((px - cx) * zm) + sox - s.get_width() // 2, int((py - cy) * zm) - 18
                bx = max(sox + 4, min(sox + svw - s.get_width() - 4, bx))
                by = max(40, by)
                ui.fill((8, 12, 24, 190), (bx - 4, by - 2, s.get_width() + 8, s.get_height() + 4))
                ui.blit(s, (bx, by))
                if prog > 0:
                    ui.fill((90, 255, 170), (bx - 4, by + s.get_height() + 2, int((s.get_width() + 8) * prog), 4))
                if desc:
                    s2 = text_surf(desc, 12, (190, 215, 235))
                    bx2 = max(sox + 4, min(sox + svw - s2.get_width() - 4, int((px - cx) * zm) + sox - s2.get_width() // 2))
                    ui.fill((8, 12, 24, 190), (bx2 - 4, by - 20, s2.get_width() + 8, s2.get_height() + 3))
                    ui.blit(s2, (bx2, by - 19))
        self.draw_markers(v, ui)

    def draw_markers(self, v, ui):
        cx, cy = v.camx, v.camy
        z, ox = v.z, v.sox                      # everything here is on the ui layer: screen px
        vw, vh = int(v.vw * z + 0.5), int(v.vh * z + 0.5)
        targets = [(o.x, o.y - 50, 'objective') for o in self.objectives if not getattr(o, 'dead', False)]
        if self.exit_open:
            targets = [(self.exit[0], self.exit[1] - 30, 'exit')]
        for p in self.players:
            if p.downed:
                targets.append((p.x, p.y - 40, 'downed'))
            if self.split and p.idx != v.vid:
                targets.append((p.x, p.y - 30, 'p%d' % (p.idx + 1)))
        # hacker passive: sees hostiles through walls
        for p in self.players:
            if p.cls == 'hacker' and not p.downed and (not self.split or p.idx == v.vid):
                for n in self.active:
                    if n.dead or n.st['flee'] or n.faction in ('civil', 'ally'):
                        continue
                    if abs(n.x - p.x) < 520 and abs(n.y - p.y) < 420 and not self.world.los(p.x, p.y, n.x, n.y):
                        pygame.draw.rect(ui, (255, 70, 110), ((n.x - cx - 7) * z + ox, (n.y - cy - 34) * z, 14 * z, 30 * z), 1)
        bob = math.sin(self.time * 5) * 3
        for tx, ty, name in targets:
            sx, sy = (tx - cx) * z, (ty - cy) * z
            m = gfx.marker(name)
            if 20 <= sx <= vw - 20 and 60 <= sy <= vh - 120:
                if name != 'p1' and name != 'p2':
                    ui.blit(m, (sx + ox - 12, sy - 24 + bob))
                if name == 'exit':                 # the open lift must be impossible to miss
                    pr = (self.time * 1.2) % 1.0
                    ey0 = sy + 30 * z
                    pygame.draw.circle(ui, (90, 255, 120), (sx + ox, ey0), int((22 + 44 * pr) * z), 2)
                    pygame.draw.circle(ui, (40, 150, 70), (sx + ox, ey0), int((22 + 44 * ((pr + 0.5) % 1.0)) * z), 1)
                    s = text_surf('AUFZUG', 13, (120, 255, 150))
                    ui.blit(s, (sx + ox - s.get_width() // 2, sy - 42 + bob))
            else:
                # edge arrow
                ccx, ccy = vw / 2, vh / 2
                dx, dy = sx - ccx, sy - ccy
                k = min((ccx - 30) / (abs(dx) or 1), (ccy - 70) / (abs(dy) or 1))
                ex, ey = ccx + dx * k, ccy + dy * k
                ui.blit(m, (ex + ox - 12, ey - 12))
                a = math.atan2(dy, dx)
                col = {'objective': (255, 220, 60), 'exit': (90, 255, 120), 'downed': (255, 60, 60), 'p1': (80, 230, 255), 'p2': (255, 90, 220)}[name]
                tip = (ex + ox + math.cos(a) * 20, ey + math.sin(a) * 20)
                pygame.draw.polygon(ui, col, [tip, (ex + ox + math.cos(a + 2.5) * 9 + math.cos(a) * 10, ey + math.sin(a + 2.5) * 9 + math.sin(a) * 10),
                                              (ex + ox + math.cos(a - 2.5) * 9 + math.cos(a) * 10, ey + math.sin(a - 2.5) * 9 + math.sin(a) * 10)])
                d = int(math.hypot(dx, dy) / z / T)
                s = text_surf(('Aufzug %dm' if name == 'exit' else '%dm') % d, 11, col)
                ui.blit(s, (ex + ox - s.get_width() // 2, ey + 12))

    def draw_prop(self, v, p):
        cx, cy = v.camx, v.camy
        if p.dead:
            if p.kind == 'gift':
                return
            s = gfx.prop_destroyed(p.kind, p.variant)
            v.frame.blit(s, (p.x - cx - s.get_width() // 2, p.base - cy - s.get_height()))
            return
        s = gfx.prop(p.kind, p.variant)
        x, y = p.x - cx - p.w // 2, p.base - cy - p.h
        if p.flat:
            y = p.y - cy - p.h // 2
            if not self.exit_open:
                v.frame.blit(s, (x, y))
                return
        elif p.kind not in ('streetlamp', 'neon_sign', 'camera'):
            sh = gfx.shadow(max(16, p.w - 4), 12)
            v.frame.blit(sh, (p.x - cx - sh.get_width() // 2, p.base - cy - 8))
        v.frame.blit(s, (x, y))
        if p.flash > 0:
            v.glow.fill((120, 120, 120), (x + p.w // 4, y + p.h // 4, p.w // 2, p.h // 2))
        g_ = gfx.prop_glow(p.kind, p.variant)
        if g_ is not None and p.disabled <= 0:
            if p.kind == 'xmas_tree' and not (self.power_on or p.used) and int(self.time * 2) % 2:
                return
            v.glow.blit(g_, (x, y))
        if p.kind == 'turret':
            col = (120, 255, 200) if p.ally else (255, 60, 60) if p.disabled <= 0 else (80, 80, 80)
            x0, y0 = p.x - cx, p.base - cy - 26
            pygame.draw.line(v.frame, (30, 30, 40), (x0, y0), (x0 + math.cos(p.ang) * 20, y0 + math.sin(p.ang) * 20), 6)
            pygame.draw.line(v.glow, col, (x0 + math.cos(p.ang) * 14, y0 + math.sin(p.ang) * 14), (x0 + math.cos(p.ang) * 20, y0 + math.sin(p.ang) * 20), 3)
        elif p.kind == 'camera' and p.disabled <= 0:
            col = (255, 60, 60) if p.cd < 0.9 or self.alarm > 0 else (90, 255, 120)
            pygame.draw.circle(v.glow, col, (p.x - cx, p.base - cy - p.h + 6), 3)
        if p.tag and p.kind == 'generator':
            pygame.draw.circle(v.glow, (255, 200, 60), (p.x - cx, y - 6), 3 + int(math.sin(self.time * 6) * 1.5 + 1.5))

    def draw_pickup(self, v, pk):
        cx, cy = v.camx, v.camy
        k = pk['kind']
        bob = math.sin(pk['t'] * 3.5) * 3
        if k == 'mod':
            ic = gfx.icon_tinted('mod', D.MODS[pk['mod']]['color'])
            col = D.MODS[pk['mod']]['color']
        else:
            ic = gfx.icon(k)
            col = D.WEAPONS[k]['color'] if k in D.WEAPONS else (255, 230, 120) if k == 'credits' else (200, 255, 220)
        x, y = pk['x'] - cx, pk['y'] - cy
        sh = gfx.shadow(22, 8)
        v.frame.blit(sh, (x - 11, y - 2))
        v.frame.blit(ic, (x - ic.get_width() // 2, y - 22 + bob))
        pygame.draw.circle(v.glow, tuple(c // 5 for c in col), (x, y - 8 + bob), 13)
        if pk['price']:
            s = text_surf('%d Cr' % pk['price'], 12, (255, 230, 100))
            v.frame.blit(s, (x - s.get_width() // 2, y - 40))

    def draw_actor(self, v, a, ui):
        cx, cy, ox = v.camx, v.camy, v.ox
        fr, gl = v.frame, v.glow
        x, y = a.x - cx, a.y - cy
        fac = facing_of(a.ang)
        frame = (int(a.anim) % C.WALK_FRAMES) if a.moving else 0
        isp = a.is_player
        alpha = 255
        if isp:
            if a.downed:
                s = gfx.hero_corpse(a.brother, a.cls)
                fr.blit(s, (x - s.get_width() // 2, y - s.get_height() // 2 - 4))
                if a.revive > 0 or True:
                    pygame.draw.circle(gl, (120, 20, 20), (x, y - 6), 20 + int(math.sin(self.time * 5) * 3), 2)
                return
            spr = gfx.hero(a.brother, a.cls, fac, frame)
            glow_s = gfx.hero_glow(a.brother, a.cls, fac, frame)
            if a.cloak > 0:
                alpha = 70
            elif a.invuln > 0 and a.dodge_t <= 0 and int(self.time * 16) % 2:
                alpha = 130
            wkey = a.gun['key'] if a.gun else None
            if a.swing > 0:
                wkey = a.swing_key
        else:
            if a.kind == 'civilian':
                spr = gfx.civilian(a.variant, fac, frame)
                glow_s = None
            else:
                spr = gfx.char(a.kind, fac, frame)
                glow_s = gfx.char_glow(a.kind, fac, frame)
            if 'tarn' in a.affixes and a.windup <= 0 and a.flash <= 0:
                alpha = 28 if not self.near_player(a.x, a.y, 130) else 110
            wkey = a.weapon if (a.state == 'combat' or a.swing > 0) else None
        sw, sh_ = spr.get_size()
        hover = 0
        if a.flying:
            hover = 14 + math.sin(self.time * 4 + a.x) * 3
        # shadow / elite ring
        shd = gfx.shadow(int(a.r * 3.1), int(a.r * 1.05) + 2)
        fr.blit(shd, (x - shd.get_width() // 2 + 7, y - shd.get_height() // 2 + 3))
        if isp or a.psycho:
            _rc = a.color if isp else (255, 60, 80)
            pygame.draw.ellipse(gl, tuple(int(c * 0.16) for c in _rc), (x - 18, y + 5, 36, 10))
        if isp:
            pygame.draw.ellipse(gl, tuple(c // 3 for c in a.color), (x - 15, y - 6, 30, 13), 2)
        elif a.psycho:
            pygame.draw.ellipse(gl, (160 + int(60 * math.sin(self.time * 20)), 10, 10), (x - 20, y - 8, 40, 17), 3)
        elif a.affixes:
            pygame.draw.ellipse(gl, tuple(c // 2 for c in D.AFFIXES[a.affixes[0]]['color']), (x - 17, y - 7, 34, 15), 2)
        elif a.faction == 'ally':
            pygame.draw.ellipse(gl, (30, 110, 60), (x - 15, y - 6, 30, 13), 2)
        elif a.target_mark:
            pygame.draw.ellipse(gl, (130, 110, 20), (x - 17, y - 7, 34, 15), 2)
        bx, by = x - sw // 2, y - sh_ + 4 - hover
        if a.psycho:
            bx += random.randint(-2, 2)
        # weapon behind when facing up
        wdraw = None
        if wkey and wkey != 'fist':
            ang = a.ang
            if a.swing > 0:
                w = D.WEAPONS[a.swing_key]
                half = math.radians(w['arc']) / 2
                ang = a.ang - half + (1 - a.swing / 0.16) * 2 * half
            wr = gfx.weapon_rot(wkey, ang)
            if wr:
                hx, hy = x + math.cos(ang) * 9, y - 22 - hover + math.sin(ang) * 6
                wdraw = (wr, hx, hy, gfx.weapon_rot(wkey, ang, True))
        if wdraw and fac == 'up' and alpha == 255:
            fr.blit(wdraw[0][0], (wdraw[1] - wdraw[0][1][0], wdraw[2] - wdraw[0][1][1]))
        if alpha < 255:
            spr = spr.copy()
            spr.set_alpha(alpha)
        fr.blit(spr, (bx, by))
        if a.flash > 0:
            wh = gfx.hero_white(a.brother, a.cls, fac, frame) if isp else gfx.char_white(a.kind, fac, frame)
            fr.blit(wh, (bx, by))
        elif glow_s is not None and alpha == 255:
            gl.blit(glow_s, (bx, by))
        if a.freeze > 0:
            ice = pygame.Rect(bx + sw // 2 - 16, by + sh_ - 56, 32, 54)
            pygame.draw.rect(gl, (50, 90, 130), ice, 0, 6)
            pygame.draw.rect(fr, (200, 235, 255), ice, 2, 6)
        if wdraw and (fac != 'up' or alpha < 255) and alpha > 60:
            fr.blit(wdraw[0][0], (wdraw[1] - wdraw[0][1][0], wdraw[2] - wdraw[0][1][1]))
            if wdraw[3]:
                gl.blit(wdraw[3][0], (wdraw[1] - wdraw[3][1][0], wdraw[2] - wdraw[3][1][1]))
        if a.swing > 0:
            w = D.WEAPONS[a.swing_key]
            reach = w['reach'] + a.r
            half = math.radians(w['arc']) / 2
            pts = []
            for i in range(7):
                an = a.ang - half + i / 6 * 2 * half
                pts.append((x + math.cos(an) * reach, y - 18 + math.sin(an) * reach * 0.9))
            col = tuple(int(c * a.swing / 0.16) for c in w['color'])
            pygame.draw.lines(gl, col, False, pts, 4)
        if a.burn > 0 and random.random() < 0.5:
            pygame.draw.circle(gl, (255, 140, 40), (x + random.randint(-8, 8), y - 20 - random.randint(0, 24)), 3)
        # santa hats at christmas :)
        if not isp and a.hat and self.xmas:
            ht = gfx.head_top(a.kind)
            if ht and fac != 'up':
                hs = gfx.hat_santa()
                fr.blit(hs, (bx + ht[0] - hs.get_width() // 2, by + ht[1] - hs.get_height() + 5))
        # ---- ui bits above the head
        z, sox = v.z, v.sox
        ux, uy = int(x * z) + sox, int((by - 6) * z)
        if isp:
            if a.has('drone'):
                ds, dg = _drone_sprite(a.color)
                dpx, dpy = _drone_pos(self, a)
                hov = 44 + math.sin(self.time * 5.0 + a.idx * 1.7) * 3
                dsh = gfx.shadow(14, 6)
                fr.blit(dsh, (dpx - cx - 7, dpy - cy - 3))
                fr.blit(ds, (dpx - cx - 11, dpy - cy - hov - 7))
                gl.blit(dg, (dpx - cx - 11, dpy - cy - hov - 7))
            m = gfx.marker('p%d' % (a.idx + 1))
            ui.blit(m, (ux - 12, uy - 22 + math.sin(self.time * 4 + a.idx) * 2))
            if a.acd <= 0 and a.acd > -0.3:
                pass
        else:
            if a.hp < a.maxhp and not a.boss:
                wbar = 30
                ui.fill((0, 0, 0, 180), (ux - wbar // 2 - 1, uy - 1, wbar + 2, 6))
                ui.fill((255, 70, 70) if a.faction != 'ally' else (90, 255, 140), (ux - wbar // 2, uy, int(wbar * max(0, a.hp) / a.maxhp), 4))
                if a.shield > 0:
                    ui.fill((110, 170, 255), (ux - wbar // 2, uy - 3, int(wbar * a.shield / max(1, a.shield_max)), 2))
            if a.alert_mark > 0:
                ui.blit(gfx.marker('alert'), (ux - 12, uy - 30))
            elif a.state == 'search' and not a.boss:
                ui.blit(gfx.marker('question'), (ux - 12, uy - 30))
            elif a.sleep > 0:
                s = text_surf('z Z z', 12, (160, 255, 160))
                ui.blit(s, (ux - s.get_width() // 2, uy - 18))
            if a.psycho or a.affixes or a.target_mark:
                nm = a.name if (a.psycho or a.target_mark) else D.AFFIXES[a.affixes[0]]['name']
                col = (255, 60, 60) if a.psycho else (255, 220, 90) if a.target_mark else D.AFFIXES[a.affixes[0]]['color']
                s = text_surf(nm, 11, col)
                ui.blit(s, (ux - s.get_width() // 2, uy - 14 - (16 if a.alert_mark > 0 else 0)))
            if a.bark:
                s = text_surf(a.bark[0], 12, (235, 240, 255))
                bx2 = max(sox + 4, min(sox + int(v.vw * z) - s.get_width() - 4, ux - s.get_width() // 2))
                ui.fill((8, 12, 24, 170), (bx2 - 3, uy - 36, s.get_width() + 6, s.get_height() + 2))
                ui.blit(s, (bx2, uy - 35))
            if a.windup > 0 and a.weapon and not D.WEAPONS[a.weapon]['melee']:
                pygame.draw.circle(gl, (255, 60, 60), (x + math.cos(a.ang) * 20, y - 22 - hover + math.sin(a.ang) * 20), 4)

    def draw_overlay(self, ui):
        """screen-space extras drawn by the game itself: crosshair, minimap, big map"""
        cs = self.__dict__.get('_cs') or {}
        # --- whose half is whose: thin strip in the brother's colour while split, frame glow + name tag when it splits
        if self.split and len(self.views) == 2:
            try:
                e = max(0.0, min(1.0, getattr(self, 'split_a', 1.0)))
                ct = self.total_time - cs.get('cue', -99.0)
                hw = W // 2
                for v in self.views:
                    if not 0 <= v.vid < len(self.players):
                        continue
                    p = self.players[v.vid]
                    col = p.color
                    x0 = int(v.sox)
                    ui.fill((col[0], col[1], col[2], int(225 * e)), (x0 + (2 if v.side == 1 else 0), 0, hw - 2, 4))
                    ui.fill((4, 6, 14, int(150 * e)), (x0 + (2 if v.side == 1 else 0), 4, hw - 2, 1))
                    if 0.0 <= ct < 1.6:
                        f = min(1.0, ct / 0.15) * min(1.0, (1.6 - ct) / 0.55)
                        al = int(255 * f)
                        for s, (ox_, oy_) in _cue_frame(hw, H, col):
                            s.set_alpha(al)
                            ui.blit(s, (x0 + ox_, oy_))
                        tg = _cue_tag(p.name, col)
                        tg.set_alpha(al)
                        ty = 250 if getattr(self, 'banner_t', 9.0) < 3.6 else 128      # below the floor banner
                        ui.blit(tg, (x0 + hw // 2 - tg.get_width() // 2, ty - int(10 * (1.0 - min(1.0, ct / 0.15)))))
            except Exception:
                pass
        # --- crosshair (mouse) / aim marker (gamepad): thick, dark outline, centre dot, in the brother's colour
        bigx = _opt('cross', 'normal') == 'big'
        for p in self.players:
            if p.downed:
                continue
            inp = self.mgr.get(p.dev)
            if inp.mouse is not None:
                mx, my = inp.mouse
                s = _cross_sprite(p.color, bigx, False)
            else:
                zz = self.views[0].z if self.views else 1.0
                mx, my = p.sx + math.cos(p.ang) * 110 * zz, p.sy - 22 + math.sin(p.ang) * 110 * zz
                s = _cross_sprite(p.color, bigx, True)
            ui.blit(s, (int(mx) - s.get_width() // 2, int(my) - s.get_height() // 2))
        big = any(self.mgr.get(p.dev).map_p for p in self.players)
        if big:
            self.show_map = not getattr(self, 'show_map', False)
        # --- short note after a zoom change
        nt = (pygame.time.get_ticks() - cs.get('note', -9999)) / 1000.0
        if 0 <= nt < 1.6:
            s = text_surf('Zoom %.2f×' % self.zoom, 15, (160, 230, 255))
            bx, by = W // 2 - s.get_width() // 2, 52
            ui.fill((8, 12, 24, 200), (bx - 10, by - 4, s.get_width() + 20, s.get_height() + 8))
            pygame.draw.rect(ui, (60, 180, 220), (bx - 10, by - 4, s.get_width() + 20, s.get_height() + 8), 1)
            ui.blit(s, (bx, by))
        # --- 'Nie geteilt': a small arrow where a brother is held back at the edge of the shared picture
        for p in self.players:
            if self.total_time - cs.get('edge', {}).get(p.idx, -9) < 0.4 and self.views:
                o = self.other(p) if len(self.players) == 2 else None
                if o is not None:
                    a = math.atan2(o.sy - p.sy, o.sx - p.sx)
                    ex, ey = p.sx + math.cos(a) * 46, p.sy - 22 + math.sin(a) * 46
                    pygame.draw.polygon(ui, p.color, [(ex + math.cos(a) * 12, ey + math.sin(a) * 12),
                                                      (ex + math.cos(a + 2.4) * 9, ey + math.sin(a + 2.4) * 9),
                                                      (ex + math.cos(a - 2.4) * 9, ey + math.sin(a - 2.4) * 9)])
        mini = self.world.minimap()
        blink = int(self.time * 3) % 2
        showbig = getattr(self, 'show_map', False)
        if showbig:
            sc = min(5, int(min(1000 / mini.get_width(), 470 / mini.get_height()) * 2) / 2) or 1
            mw, mh = int(mini.get_width() * sc), int(mini.get_height() * sc)
            mx, my = (W - mw) // 2, (H - mh) // 2 - 14
            ui.fill((6, 8, 16, 238), (mx - 8, my - 30, mw + 16, mh + 104))
            pygame.draw.rect(ui, (60, 180, 220), (mx - 8, my - 30, mw + 16, mh + 104), 1)
            ui.blit(pygame.transform.scale(mini, (mw, mh)), (mx, my))
            s = text_surf(self.level_name + '   [M / Back: schließen]', 14, (160, 220, 255))
            ui.blit(s, (mx, my - 24))
            k = sc * 2 / T
            # places with icons + legend
            seen = []
            for r in self.world.rooms:
                kind = r.get('place') or r.get('kind')
                if not kind or kind in ('home', 'secret'):
                    continue
                ic = _MAP_ICONS.get(kind)
                if ic is None:
                    ic = (str(kind)[:1].upper(), (170, 180, 205), str(kind).capitalize())
                if kind not in seen:
                    seen.append(kind)
                rx, ry, rw, rh = r['rect']
                _map_icon(ui, mx + (rx + rw / 2) * T * k, my + (ry + rh / 2) * T * k, ic[0], ic[1])
            vend = False
            for p in self.props:
                if p.kind in ('vending', 'atm') and not p.dead:
                    vend = True
                    ui.fill((255, 150, 60), (mx + p.x * k - 2, my + p.y * k - 2, 4, 4))
            _map_icon(ui, mx + self.exit[0] * k, my + self.exit[1] * k, '↑' if self.exit_open or blink else ' ',
                      (90, 255, 120) if self.exit_open else (60, 150, 80), 9)
            lx, ly = mx, my + mh + 10
            leg = [('↑', (90, 255, 120), 'Aufzug' if self.exit_open else 'Aufzug (noch zu)'), ('!', (255, 220, 60), 'Auftrag')]
            leg += [_MAP_ICONS.get(kd) or (str(kd)[:1].upper(), (170, 180, 205), str(kd).capitalize()) for kd in seen]
            if vend:
                leg.append(('·', (255, 150, 60), 'Automat'))
            for ch, col, name in leg:
                s = text_surf(name, 12, (200, 210, 230))
                if lx + 20 + s.get_width() > mx + mw + 4:
                    if ly > my + mh + 50:
                        break
                    lx, ly = mx, ly + 20
                _map_icon(ui, lx + 7, ly + 8, ch, col)
                ui.blit(s, (lx + 18, ly))
                lx += 30 + s.get_width()
        else:
            mw, mh = mini.get_width(), mini.get_height()
            mx, my = W - mw - 12, 64
            if self.split:
                mx = W // 2 + 10
                my = 8
            ms = cs.get('mini_s')
            if ms is None or ms.get_size() != mini.get_size():
                ms = cs['mini_s'] = mini.copy() if not cs else pygame.Surface(mini.get_size())
            if cs:
                ms.blit(mini, (0, 0))
            fa = self._hud_fade('mini', (mx, my, mw, mh))       # never hide a brother / the lift / a target
            ms.set_alpha(int(190 * fa))
            ui.blit(ms, (mx, my))
            pygame.draw.rect(ui, (60, 180, 220, int(255 * fa)), (mx - 1, my - 1, mw + 2, mh + 2), 1)
            k = 2 / T
            ex, ey = mx + self.exit[0] * k, my + self.exit[1] * k
            if self.exit_open:
                pygame.draw.rect(ui, (10, 40, 20), (ex - 5, ey - 5, 11, 11))
                pygame.draw.rect(ui, (90, 255, 120), (ex - 4, ey - 4, 9, 9), 0 if blink else 2)
            else:
                pygame.draw.rect(ui, (60, 150, 80), (ex - 3, ey - 3, 7, 7), 1)
        for o in self.objectives:
            if not getattr(o, 'dead', False):
                ox_, oy_ = mx + o.x * k, my + o.y * k
                if showbig:
                    _map_icon(ui, ox_, oy_, '!', (255, 220, 60) if blink else (190, 150, 30), 8)
                else:
                    pygame.draw.rect(ui, (40, 30, 0), (ox_ - 4, oy_ - 4, 8, 8))
                    pygame.draw.rect(ui, (255, 220, 60), (ox_ - 3, oy_ - 3, 6, 6), 0 if blink else 1)
        if self.secret_shown and not self.secret_found:
            for r in self.world.rooms:
                if r.get('kind') == 'secret':
                    rx, ry, rw, rh = r['rect']
                    pygame.draw.rect(ui, (255, 120, 220), (mx + rx * T * k, my + ry * T * k, rw * T * k, rh * T * k), 1)
        for n in self.active:
            if n.psycho or (n.state == 'combat' and n.faction != 'ally'):
                ui.fill((255, 60, 60), (mx + n.x * k - 1, my + n.y * k - 1, 2, 2))
        for p in self.players:
            pygame.draw.circle(ui, (0, 0, 0), (mx + p.x * k, my + p.y * k), 5 if showbig else 4)
            pygame.draw.circle(ui, p.color, (mx + p.x * k, my + p.y * k), 4 if showbig else 3)

    def _hud_fade(self, key, rect):
        """opacity factor (1.0 .. 0.4, eased) for the HUD panel 'key' at screen rect: fades while a brother, the open
        lift or a mission target is underneath it (A)"""
        cs = self.__dict__.get('_cs')
        if cs is None or not self.views:
            return 1.0
        x0, y0, x1, y1 = rect[0] - 14, rect[1] - 6, rect[0] + rect[2] + 14, rect[1] + rect[3] + 46
        hit = False
        for p in self.players:                           # p.sx / p.sy = his feet on screen; the body is above
            if x0 < p.sx < x1 and y0 < p.sy - 10 < y1 + 10:
                hit = True
                break
        if not hit:
            pts = [(o.x, o.y) for o in self.objectives if not getattr(o, 'dead', False)]
            if self.exit_open:
                pts.append((self.exit[0], self.exit[1]))
            for v in self.views:
                z = v.z
                sx1 = v.sox + v.vw * z
                for wx, wy in pts:
                    sx, sy = (wx - v.camx) * z + v.sox, (wy - v.camy) * z
                    if v.sox <= sx < sx1 and x0 < sx < x1 and y0 < sy - 10 < y1 + 10:
                        hit = True
                        break
                if hit:
                    break
        fd = cs.setdefault('fade', {})
        cur, last = fd.get(key, (1.0, -1.0))
        now = self.total_time
        dt = max(0.0, min(0.1, now - last))               # (paused: the picture stands still, so does the fade)
        tgt = 0.4 if hit else 1.0
        cur += max(-dt * 4.0, min(dt * 4.0, tgt - cur))
        fd[key] = (cur, now)
        return cur

    def hud(self):
        _bigmap = getattr(self,'show_map',False)
        ps = []
        for p in self.players:
            gun = p.gun
            g2 = p.guns[1 - p.gi]['key'] if len(p.guns) > 1 else None
            buffs = []
            if p.buff_wine > 0:
                buffs.append('Glühwein')
            if p.buff_stim > 0:
                buffs.append('Stim')
            if p.cloak > 0:
                buffs.append('Getarnt')
            ps.append({'name': p.name, 'brother': p.brother, 'cls': p.cls, 'color': gfx.class_color(p.cls), 'hp': p.hp, 'maxhp': p.maxhp,
                       'shield': p.shield, 'gun': gun['key'] if gun else None, 'ammo': gun['ammo'] if gun else None, 'gun2': g2,
                       'mag': gun.get('mag') if gun else None, 'magsize': D.WEAPONS[gun['key']].get('mag') if gun else None,
                       'reload': (p.reload_t / max(0.01, p.reload_max)) if getattr(p, 'reload_t', 0) > 0 else 0.0,
                       'melee': p.melee, 'item': p.item_sel, 'item_count': p.items.get(p.item_sel, 0) if p.item_sel else 0,
                       'ability': 1.0 if p.acd <= 0 else max(0.0, 1 - p.acd / p.cdef['cd']), 'ability_name': p.cdef['aname'],
                       'mods': p.mods, 'downed': p.downed, 'solo': self.solo, 'continues': self.continues,
                       'revive_frac': max(0.0,min(1.0,self.revive_all_t/1.6)) if all(q.downed for q in self.players) else 0.0, 'buffs': buffs})
        boss = None
        if self.boss and self.boss.aggro and not self.boss.dead:
            boss = {'name': self.boss.name, 'hp': self.boss.hp, 'maxhp': self.boss.maxhp}
        banner = None
        if self.banner_t < 4.0:
            banner = ('Ebene %d - %s' % (self.floor, C.DISTRICTS[self.district][0]), self.level_name, self.banner_t)
        fade = {}
        try:
            seat = _seat_order(self.players)
            for slot in range(min(2, len(ps))):
                x0 = 12 if slot == 0 else W - 12 - 344
                fade['p%d' % seat[slot]] = self._hud_fade('p%d' % slot, (x0, H - 12 - 112, 344, 112))
            nm = len(self.missions)
            if nm or self.exit_open:
                fade['missions'] = self._hud_fade('missions', (12, 12, 300, 46 + 22 * nm))
        except Exception:
            seat = (0, 1)
        return {'seat': seat, 'fade': fade, 'pcolors': [p.color for p in self.players],
                'players': ps, 'credits': self.credits, 'continues': self.continues, 'floor': self.floor,
                'district': C.DISTRICTS[self.district][0], 'level_name': self.level_name,
                'missions': [] if _bigmap else [{'title': m['title'], 'desc': m.get('desc', ''), 'done': m['done']} for m in self.missions],
                'exit_open': self.exit_open and not _bigmap, 'boss': boss, 'messages': [] if _bigmap else [(t[0], t[1], t[2]) for t in self.toasts],
                'weather': self.weather.STATES[self.weather.state]['name'], 'split': self.split, 'banner': None if _bigmap else banner}


# ===================================================================================================== C: savegame
# export_state() / restore_state(): everything a run accumulates (meta.py writes it to savegame.json at every
# campfire). Simple attributes that other modules add to the Game later are saved as 'extra' unless listed here;
# restore sets them BEFORE load_floor(), so anything that is reset per floor simply gets reset again.
_SAVE_SKIP = frozenset((
    'alarm', 'banner_t', 'boss', 'combat_t', 'continues', 'credits', 'district', 'done_t', 'exit_open', 'exit_t', 'flash_v',
    'floor', 'hitstop', 'indoor', 'kills', 'level_name', 'music_cur', 'n_players', 'path_budget', 'power_on',
    'psycho_announced', 'result', 'revive_all_t', 'secret_found', 'secret_shown', 'seed', 'shake_v', 'show_map', 'split',
    'time', 'total_credits', 'total_kills', 'total_time', 'wanted', 'wanted_stars', 'xmas', 'zoom', 'heat', 'split_a'))


def _game_export(self):
    """JSON-ready dict of the run (not of the floor layout: continuing builds a fresh floor)"""
    d = {'floor': int(self.floor), 'seed': int(self.seed), 'n_players': int(self.n_players), 'credits': int(self.credits),
         'continues': int(self.continues), 'total_time': round(float(self.total_time), 1), 'total_kills': int(self.total_kills),
         'total_credits': int(self.total_credits), 'heat': int(getattr(self, 'heat', 0) or 0), 'wanted_state': getattr(getattr(self,'events',None),'export_wanted',lambda: None)(),
         'run_stats': getattr(self, 'run_stats', None), 'players': [p.export_state() for p in self.players],
         'no_offer': sorted(int(f) for f in getattr(self, 'no_offer', ()) if isinstance(f, int))}
    extra = {}
    for k, v in self.__dict__.items():
        if k in _SAVE_SKIP or k.startswith('_') or k.endswith(('_t', '_cd')):
            continue
        if isinstance(v, (bool, int, float, str)):
            extra[k] = v
    d['extra'] = extra
    return d


def _game_restore(self, state):
    """put a saved run back into this (freshly created) Game and build its floor. The players of this Game must have
    been created with the saved brother / class (meta.continue_game does that); the devices are the new ones."""
    def num(key, default):
        v = state.get(key, default)
        return v if isinstance(v, (int, float)) and not isinstance(v, bool) else default
    self.credits = max(0, int(num('credits', self.credits)))
    self.continues = max(0, min(int(getattr(self,'chips_max',getattr(D, 'CHIPS_MAX', 2))), int(num('continues', self.continues))))
    try:                                  # B6: floors replayed after a setback (no second implant at their campfire)
        self.no_offer = set(int(f) for f in (state.get('no_offer') or ()) if isinstance(f, int) and not isinstance(f, bool))
    except Exception:
        self.no_offer = set()
    self.total_time = float(num('total_time', 0.0))
    self.total_kills = int(num('total_kills', 0))
    self.total_credits = int(num('total_credits', 0))
    if isinstance(state.get('run_stats'), dict):
        self.run_stats = state['run_stats']
    for k, v in (state.get('extra') or {}).items():
        if isinstance(k, str) and k not in _SAVE_SKIP and not k.startswith('_') and isinstance(v, (bool, int, float, str)):
            setattr(self, k, v)
    for p, d in zip(self.players, state.get('players') or []):
        if isinstance(d, dict):
            try:
                p.restore_state(d)
            except Exception as e:
                print('savegame: player not fully restored: %r' % (e,))
    if isinstance(state.get('wanted_state'), dict):
        self._restore_wanted = state['wanted_state']
    floor = max(1, min(C.TOTAL_FLOORS, int(num('floor', 1))))
    hp = [p.hp for p in self.players]
    self.load_floor(floor)
    for p, h in zip(self.players, hp):
        p.hp = max(1.0, min(p.maxhp, max(h, p.hp)))


Game.export_state = _game_export
Game.restore_state = _game_restore
