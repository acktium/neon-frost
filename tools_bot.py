"""Goal-directed headless playtest bot for NEON FROST.

Plays single floors through the REAL input interface (inputs.PlayerInput) - no teleporting, no calls into
game internals to finish missions. Game state is only READ for decisions.

Usage (always headless, one process at a time):
    python tools_bot.py --floors 1-3 --cfg duo --seeds 1,2 [--out results.jsonl] [--budget 70] [--verbose]
    cfg: duo  (seed odd: runner+medic, seed even: tank+hacker)   |   solo (ghost)
Gear for a direct start on floor N: class loadout + 1 random tier-2 gun + (N-1) random mods per player, 3 clone chips.
"""
import os
import sys
import math
import json
import time
import random
os.environ['SDL_VIDEODRIVER'] = 'dummy'
os.environ['SDL_AUDIODRIVER'] = 'dummy'
import pygame
pygame.init()
pygame.display.set_mode((64, 64))
import const as C
import gfx
gfx.init()
import inputs
import data as D
import game as G

T = C.TILE
DT = 1 / 60
FLOOR_LIMIT = 360.0          # simulated seconds per floor
STUCK_S = 25.0
HEAL_ITEMS = ('medkit', 'gluehwein', 'cookie')


class FakeMgr:
    def __init__(self):
        self.devices = ['kb', 'pad0']
        self.st = {d: inputs.PlayerInput() for d in self.devices}

    def get(self, dev):
        return self.st.get(dev, inputs.NEUTRAL)

    def menu(self):
        return inputs.PlayerInput()

    def label(self, dev):
        return dev

    def rumble(self, *a):
        pass


def dist(a, b):
    return math.hypot(a[0] - b[0], a[1] - b[1])


def gun_score(gun):
    w = D.WEAPONS[gun['key']]
    if gun['ammo'] is not None and gun['ammo'] <= 0:
        return -1
    if gun['key'] == 'tranq':
        return 0.5
    return w['dmg'] * w['rate'] * w['pellets'] * (1.6 if w['special'] in ('rocket', 'bounce_nade', 'gift', 'chain') else 1.0)


