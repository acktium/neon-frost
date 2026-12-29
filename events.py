"""NEON FROST - area C: a living world. Event director (vehicles, incidents), wanted stars, services in bars/clinic/
gun shop, lab-tank zombies, weather gameplay. Hooked into Game through attach(game); everything is guarded."""
import math, random
import pygame
import const as C
import data as D
try:
    import events_gangs as EG
except Exception as _e:          # the world works without gangs
    EG = None
    print('events: gangs off', repr(_e))

T = C.TILE
TAU = math.tau
# --- calm pass (players' wish 21:15: "weniger hektisch"): every pacing number of the living world in one place
MAX_ZOMBIES = 6               # clone zombies alive at once
MAX_INFECTIONS = 5            # bitten bodies that rise again, per floor
TANK_HATCH = 3.0              # s between a cracked tank and the clone climbing out (the warning)
TANK_CHAIN = (1, 300, 5.0)    # a broken tank cracks at most N neighbours within px, after s
ALARM_CRACKS_TANK = False     # a house alarm no longer opens tanks: an outbreak is something the brothers trigger
INCIDENT_FIRST = (60, 90)     # s until the first live incident of a floor
INCIDENT_EVERY = (100, 160)   # s between two incidents (only ever ONE at a time)
QUIET_AFTER_FIGHT = 25.0      # nothing new starts while fighting or this long after
MAX_EVENT_COPS = 10           # event police alive at once; calm attack tokens still limit simultaneous fire (W-10)
MAX_LAW = 14                  # all police alive on the floor before another patrol is sent
PATROL_WARN = 8.0             # siren + toast this long before the patrol car arrives
PATROL_RUN = 5.0              # the car itself needs about this long for its last 700 px
PATROL_FIRST = (4, 8)         # + PATROL_WARN = first patrol 12-16 s after the crime
PATROL_EVERY = (55, 85)       # s between patrols while wanted
AMBIENT_PATROL_EVERY = (85, 135)  # visible police presence even without a manhunt
RAID_EVERY = (70, 105)        # announced raids from 3 stars, searching the last known area
STAR_HEAT = (2.0, 5.0, 9.0, 14.0, 20.0, 28.0)  # slow build-up to 6 stars; witnesses matter
STAR_NAMES = ('', 'Streife sucht euch', 'Mehrere Streifen suchen', 'SEK und Razzien', 'Großfahndung', 'Position bekannt', 'MAXTAC: Cyberpsycho-Verdacht')
VEH_SPEED, VEH_SPEED_OUT, VEH_ACCEL = 170, 150, 140      # px/s - the brothers walk 210-265
LANE_REACH = 560              # a patrol car only comes when a street lane is this close to the brothers; otherwise on foot
COLUMN_GAP = 132              # px between two vehicles of a police convoy
LEAVE_TIMEOUT = 30.0          # s the car waits for its crew after the manhunt ended
STRIKE_EVERY = (12.0, 18.0)   # s between lightning strikes in a thunderstorm
STRIKE_WARN = 2.0             # s the ring is on the ground before the bolt
SERVICE = ('barkeeper', 'dj', 'fixer', 'merc', 'streetdoc', 'dealer', 'drunk_santa', 'bouncer', 'armorer')
# --- money that matters (round 3): (base, per floor) credits. Income in play: ~240 on floor 1, ~400 on 3-5, ~550 on 7-10.
PRICE = dict(wine=(30, 6), heal=(40, 10), ammo=(25, 6), plates=(90, 20), gun2=(160, 40), gun3=(380, 60), implant=(600, 70),
             merc=(200, 40), info=(50, 12), keycard=(70, 14), guard=(100, 20), cop=(60, 15), chip=(600, 80), bless=(100, 20))
SLOT_STAKE, SLOT_PLAYS = 25, 8      # gambling machine: stake and plays per floor
BLESS_REVIVE_FRAC = 0.5             # tree blessing: ONE downed brother, this floor only
SLOT_TABLE = ((0.48, 0, 'Niete'), (0.27, 1, 'Einsatz zurück'), (0.18, 2, 'Doppelt!'), (0.06, 4, 'VIERFACH!'), (0.01, 10, 'JACKPOT x10!'))
# Terminal-Hack truth: preview and do_hack share these numbers/targets.
HACK_LOOT_CREDITS = (12, 30)       # only on success, only once per terminal
HACK_FAIL_LOCK_SECONDS = 18.0
HACK_FAIL_TRACE = 25.0
HACK_FAIL_HEAT = 1.2
HACK_TRACE_PER_RISK = 0.35         # trace added before the success roll
HACK_COOLDOWN = {'hacker': 7.0, 'other': 13.0, 'solo_mult': 0.75}
HACK_BLIND_RADIUS, HACK_BLIND_SECONDS = 850.0, 45.0
HACK_DECOY_SECONDS = 35.0
HACK_DOOR_RADIUS, HACK_DOOR_LOCK_SECONDS = 520.0, 25.0
HACK_TURRET_RADIUS = 750.0
# Eine Quelle (data.BAL): Vorschau, Ausfuehrung und Statuszeile lesen dieselbe Dauer.
HACK_TURRET_SECONDS = D.BAL['ally_turret_life']
HACK_DRONE_SECONDS = D.BAL['ally_terminal_drone_life']
HACK_BLACKOUT_RADIUS, HACK_BLACKOUT_SECONDS, HACK_BLACKOUT_STUN = 950.0, 28.0, 2.5
HACK_CELL_RADIUS = 900.0


def _slot_num(value, default=0):
    try:
        v = float(value)
    except Exception:
        return default
    return int(v) if math.isfinite(v) else default


def slot_expected_return():
    """Mean payout per play in credits (24.25 of the 25 Cr stake)."""
    return SLOT_STAKE * sum(ch * mult for ch, mult, _ in SLOT_TABLE)


def slot_net(mult):
    """Profit after the stake, not the gross payout the machine flashes."""
    return SLOT_STAKE * (_slot_num(mult) - 1)


def slot_odds_text():
    """Every outcome with its real chance and net result, before paying."""
    parts = []
    for ch, mult, _word in SLOT_TABLE:
        net = slot_net(mult)
        parts.append('%d%% %s' % (round(ch * 100),
                                  '±0' if net == 0 else '%+d' % net))
    return ', '.join(parts) + ' netto'


def slot_preview(credits, plays_left):
    """Prompt truth for the gambling machine: odds, mean, empty/missing."""
    plays = max(0, _slot_num(plays_left))
    if plays <= 0:
        return 'für diese Ebene leer · Zerstören gibt 0 Cr'
    have = max(0, _slot_num(credits))
    mean_net = slot_expected_return() - SLOT_STAKE
    mean = ('%.2f' % mean_net).replace('.', ',').rstrip('0').rstrip(',')
    # Short enough for one split-screen half: odds, mean, plays, smash.
    if have < SLOT_STAKE:
        return ('fehlen %d Cr (hast %d) · %s · Schnitt %s'
                % (SLOT_STAKE - have, have, slot_odds_text(), mean))
    return ('%s · Schnitt %s · %d Spiele · Zerstören 0'
            % (slot_odds_text(), mean, plays))


def slot_result_text(mult, word):
    """Result with gross payout AND net, so x1 never reads as a win."""
    mult = max(0, _slot_num(mult))
    win, net = SLOT_STAKE * mult, slot_net(mult)
    if mult == 0:
        return '%s · netto %d Cr (Einsatz weg)' % (word, net)
    if net == 0:
        return '%s · netto ±0 Cr' % word
    return '%s · +%d Cr Auszahlung, netto %+d Cr' % (word, win, net)


def bless_preview(credits, price, downed_names=()):
    """Spendenbox-Wahrheit vor dem Zahlen: einmal, 50 %, nur diese Ebene.

    Frueher stand nur 'ein gefallener Bruder steht von selbst auf' da --
    nicht die 50 % Leben, nicht dass der Segen am Ebenenende verfaellt,
    und nicht, dass bei zwei Liegenden nur der erste aufsteht.  Liegt
    schon jemand, wirkt der Kauf sofort statt zu warten.
    """
    have = max(0, _slot_num(credits))
    cost = max(0, _slot_num(price))
    pct = round(BLESS_REVIVE_FRAC * 100)
    names = [str(n) for n in (downed_names or ()) if n]
    if len(names) >= 2:
        wirkung = ('nur %s steht sofort mit %d%% Leben auf, %s bleibt '
                   'liegen' % (names[0], pct, names[1]))
    elif names:
        wirkung = '%s steht sofort mit %d%% Leben auf' % (names[0], pct)
    else:
        wirkung = ('erster gefallener Bruder steht einmal mit %d%% '
                   'Leben auf' % pct)
    note = ('fehlen %d Cr (hast %d)' % (cost - have, have)
            if have < cost else 'danach %d Cr übrig' % (have - cost))
    return '%s · verfällt am Ebenenende · %s' % (wirkung, note)


PLATES_SHIELD, PLATES_CAP = 60, 120
WINE_HEAL, WINE_SECONDS, WINE_DMG_MULT = 25, 30.0, 1.4  # barkeeper: heal cap, buff refresh (no stack), aim wobble while active
SINGER_PRICE, SINGER_HEAL = 10, 12
_cache = {}


def _txt(s, size=12, col=(255, 255, 255)):
    import game as GM
    return GM.text_surf(s, size, col)


# ---------------------------------------------------------------------------------------------- vehicle art
def _vehicle(kind):
    """top-down pixel vehicle heading right; returns {dir: surface}"""
    if kind in _cache:
        return _cache[kind]
    L, Wd = (112, 46) if kind in ('fire', 'van') else (96, 44)
    body, stripe, roof = {'police': ((38, 52, 120), (236, 238, 246), (28, 38, 92)),
                          'ambulance': ((236, 236, 240), (230, 60, 50), (210, 212, 220)),
                          'fire': ((200, 40, 36), (250, 220, 70), (150, 28, 28)),
                          'van': ((26, 30, 44), (90, 150, 255), (16, 18, 28))}[kind]
    s = pygame.Surface((L, Wd), pygame.SRCALPHA)
    pygame.draw.rect(s, (16, 14, 24), (0, 0, L, Wd), 0, 9)
    pygame.draw.rect(s, body, (2, 2, L - 4, Wd - 4), 0, 8)
    pygame.draw.rect(s, stripe, (8, 5, L - 30, 4))
    pygame.draw.rect(s, stripe, (8, Wd - 9, L - 30, 4))
    for wx in (14, L - 30):                                   # wheels peeking out
        pygame.draw.rect(s, (12, 12, 16), (wx, 0, 16, 3))
        pygame.draw.rect(s, (12, 12, 16), (wx, Wd - 3, 16, 3))
    pygame.draw.rect(s, roof, (16, 10, L - 46, Wd - 20), 0, 4)
    pygame.draw.rect(s, (70, 120, 160), (L - 30, 8, 10, Wd - 16), 0, 3)       # windshield
    pygame.draw.rect(s, (150, 210, 240), (L - 28, 10, 3, Wd - 20))
    pygame.draw.rect(s, (40, 70, 100), (10, 10, 5, Wd - 20), 0, 2)            # rear window
    pygame.draw.rect(s, (255, 240, 190), (L - 5, 6, 3, 7))
    pygame.draw.rect(s, (255, 240, 190), (L - 5, Wd - 13, 3, 7))
    pygame.draw.rect(s, (200, 30, 30), (2, 6, 2, 7))
    pygame.draw.rect(s, (200, 30, 30), (2, Wd - 13, 2, 7))
    if kind == 'ambulance':
        pygame.draw.rect(s, (230, 60, 50), (34, 19, 16, 6))
        pygame.draw.rect(s, (230, 60, 50), (39, 14, 6, 16))
    elif kind == 'fire':
        for i in range(6):                                   # ladder on the roof
            pygame.draw.rect(s, (190, 194, 204), (20 + i * 9, 16, 2, 14))
        pygame.draw.rect(s, (190, 194, 204), (18, 15, 58, 2))
        pygame.draw.rect(s, (190, 194, 204), (18, 29, 58, 2))
    elif kind == 'van':
        pygame.draw.rect(s, (60, 70, 96), (22, 14, 46, Wd - 28), 0, 3)       # roof hatch
        for i in range(3):
            pygame.draw.rect(s, (200, 220, 255), (28 + i * 13, 20, 8, 6))
    else:
        pygame.draw.rect(s, (236, 238, 246), (30, 18, 22, 8), 0, 2)
    pygame.draw.rect(s, (30, 30, 40), (L - 48, 14, 6, Wd - 28))               # light bar
    out = {(1, 0): s, (-1, 0): pygame.transform.flip(s, True, False),
           (0, 1): pygame.transform.rotate(s, -90), (0, -1): pygame.transform.rotate(s, 90)}
    _cache[kind] = out
    return out


def _star(filled):
    k = ('star', filled)
    if k not in _cache:
        s = pygame.Surface((16, 16), pygame.SRCALPHA)
        pts = []
        for i in range(10):
            r = 7.5 if i % 2 == 0 else 3.2
            a = -math.pi / 2 + i * math.pi / 5
            pts.append((8 + math.cos(a) * r, 8 + math.sin(a) * r))
        pygame.draw.polygon(s, (255, 210, 60) if filled else (70, 60, 40), pts)
        pygame.draw.polygon(s, (255, 240, 160) if filled else (110, 100, 70), pts, 1)
        _cache[k] = s
    return _cache[k]


def _finite(v, default=0.0):
    try:
        v = float(v)
    except (TypeError, ValueError):
        return default
    return v if math.isfinite(v) else default


def wanted_hud(stars, heat, wanted_t, seen_now, reason=None, now=0.0, knowledge=None):
    """Ehrliche Fahndungs-Anzeige: Verdacht vor Stern 1, Fortschritt zum naechsten Stern,
    echte Sekunden bis ein Stern faellt - oder ehrlich 'laeuft nicht ab', solange die
    Polizei die Brueder sieht (update_knowledge frischt wanted dann staendig auf) bzw.
    ab 5 Sternen die Position immer bekannt ist. Kein Balken mit falscher Skala."""
    stars = 0 if isinstance(stars, bool) else max(0, min(6, int(_finite(stars))))
    heat = max(0.0, min(STAR_HEAT[-1] + 4.0, _finite(heat)))
    wanted_t = max(0.0, _finite(wanted_t))
    lo = 0.0 if stars == 0 else STAR_HEAT[stars - 1]
    hi = STAR_HEAT[stars] if stars < 6 else None
    progress = 1.0 if hi is None else max(0.0, min(1.0, (heat - lo) / max(0.01, hi - lo)))
    suspicion = stars == 0 and heat > 0.05
    if stars == 0 and not suspicion:
        return None
    frozen = bool(seen_now) or stars >= 5
    drop_s = None if (stars == 0 or frozen) else int(math.ceil(wanted_t))
    if suspicion:
        status, detail = 'VERDACHT', 'Wache Zeugen mit Sichtlinie melden'
    elif stars >= 6:
        status, detail = 'MAXTAC JAGT EUCH', 'Verstecken hilft nicht mehr'
    elif stars >= 5:
        status, detail = 'POSITION BEKANNT', 'Polizei weiß immer, wo ihr seid'
    elif seen_now:
        status, detail = 'GESICHTET', 'Gesehen: Zeit läuft nicht ab'
    else:
        status = knowledge[0] if knowledge else 'SUCHE AM LETZTEN ORT'
        where = knowledge[1] if knowledge else 'letzter Ort'
        detail = 'Stern fällt in %ds · %s · weiter %d%%' % (drop_s, where, round(progress * 100))
    why = None
    if reason and len(reason) >= 2 and _finite(reason[1], -1.0) > _finite(now):
        why = str(reason[0])
    return {'stars': stars, 'heat': heat, 'progress': progress, 'suspicion': suspicion,
            'status': status, 'detail': detail, 'drop_s': drop_s, 'frozen': frozen,
            'reason': why}


def _wanted_label(text, size, col):
    k = ('wanted', text, size, col)
    if k not in _cache:
        _cache[k] = _txt(text, size, col)
    return _cache[k]


def draw_wanted(gl, vw, hud, top=74):
    """Fahndungs-Panel oben rechts unter den Credits (kein Boss-Balken-Konflikt in der Mitte)."""
    if not hud:
        return False
    w, h = 300, 96 + (18 if hud.get('reason') else 0)
    x, y = max(8, vw - w - 10), top
    panel = pygame.Surface((w, h), pygame.SRCALPHA)
    panel.fill((10, 8, 16, 208))
    border = (255, 90, 90) if hud['stars'] >= 5 else (255, 170, 90) if hud['stars'] else (190, 160, 90)
    pygame.draw.rect(panel, border + (235,), (0, 0, w, h), 1)
    for i in range(6):
        panel.blit(_star(i < hud['stars']), (10 + i * 20, 7))
    scol = (255, 120, 120) if hud['stars'] >= 5 else (255, 214, 90)
    s = _wanted_label(hud['status'], 14, scol)
    panel.blit(s, (10, 42), (0, 0, w - 20, 20))
    # Fortschritt zum naechsten Stern (bzw. Verdacht bis Stern 1), ehrlich im Band gerechnet
    panel.fill((46, 38, 30, 235), (10, 30, w - 20, 7))
    fw = int((w - 20) * hud['progress'])
    if fw > 0:
        panel.fill((255, 70, 70, 255) if hud['stars'] >= 5 else (255, 176, 66, 255), (10, 30, fw, 7))
    pygame.draw.rect(panel, (120, 100, 70, 235), (10, 30, w - 20, 7), 1)
    d = _wanted_label(hud['detail'], 13, (225, 230, 245))
    panel.blit(d, (10, 60), (0, 0, w - 20, 20))
    if hud.get('reason'):
        r = _wanted_label('Grund: ' + hud['reason'], 13, (255, 214, 90))
        panel.blit(r, (10, 78), (0, 0, w - 20, 20))
    gl.blit(panel, (x, y))
    return True


TRACE_DECAY = 1.4          # Trace-Punkte je Sekunde (update_hacking); Netzgeist senkt zusaetzlich
TRACE_RISK_PER = 0.2       # jeder Trace-Punkt erhoeht das naechste Terminal-Risiko um 0,2 Prozentpunkte
TRACE_RISK_CAP = 75.0      # harte Obergrenze des echten Rueckverfolgungs-Risikos


def trace_risk_add(trace):
    """Prozentpunkte, die der aktuelle Trace aufs Terminal-Risiko legt (vor der 75er-Kappe)."""
    return max(0.0, min(100.0, _finite(trace))) * TRACE_RISK_PER


def trace_hud(trace, hack_cd=0.0, hack_lock_t=0.0, sensor_blind_t=0.0,
              blackout_t=0.0, decoy_t=0.0):
    """Ehrliche Trace-/Hack-Anzeige statt unsichtbarem Risiko.

    Trace erhoehte bisher still das naechste Terminal-Risiko (Prompt zeigte nur das
    Basis-Risiko ohne Trace), und Sperre/Abklingzeit/Sensorblindheit/Stromausfall/
    falsches Signal liefen ohne Restzeit.  Rueckgabe None, wenn nichts davon laeuft.
    Die Sink-Sekunden sind eine Obergrenze: der Netzgeist-Trait senkt Trace schneller,
    neue Hacks koennen ihn wieder erhoehen - deshalb 'spätestens' statt Countdown-Luege.
    """
    trace = max(0.0, min(100.0, _finite(trace)))
    timers = {'hack_cd': max(0.0, _finite(hack_cd)),
              'hack_lock_t': max(0.0, _finite(hack_lock_t)),
              'sensor_blind_t': max(0.0, _finite(sensor_blind_t)),
              'blackout_t': max(0.0, _finite(blackout_t)),
              'decoy_t': max(0.0, _finite(decoy_t))}
    if trace < 0.5 and not any(v > 0 for v in timers.values()):
        return None
    add = trace_risk_add(trace)
    if timers['hack_lock_t'] > 0:
        status = 'HACK GESPERRT · %ds' % int(math.ceil(timers['hack_lock_t']))
    elif timers['hack_cd'] > 0:
        status = 'HACK BEREIT IN %ds' % int(math.ceil(timers['hack_cd']))
    elif trace >= 0.5:
        status = 'TRACE %d%%' % int(math.ceil(trace))
    else:
        status = 'HACK WIRKT'
    lines = []
    if trace >= 0.5:
        lines.append('+%d%% Risiko beim nächsten Hack' % int(math.ceil(add)))
        lines.append('Trace weg in spätestens %ds'
                     % int(math.ceil(trace / TRACE_DECAY - 1e-9)))
    for key, label in (('sensor_blind_t', 'Sensoren blind'),
                       ('blackout_t', 'Stromausfall'),
                       ('decoy_t', 'Falsches Signal')):
        if timers[key] > 0:
            lines.append('%s: noch %ds' % (label, int(math.ceil(timers[key]))))
    return {'trace': trace, 'frac': trace / 100.0, 'risk_add': add,
            'status': status, 'lines': lines, 'timers': timers,
            'locked': timers['hack_lock_t'] > 0}


