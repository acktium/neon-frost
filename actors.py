"""NEON FROST - actors: players (the two brothers) and NPCs (AI, elites, cyberpsychos, bosses)."""
import math
import random
import const as C
import data as D
import gfx

T = C.TILE
TAU = math.tau


def ang_diff(a, b):
    return (a - b + math.pi) % TAU - math.pi


def facing_of(ang):
    c, s = math.cos(ang), math.sin(ang)
    if abs(c) > abs(s):
        return 'right' if c > 0 else 'left'
    return 'down' if s > 0 else 'up'


class Actor:
    is_player = False

    def __init__(self, x, y):
        self.x, self.y = x, y
        self.r = 13
        self.hp = self.maxhp = 50
        self.faction = 'civil'
        self.body = 'flesh'
        self.ang = math.pi / 2
        self.kvx = self.kvy = 0.0
        self.flash = 0.0
        self.anim = 0.0
        self.moving = False
        self.stun = self.freeze = self.burn = self.slow = self.sleep = 0.0
        self.chill = 0.0
        self.burn_src = None
        self.dead = False
        self.shield = 0.0
        self.flying = False
        self.name = ''
        self.cloak = 0.0
        self.swing = 0.0        # melee swing animation timer
        self.swing_key = 'fist'
        self.last_hit = -99.0
        self.boss = False
        self.psycho = False
        self.affixes = []
        self.target_mark = False
        self.windup = 0.0
        self.state = 'calm'
        self.weapon = None
        self.st = {'flee': False}

    def knock(self, kx, ky):
        self.kvx += kx
        self.kvy += ky

    def apply_knock(self, g, dt):
        if self.kvx or self.kvy:
            self.x, self.y, hx, hy = g.world.move(self.x, self.y, self.kvx * dt, self.kvy * dt, self.r * 0.8, self.flying)
            f = max(0.0, 1 - 9 * dt)
            self.kvx *= f
            self.kvy *= f
            if abs(self.kvx) + abs(self.kvy) < 8:
                self.kvx = self.kvy = 0.0

    def tick_status(self, g, dt):
        if self.flash > 0:
            self.flash -= dt
        if self.swing > 0:
            self.swing -= dt
        if self.burn > 0:
            self.burn -= dt
            if int((self.burn + dt) * 4) != int(self.burn * 4):
                g.hurt(self, 5, 'fire', self.burn_src, 0, 0, dot=True)
                g.puff(self.x, self.y - 20, (255, 150, 40), 2, glow=True, up=True)
        for k in ('stun', 'freeze', 'slow', 'sleep', 'chill'):
            v = getattr(self, k)
            if v > 0:
                setattr(self, k, v - dt)


