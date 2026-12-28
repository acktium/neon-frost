"""Independent validation of levelgen.generate(): floors 1-10 x 30 seeds. Dumps _preview_level.txt."""
import math
import os
import sys
import time
from collections import Counter

import const as C
import levelgen

# streetlamp/hydrant: exact small footprints (10x10/16x16), tile stays passable - same as levelgen.WALKABLE_PROPS
WALKABLE = ('elevator', 'gift', 'chair', 'camera', 'neon_sign', 'cell_door', 'plant', 'streetlamp', 'hydrant')
HOSTILE = ('thug', 'gunner', 'guard', 'heavy', 'ninja', 'drone', 'elfbot', 'krampus', 'nikolaus')
DOORS = (C.T_DOOR, C.T_DOOR_LOCKED, C.T_DOOR_OPEN)
PASS = set(C.FLOOR_TILES) | set(DOORS)
VALID_T = {v for k, v in vars(C).items() if k.startswith('T_') and isinstance(v, int)}
ROOM_KINDS = ('home', 'bar', 'shop', 'office', 'lab', 'vault', 'factory', 'hideout', 'police', 'secret', 'arena')
N4 = ((1, 0), (-1, 0), (0, 1), (0, -1))


def cells_of(p):
    if p['kind'] in ('car', 'mainframe'):
        return [(int(p['x'] - 0.5), int(p['y'])), (int(p['x'] + 0.5), int(p['y']))]
    if p['kind'] == 'elevator':
        x, y = int(p['x'] - 0.5), int(p['y'] - 0.5)
        return [(x, y), (x + 1, y), (x, y + 1), (x + 1, y + 1)]
    return [(int(p['x']), int(p['y']))]


def room_at(L, x, y):
    for r in L['rooms']:
        rx, ry, rw, rh = r['rect']
        if rx <= x < rx + rw and ry <= y < ry + rh:
            return r
    return None


