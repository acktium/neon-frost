"""NEON FROST - living district soundscape on top of the soundtrack.

Soundscape(game).update(dt) is called once per frame from Game.update:
  * one quiet ambience bed per district, ducked indoors while a muffled room tone fades in
  * positional loops (fire barrels / fire zones, neon signs, generators / mainframes / servers)
  * sparse random one-shots that fit the district, never during combat or a boss fight
  * the HOPE moment: when the power comes back a small cheer and a church bell, a warmer bed afterwards
Uses its own random.Random, never touches game state and never raises into the game loop.
"""
import math
import random

try:
    import audio
except Exception:  # pragma: no cover
    audio = None

BEDS = ('amb_city_low', 'amb_market', 'amb_harbor', 'amb_corp', 'amb_factory')
BED_VOL = (0.62, 0.55, 0.62, 0.5, 0.55)
INDOOR_DUCK = 0.35          # bed level when everybody is inside
INDOOR_VOL = 0.5
HOPE_BED = 0.78             # bed gets a little quieter once the lights are back on
HEAR = 350.0                # px: positional loops are inaudible beyond this
SCAN_EVERY = 0.25
# positional loop -> (prop kinds, volume right next to it)
EMITTERS = {
    'amb_fire': (('fire_barrel',), 0.55),
    'amb_neon': (('neon_sign',), 0.42),
    'amb_machine': (('generator', 'mainframe', 'server'), 0.5),
}
OWNED = BEDS + ('amb_indoor',) + tuple(EMITTERS)
# district -> (name, weight, volume); before the power is back
ONESHOTS = (
    (('siren_far', 3, 0.5), ('dog_far', 3, 0.5), ('metal_clank', 1, 0.3), ('drone_pass', 1, 0.3)),
    (('siren_far', 2, 0.4), ('drone_pass', 2, 0.35), ('dog_far', 1, 0.4), ('toy_jingle', 1, 0.25), ('metal_clank', 1, 0.3)),
    (('foghorn', 3, 0.5), ('gull', 3, 0.45), ('metal_clank', 2, 0.4), ('siren_far', 1, 0.3)),
    (('pa_chime', 3, 0.4), ('drone_pass', 3, 0.4), ('siren_far', 1, 0.3)),
    (('toy_jingle', 3, 0.4), ('metal_clank', 3, 0.4), ('pa_chime', 1, 0.3), ('drone_pass', 1, 0.3)),
)
# after the power is back: no sirens, no barking - bells and a calmer town
HOPE_SHOTS = (
    (('church_bell', 3, 0.3), ('dog_far', 1, 0.3), ('drone_pass', 1, 0.25)),
    (('church_bell', 2, 0.3), ('crowd_cheer', 2, 0.18), ('toy_jingle', 1, 0.25)),
    (('church_bell', 2, 0.3), ('gull', 3, 0.45), ('foghorn', 2, 0.4)),
    (('church_bell', 2, 0.28), ('pa_chime', 3, 0.35)),
    (('church_bell', 3, 0.3), ('toy_jingle', 2, 0.3)),
)
GAP = (7.0, 19.0)  # dichter, aber weiterhin ruhig; Kampf pausiert One-Shots