# =====================================================================================================
class Player(Actor):
    is_player = True

    def __init__(self, g, idx, cfg):
        super().__init__(0, 0)
        self.idx = idx
        self.dev = cfg['dev']
        self.brother = cfg['brother']
        self.cls = cfg['cls']
        self.cdef = D.CLASSES[self.cls]
        self.name = D.BROTHERS[self.brother]['name']
        self.color = (80, 230, 255) if idx == 0 else (255, 90, 220)
        self.faction = 'player'
        self.maxhp = self.hp = float(self.cdef['hp'])
        self.guns = [self.new_gun(self.cdef['gun'])]
        if self.cls == 'medic':
            self.guns.insert(0, self.new_gun('pistol'))
        self.gi = 0
        self.melee = self.cdef['melee']
        self.items = {}
        for it in self.cdef['items']:
            self.items[it] = self.items.get(it, 0) + 1
        self.item_sel = next(iter(self.items), None)
        self.mods = []
        self.acd = 0.0              # ability cooldown remaining
        self.fire_cd = self.melee_cd = 0.0
        self.dodge_t = self.dodge_cd = 0.0
        self.dvx = self.dvy = 0.0
        self.vx = self.vy = 0.0
        self.invuln = 0.0
        self.downed = False
        self.revive = 0.0
        self.hurt_t = 0.0
        self.spin = 0.0
        self.buff_wine = self.buff_stim = 0.0
        self.charge_t = 0.0
        self.ambush = False
        self.second_used = False
        self.sx = self.sy = 0.0     # last screen position (for mouse aiming)
        self.prompt = None          # (text, x, y) interaction hint
        self.hold_t = 0.0
        self.hold_target = None
        self.hold_need = 1.0
        self.empty_t = 0.0
        self.step_t = 0.0
        self.drone_cd = 0.0
        self.kills = 0
        self.max_shield = 0.0

    @staticmethod
    def new_gun(key):
        return {'key': key, 'ammo': D.WEAPONS[key]['ammo']}

    def has(self, mod):
        return mod in self.mods

    def add_mod(self, g, mod):
        self.mods.append(mod)
        if mod == 'hp':
            self.maxhp += 35
            self.hp = self.maxhp
        if mod == 'shield':
            self.max_shield = 25
            self.shield = max(self.shield, 25)

    def add_item(self, key, n=1):
        self.items[key] = self.items.get(key, 0) + n
        if self.item_sel is None or self.items.get(self.item_sel, 0) <= 0:
            self.item_sel = key

    def use_up(self, key):
        self.items[key] -= 1
        if self.items[key] <= 0:
            del self.items[key]
            self.item_sel = next(iter(self.items), None)

    @property
    def gun(self):
        return self.guns[self.gi] if self.guns else None

    def dmg_mult(self, g, melee=False):
        m = 1.0
        if self.buff_wine > 0:
            m *= 1.4
        if self.has('berserk') and self.hp < self.maxhp * 0.35:
            m *= 1.5
        if self.has('brother'):
            o = g.other(self)
            if o and not o.downed and math.hypot(o.x - self.x, o.y - self.y) < 260:
                m *= 1.2
        if melee and self.has('melee'):
            m *= 1.4
        if self.has('crit') and random.random() < 0.2:
            m *= 2.0
        if self.ambush:
            m *= 3.0
        return m

    def speed(self, g):
        s = self.cdef['speed']
        if self.has('speed'):
            s *= 1.12
        if self.has('berserk') and self.hp < self.maxhp * 0.35:
            s *= 1.2
        if self.buff_stim > 0:
            s *= 1.25
        if self.slow > 0 or self.chill > 0:
            s *= 0.6
        if self.spin > 0.3:
            s *= 0.6
        return s * g.weather.move_mult

    # ------------------------------------------------------------------ update
    def update(self, g, inp, dt):
        self.tick_status(g, dt)
        self.prompt = None
        for k in ('fire_cd', 'melee_cd', 'dodge_cd', 'invuln', 'hurt_t', 'buff_wine', 'buff_stim', 'empty_t', 'cloak'):
            v = getattr(self, k)
            if v > 0:
                setattr(self, k, v - dt)
        if self.cloak <= 0:
            self.ambush = False
        cdr = 1.0
        if self.has('cool'):
            cdr *= 1.43
        if self.buff_stim > 0:
            cdr *= 2.0
        if self.acd > 0:
            self.acd -= dt * cdr
        if self.downed:
            self.moving = False
            return
        # regen / shield recharge out of combat
        calm = g.time - self.last_hit > 5.0
        if calm:
            if self.has('regen') and self.hp < self.maxhp:
                self.hp = min(self.maxhp, self.hp + 1.5 * dt)
            if self.cls == 'medic' and self.hp < self.maxhp:
                self.hp = min(self.maxhp, self.hp + 0.8 * dt)
            if self.max_shield and self.shield < self.max_shield:
                self.shield = min(self.max_shield, self.shield + 6 * dt)
        # ---- aim
        if inp.mouse is not None:
            dx, dy = inp.mouse[0] - self.sx, inp.mouse[1] - (self.sy - 22)
            if dx * dx + dy * dy > 16:
                self.ang = math.atan2(dy, dx)
        elif inp.has_aim:
            self.ang = math.atan2(inp.ay, inp.ax)
            self.ang = g.aim_assist(self, self.ang, 0.22)
        elif inp.mx or inp.my:
            self.ang = g.aim_assist(self, math.atan2(inp.my, inp.mx), 0.6)
        else:
            self.ang = g.aim_assist(self, self.ang, 0.35)
        if self.buff_wine > 0:
            self.ang += math.sin(g.time * 5 + self.idx) * 0.05
        # ---- movement
        frozen = self.freeze > 0 or self.stun > 0
        sp = self.speed(g)
        mx, my = (0.0, 0.0) if frozen else (inp.mx, inp.my)
        if self.charge_t > 0:
            self.charge_t -= dt
            g.charge_step(self, dt)
        elif self.dodge_t > 0:
            self.dodge_t -= dt
            self.x, self.y, _, _ = g.world.move(self.x, self.y, self.dvx * dt, self.dvy * dt, self.r * 0.8)
        else:
            on_ice = g.world.tile(int(self.x // T), int(self.y // T)) == C.T_ICE
            k = 3.0 if on_ice else 18.0
            f = min(1.0, k * dt)
            self.vx += (mx * sp - self.vx) * f
            self.vy += (my * sp - self.vy) * f
            self.x, self.y, hx, hy = g.world.move(self.x, self.y, self.vx * dt, self.vy * dt, self.r * 0.8)
            if hx:
                self.vx = 0
            if hy:
                self.vy = 0
            if inp.dodge_p and self.dodge_cd <= 0 and not frozen:
                dx, dy = (mx, my) if (mx or my) else (math.cos(self.ang), math.sin(self.ang))
                ln = math.hypot(dx, dy) or 1
                self.dvx, self.dvy = dx / ln * 560, dy / ln * 560
                self.dodge_t = 0.26
                self.invuln = max(self.invuln, 0.3)
                cd = 0.9
                if self.cls == 'runner':
                    cd *= 0.6
                if self.has('dodge'):
                    cd *= 0.65
                self.dodge_cd = cd
                g.sfx('ability_dash', self.x, self.y, 0.35)
                g.puff(self.x, self.y, (220, 230, 255), 6)
        self.apply_knock(g, dt)
        self.moving = abs(self.vx) + abs(self.vy) > 30 or self.dodge_t > 0
        if self.moving:
            self.anim += dt * (10 if self.dodge_t <= 0 else 20)
            self.step_t -= dt
            if self.step_t <= 0:
                self.step_t = 0.3
                if g.world.outdoor_px(self.x, self.y):
                    g.sfx('step_snow', self.x, self.y, 0.22)
                    if random.random() < 0.5:
                        g.world.stamp(gfx.decal('snow_footprint'), self.x, self.y + 2, 120)
                if self.cls != 'ghost' and self.cloak <= 0:
                    g.noise(self.x, self.y, 70, self, quiet=True)
        else:
            self.anim = 0
        g.open_doors_near(self)
        if frozen:
            return
        # ---- weapons
        if inp.switch_p and len(self.guns) > 1:
            self.gi = (self.gi + 1) % len(self.guns)
            self.spin = 0
            g.sfx('ui_move', self.x, self.y, 0.5)
        gun = self.gun
        if gun and self.charge_t <= 0:
            w = D.WEAPONS[gun['key']]
            if inp.fire:
                if w['special'] == 'spinup' and self.spin < 0.55:
                    self.spin += dt
                elif self.fire_cd <= 0:
                    if gun['ammo'] is not None and gun['ammo'] <= 0:
                        if self.empty_t <= 0:
                            self.empty_t = 0.4
                            g.sfx('empty_click', self.x, self.y, 0.6)
                            for i, o in enumerate(self.guns):
                                if o['ammo'] is None or o['ammo'] > 0:
                                    self.gi = i
                                    break
                    else:
                        g.fire_weapon(self, gun['key'], self.ang, self.dmg_mult(g))
                        if gun['ammo'] is not None and not (self.has('ammo') and random.random() < 0.2):
                            gun['ammo'] -= 1
                        self.fire_cd = 1.0 / w['rate']
                        self.break_cloak()
            else:
                self.spin = max(0.0, self.spin - dt * 2)
        mw = D.WEAPONS[self.melee]
        if inp.melee and self.melee_cd <= 0 and self.charge_t <= 0:
            self.melee_cd = 1.0 / mw['rate']
            g.melee_attack(self, self.melee, self.ang, self.dmg_mult(g, True))
            self.break_cloak()
        # ---- ability
        if inp.ability_p:
            if self.acd <= 0:
                g.use_ability(self)
            else:
                g.sfx('deny', self.x, self.y, 0.4)
        # ---- items
        if inp.item_next_p and self.items:
            keys = list(self.items)
            i = keys.index(self.item_sel) if self.item_sel in keys else -1
            self.item_sel = keys[(i + 1) % len(keys)]
            g.sfx('ui_move', self.x, self.y, 0.5)
        if inp.item_p:
            if self.item_sel and self.items.get(self.item_sel, 0) > 0:
                g.use_item(self, self.item_sel)
            else:
                g.sfx('deny', self.x, self.y, 0.4)
        # ---- interaction
        g.interact(self, inp, dt)
        # ---- buddy drone mod
        if self.has('drone'):
            self.drone_cd -= dt
            if self.drone_cd <= 0:
                t = g.nearest_enemy(self, 330)
                if t:
                    self.drone_cd = 0.55
                    a = math.atan2(t.y - self.y, t.x - self.x)
                    g.spawn_bullet(self, self.x + math.cos(g.time * 2) * 22, self.y - 34, a, 900, 7, 'energy', 'player', color=(150, 255, 255))
                    g.sfx('turret_shot', self.x, self.y, 0.25)
                else:
                    self.drone_cd = 0.25

    def break_cloak(self):
        if self.cloak > 0:
            self.cloak = 0
        self.ambush = False


# =====================================================================================================
COMBAT_KINDS = ('thug', 'gunner', 'cop', 'guard', 'heavy', 'ninja', 'drone', 'elfbot')


class NPC(Actor):
    def __init__(self, g, spec):
        kind = spec['kind']
        st = D.NPCS.get(kind) or D.NPCS['civilian']
        super().__init__(spec['x'] * T, spec['y'] * T)
        self.kind = kind
        self.st = st
        self.name = st['name']
        self.r = st['radius']
        scale = 1 + 0.08 * (g.floor - 1)
        if g.n_players == 1:
            scale *= 0.85
        self.maxhp = self.hp = st['hp'] * (scale if kind in COMBAT_KINDS or kind in ('krampus', 'nikolaus') else 1)
        self.dmg = st['dmg'] * (1 + 0.05 * (g.floor - 1))
        self.spd = st['speed']
        self.body = st['body']
        self.faction = st['faction']
        self.weapon = st['weapon']
        self.sight = st['sight']
        self.flying = st['flying']
        self.tag = spec.get('tag')
        self.drops = spec.get('drops')
        self.behavior = spec.get('behavior', 'idle')
        self.patrol = [(px * T, py * T) for px, py in (spec.get('patrol') or [])]
        self.pi = 0
        self.home = (self.x, self.y)
        self.room = spec.get('room')
        self.state = 'calm'          # calm / combat / search / flee
        self.target = None
        self.goal = None
        self.path = None
        self.path_t = 0.0
        self.think_t = random.random() * 0.3
        self.atk_cd = 0.6 + random.random()
        self.windup = 0.0
        self.burst = 0
        self.alerted = False
        self.provoked = False
        self.aggro = False
        self.alert_mark = 0.0
        self.bark = None             # (text, time left)
        self.bark_cd = random.random() * 8
        self.wander_t = random.random() * 3
        self.strafe = random.choice((-1, 1))
        self.affixes = []
        self.psycho = False
        self.variant = random.randrange(6)
        self.boss = kind in ('krampus', 'nikolaus')
        self.leap_cd = 2.0
        self.shield_max = 0.0
        self.shield_t = 0.0
        self.search_t = 0.0
        self.flee_t = 0.0
        self.ally_t = 0.0
        self.follow = None
        self.hat = (kind in ('civilian', 'hobo', 'merchant') and random.random() < 0.3)
        self.target_mark = False     # mission target
        # boss state
        self.b_t = 2.5
        self.b_mode = None
        self.b_timer = 0.0
        self.b_ang = 0.0
        self.b_summons = 0
        self.b_marks = []
        if self.boss:
            self.aggro = False
            self.sight = st['sight']

    # ------------------------------------------------------------------ helpers
    def add_affix(self, a):
        if a in self.affixes:
            return
        self.affixes.append(a)
        if a == 'schnell':
            self.spd *= 1.45
        elif a == 'panzer':
            self.maxhp *= 1.8
            self.hp = self.maxhp
            self.body = 'armor'
        elif a == 'schild':
            self.shield_max = self.shield = 40.0

    def make_psycho(self, g):
        self.psycho = True
        self.faction = 'psycho'
        self.name = 'CYBERPSYCHO'
        self.maxhp = self.hp = (260 + 60 * g.floor) * (0.8 if g.n_players == 1 else 1)
        self.spd *= 1.5
        self.dmg *= 1.3
        self.sight = 520
        self.behavior = 'wander'
        self.aggro = True
        for a in random.sample(['schnell', 'sprung', 'vampir', 'feuer', 'schild'], 2):
            self.add_affix(a)

    def say(self, group, chance=1.0, force=False):
        if (self.bark is None or force) and random.random() < chance:
            lines = D.BARKS.get(group)
            if lines:
                self.bark = [random.choice(lines), 2.6]

    def hostile_to_players(self, g):
        if self.faction == 'ally':
            return False
        if self.psycho or self.provoked:
            return True
        f = self.faction
        if f == 'gang':
            return True
        if f == 'corp':
            if self.st['flee']:
                return False
            return self.alerted or self.kind in ('ninja', 'elfbot') or self.boss or g.floor >= 9 or g.alarm > 0
        if f == 'law':
            return g.wanted > 0 or self.alerted
        return False

    def alert(self, g, pos=None, spread=True):
        if self.dead or self.faction in ('civil', 'ally') or self.st['flee']:
            return
        first = not self.alerted
        self.alerted = True
        if pos and self.state != 'combat':
            self.state = 'search'
            self.goal = pos
            self.search_t = 6.0
            self.path = None
        if first and spread:
            self.alert_mark = 0.9
            for o in g.npcs:
                if o is not self and not o.dead and o.faction == self.faction and not o.alerted \
                        and abs(o.x - self.x) < 300 and abs(o.y - self.y) < 300:
                    o.alert(g, pos, spread=False)

    def on_hit(self, g, src):
        self.sleep = 0
        if src is None or src is self:
            return
        if getattr(src, 'is_player', False):
            if self.faction == 'ally':
                return
            if self.st['flee'] or self.faction == 'civil':
                g.crime(self)
                self.state = 'flee'
                self.flee_t = 6.0
                self.goal = None
                self.say('civil_flee', 1.0, True)
                return
            if self.faction == 'law' and not self.hostile_to_players(g):
                g.crime(self)
            self.provoked = True
            self.alert(g, (src.x, src.y))
        if isinstance(src, Actor) and not self.st['flee'] and self.target is None and not src.dead:
            self.target = src
            self.state = 'combat'

    # ------------------------------------------------------------------ AI
    def update(self, g, dt):
        self.tick_status(g, dt)
        if self.bark:
            self.bark[1] -= dt
            if self.bark[1] <= 0:
                self.bark = None
        if self.alert_mark > 0:
            self.alert_mark -= dt
        if self.shield_max and self.shield < self.shield_max and g.time - self.last_hit > 3:
            self.shield = min(self.shield_max, self.shield + 20 * dt)
        self.apply_knock(g, dt)
        if self.freeze > 0 or self.stun > 0 or self.sleep > 0:
            self.moving = False
            self.windup = 0
            return
        if self.boss:
            self.boss_update(g, dt)
            return
        self.think_t -= dt
        if self.think_t <= 0:
            self.think_t = 0.22 + random.random() * 0.1
            self.think(g)
        self.atk_cd -= dt
        self.leap_cd -= dt
        mvx = mvy = 0.0
        sp = self.spd * g.weather.move_mult * (0.55 if (self.slow > 0 or self.chill > 0) else 1)
        st = self.state
        if st == 'combat' and self.target is not None:
            t = self.target
            dx, dy = t.x - self.x, t.y - self.y
            d = math.hypot(dx, dy) or 1
            see = g.world.los(self.x, self.y, t.x, t.y)
            w = D.WEAPONS.get(self.weapon) if self.weapon else None
            if see:
                self.ang = math.atan2(dy, dx)
                self.goal = (t.x, t.y)
            if self.windup > 0:
                self.windup -= dt
                if self.windup <= 0:
                    self.do_attack(g, w, d)
            elif w is None:
                if d > 70:
                    mvx, mvy = self.steer(g, t.x, t.y, see and d < 260, dt)
            elif w['melee']:
                reach = w['reach'] + self.r
                if d > reach * 0.8 or not see:
                    mvx, mvy = self.steer(g, t.x, t.y, see and d < 220, dt)
                    if 'sprung' in self.affixes and see and 110 < d < 300 and self.leap_cd <= 0:
                        self.leap_cd = 3.0
                        self.knock(dx / d * 900, dy / d * 900)
                        g.sfx('ability_dash', self.x, self.y, 0.5)
                    if self.psycho and random.random() < dt * 1.2:
                        a = random.random() * TAU
                        self.knock(math.cos(a) * 600, math.sin(a) * 600)
                elif self.atk_cd <= 0:
                    self.windup = 0.28 if self.kind != 'ninja' else 0.18
                    self.swing_key = self.weapon
            else:
                pref = 250 if self.kind != 'heavy' else 170
                if not see or d > pref * 1.35:
                    mvx, mvy = self.steer(g, t.x, t.y, False, dt)
                else:
                    # strafe / keep distance
                    px, py = -dy / d * self.strafe, dx / d * self.strafe
                    back = -0.7 if d < pref * 0.55 else (0.5 if d > pref else 0)
                    mvx, mvy = px * 0.6 + dx / d * back, py * 0.6 + dy / d * back
                    if random.random() < dt * 0.6:
                        self.strafe *= -1
                    if self.atk_cd <= 0:
                        self.windup = 0.38
                        self.burst = 3 if self.weapon == 'smg' else 1
                    if self.psycho and random.random() < dt * 1.0:
                        a = random.random() * TAU
                        self.knock(math.cos(a) * 600, math.sin(a) * 600)
        elif st == 'search':
            self.search_t -= dt
            if self.goal is None or self.search_t <= 0:
                self.state = 'calm'
                self.path = None
            else:
                gx, gy = self.goal
                if abs(gx - self.x) + abs(gy - self.y) < 30:
                    self.goal = None
                else:
                    mvx, mvy = self.steer(g, gx, gy, False, dt)
        elif st == 'flee':
            self.flee_t -= dt
            if self.flee_t <= 0:
                self.state = 'calm'
                self.goal = None
            else:
                if self.goal is None or abs(self.goal[0] - self.x) + abs(self.goal[1] - self.y) < 30:
                    self.goal = self.random_spot(g, 300)
                    self.path = None
                if self.goal:
                    mvx, mvy = self.steer(g, self.goal[0], self.goal[1], False, dt)
                    sp *= 1.5
        else:
            mvx, mvy, sp = self.calm_move(g, dt, sp)
        ln = math.hypot(mvx, mvy)
        if ln > 0.05:
            if ln > 1:
                mvx, mvy = mvx / ln, mvy / ln
            ox, oy = self.x, self.y
            self.x, self.y, hx, hy = g.world.move(self.x, self.y, mvx * sp * dt, mvy * sp * dt, self.r * 0.75, self.flying)
            self.moving = abs(self.x - ox) + abs(self.y - oy) > 0.2
            if (hx or hy) and not self.moving:
                self.path = None
                self.path_t = 0
            if self.state != 'combat' or self.target is None:
                self.ang = math.atan2(mvy, mvx)
            self.anim += dt * 9
            g.open_doors_near(self)
        else:
            self.moving = False
            self.anim = 0

    def calm_move(self, g, dt, sp):
        b = self.behavior
        if self.follow is not None:
            f = self.follow
            if f.dead:
                self.follow = None
                return 0, 0, sp
            d = math.hypot(f.x - self.x, f.y - self.y)
            if d > 90:
                mv = self.steer(g, f.x, f.y, d < 200 and g.world.los(self.x, self.y, f.x, f.y), dt)
                return mv[0], mv[1], sp * (1.3 if d > 250 else 1)
            return 0, 0, sp
        if b == 'patrol' and self.patrol:
            gx, gy = self.patrol[self.pi % len(self.patrol)]
            if abs(gx - self.x) + abs(gy - self.y) < 34:
                self.pi += 1
                self.wander_t = 1.0 + random.random() * 1.5
                return 0, 0, sp
            if self.wander_t > 0:
                self.wander_t -= dt
                return 0, 0, sp
            mv = self.steer(g, gx, gy, False, dt)
            return mv[0], mv[1], sp * 0.5
        if b == 'wander':
            if self.goal is None:
                self.wander_t -= dt
                if self.wander_t <= 0:
                    self.goal = self.random_spot(g, 240)
                    self.path = None
                    self.wander_t = 2 + random.random() * 5
                return 0, 0, sp
            gx, gy = self.goal
            if abs(gx - self.x) + abs(gy - self.y) < 30:
                self.goal = None
                return 0, 0, sp
            mv = self.steer(g, gx, gy, False, dt)
            if mv == (0, 0):
                self.goal = None
            return mv[0], mv[1], sp * (0.45 if not self.psycho else 0.9)
        # guard / idle: return to post
        hx, hy = self.home
        if abs(hx - self.x) + abs(hy - self.y) > 40:
            mv = self.steer(g, hx, hy, False, dt)
            return mv[0], mv[1], sp * 0.6
        return 0, 0, sp

    def random_spot(self, g, rad):
        for _ in range(8):
            a = random.random() * TAU
            d = 60 + random.random() * rad
            x, y = self.x + math.cos(a) * d, self.y + math.sin(a) * d
            tx, ty = int(x // T), int(y // T)
            if not g.world.walk_ai(tx, ty) or g.world.tile(tx, ty) in (C.T_DOOR, C.T_DOOR_LOCKED):
                continue
            r0 = g.world.room_px(self.x, self.y)
            r1 = g.world.room_px(x, y)
            if (r0 is None) != (r1 is None) and self.state != 'flee' and not self.psycho:
                continue        # indoor npcs stay indoors, outdoor ones outdoors
            if r1 is not None and r1.get('restricted') and self.faction in ('civil',):
                continue
            return (tx * T + T / 2, ty * T + T / 2)
        return None

    def steer(self, g, gx, gy, direct, dt):
        """unit-ish move vector toward a goal, using A* unless `direct`"""
        if direct:
            dx, dy = gx - self.x, gy - self.y
            d = math.hypot(dx, dy) or 1
            return dx / d, dy / d
        self.path_t -= dt
        if self.path is None or self.path_t <= 0:
            if g.path_budget > 0:
                g.path_budget -= 1
                self.path = g.world.path(self.x, self.y, gx, gy) or []
                self.path_t = 0.7 + random.random() * 0.4
            elif self.path is None:
                return 0, 0
        while self.path:
            px, py = self.path[0]
            if abs(px - self.x) < 12 and abs(py - self.y) < 12:
                self.path.pop(0)
            else:
                break
        if not self.path:
            return 0, 0
        px, py = self.path[0]
        dx, dy = px - self.x, py - self.y
        d = math.hypot(dx, dy) or 1
        return dx / d, dy / d

    def think(self, g):
        # --- civilians & co
        if self.st['flee'] and self.faction != 'ally':
            if self.state != 'flee' and g.violence_near(self.x, self.y, 260):
                self.state = 'flee'
                self.flee_t = 5.0
                self.goal = None
                self.say('civil_flee', 0.5)
            self.bark_cd -= 0.25
            if self.bark_cd <= 0 and self.state == 'calm':
                self.bark_cd = 14 + random.random() * 20
                if g.near_player(self.x, self.y, 220):
                    self.say('hobo' if self.kind == 'hobo' else 'merchant' if self.kind == 'merchant'
                             else ('civil_hope' if g.power_on else 'civil_idle'), 0.6)
            return
        if self.weapon is None and self.faction == 'ally':
            self.state = 'calm'
            self.target = None
            return
        sight = self.sight * g.weather.sight_mult
        best, bd = None, 1e9
        hostile = self.hostile_to_players(g)
        if self.faction != 'ally':
            for p in g.players:
                if p.downed or p.dead:
                    continue
                d = math.hypot(p.x - self.x, p.y - self.y)
                rng = sight if p.cloak <= 0 else 50
                if d > rng or not g.world.los(self.x, self.y, p.x, p.y):
                    continue
                if not hostile:
                    # trespassing check for corp/law: see a player inside a restricted room
                    if self.faction == 'corp' and g.world.restricted_px(p.x, p.y):
                        self.alert(g, (p.x, p.y))
                        self.say('corp', 1.0, True)
                        hostile = True
                    else:
                        continue
                if d < bd:
                    best, bd = p, d
        # npc enemies (faction wars, allies, psychos) - only nearby
        for o in g.active:
            if o is self or o.dead or not g.npc_enemies(self, o):
                continue
            d = math.hypot(o.x - self.x, o.y - self.y)
            if d < min(sight, 340) and d < bd and g.world.los(self.x, self.y, o.x, o.y):
                best, bd = o, d
        if best is not None:
            if self.state != 'combat':
                self.alert_mark = 0.9
                if best.is_player:
                    g.sfx('alert', self.x, self.y, 0.5)
                    self.say('psycho' if self.psycho else 'robot' if self.body == 'robot' else self.faction, 0.5)
                    g.combat_t = 4.0
                    if self.psycho:
                        g.psycho_seen(self)
                    self.alert(g, (best.x, best.y))
            elif best.is_player:
                g.combat_t = 4.0
            self.state = 'combat'
            self.target = best
            self.search_t = 5.0
        elif self.state == 'combat':
            t = self.target
            if t is None or t.dead or getattr(t, 'downed', False) or (t.is_player and t.cloak > 0) \
                    or (t.is_player and not self.hostile_to_players(g)) or (not t.is_player and not g.npc_enemies(self, t)):
                self.target = None
                self.state = 'search' if self.goal else 'calm'
                self.search_t = 3.0
            else:
                self.search_t -= 0.25
                if self.search_t <= 0:
                    self.target = None
                    self.state = 'calm'
                    self.path = None

    def do_attack(self, g, w, d):
        t = self.target
        if t is None or w is None:
            return
        fire = 'feuer' in self.affixes
        rate_mult = 0.7 if 'schnell' in self.affixes else 1.0
        if w['melee']:
            self.atk_cd = max(0.5, 1.15 / w['rate']) * rate_mult
            g.melee_attack(self, self.weapon, self.ang, self.dmg, dtype='fire' if fire else None)
        else:
            g.fire_weapon(self, self.weapon, self.ang, self.dmg, dtype='fire' if fire else None)
            self.burst -= 1
            if self.burst > 0:
                self.windup = 0.11
            else:
                self.atk_cd = (0.9 + random.random() * 0.7) * rate_mult * (1.6 if self.weapon == 'shotgun' else 1)

    # ------------------------------------------------------------------ bosses
    def boss_update(self, g, dt):
        tgt, bd = None, 1e9
        for p in g.players:
            if p.downed:
                continue
            d = math.hypot(p.x - self.x, p.y - self.y)
            if d < bd:
                tgt, bd = p, d
        if tgt is None:
            return
        if not self.aggro:
            if bd < 520 and g.world.los(self.x, self.y, tgt.x, tgt.y) or self.hp < self.maxhp:
                self.aggro = True
                g.boss_intro(self)
            else:
                return
        g.combat_t = 4.0
        self.target = tgt
        dx, dy = tgt.x - self.x, tgt.y - self.y
        d = bd or 1
        frac = self.hp / self.maxhp
        rage = 0.65 if frac < 0.4 else 1.0
        # summons at thresholds
        need = 2 if self.kind == 'krampus' else 3
        if self.b_summons < need and frac < 1 - (self.b_summons + 1) / (need + 1):
            self.b_summons += 1
            g.boss_summon(self, 3 if self.kind == 'krampus' else 4)
        # contact damage
        for p in g.players:
            if not p.downed and math.hypot(p.x - self.x, p.y - self.y) < self.r + p.r + 4 and g.time - getattr(p, 'boss_touch_t', -9.0) > 0.6:
                p.boss_touch_t = g.time
                g.hurt(p, 22, 'blunt', self, (p.x - self.x) * 12, (p.y - self.y) * 12)
        # explosive marks (nikolaus mortar)
        for m in self.b_marks[:]:
            m[2] -= dt
            if m[2] <= 0:
                self.b_marks.remove(m)
                g.explode(m[0], m[1], 85, 34, self, hurt_tiles=True)
        mode = self.b_mode
        self.moving = False
        if mode is None:
            self.ang = math.atan2(dy, dx)
            if d > 150:
                ox, oy = self.x, self.y
                self.x, self.y, _, _ = g.world.move(self.x, self.y, dx / d * self.spd * dt, dy / d * self.spd * dt, self.r * 0.7, True)
                self.moving = True
                self.anim += dt * 6
                g.boss_crush(self)
            self.b_t -= dt
            if self.b_t <= 0:
                if self.kind == 'krampus':
                    opts = ['charge', 'charge', 'volley']
                    if d < 190:
                        opts += ['sweep', 'sweep', 'sweep']
                else:
                    opts = ['spiral', 'mortar', 'laser', 'volley']
                self.b_mode = random.choice(opts)
                self.b_timer = 0.0
                self.b_ang = self.ang
                if self.b_mode in ('charge', 'sweep'):
                    g.sfx('boss_roar', self.x, self.y, 0.8)
        elif mode == 'charge':
            self.b_timer += dt
            if self.b_timer < 0.75:
                self.b_ang = math.atan2(dy, dx)
                self.ang = self.b_ang
            elif self.b_timer < 1.45:
                sp = 640
                self.x, self.y, hx, hy = g.world.move(self.x, self.y, math.cos(self.b_ang) * sp * dt, math.sin(self.b_ang) * sp * dt, self.r * 0.7, True)
                g.boss_crush(self)
                self.anim += dt * 14
                self.moving = True
                for p in g.players:
                    if not p.downed and math.hypot(p.x - self.x, p.y - self.y) < self.r + 22 and g.time - getattr(p, 'boss_touch_t', -9.0) > 0.6:
                        p.boss_touch_t = g.time
                        g.hurt(p, 32, 'blunt', self, math.cos(self.b_ang) * 700, math.sin(self.b_ang) * 700)
                if hx or hy:
                    g.shake(10)
                    g.sfx('boss_stomp', self.x, self.y, 1.0)
                    self.stun = 0.9
                    self.end_mode(1.4 * rage)
            else:
                self.end_mode(1.5 * rage)
        elif mode == 'sweep':
            self.b_timer += dt
            if self.b_timer >= 0.6:
                g.sfx('boss_stomp', self.x, self.y, 1.0)
                g.shake(9)
                g.ring(self.x, self.y, 150, (255, 120, 60))
                for p in g.players:
                    pd = math.hypot(p.x - self.x, p.y - self.y)
                    if not p.downed and pd < 155:
                        g.hurt(p, 28, 'blunt', self, (p.x - self.x) / (pd or 1) * 650, (p.y - self.y) / (pd or 1) * 650)
                self.end_mode(1.3 * rage)
        elif mode == 'volley':
            self.b_timer += dt
            n = int(self.b_timer / 0.5)
            if n != int((self.b_timer - dt) / 0.5) and n <= 3:
                cnt = 14 if self.kind == 'krampus' else 18
                off = n * 0.2
                for i in range(cnt):
                    a = off + i / cnt * TAU
                    g.spawn_bullet(self, self.x, self.y - 10, a, 250, 11, 'fire' if self.kind == 'krampus' else 'energy', self.faction,
                                   color=(255, 120, 50) if self.kind == 'krampus' else (255, 80, 80), life=3.2, r=6)
                g.sfx('enemy_shot', self.x, self.y, 0.8)
            if self.b_timer > 1.8:
                self.end_mode(1.6 * rage)
        elif mode == 'spiral':
            self.b_timer += dt
            self.b_ang += dt * 2.6
            if int(self.b_timer / 0.07) != int((self.b_timer - dt) / 0.07):
                for k in range(3):
                    g.spawn_bullet(self, self.x, self.y - 10, self.b_ang + k * TAU / 3, 240, 10, 'energy', self.faction,
                                   color=(255, 70, 90), life=3.5, r=6)
                g.sfx('turret_shot', self.x, self.y, 0.3)
            if self.b_timer > 3.0:
                self.end_mode(1.6 * rage)
        elif mode == 'mortar':
            self.b_timer += dt
            if self.b_timer > 0.3 and not self.b_marks:
                g.sfx('shoot_rocket', self.x, self.y, 0.8)
                for p in g.players:
                    if p.downed:
                        continue
                    for i in range(3):
                        a = random.random() * TAU
                        rr = random.random() * 110 if i else 0
                        self.b_marks.append([p.x + math.cos(a) * rr, p.y + math.sin(a) * rr, 1.1 + i * 0.25])
                self.end_mode(2.2 * rage)
        elif mode == 'laser':
            self.b_timer += dt
            if self.b_timer < 0.7:
                self.b_ang = math.atan2(dy, dx) - 0.9
            else:
                self.b_ang += dt * 0.9
                if int(self.b_timer / 0.035) != int((self.b_timer - dt) / 0.035):
                    g.spawn_bullet(self, self.x, self.y - 10, self.b_ang, 620, 9, 'energy', self.faction, color=(120, 255, 255), life=1.6, r=5)
                if int(self.b_timer / 0.12) != int((self.b_timer - dt) / 0.12):
                    g.sfx('shoot_rifle', self.x, self.y, 0.3)
            if self.b_timer > 2.7:
                self.end_mode(1.5 * rage)

    def end_mode(self, pause):
        self.b_mode = None
        self.b_t = pause
