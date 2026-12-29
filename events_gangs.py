"""NEON FROST - area E: gangs that live. Named gangs with colours per street district, a hangout around a fire barrel,
territory with tags and flags, a warning before they turn hostile, a leader to talk to (toll / paid job), and the
GANG WAR as the one big rare event of a floor. Owned and driven by events.Events (ev.gangs); everything is guarded there."""
import math, random
import pygame
import const as C

T = C.TILE
TAU = math.tau
# --- calm numbers
TERRITORY = 215               # px around the fire barrel that is 'theirs'
WARN_TIME = 3.0               # s between the warning bark and the attack
WAR_CHANCE = 0.55             # share of street floors on which the gang war happens by itself (a paid job always starts it)
WAR_FIGHT_MAX = 55.0          # s after which the police breaks it up at the latest
WAR_DMG, WAR_HP = 0.4, 1.25    # war parties hit softer and last longer: the fight should take 30-50 s to watch
WAR_POLICE_STAY = 20.0        # s the cops stand at the scene before they drive off again
GANGS = {0: (('Rostkrähen', (255, 128, 48)), ('Kellerkinder', (120, 240, 96))),
         1: (('Neon-Vipern', (255, 70, 200)), ('Basar-Wölfe', (70, 220, 255))),
         2: (('Eisbrecher', (150, 205, 255)), ('Hafenratten', (255, 214, 80))),
         3: (('Chromjacken', (205, 175, 255)), ('Nullsummen', (255, 84, 84)))}
STREETS = {0: ('Kohlengasse', 'Rohrgasse', 'Schachtgasse'), 1: ('Lampiongasse', 'Garküchengasse', 'Neonzeile'),
           2: ('Kaistraße', 'Werftgasse', 'Eisdockstraße'), 3: ('Aktionärsallee', 'Glasstraße', 'Bilanzgasse')}
LINES = {'warn': ('Falsches Revier. Verzieht euch!', 'Das ist UNSERE Ecke. Abmarsch!', 'Drei Sekunden. Dann knallt es.'),
         'ok': ('Besser so.', 'Und bleibt weg.'),
         'attack': ('Ihr wolltet es so!', 'Macht sie fertig!'),
         'idle': ('Red mit dem Boss.', 'Hier bestimmt der Boss.', 'Kalt, was? Das Fass ist für Mitglieder.'),
         'friend': ('Ihr seid in Ordnung.', 'Für euch ist die Ecke frei.', 'Frohes Fest, ihr zwei.'),
         'boss': ('Was wollt ihr in meiner Ecke?', 'Redet. Schnell.'),
         'war': ('Für das Viertel!', 'Die Straße gehört uns!', 'Keinen Meter zurück!'),
         'flee': ('Bullen! Weg hier!', 'Abhauen!', 'Das war es noch nicht!')}
_cache = {}


