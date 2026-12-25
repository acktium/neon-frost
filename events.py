"""NEON FROST - area C: a living world. Event director (vehicles, incidents), wanted stars, services in bars/clinic/
gun shop, lab-tank zombies, weather gameplay. Hooked into Game through attach(game); everything is guarded."""
import math, random
import pygame
import const as C
import data as D
try:
    import events_gangs as EG
except Exception as _e:          # the world works without gangs
    EG = None
    print('events: gangs off', repr(_e))

T = C.TILE
TAU = math.tau
# --- calm pass (players' wish 21:15: "weniger hektisch"): every pacing number of the living world in one place
MAX_ZOMBIES = 6               # clone zombies alive at once
MAX_INFECTIONS = 5            # bitten bodies that rise again, per floor
TANK_HATCH = 3.0              # s between a cracked tank and the clone climbing out (the warning)
TANK_CHAIN = (1, 300, 5.0)    # a broken tank cracks at most N neighbours within px, after s
ALARM_CRACKS_TANK = False     # a house alarm no longer opens tanks: an outbreak is something the brothers trigger
INCIDENT_FIRST = (60, 90)     # s until the first live incident of a floor
INCIDENT_EVERY = (100, 160)   # s between two incidents (only ever ONE at a time)
QUIET_AFTER_FIGHT = 25.0      # nothing new starts while fighting or this long after
MAX_EVENT_COPS = 6            # event-spawned cops / SEK alive at once (patrol 2 / two cars 3 / SEK van 4 + roadblock 2)
MAX_LAW = 8                   # all police alive on the floor before another patrol is sent
PATROL_WARN = 8.0             # siren + toast this long before the patrol car arrives
PATROL_RUN = 5.0              # the car itself needs about this long for its last 700 px
PATROL_FIRST = (4, 8)         # + PATROL_WARN = first patrol 12-16 s after the crime
PATROL_EVERY = (75, 110)      # s between patrols while wanted
STAR_HEAT = (1.0, 5.0, 10.0)  # heat for 1 / 2 / 3 stars; one stray hit = 0.5 (a warning), a kill = 2, a dead cop = +1
VEH_SPEED, VEH_SPEED_OUT, VEH_ACCEL = 170, 150, 140      # px/s - the brothers walk 210-265
LANE_REACH = 560              # a patrol car only comes when a street lane is this close to the brothers; otherwise on foot
COLUMN_GAP = 132              # px between two vehicles of a police convoy
LEAVE_TIMEOUT = 30.0          # s the car waits for its crew after the manhunt ended
STRIKE_EVERY = (12.0, 18.0)   # s between lightning strikes in a thunderstorm
STRIKE_WARN = 2.0             # s the ring is on the ground before the bolt
SERVICE = ('barkeeper', 'dj', 'fixer', 'merc', 'streetdoc', 'dealer', 'drunk_santa', 'bouncer', 'armorer')
# --- money that matters (round 3): (base, per floor) credits. Income in play: ~240 on floor 1, ~400 on 3-5, ~550 on 7-10.
PRICE = dict(wine=(30, 6), heal=(40, 10), ammo=(25, 6), plates=(90, 20), gun2=(160, 40), gun3=(380, 60), implant=(600, 70),
             merc=(200, 40), info=(50, 12), keycard=(70, 14), guard=(100, 20), cop=(60, 15), chip=(600, 80), bless=(100, 20))
SLOT_STAKE, SLOT_PLAYS = 25, 8      # gambling machine: stake and plays per floor
SLOT_TABLE = ((0.48, 0, 'Niete'), (0.27, 1, 'Einsatz zurück'), (0.18, 2, 'Doppelt!'), (0.06, 4, 'VIERFACH!'), (0.01, 10, 'JACKPOT x10!'))
PLATES_SHIELD, PLATES_CAP = 60, 120
_cache = {}


def _txt(s, size=12, col=(255, 255, 255)):
    import game as GM
    return GM.text_surf(s, size, col)


# ---------------------------------------------------------------------------------------------- vehicle art
def _vehicle(kind):
    """top-down pixel vehicle heading right; returns {dir: surface}"""
    if kind in _cache:
        return _cache[kind]
    L, Wd = (112, 46) if kind in ('fire', 'van') else (96, 44)
    body, stripe, roof = {'police': ((38, 52, 120), (236, 238, 246), (28, 38, 92)),
                          'ambulance': ((236, 236, 240), (230, 60, 50), (210, 212, 220)),
                          'fire': ((200, 40, 36), (250, 220, 70), (150, 28, 28)),
                          'van': ((26, 30, 44), (90, 150, 255), (16, 18, 28))}[kind]
    s = pygame.Surface((L, Wd), pygame.SRCALPHA)
    pygame.draw.rect(s, (16, 14, 24), (0, 0, L, Wd), 0, 9)
    pygame.draw.rect(s, body, (2, 2, L - 4, Wd - 4), 0, 8)
    pygame.draw.rect(s, stripe, (8, 5, L - 30, 4))
    pygame.draw.rect(s, stripe, (8, Wd - 9, L - 30, 4))
    for wx in (14, L - 30):                                   # wheels peeking out
        pygame.draw.rect(s, (12, 12, 16), (wx, 0, 16, 3))
        pygame.draw.rect(s, (12, 12, 16), (wx, Wd - 3, 16, 3))
    pygame.draw.rect(s, roof, (16, 10, L - 46, Wd - 20), 0, 4)
    pygame.draw.rect(s, (70, 120, 160), (L - 30, 8, 10, Wd - 16), 0, 3)       # windshield
    pygame.draw.rect(s, (150, 210, 240), (L - 28, 10, 3, Wd - 20))
    pygame.draw.rect(s, (40, 70, 100), (10, 10, 5, Wd - 20), 0, 2)            # rear window
    pygame.draw.rect(s, (255, 240, 190), (L - 5, 6, 3, 7))
    pygame.draw.rect(s, (255, 240, 190), (L - 5, Wd - 13, 3, 7))
    pygame.draw.rect(s, (200, 30, 30), (2, 6, 2, 7))
    pygame.draw.rect(s, (200, 30, 30), (2, Wd - 13, 2, 7))
    if kind == 'ambulance':
        pygame.draw.rect(s, (230, 60, 50), (34, 19, 16, 6))
        pygame.draw.rect(s, (230, 60, 50), (39, 14, 6, 16))
    elif kind == 'fire':
        for i in range(6):                                   # ladder on the roof
            pygame.draw.rect(s, (190, 194, 204), (20 + i * 9, 16, 2, 14))
        pygame.draw.rect(s, (190, 194, 204), (18, 15, 58, 2))
        pygame.draw.rect(s, (190, 194, 204), (18, 29, 58, 2))
    elif kind == 'van':
        pygame.draw.rect(s, (60, 70, 96), (22, 14, 46, Wd - 28), 0, 3)       # roof hatch
        for i in range(3):
            pygame.draw.rect(s, (200, 220, 255), (28 + i * 13, 20, 8, 6))
    else:
        pygame.draw.rect(s, (236, 238, 246), (30, 18, 22, 8), 0, 2)
    pygame.draw.rect(s, (30, 30, 40), (L - 48, 14, 6, Wd - 28))               # light bar
    out = {(1, 0): s, (-1, 0): pygame.transform.flip(s, True, False),
           (0, 1): pygame.transform.rotate(s, -90), (0, -1): pygame.transform.rotate(s, 90)}
    _cache[kind] = out
    return out


def _star(filled):
    k = ('star', filled)
    if k not in _cache:
        s = pygame.Surface((16, 16), pygame.SRCALPHA)
        pts = []
        for i in range(10):
            r = 7.5 if i % 2 == 0 else 3.2
            a = -math.pi / 2 + i * math.pi / 5
            pts.append((8 + math.cos(a) * r, 8 + math.sin(a) * r))
        pygame.draw.polygon(s, (255, 210, 60) if filled else (70, 60, 40), pts)
        pygame.draw.polygon(s, (255, 240, 160) if filled else (110, 100, 70), pts, 1)
        _cache[k] = s
    return _cache[k]


