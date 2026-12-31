# ALTBESTAND, nicht mehr ausführen: Die Quelle ist unity/Content (siehe README.md in diesem Ordner).
"""Exportiert geprüfte Level-Varianten der Python-Vorlage als JSON (Beschreibung: unity/docs/levelformat.md).

Aufruf:  PY -I export_level.py <VORLAGE> <ZIELORDNER> [--ebenen 1-10] [--varianten 5] [--roh <ORDNER>] [--protokoll <DATEI>]
  <VORLAGE>     Ordner der Python-Vorlage (wird nur gelesen)
  <ZIELORDNER>  z. B. unity/Content/levels
  --roh         schreibt zusätzlich props.json, tiles.json und doors.json (z. B. unity/export/roh/welt)
  --protokoll   schreibt Seeds, Reparaturen, Verwerfungen und Laufzeiten als JSON (Grundlage des Exportberichts)

Ablauf je Karte: Generator der Vorlage -> Möbel mit den echten Körpern prüfen und notfalls entfernen -> Figuren, die in
Möbeln stehen, versetzen -> Dienste und Gang-Ecken mit festem Zufall platzieren -> alles prüfen -> schreiben.
Das Spiel selbst (Game-Objekt) wird nicht gestartet; aus game.py kommen nur die Tabellen.
"""
import argparse
import json
import math
import os
import random
import re
import sys
import time
from pathlib import Path

sys.dont_write_bytecode = True
os.environ['SDL_VIDEODRIVER'] = 'dummy'
os.environ['SDL_AUDIODRIVER'] = 'dummy'

T = 48                    # Kachel in Pixeln
STEP = 4                  # Rasterweite der Flutfüllung in Pixeln
EPS = 1e-6
CHECK_R = 12.0            # Prüfradius: Laufradius der Brüder (0,8 x 13 = 10,4) plus Reserve, damit kein Haarspalt als Weg zählt
SPAWN_R = 13.0            # Körperradius der Brüder am Startpunkt
NEAR = 40.0               # so nah muss man an ein Ziel herankommen (das Spiel erlaubt weniger als 62)
MAX_REMOVALS = 12         # mehr Reparaturen je Karte: Seed verwerfen
ROOM_SHARE = 0.7          # so viel der freien Fläche eines Raums muss man ohne Zerstören betreten können
MAX_SEEDS = 60            # so viele Seeds je Ebene höchstens versuchen
THEMES = ('unterstadt', 'neon_basar', 'frosthafen', 'konzernviertel', 'nordpol_tower')
TILE_IDS = {0: ('void', '_'), 1: ('street', '='), 2: ('sidewalk', '.'), 3: ('snow', '*'), 4: ('ice', 'i'),
            5: ('floor_home', 'h'), 6: ('floor_bar', 'b'), 7: ('floor_shop', 's'), 8: ('floor_office', 'o'),
            9: ('floor_lab', 'l'), 10: ('floor_vault', 'v'), 11: ('floor_factory', 'f'), 12: ('rubble', 'r'),
            20: ('wall', '#'), 21: ('wall_steel', 'X'), 22: ('window', 'W'), 23: ('door', 'D'),
            24: ('door_locked', 'L'), 25: ('door_open', 'O')}
KEEP = ('pedestal', 'xmas_tree', 'snowman', 'safe', 'mainframe', 'elevator', 'gift', 'cell_door')   # nie entfernen
STATION_PROPS = ('vending', 'atm', 'terminal')
ELITE_KINDS = ('thug', 'gunner', 'guard', 'heavy', 'ninja', 'drone')
LATE_ELITE_KINDS = ELITE_KINDS + ('elfbot',)

G = L = C = D = W = EG = DI = SWD = None      # Module der Vorlage, siehe load_template


def load_template(folder):
    """Bindet die Vorlage nur lesend ein (Regelmodule und Tabellen, kein Fenster, kein Ton)."""
    global G, L, C, D, W, EG, DI, SWD
    sys.path.insert(0, str(Path(folder).resolve()))
    import const, data, districts, events_gangs, game, levelgen, sprites_world, world
    G, L, C, D, W, EG, DI, SWD = game, levelgen, const, data, world, events_gangs, districts, sprites_world


class Reject(Exception):
    """Dieser Seed ist nicht verwendbar; der Text nennt den Grund."""


# ---------------------------------------------------------------- Geometrie
def rect_dist(x, y, r):
    return math.hypot(x - min(max(x, r[0]), r[0] + r[2]), y - min(max(y, r[1]), r[1] + r[3]))


def body(p):
    """Standfläche eines Möbels als (x, y, w, h) in Pixeln oder None."""
    f = G.PROP_FOOTPRINT.get(p['kind'])
    if f is None or p['kind'] in W.NONBLOCK_PROPS:
        return None
    return p['x'] * T - f[0] / 2, p['y'] * T + f[2] - f[1] / 2, float(f[0]), float(f[1])


