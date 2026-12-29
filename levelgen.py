"""NEON FROST - procedural level generation (stdlib only).

generate(floor, seed, n_players=2) -> level dict (see contract in the task / const.py).
All coordinates are float tile coords of the ground centre.
"""
import math
import random

import const as C
import stadtform

HOSTILE = ('thug', 'gunner', 'guard', 'heavy', 'ninja', 'drone', 'elfbot', 'krampus', 'nikolaus')
WALKABLE_PROPS = ('elevator', 'gift', 'chair', 'camera', 'neon_sign', 'cell_door', 'plant', 'streetlamp', 'hydrant')
WIDE2 = ('car', 'mainframe')
PASSABLE = frozenset(C.FLOOR_TILES) | {C.T_DOOR, C.T_DOOR_LOCKED, C.T_DOOR_OPEN}
FLOORSET = frozenset(C.FLOOR_TILES)
OUTDOOR = frozenset(C.OUTDOOR_TILES)
FLOOR_OF = {'home': C.T_FLOOR_HOME, 'bar': C.T_FLOOR_BAR, 'shop': C.T_FLOOR_SHOP,
            'office': C.T_FLOOR_OFFICE, 'lab': C.T_FLOOR_LAB, 'vault': C.T_FLOOR_VAULT,
            'factory': C.T_FLOOR_FACTORY, 'hideout': C.T_FLOOR_FACTORY, 'police': C.T_FLOOR_OFFICE,
            'secret': C.T_FLOOR_VAULT, 'arena': C.T_FLOOR_FACTORY}
N4 = ((1, 0), (-1, 0), (0, 1), (0, -1))

PRICES = {'pistol': 30, 'smg': 60, 'shotgun': 70, 'rifle': 85, 'rocket': 120, 'minigun': 130,
          'tranq': 45, 'snowgun': 50, 'flamer': 95, 'katana': 65, 'bat': 20, 'medkit': 35,
          'grenade': 30, 'emp': 40, 'molotov': 25, 'keycard': 55, 'cookie': 20, 'gluehwein': 20,
          'stim': 40, 'shield': 60, 'ammo': 20}

STREETS = ('Glühweingasse', 'Lamettaallee', 'Zimtsternweg', 'Krampusgraben', 'Neonmarkt',
           'Frostkai', 'Lebkuchenhof', 'Platinenplatz', 'Rauhnachtgasse', 'Eiszapfenring',
           'Wichtelwerk', 'Kabelsalat-Passage', 'Rentierrampe', 'Punschufer', 'Sternsingersteg',
           'Christstollen', 'Schneekanonenweg', 'Bescherungsbrücke')
TARGETS = ("'Lametta' Kowalski", 'Dr. Frost', 'Eiszapfen-Ede', 'Madame Neon', 'Der Nussknacker',
           'Rotnase Rolf', 'Zimt-Zora', 'Direktor Tannenbaum')
MTEXT = {
    'steal': (('Bescherung vorverlegt', 'Tresor-Wichteln', 'Stille Nacht, leerer Safe'),
              ('Knackt den Safe und schnappt euch den Inhalt. Der Manager trägt die Keycard - Sprengstoff geht aber auch.',
               'Im Tresor liegt mehr als Lebkuchen. Keycard klauen, hacken oder einfach die Wand wegsprengen.',
               'Der Safe gehört dem Konzern. Noch. Leise mit Keycard oder laut mit Knall - eure Wahl.')),
    'kill': (('Kein Fest für {n}', 'Letzte Runde für {n}', 'Rute statt Geschenke'),
             ('Schaltet {n} aus. Die Leibwächter verstehen keinen Spaß - und keinen Weihnachtsfrieden.',
              '{n} steht auf der unartigen Liste. Ganz oben. Vordertür, Hintertür oder frisches Loch in der Wand.',
              '{n} feiert schwer bewacht. Crasht die Party.')),
    'destroy': (('Lichterkette aus', 'Stromausfall zum Fest', 'Kurzschluss unterm Baum'),
                ('Zerstört die Generatoren. Laut, leise oder mit der Wand voran - Hauptsache dunkel.',
                 'Die Generatoren halten den Laden am Laufen. Ändert das. Explosive Fässer helfen gern.',
                 'Zieht dem Werk den Stecker: alle Generatoren müssen weg.')),
    'rescue': (('Niemand bleibt Heiligabend allein', 'Geisel im Geschenkpapier', 'Heimkehr zum Fest'),
               ('Befreit die Geisel aus der Zelle. Tür: verriegelt. Wände: verhandelbar.',
                'Jemand sitzt hier unfreiwillig fest. Holt die Geisel raus - Keycard, Hack oder Rammbock.',
                'Die Geisel wartet hinter einer verriegelten Tür. Die Wachen warten auch.')),
    'hack': (('Wunschzettel umschreiben', 'Frohes Hacken', 'Datenpunsch'),
             ('Hackt den Mainframe und zieht die Daten ab. Tipp: Kameras mögen keine EMPs.',
              'Der Mainframe weiß, wer brav war. Löscht die Liste - oder kopiert sie.',
              'Rein, einstöpseln, raus. Der Mainframe steht tief im Gebäude.')),
}


# Missions-Wege: nur Wege, die es im Spiel wirklich gibt (W-19 Text=Versprechen).
# Sie stehen in der Beschreibung, damit Koop-Planung vor der Tuer passieren kann:
# laut/leise, Hack/Nahkampf, Vorbereitung - Entscheidung statt Zwangsweg.
MISSION_WAYS = {
 'steal': ('Schlüsselkarte vom Manager', 'Netzläufer-Scan auf den Safe', 'Tresorraum stürmen (Alarm)'),
 'kill': ('Nahkampf-Combo leise (Rechtsklick)', 'Quickhack Systemreset + Frostbund', 'Offener Kampf mit Deckung'),
 'destroy': ('Generatoren beschießen', 'EMP-Granate: 65 Schaden + 20 s aus', 'Quickhack-Überhitzung oder explosive Fässer'),
 'rescue': ('Zellentür mit Keycard', 'Terminal-Hack: Schlösser leise öffnen', 'Wachen ablenken, dann rein'),
 'hack': ('Mainframe direkt hacken', 'Netzläufer-Scan: Kameras zuerst blenden', 'Hacking-Vorbereitung nutzen'),
 'boss': ('Deckung und Telegraphen lesen', 'Bei 55% Leben mit E verhandeln (Deal)', 'Bei 18% Leben vertreiben statt töten'),
}


class _Fail(Exception):
    pass


# ---------------------------------------------------------------- round 3: one layout archetype per floor
# masks: one string per block row. '#' block, '.' solid city mass, '~' water, 'S' start block (needs a free W/E side),
# 'A' boss arena, 'M' plaza/market, 'F' forecourt (start, open snow); equal neighbours of A/M/F merge into one block.
# cw/rh = block size range in tiles, gap/vgaps/hgaps = lane width (5 = street, 3-4 = pedestrian lane),
# mirror/flip = random mirroring allowed. USE_ARCH = False gives the classic grid generator on every floor.
USE_ARCH = True
# Handdesign: festes Skelett je Ebene aus stadtform.COMPOSITIONS.
# Die alte ARCH-Tabelle bleibt als Referenz der Motive; grid_arch nutzt
# Maske/Breiten/Gassen fest aus der Komposition (kein Zufalls-Layout).
ARCH = {
    1: dict(name='Die Gasse', gap=3, cw=(10, 12), rh=(8, 9), flip=True,
            masks=(('S##.', '..#.', '.###'), ('S#..', '.##.', '..##'), ('S###', '...#', '.###'))),
    2: dict(name='Der Block', gap=3, hgaps=(5, 3), cw=(10, 11), rh=(8, 8), plaza_h=9, flip=True,
            masks=(('####', '#MM#', '####'), ('####', '#MM#', '###.'))),
    3: dict(name='Der Markt', gap=3, hgaps=(3, 5), cw=(10, 12), rh=(8, 9), plaza_h=13, stalls=True, flip=True,
            masks=(('####', '#MM#', '###.'), ('.###', '#MM#', '####'), ('###.', '#MM#', '.###'))),
    4: dict(name='Die Arkaden', vgaps=(3, 3, 3, 3), hgaps=(4, 4), cw=(10, 11), rh=(8, 9), flip=True,
            masks=(('####.', '#####', '.####'), ('#####', '#####', '..###'))),
    5: dict(name='Die Kais', gap=5, cw=(11, 12), rh=(9, 10), void='water',
            masks=(('####', '#~#~', '#~#~'), ('#####', '#~#~#', '..#.#'), ('####', '~#~#', '~#~#'))),
    6: dict(name='Das Trockendock', gap=5, cw=(12, 13), rh=(9, 10), void='water',
            masks=(('S###', '~#~~', '~AA~'), ('S###', '~~#~', '~AA~'))),
    7: dict(name='Die Plaza', gap=5, cw=(12, 13), rh=(9, 10), plaza_h=12,
            masks=(('S##.', '#MM#', '.###'), ('S###', '#MM#', '.##.'))),
    8: dict(name='Der Campus', gap=3, hgaps=(3, 5), cw=(13, 15), rh=(10, 11), flip=True,
            masks=(('#.##', '#M##', '###.'), ('##.#', '#M##', '.###'))),
    9: dict(name='Der Eingang', gap=3, cw=(13, 14), rh=(9, 10), fore_h=15, mirror=True,
            masks=(('##', '##', '##', '##', 'FF'), ('##.', '###', '.##', '.##', '.FF'))),
    10: dict(name='Die Spitze', gap=5, cw=(13, 14), rh=(9, 10), arena_h=17, arena_w=28, void='sky', panorama=True,
             masks=(('.AA.', '####', 'S##.'), ('.AA.', '####', 'S###'))),
}


def _flood(tiles, w, h, blocked, start):
    sx, sy = start
    seen = {(sx, sy)}
    stack = [(sx, sy)]
    while stack:
        x, y = stack.pop()
        for dx, dy in N4:
            nx, ny = x + dx, y + dy
            if 0 <= nx < w and 0 <= ny < h and (nx, ny) not in seen \
                    and tiles[ny][nx] in PASSABLE and (nx, ny) not in blocked:
                seen.add((nx, ny))
                stack.append((nx, ny))
    return seen


def _prop_cells(p):
    k = p['kind']
    if k in WIDE2:
        return [(int(p['x'] - 0.5), int(p['y'])), (int(p['x'] + 0.5), int(p['y']))]
    if k == 'elevator':
        x, y = int(p['x'] - 0.5), int(p['y'] - 0.5)
        return [(x, y), (x + 1, y), (x, y + 1), (x + 1, y + 1)]
    return [(int(p['x']), int(p['y']))]