def draw_trace(gl, vw, hud, top=74):
    """Trace-Panel oben rechts, unter dem Fahndungs-Panel (gleiche Breite/Kante)."""
    if not hud:
        return False
    w = 300
    h = 58 + 18 * len(hud['lines'])
    x, y = max(8, vw - w - 10), top
    panel = pygame.Surface((w, h), pygame.SRCALPHA)
    panel.fill((12, 8, 22, 208))
    border = (255, 90, 90) if hud['locked'] else (220, 120, 255) if hud['trace'] >= 50 \
        else (170, 130, 230)
    pygame.draw.rect(panel, border + (235,), (0, 0, w, h), 1)
    s = _wanted_label(hud['status'], 14, (255, 150, 150) if hud['locked'] else (235, 190, 255))
    panel.blit(s, (10, 6), (0, 0, w - 20, 20))
    # Trace-Balken auf echter 0..100-Skala, Spur dahinter
    panel.fill((44, 34, 58, 235), (10, 28, w - 20, 7))
    fw = int((w - 20) * hud['frac'])
    if fw > 0:
        panel.fill((255, 80, 200, 255) if hud['trace'] >= 50 else (190, 110, 255, 255),
                   (10, 28, fw, 7))
    pygame.draw.rect(panel, (120, 90, 160, 235), (10, 28, w - 20, 7), 1)
    for i, line in enumerate(hud['lines']):
        d = _wanted_label(line, 13, (225, 230, 245))
        panel.blit(d, (10, 42 + i * 18), (0, 0, w - 20, 20))
    gl.blit(panel, (x, y))
    return True


