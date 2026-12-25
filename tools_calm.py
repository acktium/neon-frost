"""NEON FROST - pace meter ("how hectic is a fight?"). Headless, bot duo plays single floors like tools_bot.run_floor
and records PER SECOND OF COMBAT: enemy bullets alive, enemy shots fired, enemies in combat state, distinct enemies
that started an attack on a brother, fastest enemy speed, mean enemy projectile speed, damage events on the brothers.
Prints mean / p90 / max per floor plus result, time, downs, chips.

usage:  python tools_calm.py [--floors 1,3,5] [--seed 1] [--limit 150] [--budget 80] [--out file.jsonl]
                             [--build a|b|c] [--guns railgun,tesla] [--melee chainsaw] [--mods shield,regen,...] [--cls runner+hacker]
        python tools_calm.py --ttk 8 [--modcount 12] [--weapons railgun,chainsaw,...]
--build gives BOTH bots a fixed loadout (area B, balance): a = starter gear, b = typical late build (railgun + 10 mods incl.
shield/regen/vamp), c = Polarstern + chainsaw + 14 mods. A second line per floor then reports time-to-kill (first hit by a
brother -> death, combat kinds only), healing received, lowest / final health and the seconds a brother spent below 50 %.
With a build the bots have 99 chips so that a boss floor is always played to the end (downs and chips are the result).
--ttk FLOOR prints the pure weapon table: seconds to kill a guard / thug / heavy of that floor (three in a row, so
magazine, reload, charge-up and overheat are included), enemy health scaled as if both brothers had --modcount mods.
One process at a time; a floor is cut off after --limit simulated seconds or when the wall-clock budget runs out
(the combat numbers up to that point are still printed)."""
import sys
import math
import json
import time
import random
import tools_bot as B          # sets the dummy drivers, opens the 64x64 dummy window
G, D, T, DT = B.G, B.D, B.T, B.DT
COMBAT = ('thug', 'gunner', 'cop', 'guard', 'heavy', 'ninja', 'drone', 'elfbot', 'swat', 'zombie')


def pct(v, q):
    if not v:
        return 0.0
    s = sorted(v)
    return s[min(len(s) - 1, int(q * len(s)))]


def hostile(n):
    return not n.dead and n.faction not in ('ally', 'civil', 'player') or (not n.dead and n.psycho)


BUILDS = {
    'a': dict(guns=[], melee=None, mods=[]),
    'b': dict(guns=['railgun'], melee=None, mods=['shield', 'regen', 'vamp', 'armor', 'hp', 'crit', 'brother', 'second', 'cool', 'ammo']),
    'c': dict(guns=['railgun'], melee='chainsaw', mods=['shield', 'regen', 'vamp', 'armor', 'hp', 'crit', 'brother', 'second', 'cool', 'ammo',
                                                         'melee', 'berserk', 'dodge', 'thorns']),
}


