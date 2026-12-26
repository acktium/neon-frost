"""NEON FROST - Stadtgedaechtnis, belebte Welt und Atmosphaere (Runde Stadtleben).

Haengt wie events/districts an den Game-Hooks. Alles ist abgesichert: faellt dieses
Modul aus, laeuft das Spiel ohne Stadtleben weiter (L-10, aber Tests pruefen es).

Stadtgedaechtnis: stadtgedaechtnis.json neben dem Spiel (wie profile.json). Es merkt
sich je Viertel Ruf, gerettete/verlorene Bewohner, Chaos, Festungs-Folgen und den
letzten Durchgang. Neuer Durchgang sieht Plakate, Preise, Patrouillen und Hintertüren
aus dieser Erinnerung - sichtbar, aber nie unfair (W-09/W-10).
"""
import json
import math
import os
import random
import pygame
import const as C

T = C.TILE
ROOT = os.path.dirname(os.path.abspath(__file__))
MEMORY_PATH = os.path.join(ROOT, 'stadtgedaechtnis.json')
DISTRICT_NAMES = [d[0] for d in C.DISTRICTS]
# pre-baked Licht-Dramaturgie je Viertel: (Hauptfarbe, Gegenfarbe, Nebel)
DISTRICT_LIGHT = {
    0: ((90, 200, 255), (255, 190, 130), (30, 60, 110)),      # Unterstadt kalt/warm
    1: ((255, 60, 200), (90, 230, 255), (110, 30, 110)),      # Neon-Basar magenta/cyan
    2: ((255, 170, 70), (90, 220, 210), (40, 80, 90)),        # Frosthafen sodium/teal
    3: ((170, 220, 255), (255, 255, 255), (60, 90, 140)),     # Konzernviertel weiss-blau
    4: ((255, 80, 80), (255, 210, 110), (90, 30, 30)),        # Nordpol-Tower rot/gold
}
SEASON_LIGHT = {'winter': (150, 205, 255), 'spring': (150, 255, 190),
                'summer': (255, 195, 110), 'autumn': (255, 145, 80)}
SEASON_EVENT = {
    'winter': ('Eis und Heizungsräume', 'Eisflächen glitzern, warme Fenster versprechen Zuflucht.'),
    'spring': ('Überschwemmte Gassen', 'Regenwasser spiegelt Neon, Märkte öffnen wieder.'),
    'summer': ('Hitzewelle und Straßenfest', 'Lange Dämmerung, Ventilatoren, Musik aus offenen Fenstern.'),
    'autumn': ('Nebel und Ernte-Markt', 'Fruehe Dunkelheit, Blätter im Neonlicht, heißer Tee.'),
}
PSYCHO_PEOPLE = (
    ('Mara, Ex-Sanitäterin', 'Sie hat Wunden genäht, bis ihre Hände nicht mehr aufhörten.'),
    ('Viktor, Ex-Polizist', 'Er jagt noch immer Verbrecher. Nur weiss er nicht mehr, wer das ist.'),
    ('Juno, Straßenmusikerin', 'Ihre Implantate spielen weiter, auch wenn sie schreit.'),
    ('Silas, Hafenarbeiter', 'Er hat Krane mit bloßen Händen gestoppt. Danach ihn niemand.'),
    ('Noa, Klinik-Technikerin', 'Sie kennt jeden Herzschlag der Stadt. Und jeden Stillstand.'),
    ('Rex, Arena-Kämpfer', 'Die Menge hat ihn geliebt. Das hat ihn zerstoert.'),
)
ROUTINE_LINES = (
    'Marktstand oeffnet. Heisser Tee, kalte Hände.',
    'Kinder laufen zur Schule, Ranzen blinken im Neon.',
    'Werkstatt funkt, jemand lacht zu laut.',
    'Klinik-Schlange, leise Hoffnung.',
    'Ein Bewohner repariert ein Neon-Schild.',
    'Straßenmusik aus einem offenen Fenster.',
    'Nachbarn teilen Brot unter einem Vordach.',
    'Ein alter Mann füttert Tauben im Schnee.',
)
QUIET_LINES = (
    'Stiller Moment: heißer Tee aus dem Automaten.',
    'Dachblick: Die Stadt leuchtet, als würde sie hoffen.',
    'Lagerfeuer-Geruch, ferne Musik, kurz Frieden.',
    'Jemand hat Blumen an eine kalte Mauer gelegt.',
)
_cache = {}