class Events:
    def __init__(self, g):
        self.g = g
        self.stars = 0
        self.heat = 0.0
        self.carry_stars = 0       # stars carried into this floor (previous floor minus 2)
        self.peak_stars = 0
        self.fortress_pending = False
        self.fortress_want = 1
        self.last_floor = 0
        self.gangs = None
        if EG is not None:
            try:
                self.gangs = EG.Gangs(self)
            except Exception as e:
                print('events: gangs off', repr(e))
        self.reset()

    # ------------------------------------------------------------------------------------------ per floor
    def reset(self):
        self.vehicles = []
        self.incidents = []          # dicts with 'type', 't'
        self.next_ev = random.uniform(*INCIDENT_FIRST)
        self.next_cops = 0.0
        self.cop_warn = 0.0          # > 0: a patrol was announced and arrives when this runs out
        self.cop_sent = True
        self.reason = None           # [text, until g.time]: why the last star was given
        self.leave_toast = False
        self.turn_t = -99.0
        self.patrols = 0             # patrols that really arrived on this floor (tests)
        self.quiet_t = QUIET_AFTER_FIGHT     # s since the last fight / alarm
        self.warn_t = -99.0
        self.leavers = []            # event people who walk out of the story once nobody looks
        self.hatching = []           # [t, x, y] clones climbing out of a cracked tank
        self.amb = None
        self.crime_cd = {}
        self.bodies = []
        self.amb_cd = 30.0
        self.seen_dead = set()
        self.lanes = []
        self.tanks = []
        self.outbreak = False
        self.out_t = 0.0
        self.out_pos = None
        self.pending_tanks = []
        self.infections = 0
        self.strikes = []            # [x, y, t]
        self.strike_t = 8.0
        self.job = None
        self.near_tips = []
        self.dance = []              # (x, y, w, h) px
        self.shop_factor = 1.0
        self.last_shop_mult = 1.0
        self.sun_done = False
        self.alarm_prev = 0.0
        self.scan_t = 0.0
        self.drones = []
        self.gawkers = []
        self.stars = 0
        self.heat = 0.0
        self.labels = {}
        self.inc_count = 0           # incidents started on this floor
        self.signs = []              # (x, y, text, colour): neon signs over the people who sell something
        self.slot_left = SLOT_PLAYS
        self.blessed = 0             # 1 = the tree's blessing waits, 2 = used
        self.bm = []                 # the two black-market implants (buy one, the other is packed away)
        self.known_pos = None        # last position the police really saw / was told
        self.search_anchor = None    # stale search point; never re-rolled around the players
        self.known_t = 0.0           # seconds that knowledge stays fresh (stars 5-6: always known)
        self.seen_now = False
        self.last_crime_t = -999.0
        self.ambient_patrol_t = random.uniform(35, 70)
        self.raid_t = random.uniform(*RAID_EVERY)
        self.fortresses = []
        self.horror_room = None
        self.horror_told = set()
        self.freed_psychos = []
        self.chaos_done = False
        self.psycho_heat_t = 0.0
        self.psycho_response_t = 12.0
        self.psycho_warned = set()
        self.hack_cd=0.0; self.sensor_blind_t=0.0; self.blackout_t=0.0; self.decoy_t=0.0; self.decoy_pos=None
        self.trace=0.0; self.hack_lock_t=0.0; self.door_lock_t=0.0
        if self.gangs is not None:
            self.gangs.reset()

    def export_wanted(self):
        return {'stars': int(self.stars), 'heat': float(self.heat), 'peak': int(self.peak_stars),
                'fortress_pending': bool(self.fortress_pending or any(not f.get('cleared') for f in self.fortresses)), 'fortress_want': int(getattr(self,'fortress_want',1))}
    def on_floor(self, g):
        restore = getattr(g, '_restore_wanted', None)
        if restore is not None:
            g._restore_wanted = None
            self.carry_stars = max(0, min(6, int(restore.get('stars', 0))))
            self.fortress_pending = bool(restore.get('fortress_pending'))
            self.fortress_want = max(1, min(2, int(restore.get('fortress_want', 1))))
            self._restore_peak = max(self.carry_stars, min(6, int(restore.get('peak', self.carry_stars))))
            self._restore_heat = float(restore.get('heat', 0.0))
        elif self.last_floor and g.floor != self.last_floor:
            peak = max(self.peak_stars, self.stars)
            self.fortress_pending = peak >= 4
            self.fortress_want = 2 if peak >= 6 else 1
            self.carry_stars = max(0, self.stars - 2)   # jede Ebene: minus zwei Sterne
            self._restore_peak = self.carry_stars; self._restore_heat = None
        elif self.last_floor and g.floor == self.last_floor:
            # Neustart derselben Ebene ist kein Fahndungs-Reset und löscht keine Festung.
            self.carry_stars = self.stars
            self.fortress_pending = self.fortress_pending or any(not f.get('cleared') for f in self.fortresses)
            self._restore_peak = max(self.peak_stars, self.stars); self._restore_heat = self.heat
        else:
            self._restore_peak = self.carry_stars; self._restore_heat = None
        self.last_floor = g.floor
        self.reset()
        self.stars = self.carry_stars
        self.peak_stars = max(self.stars, getattr(self, '_restore_peak', self.stars))
        self.heat = self._restore_heat if getattr(self, '_restore_heat', None) is not None else (STAR_HEAT[self.stars - 1] if self.stars else 0.0)
        g.wanted = 45.0 if self.stars else 0.0
        g.wanted_stars = self.stars
        if self.stars:
            self.next_cops = random.uniform(18, 30)
            g.toast('Fahndung übernommen: %d Sterne. Polizei kennt euren Start nicht.' % self.stars, (255, 170, 120))
        self.boss_floor = g.floor in C.BOSS_FLOORS
        try:
            self.find_lanes()
            isin = getattr(g, 'is_indoor', None)        # floor 9: the lobby hall is paved like a street - no traffic under a roof
            if isin is not None and g.level.get('indoor_rects'):
                self.lanes = [l for l in self.lanes if not (isin((l[2] + l[3]) / 2, l[1]) if l[0] == 'h' else isin(l[1], (l[2] + l[3]) / 2))]
        except Exception as e:
            print('events: lanes failed', e)
        self.tanks = [p for p in g.props if p.kind == 'lab_tank']
        try:
            self.populate()
        except Exception as e:
            print('events: populate failed', repr(e))
        if self.fortress_pending and not self.boss_floor and not getattr(g, 'indoor', False):
            try:
                self.make_fortresses()
            except Exception as e:
                print('events: fortress failed', repr(e))
            self.fortress_pending = False
        if self.gangs is not None:
            try:
                self.gangs.on_floor()
            except Exception as e:
                print('events: gangs floor failed', repr(e))

    def find_lanes(self):
        w = self.g.world
        S = C.T_STREET
        tl = w.tiles

        def runs(n_lines, n_cells, get):
            res, band = [], None
            for i in range(n_lines + 1):
                best = None
                if i < n_lines:
                    j = 0
                    while j < n_cells:
                        if get(i, j) == S:
                            j0 = j
                            while j < n_cells and get(i, j) == S:
                                j += 1
                            if j - j0 >= 14 and (best is None or j - j0 > best[1] - best[0]):
                                best = (j0, j)
                        else:
                            j += 1
                if best and band and min(best[1], band[3]) - max(best[0], band[2]) >= 12:
                    band = [band[0], i, max(best[0], band[2]), min(best[1], band[3])]
                else:
                    if band and band[1] - band[0] >= 1:
                        res.append(band)
                    band = [i, i, best[0], best[1]] if best else None
            return res
        for b in runs(w.h, w.w, lambda i, j: tl[i][j]):
            self.lanes.append(('h', (b[0] + b[1] + 1) / 2 * T, b[2] * T, b[3] * T))
        for b in runs(w.w, w.h, lambda i, j: tl[j][i]):
            self.lanes.append(('v', (b[0] + b[1] + 1) / 2 * T, b[2] * T, b[3] * T))

    # ------------------------------------------------------------------------------------------ helpers
    def spawn(self, kind, x, y, beh='idle', **attrs):
        from actors import NPC
        g = self.g
        n = NPC(g, {'kind': kind, 'x': x / T, 'y': y / T, 'behavior': beh})
        n.x, n.y = g.world.free_spot_near(x, y, n.r * 0.75)
        n.home = (n.x, n.y)
        n.room = None
        for k, v in attrs.items():
            setattr(n, k, v)
        g.npcs.append(n)
        return n

    def room_spot(self, r, tries=30):
        w = self.g.world
        x, y, rw, rh = r['rect']
        for _ in range(tries):
            tx, ty = random.randrange(x, x + rw), random.randrange(y, y + rh)
            if w.walk_ai(tx, ty) and w.tile(tx, ty) not in (C.T_DOOR, C.T_DOOR_LOCKED, C.T_DOOR_OPEN):
                return tx * T + T / 2, ty * T + T / 2
        return None

    def out_spot(self, rmin, rmax, tiles=(C.T_SIDEWALK, C.T_STREET), around=None):
        g = self.g
        w = g.world
        for _ in range(40):
            p = around or random.choice(g.players)
            px, py = (p.x, p.y) if hasattr(p, 'x') else p
            a, d = random.random() * TAU, random.uniform(rmin, rmax)
            x, y = px + math.cos(a) * d, py + math.sin(a) * d
            tx, ty = int(x // T), int(y // T)
            if w.tile(tx, ty) in tiles and not w.blocked(tx, ty) and not any(math.hypot(q.x - x, q.y - y) < rmin * 0.8 for q in g.players):
                cx, cy = tx * T + T / 2, ty * T + T / 2
                if getattr(g, 'is_indoor', None) is not None and g.is_indoor(cx, cy):
                    continue    # Ebene 9: Lobby ist wie Straße gepflastert, Außen-Ereignisse bleiben auf dem Vorplatz
                return cx, cy
        return None

    def cost(self, base, per):
        return int((base + per * self.g.floor) * self.shop_factor * self.g.weather.shop_mult / 5) * 5

    def pay(self, p, amount):
        g = self.g
        if g.credits < amount:
            g.sfx('deny', p.x, p.y)
            g.float_text(p.x, p.y - 60, 'Zu teuer!', (255, 120, 120))
            return False
        g.credits -= amount
        g.sfx('buy', p.x, p.y)
        return True

    def say(self, n, text, t=3.2):
        n.bark = [text, t]

    def compass(self, p, x, y):
        dx, dy = x - p.x, y - p.y
        ns = 'Norden' if dy < 0 else 'Süden'
        ew = 'Westen' if dx < 0 else 'Osten'
        if abs(dx) > 2.2 * abs(dy):
            return 'im ' + ew
        if abs(dy) > 2.2 * abs(dx):
            return 'im ' + ns
        return 'im ' + ns[:-2] + ew[0].lower() + ew[1:]

    # ------------------------------------------------------------------------------------------ population
    def populate(self):
        g = self.g
        if self.boss_floor:
            return
        rooms = g.level.get('rooms', [])
        sx, sy = g.players[0].x, g.players[0].y
        bars = [r for r in rooms if r['kind'] == 'bar' and not r.get('restricted')]
        homes = [r for r in rooms if r['kind'] == 'home' and not r.get('restricted') and r['rect'][2] * r['rect'][3] >= 12]
        homes.sort(key=lambda r: -math.hypot(r['rect'][0] * T - sx, r['rect'][1] * T - sy))
        fixer_done = merc_done = False
        for bi, r in enumerate(bars):
            r['place'] = 'club' if bi % 2 else 'bar'
            rid = r['id']
            counters = [p for p in g.props if p.kind == 'bar_counter' and p.room == rid]
            pos = (counters[len(counters) // 2].x, counters[len(counters) // 2].y - T) if counters else self.room_spot(r)
            if pos:
                self.spawn('barkeeper', pos[0], pos[1])
            for kind in ('dj', 'bouncer'):
                pos = self.room_spot(r)
                if pos:
                    n = self.spawn(kind, pos[0], pos[1])
                    if kind == 'dj':
                        self.dance.append((n.x - T * 1.5, n.y + T * 0.5, T * 3, T * 2, rid))
            for i in range(random.randint(2, 3)):
                pos = self.room_spot(r)
                if pos:
                    self.spawn('civilian', pos[0], pos[1], 'wander' if i else 'idle', role='guest' if i else 'informant')
            if not fixer_done:
                pos = self.room_spot(r)
                if pos:
                    self.spawn('fixer', pos[0], pos[1])
                    fixer_done = True
            elif not merc_done:
                pos = self.room_spot(r)
                if pos:
                    self.spawn('merc', pos[0], pos[1])
                    merc_done = True
            x, y, rw, rh = r['rect']
            self.near_tips.append(((x + rw / 2) * T, (y + rh / 2) * T, 'Eine Bar: Drinks, Gerüchte, Aufträge - Reden lohnt sich.'))
        spots = []
        for r in homes[:2]:
            spots.append((self.room_spot(r), r))
        while len(spots) < 2:
            spots.append((self.out_spot(250, 700, (C.T_SIDEWALK,)), None))
        if not fixer_done:
            pos = self.out_spot(200, 500, (C.T_SIDEWALK,))
            if pos:
                self.spawn('fixer', pos[0], pos[1])
        if not merc_done and g.floor >= 2:
            pos = self.out_spot(250, 600, (C.T_SIDEWALK,))
            if pos:
                self.spawn('merc', pos[0], pos[1])
        # street doc: heals, sells ONE clone chip per run, and has two black-market implants (very expensive, one per floor)
        pos, r = spots[0]
        if pos:
            if r is not None:
                r['place'] = 'clinic'
            n = self.spawn('streetdoc', pos[0], pos[1])
            mods = random.sample(list(D.MODS), 2)
            for i, m in enumerate(mods):
                x, y = g.world.free_spot_near(n.x - 40 + i * 80, n.y + 34, 8)
                pk = g.add_pickup('mod', x, y, price=self.price('implant'), mod=m)
                pk['bm'] = True
                self.bm.append(pk)
            self.signs.append((n.x, n.y, '+ DOC', (110, 255, 170)))
            self.near_tips.append((n.x, n.y, 'Straßendoc: heilt, Klon-Chip, Schwarzmarkt-Implantate (eins pro Ebene).'))
        # weapons dealer: three guns (one of them tier 3) for real money, ammo; the armourer next to him sells plates
        pos, r = spots[1]
        if pos:
            if r is not None:
                r['place'] = 'Waffenhändler'
            n = self.spawn('dealer', pos[0], pos[1])
            guns = [k for k, w in D.WEAPONS.items() if not w['melee']]
            t2 = [k for k in guns if D.WEAPONS[k]['tier'] == 2]
            t3 = [k for k in guns if D.WEAPONS[k]['tier'] >= 3]
            offer = random.sample(t2, min(2, len(t2))) + (random.sample(t3, 1) if t3 else [])
            for i, k in enumerate(offer):
                x, y = g.world.free_spot_near(n.x - 66 + i * 66, n.y + 34, 8)
                g.add_pickup(k, x, y, price=self.price('gun3' if D.WEAPONS[k]['tier'] >= 3 else 'gun2'))
            self.signs.append((n.x, n.y, 'WAFFEN', (255, 200, 80)))
            self.near_tips.append((n.x, n.y, 'Waffenhändler: drei Waffen, Munition - daneben Panzerplatten.'))
            if 'armorer' in D.NPCS:
                ap = self.room_spot(r) if r is not None else self.out_spot(60, 160, (C.T_SIDEWALK, C.T_SNOW), around=(n.x, n.y))
                if ap:
                    m = self.spawn('armorer', ap[0], ap[1])
                    self.signs.append((m.x, m.y, 'RÜSTUNG', (150, 200, 255)))
        # gambling machine in the club (or the only bar)
        for club in sorted(bars, key=lambda r: r.get('place') != 'club'):      # the club first, else any bar with room for it
            try:
                if self.add_slot(club) is not None:
                    break
            except Exception as e:
                print('events: slot machine failed', repr(e))
        if g.tree is not None:
            self.signs.append((g.tree.x, g.tree.y - 60, 'SPENDENBOX', (255, 214, 120)))

    def price(self, key):
        b, per = PRICE[key]
        if key == 'chip':
            b = getattr(D, 'CHIP_PRICE', b)
        return self.cost(b, per)

    def add_slot(self, r):
        import game as GM
        g = self.g
        w = g.world
        x0, y0, rw, rh = r['rect']
        doors = (C.T_DOOR, C.T_DOOR_LOCKED, C.T_DOOR_OPEN)
        for _ in range(90):
            tx, ty = random.randrange(x0, x0 + rw), random.randrange(y0, y0 + rh)
            if not w.walk_ai(tx, ty) or w.blocked(tx, ty) or w.tile(tx, ty) in doors:
                continue
            nb = [(tx + i, ty + j) for i in (-1, 0, 1) for j in (-1, 0, 1) if i or j]
            free = sum(1 for c in nb if w.walk_ai(*c) and not w.blocked(*c))
            wall = any(w.solid(tx + i, ty + j) for i, j in ((0, -1), (1, 0), (-1, 0), (0, 1)))
            if any(w.tile(*c) in doors for c in nb) or not ((wall and free >= 4 and _ < 40) or free == 8 or (_ >= 40 and free >= 5)):
                continue                         # against a wall or free-standing, never in a doorway or a corridor
            if any(abs(n.x - (tx + 0.5) * T) < 40 and abs(n.y - (ty + 0.5) * T) < 40 for n in g.npcs):
                continue
            p = GM.Prop({'kind': 'vending', 'x': tx + 0.5, 'y': ty + 0.5, 'variant': 1, 'room': r.get('id')})
            p.ev_use = 'slot'
            g.register_prop(p, nudge=True)
            g.add_prop_light(p)
            self.signs.append((p.x, p.y - 34, 'GLÜCK', (255, 110, 220)))
            return p
        return None


    HACK_MODES=(('blind','Kameras/Sensoren blenden',10,18),('decoy','Falsches Signal: Patrouillen umleiten',15,24),
      ('doors','Türen öffnen/verriegeln',8,14),('turret','Drohnen/Geschütze übernehmen',20,30),
      ('alarm','Alarm/Fahndung löschen',25,36),('blackout','Stromausfall in Festung',30,42),
      ('cell','Knast-Schloss leise öffnen',20,30))
    def hack_mode(self,p):
        i=getattr(p,'hack_mode_i',0)%len(self.HACK_MODES); return self.HACK_MODES[i]
    def cycle_hack_mode(self,p):
        # X ist kontextabhaengig und nie doppelt belegt: Am Terminal wechselt es den
        # taktischen Terminal-Modus, abseits davon beim Netzlaeufer den Quickhack.
        # Frueher teilten sich beide denselben Index (7 Terminal- vs. 4 Quickhack-Modi).
        near_terminal=any(q.kind=='terminal' and not q.dead and math.hypot(q.x-p.x,q.y-p.y)<120 for q in self.g.props)
        if getattr(p,'cls','')=='hacker' and not near_terminal:
            p.quickhack_i=(int(getattr(p,'quickhack_i',0))+1)%len(D.QUICKHACKS)
            q=D.QUICKHACKS[p.quickhack_i]
            _ram=('%.1f'%max(0.0,min(10.0,float(getattr(p,'ram',10.0))))).replace('.',',').removesuffix(',0')
            self.g.toast('Quickhack: %s - %s RAM %s/10. Die Klammer zeigt Ziel, Kosten und Folge vor F.'%(q[1],q[2],_ram),(220,140,255))
            return q
        p.hack_mode_i=(getattr(p,'hack_mode_i',0)+1)%len(self.HACK_MODES)
        m=self.hack_mode(p); self.g.toast('Terminal-Modus: %s (%d Cr, %s). X / Steuerkreuz ↑↓ wechselt.'%(m[1],m[2],self.hack_risk_text(p,m)),(220,140,255)); return m
    def hack_risk(self,p,mode=None):
        mode=mode or self.hack_mode(p); risk=mode[3]+self.stars*4+(8 if self.fortresses and any(math.hypot(p.x-f['x'],p.y-f['y'])<650 for f in self.fortresses) else 0)
        if p.cls=='hacker': risk-=14
        if getattr(self.g,'solo',False): risk-=8
        if any(q is not p and not q.downed and math.hypot(q.x-p.x,q.y-p.y)<260 for q in self.g.players): risk-=8  # Bruder deckt
        return max(2,min(75,risk))
    def hack_risk_effective(self,p,mode=None):
        # Das echte Risiko in do_hack: Basis + Trace, gedeckelt. Prompt/Toast zeigen
        # genau diesen Wert statt nur die Basis (frueher log die Anzeige um Trace*0,2).
        return min(TRACE_RISK_CAP, self.hack_risk(p,mode) + trace_risk_add(getattr(self,'trace',0.0)))
    def hack_risk_text(self,p,mode=None):
        eff=self.hack_risk_effective(p,mode); add=trace_risk_add(getattr(self,'trace',0.0))
        # Aufgerundet anzeigen: die Anzeige darf das echte Risiko nie kleiner machen.
        if add >= 0.5:
            return 'Risiko %d%% (davon +%d Trace)' % (int(math.ceil(eff)), int(math.ceil(add)))
        return 'Risiko %d%%' % int(math.ceil(eff))
    def hack_cooldown(self,p):
        cd=HACK_COOLDOWN['hacker' if getattr(p,'cls','')=='hacker' else 'other']
        return cd*HACK_COOLDOWN['solo_mult'] if getattr(self.g,'solo',False) else cd
    def hack_target_state(self,p,x,y,mode=None):
        """Exact targets/effect for a terminal mode; preview and do_hack share it."""
        g=self.g; mode=mode or self.hack_mode(p); key=mode[0]
        props=[q for q in getattr(g,'props',()) if not getattr(q,'dead',False)]
        npcs=[q for q in getattr(g,'npcs',()) if not getattr(q,'dead',False)]
        def near(q,r): return math.hypot(q.x-x,q.y-y)<r
        if key=='blind':
            targets=[q for q in props if q.kind in ('camera','turret') and not getattr(q,'ally',False) and near(q,HACK_BLIND_RADIUS)]
            return {'ok':bool(targets),'targets':targets,
                    'effect':'%d Sensoren %d s blind'%(len(targets),HACK_BLIND_SECONDS),
                    'missing':'keine Kamera/Geschütz in %d px'%HACK_BLIND_RADIUS}
        if key=='decoy':
            # Nur wache, nicht kämpfende Polizisten lassen sich umleiten.
            # Ab 5 Sternen ist die Position immer bekannt: ein falsches
            # Signal wuerde nichts aendern und darf nichts kosten.
            targets=[q for q in npcs if q.faction=='law' and self._awake(q)
                     and getattr(q,'state','')!='combat'
                     and not getattr(q,'ev_prisoner',False)]
            stars=int(getattr(self,'stars',0) or 0)
            ok=bool(stars<5 and (targets or stars>0))
            effect=('%d Streifen %d s falsch suchen'%(len(targets),HACK_DECOY_SECONDS) if targets
                    else 'Fahndung %d s abgelenkt'%HACK_DECOY_SECONDS)
            return {'ok':ok,'targets':targets,'effect':effect,
                    'missing':('ab 5 Sternen Position bekannt, falsches Signal wirkt nicht'
                               if stars>=5 else 'keine Polizei/Fahndung für falsches Signal')}
        if key=='doors':
            opened=[]; locked=[]; w=g.world
            for ty in range(int(y//T)-8,int(y//T)+9):
                for tx in range(int(x//T)-8,int(x//T)+9):
                    if math.hypot(tx*T-x,ty*T-y)>HACK_DOOR_RADIUS: continue
                    tile=w.tile(tx,ty)
                    if tile==C.T_DOOR_LOCKED: opened.append((tx,ty))
                    elif tile==C.T_DOOR and any(n.faction=='law' and math.hypot(n.x-tx*T,n.y-ty*T)<180 for n in npcs):
                        locked.append((tx,ty))
            return {'ok':bool(opened or locked),'opened':opened,'locked':locked,
                    'effect':'%d Türen auf, %d zu · Wachen %d s ausgesperrt'%(len(opened),len(locked),HACK_DOOR_LOCK_SECONDS),
                    'missing':'keine Tür, die sich hier ändert'}
        if key=='turret':
            # Schon verbündete Geschütze/Drohnen zaehlen nicht als neue
            # Uebernahme und werden nicht still verlaengert: sonst war
            # ein bezahlter Hack an nur eigenen Einheiten ein Leer-Hack
            # mit falscher Zielzahl in der Vorschau.
            turrets=[q for q in props if q.kind=='turret' and not getattr(q,'ally',False) and near(q,HACK_TURRET_RADIUS)]
            drones=[q for q in npcs if q.kind in ('drone','elfbot') and getattr(q,'faction',None)!='ally' and near(q,HACK_TURRET_RADIUS)]
            bits=[]
            if turrets: bits.append('%d Geschütze %d s für euch (danach %d s aus)'%(len(turrets),HACK_TURRET_SECONDS,int(D.BAL['ally_turret_rest'])))
            if drones: bits.append('%d Drohnen %d s für euch (brennen dann durch)'%(len(drones),HACK_DRONE_SECONDS))
            return {'ok':bool(turrets or drones),'turrets':turrets,'drones':drones,
                    'effect':', '.join(bits),'missing':'keine Drohne/Geschütz in %d px'%HACK_TURRET_RADIUS}
        if key=='alarm':
            stars=max(0,min(6,int(getattr(self,'stars',0) or 0)))
            heat=(STAR_HEAT[stars-2]-0.01 if stars>=2 else 0.0)
            after=sum(1 for edge in STAR_HEAT if heat>=edge)
            return {'ok':bool(stars>0 or getattr(g,'alarm',0)>0),'stars_after':after,'heat_after':heat,
                    'effect':'Alarm aus · Ort vergessen · Sterne %d→%d'%(stars,after),
                    'missing':'keine Fahndung/Alarm zum Löschen'}
        if key=='blackout':
            forts=list(getattr(self,'fortresses',()) or ())
            targets=[q for q in props if q.kind in ('camera','turret') and not getattr(q,'ally',False) and near(q,HACK_BLACKOUT_RADIUS)]
            guards=[n for f in forts for n in f.get('guards',()) if not getattr(n,'dead',False)]
            return {'ok':bool(forts),'targets':targets,'guards':guards,
                    'effect':'Festung %d s dunkel · %d Sensoren aus · Wachen 2,5 s betäubt'%(HACK_BLACKOUT_SECONDS,len(targets)),
                    'missing':'keine Polizei-Festung auf dieser Ebene'}
        if key=='cell':
            fort=None; prisoners=[]
            for f in getattr(self,'fortresses',()) or ():
                if math.hypot(x-f['x'],y-f['y'])<HACK_CELL_RADIUS:
                    prisoners=[n for n in f.get('prisoners',()) if not getattr(n,'dead',False) and not getattr(n,'ev_freed',False)]
                    if prisoners: fort=f; break
            return {'ok':bool(fort),'fortress':fort,'prisoners':prisoners,
                    'effect':'%d Cyberpsychos leise frei'%len(prisoners),
                    'missing':'kein Knast-Schloss in %d px'%HACK_CELL_RADIUS}
        return {'ok':False,'effect':'','missing':'unbekannter Modus'}
    def terminal_preview(self,pr,p):
        """What E at this terminal really does, before the hold starts."""
        mode=self.hack_mode(p); _key,_label,cost,_base=mode
        state=self.hack_target_state(p,pr.x,pr.y,mode)
        if not state['ok']:
            return 'Kein Ziel: %s · kostet nichts · X wechselt Modus'%state['missing']
        wait=max(float(getattr(self,'hack_cd',0.0) or 0.0),float(getattr(self,'hack_lock_t',0.0) or 0.0))
        if wait>0:
            return 'Hack noch %d s gesperrt · kostet nichts · danach %s'%(math.ceil(wait),state['effect'])
        have=max(0,_slot_num(getattr(self.g,'credits',0)))
        if have<cost:
            return 'fehlen %d Cr (hast %d) · kostet nichts · X wechselt Modus'%(cost-have,have)
        risk=self.hack_risk_effective(p,mode)
        loot=('Daten weg (0 Cr)' if getattr(pr,'hack_looted',False)
              else '+%d-%d Cr einmal'%HACK_LOOT_CREDITS)
        trace=int(math.ceil(risk*HACK_TRACE_PER_RISK))
        return ('%s · %s · Trace +%d · Fehlschlag Sperre %d s/Alarm'
                %(state['effect'],loot,trace,HACK_FAIL_LOCK_SECONDS))
    def terminal_action(self,pr,p):
        if getattr(pr,'ev_use',None)=='fortress_cell':
            # cell terminal is also the tactical fortress terminal; mode decides quiet cell vs systems
            m=self.hack_mode(p)
            if m[0]!='cell': return ('Festungs-Terminal: %s (%d Cr, %s, X / Steuerkreuz ↑↓ Modus)'%(m[1],m[2],self.hack_risk_text(p,m)),0.7 if p.cls=='hacker' else 1.8)
            return None
        m=self.hack_mode(p)
        return ('Terminal hacken: %s (%d Cr, %s, X / Steuerkreuz ↑↓ Modus)'%(m[1],m[2],self.hack_risk_text(p,m)),0.5 if p.cls=='hacker' else 1.6)
    def terminal_hack(self,pr,p):
        return self.do_hack(p,pr.x,pr.y,terminal=pr)
    def tactical_hack(self,p):
        near=any(math.hypot(p.x-q.x,p.y-q.y)<430 for q in self.g.props if q.kind in ('camera','turret','terminal') and not q.dead)
        near=near or self.stars>0 or any(math.hypot(p.x-f['x'],p.y-f['y'])<700 for f in self.fortresses)
        if not near: return False
        return self.do_hack(p,p.x,p.y,remote=True)
    def do_hack(self,p,x,y,terminal=None,remote=False):
        g=self.g; mode=self.hack_mode(p); key,label,cost,base=mode
        state=self.hack_target_state(p,x,y,mode)
        # Zielprüfung vor Kosten: kein bezahlter Leer-Hack. Vorschau und
        # Ausführung lesen dieselbe Zielmenge aus hack_target_state.
        if not state['ok']:
            g.toast('Hack: %s. Modus mit X wechseln.'%state['missing'],(255,190,120)); return True
        if self.hack_cd>0 or self.hack_lock_t>0:
            g.toast('Hack noch gesperrt: %.0f s Abklingzeit.'%max(self.hack_cd,self.hack_lock_t),(255,190,120)); p.acd=min(getattr(p,'acd',2),2.0); return True
        if g.credits<cost:
            g.toast('Hack braucht %d Credits für falsche IDs und Relais.'%cost,(255,190,120)); p.acd=min(getattr(p,'acd',2),2.0); return True
        g.credits-=cost; self.hack_cd=self.hack_cooldown(p)
        risk=self.hack_risk_effective(p,mode); self.trace=min(100,self.trace+risk*HACK_TRACE_PER_RISK)
        g.sfx('hack_done',x,y,0.6); g.ring(x,y,220,(220,90,255))
        if random.random()*100<risk:
            self.hack_lock_t=HACK_FAIL_LOCK_SECONDS; self.trace=min(100,self.trace+HACK_FAIL_TRACE)
            self.heat=min(STAR_HEAT[-1],self.heat+HACK_FAIL_HEAT); self.stars=max(self.stars,self.star_level()); g.wanted_stars=self.stars
            self.set_known((x,y),10.0); g.alarm_on(x,y,'Hack zurückverfolgt! Wachen prüfen das Terminal.')
            for n in g.npcs:
                if n.faction=='law' and self._awake(n) and math.hypot(n.x-x,n.y-y)<900:
                    n.state='search'; n.goal=(x,y); n.search_t=14
            return True
        # success: real tactical choices, not a minigame
        if key=='blind':
            self.sensor_blind_t=max(getattr(self,'sensor_blind_t',0.0),HACK_BLIND_SECONDS)
            for q in state['targets']: q.disabled=max(q.disabled,HACK_BLIND_SECONDS)
            g.toast('Sensoren blind für %d s: %d Kameras/Geschütze sehen euch nicht.'%(HACK_BLIND_SECONDS,len(state['targets'])),(170,255,220))
        elif key=='decoy':
            pos=self.out_spot(650,1100,(C.T_SIDEWALK,C.T_STREET,C.T_SNOW)) or (x+700,y)
            self.decoy_pos=pos; self.decoy_t=HACK_DECOY_SECONDS; self.known_pos=pos; self.search_anchor=pos; self.known_t=HACK_DECOY_SECONDS; self.seen_now=False
            for n in state['targets']:
                if n.state!='combat': n.state='search'; n.goal=pos; n.search_t=22
            g.toast('Falsches Signal gesetzt: Patrouillen suchen am falschen Ort.',(170,255,220))
        elif key=='doors':
            w=g.world
            for tx,ty in state['opened']: w.set_tile(tx,ty,C.T_DOOR)
            for tx,ty in state['locked']: w.set_tile(tx,ty,C.T_DOOR_LOCKED)
            self.door_lock_t=HACK_DOOR_LOCK_SECONDS
            g.toast('Türen: %d geöffnet, %d hinter Wachen verriegelt.'%(len(state['opened']),len(state['locked'])),(170,255,220))
        elif key=='turret':
            for q in state['turrets']: q.ally=True; q.ally_t=HACK_TURRET_SECONDS; q.disabled=0
            for q in state['drones']:
                q.faction='ally'; q.follow=p; q.target=None; q.state='calm'; q.ally_life=HACK_DRONE_SECONDS
                try:
                    import game as _gm
                    _gm.record_mission_damage(q,'hack',max(0.0,float(getattr(q,'hp',0) or 0))+max(0.0,float(getattr(q,'shield',0) or 0)))
                except Exception: pass
            _bits=[]
            if state['turrets']: _bits.append('%d Geschütze %d s'%(len(state['turrets']),HACK_TURRET_SECONDS))
            if state['drones']: _bits.append('%d Drohnen %d s, brennen dann durch'%(len(state['drones']),HACK_DRONE_SECONDS))
            g.toast('Übernommen: '+', '.join(_bits)+'.',(170,255,220))
        elif key=='alarm':
            g.alarm=0; self.clear_knowledge()
            if not getattr(self,'cop_sent',False):
                self.cop_warn=0.0; self.next_cops=max(getattr(self,'next_cops',0.0),PATROL_EVERY[0])
            self.heat=state['heat_after']; self.stars=self.star_level(); g.wanted_stars=self.stars
            if self.stars==0: g.wanted=0
            g.toast('Alarm gelöscht, Fahndungsdaten beschädigt. Sterne jetzt: %d.'%self.stars,(170,255,220))
        elif key=='blackout':
            self.blackout_t=HACK_BLACKOUT_SECONDS; self.sensor_blind_t=max(self.sensor_blind_t,HACK_BLACKOUT_SECONDS)
            for q in state['targets']: q.disabled=max(q.disabled,HACK_BLACKOUT_SECONDS)
            for f in self.fortresses:
                for n in f['guards']:
                    if not n.dead: n.stun=max(n.stun,HACK_BLACKOUT_STUN); n.state='search'; n.goal=(f['x'],f['y'])
            g.toast('Stromausfall: Festung dunkel, Sensoren aus, Wachen orientierungslos. Jetzt rein oder raus.',(255,220,150))
        elif key=='cell':
            self.release_prisoners(state['fortress'])
        if terminal is not None and not getattr(terminal,'hack_looted',False):
            terminal.hack_looted=True; g.drop_credits(terminal.x,terminal.y+30,random.randint(*HACK_LOOT_CREDITS))
        return True
    def update_hacking(self,dt):
        g=self.g
        for a in ('hack_cd','sensor_blind_t','blackout_t','decoy_t','hack_lock_t','door_lock_t'):
            setattr(self,a,max(0,getattr(self,a,0)-dt))
        self.trace=max(0,self.trace-dt*TRACE_DECAY)
        for q in g.props:  # hacked turrets are temporary, like hacked robots
            if getattr(q,'ally',False) and getattr(q,'ally_t',0)>0:
                q.ally_t-=dt
                if q.ally_t<=0:
                    q.ally=False; q.disabled=max(getattr(q,'disabled',0),D.BAL['ally_turret_rest'])
                    g.float_text(q.x,q.y-54,'ÜBERNAHME ENDET',(220,90,255),12)
        if self.blackout_t>0: g.horror_dark=max(getattr(g,'horror_dark',0),0.75)
        # X / Steuerkreuz ↑↓ cycles hack mode; in co-op each brother has his own mode, solo needs no cover partner
        try:
            for p in g.players:
                if getattr(g.mgr.get(p.dev),'hack_next_p',False): self.cycle_hack_mode(p)
        except Exception: pass

    # ------------------------------------------------------------------------------------------ things that are not people
    def prop_label(self, pr, p):
        """(label, hold seconds) for props the events own, else None"""
        if getattr(pr, 'ev_use', None) == 'slot':
            if self.slot_left <= 0:
                return ('Glücksautomat: für diese Ebene leer', -1)
            have = max(0, _slot_num(getattr(self.g, 'credits', 0)))
            if have < SLOT_STAKE:
                return ('Glücksautomat: fehlen %d Cr (hast %d)'
                        % (SLOT_STAKE - have, have), -1)
            return ('Glücksautomat (%d Cr) - noch %d Spiele' % (SLOT_STAKE, self.slot_left), 0)
        if pr.kind == 'xmas_tree' and pr.used and not self.blessed and not self.boss_floor:
            return ('Spendenbox (%d Cr): Weihnachtssegen für diese Ebene' % self.price('bless'), 0)
        if getattr(pr, 'ev_use', None) == 'fortress_cell':
            if self.hack_mode(p)[0]!='cell':
                return None  # terminal_action labels the selected mode truthfully
            f = getattr(pr, 'ev_fortress', None)
            if f and any(not n.dead and not getattr(n, 'ev_freed', False) for n in f['prisoners']):
                return ('Knast leise hacken: Cyberpsychos befreien (%d Cr, %s, X = anderer Hack)'%(self.HACK_MODES[-1][2], self.hack_risk_text(p,self.HACK_MODES[-1])), 1.2 if p.cls=='hacker' else 2.4)
            return ('Hochsicherheits-Knast: leer · X = anderer Hack', -1)
        return None

    def prop_interact(self, pr, p):
        g = self.g
        if getattr(pr, 'ev_use', None) == 'fortress_cell':
            return self.do_hack(p,pr.x,pr.y,terminal=pr)
        if getattr(pr, 'ev_use', None) == 'slot':
            if self.slot_left > 0 and self.pay(p, SLOT_STAKE):
                self.slot_left -= 1
                r, acc = random.random(), 0.0
                mult, word = 0, 'Niete'
                for ch, m, wd in SLOT_TABLE:
                    acc += ch
                    if r < acc:
                        mult, word = m, wd
                        break
                win = SLOT_STAKE * mult
                if win:
                    g.credits += win
                    # 'Credits verdient' counts the net profit, not the
                    # gross payout that includes the stake coming back.
                    g.total_credits = getattr(g, 'total_credits', 0) + max(0, slot_net(mult))
                    g.sfx('credits' if mult < 4 else 'jingle', pr.x, pr.y, 0.7)
                    g.puff(pr.x, pr.base - 40, (255, 220, 120), 6 + 4 * mult, glow=True, up=True)
                g.float_text(pr.x, pr.base - 70, slot_result_text(mult, word),
                             (255, 220, 120) if slot_net(mult) > 0 else (170, 170, 190), 13)
                if mult >= 10:
                    g.toast('JACKPOT am Glücksautomaten: %d Cr Auszahlung, netto %+d Cr!'
                            % (win, slot_net(mult)), (255, 220, 120))
            return True
        if pr.kind == 'xmas_tree' and pr.used and not self.blessed and not self.boss_floor:
            if self.pay(p, self.price('bless')):
                self.blessed = 1
                g.sfx('jingle', None, None, 0.8)
                g.puff(pr.x, pr.base - 60, (255, 230, 150), 24, glow=True, up=True, speed=120, life=1.0)
                g.toast('Weihnachtssegen: erster gefallener Bruder steht einmal mit %d%% Leben auf (nur diese Ebene).'
                        % round(BLESS_REVIVE_FRAC * 100), (255, 220, 140))
            return True
        return False

    # ------------------------------------------------------------------------------------------ talking / buying
    # --- NPC services: preview and execution share these numbers ---
    def fixer_terms(self):
        return 4 + self.g.floor // 2, 90 + 35 * self.g.floor

    def info_target(self):
        return next((q for q in self.g.npcs if getattr(q, 'target_mark', False)
                     and not q.dead and not getattr(q, 'boss', False)), None)

    def ammo_gain(self, p):
        """[(weapon name, rounds)] give_ammo would really add (cap 2x magazine)."""
        out = []
        for gun in getattr(p, 'guns', []) or []:
            w = D.WEAPONS.get(gun.get('key'), {})
            mx, ammo = w.get('ammo'), gun.get('ammo')
            if ammo is None or not mx or ammo >= mx * 2:
                continue
            add = int(mx * (0.6 if p.has('ammo') else 0.4))
            gain = min(mx * 2, ammo + add) - ammo
            if gain > 0:
                out.append((w.get('name', gun.get('key')), gain))
        return out

    def plates_gain(self, p):
        if getattr(p, 'shield', 0) >= PLATES_CAP - 5:
            return 0
        return max(0.0, min(PLATES_CAP, p.shield + PLATES_SHIELD) - p.shield)

    def wine_tip_pending(self, n):
        tips = [t for t in getattr(self, 'near_tips', []) if 'Bar' not in t[2]]
        return bool((tips and not getattr(n, 'told', False)) or
                    (self.gangs is not None and not getattr(n, 'told_g', False)))

    def wine_worth(self, n, p):
        return (p.hp < p.maxhp - 0.5 or getattr(p, 'buff_wine', 0) < WINE_SECONDS - 1
                or self.wine_tip_pending(n))

    def locked_doors_near(self, x, y, radius=420):
        w = self.g.world; cnt = 0
        tr = int(radius // T) + 1; cx, cy = int(x // T), int(y // T)
        for ty in range(cy - tr, cy + tr + 1):
            for tx in range(cx - tr, cx + tr + 1):
                if w.tile(tx, ty) != C.T_DOOR_LOCKED:
                    continue
                dx = max(tx * T - x, 0, x - (tx * T + T))
                dy = max(ty * T - y, 0, y - (ty * T + T))
                if math.hypot(dx, dy) < radius:
                    cnt += 1
        return cnt

    def _pay_note(self, price):
        have = max(0, _slot_num(getattr(self.g, 'credits', 0)))
        if have < price:
            return 'fehlen %d Cr (hast %d)' % (price - have, have)
        return 'danach %d Cr übrig' % (have - price)

    def npc_preview(self, n, p, label=''):
        """What E really does at a person: effect, cap/waste, duration, price.

        Labels used to show only a price (the fixer not even target/reward);
        capped heals, a full magazine, an already-known secret room or a
        buff that only refreshes were learned after paying.
        """
        g = self.g; k = n.kind; role = getattr(n, 'role', None)
        if k in ('cop', 'swat') and g.wanted > 0 and 0 < self.stars <= 2:
            return '%d Sterne und Verdacht weg, Streifen ziehen ab · %s' % (
                self.stars, self._pay_note(self.cop_price()))
        if getattr(n, 'state', 'calm') != 'calm':
            return ''
        if self.gangs is not None and getattr(n, 'gang', None) is not None:
            return self.gangs.preview(n, p)
        if k in ('guard', 'heavy') and n.faction == 'corp' and not n.hostile_to_players(g) and not n.target_mark:
            return '%d verschlossene Türen im Umkreis auf, er wird Zivilist und sieht weg · %s' % (
                self.locked_doors_near(n.x, n.y), self._pay_note(self.price('guard')))
        if k == 'barkeeper':
            heal = round(min(WINE_HEAL, max(0.0, p.maxhp - p.hp)))
            buff = getattr(p, 'buff_wine', 0)
            parts = ['+%d LP für dich%s' % (heal, ' (voll)' if heal < WINE_HEAL else ''),
                     '+%d%% Schaden %d s%s, Zielen wackelt leicht' % (
                         round((WINE_DMG_MULT - 1) * 100), WINE_SECONDS,
                         ' (frischt nur auf, stapelt nicht)' if buff > 0 else '')]
            if self.wine_tip_pending(n):
                parts.append('dazu ein Weg-Tipp')
            if not self.wine_worth(n, p):
                parts.append('nichts davon wirkt: kein Kauf')
            else:
                parts.append(self._pay_note(self.price('wine')))
            return ' · '.join(parts)
        if role == 'informant':
            if not getattr(n, 'told', False):
                tgt = self.info_target()
                if getattr(g, 'secret_shown', False) and tgt is None:
                    return 'Geheimraum schon markiert, kein Ziel offen: kein Kauf, danach Schlüsselkarten'
                parts = ['Geheimraum auf Karte (M)%s' % (' (schon markiert)' if getattr(g, 'secret_shown', False) else '')]
                if tgt is not None:
                    parts.append('Ziel-Richtung dazu')
                parts.append(self._pay_note(self.price('info')))
                return ' · '.join(parts)
            have = int((getattr(p, 'items', {}) or {}).get('keycard', 0) or 0)
            return '+1 Schlüsselkarte (hast %d) · %s' % (have, self._pay_note(self.price('keycard')))
        if k == 'fixer':
            if self.job is None:
                need, reward = self.fixer_terms()
                return '%d Gang-Mitglieder ausschalten, dann %d Cr automatisch · kostet nichts, kein Zeitlimit auf dieser Ebene' % (need, reward)
            if not self.job['paid']:
                return 'noch %d von %d, Belohnung %d Cr bei Fertigstellung' % (
                    max(0, self.job['need'] - self.job['n']), self.job['need'], self.job['reward'])
            return 'Auftrag bezahlt · nur reden, kostet nichts'
        if k == 'merc':
            return 'kämpft diese Ebene an deiner Seite, Leben %d→%d · %s' % (
                round(n.hp), round(n.maxhp + 20 * g.floor), self._pay_note(self.price('merc')))
        if k == 'streetdoc':
            hurt = [q for q in g.players if q.hp < q.maxhp - 1 and not q.downed]
            if hurt:
                names = ', '.join('%s %d→%d' % (q.name, round(q.hp), round(q.maxhp)) for q in hurt)
                down = [q.name for q in g.players if q.downed]
                return 'heilt %s%s · %s' % (names,
                    (' · %s liegt und bleibt liegen' % ', '.join(down)) if down else '',
                    self._pay_note(self.price('heal')))
            if self.chip_ok():
                cmax = getattr(g, 'chips_max', getattr(D, 'CHIPS_MAX', 2))
                return 'Klon-Chips %d→%d, nur einer pro Lauf · %s' % (
                    g.continues, g.continues + 1, self._pay_note(self.price('chip')))
            return 'alle gesund, kein Chip offen · nur reden, kostet nichts'
        if k == 'dealer':
            gain = self.ammo_gain(p)
            if not gain:
                return 'alle Magazine am Limit (2× Magazin) oder endlos: kein Kauf'
            return '%s · %s' % (', '.join('%s +%d Schuss' % x for x in gain),
                                 self._pay_note(self.price('ammo')))
        if k == 'armorer':
            gain = self.plates_gain(p)
            if not gain:
                return 'Schild %d/%d, fast voll: kein Kauf' % (round(p.shield), PLATES_CAP)
            return 'Schild %d→%d%s · %s' % (round(p.shield), round(p.shield + gain),
                ' (gedeckelt)' if gain < PLATES_SHIELD else '', self._pay_note(self.price('plates')))
        if k == 'drunk_santa':
            return ('schon geholfen · nur reden, kostet nichts' if getattr(n, 'told', False)
                    else 'einmalig: zufälliges Item + %d Cr fallen hier · kostet nichts' % (20 + 6 * g.floor))
        if role == 'singer':
            hurt = [q for q in g.players if not q.downed and q.hp < q.maxhp - 0.5]
            if not hurt:
                return 'alle Stehenden voll: keine Spende nötig'
            names = ', '.join('%s +%d' % (q.name, round(min(SINGER_HEAL, q.maxhp - q.hp))) for q in hurt)
            return '%s · %s' % (names, self._pay_note(SINGER_PRICE))
        return ''

    def npc_label(self, n, p, lab):
        g = self.g
        k = n.kind
        role = getattr(n, 'role', None)
        if k in ('cop', 'swat') and g.wanted > 0 and 0 < self.stars <= 2:
            return 'Bestechen (%d Cr): Fahndung löschen' % self.cop_price()
        if n.state != 'calm':
            return lab
        if self.gangs is not None and getattr(n, 'gang', None) is not None:
            return self.gangs.label(n, p) or lab
        if k in ('guard', 'heavy') and n.faction == 'corp' and not n.hostile_to_players(g) and not n.target_mark:
            return 'Bestechen (%d Cr): Türen auf, Augen zu' % self.price('guard')
        if k == 'barkeeper':
            return 'Glühwein-Spezial (%d Cr): +%d LP, +%d%% Schaden %d s' % (self.price('wine'), WINE_HEAL, round((WINE_DMG_MULT-1)*100), WINE_SECONDS)
        if role == 'informant':
            if not getattr(n, 'told', False):
                return 'Info kaufen (%d Cr): Geheimraum auf Karte, falls vorhanden' % self.price('info')
            return 'Schlüsselkarte kaufen (%d Cr)' % self.price('keycard')
        if k == 'fixer':
            if self.job is None:
                need, reward = self.fixer_terms(); return 'Auftrag: %d Gang-Mitglieder für %d Cr' % (need, reward)
            return 'Auftrag: %d/%d Gang-Mitglieder' % (min(self.job['n'], self.job['need']), self.job['need']) if not self.job['paid'] else 'Reden'
        if k == 'merc':
            return 'Anheuern (%d Cr): kämpft diese Ebene für euch' % self.price('merc')
        if k == 'streetdoc':
            if any(q.hp < q.maxhp - 1 and not q.downed for q in g.players):
                return 'Zusammenflicken (%d Cr): alle Stehenden voll heilen' % self.price('heal')
            if self.chip_ok():
                return 'Klon-Chip (%d Cr) - nur einer pro Lauf' % self.price('chip')
            return 'Reden'
        if k == 'dealer':
            return 'Munition auffüllen (%d Cr)' % self.price('ammo') if self.ammo_gain(p) else 'Munition voll (nichts zu kaufen)'
        if k == 'armorer':
            gain = self.plates_gain(p)
            return ('Panzerplatten (%d Cr): +%d Schild' % (self.price('plates'), gain)) if gain else 'Schild fast voll (nichts zu kaufen)'
        if k == 'drunk_santa':
            return 'Reden' if getattr(n, 'told', False) else 'Dem Weihnachtsmann aufhelfen'
        if role == 'singer':
            return 'Zuhören: %d Cr spenden, +%d LP für Stehende' % (SINGER_PRICE, SINGER_HEAL)
        if k in ('dj', 'bouncer', 'dealer', 'sani', 'fireman') or role == 'guest':
            return 'Reden'
        return lab

    def npc_interact(self, n, p):
        g = self.g
        k = n.kind
        role = getattr(n, 'role', None)
        if k in ('cop', 'swat') and g.wanted > 0 and 0 < self.stars <= 2:
            if self.pay(p, self.cop_price()):
                self.clear_wanted('Der Beamte steckt die Credits ein. Fahndung gelöscht.')
                self.say(n, 'Ich hab nichts gesehen. Frohes Fest.')
            return True
        if n.state != 'calm':
            return False
        if self.gangs is not None and getattr(n, 'gang', None) is not None:
            return self.gangs.interact(n, p)
        if k in ('guard', 'heavy') and n.faction == 'corp' and not n.hostile_to_players(g) and not n.target_mark:
            if self.pay(p, self.price('guard')):
                cnt = g.unlock_doors(n.x, n.y, 420)
                n.faction = 'civil'
                n.behavior = 'idle'
                self.say(n, 'Ich mach mal Pause. Lange Pause.')
                g.toast('Wache bestochen: %d Türen offen, er sieht weg.' % cnt, (120, 255, 200))
            return True
        if k == 'barkeeper':
            if not self.wine_worth(n, p):
                self.say(n, 'Du bist voll und schon warm. Spar dir die Credits.')
                return True
            if self.pay(p, self.price('wine')):
                healed = min(WINE_HEAL, max(0.0, p.maxhp - p.hp))
                p.hp = min(p.maxhp, p.hp + WINE_HEAL)
                p.buff_wine = max(p.buff_wine, WINE_SECONDS); p.buff_wine_max = WINE_SECONDS
                g.float_text(p.x, p.y - 60, 'Prost! +%d' % round(healed), (255, 200, 120))
                tips = [t for t in self.near_tips if 'Bar' not in t[2]]
                if tips and not getattr(n, 'told', False):
                    n.told = True
                    t = random.choice(tips)
                    what = 'Der Doc' if 'doc' in t[2] else 'Der Waffenhändler'
                    g.toast('Barkeeper: "%s sitzt %s von hier."' % (what, self.compass(p, t[0], t[1])), (255, 210, 150))
                else:
                    tip = self.gangs.tip(p) if self.gangs is not None else None
                    if tip and not getattr(n, 'told_g', False):
                        n.told_g = True
                        g.toast('Barkeeper: "%s"' % tip, (255, 210, 150))
                    else:
                        n.say('barkeeper', 1, True)
            return True
        if role == 'informant':
            if not getattr(n, 'told', False):
                if getattr(g, 'secret_shown', False) and not self.info_target():
                    n.told = True
                    self.say(n, 'Den Raum kennt ihr schon. Mehr hab ich nicht.')
                    return True
                if self.pay(p, self.price('info')):
                    n.told = True
                    g.secret_shown = True
                    msg = 'Info: Geheimraum auf der Karte markiert (M).'
                    tgt = self.info_target()
                    if tgt is not None:
                        msg += ' Euer Ziel "%s" steckt %s.' % (tgt.name.replace('Ziel: ', ''), self.compass(p, tgt.x, tgt.y))
                        tgt.alert_mark = 0.0
                    g.toast(msg, (120, 255, 200))
                    self.say(n, 'Von mir habt ihr das nicht.')
            elif self.pay(p, self.price('keycard')):
                p.add_item('keycard')
                g.float_text(p.x, p.y - 60, '+ Schlüsselkarte', (220, 255, 220))
                self.say(n, 'Frag nicht, woher.')
            return True
        if k == 'fixer':
            if self.job is None:
                need, reward = self.fixer_terms()
                self.job = {'need': need, 'n': 0, 'paid': False, 'reward': reward}
                self.say(n, 'Die Gang nervt. Räumt %d von denen weg.' % need, 4.0)
                g.toast('Nebenauftrag: %d Gang-Mitglieder ausschalten - %d Credits.' % (need, self.job['reward']), (255, 220, 120))
            else:
                n.say('fixer', 1, True)
                tip = self.gangs.tip(p) if self.gangs is not None else None
                if tip and not getattr(n, 'told', False):
                    n.told = True
                    g.toast('Fixerin: "%s"' % tip, (255, 210, 150))
            g.sfx('speech_blip', n.x, n.y, 0.5)
            return True
        if k == 'merc':
            if self.pay(p, self.price('merc')):
                n.faction = 'ally'
                n.follow = p
                n.maxhp = n.hp = n.maxhp + 20 * g.floor
                self.say(n, 'Deal. Wer ist dran?')
                g.toast('Die Söldnerin kämpft auf dieser Ebene für euch.', (120, 255, 160))
            return True
        if k == 'streetdoc':
            hurt = any(q.hp < q.maxhp - 1 and not q.downed for q in g.players)
            if not hurt:
                if self.chip_ok():
                    if g.buy_chip(self.price('chip')):
                        self.say(n, 'Frisch geklont. Nicht fallen lassen.')
                else:
                    self.say(n, 'Ihr seid gesund. Die Implantate da sind aber schick.')
            elif self.pay(p, self.price('heal')):
                for q in g.players:
                    if not q.downed:
                        q.hp = q.maxhp
                        g.puff(q.x, q.y - 20, (120, 255, 190), 10, glow=True, up=True)
                n.say('streetdoc', 1, True)
            return True
        if k == 'dealer':
            pr_ = self.price('ammo')
            if g.credits < pr_:
                self.pay(p, pr_)
            elif g.give_ammo(p):
                self.pay(p, pr_)
                n.say('dealer', 1, True)
            else:
                self.say(n, 'Du bist voll bis oben. Schau dir lieber die Ware an.')
            return True
        if k == 'armorer':
            if p.shield >= PLATES_CAP - 5:
                self.say(n, 'Mehr Platten und du kippst um.')
            elif self.pay(p, self.price('plates')):
                gain = self.plates_gain(p)
                p.shield = min(PLATES_CAP, p.shield + PLATES_SHIELD)
                g.float_text(p.x, p.y - 60, 'Panzerplatten +%d' % round(gain), (150, 200, 255))
                g.puff(p.x, p.y - 20, (150, 200, 255), 8, glow=True)
                n.say('armorer', 1, True)
            return True
        if k == 'drunk_santa':
            if not getattr(n, 'told', False):
                n.told = True
                self.say(n, 'Hohoho ... hier, für euch. Hick.', 4.0)
                g.add_pickup(random.choice(['gluehwein', 'cookie', 'medkit', 'shield', 'stim']), n.x + 20, n.y + 24, sure=True)
                g.drop_credits(n.x - 16, n.y + 24, 20 + 6 * g.floor)
                g.sfx('jingle', n.x, n.y, 0.6)
            else:
                n.say('drunk_santa', 1, True)
            return True
        if role == 'singer':
            if not any(not q.downed and q.hp < q.maxhp - 0.5 for q in g.players):
                self.say(n, 'Ihr steht schon aufrecht. Hebt euch die Credits auf.')
            elif g.credits >= SINGER_PRICE:
                g.credits -= SINGER_PRICE
                for q in g.players:
                    if not q.downed:
                        q.hp = min(q.maxhp, q.hp + SINGER_HEAL)
                n.say('singer', 1, True)
                g.sfx('jingle', n.x, n.y, 0.5)
                g.float_text(p.x, p.y - 60, 'Warm ums Herz: +%d' % SINGER_HEAL, (255, 220, 140))
            else:
                g.sfx('deny', p.x, p.y)
            return True
        grp = k if (k in D.BARKS and k not in ('hobo', 'hostage', 'reindeer')) else ('guest' if role == 'guest' else None)
        if grp:
            n.bark = None
            n.say(grp, 1, True)
            g.sfx('speech_blip', n.x, n.y, 0.5)
            return True
        return False

    # ------------------------------------------------------------------------------------------ wanted
    @staticmethod
    def _awake(n):
        # Fesseln ehrlich: Gefesselte melden/sehen nichts wie Schlafende.
        return (not getattr(n,'dead',False) and max(
            _finite(getattr(n,'sleep',0)), _finite(getattr(n,'stun',0)),
            _finite(getattr(n,'freeze',0)),
            _finite(getattr(n,'bound_t',0))) <= 0)

    def set_known(self, pos, seconds):
        # Echte Sichtung/Tatort: Suchanker sofort derselbe Ort, ein
        # falsches Signal ist damit ehrlich beendet statt weiter aktiv.
        self.known_pos=(float(pos[0]),float(pos[1]))
        self.search_anchor=self.known_pos
        self.known_t=max(_finite(getattr(self,'known_t',0.0)),_finite(seconds))
        self.decoy_t=0.0; self.decoy_pos=None

    def clear_knowledge(self):
        self.known_pos=None; self.search_anchor=None; self.known_t=0.0
        self.seen_now=False; self.decoy_t=0.0; self.decoy_pos=None

    def knowledge_label(self):
        # (Status, Ortstext) fuer HUD/Ansagen: nie 'letzter Sichtungsort'
        # behaupten, wenn es gar keine Sichtung gab.
        if int(getattr(self,'stars',0) or 0)>=5:
            return ('POSITION BEKANNT','Position bekannt')
        if _finite(getattr(self,'decoy_t',0.0))>0 and getattr(self,'decoy_pos',None) is not None:
            return ('FALSCHES SIGNAL','sie suchen am falschen Ort')
        if getattr(self,'known_pos',None) is not None and _finite(getattr(self,'known_t',0.0))>0:
            return ('SUCHE AM LETZTEN ORT','letzter echter Ort')
        if getattr(self,'search_anchor',None) is not None:
            return ('SUCHE AM ALTEN ORT','alter Suchbereich')
        return ('KEINE SICHTUNG','kein Ort bekannt, breite Suche')

    def witnesses(self, x, y):
        # Zeugen ehrlich: nur wach (kein Schlaf/Betäubung/Einfrieren),
        # Zivilist oder Polizist, echte Sichtlinie, begrenzte Reichweite.
        # Rudi (Rentier) und Gefangene melden nie; Tote melden nichts.
        g=self.g; out=[]
        for n in g.npcs:
            if n.dead or n.faction not in ('civil','law') or getattr(n,'ev_prisoner',False):
                continue
            if getattr(n,'kind',None) in ('reindeer','hostage'):
                continue
            if not self._awake(n):
                continue
            if math.hypot(n.x-x,n.y-y)<D.BAL['witness_range'] and g.world.los(n.x,n.y,x,y):
                out.append(n)
        return out

    def on_crime(self, victim):
        g=self.g
        key=id(victim) if victim is not None else 0
        dead=victim is not None and victim.dead
        recent = g.time-self.crime_cd.get(key,(-9,None))[0]<4.0 if isinstance(self.crime_cd.get(key),tuple) else False
        if not dead and recent:
            return
        self.crime_cd[key]=(g.time,victim)
        src=victim if victim is not None else min(g.players,key=lambda q:q.downed)
        wit=self.witnesses(src.x,src.y)
        law_victim=victim is not None and victim.faction=='law'
        # slow build-up: stray hit .25, theft .7, civilian kill 1.2, cop kill 2.2 before witness factor
        pts=1.2 if dead else 0.7 if victim is None else 0.25
        if law_victim:
            pts+=1.0 if dead else 0.35
        if dead and recent:
            pts=max(0.0,pts-(0.6 if law_victim else 0.25))  # Treffer wurde schon gezählt, Kill zählt nur den Rest
        if not wit and not law_victim:
            pts*=D.BAL['crime_unseen_mult']   # kein Zeuge: nur Gerücht, Ort bleibt unbekannt
        elif len(wit)>=D.BAL['witness_many']:
            pts*=D.BAL['witness_many_mult']
        self.heat=min(STAR_HEAT[-1]+4,self.heat+pts)
        self.last_crime_t=g.time
        old=self.stars; new=self.star_level()
        if wit:
            # Zeugen verraten den Tatort, nicht die aktuelle Bruder-Position
            # (getarnt oder längst weg = Polizei sucht am falschen Ort).
            self.set_known((src.x,src.y),D.BAL['crime_known_s'])
            w0=min(wit,key=lambda n:math.hypot(n.x-src.x,n.y-src.y))
            g.float_text(w0.x,w0.y-62,'ZEUG·IN MELDET!',(255,190,120),12)
        # Polizist als Opfer: Funk/Dispatch gibt volle Punkte, ohne Zeugen
        # aber keinen Ort. Ab 5 Sternen kennt die Polizei die Position
        # ohnehin (update_knowledge), hier nichts vortäuschen.
        if old==0 and new==0:
            fresh=g.time-self.warn_t>20; self.warn_t=g.time
            if fresh:
                if wit:
                    msg=('%d Zeugen haben es gesehen. Noch ist es nur ein Verdacht.'%len(wit)
                         if len(wit)>1 else 'Ein Zeuge hat es gesehen. Noch ist es nur ein Verdacht.')
                elif law_victim:
                    msg='Polizei-Funk meldet den Angriff. Euren Ort kennt sie nicht.'
                else:
                    msg='Niemand hat es gesehen. Nur Gerüchte: Verdacht steigt ein wenig.'
                g.toast(msg,(255,190,120))
            return
        self.stars=max(old,new); self.peak_stars=max(self.peak_stars,self.stars)
        g.wanted=max(g.wanted,40.0+7*self.stars); g.wanted_stars=self.stars
        if self.stars>old:
            why='Diebstahl' if victim is None else ('Polizist ' if law_victim else 'Zivilist ')+('getötet' if dead else 'getroffen')
            self.reason=[why,g.time+7.0]
            g.float_text(src.x,src.y-74,'★ '*self.stars+why,(255,214,90),13)
            g.toast('Fahndungsstufe %d: %s.'%(self.stars,STAR_NAMES[self.stars]),(255,120,120))
            if self.stars==6:
                g.toast('MaxTac hält euch für Cyberpsychos. Terminator-Polizei ist unterwegs.',(255,80,80))
        if old==0:
            self.next_cops=random.uniform(*PATROL_FIRST)
            self.leavers=[n for n in self.leavers if n.faction!='law']
            for n in g.npcs:
                if getattr(n,'ev_leave',False) and not n.dead:
                    n.ev_leave=False; n.ev_goal=None
            for v in self.vehicles:
                if v.get('police') and v.get('leaving') is not None:
                    v['leaving']=None
            self.leave_toast=False

    def cop_price(self):
        b,per=PRICE['cop']
        return self.cost(b*max(1,self.stars)**2,per)

    def chip_ok(self):
        g=self.g
        try:
            return hasattr(g,'buy_chip') and (g.can_buy_chip() if hasattr(g,'can_buy_chip') else True)
        except Exception:
            return False

    def star_level(self):
        return sum(1 for h in STAR_HEAT if self.heat>=h)

    def event_cops(self):
        return sum(1 for n in self.g.npcs if not n.dead and getattr(n,'ev_cop',False) and not getattr(n,'ev_fortress_guard',False))

    def retire(self,n):
        if n is not None and not n.dead and n not in self.leavers:
            self.leavers.append(n)

    def clear_wanted(self,msg):
        g=self.g; self.stars=0; self.heat=0.0; self.cop_warn=0.0; self.cop_sent=False
        self.reason=None; self.clear_knowledge(); g.wanted=0.0; g.wanted_stars=0
        g.toast(msg,(160,220,255)); self.stand_down()

    def stand_down(self,only=None):
        g=self.g; walkers=0
        for n in g.npcs:
            if n.faction!='law' or n.dead or (only is not None and n not in only):
                continue
            if getattr(n,'ev_fortress_guard',False):
                continue
            n.provoked=n.alerted=False
            if n.target is not None and n.target.is_player:
                n.target=None; n.state='calm'
            if not getattr(n,'ev_cop',False):
                continue
            if n.state=='search': n.state='calm'
            n.path=None; v=getattr(n,'ev_car',None)
            if v is not None and not v['done'] and v['state']=='stopped':
                n.ev_leave=True; n.ev_speed=1.0
                side=44 if n.y>=v['y'] else -44
                n.ev_goal=(v['x']+(0 if v['o']=='h' else side),v['y']+(side if v['o']=='h' else 0)); walkers+=1
            else:
                org=getattr(n,'ev_origin',None)
                if org is not None:
                    n.ev_leave=True; n.ev_goal=org; walkers+=1
                self.retire(n)
        cars=0
        for v in self.vehicles:
            if v.get('police') and v['state']=='stopped' and v.get('hold') and (only is None or any(n in only for n in v['crew'])):
                v['leaving']=LEAVE_TIMEOUT; cars+=1
        self.leave_toast=cars>0
        if not cars and walkers:
            g.toast('Die Streife zieht ab.',(160,220,255))

    def police_target_pos(self):
        g=self.g
        if self.stars>=5:
            p=min([q for q in g.players if not q.downed] or g.players,key=lambda q:q.x+q.y)
            return (p.x,p.y)
        if self.known_pos is not None:
            return self.known_pos
        if getattr(self,'search_anchor',None) is not None:
            return self.search_anchor
        # No sighting yet: one fixed map point, never magically around the players.
        self.search_anchor=(g.world.w*T/2,g.world.h*T/2)
        return self.search_anchor

    def update_knowledge(self,dt):
        g=self.g; self.seen_now=False
        if self.stars>=5:
            p=min([q for q in g.players if not q.downed] or g.players,key=lambda q:q.x+q.y)
            self.known_pos=(p.x,p.y); self.known_t=999; self.seen_now=True
            g.wanted=max(g.wanted,35.0); return
        for n in g.active:
            if n.faction!='law' or getattr(n,'ev_prisoner',False) or not self._awake(n):
                continue
            sight=_finite(getattr(n,'sight',0.0))
            if sight<=0:
                continue
            for q in g.players:
                if not q.downed and _finite(getattr(q,'cloak',0.0))<=0 and math.hypot(n.x-q.x,n.y-q.y)<sight and g.world.los(n.x,n.y,q.x,q.y):
                    self.set_known((q.x,q.y),D.BAL['police_known_base_s']+D.BAL['police_known_per_star_s']*self.stars)
                    self.seen_now=True
                    if self.stars>0:
                        g.wanted=max(g.wanted,D.BAL['police_seen_wanted_base_s']+D.BAL['police_seen_wanted_per_star_s']*self.stars)
                    return
        self.known_t=max(0.0,_finite(getattr(self,'known_t',0.0))-dt)
        if self.known_t<=0 and self.stars<5:
            if self.known_pos is not None: self.search_anchor=self.known_pos
            self.known_pos=None
            if _finite(getattr(self,'decoy_t',0.0))<=0:
                self.decoy_pos=None

    def ambient_patrol(self):
        g=self.g
        if self.boss_floor or getattr(g,'indoor',False) or not self.lanes:
            return
        p=random.choice(g.players)
        if random.random()<0.65:
            self.send('police',p.x+random.uniform(-500,500),p.y+random.uniform(-500,500),None,stop=False)
        else:
            pos=self.out_spot(520,850,(C.T_SIDEWALK,C.T_STREET))
            if pos:
                for i in range(2):
                    n=self.spawn('cop',pos[0]+i*36,pos[1],'wander',ev_cop=True,ev_ambient=True,ev_origin=pos,ev_speed=0.8)
                    n.ev_goal=(pos[0]+random.uniform(-500,500),pos[1]+random.uniform(-500,500))
                    self.retire(n)

    def raid(self):
        g=self.g; pos=self.police_target_pos(); crew=[]
        kinds=['cop','cop','swat'] if self.stars==3 else ['swat','swat','cop','cop'] if self.stars==4 else ['maxtac','swat','swat','cop'] if self.stars==5 else ['terminator','maxtac','maxtac','swat']
        if getattr(g,'solo',False): kinds=kinds[:-1]
        for i,kind in enumerate(kinds):
            if self.event_cops()>=MAX_EVENT_COPS: break
            spot=self.out_spot(430,700,(C.T_SIDEWALK,C.T_STREET,C.T_SNOW),around=pos) or pos
            n=self.spawn(kind,spot[0]+random.uniform(-35,35),spot[1]+random.uniform(-35,35),'wander',ev_cop=True,ev_patrol=True,ev_raid=True,ev_origin=spot,ev_speed=1.0)
            n.ev_goal=(pos[0]+random.uniform(-180,180),pos[1]+random.uniform(-180,180)); crew.append(n)
        if crew:
            g.toast('Razzia: Polizei durchsucht das Gebiet: %s.'%self.knowledge_label()[1],(255,150,120))
            g.sfx('siren_far',None,None,0.5)

    def update_wanted(self,dt):
        g=self.g
        self.update_knowledge(dt)
        if self.stars<=0:
            if self.heat>0 and g.time-self.last_crime_t>45:
                self.heat=max(0.0,self.heat-dt*0.03)
            self.ambient_patrol_t-=dt
            if self.ambient_patrol_t<=0:
                self.ambient_patrol_t=random.uniform(*AMBIENT_PATROL_EVERY); self.ambient_patrol()
            return
        # hiding works below 5 stars: unseen time burns the timer and slowly the heat
        if not self.seen_now and self.stars<5 and g.time-self.last_crime_t>18:
            self.heat=max(STAR_HEAT[self.stars-1]-0.01,self.heat-dt*0.012)
        if g.wanted<=0:
            self.stars-=1; self.heat=STAR_HEAT[self.stars-1]-0.01 if self.stars else 0.0
            g.wanted_stars=self.stars
            if self.stars>0:
                g.wanted=38.0+6*self.stars
                g.toast('Ein Stern weniger: jetzt %d. Verstecken hilft.'%self.stars,(160,220,255))
            else:
                self.clear_wanted('Die Fahndung wurde eingestellt.')
            return
        if self.boss_floor or getattr(g,'indoor',False):
            return
        if self.stars>=3:
            self.raid_t-=dt
            if self.raid_t<=0:
                self.raid_t=random.uniform(*RAID_EVERY); self.raid()
        if self.cop_warn>0:
            self.cop_warn-=dt
            if not self.cop_sent and self.cop_warn<=PATROL_RUN:
                self.cop_sent=True
                try: self.dispatch()
                except Exception as e: print('events: dispatch failed',repr(e))
            return
        self.next_cops-=dt
        if self.next_cops<=0:
            if self.event_cops()>MAX_EVENT_COPS-2:
                self.next_cops=15.0; return
            self.next_cops=random.uniform(*PATROL_EVERY)*(0.75 if self.stars>=5 else 1.0)
            self.cop_warn=PATROL_WARN; self.cop_sent=False
            what=('Streife','Zwei Streifenwagen','SEK-Kolonne','SEK mit Straßensperre','MaxTac-Vorauskommando','MAXTAC mit Terminator-Polizei')[self.stars-1]
            where=self.knowledge_label()[1]
            g.toast('Fahndung: %s in %d s, %s.'%(what,PATROL_WARN,where),(255,150,120))
            g.sfx('siren_far',None,None,0.5)

    def lane_for(self, tx, ty, reach=LANE_REACH):
        best, bd = None, reach
        for l in self.lanes:
            o, c, a, b = l
            along, across = (tx, ty) if o == 'h' else (ty, tx)
            d = abs(across - c) + max(0, a - along, along - b)
            if d < bd:
                best, bd = l, d
        return best

    def dispatch(self):
        """the announced patrol sets off. 1 star: one car with 2 cops. 2 stars: two cars in a column, 3 cops.
        3 stars: SEK van with 4 and a roadblock of two cars across the street. No street nearby: they come on foot."""
        g = self.g
        tx, ty = self.police_target_pos()      # below 5 stars: last known place, never live player position
        class _P: pass
        p = _P(); p.x, p.y = tx, ty
        room = MAX_EVENT_COPS - self.event_cops()
        if room <= 0:
            return
        st = max(1, min(6, self.stars))
        plan = ([('police', 2)], [('police', 2), ('police', 1)], [('van', 4)],
                [('van', 4), ('police', 2)], [('van', 4), ('police', 2), ('police', 2)],
                [('van', 5), ('police', 2), ('police', 2)])[st - 1]
        lane = self.lane_for(p.x, p.y)
        if lane is None:
            self.foot_patrol(p, min(room, sum(k for _, k in plan)))
            return
        vs = self.send_column(plan, p.x, p.y, lane, self.unload_cops)
        if not vs:
            self.foot_patrol(p, min(room, sum(k for _, k in plan)))
            return
        lead = vs[0]
        run = abs(lead['stop'] - lead['s'])
        wait = max(0.0, self.cop_warn - (run / VEH_SPEED + 0.8))
        for v in vs:
            v['delay'] = wait
        if st >= 4 and room >= 7:                  # roadblock on the far side of the brothers: two cars across the street
            o, c, a, b = lane
            d = lead['d']
            at = lead['stop'] + d * 340
            if not (a + 80 <= at <= b - 80):
                at = max(a + 80, min(b - 80, at))
            if abs(at - lead['stop']) >= 220:
                for i in range(2):
                    v = self.send('police', 0, 0, self.unload_cops, lane=lane, d=-d, stop_at=at + d * i * 74, force=True,
                                  side=(1 if i else -1), max_run=VEH_SPEED * 4.2)
                    if v is not None:
                        v.update(delay=wait + 0.6 * i, n_cops=1, across=True, police=True)
            else:                                  # short street: the two cars follow the van and block the road behind it
                for i in range(2):
                    v = self.send('police', 0, 0, self.unload_cops, lane=lane, d=d, stop_at=lead['stop'] - d * (COLUMN_GAP + 30 + i * 96), force=True,
                                  back=(i + 1) * COLUMN_GAP, max_run=VEH_SPEED * 4.2 + (i + 1) * COLUMN_GAP)
                    if v is not None:
                        v.update(delay=wait, n_cops=1, across=True, police=True)

    def send_column(self, plan, tx, ty, lane, cb, max_run=VEH_SPEED * 4.2):
        """vehicles driving up behind each other on one lane; plan = [(kind, cops), ...]; returns the vehicles"""
        o, c, a, b = lane
        along = tx if o == 'h' else ty
        d = 1 if abs(along - a) < abs(along - b) else -1          # come in from the nearer end
        stop = max(a + 60, min(b - 60, along))
        out = []
        for i, (kind, k) in enumerate(plan):
            v = self.send(kind, tx, ty, cb, lane=lane, d=d, stop_at=stop - d * i * COLUMN_GAP, force=True, max_run=max_run, back=i * COLUMN_GAP)
            if v is not None:
                v.update(n_cops=k, police=True)
                out.append(v)
        return out

    def edge_spot(self, p):
        """where a patrol without a car walks in from: open ground near the map edge (or at least far out of sight)"""
        g = self.g
        w = g.world
        best, bd = None, 1e9
        for _ in range(60):
            side = random.randrange(4)
            tx = random.randrange(1, w.w - 1) if side < 2 else (random.randrange(1, 4) if side == 2 else random.randrange(w.w - 4, w.w - 1))
            ty = random.randrange(1, w.h - 1) if side >= 2 else (random.randrange(1, 4) if side == 0 else random.randrange(w.h - 4, w.h - 1))
            if w.tile(tx, ty) not in C.OUTDOOR_TILES or w.blocked(tx, ty) or not w.walk_ai(tx, ty):
                continue
            if getattr(g, 'is_indoor', None) is not None and g.is_indoor(tx * T + T / 2, ty * T + T / 2):
                continue    # Ebene 9: keine Fußstreife aus der Lobby
            x, y = tx * T + T / 2, ty * T + T / 2
            d = min(math.hypot(q.x - x, q.y - y) for q in g.players)
            if 420 < d < bd:
                best, bd = (x, y), d
        if best is not None and bd < 1500:
            try:
                if g.world.path(best[0], best[1], p.x, p.y):
                    return best
            except Exception:
                pass
        return self.out_spot(480, 760, C.OUTDOOR_TILES, around=p) or self.out_spot(380, 900, C.FLOOR_TILES, around=p) or best

    def foot_patrol(self, p, k):
        g = self.g
        pos = self.edge_spot(p)
        if pos is None or k <= 0:
            return
        crew = []
        for i in range(k):
            kind = ('terminator' if i == 0 else 'maxtac' if i < 3 else 'swat') if self.stars >= 6 else ('maxtac' if i == 0 else 'swat' if i < 3 else 'cop') if self.stars >= 5 else ('swat' if i < 2 else 'cop') if self.stars >= 3 else 'cop'
            n = self.spawn(kind, pos[0] + random.uniform(-40, 40), pos[1] + random.uniform(-40, 40), 'wander', ev_cop=True, ev_patrol=True,
                           ev_origin=pos, ev_speed=1.0)
            n.ev_goal = (p.x + random.uniform(-160, 160), p.y + random.uniform(-160, 160))
            crew.append(n)
        self.patrols += 1
        g.toast('Die Polizei kommt zu Fuß - %s.' % self.compass(p, pos[0], pos[1]), (255, 150, 120))
        return crew

    def unload_cops(self, v):
        g = self.g
        if self.stars <= 0:                         # called off on the way: the car turns around - and says so
            v['wait'] = 2.0
            if g.near_player(v['x'], v['y'], 700) and g.time - getattr(self, 'turn_t', -99) > 20:
                self.turn_t = g.time
                g.toast('Fahndung eingestellt - die Streife dreht wieder ab.', (160, 220, 255))
            return
        n_c = min(v.get('n_cops', 2), MAX_EVENT_COPS - self.event_cops())
        van = v['kind'] == 'van'
        lead = not v.get('across') and not any(q is not v and q.get('police') and q['crew'] for q in self.vehicles)
        for i in range(n_c):
            if self.stars >= 6:
                kind = 'terminator' if (lead and i == 0) else 'maxtac' if i < 3 else 'swat'
            elif self.stars >= 5:
                kind = 'maxtac' if i < 2 else 'swat' if i < 4 else 'cop'
            elif self.stars >= 3:
                kind = 'swat' if i < 3 else 'cop'
            else:
                kind = 'swat' if (self.stars == 2 and i == 0 and g.floor >= 4 and lead) else 'cop'
            off = random.choice((-46, 46))          # they get out NEXT to the road, on either side of the car
            along = random.uniform(-40, 40)
            x, y = (v['x'] + along, v['y'] + off) if v['o'] == 'h' else (v['x'] + off, v['y'] + along)
            n = self.spawn(kind, x, y, 'idle' if v.get('across') else 'wander', ev_cop=True, ev_car=v, ev_speed=1.0)
            v['crew'].append(n)
            p = min(g.players, key=lambda q: math.hypot(q.x - n.x, q.y - n.y) + (9999 if q.downed else 0))
            if v.get('across'):
                n.ev_post = True                    # the roadblock crew stays at its car
                n.ang = math.atan2(p.y - n.y, p.x - n.x)
            else:
                n.ev_patrol = True                  # these walk to the brothers until they see them (see chase())
                n.alert(g, self.police_target_pos(), spread=False)
            if i == 0 and lead:
                n.say('cop_arrive', 1, True)
        if n_c > 0:
            v['hold'] = True                        # the car WAITS for its crew: it only leaves when the manhunt is over
            self.patrols += 0 if v.get('across') or not lead else 1
        else:
            v['wait'] = 3.0

    def chase(self):
        """patrol cops keep walking to the brothers until they see them - that is what makes the police reliable.
        A cop who is stuck on his way (a locked door) uses the police master key."""
        g = self.g
        w = g.world
        live = [q for q in g.players if not q.downed] if self.stars >= 5 else []   # only 5-6 stars: permanent knowledge
        for n in g.npcs:
            if n.dead or not getattr(n, 'ev_cop', False) or n.state == 'combat':
                continue
            leave = getattr(n, 'ev_leave', False)
            if self.stars > 0 and not leave and getattr(n, 'ev_patrol', False):
                tx, ty = self.police_target_pos()
                # search spread around the last known place; fresh sightings tighten it
                spread = 40 if self.seen_now or self.stars >= 5 else 260
                tx += ((hash(id(n)) % 200) - 100) / 100.0 * spread
                ty += ((hash(id(n) * 7) % 200) - 100) / 100.0 * spread
                far = abs(tx - n.x) + abs(ty - n.y) > 130
                n.ev_goal = (tx, ty) if far else (n.x + random.uniform(-260, 260), n.y + random.uniform(-260, 260))
                if far and n.state == 'search' and n.search_t < 4.0:
                    n.state = 'calm'                # do not stand around 'searching' at the kerb: keep walking
            eg = getattr(n, 'ev_goal', None)
            if eg is None or abs(eg[0] - n.x) + abs(eg[1] - n.y) < 60:
                n._ev_last = None
                continue
            last = getattr(n, '_ev_last', None)
            if last is None or abs(n.x - last[0]) + abs(n.y - last[1]) > 14:
                n._ev_last = (n.x, n.y, g.time, 0 if last is None else last[3])
            elif g.time - last[2] > 2.4:
                tx, ty = int(n.x // T), int(n.y // T)
                for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
                    if w.tile(tx + dx, ty + dy) == C.T_DOOR_LOCKED:
                        w.set_tile(tx + dx, ty + dy, C.T_DOOR)
                        g.sfx('hack_done', n.x, n.y, 0.4)
                        break
                n.path = None
                n.path_t = 0
                n._ev_last = (n.x, n.y, g.time, last[3] + 1)
                if last[3] >= 2 and leave and not g.near_player(n.x, n.y, 460):
                    n.dead = True                   # cannot get back and nobody is looking: he is simply gone
                    n._ev_seen = True

    def update_police_cars(self, dt):
        g = self.g
        for v in self.vehicles:
            if not v.get('police') or v['state'] != 'stopped':
                continue
            crew = [n for n in v['crew'] if not n.dead]
            if v.get('leaving') is not None:
                v['leaving'] -= dt
                wait = False
                for n in crew:
                    if not getattr(n, 'ev_leave', False):
                        continue
                    if n.state == 'calm' and abs(n.x - v['x']) < 70 and abs(n.y - v['y']) < 70:
                        n.dead = True               # gets in
                        n._ev_seen = True
                        g.puff(n.x, n.y - 10, (150, 170, 210), 2, speed=30, life=0.4)
                    else:
                        wait = True
                if not wait or v['leaving'] <= 0:
                    for n in crew:
                        if not n.dead:
                            n.ev_leave = False
                            n.ev_car = None
                            self.retire(n)
                    v['leaving'] = None
                    v['hold'] = False
                    v['wait'] = 0.9
                    if v['kind'] == 'van' or v.get('across'):      # SEK and roadblock drive back the way they came (never through each other)
                        o, c, a, b = v['lane']
                        v['d'] = -v['d']
                        v['end'] = b + 80 if v['d'] > 0 else a - 80
                    if self.leave_toast:
                        self.leave_toast = False
                        g.toast('Die Streife zieht ab.', (160, 220, 255))
            elif v.get('hold') and not crew and not v.get('abandoned'):
                v['abandoned'] = True               # nobody left to drive it: it stays where it is, beacon off
            elif v.get('abandoned') and not g.near_player(v['x'], v['y'], 950):
                v['done'] = True

    # ------------------------------------------------------------------------------------------ vehicles
    def send(self, kind, tx, ty, on_arrive=None, stop=True, max_run=None, lane=None, d=None, stop_at=None, force=False, back=0.0, side=None):
        if not self.lanes or (not force and sum(1 for q in self.vehicles if not q.get('police')) >= 3) or len(self.vehicles) >= 9:
            return None
        if lane is None:
            def dist(l):
                o, c, a, b = l
                along, across = (tx, ty) if o == 'h' else (ty, tx)
                return abs(across - c) + max(0, a - along, along - b)
            lane = min(self.lanes, key=dist)
        o, c, a, b = lane
        along = tx if o == 'h' else ty
        if d is None:
            d = 1 if abs(along - a) < abs(along - b) else -1          # come in from the nearer end
            d = d if random.random() < 0.8 else -d
        s0, s1 = (a - 80, b + 80) if d > 0 else (b + 80, a - 80)
        st = stop_at if stop_at is not None else (max(a + 60, min(b - 60, along)) if stop else None)
        v = {'kind': kind, 'o': o, 'c': c + (side if side is not None else d) * T * 0.55 * (1 if o == 'h' else -1), 's': s0 - d * back, 'end': s1, 'd': d,
             'stop': st, 'state': 'in', 'wait': 0.0, 'cb': on_arrive,
             'spd': 0.0, 'crew': [], 'x': 0, 'y': 0, 'done': False, 't': 0.0, 'siren': False, 'lane': lane}
        if max_run is not None and v['stop'] is not None and abs(v['stop'] - v['s']) > max_run:
            v['s'] = v['stop'] - d * max_run        # start closer (still far off screen) so the announced time holds
        self.place(v)
        self.vehicles.append(v)
        return v

    def place(self, v):
        if v['o'] == 'h':
            v['x'], v['y'] = v['s'], v['c']
        else:
            v['x'], v['y'] = v['c'], v['s']

    def update_vehicles(self, dt):
        g = self.g
        for v in self.vehicles:
            if v.get('delay', 0) > 0:
                v['delay'] -= dt
                continue
            v['t'] += dt
            top = VEH_SPEED if v['state'] != 'out' else VEH_SPEED_OUT
            want = top
            if v['state'] == 'in' and v['stop'] is not None:
                rem = (v['stop'] - v['s']) * v['d']
                if rem <= 4 or (rem < 400 and v['spd'] < 5 and v.get('blk', 0.0) > 1.5):
                    v['state'] = 'stopped'
                    v['spd'] = 0
                    v['wait'] = 6.0
                    if v['cb']:
                        try:
                            v['cb'](v)
                        except Exception as e:
                            print('events: vehicle callback failed', repr(e))
                    continue
                want = min(top, 40 + rem * 1.6)
            elif v['state'] == 'stopped':
                v['wait'] -= dt
                if v['wait'] <= 0 and (not v.get('hold') or (v['wait'] < -45 and not v.get('police'))):
                    v['state'] = 'out'
                continue
            # brake for the brothers - and for the vehicle in front (a convoy keeps its distance)
            dx, dy = (v['d'], 0) if v['o'] == 'h' else (0, v['d'])
            for p in g.players:
                ax = (p.x - v['x']) * dx + (p.y - v['y']) * dy
                lat = abs((p.x - v['x']) * dy - (p.y - v['y']) * dx)
                if -64 < ax < 170 and lat < 46:        # never drive into, over or through a brother
                    want = 0
            for q in self.vehicles:
                if q is not v and q['o'] == v['o'] and q['d'] == v['d'] and abs(q['c'] - v['c']) < 30 and q.get('delay', 0) <= 0:
                    gap = (q['s'] - v['s']) * v['d']
                    if 0 < gap < 124:
                        want = min(want, max(0.0, (gap - 108) * 6))
            v['blk'] = v.get('blk', 0.0) + dt if want == 0 else 0.0      # held up for 1.5 s: the crew gets out right here
            v['spd'] += max(-520 * dt, min(VEH_ACCEL * dt, want - v['spd']))
            v['s'] += v['d'] * v['spd'] * dt
            self.place(v)
            if not v['siren'] and g.near_player(v['x'], v['y'], 700):
                v['siren'] = True
                g.sfx('siren_far', None, None, 0.45)
            if (v['end'] - v['s']) * v['d'] <= 0 or v['t'] > 240 or (v['t'] > 150 and not g.near_player(v['x'], v['y'], 760)):
                v['done'] = True
                for n in v['crew']:
                    if not n.dead and getattr(n, 'ev_goal', None) is not None:
                        n.dead = True          # crew that was walking back simply leaves with the car
        self.vehicles = [v for v in self.vehicles if not v['done']]

    def crew_back(self, v, crew):
        for n in crew:
            if not n.dead:
                n.ev_goal = (v['x'] + random.uniform(-30, 30), v['y'] + (40 if v['o'] == 'h' else 0))
        v['crew'] = list(crew)
        v['hold'] = False
        v['wait'] = 5.0

    # ------------------------------------------------------------------------------------------ incidents
    def gawk(self, x, y):
        g = self.g
        k = 0
        for n in g.active:
            if n.kind == 'civilian' and n.state == 'calm' and getattr(n, 'role', None) is None and n.room is None and k < 4:
                d = math.hypot(n.x - x, n.y - y)
                if 150 < d < 460:
                    n.ev_goal = (x + (n.x - x) / d * 150, y + (n.y - y) / d * 150)
                    n.say('ev_watch', 0.8, True)
                    self.gawkers.append([n, 14.0])
                    k += 1

    def start_incident(self):
        g = self.g
        opts = ['fire', 'fire', 'firefight', 'drone', 'santa', 'patrol', 'patrol']
        if any(n.kind == 'merchant' and not n.dead and not g.near_player(n.x, n.y, 650) for n in g.npcs):
            opts.append('shakedown')               # only while the brothers are elsewhere; then it waits for them
        if g.tree is not None and not g.near_player(g.tree.x, g.tree.y, 560):
            opts.append('carol')
        done = getattr(self, 'done_types', None)
        if done is None:
            done = self.done_types = []
        fresh = [o for o in opts if o not in done[-3:]]
        typ = random.choice(fresh or opts)
        war = self.gangs is not None and self.gangs.war_due(self.inc_count)
        if war:
            typ = 'gangwar'                        # the one big event of the floor goes first
        else:
            done.append(typ)
        inc = {'type': typ, 't': 0.0, 'state': 0}
        if war:
            if not self.gangs.start_war(inc):
                self.gangs.war_done = True
                return
        if typ == 'fire':
            cands = [p for p in g.props if not p.dead and p.kind in ('dumpster', 'car', 'crate') and p.room is None
                     and g.world.outdoor_px(p.x, p.y) and not (getattr(g, 'is_indoor', None) is not None and g.is_indoor(p.x, p.y)) and 340 < min(math.hypot(q.x - p.x, q.y - p.y) for q in g.players) < 800]
            if cands:
                pr = random.choice(cands)
                pos = (pr.x, pr.y)
            else:
                pos = self.out_spot(360, 650)
            if not pos:
                return
            z = [pos[0], pos[1], 78, 70.0, None, 'fire', None]
            g.zones.append(z)
            inc.update(zone=z, x=pos[0], y=pos[1], crew=[], v=None)
            if g.near_player(pos[0], pos[1], 520):
                g.toast('Es brennt! Die Feuerwehr ist alarmiert.', (255, 170, 90))
            self.gawk(pos[0], pos[1])
        elif typ == 'firefight':
            pos = self.out_spot(700, 980, (C.T_STREET,))          # off screen: something to hear and walk to, or not
            if not pos or (getattr(g, 'is_indoor', None) is not None and g.is_indoor(pos[0], pos[1])):
                return                                            # (floor 9: never in the street-paved lobby hall under the roof)
            crew = []
            for i in range(2):
                crew.append(self.spawn(random.choice(('thug', 'gunner')), pos[0] - 130 + random.uniform(-30, 30), pos[1] + random.uniform(-40, 40), 'idle'))
                crew.append(self.spawn('guard' if g.floor >= 3 else 'cop', pos[0] + 130 + random.uniform(-30, 30), pos[1] + random.uniform(-40, 40), 'idle',
                                       ev_cop=g.floor < 3))
            inc.update(x=pos[0], y=pos[1], crew=crew)
        elif typ == 'shakedown':
            m = next(n for n in g.npcs if n.kind == 'merchant' and not n.dead and not g.near_player(n.x, n.y, 650))
            pos = self.out_spot(160, 420, (C.T_SIDEWALK, C.T_STREET), around=(m.x, m.y)) or (m.x, m.y + 90)
            crew = [self.spawn('thug' if i else 'gunner', pos[0] + i * 24, pos[1], 'idle') for i in range(2)]
            for n in crew:
                n.ev_goal = (m.x + random.uniform(-40, 40), m.y + 50)
            inc.update(crew=crew, m=m, x=m.x, y=m.y, seen=0.0, told=False)
        elif typ == 'drone':
            pos = self.out_spot(140, 300, (C.T_SIDEWALK, C.T_STREET, C.T_SNOW))
            if not pos:
                return
            self.drones.append({'x': pos[0] - 700, 'y': pos[1] - 420, 'tx': pos[0], 'ty': pos[1], 'state': 0, 't': 0.0})
            g.sfx('drone_pass', pos[0], pos[1], 0.6)
            inc['life'] = 1.0
        elif typ == 'santa':
            pos = self.out_spot(260, 520, (C.T_SIDEWALK, C.T_SNOW))
            if not pos or any(n.kind == 'drunk_santa' and not n.dead for n in g.npcs):
                return
            n = self.spawn('drunk_santa', pos[0], pos[1], 'idle', hat=True)
            n.say('drunk_santa', 1, True)
            inc['life'] = 1.0
        elif typ == 'carol':
            tr = g.tree
            crew = []
            for i in range(3):
                n = self.spawn('civilian', tr.x - 44 + i * 44, tr.y + 84, 'idle', role='singer')
                n.ang = math.pi / 2
                crew.append(n)
            inc.update(crew=crew, x=tr.x, y=tr.y + 84)
            self.gawk(tr.x, tr.y + 84)
        elif typ == 'patrol':
            p = random.choice(g.players)
            if not self.send('police', p.x, p.y, None, stop=False):
                return
            inc['life'] = 1.0
        self.incidents.append(inc)
        self.inc_count += 1

    def update_incident(self, inc, dt):
        """returns False when the incident is over"""
        g = self.g
        inc['t'] += dt
        typ = inc['type']
        if 'life' in inc:
            return inc['t'] < 20
        if typ == 'gangwar':
            return self.gangs.update_war(inc, dt)
        if typ == 'firefight':
            crew = [n for n in inc['crew'] if not n.dead]
            if inc['t'] > 45 or len({n.faction for n in crew}) < 2:
                for n in crew:                      # whoever is left drifts off instead of becoming one more enemy pack
                    self.retire(n)
                return False
            return True
        if typ == 'fire':
            z = inc['zone']
            if z not in g.zones:
                if inc['v'] is not None and inc['state'] < 3:
                    self.crew_back(inc['v'], inc['crew'])
                return False
            if inc['state'] == 0 and inc['t'] > 7:
                inc['state'] = 1

                def arrive(v, inc=inc):
                    if inc['zone'] not in g.zones:        # burnt out before they got here
                        v['wait'] = 2.5
                        return
                    v['hold'] = True
                    for i in range(2):
                        n = self.spawn('fireman', v['x'] + i * 30 - 15, v['y'] + 40, ev_speed=1.1)
                        d = math.hypot(n.x - inc['x'], n.y - inc['y']) or 1
                        n.ev_goal = (inc['x'] + (n.x - inc['x']) / d * 125 + i * 30, inc['y'] + (n.y - inc['y']) / d * 125)
                        inc['crew'].append(n)
                    inc['crew'][0].say('fireman', 1, True)
                    inc['state'] = 2
                    inc['jet'] = 0.0
                inc['v'] = self.send('fire', inc['x'], inc['y'], arrive)
                if inc['v'] is None:
                    z[3] = min(z[3], 25.0)
            elif inc['state'] == 2:
                crew = [n for n in inc['crew'] if not n.dead]
                if not crew or inc['t'] > 60:
                    z[3] = min(z[3], 1.0)
                    return True
                for n in crew:
                    if math.hypot(n.x - inc['x'], n.y - inc['y']) < 220 and n.state == 'calm':
                        n.ang = math.atan2(inc['y'] - n.y, inc['x'] - n.x)
                        inc['jet'] += dt / len(crew)
                        if random.random() < dt * 14:
                            tx, ty = inc['x'] + random.uniform(-z[2], z[2]) * 0.6, inc['y'] + random.uniform(-z[2], z[2]) * 0.5
                            g.beams.append([n.x + math.cos(n.ang) * 14, n.y - 22, tx, ty, (110, 180, 255), 0.14, 0.14, 4])
                            g.puff(tx, ty, (220, 235, 255), 2, up=True, speed=60, life=0.7, size=4)
                z[2] = max(20, 78 - inc['jet'] * 14)
                if inc['jet'] > 4.0:
                    g.puff(inc['x'], inc['y'] - 10, (230, 235, 245), 26, up=True, speed=120, life=1.2, size=5)
                    z[3] = 0.01
                    inc['state'] = 3
                    crew[0].say('fireman', 1, True)
                    self.crew_back(inc['v'], inc['crew'])
            return True
        if typ == 'shakedown':
            crew = [n for n in inc['crew'] if not n.dead]
            m = inc['m']
            if not crew:
                if not m.dead and g.near_player(m.x, m.y, 600):
                    self.shop_factor = 0.7
                    self.reprice()
                    self.say(m, 'Ihr habt was gut bei mir: 30 % Rabatt!', 4.0)
                    g.toast('Laden gerettet - heute 30 % Rabatt auf alles.', (120, 255, 200))
                return False
            if inc['state'] == 0 and any(math.hypot(n.x - m.x, n.y - m.y) < 110 for n in crew):
                inc['state'] = 1
                inc['t'] = 0
                crew[0].say('shakedown', 1, True)
                if not m.dead:
                    self.say(m, 'Nicht schon wieder ...')
            if inc['state'] == 1 and g.near_player(m.x, m.y, 620):       # the clock only runs while the brothers watch
                inc['seen'] += dt
                if not inc['told']:
                    inc['told'] = True
                    g.toast('Schutzgeld-Erpressung im Laden - Helfen bringt Rabatt.', (255, 200, 120))
            if inc['seen'] > 40 or inc['t'] > (150 if inc['state'] else 50):
                for n in crew:
                    n.ev_goal = None
                    n.behavior = 'wander'
                    self.retire(n)
                if inc['seen'] > 40 and not m.dead:
                    self.shop_factor = 1.2
                    self.reprice()
                    g.toast('Die Gang hat abkassiert - der Laden wird teurer.', (255, 170, 120))
                return False
            return True
        if typ == 'carol':
            crew = [n for n in inc['crew'] if not n.dead and n.state == 'calm']
            if inc['t'] > 50 or not crew:
                for n in inc['crew']:
                    n.role = None
                    n.behavior = 'wander'
                    self.retire(n)
                return False
            if int(inc['t'] / 3.5) != int((inc['t'] - dt) / 3.5):
                n = random.choice(crew)
                n.say('singer', 1, True)
                g.puff(n.x, n.y - 50, (255, 220, 140), 3, glow=True, up=True, speed=30, life=1.2, size=3)
            return True
        return False

    def reprice(self):
        g = self.g
        f = self.shop_factor * g.weather.shop_mult
        for pk in g.pickups:
            if pk.get('price'):
                pk.setdefault('price0', pk['price'])
                pk['price'] = max(5, int(pk['price0'] * f / 5) * 5)

    # ------------------------------------------------------------------------------------------ bodies / ambulance / zombies
    def scan(self):
        g = self.g
        zombies = [n for n in g.npcs if n.kind == 'zombie' and not n.dead]
        for n in g.npcs:
            if not n.dead or getattr(n, '_ev_seen', False):
                continue
            n._ev_seen = True
            if getattr(n, 'ev_goal', None) is not None and n.hp > 0:
                continue                      # crew that left with its vehicle
            if (n.faction == 'gang' or getattr(n, 'gang', None) is not None) and self.job and not self.job['paid']:
                self.job['n'] += 1
                if self.job['n'] >= self.job['need']:
                    self.job['paid'] = True
                    g.credits += self.job['reward']
                    g.total_credits += self.job['reward']
                    g.sfx('mission_done', None, None, 0.7)
                    g.toast('Nebenauftrag erledigt: die Fixerin überweist %d Credits.' % self.job['reward'], (255, 220, 120))
            # a patrol cop shot in self-defence does NOT raise or renew the manhunt: only crimes against bystanders do,
            # otherwise every patrol the brothers beat brings a bigger one and the hunt never ends (seen in play)
            if n.body != 'flesh' or n.kind == 'zombie':
                continue
            if zombies and len(zombies) + len(self.hatching) < MAX_ZOMBIES and self.infections < MAX_INFECTIONS \
                    and any(math.hypot(z.x - n.x, z.y - n.y) < 90 for z in zombies):
                self.infections += 1
                zb = self.spawn('zombie', n.x, n.y, 'wander')
                zb.stun = 2.5
                zombies.append(zb)
                g.puff(n.x, n.y - 16, (150, 255, 120), 10, glow=True, up=True)
                if g.near_player(n.x, n.y, 500):
                    g.float_text(n.x, n.y - 50, 'INFIZIERT', (170, 255, 120))
            elif g.world.outdoor_px(n.x, n.y) and len(self.bodies) < 5:
                self.bodies.append([n.x, n.y, g.time])
        if len(self.seen_dead) > 400:
            self.seen_dead = set()
        if len(self.bm) == 2:                      # black market: one implant per floor - buy one, the other is packed away
            left = [pk for pk in self.bm if pk in g.pickups]
            if len(left) == 1:
                g.pickups.remove(left[0])
                g.puff(left[0]['x'], left[0]['y'] - 10, (200, 200, 220), 6)
                g.toast('Der Doc packt das andere Implantat weg - eins pro Ebene.', (200, 230, 255))
            if len(left) < 2:
                self.bm = []
        if self.blessed == 1:
            for q in g.players:
                if q.downed:
                    self.blessed = 2
                    g.do_revive(q, BLESS_REVIVE_FRAC)
                    g.sfx('jingle', None, None, 0.8)
                    g.puff(q.x, q.y - 20, (255, 230, 150), 20, glow=True, up=True, speed=120, life=1.0)
                    g.toast('Ein Weihnachtswunder: %s steht wieder auf!' % q.name, (255, 220, 140))
                    break
        for n in list(self.leavers):               # finished event people leave once nobody is near or fighting them
            if n.dead:
                self.leavers.remove(n)
            elif n.state == 'calm' and (not g.near_player(n.x, n.y, 780) or (getattr(n, 'ev_leave', False) and getattr(n, 'ev_origin', None)
                                        and abs(n.x - n.ev_origin[0]) + abs(n.y - n.ev_origin[1]) < 60 and not g.near_player(n.x, n.y, 430))):
                n.ev_goal = (n.x, n.y)
                n.dead = True
                n._ev_seen = True
                self.leavers.remove(n)


    # ------------------------------------------------------------------------------------------ police fortresses
    def make_fortresses(self):
        """Previous floor ended at 4+ stars: 1-2 huge police fortresses.
        Adjacent restricted rooms form one fortress, so it is a real place, not one small room."""
        g=self.g; rooms=list(g.level.get('rooms',[])); sx,sy=g.players[0].x,g.players[0].y
        cands=[r for r in rooms if r.get('restricted') and r['kind'] not in ('vault','secret','arena')]
        def center(r):
            x,y,w,h=r['rect']; return ((x+w/2)*T,(y+h/2)*T)
        cands.sort(key=lambda r:(r['kind']=='police',r['rect'][2]*r['rect'][3],math.hypot(center(r)[0]-sx,center(r)[1]-sy)),reverse=True)
        chosen=[]; used=set()
        want=max(1,min(2,getattr(self,'fortress_want',1)))
        for seed in cands:
            if seed['id'] in used: continue
            cx,cy=center(seed)
            if math.hypot(cx-sx,cy-sy)<520: continue
            if any(math.hypot(cx-f['x'],cy-f['y'])<850 for f in chosen): continue
            group=[seed]
            for r in cands:
                if r is seed or r['id'] in used: continue
                rx,ry=center(r)
                if math.hypot(rx-cx,ry-cy)<430:
                    group.append(r)
                if len(group)>=4: break
            if sum(r['rect'][2]*r['rect'][3] for r in group)<28: continue
            for r in group: used.add(r['id'])
            cx=sum(center(r)[0] for r in group)/len(group); cy=sum(center(r)[1] for r in group)/len(group)
            chosen.append({'room':seed,'rooms':group,'x':cx,'y':cy,'guards':[],'prisoners':[],'cleared':False,'rewarded':False,'chaos_t':None})
            if len(chosen)>=want: break
        for f in chosen:
            horror_names=['Kontrollraum','Verhörraum','Folterkammer','Hochsicherheits-Knast']
            for i,r in enumerate(f['rooms']):
                r['place']='polizeifestung'
                r['horror']=horror_names[min(len(horror_names)-1, i*len(horror_names)//max(1,len(f['rooms'])))]
            f['rooms'][-1]['horror']='Hochsicherheits-Knast'
            if len(f['rooms'])>1: f['rooms'][-2]['horror']='Folterkammer'
            # dystopian decor + cold/red practical lights, readable silhouettes
            import game as GM
            for r in f['rooms']:
                for kind in ('cell_door','locker','terminal') if r['horror'].endswith('Knast') else ('terminal','locker','crate'):
                    pos=self.room_spot(r)
                    if pos:
                        pr=GM.Prop({'kind':kind,'x':pos[0]/T,'y':pos[1]/T,'room':r['id']}); pr.ev_horror=True; g.register_prop(pr, nudge=True)
                cx=(r['rect'][0]+r['rect'][2]/2)*T; cy=(r['rect'][1]+r['rect'][3]/2)*T
                self.signs.append((cx,cy-50,r['horror'].upper(),(255,70,70) if 'Folter' in r['horror'] or 'Knast' in r['horror'] else (90,170,255)))
            self.signs.append((f['x'],f['y']-80,'POLIZEI-FESTUNG',(90,150,255)))
            self.near_tips.append((f['x'],f['y'],'Polizei-Festung: Terminator-Wachen, Hochsicherheits-Knast, große Beute. Gefangene Cyberpsychos sind Hilfe und Risiko.'))
            kinds=(['terminator','maxtac','swat','cop','cop'] if getattr(g,'solo',False) else ['terminator','terminator','maxtac','swat','swat','cop','cop'])
            for i,kind in enumerate(kinds):
                pos=self.room_spot(f['rooms'][i%len(f['rooms'])])
                if not pos: continue
                n=self.spawn(kind,pos[0],pos[1],'guard',ev_cop=True,ev_fortress_guard=True,ev_speed=1.0)
                n.ev_fortress=f; n.home=(n.x,n.y); n.maxhp=n.hp=n.maxhp*(1.0+0.08*g.floor)*(0.82 if getattr(g,'solo',False) else 1.0)
                if kind=='maxtac': n.add_affix('schild')
                f['guards'].append(n)
            for i in range(2):
                pos=self.room_spot(f['rooms'][-1])
                if not pos: continue
                n=self.spawn('heavy' if i==0 else 'gunner',pos[0],pos[1],'idle',ev_prisoner=True,ev_speed=0.0)
                n.name='Gefangener Cyberpsycho'; n.weapon='katana' if i==0 else 'smg'
                n.faction='civil'; n.behavior='idle'; n.home=(n.x,n.y); f['prisoners'].append(n)
            terms=[q for q in g.props if q.kind=='terminal' and q.room in [r['id'] for r in f['rooms']] and not q.dead]
            if terms:
                terms[0].ev_use='fortress_cell'; terms[0].ev_fortress=f
            else:
                import game as GM; pos=self.room_spot(f['rooms'][0])
                if pos:
                    pr=GM.Prop({'kind':'terminal','x':pos[0]/T,'y':pos[1]/T,'room':f['rooms'][0]['id']})
                    pr.ev_use='fortress_cell'; pr.ev_fortress=f; g.register_prop(pr, nudge=True)
            self.fortresses.append(f)
        if chosen:
            g.toast('Wegen der Großfahndung: %d Polizei-Festung%s auf dieser Ebene. Beute lohnt sich, Wachen sind Terminator-Polizei.'%(len(chosen),'en' if len(chosen)>1 else ''),(120,170,255))

    def release_prisoners(self,f):
        g=self.g; freed=[]
        for n in f['prisoners']:
            if n.dead or getattr(n,'ev_freed',False): continue
            n.ev_prisoner=False; n.ev_freed=True; n.ev_speed=1.0
            n.make_psycho(g); n.behavior='wander'; n.aggro=True
            law=[q for q in g.npcs if q.faction=='law' and not q.dead]
            if law:
                t=min(law,key=lambda q:math.hypot(q.x-n.x,q.y-n.y)); n.target=t; n.state='combat'; n.goal=(t.x,t.y)
            freed.append(n); self.freed_psychos.append(n)
        if freed:
            g.toast('Knast geöffnet: Cyberpsychos mischen die Festung auf. Danach müsst ihr sie töten, sonst fliehen sie in die Stadt.',(255,170,90))
            g.sfx('alarm',f['x'],f['y'],0.7)
        return freed

    def update_fortresses(self,dt):
        g=self.g
        # horror rooms: short sight, close camera, cold darkness (readable, W-10)
        self.horror_room=None; g.horror_players=set()
        for f in self.fortresses:
            for r in f['rooms']:
                x,y,w,h=r['rect']
                inside=[q.idx for q in g.players if not q.downed and x*T<=q.x<(x+w)*T and y*T<=q.y<(y+h)*T]
                if inside:
                    self.horror_room=r; g.horror_players.update(inside)
        shared_horror = bool(g.horror_players) and len(g.horror_players)>=len([q for q in g.players if not q.downed])
        g.horror_zoom=2.0 if shared_horror else 0.0
        g.horror_dark=1.0 if shared_horror else 0.0
        if self.horror_room:
            if shared_horror: g.weather.sight_mult*=0.55
            key=self.horror_room['id']
            if key not in self.horror_told:
                self.horror_told.add(key)
                g.toast('%s: kurze Sicht, Kamera nah. Langsam und zusammen bleiben.'%self.horror_room.get('horror','Festung'),(255,120,120))
        for f in self.fortresses:
            room_ids=[r['id'] for r in f['rooms']]; room_foes=[n for n in g.npcs if not n.dead and not getattr(n,'ev_prisoner',False) and getattr(n,'room',None) in room_ids and n.faction in ('law','corp','gang')]
            if not f['cleared'] and f['guards'] and all(n.dead for n in f['guards']) and not room_foes:
                f['cleared']=True
                if not f['rewarded']:
                    f['rewarded']=True
                    reward=260+55*g.floor; g.credits+=reward; g.total_credits+=reward
                    g.add_pickup('mod',f['x']-40,f['y']+40,sure=True); g.add_pickup('medkit',f['x']+40,f['y']+40,sure=True)
                    g.add_pickup('shield',f['x'],f['y']+70,sure=True); g.add_pickup(g.random_weapon(3),f['x']+70,f['y'])
                    if self.stars>0:
                        self.stars-=1; self.heat=STAR_HEAT[self.stars-1] if self.stars else 0; g.wanted_stars=self.stars
                    g.toast('Polizei-Festung übernommen: +%d Credits, Cyber-Mod, Waffe, Heilung. Ein Stern weniger.'%reward,(140,255,190))
                    alive=[n for n in f['prisoners'] if not n.dead and getattr(n,'ev_freed',False)]
                    if alive and f.get('chaos_t') is None:
                        f['chaos_t']=25.0
                        g.toast('Die befreiten Cyberpsychos sind noch frei. Tötet sie, bevor sie in die Stadt fliehen.',(255,120,120))
            _alive_freed=[n for n in f['prisoners'] if not n.dead and getattr(n,'ev_freed',False)]
            _outside=_alive_freed and all(not any(r['rect'][0]*T<=n.x<(r['rect'][0]+r['rect'][2])*T and r['rect'][1]*T<=n.y<(r['rect'][1]+r['rect'][3])*T for r in f['rooms']) for n in _alive_freed)
            if _alive_freed and f.get('chaos_t') is None and (f['cleared'] or _outside):
                f['chaos_t']=25.0
                g.toast('Die befreiten Cyberpsychos sind noch frei. Tötet sie, bevor sie in die Stadt fliehen.',(255,120,120))
            if f.get('chaos_t') is not None:
                alive=[n for n in f['prisoners'] if not n.dead and getattr(n,'ev_freed',False)]
                if not alive:
                    f['chaos_t']=None
                    g.toast('Die befreiten Cyberpsychos sind gestoppt. Die Stadt bleibt ruhig.',(160,255,190))
                else:
                    f['chaos_t']-=dt
                    far=f['chaos_t']<15 and all(min(math.hypot(q.x-n.x,q.y-n.y) for q in g.players)>850 for n in alive)
                    if f['chaos_t']<=0 or far:
                        f['chaos_t']=None; self.chaos_done=True
                        for n in alive:
                            pos=self.out_spot(500,900,(C.T_SIDEWALK,C.T_STREET,C.T_SNOW)) or (n.x,n.y)
                            n.psycho_rampage=True
                            n.ev_goal=pos; n.state='search'; n.goal=pos; n.search_t=20
                            n.say('psycho',1,True)
                        self.heat=min(STAR_HEAT[-1],self.heat+3.0); self.stars=max(self.stars,self.star_level()); g.wanted_stars=self.stars
                        g.toast('Die Cyberpsychos sind in die Stadt geflohen und versetzen die Ebene in Chaos.',(255,80,80))
                        g.sfx('alarm',None,None,0.8)

    def on_psycho_kill(self, psycho, victim):
        g=self.g
        psycho.psycho_rampage=True
        old=self.stars
        if getattr(psycho,'ev_freed',False):
            self.heat=min(STAR_HEAT[-1]+4,self.heat+0.35)
            self.last_crime_t=g.time
            self.stars=max(old,self.star_level()); self.peak_stars=max(self.peak_stars,self.stars)
            g.wanted_stars=self.stars; g.wanted=max(g.wanted,38.0+6*self.stars)
        self.set_known((psycho.x,psycho.y),12.0)
        g.toast('Cyberpsycho tötet Bewohner! Polizei und MaxTac reagieren auf ihn.',(255,80,80))
        g.sfx('siren_far',None,None,0.6)
        self.psycho_response_t=min(self.psycho_response_t,4.0)
        if self.stars>old:
            g.toast('Fahndungsstufe %d: %s.'%(self.stars,STAR_NAMES[self.stars]),(255,120,120))

    def update_psychos(self,dt):
        g=self.g
        psychos=[n for n in g.npcs if getattr(n,'psycho',False) and not n.dead and not getattr(n,'ev_prisoner',False)]
        if not psychos:
            return
        rampaging=[]
        for n in psychos:
            t=n.target
            hunting_resident=t is not None and not getattr(t,'is_player',False) and (getattr(t,'faction','')=='civil' or t.st.get('flee'))
            if hunting_resident or getattr(n,'psycho_rampage',False) or getattr(n,'psycho_kills',0)>0:
                rampaging.append(n)
                # residents panic away, law is told where the psycho is
                for o in g.active:
                    if o is n or o.dead: continue
                    d=math.hypot(o.x-n.x,o.y-n.y)
                    if o.st.get('flee') and d<520:
                        o.state='flee'; o.flee_t=max(o.flee_t,6.0)
                    elif o.faction=='law' and d<900 and o.state!='combat':
                        o.alert(g,(n.x,n.y),spread=False)
                if id(n) not in self.psycho_warned and g.near_player(n.x,n.y,760):
                    self.psycho_warned.add(id(n))
                    g.toast('Cyberpsycho wütet unter Bewohnern. Stoppt ihn, sonst kommen Polizei und MaxTac.',(255,90,90))
        if not rampaging:
            return
        self.psycho_heat_t-=dt; self.psycho_response_t-=dt
        if self.psycho_heat_t<=0:
            self.psycho_heat_t=6.0
            freed=[n for n in rampaging if getattr(n,'ev_freed',False)]; self.heat=min(STAR_HEAT[-1]+4,self.heat+0.15*len(freed)) if freed else self.heat
            self.last_crime_t=g.time
            old=self.stars; self.stars=max(old,self.star_level()); self.peak_stars=max(self.peak_stars,self.stars)
            g.wanted_stars=self.stars; g.wanted=max(g.wanted,36.0+6*self.stars)
            n=rampaging[0]; self.set_known((n.x,n.y),10.0)
            if self.stars>old:
                g.toast('Befreite Cyberpsychos erhöhen die Fahndung auf %d Sterne.'%self.stars,(255,120,120))
        if self.psycho_response_t<=0 and not self.boss_floor:
            self.psycho_response_t=34.0
            n=max(rampaging,key=lambda q:getattr(q,'psycho_kills',0))
            law_near=sum(1 for o in g.npcs if o.faction=='law' and not o.dead and math.hypot(o.x-n.x,o.y-n.y)<850)
            if law_near>=5 or self.event_cops()>=MAX_EVENT_COPS:
                return
            kills=getattr(n,'psycho_kills',0)
            kinds=(['terminator','maxtac','swat'] if kills>=3 or self.stars>=6 else
                   ['maxtac','swat','cop'] if kills>=1 or self.stars>=4 else ['swat','cop','cop'])
            if getattr(g,'solo',False): kinds=kinds[:2]
            for i,kind in enumerate(kinds):
                spot=self.out_spot(430,700,(C.T_SIDEWALK,C.T_STREET,C.T_SNOW),around=(n.x,n.y)) or (n.x+500,n.y)
                c=self.spawn(kind,spot[0]+random.uniform(-35,35),spot[1]+random.uniform(-35,35),'wander',ev_cop=True,ev_patrol=True,ev_origin=spot,ev_speed=1.0)
                c.target=n; c.state='combat'; c.goal=(n.x,n.y); c.alert(g,(n.x,n.y),spread=False)
            g.toast('Polizei-Antwort auf Cyberpsycho: %s.'%('MaxTac mit Terminator-Polizei' if 'terminator' in kinds else 'MaxTac' if 'maxtac' in kinds else 'SEK und Streife'),(120,170,255))
            g.sfx('siren_far',None,None,0.55)

    def update_ambulance(self, dt):
        g = self.g
        self.amb_cd -= dt
        amb = self.amb
        if amb is None:
            if self.bodies and self.amb_cd <= 0 and self.quiet_t >= QUIET_AFTER_FIGHT and self.lanes and not self.outbreak \
                    and not self.incidents and not any(not v.get('abandoned') for v in self.vehicles) and self.stars <= 0 and not getattr(g, 'indoor', False):
                b = self.bodies[0]
                amb = self.amb = {'state': 0, 'crew': [], 'x': b[0], 'y': b[1], 't': 0.0, 'v': None}

                def arrive(v, amb=amb):
                    v['hold'] = True
                    for i in range(2):
                        n = self.spawn('sani', v['x'] + i * 30 - 15, v['y'] + 40, ev_speed=1.0)
                        n.ev_goal = (amb['x'] + i * 34 - 17, amb['y'] + 6)
                        amb['crew'].append(n)
                    amb['crew'][0].say('sani', 1, True)
                    amb['state'] = 1
                amb['v'] = self.send('ambulance', b[0], b[1], arrive)
                if amb['v'] is None:
                    self.amb = None
                    self.bodies.pop(0)
                self.amb_cd = 90.0
            return
        amb['t'] += dt
        crew = [n for n in amb['crew'] if not n.dead]
        if amb['state'] == 1:
            if not crew or amb['t'] > 50:
                if amb['v']:
                    self.crew_back(amb['v'], amb['crew'])
                self.amb = None
                self.bodies = self.bodies[1:]
                return
            if all(math.hypot(n.x - amb['x'], n.y - amb['y']) < 60 for n in crew):
                amb['state'] = 2
                amb['t'] = 0
                crew[0].say('sani', 1, True)
        elif amb['state'] == 2:
            for q in g.players:              # they also patch up a downed brother or a hurt bystander
                if q.downed and any(math.hypot(n.x - q.x, n.y - q.y) < 110 for n in crew):
                    g.do_revive(q, 0.4)
                    g.toast('Die Sanitäter haben %s wieder aufgepäppelt.' % q.name, (160, 255, 190))
            for n in g.active:
                if n.faction == 'civil' and n.hp < n.maxhp and any(math.hypot(c.x - n.x, c.y - n.y) < 130 for c in crew):
                    n.hp = n.maxhp
                    g.puff(n.x, n.y - 20, (120, 255, 190), 6, glow=True, up=True)
            if amb['t'] > 2.6:
                amb['state'] = 3
                amb['carry'] = True
                self.bodies = [b for b in self.bodies if math.hypot(b[0] - amb['x'], b[1] - amb['y']) > 160]
                if amb['v']:
                    self.crew_back(amb['v'], amb['crew'])
        elif amb['state'] == 3:
            if not crew or amb['v'] is None or amb['v']['done'] or amb['v']['state'] == 'out':
                self.amb = None

    def update_tanks(self, dt):
        g = self.g
        if not self.tanks:
            return
        if ALARM_CRACKS_TANK and g.alarm > 0 and self.alarm_prev <= 0:      # an alarm next to the lab shakes a tank open
            live = [t for t in self.tanks if not t.dead and g.near_player(t.x, t.y, 520)]
            if live:
                self.pending_tanks.append([0.8, random.choice(live)])
        self.alarm_prev = g.alarm
        for t in list(self.tanks):
            if t.dead:
                self.tanks.remove(t)
                if sum(1 for n in g.npcs if n.kind == 'zombie' and not n.dead) + len(self.hatching) < MAX_ZOMBIES:
                    self.hatching.append([TANK_HATCH, t.x, t.y + 20])      # it climbs out slowly: time to step back
                    g.puff(t.x, t.y - 10, (120, 255, 170), 10, glow=True, speed=90)
                if not self.outbreak:
                    self.outbreak = True
                    self.out_t = 6.0
                    self.out_pos = (t.x, t.y)
                    g.toast('Klon-Tank gebrochen! In %d s steigt etwas heraus - Abstand!' % TANK_HATCH, (170, 255, 120))
                    g.sfx('alarm', None, None, 0.5)
                    g.shake(3)
                    near = sorted((q for q in self.tanks if not q.dead), key=lambda q: math.hypot(q.x - t.x, q.y - t.y))
                    for i, q in enumerate(near[:TANK_CHAIN[0]]):          # the pressure wave cracks one neighbour, later
                        if math.hypot(q.x - t.x, q.y - t.y) < TANK_CHAIN[1]:
                            self.pending_tanks.append([TANK_CHAIN[2] + i * 3.0, q])
        for pt in list(self.pending_tanks):
            pt[0] -= dt
            if pt[0] <= 0:
                self.pending_tanks.remove(pt)
                if not pt[1].dead:
                    g.hurt_prop(pt[1], 9999, None)
        for h in list(self.hatching):
            h[0] -= dt
            if random.random() < dt * 7:
                g.puff(h[1], h[2] - 14, (120, 255, 170), 1, glow=True, up=True, speed=40, life=0.8)
            if h[0] <= 0:
                self.hatching.remove(h)
                zb = self.spawn('zombie', h[1], h[2], 'wander')
                zb.stun = 1.5
                zb.say('zombie', 1, True)
                g.puff(h[1], h[2] - 10, (120, 255, 170), 12, glow=True, speed=120)
        if self.out_t > 0:
            self.out_t -= dt
            if int(self.out_t * 0.8) != int((self.out_t + dt) * 0.8):     # a few soft warning pulses, no strobe
                g.light_flash(self.out_pos[0], self.out_pos[1] - 30, 360, (255, 60, 50), 0.6, 0.8)
        elif self.outbreak and not self.hatching and not self.pending_tanks \
                and not any(n.kind == 'zombie' and not n.dead for n in g.npcs):
            self.outbreak = False                  # over: the floor is quiet again (the next cracked tank warns again)

    # ------------------------------------------------------------------------------------------ weather gameplay
    def update_weather(self, dt):
        g = self.g
        wt = g.weather
        indoor = getattr(g, 'indoor', False)
        if wt.cur['rain'] > 0.4 and not indoor:               # rain kills fires quickly
            for z in g.zones:
                if z[5] == 'fire' and g.world.outdoor_px(z[0], z[1]):
                    z[3] -= dt * 2.0
        if wt.shop_mult != self.last_shop_mult:
            self.last_shop_mult = wt.shop_mult
            self.reprice()
            if wt.shop_mult < 1 and not self.sun_done and not self.boss_floor and not indoor:
                self.sun_done = True                          # sun: people come out
                for _ in range(4):
                    pos = self.out_spot(240, 620, (C.T_SIDEWALK,))
                    if pos:
                        self.spawn('civilian', pos[0], pos[1], 'wander').say('civil_hope', 0.6, True)
        # storm: telegraphed lightning on open ground
        if wt.state == 'sturm' and wt.cur['storm'] > 0.6 and not indoor and not self.boss_floor:
            self.strike_t -= dt
            if self.strike_t <= 0:
                self.strike_t = random.uniform(*STRIKE_EVERY)
                p = random.choice(g.players)
                if g.world.outdoor_px(p.x, p.y):
                    # in a fight the bolt lands clear of the brothers (ring radius 78): one threat at a time
                    a, d = random.random() * TAU, random.uniform(150, 300) if g.combat_t > 0 else random.uniform(70, 260)
                    x, y = p.x + math.cos(a) * d + p.vx * 0.5, p.y + math.sin(a) * d + p.vy * 0.5
                    if g.world.outdoor_px(x, y):
                        self.strikes.append([x, y, STRIKE_WARN])
        for s in self.strikes:
            s[2] -= dt
            if s[2] <= 0:
                x, y = s[0], s[1]
                g.beams.append([x + random.uniform(-60, 60), y - 620, x, y, (200, 220, 255), 0.28, 0.28, 5, True])
                g.light_flash(x, y - 20, 380, (200, 220, 255), 0.25, 2.2)
                g.flash(0.3, (0.8, 0.85, 1.0))
                g.shake(4)
                g.sfx('thunder', x, y, 1.0)
                g.puff(x, y - 6, (220, 235, 255), 16, glow=True, speed=220)
                g.ring(x, y, 90, (200, 220, 255))
                for a in list(g.players) + list(g.active):
                    if not a.dead and not getattr(a, 'downed', False) and math.hypot(a.x - x, a.y - y) < 78:
                        g.hurt(a, 26 + 2 * g.floor, 'shock', None)
                        a.stun = max(a.stun, 0.6 if a.is_player else 2.0)
        self.strikes = [s for s in self.strikes if s[2] > 0]

    # ------------------------------------------------------------------------------------------ main update
    def in_bar(self, p):
        tx, ty = p.x / T, p.y / T
        for r in self.g.level.get('rooms', []):
            if r['kind'] == 'bar':
                x, y, w, h = r['rect']
                if x - 1 <= tx <= x + w + 1 and y - 1 <= ty <= y + h + 1:
                    return True
        return False

    def can_start(self):
        """a new live incident only into a quiet world: nothing else running, no fight for 25 s, nobody sitting in a bar"""
        g = self.g
        return (not self.incidents and self.amb is None and not any(not v.get('abandoned') for v in self.vehicles) and self.stars <= 0 and not self.outbreak
                and not getattr(g, 'indoor', False) and self.quiet_t >= QUIET_AFTER_FIGHT
                and not any(self.in_bar(p) for p in g.players))

    def update(self, g, dt):
        self.quiet_t = 0.0 if (g.combat_t > 0 or g.alarm > 0) else self.quiet_t + dt
        self.update_wanted(dt)
        self.update_hacking(dt)
        self.update_fortresses(dt)
        self.update_psychos(dt)
        self.update_weather(dt)
        self.update_tanks(dt)
        self.scan_t -= dt
        if self.scan_t <= 0:
            self.scan_t = 0.3
            self.scan()
            self.chase()
            if self.gangs is not None:
                self.gangs.tick(0.3)
            for t in list(self.near_tips):
                if g.near_player(t[0], t[1], 330):
                    self.near_tips = [q for q in self.near_tips if q[2] != t[2]]      # bar + club next door: one tip
                    g.toast(t[2], (200, 230, 255))
                    break
            zs = [n for n in g.active if n.kind == 'zombie']
            if zs and random.random() < 0.1:
                random.choice(zs).say('zombie', 1)
        if self.vehicles:
            self.update_vehicles(dt)
            self.update_police_cars(dt)
        for gw in self.gawkers:
            gw[1] -= dt
            if gw[1] <= 0:
                gw[0].ev_goal = None
        self.gawkers = [gw for gw in self.gawkers if gw[1] > 0]
        for d in self.drones:
            d['t'] += dt
            if d['state'] == 0:
                dx, dy = d['tx'] - d['x'], d['ty'] - d['y']
                dist = math.hypot(dx, dy)
                if dist < 8:
                    d['state'] = 1
                    d['t'] = 0
                    g.add_pickup(random.choice(['medkit', 'ammo', 'grenade', 'shield', 'stim', 'emp']), d['tx'], d['ty'])
                    if random.random() < 0.35:
                        g.add_pickup(g.random_weapon(1), d['tx'] + 26, d['ty'] + 6)
                    g.puff(d['tx'], d['ty'], (255, 220, 140), 10, glow=True)
                    g.sfx('pickup', d['tx'], d['ty'], 0.6)
                    g.float_text(d['tx'], d['ty'] - 40, 'Fehllieferung!', (255, 220, 140))
                else:
                    sp = min(360, 60 + dist * 1.5) * dt
                    d['x'] += dx / dist * sp
                    d['y'] += dy / dist * sp
            else:
                d['x'] += 320 * dt
                d['y'] -= 200 * dt
        self.drones = [d for d in self.drones if not (d['state'] == 1 and d['t'] > 4)]
        if self.boss_floor or (g.boss is not None and not g.boss.dead and g.boss.aggro):
            return
        self.update_ambulance(dt)
        self.incidents = [i for i in self.incidents if self.update_incident(i, dt)]
        self.next_ev -= dt
        if self.next_ev <= 0:
            if self.can_start():
                n0 = len(self.incidents)
                self.start_incident()
                self.next_ev = random.uniform(*INCIDENT_EVERY) if len(self.incidents) > n0 else 20.0
            else:
                self.next_ev = 5.0                 # wait for a quiet moment, then look again

    # ------------------------------------------------------------------------------------------ drawing
    def draw_ground(self, g, v):
        gl = v.glow
        cx, cy = v.camx, v.camy
        tm = g.time
        if self.gangs is not None and self.gangs.gangs:
            self.gangs.draw_ground(g, v)
        # atmosphere: wet neon reflections + season motes, scaled by graphics options
        try:
            import settings; atmo=settings.graphics()['atmosphere_mult']; neon=settings.graphics()['neon_mult']
        except Exception: atmo=0.8; neon=1.0
        if atmo>0:
            season=getattr(g,'season','winter'); cols={'winter':(120,200,255),'spring':(140,255,190),'summer':(255,190,110),'autumn':(255,140,80)}
            col=cols.get(season,(120,200,255)); n=int(46*atmo)
            for i in range(n):
                x=(i*173+int(tm*(12+i%4*5)))%(v.vw+80)-40; y=(i*97+int(tm*(20+i%5*6)))%(v.vh+60)-30
                if season=='autumn': gl.fill((180,90,40),(x,y,5,3))
                elif season=='spring': gl.fill((150,255,190),(x,y,3,3))
                else: pygame.draw.line(gl,tuple(int(c*0.35*neon) for c in col),(x,y),(x+18,y+3),2)  # wet reflection streak
            pygame.draw.rect(gl,tuple(int(c*0.22*atmo) for c in col),(0,0,v.vw,3)); pygame.draw.rect(gl,tuple(int(c*0.16*atmo) for c in col),(0,v.vh-3,v.vw,3))
        for f in self.fortresses:      # dystopian fortress: dark rooms, red scan-lines, cold blue edges
            for r in f['rooms']:
                x,y,w,h=[q*T for q in r['rect']]
                if x-cx>v.vw or x+w<cx or y-cy>v.vh or y+h<cy: continue
                gl.fill((2,4,14,150),(x-cx,y-cy,w,h))
                pygame.draw.rect(gl,(70,130,255),(x-cx,y-cy,w,h),2)
                for yy in range(int(y-cy)+18,int(y-cy+h),42):
                    pygame.draw.line(gl,(120,20,30),(x-cx+8,yy),(x-cx+w-8,yy),1)
        for (x, y, w, h, rid) in self.dance:                  # dance floor: pulsing colour tiles
            if x - cx > v.vw or x + w < cx or y - cy > v.vh or y + h < cy:
                continue
            beat = int(tm * 0.8)                              # gentle: the bar is the quiet place
            for j in range(int(h // T)):
                for i in range(int(w // T)):
                    k = (i * 3 + j * 5 + beat) % 6
                    col = ((90, 16, 70), (16, 76, 90), (90, 64, 16), (40, 90, 40), (90, 24, 24), (56, 36, 90))[k]
                    f = 0.72 + 0.2 * math.sin(tm * 2.2 + i + j)
                    gl.fill((int(col[0] * f), int(col[1] * f), int(col[2] * f)), (x - cx + i * T + 3, y - cy + j * T + 3, T - 6, T - 6))
        for h in self.hatching:                               # a clone is climbing out here: green warning ring
            px, py = h[1] - cx, h[2] - cy
            if -100 < px < v.vw + 100 and -100 < py < v.vh + 100:
                r = 26 + 30 * (1 - h[0] / TANK_HATCH)
                pygame.draw.ellipse(gl, (90, 220, 120), (px - r, py - r * 0.66, r * 2, r * 1.33), 2)
        for s in self.strikes:                                # lightning warning ring
            f = max(0.0, 1 - s[2] / STRIKE_WARN)
            px, py = s[0] - cx, s[1] - cy
            if -100 < px < v.vw + 100 and -100 < py < v.vh + 100:
                col = (int(120 + 135 * f), int(140 + 100 * f), 255)
                pygame.draw.ellipse(gl, col, (px - 78, py - 52, 156, 104), 3)
                r = max(4, int(78 * (1 - f)))
                pygame.draw.ellipse(gl, (90, 110, 200), (px - r, py - r * 0.66, r * 2, r * 1.33), 2)

    def draw_top(self, g, v):
        fr, gl = v.frame, v.glow
        cx, cy = v.camx, v.camy
        tm = g.time
        if self.gangs is not None and self.gangs.gangs:
            self.gangs.draw_top(g, v)
        for t in self.tanks:                                  # something floats in the intact tanks
            px, py = t.x - cx, t.y - cy
            if not t.dead and -40 < px < v.vw + 40 and -40 < py < v.vh + 80:
                s = _cache.get('tankz')
                if s is None:
                    import gfx
                    s = pygame.transform.scale(gfx.char('zombie', 'down', 0), (28, 32)).copy()
                    s.set_alpha(150)
                    _cache['tankz'] = s
                fr.blit(s, (px - 14, t.base - cy - 44 + math.sin(tm * 1.7 + t.x) * 2))
        for vh_ in self.vehicles:
            px, py = vh_['x'] - cx, vh_['y'] - cy
            if not (-140 < px < v.vw + 140 and -140 < py < v.vh + 140) or vh_.get('delay', 0) > 0:
                continue
            d = (vh_['d'], 0) if vh_['o'] == 'h' else (0, vh_['d'])
            if vh_.get('across') and vh_['state'] == 'stopped':      # roadblock: parked across the street
                d = (0, 1) if vh_['o'] == 'h' else (1, 0)
            s = _vehicle(vh_['kind'])[d]
            w, h = s.get_size()
            sh = _cache.get(('vsh', w, h))
            if sh is None:
                sh = pygame.Surface((w + 8, h + 8), pygame.SRCALPHA)
                pygame.draw.rect(sh, (0, 0, 0, 90), (0, 0, w + 8, h + 8), 0, 12)
                _cache[('vsh', w, h)] = sh
            fr.blit(sh, (px - w // 2 - 4, py - h // 2 + 2))
            fr.blit(s, (px - w // 2, py - h // 2 - 6))
            if vh_.get('abandoned'):
                continue
            blink = int(tm * 2.4) % 2                          # calm beacon, no strobe
            c1, c2 = ((255, 40, 40), (60, 90, 255)) if vh_['kind'] != 'ambulance' else ((60, 120, 255), (60, 120, 255))
            if vh_['kind'] == 'van':
                c1 = (60, 90, 255)
            if vh_['kind'] == 'fire':
                c2 = (255, 60, 40)
            ox_, oy_ = -d[1] * 10, d[0] * 10
            pygame.draw.circle(gl, c1 if blink else (40, 10, 10), (px + ox_ + d[0] * 6, py - 6 + oy_ + d[1] * 6), 7 if blink else 3)
            pygame.draw.circle(gl, c2 if not blink else (10, 10, 40), (px - ox_ + d[0] * 6, py - 6 - oy_ + d[1] * 6), 7 if not blink else 3)
            hx, hy = px + d[0] * (w // 2 if d[0] else 0), py - 6 + d[1] * (h // 2 if d[1] else 0)
            if vh_['spd'] > 5:                                # headlight cones
                pygame.draw.polygon(gl, (50, 46, 30), [(hx, hy), (hx + d[0] * 110 - d[1] * 40, hy + d[1] * 110 - d[0] * 40),
                                                       (hx + d[0] * 110 + d[1] * 40, hy + d[1] * 110 + d[0] * 40)])
        amb = self.amb
        if amb and amb.get('carry'):
            crew = [n for n in amb['crew'] if not n.dead]
            if len(crew) == 2:
                a, b = crew
                pygame.draw.line(fr, (230, 232, 240), (a.x - cx, a.y - cy - 18), (b.x - cx, b.y - cy - 18), 7)
                pygame.draw.line(fr, (60, 60, 74), (a.x - cx, a.y - cy - 15), (b.x - cx, b.y - cy - 15), 2)
        for d in self.drones:
            px, py = d['x'] - cx, d['y'] - cy
            if -60 < px < v.vw + 60 and -60 < py < v.vh + 60:
                import gfx
                s = gfx.char('drone', 'down', int(tm * 10) % 4)
                fr.blit(s, (px - s.get_width() // 2, py - s.get_height() - 30))
                if d['state'] == 0:
                    pygame.draw.rect(fr, (150, 110, 70), (px - 9, py - 36, 18, 14))
                    pygame.draw.rect(fr, (90, 60, 40), (px - 9, py - 36, 18, 14), 2)
                pygame.draw.circle(gl, (255, 60, 60), (px, py - 50), 3)
        for (sx_, sy_, txt, col) in self.signs:               # neon signs: where money can be spent, readable from across the screen
            px, py = sx_ - cx, sy_ - cy
            if -60 < px < v.vw + 60 and 60 < py < v.vh + 120:
                s = _cache.get(('sign2', txt, col))
                if s is None:
                    t_ = _txt(txt, 12, col)
                    s = pygame.Surface((t_.get_width() + 18, t_.get_height() + 10), pygame.SRCALPHA)
                    for yy in range(s.get_height()):
                        aa=int(205*(1-abs(yy/s.get_height()-0.5)*0.9)); s.fill((5,7,16,aa),(0,yy,s.get_width(),1))
                    pygame.draw.line(s,col+(235,),(8,s.get_height()-3),(s.get_width()-8,s.get_height()-3),2)
                    pygame.draw.line(s,(255,255,255,120),(8,2),(s.get_width()-8,2),1)
                    s.blit(t_, (9, 3))
                    _cache[('sign2', txt, col)] = s
                bob = math.sin(tm * 1.6 + sx_) * 2
                fr.blit(s, (px - s.get_width() // 2, py - 108 + bob))
                gl.blit(s, (px - s.get_width() // 2, py - 108 + bob))
        for n in g.active:                                    # name tags over people worth talking to
            if (n.kind in SERVICE or getattr(n, 'role', None) == 'informant') and n.faction != 'ally' and not n.bark:
                px, py = n.x - cx, n.y - cy
                if 0 < px < v.vw and 0 < py < v.vh and g.near_player(n.x, n.y, 300):
                    nm = 'Informantin' if n.kind == 'civilian' else n.name
                    s = self.labels.get(nm)
                    if s is None:
                        s = self.labels[nm] = _txt(nm, 11, (150, 200, 190))
                    gl.blit(s, (px - s.get_width() // 2, py - 78))
        # Fahndung ehrlich: auch Verdacht vor Stern 1, Fortschritt im echten Heat-Band,
        # Sekunden bis zum Sternverlust nur, wenn die Zeit wirklich ablaeuft (nicht gesehen).
        _boss = getattr(g, 'boss', None)
        _top = 118 if (_boss is not None and getattr(_boss, 'aggro', False)
                       and not getattr(_boss, 'dead', True)) else 74
        _wh = wanted_hud(self.stars, self.heat, getattr(g, 'wanted', 0.0),
                         self.seen_now, self.reason, tm,
                         knowledge=self.knowledge_label())
        draw_wanted(gl, v.vw, _wh, top=_top)
        # Trace ehrlich: unsichtbares Hack-Risiko und laufende Hack-Wirkungen mit Restzeit,
        # direkt unter der Fahndung statt nirgends (oder ueber ihr zu stapeln).
        draw_trace(gl, v.vw, trace_hud(getattr(self, 'trace', 0.0), getattr(self, 'hack_cd', 0.0),
                                       getattr(self, 'hack_lock_t', 0.0),
                                       getattr(self, 'sensor_blind_t', 0.0),
                                       getattr(self, 'blackout_t', 0.0),
                                       getattr(self, 'decoy_t', 0.0)),
                   top=_top + (102 + (18 if _wh.get('reason') else 0) if _wh else 0))


def attach(game):
    ev = Events(game)
    game.events = ev
    game.wanted_stars = 0
    game.update_hooks.append(_update)
    game.floor_hooks.append(_floor)
    game.draw_hooks['ground'].append(_ground)
    game.draw_hooks['top'].append(_top)


def _update(game, dt):
    game.events.update(game, dt)


def _floor(game):
    game.events.on_floor(game)


def _ground(game, view):
    game.events.draw_ground(game, view)


def _top(game, view):
    game.events.draw_top(game, view)