def check(L, floor, n_players):
    E = []
    w, h, t = L['w'], L['h'], L['tiles']
    if len(t) != h or any(len(row) != w for row in t):
        return ['tile dims']
    for y in range(h):
        for x in range(w):
            if type(t[y][x]) is not int or t[y][x] not in VALID_T:
                E.append('bad tile id')
            if (x in (0, w - 1) or y in (0, h - 1)) and t[y][x] != C.T_VOID:
                E.append('border')
    if L['floor'] != floor or L['district'] != (floor - 1) // 2:
        E.append('floor/district')
    if not (35 <= w <= 85 and 36 <= h <= 75):  # arch layouts: tall tower/street floors
        E.append('size')
    # rooms
    kinds = Counter(r['kind'] for r in L['rooms'])
    for i, r in enumerate(L['rooms']):
        if r['id'] != i or r['kind'] not in ROOM_KINDS or r['owner'] not in ('corp', 'gang', 'law', 'civil'):
            E.append('room fields')
        rx, ry, rw, rh = r['rect']
        if rw < 3 or rh < 3 or rx < 2 or ry < 2 or rx + rw > w - 2 or ry + rh > h - 2:
            E.append('room rect %s' % (r['rect'],))
        for j in range(ry, ry + rh):
            for i2 in range(rx, rx + rw):
                if t[j][i2] not in C.FLOOR_TILES:
                    E.append('room interior solid')
    if kinds['secret'] != 1:
        E.append('secret count %d' % kinds['secret'])
    if kinds['shop'] != 1:
        E.append('shop count')
    if kinds['bar'] < 1 or kinds['home'] < 2:
        E.append('bar/home count')
    sec = set()
    for r in L['rooms']:
        if r['kind'] == 'secret':
            rx, ry, rw, rh = r['rect']
            if not (3 <= rw <= 4 and 3 <= rh <= 4):
                E.append('secret size')
            for j in range(ry - 1, ry + rh + 1):
                for i in range(rx - 1, rx + rw + 1):
                    inside = rx <= i < rx + rw and ry <= j < ry + rh
                    if inside:
                        sec.add((i, j))
                    elif t[j][i] != C.T_WALL:
                        E.append('secret not enclosed by T_WALL')
            inside_stuff = [p for p in L['props'] if p['kind'] == 'gift' and (int(p['x']), int(p['y'])) in sec]
            inside_items = [it for it in L['items'] if (int(it['x']), int(it['y'])) in sec]
            if not (2 <= len(inside_stuff) + len(inside_items)) or not any(
                    it['kind'] in C.WEAPONS for it in inside_items):
                E.append('secret loot')
        if r['kind'] == 'vault':
            rx, ry, rw, rh = r['rect']
            for j in range(ry - 1, ry + rh + 1):
                for i in range(rx - 1, rx + rw + 1):
                    if not (rx <= i < rx + rw and ry <= j < ry + rh) and t[j][i] not in (
                            C.T_WALL_STEEL, C.T_DOOR_LOCKED):
                        E.append('vault walls')
        if r['kind'] == 'arena':
            if max(r['rect'][2:]) < 17 or min(r['rect'][2:]) < 12:
                E.append('arena too small')
    # props
    occ = {}
    blocked = set()
    for p in L['props']:
        if p['kind'] not in C.PROP_KINDS:
            E.append('prop kind %s' % p['kind'])
        if not isinstance(p['variant'], int) or 'room' not in p or 'tag' not in p:
            E.append('prop fields')
        for c in cells_of(p):
            if not (0 < c[0] < w - 1 and 0 < c[1] < h - 1):
                E.append('prop oob')
                continue
            if c in occ:
                E.append('two props on tile %s/%s' % (p['kind'], occ[c]['kind']))
            occ[c] = p
            if t[c[1]][c[0]] not in C.FLOOR_TILES:
                E.append('prop on solid/door %s' % p['kind'])
            if p['kind'] not in WALKABLE:
                blocked.add(c)
    for y in range(h):
        for x in range(w):
            if t[y][x] in DOORS:
                for dx, dy in N4:
                    if (x + dx, y + dy) in blocked:
                        E.append('blocking prop next to door')
    pk = Counter(p['kind'] for p in L['props'])
    if pk['xmas_tree'] != 1 or pk['elevator'] != 1:
        E.append('tree/elevator count')
    if not 2 <= pk['snowman'] <= 4:
        E.append('snowman count %d' % pk['snowman'])
    if pk['streetlamp'] < 10:
        E.append('few lamps')
    if pk['gift'] < 3:
        E.append('few gifts')
    el = [p for p in L['props'] if p['kind'] == 'elevator']
    if el and (el[0]['x'], el[0]['y']) != tuple(L['exit']):
        E.append('exit != elevator')
    sx, sy = L['start']
    st = (int(sx), int(sy))
    if t[st[1]][st[0]] not in C.FLOOR_TILES or st in blocked:
        E.append('start tile')
    if math.hypot(L['exit'][0] - sx, L['exit'][1] - sy) < 0.45 * math.hypot(w, h):
        E.append('exit near start')
    for r in L['rooms']:
        if r['restricted']:
            rx, ry, rw, rh = r['rect']
            dx = max(rx - sx, 0, sx - (rx + rw))
            dy = max(ry - sy, 0, sy - (ry + rh))
            if math.hypot(dx, dy) < 4:
                E.append('restricted near start')
    # flood
    reach = {st}
    stack = [st]
    while stack:
        x, y = stack.pop()
        for dx, dy in N4:
            c = (x + dx, y + dy)
            if c not in reach and t[c[1]][c[0]] in PASS and c not in blocked:
                reach.add(c)
                stack.append(c)
    for y in range(h):
        for x in range(w):
            if t[y][x] in PASS and (x, y) not in blocked and (x, y) not in reach and (x, y) not in sec:
                E.append('unreachable walkable tile')
    if (int(L['exit'][0]), int(L['exit'][1])) not in reach:
        E.append('exit unreachable')
    for r in L['rooms']:
        if r['kind'] != 'secret':
            rx, ry, rw, rh = r['rect']
            if not any((i, j) in reach for j in range(ry, ry + rh) for i in range(rx, rx + rw)):
                E.append('room unreachable')
    # npcs
    nk = Counter(n['kind'] for n in L['npcs'])
    seen = set()
    for n in L['npcs']:
        if n['kind'] not in C.NPC_KINDS:
            E.append('npc kind')
        if n['behavior'] not in ('guard', 'patrol', 'wander', 'idle'):
            E.append('npc behavior')
        c = (int(n['x']), int(n['y']))
        if c in seen:
            E.append('two npcs on tile')
        seen.add(c)
        if t[c[1]][c[0]] not in C.FLOOR_TILES or c in blocked:
            E.append('npc on solid/prop %s' % n['kind'])
        elif c not in reach:
            E.append('npc unreachable')
        if n['behavior'] == 'patrol':
            if not 2 <= len(n['patrol']) <= 5:
                E.append('patrol len')
            for px, py in n['patrol']:
                pc = (int(px), int(py))
                if pc not in reach:
                    E.append('patrol waypoint unreachable')
        if n['kind'] in HOSTILE and math.hypot(n['x'] - sx, n['y'] - sy) < 12:
            E.append('hostile near start')
        if n['drops'] is not None and n['drops'] not in C.ITEMS + C.WEAPONS:
            E.append('npc drops')
        if n['room'] is not None:
            r = room_at(L, *c)
            if r is None or r['id'] != n['room']:
                E.append('npc room mismatch')
    if nk['merchant'] != 1:
        E.append('merchant count')
    else:
        m = [n for n in L['npcs'] if n['kind'] == 'merchant'][0]
        r = room_at(L, int(m['x']), int(m['y']))
        if r is None or r['kind'] != 'shop':
            E.append('merchant not in shop')
    if nk['reindeer'] > 1 or any(n['kind'] == 'reindeer' and (n['tag'] != 'rudi' or n['behavior'] != 'wander'
                                                             or t[int(n['y'])][int(n['x'])] != C.T_SNOW)
                                 for n in L['npcs']):
        E.append('reindeer')
    tot = len(L['npcs'])
    if not (21 <= tot <= 64):  # fewer, stronger enemies
        E.append('npc total %d' % tot)
    if floor < 3 and nk['drone']:
        E.append('drone too early')
    if floor < 3 and nk['heavy']:  # heavy earlier, fewer total
        E.append('heavy too early')
    if floor < 6 and nk['ninja']:
        E.append('ninja too early')
    if floor < 9 and nk['elfbot']:
        E.append('elfbot too early')
    if floor >= 9 and nk['elfbot'] < 2:
        E.append('few elfbots')
    if nk['cop'] < 1 or nk['civilian'] < 4:
        E.append('cop/civ count')
    # items
    priced = 0
    for it in L['items']:
        if it['kind'] not in C.WEAPONS + C.ITEMS:
            E.append('item kind')
        c = (int(it['x']), int(it['y']))
        if t[c[1]][c[0]] not in C.FLOOR_TILES or c in blocked:
            E.append('item on solid/prop')
        elif c not in reach and c not in sec:
            E.append('item unreachable')
        if it['price'] > 0:
            priced += 1
            r = room_at(L, *c)
            if r is None or r['kind'] != 'shop' or not 20 <= it['price'] <= 150:
                E.append('priced item')
            if not any(occ.get((c[0] + dx, c[1] + dy), {}).get('kind') == 'pedestal' for dx, dy in N4):
                E.append('priced item w/o pedestal')
    if not 3 <= priced <= 4:
        E.append('priced count %d' % priced)
    # missions
    boss = C.BOSS_FLOORS.get(floor)
    want = 2 if boss else (2 if floor <= 2 else 3)
    ms = L['missions']
    if len(ms) != want:
        E.append('mission count %d' % len(ms))
    if len({m['tag'] for m in ms}) != len(ms) or len({m['type'] for m in ms}) != len(ms):
        E.append('mission tags/types not unique')
    if boss and sum(1 for m in ms if m['type'] == 'boss') != 1:
        E.append('boss mission')
    if not boss and any(m['type'] == 'boss' for m in ms):
        E.append('unexpected boss')
    if len({m['room'] for m in ms}) != len(ms):
        E.append('missions share room')
    for m in ms:
        if not m['title'] or not m['desc'] or m['type'] not in ('steal', 'kill', 'destroy', 'rescue', 'hack', 'boss'):
            E.append('mission text/type')
        props = [p for p in L['props'] if p['tag'] == m['tag']]
        npcs = [n for n in L['npcs'] if n['tag'] == m['tag']]
        room = L['rooms'][m['room']]
        for p in props:
            if p['kind'] in WALKABLE:
                continue
            if not any((cx + dx, cy + dy) in reach for cx, cy in cells_of(p) for dx, dy in N4):
                E.append('mission prop unreachable')
        if m['type'] == 'steal':
            if [p['kind'] for p in props] != ['safe'] or not room['restricted']:
                E.append('steal objs')
            key = [n for n in L['npcs'] if n['tag'] == m['tag'] + '_key']
            if len(key) != 1 or key[0]['drops'] != 'keycard':
                E.append('steal key')
        elif m['type'] == 'kill':
            if len(npcs) != 1 or npcs[0]['kind'] not in ('heavy', 'gunner', 'ninja', 'guard') or props:
                E.append('kill objs')
            else:
                r = L['rooms'][npcs[0]['room']]
                bg = [n for n in L['npcs'] if n['room'] == r['id'] and n['kind'] in HOSTILE and n is not npcs[0]]
                if len(bg) < 1 or not r['restricted']:  # 1-2 strong bodyguards
                    E.append('kill bodyguards %d' % len(bg))
        elif m['type'] == 'destroy':
            if not 2 <= len(props) <= 3 or any(p['kind'] != 'generator' for p in props):
                E.append('destroy objs')
        elif m['type'] == 'rescue':
            if len(npcs) != 1 or npcs[0]['kind'] != 'hostage' or npcs[0]['behavior'] != 'idle':
                E.append('rescue objs')
            else:
                rx, ry, rw, rh = room['rect']
                ring = [t[j][i] for j in range(ry - 1, ry + rh + 1) for i in range(rx - 1, rx + rw + 1)
                        if not (rx <= i < rx + rw and ry <= j < ry + rh)]
                if C.T_DOOR_LOCKED not in ring or C.T_DOOR in ring or C.T_WINDOW in ring:
                    E.append('cell not locked')
        elif m['type'] == 'hack':
            if [p['kind'] for p in props] != ['mainframe'] or room['kind'] not in ('office', 'lab'):
                E.append('hack objs')
        elif m['type'] == 'boss':
            if len(npcs) != 1 or npcs[0]['kind'] != boss or room['kind'] != 'arena' or npcs[0]['behavior'] != 'idle':
                E.append('boss objs')
    if not isinstance(L['name'], str) or C.DISTRICTS[L['district']][0] not in L['name']:
        E.append('name')
    return E