class _Gen:
    def __init__(self, floor, seed, n_players, arch=False):
        self.floor = floor
        self.d = (floor - 1) // 2
        self.rng = random.Random(seed)
        self.np = n_players
        self.w = 52 + round((floor - 1) * 16 / 9)
        self.h = 40 + round((floor - 1) * 10 / 9)
        self.t = [[C.T_VOID] * self.w for _ in range(self.h)]
        self.rooms, self.props, self.npcs, self.items, self.missions = [], [], [], [], []
        self.occ, self.block, self.reserved = {}, set(), set()
        self.npc_occ, self.item_occ = set(), set()
        self.buildings, self.alleys, self.yards, self.doors = [], [], [], []
        self.secret_int = set()
        self.boss = C.BOSS_FLOORS.get(floor)
        self.arch = ARCH.get(floor) if arch else None      # round 3: layout archetype (None = classic 3x3 grid)
        self.sg = {}                    # ('v', sx) / ('h', sy) -> lane width (5 = street with two pavements)
        self.forced_plaza = self.forecourt = None
        self.indoor_rects = []
        self.notches = []          # abgeschraegte Gebaeudeecken (Stadtform)
        self.entrance_meta = []    # Eingangs-Vorplaetze (Stadtform)
        self.stadtform_shapes = []
        self.stadtform_prop_count = 0

    # ------------------------------------------------------------ helpers
    def inb(self, x, y):
        return 0 <= x < self.w and 0 <= y < self.h

    def free(self, x, y):
        return self.inb(x, y) and self.t[y][x] in FLOORSET and (x, y) not in self.block

    def far(self, x, y, dist=13.0):
        return math.hypot(x + 0.5 - self.start[0], y + 0.5 - self.start[1]) >= dist

    def rect_dist(self, r):
        x, y, w, h = r
        sx, sy = self.start
        dx = max(x - sx, 0, sx - (x + w))
        dy = max(y - sy, 0, sy - (y + h))
        return math.hypot(dx, dy)

    def put(self, kind, tx, ty, room=None, tag=None, variant=None):
        if kind in WIDE2:
            cells = [(tx, ty), (tx + 1, ty)]
            px, py = tx + 1.0, ty + 0.5
        elif kind == 'elevator':
            cells = [(tx, ty), (tx + 1, ty), (tx, ty + 1), (tx + 1, ty + 1)]
            px, py = tx + 1.0, ty + 1.0
        else:
            cells = [(tx, ty)]
            px, py = tx + 0.5, ty + 0.5
        blocking = kind not in WALKABLE_PROPS
        for c in cells:
            if not self.inb(*c) or self.t[c[1]][c[0]] not in FLOORSET or c in self.occ:
                return None
            if blocking and (c in self.reserved or c in self.npc_occ or c in self.item_occ):
                return None
        if blocking:
            cs = set(cells)
            for cx, cy in cells:
                for dx, dy in N4:
                    n = (cx + dx, cy + dy)
                    if n in cs or n in self.block or not self.inb(*n) or self.t[n[1]][n[0]] not in PASSABLE:
                        continue
                    if not any((n[0] + ex, n[1] + ey) not in cs and (n[0] + ex, n[1] + ey) not in self.block
                               and self.t[n[1] + ey][n[0] + ex] in PASSABLE for ex, ey in N4):
                        return None
        p = {'kind': kind, 'x': px, 'y': py,
             'variant': self.rng.randrange(4) if variant is None else variant,
             'room': room, 'tag': tag}
        self.props.append(p)
        for c in cells:
            self.occ[c] = p
            if blocking:
                self.block.add(c)
        return p

    def unput(self, p):
        if p in self.props:
            self.props.remove(p)
        for c in [c for c, q in self.occ.items() if q is p]:
            del self.occ[c]
            self.block.discard(c)

    def npc(self, kind, tx, ty, room=None, beh='idle', patrol=None, drops=None, tag=None):
        if not self.free(tx, ty) or (tx, ty) in self.npc_occ:
            return None
        if kind in HOSTILE and not self.far(tx, ty):
            return None
        n = {'kind': kind, 'x': tx + 0.5, 'y': ty + 0.5, 'room': room, 'behavior': beh,
             'patrol': [], 'drops': drops, 'tag': tag}
        if beh == 'patrol':
            wps = [(x + 0.5, y + 0.5) for x, y in (patrol or []) if self.free(x, y)][:5]
            if len(wps) < 2:
                n['behavior'] = 'guard' if kind in HOSTILE or kind == 'cop' else 'wander'
            else:
                n['patrol'] = wps
        self.npcs.append(n)
        self.npc_occ.add((tx, ty))
        return n

    def item(self, kind, tx, ty, price=0):
        if not self.free(tx, ty) or (tx, ty) in self.item_occ:
            return None
        it = {'kind': kind, 'x': tx + 0.5, 'y': ty + 0.5, 'price': int(price)}
        self.items.append(it)
        self.item_occ.add((tx, ty))
        return it

    def interior(self, r):
        x, y, w, h = r['rect']
        return [(i, j) for j in range(y, y + h) for i in range(x, x + w)]

    def ring(self, r):
        x, y, w, h = r['rect']
        if min(w, h) <= 3:   # narrow room: furnish one long wall only
            if w >= h:
                return [(i, y) for i in range(x, x + w)]
            return [(x, j) for j in range(y, y + h)]
        return [(i, j) for j in range(y, y + h) for i in range(x, x + w)
                if i in (x, x + w - 1) or j in (y, y + h - 1)]

    def room_free(self, r, avoid_reserved=True):
        out = [c for c in self.interior(r) if self.free(*c) and c not in self.npc_occ
               and c not in self.item_occ and c not in self.occ]
        if avoid_reserved:
            o2 = [c for c in out if c not in self.reserved]
            if o2:
                return o2
        return out

    def put_ring(self, r, kind, n=1, tag=None):
        cells = self.ring(r)
        self.rng.shuffle(cells)
        done = 0
        for c in cells:
            if done >= n:
                break
            if self.put(kind, c[0], c[1], r['id'], tag):
                done += 1
        return done

    def spawn(self, kind, r, beh='wander', drops=None, tag=None):
        cells = self.room_free(r)
        if not cells:
            return None
        self.rng.shuffle(cells)
        for c in cells[:6]:
            patrol = None
            if beh == 'patrol':
                others = [o for o in cells if o != c]
                patrol = [c] + others[:self.rng.randint(1, 3)]
            n = self.npc(kind, c[0], c[1], r['id'], beh, patrol, drops, tag)
            if n:
                return n
        return None

    # ------------------------------------------------------------ grid
    def partition(self, total, n, mn):
        base = [total // n] * n
        for i in range(total - sum(base)):
            base[i] += 1
        self.rng.shuffle(base)
        for _ in range(n):
            i, j = self.rng.randrange(n), self.rng.randrange(n)
            if i != j and base[i] > mn:
                base[i] -= 1
                base[j] += 1
        return base

    def grid(self):
        w, h, rng, t = self.w, self.h, self.rng, self.t
        ncols = 4 if self.floor >= 9 else 3
        nrows = 3
        cw = self.partition(w - 6 - 5 * (ncols - 1), ncols, 10)
        tot_h = h - 6 - 5 * (nrows - 1)
        ar = ac = None
        if self.boss:
            ar = rng.randrange(nrows)
            rest = self.partition(tot_h - 14, nrows - 1, 8)
            rh = rest[:ar] + [14] + rest[ar:]
            ac = rng.randrange(ncols - 1)
        else:
            rh = self.partition(tot_h, nrows, 8)
        for y in range(1, h - 1):
            for x in range(1, w - 1):
                t[y][x] = C.T_SIDEWALK
        xs, x = [], 3
        for i in range(ncols):
            xs.append(x)
            x += cw[i] + 5
        ys, y = [], 3
        for i in range(nrows):
            ys.append(y)
            y += rh[i] + 5
        self.vstreets = [xs[i] + cw[i] for i in range(ncols - 1)]
        self.hstreets = [ys[i] + rh[i] for i in range(nrows - 1)]
        for sx in self.vstreets:
            for x in range(sx + 1, sx + 4):
                for y in range(1, h - 1):
                    t[y][x] = C.T_STREET
        for sy in self.hstreets:
            for y in range(sy + 1, sy + 4):
                for x in range(1, w - 1):
                    t[y][x] = C.T_STREET
        self.blocks = []
        self.arena_block = None
        for r in range(nrows):
            c = 0
            while c < ncols:
                rect = (xs[c], ys[r], cw[c], rh[r])
                b = {'rect': rect, 'c': c, 'r': r, 'cols': (c,)}
                if self.boss and r == ar and c == ac:
                    b['rect'] = (xs[c], ys[r], cw[c] + 5 + cw[c + 1], rh[r])
                    b['cols'] = (c, c + 1)
                    self.arena_block = b
                    c += 1
                self.blocks.append(b)
                c += 1
        for b in self.blocks:
            x0, y0, bw, bh = b['rect']
            for y in range(y0, y0 + bh):
                for x in range(x0, x0 + bw):
                    t[y][x] = C.T_SNOW
        # start
        corners = [b for b in self.blocks if b is not self.arena_block
                   and (0 in b['cols'] or ncols - 1 in b['cols']) and b['r'] in (0, nrows - 1)
                   and len(b['cols']) == 1]
        if self.arena_block:
            ax, ay, aw, ah = self.arena_block['rect']
            corners.sort(key=lambda b: -math.hypot(b['rect'][0] - ax - aw / 2, b['rect'][1] - ay - ah / 2))
            sb = corners[0]
        else:
            sb = rng.choice(corners)
        bx, by, bw, bh = sb['rect']
        stx = 2 if sb['c'] == 0 else w - 3
        sty = by + bh // 2
        self.start_block = sb
        self.start_tile = (stx, sty)
        self.start = (stx + 0.5, sty + 0.5)
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                self.reserved.add((stx + dx, sty + dy))
        # exit elevator in the far ring corner
        cs = [(1, 1), (w - 3, 1), (1, h - 3), (w - 3, h - 3)]
        cs.sort(key=lambda c: -math.hypot(c[0] - stx, c[1] - sty))
        ex, ey = cs[0]
        self.put('elevator', ex, ey)
        self.exit = (ex + 1.0, ey + 1.0)
        for dx in range(-1, 3):
            for dy in range(-1, 3):
                self.reserved.add((ex + dx, ey + dy))

    # ------------------------------------------------------------ round 3: every floor its own outline
    def grid_arch(self):
        """Block grid from the floor's archetype (ARCH): own map size, block sizes, lane widths and an outline mask.
        Everything outside the outline becomes solid city mass / water (T_VOID). Fills the same fields as grid()."""
        A, rng = self.arch, self.rng
        comp = stadtform.composition(self.floor)
        mask = list(comp['mask'])
        nrows, ncols = len(mask), len(mask[0])
        vg = list(comp['vgaps'])
        hg = list(comp['hgaps'])
        cw = list(comp['cw'])
        rh = list(comp['rh'])
        for r, row in enumerate(mask):
            if 'A' in row:
                rh[r] = max(rh[r], A.get('arena_h', 14))
            elif 'M' in row:
                rh[r] = max(rh[r], A.get('plaza_h', rh[r]))
            elif 'F' in row:
                rh[r] = A.get('fore_h', 14)
                if r > 0:
                    hg[r - 1] = 5           # lobby hall + facade + pavement
        w = self.w = 6 + sum(cw) + sum(vg)
        h = self.h = 6 + sum(rh) + sum(hg)
        t = self.t = [[C.T_VOID] * w for _ in range(h)]
        for y in range(1, h - 1):
            for x in range(1, w - 1):
                t[y][x] = C.T_SIDEWALK
        xs, x = [], 3
        for i in range(ncols):
            xs.append(x)
            x += cw[i] + (vg[i] if i < ncols - 1 else 0)
        ys, y = [], 3
        for i in range(nrows):
            ys.append(y)
            y += rh[i] + (hg[i] if i < nrows - 1 else 0)
        self.vstreets = [xs[i] + cw[i] for i in range(ncols - 1)]
        self.hstreets = [ys[i] + rh[i] for i in range(nrows - 1)]
        for i, sx in enumerate(self.vstreets):
            self.sg[('v', sx)] = vg[i]
            if vg[i] >= 5:
                for x in range(sx + 1, sx + vg[i] - 1):
                    for y in range(1, h - 1):
                        t[y][x] = C.T_STREET
        for i, sy in enumerate(self.hstreets):
            self.sg[('h', sy)] = hg[i]
            if hg[i] >= 5:
                for y in range(sy + 1, sy + hg[i] - 1):
                    for x in range(1, w - 1):
                        t[y][x] = C.T_STREET

        def live(c, r):
            return 0 <= c < ncols and 0 <= r < nrows and mask[r][c] not in '.~'

        self.blocks, self.arena_block, self.forced_plaza, self.forecourt = [], None, None, None
        sblock = None
        region = [[False] * w for _ in range(h)]
        for r in range(nrows):
            c = 0
            while c < ncols:
                ch = mask[r][c]
                if ch in '.~':
                    c += 1
                    continue
                c1 = c
                if ch in 'AMF':
                    while c1 + 1 < ncols and mask[r][c1 + 1] == ch:
                        c1 += 1
                rect = (xs[c], ys[r], xs[c1] + cw[c1] - xs[c], rh[r])
                b = {'rect': rect, 'c': c, 'r': r, 'cols': tuple(range(c, c1 + 1))}
                span = range(c, c1 + 1)
                el = vg[c - 1] if live(c - 1, r) else 2
                er = vg[c1] if live(c1 + 1, r) else 2
                eu = hg[r - 1] if any(live(k, r - 1) for k in span) else 2
                ed = hg[r] if any(live(k, r + 1) for k in span) else 2
                b['dead'] = (not live(c - 1, r), not live(c1 + 1, r),
                             not any(live(k, r - 1) for k in span), not any(live(k, r + 1) for k in span))
                x0, y0, bw, bh = rect
                for yy in range(max(1, y0 - eu), min(h - 1, y0 + bh + ed)):
                    row = region[yy]
                    for xx in range(max(1, x0 - el), min(w - 1, x0 + bw + er)):
                        row[xx] = True
                if ch == 'A':
                    self.arena_block = b
                elif ch == 'M':
                    self.forced_plaza = b
                elif ch == 'S':
                    sblock = b
                elif ch == 'F':
                    self.forecourt = b
                self.blocks.append(b)
                c = c1 + 1
        for b in self.blocks:               # an outer side is a plain two-tile pavement, no half street
            x0, y0, bw, bh = b['rect']
            dl, dr, du, dd = b['dead']
            ya, yb = y0 - 2, y0 + bh + 2
            xa, xb = x0 - 2, x0 + bw + 2
            strips = []
            if dl:
                strips.append((x0 - 2, ya, 2, yb - ya))
            if dr:
                strips.append((x0 + bw, ya, 2, yb - ya))
            if du:
                strips.append((xa, y0 - 2, xb - xa, 2))
            if dd:
                strips.append((xa, y0 + bh, xb - xa, 2))
            for (qx, qy, qw, qh) in strips:
                for y in range(max(1, qy), min(h - 1, qy + qh)):
                    for x in range(max(1, qx), min(w - 1, qx + qw)):
                        if t[y][x] == C.T_STREET:
                            t[y][x] = C.T_SIDEWALK
        for y in range(1, h - 1):
            for x in range(1, w - 1):
                if not region[y][x]:
                    t[y][x] = C.T_VOID
        for b in self.blocks:
            x0, y0, bw, bh = b['rect']
            for y in range(y0, y0 + bh):
                for x in range(x0, x0 + bw):
                    t[y][x] = C.T_SNOW
        if A.get('panorama') and self.arena_block and self.arena_block['dead'][2]:
            x0, y0, bw, bh = self.arena_block['rect']      # nothing but sky behind the hall's window front
            for y in range(1, y0):
                for x in range(x0, x0 + bw):
                    t[y][x] = C.T_VOID
        # start
        if self.forecourt:
            sb = self.forecourt
            x0, y0, bw, bh = sb['rect']
            stx, sty = x0 + bw // 2, y0 + bh - 2
        else:
            if sblock is None:
                cands = [b for b in self.blocks if b is not self.arena_block and b is not self.forced_plaza
                         and len(b['cols']) == 1 and (b['dead'][0] or b['dead'][1])]
                corner = [b for b in cands if b['dead'][2] or b['dead'][3]]
                cands = corner or cands
                if not cands:
                    raise _Fail('no start block')
                if self.arena_block:
                    ax, ay, aw, ah = self.arena_block['rect']
                    cands.sort(key=lambda b: -math.hypot(b['rect'][0] - ax - aw / 2, b['rect'][1] - ay - ah / 2))
                    sblock = cands[0]
                else:
                    sblock = rng.choice(cands)
            sb = sblock
            x0, y0, bw, bh = sb['rect']
            if sb['dead'][0]:
                stx = x0 - 2
            elif sb['dead'][1]:
                stx = x0 + bw + 1
            else:
                raise _Fail('start block without outer side')
            sty = y0 + bh // 2
        if t[sty][stx] not in (C.T_SIDEWALK, C.T_SNOW):
            raise _Fail('start tile')
        self.start_block = sb
        self.start_tile = (stx, sty)
        self.start = (stx + 0.5, sty + 0.5)
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                self.reserved.add((stx + dx, sty + dy))
        # the tower facade between the forecourt and the lobby (floor 9): glass front with a gate
        self.indoor_rects = []
        if self.forecourt:
            x0, y0, bw, bh = self.forecourt['rect']
            fy = y0 - 2
            gx = x0 + bw // 2
            for x in range(1, w - 1):
                if t[fy][x] != C.T_VOID:
                    t[fy][x] = C.T_WALL_STEEL if (x - gx) % 4 in (2, 3) else C.T_WINDOW
            for x in (gx - 1, gx):
                self.set_door(x, fy, C.T_DOOR)
            for x in (gx - 2, gx + 1):
                t[fy][x] = C.T_WALL_STEEL
            self.gate = (gx, fy)
            self.indoor_rects = [(1, 1, w - 2, fy)]
        # exit elevator: the outline corner farthest from the start
        best, bd = None, -1.0
        for y in range(1, h - 2):
            for x in range(1, w - 2):
                if t[y][x] != C.T_SIDEWALK or t[y][x + 1] != C.T_SIDEWALK or t[y + 1][x] != C.T_SIDEWALK \
                        or t[y + 1][x + 1] != C.T_SIDEWALK:
                    continue
                nv = sum(1 for cx, cy in ((x - 1, y), (x - 1, y + 1), (x + 2, y), (x + 2, y + 1),
                                          (x, y - 1), (x + 1, y - 1), (x, y + 2), (x + 1, y + 2))
                         if t[cy][cx] == C.T_VOID)
                if nv < 4:
                    continue
                d = math.hypot(x - stx, y - sty)
                if d > bd:
                    best, bd = (x, y), d
        if best is None or bd < 16:
            raise _Fail('no exit corner')
        ex, ey = best
        if not self.put('elevator', ex, ey):
            raise _Fail('exit blocked')
        self.exit = (ex + 1.0, ey + 1.0)
        for dx in range(-1, 3):
            for dy in range(-1, 3):
                self.reserved.add((ex + dx, ey + dy))

    def do_forecourt(self):
        """Floor 9: the snowy square in front of the tower - a paved way to the gate, lamps, parked cars, cover."""
        x0, y0, bw, bh = self.forecourt['rect']
        gx, fy = self.gate
        t, rng = self.t, self.rng
        for y in range(fy + 1, y0 + bh):
            for x in (gx - 1, gx):
                if t[y][x] == C.T_SNOW:
                    t[y][x] = C.T_SIDEWALK
        for k, y in enumerate(range(y0 + 1, y0 + bh - 3, 4)):     # alternating sides: snow under two lamps burns out
            self.put('streetlamp', gx - 3 if k % 2 else gx + 2, y)
        for side in (-1, 1):
            self.put('neon_sign', gx + (-3 if side < 0 else 2), fy + 1)
            cx = gx + side * rng.randint(5, max(5, bw // 2 - 3))
            self.put('car', cx - (1 if side < 0 else 0), y0 + rng.randint(2, max(2, bh - 6)))
            for _ in range(2):
                self.put(rng.choice(('crate', 'crate', 'barrel')),
                         gx + side * rng.randint(3, max(3, bw // 2 - 2)), y0 + rng.randint(1, max(1, bh - 5)))
        self.yards.append((x0, y0, bw, bh))

    def market_stalls(self):
        """Floor 3: the plaza is a market - paved, rows of stalls (table + goods) with neon signs."""
        x, y, w, h = self.plaza['rect']
        t, rng = self.t, self.rng
        for j in range(y, y + h):
            for i in range(x, x + w):
                if t[j][i] == C.T_SNOW and (i + j) % 7 and (i, j) not in self.occ:
                    t[j][i] = C.T_SIDEWALK
        for j in range(y + 2, y + h - 2, 3):
            for i in range(x + 2, x + w - 3, 4):
                if rng.random() < 0.75 and self.free(i, j) and self.free(i + 1, j) and t[j][i] != C.T_ICE:
                    a = self.put('table', i, j)
                    b = self.put(rng.choice(('crate', 'shelf', 'vending', 'crate')), i + 1, j)
                    if (a or b) and rng.random() < 0.6:
                        self.put('neon_sign', i, j - 1)

    # ------------------------------------------------------------ buildings
    def subdivide(self, lot, specs):
        x, y, w, h = lot
        rng = self.rng
        horiz = w >= h
        L, S = (w, h) if horiz else (h, w)
        flip = rng.random() < 0.5

        def W(u0, v0, ul, vl):
            if flip:
                u0 = L - u0 - ul
            return (x + u0, y + v0, ul, vl) if horiz else (x + v0, y + u0, vl, ul)

        n = len(specs)
        if n == 1 or L < 9:
            return [(0, W(0, 0, L, S))]
        small = specs[1].get('small')
        if small:
            a = rng.randint(3, 4)
            if L - (a + 1) < 5:
                a = 3
            m = L - (a + 1)
        else:
            lo = max(5, int(L * 0.5))
            hi = min(L - 4, int(L * 0.62) + 1)
            m = rng.randint(lo, max(lo, hi))
        pu = m - 1
        pl = L - pu
        rects = {0: (0, 0, m, S)}
        rest = list(range(2, n))
        if rest and S >= 9:
            j = rest.pop(0)
            vb = rng.randint(3, min(4, S - 6)) if small else rng.randint(3, S - 6)
            if rng.random() < 0.5:
                rects[1] = (pu, 0, pl, vb + 2)
                rects[j] = (pu, vb + 1, pl, S - vb - 1)
            else:
                rects[1] = (pu, S - vb - 2, pl, vb + 2)
                rects[j] = (pu, 0, pl, S - vb - 1)
        else:
            r = (pu, 0, pl, S)
            if small and S - 2 > 4:
                vs = rng.randint(3, 4)
                if rng.random() < 0.5:
                    r = (pu, 0, pl, vs + 2)
                    self.yards.append(W(pu + 1, vs + 2, pl - 1, S - vs - 2))
                else:
                    r = (pu, S - vs - 2, pl, vs + 2)
                    self.yards.append(W(pu + 1, 0, pl - 1, S - vs - 2))
            elif not small and S >= 8 and rng.random() < 0.4:
                cut = rng.randint(2, S - 5)
                if rng.random() < 0.5:
                    r = (pu, 0, pl, S - cut)
                    self.yards.append(W(pu + 1, S - cut, pl - 1, cut))
                else:
                    r = (pu, cut, pl, S - cut)
                    self.yards.append(W(pu + 1, 0, pl - 1, cut))
            rects[1] = r
        if rest and m >= 11:
            j = rest.pop(0)
            m1 = rng.randint(6, m - 5)
            rects[0] = (0, 0, m1, S)
            rects[j] = (m1 - 1, 0, m - m1 + 1, S)
        return [(i, W(*rects[i])) for i in sorted(rects)]

    def make_building(self, plan):
        lot, specs = plan['lot'], plan['specs']
        b = {'type': plan['type'], 'owner': plan['owner'], 'restricted': plan['restricted'],
             'lot': lot, 'rooms': [], 'mission': plan.get('mission'), 'idoors': [], 'edoors': []}
        for i, ext in self.subdivide(lot, specs):
            sp = specs[i]
            kind = sp['kind']
            special = sp.get('special')
            restricted = plan['restricted'] and kind != 'secret'
            r = {'id': len(self.rooms), 'kind': kind,
                 'rect': (ext[0] + 1, ext[1] + 1, ext[2] - 2, ext[3] - 2),
                 'restricted': restricted, 'owner': plan['owner'],
                 '_ext': ext, '_b': b, '_sp': special}
            self.rooms.append(r)
            b['rooms'].append(r)
        for r in sorted(b['rooms'], key=lambda r: r['kind'] == 'vault'):
            self.draw_room(r)
        self.buildings.append(b)
        return b

    def draw_room(self, r):
        x, y, w, h = r['_ext']
        wall = C.T_WALL_STEEL if r['kind'] == 'vault' else C.T_WALL
        fl = FLOOR_OF[r['kind']]
        if r['kind'] == 'arena' and self.boss == 'krampus':
            fl = C.T_SNOW
        for j in range(y, y + h):
            for i in range(x, x + w):
                edge = i in (x, x + w - 1) or j in (y, y + h - 1)
                self.t[j][i] = wall if edge else fl
        if r['kind'] == 'secret':
            self.secret_int.update(self.interior(r))

    @staticmethod
    def _in(r, px, py):
        x, y, w, h = r['rect']
        return x <= px < x + w and y <= py < y + h

    def perimeter(self, r):
        x, y, w, h = r['_ext']
        out = []
        for i in range(x + 1, x + w - 1):
            out.append((i, y, 0, -1))
            out.append((i, y + h - 1, 0, 1))
        for j in range(y + 1, y + h - 1):
            out.append((x, j, -1, 0))
            out.append((x + w - 1, j, 1, 0))
        return out

    def shared(self, a, b):
        out = []
        for px, py, dx, dy in self.perimeter(a):
            if self.t[py][px] not in (C.T_WALL, C.T_WALL_STEEL):
                continue
            if self._in(a, px - dx, py - dy) and self._in(b, px + dx, py + dy):
                out.append((px, py))
        return out

    def set_door(self, x, y, kind):
        self.t[y][x] = kind
        self.reserved.add((x, y))
        for dx, dy in N4:
            self.reserved.add((x + dx, y + dy))

    def ext_cands(self, r):
        out = []
        for px, py, dx, dy in self.perimeter(r):
            if self.t[py][px] != C.T_WALL:
                continue
            ox, oy = px + dx, py + dy
            if not self.inb(ox, oy) or self.t[oy][ox] not in OUTDOOR:
                continue
            if not self._in(r, px - dx, py - dy):
                continue
            if any(self.t[py + dx * k][px + dy * k] in (C.T_DOOR, C.T_DOOR_LOCKED) for k in (-1, 1)):
                continue
            out.append((px, py, ox, oy, self.t[oy][ox] == C.T_SIDEWALK, r))
        return out

    def link(self, b):
        rooms = b['rooms']
        rng = self.rng
        conn = [0]
        frontier = [0]

        def try_link(i, j):
            c = self.shared(rooms[i], rooms[j])
            if not c:
                return False
            px, py = rng.choice(c)
            locked = rooms[i]['_sp'] or rooms[j]['_sp'] or rooms[i]['kind'] == 'vault' \
                or rooms[j]['kind'] == 'vault'
            self.set_door(px, py, C.T_DOOR_LOCKED if locked else C.T_DOOR)
            b['idoors'].append((px, py, rooms[i], rooms[j]))
            return True

        while frontier:
            i = frontier.pop(0)
            if rooms[i]['_sp'] or rooms[i]['kind'] == 'vault':
                continue
            for j in range(len(rooms)):
                if j in conn or rooms[j]['kind'] == 'secret':
                    continue
                if try_link(i, j):
                    conn.append(j)
                    frontier.append(j)
        for j in range(len(rooms)):
            if j in conn or rooms[j]['kind'] == 'secret':
                continue
            ok = False
            for i in list(conn):
                if try_link(i, j):
                    ok = True
                    break
            if not ok:
                c = self.ext_cands(rooms[j])
                if not c:
                    raise _Fail('unlinkable room')
                k = rng.choice(c)
                self.add_entrance(b, k, C.T_DOOR_LOCKED if b['restricted'] else C.T_DOOR)
            conn.append(j)

    def add_entrance(self, b, k, kind):
        px, py, ox, oy, front, r = k
        self.set_door(px, py, kind)
        d = {'pos': (px, py), 'out': (ox, oy), 'room': r, 'kind': kind, 'b': b, 'front': front}
        b['edoors'].append(d)
        self.doors.append(d)
        self.entrance_meta.append({'pos': [px, py], 'out': [ox, oy],
                                   'room_kind': r['kind'], 'building': b['type'],
                                   'front': bool(front), 'locked': kind == C.T_DOOR_LOCKED})

    def entrances(self, b):
        rng = self.rng
        normal = [r for r in b['rooms'] if not r['_sp'] and r['kind'] not in ('vault', 'secret')]
        c = self.ext_cands(normal[0])
        if not c:
            for r in normal[1:]:
                c = self.ext_cands(r)
                if c:
                    break
        if not c:
            raise _Fail('no entrance')
        front = [k for k in c if k[4]] or c
        k = rng.choice(front)
        if b['type'] == 'arena' or not b['restricted']:
            kind = C.T_DOOR
        else:
            kind = C.T_DOOR_LOCKED if rng.random() < (0.65 if b['owner'] == 'gang' else 0.88) else C.T_DOOR
        self.add_entrance(b, k, kind)
        p2 = 1.0 if b['type'] == 'arena' else (0.9 if b.get('mission') else (0.45 if b['restricted'] else 0.35))
        if rng.random() < p2:
            allc = []
            for r in normal:
                allc += self.ext_cands(r)
            allc = [q for q in allc if abs(q[0] - k[0]) + abs(q[1] - k[1]) >= 5]
            if b['restricted'] and b['type'] != 'arena':
                back = [q for q in allc if not q[4]]
                allc = back or allc
            if allc:
                allc.sort(key=lambda q: -(abs(q[0] - k[0]) + abs(q[1] - k[1])))
                self.add_entrance(b, rng.choice(allc[:max(1, len(allc) // 2)]), C.T_DOOR)

    def windows(self, b):
        if b['type'] == 'arena':
            return
        p = 0.16 if b['restricted'] else 0.34
        for r in b['rooms']:
            if r['_sp'] or r['kind'] in ('vault', 'secret'):
                continue
            for px, py, ox, oy, front, _ in self.ext_cands(r):
                if self.rng.random() < p and (px, py) not in self.reserved:
                    self.t[py][px] = C.T_WINDOW


    def chamfer_corners(self):
        """Stadtform: Gebaeudeecken abschraegen statt reiner Rechtecke.

        Nur die Eckwand selbst wird Aussenboden; die beiden Kantenwaende
        bleiben stehen, der Innenraum bleibt geschlossen (kein Loch,
        keine Abkuerzung in gesperrte Raeume). Geprueft wird gegen die
        fertige Kachelkarte, damit Nachbargebaeude keine Tasche bilden.
        """
        for b in self.buildings:
            if b['type'] == 'arena':
                continue
            if any(r['kind'] in ('vault', 'secret') or r['_sp'] for r in b['rooms']):
                continue
            x, y, w, h = b['lot']
            if w < 5 or h < 5:
                continue
            corners = [(x, y, 1, 1), (x + w - 1, y, -1, 1),
                       (x, y + h - 1, 1, -1), (x + w - 1, y + h - 1, -1, -1)]
            self.rng.shuffle(corners)
            want = 2 if (w >= 8 and h >= 7) else 1
            done = 0
            for cx, cy, dx, dy in corners:
                if done >= want:
                    continue
                if self.t[cy][cx] != C.T_WALL:
                    continue
                outs = [(cx - dx, cy), (cx, cy - dy)]
                edges = [(cx + dx, cy), (cx, cy + dy)]
                diag = (cx + dx, cy + dy)
                if not all(self.inb(*c) and self.t[c[1]][c[0]] in OUTDOOR for c in outs):
                    continue
                if not all(self.t[c[1]][c[0]] in (C.T_WALL, C.T_WINDOW, C.T_DOOR, C.T_DOOR_LOCKED)
                           for c in edges):
                    continue
                if self.t[diag[1]][diag[0]] not in FLOORSET or self.t[diag[1]][diag[0]] in OUTDOOR:
                    continue
                ground = C.T_SIDEWALK if any(self.t[c[1]][c[0]] == C.T_SIDEWALK for c in outs) else C.T_SNOW
                self.t[cy][cx] = ground
                self.notches.append({'cell': [cx, cy], 'dir': [dx, dy], 'building': b['type']})
                done += 1


    def _outdoor_route(self, a, b, avoid=()):
        """Echte Strassenroute (BFS nur Aussenboden), vereinfacht+gerundet.

        Die Hauptachse ist damit ein Weg, den man wirklich laufen kann,
        keine Diagonale durch Gebaeude. avoid = Zellen mit Aufpreis
        (fuer die Flankenroute abseits der Hauptachse)."""
        from collections import deque
        avoid = set(avoid)
        def ok(c):
            return self.inb(c[0], c[1]) and self.t[c[1]][c[0]] in PASSABLE and c not in self.block
        if not ok(a) or not ok(b):
            return []
        # Dijkstra-lite: vermiedene Zellen kosten 6 statt 1.
        import heapq
        dist = {a: 0}; prev = {}; pq = [(0, a)]
        while pq:
            d, c = heapq.heappop(pq)
            if c == b:
                break
            if d > dist.get(c, 1e9):
                continue
            for dx, dy in N4:
                n = (c[0] + dx, c[1] + dy)
                if not ok(n):
                    continue
                nd = d + (6 if n in avoid else 1) + (0 if self.t[n[1]][n[0]] in OUTDOOR else 7)  # Strasse bevorzugen, Arena/Platz erlaubt
                if nd < dist.get(n, 1e9):
                    dist[n] = nd; prev[n] = c; heapq.heappush(pq, (nd, n))
        if b not in dist:
            return []
        path = [b]
        while path[-1] != a:
            path.append(prev[path[-1]])
        path.reverse()
        # Kollineare Punkte raus, Ecken leicht runden (Chaikin x1).
        pts = [(x + 0.5, y + 0.5) for x, y in path]
        simp = [pts[0]]
        for i in range(1, len(pts) - 1):
            d1 = (pts[i][0] - simp[-1][0], pts[i][1] - simp[-1][1])
            d2 = (pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1])
            if d1[0] * d2[1] != d1[1] * d2[0]:
                simp.append(pts[i])
        simp.append(pts[-1])
        if len(simp) > 2:
            sm = [simp[0]]
            for a_, b_ in zip(simp, simp[1:]):
                sm.append((a_[0] * 0.75 + b_[0] * 0.25, a_[1] * 0.75 + b_[1] * 0.25))
                sm.append((a_[0] * 0.25 + b_[0] * 0.75, a_[1] * 0.25 + b_[1] * 0.75))
            sm.append(simp[-1]); simp = sm
        return simp

    def stadtform_props(self):
        """Echte Props entlang der Stadtform-Kanten + Eingangs-Vorplaetze.

        Baenke/Kisten sind Deckung, Pflanzen/Lampen/Neon geben Massstab
        und Licht. Nur auf erreichbarem Aussenboden, nie vor Tueren,
        nie am Start/Aufzug. Die Formen selbst liefert stadtform.py.
        """
        plaza = self.arena_block['rect'] if getattr(self, 'arena_block', None) else (self.plaza['rect'] if getattr(self, 'plaza', None) else None)
        reach0 = _flood(self.t, self.w, self.h, self.block, self.start_tile)
        outdoor_reach = [c for c in reach0 if self.t[c[1]][c[0]] in OUTDOOR] or list(reach0)
        def snap(x, y):
            cx, cy = min(outdoor_reach, key=lambda c: (c[0] + 0.5 - x) ** 2 + (c[1] + 0.5 - y) ** 2)
            return (cx + 0.5, cy + 0.5)
        self._hand_snap = snap
        self.stadtform_shapes = stadtform.shapes(self.floor, self.w, self.h, plaza,
                                                 self.start, self.exit, snap)
        _name, kinds, _role = stadtform.motif(self.floor)
        # Hauptachse = echte Route Start -> Landmarke -> Aufzug; Flanke =
        # zweite Route ueber Ruhe/Entdeckung, Hauptzellen verteuert.
        comp = stadtform.composition(self.floor)
        lm = snap(plaza[0] + plaza[2] / 2.0, plaza[1] + plaza[3] / 2.0) if plaza else snap(comp['landmark'][0] * self.w, comp['landmark'][1] * self.h)
        lm_cell = (int(lm[0]), int(lm[1]))
        exit_cell = (int(self.exit[0]), int(self.exit[1]))
        if self.t[exit_cell[1]][exit_cell[0]] not in OUTDOOR:
            exx, eyy = snap(self.exit[0], self.exit[1]); exit_cell = (int(exx), int(eyy))
        r1 = self._outdoor_route(self.start_tile, lm_cell)
        r2 = self._outdoor_route(lm_cell, exit_cell)
        main_route = r1 + r2[1:] if r1 and r2 else (r1 or r2)
        main_cells = {(int(x), int(y)) for x, y in main_route}
        q = snap(comp['quiet'][0] * self.w, comp['quiet'][1] * self.h)
        dsc = snap(comp['discovery'][0] * self.w, comp['discovery'][1] * self.h)
        wp = max((q, dsc), key=lambda pt: min((abs(pt[0]-x)+abs(pt[1]-y)) for x, y in main_route) if main_route else 0)
        wp_cell = (int(wp[0]), int(wp[1]))
        f1 = self._outdoor_route(self.start_tile, wp_cell, avoid=main_cells)
        f2 = self._outdoor_route(wp_cell, exit_cell, avoid=main_cells)
        flank_route = f1 + f2[1:] if f1 and f2 else []
        self.hand_routes = {'main': len(main_route), 'flank': len(flank_route),
                            'flank_far': sum(1 for x, y in flank_route if (int(x), int(y)) not in main_cells)}
        if main_route:
            self.stadtform_shapes = [sh for sh in self.stadtform_shapes if sh.get('layer') != 'axis']
            self.stadtform_shapes.insert(0, {'kind': 'route', 'points': main_route, 'width': 1.05,
                'role': 'axis', 'layer': 'axis', 'color': comp['palette'][1], 'alpha': 1.0, 'motif': _name})
        if flank_route:
            self.stadtform_shapes.insert(1, {'kind': 'route', 'points': flank_route, 'width': 0.72,
                'role': 'flank', 'layer': 'flank', 'color': comp['palette'][0], 'alpha': 0.72, 'motif': _name})
        reach = _flood(self.t, self.w, self.h, self.block, self.start_tile)
        door_cells = {(d['pos'][0] + dx, d['pos'][1] + dy)
                      for d in self.doors for dx, dy in N4}
        placed, ki = 0, 0
        layer_kinds = {'axis': ('streetlamp', 'neon_sign', 'plant'),
                       'loop': ('crate', 'bench', 'barrel', 'plant'),
                       'cover': ('crate', 'bench', 'crate', 'barrel'),
                       'quiet': ('bench', 'plant', 'streetlamp'),
                       'discovery': ('plant', 'neon_sign', 'bench'),
                       'sight': ('neon_sign', 'streetlamp'), 'flank': ('plant', 'bench', 'streetlamp'),
                       'negative': (),
                       'motif': kinds}
        layer_step = {'axis': 5.2, 'loop': 3.6, 'cover': 3.2, 'quiet': 3.6,
                      'discovery': 3.4, 'sight': 5.0, 'negative': 99, 'motif': 5.4, 'flank': 5.0}
        # Deckungsring am Platz-/Arena-Rand: echte Kampfdeckung mit
        # Luecken an den Achsen, statt Zufallsprops an Linien.
        if plaza:
            px, py, pw, ph = plaza
            ring = []
            for xx in range(px + 1, px + pw - 1, 4):
                ring += [(xx, py - 1), (xx + 2, py + ph)]
            for yy in range(py + 1, py + ph - 1, 4):
                ring += [(px - 1, yy + 2), (px + pw, yy)]
            ci = 0
            for x, y in ring:
                if ci >= 10 or not self.inb(x, y) or self.t[y][x] not in OUTDOOR:
                    continue
                if (x, y) not in reach or (x, y) in self.reserved or (x, y) in self.occ or (x, y) in door_cells:
                    continue
                if math.hypot(x + 0.5 - self.start[0], y + 0.5 - self.start[1]) < 3.5:
                    continue
                if self.put(('crate', 'bench', 'barrel', 'crate')[ci % 4], x, y, None, 'stadtform'):
                    placed += 1; ci += 1
                    reach = _flood(self.t, self.w, self.h, self.block, self.start_tile)
        for shape in self.stadtform_shapes:
            lk = layer_kinds.get(shape.get('layer', 'motif'), kinds)
            if not lk:
                continue
            for cell in stadtform.edge_cells(shape, step=layer_step.get(shape.get('layer', 'motif'), 3.4)):
                if placed >= 34:
                    break
                x, y = cell
                if not self.inb(x, y) or self.t[y][x] not in OUTDOOR or self.t[y][x] == C.T_ICE:
                    continue
                if cell not in reach or cell in self.reserved or cell in self.occ:
                    continue
                if any(r['kind'] == 'arena' and r['rect'][0] <= x < r['rect'][0] + r['rect'][2]
                       and r['rect'][1] <= y < r['rect'][1] + r['rect'][3] for r in self.rooms):
                    continue
                if math.hypot(x + 0.5 - self.start[0], y + 0.5 - self.start[1]) < 3.5:
                    continue
                if math.hypot(x + 0.5 - self.exit[0], y + 0.5 - self.exit[1]) < 3.0:
                    continue
                kind = lk[ki % len(lk)]
                ki += 1
                if kind not in WALKABLE_PROPS and cell in door_cells:
                    kind = 'plant'
                if self.put(kind, x, y, None, 'stadtform'):
                    placed += 1
                    if kind not in WALKABLE_PROPS:
                        reach = _flood(self.t, self.w, self.h, self.block, self.start_tile)
        # Eingangs-Vorplatz: Pflanze seitlich der Schwelle, Bank versetzt.
        for d in self.doors:
            if d['b']['type'] not in ('shop', 'bar', 'home'):
                continue
            px, py = d['pos']
            ox, oy = d['out']
            dx, dy = ox - px, oy - py
            for side in (-1, 1):
                cx, cy = ox - dy * side, oy + dx * side
                if self.inb(cx, cy) and self.t[cy][cx] in OUTDOOR and (cx, cy) in reach:
                    if self.put('plant', cx, cy, None, 'stadtform'):
                        placed += 1
                    break
            bx, by = ox + dx - dy * 2, oy + dy + dx * 2
            if self.inb(bx, by) and self.t[by][bx] in OUTDOOR and (bx, by) in reach \
                    and (bx, by) not in door_cells and (bx, by) not in self.reserved:
                if self.put('bench', bx, by, None, 'stadtform'):
                    placed += 1
        self.stadtform_prop_count = placed

    # ------------------------------------------------------------ layout planning
    def split_lot(self, rect, a):
        x, y, w, h = rect
        if w >= h:
            self.alleys.append((x + a, y, 2, h, True))
            return (x, y, a, h), (x + a + 2, y, w - a - 2, h)
        self.alleys.append((x, y + a, w, 2, False))
        return (x, y, w, a), (x, y + a + 2, w, h - a - 2)

    def lots_main(self, rect):
        L = max(rect[2], rect[3])
        if L >= 18 and self.rng.random() < 0.85:
            side = self.rng.randint(5, min(7, L - 2 - 11))
            a, b = self.split_lot(rect, L - 2 - side)
            if self.rng.random() < 0.5:
                # mirror: put the side lot first
                self.alleys.pop()
                b, a = self.split_lot(rect, side)
            return a, [b]
        return rect, []

    def lots_homes(self, rect, depth=0):
        L = max(rect[2], rect[3])
        if L >= 12 and self.rng.random() < (0.8 if depth == 0 else 0.5):
            a = self.rng.randint(5, L - 7)
            r1, r2 = self.split_lot(rect, a)
            return self.lots_homes(r1, depth + 1) + self.lots_homes(r2, depth + 1)
        return [rect]

    def home_plan(self, lot):
        L = max(lot[2], lot[3])
        n = 1 if L < 9 else (2 if L < 13 or self.rng.random() < 0.5 else 3)
        if L >= 9 and self.rng.random() < 0.25:
            n = 1
        return {'lot': lot, 'specs': [{'kind': 'home'} for _ in range(n)], 'owner': 'civil',
                'restricted': False, 'type': 'home'}

    def mission_plan(self, mt, lot):
        d, rng = self.d, self.rng
        K = lambda k: {'kind': k}
        owner = 'corp'
        if mt == 'steal':
            main = 'lab' if d >= 3 and rng.random() < 0.5 else 'office'
            specs = [K(main), {'kind': 'vault', 'small': True}, K('office')]
            typ = 'bank'
        elif mt == 'kill':
            if d <= 1:
                specs, owner, typ = [K('hideout'), K('hideout'), K('hideout')], 'gang', 'hideout'
            elif d == 3:
                specs, typ = [K('office'), K('office'), K('lab')], 'office'
            else:
                specs, typ = [K('factory'), K('office' if d == 2 else 'factory')], 'factory'
        elif mt == 'destroy':
            specs = [K('factory'), K('lab' if d == 3 else 'factory')]
            typ = 'factory'
        elif mt == 'rescue':
            if d <= 2:
                specs = [K('hideout'), {'kind': 'hideout', 'small': True, 'special': 'cell'}, K('hideout')]
                owner, typ = 'gang', 'hideout'
            else:
                specs = [K('office' if d == 3 else 'factory'),
                         {'kind': 'office' if d == 3 else 'factory', 'small': True, 'special': 'cell'},
                         K('lab')]
                typ = 'office'
        else:
            specs = [K('office'), K('lab'), K('office')] if rng.random() < 0.5 else [K('lab'), K('office')]
            typ = 'office'
        return {'lot': lot, 'specs': specs, 'owner': owner, 'restricted': True, 'type': typ}

    def extra_plan(self, lot):
        d, rng = self.d, self.rng
        K = lambda k: {'kind': k}
        if d == 0:
            ch = 'hideout'
        elif d == 1:
            ch = rng.choice(('hideout', 'police', 'office'))
        elif d == 2:
            ch = rng.choice(('factory', 'factory', 'hideout'))
        elif d == 3:
            ch = rng.choice(('office', 'lab', 'bank', 'police'))
        else:
            ch = 'factory'
        if ch == 'hideout':
            return {'lot': lot, 'specs': [K('hideout'), K('hideout')], 'owner': 'gang',
                    'restricted': True, 'type': 'hideout'}
        if ch == 'police':
            return {'lot': lot, 'specs': [K('police'), K('police')], 'owner': 'law',
                    'restricted': True, 'type': 'police'}
        if ch == 'bank':
            return {'lot': lot, 'specs': [K('office'), {'kind': 'vault', 'small': True}, K('office')],
                    'owner': 'corp', 'restricted': True, 'type': 'bank'}
        if ch == 'lab':
            return {'lot': lot, 'specs': [K('lab'), K('office'), K('lab')], 'owner': 'corp',
                    'restricted': True, 'type': 'office'}
        if ch == 'factory':
            return {'lot': lot, 'specs': [K('factory'), K('factory'), K('office')], 'owner': 'corp',
                    'restricted': True, 'type': 'factory'}
        return {'lot': lot, 'specs': [K('office'), K('office'), K('lab')], 'owner': 'corp',
                'restricted': True, 'type': 'office'}

    def plan(self):
        rng, d = self.rng, self.d
        others = [b for b in self.blocks if b is not self.start_block and b is not self.arena_block]
        cx, cy = self.w / 2, self.h / 2
        others.sort(key=lambda b: math.hypot(b['rect'][0] + b['rect'][2] / 2 - cx,
                                             b['rect'][1] + b['rect'][3] / 2 - cy) + rng.random() * 3)
        if self.forced_plaza is not None and self.forced_plaza in others:
            others.remove(self.forced_plaza)
            self.plaza = self.forced_plaza
        else:
            self.plaza = others.pop(0)
        weights = ({'steal': 2, 'kill': 3, 'destroy': 1, 'rescue': 3, 'hack': 1},
                   {'steal': 3, 'kill': 2, 'destroy': 1, 'rescue': 2, 'hack': 2},
                   {'steal': 2, 'kill': 2, 'destroy': 4, 'rescue': 2, 'hack': 1},
                   {'steal': 3, 'kill': 2, 'destroy': 2, 'rescue': 1, 'hack': 4},
                   {'steal': 1, 'kill': 2, 'destroy': 4, 'rescue': 2, 'hack': 2})[d]
        nm = 1 if self.boss else (2 if self.floor <= 2 else 3)
        pool = dict(weights)
        mtypes = []
        for _ in range(nm):
            ks = sorted(pool)
            k = rng.choices(ks, [pool[q] for q in ks])[0]
            mtypes.append(k)
            del pool[k]
        far_b = [b for b in others if self.rect_dist(b['rect']) > 13.5]
        rng.shuffle(far_b)
        if len(far_b) < nm:
            raise _Fail('not enough far blocks')
        mblocks = far_b[:nm]
        rest = [b for b in others if b not in mblocks]
        rng.shuffle(rest)
        rest.sort(key=lambda b: self.rect_dist(b['rect']) > 13.5)
        if len(rest) < 2:
            raise _Fail('no room for shop/bar')
        plans = []
        for i, (mt, b) in enumerate(zip(mtypes, mblocks)):
            lot, side = self.lots_main(b['rect'])
            p = self.mission_plan(mt, lot)
            p['mission'] = (mt, 'm%d' % i)
            plans.append(p)
            plans += [self.home_plan(s) for s in side]
        K = lambda k: {'kind': k}
        sb = rest.pop(0)
        lot, side = self.lots_main(sb['rect'])
        plans.append({'lot': lot, 'specs': [K('shop'), K('office')], 'owner': 'civil',
                      'restricted': False, 'type': 'shop'})
        plans += [self.home_plan(s) for s in side]
        bb = rest.pop(0)
        lot, side = self.lots_main(bb['rect'])
        plans.append({'lot': lot, 'specs': [K('bar'), K('bar')], 'owner': 'civil',
                      'restricted': False, 'type': 'bar'})
        plans += [self.home_plan(s) for s in side]
        budget = 1 + self.floor // 4 + (1 if d >= 3 else 0)
        if self.forecourt is not None:      # no start block with flats here: keep one block for staff quarters
            budget = min(budget, max(0, len(rest) - 1))
        rng.shuffle(rest)
        for b in rest:
            if budget > 0 and self.rect_dist(b['rect']) > 13.5:
                budget -= 1
                lot, side = self.lots_main(b['rect'])
                plans.append(self.extra_plan(lot))
                plans += [self.home_plan(s) for s in side]
            else:
                lots = self.lots_homes(b['rect'])
                for j, s in enumerate(lots):
                    if j == 1 and min(s[2], s[3]) >= 6 and rng.random() < 0.4:
                        plans.append({'lot': s, 'specs': [K('bar')], 'owner': 'civil',
                                      'restricted': False, 'type': 'bar'})
                    else:
                        plans.append(self.home_plan(s))
        slots = [] if self.forecourt is not None else self.lots_homes(self.start_block['rect'])
        for s in slots:
            hp = self.home_plan(s)
            if len(slots) == 1:
                hp['specs'] = [K('home'), K('home'), K('home')]
                hp['nohost'] = True
            plans.append(hp)
        # secret room: attach to a civil building
        cands = [p for p in plans if p['owner'] == 'civil' and max(p['lot'][2], p['lot'][3]) >= 10
                 and not p.get('nohost')]
        if not cands:
            raise _Fail('no secret host')
        homes = [p for p in cands if p['type'] == 'home']
        host = rng.choice(homes if homes and rng.random() < 0.6 else cands)
        host['specs'] = [host['specs'][0], {'kind': 'secret', 'small': True, 'special': 'secret'}] \
            + host['specs'][1:]
        # arena
        if self.arena_block:
            x, y, w, h = self.arena_block['rect']
            aw = min(w, rng.randint(21, 25))
            if self.arch and self.arch.get('arena_w'):
                aw = min(w, self.arch['arena_w'])
            ax = x + (w - aw) // 2
            if w - aw >= 3:
                self.yards.append((x, y, ax - x, h))
                self.yards.append((ax + aw, y, x + w - ax - aw, h))
            plans.append({'lot': (ax, y, aw, h), 'specs': [K('arena')], 'owner': 'corp',
                          'restricted': False, 'type': 'arena',
                          'mission': ('boss', 'm%d' % nm)})
        for p in plans:
            self.make_building(p)
        self.chamfer_corners()
        for b in self.buildings:
            self.link(b)
        for b in self.buildings:
            self.entrances(b)
        for b in self.buildings:
            self.windows(b)
        if self.arch and self.arch.get('panorama'):
            for b in self.buildings:
                if b['type'] != 'arena':
                    continue
                x, y, w, h = b['lot']
                for i in range(x + 1, x + w - 1):
                    if self.t[y][i] == C.T_WALL and self.t[y - 1][i] == C.T_VOID:
                        self.t[y][i] = C.T_WALL_STEEL if (i - x) % 5 == 0 else C.T_WINDOW

    # ------------------------------------------------------------ plaza
    def do_plaza(self):
        x, y, w, h = self.plaza['rect']
        rng = self.rng
        left = rng.random() < 0.5
        pcx = x + w * (0.3 if left else 0.7)
        pcy = y + h * 0.5
        rx, ry = max(1.6, w * 0.2), max(1.6, h * 0.3)
        for j in range(y + 1, y + h - 1):
            for i in range(x + 1, x + w - 1):
                if ((i + 0.5 - pcx) / rx) ** 2 + ((j + 0.5 - pcy) / ry) ** 2 <= 1.0:
                    self.t[j][i] = C.T_ICE
        tx = x + int(w * (0.72 if left else 0.26))
        ty = y + h // 2
        if not self.put('xmas_tree', tx, ty):
            raise _Fail('no tree')
        for dx, dy in ((-1, 1), (1, 1)):
            if rng.random() < 0.8:
                self.put('gift', tx + dx, ty + dy)
        for cxy in ((x, y), (x + w - 1, y), (x, y + h - 1), (x + w - 1, y + h - 1)):
            self.put('streetlamp', *cxy)
        self.put('bench', tx - 2, ty - 1)
        self.put('bench', tx + 2, ty - 1)
        snow = [(i, j) for j in range(y + 1, y + h - 1) for i in range(x + 1, x + w - 1)
                if self.t[j][i] == C.T_SNOW and (i, j) not in self.occ]
        rng.shuffle(snow)
        n = 0
        for c in snow:
            if n >= 2:
                break
            if abs(c[0] - tx) + abs(c[1] - ty) >= 2 and self.put('snowman', *c):
                n += 1
        if n < 2:
            raise _Fail('snowmen')
        self.n_snowmen = n
        self.plaza_snow = snow

    # ------------------------------------------------------------ missions
    def do_missions(self):
        rng = self.rng
        for b in self.buildings:
            if not b['mission']:
                continue
            mt, tag = b['mission']
            rooms = b['rooms']
            normal = [r for r in rooms if not r['_sp'] and r['kind'] not in ('vault', 'secret')]
            name = rng.choice(TARGETS)
            if mt == 'steal':
                vault = [r for r in rooms if r['kind'] == 'vault']
                if not vault:
                    raise _Fail('no vault')
                room = vault[0]
                if not self.put_ring(room, 'safe', 1, tag):
                    raise _Fail('no safe')
                kind = 'scientist' if normal[0]['kind'] == 'lab' else 'guard'
                if not self.spawn(kind, rng.choice(normal), 'wander' if kind == 'scientist' else 'guard',
                                  'keycard', tag + '_key'):
                    raise _Fail('no manager')
            elif mt == 'kill':
                room = normal[-1]
                kind = ('gunner', 'gunner', 'heavy' if self.floor >= 4 else 'guard',
                        rng.choice(('guard', 'heavy')), rng.choice(('ninja', 'heavy')))[self.d]
                cells = self.room_free(room)
                cx = room['rect'][0] + room['rect'][2] / 2
                cy = room['rect'][1] + room['rect'][3] / 2
                cells.sort(key=lambda c: abs(c[0] + 0.5 - cx) + abs(c[1] + 0.5 - cy))
                if not cells or not self.npc(kind, cells[0][0], cells[0][1], room['id'], 'guard', None,
                                             rng.choice((None, 'credits', 'keycard')), tag):
                    raise _Fail('no target')
                bg = ('gunner', 'heavy') if b['owner'] == 'gang' and self.floor >= 3 else ('gunner', 'thug') if b['owner'] == 'gang' else ('guard', 'heavy')
                for i in range(rng.randint(1, 2)):   # Leibwaechter: wenige, aber echte
                    self.spawn(rng.choice(bg), room if i < 2 else rng.choice(normal), 'guard')
            elif mt == 'destroy':
                fr = [r for r in normal if r['kind'] in ('factory', 'lab')] or normal
                want = rng.randint(2, 3)
                got = 0
                for i in range(want):
                    got += self.put_ring(fr[i % len(fr)], 'generator', 1, tag)
                if got < 2:
                    got += self.put_ring(fr[0], 'generator', 2 - got, tag)
                if got < 2:
                    raise _Fail('generators')
                room = fr[0]
                b['has_destroy'] = True
            elif mt == 'rescue':
                cell = [r for r in rooms if r['_sp'] == 'cell']
                if not cell:
                    raise _Fail('no cell')
                room = cell[0]
                x, y, w, h = room['rect']
                cells = self.room_free(room)
                cells.sort(key=lambda c: abs(c[0] - x - w // 2) + abs(c[1] - y - h // 2))
                if not cells or not self.npc('hostage', cells[0][0], cells[0][1], room['id'], 'idle',
                                             None, None, tag):
                    raise _Fail('no hostage')
                for px, py, ra, rb in b['idoors']:
                    if ra is room or rb is room:
                        for dx, dy in N4:
                            if self._in(room, px + dx, py + dy):
                                self.put('cell_door', px + dx, py + dy, room['id'], tag)
                self.put_ring(room, 'bed', 1)
            elif mt == 'hack':
                room = normal[-1]
                x, y, w, h = room['rect']
                cells = [(i, j) for j in (y, y + h - 1) for i in range(x, x + w - 1)]
                rng.shuffle(cells)
                cells += [(i, j) for j in range(y + 1, y + h - 1) for i in range(x, x + w - 1)]
                ok = False
                for c in cells:
                    if self.put('mainframe', c[0], c[1], room['id'], tag):
                        ok = True
                        break
                if not ok:
                    raise _Fail('no mainframe')
            else:  # boss
                room = rooms[0]
                x, y, w, h = room['rect']
                for cxy in ((x, y), (x + w - 1, y), (x, y + h - 1), (x + w - 1, y + h - 1)):
                    self.put('streetlamp' if self.boss == 'krampus' else 'neon_sign', cxy[0], cxy[1], room['id'])
                bx, by = x + w // 2, y + h // 2
                if not self.npc(self.boss, bx, by, room['id'], 'idle', None, None, tag):
                    raise _Fail('no boss')
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        self.reserved.add((bx + dx, by + dy))
                self.put_ring(room, 'crate', rng.randint(4, 7))
                self.put_ring(room, 'barrel', rng.randint(2, 4))
                title = 'KRAMPUS.EXE' if self.boss == 'krampus' else 'N.I.K.O.L.A.U.S.'
                desc = ('Der Krampus-Mech wartet im Hof auf unartige Kinder. Bringt Feuerkraft mit - und Deckung.'
                        if self.boss == 'krampus' else
                        'Die abtrünnige Weihnachts-KI residiert in der Halle. Wart ihr brav? Egal - schaltet sie ab.')
                self.missions.append({'type': 'boss', 'tag': tag, 'room': room['id'],
                                      'title': title, 'wege': MISSION_WAYS['boss'],
                                      'desc': desc + ' Wege: ' + ' · '.join(MISSION_WAYS['boss']) + '.'})
                continue
            titles, descs = MTEXT[mt]
            self.missions.append({'type': mt, 'tag': tag, 'room': room['id'],
                                  'title': rng.choice(titles).format(n=name),
                                  'wege': MISSION_WAYS[mt],
                                  'desc': rng.choice(descs).format(n=name) +
                                          ' Wege: ' + ' · '.join(MISSION_WAYS[mt]) + '.'})
        self.missions.sort(key=lambda m: m['tag'])

    # ------------------------------------------------------------ furniture
    def tables(self, r, kind='table', maxn=4, step=3, chairs=True):
        x, y, w, h = r['rect']
        n = 0
        for j in range(y + 1 + (h > 5), y + h - 1, 2):
            for i in range(x + 1, x + w - 1, step):
                if n >= maxn or self.rng.random() < 0.2:
                    continue
                if self.put(kind, i, j, r['id']):
                    n += 1
                    if chairs:
                        opts = [(i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)]
                        self.rng.shuffle(opts)
                        for o in opts[:self.rng.randint(1, 2)]:
                            if self._in(r, *o):
                                self.put('chair', o[0], o[1], r['id'])
        return n

    def furnish(self, r):
        rng, kind, rid = self.rng, r['kind'], r['id']
        x, y, w, h = r['rect']
        area = w * h
        b = r['_b']
        if r['_sp'] == 'cell' or kind == 'arena':
            return
        if kind == 'secret':
            cells = self.interior(r)
            rng.shuffle(cells)
            ng = rng.randint(2, 3)
            for c in cells[:ng]:
                self.put('gift', c[0], c[1], rid)
            tier = (('shotgun', 'smg', 'katana'), ('shotgun', 'smg', 'katana'), ('rifle', 'flamer', 'shotgun'),
                    ('rocket', 'rifle', 'flamer'), ('rocket', 'minigun', 'rifle'))[self.d]
            self.item(rng.choice(tier), *cells[ng])
            self.item(rng.choice(('medkit', 'credits', 'shield', 'stim', 'grenade')), *cells[ng + 1])
            return
        if kind == 'home':
            self.put_ring(r, 'bed', 1)
            self.put_ring(r, 'sofa', 1 if area >= 12 else 0)
            if min(w, h) >= 4:
                self.tables(r, 'table', 1)
            self.put_ring(r, 'plant', 1)
            self.put_ring(r, rng.choice(('shelf', 'locker')), 1 if area >= 15 else 0)
            if rng.random() < 0.12:
                self.put_ring(r, 'gift', 1)
        elif kind == 'bar':
            if h >= 5 and w >= 5:
                for i in range(x + 1, x + min(w - 1, 6)):
                    self.put('bar_counter', i, y + 1, rid)
                self.npc('civilian', x + 2, y, rid, 'idle')
            else:
                for i in range(x + 1, x + w - 1):
                    if rng.random() < 0.8:
                        self.put('bar_counter', i, y, rid)
            self.tables(r, 'table', 2 + area // 14)
            self.put_ring(r, 'neon_sign', 1)
            self.put_ring(r, 'vending', 1 if rng.random() < 0.6 else 0)
            self.put_ring(r, 'sofa', 1 if area >= 24 else 0)
            self.put_ring(r, 'plant', 1)
        elif kind == 'shop':
            self.do_shop(r)
        elif kind in ('office', 'police'):
            if b['type'] == 'shop':     # storage room of the shop
                self.put_ring(r, 'crate', 2 + area // 10)
                self.put_ring(r, 'shelf', 2)
                return
            self.tables(r, 'desk', 1 + area // 9, 3)
            self.put_ring(r, 'terminal', 1)
            self.put_ring(r, 'locker', 1 + (kind == 'police') + area // 30)
            self.put_ring(r, 'plant', 1)
            self.put_ring(r, 'shelf', 1 if area >= 20 else 0)
            if rng.random() < 0.3:
                self.put_ring(r, 'vending', 1)
        elif kind == 'lab':
            self.put_ring(r, 'lab_tank', 2 + area // 16)
            self.put_ring(r, 'terminal', 1)
            self.put_ring(r, 'server', 1 + area // 20)
            self.put_ring(r, 'desk', 1)
            self.put_ring(r, 'plant', 1 if rng.random() < 0.5 else 0)
        elif kind == 'vault':
            self.put_ring(r, 'server', 1)
            self.put_ring(r, 'crate', 1)
            if not b['mission'] or b['mission'][0] != 'steal':
                self.put_ring(r, 'gift' if self.d == 4 else 'locker', 1)
        elif kind == 'factory':
            self.put_ring(r, 'crate', 3 + area // 8)
            if min(w, h) >= 5:
                self.tables(r, 'crate', 2, 4, chairs=False)
            self.put_ring(r, 'barrel', rng.randint(1, 2))
            if not b.get('has_destroy') and rng.random() < 0.5:
                self.put_ring(r, 'generator', 1)
            self.put_ring(r, 'locker', 1)
            if self.d == 4:
                self.put_ring(r, 'gift', rng.randint(1, 3))
        elif kind == 'hideout':
            self.put_ring(r, 'crate', 2 + area // 12)
            self.put_ring(r, 'sofa', 1)
            if min(w, h) >= 4:
                self.tables(r, 'table', 1)
            self.put_ring(r, 'barrel', 1 if rng.random() < 0.6 else 0)
            self.put_ring(r, 'locker', 1)
            self.put_ring(r, 'bed', 1 if rng.random() < 0.5 else 0)
            self.put_ring(r, 'neon_sign', 1 if rng.random() < 0.5 else 0)

    def do_shop(self, r):
        rng, rid = self.rng, r['id']
        x, y, w, h = r['rect']
        sides = [[(i, y, 0, 1) for i in range(x + 1, x + w - 1)],
                 [(i, y + h - 1, 0, -1) for i in range(x + 1, x + w - 1)],
                 [(x, j, 1, 0) for j in range(y + 1, y + h - 1)],
                 [(x + w - 1, j, -1, 0) for j in range(y + 1, y + h - 1)]]
        sides.sort(key=lambda s: -sum(1 for c in s if (c[0], c[1]) not in self.reserved))
        want = rng.randint(3, 4)
        fl = self.floor
        weapons = ['pistol', 'bat', 'tranq', 'snowgun', 'smg', 'shotgun', 'katana']
        if fl >= 4:
            weapons += ['rifle', 'flamer']
        if fl >= 7:
            weapons += ['rocket', 'minigun']
        weapons = weapons[-6:]
        goods = [rng.choice(weapons), 'medkit'] + rng.sample(
            ['grenade', 'ammo', 'shield', 'emp', 'molotov', 'stim', 'keycard', 'gluehwein',
             rng.choice(weapons)], 3)
        seen, kinds = set(), []
        for g in goods:
            if g not in seen:
                seen.add(g)
                kinds.append(g)
        placed = 0
        for side in sides:
            last = None
            for (i, j, dx, dy) in side:
                if placed >= want:
                    break
                if last is not None and abs(i - last[0]) + abs(j - last[1]) < 2:
                    continue
                it = (i + dx, j + dy)
                if it in self.reserved or it in self.occ or not self.free(*it) or it in self.item_occ:
                    continue
                if not self.put('pedestal', i, j, rid):
                    continue
                k = kinds[placed % len(kinds)]
                price = max(20, min(150, int(round(PRICES[k] * (1 + 0.05 * (fl - 1)) / 5.0)) * 5))
                self.item(k, it[0], it[1], price)
                self.reserved.add(it)
                last = (i, j)
                placed += 1
        if placed < 3:
            raise _Fail('shop too small')
        cells = self.room_free(r)
        cx, cy = x + w / 2, y + h / 2
        cells.sort(key=lambda c: abs(c[0] + 0.5 - cx) + abs(c[1] + 0.5 - cy))
        if not cells or not self.npc('merchant', cells[0][0], cells[0][1], rid, 'idle'):
            raise _Fail('no merchant')
        self.reserved.add(cells[0])
        self.put_ring(r, 'shelf', 2 + (w * h) // 12)
        self.put_ring(r, 'vending', 1)
        self.put_ring(r, 'plant', 1)

    # ------------------------------------------------------------ outdoors
    def outdoors(self):
        rng, w, h, t = self.rng, self.w, self.h, self.t
        # streetlamps: ruhiger Rhythmus, Licht ist Akzent kein Raster
        for sx in self.vstreets:
            for y in range(4, h - 3, 9):
                if t[y][sx] == C.T_SIDEWALK:
                    self.put('streetlamp', sx, y)
                gp = self.sg.get(('v', sx), 5) - 1
                if gp >= 4 and y + 3 < h - 1 and t[y + 3][sx + gp] == C.T_SIDEWALK:     # narrow lane: one side only
                    self.put('streetlamp', sx + gp, y + 3)
        for sy in self.hstreets:
            for x in range(5, w - 3, 10):
                if t[sy][x] == C.T_SIDEWALK:
                    self.put('streetlamp', x, sy)
                gp = self.sg.get(('h', sy), 5) - 1
                if gp >= 4 and x + 3 < w - 1 and t[sy + gp][x + 3] == C.T_SIDEWALK:
                    self.put('streetlamp', x + 3, sy + gp)
        for x in range(6, w - 4, 13):
            for y in (1, h - 2):
                if t[y][x] == C.T_SIDEWALK:
                    self.put('streetlamp', x, y)
        for y in range(6, h - 4, 13):
            for x in (1, w - 2):
                if t[y][x] == C.T_SIDEWALK:
                    self.put('streetlamp', x, y)
        # entrances: neon signs, cameras, turrets
        for d in self.doors:
            b = d['b']
            ox, oy = d['out']
            px, py = d['pos']
            lx, ly = (0, 1) if px != ox else (1, 0)
            sides = [(ox + lx, oy + ly), (ox - lx, oy - ly)]
            rng.shuffle(sides)
            if b['type'] in ('bar', 'shop') or (b['type'] == 'hideout' and rng.random() < 0.3):
                for sxy in sides:
                    if self.inb(*sxy) and t[sxy[1]][sxy[0]] in OUTDOOR and self.put('neon_sign', *sxy):
                        break
            elif b['owner'] == 'corp' and b['restricted'] and self.floor >= 3 and d['kind'] == C.T_DOOR_LOCKED:
                if self.inb(*sides[0]) and t[sides[0][1]][sides[0][0]] in OUTDOOR:
                    self.put('camera', *sides[0])
                if rng.random() < (0.35 + 0.1 * self.d) and self.inb(*sides[1]) \
                        and t[sides[1][1]][sides[1][0]] in OUTDOOR:
                    self.put('turret', *sides[1])
        # cars on horizontal streets
        ncar = 0
        for sy in self.hstreets:
            if self.sg.get(('h', sy), 5) != 5:
                continue
            for lane in (sy + 1, sy + 3):
                x = 4 + rng.randint(0, 4)
                while x < w - 6:
                    side_y = lane - 1 if lane == sy + 1 else lane + 1
                    if t[lane][x] == C.T_STREET and t[lane][x + 1] == C.T_STREET \
                            and t[side_y][x] == C.T_SIDEWALK and t[side_y][x + 1] == C.T_SIDEWALK \
                            and (x, side_y) not in self.reserved and (x + 1, side_y) not in self.reserved \
                            and rng.random() < 0.4 and ncar < 9:
                        if self.put('car', x, lane):
                            ncar += 1
                            x += 3
                    x += rng.randint(3, 6)
        # sidewalk furniture
        side = [(x, y) for sx in self.vstreets for x in (sx, sx + self.sg.get(('v', sx), 5) - 1)
                for y in range(3, h - 3) if t[y][x] == C.T_SIDEWALK]
        side += [(x, y) for sy in self.hstreets for y in (sy, sy + self.sg.get(('h', sy), 5) - 1)
                 for x in range(3, w - 3) if t[y][x] == C.T_SIDEWALK]
        rng.shuffle(side)
        wall_side = [c for c in side if any(t[c[1] + dy][c[0] + dx] in (C.T_WALL, C.T_WINDOW)
                                            for dx, dy in N4)]
        want = [('atm', rng.randint(1, 2)), ('vending', rng.randint(2, 3))]
        i = 0
        for kind, n in want:
            k = 0
            while k < n and i < len(wall_side):
                if self.put(kind, *wall_side[i]):
                    k += 1
                i += 1
        i = 0
        for kind, n in (('hydrant', rng.randint(3, 5)), ('bench', rng.randint(2, 4))):
            k = 0
            while k < n and i < len(side):
                if self.put(kind, *side[i]):
                    k += 1
                i += 1
        # alleys
        self.fire = []
        alleys = list(self.alleys)
        rng.shuffle(alleys)
        for ax, ay, aw, ah, vert in alleys:
            line = [(ax, ay + k) for k in range(1, ah - 1)] if vert else [(ax + k, ay) for k in range(1, aw - 1)]
            other = (1, 0) if vert else (0, 1)
            n = 0
            want_fire = len(self.fire) < 3
            for c in line:
                if n >= 4:
                    break
                if rng.random() < 0.45:
                    kind = rng.choice(('dumpster', 'dumpster', 'crate', 'crate', 'barrel'))
                    if want_fire:
                        kind = 'fire_barrel'
                    if self.put(kind, *c):
                        n += 1
                        if kind == 'fire_barrel':
                            want_fire = False
                            self.fire.append((c, (c[0] + other[0], c[1] + other[1])))
            end = (ax + 1, ay + ah - 1) if vert else (ax + aw - 1, ay + 1)
            if rng.random() < 0.3:
                self.put('gift', *end)
        psnow = [c for c in self.plaza_snow if c not in self.occ]
        k = 0
        while len(self.fire) < 2 and k < len(psnow):
            c = psnow[k]
            k += 1
            if self.put('fire_barrel', *c):
                self.fire.append((c, (c[0] + 1, c[1])))
        # yards: gifts, snowmen, barrels
        ngift = sum(1 for p in self.props if p['kind'] == 'gift' and p['room'] is None)
        yards = list(self.yards)
        rng.shuffle(yards)
        for yx, yy, yw, yh in yards:
            cells = [(i, j) for j in range(yy, yy + yh) for i in range(yx, yx + yw)
                     if t[j][i] == C.T_SNOW and (i, j) not in self.occ]
            if not cells:
                continue
            rng.shuffle(cells)
            if ngift < 5 and self.put('gift', *cells[0]):
                ngift += 1
            if len(cells) > 3 and self.n_snowmen < 4 and rng.random() < 0.5:
                if self.put('snowman', *cells[1]):
                    self.n_snowmen += 1
            if len(cells) > 5 and rng.random() < 0.4:
                self.put('barrel', *cells[2])
        k = 0
        while ngift < 3 and k < len(psnow):
            if self.put('gift', *psnow[-1 - k]):
                ngift += 1
            k += 1
        nb = sum(1 for p in self.props if p['kind'] == 'barrel' and p['room'] is None)
        snow = self.out_cells(C.T_SNOW)
        k = 0
        while nb < 3 and k < len(snow):
            if snow[k] not in self.plaza_snow and self.put('barrel', *snow[k]):
                nb += 1
            k += 1

    def out_cells(self, tile, far=False):
        out = [(x, y) for y in range(1, self.h - 1) for x in range(1, self.w - 1)
               if self.t[y][x] == tile and (x, y) not in self.occ and (x, y) not in self.npc_occ
               and (x, y) not in self.secret_int]
        if tile == C.T_SNOW:
            out = [c for c in out if not any(self._in(r, *c) for r in self.rooms if r['kind'] == 'arena')]
        if far:
            out = [c for c in out if self.far(c[0], c[1], 15)]
        self.rng.shuffle(out)
        return out

    def near_free(self, x, y):
        for rad in range(0, 3):
            for dx in range(-rad, rad + 1):
                for dy in range(-rad, rad + 1):
                    c = (x + dx, y + dy)
                    if self.free(*c) and self.t[c[1]][c[0]] in OUTDOOR and c not in self.npc_occ:
                        return c
        return None

    def block_loop(self, b):
        x, y, w, h = b['rect']
        pts = [self.near_free(x - 1, y - 1), self.near_free(x + w, y - 1),
               self.near_free(x + w, y + h), self.near_free(x - 1, y + h)]
        return [p for p in pts if p]

    # ------------------------------------------------------------ population
    def guard_kind(self, owner):
        rng, fl = self.rng, self.floor
        if owner == 'gang':
            return 'thug' if rng.random() < 0.35 else 'gunner'   # fewer, more shooters than bat-mass
        if owner == 'law':
            return 'cop'
        q = rng.random()
        if fl >= 9 and q < 0.16:
            return 'elfbot'   # was 0.45: elfbot swarms were pure mass
        if fl >= 6 and q < 0.62:
            return 'ninja' if rng.random() < 0.5 else 'heavy'
        if fl >= 3 and q < 0.34 + 0.03 * fl:
            return 'heavy'
        return 'guard'

    def populate(self):
        rng, fl, d = self.rng, self.floor, self.d
        target = int(20 + 1.6 * fl + (self.np - 2) * 2)   # Lian: deutlich weniger Spawn, einzelne staerker
        # buildings
        nres = max(1, sum(1 for b in self.buildings if b['restricted']))
        per_b = max(1, min(2, int(round(target * 0.26 / nres))))
        for b in self.buildings:
            normal = [r for r in b['rooms'] if not r['_sp'] and r['kind'] not in ('vault', 'secret', 'arena')]
            if not normal:
                continue
            if b['restricted']:
                n = per_b
                for k in range(n):
                    kind = self.guard_kind(b['owner'])
                    r = normal[0] if k == 0 else rng.choice(normal)
                    if k % 2 == 0:
                        beh = 'guard'
                    else:
                        beh = 'wander' if b['owner'] == 'gang' else 'patrol'
                    drops = 'keycard' if kind in ('guard', 'cop') and rng.random() < 0.25 else None
                    self.spawn(kind, r, beh, drops)
                for r in normal:
                    if r['kind'] == 'lab':
                        for _ in range(rng.randint(1, 2)):
                            self.spawn('scientist', r, 'wander', 'keycard' if rng.random() < 0.15 else None)
            else:
                for r in normal:
                    if r['kind'] == 'home' and rng.random() < 0.6:
                        self.spawn('civilian', r, rng.choice(('wander', 'idle')))
                    elif r['kind'] == 'bar':
                        for _ in range(rng.randint(2, 3)):
                            self.spawn('civilian', r, rng.choice(('wander', 'idle')))
                        if d <= 1 and rng.random() < 0.25:
                            self.spawn('gunner' if rng.random() < 0.5 else 'thug', r, 'idle')
        # hobos
        for c, o in self.fire:
            for dx, dy in rng.sample(N4, 4)[:rng.randint(1, 2)]:
                self.npc('hobo', c[0] + dx, c[1] + dy, None, 'idle')
        side = self.out_cells(C.T_SIDEWALK)
        snow_far = self.out_cells(C.T_SNOW, far=True)
        side_far = [c for c in side if self.far(c[0], c[1], 15)]
        blocks = list(self.blocks)

        def civ():
            if side:
                c = side.pop()
                self.npc('civilian', c[0], c[1], None, 'wander')

        def patrol(kind, pool_blocks):
            rng.shuffle(pool_blocks)
            for b in pool_blocks:
                loop = self.block_loop(b)
                if len(loop) >= 2 and self.npc(kind, loop[0][0], loop[0][1], None, 'patrol', loop):
                    return True
            return False

        def hostile_out():
            if fl >= 9:
                kind = 'elfbot'
            elif d <= 1:
                kind = rng.choice(('thug', 'gunner', 'thug'))
            elif fl >= 3 and rng.random() < 0.5:
                return patrol('drone', [b for b in blocks if self.rect_dist(b['rect']) > 16])
            else:
                kind = rng.choice(('thug', 'gunner'))
            pool = snow_far if snow_far and rng.random() < 0.7 else side_far
            if pool:
                c = pool.pop()
                return self.npc(kind, c[0], c[1], None, 'wander') is not None
            return False

        for _ in range(4 + (1 if d <= 1 else 0) + (self.np > 2)):
            civ()
        ncop = rng.randint(1, 2) + (2 if d == 3 else 1 if d in (1, 4) else 0)
        for _ in range(ncop):
            patrol('cop', list(blocks))
        for _ in range((2, 2, 1, 0, 0)[d]):
            hostile_out()
        if fl >= 3:
            for _ in range(1 + (1 if d >= 2 else 0) + (1 if d == 3 else 0)):
                patrol('drone', [b for b in blocks if self.rect_dist(b['rect']) > 16])
        if fl >= 9:
            for _ in range(1):
                if not snow_far and not side_far:
                    break
                c = (snow_far or side_far).pop()
                k = 0
                for dx, dy in ((0, 0), (1, 0), (0, 1), (-1, 0), (0, -1), (1, 1)):
                    if k < 2 and self.npc('elfbot', c[0] + dx, c[1] + dy, None, 'wander'):
                        k += 1
        if rng.random() < 0.5:
            cells = [c for c in self.plaza_snow if self.t[c[1]][c[0]] == C.T_SNOW and self.free(*c) and c not in self.occ] \
                or self.out_cells(C.T_SNOW)
            if cells:
                c = rng.choice(cells)
                self.npc('reindeer', c[0], c[1], None, 'wander', None, None, 'rudi')
        guard = 0
        while len(self.npcs) < target and guard < 60:
            guard += 1
            if guard % 6 == 0:   # fill with residents, not enemy mass
                hostile_out()
            else:
                civ()
        # trim surplus (only untagged street civilians)
        extra = len(self.npcs) - (target + 3)
        if extra > 0:
            for n in [n for n in self.npcs if n['kind'] == 'civilian' and n['room'] is None][:extra]:
                self.npcs.remove(n)
                self.npc_occ.discard((int(n['x']), int(n['y'])))
        # Feind-Budget: ruhige Zielkurve statt Viertel-Spitzen, Solo weniger
        # statt nur weniger HP. Missionsziele, Bosse und Schluesselkarten bleiben.
        _hostile = ('thug', 'gunner', 'heavy', 'ninja', 'guard', 'cop', 'drone', 'elfbot')
        _budget = int((9 + fl) if self.np >= 2 else (7 + 0.8 * fl))
        _foes = [n for n in self.npcs if n['kind'] in _hostile]
        if len(_foes) > _budget:
            # Nur Strassen-Feinde ohne Auftrag/Schluessel: Innenwachen sind
            # Bodyguards/Missionslogik, Cops/Elfbots haben Mindestzahlen.
            _drop = [n for n in _foes if not n.get('tag') and not n.get('drops')
                     and n.get('room') is None]
            rng.shuffle(_drop)
            _removed = 0
            for n in _drop:
                if len(_foes) - _removed <= _budget:
                    break
                if n['kind'] == 'cop' and sum(1 for q in self.npcs if q['kind'] == 'cop') <= 1:
                    continue
                if n['kind'] == 'elfbot' and fl >= 9 and \
                        sum(1 for q in self.npcs if q['kind'] == 'elfbot') <= 2:
                    continue
                self.npcs.remove(n)
                self.npc_occ.discard((int(n['x']), int(n['y'])))
                _removed += 1
            while len(self.npcs) < 24:   # Stadt bleibt belebt, nicht leer
                _before = len(self.npcs)
                civ()
                if len(self.npcs) == _before:
                    break

    def loot(self):
        rng = self.rng
        for r in self.rooms:
            if r['kind'] in ('secret', 'arena', 'shop') or r['_sp']:
                continue
            p = 0.5 if r['restricted'] else 0.18
            if r['kind'] == 'vault':
                p = 1.0
            if rng.random() < p:
                cells = [c for c in self.room_free(r) if c not in self.reserved]
                if not cells:
                    continue
                c = rng.choice(cells)
                if r['kind'] == 'vault':
                    kind = rng.choice(('credits', 'datachip', 'credits'))
                elif r['restricted']:
                    kind = rng.choice(('ammo', 'ammo', 'credits', 'medkit', 'grenade', 'emp', 'stim',
                                       'datachip', 'molotov', 'pistol', 'smg' if self.floor >= 3 else 'bat'))
                else:
                    kind = rng.choice(('cookie', 'gluehwein', 'cookie', 'credits', 'ammo', 'bat'))
                self.item(kind, c[0], c[1], 0)
        snow = self.out_cells(C.T_SNOW)
        for c in snow[:rng.randint(1, 3)]:
            self.item(rng.choice(('cookie', 'ammo', 'gluehwein', 'molotov', 'credits')), c[0], c[1], 0)

    # ------------------------------------------------------------ connectivity repair
    def fix(self):
        w, h, t = self.w, self.h, self.t
        for _ in range(25):
            reach = _flood(t, w, h, self.block, self.start_tile)
            bad = [(x, y) for y in range(h) for x in range(w)
                   if t[y][x] in PASSABLE and (x, y) not in self.block
                   and (x, y) not in reach and (x, y) not in self.secret_int]
            kill = []
            keep = ('pedestal', 'xmas_tree', 'snowman')
            for (x, y) in bad:
                for dx, dy in N4:
                    c = (x + dx, y + dy)
                    if c in self.block:
                        p = self.occ.get(c)
                        if p is not None and not p['tag'] and p['kind'] not in keep:
                            if p not in kill:
                                kill.append(p)
                            break
            for p in self.props:
                if p['tag'] and p['kind'] not in WALKABLE_PROPS:
                    cells = _prop_cells(p)
                    adj = [(cx + dx, cy + dy) for cx, cy in cells for dx, dy in N4]
                    if not any(a in reach for a in adj):
                        bad.append(cells[0])
                        for a in adj:
                            q = self.occ.get(a)
                            if q is not None and not q['tag'] and a in self.block and q not in kill \
                                    and q['kind'] not in keep:
                                kill.append(q)
            if not bad:
                return
            if not kill:
                raise _Fail('disconnected')
            for p in kill:
                self.unput(p)
        raise _Fail('could not repair')

    # ------------------------------------------------------------ main
    def build(self):
        if self.arch:
            self.grid_arch()
        else:
            self.grid()
        self.plan()
        self.do_plaza()
        if self.arch and self.arch.get('stalls'):
            self.market_stalls()
        if self.forecourt is not None:
            self.do_forecourt()
        self.do_missions()
        for r in self.rooms:
            self.furnish(r)
        self.outdoors()
        self.stadtform_props()
        self.populate()
        self.loot()
        self.fix()
        # round 3 safety net: a keycard must be obtainable without passing a locked door - else the shop sells one
        tl = [[C.T_WALL if v == C.T_DOOR_LOCKED else v for v in row] for row in self.t]
        opn = _flood(tl, self.w, self.h, self.block, self.start_tile)
        if not any(n.get('drops') == 'keycard' and (int(n['x']), int(n['y'])) in opn for n in self.npcs) \
                and not any(it['kind'] == 'keycard' and (int(it['x']), int(it['y'])) in opn for it in self.items):
            priced = [it for it in self.items if it['price'] > 0 and it['kind'] != 'medkit'
                      and (int(it['x']), int(it['y'])) in opn]
            if not priced:
                raise _Fail('no keycard source')
            priced[-1]['kind'] = 'keycard'
            priced[-1]['price'] = max(20, min(150, int(round(PRICES['keycard'] * (1 + 0.05 * (self.floor - 1)) / 5.0)) * 5))
        nshop = sum(1 for r in self.rooms if r['kind'] == 'shop')
        if nshop != 1 or sum(1 for n in self.npcs if n['kind'] == 'merchant') != 1:
            raise _Fail('shop count')
        cnt = {}
        for p in self.props:
            cnt[p['kind']] = cnt.get(p['kind'], 0) + 1
        rk = [r['kind'] for r in self.rooms]
        if cnt.get('xmas_tree') != 1 or not 2 <= cnt.get('snowman', 0) <= 4 or cnt.get('gift', 0) < 3 \
                or rk.count('home') < 2 or rk.count('bar') < 1 or rk.count('secret') != 1:
            raise _Fail('counts')
        for it in self.items:
            if it['price'] > 0:
                c = (int(it['x']), int(it['y']))
                if not any(self.occ.get((c[0] + dx, c[1] + dy), {}).get('kind') == 'pedestal' for dx, dy in N4):
                    raise _Fail('pedestal lost')
        if sum(1 for it in self.items if it['price'] > 0) < 3:
            raise _Fail('shop items')
        rooms = [{k: v for k, v in r.items() if not k.startswith('_')} for r in self.rooms]
        dname = C.DISTRICTS[self.d][0]
        name = '%s - Sektor %d / %s' % (dname, self.rng.randint(2, 99), self.rng.choice(STREETS))
        lvl = {'w': self.w, 'h': self.h, 'tiles': self.t, 'floor': self.floor, 'district': self.d,
               'rooms': rooms, 'props': self.props, 'npcs': self.npcs, 'items': self.items,
               'missions': self.missions, 'start': self.start, 'exit': self.exit, 'name': name,
               'stadtform': self.stadtform_shapes, 'stadtform_motif': stadtform.motif(self.floor)[0],
               'handdesign': stadtform.handdesign_meta(self.floor, self.w, self.h, (self.arena_block['rect'] if getattr(self, 'arena_block', None) else (self.plaza['rect'] if getattr(self, 'plaza', None) else None)), getattr(self, '_hand_snap', None)),
               'hand_routes': getattr(self, 'hand_routes', {}),
               'notches': self.notches, 'entrances': self.entrance_meta,
               'indoor': self.d == 4}      # Nordpol-Tower: the whole floor is inside the tower
        if self.arch:
            A = self.arch
            lvl['name'] = '%s - %s' % (dname, A['name'])
            lvl['arch'] = A['name']
            lvl['void_look'] = A.get('void', 'roof')
            lvl['streets'] = any(v >= 5 for v in self.sg.values())
            if self.indoor_rects:           # floor 9: forecourt outside, tower inside (districts.py switches game.indoor)
                lvl['indoor'] = False
                lvl['indoor_rects'] = list(self.indoor_rects)
                lvl['out_theme'] = 3        # tile look of the forecourt (Konzernviertel snow and paving)
        return lvl


# ---------------------------------------------------------------- validation
def blocked_cells(level):
    out = set()
    for p in level['props']:
        if p['kind'] not in WALKABLE_PROPS:
            out.update(_prop_cells(p))
    return out


def validate(level):
    """Returns a list of problems (empty = fine)."""
    errs = []
    w, h, t = level['w'], level['h'], level['tiles']
    valid_t = {v for k, v in vars(C).items() if k.startswith('T_') and isinstance(v, int)}
    for y in range(h):
        for x in range(w):
            v = t[y][x]
            if v not in valid_t:
                errs.append('bad tile')
            if (x in (0, w - 1) or y in (0, h - 1)) and v != C.T_VOID:
                errs.append('border not void')
    blocked = blocked_cells(level)
    st = (int(level['start'][0]), int(level['start'][1]))
    if st in blocked or t[st[1]][st[0]] not in FLOORSET:
        errs.append('start blocked')
        return errs
    reach = _flood(t, w, h, blocked, st)
    secret = [r for r in level['rooms'] if r['kind'] == 'secret']
    if len(secret) != 1:
        errs.append('secret count')
    sec = set()
    for r in secret:
        x, y, rw, rh = r['rect']
        sec.update((i, j) for j in range(y, y + rh) for i in range(x, x + rw))
    ex = (int(level['exit'][0]), int(level['exit'][1]))
    if ex not in reach:
        errs.append('exit unreachable')
    for r in level['rooms']:
        if r['kind'] == 'secret':
            continue
        x, y, rw, rh = r['rect']
        if not any((i, j) in reach for j in range(y, y + rh) for i in range(x, x + rw)):
            errs.append('room %d unreachable' % r['id'])
    for n in level['npcs']:
        c = (int(n['x']), int(n['y']))
        if not (0 <= c[0] < w and 0 <= c[1] < h) or t[c[1]][c[0]] not in FLOORSET or c in blocked:
            errs.append('npc on solid %s' % n['kind'])
        elif c not in reach and (n['tag'] or n['kind'] == 'merchant'):
            errs.append('npc unreachable %s' % n['kind'])
        if n['kind'] in HOSTILE and math.hypot(n['x'] - level['start'][0], n['y'] - level['start'][1]) < 12:
            errs.append('hostile near start')
    for it in level['items']:
        c = (int(it['x']), int(it['y']))
        if t[c[1]][c[0]] not in FLOORSET or c in blocked:
            errs.append('item on solid')
        elif c not in reach and c not in sec:
            errs.append('item unreachable')
    tags = [m['tag'] for m in level['missions']]
    if len(set(tags)) != len(tags):
        errs.append('dup tags')
    for m in level['missions']:
        objs = [p for p in level['props'] if p['tag'] == m['tag'] and p['kind'] != 'cell_door']
        who = [n for n in level['npcs'] if n['tag'] == m['tag']]
        if not objs and not who:
            errs.append('mission without object')
        for p in objs:
            cells = _prop_cells(p)
            if not any((cx + dx, cy + dy) in reach for cx, cy in cells for dx, dy in N4):
                errs.append('mission prop unreachable')
    for p in level['props']:
        for cx, cy in _prop_cells(p):
            if not (0 <= cx < w and 0 <= cy < h) or t[cy][cx] not in FLOORSET:
                errs.append('prop on bad tile %s' % p['kind'])
    # round 3: outline levels
    for r in level['rooms']:
        if r['kind'] == 'arena':
            x, y, rw, rh = r['rect']
            if rw < 19 or rh < 12:
                errs.append('arena too small')
            if any(t[j][i] not in FLOORSET for j in range(y, y + rh) for i in range(x, x + rw)):
                errs.append('arena not open')
            if sum(1 for c in blocked if x + 2 <= c[0] < x + rw - 2 and y + 2 <= c[1] < y + rh - 2) > 0:
                errs.append('arena lanes blocked')
    hd = level.get('handdesign')
    if level.get('arch'):
        if not hd or not hd.get('landmark'):
            errs.append('handdesign missing')
        layers = {sh.get('layer') for sh in level.get('stadtform') or []}
        if not {'axis', 'loop', 'quiet', 'discovery', 'cover'} <= layers:
            errs.append('handdesign layers missing')
        if len(reach) < 500:
            errs.append('playable area too small')
        if level.get('streets'):
            run = best = 0
            for row in t:
                run = 0
                for v in row:
                    run = run + 1 if v == C.T_STREET else 0
                    best = max(best, run)
            if best < 14:
                errs.append('no street lane')
        for (x, y, rw, rh) in level.get('indoor_rects', ()):
            if not (0 <= x and 0 <= y and x + rw <= w and y + rh <= h):
                errs.append('indoor rect outside map')
            if x <= st[0] < x + rw and y <= st[1] < y + rh:
                errs.append('start inside the tower')
        # a locked door must never be the only way: every mission object is reachable with locked doors as walls
        # or at least one keycard carrier / shop keycard is reachable without passing a locked door
        tl = [[C.T_WALL if v == C.T_DOOR_LOCKED else v for v in row] for row in t]
        open_reach = _flood(tl, w, h, blocked, st)
        key = any(n.get('drops') == 'keycard' and (int(n['x']), int(n['y'])) in open_reach for n in level['npcs']) \
            or any(it['kind'] == 'keycard' and (int(it['x']), int(it['y'])) in open_reach for it in level['items'])
        level['keycard_free'] = bool(key)
        if not key and any(C.T_DOOR_LOCKED in row for row in t):
            errs.append('no keycard source in front of the locked doors')
    return errs


def generate(floor, seed, n_players=2):
    floor = max(1, min(C.TOTAL_FLOORS, int(floor)))
    n_players = max(1, int(n_players))
    base = int(seed) * 1000 + floor
    last = None
    for attempt in range(60):
        # round 3: the floor's own layout first; any failure or invalid result falls back to the classic generator
        use_arch = USE_ARCH and floor in ARCH and attempt < 30
        try:
            lvl = _Gen(floor, base + attempt * 7919, n_players, use_arch).build()
        except _Fail:
            continue
        except Exception:
            if not use_arch:
                raise
            continue
        errs = validate(lvl)
        if not errs:
            return lvl
        if use_arch:
            continue
        last = lvl
        if attempt >= 49:
            break
    if last is None:
        raise RuntimeError('levelgen: could not build a level for floor %d seed %d' % (floor, seed))
    # last resort: strip every untagged blocking prop
    last['props'] = [p for p in last['props'] if p['tag'] or p['kind'] in WALKABLE_PROPS
                     or p['kind'] in ('xmas_tree', 'streetlamp')]
    return last


if __name__ == '__main__':
    import time
    t0 = time.perf_counter()
    L = generate(1, 1)
    print(L['name'], L['w'], L['h'], len(L['rooms']), 'rooms', len(L['npcs']), 'npcs',
          '%.1f ms' % ((time.perf_counter() - t0) * 1000))