class Brain:
    """One bot per brother. step() returns the PlayerInput for this frame."""

    def __init__(self, p, rng):
        self.p = p
        self.rng = rng
        self.path = None
        self.path_goal = None
        self.path_t = 0.0
        self.no_path = False
        self.strafe = 1
        self.strafe_t = 0.0
        self.cd = {}                 # small input cooldowns
        self.int_prev = False
        self.door_t = {}             # door tile -> seconds spent trying the "polite" way
        self.pk_t = {}               # pickup id -> seconds spent
        self.prop_watch = None       # (id, hp, since)
        self.close_in = set()
        self.unstuck = 0.0
        self.unstuck_dir = (1, 0)
        self.blocker = ''            # last thing that blocked the way (for the stuck log)
        self.mode = ''

    def tick(self, key, dt):
        v = self.cd.get(key, 0) - dt
        self.cd[key] = v
        return v <= 0

    # ---------------------------------------------------------------- helpers
    def threats(self, g):
        p = self.p
        out = []
        w = g.world
        for n in g.active:
            if n.dead or n.sleep > 0 or n.faction == 'ally':
                continue
            if not n.hostile_to_players(g):
                continue
            d = math.hypot(n.x - p.x, n.y - p.y)
            if d < 470 and w.los(p.x, p.y, n.x, n.y):
                out.append((d, n, False))
        restricted = w.restricted_px(p.x, p.y)
        if g.alarm > 0 or restricted or g.floor >= 9:
            for pr in g.props:
                if pr.kind == 'turret' and not pr.dead and not pr.ally and pr.disabled <= 0:
                    d = math.hypot(pr.x - p.x, pr.y - p.y)
                    if d < 340 and w.los(p.x, p.y, pr.x, pr.y):
                        out.append((d, pr, True))
        out.sort(key=lambda t: t[0])
        return out

    def follow(self, g, gx, gy):
        """Returns (mx, my, locked_door_tile_or_None). Walks the A* path of the game world."""
        p = self.p
        w = g.world
        self.path_t -= DT
        if self.path is None or self.path_t <= 0 or self.path_goal is None or dist(self.path_goal, (gx, gy)) > 40:
            self.path = w.path(p.x, p.y, gx, gy, limit=60000)
            self.path_goal = (gx, gy)
            self.path_t = 0.45
            self.no_path = self.path is None
        if self.path is None:
            d = math.hypot(gx - p.x, gy - p.y) or 1
            return (gx - p.x) / d, (gy - p.y) / d, None
        while self.path and dist(self.path[0], (p.x, p.y)) < 14:
            self.path.pop(0)
        if not self.path:
            d = math.hypot(gx - p.x, gy - p.y)
            if d < 6:
                return 0.0, 0.0, None
            return (gx - p.x) / d, (gy - p.y) / d, None
        wx, wy = self.path[0]
        tx, ty = int(wx // T), int(wy // T)
        door = (tx, ty) if w.tile(tx, ty) == C.T_DOOR_LOCKED else None
        d = math.hypot(wx - p.x, wy - p.y) or 1
        return (wx - p.x) / d, (wy - p.y) / d, door

    def aim(self, inp, x, y, actor=False):
        p = self.p
        dx, dy = x - p.x, y - p.y + (8 if actor else 0)
        d = math.hypot(dx, dy) or 1
        inp.has_aim = True
        inp.ax, inp.ay = dx / d, dy / d

    def press_interact(self, g, inp, hold=True):
        """Hold interact; emit a pressed edge, but never next to something that costs credits."""
        p = self.p
        for pk in g.pickups:
            if pk['price'] and math.hypot(pk['x'] - p.x, pk['y'] - p.y) < 50:
                return
        inp.interact = True
        if not self.int_prev or self.tick('ipulse', 0):
            inp.interact_p = True
            self.cd['ipulse'] = 0.35

    def safe_move(self, g, mx, my):
        p = self.p
        if g.world.box_free(p.x + mx * 22, p.y + my * 22, p.r * 0.8):
            return mx, my
        return None

    # ---------------------------------------------------------------- main
    def step(self, g, goal, leader):
        p = self.p
        inp = inputs.PlayerInput()
        inp.has_aim = True
        inp.ax, inp.ay = math.cos(p.ang), math.sin(p.ang)
        for k in list(self.cd):
            self.cd[k] -= DT
        if p.downed:
            self.int_prev = False
            self.mode = 'downed'
            return inp
        w = g.world
        other = g.other(p)
        th = self.threats(g)
        near = th[0] if th else None
        has_ammo = any(gn['ammo'] is None or gn['ammo'] > 0 for gn in p.guns)
        # ---- gun choice
        if len(p.guns) > 1 and self.cd.get('sw', 0) <= 0:
            best = max(range(len(p.guns)), key=lambda i: gun_score(p.guns[i]))
            if best != p.gi and gun_score(p.guns[best]) > gun_score(p.guns[p.gi]):
                inp.switch_p = True
                self.cd['sw'] = 0.4
        # ---- healing items
        if p.hp < p.maxhp * 0.45 and self.cd.get('item', 0) <= 0:
            heal = [k for k in HEAL_ITEMS if p.items.get(k)]
            if heal:
                if p.item_sel in heal:
                    inp.item_p = True
                    self.cd['item'] = 0.6
                else:
                    inp.item_next_p = True
                    self.cd['item'] = 0.08
        # ---- ability
        if p.acd <= 0:
            if p.cls == 'medic':
                if p.hp < p.maxhp * 0.55 or (other and (other.downed or other.hp < other.maxhp * 0.4) and dist((p.x, p.y), (other.x, other.y)) < 150):
                    inp.ability_p = True
            elif near and near[0] < 260 and p.cls != 'tank':
                inp.ability_p = True
            elif near and near[0] < 150 and p.cls == 'tank' and not near[2]:
                inp.ability_p = True
        mx = my = 0.0
        want_interact = False
        holding = False
        # ---- unstuck phase: barge straight at the goal, hit everything in front
        if self.unstuck > 0:
            self.unstuck -= DT
            self.mode = 'unstuck'
            if self.tick('udir', 0):
                self.cd['udir'] = 0.8
                gx, gy = goal[2] if goal[2] else (p.x + 1, p.y)
                a = math.atan2(gy - p.y, gx - p.x) + self.rng.uniform(-1.2, 1.2)
                self.unstuck_dir = (math.cos(a), math.sin(a))
            mx, my = self.unstuck_dir
            inp.ax, inp.ay = mx, my
            inp.melee = True
            inp.fire = True
            if near:
                self.aim(inp, near[1].x, near[1].y, not near[2])
            if p.items.get('grenade') and self.cd.get('item', 0) <= 0 and not near:
                if p.item_sel == 'grenade':
                    inp.item_p = True
                    self.cd['item'] = 2.0
                else:
                    inp.item_next_p = True
                    self.cd['item'] = 0.08
            inp.mx, inp.my = mx, my
            self.int_prev = inp.interact
            return inp
        # ---- what do I want to reach?
        kind, obj, gpos = goal
        tgt_xy = gpos
        stop = 0
        if other and other.downed:
            kind, obj, tgt_xy, stop = 'revive', other, (other.x, other.y), 40
        self.mode = kind
        # pickups on the way (only when calm)
        if not near and kind not in ('revive',):
            bd, bpk = 230, None
            for pk in g.pickups:
                if pk['price'] or self.pk_t.get(id(pk), 0) > 6:
                    continue
                k = pk['kind']
                if k == 'credits':
                    pass
                elif k == 'ammo':
                    if not any(gn['ammo'] is not None and gn['ammo'] < D.WEAPONS[gn['key']]['ammo'] * 2 for gn in p.guns):
                        continue
                elif k in D.WEAPONS:
                    if D.WEAPONS[k]['melee']:
                        if p.melee != 'fist':
                            continue
                    elif len(p.guns) >= 2 and not any(gn['key'] == k for gn in p.guns) and has_ammo:
                        continue
                    elif k == 'tranq':
                        continue
                d = math.hypot(pk['x'] - p.x, pk['y'] - p.y)
                if d < bd and w.los(p.x, p.y, pk['x'], pk['y']):
                    bd, bpk = d, pk
            if bpk is not None:
                self.pk_t[id(bpk)] = self.pk_t.get(id(bpk), 0) + DT
                kind, obj, tgt_xy, stop = 'pickup', bpk, (bpk['x'], bpk['y']), 0
                self.mode = 'pickup'
                if bd < 44 and bpk['kind'] not in ('credits', 'ammo'):
                    want_interact = True
        # ---- act on the goal
        fire = melee = False
        aim_at = None
        engage = None        # kill target that is not (yet) hostile
        if kind == 'kill' and obj is not None and not obj.dead:
            d = math.hypot(obj.x - p.x, obj.y - p.y)
            tgt_xy = (obj.x, obj.y)
            if d < 380 and w.los(p.x, p.y, obj.x, obj.y):
                engage = (d, obj, False)
                if near is None:
                    near = engage
        elif kind == 'generator' and obj is not None and not obj.dead:
            d = math.hypot(obj.x - p.x, obj.y - p.y)
            tgt_xy = (obj.x, obj.y)
            pw = self.prop_watch
            if pw is None or pw[0] != id(obj) or pw[1] != obj.hp:
                self.prop_watch = (id(obj), obj.hp, g.time)
            close = id(obj) in self.close_in or not has_ammo
            if d < 270 and w.los(p.x, p.y, obj.x, obj.y):
                aim_at = (obj.x, obj.y)
                fire = True
                if not close:
                    stop = 9999
                    if g.time - self.prop_watch[2] > 4.0:
                        self.close_in.add(id(obj))
            if d < 78:
                aim_at = (obj.x, obj.y)
                melee = True
                stop = 9999
        elif kind in ('safe', 'mainframe') and obj is not None:
            tgt_xy = (obj.x, obj.y)
            lab = p.prompt[0] if p.prompt else ''
            if ('Safe' in lab) or ('Mainframe' in lab):
                want_interact = True
                holding = True
                stop = 9999
            elif math.hypot(obj.x - p.x, obj.y - p.y) < 58:
                want_interact = True         # something else has the prompt (pickup) - take it
        elif kind == 'hostage' and obj is not None:
            tgt_xy = (obj.x, obj.y)
            lab = p.prompt[0] if p.prompt else ''
            if lab == 'Befreien':
                want_interact = True
                stop = 9999
        elif kind == 'revive':
            if math.hypot(obj.x - p.x, obj.y - p.y) < 58:
                want_interact = True
                holding = True
                stop = 9999
        elif kind == 'follow' and obj is not None:
            tgt_xy = (obj.x, obj.y)
            stop = 70
        # ---- movement towards the goal
        door = None
        if tgt_xy is not None and stop < 9999:
            d = math.hypot(tgt_xy[0] - p.x, tgt_xy[1] - p.y)
            if d > stop:
                mx, my, door = self.follow(g, tgt_xy[0], tgt_xy[1])
        if door is not None:
            cx, cy = door[0] * T + T / 2, door[1] * T + T / 2
            dd = math.hypot(cx - p.x, cy - p.y)
            self.blocker = 'locked door at %s' % (door,)
            if dd < 60:
                t_ = self.door_t.get(door, 0.0) + DT
                self.door_t[door] = t_
                polite = (p.cls == 'hacker' or p.items.get('keycard')) and t_ < 2.5
                if polite:
                    want_interact = True
                    if dd < 40:
                        mx = my = 0.0
                else:
                    aim_at = (cx, cy)
                    melee = True
                    fire = has_ammo
                    if dd < 44:
                        mx = my = 0.0
        # ---- combat overrides
        if near is not None:
            d, n, is_prop = near
            aim_at = (n.x, n.y)
            aim_actor = not is_prop
            boss = getattr(n, 'boss', False)
            mrange = D.WEAPONS[p.melee]['reach'] + p.r + getattr(n, 'r', 14)
            rng_ = D.WEAPONS[p.gun['key']]['range'] if p.gun else 0
            fire = has_ammo and d < max(rng_, 200) + 40
            melee = d < mrange + 6
            keep = 300 if boss else (min(210, rng_ * 0.7) if has_ammo else 30)
            self.strafe_t -= DT
            if self.strafe_t <= 0:
                self.strafe_t = self.rng.uniform(0.5, 1.1)
                self.strafe = -self.strafe
            ux, uy = (n.x - p.x) / (d or 1), (n.y - p.y) / (d or 1)
            if not holding:
                if d < keep - 40 and not is_prop:
                    cand = [(-ux, -uy), (-uy * self.strafe, ux * self.strafe), (uy * self.strafe, -ux * self.strafe)]
                elif d > keep + 110 or not has_ammo or d > rng_:
                    cand = [(mx, my)] if (mx or my) and kind in ('kill', 'revive') else [(ux, uy)]
                    if kind == 'revive':
                        cand = [(mx, my)]
                else:
                    cand = [(-uy * self.strafe, ux * self.strafe), (uy * self.strafe, -ux * self.strafe)]
                if kind == 'revive' and (mx or my):
                    cand = [(mx, my)]
                mx = my = 0.0
                for c in cand:
                    m = self.safe_move(g, c[0], c[1])
                    if m:
                        mx, my = m
                        break
                if d < 230 and p.dodge_cd <= 0 and self.rng.random() < 0.02 and (mx or my) and kind != 'revive':
                    inp.dodge_p = True
            self.aim(inp, aim_at[0], aim_at[1], aim_actor)
        elif aim_at is not None:
            self.aim(inp, aim_at[0], aim_at[1])
        elif mx or my:
            inp.ax, inp.ay = mx, my
        inp.fire = fire
        inp.fire_p = fire
        inp.melee = melee
        inp.melee_p = melee
        if want_interact:
            self.press_interact(g, inp)
        inp.mx, inp.my = mx, my
        self.int_prev = inp.interact
        return inp


def pick_goal(g, ref):
    if g.exit_open:
        return ('exit', None, g.exit)
    # own objective list from the open missions (g.objectives is stale after safe/hack/rescue, see report)
    objs = []
    for m in g.missions:
        if m['done']:
            continue
        o = next((n for n in g.npcs if n.tag == m['tag'] and not n.dead), None)
        if o is None:
            o = next((q for q in g.props if q.tag == m['tag'] and not q.dead and not q.used and q.kind != 'cell_door'), None)
        if o is not None:
            objs.append(o)
    if not objs:
        return ('none', None, None)
    o = min(objs, key=lambda q: math.hypot(q.x - ref.x, q.y - ref.y))
    if isinstance(o, G.Prop):
        return (o.kind, o, (o.x, o.y))
    return ('hostage' if o.kind == 'hostage' else 'kill', o, (o.x, o.y))


def diagnose(g, brains, goal):
    p = brains[0].p if not brains[0].p.downed or len(brains) == 1 else brains[1].p
    b = next(q for q in brains if q.p is p)
    w = g.world
    info = {'goal': goal[0], 'pos': (int(p.x // T), int(p.y // T)), 'mode': b.mode,
            'open_missions': [m['type'] for m in g.missions if not m['done']],
            'prompt': p.prompt[0] if p.prompt else None, 'threats': len(b.threats(g)), 'blocker': b.blocker,
            'stale_game_objectives': [getattr(o, 'kind', '?') for o in g.objectives], 'hp': [round(q.hp) for q in g.players], 'downed': [q.downed for q in g.players]}
    if goal[2]:
        gx, gy = goal[2]
        info['goal_tile'] = (int(gx // T), int(gy // T))
        info['goal_dist'] = round(math.hypot(gx - p.x, gy - p.y))
        path = w.path(p.x, p.y, gx, gy, limit=200000)
        info['path'] = None if path is None else len(path)
        if path:
            tx, ty = int(path[0][0] // T), int(path[0][1] // T)
            info['next_tile'] = (tx, ty, w.tile(tx, ty), w.block[ty][tx])
            locked = [(int(x // T), int(y // T)) for x, y in path if w.tile(int(x // T), int(y // T)) == C.T_DOOR_LOCKED]
            info['locked_on_path'] = locked[:4]
        else:
            # what surrounds the goal?
            tx, ty = int(gx // T), int(gy // T)
            info['goal_nb'] = [(dx, dy, w.tile(tx + dx, ty + dy), w.block[ty + dy][tx + dx] if 0 <= ty + dy < w.h and 0 <= tx + dx < w.w else -1,
                                getattr(g.prop_at.get((tx + dx, ty + dy)), 'kind', None))
                               for dy in (-1, 0, 1) for dx in (-1, 0, 1)]
    return info


def run_floor(floor, classes, seed, verbose=False, wall_deadline=None):
    rng = random.Random(seed * 1000 + floor)
    random.seed(seed * 7 + floor)
    mgr = FakeMgr()
    cfg = [{'dev': 'kb', 'brother': 'big', 'cls': classes[0]}]
    if len(classes) > 1:
        cfg.append({'dev': 'pad0', 'brother': 'small', 'cls': classes[1]})
    g = G.Game(cfg, mgr, seed)
    random.seed(seed * 7 + floor)
    if floor != 1:
        g.load_floor(floor)
    g.continues = 3
    tier2 = [k for k in D.GUNS if D.WEAPONS[k]['tier'] == 2]
    gear = []
    for p in g.players:
        k = rng.choice(tier2)
        p.guns.append(p.new_gun(k))
        mods = rng.sample([m for m in D.MODS if not (m == 'brother' and len(classes) < 2)], min(floor - 1, len(D.MODS) - 1))
        for m in mods:
            p.add_mod(g, m)
        p.hp = p.maxhp
        gear.append((p.cls, k, mods))
    brains = [Brain(p, random.Random(seed * 31 + i)) for i, p in enumerate(g.players)]
    downs = 0
    chips = 0
    was_down = [False] * len(g.players)
    res = {'floor': floor, 'players': len(classes), 'classes': classes, 'seed': seed,
           'missions': [m['type'] for m in g.missions], 'result': 'timeout', 'events': []}
    anchor = [g.players[0].x, g.players[0].y, 0.0]
    last_key = None
    unstuck_used = False
    frames = int(FLOOR_LIMIT / DT)
    minhp = [p.maxhp for p in g.players]
    dmg_taken = 0.0
    prev_hp = [p.hp for p in g.players]
    goal = ('none', None, None)
    mission_t = {}
    try:
        for i in range(frames):
            alive = [p for p in g.players if not p.downed]
            leader = alive[0] if alive else g.players[0]
            if i % 6 == 0:
                goal = pick_goal(g, leader)
            for b in brains:
                gl = goal
                mgr.st[b.p.dev] = b.step(g, gl, leader)
            c0 = g.continues
            r = g.update(DT)
            if g.continues < c0:
                chips += 1
                res['events'].append('%.0fs clone chip used' % g.time)
            for k, p in enumerate(g.players):
                if p.downed and not was_down[k]:
                    downs += 1
                    res['events'].append('%.0fs %s down' % (g.time, p.cls))
                was_down[k] = p.downed
                if p.hp < prev_hp[k]:
                    dmg_taken += prev_hp[k] - p.hp
                prev_hp[k] = p.hp
            for m in g.missions:
                if m['done'] and m['tag'] not in mission_t:
                    mission_t[m['tag']] = round(g.time, 1)
            if r in ('level_done', 'victory'):
                res['result'] = 'done'
                break
            if r == 'gameover':
                res['result'] = 'gameover'
                res['diag'] = diagnose(g, brains, goal)
                break
            if i % 60 == 0:
                ohp = sum(getattr(o, 'hp', 0) for o in ([goal[1]] if goal[1] is not None and not isinstance(goal[1], dict) else []) if getattr(o, 'hp', 0) < 1e8)
                key = (sum(m['done'] for m in g.missions), g.exit_open, round(ohp), g.kills, tuple(was_down))
                if key != last_key or dist((leader.x, leader.y), anchor) > 150:
                    last_key = key
                    anchor = [leader.x, leader.y, g.time]
                elif g.time - anchor[2] > STUCK_S:
                    dg = diagnose(g, brains, goal)
                    dg['t'] = round(g.time)
                    if not unstuck_used:
                        unstuck_used = True
                        res['stuck1'] = dg
                        for b in brains:
                            b.unstuck = 7.0
                            b.path = None
                        anchor = [leader.x, leader.y, g.time]
                    else:
                        res['result'] = 'stuck'
                        res['diag'] = dg
                        break
                if wall_deadline and time.time() > wall_deadline:
                    res['result'] = 'wallclock'
                    res['diag'] = diagnose(g, brains, goal)
                    break
                if verbose and i % 600 == 0:
                    print('  t=%3d goal=%s pos=%s hp=%s done=%d/%d thr=%d mode=%s' % (
                        g.time, goal[0], (int(leader.x // T), int(leader.y // T)), [round(p.hp) for p in g.players],
                        sum(m['done'] for m in g.missions), len(g.missions), len(brains[0].threats(g)), [b.mode for b in brains]))
        else:
            res['diag'] = diagnose(g, brains, goal)
    except Exception:
        import traceback
        res['result'] = 'exception'
        res['trace'] = traceback.format_exc()
    res['sim_s'] = round(g.time, 1)
    res['downs'] = downs
    res['continues_used'] = chips
    res['kills'] = g.kills
    res['dmg_taken'] = round(dmg_taken)
    res['mission_t'] = mission_t
    res['missions_done'] = sum(m['done'] for m in g.missions)
    res['gear'] = gear
    if g.boss is not None:
        res['boss_hp_left'] = round(max(0.0, g.boss.hp) / g.boss.maxhp, 2)
        res['boss_maxhp'] = round(g.boss.maxhp)
    res['map'] = (g.world.w, g.world.h)
    return res


def parse_range(s):
    out = []
    for part in s.split(','):
        if '-' in part:
            a, b = part.split('-')
            out += list(range(int(a), int(b) + 1))
        else:
            out.append(int(part))
    return out


def main():
    a = sys.argv[1:]

    def opt(name, default):
        return a[a.index(name) + 1] if name in a else default
    floors = parse_range(opt('--floors', '1'))
    seeds = parse_range(opt('--seeds', '1'))
    cfgname = opt('--cfg', 'duo')
    out = opt('--out', None)
    budget = float(opt('--budget', '70'))
    verbose = '--verbose' in a
    t0 = time.time()
    for fl in floors:
        for sd in seeds:
            if time.time() - t0 > budget:
                print('SKIPPED floor %d seed %d (process budget)' % (fl, sd))
                continue
            if cfgname == 'solo':
                classes = ['ghost']
            elif cfgname == 'duo':
                classes = ['runner', 'medic'] if sd % 2 else ['tank', 'hacker']
            else:
                classes = cfgname.split('+')
            t1 = time.time()
            r = run_floor(fl, classes, sd, verbose, wall_deadline=t0 + budget + 25)
            r['wall_s'] = round(time.time() - t1, 1)
            line = json.dumps(r, ensure_ascii=False, default=str)
            if out:
                with open(out, 'a', encoding='utf-8') as f:
                    f.write(line + '\n')
            short = {k: r[k] for k in ('floor', 'players', 'classes', 'seed', 'missions', 'result', 'sim_s', 'downs',
                                       'continues_used', 'kills', 'dmg_taken', 'missions_done', 'wall_s', 'boss_hp_left', 'boss_maxhp', 'mission_t', 'events') if k in r}
            print(json.dumps(short, ensure_ascii=False))
            for k in ('stuck1', 'diag', 'trace'):
                if k in r:
                    print('   ', k, r[k])
            sys.stdout.flush()
    print('BOT RUN END')


if __name__ == '__main__':
    main()