def _txt(s, size=12, col=(255, 255, 255)):
    import game as GM
    return GM.text_surf(s, size, col)


def _fresh_district():
    return {'ruf': 0, 'gerettet': 0, 'verloren': 0, 'chaos': 0,
            'festung_genommen': 0, 'festung_offen': 0, 'psycho_chaos': 0}


def _fresh():
    return {'version': 1, 'durchgaenge': 0, 'letzter': None,
            'viertel': {str(i): _fresh_district() for i in range(5)}}


def load_memory(path=None):
    path = path or MEMORY_PATH
    base = _fresh()
    try:
        with open(path, 'r', encoding='utf-8') as fh:
            d = json.load(fh)
        if isinstance(d, dict):
            base['durchgaenge'] = int(d.get('durchgaenge', 0) or 0)
            base['letzter'] = d.get('letzter') if isinstance(d.get('letzter'), dict) else None
            v = d.get('viertel') or {}
            for i in range(5):
                src = v.get(str(i)) or {}
                if isinstance(src, dict):
                    for k in base['viertel'][str(i)]:
                        try:
                            base['viertel'][str(i)][k] = int(src.get(k, 0) or 0)
                        except Exception:
                            pass
                    base['viertel'][str(i)]['ruf'] = max(-5, min(5, base['viertel'][str(i)]['ruf']))
    except Exception:
        pass
    return base


def save_memory(mem, path=None):
    path = path or MEMORY_PATH
    try:
        tmp = path + '.tmp'
        with open(tmp, 'w', encoding='utf-8') as fh:
            json.dump(mem, fh, ensure_ascii=False, indent=1)
        os.replace(tmp, path)
        return True
    except Exception:
        return False


def _gfx():
    try:
        import settings
        return settings.graphics()
    except Exception:
        return {'atmosphere': 2, 'atmosphere_mult': 0.8, 'particles': 2, 'particle_mult': 0.7,
                'neon_mult': 1.0, 'prebaked_mult': 0.85, 'depth_mult': 0.8, 'light': 2}