GLYPH = {C.T_VOID: ' ', C.T_STREET: '=', C.T_SIDEWALK: '.', C.T_SNOW: ',', C.T_ICE: '~',
         C.T_FLOOR_HOME: 'h', C.T_FLOOR_BAR: 'b', C.T_FLOOR_SHOP: 's', C.T_FLOOR_OFFICE: 'o',
         C.T_FLOOR_LAB: 'l', C.T_FLOOR_VAULT: 'v', C.T_FLOOR_FACTORY: 'f', C.T_WALL: '#',
         C.T_WALL_STEEL: '%', C.T_WINDOW: '"', C.T_DOOR: '+', C.T_DOOR_LOCKED: 'X'}
PG = {'streetlamp': 'i', 'car': 'C', 'elevator': 'E', 'xmas_tree': 'T', 'snowman': '8', 'gift': 'g',
      'safe': '$', 'generator': 'G', 'mainframe': 'M', 'pedestal': 'p', 'fire_barrel': 'F', 'chair': None}


def ascii_map(L):
    g = [[GLYPH.get(v, '?') for v in row] for row in L['tiles']]
    for p in L['props']:
        ch = PG.get(p['kind'], '*')
        if ch:
            for cx, cy in cells_of(p):
                g[cy][cx] = ch
    for it in L['items']:
        g[int(it['y'])][int(it['x'])] = '!'
    for n in L['npcs']:
        g[int(n['y'])][int(n['x'])] = '@' if n['kind'] in HOSTILE else ('H' if n['kind'] == 'hostage' else 'c')
    g[int(L['start'][1])][int(L['start'][0])] = 'S'
    out = ['%s  (floor %d, %dx%d, %d rooms, %d npcs, %d props)' % (
        L['name'], L['floor'], L['w'], L['h'], len(L['rooms']), len(L['npcs']), len(L['props']))]
    out += [''.join(r) for r in g]
    for m in L['missions']:
        out.append('  [%s] %s (room %d): %s' % (m['type'], m['title'], m['room'], m['desc']))
    out.append('  rooms: ' + ', '.join('%d:%s%s' % (r['id'], r['kind'], '!' if r['restricted'] else '')
                                       for r in L['rooms']))
    return '\n'.join(out)