def ttk_table(floor, modcount, weapons):
    """pure weapon numbers: one brother against stunned targets of this floor, real game functions"""
    A = __import__('actors')
    kinds = ('guard', 'thug', 'heavy')
    print('TTK floor %d, enemy health as with %d mods per brother (s per kill, 3 kills in a row; - = not killed in 30 s)' % (floor, modcount))
    print('%-10s %-16s %5s | %s | raw dps' % ('key', 'name', 'tier', ' '.join('%6s' % k for k in kinds)))
    random.seed(5)
    mgr = B.FakeMgr()
    g = G.Game([{'dev': 'kb', 'brother': 'big', 'cls': 'runner'}, {'dev': 'pad0', 'brother': 'small', 'cls': 'medic'}], mgr, 3)
    if floor != 1:
        g.load_floor(floor)
    for q in g.players:
        q.mods = ['_pad%d' % i for i in range(modcount)]
    p = g.players[0]
    g.players[1].x, g.players[1].y = p.x, p.y
    g.update_hooks = []
    g.prop_at = {}                      # nothing may stand in the line of fire (crates, lanterns ...)
    g.props = [q for q in g.props if q.kind not in ('turret', 'camera')]
    for key in weapons:
        w = D.WEAPONS[key]
        row = []
        for kind in kinds:
            g.npcs = []
            g.bullets = []
            g.zones = []
            g.time = 0.0
            g.hitstop = 0.0
            g._hitstop_at = g._hitsnd_at = -9.0     # per-floor stamps of combat_fx: every test starts like a fresh floor
            g.particles = []
            p.last_hit = -99.0
            p.shot_t = 9.0
            p.kvx = p.kvy = 0.0
            p.fire_cd = p.melee_cd = p.reload_t = p.spin = 0.0
            p.reload_gun = None
            for k_ in ('saw_heat', 'saw_lock', 'rail_t'):
                if hasattr(p, k_):
                    setattr(p, k_, 0.0)
            p.melee = key if w['melee'] else 'fist'
            p.guns = [p.new_gun('pistol' if w['melee'] else key)]
            p.gi = 0
            dist = 44 if w['melee'] else min(150, w['range'] * 0.7)
            ang = 0.0
            for k in range(16):                 # a direction with a free line
                a = k * math.tau / 16
                if g.world.los(p.x, p.y, p.x + math.cos(a) * (dist + 20), p.y + math.sin(a) * (dist + 20)) \
                        and g.world.box_free(p.x + math.cos(a) * dist, p.y + math.sin(a) * dist, 14):
                    ang = a
                    break
            px, py = p.x, p.y
            tx, ty = px + math.cos(ang) * dist, py + math.sin(ang) * dist
            kills, n, t_end = 0, None, None
            inp = mgr.st['kb']
            while g.time < 30.0:
                if n is None or n.dead:
                    if n is not None:
                        kills += 1
                        if kills >= 3:
                            t_end = g.time
                            break
                    n = A.NPC(g, {'kind': kind, 'x': tx / T, 'y': ty / T})
                    n.alerted = n.provoked = True
                    n.state = 'combat'
                    g.npcs.append(n)
                n.x, n.y, n.kvx, n.kvy, n.stun = tx, ty, 0.0, 0.0, 9.0
                n.freeze = n.sleep = 0.0
                n.state = 'combat'
                p.x, p.y, p.kvx, p.kvy, p.vx, p.vy = px, py, 0.0, 0.0, 0.0, 0.0
                p.hp, p.invuln = p.maxhp, 1.0
                inp.has_aim, inp.ax, inp.ay = True, math.cos(ang), math.sin(ang)
                inp.fire = inp.fire_p = not w['melee']
                inp.melee = inp.melee_p = bool(w['melee'])
                g.pickups = []
                g.update(DT)
                p.ang = ang
            row.append(('%6.2f' % (t_end / 3)) if t_end else '     -')
        raw = w['dmg'] * w['rate'] * w['pellets']
        print('%-10s %-16s %5d | %s | %5.0f' % (key, w['name'], w['tier'], ' '.join(row), raw))
        sys.stdout.flush()


