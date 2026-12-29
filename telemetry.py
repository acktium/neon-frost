"""NEON FROST - session log ("black box"). Wraps Game methods from outside and writes one JSON line per event to
logs/session_<date>_<time>.jsonl. Everything is wrapped in try/except: logging can never break the game.
Events: start, floor, mission, down, revive, chip, kill, pickup, mod, ability, item, snap (every 10 s), hitch, end."""
import os, json, time, functools

_f = None
_t0 = time.time()
_s = {}          # per-game scratch state


def _open():
    global _f
    if _f is None:
        d = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'logs')
        os.makedirs(d, exist_ok=True)
        _f = open(os.path.join(d, time.strftime('session_%Y%m%d_%H%M%S.jsonl')), 'a', encoding='utf-8', buffering=1)
    return _f


def log(ev, **kw):
    try:
        kw = {'t': round(time.time() - _t0, 1), 'ev': ev, **kw}
        _open().write(json.dumps(kw, ensure_ascii=False, default=str) + '\n')
    except Exception:
        pass


def _who(a):
    if a is None:
        return None
    if getattr(a, 'is_player', False):
        return 'P%d:%s' % (1 + getattr(a, 'idx', 0), getattr(a, 'cls', '?'))
    k = getattr(a, 'kind', type(a).__name__)
    ex = []
    if getattr(a, 'psycho', False):
        ex.append('psycho')
    ex += list(getattr(a, 'affixes', ()) or ())
    return k + ('[' + ','.join(ex) + ']' if ex else '')