def main():
    nseeds = int(sys.argv[1]) if len(sys.argv) > 1 else 30
    fails = Counter()
    nfail = 0
    worst = 0.0
    for floor in range(1, 11):
        tot = Counter()
        times = []
        npcs = []
        mt = Counter()
        rooms = []
        for seed in range(nseeds):
            npl = 1 + seed % 4
            t0 = time.perf_counter()
            L = levelgen.generate(floor, seed, npl)
            dt = time.perf_counter() - t0
            times.append(dt)
            E = check(L, floor, npl)
            if dt > 0.3:
                E.append('slow %.3f' % dt)
            if seed < 3:
                L2 = levelgen.generate(floor, seed, npl)
                if L2 != L:
                    E.append('not deterministic')
            if E:
                nfail += 1
                for e in set(E):
                    fails[e] += 1
                if nfail <= 6:
                    print('FAIL floor %d seed %d: %s' % (floor, seed, sorted(set(E))[:8]))
            npcs.append(len(L['npcs']))
            rooms.append(len(L['rooms']))
            for n in L['npcs']:
                tot[n['kind']] += 1
            for m in L['missions']:
                mt[m['type']] += 1
        worst = max(worst, max(times))
        print('floor %2d %-15s npcs %d-%d (avg %.1f) rooms avg %.1f  t avg %.0f ms max %.0f ms  missions %s' % (
            floor, C.DISTRICTS[(floor - 1) // 2][0], min(npcs), max(npcs), sum(npcs) / len(npcs),
            sum(rooms) / len(rooms), 1000 * sum(times) / len(times), 1000 * max(times), dict(mt)))
        print('          per level: ' + ', '.join('%s %.1f' % (k, v / nseeds) for k, v in tot.most_common()))
    here = os.path.dirname(os.path.abspath(__file__))
    with open(os.path.join(here, '_preview_level.txt'), 'w', encoding='utf-8') as f:
        f.write(ascii_map(levelgen.generate(1, 7, 2)) + '\n\n' + ascii_map(levelgen.generate(10, 3, 2)) + '\n')
    print('levels failing: %d / %d   worst time %.0f ms' % (nfail, 10 * nseeds, worst * 1000))
    for k, v in fails.most_common():
        print('   %4d x %s' % (v, k))
    return 1 if nfail else 0


if __name__ == '__main__':
    sys.exit(main())