class Grid:
    """Freiraumkarte einer Karte: Raster aus Punkten alle 4 px, frei für einen Kreis mit gegebenem Radius."""

    def __init__(self, level):
        self.lv = level
        self.tiles, self.w, self.h = level['tiles'], level['w'], level['h']
        self.nx, self.ny = self.w * T // STEP + 1, self.h * T // STEP + 1
        self.base, self.flood = {}, {}

    def dirty(self):
        self.flood.clear()

    def stamp(self, mask, rect, r):
        x0, x1 = max(0, math.ceil((rect[0] - r) / STEP)), min(self.nx - 1, int((rect[0] + rect[2] + r) // STEP))
        for j in range(max(0, math.ceil((rect[1] - r) / STEP)), min(self.ny - 1, int((rect[1] + rect[3] + r) // STEP)) + 1):
            dy = max(rect[1] - j * STEP, 0.0, j * STEP - rect[1] - rect[3])
            if dy >= r - EPS:
                continue
            reach = math.sqrt(max(0.0, (r - EPS) ** 2 - dy * dy))
            a = max(x0, math.floor((rect[0] - reach) / STEP) + 1)
            b = min(x1, math.ceil((rect[0] + rect[2] + reach) / STEP) - 1)
            if b >= a:
                mask[j][a:b + 1] = b'\0' * (b - a + 1)

    def solid(self, tx, ty, locked):
        t = self.tiles[ty][tx]
        return t in (0, 20, 21, 22) or (locked and t == 24)

    def labels(self, r, locked=False, flying=False):
        """(Zusammenhangsnummern je Zeile, Vertreter): 0 = gesperrt. Türen und Zellentüren gelten als offen."""
        key = (r, locked, flying)
        if key in self.flood:
            return self.flood[key]
        if (r, locked) not in self.base:
            m = [bytearray(b'\1') * self.nx for _ in range(self.ny)]
            for ty in range(self.h):
                tx = 0
                while tx < self.w:
                    run = tx
                    while run < self.w and self.solid(run, ty, locked):
                        run += 1
                    if run > tx:
                        self.stamp(m, (tx * T, ty * T, (run - tx) * T, T), r)
                    tx = run + 1
            self.base[(r, locked)] = m
        mask = [bytearray(row) for row in self.base[(r, locked)]]
        if not flying:
            for p in self.lv['props']:
                b = body(p)
                if b and p['kind'] != 'cell_door':
                    self.stamp(mask, b, r)
        self.flood[key] = label(mask, self.nx)
        return self.flood[key]

    def comp(self, x, y, r, locked=False, flying=False):
        """Zusammenhangsgebiet am nächsten Rasterpunkt, 0 = nicht frei."""
        i, j = round(x / STEP), round(y / STEP)
        if not (0 <= i < self.nx and 0 <= j < self.ny):
            return 0
        lab, root = self.labels(r, locked, flying)
        return root[lab[j][i]]

    def line_free(self, x0, y0, x1, y1):
        """Keine Wand und kein Fenster zwischen zwei Punkten."""
        n = max(1, int(math.hypot(x1 - x0, y1 - y0) // 3))
        return not any(self.solid(int((x0 + (x1 - x0) * k / n) // T), int((y0 + (y1 - y0) * k / n) // T), False)
                       for k in range(n + 1))

    def access(self, target, main, near=NEAR, r=CHECK_R, locked=False):
        """Nächster begehbarer Punkt neben einem Rechteck, mit freier Linie dorthin; sonst None."""
        lab, root = self.labels(r, locked)
        best = None
        for j in range(max(0, math.ceil((target[1] - near) / STEP)), min(self.ny - 1, int((target[1] + target[3] + near) // STEP)) + 1):
            for i in range(max(0, math.ceil((target[0] - near) / STEP)), min(self.nx - 1, int((target[0] + target[2] + near) // STEP)) + 1):
                if root[lab[j][i]] != main:
                    continue
                x, y = i * STEP, j * STEP
                d = rect_dist(x, y, target)
                if d <= near and (best is None or d < best[0]):
                    cx, cy = min(max(x, target[0]), target[0] + target[2]), min(max(y, target[1]), target[1] + target[3])
                    if self.line_free(x, y, cx, cy):
                        best = (d, x, y)
        return best


def label(mask, nx):
    """Zusammenhangsgebiete zeilenweise über Läufe bestimmen (Vierer-Nachbarschaft)."""
    root, out, prev = [0], [], []

    def find(a):
        while root[a] != a:
            root[a] = root[root[a]]
            a = root[a]
        return a

    for row in mask:
        cur, line, a = [], [0] * nx, row.find(1)
        while a >= 0:
            b = row.find(0, a)
            b = nx if b < 0 else b
            root.append(len(root))
            n = len(root) - 1
            for c, d, m in prev:
                if c < b and d > a:
                    ra, rb = find(m), find(n)
                    root[max(ra, rb)] = min(ra, rb)
            line[a:b] = [n] * (b - a)
            cur.append((a, b, n))
            a = row.find(1, b)
        out.append(line)
        prev = cur
    return out, [find(k) for k in range(len(root))]


# ---------------------------------------------------------------- Prüfung und Reparatur
def room_rect(r):
    return tuple(v * T for v in r['rect'])


def in_room(r, x, y):
    a = room_rect(r)
    return a[0] <= x < a[0] + a[2] and a[1] <= y < a[1] + a[3]


def main_comp(g, locked=False):
    s = g.lv['start']
    return g.comp(s[0] * T, s[1] * T, CHECK_R, locked)


def targets(level):
    """Alles, was ohne Zerstören erreichbar sein muss: (Name, Art, Objekt)."""
    tags = {m['tag'] for m in level['missions']}
    out = [('Aufzug', 'point', (level['exit'][0] * T, level['exit'][1] * T))]
    for p in level['props']:
        if p['tag'] in tags and p['kind'] != 'cell_door':
            out.append(('Auftragsziel %s' % p['kind'], 'prop', p))
        elif p['kind'] in STATION_PROPS + ('xmas_tree',):
            out.append(('Station %s' % p['kind'], 'prop', p))
    for n in level['npcs']:
        if n['tag'] in tags or n['kind'] == 'merchant' or n['drops'] == 'keycard':
            out.append(('Figur %s' % n['kind'], 'npc', n))
    for r in level['rooms']:
        if r['kind'] != 'secret':
            out.append(('Raum %d (%s)' % (r['id'], r['kind']), 'room', r))
    secret = [r for r in level['rooms'] if r['kind'] == 'secret']
    for it in level['items']:
        if not any(in_room(r, it['x'] * T, it['y'] * T) for r in secret):
            out.append(('Ware/Fund %s' % it['kind'], 'item', it))
    return out


def reached(g, kind, o, main):
    if kind == 'point':
        return g.comp(o[0], o[1], CHECK_R) == main
    if kind == 'prop':
        return g.access(body(o), main) is not None
    if kind == 'room':
        lab, root = g.labels(CHECK_R)
        x, y, w, h = room_rect(o)
        got = [root[lab[j][i]] for j in range((y + 12) // STEP, (y + h - 8) // STEP) for i in range((x + 12) // STEP, (x + w - 8) // STEP)]
        return got.count(main) >= max(1, ROOM_SHARE * sum(1 for v in got if v))
    near = 24.0 if kind == 'item' else NEAR
    return g.access((o['x'] * T, o['y'] * T, 0, 0), main, near) is not None


def anchor(kind, o):
    if kind == 'point':
        return o
    if kind == 'room':
        x, y, w, h = room_rect(o)
        return x + w / 2, y + h / 2
    return o['x'] * T, o['y'] * T


def repair(g, notes):
    """Entfernt so wenig Möbel wie möglich, bis jedes Pflichtziel erreichbar ist."""
    lv = g.lv
    todo = targets(lv)
    for name, kind, o in todo:
        if reached(g, kind, o, main_comp(g)):
            continue
        ax, ay = anchor(kind, o)
        tags = {m['tag'] for m in lv['missions']}
        cand = [p for p in lv['props'] if p is not o and p['tag'] not in tags and p['kind'] not in KEEP and body(p)
                and math.hypot(p['x'] * T - ax, p['y'] * T - ay) < 420]
        cand.sort(key=lambda p: (kind == 'room' and p['room'] != o['id'], p['kind'] in STATION_PROPS + ('bar_counter',),
                                 math.hypot(p['x'] * T - ax, p['y'] * T - ay)))
        gone = []

        def without(ps):
            keep = lv['props']
            lv['props'] = [p for p in keep if not any(p is q for q in ps)]
            g.dirty()
            ok = reached(g, kind, o, main_comp(g))
            lv['props'] = keep
            g.dirty()
            return ok
        single = next((p for p in cand[:16] if without([p])), None)
        if single is not None:
            gone = [single]
        else:
            for p in cand[:24]:
                gone.append(p)
                if without(gone):
                    break
            else:
                raise Reject('%s nicht erreichbar, auch ohne Möbel in der Nähe' % name)
            for p in list(gone):                      # nicht Nötiges wieder hinstellen
                rest = [q for q in gone if q is not p]
                if without(rest):
                    gone = rest
        lv['props'] = [p for p in lv['props'] if not any(p is q for q in gone)]
        g.dirty()
        for p in gone:
            notes.append({'removed': p['kind'], 'tileX': int(p['x']), 'tileY': int(p['y']), 'blocked': name})
        if len(notes) > MAX_REMOVALS:
            raise Reject('mehr als %d Reparaturen nötig' % MAX_REMOVALS)
    bad = [name for name, kind, o in targets(lv) if not reached(g, kind, o, main_comp(g))]
    if bad:
        raise Reject('nach Reparatur nicht erreichbar: ' + ', '.join(bad[:3]))


def spot(g, x, y, r, taken=(), room=None, far=260, flying=False, outdoor=False):
    """Nächster Platz, an dem eine Figur frei steht und die Brüder sie erreichen."""
    lab, root = g.labels(r, flying=flying)
    lab2, root2 = g.labels(CHECK_R, flying=flying)
    main, best = main_comp(g), None
    main = g.comp(g.lv['start'][0] * T, g.lv['start'][1] * T, CHECK_R, flying=flying)
    own = g.comp(g.lv['start'][0] * T, g.lv['start'][1] * T, r, flying=flying)
    n = int(far // 8)
    for dj in range(-n, n + 1):
        for di in range(-n, n + 1):
            px, py = round(x / STEP) * STEP + di * 8, round(y / STEP) * STEP + dj * 8
            i, j = px // STEP, py // STEP
            if not (0 <= i < g.nx and 0 <= j < g.ny) or not lab[j][i] or root2[lab2[j][i]] != main:
                continue
            tile = g.tiles[py // T][px // T] if py < g.h * T and px < g.w * T else 0
            if tile in (23, 24, 25) or (room is not None and not in_room(room, px, py)) or (outdoor and tile not in C.OUTDOOR_TILES):
                continue
            if any(math.hypot(px - a, py - b) < 34 for a, b in taken):
                continue
            d = math.hypot(px - x, py - y) + (0 if root[lab[j][i]] == own else 1000)
            if best is None or d < best[0]:
                best = (d, px, py)
    return best and (best[1], best[2])


def nav_radius(kind):
    return D.NPCS[kind]['radius'] * 0.75


def settle_npcs(g, moved):
    """Versetzt Figuren, die in Möbeln stecken oder unerreichbar stehen, und bereinigt Wachrouten."""
    lv = g.lv
    rooms = {r['id']: r for r in lv['rooms']}
    out, taken = [], []
    for n in lv['npcs']:
        x, y = n['x'] * T, n['y'] * T
        fly, r = D.NPCS[n['kind']]['flying'], nav_radius(n['kind'])
        main = g.comp(lv['start'][0] * T, lv['start'][1] * T, CHECK_R, flying=fly)
        own = g.comp(lv['start'][0] * T, lv['start'][1] * T, r, flying=fly)
        boss = n['kind'] in C.BOSS_FLOORS.values()
        ok = g.comp(x, y, r, flying=fly) and g.comp(x, y, CHECK_R, flying=fly) == main
        if not ok or (not boss and g.comp(x, y, r, flying=fly) != own):
            p = spot(g, x, y, r, taken, rooms.get(n['room']), flying=fly, outdoor=n['room'] is None)
            if p is None:
                if n['tag'] or n['drops'] or n['kind'] == 'merchant':
                    raise Reject('kein Platz für %s' % n['kind'])
                moved.append({'dropped': n['kind']})
                continue
            if p != (x, y):
                moved.append({'moved': n['kind'], 'distancePx': round(math.hypot(p[0] - x, p[1] - y))})
            x, y = p
        n['px'], n['py'] = x, y
        comp = g.comp(x, y, r, flying=fly)
        n['route'] = [(a * T, b * T) for a, b in n['patrol'] if g.comp(a * T, b * T, r, flying=fly) == comp]
        n['beh'] = n['behavior']
        if n['beh'] == 'patrol' and len(n['route']) < 2:
            n['beh'], n['route'] = 'guard', []
        taken.append((x, y))
        out.append(n)
    lv['npcs'] = out


# ---------------------------------------------------------------- Dienste, Gangs, Elite (die Vorlage würfelt sie beim Laden)
class Extras:
    """Ergänzt, was in der Vorlage erst das laufende Spiel platziert: Bar, Doc, Händler, Gang-Ecken, Elite."""

    def __init__(self, g, seed):
        self.g, self.lv, self.floor = g, g.lv, g.lv['floor']
        self.rng = random.Random('extras-%d-%d' % (self.floor, seed))
        self.zones, self.stations = [], []
        self.boss_floor = self.floor in C.BOSS_FLOORS

    def add(self, kind, x, y, room=None, beh='idle', far=260, **more):
        taken = [(n['px'], n['py']) for n in self.lv['npcs']]
        p = spot(self.g, x, y, nav_radius(kind), taken, room, far, outdoor=room is None)
        if p is None:
            return None
        n = {'kind': kind, 'px': p[0], 'py': p[1], 'room': room['id'] if room else None, 'beh': beh, 'route': [],
             'drops': None, 'tag': None}
        n.update(more)
        self.lv['npcs'].append(n)
        return n

    def in_room(self, kind, room, **more):
        x, y, w, h = room_rect(room)
        return self.add(kind, self.rng.uniform(x + 20, x + w - 20), self.rng.uniform(y + 20, y + h - 20), room, **more)

    def outside(self, kind, lo, hi, around=None):
        sx, sy = around or (self.lv['start'][0] * T, self.lv['start'][1] * T)
        for _ in range(60):
            a, d = self.rng.uniform(0, math.tau), self.rng.uniform(lo, hi)
            x, y = sx + math.cos(a) * d, sy + math.sin(a) * d
            if 0 < x < self.g.w * T and 0 < y < self.g.h * T and self.g.tiles[int(y // T)][int(x // T)] == C.T_SIDEWALK \
                    and not self.indoor(x, y):
                n = self.add(kind, x, y, far=40)
                if n:
                    return n
        return None

    def indoor(self, x, y):
        return any(a <= x / T < a + w and b <= y / T < b + h for a, b, w, h in self.lv.get('indoor_rects', ()))

    def station(self, kind, n, slots=0):
        s = {'kind': kind, 'spawn': n}
        if slots:
            s['slots'] = []
            for i in range(slots):
                p = spot(self.g, n['px'] + (i - (slots - 1) / 2) * 66, n['py'] + 34, 8.0, [q for q in s['slots']],
                         self.rooms.get(n['room']), 160, outdoor=n['room'] is None)
                if p is None:
                    raise Reject('kein Platz für die Ware von %s' % kind)
                s['slots'].append(p)
        self.stations.append(s)

    def services(self):
        self.rooms = {r['id']: r for r in self.lv['rooms']}
        for r in self.lv['rooms']:
            r['use'] = {'shop': 'shop', 'bar': 'bar'}.get(r['kind'])
        self.station('shop', next(n for n in self.lv['npcs'] if n['kind'] == 'merchant'))
        if self.boss_floor:
            return
        bars = [r for r in self.lv['rooms'] if r['kind'] == 'bar' and not r['restricted']]
        fixer = merc = None
        for k, r in enumerate(bars):
            r['use'] = 'club' if k % 2 else 'bar'
            counters = [p for p in self.lv['props'] if p['kind'] == 'bar_counter' and p['room'] == r['id']]
            x, y, w, h = room_rect(r)
            c = counters[len(counters) // 2] if counters else None
            keeper = self.add('barkeeper', c['x'] * T if c else x + w / 2, c['y'] * T - T if c else y + h / 2, r)
            if keeper is None:
                raise Reject('kein Platz für den Barkeeper')
            self.station('bar', keeper)
            dj = self.in_room('dj', r)
            if dj:
                x0, y0 = max(x, dj['px'] - 1.5 * T), max(y, dj['py'] + 0.5 * T)
                x1, y1 = min(x + w, dj['px'] + 1.5 * T), min(y + h, dj['py'] + 2.5 * T)
                if x1 - x0 >= T and y1 - y0 >= T:
                    self.zones.append({'kind': 'danceFloor', 'rect': (x0, y0, x1 - x0, y1 - y0)})
            self.in_room('bouncer', r)
            for i in range(self.rng.randint(2, 3)):
                self.in_room('civilian', r, beh='wander' if i else 'idle', role='guest' if i else 'informant')
            if fixer is None:
                fixer = self.in_room('fixer', r)
            elif merc is None:
                merc = self.in_room('merc', r)
        fixer = fixer or self.outside('fixer', 200, 500)
        if merc is None and self.floor >= 2:
            merc = self.outside('merc', 250, 600)
        sx, sy = self.lv['start'][0], self.lv['start'][1]
        homes = [r for r in self.lv['rooms'] if r['kind'] == 'home' and not r['restricted'] and r['rect'][2] * r['rect'][3] >= 12]
        homes.sort(key=lambda r: -math.hypot(r['rect'][0] - sx, r['rect'][1] - sy))
        doc = dealer = None
        if homes:
            homes[0]['use'] = 'clinic'
            doc = self.in_room('streetdoc', homes[0])
        doc = doc or self.outside('streetdoc', 250, 700)
        if len(homes) > 1:
            homes[1]['use'] = 'weaponShop'
            dealer = self.in_room('dealer', homes[1])
            smith = self.in_room('armorer', homes[1])
        else:
            dealer = self.outside('dealer', 250, 700)
            smith = dealer and self.outside('armorer', 60, 160, (dealer['px'], dealer['py']))
        for kind, n, slots in (('fixer', fixer, 0), ('mercenary', merc, 0), ('doc', doc, 2), ('weaponDealer', dealer, 3),
                               ('armorer', smith, 0)):
            if n:
                self.station(kind, n, slots)
            elif kind in ('doc', 'weaponDealer'):
                raise Reject('kein Platz für %s' % kind)

    def gangs(self):
        """Bis zu zwei Gang-Ecken im Freien mit Feuerfass, Mitgliedern und Boss (Ebenen 1 bis 8 ohne Bossebene)."""
        if self.boss_floor or self.floor >= 9 or self.lv.get('indoor'):
            return
        lv, g = self.lv, self.g
        tree = next(p for p in lv['props'] if p['kind'] == 'xmas_tree')
        avoid = [(lv['start'][0] * T, lv['start'][1] * T, 620), (lv['exit'][0] * T, lv['exit'][1] * T, 380),
                 (tree['x'] * T, tree['y'] * T, 520)]
        avoid += [(n['px'], n['py'], 300) for n in lv['npcs']
                  if n['kind'] in ('merchant', 'hobo', 'reindeer', 'hostage', 'streetdoc', 'dealer')]
        avoid += [(a, b, 90) for n in lv['npcs'] for a, b in n['route']]          # Feuerfass nie auf eine Wachroute stellen
        used = {(int(p['x']), int(p['y'])) for p in lv['props']}
        corners = []
        for size, ok in ((5, (2, 3, 4)), (4, (2, 3, 4)), (5, (1, 2, 3, 4)), (4, (1, 2, 3, 4))):
            cand = [((tx + size / 2) * T, (ty + size / 2) * T) for ty in range(2, g.h - size - 2) for tx in range(2, g.w - size - 2)
                    if all(g.tiles[ty + j][tx + i] in ok and (tx + i, ty + j) not in used for j in range(size) for i in range(size))]
            self.rng.shuffle(cand)
            for c in cand:
                if len(corners) < 2 and all(math.hypot(c[0] - a, c[1] - b) >= r for a, b, r in avoid) \
                        and all(math.hypot(c[0] - o[0], c[1] - o[1]) > 760 for o in corners):
                    corners.append(c)
        for k, (x, y) in enumerate(corners):
            name, col = EG.GANGS[min(3, (self.floor - 1) // 2)][k]
            bx, by = int(x // T) + 0.5, int(y // T) + 0.5
            lv['props'].append({'kind': 'fire_barrel', 'x': bx, 'y': by, 'variant': 0, 'room': None, 'tag': None})
            g.dirty()
            group = 'gang%d' % (k + 1)
            a0 = math.atan2(lv['start'][1] * T - y, lv['start'][0] * T - x)
            count = 4 + (min(3, (self.floor + 1) // 2) if k == 0 else 0)
            for i in range(count):
                a, d = a0 + math.pi * 0.35 + i * (math.tau * 0.8 / count), self.rng.uniform(62, 100)
                n = self.add('gunner' if i % 5 in (1, 3) else 'thug', x + math.cos(a) * d, y + math.sin(a) * d * 0.8, far=120, group=group)
                if n:
                    n['facing'] = math.degrees(math.atan2(by * T - n['py'], bx * T - n['px'])) % 360
            px, py = x + math.cos(a0) * (EG.TERRITORY + 26), y + math.sin(a0) * (EG.TERRITORY + 26)
            inside = 0 < px < g.w * T and 0 < py < g.h * T and g.tiles[int(py // T)][int(px // T)] in C.OUTDOOR_TILES
            if not inside or not g.line_free(px, py, x, y):
                px, py = x + math.cos(a0) * 118, y + math.sin(a0) * 118
            boss = self.add('gunner' if self.floor >= 3 else 'thug', px, py, far=160, group=group, role='gangLeader', affixes=['panzer'])
            if boss is None:
                raise Reject('kein Platz für den Gang-Boss')
            boss['facing'] = math.degrees(a0) % 360
            self.zones.append({'kind': 'gangTerritory', 'group': group, 'name': name, 'color': col, 'circle': (x, y, EG.TERRITORY)})

    def elites(self):
        """Implantate, Panzerplatten und Cyberpsychos nach den Wahrscheinlichkeiten der Vorlage, aber fest gewürfelt."""
        rng, fl, lv = self.rng, self.floor, self.lv
        kinds = {m['tag']: m['type'] for m in lv['missions']}
        for n in lv['npcs']:
            n.setdefault('affixes', [])
            role = kinds.get(n['tag'])
            if role == 'kill':
                n['role'], n['affixes'] = 'target', [rng.choice(['schild', 'panzer', 'tarn'])]
            elif role in ('boss', 'rescue'):
                n['role'] = {'boss': 'boss', 'rescue': 'hostage'}[role]
            elif n['drops'] == 'keycard':
                n['role'] = 'keyholder'
            if n.get('role') in ('target', 'boss', 'gangLeader'):
                continue
            if n['kind'] in ELITE_KINDS and rng.random() < 0.04 + 0.012 * fl:
                n['affixes'] = [rng.choice(list(D.AFFIXES))]
        sx, sy = lv['start'][0] * T, lv['start'][1] * T
        count = 0 if fl < 2 or self.boss_floor or (fl == 2 and rng.random() < 0.3) else 1 if fl < 8 else 2
        cand = [n for n in lv['npcs'] if n['kind'] in ('thug', 'gunner', 'heavy', 'ninja', 'guard') and not n.get('role')
                and not n.get('group') and math.hypot(n['px'] - sx, n['py'] - sy) > 900]
        rng.shuffle(cand)
        for n in cand[:count]:
            weapon = D.NPCS[n['kind']]['weapon']
            ability = 'schockwelle' if n['kind'] == 'heavy' or weapon == 'shotgun' else \
                'mantis' if weapon and D.WEAPONS[weapon]['melee'] else \
                'hackkonter' if n['kind'] in ('guard', 'gunner') and rng.random() < 0.45 else 'sandevistan'
            pool = ['vampir', 'feuer', 'schild', 'frost'] + ([] if ability == 'mantis' else ['sprung'])
            n.update(role='psycho', psycho=ability, affixes=rng.sample(pool, 2), beh='wander', route=[])
        for n in lv['npcs']:
            if n.get('role') in ('target', 'boss', 'gangLeader', 'psycho') or n['affixes']:
                continue
            if n['kind'] in ('thug', 'gunner') and rng.random() < D.CALM['armor_chance'] + D.CALM['armor_floor'] * fl:
                n['plates'] = True
            elif fl >= 6 and n['kind'] in LATE_ELITE_KINDS and rng.random() < D.CALM['elite_late']:
                n['affixes'] = [rng.choice(['panzer', 'schild', 'feuer', 'frost', 'vampir'])]

    def early_weapon(self):
        """Ebenen 1 bis 3: eine freie Schusswaffe nahe am Start."""
        if self.floor > D.BAL['early_floors']:
            return
        pool = ['smg', 'shotgun'] if self.floor == 1 else ['smg', 'shotgun', 'rifle', 'snowgun', 'tesla', 'ricochet']
        sx, sy = self.lv['start'][0] * T, self.lv['start'][1] * T
        a = self.rng.uniform(0, math.tau)
        for i in range(36):
            d = (230, 170, 300)[i % 3]
            x, y = sx + math.cos(a + i // 3 * math.tau / 12) * d, sy + math.sin(a + i // 3 * math.tau / 12) * d
            if 0 < x < self.g.w * T and 0 < y < self.g.h * T and self.g.comp(x, y, 13.0) and self.g.line_free(sx, sy, x, y) \
                    and self.g.comp(x, y, CHECK_R) == main_comp(self.g):
                break
        else:
            x, y = spot(self.g, sx + 120, sy + 40, 12.0)
        x, y = round(x / STEP) * STEP, round(y / STEP) * STEP
        self.lv['items'].append({'kind': self.rng.choice(pool), 'x': x / T, 'y': y / T, 'price': 0})


def start_points(g):
    """Zwei freie Plätze nebeneinander am Start (die Vorlage sucht sie ebenso: 16 px links und rechts, sonst daneben)."""
    sx, sy = g.lv['start'][0] * T, g.lv['start'][1] * T
    out = []
    for want in (sx - 16, sx + 16):
        cand = [(math.hypot(sx + i * STEP - want, j * STEP), sx + i * STEP, sy + j * STEP) for i in range(-16, 17) for j in range(-16, 17)]
        for _d, x, y in sorted(cand):
            if penetration(g, x, y, SPAWN_R) == 0 and g.comp(x, y, CHECK_R) == main_comp(g) \
                    and all(math.hypot(x - a, y - b) >= 28 for a, b in out):
                out.append((x, y))
                break
        else:
            raise Reject('Startpunkt nicht frei')
    return out


# ---------------------------------------------------------------- Endprüfung
def verify(g, extras, starts):
    """Prüft die fertige Karte noch einmal vollständig; wirft Reject beim ersten Fehler."""
    lv, main = g.lv, main_comp(g)
    if not main:
        raise Reject('Start blockiert')
    for x, y in starts:
        if penetration(g, x, y, SPAWN_R) > 0 or g.comp(x, y, CHECK_R) != main:
            raise Reject('Startpunkt nicht frei')
    all_targets = targets(lv)
    for name, kind, o in all_targets:
        if kind == 'npc':
            o = {'x': o['px'] / T, 'y': o['py'] / T}
        if not reached(g, kind, o, main):
            raise Reject('Endprüfung: %s nicht erreichbar' % name)
    for s in extras.stations:
        n = s['spawn']
        for x, y in [(n['px'], n['py'])] + s.get('slots', []):
            if g.access((x, y, 0, 0), main) is None:
                raise Reject('Endprüfung: Station %s nicht erreichbar' % s['kind'])
    for n in lv['npcs']:
        fly = D.NPCS[n['kind']]['flying']
        if not g.comp(n['px'], n['py'], nav_radius(n['kind']), flying=fly):
            raise Reject('Endprüfung: %s steckt fest' % n['kind'])
        if any(not g.comp(a, b, nav_radius(n['kind']), flying=fly) for a, b in n['route']):
            raise Reject('Endprüfung: Wachroute von %s verstellt' % n['kind'])
        if not fly and g.comp(n['px'], n['py'], CHECK_R) != main:
            raise Reject('Endprüfung: %s nicht erreichbar' % n['kind'])
    sx, sy = lv['start'][0] * T, lv['start'][1] * T
    for n in lv['npcs']:
        if not n.get('group') and D.NPCS[n['kind']]['faction'] in ('gang', 'corp', 'law') and D.NPCS[n['kind']]['weapon'] \
                and math.hypot(n['px'] - sx, n['py'] - sy) < 11.5 * T:
            raise Reject('Endprüfung: Feind zu nah am Start')
    free = main_comp(g, locked=True)
    keys = [(n['px'], n['py']) for n in lv['npcs'] if n['drops'] == 'keycard']
    keys += [(i['x'] * T, i['y'] * T) for i in lv['items'] if i['kind'] == 'keycard']
    if any(24 in row for row in lv['tiles']) and not any(g.access((x, y, 0, 0), free, locked=True) for x, y in keys):
        raise Reject('keine Schlüsselkarte vor den verriegelten Türen')
    compare_with_template(g)
    objective = sum(1 for t in all_targets if t[0].startswith('Auftragsziel')) \
        + sum(1 for n in lv['npcs'] if n.get('role') in ('target', 'boss', 'hostage'))
    return {'startPoints': 2, 'elevator': True, 'objectiveTargets': objective,
            'stations': len(extras.stations) + sum(1 for p in lv['props'] if p['kind'] in STATION_PROPS),
            'rooms': sum(1 for r in lv['rooms'] if r['kind'] != 'secret'),
            'pickups': sum(1 for t in all_targets if t[1] == 'item'), 'spawns': len(lv['npcs']),
            'keycardWithoutLockedDoor': True, 'roomShareReachable': ROOM_SHARE, 'checkRadiusPx': CHECK_R, 'gridPx': STEP, 'reachPx': NEAR}


def penetration(g, x, y, r):
    """Eindringtiefe wie in world.py, mit geschlossenen Wänden, offenen Türen und offener Zellentür."""
    pen = 0.0
    for ty in range(int((y - r) // T), int((y + r) // T) + 1):
        for tx in range(int((x - r) // T), int((x + r) // T) + 1):
            if not (0 <= tx < g.w and 0 <= ty < g.h) or g.solid(tx, ty, False):
                pen = max(pen, r - rect_dist(x, y, (tx * T, ty * T, T, T)))
    for p in g.lv['props']:
        b = body(p)
        if b and p['kind'] != 'cell_door':
            pen = max(pen, r - rect_dist(x, y, b))
    return max(0.0, pen)


def compare_with_template(g):
    """Vergleicht die Freiraumkarte an 600 Punkten mit der echten Kollision der Vorlage (World.box_free)."""
    w = W.World.__new__(W.World)                  # ohne Konstruktor: der würde Grafik backen
    w.w, w.h, w.pw, w.ph = g.w, g.h, g.w * T, g.h * T
    w.tiles = [[25 if t in (23, 24) else t for t in row] for row in g.tiles]
    w.block = [[0] * g.w for _ in range(g.h)]
    w.prop_rects, w.prop_blocks, w._nav_cache = {}, {}, {}
    owners = []
    for p in g.lv['props']:
        b = body(p)
        if b and p['kind'] != 'cell_door':
            owners.append(dict(p))
            for ty in range(int(b[1] // T), int((b[1] + b[3] - EPS) // T) + 1):
                for tx in range(int(b[0] // T), int((b[0] + b[2] - EPS) // T) + 1):
                    w.prop_rects.setdefault((tx, ty), []).append((owners[-1], b))
    rng = random.Random(7)
    lab, _root = g.labels(CHECK_R)
    for _ in range(600):
        i, j = rng.randrange(12, g.nx - 12), rng.randrange(12, g.ny - 12)
        if bool(lab[j][i]) != w.box_free(i * STEP, j * STEP, CHECK_R):
            raise RuntimeError('Prüfer und Vorlage widersprechen sich bei (%d, %d)' % (i * STEP, j * STEP))


# ---------------------------------------------------------------- Ausgabe
def num(v):
    v = round(float(v), 2)
    return int(v) if v == int(v) else v


def hexcol(c):
    return '#%02x%02x%02x' % tuple(int(v) for v in c[:3])




def door_entries(lv, prop_ids):
    out, entr = [], {tuple(e['pos']): e for e in lv.get('entrances', ())}
    room_at = {(x, y): r['id'] for r in lv['rooms'] for y in range(r['rect'][1], r['rect'][1] + r['rect'][3])
               for x in range(r['rect'][0], r['rect'][0] + r['rect'][2])}
    kinds = {r['id']: r['kind'] for r in lv['rooms']}
    cell = {}
    for p in lv['props']:
        if p['kind'] == 'cell_door':
            cell[(int(p['x']), int(p['y']))] = prop_ids[id(p)]
    for y, row in enumerate(lv['tiles']):
        for x, t in enumerate(row):
            if t not in (23, 24):
                continue
            if (x, y) in entr:
                wall = 'horizontal' if entr[(x, y)]['out'][0] == x else 'vertical'
            else:
                wall = 'vertical' if lv['tiles'][y - 1][x] in W.SOLID or lv['tiles'][y + 1][x] in W.SOLID else 'horizontal'
            sides = [(x, y - 1), (x, y + 1)] if wall == 'horizontal' else [(x - 1, y), (x + 1, y)]
            rooms = [room_at[s] for s in sides if s in room_at]
            d = {'id': 'd%d' % (len(out) + 1), 'tileX': x, 'tileY': y, 'wall': wall, 'locked': t == 24, 'rooms': rooms}
            if (x, y) in entr:
                d['outsideTile'] = [int(v) for v in entr[(x, y)]['out']]
                d['front'] = bool(entr[(x, y)]['front'])
            if t == 24:
                d['leadsTo'] = next((k for k in ('vault',) if any(kinds[r] == k for r in rooms)), 'restricted')
            barrier = next((cell[s] for s in sides if s in cell), None)
            if barrier:
                d['leadsTo'], d['barrierProp'] = 'cell', barrier
            out.append(d)
    if len({d['barrierProp'] for d in out if 'barrierProp' in d}) != len(cell):
        raise Reject('Zellentür ohne zugehörige Tür')
    return out


def to_json(lv, extras, starts, seed, check, notes, moved):
    lv['props'].sort(key=lambda p: (p['y'], p['x'], p['kind']))
    lv['npcs'].sort(key=lambda n: (n['py'], n['px'], n['kind']))
    pid = {id(p): 'p%d' % (k + 1) for k, p in enumerate(lv['props'])}
    nid = {id(n): 'n%d' % (k + 1) for k, n in enumerate(lv['npcs'])}
    lamp_col, lamp_power, lamp_radius = DI.LAMP[lv['district']]
    props, lights, mission_tags = [], [], {m['tag'] for m in lv['missions']}
    for p in lv['props']:
        e = {'id': pid[id(p)], 'kind': p['kind'], 'xPx': num(p['x'] * T), 'yPx': num(p['y'] * T), 'rotationDeg': 0,
             'variant': p['variant'] % SWD._PROP_DEF[p['kind']][3]}
        if p['room'] is not None:
            e['room'] = p['room']
        if p['tag'] in mission_tags:
            e['tag'] = p['tag']
        props.append(e)
        light = G.PROP_LIGHT.get(p['kind'])
        if light:
            dx, dy, radius, col, power = light
            col = col or G.NEON_COLORS[p['variant'] % len(G.NEON_COLORS)]
            if p['kind'] == 'streetlamp':
                radius, col, power = lamp_radius, lamp_col, lamp_power
                if lv.get('indoor_rects') and not extras.indoor(p['x'] * T, p['y'] * T):
                    radius, power = int(radius * 0.85), power * 0.5
            base = p['y'] * T + (T if p['kind'] == 'elevator' else T * 0.4)
            lights.append({'prop': pid[id(p)], 'xPx': num(p['x'] * T + dx), 'yPx': num(base - 20 + dy), 'radiusPx': radius,
                           'color': hexcol(col), 'intensity': num(power)})
    spawns = []
    for n in lv['npcs']:
        e = {'id': nid[id(n)], 'kind': n['kind'], 'xPx': num(n['px']), 'yPx': num(n['py']),
             'faction': 'civil' if n['kind'] == 'reindeer' else 'psycho' if n.get('psycho') else D.NPCS[n['kind']]['faction'],
             'behavior': n['beh']}
        for key, val in (('room', n['room']), ('role', n.get('role')), ('group', n.get('group')), ('tag', n['tag']),
                         ('affixes', n['affixes']), ('armorPlates', n.get('plates')), ('psychoAbility', n.get('psycho')),
                         ('drops', n['drops']), ('patrolPx', [[num(a), num(b)] for a, b in n['route']])):
            if val or (key == 'room' and val is not None):
                e[key] = val
        if 'facing' in n:
            e['facingDeg'] = round(n['facing'])
        spawns.append(e)
    objectives = []
    for m in lv['missions']:
        objectives.append({'type': m['type'], 'tag': m['tag'], 'room': m['room'], 'title': m['title'],
                           'description': m['desc'].split(' Wege: ')[0].replace('Keycard', 'Schlüsselkarte'),
                           'props': [pid[id(p)] for p in lv['props'] if p['tag'] == m['tag'] and p['kind'] != 'cell_door'],
                           'spawns': [nid[id(n)] for n in lv['npcs'] if n['tag'] == m['tag']]})
        if not objectives[-1]['props'] + objectives[-1]['spawns']:
            raise Reject('Auftrag ohne Ziel')
    stations = []
    for s in extras.stations:
        n = s['spawn']
        e = {'kind': s['kind'], 'spawn': nid[id(n)], 'xPx': num(n['px']), 'yPx': num(n['py'])}
        if n['room'] is not None:
            e['room'] = n['room']
        if s.get('slots'):
            e['offerSlotsPx'] = [[num(a), num(b)] for a, b in s['slots']]
        stations.append(e)
    for p in lv['props']:
        if p['kind'] in STATION_PROPS:
            stations.append({'kind': p['kind'], 'prop': pid[id(p)], 'xPx': num(p['x'] * T), 'yPx': num(p['y'] * T)})
            if p['room'] is not None:
                stations[-1]['room'] = p['room']
    zones = [{'kind': 'start', 'xPx': num(lv['start'][0] * T), 'yPx': num(lv['start'][1] * T), 'radiusPx': 12 * T}]
    for z in extras.zones:
        e = {'kind': z['kind']}
        if 'circle' in z:
            e.update(group=z['group'], name=z['name'], color=hexcol(z['color']),
                     xPx=num(z['circle'][0]), yPx=num(z['circle'][1]), radiusPx=z['circle'][2])
        else:
            e.update(xPx=num(z['rect'][0]), yPx=num(z['rect'][1]), widthPx=num(z['rect'][2]), heightPx=num(z['rect'][3]))
        zones.append(e)
    rect_zones = [('safe', r['rect'], r['id']) for r in lv['rooms'] if r.get('use')]
    rect_zones += [(r['kind'], r['rect'], r['id']) for r in lv['rooms'] if r['kind'] in ('arena', 'secret')]
    rect_zones += [('lobby', r, None) for r in lv.get('indoor_rects', ())]
    for kind, r, room in rect_zones:
        e = {'kind': kind, 'xPx': r[0] * T, 'yPx': r[1] * T, 'widthPx': r[2] * T, 'heightPx': r[3] * T}
        if room is not None:
            e['room'] = room
        zones.append(e)
    rooms = []
    for r in lv['rooms']:
        e = {'id': r['id'], 'kind': r['kind'], 'tileRect': list(r['rect']), 'owner': r['owner'], 'restricted': bool(r['restricted'])}
        if r.get('use'):
            e['use'] = r['use']
        rooms.append(e)
    pickups = []
    for it in lv['items']:
        e = {'item': it['kind'], 'xPx': num(it['x'] * T), 'yPx': num(it['y'] * T)}
        if it['price']:
            e['priceCredits'] = it['price']
        if it['kind'] == 'credits':
            e['amount'] = 15 + 4 * lv['floor']
        pickups.append(e)
    ex, ey = lv['exit']
    hd = lv['handdesign']
    used = sorted({t for row in lv['tiles'] for t in row})
    return {
        'formatVersion': 1, 'floor': lv['floor'], 'name': lv['name'], 'district': lv['district'] + 1, 'theme': THEMES[lv['district']],
        'seed': seed, 'checked': True, 'check': check,
        'repairs': notes, 'movedSpawns': len([m for m in moved if 'moved' in m]),
        'droppedSpawns': len([m for m in moved if 'dropped' in m]),
        'widthTiles': lv['w'], 'heightTiles': lv['h'], 'tileSizePx': T, 'surroundings': lv['void_look'],
        'weather': {'outdoor': not lv['indoor'], 'roofedTileRects': [list(r) for r in lv.get('indoor_rects', ())]},
        'startPoints': [{'player': who, 'xPx': num(x), 'yPx': num(y)} for who, (x, y) in zip(('big', 'small'), starts)],
        'elevator': {'xPx': num(ex * T), 'yPx': num(ey * T), 'tileRect': [int(ex) - 1, int(ey) - 1, 2, 2],
                     'prop': next(pid[id(p)] for p in lv['props'] if p['kind'] == 'elevator')},
        'landmarks': {k: [num(v * T) for v in hd[s]]
                      for k, s in (('mainPx', 'landmark'), ('quietPx', 'quiet'), ('discoveryPx', 'discovery'))},
        'legend': {TILE_IDS[t][1]: TILE_IDS[t][0] for t in used},
        'tiles': [''.join(TILE_IDS[t][1] for t in row) for row in lv['tiles']],
        'objectives': objectives, 'rooms': rooms,
        'buildings': [{'kind': b['type'], 'owner': b['owner'], 'restricted': bool(b['restricted']), 'rooms': b['rooms'],
                       'outerTileRects': [list(f) for f in b['form']]} for b in lv['buildings']],
        'cutCorners': [{'tileX': n['cell'][0], 'tileY': n['cell'][1], 'towards': n['dir']} for n in lv['notches']],
        'zones': zones, 'doors': door_entries(lv, pid), 'stations': stations,
        'security': [{'kind': p['kind'], 'prop': pid[id(p)], 'xPx': num(p['x'] * T), 'yPx': num(p['y'] * T), 'facingDeg': 90}
                     for p in lv['props'] if p['kind'] in ('camera', 'turret')],
        'spawns': spawns, 'pickups': pickups, 'props': props, 'lights': lights}


def dump(obj):
    """JSON mit einer Zeile je Listeneintrag: gut lesbar und gut vergleichbar."""
    one = lambda v: json.dumps(v, ensure_ascii=False)
    lines = []
    for k, v in obj.items():
        if isinstance(v, list) and v and isinstance(v[0], (dict, str)):
            lines.append('  %s: [\n    %s\n  ]' % (one(k), ',\n    '.join(one(e) for e in v)))
        elif isinstance(v, dict) and v and all(isinstance(e, dict) for e in v.values()):
            lines.append('  %s: {\n    %s\n  }' % (one(k), ',\n    '.join('%s: %s' % (one(a), one(b)) for a, b in v.items())))
        else:
            lines.append('  %s: %s' % (one(k), one(v)))
    return '{\n' + ',\n'.join(lines) + '\n}\n'


def write(path, text):
    """Schreibt UTF-8 mit LF; bricht ab, wenn ein echter Name aus der Vorlage im Text steht (W-29)."""
    names = [w for b in D.BROTHERS.values() for w in re.findall(r'\w+', str(b.get('name', ''))) if len(w) > 2]
    if any(re.search(r'\b%s\b' % re.escape(w), text, re.I) for w in names if w.lower() not in ('der', 'die', 'das', 'kai', 'milo')):
        raise SystemExit('ABBRUCH: ein echter Name würde geschrieben (%s)' % path.name)
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding='utf-8', newline='\n')


def build(floor, seed):
    lv = L.generate(floor, seed, 2)
    if not lv.get('arch'):
        raise Reject('Generator fiel auf das alte Raster zurück')
    notes, moved = [], []
    g = Grid(lv)
    repair(g, notes)
    settle_npcs(g, moved)
    extras = Extras(g, seed)
    extras.services()
    extras.gangs()
    extras.early_weapon()
    extras.elites()
    starts = start_points(g)
    check = verify(g, extras, starts)
    return to_json(lv, extras, starts, seed, check, notes, moved), moved


# ---------------------------------------------------------------- Rohdaten: Möbel, Kacheln, Türen
def raw_props():
    B = D.BAL
    boom = {'barrel': (120, 60), 'car': (140, 60), 'generator': (80, 25)}                     # game.py, hurt_prop
    act = {'safe': {'type': 'safe', 'holdSeconds': 5.0, 'holdSecondsHacker': B['hacker_safe_hold'], 'holdSecondsKeycard': 0,
                    'creditsMin': G.SAFE_CREDITS[0], 'creditsMax': G.SAFE_CREDITS[1], 'opensAtHitDamage': 45,
                    'noiseRadiusPx': G.SAFE_CRACK_NOISE_RADIUS},
           'mainframe': {'type': 'mainframe', 'holdSeconds': 5.0, 'holdSecondsHacker': B['hacker_mainframe_hold'], 'raisesAlarm': True},
           'terminal': {'type': 'terminal', 'holdSeconds': 2.5, 'holdSecondsHacker': B['hacker_terminal_hold'],
                        'creditsMin': G.TERMINAL_CREDITS[0], 'creditsMax': G.TERMINAL_CREDITS[1]},
           'vending': {'type': 'vending', 'holdSeconds': 0, 'priceCredits': G.VENDING_PRICE, 'emptyChance': G.VENDING_EMPTY_CHANCE,
                       'items': list(G.VENDING_POOL)},
           'atm': {'type': 'atm', 'holdSeconds': 3.0, 'holdSecondsHacker': B['hacker_atm_hold'], 'credits': G.ATM_CREDITS['crack'],
                   'creditsHacker': G.ATM_CREDITS['hacker'], 'isCrime': True},
           'xmas_tree': {'type': 'christmasTree', 'holdSeconds': 0},
           'cell_door': {'type': 'cellBarrier'},
           'elevator': {'type': 'elevator', 'radiusPx': G.EXIT_RADIUS, 'holdSeconds': G.EXIT_HOLD_SECONDS},
           'pedestal': {'type': 'shopDisplay'}}
    for k in ('streetlamp', 'neon_sign'):
        act[k] = {'type': 'lightSwitch', 'holdSeconds': B['lamp_switch_hold']}
    for k in G.HIDEOUT_KINDS:
        act[k] = {'type': 'hideout', 'holdSeconds': B['hide_enter_hold'], 'exitHoldSeconds': B['hide_exit_hold']}
    loot = {'crate': [{'chance': 0.3, 'item': 'credits', 'min': 4, 'max': 14}, {'chance': 0.15, 'item': 'ammo'},
                      {'chance': 0.1, 'itemPool': list(G.LOOT_ITEMS)}],
            'snowman': [{'chance': 0.5, 'item': 'cookie'}]}
    for k in ('vending', 'atm'):
        loot[k] = [{'chance': 1, 'item': 'credits', 'min': G.MACHINE_DESTRUCTION_CREDITS[0], 'max': G.MACHINE_DESTRUCTION_CREDITS[1],
                    'onlyIfUnused': True}]
    out = {}
    for kind, (w, h, _fn, variants) in SWD._PROP_DEF.items():
        f, hp, light = G.PROP_FOOTPRINT.get(kind), G.PROP_HP.get(kind, 50), G.PROP_LIGHT.get(kind)
        solid = f is not None and kind not in W.NONBLOCK_PROPS
        e = {'body': {'xPx': num(-f[0] / 2), 'yPx': num(f[2] - f[1] / 2), 'widthPx': f[0], 'heightPx': f[1]} if solid else None,
             'blocksMovement': solid, 'blocksBullets': kind in G.BULLET_STOP, 'blocksSight': False,
             'cover': 'high' if kind in D.COVER_HIGH else 'low' if kind in D.COVER_LOW else 'none',
             'destructible': hp < 1e8, 'hp': num(hp) if hp < 1e8 else None,
             'explosion': {'radiusPx': boom[kind][0], 'damage': boom[kind][1]} if kind in boom else None,
             'interaction': act.get(kind), 'lootOnDestroy': loot.get(kind, []),
             'light': None, 'sprite': 'props/' + kind, 'spriteVariants': variants, 'spriteWidthPx': w, 'spriteHeightPx': h,
             'tileFootprint': [2, 2] if kind == 'elevator' else [2, 1] if kind in L.WIDE2 else [1, 1]}
        if light:
            base = (T if kind == 'elevator' else T * 0.4) - 20
            e['light'] = {'xPx': light[0], 'yPx': num(base + light[1]), 'radiusPx': light[2],
                          'color': hexcol(light[3]) if light[3] else None, 'intensity': light[4]}
            if light[3] is None:
                e['light']['colorsByVariant'] = [hexcol(c) for c in G.NEON_COLORS]
            if kind == 'elevator':
                e['light']['intensityWhenOpen'] = 1.3
        if kind == 'camera':
            e['camera'] = {'rangePx': B['camera_range'], 'detectSeconds': B['camera_detect_s'], 'forgetSeconds': B['camera_forget_s']}
        if kind == 'turret':
            e['turret'] = {'rangePx': B['turret_range'], 'turnRadPerSecond': B['turret_turn'], 'lockArcRad': B['turret_lock_arc'],
                           'lockSeconds': B['turret_lock_s'], 'cooldownSeconds': D.CALM['turret_cd'],
                           'bulletSpeedPx': D.CALM['turret_speed'],
                           'bulletLifeSeconds': B['turret_life_hostile'], 'damageBase': B['turret_dmg_base'],
                           'damagePerFloor': B['turret_dmg_floor'], 'damageFactorHostile': B['turret_dmg_mult_hostile']}
        out[kind] = e
    return out


def raw_tiles():
    out = {}
    for t, (name, char) in TILE_IDS.items():
        hp = W.TILE_HP.get(t)
        out[name] = {'char': char, 'templateId': t, 'solid': t in C.SOLID_TILES, 'walkable': t in C.FLOOR_TILES,
                     'blocksSight': t in W.OPAQUE, 'outdoor': t in C.OUTDOOR_TILES, 'tall': t in C.TALL_TILES,
                     'destructible': hp is not None, 'hp': hp, 'becomes': 'rubble' if hp else None,
                     'slippery': t == C.T_ICE, 'minimapColor': hexcol(W.MINI_COL.get(t, (18, 22, 36)))}
    return out


def raw_doors():
    B = D.BAL
    common = {'autoOpenDistancePx': num(0.9 * T), 'keepOpenDistancePx': num(0.95 * T), 'holdSecondsPlayer': B['door_open_hold'],
              'holdSecondsNpc': 1.6, 'minHoldSecondsWhileNear': 1.2, 'sneakOpenHoldSeconds': B['door_sneak_hold'],
              'sneakCloseHoldSeconds': B['door_close_hold'], 'openNoiseRadiusPx': B['door_open_noise'],
              'sneakNoiseRadiusPx': B['door_sneak_noise'], 'slamNoiseRadiusPx': B['door_slam_noise'],
              'closeNoiseRadiusPx': B['door_close_noise']}
    return {'door': {'tile': 'door', 'hp': W.TILE_HP[23], 'minHitDamageWithoutTool': 0, 'opensFor': ['everyone'],
                     'unlockMethods': [], **common},
            'door_locked': {'tile': 'door_locked', 'hp': W.TILE_HP[24], 'minHitDamageWithoutTool': 55, 'opensFor': ['corp', 'law'],
                            'staysUnlocked': True, 'unlockMethods': [
                                {'method': 'keycard', 'holdSeconds': 0, 'consumesKeycard': True},
                                {'method': 'hack', 'holdSeconds': B['hacker_door_hold'], 'class': 'hacker'},
                                {'method': 'lockpick', 'holdSeconds': B['lockpick_hold'], 'noiseRadiusPx': B['lockpick_noise'],
                                 'noiseEverySeconds': B['lockpick_click_every']},
                                {'method': 'force', 'hitDamage': 55}, {'method': 'tool'}], **common},
            'cell_barrier': {'prop': 'cell_door', 'hp': G.PROP_HP['cell_door'], 'opensTogetherWithDoor': True}}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('vorlage')
    ap.add_argument('ziel')
    ap.add_argument('--ebenen', default='1-10')
    ap.add_argument('--varianten', type=int, default=5)
    ap.add_argument('--roh')
    ap.add_argument('--protokoll')
    a = ap.parse_args()
    load_template(a.vorlage)
    lo, _, hi = a.ebenen.partition('-')
    if a.roh:
        for name, table in (('props', raw_props()), ('tiles', raw_tiles()), ('doors', raw_doors())):
            write(Path(a.roh) / (name + '.json'), dump(table))
    log, t0 = [], time.perf_counter()
    for floor in range(int(lo), int(hi or lo) + 1):
        done = 0
        for seed in range(1, MAX_SEEDS + 1):
            if done >= a.varianten:
                break
            t1 = time.perf_counter()
            entry = {'floor': floor, 'seed': seed}
            try:
                data, moved = build(floor, seed)
            except Reject as e:
                entry['rejected'] = str(e)
            else:
                done += 1
                entry.update(variant=done, moved=moved, repairs=data['repairs'], size='%dx%d' % (data['widthTiles'], data['heightTiles']),
                             objectives=[o['type'] for o in data['objectives']],
                             enemies=sum(1 for s in data['spawns'] if s['faction'] not in ('civil',) and s['kind'] != 'scientist'),
                             spawns=len(data['spawns']), props=len(data['props']), doors=len(data['doors']),
                             gangs=sum(1 for z in data['zones'] if z['kind'] == 'gangTerritory'), stations=len(data['stations']))
                write(Path(a.ziel) / ('e%02d_v%02d.json' % (floor, done)), dump(data))
            entry['seconds'] = round(time.perf_counter() - t1, 2)
            log.append(entry)
            print('Ebene %2d Seed %2d: %s (%.1f s)' % (floor, seed, entry.get('rejected') or 'v%02d' % done, entry['seconds']), flush=True)
        if done < a.varianten:
            print('ACHTUNG: Ebene %d nur %d von %d Varianten' % (floor, done, a.varianten), flush=True)
    if a.protokoll:
        write(Path(a.protokoll), json.dumps(log, ensure_ascii=False, indent=1) + '\n')
    print('FERTIG: %d Karten in %.0f s' % (sum(1 for e in log if 'variant' in e), time.perf_counter() - t0), flush=True)


if __name__ == '__main__':
    main()