class Events:
    def __init__(self, g):
        self.g = g
        self.stars = 0
        self.heat = 0.0
        self.gangs = None
        if EG is not None:
            try:
                self.gangs = EG.Gangs(self)
            except Exception as e:
                print('events: gangs off', repr(e))
        self.reset()

    # ------------------------------------------------------------------------------------------ per floor
    def reset(self):
        self.vehicles = []
        self.incidents = []          # dicts with 'type', 't'
        self.next_ev = random.uniform(*INCIDENT_FIRST)
        self.next_cops = 0.0
        self.cop_warn = 0.0          # > 0: a patrol was announced and arrives when this runs out
        self.cop_sent = True
        self.reason = None           # [text, until g.time]: why the last star was given
        self.leave_toast = False
        self.turn_t = -99.0
        self.patrols = 0             # patrols that really arrived on this floor (tests)
        self.quiet_t = QUIET_AFTER_FIGHT     # s since the last fight / alarm
        self.warn_t = -99.0
        self.leavers = []            # event people who walk out of the story once nobody looks
        self.hatching = []           # [t, x, y] clones climbing out of a cracked tank
        self.amb = None
        self.crime_cd = {}
        self.bodies = []
        self.amb_cd = 30.0
        self.seen_dead = set()
        self.lanes = []
        self.tanks = []
        self.outbreak = False
        self.out_t = 0.0
        self.out_pos = None
        self.pending_tanks = []
        self.infections = 0
        self.strikes = []            # [x, y, t]
        self.strike_t = 8.0
        self.job = None
        self.near_tips = []
        self.dance = []              # (x, y, w, h) px
        self.shop_factor = 1.0
        self.last_shop_mult = 1.0
        self.sun_done = False
        self.alarm_prev = 0.0
        self.scan_t = 0.0
        self.drones = []
        self.gawkers = []
        self.stars = 0
        self.heat = 0.0
        self.labels = {}
        self.inc_count = 0           # incidents started on this floor
        self.signs = []              # (x, y, text, colour): neon signs over the people who sell something
        self.slot_left = SLOT_PLAYS
        self.blessed = 0             # 1 = the tree's blessing waits, 2 = used
        self.bm = []                 # the two black-market implants (buy one, the other is packed away)
        if self.gangs is not None:
            self.gangs.reset()

    def on_floor(self, g):
        self.reset()
        g.wanted_stars = 0
        self.boss_floor = g.floor in C.BOSS_FLOORS
        try:
            self.find_lanes()
            isin = getattr(g, 'is_indoor', None)        # floor 9: the lobby hall is paved like a street - no traffic under a roof
            if isin is not None and g.level.get('indoor_rects'):
                self.lanes = [l for l in self.lanes if not (isin((l[2] + l[3]) / 2, l[1]) if l[0] == 'h' else isin(l[1], (l[2] + l[3]) / 2))]
        except Exception as e:
            print('events: lanes failed', e)
        self.tanks = [p for p in g.props if p.kind == 'lab_tank']
        try:
            self.populate()
        except Exception as e:
            print('events: populate failed', repr(e))
        if self.gangs is not None:
            try:
                self.gangs.on_floor()
            except Exception as e:
                print('events: gangs floor failed', repr(e))

    def find_lanes(self):
        w = self.g.world
        S = C.T_STREET
        tl = w.tiles

        def runs(n_lines, n_cells, get):
            res, band = [], None
            for i in range(n_lines + 1):
                best = None
                if i < n_lines:
                    j = 0
                    while j < n_cells:
                        if get(i, j) == S:
                            j0 = j
                            while j < n_cells and get(i, j) == S:
                                j += 1
                            if j - j0 >= 14 and (best is None or j - j0 > best[1] - best[0]):
                                best = (j0, j)
                        else:
                            j += 1
                if best and band and min(best[1], band[3]) - max(best[0], band[2]) >= 12:
                    band = [band[0], i, max(best[0], band[2]), min(best[1], band[3])]
                else:
                    if band and band[1] - band[0] >= 1:
                        res.append(band)
                    band = [i, i, best[0], best[1]] if best else None
            return res
        for b in runs(w.h, w.w, lambda i, j: tl[i][j]):
            self.lanes.append(('h', (b[0] + b[1] + 1) / 2 * T, b[2] * T, b[3] * T))
        for b in runs(w.w, w.h, lambda i, j: tl[j][i]):
            self.lanes.append(('v', (b[0] + b[1] + 1) / 2 * T, b[2] * T, b[3] * T))

    # ------------------------------------------------------------------------------------------ helpers
    def spawn(self, kind, x, y, beh='idle', **attrs):
        from actors import NPC
        g = self.g
        n = NPC(g, {'kind': kind, 'x': x / T, 'y': y / T, 'behavior': beh})
        n.x, n.y = g.world.free_spot_near(x, y, n.r * 0.75)
        n.home = (n.x, n.y)
        n.room = None
        for k, v in attrs.items():
            setattr(n, k, v)
        g.npcs.append(n)
        return n

    def room_spot(self, r, tries=30):
        w = self.g.world
        x, y, rw, rh = r['rect']
        for _ in range(tries):
            tx, ty = random.randrange(x, x + rw), random.randrange(y, y + rh)
            if w.walk_ai(tx, ty) and w.tile(tx, ty) not in (C.T_DOOR, C.T_DOOR_LOCKED, C.T_DOOR_OPEN):
                return tx * T + T / 2, ty * T + T / 2
        return None

    def out_spot(self, rmin, rmax, tiles=(C.T_SIDEWALK, C.T_STREET), around=None):
        g = self.g
        w = g.world
        for _ in range(40):
            p = around or random.choice(g.players)
            px, py = (p.x, p.y) if hasattr(p, 'x') else p
            a, d = random.random() * TAU, random.uniform(rmin, rmax)
            x, y = px + math.cos(a) * d, py + math.sin(a) * d
            tx, ty = int(x // T), int(y // T)
            if w.tile(tx, ty) in tiles and not w.blocked(tx, ty) and not any(math.hypot(q.x - x, q.y - y) < rmin * 0.8 for q in g.players):
                return tx * T + T / 2, ty * T + T / 2
        return None

    def cost(self, base, per):
        return int((base + per * self.g.floor) * self.shop_factor * self.g.weather.shop_mult / 5) * 5

    def pay(self, p, amount):
        g = self.g
        if g.credits < amount:
            g.sfx('deny', p.x, p.y)
            g.float_text(p.x, p.y - 60, 'Zu teuer!', (255, 120, 120))
            return False
        g.credits -= amount
        g.sfx('buy', p.x, p.y)
        return True

    def say(self, n, text, t=3.2):
        n.bark = [text, t]

    def compass(self, p, x, y):
        dx, dy = x - p.x, y - p.y
        ns = 'Norden' if dy < 0 else 'Süden'
        ew = 'Westen' if dx < 0 else 'Osten'
        if abs(dx) > 2.2 * abs(dy):
            return 'im ' + ew
        if abs(dy) > 2.2 * abs(dx):
            return 'im ' + ns
        return 'im ' + ns[:-2] + ew[0].lower() + ew[1:]

    # ------------------------------------------------------------------------------------------ population
    def populate(self):
        g = self.g
        if self.boss_floor:
            return
        rooms = g.level.get('rooms', [])
        sx, sy = g.players[0].x, g.players[0].y
        bars = [r for r in rooms if r['kind'] == 'bar' and not r.get('restricted')]
        homes = [r for r in rooms if r['kind'] == 'home' and not r.get('restricted') and r['rect'][2] * r['rect'][3] >= 12]
        homes.sort(key=lambda r: -math.hypot(r['rect'][0] * T - sx, r['rect'][1] * T - sy))
        fixer_done = merc_done = False
        for bi, r in enumerate(bars):
            r['place'] = 'club' if bi % 2 else 'bar'
            rid = r['id']
            counters = [p for p in g.props if p.kind == 'bar_counter' and p.room == rid]
            pos = (counters[len(counters) // 2].x, counters[len(counters) // 2].y - T) if counters else self.room_spot(r)
            if pos:
                self.spawn('barkeeper', pos[0], pos[1])
            for kind in ('dj', 'bouncer'):
                pos = self.room_spot(r)
                if pos:
                    n = self.spawn(kind, pos[0], pos[1])
                    if kind == 'dj':
                        self.dance.append((n.x - T * 1.5, n.y + T * 0.5, T * 3, T * 2, rid))
            for i in range(random.randint(2, 3)):
                pos = self.room_spot(r)
                if pos:
                    self.spawn('civilian', pos[0], pos[1], 'wander' if i else 'idle', role='guest' if i else 'informant')
            if not fixer_done:
                pos = self.room_spot(r)
                if pos:
                    self.spawn('fixer', pos[0], pos[1])
                    fixer_done = True
            elif not merc_done:
                pos = self.room_spot(r)
                if pos:
                    self.spawn('merc', pos[0], pos[1])
                    merc_done = True
            x, y, rw, rh = r['rect']
            self.near_tips.append(((x + rw / 2) * T, (y + rh / 2) * T, 'Eine Bar: Drinks, Gerüchte, Aufträge - Reden lohnt sich.'))
        spots = []
        for r in homes[:2]:
            spots.append((self.room_spot(r), r))
        while len(spots) < 2:
            spots.append((self.out_spot(250, 700, (C.T_SIDEWALK,)), None))
        if not fixer_done:
            pos = self.out_spot(200, 500, (C.T_SIDEWALK,))
            if pos:
                self.spawn('fixer', pos[0], pos[1])
        if not merc_done and g.floor >= 2:
            pos = self.out_spot(250, 600, (C.T_SIDEWALK,))
            if pos:
                self.spawn('merc', pos[0], pos[1])
        # street doc: heals, sells ONE clone chip per run, and has two black-market implants (very expensive, one per floor)
        pos, r = spots[0]
        if pos:
            if r is not None:
                r['place'] = 'clinic'
            n = self.spawn('streetdoc', pos[0], pos[1])
            mods = random.sample(list(D.MODS), 2)
            for i, m in enumerate(mods):
                x, y = g.world.free_spot_near(n.x - 40 + i * 80, n.y + 34, 8)
                pk = g.add_pickup('mod', x, y, price=self.price('implant'), mod=m)
                pk['bm'] = True
                self.bm.append(pk)
            self.signs.append((n.x, n.y, '+ DOC', (110, 255, 170)))
            self.near_tips.append((n.x, n.y, 'Straßendoc: heilt, Klon-Chip, Schwarzmarkt-Implantate (eins pro Ebene).'))
        # weapons dealer: three guns (one of them tier 3) for real money, ammo; the armourer next to him sells plates
        pos, r = spots[1]
        if pos:
            if r is not None:
                r['place'] = 'Waffenhändler'
            n = self.spawn('dealer', pos[0], pos[1])
            guns = [k for k, w in D.WEAPONS.items() if not w['melee']]
            t2 = [k for k in guns if D.WEAPONS[k]['tier'] == 2]
            t3 = [k for k in guns if D.WEAPONS[k]['tier'] >= 3]
            offer = random.sample(t2, min(2, len(t2))) + (random.sample(t3, 1) if t3 else [])
            for i, k in enumerate(offer):
                x, y = g.world.free_spot_near(n.x - 66 + i * 66, n.y + 34, 8)
                g.add_pickup(k, x, y, price=self.price('gun3' if D.WEAPONS[k]['tier'] >= 3 else 'gun2'))
            self.signs.append((n.x, n.y, 'WAFFEN', (255, 200, 80)))
            self.near_tips.append((n.x, n.y, 'Waffenhändler: drei Waffen, Munition - daneben Panzerplatten.'))
            if 'armorer' in D.NPCS:
                ap = self.room_spot(r) if r is not None else self.out_spot(60, 160, (C.T_SIDEWALK, C.T_SNOW), around=(n.x, n.y))
                if ap:
                    m = self.spawn('armorer', ap[0], ap[1])
                    self.signs.append((m.x, m.y, 'RÜSTUNG', (150, 200, 255)))
        # gambling machine in the club (or the only bar)
        for club in sorted(bars, key=lambda r: r.get('place') != 'club'):      # the club first, else any bar with room for it
            try:
                if self.add_slot(club) is not None:
                    break
            except Exception as e:
                print('events: slot machine failed', repr(e))
        if g.tree is not None:
            self.signs.append((g.tree.x, g.tree.y - 60, 'SPENDENBOX', (255, 214, 120)))

    def price(self, key):
        b, per = PRICE[key]
        if key == 'chip':
            b = getattr(D, 'CHIP_PRICE', b)
        return self.cost(b, per)

    def add_slot(self, r):
        import game as GM
        g = self.g
        w = g.world
        x0, y0, rw, rh = r['rect']
        doors = (C.T_DOOR, C.T_DOOR_LOCKED, C.T_DOOR_OPEN)
        for _ in range(90):
            tx, ty = random.randrange(x0, x0 + rw), random.randrange(y0, y0 + rh)
            if not w.walk_ai(tx, ty) or w.blocked(tx, ty) or w.tile(tx, ty) in doors:
                continue
            nb = [(tx + i, ty + j) for i in (-1, 0, 1) for j in (-1, 0, 1) if i or j]
            free = sum(1 for c in nb if w.walk_ai(*c) and not w.blocked(*c))
            wall = any(w.solid(tx + i, ty + j) for i, j in ((0, -1), (1, 0), (-1, 0), (0, 1)))
            if any(w.tile(*c) in doors for c in nb) or not ((wall and free >= 4 and _ < 40) or free == 8 or (_ >= 40 and free >= 5)):
                continue                         # against a wall or free-standing, never in a doorway or a corridor
            if any(abs(n.x - (tx + 0.5) * T) < 40 and abs(n.y - (ty + 0.5) * T) < 40 for n in g.npcs):
                continue
            p = GM.Prop({'kind': 'vending', 'x': tx + 0.5, 'y': ty + 0.5, 'variant': 1, 'room': r.get('id')})
            p.ev_use = 'slot'
            g.props.append(p)
            w.block[ty][tx] += 1
            g.prop_at[(tx, ty)] = p
            p.cells.append((tx, ty))
            g.add_prop_light(p)
            self.signs.append((p.x, p.y - 34, 'GLÜCK', (255, 110, 220)))
            return p
        return None

    # ------------------------------------------------------------------------------------------ things that are not people
    def prop_label(self, pr, p):
        """(label, hold seconds) for props the events own, else None"""
        if getattr(pr, 'ev_use', None) == 'slot':
            if self.slot_left <= 0:
                return ('Glücksautomat: für heute leer', -1)
            return ('Glücksautomat (%d Cr) - noch %d Spiele' % (SLOT_STAKE, self.slot_left), 0)
        if pr.kind == 'xmas_tree' and pr.used and not self.blessed and not self.boss_floor:
            return ('Spendenbox (%d Cr): Weihnachtssegen für diese Ebene' % self.price('bless'), 0)
        return None

    def prop_interact(self, pr, p):
        g = self.g
        if getattr(pr, 'ev_use', None) == 'slot':
            if self.slot_left > 0 and self.pay(p, SLOT_STAKE):
                self.slot_left -= 1
                r, acc = random.random(), 0.0
                mult, word = 0, 'Niete'
                for ch, m, wd in SLOT_TABLE:
                    acc += ch
                    if r < acc:
                        mult, word = m, wd
                        break
                win = SLOT_STAKE * mult
                if win:
                    g.credits += win
                    g.sfx('credits' if mult < 4 else 'jingle', pr.x, pr.y, 0.7)
                    g.puff(pr.x, pr.base - 40, (255, 220, 120), 6 + 4 * mult, glow=True, up=True)
                g.float_text(pr.x, pr.base - 70, '%s%s' % (word, ' +%d' % win if win else ''), (255, 220, 120) if win else (170, 170, 190), 13)
                if mult >= 10:
                    g.toast('JACKPOT am Glücksautomaten: %d Credits!' % win, (255, 220, 120))
            return True
        if pr.kind == 'xmas_tree' and pr.used and not self.blessed and not self.boss_floor:
            if self.pay(p, self.price('bless')):
                self.blessed = 1
                g.sfx('jingle', None, None, 0.8)
                g.puff(pr.x, pr.base - 60, (255, 230, 150), 24, glow=True, up=True, speed=120, life=1.0)
                g.toast('Weihnachtssegen: ein gefallener Bruder steht einmal von selbst auf.', (255, 220, 140))
            return True
        return False

    # ------------------------------------------------------------------------------------------ talking / buying
    def npc_label(self, n, p, lab):
        g = self.g
        k = n.kind
        role = getattr(n, 'role', None)
        if k in ('cop', 'swat') and g.wanted > 0 and self.stars > 0:
            return 'Bestechen (%d Cr): Fahndung löschen' % self.cop_price()
        if n.state != 'calm':
            return lab
        if self.gangs is not None and getattr(n, 'gang', None) is not None:
            return self.gangs.label(n, p) or lab
        if k in ('guard', 'heavy') and n.faction == 'corp' and not n.hostile_to_players(g) and not n.target_mark:
            return 'Bestechen (%d Cr): Türen auf, Augen zu' % self.price('guard')
        if k == 'barkeeper':
            return 'Glühwein-Spezial (%d Cr): heilt, +Schaden' % self.price('wine')
        if role == 'informant':
            if not getattr(n, 'told', False):
                return 'Info kaufen (%d Cr)' % self.price('info')
            return 'Schlüsselkarte kaufen (%d Cr)' % self.price('keycard')
        if k == 'fixer':
            if self.job is None:
                return 'Auftrag anhören'
            return 'Auftrag: %d/%d Gang-Mitglieder' % (min(self.job['n'], self.job['need']), self.job['need']) if not self.job['paid'] else 'Reden'
        if k == 'merc':
            return 'Anheuern (%d Cr): kämpft diese Ebene für euch' % self.price('merc')
        if k == 'streetdoc':
            if any(q.hp < q.maxhp - 1 and not q.downed for q in g.players):
                return 'Zusammenflicken (%d Cr): beide voll heilen' % self.price('heal')
            if self.chip_ok():
                return 'Klon-Chip (%d Cr) - nur einer pro Lauf' % self.price('chip')
            return 'Reden'
        if k == 'dealer':
            return 'Munition auffüllen (%d Cr)' % self.price('ammo')
        if k == 'armorer':
            return 'Panzerplatten (%d Cr): +%d Schild' % (self.price('plates'), PLATES_SHIELD)
        if k == 'drunk_santa':
            return 'Reden' if getattr(n, 'told', False) else 'Dem Weihnachtsmann aufhelfen'
        if role == 'singer':
            return 'Zuhören und 10 Cr spenden'
        if k in ('dj', 'bouncer', 'dealer', 'sani', 'fireman') or role == 'guest':
            return 'Reden'
        return lab

    def npc_interact(self, n, p):
        g = self.g
        k = n.kind
        role = getattr(n, 'role', None)
        if k in ('cop', 'swat') and g.wanted > 0 and self.stars > 0:
            if self.pay(p, self.cop_price()):
                self.clear_wanted('Der Beamte steckt die Credits ein. Fahndung gelöscht.')
                self.say(n, 'Ich hab nichts gesehen. Frohes Fest.')
            return True
        if n.state != 'calm':
            return False
        if self.gangs is not None and getattr(n, 'gang', None) is not None:
            return self.gangs.interact(n, p)
        if k in ('guard', 'heavy') and n.faction == 'corp' and not n.hostile_to_players(g) and not n.target_mark:
            if self.pay(p, self.price('guard')):
                cnt = g.unlock_doors(n.x, n.y, 420)
                n.faction = 'civil'
                n.behavior = 'idle'
                self.say(n, 'Ich mach mal Pause. Lange Pause.')
                g.toast('Wache bestochen: %d Türen offen, er sieht weg.' % cnt, (120, 255, 200))
            return True
        if k == 'barkeeper':
            if self.pay(p, self.price('wine')):
                p.hp = min(p.maxhp, p.hp + 25)
                p.buff_wine = max(p.buff_wine, 30.0)
                g.float_text(p.x, p.y - 60, 'Prost! +25', (255, 200, 120))
                tips = [t for t in self.near_tips if 'Bar' not in t[2]]
                if tips and not getattr(n, 'told', False):
                    n.told = True
                    t = random.choice(tips)
                    what = 'Der Doc' if 'doc' in t[2] else 'Der Waffenhändler'
                    g.toast('Barkeeper: "%s sitzt %s von hier."' % (what, self.compass(p, t[0], t[1])), (255, 210, 150))
                else:
                    tip = self.gangs.tip(p) if self.gangs is not None else None
                    if tip and not getattr(n, 'told_g', False):
                        n.told_g = True
                        g.toast('Barkeeper: "%s"' % tip, (255, 210, 150))
                    else:
                        n.say('barkeeper', 1, True)
            return True
        if role == 'informant':
            if not getattr(n, 'told', False):
                if self.pay(p, self.price('info')):
                    n.told = True
                    g.secret_shown = True
                    msg = 'Info: Geheimraum auf der Karte markiert (M).'
                    tgt = next((q for q in g.npcs if q.target_mark and not q.dead and not q.boss), None)
                    if tgt is not None:
                        msg += ' Euer Ziel "%s" steckt %s.' % (tgt.name.replace('Ziel: ', ''), self.compass(p, tgt.x, tgt.y))
                        tgt.alert_mark = 0.0
                    g.toast(msg, (120, 255, 200))
                    self.say(n, 'Von mir habt ihr das nicht.')
            elif self.pay(p, self.price('keycard')):
                p.add_item('keycard')
                g.float_text(p.x, p.y - 60, '+ Schlüsselkarte', (220, 255, 220))
                self.say(n, 'Frag nicht, woher.')
            return True
        if k == 'fixer':
            if self.job is None:
                need = 4 + g.floor // 2
                self.job = {'need': need, 'n': 0, 'paid': False, 'reward': 90 + 35 * g.floor}
                self.say(n, 'Die Gang nervt. Räumt %d von denen weg.' % need, 4.0)
                g.toast('Nebenauftrag: %d Gang-Mitglieder ausschalten - %d Credits.' % (need, self.job['reward']), (255, 220, 120))
            else:
                n.say('fixer', 1, True)
                tip = self.gangs.tip(p) if self.gangs is not None else None
                if tip and not getattr(n, 'told', False):
                    n.told = True
                    g.toast('Fixerin: "%s"' % tip, (255, 210, 150))
            g.sfx('speech_blip', n.x, n.y, 0.5)
            return True
        if k == 'merc':
            if self.pay(p, self.price('merc')):
                n.faction = 'ally'
                n.follow = p
                n.maxhp = n.hp = n.maxhp + 20 * g.floor
                self.say(n, 'Deal. Wer ist dran?')
                g.toast('Die Söldnerin kämpft auf dieser Ebene für euch.', (120, 255, 160))
            return True
        if k == 'streetdoc':
            hurt = any(q.hp < q.maxhp - 1 and not q.downed for q in g.players)
            if not hurt:
                if self.chip_ok():
                    if g.buy_chip(self.price('chip')):
                        self.say(n, 'Frisch geklont. Nicht fallen lassen.')
                else:
                    self.say(n, 'Ihr seid gesund. Die Implantate da sind aber schick.')
            elif self.pay(p, self.price('heal')):
                for q in g.players:
                    if not q.downed:
                        q.hp = q.maxhp
                        g.puff(q.x, q.y - 20, (120, 255, 190), 10, glow=True, up=True)
                n.say('streetdoc', 1, True)
            return True
        if k == 'dealer':
            pr_ = self.price('ammo')
            if g.credits < pr_:
                self.pay(p, pr_)
            elif g.give_ammo(p):
                self.pay(p, pr_)
                n.say('dealer', 1, True)
            else:
                self.say(n, 'Du bist voll bis oben. Schau dir lieber die Ware an.')
            return True
        if k == 'armorer':
            if p.shield >= PLATES_CAP - 5:
                self.say(n, 'Mehr Platten und du kippst um.')
            elif self.pay(p, self.price('plates')):
                p.shield = min(PLATES_CAP, p.shield + PLATES_SHIELD)
                g.float_text(p.x, p.y - 60, 'Panzerplatten +%d' % PLATES_SHIELD, (150, 200, 255))
                g.puff(p.x, p.y - 20, (150, 200, 255), 8, glow=True)
                n.say('armorer', 1, True)
            return True
        if k == 'drunk_santa':
            if not getattr(n, 'told', False):
                n.told = True
                self.say(n, 'Hohoho ... hier, für euch. Hick.', 4.0)
                g.add_pickup(random.choice(['gluehwein', 'cookie', 'medkit', 'shield', 'stim']), n.x + 20, n.y + 24)
                g.drop_credits(n.x - 16, n.y + 24, 20 + 6 * g.floor)
                g.sfx('jingle', n.x, n.y, 0.6)
            else:
                n.say('drunk_santa', 1, True)
            return True
        if role == 'singer':
            if g.credits >= 10:
                g.credits -= 10
                for q in g.players:
                    q.hp = min(q.maxhp, q.hp + 12)
                n.say('singer', 1, True)
                g.sfx('jingle', n.x, n.y, 0.5)
                g.float_text(p.x, p.y - 60, 'Warm ums Herz: +12', (255, 220, 140))
            else:
                g.sfx('deny', p.x, p.y)
            return True
        grp = k if (k in D.BARKS and k not in ('hobo', 'hostage', 'reindeer')) else ('guest' if role == 'guest' else None)
        if grp:
            n.bark = None
            n.say(grp, 1, True)
            g.sfx('speech_blip', n.x, n.y, 0.5)
            return True
        return False

    # ------------------------------------------------------------------------------------------ wanted
    def on_crime(self, victim):
        g = self.g
        key = id(victim) if victim is not None else 0
        dead = victim is not None and victim.dead
        if not dead and g.time - self.crime_cd.get(key, -9) < 4.0:
            if self.stars > 0:
                g.wanted = max(g.wanted, 45.0)
            return
        self.crime_cd[key] = g.time
        pts = 2.0 if dead else 1.0 if victim is None else 0.3      # stray hit 0.3 (four in a row = a star), theft 1, kill 2
        if victim is not None and victim.faction == 'law':
            pts += 1.0
        self.heat += pts
        old = self.stars
        new = self.star_level()
        if old == 0 and new == 0:              # one accidental hit: a warning, no manhunt (a second one within 60 s is)
            fresh = g.time - self.warn_t > 20
            self.warn_t = g.time
            if fresh:
                g.toast('Vorsicht, Zeugen! Noch ein Treffer und die Polizei kommt.', (255, 190, 120))
            return
        self.stars = max(old, new)
        g.wanted = 45.0
        g.wanted_stars = self.stars
        if self.stars > old:                   # say WHY: the reason floats up at the scene and stays under the stars
            why = 'Diebstahl' if victim is None else ('Polizist ' if victim.faction == 'law' else 'Zivilist ') + ('getötet' if dead else 'getroffen')
            self.reason = [why, g.time + 7.0]
            src = victim if victim is not None else min(g.players, key=lambda q: q.downed)
            g.float_text(src.x, src.y - 74, '★ ' + why, (255, 214, 90), 13)
        if old == 0:
            g.toast('Verbrechen beobachtet - Fahndung!', (255, 120, 120))
            self.next_cops = random.uniform(*PATROL_FIRST)
            self.leavers = [n for n in self.leavers if n.faction != 'law']
            for n in g.npcs:                   # a patrol that was just leaving turns around
                if getattr(n, 'ev_leave', False) and not n.dead:
                    n.ev_leave = False
                    n.ev_goal = None
            for v in self.vehicles:
                if v.get('police') and v.get('leaving') is not None:
                    v['leaving'] = None
            self.leave_toast = False
        elif self.stars > old:
            g.toast('Fahndungsstufe %d - %s' % (self.stars, 'zwei Streifenwagen.' if self.stars == 2 else 'SEK und Straßensperre.'), (255, 120, 120))

    def cop_price(self):
        b, per = PRICE['cop']
        return self.cost(b * max(1, self.stars), per)

    def chip_ok(self):
        g = self.g
        try:
            return hasattr(g, 'buy_chip') and (g.can_buy_chip() if hasattr(g, 'can_buy_chip') else True)
        except Exception:
            return False

    def star_level(self):
        h = self.heat
        return 3 if h >= STAR_HEAT[2] else 2 if h >= STAR_HEAT[1] else 1 if h >= STAR_HEAT[0] else 0

    def event_cops(self):
        return sum(1 for n in self.g.npcs if not n.dead and getattr(n, 'ev_cop', False))

    def retire(self, n):
        """an event npc that is done: it stays while somebody looks or fights it and is gone afterwards"""
        if n is not None and not n.dead and n not in self.leavers:
            self.leavers.append(n)

    def clear_wanted(self, msg):
        g = self.g
        self.stars = 0
        self.heat = 0.0
        self.cop_warn = 0.0
        self.reason = None
        g.wanted = 0.0
        g.wanted_stars = 0
        g.toast(msg, (160, 220, 255))
        self.stand_down()

    def stand_down(self, only=None):
        """the police is done here: every patrol cop walks back to his car, gets in, and the car leaves (with a toast)"""
        g = self.g
        walkers = 0
        for n in g.npcs:
            if n.faction != 'law' or n.dead or (only is not None and n not in only):
                continue
            n.provoked = n.alerted = False
            if n.target is not None and n.target.is_player:
                n.target = None
                n.state = 'calm'
            if not getattr(n, 'ev_cop', False):
                continue
            if n.state == 'search':
                n.state = 'calm'
            n.path = None
            v = getattr(n, 'ev_car', None)
            if v is not None and not v['done'] and v['state'] == 'stopped':
                n.ev_leave = True
                n.ev_speed = 1.0
                side = 44 if n.y >= v['y'] else -44
                n.ev_goal = (v['x'] + (0 if v['o'] == 'h' else side), v['y'] + (side if v['o'] == 'h' else 0))
                walkers += 1
            else:                              # came on foot (or the car is gone): walks back to where he came from
                org = getattr(n, 'ev_origin', None)
                if org is not None:
                    n.ev_leave = True
                    n.ev_goal = org
                    walkers += 1
                self.retire(n)
        cars = 0
        for v in self.vehicles:
            if v.get('police') and v['state'] == 'stopped' and v.get('hold') and (only is None or any(n in only for n in v['crew'])):
                v['leaving'] = LEAVE_TIMEOUT
                cars += 1
        self.leave_toast = cars > 0
        if not cars and walkers:
            g.toast('Die Streife zieht ab.', (160, 220, 255))

    def update_wanted(self, dt):
        g = self.g
        if self.stars <= 0:
            if self.heat > 0 and g.time - self.warn_t > 60:
                self.heat = 0.0                    # a warning is forgotten after a quiet minute
            return
        if g.wanted <= 0:
            self.stars -= 1
            self.heat = (0.0, STAR_HEAT[0], STAR_HEAT[1])[self.stars]
            g.wanted_stars = self.stars
            if self.stars > 0:
                g.wanted = 30.0
            else:
                self.clear_wanted('Die Fahndung wurde eingestellt.')
            return
        if self.boss_floor or getattr(g, 'indoor', False):
            return
        if self.cop_warn > 0:                       # announced: the car is timed to pull up when the warning runs out
            self.cop_warn -= dt
            if not self.cop_sent and self.cop_warn <= PATROL_RUN:
                self.cop_sent = True
                try:
                    self.dispatch()
                except Exception as e:
                    print('events: dispatch failed', repr(e))
            return
        self.next_cops -= dt
        if self.next_cops <= 0:
            if self.event_cops() > MAX_EVENT_COPS - 2:
                self.next_cops = 15.0               # enough police on the brothers already: look again later
                return
            self.next_cops = random.uniform(*PATROL_EVERY)
            self.cop_warn = PATROL_WARN
            self.cop_sent = False
            near = any(self.lane_for(q.x, q.y) is not None for q in g.players if not q.downed)
            what = (('Streife', 'Zwei Streifenwagen', 'SEK-Kolonne mit Straßensperre') if near else
                    ('Fußstreife', 'Fußstreife (3 Mann)', 'SEK-Trupp zu Fuß'))[min(3, self.stars) - 1]
            g.toast('Fahndung: %s in %d s.' % (what, PATROL_WARN), (255, 150, 120))
            g.sfx('siren_far', None, None, 0.5)

    def lane_for(self, tx, ty, reach=LANE_REACH):
        best, bd = None, reach
        for l in self.lanes:
            o, c, a, b = l
            along, across = (tx, ty) if o == 'h' else (ty, tx)
            d = abs(across - c) + max(0, a - along, along - b)
            if d < bd:
                best, bd = l, d
        return best

    def dispatch(self):
        """the announced patrol sets off. 1 star: one car with 2 cops. 2 stars: two cars in a column, 3 cops.
        3 stars: SEK van with 4 and a roadblock of two cars across the street. No street nearby: they come on foot."""
        g = self.g
        p = random.choice([q for q in g.players if not q.downed] or g.players)
        room = MAX_EVENT_COPS - self.event_cops()
        if room <= 0:
            return
        st = max(1, min(3, self.stars))
        plan = ([('police', 2)], [('police', 2), ('police', 1)], [('van', 4)])[st - 1]
        lane = self.lane_for(p.x, p.y)
        if lane is None:
            self.foot_patrol(p, min(room, sum(k for _, k in plan)))
            return
        vs = self.send_column(plan, p.x, p.y, lane, self.unload_cops)
        if not vs:
            self.foot_patrol(p, min(room, sum(k for _, k in plan)))
            return
        lead = vs[0]
        run = abs(lead['stop'] - lead['s'])
        wait = max(0.0, self.cop_warn - (run / VEH_SPEED + 0.8))
        for v in vs:
            v['delay'] = wait
        if st >= 3 and room >= 5:                  # roadblock on the far side of the brothers: two cars across the street
            o, c, a, b = lane
            d = lead['d']
            at = lead['stop'] + d * 340
            if not (a + 80 <= at <= b - 80):
                at = max(a + 80, min(b - 80, at))
            if abs(at - lead['stop']) >= 220:
                for i in range(2):
                    v = self.send('police', 0, 0, self.unload_cops, lane=lane, d=-d, stop_at=at + d * i * 74, force=True,
                                  side=(1 if i else -1), max_run=VEH_SPEED * 4.2)
                    if v is not None:
                        v.update(delay=wait + 0.6 * i, n_cops=1, across=True, police=True)
            else:                                  # short street: the two cars follow the van and block the road behind it
                for i in range(2):
                    v = self.send('police', 0, 0, self.unload_cops, lane=lane, d=d, stop_at=lead['stop'] - d * (COLUMN_GAP + 30 + i * 96), force=True,
                                  back=(i + 1) * COLUMN_GAP, max_run=VEH_SPEED * 4.2 + (i + 1) * COLUMN_GAP)
                    if v is not None:
                        v.update(delay=wait, n_cops=1, across=True, police=True)

    def send_column(self, plan, tx, ty, lane, cb, max_run=VEH_SPEED * 4.2):
        """vehicles driving up behind each other on one lane; plan = [(kind, cops), ...]; returns the vehicles"""
        o, c, a, b = lane
        along = tx if o == 'h' else ty
        d = 1 if abs(along - a) < abs(along - b) else -1          # come in from the nearer end
        stop = max(a + 60, min(b - 60, along))
        out = []
        for i, (kind, k) in enumerate(plan):
            v = self.send(kind, tx, ty, cb, lane=lane, d=d, stop_at=stop - d * i * COLUMN_GAP, force=True, max_run=max_run, back=i * COLUMN_GAP)
            if v is not None:
                v.update(n_cops=k, police=True)
                out.append(v)
        return out

    def edge_spot(self, p):
        """where a patrol without a car walks in from: open ground near the map edge (or at least far out of sight)"""
        g = self.g
        w = g.world
        best, bd = None, 1e9
        for _ in range(60):
            side = random.randrange(4)
            tx = random.randrange(1, w.w - 1) if side < 2 else (random.randrange(1, 4) if side == 2 else random.randrange(w.w - 4, w.w - 1))
            ty = random.randrange(1, w.h - 1) if side >= 2 else (random.randrange(1, 4) if side == 0 else random.randrange(w.h - 4, w.h - 1))
            if w.tile(tx, ty) not in C.OUTDOOR_TILES or w.blocked(tx, ty) or not w.walk_ai(tx, ty):
                continue
            x, y = tx * T + T / 2, ty * T + T / 2
            d = min(math.hypot(q.x - x, q.y - y) for q in g.players)
            if 420 < d < bd:
                best, bd = (x, y), d
        if best is not None and bd < 1500:
            try:
                if g.world.path(best[0], best[1], p.x, p.y):
                    return best
            except Exception:
                pass
        return self.out_spot(480, 760, C.OUTDOOR_TILES, around=p) or self.out_spot(380, 900, C.FLOOR_TILES, around=p) or best

    def foot_patrol(self, p, k):
        g = self.g
        pos = self.edge_spot(p)
        if pos is None or k <= 0:
            return
        crew = []
        for i in range(k):
            kind = 'swat' if (self.stars >= 3 and i < 2) else 'cop'
            n = self.spawn(kind, pos[0] + random.uniform(-40, 40), pos[1] + random.uniform(-40, 40), 'wander', ev_cop=True, ev_patrol=True,
                           ev_origin=pos, ev_speed=1.0)
            n.ev_goal = (p.x, p.y)
            crew.append(n)
        self.patrols += 1
        g.toast('Die Polizei kommt zu Fuß - %s.' % self.compass(p, pos[0], pos[1]), (255, 150, 120))
        return crew

    def unload_cops(self, v):
        g = self.g
        if self.stars <= 0:                         # called off on the way: the car turns around - and says so
            v['wait'] = 2.0
            if g.near_player(v['x'], v['y'], 700) and g.time - getattr(self, 'turn_t', -99) > 20:
                self.turn_t = g.time
                g.toast('Fahndung eingestellt - die Streife dreht wieder ab.', (160, 220, 255))
            return
        n_c = min(v.get('n_cops', 2), MAX_EVENT_COPS - self.event_cops())       # never more than 6 alive
        van = v['kind'] == 'van'
        lead = not v.get('across') and not any(q is not v and q.get('police') and q['crew'] for q in self.vehicles)
        for i in range(n_c):
            kind = 'swat' if (van and i < (3 if g.floor >= 4 else 2)) or (not van and self.stars == 2 and i == 0 and g.floor >= 4 and lead) else 'cop'
            off = random.choice((-46, 46))          # they get out NEXT to the road, on either side of the car
            along = random.uniform(-40, 40)
            x, y = (v['x'] + along, v['y'] + off) if v['o'] == 'h' else (v['x'] + off, v['y'] + along)
            n = self.spawn(kind, x, y, 'idle' if v.get('across') else 'wander', ev_cop=True, ev_car=v, ev_speed=1.0)
            v['crew'].append(n)
            p = min(g.players, key=lambda q: math.hypot(q.x - n.x, q.y - n.y) + (9999 if q.downed else 0))
            if v.get('across'):
                n.ev_post = True                    # the roadblock crew stays at its car
                n.ang = math.atan2(p.y - n.y, p.x - n.x)
            else:
                n.ev_patrol = True                  # these walk to the brothers until they see them (see chase())
                n.alert(g, (p.x, p.y), spread=False)
            if i == 0 and lead:
                n.say('cop_arrive', 1, True)
        if n_c > 0:
            v['hold'] = True                        # the car WAITS for its crew: it only leaves when the manhunt is over
            self.patrols += 0 if v.get('across') or not lead else 1
        else:
            v['wait'] = 3.0

    def chase(self):
        """patrol cops keep walking to the brothers until they see them - that is what makes the police reliable.
        A cop who is stuck on his way (a locked door) uses the police master key."""
        g = self.g
        w = g.world
        live = [q for q in g.players if not q.downed] if self.stars > 0 else []
        for n in g.npcs:
            if n.dead or not getattr(n, 'ev_cop', False) or n.state == 'combat':
                continue
            leave = getattr(n, 'ev_leave', False)
            if live and not leave and getattr(n, 'ev_patrol', False):
                p = min(live, key=lambda q: abs(q.x - n.x) + abs(q.y - n.y))
                far = abs(p.x - n.x) + abs(p.y - n.y) > 150
                n.ev_goal = (p.x, p.y) if far else None
                if far and n.state == 'search' and n.search_t < 4.0:
                    n.state = 'calm'                # do not stand around 'searching' at the kerb: keep walking
            eg = getattr(n, 'ev_goal', None)
            if eg is None or abs(eg[0] - n.x) + abs(eg[1] - n.y) < 60:
                n._ev_last = None
                continue
            last = getattr(n, '_ev_last', None)
            if last is None or abs(n.x - last[0]) + abs(n.y - last[1]) > 14:
                n._ev_last = (n.x, n.y, g.time, 0 if last is None else last[3])
            elif g.time - last[2] > 2.4:
                tx, ty = int(n.x // T), int(n.y // T)
                for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
                    if w.tile(tx + dx, ty + dy) == C.T_DOOR_LOCKED:
                        w.set_tile(tx + dx, ty + dy, C.T_DOOR)
                        g.sfx('hack_done', n.x, n.y, 0.4)
                        break
                n.path = None
                n.path_t = 0
                n._ev_last = (n.x, n.y, g.time, last[3] + 1)
                if last[3] >= 2 and leave and not g.near_player(n.x, n.y, 460):
                    n.dead = True                   # cannot get back and nobody is looking: he is simply gone
                    n._ev_seen = True

    def update_police_cars(self, dt):
        g = self.g
        for v in self.vehicles:
            if not v.get('police') or v['state'] != 'stopped':
                continue
            crew = [n for n in v['crew'] if not n.dead]
            if v.get('leaving') is not None:
                v['leaving'] -= dt
                wait = False
                for n in crew:
                    if not getattr(n, 'ev_leave', False):
                        continue
                    if n.state == 'calm' and abs(n.x - v['x']) < 70 and abs(n.y - v['y']) < 70:
                        n.dead = True               # gets in
                        n._ev_seen = True
                        g.puff(n.x, n.y - 10, (150, 170, 210), 2, speed=30, life=0.4)
                    else:
                        wait = True
                if not wait or v['leaving'] <= 0:
                    for n in crew:
                        if not n.dead:
                            n.ev_leave = False
                            n.ev_car = None
                            self.retire(n)
                    v['leaving'] = None
                    v['hold'] = False
                    v['wait'] = 0.9
                    if v['kind'] == 'van' or v.get('across'):      # SEK and roadblock drive back the way they came (never through each other)
                        o, c, a, b = v['lane']
                        v['d'] = -v['d']
                        v['end'] = b + 80 if v['d'] > 0 else a - 80
                    if self.leave_toast:
                        self.leave_toast = False
                        g.toast('Die Streife zieht ab.', (160, 220, 255))
            elif v.get('hold') and not crew and not v.get('abandoned'):
                v['abandoned'] = True               # nobody left to drive it: it stays where it is, beacon off
            elif v.get('abandoned') and not g.near_player(v['x'], v['y'], 950):
                v['done'] = True

    # ------------------------------------------------------------------------------------------ vehicles
    def send(self, kind, tx, ty, on_arrive=None, stop=True, max_run=None, lane=None, d=None, stop_at=None, force=False, back=0.0, side=None):
        if not self.lanes or (not force and sum(1 for q in self.vehicles if not q.get('police')) >= 3) or len(self.vehicles) >= 9:
            return None
        if lane is None:
            def dist(l):
                o, c, a, b = l
                along, across = (tx, ty) if o == 'h' else (ty, tx)
                return abs(across - c) + max(0, a - along, along - b)
            lane = min(self.lanes, key=dist)
        o, c, a, b = lane
        along = tx if o == 'h' else ty
        if d is None:
            d = 1 if abs(along - a) < abs(along - b) else -1          # come in from the nearer end
            d = d if random.random() < 0.8 else -d
        s0, s1 = (a - 80, b + 80) if d > 0 else (b + 80, a - 80)
        st = stop_at if stop_at is not None else (max(a + 60, min(b - 60, along)) if stop else None)
        v = {'kind': kind, 'o': o, 'c': c + (side if side is not None else d) * T * 0.55 * (1 if o == 'h' else -1), 's': s0 - d * back, 'end': s1, 'd': d,
             'stop': st, 'state': 'in', 'wait': 0.0, 'cb': on_arrive,
             'spd': 0.0, 'crew': [], 'x': 0, 'y': 0, 'done': False, 't': 0.0, 'siren': False, 'lane': lane}
        if max_run is not None and v['stop'] is not None and abs(v['stop'] - v['s']) > max_run:
            v['s'] = v['stop'] - d * max_run        # start closer (still far off screen) so the announced time holds
        self.place(v)
        self.vehicles.append(v)
        return v

    def place(self, v):
        if v['o'] == 'h':
            v['x'], v['y'] = v['s'], v['c']
        else:
            v['x'], v['y'] = v['c'], v['s']

    def update_vehicles(self, dt):
        g = self.g
        for v in self.vehicles:
            if v.get('delay', 0) > 0:
                v['delay'] -= dt
                continue
            v['t'] += dt
            top = VEH_SPEED if v['state'] != 'out' else VEH_SPEED_OUT
            want = top
            if v['state'] == 'in' and v['stop'] is not None:
                rem = (v['stop'] - v['s']) * v['d']
                if rem <= 4 or (rem < 400 and v['spd'] < 5 and v.get('blk', 0.0) > 1.5):
                    v['state'] = 'stopped'
                    v['spd'] = 0
                    v['wait'] = 6.0
                    if v['cb']:
                        try:
                            v['cb'](v)
                        except Exception as e:
                            print('events: vehicle callback failed', repr(e))
                    continue
                want = min(top, 40 + rem * 1.6)
            elif v['state'] == 'stopped':
                v['wait'] -= dt
                if v['wait'] <= 0 and (not v.get('hold') or (v['wait'] < -45 and not v.get('police'))):
                    v['state'] = 'out'
                continue
            # brake for the brothers - and for the vehicle in front (a convoy keeps its distance)
            dx, dy = (v['d'], 0) if v['o'] == 'h' else (0, v['d'])
            for p in g.players:
                ax = (p.x - v['x']) * dx + (p.y - v['y']) * dy
                lat = abs((p.x - v['x']) * dy - (p.y - v['y']) * dx)
                if -64 < ax < 170 and lat < 46:        # never drive into, over or through a brother
                    want = 0
            for q in self.vehicles:
                if q is not v and q['o'] == v['o'] and q['d'] == v['d'] and abs(q['c'] - v['c']) < 30 and q.get('delay', 0) <= 0:
                    gap = (q['s'] - v['s']) * v['d']
                    if 0 < gap < 124:
                        want = min(want, max(0.0, (gap - 108) * 6))
            v['blk'] = v.get('blk', 0.0) + dt if want == 0 else 0.0      # held up for 1.5 s: the crew gets out right here
            v['spd'] += max(-520 * dt, min(VEH_ACCEL * dt, want - v['spd']))
            v['s'] += v['d'] * v['spd'] * dt
            self.place(v)
            if not v['siren'] and g.near_player(v['x'], v['y'], 700):
                v['siren'] = True
                g.sfx('siren_far', None, None, 0.45)
            if (v['end'] - v['s']) * v['d'] <= 0 or v['t'] > 240 or (v['t'] > 150 and not g.near_player(v['x'], v['y'], 760)):
                v['done'] = True
                for n in v['crew']:
                    if not n.dead and getattr(n, 'ev_goal', None) is not None:
                        n.dead = True          # crew that was walking back simply leaves with the car
        self.vehicles = [v for v in self.vehicles if not v['done']]

    def crew_back(self, v, crew):
        for n in crew:
            if not n.dead:
                n.ev_goal = (v['x'] + random.uniform(-30, 30), v['y'] + (40 if v['o'] == 'h' else 0))
        v['crew'] = list(crew)
        v['hold'] = False
        v['wait'] = 5.0

    # ------------------------------------------------------------------------------------------ incidents
    def gawk(self, x, y):
        g = self.g
        k = 0
        for n in g.active:
            if n.kind == 'civilian' and n.state == 'calm' and getattr(n, 'role', None) is None and n.room is None and k < 4:
                d = math.hypot(n.x - x, n.y - y)
                if 150 < d < 460:
                    n.ev_goal = (x + (n.x - x) / d * 150, y + (n.y - y) / d * 150)
                    n.say('ev_watch', 0.8, True)
                    self.gawkers.append([n, 14.0])
                    k += 1

    def start_incident(self):
        g = self.g
        opts = ['fire', 'fire', 'firefight', 'drone', 'santa', 'patrol', 'patrol']
        if any(n.kind == 'merchant' and not n.dead and not g.near_player(n.x, n.y, 650) for n in g.npcs):
            opts.append('shakedown')               # only while the brothers are elsewhere; then it waits for them
        if g.tree is not None and not g.near_player(g.tree.x, g.tree.y, 560):
            opts.append('carol')
        done = getattr(self, 'done_types', None)
        if done is None:
            done = self.done_types = []
        fresh = [o for o in opts if o not in done[-3:]]
        typ = random.choice(fresh or opts)
        war = self.gangs is not None and self.gangs.war_due(self.inc_count)
        if war:
            typ = 'gangwar'                        # the one big event of the floor goes first
        else:
            done.append(typ)
        inc = {'type': typ, 't': 0.0, 'state': 0}
        if war:
            if not self.gangs.start_war(inc):
                self.gangs.war_done = True
                return
        if typ == 'fire':
            cands = [p for p in g.props if not p.dead and p.kind in ('dumpster', 'car', 'crate') and p.room is None
                     and g.world.outdoor_px(p.x, p.y) and 340 < min(math.hypot(q.x - p.x, q.y - p.y) for q in g.players) < 800]
            if cands:
                pr = random.choice(cands)
                pos = (pr.x, pr.y)
            else:
                pos = self.out_spot(360, 650)
            if not pos:
                return
            z = [pos[0], pos[1], 78, 70.0, None, 'fire', None]
            g.zones.append(z)
            inc.update(zone=z, x=pos[0], y=pos[1], crew=[], v=None)
            if g.near_player(pos[0], pos[1], 520):
                g.toast('Es brennt! Die Feuerwehr ist alarmiert.', (255, 170, 90))
            self.gawk(pos[0], pos[1])
        elif typ == 'firefight':
            pos = self.out_spot(700, 980, (C.T_STREET,))          # off screen: something to hear and walk to, or not
            if not pos or (getattr(g, 'is_indoor', None) is not None and g.is_indoor(pos[0], pos[1])):
                return                                            # (floor 9: never in the street-paved lobby hall under the roof)
            crew = []
            for i in range(2):
                crew.append(self.spawn(random.choice(('thug', 'gunner')), pos[0] - 130 + random.uniform(-30, 30), pos[1] + random.uniform(-40, 40), 'idle'))
                crew.append(self.spawn('guard' if g.floor >= 3 else 'cop', pos[0] + 130 + random.uniform(-30, 30), pos[1] + random.uniform(-40, 40), 'idle',
                                       ev_cop=g.floor < 3))
            inc.update(x=pos[0], y=pos[1], crew=crew)
        elif typ == 'shakedown':
            m = next(n for n in g.npcs if n.kind == 'merchant' and not n.dead and not g.near_player(n.x, n.y, 650))
            pos = self.out_spot(160, 420, (C.T_SIDEWALK, C.T_STREET), around=(m.x, m.y)) or (m.x, m.y + 90)
            crew = [self.spawn('thug' if i else 'gunner', pos[0] + i * 24, pos[1], 'idle') for i in range(2)]
            for n in crew:
                n.ev_goal = (m.x + random.uniform(-40, 40), m.y + 50)
            inc.update(crew=crew, m=m, x=m.x, y=m.y, seen=0.0, told=False)
        elif typ == 'drone':
            pos = self.out_spot(140, 300, (C.T_SIDEWALK, C.T_STREET, C.T_SNOW))
            if not pos:
                return
            self.drones.append({'x': pos[0] - 700, 'y': pos[1] - 420, 'tx': pos[0], 'ty': pos[1], 'state': 0, 't': 0.0})
            g.sfx('drone_pass', pos[0], pos[1], 0.6)
            inc['life'] = 1.0
        elif typ == 'santa':
            pos = self.out_spot(260, 520, (C.T_SIDEWALK, C.T_SNOW))
            if not pos or any(n.kind == 'drunk_santa' and not n.dead for n in g.npcs):
                return
            n = self.spawn('drunk_santa', pos[0], pos[1], 'idle', hat=True)
            n.say('drunk_santa', 1, True)
            inc['life'] = 1.0
        elif typ == 'carol':
            tr = g.tree
            crew = []
            for i in range(3):
                n = self.spawn('civilian', tr.x - 44 + i * 44, tr.y + 84, 'idle', role='singer')
                n.ang = math.pi / 2
                crew.append(n)
            inc.update(crew=crew, x=tr.x, y=tr.y + 84)
            self.gawk(tr.x, tr.y + 84)
        elif typ == 'patrol':
            p = random.choice(g.players)
            if not self.send('police', p.x, p.y, None, stop=False):
                return
            inc['life'] = 1.0
        self.incidents.append(inc)
        self.inc_count += 1

    def update_incident(self, inc, dt):
        """returns False when the incident is over"""
        g = self.g
        inc['t'] += dt
        typ = inc['type']
        if 'life' in inc:
            return inc['t'] < 20
        if typ == 'gangwar':
            return self.gangs.update_war(inc, dt)
        if typ == 'firefight':
            crew = [n for n in inc['crew'] if not n.dead]
            if inc['t'] > 45 or len({n.faction for n in crew}) < 2:
                for n in crew:                      # whoever is left drifts off instead of becoming one more enemy pack
                    self.retire(n)
                return False
            return True
        if typ == 'fire':
            z = inc['zone']
            if z not in g.zones:
                if inc['v'] is not None and inc['state'] < 3:
                    self.crew_back(inc['v'], inc['crew'])
                return False
            if inc['state'] == 0 and inc['t'] > 7:
                inc['state'] = 1

                def arrive(v, inc=inc):
                    if inc['zone'] not in g.zones:        # burnt out before they got here
                        v['wait'] = 2.5
                        return
                    v['hold'] = True
                    for i in range(2):
                        n = self.spawn('fireman', v['x'] + i * 30 - 15, v['y'] + 40, ev_speed=1.1)
                        d = math.hypot(n.x - inc['x'], n.y - inc['y']) or 1
                        n.ev_goal = (inc['x'] + (n.x - inc['x']) / d * 125 + i * 30, inc['y'] + (n.y - inc['y']) / d * 125)
                        inc['crew'].append(n)
                    inc['crew'][0].say('fireman', 1, True)
                    inc['state'] = 2
                    inc['jet'] = 0.0
                inc['v'] = self.send('fire', inc['x'], inc['y'], arrive)
                if inc['v'] is None:
                    z[3] = min(z[3], 25.0)
            elif inc['state'] == 2:
                crew = [n for n in inc['crew'] if not n.dead]
                if not crew or inc['t'] > 60:
                    z[3] = min(z[3], 1.0)
                    return True
                for n in crew:
                    if math.hypot(n.x - inc['x'], n.y - inc['y']) < 220 and n.state == 'calm':
                        n.ang = math.atan2(inc['y'] - n.y, inc['x'] - n.x)
                        inc['jet'] += dt / len(crew)
                        if random.random() < dt * 14:
                            tx, ty = inc['x'] + random.uniform(-z[2], z[2]) * 0.6, inc['y'] + random.uniform(-z[2], z[2]) * 0.5
                            g.beams.append([n.x + math.cos(n.ang) * 14, n.y - 22, tx, ty, (110, 180, 255), 0.14, 0.14, 4])
                            g.puff(tx, ty, (220, 235, 255), 2, up=True, speed=60, life=0.7, size=4)
                z[2] = max(20, 78 - inc['jet'] * 14)
                if inc['jet'] > 4.0:
                    g.puff(inc['x'], inc['y'] - 10, (230, 235, 245), 26, up=True, speed=120, life=1.2, size=5)
                    z[3] = 0.01
                    inc['state'] = 3
                    crew[0].say('fireman', 1, True)
                    self.crew_back(inc['v'], inc['crew'])
            return True
        if typ == 'shakedown':
            crew = [n for n in inc['crew'] if not n.dead]
            m = inc['m']
            if not crew:
                if not m.dead and g.near_player(m.x, m.y, 600):
                    self.shop_factor = 0.7
                    self.reprice()
                    self.say(m, 'Ihr habt was gut bei mir: 30 % Rabatt!', 4.0)
                    g.toast('Laden gerettet - heute 30 % Rabatt auf alles.', (120, 255, 200))
                return False
            if inc['state'] == 0 and any(math.hypot(n.x - m.x, n.y - m.y) < 110 for n in crew):
                inc['state'] = 1
                inc['t'] = 0
                crew[0].say('shakedown', 1, True)
                if not m.dead:
                    self.say(m, 'Nicht schon wieder ...')
            if inc['state'] == 1 and g.near_player(m.x, m.y, 620):       # the clock only runs while the brothers watch
                inc['seen'] += dt
                if not inc['told']:
                    inc['told'] = True
                    g.toast('Schutzgeld-Erpressung im Laden - Helfen bringt Rabatt.', (255, 200, 120))
            if inc['seen'] > 40 or inc['t'] > (150 if inc['state'] else 50):
                for n in crew:
                    n.ev_goal = None
                    n.behavior = 'wander'
                    self.retire(n)
                if inc['seen'] > 40 and not m.dead:
                    self.shop_factor = 1.2
                    self.reprice()
                    g.toast('Die Gang hat abkassiert - der Laden wird teurer.', (255, 170, 120))
                return False
            return True
        if typ == 'carol':
            crew = [n for n in inc['crew'] if not n.dead and n.state == 'calm']
            if inc['t'] > 50 or not crew:
                for n in inc['crew']:
                    n.role = None
                    n.behavior = 'wander'
                    self.retire(n)
                return False
            if int(inc['t'] / 3.5) != int((inc['t'] - dt) / 3.5):
                n = random.choice(crew)
                n.say('singer', 1, True)
                g.puff(n.x, n.y - 50, (255, 220, 140), 3, glow=True, up=True, speed=30, life=1.2, size=3)
            return True
        return False

    def reprice(self):
        g = self.g
        f = self.shop_factor * g.weather.shop_mult
        for pk in g.pickups:
            if pk.get('price'):
                pk.setdefault('price0', pk['price'])
                pk['price'] = max(5, int(pk['price0'] * f / 5) * 5)

    # ------------------------------------------------------------------------------------------ bodies / ambulance / zombies
    def scan(self):
        g = self.g
        zombies = [n for n in g.npcs if n.kind == 'zombie' and not n.dead]
        for n in g.npcs:
            if not n.dead or getattr(n, '_ev_seen', False):
                continue
            n._ev_seen = True
            if getattr(n, 'ev_goal', None) is not None and n.hp > 0:
                continue                      # crew that left with its vehicle
            if (n.faction == 'gang' or getattr(n, 'gang', None) is not None) and self.job and not self.job['paid']:
                self.job['n'] += 1
                if self.job['n'] >= self.job['need']:
                    self.job['paid'] = True
                    g.credits += self.job['reward']
                    g.total_credits += self.job['reward']
                    g.sfx('mission_done', None, None, 0.7)
                    g.toast('Nebenauftrag erledigt: die Fixerin überweist %d Credits.' % self.job['reward'], (255, 220, 120))
            # a patrol cop shot in self-defence does NOT raise or renew the manhunt: only crimes against bystanders do,
            # otherwise every patrol the brothers beat brings a bigger one and the hunt never ends (seen in play)
            if n.body != 'flesh' or n.kind == 'zombie':
                continue
            if zombies and len(zombies) + len(self.hatching) < MAX_ZOMBIES and self.infections < MAX_INFECTIONS \
                    and any(math.hypot(z.x - n.x, z.y - n.y) < 90 for z in zombies):
                self.infections += 1
                zb = self.spawn('zombie', n.x, n.y, 'wander')
                zb.stun = 2.5
                zombies.append(zb)
                g.puff(n.x, n.y - 16, (150, 255, 120), 10, glow=True, up=True)
                if g.near_player(n.x, n.y, 500):
                    g.float_text(n.x, n.y - 50, 'INFIZIERT', (170, 255, 120))
            elif g.world.outdoor_px(n.x, n.y) and len(self.bodies) < 5:
                self.bodies.append([n.x, n.y, g.time])
        if len(self.seen_dead) > 400:
            self.seen_dead = set()
        if len(self.bm) == 2:                      # black market: one implant per floor - buy one, the other is packed away
            left = [pk for pk in self.bm if pk in g.pickups]
            if len(left) == 1:
                g.pickups.remove(left[0])
                g.puff(left[0]['x'], left[0]['y'] - 10, (200, 200, 220), 6)
                g.toast('Der Doc packt das andere Implantat weg - eins pro Ebene.', (200, 230, 255))
            if len(left) < 2:
                self.bm = []
        if self.blessed == 1:
            for q in g.players:
                if q.downed:
                    self.blessed = 2
                    g.do_revive(q, 0.5)
                    g.sfx('jingle', None, None, 0.8)
                    g.puff(q.x, q.y - 20, (255, 230, 150), 20, glow=True, up=True, speed=120, life=1.0)
                    g.toast('Ein Weihnachtswunder: %s steht wieder auf!' % q.name, (255, 220, 140))
                    break
        for n in list(self.leavers):               # finished event people leave once nobody is near or fighting them
            if n.dead:
                self.leavers.remove(n)
            elif n.state == 'calm' and (not g.near_player(n.x, n.y, 780) or (getattr(n, 'ev_leave', False) and getattr(n, 'ev_origin', None)
                                        and abs(n.x - n.ev_origin[0]) + abs(n.y - n.ev_origin[1]) < 60 and not g.near_player(n.x, n.y, 430))):
                n.ev_goal = (n.x, n.y)
                n.dead = True
                n._ev_seen = True
                self.leavers.remove(n)

    def update_ambulance(self, dt):
        g = self.g
        self.amb_cd -= dt
        amb = self.amb
        if amb is None:
            if self.bodies and self.amb_cd <= 0 and self.quiet_t >= QUIET_AFTER_FIGHT and self.lanes and not self.outbreak \
                    and not self.incidents and not any(not v.get('abandoned') for v in self.vehicles) and self.stars <= 0 and not getattr(g, 'indoor', False):
                b = self.bodies[0]
                amb = self.amb = {'state': 0, 'crew': [], 'x': b[0], 'y': b[1], 't': 0.0, 'v': None}

                def arrive(v, amb=amb):
                    v['hold'] = True
                    for i in range(2):
                        n = self.spawn('sani', v['x'] + i * 30 - 15, v['y'] + 40, ev_speed=1.0)
                        n.ev_goal = (amb['x'] + i * 34 - 17, amb['y'] + 6)
                        amb['crew'].append(n)
                    amb['crew'][0].say('sani', 1, True)
                    amb['state'] = 1
                amb['v'] = self.send('ambulance', b[0], b[1], arrive)
                if amb['v'] is None:
                    self.amb = None
                    self.bodies.pop(0)
                self.amb_cd = 90.0
            return
        amb['t'] += dt
        crew = [n for n in amb['crew'] if not n.dead]
        if amb['state'] == 1:
            if not crew or amb['t'] > 50:
                if amb['v']:
                    self.crew_back(amb['v'], amb['crew'])
                self.amb = None
                self.bodies = self.bodies[1:]
                return
            if all(math.hypot(n.x - amb['x'], n.y - amb['y']) < 60 for n in crew):
                amb['state'] = 2
                amb['t'] = 0
                crew[0].say('sani', 1, True)
        elif amb['state'] == 2:
            for q in g.players:              # they also patch up a downed brother or a hurt bystander
                if q.downed and any(math.hypot(n.x - q.x, n.y - q.y) < 110 for n in crew):
                    g.do_revive(q, 0.4)
                    g.toast('Die Sanitäter haben %s wieder aufgepäppelt.' % q.name, (160, 255, 190))
            for n in g.active:
                if n.faction == 'civil' and n.hp < n.maxhp and any(math.hypot(c.x - n.x, c.y - n.y) < 130 for c in crew):
                    n.hp = n.maxhp
                    g.puff(n.x, n.y - 20, (120, 255, 190), 6, glow=True, up=True)
            if amb['t'] > 2.6:
                amb['state'] = 3
                amb['carry'] = True
                self.bodies = [b for b in self.bodies if math.hypot(b[0] - amb['x'], b[1] - amb['y']) > 160]
                if amb['v']:
                    self.crew_back(amb['v'], amb['crew'])
        elif amb['state'] == 3:
            if not crew or amb['v'] is None or amb['v']['done'] or amb['v']['state'] == 'out':
                self.amb = None

    def update_tanks(self, dt):
        g = self.g
        if not self.tanks:
            return
        if ALARM_CRACKS_TANK and g.alarm > 0 and self.alarm_prev <= 0:      # an alarm next to the lab shakes a tank open
            live = [t for t in self.tanks if not t.dead and g.near_player(t.x, t.y, 520)]
            if live:
                self.pending_tanks.append([0.8, random.choice(live)])
        self.alarm_prev = g.alarm
        for t in list(self.tanks):
            if t.dead:
                self.tanks.remove(t)
                if sum(1 for n in g.npcs if n.kind == 'zombie' and not n.dead) + len(self.hatching) < MAX_ZOMBIES:
                    self.hatching.append([TANK_HATCH, t.x, t.y + 20])      # it climbs out slowly: time to step back
                    g.puff(t.x, t.y - 10, (120, 255, 170), 10, glow=True, speed=90)
                if not self.outbreak:
                    self.outbreak = True
                    self.out_t = 6.0
                    self.out_pos = (t.x, t.y)
                    g.toast('Klon-Tank gebrochen! In %d s steigt etwas heraus - Abstand!' % TANK_HATCH, (170, 255, 120))
                    g.sfx('alarm', None, None, 0.5)
                    g.shake(3)
                    near = sorted((q for q in self.tanks if not q.dead), key=lambda q: math.hypot(q.x - t.x, q.y - t.y))
                    for i, q in enumerate(near[:TANK_CHAIN[0]]):          # the pressure wave cracks one neighbour, later
                        if math.hypot(q.x - t.x, q.y - t.y) < TANK_CHAIN[1]:
                            self.pending_tanks.append([TANK_CHAIN[2] + i * 3.0, q])
        for pt in list(self.pending_tanks):
            pt[0] -= dt
            if pt[0] <= 0:
                self.pending_tanks.remove(pt)
                if not pt[1].dead:
                    g.hurt_prop(pt[1], 9999, None)
        for h in list(self.hatching):
            h[0] -= dt
            if random.random() < dt * 7:
                g.puff(h[1], h[2] - 14, (120, 255, 170), 1, glow=True, up=True, speed=40, life=0.8)
            if h[0] <= 0:
                self.hatching.remove(h)
                zb = self.spawn('zombie', h[1], h[2], 'wander')
                zb.stun = 1.5
                zb.say('zombie', 1, True)
                g.puff(h[1], h[2] - 10, (120, 255, 170), 12, glow=True, speed=120)
        if self.out_t > 0:
            self.out_t -= dt
            if int(self.out_t * 0.8) != int((self.out_t + dt) * 0.8):     # a few soft warning pulses, no strobe
                g.light_flash(self.out_pos[0], self.out_pos[1] - 30, 360, (255, 60, 50), 0.6, 0.8)
        elif self.outbreak and not self.hatching and not self.pending_tanks \
                and not any(n.kind == 'zombie' and not n.dead for n in g.npcs):
            self.outbreak = False                  # over: the floor is quiet again (the next cracked tank warns again)

    # ------------------------------------------------------------------------------------------ weather gameplay
    def update_weather(self, dt):
        g = self.g
        wt = g.weather
        indoor = getattr(g, 'indoor', False)
        if wt.cur['rain'] > 0.4 and not indoor:               # rain kills fires quickly
            for z in g.zones:
                if z[5] == 'fire' and g.world.outdoor_px(z[0], z[1]):
                    z[3] -= dt * 2.0
        if wt.shop_mult != self.last_shop_mult:
            self.last_shop_mult = wt.shop_mult
            self.reprice()
            if wt.shop_mult < 1 and not self.sun_done and not self.boss_floor and not indoor:
                self.sun_done = True                          # sun: people come out
                for _ in range(4):
                    pos = self.out_spot(240, 620, (C.T_SIDEWALK,))
                    if pos:
                        self.spawn('civilian', pos[0], pos[1], 'wander').say('civil_hope', 0.6, True)
        # storm: telegraphed lightning on open ground
        if wt.state == 'sturm' and wt.cur['storm'] > 0.6 and not indoor and not self.boss_floor:
            self.strike_t -= dt
            if self.strike_t <= 0:
                self.strike_t = random.uniform(*STRIKE_EVERY)
                p = random.choice(g.players)
                if g.world.outdoor_px(p.x, p.y):
                    # in a fight the bolt lands clear of the brothers (ring radius 78): one threat at a time
                    a, d = random.random() * TAU, random.uniform(150, 300) if g.combat_t > 0 else random.uniform(70, 260)
                    x, y = p.x + math.cos(a) * d + p.vx * 0.5, p.y + math.sin(a) * d + p.vy * 0.5
                    if g.world.outdoor_px(x, y):
                        self.strikes.append([x, y, STRIKE_WARN])
        for s in self.strikes:
            s[2] -= dt
            if s[2] <= 0:
                x, y = s[0], s[1]
                g.beams.append([x + random.uniform(-60, 60), y - 620, x, y, (200, 220, 255), 0.28, 0.28, 5, True])
                g.light_flash(x, y - 20, 380, (200, 220, 255), 0.25, 2.2)
                g.flash(0.3, (0.8, 0.85, 1.0))
                g.shake(4)
                g.sfx('thunder', x, y, 1.0)
                g.puff(x, y - 6, (220, 235, 255), 16, glow=True, speed=220)
                g.ring(x, y, 90, (200, 220, 255))
                for a in list(g.players) + list(g.active):
                    if not a.dead and not getattr(a, 'downed', False) and math.hypot(a.x - x, a.y - y) < 78:
                        g.hurt(a, 26 + 2 * g.floor, 'shock', None)
                        a.stun = max(a.stun, 0.6 if a.is_player else 2.0)
        self.strikes = [s for s in self.strikes if s[2] > 0]

    # ------------------------------------------------------------------------------------------ main update
    def in_bar(self, p):
        tx, ty = p.x / T, p.y / T
        for r in self.g.level.get('rooms', []):
            if r['kind'] == 'bar':
                x, y, w, h = r['rect']
                if x - 1 <= tx <= x + w + 1 and y - 1 <= ty <= y + h + 1:
                    return True
        return False

    def can_start(self):
        """a new live incident only into a quiet world: nothing else running, no fight for 25 s, nobody sitting in a bar"""
        g = self.g
        return (not self.incidents and self.amb is None and not any(not v.get('abandoned') for v in self.vehicles) and self.stars <= 0 and not self.outbreak
                and not getattr(g, 'indoor', False) and self.quiet_t >= QUIET_AFTER_FIGHT
                and not any(self.in_bar(p) for p in g.players))

    def update(self, g, dt):
        self.quiet_t = 0.0 if (g.combat_t > 0 or g.alarm > 0) else self.quiet_t + dt
        self.update_wanted(dt)
        self.update_weather(dt)
        self.update_tanks(dt)
        self.scan_t -= dt
        if self.scan_t <= 0:
            self.scan_t = 0.3
            self.scan()
            self.chase()
            if self.gangs is not None:
                self.gangs.tick(0.3)
            for t in list(self.near_tips):
                if g.near_player(t[0], t[1], 330):
                    self.near_tips = [q for q in self.near_tips if q[2] != t[2]]      # bar + club next door: one tip
                    g.toast(t[2], (200, 230, 255))
                    break
            zs = [n for n in g.active if n.kind == 'zombie']
            if zs and random.random() < 0.1:
                random.choice(zs).say('zombie', 1)
        if self.vehicles:
            self.update_vehicles(dt)
            self.update_police_cars(dt)
        for gw in self.gawkers:
            gw[1] -= dt
            if gw[1] <= 0:
                gw[0].ev_goal = None
        self.gawkers = [gw for gw in self.gawkers if gw[1] > 0]
        for d in self.drones:
            d['t'] += dt
            if d['state'] == 0:
                dx, dy = d['tx'] - d['x'], d['ty'] - d['y']
                dist = math.hypot(dx, dy)
                if dist < 8:
                    d['state'] = 1
                    d['t'] = 0
                    g.add_pickup(random.choice(['medkit', 'ammo', 'grenade', 'shield', 'stim', 'emp']), d['tx'], d['ty'])
                    if random.random() < 0.35:
                        g.add_pickup(g.random_weapon(1), d['tx'] + 26, d['ty'] + 6)
                    g.puff(d['tx'], d['ty'], (255, 220, 140), 10, glow=True)
                    g.sfx('pickup', d['tx'], d['ty'], 0.6)
                    g.float_text(d['tx'], d['ty'] - 40, 'Fehllieferung!', (255, 220, 140))
                else:
                    sp = min(360, 60 + dist * 1.5) * dt
                    d['x'] += dx / dist * sp
                    d['y'] += dy / dist * sp
            else:
                d['x'] += 320 * dt
                d['y'] -= 200 * dt
        self.drones = [d for d in self.drones if not (d['state'] == 1 and d['t'] > 4)]
        if self.boss_floor or (g.boss is not None and not g.boss.dead and g.boss.aggro):
            return
        self.update_ambulance(dt)
        self.incidents = [i for i in self.incidents if self.update_incident(i, dt)]
        self.next_ev -= dt
        if self.next_ev <= 0:
            if self.can_start():
                n0 = len(self.incidents)
                self.start_incident()
                self.next_ev = random.uniform(*INCIDENT_EVERY) if len(self.incidents) > n0 else 20.0
            else:
                self.next_ev = 5.0                 # wait for a quiet moment, then look again

    # ------------------------------------------------------------------------------------------ drawing
    def draw_ground(self, g, v):
        gl = v.glow
        cx, cy = v.camx, v.camy
        tm = g.time
        if self.gangs is not None and self.gangs.gangs:
            self.gangs.draw_ground(g, v)
        for (x, y, w, h, rid) in self.dance:                  # dance floor: pulsing colour tiles
            if x - cx > v.vw or x + w < cx or y - cy > v.vh or y + h < cy:
                continue
            beat = int(tm * 0.8)                              # gentle: the bar is the quiet place
            for j in range(int(h // T)):
                for i in range(int(w // T)):
                    k = (i * 3 + j * 5 + beat) % 6
                    col = ((90, 16, 70), (16, 76, 90), (90, 64, 16), (40, 90, 40), (90, 24, 24), (56, 36, 90))[k]
                    f = 0.72 + 0.2 * math.sin(tm * 2.2 + i + j)
                    gl.fill((int(col[0] * f), int(col[1] * f), int(col[2] * f)), (x - cx + i * T + 3, y - cy + j * T + 3, T - 6, T - 6))
        for h in self.hatching:                               # a clone is climbing out here: green warning ring
            px, py = h[1] - cx, h[2] - cy
            if -100 < px < v.vw + 100 and -100 < py < v.vh + 100:
                r = 26 + 30 * (1 - h[0] / TANK_HATCH)
                pygame.draw.ellipse(gl, (90, 220, 120), (px - r, py - r * 0.66, r * 2, r * 1.33), 2)
        for s in self.strikes:                                # lightning warning ring
            f = max(0.0, 1 - s[2] / STRIKE_WARN)
            px, py = s[0] - cx, s[1] - cy
            if -100 < px < v.vw + 100 and -100 < py < v.vh + 100:
                col = (int(120 + 135 * f), int(140 + 100 * f), 255)
                pygame.draw.ellipse(gl, col, (px - 78, py - 52, 156, 104), 3)
                r = max(4, int(78 * (1 - f)))
                pygame.draw.ellipse(gl, (90, 110, 200), (px - r, py - r * 0.66, r * 2, r * 1.33), 2)

    def draw_top(self, g, v):
        fr, gl = v.frame, v.glow
        cx, cy = v.camx, v.camy
        tm = g.time
        if self.gangs is not None and self.gangs.gangs:
            self.gangs.draw_top(g, v)
        for t in self.tanks:                                  # something floats in the intact tanks
            px, py = t.x - cx, t.y - cy
            if not t.dead and -40 < px < v.vw + 40 and -40 < py < v.vh + 80:
                s = _cache.get('tankz')
                if s is None:
                    import gfx
                    s = pygame.transform.scale(gfx.char('zombie', 'down', 0), (28, 32)).copy()
                    s.set_alpha(150)
                    _cache['tankz'] = s
                fr.blit(s, (px - 14, t.base - cy - 44 + math.sin(tm * 1.7 + t.x) * 2))
        for vh_ in self.vehicles:
            px, py = vh_['x'] - cx, vh_['y'] - cy
            if not (-140 < px < v.vw + 140 and -140 < py < v.vh + 140) or vh_.get('delay', 0) > 0:
                continue
            d = (vh_['d'], 0) if vh_['o'] == 'h' else (0, vh_['d'])
            if vh_.get('across') and vh_['state'] == 'stopped':      # roadblock: parked across the street
                d = (0, 1) if vh_['o'] == 'h' else (1, 0)
            s = _vehicle(vh_['kind'])[d]
            w, h = s.get_size()
            sh = _cache.get(('vsh', w, h))
            if sh is None:
                sh = pygame.Surface((w + 8, h + 8), pygame.SRCALPHA)
                pygame.draw.rect(sh, (0, 0, 0, 90), (0, 0, w + 8, h + 8), 0, 12)
                _cache[('vsh', w, h)] = sh
            fr.blit(sh, (px - w // 2 - 4, py - h // 2 + 2))
            fr.blit(s, (px - w // 2, py - h // 2 - 6))
            if vh_.get('abandoned'):
                continue
            blink = int(tm * 2.4) % 2                          # calm beacon, no strobe
            c1, c2 = ((255, 40, 40), (60, 90, 255)) if vh_['kind'] != 'ambulance' else ((60, 120, 255), (60, 120, 255))
            if vh_['kind'] == 'van':
                c1 = (60, 90, 255)
            if vh_['kind'] == 'fire':
                c2 = (255, 60, 40)
            ox_, oy_ = -d[1] * 10, d[0] * 10
            pygame.draw.circle(gl, c1 if blink else (40, 10, 10), (px + ox_ + d[0] * 6, py - 6 + oy_ + d[1] * 6), 7 if blink else 3)
            pygame.draw.circle(gl, c2 if not blink else (10, 10, 40), (px - ox_ + d[0] * 6, py - 6 - oy_ + d[1] * 6), 7 if not blink else 3)
            hx, hy = px + d[0] * (w // 2 if d[0] else 0), py - 6 + d[1] * (h // 2 if d[1] else 0)
            if vh_['spd'] > 5:                                # headlight cones
                pygame.draw.polygon(gl, (50, 46, 30), [(hx, hy), (hx + d[0] * 110 - d[1] * 40, hy + d[1] * 110 - d[0] * 40),
                                                       (hx + d[0] * 110 + d[1] * 40, hy + d[1] * 110 + d[0] * 40)])
        amb = self.amb
        if amb and amb.get('carry'):
            crew = [n for n in amb['crew'] if not n.dead]
            if len(crew) == 2:
                a, b = crew
                pygame.draw.line(fr, (230, 232, 240), (a.x - cx, a.y - cy - 18), (b.x - cx, b.y - cy - 18), 7)
                pygame.draw.line(fr, (60, 60, 74), (a.x - cx, a.y - cy - 15), (b.x - cx, b.y - cy - 15), 2)
        for d in self.drones:
            px, py = d['x'] - cx, d['y'] - cy
            if -60 < px < v.vw + 60 and -60 < py < v.vh + 60:
                import gfx
                s = gfx.char('drone', 'down', int(tm * 10) % 4)
                fr.blit(s, (px - s.get_width() // 2, py - s.get_height() - 30))
                if d['state'] == 0:
                    pygame.draw.rect(fr, (150, 110, 70), (px - 9, py - 36, 18, 14))
                    pygame.draw.rect(fr, (90, 60, 40), (px - 9, py - 36, 18, 14), 2)
                pygame.draw.circle(gl, (255, 60, 60), (px, py - 50), 3)
        for (sx_, sy_, txt, col) in self.signs:               # neon signs: where money can be spent, readable from across the screen
            px, py = sx_ - cx, sy_ - cy
            if -60 < px < v.vw + 60 and 60 < py < v.vh + 120:
                s = _cache.get(('sign', txt))
                if s is None:
                    t_ = _txt(txt, 12, col)
                    s = pygame.Surface((t_.get_width() + 12, t_.get_height() + 6), pygame.SRCALPHA)
                    pygame.draw.rect(s, (10, 10, 20, 215), s.get_rect(), 0, 4)
                    pygame.draw.rect(s, col, s.get_rect(), 1, 4)
                    s.blit(t_, (6, 3))
                    _cache[('sign', txt)] = s
                bob = math.sin(tm * 1.6 + sx_) * 2
                fr.blit(s, (px - s.get_width() // 2, py - 108 + bob))
                gl.blit(s, (px - s.get_width() // 2, py - 108 + bob))
        for n in g.active:                                    # name tags over people worth talking to
            if (n.kind in SERVICE or getattr(n, 'role', None) == 'informant') and n.faction != 'ally' and not n.bark:
                px, py = n.x - cx, n.y - cy
                if 0 < px < v.vw and 0 < py < v.vh and g.near_player(n.x, n.y, 300):
                    nm = 'Informantin' if n.kind == 'civilian' else n.name
                    s = self.labels.get(nm)
                    if s is None:
                        s = self.labels[nm] = _txt(nm, 11, (150, 200, 190))
                    gl.blit(s, (px - s.get_width() // 2, py - 78))
        if self.stars > 0:                                    # wanted stars, top centre of every view
            x0 = v.vw // 2 - 30
            for i in range(3):
                gl.blit(_star(i < self.stars), (x0 + i * 20, 56))
            wbar = int(60 * max(0.0, min(1.0, g.wanted / 45.0)))
            gl.fill((120, 100, 40), (x0, 75, wbar, 2))
            if self.reason and self.reason[1] > tm:
                s = self.labels.get(self.reason[0])
                if s is None:
                    s = self.labels[self.reason[0]] = _txt(self.reason[0], 11, (255, 214, 90))
                gl.blit(s, (v.vw // 2 - s.get_width() // 2, 80))


def attach(game):
    ev = Events(game)
    game.events = ev
    game.wanted_stars = 0
    game.update_hooks.append(_update)
    game.floor_hooks.append(_floor)
    game.draw_hooks['ground'].append(_ground)
    game.draw_hooks['top'].append(_top)


def _update(game, dt):
    game.events.update(game, dt)


def _floor(game):
    game.events.on_floor(game)


def _ground(game, view):
    game.events.draw_ground(game, view)


def _top(game, view):
    game.events.draw_top(game, view)
