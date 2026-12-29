"""NEON FROST - the game: level setup, combat, missions, weather, rendering of the world."""
import os
import math
import random
import pygame
import const as C
import data as D
import gfx
import fx as _fx
import levelgen
import tilt as _tilt
import stadtform as _stadtform
import music
from world import (World, NONBLOCK_PROPS, SOLID, T, rect_closest, rect_dist,
                   segment_ellipse_hit, segment_rect_hit, sector_hits_circle,
                   sector_hits_rect)
from actors import (Player, NPC, COMBAT_KINDS, ang_diff, facing_of,
                    BOSS_ATTACKS, BOSS_RAGE_DMG, BOSS_RAGE_FRAC,
                    boss_summon_plan, boss_summon_threshold,
                    gun_state, make_gun, normalize_gun)

try:
    import audio
except Exception as _e:  # pragma: no cover
    print('audio missing:', _e)
    audio = None

TAU = math.tau
W, H = C.W, C.H
PROP_HP = {'crate': 22, 'barrel': 8, 'fire_barrel': 60, 'vending': 90, 'atm': 90, 'terminal': 50, 'server': 70, 'generator': 130,
           'turret': 85, 'camera': 12, 'table': 40, 'chair': 15, 'bed': 50, 'sofa': 50, 'shelf': 50, 'plant': 10, 'bar_counter': 90,
           'lab_tank': 45, 'desk': 45, 'locker': 60, 'car': 170, 'dumpster': 160, 'bench': 50, 'hydrant': 80, 'snowman': 8,
           'streetlamp': D.BAL['lamp_hp'], 'neon_sign': D.BAL['neon_hp'], 'mainframe': 1e9, 'safe': 1e9, 'xmas_tree': 1e9, 'elevator': 1e9, 'gift': 1e9,
           'cell_door': 60, 'pedestal': 1e9}
BULLET_STOP = frozenset(('crate', 'barrel', 'vending', 'atm', 'server', 'mainframe', 'generator', 'turret', 'locker', 'shelf', 'car',
                         'dumpster', 'lab_tank', 'safe', 'snowman', 'terminal', 'fire_barrel', 'bar_counter',
                         'hydrant', 'camera', 'cell_door', 'xmas_tree', 'streetlamp', 'neon_sign'))
# Exact ground footprints: (width, depth, centre offset from prop y).
# Sprites are tall; only the part that really stands on the floor blocks.
# Thin props therefore block their pole/trunk, not a whole 48px tile, and
# formerly walk-through props (lamp, hydrant, chair, plant, camera, sign,
# cell barrier) finally have a body.  Elevator/gift stay flat/soft.
PROP_FOOTPRINT = {
    'crate': (34, 26, 4), 'barrel': (28, 24, 4), 'fire_barrel': (28, 24, 4),
    'streetlamp': (10, 10, 10), 'neon_sign': (36, 12, 8), 'vending': (38, 24, 6),
    'atm': (34, 22, 6), 'terminal': (34, 22, 6), 'mainframe': (84, 34, 4),
    'server': (38, 24, 6), 'safe': (38, 26, 5), 'generator': (60, 32, 4),
    'turret': (34, 26, 5), 'camera': (10, 10, 10), 'table': (42, 28, 2),
    'chair': (20, 18, 4), 'bed': (42, 54, 0), 'sofa': (54, 28, 3),
    'shelf': (38, 24, 6), 'plant': (20, 18, 7), 'bar_counter': (46, 26, 5),
    'lab_tank': (34, 28, 5), 'desk': (46, 28, 3), 'locker': (34, 24, 6),
    'car': (92, 38, 2), 'dumpster': (54, 32, 4), 'bench': (46, 20, 3),
    'hydrant': (16, 16, 7), 'xmas_tree': (24, 20, 10), 'snowman': (30, 24, 6),
    'cell_door': (42, 16, 4), 'pedestal': (30, 20, 4),
}
PROP_LIGHT = {  # dx, dy, radius, color, intensity
    'streetlamp': (0, -10, 250, (255, 205, 150), 0.95), 'neon_sign': (0, -6, 190, None, 0.95), 'fire_barrel': (0, -10, 210, (255, 150, 60), 1.1),
    'vending': (0, 0, 130, (120, 220, 255), 0.7), 'atm': (0, 0, 100, (120, 255, 160), 0.5), 'terminal': (0, 0, 110, (90, 255, 200), 0.55),
    'mainframe': (0, 0, 170, (110, 160, 255), 0.7), 'server': (0, 0, 80, (90, 140, 255), 0.35), 'xmas_tree': (0, -20, 250, (255, 190, 110), 1.2),
    'elevator': (0, 0, 190, (90, 255, 140), 0.0), 'lab_tank': (0, 0, 120, (90, 255, 170), 0.6), 'generator': (0, 0, 120, (255, 200, 90), 0.5),
    'car': (0, 0, 110, (255, 80, 60), 0.35), 'gift': (0, 0, 70, (255, 220, 120), 0.45), 'turret': (0, -6, 90, (255, 60, 60), 0.5),
}
NEON_COLORS = [(255, 60, 200), (60, 230, 255), (255, 190, 60), (120, 255, 120), (255, 80, 80), (170, 110, 255)]
SHOT_SFX = {'pistol': 'shoot_pistol', 'smg': 'shoot_smg', 'shotgun': 'shoot_shotgun', 'rifle': 'shoot_rifle', 'railgun': 'shoot_rifle',
            'rocket': 'shoot_rocket', 'launcher': 'shoot_rocket', 'minigun': 'shoot_minigun', 'tranq': 'shoot_tranq', 'snowgun': 'shoot_snow',
            'flamer': 'flame', 'tesla': 'emp', 'ricochet': 'shoot_tranq', 'giftgun': 'shoot_snow'}
LOOT_ITEMS = ['medkit', 'medkit', 'grenade', 'emp', 'molotov', 'cookie', 'cookie', 'gluehwein', 'stim', 'shield', 'keycard']

DAMAGE_DIR_TTL = 0.95
MISSION_BASE_REWARD = 25
MISSION_APPROACH_BONUS = {'leise': 20, 'hack': 15, 'sozial': 10,
                          'laut': 0, 'gewalt': 5, 'deal': 10,
                          'vertrieben': 5}
BOSS_OUTCOMES = ('deal', 'vertrieben')
EXIT_RADIUS = 62.0
EXIT_HOLD_SECONDS = 1.2
# Interaktions-Wahrheit: Prompt und echte Wirkung nutzen dieselben Zahlen.
VENDING_PRICE = 15
VENDING_EMPTY_CHANCE = 0.25
# Bezahlte/gehackte Ware kommt exakt aus diesem Pool (keine
# Schluesselkarte, keine stille Verdunnung zu Munition/Credits):
# Medkit/Lebkuchen je 2/10, der Rest je 1/10.
VENDING_POOL = LOOT_ITEMS[:10]
ATM_CREDITS = {'hacker': 45, 'crack': 28}
SAFE_CREDITS = (25, 50)
ALARM_SECONDS = 14.0
ALARM_ALERT_RADIUS = 700
SAFE_CRACK_NOISE_RADIUS = 330
TERMINAL_CREDITS = (12, 30)
TERMINAL_QUICKHACK_CREDITS = (18, 36)
# Ein Geldpool je Automat: Hacken/Aufbrechen leert ihn, Zerstören gibt
# nur den Rest eines noch nicht geleerten Automaten -- nie beides.
MACHINE_DESTRUCTION_CREDITS = (8, 20)
# Verbrauchs-Items: Vorschau, HUD und use_item nutzen dieselben Dauern.
# Ein Buff wird nie verkuerzt (Barkeeper-Gluehwein laeuft 30 s, Item 20 s).
ITEM_WINE_SECONDS = 20.0
ITEM_STIM_SECONDS = 15.0
ITEM_BUFF_MIN_GAIN = 1.0   # darunter waere Auffrischen fast reiner Verbrauch
# Klassen-Faehigkeiten: Vorschau, HUD und use_ability dieselben Zahlen.
# Wirkungsloses verbraucht keine Abklingzeit (wie Items/Pickups).
ABILITY_DASH_STEPS = D.BAL['dash_steps']
ABILITY_DASH_STEP = D.BAL['dash_step']
ABILITY_DASH_DAMAGE = D.BAL['dash_damage']
ABILITY_DASH_INVULN = D.BAL['dash_invuln']
ABILITY_CHARGE_SECONDS = D.BAL['charge_seconds']
ABILITY_CHARGE_INVULN = D.BAL['charge_invuln']
ABILITY_HEAL_RADIUS = D.BAL['heal_radius']
ABILITY_HEAL_REVIVE_FRAC = D.BAL['heal_revive_frac']
ABILITY_CLOAK_SECONDS = D.BAL['cloak_seconds']
ABILITY_BUFF_MIN_GAIN = 1.0
# Verstecke ehrlich: nur diese Props nehmen einen Bruder auf.
HIDEOUT_KINDS = ('dumpster', 'locker')
HIDEOUT_NAME = {'dumpster': 'Müllcontainer', 'locker': 'Spind'}



def surprise_mult(src, target, dtype='kinetic', melee=False, special=None,
                  dot=False, ambush=False, direct=False):
    """Hoechster einzelner Ueberraschungs-/Zustandsfaktor, nie Produkt.

    Tarnungs-Angriff (x3, schon in dmg_mult/Bullet), Ahnungslos
    (Schatten/Katana-Reflexion x3, sonst x2), Schlaf (x2) und Gefroren
    (x3) stapeln nicht mehr zu x18. Nur direkte Waffen-/Nahkampf-
    Angriffe bekommen Ahnungslos; Drohne/DoT/Quickhack nicht.
    Rueckgabe (Faktor, Etikett, Gefroren_verbrauchen).
    """
    bal = D.BAL
    cands = [(1.0, '')]
    shatter = bool(getattr(target, 'freeze', 0) > 0 and not dot
                   and not getattr(target, 'boss', False)
                   and (melee or dtype in ('blunt', 'blade', 'explosive')))
    if shatter:
        cands.append((bal['frozen_mult'], 'ZERSPLITTERT!'))
    if getattr(target, 'sleep', 0) > 0 and not dot:
        cands.append((bal['sleep_mult'], ''))
    srcp = src is not None and getattr(src, 'is_player', False)
    if srcp and ambush and not dot:
        cands.append((bal['ambush_mult'], 'MEUCHELN!'))
    if (srcp and direct and not dot and not getattr(target, 'boss', False)
            and getattr(target, 'state', '') != 'combat'
            and not (getattr(target, 'st', {}) or {}).get('flee')):
        cands.append((bal['unaware_ghost_mult']
                      if getattr(src, 'cls', '') == 'ghost' or special == 'deflect'
                      else bal['unaware_mult'], 'HINTERHALT!'))
    mult, label = max(cands, key=lambda c: c[0])
    return mult, label, shatter


def _status_secs(v):
    try:
        v = float(v)
    except Exception:
        return 0.0
    return v if v == v and v not in (float('inf'), float('-inf')) and v > 0 else 0.0


def status_chips(a):
    """Negative Status als HUD-Chips (Name, Restsekunden aufgerundet,
    Balkenanteil) -- Brand/Kaelte waren im Panel unsichtbar, obwohl sie
    Schaden bzw. Tempo kosten. Reihenfolge = Dringlichkeit."""
    bal = D.BAL
    out = []
    for name, val, denom in (
            ('Brand', getattr(a, 'burn', 0.0), bal['burn_s']),
            ('Eingefroren', getattr(a, 'freeze', 0.0), bal['frost_freeze_s']),
            ('Betäubt', getattr(a, 'stun', 0.0), bal['shock_stun_robot']),
            ('Schlaf', getattr(a, 'sleep', 0.0), bal['tranq_sleep_flesh'])):
        v = _status_secs(val)
        if v > 0:
            out.append((name, int(math.ceil(v)),
                        max(0.0, min(1.0, v / max(v, denom)))))
    slow = max(_status_secs(getattr(a, 'slow', 0.0)),
               _status_secs(getattr(a, 'chill', 0.0))
               if getattr(a, 'is_player', False) else 0.0)
    if slow > 0:
        out.append(('Langsam', int(math.ceil(slow)),
                    max(0.0, min(1.0, slow / max(slow, bal['affix_frost_nova_chill'])))))
    _td = getattr(a, 'takedown', None)
    if _td:
        _need = max(0.01, _status_secs(_td[2]) or D.BAL['takedown_hold'])
        _done = max(0.0, min(_need, _status_secs(_td[1])))
        out.append(('Niederschlag', int(math.ceil(_need - _done)),
                    _done / _need))
    if getattr(a, 'sneaking', False):
        out.append(('Schleicht', None, 1.0))
    if getattr(a, '_in_cover', False):
        out.append(('In Deckung', None, 1.0))
    _dis = getattr(a, 'disguise', None)
    if _dis:
        _known = _status_secs(getattr(a, 'disguise_known_t', 0.0))
        _integ = max(0.0, min(1.0, float(
            getattr(a, 'disguise_integrity', 1.0) or 0.0)))
        out.append((('Verkleidet %s' % D.DISGUISE_NAME.get(_dis, _dis)
                     + (' · bekannt' if _known > 0 else '')),
                    int(math.ceil(_known)) if _known > 0 else None,
                    _integ))
    _ch = getattr(a, 'disguise_change', None)
    if _ch:
        _need = max(0.01, _status_secs(_ch[2])
                    or bal['disguise_hold'])
        _done = max(0.0, min(_need, _status_secs(_ch[1])))
        out.append(('Uniform wechselt',
                    int(math.ceil(_need - _done)), _done / _need))
    _hide = getattr(a, 'hideout', None)
    if _hide is not None:
        _open = _status_secs(getattr(_hide, 'hide_open_t', 0.0))
        if _open > 0:
            out.append(('Wird geöffnet',
                        int(math.ceil(max(0.0, bal['hide_open_hold']
                                          - _open))),
                        min(1.0, _open / bal['hide_open_hold'])))
        elif _status_secs(getattr(_hide, 'hide_known_t', 0.0)) > 0:
            out.append(('Versteck bekannt', None, 1.0))
        else:
            _disc = _status_secs(getattr(_hide, 'hide_discover', 0.0))
            out.append(('Versteckt', None,
                        max(0.0, min(1.0, 1.0 - _disc))))
    # Blutspur ehrlich: Chip warnt, bevor die Tropfen verraten.
    _bf = blood_frac(a)
    if _bf is not None and _bf <= bal['blood_frac']:
        out.append(('Blutet', None,
                    max(0.0, min(1.0, 1.0 - _bf / bal['blood_frac']))))
    return out


def blood_frac(a):
    """Leben-Anteil 0..1 oder None (tot/Roboter/Flieger/kaputt
    bluten ehrlich nicht)."""
    if getattr(a, 'dead', False) or getattr(a, 'flying', False):
        return None
    if getattr(a, 'body', None) == 'robot':
        return None
    if getattr(a, 'kind', None) in ('drone', 'elfbot'):
        return None
    try:
        hp, mx = float(a.hp), float(a.maxhp)
    except Exception:
        return None
    if not (math.isfinite(hp) and math.isfinite(mx)) or mx <= 0 or hp <= 0:
        return None
    return max(0.0, min(1.0, hp / mx))


# Licht ehrlich: Faktoren/Label eine Quelle in data.py (actors.py
# darf game.py nicht importieren), hier nur Wrapper fuer HUD/Tests.
light_sight_mult = D.light_sight_mult
light_detect_mult = D.light_detect_mult
light_label = D.light_label


def ally_label(a):
    """Verbündeten-Restzeit ehrlich: gehackte Roboter brennen nach
    ally_life durch, Rudi kämpft/pausiert im Wechsel. Aufgerundet,
    damit die Anzeige nie weniger Rest verspricht als echt da ist."""
    if getattr(a, 'faction', None) != 'ally':
        return ''
    life = _status_secs(getattr(a, 'ally_life', 0.0))
    if life > 0:
        return 'Verbündet %ds · brennt dann durch' % int(math.ceil(life))
    if getattr(a, 'kind', None) == 'reindeer':
        rest = _status_secs(getattr(a, 'ally_rest', 0.0))
        if rest > 0:
            return 'Rudi Pause %ds' % int(math.ceil(rest))
        fight = _status_secs(getattr(a, 'ally_fight', 0.0))
        if fight > 0:
            return 'Rudi kämpft %ds' % int(math.ceil(fight))
    return 'Verbündet'


def suspicion_label(a):
    """Verdacht ehrlich: Prozent bis zur Erkennung, leer bei 0/Kampf.
    NaN/Inf/kaputt = leer statt falscher Anzeige."""
    if getattr(a, 'state', '') == 'combat' or getattr(a, 'dead', False):
        return ''
    try:
        v = float(getattr(a, 'suspicion', 0.0))
    except Exception:
        return ''
    if not math.isfinite(v) or v <= 0.02 or v >= 1.0:
        return ''
    return 'VERDACHT %d %%' % int(round(v * 100))


def takedown_label(hold, dur, robot=False):
    """Hinweis vor dem Druck mit denselben Zahlen wie der Kanal:
    Dauer, Ergebnis, kein Schaden/Kill."""
    _h = ('%.1f' % _status_secs(hold)).replace('.', ',')
    _d = int(round(_status_secs(dur)))
    if robot:
        return 'Nahkampf: EMP-Griff %s s · Roboter %d s aus' % (_h, _d)
    return 'Nahkampf: Niederschlag %s s · schläft %d s' % (_h, _d)


def status_label(a):
    """Statuszeile ueber dem NPC-Kopf mit echten Restsekunden; Kaelte
    nennt die Treffer bis zum Einfrieren statt eines nackten Stapels.
    Leer = kein Status. Tarnhaut-Gate macht der Aufrufer (_revealed)."""
    bal = D.BAL
    parts = []
    _bound = _status_secs(getattr(a, 'bound_t', 0.0))
    if _bound > 0:
        # Fesseln ehrlich: Restzeit immer sichtbar, nie still frei.
        parts.append('GEFESSELT %ds' % int(math.ceil(_bound)))
    _surr = _status_secs(getattr(a, 'surrender_t', 0.0))
    if _surr > 0 and _bound <= 0:
        # Ergeben ehrlich: Haende hoch mit echter Restzeit.
        parts.append('ERGIBT SICH %ds' % int(math.ceil(_surr)))
    _susp = suspicion_label(a)
    if _susp:
        parts.append(_susp)
    _call = _status_secs(getattr(a, 'alarm_call_t', 0.0))
    if _call > 0 and _bound <= 0 and _surr <= 0:
        # Alarmruf ehrlich: Funk-Kanal mit echter Restzeit,
        # unterbrechbar statt telepathischer Sofort-Alarm.
        parts.append('ALARMRUF %ss'
                     % ('%.1f' % _call).replace('.', ','))
    if getattr(a, 'radio_missed', 0) > 0 \
            and getattr(a, 'state', '') == 'search':
        # Patrouillen ehrlich: Funkstille sichtbar statt
        # unerklärlicher Suche.
        parts.append('PARTNER VERMISST')
    _search = _status_secs(getattr(a, 'search_t', 0.0))
    if _search > 0 and getattr(a, 'state', '') == 'search' \
            and _bound <= 0 and _surr <= 0:
        # Suche ehrlich: echte Restzeit statt stummem Vergessen.
        parts.append('SUCHT %ds' % int(math.ceil(_search)))
    _ally = ally_label(a)
    if _ally:
        parts.append(_ally)
    for name, val in (('Brand', getattr(a, 'burn', 0.0)),
                      ('Eingefroren', getattr(a, 'freeze', 0.0)),
                      ('Betäubt', getattr(a, 'stun', 0.0)),
                      ('Schlaf', getattr(a, 'sleep', 0.0)),
                      ('Langsam', getattr(a, 'slow', 0.0))):
        v = _status_secs(val)
        if v > 0:
            parts.append('%s %ss' % (name, ('%.1f' % v).replace('.', ',')))
    chill = _status_secs(getattr(a, 'chill', 0.0))
    if chill > 0 and not getattr(a, 'boss', False) and not getattr(a, 'psycho', False):
        hits = int((bal['chill_freeze'] - chill) / bal['chill_hit']) + 1
        parts.append('Kälte: noch %d Treffer' % max(1, hits))
    return ' · '.join(parts)


def camera_detect_frac(p):
    """Erkennungsstand 0..1, NaN/Inf/kaputt ehrlich 0 statt Alarm."""
    try:
        v = float(getattr(p, 'detect', 0.0))
    except Exception:
        return 0.0
    if not math.isfinite(v):
        return 0.0
    return max(0.0, min(1.0, v))


def camera_label(p, blind=False):
    """Kamera-Anzeige ehrlich: Restzeit bis Alarm statt 3-px-Punkt.
    Aus (disabled) nennt die Restsekunden, 999 = uebernommen/aus."""
    if getattr(p, 'dead', False):
        return ''
    dis = _status_secs(getattr(p, 'disabled', 0.0))
    if dis > 0:
        return 'KAMERA AUS' if dis >= 900 else 'KAMERA AUS %ds' % int(math.ceil(dis))
    frac = camera_detect_frac(p)
    if frac <= 0:
        return ''
    total = D.BAL['camera_blind_detect_s'] if blind else D.BAL['camera_detect_s']
    # Licht ehrlich: Restzeit mit demselben Faktor wie die Ausfuehrung
    total *= light_detect_mult(getattr(p, '_light_exp',
                                       D.BAL['light_neutral']))
    if getattr(p, '_sneak_seen', False):
        total *= D.BAL['sneak_detect_mult']
    total *= getattr(p, '_glass_mult', 1.0)   # Fenster ehrlich
    rest = max(0.0, (1.0 - frac) * total)
    txt = 'KAMERA SIEHT EUCH · Alarm in %ss' % ('%.1f' % rest).replace('.', ',')
    return txt + (' · Sensoren blind' if blind else '')


def turret_damage(floor=1, ally=False):
    """Geschuetz-Schaden je Schuss, eine Quelle fuer Ausfuehrung und
    Vorschau (feindlich x1,6, verbündet ehrlich der Grundwert)."""
    try:
        f = int(floor)
    except Exception:
        f = 1
    f = max(1, min(10, f))
    dmg = D.BAL['turret_dmg_base'] + D.BAL['turret_dmg_floor'] * f
    return dmg if ally else dmg * D.BAL['turret_dmg_mult_hostile']


def turret_label(p, blind=False):
    """Geschuetz-Anzeige ehrlich: AUS mit Restzeit, VERBÜNDET mit
    Restzeit, BLIND wenn blinde Sensoren einen Bruder sehen wuerden,
    ZIELT mit Sekunden bis zum Schuss, BEREIT wenn ein Bruder in
    Reichweite steht, die Aktivierung (Alarm/Sperrbereich) aber fehlt."""
    if getattr(p, 'dead', False):
        return ''
    dis = _status_secs(getattr(p, 'disabled', 0.0))
    if dis > 0:
        return 'GESCHÜTZ AUS' if dis >= 900 else \
            'GESCHÜTZ AUS %ds' % int(math.ceil(dis))
    if getattr(p, 'ally', False):
        rest = _status_secs(getattr(p, 'ally_t', 0.0))
        return 'VERBÜNDET %ds' % int(math.ceil(rest)) if rest > 0 \
            else 'VERBÜNDET'
    if blind and getattr(p, '_seen', False):
        return 'GESCHÜTZ BLIND · Sensoren blind'
    eta = getattr(p, '_aim_eta', None)
    if eta is not None:
        try:
            eta = float(eta)
        except Exception:
            eta = None
        if eta is not None and math.isfinite(eta):
            return 'GESCHÜTZ ZIELT · Schuss in %ss' % \
                ('%.1f' % max(0.0, eta)).replace('.', ',')
    if getattr(p, '_idle_seen', False):
        return 'GESCHÜTZ BEREIT · nur Alarm/Sperrbereich'
    return ''


def atm_quickhack_credits(floor=1):
    try:
        f = int(floor)
    except Exception:
        f = 1
    return 40 + 8 * max(1, min(10, f))


def machine_cash_left(obj):
    """True, solange Geldautomat/Automat noch seinen Geldpool hat."""
    return not (getattr(obj, 'used', False)
                or getattr(obj, 'hack_looted', False)
                or getattr(obj, 'ev_use', None) == 'slot')
HOBO_PRICE = 10
HOBO_HEAL = 10
TREE_HEAL = 30
# Generator/EMP-Wahrheit: Vorschau, EMP-Granate, Quickhack und HUD nutzen
# dieselben Zahlen. Aus ist nur voruebergehend; der Destroy-Auftrag zaehlt
# weiterhin nur wirklich zerstoerte Generatoren.
EMP_RADIUS = 210.0
EMP_PROP_RADIUS = 230.0
EMP_DISABLE_SECONDS = 20.0
EMP_GENERATOR_DAMAGE = 65
GENERATOR_DIVERT_SECONDS = 60.0
GENERATOR_QUICKHACK_DAMAGE = {1: 65, 2: 95, 3: 90}


def generator_divert_credits(floor=1):
    try:
        f = int(floor)
    except Exception:
        f = 1
    return 20 + 4 * max(1, min(10, f))


def damage_direction(t, src=None, kx=0.0, ky=0.0):
    """Angle from the hurt brother toward the source of a hit.

    Knockback points away from the source, so it is the most truthful signal
    for bullets and explosions even if the shooter has moved or died.  Melee
    and other hits without knockback fall back to the source position.
    """
    if math.hypot(kx, ky) > 0.01:
        a = math.atan2(-ky, -kx)
        return math.pi if a == -math.pi else a
    if src is not None and src is not t:
        dx, dy = getattr(src, 'x', t.x) - t.x, getattr(src, 'y', t.y) - t.y
        if math.hypot(dx, dy) > 0.01:
            a = math.atan2(dy, dx)
            return math.pi if a == -math.pi else a
    return None


def note_damage_direction(t, angle, strength=0.6):
    """Remember a hit direction briefly; nearby hits refresh one marker."""
    if angle is None:
        return None
    dirs = getattr(t, 'hurt_dirs', None)
    if dirs is None:
        dirs = t.hurt_dirs = []
    strength = max(0.15, min(1.0, float(strength)))
    for d in dirs:
        if abs(ang_diff(angle, d[0])) < 0.38:
            d[0], d[1], d[2] = angle, DAMAGE_DIR_TTL, max(d[2], strength)
            return d
    dirs.append([angle, DAMAGE_DIR_TTL, strength])
    del dirs[:-4]       # newest four directions are enough to read at a glance
    return dirs[-1]


# Edge signposts (objective / lift / downed brother / other brother): the
# marker sits on a ray from the view centre, but the distance label must be
# measured from a brother, not from the picture centre -- with camera pan,
# split-screen or two brothers apart, centre distance simply lies.
EDGE_BOX = (34, 76, 34, 84)          # left, top, right, bottom margins (screen px)


def edge_marker_point(sx, sy, vw, vh):
    """Where the signpost for an off-view target at screen (sx, sy) sits:
    on the ray from the view centre, clamped into the margin box.
    Returns (ex, ey, angle)."""
    ccx, ccy = vw / 2.0, vh / 2.0
    dx, dy = sx - ccx, sy - ccy
    if abs(dx) < 0.01 and abs(dy) < 0.01:
        return ccx, ccy, 0.0
    kx = (ccx - EDGE_BOX[0]) / abs(dx) if dx else float('inf')
    ky = (ccy - EDGE_BOX[1]) / abs(dy) if dy < 0 else ((vh - EDGE_BOX[3] - ccy) / dy if dy else float('inf'))
    k = min(kx, ky, 1.0)
    return ccx + dx * k, ccy + dy * k, math.atan2(dy, dx)


def spread_edge_markers(items, vw, vh, min_dist=46.0):
    """Push overlapping edge signposts apart (in place, items are dicts with
    x/y/ang) so two objectives in the same direction stay two readable
    markers instead of one stack. Deterministic, stays in the margin box."""
    lo_x, hi_x = EDGE_BOX[0], max(EDGE_BOX[0], vw - EDGE_BOX[2])
    lo_y, hi_y = EDGE_BOX[1], max(EDGE_BOX[1], vh - EDGE_BOX[3])
    for _ in range(24):
        moved = False
        for i in range(len(items)):
            for j in range(i + 1, len(items)):
                a, b = items[i], items[j]
                dx, dy = b['x'] - a['x'], b['y'] - a['y']
                d = math.hypot(dx, dy)
                if d >= min_dist:
                    continue
                if d < 0.01:      # same spot: separate along the edge tangent
                    dx, dy = -math.sin(a['ang']), math.cos(a['ang'])
                    d = 1.0
                push = (min_dist - d) / 2.0 + 0.5
                ux, uy = dx / d, dy / d
                a['x'] -= ux * push; a['y'] -= uy * push
                b['x'] += ux * push; b['y'] += uy * push
                moved = True
        for it in items:
            it['x'] = max(lo_x, min(hi_x, it['x']))
            it['y'] = max(lo_y, min(hi_y, it['y']))
        if not moved:
            break
    return items


def marker_distance_m(ref, tx, ty):
    """Distance label in metres (tiles) from the reference brother to the
    real target position; None without a reference instead of a made-up 0."""
    if ref is None:
        return None
    return max(1, int(round(math.hypot(tx - ref.x, ty - ref.y) / T)))


# Actor role markers: shape carries the information, colour only helps.
# Diamond = hostile, double diamond = elite, spiked double diamond =
# boss/psycho, circle+check = ally, square = not hostile yet (guard /
# police before wanted), dot+line = civilian.  This stays readable for
# red/green colour blindness and in a bright neon scene.
ACTOR_MARKER_LABELS = {
    'hostile': 'FEIND', 'elite': 'ELITE', 'danger': 'GEFAHR',
    'ally': 'VERBÜNDET', 'neutral': 'NEUTRAL', 'civil': 'ZIVIL',
}


def actor_marker_kind(a, hostile=False):
    """Role of an NPC for the shape marker; None for players/dead."""
    if a is None or getattr(a, 'is_player', False) or getattr(a, 'dead', False):
        return None
    if getattr(a, 'boss', False) or getattr(a, 'psycho', False):
        return 'danger'
    if hostile:
        return 'elite' if getattr(a, 'affixes', None) else 'hostile'
    if getattr(a, 'faction', None) == 'ally':
        return 'ally'
    if getattr(a, 'faction', None) == 'civil' or getattr(a, 'kind', None) in (
            'civilian', 'hobo', 'merchant'):
        return 'civil'
    return 'neutral'


def affix_label(a):
    """All elite implants over the head, not just the first.

    Cyberpsychos carry two affixes; showing only affixes[0] hid the
    second one's whole effect.  Unknown keys are skipped, never crash."""
    return ' + '.join(D.AFFIXES[k]['name'] for k in (getattr(a, 'affixes', None) or ())
                       if k in D.AFFIXES)


def affix_revealed(game, a):
    """Tarnhaut is only revealed near, attacking or hit.

    Before this the sprite faded but name, elite ring and HP bar stayed
    fully visible, so the 'invisible' elite was marked like any other."""
    if 'tarn' not in (getattr(a, 'affixes', None) or ()):
        return True
    return bool(getattr(a, 'windup', 0) > 0 or getattr(a, 'flash', 0) > 0
                or game.near_player(a.x, a.y, D.BAL['affix_tarn_near']))


def windup_progress(a):
    """0 = attack just announced, 1 = it lands now.  Uses the real
    windup length (heavy 0.68 s is not melee 0.36 s), never a fixed
    0.45 s guess that made long tells look finished early."""
    w = float(getattr(a, 'windup', 0.0) or 0.0)
    if w <= 0:
        return 0.0
    wm = float(getattr(a, 'windup_max', 0.0) or 0.0)
    if wm <= 0:
        wm = 0.45
    return max(0.0, min(1.0, 1.0 - w / wm))


def ability_seconds(p):
    """Real seconds until the class ability is ready again.

    acd ticks faster with the cool mod (x1.43), a stim (x2) and the
    warmth factor, so raw acd would lie about the wait.  Returns
    (seconds_left, fraction_ready), both clamped and finite."""
    try:
        acd = float(getattr(p, 'acd', 0.0) or 0.0)
    except Exception:
        acd = 0.0
    if not math.isfinite(acd) or acd <= 0:
        return 0.0, 1.0
    cdr = 1.0
    try:
        if p.has('cool'):
            cdr *= D.BAL['cool_cdr']
    except Exception:
        pass
    if float(getattr(p, 'buff_stim', 0.0) or 0.0) > 0:
        cdr *= 2.0
    try:
        w = float(getattr(p, 'waerme_cdr', 1.0) or 1.0)
    except Exception:
        w = 1.0
    if math.isfinite(w) and w > 0:
        cdr *= w
    cd = 0.0
    try:
        cd = float(p.cdef['cd'])
    except Exception:
        cd = 0.0
    frac = 1.0 - acd / cd if cd > 0 else 0.0
    return acd / max(0.01, cdr), max(0.0, min(1.0, frac))


def credit_value(val, magnet=False, frac=0.0):
    """(Credits, Rest-Cent) fuer einen Credit-Drop -- ehrlich gerundet.

    Geldmagnet verspricht +25%: Frueher schnitt int(val*1.25) den Bonus
    bei kleinen Drops weg (5 -> 6 statt 6,25) und ein leerer Drop gab
    durch 'or 5' sogar 5 Gratis-Credits. Jetzt traegt frac den Rest-Cent
    zum naechsten Drop weiter, ueber die Zeit exakt +25%; val<=0/NaN
    gibt ehrlich 0. Ohne Magnet bleibt frac unveraendert liegen.
    """
    v = _finite(val)
    f = _finite(frac)
    f = f - int(f) if 0.0 <= f < 1.0 else 0.0
    if v <= 0:
        return 0, f
    if not magnet:
        return int(v), f
    total = v * float(D.BAL['magnet_mult']) + f
    whole = int(total)
    return whole, total - whole


def shield_hud(p, now):
    """Shield state for the HUD: (shield, max_shield, delay_left, charging).

    A depleted emitter shield used to vanish from the HUD entirely,
    including its 8 s no-hit delay.  A shield cell (no emitter,
    max_shield 0) never recharges and reports no delay."""
    try:
        sh = float(getattr(p, 'shield', 0.0) or 0.0)
        mx = float(getattr(p, 'max_shield', 0.0) or 0.0)
    except Exception:
        sh, mx = 0.0, 0.0
    if not math.isfinite(sh):
        sh = 0.0
    if not math.isfinite(mx):
        mx = 0.0
    sh, mx = max(0.0, sh), max(0.0, mx)
    if mx <= 0 or sh >= mx:
        return sh, mx, 0.0, False
    delay = float(D.BAL['shield_delay'])
    quiet = float(now) - float(getattr(p, 'last_hit', -99.0))
    left = max(0.0, delay - quiet)
    return sh, mx, left, left <= 0.0


def format_ram(value):
    """RAM with one honest decimal: 2.6 must not read as a payable 3."""
    try:
        v = float(value)
    except Exception:
        v = 0.0
    if not math.isfinite(v):
        v = 0.0
    v = max(0.0, min(10.0, v))
    return ('%.1f' % v).replace('.', ',').removesuffix(',0')


def quickhack_trace_add(cost, mode, counter=False):
    """Exact Trace a successful quickhack adds (preview and result agree)."""
    trace = float(cost) * (2.2 if counter else 1.2)
    if mode == 2:
        trace *= 1.35
    elif mode == 3:
        trace *= 0.8
    return trace


def quickhack_effect(kind, obj, mode, floor=1):
    """What F will really do to this target: (effect, alarm, loud).

    The preview uses this text and quickhack() performs the matching
    branch below, so the player decides before spending RAM instead of
    learning the consequence from the result toast."""
    if kind == 'door':
        return ('Schloss geschmolzen (laut)', False, True) if mode == 2 else ('entriegelt', False, False)
    if kind == 'npc':
        robot = getattr(obj, 'body', '') == 'robot' and not getattr(obj, 'boss', False) \
            and getattr(obj, 'faction', '') != 'psycho'
        if mode == 0:
            return ('übernommen %d s, brennt dann durch' % int(D.BAL['hack_life']), False, False) if robot else \
                ('Implantat/Waffe 4 s blockiert', False, False)
        if mode == 1:
            return ('%s s betäubt + 25 Schock' % ('1,5' if getattr(obj, 'boss', False) else '3'), False, False)
        if mode == 2:
            return ('%g s Brand + 15 Feuer' % D.BAL['burn_s_overheat'], False, False)
        return ('%d s Systemreset' % (2 if getattr(obj, 'boss', False) else 5), False, False)
    if kind == 'turret':
        return (('übernommen, kämpft %d s für euch (Schaden %g, Reichweite %d px), dann %d s aus'
                 % (int(D.BAL['ally_turret_life']),
                    turret_damage(floor, ally=True),
                    int(D.BAL['turret_range']),
                    int(D.BAL['ally_turret_rest'])), False, False),
                ('30 s lahmgelegt', False, False),
                ('70 Schaden durch Überhitzung', False, False),
                ('60 s zurückgesetzt', False, False))[mode]
    if kind == 'camera':
        return (('übernommen/aus (dauerhaft)', False, False),
                ('30 s blind', False, False),
                ('durchgebrannt', False, False),
                ('60 s aus', False, False))[mode]
    if kind == 'safe':
        alarm = mode in (1, 2)
        return ('öffnet den Safe' + (' + Alarm' if alarm else ' leise'), alarm, False)
    if kind == 'mainframe':
        if mode in (0, 3):
            return ('Daten abziehen + Alarm', True, False)
        secs = 30 if mode == 1 else 60
        return ('Sicherheit %d s gestört, Daten bleiben drin%s' % (secs, ' + Alarm' if mode == 2 else ''),
                mode == 2, False)
    if kind == 'generator':
        hp = max(0.0, _finite(getattr(obj, 'hp', PROP_HP['generator']),
                              PROP_HP['generator']))
        if mode == 0:
            off = max(GENERATOR_DIVERT_SECONDS,
                      _finite(getattr(obj, 'disabled', 0.0)))
            if getattr(obj, 'hack_looted', False):
                return ('%d s aus · Strom schon umgeleitet (0 Cr)' %
                        int(math.ceil(off)), False, False)
            return ('%d s aus + %d Cr umgeleitet (nur einmal)' %
                    (int(math.ceil(off)), generator_divert_credits(floor)),
                    False, False)
        dmg = GENERATOR_QUICKHACK_DAMAGE[mode]
        if dmg >= hp:
            return ('%d Schaden · Generator zerstört' % dmg, False, False)
        return ('%d Schaden · Hülle %d→%d' %
                (dmg, int(math.ceil(hp)), int(math.ceil(hp - dmg))),
                False, False)
    if kind in ('terminal', 'server'):
        if mode in (0, 3):
            loot = ('' if getattr(obj, 'hack_looted', False)
                    else '%d-%d Cr + ' % TERMINAL_QUICKHACK_CREDITS)
            return ('%sSicherheit 30 s aus' % loot, False, False)
        if mode == 1:
            return ('45 s lahmgelegt', False, False)
        return ('55 Schaden + Alarm', True, False)
    if kind == 'atm':
        alarm = mode in (1, 2)
        return ('%d Cr abziehen, danach leer%s' % (
            atm_quickhack_credits(floor), ' + Alarm' if alarm else ''),
            alarm, False)
    if kind == 'vending':
        return ('Ware auswerfen, danach leer' + (' (laut)' if mode == 2 else ''),
                False, mode == 2)
    return ('Quickhack ausführen', False, False)


def _marker_level():
    try:
        import settings as _st
        return int(_st.access().get('marker_level', 1))
    except Exception:
        return 1


def draw_actor_marker(surf, x, y, kind, scale=1.0, progress=0.0):
    """Draw one role shape centred at (x, y); returns its rect.

    Dark outline first, white middle, coloured core: the silhouette
    survives bloom, snow and a same-coloured background.  While an
    attack winds up the shape grows a closing ring, so timing is also
    shape, not only a redder line."""
    if kind not in ACTOR_MARKER_LABELS:
        return None
    s = max(0.7, min(1.6, float(scale or 1.0)))
    r = 8.0 * s
    dark, white = (4, 6, 14), (245, 248, 255)
    col = {'hostile': (255, 70, 80), 'elite': (255, 170, 60),
           'danger': (255, 45, 70), 'ally': (90, 255, 150),
           'neutral': (190, 205, 235), 'civil': (255, 225, 150)}[kind]
    if progress > 0:
        rr = int(r + 7 * s * (1.0 - max(0.0, min(1.0, progress))))
        pygame.draw.circle(surf, dark, (int(x), int(y)), rr, max(2, int(3 * s)))
        pygame.draw.circle(surf, white, (int(x), int(y)), rr, max(1, int(2 * s)))
    if kind in ('hostile', 'elite', 'danger'):
        pts = [(x, y - r), (x + r * 0.78, y), (x, y + r), (x - r * 0.78, y)]
        pygame.draw.polygon(surf, dark, pts, max(3, int(4 * s)))
        pygame.draw.polygon(surf, white, pts, max(2, int(2 * s)))
        pygame.draw.polygon(surf, col, pts, max(1, int(2 * s)))
        pygame.draw.circle(surf, col, (int(x), int(y)), max(2, int(2.4 * s)))
        if kind in ('elite', 'danger'):
            r2 = r * 0.55
            pts2 = [(x, y - r2), (x + r2 * 0.78, y), (x, y + r2), (x - r2 * 0.78, y)]
            pygame.draw.polygon(surf, white, pts2, max(1, int(2 * s)))
        if kind == 'danger':
            for dx, dy in ((0, -1), (1, 0), (0, 1), (-1, 0)):
                pygame.draw.line(surf, white,
                                 (x + dx * r * 0.95, y + dy * r * 0.95),
                                 (x + dx * r * 1.45, y + dy * r * 1.45),
                                 max(2, int(2 * s)))
    elif kind == 'ally':
        pygame.draw.circle(surf, dark, (int(x), int(y)), int(r), max(3, int(4 * s)))
        pygame.draw.circle(surf, white, (int(x), int(y)), int(r), max(2, int(2 * s)))
        pygame.draw.circle(surf, col, (int(x), int(y)), int(r), max(1, int(2 * s)))
        pygame.draw.lines(surf, col, False,
                          [(x - r * 0.48, y), (x - r * 0.12, y + r * 0.42),
                           (x + r * 0.55, y - r * 0.45)], max(2, int(3 * s)))
    elif kind == 'neutral':
        rect = pygame.Rect(int(x - r * 0.78), int(y - r * 0.78),
                           int(r * 1.56), int(r * 1.56))
        pygame.draw.rect(surf, dark, rect, max(3, int(4 * s)))
        pygame.draw.rect(surf, white, rect, max(2, int(2 * s)))
        pygame.draw.rect(surf, col, rect, max(1, int(2 * s)))
    else:  # civil: a person dot over a ground line, never a target shape
        pygame.draw.circle(surf, dark, (int(x), int(y - r * 0.35)),
                           max(3, int(r * 0.42)), max(3, int(4 * s)))
        pygame.draw.circle(surf, col, (int(x), int(y - r * 0.35)),
                           max(2, int(r * 0.34)))
        pygame.draw.line(surf, dark, (x - r * 0.8, y + r * 0.62),
                         (x + r * 0.8, y + r * 0.62), max(3, int(4 * s)))
        pygame.draw.line(surf, white, (x - r * 0.8, y + r * 0.62),
                         (x + r * 0.8, y + r * 0.62), max(1, int(2 * s)))
    return pygame.Rect(int(x - r * 1.6), int(y - r * 1.6),
                       int(r * 3.2), int(r * 3.2))


_fonts = {}
_texts = {}


def font(size, bold=True):
    # Wie ui.font: Textgroesse zentral, Cache-Schluessel = echte Groesse,
    # damit Welt-/HUD-Schrift (Wegweiser, Namen, Karte) mitwaechst und
    # ein Stufenwechsel sofort wirkt statt alte Surfaces zu zeigen.
    try:
        import settings as _settings
        size = _settings.text_size(size)
    except Exception:
        pass
    k = (size, bold)
    if k not in _fonts:
        try:
            # Gleiche mitgelieferte Monoschrift wie ui.font(mono=True),
            # damit Welt, Karte und HUD nicht je Rechner anders aussehen.
            import os as _os
            _root = _os.path.dirname(_os.path.abspath(__file__))
            _p = next((q for q in (_os.path.join(_root, 'fonts', 'mono.ttf'),
                                   _os.path.join(_root, 'web', 'fonts', 'mono.ttf'))
                       if _os.path.isfile(q)), None)
            if _p:
                _fonts[k] = pygame.font.Font(_p, int(size))
                if bold:
                    _fonts[k].set_bold(True)
            else:
                _fonts[k] = pygame.font.SysFont(
                    'consolas,couriernew,dejavusansmono', size, bold=bold)
        except Exception:
            _fonts[k] = pygame.font.Font(None, size + 4)
    return _fonts[k]


def text_surf(s, size=14, color=(255, 255, 255)):
    # Mitgelieferte Monoschrift hat keine Pfeil-/Haken-Glyphen: lesbar
    # ersetzen statt ??-Tofu auf Karte, Wegweisern und Prompts.
    for _a, _b in (('↑', '^'), ('↓', 'v'), ('←', '<'), ('→', '->'),
                   ('▲', '^'), ('▼', 'v'), ('✓', 'ok')):
        if _a in s:
            s = s.replace(_a, _b)
    # Cache-Schluessel mit echter Groesse, aber font() bekommt die Basis
    # und skaliert selbst -- sonst wuerde doppelt skaliert.
    try:
        import settings as _settings
        eff = _settings.text_size(size)
    except Exception:
        eff = size
    k = (s, eff, color)
    v = _texts.get(k)
    if v is None:
        if len(_texts) > 1500:
            _texts.clear()
        f = font(size)
        base = f.render(s, False, color)
        v = pygame.Surface((base.get_width() + 2, base.get_height() + 2), pygame.SRCALPHA)
        sh = f.render(s, False, (0, 0, 0))
        for o in ((0, 1), (2, 1), (1, 0), (1, 2)):
            v.blit(sh, o)
        v.blit(base, (1, 1))
        _texts[k] = v
    return v


def prompt_lines(text, max_width, size=12):
    """Wrap a prompt truth into lines that fit one split-screen half.

    Long decisions (terminal hack, slot machine) must not be clipped at
    the screen edge; words stay whole unless one word alone is too wide.
    """
    max_width = max(80, int(max_width))
    lines, cur = [], ''
    for word in str(text or '').split():
        trial = word if not cur else cur + ' ' + word
        if text_surf(trial, size).get_width() <= max_width:
            cur = trial
            continue
        if cur:
            lines.append(cur); cur = ''
        while text_surf(word, size).get_width() > max_width and len(word) > 1:
            cut = max(1, len(word) * max_width // max(1, text_surf(word, size).get_width()))
            while cut > 1 and text_surf(word[:cut], size).get_width() > max_width:
                cut -= 1
            lines.append(word[:cut]); word = word[cut:]
        cur = word
    if cur:
        lines.append(cur)
    return lines or ['']


class Bullet:
    __slots__ = ('x', 'y', 'vx', 'vy', 'dmg', 'dtype', 'owner', 'faction', 'life', 'r', 'color', 'special', 'bounces', 'hit', 'px', 'py', 'kb', 'cause', 'ambush', 'direct')

    def __init__(self, owner, x, y, ang, speed, dmg, dtype, faction, color, life, r, special, bounces, kb, cause=None, ambush=False, direct=False):
        self.x, self.y = x, y
        self.px, self.py = x, y
        self.vx, self.vy = math.cos(ang) * speed, math.sin(ang) * speed
        self.dmg, self.dtype, self.owner, self.faction = dmg, dtype, owner, faction
        self.life, self.r, self.color, self.special, self.bounces = life, r, color, special, bounces
        self.hit = None
        self.kb = kb
        self.cause = cause
        self.ambush = bool(ambush)
        self.direct = bool(direct)


class Prop:
    def __init__(self, spec):
        self.kind = spec['kind']
        self.x, self.y = spec['x'] * T, spec['y'] * T
        self.variant = spec.get('variant') or 0
        self.tag = spec.get('tag')
        self.room = spec.get('room')
        self.hp = PROP_HP.get(self.kind, 50)
        self.dead = False
        self.used = False
        self.hack_looted = False
        fp = PROP_FOOTPRINT.get(self.kind)
        self.footprint = None if fp is None else (
            self.x - fp[0] / 2, self.y + fp[2] - fp[1] / 2, float(fp[0]), float(fp[1]))
        self.blocking = self.footprint is not None and self.kind not in NONBLOCK_PROPS
        self.cells = []
        self.cd = random.random()
        self.detect = 0.0      # Kamera-Erkennung 0..1, kein Zufallsstart
        self.ally = False
        self.ally_t = 0.0
        self.disabled = 0.0
        self.lamp_off = False   # Lampen ehrlich: E schaltet aus/an
        self.ang = math.pi / 2
        self.flash = 0.0
        self.faction = 'corp'
        self.r = 16 if fp is None else max(12.0, min(48.0, max(fp[0], fp[1]) * 0.5))
        self.is_player = False
        self.flat = self.kind == 'elevator'
        s = gfx.prop(self.kind, self.variant)
        self.w, self.h = s.get_size()
        self.base = self.y + (T * 0.4 if not self.flat else T)

    def edge_dist(self, x, y):
        """Distance to the visible body/footprint, not to an arbitrary centre."""
        if self.footprint is not None:
            return rect_dist(x, y, self.footprint)
        return max(0.0, math.hypot(x - self.x, y - self.y) - self.r)

    def closest_point(self, x, y):
        if self.footprint is not None:
            return rect_closest(x, y, self.footprint)
        return self.x, self.y


class Weather:
    STATES = {
        'schnee':   dict(snow=.8, rain=0, storm=0, fog=.15, clouds=.3, sun=0, wind=.25, amb=1.0, dur=(60, 90), name='Schneefall', hint=''),
        'bewoelkt': dict(snow=.12, rain=0, storm=0, fog=.35, clouds=.8, sun=0, wind=.2, amb=.94, dur=(40, 55), name='Wolken ziehen auf', hint=''),
        'regen':    dict(snow=0, rain=.7, storm=.1, fog=.25, clouds=.6, sun=0, wind=.4, amb=.88, dur=(45, 60), name='Eisregen', hint='dämpft Schritte, löscht Feuer'),
        'sturm':    dict(snow=0, rain=1, storm=.9, fog=.3, clouds=.9, sun=0, wind=.9, amb=.74, dur=(32, 42), name='Gewitter', hint='Blitz-Ring am Boden = weggehen'),
        'blizzard': dict(snow=1, rain=0, storm=1, fog=.5, clouds=.8, sun=0, wind=1.0, amb=.84, dur=(32, 42), name='Schneesturm', hint='Böen nehmen kurz die Sicht'),
        'sonne':    dict(snow=.08, rain=0, storm=0, fog=.04, clouds=.25, sun=1, wind=.1, amb=1.38, dur=(45, 60), name='Die Sonne bricht durch', hint='Läden 15 % billiger'),
        'klar':     dict(snow=.03, rain=0, storm=0, fog=.08, clouds=.1, sun=0, wind=.08, amb=1.12, dur=(40, 55), name='Sternklare Nacht', hint='Gegner sehen weiter'),
        'nebel':    dict(snow=0, rain=.08, storm=0, fog=.82, clouds=.75, sun=0, wind=.12, amb=.82, dur=(45, 65), name='Neon-Nebel', hint='kurze Sicht, Neon blüht auf'),
        'fruehling':dict(snow=0, rain=.38, storm=.05, fog=.28, clouds=.55, sun=.25, wind=.3, amb=1.02, dur=(45, 65), name='Frühlingsregen', hint='nasse Straßen spiegeln Neon'),
        'sommer':   dict(snow=0, rain=.12, storm=.08, fog=.12, clouds=.3, sun=.75, wind=.22, amb=1.22, dur=(45, 70), name='Warme Neon-Nacht', hint='die Stadt schläft nicht'),
        'herbst':   dict(snow=0, rain=.45, storm=.12, fog=.55, clouds=.8, sun=.05, wind=.55, amb=.86, dur=(40, 60), name='Herbststurm', hint='Blätter, Regen, Sirenen fern'),
    }
    NEXT = {'schnee': ['bewoelkt', 'bewoelkt', 'blizzard', 'klar'], 'bewoelkt': ['regen', 'schnee', 'sonne'], 'regen': ['sturm', 'sturm', 'bewoelkt'],
            'sturm': ['sonne', 'sonne', 'bewoelkt'], 'blizzard': ['schnee', 'sonne'], 'sonne': ['bewoelkt', 'schnee', 'klar'],
            'klar': ['schnee', 'bewoelkt'], 'nebel':['bewoelkt','regen','klar'], 'fruehling':['bewoelkt','regen','sonne'], 'sommer':['klar','sonne','regen'], 'herbst':['nebel','regen','bewoelkt']}
    KEYS = ('snow', 'rain', 'storm', 'fog', 'clouds', 'sun', 'wind', 'amb')
    # calm pass: gusts fade over 1.5 s, last 4 s, come every 10-15 s and never take the brothers' own surroundings
    GUST_FADE, GUST_LEN, GUST_PAUSE = 1.5, 4.0, (10.0, 15.0)
    GUST_FOG, GUST_DARK, GUST_SIGHT = 0.72, 0.22, 0.6       # picture fog ceiling, darkening, enemy sight loss at full gust
    BOLT_EVERY, BOLT_FLASH = (10.0, 17.0), 0.6             # sheet lightning (screen flash) in a thunderstorm
    MIN_INTENSE_GAP = 3                                    # calm weathers between two storms / blizzards

    def __init__(self, rng):
        self.rng = rng
        self.state = 'schnee'
        self.cur = {k: self.STATES['schnee'][k] for k in self.KEYS}
        self.t = rng.uniform(22, 34)
        self.since_intense = 0
        self.bolt = rng.uniform(6, 10)
        self.thunder = 0.0
        self.flash = 0.0
        self.announce = None
        self.move_mult = self.sight_mult = self.noise_mult = 1.0
        self.forced = None
        self.gust = 0.0            # 0..1 blizzard white-out pulse, eased (fades in and out over GUST_FADE s)
        self.gust_lin = 0.0        # the linear ramp behind it
        self.gust_t = 8.0
        self.told = set()          # weather kinds already announced in this run: one short toast per kind
        self.chain_mult = 1.0      # rain: shock chains reach further (combat code may read this)
        self.shop_mult = 1.0       # sun: shop discount (events.py applies it to priced pickups)
        self.season='winter'; self.year=1; self.season_mode='dynamic'

    SEASON_POOLS={'winter':('schnee','schnee','bewoelkt','klar','blizzard'),'spring':('fruehling','regen','bewoelkt','sonne','nebel'),
                  'summer':('sommer','klar','sonne','regen','sturm'),'autumn':('herbst','nebel','regen','bewoelkt','sturm')}
    SEASON_NAMES={'winter':'Winter','spring':'Frühling','summer':'Sommer','autumn':'Herbst'}
    # Ein-Jahr-Reise (Lian 27.12.2026): Ebene 1 Winter, 2-7 Fruehling/Sommer/Herbst
    # zweimal, 8/9/10 Winter. Ebene 9 Vorplatz Tower, Ebene 10 im Tower.
    JOURNEY=('winter','spring','summer','autumn','spring','summer','autumn','winter','winter','winter')
    @classmethod
    def journey_season(cls, floor):
        return cls.JOURNEY[min(max(1,int(floor)),len(cls.JOURNEY))-1]
    def set_season(self, mode, floor):
        self.season_mode=mode if mode in ('dynamic','winter','spring','summer','autumn') else 'dynamic'
        self.season=self.journey_season(floor) if self.season_mode=='dynamic' else self.season_mode
        self.year=1
        if not self.forced:
            self.state=self.rng.choice(self.SEASON_POOLS[self.season]); self.t=self.rng.uniform(35,60)
            for k in self.KEYS: self.cur[k]=self.STATES[self.state][k]
        return self.season,self.year
    def force(self, state):
        self.forced = state
        self.state = state
        self.t = 9999

    def update(self, dt, g):
        self.t -= dt
        gm = getattr(self, '_gmod', None)       # take the gust's picture changes out again before blending
        if gm:
            for k, dv in gm.items():
                self.cur[k] -= dv
            self._gmod = None
        if self.t <= 0 and not self.forced:
            pool=set(self.SEASON_POOLS.get(getattr(self,'season','winter'),()))
            opts = [o for o in self.NEXT[self.state] if o in pool] or list(pool)
            if self.since_intense < self.MIN_INTENSE_GAP:
                opts = [o for o in opts if o not in ('sturm', 'blizzard')] or ['bewoelkt']
            self.state = self.rng.choice(opts)
            self.since_intense = 0 if self.state in ('sturm', 'blizzard') else self.since_intense + 1
            st = self.STATES[self.state]
            self.t = self.rng.uniform(*st['dur'])
            if self.state not in self.told:
                self.told.add(self.state)
                self.announce = (st['name'], st['hint'])
        tgt = self.STATES[self.state]
        f = min(1.0, dt / 5.0)
        for k in self.KEYS:
            self.cur[k] += (tgt[k] - self.cur[k]) * f
        c = self.cur
        self.move_mult = 1.0 - 0.1 * min(c['snow'], c['storm'])
        self.sight_mult = 1.0 - 0.28 * c['storm'] - 0.08 * c['rain'] - 0.06 * c['fog']
        self.noise_mult = 1.0 - 0.3 * c['rain'] - 0.2 * c['storm']
        indoor = getattr(g, 'indoor', False)
        if self.state == 'klar' and not indoor:
            self.sight_mult *= 1.0 + 0.3 * (1.0 - c['clouds'])      # clear night: they see further
        self.chain_mult = 1.0 + 0.5 * c['rain']
        self.shop_mult = 0.85 if (self.state == 'sonne' and c['sun'] > 0.5) else 1.0
        # blizzard gusts: every few seconds the white-out takes almost all sight for a moment
        want = 0.0
        if self.state == 'blizzard' and c['snow'] > 0.7 and not indoor:
            self.gust_t -= dt
            if self.gust_t <= -self.GUST_LEN:
                self.gust_t = self.rng.uniform(*self.GUST_PAUSE)
            want = 1.0 if self.gust_t <= 0 else 0.0
        step = dt / self.GUST_FADE
        self.gust_lin += max(-step, min(step, want - self.gust_lin))
        gl = max(0.0, min(1.0, self.gust_lin))
        self.gust = gl * gl * (3.0 - 2.0 * gl)
        if self.gust > 0.01:
            self.sight_mult *= 1.0 - self.GUST_SIGHT * self.gust
            self.noise_mult *= 1.0 - 0.4 * self.gust
            self._gmod = {'amb': -self.GUST_DARK * self.gust * c['amb'], 'fog': max(0.0, self.GUST_FOG - c['fog']) * self.gust}
            for k, dv in self._gmod.items():
                c[k] += dv
        if self.flash > 0:
            self.flash -= dt * 2.2
        if self.state == 'sturm' and c['storm'] > 0.5:
            self.bolt -= dt
            if self.bolt <= 0:
                self.bolt = self.rng.uniform(*self.BOLT_EVERY)
                self.flash = self.BOLT_FLASH
                self.thunder = self.rng.uniform(0.2, 0.9)
        if self.thunder > 0:
            self.thunder -= dt
            if self.thunder <= 0:
                g.sfx('thunder', None, None, 0.8)
        if audio and hasattr(audio, 'ambience'):
            try:
                audio.ambience('amb_wind', min(1.0, 0.15 + c['wind'] * 0.5 + c['snow'] * 0.15))
                audio.ambience('amb_rain', c['rain'] * 0.7)
                audio.ambience('amb_storm', c['storm'] * 0.6)
            except Exception:
                pass


# big map: place kind -> (letter, colour, German name); unknown kinds are drawn generically by their name
_MAP_ICONS = {'shop': ('$', (255, 200, 80), 'Laden'), 'bar': ('B', (255, 90, 200), 'Bar'), 'club': ('C', (200, 110, 255), 'Club'),
              'clinic': ('+', (110, 255, 170), 'Klinik'), 'police': ('P', (90, 150, 255), 'Polizei'), 'polizeifestung': ('F', (255, 70, 70), 'Polizei-Festung'),
              'vault': ('T', (255, 230, 120), 'Tresor'), 'lab': ('L', (110, 230, 255), 'Labor'),
              'office': ('K', (150, 175, 215), 'Konzern-Büro'), 'factory': ('F', (200, 160, 120), 'Fabrik'),
              'hideout': ('G', (255, 90, 90), 'Gang-Versteck'), 'arena': ('☠', (255, 70, 70), 'Boss')}


def _map_icon(ui, x, y, ch, col, r=7):
    x, y = int(x), int(y)
    ui.fill((6, 8, 16), (x - r - 1, y - r - 1, 2 * r + 2, 2 * r + 2))
    pygame.draw.rect(ui, col, (x - r, y - r, 2 * r, 2 * r), 1)
    s = text_surf(ch, 11, col)
    ui.blit(s, (x - s.get_width() // 2 + 1, y - s.get_height() // 2))


def _screen_mode():
    """'dyn' | 'split' | 'never' from settings.json (A)"""
    try:
        import settings
        return settings.get('screen')
    except Exception:
        return 'dyn'


def _default_zoom():
    try:
        import settings
        return float(settings.get('zoom'))
    except Exception:
        return 1.35


def _opt(key, default=None):
    """one value from settings.json; never raises (A)"""
    try:
        import settings
        return settings.get(key, default)
    except Exception:
        return default


def _assist():
    """Unterstuetzungs-Skalen; Normal = bisheriges Spiel, nie werfen."""
    try:
        import settings
        return settings.assist()
    except Exception:
        return {'assist_level': 0, 'dmg_mult': 1.0,
                'revive_hold_mult': 1.0, 'revive_frac': 0.4}


def _hold_toggle():
    """Interaktion per Tippen statt Halten; Default Halten, nie werfen."""
    try:
        import settings
        return bool(settings.controls().get('hold_toggle'))
    except Exception:
        return False


def revive_hold_seconds(p):
    """Echte Aufhelfen-Dauer: Medic schneller, Unterstuetzung skaliert.
    Einzige Quelle fuer Kanal und HUD-Anzeige, damit die versprochene
    Zeit auch die ist, die der Kanal wirklich braucht."""
    base = D.BAL['revive_base_seconds'] * (D.BAL['medic_revive_mult']
           if getattr(p, 'cls', '') == 'medic' else 1.0)
    try:
        mult = float(_assist().get('revive_hold_mult', 1.0))
    except Exception:
        mult = 1.0
    if not math.isfinite(mult) or mult <= 0:
        mult = 1.0
    return base * mult


def _finite(v, default=0.0):
    try:
        v = float(v)
    except Exception:
        return default
    return v if math.isfinite(v) else default


def weapon_approach(key):
    """Auftragsweg einer Waffe aus Laerm/Wirkung, nicht aus Zeitfenstern."""
    w = D.WEAPONS.get(key, {})
    if w.get('dtype') == 'explosive' or w.get('special') in (
            'rocket', 'bounce_nade', 'gift', 'demolish'):
        return 'gewalt'
    return 'leise' if _finite(w.get('noise', 999.0), 999.0) <= 160.0 else 'laut'


def damage_approach(src, dtype='', melee=False, special=None, cause=None):
    """Weg eines echten Schadensbeitrags; Feind-/Weltschaden zaehlt nie
    als Methode der Brueder. cause='none' ist ausdruecklich neutral
    (z. B. Dornen), damit kein Bonus aus Versehen entsteht."""
    if cause == 'none':
        return None
    if src is None or not (getattr(src, 'is_player', False)
                           or getattr(src, 'faction', '') == 'ally'
                           or getattr(src, 'ally', False)):
        return None
    if cause in MISSION_APPROACH_BONUS:
        return cause
    if dtype == 'explosive' or special in (
            'rocket', 'nade', 'gift', 'molotov', 'demolish'):
        return 'gewalt'
    if melee:
        return 'leise'
    return 'laut'


def record_mission_damage(obj, approach, amount):
    """Schadensanteil je Ziel merken (gedeckelt vom Aufrufer).

    Frueher riet complete() den Weg aus globalen 3-s-Timern: Ein Hack
    oder Nahkampf-Kill an einem anderen Ziel konnte einen spaeteren
    Schusskill als Hack/leise bezahlen, eine fremde Explosion als
    Gewalt. Jetzt zaehlt nur Schaden, der dieses Ziel wirklich traf.
    """
    amount = _finite(amount)
    if approach not in MISSION_APPROACH_BONUS or amount <= 0:
        return False
    totals = getattr(obj, '_mission_damage', None)
    if not isinstance(totals, dict):
        totals = obj._mission_damage = {}
    totals[approach] = _finite(totals.get(approach)) + amount
    obj._mission_last_approach = approach
    return True


def mission_approach(mission, targets=()):
    """Weg aus den echten Schadensanteilen aller Auftragsziele.

    Mehrere Ziele: groesster Anteil gewinnt, Gleichstand entscheidet
    der letzte echte Treffer. Kein Beitrag der Brueder/Verbündeten
    (Feind, Welt oder Skript erledigt das Ziel) ist ehrlich 'laut'
    mit Basisbelohnung statt Gratis-Hack/Leise; Rettung bleibt sozial.
    """
    totals = {}
    last = None
    for obj in targets or ():
        raw = getattr(obj, '_mission_damage', None)
        if isinstance(raw, dict):
            for approach, amount in raw.items():
                amount = _finite(amount)
                if approach in MISSION_APPROACH_BONUS and amount > 0:
                    totals[approach] = totals.get(approach, 0.0) + amount
        candidate = getattr(obj, '_mission_last_approach', None)
        if candidate in totals:
            last = candidate
    if totals:
        best = max(totals.values())
        winners = [a for a, v in totals.items() if abs(v - best) < 1e-9]
        return last if last in winners else winners[0]
    return 'sozial' if (mission or {}).get('type') == 'rescue' else 'laut'


def downed_hud(game, p):
    """Bodenlage ehrlich: was passiert als Naechstes, in wie vielen
    Sekunden, wie weit der Bruder weg ist und wie weit sein Aufhelfen
    schon ist. None, wenn p gar nicht liegt. Einzige Quelle fuer das
    Panel -- frueher stand dort bei beiden liegenden Bruedern trotzdem
    'Bruder muss helfen!' und der Balken blieb leer, waehrend der
    Bruder laengst am Aufhelfen war."""
    if not getattr(p, 'downed', False):
        return None
    players = list(getattr(game, 'players', []) or [p])
    if all(getattr(q, 'downed', False) for q in players):
        total = 1.6
        t = max(0.0, min(total, _finite(getattr(game, 'revive_all_t', 0.0))))
        left = total - t
        try:
            chips = max(0, int(getattr(game, 'continues', 0) or 0))
        except Exception:
            chips = 0
        if chips > 0:
            return {'state': 'chip', 'frac': t / total, 'seconds': left,
                    'title': 'AM BODEN · Klon-Chip rettet',
                    'line': 'Klon-Chip in %.1fs · danach noch %d übrig' % (left, chips - 1),
                    'hp_frac': 0.7, 'dist_m': None, 'holding': False}
        floor = int(_finite(getattr(game, 'floor', 1), 1))
        setbacks = int(_finite(getattr(game, 'setbacks', 0)))
        if floor > 1 and setbacks < getattr(D, 'SETBACKS_MAX', 2):
            return {'state': 'setback', 'frac': t / total, 'seconds': left,
                    'title': 'AM BODEN · kein Klon-Chip',
                    'line': 'In %.1fs Ebene zurück · halbe Credits' % left,
                    'hp_frac': 0.6, 'dist_m': None, 'holding': False}
        return {'state': 'gameover', 'frac': t / total, 'seconds': left,
                'title': 'AM BODEN · kein Klon-Chip',
                'line': 'In %.1fs ist der Lauf vorbei' % left,
                'hp_frac': None, 'dist_m': None, 'holding': False}
    other = next((q for q in players if q is not p and not getattr(q, 'downed', False)), None)
    if other is None:
        return {'state': 'wait', 'frac': 0.0, 'seconds': None,
                'title': 'AM BODEN · Bruder muss helfen',
                'line': 'Kein Bruder auf den Beinen',
                'hp_frac': None, 'dist_m': None, 'holding': False}
    dist_px = math.hypot(_finite(other.x) - _finite(p.x), _finite(other.y) - _finite(p.y))
    dist_m = marker_distance_m(other, _finite(p.x), _finite(p.y))
    need = revive_hold_seconds(other)
    hold_t = max(0.0, _finite(getattr(other, 'hold_t', 0.0)))
    holding = (getattr(other, 'hold_target', None) == ('revive', id(p)) and hold_t > 0)
    try:
        hp_frac = float(_assist().get('revive_frac', 0.4))
        if not math.isfinite(hp_frac):
            hp_frac = 0.4
    except Exception:
        hp_frac = 0.4
    name = getattr(other, 'name', 'Bruder')
    if holding:
        left = max(0.0, need - hold_t)
        line = '%s hilft auf · noch %.1fs' % (name, left)
        frac = max(0.0, min(1.0, hold_t / need))
        seconds = left
    elif dist_px < 64:      # dieselbe Reichweite wie interact()
        line = ('%s ist da · Interagieren drücken (%.1fs)' % (name, need) if _hold_toggle()
                else '%s ist da · Interagieren halten (%.1fs)' % (name, need))
        frac, seconds = 0.0, need
    else:
        line = '%s ist %dm weg · Aufhelfen dauert %.1fs' % (name, dist_m, need)
        frac, seconds = 0.0, need
    return {'state': 'brother', 'frac': frac, 'seconds': seconds,
            'title': 'AM BODEN · Bruder muss helfen', 'line': line,
            'hp_frac': hp_frac, 'dist_m': dist_m, 'holding': holding}


def _boss_pct(frac):
    pct = max(0.0, min(100.0, _finite(frac) * 100.0))
    if abs(pct - round(pct)) < 0.05:
        return '%d%%' % round(pct)
    return ('%.1f%%' % pct).replace('.', ',')


def boss_hud(game, boss=None):
    """Boss bar truth: numeric health, current state and next threshold.

    The old bar only showed a name and a red fill.  It hid that direct
    damage is mostly absorbed while shield elves live, that a summon or
    phase 3 is already pending but delayed by an attack/too many adds,
    when rage starts, and whether the boss is in his harmless recovery
    window.  Thresholds come from actors.py, the same helpers the fight
    itself uses, so the display cannot drift from the mechanic."""
    b = boss if boss is not None else getattr(game, 'boss', None)
    if (b is None or getattr(b, 'dead', False) or not getattr(b, 'aggro', False)
            or getattr(b, 'boss_outcome', None) in BOSS_OUTCOMES):
        return None
    maxhp = max(1.0, _finite(getattr(b, 'maxhp', 1.0), 1.0))
    hp = max(0.0, min(maxhp, _finite(getattr(b, 'hp', 0.0))))
    frac = hp / maxhp
    kind = getattr(b, 'kind', '')
    mode = getattr(b, 'b_mode', None)
    timer = max(0.0, _finite(getattr(b, 'b_timer', 0.0)))
    rest = max(0.0, _finite(getattr(b, 'b_rest', 0.0)))
    approach = max(0.0, _finite(getattr(b, 'b_t', 0.0)))
    stun = max(0.0, _finite(getattr(b, 'stun', 0.0)))
    now = _finite(getattr(game, 'time', 0.0))
    stun_immune = max(0.0, _finite(getattr(b, 'stun_free', -9.0), -9.0) - now - stun)
    guards = [q for q in (getattr(b, 'b_guard', None) or [])
              if not getattr(q, 'dead', False)
              and getattr(q, 'faction', None) == getattr(b, 'faction', None)]
    active = getattr(game, 'active', None)
    if active is None:
        active = getattr(game, 'npcs', []) or []
    adds = sum(1 for o in active
               if not getattr(o, 'dead', False) and not getattr(o, 'boss', False)
               and getattr(o, 'state', '') == 'combat'
               and getattr(o, 'faction', '') != 'ally')
    summons_done = int(_finite(getattr(b, 'b_summons', 0)))
    _waves, helpers = boss_summon_plan(kind)
    summon_at = boss_summon_threshold(kind, summons_done)
    summon_pending = summon_at is not None and frac < summon_at
    rage = frac < BOSS_RAGE_FRAC
    p3_at = _finite(D.BAL.get('boss_p3', 0.35), 0.35)
    p3_done = bool(getattr(b, 'b_p3', False))
    p3_pending = kind != 'krampus' and not p3_done and frac < p3_at
    thresholds = []
    for done in range(summons_done, _waves):
        at = boss_summon_threshold(kind, done)
        if at is not None:
            thresholds.append({'frac': at, 'kind': 'summon',
                               'label': 'Beschwörung unter %s' % _boss_pct(at)})
    thresholds.append({'frac': BOSS_RAGE_FRAC, 'kind': 'rage',
                       'label': 'Wut unter %s' % _boss_pct(BOSS_RAGE_FRAC)})
    if kind != 'krampus' and not p3_done:
        thresholds.append({'frac': p3_at, 'kind': 'phase3',
                           'label': 'Phase 3 unter %s' % _boss_pct(p3_at)})
    # First line: what is happening right now.
    if stun > 0:
        state, line = 'stun', 'Betäubt noch %.1fs' % stun
    elif guards:
        direct = int(round(_finite(D.BAL.get('boss_guard_dr', 0.3), 0.3) * 100))
        state = 'guard'
        line = 'Schild: %d Wichtel · direkter Schaden nur %d%%' % (len(guards), direct)
    elif mode:
        label, tell = BOSS_ATTACKS.get(mode, (str(mode), 0.0))
        state = 'attack'
        if timer < tell:
            line = 'Angriff: %s in %.1fs' % (label, tell - timer)
        else:
            line = 'Angriff: %s läuft' % label
    elif rest > 0:
        state, line = 'rest', 'Erholung %.1fs · kein Kontaktschaden' % rest
    elif approach > 0:
        state, line = 'approach', 'Nächster Angriff in %.1fs' % approach
    else:
        state, line = 'ready', 'Bereit'
    # Second line: pending event first, otherwise the next real threshold.
    parts = []
    if rage:
        parts.append('Wut: +%d%% Schaden' % round((BOSS_RAGE_DMG - 1.0) * 100))
    if guards:
        parts.append('DoT wirkt voll · erst Wichtel erledigen')
    elif p3_pending:
        parts.append('Phase 3 steht an: Schild-Wichtel nach Angriff')
    elif summon_pending:
        if mode:
            parts.append('Beschwörung wartet: Angriff endet erst')
        elif adds > 3:
            parts.append('Beschwörung wartet: %d Helfer aktiv' % adds)
        else:
            parts.append('Beschwörung steht an: +%d Helfer' % helpers)
    else:
        future = []
        if summon_at is not None:
            future.append((summon_at, 'Beschwörung unter %s (+%d Helfer)'
                           % (_boss_pct(summon_at), helpers)))
        if not rage:
            future.append((BOSS_RAGE_FRAC, 'Wut unter %s (+%d%% Schaden)'
                           % (_boss_pct(BOSS_RAGE_FRAC),
                              round((BOSS_RAGE_DMG - 1.0) * 100))))
        if kind != 'krampus' and not p3_done:
            future.append((p3_at, 'Phase 3 unter %s (Schild-Wichtel)' % _boss_pct(p3_at)))
        future = [x for x in future if x[0] <= frac]
        if future:
            parts.append(max(future)[1])
        elif not rage:
            parts.append('Keine Schwelle mehr')
    if stun <= 0 and stun_immune > 0.05:
        parts.append('Stun-immun %.0fs' % math.ceil(stun_immune))
    return {'name': getattr(b, 'name', 'Boss'), 'hp': hp, 'maxhp': maxhp,
            'frac': frac, 'hp_text': '%d/%d · %s' % (
                max(1, int(round(hp))) if hp > 0 else 0,
                int(round(maxhp)), _boss_pct(frac)),
            'state': state, 'line': line, 'next': ' · '.join(parts),
            'rage': rage, 'guards': len(guards), 'adds': adds,
            'summon_pending': summon_pending, 'phase3_pending': p3_pending,
            'thresholds': thresholds}


def mission_hud(game):
    """Mission and lift truth for the panel.

    The old panel only listed titles and the first description.  It hid
    how many targets were left, how far away they were, what the reward
    range was, why the lift was still closed, who was missing at the
    lift and how long the departure hold still took.  A dead hostage
    also looked like a normal completed mission.  This helper is the
    single source for panel text; reward and lift constants are the
    same ones complete()/update() use.
    """
    players = list(getattr(game, 'players', []) or [])
    refs = [q for q in players if not getattr(q, 'downed', False)] or players

    def dist_m(targets):
        vals = []
        for q in refs:
            for o in targets:
                if o is None or getattr(o, 'dead', False):
                    continue
                vals.append(math.hypot(_finite(getattr(o, 'x', 0.0)) - _finite(getattr(q, 'x', 0.0)),
                                       _finite(getattr(o, 'y', 0.0)) - _finite(getattr(q, 'y', 0.0))))
        return max(1, int(round(min(vals) / T))) if vals else None

    def hp_frac(objs):
        total = sum(max(0.0, _finite(getattr(o, 'maxhp', getattr(o, 'hp', 0.0))))
                    for o in objs)
        if total <= 0:
            return None
        cur = sum(max(0.0, min(max(0.0, _finite(getattr(o, 'maxhp', getattr(o, 'hp', 0.0)))),
                               _finite(getattr(o, 'hp', 0.0)))) for o in objs)
        return max(0.0, min(1.0, cur / total))

    missions = []
    raw = list(getattr(game, 'missions', []) or [])
    for m in raw:
        typ = m.get('type', '')
        tag = m.get('tag')
        npcs = [n for n in (getattr(game, 'npcs', []) or [])
                if getattr(n, 'tag', None) == tag]
        props = [q for q in (getattr(game, 'props', []) or [])
                 if getattr(q, 'tag', None) == tag]
        failed = bool(m.get('failed'))
        done = bool(m.get('done'))
        if typ == 'rescue' and npcs and all(getattr(n, 'dead', False) for n in npcs):
            failed = True
            done = True
        state = 'failed' if failed else 'done' if done else 'open'
        targets = []
        if typ in ('kill', 'boss'):
            alive = [n for n in npcs if not getattr(n, 'dead', False)]
            outcome = next((getattr(n, 'boss_outcome', None) for n in npcs
                            if getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES), None)
            targets = [] if outcome else alive
            frac = hp_frac(npcs)
            if outcome == 'deal':
                detail = 'Boss lebt · Deal geschlossen'
            elif outcome == 'vertrieben':
                detail = 'Boss lebt · vertrieben'
            elif not npcs:
                detail = 'Ziel nicht gefunden'
            elif alive:
                detail = 'Ziel lebt · %d/%d · Leben %s' % (
                    len(alive), len(npcs), _boss_pct(frac or 0.0))
            else:
                detail = 'Ziel ausgeschaltet'
        elif typ == 'destroy':
            gens = [q for q in props if getattr(q, 'kind', '') == 'generator'] or props
            alive = [q for q in gens if not getattr(q, 'dead', False)]
            targets = alive
            # Prop has hp but no maxhp; the generator's real starting hp
            # is the shared PROP_HP table.
            total = len(gens) * float(PROP_HP.get('generator', 130))
            cur = sum(max(0.0, min(float(PROP_HP.get('generator', 130)),
                                   _finite(getattr(q, 'hp', 0.0)))) for q in gens)
            frac = cur / total if total else None
            if gens:
                detail = 'Generatoren %d/%d · Hülle %s' % (
                    len(alive), len(gens), _boss_pct(frac or 0.0))
                off = [q for q in alive
                       if _finite(getattr(q, 'disabled', 0.0)) > 0]
                if off:
                    longest = int(math.ceil(max(
                        _finite(getattr(q, 'disabled', 0.0)) for q in off)))
                    detail += (' · aus %ds' % longest if len(off) == 1 else
                               ' · %d aus max %ds' % (len(off), longest))
            else:
                detail = 'Generator nicht gefunden'
        elif typ == 'steal':
            safes = [q for q in props if getattr(q, 'kind', '') == 'safe'] or props
            targets = [q for q in safes if not getattr(q, 'used', False)]
            detail = ('Safe geöffnet' if safes and all(getattr(q, 'used', False) for q in safes)
                      else 'Safe noch geschlossen' if safes else 'Safe nicht gefunden')
        elif typ == 'hack':
            frames = [q for q in props if getattr(q, 'kind', '') == 'mainframe'] or props
            targets = [q for q in frames if not getattr(q, 'used', False)]
            detail = ('Daten abgezogen' if frames and all(getattr(q, 'used', False) for q in frames)
                      else 'Daten noch im Mainframe' if frames else 'Mainframe nicht gefunden')
        elif typ == 'rescue':
            hosts = npcs
            alive = [n for n in hosts if not getattr(n, 'dead', False)]
            targets = alive
            if not hosts:
                detail = 'Geisel nicht gefunden'
            elif not alive:
                detail = 'Geisel ist tot'
            elif any(getattr(n, 'faction', '') == 'ally' or getattr(n, 'follow', None) is not None
                     for n in alive):
                detail = 'Geisel befreit · Leben %s' % _boss_pct(hp_frac(alive) or 0.0)
            else:
                detail = 'Geisel wartet · Leben %s' % _boss_pct(hp_frac(alive) or 0.0)
        else:
            targets = [o for o in npcs + props
                       if not getattr(o, 'dead', False) and not getattr(o, 'used', False)]
            detail = 'Ziel offen' if targets else 'Kein Ziel mehr'
        approach = m.get('approach')
        if failed:
            reward_text = '0 Cr · gescheitert'
        elif done:
            reward = m.get('reward')
            if reward is None:
                reward = MISSION_BASE_REWARD + MISSION_APPROACH_BONUS.get(approach, 0)
            reward_text = '+%d Cr%s' % (int(reward), ' · ' + str(approach) if approach else '')
        else:
            reward_text = '%d–%d Cr' % (
                MISSION_BASE_REWARD + min(MISSION_APPROACH_BONUS.values()),
                MISSION_BASE_REWARD + max(MISSION_APPROACH_BONUS.values()))
        missions.append({
            'title': m.get('title', 'Auftrag'), 'desc': m.get('desc', ''),
            'done': done, 'failed': failed, 'state': state,
            'detail': detail, 'dist_m': dist_m(targets) if state == 'open' else None,
            'reward_text': reward_text, 'approach': approach,
        })

    open_count = sum(1 for m in missions if m['state'] == 'open')
    failed_count = sum(1 for m in missions if m['state'] == 'failed')
    done_count = sum(1 for m in missions if m['state'] == 'done')
    ex, ey = (getattr(game, 'exit', (0.0, 0.0)) or (0.0, 0.0))[:2]
    ex, ey = _finite(ex), _finite(ey)
    alive = [q for q in players if not getattr(q, 'downed', False)]
    downed = [q for q in players if getattr(q, 'downed', False)]
    dists = [math.hypot(_finite(getattr(q, 'x', 0.0)) - ex,
                        _finite(getattr(q, 'y', 0.0)) - ey) for q in alive]
    in_zone = sum(1 for d in dists if d < EXIT_RADIUS)
    farthest_m = None
    if dists:
        far = max(dists)
        farthest_m = 0 if far < EXIT_RADIUS else max(1, int(round(far / T)))
    is_open = bool(getattr(game, 'exit_open', False))
    hold_t = max(0.0, min(EXIT_HOLD_SECONDS, _finite(getattr(game, 'exit_t', 0.0))))
    holding = bool(is_open and alive and not downed and in_zone == len(alive))
    seconds = max(0.0, EXIT_HOLD_SECONDS - hold_t) if holding else None
    if not is_open:
        word = 'Auftrag' if open_count == 1 else 'Aufträge'
        line = 'Aufzug zu · noch %d %s offen' % (open_count, word)
        if failed_count:
            line += ' · %d gescheitert' % failed_count
    elif downed:
        names = ' + '.join(str(getattr(q, 'name', 'Bruder')) for q in downed)
        line = 'Aufzug offen · erst %s aufhelfen' % names
    elif holding:
        who = 'du bist da' if len(alive) == 1 else 'beide da'
        line = 'Aufzug fährt in %.1fs · %s' % (seconds, who)
    elif alive:
        line = 'Aufzug offen · fernster Bruder %dm · %d/%d da' % (
            farthest_m or 0, in_zone, len(alive))
    else:
        line = 'Aufzug offen · niemand auf den Beinen'
    exit_info = {
        'open': is_open, 'line': line, 'open_count': open_count,
        'done_count': done_count, 'failed_count': failed_count,
        'in_zone': in_zone, 'alive': len(alive), 'downed': len(downed),
        'farthest_m': farthest_m, 'holding': holding,
        'seconds': seconds, 'frac': hold_t / EXIT_HOLD_SECONDS if holding else 0.0,
    }
    return {'missions': missions, 'exit': exit_info}


def _seat_order(players):
    """(index of the brother seated LEFT, index of the one seated RIGHT) from the option 'Sitzplatz' (A)"""
    if len(players) == 2 and getattr(players[1], 'brother', None) == _opt('seat', 'big'):
        return (1, 0)
    return (0, 1)


_CUE = {}


def _cue_frame(w, h, col):
    """soft inner edge glow in a brother's colour for one half of the picture: four thin strips [(surface, (x, y))]
    (cached; A)"""
    key = ('f', w, h, col)
    s = _CUE.get(key)
    if s is None:
        full = pygame.Surface((w, h), pygame.SRCALPHA)
        n = 24
        for i in range(n):
            a = int(150 * (1.0 - i / float(n)) ** 2.0)
            if a > 0:
                pygame.draw.rect(full, (col[0], col[1], col[2], a), (i, i, w - 2 * i, h - 2 * i), 1)
        s = _CUE[key] = [(full.subsurface(r).copy(), (r[0], r[1])) for r in
                         ((0, 0, w, n), (0, h - n, w, n), (0, n, n, h - 2 * n), (w - n, n, n, h - 2 * n))]
    return s


def _cue_tag(name, col):
    """big name tag for the moment the picture splits (cached; A)"""
    key = ('t', name, col)
    s = _CUE.get(key)
    if s is None:
        t = font(44).render(name.upper(), True, col)
        sh = font(44).render(name.upper(), True, (4, 6, 14))
        w, h = t.get_width() + 56, t.get_height() + 12
        s = pygame.Surface((w, h), pygame.SRCALPHA)
        pygame.draw.rect(s, (6, 8, 18, 205), (0, 0, w, h), 0, 10)
        pygame.draw.rect(s, (col[0], col[1], col[2], 230), (0, 0, w, h), 2, 10)
        s.blit(sh, (30, 8))
        s.blit(t, (28, 6))
        _CUE[key] = s
    return s


def _cross_sprite(col, big, pad):
    """crosshair / aim marker with a dark outline and a centre dot (cached; A). pad = gamepad variant (open ring)"""
    key = ('x', col, bool(big), bool(pad))
    s = _CUE.get(key)
    if s is None:
        k = 1.45 if big else 1.0
        R = int(round((9 if pad else 8) * k))            # ring radius
        g0, g1 = int(round(5 * k)), int(round(15 * k))   # tick from .. to
        th = 3 if not big else 4                         # line thickness
        c = g1 + 4
        s = pygame.Surface((2 * c + 1, 2 * c + 1), pygame.SRCALPHA)
        dark = (4, 6, 14, 235)
        ticks = (((c - g1, c), (c - g0, c)), ((c + g0, c), (c + g1, c)), ((c, c - g1), (c, c - g0)), ((c, c + g0), (c, c + g1)))
        if pad:                                          # diagonal ticks: reads differently from the mouse crosshair
            d0, d1 = int(g0 * 0.75), int(g1 * 0.75)
            ticks = tuple(((c + sx * d0, c + sy * d0), (c + sx * d1, c + sy * d1)) for sx, sy in ((-1, -1), (1, -1), (-1, 1), (1, 1)))
        pygame.draw.circle(s, dark, (c, c), R + 2, th + 3)
        for a, b in ticks:
            pygame.draw.line(s, dark, a, b, th + 3)
        pygame.draw.circle(s, dark, (c, c), 4 if not big else 5)
        pygame.draw.circle(s, col, (c, c), R + 1, th - 1)
        for a, b in ticks:
            pygame.draw.line(s, col, a, b, th - 1)
        pygame.draw.circle(s, (255, 255, 255), (c, c), 2 if not big else 3)
        _CUE[key] = s
    return s


def _gang_calm(n):
    """a member of a named gang (events_gangs.py) that is no target for auto-aim, drone or ally turret: the gang is
    neutral / warning and he is not fighting, or it is friendly (toll paid, or the brothers' side in the gang war)"""
    gg = getattr(n, 'gang', None)
    if not isinstance(gg, dict) or n.psycho or getattr(n, 'provoked', False):
        return False
    st = gg.get('state')
    return st != 'hostile' and (n.state != 'combat' or st == 'friendly')


def _keep_in_view(game, dt):
    """screen mode 'Nie geteilt': nobody can walk out of the shared picture - he is stopped softly at its edge"""
    if len(game.players) != 2 or len(game.views) != 1 or _screen_mode() != 'never' or game._cs.get('world') is not game.world:
        return                      # (the view still belongs to the previous floor until the first frame is drawn)
    _pan = getattr(game, 'cam_pan', (0.0, 0.0))
    if abs(_pan[0]) > 4 or abs(_pan[1]) > 4:
        return                      # Kamera-Schwenk ist Umsehen, kein Weglaufen: niemanden an den Rand schieben
    v = game.views[0]
    x0, x1, y0, y1 = v.camx + 26, v.camx + v.vw - 26, v.camy + 64, v.camy + v.vh - 30
    for p in game.players:
        nx, ny = min(max(p.x, x0), x1), min(max(p.y, y0), y1)
        if nx != p.x or ny != p.y:
            game._cs['edge'][p.idx] = game.total_time
            mx, my = (nx - p.x) * 0.5, (ny - p.y) * 0.5
            m = max(abs(mx), abs(my))
            if m > 12.0:                                  # soft stop only: never a jump, never through a wall
                mx, my = mx * 12.0 / m, my * 12.0 / m
            p.x, p.y = game.world.move(p.x, p.y, mx, my, p.r * 0.8)[:2]


_DRONE = {}


def _drone_sprite(color):
    """small hovering companion drone (mod 'drone'): (sprite, glow) cached per colour"""
    key = tuple(color)
    d = _DRONE.get(key)
    if d is None:
        s = pygame.Surface((22, 14), pygame.SRCALPHA)
        pygame.draw.line(s, (150, 160, 180), (1, 3), (8, 3), 1)
        pygame.draw.line(s, (150, 160, 180), (13, 3), (20, 3), 1)
        pygame.draw.line(s, (60, 66, 82), (4, 3), (7, 7), 2)
        pygame.draw.line(s, (60, 66, 82), (17, 3), (14, 7), 2)
        pygame.draw.ellipse(s, (38, 42, 56), (5, 5, 12, 8))
        pygame.draw.ellipse(s, (92, 100, 122), (6, 5, 10, 4))
        pygame.draw.rect(s, key, (9, 8, 4, 3))
        g = pygame.Surface((22, 14))
        pygame.draw.rect(g, key, (9, 8, 4, 3))
        pygame.draw.circle(g, tuple(c // 3 for c in key), (11, 9), 5)
        g.set_colorkey((0, 0, 0))
        d = _DRONE[key] = (s, g)
    return d


def _drone_pos(game, p):
    t = game.time
    return p.x + math.cos(t * 1.1 + p.idx * 2.4) * 24 - math.cos(p.ang) * 10, p.y - 4 + math.sin(t * 1.7 + p.idx) * 8


class View:
    # camx/camy/ox/vw/vh are LOGICAL world px (ox = x offset of this view inside the layers); z = zoom (screen px per
    # world px), sox = screen x of the view's left edge; vid = index of the player it follows (-1 = shared),
    # side = 0 left / 1 right half (-1 shared). World-anchored things on the ui layer: ((wx - camx) * z + sox, (wy - camy) * z)
    __slots__ = ('camx', 'camy', 'ox', 'vw', 'vh', 'vid', 'frame', 'glow', 'z', 'sox', 'side', 'tilt')


# =====================================================================================================
def _sek(v):
    return ('%.1f' % max(0.0, _finite(v))).replace('.', ',') + ' s'


def heal_truth(game, amount):
    """Echte Heilung je Bruder: gedeckelt, Liegende werden nicht geheilt.

    Rueckgabe (Text, Gesamt-LP).  Vorschau und Ausfuehrung (Obdachloser,
    Weihnachtsbaum) nutzen dieselbe Rechnung, damit "+10 LP beide" nicht
    auch dann versprochen wird, wenn einer voll ist oder liegt.
    """
    parts, total = [], 0
    for q in getattr(game, 'players', ()) or ():
        name = getattr(q, 'name', 'Bruder')
        if getattr(q, 'downed', False):
            parts.append('%s liegt (keine Heilung)' % name)
            continue
        hp = _finite(getattr(q, 'hp', 0))
        mx = max(1.0, _finite(getattr(q, 'maxhp', 100), 100.0))
        gain = int(round(max(0.0, min(float(amount), mx - hp))))
        total += gain
        parts.append('%s +%d LP%s' % (name, gain, ' (voll)' if gain <= 0 else ''))
    return ', '.join(parts), total


def apply_heal(game, amount):
    """Heilt nur Stehende, gedeckelt; gibt die echten LP zurueck."""
    total = 0.0
    for q in getattr(game, 'players', ()) or ():
        if getattr(q, 'downed', False):
            continue
        before = _finite(getattr(q, 'hp', 0))
        q.hp = min(max(1.0, _finite(getattr(q, 'maxhp', 100), 100.0)),
                   before + float(amount))
        total += q.hp - before
    return total


def _item_num(v):
    v = _finite(v)
    return str(int(round(v))) if abs(v - round(v)) < 0.05 else ('%.1f' % v).replace('.', ',')


def item_preview(p, key):
    """Echte Wirkung des gewaehlten Items -- HUD und Verbrauch, eine Quelle.

    Rueckgabe dict mit text (kurz, Panel), detail (vollstaendig),
    usable (darf verbraucht werden), heal/shield/buff_gain/clears.
    Frueher wurde Wirkungsloses verbraucht: Lebkuchen bei vollem Leben,
    Gluehwein/Stim als reines Auffrischen um Bruchteile einer Sekunde,
    und Gluehwein verkuerzte sogar den laengeren Barkeeper-Buff von
    30 s auf 20 s.  Die Anzeige versprach ausserdem die volle Heilung,
    auch wenn der Deckel fast alles verfallen liess.
    """
    name = D.ITEMS.get(key, {}).get('name', str(key or 'Item'))
    out = {'key': key, 'name': name, 'usable': False, 'text': '',
           'detail': '', 'heal': 0.0, 'shield': 0.0, 'buff_gain': 0.0,
           'buff_after': 0.0, 'clears': False}
    if key not in D.ITEMS:
        out['text'] = out['detail'] = 'Unbekanntes Item · bleibt'
        return out
    if getattr(p, 'downed', False):
        out['text'] = out['detail'] = 'Am Boden nicht nutzbar · bleibt'
        return out
    hp = _finite(getattr(p, 'hp', 0))
    mx = max(1.0, _finite(getattr(p, 'maxhp', 100), 100.0))
    missing = max(0.0, mx - hp)

    def heal_part(amount):
        gain = max(0.0, min(float(amount), missing))
        out['heal'] = gain
        if gain <= 0:
            return 'Leben voll'
        txt = '+%s LP' % _item_num(gain)
        if gain < float(amount) - 0.05:
            txt += ' (%s verfallen)' % _item_num(float(amount) - gain)
        return txt

    if key in ('medkit', 'cookie'):
        amount = D.BAL['heal_medkit'] if key == 'medkit' else D.BAL['heal_cookie']
        part = heal_part(amount)
        if out['heal'] <= 0:
            extra = ' · Rudi mag ihn' if key == 'cookie' else ''
            out['text'] = out['detail'] = '%s · bleibt%s' % (part, extra)
            return out
        out['usable'] = True
        out['text'] = part
        out['detail'] = '%s heilt %s (von %s LP)' % (name, part, _item_num(amount))
        return out
    if key == 'gluehwein':
        part = heal_part(D.BAL['heal_wine'])
        cur = max(0.0, _finite(getattr(p, 'buff_wine', 0)))
        after = max(cur, ITEM_WINE_SECONDS)
        gain = after - cur
        clears = bool(_finite(getattr(p, 'chill', 0)) > 0 or
                      _finite(getattr(p, 'freeze', 0)) > 0)
        out.update(buff_gain=gain, buff_after=after, clears=clears)
        bits = []
        if out['heal'] > 0:
            bits.append(part)
        if gain >= ITEM_BUFF_MIN_GAIN:
            bits.append('+40%% Schaden %ss%s' % (
                _item_num(after),
                '' if cur <= 0 else ' (+%ss)' % _item_num(gain)))
        elif cur > 0:
            bits.append('Buff laeuft noch %ss' % _item_num(cur))
        if clears:
            bits.append('taut Kaelte/Frost auf')
        if out['heal'] <= 0 and gain < ITEM_BUFF_MIN_GAIN and not clears:
            out['text'] = out['detail'] = ' · '.join(bits + ['bleibt'])
            return out
        out['usable'] = True
        out['text'] = ' · '.join(bits)
        out['detail'] = ('Gluehwein: %s · leicht wackelig, Buff wird nie '
                         'verkuerzt' % out['text'])
        return out
    if key == 'stim':
        cur = max(0.0, _finite(getattr(p, 'buff_stim', 0)))
        after = max(cur, ITEM_STIM_SECONDS)
        gain = after - cur
        out.update(buff_gain=gain, buff_after=after)
        if gain < ITEM_BUFF_MIN_GAIN:
            out['text'] = out['detail'] = ('Stim laeuft noch %ss · bleibt'
                                           % _item_num(cur))
            return out
        out['usable'] = True
        out['text'] = '+25%% Tempo, Faehigkeit x2 · %ss%s' % (
            _item_num(after), '' if cur <= 0 else ' (+%ss)' % _item_num(gain))
        out['detail'] = 'Stim: %s' % out['text']
        return out
    if key == 'shield':
        cur = max(0.0, _finite(getattr(p, 'shield', 0)))
        cap = float(D.BAL['shield_cell_cap'])
        gain = max(0.0, min(float(D.BAL['shield_cell']), cap - cur))
        out['shield'] = gain
        if gain <= 0:
            out['text'] = out['detail'] = ('Schild schon %s/%s · bleibt'
                                           % (_item_num(cur), _item_num(cap)))
            return out
        out['usable'] = True
        out['text'] = '+%s Schild (%s→%s)' % (_item_num(gain),
                                              _item_num(cur),
                                              _item_num(cur + gain))
        out['detail'] = 'Schildzelle: %s, Hoechstwert %s' % (out['text'],
                                                             _item_num(cap))
        return out
    if key in ('grenade', 'emp', 'molotov'):
        out['usable'] = True
        out['text'] = {
            'grenade': 'Wirft: Sprengung, Waende/Tueren weg',
            'emp': 'Wirft: Systeme 20s lahm, Generator 65 + 20s aus',
            'molotov': 'Wirft: Feuerteppich',
        }[key]
        out['detail'] = '%s: %s' % (name, D.ITEMS[key].get('desc', out['text']))
        return out
    if key == 'keycard':
        out['text'] = out['detail'] = 'E an verschlossener Tuer/Safe · bleibt'
        return out
    out['text'] = out['detail'] = D.ITEMS[key].get('desc', 'bleibt')
    return out


def ability_preview(game, p):
    """Echte Wirkung der Klassen-Faehigkeit -- HUD und Verbrauch.

    Frueher setzte use_ability die Abklingzeit, bevor es wusste, ob
    ueberhaupt etwas passiert: Nanowolke bei vollem Leben, Tarnfeld als
    Auffrischen um Bruchteile, Fernhack ohne Ziel/RAM (1,5 s Strafe).
    usable=False heisst jetzt: Druck wird erklaert, Abklingzeit bleibt.
    """
    cdef = getattr(p, 'cdef', None) or {}
    ab = cdef.get('ability')
    name = cdef.get('aname') or 'Fähigkeit'
    out = {'ability': ab, 'name': name, 'usable': False, 'text': name,
           'detail': '', 'heal': 0.0, 'revive': False, 'buff_gain': 0.0,
           'buff_after': 0.0, 'distance_m': 0.0, 'targets': 0,
           'end_x': _finite(getattr(p, 'x', 0)), 'end_y': _finite(getattr(p, 'y', 0)),
           'boss_bounce': False}
    if getattr(p, 'downed', False):
        out['text'] = '%s · am Boden' % name
        out['detail'] = '%s am Boden nicht nutzbar · keine Abklingzeit' % name
        return out
    ready_s, _frac = ability_seconds(p)
    if ready_s > 0:
        out['text'] = name
        out['detail'] = '%s noch %ss · Druck wird gepuffert' % (
            name, _item_num(math.ceil(ready_s)))
        return out
    if ab == 'hack':
        qh = game.quickhack_preview(p) if hasattr(game, 'quickhack_preview') else None
        if not qh:
            out['text'] = 'Fernhack · kein Ziel'
            out['detail'] = 'Fernhack: kein Ziel · keine Abklingzeit'
            return out
        qname = qh.get('qname') or name
        ram = format_ram(qh.get('ram', 0))
        if qh.get('state') == 'ready':
            out['usable'] = True
            out['text'] = '%s · RAM %s' % (qname, ram)
            out['detail'] = '%s auf %s · %s RAM' % (
                qname, qh.get('label') or 'Ziel', qh.get('cost'))
        elif qh.get('state') == 'unaffordable':
            out['text'] = '%s · RAM fehlt' % qname
            out['detail'] = ('%s: %s braucht %s RAM (hast %s) · '
                             'keine Abklingzeit' % (
                                 qname, qh.get('label') or 'Ziel',
                                 qh.get('cost'), ram))
        else:
            out['text'] = '%s · kein Ziel' % qname
            out['detail'] = ('%s: kein Ziel in Blickrichtung · '
                             'keine Abklingzeit' % qname)
        return out
    if ab == 'dash':
        a = _finite(getattr(p, 'ang', 0))
        x, y = out['end_x'], out['end_y']
        bosses = [n for n in (getattr(game, 'active', ()) or ())
                  if getattr(n, 'boss', False) and not getattr(n, 'dead', False)]
        world = getattr(game, 'world', None)
        for _ in range(ABILITY_DASH_STEPS):
            nx = x + math.cos(a) * ABILITY_DASH_STEP
            ny = y + math.sin(a) * ABILITY_DASH_STEP
            if any(math.hypot(n.x - nx, n.y - ny) < n.r + p.r for n in bosses):
                out['boss_bounce'] = True
                break
            if world is not None and hasattr(world, 'box_free') and \
                    not world.box_free(nx, ny, p.r * 0.8):
                break
            x, y = nx, ny
        out['end_x'], out['end_y'] = x, y
        dist = math.hypot(x - p.x, y - p.y)
        out['distance_m'] = dist / T
        targets = 0
        for n in getattr(game, 'active', ()) or ():
            if getattr(n, 'dead', False) or getattr(n, 'faction', '') == 'ally':
                continue
            px, py = n.x - p.x, n.y - p.y
            t = max(0.0, min(1.0, (px * (x - p.x) + py * (y - p.y)) /
                             (((x - p.x) ** 2 + (y - p.y) ** 2) or 1.0)))
            if math.hypot(p.x + (x - p.x) * t - n.x,
                          p.y + (y - p.y) * t - n.y) < 34 and \
                    not (getattr(n, 'st', {}) or {}).get('flee'):
                targets += 1
        out['targets'] = targets
        out['usable'] = True
        if out['boss_bounce']:
            out['text'] = '%s · Boss prallt' % name
            out['detail'] = ('%s prallt am Boss ab · Schutz %ss' % (
                name, _item_num(ABILITY_DASH_INVULN)))
        elif dist <= 0:
            out['text'] = '%s · Wand/Schutz' % name
            out['detail'] = ('%s: Wand direkt davor, kein Weg · '
                             'nur Schutz %ss' % (
                                 name, _item_num(ABILITY_DASH_INVULN)))
        else:
            out['text'] = '%s · %sm%s' % (
                name, _item_num(out['distance_m']),
                ' · %d Ziel' % targets if targets == 1 else
                ' · %d Ziele' % targets if targets else '')
            out['detail'] = ('%s: %sm, %d Schaden auf der Linie, '
                             'Schutz %ss' % (
                                 name, _item_num(out['distance_m']),
                                 ABILITY_DASH_DAMAGE,
                                 _item_num(ABILITY_DASH_INVULN)))
        return out
    if ab == 'charge':
        out['usable'] = True
        out['distance_m'] = D.BAL['charge_speed'] * ABILITY_CHARGE_SECONDS / T
        out['text'] = '%s · Wand/Gegner' % name
        out['detail'] = ('%s: %ss geradeaus, Waende/Tueren/Gegner, '
                         'Schutz %ss, laut' % (
                             name, _item_num(ABILITY_CHARGE_SECONDS),
                             _item_num(ABILITY_CHARGE_INVULN)))
        return out
    if ab == 'heal':
        amount = float(D.BAL['heal_ability'])
        bits, total, revive, burn = [], 0.0, False, False
        for o in getattr(game, 'players', ()) or (p,):
            if math.hypot(o.x - p.x, o.y - p.y) >= ABILITY_HEAL_RADIUS:
                bits.append('%s zu weit' % getattr(o, 'name', 'Bruder'))
                continue
            if getattr(o, 'downed', False):
                revive = True
                bits.append('%s steht mit %d%% auf' % (
                    getattr(o, 'name', 'Bruder'),
                    round(ABILITY_HEAL_REVIVE_FRAC * 100)))
                continue
            gain = max(0.0, min(amount, _finite(getattr(o, 'maxhp', 100), 100.0) -
                                _finite(getattr(o, 'hp', 0))))
            total += gain
            if gain > 0:
                bits.append('%s +%s LP' % (getattr(o, 'name', 'Bruder'),
                                           _item_num(gain)))
            if _finite(getattr(o, 'burn', 0)) > 0:
                burn = True
                bits.append('%s Brand aus' % getattr(o, 'name', 'Bruder'))
        out.update(heal=total, revive=revive)
        if total <= 0 and not revive and not burn:
            out['text'] = '%s · keine Wirkung' % name
            out['detail'] = ('%s: %s · keine Abklingzeit' % (
                name, ' · '.join(bits) if bits else 'niemand im Kreis'))
            return out
        out['usable'] = True
        if revive:
            out['text'] = '%s · Bruder auf' % name
        elif total > 0:
            out['text'] = '%s · +%s LP' % (name, _item_num(total))
        else:
            out['text'] = '%s · Brand aus' % name
        out['detail'] = '%s: %s' % (name, ' · '.join(bits))
        return out
    if ab == 'cloak':
        cur = max(0.0, _finite(getattr(p, 'cloak', 0)))
        after = max(cur, ABILITY_CLOAK_SECONDS)
        gain = after - cur
        out.update(buff_gain=gain, buff_after=after)
        if gain < ABILITY_BUFF_MIN_GAIN:
            out['text'] = '%s · läuft %ss' % (name, _item_num(cur))
            out['detail'] = ('%s laeuft noch %ss · Auffrischen gaebe '
                             'nur +%ss, keine Abklingzeit' % (
                                 name, _item_num(cur), _item_num(gain)))
            return out
        out['usable'] = True
        out['text'] = '%s · %ss%s' % (
            name, _item_num(after),
            '' if cur <= 0 else ' (+%ss)' % _item_num(gain))
        out['detail'] = ('%s: %ss unsichtbar/schneller, Gegner verlieren '
                         'dich, erster Treffer x3' % (name, _item_num(after)))
        return out
    if ab == 'nade':
        out['usable'] = True
        out['text'] = '%s · Sprengung' % name
        out['detail'] = '%s: Sprengladung, Waende/Tueren/Gruppen' % name
        return out
    if ab == 'gifts':
        out['usable'] = True
        out['text'] = '%s · 5+3' % name
        out['detail'] = ('%s: 5 Sprenggeschenke nach vorn, '
                         '3 Paeckchen hinter dich' % name)
        return out
    out['text'] = '%s · unbekannt' % name
    out['detail'] = '%s unbekannt · keine Abklingzeit' % name
    return out


def hostage_preview(game, obj):
    """Geisel: nur ein offener passender Auftrag zahlt und heilt."""
    mission = next((m for m in getattr(game, 'missions', ()) or ()
                    if m.get('type') == 'rescue' and not m.get('done')
                    and m.get('tag') == getattr(obj, 'tag', None)), None)
    if mission is None:
        return ('folgt dem Befreier · kein offener Rettungs-Auftrag, '
                'keine Belohnung')
    reward = MISSION_BASE_REWARD + MISSION_APPROACH_BONUS.get('sozial', 0)
    return ('folgt dem Befreier · Auftrag sozial geloest: +%d Cr, '
            'Stehende +%d%% LP' % (reward, 6))


def hobo_preview(game, p, obj):
    """Obdachloser: einmal Hilfe, kein Heil-Farm, kein Kauf ohne Wirkung.

    Rueckgabe (Text, darf_kaufen).  Frueher konnte man endlos 10 Cr
    spenden und jedes Mal +10 LP fuer beide bekommen -- auch fuer einen
    liegenden Bruder und mit schon bekanntem Geheimraum.
    """
    if getattr(obj, 'helped', False):
        return 'schon geholfen · nur reden, kostet nichts', False
    heal, total = heal_truth(game, HOBO_HEAL)
    secret = not getattr(game, 'secret_shown', False)
    if total <= 0 and not secret:
        return ('kein Kauf: niemand braucht Heilung und der Geheimraum '
                'ist schon auf der Karte'), False
    credits = int(_finite(getattr(game, 'credits', 0)))
    if (getattr(p, 'items', {}) or {}).get('cookie'):
        cost = 'verbraucht 1 Lebkuchen'
    elif credits < HOBO_PRICE:
        return ('fehlen %d Cr (hast %d) · %s' % (HOBO_PRICE - credits,
                                                  credits, heal)), False
    else:
        cost = '-%d Cr (danach %d)' % (HOBO_PRICE, credits - HOBO_PRICE)
    tip = ('Geheimraum-Tipp auf die Karte (M)' if secret
           else 'Geheimraum schon auf der Karte')
    return '%s · %s · %s · nur einmal' % (cost, heal, tip), True


def objective_approach(p, obj):
    """Weg, den E an Safe/Mainframe wirklich bucht -- eine Quelle.

    Frueher bekam auch das laute Safe-Knacken den Leise-Bonus, weil
    open_safe nur 'nicht Hacker' sah; Vorschau und Buchung teilen sich
    jetzt diese Rechnung.
    """
    if getattr(p, 'cls', '') == 'hacker':
        return 'hack'
    if getattr(obj, 'kind', '') == 'safe' and not (getattr(p, 'items', {}) or {}).get('keycard'):
        return 'gewalt'
    return 'leise'


def objective_prop_preview(game, p, obj):
    """(Text, darf_ausloesen) fuer Safe/Mainframe vor dem Druck.

    Frueher stand da nur 'ALARM + Laerm · 25-50 Cr' bzw. 'Auftrag
    fertig, danach ALARM': Auftragsweg und Belohnung, Trace-/Alarm-
    Folge, Laermradius beim Knacken und der Mainframe ohne offenen
    Auftrag (nur Alarm, keine Belohnung) blieben unsichtbar.
    """
    kind = getattr(obj, 'kind', '')
    approach = objective_approach(p, obj)
    reward = MISSION_BASE_REWARD + MISSION_APPROACH_BONUS.get(approach, 0)
    mission = next((m for m in getattr(game, 'missions', ()) or ()
                    if not m.get('done')
                    and m.get('tag') == getattr(obj, 'tag', None)), None)
    alarm_now = max(0.0, _finite(getattr(game, 'alarm', 0.0)))
    parts = []
    if kind == 'safe':
        if approach == 'hack':
            parts.append('leise, keine Karte noetig')
        elif approach == 'leise':
            parts.append('verbraucht 1 Karte (hast %d), leise'
                         % int((getattr(p, 'items', {}) or {}).get('keycard', 0) or 0))
        else:
            parts.append('laut: Geraeusch %dpx waehrenddessen'
                         % SAFE_CRACK_NOISE_RADIUS)
        parts.append('Beute %d-%d Cr liegt dann da (aufsammeln)' % SAFE_CREDITS)
    if mission is None:
        if kind == 'mainframe':
            return ('kein offener Auftrag dazu: kein Ausloesen, '
                    'kein Alarm, keine Belohnung'), False
        parts.append('kein offener Auftrag dazu')
    else:
        parts.append("Auftrag '%s' fertig (%s, +%d Cr)"
                     % (mission.get('title', 'Auftrag'), approach, reward))
    if approach == 'hack':
        ev = getattr(game, 'events', None)
        trace = getattr(ev, 'trace', None)
        if trace is None:
            parts.append('Trace -10')
        else:
            trace = max(0.0, _finite(trace))
            parts.append('Trace %d -> %d' % (round(trace),
                                             round(max(0.0, trace - 10.0))))
    elif approach == 'leise' and kind == 'safe':
        parts.append('Alarm %ss -> %ss' % (_sek(alarm_now).replace(' s', ''),
                                            _sek(max(0.0, alarm_now - 4.0)).replace(' s', '')))
    if kind == 'mainframe' or approach == 'gewalt':
        npcs = getattr(game, 'npcs', None)
        if npcs is None:
            who = 'Konzernwachen in %dpx alarmiert' % ALARM_ALERT_RADIUS
        else:
            n = sum(1 for q in npcs
                    if not getattr(q, 'dead', False)
                    and getattr(q, 'faction', '') == 'corp'
                    and math.hypot(_finite(getattr(q, 'x', 0.0)) - _finite(getattr(obj, 'x', 0.0)),
                                   _finite(getattr(q, 'y', 0.0)) - _finite(getattr(obj, 'y', 0.0)))
                    < ALARM_ALERT_RADIUS)
            who = '%d Konzernwache(n) in %dpx alarmiert' % (n, ALARM_ALERT_RADIUS)
        extra = ' (frisst den Leise-Alarmbonus)' if kind == 'mainframe' and approach == 'leise' else ''
        parts.append('danach ALARM %s, %s%s' % (_sek(ALARM_SECONDS), who, extra))
    if kind == 'mainframe':
        parts.append('keine Beute-Credits')
    return ' · '.join(parts), True


def vending_preview(credits, obj):
    """Chancen des Verkaufsautomaten vor dem Zahlen (Pool = Ausfuehrung)."""
    credits = int(_finite(credits))
    if not machine_cash_left(obj):
        return 'leer · Zerstoeren gibt 0 Cr'
    odds = ('Medkit/Lebkuchen je 20%, Granate/EMP/Molotow/'
            'Gluehwein/Stim/Schild je 10%')
    if credits < VENDING_PRICE:
        return ('fehlen %d Cr (hast %d) · %s · Zerstoeren '
                'stattdessen %d-%d Cr'
                % ((VENDING_PRICE - credits, credits, odds)
                   + MACHINE_DESTRUCTION_CREDITS))
    return ('%s · danach %d%% leer · hast %d Cr · Zerstoeren '
            'stattdessen %d-%d Cr'
            % ((odds, round(VENDING_EMPTY_CHANCE * 100), credits)
               + MACHINE_DESTRUCTION_CREDITS))


def door_lock_action(p):
    """Verriegelte Tuer ehrlich: (Label, Haltezeit, Weg).

    Netzlaeufer hackt schnell, Karte oeffnet stehend sofort und
    wird verbraucht, sonst Schloss knacken (lockpick_hold). Wer
    geduckt ist, knackt auch mit Karte und spart sie -- Zeit und
    Klick-Laerm statt Verbrauch, die Wahl steht im Prompt.
    """
    if getattr(p, 'cls', '') == 'hacker':
        return ('Tür hacken', D.BAL['hacker_door_hold'], 'hack')
    if (getattr(p, 'items', {}) or {}).get('keycard') \
            and not getattr(p, 'sneaking', False):
        return ('Mit Schlüsselkarte öffnen', 0, 'karte')
    return ('Schloss knacken', D.BAL['lockpick_hold'], 'knacken')


def interact_desc(game, p, kind, obj, label='', hold=0.0):
    """Was E wirklich tut: Kosten, Folge, Dauer, Tausch -- vor dem Druck.

    Frueher stand am Prompt nur das Label; dass der Safe-Knacker Alarm
    ausloest, die Karte verbraucht wird, der Automat danach leer sein
    kann oder eine zweite Waffe die alte fallen laesst, erfuhr man erst
    hinterher.  Zahlen kommen aus denselben Konstanten wie do_interact.
    """
    credits = int(_finite(getattr(game, 'credits', 0)))
    parts = []
    if kind == 'revive':
        frac = _finite(_assist().get('revive_frac', 0.4), 0.4)
        parts.append('%s steht mit %d%% Leben auf' % (getattr(obj, 'name', 'Bruder'),
                                                      round(frac * 100)))
    elif kind == 'door':
        _lab, _hold, _weg = door_lock_action(p)
        if _weg == 'hack':
            parts.append('leise, keine Karte noetig')
        elif _weg == 'knacken':
            _karten = int((getattr(p, 'items', {}) or {}).get('keycard', 0) or 0)
            parts.append('%s s halten · Klick alle %s s bis %d px '
                         '(Kopf drehen) · keine Karte verbraucht%s'
                         % (_sek(D.BAL['lockpick_hold']),
                            _sek(D.BAL['lockpick_click_every']),
                            int(D.BAL['lockpick_noise']),
                            ' (hast %d, stehend sofort)' % _karten
                            if _karten else ''))
        else:
            parts.append('verbraucht 1 Schluesselkarte (hast %d) · '
                         'geduckt knacken spart sie'
                         % int((getattr(p, 'items', {}) or {}).get('keycard', 0) or 0))
    elif kind == 'door_open':
        parts.append('%s s halten · nur bis %d px hörbar (Kopf '
                     'drehen) · fällt nach %d s zu, offen = Spur'
                     % (_sek(D.BAL['door_sneak_hold']),
                        int(D.BAL['door_sneak_noise']),
                        int(D.BAL['door_open_hold'])))
    elif kind == 'door_close':
        parts.append('%s s halten · leise zu, Spur weg · sonst '
                     'fällt sie mit Knall bis %d px zu'
                     % (_sek(D.BAL['door_close_hold']),
                        int(D.BAL['door_close_noise'])))
    elif kind == 'window_climb':
        parts.append('%s s halten · nur bis %d px hörbar (Kopf '
                     'drehen) · offen = Spur, Patrouillen suchen '
                     'dort · stehend E schließt später wieder'
                     % (_sek(D.BAL['window_climb_hold']),
                        int(D.BAL['window_open_noise'])))
    elif kind == 'window_through':
        parts.append('%s s halten · nur bis %d px hörbar · '
                     'Fenster bleibt offen (Spur)'
                     % (_sek(D.BAL['window_through_hold']),
                        int(D.BAL['window_open_noise'])))
    elif kind == 'window_close':
        parts.append('%s s halten · Spur weg · geduckt E steigt '
                     'stattdessen durch'
                     % _sek(D.BAL['window_close_hold']))
    elif kind == 'window_blocked':
        parts.append('andere Seite versperrt · erst Platz '
                     'schaffen oder anderen Weg nehmen')
    elif kind == 'hide_enter':
        _noise = D.BAL['hide_enter_noise'] * (
            D.BAL['hide_sneak_noise_mult']
            if getattr(p, 'sneaking', False) else 1.0)
        _seen = []
        if game is not None and hasattr(game, 'hideout_witnesses'):
            try:
                _seen = game.hideout_witnesses(p, obj)
            except Exception:
                _seen = []
        parts.append('Deckel/Tür bis %d px hörbar · '
                     'drinnen unsichtbar, aber keine Waffe/Item · %s'
                     % (int(_noise),
                        'ACHTUNG: %d Zeuge(n) sehen dich - Versteck '
                        'wird bekannt' % len(_seen) if _seen
                        else 'niemand sieht dich gerade'))
    elif kind == 'hide_exit':
        _known = _status_secs(getattr(obj, 'hide_known_t', 0.0)) > 0
        parts.append('bis %d px hörbar · %s'
                     % (int(D.BAL['hide_exit_noise']),
                        'Versteck ist bekannt - Sucher kommen her'
                        if _known else
                        'ungesehen bleibst du versteckt, bis du '
                        'rausgehst'))
    elif kind == 'hide_occupied':
        parts.append('besetzt - nur ein Bruder pro Versteck')
    elif kind in ('stash', 'stash_out'):
        _st = getattr(obj, 'stash', None)
        if kind == 'stash_out':
            _what = ('Leiche' if _st and _st[0] == 'body'
                     else 'Bewusstloser')
            parts.append('%s liegt drinnen · Deckel bis %d px '
                         'hörbar · danach liegt er wieder offen '
                         'und kann entdeckt werden'
                         % (_what, int(D.BAL['stash_out_noise'])))
        else:
            _seen = []
            if game is not None and hasattr(game,
                                            'hideout_witnesses'):
                try:
                    _seen = game.hideout_witnesses(p, obj)
                except Exception:
                    _seen = []
            parts.append('Deckel bis %d px hörbar · drinnen keine '
                         'Entdeckung/Wachrütteln, Versteck dann '
                         'besetzt · Gefesselte rufen gedämpft '
                         '(bis %d px Suche), wach ungefesselt '
                         'bricht er aus · %s'
                         % (int(D.BAL['stash_noise']),
                            int(D.BAL['stash_shout_noise']),
                            'ACHTUNG: %d Zeuge(n) sehen dich - '
                            'Versteck wird bekannt' % len(_seen)
                            if _seen else
                            'niemand sieht dich gerade'))
    elif kind in ('lamp_off', 'lamp_on'):
        if kind == 'lamp_off':
            parts.append('%s s halten · Klick nur bis %d px '
                         '(Kopf drehen) · dunkel schuetzt, aber '
                         'aus = Spur: Patrouille sucht dort und '
                         'schaltet wieder ein · Ausschiessen '
                         'knallt bis %d px, bleibt dann dunkel'
                         % (_sek(D.BAL['lamp_switch_hold']),
                            int(D.BAL['lamp_switch_noise']),
                            int(D.BAL['lamp_break_noise'])))
        else:
            parts.append('%s s halten · Licht an, Spur weg'
                         % _sek(D.BAL['lamp_switch_hold']))
    elif kind == 'pickup':
        parts.append(pickup_truth(game, p, obj))
    elif kind == 'prop':
        k = getattr(obj, 'kind', '')
        if getattr(obj, 'ev_use', None) == 'slot':
            try:
                import events as _ev
                plays = getattr(getattr(game, 'events', None), 'slot_left', _ev.SLOT_PLAYS)
                parts.append(_ev.slot_preview(credits, plays))
            except Exception:
                parts.append('Einsatz weg, Gewinn zufaellig (Niete moeglich)')
        elif getattr(obj, 'ev_use', None) == 'fortress_cell':
            ev_ = getattr(game, 'events', None)
            if ev_ is not None and hasattr(ev_, 'terminal_preview'):
                parts.append(ev_.terminal_preview(obj, p))
            else:
                parts.append('befreit Cyberpsychos, Risiko steht im Label')
        elif k in ('safe', 'mainframe'):
            parts.append(objective_prop_preview(game, p, obj)[0])
        elif k == 'terminal':
            ev_ = getattr(game, 'events', None)
            if ev_ is not None and hasattr(ev_, 'terminal_preview'):
                parts.append(ev_.terminal_preview(obj, p))
            elif getattr(obj, 'hack_looted', False):
                parts.append('Daten schon weg (0 Cr) · Kameras/Geschuetze aus, Geheimraum auf Karte')
            else:
                parts.append('%d-%d Cr, Kameras/Geschuetze aus, Geheimraum auf Karte'
                             % TERMINAL_CREDITS)
        elif k == 'vending':
            parts.append(vending_preview(credits, obj))
        elif k == 'atm':
            if not machine_cash_left(obj):
                parts.append('leer · Zerstoeren gibt 0 Cr')
            elif getattr(p, 'cls', '') == 'hacker':
                parts.append('leise · %d Cr, danach leer · Zerstoeren stattdessen %d-%d Cr'
                             % ((ATM_CREDITS['hacker'],)
                                + MACHINE_DESTRUCTION_CREDITS))
            else:
                parts.append('VERBRECHEN (Fahndung) · %d Cr, danach leer'
                             ' · Zerstoeren stattdessen %d-%d Cr'
                             % ((ATM_CREDITS['crack'],)
                                + MACHINE_DESTRUCTION_CREDITS))
        elif k == 'xmas_tree':
            if getattr(obj, 'used', False):
                ev_ = getattr(game, 'events', None)
                if ev_ is not None and not getattr(ev_, 'blessed', 0) and not getattr(ev_, 'boss_floor', False):
                    import events as _ev
                    downed = [getattr(q, 'name', 'Bruder')
                              for q in (getattr(game, 'players', ()) or ())
                              if getattr(q, 'downed', False)]
                    parts.append(_ev.bless_preview(credits,
                                                   ev_.price('bless'),
                                                   downed))
                else:
                    parts.append('Segen schon aktiv oder hier nicht möglich')
            else:
                heal, _total = heal_truth(game, TREE_HEAL)
                gifts = ('1 zufaellige Waffe + 1 Lebkuchen'
                         if len(getattr(game, 'players', ()) or ()) < 2 else
                         '1 zufaellige Waffe, 1 Medkit/Schild/Gluehwein, '
                         '1 Lebkuchen')
                parts.append('%s · Geschenke: %s' % (heal, gifts))
    elif kind == 'surrender':
        _plan = game.surrender_plan(p, obj) if game is not None \
            and hasattr(game, 'surrender_plan') else None
        parts.append('Ruf bis %d px (Patrouillen suchen am Ort) · '
                     'Waffe fällt, Hände hoch %d s unbewacht '
                     '(bewacht steht die Zeit) · geduckt E '
                     'fesselt ihn dann, danach Verhör · neue '
                     'eigene Leute retten ihn · Weggehen lässt '
                     'ihn fliehen/suchen%s'
                     % (int(D.BAL['surrender_noise']),
                        int(D.BAL['surrender_s']),
                        ' · eigene Leute sehen zu: nur verwundet '
                        'und langsamer' if _plan and _plan[2] else ''))
    elif kind == 'surrender_blocked':
        parts.append('eigene Leute in Sicht geben ihm Mut · erst '
                     'isolieren, ablenken oder verwunden (unter '
                     '%d%% Leben gibt er auch so auf, langsamer)'
                     % int(D.BAL['surrender_lowhp_frac'] * 100))
    elif kind == 'bind':
        _plan = game.bind_plan(p, obj) if game is not None \
            and hasattr(game, 'bind_plan') else None
        _dur = _plan[1] if _plan else D.BAL['bind_s']
        parts.append('Rascheln bis %d px (Kopf drehen) · dann %d s '
                     'gefesselt, keine Bewegung/Meldung · wach ruft '
                     'er alle %d s laut (bis %d px Suche) · eigene '
                     'Fraktion löst die Fesseln · stehend E zieht '
                     'stattdessen'
                     % (int(D.BAL['bind_noise']), int(round(_dur)),
                        int(D.BAL['bind_struggle_every']),
                        int(D.BAL['bind_shout_noise'])))
    elif kind == 'interrogate':
        _plan = game.interrogate_plan(p, obj) if game is not None \
            and hasattr(game, 'interrogate_plan') else None
        _noise = int(round(_plan[1])) if _plan else int(D.BAL['interrogate_noise'])
        _robot = bool(_plan and _plan[2])
        _card = bool(_plan and _plan[3])
        parts.append('Stimmen bis %d px (Patrouillen suchen am '
                     'Ort) · danach %s%d s durch Wände markiert%s '
                     '· einmal je Person · danach löst geduckt E '
                     'die Fesseln · stehend E zieht stattdessen'
                     % (_noise,
                        'Kameras/Geschütze + Leute ' if _robot or getattr(obj, 'faction', '') in ('corp', 'law') else 'seine Leute ',
                        int(D.BAL['interrogate_intel_s']),
                        ' · Schlüsselkarte' if _card else ''))
    elif kind == 'unbind':
        parts.append('Fesseln lösen · danach wacht er normal auf/'
                     'sucht den Ort ab · stehend E zieht den '
                     'Gefesselten stattdessen')
    elif kind == 'bind_blocked':
        parts.append('eingefroren - Fesseln erst nach dem Auftauen · '
                     'stehend E zieht den Körper')
    elif kind in ('drag', 'drag_drop'):
        bal = D.BAL
        if kind == 'drag_drop':
            parts.append('Körper bleibt hier liegen')
        else:
            parts.append('nur %d%% Tempo, keine Waffe/Item, '
                         'Schleifen bis %d px hörbar'
                         % (round(bal['drag_speed_mult'] * 100),
                            int(bal['drag_noise_radius'])))
            if kind == 'drag' and isinstance(obj, dict) \
                    and obj.get('found'):
                parts.append('schon entdeckt - bleibt entdeckt')
            if kind == 'drag' and not isinstance(obj, dict) \
                    and getattr(obj, 'bound_t', 0) > 0:
                parts.append('gefesselt: Ziehen weckt nicht schneller, '
                             'geduckt E löst die Fesseln')
            elif kind == 'drag' and not isinstance(obj, dict) \
                    and getattr(obj, 'sleep', 0) > 0:
                parts.append('Schlafende wachen beim Ziehen schneller '
                             'auf · geduckt E fesselt stattdessen')
    elif kind == 'npc':
        k = getattr(obj, 'kind', '')
        ev_ = getattr(game, 'events', None)
        if k not in ('hostage', 'hobo', 'reindeer') and ev_ is not None and hasattr(ev_, 'npc_preview'):
            try:
                txt = ev_.npc_preview(obj, p, label)
            except Exception:
                txt = ''
            if txt:
                parts.append(txt)
                if hold and hold > 0:
                    parts.append('Dauer %s' % _sek(hold))
                return ' · '.join(x for x in parts if x)
        if k == 'hostage':
            parts.append(hostage_preview(game, obj))
        elif k == 'hobo':
            parts.append(hobo_preview(game, p, obj)[0])
        elif k == 'reindeer':
            if (getattr(p, 'items', {}) or {}).get('cookie'):
                parts.append('verbraucht 1 Lebkuchen · Rudi kaempft mit '
                             'Knueppel mit und folgt dem Fuetternden')
            else:
                parts.append('ohne Lebkuchen passiert nichts '
                             '(kein Verbrauch)')
        elif 'Cr' in label:
            parts.append('hast %d Cr%s' % (credits, '' if credits >= _label_price(label)
                                            else ' · fehlen %d' % (_label_price(label) - credits)))
        else:
            parts.append('nur reden, kostet nichts')
    if hold and hold > 0:
        parts.append('Dauer %s' % _sek(hold))
    return ' · '.join(x for x in parts if x)


def _label_price(label):
    import re
    m = re.search(r'(\d+)\s*Cr', label or '')
    return int(m.group(1)) if m else 0


def _has_mod(p, mod):
    mods = getattr(p, 'mods', None)
    if mods is not None:
        return mod in mods
    has = getattr(p, 'has', None)
    return bool(has(mod)) if callable(has) else False


def ammo_gains(p):
    """Echte Munitions-Zuwaechse je Waffe: [(gun, gain, vorher, nachher)].

    Einzige Rechnung fuer Munitions-Pickup-Vorschau und give_ammo:
    40 % der Maximalmunition je Waffe (60 % mit Mag-Schmied), gedeckelt
    auf das Doppelte.  Waffen mit unendlicher Munition und volle Waffen
    tauchen nicht auf -- sie bekommen ehrlich nichts.
    """
    out = []
    for gun in getattr(p, 'guns', None) or []:
        if not isinstance(gun, dict):
            continue
        w = D.WEAPONS.get(gun.get('key'), {})
        mx, cur = w.get('ammo'), gun.get('ammo')
        if cur is None or not mx:
            continue
        cur = _finite(cur)
        add = int(mx * (0.6 if _has_mod(p, 'ammo') else 0.4))
        after = min(mx * 2, cur + add)
        gain = int(round(after - cur))
        if gain > 0:
            out.append((gun, gain, int(round(cur)), int(round(after))))
    return out


def pickup_preview(game, p, pk):
    """(Text, wirkt) fuer ein Pickup -- Vorschau und Kauf dieselbe Quelle.

    Frueher wurde Wirkungsloses verbraucht oder sogar verkauft: die
    gleiche Pistole (Munition unendlich) gab nichts, gleiche Nahkampf-
    waffe und volle Munition zeigten trotzdem einen Preis, ein leerer
    Tausch verschwand statt zu fallen, Mag-Schmied-Bonus fehlte in der
    Zahl und ein Doppel-Mod versprach einen anderen, auch wenn gar
    keiner mehr uebrig war.  wirkt=False heisst: bleibt liegen, 0 Cr.
    """
    if not isinstance(pk, dict):
        return '', False
    k = pk.get('kind')
    credits = int(_finite(getattr(game, 'credits', 0)))
    price = int(_finite(pk.get('price', 0)))
    parts, wirkt = [], True
    if k in D.WEAPONS:
        w = D.WEAPONS[k]
        parts.append(w.get('desc', ''))
        parts.append(D.dtype_truth(w.get('dtype')))
        if w.get('melee'):
            if getattr(p, 'melee', 'fist') == k:
                parts.append('hast du schon')
                wirkt = False
            elif getattr(p, 'melee', 'fist') != 'fist':
                parts.append('tauscht gegen %s (faellt hier)'
                             % D.WEAPONS[p.melee]['name'])
        else:
            guns = [g for g in (getattr(p, 'guns', None) or [])
                    if isinstance(g, dict)]
            same = next((g for g in guns if g.get('key') == k), None)
            ammo = pk.get('ammo')
            if same is not None:
                if same.get('ammo') is None:
                    parts.append('gleiche Waffe, Munition unendlich: '
                                 'keine Wirkung')
                    wirkt = False
                else:
                    gain = int(int(_finite(ammo)) *
                               (D.BAL['ammo_gain_mult'] if _has_mod(p, 'ammo') else 1))
                    if gain <= 0:
                        parts.append('gleiche Waffe ohne Munition: '
                                     'keine Wirkung')
                        wirkt = False
                    else:
                        parts.append('gleiche Waffe: +%d Munition (%d→%d)%s'
                                     % (gain, int(_finite(same['ammo'])),
                                        int(_finite(same['ammo'])) + gain,
                                        ' inkl. Mag-Schmied'
                                        if _has_mod(p, 'ammo') else ''))
            else:
                if len(guns) >= 2:
                    gi = int(_finite(getattr(p, 'gi', 0)))
                    cur = guns[gi] if 0 <= gi < len(guns) else guns[0]
                    cur_name = D.WEAPONS.get(cur.get('key'), {}).get(
                        'name', 'aktuelle Waffe')
                    if cur.get('ammo') is None:
                        parts.append('tauscht gegen %s (faellt hier, '
                                     'Munition unendlich)' % cur_name)
                    elif _finite(cur.get('ammo')) > 0:
                        parts.append('tauscht gegen %s (faellt hier mit '
                                     '%d Schuss)'
                                     % (cur_name, int(_finite(cur['ammo']))))
                    else:
                        parts.append('tauscht gegen %s (leer, verschwindet '
                                     'statt zu fallen)' % cur_name)
                elif guns:
                    parts.append('wird aktive 2. Waffe')
                else:
                    parts.append('wird aktive Waffe')
                parts.append('Munition unendlich' if ammo is None
                             else '%d Schuss dabei' % int(_finite(ammo)))
    elif k == 'mod':
        mk = pk.get('mod')
        if mk not in D.MODS:
            parts.append('unbekannter Mod: keine Wirkung')
            wirkt = False
        else:
            parts.append(D.MODS[mk].get('desc', ''))
            solo_brother = (mk == 'brother' and
                            int(_finite(getattr(game, 'n_players', 1), 1)) < 2)
            if mk in (getattr(p, 'mods', None) or []) or solo_brother:
                pool = [q for q in D.MODS
                        if q not in (getattr(p, 'mods', None) or [])
                        and not (q == 'brother' and
                                 int(_finite(getattr(game, 'n_players', 1),
                                             1)) < 2)]
                if pool:
                    parts.append('%s: wird zufaelliger anderer Mod '
                                 '(aus %d uebrigen)'
                                 % ('hast du schon' if not solo_brother
                                    else 'solo nutzlos', len(pool)))
                else:
                    parts.append('kein anderer Mod mehr uebrig: '
                                 'keine Wirkung')
                    wirkt = False
            if wirkt and pk.get('bm'):
                # Schwarzmarkt: eins pro Ebene -- der Kauf packt das
                # andere Implantat weg.  Das stand frueher nur im
                # Toast DANACH; die Entscheidung braucht es vorher,
                # mit dem Namen des verlorenen Implantats.
                others = [D.MODS[q['mod']]['name']
                          for q in (getattr(game, 'pickups', None) or [])
                          if isinstance(q, dict) and q is not pk
                          and q.get('bm') and q.get('mod') in D.MODS]
                if others:
                    parts.append('Schwarzmarkt: Kauf packt %s weg '
                                 '(eins pro Ebene, danach nicht mehr '
                                 'kaufbar)' % ' + '.join(others))
                else:
                    parts.append('Schwarzmarkt: letztes Implantat '
                                 'dieser Ebene')
    elif k == 'ammo':
        gains = ammo_gains(p)
        if gains:
            parts.append(', '.join(
                '%s +%d (%d→%d)' % (D.WEAPONS[g['key']]['name'], gain,
                                    before, after)
                for g, gain, before, after in gains))
        else:
            parts.append('alle Waffen voll oder unendlich: keine Wirkung')
            wirkt = False
    elif k in D.ITEMS:
        parts.append(D.ITEMS[k].get('desc', ''))
        have = int((getattr(p, 'items', None) or {}).get(k, 0) or 0)
        parts.append('hast schon %d, danach %d' % (have, have + 1)
                     if have else 'danach 1 im Inventar')
    else:
        parts.append('keine Wirkung')
        wirkt = False
    if not wirkt:
        parts.append('kein Kauf: bleibt liegen, 0 Cr')
    elif price:
        if price > credits:
            parts.append('fehlen %d Cr (hast %d)' % (price - credits, credits))
        else:
            parts.append('danach %d Cr uebrig' % (credits - price))
    return ' · '.join(x for x in parts if x), wirkt


def pickup_truth(game, p, pk):
    """Preis, Munition, Tausch und Doppel-Mod ehrlich vor dem Aufheben."""
    return pickup_preview(game, p, pk)[0]


class Game:
    def __init__(self, cfg_players, mgr, seed=None):
        self.mgr = mgr
        self.seed = seed if seed is not None else random.randrange(1 << 30)
        self.rng = random.Random(self.seed)
        self.n_players = len(cfg_players)
        self.players = [Player(self, i, c) for i, c in enumerate(cfg_players)]
        self.credits = getattr(D, 'START_CREDITS', 30)
        self.solo = self.n_players == 1
        self.chips_max = 3 if self.solo else getattr(D, 'CHIPS_MAX', 2)  # solo: one extra chip, nobody can pick you up
        self.continues = self.chips_max
        self.setbacks = 0                 # B6: how often the run was thrown back one floor
        self.chip_bought = False          # B6: the one purchasable chip of this run is gone
        self.no_offer = set()             # B6: floors replayed after a setback (their campfire gives no second mod)
        self.floor = 0
        self.time = 0.0
        self.total_time = 0.0
        self.total_kills = 0
        self.total_credits = 0
        self._magnet_frac = 0.0   # Rest-Cent des Geldmagneten (+25% exakt)
        self.approach_counts = {}
        self.last_approach = ''
        self.weather = Weather(self.rng)
        try:
            import settings as _settings
            self.season_mode=(cfg_players[0].get('season') if cfg_players else None) or _settings.get('season','dynamic')
            self.graphics=_settings.graphics()
        except Exception:
            self.season_mode='dynamic'; self.graphics={}
        self.split = False
        self.views = []
        self.result = None
        self.xmas = False
        try:
            import datetime
            d = datetime.date.today()
            self.xmas = d.month == 12 and 20 <= d.day <= 27
        except Exception:
            pass
        for sz in (11, 12, 13, 14, 15):
            text_surf('0', sz)
        # --- extension points (round 2): other modules register callables here instead of editing shared functions
        self.zoom = _default_zoom()       # A: camera zoom the players chose (settings.json); 1.0 = old wide view
        self.indoor = False               # D: set per floor in load_floor; True = no sky weather
        self.update_hooks = []            # fn(game, dt), called every frame in update() after the weather
        self.floor_hooks = []             # fn(game), called at the end of load_floor()
        self.draw_hooks = {'ground': [], 'top': []}   # fn(game, view): after the floor / after all actors of a view
        self.soundscape = None
        try:
            import soundscape
            self.soundscape = soundscape.Soundscape(self)
        except Exception as e:  # pragma: no cover
            print('soundscape missing:', e)
        # optional extension modules; each has attach(game) and registers its hooks there
        for modname in ('combat_fx', 'events', 'districts', 'stadtleben', 'direktor', 'atmosphaere'):
            if not os.path.exists(os.path.join(os.path.dirname(os.path.abspath(__file__)), modname + '.py')):
                continue
            try:
                __import__(modname).attach(self)
            except Exception as e:
                print('extension %s failed to attach: %r' % (modname, e))
        self.load_floor(1)

    # ------------------------------------------------------------------ setup
    def register_prop(self, p, nudge=False):
        """Give a prop its exact footprint in the world (single entry point).

        Level props and dynamic props (slot machine, gang hangout, fortress
        decor) all go through here, so none of them is secretly walk-through
        and destruction can remove exactly what was registered.
        """
        if p not in self.props:
            self.props.append(p)
        if not p.blocking or p.footprint is None:
            return p
        tx, ty = int(p.x // T), int(p.y // T)
        cells = [(tx, ty)]
        if p.kind in ('car', 'mainframe'):
            cells = [(int(p.x / T - 0.5), ty), (int(p.x / T + 0.5), ty)]
        cells = [c for c in cells
                 if 0 <= c[0] < self.world.w and 0 <= c[1] < self.world.h
                 and not self.world.solid(*c)]
        if not cells:
            return p
        p.cells = cells
        for c in cells:
            self.prop_at[c] = p
        self.world.add_prop_block(p, p.footprint, cells)
        if nudge:
            # A prop appearing on somebody must not trap them inside it.
            for a in list(getattr(self, 'players', ())) + list(getattr(self, 'active', ())):
                if not a.dead and not getattr(a, 'flying', False) and self.world.penetration(a.x, a.y, a.r * 0.8) > 0:
                    a.x, a.y = self.world.free_spot_near(a.x, a.y, a.r * 0.8)
        return p

    def load_floor(self, n):
        self.floor = n
        self.indoor = False               # D sets this from the level; hooks may read it
        lv = None
        for attempt in range(5):
            try:
                lv = levelgen.generate(n, self.seed + n * 7919 + attempt * 13, self.n_players)
                break
            except Exception as e:  # pragma: no cover
                print('levelgen failed', e)
        if lv is None:
            raise RuntimeError('level generation failed')
        self.level = lv
        self.district = lv.get('district', (n - 1) // 2)
        self.indoor = bool(lv.get('indoor', False))      # D: Nordpol-Tower floors are inside the building
        self.world = World(lv)
        self.time = 0.0
        self.props, self.npcs, self.pickups, self.bullets = [], [], [], []
        self.bodies = []        # Leichen ehrlich: Fundorte je Ebene
        self._body_t = 0.0
        self.tracks = []        # Fussspuren ehrlich je Ebene
        self._track_t = 0.0
        self.blood = []         # Blutspur ehrlich je Ebene
        self.distractions = []  # Ablenkung ehrlich: fliegende Flaschen je Ebene
        self.door_traces = {}   # Tueren ehrlich: Bruder-Tueren als Spur je Ebene
        self._door_trace_t = 0.0
        self.open_windows = set()    # Fenster ehrlich je Ebene
        self.broken_windows = set()
        self.window_traces = {}
        self._window_trace_t = 0.0
        for _p in getattr(self, 'players', ()) or ():
            _p.hideout = None      # Verstecke sind je Ebene
            _p.hide_exit = None
        self._blood_t = 0.0
        self._blood_check_t = 0.0
        self._blood_pos = {}
        self.particles, self.floats, self.zones, self.flashes, self.rings, self.beams = [], [], [], [], [], []
        self.reveal_lights = []   # dynamisches Licht (Spielregel, kein Komfort)
        self._reveal_ver = 0
        self.toasts = []
        self.captions = []
        self._caption_last = {}
        self.prop_at = {}
        self.alarm = self.wanted = self.combat_t = 0.0
        self.violence = []
        self.power_on = False
        self.exit_open = False
        self.exit_t = 0.0
        self.shake_v = 0.0
        self.flash_v = 0.0
        self.flash_col = (1, 1, 1)
        self.kills = 0
        self.secret_found = False
        self.secret_shown = False
        self.psycho_announced = False
        self.boss = None
        self.banner_t = 0.0
        self.revive_all_t = 0.0
        self.active = []
        self.path_budget = 4
        self.done_t = 0.0
        self.music_cur = None
        if getattr(self, 'soundscape', None) is not None:
            self.soundscape.reset()
        for spec in lv.get('props', []):
            try:
                p = Prop(spec)
            except Exception:
                continue
            self.register_prop(p)
        self.lights_static = []
        self.tree = next((q for q in self.props if q.kind == 'xmas_tree'), None)
        for p in self.props:
            self.add_prop_light(p)
        ex, ey = lv['exit']
        self.exit = (ex * T, ey * T)
        self.missions = [dict(m, done=False) for m in lv.get('missions', [])]
        mtags = {m['tag']: m for m in self.missions}
        for spec in lv.get('npcs', []):
            if spec['kind'] not in D.NPCS:
                continue
            n_ = NPC(self, spec)
            n_.x, n_.y = self.world.free_spot_near(n_.x, n_.y, n_.r * 0.75)
            n_.home = (n_.x, n_.y)
            m = mtags.get(n_.tag)
            if m and m['type'] in ('kill', 'boss'):
                n_.target_mark = True
                if m['type'] == 'kill':
                    n_.maxhp *= 2.2
                    n_.hp = n_.maxhp
                    n_.name = 'Ziel: ' + n_.name
                    n_.add_affix(random.choice(['schild', 'panzer', 'tarn']))
            elif n_.kind in COMBAT_KINDS and n_.kind not in ('cop', 'elfbot') and random.random() < 0.04 + 0.012 * n:
                n_.add_affix(random.choice(list(D.AFFIXES)))
            if n_.boss:
                self.boss = n_
            if n_.kind == 'reindeer':
                n_.faction = 'civil'
            self.npcs.append(n_)
        # cyberpsycho
        n_psy = 0 if n < 2 or n in C.BOSS_FLOORS else (1 if n < 8 else 2)
        if n == 2 and random.random() < 0.3:
            n_psy = 0
        sx, sy = lv['start'][0] * T, lv['start'][1] * T
        cands = [q for q in self.npcs if q.kind in ('thug', 'gunner', 'heavy', 'ninja', 'guard') and not q.target_mark
                 and math.hypot(q.x - sx, q.y - sy) > 900]
        random.shuffle(cands)
        for q in cands[:n_psy]:
            q.make_psycho(self)
        for it in lv.get('items', []):
            pk_ = self.add_pickup(it['kind'], it['x'] * T, it['y'] * T, it.get('price', 0))
            if pk_['kind'] == 'credits' and not pk_['val']:
                pk_['val'] = 15 + 4 * self.floor
        for i, p in enumerate(self.players):
            p.x, p.y = self.world.free_spot_near(sx + (i * 2 - 1) * 16 * (self.n_players - 1), sy, p.r)
            p.vx = p.vy = p.kvx = p.kvy = 0
            p.downed = False
            p.drag = None          # kein Koerper aus der alten Ebene
            p.disguise = None      # Uniform passt nicht zum neuen Gebiet
            p.disguise_change = None
            p.disguise_known_t = 0.0
            p.disguise_integrity = 1.0
            p.hp = max(p.hp, p.maxhp * 0.5)
            p.second_used = False
            p.cloak = 0
            p.invuln = 2.0
            p.burn = p.freeze = p.stun = 0
            p.last_hit = -99.0        # g.time restarts at 0 on every floor
            p.boss_touch_t = -9.0
        self.weather.forced = None
        self.season,self.year=self.weather.set_season(getattr(self,'season_mode','dynamic'),n)
        if self.weather.t > 900:          # forced weather (9999); 900 also catches a clock pinned high by an older indoor rule
            self.weather.state = 'schnee'
            self.weather.t = 20
        self.banner_t = 0.0
        self.cam = [sx - W / 2, sy - H / 2]
        self.cams = [[sx - W / 2, sy - H / 2], [sx - W / 2, sy - H / 2]]
        self.split = False
        self.show_map = False
        name = lv.get('name') or C.DISTRICTS[self.district][0]
        self.level_name = name
        self.update_objectives()
        if not self.missions:
            self.exit_open = True
        if n > 1:
            self.toast('%s, Jahr %d - %s' % (Weather.SEASON_NAMES[self.season],self.year,'die Stadt hat sich verändert' if self.season_mode=='dynamic' else 'eine lange Nacht in dieser Jahreszeit'),(170,225,255))
        if n == 1:
            # Onboarding statt Toast-Flut: erst Kern, dann Auftrag, dann Faehigkeit.
            self.toast('Bewegen WASD / Stick · Schießen Maus / RT · Interagieren E / A.', (190, 240, 255), delay=3.6)
            self.toast('Aufträge stehen oben links - gelbe Pfeile zeigen den Weg.', (255, 230, 140), delay=7.2)
            self.toast('Klassen-Fähigkeit: F oder Shift (Tastatur), LT (Controller).', (160, 255, 190), delay=10.8)
        for hook in list(getattr(self, 'floor_hooks', ())):
            try:
                hook(self)
            except Exception as e:
                self._hook_err(hook, e)
        # Anfangsstand dieser Ebene fuer "Ebene neu starten": nur beim
        # Betreten einer anderen Ebene, nie beim Neustart derselben --
        # sonst wuerde der Neustart seinen eigenen Anfangsstand ueberschreiben.
        _entry = getattr(self, '_floor_entry', None)
        if not isinstance(_entry, dict) or _entry.get('floor') != n:
            try:
                import copy as _copy
                self._floor_entry = _copy.deepcopy(self.export_state())
            except Exception:
                self._floor_entry = None

    def restart_preview(self):
        """Exakte Folgen von 'Ebene neu starten' fuer den Bestaetigungsdialog.

        Neustart heisst: zurueck zum Stand beim Betreten dieser Ebene
        (Credits, Chips, Leben, Waffen, Items, Mods, Auftraege, Beute).
        Kein Gratis-Heilen, kein Auftrags-/Beute-Farmen, kein Fahndungs-
        oder Trace-Reset: Sterne, Trace, Stadtgedaechtnis und die laufende
        Zeit bleiben, Waerme wird nie besser als jetzt.
        """
        entry = getattr(self, '_floor_entry', None)
        ok = isinstance(entry, dict) and entry.get('floor') == self.floor \
            and not all(p.downed for p in self.players)
        done = sum(1 for m in self.missions if m.get('done') or m.get('failed'))
        stars = int(getattr(self, 'wanted_stars', 0) or 0)
        trace = float(getattr(getattr(self, 'events', None), 'trace', 0.0) or 0.0)
        if not isinstance(entry, dict):
            return {'ok': False, 'lines': ['Kein Anfangsstand dieser Ebene vorhanden.'],
                    'credits': (self.credits, self.credits), 'chips': (self.continues, self.continues),
                    'hp': [(p.name, int(round(p.hp)), int(round(p.hp))) for p in self.players],
                    'missions': (done, len(self.missions)), 'stars': stars, 'trace': trace}
        hp = []
        for p, d in zip(self.players, entry.get('players') or []):
            hp.append((p.name, int(round(p.hp)), int(round(float(d.get('hp', p.hp))))))
        lines = ['Zurück an den Anfang von Ebene %d, gleiches Layout.' % self.floor,
                 'Credits %d → %d · Klon-Chips %d → %d' % (
                     self.credits, int(entry.get('credits', self.credits)),
                     self.continues, int(entry.get('continues', self.continues))),
                 'Leben: ' + ', '.join('%s %d → %d' % h for h in hp),
                 'Waffen, Items und Mods wie beim Betreten der Ebene.',
                 'Aufträge (%d/%d erledigt) und Beute dieser Ebene werden zurückgesetzt.' % (
                     done, len(self.missions)),
                 'Fahndung (%d Sterne), Trace (%.0f), Stadtgedächtnis und Zeit bleiben.' % (stars, trace)]
        if all(p.downed for p in self.players):
            lines.append('Nicht möglich, solange niemand steht.')
        return {'ok': ok, 'lines': lines,
                'credits': (self.credits, int(entry.get('credits', self.credits))),
                'chips': (self.continues, int(entry.get('continues', self.continues))),
                'hp': hp, 'missions': (done, len(self.missions)),
                'stars': stars, 'trace': trace}

    def restart_floor(self):
        """Ebene ehrlich neu starten: Rollback auf den Anfangsstand.

        True = neu gestartet. False = beide liegen oder kein Anfangsstand
        (dann aendert sich nichts). Die Zeit laeuft weiter (keine Gratis-
        Bestzeit-Versuche), Fahndung/Trace bleiben (kein Flucht-Knopf),
        Waerme wird nie besser als im Moment des Neustarts.
        """
        entry = getattr(self, '_floor_entry', None)
        if not isinstance(entry, dict) or entry.get('floor') != self.floor:
            return False
        if all(p.downed for p in self.players):
            return False
        import copy as _copy
        keep_time = float(getattr(self, 'total_time', 0.0) or 0.0)
        ev = getattr(self, 'events', None)
        keep_trace = float(getattr(ev, 'trace', 0.0) or 0.0)
        keep_lock = float(getattr(ev, 'hack_lock_t', 0.0) or 0.0)
        keep_stars = int(getattr(self, 'wanted_stars', 0) or 0)
        keep_heat = float(getattr(ev, 'heat', 0.0) or 0.0)
        keep_waerme = [float(getattr(p, 'waerme', 82.0) or 82.0) for p in self.players]
        prof_base = getattr(self, '_prof_base', None)
        self.restore_state(_copy.deepcopy(entry))
        self._floor_entry = entry   # restore wuerde sonst den (geheilten) Zwischenstand als Anfang festhalten
        self.total_time = keep_time
        if ev is not None:
            ev.trace = keep_trace
            ev.hack_lock_t = keep_lock
            # Der Anfangsstand traegt die alte Fahndung mit -- die aktuelle
            # bleibt, sonst waere der Neustart doch ein Fahndungs-Reset.
            ev.stars = keep_stars
            ev.heat = keep_heat
            ev.peak_stars = max(int(getattr(ev, 'peak_stars', 0) or 0), keep_stars)
            self.wanted_stars = keep_stars
            self.wanted = 45.0 if keep_stars else 0.0
        for p, d, w in zip(self.players, entry.get('players') or [], keep_waerme):
            # restore_state nimmt sonst max(gespeichert, aktuell) -- das
            # waere Gratis-Heilen. Anfangsstand heisst exakt Anfangsstand.
            p.hp = max(1.0, min(p.maxhp, float(d.get('hp', p.hp))))
            p.shield = max(0.0, float(d.get('shield', 0.0) or 0.0))
            p.downed = False
            p.waerme = min(w, float(getattr(p, 'waerme', w) or w))
            try:
                p.waerme_mult, p.waerme_cdr = __import__('stadtleben').waerme_mult(p.waerme)
            except Exception:
                pass
        # Lebenszeit-Statistik: was schon gebucht war, wird beim erneuten
        # Verdienen nicht doppelt gezaehlt (Basis nie unter den Rollback).
        if isinstance(prof_base, dict) and isinstance(getattr(self, 'run_stats', None), dict):
            def _maxmerge(base, cur):
                for k, v in cur.items():
                    if isinstance(v, dict) and isinstance(base.get(k), dict):
                        _maxmerge(base[k], v)
                    elif isinstance(v, (int, float)) and isinstance(base.get(k), (int, float)):
                        base[k] = max(base[k], v)
            _maxmerge(prof_base, self.run_stats)
            self._prof_base = prof_base
        self.toast('Ebene %d neu gestartet – Stand wie beim Betreten.' % self.floor,
                   (170, 225, 255))
        return True

    def add_prop_light(self, p):
        L = PROP_LIGHT.get(p.kind)
        if not L:
            return
        col = L[3] or NEON_COLORS[p.variant % len(NEON_COLORS)]
        p.light = [p.x + L[0], p.base - 20 + L[1], L[2], col, L[4], p]
        self.lights_static.append(p.light)

    def reveal_light(self, x, y, r, strength, t):
        """Dynamisches Licht als Spielregel (Muendungsfeuer,
        Explosion, EMP, Energie-Nahkampf): verratet den Ort fuer
        t Sekunden, klingt linear ab. Bewusst getrennt von
        light_flash -- die Komfort-Einstellung Blitze darf nur
        das Bild aendern, nie die Wahrnehmung."""
        try:
            r, strength, t = float(r), float(strength), float(t)
        except Exception:
            return
        if not (r > 0 and strength > 0 and t > 0):
            return
        lights = getattr(self, 'reveal_lights', None)
        if lights is None:
            lights = self.reveal_lights = []
        lights.append([float(x), float(y), r,
                       max(0.0, min(0.98, strength)), t, t])
        if len(lights) > 64:
            del lights[:-64]
        self._reveal_ver = getattr(self, '_reveal_ver', 0) + 1

    def light_exposure(self, x, y):
        """Echte Licht-Exposure 0..1 am Ort: Ambient plus Soft-Summe
        der statischen Prop-Lichter (Lampe/Neon/Feuer/Automat...)
        plus dynamisches Licht (Muendungsfeuer/Explosion/EMP als
        reveal_lights, Feuerzonen, brennende Figuren, Gewitter-
        blitz als Boden). Ausgeschaltete/zerstoerte Props leuchten
        nicht, Strassenlampen ohne Strom nur gedimmt wie in der
        Darstellung. Dynamisches Licht braucht Sichtlinie --
        Waende blockieren den Blitz. Kurz-Cache je gerundetem
        Ort, damit viele Wahrnehmungs-Pruefungen im selben
        Moment nicht alles neu rechnen."""
        cache = getattr(self, '_light_cache', None)
        if cache is None:
            cache = self._light_cache = {}
        bolt = getattr(getattr(self, 'weather', None), 'flash', 0.0)
        try:
            bolt = float(bolt)
        except Exception:
            bolt = 0.0
        if bolt != bolt:
            bolt = 0.0
        _fire_n = sum(1 for z in getattr(self, 'zones', [])
                      if len(z) > 5 and z[5] == 'fire' and z[3] > 0)
        _burn_n = sum(1 for a in list(getattr(self, 'players', [])
                                      or [])
                      + list(getattr(self, 'active', []) or [])
                      if not getattr(a, 'dead', False)
                      and _finite(getattr(a, 'burn', 0.0)) > 0)
        key = (int(x // 24), int(y // 24),
               int(getattr(self, 'time', 0.0) * 20),
               getattr(self, '_reveal_ver', 0),
               getattr(self, '_lamp_ver', 0),
               int(max(0.0, min(1.0, bolt)) * 10),
               _fire_n, _burn_n)
        hit = cache.get(key)
        if hit is not None:
            return hit
        if len(cache) > 512:
            cache.clear()
        rest = 1.0 - D.BAL['light_ambient']
        for L in getattr(self, 'lights_static', []):
            inten = L[4]
            if inten <= 0:
                continue
            prop = L[5] if len(L) > 5 else None
            if prop is not None and (getattr(prop, 'dead', False)
                                     or getattr(prop, 'disabled', 0) > 0
                                     or getattr(prop, 'lamp_off', False)):
                continue
            if (prop is not None and prop.kind == 'streetlamp'
                    and not getattr(self, 'power_on', True)):
                inten *= 0.72
            d = math.hypot(x - L[0], y - L[1])
            if d >= L[2]:
                continue
            v = max(0.0, min(0.95, inten * (1.0 - d / L[2])))
            rest *= 1.0 - v
        world = getattr(self, 'world', None)

        def _dyn(lx, ly, r, strength):
            nonlocal rest
            if strength <= 0 or r <= 0:
                return
            d = math.hypot(x - lx, y - ly)
            if d >= r:
                return
            if d > 1.0 and world is not None:
                try:
                    if not world.los(lx, ly, x, y):
                        return
                except Exception:
                    pass
            v = max(0.0, min(0.98, strength * (1.0 - d / r)))
            rest *= 1.0 - v

        for L in getattr(self, 'reveal_lights', []):
            frac = L[4] / L[5] if L[5] > 0 else 0.0
            _dyn(L[0], L[1], L[2], L[3] * max(0.0, min(1.0, frac)))
        for z in getattr(self, 'zones', []):
            if len(z) > 5 and z[5] == 'fire' and z[3] > 0:
                _dyn(z[0], z[1], D.BAL['dyn_fire_zone_r'],
                     D.BAL['dyn_fire_zone_strength'])
        for a in list(getattr(self, 'players', []) or []) + \
                list(getattr(self, 'active', []) or []):
            if not getattr(a, 'dead', False) \
                    and _finite(getattr(a, 'burn', 0.0)) > 0:
                _dyn(a.x, a.y, D.BAL['dyn_burning_r'],
                     D.BAL['dyn_burning_strength'])
        out = max(0.0, min(1.0, 1.0 - rest))
        if bolt > 0.5:      # Gewitterblitz: kurz ist alles hell
            out = max(out, D.BAL['dyn_lightning_exposure']
                      * max(0.0, min(1.0, bolt / 0.6)))
        cache[key] = out
        return out

    def add_pickup(self, kind, x, y, price=0, ammo=None, mod=None, sure=False):
        thin_val = 0
        if not price and not sure and kind in ('medkit', 'cookie', 'gluehwein', 'shield') \
                and random.random() > D.BAL['heal_loot_keep']:
            # B3: free healing is scarce - most of it turns into ammo or a few credits (shops still sell it)
            if random.random() < 0.5:
                kind = 'ammo'
            else:
                kind, thin_val = 'credits', 8 + 3 * getattr(self, 'floor', 1)
        if kind == 'mod' and not price and not sure:  # B: cyber-mods are rare (sure = versprochene Beute, z. B. Festung)
            if getattr(self, '_mod_ok', 0) > 0:
                self._mod_ok -= 1
            elif random.random() > 0.1:
                kind = random.choice(LOOT_ITEMS)
        if kind == 'mod' and mod is None:
            mod = random.choice(list(D.MODS))
        if kind in D.WEAPONS and not D.WEAPONS[kind]['melee'] and ammo is None:
            ammo = D.WEAPONS[kind]['ammo']
        val = thin_val
        if kind == 'datachip':            # vault loot: stolen data, sold on the spot
            kind, val = 'credits', 60 + 12 * getattr(self, 'floor', 1)
        pk = {'kind': kind, 'x': x, 'y': y, 'price': price, 'ammo': ammo, 'mod': mod, 't': random.random() * 6, 'val': val}
        self.pickups.append(pk)
        return pk

    def drop_credits(self, x, y, amount):
        if _finite(amount) <= 0:
            return
        pk = self.add_pickup('credits', x + random.uniform(-12, 12), y + random.uniform(-12, 12))
        pk['val'] = amount

    # ------------------------------------------------------------------ small helpers
    def other(self, p):
        for o in self.players:
            if o is not p:
                return o
        return None

    # Geraeusch-Hinweise: (Text, Stufe) -- Stufe 1 = Wichtig, 2 = nur Alle.
    # Bewusst nur Ereignisse, die man sonst hoeren wuerde; eigene Schritte/UI
    # bleiben draussen, damit das Bild nicht zum Ticker wird.
    CAPTIONS = {
        'alarm': ('Alarm', 1), 'alert': ('Wache alarmiert', 1),
        'siren_far': ('Polizeisirene', 1), 'boss_roar': ('Boss bruellt', 1),
        'boss_stomp': ('Boss stampft', 1), 'explosion': ('Explosion', 1),
        'explosion_big': ('Grosse Explosion', 1), 'glass': ('Glas bricht', 1),
        'door_bash': ('Tuer wird eingerammt', 1), 'wall_break': ('Wand bricht', 1),
        'thunder': ('Donner', 1), 'downed': ('Bruder liegt', 1),
        'revive': ('Bruder steht auf', 1), 'emp': ('EMP', 1),
        'enemy_shot': ('Schuss', 2), 'turret_shot': ('Geschuetz feuert', 2),
        'drone_pass': ('Drohne', 2), 'robot_death': ('Roboter zerstoert', 2),
        'hurt': ('Treffer', 2), 'reload': ('Nachladen', 2),
        'door_open': ('Tuer', 2), 'door_locked': ('Verschlossen', 2),
        'hack_done': ('Hack fertig', 2), 'freeze': ('Einfrieren', 2),
        'heal': ('Heilung', 2), 'pickup': ('Aufgehoben', 2),
    }

    def caption(self, name, x=None, y=None, listener=None):
        """Sichtbarer Hinweis zu einem Geraeusch, mit Richtung/Entfernung
        relativ zum hoerenden Bruder. Gedrosselt je Klang, gleicher Text
        frischt nur auf statt zu stapeln; max. drei Zeilen."""
        try:
            import settings as _st
            level = _st.access()['caption_level']
            ent = self.CAPTIONS.get(name)
            if not level or ent is None or ent[1] > level:
                return
            now = float(getattr(self, 'time', 0.0) or 0.0)
            last = self._caption_last.get(name, -9.0)
            if now - last < (0.9 if ent[1] == 1 else 1.4):
                return
            self._caption_last[name] = now
            text = ent[0]
            if x is not None and listener is not None:
                dx, dy = x - listener.x, y - listener.y
                dist = (dx * dx + dy * dy) ** 0.5
                if dist < 140:
                    where = 'nah'
                else:
                    horiz = 'links' if dx < -0.45 * dist else 'rechts' if dx > 0.45 * dist else ''
                    vert = 'oben' if dy < -0.45 * dist else 'unten' if dy > 0.45 * dist else ''
                    where = '-'.join(w for w in (vert, horiz) if w)
                    if dist > 560:
                        where = (where + ', fern') if where else 'fern'
                if where:
                    text = '%s \u00b7 %s' % (text, where)
            text = '[%s]' % text
            self.captions = [c for c in self.captions if c[0] != text]
            self.captions.append([text, 0.0])
            del self.captions[:-3]
        except Exception:
            pass

    def sfx(self, name, x=None, y=None, vol=1.0):
        """Spatial SFX: nearest upright brother is the listener (also in
        split -- pan used to be forced to 0 there and came from the camera
        centre, so a shot beside you could pan the wrong way).  Walls,
        windows and a different room muffle via audio.spatial_mix."""
        try:
            if x is None or not self.players:
                self.caption(name)
                if audio is not None:
                    audio.play(name, vol, 0.0)
                return
            ears = [q for q in self.players if not getattr(q, 'downed', False)] or list(self.players)
            q = min(ears, key=lambda q: (x - q.x) ** 2 + (y - q.y) ** 2)
            walls = windows = 0
            mismatch = False
            w = getattr(self, 'world', None)
            if w is not None:
                hits = w.segment_tile_hits(q.x, q.y, x, y,
                                           frozenset((C.T_WALL, C.T_WALL_STEEL, C.T_DOOR,
                                                      C.T_DOOR_LOCKED, C.T_WINDOW)))
                for _t, _tx, _ty, tile, _nx, _ny in hits:
                    if _t < 0.08 or _t > 0.92:
                        continue      # the source/listener tile itself (e.g. a door)
                    if tile == C.T_WINDOW:
                        windows += 1
                    else:
                        walls += 1
                mismatch = (w.room_px(q.x, q.y) is None) != (w.room_px(x, y) is None)
            gain, pan, muffle = audio.spatial_mix(name, x - q.x, y - q.y,
                                                  walls, windows, mismatch)
            if gain <= 0.003:
                return          # unhoerbar fern: auch kein Hinweis (kein Wallhack)
            self.caption(name, x, y, q)
            if audio is not None:
                audio.play(name, vol * gain, pan, muffle)
        except Exception:
            pass

    def toast(self, text, color=(255, 255, 255), delay=0.0):
        key = text.split(':',1)[0][:28]
        self.toasts = [t for t in self.toasts if t[0].split(':',1)[0][:28] != key]
        self.toasts.append([text, color, -max(0.0, float(delay))])  # age<0: wartet, ein Hinweis zur Zeit
        while len(self.toasts) > 5:
            # Wartende Hinweise (Onboarding) nie fuer neue Toasts opfern.
            _i = next((i for i, t in enumerate(self.toasts) if t[2] >= 0), 0)
            self.toasts.pop(_i)

    def shake(self, v, dx=0.0, dy=0.0):
        import settings as _st
        m = _st.comfort()['shake_mult']          # Komfort: Aus/Sanft/Normal
        if m <= 0:
            return
        self.shake_v = min(10, max(self.shake_v, v * 0.6 * m))  # calmer picture (players' wish 21:15)
        if dx or dy:
            k=min(7.0, v*0.55)*m; self._kick=[getattr(self,'_kick',[0.0,0.0])[0]+dx*k, getattr(self,'_kick',[0.0,0.0])[1]+dy*k]

    def flash(self, v, col=(1, 1, 1)):
        import settings as _st
        v = v * _st.comfort()['flash_mult']      # Vollbild-Blitz (auch Wetter): Aus = ehrlich 0
        if v > self.flash_v:
            self.flash_v = v
            self.flash_col = col

    def puff(self, x, y, color, n=4, glow=False, up=False, speed=90, life=0.5, size=3):
        if len(self.particles) > 700:
            return
        for _ in range(n):
            a = random.random() * TAU
            s = random.random() * speed
            self.particles.append([x, y, math.cos(a) * s, math.sin(a) * s - (40 if up else 0), life * (0.5 + random.random() * 0.7), life,
                                   color, size, glow])

    def ring(self, x, y, r, color):
        self.rings.append([x, y, r, color, 0.0])

    def light_flash(self, x, y, r, color, t=0.12, intensity=1.6):
        import settings as _st
        # Lokaler Lichtblitz ist Spielfeedback (Treffer/Explosion lesbar),
        # darum bei Blitze=Aus schwach statt ganz weg.
        self.flashes.append([x, y, r, color, t, t, intensity * _st.comfort()['light_mult']])

    def float_text(self, x, y, s, color=(255, 255, 255), size=14):
        if len(self.floats) < 60:
            # Gleichzeitige Meldungen am selben Ort stapeln statt ueberlagern.
            _stack = sum(1 for f in self.floats
                         if abs(f[0] - x) < 90 and abs(f[1] - y) < 34 and f[4] < 0.45)
            self.floats.append([x + random.uniform(-8, 8), y - _stack * 17, s, color, 0.0, size])

    def near_player(self, x, y, r):
        for p in self.players:
            if abs(p.x - x) < r and abs(p.y - y) < r:
                return True
        return False

    def violence_near(self, x, y, r):
        for vx, vy, t in self.violence:
            if abs(vx - x) < r and abs(vy - y) < r:
                return True
        return False

    def noise(self, x, y, radius, src=None, quiet=False):
        # Laerm ehrlich: Grundradius (Waffenkarte) x Wetter; ohne
        # Sichtlinie daempft die Wand auf noise_wall_mult. Schlaf,
        # Betaeubung und Einfrieren hoeren nichts (wie bei Zeugen),
        # die eigene Fraktion sucht nicht den eigenen Schuetzen.
        radius *= self.weather.noise_mult
        if not quiet:
            self.violence.append([x, y, 1.5])
            if len(self.violence) > 12:
                self.violence.pop(0)
        src_faction = getattr(src, 'faction', None)
        for n in self.active:
            if (n is src or n.dead or n.state == 'combat' or n.st['flee']
                    or n.faction in ('civil', 'ally')
                    or n.sleep > 0 or n.stun > 0 or n.freeze > 0
                    or _status_secs(getattr(n, 'bound_t', 0.0)) > 0
                    or _status_secs(getattr(n, 'surrender_t', 0.0)) > 0
                    or getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES):
                continue
            if (src_faction is not None and src_faction == n.faction
                    and not getattr(src, 'is_player', False)):
                continue   # eigene Fraktion kennt den eigenen Laerm
            d = math.hypot(n.x - x, n.y - y)
            if d >= radius:
                continue
            heard = d < radius * (1.0 if self.world.los(n.x, n.y, x, y)
                                  else D.BAL['noise_wall_mult'])
            if not heard:
                continue
            if quiet:
                if n.hostile_to_players(self) or (n.faction == 'corp' and self.world.restricted_px(x, y)):
                    if abs(ang_diff(math.atan2(y - n.y, x - n.x), n.ang)) > 1.6:   # heard behind
                        n.ang = math.atan2(y - n.y, x - n.x)
            elif n.faction in ('gang', 'corp', 'psycho', 'law'):
                if n.state != 'search':
                    n.state = 'search'
                    n.search_t = D.BAL['noise_search_s']
                    n.path = None
                n.goal = (x, y)

    # ------------------------------------------------------------------
    # Niederschlag ehrlich: geduckt/getarnt von hinten = nichttoedlicher
    # Griff statt Meuchel-Kill. Kanal, Kampf-Laerm, Zeugen, Abbruch
    # durch Umdrehen/Schaden; Bewusstlose werden danach wie bisher
    # entdeckt, wachgeruettelt und koennen gezogen werden.
    def takedown_plan(self, p, n):
        """(Kanal_s, Schlaf-/Aus_s, Roboter) oder None, wenn der Griff
        ehrlich nicht geht (dann bleibt Nahkampf der normale Schlag)."""
        bal = D.BAL
        if p is None or n is None or getattr(p, 'takedown', None):
            return None
        if (getattr(p, 'downed', False) or getattr(p, 'drag', None)
                or getattr(p, 'dodge_t', 0) > 0
                or getattr(p, 'charge_t', 0) > 0
                or _status_secs(getattr(p, 'freeze', 0.0)) > 0
                or _status_secs(getattr(p, 'stun', 0.0)) > 0):
            return None
        if not (getattr(p, 'sneaking', False)
                or _status_secs(getattr(p, 'cloak', 0.0)) > 0):
            return None
        if (getattr(n, 'dead', False) or getattr(n, 'boss', False)
                or getattr(n, 'psycho', False)
                or getattr(n, 'flying', False)
                or getattr(n, 'kind', '') in ('hostage', 'reindeer',
                                              'drone')
                or getattr(n, 'faction', '') == 'ally'
                or getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES
                or getattr(n, 'ev_prisoner', False)):
            return None
        if (_status_secs(getattr(n, 'sleep', 0.0)) > 0
                or _status_secs(getattr(n, 'stun', 0.0)) > 0
                or _status_secs(getattr(n, 'freeze', 0.0)) > 0
                or getattr(n, 'state', '') == 'combat'
                or getattr(n, 'alerted', False)
                or getattr(n, 'provoked', False)):
            return None
        try:
            susp = float(getattr(n, 'suspicion', 0.0))
        except Exception:
            return None
        if not math.isfinite(susp) or susp >= bal['takedown_suspicion_max']:
            return None
        dx, dy = p.x - n.x, p.y - n.y
        d = math.hypot(dx, dy)
        if d <= 0 or d > bal['takedown_range']:
            return None
        # Von hinten: Blick des Ziels zeigt weg vom Bruder.
        behind = (math.cos(n.ang) * dx + math.sin(n.ang) * dy) / d
        if behind >= bal['takedown_behind_cos']:
            return None
        # Bruder muss das Ziel auch ansehen (Nahkampf-Richtung).
        aim = (math.cos(p.ang) * -dx + math.sin(p.ang) * -dy) / d
        if aim <= 0.35:
            return None
        if not self.world.los(p.x, p.y, n.x, n.y):
            return None
        hold = bal['takedown_hold']
        robot = getattr(n, 'body', '') == 'robot'
        dur = (bal['takedown_robot_stun_s'] if robot
               else bal['takedown_sleep_s'])
        if getattr(n, 'kind', '') in ('heavy', 'swat', 'maxtac',
                                      'terminator'):
            hold *= bal['takedown_heavy_hold_mult']
            dur *= bal['takedown_heavy_sleep_mult']
        if getattr(n, 'kind', '') in ('ninja', 'elfbot'):
            hold *= bal['takedown_fast_hold_mult']
        elite = len(getattr(n, 'affixes', None) or ())
        if elite:
            hold *= bal['takedown_elite_hold_mult'] ** elite
            dur *= bal['takedown_elite_sleep_mult'] ** elite
        return (hold, dur, robot)

    def takedown_target(self, p):
        """Naechstes gueltiges Griff-Ziel als (NPC, Kanal, Dauer,
        Roboter) oder None. Reine Pruefung, kein Zustand."""
        best = None
        for n in getattr(self, 'active', ()):
            plan = self.takedown_plan(p, n)
            if plan is None:
                continue
            d = math.hypot(n.x - p.x, n.y - p.y)
            if best is None or d < best[0]:
                best = (d, (n,) + plan)
        return best[1] if best else None

    def start_takedown(self, p, target=None):
        got = target or self.takedown_target(p)
        if not got:
            return False
        n, hold, dur, robot = got
        if self.takedown_plan(p, n) is None:
            return False
        p.takedown = [n, 0.0, hold, dur, robot,
                      _finite(getattr(p, 'hp', 0.0))]
        p.takedown_hint = got
        if hasattr(p, 'break_cloak'):
            p.break_cloak()          # Haende am Ziel: Tarnung bricht
        self.float_text(n.x, n.y - 62,
                        'EMP-GRIFF …' if robot else 'GRIFF …',
                        (170, 240, 255), 13)
        self.sfx('melee_swing', p.x, p.y, 0.35)
        return True

    def cancel_takedown(self, p, discovered=False):
        td = getattr(p, 'takedown', None)
        if not td:
            return False
        p.takedown = None
        n = td[0]
        if discovered and not getattr(n, 'dead', False):
            n.suspicion = 1.0
            n.suspicion_pos = (p.x, p.y)
            if hasattr(n, 'alert'):
                n.alert(self, (p.x, p.y))
            self.noise(n.x, n.y, D.BAL['takedown_noise'], p)
            self.float_text(n.x, n.y - 62, 'ENTDECKT!',
                            (255, 120, 110), 14)
            self.sfx('deny', p.x, p.y, 0.5)
        return True

    def finish_takedown(self, p):
        td = getattr(p, 'takedown', None)
        if not td:
            return False
        n, _t, _hold, dur, robot, _hp = td
        p.takedown = None
        p.melee_cd = max(_status_secs(getattr(p, 'melee_cd', 0.0)), 0.35)
        if robot:
            n.stun = max(_status_secs(getattr(n, 'stun', 0.0)), dur)
        else:
            n.sleep = max(_status_secs(getattr(n, 'sleep', 0.0)), dur)
        n.state = 'calm'
        n.target = None
        n.windup = 0.0
        # Erinnerung an den Griff: nach dem Aufwachen Verdacht am Ort,
        # statt so zu tun, als waere nichts gewesen.
        n.suspicion = 0.85
        n.suspicion_pos = (p.x, p.y)
        n.down_seen = 0.0
        n.down_found = False
        n.down_wake_t = 0.0
        n.down_reported = False
        record_mission_damage(
            n, 'leise',
            max(0.0, _finite(getattr(n, 'hp', 0.0)))
            + max(0.0, _finite(getattr(n, 'shield', 0.0))))
        # Erst schlafen/aus, dann melden: Das Opfer ist kein Zeuge
        # seiner selbst, andere Zeugen und Polizei-Funk zaehlen echt.
        if getattr(n, 'faction', '') in ('civil', 'law'):
            self.crime(n)
        self.noise(n.x, n.y, D.BAL['takedown_noise'], p)
        self.float_text(
            n.x, n.y - 62,
            ('EMP-GRIFF · %d s aus' % int(round(dur))) if robot else
            ('NIEDERGESCHLAGEN · schläft %d s' % int(round(dur))),
            (160, 255, 190), 13)
        self.sfx('melee_hit', p.x, p.y, 0.45)
        return True

    def update_takedowns(self, dt):
        for p in list(getattr(self, 'players', ())):
            td = getattr(p, 'takedown', None)
            if not td:
                p.takedown_hint = self.takedown_target(p)
                continue
            n, t, hold, dur, robot, hp0 = td
            p.takedown_hint = (n, hold, dur, robot)
            if (getattr(p, 'downed', False) or getattr(p, 'drag', None)
                    or getattr(p, 'dodge_t', 0) > 0
                    or getattr(p, 'charge_t', 0) > 0
                    or _status_secs(getattr(p, 'freeze', 0.0)) > 0
                    or _status_secs(getattr(p, 'stun', 0.0)) > 0
                    or _finite(getattr(p, 'hp', 0.0)) < hp0 - 0.01):
                self.cancel_takedown(p, discovered=True)
                continue
            if (getattr(n, 'dead', False)
                    or _status_secs(getattr(n, 'sleep', 0.0)) > 0
                    or _status_secs(getattr(n, 'stun', 0.0)) > 0
                    or _status_secs(getattr(n, 'freeze', 0.0)) > 0
                    or getattr(n, 'state', '') == 'combat'
                    or getattr(n, 'alerted', False)):
                self.cancel_takedown(p, discovered=False)
                continue
            dx, dy = p.x - n.x, p.y - n.y
            d = math.hypot(dx, dy)
            behind = ((math.cos(n.ang) * dx + math.sin(n.ang) * dy) / d
                      if d > 0 else 1.0)
            if d > D.BAL['takedown_range'] + 28.0 or behind > 0.1:
                self.cancel_takedown(p, discovered=True)
                continue
            # Ringen: Ziel steht, Verdacht waechst, halb gedreht nur
            # halbes Tempo. Erreicht der Verdacht 1, ist es vorbei.
            n.hitstun = max(_status_secs(getattr(n, 'hitstun', 0.0)),
                            0.12)
            n.windup = 0.0
            rate = 1.0 if behind < D.BAL['takedown_behind_cos'] else 0.5
            td[1] = t + max(0.0, dt) * rate
            if td[1] >= hold:
                self.finish_takedown(p)
                continue
            n.suspicion = _finite(getattr(n, 'suspicion', 0.0)) \
                + max(0.0, dt) * 0.35
            n.suspicion_pos = (p.x, p.y)
            if n.suspicion >= 1.0:
                self.cancel_takedown(p, discovered=True)

    # ------------------------------------------------------------------
    # Fesseln ehrlich: geduckt E an Schlafenden/Betaeubten bindet
    # sie fuer bind_s (Roboter-Klemme bind_robot_s), stehend E
    # bleibt Ziehen. Gefesselte bewegen sich nicht, nehmen nichts
    # wahr und melden nichts; wach rufen sie laut um Hilfe, die
    # eigene Fraktion loest die Fesseln (check_downed), Ablauf
    # macht ehrlich frei mit Verdacht/Suche am Ort.
    def bind_plan(self, p, n):
        """(Kanal_s, Fessel_s, Roboter) oder None, wenn Fesseln
        ehrlich nicht geht (wach/tot/immun/eingefroren/schon
        gefesselt/zu weit/keine Sichtlinie). Reine Pruefung."""
        bal = D.BAL
        if p is None or n is None:
            return None
        if (getattr(p, 'downed', False) or getattr(p, 'drag', None)
                or getattr(p, 'hideout', None) is not None
                or _status_secs(getattr(p, 'freeze', 0.0)) > 0
                or _status_secs(getattr(p, 'stun', 0.0)) > 0):
            return None
        if (getattr(n, 'dead', False) or getattr(n, 'boss', False)
                or getattr(n, 'psycho', False)
                or getattr(n, 'flying', False)
                or getattr(n, 'kind', '') in ('hostage', 'reindeer',
                                              'drone')
                or getattr(n, 'faction', '') == 'ally'
                or getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES
                or getattr(n, 'ev_prisoner', False)
                or _status_secs(getattr(n, 'bound_t', 0.0)) > 0
                or _status_secs(getattr(n, 'freeze', 0.0)) > 0):
            return None
        if not (_status_secs(getattr(n, 'sleep', 0.0)) > 0
                or _status_secs(getattr(n, 'stun', 0.0)) > 0
                or _status_secs(getattr(n, 'surrender_t', 0.0)) > 0):
            return None
        if math.hypot(n.x - p.x, n.y - p.y) > bal['drag_range']:
            return None
        if not self.world.los(p.x, p.y, n.x, n.y):
            return None
        hold = bal['bind_hold']
        robot = getattr(n, 'body', '') == 'robot'
        dur = bal['bind_robot_s'] if robot else bal['bind_s']
        if getattr(n, 'kind', '') in ('heavy', 'swat', 'maxtac',
                                      'terminator'):
            hold *= bal['bind_heavy_hold_mult']
            dur *= bal['bind_heavy_s_mult']
        if getattr(n, 'kind', '') in ('ninja', 'elfbot'):
            hold *= bal['bind_fast_hold_mult']
        elite = len(getattr(n, 'affixes', None) or ())
        if elite:
            hold *= bal['bind_elite_hold_mult'] ** elite
            dur *= bal['bind_elite_s_mult'] ** elite
        return (hold, dur, robot)

    def apply_bind(self, p, n):
        """Fesseln nach abgeschlossenem Kanal; validiert erneut,
        damit ein aufgewachtes/verschwundenes Ziel nie still
        gefesselt wird. Zeugen melden wie bei jedem Angriff."""
        plan = self.bind_plan(p, n)
        if plan is None:
            return False
        _hold, dur, robot = plan
        n.bound_t = dur
        n.bound_max = dur
        # Ergeben ehrlich: Fesseln ersetzt die Haende hoch, die
        # gefallene Waffe bleibt weg.
        n.surrender_t = 0.0
        n.surrender_weapon = None
        n.bound_shout_t = D.BAL['bind_struggle_every']
        n.state = 'calm'
        n.target = None
        n.windup = 0.0
        n.goal = None
        n.path = None
        if hasattr(p, 'break_cloak'):
            p.break_cloak()          # Haende an den Seilen
        # Opfer schlaeft/ist aus: kein Zeuge seiner selbst, andere
        # Zeugen und Polizei-Funk zaehlen echt (wie Niederschlag).
        if getattr(n, 'faction', '') in ('civil', 'law'):
            self.crime(n)
        self.float_text(
            n.x, n.y - 62,
            ('GEKLEMMT · %d s' % int(round(dur))) if robot else
            ('GEFESSELT · %d s' % int(round(dur))),
            (255, 210, 140), 13)
        self.sfx('melee_hit', p.x, p.y, 0.3)
        return True

    def release_bound(self, n, reason='helper'):
        """Fesseln ehrlich loesen: helper/player = befreit (dann
        normales Aufwachen/Suchen), break = Ablauf, Opfer kommt
        selbst frei und sucht/flieht mit Verdacht am Ort."""
        if _status_secs(getattr(n, 'bound_t', 0.0)) <= 0:
            return False
        n.bound_t = 0.0
        n.bound_max = 0.0
        n.bound_shout_t = 0.0
        down = (_status_secs(getattr(n, 'sleep', 0.0)) > 0
                or _status_secs(getattr(n, 'stun', 0.0)) > 0
                or _status_secs(getattr(n, 'freeze', 0.0)) > 0)
        if reason == 'break':
            self.noise(n.x, n.y, D.BAL['bind_break_noise'], n)
            self.float_text(n.x, n.y - 62, 'FESSELN GESPRENGT!',
                            (255, 150, 120), 13)
            if not down and not getattr(n, 'dead', False):
                n.suspicion = D.BAL['bind_suspicion']
                n.suspicion_pos = (n.x, n.y)
                n.hitstun = max(_status_secs(
                    getattr(n, 'hitstun', 0.0)),
                    D.BAL['bind_groggy_s'])
                if getattr(n, 'faction', '') == 'civil' \
                        or (getattr(n, 'st', {}) or {}).get('flee'):
                    n.state = 'flee'
                    n.flee_t = max(_status_secs(
                        getattr(n, 'flee_t', 0.0)), 4.0)
                    n.goal = None
                else:
                    n.alerted = True
                    n.state = 'search'
                    n.goal = (n.x, n.y)
                    n.search_t = D.BAL['down_search_s']
                    n.path = None
            self.toast('Jemand hat sich aus den Fesseln befreit - '
                       'der Ort wird abgesucht.', (255, 190, 120))
        elif not down and not getattr(n, 'dead', False):
            # Wach befreit: kurz benommen, dann Ort absuchen/fliehen
            # statt so zu tun, als waere nichts gewesen.
            n.hitstun = max(_status_secs(getattr(n, 'hitstun', 0.0)),
                            D.BAL['bind_groggy_s'])
            n.suspicion = max(_finite(getattr(n, 'suspicion', 0.0)),
                              D.BAL['bind_suspicion'])
            n.suspicion_pos = (n.x, n.y)
            if getattr(n, 'faction', '') == 'civil' \
                    or (getattr(n, 'st', {}) or {}).get('flee'):
                n.state = 'flee'
                n.flee_t = max(_status_secs(
                    getattr(n, 'flee_t', 0.0)), 4.0)
                n.goal = None
            else:
                n.alerted = True
                n.state = 'search'
                n.goal = (n.x, n.y)
                n.search_t = D.BAL['down_search_s']
                n.path = None
        return True

    def update_bound(self, dt):
        """Fessel-Restzeit, Strampeln (schlafend, leise) und Rufen
        (wach, laut: Patrouillen suchen am Ort). Ablauf = frei."""
        bal = D.BAL
        dt = max(0.0, _finite(dt))
        if dt <= 0:
            return
        for n in list(getattr(self, 'active', ()) or ()):
            left = _status_secs(getattr(n, 'bound_t', 0.0))
            if left <= 0:
                continue
            if getattr(n, 'dead', False) \
                    or getattr(n, 'faction', '') == 'ally' \
                    or getattr(n, 'boss', False) \
                    or getattr(n, 'psycho', False):
                # Uebernommen/immun: Fesseln halten ehrlich nicht.
                n.bound_t = 0.0
                n.bound_max = 0.0
                continue
            left -= dt
            if left <= 0:
                n.bound_t = 0.0
                if getattr(n, 'stashed_in', None) is not None:
                    n.bound_max = 0.0
                    n.bound_shout_t = 0.0
                    continue
                # release_bound braucht bound_t > 0 als Beleg
                n.bound_t = 0.001
                self.release_bound(n, 'break')
                continue
            n.bound_t = left
            n.moving = False
            n.windup = 0.0
            n.target = None
            shout = _status_secs(getattr(n, 'bound_shout_t', 0.0)) - dt
            if shout > 0:
                n.bound_shout_t = shout
                continue
            n.bound_shout_t = bal['bind_struggle_every']
            down = (_status_secs(getattr(n, 'sleep', 0.0)) > 0
                    or _status_secs(getattr(n, 'stun', 0.0)) > 0
                    or _status_secs(getattr(n, 'freeze', 0.0)) > 0)
            _stashed = getattr(n, 'stashed_in', None) is not None
            if down:
                self.noise(n.x, n.y,
                           bal['stash_struggle_noise'] if _stashed
                           else bal['bind_struggle_noise'], n,
                           quiet=True)
                n.bark = ['*strampelt*', 1.2]
            else:
                self.noise(n.x, n.y,
                           bal['stash_shout_noise'] if _stashed
                           else bal['bind_shout_noise'], n)
                n.bark = ['HILFE! GEFESSELT!', 1.6]
                self.float_text(n.x, n.y - 62, 'HILFE!',
                                (255, 190, 120), 13)

    # ------------------------------------------------------------------
    # Verhoer ehrlich: geduckt E an wach Gefesselten verhoert
    # statt zu loesen (danach loest geduckt E wie bisher).
    # Ertrag einmal je Person: Intel-Markierungen der eigenen
    # Fraktion durch Waende, Konzern/Polizei/Roboter auch
    # Kameras/Geschuetze, Wachen/Schwere mit Schluesselkarte.
    def interrogate_plan(self, p, n):
        """(Kanal_s, Laerm_px, Roboter, Schluesselkarte) oder
        None, wenn Verhoer ehrlich nicht geht (schlaeft/tot/
        immun/schon verhoert/zu weit/keine Sichtlinie)."""
        bal = D.BAL
        if p is None or n is None:
            return None
        if (getattr(p, 'downed', False) or getattr(p, 'drag', None)
                or getattr(p, 'hideout', None) is not None
                or _status_secs(getattr(p, 'freeze', 0.0)) > 0
                or _status_secs(getattr(p, 'stun', 0.0)) > 0):
            return None
        robot = getattr(n, 'body', '') == 'robot'
        if (getattr(n, 'dead', False) or getattr(n, 'boss', False)
                or getattr(n, 'psycho', False)
                or getattr(n, 'flying', False)
                or getattr(n, 'kind', '') in ('hostage', 'reindeer',
                                              'drone')
                or getattr(n, 'faction', '') == 'ally'
                or getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES
                or getattr(n, 'ev_prisoner', False)
                or getattr(n, 'interrogated', False)
                or getattr(n, 'stashed_in', None) is not None
                or _status_secs(getattr(n, 'bound_t', 0.0)) <= 0
                or _status_secs(getattr(n, 'sleep', 0.0)) > 0
                or _status_secs(getattr(n, 'freeze', 0.0)) > 0
                or (not robot
                    and _status_secs(getattr(n, 'stun', 0.0)) > 0)):
            return None
        if math.hypot(n.x - p.x, n.y - p.y) > bal['drag_range']:
            return None
        if not self.world.los(p.x, p.y, n.x, n.y):
            return None
        hold = bal['interrogate_hold']
        noise = bal['interrogate_noise']
        if getattr(n, 'kind', '') in ('heavy', 'swat', 'maxtac',
                                      'terminator'):
            hold *= bal['interrogate_heavy_mult']
        elite = len(getattr(n, 'affixes', None) or ())
        if elite:
            hold *= bal['interrogate_elite_mult'] ** elite
        _maxhp = _finite(getattr(n, 'maxhp', 0.0))
        frac = (_finite(getattr(n, 'hp', 0.0)) / _maxhp
                if _maxhp > 0 else None)
        if frac is not None and frac < bal['interrogate_lowhp_frac']:
            hold *= bal['interrogate_lowhp_mult']
        if getattr(p, 'disguise', None) \
                and getattr(p, 'disguise', None) == getattr(n, 'faction', ''):
            hold *= bal['interrogate_disguise_mult']
            noise *= bal['interrogate_disguise_noise_mult']
        if robot and getattr(p, 'cls', '') == 'hacker':
            hold *= bal['interrogate_hacker_robot_mult']
        card = getattr(n, 'kind', '') in ('guard', 'heavy', 'swat',
                                          'maxtac', 'terminator')
        return (hold, noise, robot, card)

    def apply_interrogate(self, p, n):
        """Verhoer nach abgeschlossenem Kanal; validiert erneut.
        Markiert ehrlich nur, was es gibt, und zaehlt es."""
        plan = self.interrogate_plan(p, n)
        if plan is None:
            return False
        _hold, _noise, robot, card = plan
        bal = D.BAL
        n.interrogated = True
        if hasattr(p, 'break_cloak'):
            p.break_cloak()          # Stimme verrät die Tarnung
        fac = getattr(n, 'faction', '')
        marked = 0
        for o in getattr(self, 'npcs', ()) or ():
            if o is n or getattr(o, 'dead', False) \
                    or getattr(o, 'faction', '') != fac \
                    or getattr(o, 'kind', '') in ('hostage', 'reindeer'):
                continue
            o.intel_mark_t = max(_status_secs(
                getattr(o, 'intel_mark_t', 0.0)),
                bal['interrogate_intel_s'])
            marked += 1
        systems = 0
        if robot or fac in ('corp', 'law'):
            for pr in getattr(self, 'props', ()) or ():
                if getattr(pr, 'kind', '') in ('camera', 'turret') \
                        and not getattr(pr, 'dead', False):
                    pr.intel_mark_t = max(_status_secs(
                        getattr(pr, 'intel_mark_t', 0.0)),
                        bal['interrogate_intel_s'])
                    systems += 1
        if card:
            p.add_item('keycard')
        if fac in ('civil', 'law'):
            self.crime(n)
        n.bark = ['Okay! Okay! Ich sag alles!', 2.0] if not robot \
            else ['*Speicher ausgelesen*', 2.0]
        self.float_text(n.x, n.y - 62,
                        'VERHÖRT · %d markiert' % (marked + systems),
                        (170, 240, 255), 13)
        self.toast('Verhör: %d Leute%s für %d s durch Wände '
                   'markiert%s.' % (
                       marked,
                       ' + %d Systeme' % systems if systems else '',
                       int(bal['interrogate_intel_s']),
                       ' · Schlüsselkarte genommen' if card else ''),
                   (170, 240, 255))
        self.sfx('hack_done', p.x, p.y, 0.4)
        return True

    def update_intel(self, dt):
        """Intel-Markierungen laufen ehrlich ab."""
        dt = max(0.0, _finite(dt))
        if dt <= 0:
            return
        for o in list(getattr(self, 'npcs', ()) or ()):
            left = _status_secs(getattr(o, 'intel_mark_t', 0.0))
            if left > 0:
                o.intel_mark_t = max(0.0, left - dt)
        for pr in list(getattr(self, 'props', ()) or ()):
            left = _status_secs(getattr(pr, 'intel_mark_t', 0.0))
            if left > 0:
                pr.intel_mark_t = max(0.0, left - dt)

    # ------------------------------------------------------------------
    # Ergeben ehrlich: stehend E an einem isolierten, ahnungslosen
    # Bewaffneten im Anschlag zwingt ihn zur Aufgabe statt ihn zu
    # toeten/niederzuschlagen. Waffe faellt, Haende hoch fuer
    # surrender_s, geduckt E fesselt dann (Verhoer danach).
    # Eigene Leute in Sicht geben Mut, Zeugen retten ihn,
    # Weggehen laesst die Zeit ehrlich ablaufen.
    def _surrender_allies(self, n):
        """Wache eigene Leute, die das Ziel sehen (Mut/Rettung)."""
        out = []
        for o in getattr(self, 'active', ()) or ():
            if o is n or getattr(o, 'dead', False) \
                    or getattr(o, 'faction', '') != getattr(n, 'faction', '') \
                    or getattr(o, 'faction', '') in ('civil', 'ally') \
                    or _status_secs(getattr(o, 'sleep', 0.0)) > 0 \
                    or _status_secs(getattr(o, 'stun', 0.0)) > 0 \
                    or _status_secs(getattr(o, 'freeze', 0.0)) > 0 \
                    or _status_secs(getattr(o, 'bound_t', 0.0)) > 0 \
                    or _status_secs(getattr(o, 'surrender_t', 0.0)) > 0 \
                    or getattr(o, 'boss', False) \
                    or getattr(o, 'psycho', False):
                continue
            if math.hypot(o.x - n.x, o.y - n.y) \
                    > D.BAL['surrender_ally_range']:
                continue
            if self.world.los(o.x, o.y, n.x, n.y):
                out.append(o)
        return out

    def surrender_plan(self, p, n):
        """(Kanal_s, Ruf_px, eigene Leute) oder None, wenn Aufgabe
        ehrlich nicht geht (immun/alarmiert/Kampf/schlaeft/nicht
        im Anschlag/zu weit/Wand/eigene Leute geben Mut).
        Reine Pruefung, kein Zustand."""
        bal = D.BAL
        if p is None or n is None:
            return None
        if (getattr(p, 'downed', False) or getattr(p, 'drag', None)
                or getattr(p, 'hideout', None) is not None
                or getattr(p, 'sneaking', False)
                or _status_secs(getattr(p, 'freeze', 0.0)) > 0
                or _status_secs(getattr(p, 'stun', 0.0)) > 0
                or _status_secs(getattr(p, 'cloak', 0.0)) > 0):
            return None
        if (getattr(n, 'dead', False) or getattr(n, 'boss', False)
                or getattr(n, 'psycho', False)
                or getattr(n, 'flying', False)
                or getattr(n, 'body', '') == 'robot'
                or getattr(n, 'kind', '') in (
                    'hostage', 'reindeer', 'drone', 'heavy', 'swat',
                    'maxtac', 'terminator', 'ninja', 'elfbot',
                    'civilian', 'hobo', 'merchant')
                or getattr(n, 'faction', '') not in ('gang', 'corp',
                                                     'law')
                or not getattr(n, 'weapon', None)
                or getattr(n, 'affixes', None)
                or getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES
                or getattr(n, 'ev_prisoner', False)
                or getattr(n, 'stashed_in', None) is not None
                or _status_secs(getattr(n, 'bound_t', 0.0)) > 0
                or _status_secs(getattr(n, 'surrender_t', 0.0)) > 0
                or _status_secs(getattr(n, 'sleep', 0.0)) > 0
                or _status_secs(getattr(n, 'stun', 0.0)) > 0
                or _status_secs(getattr(n, 'freeze', 0.0)) > 0
                or getattr(n, 'state', '') == 'combat'
                or getattr(n, 'alerted', False)
                or getattr(n, 'provoked', False)):
            return None
        try:
            susp = float(getattr(n, 'suspicion', 0.0))
        except Exception:
            return None
        if not math.isfinite(susp) or susp >= 0.5:
            return None
        dx, dy = n.x - p.x, n.y - p.y
        d = math.hypot(dx, dy)
        if d <= 0 or d > bal['surrender_range']:
            return None
        # Waffe im Anschlag: Bruder sieht das Ziel echt an.
        aim = (math.cos(_finite(getattr(p, 'ang', 0.0))) * dx
               + math.sin(_finite(getattr(p, 'ang', 0.0))) * dy) / d
        if aim <= 0.7:
            return None
        if not self.world.los(p.x, p.y, n.x, n.y):
            return None
        _maxhp = _finite(getattr(n, 'maxhp', 0.0))
        frac = (_finite(getattr(n, 'hp', 0.0)) / _maxhp
                if _maxhp > 0 else None)
        wounded = frac is not None and frac < bal['surrender_lowhp_frac']
        allies = self._surrender_allies(n)
        if allies and not wounded:
            return None      # eigene Leute geben Mut
        hold = bal['surrender_hold']
        if allies:
            hold *= bal['surrender_ally_mult']
        if wounded:
            hold *= bal['surrender_lowhp_mult']
        # Zweiter Bruder ebenfalls im Anschlag: mehr Druck.
        for q in getattr(self, 'players', ()) or ():
            if q is p or getattr(q, 'downed', False):
                continue
            qd = math.hypot(n.x - q.x, n.y - q.y)
            if 0 < qd <= bal['surrender_range'] and (
                    math.cos(_finite(getattr(q, 'ang', 0.0)))
                    * (n.x - q.x)
                    + math.sin(_finite(getattr(q, 'ang', 0.0)))
                    * (n.y - q.y)) / qd > 0.7 \
                    and self.world.los(q.x, q.y, n.x, n.y):
                hold *= bal['surrender_brother_mult']
                break
        if getattr(p, 'disguise', None) \
                and getattr(p, 'disguise', None) == getattr(n, 'faction', ''):
            hold *= bal['surrender_disguise_mult']
        return (hold, bal['surrender_noise'], len(allies))

    def surrender_blocked(self, p, n):
        """True, wenn nur eigene Leute in Sicht die Aufgabe
        verhindern (ehrlicher Hinweis statt stillem Nichts)."""
        if self.surrender_plan(p, n) is not None:
            return False
        # Plan ohne Verbündete simulieren: kurz Fraktion der
        # Verbündeten ausblenden geht nicht -- stattdessen die
        # übrigen Bedingungen über einen verwundeten Zwilling
        # prüfen ist falsch. Direkt: Ziel sonst gültig?
        if n is None or not self._surrender_allies(n):
            return False
        _hp = getattr(n, 'hp', None)
        try:
            n.hp = 0.01 * max(1.0, _finite(getattr(n, 'maxhp', 1.0)))
            return self.surrender_plan(p, n) is not None
        finally:
            n.hp = _hp

    def apply_surrender(self, p, n):
        """Aufgabe nach abgeschlossenem Kanal; validiert erneut,
        damit ein inzwischen alarmiertes Ziel nie still aufgibt."""
        plan = self.surrender_plan(p, n)
        if plan is None:
            return False
        n.surrender_t = D.BAL['surrender_s']
        n.surrender_known = {id(o) for o in self._surrender_allies(n)}
        n.surrender_weapon = getattr(n, 'weapon', None)
        n.weapon = None
        n.state = 'calm'
        n.target = None
        n.windup = 0.0
        n.goal = None
        n.path = None
        n.suspicion = 0.0
        n.suspicion_pos = None
        n.bark = ['Okay! Nicht schießen!', 2.4]
        if getattr(n, 'faction', '') == 'law':
            self.crime(n)
        record_mission_damage(
            n, 'sozial',
            max(0.0, _finite(getattr(n, 'hp', 0.0)))
            + max(0.0, _finite(getattr(n, 'shield', 0.0))))
        self.float_text(n.x, n.y - 62,
                        'ERGIBT SICH · %d s · geduckt E fesselt'
                        % int(D.BAL['surrender_s']),
                        (170, 255, 190), 13)
        self.sfx('door_open', n.x, n.y, 0.35)
        return True

    def end_surrender(self, n, reason='timeout'):
        """Aufgabe ehrlich beenden: timeout/rescue = er flieht
        oder sucht mit Verdacht, Waffe kommt zurueck."""
        if _status_secs(getattr(n, 'surrender_t', 0.0)) <= 0:
            return False
        n.surrender_t = 0.0
        if getattr(n, 'surrender_weapon', None):
            n.weapon = n.surrender_weapon
        n.surrender_weapon = None
        if getattr(n, 'dead', False) \
                or _status_secs(getattr(n, 'bound_t', 0.0)) > 0:
            return True
        n.suspicion = max(_finite(getattr(n, 'suspicion', 0.0)),
                          D.BAL['surrender_suspicion'])
        n.suspicion_pos = (n.x, n.y)
        n.hitstun = max(_status_secs(getattr(n, 'hitstun', 0.0)), 0.5)
        if (getattr(n, 'st', {}) or {}).get('flee'):
            n.state = 'flee'
            n.flee_t = max(_status_secs(getattr(n, 'flee_t', 0.0)), 4.0)
            n.goal = None
        else:
            n.alerted = True
            n.state = 'search'
            n.goal = (n.x, n.y)
            n.search_t = D.BAL['down_search_s']
            n.path = None
        self.float_text(n.x, n.y - 62,
                        'GERETTET!' if reason == 'rescue'
                        else 'HÄNDE RUNTER - ER FLIEHT/SUCHT!',
                        (255, 170, 120), 13)
        return True

    def update_surrender(self, dt):
        """Restzeit, Bewachung und Rettung: Ein Bruder in
        surrender_guard_range haelt die Aufgabe, sonst laeuft
        die Zeit; eigene Leute, die ihn so sehen, retten ihn
        und suchen am Ort."""
        dt = max(0.0, _finite(dt))
        if dt <= 0:
            return
        for n in list(getattr(self, 'active', ()) or ()):
            left = _status_secs(getattr(n, 'surrender_t', 0.0))
            if left <= 0:
                continue
            if getattr(n, 'dead', False) \
                    or getattr(n, 'faction', '') == 'ally' \
                    or getattr(n, 'boss', False) \
                    or getattr(n, 'psycho', False) \
                    or _status_secs(getattr(n, 'bound_t', 0.0)) > 0:
                n.surrender_t = 0.0
                n.surrender_weapon = None
                continue
            _known = getattr(n, 'surrender_known', None) or set()
            allies = [o for o in self._surrender_allies(n)
                      if id(o) not in _known]
            if allies:
                for o in allies:
                    o.alerted = True
                    o.state = 'search'
                    o.goal = (n.x, n.y)
                    o.search_t = D.BAL['down_search_s']
                    o.path = None
                    o.bark = ['He! Hände runter, wir holen dich!', 2.0]
                self.noise(n.x, n.y, D.BAL['surrender_noise'], n)
                self.end_surrender(n, 'rescue')
                continue
            guarded = any(
                not getattr(q, 'downed', False)
                and getattr(q, 'hideout', None) is None
                and math.hypot(n.x - q.x, n.y - q.y)
                <= D.BAL['surrender_guard_range']
                and self.world.los(q.x, q.y, n.x, n.y)
                for q in getattr(self, 'players', ()) or ())
            n.moving = False
            n.windup = 0.0
            n.target = None
            if guarded:
                continue        # bewacht: Zeit steht ehrlich still
            left -= dt
            if left <= 0:
                self.end_surrender(n, 'timeout')
            else:
                n.surrender_t = left

    def throw_distraction(self, p):
        """Ablenkung ehrlich: Flasche fliegt echt in Blickrichtung
        und zerschellt an der ersten Wand / am ersten Prop, sonst
        nach distract_range. Kein Schaden, kein Alarm am Bruder --
        der Laerm entsteht erst am Aufprallort."""
        if getattr(p, 'downed', False) or getattr(p, 'drag', None):
            return False
        bal = D.BAL
        dx, dy = math.cos(p.ang), math.sin(p.ang)
        sx, sy = p.x + dx * 18.0, p.y - 22.0 + dy * 18.0
        tx, ty = p.x + dx * bal['distract_range'], p.y + dy * bal['distract_range']
        best_t = 1.0
        try:
            hits = self.world.segment_tile_hits(sx, sy, tx, ty)
            if hits:
                best_t = min(best_t, hits[0][0])
        except Exception:
            pass
        for _owner, rect, _cells in list(
                getattr(self.world, 'prop_blocks', {}).values()):
            hit = segment_rect_hit(sx, sy, tx, ty, rect)
            if hit is not None and hit[0] > 0.02:
                best_t = min(best_t, hit[0])
        ix, iy = sx + (tx - sx) * best_t, sy + (ty - sy) * best_t
        dist = math.hypot(ix - sx, iy - sy)
        dur = max(0.12, dist / bal['distract_speed'])
        lst = getattr(self, 'distractions', None)
        if lst is None:
            lst = self.distractions = []
        lst.append({'x': sx, 'y': sy, 'sx': sx, 'sy': sy,
                    'tx': ix, 'ty': iy, 't': 0.0, 'dur': dur,
                    'src': p})
        self.sfx('melee_swing', p.x, p.y, 0.25)
        return True

    def distract_impact(self, x, y):
        """Aufprall: wache Patrouillen suchen am Glas, nicht am
        Bruder. Kampf/Boss/Schlaf ignorieren, Zivilisten drehen
        nur den Kopf, Waende daempfen wie bei anderem Laerm.
        Wiederholung in distract_memory_s: halb, dann erkannt."""
        bal = D.BAL
        radius = bal['distract_noise']
        try:
            radius *= self.weather.noise_mult
        except Exception:
            pass
        self.sfx('glass', x, y, 0.7)
        self.ring(x, y, 54, (170, 230, 255))
        now = float(getattr(self, 'total_time', 0.0) or 0.0)
        lured = 0
        for n in list(getattr(self, 'active', ()) or ()):
            if (n.dead or n.state in ('combat', 'flee')
                    or getattr(n, 'boss', False)
                    or n.faction == 'ally'
                    or n.sleep > 0 or n.stun > 0 or n.freeze > 0
                    or getattr(n, 'ev_prisoner', False)
                    or n.kind in ('reindeer', 'hostage')
                    or getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES):
                continue
            d = math.hypot(n.x - x, n.y - y)
            if d >= radius:
                continue
            heard = d < radius * (1.0 if self.world.los(n.x, n.y, x, y)
                                  else bal['noise_wall_mult'])
            if not heard:
                continue
            if n.faction == 'civil':
                n.ang = math.atan2(y - n.y, x - n.x)
                continue
            if not (n.faction in ('gang', 'corp', 'law')
                    or getattr(n, 'psycho', False)):
                continue
            last = float(getattr(n, 'distract_last', -9999.0))
            count = int(getattr(n, 'distract_n', 0) or 0) \
                if now - last <= bal['distract_memory_s'] else 0
            n.distract_last = now
            if count >= 2:
                n.distract_n = count
                self.float_text(n.x, n.y - 62, 'TRICK ERKANNT',
                                (255, 200, 120), 13)
                continue
            n.distract_n = count + 1
            search_s = bal['distract_search_s'] * (0.5 if count == 1 else 1.0)
            n.state = 'search'
            n.goal = (x, y)
            n.search_t = max(getattr(n, 'search_t', 0.0), search_s)
            n.path = None
            n.ang = math.atan2(y - n.y, x - n.x)
            self.float_text(n.x, n.y - 62, 'GLAS!',
                            (170, 230, 255), 13)
            lured += 1
        return lured

    def update_distractions(self, dt):
        lst = getattr(self, 'distractions', None)
        if not lst:
            return
        keep = []
        for b in lst:
            b['t'] += dt
            f = min(1.0, b['t'] / max(0.01, b['dur']))
            b['x'] = b['sx'] + (b['tx'] - b['sx']) * f
            b['y'] = b['sy'] + (b['ty'] - b['sy']) * f
            b['z'] = math.sin(f * math.pi) * 46.0
            if f >= 1.0:
                self.distract_impact(b['tx'], b['ty'])
            else:
                keep.append(b)
        self.distractions = keep


    # ------------------------------------------------ Verkleidung ehrlich
    def disguise_target(self, p):
        """Naechste Uniform-Quelle in Reichweite oder None.

        Bewusstlose/Gefesselte und Leichen von Gang/Konzern/Polizei,
        keine Roboter, Bosse, Cyberpsychos, Verbuendeten, Geiseln
        oder schon Ausgezogenen. Eingefrorene gehen nicht (steif).
        Rueckgabe: (ziel, fraktion, integritaet, x, y)."""
        bal = D.BAL
        best = None
        for n in getattr(self, 'active', ()) or ():
            if (n.dead or n.boss or getattr(n, 'psycho', False)
                    or n.faction not in ('gang', 'corp', 'law')
                    or getattr(n, 'body', None) == 'robot'
                    or getattr(n, 'ev_prisoner', False)
                    or getattr(n, 'stripped', False)
                    or getattr(n, 'stashed_in', None) is not None
                    or n.kind in ('reindeer', 'hostage', 'drone',
                                  'elfbot')):
                continue
            _bound = _status_secs(getattr(n, 'bound_t', 0.0)) > 0
            if not (n.sleep > 0 or n.stun > 0 or _bound):
                continue
            if n.freeze > 0 and not _bound:
                continue
            d = math.hypot(n.x - p.x, n.y - p.y)
            if d >= bal['disguise_range']:
                continue
            integ = (bal['disguise_bound_integrity'] if _bound
                     else bal['disguise_down_integrity'])
            if best is None or d < best[0]:
                best = (d, (n, n.faction, integ, n.x, n.y))
        for b in getattr(self, 'bodies', ()) or ():
            if (b.get('robot') or b.get('stripped')
                    or b.get('faction') not in ('gang', 'corp', 'law')):
                continue
            d = math.hypot(b['x'] - p.x, b['y'] - p.y)
            if d >= bal['disguise_range']:
                continue
            if best is None or d < best[0]:
                best = (d, (b, b['faction'],
                            bal['disguise_dead_integrity'],
                            b['x'], b['y']))
        return best[1] if best else None

    def disguise_witnesses(self, p):
        """Wer sieht den Wechsel gerade wirklich? Wach, Sichtfeld,
        Sichtlinie -- Ruecken/Schlaf/Wand sehen nichts, Tarnung nur
        im Nahbereich. Die Quelle selbst zaehlt nicht."""
        out = []
        for n in getattr(self, 'active', ()) or ():
            if (n.dead or n.faction == 'ally'
                    or getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES
                    or n.sleep > 0 or n.stun > 0 or n.freeze > 0
                    or _status_secs(getattr(n, 'bound_t', 0.0)) > 0):
                continue
            sight = float(getattr(n, 'sight', 430.0) or 430.0)
            if getattr(p, 'cloak', 0.0) > 0:
                sight = min(sight, D.BAL['sight_cloak'])
            seen = n.perceive(p.x, p.y, sight) \
                if hasattr(n, 'perceive') else None
            if seen is None:
                continue
            # Test-Stubs liefern nur die Distanz, echte NPCs ein Paar.
            if not self.world.los(n.x, n.y, p.x, p.y):
                continue
            if hasattr(self, 'window_sill_hidden') \
                    and self.window_sill_hidden(n.x, n.y, p):
                continue
            if self.cover_hidden(n.x, n.y, p):
                continue   # Deckung ehrlich: Zeuge sieht nichts
            out.append(n)
        return out

    def disguise_hint(self, p):
        """Prompt vor dem H-Druck: Dauer, Zeugen, Folgen -- oder
        None, wenn es hier nichts zu nehmen gibt."""
        tgt = self.disguise_target(p)
        if tgt is None:
            return None
        _obj, fac, integ, x, y = tgt
        seen = self.disguise_witnesses(p)
        label = '%s-Uniform nehmen (H)' % D.DISGUISE_NAME[fac]
        desc = ('%s s halten · Rascheln bis %d px · Uniform %d%% · '
                'eigene Fraktion kontrolliert erst ab %d px · %s'
                % (_sek(D.BAL['disguise_hold']),
                   int(D.BAL['disguise_noise']),
                   int(round(integ * 100)),
                   int(D.BAL['disguise_inspect_range']),
                   'ACHTUNG: %d Zeuge(n) sehen den Wechsel - '
                   'Gesicht wird bekannt' % len(seen) if seen
                   else 'niemand sieht dich gerade'))
        return (label, x, y - 56, 0.0, desc)

    def start_disguise(self, p):
        """H: Uniform nehmen (Kanal) oder ablegen (Kanal). Haende
        voll, Boden, Versteck und Ziehen gehen ehrlich nicht."""
        if (getattr(p, 'downed', False) or getattr(p, 'hideout', None)
                or getattr(p, 'drag', None)
                or getattr(p, 'takedown', None)
                or getattr(p, 'disguise_change', None)):
            self.sfx('deny', p.x, p.y, 0.4)
            return False
        tgt = self.disguise_target(p)
        if tgt is not None:
            if getattr(p, 'disguise', None) == tgt[1]:
                self.float_text(p.x, p.y - 66,
                                'Schon als %s verkleidet'
                                % D.DISGUISE_NAME[tgt[1]],
                                (255, 210, 140), 13)
                return False
            p.disguise_change = [tgt, 0.0, D.BAL['disguise_hold'],
                                 'take']
        elif getattr(p, 'disguise', None):
            p.disguise_change = [None, 0.0,
                                 D.BAL['disguise_off_hold'], 'off']
        else:
            self.sfx('deny', p.x, p.y, 0.4)
            self.float_text(p.x, p.y - 66,
                            'Keine Uniform in Reichweite',
                            (255, 200, 120), 13)
            return False
        if hasattr(p, 'break_cloak'):
            p.break_cloak()
        return True

    def disguise_action_seen(self, p, radius, reason):
        """Lauter Schuss/Nahkampf vor Zeugen der eigenen Fraktion:
        Uniform fliegt auf. Leise Waffen (<=160 Laerm) und
        ungesehene Taten bleiben ehrlich unentdeckt."""
        fac = getattr(p, 'disguise', None)
        if not fac or _status_secs(
                getattr(p, 'disguise_known_t', 0.0)) > 0:
            return False
        seen = [n for n in self.disguise_witnesses(p)
                if n.faction == fac
                and math.hypot(n.x - p.x, n.y - p.y) < radius]
        if not seen:
            return False
        return self.blow_disguise(p, reason, seen)

    def blow_disguise(self, p, reason, witnesses=()):
        """Aufgeflogen: Gesicht ist der Fraktion bekannt, Zeugen
        suchen am Ort. Uniform bleibt an, taeuscht sie aber nicht."""
        if not getattr(p, 'disguise', None):
            return False
        p.disguise_known_t = D.BAL['disguise_known_s']
        self.float_text(p.x, p.y - 78, 'VERKLEIDUNG AUFGEFLOGEN!',
                        (255, 120, 90), 14)
        self.toast('%s: %s-Uniform aufgeflogen - Gesicht %d s '
                   'bekannt.' % (reason,
                                 D.DISGUISE_NAME[p.disguise],
                                 int(D.BAL['disguise_known_s'])),
                   (255, 170, 130))
        for n in witnesses or ():
            if n is not None and not getattr(n, 'dead', False) \
                    and hasattr(n, 'alert'):
                n.suspicion = 1.0
                n.alert(self, (p.x, p.y))
        return True

    def update_disguises(self, dt):
        """Kanal, bekanntes Gesicht, Uniform-Schaden und das
        Aufwachen ohne Uniform."""
        bal = D.BAL
        for p in getattr(self, 'players', ()) or ():
            if _status_secs(getattr(p, 'disguise_known_t', 0.0)) > 0:
                p.disguise_known_t = max(
                    0.0, p.disguise_known_t - dt)
            # Schaden zerreisst die Uniform ehrlich mit.
            hp = float(getattr(p, 'hp', 0.0) or 0.0)
            seen_hp = getattr(p, '_disguise_hp_seen', None)
            if getattr(p, 'disguise', None) and seen_hp is not None \
                    and hp < seen_hp:
                mx = float(getattr(p, 'maxhp', 1.0) or 1.0)
                p.disguise_integrity = max(
                    0.0, float(getattr(p, 'disguise_integrity', 1.0))
                    - (seen_hp - hp) / max(1.0, mx) * 1.5)
                if p.disguise_integrity <= 0:
                    p.disguise = None
                    p.disguise_known_t = 0.0
                    self.float_text(p.x, p.y - 78,
                                    'UNIFORM ZERSTÖRT!',
                                    (255, 140, 110), 14)
            p._disguise_hp_seen = hp
            ch = getattr(p, 'disguise_change', None)
            if not ch:
                continue
            tgt, t, need, mode = ch
            if getattr(p, 'downed', False) or p.freeze > 0 \
                    or p.stun > 0:
                p.disguise_change = None
                self.float_text(p.x, p.y - 66, 'Wechsel abgebrochen',
                                (255, 200, 120), 13)
                continue
            if mode == 'take':
                obj, fac, integ, x, y = tgt
                # Quelle noch da und noch bewusstlos/tot?
                if isinstance(obj, dict):
                    ok = obj in (getattr(self, 'bodies', None) or []) \
                        and not obj.get('stripped')
                    x, y = obj['x'], obj['y']
                else:
                    ok = (not obj.dead and not getattr(
                        obj, 'stripped', False)
                        and (obj.sleep > 0 or obj.stun > 0
                             or _status_secs(getattr(
                                 obj, 'bound_t', 0.0)) > 0))
                    x, y = obj.x, obj.y
                if not ok or math.hypot(x - p.x, y - p.y) \
                        > bal['disguise_range'] + 26.0:
                    p.disguise_change = None
                    self.float_text(p.x, p.y - 66,
                                    'Wechsel abgebrochen',
                                    (255, 200, 120), 13)
                    continue
            t += dt
            _every = bal['disguise_rustle_every']
            if int(t / _every) != int((t - dt) / _every):
                self.sfx('door_open', p.x, p.y, 0.25)
                self.noise(p.x, p.y, bal['disguise_noise'], p,
                           quiet=True)
            if t < need:
                ch[1] = t
                continue
            p.disguise_change = None
            if mode == 'off':
                p.disguise = None
                p.disguise_integrity = 1.0
                p.disguise_known_t = 0.0
                self.float_text(p.x, p.y - 66, 'Uniform abgelegt',
                                (190, 220, 255), 13)
                continue
            obj, fac, integ, x, y = tgt
            seen = [n for n in self.disguise_witnesses(p)
                    if n is not obj]
            if isinstance(obj, dict):
                obj['stripped'] = True
            else:
                obj.stripped = True
                obj.stripped_alerted = False
            p.disguise = fac
            p.disguise_integrity = integ
            p.disguise_known_t = 0.0
            p._disguise_hp_seen = float(getattr(p, 'hp', 0.0) or 0.0)
            self.sfx('door_open', p.x, p.y, 0.4)
            self.float_text(p.x, p.y - 78,
                            'Als %s verkleidet' % D.DISGUISE_NAME[fac],
                            (170, 255, 190), 14)
            if seen:
                self.blow_disguise(p, 'Wechsel gesehen', seen)
        # Ohne Uniform aufgewacht: Ruf, Suche, Fraktion weiss Bescheid.
        for n in list(getattr(self, 'active', ()) or ()):
            if (not getattr(n, 'stripped', False)
                    or getattr(n, 'stripped_alerted', False)
                    or n.dead or n.sleep > 0 or n.stun > 0
                    or n.freeze > 0
                    or _status_secs(getattr(n, 'bound_t', 0.0)) > 0
                    or getattr(n, 'stashed_in', None) is not None):
                continue
            n.stripped_alerted = True
            self.float_text(n.x, n.y - 62, 'MEINE UNIFORM!',
                            (255, 170, 130), 13)
            self.noise(n.x, n.y, bal['bind_shout_noise'], n)
            if hasattr(n, 'alert'):
                n.alert(self, (n.x, n.y))
            for p in getattr(self, 'players', ()) or ():
                if getattr(p, 'disguise', None) == n.faction \
                        and math.hypot(p.x - n.x, p.y - n.y) < 340 \
                        and self.world.los(n.x, n.y, p.x, p.y):
                    self.blow_disguise(p, 'Opfer aufgewacht', [n])

    def add_track(self, p):
        """Fussspuren ehrlich: nur tiefer Schnee traegt eine Spur
        (Eis/Strasse/Innen nicht). Richtung aus der Bewegung,
        Schleifen beim Ziehen = breite, langlebige Spur."""
        try:
            if self.world.tile(int(p.x // T), int(p.y // T)) != C.T_SNOW:
                return None
        except Exception:
            return None
        vx, vy = getattr(p, 'vx', 0.0), getattr(p, 'vy', 0.0)
        ln = math.hypot(vx, vy)
        if ln < 20.0:
            dx, dy = math.cos(p.ang), math.sin(p.ang)
        else:
            dx, dy = vx / ln, vy / ln
        drag = bool(getattr(p, 'drag', None))
        sneak = bool(getattr(p, 'sneaking', False)) and not drag
        w = getattr(self, 'weather', None)
        life = D.track_life(getattr(w, 'season', 'winter'),
                            getattr(w, 'state', ''), drag, sneak)
        tr = {'x': float(p.x), 'y': float(p.y) + 2.0, 'dx': dx,
              'dy': dy, 't': float(getattr(self, 'time', 0.0)),
              'life': life, 'drag': drag, 'sneak': sneak,
              'side': 1 if (len(getattr(self, 'tracks', ())) % 2) else -1}
        tracks = getattr(self, 'tracks', None)
        if tracks is None:
            tracks = self.tracks = []
        tracks.append(tr)
        if len(tracks) > D.BAL['track_max']:
            del tracks[:len(tracks) - int(D.BAL['track_max'])]
        return tr

    def track_strength(self, tr):
        """0..1 Frische; kaputt/alt ehrlich 0."""
        try:
            age = float(getattr(self, 'time', 0.0)) - float(tr['t'])
            life = float(tr['life'])
        except Exception:
            return 0.0
        if not (math.isfinite(age) and math.isfinite(life)) or life <= 0:
            return 0.0
        return max(0.0, min(1.0, 1.0 - age / life))

    def check_tracks(self, dt):
        """Patrouillen folgen frischen Spuren: nur wach, Sichtfeld,
        Sichtlinie und Licht am Spurort zaehlen. Erkennung baut sich
        sichtbar auf (Verdacht), dann sucht die Patrouille in
        Laufrichtung weiter -- kein Teleport-Wissen, keine Zivilisten,
        kein Folgen alter Spuren."""
        tracks = getattr(self, 'tracks', None)
        if not tracks:
            return
        self._track_t = getattr(self, '_track_t', 0.0) + dt
        if self._track_t < 0.25:
            return
        step, self._track_t = self._track_t, 0.0
        bal = D.BAL
        fresh = [tr for tr in tracks
                 if self.track_strength(tr) >= bal['track_fresh_min']]
        # Abgelaufene Spuren echt entfernen, nicht nur unsichtbar.
        self.tracks = [tr for tr in tracks
                       if self.track_strength(tr) > 0.0]
        if not fresh:
            return
        for n in list(getattr(self, 'active', ()) or ()):
            if (n.dead or n.state == 'combat' or n.faction == 'ally'
                    or n.faction == 'civil' or n.st['flee']
                    or n.sleep > 0 or n.stun > 0 or n.freeze > 0
                    or getattr(n, 'ev_prisoner', False)
                    or n.kind in ('reindeer', 'hostage')):
                continue
            if not (n.faction in ('gang', 'corp', 'law')
                    or getattr(n, 'psycho', False)):
                continue
            n.track_cd = max(0.0, getattr(n, 'track_cd', 0.0) - step)
            # Juengste sichtbare frische Spur gewinnt.
            best = None
            for tr in reversed(fresh):
                _exp = self.light_exposure(tr['x'], tr['y'])
                if n.perceive(tr['x'], tr['y'],
                              bal['track_sight']
                              * light_sight_mult(_exp)) is None:
                    continue
                if not self.world.los(n.x, n.y, tr['x'], tr['y']):
                    continue
                best = (tr, _exp)
                break
            if best is None:
                n.track_seen = max(0.0, getattr(n, 'track_seen', 0.0)
                                   - step / bal['body_decay_s'])
                continue
            tr, _exp = best
            detect = bal['track_detect_s'] * light_detect_mult(_exp)
            if tr.get('drag'):
                detect *= bal['track_drag_detect_mult']
            elif tr.get('sneak'):
                detect *= bal['sneak_track_detect_mult']
            n.track_seen = getattr(n, 'track_seen', 0.0) + step / detect
            if n.state != 'combat':
                n.suspicion = max(n.suspicion,
                                  min(0.99, n.track_seen))
                n.suspicion_pos = (tr['x'], tr['y'])
            if n.track_seen < 1.0 or n.track_cd > 0:
                continue
            n.track_seen = 0.0
            n.track_cd = bal['track_follow_s']
            n.suspicion = 0.0
            n.suspicion_pos = None
            gx = tr['x'] + tr['dx'] * bal['track_ahead']
            gy = tr['y'] + tr['dy'] * bal['track_ahead']
            if n.faction != 'civil':
                n.alerted = True
            n.state = 'search'
            n.goal = (gx, gy)
            n.search_t = max(getattr(n, 'search_t', 0.0),
                             bal['track_follow_s'])
            n.path = None
            n.ang = math.atan2(tr['dy'], tr['dx'])
            self.float_text(
                n.x, n.y - 62,
                'SCHLEIFSPUR!' if tr.get('drag') else 'FUSSSPUREN!',
                (190, 220, 255), 13)
            self.toast('Eine Patrouille folgt euren Spuren im '
                       'Schnee.', (190, 220, 255))

    def add_blood(self, a, dx, dy):
        """Blutspur ehrlich: ein Tropfen mit Laufrichtung. Innen
        waescht kein Wetter, draussen entscheidet blood_life."""
        frac = blood_frac(a)
        if frac is None or frac > D.BAL['blood_frac']:
            return None
        w = getattr(self, 'weather', None)
        indoor = bool(getattr(self, 'indoor', False))
        life = D.blood_life(getattr(w, 'season', 'winter'),
                            '' if indoor else getattr(w, 'state', ''))
        drop = {'x': float(a.x), 'y': float(a.y) + 3.0,
                'dx': float(dx), 'dy': float(dy),
                't': float(getattr(self, 'time', 0.0)), 'life': life,
                'heavy': frac <= D.BAL['blood_heavy_frac'],
                'player': bool(getattr(a, 'is_player', False)),
                'faction': getattr(a, 'faction', None)}
        blood = getattr(self, 'blood', None)
        if blood is None:
            blood = self.blood = []
        blood.append(drop)
        if len(blood) > D.BAL['blood_max']:
            del blood[:len(blood) - int(D.BAL['blood_max'])]
        return drop

    def blood_strength(self, drop):
        """0..1 Frische; kaputt/alt ehrlich 0."""
        try:
            age = float(getattr(self, 'time', 0.0)) - float(drop['t'])
            life = float(drop['life'])
        except Exception:
            return 0.0
        if not (math.isfinite(age) and math.isfinite(life)) or life <= 0:
            return 0.0
        return max(0.0, min(1.0, 1.0 - age / life))

    def update_blood(self, dt):
        """Verwundete tropfen nur in Bewegung: Stillstand hinterlaesst
        keine Spur, Heilen ueber blood_frac stoppt neue Tropfen.
        Geschwindigkeit aus echter Positionsdifferenz (auch Ziehen
        und Rueckstoss zaehlen), erster Tropfen sofort."""
        self._blood_t = getattr(self, '_blood_t', 0.0) + dt
        if self._blood_t < 0.1:
            return
        step, self._blood_t = self._blood_t, 0.0
        pos = getattr(self, '_blood_pos', None)
        if pos is None:
            pos = self._blood_pos = {}
        actors = list(getattr(self, 'players', ()) or ())
        actors += list(getattr(self, 'active', ()) or ())
        for a in actors:
            key = id(a)
            old = pos.get(key)
            pos[key] = (float(a.x), float(a.y))
            frac = blood_frac(a)
            if frac is None or frac > D.BAL['blood_frac'] or old is None:
                a.blood_drip_t = 0.0
                continue
            mx, my = float(a.x) - old[0], float(a.y) - old[1]
            dist = math.hypot(mx, my)
            if dist / step < D.BAL['blood_move_min']:
                continue
            a.blood_drip_t = getattr(a, 'blood_drip_t', 0.0) - step
            if a.blood_drip_t > 0:
                continue
            a.blood_drip_t = (D.BAL['blood_heavy_drip_s']
                              if frac <= D.BAL['blood_heavy_frac']
                              else D.BAL['blood_drip_s'])
            self.add_blood(a, mx / dist, my / dist)

    def check_blood(self, dt):
        """Frische Blutspur wird gelesen wie Fussspuren: nur wach,
        Sichtfeld, Sichtlinie und Licht am Tropfen. Patrouillen
        folgen Bruder-Blut, eigene Fraktion eigenem Blut, Polizei
        jedem; Zivilisten fliehen. Alte Tropfen verraten nichts."""
        blood = getattr(self, 'blood', None)
        if not blood:
            return
        self._blood_check_t = getattr(self, '_blood_check_t', 0.0) + dt
        if self._blood_check_t < 0.25:
            return
        step, self._blood_check_t = self._blood_check_t, 0.0
        bal = D.BAL
        fresh = [d for d in blood
                 if self.blood_strength(d) >= bal['blood_fresh_min']]
        self.blood = [d for d in blood if self.blood_strength(d) > 0.0]
        if not fresh:
            return
        for n in list(getattr(self, 'active', ()) or ()):
            if (n.dead or n.state in ('combat', 'flee')
                    or n.faction == 'ally'
                    or (n.st['flee'] and n.faction != 'civil')
                    or n.sleep > 0 or n.stun > 0
                    or n.freeze > 0 or getattr(n, 'ev_prisoner', False)
                    or n.kind in ('reindeer', 'hostage')):
                continue
            civil = n.faction == 'civil'
            if not (civil or n.faction in ('gang', 'corp', 'law')
                    or getattr(n, 'psycho', False)):
                continue
            n.blood_cd = max(0.0, getattr(n, 'blood_cd', 0.0) - step)
            best = None
            for d in reversed(fresh):
                if not civil and not d.get('player'):
                    # Eigenes Blut sucht die eigene Fraktion, die
                    # Polizei untersucht jedes Blut.
                    if n.faction != 'law' and d.get('faction') != n.faction:
                        continue
                _exp = self.light_exposure(d['x'], d['y'])
                if n.perceive(d['x'], d['y'],
                              bal['blood_sight']
                              * light_sight_mult(_exp)) is None:
                    continue
                if not self.world.los(n.x, n.y, d['x'], d['y']):
                    continue
                best = (d, _exp)
                break
            if best is None:
                n.blood_seen = max(0.0, getattr(n, 'blood_seen', 0.0)
                                   - step / bal['body_decay_s'])
                continue
            d, _exp = best
            detect = bal['blood_detect_s'] * light_detect_mult(_exp)
            if d.get('heavy'):
                detect *= bal['blood_heavy_detect_mult']
            n.blood_seen = getattr(n, 'blood_seen', 0.0) + step / detect
            if not civil and n.state != 'combat':
                n.suspicion = max(n.suspicion, min(0.99, n.blood_seen))
                n.suspicion_pos = (d['x'], d['y'])
            if n.blood_seen < 1.0 or n.blood_cd > 0:
                continue
            n.blood_seen = 0.0
            n.blood_cd = bal['blood_follow_s']
            if civil:
                n.state = 'flee'
                n.flee_t = max(getattr(n, 'flee_t', 0.0), 6.0)
                n.path = None
                self.float_text(n.x, n.y - 62, 'BLUT!', (255, 90, 100), 13)
                continue
            n.suspicion = 0.0
            n.suspicion_pos = None
            n.alerted = True
            n.state = 'search'
            n.goal = (d['x'] + d['dx'] * bal['blood_ahead'],
                      d['y'] + d['dy'] * bal['blood_ahead'])
            n.search_t = max(getattr(n, 'search_t', 0.0),
                             bal['blood_follow_s'])
            n.path = None
            n.ang = math.atan2(d['dy'], d['dx'])
            self.float_text(n.x, n.y - 62, 'BLUTSPUR!', (255, 90, 100), 13)
            if d.get('player'):
                self.toast('Eine Patrouille folgt eurer Blutspur. '
                           'Heilt euch über 35 % Leben.',
                           (255, 120, 130))

    def check_bodies(self, dt):
        """Leichen ehrlich: nur wach, im Sichtfeld und mit Sichtlinie
        wird ein Koerper in body_detect_s erkannt (Verdacht sichtbar
        ueber dem Kopf, Starren wie bei der Wahrnehmung). Eigene
        Fraktion sucht dann body_search_s am Fundort, Zivilisten
        fliehen und melden ungesehene Zivil-/Polizei-Tote, Polizei
        untersucht auch Gang-/Konzern-Leichen. Schlaf/Betaeubung/
        Einfrieren/Wand/Ruecken = kein Fund, Weggehen laesst den
        Erkennungsstand in body_decay_s vergessen."""
        bodies = getattr(self, 'bodies', None)
        if not bodies:
            return
        self._body_t = getattr(self, '_body_t', 0.0) + dt
        if self._body_t < 0.25:
            return
        step, self._body_t = self._body_t, 0.0
        bal = D.BAL
        for b in bodies:
            if b['found']:
                continue
            _exp = self.light_exposure(b['x'], b['y'])
            finder = None
            for n in self.active:
                if (n.dead or n.state == 'combat' or n.psycho
                        or n.faction == 'ally'
                        or n.sleep > 0 or n.stun > 0 or n.freeze > 0
                        or getattr(n, 'ev_prisoner', False)
                        or n.kind in ('reindeer', 'hostage')):
                    continue
                same = n.faction == b['faction'] and n.faction in (
                    'gang', 'corp', 'law')
                civil_find = (n.faction in ('civil', 'law')
                              and b['faction'] in ('civil', 'law', 'psycho'))
                law_invest = (n.faction == 'law'
                              and b['faction'] in ('gang', 'corp'))
                if not (same or civil_find or law_invest):
                    continue
                if n.perceive(b['x'], b['y'],
                              bal['body_sight']
                              * light_sight_mult(_exp)) is None:
                    continue
                if not self.world.los(n.x, n.y, b['x'], b['y']):
                    continue
                finder = n
                break
            if finder is None:
                b['seen'] = max(0.0, b['seen'] - step / bal['body_decay_s'])
                continue
            b['seen'] += step / (bal['body_detect_s']
                                 * light_detect_mult(_exp))
            if finder.state != 'combat':
                finder.suspicion = max(finder.suspicion,
                                       min(0.99, b['seen']))
                finder.suspicion_pos = (b['x'], b['y'])
            if b['seen'] < 1.0:
                continue
            b['found'] = True
            finder.suspicion = 0.0
            finder.suspicion_pos = None
            self.float_text(finder.x, finder.y - 62,
                            'WRACK ENTDECKT!' if b['robot']
                            else 'LEICHE ENTDECKT!',
                            (255, 190, 120), 13)
            if finder.st['flee'] or finder.faction == 'civil':
                finder.state = 'flee'
                finder.flee_t = max(getattr(finder, 'flee_t', 0.0), 6.0)
                finder.goal = None
                finder.say('civil_flee', 1.0, True)
            else:
                finder.alert(self, (b['x'], b['y']))
                finder.state = 'search'
                finder.goal = (b['x'], b['y'])
                finder.search_t = bal['body_search_s']
                finder.path = None
            if (not b['reported'] and b['faction'] in ('civil', 'law')
                    and finder.faction in ('civil', 'law')):
                b['reported'] = True
                _v = type('Body', (), {'x': b['x'], 'y': b['y'],
                                       'dead': True,
                                       'faction': b['faction']})()
                self.crime(_v)
            self.toast('Eine Leiche wurde entdeckt - der Ort wird '
                       'abgesucht.', (255, 190, 120))

    def check_downed(self, dt):
        """Bewusstlose ehrlich: Schlafende/Betaeubte/Eingefrorene
        werden entdeckt wie Leichen (nur wach, Sichtfeld, Sichtlinie,
        Verdacht sichtbar). Eigene Fraktion und Polizei gehen hin und
        ruetteln Schlaf/Betaeubung in down_wake_s wach (benommen,
        dann Ort absuchen); Eingefrorene kann man nicht wachruetteln.
        Zivilisten wecken Zivilisten, fliehen vor bewusstlosem
        Polizisten und melden ihn einmal. Gang/Konzern ignorieren
        Zivil-Bewusstlose, Zivilisten ignorieren Gang/Konzern.
        Aufwachen setzt Fund/Erkennung zurueck. Fesseln ehrlich:
        Gefesselte (auch wach rufende) werden genauso entdeckt;
        Helfer loesen erst die Fesseln (bind_helper_untie_s),
        danach wird erst wachgeruettelt."""
        self._down_t = getattr(self, '_down_t', 0.0) + dt
        if self._down_t < 0.25:
            return
        step, self._down_t = self._down_t, 0.0
        bal = D.BAL
        for v in list(getattr(self, 'active', ()) or ()):
            down = (v.sleep > 0 or v.stun > 0 or v.freeze > 0)
            bound = _status_secs(getattr(v, 'bound_t', 0.0)) > 0
            if v.dead or not (down or bound):
                if getattr(v, 'down_seen', 0.0) or \
                        getattr(v, 'down_found', False):
                    v.down_seen = 0.0
                    v.down_found = False
                    v.down_wake_t = 0.0
                    v.down_reported = False
                continue
            if (v.boss or v.psycho or v.faction == 'ally'
                    or getattr(v, 'ev_prisoner', False)
                    or getattr(v, 'stashed_in', None) is not None
                    or v.kind in ('reindeer', 'hostage')):
                continue
            if not hasattr(v, 'down_seen'):
                v.down_seen = 0.0
                v.down_found = False
                v.down_wake_t = 0.0
                v.down_reported = False
            helper = None
            flee_finder = None
            _exp = self.light_exposure(v.x, v.y)
            for n in self.active:
                if (n is v or n.dead or n.state == 'combat' or n.psycho
                        or n.faction == 'ally'
                        or n.sleep > 0 or n.stun > 0 or n.freeze > 0
                        or _status_secs(getattr(n, 'bound_t', 0.0)) > 0
                        or getattr(n, 'ev_prisoner', False)
                        or n.kind in ('reindeer', 'hostage')):
                    continue
                same = n.faction == v.faction and n.faction in (
                    'gang', 'corp', 'law', 'civil')
                law_help = n.faction == 'law'
                civil_flee = (n.faction == 'civil'
                              and v.faction == 'law')
                if not (same or law_help or civil_flee):
                    continue
                if v.down_found and (same or law_help):
                    # schon entdeckt: Helfer nah darf auch von hinten
                    # weiterhelfen (Sichtlinie noetig), ferner Helfer
                    # muss den Bewusstlosen sehen, damit sein Suchziel
                    # frisch bleibt statt unterwegs aufzugeben
                    if math.hypot(n.x - v.x, n.y - v.y) \
                            <= bal['down_wake_range'] \
                            and self.world.los(n.x, n.y, v.x, v.y):
                        helper = n
                        break
                    if n.perceive(v.x, v.y, bal['down_sight']) is None:
                        continue
                    if not self.world.los(n.x, n.y, v.x, v.y):
                        continue
                    helper = n
                    break
                if n.perceive(v.x, v.y, bal['down_sight']
                              * light_sight_mult(_exp)) is None:
                    continue
                if not self.world.los(n.x, n.y, v.x, v.y):
                    continue
                if civil_flee and not same:
                    flee_finder = n
                else:
                    helper = n
                break
            finder = helper or flee_finder
            if not v.down_found:
                if finder is None:
                    v.down_seen = max(
                        0.0, v.down_seen - step / bal['down_decay_s'])
                    continue
                v.down_seen += step / (bal['down_detect_s']
                                       * light_detect_mult(_exp))
                if finder.state != 'combat':
                    finder.suspicion = max(
                        finder.suspicion, min(0.99, v.down_seen))
                    finder.suspicion_pos = (v.x, v.y)
                if v.down_seen < 1.0:
                    continue
                v.down_found = True
                finder.suspicion = 0.0
                finder.suspicion_pos = None
                frozen = v.freeze > 0 and v.sleep <= 0 and v.stun <= 0
                self.float_text(
                    finder.x, finder.y - 62,
                    'GEFESSELT ENTDECKT!' if bound
                    else 'GEFROREN ENTDECKT!' if frozen
                    else 'BEWUSSTLOS ENTDECKT!', (255, 210, 140), 13)
                if flee_finder is not None:
                    finder.state = 'flee'
                    finder.flee_t = max(
                        getattr(finder, 'flee_t', 0.0), 6.0)
                    finder.goal = None
                    finder.say('civil_flee', 1.0, True)
                    if not v.down_reported:
                        v.down_reported = True
                        self.crime(v)
                    self.toast('Ein %s Polizist wurde '
                               'entdeckt und gemeldet.'
                               % ('gefesselter' if bound
                                  else 'bewusstloser'),
                               (255, 190, 120))
                    continue
                if finder.faction != 'civil':
                    finder.alert(self, (v.x, v.y))
                finder.state = 'search'
                finder.goal = (v.x, v.y)
                finder.search_t = bal['down_search_s']
                finder.path = None
                self.toast('Ein %s wurde entdeckt - '
                           'jemand geht hin.'
                           % ('Gefesselter' if bound
                              else 'Bewusstloser'), (255, 210, 140))
            # Wachruetteln/Fesseln loesen: Helfer nah + Sichtlinie.
            # Eingefrorene ohne Fesseln kann man nicht wecken;
            # Fesseln loesen geht auch am Eis.
            if helper is None or (v.freeze > 0 and not bound):
                v.down_wake_t = max(0.0, v.down_wake_t - step)
                continue
            if math.hypot(helper.x - v.x, helper.y - v.y) \
                    > bal['down_wake_range']:
                # noch unterwegs: Ziel bleibt der Bewusstlose
                if helper.state != 'combat':
                    helper.state = 'search'
                    helper.goal = (v.x, v.y)
                    helper.search_t = max(helper.search_t, step + 1.0)
                v.down_wake_t = max(0.0, v.down_wake_t - step)
                continue
            helper.goal = None
            helper.search_t = max(helper.search_t, step + 1.0)
            helper.ang = math.atan2(v.y - helper.y, v.x - helper.x)
            helper.bark = ['*löst Fesseln*' if bound
                           else '*rüttelt wach*', 0.4]
            v.down_wake_t += step
            _need = (bal['bind_helper_untie_s'] if bound
                     else bal['down_wake_s'])
            if v.down_wake_t < _need:
                continue
            if bound:
                # Erst Seile ab, dann (falls noch bewusstlos) in
                # einem zweiten Kanal wachruetteln -- kein
                # Gratis-Aufwachen durchs Befreien.
                self.release_bound(v, 'helper')
                v.down_wake_t = 0.0
                self.float_text(v.x, v.y - 56, 'FESSELN GELÖST!',
                                (170, 255, 190), 13)
                if helper.faction != 'civil':
                    helper.state = 'search'
                    helper.goal = (v.x, v.y)
                    helper.search_t = bal['down_search_s']
                    helper.path = None
                self.toast('Jemand wurde von den Fesseln befreit - '
                           'der Ort wird abgesucht.',
                           (170, 255, 190))
                continue
            v.sleep = 0.0
            v.stun = 0.0
            v.down_seen = 0.0
            v.down_found = False
            v.down_wake_t = 0.0
            v.down_reported = False
            v.hitstun = max(getattr(v, 'hitstun', 0.0),
                            bal['down_groggy_s'])
            v.suspicion = 0.0
            v.suspicion_pos = None
            self.float_text(v.x, v.y - 56, 'AUFGEWACHT!',
                            (170, 255, 190), 13)
            if v.faction != 'civil' and not v.st['flee']:
                v.alerted = True
                v.state = 'search'
                v.goal = (v.x, v.y)
                v.search_t = bal['down_search_s']
                v.path = None
            else:
                v.state = 'flee'
                v.flee_t = max(getattr(v, 'flee_t', 0.0), 4.0)
                v.goal = None
            if helper.faction != 'civil':
                helper.state = 'search'
                helper.goal = (v.x, v.y)
                helper.search_t = bal['down_search_s']
                helper.path = None
            self.toast('Jemand wurde wachgerüttelt - der Ort wird '
                       'abgesucht.', (170, 255, 190))

    def crime(self, victim):
        ev = getattr(self, 'events', None)      # area C: star-based wanted system lives in events.py
        if ev is not None:
            try:
                ev.on_crime(victim)
                return
            except Exception as e:
                print('events.on_crime failed:', e)
        if self.wanted <= 0:
            self.toast('Verbrechen beobachtet - die Polizei sucht euch!', (255, 120, 120))
        self.wanted = 25.0

    def npc_enemies(self, a, b):
        if (getattr(a, 'boss_outcome', None) in BOSS_OUTCOMES
                or getattr(b, 'boss_outcome', None) in BOSS_OUTCOMES):
            return False
        fa, fb = a.faction, b.faction
        if getattr(a, 'gang', None) is not None or getattr(b, 'gang', None) is not None or getattr(a, 'war', False):      # E: gang wars
            try:
                r = self.events.gangs.enemies(a, b)
                if r is not None:
                    return r
            except Exception:
                pass
        if fa == fb:
            return False
        if fa == 'psycho' or fb == 'psycho':
            return not (a.st['flee'] and fa != 'psycho')
        if fa == 'ally':      # allies only fight who is really hostile to the brothers (not neutrals busy with someone else)
            return not b.st['flee'] and fb in ('gang', 'corp', 'law') and b.hostile_to_players(self)
        if fb == 'ally':
            return not a.st['flee'] and fa in ('gang', 'corp', 'law') and a.hostile_to_players(self)
        if a.st['flee'] or b.st['flee']:
            return False
        pair = {fa, fb}
        return pair == {'gang', 'law'} or pair == {'gang', 'corp'}

    def bullet_hits(self, b, a):
        if a is b.owner or getattr(a, 'boss_outcome', None) in BOSS_OUTCOMES:
            return False
        f, af = b.faction, a.faction
        if f in ('player', 'ally'):
            return af not in ('player', 'ally')
        if f == 'psycho':
            return True
        if f == 'civil':                # armed neutrals (bouncer, unhired merc, bribed guard) never hit the brothers by accident
            return af == 'psycho' or (af in ('player', 'ally') and bool(getattr(b.owner, 'provoked', False)))
        if af in ('player', 'ally', 'psycho'):
            return True
        return (f == 'gang' and af in ('corp', 'law')) or (f in ('corp', 'law') and af == 'gang')

    def nearest_enemy(self, p, rng):
        best, bd = None, rng
        for n in self.active:
            if (n.dead or n.faction in ('civil', 'ally') or n.st['flee']
                    or getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES):
                continue
            if _gang_calm(n):               # E: named gangs are no targets while neutral, paid or on the brothers' war side
                continue
            if not (n.state == 'combat' or n.faction in ('gang', 'psycho') or n.boss):
                continue
            d = max(0.0, math.hypot(n.x - p.x, n.y - p.y) - n.r)
            if d < bd and self.world.los(p.x, p.y, n.x, n.y):
                best, bd = n, d
        return best

    def aim_assist(self, p, ang, cone):
        try:
            import settings as _settings
            cone = cone * _settings.controls()['aim_mult']
        except Exception:
            pass
        if cone <= 0:
            return ang                      # Zielhilfe Aus ist ehrlich aus
        best, bs = None, cone
        for n in self.active:
            if (n.dead or n.faction in ('civil', 'ally')
                    or getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES
                    or (n.st['flee'] and not n.target_mark)):
                continue
            if _gang_calm(n):
                continue
            if not (n.state == 'combat' or n.faction in ('gang', 'psycho') or n.boss or n.alerted):
                continue
            dx, dy = n.x - p.x, n.y - p.y
            d = math.hypot(dx, dy)
            if d - n.r > 520 or d < 4:
                continue
            # The body has width: a shot through the shoulder counts as aimed
            # at the target, not as a miss past an invisible centre point.
            body_ang = math.asin(min(1.0, n.r / max(d, 1.0)))
            da = max(0.0, abs(ang_diff(math.atan2(dy, dx), ang)) - body_ang) + d / 4000
            if da < bs and self.world.los(p.x, p.y, n.x, n.y):
                best, bs = n, da
        if best:
            return math.atan2(best.y - 14 - (p.y - 22), best.x - p.x)
        return ang

    def _door_opened(self, a, tx, ty, mode):
        """Tueren ehrlich: echtes Oeffnen meldet Laerm und hinterlaesst
        bei Bruedern eine Spur. mode: leise (geduckt per E), normal
        (stehend), knall (Dash), npc. Nur der Uebergang zaehlt --
        schon offene Tueren bleiben still."""
        bal = D.BAL
        cx, cy = tx * T + T / 2, ty * T + T / 2
        self.sfx('door_open', cx, cy, 0.25 if mode == 'leise' else 0.4)
        if mode == 'knall':
            self.noise(cx, cy, bal['door_slam_noise'], a)
        elif mode == 'leise':
            self.noise(cx, cy, bal['door_sneak_noise'], a, quiet=True)
        elif mode == 'npc':
            self.noise(cx, cy, bal['door_npc_noise'], a, quiet=True)
        else:
            self.noise(cx, cy, bal['door_open_noise'], a, quiet=True)
        if getattr(a, 'is_player', False):
            if not hasattr(self, 'door_traces'):
                self.door_traces = {}
            self.door_traces[(tx, ty)] = {'t': bal['door_trace_s'],
                                           'seen': 0.0, 'found': False}

    def open_doors_near(self, a):
        w = self.world
        tx, ty = int(a.x // T), int(a.y // T)
        # Geduckt oeffnet sich keine Tuer von selbst: E halten ist
        # der leise Weg (Prompt in update_interact), sonst waere
        # Schleichen an Tueren ehrlich unmoeglich.
        sneak = bool(getattr(a, 'is_player', False)
                     and getattr(a, 'sneaking', False))
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            t = w.tile(tx + dx, ty + dy)
            if t == C.T_DOOR or t == C.T_DOOR_OPEN or (t == C.T_DOOR_LOCKED and not a.is_player and a.faction in ('corp', 'law') and not getattr(getattr(self,'events',None),'door_lock_t',0)>0):
                cx, cy = (tx + dx) * T + T / 2, (ty + dy) * T + T / 2
                if abs(a.x - cx) < T * 0.9 and abs(a.y - cy) < T * 0.9:
                    if t == C.T_DOOR and sneak:
                        continue
                    if w.open_door(tx + dx, ty + dy, unlock=False,
                                   hold=D.BAL['door_open_hold']
                                   if getattr(a, 'is_player', False)
                                   else 1.6):
                        mode = ('knall' if getattr(a, 'dodge_t', 0) > 0
                                else 'normal') \
                            if getattr(a, 'is_player', False) else 'npc'
                        self._door_opened(a, tx + dx, ty + dy, mode)
                    elif t == C.T_DOOR_LOCKED and self._npc_door(tx + dx, ty + dy):
                        self._door_opened(a, tx + dx, ty + dy, 'npc')

    def check_door_traces(self, dt):
        """Offene Bruder-Tuer als Spur: Patrouillen, die sie offen
        sehen (wach, Sichtfeld, Sichtlinie, Licht am Ort), erkennen
        sie in door_detect_s und suchen door_search_s an der Tuer.
        Zivilisten, Schlaf, Wand, Ruecken und NPC-Tueren loesen
        nichts aus; geschlossene Tueren lassen die Spur ehrlich
        verblassen statt ewig zu wirken."""
        traces = getattr(self, 'door_traces', None)
        if not traces:
            return
        self._door_trace_t = getattr(self, '_door_trace_t', 0.0) + dt
        if self._door_trace_t < 0.25:
            return
        step, self._door_trace_t = self._door_trace_t, 0.0
        bal = D.BAL
        for key in list(traces):
            tr = traces[key]
            tr['t'] -= step
            if tr['t'] <= 0:
                del traces[key]
                continue
            if tr['found'] or self.world.tile(*key) != C.T_DOOR_OPEN:
                tr['seen'] = max(0.0, tr['seen'] - step / bal['door_decay_s'])
                continue
            cx, cy = key[0] * T + T / 2, key[1] * T + T / 2
            _exp = self.light_exposure(cx, cy)
            finder = None
            for n in self.active:
                if (n.dead or n.state == 'combat' or n.psycho
                        or n.faction not in ('gang', 'corp', 'law')
                        or n.sleep > 0 or n.stun > 0 or n.freeze > 0
                        or getattr(n, 'ev_prisoner', False)
                        or n.kind in ('reindeer', 'hostage')):
                    continue
                if n.perceive(cx, cy, bal['door_sight']
                              * light_sight_mult(_exp)) is None:
                    continue
                if not self.world.los(n.x, n.y, cx, cy):
                    continue
                finder = n
                break
            if finder is None:
                tr['seen'] = max(0.0, tr['seen'] - step / bal['door_decay_s'])
                continue
            tr['seen'] += step / (bal['door_detect_s']
                                  * light_detect_mult(_exp))
            finder.suspicion = max(finder.suspicion,
                                   min(0.99, tr['seen']))
            finder.suspicion_pos = (cx, cy)
            if tr['seen'] < 1.0:
                continue
            tr['found'] = True
            finder.suspicion = 0.0
            finder.suspicion_pos = None
            self.float_text(finder.x, finder.y - 62, 'TÜR OFFEN!',
                            (255, 190, 120), 13)
            finder.alert(self, (cx, cy))
            finder.state = 'search'
            finder.goal = (cx, cy)
            finder.search_t = bal['door_search_s']
            finder.path = None
            self.toast('Eine offene Tür wurde bemerkt - der Ort '
                       'wird abgesucht.', (255, 190, 120))

    # ---------------------------------------------------- Fenster ehrlich
    def window_crossing(self, x0, y0, x1, y1):
        """Intakte Fenster, die die Sichtstrecke schneidet."""
        seg = getattr(self.world, 'segment_tile_hits', None)
        if seg is None:
            return []
        try:
            return [(h[1], h[2]) for h in seg(x0, y0, x1, y1,
                                               (C.T_WINDOW,))]
        except Exception:
            return []

    def cover_state(self, ox, oy, p, exclude=None):
        """Deckung ehrlich: 'high'/'low'/None -- steht ein Prop
        wirklich zwischen Beobachter und Bruder, und steht der
        Bruder dicht dahinter? Weit dahinter ist keine Deckung,
        daneben auch nicht."""
        bal = D.BAL
        # Memo je Frame: viele Beobachter fragen dieselbe Lage ab.
        _ck = (ox, oy, p.x, p.y, id(p), id(exclude),
               tuple((id(_pr), bool(getattr(_pr, 'dead', False)))
                     for _pr in (getattr(self, 'props', ()) or ())
                     if getattr(_pr, 'kind', None) in D.COVER_HIGH
                     or getattr(_pr, 'kind', None) in D.COVER_LOW))
        _cache = getattr(self, '_cover_memo', None)
        if _cache is None:
            _cache = self._cover_memo = {}
        _hit = _cache.get(_ck)
        _now = float(getattr(self, 'time', 0.0) or 0.0)
        if _hit is not None and abs(_now - _hit[0]) < 0.08:
            return _hit[1]
        best = None
        for pr in getattr(self, 'props', ()) or ():
            if getattr(pr, 'dead', False) or pr is exclude:
                continue
            kind = getattr(pr, 'kind', None)
            if kind in D.COVER_HIGH:
                state = 'high'
            elif kind in D.COVER_LOW:
                state = 'low'
            else:
                continue
            fp = getattr(pr, 'footprint', None)
            if fp is None:
                continue
            if rect_dist(p.x, p.y, fp) > bal['cover_near']:
                continue
            hit = segment_rect_hit(ox, oy, p.x, p.y, fp, pad=2.0)
            if hit is None or not (0.03 < hit[0] < 0.97):
                continue
            if state == 'high':
                if len(_cache) > 512:
                    _cache.clear()
                _cache[_ck] = (_now, 'high')
                return 'high'
            best = 'low'
        if len(_cache) > 512:
            _cache.clear()
        _cache[_ck] = (_now, best)
        return best

    def cover_hidden(self, ox, oy, p, exclude=None):
        """Unsichtbar hinter Deckung: hoch immer, niedrig nur
        geduckt. Ganz nah sieht man ueber/ums Eck, und wer gerade
        geschossen/geschlagen hat, ist verraten."""
        if _status_secs(getattr(p, 'cover_reveal_t', 0.0)) > 0:
            return False
        if math.hypot(p.x - ox, p.y - oy) < D.BAL['cover_close_range']:
            return False
        state = self.cover_state(ox, oy, p, exclude=exclude)
        if state == 'high':
            return True
        return state == 'low' and bool(getattr(p, 'sneaking', False))

    def cover_detect_mult(self, ox, oy, p):
        """Stehend hinter niedriger Deckung: nur langsamer erkannt,
        nicht unsichtbar -- der Kopf schaut ehrlich drueber."""
        if getattr(p, 'sneaking', False):
            return 1.0
        if self.cover_state(ox, oy, p) == 'low':
            return D.BAL['cover_stand_detect_mult']
        return 1.0

    def update_cover(self, dt):
        """Verrat-Zeit abbauen und Chip-Stand setzen: gedeckt ist,
        wer dicht hinter hoher Deckung steht oder geduckt hinter
        niedriger -- und gerade nicht geschossen hat."""
        for p in getattr(self, 'players', ()) or ():
            p.cover_reveal_t = max(
                0.0, _status_secs(getattr(p, 'cover_reveal_t', 0.0))
                - dt)
            p._in_cover = False
            if (getattr(p, 'downed', False)
                    or getattr(p, 'hideout', None)
                    or p.cover_reveal_t > 0):
                continue
            for pr in getattr(self, 'props', ()) or ():
                if getattr(pr, 'dead', False):
                    continue
                kind = getattr(pr, 'kind', None)
                if kind in D.COVER_HIGH or (
                        kind in D.COVER_LOW
                        and getattr(p, 'sneaking', False)):
                    fp = getattr(pr, 'footprint', None)
                    if fp is not None and rect_dist(
                            p.x, p.y, fp) <= D.BAL['cover_near']:
                        p._in_cover = True
                        break

    def window_sill_hidden(self, ox, oy, p):
        """Geduckt dicht unter der Fensterbank: durchs Glas
        unsichtbar. Stehend, fern vom Fenster oder ohne Glas
        dazwischen gilt das nicht."""
        if not getattr(p, 'sneaking', False):
            return False
        for tx, ty in self.window_crossing(ox, oy, p.x, p.y):
            cx, cy = tx * T + T / 2, ty * T + T / 2
            if math.hypot(p.x - cx, p.y - cy) \
                    <= D.BAL['window_sill_range']:
                return True
        return False

    def window_glass_mult(self, ox, oy, tx_, ty_):
        """Durch Glas erkennt man langsamer (Spiegelung)."""
        if self.window_crossing(ox, oy, tx_, ty_):
            return D.BAL['window_glass_detect_mult']
        return 1.0

    def window_landing(self, p, tx, ty):
        """Landeplatz auf der anderen Fensterseite oder None,
        wenn dort Wand/Prop/Abgrund ist -- kein Teleport in
        Stein, der Prompt sagt es vorher ehrlich."""
        cx, cy = tx * T + T / 2, ty * T + T / 2
        dx, dy = cx - p.x, cy - p.y
        if abs(dx) >= abs(dy):
            step = (1 if dx > 0 else -1, 0)
        else:
            step = (0, 1 if dy > 0 else -1)
        lx, ly = tx + step[0], ty + step[1]
        t = self.world.tile(lx, ly)
        if t in C.SOLID_TILES or t == C.T_VOID:
            return None
        blocked = getattr(self.world, 'blocked', None)
        if blocked is not None:
            try:
                if blocked(lx, ly):
                    return None
            except Exception:
                pass
        return (lx * T + T / 2, ly * T + T / 2)

    def _window_trace(self, tx, ty, kind):
        if not hasattr(self, 'window_traces'):
            self.window_traces = {}
            self.open_windows = set()
            self.broken_windows = set()
        self.window_traces[(tx, ty)] = {
            't': D.BAL['window_trace_s'], 'seen': 0.0,
            'found': False, 'kind': kind}

    def check_window_traces(self, dt):
        """Offenes/zerbrochenes Fenster als Spur, wie die offene
        Tuer: nur wach, Sichtfeld, Sichtlinie, Licht am Ort.
        Geschlossenes Fenster loescht die Spur ehrlich."""
        traces = getattr(self, 'window_traces', None)
        if not traces:
            return
        self._window_trace_t = getattr(self, '_window_trace_t', 0.0) + dt
        if self._window_trace_t < 0.25:
            return
        step, self._window_trace_t = self._window_trace_t, 0.0
        bal = D.BAL
        for key in list(traces):
            tr = traces[key]
            tr['t'] -= step
            if tr['t'] <= 0:
                del traces[key]
                continue
            valid = (key in getattr(self, 'open_windows', ())
                     if tr['kind'] == 'open'
                     else key in getattr(self, 'broken_windows', ()))
            if tr['found'] or not valid:
                tr['seen'] = max(0.0, tr['seen']
                                 - step / bal['window_decay_s'])
                continue
            cx, cy = key[0] * T + T / 2, key[1] * T + T / 2
            _exp = self.light_exposure(cx, cy)
            finder = None
            for n in self.active:
                if (n.dead or n.state == 'combat' or n.psycho
                        or n.faction not in ('gang', 'corp', 'law')
                        or n.sleep > 0 or n.stun > 0 or n.freeze > 0
                        or getattr(n, 'ev_prisoner', False)
                        or n.kind in ('reindeer', 'hostage')):
                    continue
                if n.perceive(cx, cy, bal['window_sight']
                              * light_sight_mult(_exp)) is None:
                    continue
                if not self.world.los(n.x, n.y, cx, cy):
                    continue
                finder = n
                break
            if finder is None:
                tr['seen'] = max(0.0, tr['seen']
                                 - step / bal['window_decay_s'])
                continue
            tr['seen'] += step / (bal['window_detect_s']
                                  * light_detect_mult(_exp))
            finder.suspicion = max(finder.suspicion,
                                   min(0.99, tr['seen']))
            finder.suspicion_pos = (cx, cy)
            if tr['seen'] < 1.0:
                continue
            tr['found'] = True
            finder.suspicion = 0.0
            finder.suspicion_pos = None
            self.float_text(
                finder.x, finder.y - 62,
                'FENSTER OFFEN!' if tr['kind'] == 'open'
                else 'FENSTER ZERBROCHEN!', (255, 190, 120), 13)
            finder.alert(self, (cx, cy))
            finder.state = 'search'
            finder.goal = (cx, cy)
            finder.search_t = bal['window_search_s']
            finder.path = None
            self.toast('Ein %s Fenster wurde bemerkt - der Ort '
                       'wird abgesucht.'
                       % ('offenes' if tr['kind'] == 'open'
                          else 'zerbrochenes'), (255, 190, 120))

    # ---------------------------------------------------- Lampen ehrlich
    def _lamp_trace(self, prop, kind):
        if not hasattr(self, 'lamp_traces'):
            self.lamp_traces = {}
        self.lamp_traces[id(prop)] = {
            'prop': prop, 't': D.BAL['lamp_trace_s'],
            'seen': 0.0, 'found': False, 'kind': kind}

    def switch_lamp(self, p, prop, off):
        """E an Lampe/Neon: leise aus/an. Aus ist eine Spur,
        An loescht sie. Zerbrochen geht nichts mehr."""
        if prop is None or getattr(prop, 'kind', '') not in \
                ('streetlamp', 'neon_sign') \
                or getattr(prop, 'dead', False):
            return False
        if bool(getattr(prop, 'lamp_off', False)) == bool(off):
            return False
        prop.lamp_off = bool(off)
        self._lamp_ver = getattr(self, '_lamp_ver', 0) + 1
        if p is not None and hasattr(p, 'break_cloak'):
            p.break_cloak()   # Haende am Schalter
        self.sfx('door_open', prop.x, prop.y, 0.2)
        self.noise(prop.x, prop.y, D.BAL['lamp_switch_noise'],
                   p, quiet=True)
        if off:
            self._lamp_trace(prop, 'off')
            self.float_text(prop.x, prop.y - 80, 'LICHT AUS',
                            (170, 200, 255), 13)
        else:
            if hasattr(self, 'lamp_traces'):
                self.lamp_traces.pop(id(prop), None)
            self.float_text(prop.x, prop.y - 80, 'LICHT AN',
                            (255, 230, 160), 13)
        return True

    def check_lamp_traces(self, dt):
        """Aus/Zerbrochene Lampe als Spur, wie offene Tuer:
        nur wach, Sichtfeld, Sichtlinie; im Dunkeln erkennt
        man sie ehrlich langsamer. Finder sucht am Ort und
        schaltet eine nur ausgeschaltete Lampe aus der Naehe
        wieder ein; zerbrochen bleibt dunkel."""
        traces = getattr(self, 'lamp_traces', None)
        if not traces:
            return
        self._lamp_trace_t = getattr(self, '_lamp_trace_t', 0.0) + dt
        if self._lamp_trace_t < 0.25:
            return
        step, self._lamp_trace_t = self._lamp_trace_t, 0.0
        bal = D.BAL
        for key in list(traces):
            tr = traces[key]
            prop = tr['prop']
            tr['t'] -= step
            if tr['t'] <= 0:
                del traces[key]
                continue
            valid = (getattr(prop, 'dead', False)
                     if tr['kind'] == 'broken'
                     else getattr(prop, 'lamp_off', False)
                     and not getattr(prop, 'dead', False))
            if not valid:
                del traces[key]
                continue
            cx, cy = prop.x, prop.y
            if tr['found']:
                # Wieder einschalten nur echt aus der Naehe,
                # wach und mit Sichtlinie -- kein Fern-Zauber.
                if tr['kind'] == 'off':
                    for n in self.active:
                        if (n.dead or n.state == 'combat'
                                or n.faction not in ('gang', 'corp',
                                                     'law')
                                or n.sleep > 0 or n.stun > 0
                                or n.freeze > 0):
                            continue
                        if math.hypot(n.x - cx, n.y - cy) \
                                <= bal['lamp_relight_range'] \
                                and self.world.los(n.x, n.y, cx, cy):
                            prop.lamp_off = False
                            self._lamp_ver = getattr(
                                self, '_lamp_ver', 0) + 1
                            del traces[key]
                            self.float_text(
                                n.x, n.y - 62, 'LAMPE WIEDER AN!',
                                (255, 230, 160), 13)
                            self.toast('Eine Patrouille hat die '
                                       'Lampe wieder eingeschaltet.',
                                       (255, 230, 160))
                            break
                continue
            _exp = self.light_exposure(cx, cy)
            finder = None
            for n in self.active:
                if (n.dead or n.state == 'combat' or n.psycho
                        or n.faction not in ('gang', 'corp', 'law')
                        or n.sleep > 0 or n.stun > 0 or n.freeze > 0
                        or getattr(n, 'ev_prisoner', False)
                        or n.kind in ('reindeer', 'hostage')):
                    continue
                if n.perceive(cx, cy, bal['lamp_sight']
                              * light_sight_mult(_exp)) is None:
                    continue
                if not self.world.los(n.x, n.y, cx, cy):
                    continue
                finder = n
                break
            if finder is None:
                tr['seen'] = max(0.0, tr['seen']
                                 - step / bal['lamp_decay_s'])
                continue
            tr['seen'] += step / (bal['lamp_detect_s']
                                  * light_detect_mult(_exp))
            finder.suspicion = max(finder.suspicion,
                                   min(0.99, tr['seen']))
            finder.suspicion_pos = (cx, cy)
            if tr['seen'] < 1.0:
                continue
            tr['found'] = True
            finder.suspicion = 0.0
            finder.suspicion_pos = None
            self.float_text(
                finder.x, finder.y - 62,
                'LAMPE AUS!' if tr['kind'] == 'off'
                else 'LAMPE ZERBROCHEN!', (255, 190, 120), 13)
            finder.alert(self, (cx, cy))
            finder.state = 'search'
            finder.goal = (cx, cy)
            finder.search_t = bal['lamp_search_s']
            finder.path = None
            self.toast('Eine %s Lampe wurde bemerkt - der Ort '
                       'wird abgesucht.'
                       % ('ausgeschaltete' if tr['kind'] == 'off'
                          else 'zerbrochene'), (255, 190, 120))

    # ---------------------------------------------------- Verstecke ehrlich
    def _hide_awake(self, n):
        return (not getattr(n, 'dead', False)
                and _status_secs(getattr(n, 'sleep', 0.0)) <= 0
                and _status_secs(getattr(n, 'stun', 0.0)) <= 0
                and _status_secs(getattr(n, 'freeze', 0.0)) <= 0)

    def _hide_actionable(self, n, p=None):
        """Darf dieser Zeuge/Sucher das Versteck wirklich oeffnen?"""
        if n is None or getattr(n, 'is_player', False) \
                or not self._hide_awake(n):
            return False
        if getattr(n, 'faction', '') in ('ally', 'civil'):
            return False
        if getattr(n, 'psycho', False) or getattr(n, 'boss', False):
            return True
        if (getattr(n, 'alerted', False)
                or getattr(n, 'provoked', False)
                or getattr(n, 'state', '') in ('search', 'combat')
                or _status_secs(getattr(n, 'suspicion', 0.0)) >= 0.35):
            return True
        try:
            if n.hostile_to_players(self):
                return True
        except Exception:
            pass
        if getattr(n, 'faction', '') == 'corp' and p is not None:
            try:
                return bool(self.world.restricted_px(p.x, p.y))
            except Exception:
                return False
        return bool(getattr(self, 'alarm', 0.0) > 0
                    or getattr(self, 'wanted', 0.0) > 0)

    def hideout_witnesses(self, p, prop):
        """Wer sieht das Einsteigen gerade wirklich?

        Wach, im Sichtfeld, Sichtlinie, Reichweite -- Ruecken,
        Schlaf, Wand und Tarnung (bis auf den Nahbereich) sehen
        nichts. Kameras/Geschuetze nur, wenn sie den Bruder in
        ihrer echten Aktivierungslogik erfassen wuerden.
        """
        out = []
        bal = D.BAL
        for n in getattr(self, 'active', ()) or ():
            if not self._hide_awake(n) \
                    or getattr(n, 'faction', '') == 'ally' \
                    or getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES:
                continue
            sight = min(bal['hide_seen_range'],
                        float(getattr(n, 'sight', bal['hide_seen_range'])
                              or bal['hide_seen_range']))
            if getattr(p, 'cloak', 0.0) > 0:
                sight = min(sight, bal['sight_cloak'])
            seen = n.perceive(p.x, p.y, sight) \
                if hasattr(n, 'perceive') else None
            if seen is None:
                continue
            if not self.world.los(n.x, n.y, p.x, p.y):
                continue
            if hasattr(self, 'window_sill_hidden') \
                    and self.window_sill_hidden(n.x, n.y, p):
                continue
            if self.cover_hidden(n.x, n.y, p, exclude=prop):
                continue   # Deckung ehrlich (nicht das Versteck)
            out.append(n)
        for pr in getattr(self, 'props', ()) or ():
            if pr.dead or getattr(pr, 'disabled', 0.0) > 0 \
                    or getattr(p, 'cloak', 0.0) > 0:
                continue
            d = math.hypot(pr.x - p.x, pr.y - p.y)
            if self.cover_hidden(pr.x, pr.y, p, exclude=prop):
                continue   # Deckung ehrlich: Sensor sieht nichts
            if pr.kind == 'camera' and d < bal['camera_range'] \
                    and self.world.los(pr.x, pr.y, p.x, p.y) \
                    and (self.world.restricted_px(p.x, p.y)
                         or getattr(self, 'wanted', 0.0) > 0
                         or getattr(self, 'alarm', 0.0) > 0
                         or camera_detect_frac(pr) > 0.05):
                out.append(pr)
            elif pr.kind == 'turret' and not getattr(pr, 'ally', False) \
                    and d < bal['turret_range'] \
                    and self.world.los(pr.x, pr.y, p.x, p.y) \
                    and (getattr(self, 'alarm', 0.0) > 0
                         or self.world.restricted_px(p.x, p.y)
                         or getattr(self, 'floor', 1) >= 9):
                out.append(pr)
        return out

    def hideout_landing(self, p, prop):
        cands = []
        stored = getattr(p, 'hide_exit', None)
        if stored:
            cands.append(stored)
        fp = getattr(prop, 'footprint', None)
        hw = (fp[2] / 2 if fp else prop.r) + 18
        hd = (fp[3] / 2 if fp else prop.r) + 18
        cy = (fp[1] + fp[3] / 2) if fp else prop.y
        cands += [(prop.x, cy + hd), (prop.x, cy - hd),
                  (prop.x + hw, cy), (prop.x - hw, cy),
                  (prop.x + hw, cy + hd), (prop.x - hw, cy + hd),
                  (prop.x + hw, cy - hd), (prop.x - hw, cy - hd)]
        for x, y in cands:
            try:
                if self.world.box_free(x, y, p.r * 0.8):
                    return (x, y)
            except Exception:
                return (x, y)
        try:
            return self.world.free_spot_near(prop.x, cy + hd, p.r * 0.8)
        except Exception:
            return cands[0]

    def enter_hideout(self, p, prop):
        if prop is None or prop.kind not in HIDEOUT_KINDS or prop.dead \
                or getattr(prop, 'hide_occupant', None) is not None \
                or getattr(prop, 'stash', None) is not None \
                or getattr(p, 'hideout', None) is not None \
                or getattr(p, 'downed', False) \
                or getattr(p, 'drag', None):
            return False
        witnesses = self.hideout_witnesses(p, prop)
        actionable = [w for w in witnesses
                      if self._hide_actionable(w, p)]
        reported = any(getattr(w, 'kind', '') in ('camera', 'turret')
                       for w in witnesses)
        civil_report = any(getattr(w, 'faction', '') == 'civil'
                           for w in witnesses) and bool(
                               getattr(self, 'wanted', 0.0) > 0
                               or getattr(self, 'alarm', 0.0) > 0)
        sneaking = bool(getattr(p, 'sneaking', False))
        p.hide_exit = (p.x, p.y)
        p.hideout = prop
        prop.hide_occupant = p
        prop.hide_known_by = list(actionable)
        prop.hide_reported = bool(reported or civil_report)
        prop.hide_known_t = (D.BAL['hide_known_s']
                             if actionable or prop.hide_reported else 0.0)
        prop.hide_discover = 0.0
        prop.hide_open_t = 0.0
        prop.hide_opener = None
        p.x, p.y = prop.x, prop.y
        p.vx = p.vy = 0.0
        p.moving = False
        p.sneaking = False
        p.takedown = None
        if hasattr(p, 'break_cloak'):
            p.break_cloak()
        self.sfx('door_open', prop.x, prop.y, 0.35)
        radius = D.BAL['hide_enter_noise'] * (
            D.BAL['hide_sneak_noise_mult'] if sneaking else 1.0)
        self.noise(prop.x, prop.y, radius, p, quiet=sneaking)
        for w in actionable:
            if getattr(w, 'target', None) is p:
                w.target = None
            w.suspicion = max(_status_secs(getattr(w, 'suspicion', 0.0)),
                              0.85)
            w.suspicion_pos = (prop.x, prop.y)
            if getattr(w, 'state', '') != 'combat':
                w.state = 'search'
            w.goal = (prop.x, prop.y)
            w.search_t = max(_status_secs(getattr(w, 'search_t', 0.0)),
                             D.BAL['hide_known_s'])
            w.path = None
        if reported:
            ev = getattr(self, 'events', None)
            if ev is not None and hasattr(ev, 'set_known'):
                ev.set_known((prop.x, prop.y), D.BAL['hide_known_s'])
            if any(getattr(w, 'kind', '') == 'camera' for w in witnesses):
                self.alarm_on(prop.x, prop.y,
                              'Kamera hat das Versteck gesehen - ALARM!')
        if actionable or prop.hide_reported:
            self.float_text(prop.x, prop.y - 70,
                            'GESEHEN! Versteck bekannt',
                            (255, 110, 90), 14)
            self.toast('Das Einsteigen wurde gesehen - das Versteck '
                       'ist bekannt, Sucher kommen her.',
                       (255, 170, 120))
        else:
            self.float_text(prop.x, prop.y - 70, 'Versteckt',
                            (160, 230, 255), 13)
        return True

    def leave_hideout(self, p, reason='', forced=False, opener=None):
        prop = getattr(p, 'hideout', None)
        if prop is None:
            return False
        landing = self.hideout_landing(p, prop)
        if getattr(prop, 'hide_occupant', None) is p:
            prop.hide_occupant = None
        prop.hide_known_by = []
        prop.hide_reported = False
        prop.hide_known_t = 0.0
        prop.hide_discover = 0.0
        prop.hide_open_t = 0.0
        prop.hide_opener = None
        p.hideout = None
        p.x, p.y = landing
        p.vx = p.vy = 0.0
        p.moving = False
        p.invuln = max(_status_secs(getattr(p, 'invuln', 0.0)), 0.35)
        if forced:
            p.stun = max(_status_secs(getattr(p, 'stun', 0.0)),
                         D.BAL['hide_eject_stun'])
            self.noise(prop.x, prop.y, 130.0, opener)
        else:
            self.sfx('door_open', prop.x, prop.y, 0.3)
            self.noise(prop.x, prop.y, D.BAL['hide_exit_noise'],
                       p, quiet=True)
        if reason:
            self.float_text(p.x, p.y - 66, reason,
                            (255, 190, 120), 13)
        if opener is not None and not getattr(opener, 'dead', False):
            opener.suspicion = 1.0
            opener.suspicion_pos = (p.x, p.y)
            opener.target = p
            opener.state = 'combat'
            opener.search_t = max(
                _status_secs(getattr(opener, 'search_t', 0.0)), 5.0)
            if hasattr(opener, 'alert'):
                opener.alert(self, (p.x, p.y))
                opener.target = p
                opener.state = 'combat'
        return True

    def update_hideouts(self, dt):
        bal = D.BAL
        for p in list(getattr(self, 'players', ()) or ()):
            prop = getattr(p, 'hideout', None)
            if prop is None:
                continue
            if prop.dead:
                self.leave_hideout(p, 'Versteck zerstört!',
                                   forced=True)
                continue
            if getattr(p, 'downed', False) or getattr(p, 'dead', False):
                self.leave_hideout(p, 'Aus dem Versteck gefallen',
                                   forced=True)
                continue
            if _status_secs(getattr(p, 'burn', 0.0)) > 0:
                self.leave_hideout(p, 'Feuer treibt dich raus!',
                                   forced=True)
                continue
            known_by = [w for w in getattr(prop, 'hide_known_by', [])
                        if self._hide_awake(w)]
            prop.hide_known_by = known_by
            if getattr(prop, 'hide_known_t', 0.0) > 0:
                prop.hide_known_t -= dt
                if prop.hide_known_t <= 0 and not known_by:
                    prop.hide_reported = False
                    prop.hide_open_t = 0.0
                    prop.hide_opener = None
            # Entdeckung ohne Zeugen: Sucher dicht daneben, ruhige
            # Patrouillen nur ganz nah (Atem/Geruch statt Zauber).
            if not known_by and not getattr(prop, 'hide_reported', False):
                finder, rate = None, 0.0
                for n in getattr(self, 'active', ()) or ():
                    if not self._hide_awake(n) \
                            or getattr(n, 'faction', '') in ('ally',):
                        continue
                    searching = bool(
                        getattr(n, 'alerted', False)
                        or getattr(n, 'provoked', False)
                        or getattr(n, 'state', '') in ('search', 'combat')
                        or _status_secs(getattr(n, 'suspicion', 0.0)) >= 0.35)
                    civil = getattr(n, 'faction', '') == 'civil'
                    if civil and not (getattr(self, 'wanted', 0.0) > 0
                                      or getattr(self, 'alarm', 0.0) > 0):
                        continue
                    rng = bal['hide_discover_range'] if searching \
                        else bal['hide_calm_range']
                    if prop.edge_dist(n.x, n.y) > rng:
                        continue
                    if n.perceive(prop.x, prop.y, rng + prop.r) is None:
                        continue
                    if not self.world.los(n.x, n.y, prop.x, prop.y):
                        continue
                    close = 1.3 - 0.6 * min(
                        1.0, prop.edge_dist(n.x, n.y) / max(1.0, rng))
                    r = close / bal['hide_discover_s'] * (
                        1.0 if searching else bal['hide_calm_mult'])
                    if r > rate:
                        finder, rate = n, r
                if finder is None:
                    prop.hide_discover = max(
                        0.0, _status_secs(getattr(prop, 'hide_discover', 0.0))
                        - dt / bal['hide_decay_s'])
                else:
                    prop.hide_discover = min(
                        1.0, _status_secs(getattr(prop, 'hide_discover', 0.0))
                        + rate * dt)
                    if getattr(finder, 'faction', '') != 'civil':
                        finder.suspicion = max(
                            _status_secs(getattr(finder, 'suspicion', 0.0)),
                            min(0.99, prop.hide_discover))
                        finder.suspicion_pos = (prop.x, prop.y)
                    if prop.hide_discover >= 1.0:
                        if getattr(finder, 'faction', '') == 'civil':
                            prop.hide_reported = True
                            finder.state = 'flee'
                            finder.flee_t = max(
                                _status_secs(getattr(finder, 'flee_t', 0.0)),
                                5.0)
                            ev = getattr(self, 'events', None)
                            if ev is not None and hasattr(ev, 'set_known'):
                                ev.set_known((prop.x, prop.y),
                                             bal['hide_known_s'])
                        else:
                            prop.hide_known_by = [finder]
                            finder.alert(self, (prop.x, prop.y))
                            finder.state = 'search'
                            finder.goal = (prop.x, prop.y)
                            finder.search_t = max(
                                _status_secs(getattr(finder, 'search_t', 0.0)),
                                bal['hide_known_s'])
                        prop.hide_known_t = bal['hide_known_s']
                        self.float_text(prop.x, prop.y - 70,
                                        'VERSTECK ENTDECKT!',
                                        (255, 110, 90), 14)
                        self.toast('Ein Versteck wurde entdeckt - '
                                   'raus, bevor es geöffnet wird!',
                                   (255, 170, 120))
            # Oeffner: bekannte Zeugen oder (bei Meldung) nahe Sucher.
            searchers = [w for w in getattr(prop, 'hide_known_by', [])
                         if self._hide_actionable(w, p)]
            if getattr(prop, 'hide_reported', False):
                for n in getattr(self, 'active', ()) or ():
                    if n not in searchers and self._hide_actionable(n, p) \
                            and math.hypot(n.x - prop.x, n.y - prop.y) < 760:
                        searchers.append(n)
            opener = min(searchers,
                         key=lambda n: prop.edge_dist(n.x, n.y),
                         default=None)
            prop.hide_opener = opener
            if opener is None:
                prop.hide_open_t = max(
                    0.0, _status_secs(getattr(prop, 'hide_open_t', 0.0))
                    - dt)
                continue
            if getattr(opener, 'target', None) is p:
                opener.target = None
            if prop.edge_dist(opener.x, opener.y) > 58:
                prop.hide_open_t = max(
                    0.0, _status_secs(getattr(prop, 'hide_open_t', 0.0))
                    - dt)
                if getattr(opener, 'state', '') != 'combat' \
                        or getattr(opener, 'target', None) is None:
                    opener.state = 'search'
                    if getattr(opener, 'goal', None) != (prop.x, prop.y):
                        opener.goal = (prop.x, prop.y)
                        opener.path = None
                    opener.search_t = max(
                        _status_secs(getattr(opener, 'search_t', 0.0)), 3.0)
                continue
            opener.ang = math.atan2(prop.y - opener.y, prop.x - opener.x)
            opener.suspicion = 1.0
            opener.suspicion_pos = (prop.x, prop.y)
            if _status_secs(getattr(prop, 'hide_open_t', 0.0)) <= 0:
                self.float_text(prop.x, prop.y - 70,
                                'Versteck wird geöffnet!',
                                (255, 150, 110), 13)
            prop.hide_open_t = _status_secs(
                getattr(prop, 'hide_open_t', 0.0)) + dt
            if prop.hide_open_t >= bal['hide_open_hold']:
                self.leave_hideout(p, 'Herausgezogen!', forced=True,
                                   opener=opener)

    # ------------------------------------------------ Koerper verstauen
    def stash_body(self, p, prop):
        """Gezogenen Koerper in freiem Versteck verstauen.

        Drinnen keine Entdeckung/Wachruetteln (check_downed und
        Zeichnung lassen ihn aus), Versteck besetzt. Zeugen kennen
        es wie beim Einsteigen und oeffnen es (update_stash)."""
        if prop is None or prop.kind not in HIDEOUT_KINDS \
                or prop.dead \
                or getattr(prop, 'hide_occupant', None) is not None \
                or getattr(prop, 'stash', None) is not None \
                or not getattr(p, 'drag', None) \
                or getattr(p, 'downed', False) \
                or prop.edge_dist(p.x, p.y) >= 72:
            return False
        kind, obj = p.drag
        if kind == 'body':
            if obj not in (getattr(self, 'bodies', None) or []):
                return False
        elif getattr(obj, 'dead', False) \
                or getattr(obj, 'stashed_in', None) is not None:
            return False
        witnesses = self.hideout_witnesses(p, prop)
        actionable = [w for w in witnesses
                      if self._hide_actionable(w, p)]
        reported = any(getattr(w, 'kind', '') in ('camera', 'turret')
                       for w in witnesses)
        civil_report = any(getattr(w, 'faction', '') == 'civil'
                           for w in witnesses) and bool(
                               getattr(self, 'wanted', 0.0) > 0
                               or getattr(self, 'alarm', 0.0) > 0)
        if kind == 'body':
            self.bodies.remove(obj)
            obj['x'], obj['y'] = prop.x, prop.y
        else:
            obj.stashed_in = prop
            obj.stash_escape_t = 0.0
            obj.x, obj.y = prop.x, prop.y
            obj.vx = obj.vy = 0.0
            obj.moving = False
            obj.target = None
            obj.goal = None
            obj.path = None
            obj.down_seen = 0.0
            obj.down_found = False
            obj.down_wake_t = 0.0
        prop.stash = (kind, obj)
        prop.stash_known_by = list(actionable)
        prop.stash_reported = bool(reported or civil_report)
        prop.stash_known_t = (D.BAL['stash_known_s']
                              if actionable or prop.stash_reported
                              else 0.0)
        prop.stash_discover = 0.0
        prop.stash_open_t = 0.0
        prop.stash_opener = None
        p.drag = None
        p.drag_noise_t = 0.0
        if hasattr(p, 'break_cloak'):
            p.break_cloak()
        self.sfx('door_open', prop.x, prop.y, 0.4)
        self.noise(prop.x, prop.y, D.BAL['stash_noise'], p,
                   quiet=True)
        for w in actionable:
            w.suspicion = max(_status_secs(
                getattr(w, 'suspicion', 0.0)), 0.85)
            w.suspicion_pos = (prop.x, prop.y)
            if getattr(w, 'state', '') != 'combat':
                w.state = 'search'
            w.goal = (prop.x, prop.y)
            w.search_t = max(_status_secs(
                getattr(w, 'search_t', 0.0)),
                D.BAL['stash_known_s'])
            w.path = None
        if reported:
            ev = getattr(self, 'events', None)
            if ev is not None and hasattr(ev, 'set_known'):
                ev.set_known((prop.x, prop.y),
                             D.BAL['stash_known_s'])
            if any(getattr(w, 'kind', '') == 'camera'
                   for w in witnesses):
                self.alarm_on(prop.x, prop.y,
                              'Kamera hat das Verstauen gesehen '
                              '- ALARM!')
        if actionable or prop.stash_reported:
            self.float_text(prop.x, prop.y - 70,
                            'GESEHEN! Versteck bekannt',
                            (255, 110, 90), 14)
            self.toast('Das Verstauen wurde gesehen - das '
                       'Versteck ist bekannt, Sucher kommen her.',
                       (255, 170, 120))
        else:
            self.float_text(prop.x, prop.y - 70, 'Verstaut',
                            (160, 230, 255), 13)
        return True

    def _stash_landing(self, prop, obj):
        fake = type('P', (), {'r': 14.0, 'hide_exit': None})()
        return self.hideout_landing(fake, prop)

    def eject_stash(self, prop, reason='', opener=None):
        """Koerper ehrlich heraus: Leiche liegt wieder offen
        (entdeckbar), Bewusstloser liegt am Einstieg. Oeffner
        befreit Gefesselte und sucht den Ort ab."""
        stash = getattr(prop, 'stash', None)
        if stash is None:
            return False
        kind, obj = stash
        prop.stash = None
        prop.stash_known_by = []
        prop.stash_reported = False
        prop.stash_known_t = 0.0
        prop.stash_discover = 0.0
        prop.stash_open_t = 0.0
        prop.stash_opener = None
        lx, ly = self._stash_landing(prop, obj)
        if kind == 'body':
            obj['x'], obj['y'] = lx, ly
            bodies = getattr(self, 'bodies', None)
            if bodies is None:
                bodies = self.bodies = []
            if obj not in bodies:
                bodies.append(obj)
            if opener is not None:
                obj['found'] = True
        else:
            obj.stashed_in = None
            obj.stash_escape_t = 0.0
            obj.x, obj.y = lx, ly
            obj.vx = obj.vy = 0.0
            if opener is not None \
                    and _status_secs(getattr(obj, 'bound_t', 0.0)) > 0:
                self.release_bound(obj, 'helper')
        if reason:
            self.float_text(lx, ly - 66, reason, (255, 190, 120), 13)
        if opener is not None and not getattr(opener, 'dead', False):
            opener.suspicion = 1.0
            opener.suspicion_pos = (lx, ly)
            if getattr(opener, 'state', '') != 'combat':
                opener.state = 'search'
            opener.goal = (lx, ly)
            opener.search_t = max(_status_secs(
                getattr(opener, 'search_t', 0.0)),
                D.BAL['down_search_s'])
            opener.path = None
            if hasattr(opener, 'alert'):
                opener.alert(self, (lx, ly))
                if getattr(opener, 'state', '') != 'combat':
                    opener.state = 'search'
                    opener.goal = (lx, ly)
        return True

    def unstash_body(self, p, prop):
        """Bruder holt den Koerper selbst wieder heraus."""
        if prop is None or getattr(prop, 'stash', None) is None \
                or getattr(p, 'downed', False) \
                or getattr(p, 'drag', None) \
                or prop.edge_dist(p.x, p.y) >= 72:
            return False
        self.sfx('door_open', prop.x, prop.y, 0.35)
        self.noise(prop.x, prop.y, D.BAL['stash_out_noise'], p,
                   quiet=True)
        return self.eject_stash(prop, 'Körper herausgeholt')

    def update_stash(self, dt):
        """Bekannte Zeugen oeffnen das Versteck, Suchende dicht
        daneben entdecken den Geruch (langsamer als einen Bruder),
        wach ungefesselt drinnen bricht polternd aus."""
        bal = D.BAL
        for prop in list(getattr(self, 'props', ()) or ()):
            stash = getattr(prop, 'stash', None)
            if stash is None:
                continue
            kind, obj = stash
            if prop.dead:
                self.eject_stash(prop, 'Versteck zerstört - '
                                 'Körper liegt offen!')
                continue
            if kind != 'body':
                if getattr(obj, 'dead', False):
                    # Drinnen gestorben: wird ehrlich zur Leiche
                    # im Versteck statt unsichtbar zu verschwinden.
                    prop.stash = ('body', {
                        'x': prop.x, 'y': prop.y,
                        'kind': getattr(obj, 'kind', 'civilian'),
                        'faction': getattr(obj, 'faction', ''),
                        'robot': getattr(obj, 'body', '') == 'robot',
                        'found': False, 'reported': True})
                    obj.stashed_in = None
                    continue
                awake = (_status_secs(getattr(obj, 'sleep', 0.0)) <= 0
                         and _status_secs(
                             getattr(obj, 'stun', 0.0)) <= 0
                         and _status_secs(
                             getattr(obj, 'freeze', 0.0)) <= 0
                         and _status_secs(
                             getattr(obj, 'bound_t', 0.0)) <= 0)
                if awake:
                    obj.stash_escape_t = _status_secs(getattr(
                        obj, 'stash_escape_t', 0.0)) + dt
                    if obj.stash_escape_t >= bal['stash_escape_s']:
                        self.noise(prop.x, prop.y,
                                   bal['stash_bang_noise'], obj)
                        self.eject_stash(
                            prop, 'Aus dem Versteck ausgebrochen!')
                        obj.suspicion = max(_finite(getattr(
                            obj, 'suspicion', 0.0)),
                            bal['bind_suspicion'])
                        obj.suspicion_pos = (obj.x, obj.y)
                        if getattr(obj, 'faction', '') == 'civil':
                            obj.state = 'flee'
                            obj.flee_t = max(_status_secs(getattr(
                                obj, 'flee_t', 0.0)), 4.0)
                        else:
                            obj.alerted = True
                            obj.state = 'search'
                            obj.goal = (obj.x, obj.y)
                            obj.search_t = bal['down_search_s']
                            obj.path = None
                        self.toast('Jemand ist aus einem Versteck '
                                   'ausgebrochen - der Ort wird '
                                   'abgesucht.', (255, 190, 120))
                        continue
                else:
                    obj.stash_escape_t = 0.0
            known_by = [w for w in getattr(prop, 'stash_known_by', [])
                        if self._hide_awake(w)]
            prop.stash_known_by = known_by
            if getattr(prop, 'stash_known_t', 0.0) > 0:
                prop.stash_known_t -= dt
                if prop.stash_known_t <= 0 and not known_by:
                    prop.stash_reported = False
                    prop.stash_open_t = 0.0
                    prop.stash_opener = None
            if not known_by and not getattr(prop, 'stash_reported',
                                            False):
                finder, rate = None, 0.0
                for n in getattr(self, 'active', ()) or ():
                    if not self._hide_awake(n) \
                            or getattr(n, 'faction', '') in (
                                'ally', 'civil') \
                            or getattr(n, 'stashed_in', None) \
                            is not None:
                        continue
                    searching = bool(
                        getattr(n, 'alerted', False)
                        or getattr(n, 'provoked', False)
                        or getattr(n, 'state', '') in (
                            'search', 'combat')
                        or _status_secs(getattr(
                            n, 'suspicion', 0.0)) >= 0.35)
                    rng = bal['hide_discover_range'] if searching \
                        else bal['hide_calm_range']
                    if prop.edge_dist(n.x, n.y) > rng:
                        continue
                    if n.perceive(prop.x, prop.y,
                                  rng + prop.r) is None:
                        continue
                    if not self.world.los(n.x, n.y, prop.x, prop.y):
                        continue
                    close = 1.3 - 0.6 * min(
                        1.0, prop.edge_dist(n.x, n.y)
                        / max(1.0, rng))
                    r = close / bal['hide_discover_s'] * (
                        bal['stash_discover_mult']
                        if searching else
                        bal['stash_discover_mult']
                        * bal['hide_calm_mult'])
                    if r > rate:
                        finder, rate = n, r
                if finder is None:
                    prop.stash_discover = max(
                        0.0, _status_secs(getattr(
                            prop, 'stash_discover', 0.0))
                        - dt / bal['hide_decay_s'])
                else:
                    prop.stash_discover = min(
                        1.0, _status_secs(getattr(
                            prop, 'stash_discover', 0.0))
                        + rate * dt)
                    finder.suspicion = max(
                        _status_secs(getattr(finder, 'suspicion', 0.0)),
                        min(0.99, prop.stash_discover))
                    finder.suspicion_pos = (prop.x, prop.y)
                    if prop.stash_discover >= 1.0:
                        prop.stash_known_by = [finder]
                        prop.stash_known_t = bal['stash_known_s']
                        finder.alert(self, (prop.x, prop.y))
                        finder.state = 'search'
                        finder.goal = (prop.x, prop.y)
                        finder.search_t = max(_status_secs(getattr(
                            finder, 'search_t', 0.0)),
                            bal['stash_known_s'])
                        self.float_text(prop.x, prop.y - 70,
                                        'VERSTECK ENTDECKT!',
                                        (255, 110, 90), 14)
                        self.toast('Ein Versteck wurde entdeckt - '
                                   'jemand öffnet es.',
                                   (255, 170, 120))
            searchers = [w for w in getattr(prop, 'stash_known_by',
                                            [])
                         if self._hide_actionable(w)]
            if getattr(prop, 'stash_reported', False):
                for n in getattr(self, 'active', ()) or ():
                    if n not in searchers \
                            and self._hide_actionable(n) \
                            and math.hypot(n.x - prop.x,
                                           n.y - prop.y) < 760:
                        searchers.append(n)
            opener = min(searchers,
                         key=lambda n: prop.edge_dist(n.x, n.y),
                         default=None)
            prop.stash_opener = opener
            if opener is None:
                prop.stash_open_t = max(
                    0.0, _status_secs(getattr(
                        prop, 'stash_open_t', 0.0)) - dt)
                continue
            if prop.edge_dist(opener.x, opener.y) > 58:
                prop.stash_open_t = max(
                    0.0, _status_secs(getattr(
                        prop, 'stash_open_t', 0.0)) - dt)
                if getattr(opener, 'state', '') != 'combat':
                    opener.state = 'search'
                    if getattr(opener, 'goal', None) != (prop.x,
                                                         prop.y):
                        opener.goal = (prop.x, prop.y)
                        opener.path = None
                    opener.search_t = max(_status_secs(getattr(
                        opener, 'search_t', 0.0)), 3.0)
                continue
            opener.ang = math.atan2(prop.y - opener.y,
                                    prop.x - opener.x)
            opener.suspicion = 1.0
            opener.suspicion_pos = (prop.x, prop.y)
            if _status_secs(getattr(prop, 'stash_open_t', 0.0)) <= 0:
                self.float_text(prop.x, prop.y - 70,
                                'Versteck wird geöffnet!',
                                (255, 150, 110), 13)
            prop.stash_open_t = _status_secs(getattr(
                prop, 'stash_open_t', 0.0)) + dt
            if prop.stash_open_t >= bal['stash_open_hold']:
                self.eject_stash(prop, 'Versteck geöffnet!',
                                 opener=opener)


    def update_shards(self, dt):
        """Ueber Scherben laufen knirscht: nur in Bewegung, nur
        auf zerbrochenem Fenster, geduckt halb so weit."""
        broken = getattr(self, 'broken_windows', None)
        if not broken:
            return
        bal = D.BAL
        for p in getattr(self, 'players', ()) or ():
            key = (int(p.x // T), int(p.y // T))
            prev = getattr(p, '_shard_pos', None)
            moved = (math.hypot(p.x - prev[0], p.y - prev[1])
                     if prev else 0.0)
            p._shard_pos = (p.x, p.y)
            p._shard_t = max(0.0, getattr(p, '_shard_t', 0.0) - dt)
            if key not in broken or moved < 1.0 \
                    or getattr(p, 'downed', False):
                continue
            if p._shard_t > 0:
                continue
            p._shard_t = bal['window_shard_every']
            radius = bal['window_shard_noise'] * (
                bal['window_shard_sneak_mult']
                if getattr(p, 'sneaking', False) else 1.0)
            self.sfx('glass', p.x, p.y, 0.25)
            self.noise(p.x, p.y, radius, p, quiet=True)

    def _npc_door(self, tx, ty):
        w = self.world
        w.door_orig[(tx, ty)] = C.T_DOOR_LOCKED
        w.set_tile(tx, ty, C.T_DOOR_OPEN)
        w.door_timer[(tx, ty)] = 1.2
        return True

    # ------------------------------------------------------------------ combat
    def spawn_bullet(self, owner, x, y, ang, speed, dmg, dtype, faction, color=None, life=1.2, r=4, special=None, bounces=0, kb=120, cause=None, ambush=False, direct=False):
        if len(self.bullets) > 420:
            return None
        if cause is None and faction in ('player', 'ally'):
            cause = damage_approach(owner, dtype, special=special)
        b = Bullet(owner, x, y, ang, speed, dmg, dtype, faction, color or D.DTYPE_COLOR.get(dtype, (255, 255, 200)), life, r, special, bounces, kb, cause, ambush, direct)
        self.bullets.append(b)
        return b

    def fire_weapon(self, owner, key, ang, mult=1.0, dtype=None):
        w = D.WEAPONS[key]
        isp = owner.is_player
        dt_ = dtype or w['dtype']
        ox, oy = owner.x + math.cos(ang) * 22, owner.y - 22 + math.sin(ang) * 22
        if self.world.solid_px(ox, oy + 22):
            ox, oy = owner.x, owner.y - 22
        fac = owner.faction
        sp = w['special']
        cause = weapon_approach(key)
        ambush = bool(isp and getattr(owner, 'ambush', False))
        col = w['color'] if dtype is None else D.DTYPE_COLOR.get(dtype, w['color'])
        self.light_flash(ox, oy + 16, 130 if isp else 100, col, 0.07, 1.2 if isp else 0.8)
        _mr, _ms, _mt = D.muzzle_light(w['noise'])
        self.reveal_light(ox, oy + 16, _mr, _ms, _mt)
        if getattr(self, 'cfx', None):
            self.cfx.on_fire(self, owner, key, ox, oy, ang, col)
        if isp:
            owner.cover_reveal_t = D.BAL['cover_reveal_s']
            owner._recoil_t=0.09; owner._recoil_ang=ang
            self.shake(1.1 if key not in ('shotgun','rocket','railgun','launcher') else 2.0, -math.cos(ang), -math.sin(ang)*0.7)
            self.sfx(SHOT_SFX.get(key, 'shoot_pistol'), owner.x, owner.y, 0.7)
            self.noise(owner.x, owner.y, w['noise'], owner)
            if w['noise'] > 160 and hasattr(self,
                                            'disguise_action_seen'):
                self.disguise_action_seen(owner, w['noise'],
                                          'Schuss gesehen')
            if key in ('shotgun', 'rocket', 'railgun', 'launcher'):
                self.shake(4)
                self.mgr.rumble(owner.dev, 0.6, 120)
        else:
            self.sfx('enemy_shot' if key not in ('shotgun', 'rifle') else SHOT_SFX[key], owner.x, owner.y, 0.5)
        if sp == 'rail':
            x1, y1 = ox + math.cos(ang) * w['range'], oy + math.sin(ang) * w['range']
            self.beams.append([ox, oy, x1, y1, col, 0.25, 0.25, 5])
            if isp:                     # the beam also goes through crates, barrels, turrets ...
                for pr in self.props:
                    if pr.dead or pr.kind not in BULLET_STOP or pr.footprint is None:
                        continue
                    if segment_rect_hit(ox, oy + 22, x1, y1 + 22, pr.footprint, 8) is not None:
                        self.hurt_prop(pr, w['dmg'] * mult, owner, cause=cause)
            on_line = []
            for a in self.targets_for(owner):
                if isp and a.faction == 'civil' and not a.psycho:
                    continue            # spares bystanders
                t = segment_ellipse_hit(ox, oy, x1, y1, a.x, a.y - 14, a.r + 8, a.r + 16)
                if t is not None:
                    on_line.append((t * w['range'], id(a), a))
            # B2: the beam loses power with every body and behind a wall, and stops after a few targets
            on_line.sort()
            bal = D.BAL
            power = 1.0
            for i, (t, _, a) in enumerate(on_line[:bal['rail_max'] if isp else 99]):
                k = power
                if isp and not self.world.los(owner.x, owner.y, a.x, a.y):
                    k *= bal['rail_wall']
                self.hurt(a, w['dmg'] * mult * k, dt_, owner, math.cos(ang) * 300, math.sin(ang) * 300, cause=cause, ambush=ambush, direct=True)
                if isp:
                    power *= bal['rail_falloff']
            return
        if sp == 'chain':
            hit = set()
            cx, cy, cur_ang = ox, oy, ang
            chain_m = getattr(self.weather, 'chain_mult', 1.0)      # rain: shock chains reach further
            rng = w['range'] * chain_m
            for i in range(D.BAL['chain_max']):
                best, bd = None, rng
                for a in self.targets_for(owner):
                    if a in hit or (isp and a.faction == 'civil' and not a.psycho):
                        continue
                    dx, dy = a.x - cx, a.y - 14 - cy
                    d = max(0.0, math.hypot(dx, dy) - a.r)
                    body_ang = math.asin(min(1.0, a.r / max(math.hypot(dx, dy), 1.0)))
                    if d < bd and (i > 0 or abs(ang_diff(math.atan2(dy, dx), cur_ang)) < 0.5 + body_ang) and self.world.los(cx, cy + 14, a.x, a.y):
                        best, bd = a, d
                if best is None and isp:        # no enemy in reach: the arc grabs a machine, barrel or crate
                    pb, pd = None, rng
                    for pr in self.props:
                        if pr.dead or pr.hp > 1e8 or pr.kind not in BULLET_STOP or pr in hit:
                            continue
                        dx, dy = pr.x - cx, pr.y - 14 - cy
                        d = pr.edge_dist(cx, cy + 14)
                        body_ang = math.asin(min(1.0, pr.r / max(math.hypot(dx, dy), 1.0)))
                        if d < pd and (i > 0 or abs(ang_diff(math.atan2(dy, dx), cur_ang)) < 0.45 + body_ang):
                            pb, pd = pr, d
                    if pb is not None:
                        hx, hy, _, _ = self.world.raycast(cx, cy + 14, math.atan2(pb.y - 14 - cy, pb.x - cx), pd)
                        if math.hypot(hx - cx, hy - (cy + 14)) > pd - 40:
                            self.beams.append([cx, cy, pb.x, pb.y - 24, col, 0.14, 0.14, 3, True])
                            self.hurt_prop(pb, w['dmg'] * mult, owner, cause=cause)
                            hit.add(pb)
                            cx, cy = pb.x, pb.y - 14
                            rng = D.BAL['chain_jump'] * chain_m
                            continue
                if best is None:
                    if i == 0:
                        hx, hy, _, _ = self.world.raycast(ox, oy + 16, ang, rng * 0.7)
                        self.beams.append([ox, oy, hx, hy - 16, col, 0.12, 0.12, 2, True])
                    break
                self.beams.append([cx, cy, best.x, best.y - 14, col, 0.14, 0.14, 3, True])
                self.hurt(best, w['dmg'] * mult * (D.BAL['chain_falloff'] ** i), dt_, owner, 0, 0, cause=cause, ambush=ambush, direct=True)
                hit.add(best)
                cx, cy = best.x, best.y - 14
                rng = D.BAL['chain_jump'] * chain_m
            return
        speed = w['speed']
        spread = w['spread']
        life = w['range'] / max(1, speed)
        dmg = w['dmg'] * mult
        if not isp:
            speed = min(speed * D.CALM['proj_mult'], D.CALM['proj_cap'])      # calm pass: slow enough to see and side-step
            spread += 3
            life = D.CALM['proj_range'] / speed
        special, bounces, r = None, 0, 4
        if sp == 'pierce':
            special = 'pierce'
        elif sp == 'rocket':
            special, r = 'rocket', 6
        elif sp == 'bounce_nade':
            special, bounces, r, life = 'nade', D.BAL['bounce_nade_bounces'], 6, 1.15
        elif sp == 'sleep':
            special = 'sleep'
        elif sp == 'freeze':
            special = 'freeze'
        elif sp == 'flame':
            special, r = 'flame', 7
        elif sp == 'ricochet':
            special, bounces, r = 'saw', D.BAL['saw_bounces'], 6
        elif sp == 'gift':
            special, r = 'gift', 7
        if isp and owner.has('ricochet') and bounces == 0 \
                and special in (None, 'pierce', 'sleep', 'freeze'):
            # Normale/durchschlagende/Schlaf-/Frostkugeln: genau ein
            # Abpraller. Rakete/Granate/Geschenk/Saegeblatt (schon 4) und
            # Strahl/Blitz (kein Projektil) bleiben ehrlich unveraendert.
            bounces = int(D.BAL['ricochet_bounces'])
        n_pel = w['pellets']
        if not isp and n_pel > 1:           # calm pass: 4 Pellets, kein Schadensbonus obendrauf (kein One-Volley-Down)
            n_pel = (n_pel + 1) // 2
            spread *= 0.75
        for _ in range(n_pel):
            a = ang + math.radians(random.uniform(-spread, spread))
            s = speed * (random.uniform(0.85, 1.1) if w['pellets'] > 1 or sp == 'flame' else 1)
            b = self.spawn_bullet(owner, ox, oy, a, s, dmg, dt_, fac, col, life, r, special, bounces, w['kb'], cause=cause, ambush=ambush, direct=True)
            if b and sp == 'breach':
                b.special = 'breach'

    def targets_for(self, owner):
        """actors an attack of `owner` can hurt"""
        out = []
        if owner.is_player or owner.faction == 'ally':
            for n in self.active:
                if (not n.dead and n.faction != 'ally'
                        and getattr(n, 'boss_outcome', None) not in BOSS_OUTCOMES):
                    out.append(n)
        else:
            for p in (self.players if (owner.faction != 'civil' or getattr(owner, 'provoked', False)) else ()):
                if not p.downed and not getattr(p, 'hideout', None):
                    out.append(p)
            for n in self.active:
                if n is not owner and not n.dead and (owner.faction == 'psycho' or self.npc_enemies(owner, n)):
                    out.append(n)
        return out

    def melee_attack(self, owner, key, ang, mult=1.0, dtype=None):
        w = D.WEAPONS[key]
        dt_ = dtype or w['dtype']
        isp = owner.is_player
        reach = w['reach'] + owner.r
        if isp and owner.has('melee'):
            reach *= D.BAL['melee_reach_mult']
        lunge = isp and getattr(owner, 'lunge', False)
        if lunge:
            reach *= 1.45
        owner.swing = 0.16
        owner.swing_key = key
        if isp:
            owner.cover_reveal_t = D.BAL['cover_reveal_s']
        half = math.radians(w['arc']) / 2
        if isp and getattr(self, 'cfx', None):      # B7: every swing of a brother is visible, also into thin air
            self.cfx.on_swing(self, owner, ang, reach, half, w['color'])
        self.sfx('katana' if dt_ == 'blade' else 'melee_swing', owner.x, owner.y, 0.5)
        if dt_ in ('energy', 'fire', 'shock'):
            # Leuchtende Nahkampfwaffen verraten den Schwung im Dunkeln.
            self.reveal_light(owner.x, owner.y, D.BAL['dyn_melee_r'],
                              D.BAL['dyn_melee_strength'],
                              D.BAL['dyn_melee_s'])
        if isp and w['noise'] > 100:
            self.noise(owner.x, owner.y, w['noise'], owner)
        if isp and hasattr(self, 'disguise_action_seen'):
            self.disguise_action_seen(
                owner, max(150.0, w['noise']), 'Nahkampf gesehen')
        # Nahkampf-Combo (Rechtsklick): Trefferkette innerhalb 2,5 s, dritter
        # Schlag staerker + Rueckstoss, Bruder in Naehe zaehlt zur Kette.
        combo_mult = 1.0
        if isp:
            now = getattr(self, 'total_time', 0)
            if now - getattr(owner, 'combo_t', -99) > 2.5:
                owner.combo = 0
            owner.combo_t = now
            if getattr(owner, 'combo', 0) >= 2:
                combo_mult = 1.6
        hit_any = False
        for a in self.targets_for(owner):
            dx, dy = a.x - owner.x, a.y - owner.y
            d = math.hypot(dx, dy)
            if sector_hits_circle(owner.x, owner.y, ang, reach, half, a.x, a.y, a.r):
                # Sight to the nearest body point: a shoulder around a corner
                # can be hit, a centre behind a wall cannot.
                lx = a.x - dx / (d or 1) * a.r * 0.8
                ly = a.y - dy / (d or 1) * a.r * 0.8
                if not self.world.los(owner.x, owner.y, lx, ly):
                    continue
                hit_any = True
                kb = w['kb'] * (2.0 if lunge else 1) + (240 if lunge else 0)
                dealt = self.hurt(a, w['dmg'] * mult * combo_mult, dt_, owner, dx / (d or 1) * kb, dy / (d or 1) * kb, melee=True, special=w['special'], cause=weapon_approach(key), ambush=bool(isp and getattr(owner, 'ambush', False)), direct=True)
                if not isp and 'vampir' in getattr(owner, 'affixes', ()):
                    owner.hp = min(owner.maxhp, owner.hp + dealt * D.BAL['affix_vampir_frac'])
                if not isp and 'frost' in getattr(owner, 'affixes', ()):
                    a.chill = max(a.chill, D.BAL['affix_frost_chill'])
        if hit_any and isp:
            owner.combo = getattr(owner, 'combo', 0) + 1
            other = self.other(owner) if hasattr(self, 'other') else None
            if other is not None and not other.downed and math.hypot(other.x-owner.x, other.y-owner.y) < 300:
                owner.combo += 0  # Bruder-Naehe haelt Kette: Zeitfenster verlaengert
                owner.combo_t = getattr(self, 'total_time', 0) + 0.8
            if combo_mult > 1.0:
                owner.combo = 0
                self.float_text(owner.x, owner.y - 64, 'COMBO x3!', (255, 220, 140), 16)
                self.ring(owner.x, owner.y, 90, (255, 220, 140))
                st = getattr(self, 'stadtleben', None)
                if st is not None: st.warmth = min(100.0, st.warmth + 2.0)
            elif owner.combo >= 2:
                self.float_text(owner.x, owner.y - 64, 'Combo %d' % owner.combo, (255, 240, 200), 13)
        if hit_any:
            self.sfx('melee_hit', owner.x, owner.y, 0.6)
            if isp:
                self.shake(2.5)
        # Props + tiles: nearest exact sector contact wins.  A crate in
        # front of a door takes the swing; a door in front of a crate does.
        fx, fy = owner.x + math.cos(ang) * reach * 0.75, owner.y + math.sin(ang) * reach * 0.75
        tile_dmg = {'demolish': 80, 'saw': 9, 'breach': 30}.get(w['special'], 0)
        cands = []
        tx0, tx1 = int((owner.x - reach) // T), int((owner.x + reach) // T)
        ty0, ty1 = int((owner.y - reach) // T), int((owner.y + reach) // T)
        for ty in range(ty0, ty1 + 1):
            for tx in range(tx0, tx1 + 1):
                t = self.world.tile(tx, ty)
                if t not in (C.T_WINDOW, C.T_DOOR, C.T_DOOR_LOCKED, C.T_WALL):
                    continue
                rect = (tx * T, ty * T, T, T)
                if sector_hits_rect(owner.x, owner.y, ang, reach, half, rect):
                    cands.append((rect_dist(owner.x, owner.y, rect), 'tile', (tx, ty, t)))
        if isp:
            for pr in self.props:
                if pr.dead or pr.footprint is None:
                    continue
                if abs(pr.x - owner.x) > reach + pr.r or abs(pr.y - owner.y) > reach + pr.r:
                    continue
                if sector_hits_rect(owner.x, owner.y, ang, reach, half, pr.footprint):
                    cands.append((pr.edge_dist(owner.x, owner.y), 'prop', pr))
        cands.sort(key=lambda c: c[0])
        if cands:
            _d, kind, obj = cands[0]
            if kind == 'prop':
                self.hurt_prop(obj, w['dmg'] * mult, owner, cause=weapon_approach(key))
            else:
                tx, ty, t = obj
                px, py = rect_closest(owner.x, owner.y, (tx * T, ty * T, T, T))
                if t in (C.T_WINDOW, C.T_DOOR, C.T_DOOR_LOCKED):
                    if t == C.T_DOOR_LOCKED and not tile_dmg:
                        if isp:
                            if getattr(self, 'cfx', None):
                                self.cfx.locked(self, tx, ty, owner)
                            self.world.damage_tile(tx, ty, max(2.0, w['dmg'] * 0.18), True)
                            self.sfx('door_bash', px, py, 0.6)
                            self.noise(px, py, 420, owner)
                    else:
                        self.world.damage_tile(tx, ty, max(tile_dmg, w['dmg'] * 0.6), bool(tile_dmg))
                        if t != C.T_WINDOW:
                            self.sfx('door_bash', px, py, 0.6)
                            if isp:
                                self.noise(px, py, 260, owner)
                elif t == C.T_WALL and tile_dmg and isp:
                    self.world.damage_tile(tx, ty, tile_dmg)
        if w['special'] == 'demolish' and isp:
            self.ring(fx, fy, 60, (255, 200, 120))
            self.shake(5)

    def hurt(self, t, dmg, dtype, src=None, kx=0, ky=0, dot=False, melee=False, special=None, cause=None, ambush=False, direct=False):
        """central damage function; returns the damage dealt"""
        if t.dead:
            return 0
        if isinstance(t, Prop):
            self.hurt_prop(t, dmg, src, cause=cause)
            return dmg
        if t.is_player:
            # Verbündete (NPC/Geschütz) verletzen die Brüder nie -- ihre
            # Kugeln und Nahkampf taten es schon nicht, ihre Explosionen
            # frueher schon. Bruder-Friendly-Fire bleibt 25%.
            if src is not None and not getattr(src, 'is_player', False) and (
                    getattr(src, 'faction', None) == 'ally'
                    or getattr(src, 'ally', False)):
                return 0
            if t.invuln > 0 or t.downed:
                return 0
            if t is src and dtype == 'fire' and t.cls == 'pyro':
                return 0
            dmg0 = dmg
            if t.cls == 'tank':
                dmg *= D.BAL['tank_dr_mult']
            if t.has('armor'):
                dmg *= D.BAL['armor_mult']
            if t.has('brother'):
                o = self.other(t)
                if o and not o.downed and math.hypot(o.x - t.x, o.y - t.y) < D.BAL['brother_range']:
                    dmg *= D.BAL['brother_dr_mult']
            dmg = max(dmg, dmg0 * (1.0 - D.BAL['dr_cap']))      # B3: stacked armour has diminishing returns
            if dtype == 'explosive':
                dmg *= D.BAL['pyro_explosive_mult'] if t.cls == 'pyro' else 1.0
            if src is not None and getattr(src, 'is_player', False) and src is not t:
                if melee or dot or dtype in ('fire', 'tranq', 'cryo'):
                    return 0        # friendly fire: only bullets and explosions, at 25%
                dmg *= 0.25
            if src is None or not getattr(src, 'is_player', False):
                # Unterstuetzung senkt nur Schaden von Gegnern/Welt.
                # Eigene Explosionen und Friendly Fire bleiben ehrlich.
                dmg *= _assist()['dmg_mult']
            incoming = dmg
            if t.shield > 0:
                ab = min(t.shield, dmg)
                t.shield -= ab
                dmg -= ab
            if not dot and incoming > 0:
                # Direction is information, not a flash: it also shows when
                # the shield ate the whole hit, and it never points through
                # a guessed attacker position when knockback knows better.
                note_damage_direction(
                    t, damage_direction(t, src, kx, ky),
                    0.35 + 0.65 * min(1.0, incoming / max(1.0, t.maxhp * 0.18)))
            t.hp -= dmg
            t.last_hit = self.time
            if not dot and not melee and src is not None and not getattr(src, 'is_player', False) and getattr(src, 'affixes', None):
                if 'vampir' in src.affixes:         # elite affixes also work for ranged elites
                    src.hp = min(src.maxhp, src.hp + dmg * D.BAL['affix_vampir_frac'])
                if 'frost' in src.affixes:
                    t.chill = max(t.chill, D.BAL['affix_frost_chill'])
            if not dot:
                t.hurt_t = 0.5
                t.flash = 0.1
                t.knock(kx * 0.6, ky * 0.6)
                self.sfx('hurt', t.x, t.y, 0.7)
                self.mgr.rumble(t.dev, 0.7, 160)
                self.shake(3)
                if dtype == 'fire':
                    t.burn = max(t.burn, D.BAL['burn_s_player'])
                    t.burn_src = src
                if melee and t.has('thorns') and src is not None and not src.dead:
                    self.hurt(src, D.BAL['thorns_dmg'], 'shock', t, cause='none')
            if t.hp <= 0:
                if t.has('second') and not t.second_used:
                    t.second_used = True
                    t.hp = t.maxhp * D.BAL['second_frac']
                    t.invuln = D.BAL['second_invuln_s']
                    self.toast('%s: Zweites Herz schlägt an!' % t.name, (255, 120, 180))
                    self.sfx('revive', t.x, t.y)
                else:
                    t.hp = 0
                    t.downed = True
                    if getattr(t, 'hideout', None) is not None:
                        self.leave_hideout(t, 'Aus dem Versteck gefallen',
                                           forced=True)
                    t.hurt_dirs = []
                    t.revive = 0
                    t.cloak = 0
                    self.sfx('downed', t.x, t.y)
                    self.toast('%s ist am Boden!' % t.name, (255, 90, 90))
            return dmg
        # ---------------- NPC
        n = t
        # Verbündete sind kein Friendly-Fire-Ziel und kein Loot-Farm:
        # Kugeln flogen schon durch sie, Nahkampf liess sie aus, aber
        # Explosionen/Feuer der Brüder (oder anderer Verbündeter)
        # trafen voll und zahlten Credits/Kills. Feinde/Welt treffen weiter.
        if getattr(n, 'faction', None) == 'ally' and src is not None and (
                getattr(src, 'is_player', False)
                or getattr(src, 'faction', None) == 'ally'
                or getattr(src, 'ally', False)):
            return 0
        if getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES:
            return 0        # Deal/Vertreiben ist die Loesung, kein Farm-Ziel danach
        dmg = max(0.0, _finite(dmg))
        base_dmg = dmg
        mult = D.dtype_mult(dtype, n.body)
        if getattr(src, 'psycho', False) and (n.faction == 'civil' or n.st['flee']):
            dmg *= 1.85       # residents are in real danger, not background decoration
            src.psycho_rampage = True
        if n.psycho and not dot:
            if getattr(n, 'psycho_dodge_t', 0) > 0 and not melee:
                dmg *= 0.35   # Sandevistan window: announced, short, melee still lands
                if random.random() < 0.5:
                    self.float_text(n.x, n.y - 58, 'AUSGEWICHEN', (120, 240, 255), 11)
            elif getattr(n, 'psycho_ability', '') == 'schockwelle' and dtype not in ('explosive', 'shock'):
                dmg *= 0.84   # plated heavy psycho: shock/explosive are the counter
        srcp = src is not None and getattr(src, 'is_player', False)
        n.killed_by_player = bool(srcp)
        ally_src = src is not None and not srcp and getattr(src, 'faction', None) == 'ally'
        if ally_src:
            # B4: allies never start a war with neutrals (police that is not hunting the brothers, calm guards, bystanders) ...
            if not n.psycho and (n.faction == 'civil' or n.st['flee'] or (n.faction in ('law', 'corp') and not n.hostile_to_players(self))):
                return 0
            dmg *= D.BAL['ally_dmg']        # ... and they help, they do not carry the fight
        if n.boss and not dot and getattr(n, 'b_guard', None):
            dmg *= D.BAL['boss_guard_dr']   # B5: shield elves alive - most of the damage is absorbed
            if self.time - getattr(n, 'guard_msg', -9.0) > 1.2:
                n.guard_msg = self.time
                self.float_text(n.x, n.y - 70, 'ABGESCHIRMT - erst die Wichtel!', (110, 170, 255), 14)
                self.puff(n.x, n.y - 24, (110, 170, 255), 6, glow=True)
        # Ueberraschung/Zustand: nur der hoechste Faktor. Der Tarnungs-
        # Faktor steckt schon im Angriffsschaden (dmg_mult/Bullet), darum
        # hier nicht noch einmal multiplizieren -- nur Ahnungslos/Schlaf/
        # Gefroren duerfen ihn nicht obendrauf stapeln.
        _surprise, _slabel, _shatter = surprise_mult(
            src, n, dtype, melee, special, dot, ambush, direct)
        if _shatter:
            n.freeze = 0
            self.puff(n.x, n.y - 20, (190, 230, 255), 14, glow=True, speed=220)
            self.sfx('glass', n.x, n.y, 0.7)
        if _slabel:
            self.float_text(n.x, n.y - 54, _slabel,
                            (190, 230, 255) if _slabel == 'ZERSPLITTERT!'
                            else (255, 230, 120), 13)
        mult *= _surprise / (D.BAL['ambush_mult'] if ambush and srcp and not dot else 1.0)
        if dtype == 'tranq':
            if n.body != 'robot' and not n.boss and not n.psycho:
                n.sleep = max(_finite(getattr(n, 'sleep', 0.0)),
                              D.BAL['tranq_sleep_flesh'] if n.body == 'flesh'
                              else D.BAL['tranq_sleep_armor'])
                n.state = 'calm'
                n.target = None
                self.float_text(n.x, n.y - 50, 'zzz', (160, 255, 160))
            else:
                self.float_text(n.x, n.y - 50, 'IMMUN', (160, 160, 160), 12)
            n.flash = 0.08
            if n.sleep <= 0:
                n.on_hit(self, src)
            return 0
        dmg *= mult
        # Anzeige-Faktor = alles, was wirklich gewirkt hat (Schadensart,
        # Ueberraschung, Ausweichen, Boss-Schild, Verbuendete), nicht nur
        # die Schadensart. Tarnungs-x3 steckt schon in base_dmg, darum
        # fuer die Anzeige wieder draufrechnen.
        display_mult = (dmg / base_dmg if base_dmg > 0 else mult)
        if ambush and srcp and not dot:
            display_mult *= D.BAL['ambush_mult']
        approach = damage_approach(src, dtype, melee, special, cause)
        record_mission_damage(n, approach, min(
            dmg, max(0.0, _finite(n.hp)) +
            max(0.0, _finite(getattr(n, 'shield', 0.0)))))
        total_dmg = dmg
        shield_absorbed = 0.0
        # Schild frisst Schaden -- auch Brand ueber Zeit, wie bei den
        # Bruedern. Frueher ging DoT am NPC-Schild vorbei in die LP.
        if _finite(getattr(n, 'shield', 0.0)) > 0:
            shield_absorbed = min(n.shield, dmg)
            n.shield -= shield_absorbed
            dmg -= shield_absorbed
            if not dot:
                self.puff(n.x, n.y - 20, (110, 170, 255), 3, glow=True)
        n.hp -= dmg
        n.last_hit = self.time
        if not dot:
            n.flash = 0.13
            if not n.boss:
                kq = 1.5 if n.body == 'flesh' else 0.8 if n.body == 'armor' else 1.15
                n.knock(kx * kq, ky * kq)
            if getattr(self, 'cfx', None):          # number, particles by body type, stagger, hit sound, hit-stop
                self.cfx.on_hit(self, n, total_dmg, display_mult, dtype, src, kx, ky, melee,
                                shield=shield_absorbed)
            else:
                col = (255, 235, 90) if display_mult > 1.25 else (150, 150, 160) if display_mult < 0.75 else (255, 255, 255)
                if total_dmg >= 1:
                    label = ('%d!' if display_mult > 1.25 else '%d') % round(total_dmg)
                    if shield_absorbed >= 1:
                        label += ' (%d Schild)' % round(shield_absorbed)
                    self.float_text(n.x, n.y - 44, label, col, 15 if display_mult > 1.25 else 13)
                elif display_mult < 0.75:
                    self.float_text(n.x, n.y - 42, 'WIDERSTAND', col, 11)
                self.puff(n.x, n.y - 18, (200, 30, 40) if n.body == 'flesh' else (255, 200, 90), 3, glow=n.body != 'flesh')
            # status effects (Frostkern: direkter Treffer, nie DoT/Tranq;
            # er verkuerzt eine laengere Verlangsamung/Einfrierung nie und
            # frisst den Schock-/Brand-Effekt der Waffe nicht mehr)
            if dtype == 'fire':
                # the flamethrower builds the burn up puff by puff, other fire sets it at once
                n.burn = (min(D.BAL['burn_flame_cap'], max(n.burn, 0.0) + D.BAL['burn_flame_add'])
                          if special == 'flame' else max(n.burn, D.BAL['burn_s']))
                n.burn_src = src
                n._burn_approach = approach
            if dtype == 'cryo':
                if n.boss or n.psycho:
                    n.slow = max(n.slow, D.BAL['frost_boss_slow_s'])
                else:
                    n.chill += D.BAL['chill_hit']
                    if n.chill > D.BAL['chill_freeze'] or (special == 'freeze' and melee):
                        n.freeze = max(n.freeze, D.BAL['frost_freeze_s'])
                        n.chill = 0
                        self.sfx('freeze', n.x, n.y, 0.6)
            elif dtype == 'shock':
                n.stun = max(n.stun, (D.BAL['shock_stun_robot'] if n.body == 'robot' else D.BAL['shock_stun_flesh']) * (D.BAL['shock_stun_boss_mult'] if n.boss else 1) * (0.4 if ally_src else 1))
            if srcp and src.has('frost'):
                proc = dtype != 'cryo' and random.random() < D.BAL['frost_freeze_chance']
                if proc and not (n.boss or n.psycho):
                    n.freeze = max(n.freeze, D.BAL['frost_freeze_s'])
                    n.chill = 0
                    self.sfx('freeze', n.x, n.y, 0.6)
                n.slow = max(n.slow, D.BAL['frost_boss_slow_s']
                             if proc and (n.boss or n.psycho)
                             else D.BAL['frost_slow_s'])
            if special == 'stun' and not n.boss:
                n.stun = max(n.stun, D.BAL['ally_stun'] if ally_src else D.BAL['melee_stun_s'])
            n.on_hit(self, src)
        if n.hp <= 0:
            self.kill(n, src, melee)
        return dmg

    def kill(self, n, src, melee=False):
        n.dead = True
        if getattr(self, 'cfx', None):
            self.cfx.pre_kill(self, n, src, melee)      # body is thrown back, death effects, kill confirm
        srcp = src is not None and getattr(src, 'is_player', False)
        robot = n.body == 'robot'
        self.sfx('robot_death' if robot else 'npc_death', n.x, n.y, 0.7)
        self.puff(n.x, n.y - 16, (255, 190, 80) if robot else (190, 20, 30), 12, glow=robot, speed=160)
        try:
            self.world.stamp(gfx.decal('robot_parts' if robot else 'blood', random.randrange(3)), n.x, n.y + 4)
            if n.boss:
                # Nur Bosse werden fest gestempelt; normale Koerper
                # zeichnet draw_view dynamisch aus self.bodies, damit
                # sie beim Ziehen ehrlich mitwandern (Blut bleibt).
                self.world.stamp(gfx.corpse(n.kind), n.x, n.y)
        except Exception:
            pass
        # Leichen ehrlich: der Koerper bleibt als Fundort liegen, nicht
        # nur als Bild. Ungesehene Zivil-/Polizei-Tote sind noch nicht
        # gemeldet -- wer sie findet, meldet sie dann (kein Doppelzaehlen
        # bei schon bezeugtem Kill).
        if not n.boss and n.kind != 'drone':
            _rep = True
            if n.faction in ('civil', 'law'):
                _ev = getattr(self, 'events', None)
                try:
                    _rep = bool(_ev is not None and _ev.witnesses(n.x, n.y))
                except Exception:
                    _rep = False
            if not hasattr(self, 'bodies'):
                self.bodies = []
            self.bodies.append({'x': n.x, 'y': n.y, 'faction': n.faction,
                                'kind': n.kind, 'robot': robot,
                                'found': False, 'seen': 0.0,
                                'reported': _rep})
        if n.faction != 'civil' or n.psycho:
            self.kills += 1
            self.total_kills += 1
        lo, hi = n.st['credits']
        cr = random.randint(lo, hi) if hi else 0
        if n.kind in COMBAT_KINDS:
            cr = int(cr * 1.6)   # fewer enemies: same economy per floor, more per duel
        if n.psycho:
            cr += 60
            if random.random() < 0.4:           # implants stay special: about 2 of 5 psychos carry a usable one
                self._mod_ok = 1
                self.add_pickup('mod', n.x, n.y)
                self.toast('Cyberpsycho ausgeschaltet! Er hinterlässt ein Implantat.', (255, 220, 90))
            else:
                cr += 60 + 15 * self.floor
                self.add_pickup(self.random_weapon(2), n.x, n.y)
                self.toast('Cyberpsycho ausgeschaltet! Sein Implantat ist durchgebrannt - Waffe und Credits bleiben.', (255, 220, 90))
            self.sfx('mission_done', None, None, 0.7)
        if cr:
            self.drop_credits(n.x, n.y, cr)
        if n.drops:
            self.add_pickup(n.drops, n.x + 10, n.y + 6)
        elif n.kind in COMBAT_KINDS:
            r = random.random()
            early = self.floor <= D.BAL['early_floors']         # B7: the first floors give a little more ammo and enemy guns
            am = D.BAL['early_ammo'] if early else 0.22   # fewer kills must not starve ammo
            if r < am:
                self.add_pickup('ammo', n.x, n.y + 8)
            elif r < am + 0.06:
                self.add_pickup(random.choice(LOOT_ITEMS), n.x, n.y + 8)
            elif r < am + (0.15 if early else 0.11) and n.weapon and n.weapon not in ('fist', 'pistol'):
                self.add_pickup(n.weapon, n.x, n.y + 8)
            elif n.affixes and r < 0.5:
                self.add_pickup(self.random_weapon(1), n.x, n.y + 8)
            elif n.affixes and r > 0.975:       # elites very rarely carry an implant
                self._mod_ok = 1
                self.add_pickup('mod', n.x, n.y + 8)
        if 'feuer' in n.affixes:
            self.explode(n.x, n.y, D.BAL['affix_feuer_radius'], D.BAL['affix_feuer_dmg'], n)
        if 'frost' in n.affixes:
            self.ring(n.x, n.y, D.BAL['affix_frost_nova_radius'], (170, 230, 255))
            for p in self.players:
                if math.hypot(p.x - n.x, p.y - n.y) < D.BAL['affix_frost_nova_radius']:
                    p.chill = max(p.chill, D.BAL['affix_frost_nova_chill'])
        if srcp:
            src.kills += 1
            if melee and not src.downed and self.total_time - getattr(src, 'killheal_t', -99.0) >= D.BAL['killheal_cd']:
                heal_ = 0                   # B3: heal-on-kill is small and at most once every 2 s (no saw-through-a-crowd refill)
                if src.has('vamp'):
                    heal_ += D.BAL['vamp_heal']
                if D.WEAPONS[src.melee]['special'] == 'lifesteal':
                    heal_ += D.BAL['lifesteal_heal']
                if heal_ and src.hp < src.maxhp:
                    src.killheal_t = self.total_time
                    src.hp = min(src.maxhp, src.hp + heal_)
                    self.float_text(src.x, src.y - 56, '+%d' % heal_, (220, 60, 90), 12)
            if src.has('boom') and random.random() < D.BAL['boom_kill_chance']:
                self.explode(n.x, n.y, D.BAL['boom_kill_radius'], D.BAL['boom_kill_dmg'], src)
        if n.boss:
            self._mod_ok = 1            # a boss always leaves exactly one implant
            self.boss_dead(n)
            self._mod_ok = 0
        if n.faction in ('civil','law') and srcp and not n.psycho and not getattr(n,'crime_hostile',False):
            self.crime(n)
        if getattr(src, 'psycho', False) and (n.faction == 'civil' or n.st['flee']):
            src.psycho_kills = getattr(src, 'psycho_kills', 0) + 1
            src.psycho_rampage = True
            ev = getattr(self, 'events', None)
            if ev is not None and hasattr(ev, 'on_psycho_kill'):
                try: ev.on_psycho_kill(src, n)
                except Exception as e: print('events.on_psycho_kill failed:', e)
        self.check_missions()

    def random_weapon(self, bonus=0):
        tier = 1
        r = random.random() + self.floor * 0.035 + bonus * 0.15
        if r > 1.0:
            tier = 3
        elif r > 0.6:
            tier = 2
        pool = [k for k, w in D.WEAPONS.items() if w['tier'] == tier] or ['smg']
        return random.choice(pool)

    def hurt_prop(self, p, dmg, src=None, cause=None):
        if p.dead or p.hp > 1e8:
            if p.kind == 'safe' and not p.used and dmg >= 45:
                self.open_safe(p, None, 'gewalt')
            return
        record_mission_damage(p, damage_approach(src, cause=cause),
                              min(_finite(dmg), max(0.0, _finite(p.hp))))
        p.hp -= dmg
        p.flash = 0.08
        if p.hp > 0:
            return
        p.dead = True
        _occ = getattr(p, 'hide_occupant', None)
        self.world.remove_prop_block(p)
        for c in p.cells:
            if self.prop_at.get(c) is p:
                del self.prop_at[c]
        p.cells = []
        if getattr(p, 'light', None) in self.lights_static:
            self.lights_static.remove(p.light)
        self.puff(p.x, p.base - 16, (150, 120, 90), 10, speed=150)
        if _occ is not None and getattr(_occ, 'hideout', None) is p:
            self.leave_hideout(_occ, 'Versteck zerstört!', forced=True)
        if getattr(p, 'stash', None) is not None:
            self.eject_stash(p, 'Versteck zerstört - Körper liegt '
                             'offen!')
        k = p.kind
        if k in ('barrel', 'car'):
            self.explode(p.x, p.base - 14, 120 if k == 'barrel' else 140, 60, src, cause='gewalt')
        elif k == 'generator':
            self.explode(p.x, p.base - 14, 80, 25, src, cause='gewalt')
            self.check_missions()
        elif k == 'crate':
            self.sfx('wall_break', p.x, p.y, 0.5)
            r = random.random()
            if r < 0.3:
                self.drop_credits(p.x, p.y, random.randint(4, 14))
            elif r < 0.45:
                self.add_pickup('ammo', p.x, p.y)
            elif r < 0.55:
                self.add_pickup(random.choice(LOOT_ITEMS), p.x, p.y)
        elif k == 'snowman':
            self.puff(p.x, p.base - 20, (240, 245, 255), 16, speed=140)
            if random.random() < 0.5:
                self.add_pickup('cookie', p.x, p.y)
        elif k in ('vending', 'atm'):
            if getattr(p, 'ev_use', None) == 'slot':
                # No cash pool here: smashing it only ends the remaining
                # plays, it never pays the vending-machine rest pool.
                self.float_text(p.x, p.y - 50,
                                'Glücksautomat zerstört: 0 Cr, Spiele weg',
                                (190, 200, 215), 13)
            elif machine_cash_left(p):
                p.used = True; p.hack_looted = True
                self.drop_credits(p.x, p.y + 20,
                                  random.randint(*MACHINE_DESTRUCTION_CREDITS))
            else:
                self.float_text(p.x, p.y - 50, 'Leer: 0 Cr', (190, 200, 215), 13)
            self.sfx('robot_death', p.x, p.y, 0.5)
        elif k in ('streetlamp', 'neon_sign'):
            # Lampen ehrlich: Glas knallt, Patrouillen suchen am
            # Ort, zerbrochen bleibt dunkel (Spur wie Fenster).
            self.sfx('glass', p.x, p.y, 0.7)
            self.puff(p.x, p.base - 40, (255, 220, 150), 12,
                      glow=True, speed=170)
            p.lamp_off = True
            self._lamp_ver = getattr(self, '_lamp_ver', 0) + 1
            self._lamp_trace(p, 'broken')
            self.float_text(p.x, p.y - 80, 'LICHT AUS!',
                            (255, 220, 150), 13)
            self.noise(p.x, p.y, D.BAL['lamp_break_noise'], src)
        elif k in ('turret', 'camera', 'terminal', 'server'):
            self.sfx('robot_death', p.x, p.y, 0.6)
            self.puff(p.x, p.base - 20, (255, 220, 120), 10, glow=True)
        else:
            self.sfx('wall_break', p.x, p.y, 0.4)

    def explode(self, x, y, radius, dmg, src=None, hurt_tiles=True, dtype='explosive', cause='gewalt', ambush=False, direct=False):
        srcp = src is not None and getattr(src, 'is_player', False)
        if srcp and src.has('boom'):
            radius *= D.BAL['boom_radius_mult']
        self.sfx('explosion_big' if radius > 110 else 'explosion', x, y, 1.0)
        self.shake(min(14, radius / 10))
        self.light_flash(x, y, radius * 3, (255, 190, 100), 0.35, 2.2)
        self.reveal_light(x, y, radius * D.BAL['dyn_explosion_r_mult'],
                          D.BAL['dyn_explosion_strength'],
                          D.BAL['dyn_explosion_s'])
        self.ring(x, y, radius, (255, 200, 120))
        self.puff(x, y, (255, 200, 90), 14, glow=True, speed=radius * 2.4, life=0.5, size=4)      # calm pass: fewer particles
        self.puff(x, y, (90, 85, 85), 8, speed=radius * 1.2, life=0.9, size=5)
        if getattr(self, 'cfx', None):
            self.cfx.on_explode(self, x, y, radius)
        try:
            sc = gfx.decal('scorch')
            self.world.stamp(sc, x, y, 170)
        except Exception:
            pass
        self.noise(x, y, 600, src)
        w = self.world
        if hurt_tiles:
            tr = int(radius // T) + 1
            cx, cy = int(x // T), int(y // T)
            for ty in range(cy - tr, cy + tr + 1):
                for tx in range(cx - tr, cx + tr + 1):
                    d = rect_dist(x, y, (tx * T, ty * T, T, T))
                    if d < radius + 10:
                        if w.tile(tx, ty) in (C.T_WALL, C.T_WINDOW, C.T_DOOR, C.T_DOOR_LOCKED):
                            w.damage_tile(tx, ty, 60 + 160 * (1 - d / (radius + 10)), True)
        for p in self.props:
            if not p.dead and abs(p.x - x) < radius + p.r + 20 and abs(p.y - y) < radius + p.r + 20:
                d = p.edge_dist(x, y)
                lx, ly = p.closest_point(x, y)
                if d < radius + 16 and w.los(x, y, lx, ly):
                    if p.kind == 'barrel' and p.hp < 1e8:
                        p.hp = 0.01
                        self.zones.append([p.x, p.y, 0, 0.12 + random.random() * 0.15, src, 'fuse', p])
                    else:
                        self.hurt_prop(p, dmg * max(0.0, 1 - d / (radius + 40)) * 1.5, src, cause=cause)
        for a in list(self.players) + self.active:
            if a.dead or (a is src and not srcp):
                continue
            if src is not None and not srcp and not a.is_player and a.faction == src.faction:
                continue
            dc = math.hypot(a.x - x, a.y - y)
            d = max(0.0, dc - a.r)
            if d < radius:
                lx = a.x - (a.x - x) / (dc or 1) * a.r * 0.8
                ly = a.y - (a.y - y) / (dc or 1) * a.r * 0.8
                if not w.los(x, y, lx, ly):
                    continue
                f = 1 - 0.6 * d / radius
                ffk = 1.0 if (not a.is_player or (srcp and a is not src)) else 0.45      # brother: 25% in hurt(); own blast: 45%
                self.hurt(a, dmg * f * ffk, dtype, src, (a.x - x) / (dc or 1) * 420, (a.y - y) / (dc or 1) * 420, cause=cause, ambush=ambush, direct=direct)

    def emp(self, x, y, src):
        """EMP-Granate: Roboter/Geschuetze/Kameras lahm, Generatoren echt
        beschaedigt und voruebergehend aus.

        Vorher versprach der Destroy-Weg EMP, der Generator blieb aber
        voellig unberuehrt. Ein Generator ist nach EMP noch nicht
        zerstoert: 65 Schaden an 130 Huelle plus 20 s aus; erst der
        zweite Treffer (oder andere Gewalt) loest den Auftrag. Laengere
        vorhandene Auszeiten werden nie verkuerzt.
        """
        self.sfx('emp', x, y, 1.0)
        self.ring(x, y, EMP_RADIUS, (140, 200, 255))
        self.light_flash(x, y, EMP_RADIUS * 2, (140, 200, 255), 0.3, 2.0)
        self.reveal_light(x, y, EMP_RADIUS * D.BAL['dyn_emp_r_mult'],
                          D.BAL['dyn_emp_strength'], D.BAL['dyn_emp_s'])
        hit = {'robots': 0, 'props': 0, 'generators': 0,
               'destroyed': 0, 'doors': 0}
        for n in list(getattr(self, 'active', ()) or ()):
            if (not n.dead and n.body == 'robot' and
                    math.hypot(n.x - x, n.y - y) - n.r < EMP_RADIUS):
                n.stun = max(_finite(getattr(n, 'stun', 0.0)),
                             1.5 if n.boss else 5.0)
                hit['robots'] += 1
                self.hurt(n, 30, 'shock', src, cause='hack')
        generators = []
        for p in list(getattr(self, 'props', ()) or ()):
            if p.dead or p.edge_dist(x, y) >= EMP_PROP_RADIUS:
                continue
            if p.kind in ('turret', 'camera', 'streetlamp',
                          'neon_sign'):
                p.disabled = max(_finite(getattr(p, 'disabled', 0.0)),
                                 EMP_DISABLE_SECONDS)
                hit['props'] += 1
            elif p.kind == 'generator':
                generators.append(p)
        for p in generators:
            if p.dead:      # Kettenexplosion kann ihn schon erledigt haben
                continue
            p.disabled = max(_finite(getattr(p, 'disabled', 0.0)),
                             EMP_DISABLE_SECONDS)
            hit['generators'] += 1
            self.hurt_prop(p, EMP_GENERATOR_DAMAGE, src, cause='hack')
            if p.dead:
                hit['destroyed'] += 1
        hit['doors'] = self.unlock_doors(x, y, 190)
        if hit['generators']:
            if hit['destroyed']:
                text = 'EMP: %d Generator%s zerstört' % (
                    hit['destroyed'], '' if hit['destroyed'] == 1 else 'en')
            else:
                text = 'EMP: Generator %d Schaden · %d s aus' % (
                    EMP_GENERATOR_DAMAGE, int(EMP_DISABLE_SECONDS))
            self.float_text(x, y - 54, text, (140, 220, 255), 14)
        return hit

    def unlock_doors(self, x, y, radius):
        w = self.world
        n = 0
        tr = int(radius // T) + 1
        cx, cy = int(x // T), int(y // T)
        for ty in range(cy - tr, cy + tr + 1):
            for tx in range(cx - tr, cx + tr + 1):
                if w.tile(tx, ty) == C.T_DOOR_LOCKED and rect_dist(x, y, (tx * T, ty * T, T, T)) < radius:
                    w.set_tile(tx, ty, C.T_DOOR)
                    n += 1
        return n

    def charge_step(self, p, dt):
        a = p.ang
        sp = D.BAL['charge_speed']
        nx, ny = p.x + math.cos(a) * 30, p.y + math.sin(a) * 30
        tx, ty = int(nx // T), int(ny // T)
        t = self.world.tile(tx, ty)
        if t in (C.T_WALL, C.T_WINDOW, C.T_DOOR, C.T_DOOR_LOCKED):
            self.world.damage_tile(tx, ty, 999)
            self.shake(6)
        pr = self.prop_at.get((tx, ty))
        if pr and not pr.dead:
            self.hurt_prop(pr, 200, p, cause='gewalt')
        p.x, p.y, hx, hy = self.world.move(p.x, p.y, math.cos(a) * sp * dt, math.sin(a) * sp * dt, p.r * 0.8)
        p.vx, p.vy = math.cos(a) * 200, math.sin(a) * 200
        self.puff(p.x, p.y - 10, (255, 170, 80), 2, glow=True)
        for n in self.active:
            if not n.dead and n.faction != 'ally' and math.hypot(n.x - p.x, n.y - p.y) < 34 + n.r and n.flash <= 0:
                self.hurt(n, D.BAL['charge_damage'], 'blunt', p, math.cos(a) * 700, math.sin(a) * 700, melee=True, cause='gewalt')

    def boss_crush(self, b):
        w = self.world
        r = b.r
        for ty in range(int((b.y - r) // T), int((b.y + r) // T) + 1):
            for tx in range(int((b.x - r) // T), int((b.x + r) // T) + 1):
                t = w.tile(tx, ty)
                if t in (C.T_WALL, C.T_WINDOW, C.T_DOOR, C.T_DOOR_LOCKED):
                    w.damage_tile(tx, ty, 999)
                pr = self.prop_at.get((tx, ty))
                if pr and not pr.dead:
                    self.hurt_prop(pr, 999, b)
        # bosses fly over props collision-wise but must not get stuck in steel
        if not w.box_free(b.x, b.y, r * 0.7, True):
            b.x, b.y = w.free_spot_near(b.x, b.y, r * 0.7)

    def boss_intro(self, b):
        self.sfx('boss_roar', None, None, 1.0)
        self.shake(8)
        self.toast('%s erwacht!' % b.name, (255, 90, 90))

    def boss_summon(self, b, n):
        self.sfx('alarm', None, None, 0.6)
        self.toast('%s ruft Verstärkung!' % b.name, (255, 160, 90))
        for i in range(n + (1 if self.n_players > 1 else 0)):
            x = y = None
            for _try in range(10):          # calm pass: adds arrive away from the brothers and need a moment to boot up
                a = random.random() * TAU
                rr = 170 + 12 * _try
                x, y = self.world.free_spot_near(b.x + math.cos(a) * rr, b.y + math.sin(a) * rr, 10)
                if all(math.hypot(p.x - x, p.y - y) > 260 for p in self.players):
                    break
            q = NPC(self, {'kind': 'elfbot' if (b.kind == 'nikolaus' or i % 2) else 'thug', 'x': x / T, 'y': y / T, 'behavior': 'wander'})
            q.alerted = q.provoked = True
            q.faction = b.faction           # adds fight for their boss, not against him (thugs are 'gang' by default)
            q.stun = 1.6 + 0.3 * i
            q.summoned = True
            self.npcs.append(q)
            self.ring(x, y, 44, (255, 90, 90))

    def boss_dead(self, b):
        self.shake(16)
        self.flash(1.0)
        for i in range(6):
            a = random.random() * TAU
            self.zones.append([b.x + math.cos(a) * 60, b.y + math.sin(a) * 60, 0, 0.2 + i * 0.22, None, 'boom', None])
        self.drop_credits(b.x, b.y, 150)
        self.add_pickup('mod', b.x - 30, b.y + 20)
        self.add_pickup('mod', b.x + 30, b.y + 20)
        self.add_pickup(self.random_weapon(3), b.x, b.y + 40)
        cmax = getattr(self,'chips_max',getattr(D, 'CHIPS_MAX', 2))
        if self.continues < cmax:           # B6: a boss repairs ONE used chip - never more than the two of a run
            self.continues += 1
            self.toast('%s ist Schrott! Ein Klon-Chip ist repariert (%d/%d).' % (b.name, self.continues, cmax), (255, 220, 90))
        else:
            self.toast('%s ist Schrott!' % b.name, (255, 220, 90))
        for n in self.npcs:
            if not n.dead and n.kind == 'elfbot' and n.provoked:
                n.stun = 99

    def buy_chip(self, price):
        """B6: the one clone chip a run can buy back (street doc). True = bought; False = nothing happened (a float text says why)."""
        cmax = getattr(self,'chips_max',getattr(D, 'CHIPS_MAX', 2))
        p = next((q for q in self.players if not q.downed), self.players[0])
        why = None
        if getattr(self, 'chip_bought', False):
            why = 'Nur ein Chip pro Lauf'
        elif self.continues >= cmax:
            why = 'Chips sind voll (%d)' % cmax
        elif self.credits < price:
            why = 'Zu teuer! (%d Cr)' % price
        if why:
            self.sfx('deny', p.x, p.y)
            self.float_text(p.x, p.y - 60, why, (255, 150, 120))
            return False
        self.credits -= price
        self.continues += 1
        self.chip_bought = True
        self.sfx('buy', p.x, p.y)
        self.toast('Klon-Chip gekauft (%d/%d) - mehr gibt es in diesem Lauf nicht.' % (self.continues, cmax), (255, 220, 120))
        return True

    def can_buy_chip(self):
        return (not getattr(self, 'chip_bought', False)) and self.continues < getattr(self,'chips_max',getattr(D, 'CHIPS_MAX', 2))

    def setback(self):
        """B6: both brothers down, no chip left - the run is thrown back ONE floor (new layout, 60 % health, half the credits).
        Returns True if it happened; False = no setback left (or floor 1): game over."""
        if getattr(self, 'setbacks', 0) >= getattr(D, 'SETBACKS_MAX', 2) or self.floor <= 1:
            return False
        self.setbacks = getattr(self, 'setbacks', 0) + 1
        target = self.floor - 1
        lost = self.credits - self.credits // 2
        self.credits //= 2
        self.seed += 100003 * self.setbacks         # the floor comes back with a new layout
        if not hasattr(self, 'no_offer'):
            self.no_offer = set()
        self.no_offer.add(target)
        self.load_floor(target)                     # resets boss, missions, alarm ...; telemetry wraps it and logs the new floor
        for p in self.players:
            p.downed = False
            p.revive = 0
            p.hp = p.maxhp * 0.6
            p.shield = 0.0
            p.invuln = 3.0
            p.acd = 0.0
        left = getattr(D, 'SETBACKS_MAX', 2) - self.setbacks
        self.flash(1.0)
        self.sfx('revive', None, None, 0.8)
        self.toast('Zurückgeworfen auf Ebene %d' % target, (255, 120, 120))
        self.toast('Kein Klon-Chip mehr: %d Credits verloren. %s' % (
            lost, ('Das geht noch %d mal gut.' % left) if left else 'Beim nächsten Mal ist Schluss.'), (255, 200, 150))
        return True

    def psycho_seen(self, n):
        if not self.psycho_announced:
            self.psycho_announced = True
            self.toast('WARNUNG: CYBERPSYCHO in der Nähe!', (255, 60, 60))
            self.sfx('alarm', None, None, 0.7)
            self.flash(0.3, (1, 0.1, 0.1))

    # ------------------------------------------------------------------ Netzlaeufer-Quickhacks
    def quickhack_candidates(self, p, mode):
        """Alle gueltigen Einzelziele in Blickrichtung, bestes zuerst.

        Kein Flaechen-Hack: Sichtlinie und Zielkegel entscheiden, Missionsziele
        bekommen nur einen kleinen Vorrang bei fast gleicher Ausrichtung.
        Rueckgabe: (score, ram_kosten, art, objekt, x, y, label).
        """
        HR = 420.0
        labels = {'door': 'Verriegelte Tür', 'camera': 'Kamera', 'turret': 'Geschütz',
                  'safe': 'Safe', 'atm': 'Geldautomat', 'vending': 'Automat',
                  'generator': 'Generator', 'mainframe': 'Mainframe',
                  'terminal': 'Terminal', 'server': 'Server'}
        base_cost = {'door': 2, 'camera': 2, 'vending': 1, 'atm': 2, 'safe': 3,
                     'terminal': 3, 'server': 3, 'turret': 3, 'generator': 4,
                     'mainframe': 5}
        def aim(x, y, mission=False, radius=0.0):
            d = math.hypot(x - p.x, y - p.y)
            edge = max(0.0, d - radius)
            if edge > HR:
                return None
            ang = abs((math.atan2(y - p.y, x - p.x) - p.ang + math.pi) % (2 * math.pi) - math.pi)
            body_ang = math.asin(min(1.0, radius / max(d, 1.0))) if radius else 0.0
            if edge > 70 and ang > 0.9 + body_ang:
                return None
            return max(0.0, ang - body_ang) * 2.2 + edge / HR - (0.12 if mission else 0.0)
        def cost(kind, obj=None):
            c = base_cost.get(kind, 3)
            if kind == 'npc':
                c = 6 if getattr(obj, 'boss', False) else 5 if getattr(obj, 'faction', '') == 'psycho' else 4 if getattr(obj, 'body', '') == 'armor' else 3
                if mode in (0, 3):
                    c += 1
            elif mode == 0 and kind in ('turret', 'mainframe'):
                c += 1
            elif mode == 3 and kind in ('generator', 'mainframe'):
                c += 1
            return min(7, c)
        cands = []
        w_ = self.world
        tr = int(HR // T) + 1
        cx_, cy_ = int(p.x // T), int(p.y // T)
        for ty in range(cy_ - tr, cy_ + tr + 1):
            for tx in range(cx_ - tr, cx_ + tr + 1):
                if w_.tile(tx, ty) != C.T_DOOR_LOCKED:
                    continue
                x, y = tx * T + T / 2, ty * T + T / 2
                sc = aim(x, y, radius=T * 0.5)
                if sc is None:
                    continue
                # Sicht bis kurz vor die Tuer pruefen: die Tuer selbst ist opak.
                d = math.hypot(x - p.x, y - p.y) or 1.0
                lx, ly = x - (x - p.x) / d * T * 0.65, y - (y - p.y) / d * T * 0.65
                if w_.los(p.x, p.y, lx, ly):
                    cands.append((sc, cost('door'), 'door', (tx, ty), x, y, labels['door']))
        mission_tags = {m.get('tag') for m in getattr(self, 'missions', []) if not m.get('done')}
        for pr in self.props:
            if pr.dead or pr.kind not in base_cost:
                continue
            if pr.kind in ('safe', 'atm', 'vending', 'mainframe', 'server') and pr.used:
                continue
            if getattr(pr, 'ev_use', None) == 'slot':
                continue   # Gluecksautomat: kein Verkaufsautomat-Quickhack
            if pr.kind == 'turret' and pr.ally:
                continue
            if pr.kind == 'camera' and pr.disabled >= 900:
                continue
            sc = aim(pr.x, pr.y, pr.tag in mission_tags, getattr(pr, 'r', 16))
            lx, ly = pr.closest_point(p.x, p.y) if hasattr(pr, 'closest_point') else (pr.x, pr.y)
            if sc is not None and w_.los(p.x, p.y, lx, ly):
                cands.append((sc, cost(pr.kind, pr), pr.kind, pr, pr.x, pr.y, labels[pr.kind]))
        for n in self.active:
            if (n.dead or n.faction in ('ally', 'civil') or n.kind in ('hostage', 'reindeer')
                    or getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES):
                continue
            if n.faction not in ('corp', 'law', 'gang', 'psycho') and not n.boss:
                continue
            sc = aim(n.x, n.y, n.tag in mission_tags, getattr(n, 'r', 14))
            if sc is not None and w_.los(p.x, p.y, n.x, n.y):
                cands.append((sc, cost('npc', n), 'npc', n, n.x, n.y, getattr(n, 'name', 'Gegner')))
        cands.sort(key=lambda c: c[0])
        return cands

    def quickhack_counter(self, p):
        """A corp/law operator close enough to answer with a counterhack."""
        return any((not n.dead) and n.kind in ('scientist', 'guard') and n.faction in ('corp', 'law')
                   and math.hypot(n.x - p.x, n.y - p.y) < 520 for n in getattr(self, 'active', ()))

    def quickhack_preview(self, p):
        """The exact target F would hit now, with price and consequence.

        Same candidate list as quickhack(), cached only for the current
        frame signature so world bracket and HUD cannot disagree.  The
        preview itself spends nothing and changes no target."""
        if getattr(p, 'cls', '') != 'hacker':
            return None
        mode = int(getattr(p, 'quickhack_i', 0)) % len(D.QUICKHACKS)
        qname = D.QUICKHACKS[mode][1]
        try:
            ram = float(getattr(p, 'ram', 10.0))
        except Exception:
            ram = 0.0
        if not math.isfinite(ram):
            ram = 0.0
        ram = max(0.0, min(10.0, ram))
        ready_s, _frac = ability_seconds(p)
        base = {'mode': mode, 'qname': qname, 'ram': ram, 'ready': ready_s <= 0,
                'ready_s': ready_s, 'kind': None, 'label': None, 'cost': None,
                'missing': 0.0, 'affordable': False, 'effect': None,
                'alarm': False, 'loud': False, 'counter': False,
                'trace_add': 0.0, 'x': None, 'y': None, 'radius': 0.0,
                'dist_m': None, 'state': 'downed' if getattr(p, 'downed', False) else 'no_target'}
        if base['state'] == 'downed':
            return base
        sig = (id(p), getattr(self, 'total_time', 0.0), getattr(self, 'floor', 0), mode,
               round(float(getattr(p, 'x', 0.0)), 1), round(float(getattr(p, 'y', 0.0)), 1),
               round(float(getattr(p, 'ang', 0.0)), 3), round(ram, 2), base['ready'])
        cache = getattr(self, '_qh_preview_cache', None)
        if cache is None:
            cache = self._qh_preview_cache = {}
        if sig in cache:
            return cache[sig]
        try:
            cands = self.quickhack_candidates(p, mode)
        except Exception:
            cands = []
        if cands:
            _sc, cost, kind, obj, x, y, label = cands[0]
            effect, alarm, loud = quickhack_effect(kind, obj, mode, getattr(self, 'floor', 1))
            counter = self.quickhack_counter(p)
            radius = float(getattr(obj, 'r', 24.0 if kind == 'door' else 16.0) or 16.0)
            base.update(kind=kind, label=label, cost=int(cost),
                        missing=max(0.0, float(cost) - ram), affordable=ram >= cost,
                        effect=effect, alarm=alarm, loud=loud, counter=counter,
                        trace_add=quickhack_trace_add(cost, mode, counter),
                        x=float(x), y=float(y), radius=radius,
                        dist_m=max(1, int(round(math.hypot(x - p.x, y - p.y) / T))))
            base['state'] = 'unaffordable' if not base['affordable'] else \
                'cooldown' if not base['ready'] else 'ready'
        if len(cache) > 8:
            cache.clear()
        cache[sig] = base
        return base

    def quickhack(self, p):
        """F beim Netzlaeufer: genau ein Ziel, RAM-Kosten, Trace, Gegenhack."""
        if getattr(self, '_qh_preview_cache', None):
            self._qh_preview_cache.clear()
        mode = int(getattr(p, 'quickhack_i', 0)) % len(D.QUICKHACKS)
        qkey, qname = D.QUICKHACKS[mode][0], D.QUICKHACKS[mode][1]
        ram = max(0.0, min(10.0, float(getattr(p, 'ram', 10.0))))
        p.ram = ram
        hcol = (220, 90, 255)
        cands = self.quickhack_candidates(p, mode)
        if not cands:
            self.float_text(p.x, p.y - 60, 'SCAN: kein Ziel in Blickrichtung (X = %s) · keine Abklingzeit' % qname, hcol, 15)
            return False
        _sc, cost, kind, obj, x, y, label = cands[0]
        if cost > ram:
            self.float_text(p.x, p.y - 60, '%s: %s braucht %d RAM (%s/10) · keine Abklingzeit' % (qname, label, cost, format_ram(ram)), (255, 190, 120), 15)
            return False
        counter = self.quickhack_counter(p)
        p.ram = ram - cost
        self.sfx('hack_done', p.x, p.y)
        self.ring(x, y - 18, 54, hcol)
        self.beams.append([p.x, p.y - 24, x, y - 20, hcol, 0.5, 0.5, 3, True])
        self.puff(x, y - 20, hcol, 9, glow=True, speed=140)
        effect = ''
        if kind == 'door':
            self.world.set_tile(obj[0], obj[1], C.T_DOOR)
            effect = 'entriegelt'
            if mode == 2:
                self.noise(x, y, 260, p)
                effect = 'Schloss geschmolzen'
        elif kind == 'npc':
            n = obj
            if mode == 0 and n.body == 'robot' and not n.boss and n.faction != 'psycho':
                n.faction = 'ally'; n.follow = p; n.target = None; n.state = 'calm'
                n.provoked = n.alerted = False; n.stun = max(n.stun, 0.6)
                if not n.name.startswith('Gehackt: '):
                    n.name = 'Gehackt: ' + n.st['name']
                n.ally_life = D.BAL['hack_life']
                # Uebernahme ist die entscheidende Ursache, wenn das
                # Ziel spaeter durchbrennt: Missionsweg = Hack, nicht
                # ehrlich-falsch 'laut' ohne Beitrag.
                record_mission_damage(n, 'hack', max(0.0, _finite(n.hp))
                                      + max(0.0, _finite(getattr(n, 'shield', 0.0))))
                effect = 'übernommen (%d s, brennt dann durch)' % int(D.BAL['hack_life'])
            elif mode == 0:
                n.stun = max(n.stun, 1.2 if not n.boss else 0.8)
                n.atk_cd = max(getattr(n, 'atk_cd', 0), 4.0)
                n.target = None; n.state = 'search'; n.search_t = max(getattr(n, 'search_t', 0), 3.0)
                effect = 'Implantat/Waffe blockiert'
            elif mode == 1:
                n.stun = max(n.stun, 1.5 if n.boss else 3.0)
                n.atk_cd = max(getattr(n, 'atk_cd', 0), 2.0)
                self.hurt(n, 25, 'shock', p, cause='hack')
                effect = 'kurzgeschlossen'
            elif mode == 2:
                n.burn = max(_status_secs(getattr(n, 'burn', 0)), D.BAL['burn_s_overheat']); n.burn_src = p
                n._burn_approach = 'hack'
                n.stun = max(n.stun, 0.8 if not n.boss else 0.5)
                self.hurt(n, 15, 'fire', p, cause='hack')
                effect = 'überhitzt'
            else:
                n.stun = max(n.stun, 2.0 if n.boss else 5.0)
                n.target = None; n.state = 'search'; n.search_t = max(getattr(n, 'search_t', 0), 4.0)
                effect = 'Systemreset'
        elif kind == 'turret':
            if mode == 0:
                obj.ally = True; obj.ally_t = D.BAL['ally_turret_life']; obj.disabled = 0
                effect = 'übernommen (%d s, dann %d s aus)' % (
                    int(D.BAL['ally_turret_life']), int(D.BAL['ally_turret_rest']))
            elif mode == 1:
                obj.disabled = max(obj.disabled, 30); effect = '30 s lahmgelegt'
            elif mode == 2:
                self.hurt_prop(obj, 70, p, cause='hack'); effect = 'überhitzt'
            else:
                obj.disabled = max(obj.disabled, 60); effect = '60 s zurückgesetzt'
        elif kind == 'camera':
            if mode == 0:
                obj.disabled = 999; effect = 'übernommen/aus'
            elif mode == 1:
                obj.disabled = max(obj.disabled, 30); effect = '30 s blind'
            elif mode == 2:
                self.hurt_prop(obj, 12, p, cause='hack'); effect = 'durchgebrannt'
            else:
                obj.disabled = max(obj.disabled, 60); effect = '60 s aus'
        elif kind == 'safe':
            self.open_safe(obj, p)
            effect = 'leise geöffnet' if mode in (0, 3) else 'geöffnet'
            if mode in (1, 2):
                self.alarm_on(obj.x, obj.y, 'Safe-Quickhack löst Alarm aus!')
        elif kind == 'mainframe':
            if mode in (0, 3):
                obj.used = True
                for m in self.missions:
                    if m['tag'] == obj.tag and not m['done']:
                        self.complete(m, 'hack')
                self.alarm_on(obj.x, obj.y, 'Hack entdeckt - Sicherheitskräfte unterwegs!')
                effect = 'Daten abgezogen'
            else:
                secs = 30 if mode == 1 else 60
                for pr in self.props:
                    if pr.kind in ('camera', 'turret') and not pr.dead and math.hypot(pr.x - obj.x, pr.y - obj.y) < 650:
                        pr.disabled = max(pr.disabled, secs)
                effect = 'Sicherheit %d s gestört, Daten noch drin' % secs
                if mode == 2:
                    self.alarm_on(obj.x, obj.y, 'Mainframe-Überhitzung löst Alarm aus!')
        elif kind == 'generator':
            if mode == 0:
                obj.disabled = max(_finite(getattr(obj, 'disabled', 0.0)),
                                   GENERATOR_DIVERT_SECONDS)
                if getattr(obj, 'hack_looted', False):
                    effect = '%d s aus, Strom schon umgeleitet (0 Cr)' % \
                        int(math.ceil(obj.disabled))
                else:
                    obj.hack_looted = True
                    credits = generator_divert_credits(self.floor)
                    self.drop_credits(obj.x, obj.y + 30, credits)
                    effect = '%d s aus, %d Cr umgeleitet (nur einmal)' % (
                        int(math.ceil(obj.disabled)), credits)
            else:
                dmg = GENERATOR_QUICKHACK_DAMAGE[mode]
                self.hurt_prop(obj, dmg, p, cause='hack')
                effect = {1: 'Kurzschluss-Schaden',
                          2: 'schwer überhitzt',
                          3: 'Reset-Schaden'}[mode]
                if getattr(obj, 'dead', False):
                    effect += ', Generator zerstört'
        elif kind in ('terminal', 'server'):
            if mode in (0, 3):
                if not getattr(obj, 'hack_looted', False):
                    obj.hack_looted = True
                    self.drop_credits(obj.x, obj.y + 30, random.randint(*TERMINAL_QUICKHACK_CREDITS))
                for pr in self.props:
                    if pr.kind in ('camera', 'turret') and not pr.dead and math.hypot(pr.x - obj.x, pr.y - obj.y) < 600:
                        pr.disabled = max(pr.disabled, 30)
                effect = 'Daten/Sicherheit übernommen'
            elif mode == 1:
                obj.disabled = max(obj.disabled, 45); effect = '45 s lahmgelegt'
            else:
                self.hurt_prop(obj, 55, p, cause='hack'); effect = 'überhitzt'
                self.alarm_on(obj.x, obj.y, 'Überhitzung löst Alarm aus!')
            if kind == 'server' and mode in (0, 3):
                obj.used = True
        elif kind == 'atm':
            obj.used = True; obj.hack_looted = True
            self.drop_credits(obj.x, obj.y + 26, atm_quickhack_credits(self.floor))
            effect = 'Credits abgezogen, Automat leer'
            if mode in (1, 2):
                self.alarm_on(obj.x, obj.y, 'Geldautomat-Quickhack löst Alarm aus!')
        elif kind == 'vending':
            obj.used = True; obj.hack_looted = True
            self.add_pickup(random.choice(VENDING_POOL), obj.x, obj.y + 30, sure=True)
            effect = 'Ware ausgeworfen, Automat leer'
            if mode == 2:
                self.noise(x, y, 220, p)
        trace = quickhack_trace_add(cost, mode, counter)
        ev = getattr(self, 'events', None)
        if ev is not None:
            ev.trace = min(100.0, float(getattr(ev, 'trace', 0)) + trace)
        self.float_text(p.x, p.y - 60, '%s: %s %s · RAM %s/10 · Trace +%s%s' % (
            qname, label, effect, format_ram(p.ram),
            ('%.1f' % trace).replace('.', ',').removesuffix(',0'),
            ' · GEGENHACK!' if counter else ''), hcol, 15)
        return True

    # ------------------------------------------------------------------ abilities + items
    def use_ability(self, p):
        """True = Faehigkeit wirkte und Abklingzeit laeuft.

        ability_preview ist die einzige Rechnung fuer HUD und Verbrauch:
        Nanowolke ohne Heilung, Tarnfeld-Auffrischen um Bruchteile und
        Fernhack ohne Ziel/RAM verbrauchen keine Abklingzeit mehr.
        """
        prev = ability_preview(self, p)
        ab = prev['ability']
        if not prev['usable']:
            self.sfx('deny', p.x, p.y, 0.4)
            self.float_text(p.x, p.y - 62, prev['detail'], (255, 190, 110), 14)
            return False
        p.acd = p.cdef['cd']
        a = p.ang
        if not getattr(p, 'ab_hint', True):         # B7: the first use explains what the ability is for
            p.ab_hint = True
            hint = getattr(D, 'ABILITY_HINT', {}).get(p.cls)
            if hint:
                self.toast('%s - %s' % (p.name, hint), (160, 255, 190))
        if ab == 'dash':
            self.sfx('ability_dash', p.x, p.y)
            x0, y0 = p.x, p.y
            bosses = [n for n in self.active if n.boss and not n.dead]
            for _ in range(ABILITY_DASH_STEPS):
                nx, ny = p.x + math.cos(a) * ABILITY_DASH_STEP, p.y + math.sin(a) * ABILITY_DASH_STEP
                hitb = next((n for n in bosses if math.hypot(n.x - nx, n.y - ny) < n.r + p.r), None)
                if hitb is not None:                # B5: no free pass through a boss - the courier bounces off and he answers
                    hitb.b_punish = True
                    p.knock(-math.cos(a) * 260, -math.sin(a) * 260)
                    self.float_text(p.x, p.y - 62, 'ABGEPRALLT!', (255, 170, 110), 15)
                    self.ring(nx, ny, 40, (255, 170, 110))
                    break
                if self.world.box_free(nx, ny, p.r * 0.8):
                    p.x, p.y = nx, ny
                else:
                    break
            p.invuln = max(p.invuln, ABILITY_DASH_INVULN)
            self.beams.append([x0, y0 - 20, p.x, p.y - 20, (90, 240, 255), 0.3, 0.3, 6])
            self.beams.append([x0, y0 - 8, p.x, p.y - 8, p.color, 0.22, 0.22, 3])
            self.puff((x0+p.x)/2,(y0+p.y)/2-14,(140,235,255),8,glow=True,speed=90,life=0.35,size=3)
            self.shake(1.4, math.cos(a), math.sin(a)*0.6); self.light_flash(p.x,p.y-14,150,(90,240,255),0.16,1.0)
            for n in self.active:
                if n.dead or n.faction == 'ally':
                    continue
                # distance to dash segment
                px, py = n.x - x0, n.y - y0
                t = max(0, min(1, (px * (p.x - x0) + py * (p.y - y0)) / (((p.x - x0) ** 2 + (p.y - y0) ** 2) or 1)))
                if math.hypot(x0 + (p.x - x0) * t - n.x, y0 + (p.y - y0) * t - n.y) < 34 and not (getattr(n, 'st', {}) or {}).get('flee'):
                    self.hurt(n, ABILITY_DASH_DAMAGE, 'shock', p, cause='laut')
        elif ab == 'hack':
            if not self.quickhack(p):
                p.acd = 0.0
                return False
        elif ab == 'charge':
            self.sfx('ability_charge', p.x, p.y)
            p.charge_t = ABILITY_CHARGE_SECONDS
            p.invuln = max(p.invuln, ABILITY_CHARGE_INVULN)
            self.noise(p.x, p.y, 350, p)
        elif ab == 'heal':
            self.sfx('ability_heal', p.x, p.y)
            self.ring(p.x, p.y, ABILITY_HEAL_RADIUS, (90, 255, 170))
            for o in self.players:
                if math.hypot(o.x - p.x, o.y - p.y) < ABILITY_HEAL_RADIUS:
                    hv = float(D.BAL['heal_ability'])
                    if o.downed:
                        self.do_revive(o, ABILITY_HEAL_REVIVE_FRAC)
                        txt = 'steht mit %d%% auf' % round(
                            ABILITY_HEAL_REVIVE_FRAC * 100)
                    else:
                        gain = max(0.0, min(hv, o.maxhp - o.hp))
                        was_burn = _finite(getattr(o, 'burn', 0)) > 0
                        o.hp += gain
                        o.burn = 0
                        if gain <= 0 and not was_burn:
                            continue
                        txt = ('+%s LP' % _item_num(gain) if gain > 0
                               else 'Brand aus')
                        if gain > 0 and was_burn:
                            txt += ' · Brand aus'
                    self.puff(o.x, o.y - 20, (90, 255, 170), 14, glow=True, up=True)
                    self.float_text(o.x, o.y - 56, txt, (90, 255, 170))
        elif ab == 'cloak':
            self.sfx('ability_cloak', p.x, p.y)
            p.cloak = prev['buff_after']
            p.cloak_max = max(_finite(getattr(p, 'cloak_max', 0)),
                              prev['buff_after'])
            p.ambush = True
            self.float_text(p.x, p.y - 62, 'GETARNT - nächster Treffer x3', (170, 150, 255), 14)
            self.ring(p.x, p.y, 70, (150, 130, 255))
            self.puff(p.x, p.y - 20, (120, 160, 255), 12, glow=True)
            for n in self.active:
                if n.target is p:
                    n.target = None
                    n.state = 'search'
                    n.search_t = 3.0
        elif ab == 'nade':
            self.sfx('ability_grenade', p.x, p.y)
            self.spawn_bullet(p, p.x, p.y - 22, a, 480, D.BAL['pyro_nade_damage'], 'explosive', 'player', (255, 200, 80), 0.85, 6, 'nade', 3)
        elif ab == 'gifts':
            self.sfx('ability_gift', p.x, p.y)
            self.sfx('jingle', None, None, 0.6)
            for i in range(D.BAL['santa_pack_count']):
                an = a + (i - 1) * 1.2 + math.pi
                x, y = self.world.free_spot_near(p.x + math.cos(an) * 50, p.y + math.sin(an) * 50, 8)
                self.add_pickup(random.choice(['medkit', 'ammo', 'cookie', 'gluehwein', 'shield']), x, y, sure=True)
            for i in range(D.BAL['santa_gift_count']):
                self.spawn_bullet(p, p.x, p.y - 22, a + (i - 2) * 0.3, 430, D.BAL['santa_gift_damage'], 'explosive', 'player', (255, 80, 80), 0.8, 7, 'gift', 1)
        return True

    def use_item(self, p, key):
        """Verbraucht nur bei echter Wirkung; True = Item wurde benutzt.

        item_preview ist die einzige Rechnung fuer HUD und Verbrauch:
        kein Lebkuchen bei vollem Leben, kein Buff-Auffrischen um
        Bruchteile, kein Verkuerzen eines laengeren Barkeeper-Buffs.
        Blockierte Items bleiben im Inventar und sagen, warum.
        """
        prev = item_preview(p, key)
        if not prev['usable']:
            self.sfx('deny', p.x, p.y, 0.4)
            if key == 'keycard':
                self.toast('Schlüsselkarte: an verschlossener Tür oder Safe Interagieren drücken.', (200, 220, 255))
            else:
                self.float_text(p.x, p.y - 56, prev['text'], (255, 190, 110), 14)
            return False
        if key in ('medkit', 'cookie', 'gluehwein'):
            p.hp = min(p.maxhp, p.hp + prev['heal'])
        if key == 'medkit':
            self.sfx('heal', p.x, p.y)
            self.float_text(p.x, p.y - 56, '+%s LP' % _item_num(prev['heal']),
                            (90, 255, 170))
        elif key == 'cookie':
            self.sfx('heal', p.x, p.y, 0.6)
            self.float_text(p.x, p.y - 56,
                            '+%s LP Mmmh.' % _item_num(prev['heal']),
                            (255, 200, 140))
        elif key == 'gluehwein':
            # Nie verkuerzen: Barkeeper-Buff (30 s) bleibt laenger als Item.
            p.buff_wine = prev['buff_after']
            p.buff_wine_max = max(_finite(getattr(p, 'buff_wine_max', 0)),
                                  prev['buff_after'])
            p.chill = p.freeze = 0
            self.sfx('powerup', p.x, p.y)
            self.float_text(p.x, p.y - 56, 'Prost! ' + prev['text'],
                            (255, 120, 120), 14)
        elif key == 'stim':
            p.buff_stim = prev['buff_after']
            p.buff_stim_max = max(_finite(getattr(p, 'buff_stim_max', 0)),
                                  prev['buff_after'])
            self.sfx('powerup', p.x, p.y)
            self.float_text(p.x, p.y - 56, prev['text'], (255, 220, 130), 14)
        elif key == 'shield':
            p.shield = _finite(getattr(p, 'shield', 0)) + prev['shield']
            self.float_text(p.x, p.y - 56,
                            '+%s Schild' % _item_num(prev['shield']),
                            (110, 170, 255))
            self.sfx('powerup', p.x, p.y)
        elif key in ('grenade', 'emp', 'molotov'):
            if hasattr(p, 'break_cloak'):
                p.break_cloak()   # Wurf ist ein Angriff, Tarnung endet
            col = {'grenade': (255, 200, 80), 'emp': (140, 200, 255),
                   'molotov': (255, 120, 40)}[key]
            self.spawn_bullet(p, p.x, p.y - 22, p.ang, 470, 70, 'explosive',
                              'player', col, 0.8, 6,
                              {'grenade': 'nade', 'emp': 'empnade',
                               'molotov': 'molotov'}[key], 3)
            self.sfx('melee_swing', p.x, p.y, 0.6)
        else:
            return False
        p.use_up(key)
        return True

    def do_revive(self, o, frac=0.4):
        o.downed = False
        o.hp = o.maxhp * frac
        o.invuln = 2.5
        o.revive = 0
        self.sfx('revive', o.x, o.y)
        self.puff(o.x, o.y - 20, (255, 255, 200), 16, glow=True, up=True)
        self.toast('%s steht wieder!' % o.name, (160, 255, 190))

    # ------------------------------------------------------------------ interaction
    def interact(self, p, inp, dt):
        w = self.world
        best = None     # (dist, kind, obj, label, hold)
        o = self.other(p)
        if getattr(p, 'hideout', None) is not None:
            _hp = p.hideout
            best = (0, 'hide_exit', _hp,
                    'Aus %s steigen' % HIDEOUT_NAME.get(_hp.kind,
                                                        'Versteck'),
                    D.BAL['hide_exit_hold'])
        elif getattr(p, 'drag', None):
            _dk, _do = p.drag
            # Koerper verstauen ehrlich: freies Versteck in
            # Reichweite gewinnt gegen Loslassen (weggehen und
            # E druecken laesst weiter einfach los).
            _stash = None
            for pr in getattr(self, 'props', ()) or ():
                if pr.kind not in HIDEOUT_KINDS or pr.dead \
                        or getattr(pr, 'hide_occupant', None) \
                        is not None \
                        or getattr(pr, 'stash', None) is not None:
                    continue
                _d = pr.edge_dist(p.x, p.y)
                if _d < 62 and (_stash is None or _d < _stash[0]):
                    _stash = (_d, pr)
            if _stash is not None:
                best = (_stash[0], 'stash', _stash[1],
                        'Körper in %s verstauen'
                        % HIDEOUT_NAME.get(_stash[1].kind,
                                           'Versteck'),
                        D.BAL['stash_hold'])
            else:
                best = (0, 'drag_drop', _do, 'Körper loslassen', 0)
        elif o and o.downed and math.hypot(o.x - p.x, o.y - p.y) < 64:
            best = (0, 'revive', o, 'Bruder aufhelfen', revive_hold_seconds(p))
        if best is None:
            # Fesseln ehrlich: geduckt E fesselt/loest den naechsten
            # Bewusstlosen/Gefesselten, stehend E zieht. Geduckte
            # Schleich-Absicht gewinnt gegen Leichen-Ziehen.
            if getattr(p, 'sneaking', False):
                _bd = D.BAL['drag_range']
                for n in self.active:
                    if (n.dead or n.boss or n.psycho
                            or n.faction == 'ally'
                            or getattr(n, 'ev_prisoner', False)
                            or n.kind in ('reindeer', 'hostage',
                                          'drone')):
                        continue
                    if any(getattr(q, 'drag', None)
                           and q.drag[1] is n
                           for q in self.players):
                        continue
                    d = math.hypot(n.x - p.x, n.y - p.y)
                    if d >= _bd:
                        continue
                    if _status_secs(getattr(n, 'bound_t', 0.0)) > 0:
                        _iplan = self.interrogate_plan(p, n)
                        if _iplan is not None:
                            cand = (d, 'interrogate', n,
                                    'Roboter auslesen'
                                    if _iplan[2] else
                                    'Gefesselten verhören',
                                    _iplan[0])
                        else:
                            cand = (d, 'unbind', n, 'Fesseln lösen',
                                    D.BAL['bind_untie_hold'])
                    elif n.freeze > 0 and not (n.sleep > 0
                                               or n.stun > 0):
                        cand = (d, 'bind_blocked', n,
                                'Eingefroren - nicht fesselbar', -1)
                    else:
                        plan = self.bind_plan(p, n)
                        if plan is None:
                            continue
                        cand = (d, 'bind', n,
                                'Roboter klemmen'
                                if plan[2] else
                                'Ergebenen fesseln'
                                if _status_secs(getattr(
                                    n, 'surrender_t', 0.0)) > 0
                                else 'Bewusstlosen fesseln',
                                plan[0])
                    _bd = d
                    best = cand
            # Ergeben ehrlich: stehend E an isoliertem Bewaffneten
            # im Anschlag; eigene Leute in Sicht = ehrlicher
            # Blocker-Hinweis statt stillem Nichts.
            if best is None and not getattr(p, 'sneaking', False):
                _sd = D.BAL['surrender_range']
                for n in self.active:
                    d = math.hypot(n.x - p.x, n.y - p.y)
                    if d >= _sd:
                        continue
                    _splan = self.surrender_plan(p, n)
                    if _splan is not None:
                        cand = (d, 'surrender', n,
                                'Hände hoch! (Ergeben erzwingen)',
                                _splan[0])
                    elif self.surrender_blocked(p, n):
                        cand = (d, 'surrender_blocked', n,
                                'Er gibt nicht auf - eigene Leute '
                                'in Sicht', -1)
                    else:
                        continue
                    _sd = d
                    best = cand
            # Koerper ziehen: naechste Leiche / naechster Bewusstloser
            # in drag_range, vor Pickups/Props (Schleich-Absicht).
            _bd = D.BAL['drag_range'] if best is None else -1.0
            for b in getattr(self, 'bodies', ()) or ():
                if any(getattr(q, 'drag', None) and q.drag[1] is b
                       for q in self.players):
                    continue
                d = math.hypot(b['x'] - p.x, b['y'] - p.y)
                if d < _bd:
                    _bd = d
                    best = (d, 'drag', b,
                            'Wrack ziehen' if b.get('robot')
                            else 'Leiche ziehen', 0)
            for n in self.active:
                if (n.dead or n.boss or n.psycho or n.faction == 'ally'
                        or getattr(n, 'ev_prisoner', False)
                        or n.kind in ('reindeer', 'hostage', 'drone')
                        or not (n.sleep > 0 or n.stun > 0
                                or n.freeze > 0
                                or _status_secs(getattr(
                                    n, 'bound_t', 0.0)) > 0)):
                    continue
                if any(getattr(q, 'drag', None) and q.drag[1] is n
                       for q in self.players):
                    continue
                d = math.hypot(n.x - p.x, n.y - p.y)
                if d < _bd:
                    _bd = d
                    best = (d, 'drag', n,
                            'Gefesselten ziehen'
                            if _status_secs(getattr(
                                n, 'bound_t', 0.0)) > 0
                            else 'Bewusstlosen ziehen', 0)
        if best is None:
            bd = 46
            for pk in self.pickups:
                if pk['kind'] in ('credits', 'ammo') and not pk['price']:
                    continue
                d = math.hypot(pk['x'] - p.x, pk['y'] - p.y)
                if d < bd:
                    bd = d
                    best = (d, 'pickup', pk, self.pickup_label(pk, p), 0)
            for pr in self.props:
                if pr.dead or abs(pr.x - p.x) > 90 + pr.r or abs(pr.y - p.y) > 90 + pr.r:
                    continue
                lab = None
                ev_ = getattr(self, 'events', None)     # E: gambling machine, donation box
                if ev_ is not None:
                    try:
                        lab = ev_.prop_label(pr, p)
                    except Exception as e:
                        print('events.prop_label failed:', e)
                if lab is None:
                    lab = self.prop_action(pr, p)
                if lab is None:
                    continue
                d = pr.edge_dist(p.x, p.y)
                _hide_lab = lab[2] if len(lab) > 2 else None
                if d < 62 and (best is None or d < best[0] + 6
                               and (best[1] != 'pickup'
                                    or (_hide_lab and getattr(
                                        p, 'sneaking', False)))):
                    best = (d, _hide_lab or 'prop', pr, lab[0], lab[1])
            for n in self.active:
                if n.dead or abs(n.x - p.x) > 60 or abs(n.y - p.y) > 60:
                    continue
                lab = None
                if n.kind == 'hostage' and n.faction != 'ally':
                    lab = 'Befreien'
                elif n.kind == 'hobo' and n.state == 'calm':
                    lab = ('Reden' if getattr(n, 'helped', False) else
                           'Lebkuchen schenken' if p.items.get('cookie')
                           else '10 Credits spenden')
                elif n.kind == 'reindeer' and n.faction != 'ally':
                    lab = ('Lebkuchen füttern: Rudi kämpft %d s, Pause %d s'
                           % (int(D.BAL['rudi_fight']), int(D.BAL['rudi_rest']))) \
                        if p.items.get('cookie') else 'Streicheln (mag Lebkuchen...)'
                elif n.kind in ('merchant', 'civilian') and n.state == 'calm':
                    lab = 'Reden'
                ev = getattr(self, 'events', None)      # area C: services, bribes, jobs
                if ev is not None and n.faction != 'ally':
                    try:
                        lab = ev.npc_label(n, p, lab)
                    except Exception as e:
                        print('events.npc_label failed:', e)
                if lab and (best is None or best[1] not in (
                        'pickup', 'revive', 'hide_enter',
                        'hide_occupied')):
                    best = (math.hypot(n.x - p.x, n.y - p.y), 'npc', n, lab, 0)
            if best is None:
                tx, ty = int(p.x // T), int(p.y // T)
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    _tile = w.tile(tx + dx, ty + dy)
                    cx, cy = (tx + dx) * T + T / 2, (ty + dy) * T + T / 2
                    if abs(cx - p.x) >= 52 or abs(cy - p.y) >= 52:
                        continue
                    if _tile == C.T_DOOR_LOCKED:
                        _dlab, _dhold, _dweg = door_lock_action(p)
                        p._door_weg = _dweg
                        best = (0, 'door', (tx + dx, ty + dy), _dlab, _dhold)
                        break
                    # Tueren ehrlich: geduckt oeffnet/schliesst E
                    # leise, statt dass die Tuer von selbst aufspringt.
                    if getattr(p, 'sneaking', False) and _tile == C.T_DOOR:
                        best = (0, 'door_open', (tx + dx, ty + dy),
                                'Tür leise öffnen',
                                D.BAL['door_sneak_hold'])
                        break
                    if getattr(p, 'sneaking', False) \
                            and _tile == C.T_DOOR_OPEN:
                        best = (0, 'door_close', (tx + dx, ty + dy),
                                'Tür leise schließen',
                                D.BAL['door_close_hold'])
                        break
                    # Fenster ehrlich: geduckt leise oeffnen und
                    # durchsteigen, offen geduckt zurueck, stehend
                    # schliessen. Versperrte andere Seite wird
                    # vorher gesagt, nicht erst nach dem Kanal.
                    _wkey = (tx + dx, ty + dy)
                    if _tile == C.T_WINDOW \
                            and getattr(p, 'sneaking', False):
                        if self.window_landing(p, *_wkey):
                            best = (0, 'window_climb', _wkey,
                                    'Fenster leise öffnen und '
                                    'durchsteigen',
                                    D.BAL['window_climb_hold'])
                        else:
                            best = (0, 'window_blocked', _wkey,
                                    'Fenster versperrt', -1)
                        break
                    if _wkey in getattr(self, 'open_windows', ()):
                        if getattr(p, 'sneaking', False):
                            if self.window_landing(p, *_wkey):
                                best = (0, 'window_through', _wkey,
                                        'Durchs Fenster steigen',
                                        D.BAL['window_through_hold'])
                            else:
                                best = (0, 'window_blocked', _wkey,
                                        'Fenster versperrt', -1)
                        else:
                            best = (0, 'window_close', _wkey,
                                    'Fenster schließen',
                                    D.BAL['window_close_hold'])
                        break
        if best is None:
            p.hold_t = 0
            p.hold_target = None
            p.hold_active = False
            # Verkleidung ehrlich: H-Hinweis mit Zeugen-Warnung,
            # wenn hier eine Uniform liegt und E nichts tut.
            if hasattr(self, 'disguise_hint'):
                _hint = self.disguise_hint(p)
                if _hint is not None:
                    p.prompt = _hint
            return
        _, kind, obj, label, hold = best
        ox, oy = (obj['x'], obj['y'] - 30) if kind == 'pickup' or isinstance(obj, dict) else (obj[0] * T + T / 2, obj[1] * T - 20) if kind in ('door', 'door_open', 'door_close', 'window_climb',
                              'window_through', 'window_close',
                              'window_blocked') \
            else (obj.x, obj.y - (70 if kind != 'prop' else min(100, obj.h) + 6))
        desc = interact_desc(self, p, kind, obj, label, hold)
        p.prompt = (label, ox, oy, 0.0, desc)
        key = (kind, obj if kind in ('door', 'door_open', 'door_close', 'window_climb',
                              'window_through', 'window_close',
                              'window_blocked')
               else id(obj))
        if getattr(p, 'hold_active', False) and p.hold_target != key:
            # Ziel gewechselt oder aus der Reichweite: der alte Kanal ist
            # ehrlich vorbei und laeuft nicht unsichtbar am alten Ziel weiter.
            p.hold_t = 0
            p.hold_target = None
            p.hold_active = False
        if hold < 0:
            p.hold_t = 0
            p.hold_target = None
            p.hold_active = False
            if inp.interact_p:
                self.sfx('door_locked', p.x, p.y, 0.6)
            return
        if hold > 0:
            toggle = _hold_toggle()
            if toggle and inp.interact_p:
                if getattr(p, 'hold_active', False) and p.hold_target == key:
                    p.hold_t = 0
                    p.hold_target = None
                    p.hold_active = False
                    self.sfx('ui_back', p.x, p.y, 0.35)
                    return
                p.hold_active = True
                p.hold_target = key
                p.hold_t = 0
            running = (getattr(p, 'hold_active', False) and p.hold_target == key) if toggle else bool(inp.interact)
            if running:
                if p.hold_target != key:
                    p.hold_target = key
                    p.hold_t = 0
                p.hold_t += dt
                p.prompt = (label, ox, oy, min(1.0, p.hold_t / hold),
                            'noch %s%s' % (_sek(hold - p.hold_t),
                                            ' · erneut drücken bricht ab' if toggle else ''))
                if kind == 'prop' and int(p.hold_t * 2) != int((p.hold_t - dt) * 2):
                    self.sfx('hack_tick', p.x, p.y, 0.5)
                    if obj.kind == 'safe':
                        self.noise(p.x, p.y, SAFE_CRACK_NOISE_RADIUS, p)
                if kind in ('window_climb', 'window_through',
                            'hide_enter', 'bind', 'unbind',
                            'interrogate', 'surrender',
                            'stash', 'stash_out') \
                        and hasattr(p, 'break_cloak'):
                    p.break_cloak()   # Haende am Rahmen/Deckel/Seilen
                if kind == 'surrender':
                    # Ergeben ehrlich: Ruf im Takt, Ziel steht
                    # mit halb gehobenen Haenden statt wegzulaufen.
                    obj.hitstun = max(_status_secs(
                        getattr(obj, 'hitstun', 0.0)), 0.12)
                    obj.windup = 0.0
                    _every = D.BAL['surrender_noise_every']
                    if int(p.hold_t / _every) != int(
                            (p.hold_t - dt) / _every):
                        self.noise(p.x, p.y,
                                   D.BAL['surrender_noise'], p)
                        obj.bark = ['Okay! Okay!', 1.2]
                if kind == 'interrogate':
                    # Stimmen im Takt: Patrouillen suchen am Ort,
                    # gleiche Uniform leiser (Plan ist die Quelle).
                    _iplan = self.interrogate_plan(p, obj)
                    _every = D.BAL['interrogate_noise_every']
                    if _iplan is not None and int(p.hold_t / _every) != int(
                            (p.hold_t - dt) / _every):
                        self.noise(p.x, p.y, _iplan[1], p)
                        obj.bark = ['Bitte! Ich weiß nichts!', 1.2]
                if kind in ('bind', 'unbind'):
                    # Fesseln ehrlich: Rascheln im Takt, nur
                    # Kopfdrehen, Wand daempft im noise().
                    _every = D.BAL['bind_rustle_every']
                    if int(p.hold_t / _every) != int(
                            (p.hold_t - dt) / _every):
                        self.sfx('door_locked', p.x, p.y, 0.25)
                        self.noise(p.x, p.y, D.BAL['bind_noise'],
                                   p, quiet=True)
                if kind == 'door' and getattr(p, '_door_weg', '') == 'knacken':
                    # Haende am Schloss: Tarnung bricht, alle
                    # lockpick_click_every s ein leises Klicken
                    # (nur Kopfdrehen, Wand daempft im noise()).
                    if hasattr(p, 'break_cloak'):
                        p.break_cloak()
                    _every = D.BAL['lockpick_click_every']
                    if int(p.hold_t / _every) != int((p.hold_t - dt) / _every):
                        self.sfx('door_locked', p.x, p.y, 0.3)
                        self.noise(p.x, p.y, D.BAL['lockpick_noise'],
                                   p, quiet=True)
                if p.hold_t >= hold:
                    p.hold_t = 0
                    p.hold_target = None
                    p.hold_active = False
                    self.do_interact(p, kind, obj)
            else:
                p.hold_t = 0
                p.hold_target = None
                p.hold_active = False
        elif inp.interact_p:
            self.do_interact(p, kind, obj)

    def pickup_label(self, pk, p):
        k = pk['kind']
        if k in D.WEAPONS:
            w = D.WEAPONS[k]
            s = '%s [%s]' % (w['name'], D.DTYPE_NAME[w['dtype']])
        elif k == 'mod':
            s = 'Cyber-Mod: ' + D.MODS[pk['mod']]['name']
        else:
            s = 'Munition' if k == 'ammo' else D.ITEMS.get(k, {'name': k})['name']
        if pk['price']:
            s = 'Kaufen (%d Cr): %s' % (pk['price'], s)
        return s

    def pickup_desc(self, pk, p=None):
        return pickup_truth(self, p or self.players[0], pk)

    def prop_action(self, pr, p):
        k = pr.kind
        if k in HIDEOUT_KINDS:
            if getattr(pr, 'stash', None) is not None:
                return ('Körper aus %s holen' % HIDEOUT_NAME[k],
                        D.BAL['stash_out_hold'], 'stash_out')
            if getattr(pr, 'hide_occupant', None) is not None:
                return ('%s besetzt' % HIDEOUT_NAME[k], -1,
                        'hide_occupied')
            return ('In %s verstecken' % HIDEOUT_NAME[k],
                    D.BAL['hide_enter_hold'], 'hide_enter')
        if k == 'safe' and not pr.used:
            if p.cls == 'hacker':
                return ('Safe hacken', D.BAL['hacker_safe_hold'])
            if p.items.get('keycard'):
                return ('Safe mit Karte öffnen', 0)
            return ('Safe knacken (laut!)', 5.0)
        if k == 'mainframe' and not pr.used and pr.tag:
            return ('Mainframe hacken', D.BAL['hacker_mainframe_hold'] if p.cls == 'hacker' else 5.0)
        if k == 'terminal':
            ev=getattr(self,'events',None)
            if ev is not None and hasattr(ev,'terminal_action'):
                a=ev.terminal_action(pr,p)
                if a: return a
            if not pr.used:
                return ('Terminal anzapfen', D.BAL['hacker_terminal_hold'] if p.cls == 'hacker' else 2.5)
        if k == 'xmas_tree' and not pr.used:
            return ('Unter den Baum schauen', 0)
        if k == 'vending' and not pr.used:
            return ('Automat (%d Cr)' % VENDING_PRICE, 0)
        if k in ('streetlamp', 'neon_sign'):
            _name = 'Lampe' if k == 'streetlamp' else 'Neonreklame'
            if getattr(pr, 'lamp_off', False):
                return ('%s einschalten' % _name,
                        D.BAL['lamp_switch_hold'], 'lamp_on')
            return ('%s ausschalten' % _name,
                    D.BAL['lamp_switch_hold'], 'lamp_off')
        if k == 'atm' and not pr.used:
            return ('Geldautomat hacken', D.BAL['hacker_atm_hold']) if p.cls == 'hacker' else ('Geldautomat aufbrechen (Verbrechen!)', 3.0)
        return None

    def open_safe(self, pr, p, approach=None):
        if pr.used:
            return
        pr.used = True
        self.sfx('mission_done', pr.x, pr.y, 0.8)
        self.puff(pr.x, pr.base - 20, (255, 230, 120), 14, glow=True)
        self.drop_credits(pr.x, pr.y + 30, random.randint(*SAFE_CREDITS))
        for m in self.missions:
            if m['tag'] == pr.tag and not m['done']:
                self.complete(m, approach or ('hack' if p is not None and p.cls == 'hacker' else 'gewalt' if p is None else 'leise'))

    def drop_drag(self, p, reason=''):
        """Koerper ehrlich loslassen: bleibt genau hier liegen."""
        if not getattr(p, 'drag', None):
            return False
        p.drag = None
        p.drag_noise_t = 0.0
        if reason:
            self.float_text(p.x, p.y - 66, reason, (255, 210, 140), 13)
        return True

    def update_drag(self, dt):
        """Koerper ziehen ehrlich: der Koerper folgt traege hinter
        dem Bruder (drag_follow Abstand, drag_pull_speed, echte
        Kollision ueber world.move), Schleifen ist hoerbar
        (drag_noise_radius, nur Kopfdrehen), Schlafende wachen
        schneller auf. Aufwachen/Tod/zu weit weg = loslassen mit
        Meldung, schon Entdeckte bleiben entdeckt."""
        bal = D.BAL
        for p in getattr(self, 'players', ()) or ():
            drag = getattr(p, 'drag', None)
            if not drag:
                continue
            kind, obj = drag
            if getattr(p, 'downed', False) or p.freeze > 0 \
                    or p.stun > 0:
                self.drop_drag(p, 'Körper losgelassen')
                continue
            if kind == 'body':
                if obj not in (getattr(self, 'bodies', None) or []):
                    self.drop_drag(p, 'Körper losgelassen')
                    continue
                tx, ty = obj['x'], obj['y']
            else:
                if obj.dead:
                    self.drop_drag(p, 'Körper losgelassen')
                    continue
                _bound = _status_secs(getattr(obj, 'bound_t', 0.0)) > 0
                if not (obj.sleep > 0 or obj.stun > 0
                        or obj.freeze > 0 or _bound):
                    self.drop_drag(p, 'Aufgewacht!')
                    continue
                if obj.sleep > 0 and not _bound:
                    # Fesseln ehrlich: gesichert ziehen weckt nicht
                    # schneller (dafuer ruft er wach laut).
                    obj.sleep = max(
                        0.0, obj.sleep - dt * bal['drag_sleep_extra'])
                tx, ty = obj.x, obj.y
            dx, dy = p.x - tx, p.y - ty
            d = math.hypot(dx, dy)
            if d > bal['drag_range'] + 90.0:
                self.drop_drag(p, 'Körper losgelassen')
                continue
            if d > bal['drag_follow'] and d > 0:
                step = min(d - bal['drag_follow'],
                           bal['drag_pull_speed'] * dt)
                nx, ny, _hx, _hy = self.world.move(
                    tx, ty, dx / d * step, dy / d * step, 12.0)
                moved = math.hypot(nx - tx, ny - ty)
                if kind == 'body':
                    obj['x'], obj['y'] = nx, ny
                else:
                    obj.x, obj.y = nx, ny
                    obj.goal = None
                    obj.path = None
                if moved > 0.5:
                    p.drag_noise_t = getattr(p, 'drag_noise_t', 0.0) - dt
                    if p.drag_noise_t <= 0:
                        p.drag_noise_t = bal['drag_noise_every']
                        self.noise(nx, ny, bal['drag_noise_radius'],
                                   p, quiet=True)

    def do_interact(self, p, kind, obj):
        if kind == 'stash':
            if not self.stash_body(p, obj):
                self.sfx('deny', p.x, p.y)
                self.float_text(p.x, p.y - 60,
                                'Verstauen geht nicht mehr',
                                (255, 200, 120))
        elif kind == 'stash_out':
            if not self.unstash_body(p, obj):
                self.sfx('deny', p.x, p.y)
        elif kind == 'bind':
            if not self.apply_bind(p, obj):
                self.sfx('deny', p.x, p.y)
                self.float_text(p.x, p.y - 60,
                                'Fesseln geht nicht mehr',
                                (255, 200, 120))
        elif kind == 'surrender':
            if not self.apply_surrender(p, obj):
                self.sfx('deny', p.x, p.y)
                self.float_text(p.x, p.y - 60,
                                'Ergeben geht nicht mehr',
                                (255, 200, 120))
        elif kind == 'interrogate':
            if not self.apply_interrogate(p, obj):
                self.sfx('deny', p.x, p.y)
                self.float_text(p.x, p.y - 60,
                                'Verhör geht nicht mehr',
                                (255, 200, 120))
        elif kind == 'unbind':
            if self.release_bound(obj, 'player'):
                self.sfx('door_open', obj.x, obj.y, 0.3)
                self.float_text(obj.x, obj.y - 62, 'FESSELN GELÖST!',
                                (170, 255, 190), 13)
            else:
                self.sfx('deny', p.x, p.y)
        elif kind == 'drag':
            p.drag = ('body' if isinstance(obj, dict) else 'npc', obj)
            p.drag_noise_t = 0.0
            if hasattr(p, 'break_cloak'):
                p.break_cloak()
            self.float_text(p.x, p.y - 66,
                            'Körper ziehen - E lässt los',
                            (255, 210, 140), 13)
        elif kind == 'drag_drop':
            self.drop_drag(p, 'Körper losgelassen')
        elif kind == 'revive':
            self.do_revive(obj, _assist()['revive_frac'])
        elif kind == 'pickup':
            self.take_pickup(p, obj)
        elif kind == 'door':
            # Karte nur auf dem Karten-Weg verbrauchen: Hacken und
            # Knacken (auch geduckt mit Karte) lassen sie heil.
            if door_lock_action(p)[2] == 'karte':
                p.use_up('keycard')
            self.world.set_tile(obj[0], obj[1], C.T_DOOR)
            self.sfx('hack_done', p.x, p.y, 0.6)
        elif kind == 'door_open':
            if self.world.open_door(obj[0], obj[1], unlock=False,
                                    hold=D.BAL['door_open_hold']):
                self._door_opened(p, obj[0], obj[1], 'leise')
        elif kind == 'door_close':
            if self.world.close_door(obj[0], obj[1]):
                # Leise zu: Spur ehrlich weg, kein Knall.
                if hasattr(self, 'door_traces'):
                    self.door_traces.pop((obj[0], obj[1]), None)
                self.sfx('door_open', obj[0] * T + T / 2,
                         obj[1] * T + T / 2, 0.2)
        elif kind in ('window_climb', 'window_through'):
            # Fenster ehrlich: erst Landeplatz erneut pruefen,
            # dann oeffnen (nur beim ersten Mal) und durchsteigen.
            landing = self.window_landing(p, obj[0], obj[1])
            if landing is None:
                self.sfx('deny', p.x, p.y)
                self.float_text(p.x, p.y - 60,
                                'Andere Seite versperrt',
                                (255, 200, 120))
                return
            if kind == 'window_climb':
                if self.world.tile(obj[0], obj[1]) != C.T_WINDOW:
                    return
                self.world.set_tile(obj[0], obj[1], C.T_RUBBLE)
                if not hasattr(self, 'open_windows'):
                    self.open_windows = set()
                    self.broken_windows = set()
                    self.window_traces = {}
                self.open_windows.add((obj[0], obj[1]))
                self._window_trace(obj[0], obj[1], 'open')
            if hasattr(p, 'break_cloak'):
                p.break_cloak()
            cx, cy = obj[0] * T + T / 2, obj[1] * T + T / 2
            self.sfx('door_open', cx, cy, 0.2)
            self.noise(cx, cy, D.BAL['window_open_noise'], p,
                       quiet=True)
            p.x, p.y = landing
            p._shard_pos = (p.x, p.y)
            self.float_text(p.x, p.y - 66, 'Durchgestiegen',
                            (180, 230, 255), 13)
        elif kind == 'window_close':
            if (obj[0], obj[1]) in getattr(self, 'open_windows', ()):
                self.world.set_tile(obj[0], obj[1], C.T_WINDOW)
                self.open_windows.discard((obj[0], obj[1]))
                if hasattr(self, 'window_traces'):
                    self.window_traces.pop((obj[0], obj[1]), None)
                cx, cy = obj[0] * T + T / 2, obj[1] * T + T / 2
                self.sfx('door_open', cx, cy, 0.2)
                self.noise(cx, cy, D.BAL['window_open_noise'], p,
                           quiet=True)
        elif kind in ('lamp_off', 'lamp_on'):
            if not self.switch_lamp(p, obj, kind == 'lamp_off'):
                self.sfx('deny', p.x, p.y)
        elif kind == 'hide_enter':
            if not self.enter_hideout(p, obj):
                self.sfx('deny', p.x, p.y)
                self.float_text(p.x, p.y - 60, 'Versteck besetzt',
                                (255, 200, 120))
        elif kind == 'hide_exit':
            self.leave_hideout(p, 'Wieder draußen')
        elif kind == 'prop':
            k = obj.kind
            ev_ = getattr(self, 'events', None)         # E: gambling machine, donation box
            if ev_ is not None:
                try:
                    if ev_.prop_interact(obj, p):
                        return
                except Exception as e:
                    print('events.prop_interact failed:', e)
            if k == 'safe':
                approach = objective_approach(p, obj)
                if approach == 'leise':
                    p.use_up('keycard')
                elif approach == 'gewalt':
                    self.alarm_on(obj.x, obj.y, 'Der Safe löst Alarm aus!')
                self.open_safe(obj, p, approach)
            elif k == 'mainframe':
                _txt, allowed = objective_prop_preview(self, p, obj)
                if not allowed:
                    # Kein offener Auftrag: reiner Straf-Alarm ohne
                    # Belohnung wird nicht ausgeloest (wie kein Kauf
                    # ohne Wirkung bei Pickups/Items).
                    self.sfx('deny', p.x, p.y)
                    self.float_text(p.x, p.y - 60,
                                    'Kein offener Auftrag · kein Alarm',
                                    (255, 200, 120))
                    return
                obj.used = True
                self.sfx('hack_done', p.x, p.y)
                for m in self.missions:
                    if m['tag'] == obj.tag and not m['done']:
                        self.complete(m, objective_approach(p, obj))
                self.alarm_on(obj.x, obj.y, 'Hack entdeckt - Sicherheitskräfte unterwegs!')
            elif k == 'terminal':
                ev=getattr(self,'events',None)
                if ev is not None and hasattr(ev,'terminal_hack') and ev.terminal_hack(obj,p):
                    return
                obj.used = True
                self.sfx('hack_done', p.x, p.y)
                looted = not getattr(obj, 'hack_looted', False)
                if looted:
                    obj.hack_looted = True
                    self.drop_credits(obj.x, obj.y + 30,
                                      random.randint(*TERMINAL_CREDITS))
                n = 0
                for pr in self.props:
                    if pr.kind in ('camera', 'turret') and not pr.dead and math.hypot(pr.x - obj.x, pr.y - obj.y) < 600:
                        pr.disabled = 60 if p.cls != 'hacker' else 999
                        n += 1
                self.secret_shown = True
                self.toast('Terminal: %d Sicherheitssysteme aus%s. Geheimraum auf der Karte markiert (M).'
                           % (n, '' if looted else ', Daten schon abgezogen (0 Cr)'),
                           (120, 255, 200))
            elif k == 'xmas_tree':
                obj.used = True
                self.sfx('jingle', None, None, 0.9)
                self.toast('Frohe Weihnachten! Unter dem Baum liegt etwas für euch.', (255, 210, 120))
                apply_heal(self, TREE_HEAL)
                for i, q in enumerate(self.players):
                    x, y = self.world.free_spot_near(obj.x + (i * 2 - 1) * 40, obj.y + 50, 8)
                    self.add_pickup(self.random_weapon(1) if i == 0 else random.choice(['medkit', 'shield', 'gluehwein']), x, y, sure=True)
                x, y = self.world.free_spot_near(obj.x, obj.y + 70, 8)
                self.add_pickup('cookie', x, y, sure=True)
                self.puff(obj.x, obj.base - 60, (255, 220, 120), 30, glow=True, speed=160, life=1.0)
            elif k == 'vending':
                if not machine_cash_left(obj):
                    self.sfx('deny', p.x, p.y)
                    self.float_text(p.x, p.y - 60, 'Leer · 0 Cr',
                                    (255, 200, 120))
                elif self.credits >= VENDING_PRICE:
                    self.credits -= VENDING_PRICE
                    self.sfx('buy', p.x, p.y)
                    # Bezahlt = versprochen: exakt ein Item aus dem
                    # Pool der Vorschau, nie still Munition/Credits.
                    self.add_pickup(random.choice(VENDING_POOL),
                                    obj.x, obj.y + 34, sure=True)
                    if random.random() < VENDING_EMPTY_CHANCE:
                        obj.used = True; obj.hack_looted = True
                else:
                    self.sfx('deny', p.x, p.y)
                    self.float_text(p.x, p.y - 60,
                                    'fehlen %d Cr (hast %d)'
                                    % (VENDING_PRICE - self.credits,
                                       self.credits), (255, 120, 120))
            elif k == 'atm':
                obj.used = True; obj.hack_looted = True
                self.sfx('credits', p.x, p.y)
                self.drop_credits(obj.x, obj.y + 28, ATM_CREDITS['hacker'] if p.cls == 'hacker' else ATM_CREDITS['crack'])
                if p.cls != 'hacker':
                    self.crime(None)
        elif kind == 'npc':
            n = obj
            ev = getattr(self, 'events', None)
            if ev is not None and n.kind != 'hostage':
                try:
                    if ev.npc_interact(n, p):
                        return
                except Exception as e:
                    print('events.npc_interact failed:', e)
            if n.kind == 'hostage':
                n.faction = 'ally'
                n.follow = p
                n.say('hostage', 1, True)
                self.sfx('revive', n.x, n.y, 0.7)
                for m in self.missions:
                    if m['tag'] == n.tag and not m['done']:
                        self.complete(m, 'sozial')
            elif n.kind == 'hobo':
                _txt, allowed = hobo_preview(self, p, n)
                if not allowed:
                    if getattr(n, 'helped', False):
                        n.say('hobo', 1, True)
                    else:
                        self.sfx('deny', p.x, p.y)
                        self.float_text(p.x, p.y - 60,
                                        'Keine Wirkung', (255, 200, 120))
                    return
                if p.items.get('cookie'):
                    p.use_up('cookie')
                else:
                    self.credits -= HOBO_PRICE
                n.helped = True
                self.sfx('credits', n.x, n.y, 0.6)
                n.say('hobo', 1, True)
                if not self.secret_shown:
                    self.secret_shown = True
                    self.toast('"Danke, Junge. Schau mal auf deine Karte (M) - da ist ein vermauerter Raum."', (255, 210, 150))
                apply_heal(self, HOBO_HEAL)
            elif n.kind == 'reindeer':
                if p.items.get('cookie'):
                    p.use_up('cookie')
                    n.faction = 'ally'
                    n.follow = p
                    n.weapon = 'bat'
                    n.dmg = 1.6
                    n.st = dict(n.st, flee=False)
                    n.say('rudi', 1, True)
                    self.sfx('jingle', None, None, 0.7)
                    self.toast('Rudi schließt sich euch an! Kämpft %d s, pausiert %d s.'
                               % (int(D.BAL['rudi_fight']), int(D.BAL['rudi_rest'])),
                               (255, 120, 120))
                else:
                    n.say('rudi', 1, True)
            else:
                n.bark = None
                n.say('merchant' if n.kind == 'merchant' else ('civil_hope' if self.power_on else 'civil_idle'), 1, True)
                self.sfx('speech_blip', n.x, n.y, 0.5)

    def take_pickup(self, p, pk):
        # Wirkungsloses wird weder verbraucht noch verkauft (gleiche
        # Pistole mit unendlicher Munition, gleiche Nahkampfwaffe, volle
        # Munition, Doppel-Mod ohne Restpool): Vorschau = Ausfuehrung.
        _txt, wirkt = pickup_preview(self, p, pk)
        if not wirkt:
            self.sfx('deny', p.x, p.y)
            self.float_text(p.x, p.y - 60, 'Keine Wirkung · bleibt liegen',
                            (255, 200, 120))
            return
        if pk['price'] > self.credits:
            self.sfx('deny', p.x, p.y)
            self.float_text(p.x, p.y - 60, 'Zu teuer!', (255, 120, 120))
            return
        k = pk['kind']
        if pk['price']:
            self.credits -= pk['price']
            self.sfx('buy', p.x, p.y)
        else:
            self.sfx('pickup', p.x, p.y)
        if k in D.WEAPONS:
            w = D.WEAPONS[k]
            if w['melee']:
                if p.melee != 'fist':
                    self.add_pickup(p.melee, p.x, p.y + 4)
                p.melee = k
            else:
                same = [g_ for g_ in p.guns if g_['key'] == k]
                if same:
                    if same[0]['ammo'] is not None:
                        same[0]['ammo'] += int((pk['ammo'] or 0) * (D.BAL['ammo_gain_mult'] if _has_mod(p, 'ammo') else 1))      # Mag-Schmied: Pickup/Haendler +50%
                elif len(p.guns) < 2:
                    p.guns.append(make_gun(k, pk['ammo']))
                    p.gi = len(p.guns) - 1
                    p.reload_gun = None     # neuer Stand, kein fremdes Nachladen
                else:
                    old = p.guns[p.gi]
                    if old['ammo'] is None or old['ammo'] > 0:
                        self.add_pickup(old['key'], p.x, p.y + 4, ammo=old['ammo'])
                    p.guns[p.gi] = make_gun(k, pk['ammo'])
                    p.reload_gun = None
                p.spin = 0
            self.float_text(p.x, p.y - 60, w['name'], w['color'])
            self.toast('%s: %s - %s' % (p.name, w['name'], w['desc']), w['color'])
        elif k == 'mod':
            mk = pk['mod']
            if mk in p.mods or (mk == 'brother' and self.n_players < 2):      # never install a mod twice: swap for one he lacks
                pool = [q for q in D.MODS if q not in p.mods and not (q == 'brother' and self.n_players < 2)]
                if pool:
                    mk = random.choice(pool)
            m = D.MODS[mk]
            if p.add_mod(self, mk) is False:
                # Vorschau sagte Wirkung, Installation verweigert (Doppel):
                # Preis zurueck, Pickup bleibt liegen, kein Toast.
                if pk['price']:
                    self.credits += pk['price']
                self.sfx('deny', p.x, p.y)
                self.float_text(p.x, p.y - 60, 'Schon installiert · 0 Cr',
                                (255, 200, 120))
                return
            self.sfx('powerup', p.x, p.y)
            self.toast('%s installiert %s: %s' % (p.name, m['name'], m['desc']), m['color'])
        elif k == 'ammo':
            self.give_ammo(p)      # erst nach dem Bezahlen, Zahlen aus ammo_gains
        elif k in D.ITEMS:
            p.add_item(k)
            self.float_text(p.x, p.y - 60, '+ ' + D.ITEMS[k]['name'], (220, 255, 220))
        if pk in self.pickups:
            self.pickups.remove(pk)

    def alarm_on(self, x, y, msg=None):
        if self.alarm <= 0:
            self.sfx('alarm', None, None, 0.7)
            if msg:
                self.toast(msg, (255, 110, 90))
        self.alarm = ALARM_SECONDS
        for n in self.npcs:
            if not n.dead and n.faction == 'corp' and math.hypot(n.x - x, n.y - y) < ALARM_ALERT_RADIUS:
                n.alert(self, (x, y), spread=False)

    # ------------------------------------------------------------------ missions
    def complete(self, m, approach=None, targets=()):
        if m['done']:
            return
        # Weg zaehlt: derselbe Auftrag, andere Loesung, andere Folge
        # (kein Weg ist strikt besser). Ohne ausdruecklichen Weg
        # entscheiden die echten Schadensanteile an den Zielen -
        # kein globaler Timer, kein Gratis-Leise bei Fremdschaden.
        if approach is None:
            approach = mission_approach(m, targets)
        m['done'] = True
        m['approach'] = approach
        self.last_approach = approach
        self.approach_counts[approach] = int(self.approach_counts.get(approach, 0)) + 1
        bonus = MISSION_APPROACH_BONUS.get(approach, 0)
        reward = MISSION_BASE_REWARD + bonus
        m['failed'] = False
        m['reward'] = reward
        self.sfx('mission_done', None, None, 0.9)
        self.toast('Auftrag erledigt (%s): %s +%d Cr' % (approach, m['title'], reward), (120, 255, 160))
        self.credits += reward
        self.total_credits += reward
        ev = getattr(self, 'events', None)
        if approach == 'hack' and ev is not None:
            ev.trace = max(0.0, float(getattr(ev, 'trace', 0)) - 10.0)   # Spuren verwischt
        elif approach == 'leise':
            self.alarm = max(0.0, self.alarm - 4.0)                      # niemand hat was gehoert
        elif approach == 'sozial':
            for q in self.players:                                       # Dankbarkeit waermt/heilt ein wenig
                if not q.downed:
                    q.hp = min(q.maxhp, q.hp + q.maxhp * 0.06)
        elif approach == 'laut' and self.players:
            q = self.players[0]
            x, y = self.world.free_spot_near(q.x + 30, q.y + 30, 8)
            self.add_pickup('ammo', x, y)                                # laut, aber Beute liegt offen
        elif approach == 'gewalt':
            self.alarm = max(self.alarm, 6.0)                            # Truemmer bleiben sichtbar
        elif approach == 'deal':
            self.alarm = max(0.0, self.alarm - 6.0)                      # Waffenruhe statt Nachkampf
        elif approach == 'vertrieben':
            self.alarm = max(self.alarm, 4.0)                            # er lebt und warnt die Seinen
        try:
            self.update_objectives()      # markers of finished safes / hacks / rescues vanish at once
        except Exception:
            pass
        if all(q['done'] for q in self.missions):
            self.all_done()

    def resolve_boss(self, boss, outcome):
        """Deal/Vertreiben loest den Boss-Auftrag, obwohl der Boss lebt.

        Vorher zaehlte nur der Tod: Nach einem Deal musste man den
        friedlichen Boss doch noch toeten (oder nach seiner Flucht jagen),
        sonst blieb der Aufzug zu und Deal-/Kill-Belohnung liessen sich
        doppelt farmen. Jetzt ist der Ausgang endgueltig: kein Ziel,
        kein Schaden, keine Bossleiste, Auftrag mit eigenem Weg erledigt.
        """
        if outcome not in BOSS_OUTCOMES or boss is None or getattr(boss, 'dead', False):
            return False
        if getattr(boss, 'boss_outcome', None) in BOSS_OUTCOMES:
            return False
        mission = next((m for m in getattr(self, 'missions', [])
                        if m.get('type') == 'boss' and not m.get('done')
                        and m.get('tag') == getattr(boss, 'tag', None)), None)
        if mission is None:
            mission = next((m for m in getattr(self, 'missions', [])
                            if m.get('type') == 'boss' and not m.get('done')), None)
        boss.boss_outcome = outcome
        boss.aggro = False
        boss.alerted = False
        boss.provoked = False
        boss.target = None
        boss.target_mark = False
        boss.state = 'flee' if outcome == 'vertrieben' else 'calm'
        if outcome == 'vertrieben':
            boss.flee_t = max(float(getattr(boss, 'flee_t', 0.0) or 0.0), 12.0)
        if mission is not None:
            self.complete(mission, outcome)
        else:
            try:
                self.update_objectives()
            except Exception:
                pass
        return True

    def fail(self, m, reason='gescheitert'):
        """A failed mission is finished, but it is not a success: no
        credits, no approach bonus, no heal/alarm/trace side effect.
        The lift still opens once every mission is resolved, so a dead
        hostage cannot soft-lock the floor."""
        if m.get('done'):
            return
        m['done'] = True
        m['failed'] = True
        m['approach'] = None
        m['reward'] = 0
        self.sfx('deny', None, None, 0.8)
        self.toast('Auftrag gescheitert: %s - %s. Keine Belohnung.' %
                   (m['title'], reason), (255, 110, 90))
        try:
            self.update_objectives()
        except Exception:
            pass
        if self.missions and all(q['done'] for q in self.missions):
            self.all_done()

    def all_done(self):
        self.exit_open = True
        self.power_on = True
        self.sfx('hope', None, None, 0.9)
        self.flash(0.5, (1.0, 0.85, 0.6))
        if any(q.get('failed') for q in self.missions):
            self.toast('Aufträge vorbei - einer ist gescheitert. Der Aufzug ist offen.', (255, 190, 120))
        else:
            self.toast('Der Strom ist zurück! Die Lichter gehen an. Ab zum Aufzug!', (255, 220, 140))
        for L in self.lights_static:
            if L[5].kind == 'elevator':
                L[4] = 1.3
        for n in self.npcs:
            if not n.dead and n.faction == 'civil' and random.random() < 0.5:
                n.bark = None
                n.say('civil_hope', 1, True)
        if self.floor >= C.TOTAL_FLOORS or self.floor in C.BOSS_FLOORS:
            self.weather.force('sonne')
            self.weather.announce = ('Die Sonne bricht durch', '')

    def check_missions(self):
        for m in self.missions:
            if m['done']:
                continue
            t = m['type']
            if t in ('kill', 'boss'):
                tg = [n for n in self.npcs if n.tag == m['tag']]
                outcome = next((getattr(n, 'boss_outcome', None) for n in tg
                                if getattr(n, 'boss_outcome', None) in BOSS_OUTCOMES), None)
                if t == 'boss' and outcome:
                    self.complete(m, outcome)
                elif tg and all(n.dead for n in tg):
                    self.complete(m, targets=tg)
            elif t == 'destroy':
                tg = [p for p in self.props if p.tag == m['tag'] and p.kind == 'generator']
                if tg and all(p.dead for p in tg):
                    self.complete(m, targets=tg)
            elif t == 'rescue':
                tg = [n for n in self.npcs if n.tag == m['tag']]
                if tg and all(n.dead for n in tg):
                    self.fail(m, 'die Geisel ist tot')
        self.update_objectives()

    def update_objectives(self):
        obj = []
        for m in self.missions:
            if m['done']:
                continue
            pos = None
            for n in self.npcs:
                if (n.tag == m['tag'] and not n.dead
                        and getattr(n, 'boss_outcome', None) not in BOSS_OUTCOMES):
                    pos = n
                    break
            if pos is None:
                for p in self.props:
                    if p.tag == m['tag'] and not p.dead and not p.used:
                        pos = p
                        break
            if pos is not None:
                obj.append(pos)
        self.objectives = obj

    # ------------------------------------------------------------------ update
    def update(self, dt):
        self.time += dt
        self.total_time += dt
        self.banner_t += dt
        w = self.world
        self.path_budget = 5
        self.weather.update(dt, self)
        # Sichtdistanz ist reine Grafik und darf die Gegner-Sicht nicht verändern.
        if self.soundscape is not None:
            self.soundscape.update(dt)
        if self.weather.announce:
            nm, hint = self.weather.announce
            self.toast('Wetter: ' + nm + (' - ' + hint if hint else ''), (190, 220, 255))
            self.weather.announce = None
        if self.weather.flash > 0.5:
            self.flash(self.weather.flash * 0.7, (0.8, 0.85, 1.0))
        for hook in self.update_hooks:
            try:
                hook(self, dt)
            except Exception as e:
                self._hook_err(hook, e)
        for k in ('alarm', 'wanted', 'combat_t'):
            v = getattr(self, k)
            if v > 0:
                setattr(self, k, v - dt)
        self.violence = [[x, y, t - dt] for x, y, t in self.violence if t > dt]
        # active npc set
        pl = self.players
        act = []
        for n in self.npcs:
            if n.dead:
                continue
            for p in pl:
                if abs(n.x - p.x) < 980 and abs(n.y - p.y) < 720:
                    act.append(n)
                    break
        # Rampaging psychos stay simulated with nearby residents/law, even far from the brothers:
        # escaped psychos really endanger the city instead of freezing off-screen.
        _ramp = [n for n in self.npcs if getattr(n, 'psycho', False) and not n.dead
                 and (getattr(n, 'psycho_rampage', False) or getattr(n, 'ev_freed', False))]
        for n in _ramp:
            if n not in act:
                act.append(n)
            for o in self.npcs:
                if o is not n and not o.dead and o not in act and abs(o.x - n.x) < 760 and abs(o.y - n.y) < 620:
                    act.append(o)
        self.active = act
        self.check_bodies(dt)
        self.check_downed(dt)
        self.check_tracks(dt)
        self.check_door_traces(dt)
        self.check_window_traces(dt)
        self.check_lamp_traces(dt)
        self.update_hideouts(dt)
        self.update_stash(dt)
        self.update_shards(dt)
        if self.time % 10 < dt:
            self.npcs = [n for n in self.npcs if not n.dead]
        # players
        for p in pl:
            p.update(self, self.mgr.get(p.dev), dt)
        self.update_drag(dt)
        self.update_bound(dt)
        self.update_surrender(dt)
        self.update_intel(dt)
        self.update_takedowns(dt)
        self.update_distractions(dt)
        self.update_disguises(dt)
        self.update_blood(dt)
        self.check_blood(dt)
        self.update_cover(dt)
        # all down?
        if all(p.downed for p in pl):
            self.revive_all_t += dt
            if self.revive_all_t > 1.6:
                self.revive_all_t = 0
                if self.continues > 0:
                    self.continues -= 1
                    can_back = self.floor > 1 and getattr(self, 'setbacks', 0) < getattr(D, 'SETBACKS_MAX', 2)
                    self.toast(('Klon-Chip verbraucht - noch %d übrig. %s' % (self.continues,'Steh auf!' if self.solo else 'Steht auf, Brüder!')) if self.continues
                               else ('Letzter Klon-Chip verbraucht - danach geht es eine Ebene zurück!' if can_back
                                     else 'Letzter Klon-Chip verbraucht - danach ist Schluss!'), (255, 200, 120))
                    self.flash(0.8)
                    for p in pl:
                        self.do_revive(p, 0.7)
                        p.invuln = 3.5
                        self.ring(p.x, p.y, 220, (255, 255, 220))
                        for n in self.active:
                            d = math.hypot(n.x - p.x, n.y - p.y)
                            if d < 230 and not n.boss:
                                n.stun = max(_status_secs(getattr(n, 'stun', 0.0)), 2.5)  # nie laengere Betaeubung verkuerzen
                                n.knock((n.x - p.x) / (d or 1) * 700, (n.y - p.y) / (d or 1) * 700)
                    for b in self.bullets:
                        if b.faction not in ('player', 'ally'):
                            b.life = 0
                elif self.setback():        # B6: no chip left - thrown back one floor instead of game over (at most twice)
                    return None
                else:
                    return 'gameover'
        else:
            self.revive_all_t = 0
        # npcs
        for n in act:
            n.update(self, dt)
        # separation
        for i, a in enumerate(act):
            if a.boss:
                continue
            for b in act[i + 1:]:
                dx, dy = b.x - a.x, b.y - a.y
                if abs(dx) < 22 and abs(dy) < 22 and not b.boss:
                    d = math.hypot(dx, dy) or 1
                    if d < 22:
                        push = (22 - d) * 0.5
                        ax, ay = dx / d * push, dy / d * push
                        a.x, a.y, _, _ = w.move(a.x, a.y, -ax, -ay, a.r * 0.75, a.flying)
                        b.x, b.y, _, _ = w.move(b.x, b.y, ax, ay, b.r * 0.75, b.flying)
        for _dtx, _dty in w.update_doors(
                dt, [(a.x, a.y) for a in pl] + [(a.x, a.y) for a in act]):
            # Zufallende Tuer knallt leise: wer sie offen liess,
            # hinterlaesst den Knall -- geduckt selbst schliessen
            # (E) ist der stille Weg.
            _dcx, _dcy = _dtx * T + T / 2, _dty * T + T / 2
            self.sfx('door_open', _dcx, _dcy, 0.35)
            self.noise(_dcx, _dcy, D.BAL['door_close_noise'],
                       quiet=True)
        self.update_props(dt)
        self.update_bullets(dt)
        self.update_zones(dt)
        self.update_pickups(dt)
        # world changes
        if w.changed:
            for tx, ty, t in w.changed:
                cx, cy = tx * T + T / 2, ty * T + T / 2
                if t == C.T_WINDOW:
                    self.sfx('glass', cx, cy, 0.7)
                    self.puff(cx, cy - 10, (170, 230, 255), 10, glow=True, speed=160)
                    w.stamp(gfx.decal('glass_shards'), cx, cy)
                    # Fenster ehrlich: zerbrochen = Spur + Scherben
                    if not hasattr(self, 'broken_windows'):
                        self.open_windows = set()
                        self.broken_windows = set()
                        self.window_traces = {}
                    self.broken_windows.add((tx, ty))
                    self.open_windows.discard((tx, ty))
                    self._window_trace(tx, ty, 'broken')
                    self.noise(cx, cy, D.BAL['window_break_noise'])
                else:
                    self.sfx('wall_break', cx, cy, 0.8)
                    self.puff(cx, cy - 10, (150, 140, 150), 14, speed=170, life=0.8, size=5)
                    self.noise(cx, cy, 380)
            w.changed = []
        # secret room discovery
        if not self.secret_found:
            for p in pl:
                r = w.room_px(p.x, p.y)
                if r and r.get('kind') == 'secret':
                    self.secret_found = True
                    self.sfx('jingle', None, None, 0.8)
                    self.toast('Geheimraum entdeckt!', (255, 220, 120))
        # exit
        if self.exit_open:
            alive = [p for p in pl if not p.downed and not getattr(p, 'hideout', None)]
            downed = [p for p in pl if p.downed]
            if downed and alive and all(math.hypot(p.x - self.exit[0], p.y - self.exit[1]) < EXIT_RADIUS for p in alive):
                self.exit_t = 0
                if self.time - getattr(self,'_exit_down_toast_t',-99) > 4:
                    self._exit_down_toast_t = self.time
                    self.toast('Erst deinen Bruder aufhelfen - der Aufzug wartet.', (255,190,120))
            elif alive and all(math.hypot(p.x - self.exit[0], p.y - self.exit[1]) < EXIT_RADIUS for p in alive):
                self.exit_t += dt
                if self.exit_t > EXIT_HOLD_SECONDS:
                    self.sfx('level_done', None, None, 0.9)
                    return 'victory' if self.floor >= C.TOTAL_FLOORS else 'level_done'
            else:
                self.exit_t = 0
        # effects
        for a in self.particles:
            a[0] += a[2] * dt
            a[1] += a[3] * dt
            a[2] *= 1 - 2.5 * dt
            a[3] *= 1 - 2.5 * dt
            a[4] -= dt
        self.particles = [a for a in self.particles if a[4] > 0]
        for f in self.floats:
            f[4] += dt
            f[1] -= 28 * dt
        self.floats = [f for f in self.floats if f[4] < 0.9]
        for f in self.flashes:
            f[4] -= dt
        self.flashes = [f for f in self.flashes if f[4] > 0]
        for L in getattr(self, 'reveal_lights', []):
            L[4] -= dt
        if getattr(self, 'reveal_lights', None):
            self.reveal_lights = [L for L in self.reveal_lights
                                  if L[4] > 0]
        for r in self.rings:
            r[4] += dt
        self.rings = [r for r in self.rings if r[4] < 0.35]
        for b in self.beams:
            b[5] -= dt
        self.beams = [b for b in self.beams if b[5] > 0]
        for t_ in self.toasts:
            t_[2] += dt
        self.toasts = [t_ for t_ in self.toasts if t_[2] < 5.0]
        for c_ in getattr(self, 'captions', []):
            c_[1] += dt
        self.captions = [c_ for c_ in getattr(self, 'captions', []) if c_[1] < 2.6]
        self.shake_v = max(0.0, self.shake_v - 30 * dt)
        _kick=getattr(self,'_kick',[0.0,0.0]); _kd=max(0.0,1.0-11.0*dt); self._kick=[_kick[0]*_kd,_kick[1]*_kd]
        self.flash_v = max(0.0, self.flash_v - 2.0 * dt)
        # music
        if audio:
            want = 'boss' if (self.boss and self.boss.aggro and not self.boss.dead) else 'combat' if self.combat_t > 0 else 'explore'
            if want == 'explore' and self.tree is not None and self.near_player(self.tree.x, self.tree.y, 320 if self.music_cur == 'xmas' else 230):
                want = 'xmas'
            if want != self.music_cur:
                self.music_cur = want
                music.play(want, self.district)
            music.duck(0.72 if want in ('combat', 'boss') else 1.0)
        return None

    def update_props(self, dt):
        for p in self.props:
            if p.dead:
                continue
            if p.flash > 0:
                p.flash -= dt
            if getattr(p,'_recoil_t',0)>0:
                p._recoil_t=max(0.0,p._recoil_t-dt)
            if p.disabled > 0:
                p.disabled -= dt
                if p.kind == 'turret':
                    # Aus heisst neu anvisieren: kein bewahrtes Ziel,
                    # der Neustart bekommt wieder die Lock-Zeit.
                    p._had_tgt = False
                    p._aim_eta = None
                    p._aim_pos = None
                if p.kind == 'camera':
                    # Aus heisst vergessen: EMP/Quickhack bewahrt keinen
                    # fast fertigen Alarm fuer den Neustart auf.
                    p.detect = max(0.0, camera_detect_frac(p)
                                   - dt / D.BAL['camera_forget_s'])
                continue
            k = p.kind
            if k == 'turret':
                # Geschuetze ehrlich: BAL-Reichweite/Zielen/Schaden,
                # blinde Sensoren erfassen feindlich kein Ziel (vorher
                # feuerte es trotz "sehen euch nicht" weiter), eigene
                # Geschuetze bleiben aktiv. Aktivierung und Zielzeit
                # stehen als Label/Ziellinie am Geschuetz.
                p.cd -= dt
                blind = getattr(getattr(self, 'events', None),
                                'sensor_blind_t', 0) > 0
                p._seen = False
                p._idle_seen = False
                p._aim_eta = None
                p._aim_pos = None
                tgt, bd = None, D.BAL['turret_range']
                if p.ally:
                    for n in self.active:
                        if not n.dead and (n.faction in ('corp', 'gang', 'psycho') or (n.faction=='law' and (self.wanted>0 or getattr(n,'ev_fortress_guard',False)))) and not n.st['flee'] and not _gang_calm(n):
                            d = math.hypot(n.x - p.x, n.y - p.y)
                            if d < bd and self.world.los(p.x, p.y, n.x, n.y):
                                tgt, bd = n, d
                else:
                    for q in self.players:
                        if q.downed or q.cloak > 0 or getattr(q, 'hideout', None):
                            continue
                        if self.window_sill_hidden(p.x, p.y, q):
                            continue   # geduckt unter der Bank
                        if self.cover_hidden(p.x, p.y, q):
                            continue   # Deckung ehrlich
                        d = math.hypot(q.x - p.x, q.y - p.y)
                        if d >= D.BAL['turret_range'] or \
                                not self.world.los(p.x, p.y, q.x, q.y):
                            continue
                        p._seen = True
                        if blind:
                            continue
                        _corp_dis = (getattr(q, 'disguise', None)
                                     == 'corp' and self.alarm <= 0
                                     and _status_secs(getattr(
                                         q, 'disguise_known_t',
                                         0.0)) <= 0)
                        if not _corp_dis and (self.alarm > 0 or \
                                self.world.restricted_px(q.x, q.y) or \
                                self.floor >= 9):
                            if d < bd:
                                tgt, bd = q, d
                        else:
                            p._idle_seen = True
                if tgt and not p.ally and not getattr(p, '_had_tgt', False):
                    # Erster Schuss nie ohne Telegraph: Anvisieren
                    # dauert mindestens turret_lock_s, ZIELT zeigt es.
                    p.cd = max(p.cd, D.BAL['turret_lock_s'])
                p._had_tgt = tgt is not None
                if tgt:
                    want = math.atan2(tgt.y - 14 - (p.y - 20), tgt.x - p.x)
                    turn = D.BAL['turret_turn']
                    p.ang += max(-turn * dt,
                                 min(turn * dt, ang_diff(want, p.ang)))
                    diff = abs(ang_diff(want, p.ang))
                    p._aim_pos = (tgt.x, tgt.y - 14)
                    p._aim_eta = max(
                        p.cd,
                        max(0.0, diff - D.BAL['turret_lock_arc']) / turn)
                    if p.cd <= 0 and diff < D.BAL['turret_lock_arc']:
                        p.cd = D.BAL['turret_cd_ally'] if p.ally else D.CALM['turret_cd']      # calm pass: hostile sentry guns fire slower, slower shots
                        p._aim_eta = p.cd
                        self.spawn_bullet(p, p.x + math.cos(p.ang) * 20, p.y - 20 + math.sin(p.ang) * 20, p.ang + random.uniform(-.06, .06),
                                          D.BAL['turret_speed_ally'] if p.ally else D.CALM['turret_speed'],
                                          turret_damage(self.floor, ally=p.ally), 'kinetic', 'ally' if p.ally else 'corp',
                                          (255, 90, 90) if not p.ally else (120, 255, 200),
                                          D.BAL['turret_life_ally'] if p.ally else D.BAL['turret_life_hostile'])
                        self.sfx('turret_shot', p.x, p.y, 0.4)
            elif k == 'camera':
                # Kameras ehrlich: sichtbare Erkennung (camera_label),
                # kein Zufallsstart, Alarm meldet den Bruder-Ort als
                # Suchanker statt der Kamera-Position.
                blind = getattr(getattr(self, 'events', None),
                                'sensor_blind_t', 0) > 0
                seen = None
                for q in self.players:
                    if getattr(q, 'hideout', None):
                        continue   # im Versteck unsichtbar
                    if self.window_sill_hidden(p.x, p.y, q):
                        continue   # geduckt unter der Bank
                    if self.cover_hidden(p.x, p.y, q):
                        continue   # Deckung ehrlich
                    # Licht ehrlich: dunkler Bruder = kuerzere
                    # Kamera-Reichweite und langsamere Erkennung
                    _exp = self.light_exposure(q.x, q.y)
                    if getattr(q, 'disguise', None) == 'corp' \
                            and self.alarm <= 0 \
                            and _status_secs(getattr(
                                q, 'disguise_known_t', 0.0)) <= 0:
                        continue   # Konzern-Uniform: Kamera sieht Personal
                    if (not q.downed and q.cloak <= 0
                            and math.hypot(q.x - p.x, q.y - p.y)
                            < D.BAL['camera_range']
                            * light_sight_mult(_exp)
                            * (D.BAL['sneak_sight_mult']
                               if getattr(q, 'sneaking', False) else 1.0)
                            and self.world.los(p.x, p.y, q.x, q.y)
                            and (self.world.restricted_px(q.x, q.y)
                                 or self.wanted > 0)):
                        if seen is None or math.hypot(q.x - p.x, q.y - p.y) \
                                < math.hypot(seen.x - p.x, seen.y - p.y):
                            seen = q
                            p._cover_mult = self.cover_detect_mult(
                                p.x, p.y, q)
                            p._light_exp = _exp
                            p._glass_mult = self.window_glass_mult(
                                p.x, p.y, q.x, q.y)
                            p._sneak_seen = bool(getattr(q, 'sneaking', False))
                if seen is None:
                    p.detect = max(0.0, camera_detect_frac(p)
                                   - dt / D.BAL['camera_forget_s'])
                elif self.alarm > 0:
                    # Alarm laeuft schon: Kamera haelt den echten Ort
                    # aktuell, statt gar nichts zu melden.
                    p.detect = 1.0
                    ev = getattr(self, 'events', None)
                    if ev is not None and hasattr(ev, 'set_known'):
                        ev.set_known((seen.x, seen.y),
                                     D.BAL['crime_known_s'])
                else:
                    total = (D.BAL['camera_blind_detect_s'] if blind
                             else D.BAL['camera_detect_s'])
                    total *= light_detect_mult(
                        getattr(p, '_light_exp', D.BAL['light_neutral']))
                    if getattr(p, '_sneak_seen', False):
                        total *= D.BAL['sneak_detect_mult']
                    total *= getattr(p, '_glass_mult', 1.0)
                    total *= getattr(p, '_cover_mult', 1.0)
                    p.detect = camera_detect_frac(p) + dt / total
                    if p.detect >= 1.0:
                        p.detect = 0.0
                        ev = getattr(self, 'events', None)
                        if ev is not None and hasattr(ev, 'set_known'):
                            ev.set_known((seen.x, seen.y),
                                         D.BAL['crime_known_s'])
                        self.float_text(p.x, p.y - 62, 'KAMERA MELDET!',
                                        (255, 110, 90), 12)
                        self.alarm_on(seen.x, seen.y,
                                      'Kamera hat euch erfasst - ALARM!')

    def update_bullets(self, dt):
        """Swept bullet collision: earliest contact along the whole segment.

        The old point sample used a square around each actor, so corners hit
        empty air and fast shots could tunnel through a shoulder/prop edge.
        Now tile, prop footprint and actor ellipse compete by contact time:
        cover in front really covers, and a body in front is hit first.
        """
        w = self.world
        actors = list(self.players) + self.active
        keep = []
        for b in self.bullets:
            b.life -= dt
            dead = b.life <= 0
            if b.special == 'nade' or b.special in ('empnade', 'molotov', 'gift'):
                f = 1 - 1.2 * dt
                b.vx *= f
                b.vy *= f
            steps = 2 if abs(b.vx) + abs(b.vy) > 1000 else 1
            sdt = dt / steps
            for _step in range(steps):
                if dead:
                    break
                x0, y0 = b.x, b.y
                x1, y1 = x0 + b.vx * sdt, y0 + b.vy * sdt
                for _bounce in range(5):
                    b.px, b.py = x0, y0
                    # Tiles/props live on the ground plane (bullet y + 20).
                    tile_hits = w.segment_tile_hits(x0, y0 + 20, x1, y1 + 20, SOLID, min(b.r, 4.0))
                    windows = [h for h in tile_hits if h[3] == C.T_WINDOW]
                    solid_hits = [h for h in tile_hits if h[3] != C.T_WINDOW]
                    prop_hits = []
                    if not (b.owner is not None and getattr(b.owner, 'flying', False)):
                        for t, pr, nx, ny in w.prop_hits_segment(x0, y0 + 20, x1, y1 + 20, b.r):
                            if not pr.dead and pr.kind in BULLET_STOP and pr is not b.owner:
                                prop_hits.append((t, pr, nx, ny))
                    obstruction = None
                    if solid_hits:
                        t, tx, ty, tile, nx, ny = solid_hits[0]
                        obstruction = (t, 'tile', (tx, ty, tile), nx, ny)
                    if prop_hits and (obstruction is None or prop_hits[0][0] < obstruction[0]):
                        t, pr, nx, ny = prop_hits[0]
                        obstruction = (t, 'prop', pr, nx, ny)
                    actor_hits = []
                    if not (b.special == 'nade' and b.life > 0.12):
                        for a in actors:
                            if a.dead or getattr(a, 'hideout', None) or (b.hit is not None and a in b.hit):
                                continue
                            if not self.bullet_hits(b, a):
                                friendly = (a.is_player and b.faction == 'player' and a is not b.owner
                                            and b.owner is not None and b.owner.is_player
                                            and b.special not in ('flame', 'sleep', 'freeze', 'nade', 'empnade', 'molotov', 'gift')
                                            and b.dmg > 7.5)
                                if not friendly:
                                    continue
                            t = segment_ellipse_hit(x0, y0, x1, y1, a.x, a.y - 18,
                                                    a.r + b.r + 3, a.r + b.r + 11)
                            if t is not None and (obstruction is None or t < obstruction[0] - 1e-6):
                                actor_hits.append((t, a))
                        actor_hits.sort(key=lambda h: h[0])
                    # Windows break only if the bullet actually reaches them.
                    reach_t = obstruction[0] if obstruction else 1.0
                    if actor_hits and b.special not in ('pierce', 'saw', 'flame'):
                        reach_t = min(reach_t, actor_hits[0][0])
                    for _t, tx, ty, _tile, _nx, _ny in windows:
                        if _t < reach_t:
                            w.damage_tile(tx, ty, 99)
                    deflected = False
                    for t, a in actor_hits:
                        hx, hy = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
                        if a.is_player:
                            if a.downed:
                                continue
                            if a.invuln > 0 and a.dodge_t <= 0 and a.charge_t <= 0:
                                continue
                            if (a.swing > 0 and D.WEAPONS[a.swing_key]['special'] == 'deflect') or (a.dodge_t > 0 and a.has('dodge')):
                                b.x, b.y = hx, hy
                                b.vx, b.vy = -b.vx * 1.3, -b.vy * 1.3
                                b.faction = 'player'; b.owner = a; b.life = 1.0; b.cause = 'leise'; b.ambush = False; b.direct = True; b.special = 'deflect'
                                b.color = (140, 255, 230)
                                self.sfx('katana', a.x, a.y, 0.5)
                                deflected = True
                                break
                            if a.dodge_t > 0:
                                continue
                        b.x, b.y = hx, hy
                        sp = math.hypot(b.vx, b.vy) or 1
                        if b.special in ('rocket', 'gift', 'nade', 'empnade', 'molotov'):
                            dead = True
                            break
                        fall = min(1.0, 0.3 + 1.1 * b.life / 0.36) if b.special == 'flame' else 1.0
                        self.hurt(a, b.dmg * fall, b.dtype, b.owner, b.vx / sp * b.kb, b.vy / sp * b.kb,
                                  special=b.special if b.special in ('freeze', 'flame', 'deflect') else None, cause=b.cause,
                                  ambush=getattr(b, 'ambush', False), direct=getattr(b, 'direct', False))
                        if b.special in ('pierce', 'saw', 'flame'):
                            if b.hit is None:
                                b.hit = set()
                            b.hit.add(a)
                            if b.special == 'flame' and len(b.hit) >= 2:
                                dead = True
                                break
                            continue
                        dead = True
                        b.special = None if b.special not in ('rocket', 'gift', 'nade', 'empnade', 'molotov') else b.special
                        break
                    if dead or deflected:
                        break
                    if obstruction is None:
                        b.x, b.y = x1, y1
                        break
                    t, kind, obj, nx, ny = obstruction
                    hx, hy = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
                    b.x, b.y = hx, hy
                    if b.special == 'flame':
                        if kind == 'prop' and b.faction in ('player', 'ally'):
                            pr = obj
                            if pr.kind == 'barrel' and pr.hp < 1e8:
                                if pr.hp > 0.02:
                                    pr.hp = 0.01
                                    self.zones.append([pr.x, pr.y, 0, 0.4, b.owner, 'fuse', pr])
                            elif pr.kind in ('crate', 'snowman', 'shelf', 'dumpster', 'car'):
                                self.hurt_prop(pr, b.dmg * 2.0, b.owner, cause=b.cause)
                        dead = True
                        break
                    if kind == 'tile' and b.owner is not None and b.owner.is_player:
                        tx, ty, tile = obj
                        dmg_t = {'breach': 14, 'rocket': 0, 'saw': 6}.get(b.special, 2.5 if b.dtype == 'kinetic' else 4)
                        if tile in (C.T_DOOR, C.T_DOOR_LOCKED) or (tile == C.T_WALL and b.special in ('breach', 'saw')):
                            tool_ = b.special in ('breach', 'saw')
                            w.damage_tile(tx, ty, dmg_t, tool_)
                            if tile == C.T_DOOR_LOCKED and not tool_ and b.special not in ('rocket', 'nade', 'gift', 'empnade', 'molotov') and getattr(self, 'cfx', None):
                                self.cfx.locked(self, tx, ty, b.owner)
                    if kind == 'prop' and b.special not in ('nade', 'empnade', 'molotov') and (b.faction in ('player', 'ally') or obj.kind in ('barrel', 'crate')):
                        self.hurt_prop(obj, b.dmg, b.owner, cause=b.cause)
                    if b.bounces > 0:
                        b.bounces -= 1
                        seg_len = math.hypot(x1 - x0, y1 - y0)
                        remaining = seg_len * (1.0 - t)
                        if nx:
                            b.vx = -b.vx
                        if ny:
                            b.vy = -b.vy
                        sp = math.hypot(b.vx, b.vy) or 1
                        x0, y0 = hx + nx * 1.5, hy + ny * 1.5
                        x1, y1 = x0 + b.vx / sp * remaining, y0 + b.vy / sp * remaining
                        b.x, b.y = x0, y0
                        if b.special == 'saw':
                            self.sfx('glass', b.x, b.y, 0.15)
                        continue
                    dead = True
                    self.puff(hx, hy, b.color, 3, glow=True, speed=70, life=0.25, size=2)
                    break
            if dead:
                sp_ = b.special
                if sp_ == 'rocket':
                    self.explode(b.x, b.y + 16, D.BAL['rocket_radius'], b.dmg, b.owner, cause=b.cause or 'gewalt', ambush=getattr(b, 'ambush', False), direct=getattr(b, 'direct', False))
                elif sp_ == 'nade':
                    self.explode(b.x, b.y + 16, D.BAL['nade_radius'], b.dmg, b.owner, cause=b.cause or 'gewalt', ambush=getattr(b, 'ambush', False), direct=getattr(b, 'direct', False))
                elif sp_ == 'gift':
                    self.explode(b.x, b.y + 16, D.BAL['gift_radius'], b.dmg, b.owner, hurt_tiles=random.random() < D.BAL['gift_tile_chance'], cause=b.cause or 'gewalt', ambush=getattr(b, 'ambush', False), direct=getattr(b, 'direct', False))
                    self.puff(b.x, b.y, random.choice(NEON_COLORS), 14, glow=True, speed=200)
                    if random.random() < D.BAL['gift_loot_chance']:
                        self.add_pickup(random.choice(['cookie', 'ammo', 'medkit']), *self.world.free_spot_near(b.x, b.y + 16, 8))
                elif sp_ == 'empnade':
                    self.emp(b.x, b.y + 16, b.owner)
                elif sp_ == 'molotov':
                    self.sfx('glass', b.x, b.y, 0.6)
                    self.zones.append([b.x, b.y + 16, 85, 6.0, b.owner, 'fire', None])
                continue
            if b.special == 'rocket' and random.random() < 0.6:
                self.puff(b.x, b.y, (255, 180, 80), 1, glow=True, speed=20, life=0.3)
            keep.append(b)
        self.bullets = keep

    def update_zones(self, dt):
        keep = []
        for z in self.zones:
            z[3] -= dt
            kind = z[5]
            if kind == 'fire':
                if random.random() < dt * 30:
                    a, r = random.random() * TAU, random.random() * z[2]
                    self.puff(z[0] + math.cos(a) * r, z[1] + math.sin(a) * r * 0.8, (255, 140 + random.randrange(80), 40), 1, glow=True, up=True, speed=30, life=0.6, size=4)
                if int(z[3] * 4) != int((z[3] + dt) * 4):
                    for a in list(self.players) + self.active:
                        if not a.dead and math.hypot(a.x - z[0], a.y - z[1]) - a.r * 0.7 < z[2]:
                            if a.is_player and (a.cls == 'pyro' or z[4] is not None and getattr(z[4], 'is_player', False) and a is not z[4]):
                                continue
                            self.hurt(a, D.BAL['fire_zone_tick_dmg'], 'fire', z[4], dot=True, cause='gewalt')
                            a.burn = max(_status_secs(getattr(a, 'burn', 0)), D.BAL['burn_s_zone'])
                            a.burn_src = z[4]
                            a._burn_approach = 'gewalt'
            if z[3] <= 0:
                if kind == 'fuse' and z[6] is not None and not z[6].dead:
                    z[6].hp = 1
                    self.hurt_prop(z[6], 99, z[4], cause='gewalt')
                elif kind == 'boom':
                    self.explode(z[0], z[1], 90, 0, None, hurt_tiles=False)
                continue
            keep.append(z)
        self.zones = keep

    def update_pickups(self, dt):
        keep = []
        for pk in self.pickups:
            pk['t'] += dt
            k = pk['kind']
            if k in ('credits', 'ammo') and not pk['price']:
                # Sammler ist der naechste stehende Bruder; gezogen wird
                # genau einmal (frueher zog jeder Bruder im Radius, also
                # doppelt so schnell). Geldmagnet-Bonus gilt, wenn ein
                # stehender Magnet-Bruder im 150-px-Radius ist, auch wenn
                # der andere Bruder den Drop zuerst beruehrt.
                upright = [p for p in self.players if not p.downed and not getattr(p, 'hideout', None)]
                near = sorted(upright, key=lambda p: math.hypot(
                    p.x - pk['x'], p.y - pk['y']))
                got = False
                for p in near:
                    if math.hypot(p.x - pk['x'], p.y - pk['y']) >= 24:
                        break
                    if k == 'credits':
                        magnet = any(q.has('magnet') and math.hypot(
                            q.x - pk['x'], q.y - pk['y']) < D.BAL['magnet_range']
                            for q in upright)
                        v, self._magnet_frac = credit_value(
                            pk.get('val', 0), magnet,
                            getattr(self, '_magnet_frac', 0.0))
                        if v:
                            self.credits += v
                            self.total_credits += v
                            self.sfx('credits', p.x, p.y, 0.5)
                            self.float_text(p.x, p.y - 50, '+%d Cr' % v,
                                            (255, 230, 100), 12)
                        got = True
                        break
                    if self.give_ammo(p):
                        self.sfx('pickup', p.x, p.y, 0.6)
                        got = True
                        break
                if got:
                    continue
                if pk['t'] > 0.4:
                    targets = [p for p in near if math.hypot(
                        p.x - pk['x'], p.y - pk['y']) < (
                            D.BAL['magnet_range']
                            if k == 'credits' and p.has('magnet')
                            else D.BAL['credit_range'])]
                    if targets:
                        p = targets[0]
                        d = math.hypot(p.x - pk['x'], p.y - pk['y']) or 1.0
                        pk['x'] += (p.x - pk['x']) / d * 330 * dt
                        pk['y'] += (p.y - pk['y']) / d * 330 * dt
            keep.append(pk)
        self.pickups = keep
        # gift props: touch to open
        for pr in self.props:
            if pr.kind == 'gift' and not pr.dead:
                for p in self.players:
                    if not p.downed and math.hypot(p.x - pr.x, p.y - pr.y) < 26:
                        pr.dead = True
                        if getattr(pr, 'light', None) in self.lights_static:
                            self.lights_static.remove(pr.light)
                        self.sfx('pickup', pr.x, pr.y)
                        self.puff(pr.x, pr.y - 8, random.choice(NEON_COLORS), 12, glow=True, speed=130)
                        r = random.random()
                        if r < 0.3:
                            self.drop_credits(pr.x, pr.y, random.randint(15, 40))
                        elif r < 0.6:
                            self.add_pickup(random.choice(LOOT_ITEMS), pr.x, pr.y)
                        elif r < 0.85:
                            self.add_pickup(self.random_weapon(1), pr.x, pr.y)
                        else:
                            self.add_pickup('mod', pr.x, pr.y)
                        break

    def give_ammo(self, p):
        gains = ammo_gains(p)
        for gun, _gain, _before, after in gains:
            gun['ammo'] = after
        if gains:
            self.float_text(p.x, p.y - 50, '+ Munition', (240, 200, 120), 12)
        return bool(gains)

    def apply_choice(self, idx, mod):
        if 0 <= idx < len(self.players) and mod in D.MODS:
            return self.players[idx].add_mod(self, mod)
        return False

    def offers(self):
        out = []
        if self.floor in getattr(self, 'no_offer', ()):     # B6: a floor replayed after a setback gives no second implant
            return [[] for _ in self.players]
        for p in self.players:
            pool = [m for m in D.MODS if m not in p.mods and not (m == 'brother' and self.n_players < 2)]
            random.shuffle(pool)
            out.append(pool[:3])
        return out

    def stats(self):
        t = int(self.total_time)
        return {'Zeit': '%d:%02d' % (t // 60, t % 60), 'Ausgeschaltet': self.total_kills, 'Credits': self.credits,
                'Ebene': '%d / %d' % (self.floor, C.TOTAL_FLOORS)}

    # ==================================================================== rendering
    def compute_views(self):
        """camera: eased zoom, calm split-screen (one blend value k: 0 = shared picture, 1 = two centred halves)"""
        alive = self.players
        w = self.world
        ww, wh = w.pw, w.ph
        rt = pygame.time.get_ticks()
        cs = self.__dict__.get('_cs')
        if cs is None:
            cs = self._cs = {'z': max(1.0, min(2.0, float(self.zoom))), 'zu': self.zoom, 'fast': 0.0, 'k': 0.0, 'want': False,
                             'since': -99.0, 'order': (0, 1), 'tt': self.total_time, 'rt': rt, 'world': None, 'c': None,
                             'pc': [[0.0, 0.0], [0.0, 0.0]], 'note': -9999, 'edge': {}, 'pan': [0.0, 0.0], 'pan_t': [0.0, 0.0], 'pan_told': False, 'tilt': None, 'tilt_t': None, 'tilt_dirty': False, 'tilt_told': False}
            try:
                self.update_hooks.append(_keep_in_view)
            except Exception:
                pass
        dt = self.total_time - cs['tt']
        if dt <= 0:                                   # paused (options menu): real time
            dt = (rt - cs['rt']) / 1000.0
        jump = dt > 0.25                              # long gap since the last picture: do not ease, be there
        dt = max(0.0, min(0.1, dt))
        cs['tt'], cs['rt'] = self.total_time, rt
        fresh = cs['world'] is not w
        cs['world'] = w
        now = self.total_time
        two = len(alive) == 2
        dx = dy = 0.0
        if two:
            dx, dy = abs(alive[0].x - alive[1].x), abs(alive[0].y - alive[1].y)
        boss = getattr(self, 'boss', None)
        bossf = bool(boss is not None and getattr(boss, 'aggro', False) and not boss.dead)
        mode = _screen_mode() if two else 'never'
        # ---- zoom (self.zoom = what the players chose; eased; in a boss arena it opens up before anything splits)
        zt = max(1.0, min(2.0, float(self.zoom)))
        if getattr(self,'floor',1)==1 and getattr(self,'time',99)<6.0:
            _ik=max(0.0,min(1.0,self.time/6.0)); zt=min(2.0, zt*(1.14-0.14*(1-(1-_ik)**3)))  # ruhiger Eröffnungs-Zoom, erste Minuten
        if getattr(self, 'horror_zoom', 0):
            zt = max(zt, min(2.0, float(self.horror_zoom)))   # horror room: camera close, eased below
        zuser = zt
        if self.zoom != cs['zu']:
            cs['zu'] = self.zoom
            cs['fast'] = 0.45
            cs['note'] = rt
        cs['fast'] = max(0.0, cs['fast'] - dt)
        rate = 2.6 if getattr(self, 'horror_zoom', 0) else 14.0
        if two and mode != 'split' and (bossf or mode == 'never'):
            if not cs['want']:
                zfit = min(W * 0.60 / max(1.0, dx), H * 0.48 / max(1.0, dy))
                if zfit < zt:
                    zt = max(1.0, zfit)
            if cs['fast'] <= 0:
                rate = 3.5
        z = zt if fresh else cs['z'] + (zt - cs['z']) * min(1.0, dt * rate)
        if abs(zt - z) < 0.004:
            z = zt
        cs['z'] = z
        LW0 = max(640, min(W, int(round(W / z / 16.0)) * 16))      # picture width without the split zoom-out
        LH0 = LW0 * H // W
        # ---- split decision: strong hysteresis + minimum time in each state
        want = cs['want']
        if not two:
            want = False
        elif mode == 'never':                         # switched to 'Nie geteilt' while apart: stay split until they have met
            want = bool(want and (dx > 0.50 * LW0 or dy > 0.34 * LH0))
        elif mode == 'split':
            want = True
        else:
            VW, VH = (W, H) if bossf else (LW0, LH0)
            since = now - cs['since']
            if want:
                if since > (6.0 if bossf else 2.5) and dx < 0.50 * VW and dy < 0.34 * VH:
                    want = False
            elif (since > 2.5 and (dx > 0.80 * VW or dy > 0.62 * VH)) or dx > 0.90 * VW or dy > 0.78 * VH:
                want = True
        if fresh:
            want = two and mode == 'split'
            cs['k'] = 1.0 if want else 0.0
            cs['want'] = want
            cs['since'] = now - 99.0
        seat = _seat_order(alive)                     # option 'Sitzplatz': (left brother, right brother)
        pc = cs['pc']
        if want != cs['want']:
            cs['want'] = want
            cs['since'] = now
            if want and cs['k'] <= 0.0:
                a, b = alive
                # the halves follow the direction in which the brothers separate; vertical / unclear: the seating order
                if abs(a.x - b.x) > 0.10 * LW0 and dx > dy * 0.6:
                    cs['order'] = (1, 0) if a.x > b.x else (0, 1)
                else:
                    cs['order'] = seat
                # owner cue: who walked away? (the eased centre lags behind him) - the divider grows from his height
                c0 = cs['c'] or [0.0, 0.0]
                far = a if abs(a.x - c0[0]) + abs(a.y - c0[1]) >= abs(b.x - c0[0]) + abs(b.y - c0[1]) else b
                cs['wipe'] = max(0.0, min(1.0, (far.y - 20 - (c0[1] - LH0 / 2.0)) / float(LH0)))
                cs['cue'] = now
        if two and mode == 'split' and cs['order'] != seat:      # 'Immer geteilt': the seating order, always
            cs['order'] = seat
            pc[0], pc[1] = pc[1], pc[0]
            cs['cue'] = now
        bt = 0.55
        try:
            import settings
            bt = float(settings.blend_time())
        except Exception:
            pass
        k = cs['k']
        k = min(1.0, k + dt / bt) if want else max(0.0, k - dt / bt)
        if jump:
            k = 1.0 if want else 0.0
        cs['k'] = k
        e = k * k * (3.0 - 2.0 * k)
        self.split = k > 0.0 and two
        self.split_a = e
        # ---- split zoom-out: while split the world is shown some zoom steps further out, eased with the blend
        zs = z
        if self.split:
            try:
                import settings
                zs = z if getattr(self, 'horror_zoom', 0) else min(z, settings.zoom_out(zuser, int(_opt('splitzoom', 1))))
            except Exception:
                zs = z
        ze = z + (zs - z) * e
        LW = max(640, min(W, int(round(W / ze / 16.0)) * 16))
        LH = LW * H // W
        HW = LW // 2
        zf = W / float(LW)
        # ---- Kamera: mittlere Maustaste halten + links/rechts = umsehen,
        # hoch/runter = Neigung (Draufsicht <-> leicht 3D, tilt.py).
        # Bild hoch/runter neigt auch, Pos1 setzt auf Normal zurueck.
        # Loslassen federt nur den Schwenk zurueck; die Neigung bleibt
        # und wird gespeichert (Option "Kamera-Neigung").
        pan, pan_t = cs.setdefault('pan', [0.0, 0.0]), cs.setdefault('pan_t', [0.0, 0.0])
        if fresh or jump:
            pan[:] = [0.0, 0.0]; pan_t[:] = [0.0, 0.0]
        if cs.get('tilt') is None:
            try:
                import settings as _set_t
                _t0 = _tilt.clamp_tilt(_set_t.get('cam_tilt'))
            except Exception:
                _t0 = _tilt.TILT_DEFAULT
            cs['tilt'] = cs['tilt_t'] = _t0
        kb_inp = None
        try:
            if any(getattr(pl, 'dev', None) == 'kb' for pl in alive):
                kb_inp = self.mgr.get('kb')
        except Exception:
            kb_inp = None
        _tilting = False
        if kb_inp is not None:
            if getattr(kb_inp, 'tilt_reset_p', False):
                cs['tilt_t'] = _tilt.TILT_DEFAULT
                cs['tilt_dirty'] = True
                _tilting = True
            _td = (1 if getattr(kb_inp, 'tilt_up', False) else 0) - (1 if getattr(kb_inp, 'tilt_down', False) else 0)
            if _td:
                cs['tilt_t'] = _tilt.clamp_tilt(cs['tilt_t'] + _td * dt * 0.55)
                cs['tilt_dirty'] = True
                _tilting = True
        if kb_inp is not None and getattr(kb_inp, 'cam_pan', False):
            import inputs as _inputs
            cs['pan_t'] = pan_t = _inputs.clamp_pan(pan_t, kb_inp.cam_dx / max(0.5, zf),
                                                    0.0, LW * 0.38, LH * 0.38)
            if kb_inp.cam_dy:
                # Maus hoch (dy negativ) = Blick heben / ferner,
                # Maus runter = zurueck zur Draufsicht.
                cs['tilt_t'] = _tilt.clamp_tilt(cs['tilt_t'] - kb_inp.cam_dy * 0.0022)
                cs['tilt_dirty'] = True
                _tilting = True
            if not cs.get('tilt_told') and abs(cs['tilt_t'] - _tilt.TILT_DEFAULT) > 0.12:
                cs['tilt_told'] = True
                try:
                    self.toast('Kamera-Neigung: %s (Pos1 = Normal).' % _tilt.tilt_name(cs['tilt_t']), (170, 230, 255))
                except Exception:
                    pass
        else:
            decay = max(0.0, 1.0 - dt * 5.0)
            pan_t[0] *= decay; pan_t[1] *= decay
            if abs(pan_t[0]) < 0.5: pan_t[0] = 0.0
            if abs(pan_t[1]) < 0.5: pan_t[1] = 0.0
        if cs.get('tilt_dirty') and not _tilting:
            # Erst beim Loslassen speichern, nicht je Mauspixel.
            cs['tilt_dirty'] = False
            try:
                import settings as _set_t
                _set_t.set('cam_tilt', round(float(cs['tilt_t']), 3))
            except Exception:
                pass
        cs['tilt'] = cs['tilt_t'] if (fresh or jump) else _tilt.ease(cs['tilt'], cs['tilt_t'], dt)
        self.cam_tilt = cs['tilt']
        pf = 1.0 if (fresh or jump) else min(1.0, dt * 14.0)
        pan[0] += (pan_t[0] - pan[0]) * pf
        pan[1] += (pan_t[1] - pan[1]) * pf
        self.cam_pan = (pan[0], pan[1])
        # ---- cameras. The camera may leave the map a little so that corners and the lift are never under the HUD
        mt, mb, mxx = 100.0 / zf, 138.0 / zf, 16.0 / zf

        def clampcam(cx, cy, vw, vh):
            lo, hi = T - mxx, ww - vw - T + mxx
            cx = max(lo, min(hi, cx)) if hi > lo else (ww - vw) / 2
            lo, hi = T - C.WALL_H - mt, wh - vh - T + mb
            cy = max(lo, min(hi, cy)) if hi > lo else (wh - vh) / 2
            return cx, cy
        f = 1.0 - 0.82 ** (dt * 60.0)
        f2 = 1.0 - (0.76 if bt < 0.4 else 0.80 if bt < 0.7 else 0.85) ** (dt * 60.0)      # option 'Übergang'
        if jump or fresh:
            f = f2 = 1.0
        cx = sum(p.x for p in alive) / len(alive)
        cy = sum(p.y for p in alive) / len(alive) - 20
        cx += max(-34.0,min(34.0,sum(getattr(p,'vx',0.0) for p in alive)/len(alive)*0.16))
        cy += max(-24.0,min(24.0,sum(getattr(p,'vy',0.0) for p in alive)/len(alive)*0.13))
        if len(alive) == 1:
            cx += math.cos(alive[0].ang) * 50
            cy += math.sin(alive[0].ang) * 40
        cx += pan[0]; cy += pan[1]
        c = cs['c']
        if fresh or c is None:
            c = cs['c'] = [cx, cy]
        else:
            c[0] += (cx - c[0]) * f
            c[1] += (cy - c[1]) * f
        sx0, sy0 = clampcam(c[0] - LW / 2, c[1] - LH / 2, LW, LH)
        self.cam = [sx0, sy0]
        views = []
        if self.split:
            order = cs['order']
            for s in (0, 1):
                p = alive[order[s]]
                tx, ty = p.x + math.cos(p.ang) * 30, p.y - 20 + math.sin(p.ang) * 30
                if getattr(p, 'dev', None) == 'kb':
                    tx += pan[0]; ty += pan[1]   # Schwenk nur in der Maus-Haelfte, Bruder-Haelfte bleibt ruhig
                q = pc[s]
                q[0] += (tx - q[0]) * f2
                q[1] += (ty - q[1]) * f2
                qx, qy = clampcam(q[0] - HW / 2, q[1] - LH / 2, HW, LH)
                bx = sx0 + s * HW                       # the part of the shared picture this half shows at k = 0
                v = View()
                v.vw, v.vh, v.ox, v.vid, v.side, v.z, v.sox, v.tilt = HW, LH, s * HW, p.idx, s, zf, s * (W // 2), cs['tilt']
                v.camx, v.camy = int(round(bx + (qx - bx) * e)), int(round(sy0 + (qy - sy0) * e))
                self.cams[s] = [qx, qy]
                views.append(v)
        else:
            v = View()
            v.vw, v.vh, v.ox, v.vid, v.side, v.z, v.sox, v.tilt = LW, LH, 0, -1, -1, zf, 0, cs['tilt']
            v.camx, v.camy = int(round(sx0)), int(round(sy0))
            views.append(v)
            for i, p in enumerate(alive[:2]):
                pc[i][0], pc[i][1] = p.x, p.y - 20
                self.cams[i] = list(clampcam(p.x - HW / 2, p.y - 20 - LH / 2, HW, LH))
        self.views = views
        for p in alive:
            v = views[0]
            if len(views) == 2:
                own, oth = (views[0], views[1]) if views[0].vid == p.idx else (views[1], views[0])
                v = own
                if not (0 <= p.x - own.camx <= own.vw) and 0 <= p.x - oth.camx <= oth.vw:
                    v = oth                              # during the blend he may still be in the other half
            _px, _py = _tilt.project(p.x - v.camx, p.y - v.camy, v.vw, v.vh, v.tilt)
            p.sx = _px * v.z + v.sox
            p.sy = _py * v.z + 22        # actors aim from (sx, sy - 22) = his chest on screen

    def proj_ui(self, v, wx, wy, height=0.0):
        """Weltpunkt -> UI-Pixel (1280x720) mit Kamera-Neigung."""
        _vw = getattr(v, 'vw', None) or int(W / max(0.5, v.z))
        _vh = getattr(v, 'vh', None) or int(H / max(0.5, v.z))
        px, py = _tilt.project(wx - v.camx, wy - v.camy, _vw, _vh,
                               getattr(v, 'tilt', 0.0), height)
        return px * v.z + v.sox, py * v.z

    def world_at(self, sx, sy):
        """world point under a screen position (1280x720 space) - the inverse of the camera"""
        vs = self.views
        if not vs:
            return 0.0, 0.0
        v = vs[1] if (len(vs) == 2 and sx >= vs[1].sox) else vs[0]
        vx, vy = _tilt.unproject((sx - v.sox) / v.z, sy / v.z, v.vw, v.vh,
                                 getattr(v, 'tilt', 0.0))
        return vx + v.camx, vy + v.camy

    def draw(self, frame, glow, ui, occ):
        """draws the world into the layers; returns kwargs for fx.render"""
        self.compute_views()
        occ.fill((0, 0, 0))
        lights = []
        for v in self.views:
            rect = pygame.Rect(v.ox, 0, v.vw, v.vh)
            v.frame = frame.subsurface(rect)
            v.glow = glow.subsurface(rect)
            ui.set_clip((v.sox, 0, int(v.vw * v.z + 0.5), H))
            self.draw_view(v, ui, lights)
            self.world.draw_occ(occ, v.camx, v.camy, v.ox, v.vw, v.vh) if getattr(self,'graphics',{}).get('shadow',2)>0 else None
        ui.set_clip(None)
        self.draw_overlay(ui)
        wc = self.weather.cur
        try:
            import settings as _settings; gfx=_settings.graphics(); self.graphics=gfx
        except Exception: gfx={}
        amb = C.DISTRICTS[self.district][1]
        k = wc['amb'] * (0.95 if self.power_on else 0.74)
        sun = wc['sun']
        snow, wind, rain, storm, fog, clouds = wc['snow'], wc['wind'], wc['rain'], wc['storm'], wc['fog'], wc['clouds']
        if getattr(self, 'indoor', False):               # inside a building: nothing falls from the sky
            snow = rain = storm = clouds = sun = 0.0
            fog = min(fog, 0.10)
            wind = 0.0
        else:
            # Niederschlag ehrlich dosiert: steht ein Bruder im Raum,
            # faellt drinnen sichtbar weniger statt voller Schnee in der Wohnung.
            try:
                _out = [1.0 if self.world.outdoor_px(q.x, q.y) else 0.25
                        for q in self.players if not q.downed] or [1.0]
                _share = sum(_out) / len(_out)
            except Exception:
                _share = 1.0
            snow *= _share; rain *= _share; storm *= _share
        season_tint={'winter':(0.92,1.0,1.12),'spring':(0.95,1.08,1.0),'summer':(1.12,1.02,0.88),'autumn':(1.08,0.92,0.82)}.get(getattr(self,'season','winter'),(1,1,1))
        atmo=gfx.get('atmosphere_mult',0.8)
        amb = tuple(min(1.0, amb[i] * k * (1+(season_tint[i]-1)*atmo) + (sun * (0.12 if i==0 else 0.08 if i==1 else 0))) for i in range(3))
        if getattr(self,'horror_dark',0): amb=tuple(a*0.62 for a in amb)
        pm=gfx.get('particle_mult',0.7); snow*=pm; rain*=pm; storm*=pm; fog=min(1.0,fog*(0.55+0.45*atmo)); clouds*=pm
        lights=sorted(lights,key=lambda l:-(l[4]*l[2]))[:(8,18,32,44)[gfx.get('light',2)]]
        lights=[(l[0],l[1],l[2],l[3],l[4]*gfx.get('neon_mult',1.0))+tuple(l[5:]) for l in lights]
        hurt = max((p.hurt_t * 1.4 + (0.5 if p.hp < p.maxhp * 0.3 and not p.downed else 0)) for p in self.players)
        try:
            hurt_mult = _settings.comfort()['hurt_mult']
        except Exception:
            hurt_mult = 1.0
        alld = all(p.downed for p in self.players)
        sh = self.shake_v
        lw = sum(v.vw for v in self.views)
        csd = self.__dict__.get('_cs') or {}
        params = dict(lights=lights, ambient=amb, split_x=(lw // 2 if self.split else None), split_a=getattr(self, 'split_a', 1.0),
                    split_o=csd.get('wipe', 0.5), split_w=csd.get('k', 1.0),
                    view=(lw, self.views[0].vh), time=self.total_time, cam=_fx.world_cam_offsets(self.views),
                    shake=((random.uniform(-sh, sh) if sh > 0.3 else 0.0)+getattr(self,'_kick',[0,0])[0], (random.uniform(-sh, sh) if sh > 0.3 else 0.0)+getattr(self,'_kick',[0,0])[1]),
                    flash=min(1.0, self.flash_v), flash_color=self.flash_col, hurt=min(1.0, hurt) * hurt_mult,
                    snow=snow, wind=wind, rain=rain, storm=storm, fog=fog, clouds=clouds, sun=sun,
                    aberration=(1.0 + (1.5 if self.psycho_near() else 0))*gfx.get('post_mult',0.8), desaturate=(0.85 if alld else 0.0)*max(0.35,gfx.get('post_mult',0.8)), lighting=gfx.get('light',2)>0, render_scale=gfx.get('scale',1.0), shadow=gfx.get('shadow_mult',0.8), post=gfx.get('post_mult',0.8), neon=gfx.get('neon_mult',1.0), depth=gfx.get('depth_mult',0.8), prebaked=gfx.get('prebaked_mult',0.85), tilt=getattr(self, 'cam_tilt', _tilt.TILT_DEFAULT))
        atmo_mod=getattr(self,'atmosphaere',None)
        return atmo_mod.render_adjust(params) if atmo_mod is not None else params

    def _hook_err(self, hook, e):
        """a broken extension must never crash the game: report once, then drop it"""
        try:
            print('hook %s failed: %r' % (getattr(hook, '__name__', hook), e))
            for lst in (self.update_hooks, self.floor_hooks, self.draw_hooks['ground'], self.draw_hooks['top']):
                if hook in lst:
                    lst.remove(hook)
        except Exception:
            pass

    def psycho_near(self):
        for n in self.active:
            if n.psycho and n.state == 'combat':
                return True
        return False


    def draw_stadtform(self, v):
        """Stadtform + Raum-Inlays + Eingangs-Vorplaetze, weich in den Boden.

        Formen kommen aus levelgen/stadtform.py (handgesetzte Motive je
        Ebene), Inlays aus der Raumart. Nur Bodenzeichnung: Kollision,
        Sichtlinien und Gameplay bleiben exakt wie vorher.
        """
        lv = getattr(self, 'level', None) or {}
        shapes = lv.get('stadtform') or []
        rooms = getattr(self.world, 'rooms', []) or []
        if not shapes and not rooms:
            return
        # Einmal je Ebene als ganze Bodenflaeche rendern, dann nur blitten:
        # Formen/Inlays sind statisch, der Frame bleibt schnell.
        key = (id(lv), bool(getattr(self, 'secret_found', False)))
        cache = getattr(self, '_stadtform_cache', None)
        if cache is not None and cache[0] == key:
            ov = cache[1]
            sx, sy = max(0, v.camx), max(0, v.camy)
            ex, ey = min(ov.get_width(), v.camx + v.vw), min(ov.get_height(), v.camy + v.vh)
            if ex > sx and ey > sy:
                v.frame.blit(ov, (sx - v.camx, sy - v.camy), (sx, sy, ex - sx, ey - sy))
            return
        vw, vh, cx, cy = self.world.pw, self.world.ph, 0, 0
        ov = pygame.Surface((vw, vh), pygame.SRCALPHA)
        ov.fill((0, 0, 0, 0))

        def P(x, y):
            return (x * T - cx, y * T - cy)

        def near(x, y, m=260):
            return -m < x * T - cx < vw + m and -m < y * T - cy < vh + m

        # Raum-Inlays zuerst (unter den Stadtformen draussen).
        for r in rooms:
            if r.get('kind') == 'secret' and not getattr(self, 'secret_found', False):
                continue
            ins = _stadtform.room_inlay(r)
            if not near(ins['cx'], ins['cy'], 420):
                continue
            col = _stadtform.ROLE_COLORS[ins['role']]
            a = int(105 * ins['strength'])
            rx, ry, rw, rh = ins['rect']
            rect = pygame.Rect(rx * T - cx, ry * T - cy, rw * T, rh * T)
            # Wandschatten + Lichtkante: Raum wirkt vertieft statt flach.
            pygame.draw.rect(ov, (4, 6, 16, 92), rect.move(5, 7), border_radius=18)
            pygame.draw.line(ov, (255, 240, 210, 46), (rect.left + 10, rect.top + 3), (rect.right - 10, rect.top + 3), 3)
            form = ins['kind']
            if form in ('rug', 'mat', 'carpet'):
                pygame.draw.rect(ov, col + (a // 2,), rect, border_radius=18)
                pygame.draw.rect(ov, col + (a,), rect, 3, border_radius=18)
                inner = rect.inflate(-26, -26)
                if inner.width > 8 and inner.height > 8:
                    pygame.draw.rect(ov, col + (a // 2,), inner, 2, border_radius=12)
            elif form in ('dance', 'labring', 'vaultring', 'arenaring'):
                for f, wd, aa in ((1.0, 7, a), (0.72, 4, a * 3 // 4), (0.45, 3, a // 2)):
                    er = pygame.Rect(0, 0, ins['rx'] * 2 * T * f, ins['ry'] * 2 * T * f)
                    er.center = P(ins['cx'], ins['cy'])
                    pygame.draw.ellipse(ov, col + (aa,), er, wd)
                cc = P(ins['cx'], ins['cy'])
                pygame.draw.circle(ov, col + (a,), (int(cc[0]), int(cc[1])), 7)
            elif form == 'aisle':
                for fx in (0.3, 0.7):
                    xx = rect.left + rect.width * fx
                    pygame.draw.line(ov, col + (a,), (xx, rect.top + 8), (xx, rect.bottom - 8), 5)
                for k in range(1, 5):
                    yy = rect.top + rect.height * k / 5.0
                    pygame.draw.line(ov, col + (a // 2,), (rect.left + 10, yy), (rect.right - 10, yy), 2)
            elif form == 'hazard':
                pygame.draw.rect(ov, col + (a // 3,), rect, border_radius=10)
                step = 34
                for off in range(-int(rect.height), int(rect.width), step):
                    pygame.draw.line(ov, col + (a // 2,),
                                     (rect.left + off, rect.bottom), (rect.left + off + rect.height, rect.top), 6)
                pygame.draw.rect(ov, col + (a,), rect, 3, border_radius=10)
        # Stadtformen: weiches Band, Kern, helle Mittellinie. Auf eigener
        # Flaeche, danach auf echten Boden maskiert (nie durch Waende).
        sov = pygame.Surface((vw, vh), pygame.SRCALPHA)
        for shape in shapes:
            pts = [P(x, y) for x, y in shape['points']]
            if not any(-320 < x < vw + 320 and -320 < y < vh + 320 for x, y in pts):
                continue
            col = shape.get('color') or _stadtform.ROLE_COLORS.get(shape['role'], (255, 200, 140))
            am = float(shape.get('alpha', 1.0)) * (0.55 if shape.get('layer') == 'motif' else 1.0)
            wd = max(6.0, shape['width'] * T)
            pygame.draw.lines(sov, (8, 10, 26, int(88 * am)), False, pts, max(3, int(wd * 1.08)))
            for scale, alpha in ((1.9, 30), (1.25, 58), (0.78, 96)):
                pygame.draw.lines(sov, col + (int(alpha * am),), False, pts, max(2, int(wd * scale)))
            if shape.get('layer') in ('axis', 'flank'):
                # Gestrichelte Leitlinie: Weg lesbar, ohne Neon-Roehre.
                dash = 26 if shape['layer'] == 'axis' else 18
                acc = 0.0
                for a_, b_ in zip(pts, pts[1:]):
                    seg = max(1.0, ((b_[0]-a_[0])**2 + (b_[1]-a_[1])**2) ** 0.5)
                    t = 0.0
                    while t < seg:
                        if (acc + t) % (dash * 1.7) < dash:
                            t2 = min(seg, t + dash * 0.55)
                            pygame.draw.line(sov, (255, 244, 220, int(150 * am)),
                                             (a_[0] + (b_[0]-a_[0]) * t / seg, a_[1] + (b_[1]-a_[1]) * t / seg),
                                             (a_[0] + (b_[0]-a_[0]) * t2 / seg, a_[1] + (b_[1]-a_[1]) * t2 / seg),
                                             max(2, int(wd * 0.15)))
                        t += dash * 0.55
                    acc += seg
            elif shape.get('layer') in ('loop', 'discovery'):
                pygame.draw.lines(sov, (255, 244, 220, int(105 * am)), False, pts, max(2, int(wd * 0.13)))
        tiles = lv.get('tiles') or []
        indoor_lv = bool(lv.get('indoor'))
        for ty, row in enumerate(tiles):
            for tx, tv in enumerate(row):
                if tv in C.OUTDOOR_TILES or (indoor_lv and tv in C.FLOOR_TILES):
                    continue
                sov.fill((0, 0, 0, 0), pygame.Rect(tx * T, ty * T, T, T))
        ov.blit(sov, (0, 0))
        # Licht-Fokus: Landmarke hell, Ruhe warm-weich, Entdeckung klein.
        hd = lv.get('handdesign') or {}
        pal = hd.get('palette') or ((255,190,120),(110,220,255),(70,90,140),(255,240,200))
        for pt, col, rad, aa in ((hd.get('landmark'), pal[3], 230, 52),
                                 (hd.get('quiet'), pal[0], 140, 34),
                                 (hd.get('discovery'), pal[1], 110, 36)):
            if not pt:
                continue
            gx, gy = P(pt[0], pt[1])
            for rr in range(rad, 0, -28):
                pygame.draw.ellipse(ov, col + (int(aa * (1 - rr / (rad + 28))),),
                                    (gx - rr, gy - rr * 0.72, rr * 2, rr * 1.44))
        # Abgeschraegte Ecken: Diagonale statt harter Blockkante.
        for n in lv.get('notches') or []:
            (nx, ny), (dx, dy) = n['cell'], n['dir']
            if not near(nx + 0.5, ny + 0.5, 160):
                continue
            x0, y0 = nx * T - cx, ny * T - cy
            tri = [(x0 + (T if dx < 0 else 0), y0), (x0 + (0 if dx < 0 else T), y0 + (T if dy < 0 else 0)),
                   (x0 + (T if dx < 0 else 0), y0 + (T if dy < 0 else 0))]
            pygame.draw.polygon(ov, (16, 20, 38, 120), tri)
            pygame.draw.line(ov, (255, 220, 170, 110), tri[0], tri[1], 3)
        # Eingangs-Vorplaetze: Schwelle, Matte, Markisen-Bogen.
        for e in lv.get('entrances') or []:
            (px, py), (ox, oy) = e['pos'], e['out']
            if not near(ox + 0.5, oy + 0.5, 180):
                continue
            col = (255, 110, 110) if e.get('locked') else (255, 205, 140)
            mat = pygame.Rect(ox * T - cx + 5, oy * T - cy + 5, T - 10, T - 10)
            pygame.draw.rect(ov, col + (52,), mat, border_radius=9)
            pygame.draw.rect(ov, col + (105,), mat, 2, border_radius=9)
            cxp, cyp = P(px + 0.5, py + 0.5)
            arc = pygame.Rect(cxp - T * 0.72, cyp - T * 0.72, T * 1.44, T * 1.44)
            pygame.draw.arc(ov, col + (120,), arc, 3.35, 6.05, 5)
        self._stadtform_cache = (key, ov)
        sx, sy = max(0, v.camx), max(0, v.camy)
        ex, ey = min(vw, v.camx + v.vw), min(vh, v.camy + v.vh)
        if ex > sx and ey > sy:
            v.frame.blit(ov, (sx - v.camx, sy - v.camy), (sx, sy, ex - sx, ey - sy))

    def draw_view(self, v, ui, lights):
        fr, gl = v.frame, v.glow
        cx, cy, vw, vh, ox = v.camx, v.camy, v.vw, v.vh, v.ox
        zm, sox = v.z, v.sox
        svw = int(vw * zm + 0.5)
        w = self.world
        if cx < 0 or cy < 0 or cx + vw > w.pw or cy + vh > w.ph:      # beyond the map: the city goes on
            _fx.draw_city_beyond(fr, cx, cy, w.pw, w.ph,
                                 seed=getattr(self, 'seed', 1) + self.floor * 131,
                                 indoor=getattr(self, 'indoor', False))
        w.draw_floor(fr, cx, cy)
        self.draw_stadtform(v)
        tm = self.time
        # Blutspur ehrlich: Tropfen verblassen mit echter Frische,
        # schwere Tropfen groesser. Frische als Farbblend (fr opak).
        for _bd in getattr(self, 'blood', ()) or ():
            _st = self.blood_strength(_bd)
            if _st <= 0.0:
                continue
            _tx, _ty = _bd['x'] - cx, _bd['y'] - cy
            if not (-30 < _tx < vw + 30 and -30 < _ty < vh + 30):
                continue
            _col = tuple(int(150 + (c - 150) * _st)
                         for c in (165, 25, 35))
            _r = 6 if _bd.get('heavy') else 4
            pygame.draw.ellipse(fr, _col,
                                (_tx - _r, _ty - _r // 2, _r * 2, _r))
        # Fussspuren ehrlich: verblassen mit echter Frische, Schleifspur breit.
        for _tr in getattr(self, 'tracks', ()) or ():
            _st = self.track_strength(_tr)
            if _st <= 0.0:
                continue
            _tx, _ty = _tr['x'] - cx, _tr['y'] - cy
            if not (-30 < _tx < vw + 30 and -30 < _ty < vh + 30):
                continue
            # fr ist opak: Frische als Farbblend statt Alpha.
            _col = tuple(int(185 + (c - 185) * _st)
                         for c in (85, 102, 135))
            if _tr.get('drag'):
                pygame.draw.line(fr, _col,
                                 (_tx - _tr['dx'] * 16, _ty - _tr['dy'] * 16),
                                 (_tx + _tr['dx'] * 6, _ty + _tr['dy'] * 6), 9)
            _px, _py = -_tr['dy'] * 5 * _tr.get('side', 1), _tr['dx'] * 5 * _tr.get('side', 1)
            pygame.draw.ellipse(fr, _col,
                                (_tx + _px - 4, _ty + _py - 2, 8, 5))
        # Ablenkung ehrlich: Flasche mit Schatten + Zielring, Hoehe z.
        for _b in getattr(self, 'distractions', ()) or ():
            _tx, _ty = _b['tx'] - cx, _b['ty'] - cy
            if -30 < _tx < vw + 30 and -30 < _ty < vh + 30:
                pygame.draw.circle(fr, (170, 230, 255), (int(_tx), int(_ty)), 10, 1)
            _bx, _by = _b['x'] - cx, _b['y'] - cy
            if -30 < _bx < vw + 30 and -30 < _by < vh + 30:
                pygame.draw.ellipse(fr, (20, 24, 36), (_bx - 6, _by + 16, 12, 5))
                pygame.draw.ellipse(fr, (120, 220, 190),
                                    (_bx - 4, _by - _b.get('z', 0.0) - 7, 8, 14))
                pygame.draw.rect(fr, (220, 255, 240),
                                 (_bx - 1, _by - _b.get('z', 0.0) - 11, 3, 5))
        # 2.5D depth layer (pre-baked look, option-scaled): wall drop shadows, warm/cool light pools,
        # vertical neon reflection streaks on wet ground. Gameplay stays flat and readable.
        try:
            import settings as _st; _gfx = _st.graphics()
        except Exception:
            _gfx = {}
        _depth = _gfx.get('depth_mult', 0.8); _pre = _gfx.get('prebaked_mult', 0.85)
        if _depth > 0:
            _cache=getattr(self,'_prebake_cache',None)
            if _cache is None: _cache=self._prebake_cache={}
            _sh=_cache.get(('shadow',vw,vh))
            if _sh is None: _sh=_cache[('shadow',vw,vh)]=pygame.Surface((vw, vh), pygame.SRCALPHA)
            _sh.fill((0,0,0,0))
            _a = int(78 * _depth)
            for _ty in range(max(0, int(cy // T) - 1), min(w.h, int((cy + vh) // T) + 2)):
                for _tx in range(max(0, int(cx // T) - 1), min(w.w, int((cx + vw) // T) + 2)):
                    if w.tile(_tx, _ty) in C.TALL_TILES and w.tile(_tx, _ty + 1) not in C.TALL_TILES:
                        pygame.draw.ellipse(_sh, (3, 5, 18, _a), (_tx * T - cx + 4, _ty * T - cy + T - 8, T + 18, 26))
            fr.blit(_sh, (0, 0))
        if _pre > 0:
            for L in self.lights_static:
                lx, ly, lr, col, inten = L[0], L[1], L[2], L[3], L[4]
                if inten <= 0 or lx < cx - lr or lx > cx + vw + lr or ly < cy - lr or ly > cy + vh + lr:
                    continue
                px, py = lx - cx, ly - cy
                pw_, ph_ = int(lr * 1.15), int(lr * 0.46)
                _cache=getattr(self,'_prebake_cache',None)
                if _cache is None: _cache=self._prebake_cache={}
                _key=('pool',pw_,ph_,tuple(col),round(_pre,2),round(min(1.0,inten),2))
                pool=_cache.get(_key)
                if pool is None:
                    if len(_cache)>500: _cache.clear()
                    pool=_fx.soft_pool(pw_, ph_, col, 0.34 * _pre * min(1.0, inten))
                    _cache[_key]=pool
                gl.blit(pool, (px - pw_ // 2, py - ph_ // 2 + 18))
                if L[5].kind in ('neon_sign', 'streetlamp', 'xmas_tree'):
                    # wet reflection: one soft vertical smear (was five hard horizontal lines),
                    # width follows the source, gentle whole-smear wobble, never stripes.
                    _rw, _rh = max(18, int(54 * _pre)), 86
                    _rkey=('refl',_rw,_rh,tuple(col),round(_pre,2),round(min(1.0,inten),2))
                    refl=_cache.get(_rkey)
                    if refl is None:
                        if len(_cache)>500: _cache.clear()
                        refl=_fx.soft_reflection(_rw, _rh, col, 0.42 * _pre * min(1.0, inten))
                        _cache[_rkey]=refl
                    _wob = int(round(math.sin(tm * 1.7 + lx * 0.05) * 2.0))
                    gl.blit(refl, (px - _rw // 2 + _wob, py + 10))
        for hook in self.draw_hooks['ground']:
            try:
                hook(self, v)
            except Exception as e:
                self._hook_err(hook, e)
        # --- ground level: zones, exit glow, boss marks
        for z in self.zones:
            if z[5] == 'fire':
                pygame.draw.circle(gl, (90, 40, 10), (z[0] - cx, z[1] - cy), int(z[2] * min(1, z[3])), 0)
        if self.boss and not self.boss.dead:
            b = self.boss
            for m in b.b_marks:
                r = 85
                pygame.draw.circle(gl, (140, 30, 20), (m[0] - cx, m[1] - cy), r, 3)
                pygame.draw.circle(gl, (110, 20, 10), (m[0] - cx, m[1] - cy), int(r * max(0, 1 - m[2] / 1.6)))
            if b.b_mode == 'charge' and b.b_timer < 0.75:
                pygame.draw.line(gl, (150, 30, 20), (b.x - cx, b.y - cy), (b.x - cx + math.cos(b.b_ang) * 500, b.y - cy + math.sin(b.b_ang) * 500), 10)
            elif b.b_mode == 'sweep':
                pygame.draw.circle(gl, (150, 60, 20), (b.x - cx, b.y - cy), 150, 4)
            elif b.b_mode == 'laser' and b.b_timer < 0.7:
                pygame.draw.line(gl, (40, 110, 110), (b.x - cx, b.y - 10 - cy), (b.x - cx + math.cos(b.b_ang) * 700, b.y - 10 - cy + math.sin(b.b_ang) * 700), 3)
        # --- sorted layer
        items = []
        for sy, strip, dy in w.strip_items(cx, cy, vw, vh):
            items.append((sy, 0, strip, dy))
        # Fassaden-Extrusion: Suedfronten von Gebaeuden wachsen mit der
        # Kamera-Neigung (tilt.py), statt dass nur das Bild verzerrt wird.
        _extra = _tilt.facade_extra(100, getattr(v, 'tilt', 0.0))
        if _extra >= 4:
            for _ty in range(max(0, int(cy // T) - 1), min(w.h, int((cy + vh) // T) + 2)):
                _run = None
                for _tx in range(max(0, int(cx // T) - 1), min(w.w, int((cx + vw) // T) + 2)):
                    _t = w.tile(_tx, _ty)
                    _below = w.tile(_tx, _ty + 1)
                    _ext = _t in (C.T_WALL, C.T_WALL_STEEL) and _below in C.OUTDOOR_TILES + (C.T_VOID,)
                    if _ext and _run is None:
                        _run = _tx
                    elif not _ext and _run is not None:
                        items.append(((_ty + 1) * T + 0.5, 5, (_run, _tx - _run, _ty), 0))
                        _run = None
                if _run is not None:
                    items.append(((_ty + 1) * T + 0.5, 5, (_run, min(w.w, int((cx + vw) // T) + 2) - _run, _ty), 0))
        x0, x1, y0, y1 = cx - 80, cx + vw + 80, cy - 40, cy + vh + 130
        for p in self.props:
            if x0 < p.x < x1 and y0 < p.y < y1:
                if p.flat:
                    self.draw_prop(v, p)
                else:
                    items.append((p.base, 1, p, 0))
        for pk in self.pickups:
            if x0 < pk['x'] < x1 and y0 < pk['y'] < y1:
                items.append((pk['y'] + 6, 3, pk, 0))
        for b in getattr(self, 'bodies', ()) or ():
            if x0 < b['x'] < x1 and y0 < b['y'] < y1:
                items.append((b['y'] - 1, 4, b, 0))
        for n in self.active:
            if getattr(n, 'stashed_in', None) is not None:
                continue
            if x0 < n.x < x1 and y0 < n.y < y1 + 60:
                items.append((n.y, 2, n, 0))
        for p in self.players:
            if x0 < p.x < x1 and y0 < p.y < y1:
                items.append((p.y + 0.1, 2, p, 0))
        items.sort(key=lambda i: i[0])
        blit = fr.blit
        for it in items:
            k = it[1]
            if k == 0:
                blit(it[2], (0, it[3]), (cx, 0, vw, T + C.WALL_H))
            elif k == 5:
                self.draw_facade(v, it[2][0], it[2][1], it[2][2])
            elif k == 1:
                self.draw_prop(v, it[2])
            elif k == 2:
                self.draw_actor(v, it[2], ui)
            elif k == 4:
                _b = it[2]
                _s = gfx.decal('robot_parts', 0) if _b.get('robot') \
                    else gfx.corpse(_b.get('kind', 'civilian'))
                blit(_s, (_b['x'] - cx - _s.get_width() // 2,
                          _b['y'] - cy - _s.get_height() // 2))
            else:
                self.draw_pickup(v, it[2])
        # --- bullets, beams, particles, rings
        for b in self.bullets:
            bx, by = b.x - cx, b.y - cy
            if -20 < bx < vw + 20 and -20 < by < vh + 20:
                if b.special in ('nade', 'empnade', 'molotov', 'gift', 'rocket', 'saw'):
                    pygame.draw.circle(fr, (40, 40, 50), (bx, by), b.r)
                    pygame.draw.circle(gl, b.color, (bx, by), b.r - 2)
                    if b.special == 'saw':
                        pygame.draw.circle(fr, (210, 220, 230), (bx, by), b.r, 2)
                elif b.special == 'flame':
                    r = int(4 + (1 - max(0, b.life) * 2) * 8)
                    pygame.draw.circle(gl, (200, 90 + random.randrange(60), 20), (bx, by), max(3, r))
                else:
                    sp = math.hypot(b.vx, b.vy) or 1
                    ln = 7 + sp / 90
                    ex, ey = bx - b.vx / sp * ln, by - b.vy / sp * ln
                    pygame.draw.line(gl, b.color, (bx, by), (ex, ey), 3 if b.r > 4 else 2)
                    pygame.draw.line(fr, (255, 255, 255), (bx, by), ((bx + ex) / 2, (by + ey) / 2), 2)
        for b in self.beams:
            f = b[5] / b[6]
            col = tuple(int(c * f) for c in b[4])
            if len(b) > 8:      # jagged lightning
                pts = [(b[0] - cx, b[1] - cy)]
                n = 6
                for i in range(1, n):
                    t = i / n
                    pts.append((b[0] + (b[2] - b[0]) * t - cx + random.uniform(-9, 9), b[1] + (b[3] - b[1]) * t - cy + random.uniform(-9, 9)))
                pts.append((b[2] - cx, b[3] - cy))
                pygame.draw.lines(gl, col, False, pts, b[7])
            else:
                pygame.draw.line(gl, col, (b[0] - cx, b[1] - cy), (b[2] - cx, b[3] - cy), max(1, int(b[7] * f)))
                pygame.draw.line(fr, (255, 255, 255), (b[0] - cx, b[1] - cy), (b[2] - cx, b[3] - cy), 1)
        for a in self.particles:
            px, py = a[0] - cx, a[1] - cy
            if 0 <= px < vw and 0 <= py < vh:
                s = a[7] if a[4] > a[5] * 0.4 else max(1, a[7] - 1)
                (gl if a[8] else fr).fill(a[6], (px, py, s, s))
        for r in self.rings:
            f = r[4] / 0.35
            col = tuple(int(c * (1 - f)) for c in r[3])
            pygame.draw.circle(gl, col, (r[0] - cx, r[1] - cy), max(2, int(r[2] * (0.3 + 0.7 * f))), 4)
        # --- lights for this view
        cxm, cym = cx + vw / 2, cy + vh / 2
        cand = []
        for L in self.lights_static:
            lx, ly, lr = L[0], L[1], L[2]
            if L[4] <= 0 or lx < cx - lr or lx > cx + vw + lr or ly < cy - lr or ly > cy + vh + lr:
                continue
            inten = L[4]
            k = L[5].kind
            if (getattr(L[5], 'dead', False)
                    or getattr(L[5], 'disabled', 0) > 0
                    or getattr(L[5], 'lamp_off', False)):
                continue
            if k == 'fire_barrel':
                inten *= 0.85 + 0.2 * math.sin(tm * 11 + lx) * math.sin(tm * 7.3)
            elif k == 'neon_sign':
                if math.sin(tm * 3 + lx * 0.37) > 0.97:
                    inten *= 0.4
            elif k == 'xmas_tree':
                inten *= (1.0 if self.power_on or L[5].used else 0.55) * (0.9 + 0.1 * math.sin(tm * 3))
            elif k == 'streetlamp' and not self.power_on:
                inten *= 0.72 + (0.2 * (math.sin(tm * 17 + lx) > 0.6) if int(lx) % 5 == 0 else 0)
            cand.append((abs(lx - cxm) + abs(ly - cym), (lx - cx + ox, ly - cy, lr, L[3], inten, v.side)))
        cand.sort(key=lambda c: c[0])
        budget = (4,7,10,12)[_gfx.get('light',2)] if self.split else (6,11,16,20)[_gfx.get('light',2)]
        for _, L in cand[:budget]:
            lights.append(L)
        for p in self.players:
            lights.append((p.x - cx + ox, p.y - 16 - cy, 145 if p.idx in getattr(self,'horror_players',set()) else 210, (190, 210, 255), 0.62 if not p.downed else 0.3, v.side))
            if not p.downed and p.has('drone'):
                dpx, dpy = _drone_pos(self, p)
                lights.append((dpx - cx + ox, dpy - cy, 64, p.color, 0.5, v.side))
        for f in self.flashes[:8]:
            lights.append((f[0] - cx + ox, f[1] - cy, f[2], f[3], min(1.0, f[6] * 0.55) * f[4] / f[5], v.side))      # calmer: flashes never white-out snow
        nb = 0
        for b in self.bullets:
            if nb >= 6:
                break
            if b.dtype in ('energy', 'fire', 'explosive') and 0 < b.x - cx < vw and 0 < b.y - cy < vh:
                nb += 1
                lights.append((b.x - cx + ox, b.y + 14 - cy, 80, b.color, 0.7, v.side))
        for z in self.zones:
            if z[5] == 'fire':
                lights.append((z[0] - cx + ox, z[1] - cy, 230, (255, 140, 50), 1.1, v.side))
        for hook in self.draw_hooks['top']:
            try:
                hook(self, v)
            except Exception as e:
                self._hook_err(hook, e)
        # --- world-space ui: floats, prompts, markers
        for f in self.floats:
            _age=f[4]; _pop=1.0+0.28*max(0.0,1.0-_age/0.14); _fade=max(0.0,min(1.0,(0.9-_age)/0.28))
            s = text_surf(f[2], max(9,int(f[5]*_pop)), f[3])
            if _fade<1.0: s=s.copy(); s.set_alpha(int(255*_fade))
            _fx_, _fy_ = self.proj_ui(v, f[0], f[1] - _age * 18)
            ui.blit(s, (_fx_ - s.get_width() // 2, _fy_))
        _prompt_shown = False
        for p in self.players:
            if p.prompt and getattr(self, 'banner_t', 9.0) >= 3.5 and (not self.split or p.idx == v.vid or v.vid == -1):
                if _prompt_shown and not self.split:
                    continue  # gemeinsames Bild: ein Prompt, keine Ueberlagerung
                _prompt_shown = True
                label, px, py, prog, desc = p.prompt
                btn = 'E' if p.dev == 'kb' else 'A'
                max_w = max(80, min(svw - 16, 560))  # Prompt bleibt Karte, kein Bildschirmband
                label_surfs = [text_surf(t, 14, (255, 255, 255))
                               for t in prompt_lines('[%s] %s' % (btn, label), max_w, 14)]
                _dl = prompt_lines(desc, max_w, 12) if desc else []
                if len(_dl) > 3:
                    _dl = _dl[:3]; _dl[-1] = _dl[-1].rstrip(' .') + ' …'
                desc_surfs = [text_surf(t, 12, (190, 215, 235)) for t in _dl]
                width = max([q.get_width() for q in label_surfs + desc_surfs] or [0])
                height = sum(q.get_height() for q in label_surfs + desc_surfs)
                _ppx, _ppy = self.proj_ui(v, px, py)
                bx = int(_ppx) - width // 2
                bx = max(sox + 4, min(sox + svw - width - 4, bx))
                by = max(4, min(int(_ppy) - 18 - height, H - height - 168))
                ui.fill((8, 12, 24, 190), (bx - 4, by - 2, width + 8, height + 4))
                yy = by
                for q in label_surfs + desc_surfs:  # Label zuerst: was, dann Detail
                    ui.blit(q, (bx + (width - q.get_width()) // 2, yy))
                    yy += q.get_height()
                if prog > 0:
                    ui.fill((90, 255, 170), (bx - 4, by + height + 2, int((width + 8) * prog), 4))
        self.draw_markers(v, ui)
        self.draw_quickhack_preview(v, ui)
        self.draw_damage_dirs(v, ui)

    def draw_quickhack_preview(self, v, ui):
        """Netzlaeufer scan bracket: target, RAM price and consequence
        before F is pressed.  Split shows it only in the hacker's half;
        shared view lets both brothers read the decision."""
        cx, cy, z, ox = v.camx, v.camy, v.z, v.sox
        vw, vh = int(v.vw * z + 0.5), int(v.vh * z + 0.5)
        drawn = False
        for p in getattr(self, 'players', ()):
            if getattr(p, 'cls', '') != 'hacker' or getattr(p, 'downed', False):
                continue
            if getattr(self, 'split', False) and getattr(p, 'idx', -1) != v.vid:
                continue
            pv = self.quickhack_preview(p)
            if not pv or pv.get('kind') is None:
                continue
            drawn = True
            sx, sy = self.proj_ui(v, pv['x'], pv['y'] - 24)
            px, py = self.proj_ui(v, p.x, p.y - 30)
            col = (220, 90, 255) if pv['affordable'] else (255, 190, 90)
            warn = pv['alarm'] or pv['counter']
            # dashed scan line from the hacker to the exact target
            dist = math.hypot(sx - px, sy - py)
            if dist > 24:
                ux, uy = (sx - px) / dist, (sy - py) / dist
                step = max(10.0, 18.0 * z)
                d = step * 0.7
                while d < dist - 14:
                    a = (px + ux * d, py + uy * d)
                    b = (px + ux * min(dist - 10, d + step * 0.45), py + uy * min(dist - 10, d + step * 0.45))
                    pygame.draw.line(ui, (8, 6, 18, 190), a, b, max(2, int(4 * z)))
                    pygame.draw.line(ui, col + (175,), a, b, max(1, int(2 * z)))
                    d += step
            hw = max(26.0, (pv['radius'] + 15.0) * z)
            hh = max(32.0, hw * 1.18)
            arm = max(10.0, min(20.0, hw * 0.42))
            pulse = 0.82 + 0.18 * math.sin(getattr(self, 'time', 0.0) * 6.0)
            bracket = tuple(int(c * pulse) for c in col)
            for sgn_x, sgn_y in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
                x0, y0 = sx + sgn_x * hw, sy + sgn_y * hh
                for width, cc in ((max(3, int(5 * z)), (5, 4, 14)), (max(1, int(2 * z)), bracket)):
                    pygame.draw.line(ui, cc, (x0, y0), (x0 - sgn_x * arm, y0), width)
                    pygame.draw.line(ui, cc, (x0, y0), (x0, y0 - sgn_y * arm), width)
            lines = ['F %s: %s · %d RAM' % (pv['qname'], pv['label'], pv['cost']),
                     '%s · Trace +%s' % (pv['effect'],
                                         ('%.1f' % pv['trace_add']).replace('.', ',').removesuffix(',0'))]
            notes = []
            if pv['alarm']:
                notes.append('ALARM')
            if pv['counter']:
                notes.append('GEGENHACK')
            if pv['loud']:
                notes.append('LAUT')
            if not pv['affordable']:
                notes.append('RAM fehlt %s' % format_ram(pv['missing']))
            if not pv['ready']:
                notes.append('bereit in %ds' % int(math.ceil(pv['ready_s'])))
            if notes:
                lines.append(' · '.join(notes))
            surfs = [text_surf(lines[0], 13, (255, 235, 255))]
            surfs += [text_surf(ln, 12, (255, 190, 120) if i == len(lines) - 1 and notes else (205, 220, 240))
                      for i, ln in enumerate(lines[1:], 1)]
            bw = max(s.get_width() for s in surfs) + 16
            bh = sum(s.get_height() + 2 for s in surfs) + 8
            bx = max(ox + 4, min(ox + vw - bw - 4, sx - bw / 2))
            by = sy - hh - bh - 12
            if by < 44:
                by = min(vh - bh - 8, sy + hh + 12)
            ui.fill((7, 8, 20, 218), (bx, by, bw, bh))
            pygame.draw.rect(ui, (255, 92, 72) if warn else col, (bx, by, bw, bh), 1)
            yy = by + 5
            for s in surfs:
                ui.blit(s, (bx + 8, yy))
                yy += s.get_height() + 2
            if warn:      # warning triangle: shape, not colour alone
                tx, ty = sx + hw + 14 * z, sy - hh + 2 * z
                tri = [(tx, ty - 9 * z), (tx - 9 * z, ty + 7 * z), (tx + 9 * z, ty + 7 * z)]
                pygame.draw.polygon(ui, (10, 6, 8), tri)
                pygame.draw.polygon(ui, (255, 92, 72), tri, max(1, int(2 * z)))
                pygame.draw.line(ui, (255, 235, 220), (tx, ty - 4 * z), (tx, ty + 2 * z), max(1, int(2 * z)))
                ui.fill((255, 235, 220), (tx - 1, ty + 4 * z, 2, 2))
        return drawn

    def draw_damage_dirs(self, v, ui):
        """Readable hit direction: wedge + tip around the hurt brother.

        Shape carries the information, not colour alone.  In split screen a
        brother only gets his own markers in his own half; in shared view
        both brothers can be read at once.
        """
        cx, cy, z, ox = v.camx, v.camy, v.z, v.sox
        for p in self.players:
            if p.downed or (self.split and p.idx != v.vid):
                continue
            dirs = getattr(p, 'hurt_dirs', None) or []
            if not dirs:
                continue
            sx, sy = self.proj_ui(v, p.x, p.y - 30)
            for ang, ttl, strength in dirs:
                fade = max(0.0, min(1.0, ttl / DAMAGE_DIR_TTL))
                alpha = int(235 * fade * (0.45 + 0.55 * strength))
                if alpha <= 0:
                    continue
                r0, r1 = 43 * z, (62 + 16 * strength) * z
                half = 0.34 + 0.16 * strength
                pts = []
                for i in range(9):
                    a = ang - half + (2 * half) * i / 8
                    pts.append((sx + math.cos(a) * r1, sy + math.sin(a) * r1))
                for i in range(8, -1, -1):
                    a = ang - half + (2 * half) * i / 8
                    pts.append((sx + math.cos(a) * r0, sy + math.sin(a) * r0))
                pygame.draw.polygon(ui, (255, 64, 54, alpha), pts)
                pygame.draw.polygon(ui, (255, 235, 220, alpha), pts, max(1, int(2 * z)))
                tip = (sx + math.cos(ang) * (r1 + 15 * z), sy + math.sin(ang) * (r1 + 15 * z))
                left = (sx + math.cos(ang + 2.65) * 13 * z + math.cos(ang) * r1,
                        sy + math.sin(ang + 2.65) * 13 * z + math.sin(ang) * r1)
                right = (sx + math.cos(ang - 2.65) * 13 * z + math.cos(ang) * r1,
                         sy + math.sin(ang - 2.65) * 13 * z + math.sin(ang) * r1)
                pygame.draw.polygon(ui, (255, 235, 220, alpha), [tip, left, right])

    def draw_markers(self, v, ui):
        cx, cy = v.camx, v.camy
        z, ox = v.z, v.sox                      # everything here is on the ui layer: screen px
        vw, vh = int(v.vw * z + 0.5), int(v.vh * z + 0.5)
        # (real x, real y, anchor dy, marker, label, player the label is NOT
        # measured from, priority: downed brother first, then lift/objective)
        targets = [(o.x, o.y, -50, 'objective', 'Auftrag', None, 2)
                   for o in self.objectives if not getattr(o, 'dead', False)]
        if self.exit_open:
            targets = [(self.exit[0], self.exit[1], -30, 'exit', 'Aufzug', None, 1)]
        for p in self.players:
            if p.downed:
                targets.append((p.x, p.y, -40, 'downed', 'Bruder liegt', p, 0))
            if self.split and p.idx != v.vid and not p.downed:
                targets.append((p.x, p.y, -30, 'p%d' % (p.idx + 1),
                                getattr(p, 'name', 'Bruder'), p, 3))
        # hacker passive: sees hostiles through walls
        for p in self.players:
            if p.cls == 'hacker' and not p.downed and (not self.split or p.idx == v.vid):
                for n in self.active:
                    if n.dead or n.st['flee'] or n.faction in ('civil', 'ally'):
                        continue
                    if abs(n.x - p.x) < D.BAL['hacker_sight_x'] and abs(n.y - p.y) < D.BAL['hacker_sight_y'] and not self.world.los(p.x, p.y, n.x, n.y):
                        _hx, _hy = self.proj_ui(v, n.x, n.y)
                        pygame.draw.rect(ui, (255, 70, 110), (_hx - 7 * z, _hy - 34 * z, 14 * z, 30 * z), 1)
        bob = math.sin(self.time * 5) * 3

        def ref_for(tx, ty, exclude):
            """Brother the distance is measured from: in split the owner of
            this half, shared the nearest upright brother (never the target
            himself, so 'Bruder liegt 0m' cannot happen)."""
            if self.split and 0 <= v.vid < len(self.players):
                own = self.players[v.vid]
                if own is not exclude:
                    return own
            cands = [p for p in self.players if p is not exclude]
            upright = [p for p in cands if not p.downed]
            pool = upright or cands
            return min(pool, key=lambda p: (p.x - tx) ** 2 + (p.y - ty) ** 2) if pool else None

        edge = []
        for tx, ty, ady, name, label, exclude, prio in targets:
            _mx, _my = self.proj_ui(v, tx, ty + ady)
            sx, sy = _mx - ox, _my
            m = gfx.marker(name)
            if 20 <= sx <= vw - 20 and 60 <= sy <= vh - 120:
                if name != 'p1' and name != 'p2':
                    ui.blit(m, (sx + ox - 12, sy - 24 + bob))
                if name == 'exit':                 # the open lift must be impossible to miss
                    pr = (self.time * 1.2) % 1.0
                    ey0 = sy - ady * z
                    pygame.draw.circle(ui, (90, 255, 120), (sx + ox, ey0), int((22 + 44 * pr) * z), 2)
                    pygame.draw.circle(ui, (40, 150, 70), (sx + ox, ey0), int((22 + 44 * ((pr + 0.5) % 1.0)) * z), 1)
                    s = text_surf('AUFZUG', 13, (120, 255, 150))
                    ui.blit(s, (sx + ox - s.get_width() // 2, sy - 42 + bob))
                elif name == 'downed':
                    s = text_surf('Bruder liegt', 12, (255, 120, 110))
                    lx = max(ox + 2, min(ox + vw - s.get_width() - 2, sx + ox - s.get_width() // 2))
                    ui.fill((10, 6, 10, 190), (lx - 4, sy - 46 + bob, s.get_width() + 8, s.get_height() + 4))
                    ui.blit(s, (lx, sy - 44 + bob))
            else:
                ex, ey, a = edge_marker_point(sx, sy, vw, vh)
                edge.append(dict(x=ex, y=ey, ang=a, name=name, label=label, prio=prio,
                                 dist=marker_distance_m(ref_for(tx, ty, exclude), tx, ty)))
        # same direction must stay readable: spread, then draw low priority
        # first so the downed brother ends up on top
        edge.sort(key=lambda e: (e['prio'], e['ang']))
        spread_edge_markers(edge, vw, vh)
        for e in sorted(edge, key=lambda e: -e['prio']):
            ex, ey, a, name = e['x'], e['y'], e['ang'], e['name']
            col = {'objective': (255, 220, 60), 'exit': (90, 255, 120), 'downed': (255, 60, 60),
                   'p1': (80, 230, 255), 'p2': (255, 90, 220)}[name]
            ui.blit(gfx.marker(name), (ex + ox - 12, ey - 12))
            tip = (ex + ox + math.cos(a) * 20, ey + math.sin(a) * 20)
            pygame.draw.polygon(ui, col, [tip, (ex + ox + math.cos(a + 2.5) * 9 + math.cos(a) * 10, ey + math.sin(a + 2.5) * 9 + math.sin(a) * 10),
                                          (ex + ox + math.cos(a - 2.5) * 9 + math.cos(a) * 10, ey + math.sin(a - 2.5) * 9 + math.sin(a) * 10)])
            txt = e['label'] if e['dist'] is None else '%s %dm' % (e['label'], e['dist'])
            s = text_surf(txt, 11, col)
            lx = max(ox + 2, min(ox + vw - s.get_width() - 2, ex + ox - s.get_width() // 2))
            ly = ey + 14 if ey < vh - 118 else ey - 14 - s.get_height()
            ui.fill((6, 8, 16, 205), (lx - 4, ly - 2, s.get_width() + 8, s.get_height() + 4))
            pygame.draw.rect(ui, (col[0], col[1], col[2], 160),
                             (lx - 4, ly - 2, s.get_width() + 8, s.get_height() + 4), 1)
            ui.blit(s, (lx, ly))

    def draw_facade(self, v, tx0, run, ty):
        """Suedfassade + Dach-Setback eines Gebaeudes, Hoehe aus Neigung.

        Fenster 11x15 px (Figur ~52 px) als Massstab, abgeschraegte
        Ecken und ein zurueckgesetztes Obergeschoss gegen Blockhaeuser.
        Gecacht je Lauf/Neigungsstufe, damit es pro Frame nur Blits sind.
        """
        tilt = getattr(v, 'tilt', 0.0)
        bh = _tilt.building_height(tx0, ty, run)
        extra = int(round(_tilt.facade_extra(bh, tilt) / 6.0)) * 6
        if extra < 6 or run <= 0:
            return
        cache = getattr(self, '_facade_cache', None)
        if cache is None:
            cache = self._facade_cache = {}
        key = (tx0, ty, run, extra, getattr(self, 'district', 0))
        surf = cache.get(key)
        if surf is None:
            if len(cache) > 300:
                cache.clear()
            Wd = run * T
            tier = int(extra * 0.34)
            surf = pygame.Surface((Wd + 24, extra + tier + 8), pygame.SRCALPHA)
            # Obergeschoss (Setback): schmaler, ueber der Dachkante
            if tier >= 10 and Wd >= 96:
                tw = int(Wd * 0.62)
                tx_ = 12 + (Wd - tw) // 2
                pygame.draw.rect(surf, (24, 30, 48, 255), (tx_, 0, tw, tier + 6))
                pygame.draw.rect(surf, (120, 150, 200, 160), (tx_, 0, tw, 3))
                for wx_ in range(tx_ + 8, tx_ + tw - 12, 18):
                    for wy_ in range(7, tier - 8, 16):
                        lit = ((wx_ * 31 + wy_ * 17 + tx0 * 7 + ty * 13) % 100) < 30
                        pygame.draw.rect(surf, (255, 205, 130, 235) if lit else (36, 50, 74, 255),
                                         (wx_, wy_, 11, 13))
            # Hauptfassade mit abgeschraegten oberen Ecken
            fy0 = tier + 6
            cut = min(14, Wd // 6)
            pts = [(12 + cut, fy0), (12 + Wd - cut, fy0), (12 + Wd, fy0 + cut),
                   (12 + Wd, fy0 + extra), (12, fy0 + extra), (12, fy0 + cut)]
            pygame.draw.polygon(surf, (30, 36, 54, 255), pts)
            pygame.draw.line(surf, (150, 180, 225, 190), pts[0], pts[1], 3)
            # Ost-/West-Seitenkante: dunkler Streifen = Tiefe, kein Rechteck
            pygame.draw.polygon(surf, (18, 22, 38, 255),
                                [(12 + Wd, fy0 + cut), (12 + Wd + 10, fy0 + cut + 7),
                                 (12 + Wd + 10, fy0 + extra), (12 + Wd, fy0 + extra)])
            for wx_ in range(12 + 9, 12 + Wd - 14, 19):
                for wy_ in range(fy0 + 9, fy0 + extra - 14, 20):
                    lit = ((wx_ * 37 + wy_ * 19 + tx0 * 11 + ty * 7) % 100) < 30
                    col = (235, 190, 120, 225) if lit else (36, 48, 70, 255)
                    if lit and (wx_ + wy_) % 5 == 0:
                        col = (140, 220, 255, 240)
                    pygame.draw.rect(surf, col, (wx_, wy_, 11, 15))
                    pygame.draw.rect(surf, (10, 14, 26, 160), (wx_, wy_ + 13, 11, 2))
            cache[key] = surf
        base_y = (ty + 1) * T - v.camy
        tier = int(extra * 0.34)
        v.frame.blit(surf, (tx0 * T - v.camx - 12, base_y - tier - 6))

    def draw_prop(self, v, p):
        cx, cy = v.camx, v.camy
        if p.dead:
            if p.kind == 'gift':
                return
            s = gfx.prop_destroyed(p.kind, p.variant)
            v.frame.blit(s, (p.x - cx - s.get_width() // 2, p.base - cy - s.get_height()))
            return
        s = gfx.prop(p.kind, p.variant)
        x, y = p.x - cx - p.w // 2, p.base - cy - p.h
        if p.kind == 'car' and not p.dead:
            # Massstab: Auto laenger als eine Figur hoch ist (124 statt 100),
            # Hitbox/Fussabdruck unveraendert ehrlich.
            _cs = getattr(self, '_car_big', None)
            if _cs is None or _cs[0] is not s:
                _cs = self._car_big = (s, pygame.transform.smoothscale(s, (124, 70)))
            s = _cs[1]
            x, y = p.x - cx - 62, p.base - cy - 70
        _pintel = _status_secs(getattr(p, 'intel_mark_t', 0.0))
        if _pintel > 0:
            _ix, _iy = int(p.x - cx), int(y - 14)
            pygame.draw.polygon(v.frame, (170, 240, 255),
                [(_ix, _iy - 7), (_ix + 6, _iy), (_ix, _iy + 7),
                 (_ix - 6, _iy)], 2)
        if p.flat:
            y = p.y - cy - p.h // 2
            if not self.exit_open:
                v.frame.blit(s, (x, y))
                return
        elif p.kind not in ('streetlamp', 'neon_sign', 'camera'):
            sh = gfx.shadow(max(16, p.w - 4), 12)
            v.frame.blit(sh, (p.x - cx - sh.get_width() // 2, p.base - cy - 8))
        v.frame.blit(s, (x, y))
        if p.flash > 0:
            v.glow.fill((120, 120, 120), (x + p.w // 4, y + p.h // 4, p.w // 2, p.h // 2))
        g_ = gfx.prop_glow(p.kind, p.variant) if p.kind != 'neon_sign' else None  # Text nie in Glow: lesbar statt doppelt
        if g_ is not None and p.disabled <= 0 \
                and not getattr(p, 'lamp_off', False):
            if p.kind == 'xmas_tree' and not (self.power_on or p.used) and int(self.time * 2) % 2:
                return
            v.glow.blit(g_, (x, y))
        if p.kind == 'turret':
            col = (120, 255, 200) if p.ally else (255, 60, 60) if p.disabled <= 0 else (80, 80, 80)
            x0, y0 = p.x - cx, p.base - cy - 26
            pygame.draw.line(v.frame, (30, 30, 40), (x0, y0), (x0 + math.cos(p.ang) * 20, y0 + math.sin(p.ang) * 20), 6)
            pygame.draw.line(v.glow, col, (x0 + math.cos(p.ang) * 14, y0 + math.sin(p.ang) * 14), (x0 + math.cos(p.ang) * 20, y0 + math.sin(p.ang) * 20), 3)
            _tblind = getattr(getattr(self, 'events', None),
                              'sensor_blind_t', 0) > 0
            _aim = getattr(p, '_aim_pos', None)
            if _aim and not p.ally and p.disabled <= 0:
                # Ziellinie: wohin der naechste Schuss geht, bevor er faellt.
                pygame.draw.line(v.frame, (130, 36, 36), (x0, y0),
                                 (_aim[0] - cx, _aim[1] - cy), 1)
            _tlab_txt = turret_label(p, blind=_tblind)
            if _tlab_txt:
                _tcol = (150, 255, 200) if p.ally else \
                    (170, 220, 255) if p.disabled > 0 else (255, 170, 150)
                _tlab = text_surf(_tlab_txt, 11, _tcol)
                _ax = int(x0) - _tlab.get_width() // 2
                v.frame.fill((6, 8, 16, 205),
                             (_ax - 3, int(y0) - 34, _tlab.get_width() + 6, 16))
                v.frame.blit(_tlab, (_ax, int(y0) - 33))
        elif p.kind == 'camera':
            _blind = getattr(getattr(self, 'events', None),
                             'sensor_blind_t', 0) > 0
            _frac = camera_detect_frac(p)
            if p.disabled > 0:
                col = (90, 90, 100)
            elif _frac > 0 or self.alarm > 0:
                col = (255, 60, 60)
            else:
                col = (90, 255, 120)
            pygame.draw.circle(v.glow, col, (p.x - cx, p.base - cy - p.h + 6), 3)
            _clab = camera_label(p, blind=_blind)
            if _clab:
                _cs = text_surf(_clab, 11, (255, 170, 150)
                                if p.disabled <= 0 else (170, 220, 255))
                _clx = int(p.x - cx) - _cs.get_width() // 2
                _cly = int(p.base - cy - p.h) - 22
                v.frame.fill((6, 8, 16, 205),
                             (_clx - 3, _cly, _cs.get_width() + 6, 16))
                v.frame.blit(_cs, (_clx, _cly + 1))
                if p.disabled <= 0 and _frac > 0:
                    _bw = _cs.get_width()
                    v.frame.fill((60, 20, 24), (_clx, _cly + 16, _bw, 3))
                    v.frame.fill((255, 80, 70),
                                 (_clx, _cly + 16, int(_bw * _frac), 3))
        if p.kind in ('streetlamp', 'neon_sign') and \
                (getattr(p, 'lamp_off', False) or p.disabled > 0):
            _lt = text_surf('AUS', 11, (170, 200, 230))
            _lx = int(p.x - cx) - _lt.get_width() // 2
            _ly = int(p.base - cy - p.h) - 18
            v.frame.fill((6, 8, 16, 205),
                         (_lx - 3, _ly, _lt.get_width() + 6, 16))
            v.frame.blit(_lt, (_lx, _ly + 1))
        if p.kind == 'generator' and p.disabled > 0:
            # Aus ist sichtbar und zeitlich ehrlich, aber kein Erfolg:
            # graues X + Restsekunden statt pulsierendem Zielpunkt.
            gx, gy = p.x - cx, y - 8
            pygame.draw.circle(v.frame, (8, 12, 20, 215), (gx, gy), 10)
            pygame.draw.circle(v.frame, (140, 220, 255), (gx, gy), 10, 2)
            pygame.draw.line(v.frame, (140, 220, 255),
                             (gx - 5, gy - 5), (gx + 5, gy + 5), 3)
            pygame.draw.line(v.frame, (140, 220, 255),
                             (gx + 5, gy - 5), (gx - 5, gy + 5), 3)
            label = text_surf('AUS %ds' % int(math.ceil(p.disabled)),
                              11, (170, 230, 255))
            lx = gx - label.get_width() // 2
            v.frame.fill((6, 8, 16, 205),
                         (lx - 3, gy - 24, label.get_width() + 6, 16))
            v.frame.blit(label, (lx, gy - 23))
        elif p.tag and p.kind == 'generator':
            pygame.draw.circle(v.glow, (255, 200, 60), (p.x - cx, y - 6), 3 + int(math.sin(self.time * 6) * 1.5 + 1.5))

    def draw_pickup(self, v, pk):
        cx, cy = v.camx, v.camy
        k = pk['kind']
        bob = math.sin(pk['t'] * 3.5) * 3
        if k == 'mod':
            ic = gfx.icon_tinted('mod', D.MODS[pk['mod']]['color'])
            col = D.MODS[pk['mod']]['color']
        else:
            ic = gfx.icon(k)
            col = D.WEAPONS[k]['color'] if k in D.WEAPONS else (255, 230, 120) if k == 'credits' else (200, 255, 220)
        x, y = pk['x'] - cx, pk['y'] - cy
        sh = gfx.shadow(22, 8)
        v.frame.blit(sh, (x - 11, y - 2))
        v.frame.blit(ic, (x - ic.get_width() // 2, y - 22 + bob))
        pygame.draw.circle(v.glow, tuple(c // 5 for c in col), (x, y - 8 + bob), 13)
        if pk['price']:
            s = text_surf('%d Cr' % pk['price'], 12, (255, 230, 100))
            v.frame.blit(s, (x - s.get_width() // 2, y - 40))

    def draw_actor(self, v, a, ui):
        cx, cy, ox = v.camx, v.camy, v.ox
        fr, gl = v.frame, v.glow
        x, y = a.x - cx, a.y - cy
        fac = facing_of(a.ang)
        frame = (int(a.anim) % C.WALK_FRAMES) if a.moving else 0
        isp = a.is_player
        alpha = 255
        if isp:
            if a.downed:
                s = gfx.hero_corpse(a.brother, a.cls)
                fr.blit(s, (x - s.get_width() // 2, y - s.get_height() // 2 - 4))
                if a.revive > 0 or True:
                    pygame.draw.circle(gl, (120, 20, 20), (x, y - 6), 20 + int(math.sin(self.time * 5) * 3), 2)
                return
            if getattr(a, 'hideout', None) is not None:
                # Drinnen keine Figur: nur Marker/Augen am Deckel,
                # damit die Brueder wissen, wo er ist.
                _hp = a.hideout
                _known = _status_secs(getattr(_hp, 'hide_known_t', 0.0)) > 0
                _open = _status_secs(getattr(_hp, 'hide_open_t', 0.0))
                _col = (255, 110, 90) if _known else a.color
                pygame.draw.ellipse(gl, tuple(c // 3 for c in _col),
                                    (x - 18, y - 4, 36, 12), 2)
                for _dx in (-5, 5):
                    pygame.draw.circle(gl, _col, (x + _dx, y - 34), 2)
                if _open > 0:
                    _f = min(1.0, _open / D.BAL['hide_open_hold'])
                    pygame.draw.rect(gl, (30, 20, 20), (x - 22, y - 52, 44, 5))
                    pygame.draw.rect(gl, (255, 110, 90),
                                     (x - 22, y - 52, int(44 * _f), 5))
                return
            spr = gfx.hero(a.brother, a.cls, fac, frame)
            glow_s = gfx.hero_glow(a.brother, a.cls, fac, frame)
            if a.cloak > 0:
                alpha = 70
            elif a.invuln > 0 and a.dodge_t <= 0 and int(self.time * 16) % 2:
                alpha = 130
            wkey = a.gun['key'] if a.gun else None
            if a.swing > 0:
                wkey = a.swing_key
        else:
            if a.kind == 'civilian':
                spr = gfx.civilian(a.variant, fac, frame)
                glow_s = None
            else:
                spr = gfx.char(a.kind, fac, frame)
                glow_s = gfx.char_glow(a.kind, fac, frame)
            if 'tarn' in a.affixes and a.windup <= 0 and a.flash <= 0:
                alpha = (D.BAL['affix_tarn_alpha'] if not self.near_player(a.x, a.y, D.BAL['affix_tarn_near'])
                     else D.BAL['affix_tarn_near_alpha'])
            wkey = a.weapon if (a.state == 'combat' or a.swing > 0) else None
            _revealed = affix_revealed(self, a)
        sw, sh_ = spr.get_size()
        hover = 0
        if a.flying:
            hover = 14 + math.sin(self.time * 4 + a.x) * 3
        # shadow / elite ring
        shd = gfx.shadow(int(a.r * 3.1), int(a.r * 1.05) + 2)
        fr.blit(shd, (x - shd.get_width() // 2 + 7, y - shd.get_height() // 2 + 3))
        if isp or a.psycho:
            _rc = a.color if isp else (255, 60, 80)
            pygame.draw.ellipse(gl, tuple(int(c * 0.16) for c in _rc), (x - 18, y + 5, 36, 10))
        if isp:
            pygame.draw.ellipse(gl, tuple(c // 3 for c in a.color), (x - 15, y - 6, 30, 13), 2)
        elif a.psycho:
            pygame.draw.ellipse(gl, (160 + int(60 * math.sin(self.time * 20)), 10, 10), (x - 20, y - 8, 40, 17), 3)
        elif a.affixes and _revealed:
            for _ai, _ak in enumerate(k for k in a.affixes if k in D.AFFIXES):
                pygame.draw.ellipse(gl, tuple(c // 2 for c in D.AFFIXES[_ak]['color']),
                                    (x - 17 - _ai * 3, y - 7 - _ai * 2, 34 + _ai * 6, 15 + _ai * 4), 2)
        elif a.faction == 'ally':
            pygame.draw.ellipse(gl, (30, 110, 60), (x - 15, y - 6, 30, 13), 2)
        elif a.target_mark:
            pygame.draw.ellipse(gl, (130, 110, 20), (x - 17, y - 7, 34, 15), 2)
        if not isp and getattr(a,'windup',0)>0:
            _reach=92 if a.weapon and D.WEAPONS[a.weapon]['melee'] else 150
            _ex,_ey=x+math.cos(a.ang)*_reach,y-20+math.sin(a.ang)*_reach*0.72
            if _marker_level() > 0:
                _wp=windup_progress(a)   # echte Laenge statt fester 0.45 s
                pygame.draw.line(gl,(8,10,20),(x,y-20),(_ex,_ey),7)
                pygame.draw.line(gl,(245,248,255),(x,y-20),(_ex,_ey),3)
                pygame.draw.line(gl,(255,70,80),(x,y-20),
                                 (x+(_ex-x)*_wp,y-20+(_ey-(y-20))*_wp),5)
                _ca,_sa=math.cos(a.ang),math.sin(a.ang)
                _px,_py=-_sa,_ca
                pygame.draw.polygon(gl,(245,248,255),
                    [(_ex+_ca*13,_ey+_sa*13),(_ex-_ca*7+_px*9,_ey-_sa*7+_py*9),
                     (_ex-_ca*7-_px*9,_ey-_sa*7-_py*9)])
                pygame.draw.polygon(gl,(255,70,80),
                    [(_ex+_ca*8,_ey+_sa*8),(_ex-_ca*4+_px*5,_ey-_sa*4+_py*5),
                     (_ex-_ca*4-_px*5,_ey-_sa*4-_py*5)])
            else:
                _wk=min(1.0,a.windup/0.45)
                pygame.draw.line(gl,(int(120*_wk),18,24),(x,y-20),(_ex,_ey),5)
                pygame.draw.circle(gl,(int(180*_wk),30,40),(_ex,_ey),5+int(4*_wk),2)
        bob = -abs(math.sin(a.anim*1.7))*2.0 if a.moving else math.sin(self.time*2.2+a.x*0.01)*0.7
        lean = max(-3.0,min(3.0,getattr(a,'vx',0.0)*0.012)) if isp else 0.0
        # Squash & stretch: weight you can read at a glance, feet stay planted.
        _sq=math.sin(a.anim*3.4)*0.045 if a.moving else math.sin(self.time*2.2+a.x*0.01)*0.012
        if isp and getattr(a, 'sneaking', False):
            _sq -= 0.22   # geduckt: sichtbar kleiner, Fuesse bleiben unten
        if abs(_sq)>0.004 and alpha==255:
            spr=pygame.transform.scale(spr,(max(8,int(sw*(1-_sq*0.7))),max(8,int(sh_*(1+_sq))))); sw,sh_=spr.get_size()
        bx, by = x - sw // 2 + lean, y - sh_ + 4 - hover + bob
        if a.psycho:
            bx += random.randint(-2, 2)
        # weapon behind when facing up
        wdraw = None
        if wkey and wkey != 'fist':
            ang = a.ang
            if a.swing > 0:
                w = D.WEAPONS[a.swing_key]
                half = math.radians(w['arc']) / 2
                ang = a.ang - half + (1 - a.swing / 0.16) * 2 * half
            wr = gfx.weapon_rot(wkey, ang)
            if wr:
                _rec=getattr(a,'_recoil_t',0.0); _rk=max(0.0,_rec)/0.09*4.0 if isp else 0.0
                hx, hy = x + math.cos(ang) * (9-_rk), y - 22 - hover + bob + math.sin(ang) * (6-_rk*0.6)
                wdraw = (wr, hx, hy, gfx.weapon_rot(wkey, ang, True))
        if wdraw and fac == 'up' and alpha == 255:
            fr.blit(wdraw[0][0], (wdraw[1] - wdraw[0][1][0], wdraw[2] - wdraw[0][1][1]))
        if isp and getattr(a,'dodge_t',0)>0:
            for _gi in (3,2,1):
                _ghost=spr.copy(); _ghost.set_alpha(42*_gi); fr.blit(_ghost,(bx-getattr(a,'vx',0)*0.035*_gi,by-getattr(a,'vy',0)*0.03*_gi))
            pygame.draw.line(gl,tuple(int(c*0.55) for c in a.color),(x-getattr(a,'vx',0)*0.12,y-18-getattr(a,'vy',0)*0.1),(x,y-18),3)
        if alpha < 255:
            spr = spr.copy()
            spr.set_alpha(alpha)
        fr.blit(spr, (bx, by))
        if a.flash > 0:
            wh = gfx.hero_white(a.brother, a.cls, fac, frame) if isp else gfx.char_white(a.kind, fac, frame)
            fr.blit(wh, (bx, by))
        elif glow_s is not None and alpha == 255:
            gl.blit(glow_s, (bx, by))
        if a.freeze > 0:
            ice = pygame.Rect(bx + sw // 2 - 16, by + sh_ - 56, 32, 54)
            pygame.draw.rect(gl, (50, 90, 130), ice, 0, 6)
            pygame.draw.rect(fr, (200, 235, 255), ice, 2, 6)
        if wdraw and (fac != 'up' or alpha < 255) and alpha > 60:
            fr.blit(wdraw[0][0], (wdraw[1] - wdraw[0][1][0], wdraw[2] - wdraw[0][1][1]))
            if wdraw[3]:
                gl.blit(wdraw[3][0], (wdraw[1] - wdraw[3][1][0], wdraw[2] - wdraw[3][1][1]))
        if a.swing > 0:
            w = D.WEAPONS[a.swing_key]
            reach = w['reach'] + a.r
            half = math.radians(w['arc']) / 2
            pts = []
            for i in range(7):
                an = a.ang - half + i / 6 * 2 * half
                pts.append((x + math.cos(an) * reach, y - 18 + math.sin(an) * reach * 0.9))
            col = tuple(int(c * a.swing / 0.16) for c in w['color'])
            pygame.draw.lines(gl, col, False, pts, 4)
        if a.burn > 0 and random.random() < 0.5:
            pygame.draw.circle(gl, (255, 140, 40), (x + random.randint(-8, 8), y - 20 - random.randint(0, 24)), 3)
        # santa hats at christmas :)
        if not isp and a.hat and self.xmas:
            ht = gfx.head_top(a.kind)
            if ht and fac != 'up':
                hs = gfx.hat_santa()
                fr.blit(hs, (bx + ht[0] - hs.get_width() // 2, by + ht[1] - hs.get_height() + 5))
        # ---- ui bits above the head
        z, sox = v.z, v.sox
        _ux, _uy = self.proj_ui(v, a.x, by + cy - 6)
        ux, uy = int(_ux), int(_uy)
        if isp:
            if a.has('drone'):
                ds, dg = _drone_sprite(a.color)
                dpx, dpy = _drone_pos(self, a)
                hov = 44 + math.sin(self.time * 5.0 + a.idx * 1.7) * 3
                dsh = gfx.shadow(14, 6)
                fr.blit(dsh, (dpx - cx - 7, dpy - cy - 3))
                fr.blit(ds, (dpx - cx - 11, dpy - cy - hov - 7))
                gl.blit(dg, (dpx - cx - 11, dpy - cy - hov - 7))
            m = gfx.marker('p%d' % (a.idx + 1))
            ui.blit(m, (ux - 12, uy - 22 + math.sin(self.time * 4 + a.idx) * 2))
            if a.acd <= 0 and a.acd > -0.3:
                pass
        else:
            _ml = _marker_level()
            _mk = None
            if _ml > 0:
                # Tarnung bleibt Tarnung: wer fast unsichtbar ist, bekommt
                # kein verräterisches Zeichen, außer er greift gerade an
                # oder wurde getroffen.
                if alpha >= 110 or getattr(a, 'windup', 0) > 0 or a.flash > 0:
                    try:
                        _hostile = bool(a.hostile_to_players(self))
                    except Exception:
                        _hostile = False
                    _mk = actor_marker_kind(a, _hostile)
                if _mk:
                    _my = uy - 34 - (14 if a.alert_mark > 0 or a.state == 'search'
                                     or suspicion_label(a) else 0)
                    draw_actor_marker(ui, ux, _my, _mk,
                                      scale=max(0.85, min(1.3, z)),
                                      progress=windup_progress(a))
                    if a.target_mark:
                        for _sx, _sy, _dx, _dy in ((-1,-1,1,1),(1,-1,-1,1),(-1,1,1,-1),(1,1,-1,-1)):
                            _cx, _cy = ux + _sx * 17, _my + _sy * 17
                            pygame.draw.line(ui, (245,248,255), (_cx,_cy), (_cx + _dx*8,_cy), 3)
                            pygame.draw.line(ui, (245,248,255), (_cx,_cy), (_cx,_cy + _dy*8), 3)
                    if _ml >= 2 and not (a.psycho or a.affixes or a.target_mark):
                        # Text nur, wo er hilft und nicht alles zuschreibt:
                        # Zivilisten nur in der Nähe eines Bruders.
                        if _mk != 'civil' or self.near_player(a.x, a.y, 300):
                            _lab = text_surf(ACTOR_MARKER_LABELS[_mk], 11,
                                             (245, 248, 255))
                            _lx = max(sox + 2, min(sox + int(v.vw * z) - _lab.get_width() - 2,
                                                   ux - _lab.get_width() // 2))
                            ui.fill((8, 12, 24, 190), (_lx - 3, _my - 27,
                                                       _lab.get_width() + 6, _lab.get_height() + 2))
                            ui.blit(_lab, (_lx, _my - 26))
            if a.hp < a.maxhp and not a.boss and _revealed:
                wbar = 30
                ui.fill((0, 0, 0, 180), (ux - wbar // 2 - 1, uy - 1, wbar + 2, 6))
                ui.fill((255, 70, 70) if a.faction != 'ally' else (90, 255, 140), (ux - wbar // 2, uy, int(wbar * max(0, a.hp) / a.maxhp), 4))
                if _ml > 0 and _mk:
                    # Balkenform sagt die Seite auch ohne Rot/Grün:
                    # Raute links = feindlich, Haken = verbündet,
                    # Quadrat = neutral, Punkt = Zivil.
                    _bx, _by = ux - wbar // 2 - 8, uy + 2
                    if _mk in ('hostile', 'elite', 'danger'):
                        pygame.draw.polygon(ui, (245,248,255),
                            [(_bx,_by-5),(_bx+4,_by),(_bx,_by+5),(_bx-4,_by)], 2)
                    elif _mk == 'ally':
                        pygame.draw.lines(ui, (245,248,255), False,
                            [(_bx-4,_by),(_bx-1,_by+3),(_bx+5,_by-4)], 2)
                    elif _mk == 'neutral':
                        pygame.draw.rect(ui, (245,248,255), (_bx-4,_by-4,8,8), 2)
                    else:
                        pygame.draw.circle(ui, (245,248,255), (_bx,_by), 3)
                if a.shield > 0:
                    ui.fill((110, 170, 255), (ux - wbar // 2, uy - 3, int(wbar * a.shield / max(1, a.shield_max)), 2))
            if a.sleep > 0 and _revealed:   # Schlaf zuerst: er entscheidet ueber x2/aufwecken
                s = text_surf('z Z z', 12, (160, 255, 160))
                ui.blit(s, (ux - s.get_width() // 2, uy - 18))
            elif suspicion_label(a) and _revealed:
                ui.blit(gfx.marker('question'), (ux - 12, uy - 30))
            elif a.alert_mark > 0 and _revealed:
                ui.blit(gfx.marker('alert'), (ux - 12, uy - 30))
            elif a.state == 'search' and not a.boss and _revealed:
                ui.blit(gfx.marker('question'), (ux - 12, uy - 30))
            _intel = _status_secs(getattr(a, 'intel_mark_t', 0.0))
            if _intel > 0:
                _ix, _iy = ux, uy - 52
                pygame.draw.polygon(ui, (170, 240, 255),
                    [(_ix, _iy - 7), (_ix + 6, _iy), (_ix, _iy + 7),
                     (_ix - 6, _iy)], 2)
                _is = text_surf('INTEL %ds' % int(_intel + 0.999),
                                10, (170, 240, 255))
                ui.blit(_is, (ux - _is.get_width() // 2, _iy - 20))
            _stlab = status_label(a) if _revealed else ''
            if _stlab:
                s = text_surf(_stlab, 11, (255, 205, 150))
                _sx = max(sox + 2, min(sox + int(v.vw * z) - s.get_width() - 2,
                                       ux - s.get_width() // 2))
                ui.fill((8, 12, 24, 180), (_sx - 3, uy + 8, s.get_width() + 6, s.get_height() + 2))
                ui.blit(s, (_sx, uy + 9))
            _td_hint = next((q.takedown_hint for q in self.players
                             if getattr(q, 'takedown_hint', None)
                             and q.takedown_hint[0] is a), None)
            if _td_hint and _revealed:
                s = text_surf(takedown_label(_td_hint[1], _td_hint[2],
                                             _td_hint[3]),
                              11, (170, 240, 255))
                _sx = max(sox + 2, min(sox + int(v.vw * z)
                                       - s.get_width() - 2,
                                       ux - s.get_width() // 2))
                ui.fill((8, 12, 24, 190), (_sx - 3, uy + 24,
                                           s.get_width() + 6,
                                           s.get_height() + 2))
                ui.blit(s, (_sx, uy + 25))
            if a.psycho or a.target_mark or (a.affixes and _revealed):
                nm = a.name if (a.psycho or a.target_mark) else affix_label(a)
                _known = [k for k in a.affixes if k in D.AFFIXES]
                col = (255, 60, 60) if a.psycho else (255, 220, 90) if a.target_mark else \
                    (D.AFFIXES[_known[0]]['color'] if _known else (255, 255, 255))
                s = text_surf(nm, 11, col)
                ui.blit(s, (ux - s.get_width() // 2, uy - 14 - (16 if a.alert_mark > 0 else 0)))
            if a.bark and _revealed:
                s = text_surf(a.bark[0], 12, (235, 240, 255))
                bx2 = max(sox + 4, min(sox + int(v.vw * z) - s.get_width() - 4, ux - s.get_width() // 2))
                ui.fill((8, 12, 24, 170), (bx2 - 3, uy - 36, s.get_width() + 6, s.get_height() + 2))
                ui.blit(s, (bx2, uy - 35))
            if a.windup > 0 and a.weapon and not D.WEAPONS[a.weapon]['melee']:
                pygame.draw.circle(gl, (255, 60, 60), (x + math.cos(a.ang) * 20, y - 22 - hover + math.sin(a.ang) * 20), 4)

    def draw_overlay(self, ui):
        """screen-space extras drawn by the game itself: crosshair, minimap, big map"""
        cs = self.__dict__.get('_cs') or {}
        # --- whose half is whose: thin strip in the brother's colour while split, frame glow + name tag when it splits
        if self.split and len(self.views) == 2:
            try:
                e = max(0.0, min(1.0, getattr(self, 'split_a', 1.0)))
                ct = self.total_time - cs.get('cue', -99.0)
                hw = W // 2
                for v in self.views:
                    if not 0 <= v.vid < len(self.players):
                        continue
                    p = self.players[v.vid]
                    col = p.color
                    x0 = int(v.sox)
                    ui.fill((col[0], col[1], col[2], int(225 * e)), (x0 + (2 if v.side == 1 else 0), 0, hw - 2, 4))
                    ui.fill((4, 6, 14, int(150 * e)), (x0 + (2 if v.side == 1 else 0), 4, hw - 2, 1))
                    if 0.0 <= ct < 1.6:
                        f = min(1.0, ct / 0.15) * min(1.0, (1.6 - ct) / 0.55)
                        al = int(255 * f)
                        for s, (ox_, oy_) in _cue_frame(hw, H, col):
                            s.set_alpha(al)
                            ui.blit(s, (x0 + ox_, oy_))
                        tg = _cue_tag(p.name, col)
                        tg.set_alpha(al)
                        ty = 250 if getattr(self, 'banner_t', 9.0) < 3.6 else 128      # below the floor banner
                        ui.blit(tg, (x0 + hw // 2 - tg.get_width() // 2, ty - int(10 * (1.0 - min(1.0, ct / 0.15)))))
            except Exception:
                pass
        # --- crosshair (mouse) / aim marker (gamepad): thick, dark outline, centre dot, in the brother's colour
        bigx = _opt('cross', 'normal') == 'big'
        for p in self.players:
            if p.downed:
                continue
            inp = self.mgr.get(p.dev)
            if inp.mouse is not None:
                mx, my = inp.mouse
                s = _cross_sprite(p.color, bigx, False)
            else:
                zz = self.views[0].z if self.views else 1.0
                mx, my = p.sx + math.cos(p.ang) * 110 * zz, p.sy - 22 + math.sin(p.ang) * 110 * zz
                s = _cross_sprite(p.color, bigx, True)
            ui.blit(s, (int(mx) - s.get_width() // 2, int(my) - s.get_height() // 2))
            if getattr(inp, 'cam_pan', False):   # Schwenk sichtbar: Ring ums Fadenkreuz, Blickrichtung als Strich
                pygame.draw.circle(ui, (170, 230, 255), (int(mx), int(my)), 16, 2)
                _pan = getattr(self, 'cam_pan', (0.0, 0.0))
                if math.hypot(_pan[0], _pan[1]) > 8:
                    _a = math.atan2(_pan[1], _pan[0])
                    pygame.draw.line(ui, (170, 230, 255), (int(mx), int(my)),
                                     (int(mx + math.cos(_a) * 26), int(my + math.sin(_a) * 26)), 3)
        big = any(self.mgr.get(p.dev).map_p for p in self.players)
        if big:
            self.show_map = not getattr(self, 'show_map', False)
        # --- short note after a zoom change
        nt = (pygame.time.get_ticks() - cs.get('note', -9999)) / 1000.0
        if 0 <= nt < 1.6:
            s = text_surf('Zoom %.2f×' % self.zoom, 15, (160, 230, 255))
            bx, by = W // 2 - s.get_width() // 2, 52
            ui.fill((8, 12, 24, 200), (bx - 10, by - 4, s.get_width() + 20, s.get_height() + 8))
            pygame.draw.rect(ui, (60, 180, 220), (bx - 10, by - 4, s.get_width() + 20, s.get_height() + 8), 1)
            ui.blit(s, (bx, by))
        # --- 'Nie geteilt': a small arrow where a brother is held back at the edge of the shared picture
        for p in self.players:
            if self.total_time - cs.get('edge', {}).get(p.idx, -9) < 0.4 and self.views:
                o = self.other(p) if len(self.players) == 2 else None
                if o is not None:
                    a = math.atan2(o.sy - p.sy, o.sx - p.sx)
                    ex, ey = p.sx + math.cos(a) * 46, p.sy - 22 + math.sin(a) * 46
                    pygame.draw.polygon(ui, p.color, [(ex + math.cos(a) * 12, ey + math.sin(a) * 12),
                                                      (ex + math.cos(a + 2.4) * 9, ey + math.sin(a + 2.4) * 9),
                                                      (ex + math.cos(a - 2.4) * 9, ey + math.sin(a - 2.4) * 9)])
        mini = self.world.minimap()
        blink = int(self.time * 3) % 2
        showbig = getattr(self, 'show_map', False)
        if showbig:
            # Platz fuer Titel oben, Legende unten und HUD-Panels lassen:
            # die Karte darf nie unter den Spieler-Panels verschwinden.
            sc = min(5, int(min(1000 / mini.get_width(), 360 / mini.get_height()) * 2) / 2) or 1
            mw, mh = int(mini.get_width() * sc), int(mini.get_height() * sc)
            mx, my = (W - mw) // 2, max(58, (H - 170 - mh) // 2)
            ui.fill((2, 4, 10, 205), (0, 0, W, H))
            ui.fill((0, 0, 0, 150), (mx - 14, my - 42, mw + 28, mh + 122))
            for _yy in range(mh + 116):
                _k = _yy / max(1, mh + 115)
                ui.fill((int(16-7*_k), int(22-9*_k), int(40-16*_k), 246), (mx - 18, my - 48 + _yy, mw + 36, 1))
            ui.fill((255,255,255,36), (mx - 17, my - 47, mw + 34, 1))
            pygame.draw.rect(ui, (80, 220, 255), (mx - 18, my - 48, mw + 36, mh + 116), 1)
            pygame.draw.rect(ui, (255, 70, 200), (mx - 18, my + mh + 66, mw + 36, 2))
            ui.blit(pygame.transform.scale(mini, (mw, mh)), (mx, my))
            pygame.draw.rect(ui, (120, 230, 255), (mx - 1, my - 1, mw + 2, mh + 2), 1)
            s = text_surf(self.level_name, 22, (240, 248, 255))
            ui.blit(s, (mx, my - 38))
            s = text_surf('KARTE  ·  M / Back: schließen', 13, (150, 220, 255))
            ui.blit(s, (mx + mw - s.get_width(), my - 34))
            k = sc * 2 / T
            # places with icons + legend
            seen = []
            for r in self.world.rooms:
                kind = r.get('place') or r.get('kind')
                if not kind or kind in ('home', 'secret'):
                    continue
                ic = _MAP_ICONS.get(kind)
                if ic is None:
                    ic = (str(kind)[:1].upper(), (170, 180, 205), str(kind).capitalize())
                if kind not in seen:
                    seen.append(kind)
                rx, ry, rw, rh = r['rect']
                _map_icon(ui, mx + (rx + rw / 2) * T * k, my + (ry + rh / 2) * T * k, ic[0], ic[1])
            vend = False
            for p in self.props:
                if p.kind in ('vending', 'atm') and not p.dead:
                    vend = True
                    ui.fill((255, 150, 60), (mx + p.x * k - 2, my + p.y * k - 2, 4, 4))
            _map_icon(ui, mx + self.exit[0] * k, my + self.exit[1] * k, '↑' if self.exit_open or blink else ' ',
                      (90, 255, 120) if self.exit_open else (60, 150, 80), 9)
            lx, ly = mx, my + mh + 10
            leg = [('↑', (90, 255, 120), 'Aufzug' if self.exit_open else 'Aufzug (noch zu)'), ('!', (255, 220, 60), 'Auftrag')]
            leg += [_MAP_ICONS.get(kd) or (str(kd)[:1].upper(), (170, 180, 205), str(kd).capitalize()) for kd in seen]
            if vend:
                leg.append(('·', (255, 150, 60), 'Automat'))
            for ch, col, name in leg:
                s = text_surf(name, 12, (200, 210, 230))
                if lx + 20 + s.get_width() > mx + mw + 4:
                    if ly > my + mh + 50:
                        break
                    lx, ly = mx, ly + 20
                ui.fill((10, 16, 32, 220), (lx - 3, ly - 2, 27 + s.get_width(), 20))
                _map_icon(ui, lx + 7, ly + 8, ch, col)
                ui.blit(s, (lx + 18, ly))
                lx += 30 + s.get_width()
        else:
            mw, mh = mini.get_width(), mini.get_height()
            mx, my = W - mw - 12, 64
            if self.split:
                mx = W // 2 + 10
                my = 8
            ms = cs.get('mini_s')
            if ms is None or ms.get_size() != mini.get_size():
                ms = cs['mini_s'] = mini.copy() if not cs else pygame.Surface(mini.get_size())
            if cs:
                ms.blit(mini, (0, 0))
            fa = self._hud_fade('mini', (mx, my, mw, mh))       # never hide a brother / the lift / a target
            ms.set_alpha(int(190 * fa))
            ui.blit(ms, (mx, my))
            pygame.draw.rect(ui, (60, 180, 220, int(255 * fa)), (mx - 1, my - 1, mw + 2, mh + 2), 1)
            k = 2 / T
            ex, ey = mx + self.exit[0] * k, my + self.exit[1] * k
            if self.exit_open:
                pygame.draw.rect(ui, (10, 40, 20), (ex - 5, ey - 5, 11, 11))
                pygame.draw.rect(ui, (90, 255, 120), (ex - 4, ey - 4, 9, 9), 0 if blink else 2)
            else:
                pygame.draw.rect(ui, (60, 150, 80), (ex - 3, ey - 3, 7, 7), 1)
        for o in self.objectives:
            if not getattr(o, 'dead', False):
                ox_, oy_ = mx + o.x * k, my + o.y * k
                if showbig:
                    _map_icon(ui, ox_, oy_, '!', (255, 220, 60) if blink else (190, 150, 30), 8)
                else:
                    pygame.draw.rect(ui, (40, 30, 0), (ox_ - 4, oy_ - 4, 8, 8))
                    pygame.draw.rect(ui, (255, 220, 60), (ox_ - 3, oy_ - 3, 6, 6), 0 if blink else 1)
        if self.secret_shown and not self.secret_found:
            for r in self.world.rooms:
                if r.get('kind') == 'secret':
                    rx, ry, rw, rh = r['rect']
                    pygame.draw.rect(ui, (255, 120, 220), (mx + rx * T * k, my + ry * T * k, rw * T * k, rh * T * k), 1)
        for n in self.active:
            if n.psycho or (n.state == 'combat' and n.faction != 'ally'):
                ui.fill((255, 60, 60), (mx + n.x * k - 1, my + n.y * k - 1, 2, 2))
        for p in self.players:
            pygame.draw.circle(ui, (0, 0, 0), (mx + p.x * k, my + p.y * k), 5 if showbig else 4)
            pygame.draw.circle(ui, p.color, (mx + p.x * k, my + p.y * k), 4 if showbig else 3)

    def _hud_fade(self, key, rect):
        """opacity factor (1.0 .. 0.4, eased) for the HUD panel 'key' at screen rect: fades while a brother, the open
        lift or a mission target is underneath it (A)"""
        cs = self.__dict__.get('_cs')
        if cs is None or not self.views:
            return 1.0
        x0, y0, x1, y1 = rect[0] - 14, rect[1] - 6, rect[0] + rect[2] + 14, rect[1] + rect[3] + 46
        hit = False
        for p in self.players:                           # p.sx / p.sy = his feet on screen; the body is above
            if x0 < p.sx < x1 and y0 < p.sy - 10 < y1 + 10:
                hit = True
                break
        if not hit:
            pts = [(o.x, o.y) for o in self.objectives if not getattr(o, 'dead', False)]
            if self.exit_open:
                pts.append((self.exit[0], self.exit[1]))
            for v in self.views:
                z = v.z
                sx1 = v.sox + v.vw * z
                for wx, wy in pts:
                    sx, sy = (wx - v.camx) * z + v.sox, (wy - v.camy) * z
                    if v.sox <= sx < sx1 and x0 < sx < x1 and y0 < sy - 10 < y1 + 10:
                        hit = True
                        break
                if hit:
                    break
        fd = cs.setdefault('fade', {})
        cur, last = fd.get(key, (1.0, -1.0))
        now = self.total_time
        dt = max(0.0, min(0.1, now - last))               # (paused: the picture stands still, so does the fade)
        tgt = 0.4 if hit else 1.0
        cur += max(-dt * 4.0, min(dt * 4.0, tgt - cur))
        fd[key] = (cur, now)
        return cur

    def hud(self):
        _bigmap = getattr(self,'show_map',False)
        ps = []
        for p in self.players:
            gun = p.gun
            _gun2 = p.guns[1 - p.gi] if len(p.guns) > 1 else None
            g2 = _gun2['key'] if _gun2 else None
            _ginfo = gun_state(gun, getattr(p, 'reload_t', 0.0),
                               getattr(p, 'reload_max', 0.0),
                               getattr(p, 'shot_t', 9.0)) if gun else None
            _g2info = gun_state(_gun2) if _gun2 else None
            buffs = status_chips(p)   # negative Status zuerst, sonst verdraengen Buffs sie
            _exp = self.light_exposure(p.x, p.y)
            buffs.append((light_label(_exp), None, _exp))
            _dcd = max(0.0, float(getattr(p, 'distract_cd', 0.0) or 0.0))
            buffs.append(('Flasche', int(math.ceil(_dcd)) if _dcd > 0 else None,
                          max(0.0, min(1.0, 1.0 - _dcd / D.BAL['distract_cd']))))
            for _bn, _bt, _bm, _bd in (('Glühwein', p.buff_wine, getattr(p, 'buff_wine_max', 0.0), 20.0),
                                       ('Stim', p.buff_stim, getattr(p, 'buff_stim_max', 0.0), 15.0),
                                       ('Getarnt', p.cloak, getattr(p, 'cloak_max', 0.0), 6.0)):
                if _bt > 0:
                    _bmax = max(float(_bt), float(_bm or 0.0), _bd if not _bm else 0.0)
                    buffs.append((_bn, int(math.ceil(_bt)), max(0.0, min(1.0, _bt / _bmax))))
            _gw = D.WEAPONS.get(gun['key'], {}) if gun else {}
            _charge = None
            if gun and _gw.get('special') in ('spinup', 'rail') and getattr(p, 'spin', 0.0) > 0:
                _ct = D.BAL['spinup_s'] if _gw['special'] == 'spinup' else D.BAL['rail_charge']
                _charge = max(0.0, min(1.0, p.spin / max(0.01, _ct)))
            _mw = D.WEAPONS.get(p.melee, {})
            _saw = None
            if _mw.get('special') == 'saw' and (getattr(p, 'saw_heat', 0.0) > 0 or getattr(p, 'saw_lock', 0.0) > 0):
                _saw = {'heat': max(0.0, min(1.0, p.saw_heat)),
                        'lock': max(0.0, min(1.0, p.saw_lock / max(0.01, D.BAL['saw_lock_s'])))}
            _ab_s, _ab_f = ability_seconds(p)
            try:
                from stadtleben import waerme_hud as _waerme_hud
                _wh = _waerme_hud(getattr(p, 'waerme', 82.0), getattr(p, 'waerme_rate', 0.0),
                                  getattr(p, 'waerme_quelle', ''),
                                  getattr(getattr(self, 'stadtleben', None), 'warmth', None))
            except Exception:
                _wh = None
            _qh = self.quickhack_preview(p) if p.cls == 'hacker' and not _bigmap else None
            _ab = ability_preview(self, p) if not _bigmap else None
            _di = downed_hud(self, p)
            _sh, _sh_max, _sh_delay, _sh_charge = shield_hud(p, self.time)
            ps.append({'name': p.name, 'brother': p.brother, 'cls': p.cls, 'color': gfx.class_color(p.cls), 'hp': p.hp, 'maxhp': p.maxhp,
                       'shield': _sh, 'shield_max': _sh_max, 'shield_delay': _sh_delay,
                       'shield_delay_frac': max(0.0, min(1.0, 1.0 - _sh_delay / max(0.01, float(D.BAL['shield_delay'])))) if _sh_delay > 0 else 0.0,
                       'shield_charging': _sh_charge,
                       'gun': gun['key'] if gun else None, 'ammo': gun['ammo'] if gun else None, 'gun2': g2,
                       'gun_info': _ginfo, 'gun2_info': _g2info,
                       'mag': _ginfo['mag'] if _ginfo else None,
                       'magsize': _ginfo['magsize'] if _ginfo else None,
                       'reload': _ginfo['reload_frac'] if _ginfo else 0.0,
                       'reload_s': _ginfo['reload_s'] if _ginfo else 0.0,
                       'charge_s': (max(0.0, (D.BAL['spinup_s'] if _gw.get('special') == 'spinup'
                                              else D.BAL['rail_charge']) - p.spin)
                                    if _charge is not None else None),
                       'melee': p.melee, 'charge': _charge, 'saw': _saw,
                       'dodge': 1.0 if p.dodge_cd <= 0 else max(0.0, min(1.0, 1 - p.dodge_cd / max(0.01, getattr(p, 'dodge_cd_max', 0.9) or 0.9))),
                       'melee_cd': 1.0 if p.melee_cd <= 0 else max(0.0, min(1.0, 1 - p.melee_cd / max(0.01, getattr(p, 'melee_cd_max', 0.0) or 0.01))),
                       'dash_win': max(0.0, getattr(p, 'dash_win', 0.0)),
                       'item': p.item_sel, 'item_count': p.items.get(p.item_sel, 0) if p.item_sel else 0,
                       'item_info': item_preview(p, p.item_sel) if p.item_sel else None,
                       'ability': _ab_f, 'ability_s': _ab_s,
                       'ability_info': _ab,
                       'ability_name': _ab['text'] if _ab else p.cdef['aname'],
                       'ram': _qh['ram'] if _qh else None,
                       'quickhack': ({k: _qh[k] for k in ('state', 'kind', 'label', 'cost', 'missing',
                                                           'affordable', 'alarm', 'counter', 'loud')}
                                     if _qh else None),
                       'mods': p.mods, 'downed': p.downed, 'solo': self.solo, 'continues': self.continues,
                       'waerme': getattr(p, 'waerme', 82.0), 'waerme_info': _wh,
                       'downed_info': _di, 'revive_frac': _di['frac'] if _di else 0.0, 'buffs': buffs})
        boss = boss_hud(self) if not _bigmap else None
        banner = None
        if self.banner_t < 4.0:
            banner = ('Ebene %d - %s' % (self.floor, C.DISTRICTS[self.district][0]), self.level_name, self.banner_t)
        fade = {}
        try:
            seat = _seat_order(self.players)
            for slot in range(min(2, len(ps))):
                x0 = 12 if slot == 0 else W - 12 - 344
                fade['p%d' % seat[slot]] = self._hud_fade('p%d' % slot, (x0, H - 12 - 146, 344, 146))
            nm = len(self.missions)
            if nm or self.exit_open:
                fade['missions'] = self._hud_fade('missions', (12, 12, 340, 76 + 38 * nm))
        except Exception:
            seat = (0, 1)
        _mhc = getattr(self, '_mission_hud_cache', None)
        if _mhc is not None and abs(self.time - _mhc[0]) < 0.25 and _mhc[1] == len(self.missions):
            _mh = _mhc[2]
        else:
            _mh = mission_hud(self)
            self._mission_hud_cache = (self.time, len(self.missions), _mh)
        return {'seat': seat, 'fade': fade, 'pcolors': [p.color for p in self.players],
                'players': ps, 'credits': self.credits, 'continues': self.continues, 'floor': self.floor,
                'district': C.DISTRICTS[self.district][0], 'level_name': self.level_name,
                'missions': [] if _bigmap else _mh['missions'],
                'mission_exit': None if _bigmap else _mh['exit'],
                'exit_open': self.exit_open and not _bigmap, 'boss': boss, 'messages': [] if _bigmap else [(t[0], t[1], t[2]) for t in self.toasts],
                'captions': [] if _bigmap else [(c[0], c[1]) for c in getattr(self, 'captions', [])],
                'weather': self.weather.STATES[self.weather.state]['name'], 'split': self.split, 'banner': None if _bigmap else banner}


# ===================================================================================================== C: savegame
# export_state() / restore_state(): everything a run accumulates (meta.py writes it to savegame.json at every
# campfire). Simple attributes that other modules add to the Game later are saved as 'extra' unless listed here;
# restore sets them BEFORE load_floor(), so anything that is reset per floor simply gets reset again.
_SAVE_SKIP = frozenset((
    'alarm', 'banner_t', 'boss', 'combat_t', 'continues', 'credits', 'district', 'done_t', 'exit_open', 'exit_t', 'flash_v',
    'floor', 'hitstop', 'indoor', 'kills', 'level_name', 'music_cur', 'n_players', 'path_budget', 'power_on',
    'psycho_announced', 'result', 'revive_all_t', 'secret_found', 'secret_shown', 'seed', 'shake_v', 'show_map', 'split',
    'captions', '_caption_last', 'time', 'total_credits', 'total_kills', 'total_time', 'wanted', 'wanted_stars', 'xmas', 'zoom', 'heat', 'split_a'))


def _game_export(self):
    """JSON-ready dict of the run (not of the floor layout: continuing builds a fresh floor)"""
    d = {'floor': int(self.floor), 'seed': int(self.seed), 'n_players': int(self.n_players), 'credits': int(self.credits),
         'continues': int(self.continues), 'total_time': round(float(self.total_time), 1), 'total_kills': int(self.total_kills),
         'total_credits': int(self.total_credits), 'heat': int(getattr(self, 'heat', 0) or 0), 'wanted_state': getattr(getattr(self,'events',None),'export_wanted',lambda: None)(),
         'run_stats': getattr(self, 'run_stats', None), 'players': [p.export_state() for p in self.players],
         'no_offer': sorted(int(f) for f in getattr(self, 'no_offer', ()) if isinstance(f, int))}
    extra = {}
    for k, v in self.__dict__.items():
        if k in _SAVE_SKIP or k.startswith('_') or k.endswith(('_t', '_cd')):
            continue
        if isinstance(v, (bool, int, float, str)):
            extra[k] = v
    d['extra'] = extra
    return d


def _game_restore(self, state):
    """put a saved run back into this (freshly created) Game and build its floor. The players of this Game must have
    been created with the saved brother / class (meta.continue_game does that); the devices are the new ones."""
    def num(key, default):
        v = state.get(key, default)
        return v if isinstance(v, (int, float)) and not isinstance(v, bool) else default
    self.credits = max(0, int(num('credits', self.credits)))
    self.continues = max(0, min(int(getattr(self,'chips_max',getattr(D, 'CHIPS_MAX', 2))), int(num('continues', self.continues))))
    try:                                  # B6: floors replayed after a setback (no second implant at their campfire)
        self.no_offer = set(int(f) for f in (state.get('no_offer') or ()) if isinstance(f, int) and not isinstance(f, bool))
    except Exception:
        self.no_offer = set()
    self.total_time = float(num('total_time', 0.0))
    self.total_kills = int(num('total_kills', 0))
    self.total_credits = int(num('total_credits', 0))
    if isinstance(state.get('run_stats'), dict):
        self.run_stats = state['run_stats']
    for k, v in (state.get('extra') or {}).items():
        if isinstance(k, str) and k not in _SAVE_SKIP and not k.startswith('_') and isinstance(v, (bool, int, float, str)):
            setattr(self, k, v)
    for p, d in zip(self.players, state.get('players') or []):
        if isinstance(d, dict):
            try:
                p.restore_state(d)
            except Exception as e:
                print('savegame: player not fully restored: %r' % (e,))
    if isinstance(state.get('wanted_state'), dict):
        self._restore_wanted = state['wanted_state']
    floor = max(1, min(C.TOTAL_FLOORS, int(num('floor', 1))))
    hp = [p.hp for p in self.players]
    self._floor_entry = None      # Anfangsstand = dieser Spielstand, nicht der frische Start
    self.load_floor(floor)
    for p, h in zip(self.players, hp):
        p.hp = max(1.0, min(p.maxhp, max(h, p.hp)))


Game.export_state = _game_export
Game.restore_state = _game_restore