def run(floor, seed, limit, wall_deadline, build=None, cls=None):
    classes = ['runner', 'medic'] if seed % 2 else ['tank', 'hacker']
    if cls:
        classes = cls
    rng = random.Random(seed * 1000 + floor)
    random.seed(seed * 7 + floor)
    mgr = B.FakeMgr()
    g = G.Game([{'dev': 'kb', 'brother': 'big', 'cls': classes[0]}, {'dev': 'pad0', 'brother': 'small', 'cls': classes[1]}], mgr, seed)
    random.seed(seed * 7 + floor)
    if floor != 1:
        g.load_floor(floor)
    g.continues = 3 if build is None else 99
    tier2 = [k for k in D.GUNS if D.WEAPONS[k]['tier'] == 2]
    for p in g.players:
        if build is None:
            p.guns.append(p.new_gun(rng.choice(tier2)))
            for m in rng.sample([m for m in D.MODS], min(floor - 1, len(D.MODS) - 1)):
                p.add_mod(g, m)
        else:
            for k in build.get('guns') or []:
                if len(p.guns) < 2:
                    p.guns.append(p.new_gun(k))
                else:
                    p.guns[-1] = p.new_gun(k)
            if build.get('melee'):
                p.melee = build['melee']
            for m in build.get('mods') or []:
                if m in D.MODS and m not in p.mods:
                    p.add_mod(g, m)
        p.hp = p.maxhp
    if build is not None and floor != 1:
        random.seed(seed * 7 + floor)
        g.load_floor(floor)             # again, so that enemy health sees the mods of the build (as in a real run)
        for p in g.players:
            p.hp = p.maxhp
    brains = [B.Brain(p, random.Random(seed * 31 + i)) for i, p in enumerate(g.players)]
    # ---- probes (wrap, never change behaviour)
    who = {}
    cur = {'shots': 0, 'bul': 0, 'att': set(), 'dmg_ev': 0, 'dmg': 0.0, 'in_fire': False}
    o_spawn, o_fire, o_melee, o_hurt = g.spawn_bullet, g.fire_weapon, g.melee_attack, g.hurt
    first_hit, ttk = {}, []
    hp_prev = [p.hp for p in g.players]
    sus = {'heal': 0.0, 'hp_min': 1.0, 'low_s': 0.0}
    o_kill = g.kill

    def kill(n, src, *a, **k):
        t0 = first_hit.pop(id(n), None)
        if t0 is not None and getattr(n, 'kind', '') in COMBAT and not n.boss:
            ttk.append(g.time - t0)
        return o_kill(n, src, *a, **k)
    g.kill = kill

    def enemy(o):
        return o is not None and not getattr(o, 'is_player', False) and getattr(o, 'faction', 'corp') not in ('ally', 'player')

    def spawn(owner, x, y, ang, speed, dmg, dtype, faction, *a, **k):
        b = o_spawn(owner, x, y, ang, speed, dmg, dtype, faction, *a, **k)
        if b is not None and faction not in ('player', 'ally'):
            cur['bul'] += 1
            kd = getattr(owner, 'kind', '?') + ('>bro' if (getattr(getattr(owner, 'target', None), 'is_player', False) or not hasattr(owner, 'target')
                                                        or getattr(owner, 'boss', False)) else '>npc')
            who[kd] = who.get(kd, 0) + 1
            if not cur['in_fire']:
                cur['shots'] += 1
                cur['att'].add(id(owner))
        return b

    def fire(owner, key, ang, *a, **k):
        e = enemy(owner)
        if e:
            cur['shots'] += 1
            if getattr(getattr(owner, 'target', None), 'is_player', False):
                cur['att'].add(id(owner))
        cur['in_fire'] = True
        try:
            return o_fire(owner, key, ang, *a, **k)
        finally:
            cur['in_fire'] = False

    def melee(owner, key, ang, *a, **k):
        if enemy(owner) and getattr(getattr(owner, 'target', None), 'is_player', False):
            cur['att'].add(id(owner))
        return o_melee(owner, key, ang, *a, **k)

    def hurt(t, dmg, dtype, src=None, *a, **k):
        r = o_hurt(t, dmg, dtype, src, *a, **k)
        if getattr(t, 'is_player', False) and r and not k.get('dot') and not getattr(src, 'is_player', False):
            cur['dmg_ev'] += 1
            cur['dmg'] += r
        elif r and getattr(src, 'is_player', False) and not getattr(t, 'is_player', False) and hasattr(t, 'kind'):
            first_hit.setdefault(id(t), g.time)
        return r
    g.spawn_bullet, g.fire_weapon, g.melee_attack, g.hurt = spawn, fire, melee, hurt
    rows = []                   # one row per simulated second
    acc = {'alive': 0.0, 'frames': 0, 'combat': 0, 'vmax': 0.0, 'psum': 0.0, 'pn': 0}
    prev = {}
    sec = 0
    downs = chips = 0
    was_down = [False, False]
    result = 'cut'
    goal = ('none', None, None)
    anchor = [g.players[0].x, g.players[0].y, 0.0]
    last_key = None
    unstuck = False
    i = 0
    while g.time < limit:
        alive = [p for p in g.players if not p.downed]
        leader = alive[0] if alive else g.players[0]
        if i % 6 == 0:
            goal = B.pick_goal(g, leader)
        for b in brains:
            mgr.st[b.p.dev] = b.step(g, goal, leader)
        c0 = g.continues
        r = g.update(DT)
        i += 1
        if g.continues < c0:
            chips += 1
        for k, p in enumerate(g.players):
            if p.downed and not was_down[k]:
                downs += 1
            elif not p.downed and not was_down[k] and p.hp > hp_prev[k]:
                sus['heal'] += p.hp - hp_prev[k]
            hp_prev[k] = p.hp
            was_down[k] = p.downed
            fr = p.hp / max(1.0, p.maxhp)
            sus['hp_min'] = min(sus['hp_min'], fr)
            if fr < 0.5:
                sus['low_s'] += DT / len(g.players)
        eb = [b for b in g.bullets if b.faction not in ('player', 'ally')]
        acc['alive'] += len(eb)
        acc['frames'] += 1
        for b in eb:
            acc['psum'] += math.hypot(b.vx, b.vy)
            acc['pn'] += 1
        nc = 0
        for n in g.active:
            if n.dead or not hostile(n) or n.state != 'combat' or not getattr(n.target, 'is_player', False):
                continue
            nc += 1
            q = prev.get(id(n))
            if q is not None and not n.kvx and not n.kvy and getattr(g, 'hitstop', 0) <= 0:
                v = math.hypot(n.x - q[0], n.y - q[1]) / DT
                if v < 900:
                    acc['vmax'] = max(acc['vmax'], v)
        prev = {id(n): (n.x, n.y) for n in g.active}
        if g.boss is not None and g.boss.aggro and not g.boss.dead:
            nc = max(nc, 1)
        acc['combat'] = max(acc['combat'], nc)
        if int(g.time) != sec or r:
            sec = int(g.time)
            f = max(1, acc['frames'])
            rows.append(dict(alive=acc['alive'] / f, shots=cur['shots'], spawned=cur['bul'], combat=acc['combat'], att=len(cur['att']),
                             vmax=acc['vmax'], pspd=(acc['psum'] / acc['pn']) if acc['pn'] else None, dmg_ev=cur['dmg_ev'], dmg=cur['dmg']))
            acc = {'alive': 0.0, 'frames': 0, 'combat': 0, 'vmax': 0.0, 'psum': 0.0, 'pn': 0}
            cur.update(shots=0, bul=0, att=set(), dmg_ev=0, dmg=0.0)
        if r in ('level_done', 'victory'):
            result = 'done'
            break
        if r == 'gameover':
            result = 'gameover'
            break
        if i % 60 == 0:
            key = (sum(m['done'] for m in g.missions), g.exit_open, g.kills, tuple(was_down),
                   round(g.boss.hp) if g.boss is not None else 0)
            if key != last_key or B.dist((leader.x, leader.y), anchor) > 150:
                last_key = key
                anchor = [leader.x, leader.y, g.time]
            elif g.time - anchor[2] > B.STUCK_S:
                if not unstuck:
                    unstuck = True
                    for b in brains:
                        b.unstuck = 7.0
                        b.path = None
                    anchor = [leader.x, leader.y, g.time]
                else:
                    result = 'stuck'
                    break
            if time.time() > wall_deadline:
                result = 'wallclock'
                break
    cs = [q for q in rows if q['combat'] > 0 or q['alive'] > 0 or q['shots'] > 0]
    out = dict(floor=floor, seed=seed, classes=classes, result=result, sim_s=round(g.time, 1), combat_s=len(cs), downs=downs, chips=chips,
               kills=g.kills, dmg_taken=round(sum(q['dmg'] for q in rows)), dmg_events=sum(q['dmg_ev'] for q in rows),
               missions='%d/%d' % (sum(m['done'] for m in g.missions), len(g.missions)))
    out['bullets_by'] = who
    out['ttk'] = round(sum(ttk) / len(ttk), 2) if ttk else None
    out['ttk_n'] = len(ttk)
    out['heal'] = round(sus['heal'])
    out['hp_min'] = round(sus['hp_min'], 2)
    out['hp_end'] = [round(p.hp / max(1.0, p.maxhp), 2) for p in g.players]
    out['low_s'] = round(sus['low_s'], 1)
    out['setbacks'] = getattr(g, 'setbacks', 0)
    if g.boss is not None:
        out['boss_hp_left'] = round(max(0.0, g.boss.hp) / g.boss.maxhp, 2)
        out['boss_maxhp'] = round(g.boss.maxhp)
    for name, key in (('bullets_alive', 'alive'), ('shots_per_s', 'shots'), ('bullets_spawned_per_s', 'spawned'), ('in_combat', 'combat'),
                      ('attackers_per_s', 'att'), ('fastest_enemy', 'vmax'), ('dmg_events_per_s', 'dmg_ev')):
        v = [q[key] for q in cs]
        out[name] = [round(sum(v) / len(v), 2) if v else 0.0, round(pct(v, 0.9), 2), round(max(v), 2) if v else 0.0]
    ps = [q['pspd'] for q in cs if q['pspd']]
    out['proj_speed'] = [round(sum(ps) / len(ps)) if ps else 0, round(pct(ps, 0.9)), round(max(ps)) if ps else 0]
    return out