class Soundscape:
    def __init__(self, game):
        self.game = game
        self.rng = random.Random(0x51CE)
        self.stopped = False
        self.reset()

    # ------------------------------------------------------------------ per floor
    def reset(self):
        """Per-floor state (called from Game.load_floor)."""
        try:
            self.power = False
            self.queue = []                 # delayed one-shots: [t, name, volume, pan]
            self.next_shot = self.rng.uniform(6.0, 12.0)
            self.last_shot = None
            self.scan_t = 0.0
            self.emit = None                # {loop: [props]} of this floor, built lazily
            self.emit_src = None
            self.pos_vol = {k: 0.0 for k in EMITTERS}
            self.indoor = 0.0
        except Exception:
            pass

    def stop(self):
        """Fade out everything this class drives (menus, campfire, game over, victory)."""
        try:
            self.stopped = True
            self.queue = []
            self.scan_t = 0.0
            if audio is not None:
                for name in OWNED:
                    audio.ambience(name, 0)
        except Exception:
            pass

    # ------------------------------------------------------------------ per frame
    def update(self, dt):
        try:
            self._update(dt)
        except Exception:
            pass

    def _listeners(self):
        ps = getattr(self.game, 'players', None) or []
        up = [p for p in ps if not getattr(p, 'downed', False)]
        return up or list(ps)

    def _update(self, dt):
        g = self.game
        if audio is None or not hasattr(audio, 'ambience'):
            return
        dt = max(0.0, min(0.25, float(dt)))
        self.stopped = False
        ears = self._listeners()
        if not ears:
            return
        # --- indoors? (share of the players standing in a room)
        world = getattr(g, 'world', None)
        inside = 0.0
        if world is not None:
            inside = sum(1.0 for p in ears if world.room_px(p.x, p.y) is not None) / len(ears)
        self.indoor = inside
        power = bool(getattr(g, 'power_on', False))
        # --- district bed: audio glides the volumes, so setting targets cross-fades
        district = int(getattr(g, 'district', 0))
        duck = (1.0 - (1.0 - INDOOR_DUCK) * inside) * (0.52 if getattr(g,'combat_t',0)>0 else 1.0)  # combat ducking: SFX/music own the foreground
        for i, name in enumerate(BEDS):
            mood = getattr(g, 'atmo_values', {}) or {}
            bed_k = 0.88 + 0.30 * float(mood.get('quiet', 0.3)) - 0.16 * float(mood.get('tension', 0.0)) + 0.08 * float(mood.get('wet', 0.0))
            audio.ambience(name, BED_VOL[i] * duck * bed_k * (HOPE_BED if power else 1.0) if i == district else 0.0)
        audio.ambience('amb_indoor', INDOOR_VOL * inside)
        # --- positional loops
        self.scan_t -= dt
        if self.scan_t <= 0.0:
            self.scan_t = SCAN_EVERY
            self._scan(g, ears, power)
        # --- hope: the power comes back
        if power and not self.power:
            self.queue.append([0.5, 'crowd_cheer', 0.6, self.rng.uniform(-0.3, 0.3)])
            self.queue.append([2.4, 'church_bell', 0.55, self.rng.uniform(-0.4, 0.4)])
            self.next_shot = max(self.next_shot, 14.0)
        self.power = power
        if self.queue:
            for q in self.queue:
                q[0] -= dt
            for q in [q for q in self.queue if q[0] <= 0.0]:
                audio.play(q[1], q[2], q[3])
            self.queue = [q for q in self.queue if q[0] > 0.0]
        # --- sparse one-shots, only while it is calm
        boss = getattr(g, 'boss', None)
        fighting = getattr(g, 'combat_t', 0.0) > 0 or bool(boss and boss.aggro and not boss.dead)
        if fighting:
            self.next_shot = max(self.next_shot, 5.0)
            return
        self.next_shot -= dt
        if self.next_shot <= 0.0:
            mood = getattr(g, 'atmo_values', {}) or {}
            gap_k = 1.35 - 0.45 * float(mood.get('hope', 0.45)) + 0.55 * float(mood.get('quiet', 0.0))
            self.next_shot = self.rng.uniform(GAP[0] * gap_k, GAP[1] * gap_k)
            self._shot(g, district, power, inside)

    def _scan(self, g, ears, power):
        props = getattr(g, 'props', None)
        if self.emit is None or self.emit_src is not props:
            self.emit_src = props
            kinds = {k: loop for loop, (ks, _v) in EMITTERS.items() for k in ks}
            self.emit = {loop: [] for loop in EMITTERS}
            for p in props or ():
                loop = kinds.get(p.kind)
                if loop is not None:
                    self.emit[loop].append(p)
        best = {loop: HEAR for loop in EMITTERS}
        for loop, lst in self.emit.items():
            b = HEAR
            for p in lst:
                if p.dead:
                    continue
                for e in ears:
                    dx = abs(p.x - e.x)
                    if dx >= b:
                        continue
                    d = math.hypot(dx, p.y - e.y)
                    if d < b:
                        b = d
            best[loop] = b
        for z in getattr(g, 'zones', None) or ():
            if len(z) > 5 and z[5] == 'fire':
                for e in ears:
                    d = max(0.0, math.hypot(z[0] - e.x, z[1] - e.y) - z[2] * 0.6)
                    if d < best['amb_fire']:
                        best['amb_fire'] = d
        for loop, (_ks, vol) in EMITTERS.items():
            k = max(0.0, 1.0 - best[loop] / HEAR)
            v = vol * k ** 1.5
            if loop == 'amb_neon' and power:
                v = min(1.0, v * 1.2)       # the signs hum at full strength once the grid is back
            self.pos_vol[loop] = v
            audio.ambience(loop, v)

    def _shot(self, g, district, power, inside):
        table = (HOPE_SHOTS if power else ONESHOTS)[max(0, min(len(ONESHOTS) - 1, district))]
        pool = [s for s in table if s[0] != self.last_shot] or list(table)
        try:
            wind = float(g.weather.cur.get('wind', 0.0))
        except Exception:
            wind = 0.0
        if wind > 0.55 and self.last_shot != 'wind_gust':
            pool = pool + [('wind_gust', 4, 0.3 + 0.3 * min(1.0, wind))]
        r = self.rng.uniform(0.0, sum(s[1] for s in pool))
        pick = pool[-1]
        for s in pool:
            r -= s[1]
            if r <= 0.0:
                pick = s
                break
        self.last_shot = pick[0]
        vol = pick[2] * self.rng.uniform(0.7, 1.0) * (1.0 - 0.45 * inside)
        audio.play(pick[0], vol, self.rng.uniform(-0.9, 0.9))
