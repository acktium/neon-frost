"""NEON FROST - persistent profile (profile.json) and savegame (savegame.json), both next to the game.
(This module must NOT be called profile.py: the portable package finds the stdlib profiler of that name first.)

Nothing in here may ever break the game: every public function swallows its own errors.
  * files: atomic writes (temp file + os.replace); a corrupt file is renamed to *.bad and a fresh one starts.
  * attach(Game, Player, NPC) wraps a few methods from outside (like telemetry.py) to count what happens in a run.
  * run statistics live on the game as game.run_stats (plain dict, part of the savegame); lifetime totals in the profile.
  * new_game() / continue_game() create the Game, save_run() writes the savegame (called automatically on the first
    frame of every new floor from floor 2 on = right after the campfire), end_run() books a win / loss and deletes it.
  * Heiligabend-Modus (game.heat = 0..HEAT_MAX): enemies get +15 % health per level - ONE multiplier, applied in the
    NPC.__init__ wrapper below. Unlocked level by level with every win. Purely optional (select screen)."""
import os
import json
import time
import math
import copy
import functools

ROOT = os.path.dirname(os.path.abspath(__file__))
PROFILE_PATH = os.path.join(ROOT, 'profile.json')
SAVE_PATH = os.path.join(ROOT, 'savegame.json')
VERSION = 1
HEAT_MAX = 5
HEAT_HP = 0.15            # enemy health per level of the Heiligabend-Modus
PX_PER_M = 32.0           # distance walked: 48 px tile = 1.5 m

_profile = None
_pending_heat = 0         # heat for a Game that is being constructed right now (floor 1 is built inside Game.__init__)
_info_cache = [None, None]

NUM = ('kills', 'psychos', 'downs', 'revives', 'chips_used', 'credits_earned', 'credits_spent', 'implants',
       'distance', 'secrets', 'missions', 'floors', 'dmg_dealt', 'dmg_taken', 'time')
MAPS = ('bosses', 'weapon_kills')


# ------------------------------------------------------------------ files
def _read(path):
    """dict from a JSON file; None if missing; a broken file is moved aside as *.bad"""
    try:
        if not os.path.exists(path):
            return None
        with open(path, 'r', encoding='utf-8') as fh:
            d = json.load(fh)
        if not isinstance(d, dict):
            raise ValueError('not a dict')
        return d
    except Exception:
        try:
            os.replace(path, path + '.bad')
        except Exception:
            pass
        return None


def _write(path, d):
    tmp = path + '.tmp'
    try:
        with open(tmp, 'w', encoding='utf-8') as fh:
            json.dump(d, fh, ensure_ascii=False, indent=1)
            fh.flush()
            try:
                os.fsync(fh.fileno())
            except Exception:
                pass
        os.replace(tmp, path)
        return True
    except Exception:
        try:
            os.remove(tmp)
        except Exception:
            pass
        return False


# ------------------------------------------------------------------ profile
def _fresh():
    d = {'version': VERSION, 'runs_started': 0, 'wins': 0, 'losses': 0, 'best_time': None, 'deepest_floor': 0,
         'wins_by_class': {}, 'wins_by_pair': {}, 'wins_by_heat': {}, 'records': {}, 'opts': {'heat': 0, 'gold': True},
         'last_runs': []}
    for k in NUM:
        d[k] = 0
    for k in MAPS:
        d[k] = {}
    return d


def get():
    """the profile dict (loaded once; always complete and of the right shape)"""
    global _profile
    if _profile is None:
        base = _fresh()
        try:
            d = _read(PROFILE_PATH) or {}
            for k, v in base.items():
                w = d.get(k, v)
                if v is None:
                    base[k] = w if isinstance(w, (int, float)) and not isinstance(w, bool) else None
                elif isinstance(v, dict):
                    base[k] = dict(v, **w) if isinstance(w, dict) else v
                elif isinstance(v, list):
                    base[k] = w if isinstance(w, list) else v
                elif isinstance(w, (int, float)) and not isinstance(w, bool):
                    base[k] = w
        except Exception:
            base = _fresh()
        _profile = base
    return _profile


