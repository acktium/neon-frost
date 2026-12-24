"""NEON FROST - pace meter ("how hectic is a fight?"). Headless, bot duo plays single floors like tools_bot.run_floor
and records PER SECOND OF COMBAT: enemy bullets alive, enemy shots fired, enemies in combat state, distinct enemies
that started an attack on a brother, fastest enemy speed, mean enemy projectile speed, damage events on the brothers.
Prints mean / p90 / max per floor plus result, time, downs, chips.

usage:  python tools_calm.py [--floors 1,3,5] [--seed 1] [--limit 150] [--budget 80] [--out file.jsonl]
One process at a time; a floor is cut off after --limit simulated seconds or when the wall-clock budget runs out
(the combat numbers up to that point are still printed)."""
import sys
import math
import json
import time
import random
import tools_bot as B          # sets the dummy drivers, opens the 64x64 dummy window
G, D, T, DT = B.G, B.D, B.T, B.DT


def pct(v, q):
    if not v:
        return 0.0
    s = sorted(v)
    return s[min(len(s) - 1, int(q * len(s)))]


def hostile(n):
    return not n.dead and n.faction not in ('ally', 'civil', 'player') or (not n.dead and n.psycho)


def run(floor, seed, limit, wall_deadline):
    classes = ['runner', 'medic'] if seed % 2 else ['tank', 'hacker']
    rng = random.Random(seed * 1000 + floor)
    random.seed(seed * 7 + floor)
    mgr = B.FakeMgr()
    g = G.Game([{'dev': 'kb', 'brother': 'big', 'cls': classes[0]}, {'dev': 'pad0', 'brother': 'small', 'cls': classes[1]}], mgr, seed)
    random.seed(seed * 7 + floor)
    if floor != 1:
        g.load_floor(floor)
    g.continues = 3
    tier2 = [k for k in D.GUNS if D.WEAPONS[k]['tier'] == 2]
    for p in g.players:
        p.guns.append(p.new_gun(rng.choice(tier2)))
        for m in rng.sample([m for m in D.MODS], min(floor - 1, len(D.MODS) - 1)):
            p.add_mod(g, m)
        p.hp = p.maxhp
    brains = [B.Brain(p, random.Random(seed * 31 + i)) for i, p in enumerate(g.players)]
    # ---- probes (wrap, never change behaviour)
    who = {}
    cur = {'shots': 0, 'bul': 0, 'att': set(), 'dmg_ev': 0, 'dmg': 0.0, 'in_fire': False}
    o_spawn, o_fire, o_melee, o_hurt = g.spawn_bullet, g.fire_weapon, g.melee_attack, g.hurt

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
            was_down[k] = p.downed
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
        r = run(fl, seed, limit, time.time() + left / (len(floors) - k))
        if out:
            with open(out, 'a', encoding='utf-8') as f:
                f.write(json.dumps(r) + '\n')

        def tri(key, fmt='%.1f'):
            return '/'.join(fmt % x for x in r[key])
        print('%2d %-7s %3d %3d %2d %2d %4d %4d | %-15s | %-14s | %-14s | %-14s | %-13s | %-10s | %s%s' % (
            fl, r['result'], r['sim_s'], r['combat_s'], r['downs'], r['chips'], r['kills'], r['dmg_taken'], tri('bullets_alive'), tri('shots_per_s'),
            tri('attackers_per_s'), tri('in_combat'), tri('fastest_enemy', '%.0f'), tri('proj_speed', '%.0f'), tri('dmg_events_per_s'),
            ('  boss_hp_left=%s' % r['boss_hp_left']) if 'boss_hp_left' in r else ''))
        if '--who' in a:
            print('   bullets by owner:', r['bullets_by'])
        sys.stdout.flush()
    print('CALM END %.0fs' % (time.time() - t0))


if __name__ == '__main__':
    main()