def _tag(col, i):
    k = ('tag', col, i)
    s = _cache.get(k)
    if s is None:
        s = pygame.Surface((46, 30), pygame.SRCALPHA)
        c = (col[0], col[1], col[2], 150)
        d = (col[0] // 2, col[1] // 2, col[2] // 2, 150)
        if i % 3 == 0:                                   # crown
            pygame.draw.lines(s, c, False, [(6, 24), (6, 8), (15, 17), (23, 5), (31, 17), (40, 8), (40, 24), (6, 24)], 3)
        elif i % 3 == 1:                                 # arrow through a ring
            pygame.draw.circle(s, c, (23, 15), 11, 3)
            pygame.draw.line(s, d, (3, 26), (43, 4), 3)
            pygame.draw.polygon(s, d, [(43, 4), (34, 5), (40, 12)])
        else:                                            # zigzag signature
            pygame.draw.lines(s, c, False, [(3, 20), (11, 6), (18, 22), (26, 6), (33, 22), (42, 8)], 3)
            pygame.draw.line(s, d, (4, 27), (42, 27), 2)
        _cache[k] = s
    return s


def _flag(col):
    k = ('flag', col)
    s = _cache.get(k)
    if s is None:
        s = pygame.Surface((34, 76), pygame.SRCALPHA)
        pygame.draw.rect(s, (16, 14, 22), (3, 4, 5, 72))
        pygame.draw.rect(s, (120, 124, 140), (4, 4, 3, 70))
        pygame.draw.polygon(s, (16, 14, 22), [(7, 3), (33, 11), (7, 27)])
        pygame.draw.polygon(s, col, [(8, 6), (29, 12), (8, 23)])
        pygame.draw.polygon(s, (col[0] * 2 // 3, col[1] * 2 // 3, col[2] * 2 // 3), [(8, 16), (22, 14), (8, 23)])
        _cache[k] = s
    return s


class Gangs:
    def __init__(self, ev):
        self.ev = ev
        self.g = ev.g
        self.reset()

    def reset(self):
        self.gangs = []              # dicts: name, col, x, y (None = no hangout), members, leader, state, ...
        self.war = None              # the running war incident
        self.war_done = False
        self.war_planned = False
        self.war_soon = False        # a leader hired the brothers: the war starts at the next quiet moment
        self.street = ''
        self.labels = {}

    # ------------------------------------------------------------------------------------------ per floor
    def on_floor(self):
        g = self.g
        self.reset()
        if g.floor in C.BOSS_FLOORS or g.floor >= 9 or getattr(g, 'indoor', False):
            return
        di = min(3, (g.floor - 1) // 2)
        rnd = random.Random(g.floor * 131 + int(getattr(g, 'seed', 0) or 0))
        self.street = rnd.choice(STREETS[di])
        self.war_planned = random.random() < WAR_CHANCE
        spots = self.hangout_spots()
        for i, (name, col) in enumerate(GANGS[di]):
            gang = dict(name=name, col=col, idx=i, x=None, y=None, members=[], leader=None, state='neutral', warn_t=0.0, cool=0.0,
                        told=False, wiped=False, job=None, tags=[], flags=[], barrel=None, near_told=False)
            self.gangs.append(gang)
            if i < len(spots):
                try:
                    self.build_hangout(gang, spots[i], 4 + (min(3, (g.floor + 1) // 2) if i == 0 else 0))
                except Exception as e:
                    print('gangs: hangout failed', repr(e))

    def hangout_spots(self):
        """up to two open outdoor places (a free 5x5 or 4x4 block of tiles) far from the start, the exit, the tree and each other"""
        g = self.g
        w = g.world
        sx, sy = g.players[0].x, g.players[0].y
        avoid = [(sx, sy, 620)]
        ex = getattr(g, 'exit', None)
        if ex:
            avoid.append((ex[0], ex[1], 380))
        if g.tree is not None:
            avoid.append((g.tree.x, g.tree.y, 520))
        for n in g.npcs:
            if n.kind in ('merchant', 'hobo', 'reindeer', 'hostage'):
                avoid.append((n.x, n.y, 300))
        out = []
        for size, tiles in ((5, C.OUTDOOR_TILES[1:]), (4, C.OUTDOOR_TILES[1:]), (5, C.OUTDOOR_TILES), (4, C.OUTDOOR_TILES)):
            cands = []
            for _ in range(500):
                tx, ty = random.randrange(2, max(3, w.w - size - 2)), random.randrange(2, max(3, w.h - size - 2))
                ok = True
                for j in range(size):
                    for i in range(size):
                        if w.tile(tx + i, ty + j) not in tiles or w.blocked(tx + i, ty + j):
                            ok = False
                            break
                    if not ok:
                        break
                if not ok:
                    continue
                x, y = (tx + size / 2) * T, (ty + size / 2) * T
                if any(math.hypot(x - ax, y - ay) < ar for ax, ay, ar in avoid):
                    continue
                if any(p.kind in ('elevator', 'xmas_tree') and math.hypot(p.x - x, p.y - y) < 300 for p in g.props):
                    continue
                cands.append((x, y))
            random.shuffle(cands)
            for c in cands:
                if len(out) >= 2:
                    break
                if all(math.hypot(c[0] - o[0], c[1] - o[1]) > 760 for o in out):
                    out.append(c)
            if len(out) >= 2:
                break
        return out

    def add_prop(self, kind, x, y):
        import game as GM
        g = self.g
        tx, ty = int(x // T), int(y // T)
        p = GM.Prop({'kind': kind, 'x': tx + 0.5, 'y': ty + 0.5})
        g.register_prop(p, nudge=True)
        g.add_prop_light(p)
        return p

    def build_hangout(self, gang, pos, count):
        g = self.g
        ev = self.ev
        w = g.world
        x, y = pos
        gang['x'], gang['y'] = x, y
        try:
            gang['barrel'] = self.add_prop('fire_barrel', x, y)
        except Exception as e:
            print('gangs: barrel failed', repr(e))
        p0 = g.players[0]
        a0 = math.atan2(p0.y - y, p0.x - x)
        for i in range(count):
            a = a0 + math.pi * 0.35 + i * (TAU * 0.8 / max(1, count))
            r = random.uniform(62, 100)
            n = ev.spawn('gunner' if i % 5 in (1, 3) else 'thug', x + math.cos(a) * r, y + math.sin(a) * r * 0.8, 'idle', gang=gang)
            n.ang = math.atan2(y - n.y, x - n.x)
            gang['members'].append(n)
        # the boss stands at the edge of the corner, towards where visitors come from: you can talk to him from outside
        ld = ev.spawn('gunner' if g.floor >= 3 else 'thug', x + math.cos(a0) * (TERRITORY + 26), y + math.sin(a0) * (TERRITORY + 26), 'idle',
                      gang=gang, gang_leader=True)
        if not w.outdoor_px(ld.x, ld.y) or not w.los(ld.x, ld.y, x, y):      # never behind a wall: then he stands with the others
            ld.x, ld.y = w.free_spot_near(x + math.cos(a0) * 118, y + math.sin(a0) * 118, ld.r)
            ld.home = (ld.x, ld.y)
        ld.add_affix('panzer')
        ld.maxhp = ld.hp = ld.maxhp * 1.4
        ld.name = 'Boss der ' + gang['name']
        ld.ang = a0
        gang['leader'] = ld
        gang['members'].append(ld)
        for i in range(7):                                # graffiti tags on the ground mark the border
            a = a0 + i * TAU / 7 + 0.4
            tx_, ty_ = x + math.cos(a) * (TERRITORY - 14), y + math.sin(a) * (TERRITORY - 14) * 0.85
            if w.tile(int(tx_ // T), int(ty_ // T)) in C.OUTDOOR_TILES:
                gang['tags'].append((tx_, ty_, i))
        for sgn in (-1, 1):                               # two flags, visible from afar
            a = a0 + sgn * 0.75
            fx, fy = x + math.cos(a) * (TERRITORY - 40), y + math.sin(a) * (TERRITORY - 40) * 0.85
            if w.tile(int(fx // T), int(fy // T)) in C.OUTDOOR_TILES:
                gang['flags'].append((fx, fy))

    # ------------------------------------------------------------------------------------------ relations
    def hostile(self, n):
        gang = n.gang
        if n.provoked and gang['state'] != 'hostile' and not getattr(n, 'gang_flee', False):
            self.turn_hostile(gang, n, betrayed=gang['state'] == 'friendly')
        return gang['state'] == 'hostile' and not getattr(n, 'gang_flee', False)

    def enemies(self, a, b):
        """None = let the normal faction rules decide. Named gangs keep out of everything but their war: no side fights
        with patrols, guards or the other gang's corner - one big thing at a time."""
        ga, gb = getattr(a, 'gang', None), getattr(b, 'gang', None)
        if getattr(a, 'gang_flee', False) or getattr(b, 'gang_flee', False):
            return False
        wa, wb = getattr(a, 'war', False), getattr(b, 'war', False)
        if wa and wb:
            war = self.war
            return war is not None and war['state'] < 1 and getattr(a, 'war_side', 0) != getattr(b, 'war_side', 0)
        if ga is not None or gb is not None or wa or wb:
            o = b if (ga is not None or wa) else a
            if o.faction in ('law', 'corp', 'gang') and not o.psycho:
                return False
        return None

    def turn_hostile(self, gang, speaker=None, betrayed=False):
        g = self.g
        if gang['state'] == 'hostile':
            return
        gang['state'] = 'hostile'
        alive = [m for m in gang['members'] if not m.dead]
        sp = speaker if speaker is not None and not speaker.dead else (alive[0] if alive else None)
        if sp is not None:
            sp.bark = ['Verräter!' if betrayed else random.choice(LINES['attack']), 2.6]
            if g.near_player(sp.x, sp.y, 700):
                g.toast('Die %s greifen an!' % gang['name'], (255, 130, 110))

    def tip(self, p):
        for gang in self.gangs:
            if gang['x'] is not None and gang['state'] != 'hostile' and not gang['wiped']:
                return 'Die %s hocken %s. Ihr Boss lässt mit sich reden - Wegezoll oder Arbeit.' % (gang['name'], self.ev.compass(p, gang['x'], gang['y']))
        return None

    # ------------------------------------------------------------------------------------------ territory (every 0.3 s)
    def tick(self, step):
        g = self.g
        for gang in self.gangs:
            if gang['x'] is None or gang['wiped']:
                continue
            alive = [m for m in gang['members'] if not m.dead]
            if not alive:
                gang['wiped'] = True
                g.drop_credits(gang['x'], gang['y'] + 40, 60 + 25 * g.floor)
                g.add_pickup(g.random_weapon(1), gang['x'] + 34, gang['y'] + 44)
                g.add_pickup('ammo', gang['x'] - 34, gang['y'] + 44)
                g.toast('Die %s sind zerschlagen - ihre Kasse liegt am Feuerfass.' % gang['name'], (255, 220, 120))
                continue
            st = gang['state']
            x, y = gang['x'], gang['y']
            if not gang['near_told'] and st == 'neutral' and g.near_player(x, y, 520):
                gang['near_told'] = True
                g.toast('Revier der %s: erst warnen sie, dann schießen sie.' % gang['name'], gang['col'])
            if st == 'hostile' or st == 'friendly':
                continue
            inside = None
            rr = TERRITORY if st == 'neutral' else TERRITORY + 45
            for p in g.players:
                if not p.downed and math.hypot(p.x - x, p.y - y) < rr and p.cloak <= 0:
                    inside = p
                    break
            if st == 'neutral':
                if inside is not None and g.time > gang['cool']:
                    gang['state'] = 'warn'
                    gang['warn_t'] = WARN_TIME
                    sp = min(alive, key=lambda m: abs(m.x - inside.x) + abs(m.y - inside.y))
                    sp.bark = [random.choice(LINES['warn']), 3.0]
                    g.sfx('alert', sp.x, sp.y, 0.4)
                    g.float_text(inside.x, inside.y - 70, 'Revier der %s!' % gang['name'], gang['col'], 13)
                    for m in alive:
                        if m.state == 'calm':
                            m.ang = math.atan2(inside.y - m.y, inside.x - m.x)
            elif st == 'warn':
                if inside is None:
                    gang['state'] = 'neutral'
                    gang['cool'] = g.time + 3.0
                    random.choice(alive).bark = [random.choice(LINES['ok']), 2.2]
                else:
                    gang['warn_t'] -= step
                    if gang['warn_t'] <= 0:
                        self.turn_hostile(gang)
                        for m in alive:
                            m.alert(g, (inside.x, inside.y), spread=False)

    # ------------------------------------------------------------------------------------------ talking
    def toll(self):
        return self.ev.cost(80, 25)

    def war_possible(self):
        return not self.war_done and self.war is None and len(self.gangs) >= 1 and not getattr(self.g, 'indoor', False)

    def preview(self, n, p):
        gang = getattr(n, 'gang', None)
        if gang is None or gang['state'] == 'hostile' or n.state != 'calm' or getattr(n, 'war', False):
            return ''
        if not getattr(n, 'gang_leader', False):
            return 'nur reden, kostet nichts'
        if gang['state'] == 'friendly':
            return 'schon freundlich · nur reden, kostet nichts'
        if self.war_possible() and not self.war_soon:
            return 'Bandenkrieg gegen %s startet gleich, %d Cr nur bei Sieg · kostet nichts, Reden stoppt ihre Warnung' % (
                self.rival(gang), self.war_reward())
        have = max(0, int(getattr(self.g, 'credits', 0) or 0)); toll = self.toll()
        note = ('fehlen %d Cr (hast %d)' % (toll - have, have)) if have < toll else ('danach %d Cr übrig' % (have - toll))
        return '%s lassen euch diese Ebene in Ruhe · %s' % (gang['name'], note)

    def label(self, n, p):
        gang = getattr(n, 'gang', None)
        if gang is None or gang['state'] == 'hostile' or n.state != 'calm' or getattr(n, 'war', False):
            return None
        if getattr(n, 'gang_leader', False):
            if gang['state'] == 'friendly':
                return 'Reden'
            if self.war_possible() and not self.war_soon:
                return 'Auftrag (+%d Cr): im Bandenkrieg für die %s kämpfen' % (self.war_reward(), gang['name'])
            return 'Wegezoll (%d Cr): freies Geleit auf dieser Ebene' % self.toll()
        return 'Reden'

    def war_reward(self):
        return 150 + 60 * self.g.floor

    def interact(self, n, p):
        g = self.g
        gang = getattr(n, 'gang', None)
        if gang is None or gang['state'] == 'hostile' or n.state != 'calm' or getattr(n, 'war', False):
            return False
        if gang['state'] == 'warn':                       # talking stops the countdown
            gang['state'] = 'neutral'
        gang['cool'] = g.time + 14.0
        g.sfx('speech_blip', n.x, n.y, 0.5)
        if not getattr(n, 'gang_leader', False):
            n.bark = [random.choice(LINES['friend' if gang['state'] == 'friendly' else 'idle']), 2.6]
            return True
        if gang['state'] == 'friendly':
            n.bark = [random.choice(LINES['friend']), 2.6]
            return True
        if self.war_possible() and not self.war_soon:     # one job per war: the second boss only offers the toll
            gang['state'] = 'friendly'
            gang['job'] = 'taken'
            self.war_soon = True
            self.ev.next_ev = min(self.ev.next_ev, 6.0)
            other = self.rival(gang)
            n.bark = ['Abgemacht. Die %s kommen gleich - haltet euch bereit.' % other, 4.0]
            g.toast('Auftrag: im Bandenkrieg für die %s kämpfen - %d Cr bei Sieg.' % (gang['name'], self.war_reward()), (255, 220, 120))
            return True
        if self.ev.pay(p, self.toll()):
            gang['state'] = 'friendly'
            n.bark = ['Bezahlt ist bezahlt. Lasst sie durch!', 3.2]
            g.toast('Wegezoll bezahlt: die %s lassen euch auf dieser Ebene in Ruhe.' % gang['name'], (120, 255, 200))
        return True

    def rival(self, gang):
        if self.g.floor >= 7:
            return 'Konzern-Sicherheit'
        for o in self.gangs:
            if o is not gang:
                return o['name']
        return 'Konzern-Sicherheit'

    # ------------------------------------------------------------------------------------------ gang war
    def war_due(self, slot):
        """slot = number of incidents this floor has already had"""
        if not self.war_possible() or not self.gangs:
            return False
        return self.war_soon or (self.war_planned and slot == 0)

    def war_site(self):
        g = self.g
        ev = self.ev
        hs = [l for l in ev.lanes if l[0] == 'h']
        vs = [l for l in ev.lanes if l[0] == 'v']
        best = None
        for h in hs:                                      # a real crossroads if the floor has one
            for v in vs:
                x, y = v[1], h[1]
                if h[2] <= x <= h[3] and v[2] <= y <= v[3]:
                    d = min(math.hypot(p.x - x, p.y - y) for p in g.players)
                    if 480 < d < 1100 and (best is None or d < best[0]):
                        best = (d, x, y, 'h')
        if best is not None:
            return best[1], best[2], best[3]
        p = random.choice(g.players)
        for l in ev.lanes:                                # else a stretch of street
            o, c, a, b = l
            for _ in range(8):
                s = random.uniform(a + 300, b - 300) if b - a > 700 else (a + b) / 2
                x, y = (s, c) if o == 'h' else (c, s)
                d = min(math.hypot(q.x - x, q.y - y) for q in g.players)
                if 480 < d < 1100:
                    return x, y, o
        pos = ev.out_spot(520, 900, C.OUTDOOR_TILES, around=p)      # else any open ground out of sight
        if pos is None:
            return None
        o = 'h' if all(g.world.tile(int((pos[0] + k * 150) // T), int(pos[1] // T)) in C.OUTDOOR_TILES for k in (-1, 1)) else 'v'
        return pos[0], pos[1], o

    def start_war(self, inc):
        g = self.g
        ev = self.ev
        site = self.war_site()
        if site is None:
            return False
        x, y, o = site
        k = 4 + (1 if g.floor >= 3 else 0) + (1 if g.floor >= 7 else 0)       # 4-6 per side
        ga = next((q for q in self.gangs if q['job'] == 'taken'), None) or self.gangs[0]
        gb = None
        if g.floor < 7:
            gb = next((q for q in self.gangs if q is not ga), None)
        sides = []
        for si, gang in enumerate((ga, gb)):
            sgn = -1 if si == 0 else 1
            crew = []
            for i in range(k):
                ox, oy = sgn * (300 + (i // 2) * 34), ((i % 2) * 2 - 1) * 26 + (i // 2 % 2) * 8
                px, py = (x + ox, y + oy) if o == 'h' else (x + oy, y + ox)
                if gang is not None:
                    kind = 'gunner' if i % 3 == 1 else 'thug'
                else:
                    kind = 'heavy' if (i == 0 and g.floor >= 5) else 'guard'
                n = ev.spawn(kind, px, py, 'idle', war=True, war_side=si, ev_speed=0.9)
                n.dmg *= WAR_DMG                         # a long, readable street fight instead of a ten-second massacre
                n.maxhp = n.hp = n.maxhp * WAR_HP
                if gang is not None:
                    n.gang = gang
                    if si == 1:
                        n.faction = 'corp'                # rivals: bullets and blades of the two sides only hit each other this way
                    if i == 0:
                        n.add_affix('panzer')
                        n.name = 'Anführer der ' + gang['name']
                gx, gy = (x + sgn * 120 + oy * 0.4, y + oy * 1.6) if o == 'h' else (x + oy * 1.6, y + sgn * 120 + oy * 0.4)
                n.ev_goal = (gx, gy)
                n.war_from = (px, py)
                crew.append(n)
            sides.append(crew)
        self.war = inc
        self.war_done = True
        self.war_soon = False
        names = (ga['name'], gb['name'] if gb is not None else 'Konzern-Sicherheit')
        inc.update(x=x, y=y, o=o, a=sides[0], b=sides[1], ga=ga, gb=gb, state=0, t2=0.0, cops=[], names=names, said=0.0)
        p = g.players[0]
        g.toast('Bandenkrieg in der %s! %s gegen %s - %s.' % (self.street, names[0], names[1], ev.compass(p, x, y)), (255, 170, 90))
        g.sfx('alert', None, None, 0.6)
        return True

    def update_war(self, inc, dt):
        """returns False when the war (and its aftermath) is over"""
        g = self.g
        ev = self.ev
        a = [n for n in inc['a'] if not n.dead]
        b = [n for n in inc['b'] if not n.dead]
        st = inc['state']
        if st == 0:
            if g.time - inc['said'] > 6.0 and (a or b):
                inc['said'] = g.time
                sp = random.choice(a + b)
                if getattr(sp, 'gang', None) is not None and sp.bark is None:
                    sp.bark = [random.choice(LINES['war']), 2.4]
            if a and b and inc['t'] > 12 and not g.near_player(inc['x'], inc['y'], 700):
                inc['far_t'] = inc.get('far_t', 0.0) + dt      # nobody watches: the fight goes on anyway, one falls every few seconds
                if inc['far_t'] > 5.0:
                    inc['far_t'] = 0.0
                    side = a if (random.random() < 0.5) == (len(a) >= len(b)) or len(b) <= 1 and len(a) > 1 else b
                    n = random.choice(side)               # falls unseen: a body and a few credits for whoever comes by later
                    n.dead = True
                    try:
                        import gfx
                        g.world.stamp(gfx.corpse(n.kind), n.x, n.y)
                        g.drop_credits(n.x, n.y, random.randint(4, 12))
                    except Exception as e:
                        print('gangs: far kill failed', repr(e))
            if (not a or not b) and 'over_t' not in inc:
                inc['over_t'] = inc['t'] + 4.0
            if inc['t'] > WAR_FIGHT_MAX or inc['t'] > inc.get('over_t', 1e9):
                inc['state'] = 1
                inc['t2'] = 0.0
                self.war_result(inc, a, b)
                for n in a + b:                           # whoever is left runs from the sirens
                    n.gang_flee = True
                    if getattr(n, 'gang', None) is not None:
                        n.faction = 'gang'
                        if n.bark is None and random.random() < 0.5:
                            n.bark = [random.choice(LINES['flee']), 2.4]
                    n.target = None
                    n.state = 'calm'
                    n.windup = 0.0
                    n.ev_goal = getattr(n, 'war_from', None)
                    n.ev_speed = 1.25
                    ev.retire(n)
                self.call_police(inc)
            return True
        inc['t2'] += dt
        if st == 1:
            cops = [n for n in inc['cops'] if not n.dead]
            if inc['t2'] > WAR_POLICE_STAY + 10 or (inc['t2'] > 12 and inc.get('arrived') and g.time - inc['arrived'] > WAR_POLICE_STAY):
                inc['state'] = 2
                inc['t2'] = 0.0
                for n in a + b:
                    if not n.dead and not g.near_player(n.x, n.y, 520):
                        n.dead = True
                        n._ev_seen = True
                        n.ev_goal = (n.x, n.y)
                if cops and ev.stars <= 0:
                    ev.stand_down(only=cops)
            return True
        if inc['t2'] > 6.0:
            self.war = None
            return False
        return True

    def war_result(self, inc, a, b):
        g = self.g
        ga = inc['ga']
        win = len(a) > len(b)
        x, y = inc['x'], inc['y']
        g.drop_credits(x, y, 40 + 15 * g.floor)           # the war chest stays on the street: loot for whoever dares
        g.add_pickup(g.random_weapon(1), x + 30, y + 10)
        g.add_pickup('ammo', x - 30, y + 10)
        if ga.get('job') == 'taken':
            ga['job'] = 'done'
            if win:
                r = self.war_reward()
                g.credits += r
                g.total_credits += r
                g.sfx('mission_done', None, None, 0.7)
                g.toast('Die %s haben gewonnen: +%d Credits. Die Polizei rückt an!' % (ga['name'], r), (255, 220, 120))
            else:
                g.toast('Die %s haben verloren - kein Lohn. Die Polizei rückt an!' % ga['name'], (255, 170, 120))
        else:
            g.toast('Bandenkrieg vorbei - die Polizei rückt an. Die Kriegskasse liegt noch da.', (255, 200, 120))

    def call_police(self, inc):
        """the police arrives LATE and as a convoy (two cars in a column); without a street they walk in"""
        g = self.g
        ev = self.ev
        x, y = inc['x'], inc['y']
        room = max(0, min(4, 6 - ev.event_cops()))
        if room <= 0 or ev.stars > 0:
            return

        def unload(v, inc=inc):
            k = min(v.get('n_cops', 2), 6 - ev.event_cops())
            for i in range(k):
                off = random.choice((-46, 46))
                along = random.uniform(-40, 40)
                px, py = (v['x'] + along, v['y'] + off) if v['o'] == 'h' else (v['x'] + off, v['y'] + along)
                n = ev.spawn('cop', px, py, 'idle', ev_cop=True, ev_car=v, ev_speed=0.9)
                n.ev_goal = (inc['x'] + random.uniform(-90, 90), inc['y'] + random.uniform(-60, 60))
                v['crew'].append(n)
                inc['cops'].append(n)
                if i == 0 and 'arrived' not in inc:
                    n.say('cop_calm', 1, True)
            if k > 0:
                v['hold'] = True
            inc.setdefault('arrived', g.time)
        lane = ev.lane_for(x, y, 700)
        vs = ev.send_column([('police', (room + 1) // 2), ('police', room // 2)], x, y, lane, unload) if lane is not None else []
        if vs:
            g.sfx('siren_far', None, None, 0.5)
            return
        pos = ev.edge_spot(g.players[0])
        if pos is None:
            return
        for i in range(min(3, room)):
            n = ev.spawn('cop', pos[0] + random.uniform(-40, 40), pos[1] + random.uniform(-40, 40), 'idle', ev_cop=True, ev_origin=pos, ev_speed=1.0)
            n.ev_goal = (x + random.uniform(-90, 90), y + random.uniform(-60, 60))
            inc['cops'].append(n)
        inc['arrived'] = g.time + 8.0

    # ------------------------------------------------------------------------------------------ drawing
    def draw_ground(self, g, v):
        fr, gl = v.frame, v.glow
        cx, cy = v.camx, v.camy
        for gang in self.gangs:
            x = gang['x']
            if x is None:
                continue
            y = gang['y']
            if x - cx < -320 or x - cx > v.vw + 320 or y - cy < -320 or y - cy > v.vh + 320:
                continue
            for (tx, ty, i) in gang['tags']:
                s = _tag(gang['col'], i)
                fr.blit(s, (tx - cx - 23, ty - cy - 15))
            if gang['state'] == 'warn':                   # the line you crossed: a calm pulsing ring while they count
                f = 0.55 + 0.45 * math.sin(g.time * 5.0)
                col = tuple(int(c * (0.35 + 0.4 * f)) for c in gang['col'])
                r = TERRITORY
                pygame.draw.ellipse(gl, col, (x - cx - r, y - cy - r * 0.85, r * 2, r * 1.7), 3)

    def draw_top(self, g, v):
        fr, gl = v.frame, v.glow
        cx, cy = v.camx, v.camy
        for gang in self.gangs:
            x = gang['x']
            if x is None:
                continue
            for (fx, fy) in gang['flags']:
                px, py = fx - cx, fy - cy
                if -40 < px < v.vw + 40 and -20 < py < v.vh + 90:
                    fr.blit(_flag(gang['col']), (px - 5, py - 74))
                    pygame.draw.circle(gl, tuple(c // 3 for c in gang['col']), (int(px + 12), int(py - 60)), 9)
        for n in g.active:                                # colours: bandana + sash on every member
            gang = getattr(n, 'gang', None)
            if gang is None or n.dead:
                continue
            px, py = n.x - cx, n.y - cy
            if not (-30 < px < v.vw + 30 and -10 < py < v.vh + 70):
                continue
            col = gang['col']
            dark = (col[0] // 2, col[1] // 2, col[2] // 2)
            pygame.draw.rect(fr, dark, (px - 8, py - 47, 16, 5))
            pygame.draw.rect(fr, col, (px - 7, py - 46, 14, 3))
            pygame.draw.line(fr, col, (px - 6, py - 31), (px + 6, py - 19), 3)
            pygame.draw.rect(gl, tuple(c // 3 for c in col), (px - 7, py - 46, 14, 3))
            if getattr(n, 'gang_leader', False) and n.bark is None and gang['state'] != 'hostile' and g.near_player(n.x, n.y, 330):
                s = self.labels.get(n.name)
                if s is None:
                    import game as GM
                    s = self.labels[n.name] = GM.text_surf(n.name, 11, col)
                gl.blit(s, (px - s.get_width() // 2, py - 96))