class Stadtleben:
    def __init__(self, g):
        self.g = g
        self.mem = load_memory()
        self.run = {str(i): _fresh_district() for i in range(5)}
        self.floor_seen = 0
        self.reset_floor()

    # ------------------------------------------------------------------ Gedächtnis
    def district_mem(self, d=None):
        d = int(getattr(self.g, 'district', 0) if d is None else d) % 5
        return self.mem['viertel'][str(d)]

    def remember(self, key, amount=1, ruf=0):
        d = str(int(getattr(self.g, 'district', 0)) % 5)
        for store in (self.mem['viertel'][d], self.run[d]):
            store[key] = int(store.get(key, 0)) + amount
            if ruf:
                store['ruf'] = max(-5, min(5, int(store.get('ruf', 0)) + ruf))
        save_memory(self.mem)

    def finish_run(self, won):
        self.mem['durchgaenge'] = int(self.mem.get('durchgaenge', 0)) + 1
        self.mem['letzter'] = {'gewonnen': bool(won), 'ebene': int(getattr(self.g, 'floor', 1)),
                               'viertel': self.run}
        save_memory(self.mem)

    # ------------------------------------------------------------------ Ebene
    def reset_floor(self):
        self.posters = []          # (x, y, text, farbe)
        self.markets = []          # (x, y, farbe, name)
        self.drones = []           # dicts: x,y,tx,ty,t,police
        self.routines = []         # NPCs mit Alltag
        self.quiet_spots = []
        self.radio_t = 6.0
        self.radio_cd = 0.0
        self.last_stars = 0
        self.last_seen = False
        self.known_told = False
        self.prep = []
        self.season_event = None
        self.weather_fx = []
        self.seen_civil_dead = set()
        self.seen_psycho_kills = {}
        self.fortress_state = {}
        self.missions_done = 0
        self.life_t = 0.0
        self.bark_t = random.uniform(18, 35)
        self._lights = []

    def _spots(self, tiles, count, rmin=260, rmax=1500):
        g = self.g
        ev = getattr(g, 'events', None)
        out = []
        if ev is None:
            return out
        for _ in range(count * 6):
            if len(out) >= count:
                break
            pos = ev.out_spot(rmin, rmax, tiles)
            if pos and all(math.hypot(pos[0] - q[0], pos[1] - q[1]) > 300 for q in out):
                out.append(pos)
        return out

    def on_floor(self, g):
        # Festung nicht genommen: Folge für Stadtgedaechtnis und nächste Ebene
        ev_old = getattr(g, 'events', None)
        if self.floor_seen and ev_old is not None:
            for f in getattr(ev_old, 'fortresses', []):
                if not f.get('cleared'):
                    self.remember('festung_offen', 1, ruf=-1)
        self.reset_floor()
        self.floor_seen = g.floor
        gfx = _gfx()
        atmo = gfx.get('atmosphere', 2)
        d = int(getattr(g, 'district', 0)) % 5
        dm = self.district_mem(d)
        name = DISTRICT_NAMES[d]
        season = getattr(g, 'season', 'winter')
        # Jahreszeiten-Ereignis + stille Momente
        self.season_event = SEASON_EVENT.get(season, SEASON_EVENT['winter'])
        if not getattr(g, 'indoor', False):
            g.toast('%s: %s. %s' % (name, self.season_event[0], self.season_event[1]),
                    SEASON_LIGHT.get(season, (200, 220, 255)))
        # Stadtgedächtnis sichtbar machen: Plakate, Ruf, Preise, Patrouillen-Hinweis
        ruf = dm['ruf']
        if self.mem.get('letzter') or ruf or dm['chaos'] or dm['festung_genommen']:
            if ruf >= 2:
                txt = 'Stadtgedaechtnis: %s erinnert sich an eure Hilfe. Händler sind günstiger, Hintertüren offen.' % name
                col = (150, 255, 190)
            elif ruf <= -2 or dm['chaos'] >= 3:
                txt = 'Stadtgedaechtnis: %s hat Angst vor euch. Kopfgeld-Plakate, mehr Patrouillen, Laeden vernagelt.' % name
                col = (255, 150, 130)
            elif dm['festung_genommen']:
                txt = 'Stadtgedaechtnis: Die gefallene Festung ist noch Gespräch in %s.' % name
                col = (170, 210, 255)
            else:
                txt = 'Stadtgedaechtnis: %s kennt eure Namen aus dem letzten Durchgang.' % name
                col = (220, 210, 170)
            g.toast(txt, col)
        ev = getattr(g, 'events', None)
        if ev is not None:
            # Preise: guter Ruf hilft, schlechter Ruf kostet - klein und fair
            ev.shop_factor = max(0.82, min(1.18, ev.shop_factor * (1.0 - 0.04 * ruf)))
            if ruf <= -3:
                ev.ambient_patrol_t = min(ev.ambient_patrol_t, 18.0)
            elif ruf >= 3:
                ev.ambient_patrol_t = max(ev.ambient_patrol_t, 70.0)
        poster_texts = []
        if ruf >= 2:
            poster_texts = ['DANKE, BRÜDER', 'HINTERTÜR OFFEN', 'TEE FÜR HELFER']
        elif ruf <= -2:
            poster_texts = ['KOPFGELD', 'ACHTUNG: BRÜDER', 'LÄDEN ZU']
        elif dm['festung_genommen']:
            poster_texts = ['FESTUNG GEFALLEN', 'WER HAT SIE BEFREIT?']
        elif dm['psycho_chaos']:
            poster_texts = ['CYBERPSYCHO-WARNUNG', 'NICHT ALLEIN GEHEN']
        else:
            poster_texts = ['NEON FROST', 'WIR ERINNERN UNS']
        main_col, counter_col, _fog = DISTRICT_LIGHT[d]
        for i, pos in enumerate(self._spots((C.T_SIDEWALK, C.T_SNOW), 3 + atmo)):
            self.posters.append((pos[0], pos[1], poster_texts[i % len(poster_texts)],
                                 main_col if i % 2 == 0 else counter_col))
        if ruf >= 2:
            pos = self._spots((C.T_SIDEWALK, C.T_SNOW), 1, 180, 520)
            if pos:
                g.add_pickup('medkit', pos[0][0], pos[0][1])
                g.drop_credits(pos[0][0] + 36, pos[0][1], 45)
                if ev is not None:
                    ev.signs.append((pos[0][0], pos[0][1], 'HINTERTÜR', (150, 255, 190)))
        # Belebte Welt: Märkte, Routinen, Drohnen - skaliert mit Atmosphäre
        if not getattr(g, 'indoor', False) and g.floor not in C.BOSS_FLOORS:
            self._populate_life(atmo)
        # Hacking-Vorbereitung: solo 1, Koop 2, Hacker bekommt Plan-Details
        self._hack_prep()
        # Cyberpsycho-Persönlichkeiten in Festungen + freie Psychos benennen
        self._psycho_people()
        # Wetter-Folgen als sichtbare Zonen (Eis/Wasser/Nebel/Hitze)
        self._weather_zones(season)
        self._build_lights()

    def _populate_life(self, atmo):
        g = self.g
        ev = getattr(g, 'events', None)
        if ev is None:
            return
        d = int(getattr(g, 'district', 0)) % 5
        main_col, counter_col, _ = DISTRICT_LIGHT[d]
        market_names = ('Markt', 'Tee-Stand', 'Werkstatt', 'Klinik-Schlange', 'Nachtmarkt')
        n_markets = 1 + (1 if atmo >= 2 else 0) + (1 if atmo >= 3 else 0)
        for i, pos in enumerate(self._spots((C.T_SIDEWALK,), n_markets, 350, 1400)):
            self.markets.append((pos[0], pos[1], main_col if i % 2 == 0 else counter_col,
                                 market_names[(d + i) % len(market_names)]))
            ev.signs.append((pos[0], pos[1], market_names[(d + i) % len(market_names)].upper(),
                             main_col if i % 2 == 0 else counter_col))
            for kind in ('merchant', 'civilian', 'civilian'):
                p = ev.out_spot(40, 150, (C.T_SIDEWALK, C.T_SNOW), around=pos)
                if p:
                    n = ev.spawn(kind, p[0], p[1], 'wander', role='stadtleben')
                    n.home = pos
                    self.routines.append(n)
        # Alltags-Routinen in der ganzen Stadt
        kinds = ('civilian', 'civilian', 'hobo', 'merchant', 'sani', 'fireman', 'civilian')
        n_routine = (4, 8, 12, 16)[max(0, min(3, atmo))]
        if getattr(g, 'solo', False):
            n_routine = int(n_routine * 0.8)
        for i in range(n_routine):
            pos = ev.out_spot(300, 1600, (C.T_SIDEWALK, C.T_SNOW))
            if not pos:
                continue
            n = ev.spawn(kinds[i % len(kinds)], pos[0], pos[1], 'wander', role='stadtleben')
            n.ev_goal = ev.out_spot(200, 900, (C.T_SIDEWALK, C.T_SNOW), around=pos) or pos
            self.routines.append(n)
        # Liefer-/Verkehrsdrohnen als reine Welt-Objekte (keine Gegner), Polizei-Drohne bei Fahndung
        n_drones = (1, 2, 3, 4)[max(0, min(3, atmo))]
        for i in range(n_drones):
            pos = ev.out_spot(200, 1200, (C.T_STREET, C.T_SIDEWALK)) or (g.players[0].x + 400, g.players[0].y)
            self.drones.append({'x': pos[0], 'y': pos[1], 'tx': pos[0], 'ty': pos[1],
                                't': random.uniform(0, 6), 'police': False, 'hue': main_col})
        # Stille Momente: Tee-Automat / Dachblick-Punkte als Lichtorte
        for pos in self._spots((C.T_SIDEWALK, C.T_SNOW), 2, 300, 1200):
            self.quiet_spots.append(pos)

    def _hack_prep(self):
        g = self.g
        ev = getattr(g, 'events', None)
        if ev is None:
            return
        options = [
            ('Patrouillenroute', 'Ihr seht, wo Streifen suchen werden.'),
            ('Festungsplan', 'Knast, Folterkammer und Terminals sind markiert.'),
            ('Kamera-Netz schwächen', 'Sensoren sind zu Beginn blind.'),
            ('Falsche Identität', 'Erste Fahndung steigt langsamer.'),
            ('Knast-Akten', 'Ihr kennt Namen und Macken der Gefangenen.'),
        ]
        rng = random.Random(g.seed + g.floor * 131)
        count = 1 if getattr(g, 'solo', False) else 2
        if any(p.cls == 'hacker' for p in g.players):
            count += 0  # Hacker: gleiche Zahl, aber Plan-Details unten
        self.prep = rng.sample(options, count)
        for label, desc in self.prep:
            g.toast('Hacking-Vorbereitung: %s - %s' % (label, desc), (220, 160, 255))
            if label == 'Kamera-Netz schwächen':
                ev.sensor_blind_t = max(ev.sensor_blind_t, 35.0)
                for q in g.props:
                    if q.kind in ('camera', 'turret'):
                        q.disabled = max(getattr(q, 'disabled', 0), 20.0)
            elif label == 'Falsche Identität':
                ev.trace = 0.0
                g._false_identity_t = 90.0
            elif label in ('Patrouillenroute', 'Festungsplan', 'Knast-Akten'):
                for f in getattr(ev, 'fortresses', []):
                    ev.signs.append((f['x'], f['y'] - 130, 'PLAN: KNAST + TERMINAL', (220, 160, 255)))
        g.hack_prep = [p[0] for p in self.prep]

    def _psycho_people(self):
        g = self.g
        ev = getattr(g, 'events', None)
        rng = random.Random(g.seed + g.floor * 733)
        people = list(PSYCHO_PEOPLE)
        rng.shuffle(people)
        idx = 0
        if ev is not None:
            for f in getattr(ev, 'fortresses', []):
                for n in f.get('prisoners', []):
                    if idx >= len(people):
                        break
                    name, story = people[idx]; idx += 1
                    n.name = name
                    n.psycho_story = story
                    ev.near_tips.append((n.x, n.y, 'Knast-Akte: %s. %s Befreien hilft gegen Polizei, danach Entscheidung.' % (name, story)))
        for n in g.npcs:
            if getattr(n, 'psycho', False) and not getattr(n, 'psycho_story', None) and idx < len(people):
                name, story = people[idx]; idx += 1
                n.name = name
                n.psycho_story = story

    def _weather_zones(self, season):
        # Sichtbare Folgen statt nur Partikel: Eis, Wasser, Nebelbank, Hitzeschimmer
        kinds = {'winter': ('eis', (150, 220, 255)), 'spring': ('wasser', (90, 200, 255)),
                 'summer': ('hitze', (255, 190, 110)), 'autumn': ('nebel', (200, 210, 230))}
        kind, col = kinds.get(season, kinds['winter'])
        for pos in self._spots((C.T_STREET, C.T_SIDEWALK, C.T_SNOW), 4, 250, 1300):
            self.weather_fx.append((pos[0], pos[1], random.uniform(90, 170), kind, col))

    def _build_lights(self):
        # Pre-baked Licht-Dramaturgie: feste Lichtpools je Viertel/Jahreszeit/Markt
        g = self.g
        d = int(getattr(g, 'district', 0)) % 5
        main_col, counter_col, _ = DISTRICT_LIGHT[d]
        season_col = SEASON_LIGHT.get(getattr(g, 'season', 'winter'), main_col)
        self._lights = []
        for (x, y, col, _name) in self.markets:
            self._lights.append((x, y, 260, col, 0.75))
        for (x, y) in self.quiet_spots:
            self._lights.append((x, y, 190, (255, 205, 150), 0.65))
        for (x, y, _txt_, col) in self.posters[:4]:
            self._lights.append((x, y, 150, col, 0.45))
        # Jahreszeiten-Licht an Straßenecken (wenige, gecachte Pools beim Zeichnen)
        for pos in self._spots((C.T_SIDEWALK, C.T_STREET), 5, 200, 1400):
            self._lights.append((pos[0], pos[1], 300, season_col, 0.35))
        g.stadt_lights = self._lights

    # ------------------------------------------------------------------ Update
    def radio(self, text, col=(150, 200, 255)):
        if self.radio_cd > 0:
            return
        self.radio_cd = 7.0
        self.g.toast('Funk: %s' % text, col)

    def update(self, g, dt):
        ev = getattr(g, 'events', None)
        self.radio_cd = max(0.0, self.radio_cd - dt)
        self.life_t += dt
        # Falsche Identität aus Hacking-Vorbereitung: Hitze steigt langsamer (sichtbar im Funk)
        if getattr(g, '_false_identity_t', 0) > 0:
            g._false_identity_t -= dt
            if ev is not None and ev.stars and ev.stars < 5:
                ev.heat = max(0.0, ev.heat - dt * 0.02)
        # Polizei-Funk als lesbare Spielinformation
        if ev is not None:
            stars = int(getattr(ev, 'stars', 0))
            if stars != self.last_stars:
                if stars == 0:
                    self.radio('Fahndung eingestellt. Streifen kehren zurück.')
                elif stars >= 6:
                    self.radio('MAXTAC angefordert. Verdacht: Cyberpsycho. Terminator-Einheiten unterwegs.', (255, 90, 90))
                elif stars >= 5:
                    self.radio('Position dauerhaft bekannt. Alle Einheiten auf die Brüder.', (255, 140, 120))
                elif stars >= 4:
                    self.radio('Großfahndung. Straßensperren, Festung wird vorbereitet.')
                elif stars >= 3:
                    self.radio('SEK und Razzien am letzten Sichtungsort.')
                elif stars >= 1:
                    self.radio('Streife sucht am letzten Sichtungsort. Keine Dauerortung.')
                self.last_stars = stars
            seen = bool(getattr(ev, 'seen_now', False))
            if seen and not self.last_seen and stars and stars < 5:
                self.radio('Sichtkontakt! Letzte Position wird gemeldet.')
            if not seen and self.last_seen and stars and stars < 5:
                self.radio('Sichtkontakt verloren. Suche am letzten Ort.')
            self.last_seen = seen
            # Festungs-Folgen + Stadtgedächtnis
            for f in getattr(ev, 'fortresses', []):
                key = id(f)
                state = (bool(f.get('cleared')), bool(getattr(ev, 'chaos_done', False)))
                if self.fortress_state.get(key) != state:
                    if state[0] and not self.fortress_state.get(key, (False, False))[0]:
                        self.remember('festung_genommen', 1, ruf=1)
                        self.radio('Festung gefallen. Bewohner hören es im ganzen Viertel.', (150, 255, 190))
                        g.toast('Festungs-Folge: Stützpunkt, Händler und Heilung sind hier sicherer. Polizei will Rache.', (170, 255, 210))
                        # Stützpunkt-Folge sofort: Heilung + Credits am Ort, nächste Ebene Ruf
                        g.add_pickup('medkit', f['x'] - 60, f['y'] + 60)
                        g.drop_credits(f['x'] + 60, f['y'] + 60, 80 + 10 * g.floor)
                    if state[1] and not self.fortress_state.get(key, (False, False))[1]:
                        self.remember('psycho_chaos', 1, ruf=-1)
                        self.remember('chaos', 1)
                    self.fortress_state[key] = state
        done = sum(1 for m in getattr(g, 'missions', []) if m.get('done'))
        if done > self.missions_done:
            self.remember('gerettet', done - self.missions_done, ruf=1)
            self.missions_done = done
        # Bewohner gerettet/verloren + Psycho-Chaos ins Gedächtnis
        for n in list(g.npcs):
            if n.dead and getattr(n, 'faction', '') == 'civil' and id(n) not in self.seen_civil_dead:
                self.seen_civil_dead.add(id(n))
                self.remember('verloren', 1, ruf=-1 if getattr(n, 'killed_by_player', False) else 0)
            kills = int(getattr(n, 'psycho_kills', 0) or 0)
            if kills > self.seen_psycho_kills.get(id(n), 0):
                self.seen_psycho_kills[id(n)] = kills
                self.remember('psycho_chaos', 1)
                self.remember('chaos', 1)
        # Routinen: Ziele wechseln, bei Fahndung/Psycho fliehen oder verstecken
        stars = int(getattr(ev, 'stars', 0)) if ev is not None else 0
        for n in self.routines:
            if n.dead:
                continue
            danger = stars >= 3 or any(getattr(q, 'psycho', False) and not q.dead and
                                        math.hypot(q.x - n.x, q.y - n.y) < 520 for q in g.active)
            if danger and getattr(n, 'state', '') != 'flee':
                n.state = 'flee'
                n.flee_t = max(getattr(n, 'flee_t', 0), 5.0)
            elif not danger and random.random() < dt * 0.02:
                pos = ev.out_spot(150, 800, (C.T_SIDEWALK, C.T_SNOW), around=(n.x, n.y)) if ev else None
                if pos:
                    n.ev_goal = pos
                    n.state = 'wander'
        # Kleine Geschichten am Rand + stille Momente (selten, W-10)
        self.bark_t -= dt
        if self.bark_t <= 0:
            self.bark_t = random.uniform(35, 70)
            near = [n for n in self.routines if not n.dead and g.near_player(n.x, n.y, 420)]
            if near and random.random() < 0.7:
                n = random.choice(near)
                n.bark = [random.choice(ROUTINE_LINES), 3.4]
            elif self.quiet_spots and any(g.near_player(x, y, 260) for x, y in self.quiet_spots):
                g.toast(random.choice(QUIET_LINES), (255, 225, 180))
        # Drohnen: Verkehr/Lieferung, bei Fahndung Polizei-Suchlicht (kein Schaden)
        for dr in self.drones:
            dr['t'] += dt
            dr['police'] = stars >= 3
            if math.hypot(dr['tx'] - dr['x'], dr['ty'] - dr['y']) < 30 or dr['t'] > 14:
                dr['t'] = 0
                if dr['police'] and ev is not None and getattr(ev, 'known_pos', None):
                    dr['tx'], dr['ty'] = ev.known_pos
                elif ev is not None:
                    pos = ev.out_spot(200, 1300, (C.T_STREET, C.T_SIDEWALK), around=(dr['x'], dr['y']))
                    if pos:
                        dr['tx'], dr['ty'] = pos
            dx, dy = dr['tx'] - dr['x'], dr['ty'] - dr['y']
            dist = math.hypot(dx, dy) or 1
            sp = 95 if not dr['police'] else 130
            dr['x'] += dx / dist * min(dist, sp * dt)
            dr['y'] += dy / dist * min(dist, sp * dt) + math.sin(self.life_t * 2 + dr['x'] * 0.01) * 8 * dt
        # Wetter-Folgen sanft: Nebel hilft Schleichen, Eis/Wasser spiegelt (Sicht nur leicht)
        if self.weather_fx and not getattr(g, 'indoor', False):
            season = getattr(g, 'season', 'winter')
            if season == 'autumn':
                g.weather.sight_mult *= 0.985
            elif season == 'summer':
                g.weather.noise_mult *= 0.995

    # ------------------------------------------------------------------ Zeichnen
    def _pool(self, w, h, col, k):
        key = (w, h, col, round(k, 2))
        s = _cache.get(key)
        if s is None:
            if len(_cache) > 240:
                _cache.clear()
            s = pygame.Surface((w, h), pygame.SRCALPHA)
            for i in range(7, 0, -1):
                f = i / 7
                pygame.draw.ellipse(s, (col[0], col[1], col[2], int(16 * k * (1.15 - f))),
                                    (w * (1 - f) / 2, h * (1 - f) / 2, w * f, h * f))
            _cache[key] = s
        return s

    def draw_ground(self, g, v):
        gfx = _gfx()
        atmo = gfx.get('atmosphere_mult', 0.8)
        pre = gfx.get('prebaked_mult', 0.85)
        if atmo <= 0 and pre <= 0:
            return
        gl, fr = v.glow, v.frame
        cx, cy = v.camx, v.camy
        tm = g.time
        # Wetter-Folgen-Zonen
        for (x, y, r, kind, col) in self.weather_fx:
            px, py = x - cx, y - cy
            if px < -r or px > v.vw + r or py < -r or py > v.vh + r:
                continue
            if kind in ('eis', 'wasser'):
                pool = self._pool(int(r * 2), int(r * 0.9), col, 0.55 * atmo)
                gl.blit(pool, (px - r, py - r * 0.45))
                for i in range(4):
                    yy = py - 18 + i * 13 + math.sin(tm * 1.7 + i + x) * 2
                    pygame.draw.line(gl, tuple(int(c * 0.35 * atmo) for c in col),
                                     (px - r * 0.55, yy), (px + r * 0.55, yy), 2)
            elif kind == 'nebel':
                pool = self._pool(int(r * 2.2), int(r * 1.1), col, 0.34 * atmo)
                fr.blit(pool, (px - r * 1.1 + math.sin(tm * 0.35 + x) * 16, py - r * 0.55))
            else:  # hitze
                for i in range(5):
                    yy = py - 30 + i * 14
                    pygame.draw.line(gl, (int(90 * atmo), int(55 * atmo), int(20 * atmo)),
                                     (px - r * 0.6, yy + math.sin(tm * 3 + i) * 3),
                                     (px + r * 0.6, yy - math.sin(tm * 3 + i) * 3), 2)
        # Pre-baked Lichtpools: Markt, stille Orte, Plakate, Jahreszeit
        if pre > 0:
            for (x, y, r, col, inten) in self._lights:
                px, py = x - cx, y - cy
                if px < -r or px > v.vw + r or py < -r or py > v.vh + r:
                    continue
                pool = self._pool(int(r * 1.25), int(r * 0.52), col, pre * inten)
                gl.blit(pool, (px - r * 0.625, py - r * 0.26 + 16))
        # Marktstände als warme Inseln
        for (x, y, col, _name) in self.markets:
            px, py = x - cx, y - cy
            if -140 < px < v.vw + 140 and -100 < py < v.vh + 140:
                pygame.draw.ellipse(fr, (24, 20, 34), (px - 62, py - 20, 124, 42))
                pygame.draw.rect(fr, tuple(int(c * 0.55) for c in col), (px - 58, py - 46, 116, 18), 0, 6)
                for i in range(7):
                    bx = px - 52 + i * 17
                    pygame.draw.circle(gl, col if i % 2 == 0 else (255, 225, 170), (bx, py - 24), 3)
                pygame.draw.rect(fr, (52, 40, 34), (px - 50, py - 18, 100, 24), 0, 4)

    def draw_top(self, g, v):
        gfx = _gfx()
        atmo = gfx.get('atmosphere_mult', 0.8)
        if atmo <= 0:
            return
        fr, gl = v.frame, v.glow
        cx, cy = v.camx, v.camy
        tm = g.time
        # Plakate des Stadtgedächtnisses
        for (x, y, text, col) in self.posters:
            px, py = x - cx, y - cy
            if not (-120 < px < v.vw + 120 and -60 < py < v.vh + 140):
                continue
            key = ('poster', text, col)
            s = _cache.get(key)
            if s is None:
                t = _txt(text, 11, col)
                s = pygame.Surface((t.get_width() + 16, t.get_height() + 22), pygame.SRCALPHA)
                pygame.draw.rect(s, (12, 12, 24, 225), s.get_rect(), 0, 4)
                pygame.draw.rect(s, col, s.get_rect(), 1, 4)
                pygame.draw.rect(s, col, (6, 5, s.get_width() - 12, 3))
                s.blit(t, (8, 13))
                _cache[key] = s
            bob = math.sin(tm * 1.3 + x) * 1.5
            fr.blit(s, (px - s.get_width() // 2, py - 92 + bob))
            gl.blit(s, (px - s.get_width() // 2, py - 92 + bob))
        # Drohnen mit Schatten und Suchlicht
        for dr in self.drones:
            px, py = dr['x'] - cx, dr['y'] - cy
            if not (-160 < px < v.vw + 160 and -120 < py < v.vh + 180):
                continue
            pygame.draw.ellipse(fr, (18, 22, 38), (px - 20, py + 36, 40, 12))
            if dr.get('police'):
                pygame.draw.polygon(gl, (38, 42, 60), [(px, py - 58), (px - 62, py + 52), (px + 62, py + 52)])
                pygame.draw.ellipse(gl, (70, 90, 140), (px - 58, py + 34, 116, 34), 2)
            pygame.draw.rect(fr, (28, 32, 48), (px - 17, py - 72, 34, 15), 0, 6)
            pygame.draw.rect(fr, dr.get('hue', (120, 200, 255)), (px - 12, py - 68, 24, 4), 0, 2)
            for ox, oy in ((-24, -76), (24, -76), (-24, -54), (24, -54)):
                pygame.draw.circle(fr, (16, 18, 28), (px + ox, py + oy), 8)
                pygame.draw.line(gl, (170, 220, 255), (px + ox - 8, py + oy), (px + ox + 8, py + oy), 2)
            blink = int(tm * 2) % 2
            pygame.draw.circle(gl, (255, 60, 60) if blink else (80, 20, 20), (px, py - 78), 3)
        # Sirenen-Licht in der Ferne bei Fahndung, ruhig pulsierend
        ev = getattr(g, 'events', None)
        stars = int(getattr(ev, 'stars', 0)) if ev is not None else 0
        if stars >= 3:
            k = 0.5 + 0.5 * math.sin(tm * 2.2)
            col = (int(70 * k * atmo), int(20 * k * atmo), int(90 * (1 - k) * atmo))
            pygame.draw.rect(gl, col, (0, 0, v.vw, 5))
            pygame.draw.rect(gl, col, (0, v.vh - 5, v.vw, 5))


def attach(game):
    stadt = Stadtleben(game)
    game.stadtleben = stadt
    game.floor_hooks.append(lambda g: stadt.on_floor(g))
    game.update_hooks.append(lambda g, dt: stadt.update(g, dt))
    game.draw_hooks['ground'].append(lambda g, v: stadt.draw_ground(g, v))
    game.draw_hooks['top'].append(lambda g, v: stadt.draw_top(g, v))