def reload():
    """forget the cached profile / savegame info (tests, or after changing the paths)"""
    global _profile
    _profile = None
    _info_cache[0] = _info_cache[1] = None


def save_profile():
    try:
        return _write(PROFILE_PATH, get())
    except Exception:
        return False


def wins():
    try:
        return int(get().get('wins', 0))
    except Exception:
        return 0


def class_wins(cls):
    try:
        return int(get()['wins_by_class'].get(cls, 0))
    except Exception:
        return 0


def heat_unlocked():
    return max(0, min(HEAT_MAX, wins()))


def get_opt(key, default=None):
    try:
        v = get()['opts'].get(key, default)
        if key == 'heat':
            v = max(0, min(heat_unlocked(), int(v or 0)))
        return v
    except Exception:
        return default


def set_opt(key, value):
    try:
        get()['opts'][key] = value
        save_profile()
    except Exception:
        pass


def fmt_time(sec):
    try:
        s = int(sec)
    except Exception:
        return '-'
    if s >= 3600:
        return '%d:%02d:%02d' % (s // 3600, s // 60 % 60, s % 60)
    return '%d:%02d' % (s // 60, s % 60)


def _num(n):
    try:
        return '{:,}'.format(int(round(n))).replace(',', '.')
    except Exception:
        return str(n)


def _wname(key):
    try:
        import data
        return data.WEAPONS[key]['name']
    except Exception:
        return str(key)


def _cname(cls):
    try:
        import data
        return data.CLASSES[cls]['name']
    except Exception:
        return str(cls)


def _bname(kind):
    try:
        import data
        return data.NPCS[kind]['name']
    except Exception:
        return str(kind)


def favourite(stats):
    """(weapon key, kills) with the most kills, or None"""
    try:
        wk = stats.get('weapon_kills') or {}
        if not wk:
            return None
        k = max(wk, key=lambda q: wk[q])
        return k, int(wk[k])
    except Exception:
        return None


# ------------------------------------------------------------------ run statistics
def new_run_stats():
    d = {k: 0 for k in NUM}
    for k in MAPS:
        d[k] = {}
    return d


def _stats(g):
    rs = getattr(g, 'run_stats', None)
    if not isinstance(rs, dict):
        rs = g.run_stats = new_run_stats()
    return rs


def _sync(g):
    """the three counters the game keeps itself"""
    rs = _stats(g)
    rs['kills'] = int(getattr(g, 'total_kills', 0))
    rs['credits_earned'] = int(getattr(g, 'total_credits', 0))
    rs['time'] = round(float(getattr(g, 'total_time', 0.0)), 1)
    return rs


def clean_stats(rs):
    """run statistics from a savegame: complete, numbers only"""
    out = new_run_stats()
    if isinstance(rs, dict):
        for k in NUM:
            v = rs.get(k, 0)
            out[k] = v if isinstance(v, (int, float)) and not isinstance(v, bool) else 0
        for k in MAPS:
            v = rs.get(k)
            if isinstance(v, dict):
                out[k] = {str(a): int(b) for a, b in v.items() if isinstance(b, (int, float))}
    return out


def commit(g):
    """add what happened since the last commit to the lifetime totals and write the profile"""
    try:
        rs = _sync(g)
        base = getattr(g, '_prof_base', None)
        if not isinstance(base, dict):
            base = new_run_stats()
        p = get()
        for k in NUM:
            d = rs.get(k, 0) - base.get(k, 0)
            if d > 0:
                p[k] = round(p.get(k, 0) + d, 1) if isinstance(d, float) else p.get(k, 0) + d
        for k in MAPS:
            for a, b in (rs.get(k) or {}).items():
                d = b - (base.get(k) or {}).get(a, 0)
                if d > 0:
                    p[k][a] = p[k].get(a, 0) + d
        if not hasattr(g, '_prof_deep0'):
            g._prof_deep0 = int(p.get('deepest_floor', 0))      # deepest floor before this session of the run
        p['deepest_floor'] = max(int(p.get('deepest_floor', 0)), int(getattr(g, 'floor', 0)))
        g._prof_base = copy.deepcopy(rs)
        save_profile()
    except Exception:
        pass


# ------------------------------------------------------------------ savegame
def has_save():
    return save_info() is not None


def load_save():
    """the saved run state (dict) or None"""
    try:
        d = _read(SAVE_PATH)
        if not d:
            return None
        st = d.get('state')
        if not isinstance(st, dict) or not isinstance(st.get('players'), list) or not st['players']:
            raise ValueError('savegame incomplete')
        import data
        import const
        st['floor'] = max(1, min(int(const.TOTAL_FLOORS), int(st.get('floor', 1))))
        for q in st['players']:
            if q.get('cls') not in data.CLASSES or q.get('brother') not in data.BROTHERS:
                raise ValueError('savegame names an unknown class')
        return st
    except Exception:
        try:
            if os.path.exists(SAVE_PATH):
                os.replace(SAVE_PATH, SAVE_PATH + '.bad')
        except Exception:
            pass
        return None


def save_info():
    """{'floor', 'names', 'classes', 'time', 'label'} of the savegame for the title screen, or None"""
    try:
        if not os.path.exists(SAVE_PATH):
            _info_cache[0] = _info_cache[1] = None
            return None
        mt = os.path.getmtime(SAVE_PATH)
        if _info_cache[0] == mt and _info_cache[1] is not None:
            return _info_cache[1]
        st = load_save()
        if st is None:
            return None
        import data
        names = [data.BROTHERS[q['brother']]['name'] for q in st['players']]
        info = {'floor': st['floor'], 'names': names, 'classes': [q['cls'] for q in st['players']],
                'time': float(st.get('total_time', 0.0)), 'heat': int(st.get('heat', 0) or 0), 'players': st['players']}
        info['label'] = 'Ebene %d, %s, %s' % (info['floor'], ' + '.join(names), fmt_time(info['time']))
        _info_cache[0], _info_cache[1] = mt, info
        return info
    except Exception:
        return None


def delete_save():
    try:
        if os.path.exists(SAVE_PATH):
            os.remove(SAVE_PATH)
    except Exception:
        pass
    _info_cache[0] = _info_cache[1] = None


def save_run(g):
    """write the savegame for the floor the game is on right now; returns True if it is on disk"""
    try:
        _sync(g)
        st = g.export_state()
        ok = _write(SAVE_PATH, {'version': VERSION, 'saved_at': time.strftime('%Y-%m-%d %H:%M:%S'), 'state': st})
        _info_cache[0] = _info_cache[1] = None
        if ok:
            g._saved_floor = g.floor
        commit(g)
        return ok
    except Exception:
        return False


# ------------------------------------------------------------------ run life cycle
def _hooks(g):
    try:
        if _gold_trail not in g.update_hooks:
            g.update_hooks.append(_gold_trail)
    except Exception:
        pass


def new_game(Game, cfg, mgr, heat=None):
    """start a fresh run (deletes a savegame: the caller has asked the players before)"""
    global _pending_heat
    h = get_opt('heat', 0) if heat is None else heat
    try:
        h = max(0, min(HEAT_MAX, int(h or 0)))
    except Exception:
        h = 0
    _pending_heat = h
    try:
        g = Game(cfg, mgr)
    finally:
        _pending_heat = 0
    try:
        g.heat = h
        g.run_stats = new_run_stats()
        g._prof_base = new_run_stats()
        g._saved_floor = None
        g._prof_run = True
        delete_save()
        get()['runs_started'] = int(get().get('runs_started', 0)) + 1
        save_profile()
        _hooks(g)
    except Exception:
        pass
    return g


def continue_game(Game, mgr, devices):
    """re-create the saved run on its floor (fresh layout); devices = one input device per saved player.
    Returns the Game or None if there is no usable savegame."""
    global _pending_heat
    st = load_save()
    if st is None:
        return None
    try:
        devs = list(devices or [])
        cfg = []
        for i, q in enumerate(st['players']):
            cfg.append({'dev': devs[i] if i < len(devs) else q.get('dev', 'kb'), 'brother': q['brother'], 'cls': q['cls']})
        try:
            h = max(0, min(HEAT_MAX, int(st.get('heat', 0) or 0)))
        except Exception:
            h = 0
        _pending_heat = h
        try:
            g = Game(cfg, mgr)
            g.heat = h
            g.restore_state(st)
        finally:
            _pending_heat = 0
        g.heat = h
        g.run_stats = clean_stats(st.get('run_stats'))
        _sync(g)
        g._prof_base = copy.deepcopy(g.run_stats)
        g._saved_floor = g.floor
        g._prof_run = True
        _hooks(g)
        return g
    except Exception as e:
        print('continue failed: %r' % (e,))
        return None


def quit_run(g):
    """leaving through the pause menu: book the lifetime totals, keep the last campfire save. Returns a note for the title."""
    try:
        commit(g)
        info = save_info()
        if info:
            return 'Stand von Ebene %d bleibt gespeichert' % info['floor']
        return 'Kein Spielstand - gespeichert wird an jedem Lagerfeuer'
    except Exception:
        return None


def summary(g, result=None, rec=None):
    """rows for the end-of-run screens: [(label, value, is_record)]"""
    rec = rec or {}
    rows = []
    try:
        import const
        rs = _sync(g)
        rows.append(('Ebene', '%d / %d' % (g.floor, const.TOTAL_FLOORS), bool(rec.get('floor'))))
        rows.append(('Zeit', fmt_time(rs['time']), bool(rec.get('time'))))
        rows.append(('Ausgeschaltet', _num(rs['kills']), bool(rec.get('kills'))))
        rows.append(('Credits verdient', _num(rs['credits_earned']), bool(rec.get('credits'))))
        rows.append(('Am Boden / aufgeholfen', '%d / %d' % (rs['downs'], rs['revives']), bool(rec.get('downs'))))
        fav = favourite(rs)
        if fav:
            rows.append(('Lieblingswaffe', '%s (%d)' % (_wname(fav[0]), fav[1]), False))
        if getattr(g, 'heat', 0):
            rows.append(('Heiligabend-Modus', '+%d' % g.heat, bool(rec.get('heat'))))
    except Exception:
        pass
    return rows


def end_run(g, result):
    """book a finished run ('victory' / 'gameover'), delete the savegame.
    Returns {'rows': [(label, value, record)], 'profile': str, 'unlocks': [str]} for the end screen."""
    out = {'rows': [], 'profile': '', 'unlocks': []}
    try:
        if getattr(g, '_prof_ended', False):
            return getattr(g, '_prof_summary', out)
        g._prof_ended = True
        rs = _sync(g)
        p = get()
        r = p['records']
        rec = {}
        won = result == 'victory'
        first = int(p.get('wins', 0)) + int(p.get('losses', 0)) > 0       # no 'record' flags on the very first run
        if g.floor > int(getattr(g, '_prof_deep0', p.get('deepest_floor', 0))) and first and not won:
            rec['floor'] = True
        for key, val in (('kills', rs['kills']), ('credits', rs['credits_earned'])):
            if val > r.get(key, 0):
                rec[key] = first and val > 0
                r[key] = val
        heat = int(getattr(g, 'heat', 0) or 0)
        before_heat = heat_unlocked()
        if won:
            if p.get('best_time') is None or rs['time'] < p['best_time']:
                rec['time'] = int(p.get('wins', 0)) > 0
                p['best_time'] = rs['time']
            if 'downs_win' not in r or rs['downs'] < r['downs_win']:
                rec['downs'] = 'downs_win' in r
                r['downs_win'] = rs['downs']
            p['wins'] = int(p.get('wins', 0)) + 1
            cl = [q.cls for q in g.players]
            for c in set(cl):
                p['wins_by_class'][c] = p['wins_by_class'].get(c, 0) + 1
            if len(cl) > 1:
                pair = '+'.join(sorted(cl))
                p['wins_by_pair'][pair] = p['wins_by_pair'].get(pair, 0) + 1
            hk = str(heat)
            if heat and p['wins_by_heat'].get(hk, 0) == 0:
                rec['heat'] = True
            p['wins_by_heat'][hk] = p['wins_by_heat'].get(hk, 0) + 1
        else:
            p['losses'] = int(p.get('losses', 0)) + 1
        p['last_runs'] = (p.get('last_runs') or [])[-9:] + [{
            'when': time.strftime('%Y-%m-%d %H:%M'), 'won': won, 'floor': g.floor, 'time': rs['time'], 'kills': rs['kills'],
            'classes': [q.cls for q in g.players], 'heat': heat}]
        out['rows'] = summary(g, result, rec)
        commit(g)                       # also writes the profile
        try:
            if getattr(g, 'stadtleben', None) is not None:
                g.stadtleben.finish_run(won)
        except Exception:
            pass
        delete_save()
        if won:
            if p['wins'] == 1:
                out['unlocks'].append('Freigeschaltet: Sieg-Stern und Goldspur für die Brüder')
            if heat_unlocked() > before_heat:
                out['unlocks'].append('Freigeschaltet: Heiligabend-Modus +%d (Auswahl-Bildschirm)' % heat_unlocked())
        bt = p.get('best_time')
        out['profile'] = 'Siege %d   ·   Läufe %d   ·   Bestzeit %s' % (p['wins'], max(p['runs_started'], p['wins'] + p['losses']),
                                                                         fmt_time(bt) if bt is not None else '-')
        g._prof_summary = out
    except Exception as e:
        print('profile end_run failed: %r' % (e,))
    return out


def pages():
    """the statistics page: [(title, [(label, value)])] - two columns"""
    p = get()
    left, right = [], []
    try:
        bt = p.get('best_time')
        ended = p['wins'] + p['losses']
        left.append(('Läufe gestartet', _num(max(p['runs_started'], ended))))
        left.append(('Geschafft', _num(p['wins'])))
        left.append(('Erloschen', _num(p['losses'])))
        left.append(('Bestzeit (Sieg)', fmt_time(bt) if bt is not None else '-'))
        left.append(('Tiefste Ebene', '%d' % p['deepest_floor'] if p['deepest_floor'] else '-'))
        left.append(('Spielzeit', fmt_time(p['time'])))
        left.append(('Ebenen geschafft', _num(p['floors'])))
        left.append(('Aufträge erledigt', _num(p['missions'])))
        cw = sorted(p['wins_by_class'].items(), key=lambda q: -q[1])
        left.append(('Siege je Klasse', ', '.join('%s %d' % (_cname(c), n) for c, n in cw[:3]) if cw else '-'))
        if len(cw) > 3:
            left.append(('', ', '.join('%s %d' % (_cname(c), n) for c, n in cw[3:7])))
        pw = sorted(p['wins_by_pair'].items(), key=lambda q: -q[1])
        if pw:
            a = pw[0][0].split('+')
            left.append(('Bestes Duo', '%s (%d)' % (' + '.join(_cname(c) for c in a), pw[0][1])))
        hw = [int(k) for k, v in p['wins_by_heat'].items() if v and str(k).isdigit() and int(k) > 0]
        if heat_unlocked():
            left.append(('Heiligabend-Modus', ('geschafft bis +%d' % max(hw)) if hw else 'frei bis +%d' % heat_unlocked()))
        right.append(('Ausgeschaltet', _num(p['kills'])))
        bs = p['bosses']
        right.append(('Bosse besiegt', ', '.join('%s %d' % (_bname(k), n) for k, n in sorted(bs.items())) if bs else '-'))
        right.append(('Cyberpsychos', _num(p['psychos'])))
        right.append(('Am Boden', _num(p['downs'])))
        right.append(('Bruder aufgeholfen', _num(p['revives'])))
        right.append(('Klon-Chips verbraucht', _num(p['chips_used'])))
        right.append(('Credits verdient', _num(p['credits_earned'])))
        right.append(('Credits ausgegeben', _num(p['credits_spent'])))
        fav = favourite(p)
        right.append(('Lieblingswaffe', '%s (%d)' % (_wname(fav[0]), fav[1]) if fav else '-'))
        right.append(('Implantate', _num(p['implants'])))
        right.append(('Gelaufen', ('%.1f km' % (p['distance'] / PX_PER_M / 1000.0)).replace('.', ',')))
        right.append(('Geheimräume', _num(p['secrets'])))
        right.append(('Schaden ausgeteilt', _num(p['dmg_dealt'])))
    except Exception:
        pass
    return [('LÄUFE', left), ('KAMPF', right)]


# ------------------------------------------------------------------ cosmetic: golden trail after the first win
def _gold_trail(g, dt):
    if not get_opt('gold', True) or wins() < 1:
        return
    t = getattr(g, '_gold_t', 0.0) - dt
    if t > 0:
        g._gold_t = t
        return
    g._gold_t = 0.22
    for p in g.players:
        if getattr(p, 'moving', False) and not p.downed and getattr(p, 'cloak', 0) <= 0:
            g.puff(p.x, p.y - 4, (255, 205, 90), 1, glow=True, up=True, speed=18, life=0.55, size=2)


# ------------------------------------------------------------------ wrappers
def attach(Game, Player=None, NPC=None):
    """wrap the classes once; counts only for games created through new_game() / continue_game()"""
    if getattr(Game, '_profile', False):
        return
    Game._profile = True
    o_load, o_hurt, o_kill, o_complete, o_update = Game.load_floor, Game.hurt, Game.kill, Game.complete, Game.update

    def load_floor(self, n):
        r = o_load(self, n)
        try:
            self._prof_st = {'down': [bool(p.downed) for p in self.players], 'chips': getattr(self, 'continues', 0),
                             'credits': getattr(self, 'credits', 0), 'pos': [(p.x, p.y) for p in self.players], 'secret': False}
        except Exception:
            pass
        return r

    def hurt(self, t, dmg, dtype, src=None, *a, **k):
        if not getattr(self, '_prof_run', False):
            return o_hurt(self, t, dmg, dtype, src, *a, **k)
        hp0 = getattr(t, 'hp', 0)
        r = o_hurt(self, t, dmg, dtype, src, *a, **k)
        try:
            lost = hp0 - getattr(t, 'hp', 0)
            if lost > 0:
                if getattr(t, 'is_player', False):
                    rs = _stats(self)
                    rs['dmg_taken'] = round(rs['dmg_taken'] + lost, 1)
                elif getattr(src, 'is_player', False) and hasattr(t, 'kind'):
                    rs = _stats(self)
                    rs['dmg_dealt'] = round(rs['dmg_dealt'] + min(lost, hp0), 1)
        except Exception:
            pass
        return r

    def kill(self, n, src, *a, **k):
        try:
            if getattr(self, '_prof_run', False) and not getattr(n, 'dead', False):
                rs = _stats(self)
                if getattr(n, 'boss', False):
                    kd = str(getattr(n, 'kind', 'boss'))
                    rs['bosses'][kd] = rs['bosses'].get(kd, 0) + 1
                if getattr(n, 'psycho', False):
                    rs['psychos'] += 1
                if getattr(src, 'is_player', False) and (getattr(n, 'faction', '') != 'civil' or getattr(n, 'psycho', False)):
                    melee = bool(a[0]) if a else bool(k.get('melee', False))
                    gun = src.gun
                    key = src.melee if (melee or not gun) else gun['key']
                    rs['weapon_kills'][key] = rs['weapon_kills'].get(key, 0) + 1
        except Exception:
            pass
        return o_kill(self, n, src, *a, **k)

    def complete(self, m):
        try:
            if getattr(self, '_prof_run', False) and not m.get('done'):
                _stats(self)['missions'] += 1
        except Exception:
            pass
        return o_complete(self, m)

    def update(self, dt):
        r = o_update(self, dt)
        if not getattr(self, '_prof_run', False):
            return r
        try:
            st = getattr(self, '_prof_st', None)
            rs = _stats(self)
            pl = self.players
            if st is None or len(st['down']) != len(pl):
                st = self._prof_st = {'down': [bool(p.downed) for p in pl], 'chips': getattr(self, 'continues', 0),
                                      'credits': getattr(self, 'credits', 0), 'pos': [(p.x, p.y) for p in pl], 'secret': False}
            chips = getattr(self, 'continues', 0)
            chip_used = chips < st['chips']
            if chip_used:
                rs['chips_used'] += st['chips'] - chips
            st['chips'] = chips
            for i, p in enumerate(pl):
                d = bool(p.downed)
                if d and not st['down'][i]:
                    rs['downs'] += 1
                elif st['down'][i] and not d and not chip_used:
                    rs['revives'] += 1
                st['down'][i] = d
                ox, oy = st['pos'][i]
                step = math.hypot(p.x - ox, p.y - oy)
                if 0.01 < step < 60.0 and not d:
                    rs['distance'] = round(rs['distance'] + step, 1)
                st['pos'][i] = (p.x, p.y)
            cr = getattr(self, 'credits', 0)
            if cr < st['credits']:
                rs['credits_spent'] += st['credits'] - cr
            st['credits'] = cr
            if getattr(self, 'secret_found', False) and not st['secret']:
                st['secret'] = True
                rs['secrets'] += 1
            if r in ('level_done', 'victory'):
                rs['floors'] += 1
            elif r is None and self.floor != getattr(self, '_saved_floor', None) and (self.floor >= 2 or getattr(self, '_saved_floor', None)):
                # first frame of a new floor (after the campfire, or after a set-back): the run is saved here
                if save_run(self):
                    self.toast('Spielstand gespeichert - Ebene %d' % self.floor, (160, 255, 190))
                else:
                    self._saved_floor = self.floor          # disk problem: do not retry every frame
        except Exception:
            pass
        return r

    Game.load_floor, Game.hurt, Game.kill, Game.complete, Game.update = load_floor, hurt, kill, complete, update

    if Player is not None:
        try:
            o_mod = Player.add_mod

            @functools.wraps(o_mod)
            def add_mod(self, g, mod):
                try:
                    if getattr(g, '_prof_run', False):
                        _stats(g)['implants'] += 1
                except Exception:
                    pass
                return o_mod(self, g, mod)
            Player.add_mod = add_mod
        except Exception:
            pass
    if NPC is not None:
        try:
            o_init = NPC.__init__
            import actors as _act
            _COMBAT = tuple(getattr(_act, 'COMBAT_KINDS', ()))

            @functools.wraps(o_init)
            def npc_init(self, g, spec, *a, **k):
                o_init(self, g, spec, *a, **k)
                try:
                    h = getattr(g, 'heat', None)
                    if h is None:
                        h = _pending_heat
                    if h and (getattr(self, 'boss', False) or getattr(self, 'kind', None) in _COMBAT):
                        self.maxhp *= 1.0 + HEAT_HP * h
                        self.hp = self.maxhp
                except Exception:
                    pass
            NPC.__init__ = npc_init
        except Exception:
            pass