def main():
    a = sys.argv[1:]

    def opt(name, default):
        return a[a.index(name) + 1] if name in a else default
    if '--ttk' in a:
        wl = opt('--weapons', None)
        wl = wl.split(',') if wl else ([k for k in D.GUNS if D.WEAPONS[k]['tier'] == 3] + D.MELEES + ['rifle', 'smg', 'shotgun', 'tesla', 'flamer', 'pistol'])
        ttk_table(int(opt('--ttk', '8')), int(opt('--modcount', '12')), [k for k in wl if k in D.WEAPONS])
        return
    build = None
    if '--build' in a or '--guns' in a or '--mods' in a or '--melee' in a:
        build = dict(BUILDS.get(opt('--build', 'a'), BUILDS['a']))
        if '--guns' in a:
            build['guns'] = [k for k in opt('--guns', '').split(',') if k in D.WEAPONS]
        if '--melee' in a:
            build['melee'] = opt('--melee', None)
        if '--mods' in a:
            build['mods'] = [m for m in opt('--mods', '').split(',') if m]
    cls = opt('--cls', None)
    cls = cls.split('+') if cls else None
    floors = B.parse_range(opt('--floors', '1'))
    seed = int(opt('--seed', '1'))
    limit = float(opt('--limit', '150'))
    budget = float(opt('--budget', '80'))
    out = opt('--out', None)
    t0 = time.time()
    print('fl result  sim  cmb dn ch kills dmg | bullets alive   | shots/s        | attackers/s    | in combat      | fastest enemy | proj speed | hits/s   (mean/p90/max)')
    for k, fl in enumerate(floors):
        left = budget - (time.time() - t0)
        if left < 6:
            print('%2d SKIPPED (budget)' % fl)
            continue
        r = run(fl, seed, limit, time.time() + left / (len(floors) - k), build, cls)
        if out:
            with open(out, 'a', encoding='utf-8') as f:
                f.write(json.dumps(r) + '\n')

        def tri(key, fmt='%.1f'):
            return '/'.join(fmt % x for x in r[key])
        print('%2d %-7s %3d %3d %2d %2d %4d %4d | %-15s | %-14s | %-14s | %-14s | %-13s | %-10s | %s%s' % (
            fl, r['result'], r['sim_s'], r['combat_s'], r['downs'], r['chips'], r['kills'], r['dmg_taken'], tri('bullets_alive'), tri('shots_per_s'),
            tri('attackers_per_s'), tri('in_combat'), tri('fastest_enemy', '%.0f'), tri('proj_speed', '%.0f'), tri('dmg_events_per_s'),
            ('  boss_hp_left=%s' % r['boss_hp_left']) if 'boss_hp_left' in r else ''))
        if build is not None:
            print('   build=%s ttk=%ss (n=%d) heal=%d hp_min=%d%% hp_end=%s low=%.0fs%s' % (
                opt('--build', 'custom'), r['ttk'], r['ttk_n'], r['heal'], r['hp_min'] * 100,
                '/'.join('%d%%' % (x * 100) for x in r['hp_end']), r['low_s'],
                ('  boss_maxhp=%s' % r['boss_maxhp']) if 'boss_maxhp' in r else ''))
        if '--who' in a:
            print('   bullets by owner:', r['bullets_by'])
        sys.stdout.flush()
    print('CALM END %.0fs' % (time.time() - t0))


if __name__ == '__main__':
    main()