def _pl(g):
    out = []
    for p in g.players:
        gun = None
        try:
            gq = p.gun() if callable(getattr(p, 'gun', None)) else getattr(p, 'gun', None)
            gun = gq['key'] if isinstance(gq, dict) else None
        except Exception:
            pass
        out.append({'cls': p.cls, 'hp': int(p.hp), 'max': int(p.maxhp), 'down': bool(p.downed), 'gun': gun,
                    'melee': getattr(p, 'melee', None), 'mods': list(getattr(p, 'mods', ()) or ()),
                    'tile': [int(p.x // 48), int(p.y // 48)]})
    return out


def _safe(fn):
    @functools.wraps(fn)
    def w(*a, **k):
        try:
            return fn(*a, **k)
        except Exception:
            return None
    return w


def attach(Game, Player=None):
    """wrap the Game class once"""
    if getattr(Game, '_telemetry', False):
        return
    Game._telemetry = True
    o_load, o_hurt, o_kill, o_complete = Game.load_floor, Game.hurt, Game.kill, Game.complete
    o_take, o_update, o_abil, o_item = Game.take_pickup, Game.update, Game.use_ability, Game.use_item
    o_draw = Game.draw

    def draw(self, *a, **k):
        w0 = time.perf_counter()
        r = o_draw(self, *a, **k)
        try:
            st = _s.get(id(self))
            if st is not None:
                st['draw_ms'] = (time.perf_counter() - w0) * 1000
        except Exception:
            pass
        return r
    Game.draw = draw

    @_safe
    def floor_summary(g, why):
        st = _s.get(id(g))
        if not st or st.get('closed'):
            return
        st['closed'] = True
        log('floor_end', floor=st['floor'], why=why, secs=round(g.time, 1), dmg_taken=st['dmg'], dmg_by=st['by'], downs=st['downs'],
            kills=st['kills'], chips=getattr(g, 'continues', None), credits=getattr(g, 'credits', None), players=_pl(g))

    def load_floor(self, n):
        floor_summary(self, 'next')
        r = o_load(self, n)
        try:
            _s[id(self)] = {'floor': self.floor, 'dmg': [0] * len(self.players), 'by': {}, 'downs': 0, 'kills': 0, 'snap': 0.0,
                            'down': [False] * len(self.players), 'last': [None] * len(self.players), 'chips': getattr(self, 'continues', 0),
                            'wall': time.time(), 'closed': False}
            log('floor', floor=self.floor, district=self.district, missions=[m.get('type') for m in self.missions],
                weather=getattr(self.weather, 'state', None), npcs=len(self.npcs), players=_pl(self))
        except Exception:
            pass
        return r

    def hurt(self, t, dmg, dtype, src=None, *a, **k):
        hp0 = getattr(t, 'hp', 0)
        r = o_hurt(self, t, dmg, dtype, src, *a, **k)
        try:
            if getattr(t, 'is_player', False):
                st = _s.get(id(self))
                lost = hp0 - getattr(t, 'hp', 0)
                if st and lost > 0:
                    i = self.players.index(t)
                    st['dmg'][i] = round(st['dmg'][i] + lost, 1)
                    key = '%s/%s' % (_who(src) or 'welt', dtype)
                    st['by'][key] = round(st['by'].get(key, 0) + lost, 1)
                    st['last'][i] = key
        except Exception:
            pass
        return r

    def kill(self, n, src, *a, **k):
        try:
            st = _s.get(id(self))
            if st:
                st['kills'] += 1
            if getattr(n, 'boss', False) or getattr(n, 'psycho', False) or getattr(n, 'affixes', None):
                log('kill', what=_who(n), by=_who(src), floor=self.floor, at=round(self.time, 1))
        except Exception:
            pass
        return o_kill(self, n, src, *a, **k)

    def complete(self, m):
        try:
            if not m.get('done'):
                log('mission', type=m.get('type'), title=m.get('title'), floor=self.floor, at=round(self.time, 1))
        except Exception:
            pass
        return o_complete(self, m)

    def take_pickup(self, p, pk):
        try:
            k = pk.get('kind')
            if k not in ('credits', 'ammo'):
                log('pickup', who=_who(p), kind=k, mod=pk.get('mod'), price=pk.get('price'), floor=self.floor)
        except Exception:
            pass
        return o_take(self, p, pk)

    def use_ability(self, p):
        used = o_abil(self, p)
        try:
            # Blockierte Faehigkeiten (keine Wirkung) sind kein Verbrauch.
            st = _s.get(id(self))
            if used and st is not None:
                st['abil'] = st.get('abil', 0) + 1
        except Exception:
            pass
        return used

    def use_item(self, p, key):
        used = o_item(self, p, key)
        try:
            # Blockierte Items (volles Leben, Buff laeuft) sind kein Verbrauch.
            log('item', who=_who(p), item=key, used=bool(used),
                floor=self.floor, at=round(self.time, 1))
        except Exception:
            pass
        return used

    def update(self, dt):
        w0 = time.perf_counter()
        r = o_update(self, dt)
        try:
            st = _s.get(id(self))
            if st:
                ms = (time.perf_counter() - w0) * 1000
                now = time.time()
                gap = (now - st['wall']) * 1000
                st['wall'] = now
                st['gmax'] = max(st.get('gmax', 0), gap)
                st['n'] = st.get('n', 0) + 1
                if gap > 120 and self.time > 2:
                    foc = None
                    try:
                        import pygame
                        foc = bool(pygame.key.get_focused())
                    except Exception:
                        pass
                    log('hitch', ms=int(gap), update_ms=int(ms), draw_ms=int(st.get('draw_ms', 0)), focus=foc, music=getattr(self, 'music_cur', None),
                        floor=self.floor, at=round(self.time, 1))
                for i, p in enumerate(self.players):
                    if p.downed and not st['down'][i]:
                        st['downs'] += 1
                        log('down', who=_who(p), by=st['last'][i], floor=self.floor, at=round(self.time, 1), tile=[int(p.x // 48), int(p.y // 48)],
                            boss=bool(self.boss is not None and not getattr(self.boss, 'dead', True)))
                    elif st['down'][i] and not p.downed:
                        log('revive', who=_who(p), floor=self.floor, at=round(self.time, 1))
                    st['down'][i] = p.downed
                c = getattr(self, 'continues', 0)
                if c < st['chips']:
                    log('chip', left=c, floor=self.floor, at=round(self.time, 1))
                st['chips'] = c
                if self.time - st['snap'] >= 10.0:
                    st['snap'] = self.time
                    host = sum(1 for n in self.npcs if getattr(n, 'state', '') == 'combat' and not getattr(n, 'dead', False))
                    log('snap', floor=self.floor, at=round(self.time, 1), players=_pl(self), fighting=host, npcs=len(self.npcs),
                        weather=getattr(self.weather, 'state', None), split=bool(getattr(self, 'split', False)), alarm=round(getattr(self, 'alarm', 0), 1),
                        wanted=round(getattr(self, 'wanted', 0), 1), stars=getattr(self, 'wanted_stars', 0), credits=getattr(self, 'credits', None), abil=st.get('abil', 0),
                        fps=round(st['n'] / 10.0, 1), worst_ms=int(st.get('gmax', 0)), missions=[bool(m.get('done')) for m in self.missions])
                    st['n'] = 0; st['gmax'] = 0
                if r in ('level_done', 'victory', 'gameover'):
                    floor_summary(self, r)
        except Exception:
            pass
        return r

    Game.load_floor, Game.hurt, Game.kill, Game.complete = load_floor, hurt, kill, complete
    Game.take_pickup, Game.update, Game.use_ability, Game.use_item = take_pickup, update, use_ability, use_item
    if Player is not None:
        try:
            o_mod = Player.add_mod

            def add_mod(self, g, mod):
                r = o_mod(self, g, mod)
                if r is not False:      # Doppel/Unbekannt wird nicht geloggt
                    log('mod', who=_who(self), mod=mod, floor=getattr(g, 'floor', None))
                return r
            Player.add_mod = add_mod
        except Exception:
            pass
    log('start', when=time.strftime('%Y-%m-%d %H:%M:%S'))
