"""Nacht-Runde 28.12.: Gesichter, Brueder-Dialoge, Feinde-Alltag, Missions-Wege, Hitboxen."""
import os
os.environ.setdefault('SDL_VIDEODRIVER', 'dummy')
os.environ.setdefault('SDL_AUDIODRIVER', 'dummy')
import pygame
pygame.init(); pygame.display.set_mode((64, 64))
import data as D
import levelgen
import stadtleben as S

# Gesichter: alle Viertel, Persistenz-Form, Stimmung
assert set(S.RESIDENTS) == set(range(5)) and all(len(v) == 3 for v in S.RESIDENTS.values())
class P:
    def __init__(self, name, x=0, hp=100, waerme=80, downed=False):
        self.name, self.x, self.y, self.hp, self.maxhp = name, x, 0, hp, 100
        self.waerme, self.downed = waerme, downed
class G:
    district, floor, season = 0, 8, 'winter'
    direktor_schicksal, direktor_traits = ('retten', 5, 1, 0), []
    def __init__(self):
        self.players = [P('Lemar'), P('Lian', 100)]
        self.events = type('E', (), {'stars': 0})()
        self.active = []
    def near_player(self, x, y, r): return True
    def toast(self, *a): pass
st = S.Stadtleben.__new__(S.Stadtleben)
st.g, st.mem = G(), S._fresh()
st.run = {str(i): S._fresh_district() for i in range(5)}
st.reset_floor(); st.quiet_spots = []
st.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
assert st.face_mood(0, 'Mina, Tee-Stand') == 'freund'
st.face_state(0, 'Oskar, Hausmeister').update(gesehen=1, angst=3)
assert st.face_mood(0, 'Oskar, Hausmeister') == 'angst'
# Brueder-Dialog: Schicksal vor Jahreszeit, Downed vor allem, keine Wiederholung je Lage
assert 'Retten, verdammen' in st.brother_line(st.g)[1]
assert 'Winteranfang' in st.brother_line(st.g)[1]
st.g.players[1].downed = True; st.brother_seen.clear()
assert st.brother_line(st.g) == ('Lemar', 'Bleib bei mir, Lian. Atmen. Ich bin da.')
# Feinde-Alltag: nur ruhige, nicht alarmierte Gegner reden
class N:
    dead = alerted = False; state = 'calm'; faction = 'gang'; kind = 'thug'
    x = y = 0; bark = None
n = N(); st.g.active = [n]; st.enemy_life_t = 0; st._enemy_life(st.g, 0.1)
assert n.bark and n.bark[1] == 3.2
n.alerted, n.bark = True, None; st.enemy_life_t = 0; st._enemy_life(st.g, 0.1)
assert n.bark is None
# Missions-Wege: jeder Typ drei echte Wege
assert set(levelgen.MISSION_WAYS) == {'steal', 'kill', 'destroy', 'rescue', 'hack', 'boss'}
assert all(len(v) == 3 for v in levelgen.MISSION_WAYS.values())
# Hitboxen: Radien plausibel zur Figur, Bosse gross, Wichtel klein, nichts absurd
for kind, s in D.NPCS.items():
    assert 8 <= s['radius'] <= 45, (kind, s['radius'])
assert D.NPCS['elfbot']['radius'] < D.NPCS['civilian']['radius'] < D.NPCS['heavy']['radius']
assert D.NPCS['nikolaus']['radius'] > D.NPCS['krampus']['radius'] > D.NPCS['terminator']['radius']
# Viertel-Zustand: Taten, Preis, Drift, Nachbar-Hoffnung
st2 = S.Stadtleben.__new__(S.Stadtleben); st2.g, st2.mem = G(), S._fresh()
st2.run = {str(i): S._fresh_district() for i in range(5)}
assert st2.district_state(0)['label'] == 'stabil' and abs(st2.district_state(0)['price_mult'] - 1.0) < 1e-9
st2.remember('festung_genommen', ruf=1)
ds = st2.district_state(0); assert (ds['versorgung'], ds['hoffnung'], ds['sicherheit']) == (58, 60, 47), ds
st2.remember('chaos'); st2.remember('psycho_chaos'); st2.remember('chaos')
ds = st2.district_state(0); assert ds['sicherheit'] == 24 and ds['price_mult'] > 1.0, ds
st2.mem['viertel']['0']['hoffnung'] = 80; before = st2.mem['viertel']['1']['hoffnung']
st2.spread_rumors(); assert st2.mem['viertel']['1']['hoffnung'] >= before
assert any('Viertel' in x and 'Versorgung' in x for x in st2.news_lines()) if hasattr(st2, 'season_event') else True
# Stadtpuls: Zyklus, Phasenwechsel reversibel (Preis/Patrouille), News/Bark live
assert S.PULSE_CYCLE == 240 and [S.pulse_at(t)[1]['name'] for t in (0, 80, 130, 200)] == [
    'Alltag', 'Schichtwechsel', 'Blaue Stunde', 'Nachtwache']
st3 = S.Stadtleben.__new__(S.Stadtleben); st3.g, st3.mem = G(), S._fresh()
st3.run = {str(i): S._fresh_district() for i in range(5)}
st3.reset_floor(); st3.season_event = S.SEASON_EVENT['winter']; st3.warmth = 70
st3.g.events.shop_factor, st3.g.events.ambient_patrol_t, st3.g.events.trace = 1.0, 50.0, 10.0
st3.life_t = 80; st3._pulse_update(st3.g, 0.1)  # erster Aufruf: nur setzen, kein Skalieren
assert st3.pulse['name'] == 'Schichtwechsel' and st3.g.events.shop_factor == 1.0
st3.life_t = 200; st3._pulse_update(st3.g, 0.1)  # Nachtwache: teurer, Streifen schneller, Trace+
assert st3.pulse['name'] == 'Nachtwache' and st3.g.events.shop_factor > 1.1
assert st3.g.events.ambient_patrol_t < 35 and st3.g.events.trace == 13.0
st3.life_t = 240; st3._pulse_update(st3.g, 0.1)  # zurueck Alltag: Verhaeltnis reversibel
assert st3.pulse['name'] == 'Alltag' and abs(st3.g.events.shop_factor - 1.0 / 0.94) < 0.02
assert any('Stadtpuls Alltag' in x for x in st3.news_lines())
# Echo-Orte: Tat schreibt Ort, Gegentat loescht/schreibt um, Verblassen, News
st4 = S.Stadtleben.__new__(S.Stadtleben); st4.g, st4.mem = G(), S._fresh()
st4.run = {str(i): S._fresh_district() for i in range(5)}
st4.reset_floor(); st4.season_event = S.SEASON_EVENT['winter']; st4.warmth = 70
st4.remember('festung_genommen', ruf=1)
ef = st4.echo_effect(0)
assert ef['art'] == 'tor' and ef['staerke'] == 2 and ef['price_mult'] < 1.0 and ef['rast_waerme'] == 6.0, ef
assert any('Echo-Ort Befreites Tor' in x for x in st4.news_lines())
st4.remember('chaos'); st4.remember('chaos')  # Gegentaten loeschen das gute Echo erst
assert st4.echo_effect(0)['staerke'] == 0 and st4.echo_effect(0)['art'] == ''
st4.remember('psycho_chaos')
ef = st4.echo_effect(0)
assert ef['art'] == 'warnung' and ef['staerke'] == -2 and ef['price_mult'] > 1.0 and ef['rast_waerme'] == -6.0, ef
st4.spread_rumors(); assert st4.echo_effect(0)['staerke'] == -1  # verblasst
st4.remember('gerettet'); assert st4.echo_effect(0)['staerke'] == 0  # Wiedergutmachung moeglich
# Versorgungsrouten + Stadt-Schulden: Tat oeffnet/blockiert, Schmuggel, Decay, News
st5 = S.Stadtleben.__new__(S.Stadtleben); st5.g, st5.mem = G(), S._fresh()
st5.run = {str(i): S._fresh_district() for i in range(5)}
st5.reset_floor(); st5.season_event = S.SEASON_EVENT['winter']; st5.warmth = 70
st5.remember('festung_genommen', ruf=1)
rt = st5.route_effect(0)
assert rt['art'] == 'offen' and rt['price_mult'] < 1.0 and rt['tee_mult'] > 1.0 and st5.schuld(0) == 2, rt
assert any('Versorgungsweg offen' in x for x in st5.news_lines())
assert any('Stadt-Schuld' in x for x in st5.news_lines())
st5.remember('chaos'); st5.remember('psycho_chaos')
st5.mem['viertel']['0']['geruecht'] = 0.0; st5.mem['viertel']['0']['ruf'] = 0
rt = st5.route_effect(0)
assert rt['art'] == 'blockiert' and rt['price_mult'] > 1.0 and rt['tee_mult'] < 1.0 and st5.schuld(0) == -1, rt
st5.mem['viertel']['0']['ruf'] = 3  # verdienter Ruf macht aus Blockade Schmuggel
rt = st5.route_effect(0)
assert rt['art'] == 'schmuggel' and rt['tee_mult'] > 0.55, rt
st5.spread_rumors(); assert st5.route_effect(0)['art'] == 'schmuggel'  # haelt 2 Ebenen
st5.spread_rumors(); assert st5.route_effect(0)['art'] == ''  # dann normalisiert
# Wetterfronten: deterministisch, Vorhersage, Wirkungswerte, News
assert S.front_at(7, 1, 'winter') == S.front_at(7, 1, 'winter')
cur, nxt = S.front_at(7, 1, 'winter'); assert cur in S.FRONTS and nxt in S.FRONTS and cur != nxt
assert S.FRONTS['kaltfront']['drain'] > 1.4 and S.FRONTS['nebelbank']['sight'] < 0.8
assert S.FRONTS['regenfront']['noise'] < 0.8 and S.FRONTS['hitze']['drain'] < 0.6
st5.front_key, st5.front_next = cur, nxt; st5.front = S.FRONTS[cur]
assert any('Wetterfront' in x for x in st5.news_lines())
# Energie-Netz + Propaganda + Versprechen: Taten, Effekte, Erfuellung/Bruch, News
st6 = S.Stadtleben.__new__(S.Stadtleben); st6.g, st6.mem = G(), S._fresh()
st6.run = {str(i): S._fresh_district() for i in range(5)}
st6.reset_floor(); st6.season_event = S.SEASON_EVENT['winter']; st6.warmth = 70
assert st6.netz_effect(0)['netz'] == 50 and st6.propaganda_effect(0)['propaganda'] == 50
st6.remember('festung_genommen', ruf=1); st6.remember('gerettet', ruf=1)
assert st6.netz_effect(0)['netz'] == 66 and st6.propaganda_effect(0)['propaganda'] == 32
st6.mem['viertel']['0']['netz'] = 80; st6.mem['viertel']['0']['propaganda'] = 10
ne, pe = st6.netz_effect(0), st6.propaganda_effect(0)
assert ne['price_mult'] < 1 and ne['ram_mult'] > 1 and ne['tee_mult'] > 1 and pe['trace_mult'] < 1
assert any('Energie-Netz hell' in x for x in st6.news_lines())
assert any('Propaganda Stadt glaubt' in x for x in st6.news_lines())
st6.mem['viertel']['0'].update(netz=10, propaganda=90)
ne, pe = st6.netz_effect(0), st6.propaganda_effect(0)
assert ne['drain_mult'] > 1.2 and ne['ram_mult'] < 1 and pe['price_mult'] > 1 and pe['patrol_t'] == 26.0
# Versprechen erfuellen: Schuld/Geruecht/Gesicht/Waerme steigen, Art geloescht
dm6 = st6.mem['viertel']['0']
dm6.update(versprechen_art='waerme', versprechen_frist=9, versprechen_gesicht='Mina, Tee-Stand',
           stadt_schuld=0, geruecht=0.0, propaganda=50)
assert any('Versprechen an Mina' in x for x in st6.news_lines())
st6.remember('gerettet')
assert st6.versprechen(0)['art'] == '' and dm6['stadt_schuld'] == 2 and dm6['geruecht'] > 0
assert st6.face_state(0, 'Mina, Tee-Stand')['geholfen'] >= 2
# Versprechen brechen durch Chaos
dm6.update(versprechen_art='sicherheit', versprechen_frist=9,
           versprechen_gesicht='Oskar, Hausmeister', stadt_schuld=0, geruecht=0.0)
st6.remember('chaos')
assert st6.versprechen(0)['art'] == '' and dm6['stadt_schuld'] == -3 and dm6['geruecht'] < 0
assert st6.face_state(0, 'Oskar, Hausmeister')['angst'] >= 2
# Drift + Nachbar-Netz
st6.mem['viertel']['0']['netz'] = 80; nb_before = st6.mem['viertel']['1']['netz']
st6.spread_rumors(); assert st6.mem['viertel']['1']['netz'] >= nb_before
# Reparatur-Projekte + Warnnetz/Verrat + Tower-Blick: Bauen, Fertig, Verstecken
st7 = S.Stadtleben.__new__(S.Stadtleben); st7.g, st7.mem = G(), S._fresh()
st7.run = {str(i): S._fresh_district() for i in range(5)}
st7.reset_floor(); st7.season_event = S.SEASON_EVENT['winter']; st7.warmth = 70
assert st7.tower_effect()['tower_blick'] == 30 and st7.projekt_effect(0)['art'] == ''
dm7 = st7.mem['viertel']['0']; dm7['netz'] = 20
assert st7._projekt_waehlen(dm7, 0) == 'heizhaus'  # groesste Not entscheidet
st7.remember('gerettet', ruf=1)
assert st7.projekt_effect(0)['fortschritt'] == 25
st7.remember('chaos')
assert st7.projekt_effect(0)['fortschritt'] == 5  # Chaos reisst ab
st7.remember('festung_genommen', ruf=1); st7.remember('festung_genommen', ruf=1)
assert st7.projekt_effect(0)['fortschritt'] == 95  # Halbzeit-Wirkung schon aktiv
st7.remember('gerettet', ruf=1)
pe7 = st7.projekt_effect(0)
assert pe7['art'] == '' and pe7['fertig'] == 1 and dm7['netz'] > 20, (pe7, dm7['netz'])
assert any('Stadtprojekte fertig' in x for x in st7.news_lines())
# Warnnetz stark: Freunde warnen, Tower-Delta halbiert, Trace langsamer
st7.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st7.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
warn7 = st7.warnnetz_effect(0)
assert warn7['stark'] and warn7['trace_mult'] < 1 and warn7['sensor_blind'] == 25.0, warn7
assert any('Warnnetz stark' in x for x in st7.news_lines())
tower_before = st7.mem['tower_blick']
st7.remember('festung_genommen', ruf=1)  # +12, Warnnetz halbiert auf +6
assert st7.mem['tower_blick'] == tower_before + 6, (tower_before, st7.mem['tower_blick'])
# Verrat: Angst-Gesichter + laute Propaganda, Trace schneller, News warnt
st8 = S.Stadtleben.__new__(S.Stadtleben); st8.g, st8.mem = G(), S._fresh()
st8.run = {str(i): S._fresh_district() for i in range(5)}
st8.reset_floor(); st8.season_event = S.SEASON_EVENT['winter']; st8.warmth = 70
st8.face_state(0, 'Mina, Tee-Stand').update(gesehen=1, angst=3)
st8.face_state(0, 'Oskar, Hausmeister').update(gesehen=1, angst=3)
st8.mem['viertel']['0']['propaganda'] = 80
warn8 = st8.warnnetz_effect(0)
assert warn8['verrat'] and warn8['trace_mult'] > 1, warn8
assert any('Verrat droht' in x for x in st8.news_lines())
# Tower-Blick: Chaos macht sichtbar, Drift vergisst langsam, Effekte gedeckelt
st8.mem['tower_blick'] = 80
te8 = st8.tower_effect()
assert te8['label'] == 'jagt euch' and te8['patrol_t'] == 24.0 and te8['trace_mult'] > 1
assert any('Tower-Blick jagt euch' in x for x in st8.news_lines())
st8.spread_rumors(); assert st8.mem['tower_blick'] == 78
st8.mem['tower_blick'] = 10
assert st8.tower_effect()['patrol_t'] == 64.0 and st8.tower_effect()['trace_mult'] < 1
# Zuflucht + Werkstatt + Stadtfest/Trauer: Taten, Not-Verbrauch, Gefahr, News
st9 = S.Stadtleben.__new__(S.Stadtleben); st9.g, st9.mem = G(), S._fresh()
st9.run = {str(i): S._fresh_district() for i in range(5)}
st9.reset_floor(); st9.season_event = S.SEASON_EVENT['winter']; st9.warmth = 70
assert st9.zuflucht_effect(0)['vorrat'] == 0 and st9.werkstatt_effect(0)['werkstatt'] == 50
st9.remember('festung_genommen', ruf=1); st9.remember('gerettet', ruf=1)
assert st9.zuflucht_effect(0)['vorrat'] == 3 and st9.werkstatt_effect(0)['werkstatt'] == 68
assert st9._zuflucht_rast(st9.g, 0) == 0  # keine Not: Vorrat bleibt
st9.warmth = 30; hp0 = st9.g.players[0].hp
assert st9._zuflucht_rast(st9.g, 0) == 1 and st9.zuflucht_effect(0)['vorrat'] == 2
assert st9.warmth == 45 and st9.g.players[0].waerme > 80
st9.mem['tower_blick'] = 90; st9.mem['viertel']['0']['propaganda'] = 90; st9.mem['viertel']['0']['ruf'] = 0
for _f in S.RESIDENTS[0]: st9.face_state(0, _f[0])['geholfen'] = 0  # noch kein Warnnetz
assert st9.zuflucht_effect(0)['gefahr'] and st9._zuflucht_rast(st9.g, 0) == -1
assert st9.zuflucht_effect(0)['vorrat'] == 1
st9.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st9.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
assert not st9.zuflucht_effect(0)['gefahr']  # Warnnetz versteckt die Zuflucht
st9.remember('chaos'); st9.remember('psycho_chaos')
assert st9.zuflucht_effect(0)['vorrat'] == 0 and st9.werkstatt_effect(0)['werkstatt'] < 68
st9.mem['viertel']['0']['werkstatt'] = 85
we = st9.werkstatt_effect(0); assert we['ram_mult'] > 1 and we['trace_mult'] < 1 and we['price_mult'] < 1
assert any('Werkstatt-Netz' in x for x in st9.news_lines())
# Fest aus Hoffnung+Geruecht, Trauer aus Hoffnungslosigkeit+Propaganda
dm9 = st9.mem['viertel']['0']
dm9.update(hoffnung=85, geruecht=3.0, propaganda=10, projekt_fertig=1)
fe = st9.fest_effect(0)
assert fe['art'] == 'fest' and fe['price_mult'] < 1 and fe['drain_mult'] < 1, fe
assert any('Straßenfest' in x for x in st9.news_lines())
g_before = dm9['geruecht']; st9.spread_rumors()
assert dm9['geruecht'] > g_before * 0.88  # Fest laesst gutes Geruecht wachsen statt nur verblassen
dm9.update(hoffnung=15, geruecht=-3.0, propaganda=90, projekt_fertig=0)
fe = st9.fest_effect(0)
assert fe['art'] == 'trauer' and fe['price_mult'] > 1 and fe['patrol_t'] == 30.0, fe
assert any('Trauer im Viertel' in x for x in st9.news_lines())
# Klinik-Netz + Piratenradio + Waermestuben: Taten, Schwellen, Gefahr, Synergie, News
st10 = S.Stadtleben.__new__(S.Stadtleben); st10.g, st10.mem = G(), S._fresh()
st10.run = {str(i): S._fresh_district() for i in range(5)}
st10.reset_floor(); st10.season_event = S.SEASON_EVENT['winter']; st10.warmth = 70
dm10 = st10.mem['viertel']['0']
assert (dm10['klinik'], dm10['radio_netz'], dm10['waermestuben']) == (50, 50, 50)
st10.remember('festung_genommen', ruf=1); st10.remember('gerettet', ruf=1)
assert (dm10['klinik'], dm10['radio_netz'], dm10['waermestuben']) == (68, 66, 67), dm10
st10.remember('chaos'); st10.remember('psycho_chaos')
assert (dm10['klinik'], dm10['radio_netz'], dm10['waermestuben']) == (46, 48, 47), dm10
# Schwellen-Wirkung stark
dm10.update(klinik=85, radio_netz=85, waermestuben=85, netz=10, propaganda=10, route='', route_staerke=0)
ke, re_, se = st10.klinik_effect(0), st10.radio_effect(0), st10.waermestuben_effect(0)
assert ke['rast_heal'] == 0.08 and ke['quiet_mult'] > 1 and ke['price_mult'] < 1, ke
assert re_['propaganda_decay'] == -3 and re_['rumor_mult'] > 1 and re_['ram_mult'] > 1 and re_['trace_mult'] < 1, re_
assert se['drain_mult'] < 0.75 and se['tee_mult'] > 1 and se['rast_waerme'] == 8.0, se  # Holzofen kompensiert dunkles Netz
assert any('Klinik-Netz Sanis' in x for x in st10.news_lines())
assert any('Piratenradio Sender' in x for x in st10.news_lines())
assert any('Wärmestuben Öfen' in x for x in st10.news_lines())
# Route blockiert halbiert Klinik-Heilung, Schmuggel (Ruf) nicht
dm10.update(route='blockiert', route_staerke=2, ruf=0, geruecht=0.0)
for _f in S.RESIDENTS[0]: st10.face_state(0, _f[0])['geholfen'] = 0
assert st10.route_effect(0)['art'] == 'blockiert' and st10.klinik_effect(0)['rast_heal'] == 0.04
dm10['ruf'] = 3
assert st10.route_effect(0)['art'] == 'schmuggel' and st10.klinik_effect(0)['rast_heal'] == 0.08
dm10.update(route='', route_staerke=0, ruf=0)
# Untergrund-Klinik + Radio-Jamming + Stuben-Gefahr, Warnnetz schuetzt Stuben
st10.mem['tower_blick'] = 90; dm10['propaganda'] = 90
ke, re_, se = st10.klinik_effect(0), st10.radio_effect(0), st10.waermestuben_effect(0)
assert ke['untergrund'] and ke['rast_heal'] == 0.04 and ke['trace_mult'] < 1, ke
assert re_['gestoert'] and re_['effektiv'] == 42, re_
assert se['gefahr'], se
st10.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st10.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm10['ruf'] = 3
assert not st10.waermestuben_effect(0)['gefahr']  # Warnnetz versteckt Stuben
# Radio laesst Propaganda je Ebene zerfallen (Drift + Decay)
st10.mem['tower_blick'] = 30; dm10.update(propaganda=60, radio_netz=85, ruf=0)
st10.spread_rumors(); assert dm10['propaganda'] <= 57, dm10['propaganda']
# Projekt-Synergie: Heizhaus fertig traegt Waermestuben
dm10.update(projekt_art='heizhaus', projekt_fortschritt=95, waermestuben=50, versprechen_art='')
st10.remember('gerettet')
assert dm10['projekt_fertig'] >= 1 and dm10['waermestuben'] >= 65, dm10
# Bruder-Dialog kennt neue Systeme
st10.brother_seen.clear(); _lines = []
for _ in range(40):
    _got = st10.brother_line(st10.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Sanis' in x or 'Piratenradio' in x or 'Holzöfen' in x for x in _lines), _lines

# Saatgut/Gaerten: Taten, Pflanzen, Jahreszeit/Front, Ernte-Kreislauf, Gefahr, Tausch, News
st11 = S.Stadtleben.__new__(S.Stadtleben); st11.g, st11.mem = G(), S._fresh()
st11.run = {str(i): S._fresh_district() for i in range(5)}
st11.reset_floor(); st11.season_event = S.SEASON_EVENT['winter']; st11.warmth = 70
dm11 = st11.mem['viertel']['0']
assert (dm11['garten'], dm11['saatgut'], dm11['wachstum']) == (50, 2, 0)
assert st11.garten_effect(0)['label'] == 'Saatgut-Kammer'
st11.remember('festung_genommen', ruf=1); st11.remember('gerettet', ruf=1)
assert (dm11['garten'], dm11['saatgut']) == (66, 4), dm11
st11.remember('chaos')
assert dm11['garten'] == 54 and dm11['saatgut'] == 3, dm11
# Fruehling + Regen: pflanzen (Samen -1) und stark wachsen
st11.g.season = 'spring'; st11.front_key = 'regenfront'
dm11.update(garten=80, saatgut=3, wachstum=0, klinik=85, route='', route_staerke=0, propaganda=10)
st11.mem['tower_blick'] = 30
ev11 = st11._garten_ebene(st11.g, 0)
assert ev11['ereignis'] == 'gepflanzt' and dm11['saatgut'] == 2 and dm11['wachstum'] == 60, (ev11, dm11)
# Sommer + Hitze ohne Strom verdurstet, mit Strom waechst
st11.g.season = 'summer'; st11.front_key = 'hitze'; dm11.update(netz=10, klinik=50)
st11._garten_ebene(st11.g, 0); assert dm11['wachstum'] == 90, dm11  # 60+45-15
dm11.update(netz=85); st11._garten_ebene(st11.g, 0)
# Ernte: Ertrag, Versorgung/Hoffnung/Schuld/Geruecht, Saatgut zurueck, Zuflucht
assert dm11['wachstum'] == 0 and dm11['saatgut'] == 3, dm11  # Sommer-Ernte: Beet leer, Samen zurueck (2+1)
assert dm11['zuflucht_vorrat'] >= 1 and any('Viertelgärten' in x for x in st11.news_lines())
# Winter-Frost halbiert ohne Waermestuben, Gewaechshaus schuetzt
st11.g.season = 'winter'; st11.front_key = 'kaltfront'
dm11.update(garten=80, wachstum=80, waermestuben=10, klinik=50)
st11._garten_ebene(st11.g, 0); assert dm11['wachstum'] == 32, dm11  # (80+0-15)//2
dm11.update(wachstum=80, waermestuben=85)
st11._garten_ebene(st11.g, 0); assert dm11['wachstum'] == 75, dm11  # 80-15+10, kein Frosttod
# Beschlagnahmung bei Tower+Propaganda, Warnnetz schuetzt
dm11.update(garten=85, wachstum=80, saatgut=3, propaganda=90, ruf=0)
st11.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st11.face_state(0, _f[0])['geholfen'] = 0
assert st11.garten_effect(0)['gefahr']
ev11 = st11._garten_ebene(st11.g, 0)
assert ev11['ereignis'] == 'beschlagnahmt' and dm11['garten'] == 73 and dm11['saatgut'] == 2, dm11
st11.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st11.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm11['ruf'] = 3
assert not st11.garten_effect(0)['gefahr']
# Saatgut-Tausch per Piratenradio vom Nachbarn
st11.mem['tower_blick'] = 30; dm11.update(saatgut=0, wachstum=0, radio_netz=85, propaganda=10)
st11.mem['viertel']['1']['saatgut'] = 4; st11.g.season = 'winter'; st11.front_key = 'klar'
ev11 = st11._garten_ebene(st11.g, 0)
assert ev11['ereignis'] == 'saatgut_tausch' and dm11['saatgut'] == 1 and st11.mem['viertel']['1']['saatgut'] == 3
# Bruder-Dialog kennt Gaerten/Ernte
dm11.update(garten=85, wachstum=100, saatgut=2, propaganda=10, ruf=0)
st11.brother_seen.clear(); _lines = []
for _ in range(40):
    _got = st11.brother_line(st11.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Ernte' in x or 'Grüne Dächer' in x for x in _lines), _lines

# Archiv der Namen: Taten, Sendung, Zensur/Warnnetz, News/Dialog
st12 = S.Stadtleben.__new__(S.Stadtleben); st12.g, st12.mem = G(), S._fresh()
st12.run = {str(i): S._fresh_district() for i in range(5)}
st12.reset_floor(); st12.season_event = S.SEASON_EVENT['winter']; st12.warmth = 70
dm12 = st12.mem['viertel']['0']
assert (dm12['archiv'], dm12['namen'], dm12['namen_gesendet']) == (50, 0, 0)
st12.remember('festung_genommen', ruf=1); st12.remember('gerettet', ruf=1)
assert (dm12['archiv'], dm12['namen']) == (67, 5), dm12
st12.remember('verloren')  # Verlust wird erinnert: Name bleibt, Archiv leidet
assert (dm12['archiv'], dm12['namen']) == (64, 6), dm12
st12.remember('chaos')  # Chaos verbrennt Akten und Namen
assert (dm12['archiv'], dm12['namen']) == (53, 4), dm12
# Sendung: 3+ neue Namen + starkes Radio -> Propaganda runter, Tower hoert mit
dm12.update(archiv=85, namen=6, namen_gesendet=2, radio_netz=85, propaganda=60, hoffnung=50, ruf=0)
st12.mem['tower_blick'] = 30
assert st12.archiv_effect(0)['sendebereit']
ev12 = st12._archiv_ebene(st12.g, 0)
assert ev12['ereignis'] == 'namen_sendung' and dm12['namen_gesendet'] == 6, (ev12, dm12)
assert dm12['propaganda'] == 52 and dm12['hoffnung'] == 54 and st12.mem['tower_blick'] == 33, dm12
assert not st12.archiv_effect(0)['sendebereit']  # keine Doppelsendung
# Schwaches Radio sendet nicht, Namen warten
dm12.update(namen=10, radio_netz=10)
assert not st12.archiv_effect(0)['sendebereit']
# Zensur bei Tower+Propaganda, Warnnetz versteckt die Kisten
dm12.update(archiv=85, namen=10, namen_gesendet=6, propaganda=90, ruf=0)
st12.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st12.face_state(0, _f[0])['geholfen'] = 0
assert st12.archiv_effect(0)['gefahr']
ev12 = st12._archiv_ebene(st12.g, 0)
assert ev12['ereignis'] == 'zensur' and dm12['archiv'] == 71 and dm12['namen'] == 8, (ev12, dm12)
st12.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st12.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm12['ruf'] = 3
assert not st12.archiv_effect(0)['gefahr']
assert any('Archiv der Namen' in x for x in st12.news_lines())
dm12.update(archiv=85, namen=9, namen_gesendet=6, radio_netz=85, propaganda=10, ruf=0)
st12.mem['tower_blick'] = 30; st12.brother_seen.clear(); _lines = []
for _ in range(40):
    _got = st12.brother_line(st12.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Namen' in x for x in _lines), _lines

# Wasser/Brunnen + Schulweg/Kinder + Offene Bibliothek
st13 = S.Stadtleben.__new__(S.Stadtleben); st13.g, st13.mem = G(), S._fresh()
st13.run = {str(i): S._fresh_district() for i in range(5)}
st13.reset_floor(); st13.season_event = S.SEASON_EVENT['winter']; st13.warmth = 70
dm13 = st13.mem['viertel']['0']
assert (dm13['wasser'], dm13['brunnen'], dm13['schulweg'], dm13['bibliothek'], dm13['buecher']) == (50, 2, 50, 50, 0)
st13.remember('festung_genommen', ruf=1); st13.remember('gerettet', ruf=1)
assert (dm13['wasser'], dm13['brunnen'], dm13['schulweg'], dm13['bibliothek'], dm13['buecher']) == (67, 4, 67, 66, 3), dm13
st13.remember('chaos'); st13.remember('psycho_chaos')
assert (dm13['wasser'], dm13['brunnen'], dm13['schulweg'], dm13['bibliothek'], dm13['buecher']) == (43, 2, 43, 43, 0), dm13
dm13.update(wasser=85, schulweg=85, bibliothek=85, buecher=4, archiv=85, propaganda=10, ruf=0)
we, swe, be = st13.wasser_effect(0), st13.schulweg_effect(0), st13.bibliothek_effect(0)
assert we['tee_mult'] > 1 and we['price_mult'] < 1 and swe['patrol_t'] == 62.0 and swe['quiet_mult'] > 1
assert be['lesekreis_bereit'] and be['ram_mult'] > 1 and be['trace_mult'] < 1 and be['propaganda_decay'] == -3
assert any('Wasser/Brunnen Brunnen laufen' in x for x in st13.news_lines())
assert any('Schulweg Kinder lachen' in x for x in st13.news_lines())
assert any('Offene Bibliothek Lesesaal' in x for x in st13.news_lines())
# Lesekreis: Buecher -> Propaganda runter, Schulweg/Hoffnung rauf, Tower hoert zu
dm13.update(propaganda=60, hoffnung=50, schulweg=50); st13.mem['tower_blick'] = 30
ev13 = st13._bibliothek_ebene(st13.g, 0)
assert ev13['ereignis'] == 'lesekreis' and dm13['buecher'] == 1 and dm13['propaganda'] == 54
assert dm13['schulweg'] == 56 and dm13['hoffnung'] == 54 and st13.mem['tower_blick'] == 32, dm13
assert not st13.bibliothek_effect(0)['lesekreis_bereit']
# Notbrunnen + Regen + Frost + Durst + Nachbarhilfe
dm13.update(wasser=15, brunnen=2, hoffnung=50, propaganda=10); st13.front_key = 'klar'; st13.g.season = 'winter'
ev13 = st13._wasser_ebene(st13.g, 0)
assert ev13['ereignis'] == 'notbrunnen' and dm13['wasser'] == 27 and dm13['brunnen'] == 1, dm13
dm13.update(wasser=50, brunnen=2); st13.front_key = 'regenfront'
ev13 = st13._wasser_ebene(st13.g, 0)
assert ev13['ereignis'] == 'regen_brunnen' and dm13['brunnen'] == 3, dm13
dm13.update(wasser=50, netz=10, waermestuben=10); st13.front_key = 'kaltfront'
ev13 = st13._wasser_ebene(st13.g, 0)
assert ev13['ereignis'] == 'eingefroren' and dm13['wasser'] == 42, dm13
dm13.update(wasser=50); st13.front_key = 'hitze'; st13.g.season = 'summer'
ev13 = st13._wasser_ebene(st13.g, 0)
assert ev13['ereignis'] == 'durst' and dm13['wasser'] == 44, dm13
st13.g.season = 'winter'; st13.front_key = 'klar'
dm13.update(wasser=15, brunnen=0, radio_netz=85); st13.mem['viertel']['1']['wasser'] = 90
ev13 = st13._wasser_ebene(st13.g, 0)
assert ev13['ereignis'] == 'nachbar_wasser' and dm13['wasser'] == 25 and st13.mem['viertel']['1']['wasser'] == 82, dm13
# Schulweg-Gruss / leer / Sicherheit+Bibliothek traegt
dm13.update(schulweg=85, hoffnung=50, geruecht=0.0, propaganda=10, sicherheit=85, bibliothek=85)
ev13 = st13._schulweg_ebene(st13.g, 0)
assert ev13['ereignis'] == 'kinder_gruss' and dm13['hoffnung'] == 52 and dm13['schulweg'] == 88, dm13
dm13.update(schulweg=15, sicherheit=50, bibliothek=50)
ev13 = st13._schulweg_ebene(st13.g, 0)
assert ev13['ereignis'] == 'schulweg_leer' and dm13['sicherheit'] == 48, dm13
# Gefahr Tower+Propaganda, Warnnetz schuetzt alle drei
dm13.update(wasser=85, schulweg=85, bibliothek=85, buecher=5, propaganda=90, ruf=0)
st13.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st13.face_state(0, _f[0])['geholfen'] = 0
assert st13.wasser_effect(0)['gefahr'] and st13.schulweg_effect(0)['gefahr'] and st13.bibliothek_effect(0)['gefahr']
assert st13._wasser_ebene(st13.g, 0)['ereignis'] == 'abgestellt' and dm13['wasser'] == 73
assert st13._schulweg_ebene(st13.g, 0)['ereignis'] == 'eingeschuechtert' and dm13['schulweg'] == 73
assert st13._bibliothek_ebene(st13.g, 0)['ereignis'] == 'bibliothek_raz' and dm13['bibliothek'] == 71 and dm13['buecher'] == 3
st13.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st13.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm13.update(wasser=85, schulweg=85, bibliothek=85, ruf=3)
assert not (st13.wasser_effect(0)['gefahr'] or st13.schulweg_effect(0)['gefahr'] or st13.bibliothek_effect(0)['gefahr'])
# Bruder-Dialog kennt neue Systeme
dm13.update(wasser=85, schulweg=85, bibliothek=85, buecher=4, archiv=85, propaganda=10)
st13.mem['tower_blick'] = 30; st13.brother_seen.clear(); _lines = []
for _ in range(60):
    _got = st13.brother_line(st13.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Brunnen laufen' in x for x in _lines) and any('Kinder lachen' in x for x in _lines), _lines
assert any('Lesekreis' in x or 'Bibliothek' in x for x in _lines), _lines

# Nachtbus + Tauschregal + Chor
st14 = S.Stadtleben.__new__(S.Stadtleben); st14.g, st14.mem = G(), S._fresh()
st14.run = {str(i): S._fresh_district() for i in range(5)}
st14.reset_floor(); st14.season_event = S.SEASON_EVENT['winter']; st14.warmth = 70
dm14 = st14.mem['viertel']['0']
assert (dm14['nachtbus'], dm14['fahrkarten'], dm14['tauschregal'], dm14['werkzeuge'], dm14['chor'], dm14['lieder']) == (50, 2, 50, 1, 50, 0)
st14.remember('festung_genommen', ruf=1); st14.remember('gerettet', ruf=1)
assert (dm14['nachtbus'], dm14['fahrkarten'], dm14['tauschregal'], dm14['werkzeuge'], dm14['chor'], dm14['lieder']) == (67, 4, 67, 3, 66, 3), dm14
st14.remember('chaos'); st14.remember('psycho_chaos')
assert (dm14['nachtbus'], dm14['fahrkarten'], dm14['tauschregal'], dm14['werkzeuge'], dm14['chor'], dm14['lieder']) == (45, 2, 44, 0, 43, 0), dm14
dm14.update(nachtbus=85, tauschregal=85, chor=85, lieder=4, radio_netz=85, propaganda=10, ruf=0)
ne, te, ce = st14.nachtbus_effect(0), st14.tauschregal_effect(0), st14.chor_effect(0)
assert ne['rumor_mult'] > 1 and ne['price_mult'] < 1 and te['price_mult'] == 0.94 and te['ram_mult'] > 1
assert ce['konzert_bereit'] and ce['propaganda_decay'] == -3 and ce['quiet_mult'] > 1
assert any('Nachtbus Busse fahren' in x for x in st14.news_lines())
assert any('Tauschregal Regale voll' in x for x in st14.news_lines())
assert any('Chor Chor singt' in x for x in st14.news_lines())
# Nachtfahrt: Fahrkarten + blockierte Route -> Versorgung/Klinik/Schulweg/Hoffnung
dm14.update(nachtbus=85, fahrkarten=3, route='blockiert', route_staerke=2, versorgung=50,
            klinik=50, schulweg=50, hoffnung=50, netz=50, propaganda=10)
st14.mem['tower_blick'] = 30
assert st14.nachtbus_effect(0)['fahrt_bereit']
ev14 = st14._nachtbus_ebene(st14.g, 0)
assert ev14['ereignis'] == 'nachtfahrt' and dm14['fahrkarten'] == 1, dm14
assert (dm14['versorgung'], dm14['klinik'], dm14['schulweg'], dm14['hoffnung']) == (56, 54, 54, 53), dm14
assert st14.mem['tower_blick'] == 32 and not st14.nachtbus_effect(0)['fahrt_bereit']
# Netz traegt Bus
dm14.update(nachtbus=50, fahrkarten=0, route='', netz=85)
ev14 = st14._nachtbus_ebene(st14.g, 0)
assert ev14['ereignis'] == '' and dm14['nachtbus'] == 53, dm14
# Ausleihe: Werkzeuge -> Projekt/Werkstatt/Versorgung/Schuld, keine Credits
dm14.update(tauschregal=85, werkzeuge=4, projekt_art='markt', projekt_fortschritt=50,
            werkstatt=50, versorgung=50, stadt_schuld=0, propaganda=10)
assert st14.tauschregal_effect(0)['ausleihe_bereit']
ev14 = st14._tauschregal_ebene(st14.g, 0)
assert ev14['ereignis'] == 'ausleihe' and dm14['werkzeuge'] == 1, dm14
assert (dm14['projekt_fortschritt'], dm14['werkstatt'], dm14['versorgung'], dm14['stadt_schuld']) == (70, 58, 54, 1), dm14
# Konzert: Lieder + Radio -> Propaganda runter, Hoffnung/Bibliothek/Schulweg rauf
dm14.update(chor=85, lieder=4, radio_netz=85, propaganda=60, hoffnung=50,
            bibliothek=50, schulweg=50)
st14.mem['tower_blick'] = 30
ev14 = st14._chor_ebene(st14.g, 0)
assert ev14['ereignis'] == 'konzert' and dm14['lieder'] == 1, dm14
assert (dm14['propaganda'], dm14['hoffnung'], dm14['bibliothek'], dm14['schulweg']) == (54, 55, 53, 53), dm14
assert st14.mem['tower_blick'] == 32 and not st14.chor_effect(0)['konzert_bereit']
# Gefahr Tower+Propaganda, Warnnetz schuetzt alle drei
dm14.update(nachtbus=85, fahrkarten=4, tauschregal=85, werkzeuge=4, chor=85, lieder=4,
            propaganda=90, ruf=0, versorgung=50, hoffnung=50, netz=50)
st14.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st14.face_state(0, _f[0])['geholfen'] = 0
assert st14.nachtbus_effect(0)['gefahr'] and st14.tauschregal_effect(0)['gefahr'] and st14.chor_effect(0)['gefahr']
assert st14._nachtbus_ebene(st14.g, 0)['ereignis'] == 'bus_kontrolle' and dm14['nachtbus'] == 71 and dm14['fahrkarten'] == 2
assert st14._tauschregal_ebene(st14.g, 0)['ereignis'] == 'regal_beschlagnahmt' and dm14['tauschregal'] == 71 and dm14['werkzeuge'] == 2
assert st14._chor_ebene(st14.g, 0)['ereignis'] == 'chor_verbot' and dm14['chor'] == 71 and dm14['lieder'] == 2
st14.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st14.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm14.update(nachtbus=85, tauschregal=85, chor=85, ruf=3)
assert not (st14.nachtbus_effect(0)['gefahr'] or st14.tauschregal_effect(0)['gefahr'] or st14.chor_effect(0)['gefahr'])
# Bruder-Dialog kennt neue Systeme
dm14.update(nachtbus=85, tauschregal=85, chor=85, lieder=4, radio_netz=85, propaganda=10)
st14.mem['tower_blick'] = 30; st14.brother_seen.clear(); _lines = []
for _ in range(80):
    _got = st14.brother_line(st14.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Busse fahren' in x for x in _lines) and any('Teilen statt Kaufen' in x for x in _lines), _lines
assert any('Konzert' in x or 'Chor singt' in x for x in _lines), _lines


# Botennetz + Gemeinschaftskueche + Kleiderkammer
st15 = S.Stadtleben.__new__(S.Stadtleben); st15.g, st15.mem = G(), S._fresh()
st15.run = {str(i): S._fresh_district() for i in range(5)}
st15.reset_floor(); st15.season_event = S.SEASON_EVENT['winter']; st15.warmth = 70
dm15 = st15.mem['viertel']['0']
assert (dm15['botennetz'], dm15['pakete'], dm15['kueche'], dm15['mahlzeiten'], dm15['kleiderkammer'], dm15['maentel']) == (50, 1, 50, 0, 50, 1)
st15.remember('festung_genommen', ruf=1); st15.remember('gerettet', ruf=1)
assert (dm15['botennetz'], dm15['pakete'], dm15['kueche'], dm15['mahlzeiten'], dm15['kleiderkammer'], dm15['maentel']) == (67, 3, 67, 3, 66, 3), dm15
st15.remember('chaos'); st15.remember('psycho_chaos')
assert (dm15['botennetz'], dm15['pakete'], dm15['kueche'], dm15['mahlzeiten'], dm15['kleiderkammer'], dm15['maentel']) == (45, 1, 44, 0, 44, 0), dm15
dm15.update(botennetz=85, pakete=4, kueche=85, mahlzeiten=4, kleiderkammer=85, maentel=4,
            route='blockiert', route_staerke=2, versorgung=20, klinik=50, archiv=50,
            hoffnung=50, waermestuben=50, schulweg=50, netz=50, propaganda=10, ruf=0)
be, ke, kle = st15.botennetz_effect(0), st15.kueche_effect(0), st15.kleiderkammer_effect(0)
assert be['lieferung_bereit'] and be['rumor_mult'] > 1 and be['trace_mult'] < 1
assert ke['essen_bereit'] and ke['price_mult'] == 0.95 and ke['drain_mult'] < 1
assert kle['drain_mult'] == 0.88 and kle['rast_waerme'] == 5.0
assert any('Botennetz Boten fahren' in x for x in st15.news_lines())
assert any('Gemeinschaftsküche Toepfe voll' in x for x in st15.news_lines())
assert any('Kleiderkammer Regale voll' in x for x in st15.news_lines())
# Lieferung: Pakete + blockierte Route -> Versorgung/Klinik/Archiv/Hoffnung
st15.mem['tower_blick'] = 30; dm15.update(nachtbus=50)
ev15 = st15._botennetz_ebene(st15.g, 0)
assert ev15['ereignis'] == 'lieferung' and dm15['pakete'] == 1, dm15
assert (dm15['versorgung'], dm15['klinik'], dm15['archiv'], dm15['hoffnung']) == (25, 54, 53, 53), dm15
assert st15.mem['tower_blick'] == 32 and not st15.botennetz_effect(0)['lieferung_bereit']
# Bus traegt Boten
dm15.update(botennetz=50, pakete=0, route='', versorgung=50, nachtbus=85)
ev15 = st15._botennetz_ebene(st15.g, 0)
assert ev15['ereignis'] == '' and dm15['botennetz'] == 53, dm15
# Gemeinsames Essen: Mahlzeiten + Not -> Versorgung/Hoffnung/Zuflucht/Schuld/Waerme
dm15.update(kueche=85, mahlzeiten=4, versorgung=20, hoffnung=50, zuflucht_vorrat=1,
            stadt_schuld=0, waermestuben=50, garten=50, propaganda=10)
st15.mem['tower_blick'] = 30; st15.warmth = 60
assert st15.kueche_effect(0)['essen_bereit']
ev15 = st15._kueche_ebene(st15.g, 0)
assert ev15['ereignis'] == 'gemeinsames_essen' and dm15['mahlzeiten'] == 1, dm15
assert (dm15['versorgung'], dm15['hoffnung'], dm15['zuflucht_vorrat'], dm15['stadt_schuld']) == (25, 55, 2, 1), dm15
assert st15.warmth == 70 and st15.mem['tower_blick'] == 32
# Garten traegt Kueche
dm15.update(kueche=50, mahlzeiten=0, versorgung=50, garten=85)
ev15 = st15._kueche_ebene(st15.g, 0)
assert ev15['ereignis'] == '' and dm15['kueche'] == 53, dm15
# Maentel-Ausgabe: Maentel + Schulweg-Not -> Schulweg/Hoffnung/Stuben/Waerme
dm15.update(kleiderkammer=85, maentel=4, schulweg=15, hoffnung=50, waermestuben=50,
            netz=50, tauschregal=50, propaganda=10)
st15.mem['tower_blick'] = 30; st15.warmth = 60
assert st15.kleiderkammer_effect(0)['ausgabe_bereit']
ev15 = st15._kleiderkammer_ebene(st15.g, 0)
assert ev15['ereignis'] == 'maentel_ausgabe' and dm15['maentel'] == 1, dm15
assert (dm15['schulweg'], dm15['hoffnung'], dm15['waermestuben']) == (20, 54, 54), dm15
assert st15.warmth == 68 and st15.mem['tower_blick'] == 32
# Tauschregal traegt Kleiderkammer
dm15.update(kleiderkammer=50, maentel=0, schulweg=50, waermestuben=50, netz=50, tauschregal=85)
ev15 = st15._kleiderkammer_ebene(st15.g, 0)
assert ev15['ereignis'] == '' and dm15['kleiderkammer'] == 53, dm15
# Gefahr Tower+Propaganda, Warnnetz schuetzt alle drei
dm15.update(botennetz=85, pakete=4, kueche=85, mahlzeiten=4, kleiderkammer=85, maentel=4,
            propaganda=90, ruf=0, hoffnung=50, nachtbus=50, garten=50, tauschregal=50)
st15.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st15.face_state(0, _f[0])['geholfen'] = 0
assert st15.botennetz_effect(0)['gefahr'] and st15.kueche_effect(0)['gefahr'] and st15.kleiderkammer_effect(0)['gefahr']
assert st15._botennetz_ebene(st15.g, 0)['ereignis'] == 'boten_kontrolle' and dm15['botennetz'] == 71 and dm15['pakete'] == 2
assert st15._kueche_ebene(st15.g, 0)['ereignis'] == 'kueche_geschlossen' and dm15['kueche'] == 71 and dm15['mahlzeiten'] == 2
assert st15._kleiderkammer_ebene(st15.g, 0)['ereignis'] == 'kammer_beschlagnahmt' and dm15['kleiderkammer'] == 71 and dm15['maentel'] == 2
st15.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st15.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm15.update(botennetz=85, kueche=85, kleiderkammer=85, ruf=3)
assert not (st15.botennetz_effect(0)['gefahr'] or st15.kueche_effect(0)['gefahr'] or st15.kleiderkammer_effect(0)['gefahr'])
# Bruder-Dialog kennt neue Systeme
dm15.update(botennetz=85, kueche=85, kleiderkammer=85, propaganda=10, versorgung=50,
            schulweg=50, waermestuben=50, netz=50, route='')
st15.mem['tower_blick'] = 30; st15.brother_seen.clear(); _lines = []
for _ in range(100):
    _got = st15.brother_line(st15.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Boten fahren' in x for x in _lines) and any('Küche kocht' in x for x in _lines), _lines
assert any('Mäntel' in x for x in _lines), _lines


# Fotolabor + Brandwache + Tierstation
st16 = S.Stadtleben.__new__(S.Stadtleben); st16.g, st16.mem = G(), S._fresh()
st16.run = {str(i): S._fresh_district() for i in range(5)}
st16.reset_floor(); st16.season_event = S.SEASON_EVENT['winter']; st16.warmth = 70
dm16 = st16.mem['viertel']['0']
assert (dm16['fotolabor'], dm16['beweise'], dm16['brandwache'], dm16['loeschmittel'], dm16['tierstation'], dm16['tiere']) == (50, 1, 50, 1, 50, 1)
st16.remember('festung_genommen', ruf=1); st16.remember('gerettet', ruf=1)
assert (dm16['fotolabor'], dm16['beweise'], dm16['brandwache'], dm16['loeschmittel'], dm16['tierstation'], dm16['tiere']) == (67, 4, 67, 3, 67, 3), dm16
st16.remember('chaos'); st16.remember('psycho_chaos')
assert (dm16['fotolabor'], dm16['beweise'], dm16['brandwache'], dm16['loeschmittel'], dm16['tierstation'], dm16['tiere']) == (43, 0, 41, 0, 43, 0), dm16
dm16.update(fotolabor=85, beweise=4, brandwache=85, loeschmittel=4, tierstation=85, tiere=4,
            propaganda=60, archiv=50, hoffnung=50, waermestuben=50, kueche=50,
            schulweg=50, netz=50, ruf=0)
fe, bre, tie = st16.fotolabor_effect(0), st16.brandwache_effect(0), st16.tierstation_effect(0)
assert fe['ausstellung_bereit'] and fe['rumor_mult'] > 1 and fe['trace_mult'] < 1 and fe['propaganda_decay'] == -2
assert bre['patrol_t'] == 60.0 and bre['drain_mult'] < 1 and tie['quiet_mult'] == 1.2 and tie['trace_mult'] < 1
assert any('Fotolabor Dunkelkammer offen' in x for x in st16.news_lines())
assert any('Brandwache Eimerkette bereit' in x for x in st16.news_lines())
assert any('Tierstation Station offen' in x for x in st16.news_lines())
# Ausstellung: Beweise + Propaganda-Not -> Propaganda runter, Archiv/Brandwache/Hoffnung rauf
st16.mem['tower_blick'] = 30
ev16 = st16._fotolabor_ebene(st16.g, 0)
assert ev16['ereignis'] == 'beweis_ausstellung' and dm16['beweise'] == 1, dm16
assert (dm16['propaganda'], dm16['archiv'], dm16['brandwache'], dm16['hoffnung']) == (53, 55, 88, 54), dm16
assert st16.mem['tower_blick'] == 32 and not st16.fotolabor_effect(0)['ausstellung_bereit']
# Archiv traegt Fotolabor
dm16.update(fotolabor=50, beweise=0, archiv=85, propaganda=10)
ev16 = st16._fotolabor_ebene(st16.g, 0)
assert ev16['ereignis'] == '' and dm16['fotolabor'] == 53, dm16
# Brand-Einsatz: Loeschmittel + Stuben-Not -> Sicherheit/Archiv/Kueche/Stuben/Hoffnung/Waerme
dm16.update(brandwache=85, loeschmittel=4, sicherheit=50, archiv=50, kueche=50,
            waermestuben=15, hoffnung=50, netz=50, wasser=50, propaganda=10)
st16.mem['tower_blick'] = 30; st16.warmth = 60
assert st16.brandwache_effect(0)['einsatz_bereit']
ev16 = st16._brandwache_ebene(st16.g, 0)
assert ev16['ereignis'] == 'brand_einsatz' and dm16['loeschmittel'] == 1, dm16
assert (dm16['sicherheit'], dm16['archiv'], dm16['kueche'], dm16['waermestuben'], dm16['hoffnung']) == (55, 53, 53, 18, 53), dm16
assert st16.warmth == 66 and st16.mem['tower_blick'] == 32
# Wasser traegt Brandwache
dm16.update(brandwache=50, loeschmittel=0, waermestuben=50, kueche=50, archiv=50, netz=50, wasser=85)
ev16 = st16._brandwache_ebene(st16.g, 0)
assert ev16['ereignis'] == '' and dm16['brandwache'] == 53, dm16
# Tier-Vermittlung: Tiere + Schulweg-Not -> Schulweg/Hoffnung/Zuflucht/Waerme
dm16.update(tierstation=85, tiere=4, schulweg=15, hoffnung=50, zuflucht_vorrat=1,
            kueche=50, propaganda=10)
st16.mem['tower_blick'] = 30; st16.warmth = 60
assert st16.tierstation_effect(0)['vermittlung_bereit']
ev16 = st16._tierstation_ebene(st16.g, 0)
assert ev16['ereignis'] == 'tier_vermittlung' and dm16['tiere'] == 1, dm16
assert (dm16['schulweg'], dm16['hoffnung'], dm16['zuflucht_vorrat']) == (20, 55, 2), dm16
assert st16.warmth == 68 and st16.mem['tower_blick'] == 31
# Kueche traegt Tierstation
dm16.update(tierstation=50, tiere=0, schulweg=50, hoffnung=50, kueche=85)
ev16 = st16._tierstation_ebene(st16.g, 0)
assert ev16['ereignis'] == '' and dm16['tierstation'] == 53, dm16
# Gefahr Tower+Propaganda, Warnnetz schuetzt alle drei
dm16.update(fotolabor=85, beweise=4, brandwache=85, loeschmittel=4, tierstation=85, tiere=4,
            propaganda=90, ruf=0, hoffnung=50, sicherheit=50, archiv=50, kueche=50, wasser=50)
st16.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st16.face_state(0, _f[0])['geholfen'] = 0
assert st16.fotolabor_effect(0)['gefahr'] and st16.brandwache_effect(0)['gefahr'] and st16.tierstation_effect(0)['gefahr']
assert st16._fotolabor_ebene(st16.g, 0)['ereignis'] == 'kamera_raz' and dm16['fotolabor'] == 71 and dm16['beweise'] == 2
assert st16._brandwache_ebene(st16.g, 0)['ereignis'] == 'wache_verboten' and dm16['brandwache'] == 71 and dm16['loeschmittel'] == 2
assert st16._tierstation_ebene(st16.g, 0)['ereignis'] == 'tiere_geraeumt' and dm16['tierstation'] == 71 and dm16['tiere'] == 2
st16.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st16.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm16.update(fotolabor=85, brandwache=85, tierstation=85, ruf=3)
assert not (st16.fotolabor_effect(0)['gefahr'] or st16.brandwache_effect(0)['gefahr'] or st16.tierstation_effect(0)['gefahr'])
# Bruder-Dialog kennt neue Systeme
dm16.update(fotolabor=85, brandwache=85, tierstation=85, propaganda=10, schulweg=50, hoffnung=50)
st16.mem['tower_blick'] = 30; st16.brother_seen.clear(); _lines = []
for _ in range(120):
    _got = st16.brother_line(st16.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Dunkelkammer ist offen' in x for x in _lines) and any('Brandwache steht' in x for x in _lines), _lines
assert any('Tierstation ist offen' in x for x in _lines), _lines

# Schlafsaal + Lastenrad + Kuehlkette
st17 = S.Stadtleben.__new__(S.Stadtleben); st17.g, st17.mem = G(), S._fresh()
st17.run = {str(i): S._fresh_district() for i in range(5)}
st17.reset_floor(); st17.season_event = S.SEASON_EVENT['winter']; st17.warmth = 70
dm17 = st17.mem['viertel']['0']
assert (dm17['schlafsaal'], dm17['betten'], dm17['lastenrad'], dm17['raeder'], dm17['kuehlkette'], dm17['medizin']) == (50, 1, 50, 1, 50, 1)
st17.remember('festung_genommen', ruf=1); st17.remember('gerettet', ruf=1)
assert (dm17['schlafsaal'], dm17['betten'], dm17['lastenrad'], dm17['raeder'], dm17['kuehlkette'], dm17['medizin']) == (67, 3, 67, 3, 67, 4), dm17
st17.remember('chaos'); st17.remember('psycho_chaos')
assert (dm17['schlafsaal'], dm17['betten'], dm17['lastenrad'], dm17['raeder'], dm17['kuehlkette'], dm17['medizin']) == (43, 0, 45, 0, 43, 0), dm17
dm17.update(schlafsaal=85, betten=4, lastenrad=85, raeder=4, kuehlkette=85, medizin=4,
            propaganda=10, waermestuben=15, versorgung=30, klinik=15, hoffnung=50, ruf=0)
sse, lre, kke = st17.schlafsaal_effect(0), st17.lastenrad_effect(0), st17.kuehlkette_effect(0)
assert sse['nacht_bereit'] and sse['drain_mult'] < 1 and sse['quiet_mult'] > 1
assert lre['fahrt_bereit'] and lre['rumor_mult'] > 1 and lre['trace_mult'] < 1
assert kke['ausgabe_bereit'] and kke['ram_mult'] > 1 and kke['quiet_mult'] > 1
assert any('Schlafsaal Betten frei' in x for x in st17.news_lines())
assert any('Lastenrad-Flotte Flotte rollt' in x for x in st17.news_lines())
assert any('Kühlkette Kuehlboxen kalt' in x for x in st17.news_lines())
# Betten-Nacht: Betten + Stuben-Not -> Stuben/Schulweg/Hoffnung/Zuflucht/Waerme
dm17.update(schlafsaal=85, betten=4, waermestuben=15, kleiderkammer=50, schulweg=50,
            hoffnung=50, zuflucht_vorrat=1, propaganda=10)
st17.mem['tower_blick'] = 30; st17.warmth = 60
ev17 = st17._schlafsaal_ebene(st17.g, 0)
assert ev17['ereignis'] == 'betten_nacht' and dm17['betten'] == 1, dm17
assert (dm17['waermestuben'], dm17['schulweg'], dm17['hoffnung'], dm17['zuflucht_vorrat']) == (19, 53, 54, 2), dm17
assert st17.warmth == 70 and st17.mem['tower_blick'] == 31
# Kleiderkammer traegt Schlafsaal
dm17.update(schlafsaal=50, betten=0, kleiderkammer=85, waermestuben=50, hoffnung=50)
assert st17._schlafsaal_ebene(st17.g, 0)['ereignis'] == '' and dm17['schlafsaal'] == 53, dm17
# Lasten-Fahrt: Raeder + Versorgungs-Not -> Versorgung/Kueche/Boten/Klinik/Hoffnung
dm17.update(lastenrad=85, raeder=4, versorgung=30, kueche=50, botennetz=50,
            klinik=50, hoffnung=50, werkstatt=50, route='', propaganda=10)
st17.mem['tower_blick'] = 30
assert st17.lastenrad_effect(0)['fahrt_bereit']
ev17 = st17._lastenrad_ebene(st17.g, 0)
assert ev17['ereignis'] == 'lasten_fahrt' and dm17['raeder'] == 1, dm17
assert (dm17['versorgung'], dm17['kueche'], dm17['botennetz'], dm17['klinik'], dm17['hoffnung']) == (36, 53, 53, 52, 53), dm17
assert st17.mem['tower_blick'] == 32
# Werkstatt traegt Lastenrad
dm17.update(lastenrad=50, raeder=0, werkstatt=85, versorgung=50, kueche=50, botennetz=50)
assert st17._lastenrad_ebene(st17.g, 0)['ereignis'] == '' and dm17['lastenrad'] == 53, dm17
# Medizin-Ausgabe: Medizin + Klinik-Not -> Klinik/Schlafsaal/Hoffnung/Sicherheit/Waerme
dm17.update(kuehlkette=85, medizin=4, klinik=15, netz=50, wasser=50, schlafsaal=50,
            hoffnung=50, sicherheit=50, lastenrad=50, propaganda=10)
st17.mem['tower_blick'] = 30; st17.warmth = 60
assert st17.kuehlkette_effect(0)['ausgabe_bereit']
ev17 = st17._kuehlkette_ebene(st17.g, 0)
assert ev17['ereignis'] == 'medizin_ausgabe' and dm17['medizin'] == 1, dm17
assert (dm17['klinik'], dm17['schlafsaal'], dm17['hoffnung'], dm17['sicherheit']) == (21, 53, 54, 52), dm17
assert st17.warmth == 64 and st17.mem['tower_blick'] == 32
# Netz + Lastenrad tragen Kuehlkette
dm17.update(kuehlkette=50, medizin=0, klinik=50, netz=85, lastenrad=85)
assert st17._kuehlkette_ebene(st17.g, 0)['ereignis'] == '' and dm17['kuehlkette'] == 56, dm17
# Gefahr Tower+Propaganda, Warnnetz schuetzt alle drei
dm17.update(schlafsaal=85, betten=4, lastenrad=85, raeder=4, kuehlkette=85, medizin=4,
            propaganda=90, ruf=0, hoffnung=50, versorgung=50, klinik=50,
            kleiderkammer=50, werkstatt=50, netz=50)
st17.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st17.face_state(0, _f[0])['geholfen'] = 0
assert st17.schlafsaal_effect(0)['gefahr'] and st17.lastenrad_effect(0)['gefahr'] and st17.kuehlkette_effect(0)['gefahr']
assert st17._schlafsaal_ebene(st17.g, 0)['ereignis'] == 'saal_geraeumt' and dm17['schlafsaal'] == 71 and dm17['betten'] == 2
assert st17._lastenrad_ebene(st17.g, 0)['ereignis'] == 'raeder_beschlagnahmt' and dm17['lastenrad'] == 71 and dm17['raeder'] == 2
# Lastenrad-Synergie traegt Kuehlkette auch nach Rationierung (+3)
assert st17._kuehlkette_ebene(st17.g, 0)['ereignis'] == 'medizin_rationiert' and dm17['kuehlkette'] == 74 and dm17['medizin'] == 2
st17.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st17.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm17.update(schlafsaal=85, lastenrad=85, kuehlkette=85, ruf=3)
assert not (st17.schlafsaal_effect(0)['gefahr'] or st17.lastenrad_effect(0)['gefahr'] or st17.kuehlkette_effect(0)['gefahr'])
# Bruder-Dialog kennt neue Systeme
dm17.update(schlafsaal=85, betten=0, lastenrad=85, raeder=0, kuehlkette=85, medizin=0,
            propaganda=10, waermestuben=50, kleiderkammer=50, hoffnung=50,
            versorgung=50, kueche=50, botennetz=50, klinik=50, netz=50, wasser=50, route='')
st17.mem['tower_blick'] = 30; st17.brother_seen.clear(); _lines = []
for _ in range(160):
    _got = st17.brother_line(st17.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Schlafsaal ist offen' in x for x in _lines) and any('Lastenrad-Flotte rollt' in x for x in _lines), _lines
assert any('Kühlkette hält' in x for x in _lines), _lines


# Notstrom + Daecher + Rechtsberatung
st18 = S.Stadtleben.__new__(S.Stadtleben); st18.g, st18.mem = G(), S._fresh()
st18.run = {str(i): S._fresh_district() for i in range(5)}
st18.reset_floor(); st18.season_event = S.SEASON_EVENT['winter']; st18.warmth = 70
dm18 = st18.mem['viertel']['0']
assert (dm18['speicher'], dm18['ladungen'], dm18['daecher'], dm18['material'], dm18['rechtsberatung'], dm18['faelle']) == (50, 1, 50, 1, 50, 1)
st18.remember('festung_genommen', ruf=1); st18.remember('gerettet', ruf=1)
assert (dm18['speicher'], dm18['ladungen'], dm18['daecher'], dm18['material'], dm18['rechtsberatung'], dm18['faelle']) == (67, 4, 67, 3, 68, 4), dm18
st18.remember('chaos'); st18.remember('psycho_chaos')
assert (dm18['speicher'], dm18['ladungen'], dm18['daecher'], dm18['material'], dm18['rechtsberatung'], dm18['faelle']) == (43, 0, 41, 0, 44, 0), dm18
dm18.update(speicher=85, ladungen=4, daecher=85, material=4, rechtsberatung=85, faelle=4,
            propaganda=10, netz=15, schlafsaal=15, hoffnung=50, ruf=0)
spe, dae, rbe = st18.speicher_effect(0), st18.daecher_effect(0), st18.rechtsberatung_effect(0)
assert spe['nacht_bereit'] and spe['ram_mult'] > 1 and spe['trace_mult'] < 1
assert dae['wochenende_bereit'] and dae['drain_mult'] < 1 and dae['quiet_mult'] > 1
assert rbe['fall_bereit'] and rbe['propaganda_decay'] < 0 and rbe['rumor_mult'] > 1
assert any('Notstrom Fenster hell' in x for x in st18.news_lines())
assert any('Dächer Daecher dicht' in x for x in st18.news_lines())
assert any('Rechtsberatung Beratung offen' in x for x in st18.news_lines())
# Blackout-Nacht
dm18.update(speicher=85, ladungen=4, netz=15, kuehlkette=50, radio_netz=50, klinik=50,
            hoffnung=50, werkstatt=50, propaganda=10)
st18.mem['tower_blick'] = 30; st18.warmth = 60
ev18 = st18._speicher_ebene(st18.g, 0)
assert ev18['ereignis'] == 'blackout_nacht' and dm18['ladungen'] == 1, dm18
assert (dm18['netz'], dm18['kuehlkette'], dm18['radio_netz'], dm18['klinik'], dm18['hoffnung']) == (20, 54, 54, 53, 54), dm18
assert st18.warmth == 66 and st18.mem['tower_blick'] == 32
# Netz + Werkstatt tragen Speicher
dm18.update(speicher=50, ladungen=0, netz=85, werkstatt=85, kuehlkette=50, radio_netz=50)
assert st18._speicher_ebene(st18.g, 0)['ereignis'] == '' and dm18['speicher'] == 56, dm18
# Dach-Wochenende
dm18.update(daecher=85, material=4, schlafsaal=15, waermestuben=50, kueche=50,
            sicherheit=50, hoffnung=50, brandwache=50, tauschregal=50, werkstatt=50, propaganda=10)
st18.mem['tower_blick'] = 30; st18.warmth = 60
ev18 = st18._daecher_ebene(st18.g, 0)
assert ev18['ereignis'] == 'dach_wochenende' and dm18['material'] == 1, dm18
assert (dm18['schlafsaal'], dm18['waermestuben'], dm18['kueche'], dm18['sicherheit'], dm18['hoffnung']) == (20, 54, 53, 53, 54), dm18
assert st18.warmth == 68 and st18.mem['tower_blick'] == 32
# Brandwache + Regal + Werkstatt tragen Daecher
dm18.update(daecher=50, material=0, schlafsaal=50, waermestuben=50, brandwache=85, tauschregal=85, werkstatt=85)
assert st18._daecher_ebene(st18.g, 0)['ereignis'] == '' and dm18['daecher'] == 56, dm18
# Fall gewonnen
dm18.update(rechtsberatung=85, faelle=4, schlafsaal=15, hoffnung=50, sicherheit=50,
            archiv=50, propaganda=70, stadt_schuld=0, archiv_f=0)
dm18.update(fotolabor=50, bibliothek=50)
st18.mem['tower_blick'] = 30
ev18 = st18._rechtsberatung_ebene(st18.g, 0)
assert ev18['ereignis'] == 'fall_gewonnen' and dm18['faelle'] == 1, dm18
assert (dm18['schlafsaal'], dm18['hoffnung'], dm18['sicherheit'], dm18['archiv'], dm18['propaganda'], dm18['stadt_schuld']) == (20, 55, 54, 53, 64, 1), dm18
assert st18.mem['tower_blick'] == 32
# Archiv + Foto + Bibliothek tragen Beratung
dm18.update(rechtsberatung=50, faelle=0, schlafsaal=50, propaganda=10, hoffnung=50, sicherheit=50,
            archiv=85, fotolabor=85, bibliothek=85)
assert st18._rechtsberatung_ebene(st18.g, 0)['ereignis'] == '' and dm18['rechtsberatung'] == 56, dm18
# Gefahr + Warnnetz
dm18.update(speicher=85, ladungen=4, daecher=85, material=4, rechtsberatung=85, faelle=4,
            propaganda=90, ruf=0, netz=50, werkstatt=50, schlafsaal=50, hoffnung=50,
            brandwache=50, tauschregal=50, archiv=50, fotolabor=50, bibliothek=50)
st18.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st18.face_state(0, _f[0])['geholfen'] = 0
assert st18.speicher_effect(0)['gefahr'] and st18.daecher_effect(0)['gefahr'] and st18.rechtsberatung_effect(0)['gefahr']
assert st18._speicher_ebene(st18.g, 0)['ereignis'] == 'akkus_beschlagnahmt' and dm18['speicher'] == 71 and dm18['ladungen'] == 2
assert st18._daecher_ebene(st18.g, 0)['ereignis'] == 'reparatur_verboten' and dm18['daecher'] == 71 and dm18['material'] == 2
assert st18._rechtsberatung_ebene(st18.g, 0)['ereignis'] == 'beratung_geschlossen' and dm18['rechtsberatung'] == 71 and dm18['faelle'] == 2
st18.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st18.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm18.update(speicher=85, daecher=85, rechtsberatung=85, ruf=3)
assert not (st18.speicher_effect(0)['gefahr'] or st18.daecher_effect(0)['gefahr'] or st18.rechtsberatung_effect(0)['gefahr'])
# Bruder-Dialog
dm18.update(speicher=85, ladungen=0, daecher=85, material=0, rechtsberatung=85, faelle=0,
            propaganda=10, netz=50, kuehlkette=50, radio_netz=50, schlafsaal=50,
            waermestuben=50, brandwache=50, hoffnung=50, sicherheit=50)
st18.mem['tower_blick'] = 30; st18.brother_seen.clear(); _lines = []
for _ in range(200):
    _got = st18.brother_line(st18.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Fenster hell' in x for x in _lines) and any('Dach-Wochenende' in x for x in _lines), _lines
assert any('gewonnenen Prozess' in x for x in _lines), _lines



# Flurpaten + Dolmetsch-Netz + Pflegekreis
st19 = S.Stadtleben.__new__(S.Stadtleben); st19.g, st19.mem = G(), S._fresh()
st19.run = {str(i): S._fresh_district() for i in range(5)}
st19.reset_floor(); st19.season_event = S.SEASON_EVENT['winter']; st19.warmth = 70
dm19 = st19.mem['viertel']['0']
assert (dm19['flurpaten'], dm19['schluessel'], dm19['dolmetschen'], dm19['sprachen'], dm19['pflegekreis'], dm19['besuche']) == (50, 1, 50, 1, 50, 1)
st19.remember('festung_genommen', ruf=1); st19.remember('gerettet', ruf=1)
assert (dm19['flurpaten'], dm19['schluessel'], dm19['dolmetschen'], dm19['sprachen'], dm19['pflegekreis'], dm19['besuche']) == (67, 3, 68, 4, 67, 4), dm19
st19.remember('chaos'); st19.remember('psycho_chaos')
assert (dm19['flurpaten'], dm19['schluessel'], dm19['dolmetschen'], dm19['sprachen'], dm19['pflegekreis'], dm19['besuche']) == (43, 0, 46, 0, 43, 0), dm19
dm19.update(flurpaten=85, schluessel=4, dolmetschen=85, sprachen=4, pflegekreis=85, besuche=4,
            propaganda=70, schlafsaal=15, sicherheit=50, hoffnung=50, ruf=0)
flp, dol, pfl = st19.flurpaten_effect(0), st19.dolmetschen_effect(0), st19.pflegekreis_effect(0)
assert flp['runde_bereit'] and flp['drain_mult'] < 1 and flp['quiet_mult'] > 1
assert dol['sprechstunde_bereit'] and dol['propaganda_decay'] < 0 and dol['rumor_mult'] > 1
assert pfl['besuchsrunde_bereit'] and pfl['ram_mult'] > 1 and pfl['trace_mult'] < 1
assert any('Flurpaten Hoefe offen' in x for x in st19.news_lines())
assert any('Dolmetsch-Netz Sprechstunde offen' in x for x in st19.news_lines())
assert any('Pflegekreis Tueren offen' in x for x in st19.news_lines())
# Schluesselrunde
dm19.update(flurpaten=85, schluessel=4, schlafsaal=15, sicherheit=50, hoffnung=50,
            brandwache=50, waermestuben=50, propaganda=10)
st19.mem['tower_blick'] = 30; st19.warmth = 60
ev19 = st19._flurpaten_ebene(st19.g, 0)
assert ev19['ereignis'] == 'schluesselrunde' and dm19['schluessel'] == 1, dm19
assert (dm19['sicherheit'], dm19['hoffnung'], dm19['schlafsaal'], dm19['brandwache'], dm19['waermestuben']) == (55, 54, 18, 53, 53), dm19
assert st19.warmth == 66 and st19.mem['tower_blick'] == 32
dm19.update(flurpaten=50, schluessel=0, schlafsaal=85, brandwache=85, rechtsberatung=85)
assert st19._flurpaten_ebene(st19.g, 0)['ereignis'] == '' and dm19['flurpaten'] == 56, dm19
# Sprechstunde
dm19.update(dolmetschen=85, sprachen=4, propaganda=70, schulweg=50, archiv=50,
            bibliothek=50, hoffnung=50, stadt_schuld=0, radio_netz=50, rechtsberatung=50)
st19.mem['tower_blick'] = 30
ev19 = st19._dolmetschen_ebene(st19.g, 0)
assert ev19['ereignis'] == 'sprechstunde' and dm19['sprachen'] == 1, dm19
assert (dm19['schulweg'], dm19['archiv'], dm19['bibliothek'], dm19['hoffnung'], dm19['propaganda'], dm19['stadt_schuld']) == (54, 53, 53, 54, 64, 1), dm19
assert st19.mem['tower_blick'] == 32
dm19.update(dolmetschen=50, sprachen=0, propaganda=10, schulweg=50, hoffnung=50,
            archiv=85, bibliothek=85, radio_netz=85, rechtsberatung=85)
assert st19._dolmetschen_ebene(st19.g, 0)['ereignis'] == '' and dm19['dolmetschen'] == 58, dm19
# Besuchsrunde
dm19.update(pflegekreis=85, besuche=4, klinik=15, schlafsaal=50, hoffnung=50,
            waermestuben=50, kueche=50, tierstation=50, propaganda=10)
st19.mem['tower_blick'] = 30; st19.warmth = 60
ev19 = st19._pflegekreis_ebene(st19.g, 0)
assert ev19['ereignis'] == 'besuchsrunde' and dm19['besuche'] == 1, dm19
assert (dm19['klinik'], dm19['schlafsaal'], dm19['hoffnung'], dm19['waermestuben'], dm19['kueche']) == (20, 54, 55, 53, 53), dm19
assert st19.warmth == 68 and st19.mem['tower_blick'] == 32
dm19.update(pflegekreis=50, besuche=0, klinik=85, kueche=85, tierstation=85, schlafsaal=50, hoffnung=50)
assert st19._pflegekreis_ebene(st19.g, 0)['ereignis'] == '' and dm19['pflegekreis'] == 56, dm19
# Gefahr + Warnnetz
dm19.update(flurpaten=85, schluessel=4, dolmetschen=85, sprachen=4, pflegekreis=85, besuche=4,
            propaganda=90, ruf=0, schlafsaal=50, sicherheit=50, hoffnung=50, schulweg=50,
            klinik=50, brandwache=50, rechtsberatung=50, archiv=50, bibliothek=50, radio_netz=50, kueche=50, tierstation=50)
st19.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st19.face_state(0, _f[0])['geholfen'] = 0
assert st19.flurpaten_effect(0)['gefahr'] and st19.dolmetschen_effect(0)['gefahr'] and st19.pflegekreis_effect(0)['gefahr']
assert st19._flurpaten_ebene(st19.g, 0)['ereignis'] == 'schluessel_abgenommen' and dm19['flurpaten'] == 71 and dm19['schluessel'] == 2
assert st19._dolmetschen_ebene(st19.g, 0)['ereignis'] == 'sprechstunde_verboten' and dm19['dolmetschen'] == 71 and dm19['sprachen'] == 2
assert st19._pflegekreis_ebene(st19.g, 0)['ereignis'] == 'besuche_verboten' and dm19['pflegekreis'] == 71 and dm19['besuche'] == 2
st19.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st19.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm19.update(flurpaten=85, dolmetschen=85, pflegekreis=85, ruf=3)
assert not (st19.flurpaten_effect(0)['gefahr'] or st19.dolmetschen_effect(0)['gefahr'] or st19.pflegekreis_effect(0)['gefahr'])
# Bruder-Dialog
dm19.update(flurpaten=85, schluessel=0, dolmetschen=85, sprachen=0, pflegekreis=85, besuche=0,
            propaganda=10, schlafsaal=50, sicherheit=50, waermestuben=50, schulweg=50,
            hoffnung=50, klinik=50)
st19.mem['tower_blick'] = 30; st19.brother_seen.clear(); _lines = []
for _ in range(220):
    _got = st19.brother_line(st19.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Schlüsselrunde' in x for x in _lines) and any('Sprechstunde' in x for x in _lines), _lines
assert any('Besuchsrunde' in x for x in _lines), _lines


# Waschkueche + Mobilitaets-Werkstatt + Jugendraum
st20 = S.Stadtleben.__new__(S.Stadtleben); st20.g, st20.mem = G(), S._fresh()
st20.run = {str(i): S._fresh_district() for i in range(5)}
st20.reset_floor(); st20.season_event = S.SEASON_EVENT['winter']; st20.warmth = 70
dm20 = st20.mem['viertel']['0']
assert (dm20['waschkueche'], dm20['seife'], dm20['mobilitaet'], dm20['teile'], dm20['jugendraum'], dm20['spiele']) == (50, 1, 50, 1, 50, 1)
st20.remember('festung_genommen', ruf=1); st20.remember('gerettet', ruf=1)
assert (dm20['waschkueche'], dm20['seife'], dm20['mobilitaet'], dm20['teile'], dm20['jugendraum'], dm20['spiele']) == (67, 4, 68, 4, 68, 4), dm20
st20.remember('chaos'); st20.remember('psycho_chaos')
assert (dm20['waschkueche'], dm20['seife'], dm20['mobilitaet'], dm20['teile'], dm20['jugendraum'], dm20['spiele']) == (43, 0, 44, 0, 42, 0), dm20
dm20.update(waschkueche=85, seife=4, mobilitaet=85, teile=4, jugendraum=85, spiele=4,
            klinik=15, pflegekreis=15, schulweg=15, propaganda=70, hoffnung=50, ruf=0)
wk, mb, jr = st20.waschkueche_effect(0), st20.mobilitaet_effect(0), st20.jugendraum_effect(0)
assert wk['waschtag_bereit'] and wk['drain_mult'] < 1 and wk['quiet_mult'] > 1
assert mb['reparaturtag_bereit'] and mb['ram_mult'] > 1 and mb['trace_mult'] < 1
assert jr['spielenachmittag_bereit'] and jr['propaganda_decay'] < 0 and jr['rumor_mult'] > 1
assert any('Waschküche Maschinen laufen' in x for x in st20.news_lines())
assert any('Mobilitäts-Werkstatt Rampen offen' in x for x in st20.news_lines())
assert any('Jugendraum Raum voller Lachen' in x for x in st20.news_lines())
# Waschtag
dm20.update(waschkueche=85, seife=4, klinik=15, schlafsaal=50, kleiderkammer=50,
            hoffnung=50, waermestuben=50, wasser=50, propaganda=10)
st20.mem['tower_blick'] = 30; st20.warmth = 60
ev20 = st20._waschkueche_ebene(st20.g, 0)
assert ev20['ereignis'] == 'waschtag' and dm20['seife'] == 1, dm20
assert (dm20['klinik'], dm20['schlafsaal'], dm20['kleiderkammer'], dm20['hoffnung'], dm20['waermestuben']) == (20, 54, 54, 54, 53), dm20
assert st20.warmth == 67 and st20.mem['tower_blick'] == 32
dm20.update(waschkueche=50, seife=0, klinik=85, kleiderkammer=85, wasser=85, schlafsaal=50)
assert st20._waschkueche_ebene(st20.g, 0)['ereignis'] == '' and dm20['waschkueche'] == 56, dm20
# Reparaturtag
dm20.update(mobilitaet=85, teile=4, pflegekreis=15, schulweg=50, klinik=50,
            sicherheit=50, hoffnung=50, werkstatt=50, lastenrad=50, flurpaten=50, propaganda=10)
st20.mem['tower_blick'] = 30; st20.warmth = 60
ev20 = st20._mobilitaet_ebene(st20.g, 0)
assert ev20['ereignis'] == 'reparaturtag' and dm20['teile'] == 1, dm20
assert (dm20['pflegekreis'], dm20['schulweg'], dm20['klinik'], dm20['sicherheit'], dm20['hoffnung']) == (20, 54, 54, 54, 54), dm20
assert st20.warmth == 65 and st20.mem['tower_blick'] == 32
dm20.update(mobilitaet=50, teile=0, pflegekreis=85, schulweg=50, klinik=50,
            werkstatt=85, lastenrad=85, flurpaten=85)
assert st20._mobilitaet_ebene(st20.g, 0)['ereignis'] == '' and dm20['mobilitaet'] == 56, dm20
# Spielenachmittag
dm20.update(jugendraum=85, spiele=4, schulweg=15, hoffnung=50, bibliothek=50,
            archiv=50, sicherheit=50, propaganda=70, stadt_schuld=0, chor=50)
st20.mem['tower_blick'] = 30; st20.warmth = 60
ev20 = st20._jugendraum_ebene(st20.g, 0)
assert ev20['ereignis'] == 'spielenachmittag' and dm20['spiele'] == 1, dm20
assert (dm20['schulweg'], dm20['hoffnung'], dm20['bibliothek'], dm20['archiv'], dm20['sicherheit'], dm20['propaganda'], dm20['stadt_schuld']) == (20, 55, 53, 53, 53, 64, 1), dm20
assert st20.warmth == 66 and st20.mem['tower_blick'] == 32
dm20.update(jugendraum=50, spiele=0, schulweg=85, hoffnung=50, propaganda=10,
            bibliothek=85, chor=85, archiv=50)
assert st20._jugendraum_ebene(st20.g, 0)['ereignis'] == '' and dm20['jugendraum'] == 56, dm20
# Gefahr + Warnnetz
dm20.update(waschkueche=85, seife=4, mobilitaet=85, teile=4, jugendraum=85, spiele=4,
            propaganda=90, ruf=0, klinik=50, schlafsaal=50, kleiderkammer=50, wasser=50,
            pflegekreis=50, schulweg=50, sicherheit=50, hoffnung=50, werkstatt=50,
            lastenrad=50, flurpaten=50, bibliothek=50, chor=50, archiv=50)
st20.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st20.face_state(0, _f[0])['geholfen'] = 0
assert st20.waschkueche_effect(0)['gefahr'] and st20.mobilitaet_effect(0)['gefahr'] and st20.jugendraum_effect(0)['gefahr']
assert st20._waschkueche_ebene(st20.g, 0)['ereignis'] == 'seife_rationiert' and dm20['waschkueche'] == 71 and dm20['seife'] == 2
assert st20._mobilitaet_ebene(st20.g, 0)['ereignis'] == 'hilfsmittel_beschlagnahmt' and dm20['mobilitaet'] == 71 and dm20['teile'] == 2
assert st20._jugendraum_ebene(st20.g, 0)['ereignis'] == 'jugendraum_geschlossen' and dm20['jugendraum'] == 71 and dm20['spiele'] == 2
st20.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st20.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm20.update(waschkueche=85, mobilitaet=85, jugendraum=85, ruf=3)
assert not (st20.waschkueche_effect(0)['gefahr'] or st20.mobilitaet_effect(0)['gefahr'] or st20.jugendraum_effect(0)['gefahr'])
# Bruder-Dialog
dm20.update(waschkueche=85, seife=0, mobilitaet=85, teile=0, jugendraum=85, spiele=0,
            propaganda=10, klinik=50, schlafsaal=50, kleiderkammer=50, pflegekreis=50,
            schulweg=50, hoffnung=50)
st20.mem['tower_blick'] = 30; st20.brother_seen.clear(); _lines = []
for _ in range(260):
    _got = st20.brother_line(st20.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Waschtag' in x for x in _lines) and any('Reparaturtag' in x for x in _lines), _lines
assert any('Spielenachmittag' in x for x in _lines), _lines


# Trauerkreis + Telefonkette + Energieberatung
st21 = S.Stadtleben.__new__(S.Stadtleben); st21.g, st21.mem = G(), S._fresh()
st21.run = {str(i): S._fresh_district() for i in range(5)}
st21.reset_floor(); st21.season_event = S.SEASON_EVENT['winter']; st21.warmth = 70
dm21 = st21.mem['viertel']['0']
assert (dm21['trauerkreis'], dm21['kerzen'], dm21['telefonkette'], dm21['anrufe'], dm21['energieberatung'], dm21['daemmung']) == (50, 1, 50, 1, 50, 1)
st21.remember('festung_genommen', ruf=1); st21.remember('gerettet', ruf=1)
assert (dm21['trauerkreis'], dm21['kerzen'], dm21['telefonkette'], dm21['anrufe'], dm21['energieberatung'], dm21['daemmung']) == (67, 4, 68, 4, 68, 4), dm21
st21.remember('chaos'); st21.remember('psycho_chaos')
assert (dm21['trauerkreis'], dm21['kerzen'], dm21['telefonkette'], dm21['anrufe'], dm21['energieberatung'], dm21['daemmung']) == (41, 0, 44, 0, 44, 0), dm21
dm21.update(trauerkreis=85, kerzen=4, telefonkette=85, anrufe=4, energieberatung=85, daemmung=4,
            hoffnung=15, pflegekreis=15, netz=20, ruf=0)
tr, tk, eb = st21.trauerkreis_effect(0), st21.telefonkette_effect(0), st21.energieberatung_effect(0)
assert tr['abschied_bereit'] and tr['propaganda_decay'] < 0 and tr['quiet_mult'] > 1
assert tk['anrufrunde_bereit'] and tk['rumor_mult'] > 1 and tk['trace_mult'] < 1
assert eb['daemmtag_bereit'] and eb['drain_mult'] < 1 and eb['ram_mult'] > 1
assert any('Trauerkreis Kerzen brennen' in x for x in st21.news_lines())
assert any('Telefonkette Kette klingelt' in x for x in st21.news_lines())
assert any('Energieberatung Fenster warm' in x for x in st21.news_lines())
# Abschiedsrunde
dm21.update(trauerkreis=85, kerzen=4, hoffnung=15, archiv=50, chor=50, pflegekreis=50,
            jugendraum=50, propaganda=70, stadt_schuld=0)
st21.mem['tower_blick'] = 30; st21.warmth = 60
ev21 = st21._trauerkreis_ebene(st21.g, 0)
assert ev21['ereignis'] == 'abschiedsrunde' and dm21['kerzen'] == 1, dm21
assert (dm21['archiv'], dm21['hoffnung'], dm21['chor'], dm21['pflegekreis'], dm21['jugendraum'], dm21['propaganda'], dm21['stadt_schuld']) == (55, 20, 53, 53, 53, 64, 1), dm21
assert st21.warmth == 66 and st21.mem['tower_blick'] == 32
dm21.update(trauerkreis=50, kerzen=0, archiv=85, chor=85, pflegekreis=85, hoffnung=50)
assert st21._trauerkreis_ebene(st21.g, 0)['ereignis'] == '' and dm21['trauerkreis'] == 56, dm21
# Anrufrunde
dm21.update(telefonkette=85, anrufe=4, pflegekreis=15, sicherheit=50, hoffnung=50,
            flurpaten=50, dolmetschen=50, propaganda=10, radio_netz=50)
st21.mem['tower_blick'] = 30; st21.warmth = 60
ev21 = st21._telefonkette_ebene(st21.g, 0)
assert ev21['ereignis'] == 'anrufrunde' and dm21['anrufe'] == 1, dm21
assert (dm21['pflegekreis'], dm21['sicherheit'], dm21['hoffnung'], dm21['flurpaten'], dm21['dolmetschen']) == (20, 54, 54, 53, 53), dm21
assert st21.warmth == 65 and st21.mem['tower_blick'] == 32
dm21.update(telefonkette=50, anrufe=0, pflegekreis=85, flurpaten=85, dolmetschen=85, radio_netz=85, sicherheit=50, hoffnung=50)
assert st21._telefonkette_ebene(st21.g, 0)['ereignis'] == '' and dm21['telefonkette'] == 58, dm21
# Daemmtag
dm21.update(energieberatung=85, daemmung=4, netz=20, waermestuben=50, daecher=50,
            speicher=50, hoffnung=50, propaganda=10, rechtsberatung=50, werkstatt=50)
st21.mem['tower_blick'] = 30; st21.warmth = 60
ev21 = st21._energieberatung_ebene(st21.g, 0)
assert ev21['ereignis'] == 'daemmtag' and dm21['daemmung'] == 1, dm21
assert (dm21['netz'], dm21['waermestuben'], dm21['daecher'], dm21['speicher'], dm21['hoffnung']) == (25, 55, 54, 53, 54), dm21
assert st21.warmth == 69 and st21.mem['tower_blick'] == 32
dm21.update(energieberatung=50, daemmung=0, daecher=85, speicher=85, rechtsberatung=85, werkstatt=85, netz=50, waermestuben=50)
assert st21._energieberatung_ebene(st21.g, 0)['ereignis'] == '' and dm21['energieberatung'] == 58, dm21
# Gefahr + Warnnetz
dm21.update(trauerkreis=85, kerzen=4, telefonkette=85, anrufe=4, energieberatung=85, daemmung=4,
            propaganda=90, ruf=0, hoffnung=50, archiv=50, chor=50, pflegekreis=50,
            sicherheit=50, netz=50, waermestuben=50, daecher=50, speicher=50,
            rechtsberatung=50, werkstatt=50, flurpaten=50, dolmetschen=50, radio_netz=50)
st21.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st21.face_state(0, _f[0])['geholfen'] = 0
assert st21.trauerkreis_effect(0)['gefahr'] and st21.telefonkette_effect(0)['gefahr'] and st21.energieberatung_effect(0)['gefahr']
assert st21._trauerkreis_ebene(st21.g, 0)['ereignis'] == 'abschied_verboten' and dm21['trauerkreis'] == 71 and dm21['kerzen'] == 2
assert st21._telefonkette_ebene(st21.g, 0)['ereignis'] == 'kette_zerschlagen' and dm21['telefonkette'] == 71 and dm21['anrufe'] == 2
assert st21._energieberatung_ebene(st21.g, 0)['ereignis'] == 'energieberatung_geschlossen' and dm21['energieberatung'] == 71 and dm21['daemmung'] == 2
st21.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st21.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm21.update(trauerkreis=85, telefonkette=85, energieberatung=85, ruf=3)
assert not (st21.trauerkreis_effect(0)['gefahr'] or st21.telefonkette_effect(0)['gefahr'] or st21.energieberatung_effect(0)['gefahr'])
# Bruder-Dialog
dm21.update(trauerkreis=85, kerzen=0, telefonkette=85, anrufe=0, energieberatung=85, daemmung=0,
            propaganda=10, hoffnung=50, pflegekreis=50, sicherheit=50, netz=50, waermestuben=50, daecher=50)
st21.mem['tower_blick'] = 30; st21.brother_seen.clear(); _lines = []
for _ in range(300):
    _got = st21.brother_line(st21.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Abschiedsrunde' in x for x in _lines) and any('Anrufrunde' in x for x in _lines), _lines
assert any('Dämmtag' in x for x in _lines), _lines



# Kinderbetreuung + Schuldnerberatung + Krisenraum
st22 = S.Stadtleben.__new__(S.Stadtleben); st22.g, st22.mem = G(), S._fresh()
st22.run = {str(i): S._fresh_district() for i in range(5)}
st22.reset_floor(); st22.season_event = S.SEASON_EVENT['winter']; st22.warmth = 70
dm22 = st22.mem['viertel']['0']
assert (dm22['kinderbetreuung'], dm22['betreuungsplaetze'], dm22['schuldnerberatung'], dm22['schuldenplaene'], dm22['krisenraum'], dm22['ruheplaetze']) == (50, 1, 50, 1, 50, 1)
st22.remember('festung_genommen', ruf=1); st22.remember('gerettet', ruf=1)
assert (dm22['kinderbetreuung'], dm22['betreuungsplaetze'], dm22['schuldnerberatung'], dm22['schuldenplaene'], dm22['krisenraum'], dm22['ruheplaetze']) == (69, 4, 68, 4, 68, 4), dm22
st22.remember('chaos'); st22.remember('psycho_chaos')
assert (dm22['kinderbetreuung'], dm22['betreuungsplaetze'], dm22['schuldnerberatung'], dm22['schuldenplaene'], dm22['krisenraum'], dm22['ruheplaetze']) == (43, 0, 44, 0, 42, 0), dm22
dm22.update(kinderbetreuung=85, betreuungsplaetze=4, schuldnerberatung=85, schuldenplaene=4, krisenraum=85, ruheplaetze=4,
            schulweg=15, propaganda=80, klinik=15, ruf=0)
kb, sb, kr = st22.kinderbetreuung_effect(0), st22.schuldnerberatung_effect(0), st22.krisenraum_effect(0)
assert kb['betreuungstag_bereit'] and kb['quiet_mult'] > 1 and kb['price_mult'] < 1
assert sb['befreiungstag_bereit'] and sb['propaganda_decay'] < 0 and sb['trace_mult'] < 1
assert kr['krisennacht_bereit'] and kr['drain_mult'] < 1 and kr['rast_waerme'] > 0
assert any('Kinderbetreuung Kinderlachen' in x for x in st22.news_lines())
assert any('Schuldnerberatung Forderungen gestrichen' in x for x in st22.news_lines())
assert any('Krisenraum Stilles Fenster' in x for x in st22.news_lines())
# Betreuungstag
dm22.update(kinderbetreuung=85, betreuungsplaetze=4, schulweg=15, pflegekreis=50, jugendraum=50, kueche=50, hoffnung=50)
st22.mem['tower_blick'] = 30; st22.warmth = 60
ev22 = st22._kinderbetreuung_ebene(st22.g, 0)
assert ev22['ereignis'] == 'betreuungstag' and dm22['betreuungsplaetze'] == 1, dm22
assert (dm22['schulweg'], dm22['pflegekreis'], dm22['jugendraum'], dm22['kueche'], dm22['hoffnung']) == (20, 55, 54, 53, 55), dm22
assert st22.warmth == 67 and st22.mem['tower_blick'] == 32
dm22.update(kinderbetreuung=50, betreuungsplaetze=0, schulweg=85, jugendraum=85, pflegekreis=85, kueche=85, hoffnung=50)
assert st22._kinderbetreuung_ebene(st22.g, 0)['ereignis'] == '' and dm22['kinderbetreuung'] == 58, dm22
# Befreiungstag
dm22.update(schuldnerberatung=85, schuldenplaene=4, propaganda=80, schlafsaal=50, hoffnung=50, sicherheit=50, archiv=50, rechtsberatung=50, stadt_schuld=0)
st22.mem['tower_blick'] = 30
ev22 = st22._schuldnerberatung_ebene(st22.g, 0)
assert ev22['ereignis'] == 'befreiungstag' and dm22['schuldenplaene'] == 1, dm22
assert (dm22['schlafsaal'], dm22['hoffnung'], dm22['sicherheit'], dm22['archiv'], dm22['rechtsberatung'], dm22['propaganda'], dm22['stadt_schuld']) == (55, 55, 54, 53, 53, 74, 1), dm22
assert st22.mem['tower_blick'] == 32
dm22.update(schuldnerberatung=50, schuldenplaene=0, rechtsberatung=85, archiv=85, dolmetschen=85, radio_netz=85, propaganda=10, hoffnung=50, schlafsaal=50, sicherheit=50)
assert st22._schuldnerberatung_ebene(st22.g, 0)['ereignis'] == '' and dm22['schuldnerberatung'] == 58, dm22
# Krisennacht
dm22.update(krisenraum=85, ruheplaetze=4, klinik=15, pflegekreis=50, trauerkreis=50, hoffnung=50, telefonkette=50)
st22.mem['tower_blick'] = 30; st22.warmth = 60
ev22 = st22._krisenraum_ebene(st22.g, 0)
assert ev22['ereignis'] == 'krisennacht' and dm22['ruheplaetze'] == 1, dm22
assert (dm22['klinik'], dm22['pflegekreis'], dm22['trauerkreis'], dm22['hoffnung'], dm22['telefonkette']) == (20, 54, 54, 55, 53), dm22
assert st22.warmth == 69 and st22.mem['tower_blick'] == 32
dm22.update(krisenraum=50, ruheplaetze=0, klinik=85, pflegekreis=85, trauerkreis=85, telefonkette=85, hoffnung=50)
assert st22._krisenraum_ebene(st22.g, 0)['ereignis'] == '' and dm22['krisenraum'] == 58, dm22
# Gefahr + Warnnetz
dm22.update(kinderbetreuung=85, betreuungsplaetze=4, schuldnerberatung=85, schuldenplaene=4, krisenraum=85, ruheplaetze=4,
            propaganda=90, ruf=0, schulweg=50, pflegekreis=50, jugendraum=50, kueche=50, hoffnung=50,
            schlafsaal=50, sicherheit=50, archiv=50, rechtsberatung=50, klinik=50, trauerkreis=50, telefonkette=50, dolmetschen=50, radio_netz=50)
st22.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st22.face_state(0, _f[0])['geholfen'] = 0
assert st22.kinderbetreuung_effect(0)['gefahr'] and st22.schuldnerberatung_effect(0)['gefahr'] and st22.krisenraum_effect(0)['gefahr']
assert st22._kinderbetreuung_ebene(st22.g, 0)['ereignis'] == 'betreuung_geschlossen' and dm22['kinderbetreuung'] == 71 and dm22['betreuungsplaetze'] == 2
assert st22._schuldnerberatung_ebene(st22.g, 0)['ereignis'] == 'schuldnerberatung_geschlossen' and dm22['schuldnerberatung'] == 71 and dm22['schuldenplaene'] == 2
assert st22._krisenraum_ebene(st22.g, 0)['ereignis'] == 'krisenraum_geschlossen' and dm22['krisenraum'] == 71 and dm22['ruheplaetze'] == 2
st22.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st22.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm22.update(kinderbetreuung=85, schuldnerberatung=85, krisenraum=85, ruf=3)
assert not (st22.kinderbetreuung_effect(0)['gefahr'] or st22.schuldnerberatung_effect(0)['gefahr'] or st22.krisenraum_effect(0)['gefahr'])
# Bruder-Dialog
dm22.update(kinderbetreuung=85, betreuungsplaetze=0, schuldnerberatung=85, schuldenplaene=0, krisenraum=85, ruheplaetze=0,
            propaganda=10, schulweg=50, pflegekreis=50, hoffnung=50, klinik=50)
st22.mem['tower_blick'] = 30; st22.brother_seen.clear(); _lines = []
for _ in range(320):
    _got = st22.brother_line(st22.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Betreuungstag' in x for x in _lines) and any('Befreiungstag' in x for x in _lines), _lines
assert any('Krisennacht' in x for x in _lines), _lines


# Offline-Raum / Daten-Nachlass / Prothesen-Werkstatt
dm22.update(offline_raum=85, funkstille=4, daten_nachlass=85, nachlassbriefe=4,
            prothesen_werkstatt=85, prothesenteile=4, propaganda=80, sicherheit=50,
            hoffnung=50, archiv=50, trauerkreis=50, mobilitaet=15, klinik=50, pflegekreis=50)
st22.mem['tower_blick'] = 30
of, dn, pw = st22.offline_raum_effect(0), st22.daten_nachlass_effect(0), st22.prothesen_werkstatt_effect(0)
assert of['stillenacht_bereit'] and of['trace_mult'] == 0.75 and of['ram_mult'] == 0.9, of
assert dn['loeschtag_bereit'] and dn['trace_mult'] == 0.8 and dn['propaganda_decay'] < 0, dn
assert pw['anpassungstag_bereit'] and pw['ram_mult'] == 1.15 and pw['drain_mult'] == 0.9, pw
assert any('Offline-Raum Kein Signal' in x for x in st22.news_lines())
assert any('Daten-Nachlass Namen' in x for x in st22.news_lines())
assert any('Prothesen-Werkstatt Haende' in x for x in st22.news_lines())
dm22.update(sicherheit=50, hoffnung=50, archiv=50, krisenraum=50, telefonkette=50, propaganda=80)
st22.warmth = 60
assert st22._offline_raum_ebene(st22.g, 0)['ereignis'] == 'stillenacht' and dm22['funkstille'] == 1
assert (dm22['sicherheit'], dm22['hoffnung'], dm22['archiv'], dm22['krisenraum'], dm22['propaganda']) == (55, 55, 53, 54, 74), dm22
assert st22.warmth == 66 and st22.mem['tower_blick'] == 32
dm22.update(offline_raum=50, funkstille=0, krisenraum=85, archiv=85, flurpaten=85, telefonkette=85, propaganda=10, sicherheit=50, hoffnung=50)
assert st22._offline_raum_ebene(st22.g, 0)['ereignis'] == '' and dm22['offline_raum'] == 58, dm22
dm22.update(daten_nachlass=85, nachlassbriefe=4, propaganda=80, archiv=50, trauerkreis=50,
            rechtsberatung=50, schuldnerberatung=50, hoffnung=50, stadt_schuld=0)
st22.mem['tower_blick'] = 30
assert st22._daten_nachlass_ebene(st22.g, 0)['ereignis'] == 'loeschtag' and dm22['nachlassbriefe'] == 1
assert (dm22['archiv'], dm22['trauerkreis'], dm22['rechtsberatung'], dm22['schuldnerberatung'], dm22['hoffnung'], dm22['propaganda'], dm22['stadt_schuld']) == (55, 54, 53, 53, 55, 74, 1), dm22
dm22.update(daten_nachlass=50, nachlassbriefe=0, archiv=85, trauerkreis=85, rechtsberatung=85, schuldnerberatung=85, propaganda=10, hoffnung=50)
assert st22._daten_nachlass_ebene(st22.g, 0)['ereignis'] == '' and dm22['daten_nachlass'] == 58, dm22
dm22.update(prothesen_werkstatt=85, prothesenteile=4, mobilitaet=15, klinik=50, pflegekreis=50, hoffnung=50, werkstatt=50)
st22.mem['tower_blick'] = 30; st22.warmth = 60
assert st22._prothesen_werkstatt_ebene(st22.g, 0)['ereignis'] == 'anpassungstag' and dm22['prothesenteile'] == 1
assert (dm22['mobilitaet'], dm22['klinik'], dm22['pflegekreis'], dm22['hoffnung'], dm22['werkstatt']) == (20, 54, 54, 55, 53), dm22
assert st22.warmth == 67
dm22.update(prothesen_werkstatt=50, prothesenteile=0, mobilitaet=85, klinik=85, pflegekreis=85, werkstatt=85, hoffnung=50)
assert st22._prothesen_werkstatt_ebene(st22.g, 0)['ereignis'] == '' and dm22['prothesen_werkstatt'] == 58, dm22
# Gefahr + Warnnetz
dm22.update(offline_raum=85, funkstille=4, daten_nachlass=85, nachlassbriefe=4, prothesen_werkstatt=85,
            prothesenteile=4, propaganda=90, ruf=0, sicherheit=50, hoffnung=50, archiv=50, krisenraum=50,
            telefonkette=50, trauerkreis=50, rechtsberatung=50, schuldnerberatung=50, mobilitaet=50,
            klinik=50, pflegekreis=50, werkstatt=50, flurpaten=50)
st22.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st22.face_state(0, _f[0])['geholfen'] = 0
assert st22.offline_raum_effect(0)['gefahr'] and st22.daten_nachlass_effect(0)['gefahr'] and st22.prothesen_werkstatt_effect(0)['gefahr']
assert st22._offline_raum_ebene(st22.g, 0)['ereignis'] == 'offline_raum_geschlossen' and dm22['offline_raum'] == 71 and dm22['funkstille'] == 2
assert st22._daten_nachlass_ebene(st22.g, 0)['ereignis'] == 'daten_nachlass_geraubt' and dm22['daten_nachlass'] == 71 and dm22['nachlassbriefe'] == 2
assert st22._prothesen_werkstatt_ebene(st22.g, 0)['ereignis'] == 'prothesen_werkstatt_geschlossen' and dm22['prothesen_werkstatt'] == 71 and dm22['prothesenteile'] == 2
st22.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st22.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm22.update(offline_raum=85, daten_nachlass=85, prothesen_werkstatt=85, ruf=3)
assert not (st22.offline_raum_effect(0)['gefahr'] or st22.daten_nachlass_effect(0)['gefahr'] or st22.prothesen_werkstatt_effect(0)['gefahr'])
# Bruder-Dialog
dm22.update(offline_raum=85, funkstille=0, daten_nachlass=85, nachlassbriefe=0, prothesen_werkstatt=85,
            prothesenteile=0, propaganda=10, sicherheit=50, hoffnung=50, archiv=50, mobilitaet=50, klinik=50)
st22.mem['tower_blick'] = 30; st22.brother_seen.clear(); _lines = []
for _ in range(400):
    _got = st22.brother_line(st22.g)
    if not _got: break
    _lines.append(_got[1])
assert any('stille Nacht' in x for x in _lines) and any('Löschtag' in x for x in _lines), _lines
assert any('Anpassungstag' in x for x in _lines), _lines


# Hebammen-Netz / Harm-Reduction / Entlassungs-Netz
dm22.update(hebammen_netz=85, geburtskoffer=4, harm_reduction=85, schutzpakete=4,
            entlassungs_netz=85, besuchspakete=4, klinik=15, kinderbetreuung=50,
            pflegekreis=50, krisenraum=50, hoffnung=50, schlafsaal=50,
            rechtsberatung=50, propaganda=80)
st22.mem['tower_blick'] = 30
hn, hr, en = st22.hebammen_netz_effect(0), st22.harm_reduction_effect(0), st22.entlassungs_netz_effect(0)
assert hn['geburtsnacht_bereit'] and hn['quiet_mult'] == 1.25 and hn['drain_mult'] == 0.9, hn
assert hr['schutznacht_bereit'] and hr['trace_mult'] == 0.82 and hr['rumor_mult'] == 0.8 and hr['quiet_mult'] == 1.3, hr
assert en['heimkehrtag_bereit'] and en['trace_mult'] == 0.88 and en['propaganda_decay'] == -3, en
assert any('Hebammen-Netz Warmes Fenster' in x for x in st22.news_lines())
assert any('Schutzraum Stiller Raum' in x for x in st22.news_lines())
assert any('Entlassungs-Netz Tuer steht offen' in x for x in st22.news_lines())
dm22.update(klinik=15, kinderbetreuung=50, pflegekreis=50, hoffnung=50, kueche=50)
st22.warmth = 60
assert st22._hebammen_netz_ebene(st22.g, 0)['ereignis'] == 'geburtsnacht' and dm22['geburtskoffer'] == 1
assert (dm22['klinik'], dm22['kinderbetreuung'], dm22['pflegekreis'], dm22['hoffnung'], dm22['kueche']) == (20, 55, 54, 56, 53), dm22
assert st22.warmth == 69 and st22.mem['tower_blick'] == 32
dm22.update(hebammen_netz=50, geburtskoffer=0, klinik=85, kinderbetreuung=85, pflegekreis=85, kuehlkette=85, hoffnung=50)
assert st22._hebammen_netz_ebene(st22.g, 0)['ereignis'] == '' and dm22['hebammen_netz'] == 58, dm22
dm22.update(harm_reduction=85, schutzpakete=4, krisenraum=15, klinik=50, pflegekreis=50, hoffnung=50, offline_raum=50)
st22.mem['tower_blick'] = 30; st22.warmth = 60
assert st22._harm_reduction_ebene(st22.g, 0)['ereignis'] == 'schutznacht' and dm22['schutzpakete'] == 1
assert (dm22['krisenraum'], dm22['klinik'], dm22['pflegekreis'], dm22['hoffnung'], dm22['offline_raum']) == (20, 55, 54, 55, 53), dm22
assert st22.warmth == 69
dm22.update(harm_reduction=50, schutzpakete=0, krisenraum=85, klinik=85, pflegekreis=85, offline_raum=85, hoffnung=50)
assert st22._harm_reduction_ebene(st22.g, 0)['ereignis'] == '' and dm22['harm_reduction'] == 58, dm22
dm22.update(entlassungs_netz=85, besuchspakete=4, schlafsaal=15, rechtsberatung=50, archiv=50,
            schuldnerberatung=50, hoffnung=50, propaganda=80, stadt_schuld=0)
st22.mem['tower_blick'] = 30; st22.warmth = 60
assert st22._entlassungs_netz_ebene(st22.g, 0)['ereignis'] == 'heimkehrtag' and dm22['besuchspakete'] == 1
assert (dm22['schlafsaal'], dm22['rechtsberatung'], dm22['archiv'], dm22['schuldnerberatung'], dm22['hoffnung'], dm22['propaganda'], dm22['stadt_schuld']) == (20, 54, 53, 53, 55, 74, 1), dm22
assert st22.warmth == 66
dm22.update(entlassungs_netz=50, besuchspakete=0, rechtsberatung=85, archiv=85, schuldnerberatung=85, schlafsaal=85, propaganda=10, hoffnung=50)
assert st22._entlassungs_netz_ebene(st22.g, 0)['ereignis'] == '' and dm22['entlassungs_netz'] == 58, dm22
# Gefahr + Warnnetz
dm22.update(hebammen_netz=85, geburtskoffer=4, harm_reduction=85, schutzpakete=4, entlassungs_netz=85,
            besuchspakete=4, propaganda=90, ruf=0, klinik=50, kinderbetreuung=50, pflegekreis=50,
            krisenraum=50, hoffnung=50, schlafsaal=50, rechtsberatung=50, archiv=50,
            schuldnerberatung=50, kueche=50, offline_raum=50, kuehlkette=50)
st22.mem['tower_blick'] = 90
for _f in S.RESIDENTS[0]: st22.face_state(0, _f[0])['geholfen'] = 0
assert st22.hebammen_netz_effect(0)['gefahr'] and st22.harm_reduction_effect(0)['gefahr'] and st22.entlassungs_netz_effect(0)['gefahr']
assert st22._hebammen_netz_ebene(st22.g, 0)['ereignis'] == 'hebammen_vertrieben' and dm22['hebammen_netz'] == 71 and dm22['geburtskoffer'] == 2
assert st22._harm_reduction_ebene(st22.g, 0)['ereignis'] == 'schutzraum_geraeumt' and dm22['harm_reduction'] == 71 and dm22['schutzpakete'] == 2
assert st22._entlassungs_netz_ebene(st22.g, 0)['ereignis'] == 'heimkehr_verboten' and dm22['entlassungs_netz'] == 71 and dm22['besuchspakete'] == 2
st22.face_state(0, 'Mina, Tee-Stand').update(gesehen=2, geholfen=3)
st22.face_state(0, 'Ruth, Nachtapotheke').update(gesehen=2, geholfen=3)
dm22.update(hebammen_netz=85, harm_reduction=85, entlassungs_netz=85, ruf=3)
assert not (st22.hebammen_netz_effect(0)['gefahr'] or st22.harm_reduction_effect(0)['gefahr'] or st22.entlassungs_netz_effect(0)['gefahr'])
# Bruder-Dialog
dm22.update(hebammen_netz=85, geburtskoffer=0, harm_reduction=85, schutzpakete=0, entlassungs_netz=85,
            besuchspakete=0, propaganda=10, klinik=50, hoffnung=50)
st22.mem['tower_blick'] = 30; st22.brother_seen.clear(); _lines = []
for _ in range(500):
    _got = st22.brother_line(st22.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Geburtsnacht' in x for x in _lines) and any('Schutznacht' in x for x in _lines), _lines
assert any('Heimkehrtag' in x for x in _lines), _lines


# Zeitbank / Begleit-Netz / Nachtapotheke
dm22.update(zeitbank=85, zeitguthaben=4, begleit_netz=85, begleitpaare=4,
            nachtapotheke=85, notfallbeutel=4, versorgung=15, pflegekreis=50,
            kueche=50, hoffnung=50, sicherheit=15, schulweg=50, klinik=15,
            kuehlkette=50, propaganda=50)
st22.mem['tower_blick']=30
zb,bn,na=st22.zeitbank_effect(0),st22.begleit_netz_effect(0),st22.nachtapotheke_effect(0)
assert zb['zeittag_bereit'] and zb['rumor_mult']==1.3 and zb['trace_mult']==1.08 and zb['price_mult']==0.94, zb
assert bn['begleitnacht_bereit'] and bn['patrol_t']==75.0 and bn['trace_mult']==0.85, bn
assert na['apothekennacht_bereit'] and na['quiet_mult']==1.35 and na['trace_mult']==1.06, na
assert any('Zeitbank Stunden kreisen' in x for x in st22.news_lines())
assert any('Begleit-Netz Niemand allein' in x for x in st22.news_lines())
assert any('Nachtapotheke Licht brennt' in x for x in st22.news_lines())
dm22.update(versorgung=15,pflegekreis=50,kueche=50,botennetz=50,hoffnung=50,stadt_schuld=0)
st22.warmth=60
assert st22._zeitbank_ebene(st22.g,0)['ereignis']=='zeittag' and dm22['zeitguthaben']==1
assert (dm22['versorgung'],dm22['pflegekreis'],dm22['kueche'],dm22['botennetz'],dm22['hoffnung'],dm22['stadt_schuld'])==(20,54,54,53,55,1), dm22
dm22.update(zeitbank=50,zeitguthaben=0,tauschregal=85,kueche=85,pflegekreis=85,botennetz=85,versorgung=50,hoffnung=50)
assert st22._zeitbank_ebene(st22.g,0)['ereignis']=='' and dm22['zeitbank']==58, dm22
dm22.update(begleit_netz=85,begleitpaare=4,sicherheit=15,schulweg=50,telefonkette=50,flurpaten=50,hoffnung=50)
st22.mem['tower_blick']=30; st22.warmth=60
assert st22._begleit_netz_ebene(st22.g,0)['ereignis']=='begleitnacht' and dm22['begleitpaare']==1
assert (dm22['sicherheit'],dm22['schulweg'],dm22['telefonkette'],dm22['flurpaten'],dm22['hoffnung'])==(21,54,53,53,55), dm22
dm22.update(begleit_netz=50,begleitpaare=0,flurpaten=85,telefonkette=85,schulweg=85,nachtbus=85,sicherheit=50,hoffnung=50)
assert st22._begleit_netz_ebene(st22.g,0)['ereignis']=='' and dm22['begleit_netz']==58, dm22
dm22.update(nachtapotheke=85,notfallbeutel=4,klinik=15,kuehlkette=50,hebammen_netz=50,harm_reduction=50,hoffnung=50)
st22.mem['tower_blick']=30; st22.warmth=60
assert st22._nachtapotheke_ebene(st22.g,0)['ereignis']=='apothekennacht' and dm22['notfallbeutel']==1
assert (dm22['klinik'],dm22['kuehlkette'],dm22['hebammen_netz'],dm22['harm_reduction'],dm22['hoffnung'])==(21,54,53,53,55), dm22
assert st22.warmth==68
dm22.update(nachtapotheke=50,notfallbeutel=0,klinik=85,kuehlkette=85,hebammen_netz=85,harm_reduction=85,hoffnung=50)
assert st22._nachtapotheke_ebene(st22.g,0)['ereignis']=='' and dm22['nachtapotheke']==58, dm22
dm22.update(zeitbank=85,zeitguthaben=4,begleit_netz=85,begleitpaare=4,nachtapotheke=85,notfallbeutel=4,
            propaganda=90,ruf=0,versorgung=50,pflegekreis=50,kueche=50,hoffnung=50,sicherheit=50,
            schulweg=50,klinik=50,kuehlkette=50,tauschregal=50,botennetz=50,flurpaten=50,telefonkette=50,nachtbus=50,hebammen_netz=50,harm_reduction=50)
st22.mem['tower_blick']=90
for _f in S.RESIDENTS[0]: st22.face_state(0,_f[0])['geholfen']=0
assert st22.zeitbank_effect(0)['gefahr'] and st22.begleit_netz_effect(0)['gefahr'] and st22.nachtapotheke_effect(0)['gefahr']
assert st22._zeitbank_ebene(st22.g,0)['ereignis']=='zeitbank_geschlossen' and dm22['zeitbank']==71 and dm22['zeitguthaben']==2
assert st22._begleit_netz_ebene(st22.g,0)['ereignis']=='begleitung_gejagt' and dm22['begleit_netz']==71 and dm22['begleitpaare']==2
assert st22._nachtapotheke_ebene(st22.g,0)['ereignis']=='apotheke_gepluendert' and dm22['nachtapotheke']==71 and dm22['notfallbeutel']==2
st22.face_state(0,'Mina, Tee-Stand').update(gesehen=2,geholfen=3)
st22.face_state(0,'Ruth, Nachtapotheke').update(gesehen=2,geholfen=3)
dm22.update(zeitbank=85,begleit_netz=85,nachtapotheke=85,ruf=3)
assert not (st22.zeitbank_effect(0)['gefahr'] or st22.begleit_netz_effect(0)['gefahr'] or st22.nachtapotheke_effect(0)['gefahr'])
dm22.update(zeitbank=85,zeitguthaben=0,begleit_netz=85,begleitpaare=0,nachtapotheke=85,notfallbeutel=0,
            propaganda=10,hoffnung=50,versorgung=50,sicherheit=50,klinik=50)
st22.mem['tower_blick']=30; st22.brother_seen.clear(); _lines=[]
for _ in range(600):
    _got=st22.brother_line(st22.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Zeittag' in x for x in _lines) and any('Begleitnacht' in x for x in _lines), _lines
assert any('Apothekennacht' in x for x in _lines), _lines

# Schattenraeume / Stille Alarme / Hygiene-Depot
dm22.update(schattenraeume=85,schattenplaetze=4,stille_alarme=85,lichtsignale=4,
            hygiene_depot=85,wuerdepakete=4,wasser=15,energieberatung=50,klinik=50,
            hoffnung=50,sicherheit=15,flurpaten=50,dolmetschen=50,waschkueche=15,schulweg=50,propaganda=50)
st22.mem['tower_blick']=30
sr,sa,hd=st22.schattenraeume_effect(0),st22.stille_alarme_effect(0),st22.hygiene_depot_effect(0)
assert sr['schattennacht_bereit'] and sr['drain_mult']==0.82 and sr['quiet_mult']==1.25, sr
assert sa['lichtnacht_bereit'] and sa['trace_mult']==0.8 and sa['patrol_t']==78.0, sa
assert hd['wuerdenacht_bereit'] and hd['quiet_mult']==1.3 and hd['price_mult']==0.95, hd
assert any('Schattenräume Kühle Räume offen' in x for x in st22.news_lines())
assert any('Stille Alarme Licht warnt alle' in x for x in st22.news_lines())
assert any('Hygiene-Depot Würde ohne Scham' in x for x in st22.news_lines())
dm22.update(wasser=15,klinik=50,energieberatung=50,garten=50,hoffnung=50); st22.warmth=60
assert st22._schattenraeume_ebene(st22.g,0)['ereignis']=='schattennacht' and dm22['schattenplaetze']==1
assert (dm22['wasser'],dm22['klinik'],dm22['energieberatung'],dm22['garten'],dm22['hoffnung'])==(19,55,54,53,55), dm22
dm22.update(schattenraeume=50,schattenplaetze=0,wasser=85,energieberatung=85,daecher=85,garten=85,hoffnung=50)
assert st22._schattenraeume_ebene(st22.g,0)['ereignis']=='' and dm22['schattenraeume']==58, dm22
dm22.update(stille_alarme=85,lichtsignale=4,sicherheit=15,flurpaten=50,dolmetschen=50,begleit_netz=50,hoffnung=50); st22.warmth=60
assert st22._stille_alarme_ebene(st22.g,0)['ereignis']=='lichtnacht' and dm22['lichtsignale']==1
assert (dm22['sicherheit'],dm22['flurpaten'],dm22['dolmetschen'],dm22['begleit_netz'],dm22['hoffnung'])==(21,54,54,53,55), dm22
dm22.update(stille_alarme=50,lichtsignale=0,flurpaten=85,dolmetschen=85,telefonkette=85,begleit_netz=85,sicherheit=50,hoffnung=50)
assert st22._stille_alarme_ebene(st22.g,0)['ereignis']=='' and dm22['stille_alarme']==58, dm22
dm22.update(hygiene_depot=85,wuerdepakete=4,waschkueche=15,klinik=50,schulweg=50,kinderbetreuung=50,hoffnung=50); st22.warmth=60
assert st22._hygiene_depot_ebene(st22.g,0)['ereignis']=='wuerdenacht' and dm22['wuerdepakete']==1
assert (dm22['waschkueche'],dm22['klinik'],dm22['schulweg'],dm22['kinderbetreuung'],dm22['hoffnung'])==(20,54,54,53,56), dm22
assert st22.warmth==68
dm22.update(hygiene_depot=50,wuerdepakete=0,waschkueche=85,klinik=85,nachtapotheke=85,kinderbetreuung=85,hoffnung=50)
assert st22._hygiene_depot_ebene(st22.g,0)['ereignis']=='' and dm22['hygiene_depot']==58, dm22
dm22.update(schattenraeume=85,schattenplaetze=4,stille_alarme=85,lichtsignale=4,hygiene_depot=85,wuerdepakete=4,
            propaganda=90,ruf=0,wasser=50,energieberatung=50,klinik=50,hoffnung=50,sicherheit=50,flurpaten=50,dolmetschen=50,waschkueche=50,schulweg=50,daecher=50,garten=50,telefonkette=50,begleit_netz=50,nachtapotheke=50,kinderbetreuung=50)
st22.mem['tower_blick']=90
for _f in S.RESIDENTS[0]: st22.face_state(0,_f[0])['geholfen']=0
assert st22.schattenraeume_effect(0)['gefahr'] and st22.stille_alarme_effect(0)['gefahr'] and st22.hygiene_depot_effect(0)['gefahr']
assert st22._schattenraeume_ebene(st22.g,0)['ereignis']=='schatten_geschlossen' and dm22['schattenraeume']==71 and dm22['schattenplaetze']==2
assert st22._stille_alarme_ebene(st22.g,0)['ereignis']=='signale_abgerissen' and dm22['stille_alarme']==71 and dm22['lichtsignale']==2
assert st22._hygiene_depot_ebene(st22.g,0)['ereignis']=='depot_beschlagnahmt' and dm22['hygiene_depot']==71 and dm22['wuerdepakete']==2
st22.face_state(0,'Mina, Tee-Stand').update(gesehen=2,geholfen=3)
st22.face_state(0,'Ruth, Nachtapotheke').update(gesehen=2,geholfen=3)
dm22.update(schattenraeume=85,stille_alarme=85,hygiene_depot=85,ruf=3)
assert not (st22.schattenraeume_effect(0)['gefahr'] or st22.stille_alarme_effect(0)['gefahr'] or st22.hygiene_depot_effect(0)['gefahr'])
dm22.update(schattenraeume=85,schattenplaetze=0,stille_alarme=85,lichtsignale=0,hygiene_depot=85,wuerdepakete=0,
            propaganda=10,hoffnung=50,wasser=50,sicherheit=50,klinik=50)
st22.mem['tower_blick']=30; st22.brother_seen.clear(); _lines=[]
for _ in range(700):
    _got=st22.brother_line(st22.g)
    if not _got: break
    _lines.append(_got[1])
assert any('Schattennacht' in x for x in _lines) and any('Lichtnacht' in x for x in _lines), _lines
assert any('Würdenacht' in x for x in _lines), _lines


# Soft-Cap-Aggregation: 57 Systeme duerfen Heilung/RAM/Kaelte nicht sprengen.
assert abs(S.soft_mult([1.25], 2.0) - 1.25) < 0.02          # Einzelwirkung fast gleich
assert abs(S.soft_mult([1.0]*57, 2.0) - 1.0) < 1e-9          # neutral bleibt neutral
assert 1.9 < S.soft_mult([1.3]*57, 2.0) <= 2.0               # extrem gut saettigt an Grenze
assert 0.5 <= S.soft_mult([0.8]*57, 2.0) < 0.53              # extrem schlecht ebenso
assert abs(S.soft_mult([1.25, 0.8], 2.0) - 1.0) < 1e-9       # Gegenwirkungen heben sich auf
assert S.soft_mult([1.1]*5, 2.0) < S.soft_mult([1.1]*20, 2.0)  # mehr Hilfe wirkt weiter, nur weicher
assert S.soft_mult([0, -3, None, 'x'], 2.0) == 1.0           # kaputte Werte ignoriert, kein Absturz
assert abs(S.soft_sum([6.0], 34.0) - 6.0) < 0.2
assert 33.0 < S.soft_sum([6.0]*57, 34.0) <= 34.0
assert -34.0 <= S.soft_sum([-6.0]*57, 34.0) < -33.0
assert abs(S.soft_sum([6.0, -6.0], 34.0)) < 1e-9


# Netzlaeufer-Quickhacks: genau ein Ziel nach Blickrichtung, keine Flaechen-Automatik.
import game as GM
import events as EV
import actors as AC
assert [q[1] for q in D.QUICKHACKS] == ['Übernahme', 'Kurzschluss', 'Überhitzung', 'Systemreset']
_qp = AC.Player(None, 0, {'dev': 0, 'brother': 'big', 'cls': 'hacker'})
assert (_qp.ram, _qp.quickhack_i, _qp.hack_mode_i) == (10.0, 0, 0)
class QHP:
    cls = 'hacker'; name = 'Lemar'
    def __init__(self, mode=0, ram=10.0):
        self.x = self.y = 0.0; self.ang = 0.0; self.quickhack_i = mode; self.hack_mode_i = 0
        self.ram = ram; self.acd = 7.0
class QHProp:
    def __init__(self, kind, x, y=0.0, tag=None):
        self.kind, self.x, self.y, self.tag = kind, x, y, tag
        self.dead = self.used = self.ally = False; self.disabled = 0.0; self.base = y + 16; self.ally_t = 0.0
class QHNPC:
    def __init__(self, kind='guard', body='armor', x=180.0, faction='corp', boss=False):
        self.kind, self.body, self.x, self.y, self.faction, self.boss = kind, body, x, 0.0, faction, boss
        self.dead = self.alerted = self.provoked = False; self.stun = self.burn = self.atk_cd = self.search_t = 0.0
        self.target = object(); self.state = 'combat'; self.tag = None; self.name = 'Wache'; self.st = {'name': 'Wache'}
        self.follow = None; self.ally_life = 0.0; self.burn_src = None
class QHWorld:
    blocked = False
    def tile(self, tx, ty): return 0
    def los(self, *a): return not self.blocked
    def set_tile(self, *a): pass
def qh_game(props=(), npcs=(), missions=()):
    g = GM.Game.__new__(GM.Game)
    g.world, g.props, g.active, g.missions = QHWorld(), list(props), list(npcs), list(missions)
    g.events = type('E', (), {'trace': 0.0})(); g.beams = []; g.floor = 3; g.calls = []
    g.sfx = lambda *a: None; g.ring = lambda *a: None; g.puff = lambda *a, **k: None
    g.float_text = lambda x, y, text, *a: g.calls.append(('float', text))
    g.noise = lambda *a: g.calls.append(('noise', a[2]))
    g.alarm_on = lambda x, y, msg=None: g.calls.append(('alarm', msg))
    g.drop_credits = lambda x, y, n: g.calls.append(('credits', n))
    g.add_pickup = lambda kind, x, y, **k: g.calls.append(('pickup', kind))
    g.open_safe = lambda pr, pl: (setattr(pr, 'used', True), g.calls.append(('safe', pr.kind)))
    g.hurt = lambda n, dmg, dtype, src, cause=None: g.calls.append(('hurt', n.kind, dmg, dtype, cause))
    g.hurt_prop = lambda pr, dmg, src=None, cause=None: g.calls.append(('hurt_prop', pr.kind, dmg, cause))
    g.complete = lambda m, approach=None: (m.update(done=True, approach=approach), g.calls.append(('complete', m['tag'])))
    return g
# Kamera steht vor Generator, Automat hinter dem Spieler: nur Kamera, RAM/Trace exakt.
_cam, _gen, _vend = QHProp('camera', 120), QHProp('generator', 260, tag='gen'), QHProp('vending', -100)
_g = qh_game([_cam, _gen, _vend], missions=[{'tag': 'gen', 'done': False}]); _pl = QHP(mode=2)
assert _g.quickhack(_pl) and _pl.ram == 8.0 and ('hurt_prop', 'camera', 12, 'hack') in _g.calls
assert not any(c[:2] == ('hurt_prop', 'generator') for c in _g.calls) and not _vend.used
assert abs(_g.events.trace - 2 * 1.2 * 1.35) < 1e-9
# Generator allein: Ueberhitzung ist ein echter Missionsweg, kostet 4 RAM.
_g = qh_game([QHProp('generator', 220, tag='gen')], missions=[{'tag': 'gen', 'done': False}]); _pl = QHP(mode=2)
assert _g.quickhack(_pl) and _pl.ram == 6.0 and ('hurt_prop', 'generator', 95, 'hack') in _g.calls
# Mensch vor Roboter: Systemreset trifft nur den Menschen, kein Auto-Uebernehmen dahinter.
_human, _robot = QHNPC(x=170), QHNPC(kind='drone', body='robot', x=300)
_g = qh_game(npcs=[_human, _robot]); _pl = QHP(mode=3)
assert _g.quickhack(_pl) and _pl.ram == 5.0 and _human.stun == 5.0  # Panzerung 4 + Systemreset 1 and _robot.faction == 'corp' and _robot.ally_life == 0.0
# Mainframe: Uebernahme schliesst Mission ab, Kurzschluss stoert nur Sicherheit.
_mf, _cam = QHProp('mainframe', 220, tag='mf'), QHProp('camera', 300)
_g = qh_game([_mf, _cam], missions=[{'tag': 'mf', 'done': False}]); _pl = QHP(mode=1)
assert _g.quickhack(_pl) and not _g.missions[0]['done'] and _cam.disabled == 30 and not _mf.used
_g = qh_game([_mf], missions=[{'tag': 'mf', 'done': False}]); _pl = QHP(mode=0)
assert _g.quickhack(_pl) and _g.missions[0]['done'] and _mf.used and _pl.ram == 4.0
# Zu wenig RAM / keine Sichtlinie: nichts verbraucht, kein Ersatz-Ziel, keine Abklingzeit.
_safe = QHProp('safe', 180, tag='safe'); _g = qh_game([_safe]); _pl = QHP(mode=3, ram=2.0); _pl.acd = 0.0
assert not _g.quickhack(_pl) and _pl.ram == 2.0 and not _safe.used and _pl.acd == 0.0
assert any('braucht 3 RAM' in c[1] for c in _g.calls if c[0] == 'float')
_g = qh_game([QHProp('generator', 220)]); _g.world.blocked = True; _pl = QHP(mode=2)
assert not _g.quickhack(_pl) and _pl.ram == 10.0 and not _g.calls or all(c[0] == 'float' for c in _g.calls)
# X-Kontext: abseits Terminal Quickhack, am Terminal Terminal-Modus, Indizes getrennt.
_ev = EV.Events.__new__(EV.Events); _ev.stars = 0; _ev.fortresses = []
_ev.g = type('G', (), {'props': [], 'players': [], 'toast': lambda self, *a: None})()
_pl = QHP(mode=0); _ev.cycle_hack_mode(_pl)
assert (_pl.quickhack_i, _pl.hack_mode_i) == (1, 0)
_ev.g.props = [QHProp('terminal', 40)]; _ev.cycle_hack_mode(_pl)
assert (_pl.quickhack_i, _pl.hack_mode_i) == (1, 1)


# Maus echt: Menue-Hover/Klick, Cursor je Zustand, Rad-Richtung, Kamera-Schwenk.
import inputs as IN
assert IN.cursor_visible('title') and IN.cursor_visible('rest') and IN.cursor_visible('play', paused=True)
assert not IN.cursor_visible('play')
assert IN.wheel_item_dir(-1) == 1 and IN.wheel_item_dir(1) == -1 and IN.wheel_item_dir(-9) == 3 and IN.wheel_item_dir(0) == 0
assert AC.cycle_item(['a', 'b', 'c'], 'a', 1) == 'b'
assert AC.cycle_item(['a', 'b', 'c'], 'a', -1) == 'c'
assert AC.cycle_item(['a', 'b', 'c'], 'a', 2) == 'c'
assert AC.cycle_item(['a', 'b'], None, -1) == 'b' and AC.cycle_item([], 'a', 1) == 'a'
assert IN.clamp_pan([0, 0], 9999, -9999, 300, 200) == [300, -200]
assert IN.clamp_pan([100, 50], 20, -10, 300, 200) == [120, 40]
_mgr = IN.InputManager.__new__(IN.InputManager)
_kb = IN.PlayerInput(); _kb.mouse = (640, 300); _kb.fire_p = True; _kb.item_dir = -1
_mgr.state = {'kb': _kb, 'kb2': IN.PlayerInput()}
_menu = _mgr.menu()
assert _menu.mouse == (640, 300) and _menu.fire_p and _menu.item_dir == -1   # vorher: Maus im Menue tot
assert any('Mittlere Maustaste' in a for a, _b in IN.CONTROLS_HELP['kb'])
# Schwenk in compute_views: Ziel begrenzt, Kamera folgt, Loslassen kehrt zurueck.
class _PanMgr:
    def __init__(self): self.inp = IN.PlayerInput(); self.inp.mouse = (900, 360)
    def get(self, dev): return self.inp
    def rumble(self, *a): pass
_pg = GM.Game.__new__(GM.Game)
_pl = AC.Player(None, 0, {'dev': 'kb', 'brother': 'big', 'cls': 'tank'})
_pl.x, _pl.y, _pl.ang, _pl.vx, _pl.vy, _pl.sx, _pl.sy = 2000.0, 1500.0, 0.0, 0.0, 0.0, 640.0, 360.0
_pg.players = [_pl]; _pg.mgr = _PanMgr(); _pg.zoom = 1.0; _pg.total_time = 0.0; _pg.time = 10.0
_pg.floor = 2; _pg.update_hooks = []; _pg.split = False; _pg.views = []; _pg.cams = [[0, 0], [0, 0]]
_pg.world = type('W', (), {'pw': 4000, 'ph': 3000})(); _pg.boss = None; _pg.horror_zoom = 0
_pg.toast = lambda *a: None
_pg.compute_views(); _base_cam = list(_pg.cam)
_pg.mgr.inp.cam_pan = True; _pg.mgr.inp.cam_dx, _pg.mgr.inp.cam_dy = 140.0, 0.0
for _i in range(30):
    _pg.total_time += 1 / 60; _pg.compute_views()
assert _pg.cam_pan[0] > 200 and _pg.cam[0] > _base_cam[0] + 150, (_pg.cam_pan, _pg.cam, _base_cam)
for _i in range(60):   # weiter ziehen: Grenze statt endlos weg
    _pg.total_time += 1 / 60; _pg.compute_views()
assert _pg.cam_pan[0] <= 1280 * 0.38 + 1, _pg.cam_pan
_pg.mgr.inp.cam_pan = False; _pg.mgr.inp.cam_dx = 0.0
for _i in range(120):
    _pg.total_time += 1 / 60; _pg.compute_views()
assert abs(_pg.cam_pan[0]) < 2 and abs(_pg.cam[0] - _base_cam[0]) < 3, (_pg.cam_pan, _pg.cam, _base_cam)


# Weniger Masse, staerkere Einzelgegner (Lian: deutlich weniger Spawn)
import actors as _AC
_HOST = {'thug','gunner','cop','guard','heavy','ninja','drone','elfbot','swat','maxtac','terminator'}
for _fl, _cap in ((1, 13), (5, 16), (8, 16), (10, 17)):
    _hs = []
    for _seed in (1, 7, 42, 99, 123, 5, 17, 23):
        _lv = levelgen.generate(_fl, _seed)
        _hs.append(sum(n['kind'] in _HOST for n in _lv['npcs']))
    assert sum(_hs) / len(_hs) <= _cap, (_fl, _hs)
assert D.CALM['hp_base'] >= 1.85 and D.CALM['dmg_base'] >= 1.55
class _GG:
    floor, n_players, players = 5, 2, []
for _kind, _role in (('heavy', 'anker'), ('ninja', 'flanker'), ('thug', 'jaeger'), ('drone', 'flanker')):
    _n = _AC.NPC(_GG(), {'kind': _kind, 'x': 10, 'y': 10})
    assert _n.role == _role, (_kind, _n.role)
# Deckung: nur Punkte ohne Sichtlinie zum Ziel zaehlen
_n = _AC.NPC(_GG(), {'kind': 'guard', 'x': 0, 'y': 0}); _n.x = _n.y = 0.0
class _W:
    def box_free(self, x, y, r, flying=False): return True
    def los(self, x0, y0, x1, y1): return x0 >= -50     # westlich steht eine Wand
class _T: x, y = 500.0, 0.0
_goal = _n.find_cover(type('G', (), {'world': _W()})(), _T())
assert _goal is not None and _goal[0] < -50, _goal
class _W2:
    def box_free(self, x, y, r, flying=False): return True
    def los(self, x0, y0, x1, y1): return True          # offene Flaeche: keine falsche Deckung
assert _n.find_cover(type('G', (), {'world': _W2()})(), _T()) is None


# Missions-Wege ehrlich: echte Schadensanteile am Ziel statt globaler
# 3-s-Timer. Vorher konnte ein Hack/Nahkampf/eine Explosion an einem
# ANDEREN Ziel einen spaeteren Schusskill als hack/leise/gewalt
# bezahlen; ein von Feinden/Welt erledigtes Ziel gab Gratis-leise.
import game as _GM2
def _stub_game():
    g = _GM2.Game.__new__(_GM2.Game)
    g.time = 100.0; g.alarm = 0.0; g.credits = 0; g.total_credits = 0
    g.approach_counts = {}; g.last_approach = ''
    g.missions = []; g.players = []; g.events = type('E', (), {'trace': 50.0})()
    g.sfx = lambda *a, **k: None; g.toast = lambda *a, **k: None
    g.update_objectives = lambda: None; g.all_done = lambda: None
    g.world = type('W', (), {'free_spot_near': staticmethod(lambda x, y, r=8: (x, y))})()
    g.pickups = []
    g.add_pickup = lambda kind, x, y, *a, **k: g.pickups.append(kind)
    return g
class _Src:
    def __init__(self, is_player=False, faction='corp', ally=False):
        self.is_player, self.faction, self.ally = is_player, faction, ally
class _Tgt:
    def __init__(self, tag='ziel', dead=True, kind='guard'):
        self.tag, self.dead, self.kind = tag, dead, kind
        self.boss_outcome = None
_pl_src, _ally_src, _enemy_src = _Src(True, 'player'), _Src(False, 'ally'), _Src()
assert _GM2.weapon_approach('snowgun') == 'leise'
assert _GM2.weapon_approach('pistol') == 'laut'
assert _GM2.weapon_approach('katana') == 'leise'
assert _GM2.weapon_approach('chainsaw') == 'laut'
assert _GM2.weapon_approach('hammer') == 'gewalt'
assert _GM2.weapon_approach('rocket') == 'gewalt'
assert _GM2.damage_approach(_enemy_src, 'explosive', cause='gewalt') is None
assert _GM2.damage_approach(None, 'explosive', cause='gewalt') is None
assert _GM2.damage_approach(_pl_src, 'shock', cause='none') is None
assert _GM2.damage_approach(_ally_src, 'kinetic') == 'laut'
# Kein Beitrag der Brueder: ehrlich laut/Basis, nie Gratis-hack/leise.
for _type, _approach, _credits in (('kill', 'laut', 25), ('destroy', 'laut', 25),
                                   ('rescue', 'sozial', 35)):
    _g = _stub_game(); _m = {'title': 'T', 'type': _type, 'done': False}
    _g.missions = [_m]; _g.complete(_m, targets=[_Tgt()])
    assert _m['approach'] == _approach and _g.credits == _credits, (_m, _g.credits)
# Groesster echter Anteil gewinnt; Overkill wird vom Aufrufer gedeckelt.
_t = _Tgt(); _GM2.record_mission_damage(_t, 'leise', 30)
_GM2.record_mission_damage(_t, 'laut', 70)
_g = _stub_game(); _m = {'title': 'T', 'type': 'kill', 'done': False}; _g.missions = [_m]
_g.complete(_m, targets=[_t])
assert _m['approach'] == 'laut' and _g.credits == 25
_g.complete(_m, targets=[_t]); assert _g.credits == 25   # doppelt zaehlt nie
# Mehrere Ziele aggregieren; Gleichstand entscheidet der letzte Treffer.
_a, _b = _Tgt(), _Tgt()
_GM2.record_mission_damage(_a, 'hack', 40); _GM2.record_mission_damage(_b, 'leise', 40)
assert _GM2.mission_approach({'type': 'kill'}, [_a, _b]) == 'leise'
_GM2.record_mission_damage(_a, 'hack', 1)
assert _GM2.mission_approach({'type': 'kill'}, [_a, _b]) == 'hack'
# check_missions uebergibt die echten Ziele (Kill und Destroy).
_g = _stub_game(); _t = _Tgt('ziel'); _GM2.record_mission_damage(_t, 'hack', 50)
_m = {'title': 'T', 'type': 'kill', 'tag': 'ziel', 'done': False}
_g.missions = [_m]; _g.npcs = [_t]; _g.props = []; _g.check_missions()
assert _m['approach'] == 'hack' and _g.credits == 40 and _g.events.trace == 40.0
_g = _stub_game(); _t = _Tgt('gen', kind='generator')
_GM2.record_mission_damage(_t, 'gewalt', 130)
_m = {'title': 'T', 'type': 'destroy', 'tag': 'gen', 'done': False}
_g.missions = [_m]; _g.npcs = []; _g.props = [_t]; _g.check_missions()
assert _m['approach'] == 'gewalt' and _g.credits == 30 and _g.alarm >= 6.0

# Boss-Wege zaehlen: Deal/Vertreiben loesen den Auftrag, obwohl der Boss lebt.
# Vorher zaehlte nur der Tod; boss_update machte ihn wegen hp<maxhp sogar
# sofort wieder aggro. Kein Nach-Toeten, kein Doppel-Farmen danach.
class _BossStub:
    def __init__(self, tag='boss1'):
        self.tag = tag; self.kind = 'krampus'; self.name = 'KRAMPUS.EXE'
        self.x = self.y = 480.0; self.hp = 200.0; self.maxhp = 400.0
        self.dead = False; self.boss = True; self.boss_outcome = None
        self.aggro = True; self.alerted = True; self.provoked = True
        self.target = object(); self.target_mark = True; self.state = 'combat'
        self.flee_t = 0.0; self.faction = 'corp'; self.body = 'armor'
        self.is_player = False; self.r = 30.0; self.st = {'flee': False}
for _outcome, _reward, _alarm, _detail in (
        ('deal', 35, 4.0, 'Boss lebt · Deal geschlossen'),
        ('vertrieben', 30, 4.0, 'Boss lebt · vertrieben')):
    _g = _stub_game(); _g.alarm = 10.0 if _outcome == 'deal' else 0.0
    _m = {'title': 'KRAMPUS.EXE', 'type': 'boss', 'tag': 'boss1', 'done': False}
    _b = _BossStub(); _g.missions = [_m]; _g.npcs = [_b]; _g.active = [_b]
    _opened = []; _g.all_done = lambda: _opened.append(True)
    assert _g.resolve_boss(_b, _outcome)
    assert _m['done'] and _m['approach'] == _outcome and _m['reward'] == _reward, _m
    assert _g.credits == _reward and _g.alarm == _alarm and _opened == [True]
    assert not _b.dead and _b.boss_outcome == _outcome and not _b.aggro
    assert not _b.target_mark and _b.target is None
    assert not _g.resolve_boss(_b, _outcome) and _g.credits == _reward  # nie doppelt
    assert _g.hurt(_b, 999, 'bullet', None) == 0 and _b.hp == 200.0      # kein Farm-Ziel
    _bullet = type('B', (), {'owner': None, 'faction': 'player'})()
    assert not _g.bullet_hits(_bullet, _b)
    _owner = type('O', (), {'is_player': True, 'faction': 'player'})()
    assert _b not in _g.targets_for(_owner)
    _b.aggro = True  # selbst ein alter Aggro-Flag darf keine Bossleiste zeigen
    assert _GM2.boss_hud(type('G', (), {'boss': _b, 'active': [_b], 'time': 0.0})()) is None
    _mh = _GM2.mission_hud(type('G', (), {
        'missions': [_m], 'npcs': [_b], 'props': [],
        'players': [type('P', (), {'x': 0.0, 'y': 0.0, 'downed': False})()],
        'exit': (960.0, 0.0), 'exit_open': True, 'exit_t': 0.0})())
    assert _mh['missions'][0]['detail'] == _detail, _mh
    assert _mh['missions'][0]['reward_text'] == '+%d Cr · %s' % (_reward, _outcome)
    assert _mh['missions'][0]['dist_m'] is None
# Fallback: gesetztes Ausgangs-Flag allein schliesst den Auftrag (kein Softlock).
_g = _stub_game(); _m = {'title': 'B', 'type': 'boss', 'tag': 'boss1', 'done': False}
_b = _BossStub(); _b.boss_outcome = 'vertrieben'; _g.missions = [_m]; _g.npcs = [_b]
_g.check_missions(); assert _m['done'] and _m['approach'] == 'vertrieben' and _g.credits == 30
# Echtes Boss-Verhalten danach: Deal bleibt friedlich, Vertreiben laeuft weg.
import actors as _ACT2
for _outcome in ('deal', 'vertrieben'):
    _n = _ACT2.NPC.__new__(_ACT2.NPC)
    _n.boss_outcome = _outcome; _n.aggro = True; _n.target = object(); _n.windup = 1.0
    _n.x = _n.y = 100.0; _n.r = 30.0; _n.spd = 100.0; _n.flying = False; _n.moving = False
    _pl = type('P', (), {'x': 0.0, 'y': 100.0, 'downed': False})()
    _wg = type('G', (), {'players': [_pl],
                         'world': type('W', (), {'move': staticmethod(
                             lambda x, y, dx, dy, r, flying=False: (x + dx, y + dy, False, False))})()})()
    _n.boss_update(_wg, 1.0)
    assert not _n.aggro and _n.target is None and _n.windup == 0.0
    assert (_n.x > 100.0) == (_outcome == 'vertrieben') and _n.moving == (_outcome == 'vertrieben')
assert 'resolve_boss(b, \'deal\')' in open('direktor.py', encoding='utf-8').read()
assert 'resolve_boss(b, \'vertrieben\')' in open('direktor.py', encoding='utf-8').read()
assert '55%' in levelgen.MISSION_WAYS['boss'][1] and '18%' in levelgen.MISSION_WAYS['boss'][2]
assert "'deal':'Der Boss lebt" in open('stadtleben.py', encoding='utf-8').read()


# Generatoren ehrlich: EMP war als Destroy-Weg versprochen, liess den
# Generator aber voellig unberuehrt; Strom-Umleitung liess sich endlos
# farmen und "aus" war in HUD/Welt unsichtbar.
assert '65 Schaden + 20 s aus' in levelgen.MISSION_WAYS['destroy'][1]
assert 'Generator 65 Schaden + 20 s aus' in D.ITEMS['emp']['desc']
_gen = QHProp('generator', 220, tag='gen'); _gen.hp = 130.0; _gen.hack_looted = False
_g = qh_game([_gen], missions=[{'tag': 'gen', 'done': False}]); _pl = QHP(mode=0)
assert GM.quickhack_effect('generator', _gen, 0, 3)[0] == \
    '60 s aus + 32 Cr umgeleitet (nur einmal)'
assert GM.quickhack_effect('generator', _gen, 1, 3)[0] == \
    '65 Schaden · Hülle 130→65'
_gen.hp = 40.0
assert GM.quickhack_effect('generator', _gen, 2, 3)[0] == \
    '95 Schaden · Generator zerstört'
_gen.hp = 130.0
assert _g.quickhack(_pl) and _gen.disabled == 60.0 and _gen.hack_looted
assert [c for c in _g.calls if c[0] == 'credits'] == [('credits', 32)]
_gen.disabled = 5.0; _pl.ram = 10.0
assert GM.quickhack_effect('generator', _gen, 0, 3)[0] == \
    '60 s aus · Strom schon umgeleitet (0 Cr)'
assert _g.quickhack(_pl) and _gen.disabled == 60.0
assert [c for c in _g.calls if c[0] == 'credits'] == [('credits', 32)]
assert any('0 Cr' in c[1] for c in _g.calls if c[0] == 'float')
# EMP echt gegen Prop + Auftrag: erster Treffer beschaedigt/aus, zweiter loest.
_g = _stub_game(); _m = {'title': 'Generatoren', 'type': 'destroy',
                         'tag': 'gen', 'done': False}
_gen = _GM2.Prop({'kind': 'generator', 'x': 2, 'y': 2, 'tag': 'gen'})
_gen.cells = [(2, 2)]
_cam = _GM2.Prop({'kind': 'camera', 'x': 2, 'y': 3}); _cam.disabled = 60.0
_g.missions = [_m]; _g.npcs = []; _g.props = [_gen, _cam]; _g.active = []
_g.prop_at = {(2, 2): _gen}; _g.lights_static = []
_g.world = type('W', (), {'remove_prop_block': lambda self, p: None,
                          'free_spot_near': staticmethod(lambda x, y, r=8: (x, y))})()
_g.sfx = lambda *a, **k: None; _g.ring = lambda *a, **k: None
_g.light_flash = lambda *a, **k: None; _g.puff = lambda *a, **k: None
_g.explode = lambda *a, **k: None; _g.unlock_doors = lambda *a: 0
_g.float_text = lambda *a, **k: None; _g.hurt = lambda *a, **k: None
_src = type('P', (), {'is_player': True})()
_hit = _g.emp(_gen.x, _gen.y, _src)
assert _hit['generators'] == 1 and _hit['destroyed'] == 0, _hit
assert _gen.hp == 65.0 and _gen.disabled == 20.0 and not _m['done']
assert _cam.disabled == 60.0       # laengere Auszeit wird nie verkuerzt
_hit = _g.emp(_gen.x, _gen.y, _src)
assert _hit['destroyed'] == 1 and _gen.dead and _m['done'], _hit
assert _m['approach'] == 'hack' and _g.credits == 40 and _g.events.trace == 40.0
# HUD nennt die voruebergehende Auszeit, Welt zeichnet X + AUS-Sekunden.
_mh = _GM2.mission_hud(type('G', (), {
    'missions': [{'type': 'destroy', 'tag': 'gen', 'title': 'Generatoren',
                  'desc': '', 'done': False}],
    'npcs': [], 'props': [type('P', (), {
        'tag': 'gen', 'kind': 'generator', 'x': 480.0, 'y': 0.0,
        'hp': 65.0, 'dead': False, 'used': False, 'disabled': 19.2})()],
    'players': [type('P', (), {'x': 0.0, 'y': 0.0, 'downed': False})()],
    'exit': (960.0, 0.0), 'exit_open': False, 'exit_t': 0.0})())
assert _mh['missions'][0]['detail'] == \
    'Generatoren 1/1 · Hülle 50% · aus 20s', _mh
_gen = _GM2.Prop({'kind': 'generator', 'x': 5, 'y': 5, 'tag': 'gen'})
_gen.disabled = 20.0
_g = _GM2.Game.__new__(_GM2.Game); _g.time = 0.0; _g.exit_open = True
_g.power_on = True
_view = type('V', (), {'camx': 0.0, 'camy': 0.0,
                       'frame': pygame.Surface((640, 480), pygame.SRCALPHA),
                       'glow': pygame.Surface((640, 480), pygame.SRCALPHA)})()
_g.draw_prop(_view, _gen)
_gx, _gy = int(_gen.x), int(_gen.base - _gen.h - 8)
assert any(_view.frame.get_at((x, y))[2] > 200 and
           _view.frame.get_at((x, y))[0] > 100
           for x in range(_gx - 12, _gx + 13)
           for y in range(_gy - 12, _gy + 13)), 'AUS-X fehlt'


# Exakte Hitboxen: Kreis statt Quadrat, Prop-Fussabdruck statt Kachel,
# Kugeln als Strecke statt Punktprobe.
import const as _C
import world as _W
_tiles = [[_C.T_STREET] * 12 for _ in range(8)]
_tiles[3][6] = _C.T_WALL
_tiles[4][8] = _C.T_WALL
_world = _W.World({'w': 12, 'h': 8, 'tiles': _tiles, 'rooms': []})
# Ecke: Das alte Quadrat ueberlappt die Wandkachel, der Kreis nicht.
assert _world.box_free(280, 136, 10)
assert not _world.box_free(282, 138, 10)
# Sichtlinie darf eine Ecke streifen, aber nicht durch die Wand gehen.
assert _world.los(240, 144, 336, 240)
assert not _world.los(240, 138, 336, 234)
_hx, _hy, _tx, _ty = _world.raycast(240, 216, 0, 300)
assert (_tx, _ty) == (8, 4) and abs(_hx - 384) < 0.01
# Prop-Fussabdruck: neben der Kiste ist in derselben Kachel noch Platz.
_crate = _GM2.Prop({'kind': 'crate', 'x': 4.5, 'y': 4.5})
assert _crate.footprint == (199.0, 207.0, 34.0, 26.0)
assert _world.add_prop_block(_crate, _crate.footprint, [(4, 4)])
assert not _world.box_free(190, 220, 10)
assert _world.box_free(188, 220, 10)
assert _world.remove_prop_block(_crate) and _world.box_free(216, 220, 10)
assert _world.block[4][4] == 0
# Duenne Props haben einen Koerper, flache/soft Props nicht.
assert _GM2.Prop({'kind': 'streetlamp', 'x': 1.5, 'y': 1.5}).footprint[2:] == (10.0, 10.0)
assert _GM2.Prop({'kind': 'cell_door', 'x': 1.5, 'y': 1.5}).blocking
assert _GM2.Prop({'kind': 'gift', 'x': 1.5, 'y': 1.5}).footprint is None
assert _GM2.Prop({'kind': 'elevator', 'x': 1.5, 'y': 1.5}).footprint is None
# Nahkampf-Sektor trifft Koerperkante und lange Prop-Kante, nicht Luft.
assert _W.sector_hits_circle(0, 0, 0, 50, 0.4, 58, 18, 14)
assert not _W.sector_hits_circle(0, 0, 0, 50, 0.4, 58, 34, 14)
assert _W.sector_hits_rect(0, 0, 0, 50, 0.4, (48, -30, 20, 60))
assert not _W.sector_hits_rect(0, 0, 0, 50, 0.4, (48, 30, 20, 60))

class _HitActor:
    dead = False; is_player = False; faction = 'corp'; r = 14
    def __init__(self, x, y): self.x, self.y = x, y
class _HitOwner:
    is_player = True; faction = 'player'; flying = False
    def has(self, _k): return False
def _bullet_game():
    g = _GM2.Game.__new__(_GM2.Game)
    tiles = [[_C.T_STREET] * 12 for _ in range(8)]; tiles[4][8] = _C.T_WALL
    g.world = _W.World({'w': 12, 'h': 8, 'tiles': tiles, 'rooms': []})
    g.players, g.active, g.props, g.prop_at, g.bullets, g.zones = [], [], [], {}, [], []
    g.calls = []
    g.hurt = lambda a, dmg, *a2, **k2: g.calls.append(('actor', a, dmg))
    g.hurt_prop = lambda pr, dmg, src=None, cause=None: g.calls.append(('prop', pr, dmg))
    g.puff = lambda *a, **k: None; g.sfx = lambda *a, **k: None
    g.explode = lambda *a, **k: g.calls.append(('boom', a))
    return g
def _shot(g, x, y, vx, vy, bounces=0):
    b = _GM2.Bullet(_HitOwner(), x, y, 0, 1, 10, 'kinetic', 'player', (255, 255, 255), 1.0, 4, None, bounces, 0)
    b.vx, b.vy = vx, vy; g.bullets = [b]; return b
# Schnellschuss: beide Endpunkte ausserhalb, Strecke geht durch den Koerper.
_g = _bullet_game(); _a = _HitActor(300, 216); _g.active = [_a]
_shot(_g, 240, 198, 6000, 0); _g.update_bullets(0.02)
assert [c[0] for c in _g.calls] == ['actor'] and _g.bullets == []
# Quadrat-Ecke ist Luft: Ellipse wird verfehlt.
_g = _bullet_game(); _a = _HitActor(300, 216); _g.active = [_a]
_shot(_g, 264, 162, 900, 900); _g.update_bullets(0.02)
assert _g.calls == [] and len(_g.bullets) == 1
# Deckung zaehlt nach Kontaktzeit: Kiste vor Gegner schuetzt, dahinter nicht.
_g = _bullet_game(); _a = _HitActor(300, 216); _g.active = [_a]
_crate = _GM2.Prop({'kind': 'crate', 'x': 5.5, 'y': 4.5}); _g.register_prop(_crate)
_shot(_g, 200, 198, 6000, 0); _g.update_bullets(0.02)
assert [c[0] for c in _g.calls] == ['prop'], _g.calls
_g = _bullet_game(); _a = _HitActor(235, 216); _g.active = [_a]
_crate = _GM2.Prop({'kind': 'crate', 'x': 5.5, 'y': 4.5}); _g.register_prop(_crate)
_shot(_g, 200, 198, 6000, 0); _g.update_bullets(0.02)
assert [c[0] for c in _g.calls] == ['actor'], _g.calls
# Abpraller nutzt Wandnormale und fliegt den Rest der Strecke zurueck.
_g = _bullet_game(); _b = _shot(_g, 350, 198, 3000, 0, bounces=1)
_g.update_bullets(0.02)
assert _b.vx < 0 and abs(_b.x - 350) < 2 and _b.bounces == 0, (_b.x, _b.vx)
# Dynamisches Prop auf einem Actor klemmt ihn nicht ein; Zerstoerung raeumt auf.
_g = _bullet_game(); _a = _HitActor(216, 220); _g.active = [_a]
_crate = _GM2.Prop({'kind': 'crate', 'x': 4.5, 'y': 4.5})
_g.register_prop(_crate, nudge=True)
assert _g.world.box_free(_a.x, _a.y, _a.r * 0.8)
_g.hurt_prop = _GM2.Game.hurt_prop.__get__(_g, _GM2.Game)
_g.sfx = lambda *a, **k: None; _g.drop_credits = lambda *a, **k: None; _g.add_pickup = lambda *a, **k: None
_g.lights_static = []; _crate.hp = 1; _g.hurt_prop(_crate, 2, None)
assert _crate.dead and _g.world.box_free(216, 220, 10) and _g.world.block[4][4] == 0
# Explosion: Wand wirft Schatten, sichtbare Koerperkante um die Ecke nicht.
_g = _bullet_game(); _g.world.tiles[4][6] = _C.T_WALL
_behind = _HitActor(312, 216); _edge = _HitActor(312, 168)
_g.active = [_behind, _edge]; _g.players = []
_g.noise = lambda *a, **k: None; _g.shake = lambda *a, **k: None
_g.light_flash = lambda *a, **k: None; _g.ring = lambda *a, **k: None
_g.cfx = None
_g.explode = _GM2.Game.explode.__get__(_g, _GM2.Game)
_g.explode(240, 216, 110, 50, _HitOwner(), hurt_tiles=False)
assert [c[1] for c in _g.calls if c[0] == 'actor'] == [_edge], _g.calls

# Wegfindung exakt: Kreis-Clearance statt Kachel-Blockade, Tueren je
# Fraktion, Best-Effort statt Stehenbleiben, Glaettung statt Zickzack.
def _nav_world(gap_tile):
    tiles = [[_C.T_STREET] * 12 for _ in range(8)]
    for _y in range(8):
        tiles[_y][6] = _C.T_WALL
    tiles[4][6] = gap_tile
    return _W.World({'w': 12, 'h': 8, 'tiles': tiles, 'rooms': []})
def _segs_ok(world, start, path, radius=11, locked=False):
    pts = [start] + list(path)
    return all(world.segment_clear(a[0], a[1], b[0], b[1], radius, locked=locked)
               for a, b in zip(pts, pts[1:]))
# Schmale Luecke neben einer Kiste: Kachel ist grob blockiert, Kreis passt.
_w = _nav_world(_C.T_STREET)
assert _w.add_prop_block(_crate, (288, 192, 48, 20), [(6, 4)])
assert not _w.walk_ai(6, 4)                      # alte grobe Sicht: zu
_p = _w.path(100, 216, 500, 216, radius=11)
assert _p and _p[-1] == (500, 216) and _segs_ok(_w, (100, 216), _p), _p
# Verschlossene Tuer: Zivilist bleibt davor, Konzern/Polizei geht durch.
_w = _nav_world(_C.T_DOOR_LOCKED)
_p = _w.path(100, 216, 500, 216, radius=11, locked=False)
assert _p and all(x < 288 for x, _y in _p), _p   # Best-Effort bis zur Tuer
_p = _w.path(100, 216, 500, 216, radius=11, locked=True)
assert _p and _p[-1] == (500, 216) and _segs_ok(_w, (100, 216), _p, locked=True)
# Normale Tuer geht fuer alle; Boss-Kreis passt ehrlich nicht durch.
_w = _nav_world(_C.T_DOOR)
assert _w.path(100, 216, 500, 216, radius=11)[-1] == (500, 216)
_p = _w.path(100, 216, 500, 216, radius=31.5, locked=True)
assert _p and all(x < 288 for x, _y in _p), _p
# Ziel in der Wand: naechster erreichbarer Punkt statt None/Stillstand.
_p = _w.path(100, 100, 312, 100, radius=11)
assert _p and _p[-1][0] < 288 and _segs_ok(_w, (100, 100), _p), _p
# Offenes Feld: eine gerade Strecke, kein Kachel-Zickzack.
_w = _W.World({'w': 12, 'h': 8, 'tiles': [[_C.T_STREET] * 12 for _ in range(8)], 'rooms': []})
assert _w.path(50, 50, 500, 300, radius=11) == [(500, 300)]
# Cache-Invalidierung lokal: Tuer oeffnen wirkt sofort.
_w = _nav_world(_C.T_DOOR_LOCKED)
assert all(x < 288 for x, _y in _w.path(100, 216, 500, 216, radius=11))
_w.set_tile(6, 4, _C.T_DOOR_OPEN)
assert _w.path(100, 216, 500, 216, radius=11)[-1] == (500, 216)
# steer: Sichtlinie ueber eine Kiste ist kein Direktweg fuer den Koerper.
import actors as _A
_w = _W.World({'w': 12, 'h': 8, 'tiles': [[_C.T_STREET] * 12 for _ in range(8)], 'rooms': []})
_w.add_prop_block(_crate, (264, 180, 48, 72), [(5, 4)])
_npc = _A.NPC.__new__(_A.NPC)
_npc.x, _npc.y, _npc.r, _npc.flying, _npc.faction = 180.0, 216.0, 14, False, 'civil'
_npc.path, _npc.path_t = None, 0.0
_g = type('G', (), {'world': _w, 'path_budget': 5})()
_mv = _npc.steer(_g, 420, 216, True, 0.016)     # direct=True, Kiste im Weg
assert _npc.path and abs(_mv[1]) > 0.05, (_mv, _npc.path)   # weicht aus statt geradeaus
# steer: festhaengen -> Ausweichschritt quer zur Wegrichtung + Repath.
_npc.path = [(420.0, 216.0)]; _npc.path_t = 5.0; _npc.path_goal = (420, 216)
for _i in range(60):
    _mv = _npc.steer(_g, 420, 216, False, 0.016)
assert abs(_mv[0]) < 0.05 and abs(_mv[1]) > 0.9, _mv
# Echtes Level: quer durch Ebene 1 erreichbar, alle Strecken koerperfrei.
import levelgen as _LG
_lvl = _LG.generate(1, 123); _w = _W.World(_lvl)
_pts = [(x * 48 + 24, y * 48 + 24) for y in range(_lvl['h']) for x in range(_lvl['w'])
        if _w.walk_ai(x, y)]
_a, _b = _pts[len(_pts) // 10], _pts[-len(_pts) // 10]
_p = _w.path(_a[0], _a[1], _b[0], _b[1], radius=11, locked=True)
assert _p and _p[-1] == _b and _segs_ok(_w, _a, _p, locked=True), (_a, _b, _p)

# Wetter in der Welt statt auf dem Bildschirm + weiche Reflexion (Lians Grafik-Fehler:
# harte horizontale Lichtstriche, Schnee/Hagel klebte an der Kamera).
import fx as _FX
class _V:
    def __init__(s, camx, camy, vw, z): s.camx, s.camy, s.vw, s.z = camx, camy, vw, z
assert _FX.world_cam_offsets([]) == (0.0, 0.0, 0.0, 0.0)
assert _FX.world_cam_offsets([_V(100, 50, 1280, 1.0)]) == (100.0, 50.0, 100.0, 50.0)
# Split: rechte Haelfte zieht ihre Breite ab (Fragment-x enthaelt sie schon), Zoom skaliert.
assert _FX.world_cam_offsets([_V(100, 50, 320, 2.0), _V(900, 70, 320, 2.0)]) == (200.0, 100.0, 1160.0, 140.0)
# Kamera 200px nach rechts -> Offset waechst um 200: Flocken bleiben in der Welt stehen.
assert _FX.world_cam_offsets([_V(300, 50, 1280, 1.0)])[0] - _FX.world_cam_offsets([_V(100, 50, 1280, 1.0)])[0] == 200.0
_src = open('fx.py', encoding='utf-8').read()
assert 'uniform vec4 u_cam' in _src and 'wp + cam * 0.45' in _src and 'snowLayer(wpw' in _src
assert 'rainLayer(wpw' in _src and 'rainLayer(p,' not in _src and 'snowLayer(p,' not in _src
_gsrc = open('game.py', encoding='utf-8').read()
assert 'cam=_fx.world_cam_offsets(self.views)' in _gsrc and 'soft_reflection' in _gsrc and 'soft_pool' in _gsrc
# Pool: Mitte hell, Rand transparent, monoton weich (keine Stufen-Baender).
_pool = _FX.soft_pool(120, 60, (255, 200, 120), 0.5)
_a = [_pool.get_at((x, 30))[3] for x in range(60, 120, 6)]
assert _a[0] > 200 and _a[-1] < 15 and all(_a[i] >= _a[i+1] for i in range(len(_a)-1)), _a
assert _pool.get_at((60, 30))[:3] == (255, 200, 120)
# Reflexion: oben hell, unten fast weg, seitlich weich, keine harte Linie (Nachbarzeilen aehnlich).
_refl = _FX.soft_reflection(54, 86, (60, 230, 255), 0.5)
_top = _refl.get_at((27, 4))[3]; _bot = _refl.get_at((27, 82))[3]
assert _top > 100 and _bot < _top * 0.25, (_top, _bot)
_rows = [_refl.get_at((27, y))[3] for y in range(0, 86, 4)]
assert max(abs(_rows[i] - _rows[i+1]) for i in range(len(_rows)-1)) < 45, _rows
assert _refl.get_at((2, 10))[3] < _refl.get_at((27, 10))[3]


# Stadt jenseits der Karte statt schwarzer Leere + harter Rechteck-Kante.
def _beyond_surf(camx, camy, indoor=False, seed=7):
    _s = pygame.Surface((1280, 720))
    _FX.draw_city_beyond(_s, camx, camy, 2000, 1500, seed=seed, indoor=indoor)
    return _s
_ba = _beyond_surf(0, 0); _bb = _beyond_surf(200, 120)
# Weltverankert: Kamera +200/+120 -> dasselbe Weltpixel, kein Bildschirm-Kleber.
assert all(_ba.get_at((x, y)) == _bb.get_at((x - 200, y - 120))
           for x in range(200, 1200, 37) for y in range(120, 700, 37))
assert _beyond_surf(0, 0).get_at((640, 360)) == _ba.get_at((640, 360))   # deterministisch
_cols = set(); _bright = 0
for _x in range(0, 1280, 4):
    for _y in range(0, 720, 4):
        _c = _ba.get_at((_x, _y))[:3]; _cols.add(_c); _bright += max(_c) > 150
assert len(_cols) > 25 and _bright > 100, (len(_cols), _bright)   # echte Stadt, keine Leere
def _avg(_s):
    return sum(sum(_s.get_at((_x, _y))[:3]) for _x in range(0, 1280, 8)
               for _y in range(0, 720, 8)) / (160 * 90 * 3)
assert _avg(_beyond_surf(-4640, -360)) < _avg(_beyond_surf(-640, -360))   # Distanz = Nebel
_bi = _beyond_surf(-300, -200, indoor=True)
assert _avg(_bi) < _avg(_beyond_surf(-300, -200))   # Tower: Stadt weit unten, dunkler
assert 'draw_city_beyond' in _gsrc and 'deliberate dark backdrop' not in _gsrc
assert '(30, 44, 70), (-cx - 3' not in _gsrc        # harte Rechteck-Kante ist weg



# Raeumliches Audio: Profil statt Einheits-900px, Wand daempft + muffelt,
# Pan relativ zum Hoerer (auch Split), Kanalstehlen respektiert Prioritaet.
import audio as _AU
assert _AU.spatial_mix('door_open', 0, 0)[0] == 1.0
assert _AU.spatial_mix('door_open', 600, 0)[0] == 0.0          # Tuer traegt nicht ewig
assert _AU.spatial_mix('explosion_big', 1200, 0)[0] > 0.02     # Explosion schon
_g300 = _AU.spatial_mix('shoot_pistol', 300, 0)[0]
assert 0.3 < _g300 < 0.6 and _AU.spatial_mix('shoot_pistol', 600, 0)[0] < _g300
_edge = [_AU.spatial_mix('shoot_pistol', d, 0)[0] for d in (800, 1000, 1100, 1149)]
assert all(_edge[i] > _edge[i+1] for i in range(3)) and _edge[-1] < 0.01   # weicher Rand
_open = _AU.spatial_mix('speech_blip', 200, 0)
_wall = _AU.spatial_mix('speech_blip', 200, 0, walls=2)
_bass = _AU.spatial_mix('explosion', 200, 0, walls=2)
assert _wall[0] < _open[0] * 0.3 and _wall[2] > 0.7            # Sprache hinter Wand fast weg
assert _bass[0] > _AU.spatial_mix('explosion', 200, 0)[0] * 0.4  # Bass kommt durch
assert abs(_wall[1]) < abs(_open[1])                            # weniger Richtung durch Wand
assert _AU.spatial_mix('shoot_pistol', 400, 0)[1] > 0.3
assert _AU.spatial_mix('shoot_pistol', -400, 0)[1] < -0.3
assert abs(_AU.spatial_mix('shoot_pistol', 400, 900)[1]) < abs(_AU.spatial_mix('shoot_pistol', 400, 0)[1])
assert _AU.spatial_mix('door_open', 200, 0, room_mismatch=True)[0] < _AU.spatial_mix('door_open', 200, 0)[0]
# Muffling ist echter Lowpass, nicht nur leiser: 8-kHz-Ton bricht ein, 200 Hz bleibt.
import numpy as _np
_t = _np.arange(4410) / 44100.0
_hi = _np.sin(2 * _np.pi * 8000 * _t) * 0.8; _lo = _np.sin(2 * _np.pi * 200 * _t) * 0.8
assert _np.sqrt((_AU._filt(_hi, hi=900.0) ** 2).mean()) < 0.25 * _np.sqrt((_hi ** 2).mean())
assert _np.sqrt((_AU._filt(_lo, hi=900.0) ** 2).mean()) > 0.8 * _np.sqrt((_lo ** 2).mean())
# Game.sfx: naechster aufrechter Bruder ist Hoerer, Wand zaehlt, Split pan != 0.
import game as _GM
_calls = []
_orig_play = _GM.audio.play
_GM.audio.play = lambda n, v, pan=0.0, muffle=0.0: _calls.append((n, v, pan, muffle))
try:
    _tiles = [[_C.T_STREET] * 20 for _ in range(10)]
    for _y in range(10):
        _tiles[_y][10] = _C.T_WALL
    _g2 = _GM.Game.__new__(_GM.Game)
    _g2.world = _W.World({'w': 20, 'h': 10, 'tiles': _tiles, 'rooms': []})
    _g2.split = True; _g2.views = []
    _g2.players = [type('Q', (), {'x': 200.0, 'y': 264.0, 'downed': False})(),
                   type('Q', (), {'x': 700.0, 'y': 264.0, 'downed': True})()]
    _g2.sfx('shoot_pistol', 700, 264, 1.0)      # hinter Wand, downed Bruder zaehlt nicht als Ohr
    assert _calls and _calls[-1][1] < 0.2 and _calls[-1][3] >= 0.35, _calls
    _g2.sfx('shoot_pistol', 500, 264, 1.0)      # offen, rechts vom Hoerer, Split
    assert _calls[-1][2] > 0.3 and _calls[-1][3] == 0.0, _calls
    _g2.sfx('door_open', 900, 264, 1.0)         # ausser Reichweite: gar nicht erst spielen
    assert len(_calls) == 2, _calls
finally:
    _GM.audio.play = _orig_play
# Kanalstehlen: Schritt verdraengt keine Explosion, Explosion verdraengt Schritt.
class _Ch:
    def __init__(s): s.played = None; s.vol = None
    def get_busy(s): return True
    def play(s, snd): s.played = snd
    def set_volume(s, l, r): s.vol = (l, r)
_saved = (_AU._ok, _AU._sfx, _AU._sfx_ch, _AU._ch_meta, _AU._last)
try:
    _AU._ok = True
    _AU._sfx = {'step_snow': ['step'], 'explosion': ['boom']}
    _AU._sfx_ch = [_Ch()]; _AU._ch_meta = [[9, 0.0]]; _AU._last = {}
    _AU.play('step_snow', 1.0, 0.0)
    assert _AU._sfx_ch[0].played is None        # niedrige Prioritaet wird verworfen
    _AU._ch_meta = [[3, 0.0]]
    _AU.play('explosion', 1.0, 0.0)
    assert _AU._sfx_ch[0].played == 'boom' and _AU._ch_meta[0][0] == 8
finally:
    _AU._ok, _AU._sfx, _AU._sfx_ch, _AU._ch_meta, _AU._last = _saved



# Eingabe-Puffer (Kernfix): Druck kurz vor Cooldown-Ende / in Stun / im Nachladen zaehlt, verfaellt aber ehrlich.
import inputs as _IN2, actors as _AC2
_pb = _IN2.PressBuffer(); _pb.press('dodge', 0.2); _pb.tick(0.1)
assert _pb.peek('dodge') and _pb.take('dodge') and not _pb.peek('dodge')
_pb.press('x', 0.1); _pb.tick(0.2); assert not _pb.peek('x')          # verfallen, kein Spaet-Ausloesen
class _BufWorld:
    def tile(self, x, y): return 0
    def move(self, x, y, dx, dy, r, flying=False): return x + dx, y + dy, False, False
    def outdoor_px(self, x, y): return False
    def stamp(self, *a): pass
class _BufGame:
    time = 10.0
    def __init__(self):
        self.world = _BufWorld(); self.weather = type('W', (), {'move_mult': 1.0})()
        self.calls = []
    def aim_assist(self, p, ang, cone): return ang
    def open_doors_near(self, p): pass
    def sfx(self, *a, **k): self.calls.append(('sfx', a[0] if a else ''))
    def puff(self, *a, **k): pass
    def ring(self, *a, **k): pass
    def float_text(self, *a, **k): pass
    def noise(self, *a, **k): pass
    def other(self, p): return None
    def fire_weapon(self, *a, **k): self.calls.append(('fire',))
    def melee_attack(self, *a, **k): self.calls.append(('melee',))
    def use_ability(self, p): self.calls.append(('ability',)); p.acd = 5.0
    def use_item(self, p, k): self.calls.append(('item', k))
    def interact(self, p, inp, dt): self.calls.append(('interact', bool(inp.interact_p)))
    def charge_step(self, p, dt): pass
def _buf_player():
    pl = _AC2.Player(None, 0, {'dev': 'kb', 'brother': 'big', 'cls': 'tank'})
    pl.x = pl.y = 500.0; pl.sx, pl.sy = 640.0, 360.0
    return pl
def _inp(**kw):
    i = _IN2.PlayerInput(); i.mouse = (900, 360)
    for k, v in kw.items(): setattr(i, k, v)
    return i
# Dodge 0,1 s vor Cooldown-Ende gedrueckt -> rollt, sobald er darf (vorher: verschluckt)
_g, _pl = _BufGame(), _buf_player(); _pl.dodge_cd = 0.1
_pl.update(_g, _inp(dodge_p=True, mx=1.0), 1/60); assert _pl.dodge_t <= 0
for _ in range(12): _pl.update(_g, _inp(mx=1.0), 1/60)
assert _pl.dodge_t > 0, 'gepufferter Dodge muss ausloesen'
# Dodge lange vor Cooldown-Ende -> verfaellt, kein Ueberraschungs-Rollen spaeter
_g, _pl = _BufGame(), _buf_player(); _pl.dodge_cd = 0.9
_pl.update(_g, _inp(dodge_p=True, mx=1.0), 1/60)
for _ in range(70): _pl.update(_g, _inp(mx=1.0), 1/60)
assert _pl.dodge_t <= 0 and _pl.dodge_cd <= 0
# Faehigkeit kurz vor Ende gepuffert, kein Deny-Sound; lange vorher Deny und kein Spaet-Feuer
_g, _pl = _BufGame(), _buf_player(); _pl.acd = 0.15
_pl.update(_g, _inp(ability_p=True), 1/60)
for _ in range(12): _pl.update(_g, _inp(), 1/60)
assert ('ability',) in _g.calls and ('sfx', 'deny') not in _g.calls, _g.calls
_g, _pl = _BufGame(), _buf_player(); _pl.acd = 2.0
_pl.update(_g, _inp(ability_p=True), 1/60)
assert ('sfx', 'deny') in _g.calls
for _ in range(140): _pl.update(_g, _inp(), 1/60)
assert ('ability',) not in _g.calls
# Feuer-Tap waehrend fire_cd -> genau ein Schuss danach, ohne Taste halten zu muessen
_g, _pl = _BufGame(), _buf_player(); _pl.fire_cd = 0.12
_pl.update(_g, _inp(fire_p=True), 1/60)
for _ in range(15): _pl.update(_g, _inp(), 1/60)
assert _g.calls.count(('fire',)) == 1, _g.calls
# Waffenwechsel + Interact waehrend Stun gepuffert, feuern nach dem Stun genau einmal
_g, _pl = _BufGame(), _buf_player()
_pl.guns.append(_AC2.Player.new_gun('pistol')); _pl.stun = 0.12
_pl.update(_g, _inp(switch_p=True, interact_p=True), 1/60)
assert _pl.gi == 0 and ('interact', True) not in _g.calls
for _ in range(12): _pl.update(_g, _inp(), 1/60)
assert _pl.gi == 1 and _g.calls.count(('interact', True)) == 1, (_pl.gi, _g.calls)
# Downed loescht Puffer: kein Ausloesen nach dem Aufstehen
_g, _pl = _BufGame(), _buf_player(); _pl.dodge_cd = 0.05
_pl.update(_g, _inp(dodge_p=True, mx=1.0), 1/60)
_pl.downed = True; _pl.update(_g, _inp(mx=1.0), 1/60)
_pl.downed = False
for _ in range(12): _pl.update(_g, _inp(mx=1.0), 1/60)
assert _pl.dodge_t <= 0

# Stadtgedaechtnis ehrlich (Kernfix): 0 bleibt 0 statt auf 50/30 aufzu-
# erstehen (488x "get(k, 50) or 50" im System), korrupte Datei wird als
# .bad aufgehoben und der .bak-Stand geladen statt still frisch zu starten.
import tempfile as _tf, json as _js
_td = _tf.mkdtemp(); _mp = os.path.join(_td, 'mem.json')
_m = S._fresh(); _m['tower_blick'] = 0; _m['durchgaenge'] = 7
for _k in ('netz', 'propaganda', 'werkstatt', 'klinik', 'archiv'):
    _m['viertel']['0'][_k] = 0
assert S.save_memory(_m, _mp)
_m2 = S.load_memory(_mp)
assert _m2['tower_blick'] == 0 and _m2['durchgaenge'] == 7, _m2['tower_blick']
for _k in ('netz', 'propaganda', 'werkstatt', 'klinik', 'archiv'):
    assert _m2['viertel']['0'][_k] == 0, (_k, _m2['viertel']['0'][_k])
_m2['durchgaenge'] = 8
assert S.save_memory(_m2, _mp) and os.path.exists(_mp + '.bak')
open(_mp, 'w', encoding='utf-8').write('{kaputt')
_m3 = S.load_memory(_mp)
assert _m3['durchgaenge'] == 7, _m3['durchgaenge']  # .bak = voriger Stand
assert open(_mp + '.bad', encoding='utf-8').read() == '{kaputt'
assert S.save_memory('kein dict', _mp) is False
assert S._parse_memory([1, 2]) is None
# fehlende Felder bekommen Defaults, vorhandene 0 nicht
_m4 = S._parse_memory({'viertel': {'0': {'netz': 0}}})
assert _m4['viertel']['0']['netz'] == 0 and _m4['viertel']['0']['klinik'] == 50
assert _m4['tower_blick'] == 30


# Persistenz einheitlich (Kernfix): Profil/Spielstand/Einstellungen/Direktor/
# Secrets/Stadt teilen persist.py - atomar + .bak, Korruptes als .bad,
# NaN nie geschrieben, Loeschen ohne Backup-Auferstehung.
import persist as _PE, settings as _SE, direktor as _DI, meta as _ME, math as _ma
_pp = os.path.join(_td, 'p.json')
assert _PE.write_dict(_pp, {'a': 1}) and _PE.load_dict(_pp) == {'a': 1}
assert _PE.write_dict(_pp, {'a': 2}) and _PE.load_dict(_pp + '.bak') == {'a': 1}
assert _PE.write_dict(_pp, {'a': float('nan')}) is False
assert _PE.load_dict(_pp) == {'a': 2}                    # NaN liess Stand unberuehrt
open(_pp, 'w', encoding='utf-8').write('{"a": NaN}')    # NaN-Literal = korrupt
assert _PE.load_dict(_pp) == {'a': 1}                    # .bak zaehlt
assert open(_pp + '.bad', encoding='utf-8').read() == '{"a": NaN}'
open(_pp, 'w', encoding='utf-8').write('{kaputt2')
assert _PE.load_dict(_pp) == {'a': 1}
assert open(_pp + '.bad2', encoding='utf-8').read() == '{kaputt2'  # .bad bleibt
os.remove(_pp + '.bak'); open(_pp, 'w', encoding='utf-8').write('[1,2]')
assert _PE.load_dict(_pp) is None                       # kein dict, kein Backup
assert _PE.write_dict(_pp, {'a': 3}) and _PE.delete(_pp)
assert _PE.load_dict(_pp) is None and not os.path.exists(_pp + '.bak')
# Einstellungen: bool/NaN werden Defaults, gueltige 0 bleibt 0, korrupt -> .bak
_sp = os.path.join(_td, 'settings.json')
_SE.PATH, _SE._data, _SE._graphics_cache = _sp, None, None
assert _PE.write_dict(_sp, {'zoom': True, 'gfx_shadow': 0, 'splitzoom': 2.0, 'fremd': 7})
assert _SE.get('zoom') == 1.35 and _SE.get('gfx_shadow') == 0
assert _SE.get('splitzoom') == 2 and _SE.get('fremd') == 7
_SE.set('zoom', 1.5); _SE.set('gfx_shadow', True)        # bool abgelehnt
assert _SE.get('gfx_shadow') == 0 and _PE.load_dict(_sp)['zoom'] == 1.5
open(_sp, 'w', encoding='utf-8').write('{kaputt')
_SE._data = None
assert _SE.get('gfx_shadow') == 0                        # aus .bak, nicht Defaults
# Direktor: Typen begrenzt, korrupt -> .bak statt frisch
_dp = os.path.join(_td, 'direktor.json')
assert _DI.save({'year': 3, 'runs': 9, 'districts': {'0': {'trust': 'viel', 'gang': 4}},
                 'brother': {'trust': 250, 'bond': float('inf')}}, _dp) is False  # inf nie
assert _DI.save({'year': 3, 'runs': 9, 'districts': {'0': {'trust': 'viel', 'gang': 4}},
                 'brother': {'trust': 250}}, _dp)
_d1 = _DI.load(_dp)
assert _d1['year'] == 3 and _d1['districts']['0']['trust'] == 0
assert _d1['districts']['0']['gang'] == 4 and _d1['brother']['trust'] == 100
assert _DI.save(dict(_d1, runs=10), _dp)
open(_dp, 'w', encoding='utf-8').write('{kaputt')
assert _DI.load(_dp)['runs'] == 9                        # .bak = voriger Stand
# Spielstand: semantisch kaputt (falsche Klasse) -> .bak; Loeschen endgueltig
_ME.SAVE_PATH = os.path.join(_td, 'savegame.json'); _ME.reload()
_sv = {'version': 1, 'state': {'floor': 3, 'total_time': 60.0, 'players': [
    {'cls': next(iter(D.CLASSES)), 'brother': 'big'}]}}
assert _ME._write(_ME.SAVE_PATH, _sv) and _ME._write(_ME.SAVE_PATH, _sv)
_bad = {'version': 1, 'state': {'floor': 3, 'players': [{'cls': 'nope', 'brother': 'big'}]}}
open(_ME.SAVE_PATH, 'w', encoding='utf-8').write(_js.dumps(_bad))
_ME.reload()
assert _ME.load_save()['floor'] == 3                     # Backup statt Lauf weg
assert _ME.save_info()['floor'] == 3                     # Info auch ohne Hauptdatei
_ME.delete_save(); _ME.reload()
assert _ME.load_save() is None and _ME.save_info() is None


# Auto-Pause + Eingabe ohne Fokus: Alt-Tab darf die Brueder nicht weiterlaufen
# lassen, gehaltene Tasten duerfen weder kleben noch beim Zurueckkommen feuern.
import inputs as _IN
_ev=lambda t,**kw: pygame.event.Event(t,kw)
assert _IN.focus_lost([_ev(pygame.WINDOWFOCUSLOST)])
assert _IN.focus_lost([_ev(pygame.WINDOWMINIMIZED)])
assert not _IN.focus_lost([_ev(pygame.WINDOWFOCUSGAINED)])
assert _IN.should_auto_pause('play',False,[_ev(pygame.WINDOWFOCUSLOST)])
assert not _IN.should_auto_pause('play',True,[_ev(pygame.WINDOWFOCUSLOST)])   # schon Pause
assert not _IN.should_auto_pause('title',False,[_ev(pygame.WINDOWFOCUSLOST)]) # Menue laeuft nicht weg
assert _IN.should_auto_pause('play',False,[],['pad1'],['kb','pad1'])          # Spieler-Pad weg
assert not _IN.should_auto_pause('play',False,[],['pad1'],['kb','pad0'])      # fremdes Pad weg: kein Stopp
_mgr=_IN.InputManager(lambda p:p)
_held=dict(mx=1.0,my=0.0,ax=0.0,ay=0.0,has_aim=False,mouse=(10,10),fire=True,melee=False,
           dodge=True,interact=False,ability=False,switch=False,item=False,item_next=False,
           hack_next=False,item_next_pulse=True,item_dir=-1,cam_pan=True,pause=False,map=False,
           up=False,down=True,left=False,right=True,confirm=False,back=False)
_mgr._poll_kb=lambda wheel: dict(_held)
_mgr._poll_kb2=lambda: dict(_held,mouse=None)
_mgr.update([],0.016)
assert _mgr.get('kb').fire and _mgr.get('kb').dodge_p and _mgr.get('kb').mx==1.0
_mgr.update([_ev(pygame.WINDOWFOCUSLOST)],0.016)
_kb=_mgr.get('kb')
assert not _mgr.focused and _kb.mx==0.0 and not _kb.fire and not _kb.fire_p and not _kb.dodge_p
assert not _kb.cam_pan and _kb.item_dir==0 and not _mgr.menu().down_p   # kein Menue-Scrollen ohne Fokus
_mgr.update([],0.016)                                                    # weiter ohne Fokus, Taste stale gehalten
assert _mgr.get('kb').mx==0.0 and not _mgr.get('kb').fire
_mgr.update([_ev(pygame.WINDOWFOCUSGAINED)],0.016)                       # noch gehalten: keine neue Kante
_kb=_mgr.get('kb')
assert _mgr.focused and _kb.fire and not _kb.fire_p and not _kb.dodge_p
_held.update(fire=False,dodge=False,mx=0.0,down=False,right=False,cam_pan=False,item_next_pulse=False)
_mgr.update([],0.016); _held.update(fire=True,dodge=True)
_mgr.update([],0.016)
assert _mgr.get('kb').fire_p and _mgr.get('kb').dodge_p                  # echter neuer Druck zaehlt wieder
# Controller-Abzug wird mit Geraetenamen gemeldet, nur in diesem Frame
_mgr.pad_order=[4242]; _mgr.pads={4242:object()}
_mgr._poll_pad=lambda p: dict(_held,mouse=None,zoom=False)
_mgr.update([_ev(pygame.JOYDEVICEREMOVED,instance_id=4242)],0.016)
assert _mgr.pad_disconnected==['pad0'], _mgr.pad_disconnected
_mgr.update([],0.016)
assert _mgr.pad_disconnected==[]                                         # keine Dauer-Pause-Falle


# Komfort: Wackeln/Blitze Aus ist ehrlich aus, Preset setzt Komfort nie zurueck
_SE.set('shake_level', 0); _SE.set('flash_level', 0)
_c = _SE.comfort()
assert _c['shake_mult'] == 0.0 and _c['flash_mult'] == 0.0
assert 0 < _c['light_mult'] < 1 and 0 < _c['hurt_mult'] < 1   # Feedback/Warnung reduziert, nicht weg
_SE.apply_graphics_preset('ultra')
assert _SE.get('shake_level') == 0 and _SE.get('flash_level') == 0, 'Preset darf Komfort nicht zuruecksetzen'
import game as _GM3
_g = _GM3.Game.__new__(_GM3.Game); _g.shake_v = 0.0; _g.flash_v = 0.0; _g.flash_col = (1,1,1); _g.flashes = []; _g._kick = [0.0,0.0]
_g.shake(10, 1.0, 0.0); _g.flash(1.0); _g.light_flash(0, 0, 100, (255,255,255), 0.1, 2.0)
assert _g.shake_v == 0.0 and _g._kick == [0.0, 0.0] and _g.flash_v == 0.0
assert abs(_g.flashes[0][6] - 0.3) < 1e-9                      # 2.0 * 0.15 schwach sichtbar
_SE.set('shake_level', 1); _SE.set('flash_level', 1)
_g.shake(10); _g.flash(1.0)
assert abs(_g.shake_v - 2.1) < 1e-9 and abs(_g.flash_v - 0.3) < 1e-9   # sanft: 10*0.6*0.35 / 1*0.3
_SE.set('shake_level', 2); _SE.set('flash_level', 2); _g.shake_v = 0.0; _g.flash_v = 0.0
_g.shake(10); _g.flash(1.0)
assert abs(_g.shake_v - 6.0) < 1e-9 and _g.flash_v == 1.0      # Normal = bisheriges Verhalten
_SE.set('shake_level', True); assert _SE.get('shake_level') == 2  # bool ist keine Stufe


# Lautstaerke: 100 % = bisheriges Verhalten, 0 = ehrlich stumm, kein Preset-Reset
_SE.set('vol_master', 10); _SE.set('vol_music', 10); _SE.set('vol_sfx', 10)
_lv = _SE.audio_levels()
assert _lv['sfx_eff'] == 1.0 and abs(_lv['music_synth_eff'] - 0.6) < 1e-9 and _lv['music_file_eff'] == 1.0
_SE.set('vol_master', 5); _SE.set('vol_music', 4); _SE.set('vol_sfx', 2)
_lv = _SE.audio_levels()
assert abs(_lv['sfx_eff'] - 0.1) < 1e-9 and abs(_lv['music_synth_eff'] - 0.12) < 1e-9 and abs(_lv['music_file_eff'] - 0.2) < 1e-9
_SE.apply_graphics_preset('low')
assert (_SE.get('vol_master'), _SE.get('vol_music'), _SE.get('vol_sfx')) == (5, 4, 2), 'Preset darf Ton nicht zuruecksetzen'
_SE.set('vol_master', True); assert _SE.get('vol_master') == 5      # bool ist keine Stufe
_SE.set('vol_master', 0)
assert _SE.audio_levels()['sfx_eff'] == 0.0 and _SE.audio_levels()['music_file_eff'] == 0.0
import audio as _AU, music as _MU
_SE.set('vol_master', 10); _SE.apply_audio()
assert _AU._vol_sfx == 0.2 and abs(_AU._vol_music - 0.24) < 1e-9    # Effekte 20 %, Synth 0.6*40 %
assert abs(_MU._vol_factor() - 0.4) < 1e-9                          # Musikdatei-Faktor Gesamt x Musik
_AU.set_volume(sfx=float('nan'), music=float('inf'))
assert _AU._vol_sfx == 0.2 and abs(_AU._vol_music - 0.24) < 1e-9    # NaN/Inf veraendert nichts
import ui as _UI
_pm = _UI.PauseMenu()
assert _pm.n_opt == 52 and 'Musik:  40%' in _pm.opt.entries[21] and 'Effekte:  20%' in _pm.opt.entries[22]
_pm._opt_change(20, -1); assert _SE.get('vol_master') == 9 and '90%' in _pm.opt.entries[20]
_SE.set('vol_sfx', 0); _pm._opt_change(22, -1)
assert _SE.get('vol_sfx') == 0, 'links an der 0 darf nicht auf 100 % umlaufen'
_SE.set('vol_master', 10); _SE.set('vol_music', 10); _SE.set('vol_sfx', 10); _SE.apply_audio()
assert _AU._vol_sfx == 1.0 and abs(_AU._vol_music - 0.6) < 1e-9


# Zielhilfe + Stick-Deadzone: Normal = bisher, Aus ehrlich aus, kein Preset-Reset
_SE.set('aim_level', 2); _SE.set('deadzone_level', 1)
_ctl = _SE.controls()
assert _ctl['aim_mult'] == 1.0 and _ctl['deadzone'] == 0.22
_SE.set('aim_level', 0); _SE.set('deadzone_level', 2)
_SE.apply_graphics_preset('ultra')
assert (_SE.get('aim_level'), _SE.get('deadzone_level')) == (0, 2), 'Preset darf Steuerung nicht zuruecksetzen'
_SE.set('aim_level', True); assert _SE.get('aim_level') == 0      # bool ist keine Stufe
class _AimNpc:
    dead=False; faction='gang'; boss=False; alerted=True; state='combat'
    st={'flee': False}; target_mark=False; x=200.0; y=88.0; r=10.0
class _AimP: x=0.0; y=22.0
_g2 = _GM3.Game.__new__(_GM3.Game); _g2.active=[_AimNpc()]
_g2.world = type('W', (), {'los': staticmethod(lambda *a: True)})()
assert _g2.aim_assist(_AimP(), 0.0, 10.0) == 0.0                  # Aus: kein Snap, egal wie gross der Kegel
_SE.set('aim_level', 2)
assert _g2.aim_assist(_AimP(), 0.0, 0.22) == 0.0                  # Normal: Ziel ausserhalb 0.22-Kegel wie bisher
_SE.set('aim_level', 3)
assert _g2.aim_assist(_AimP(), 0.0, 0.22) > 0.25                  # Stark: groesserer Kegel faengt es
_SE.set('aim_level', 1)
assert _g2.aim_assist(_AimP(), 0.0, 0.22) == 0.0                  # Sanft: enger als Normal
class _Pad:
    def get_numaxes(self): return 6
    def get_axis(self, a): return (0.18, 0.0, 0.30, 0.0, -1.0, -1.0)[a]
    def get_numbuttons(self): return 10
    def get_button(self, b): return 0
    def get_numhats(self): return 1
    def get_hat(self, h): return (0, 0)
_mgr2 = _IN.InputManager.__new__(_IN.InputManager); _mgr2.use_ctl = False
_SE.set('deadzone_level', 0)
_r = _mgr2._poll_pad(_Pad()); assert _r['mx'] > 0 and _r['has_aim']       # Klein: 0.18 bewegt, 0.30 zielt
_SE.set('deadzone_level', 1)
_r = _mgr2._poll_pad(_Pad()); assert _r['mx'] == 0.0 and not _r['has_aim'] # Normal = bisher (0.22 / 0.35)
_SE.set('deadzone_level', 2)
_r = _mgr2._poll_pad(_Pad()); assert _r['mx'] == 0.0 and not _r['has_aim'] # Gross: Drift bleibt draussen
_pm2 = _UI.PauseMenu()
assert 'Zielhilfe' in _pm2.opt.entries[23] and 'Sanft' in _pm2.opt.entries[23]
assert 'Stick-Deadzone' in _pm2.opt.entries[24] and 'Groß' in _pm2.opt.entries[24]
_pm2._opt_change(23, 1); assert _SE.get('aim_level') == 2
_pm2._opt_change(24, 1); assert _SE.get('deadzone_level') == 0        # Zyklus wie andere Stufen
_SE.set('aim_level', 2); _SE.set('deadzone_level', 1)


# Optionen in Kategorien + Bildrate: keine Einstellung verloren, 60 = Standard
_rows = [r for _name, rows in _UI.PauseMenu.OPT_CATEGORIES for r in rows]
assert sorted(_rows) == list(range(52)) and len(_rows) == len(set(_rows))
assert max(len(rows) for _name, rows in _UI.PauseMenu.OPT_CATEGORIES) <= 12
assert set(_UI.PauseMenu.OPT_HELP) == set(range(52))
_SE.set('fps_level', 0); assert _SE.frame_cap() == 60
_SE.set('fps_level', 4); _SE.apply_graphics_preset('ultra')
assert _SE.get('fps_level') == 4 and _SE.frame_cap() == 180, 'Preset darf Bildrate nicht zuruecksetzen'
_SE.set('fps_level', True); assert _SE.get('fps_level') == 4     # bool ist keine Stufe
_pm3 = _UI.PauseMenu(); assert '180 FPS' in _pm3.opt.entries[25]
_pm3._opt_change(25, -1); assert _SE.frame_cap() == 144 and '144 FPS' in _pm3.opt.entries[25]
_SE.set('fps_level', 0); _pm3._opt_change(25, -1); assert _SE.frame_cap() == 60
_SE.set('fps_level', 4); _pm3._opt_change(25, 1); assert _SE.frame_cap() == 180
_SE.set('fps_level', 0)
class _OptMgr:
    def __init__(self): self.m = _IN.PlayerInput()
    def menu(self): return self.m
def _opt_press(pm, mgr, **kw):
    mgr.m = _IN.PlayerInput()
    for k, v in kw.items(): setattr(mgr.m, k, v)
    pm.update(0.016, mgr)
_pm3.state = 'options'; _pm3.first = False; _pm3.opt_cat = 0; _pm3.opt.sel = 0; _pm3.opt_tab_focus = False
_om = _OptMgr()
_opt_press(_pm3, _om, up_p=True); assert _pm3.opt_tab_focus
_opt_press(_pm3, _om, right_p=True); assert _pm3.opt_cat == 1 and _pm3.opt.sel == 6 and _pm3.opt_tab_focus
_opt_press(_pm3, _om, down_p=True); assert not _pm3.opt_tab_focus and _pm3.opt.sel == 6
_opt_press(_pm3, _om, down_p=True); assert _pm3.opt.sel == 7
_opt_press(_pm3, _om, up_p=True); assert _pm3.opt.sel == 6
_opt_press(_pm3, _om, up_p=True); assert _pm3.opt_tab_focus
_opt_press(_pm3, _om, left_p=True); assert _pm3.opt_cat == 0 and _pm3.opt.sel == 0
# Maus: Tab anklicken, Zeile anklicken aendert genau diese Einstellung, Zurueck schliesst
_frame = pygame.Surface((1280, 720)); _glow = pygame.Surface((1280, 720)); _uis = pygame.Surface((1280, 720), pygame.SRCALPHA)
_pm3.draw(_frame, _glow, _uis, 0.0)
assert len(_pm3.opt_tab_rects) == 6 and len(_pm3.opt_rects) == 9
_opt_press(_pm3, _om, mouse=_pm3.opt_tab_rects[3].center, fire_p=True)
assert _pm3.opt_cat == 3 and _pm3.opt.sel == 20 and not _pm3.opt_tab_focus
_pm3.draw(_frame, _glow, _uis, 0.0); _SE.set('vol_music', 4); _pm3._opt_labels()
_opt_press(_pm3, _om, mouse=_pm3.opt_rects[1].center, fire_p=True)
assert _SE.get('vol_music') == 5 and _pm3.opt.sel == 21
_pm3.draw(_frame, _glow, _uis, 0.0)
_opt_press(_pm3, _om, mouse=_pm3.opt_rects[-1].center, fire_p=True)
assert _pm3.state == 'menu'
_SE.set('vol_music', 10); _SE.apply_audio()


# Freie Tastenbelegung: Standard = bisher, Tausch statt Doppel, Reserviertes
# abgelehnt, kaputte/doppelte gespeicherte Belegung ehrlich repariert
_IN.reset_keybinds()
_b = _IN.keybinds()
assert (_b['up'], _b['dodge'], _b['interact'], _b['pause']) == ('w', 'space', 'e', 'escape')
assert len(set(_b.values())) == len(_b) == len(_IN.KEY_ACTIONS)
_ok, _msg = _IN.bind_key('dodge', 'e')          # e gehoert Interagieren -> Tausch
assert _ok and 'Getauscht' in _msg
_b = _IN.keybinds(); assert _b['dodge'] == 'e' and _b['interact'] == 'space'
_ok, _msg = _IN.bind_key('dodge', 'f11'); assert not _ok and _IN.keybinds()['dodge'] == 'e'
_ok, _msg = _IN.bind_key('dodge', 'return'); assert not _ok
_ok, _msg = _IN.bind_key('dodge', 'keine_taste_xyz'); assert not _ok
_ok, _msg = _IN.bind_key('gibts_nicht', 'g'); assert not _ok
_SE.set('keybinds', {'up': 'w', 'down': 'w', 'left': 42, 'right': 'f3', 'dodge': 'space'})
_b = _IN.keybinds()
assert _b['up'] == 'w' and _b['down'] == 's'    # doppelt: spaetere Aktion bekommt Standard
assert _b['left'] == 'a' and _b['right'] == 'd'  # kaputt/reserviert -> Standard
assert len(set(_b.values())) == len(_b)
_IN.reset_keybinds(); assert _IN.keybinds()['dodge'] == 'space'
assert _IN.key_name(pygame.K_SPACE) == 'space' and _IN.key_label('space') == 'Leertaste'
assert _IN.key_name(pygame.K_LSHIFT) == 'lshift'
# Polling folgt der Belegung, feste Alternativen bleiben
_IN.bind_key('dodge', 'g'); _IN.bind_key('up', 'i')
class _Keys:
    def __init__(self, *codes): self.codes = set(codes)
    def __getitem__(self, code): return code in self.codes
_real_keys, _real_mouse = pygame.key.get_pressed, pygame.mouse.get_pressed
try:
    pygame.mouse.get_pressed = lambda n=3: (0, 0, 0, 0, 0)
    pygame.key.get_pressed = lambda: _Keys(pygame.K_g, pygame.K_i)
    _r = _mgr2._poll_kb(0); assert _r['dodge'] and _r['my'] == -1.0 and _r['up']
    pygame.key.get_pressed = lambda: _Keys(pygame.K_SPACE, pygame.K_w)
    _r = _mgr2._poll_kb(0); assert not _r['dodge'] and _r['my'] == 0.0   # alte Taste wirkt nicht mehr
    pygame.key.get_pressed = lambda: _Keys(pygame.K_LSHIFT, pygame.K_ESCAPE, pygame.K_UP)
    _r = _mgr2._poll_kb(0); assert _r['ability'] and _r['pause'] and _r['up'] and _r['my'] == 0.0
finally:
    pygame.key.get_pressed, pygame.mouse.get_pressed = _real_keys, _real_mouse
assert any('G' == a for a, _t in _IN.controls_help_kb())   # Hilfe zeigt echte Belegung
# UI: Zeile waehlen, Taste druecken, Esc bricht ab, Zuruecksetzen geht
_pm4 = _UI.PauseMenu(); _pm4.state = 'options'; _pm4.first = False
_pm4.opt_cat = 4; _pm4.opt.sel = 30; _pm4.opt_tab_focus = False   # Ausweichrolle
assert 'Ausweichrolle:  G' in _pm4.opt.entries[30]
_opt_press(_pm4, _om, confirm_p=True); assert _pm4.bind_row == 30
assert 'Taste drücken' in _pm4.opt.entries[30]
_opt_press(_pm4, _om, key_p='escape', back_p=True, pause_p=True)
assert _pm4.bind_row is None and _pm4.state == 'options' and _IN.keybinds()['dodge'] == 'g'
_opt_press(_pm4, _om, confirm_p=True)
_opt_press(_pm4, _om, key_p='h')
assert _pm4.bind_row is None and _IN.keybinds()['dodge'] == 'h' and 'H' in _pm4.opt.entries[30]
# Zuruecksetzen ehrlich: Vorschau nennt exakt die eigenen Tasten,
# Abbrechen/Esc laesst alles, erst Bestaetigen loescht, Standard = Nichts
_prev = _IN.keybind_reset_preview()
assert _prev['count'] == 4 and _prev['total'] == 17, _prev  # dodge g/h tauschte Ablenkung/Verkleidung
assert any('Ausweichrolle: H → Leertaste' in x for x in _prev['lines']), _prev
assert any('Bewegen hoch: I → W' in x for x in _prev['lines']), _prev
assert any('Keine Rückgängig-Funktion' in x for x in _prev['lines'])
_pm4.opt_cat = 5; _pm4.opt.sel = 43; _pm4._opt_labels()
assert '4 eigene' in _pm4.opt.entries[43]
_opt_press(_pm4, _om, confirm_p=True)
assert _pm4.state == 'confirm_reset_keys' and _pm4.confirm_reset_keys.sel == 0
assert _IN.keybinds()['dodge'] == 'h' and _IN.keybinds()['up'] == 'i'  # noch nichts geloescht
_pm4.draw(_frame, _glow, _uis, 0.0)
assert all(0 <= r.top and r.bottom <= 720 for r in _pm4.confirm_reset_keys.rects)
_opt_press(_pm4, _om, confirm_p=True)       # Abbrechen ist vorausgewaehlt
assert _pm4.state == 'options' and _IN.keybinds()['dodge'] == 'h'
assert 'Abgebrochen' in _pm4.bind_msg
_opt_press(_pm4, _om, confirm_p=True)
_opt_press(_pm4, _om, back_p=True)          # Esc/B bricht ebenfalls ab
assert _pm4.state == 'options' and _IN.keybinds()['up'] == 'i'
_opt_press(_pm4, _om, confirm_p=True)
_opt_press(_pm4, _om, down_p=True); assert _pm4.confirm_reset_keys.sel == 1
_opt_press(_pm4, _om, confirm_p=True)
assert _pm4.state == 'options' and _IN.keybinds()['dodge'] == 'space' and _IN.keybinds()['up'] == 'w'
assert _pm4.bind_msg == '4 Tasten zurückgesetzt.' and 'Standard' in _pm4.opt.entries[43]
assert _IN.keybind_reset_preview()['count'] == 0
_opt_press(_pm4, _om, confirm_p=True)       # bereits Standard: kein Dialog, keine Aenderung
assert _pm4.state == 'options' and 'Bereits Standard' in _pm4.bind_msg
# Alle 17 eigenen Tasten: Vorschau vollstaendig, Dialog bleibt im Bild
_SE.set('keybinds', {a: k for (a, _l, _d), k in zip(
    _IN.KEY_ACTIONS, ['1','2','3','4','5','6','7','8','9','0','f1','f2','f4','f5','f6','f7','f8'])})
_prev = _IN.keybind_reset_preview()
assert _prev['count'] == 17 and len(_prev['lines']) == 20, _prev
_pm4._opt_labels(); assert '17 eigene' in _pm4.opt.entries[43]
_opt_press(_pm4, _om, confirm_p=True); assert _pm4.state == 'confirm_reset_keys'
_pm4.draw(_frame, _glow, _uis, 0.0)
assert all(0 <= r.top and r.bottom <= 720 for r in _pm4.confirm_reset_keys.rects)
# Maus-Klick auf Abbrechen geht auch, Belegung bleibt
_opt_press(_pm4, _om, mouse=_pm4.confirm_reset_keys.rects[0].center, fire_p=True)
assert _pm4.state == 'options' and _IN.keybind_reset_preview()['count'] == 17
# Schreibfehler wird nicht als Erfolg verkauft
_real_reset = _UI.reset_keybinds; _UI.reset_keybinds = lambda: {}
try:
    _opt_press(_pm4, _om, confirm_p=True)
    _opt_press(_pm4, _om, down_p=True)
    _opt_press(_pm4, _om, confirm_p=True)
    assert 'Nicht gespeichert' in _pm4.bind_msg and _IN.keybind_reset_preview()['count'] == 17
finally:
    _UI.reset_keybinds = _real_reset
_IN.reset_keybinds(); assert _IN.keybind_reset_preview()['count'] == 0
# Titel-Einstellungen: Unter-Dialog schliesst die Einstellungen nicht
_IN.bind_key('dodge', 'g')
_ts = _UI.TitleScreen(); _ts.age = 1.0; _ts.state = 'settings'
_ts.pause_opts = _UI.PauseMenu(); _ts.pause_opts.state = 'options'; _ts.pause_opts.first = False
_ts.pause_opts.opt_cat = 5; _ts.pause_opts.opt.sel = 43
_opt_press(_ts, _om, confirm_p=True)
assert _ts.state == 'settings' and _ts.pause_opts.state == 'confirm_reset_keys'
_opt_press(_ts, _om, confirm_p=True)        # Abbrechen -> zurueck in Optionen
assert _ts.state == 'settings' and _ts.pause_opts.state == 'options'
assert _IN.keybinds()['dodge'] == 'g'
_IN.reset_keybinds()
_pm4.draw(_frame, _glow, _uis, 0.0)
assert len(_pm4.opt_tab_rects) == 6 and all(r.right <= 1054 for r in _pm4.opt_tab_rects)


# Grafik-Preset ehrlich: Vorschau nennt exakt die ueberschriebenen
# eigenen Werte, Abbrechen/Esc/Maus laesst alles, erst Bestaetigen
# uebernimmt, Schreibfehler rollt den ganzen Satz zurueck
_SE.apply_graphics_preset('high')
_SE.set_graphics_option('gfx_shadow', 0)
_SE.set_graphics_option('gfx_scale', 0.5)
assert _SE.get('graphics') == 'custom'
assert _SE.graphics_preset_candidate(1) == 'ultra'   # rechts rauf
assert _SE.graphics_preset_candidate(-1) == 'medium' # links runter, nicht auch Hoch
_prev = _SE.graphics_preset_preview('ultra')
assert _prev['count'] == 3 and _prev['current'] == 'custom', _prev
assert any('Schatten: Aus → Hoch' in x for x in _prev['lines']), _prev
assert any('Render-Skalierung: 50% → 100%' in x for x in _prev['lines']), _prev
assert any('Nachbearbeitung: Mittel → Hoch' in x for x in _prev['lines']), _prev
assert any('Eigene Werte werden überschrieben' in x for x in _prev['lines'])
assert any('Komfort, Ton, Steuerung, Bildrate und Tasten bleiben' in x for x in _prev['lines'])
assert any('Keine Rückgängig-Funktion' in x for x in _prev['lines'])
assert _SE.graphics_preset_preview('gibts_nicht')['ok'] is False
_pm4.opt_cat = 1; _pm4.opt.sel = 6; _pm4._opt_labels()
assert 'Eigene' in _pm4.opt.entries[6]
_opt_press(_pm4, _om, right_p=True)
assert _pm4.state == 'confirm_graphics' and _pm4.confirm_graphics.sel == 0
assert _SE.get('gfx_shadow') == 0 and _SE.get('graphics') == 'custom'  # noch nichts uebernommen
_pm4.draw(_frame, _glow, _uis, 0.0)
assert all(0 <= r.top and r.bottom <= 720 for r in _pm4.confirm_graphics.rects)
_opt_press(_pm4, _om, confirm_p=True)       # Abbrechen ist vorausgewaehlt
assert _pm4.state == 'options' and _SE.get('gfx_shadow') == 0
assert 'Abgebrochen' in _pm4.opt_msg
_opt_press(_pm4, _om, right_p=True)
_opt_press(_pm4, _om, back_p=True)          # Esc/B bricht ebenfalls ab
assert _pm4.state == 'options' and _SE.get('graphics') == 'custom'
_opt_press(_pm4, _om, right_p=True)
_pm4.draw(_frame, _glow, _uis, 0.0)
_opt_press(_pm4, _om, mouse=_pm4.confirm_graphics.rects[0].center, fire_p=True)
assert _pm4.state == 'options' and _SE.get('gfx_shadow') == 0  # Maus-Abbrechen
_opt_press(_pm4, _om, right_p=True)
_opt_press(_pm4, _om, down_p=True); assert _pm4.confirm_graphics.sel == 1
_opt_press(_pm4, _om, confirm_p=True)
assert _pm4.state == 'options' and _SE.get('graphics') == 'ultra'
assert _SE.get('gfx_shadow') == 3 and _SE.get('gfx_scale') == 1.0
assert _pm4.opt_msg == 'Preset Ultra übernommen: 3 Werte geändert.', _pm4.opt_msg
assert 'Ultra' in _pm4.opt.entries[6]
# Schreibfehler: kein halber Satz in Speicher oder Anzeige
_real_write = _SE.persist.write_dict
_SE.persist.write_dict = lambda *a, **k: False
try:
    assert _SE.apply_graphics_preset('low') is False
    assert _SE.get('graphics') == 'ultra' and _SE.get('gfx_shadow') == 3
    assert _SE.get('gfx_scale') == 1.0 and _SE.graphics()['preset'] == 'ultra'
finally:
    _SE.persist.write_dict = _real_write
# Gleicher Name, Werte von Hand verbogen: trotzdem ehrlich schreiben
_SE.set('gfx_shadow', 0, save=False)
assert _SE.get('graphics') == 'ultra' and _SE.get('gfx_shadow') == 0
assert _SE.apply_graphics_preset('ultra') is True and _SE.get('gfx_shadow') == 3
# Nur der Name wechselt: Werte schon Ultra, Etikett Eigene
_SE.set('graphics', 'custom')
_prev = _SE.graphics_preset_preview('ultra')
assert _prev['count'] == 0 and _prev['label_change']
assert any('Nur der Name wechselt' in x for x in _prev['lines']), _prev
# Titel-Einstellungen: Unter-Dialog schliesst die Einstellungen nicht
_ts = _UI.TitleScreen(); _ts.age = 1.0; _ts.state = 'settings'
_ts.pause_opts = _UI.PauseMenu(); _ts.pause_opts.state = 'options'; _ts.pause_opts.first = False
_ts.pause_opts.opt_cat = 1; _ts.pause_opts.opt.sel = 6
_opt_press(_ts, _om, right_p=True)          # Eigene (Ultra-Werte) -> Ultra? nein: Kandidat ist Niedrig (Umlauf)
assert _ts.state == 'settings' and _ts.pause_opts.state == 'confirm_graphics'
_opt_press(_ts, _om, confirm_p=True)        # Abbrechen -> zurueck in Optionen
assert _ts.state == 'settings' and _ts.pause_opts.state == 'options'
assert _SE.get('graphics') == 'custom'
_SE.apply_graphics_preset('high')


# Geraeusch-Hinweise + Vibration: Default = bisher, Aus ehrlich aus,
# Richtung/Entfernung, Drosselung, kein Hinweis fuer unhoerbar Fernes
_SE.set('caption_level', 0); _SE.set('rumble_level', 2)
assert _SE.access()['rumble_mult'] == 1.0
_gc = _GM3.Game.__new__(_GM3.Game); _gc.captions = []; _gc._caption_last = {}; _gc.time = 10.0
class _Ear: x = 0.0; y = 0.0; downed = False
_gc.caption('alarm', -400.0, 0.0, _Ear()); assert _gc.captions == []      # Aus = bisheriges Bild
_SE.set('caption_level', 1); _SE.apply_graphics_preset('low')
assert _SE.get('caption_level') == 1, 'Preset darf Hinweise nicht zuruecksetzen'
_SE.set('caption_level', True); assert _SE.get('caption_level') == 1     # bool ist keine Stufe
_gc.caption('alarm', -400.0, 0.0, _Ear())
assert _gc.captions[-1][0] == '[Alarm \u00b7 links]', _gc.captions
_gc.caption('alarm', -400.0, 0.0, _Ear()); assert len(_gc.captions) == 1  # gedrosselt statt Stapel
_gc.time = 12.0; _gc.caption('enemy_shot', 300.0, 0.0, _Ear())
assert len(_gc.captions) == 1                                            # Stufe 2 nicht bei Wichtig
_SE.set('caption_level', 2); _gc.caption('enemy_shot', 900.0, 0.0, _Ear())
assert _gc.captions[-1][0] == '[Schuss \u00b7 rechts, fern]', _gc.captions
_gc.time = 14.0; _gc.caption('glass', 30.0, 0.0, _Ear())
assert _gc.captions[-1][0] == '[Glas bricht \u00b7 nah]', _gc.captions
_gc.time = 16.0; _gc.caption('ui_move'); assert 'ui_move' not in str(_gc.captions)
# sfx-Hook: hoerbar -> Hinweis auch ohne Audio, unhoerbar fern -> keiner
_gc.players = [_Ear()]; _gc.world = None; _gc.time = 20.0
_gc.sfx('siren_far', 300.0, 0.0); assert any('Polizeisirene' in c[0] for c in _gc.captions)
_n0 = len(_gc.captions); _gc.time = 22.0; _gc.sfx('alarm', 9000.0, 0.0)
assert len(_gc.captions) == _n0, 'unhoerbar fern darf kein Hinweis sein'
# Vibration: Aus = 0, Sanft = 0.35, Normal = bisher
class _PadR:
    def __init__(self): self.calls = []
    def rumble(self, lo, hi, ms): self.calls.append((lo, hi, ms))
_mgr3 = _IN.InputManager.__new__(_IN.InputManager)
_mgr3.pad_order = [7]; _pr = _PadR(); _mgr3.pads = {7: _pr}
_SE.set('rumble_level', 0); _mgr3.rumble('pad0', 0.8, 100); assert _pr.calls == []
_SE.set('rumble_level', 1); _mgr3.rumble('pad0', 1.0, 100)
assert abs(_pr.calls[-1][1] - 0.35) < 1e-9
_SE.set('rumble_level', 2); _mgr3.rumble('pad0', 1.0, 100)
assert _pr.calls[-1][1] == 1.0
_pm5 = _UI.PauseMenu()
assert 'Geräusch-Hinweise' in _pm5.opt.entries[44] and 'Alle' in _pm5.opt.entries[44]
assert 'Vibration' in _pm5.opt.entries[45] and 'Normal' in _pm5.opt.entries[45]
_pm5._opt_change(44, 1); assert _SE.get('caption_level') == 0            # Zyklus Alle -> Aus
_pm5._opt_change(45, -1); assert _SE.get('rumble_level') == 1
_SE.set('caption_level', 0); _SE.set('rumble_level', 2)


# Unterstuetzung: Normal = bisher, Sanft/Stark nur Gegner-/Welt-Schaden,
# schnelleres Aufhelfen, mehr Leben beim Aufstehen; eigene Explosionen,
# Friendly Fire und Klon-Chips bleiben ehrlich unveraendert
_SE.set('assist_level', 0)
assert _SE.assist() == {'assist_level': 0, 'dmg_mult': 1.0,
                        'revive_hold_mult': 1.0, 'revive_frac': 0.4}
_SE.set('assist_level', 2); _SE.apply_graphics_preset('low')
assert _SE.get('assist_level') == 2, 'Preset darf Unterstuetzung nicht zuruecksetzen'
_SE.set('assist_level', True); assert _SE.get('assist_level') == 2   # bool ist keine Stufe
class _AssistP:
    dead = False; is_player = True; invuln = 0.0; downed = False; cls = 'gunner'
    shield = 0.0; hp = 1000.0; maxhp = 1000.0; last_hit = -99.0; hurt_t = 0.0
    flash = 0.0; burn = 0.0; x = 0.0; y = 0.0; dev = 'kb'; name = 'Test'
    def has(self, k): return False
    def knock(self, kx, ky): pass
class _AssistSrc:
    is_player = False; affixes = None
_ga = _GM3.Game.__new__(_GM3.Game); _ga.time = 5.0
_ga.sfx = lambda *a, **k: None; _ga.shake = lambda *a, **k: None
_ga.toast = lambda *a, **k: None; _ga.other = lambda p: None
_ga.mgr = type('M', (), {'rumble': staticmethod(lambda *a: None)})()
for _lv, _want in ((0, 100.0), (1, 80.0), (2, 65.0)):
    _SE.set('assist_level', _lv); _tp = _AssistP()
    assert abs(_ga.hurt(_tp, 100.0, 'bullet', _AssistSrc()) - _want) < 1e-9, _lv
    assert abs(_tp.hp - (1000.0 - _want)) < 1e-9
_SE.set('assist_level', 2)
_tp = _AssistP(); _friend = _AssistP()
assert abs(_ga.hurt(_tp, 100.0, 'bullet', _friend) - 25.0) < 1e-9   # Friendly Fire unveraendert
_tp = _AssistP()
assert abs(_ga.hurt(_tp, 100.0, 'explosive', _tp) - 100.0) < 1e-9   # eigene Explosion unveraendert
_tp = _AssistP(); _tp.shield = 30.0
_ga.hurt(_tp, 100.0, 'bullet', _AssistSrc())
assert _tp.shield == 0.0 and abs(_tp.hp - 965.0) < 1e-9             # erst Hilfe, dann Schild
# Aufhelfen: Stark 2.2*0.55 = 1.21 s und 60 % Leben, Normal wie bisher
class _RevP:
    cls = 'gunner'; x = 0.0; y = 0.0; hold_t = 0.0; hold_target = None; prompt = None
    items = {}
class _RevO:
    downed = True; x = 10.0; y = 0.0; hp = 0.0; maxhp = 200.0; invuln = 0.0
    revive = 0.5; name = 'Bruder'
class _RevInp:
    interact = True; interact_p = False
_ga.world = None; _ga.puff = lambda *a, **k: None
_rp, _ro = _RevP(), _RevO(); _ga.other = lambda p: _ro
_SE.set('assist_level', 0); _ga.interact(_rp, _RevInp(), 1.21)
assert _ro.downed and abs(_rp.prompt[3] - 0.55) < 1e-9               # Normal: noch nicht fertig
_rp.hold_t = 0.0; _rp.hold_target = None
_SE.set('assist_level', 2); _ga.interact(_rp, _RevInp(), 1.22)  # 2.2*0.55 = 1.21 s Hold
assert not _ro.downed and abs(_ro.hp - 120.0) < 1e-9                # Stark: fertig, 60 %
_pm6 = _UI.PauseMenu()
assert 'Unterstützung' in _pm6.opt.entries[46] and 'Stark' in _pm6.opt.entries[46]
_pm6._opt_change(46, 1); assert _SE.get('assist_level') == 0         # Zyklus Stark -> Normal
_SE.set('assist_level', 0)

# Schadensrichtung: Rueckstoss schlaegt Quellposition, Schild-Treffer zaehlt,
# DoT nicht, nahe Treffer verschmelzen, Split zeigt nur den eigenen Bruder
import math as _math
class _DirSrc:
    is_player = False; affixes = None; x = -100.0; y = 0.0
_dp = _AssistP(); _dp.hurt_dirs = []
assert abs(_GM3.damage_direction(_dp, _DirSrc(), 300.0, 0.0) - _math.pi) < 1e-9
_DirSrc.y = -100.0; _DirSrc.x = 0.0
assert abs(_GM3.damage_direction(_dp, _DirSrc()) + _math.pi / 2) < 1e-9
assert _GM3.damage_direction(_dp, _dp) is None
_GM3.note_damage_direction(_dp, 0.0, 0.4)
_GM3.note_damage_direction(_dp, 0.2, 0.9)
assert len(_dp.hurt_dirs) == 1 and _dp.hurt_dirs[0][2] == 0.9
for _a in (1.0, 2.0, 3.0, -2.0, -1.0):
    _GM3.note_damage_direction(_dp, _a, 0.5)
assert len(_dp.hurt_dirs) == 4
_SE.set('assist_level', 0)
_dp = _AssistP(); _dp.shield = 100.0; _dp.hurt_dirs = []
_DirSrc.x, _DirSrc.y = -100.0, 0.0
assert _ga.hurt(_dp, 10.0, 'bullet', _DirSrc(), 300.0, 0.0) == 0.0
assert _dp.hp == 1000.0 and len(_dp.hurt_dirs) == 1
assert abs(_dp.hurt_dirs[0][0] - _math.pi) < 1e-9       # Quelle links, trotz Schild
_dp.hurt_dirs = []
_ga.hurt(_dp, 10.0, 'fire', _DirSrc(), 300.0, 0.0, dot=True)
assert _dp.hurt_dirs == []                              # Brennen hat keine Richtung
class _DirP:
    downed = False; y = 200.0
    def __init__(self, idx, x):
        self.idx, self.x = idx, x
        self.hurt_dirs = [[0.0, _GM3.DAMAGE_DIR_TTL, 1.0]]
_gd = _GM3.Game.__new__(_GM3.Game)
_gd.players = [_DirP(0, 200.0), _DirP(1, 600.0)]; _gd.split = True
class _DirView:
    camx = camy = 0.0; z = 1.0; sox = 0; vid = 0
_ui = pygame.Surface((800, 400), pygame.SRCALPHA)
_gd.draw_damage_dirs(_DirView(), _ui)
assert _ui.get_at((270, 170))[3] > 0                    # eigener Bogen rechts vom Bruder
assert all(_ui.get_at((x, 170))[3] == 0 for x in range(400, 800, 20))
_gd.split = False; _ui.fill((0, 0, 0, 0)); _gd.draw_damage_dirs(_DirView(), _ui)
assert _ui.get_at((670, 170))[3] > 0                    # Shared: beide lesbar

# Wegweiser ehrlich: Entfernung vom Bruder statt von der Bildmitte,
# Beschriftung je Ziel, gleiche Richtung wird entzerrt statt gestapelt,
# liegender Bruder im Split nur einmal (nicht downed + p2 doppelt)
assert _GM3.edge_marker_point(5000, 360, 1280, 720) == (1246.0, 360.0, 0.0)
assert _GM3.edge_marker_point(640, -5000, 1280, 720)[1] == 76.0
assert _GM3.edge_marker_point(640, 5000, 1280, 720)[1] == 636.0
assert _GM3.edge_marker_point(640, 360, 1280, 720)[:2] == (640.0, 360.0)
_items = [dict(x=1246.0, y=360.0, ang=0.0) for _ in range(3)]
_GM3.spread_edge_markers(_items, 1280, 720)
for _i in range(3):
    assert 34 <= _items[_i]['x'] <= 1246 and 76 <= _items[_i]['y'] <= 636
    for _j in range(_i + 1, 3):
        assert _math.hypot(_items[_i]['x'] - _items[_j]['x'],
                           _items[_i]['y'] - _items[_j]['y']) > 40
class _RefP:
    x = 0.0; y = 0.0
assert _GM3.marker_distance_m(_RefP(), 3 * _GM3.T, 4 * _GM3.T) == 5
assert _GM3.marker_distance_m(None, 100, 100) is None
assert _GM3.marker_distance_m(_RefP(), 1, 1) == 1
class _MarkP:
    cls = 'gunner'
    def __init__(self, idx, x, y, downed=False, name='Bruder'):
        self.idx, self.x, self.y, self.downed, self.name = idx, x, y, downed, name
class _MarkObj:
    dead = False
    def __init__(self, x, y): self.x, self.y = x, y
class _MarkView:
    camx = camy = 0.0; z = 1.0; sox = 0; vid = 0; vw = 640; vh = 720
_gm = _GM3.Game.__new__(_GM3.Game)
_gm.time = 0.0; _gm.split = True; _gm.active = []; _gm.exit_open = False
_gm.exit = (0.0, 0.0)
_gm.players = [_MarkP(0, 100.0, 360.0, name='Lemar'),
               _MarkP(1, 100.0 + 20 * _GM3.T, 360.0, downed=True, name='Lian')]
_gm.objectives = [_MarkObj(100.0 + 20 * _GM3.T, 360.0)]
_GM3._texts.clear(); _ui.fill((0, 0, 0, 0))
_gm.draw_markers(_MarkView(), _ui)
_labels = [k[0] for k in _GM3._texts]
assert 'Auftrag 20m' in _labels, _labels       # vom Bruder, nicht Bildmitte (15m)
assert 'Bruder liegt 20m' in _labels, _labels
assert not any(_l.startswith('Lian') for _l in _labels)   # kein Doppel-Marker
_gm.exit_open = True; _gm.exit = (100.0 + 15 * _GM3.T, 360.0)
_gm.players[1].downed = False
_GM3._texts.clear(); _ui.fill((0, 0, 0, 0))
_gm.draw_markers(_MarkView(), _ui)
_labels = [k[0] for k in _GM3._texts]
assert 'Aufzug 15m' in _labels, _labels
assert 'Lian 20m' in _labels, _labels          # anderer Bruder mit Namen


# Feindzeichen: Rolle als Form statt nur Rot/Gruen, Text-Stufe, Tarnung,
# ehrlicher Windup-Fortschritt (Heavy 0.68 s ist nicht bei 0.45 s fertig)
_SE.set('marker_level', 1)
assert _SE.access()['marker_level'] == 1
_SE.apply_graphics_preset('low')
assert _SE.get('marker_level') == 1, 'Preset darf Feindzeichen nicht zuruecksetzen'
_SE.set('marker_level', True); assert _SE.get('marker_level') == 1   # bool ist keine Stufe
class _MarkNPC:
    is_player = False; dead = False; boss = False; psycho = False
    affixes = []; faction = 'gang'; kind = 'thug'
_mn = _MarkNPC()
assert _GM3.actor_marker_kind(_mn, True) == 'hostile'
_mn.affixes = ['panzer']; assert _GM3.actor_marker_kind(_mn, True) == 'elite'
_mn.affixes = []; _mn.psycho = True
assert _GM3.actor_marker_kind(_mn, False) == 'danger'
_mn.psycho = False; _mn.faction = 'ally'
assert _GM3.actor_marker_kind(_mn, False) == 'ally'
_mn.faction = 'law'; assert _GM3.actor_marker_kind(_mn, False) == 'neutral'
_mn.faction = 'civil'; _mn.kind = 'civilian'
assert _GM3.actor_marker_kind(_mn, False) == 'civil'
_mn.dead = True; assert _GM3.actor_marker_kind(_mn, True) is None
assert _GM3.ACTOR_MARKER_LABELS['hostile'] == 'FEIND'
class _Wind:
    windup = 0.34; windup_max = 0.68
assert abs(_GM3.windup_progress(_Wind()) - 0.5) < 1e-9   # nicht 0.45-s-Raten
_Wind.windup = 0.0; assert _GM3.windup_progress(_Wind()) == 0.0
_Wind.windup = 0.1; _Wind.windup_max = 0.0
assert 0.0 < _GM3.windup_progress(_Wind()) < 1.0          # Fallback ohne Absturz
# Jede Form zeichnet wirklich und unterscheidet sich von den anderen
_sigs = {}
for _kind in ('hostile','elite','danger','ally','neutral','civil'):
    _surf = pygame.Surface((80, 80), pygame.SRCALPHA)
    _rect = _GM3.draw_actor_marker(_surf, 40, 40, _kind, 1.0, 0.5)
    assert _rect is not None and any(_surf.get_at((_x, _y))[3] > 0 for _x in range(80) for _y in range(80)), _kind
    _sigs[_kind] = pygame.image.tobytes(_surf, 'RGBA')
assert len(set(_sigs.values())) == 6, 'sechs Rollen, sechs Silhouetten'
assert _GM3.draw_actor_marker(pygame.Surface((10,10), pygame.SRCALPHA), 5, 5, 'quatsch') is None
_pm7 = _UI.PauseMenu()
assert 'Feindzeichen' in _pm7.opt.entries[47] and 'Formen' in _pm7.opt.entries[47]
_pm7._opt_change(47, 1); assert _SE.get('marker_level') == 2
assert 'Formen + Text' in _pm7.opt.entries[47]
_pm7._opt_change(47, 1); assert _SE.get('marker_level') == 0   # Zyklus Text -> Aus
_SE.set('marker_level', 1)


# Textgroesse: Normal exakt bisher, Gross/Sehr gross waechst kleine
# Schrift voll und Titel nur gedaempft, kein Preset-Reset, bool keine Stufe
_SE.set('text_level', 0)
assert _SE.text_size(13) == 13 and _SE.text_size(44) == 44
_w0 = _UI.font(13).size('Wegweiser')[0]
_h0 = _GM3.text_surf('Bruder liegt', 12).get_height()
_SE.set('text_level', 1)
assert _SE.text_size(13) == 15 and _SE.text_size(20) == 24
assert 44 < _SE.text_size(44) < 52, _SE.text_size(44)   # Titel gedaempft
_SE.set('text_level', 2)
assert _SE.text_size(13) == 18 and _SE.text_size(11) == 15
assert _SE.text_size(118) < 140, _SE.text_size(118)    # Logo sprengt nicht
_SE.apply_graphics_preset('low')
assert _SE.get('text_level') == 2, 'Preset darf Textgroesse nicht zuruecksetzen'
_SE.set('text_level', True); assert _SE.get('text_level') == 2
assert _UI.font(13).size('Wegweiser')[0] > _w0          # Messung waechst mit
assert _GM3.text_surf('Bruder liegt', 12).get_height() > _h0
assert len(_UI._wrap('eins zwei drei vier fuenf sechs sieben', 16, 160)) >= 2
_pm8 = _UI.PauseMenu()
assert 'Textgröße' in _pm8.opt.entries[48] and 'Sehr groß' in _pm8.opt.entries[48]
_pm8._opt_change(48, 1); assert _SE.get('text_level') == 0   # Zyklus -> Normal
assert _SE.text_size(13) == 13 and _UI.font(13).size('Wegweiser')[0] == _w0


# Interaktion Halten/Tippen: Halten exakt bisher, Tippen startet per Druck,
# laeuft ohne Taste weiter, erneuter Druck/Weggehen/Boden bricht ehrlich ab
_SE.set('assist_level', 0); _SE.set('hold_level', 0)
assert _SE.controls()['hold_toggle'] is False
_SE.apply_graphics_preset('low')
assert _SE.get('hold_level') == 0, 'Preset darf Interaktion nicht zuruecksetzen'
_SE.set('hold_level', True); assert _SE.get('hold_level') == 0   # bool ist keine Stufe
class _HoldInp:
    def __init__(self, held=False, pressed=False):
        self.interact = held; self.interact_p = pressed
def _reset_revive():
    _ro.downed = True; _ro.hp = 0.0; _ro.invuln = 0.0
    _rp.x = _rp.y = 0.0; _rp.hold_t = 0.0; _rp.hold_target = None
    _rp.hold_active = False; _rp.prompt = None
    _ga.other = lambda p: _ro
    _ga.pickups = []; _ga.props = []; _ga.active = []
    _ga.world = type('W', (), {'tile': staticmethod(lambda x, y: 0)})()
_reset_revive()
_ga.interact(_rp, _HoldInp(True, True), 1.0)
assert _ro.downed and abs(_rp.hold_t - 1.0) < 1e-9
_ga.interact(_rp, _HoldInp(False, False), 0.1)       # Halten loslassen = Fortschritt weg
assert _ro.downed and _rp.hold_t == 0.0 and not _rp.hold_active
_ga.interact(_rp, _HoldInp(True, True), 2.21)
assert not _ro.downed and abs(_ro.hp - 80.0) < 1e-9  # Halten wie bisher: 2,2 s, 40 %
_SE.set('hold_level', 1)
assert _SE.controls()['hold_toggle'] is True
_reset_revive()
_ga.interact(_rp, _HoldInp(True, True), 0.1)        # einmal tippen startet
assert _rp.hold_active and abs(_rp.hold_t - 0.1) < 1e-9
assert 'erneut drücken bricht ab' in _rp.prompt[4] and _rp.prompt[4].startswith('noch '), _rp.prompt
_ga.interact(_rp, _HoldInp(False, False), 1.0)      # ohne Taste weiter
assert _ro.downed and abs(_rp.hold_t - 1.1) < 1e-9
_ga.interact(_rp, _HoldInp(True, True), 0.1)        # erneut druecken bricht ab
assert _ro.downed and _rp.hold_t == 0.0 and not _rp.hold_active
_ga.interact(_rp, _HoldInp(True, True), 0.1)
_rp.x = 200.0                                       # weggehen bricht ab, kein Fern-Kanal
_ga.interact(_rp, _HoldInp(False, False), 1.0)
assert _ro.downed and _rp.hold_t == 0.0 and not _rp.hold_active
_rp.x = 0.0
_ga.interact(_rp, _HoldInp(True, True), 0.1)
_ga.interact(_rp, _HoldInp(False, False), 2.11)     # Tippen fertig ohne Halten
assert not _ro.downed and abs(_ro.hp - 80.0) < 1e-9 and not _rp.hold_active
# Am Boden laeuft kein angefangener Kanal weiter (echtes Player.update)
_gh, _ph = _BufGame(), _buf_player()
_ph.hold_t = 1.0; _ph.hold_target = ('revive', 1); _ph.hold_active = True
_ph.downed = True; _ph.update(_gh, _inp(), 1/60)
assert _ph.hold_t == 0.0 and _ph.hold_target is None and not _ph.hold_active
_pm9 = _UI.PauseMenu()
assert 'Interaktion' in _pm9.opt.entries[49] and 'Tippen' in _pm9.opt.entries[49]
_pm9._opt_change(49, 1); assert _SE.get('hold_level') == 0   # Zyklus Tippen -> Halten
_pm9.state = 'options'; _pm9.opt_cat = 4; _pm9.opt.sel = 23
_pm9.draw(pygame.Surface((1280, 720)), pygame.Surface((1280, 720)),
          pygame.Surface((1280, 720), pygame.SRCALPHA), 0.0)
assert len(_pm9.opt_rects) == 13                    # 12 Steuerung-Zeilen + Zurueck
assert _pm9.opt_rects[-1].bottom <= 578, _pm9.opt_rects[-1]  # nicht in die Hilfezeile
_SE.set('hold_level', 0)

# HUD-Deckkraft: Normal exakt bisher, nur Panel-Hintergruende leichter,
# Dringendes bleibt stark, Preset/bool ehrlich
_SE.set('hud_level', 0)
assert _SE.access()['hud_alpha'] == 1.0
assert _UI._hud_panel_alpha(165) == 165 and _UI._hud_panel_alpha(205) == 205
_SE.set('hud_level', 2)
assert abs(_SE.access()['hud_alpha'] - 0.42) < 1e-9
assert _UI._hud_panel_alpha(205) == 86          # 205*0.42
assert _UI._hud_panel_alpha(165, True) == 140   # Bruder am Boden: mind. 0.85
_SE.apply_graphics_preset('low')
assert _SE.get('hud_level') == 2, 'Preset darf HUD-Deckkraft nicht zuruecksetzen'
_SE.set('hud_level', True); assert _SE.get('hud_level') == 2   # bool ist keine Stufe
_pm10 = _UI.PauseMenu()
assert 'HUD-Deckkraft' in _pm10.opt.entries[50] and 'Minimal' in _pm10.opt.entries[50]
_pm10._opt_change(50, 1); assert _SE.get('hud_level') == 0   # Zyklus Minimal -> Normal
assert _UI._hud_panel_alpha(205) == 205
_SE.set('hud_level', 0)

# Rolle/Nahkampf/Sprunghieb sichtbar: Abklingzeiten waren bisher unsichtbar
_src_a = open('actors.py', encoding='utf-8').read()
_src_g = open('game.py', encoding='utf-8').read()
assert 'self.dodge_cd = self.dodge_cd_max = cd' in _src_a      # Runner/Mod: echte, kuerzere Zeit
assert "self.melee_cd = self.melee_cd_max = 1.0 / mw['rate']" in _src_a
assert "'dodge': 1.0 if p.dodge_cd <= 0" in _src_g and "'dash_win'" in _src_g
def _hud_px(dodge, melee_cd, dash_win, slot=0):
    surf = pygame.Surface((1280, 720), pygame.SRCALPHA)
    pd = {'name': 'Lemar', 'brother': 'big', 'cls': 'runner', 'color': (0, 220, 255),
          'hp': 80, 'maxhp': 100, 'shield': 0, 'gun': None, 'melee': 'fist', 'gun2': None,
          'item': None, 'ability': 1.0, 'ability_name': 'Dash', 'waerme': 80, 'ram': None,
          'dodge': dodge, 'melee_cd': melee_cd, 'dash_win': dash_win}
    _UI._hud_player(surf, pd, slot, 0.0)
    return surf
_s = _hud_px(1.0, 1.0, 0.0)                      # Rolle bereit: Balken voll + hell
assert _s.get_at((150, 668))[2] > 150 and _s.get_at((150, 668))[2] > _s.get_at((150, 668))[0]
_s = _hud_px(0.5, 1.0, 0.0)                      # halb: links gefuellt, rechts leer
assert _s.get_at((90, 668))[2] > 100 and _s.get_at((180, 668))[2] < 80
_s = _hud_px(0.5, 1.0, 0.0, slot=1)              # gespiegelt: Fuellung von rechts
assert _s.get_at((1280 - 90, 668))[2] > 100 and _s.get_at((1280 - 180, 668))[2] < 80
_s = _hud_px(1.0, 0.0, 0.0)                      # Nahkampf laeuft: Icon oben abgedunkelt
assert sum(_s.get_at((80, 642))[:3]) < 90
_s = _hud_px(1.0, 1.0, 0.4)                      # Sprunghieb-Fenster: Bernstein-Rahmen
assert _s.get_at((80, 638))[0] > 120 and _s.get_at((80, 638))[2] < 90
_s = _hud_px(1.0, 1.0, 0.0)                      # ohne Fenster kein Rahmen
assert not (_s.get_at((80, 638))[0] > 120 and _s.get_at((80, 638))[2] < 90)


# Buff-Restzeit, Saege-Hitze/Sperre, Waffen-Ladung sichtbar (waren unsichtbar)
_src_e = open('events.py', encoding='utf-8').read()
assert 'ITEM_WINE_SECONDS = 20.0' in _src_g and "p.buff_wine = prev['buff_after']" in _src_g
assert 'ITEM_STIM_SECONDS = 15.0' in _src_g and "p.buff_stim = prev['buff_after']" in _src_g
assert "ABILITY_CLOAK_SECONDS = D.BAL['cloak_seconds']" in _src_g and "p.cloak = prev['buff_after']" in _src_g
assert 'WINE_SECONDS, WINE_DMG_MULT = 25, 30.0, 1.4' in _src_e and 'buff_wine_max = WINE_SECONDS' in _src_e  # Barkeeper 30 s, nicht 20er-Balken
assert "'charge': _charge, 'saw': _saw" in _src_g
def _hud2(**kw):
    surf = pygame.Surface((1280, 720), pygame.SRCALPHA)
    pd = {'name': 'Lemar', 'brother': 'big', 'cls': 'runner', 'color': (0, 220, 255),
          'hp': 80, 'maxhp': 100, 'shield': 0, 'gun': 'minigun', 'ammo': 400, 'mag': None,
          'melee': 'chainsaw', 'gun2': None, 'item': None, 'ability': 1.0,
          'ability_name': 'Dash', 'waerme': 80, 'ram': None,
          'dodge': 1.0, 'melee_cd': 1.0, 'dash_win': 0.0,
          'buffs': [('Glühwein', 12, 0.6), ('Stim', 3, 0.2)], 'charge': 0.5,
          'saw': {'heat': 0.5, 'lock': 0.0}}
    pd.update(kw)
    _UI._hud_player(surf, pd, kw.pop('slot', 0) if 'slot' in kw else 0, 0.0)
    return surf
_s = _hud2()
# Buff-Balken in der Namenszeile (y0+21=584): irgendwo Amber/Rot gefuellt
assert any(_s.get_at((x, 585))[0] > 150 for x in range(120, 340)), 'Buff-Balken fehlt'
# Ladung halb: Waffen-Icon unten Cyan-Fuellung, oben nicht
assert _s.get_at((80, 631))[2] > 120 and _s.get_at((80, 631))[2] > _s.get_at((80, 631))[0]
_s0 = _hud2(charge=None)
assert not (_s0.get_at((80, 631))[2] > 120 and _s0.get_at((80, 631))[2] > _s0.get_at((80, 631))[0] + 40)
# Saege-Hitze halb: Nahkampf-Icon unten Orange, oben nicht
assert _s.get_at((80, 664))[0] > 120 and _s.get_at((80, 664))[0] > _s.get_at((80, 664))[2] + 40
# Sperre: rotes X in der Icon-Mitte
_sl = _hud2(saw={'heat': 1.0, 'lock': 0.5})
assert _sl.get_at((88, 655))[0] > 150 and _sl.get_at((88, 655))[2] < 120
# ohne Saege-Zustand kein Orange im Icon-Boden
_sn = _hud2(saw=None)
assert not (_sn.get_at((80, 664))[0] > 120 and _sn.get_at((80, 664))[0] > _sn.get_at((80, 664))[2] + 40)

# Faehigkeit/Nachladen/Schild ehrlich: Restsekunden mit CDR, leerer
# Emitter-Schild mit 8-s-Verzoegerung statt unsichtbar zu verschwinden
class _AbP:
    acd = 14.0; buff_stim = 0.0; waerme_cdr = 1.0
    cdef = {'cd': 14.0}
    def __init__(self, cool=False): self._cool = cool
    def has(self, mod): return mod == 'cool' and self._cool
assert _GM3.ability_seconds(_AbP()) == (14.0, 0.0)
_AbP.acd = 7.0
_s_ab, _f_ab = _GM3.ability_seconds(_AbP())
assert _s_ab == 7.0 and abs(_f_ab - 0.5) < 1e-9
_p_ab = _AbP(cool=True); _p_ab.buff_stim = 5.0      # x1.43 * x2 = x2.86 schneller
_s_ab, _ = _GM3.ability_seconds(_p_ab)
assert abs(_s_ab - 7.0 / 2.86) < 1e-9, _s_ab        # rohes acd wuerde 7 s luegen
_p_ab.waerme_cdr = 0.5                              # Kaelte bremst ehrlich mit
assert abs(_GM3.ability_seconds(_p_ab)[0] - 7.0 / 1.43) < 1e-9
_p_ab.acd = 0.0; assert _GM3.ability_seconds(_p_ab) == (0.0, 1.0)
_p_ab.acd = float('nan'); assert _GM3.ability_seconds(_p_ab) == (0.0, 1.0)
class _ShP:
    shield = 0.0; max_shield = 20.0; last_hit = 0.0
assert _GM3.shield_hud(_ShP(), 3.0) == (0.0, 20.0, 5.0, False)   # 8 s Verzoegerung
assert _GM3.shield_hud(_ShP(), 9.0) == (0.0, 20.0, 0.0, True)    # jetzt laedt er
_ShP.shield = 20.0
assert _GM3.shield_hud(_ShP(), 3.0) == (20.0, 20.0, 0.0, False)  # voll: keine Wartezeit
_ShP.shield = 35.0; _ShP.max_shield = 0.0                        # Schildzelle laedt nie
assert _GM3.shield_hud(_ShP(), 3.0) == (35.0, 0.0, 0.0, False)
_UI._TEXT.clear()
_s = _hud2(shield=0, shield_max=20, shield_delay=5.0, shield_delay_frac=0.375,
           ability=0.5, ability_s=2.2, mag=0, magsize=120, reload=0.5, reload_s=1.1)
_keys = [k[0] for k in _UI._TEXT]
assert any('Schild 5s' in k for k in _keys), _keys
assert any(k.endswith('· 3s') for k in _keys), _keys             # Faehigkeit aufgerundet
assert '1,1s' in _keys, _keys                                    # Nachladen deutsch
# Leerer Schild: Spur sichtbar (dunkelblau), Warte-Fortschritt weiss darin
def _is_track(px):
    return px[0] < 60 and px[1] < 90 and px[2] > 90
assert _is_track(_s.get_at((120, 591))), _s.get_at((120, 591))
assert sum(_s.get_at((80, 592))[:3]) > 600, _s.get_at((80, 592))
_s0 = _hud2(shield=0, shield_max=0)
assert not _is_track(_s0.get_at((120, 591)))  # ohne Emitter keine Spur

# Fahndung ehrlich: Verdacht vor Stern 1, Heat-Band statt /80-Balken, echte Sekunden
import events as _EV
assert _EV.wanted_hud(0, 0.0, 0.0, False) is None
_v = _EV.wanted_hud(0, 1.0, 0.0, False)
assert _v['suspicion'] and _v['status'] == 'VERDACHT' and abs(_v['progress'] - 0.5) < 1e-9, _v
_w = _EV.wanted_hud(2, 7.0, 31.2, False)          # Band 5..9: halb zum 3. Stern
assert abs(_w['progress'] - 0.5) < 1e-9 and _w['drop_s'] == 32, _w
assert 'Stern fällt in 32s' in _w['detail'] and '50%' in _w['detail'], _w
_seen = _EV.wanted_hud(2, 7.0, 31.2, True)        # gesehen: Zeit wird aufgefrischt, kein Countdown
assert _seen['drop_s'] is None and _seen['frozen'] and 'läuft nicht ab' in _seen['detail'], _seen
_max = _EV.wanted_hud(6, 32.0, 35.0, False)
assert _max['progress'] == 1.0 and _max['drop_s'] is None and 'MAXTAC' in _max['status'], _max
assert _EV.wanted_hud(5, 20.0, 35.0, False)['drop_s'] is None   # Position immer bekannt
_nan = _EV.wanted_hud(float('nan'), float('inf'), float('nan'), False)
assert _nan is None or _nan['stars'] == 0, _nan
_r = _EV.wanted_hud(1, 2.0, 40.0, False, ['Zivilist getroffen', 10.0], now=3.0)
assert _r['reason'] == 'Zivilist getroffen'
assert _EV.wanted_hud(1, 2.0, 40.0, False, ['alt', 2.0], now=3.0)['reason'] is None
# Panel-Pixel: halb voller Balken orange, dahinter Spur; ohne Fahndung nichts
_gl = pygame.Surface((1280, 720), pygame.SRCALPHA)
assert _EV.draw_wanted(_gl, 1280, _w) is True
_px = _gl.get_at((1280 - 310 + 10 + 40, 74 + 33))     # im gefuellten Teil (280 breit, halb = 140)
assert _px[0] > 200 and 120 < _px[1] < 220, _px
_px2 = _gl.get_at((1280 - 310 + 10 + 200, 74 + 33))   # hinter der Fuellung: Spur
assert _px2[0] < 90, _px2
_gl2 = pygame.Surface((1280, 720), pygame.SRCALPHA)
assert _EV.draw_wanted(_gl2, 1280, None) is False
assert _gl2.get_at((1100, 80))[3] == 0
_gl3 = pygame.Surface((640, 720), pygame.SRCALPHA)    # Split-Haelfte: Panel passt hinein
assert _EV.draw_wanted(_gl3, 640, _v) is True
assert _gl3.get_at((640 - 310 + 5, 74 + 5))[3] > 150

# Trace ehrlich: Risiko im Prompt enthaelt Trace, Panel zeigt Sperre/Wirkungen mit Restzeit
assert _EV.trace_hud(0.0) is None
assert _EV.trace_hud(float('nan'), float('inf')) is None
_th = _EV.trace_hud(42.0, sensor_blind_t=12.2, blackout_t=3.1)
assert _th['status'] == 'TRACE 42%' and abs(_th['risk_add'] - 8.4) < 1e-9, _th
assert '+9% Risiko' in _th['lines'][0] and 'spätestens 30s' in _th['lines'][1], _th
assert 'Sensoren blind: noch 13s' in _th['lines'] and 'Stromausfall: noch 4s' in _th['lines'], _th
_lock = _EV.trace_hud(80.0, hack_cd=5.0, hack_lock_t=17.2)
assert _lock['locked'] and _lock['status'] == 'HACK GESPERRT · 18s', _lock
_cd = _EV.trace_hud(0.0, hack_cd=6.2, decoy_t=9.0)
assert _cd['status'] == 'HACK BEREIT IN 7s' and 'Falsches Signal: noch 9s' in _cd['lines'], _cd
assert _EV.trace_risk_add(1000.0) == 20.0 and _EV.trace_risk_add(-5.0) == 0.0
# Echte Rechnung: Basis 18 (blind, kein Hacker/Solo/Bruder nah) + Trace 50*0,2 = 28
_ev = _EV.Events.__new__(_EV.Events)
_ev.stars, _ev.fortresses, _ev.trace = 0, [], 50.0
_ev.g = type('G', (), {'solo': False, 'players': []})()
_hp = type('P', (), {'cls': 'medic', 'x': 0.0, 'y': 0.0})()
assert _ev.hack_risk(_hp, _EV.Events.HACK_MODES[0]) == 18
assert _ev.hack_risk_effective(_hp, _EV.Events.HACK_MODES[0]) == 28.0
assert _ev.hack_risk_text(_hp, _EV.Events.HACK_MODES[0]) == 'Risiko 28% (davon +10 Trace)'
_ev.trace = 100.0
assert _ev.hack_risk_effective(_hp, _EV.Events.HACK_MODES[5]) == 62.0   # 42 + 20, unter Kappe
_ev.stars = 6
assert _ev.hack_risk_effective(_hp, _EV.Events.HACK_MODES[5]) == 75.0   # Kappe ehrlich
# Panel-Pixel: halb voller Trace-Balken lila, dahinter Spur; ohne Trace nichts
_gl4 = pygame.Surface((1280, 720), pygame.SRCALPHA)
assert _EV.draw_trace(_gl4, 1280, _EV.trace_hud(50.0), top=74) is True
_px = _gl4.get_at((1280 - 310 + 10 + 40, 74 + 31))
assert _px[0] > 140 and _px[2] >= 200, _px
_px2 = _gl4.get_at((1280 - 310 + 10 + 220, 74 + 31))
assert _px2[0] < 90, _px2
_gl5 = pygame.Surface((1280, 720), pygame.SRCALPHA)
assert _EV.draw_trace(_gl5, 1280, None) is False
assert _gl5.get_at((1100, 80))[3] == 0
_gl6 = pygame.Surface((640, 720), pygame.SRCALPHA)    # Split-Haelfte
assert _EV.draw_trace(_gl6, 640, _lock, top=180) is True
assert _gl6.get_at((640 - 310 + 5, 180 + 5))[3] > 150

# Netzlaeufer-Zielvorschau: F nicht mehr blind druecken. Dieselbe Zielwahl
# wie quickhack(), aber Vorschau verbraucht nichts und nennt Preis/Folge.
assert GM.format_ram(2.6) == '2,6' and GM.format_ram(10.0) == '10' and GM.format_ram(float('nan')) == '0'
_cam, _gen, _vend = QHProp('camera', 120), QHProp('generator', 260, tag='gen'), QHProp('vending', -100)
_g = qh_game([_cam, _gen, _vend], missions=[{'tag': 'gen', 'done': False}]); _pl = QHP(mode=2); _pl.acd = 0.0
_pv = _g.quickhack_preview(_pl)
assert _pv['state'] == 'ready' and _pv['label'] == 'Kamera' and _pv['cost'] == 2, _pv
assert _pv['effect'] == 'durchgebrannt' and abs(_pv['trace_add'] - 3.24) < 1e-9, _pv
assert not _pv['alarm'] and not _pv['counter'] and _pl.ram == 10.0 and _g.events.trace == 0.0 and not _g.calls
assert _g.quickhack(_pl) and ('hurt_prop', 'camera', 12, 'hack') in _g.calls  # Vorschau = echtes Ziel
assert any('Trace +3,2' in c[1] for c in _g.calls if c[0] == 'float'), _g.calls
# Zu wenig RAM: ehrlich 2,6 statt gerundet 3, Fehlbetrag und kein Verbrauch
_safe = QHProp('safe', 180, tag='safe'); _g = qh_game([_safe]); _pl = QHP(mode=3, ram=2.6); _pl.acd = 0.0
_pv = _g.quickhack_preview(_pl)
assert _pv['state'] == 'unaffordable' and _pv['cost'] == 3 and abs(_pv['missing'] - 0.4) < 1e-9, _pv
assert _pl.ram == 2.6 and not _safe.used and _g.events.trace == 0.0
assert not _g.quickhack(_pl) and any('2,6/10' in c[1] for c in _g.calls if c[0] == 'float'), _g.calls
# Kein Ziel / keine Sichtlinie: kein erfundenes Ziel in der Vorschau
_g = qh_game([QHProp('vending', -100)]); _pl = QHP(mode=0); _pl.acd = 0.0
assert _g.quickhack_preview(_pl)['state'] == 'no_target'
_g = qh_game([QHProp('generator', 220)]); _g.world.blocked = True
assert _g.quickhack_preview(_pl)['state'] == 'no_target'
# Alarm + Gegenhack vor dem Druck: Mainframe-Uebernahme mit Wache in der Naehe
_mf = QHProp('mainframe', 220, tag='mf'); _guard = QHNPC(x=300)
_g = qh_game([_mf], npcs=[_guard], missions=[{'tag': 'mf', 'done': False}]); _pl = QHP(mode=0); _pl.acd = 0.0
_pv = _g.quickhack_preview(_pl)
assert _pv['label'] == 'Mainframe' and _pv['cost'] == 6 and _pv['alarm'] and _pv['counter'], _pv
assert abs(_pv['trace_add'] - 13.2) < 1e-9 and 'Alarm' in _pv['effect'], _pv
# Wirkungs-Texte folgen den echten Zweigen (Loot schon weg, Generator-Credits je Ebene)
_term = QHProp('terminal', 100); _term.hack_looted = True
assert GM.quickhack_effect('terminal', _term, 0, 3) == ('Sicherheit 30 s aus', False, False)
assert GM.quickhack_effect('generator', QHProp('generator', 100), 0, 3)[0] == '60 s aus + 32 Cr umgeleitet (nur einmal)'
assert GM.quickhack_effect('npc', QHNPC(kind='drone', body='robot'), 0)[0].startswith('übernommen')
assert GM.quickhack_effect('npc', QHNPC(boss=True), 3)[0] == '2 s Systemreset'
assert GM.quickhack_effect('safe', QHProp('safe', 100), 1) == ('öffnet den Safe + Alarm', True, False)
# Welt-Klammer: lila Zielklammer + Platte; im Split nur in der Hacker-Haelfte
_g = qh_game([QHProp('camera', 120)]); _pl = QHP(mode=2); _pl.acd = 0.0
_pl.idx, _pl.downed = 0, False
_g.players, _g.split, _g.time, _g.total_time = [_pl], False, 0.0, 0.0
_view = type('V', (), {'camx': -400.0, 'camy': -300.0, 'z': 1.0, 'sox': 0, 'vw': 1280, 'vh': 720, 'vid': 0})()
_surf = pygame.Surface((1280, 720), pygame.SRCALPHA)
assert _g.draw_quickhack_preview(_view, _surf) is True
assert any(_surf.get_at((x, y))[0] > 140 and _surf.get_at((x, y))[2] > 170
           for x in range(430, 620) for y in range(160, 330)), 'Zielklammer fehlt'
_g.split = True; _view.vid = 1
_surf2 = pygame.Surface((1280, 720), pygame.SRCALPHA)
assert _g.draw_quickhack_preview(_view, _surf2) is False
assert _surf2.get_at((520, 256))[3] == 0
# HUD-RAM: Kosten-Segment weiss bei bezahlbar, Fehlendes Bernstein, auch gespiegelt
_s = _hud2(cls='hacker', ram=10.0, ability_name='Überhitzung · RAM 10',
           quickhack={'state': 'ready', 'cost': 2, 'affordable': True})
assert sum(_s.get_at((325, 672))[:3]) > 650, _s.get_at((325, 672))
_s = _hud2(cls='hacker', ram=2.6, ability_name='Systemreset · RAM 2,6',
           quickhack={'state': 'unaffordable', 'cost': 3, 'affordable': False})
_px = _s.get_at((246, 672)); assert _px[0] > 200 and 140 < _px[1] < 230 and _px[2] < 150, _px
_s = _hud2(cls='hacker', ram=10.0, ability_name='Überhitzung · RAM 10', slot=1,
           quickhack={'state': 'ready', 'cost': 2, 'affordable': True})
assert sum(_s.get_at((940, 672))[:3]) > 650, _s.get_at((940, 672))


# Waerme ehrlich: Wert/Stufe/Trend/Prognose/Wirkung statt 3-px-Balken ohne Zahl
_wh = S.waerme_hud(82.0, -0.28, '', 71.0)
assert (_wh['value'], _wh['label'], _wh['trend']) == (82, 'warm', -1), _wh
assert _wh['next_label'] == 'kühl' and _wh['next_s'] == 43, _wh   # ceil(12/0.28)
assert _wh['cdr_pct'] == 18 and _wh['tempo_pct'] == 0 and _wh['stadt'] == 71, _wh
_wh = S.waerme_hud(30.0, -0.5)
assert _wh['label'] == 'kalt' and _wh['next_label'] == 'erfroren' and _wh['next_s'] == 24, _wh
assert (_wh['tempo_pct'], _wh['cdr_pct']) == (-6, -10), _wh
_wh = S.waerme_hud(10.0, 3.0, 'Markt-Tee', 71.0)
assert _wh['label'] == 'erfroren' and _wh['next_label'] == 'kalt' and _wh['next_s'] == 3, _wh
assert _wh['quelle'] == 'Markt-Tee' and (_wh['tempo_pct'], _wh['cdr_pct']) == (-14, -22), _wh
_wh = S.waerme_hud(45.0, 0.0, 'Markt-Tee')      # kein Trend: keine Prognose, keine Quelle
assert _wh['trend'] == 0 and _wh['next_label'] is None and _wh['quelle'] == '', _wh
assert S.waerme_hud(float('nan'), float('inf'))['value'] == 82
assert S.waerme_hud(70.0)['label'] == 'warm' and S.waerme_hud(69.9)['label'] == 'kühl'
assert S.waerme_hud(18.0)['label'] == 'kalt' and S.waerme_hud(17.9)['label'] == 'erfroren'
assert 'pl.waerme_rate = rate' in open('stadtleben.py', encoding='utf-8').read()
assert "'waerme_info': _wh" in open('game.py', encoding='utf-8').read()
# Zeile im Panel: Text vorhanden, Schwellen-Strich weiss, gespiegelt ebenso
_UI._TEXT.clear()
_s = _hud2(waerme=30.0, waerme_info=S.waerme_hud(30.0, -0.5, '', 71.0))
_keys = [k[0] for k in _UI._TEXT]
assert any(k.startswith('Wärme 30 kalt') and 'erfroren in 24s' in k for k in _keys), _keys
assert sum(_s.get_at((12 + 196 + int(138 * 40 / 100.0), 668))[:3]) > 600  # 40er-Strich
_s = _hud2(waerme=30.0, waerme_info=S.waerme_hud(30.0, -0.5, '', 71.0), slot=1)
assert sum(_s.get_at((1280 - 12 - 196 - 138 + (138 - int(138 * 40 / 100.0)), 668))[:3]) > 600
# Am Boden bleibt die Waerme-Zeile sichtbar (dort kuehlt man schneller aus)
_UI._TEXT.clear()
_s = _hud2(downed=True, solo=False, waerme=25.0,
           waerme_info=S.waerme_hud(25.0, -0.8, '', 40.0))
assert any(k.startswith('Wärme 25 kalt') for k in [k[0] for k in _UI._TEXT])

# Aufhelfen ehrlich: Bodenlage sagt, was als Naechstes passiert, statt
# leerem Balken und 'Bruder muss helfen!', wenn beide liegen
class _DownP:
    def __init__(self, name, x=0.0, downed=False, cls='gunner'):
        self.name, self.x, self.y = name, x, 0.0
        self.downed, self.cls = downed, cls
        self.hold_t, self.hold_target = 0.0, None
class _DownG:
    def __init__(self, players, **kw):
        self.players = players
        self.revive_all_t, self.continues = 0.0, 0
        self.floor, self.setbacks = 3, 0
        for k, v in kw.items():
            setattr(self, k, v)
_dp, _do = _DownP('Lian', 0.0, downed=True), _DownP('Lemar', 20 * _GM3.T)
_dg = _DownG([_dp, _do])
assert _GM3.downed_hud(_dg, _do) is None                      # steht: kein Panel
_di = _GM3.downed_hud(_dg, _dp)
assert _di['state'] == 'brother' and _di['dist_m'] == 20 and _di['frac'] == 0.0, _di
assert '20m weg' in _di['line'] and '2.2s' in _di['line'], _di
_do.x = 30.0
_di = _GM3.downed_hud(_dg, _dp)
assert 'ist da' in _di['line'] and not _di['holding'], _di
_do.hold_target, _do.hold_t = ('revive', id(_dp)), 1.1
_di = _GM3.downed_hud(_dg, _dp)
assert _di['holding'] and abs(_di['frac'] - 0.5) < 1e-9, _di
assert abs(_di['seconds'] - 1.1) < 1e-9 and 'hilft auf' in _di['line'], _di
assert _GM3.revive_hold_seconds(_DownP('M', cls='medic')) == 1.1
assert _GM3.revive_hold_seconds(_DownP('G')) == 2.2
# beide liegen: Chip/Setback/Schluss mit Sekunden statt Bruder-Luege
_do.downed = True
_di = _GM3.downed_hud(_DownG([_dp, _do], revive_all_t=0.8, continues=2), _dp)
assert _di['state'] == 'chip' and abs(_di['frac'] - 0.5) < 1e-9, _di
assert abs(_di['seconds'] - 0.8) < 1e-9 and 'noch 1 übrig' in _di['line'], _di
assert _di['hp_frac'] == 0.7 and 'Bruder' not in _di['title'], _di
_di = _GM3.downed_hud(_DownG([_dp, _do], floor=3, setbacks=0), _dp)
assert _di['state'] == 'setback' and _di['hp_frac'] == 0.6, _di
assert 'Ebene zurück' in _di['line'] and 'halbe Credits' in _di['line'], _di
_di = _GM3.downed_hud(_DownG([_dp, _do], floor=1), _dp)
assert _di['state'] == 'gameover' and _di['hp_frac'] is None, _di
_di = _GM3.downed_hud(_DownG([_dp, _do], floor=5, setbacks=2), _dp)
assert _di['state'] == 'gameover', _di                          # Setbacks aufgebraucht
_di = _GM3.downed_hud(_DownG([_dp, _do], revive_all_t=float('nan'), continues=1), _dp)
assert abs(_di['seconds'] - 1.6) < 1e-9 and _di['frac'] == 0.0, _di
assert 'revive_hold_seconds(p)' in open('game.py', encoding='utf-8').read()
assert "'downed_info': _di" in open('game.py', encoding='utf-8').read()
# Panel: Zeile + Leben-% als Text, Balken halb rot, gespiegelt von rechts
_UI._TEXT.clear()
_di = {'state': 'brother', 'frac': 0.5, 'seconds': 1.1, 'holding': True,
       'title': 'AM BODEN - Bruder muss helfen!',
       'line': 'Lemar hilft auf · noch 1.1s', 'hp_frac': 0.4, 'dist_m': 1}
_s = _hud2(downed=True, downed_info=_di, revive_frac=0.5)
_keys = [k[0] for k in _UI._TEXT]
assert 'Lemar hilft auf · noch 1.1s' in _keys and '40% Leben' in _keys, _keys
assert _s.get_at((100, 628))[0] > 180 and _s.get_at((300, 628))[0] < 120
_s = _hud2(downed=True, downed_info=_di, revive_frac=0.5, slot=1)
assert _s.get_at((1200, 628))[0] > 180 and _s.get_at((950, 628))[0] < 120

# Boss ehrlich: Zahlen, Schild, wartende Schwellen, Wut, Angriff/Erholung
import actors as _ACT
assert _ACT.boss_summon_plan('krampus') == (1, 2)
assert _ACT.boss_summon_plan('nikolaus') == (2, 3)
assert _ACT.boss_summon_threshold('krampus', 0) == 0.5
assert abs(_ACT.boss_summon_threshold('nikolaus', 0) - 2 / 3) < 1e-9
assert abs(_ACT.boss_summon_threshold('nikolaus', 1) - 1 / 3) < 1e-9
assert _ACT.boss_summon_threshold('nikolaus', 2) is None
assert 'boss_summon_threshold(self.kind, self.b_summons)' in open('actors.py', encoding='utf-8').read()
assert 'frac < BOSS_RAGE_FRAC' in open('actors.py', encoding='utf-8').read()
class _Boss:
    def __init__(self, kind='nikolaus', hp=800.0, **kw):
        self.kind, self.name = kind, 'N.I.K.O.L.A.U.S.' if kind == 'nikolaus' else 'K.R.A.M.P.U.S.'
        self.hp, self.maxhp = hp, 1000.0
        self.aggro, self.dead, self.boss = True, False, True
        self.faction, self.state = 'corp', 'combat'
        self.b_mode, self.b_timer, self.b_rest, self.b_t = None, 0.0, 0.0, 0.0
        self.b_summons, self.b_p3, self.b_guard = 0, False, []
        self.stun, self.stun_free = 0.0, -9.0
        for k, v in kw.items(): setattr(self, k, v)
class _BossG:
    time = 20.0
    def __init__(self, boss, adds=0):
        self.boss = boss
        self.active = [type('A', (), {'dead': False, 'boss': False,
                                      'state': 'combat', 'faction': 'corp'})()
                       for _ in range(adds)]
_bh = _GM3.boss_hud(_BossG(_Boss(hp=800)))
assert _bh['hp_text'] == '800/1000 · 80%' and 'Beschwörung unter 66,7%' in _bh['next'], _bh
assert [t['kind'] for t in _bh['thresholds']] == ['summon', 'summon', 'rage', 'phase3']
_bh = _GM3.boss_hud(_BossG(_Boss(hp=660, b_mode='laser', b_timer=0.4)))
assert _bh['summon_pending'] and 'Laser in 0.5s' in _bh['line'], _bh
assert 'Beschwörung wartet: Angriff endet erst' in _bh['next'], _bh
_bh = _GM3.boss_hud(_BossG(_Boss(hp=660), adds=4))
assert 'Beschwörung wartet: 4 Helfer aktiv' in _bh['next'], _bh
_bh = _GM3.boss_hud(_BossG(_Boss(hp=660), adds=3))
assert 'Beschwörung steht an: +3 Helfer' in _bh['next'], _bh
_bh = _GM3.boss_hud(_BossG(_Boss(kind='krampus', hp=500)))
assert not _bh['summon_pending'] and 'Beschwörung unter 50%' in _bh['next'], _bh  # strikt <
_bh = _GM3.boss_hud(_BossG(_Boss(hp=390, b_summons=1, b_rest=1.4)))
assert _bh['rage'] and 'Erholung 1.4s' in _bh['line'], _bh
assert 'Wut: +20% Schaden' in _bh['next'] and 'Phase 3 unter 35%' in _bh['next'], _bh
_guard = type('Q', (), {'dead': False, 'faction': 'corp'})()
_bh = _GM3.boss_hud(_BossG(_Boss(hp=300, b_summons=2, b_p3=True,
                                 b_guard=[_guard, _guard])))
assert _bh['state'] == 'guard' and '2 Wichtel' in _bh['line'] and 'nur 30%' in _bh['line'], _bh
assert 'DoT wirkt voll' in _bh['next'] and 'Wut: +20%' in _bh['next'], _bh
_bh = _GM3.boss_hud(_BossG(_Boss(hp=340, b_summons=1, b_mode='volley', b_timer=1.0)))
assert _bh['phase3_pending'] and 'Kugelring läuft' in _bh['line'], _bh
assert 'Phase 3 steht an' in _bh['next'], _bh
_bh = _GM3.boss_hud(_BossG(_Boss(hp=float('nan'), stun=0.4, stun_free=29.4)))
assert _bh['hp'] == 0.0 and 'Betäubt noch 0.4s' in _bh['line'], _bh
_bh = _GM3.boss_hud(_BossG(_Boss(hp=700, stun_free=25.0)))
assert 'Stun-immun 5s' in _bh['next'], _bh
assert _GM3.boss_hud(_BossG(_Boss(hp=700, aggro=False))) is None
assert "'boss': boss" in open('game.py', encoding='utf-8').read()
assert 'boss = boss_hud(self)' in open('game.py', encoding='utf-8').read()
# Panel: Zahlen/Zustand/naechste Schwelle als Text, Schwellen-Formen als Pixel
def _boss_surf(split=False):
    surf = pygame.Surface((1280, 720), pygame.SRCALPHA)
    boss = _GM3.boss_hud(_BossG(_Boss(hp=800, b_rest=1.4)))
    hud = {'players': [], 'missions': [], 'exit_open': False, 'district': 'Neustadt',
           'floor': 5, 'level_name': 'Test', 'credits': 0, 'continues': 2,
           'boss': boss, 'messages': [], 'captions': [], 'split': split,
           'banner': None, 'seat': (0, 1), 'fade': {}, 'pcolors': []}
    _UI._TEXT.clear()
    _UI.draw_hud(surf, hud, 0.0)
    return surf, [k[0] for k in _UI._TEXT]
_s, _keys = _boss_surf()
assert '800/1000 · 80%' in _keys and any('Erholung 1.4s' in k for k in _keys), _keys
assert any('Beschwörung unter 66,7%' in k for k in _keys), _keys
assert _s.get_at((380 + int(520 * 2 / 3), 85))[0] > 200       # Beschwoerungs-Raute
assert _s.get_at((380 + int(520 * 0.4), 78))[0] > 200         # Wut-Strich
assert _s.get_at((380 + int(520 * 0.35), 78))[2] > 200        # Phase-3-Schild
_s, _keys = _boss_surf(split=True)
assert '800/1000 · 80%' in _keys
assert _s.get_at((334 + int(290 * 2 / 3), 85))[0] > 200


# Auftrag/Aufzug ehrlich: Fortschritt, Entfernung, Belohnung, Scheitern
class _MP:
    def __init__(self, name, x, y, downed=False):
        self.name, self.x, self.y, self.downed = name, x, y, downed
class _MO:
    def __init__(self, tag, x, y, kind='', hp=50.0, maxhp=100.0, **kw):
        self.tag, self.x, self.y, self.kind = tag, x, y, kind
        self.hp, self.maxhp, self.dead, self.used = hp, maxhp, False, False
        self.faction, self.follow = 'corp', None
        for k, v in kw.items(): setattr(self, k, v)
class _MG:
    def __init__(self, missions, npcs=(), props=(), players=None, **kw):
        self.missions, self.npcs, self.props = missions, list(npcs), list(props)
        self.players = players or [_MP('Lemar', 0, 0), _MP('Lian', 48, 0)]
        self.exit, self.exit_open, self.exit_t = (960.0, 0.0), False, 0.0
        for k, v in kw.items(): setattr(self, k, v)
_mh = _GM3.mission_hud(_MG(
    [{'type': 'destroy', 'tag': 1, 'title': 'Generatoren', 'desc': 'Weg', 'done': False},
     {'type': 'rescue', 'tag': 2, 'title': 'Geisel', 'desc': '', 'done': False},
     {'type': 'steal', 'tag': 3, 'title': 'Safe', 'desc': '', 'done': True,
      'approach': 'leise', 'reward': 45}],
    npcs=[_MO(2, 480, 0, 'hostage', hp=25, maxhp=50)],
    props=[_MO(1, 480, 0, 'generator', hp=65), _MO(1, 576, 0, 'generator', hp=0, dead=True),
           _MO(3, 100, 0, 'safe', used=True)]))
assert _mh['missions'][0]['detail'] == 'Generatoren 1/2 · Hülle 25%', _mh
assert _mh['missions'][0]['dist_m'] == 9, _mh       # naechster Bruder, nicht Bildmitte
assert _mh['missions'][0]['reward_text'] == '25–45 Cr', _mh
assert 'Geisel wartet · Leben 50%' == _mh['missions'][1]['detail'], _mh
assert _mh['missions'][2]['reward_text'] == '+45 Cr · leise', _mh
assert _mh['exit']['line'] == 'Aufzug zu · noch 2 Aufträge offen', _mh
# Tote Geisel ist Scheitern, nie Erfolg mit sozialer Heilung/Belohnung.
_g = _stub_game(); _m = {'title': 'Geisel', 'type': 'rescue', 'tag': 7, 'done': False}
_g.missions = [_m]; _g.credits = 100; _g.alarm = 9.0
_g.npcs = [_MO(7, 0, 0, 'hostage', hp=0, dead=True)]
_opened = []; _g.all_done = lambda: _opened.append(True)
_g.check_missions()
assert _m['done'] and _m['failed'] and _m['reward'] == 0, _m
assert _g.credits == 100 and _g.alarm == 9.0 and _g.approach_counts == {}, _g.credits
assert _opened == [True]      # kein Softlock: Aufzug oeffnet trotzdem
_mh = _GM3.mission_hud(_MG([_m], npcs=_g.npcs, exit_open=True))
assert _mh['missions'][0]['state'] == 'failed', _mh
assert _mh['missions'][0]['detail'] == 'Geisel ist tot', _mh
assert _mh['exit']['failed_count'] == 1, _mh
# Aufzug: fernster Bruder, liegender Bruder, echte Abfahrtszeit.
_mh = _GM3.mission_hud(_MG([], players=[_MP('Lemar', 960, 0), _MP('Lian', 480, 0)],
                           exit_open=True))
assert _mh['exit']['line'] == 'Aufzug offen · fernster Bruder 10m · 1/2 da', _mh
_mh = _GM3.mission_hud(_MG([], players=[_MP('Lemar', 960, 0),
                                        _MP('Lian', 480, 0, downed=True)],
                           exit_open=True))
assert _mh['exit']['line'] == 'Aufzug offen · erst Lian aufhelfen', _mh
_mh = _GM3.mission_hud(_MG([], players=[_MP('Lemar', 960, 0), _MP('Lian', 990, 0)],
                           exit_open=True, exit_t=0.6))
assert _mh['exit']['holding'] and abs(_mh['exit']['seconds'] - 0.6) < 1e-9, _mh
assert _mh['exit']['line'] == 'Aufzug fährt in 0.6s · beide da', _mh
assert abs(_mh['exit']['frac'] - 0.5) < 1e-9, _mh
assert 'EXIT_RADIUS' in open('game.py', encoding='utf-8').read()
assert "'mission_exit': None if _bigmap else _mh['exit']" in open('game.py', encoding='utf-8').read()
# Panel: Wahrheitszeilen + Aufzug-Fusszeile als Text, X und Abfahrtsbalken als Pixel.
def _mission_surf():
    surf = pygame.Surface((1280, 720), pygame.SRCALPHA)
    mh = _GM3.mission_hud(_MG(
        [{'type': 'destroy', 'tag': 1, 'title': 'Generatoren', 'desc': 'Fässer helfen.', 'done': False},
         {'type': 'rescue', 'tag': 2, 'title': 'Geisel', 'desc': '', 'done': True, 'failed': True}],
        npcs=[_MO(2, 480, 0, 'hostage', hp=0, dead=True)],
        props=[_MO(1, 480, 0, 'generator', hp=65, disabled=19.2),
               _MO(1, 576, 0, 'generator', hp=0, dead=True)],
        players=[_MP('Lemar', 960, 0), _MP('Lian', 990, 0)],
        exit_open=True, exit_t=0.6))
    hud = {'players': [], 'missions': mh['missions'], 'mission_exit': mh['exit'],
           'exit_open': True, 'district': 'Neustadt', 'floor': 3,
           'level_name': 'Test', 'credits': 0, 'continues': 2, 'boss': None,
           'messages': [], 'captions': [], 'split': False, 'banner': None,
           'seat': (0, 1), 'fade': {}, 'pcolors': []}
    _UI._TEXT.clear(); _UI.draw_hud(surf, hud, 0.0)
    return surf, [k[0] for k in _UI._TEXT]
_s, _keys = _mission_surf()
assert any('Generatoren 1/2' in k and 'aus 20s' in k and '25–45 Cr' in k
           for k in _keys), _keys
assert all(_UI._TEXT[k].get_width() <= 298 for k in _UI._TEXT
           if 'Generatoren 1/2' in k[0]), 'Detailzeile wird abgeschnitten'
assert any('Geisel ist tot' in k and '0 Cr' in k for k in _keys), _keys
assert 'Aufzug fährt in 0.6s · beide da' in _keys, _keys
assert _s.get_at((24, 76))[0] > 120                  # rotes X-Kaestchen
assert _s.get_at((60, 134))[1] > 180                 # Abfahrtsbalken halb


# Interaktions-Prompt ehrlich: Kosten/Folge/Dauer/Tausch vor dem Druck.
class _IP:
    def __init__(self, cls='runner', items=None, guns=None, melee='fist', mods=(), name='Lian'):
        self.cls, self.items = cls, items or {}
        self.guns = guns if guns is not None else [{'key': 'pistol', 'ammo': 40}]
        self.gi, self.melee, self.mods, self.name = 0, melee, list(mods), name
class _IG:
    credits = 20; n_players = 2
_ig = _IG()
_d = _GM3.interact_desc(_ig, _IP(), 'prop', _MO(0,0,0,'safe'), 'Safe knacken (laut!)', 5.0)
assert 'ALARM' in _d and '25-50 Cr' in _d and 'Dauer 5,0 s' in _d, _d
_d = _GM3.interact_desc(_ig, _IP('hacker'), 'prop', _MO(0,0,0,'safe'), 'Safe hacken', 0.4)
assert 'leise' in _d and 'ALARM' not in _d, _d
_d = _GM3.interact_desc(_ig, _IP(items={'keycard': 2}), 'door', (1, 2), 'Mit Schlüsselkarte öffnen', 0)
assert 'verbraucht 1 Schluesselkarte (hast 2)' in _d, _d
_d = _GM3.interact_desc(_ig, _IP(), 'prop', _MO(0,0,0,'atm'), 'Geldautomat aufbrechen (Verbrechen!)', 3.0)
assert 'VERBRECHEN' in _d and '28 Cr' in _d, _d
_d = _GM3.interact_desc(_ig, _IP('hacker'), 'prop', _MO(0,0,0,'atm'), 'Geldautomat hacken', 0.4)
assert '45 Cr' in _d and 'VERBRECHEN' not in _d, _d
_d = _GM3.interact_desc(_ig, _IP(), 'prop', _MO(0,0,0,'vending'), 'Automat (15 Cr)', 0)
assert '25% leer' in _d and 'hast 20 Cr' in _d, _d
_ig.credits = 5
_d = _GM3.interact_desc(_ig, _IP(), 'prop', _MO(0,0,0,'vending'), 'Automat (15 Cr)', 0)
assert 'fehlen 10 Cr' in _d, _d
_d = _GM3.interact_desc(_ig, _IP(), 'npc', _MO(0,0,0,'hobo'), '10 Credits spenden', 0)
assert 'fehlen 5 Cr' in _d, _d
_ig.credits = 100
_d = _GM3.interact_desc(_ig, _IP(items={'cookie': 1}), 'npc', _MO(0,0,0,'reindeer'), 'Lebkuchen füttern', 0)
assert 'Rudi kaempft mit' in _d, _d
_d = _GM3.interact_desc(_ig, _IP(), 'npc', _MO(0,0,0,'reindeer'), 'Streicheln', 0)
assert 'passiert nichts' in _d, _d
# Pickup: Preis-Luecke, Waffen-Tausch, gleiche Waffe, Doppel-Mod, Bestand.
_d = _GM3.pickup_truth(_ig, _IP(), {'kind': 'medkit', 'price': 130, 'ammo': None})
assert 'fehlen 30 Cr (hast 100)' in _d, _d
_ip = _IP(guns=[{'key': 'pistol', 'ammo': 40}, {'key': 'smg', 'ammo': 90}])
_d = _GM3.pickup_truth(_ig, _ip, {'kind': 'rifle', 'price': 0, 'ammo': 30})
assert 'tauscht gegen' in _d and '30 Schuss' in _d, _d
_d = _GM3.pickup_truth(_ig, _ip, {'kind': 'pistol', 'price': 0, 'ammo': 24})
assert 'gleiche Waffe: +24 Munition' in _d, _d
_d = _GM3.pickup_truth(_ig, _IP(mods=['hp']), {'kind': 'mod', 'mod': 'hp', 'price': 0, 'ammo': None})
assert 'zufaelliger anderer Mod' in _d, _d
_d = _GM3.pickup_truth(_ig, _IP(items={'medkit': 2}), {'kind': 'medkit', 'price': 40, 'ammo': None})
assert 'hast schon 2' in _d and 'danach 60 Cr uebrig' in _d, _d
_d = _GM3.interact_desc(_ig, _IP(), 'revive', _MO(0,0,0,'', name='Lemar'), 'Bruder aufhelfen', 2.2)
assert 'Lemar steht mit 40% Leben auf' in _d and 'Dauer 2,2 s' in _d, _d
_src = open('game.py', encoding='utf-8').read()
assert 'desc = interact_desc(self, p, kind, obj, label, hold)' in _src
assert 'VENDING_EMPTY_CHANCE' in _src and 'ATM_CREDITS' in _src



# Rast ehrlich: Entscheidung zeigt Credits/Heilung/Kosten vorher,
# Vorschau und Anwendung aus derselben Tabelle, Streit-Regel offen.
import direktor as _DIR
_players = [dict(name='Lemar', hp=40, maxhp=100), dict(name='Lian', hp=90, maxhp=100)]
_prev = _DIR.choice_preview(_DIR.CHOICES[3], credits=40, players=_players)   # gang
assert _prev[0]['immediate'] == 'Sofort: -40 Cr Schutzgeld (danach 0)', _prev
assert 'Gang +2' in _prev[0]['longterm'] and 'Angst -1' in _prev[0]['longterm'], _prev
assert _prev[1]['immediate'] == 'Sofort: +10% Leben (Lemar 40→50, Lian 90→100)', _prev
_prev = _DIR.choice_preview(_DIR.CHOICES[0], credits=40, players=_players)   # festung
assert _prev[0]['immediate'] == 'Sofort: +30% Leben (Lemar 40→70, Lian 90→100)', _prev
assert _prev[1]['immediate'] == 'Sofort: +160 Cr (danach 200)', _prev
assert 'linke Wahl gilt' in _DIR.choice_vote_rule(2)
assert 'Vertrauen +6' in _DIR.choice_vote_rule(1)
assert _DIR.choice_preview({'id': 'gibtsnicht'})[0]['immediate'] == ''
assert _DIR.choice_preview(_DIR.CHOICES[3], credits=float('nan'))[0]['immediate'] == 'Sofort: -60 Cr Schutzgeld'
class _DP:
    def __init__(self, hp=40.0, maxhp=100.0):
        self.hp, self.maxhp, self.downed = hp, maxhp, False
class _DG:
    def __init__(self, credits=40):
        self.players = [_DP(), _DP(90.0)]
        self.credits, self.floor, self.district = credits, 4, 0
        self.events = type('E', (), {'known_t': 9.0, 'known_pos': (1, 2)})()
        self.stadtleben = type('S', (), {'warmth': 50.0})()
def _direktor(credits=40):
    d = _DIR.Direktor.__new__(_DIR.Direktor)
    d.g, d.state = _DG(credits), _DIR._fresh()
    return d
_DIR.save = lambda state, path=None: True     # Test schreibt kein Gedaechtnis
_d = _direktor(40)
_erg = _d.apply_choice(_DIR.CHOICES[3], [0, 1])          # Streit: A gilt, Kosten gedeckelt
assert _erg['pick'] == 0 and not _erg['agreed'], _erg
assert _d.g.credits == 0 and '40 Credits Schutzgeld' in _erg['text'], _erg
assert _d.state['brother']['trust'] == 45 and _d.state['brother']['streit'] == 1
assert _d.d()['gang'] == 2 and _d.d()['fear'] == 0       # Angst nie unter 0
_d = _direktor(40)
_erg = _d.apply_choice(_DIR.CHOICES[0], [1, 1])
assert _d.g.credits == 200 and _d.d()['fortress'] == 'geplündert', _erg
_d = _direktor(40)
_d.apply_choice(_DIR.CHOICES[5], [1])                    # waerme B
assert _d.g.credits == 180 and _d.g.stadtleben.warmth == 100.0
assert [round(p.hp) for p in _d.g.players] == [70, 100]
_d = _direktor(40); _d.d()['routes'] = {'a': 3}; _d.d()['police'] = 1
_d.apply_choice(_DIR.CHOICES[4], [0])                    # polizei A
assert _d.d()['routes'] == {} and _d.d()['police'] == 0
assert _d.g.events.known_t == 0 and _d.g.events.known_pos is None
# Upgrade-Karten: Wahrheitszeile am aktuellen Bruder statt Werbetext.
assert _UI.mod_truth('hp', dict(hp=40, maxhp=100)) == 'Jetzt 40/100 → 65/125 Leben'
assert _UI.mod_truth('shield', {}) == 'Sofort +20 Schild (auf 20) · nach 8 s Ruhe +2,5/s'
assert _UI.mod_truth('melee', {}) == '+40% Schaden · +30% Reichweite'
assert D.MODS['melee']['desc'] == '+40% Nahkampfschaden, +30% Reichweite.'
assert 'höchstens -42%' in _UI.mod_truth('armor', dict(cls='tank'))
assert _UI.mod_truth('cool', dict(cls='medic')) == 'Fähigkeit 17,0 s → 11,9 s Wartezeit'
assert _UI.mod_truth('gibtsnicht', {}) == ''
# Rast-Bildschirm: Vorschau + Regel + Wahrheitszeile als echter Text.
def _rest_keys(screen):
    frame = pygame.Surface((1280, 720)); glow = pygame.Surface((1280, 720))
    surf = pygame.Surface((1280, 720), pygame.SRCALPHA)
    _UI._TEXT.clear(); screen.draw(frame, glow, surf, 1.0)
    return [k[0] for k in _UI._TEXT]
_rp = [dict(dev='kb', brother='big', cls='tank', name='Lemar', hp=40, maxhp=100, mods=[]),
       dict(dev='pad0', brother='small', cls='ghost', name='Lian', hp=90, maxhp=100, mods=[])]
_keys = _rest_keys(_UI.RestScreen(4, _rp, [], [['hp', 'melee', 'shield'], ['second', 'cool', 'armor']],
                                  {'Credits': 40}, entscheidung=_DIR.CHOICES[3]))
assert any('Schutzgeld' in k and 'danach 0' in k for k in _keys), _keys
assert any('linke Wahl gilt' in k for k in _keys), _keys
_keys = _rest_keys(_UI.RestScreen(4, _rp, [], [['hp', 'melee', 'shield'], ['second', 'cool', 'armor']],
                                  {'Credits': 40}))
assert any('Jetzt 40/100' in k for k in _keys), _keys
assert any('+30% Reichweite' in k for k in _keys), _keys
assert '_dir.choice_preview' in open('ui.py', encoding='utf-8').read()
assert 'CHOICE_EFFECTS' in open('direktor.py', encoding='utf-8').read()


# Klassenwahl ehrlich: Startwaffen eine Quelle, Werte statt nur Namen,
# Faehigkeit/Passiv nie abgeschnitten (Hacker-Text passte frueher nicht).
assert D.start_guns('medic') == ['pistol', 'tranq']
assert all(D.start_guns(k) == [D.CLASSES[k]['gun']] for k in D.CLASS_ORDER if k != 'medic')
assert D.start_guns('gibtsnicht') == []
import actors as _ACT
for _cls in list(D.CLASS_ORDER) + ['santa']:
    _pl = _ACT.Player(None, 0, {'dev': 'kb', 'brother': 'big', 'cls': _cls})
    assert [g['key'] for g in _pl.guns] == D.start_guns(_cls), _cls
    assert _pl.melee == D.CLASSES[_cls]['melee']
assert '9×7 Schaden' in _UI.weapon_truth('shotgun') and 'max. 63' in _UI.weapon_truth('shotgun')
assert 'Magazin 6' in _UI.weapon_truth('shotgun') and 'Munition 28 gesamt' in _UI.weapon_truth('shotgun')
assert 'zerlegt Türen' in _UI.weapon_truth('shotgun')
assert 'schläfert Menschen ein' in _UI.weapon_truth('tranq')
assert 'Munition ∞' in _UI.weapon_truth('pistol')
assert 'reißt Wände/Türen ein' in _UI.weapon_truth('hammer')
assert _UI.weapon_truth('gibtsnicht') == ''
# Waffen ehrlich: Spezialwirkung je Waffe, Zahlen aus BAL (Schneekanone
# 3 Treffer statt sofort, Zuckerstange/Querschlaeger/Bescherung nicht leer)
assert '3 Treffer frieren ein' in _UI.weapon_truth('snowgun')
assert 'friert sofort ein' in _UI.weapon_truth('iceblade')
assert 'Kills heilen 4 LP' in _UI.weapon_truth('candycane')
assert 'prallen 4× ab' in _UI.weapon_truth('ricochet')
assert '25% Beute' in _UI.weapon_truth('giftgun')
assert 'bis 4 Ziele, je -20%' in _UI.weapon_truth('tesla')
assert D.BAL['chill_hit'] * 2 <= D.BAL['chill_freeze'] < D.BAL['chill_hit'] * 3
assert '3 Treffer' in D.WEAPONS['snowgun']['desc'] and 'sofort' in D.WEAPONS['iceblade']['desc']
assert all(_UI.weapon_truth(k) for k in D.WEAPONS)
for _cls in list(D.CLASS_ORDER) + ['santa']:
    _plan = _UI.class_card_plan(_cls)
    assert _plan['fits'] and _plan['height'] <= 452, (_cls, _plan['height'])
    assert _plan['entries'] == D.start_guns(_cls) + [D.CLASSES[_cls]['melee']]
    assert ' '.join(_plan['ability_lines']) == D.CLASSES[_cls]['adesc'], _cls
    assert ' '.join(_plan['passive_lines']) == D.CLASSES[_cls]['passive'], _cls
# Echter Auswahl-Bildschirm: Hacker + Strassendoc, voller Text als Text.
_sel = _UI.SelectScreen(None)
_sel.slots = [{'dev': 'kb', 'brother': 'big', 'cls_i': _sel._classes().index('hacker'),
               'ready': False, 'seq': 1, 'label': 'Tastatur'},
              {'dev': 'pad0', 'brother': 'small', 'cls_i': _sel._classes().index('medic'),
               'ready': True, 'seq': 2, 'label': 'Controller'}]
_frame = pygame.Surface((1280, 720)); _glow = pygame.Surface((1280, 720))
_surf = pygame.Surface((1280, 720), pygame.SRCALPHA)
_UI._TEXT.clear(); _sel.draw(_frame, _glow, _surf, 1.0)
_keys = [k[0] for k in _UI._TEXT]
assert 'Neun-Volt' in _keys and 'Sandmännchen' in _keys, _keys  # _TEXT ist Cache, Duplikate einmal
assert any('Terminal-Modus' in k for k in _keys), _keys
assert any('Basis-Abklingzeit 17' in k for k in _keys), _keys
assert 'start_guns' in open('actors.py', encoding='utf-8').read()


# Ebene neu starten ehrlich: Rollback auf den Anfangsstand statt
# Gratis-Heilen, Auftrags-/Beute-Farmen oder Fahndungs-/Trace-Flucht.
import game as _GM4, inputs as _IN4
class _Mgr4:
    devices = ['kb', 'pad0']
    def __init__(self): self.mi = _IN4.PlayerInput()
    def get(self, dev): return _IN4.NEUTRAL
    def menu(self): return self.mi
    def label(self, dev): return dev
    def rumble(self, *a): pass
_mgr4 = _Mgr4()
_g4 = _GM4.Game([{'dev': 'kb', 'brother': 'big', 'cls': 'tank'},
                 {'dev': 'pad0', 'brother': 'small', 'cls': 'ghost'}], _mgr4, 12345)
_g4.players[0].hp = _g4.players[0].maxhp * 0.6
_g4.players[1].hp = _g4.players[1].maxhp * 0.6
_g4.load_floor(2)                       # Anfangsstand Ebene 2: 60 % Leben
_entry_hp = [round(p.hp) for p in _g4.players]
_entry_cr, _entry_chips = _g4.credits, _g4.continues
_entry_gun = _g4.players[0].guns[0]['key']
# Farmen + Heilen + Flucht-Versuch auf der Ebene:
_g4.credits = 999; _g4.continues -= 1; _g4.chip_bought = True
_g4.total_credits = 969; _g4.total_kills = 17; _g4.total_time = 500.0
for _p in _g4.players: _p.hp = _p.maxhp
_g4.players[0].add_item('medkit', 2)
_g4.players[0].guns[0] = _g4.players[0].new_gun('railgun')
if _g4.missions: _g4.missions[0]['done'] = True
_g4.wanted_stars = 3; _g4.events.stars = 3; _g4.events.trace = 40.0
_g4.players[0].waerme = 20.0
_pv = _g4.restart_preview()
assert _pv['ok'] and _pv['credits'] == (999, _entry_cr) and _pv['chips'] == (_entry_chips - 1, _entry_chips)
assert any('999 → %d' % _entry_cr in ln for ln in _pv['lines']), _pv['lines']
assert any('3 Sterne' in ln and 'Trace (40)' in ln for ln in _pv['lines']), _pv['lines']
assert _g4.restart_floor() is True
assert _g4.floor == 2 and _g4.credits == _entry_cr and _g4.continues == _entry_chips
assert _g4.chip_bought is False and _g4.total_credits == 0 and _g4.total_kills == 0
assert [round(p.hp) for p in _g4.players] == _entry_hp, ([p.hp for p in _g4.players], _entry_hp)
assert _g4.players[0].guns[0]['key'] == _entry_gun
assert not any(m.get('done') for m in _g4.missions)
assert _g4.total_time == 500.0                       # Zeit laeuft weiter, keine Gratis-Bestzeit
assert _g4.wanted_stars == 3 and _g4.events.trace == 40.0   # kein Flucht-Knopf
assert _g4.players[0].waerme <= 20.0                 # Neustart waermt nicht
# Zweiter Neustart: Anfangsstand bleibt rein (kein Heil-Aufblasen).
_g4.credits = 500
for _p in _g4.players: _p.hp = _p.maxhp
assert _g4.restart_floor() is True
assert _g4.credits == _entry_cr and [round(p.hp) for p in _g4.players] == _entry_hp
# Beide unten: kein Neustart, nichts aendert sich.
_g4.credits = 777
for _p in _g4.players: _p.downed = True
assert _g4.restart_preview()['ok'] is False
assert any('niemand steht' in ln for ln in _g4.restart_preview()['lines'])
assert _g4.restart_floor() is False and _g4.credits == 777
for _p in _g4.players: _p.downed = False
# Dialog: Abbrechen ist Vorauswahl, Folgen stehen als echter Text da.
_pm = _UI.PauseMenu(_g4); _pm.first = False; _pm.menu.sel = 3
_mgr4.mi = _IN4.PlayerInput(); _mgr4.mi.confirm_p = True
assert _pm.update(0.016, _mgr4) is None and _pm.state == 'confirm_restart' and _pm.confirm.sel == 1
_frame = pygame.Surface((1280, 720)); _glow = pygame.Surface((1280, 720))
_surf = pygame.Surface((1280, 720), pygame.SRCALPHA)
_UI._TEXT.clear(); _pm.draw(_frame, _glow, _surf, 1.0)
_keys = [k[0] for k in _UI._TEXT]
assert 'EBENE NEU STARTEN?' in _keys, _keys
assert any('777 → %d' % _entry_cr in k for k in _keys), _keys
assert _pm.update(0.016, _mgr4) is None and _pm.state == 'menu'   # Abbrechen bestaetigt
_pm.menu.sel = 3
assert _pm.update(0.016, _mgr4) is None and _pm.state == 'confirm_restart'
_mgr4.mi = _IN4.PlayerInput(); _mgr4.mi.up_p = True
assert _pm.update(0.016, _mgr4) is None and _pm.confirm.sel == 0
_mgr4.mi = _IN4.PlayerInput(); _mgr4.mi.confirm_p = True
assert _pm.update(0.016, _mgr4) == 'restart'
assert 'restart_floor' in open('main.py', encoding='utf-8').read()
assert 'load_floor(game.floor)' not in open('main.py', encoding='utf-8').read()

# Verlassen ehrlich: Hauptmenue/Fenster schliessen zeigt vorher exakt,
# welcher Lagerfeuer-Stand bleibt und was seitdem verloren geht.
import meta as _ME2
_g4.credits = 777; _g4.total_time = 500.0
if _g4.missions: _g4.missions[0]['done'] = True
_info = {'floor': 2, 'time': 125.0, 'credits': 30, 'continues': 2}
_qp = _ME2.quit_preview(_g4, _info)
assert _qp['ok'] and _qp['saved'] == {'floor': 2, 'time': 125.0, 'credits': 30, 'continues': 2}, _qp
assert _qp['current']['credits'] == 777 and _qp['current']['time'] == 500.0, _qp
assert any('Jetzt: Ebene 2' in ln and '777 Cr' in ln for ln in _qp['lines']), _qp['lines']
assert any('Gespeichert: Ebene 2' in ln and '30 Cr' in ln for ln in _qp['lines']), _qp['lines']
assert any('neuem Layout' in ln for ln in _qp['lines']), _qp['lines']
assert any('Alles seitdem geht verloren' in ln for ln in _qp['lines']), _qp['lines']
assert any('Profil-Statistik wird gebucht, der Spielstand bleibt' in ln for ln in _qp['lines']), _qp['lines']
_qp = _ME2.quit_preview(_g4, {})
assert _qp['saved'] is None and any('Kein Spielstand vorhanden' in ln for ln in _qp['lines']), _qp['lines']
assert any('Der ganze Lauf geht verloren' in ln for ln in _qp['lines']), _qp['lines']
assert any('ersten Lagerfeuer' in ln for ln in _qp['lines']), _qp['lines']
class _QG:
    floor, total_time, credits, continues = 1, float('nan'), float('inf'), 'x'
    missions = []
    players = [type('P', (), {'name': 'Lemar', 'hp': float('nan'), 'maxhp': 100, 'downed': False})()]
_qp = _ME2.quit_preview(_QG(), {'floor': 2, 'time': float('nan'), 'credits': 'x', 'continues': None})
assert _qp['current'] == {'floor': 1, 'time': 0.0, 'credits': 0, 'continues': 0}, _qp
assert _qp['saved']['credits'] == 0 and _qp['saved']['time'] == 0.0, _qp
for _p in _g4.players: _p.downed = True
_qp = _ME2.quit_preview(_g4, _info)
assert _qp['ok'] is False and any('niemand steht' in ln for ln in _qp['lines']), _qp['lines']
for _p in _g4.players: _p.downed = False
# Dialog: Abbrechen vorausgewaehlt, Folgen als echter Text, dann Verlassen.
_pm = _UI.PauseMenu(_g4); _pm.first = False; _pm.menu.sel = 4
_mgr4.mi = _IN4.PlayerInput(); _mgr4.mi.confirm_p = True
assert _pm.update(0.016, _mgr4) is None and _pm.state == 'confirm_menu' and _pm.confirm_menu.sel == 1
_frame = pygame.Surface((1280, 720)); _glow = pygame.Surface((1280, 720))
_surf = pygame.Surface((1280, 720), pygame.SRCALPHA)
_UI._TEXT.clear(); _pm.draw(_frame, _glow, _surf, 1.0)
_keys = [k[0] for k in _UI._TEXT]
assert 'ZUM HAUPTMENÜ?' in _keys, _keys
assert any('777 Cr' in k for k in _keys), _keys
assert any('geht verloren' in k for k in _keys), _keys
assert _pm.update(0.016, _mgr4) is None and _pm.state == 'menu'   # Abbrechen bestaetigt
_pm.menu.sel = 4
assert _pm.update(0.016, _mgr4) is None and _pm.state == 'confirm_menu'
_mgr4.mi = _IN4.PlayerInput(); _mgr4.mi.up_p = True
assert _pm.update(0.016, _mgr4) is None and _pm.confirm_menu.sel == 0
_mgr4.mi = _IN4.PlayerInput(); _mgr4.mi.confirm_p = True
assert _pm.update(0.016, _mgr4) == 'menu'
# Fenster schliessen: gleicher Dialog, Ziel 'quit', Abbrechen vorausgewaehlt.
_pm.open_leave('quit')
assert _pm.state == 'confirm_menu' and _pm.leave_target == 'quit' and _pm.confirm_menu.sel == 1
assert _pm.confirm_menu.entries[0] == 'Spiel beenden'
_UI._TEXT.clear(); _pm.draw(_frame, _glow, _surf, 1.0)
assert 'SPIEL BEENDEN?' in [k[0] for k in _UI._TEXT]
_mgr4.mi = _IN4.PlayerInput(); _mgr4.mi.up_p = True
assert _pm.update(0.016, _mgr4) is None and _pm.confirm_menu.sel == 0
_mgr4.mi = _IN4.PlayerInput(); _mgr4.mi.confirm_p = True
assert _pm.update(0.016, _mgr4) == 'quit'
# Beide unten: auch der Dialog laesst niemanden raus.
for _p in _g4.players: _p.downed = True
_pm.open_leave('menu'); _pm.confirm_menu.sel = 0
_mgr4.mi = _IN4.PlayerInput(); _mgr4.mi.confirm_p = True
assert _pm.update(0.016, _mgr4) is None and _pm.state == 'menu'
for _p in _g4.players: _p.downed = False
assert "open_leave('quit')" in open('main.py', encoding='utf-8').read()
assert "r in ('menu', 'quit')" in open('main.py', encoding='utf-8').read()
assert 'def quit_preview' in open('meta.py', encoding='utf-8').read()

# Ueberschreiben ehrlich: Neues Spiel zeigt vorher exakt, welcher Stand
# mit welchen Zahlen geloescht wird -- und dass Abbrechen ihn behaelt.
_info2 = {'floor': 4, 'time': 754.0, 'credits': 321, 'continues': 1, 'total_kills': 87, 'heat': 2,
          'players': [{'brother': 'big', 'cls': 'runner', 'hp': 63, 'maxhp': 100, 'mods': ['a', 'b'],
                       'guns': [{'key': 'pistol'}], 'melee': 'fists'}]}
_op = _ME2.overwrite_preview(_info2)
assert _op['saved'] == {'floor': 4, 'time': 754.0, 'credits': 321, 'continues': 1, 'total_kills': 87, 'heat': 2}, _op
assert any('Gespeichert: Ebene 4' in ln and '321 Cr' in ln and '87 Ausgeschaltet' in ln and 'Heiligabend +2' in ln for ln in _op['lines']), _op['lines']
assert any('LP 63/100' in ln and '2 Implantate' in ln for ln in _op['lines']), _op['lines']
assert any('Abbrechen dort behält ihn' in ln for ln in _op['lines']), _op['lines']
assert any('keine Wiederherstellung' in ln for ln in _op['lines']), _op['lines']
assert any('Stadtgedächtnis bleiben' in ln for ln in _op['lines']), _op['lines']
_op = _ME2.overwrite_preview({})
assert _op['saved'] is None and any('Kein Spielstand' in ln for ln in _op['lines']), _op
_op = _ME2.overwrite_preview({'floor': 3, 'time': float('nan'), 'credits': 'x', 'continues': None,
                              'players': [{'brother': '?', 'cls': '?', 'hp': float('inf'), 'maxhp': None, 'mods': None, 'guns': [{'key': '?'}]}]})
assert _op['saved']['credits'] == 0 and _op['saved']['time'] == 0.0, _op
# Dialog: Nein vorausgewaehlt, echte Zahlen als Text, Ja loescht erst spaeter.
_ts = _UI.TitleScreen(); _ts.save = _info2; _ts.state = 'confirm'; _ts.ask.sel = 0; _ts.age = 1.0
assert _ts.ask.entries[0] == 'Nein, zurück' and 'löschen' in _ts.ask.entries[1], _ts.ask.entries
_UI._TEXT.clear(); _ts.draw(_frame, _glow, _surf, 1.0)
_keys = [k[0] for k in _UI._TEXT]
assert 'Laufenden Spielstand überschreiben?' in _keys, _keys
assert any('321 Cr' in k for k in _keys), _keys
assert any('keine Wiederherstellung' in k for k in _keys), _keys
assert 'def overwrite_preview' in open('meta.py', encoding='utf-8').read()
assert 'delete_save()' in open('meta.py', encoding='utf-8').read()

# Fortsetzen ehrlich: ContinueScreen zeigt Start-LP (mindestens halb),
# Credits/Chips/Fahndung und was zurueckgesetzt wird -- nicht nur Ebene/Zeit.
_info3 = {'floor': 4, 'time': 754.0, 'credits': 321, 'continues': 1, 'total_kills': 87, 'heat': 2,
          'wanted_stars': 3, 'fortress_pending': True,
          'players': [{'brother': 'big', 'cls': 'runner', 'hp': 30, 'maxhp': 100, 'shield': 12, 'max_shield': 25,
                       'mods': ['a', 'b'], 'items': {'medkit': 2, 'emp': 1},
                       'guns': [{'key': 'pistol'}], 'melee': 'fists'},
                      {'brother': 'small', 'cls': 'hacker', 'hp': 90, 'maxhp': 100, 'mods': [], 'items': {},
                       'guns': [{'key': 'pistol'}], 'melee': 'fists'}]}
_cp = _ME2.continue_preview(_info3)
assert _cp['ok'] and _cp['saved'] == {'floor': 4, 'time': 754.0, 'credits': 321, 'continues': 1,
                                      'total_kills': 87, 'heat': 2, 'wanted_stars': 3,
                                      'fortress_pending': True}, _cp
assert _cp['players'][0]['start_hp'] == 50 and _cp['players'][1]['start_hp'] == 90, _cp['players']
assert _cp['players'][0]['shield'] == 12 and _cp['players'][0]['items'] == 3, _cp['players']
assert '321 Cr' in _cp['header'] and '1 Klon-Chips' in _cp['header'] and 'Heiligabend +2' in _cp['header'], _cp['header']
assert any('neues Layout' in ln and 'Fahndung bleibt: 3 Sterne' in ln and 'Festung wartet' in ln for ln in _cp['lines']), _cp['lines']
assert any('Trace, Hack-Sperre und Buffs zurückgesetzt' in ln and 'nächsten Lagerfeuer' in ln for ln in _cp['lines']), _cp['lines']
_cp = _ME2.continue_preview({'floor': 2, 'time': float('nan'), 'credits': 'x', 'continues': None,
                             'wanted_stars': 99, 'players': [{'brother': 'big', 'cls': 'runner',
                             'hp': float('inf'), 'maxhp': None, 'items': {'medkit': 'x'}}]})
assert _cp['saved']['credits'] == 0 and _cp['saved']['time'] == 0.0 and _cp['saved']['wanted_stars'] == 6, _cp
assert _cp['players'][0]['start_hp'] >= _cp['players'][0]['hp'] >= 1, _cp['players']
_cp = _ME2.continue_preview({})
assert _cp['ok'] is False and _cp['saved'] is None, _cp
# Echter Bildschirm: Kopfzeile, Start-LP und Wahrheitszeilen als Text.
_cs = _UI.ContinueScreen(None, _info3); _cs.age = 1.0
_UI._TEXT.clear(); _cs.draw(_frame, _glow, _surf, 1.0)
_keys = [k[0] for k in _UI._TEXT]
assert any('321 Cr' in k and 'Klon-Chips' in k for k in _keys), _keys
assert any('LP 30 / 100' in k and 'Start 50' in k for k in _keys), _keys
assert any('Schild 12/25' in k for k in _keys), _keys
assert any('Fahndung bleibt: 3 Sterne' in k for k in _keys), _keys
assert any('Trace, Hack-Sperre und Buffs zurückgesetzt' in k for k in _keys), _keys
assert 'def continue_preview' in open('meta.py', encoding='utf-8').read()
assert 'continue_preview' in open('ui.py', encoding='utf-8').read()

# Game Over ehrlich: 'Nochmal' ist ein neuer Lauf ab Ebene 1 (kein
# Ebenen-Retry), Spielstand+Backup sind schon geloescht, Startwerte und
# eine abweichende Heiligabend-Stufe stehen vorher da.
import types as _types
import data as _D9
_lost = _types.SimpleNamespace(floor=6, total_time=754.0, credits=321, continues=0, heat=1,
                               players=[_types.SimpleNamespace(brother='big', cls='tank'),
                                        _types.SimpleNamespace(brother='small', cls='hacker')])
_cfg9 = [{'dev': 'kb', 'brother': 'big', 'cls': 'tank'}, {'dev': 'pad0', 'brother': 'small', 'cls': 'hacker'}]
_rp = _ME2.retry_preview(_lost, _cfg9, heat_next=2)
assert _rp['ok'] and _rp['lost'] == {'floor': 6, 'time': 754.0, 'credits': 321, 'continues': 0, 'heat': 1}, _rp
assert _rp['start'] == {'credits': _D9.START_CREDITS, 'chips': _D9.CHIPS_MAX, 'solo': False,
                        'heat': 2, 'heat_lost': 1}, _rp
assert any('Verloren auf Ebene 6' in ln and '321 Cr' in ln and '0 Klon-Chips übrig' in ln for ln in _rp['lines']), _rp['lines']
assert any('schon gelöscht' in ln and 'stellt nichts wieder her' in ln for ln in _rp['lines']), _rp['lines']
assert any('Ebene 1, neues Layout' in ln and 'Lemar (Brecher) + Lian (Netzläufer)' in ln for ln in _rp['lines']), _rp['lines']
assert any('Start: 30 Cr · 2 Klon-Chips' in ln and 'Heiligabend +2 statt +1' in ln for ln in _rp['lines']), _rp['lines']
assert any('Stadtgedächtnis bleiben' in ln for ln in _rp['lines']), _rp['lines']
# Solo: drei Chips; gleiche Heat wird nicht als Abweichung verkauft.
_rp = _ME2.retry_preview(_lost, _cfg9[:1], heat_next=1)
assert _rp['start']['solo'] and _rp['start']['chips'] == 3, _rp
assert any('3 Klon-Chips' in ln and 'Heiligabend +1' in ln and 'statt' not in ln for ln in _rp['lines']), _rp['lines']
# Kaputte Werte: NaN/Inf/Strings fallen ehrlich auf 0 zurueck, kein Crash.
_bad = _types.SimpleNamespace(floor=float('nan'), total_time=float('inf'), credits='x', continues=None,
                              heat='x', players=[])
_rp = _ME2.retry_preview(_bad, [], heat_next=float('nan'))
assert _rp['ok'] is False and _rp['lost']['credits'] == 0 and _rp['start']['heat'] == 0, _rp
# Echter Bildschirm: ehrliches Label, Wahrheitszeilen, Menue im Bild --
# auch mit maximaler Summary (7 Zeilen + Profil).
_sum9 = {'rows': [('Ebene', '6 / 10', False), ('Zeit', '12:34', False), ('Ausgeschaltet', '87', True),
                  ('Credits verdient', '999', False), ('Am Boden / aufgeholfen', '4 / 3', False),
                  ('Lieblingswaffe', 'Pistole (40)', False), ('Heiligabend-Modus', '+1', False)],
         'profile': 'Siege 1 · Läufe 3 · Bestzeit -'}
_rp = _ME2.retry_preview(_lost, _cfg9, heat_next=2)
_go = _UI.GameOverScreen({}, _sum9, _rp); _go.age = 1.0
assert _go.menu.entries[0] == 'Neuer Lauf (Ebene 1)', _go.menu.entries
_UI._TEXT.clear(); _go.draw(_frame, _glow, _surf, 1.0)
_keys = [k[0] for k in _UI._TEXT]
assert any('schon gelöscht' in k for k in _keys), _keys
assert any('Ebene 1, neues Layout' in k for k in _keys), _keys
assert any('Heiligabend +2 statt +1' in k for k in _keys), _keys
assert _go.menu.rects and all(0 <= r.top and r.bottom <= 720 for r in _go.menu.rects), _go.menu.rects
assert 'def retry_preview' in open('meta.py', encoding='utf-8').read()
assert 'retry_preview(game, cfg)' in open('main.py', encoding='utf-8').read()
assert 'START_CREDITS' in open('game.py', encoding='utf-8').read()

# Sieg ehrlich: gebucht/geloescht, Bestzeit gegen den Stand VOR dem Sieg,
# Boden-Rekord, Heat-Freischaltung, naechster Lauf ab Ebene 1.
_vrun = {'floor': 10, 'time': 754.0, 'credits': 321, 'continues': 1, 'heat': 2, 'downs': 3}
_vp = _ME2.victory_preview(_vrun, {'wins': 0, 'best_time': None, 'heat_unlocked': 0, 'downs_win': None},
                           {'wins': 1, 'best_time': 754.0, 'heat_unlocked': 1, 'downs_win': 3})
assert _vp['wins'] == 1 and _vp['best']['status'] == 'first' and _vp['heat_unlocked'] == 1, _vp
assert any('Sieg Nr. 1 gebucht' in ln and '321 Cr' in ln and '1 Klon-Chips übrig' in ln
           and 'Heiligabend +2' in ln for ln in _vp['lines']), _vp['lines']
assert any('Erste Bestzeit: 12:34' in ln and 'Boden-Rekord: 3-mal am Boden' in ln for ln in _vp['lines']), _vp['lines']
assert any('gelöscht' in ln and 'nicht fortsetzen' in ln for ln in _vp['lines']), _vp['lines']
assert any('frei bis +1' in ln and 'Gegner +15% Leben je Stufe' in ln for ln in _vp['lines']), _vp['lines']
assert any('Neuer Lauf startet auf Ebene 1' in ln and 'Stadtgedächtnis bleiben' in ln for ln in _vp['lines']), _vp['lines']
# Neue Bestzeit mit Abstand, neuer Boden-Rekord.
_vp = _ME2.victory_preview(dict(_vrun, time=600.0, downs=1),
                           {'wins': 2, 'best_time': 754.0, 'heat_unlocked': 2, 'downs_win': 3},
                           {'wins': 3, 'best_time': 600.0, 'heat_unlocked': 3, 'downs_win': 1})
assert _vp['best'] == {'status': 'new', 'before': 754.0, 'after': 600.0, 'diff': 154.0}, _vp['best']
assert any('Neue Bestzeit: 10:00 (2:34 schneller als 12:34)' in ln
           and 'neuer Boden-Rekord: 1 statt 3-mal' in ln for ln in _vp['lines']), _vp['lines']
# Langsamer: Bestzeit bleibt, kein Rekord wird erfunden; gleiche Zeit stellt ein.
_vp = _ME2.victory_preview(dict(_vrun, time=900.0, downs=5),
                           {'wins': 2, 'best_time': 754.0, 'heat_unlocked': 2, 'downs_win': 3},
                           {'wins': 3, 'best_time': 754.0, 'heat_unlocked': 3, 'downs_win': 3})
assert _vp['best']['status'] == 'slower' and any('Bestzeit bleibt 12:34' in ln
       and '2:26 langsamer' in ln for ln in _vp['lines']), _vp['lines']
assert not any('Boden-Rekord' in ln for ln in _vp['lines']), _vp['lines']
_vp = _ME2.victory_preview(dict(_vrun, time=754.0),
                           {'wins': 1, 'best_time': 754.0, 'heat_unlocked': 1, 'downs_win': 3},
                           {'wins': 2, 'best_time': 754.0, 'heat_unlocked': 2, 'downs_win': 3})
assert _vp['best']['status'] == 'equal' and any('Bestzeit eingestellt: 12:34' in ln for ln in _vp['lines']), _vp['lines']
# Kaputte Werte: NaN/Inf/Strings fallen ehrlich zurueck, kein Crash.
_vp = _ME2.victory_preview({'floor': float('nan'), 'time': float('inf'), 'credits': 'x',
                            'continues': None, 'heat': 'x', 'downs': None},
                           {'wins': 'x', 'best_time': float('nan'), 'downs_win': 'x'},
                           {'wins': None, 'heat_unlocked': float('inf')})
assert _vp['wins'] == 1 and _vp['run']['credits'] == 0 and _vp['best']['status'] == 'first', _vp
# Echter Bildschirm: Wahrheitszeilen als Text, auch mit maximaler Summary
# (7 Zeilen + Profil + 2 Freischaltungen), Prompt bleibt im Bild.
_vsum = {'rows': [('Ebene', '10 / 10', False), ('Zeit', '10:00', True),
                  ('Ausgeschaltet', '87', True), ('Credits verdient', '999', False),
                  ('Am Boden / aufgeholfen', '1 / 1', True),
                  ('Lieblingswaffe', 'Pistole (40)', False), ('Heiligabend-Modus', '+2', True)],
         'profile': 'Siege 3 · Läufe 5 · Bestzeit 10:00',
         'unlocks': ['Freigeschaltet: Sieg-Stern und Goldspur für die Brüder',
                     'Freigeschaltet: Heiligabend-Modus +3 (Auswahl-Bildschirm)'],
         'victory': _ME2.victory_preview(dict(_vrun, time=600.0, downs=1),
                                         {'wins': 2, 'best_time': 754.0, 'heat_unlocked': 2, 'downs_win': 3},
                                         {'wins': 3, 'best_time': 600.0, 'heat_unlocked': 3, 'downs_win': 1})}
_vs = _UI.VictoryScreen({}, ['Ende.'], _vsum); _vs.phase = 'end'; _vs.end_t = 2.0; _vs.age = 5.0
_UI._TEXT.clear(); _vs.draw(_frame, _glow, _surf, 1.0)
_keys = [k[0] for k in _UI._TEXT]
assert any('Sieg Nr. 3 gebucht' in k for k in _keys), _keys
assert any('Neue Bestzeit: 10:00' in k for k in _keys), _keys
assert any('gelöscht' in k and 'nicht fortsetzen' in k for k in _keys), _keys
assert any('Neuer Lauf startet auf Ebene 1' in k for k in _keys), _keys
assert 'def victory_preview' in open('meta.py', encoding='utf-8').read()
assert "out['victory'] = victory_preview(" in open('meta.py', encoding='utf-8').read()
assert 'victory_preview' in open('ui.py', encoding='utf-8').read()

# Einstellungen speichern ehrlich: Schreibfehler darf nirgends als Erfolg
# klingen oder Anzeige/Datei auseinanderlaufen lassen (Optionen, Grafik-
# Einzelwert, Tasten, Jahreszeit, Heat/Gold, Zoom).
_SE.apply_graphics_preset('high')
_SE.set('season', 'dynamic'); _SE.set('shake_level', 2)
_SE.set('vol_sfx', 0); _SE.set('zoom', 1.35)
_IN.reset_keybinds(); _IN.bind_key('dodge', 'g')
assert _SE.set_graphics_option('gfx_shadow', 0) is True
assert _SE.get('graphics') == 'custom' and _PE.load_dict(_SE.PATH)['gfx_shadow'] == 0
# Schon 'Eigene': auch dann muss der neue Wert wirklich auf Platte landen.
assert _SE.set_graphics_option('gfx_shadow', 1) is True
assert _PE.load_dict(_SE.PATH)['gfx_shadow'] == 1
assert _SE.set_graphics_option('gibts_nicht', 1) is False
assert _SE.set_graphics_option('gfx_shadow', True) is False
assert _SE.get('gfx_shadow') == 1 and _SE.get('graphics') == 'custom'
_pmS = _UI.PauseMenu(); _pmS.state = 'options'; _pmS.first = False
_pmS.opt_cat = 3; _pmS.opt.sel = 22; _pmS._opt_change(22, -1)
assert _SE.get('vol_sfx') == 0 and _pmS.opt_msg_row == 22
assert 'Bereits am Anschlag' in _pmS.opt_msg, _pmS.opt_msg
_UI._TEXT.clear(); _pmS.draw(_frame, _glow, _uis, 0.0)
assert any('Bereits am Anschlag' in k[0] for k in _UI._TEXT)
_profile_path = _ME2.PROFILE_PATH
_ME2.PROFILE_PATH = os.path.join(_td, 'profile-ehrlich.json'); _ME2.reload()
assert _ME2.set_opt('heat', 1) is True and _ME2.set_opt('gold', True) is True
assert _PE.load_dict(_ME2.PROFILE_PATH)['opts'] == {'heat': 1, 'gold': True}
_selS = _UI.SelectScreen(); _selS.age = 1.0
_selS.heat_max = 2; _selS.heat = 1; _selS.gold = True; _selS.season = 'dynamic'
_real_write2 = _SE.persist.write_dict
_SE.persist.write_dict = lambda *a, **k: False
try:
    assert _SE.cycle_ok('season', [k for k, _ in _SE.SEASONS], 1) == ('dynamic', False)
    assert _SE.cycle('season', [k for k, _ in _SE.SEASONS], 1) == 'dynamic'
    assert _SE.zoom_step_saved(1.35, 1) == (1.35, False)
    assert _SE.set_graphics_option('gfx_shadow', 2) is False
    assert _SE.get('gfx_shadow') == 1 and _SE.get('graphics') == 'custom'
    assert _SE.graphics()['shadow'] == 1
    _pmS.opt_cat = 2; _pmS.opt.sel = 18; _pmS._opt_change(18, 1)
    assert _SE.get('shake_level') == 2 and 'Normal' in _pmS.opt.entries[18]
    assert _pmS.opt_msg_row == 18 and 'Nicht gespeichert' in _pmS.opt_msg
    _UI._TEXT.clear(); _pmS.draw(_frame, _glow, _uis, 0.0)
    assert any('Nicht gespeichert' in k[0] for k in _UI._TEXT)
    _pmS.opt_cat = 1; _pmS.opt.sel = 7; _pmS._opt_change(7, 1)
    assert _SE.get('gfx_light') == 3 and _pmS.opt_msg_row == 7
    assert 'Nicht gespeichert' in _pmS.opt_msg
    _ok, _msg = _IN.bind_key('dodge', 'h')
    assert not _ok and 'Nicht gespeichert' in _msg and _IN.keybinds()['dodge'] == 'g'
    assert _IN.reset_keybinds()['dodge'] == 'g'   # kein falscher Standard
    assert _ME2.set_opt('heat', 2) is False and _ME2.get()['opts']['heat'] == 1
    assert _ME2.set_opt('neu', 1) is False and 'neu' not in _ME2.get()['opts']
    _selS._extras(_types.SimpleNamespace(switch_p=True, map_p=False))
    assert _selS.heat == 1 and 'Heiligabend-Modus bleibt' in _selS.select_msg
    _selS._extras(_types.SimpleNamespace(switch_p=False, map_p=True))
    assert _selS.gold is True and 'Goldspur bleibt' in _selS.select_msg
    _selS.slots = [{'dev': 'kb', 'brother': 'big', 'cls_i': 0,
                    'ready': False, 'seq': 1, 'label': 'Test'}, None]
    _inpS = _IN.PlayerInput(); _inpS.hack_next_p = True
    _mgrS = _types.SimpleNamespace(devices=['kb'], get=lambda dev: _inpS,
                                   label=lambda dev: 'Test')
    _selS.heat_max = 0     # nur Jahreszeit pruefen
    _selS.update(0.016, _mgrS)
    assert _selS.season == 'dynamic' and 'Jahreszeit bleibt' in _selS.select_msg
    _UI._TEXT.clear(); _selS.draw(_frame, _glow, _uis, 0.0)
    assert any('Jahreszeit bleibt' in k[0] for k in _UI._TEXT)
finally:
    _SE.persist.write_dict = _real_write2
# Nach dem Fehler geht es wieder echt weiter statt nur im Speicher.
assert _SE.cycle_ok('season', [k for k, _ in _SE.SEASONS], 1) == ('winter', True)
_SE.set('season', 'dynamic')
assert _SE.zoom_step_saved(1.35, 1) == (1.5, True); _SE.set('zoom', 1.35)
assert _IN.bind_key('dodge', 'h')[0] and _IN.keybinds()['dodge'] == 'h'
assert _IN.reset_keybinds()['dodge'] == 'space'
_selS.heat_max = 2
_selS._extras(_types.SimpleNamespace(switch_p=True, map_p=True))
assert _selS.heat == 2 and _selS.gold is False and _selS.select_msg == ''
assert _ME2.get()['opts']['heat'] == 2 and _ME2.get()['opts']['gold'] is False
_ME2.PROFILE_PATH = _profile_path; _ME2.reload()
_SE.apply_graphics_preset('high'); _SE.set('vol_sfx', 10); _SE.apply_audio()
assert 'zoom_step_saved' in open('main.py', encoding='utf-8').read()
assert 'opt_msg_row' in open('ui.py', encoding='utf-8').read()
assert 'select_msg' in open('ui.py', encoding='utf-8').read()


# Automaten ehrlich: ein Geldpool je Automat, kein Doppel-Loot.
# Vorher zahlte Zerstören immer 8-20 Cr -- auch nach Hacken/Aufbrechen/
# Leer-Kaufen; der Glücksautomat (kind=vending) war sogar Quickhack-Ziel.
assert GM.atm_quickhack_credits(1) == 48 and GM.atm_quickhack_credits(3) == 64
assert GM.atm_quickhack_credits(99) == 120 and GM.atm_quickhack_credits('x') == 48
assert GM.MACHINE_DESTRUCTION_CREDITS == (8, 20)
# Quickhack Geldautomat: exakte Credits, danach leer, kein zweites Ziel.
_atm = QHProp('atm', 200); _g = qh_game([_atm]); _pl = QHP(mode=0)
assert '64 Cr abziehen, danach leer' in GM.quickhack_effect('atm', _atm, 0, 3)[0]
assert _g.quickhack(_pl) and ('credits', 64) in _g.calls and _atm.used and _atm.hack_looted
assert not _g.quickhack_candidates(QHP(mode=0), 0)
# Quickhack Verkaufsautomat: Ware, danach leer.
_vend = QHProp('vending', 200); _g = qh_game([_vend]); _pl = QHP(mode=0)
assert 'Ware auswerfen, danach leer' in GM.quickhack_effect('vending', _vend, 0, 3)[0]
assert _g.quickhack(_pl) and any(c[0] == 'pickup' for c in _g.calls)
assert _vend.used and _vend.hack_looted and not GM.machine_cash_left(_vend)
# Glücksautomat ist kein Verkaufsautomat-Ziel.
_slot = QHProp('vending', 200); _slot.ev_use = 'slot'
_g = qh_game([_slot])
assert not _g.quickhack_candidates(QHP(mode=0), 0) and not GM.machine_cash_left(_slot)
# Zerstören: voller Automat gibt den Rest-Pool, leerer ehrlich 0 Cr.
def _machine_game(kind, used=False, looted=False):
    g = GM.Game.__new__(GM.Game)
    g.calls = []; g.lights_static = []; g.prop_at = {}; g.floor = 3
    g.world = type('W', (), {'remove_prop_block': lambda self, pr: None})()
    g.puff = lambda *a, **k: None; g.sfx = lambda *a: None
    g.drop_credits = lambda x, y, n: g.calls.append(('credits', n))
    g.float_text = lambda x, y, t, *a: g.calls.append(('float', t))
    pr = QHProp(kind, 100); pr.hp = 1; pr.flash = 0.0; pr.cells = []
    pr.light = None; pr.used = used; pr.hack_looted = looted
    return g, pr
for _kind in ('atm', 'vending'):
    _g, _pr = _machine_game(_kind)
    _g.hurt_prop(_pr, 99)
    _cr = [c[1] for c in _g.calls if c[0] == 'credits']
    assert _pr.dead and len(_cr) == 1 and 8 <= _cr[0] <= 20, (_kind, _g.calls)
    _g, _pr = _machine_game(_kind, used=True, looted=True)
    _g.hurt_prop(_pr, 99)
    assert _pr.dead and not any(c[0] == 'credits' for c in _g.calls), (_kind, _g.calls)
    assert ('float', 'Leer: 0 Cr') in _g.calls
# E-Geldautomat leert den Pool (Hacker 45 / Aufbrechen 28), E-Automat
# nur wenn er leer wird; Terminal-Fallback teilt hack_looted mit F.
_g, _pr = _machine_game('atm'); _g.credits = 100; _g.crime = lambda *a: _g.calls.append(('crime',))
_hp = _IP('hacker'); _hp.x = _hp.y = 0.0
_g.do_interact(_hp, 'prop', _pr)
assert ('credits', 45) in _g.calls and _pr.used and _pr.hack_looted
_g, _pr = _machine_game('atm'); _g.credits = 100; _g.crime = lambda *a: _g.calls.append(('crime',))
_rp = _IP(); _rp.x = _rp.y = 0.0
_g.do_interact(_rp, 'prop', _pr)
assert ('credits', 28) in _g.calls and ('crime',) in _g.calls and _pr.hack_looted
_g, _pr = _machine_game('terminal'); _g.credits = 100; _g.props = [_pr]
_g.events = None; _g.toast = lambda *a: _g.calls.append(('toast', a[0]))
_pr.hack_looted = True    # F war schon da: E gibt keine zweiten Credits
_g.do_interact(_hp, 'prop', _pr)
assert not any(c[0] == 'credits' for c in _g.calls), _g.calls
assert any('Daten schon abgezogen (0 Cr)' in c[1] for c in _g.calls if c[0] == 'toast')
# Prompt nennt die Entscheidung vorher: hacken vs. zerstören, leer = 0.
_ig.credits = 100
_d = GM.interact_desc(_ig, _IP('hacker'), 'prop', _MO(0,0,0,'atm'), 'Geldautomat hacken', 0.4)
assert '45 Cr, danach leer' in _d and 'Zerstoeren stattdessen 8-20 Cr' in _d, _d
_d = GM.interact_desc(_ig, _IP(), 'prop', _MO(0,0,0,'vending'), 'Automat (15 Cr)', 0)
assert 'Zerstoeren stattdessen 8-20 Cr' in _d, _d
_empty = _MO(0,0,0,'atm'); _empty.used = True
_d = GM.interact_desc(_ig, _IP('hacker'), 'prop', _empty, 'Geldautomat hacken', 0.4)
assert 'leer' in _d and '0 Cr' in _d, _d
assert 'machine_cash_left' in open('game.py', encoding='utf-8').read()

# Versprochene Beute ehrlich: bezahlte/angesagte Drops werden nicht
# still zu Munition/Credits verduennt, Festungs-Mod kommt wirklich.
assert GM.VENDING_POOL == GM.LOOT_ITEMS[:10] and 'keycard' not in GM.VENDING_POOL
from collections import Counter as _Counter
assert _Counter(GM.VENDING_POOL) == {'medkit': 2, 'cookie': 2, 'grenade': 1,
    'emp': 1, 'molotov': 1, 'gluehwein': 1, 'stim': 1, 'shield': 1}
_d = GM.vending_preview(100, _MO(0, 0, 0, 'vending'))
assert 'Medkit/Lebkuchen je 20%' in _d and 'je 10%' in _d and '25% leer' in _d, _d
assert GM.vending_preview(10, _MO(0, 0, 0, 'vending')).startswith('fehlen 5 Cr (hast 10)')
_empty_v = _MO(0, 0, 0, 'vending'); _empty_v.used = True
assert GM.vending_preview(100, _empty_v) == 'leer · Zerstoeren gibt 0 Cr'
# add_pickup: sure = exakt (auch Mod), ohne sure bleibt die alte
# Verdunnung fuer Zufallsbeute (Boss: genau ein Implantat, s. _mod_ok).
def _loot_game():
    g = GM.Game.__new__(GM.Game); g.pickups = []; g.floor = 3; g._mod_ok = 0
    return g
import random as _rnd
for _kind in ('medkit', 'cookie', 'gluehwein', 'shield', 'mod'):
    for _seed in range(30):
        _rnd.seed(_seed)
        _g = _loot_game(); _pk = _g.add_pickup(_kind, 0, 0, sure=True)
        assert _pk['kind'] == _kind, (_kind, _seed, _pk)
# Bezahlen: exakt ein Pool-Item, 15 Cr weg; leer/zu teuer: kein Kauf.
_g, _pr = _machine_game('vending'); _g.credits = 100; _g.events = None
_g.add_pickup = lambda kind, x, y, **k: _g.calls.append(('pickup', kind, k.get('sure')))
_g.do_interact(_rp, 'prop', _pr)
assert _g.credits == 85 and len(_g.calls) == 1, (_g.credits, _g.calls)
assert _g.calls[0][0] == 'pickup' and _g.calls[0][1] in GM.VENDING_POOL and _g.calls[0][2]
_g, _pr = _machine_game('vending', used=True, looted=True); _g.credits = 100; _g.events = None
_g.add_pickup = lambda *a, **k: _g.calls.append(('pickup', a[0]))
_g.do_interact(_rp, 'prop', _pr)
assert _g.credits == 100 and ('float', 'Leer · 0 Cr') in _g.calls, _g.calls
_g, _pr = _machine_game('vending'); _g.credits = 10; _g.events = None
_g.add_pickup = lambda *a, **k: _g.calls.append(('pickup', a[0]))
_g.do_interact(_rp, 'prop', _pr)
assert _g.credits == 10 and ('float', 'fehlen 5 Cr (hast 10)') in _g.calls, _g.calls
_src_g = open('game.py', encoding='utf-8').read()
_src_e = open('events.py', encoding='utf-8').read()
_src_s = open('stadtleben.py', encoding='utf-8').read()
assert _src_g.count('sure=True') >= 5 and "random.choice(VENDING_POOL)" in _src_g
assert "add_pickup('mod',f['x']-40,f['y']+40,sure=True)" in _src_e
assert _src_s.count("add_pickup('medkit'") == _src_s.count('sure=True') >= 3


# Glücksautomat ehrlich: Chancen und Netto vor dem Einsatz, Ergebnis
# nennt Auszahlung und Netto (Einsatz zurück ist kein Gewinn).
assert abs(EV.slot_expected_return() - 24.25) < 1e-9
assert EV.slot_odds_text() == '48% -25, 27% ±0, 18% +25, 6% +75, 1% +225 netto'
assert [EV.slot_net(m) for _c, m, _w in EV.SLOT_TABLE] == [-25, 0, 25, 75, 225]
_d = EV.slot_preview(100, 8)
assert '48% -25' in _d and 'Schnitt -0,75' in _d and '8 Spiele' in _d, _d
assert 'Zerstören 0' in _d, _d
_d = EV.slot_preview(10, 3)
assert _d.startswith('fehlen 15 Cr (hast 10)'), _d
assert EV.slot_preview(100, 0) == 'für diese Ebene leer · Zerstören gibt 0 Cr'
assert EV.slot_preview(float('nan'), 'x').startswith('für diese Ebene leer')
assert GM.text_surf(EV.slot_preview(100, 8), 12).get_width() <= 632  # Split-Haelfte
assert EV.slot_result_text(0, 'Niete') == 'Niete · netto -25 Cr (Einsatz weg)'
assert EV.slot_result_text(1, 'Einsatz zurück') == 'Einsatz zurück · netto ±0 Cr'
assert EV.slot_result_text(2, 'Doppelt!') == 'Doppelt! · +50 Cr Auszahlung, netto +25 Cr'
assert EV.slot_result_text(10, 'JACKPOT x10!') == 'JACKPOT x10! · +250 Cr Auszahlung, netto +225 Cr'
# Label blockiert ehrlich bei fehlenden Credits / leer, statt E zu schlucken.
_evS = EV.Events.__new__(EV.Events); _evS.slot_left = 8
_prS = _MO(0, 0, 0, 'vending'); _prS.ev_use = 'slot'; _prS.base = 20
_evS.g = type('G', (), {'credits': 10})()
assert _evS.prop_label(_prS, _IP()) == ('Glücksautomat: fehlen 15 Cr (hast 10)', -1)
_evS.g.credits = 100
assert _evS.prop_label(_prS, _IP()) == ('Glücksautomat (25 Cr) - noch 8 Spiele', 0)
_evS.slot_left = 0
assert _evS.prop_label(_prS, _IP()) == ('Glücksautomat: für diese Ebene leer', -1)
# Prompt nutzt dieselbe Vorschau (Chancen/Schnitt/Spiele/Zerstören).
_ig.credits = 100; _ig.events = type('E', (), {'slot_left': 8})()
_d = GM.interact_desc(_ig, _IP(), 'prop', _prS, 'Glücksautomat (25 Cr) - noch 8 Spiele', 0)
assert '48% -25' in _d and 'Schnitt -0,75' in _d and 'Zerstören 0' in _d, _d
_ig.credits = 10
_d = GM.interact_desc(_ig, _IP(), 'prop', _prS, 'Glücksautomat', -1)
assert _d.startswith('fehlen 15 Cr (hast 10)'), _d
# Alle Ausgänge echt gespielt: Kontostand = Netto, Spiele sinken,
# 'Credits verdient' zählt nur Netto-Gewinn, nie den zurückkommenden Einsatz.
import random as _rnd
_real_random = _rnd.random
try:
    for _roll, _net, _earned in ((0.0, -25, 0), (0.5, 0, 0), (0.8, 25, 25),
                                 (0.95, 75, 75), (0.995, 225, 225)):
        _rnd.random = lambda _r=_roll: _r
        _gS = type('G', (), {})()
        _gS.credits = 100; _gS.total_credits = 0; _gS.calls = []
        _gS.sfx = lambda *a: None; _gS.puff = lambda *a, **k: None
        _gS.float_text = lambda x, y, t, *a: _gS.calls.append(t)
        _gS.toast = lambda t, *a: _gS.calls.append(t)
        _evS.g = _gS; _evS.slot_left = 8
        _pS = _IP(); _pS.x = _pS.y = 0.0
        assert _evS.prop_interact(_prS, _pS) is True
        assert _gS.credits == 100 + _net and _gS.total_credits == _earned, (_roll, _gS.credits)
        assert _evS.slot_left == 7
        assert any('netto' in t for t in _gS.calls), _gS.calls
    # Fehlende Credits / leer: kein Einsatz, kein Spiel verbraucht.
    _gS.credits = 10; _evS.slot_left = 8
    assert _evS.prop_interact(_prS, _pS) is True
    assert _gS.credits == 10 and _evS.slot_left == 8
    _gS.credits = 100; _evS.slot_left = 0
    assert _evS.prop_interact(_prS, _pS) is True
    assert _gS.credits == 100 and _evS.slot_left == 0
finally:
    _rnd.random = _real_random
# Zerstören: kein Rest-Pool, Spiele sind weg, Text sagt es.
_g, _pr = _machine_game('vending'); _pr.ev_use = 'slot'
_g.hurt_prop(_pr, 99)
assert _pr.dead and not any(c[0] == 'credits' for c in _g.calls), _g.calls
assert ('float', 'Glücksautomat zerstört: 0 Cr, Spiele weg') in _g.calls, _g.calls
assert 'slot_preview' in open('events.py', encoding='utf-8').read()
assert 'slot_preview' in open('game.py', encoding='utf-8').read()


# Terminal ehrlich: Vorschau und Ausfuehrung teilen Zielmenge/Zahlen;
# Festungs-Label darf nicht Knast versprechen, wenn ein anderer Modus laeuft.
class _HWorld:
    def __init__(self): self.tiles = {}
    def tile(self, tx, ty): return self.tiles.get((tx, ty), 0)
    def set_tile(self, tx, ty, tile): self.tiles[(tx, ty)] = tile
class _HG:
    def __init__(self):
        self.credits = 200; self.solo = False; self.alarm = 0.0; self.wanted = 0
        self.props = []; self.npcs = []; self.players = []; self.world = _HWorld()
        self.calls = []
    def toast(self, t, *a): self.calls.append(('toast', t))
    def sfx(self, *a): pass
    def ring(self, *a): pass
    def drop_credits(self, x, y, v): self.calls.append(('credits', v))
    def alarm_on(self, x, y, msg=None): self.calls.append(('alarm', msg))
def _hack_ev(mode_i=0, cls='hacker'):
    ev = EV.Events.__new__(EV.Events)
    ev.g = _HG(); ev.stars = 0; ev.heat = 0.0; ev.trace = 0.0
    ev.hack_cd = ev.hack_lock_t = ev.sensor_blind_t = 0.0
    ev.blackout_t = ev.decoy_t = ev.door_lock_t = 0.0
    ev.fortresses = []; ev.known_pos = None; ev.known_t = 0.0
    ev.search_anchor = None; ev.seen_now = False; ev.decoy_pos = None
    ev.out_spot = lambda *a: (700.0, 0.0)
    ev.released = []
    ev.release_prisoners = lambda f: ev.released.append(f)
    pl = _IP(cls); pl.x = pl.y = 0.0; pl.hack_mode_i = mode_i; pl.acd = 2.0; pl.downed = False
    ev.g.players = [pl]
    term = _MO(0, 0, 0, 'terminal'); term.hack_looted = False; term.base = 20
    return ev, pl, term
# Blind: verbündete Kamera zählt nicht, Erfolg lootet nur einmal.
_evT, _plT, _termT = _hack_ev(0)
_cam = _MO(0, 100, 0, 'camera', disabled=0.0, ally=False)
_allycam = _MO(0, 120, 0, 'camera', disabled=0.0, ally=True)
_tur = _MO(0, 200, 0, 'turret', disabled=0.0, ally=False)
_evT.g.props = [_termT, _cam, _allycam, _tur]
_d = _evT.terminal_preview(_termT, _plT)
assert '2 Sensoren 45 s blind' in _d and '+12-30 Cr einmal' in _d, _d
assert 'Fehlschlag Sperre 18 s/Alarm' in _d, _d
_lines = GM.prompt_lines(_d + ' · Dauer 0,5 s', 632, 12)
assert len(_lines) >= 1 and all(GM.text_surf(t, 12).get_width() <= 632 for t in _lines), _lines  # Schriftmetrik: passt ggf. in eine Zeile
assert ' '.join(_lines) == _d + ' · Dauer 0,5 s'
_ig.credits = 200; _ig.events = _evT
_d = GM.interact_desc(_ig, _plT, 'prop', _termT, 'Terminal hacken', 0.5)
assert '2 Sensoren 45 s blind' in _d, _d
_rnd.random = lambda: 0.99
try:
    assert _evT.do_hack(_plT, 0, 0, terminal=_termT) is True
    assert _cam.disabled == 45.0 and _tur.disabled == 45.0 and _allycam.disabled == 0.0
    assert _evT.g.credits == 190 and _evT.hack_cd == 7.0 and _termT.hack_looted
    _loot = [c[1] for c in _evT.g.calls if c[0] == 'credits']
    assert len(_loot) == 1 and 12 <= _loot[0] <= 30, _loot
    assert 'Daten weg (0 Cr)' in _evT.terminal_preview(_termT, _plT) or _evT.hack_cd > 0
    _evT.hack_cd = 0.0
    assert 'Daten weg (0 Cr)' in _evT.terminal_preview(_termT, _plT)
    assert _evT.do_hack(_plT, 0, 0, terminal=_termT) is True
    assert len([c for c in _evT.g.calls if c[0] == 'credits']) == 1
    # Fehlschlag: Kosten weg, Sperre/Trace/Alarm echt, kein Loot.
    _evF, _plF, _termF = _hack_ev(0); _evF.g.props = [_termF, _MO(0, 100, 0, 'camera', disabled=0.0, ally=False)]
    _rnd.random = lambda: 0.0
    assert _evF.do_hack(_plF, 0, 0, terminal=_termF) is True
    assert _evF.g.credits == 190 and _evF.hack_lock_t == 18.0 and _evF.trace > 25.0
    assert any(c[0] == 'alarm' for c in _evF.g.calls) and not _termF.hack_looted
    assert 'Hack noch 18 s gesperrt' in _evF.terminal_preview(_termF, _plF)
finally:
    _rnd.random = _real_random
# Kein Ziel / fehlende Credits kosten nichts.
_evT, _plT, _termT = _hack_ev(0); _evT.g.props = [_termT]
assert _evT.terminal_preview(_termT, _plT).startswith('Kein Ziel:')
assert _evT.do_hack(_plT, 0, 0, terminal=_termT) is True
assert _evT.g.credits == 200 and _evT.hack_cd == 0.0 and _evT.trace == 0.0
_evT.g.props.append(_MO(0, 100, 0, 'camera', disabled=0.0, ally=False)); _evT.g.credits = 5
assert _evT.terminal_preview(_termT, _plT).startswith('fehlen 5 Cr (hast 5)')
assert _evT.do_hack(_plT, 0, 0, terminal=_termT) is True and _evT.g.credits == 5
# Alle Modi: Vorschau nennt echte Zielzahl/Wirkung.
_evT, _plT, _termT = _hack_ev(1)
_law = _MO(0, 300, 0, 'cop', faction='law', state='calm', goal=None, search_t=0.0)
_evT.g.npcs = [_law]; _evT.g.props = [_termT]
assert '1 Streifen 35 s falsch suchen' in _evT.terminal_preview(_termT, _plT)
_evT, _plT, _termT = _hack_ev(2); _evT.g.props = [_termT]
_evT.g.world.tiles[(1, 0)] = EV.C.T_DOOR_LOCKED; _evT.g.world.tiles[(2, 0)] = EV.C.T_DOOR
_evT.g.npcs = [_MO(0, 96, 0, 'cop', faction='law')]
assert '1 Türen auf, 1 zu' in _evT.terminal_preview(_termT, _plT)
_evT, _plT, _termT = _hack_ev(3)
_evT.g.props = [_termT, _MO(0, 100, 0, 'turret', disabled=0.0, ally=False, ally_t=0.0)]
_evT.g.npcs = [_MO(0, 120, 0, 'drone', faction='corp', target=None, state='calm', ally_life=0.0)]
_d = _evT.terminal_preview(_termT, _plT)
assert '1 Geschütze 25 s' in _d and '1 Drohnen 30 s' in _d, _d
_evT, _plT, _termT = _hack_ev(4); _evT.stars = 3; _evT.heat = 9.0; _evT.g.props = [_termT]
assert 'Alarm aus · Ort vergessen · Sterne 3→1' in _evT.terminal_preview(_termT, _plT)
_prisoner = _MO(0, 100, 0, 'psycho', ev_freed=False)
_guard = _MO(0, 100, 0, 'guard', faction='law', stun=0.0, state='calm', goal=None)
_fort = {'x': 100.0, 'y': 0.0, 'prisoners': [_prisoner], 'guards': [_guard]}
_evT, _plT, _termT = _hack_ev(5); _evT.fortresses = [_fort]
_evT.g.props = [_termT, _MO(0, 100, 0, 'camera', disabled=0.0, ally=False)]
assert 'Festung 28 s dunkel · 1 Sensoren aus' in _evT.terminal_preview(_termT, _plT)
_evT, _plT, _termT = _hack_ev(6); _evT.fortresses = [_fort]; _evT.g.props = [_termT]
assert '1 Cyberpsychos leise frei' in _evT.terminal_preview(_termT, _plT)
# Festungs-Terminal: Label und Ausführung sind derselbe Modus.
_evT, _plT, _termT = _hack_ev(0)
_termT.ev_use = 'fortress_cell'; _termT.ev_fortress = _fort; _evT.fortresses = [_fort]
_cam = _MO(0, 100, 0, 'camera', disabled=0.0, ally=False); _evT.g.props = [_termT, _cam]
assert _evT.prop_label(_termT, _plT) is None
assert _evT.terminal_action(_termT, _plT)[0].startswith('Festungs-Terminal:')
_rnd.random = lambda: 0.99
try:
    assert _evT.prop_interact(_termT, _plT) is True
finally:
    _rnd.random = _real_random
assert _cam.disabled == 45.0 and _evT.released == []  # Blind lief, nicht Knast
_plT.hack_mode_i = 6
assert _evT.prop_label(_termT, _plT)[0].startswith('Knast leise hacken:')
assert 'terminal_preview' in open('events.py', encoding='utf-8').read()
assert 'terminal_preview' in open('game.py', encoding='utf-8').read()


# NPC-Dienste ehrlich: Wirkung/Deckel/Verschwendung vor dem Druck, Fixer mit Ziel+Belohnung.
_evN, _plN, _ = _hack_ev(0)
_evN.g.floor = 3; _evN.shop_factor = 1.0; _evN.g.weather = _MO(0,0,0,shop_mult=1.0)
_evN.g.secret_shown = False; _evN.g.continues = 1; _evN.g.chips_max = 2
_evN.g.float_text = lambda *a, **k: None; _evN.g.puff = lambda *a, **k: None
_evN.gangs = None; _evN.job = None; _evN.near_tips = []; _evN.g.events = _evN
_plN.hp, _plN.maxhp, _plN.shield, _plN.buff_wine = 90.0, 100.0, 100.0, 20.0
_plN.items = {'keycard': 1}; _plN.has = lambda m: False
def _npc(kind, **kw):
    base = dict(state='calm', role=None, bark=None, told=False, gang=None); base.update(kw)
    n = _MO(0, 0, 0, kind, **base)
    n.say = lambda *a, **k: None
    return n
# Fixer: Label und Vorschau nennen Ziel und Belohnung, Annahme nutzt dieselben Zahlen.
_fix = _npc('fixer')
assert _evN.npc_label(_fix, _plN, None) == 'Auftrag: 5 Gang-Mitglieder für 195 Cr'
assert '5 Gang-Mitglieder ausschalten, dann 195 Cr' in _evN.npc_preview(_fix, _plN)
assert _evN.npc_interact(_fix, _plN) is True
assert _evN.job == {'need': 5, 'n': 0, 'paid': False, 'reward': 195}
assert 'noch 5 von 5, Belohnung 195 Cr' in _evN.npc_preview(_fix, _plN)
# Barkeeper: Deckel + Auffrischen statt Stapeln; voll+warm+kein Tipp = kein Kauf.
_bar = _npc('barkeeper')
_d = _evN.npc_preview(_bar, _plN)
assert '+10 LP für dich (voll)' in _d and '+40% Schaden 30 s (frischt nur auf' in _d and 'Zielen wackelt' in _d, _d
_plN.hp, _plN.buff_wine = 100.0, 30.0; _before = _evN.g.credits
assert 'kein Kauf' in _evN.npc_preview(_bar, _plN)
assert _evN.npc_interact(_bar, _plN) is True and _evN.g.credits == _before
# Dealer/Ruestung: echte Munition je Waffe, Limit = kein Kauf, Schild gedeckelt.
_plN.guns = [{'key': 'smg', 'ammo': 100}]
_dealer = _npc('dealer'); _d = _evN.npc_preview(_dealer, _plN)
assert 'Summer +72 Schuss' in _d and 'danach' in _d, _d
_plN.guns = [{'key': 'smg', 'ammo': 360}]
assert 'kein Kauf' in _evN.npc_preview(_dealer, _plN)
assert 'nichts zu kaufen' in _evN.npc_label(_dealer, _plN, None)
_arm = _npc('armorer'); _plN.shield = 100.0
assert 'Schild 100→120 (gedeckelt)' in _evN.npc_preview(_arm, _plN)
_plN.shield = 118.0
assert 'kein Kauf' in _evN.npc_preview(_arm, _plN)
# Strassendoc/Saengerin: Stehende mit echten Zahlen, Liegender bleibt, voll = keine Spende.
_bro = _IP(name='Lemar'); _bro.hp, _bro.maxhp, _bro.downed, _bro.x, _bro.y = 30.0, 100.0, True, 0.0, 0.0
_plN.hp, _plN.downed = 50.0, False; _evN.g.players = [_plN, _bro]
_doc = _npc('streetdoc'); _d = _evN.npc_preview(_doc, _plN)
assert 'Lian 50→100' in _d and 'Lemar liegt und bleibt liegen' in _d, _d
_sing = _npc('civilian', role='singer'); _d = _evN.npc_preview(_sing, _plN)
assert 'Lian +12' in _d and 'Lemar' not in _d, _d
_plN.hp = 100.0; _before = _evN.g.credits
assert 'keine Spende nötig' in _evN.npc_preview(_sing, _plN)
assert _evN.npc_interact(_sing, _plN) is True and _evN.g.credits == _before
# Informant: bekannter Raum ohne Ziel ist kein Kauf; danach Schluesselkarten.
_inf = _npc('civilian', role='informant'); _evN.g.secret_shown = True; _evN.g.npcs = []
assert 'kein Kauf' in _evN.npc_preview(_inf, _plN)
_before = _evN.g.credits
assert _evN.npc_interact(_inf, _plN) is True and _evN.g.credits == _before and _inf.told
assert '+1 Schlüsselkarte (hast 1)' in _evN.npc_preview(_inf, _plN)
# Wache/Soeldnerin/Polizei: Tuerzahl, Leben vorher-nachher, Sterne.
_evN.g.world.tiles = {(1, 0): EV.C.T_DOOR_LOCKED, (2, 0): EV.C.T_DOOR_LOCKED, (30, 0): EV.C.T_DOOR_LOCKED}
_guard2 = _npc('guard', faction='corp'); _guard2.hostile_to_players = lambda g: False
_guard2.target_mark = False
assert '2 verschlossene Türen' in _evN.npc_preview(_guard2, _plN)
_merc = _npc('merc', hp=80.0, maxhp=100.0)
assert 'Leben 80→160' in _evN.npc_preview(_merc, _plN)
_evN.stars = 2; _evN.g.wanted = 50.0; _cop = _npc('cop', faction='law')
assert '2 Sterne und Verdacht weg' in _evN.npc_preview(_cop, _plN)
# game.interact_desc nutzt die Vorschau statt Preis-Raten.
_evN.g.credits = 200
_d = GM.interact_desc(_evN.g, _plN, 'npc', _fix, _evN.npc_label(_fix, _plN, None), 0)
assert 'noch 5 von 5' in _d, _d
assert 'npc_preview' in open('events.py', encoding='utf-8').read()
assert 'npc_preview' in open('game.py', encoding='utf-8').read()


# Begegnungen ehrlich: Geisel/Obdachloser/Rudi/Baum ohne Heil-Farm.
class _BP:
    def __init__(self, name, hp, downed=False):
        self.name, self.hp, self.maxhp, self.downed = name, hp, 100.0, downed
        self.x = self.y = 0.0; self.items = {}
    def use_up(self, k):
        if self.items.get(k):
            self.items[k] -= 1; return True
        return False
class _BG:
    def __init__(self):
        self.players = [_BP('Lemar', 95.0), _BP('Lian', 30.0, downed=True)]
        self.credits, self.secret_shown, self.missions = 50, False, []
        self.events, self.pickups = None, []
        self.world = type('W', (), {'free_spot_near': lambda s, x, y, r: (x, y)})()
    def sfx(self, *a, **k): pass
    def toast(self, *a, **k): pass
    def float_text(self, *a, **k): pass
    def puff(self, *a, **k): pass
    def random_weapon(self, tier): return 'smg'
    def add_pickup(self, kind, x, y, **k): self.pickups.append(kind)
_bg = _BG(); _p = _bg.players[0]
_txt, _tot = GM.heal_truth(_bg, GM.HOBO_HEAL)
assert _tot == 5 and 'Lemar +5 LP' in _txt and 'Lian liegt' in _txt, _txt
_hobo = _npc('hobo', helped=False)
_txt, _ok = GM.hobo_preview(_bg, _p, _hobo)
assert _ok and '-10 Cr (danach 40)' in _txt and 'nur einmal' in _txt, _txt
GM.Game.do_interact(_bg, _p, 'npc', _hobo)
assert _bg.credits == 40 and _p.hp == 100.0 and _bg.players[1].hp == 30.0
assert _hobo.helped and _bg.secret_shown
# Zweites Mal: kein Farm, kein Geld, keine Heilung.
_p.hp = 50.0
GM.Game.do_interact(_bg, _p, 'npc', _hobo)
assert _bg.credits == 40 and _p.hp == 50.0
assert 'schon geholfen' in GM.hobo_preview(_bg, _p, _hobo)[0]
# Voll + Geheimraum bekannt: Lebkuchen wird nicht verbraucht.
_bg.players = [_BP('Lemar', 100.0), _BP('Lian', 100.0)]; _p = _bg.players[0]
_p.items = {'cookie': 1}; _hobo2 = _npc('hobo', helped=False)
_txt, _ok = GM.hobo_preview(_bg, _p, _hobo2)
assert not _ok and 'kein Kauf' in _txt, _txt
GM.Game.do_interact(_bg, _p, 'npc', _hobo2)
assert _p.items['cookie'] == 1 and not _hobo2.helped
# Fehlende Credits ehrlich, Cookie-Weg nennt Verbrauch.
_bg.credits, _bg.secret_shown, _p.items = 3, False, {}
_txt, _ok = GM.hobo_preview(_bg, _p, _hobo2)
assert not _ok and 'fehlen 7 Cr (hast 3)' in _txt, _txt
_p.items = {'cookie': 1}
assert 'verbraucht 1 Lebkuchen' in GM.hobo_preview(_bg, _p, _hobo2)[0]
# Geisel: Belohnung nur mit offenem passendem Auftrag.
_host = _npc('hostage', faction='civil'); _host.tag = 'rescue1'
assert 'keine Belohnung' in GM.hostage_preview(_bg, _host)
_bg.missions = [{'type': 'rescue', 'tag': 'rescue1', 'done': False,
                 'title': 'Geisel'}]
_txt = GM.hostage_preview(_bg, _host)
assert '+35 Cr' in _txt and '+6% LP' in _txt, _txt
_bg.missions[0]['done'] = True
assert 'keine Belohnung' in GM.hostage_preview(_bg, _host)
# Rudi + Baum: Verbrauch/Geschenke/Deckel vorher, Liegender bleibt.
assert 'verbraucht 1 Lebkuchen' in GM.interact_desc(
    _bg, _p, 'npc', _npc('reindeer'), 'Lebkuchen füttern', 0)
_p.items = {}
assert 'kein Verbrauch' in GM.interact_desc(
    _bg, _p, 'npc', _npc('reindeer'), 'Streicheln', 0)
_bg.players = [_BP('Lemar', 90.0), _BP('Lian', 20.0, downed=True)]
_tree = _MO(0, 0, 0, 'xmas_tree', used=False, base=0)
_d = GM.interact_desc(_bg, _bg.players[0], 'prop', _tree, 'Baum', 0)
assert 'Lemar +10 LP' in _d and 'Lian liegt' in _d and 'Lebkuchen' in _d, _d
GM.Game.do_interact(_bg, _bg.players[0], 'prop', _tree)
assert _bg.players[0].hp == 100.0 and _bg.players[1].hp == 20.0
assert _bg.pickups[-1] == 'cookie' and len(_bg.pickups) == 3, _bg.pickups
assert 'hobo_preview' in open('game.py', encoding='utf-8').read()


# Pickups ehrlich II: kein Kauf ohne Wirkung, exakte Zahlen, Tausch-Wahrheit.
class _PP:
    def __init__(self, guns=None, melee='fist', mods=(), items=None):
        self.name, self.x, self.y, self.spin = 'Lian', 0.0, 0.0, 0
        self.guns = guns if guns is not None else [{'key': 'pistol', 'ammo': None}]
        self.gi, self.melee, self.mods = 0, melee, list(mods)
        self.items = items or {}
    def has(self, m): return m in self.mods
    def add_mod(self, g, m): self.mods.append(m)
    def add_item(self, k): self.items[k] = self.items.get(k, 0) + 1
class _PG:
    def __init__(self, credits=100, n_players=2):
        self.credits, self.n_players, self.pickups = credits, n_players, []
    def sfx(self, *a, **k): pass
    def toast(self, *a, **k): pass
    def float_text(self, *a, **k): pass
    def add_pickup(self, kind, x, y, price=0, ammo=None, mod=None, sure=False):
        pk = {'kind': kind, 'x': x, 'y': y, 'price': price,
              'ammo': ammo, 'mod': mod}
        self.pickups.append(pk); return pk
    def give_ammo(self, p): return GM.Game.give_ammo(self, p)
_pg, _pp = _PG(), _PP()
_pk = {'kind': 'pistol', 'price': 50, 'ammo': None}
_txt, _ok = GM.pickup_preview(_pg, _pp, _pk)
assert not _ok and 'unendlich' in _txt and 'kein Kauf' in _txt, _txt
_pg.pickups = [_pk]; GM.Game.take_pickup(_pg, _pp, _pk)
assert _pg.credits == 100 and _pg.pickups == [_pk]
# Gleiche Waffe mit Mag-Schmied: Vorschau-Zahl = echte Zahl.
_pp = _PP(guns=[{'key': 'smg', 'ammo': 90}], mods=['ammo'])
_pk = {'kind': 'smg', 'price': 20, 'ammo': 24}
_txt, _ok = GM.pickup_preview(_pg, _pp, _pk)
assert _ok and '+36 Munition (90→126)' in _txt and 'Mag-Schmied' in _txt, _txt
_pg.pickups = [_pk]; GM.Game.take_pickup(_pg, _pp, _pk)
assert _pp.guns[0]['ammo'] == 126 and _pg.credits == 80 and not _pg.pickups
# Gleiche Nahkampfwaffe wird nicht verkauft.
_pp = _PP(melee='katana'); _pk = {'kind': 'katana', 'price': 60, 'ammo': None}
_txt, _ok = GM.pickup_preview(_pg, _pp, _pk)
assert not _ok and 'kein Kauf' in _txt, _txt
_pg.pickups = [_pk]; GM.Game.take_pickup(_pg, _pp, _pk)
assert _pg.credits == 80 and _pg.pickups == [_pk]
# Munition exakt je Waffe, volle/unendliche ehrlich ausgelassen.
_pp = _PP(guns=[{'key': 'pistol', 'ammo': None},
                {'key': 'smg', 'ammo': 90},
                {'key': 'shotgun', 'ammo': 56}])
_txt, _ok = GM.pickup_preview(_pg, _pp, {'kind': 'ammo', 'price': 30})
assert _ok and 'Summer +72 (90→162)' in _txt and 'Türöffner' not in _txt, _txt
_pk = {'kind': 'ammo', 'price': 30, 'ammo': None}; _pg.pickups = [_pk]
GM.Game.take_pickup(_pg, _pp, _pk)
assert _pp.guns[1]['ammo'] == 162 and _pg.credits == 50
_pp.guns[1]['ammo'] = 360
_txt, _ok = GM.pickup_preview(_pg, _pp, {'kind': 'ammo', 'price': 30})
assert not _ok and 'keine Wirkung' in _txt and 'kein Kauf' in _txt, _txt
_pg.pickups = [_pk]; GM.Game.take_pickup(_pg, _pp, _pk)
assert _pg.credits == 50 and _pg.pickups == [_pk]
# Tausch: leere Waffe verschwindet, geladene faellt mit Schusszahl.
_pp = _PP(guns=[{'key': 'smg', 'ammo': 0}, {'key': 'pistol', 'ammo': None}])
_txt, _ok = GM.pickup_preview(_pg, _pp, {'kind': 'rifle', 'price': 0, 'ammo': 60})
assert _ok and 'leer, verschwindet' in _txt, _txt
_pk = {'kind': 'rifle', 'price': 0, 'ammo': 60}; _pg.pickups = [_pk]
GM.Game.take_pickup(_pg, _pp, _pk)
assert _pp.guns[0]['key'] == 'rifle' and not _pg.pickups
_pp = _PP(guns=[{'key': 'smg', 'ammo': 17}, {'key': 'pistol', 'ammo': None}])
_txt, _ok = GM.pickup_preview(_pg, _pp, {'kind': 'rifle', 'price': 0, 'ammo': 60})
assert 'faellt hier mit 17 Schuss' in _txt, _txt
_pp = _PP()
_txt, _ok = GM.pickup_preview(_pg, _pp, {'kind': 'smg', 'price': 0, 'ammo': 180})
assert 'aktive 2. Waffe' in _txt and '180 Schuss' in _txt, _txt
# Doppel-Mod ohne Restpool / unbekannter Mod: kein Kauf, kein Absturz.
_pp = _PP(mods=list(GM.D.MODS))
_txt, _ok = GM.pickup_preview(_pg, _pp, {'kind': 'mod', 'mod': 'hp', 'price': 40})
assert not _ok and 'kein anderer Mod' in _txt, _txt
_txt, _ok = GM.pickup_preview(_pg, _pp, {'kind': 'mod', 'mod': 'gibtsnicht',
                                         'price': 40})
assert not _ok and 'unbekannter Mod' in _txt, _txt
_pp = _PP(mods=['hp'])
_txt, _ok = GM.pickup_preview(_pg, _pp, {'kind': 'mod', 'mod': 'hp', 'price': 0})
assert _ok and 'aus %d uebrigen' % (len(GM.D.MODS) - 1) in _txt, _txt
assert 'pickup_preview' in open('game.py', encoding='utf-8').read()


# Items ehrlich: kein Verbrauch ohne Wirkung, echte Zahlen, Buff nie kuerzer.
class _IP:
    def __init__(self, hp=100.0, items=None):
        self.name, self.x, self.y, self.ang = 'Lian', 0.0, 0.0, 0.0
        self.hp, self.maxhp, self.downed = hp, 100.0, False
        self.shield = 0.0
        self.buff_wine = self.buff_wine_max = 0.0
        self.buff_stim = self.buff_stim_max = 0.0
        self.chill = self.freeze = 0.0
        self.items = dict(items or {})
        self.item_sel = next(iter(self.items), None)
    def use_up(self, key):
        self.items[key] -= 1
        if self.items[key] <= 0:
            del self.items[key]
            self.item_sel = next(iter(self.items), None)
class _IG:
    def __init__(self):
        self.floats, self.toasts, self.bullets = [], [], []
    def sfx(self, *a, **k): pass
    def float_text(self, x, y, txt, col, size=16): self.floats.append(txt)
    def toast(self, txt, col=None): self.toasts.append(txt)
    def spawn_bullet(self, *a, **k): self.bullets.append(a)
_ig, _ip = _IG(), _IP(items={'cookie': 1})
_prev = GM.item_preview(_ip, 'cookie')
assert not _prev['usable'] and 'Leben voll' in _prev['text'] and 'Rudi' in _prev['text']
assert GM.Game.use_item(_ig, _ip, 'cookie') is False
assert _ip.items == {'cookie': 1} and _ip.hp == 100.0 and 'bleibt' in _ig.floats[-1]
_ip.hp = 95.0
_prev = GM.item_preview(_ip, 'cookie')
assert _prev['usable'] and _prev['heal'] == 5.0 and '+5 LP (7 verfallen)' in _prev['text']
assert GM.Game.use_item(_ig, _ip, 'cookie') is True
assert _ip.hp == 100.0 and not _ip.items and '+5 LP' in _ig.floats[-1]
_ip = _IP(hp=90.0, items={'medkit': 1})
assert '+10 LP (45 verfallen)' in GM.item_preview(_ip, 'medkit')['text']
assert GM.Game.use_item(_ig, _ip, 'medkit') is True and _ip.hp == 100.0
# Gluehwein: Barkeeper-Buff 30 s wird nie auf Item-20 s verkuerzt.
_ip = _IP(items={'gluehwein': 1}); _ip.buff_wine = _ip.buff_wine_max = 30.0
_prev = GM.item_preview(_ip, 'gluehwein')
assert not _prev['usable'] and 'Buff laeuft noch 30s' in _prev['text']
assert GM.Game.use_item(_ig, _ip, 'gluehwein') is False
assert _ip.items == {'gluehwein': 1} and _ip.buff_wine == 30.0
_ip.hp = 90.0
assert GM.Game.use_item(_ig, _ip, 'gluehwein') is True
assert _ip.hp == 100.0 and _ip.buff_wine == 30.0 and _ip.buff_wine_max == 30.0
# Fast voller Buff: kein Verbrauch fuer 0,5 s; Kaelte auftauen zaehlt echt.
_ip = _IP(items={'gluehwein': 1}); _ip.buff_wine = 19.5
assert GM.Game.use_item(_ig, _ip, 'gluehwein') is False and _ip.items
_ip.chill = 2.0
assert GM.Game.use_item(_ig, _ip, 'gluehwein') is True
assert _ip.chill == 0 and _ip.buff_wine == 20.0 and not _ip.items
# Stim: Auffrischen nur mit echtem Gewinn, Zahlen vorher.
_ip = _IP(items={'stim': 1}); _ip.buff_stim = 14.5
assert not GM.item_preview(_ip, 'stim')['usable']
assert GM.Game.use_item(_ig, _ip, 'stim') is False and _ip.items
_ip.buff_stim = 10.0
_prev = GM.item_preview(_ip, 'stim')
assert _prev['usable'] and _prev['buff_gain'] == 5.0 and '(+5s)' in _prev['text']
assert GM.Game.use_item(_ig, _ip, 'stim') is True and _ip.buff_stim == 15.0
# Schildzelle: exakter Deckel, ueber Cap (Panzerschmiedin) bleibt sie.
_ip = _IP(items={'shield': 1}); _ip.shield = 55.0
assert '+5 Schild (55→60)' in GM.item_preview(_ip, 'shield')['text']
assert GM.Game.use_item(_ig, _ip, 'shield') is True and _ip.shield == 60.0
_ip = _IP(items={'shield': 1}); _ip.shield = 120.0
assert GM.Game.use_item(_ig, _ip, 'shield') is False and _ip.items and _ip.shield == 120.0
# Schluesselkarte/Wurf/unbekannt/am Boden.
_ip = _IP(items={'keycard': 1, 'grenade': 1})
assert GM.Game.use_item(_ig, _ip, 'keycard') is False and _ip.items['keycard'] == 1
assert GM.Game.use_item(_ig, _ip, 'grenade') is True and len(_ig.bullets) == 1
assert GM.Game.use_item(_ig, _ip, 'gibtsnicht') is False
_ip.downed = True
assert not GM.item_preview(_ip, 'keycard')['usable']
# HUD-Zeile: echte Wirkung, passt ins Panel, Sperrstrich am Icon.
_ip = _IP(items={'cookie': 2})
_info = GM.item_preview(_ip, 'cookie')
_line = _UI._item_line({'item': 'cookie', 'item_info': _info})
assert _line and 'Leben voll' in _line[0]
assert _UI._render(_line[0], _line[2], _line[1], True).get_width() <= 328
_surf = pygame.Surface((1280, 720), pygame.SRCALPHA)
_pd = {'name': 'Lian', 'brother': 'small', 'cls': 'runner', 'color': (0, 220, 255),
       'hp': 100, 'maxhp': 100, 'shield': 0, 'gun': None, 'melee': 'fist',
       'gun2': None, 'item': 'cookie', 'item_count': 2, 'item_info': _info,
       'ability': 1.0, 'ability_name': 'Dash', 'waerme': 80, 'ram': None,
       'dodge': 1.0, 'melee_cd': 1.0, 'dash_win': 0.0}
_UI._hud_player(_surf, _pd, 0, 0.0)
assert _surf.get_at((12 + 126 + 16, 720 - 12 - 146 + 78 + 14))[:3] == (255, 170, 80)
assert 'used=bool(used)' in open('telemetry.py', encoding='utf-8').read()
assert 'item_preview' in open('game.py', encoding='utf-8').read()


# Faehigkeiten ehrlich: keine Abklingzeit ohne Wirkung, echte Zahlen.
class _AP:
    def __init__(self, cls, name='Lian', hp=100.0, x=0.0, y=0.0):
        self.cls, self.cdef = cls, GM.D.CLASSES[cls]
        self.name, self.x, self.y, self.ang, self.r = name, x, y, 0.0, 14.0
        self.hp, self.maxhp, self.downed = hp, 100.0, False
        self.acd, self.invuln, self.burn = 0.0, 0.0, 0.0
        self.cloak = self.cloak_max = 0.0; self.ambush = False
        self.charge_t, self.ab_hint, self.color = 0.0, True, (0, 220, 255)
        self.ram, self.quickhack_i = 10.0, 0
    def has(self, m): return False
    def knock(self, x, y): self.knocked = (x, y)
class _AG:
    def __init__(self, players, active=(), box_free=True, qh=None):
        self.players, self.active = list(players), list(active)
        self.floats, self.bullets, self.pickups, self.hurts = [], [], [], []
        self.beams = []; self.qh = qh; self.qh_result = True
        self.world = type('W', (), {
            'box_free': lambda s, x, y, r: box_free,
            'free_spot_near': lambda s, x, y, r: (x, y)})()
    def sfx(self, *a, **k): pass
    def float_text(self, x, y, txt, col, size=16): self.floats.append(txt)
    def toast(self, *a, **k): pass
    def ring(self, *a, **k): pass
    def puff(self, *a, **k): pass
    def shake(self, *a, **k): pass
    def light_flash(self, *a, **k): pass
    def noise(self, *a, **k): pass
    def hurt(self, n, dmg, kind, src, cause=None): self.hurts.append((n, dmg, kind, cause))
    def spawn_bullet(self, *a, **k): self.bullets.append(a)
    def add_pickup(self, kind, x, y, **k): self.pickups.append(kind)
    def do_revive(self, o, frac=0.4):
        o.downed, o.hp = False, o.maxhp * frac
    def quickhack_preview(self, p): return self.qh
    def quickhack(self, p): return self.qh_result
# Nanowolke: voll = keine Abklingzeit, gedeckelt exakt, Bruder weit weg.
_med, _bro = _AP('medic'), _AP('runner', 'Lemar')
_ag = _AG([_med, _bro])
_prev = GM.ability_preview(_ag, _med)
assert not _prev['usable'] and 'keine Wirkung' in _prev['text'], _prev
assert GM.Game.use_ability(_ag, _med) is False and _med.acd == 0.0
assert 'keine Abklingzeit' in _ag.floats[-1]
_med.hp, _bro.hp = 95.0, 70.0
_prev = GM.ability_preview(_ag, _med)
assert _prev['usable'] and _prev['heal'] == 35.0 and '+35 LP' in _prev['text'], _prev
assert GM.Game.use_ability(_ag, _med) is True
assert (_med.hp, _bro.hp, _med.acd) == (100.0, 100.0, 17.0)
assert '+5 LP' in _ag.floats and '+30 LP' in _ag.floats, _ag.floats
_med.acd, _bro.hp, _bro.downed = 0.0, 20.0, True
_prev = GM.ability_preview(_ag, _med)
assert _prev['usable'] and _prev['revive'] and 'Bruder auf' in _prev['text']
assert GM.Game.use_ability(_ag, _med) is True
assert not _bro.downed and _bro.hp == 40.0
_med.acd, _bro.hp, _bro.x = 0.0, 50.0, 300.0
_prev = GM.ability_preview(_ag, _med)
assert not _prev['usable'] and 'zu weit' in _prev['detail'], _prev
assert GM.Game.use_ability(_ag, _med) is False and _med.acd == 0.0
_bro.x, _bro.hp, _med.burn = 0.0, 100.0, 3.0
assert GM.ability_preview(_ag, _med)['usable']
assert GM.Game.use_ability(_ag, _med) is True and _med.burn == 0.0
# Tarnfeld: 0,5 s Auffrischen blockiert, echtes Auffrischen nie kuerzer.
_ghost = _AP('ghost'); _ghost.cloak, _ghost.cloak_max = 5.5, 30.0
_ag = _AG([_ghost])
_prev = GM.ability_preview(_ag, _ghost)
assert not _prev['usable'] and _prev['buff_gain'] == 0.5, _prev
assert GM.Game.use_ability(_ag, _ghost) is False
assert _ghost.acd == 0.0 and _ghost.cloak == 5.5
_ghost.cloak = 4.0
_prev = GM.ability_preview(_ag, _ghost)
assert _prev['usable'] and _prev['buff_gain'] == 2.0 and '(+2s)' in _prev['text']
assert GM.Game.use_ability(_ag, _ghost) is True
assert _ghost.cloak == 6.0 and _ghost.cloak_max == 30.0 and _ghost.acd == 9.0
# Fernhack: kein Ziel/RAM fehlt ohne Abklingzeit, Rennen ins Leere auch.
_hack = _AP('hacker')
_ag = _AG([_hack], qh={'state': 'no_target', 'qname': 'Übernahme', 'ram': 10.0})
assert not GM.ability_preview(_ag, _hack)['usable']
assert GM.Game.use_ability(_ag, _hack) is False and _hack.acd == 0.0
_ag.qh = {'state': 'unaffordable', 'qname': 'Übernahme', 'ram': 2.0,
          'label': 'Safe', 'cost': 3}
_prev = GM.ability_preview(_ag, _hack)
assert not _prev['usable'] and 'RAM fehlt' in _prev['text'], _prev
assert GM.Game.use_ability(_ag, _hack) is False and _hack.acd == 0.0
_ag.qh = {'state': 'ready', 'qname': 'Übernahme', 'ram': 10.0,
          'label': 'Safe', 'cost': 3}
_ag.qh_result = False
assert GM.Game.use_ability(_ag, _hack) is False and _hack.acd == 0.0
# Blitzschritt: Wand ehrlich nur Schutz, offen Weg/Ziel/Schaden exakt.
_run = _AP('runner'); _ag = _AG([_run], box_free=False)
_prev = GM.ability_preview(_ag, _run)
assert _prev['usable'] and 'Wand/Schutz' in _prev['text'], _prev
assert GM.Game.use_ability(_ag, _run) is True
assert _run.x == 0.0 and _run.invuln == 0.35 and _run.acd == 3.0
_run = _AP('runner')
_enemy = type('E', (), {'x': 100.0, 'y': 0.0, 'r': 14.0, 'dead': False,
                        'faction': 'gang', 'boss': False, 'st': {'flee': False}})()
_ag = _AG([_run], active=[_enemy], box_free=True)
_prev = GM.ability_preview(_ag, _run)
assert _prev['targets'] == 1 and abs(_prev['distance_m'] - 187.0 / GM.T) < 0.01, _prev
assert GM.Game.use_ability(_ag, _run) is True and _run.x == 187.0
assert _ag.hurts == [(_enemy, 22, 'shock', 'laut')], _ag.hurts
# Rammbock/Boeller/Bescherung wirken immer, Unbekannt nie.
for _cls in ('tank', 'pyro', 'santa'):
    _p = _AP(_cls); _ag = _AG([_p])
    assert GM.ability_preview(_ag, _p)['usable'], _cls
    assert GM.Game.use_ability(_ag, _p) is True and _p.acd == _p.cdef['cd']
    if _cls == 'tank': assert _p.charge_t == 0.42 and _p.invuln == 0.55
    if _cls == 'pyro': assert len(_ag.bullets) == 1
    if _cls == 'santa': assert len(_ag.bullets) == 5 and len(_ag.pickups) == 3
_p = _AP('runner'); _p.cdef = dict(_p.cdef, ability='gibtsnicht')
_ag = _AG([_p])
assert GM.Game.use_ability(_ag, _p) is False and _p.acd == 0.0
# HUD: blockierte Faehigkeit lesbar + Sperrstrich, Telemetrie nur used.
_pd['ability_name'] = 'Nanowolke · keine Wirkung'
_pd['ability_info'] = {'usable': False, 'text': _pd['ability_name']}
_surf = pygame.Surface((1280, 720), pygame.SRCALPHA)
_UI._hud_player(_surf, _pd, 0, 0.0)
assert _surf.get_at((12 + 196 + 69, 720 - 12 - 146 + 78 + 22))[:3] == (255, 170, 80)
assert 'used = o_abil(self, p)' in open('telemetry.py', encoding='utf-8').read()
assert 'ability_preview' in open('game.py', encoding='utf-8').read()


# Waffen/Nachladen ehrlich: Wechsel pausiert, Zweitwaffe sichtbar, Leer ehrlich.
import actors as _WA
import inputs as _WIN
# gun_state: Magazin/Reserve/Zustand aus einer Rechnung, kaputte Werte geklemmt.
_g = _WA.make_gun('smg', 35)
assert _g['mag'] == 30 and _WA.gun_state(_g)['reserve'] == 5
assert _WA.gun_state(_g)['ammo_text'] == '30/5'
_g['mag'] = 99
assert _WA.gun_state(_g)['mag'] == 30
_g = _WA.make_gun('pistol')
assert _g['ammo'] is None and _WA.gun_state(_g)['ammo_text'] == '12/∞'
_g = _WA.make_gun('shotgun', 4)
assert _g['mag'] == 4 and _WA.gun_state(_g)['state'] == 'reserve_leer'
_g['ammo'], _g['mag'] = 0, 0
assert _WA.gun_state(_g)['state'] == 'leer' and not _WA.gun_state(_g)['can_fire']
_g = _WA.make_gun('smg', 40); _g['mag'] = 10
_st = _WA.gun_state(_g, shot_t=1.2)
assert abs(_st['reload_in'] - 1.0) < 1e-9 and abs(_st['reload_dur'] - 0.72) < 1e-9, _st
_g['mag'] = 0
_st = _WA.gun_state(_g, shot_t=0.0)
assert _st['reload_in'] == 0.0 and _st['reload_dur'] == 1.2, _st
assert _WA.gun_state({'key': 'gibtsnicht'}) is None
assert _WA.gun_state({'key': 'smg', 'ammo': float('nan'), 'mag': float('inf')})['state'] == 'leer'
# Restore klemmt Magazin auf Gesamtzahl, kein fremdes Nachladen.
_wp = _WA.Player(None, 0, {'dev': 'kb', 'brother': 'big', 'cls': 'tank'})
_wp.restore_state({'guns': [{'key': 'smg', 'ammo': 5, 'mag': 99}], 'gi': 0})
assert _wp.guns[0]['mag'] == 5 and _wp.guns[0]['reload_t'] == 0.0
class _WG:
    def __init__(self):
        self.time, self.floats, self.shots = 10.0, [], []
        self.weather = type('W', (), {'move_mult': 1.0})()
        self.world = type('W', (), {
            'tile': lambda s, x, y: 0,
            'move': lambda s, x, y, dx, dy, r: (x + dx, y + dy, 0, 0),
            'outdoor_px': lambda s, x, y: False})()
    def sfx(self, *a, **k): pass
    def float_text(self, x, y, txt, col, size=16): self.floats.append(txt)
    def noise(self, *a, **k): pass
    def puff(self, *a, **k): pass
    def ring(self, *a, **k): pass
    def open_doors_near(self, p): pass
    def aim_assist(self, p, ang, cone): return ang
    def other(self, p): return None
    def fire_weapon(self, p, key, ang, mult): self.shots.append(key)
    def melee_attack(self, *a, **k): pass
    def use_ability(self, p): pass
    def use_item(self, p, key): pass
    def interact(self, p, inp, dt): pass
def _winp(**kw):
    i = _WIN.PlayerInput()
    for k, v in kw.items(): setattr(i, k, v)
    return i
# Nachladen pausiert beim Wechsel und laeuft danach weiter statt neu.
_wg = _WG()
_wp = _WA.Player(None, 0, {'dev': 'kb', 'brother': 'big', 'cls': 'medic'})
_wp.x = _wp.y = 500.0
_wp.guns = [_WA.make_gun('smg', 40), _WA.make_gun('pistol')]
_wp.guns[0]['mag'] = 0
_wp.gi, _wp.reload_gun, _wp.shot_t = 0, None, 0.0
_wp.update(_wg, _winp(), 0.1)          # leeres Magazin: Nachladen startet (1,2 s)
assert _wp.reload_t > 1.0, _wp.reload_t
_wp.update(_wg, _winp(switch_p=True), 0.1)
assert _wp.gi == 1 and _wp.guns[0]['reload_t'] > 1.0, _wp.guns[0]
_paused = _wp.guns[0]['reload_t']
for _ in range(30):                    # 3 s mit Zweitwaffe: pausiert, nicht fertig
    _wp.update(_wg, _winp(), 0.1)
assert _wp.guns[0]['reload_t'] == _paused and _wp.guns[0]['mag'] == 0
_wp.update(_wg, _winp(switch_p=True), 0.1)
assert _wp.gi == 0 and 0 < _wp.reload_t < _paused, _wp.reload_t
assert any('lädt' in f for f in _wg.floats), _wg.floats
for _ in range(20):
    _wp.update(_wg, _winp(), 0.1)
assert _wp.reload_t == 0.0 and _wp.guns[0]['mag'] == 30, _wp.guns[0]
# Feuer-Tap waehrend Nachladen feuert genau einmal danach, nicht verloren.
_wg = _WG()
_wp.guns[0]['mag'] = 0; _wp.reload_gun = None; _wp.shot_t = 0.0; _wp.fire_cd = 0.0
_wp.update(_wg, _winp(), 0.1)
assert _wp.reload_t > 1.0
_wp.update(_wg, _winp(fire_p=True), 0.1)
for _ in range(20):
    _wp.update(_wg, _winp(), 0.1)
assert _wg.shots == ['smg'], _wg.shots
assert _wp.guns[0]['ammo'] == 39 and _wp.guns[0]['mag'] == 29, _wp.guns[0]
# Leer-Feuer wechselt ehrlich zur geladenen Waffe und sagt es.
_wg = _WG()
_wp.guns = [_WA.make_gun('smg', 0), _WA.make_gun('shotgun', 10)]
_wp.gi, _wp.reload_gun, _wp.empty_t, _wp.fire_cd = 0, None, 0.0, 0.0
_wp.update(_wg, _winp(fire_p=True), 0.05)
assert _wp.gi == 1 and not _wg.shots
assert any('Wechsel zu Türöffner (6/4)' in f for f in _wg.floats), _wg.floats
# Beide leer / nur eine Waffe: ehrlicher Text statt stillem Druck.
_wg = _WG()
_wp.guns = [_WA.make_gun('smg', 0), _WA.make_gun('shotgun', 0)]
_wp.gi, _wp.reload_gun, _wp.empty_t, _wp.fire_cd = 0, None, 0.0, 0.0
_wp.update(_wg, _winp(fire_p=True), 0.05)
assert _wp.gi == 0 and any('keine geladene Waffe' in f for f in _wg.floats)
_wg = _WG()
_wp.guns = [_WA.make_gun('smg', 40)]; _wp.gi, _wp.reload_gun = 0, None
_wp.update(_wg, _winp(switch_p=True), 0.05)
assert any('Keine zweite Schusswaffe' in f for f in _wg.floats)
assert not _wp.buf.peek('switch')
# HUD: Zweitwaffe leer = rotes X + Munitionstext, aktiv Reserve leer als Text.
_pd['gun'], _pd['ammo'], _pd['mag'], _pd['magsize'] = 'shotgun', 4, 4, 6
_pd['gun_info'] = _WA.gun_state(_WA.make_gun('shotgun', 4))
_pd['gun2'] = 'smg'
_pd['gun2_info'] = _WA.gun_state(_WA.make_gun('smg', 0))
_pd['reload'], _pd['reload_s'], _pd['charge_s'] = 0.0, 0.0, None
_surf = pygame.Surface((1280, 720), pygame.SRCALPHA)
_UI._hud_player(_surf, _pd, 0, 0.0)
_y0 = 720 - 12 - 146
assert _surf.get_at((12 + 92 + 14, _y0 + 78 + 14))[:3] == (255, 90, 70)
assert 'gun_state' in open('actors.py', encoding='utf-8').read()
assert 'gun2_info' in open('game.py', encoding='utf-8').read()

# Schwarzmarkt/Segen ehrlich: Kauf-Folge steht VOR dem Zahlen da.
_pg = _PG(credits=2000)
_pp = _PP(mods=[])
_bm1 = {'kind': 'mod', 'mod': 'hp', 'price': 600, 'bm': True}
_bm2 = {'kind': 'mod', 'mod': 'shield', 'price': 600, 'bm': True}
_pg.pickups = [_bm1, _bm2]
_txt, _ok = GM.pickup_preview(_pg, _pp, _bm1)
assert _ok and 'packt' in _txt and GM.D.MODS['shield']['name'] in _txt \
    and 'eins pro Ebene' in _txt, _txt
_txt, _ok = GM.pickup_preview(_pg, _pp, _bm2)
assert _ok and GM.D.MODS['hp']['name'] in _txt, _txt
# Wirkungsloses Schwarzmarkt-Implantat: kein Kauf, anderes bleibt.
_pp = _PP(mods=list(GM.D.MODS))
_txt, _ok = GM.pickup_preview(_pg, _pp, _bm1)
assert not _ok and 'packt' not in _txt and 'kein Kauf' in _txt, _txt
# Letztes Implantat sagt es ehrlich statt Wegpacken zu versprechen.
_pp = _PP(mods=[]); _pg.pickups = [_bm1]
_txt, _ok = GM.pickup_preview(_pg, _pp, _bm1)
assert _ok and 'letztes Implantat' in _txt and 'packt' not in _txt, _txt
# Normales Mod-Pickup ohne bm: keine Schwarzmarkt-Zeile.
_txt, _ok = GM.pickup_preview(_pg, _pp, {'kind': 'mod', 'mod': 'hp',
                                         'price': 0})
assert _ok and 'Schwarzmarkt' not in _txt, _txt
# Segen: 50 %, einmal, Ebenenende, fehlende Credits, Liegende exakt.
import events as _EV
_txt = _EV.bless_preview(500, 120)
assert '50% Leben' in _txt and 'einmal' in _txt \
    and 'verfällt am Ebenenende' in _txt and '380 Cr übrig' in _txt, _txt
_txt = _EV.bless_preview(50, 120)
assert 'fehlen 70 Cr (hast 50)' in _txt, _txt
_txt = _EV.bless_preview(500, 120, ['Lian'])
assert 'Lian steht sofort mit 50% Leben auf' in _txt, _txt
_txt = _EV.bless_preview(500, 120, ['Lemar', 'Lian'])
assert 'nur Lemar steht sofort' in _txt and 'Lian bleibt liegen' in _txt, _txt
_txt = _EV.bless_preview(float('nan'), float('inf'))
assert 'danach 0 Cr übrig' in _txt, _txt
assert 'bless_preview' in open('events.py', encoding='utf-8').read()
assert 'BLESS_REVIVE_FRAC' in open('game.py', encoding='utf-8').read() \
    or 'bless_preview' in open('game.py', encoding='utf-8').read()

# Safe/Mainframe ehrlich: Weg, Belohnung, Alarm/Trace vor dem Druck.
class _OP:
    def __init__(self, cls='runner', items=None):
        self.cls, self.items = cls, items or {}
        self.name, self.x, self.y = 'Lian', 0.0, 0.0
        self.downed, self.hp, self.maxhp = False, 100.0, 100.0
    def use_up(self, k):
        self.items[k] = self.items.get(k, 0) - 1
        if self.items[k] <= 0:
            del self.items[k]
class _OG:
    def __init__(self, missions, alarm=0.0, trace=25.0):
        self.missions, self.alarm, self.credits = missions, alarm, 0
        self.total_credits, self.approach_counts = 0, {}
        self.last_approach, self.time = None, 0.0
        self.players = [_OP()]
        self.npcs = [_MO(0, 100, 0, 'guard'), _MO(0, 2000, 0, 'guard')]
        for _n in self.npcs:
            _n.alert = lambda *a, **k: None
        self.floats, self.drops = [], []
        self.events = type('E', (), {'trace': trace,
                                     'prop_interact': lambda s, o, p: False})()
    def sfx(self, *a, **k): pass
    def toast(self, *a, **k): pass
    def puff(self, *a, **k): pass
    def float_text(self, x, y, txt, *a, **k): self.floats.append(txt)
    def drop_credits(self, x, y, amount): self.drops.append(amount)
    def update_objectives(self): pass
    def all_done(self): pass
    def complete(self, m, approach=None): return GM.Game.complete(self, m, approach)
    def alarm_on(self, x, y, msg=None): return GM.Game.alarm_on(self, x, y, msg)
    def open_safe(self, pr, p, approach=None):
        return GM.Game.open_safe(self, pr, p, approach)
def _omission(tag=7, title='Tresor'):
    return {'type': 'steal', 'tag': tag, 'title': title, 'desc': '',
            'done': False}
_safe = _MO(7, 0, 0, 'safe'); _safe.base = 0
_og = _OG([_omission()])
_txt, _ok = GM.objective_prop_preview(_og, _OP(), _safe)
assert _ok and 'gewalt, +30 Cr' in _txt and 'ALARM 14,0 s' in _txt \
    and '1 Konzernwache(n) in 700px' in _txt and '330px' in _txt \
    and 'Beute 25-50 Cr' in _txt, _txt
_og = _OG([_omission()], alarm=10.0)
_txt, _ok = GM.objective_prop_preview(_og, _OP(items={'keycard': 2}), _safe)
assert _ok and 'leise, +45 Cr' in _txt and 'verbraucht 1 Karte (hast 2)' in _txt \
    and 'Alarm 10,0s -> 6,0s' in _txt and 'ALARM' not in _txt, _txt
_txt, _ok = GM.objective_prop_preview(_og, _OP('hacker'), _safe)
assert _ok and 'hack, +40 Cr' in _txt and 'Trace 25 -> 15' in _txt, _txt
_mf = _MO(7, 0, 0, 'mainframe'); _mf.base = 0
_txt, _ok = GM.objective_prop_preview(_og, _OP(), _mf)
assert _ok and 'leise, +45 Cr' in _txt and 'frisst den Leise-Alarmbonus' in _txt \
    and 'keine Beute-Credits' in _txt, _txt
_txt, _ok = GM.objective_prop_preview(_OG([]), _OP(), _mf)
assert not _ok and 'kein Alarm' in _txt, _txt
_txt, _ok = GM.objective_prop_preview(_OG([]), _OP(), _safe)
assert _ok and 'kein offener Auftrag' in _txt, _txt
# Ausfuehrung bucht denselben Weg: Knacken ist Gewalt, nicht Leise.
_og = _OG([_omission()]); _safe = _MO(7, 0, 0, 'safe'); _safe.base = 0
GM.Game.do_interact(_og, _OP(), 'prop', _safe)
assert _safe.used and _og.missions[0]['approach'] == 'gewalt' \
    and _og.missions[0]['reward'] == 30 and _og.credits == 30 \
    and _og.alarm == GM.ALARM_SECONDS and len(_og.drops) == 1 \
    and 25 <= _og.drops[0] <= 50, (_og.missions, _og.credits, _og.alarm)
# Mainframe ohne offenen Auftrag: kein reiner Straf-Alarm, bleibt unbenutzt.
_og = _OG([]); _mf = _MO(7, 0, 0, 'mainframe'); _mf.base = 0
GM.Game.do_interact(_og, _OP(), 'prop', _mf)
assert not _mf.used and _og.alarm == 0 and _og.credits == 0 \
    and any('kein Alarm' in f for f in _og.floats), (_mf.used, _og.alarm)
# Mainframe als Hacker: Trace sinkt echt, Alarm danach trotzdem 14 s.
_og = _OG([_omission()]); _mf = _MO(7, 0, 0, 'mainframe'); _mf.base = 0
GM.Game.do_interact(_og, _OP('hacker'), 'prop', _mf)
assert _mf.used and _og.missions[0]['approach'] == 'hack' \
    and _og.credits == 40 and _og.events.trace == 15.0 \
    and _og.alarm == GM.ALARM_SECONDS, (_og.missions, _og.events.trace)
assert 'objective_prop_preview' in open('game.py', encoding='utf-8').read()

# Cyber-Mods ehrlich: einmal installieren, Restore ohne Inflation,
# Magnet-Rest-Cent, Frost ohne Verkuerzen, Karten = Ausfuehrung.
import actors as _MA, game as _MG, ui as _MU, math as _MM
_mp = _MA.Player(None, 0, {'dev': 'kb', 'brother': 'big', 'cls': 'tank'})
_base_hp = _mp.maxhp; _mp.hp = 40.0
assert _mp.add_mod(None, 'hp') is True
assert (_mp.maxhp, _mp.hp) == (_base_hp + 25, 65.0)
assert _mp.add_mod(None, 'hp') is False
assert (_mp.maxhp, _mp.hp, _mp.mods) == (_base_hp + 25, 65.0, ['hp'])
assert _mp.add_mod(None, 'gibtsnicht') is False and _mp.mods == ['hp']
assert _mp.add_mod(None, 'shield') is True and _mp.shield == 20.0
_mp.shield = 3.0
assert _mp.add_mod(None, 'shield') is False and _mp.shield == 3.0
_mp.restore_state({'mods': ['hp', 'hp', 'shield', 'shield', 'gibtsnicht'],
             'maxhp': 9999, 'hp': float('nan'), 'shield': 999,
             'max_shield': 25})
assert _mp.mods == ['hp', 'shield'], _mp.mods
assert _mp.maxhp == _base_hp + 25 and _mp.hp == _mp.maxhp
assert _mp.shield == 120.0 and _mp.max_shield == 20.0
_mp.restore_state({'mods': [], 'hp': 50, 'shield': 45, 'max_shield': 25})
assert _mp.maxhp == _base_hp and _mp.shield == 45.0 and _mp.max_shield == 0.0
assert _mp.export_state()['mods'] == []
# Geldmagnet: +25% exakt ueber Rest-Cent, kein Gratis-Credit.
_frac, _sum = 0.0, 0
for _ in range(4):
    _v, _frac = _MG.credit_value(5, True, _frac); _sum += _v
assert (_sum, _frac) == (25, 0.0), (_sum, _frac)
assert _MG.credit_value(0, True, 0.5) == (0, 0.5)
assert _MG.credit_value(float('nan'), True, 0.0) == (0, 0.0)
assert _MG.credit_value(-3, True, 0.25) == (0, 0.25)
assert _MG.credit_value(5, False, 0.5) == (5, 0.5)
class _MP2:
    def __init__(self, x, mods=()):
        self.x, self.y, self.downed, self.mods = x, 0.0, False, list(mods)
    def has(self, m): return m in self.mods
class _MG2:
    def __init__(self, players):
        self.players, self.credits, self.total_credits = players, 0, 0
        self._magnet_frac, self.pickups = 0.0, []
        self.props, self.lights_static = [], []
    def sfx(self, *a, **k): pass
    def float_text(self, *a, **k): pass
    def give_ammo(self, p): return False
# Magnet-Bruder im Radius, anderer beruehrt zuerst: Bonus gilt trotzdem.
_mg = _MG2([_MP2(10), _MP2(100, ['magnet'])])
_mg.pickups = [{'kind': 'credits', 'x': 0.0, 'y': 0.0, 't': 1.0,
                'price': 0, 'val': 5}]
_MG.Game.update_pickups(_mg, 0.1)
assert _mg.credits == 6 and abs(_mg._magnet_frac - 0.25) < 1e-9
assert not _mg.pickups
# Ziehen genau einmal, auch wenn beide Brueder Magnet haben.
_mg = _MG2([_MP2(100, ['magnet']), _MP2(-100, ['magnet'])])
_pk = {'kind': 'credits', 'x': 0.0, 'y': 0.0, 't': 1.0, 'price': 0, 'val': 5}
_mg.pickups = [_pk]
_MG.Game.update_pickups(_mg, 0.1)
assert abs(_pk['x']) <= 33.0 + 1e-9, _pk
# Frostkern: verkuerzt nie, frisst Schock/Brand nicht, Boss friert nicht.
class _MN:
    def __init__(self, boss=False, slow=0.0):
        self.is_player, self.boss, self.psycho = False, boss, False
        self.body, self.faction, self.state = 'flesh', 'gang', 'combat'
        self.st = {'flee': False}
        self.hp, self.shield, self.x, self.y = 100.0, 0.0, 0.0, 0.0
        self.freeze, self.sleep, self.chill = 0.0, 0.0, 0.0
        self.slow, self.stun, self.burn, self.flash = slow, 0.0, 0.0, 0.0
        self.boss_outcome, self.name, self.kind = None, 'Test', 'thug'
        self.dead, self.r, self.downed = False, 14.0, False
    def knock(self, *a): pass
    def on_hit(self, *a): pass
class _MS:
    is_player, psycho, cls = True, False, 'tank'
    def has(self, m): return m == 'frost'
class _MH:
    time, cfx = 0.0, None
    def float_text(self, *a, **k): pass
    def puff(self, *a, **k): pass
    def sfx(self, *a, **k): pass
    def toast(self, *a, **k): pass
    def kill(self, *a, **k): pass
_orig_rand = _MG.random.random
try:
    _MG.random.random = lambda: 0.0          # Einfrier-Prozentsatz trifft
    _n = _MN(slow=5.0)
    _MG.Game.hurt(_MH(), _n, 10, 'kinetic', _MS())
    assert _n.freeze == 4.0 and _n.slow == 5.0, (_n.freeze, _n.slow)
    _n = _MN(boss=True, slow=0.0)
    _MG.Game.hurt(_MH(), _n, 10, 'kinetic', _MS())
    assert _n.freeze == 0.0 and _n.slow == 2.0, (_n.freeze, _n.slow)
    _MG.random.random = lambda: 0.99         # kein Proc
    _n = _MN(slow=5.0)
    _MG.Game.hurt(_MH(), _n, 10, 'shock', _MS())
    assert _n.stun == 0.45 and _n.slow == 5.0, (_n.stun, _n.slow)
    _n = _MN()
    _MG.Game.hurt(_MH(), _n, 10, 'fire', _MS())
    assert _n.burn == 2.5 and _n.slow == 1.5, (_n.burn, _n.slow)
finally:
    _MG.random.random = _orig_rand
# Ricochet-Grenzen stehen im Code und auf der Karte.
_gsrc = open('game.py', encoding='utf-8').read()
assert "special in (None, 'pierce', 'sleep', 'freeze')" in _gsrc
assert 'Spezialgeschosse unverändert' in D.MODS['ricochet']['desc']
# Alle 20 Karten: Wahrheitszeile vorhanden, Zahlen aus BAL.
for _k in D.MODS:
    _t = _MU.mod_truth(_k, dict(hp=40, maxhp=100, shield=45,
                                cls='tank', mods=['brother']))
    assert _t, _k
assert _MU.mod_truth('shield', dict(shield=45)).startswith('Schild 45 bleibt')
assert _MU.mod_truth('shield', dict(shield=10)).startswith('Sofort +10')
assert '150 statt 70' in _MU.mod_truth('magnet', {})
assert '330 px' in _MU.mod_truth('drone', {})
assert D.BAL['magnet_mult'] == 1.25 and D.BAL['frost_freeze_chance'] == 0.1
# Mod-Kauf: Installation verweigert = Preis zurueck, Pickup bleibt.
class _MR(_PP):
    def add_mod(self, g, m): return False
_pg2, _pp2 = _PG(credits=100), _MR()
_pk2 = {'kind': 'mod', 'mod': 'hp', 'price': 40, 'ammo': None}
_pg2.pickups = [_pk2]
_MG.Game.take_pickup(_pg2, _pp2, _pk2)
assert _pg2.credits == 100 and _pg2.pickups == [_pk2]
assert 'credit_value' in _gsrc and 'r is not False' in open(
    'telemetry.py', encoding='utf-8').read()


# Klassen ehrlich: Ueberraschung/Zustand nie multipliziert (x18-Bug),
# Klassenwerte eine Quelle fuer Karte und Ausfuehrung.
class _CS:
    is_player, psycho = True, False
    def __init__(self, cls): self.cls = cls
    def has(self, m): return False
def _cn(state='calm', sleep=0.0, freeze=0.0, boss=False):
    n = _MN(boss=boss); n.state, n.sleep, n.freeze = state, sleep, freeze
    n.hp = 1000.0
    return n
_ghost_src, _tank_src = _CS('ghost'), _CS('tank')
assert GM.surprise_mult(_ghost_src, _cn(sleep=5), ambush=True, direct=True)[0] == 3.0
assert GM.surprise_mult(_ghost_src, _cn(), direct=True)[0] == 3.0
assert GM.surprise_mult(_tank_src, _cn(), direct=True)[0] == 2.0
assert GM.surprise_mult(_tank_src, _cn(), direct=False)[0] == 1.0  # Drohne/Item
assert GM.surprise_mult(_ghost_src, _cn(boss=True), direct=True)[0] == 1.0
assert GM.surprise_mult(_ghost_src, _cn(boss=True), ambush=True, direct=True)[0] == 3.0
# Echter hurt(): Tarnungs-Schaden (30 = 10x3) + ahnungslos + Schlaf bleibt 30.
_n = _cn(sleep=5.0)
assert GM.Game.hurt(_MH(), _n, 30, 'kinetic', _ghost_src,
                    ambush=True, direct=True) == 30.0 and _n.hp == 970.0
_n = _cn(state='combat', freeze=4.0)
assert GM.Game.hurt(_MH(), _n, 30, 'blade', _ghost_src, melee=True,
                    ambush=True, direct=True) == 42.0  # 30 enthaelt Tarnungs-x3 schon; Klinge/Fleisch 1,4, kein zweites x3
assert _n.freeze == 0.0
_n = _cn()
assert GM.Game.hurt(_MH(), _n, 10, 'kinetic', _tank_src, direct=True) == 20.0
_n = _cn()
assert GM.Game.hurt(_MH(), _n, 10, 'kinetic', _tank_src, direct=False) == 10.0
# Klassenwerte/Text: keine alte Sofort-Luege, exakte Zeiten/Zahlen.
assert 'sofort' not in D.CLASSES['hacker']['passive']
assert '0,35 s' in D.CLASSES['hacker']['passive']
assert '520×420' in D.CLASSES['hacker']['passive']
assert 'Nach 8 s' in D.CLASSES['medic']['passive']
assert 'stapelt nicht' in D.CLASSES['ghost']['adesc']
assert 'Keine zusätzliche Passive' in D.CLASSES['santa']['passive']
assert GM.ABILITY_CLOAK_SECONDS == D.BAL['cloak_seconds'] == 6.0
assert GM.ABILITY_DASH_DAMAGE == D.BAL['dash_damage'] == 22
assert abs(GM.revive_hold_seconds(_AP('medic')) /
           GM.revive_hold_seconds(_AP('runner')) - 0.5) < 1e-9
for _cls in list(D.CLASS_ORDER) + ['santa']:
    _plan = _UI.class_card_plan(_cls)
    assert _plan['fits'] and _plan['height'] <= 452, (_cls, _plan['height'])
    assert ' '.join(_plan['ability_lines']) == D.CLASSES[_cls]['adesc'], _cls
    assert ' '.join(_plan['passive_lines']) == D.CLASSES[_cls]['passive'], _cls
_gsrc = open('game.py', encoding='utf-8').read()
assert 'def surprise_mult' in _gsrc and "b.direct = True; b.special = 'deflect'" in _gsrc
assert 'break_cloak()   # Wurf ist ein Angriff' in _gsrc


# Elite-Affixe ehrlich: alle Namen sichtbar, Tarnung wirklich versteckt,
# kein Crash/Gratis-Heil durch unbekannte/doppelte Affixe, Zahlen eine Quelle.
class _AffixG:
    floor = 1; n_players = 2; players = []
    def __init__(self, near=False): self._near = near
    def near_player(self, x, y, r): return self._near
def _affix_npc(kind='guard'):
    return AC.NPC(_AffixG(), {'kind': kind, 'x': 5, 'y': 5})
_an = _affix_npc(); _hp0 = _an.maxhp; _an.hp = _hp0 * 0.5
assert _an.add_affix('panzer') is True
assert abs(_an.maxhp - _hp0 * 1.8) < 1e-9 and abs(_an.hp / _an.maxhp - 0.5) < 1e-9  # keine Vollheilung
assert _an.body == 'armor' and _an.add_affix('panzer') is False
assert _an.add_affix('schnell') is False and _an.add_affix('gibtsnicht') is False
assert _an.affixes == ['panzer']
_an.add_affix('schild'); assert _an.shield == _an.shield_max == 40.0
assert GM.affix_label(_an) == 'Panzerhaut + Schildgenerator'   # zweites Affix nicht versteckt
assert GM.affix_label(type('X', (), {'affixes': ['kaputt', 'frost']})()) == 'Kryo-Adern'
_tn = _affix_npc('ninja'); _tn.add_affix('tarn')
assert GM.affix_revealed(_AffixG(False), _tn) is False         # fern: Name/Ring/Balken aus
assert GM.affix_revealed(_AffixG(True), _tn) is True           # nah: enthuellt
_tn.windup = 0.4; assert GM.affix_revealed(_AffixG(False), _tn) is True
_tn.windup = 0.0; _tn.flash = 0.1
assert GM.affix_revealed(_AffixG(False), _tn) is True
for _k, _v in D.AFFIXES.items():
    assert _v.get('desc'), _k                                   # jede Wirkung erklaert
assert '80%' in D.AFFIXES['panzer']['desc'] and '40 Schild' in D.AFFIXES['schild']['desc']
assert '130 px' in D.AFFIXES['tarn']['desc'] and '4,5 s' in D.AFFIXES['sprung']['desc']
assert D.BAL['affix_feuer_dmg'] == 22 and D.BAL['affix_vampir_frac'] == 0.5
_gsrc = open('game.py', encoding='utf-8').read()
assert 'affix_label(a)' in _gsrc and '_revealed' in _gsrc
assert 'a.chill = max(a.chill' in _gsrc and 'p.chill = max(p.chill' in _gsrc  # Frost verkuerzt nie


# Schadensarten ehrlich: Koerperwerte auf Karte/Pickup, Schild frisst
# auch DoT, Schadenszahl = Gesamt mit Schildanteil, Anzeige-Faktor =
# alles Wirksame (nicht nur Schadensart).
assert D.dtype_mult('shock', 'robot') == 2.2
assert D.dtype_mult('energy', 'armor') == 1.5
assert D.dtype_mult('fire', 'flesh') == 1.5 and D.dtype_mult('fire', 'robot') == 0.4
assert D.dtype_mult('kaputt', 'flesh') == 1.0 and D.dtype_mult('shock', 'kaputt') == 1.0
assert D.dtype_truth('shock') == 'Schock: Fleisch 80% · Panzer 90% · Roboter 220%'
assert 'Roboter 40%' in D.dtype_truth('fire')
assert '14 s Schlaf' in D.dtype_truth('tranq') and 'Panzer 7 s' in D.dtype_truth('tranq')
assert 'Roboter 220%' in _UI.weapon_truth('tesla')
assert 'Fleisch 150%' in _UI.weapon_truth('flamer')
for _cls in list(D.CLASS_ORDER) + ['santa']:
    _plan = _UI.class_card_plan(_cls)
    assert _plan['fits'] and _plan['height'] <= 452, (_cls, _plan['height'])
class _PkP:
    melee = 'fist'; guns = []; gi = 0; mods = []
    def has(self, m): return False
_pk_txt = GM.pickup_preview(type('G', (), {'credits': 0, 'n_players': 1})(),
                            _PkP(), {'kind': 'tesla', 'price': 0, 'ammo': 45})[0]
assert 'Roboter 220%' in _pk_txt, _pk_txt
# Schild + DoT: Brand-Tick geht erst in den Schild, nicht vorbei in LP.
_n = _cn(); _n.shield = 10.0; _n.hp = 100.0
assert GM.Game.hurt(_MH(), _n, 5, 'fire', _tank_src, dot=True) == 0.0
assert _n.hp == 100.0 and abs(_n.shield - 2.5) < 1e-9, (_n.hp, _n.shield)
assert GM.Game.hurt(_MH(), _n, 5, 'fire', _tank_src, dot=True) == 5.0
assert _n.hp == 95.0 and _n.shield == 0.0
# Gesamtzahl + echter Anzeige-Faktor ueber cfx.
class _CapFx:
    def __init__(self): self.calls = []
    def on_hit(self, g, n, dmg, mult, dtype, src, kx, ky, melee, shield=0.0):
        self.calls.append((dmg, mult, shield))
class _CapG(_MH):
    def __init__(self): self.cfx = _CapFx()
_cg = _CapG(); _n = _cn(); _n.body = 'armor'; _n.shield = 30.0; _n.hp = 100.0
assert GM.Game.hurt(_cg, _n, 100, 'kinetic', _tank_src) == 30.0  # Rueckgabe = LP-Schaden
assert _cg.cfx.calls == [(60.0, 0.6, 30.0)], _cg.cfx.calls       # Zahl = Gesamt, Schildanteil
_cg = _CapG(); _n = _cn(boss=True); _n.body = 'armor'; _n.b_guard = [object()]
GM.Game.hurt(_cg, _n, 100, 'energy', _tank_src)
assert abs(_cg.cfx.calls[0][0] - 45.0) < 1e-9                     # 100 x 1,5 Energie x 0,3 Schild-Wichtel
assert abs(_cg.cfx.calls[0][1] - 0.45) < 1e-9, _cg.cfx.calls      # Anzeige: Widerstand trotz Energie-Staerke
# combat_fx-Label: Gesamt + Schildanteil, WIDERSTAND statt ABGEPRALLT.
import combat_fx as _CFX
class _FxG:
    time = 0.0; particles = []
    def __init__(self): self.texts = []
    def float_text(self, x, y, t, *a, **k): self.texts.append(t)
    def sfx(self, *a, **k): pass
    def shake(self, *a, **k): pass
_fg = _FxG(); _n = _cn(); _n.body = 'armor'; _n.maxhp = 100.0
_CFX.on_hit(_fg, _n, 60.0, 0.6, 'kinetic', None, 0, 0, False, shield=30.0)
assert _fg.texts == ['60 (30 Schild)'], _fg.texts
_fg = _FxG(); _CFX.on_hit(_fg, _n, 0.4, 0.4, 'fire', None, 0, 0, False)
assert _fg.texts == ['WIDERSTAND'], _fg.texts
# Tranq-Sekunden eine Quelle, laengerer Schlaf wird nie verkuerzt.
_n = _cn(); _n.body = 'armor'
GM.Game.hurt(_MH(), _n, 1, 'tranq', _tank_src); assert _n.sleep == 7.0
_n = _cn(); _n.sleep = 20.0
GM.Game.hurt(_MH(), _n, 1, 'tranq', _tank_src); assert _n.sleep == 20.0
_n = _cn(); _n.body = 'robot'
GM.Game.hurt(_MH(), _n, 1, 'tranq', _tank_src); assert _n.sleep == 0.0
# Unbekannte Art/Koerper und NaN crashen nicht und heilen nicht.
_n = _cn(); _n.body = 'kaputt'; _n.hp = 100.0
assert GM.Game.hurt(_MH(), _n, 10, 'kaputt', _tank_src) == 10.0 and _n.hp == 90.0
assert GM.Game.hurt(_MH(), _n, float('nan'), 'kinetic', _tank_src) == 0.0 and _n.hp == 90.0
assert 'dtype_truth' in open('ui.py', encoding='utf-8').read()
assert 'shield=shield_absorbed' in open('game.py', encoding='utf-8').read()

# Status ehrlich: Debuff-Chips im Panel, Statuszeile ueber NPCs,
# Brand-Zahlen eine Quelle, Langsam x0,55 fuer beide Seiten.
class _StA:
    is_player = True; burn = 1.2; freeze = 0.0; stun = 0.0; sleep = 0.0
    slow = 0.0; chill = 2.4; boss = False; psycho = False
_chips = GM.status_chips(_StA())
assert [c[0] for c in _chips] == ['Brand', 'Langsam'], _chips
assert _chips[0][1] == 2 and 0 < _chips[0][2] <= 1
assert _chips[1][1] == 3
_StA.is_player = False
assert [c[0] for c in GM.status_chips(_StA())] == ['Brand']  # NPC-Kaelte = Stapel, kein Langsam-Chip
assert GM.status_label(_StA()) == 'Brand 1,2s · Kälte: noch 1 Treffer', GM.status_label(_StA())
_StA.chill = 0.9; assert 'noch 2 Treffer' in GM.status_label(_StA())
_StA.chill = 0.0; _StA.freeze = 3.04; _StA.stun = 0.7; _StA.sleep = 9.0; _StA.slow = 1.5; _StA.burn = 0.0
assert GM.status_label(_StA()) == 'Eingefroren 3,0s · Betäubt 0,7s · Schlaf 9,0s · Langsam 1,5s', GM.status_label(_StA())
_StA.boss = True; _StA.chill = 1.8
assert 'Kälte' not in GM.status_label(_StA())   # Bosse frieren nie ein, kein falsches Versprechen
_StA.burn = float('nan'); _StA.freeze = float('inf')
assert 'Brand' not in GM.status_label(_StA()) and 'Eingefroren' not in GM.status_label(_StA())
assert D.BAL['burn_tick_dmg'] == 5.0 and D.BAL['burn_tick_s'] == 0.25
assert D.BAL['burn_s'] == 2.5 and D.BAL['burn_s_player'] == 1.5
assert D.BAL['burn_s_overheat'] == 4.0 and D.BAL['frost_slow_mult'] == 0.55
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
assert 'status_chips(p)' in _gsrc and 'status_label(a) if _revealed' in _gsrc
assert "D.BAL['burn_tick_dmg']" in _asrc and "s *= D.BAL['frost_slow_mult']" in _asrc
assert 'n.stun = max(_status_secs' in _gsrc   # Revive verkuerzt keine Betaeubung
assert "'Brand': (255, 120, 60)" in open('ui.py', encoding='utf-8').read()


# Verbündete ehrlich: Dauer/Ende in Vorschau+Status, kein Friendly
# Fire/Loot-Farm durch Brüder, keine Verlängerung schon eigener Einheiten.
assert D.BAL['hack_life'] == 25.0 and D.BAL['ally_turret_life'] == 25.0
assert D.BAL['ally_turret_rest'] == 3.0 and D.BAL['ally_terminal_drone_life'] == 30.0
assert D.BAL['ally_dmg'] == 0.55 and D.BAL['rudi_fight'] == 30.0 and D.BAL['rudi_rest'] == 40.0
assert any('55% Schaden' in t and 'brennt dann durch' in t for t in D.TIPS)
class _AllyA:
    faction = 'ally'; kind = 'drone'; ally_life = 12.2
    ally_rest = 0.0; ally_fight = 0.0; burn = freeze = stun = sleep = slow = chill = 0.0
    boss = psycho = False
assert GM.ally_label(_AllyA()) == 'Verbündet 13s · brennt dann durch'
assert GM.status_label(_AllyA()) == 'Verbündet 13s · brennt dann durch'
_AllyA.kind = 'reindeer'; _AllyA.ally_life = 0.0; _AllyA.ally_fight = 29.1
assert GM.ally_label(_AllyA()) == 'Rudi kämpft 30s'
_AllyA.ally_fight = 0.0; _AllyA.ally_rest = 39.2
assert GM.ally_label(_AllyA()) == 'Rudi Pause 40s'
_AllyA.kind = 'hostage'; _AllyA.ally_rest = 0.0
assert GM.ally_label(_AllyA()) == 'Verbündet'
_AllyA.ally_life = float('nan')
assert GM.ally_label(_AllyA()) == 'Verbündet'   # NaN verspricht keine Restzeit
assert GM.quickhack_effect('npc', _MO(0, 0, 0, 'drone', body='robot', faction='corp'), 0)[0] == \
    'übernommen 25 s, brennt dann durch'
assert GM.quickhack_effect('turret', _MO(0, 0, 0, 'turret'), 0)[0] == \
    'übernommen, kämpft 25 s für euch (Schaden 6.4, Reichweite 330 px), dann 3 s aus'
# Brüder/Verbündete verletzen Verbündete nicht (Explosion, Feuer, Tranq),
# Feinde treffen sie weiter, Verbündete treffen Feinde mit 55%.
_n = _cn(); _n.faction = 'ally'; _n.hp = 100.0
assert GM.Game.hurt(_MH(), _n, 80, 'explosive', _tank_src) == 0.0 and _n.hp == 100.0
assert GM.Game.hurt(_MH(), _n, 80, 'fire', _tank_src, dot=True) == 0.0 and _n.hp == 100.0
assert GM.Game.hurt(_MH(), _n, 1, 'tranq', _tank_src) == 0.0 and _n.sleep == 0.0
class _EnemySrc:
    is_player, psycho, faction = False, False, 'gang'
assert GM.Game.hurt(_MH(), _n, 10, 'kinetic', _EnemySrc()) == 10.0 and _n.hp == 90.0
class _AllySrc:
    is_player, psycho, faction = False, False, 'ally'
_n = _cn(); _n.hp = 1000.0
assert abs(GM.Game.hurt(_MH(), _n, 100, 'kinetic', _AllySrc()) - 55.0) < 1e-9
class _BrotherT:
    is_player = True; hp = 100.0; dead = False
assert GM.Game.hurt(_MH(), _BrotherT(), 80, 'explosive', _AllySrc()) == 0.0
# Terminal: schon eigene Geschütze/Drohnen zählen nicht neu, werden
# nicht verlängert; neue bekommen echte Dauer + Missionsweg Hack.
_evT, _plT, _termT = _hack_ev(3); _plT.cls = 'hacker'  # _IP spaeter redefiniert
_own_tur = _MO(0, 100, 0, 'turret', disabled=0.0, ally=True, ally_t=7.0)
_new_tur = _MO(0, 110, 0, 'turret', disabled=0.0, ally=False, ally_t=0.0)
_own_drone = _MO(0, 120, 0, 'drone', faction='ally', target=None, state='calm', ally_life=9.0)
_new_drone = _MO(0, 130, 0, 'drone', faction='corp', target=None, state='calm', ally_life=0.0, shield=0.0)
_evT.g.props = [_termT, _own_tur, _new_tur]
_evT.g.npcs = [_own_drone, _new_drone]
_d = _evT.terminal_preview(_termT, _plT)
assert '1 Geschütze 25 s' in _d and 'danach 3 s aus' in _d, _d
assert '1 Drohnen 30 s' in _d and 'brennen dann durch' in _d, _d
_rnd.random = lambda: 0.99
try:
    assert _evT.do_hack(_plT, 0, 0, terminal=_termT) is True
finally:
    _rnd.random = _real_random
assert _own_tur.ally_t == 7.0 and _own_drone.ally_life == 9.0   # nicht still verlängert
assert _new_tur.ally and _new_tur.ally_t == 25.0
assert _new_drone.faction == 'ally' and _new_drone.ally_life == 30.0
assert _new_drone._mission_damage.get('hack', 0) > 0
assert GM.mission_approach({'type': 'kill'}, [_new_drone]) == 'hack'
_gsrc = open('game.py', encoding='utf-8').read()
assert 'VERBÜNDET %ds' in _gsrc and 'Rudi kämpft %d s, Pause %d s' in _gsrc
assert 'check_missions()' in open('actors.py', encoding='utf-8').read()

# Zeugen ehrlich: nur wach + Sichtlinie meldet, Tatort statt Bruder-
# Position, ohne Zeugen nur Gerücht, Polizist per Funk ohne Ort.
assert D.BAL['witness_range'] == 560.0 and D.BAL['witness_many'] == 3
assert D.BAL['witness_many_mult'] == 1.25 and D.BAL['crime_unseen_mult'] == 0.2
assert any('Schlaf, Betäubung oder Einfrieren verhindert die Meldung' in t
           and 'Rudi und' in t for t in D.TIPS)
assert EV.wanted_hud(0, 1.0, 0, False)['detail'] == 'Wache Zeugen mit Sichtlinie melden'
class _WN:
    def __init__(self, kind='civilian', faction='civil', x=100.0, y=0.0, **kw):
        self.kind, self.faction, self.x, self.y = kind, faction, x, y
        self.dead = False; self.sleep = self.stun = self.freeze = 0.0
        self.ev_prisoner = False
        for k, v in kw.items(): setattr(self, k, v)
class _WG:
    time = 100.0; wanted = 0.0; wanted_stars = 0
    def __init__(self, npcs, los=True):
        self.npcs = npcs
        self.players = [_WN('player', 'player', 900.0, 900.0, downed=False)]
        self.world = type('W', (), {'los': lambda s, *a: los})()
        self.toasts = []; self.floats = []
    def toast(self, t, *a): self.toasts.append(t)
    def float_text(self, x, y, t, *a, **k): self.floats.append(t)
def _wev(npcs, los=True):
    ev = EV.Events.__new__(EV.Events)
    ev.g = _WG(npcs, los); ev.stars = 0; ev.heat = 0.0; ev.peak_stars = 0
    ev.crime_cd = {}; ev.warn_t = -99.0; ev.known_pos = None; ev.known_t = 0.0
    ev.vehicles = []; ev.leavers = []; ev.next_cops = 0.0; ev.reason = None
    ev.leave_toast = False; ev.last_crime_t = -999.0
    return ev
_awake = _WN(); _sleepy = _WN(x=110.0, sleep=5.0); _stunned = _WN(x=120.0, stun=1.0)
_frozen = _WN(x=130.0, freeze=2.0); _rudi = _WN('reindeer', 'civil', 140.0)
_host = _WN('hostage', 'civil', 150.0); _deadw = _WN(x=160.0, dead=True)
_gangw = _WN('thug', 'gang', 170.0); _far = _WN(x=900.0); _copw = _WN('cop', 'law', 180.0)
_evW = _wev([_awake, _sleepy, _stunned, _frozen, _rudi, _host, _deadw, _gangw, _far, _copw])
assert _evW.witnesses(0.0, 0.0) == [_awake, _copw], _evW.witnesses(0.0, 0.0)
assert _wev([_awake], los=False).witnesses(0.0, 0.0) == []   # Wand dazwischen = keine Meldung
# Ungesehen: nur Gerücht (1,2 x 0,2), kein Ort, ehrlicher Toast.
_vic = _WN(x=0.0, dead=True)
_evW = _wev([_vic, _sleepy, _rudi]); _evW.on_crime(_vic)
assert abs(_evW.heat - 0.24) < 1e-9 and _evW.known_pos is None and _evW.stars == 0
assert any('Nur Gerüchte' in t for t in _evW.g.toasts), _evW.g.toasts
# Gesehen: volle Punkte, Tatort (nicht Bruder bei 900/900), Zeuge markiert.
_evW = _wev([_vic, _awake]); _evW.on_crime(_vic)
assert abs(_evW.heat - 1.2) < 1e-9 and _evW.known_pos == (0.0, 0.0)
assert 'ZEUG·IN MELDET!' in _evW.g.floats
assert any('Ein Zeuge hat es gesehen' in t for t in _evW.g.toasts), _evW.g.toasts
# Viele Zeugen: x1,25 und Zahl im Toast.
_evW = _wev([_vic, _awake, _WN(x=110.0), _WN(x=120.0)]); _evW.on_crime(_vic)
assert abs(_evW.heat - 1.5) < 1e-9
assert any('3 Zeugen haben es gesehen' in t for t in _evW.g.toasts), _evW.g.toasts
# Polizist ungesehen getötet: Funk = volle 2,2 Punkte + Stern, aber kein Ort.
_copv = _WN('cop', 'law', 0.0, dead=True)
_evW = _wev([_copv, _sleepy]); _evW.on_crime(_copv)
assert abs(_evW.heat - 2.2) < 1e-9 and _evW.stars == 1 and _evW.known_pos is None

# Polizei-Wissen ehrlich: nur wach sieht, echtes Wissen beendet Decoy,
# Loeschen vergisst Anker/Warnung, Ansagen ohne Sichtung ehrlich.
assert D.BAL['police_known_base_s'] == 9.0 and D.BAL['police_seen_wanted_base_s'] == 32.0
assert any('Schlafende, betäubte oder eingefrorene' in t and 'fünf Sternen' in t for t in D.TIPS)
_evP = _wev([]); _evP.stars = 2; _evP.search_anchor = None; _evP.decoy_t = 0.0; _evP.decoy_pos = None
assert _evP.knowledge_label() == ('KEINE SICHTUNG', 'kein Ort bekannt, breite Suche')
assert EV.wanted_hud(2, 7.0, 31.2, False, knowledge=_evP.knowledge_label())['status'] == 'KEINE SICHTUNG'
_evP.search_anchor = (10.0, 10.0)
assert _evP.knowledge_label()[0] == 'SUCHE AM ALTEN ORT'
_evP.decoy_t = 20.0; _evP.decoy_pos = (50.0, 50.0); _evP.known_pos = (50.0, 50.0); _evP.known_t = 20.0
assert _evP.knowledge_label() == ('FALSCHES SIGNAL', 'sie suchen am falschen Ort')
_evP.set_known((900.0, 900.0), 11.0)
assert _evP.known_pos == _evP.search_anchor == (900.0, 900.0)
assert _evP.decoy_t == 0.0 and _evP.decoy_pos is None
assert _evP.knowledge_label()[0] == 'SUCHE AM LETZTEN ORT'
# Schlafender/betaeubter/eingefrorener Polizist sieht niemanden.
for _kw in ({'sleep': 5.0}, {'stun': 1.0}, {'freeze': 2.0}):
    _cop = _WN('cop', 'law', 850.0, 900.0, sight=300.0, **_kw)
    _evP = _wev([_cop]); _evP.stars = 2; _evP.g.active = [_cop]
    _evP.g.wanted = 20.0; _evP.search_anchor = None; _evP.decoy_t = 0.0; _evP.decoy_pos = None
    _evP.update_knowledge(0.1)
    assert _evP.seen_now is False and _evP.known_pos is None and _evP.g.wanted == 20.0
# Wacher Polizist mit Sichtlinie: Ort + Zeit ehrlich aufgefrischt, Decoy endet.
_cop = _WN('cop', 'law', 850.0, 900.0, sight=300.0)
_evP = _wev([_cop]); _evP.stars = 2; _evP.g.active = [_cop]; _evP.g.wanted = 20.0
_evP.decoy_t = 20.0; _evP.decoy_pos = (0.0, 0.0); _evP.search_anchor = (0.0, 0.0)
_evP.update_knowledge(0.1)
assert _evP.seen_now is True and _evP.known_pos == (900.0, 900.0)
assert _evP.known_t == 11.0 and _evP.g.wanted == 42.0 and _evP.decoy_pos is None
# Getarnter Bruder wird nicht gesehen.
_evP.g.players[0].cloak = 3.0; _evP.known_pos = None; _evP.known_t = 0.0
_evP.update_knowledge(0.1)
assert _evP.seen_now is False and _evP.known_pos is None
# Fahndung loeschen vergisst Anker, Decoy und alte Patrouillenwarnung.
_evP = _wev([]); _evP.stars = 3; _evP.heat = 9.0; _evP.cop_warn = 4.0; _evP.cop_sent = False
_evP.known_pos = (1.0, 2.0); _evP.search_anchor = (1.0, 2.0); _evP.known_t = 5.0
_evP.decoy_t = 9.0; _evP.decoy_pos = (3.0, 4.0); _evP.seen_now = True
_evP.stand_down = lambda only=None: None
_evP.clear_wanted('weg')
assert _evP.stars == 0 and _evP.known_pos is None and _evP.search_anchor is None
assert _evP.decoy_t == 0.0 and _evP.decoy_pos is None and _evP.cop_warn == 0.0
assert _evP.knowledge_label()[0] == 'KEINE SICHTUNG'
# Decoy-Vorschau: Kaempfende/Schlafende zaehlen nicht, ab 5 Sternen kein Kauf.
_evP = _wev([]); _evP.stars = 2; _evP.fortresses = []; _evP.trace = 0.0
_evP.g.props = []; _evP.g.npcs = [
    _WN('cop', 'law', 0.0, 0.0, state='search'),
    _WN('cop', 'law', 10.0, 0.0, state='combat'),
    _WN('cop', 'law', 20.0, 0.0, state='search', sleep=5.0)]
_d = _evP.hack_target_state(_evP.g.players[0], 0.0, 0.0, EV.Events.HACK_MODES[1])
assert _d['ok'] and len(_d['targets']) == 1 and '1 Streifen' in _d['effect'], _d
_evP.stars = 5
_d = _evP.hack_target_state(_evP.g.players[0], 0.0, 0.0, EV.Events.HACK_MODES[1])
assert not _d['ok'] and 'ab 5 Sternen' in _d['missing'], _d
_esrc = open('events.py', encoding='utf-8').read()
assert 'knowledge=self.knowledge_label()' in _esrc
assert 'sie suchen am letzten Sichtungsort' not in _esrc

# Kameras ehrlich: sichtbare Erkennung, kein Zufallsstart, Alarm am
# Bruder-Ort, Tarnung/Wand/fern sehen nichts, blind langsamer, Aus vergisst.
assert D.BAL['camera_range'] == 190.0 and D.BAL['camera_detect_s'] == 1.1
assert D.BAL['camera_blind_detect_s'] == 4.9 and D.BAL['camera_forget_s'] == 2.2
assert any('Kameras ehrlich' in t and '190 px' in t for t in D.TIPS)
class _Cam:
    kind = 'camera'; dead = False; disabled = 0.0; detect = 0.0
    x = y = 0.0; flash = 0.0; _recoil_t = 0.0
_cam = _Cam()
assert GM.camera_label(_cam) == ''
_cam.detect = 0.5
assert GM.camera_label(_cam) == 'KAMERA SIEHT EUCH · Alarm in 0,6s', GM.camera_label(_cam)
assert 'Sensoren blind' in GM.camera_label(_cam, blind=True)
_cam.detect = float('nan'); assert GM.camera_label(_cam) == ''
_cam.detect = 0.9; _cam.disabled = 12.2
assert GM.camera_label(_cam) == 'KAMERA AUS 13s'
_cam.disabled = 999.0; assert GM.camera_label(_cam) == 'KAMERA AUS'
_cam.disabled = 0.0; _cam.dead = True; assert GM.camera_label(_cam) == ''
def _cam_game(cam, px=100.0, cloak=0.0, los=True, restricted=True,
              wanted=0.0, blind=0.0, alarm=0.0):
    g = GM.Game.__new__(GM.Game)
    g.props = [cam]; g.alarm = alarm; g.wanted = wanted
    g.players = [type('Q', (), {'x': px, 'y': 0.0, 'downed': False,
                                'cloak': cloak})()]
    g.world = type('W', (), {'los': lambda s, *a: los,
                             'restricted_px': lambda s, x, y: restricted})()
    g.events = type('E', (), {'sensor_blind_t': blind, 'known': None,
                              'set_known': lambda s, pos, sec:
                              setattr(s, 'known', (pos, sec))})()
    g.alarms = []; g.floats_txt = []
    # Neutrales Licht am Bruder (Exposure 0,5): alte Kamera-Zahlen
    # gelten unveraendert, Licht-Faktoren testet die Licht-Runde.
    _lp = type('LP', (), {'kind': 'vending', 'dead': False,
                          'disabled': 0.0})()
    g.lights_static = [[100.0, 0.0, 190.0, (255, 255, 255), 0.4117647058823529, _lp]]
    g.power_on = True; g.time = 0.0
    g.alarm_on = lambda x, y, msg=None: g.alarms.append((x, y, msg))
    g.float_text = lambda x, y, s, c=(255, 255, 255), size=14: \
        g.floats_txt.append(s)
    return g
_cam = _Cam(); _g = _cam_game(_cam)
_g.update_props(0.55)
assert abs(_cam.detect - 0.5) < 1e-9 and not _g.alarms, _cam.detect
_g.update_props(0.55)
assert _cam.detect == 0.0 and _g.alarms[0][:2] == (100.0, 0.0), _g.alarms
assert _g.events.known == ((100.0, 0.0), D.BAL['crime_known_s'])
assert _g.floats_txt == ['KAMERA MELDET!']
# Tarnung, Wand, fern, oeffentlich ohne Fahndung: keine Erkennung, Vergessen.
for _kw in ({'cloak': 3.0}, {'los': False}, {'px': 500.0},
            {'restricted': False}):
    _cam = _Cam(); _cam.detect = 0.8
    _g = _cam_game(_cam, **_kw); _g.update_props(1.1)
    assert abs(_cam.detect - 0.3) < 1e-9 and not _g.alarms, (_kw, _cam.detect)
# Fahndung macht auch oeffentlich sichtbar; blind braucht 4,9 s statt 1,1 s.
_cam = _Cam(); _g = _cam_game(_cam, restricted=False, wanted=20.0, blind=9.0)
_g.update_props(1.1)
assert abs(_cam.detect - 1.1 / 4.9) < 1e-9 and not _g.alarms
# Aus vergisst die Erkennung statt sie fuer den Neustart zu bewahren.
_cam = _Cam(); _cam.detect = 0.9; _cam.disabled = 20.0
_g = _cam_game(_cam); _g.update_props(2.2)
assert _cam.detect == 0.0 and not _g.alarms
# Alarm laeuft schon: Kamera haelt den echten Ort aktuell.
_cam = _Cam(); _g = _cam_game(_cam, alarm=30.0)
_g.update_props(0.1)
assert _cam.detect == 1.0 and _g.events.known[0] == (100.0, 0.0)
_gsrc = open('game.py', encoding='utf-8').read()
assert "self.alarm_on(p.x, p.y, 'Kamera" not in _gsrc
assert 'camera_label(p, blind=_blind)' in _gsrc

# Geschuetze ehrlich: blinde Sensoren erfassen feindlich kein Ziel,
# Aktivierung/Zielzeit/Aus stehen am Geschuetz, erster Schuss mit
# Lock-Telegraph, Schaden/Reichweite eine Quelle (BAL + CALM-Kadenz).
assert D.BAL['turret_range'] == 330.0 and D.BAL['turret_lock_s'] == 0.45
assert D.CALM['turret_cd'] == 0.55 and D.CALM['turret_speed'] == 270
assert any('Geschütze ehrlich' in t and '330 px' in t for t in D.TIPS)
assert abs(GM.turret_damage(1, ally=True) - 6.4) < 1e-9
assert abs(GM.turret_damage(1) - 10.24) < 1e-9
assert GM.turret_damage(99, ally=True) == GM.turret_damage(10, ally=True)
_eff = GM.quickhack_effect('turret', None, 0, floor=1)[0]
assert 'Schaden 6.4' in _eff and 'Reichweite 330 px' in _eff, _eff
class _Tur:
    kind = 'turret'; dead = False; disabled = 0.0; ally = False
    ally_t = 0.0; x = y = 0.0; flash = 0.0; _recoil_t = 0.0
    cd = 0.0; ang = 1.5707963267948966
    _seen = False; _idle_seen = False; _aim_eta = None; _aim_pos = None
    _had_tgt = False
_tur = _Tur()
assert GM.turret_label(_tur) == ''
_tur._idle_seen = True
assert GM.turret_label(_tur) == 'GESCHÜTZ BEREIT · nur Alarm/Sperrbereich'
_tur._aim_eta = 0.45
assert GM.turret_label(_tur).startswith('GESCHÜTZ ZIELT · Schuss in 0,')
_tur._seen = True
assert GM.turret_label(_tur, blind=True) == 'GESCHÜTZ BLIND · Sensoren blind'
_tur._aim_eta = float('nan'); _tur._idle_seen = False
assert GM.turret_label(_tur) == ''
_tur.disabled = 12.2
assert GM.turret_label(_tur) == 'GESCHÜTZ AUS 13s'
_tur.disabled = 999.0
assert GM.turret_label(_tur) == 'GESCHÜTZ AUS'
_tur.disabled = 0.0; _tur.ally = True; _tur.ally_t = 24.2
assert GM.turret_label(_tur) == 'VERBÜNDET 25s'
_tur.dead = True; assert GM.turret_label(_tur) == ''
def _tur_game(tur, px=200.0, cloak=0.0, downed=False, los=True,
              restricted=False, alarm=0.0, blind=0.0, floor=1, active=()):
    g = GM.Game.__new__(GM.Game)
    g.props = [tur]; g.alarm = alarm; g.wanted = 0.0; g.floor = floor
    g.players = [type('Q', (), {'x': px, 'y': 0.0, 'downed': downed,
                                'cloak': cloak})()]
    g.active = list(active)
    g.world = type('W', (), {'los': lambda s, *a: los,
                             'restricted_px': lambda s, x, y: restricted})()
    g.events = type('E', (), {'sensor_blind_t': blind})()
    g.bullets_out = []
    g.spawn_bullet = lambda *a, **kw: g.bullets_out.append((a, kw))
    g.sfx = lambda *a, **kw: None
    return g
# Alarm: Lock-Telegraph vor dem ersten Schuss, dann echter Schaden.
_tur = _Tur(); _g = _tur_game(_tur, alarm=30.0)
_g.update_props(0.1)
assert not _g.bullets_out and _tur._aim_eta >= 0.45 - 1e-9, _tur._aim_eta
assert GM.turret_label(_tur).startswith('GESCHÜTZ ZIELT')
for _ in range(30):
    _g.update_props(0.1)
    if _g.bullets_out:
        break
assert _g.bullets_out, 'Geschuetz feuert nie'
_a = _g.bullets_out[0][0]
assert _a[4] == D.CALM['turret_speed'] and abs(_a[5] - 10.24) < 1e-9, _a
assert _a[7] == 'corp' and _a[9] == D.BAL['turret_life_hostile'], _a
# Blind: sieht den Bruder, erfasst aber kein Ziel und feuert nie.
_tur = _Tur(); _g = _tur_game(_tur, alarm=30.0, blind=9.0)
for _ in range(20):
    _g.update_props(0.1)
assert not _g.bullets_out and _tur._seen and not _tur._had_tgt
assert GM.turret_label(_tur, blind=True).startswith('GESCHÜTZ BLIND')
# Blind vorbei: Lock-Telegraph gilt wieder, kein Sofortschuss.
_g.events.sensor_blind_t = 0.0; _g.update_props(0.1)
assert not _g.bullets_out and _tur._aim_eta is not None
# Keine Aktivierung: BEREIT statt stillem Nichts; Sperrbereich/Ebene 9 aktiv.
_tur = _Tur(); _g = _tur_game(_tur)
for _ in range(10):
    _g.update_props(0.1)
assert not _g.bullets_out and _tur._idle_seen
assert GM.turret_label(_tur).startswith('GESCHÜTZ BEREIT')
_tur = _Tur(); _g = _tur_game(_tur, restricted=True); _g.update_props(0.1)
assert _tur._aim_eta is not None and not _tur._idle_seen
_tur = _Tur(); _g = _tur_game(_tur, floor=9); _g.update_props(0.1)
assert _tur._aim_eta is not None and not _tur._idle_seen
# Tarnung, Bodenlage, Wand, fern: gar nicht erst gesehen.
for _kw in ({'cloak': 3.0}, {'downed': True}, {'los': False},
            {'px': 500.0}):
    _tur = _Tur(); _g = _tur_game(_tur, alarm=30.0, **_kw)
    _g.update_props(0.1)
    assert not _tur._seen and not _g.bullets_out, _kw
# Eigenes Geschuetz: blinde Sensoren stoppen es nicht, Schaden ehrlich.
_enemy = type('N', (), {'x': 200.0, 'y': 0.0, 'dead': False,
                        'faction': 'corp', 'st': {'flee': False}})()
_tur = _Tur(); _tur.ally = True; _tur.ally_t = 25.0
_g = _tur_game(_tur, blind=9.0, active=[_enemy])
for _ in range(30):
    _g.update_props(0.1)
    if _g.bullets_out:
        break
assert _g.bullets_out, 'Verbündetes Geschuetz feuert nicht'
_a = _g.bullets_out[0][0]
assert _a[4] == D.BAL['turret_speed_ally'] and abs(_a[5] - 6.4) < 1e-9, _a
assert _a[7] == 'ally' and _a[9] == D.BAL['turret_life_ally'], _a
# Aus vergisst das Ziel: Neustart bekommt wieder die Lock-Zeit.
_tur = _Tur(); _g = _tur_game(_tur, alarm=30.0)
_g.update_props(0.1); assert _tur._had_tgt
_tur.disabled = 5.0; _g.update_props(0.1)
assert not _tur._had_tgt and _tur._aim_eta is None
assert GM.turret_label(_tur) == 'GESCHÜTZ AUS 5s'
_gsrc = open('game.py', encoding='utf-8').read()
assert 'turret_label(p, blind=_tblind)' in _gsrc
assert 'tgt, bd = None, 330' not in _gsrc


# Laerm ehrlich: Wand daempft auf 45 %, Schlaf/Betaeubung/Einfrieren
# hoert nichts, eigene Fraktion sucht nicht den eigenen Schuetzen,
# Suche dauert noise_search_s am Laermort.
assert D.BAL['noise_wall_mult'] == 0.45 and D.BAL['noise_search_s'] == 6.0
assert D.BAL['noise_step_radius'] == 70.0
assert any('Lärm ehrlich' in t and '45 %' in t for t in D.TIPS)
class _Hear:
    dead = False; state = 'calm'; sleep = stun = freeze = 0.0
    search_t = 0.0; goal = None; path = object(); ang = 0.0
    boss_outcome = None; is_player = False
    def __init__(self, x, faction='gang'):
        self.x = x; self.y = 0.0; self.faction = faction
        self.st = {'flee': False}
    def hostile_to_players(self, g):
        return True
def _noise_game(npcs, los=True, mult=1.0):
    g = GM.Game.__new__(GM.Game)
    g.active = list(npcs); g.violence = []
    g.weather = type('W', (), {'noise_mult': mult})()
    g.world = type('W', (), {'los': lambda s, *a: los,
                             'restricted_px': lambda s, x, y: False})()
    return g
# Offen gehoert: sucht am Laermort, 6 s.
_n = _Hear(300.0); _noise_game([_n]).noise(0.0, 0.0, 420.0)
assert _n.state == 'search' and _n.goal == (0.0, 0.0)
assert _n.search_t == D.BAL['noise_search_s'] and _n.path is None
# Hinter Wand: 300 > 420*0.45=189 hoert nichts, 150 hoert noch.
_n = _Hear(300.0); _noise_game([_n], los=False).noise(0.0, 0.0, 420.0)
assert _n.state == 'calm' and _n.goal is None
_n = _Hear(150.0); _noise_game([_n], los=False).noise(0.0, 0.0, 420.0)
assert _n.state == 'search'
# Regen daempft: Radius 420*0.7=294, 300 hoert nichts mehr.
_n = _Hear(300.0); _noise_game([_n], mult=0.7).noise(0.0, 0.0, 420.0)
assert _n.state == 'calm'
# Schlaf/Betaeubung/Einfrieren hoert nichts.
for _attr in ('sleep', 'stun', 'freeze'):
    _n = _Hear(100.0); setattr(_n, _attr, 3.0)
    _noise_game([_n]).noise(0.0, 0.0, 420.0)
    assert _n.state == 'calm', _attr
# Eigene Fraktion sucht nicht den eigenen Schuetzen, fremde schon.
_src = _Hear(0.0, 'gang'); _own = _Hear(100.0, 'gang')
_foe = _Hear(100.0, 'law')
_noise_game([_src, _own, _foe]).noise(0.0, 0.0, 420.0, src=_src)
assert _own.state == 'calm' and _foe.state == 'search'
# Schritte (quiet): nur Kopf drehen, keine Suche; Wand daempft auch.
_n = _Hear(50.0); _n.ang = 0.0   # schaut weg, Laerm hinter ihm
_noise_game([_n]).noise(0.0, 0.0, D.BAL['noise_step_radius'], quiet=True)
assert _n.state == 'calm' and abs(abs(_n.ang) - 3.141592653589793) < 0.01
_n = _Hear(50.0); _n.ang = 0.0
_noise_game([_n], los=False).noise(0.0, 0.0, D.BAL['noise_step_radius'],
                                   quiet=True)
assert _n.ang == 0.0   # 50 > 70*0.45=31,5: Wand daempft Schritte weg
_asrc = open('actors.py', encoding='utf-8').read()
assert "D.BAL['noise_step_radius']" in _asrc


# Wahrnehmung ehrlich: Sichtfeld statt 360 Grad, Verdacht baut sich
# sichtbar auf, erst bei 1 Kampf + Alarmierung, Abklingen beim Weggehen.
assert D.BAL['sight_close'] == 95.0 and D.BAL['detect_far_s'] == 1.5
assert any('Wahrnehmung ehrlich' in t and '150 Grad' in t for t in D.TIPS)
class _PercP:
    is_player = True; downed = dead = False; cloak = 0.0
    def __init__(self, x, y=0.0): self.x, self.y = x, y
class _PercG:
    floor = 1; n_players = 1; time = 0.0; alarm = 0.0; combat_t = 0.0
    def __init__(self, players):
        self.players = players; self.active = []; self.npcs = []
        self.weather = type('W', (), {'sight_mult': 1.0,
                                      'noise_mult': 1.0})()
        self.world = type('W', (), {
            'los': lambda s, *a: True,
            'restricted_px': lambda s, x, y: False})()
    def sfx(self, *a): pass
    def npc_enemies(self, a, b): return False
    def near_player(self, x, y, r): return True
def _perc_npc():
    n = AC.NPC(_PercG([]), {'kind': 'gunner', 'x': 0, 'y': 0})
    n.x = n.y = 0.0; n.ang = 0.0; n.think_dt = 0.27
    return n
# Hinter dem Ruecken (300 px): gar keine Wahrnehmung, kein Verdacht.
_n = _perc_npc(); _g = _PercG([_PercP(-300.0)]); _g.active = _g.npcs = [_n]
for _ in range(10): _n.think(_g)
assert _n.suspicion == 0.0 and _n.state == 'calm' and not _n.alerted
# Nahbereich rundum: 80 px hinter ihm wird bemerkt (Verdacht steigt).
_n = _perc_npc(); _g = _PercG([_PercP(-80.0)]); _g.active = _g.npcs = [_n]
_n.think(_g); assert 0.0 < _n.suspicion < 1.0 and _n.state == 'calm'
# Vorne am Sichtrand (400/420): erst Verdacht, kein Sofort-Kampf/Alarm.
_n = _perc_npc(); _g = _PercG([_PercP(400.0)]); _g.active = _g.npcs = [_n]
_n.think(_g)
assert 0.0 < _n.suspicion < 0.3 and _n.state == 'calm' and not _n.alerted
assert GM.suspicion_label(_n).startswith('VERDACHT ')
# Weggehen: Verdacht klingt in suspicion_decay_s ab, Pos vergessen.
_g.players = [_PercP(-400.0)]
for _ in range(12): _n.think(_g)
assert _n.suspicion == 0.0 and _n.suspicion_pos is None
# Vorne nah (120 px): wenige Thinks bis erkannt -> Kampf + alarmiert.
_n = _perc_npc(); _g = _PercG([_PercP(120.0)]); _g.active = _g.npcs = [_n]
for _ in range(6):
    _n.think(_g)
    if _n.state == 'combat': break
assert _n.state == 'combat' and _n.alerted and _n.suspicion == 1.0
assert GM.suspicion_label(_n) == ''          # Kampf zeigt keinen Verdacht
# Erkennungszeit: nah < fern < Feldrand; alarmiert schneller.
_n = _perc_npc()
assert _n.detect_time(60, 420, 0.0) < _n.detect_time(400, 420, 0.0)
assert _n.detect_time(400, 420, 0.0) < _n.detect_time(400, 420, 1.31)
_t0 = _n.detect_time(400, 420, 0.0); _n.alerted = True
assert _n.detect_time(400, 420, 0.0) < _t0
assert _n.perceive(-52.0, 295.0, 420) is not None  # alarmiert: 220 Grad
_n.alerted = False
assert _n.perceive(-52.0, 295.0, 420) is None      # ruhig: 150 Grad
assert _n.perceive(-300.0, 0.0, 420) is None       # Ruecken immer blind
# Kaputter Verdacht zeigt nichts.
assert GM.suspicion_label(type('X', (), {'suspicion': float('nan'),
                                         'state': 'calm'})()) == ''
_gsrc = open('game.py', encoding='utf-8').read()
assert 'suspicion_label(a)' in _gsrc


# Leichen ehrlich: Fund nur wach im Sichtfeld mit Sichtlinie, eigene
# Fraktion sucht am Ort, Zivilist flieht + meldet Ungesehenes.
assert D.BAL['body_sight'] == 340.0 and D.BAL['body_detect_s'] == 0.9
assert any('Leichen ehrlich' in t and '340 px' in t for t in D.TIPS)
def _body_game(npcs, bodies, los=True):
    g = GM.Game.__new__(GM.Game)
    g.active = g.npcs = npcs; g.bodies = bodies; g._body_t = 0.0
    g.crimes = []; g.floats_txt = []
    # Neutrales Licht am Fundort (Exposure 0,5), siehe Kamera-Fixture.
    _lp = type('LP', (), {'kind': 'vending', 'dead': False,
                          'disabled': 0.0})()
    g.lights_static = [[130.0, 0.0, 190.0, (255, 255, 255), 0.6521739130434783, _lp]]
    g.power_on = True; g.time = 0.0
    g.world = type('W', (), {'los': lambda s, *a: los})()
    g.float_text = lambda x, y, s, c=(255, 255, 255), z=14: \
        g.floats_txt.append(s)
    g.toast = lambda *a: None
    g.crime = lambda v: g.crimes.append(v)
    return g
def _body(faction='gang', x=200.0, reported=True):
    return {'x': x, 'y': 0.0, 'faction': faction, 'kind': 'gunner',
            'robot': False, 'found': False, 'seen': 0.0,
            'reported': reported}
def _finder(kind='gunner', ang=0.0):
    n = AC.NPC(_PercG([]), {'kind': kind, 'x': 0, 'y': 0})
    n.x = n.y = 0.0; n.ang = ang
    return n
# Vorne, eigene Fraktion: erst Verdacht, dann Fund + Suche 9 s am Ort.
_n = _finder(); _b = _body(); _g = _body_game([_n], [_b])
_g.check_bodies(0.25)
assert not _b['found'] and 0.0 < _n.suspicion < 1.0
for _ in range(4): _g.check_bodies(0.25)
assert _b['found'] and _n.state == 'search' and _n.goal == (200.0, 0.0)
assert _n.search_t == D.BAL['body_search_s'] and _n.alerted
assert 'LEICHE ENTDECKT!' in _g.floats_txt and not _g.crimes
# Ruecken / Wand / Schlaf / Betaeubung / fern: kein Fund.
for _kw, _los, _x in (({'ang': 3.14}, True, 200.0),
                      ({}, False, 200.0), ({}, True, 400.0)):
    _n = _finder(**_kw); _b = _body(x=_x)
    _g = _body_game([_n], [_b], los=_los)
    for _ in range(8): _g.check_bodies(0.25)
    assert not _b['found'] and _b['seen'] == 0.0
for _attr in ('sleep', 'stun', 'freeze'):
    _n = _finder(); setattr(_n, _attr, 5.0); _b = _body()
    _g = _body_game([_n], [_b])
    for _ in range(8): _g.check_bodies(0.25)
    assert not _b['found']
# Zivilist findet ungesehenen Polizei-Toten: flieht + meldet einmal.
_n = _finder('civilian'); _b = _body('law', reported=False)
_g = _body_game([_n], [_b])
for _ in range(5): _g.check_bodies(0.25)
assert _b['found'] and _n.state == 'flee' and len(_g.crimes) == 1
assert _g.crimes[0].faction == 'law' and _g.crimes[0].dead
for _ in range(5): _g.check_bodies(0.25)
assert len(_g.crimes) == 1          # kein Doppelzaehlen
# Schon bezeugter Kill: Fund meldet nicht noch einmal.
_n = _finder('civilian'); _b = _body('civil', reported=True)
_g = _body_game([_n], [_b])
for _ in range(5): _g.check_bodies(0.25)
assert _b['found'] and not _g.crimes
# Polizei untersucht Gang-Leiche; Gang ignoriert Zivil-Leiche.
_n = _finder('cop'); _b = _body('gang'); _g = _body_game([_n], [_b])
for _ in range(5): _g.check_bodies(0.25)
assert _b['found'] and _n.state == 'search'
_n = _finder('gunner'); _b = _body('civil'); _g = _body_game([_n], [_b])
for _ in range(8): _g.check_bodies(0.25)
assert not _b['found']
# Erkennungsstand vergessen beim Wegsehen.
_n = _finder(); _b = _body(); _g = _body_game([_n], [_b])
_g.check_bodies(0.25); assert _b['seen'] > 0.0
_n.ang = 3.14
for _ in range(12): _g.check_bodies(0.25)
assert _b['seen'] == 0.0 and not _b['found']
_gsrc = open('game.py', encoding='utf-8').read()
assert 'self.check_bodies(dt)' in _gsrc and "self.bodies.append" in _gsrc


# Bewusstlose ehrlich: Entdeckung wie Leichen, eigene Fraktion geht
# hin und ruettelt wach, Eingefrorene nicht, Zivilisten-Matrix.
assert D.BAL['down_sight'] == 340.0 and D.BAL['down_wake_s'] == 1.2
assert any('Bewusstlose ehrlich' in t and '340 px' in t for t in D.TIPS)
def _down_victim(kind='gunner', x=200.0, **kw):
    v = _finder(kind); v.x = x; v.y = 0.0
    for k, val in kw.items(): setattr(v, k, val)
    return v
# Vorne, eigene Fraktion: erst Verdacht, dann Fund + hingehen, erst
# nah wird wachgeruettelt (1,2 s Kanal), dann beide suchen den Ort ab.
_n = _finder(); _v = _down_victim(sleep=14.0)
_g = _body_game([_n, _v], [])
_g.check_downed(0.25)
assert not _v.down_found and 0.0 < _n.suspicion < 1.0
for _ in range(4): _g.check_downed(0.25)
assert _v.down_found and _n.state == 'search' and _n.goal == (200.0, 0.0)
assert _v.sleep == 14.0 and 'BEWUSSTLOS ENTDECKT!' in _g.floats_txt
_n.search_t = 0.5
_g.check_downed(0.25)          # ferner Helfer gibt unterwegs nicht auf
assert _n.goal == (200.0, 0.0) and _n.search_t >= 1.25
_n.x = 160.0                   # nah: Wachruetteln braucht 1,2 s
for _ in range(4): _g.check_downed(0.25)
assert _v.sleep == 14.0 and _v.down_wake_t > 0.0
_g.check_downed(0.25)
assert _v.sleep == 0.0 and not _v.down_found
assert _v.hitstun >= D.BAL['down_groggy_s'] and _v.alerted
assert _v.state == 'search' and _v.search_t == D.BAL['down_search_s']
assert 'AUFGEWACHT!' in _g.floats_txt
# Wieder eingeschlafen = wieder findbar (Fund zurueckgesetzt).
_v.sleep = 14.0; _v.state = 'calm'; _n.ang = 0.0
for _ in range(5): _g.check_downed(0.25)
assert _v.down_found
# Ruecken / Wand / fern / schlafender Finder: kein Fund.
for _kw, _los, _x in (({'ang': 3.14}, True, 200.0),
                      ({}, False, 200.0), ({}, True, 400.0)):
    _n = _finder(**_kw); _v = _down_victim(x=_x, sleep=14.0)
    _g = _body_game([_n, _v], [], los=_los)
    for _ in range(8): _g.check_downed(0.25)
    assert not _v.down_found and _v.down_seen == 0.0
_n = _finder(); _n.sleep = 5.0; _v = _down_victim(sleep=14.0)
_g = _body_game([_n, _v], [])
for _ in range(8): _g.check_downed(0.25)
assert not _v.down_found
# Erkennungsstand vergessen beim Wegsehen.
_n = _finder(); _v = _down_victim(sleep=14.0)
_g = _body_game([_n, _v], [])
_g.check_downed(0.25); assert _v.down_seen > 0.0
_n.ang = 3.14
for _ in range(12): _g.check_downed(0.25)
assert _v.down_seen == 0.0 and not _v.down_found
# Eingefroren: Fund + Suche, aber kein Wachruetteln.
_n = _finder(); _v = _down_victim(freeze=5.0)
_g = _body_game([_n, _v], [])
for _ in range(5): _g.check_downed(0.25)
assert _v.down_found and 'GEFROREN ENTDECKT!' in _g.floats_txt
_n.x = 160.0
for _ in range(8): _g.check_downed(0.25)
assert _v.freeze == 5.0 and 'AUFGEWACHT!' not in _g.floats_txt
# Lange Betaeubung wird wachgeruettelt, benommen statt Sofort-Kampf.
_n = _finder(); _v = _down_victim(x=60.0, stun=5.0)
_g = _body_game([_n, _v], [])
for _ in range(10): _g.check_downed(0.25)
assert _v.stun == 0.0 and _v.state == 'search' and _v.hitstun > 0.0
# Zivilist weckt Zivilisten; der Geweckte flieht.
_n = _finder('civilian'); _v = _down_victim('civilian', x=60.0, sleep=14.0)
_g = _body_game([_n, _v], [])
for _ in range(10): _g.check_downed(0.25)
assert _v.sleep == 0.0 and _v.state == 'flee' and not _g.crimes
# Zivilist findet bewusstlosen Polizisten: flieht + meldet einmal.
_n = _finder('civilian'); _v = _down_victim('cop', sleep=14.0)
_g = _body_game([_n, _v], [])
for _ in range(5): _g.check_downed(0.25)
assert _v.down_found and _n.state == 'flee' and len(_g.crimes) == 1
assert _g.crimes[0].faction == 'law' and _v.sleep == 14.0
for _ in range(5): _g.check_downed(0.25)
assert len(_g.crimes) == 1          # kein Doppelzaehlen
# Polizei weckt auch Gang-Bewusstlosen und sucht den Ort ab.
_n = _finder('cop'); _v = _down_victim(x=60.0, sleep=14.0)
_g = _body_game([_n, _v], [])
for _ in range(10): _g.check_downed(0.25)
assert _v.sleep == 0.0 and _n.state == 'search'
# Gang ignoriert Zivil-Bewusstlosen, Zivilist ignoriert Gang.
_n = _finder(); _v = _down_victim('civilian', sleep=14.0)
_g = _body_game([_n, _v], [])
for _ in range(8): _g.check_downed(0.25)
assert not _v.down_found
_n = _finder('civilian'); _v = _down_victim(sleep=14.0)
_g = _body_game([_n, _v], [])
for _ in range(8): _g.check_downed(0.25)
assert not _v.down_found
_gsrc = open('game.py', encoding='utf-8').read()
assert 'self.check_downed(dt)' in _gsrc


# Koerper ziehen ehrlich: Gegenmittel zur Entdeckung -- langsam,
# Haende voll, Schleifen hoerbar, Schlafende wachen schneller auf,
# Aufwachen/Rolle/E lassen ehrlich los, Entdeckte bleiben entdeckt.
assert D.BAL['drag_speed_mult'] == 0.45
assert D.BAL['drag_noise_radius'] == 120.0
assert any('Körper ziehen ehrlich' in t and '45 %' in t for t in D.TIPS)
class _DragP:
    is_player = True; downed = dead = False; cloak = 0.0
    freeze = stun = 0.0; drag = None; drag_noise_t = 0.0
    def __init__(self, x=0.0, y=0.0): self.x, self.y = x, y
    def break_cloak(self): self.cloak = 0.0
def _drag_game(players, bodies, active=()):
    g = GM.Game.__new__(GM.Game)
    g.players = players; g.bodies = bodies; g.active = list(active)
    g.noises = []; g.floats_txt = []
    g.world = type('W', (), {
        'move': lambda s, x, y, dx, dy, r, flying=False:
            (x + dx, y + dy, False, False),
        'los': lambda s, *a: True})()
    g.noise = lambda x, y, r, src=None, quiet=False: \
        g.noises.append((r, quiet))
    g.float_text = lambda x, y, s, c=(255, 255, 255), z=14: \
        g.floats_txt.append(s)
    g.sfx = lambda *a: None
    return g
# Leiche ziehen: folgt auf drag_follow Abstand, Schleif-Laerm leise.
_p = _DragP(120.0); _b = _body(x=0.0)
_g = _drag_game([_p], [_b])
_g.do_interact(_p, 'drag', _b)
assert _p.drag == ('body', _b)
for _ in range(20): _g.update_drag(0.1)
assert abs(_b['x'] - (120.0 - D.BAL['drag_follow'])) < 1.0
assert _g.noises and all(r == D.BAL['drag_noise_radius'] and q
                         for r, q in _g.noises)
# E laesst los, Koerper bleibt liegen.
_g.do_interact(_p, 'drag_drop', _b)
assert _p.drag is None and _b['x'] > 80.0
# Schon entdeckt bleibt entdeckt (kein Wegziehen ins Vergessen).
_b['found'] = True; _p.x = _b['x'] + 40.0
_g.do_interact(_p, 'drag', _b)
for _ in range(20):
    _p.x += 10.0; _g.update_drag(0.1)
assert _b['found'] and _p.drag is not None and _b['x'] > 150.0
# Bewusstlosen ziehen: Schlaf klingt schneller ab, Aufwachen laesst los.
_v = _down_victim(x=0.0, sleep=1.0); _p = _DragP(120.0)
_g = _drag_game([_p], [], [_v])
_g.do_interact(_p, 'drag', _v)
assert _p.drag == ('npc', _v)
_g.update_drag(0.1)
assert abs(_v.sleep - (1.0 - 0.1 * D.BAL['drag_sleep_extra'])) < 1e-9
_v.sleep = 0.0
_g.update_drag(0.1)
assert _p.drag is None and 'Aufgewacht!' in _g.floats_txt
# Zu weit weg / Bruder am Boden: ehrlich loslassen.
_p = _DragP(0.0); _b = _body(x=0.0); _g = _drag_game([_p], [_b])
_g.do_interact(_p, 'drag', _b); _p.x = 500.0
_g.update_drag(0.1); assert _p.drag is None
_p = _DragP(0.0); _g = _drag_game([_p], [_b])
_g.do_interact(_p, 'drag', _b); _p.downed = True
_g.update_drag(0.1); assert _p.drag is None
# Tempo: Ziehen bremst auf drag_speed_mult (echte Player.speed).
import actors as _AC2
_pl = _AC2.Player.__new__(_AC2.Player)
_pl.cls = 'runner'; _pl.cdef = D.CLASSES['runner']; _pl.mods = []
_pl.hp = _pl.maxhp = 100.0; _pl.buff_stim = 0.0; _pl.slow = 0.0
_pl.chill = 0.0; _pl.spin = 0.0; _pl.cloak = 0.0; _pl.drag = None
_gw = type('G', (), {'weather': type('W', (), {'move_mult': 1.0})()})()
_s0 = _pl.speed(_gw); _pl.drag = ('body', {})
assert abs(_pl.speed(_gw) - _s0 * D.BAL['drag_speed_mult']) < 1e-9
# Prompt-Beschreibung nennt Tempo/Laerm/Entdeckt vor dem Druck.
_desc = GM.interact_desc(_g, _p, 'drag', dict(_b, found=True),
                         'Leiche ziehen', 0)
assert '45%' in _desc and '120 px' in _desc and 'entdeckt' in _desc
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
assert 'self.update_drag(dt)' in _gsrc
assert "g.drop_drag(self, 'Rolle lässt los')" in _asrc
assert 'Hände voll' in _asrc


# Licht ehrlich: Exposure aus echten Prop-Lichtern, dunkel schuetzt,
# hell verraet, Neutralpunkt = bisheriges Verhalten, HUD-Chip.
assert D.BAL['light_dark_sight_mult'] == 0.65
assert D.BAL['light_dark_detect_mult'] == 1.70
assert any('Licht ehrlich' in t and '65 %' in t for t in D.TIPS)
assert GM.light_sight_mult(0.5) == 1.0 and GM.light_detect_mult(0.5) == 1.0
assert GM.light_label(0.5) == 'Halbdunkel'
assert GM.light_sight_mult(float('nan')) == 1.0
assert GM.light_label(0.0) == 'Dunkel' and GM.light_label(1.0) == 'Hell'
def _light_game(lights, power=True):
    g = GM.Game.__new__(GM.Game)
    g.lights_static = lights; g.power_on = power; g.time = 0.0
    return g
def _lamp(x=0.0, inten=0.95, kind='streetlamp', disabled=0.0):
    p = type('LP', (), {'kind': kind, 'dead': False,
                        'disabled': disabled})()
    return [x, 0.0, 250.0, (255, 205, 150), inten, p]
_g = _light_game([])
_e = _g.light_exposure(0.0, 0.0)
assert abs(_e - D.BAL['light_ambient']) < 1e-9
assert GM.light_label(_e) == 'Dunkel'
assert GM.light_sight_mult(_e) == 0.65 and GM.light_detect_mult(_e) == 1.70
_g = _light_game([_lamp()])
_e = _g.light_exposure(0.0, 0.0)
assert _e > 0.9 and GM.light_label(_e) == 'Hell'
assert GM.light_sight_mult(_e) == 1.10 and GM.light_detect_mult(_e) == 0.75
# Fern von der Lampe wieder dunkel, ausgeschaltet leuchtet nichts,
# Strassenlampe ohne Strom nur gedimmt.
assert GM.light_label(_g.light_exposure(600.0, 0.0)) == 'Dunkel'
_g2 = _light_game([_lamp(disabled=30.0)])
assert abs(_g2.light_exposure(0.0, 0.0)
           - D.BAL['light_ambient']) < 1e-9
assert (_light_game([_lamp()], power=False).light_exposure(0.0, 0.0)
        < _g.light_exposure(0.0, 0.0))
# Kamera-Restzeit nennt den Licht-Faktor ehrlich.
_cam = _Cam(); _cam.detect = 0.5; _cam._light_exp = 0.0
assert GM.camera_label(_cam) == 'KAMERA SIEHT EUCH · Alarm in 0,9s', \
    GM.camera_label(_cam)
_cam._light_exp = 1.0
assert GM.camera_label(_cam) == 'KAMERA SIEHT EUCH · Alarm in 0,4s', \
    GM.camera_label(_cam)
# Leiche im Dunkeln: spaeter gefunden als im neutralen Licht.
_n = _finder(); _b = _body(); _g = _body_game([_n], [_b])
_g.lights_static = []
for _ in range(5): _g.check_bodies(0.25)
assert not _b['found'] and 0.0 < _b['seen'] < 1.0
for _ in range(3): _g.check_bodies(0.25)
assert _b['found']
# Verdrahtung: Wahrnehmung, Kamera, Fund und HUD-Chip nutzen Licht.
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
_usrc = open('ui.py', encoding='utf-8').read()
assert 'g.light_exposure(p.x, p.y)' in _asrc
assert 'D.light_detect_mult(_exp)' in _asrc
assert 'self.light_exposure(q.x, q.y)' in _gsrc
assert 'light_label(_exp)' in _gsrc and "'Halbdunkel'" in _usrc


# Dynamisches Licht ehrlich: Muendungsfeuer/Explosion/Feuer/Blitz
# verraten im Dunkeln, Waende blockieren, Komfort aendert nur Bild.
assert any('Dynamisches Licht ehrlich' in t and '0,45 s' in t
           for t in D.TIPS)
assert D.muzzle_light(40) == (70.0, 0.35, 0.18)      # tranq leise
assert D.muzzle_light(160)[2] == 0.18
_r, _s, _t = D.muzzle_light(800)                      # rocket laut
assert _r == 300.0 and _s == 0.85 and _t == 0.45
assert D.muzzle_light(float('nan'))[0] == 300.0       # kaputt = laut
_g = _light_game([])
_g.reveal_lights = []; _g.zones = []; _g.players = []; _g.active = []
_g.weather = type('W', (), {'flash': 0.0})()
_g.world = type('WL', (), {'los': lambda s, a, b, c, d: True})()
assert GM.light_label(_g.light_exposure(0.0, 0.0)) == 'Dunkel'
_g.reveal_light(0.0, 0.0, 300.0, 0.85, 0.45)
_e = _g.light_exposure(0.0, 0.0)
assert _e > 0.85 and GM.light_label(_e) == 'Hell', _e
assert GM.light_label(_g.light_exposure(400.0, 0.0)) == 'Dunkel'
# Abklingen: halbe Zeit = deutlich dunkler, vorbei = wieder dunkel.
_g.reveal_lights[0][4] = 0.225; _g._reveal_ver += 1
_e2 = _g.light_exposure(0.0, 0.0)
assert D.BAL['light_ambient'] < _e2 < _e, (_e, _e2)
_g.reveal_lights = []; _g._reveal_ver += 1
assert GM.light_label(_g.light_exposure(0.0, 0.0)) == 'Dunkel'
# Wand blockiert den Blitz ehrlich.
_g.world = type('WL', (), {'los': lambda s, a, b, c, d: False})()
_g.reveal_light(0.0, 0.0, 300.0, 0.85, 0.45)
assert GM.light_label(_g.light_exposure(100.0, 0.0)) == 'Dunkel'
assert GM.light_label(_g.light_exposure(0.0, 0.0)) == 'Hell'
# Feuerzone und brennender Bruder leuchten, solange sie brennen.
_g.reveal_lights = []; _g._reveal_ver += 1
_g.world = type('WL', (), {'los': lambda s, a, b, c, d: True})()
_g.zones = [[0.0, 0.0, 85, 6.0, None, 'fire', None]]
assert GM.light_label(_g.light_exposure(0.0, 0.0)) == 'Hell'
_g.zones[0][3] = 0.0
assert GM.light_label(_g.light_exposure(0.0, 0.0)) == 'Dunkel'
_bp = type('BP', (), {'x': 0.0, 'y': 0.0, 'dead': False,
                      'burn': 2.0})()
_g.players = [_bp]
assert GM.light_label(_g.light_exposure(0.0, 0.0)) == 'Hell'
_bp.burn = 0.0
assert GM.light_label(_g.light_exposure(0.0, 0.0)) == 'Dunkel'
# Gewitterblitz: kurz alles hell, danach wieder dunkel.
_g.weather.flash = 0.6
assert _g.light_exposure(0.0, 0.0) >= 0.8
_g.weather.flash = 0.0
assert GM.light_label(_g.light_exposure(0.0, 0.0)) == 'Dunkel'
# Nur Bild-Blitz (Komfort) erzeugt keine Spielregel-Exposure.
_g.flashes = []
_g.light_flash(0.0, 0.0, 300, (255, 255, 255), 0.35, 2.2)
assert _g.flashes
assert GM.light_label(_g.light_exposure(0.0, 0.0)) == 'Dunkel'
# Verdrahtung an den echten Quellen.
_gsrc = open('game.py', encoding='utf-8').read()
assert 'D.muzzle_light(w[' in _gsrc
assert "dyn_explosion_r_mult" in _gsrc and "dyn_emp_r_mult" in _gsrc
assert "dyn_melee_r" in _gsrc and 'self.reveal_lights = [L for L' in _gsrc


# Fussspuren ehrlich: frische Spur verraten Richtung, alte nicht,
# Wetter/Jahreszeit loeschen, Schleifspur haelt doppelt.
assert any('Fußspuren ehrlich' in t and '45 s' in t for t in D.TIPS)
assert D.track_life('winter', 'klar') == 45.0
assert D.track_life('winter', 'blizzard') < D.track_life('winter', 'schnee') < 45.0
assert D.track_life('summer', 'klar') < D.track_life('spring', 'klar') < 45.0
assert D.track_life('winter', 'klar', drag=True) == 90.0
assert D.track_life('kaputt', 'kaputt') == 45.0
def _track_game(npcs, tracks, los=True):
    g = _body_game(npcs, [])
    g.tracks = tracks; g._track_t = 0.0; g.time = 0.0
    g.world = type('W', (), {'los': lambda s, *a: los,
                             'tile': lambda s, tx, ty: 3})()
    g.weather = type('W', (), {'season': 'winter', 'state': 'klar'})()
    return g
def _track(x=200.0, drag=False, age=0.0, life=45.0, sneak=False):
    return {'x': x, 'y': 0.0, 'dx': 1.0, 'dy': 0.0, 't': -age,
            'life': life, 'drag': drag, 'sneak': sneak, 'side': 1}
# Frisch vorne: Verdacht, dann Suche in Laufrichtung (x + ahead).
_n = _finder(); _g = _track_game([_n], [_track()])
_g.check_tracks(0.25)
assert 0.0 < _n.suspicion < 1.0 and _n.state != 'search'
for _ in range(6): _g.check_tracks(0.25)
assert _n.state == 'search' and _n.goal == (330.0, 0.0), _n.goal
assert _n.search_t == D.BAL['track_follow_s'] and _n.alerted
assert 'FUSSSPUREN!' in _g.floats_txt
# Alt (unter Frische-Schwelle) / Ruecken / Wand / fern / Schlaf: nichts.
for _tr, _kw, _los in ((_track(age=40.0), {}, True),
                       (_track(), {'ang': 3.14}, True),
                       (_track(), {}, False),
                       (_track(x=500.0), {}, True)):
    _n = _finder(**_kw); _g = _track_game([_n], [_tr], los=_los)
    for _ in range(10): _g.check_tracks(0.25)
    assert _n.state != 'search' and _n.track_seen == 0.0
_n = _finder(); _n.sleep = 5.0; _g = _track_game([_n], [_track()])
for _ in range(10): _g.check_tracks(0.25)
assert _n.state != 'search'
# Zivilist folgt nie, auch nicht frisch.
_n = _finder('civilian'); _g = _track_game([_n], [_track()])
for _ in range(10): _g.check_tracks(0.25)
assert _n.state != 'search'
# Schleifspur faellt schneller auf als normale Spur.
_n1 = _finder(); _g1 = _track_game([_n1], [_track()])
_n2 = _finder(); _g2 = _track_game([_n2], [_track(drag=True, life=90.0)])
_g1.check_tracks(0.25); _g2.check_tracks(0.25)
assert _n2.track_seen > _n1.track_seen > 0.0
for _ in range(4): _g2.check_tracks(0.25)
assert 'SCHLEIFSPUR!' in _g2.floats_txt
# Abgelaufene Spur wird echt entfernt, kaputte Staerke = 0.
_g = _track_game([], [_track(age=100.0)])
_g.check_tracks(0.25)
assert _g.tracks == []
assert _g.track_strength({'t': float('nan'), 'life': 45.0}) == 0.0
# add_track: nur Schnee (Tile 3), Richtung aus Bewegung, Tarnung egal.
_p = type('P', (), {'x': 100.0, 'y': 100.0, 'vx': 200.0, 'vy': 0.0,
                    'ang': 0.0, 'drag': None, 'cloak': 5.0})()
_g = _track_game([], [])
_tr = _g.add_track(_p)
assert _tr and _tr['dx'] == 1.0 and _tr['life'] == 45.0 and not _tr['drag']
_p.drag = ('body', {})
_tr = _g.add_track(_p)
assert _tr['drag'] and _tr['life'] == 90.0
_g.world = type('W', (), {'tile': lambda s, tx, ty: 4})()  # Eis
assert _g.add_track(_p) is None
# Verdrahtung: Schritt legt Spur, Update prueft sie.
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
assert 'g.add_track(self)' in _asrc and 'snow_footprint' not in _asrc
assert 'self.check_tracks(dt)' in _gsrc


# Blutspur ehrlich: Verwundete tropfen in Bewegung, Patrouillen
# folgen frischem Blut, Heilen stoppt, Regen waescht.
assert any('Blutspur ehrlich' in t and '35 %' in t for t in D.TIPS)
assert D.blood_life('winter', 'klar') == 60.0
assert D.blood_life('winter', 'regen') < D.blood_life('winter', 'schnee') < 60.0
assert D.blood_life('summer', 'klar') < D.blood_life('winter', 'klar')
assert D.blood_life('kaputt', 'kaputt') == 60.0
def _blood_game(npcs, drops, los=True):
    g = _body_game(npcs, [], los=los)
    g.blood = drops; g._blood_t = 0.0; g._blood_check_t = 0.0
    g._blood_pos = {}; g.players = []; g.time = 0.0
    g.weather = type('W', (), {'season': 'winter', 'state': 'klar'})()
    g.indoor = False
    return g
def _drop(x=200.0, age=0.0, life=60.0, player=True, faction=None,
          heavy=False):
    return {'x': x, 'y': 0.0, 'dx': 1.0, 'dy': 0.0, 't': -age,
            'life': life, 'heavy': heavy, 'player': player,
            'faction': faction}
# Tropfen: verwundet + Bewegung tropft, gesund/still/Roboter nicht.
_p = type('P', (), {'x': 0.0, 'y': 0.0, 'hp': 30.0, 'maxhp': 100.0,
                    'dead': False, 'is_player': True})()
_g = _blood_game([], []); _g.players = [_p]
_g.update_blood(0.1); assert _g.blood == []          # erste Position
_p.x += 20.0; _g.update_blood(0.1)
assert len(_g.blood) == 1 and _g.blood[0]['player']
assert _g.blood[0]['dx'] == 1.0 and not _g.blood[0]['heavy']
_p.x += 20.0; _g.update_blood(0.1)
assert len(_g.blood) == 1                            # Intervall laeuft
for _ in range(6):
    _p.x += 20.0; _g.update_blood(0.1)
assert len(_g.blood) == 2                            # naechster Tropfen
_p.hp = 90.0
for _ in range(10):
    _p.x += 20.0; _g.update_blood(0.1)
assert len(_g.blood) == 2                            # geheilt: Stopp
_p.hp = 10.0
for _ in range(10):
    _g.update_blood(0.1)
assert len(_g.blood) == 2                            # Stillstand: nichts
_p.body = 'robot'; _p.x += 20.0; _g.update_blood(0.1)
_p.x += 20.0; _g.update_blood(0.1)
assert len(_g.blood) == 2                            # Roboter blutet nicht
del _p.body
# Schwer verwundet: heavy + kuerzeres Intervall, Chip warnt.
assert GM.blood_frac(_p) == 0.1
_chips = GM.status_chips(_p)
assert any(c[0] == 'Blutet' and c[1] is None for c in _chips)
_p.hp = 90.0
assert not any(c[0] == 'Blutet' for c in GM.status_chips(_p))
_p.hp = float('nan')
assert GM.blood_frac(_p) is None
# Frisch vorne: Verdacht, dann Suche in Laufrichtung (x + ahead).
_n = _finder(); _g = _blood_game([_n], [_drop()])
_g.check_blood(0.25)
assert 0.0 < _n.suspicion < 1.0 and _n.state != 'search'
for _ in range(6): _g.check_blood(0.25)
assert _n.state == 'search' and _n.goal == (340.0, 0.0), _n.goal
assert _n.search_t == D.BAL['blood_follow_s'] and _n.alerted
assert 'BLUTSPUR!' in _g.floats_txt
# Alt / Ruecken / Wand / fern / Schlaf: nichts.
for _d, _kw, _los in ((_drop(age=55.0), {}, True),
                      (_drop(), {'ang': 3.14}, True),
                      (_drop(), {}, False),
                      (_drop(x=600.0), {}, True)):
    _n = _finder(**_kw); _g = _blood_game([_n], [_d], los=_los)
    for _ in range(10): _g.check_blood(0.25)
    assert _n.state != 'search' and _n.blood_seen == 0.0
_n = _finder(); _n.sleep = 5.0; _g = _blood_game([_n], [_drop()])
for _ in range(10): _g.check_blood(0.25)
assert _n.state != 'search'
# Zivilist flieht vor Blut statt zu folgen.
_n = _finder('civilian'); _g = _blood_game([_n], [_drop()])
for _ in range(8): _g.check_blood(0.25)
assert _n.state == 'flee' and 'BLUT!' in _g.floats_txt
# Eigenes Blut: eigene Fraktion sucht, fremde ignoriert, Polizei alles.
_n = _finder(); _g = _blood_game(
    [_n], [_drop(player=False, faction=_n.faction)])
for _ in range(8): _g.check_blood(0.25)
assert _n.state == 'search'
_n = _finder(); _g = _blood_game(
    [_n], [_drop(player=False, faction='civil')])
for _ in range(10): _g.check_blood(0.25)
assert _n.state != 'search' and _n.blood_seen == 0.0
_n = _finder('cop'); _g = _blood_game(
    [_n], [_drop(player=False, faction='gang')])
for _ in range(8): _g.check_blood(0.25)
assert _n.state == 'search'
# Schwerer Tropfen faellt schneller auf; abgelaufen wird entfernt.
_n1 = _finder(); _g1 = _blood_game([_n1], [_drop()])
_n2 = _finder(); _g2 = _blood_game([_n2], [_drop(heavy=True)])
_g1.check_blood(0.25); _g2.check_blood(0.25)
assert _n2.blood_seen > _n1.blood_seen > 0.0
_g = _blood_game([], [_drop(age=100.0)])
_g.check_blood(0.25)
assert _g.blood == []
assert _g.blood_strength({'t': float('nan'), 'life': 60.0}) == 0.0
# Verdrahtung: Update tropft + prueft, Zeichnung + Chip-Farbe da.
_gsrc = open('game.py', encoding='utf-8').read()
_usrc = open('ui.py', encoding='utf-8').read()
assert 'self.update_blood(dt)' in _gsrc and 'self.check_blood(dt)' in _gsrc
assert 'blood_strength(_bd)' in _gsrc and "'Blutet'" in _usrc


# Ablenkung ehrlich: Flasche fliegt, zerschellt an Wand, Patrouille
# sucht am Aufprallort, Trick wird bei Wiederholung erkannt.
assert any('Ablenkung ehrlich' in t and '340 px' in t for t in D.TIPS)
assert _IN.keybinds()['distract'] == 'g'
assert any('Ablenkung' in t for _a, t in _IN.controls_help_kb())
def _distract_game(npcs, los=True, wall_t=None):
    g = _body_game(npcs, [], los=los)
    g.distractions = []; g.total_time = 100.0; g.sfx_txt = []
    g.weather = type('W', (), {'noise_mult': 1.0})()
    g.sfx = lambda name, *a, **k: g.sfx_txt.append(name)
    g.ring = lambda *a: None
    g.world = type('W', (), {
        'los': lambda s, *a: los, 'prop_blocks': {},
        'segment_tile_hits': lambda s, *a: (
            [(wall_t, 0, 0, 1, -1.0, 0.0)] if wall_t else [])})()
    return g
_p = type('P', (), {'x': 0.0, 'y': 22.0, 'ang': 0.0,
                    'downed': False, 'drag': None})()
# Freier Wurf: Ziel = Reichweite, Flugzeit aus Tempo, dann Aufprall.
_n = _finder(); _n.x = 300.0
_g = _distract_game([_n])
assert _g.throw_distraction(_p)
_b = _g.distractions[0]
assert abs(_b['tx'] - 340.0) < 1.0 and _b['dur'] > 0.4
_g.update_distractions(_b['dur'] / 2)
assert _g.distractions and _g.distractions[0]['z'] > 40.0
_g.update_distractions(_b['dur'])
assert _g.distractions == [] and 'glass' in _g.sfx_txt
assert _n.state == 'search' and _n.goal[0] > 330.0
assert _n.search_t == D.BAL['distract_search_s'] and not _n.alerted
assert 'GLAS!' in _g.floats_txt
# Wand stoppt die Flasche frueher, Aufprall an der Wand.
_g = _distract_game([], wall_t=0.5)
assert _g.throw_distraction(_p)
assert _g.distractions[0]['tx'] < 200.0
# Haende voll / am Boden: kein Wurf.
_p.drag = ('body', {})
assert not _g.throw_distraction(_p)
_p.drag = None; _p.downed = True
assert not _g.throw_distraction(_p)
_p.downed = False
# Kampf, Schlaf, Boss, fern, Wand dazwischen: ignoriert.
for _kw, _los, _x in (({'state': 'combat'}, True, 300.0),
                      ({'sleep': 5.0}, True, 300.0),
                      ({'boss': True}, True, 300.0),
                      ({}, True, 900.0), ({}, False, 100.0)):  # 240 px hinter Wand > 45% von 300
    _n = _finder(); _n.x = _x
    for _k, _v in _kw.items(): setattr(_n, _k, _v)
    _g = _distract_game([_n], los=_los)
    assert _g.distract_impact(340.0, 0.0) == 0
    assert _n.state != 'search'
# Zivilist dreht nur den Kopf, sucht nicht.
_n = _finder('civilian'); _n.x = 300.0; _n.ang = 3.14
_g = _distract_game([_n])
assert _g.distract_impact(340.0, 0.0) == 0
assert abs(_n.ang) < 0.2 and _n.state != 'search'
# Trick-Gedaechtnis: zweiter halb, dritter erkannt, nach Pause wieder voll.
_n = _finder(); _n.x = 300.0; _g = _distract_game([_n])
assert _g.distract_impact(340.0, 0.0) == 1
assert _n.search_t == D.BAL['distract_search_s']
_n.state = 'calm'; _n.search_t = 0.0; _g.total_time += 5.0
assert _g.distract_impact(340.0, 0.0) == 1
assert _n.search_t == D.BAL['distract_search_s'] / 2
_n.state = 'calm'; _n.search_t = 0.0; _g.total_time += 5.0
assert _g.distract_impact(340.0, 0.0) == 0
assert _n.state != 'search' and 'TRICK ERKANNT' in _g.floats_txt
_g.total_time += D.BAL['distract_memory_s'] + 1.0
assert _g.distract_impact(340.0, 0.0) == 1
assert _n.search_t == D.BAL['distract_search_s']
# Verdrahtung: Eingabe, Update, Zeichnung, HUD-Chip.
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
_isrc = open('inputs.py', encoding='utf-8').read()
_usrc = open('ui.py', encoding='utf-8').read()
assert 'throw_distraction' in _asrc and 'distract_p' in _isrc
assert 'self.update_distractions(dt)' in _gsrc
assert "'Flasche'" in _gsrc and "'Flasche'" in _usrc

# Schleichen ehrlich: geduckte Haltung nutzt Wahrnehmung, Licht,
# Laerm und Spuren aktiv statt nur Tarnung als Faehigkeit.
assert any('Schleichen ehrlich' in t and '45 %' in t for t in D.TIPS)
assert _IN.keybinds()['sneak'] == 'lctrl'
assert any('Schleichen' in t for _a, t in _IN.controls_help_kb())
# Haltung + Tempo + Schrittlaerm echt ueber Player.update.
_g, _pl = _BufGame(), _buf_player(); _noises = []
_g.noise = lambda x, y, r, *a, **k: _noises.append(r)
_sp0 = _pl.speed(_g)
for _ in range(12): _pl.update(_g, _inp(mx=1.0, sneak=True), 1/60)
assert _pl.sneaking and abs(_pl.speed(_g) / _sp0
                            - D.BAL['sneak_speed_mult']) < 1e-9
assert _noises and abs(_noises[-1] - D.BAL['noise_step_radius']
                       * D.BAL['sneak_step_mult']) < 1e-9, _noises
assert any(c[0] == 'Schleicht' for c in GM.status_chips(_pl))
# Rolle, Haende voll, Boden, Einfrieren beenden die Haltung ehrlich.
_pl.update(_g, _inp(mx=1.0, sneak=True, dodge_p=True), 1/60)
assert not _pl.sneaking and _pl.dodge_t > 0
_pl.dodge_t = 0.0; _pl.drag = ('body', {})
_pl.update(_g, _inp(mx=1.0, sneak=True), 1/60); assert not _pl.sneaking
_pl.drag = None; _pl.freeze = 1.0
_pl.update(_g, _inp(mx=1.0, sneak=True), 1/60); assert not _pl.sneaking
_pl.freeze = 0.0; _pl.downed = True
_pl.update(_g, _inp(mx=1.0, sneak=True), 1/60); assert not _pl.sneaking
# Wahrnehmung: geduckt kuerzere Sicht, langsamerer Verdacht,
# kleinerer Nahbereich hinter dem Ruecken.
_p = _PercP(350.0); _p.sneaking = True
_n = _perc_npc(); _g = _PercG([_p]); _g.active = _g.npcs = [_n]
for _ in range(10): _n.think(_g)
assert _n.suspicion == 0.0 and _n.state == 'calm'
_p = _PercP(350.0); _p.sneaking = False
_n = _perc_npc(); _g = _PercG([_p]); _g.active = _g.npcs = [_n]
_n.think(_g); assert _n.suspicion > 0.0
_susp = []
for _sn in (False, True):
    _p = _PercP(200.0); _p.sneaking = _sn
    _n = _perc_npc(); _g = _PercG([_p]); _g.active = _g.npcs = [_n]
    _n.think(_g); _susp.append(_n.suspicion)
assert 0.0 < _susp[1] < _susp[0]
_p = _PercP(-80.0); _p.sneaking = True
_n = _perc_npc(); _g = _PercG([_p]); _g.active = _g.npcs = [_n]
for _ in range(10): _n.think(_g)
assert _n.suspicion == 0.0
# Kamera-Restzeit nennt den Schleich-Faktor wie die Ausfuehrung.
_cam = _Cam(); _cam.detect = 0.5; _cam._light_exp = 0.5
_cam._sneak_seen = False
assert GM.camera_label(_cam) == 'KAMERA SIEHT EUCH · Alarm in 0,6s'
_cam._sneak_seen = True
assert GM.camera_label(_cam) == 'KAMERA SIEHT EUCH · Alarm in 0,9s', \
    GM.camera_label(_cam)
# Flache Spur: kuerzere Lebensdauer, langsamere Erkennung.
assert D.track_life('winter', 'klar', sneak=True) == 45.0 * 0.55
assert D.track_life('winter', 'klar', drag=True, sneak=True) == 90.0
_p = type('P', (), {'x': 100.0, 'y': 100.0, 'vx': 200.0, 'vy': 0.0,
                    'ang': 0.0, 'drag': None, 'cloak': 0.0,
                    'sneaking': True})()
_g = _track_game([], []); _tr = _g.add_track(_p)
assert _tr['sneak'] and _tr['life'] == 45.0 * 0.55
_n1 = _finder(); _g1 = _track_game([_n1], [_track()])
_n2 = _finder(); _g2 = _track_game(
    [_n2], [_track(sneak=True, life=45.0 * 0.55)])
_g1.check_tracks(0.25); _g2.check_tracks(0.25)
assert 0.0 < _n2.track_seen < _n1.track_seen
# Pad: halber Stick schleicht, voller laeuft, Stillstand nicht.
class _SneakPad:
    def __init__(self, lx): self.lx = lx
    def get_numaxes(self): return 6
    def get_axis(self, a): return (self.lx, 0.0, 0.0, 0.0, -1.0, -1.0)[a]
    def get_numbuttons(self): return 10
    def get_button(self, b): return 0
    def get_numhats(self): return 1
    def get_hat(self, h): return (0, 0)
_SE.set('deadzone_level', 1)
assert _mgr2._poll_pad(_SneakPad(0.45))['sneak']
assert not _mgr2._poll_pad(_SneakPad(0.95))['sneak']
assert not _mgr2._poll_pad(_SneakPad(0.0))['sneak']
# Verdrahtung: Eingabe, Wahrnehmung, Kamera, Spur, HUD, Zeichnung.
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
_isrc = open('inputs.py', encoding='utf-8').read()
_usrc = open('ui.py', encoding='utf-8').read()
assert "'sneak'" in _isrc and 'sneak=sneak' in _isrc
assert "D.BAL['sneak_detect_mult']" in _asrc
assert "D.BAL['sneak_sight_mult']" in _gsrc
assert "'Schleicht'" in _gsrc and "'Schleicht'" in _usrc



# Schloesser ehrlich: leiser Weg ohne Karte, geduckt Karte sparen,
# Klick-Laerm im Kanal, Tarnung bricht, Abbruch setzt zurueck.
assert any('Schlösser ehrlich' in t and '6 s' in t for t in D.TIPS)
class _LockP:
    def __init__(self, cls='runner', items=None, sneak=False):
        self.cls, self.items, self.sneaking = cls, items or {}, sneak
        self.x = self.y = 24.0; self.hold_t = 0.0
        self.hold_target = None; self.hold_active = False
        self.prompt = None; self.drag = None; self.downed = False
        self.cloak = 5.0; self.ambush = True
    def break_cloak(self): self.cloak = 0.0; self.ambush = False
    def use_up(self, k):
        if self.items.get(k): self.items[k] -= 1; return True
        return False
assert GM.door_lock_action(_LockP()) == \
    ('Schloss knacken', D.BAL['lockpick_hold'], 'knacken')
assert GM.door_lock_action(_LockP(items={'keycard': 1}))[2] == 'karte'
assert GM.door_lock_action(
    _LockP(items={'keycard': 1}, sneak=True))[2] == 'knacken'
assert GM.door_lock_action(_LockP('hacker')) == \
    ('Tür hacken', D.BAL['hacker_door_hold'], 'hack')
_d = GM.interact_desc(_ig, _LockP(), 'door', (1, 0),
                      'Schloss knacken', D.BAL['lockpick_hold'])
assert '6,0 s' in _d and '90 px' in _d and 'keine Karte' in _d, _d
_d = GM.interact_desc(_ig, _LockP(items={'keycard': 2}), 'door',
                      (1, 0), 'Mit Schlüsselkarte öffnen', 0)
assert 'geduckt knacken spart sie' in _d, _d
class _LockW:
    def __init__(self): self.tiles = {(1, 0): GM.C.T_DOOR_LOCKED}
    def tile(self, x, y): return self.tiles.get((x, y), 0)
    def set_tile(self, x, y, t): self.tiles[(x, y)] = t
def _lock_game():
    g = GM.Game.__new__(GM.Game)
    g.world = _LockW(); g.bodies = []; g.pickups = []; g.props = []
    g.active = []; g.players = []; g.credits = 0
    g.other = lambda p: None; g.sfx = lambda *a, **k: None
    g.noises = []
    g.noise = lambda x, y, r, src=None, quiet=False: \
        g.noises.append((r, quiet))
    return g
_SE.set('hold_level', 0)
# Ohne Karte: 6 s Kanal, Klicks alle 1,5 s leise, Tarnung bricht.
_g, _lp = _lock_game(), _LockP()
_g.interact(_lp, _HoldInp(True, True), 1.4)
assert _lp.prompt[0] == 'Schloss knacken' and _g.noises == []
assert _lp.cloak == 0.0 and not _lp.ambush
_g.interact(_lp, _HoldInp(True, False), 0.2)      # 1,6 s: 1. Klick
assert _g.noises == [(D.BAL['lockpick_noise'], True)], _g.noises
_g.interact(_lp, _HoldInp(False, False), 0.1)     # loslassen: Abbruch
assert _lp.hold_t == 0.0 and \
    _g.world.tiles[(1, 0)] == GM.C.T_DOOR_LOCKED
for _ in range(48): _g.interact(_lp, _HoldInp(True, False), 0.125)
assert _g.world.tiles[(1, 0)] == GM.C.T_DOOR
assert len(_g.noises) == 1 + 4, _g.noises         # Klicks bei 1,5..6
# Geduckt mit Karte: knackt, Karte bleibt. Stehend: Karte weg.
_g, _lp = _lock_game(), _LockP(items={'keycard': 1}, sneak=True)
for _ in range(48): _g.interact(_lp, _HoldInp(True, False), 0.125)
assert _g.world.tiles[(1, 0)] == GM.C.T_DOOR
assert _lp.items['keycard'] == 1
_g, _lp = _lock_game(), _LockP(items={'keycard': 1})
_g.interact(_lp, _HoldInp(False, True), 0.1)
assert _g.world.tiles[(1, 0)] == GM.C.T_DOOR
assert _lp.items['keycard'] == 0 and _g.noises == []
# Netzlaeufer hackt weiter schnell und ohne Klick-Laerm.
_g, _lp = _lock_game(), _LockP('hacker')
_g.interact(_lp, _HoldInp(True, True), D.BAL['hacker_door_hold'])
assert _g.world.tiles[(1, 0)] == GM.C.T_DOOR and _g.noises == []
# Verdrahtung: Aktion, Klick, Verbrauch nur auf Karten-Weg.
_gsrc = open('game.py', encoding='utf-8').read()
assert 'door_lock_action(p)' in _gsrc
assert "D.BAL['lockpick_noise']" in _gsrc
assert "door_lock_action(p)[2] == 'karte'" in _gsrc


# Niederschlag ehrlich: geduckt von hinten Griff statt Kill, Kanal,
# Zeugen-Reihenfolge, Abbruch entdeckt, Elite/Roboter/Boss-Matrix.
assert any('Niederschlag ehrlich' in t and '25 s' in t for t in D.TIPS)
assert GM.takedown_label(0.8, 25.0) == \
    'Nahkampf: Niederschlag 0,8 s · schläft 25 s'
assert 'EMP-Griff' in GM.takedown_label(0.8, 14.0, True)
class _TdP:
    def __init__(self, sneak=True, cloak=0.0):
        self.x, self.y, self.ang = 0.0, 0.0, 0.0
        self.hp = self.maxhp = 100.0
        self.sneaking, self.cloak = sneak, cloak
        self.downed = False; self.drag = None
        self.dodge_t = self.charge_t = 0.0
        self.freeze = self.stun = 0.0
        self.takedown = None; self.takedown_hint = None
        self.melee_cd = 0.0; self.ambush = cloak > 0
    def break_cloak(self): self.cloak = 0.0; self.ambush = False
class _TdN:
    def __init__(self, kind='thug', faction='gang', body='flesh'):
        self.x, self.y, self.ang = 40.0, 0.0, 0.0   # Blick weg (+x)
        self.kind, self.faction, self.body = kind, faction, body
        self.hp = self.maxhp = 80.0; self.shield = 0.0
        self.dead = self.boss = self.psycho = self.flying = False
        self.state = 'calm'; self.alerted = self.provoked = False
        self.suspicion = 0.0; self.suspicion_pos = None
        self.sleep = self.stun = self.freeze = 0.0
        self.affixes = []; self.target = None; self.windup = 0.0
        self.hitstun = 0.0; self.boss_outcome = None
    def alert(self, g, pos=None, spread=True):
        self.alerted = True; self.state = 'search'; self.goal = pos
class _TdW:
    def __init__(self, los=True): self._los = los
    def los(self, *a): return self._los
def _td_game(npcs, los=True):
    g = GM.Game.__new__(GM.Game)
    g.world = _TdW(los); g.active = list(npcs); g.players = []
    g.floats = []; g.noises = []; g.crimes = []
    g.float_text = lambda x, y, t, *a, **k: g.floats.append(t)
    g.sfx = lambda *a, **k: None
    g.noise = lambda x, y, r, src=None, quiet=False: \
        g.noises.append((r, quiet))
    g.crime = lambda v: g.crimes.append((v, v.sleep, v.stun))
    return g
# Matrix: hinten+geduckt geht, vorne/stehend/fern/Wand/Kampf nicht.
_n = _TdN(); _g = _td_game([_n]); _p = _TdP(); _g.players = [_p]
assert _g.takedown_plan(_p, _n) == (0.8, 25.0, False)
assert _g.takedown_target(_p)[0] is _n
_n.ang = 3.14159; assert _g.takedown_plan(_p, _n) is None   # Blick zu uns
_n.ang = 0.0; _p.sneaking = False
assert _g.takedown_plan(_p, _n) is None                     # stehend
_p.cloak = 3.0; assert _g.takedown_plan(_p, _n) is not None  # getarnt
_p.cloak = 0.0; _p.sneaking = True; _n.x = 200.0
assert _g.takedown_plan(_p, _n) is None; _n.x = 40.0
assert _td_game([_n], los=False).takedown_plan(_p, _n) is None
_n.state = 'combat'; assert _g.takedown_plan(_p, _n) is None
_n.state = 'calm'; _n.suspicion = 0.9
assert _g.takedown_plan(_p, _n) is None; _n.suspicion = 0.0
_n.boss = True; assert _g.takedown_plan(_p, _n) is None; _n.boss = False
_n.psycho = True; assert _g.takedown_plan(_p, _n) is None; _n.psycho = False
_n.faction = 'ally'; assert _g.takedown_plan(_p, _n) is None
_n.faction = 'gang'
# Schwer/Elite/Roboter: laengerer Kanal, kuerzere Wirkung.
_h = _TdN('heavy'); _g.active = [_h]
assert _g.takedown_plan(_p, _h) == (0.8 * 1.5, 25.0 * 0.7, False)
_h.affixes = ['panzer']
_hp = _g.takedown_plan(_p, _h)
assert abs(_hp[0] - 0.8 * 1.5 * 1.6) < 1e-9
assert abs(_hp[1] - 25.0 * 0.7 * 0.6) < 1e-9
_r = _TdN('elfbot', 'corp', 'robot'); _g.active = [_r]
assert _g.takedown_plan(_p, _r) == (0.8 * 1.25, 14.0, True)
# Kanal echt: 0,8 s, kein Schaden, schlaeft 25 s, Laerm 110, Weg leise.
_n = _TdN(); _g = _td_game([_n]); _p = _TdP(cloak=3.0)
_p.sneaking = False; _g.players = [_p]
assert _g.start_takedown(_p) and _p.cloak == 0.0 and not _p.ambush
assert ('Niederschlag', 1, 0.0) in GM.status_chips(_p)
_g.update_takedowns(0.4)
assert _p.takedown and _n.sleep == 0.0 and _n.suspicion > 0.0
_g.update_takedowns(0.4)
assert _p.takedown is None and _n.sleep == 25.0 and _n.hp == 80.0
assert not _n.dead and _g.noises == [(D.BAL['takedown_noise'], False)]
assert _n._mission_damage == {'leise': 80.0}
assert _n.suspicion == 0.85 and _n.suspicion_pos == (_p.x, _p.y)
assert _g.crimes == []                       # Gang: kein Verbrechen
# Zivil/Polizei: crime erst nach Schlaf (Opfer kein Selbst-Zeuge).
_n = _TdN('civilian', 'civil'); _g = _td_game([_n]); _p = _TdP()
_g.players = [_p]; assert _g.start_takedown(_p)
_g.update_takedowns(0.8)
assert _g.crimes == [(_n, 25.0, 0.0)], _g.crimes
# Roboter: EMP-Griff stunnt, schlaeft nicht.
_r = _TdN('elfbot', 'corp', 'robot'); _g = _td_game([_r]); _p = _TdP()
_g.players = [_p]; assert _g.start_takedown(_p)
_g.update_takedowns(1.0)
assert _r.stun == 14.0 and _r.sleep == 0.0 and _r.hp == 80.0
# Abbruch: Ziel dreht sich zu uns -> entdeckt, Alarm, kein Schlaf.
_n = _TdN(); _g = _td_game([_n]); _p = _TdP(); _g.players = [_p]
assert _g.start_takedown(_p); _g.update_takedowns(0.2)
_n.ang = 3.14159; _g.update_takedowns(0.1)
assert _p.takedown is None and _n.sleep == 0.0
assert _n.alerted and _n.state == 'search' and _n.suspicion == 1.0
assert 'ENTDECKT!' in _g.floats
# Abbruch: Bruder-Schaden entdeckt ebenfalls.
_n = _TdN(); _g = _td_game([_n]); _p = _TdP(); _g.players = [_p]
assert _g.start_takedown(_p); _p.hp = 90.0; _g.update_takedowns(0.1)
assert _p.takedown is None and _n.alerted and _n.sleep == 0.0
# Halb gedreht: nur halbes Tempo statt Abbruch oder Volltempo.
_n = _TdN(); _g = _td_game([_n]); _p = _TdP(); _g.players = [_p]
assert _g.start_takedown(_p); _n.ang = 1.5708  # seitlich
_g.update_takedowns(0.4)
assert _p.takedown and abs(_p.takedown[1] - 0.2) < 1e-9
# Hinweis-Cache fuer die Zeichnung.
_n = _TdN(); _g = _td_game([_n]); _p = _TdP(); _g.players = [_p]
_g.update_takedowns(0.016)
assert _p.takedown_hint[0] is _n and _p.takedown_hint[1] == 0.8
# Verdrahtung: Trigger, Kanal-Update, Chip/Hinweis-Zeichnung.
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
_usrc = open('ui.py', encoding='utf-8').read()
assert 'g.takedown_target(self)' in _asrc
assert 'self.update_takedowns(dt)' in _gsrc
assert "'Niederschlag'" in _gsrc and "'Niederschlag'" in _usrc
assert 'takedown_label(_td_hint[1]' in _gsrc

# Tueren ehrlich: stehend hoerbar, Dash knallt, geduckt kein
# Auto-Oeffnen sondern E leise, offene Bruder-Tuer als Spur,
# leise schliessen loescht sie, NPC-Tuer keine Spur.
assert any('Türen ehrlich' in t and '170 px' in t for t in D.TIPS)
class _DoorW:
    def __init__(self, tile=None):
        self.tiles = {(1, 0): GM.C.T_DOOR if tile is None else tile}
        self.door_timer = {}; self.door_orig = {}
    def tile(self, x, y): return self.tiles.get((x, y), 0)
    def set_tile(self, x, y, t): self.tiles[(x, y)] = t
    def los(self, *a): return True
    def open_door(self, tx, ty, unlock=False, hold=1.6):
        if self.tile(tx, ty) == GM.C.T_DOOR:
            self.tiles[(tx, ty)] = GM.C.T_DOOR_OPEN
            self.door_timer[(tx, ty)] = hold
            return True
        return False
    def close_door(self, tx, ty):
        if self.tile(tx, ty) != GM.C.T_DOOR_OPEN:
            return False
        self.tiles[(tx, ty)] = GM.C.T_DOOR
        self.door_timer.pop((tx, ty), None)
        return True
class _DoorP(_LockP):
    is_player = True; faction = 'player'; dodge_t = 0.0
    def __init__(self, *a, **k):
        super().__init__(*a, **k); self.x = 40.0  # nah genug (T*0.9)
def _door_game(tile=None):
    g = _lock_game(); g.world = _DoorW(tile)
    g.door_traces = {}; g._door_trace_t = 0.0
    g.floats = []; g.toasts = []
    g.float_text = lambda x, y, t, *a, **k: g.floats.append(t)
    g.toast = lambda t, *a, **k: g.toasts.append(t)
    g.light_exposure = lambda x, y: 0.5
    return g
# Stehend: oeffnet, Laerm 170 quiet, Spur, Hold 5 s. Nochmal: still.
_g, _dp = _door_game(), _DoorP()
_g.open_doors_near(_dp)
assert _g.world.tiles[(1, 0)] == GM.C.T_DOOR_OPEN
assert _g.noises == [(D.BAL['door_open_noise'], True)], _g.noises
assert (1, 0) in _g.door_traces
assert _g.world.door_timer[(1, 0)] == D.BAL['door_open_hold']
_g.open_doors_near(_dp); assert len(_g.noises) == 1
# Dash: Knall, Suche statt nur Kopfdrehen.
_g, _dp = _door_game(), _DoorP(); _dp.dodge_t = 0.2
_g.open_doors_near(_dp)
assert _g.noises == [(D.BAL['door_slam_noise'], False)], _g.noises
# Geduckt: kein Auto-Oeffnen, E-Kanal oeffnet leise (60 px).
_g, _dp = _door_game(), _DoorP(sneak=True)
_g.open_doors_near(_dp)
assert _g.world.tiles[(1, 0)] == GM.C.T_DOOR and _g.noises == []
_g.interact(_dp, _HoldInp(False, False), 0.1)
assert _dp.prompt[0] == 'Tür leise öffnen'
assert '60 px' in _dp.prompt[4], _dp.prompt
_g.interact(_dp, _HoldInp(True, True), 0.3)
_g.interact(_dp, _HoldInp(True, False), 0.3)
assert _g.world.tiles[(1, 0)] == GM.C.T_DOOR_OPEN
assert _g.noises == [(D.BAL['door_sneak_noise'], True)], _g.noises
assert (1, 0) in _g.door_traces
# Geduckt E an offener Tuer: leise zu, Spur weg, kein Knall-Laerm.
_g.interact(_dp, _HoldInp(True, True), 0.25)
assert _dp.prompt[0] == 'Tür leise schließen'
_g.interact(_dp, _HoldInp(True, False), 0.25)
assert _g.world.tiles[(1, 0)] == GM.C.T_DOOR
assert _g.door_traces == {} and len(_g.noises) == 1
# NPC oeffnet: Laerm fuer andere, aber keine Bruder-Spur.
_g = _door_game(); _npc = _TdN(); _npc.x, _npc.y = 40.0, 24.0
_npc.is_player = False
_g.open_doors_near(_npc)
assert _g.noises == [(D.BAL['door_npc_noise'], True)]
assert _g.door_traces == {}
# Spur: Patrouille sieht offene Tuer, Verdacht, dann Suche am Ort.
class _DoorN(_TdN):
    is_player = False
    def perceive(self, x, y, sight, close=None):
        import math as _m
        d = _m.hypot(x - self.x, y - self.y)
        if d > sight:
            return None
        ang = abs(GM.ang_diff(_m.atan2(y - self.y, x - self.x), self.ang))
        return (d, ang) if d <= 95 or ang <= 1.31 else None
_g, _dp = _door_game(), _DoorP(); _g.open_doors_near(_dp)
_n = _DoorN(); _n.x, _n.y, _n.ang = 200.0, 24.0, 3.14159
_g.active = [_n]
_g.check_door_traces(0.25)
assert _n.suspicion > 0 and _n.state == 'calm'
for _ in range(4):
    _g.check_door_traces(0.25)
assert _n.state == 'search' and _n.goal == (72.0, 24.0)
assert _n.search_t == D.BAL['door_search_s']
assert 'TÜR OFFEN!' in _g.floats
# Gegenfaelle: Ruecken, Schlaf, Zivilist, geschlossene Tuer.
for _setup in ('ruecken', 'schlaf', 'zivil', 'zu'):
    _g, _dp = _door_game(), _DoorP(); _g.open_doors_near(_dp)
    _n = _DoorN(); _n.x, _n.y, _n.ang = 200.0, 24.0, 3.14159
    if _setup == 'ruecken':
        _n.ang = 0.0
    elif _setup == 'schlaf':
        _n.sleep = 5.0
    elif _setup == 'zivil':
        _n.faction = 'civil'
    elif _setup == 'zu':
        _g.world.tiles[(1, 0)] = GM.C.T_DOOR
    _g.active = [_n]
    for _ in range(6):
        _g.check_door_traces(0.25)
    assert _n.state == 'calm' and _n.suspicion == 0.0, _setup
# Welt: Hold wird von Naehe nicht verkuerzt, Zufallen wird
# gemeldet, close_door stellt verriegelten Ursprung wieder her.
import world as _W
_w = _W.World.__new__(_W.World)
_w.w = _w.h = 4
_w.tiles = [[0] * 4 for _ in range(4)]
_w.tiles[1][1] = GM.C.T_DOOR_OPEN
_w.door_timer = {(1, 1): 5.0}; _w.door_orig = {(1, 1): GM.C.T_DOOR}
_w._nav_invalidate = lambda *a: None
_w._draw_floor_tile = lambda *a: None
_w._build_strip = lambda *a: None
_w.mini_dirty = True; _w.hp = [[0] * 4 for _ in range(4)]
assert _w.update_doors(0.1, [(72.0, 72.0)]) == []
assert _w.door_timer[(1, 1)] == 5.0
assert _w.update_doors(5.1, []) == [(1, 1)]
assert _w.tiles[1][1] == GM.C.T_DOOR
_w.tiles[1][1] = GM.C.T_DOOR_OPEN
_w.door_orig[(1, 1)] = GM.C.T_DOOR_LOCKED
assert _w.close_door(1, 1) and _w.tiles[1][1] == GM.C.T_DOOR_LOCKED
assert not _w.close_door(1, 1)
# Verdrahtung: Spur-Check, Zufall-Knall, geduckt kein Auto-Oeffnen.
_gsrc = open('game.py', encoding='utf-8').read()
assert 'self.check_door_traces(dt)' in _gsrc
assert "D.BAL['door_close_noise']" in _gsrc
assert "'door_open'" in _gsrc and "'door_close'" in _gsrc

# Fenster ehrlich: Bank versteckt geduckt, Glas verlangsamt,
# E geduckt durchsteigen, offen zurueck, stehend schliessen,
# versperrt ehrlich, offen/zerbrochen Spur, Scherben knirschen.
assert any('Fenster ehrlich' in t and '70 px' in t for t in D.TIPS)
class _WinW:
    def __init__(self, landing=None):
        self.tiles = {(1, 0): GM.C.T_WINDOW}
        if landing is not None:
            self.tiles[(2, 0)] = landing
    def tile(self, x, y): return self.tiles.get((x, y), GM.C.T_STREET)
    def set_tile(self, x, y, t): self.tiles[(x, y)] = t
    def los(self, *a): return True
    def blocked(self, x, y): return self.tile(x, y) in GM.C.SOLID_TILES
    def segment_tile_hits(self, x0, y0, x1, y1, tiles=()):
        # Fenster (1,0) liegt zwischen x 48..96, y 0..48.
        if GM.C.T_WINDOW in tiles and self.tile(1, 0) == GM.C.T_WINDOW \
                and min(x0, x1) < 96 and max(x0, x1) > 48 \
                and 0 <= y0 < 48 and 0 <= y1 < 48:
            return [(0.5, 1, 0, GM.C.T_WINDOW, -1, 0)]
        return []
def _win_game(landing=None):
    g = _lock_game(); g.world = _WinW(landing)
    g.open_windows = set(); g.broken_windows = set()
    g.window_traces = {}; g._window_trace_t = 0.0
    g.floats = []; g.toasts = []
    g.float_text = lambda x, y, t, *a, **k: g.floats.append(t)
    g.toast = lambda t, *a, **k: g.toasts.append(t)
    g.light_exposure = lambda x, y: 0.5
    return g
# Bank: geduckt dicht dahinter unsichtbar, stehend/fern/ohne
# Glas dazwischen nicht; Glas-Faktor nur mit Fenster im Weg.
_g, _wp = _win_game(), _LockP(sneak=True)
assert _g.window_sill_hidden(200.0, 24.0, _wp)
_wp.sneaking = False
assert not _g.window_sill_hidden(200.0, 24.0, _wp)
_wp.sneaking = True; _wp.x = -80.0     # fern von der Bank
assert not _g.window_sill_hidden(200.0, 24.0, _wp)
_wp.x = 24.0
assert not _g.window_sill_hidden(10.0, 24.0, _wp)   # gleiche Seite
assert _g.window_glass_mult(200.0, 24.0, 24.0, 24.0) == \
    D.BAL['window_glass_detect_mult']
assert _g.window_glass_mult(10.0, 24.0, 24.0, 24.0) == 1.0
# Kanal: 2,8 s geduckt, dann drueben, Fenster offen + Spur,
# Laerm 70 quiet, Tarnung bricht. Abbrechen oeffnet nichts.
_g, _wp = _win_game(), _LockP(sneak=True); _g.players = [_wp]
_g.interact(_wp, _HoldInp(False, False), 0.1)
assert _wp.prompt[0].startswith('Fenster leise öffnen')
assert '70 px' in _wp.prompt[4], _wp.prompt
_g.interact(_wp, _HoldInp(True, True), 1.0)
assert _wp.cloak == 0.0
_g.interact(_wp, _HoldInp(False, False), 0.1)
assert _g.world.tiles[(1, 0)] == GM.C.T_WINDOW and _wp.x == 24.0
for _ in range(23): _g.interact(_wp, _HoldInp(True, False), 0.125)
assert (_wp.x, _wp.y) == (120.0, 24.0), (_wp.x, _wp.y)
assert _g.world.tiles[(1, 0)] == GM.C.T_RUBBLE
assert (1, 0) in _g.open_windows and (1, 0) in _g.window_traces
assert _g.window_traces[(1, 0)]['kind'] == 'open'
assert _g.noises == [(D.BAL['window_open_noise'], True)], _g.noises
# Offen geduckt zurueck in 1,4 s, Fenster bleibt offen/Spur.
for _ in range(12): _g.interact(_wp, _HoldInp(True, False), 0.125)
assert (_wp.x, _wp.y) == (24.0, 24.0)
assert (1, 0) in _g.open_windows and (1, 0) in _g.window_traces
# Stehend E schliesst: Glas wieder da, Spur weg.
_wp.sneaking = False
_g.interact(_wp, _HoldInp(True, True), 0.1)
assert _wp.prompt[0] == 'Fenster schließen'
for _ in range(10): _g.interact(_wp, _HoldInp(True, False), 0.125)
assert _g.world.tiles[(1, 0)] == GM.C.T_WINDOW
assert _g.open_windows == set() and _g.window_traces == {}
# Versperrte andere Seite: Prompt sagt es, E tut nichts.
_g, _wp = _win_game(GM.C.T_WALL), _LockP(sneak=True)
_g.players = [_wp]
_g.interact(_wp, _HoldInp(False, True), 0.1)
assert _wp.prompt[0] == 'Fenster versperrt'
assert 'versperrt' in _wp.prompt[4]
assert _g.world.tiles[(1, 0)] == GM.C.T_WINDOW and _wp.x == 24.0
# Spur offen und zerbrochen: Patrouille sucht am Fenster;
# Ruecken/Schlaf/Zivilist/geschlossen loesen nichts aus.
for _kind in ('open', 'broken'):
    _g, _wp = _win_game(), _LockP(sneak=True); _g.players = [_wp]
    if _kind == 'open':
        for _ in range(23):
            _g.interact(_wp, _HoldInp(True, False), 0.125)
    else:
        _g.world.tiles[(1, 0)] = GM.C.T_RUBBLE
        _g.broken_windows.add((1, 0)); _g._window_trace(1, 0, 'broken')
    _n = _DoorN(); _n.x, _n.y, _n.ang = 220.0, 24.0, 3.14159
    _g.active = [_n]
    _g.check_window_traces(0.25)
    assert _n.suspicion > 0 and _n.state == 'calm', _kind
    for _ in range(6): _g.check_window_traces(0.25)
    assert _n.state == 'search' and _n.goal == (72.0, 24.0), _kind
    assert _n.search_t == D.BAL['window_search_s']
for _setup in ('ruecken', 'schlaf', 'zivil', 'zu'):
    _g, _wp = _win_game(), _LockP(sneak=True); _g.players = [_wp]
    for _ in range(23): _g.interact(_wp, _HoldInp(True, False), 0.125)
    _n = _DoorN(); _n.x, _n.y, _n.ang = 220.0, 24.0, 3.14159
    if _setup == 'ruecken': _n.ang = 0.0
    elif _setup == 'schlaf': _n.sleep = 5.0
    elif _setup == 'zivil': _n.faction = 'civil'
    elif _setup == 'zu':
        _g.open_windows.discard((1, 0))
    _g.active = [_n]
    for _ in range(8): _g.check_window_traces(0.25)
    assert _n.state == 'calm' and _n.suspicion == 0.0, _setup
# Scherben: Bewegung knirscht, Stillstand nicht, geduckt halb.
_g, _wp = _win_game(), _LockP(); _g.players = [_wp]
_g.broken_windows.add((0, 0)); _wp.x = _wp.y = 24.0
_g.update_shards(0.1); assert _g.noises == []      # erster Stand
_wp.x = 30.0; _g.update_shards(0.1)
assert _g.noises == [(D.BAL['window_shard_noise'], True)], _g.noises
_g.update_shards(0.1); assert len(_g.noises) == 1  # still
_wp.sneaking = True; _wp.x = 36.0; _g.update_shards(0.8)
assert _g.noises[-1] == (D.BAL['window_shard_noise']
                         * D.BAL['window_shard_sneak_mult'], True)
# Verdrahtung: Spur/Scherben im Update, Bank in Wahrnehmung,
# Kamera und Geschuetz, Glas-Faktor in Kamera-Restzeit.
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
assert 'self.check_window_traces(dt)' in _gsrc
assert 'self.update_shards(dt)' in _gsrc
assert 'window_sill_hidden(self.x, self.y, p)' in _asrc
assert _gsrc.count('window_sill_hidden(p.x, p.y, q)') == 2
assert "getattr(p, '_glass_mult', 1.0)" in _gsrc
assert "D.BAL['window_break_noise']" in _gsrc

# Verstecke ehrlich: Zeugen entscheiden, Entdeckung, Herausziehen,
# besetzt, Kamera/Geschuetz, Feuer/Zerstoerung/Bodenlage.
assert any('Verstecke ehrlich' in t and 'sieht' in t for t in D.TIPS)
class _HideP:
    def __init__(self, sneak=True):
        self.x, self.y, self.r = 240.0, 300.0, 14.0
        self.vx = self.vy = 0.0; self.moving = False
        self.sneaking, self.cloak, self.ambush = sneak, 0.0, False
        self.downed = self.dead = False; self.drag = None
        self.hideout = None; self.hide_exit = None
        self.invuln = self.stun = self.burn = 0.0
        self.hold_t = 0.0; self.hold_target = None
        self.hold_active = False; self.prompt = None
        self.takedown = None; self.is_player = True
    def break_cloak(self): self.cloak = 0.0; self.ambush = False
class _HideN:
    def __init__(self, x=240.0, y=430.0, ang=-1.5708):
        self.x, self.y, self.ang, self.r = x, y, ang, 14.0
        self.kind, self.faction = 'thug', 'gang'
        self.dead = self.boss = self.psycho = False
        self.is_player = False; self.sight = 430.0
        self.state = 'calm'; self.alerted = self.provoked = False
        self.suspicion = 0.0; self.suspicion_pos = None
        self.sleep = self.stun = self.freeze = 0.0
        self.target = None; self.goal = None; self.search_t = 0.0
        self.path = [(1, 1)]; self.boss_outcome = None
        self.flee_t = 0.0
    def perceive(self, x, y, sight):
        import math as _m
        d = _m.hypot(x - self.x, y - self.y)
        if d > sight:
            return None
        want = _m.atan2(y - self.y, x - self.x)
        diff = abs((want - self.ang + _m.pi) % (2 * _m.pi) - _m.pi)
        return d if diff < 1.15 or d < 34 else None
    def hostile_to_players(self, g):
        return bool(self.alerted or self.provoked
                    or self.state == 'combat')
    def alert(self, g, pos=None, spread=True):
        self.alerted = True; self.state = 'search'; self.goal = pos
class _HideW:
    def __init__(self, los=True, restricted=False):
        self._los, self._restricted = los, restricted
    def los(self, *a): return self._los
    def box_free(self, *a): return True
    def restricted_px(self, x, y): return self._restricted
    def tile(self, x, y): return 0
def _hide_game(npcs=(), los=True, restricted=False):
    g = GM.Game.__new__(GM.Game)
    prop = GM.Prop({'kind': 'dumpster', 'x': 5, 'y': 5})
    g.world = _HideW(los, restricted)
    g.props = [prop]; g.active = list(npcs)
    g.players = []; g.pickups = []; g.bodies = []
    g.wanted = g.alarm = 0.0; g.floor = 1; g.credits = 0
    g.other = lambda p: None
    g.noises = []; g.floats = []; g.toasts = []; g.alarms = []
    g.noise = lambda x, y, r, src=None, quiet=False: \
        g.noises.append((r, quiet))
    g.sfx = lambda *a, **k: None
    g.float_text = lambda x, y, t, *a, **k: g.floats.append(t)
    g.toast = lambda t, *a, **k: g.toasts.append(t)
    g.alarm_on = lambda x, y, msg='': g.alarms.append(msg)
    g.events = type('E', (), {'known': [],
        'set_known': lambda self, pos, t: self.known.append(pos),
        'prop_label': lambda self, pr, p: None,
        'npc_label': lambda self, n, p, lab: lab})()
    g.window_sill_hidden = lambda *a: False
    return g, prop
# Ungesehen geduckt rein: leiser Deckel, drinnen unsichtbar, raus.
_g, _prop = _hide_game(); _p = _HideP(); _g.players = [_p]
assert _g.prop_action(_prop, _p) == (
    'In Müllcontainer verstecken', D.BAL['hide_enter_hold'],
    'hide_enter')
_d = GM.interact_desc(_g, _p, 'hide_enter', _prop,
                      'In Müllcontainer verstecken',
                      D.BAL['hide_enter_hold'])
assert '1,1 s' in _d and '49 px' in _d and 'niemand sieht' in _d, _d
for _ in range(9):
    _g.interact(_p, _HoldInp(True, False), 0.125)
assert _p.hideout is _prop and _prop.hide_occupant is _p
assert _prop.hide_known_t == 0.0 and not _prop.hide_known_by
assert _g.noises == [(D.BAL['hide_enter_noise']
                      * D.BAL['hide_sneak_noise_mult'], True)], _g.noises
assert (_p.x, _p.y) == (_prop.x, _prop.y) and not _p.sneaking
_g.interact(_p, _HoldInp(False, False), 0.1)
assert _p.prompt[0] == 'Aus Müllcontainer steigen'
assert 'ungesehen' in _p.prompt[4], _p.prompt
for _ in range(7):
    _g.interact(_p, _HoldInp(True, False), 0.125)
assert _p.hideout is None and _prop.hide_occupant is None
assert (_p.x, _p.y) == (240.0, 300.0)   # ehrlicher Einstiegsort
assert _g.noises[-1] == (D.BAL['hide_exit_noise'], True)
# Besetzt ist besetzt, auch fuer den zweiten Bruder.
_g, _prop = _hide_game(); _p, _q = _HideP(), _HideP()
_g.players = [_p, _q]; _g.other = lambda p: _q if p is _p else _p
assert _g.enter_hideout(_p, _prop)
assert not _g.enter_hideout(_q, _prop)
assert _g.prop_action(_prop, _q)[2] == 'hide_occupied'
_g.interact(_q, _HoldInp(False, True), 0.1)
assert _q.prompt[0] == 'Müllcontainer besetzt', _q.prompt
# Gesehen: Prompt warnt, Zeuge sucht, oeffnet und zieht heraus.
_n = _HideN(); _n.alerted = True; _n.state = 'search'
_g, _prop = _hide_game([_n]); _p = _HideP(); _g.players = [_p]
_d = GM.interact_desc(_g, _p, 'hide_enter', _prop,
                      'In Müllcontainer verstecken',
                      D.BAL['hide_enter_hold'])
assert 'ACHTUNG' in _d and 'bekannt' in _d, _d
assert _g.enter_hideout(_p, _prop)
assert _prop.hide_known_by == [_n]
assert _n.state == 'search' and _n.goal == (_prop.x, _prop.y)
_g.update_hideouts(0.25)
assert _p.hideout is _prop and _prop.hide_open_t == 0.0
_n.x, _n.y, _n.ang = _prop.x + 80.0, _prop.y, 3.14159
for _ in range(7):
    _g.update_hideouts(0.25)
assert _p.hideout is None and _prop.hide_occupant is None, (
    _prop.hide_open_t, _prop.hide_known_t, _prop.hide_known_by,
    _prop.hide_opener, _n.x, _n.y, _prop.edge_dist(_n.x, _n.y),
    _g._hide_actionable(_n, _p), _g.floats)
assert _p.stun == D.BAL['hide_eject_stun']
assert _n.target is _p and _n.state == 'combat'
assert 'Herausgezogen!' in _g.floats
# Ruecken, Schlaf, Wand und ferne Tarnung sehen nichts.
for _setup in ('ruecken', 'schlaf', 'wand', 'tarnung'):
    _n = _HideN(); _n.alerted = True
    if _setup == 'ruecken': _n.ang = 1.5708
    elif _setup == 'schlaf': _n.sleep = 5.0
    _g, _prop = _hide_game([_n], los=(_setup != 'wand'))
    _p = _HideP(); _g.players = [_p]
    if _setup == 'tarnung': _p.cloak = 5.0
    assert _g.hideout_witnesses(_p, _prop) == [], _setup
    assert _g.enter_hideout(_p, _prop)
    assert not _prop.hide_known_by and _prop.hide_known_t == 0.0
# Entdeckung: Sucher nah findet, ruhige Patrouille fern nicht,
# ganz nah nur langsam.
_g, _prop = _hide_game(); _p = _HideP(); _g.players = [_p]
assert _g.enter_hideout(_p, _prop)
_n = _HideN(_prop.x + 126.0, _prop.y, 3.14159); _g.active = [_n]
_g.update_hideouts(1.0)
assert _prop.hide_discover == 0.0 and not _prop.hide_known_by
_n.x = _prop.x + 76.0
_g.update_hideouts(1.0)
assert 0.05 < _prop.hide_discover < 0.25, _prop.hide_discover
_n.alerted = True; _n.state = 'search'
for _ in range(12):
    _g.update_hideouts(0.25)
    if _prop.hide_known_by:
        break
assert _prop.hide_known_by == [_n] and _n.suspicion >= 0.99
# Kamera in Sperrzone meldet + Alarm, Geschuetz bei Alarm meldet.
_cam = GM.Prop({'kind': 'camera', 'x': 5, 'y': 3})
_cam.detect = 0.2
_g, _prop = _hide_game(restricted=True); _p = _HideP()
_g.players = [_p]; _g.props.append(_cam)
assert _cam in _g.hideout_witnesses(_p, _prop)
assert _g.enter_hideout(_p, _prop)
assert _prop.hide_reported and _g.alarms and _g.events.known
_tur = GM.Prop({'kind': 'turret', 'x': 5, 'y': 3})
_g, _prop = _hide_game(); _p = _HideP(); _g.players = [_p]
_g.alarm = 5.0; _g.props.append(_tur)
assert _tur in _g.hideout_witnesses(_p, _prop)
# Feuer, zerstoertes Versteck und Bodenlage werfen heraus.
for _setup in ('feuer', 'zerstoert', 'boden'):
    _g, _prop = _hide_game(); _p = _HideP(); _g.players = [_p]
    assert _g.enter_hideout(_p, _prop)
    if _setup == 'feuer': _p.burn = 1.0
    elif _setup == 'zerstoert': _prop.dead = True
    else: _p.downed = True
    _g.update_hideouts(0.1)
    assert _p.hideout is None and _prop.hide_occupant is None, _setup
    assert _p.stun == D.BAL['hide_eject_stun'], _setup
# Verdrahtung: Update, Wahrnehmung, Kamera/Geschuetz, Kugeln,
# Nahkampf-Ziele, Pickups/Aufzug und Spieler-Gate.
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
assert 'self.update_hideouts(dt)' in _gsrc
assert "getattr(p, 'hideout', None)" in _asrc
assert _gsrc.count("getattr(q, 'hideout', None)") >= 2
assert "getattr(a, 'hideout', None)" in _gsrc
assert "not getattr(p, 'hideout', None)" in _gsrc
assert 'Verstecke ehrlich' in _asrc

# Fesseln ehrlich: geduckt E fesselt, stehend zieht, wach ruft,
# eigene Fraktion loest erst Fesseln, Ablauf macht frei.
assert any('Fesseln ehrlich' in t and '55 s' in t for t in D.TIPS)
def _bind_npc(x=240.0, y=340.0, **kw):
    n = _HideN(x, y)
    n.body = 'flesh'; n.affixes = []; n.st = {'flee': False}
    n.bound_t = n.bound_max = n.bound_shout_t = 0.0
    n.hitstun = 0.0; n.bark = None; n.say = lambda *a, **k: None
    n.down_seen = 0.0; n.down_found = False
    n.down_wake_t = 0.0; n.down_reported = False
    for k, v in kw.items():
        setattr(n, k, v)
    return n
def _bind_game(npcs=(), los=True):
    g, _prop = _hide_game(list(npcs), los=los)
    g.light_exposure = lambda x, y: 0.5
    g.crimes = []
    g.crime = lambda v: g.crimes.append(v)
    g.time = 0.0
    return g
# Plan-Matrix: nur schlafend/betaeubt, immun bleibt immun.
_p = _HideP(); _n = _bind_npc(sleep=25.0)
_g = _bind_game([_n]); _g.players = [_p]
assert _g.bind_plan(_p, _n) == (
    D.BAL['bind_hold'], D.BAL['bind_s'], False)
_n.sleep = 0.0
assert _g.bind_plan(_p, _n) is None          # wach: kein Fesseln
_n.stun = 10.0
assert _g.bind_plan(_p, _n) is not None      # betaeubt geht
_n.freeze = 5.0
assert _g.bind_plan(_p, _n) is None          # eingefroren nicht
_n.freeze = 0.0
for _kw in ({'boss': True}, {'psycho': True},
            {'faction': 'ally'}, {'kind': 'hostage'},
            {'bound_t': 10.0}):
    _m = _bind_npc(stun=10.0, **_kw)
    assert _g.bind_plan(_p, _m) is None, _kw
_r = _bind_npc(stun=10.0, body='robot', kind='bot')
assert _g.bind_plan(_p, _r)[1:] == (D.BAL['bind_robot_s'], True)
_h = _bind_npc(sleep=10.0, kind='heavy')
assert _g.bind_plan(_p, _h)[0] > D.BAL['bind_hold']
assert _g.bind_plan(_p, _h)[1] < D.BAL['bind_s']
_e = _bind_npc(sleep=10.0, affixes=['panzer'])
assert _g.bind_plan(_p, _e)[1] == (
    D.BAL['bind_s'] * D.BAL['bind_elite_s_mult'])
_far = _bind_npc(240.0, 520.0, sleep=10.0)
assert _g.bind_plan(_p, _far) is None
_gw = _bind_game([_n], los=False); _gw.players = [_p]
assert _gw.bind_plan(_p, _n) is None         # Wand dazwischen
# Geduckt Kanal: Prompt ehrlich, Rascheln, Tarnung bricht.
_n = _bind_npc(sleep=25.0); _p = _HideP(); _p.cloak = 5.0
_g = _bind_game([_n]); _g.players = [_p]
_g.interact(_p, _HoldInp(False, False), 0.1)
assert _p.prompt[0] == 'Bewusstlosen fesseln', _p.prompt
assert '55 s' in _p.prompt[4] and 'Rascheln' in _p.prompt[4], \
    _p.prompt
assert 'ruft' in _p.prompt[4] and '2,2 s' in _p.prompt[4]
for _ in range(23):
    _g.interact(_p, _HoldInp(True, False), 0.1)
assert _n.bound_t == D.BAL['bind_s'] and _p.cloak == 0.0
assert _g.noises and all(
    r == D.BAL['bind_noise'] and q for r, q in _g.noises), _g.noises
assert 'GEFESSELT 55s' in GM.status_label(_n)
assert not _g.crimes                          # Gang: kein Verbrechen
# Stehend bleibt Ziehen, mit Hinweis auf geducktes Fesseln.
_n = _bind_npc(sleep=25.0); _p = _HideP(sneak=False)
_g = _bind_game([_n]); _g.players = [_p]
_g.interact(_p, _HoldInp(False, False), 0.1)
assert _p.prompt[0] == 'Bewusstlosen ziehen', _p.prompt
assert 'geduckt E fesselt' in _p.prompt[4], _p.prompt
# Eingefroren geduckt: ehrlicher Blocker statt stillem Ziehen.
_n = _bind_npc(freeze=10.0); _p = _HideP()
_g = _bind_game([_n]); _g.players = [_p]
_g.interact(_p, _HoldInp(False, True), 0.1)
assert _p.prompt[0] == 'Eingefroren - nicht fesselbar', _p.prompt
assert 'Auftauen' in _p.prompt[4] and _n.bound_t == 0.0
# Zivilist fesseln meldet wie ein Angriff, Gang nicht.
_n = _bind_npc(sleep=10.0, faction='civil', kind='civilian')
_p = _HideP(); _g = _bind_game([_n]); _g.players = [_p]
assert _g.apply_bind(_p, _n) and _g.crimes == [_n]
# Strampeln schlafend leise, Rufen wach laut mit Suche.
_n = _bind_npc(sleep=20.0, bound_t=40.0, bound_shout_t=0.0)
_g = _bind_game([_n]); _g.players = [_HideP()]
_g.update_bound(0.1)
assert _g.noises == [(D.BAL['bind_struggle_noise'], True)]
assert _n.bark[0] == '*strampelt*'
_n.sleep = 0.0; _n.bound_shout_t = 0.0; _g.noises = []
_g.update_bound(0.1)
assert _g.noises == [(D.BAL['bind_shout_noise'], False)]
assert 'HILFE' in _n.bark[0] and 'HILFE!' in _g.floats
# Ablauf: Gang sucht mit Verdacht, Zivilist flieht.
_n = _bind_npc(bound_t=0.1)
_g = _bind_game([_n]); _g.players = [_HideP()]
_g.update_bound(0.2)
assert _n.bound_t == 0.0 and _n.state == 'search'
assert _n.suspicion == D.BAL['bind_suspicion'] and _g.toasts
_c = _bind_npc(bound_t=0.1, faction='civil', kind='civilian')
_g = _bind_game([_c]); _g.players = [_HideP()]
_g.update_bound(0.2)
assert _c.state == 'flee' and _c.bound_t == 0.0
# Helfer loest erst Fesseln (2 s), dann erst Wachruetteln.
_v = _bind_npc(sleep=20.0, bound_t=40.0, down_found=True,
               down_seen=1.0)
_h = _bind_npc(240.0, 390.0, ang=-1.5708, state='search')
_h.goal = (_v.x, _v.y); _h.search_t = 9.0
_g = _bind_game([_v, _h]); _g.players = [_HideP()]
for _ in range(7):
    _g.check_downed(0.25)
assert _v.bound_t == 40.0 and _h.bark[0] == '*löst Fesseln*'
_g.check_downed(0.25)
assert _v.bound_t == 0.0 and _v.sleep == 20.0   # noch bewusstlos
for _ in range(5):
    _g.check_downed(0.25)
assert _v.sleep == 0.0 and _v.state == 'search'
# Wach Gefesselter wird entdeckt; gefesselter Helfer hilft nicht.
_v = _bind_npc(bound_t=40.0)
_h = _bind_npc(240.0, 520.0, ang=-1.5708)
_g = _bind_game([_v, _h]); _g.players = [_HideP()]
for _ in range(4):
    _g.check_downed(0.25)
assert _v.down_found and 'GEFESSELT ENTDECKT!' in _g.floats
_v = _bind_npc(sleep=20.0, bound_t=40.0, down_found=True,
               down_seen=1.0)
_h = _bind_npc(240.0, 390.0, ang=-1.5708, bound_t=30.0)
_g = _bind_game([_v, _h]); _g.players = [_HideP()]
for _ in range(10):
    _g.check_downed(0.25)
assert _v.bound_t == 40.0 and _v.sleep == 20.0
# Spieler loest geduckt (nach Verhoer); stehend zieht auch wach Gefesselte.
_n = _bind_npc(bound_t=40.0); _n.interrogated = True; _p = _HideP()
_g = _bind_game([_n]); _g.players = [_p]
_g.interact(_p, _HoldInp(False, False), 0.1)
assert _p.prompt[0] == 'Fesseln lösen', _p.prompt
for _ in range(15):
    _g.interact(_p, _HoldInp(True, False), 0.1)
assert _n.bound_t == 0.0 and _n.state == 'search'
_n = _bind_npc(bound_t=40.0); _p = _HideP(sneak=False)
_p.freeze = 0.0
_g = _bind_game([_n]); _g.players = [_p]
_g.world.move = lambda x, y, dx, dy, r, *a: (x, y, 0, 0)
_g.interact(_p, _HoldInp(False, True), 0.1)
assert _p.drag == ('npc', _n), _p.prompt
_g.update_drag(0.5)
assert _p.drag == ('npc', _n)                # wach, aber gebunden
_n.sleep = 10.0; _g.update_drag(1.0)
assert _n.sleep == 10.0                      # kein Extra-Aufwachen
# Actor-Gates echt: Wahrnehmung, Alarm, Treffer weckt zum Rufen.
_an = AC.NPC.__new__(AC.NPC)
_an.x = _an.y = 0.0; _an.ang = 0.0; _an.bound_t = 30.0
_an.bound_shout_t = 9.0; _an.sleep = 5.0; _an.suspicion = 0.0
_an.dead = False; _an.faction = 'gang'; _an.st = {'flee': False}
_an.alerted = False; _an.state = 'calm'; _an.target = None
_an.windup = 1.0; _an.psycho = False
assert _an.perceive(50.0, 0.0, 400.0) is None
_an.alert(None, (50.0, 0.0))
assert not _an.alerted and _an.state == 'calm'
_src = type('S', (), {'is_player': True, 'x': 10.0, 'y': 0.0})()
_an.on_hit(type('G', (), {'crime': lambda s, v: None})(), _src)
assert _an.sleep == 0.0 and _an.bound_shout_t == 0.0
assert _an.state == 'calm' and _an.target is None
# Verdrahtung: Update-Loop, Zeugen, Actor-Update-Gate.
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
_esrc = open('events.py', encoding='utf-8').read()
assert 'self.update_bound(dt)' in _gsrc
assert 'Fesseln ehrlich' in _asrc and 'Fesseln ehrlich' in _esrc
assert "getattr(self, 'bound_t', 0.0) > 0" in _asrc


# Koerper verstauen ehrlich: Ziehen + Versteck + Fesseln.
assert any('Körper verstauen ehrlich' in t and 'fesseln' in t
           for t in D.TIPS)
def _stash_victim(sleep=20.0, bound=0.0):
    v = _HideN(240.0, 320.0)
    v.sleep = sleep; v.bound_t = bound; v.bound_max = bound
    v.bound_shout_t = 0.0; v.stashed_in = None
    v.down_seen = 0.0; v.down_found = False; v.down_wake_t = 0.0
    v.down_reported = False; v.bark = None; v.hitstun = 0.0
    v.st = {'flee': False}; v.windup = 0.0
    return v
# Ungesehen Bewusstlosen verstauen: besetzt, keine Entdeckung,
# Bruder kann nicht rein, E holt wieder heraus.
_g, _prop = _hide_game(); _p = _HideP(sneak=False); _v = _stash_victim()
_g.players = [_p]; _g.active = [_v]; _p.drag = ('npc', _v)
_g.interact(_p, _HoldInp(False, False), 0.1)
assert _p.prompt[0] == 'Körper in Müllcontainer verstauen', _p.prompt
assert 'niemand sieht' in _p.prompt[4] and 'besetzt' in _p.prompt[4]
for _ in range(15):
    _g.interact(_p, _HoldInp(True, False), 0.125)
assert _prop.stash == ('npc', _v) and _v.stashed_in is _prop
assert _p.drag is None and _prop.stash_known_t == 0.0
assert (_v.x, _v.y) == (_prop.x, _prop.y)
assert not _g.enter_hideout(_p, _prop)      # besetzt ist besetzt
assert _g.prop_action(_prop, _p)[2] == 'stash_out'
# Helfer daneben entdeckt/weckt den Verstauten nicht.
_h = _stash_victim(sleep=0.0); _h.x, _h.y = _prop.x, _prop.y + 60
_h.ang = -1.5708; _g.active = [_v, _h]
for _ in range(8):
    _g.check_downed(0.25)
assert not _v.down_found and _v.sleep == 20.0
# Herausholen: liegt wieder offen am Versteck.
_p.x, _p.y = 240.0, 300.0
assert _g.unstash_body(_p, _prop)
assert _prop.stash is None and _v.stashed_in is None
assert (_v.x, _v.y) != (_prop.x, _prop.y)
# Leiche verstauen: raus aus bodies (keine Entdeckung), wieder rein.
_g, _prop = _hide_game(); _p = _HideP(sneak=False)
_body = {'x': 240.0, 'y': 320.0, 'kind': 'thug', 'faction': 'gang',
         'robot': False, 'found': False, 'reported': True}
_g.players = [_p]; _g.bodies = [_body]; _p.drag = ('body', _body)
assert _g.stash_body(_p, _prop)
assert _g.bodies == [] and _prop.stash[0] == 'body'
assert _g.unstash_body(_p, _prop) and _g.bodies == [_body]
# Gesehen verstauen: Zeuge kennt es, oeffnet, Gefesselter befreit.
_g, _prop = _hide_game(); _p = _HideP(sneak=False)
_v = _stash_victim(bound=30.0); _w = _stash_victim(sleep=0.0)
_w.alerted = True; _w.state = 'search'
_g.players = [_p]; _g.active = [_v, _w]; _p.drag = ('npc', _v)
assert _w in _g.hideout_witnesses(_p, _prop)
assert _g.stash_body(_p, _prop)
assert _prop.stash_known_by == [_w] and _w.goal == (_prop.x, _prop.y)
_w.x, _w.y = _prop.x, _prop.y + 70
for _ in range(8):
    _g.update_stash(0.25)
assert _prop.stash is None and _v.stashed_in is None
assert _v.bound_t == 0.0, _v.bound_t        # Oeffner loest Fesseln
# Gesehene Leiche: Oeffner findet sie (found), sucht am Ort.
_g, _prop = _hide_game(); _p = _HideP(sneak=False)
_w = _stash_victim(sleep=0.0); _w.alerted = True; _w.state = 'search'
_body = {'x': 240.0, 'y': 320.0, 'kind': 'thug', 'faction': 'gang',
         'robot': False, 'found': False, 'reported': True}
_g.players = [_p]; _g.active = [_w]; _g.bodies = [_body]
_p.drag = ('body', _body)
assert _g.stash_body(_p, _prop) and _prop.stash_known_by == [_w]
_w.x, _w.y = _prop.x, _prop.y + 70
for _ in range(8):
    _g.update_stash(0.25)
assert _prop.stash is None and _body['found'] is True
assert _g.bodies == [_body]
# Ruecken/Schlaf/Wand sehen das Verstauen nicht.
for _setup in ('ruecken', 'schlaf', 'wand'):
    _g, _prop = _hide_game(los=_setup != 'wand')
    _p = _HideP(sneak=False); _v = _stash_victim()
    _w = _stash_victim(sleep=0.0); _w.alerted = True; _w.y = 430.0
    if _setup == 'ruecken':
        _w.ang = 1.5708
    if _setup == 'schlaf':
        _w.sleep = 5.0
    _g.players = [_p]; _g.active = [_v, _w]; _p.drag = ('npc', _v)
    assert _g.stash_body(_p, _prop)
    assert not _prop.stash_known_by, _setup
# Gefesselter ruft drinnen gedempft, Ablauf drinnen ohne Knall,
# wach ungefesselt bricht er polternd aus.
_g, _prop = _hide_game(); _p = _HideP(sneak=False)
_v = _stash_victim(sleep=0.0, bound=30.0)
_g.players = [_p]; _g.active = [_v]; _p.drag = ('npc', _v)
assert _g.stash_body(_p, _prop)
_g.noises = []; _v.bound_shout_t = 0.0
_g.update_bound(0.1)
assert (D.BAL['stash_shout_noise'], False) in _g.noises, _g.noises
_v.bound_t = 0.05; _g.noises = []
_g.update_bound(0.1)
assert _v.bound_t == 0.0 and _prop.stash is not None
assert _g.noises == [], _g.noises           # kein Fessel-Knall drinnen
for _ in range(30):
    _g.update_stash(0.25)
assert _prop.stash is None and _v.stashed_in is None
assert (D.BAL['stash_bang_noise'], False) in _g.noises, _g.noises
assert _v.state == 'search' and _v.alerted
# Sucher dicht daneben entdeckt den Geruch, ruhiger ferner nicht.
_g, _prop = _hide_game(); _p = _HideP(sneak=False); _v = _stash_victim()
_g.players = [_p]; _g.active = [_v]; _p.drag = ('npc', _v)
assert _g.stash_body(_p, _prop)
_h = _stash_victim(sleep=0.0); _h.alerted = True; _h.state = 'search'
_h.x, _h.y = _prop.x, _prop.y + 90; _h.ang = -1.5708
_g.active = [_v, _h]
for _ in range(20):
    _g.update_stash(0.25)
assert _prop.stash_known_by == [_h], _prop.stash_discover
# Zerstoertes Versteck wirft den Koerper heraus.
_g, _prop = _hide_game(); _p = _HideP(sneak=False); _v = _stash_victim()
_g.players = [_p]; _g.active = [_v]; _p.drag = ('npc', _v)
assert _g.stash_body(_p, _prop)
_prop.dead = True
_g.update_stash(0.1)
assert _prop.stash is None and _v.stashed_in is None
# Verdrahtung: Update-Loop, Actor-Gate, Zeichnung laesst ihn aus.
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
assert 'self.update_stash(dt)' in _gsrc
assert "getattr(self, 'stashed_in', None) is not None" in _asrc
assert "getattr(n, 'stashed_in', None) is not None" in _gsrc

# --- Verkleidung ehrlich: Uniform nehmen, Kontrolle, Auffliegen ---
def _dis_p():
    q = _HideP(sneak=False)
    q.hp = q.maxhp = 100.0; q.freeze = 0.0
    q.disguise = None; q.disguise_integrity = 1.0
    q.disguise_known_t = 0.0; q.disguise_change = None
    q._disguise_hp_seen = 100.0
    return q
# Ungesehen nehmen: Kanal, Rascheln, Quelle ausgezogen, Chip ehrlich.
_g, _prop = _hide_game(); _p = _dis_p(); _v = _stash_victim()
_g.players = [_p]; _g.active = [_v]
_hint = _g.disguise_hint(_p)
assert _hint[0] == 'Gang-Uniform nehmen (H)', _hint
assert '2,6 s' in _hint[4] and '85%' in _hint[4] \
    and 'niemand sieht' in _hint[4], _hint
assert _g.start_disguise(_p) and _p.disguise_change[3] == 'take'
for _ in range(11):
    _g.update_disguises(0.25)
assert _p.disguise == 'gang' and _v.stripped is True
assert _p.disguise_integrity == D.BAL['disguise_down_integrity']
assert (D.BAL['disguise_noise'], True) in _g.noises, _g.noises
_chips = GM.status_chips(_p)
assert any(c[0] == 'Verkleidet Gang' for c in _chips), _chips
assert _g.disguise_target(_p) is None      # ausgezogen = keine zweite
# Ablegen per H-Kanal, danach ehrlich wieder sichtbar.
assert _g.start_disguise(_p) and _p.disguise_change[3] == 'off'
for _ in range(6):
    _g.update_disguises(0.25)
assert _p.disguise is None
# Gefesselt = saubere Uniform, Leiche = blutig, Roboter/Wach = nichts.
_g, _prop = _hide_game(); _p = _dis_p()
_v = _stash_victim(sleep=0.0, bound=30.0)
_g.players = [_p]; _g.active = [_v]
assert _g.disguise_target(_p)[2] == D.BAL['disguise_bound_integrity']
_v.bound_t = 0.0
assert _g.disguise_target(_p) is None      # wach gibt nichts her
_body = {'x': 240.0, 'y': 320.0, 'kind': 'guard', 'faction': 'corp',
         'robot': False, 'found': False, 'reported': True}
_g.active = []; _g.bodies = [_body]
assert _g.disguise_target(_p)[1] == 'corp'
assert _g.disguise_target(_p)[2] == D.BAL['disguise_dead_integrity']
_body['robot'] = True
assert _g.disguise_target(_p) is None
# Zeuge sieht den Wechsel: Gesicht sofort bekannt, Suche am Ort.
_g, _prop = _hide_game(); _p = _dis_p(); _v = _stash_victim()
_w = _stash_victim(sleep=0.0); _w.y = 430.0; _w.ang = -1.5708
_g.players = [_p]; _g.active = [_v, _w]
assert '1 Zeuge' in _g.disguise_hint(_p)[4]
assert _g.start_disguise(_p)
for _ in range(11):
    _g.update_disguises(0.25)
assert _p.disguise == 'gang'
assert _p.disguise_known_t == D.BAL['disguise_known_s']
assert _w.alerted and _w.goal == (_p.x, _p.y)
# Ruecken/Schlaf/Wand sehen den Wechsel nicht.
for _setup in ('ruecken', 'schlaf', 'wand'):
    _g, _prop = _hide_game(los=_setup != 'wand')
    _p = _dis_p(); _v = _stash_victim()
    _w = _stash_victim(sleep=0.0); _w.y = 430.0; _w.ang = -1.5708
    if _setup == 'ruecken':
        _w.ang = 1.5708
    if _setup == 'schlaf':
        _w.sleep = 5.0
    _g.players = [_p]; _g.active = [_v, _w]
    assert _g.disguise_witnesses(_p) == [], _setup
# Kontrolle ehrlich: Reichweite waechst mit Auffaelligkeit,
# Elite/Alarm erkennen schneller, kaputt = Basis statt unsichtbar.
_p = _dis_p(); _p.disguise = 'gang'
assert D.disguise_inspect_range(_p) == D.BAL['disguise_inspect_range']
_p.sneaking = True
assert D.disguise_inspect_range(_p) > D.BAL['disguise_inspect_range']
_p.sneaking = False; _p.hp = 20.0
assert D.disguise_inspect_range(_p) > D.BAL['disguise_inspect_range']
_p.hp = 100.0; _p.disguise_integrity = float('nan')
assert D.disguise_inspect_range(_p) == D.BAL['disguise_inspect_range']
_n = _stash_victim(sleep=0.0)
assert D.disguise_detect_mult(_n) == D.BAL['disguise_detect_mult']
_n.affixes = ['panzer']
assert D.disguise_detect_mult(_n) < D.BAL['disguise_detect_mult']
assert D.disguise_detect_mult(_n, alarm=5.0) \
    < D.disguise_detect_mult(_n)
# Lauter Schuss vor eigener Fraktion fliegt auf, leise/fern nicht.
_g, _prop = _hide_game(); _p = _dis_p(); _p.disguise = 'gang'
_w = _stash_victim(sleep=0.0); _w.y = 430.0; _w.ang = -1.5708
_g.players = [_p]; _g.active = [_w]
assert not _g.disguise_action_seen(_p, 100.0, 'Schuss gesehen')
assert _p.disguise_known_t == 0.0
assert _g.disguise_action_seen(_p, 400.0, 'Schuss gesehen')
assert _p.disguise_known_t == D.BAL['disguise_known_s'] and _w.alerted
# Schaden zerreisst die Uniform, bis sie ehrlich weg ist.
_g, _prop = _hide_game(); _p = _dis_p(); _p.disguise = 'corp'
_g.players = [_p]; _g.active = []
_p.hp = 60.0; _g.update_disguises(0.1)
assert 0.0 < _p.disguise_integrity < 1.0
_p.hp = 5.0; _g.update_disguises(0.1)
assert _p.disguise is None
# Ohne Uniform aufgewacht: Ruf + Suche, Verkleideter daneben fliegt auf.
_g, _prop = _hide_game(); _p = _dis_p(); _p.disguise = 'gang'
_v = _stash_victim(sleep=0.0); _v.stripped = True
_v.stripped_alerted = False
_g.players = [_p]; _g.active = [_v]; _g.noises = []
_g.update_disguises(0.1)
assert _v.stripped_alerted and _v.alerted
assert (D.BAL['bind_shout_noise'], False) in _g.noises
assert _p.disguise_known_t == D.BAL['disguise_known_s']
# Kanal bricht ab, wenn die Quelle aufwacht oder zu weit weg ist.
_g, _prop = _hide_game(); _p = _dis_p(); _v = _stash_victim()
_g.players = [_p]; _g.active = [_v]
assert _g.start_disguise(_p)
_v.sleep = 0.0; _g.update_disguises(0.25)
assert _p.disguise_change is None and _p.disguise is None
assert not getattr(_v, 'stripped', False)
# Verdrahtung: Eingabe, Wahrnehmung, Kamera/Geschuetz, Optionen.
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
_isrc = open('inputs.py', encoding='utf-8').read()
assert 'self.update_disguises(dt)' in _gsrc
assert 'disguise_inspect_range' in _asrc
assert "getattr(q, 'disguise', None) == 'corp'" in _gsrc
assert "('disguise', 'Verkleidung nehmen/ablegen', 'h')" in _isrc
import inputs as _IN2
assert len(_IN2.KEY_ACTIONS) == 17
assert _IN2.keybinds()['disguise'] == 'h'


# --- Verhoer ehrlich: wach Gefesselte geben Intel + Karte ---
def _int_p(cls='kurier', disguise=None):
    q = _dis_p(); q.sneaking = True; q.cls = cls
    q.disguise = disguise; q.items = {}
    q.add_item = lambda k, n=1: q.items.__setitem__(
        k, q.items.get(k, 0) + n)
    return q
def _int_v(kind='guard', faction='corp', bound=40.0, sleep=0.0):
    v = _stash_victim(sleep=sleep, bound=bound)
    v.kind, v.faction = kind, faction
    v.hp = v.maxhp = 100.0; v.affixes = []; v.body = 'flesh'
    v.flying = False; v.ev_prisoner = False
    v.interrogated = False; v.intel_mark_t = 0.0
    return v
# Plan-Matrix: wach geht, schlafend/schon verhoert/fern/Wand nicht.
_g, _prop = _hide_game(); _p = _int_p(); _v = _int_v()
_g.players = [_p]; _g.active = [_v]; _g.npcs = [_v]
_plan = _g.interrogate_plan(_p, _v)
assert _plan == (D.BAL['interrogate_hold'],
                 D.BAL['interrogate_noise'], False, True), _plan
assert _g.interrogate_plan(_p, _int_v(sleep=5.0)) is None
_v.interrogated = True
assert _g.interrogate_plan(_p, _v) is None; _v.interrogated = False
_v.x = 900.0; assert _g.interrogate_plan(_p, _v) is None; _v.x = 240.0
_g2, _ = _hide_game(los=False); _g2.players = [_p]
assert _g2.interrogate_plan(_p, _v) is None
# Faktoren: schwer/Elite langsamer, verwundet/Uniform schneller+leiser.
assert _g.interrogate_plan(_p, _int_v(kind='heavy'))[0] > _plan[0]
_e = _int_v(); _e.affixes = ['panzer']
assert _g.interrogate_plan(_p, _e)[0] > _plan[0]
_e.hp = 20.0
assert _g.interrogate_plan(_p, _e)[0] < D.BAL['interrogate_hold'] \
    * D.BAL['interrogate_elite_mult']
_pd = _int_p(disguise='corp'); _dplan = _g.interrogate_plan(_pd, _v)
assert _dplan[0] < _plan[0] and _dplan[1] < _plan[1], _dplan
# Kanal echt: Prompt vorher, Stimmen-Lärm, Intel + Karte, einmal.
_g, _prop = _hide_game(); _p = _int_p(); _v = _int_v()
_o = _int_v(kind='gunner'); _o.x, _o.y = 800.0, 800.0
_cam = GM.Prop({'kind': 'camera', 'x': 20, 'y': 20})
_g.players = [_p]; _g.active = [_v, _o]; _g.npcs = [_v, _o]
_g.props = [_prop, _cam]; _g.crimes = []
_g.crime = lambda victim: _g.crimes.append(victim)
_g.interact(_p, _HoldInp(False, False), 0.1)
assert _p.prompt[0] == 'Gefesselten verhören', _p.prompt
assert '150 px' in _p.prompt[4] and '60 s' in _p.prompt[4] \
    and 'Schlüsselkarte' in _p.prompt[4], _p.prompt
for _ in range(29):
    _g.interact(_p, _HoldInp(True, False), 0.125)
assert _v.interrogated and _o.intel_mark_t == D.BAL['interrogate_intel_s']
assert _cam.intel_mark_t == D.BAL['interrogate_intel_s']
assert _p.items.get('keycard') == 1 and _g.crimes == []
assert (D.BAL['interrogate_noise'], False) in _g.noises, _g.noises
assert not _g.apply_interrogate(_p, _v)     # einmal je Person
assert _p.items.get('keycard') == 1
# Danach loest geduckt E die Fesseln wie bisher.
_g.interact(_p, _HoldInp(False, False), 0.1)
assert _p.prompt[0] == 'Fesseln lösen', _p.prompt
# Intel laeuft ehrlich ab.
_g.update_intel(25.0)
assert _o.intel_mark_t == D.BAL['interrogate_intel_s'] - 25.0
_g.update_intel(100.0)
assert _o.intel_mark_t == 0.0 and _cam.intel_mark_t == 0.0
# Roboter: Netzlaeufer liest schneller aus, Systeme markiert.
_g, _prop = _hide_game(); _v = _int_v(kind='elfbot', faction='corp')
_v.body = 'robot'; _v.stun = 20.0
_ph = _int_p(cls='hacker'); _pk = _int_p()
_g.players = [_ph]; _g.active = [_v]; _g.npcs = [_v]
assert _g.interrogate_plan(_ph, _v)[0] \
    < _g.interrogate_plan(_pk, _v)[0]
assert _g.interrogate_plan(_ph, _v)[2] is True
# Zivilist: Verbrechen, keine Karte, Leute markiert.
_g, _prop = _hide_game(); _p = _int_p()
_v = _int_v(kind='civilian', faction='civil')
_o = _int_v(kind='civilian', faction='civil'); _o.x = 800.0
_g.players = [_p]; _g.active = [_v, _o]; _g.npcs = [_v, _o]
_g.crimes = []; _g.crime = lambda victim: _g.crimes.append(victim)
assert _g.apply_interrogate(_p, _v)
assert _g.crimes == [_v] and not _p.items
assert _o.intel_mark_t == D.BAL['interrogate_intel_s']
# Verdrahtung: Update, Zeichnung, Prompt.
_gsrc = open('game.py', encoding='utf-8').read()
assert 'self.update_intel(dt)' in _gsrc
assert "'interrogate'" in _gsrc and 'INTEL %ds' in _gsrc
assert 'interrogate_hold' in open('data.py', encoding='utf-8').read()


# --- Ergeben ehrlich: isoliert im Anschlag zur Aufgabe zwingen ---
assert any('Ergeben ehrlich' in t and '20 s' in t for t in D.TIPS)
def _sur_p(sneak=False, disguise=None):
    q = _HideP(sneak=sneak); q.ang = 1.5708; q.disguise = disguise
    q.cls = 'kurier'; q.hp = q.maxhp = 100.0
    return q
def _sur_n(x=240.0, y=340.0, **kw):
    n = _bind_npc(x, y)
    n.weapon = 'pistol'; n.hp = n.maxhp = 100.0
    n.surrender_t = 0.0; n.surrender_weapon = None
    n.surrender_known = set(); n.shield = 0.0
    for k, v in kw.items():
        setattr(n, k, v)
    return n
# Plan-Matrix: isoliert geht, immun/alarmiert/Kampf/Anschlag nicht.
_p = _sur_p(); _n = _sur_n()
_g = _bind_game([_n]); _g.players = [_p]; _g.npcs = [_n]
assert _g.surrender_plan(_p, _n) == (
    D.BAL['surrender_hold'], D.BAL['surrender_noise'], 0)
for _kw in ({'kind': 'heavy'}, {'affixes': ['panzer']},
            {'body': 'robot'}, {'faction': 'civil'},
            {'alerted': True}, {'state': 'combat'},
            {'sleep': 5.0}, {'weapon': None}, {'boss': True}):
    assert _g.surrender_plan(_p, _sur_n(**_kw)) is None, _kw
assert _g.surrender_plan(_sur_p(sneak=True), _n) is None
_p2 = _sur_p(); _p2.ang = -1.5708
assert _g.surrender_plan(_p2, _n) is None       # nicht im Anschlag
assert _g.surrender_plan(_p, _sur_n(240.0, 900.0)) is None
_gw = _bind_game([_n], los=False); _gw.players = [_p]
assert _gw.surrender_plan(_p, _n) is None       # Wand
# Eigene Leute geben Mut: nur verwundet, dann langsamer.
_a = _sur_n(240.0, 520.0)
_g = _bind_game([_n, _a]); _g.players = [_p]; _g.npcs = [_n, _a]
assert _g.surrender_plan(_p, _n) is None
assert _g.surrender_blocked(_p, _n)
assert _n.hp == 100.0                            # Probe ehrlich zurueck
_n.hp = 20.0
_wplan = _g.surrender_plan(_p, _n)
assert _wplan and _wplan[0] > D.BAL['surrender_hold'] \
    and _wplan[2] == 1, _wplan
_n.hp = 100.0
# Zweiter Bruder im Anschlag / gleiche Uniform: schneller.
_g = _bind_game([_n]); _q = _sur_p(); _q.x = 200.0
_q.ang = 1.2; _g.players = [_p, _q]; _g.npcs = [_n]
assert _g.surrender_plan(_p, _n)[0] < D.BAL['surrender_hold']
_g.players = [_sur_p(disguise='gang')]
assert _g.surrender_plan(_g.players[0], _n)[0] \
    < D.BAL['surrender_hold']
# Kanal echt: Prompt vorher, Ruf-Laerm, Waffe faellt, Haende hoch.
_g = _bind_game([_n]); _g.players = [_p]; _g.npcs = [_n]
_g.interact(_p, _HoldInp(False, False), 0.1)
assert _p.prompt[0].startswith('Hände hoch'), _p.prompt
assert '180 px' in _p.prompt[4] and '20 s' in _p.prompt[4] \
    and 'fesselt' in _p.prompt[4], _p.prompt
for _ in range(10):
    _g.interact(_p, _HoldInp(True, False), 0.125)
assert _n.surrender_t == D.BAL['surrender_s']
assert _n.weapon is None and _n.surrender_weapon == 'pistol'
assert 'ERGIBT SICH 20s' in GM.status_label(_n)
assert (D.BAL['surrender_noise'], False) in _g.noises, _g.noises
assert not _g.crimes                             # Gang: kein Verbrechen
# Bewacht steht die Zeit, unbewacht laeuft sie ehrlich ab.
_g.update_surrender(5.0)
assert _n.surrender_t == D.BAL['surrender_s']
_p.x = _p.y = 900.0
_g.update_surrender(1.0)
assert _n.surrender_t == D.BAL['surrender_s'] - 1.0
_g.update_surrender(30.0)
assert _n.surrender_t == 0.0 and _n.weapon == 'pistol'
assert _n.state == 'search' and _n.alerted
# Danach geduckt fesseln, dann Verhoer wie bisher.
_n = _sur_n(); _p = _sur_p()
_g = _bind_game([_n]); _g.players = [_p]; _g.npcs = [_n]
assert _g.apply_surrender(_p, _n)
_p.sneaking = True
_g.interact(_p, _HoldInp(False, False), 0.1)
assert _p.prompt[0] == 'Ergebenen fesseln', _p.prompt
for _ in range(23):
    _g.interact(_p, _HoldInp(True, False), 0.1)
assert _n.bound_t == D.BAL['bind_s'] and _n.surrender_t == 0.0
assert _n.weapon is None                         # Waffe bleibt weg
# Neuer eigener Mann rettet ihn und sucht am Ort.
_n = _sur_n(); _p = _sur_p()
_g = _bind_game([_n]); _g.players = [_p]; _g.npcs = [_n]
assert _g.apply_surrender(_p, _n)
_a = _sur_n(240.0, 520.0); _g.active.append(_a); _g.npcs.append(_a)
_g.update_surrender(0.1)
assert _n.surrender_t == 0.0 and _n.weapon == 'pistol'
assert _a.state == 'search' and _a.goal == (_n.x, _n.y)
assert 'GERETTET!' in _g.floats
# Polizei aufgeben lassen ist ein Verbrechen.
_n = _sur_n(faction='law', kind='cop'); _p = _sur_p()
_g = _bind_game([_n]); _g.players = [_p]; _g.npcs = [_n]
assert _g.apply_surrender(_p, _n) and _g.crimes == [_n]
# Actor-Gates echt: Wahrnehmung/Alarm/Treffer beendet Aufgabe.
_an = AC.NPC.__new__(AC.NPC)
_an.x = _an.y = 0.0; _an.ang = 0.0; _an.bound_t = 0.0
_an.surrender_t = 15.0; _an.surrender_weapon = 'pistol'
_an.weapon = None; _an.sleep = 0.0; _an.suspicion = 0.0
_an.dead = False; _an.faction = 'gang'; _an.st = {'flee': False}
_an.alerted = False; _an.state = 'calm'; _an.target = None
_an.windup = 1.0; _an.psycho = False; _an.flee_t = 0.0
_an.goal = (1, 1)
assert _an.perceive(50.0, 0.0, 400.0) is None
_an.alert(None, (50.0, 0.0))
assert not _an.alerted and _an.state == 'calm'
_src = type('S', (), {'is_player': True, 'x': 10.0, 'y': 0.0})()
_an.on_hit(type('G', (), {'crime': lambda s, v: None,
    'hostile_to_players': lambda s, n: False})(), _src)
assert _an.surrender_t == 0.0 and _an.state == 'flee'
# Verdrahtung: Update, Prompt, BAL.
_gsrc = open('game.py', encoding='utf-8').read()
assert 'self.update_surrender(dt)' in _gsrc
assert "'surrender'" in _gsrc and 'ERGIBT SICH' in _gsrc
assert 'surrender_hold' in open('data.py', encoding='utf-8').read()
assert 'Ergeben ehrlich' in open('actors.py', encoding='utf-8').read()

# Deckung ehrlich: hohe Deckung versteckt immer, niedrige nur
# geduckt, stehend dahinter langsamer erkannt, nah/Schuss verraten.
_g, _prop = _hide_game(); _g.props = [GM.Prop(
    {'kind': 'crate', 'x': 5, 'y': 5})]
_p = _HideP(sneak=True); _p.x, _p.y = 240.0, 285.0
_g.players = [_p]
assert _g.cover_state(240.0, 80.0, _p) == 'low'
assert _g.cover_hidden(240.0, 80.0, _p)
_p.sneaking = False
assert not _g.cover_hidden(240.0, 80.0, _p)
assert _g.cover_detect_mult(240.0, 80.0, _p) == \
    D.BAL['cover_stand_detect_mult']
_p.sneaking = True
assert _g.cover_detect_mult(240.0, 80.0, _p) == 1.0
# Ganz nah sieht man ueber die Kiste, Schuss verratet kurz.
assert not _g.cover_hidden(240.0, 215.0, _p)
_p.cover_reveal_t = D.BAL['cover_reveal_s']
assert not _g.cover_hidden(240.0, 80.0, _p)
_g.update_cover(0.5)
assert _p.cover_reveal_t == D.BAL['cover_reveal_s'] - 0.5
assert not _p._in_cover
_g.update_cover(1.0)
assert _p.cover_reveal_t == 0.0 and _p._in_cover
assert ('In Deckung', None, 1.0) in GM.status_chips(_p)
# Weit dahinter / daneben / tote Kiste: keine Deckung.
_p.y = 340.0
assert _g.cover_state(240.0, 80.0, _p) is None
_p.x, _p.y = 330.0, 285.0
assert _g.cover_state(240.0, 80.0, _p) is None
_p.x, _p.y = 240.0, 285.0
_g.props[0].dead = True
assert _g.cover_state(240.0, 80.0, _p) is None
# Hohe Deckung versteckt auch stehend, Chip ohne Ducken.
_g.props = [GM.Prop({'kind': 'vending', 'x': 5, 'y': 5})]
_p.sneaking = False
assert _g.cover_state(240.0, 80.0, _p) == 'high'
assert _g.cover_hidden(240.0, 80.0, _p)
_g.update_cover(0.1)
assert _p._in_cover
# Zeuge sieht geduckt hinter Kiste nichts, stehend schon.
_g.props = [GM.Prop({'kind': 'crate', 'x': 5, 'y': 5})]
_n = _HideN(x=240.0, y=80.0, ang=1.5708)
_g.active = [_n]; _p.sneaking = True
assert _g.disguise_witnesses(_p) == []
assert _g.hideout_witnesses(_p, GM.Prop(
    {'kind': 'dumpster', 'x': 9, 'y': 9})) == []
_p.sneaking = False
assert _g.disguise_witnesses(_p) == [_n]
# Verdrahtung: Wahrnehmung, Kamera, Geschuetz, Feuer/Nahkampf.
_gsrc = open('game.py', encoding='utf-8').read()
_asrc = open('actors.py', encoding='utf-8').read()
assert 'cover_hidden' in _asrc and '_cover' in _asrc
assert _gsrc.count('self.cover_hidden(') >= 5
assert 'self.update_cover(dt)' in _gsrc
assert _gsrc.count("cover_reveal_t = D.BAL['cover_reveal_s']") == 2
assert 'cover_near' in open('data.py', encoding='utf-8').read()
assert 'In Deckung' in open('ui.py', encoding='utf-8').read()


# Suche ehrlich: Ankunft ist nicht Vergessen -- umschauen, Punkte
# um den Ort pruefen, Restzeit sichtbar, neues Ziel startet neu.
assert any('Suche ehrlich' in t and 'SUCHT' in t for t in D.TIPS)
class _SearchW:
    def __init__(self, los=True): self._los = los
    def los(self, *a): return self._los
    def box_free(self, *a): return True
    def restricted_px(self, x, y): return False
    def move(self, x, y, dx, dy, r, flying=False):
        return x + dx, y + dy, False, False
    def walk_ai(self, x, y): return True
    def tile(self, x, y): return 0
    def room_px(self, x, y): return None
    def path(self, x, y, gx, gy, **k): return [(gx, gy)]
    def segment_clear(self, *a): return True
    def clearance(self, *a): return 99.0
class _SearchG:
    floor = 1; n_players = 1; time = 0.0; alarm = 0.0
    wanted = 0; combat_t = 0.0; path_budget = 999
    def __init__(self, los=True):
        self.players = []; self.active = []; self.npcs = []
        self.world = _SearchW(los)
        self.weather = type('W', (), {'sight_mult': 1.0,
                                      'noise_mult': 1.0,
                                      'move_mult': 1.0})()
    def sfx(self, *a): pass
    def float_text(self, *a): pass
    def open_doors_near(self, a): pass
    def npc_enemies(self, a, b): return False
    def near_player(self, x, y, r): return True
    def puff(self, *a, **k): pass
    def cover_hidden(self, *a): return False
    def cover_detect_mult(self, *a): return 1.0
def _search_npc(g, kind='gunner'):
    n = AC.NPC(g, {'kind': kind, 'x': 5, 'y': 5})
    n.x = n.y = 240.0; n.ang = 0.0
    g.active = g.npcs = [n]
    return n
# Am Ort angekommen: schaut sich um statt sofort ruhig, Blick
# schwenkt echt, danach Punkte ablaufen bis alles geprueft ist.
_g = _SearchG(); _n = _search_npc(_g)
_n.start_search((240.0, 240.0), 30.0)
assert GM.status_label(_n) == 'SUCHT 30s'
_n.update(_g, 0.1)
assert _n.state == 'search' and _n.search_look_t > 0
assert len(_n.search_points) == D.BAL['search_points']
_angs = set(); _goals = []
for _i in range(300):
    _g.time += 0.1; _n.update(_g, 0.1)
    _angs.add(round(_n.ang, 2))
    if _n.goal and (not _goals or _goals[-1] != _n.goal):
        _goals.append(_n.goal)
    if _n.state == 'calm':
        break
assert _n.state == 'calm' and len(_goals) == D.BAL['search_points']
assert max(_angs) - min(_angs) > 1.0     # Blick hat geschwenkt
assert _n.search_origin is None and GM.status_label(_n) == ''
# Zeit um = ruhig, auch mitten in der Runde; kaputte Zeit = 0.
_g = _SearchG(); _n = _search_npc(_g)
_n.start_search((900.0, 240.0), 0.25)
for _i in range(4):
    _g.time += 0.1; _n.update(_g, 0.1)
assert _n.state == 'calm'
_n.start_search((240.0, 240.0), float('nan'))
assert _n.search_t == 0.0
# Neues Ziel von aussen (Ablenkung/Laerm) verwirft die alte Runde.
_g = _SearchG(); _n = _search_npc(_g)
_n.start_search((240.0, 240.0), 30.0); _n.update(_g, 0.1)
assert _n.search_points
_n.goal = (900.0, 900.0); _n.search_t = 9.0
_n.update(_g, 0.1)
assert _n.search_origin == (900.0, 900.0) and not _n.search_points
assert _n.search_look_t == 0.0 and _n.state == 'search'
# Zivilist sucht nicht: Ankunft = ruhig, keine Punkte.
_g = _SearchG(); _n = _search_npc(_g, 'civilian')
_n.start_search((240.0, 240.0), 30.0); _n.update(_g, 0.1)
assert _n.state == 'calm' and not _n.search_points
# Punkte ohne Sichtlinie zum Ort kommen zuerst (hinter Deckung).
_g = _SearchG(los=False); _n = _search_npc(_g)
_n.search_origin = (240.0, 240.0)
_pts = _n._make_search_points(_g)
assert 0 < len(_pts) <= D.BAL['search_points']
# Alarm nutzt dieselbe Suche mit BAL-Zeit statt Literal.
_g = _SearchG(); _n = _search_npc(_g)
_n.alert(_g, (300.0, 240.0), spread=False)
assert _n.state == 'search' and _n.goal == (300.0, 240.0)
assert _n.search_t == D.BAL['search_alert_s']
# Verdrahtung: Statuszeile + Start + Punkte in actors/game/data.
_asrc = open('actors.py', encoding='utf-8').read()
_gsrc = open('game.py', encoding='utf-8').read()
assert 'def start_search' in _asrc and '_make_search_points' in _asrc
assert "D.BAL['search_alert_s']" in _asrc
assert 'SUCHT %ds' in _gsrc
assert 'search_sweep_r1' in open('data.py', encoding='utf-8').read()


# Patrouillen ehrlich: Umschau am Wegpunkt/Posten, Wegpunkt-
# Timeout, Funk-Check mit vermisstem Partner + Eskalation.
assert any('Patrouillen ehrlich' in t and 'PARTNER VERMISST' in t
           for t in D.TIPS)
def _patrol_npc(g, kind='gunner', beh='patrol', x=240.0, y=240.0):
    n = AC.NPC(g, {'kind': kind, 'x': 5, 'y': 5, 'behavior': beh})
    n.x, n.y, n.ang = x, y, 0.0
    n.home = (x, y)
    return n
# Wegpunkt: Pause schaut echt umher, dann naechster Punkt.
_g = _SearchG(); _n = _patrol_npc(_g)
_n.patrol = [(240.0, 240.0), (600.0, 240.0)]
assert _n.calm_move(_g, 0.1, 100.0)[:2] == (0, 0)
assert _n.pi == 1 and _n.patrol_pause_t == D.BAL['patrol_pause_s']
_angs = set()
for _i in range(20):
    _n.calm_move(_g, 0.1, 100.0); _angs.add(round(_n.ang, 2))
assert max(_angs) - min(_angs) > 1.0
assert _n.patrol_pause_t <= 0
# Unerreichbarer Wegpunkt wird uebersprungen statt zu haengen.
_g = _SearchG(); _n = _patrol_npc(_g)
_n.patrol = [(900.0, 240.0), (240.0, 600.0)]
_n.calm_move(_g, 0.1, 100.0)
assert _n.patrol_goal_key == 0
_n.patrol_goal_t = 0.05
_n.calm_move(_g, 0.1, 100.0)
assert _n.pi == 1 and 'versperrt' in _n.bark[0]
# Posten schwenkt den Blick; Zivilist/Wanderer nicht.
_g = _SearchG(); _n = _patrol_npc(_g, 'guard', 'guard')
_angs = set()
for _i in range(70):
    _g.time += 0.1; _n.calm_move(_g, 0.1, 100.0)
    _angs.add(round(_n.ang, 2))
assert max(_angs) - min(_angs) > 1.0
_g = _SearchG(); _n = _patrol_npc(_g, 'civilian', 'guard')
_n.ang = 0.3; _g.time = 3.0
_n.calm_move(_g, 0.1, 100.0)
assert _n.ang == 0.3 and not _n._radio_eligible()
# Funk ok: Partner wach antwortet, kein Miss, Timer neu.
_g = _SearchG(); _a = _patrol_npc(_g); _b = _patrol_npc(_g, x=500.0)
_g.npcs = _g.active = [_a, _b]; _a.radio_t = 0.05
_a.update_radio(_g, 0.1)
assert _a.radio_partner is _b and _a.radio_missed == 0
assert _a.state == 'calm'
assert _a.radio_t == D.BAL['radio_interval_s']
# Funkstille: gefesselter Partner -> Suche an seinem Posten,
# nie an seinem echten (verstauten) Ort; Label ehrlich.
_b.bound_t = 40.0; _b.x, _b.y = 900.0, 900.0
_b.patrol = [(500.0, 240.0)]; _b.pi = 0
_a.radio_t = 0.05; _a.update_radio(_g, 0.1)
assert _a.radio_missed == 1 and _a.state == 'search'
assert _a.goal == (500.0, 240.0) and _a.alerted
assert _a.search_t == D.BAL['radio_search_s']
assert 'PARTNER VERMISST' in GM.status_label(_a)
assert 'Keine Antwort' in _a.bark[0]
# Zweite Funkstille alarmiert die Fraktion im Umkreis.
_c = _patrol_npc(_g, x=420.0); _g.npcs.append(_c)
_a.state = 'calm'; _a.radio_t = 0.05
_a.update_radio(_g, 0.1)
assert _a.radio_missed == 2
assert _a.search_t == D.BAL['radio_escalate_s']
assert _c.alerted and _c.state == 'search'
# Partner wieder wach: Miss zaehlt ehrlich zurueck.
_b.bound_t = 0.0; _a.state = 'calm'; _a.radio_t = 0.05
_a.update_radio(_g, 0.1)
assert _a.radio_missed == 0 and _a.state == 'calm'
# Gegenfaelle: Kampf pausiert den Check, fremde Fraktion und
# Drohne sind keine Funkpartner, tot/verstaut ist Funkstille.
_a.state = 'combat'; _a.radio_t = 0.05
_a.update_radio(_g, 0.1)
assert _a.radio_t == 0.05
_g = _SearchG(); _a = _patrol_npc(_g)
_b = _patrol_npc(_g, 'guard', 'guard', x=400.0)
_d = _patrol_npc(_g, 'drone', 'patrol', x=300.0)
_g.npcs = [_a, _b, _d]; _a.radio_t = 0.05
_a.update_radio(_g, 0.1)
assert _a.radio_partner is None and _a.state == 'calm'
assert not AC.NPC._radio_ok(type('X', (), {'dead': True})())
assert not AC.NPC._radio_ok(
    type('X', (), {'dead': False, 'stashed_in': object()})())
assert AC.NPC._radio_ok(
    type('X', (), {'dead': False, 'state': 'combat'})())
# Verdrahtung in actors/game/data.
_asrc = open('actors.py', encoding='utf-8').read()
assert 'def update_radio' in _asrc and 'patrol_pause_t' in _asrc
assert 'PARTNER VERMISST' in open('game.py', encoding='utf-8').read()
assert 'radio_interval_s' in open('data.py', encoding='utf-8').read()


# Alarmruf ehrlich: Ruf sofort nur nah (Wand daempft), Funk
# erst nach Kanal, Abbruch durch Ausfall, kein Kettenalarm.
assert any('Alarmruf ehrlich' in t and 'ALARMRUF' in t
           for t in D.TIPS)
_g = _SearchG(); _toasts = []
_g.toast = lambda msg, col=None: _toasts.append(msg)
_c = _patrol_npc(_g)                       # gunner = gang
_near = _patrol_npc(_g, x=340.0)           # 100 px: hoert Ruf
_far = _patrol_npc(_g, x=740.0)            # 500 px: nur Funk
_vfar = _patrol_npc(_g, x=1140.0)          # 900 px: nie
_other = _patrol_npc(_g, 'guard', 'guard', x=540.0)
_sleep = _patrol_npc(_g, x=240.0, y=540.0); _sleep.sleep = 9.0
_g.npcs = _g.active = [_c, _near, _far, _vfar, _other, _sleep]
_c.alert(_g, (300.0, 300.0))
assert _c.alerted and _near.alerted and _near.goal == (300.0, 300.0)
assert not _far.alerted and not _vfar.alerted
assert not _other.alerted and not _sleep.alerted
assert _c.alarm_call_t == D.BAL['alarm_call_s'] \
    * D.BAL['alarm_call_gang_mult']
assert GM.status_label(_c).startswith('ALARMRUF ')
assert 'ALARM' in _c.bark[0]
_c.update_alarm_call(_g, 0.5)
assert _c.alarm_call_t > 0 and not _far.alerted   # Kanal laeuft
_c.update_alarm_call(_g, 5.0)
assert _far.alerted and _far.goal == (300.0, 300.0)
assert not _vfar.alerted and not _other.alerted
assert not _sleep.alerted                  # Schlaf hoert kein Funk
assert _far.alarm_call_t == 0.0            # kein Kettenalarm
assert _c.alarm_call_t == 0.0 and _toasts
# Cooldown: kein Ruf-Spam, nach Ablauf wieder moeglich.
_c.alert(_g, (900.0, 900.0))
assert _c.alarm_call_t == 0.0
_g.time += D.BAL['alarm_call_cd_s'] + 0.1
_c.alert(_g, (900.0, 900.0))
assert _c.alarm_call_t > 0 and _c.alarm_call_pos == (900.0, 900.0)
# Wand daempft den Ruf, Funk kommt trotzdem durch.
_g = _SearchG(los=False); _c = _patrol_npc(_g)
_mid = _patrol_npc(_g, x=440.0)            # 200 px hinter Wand
_close = _patrol_npc(_g, x=330.0)          # 90 px: hoert trotz Wand
_g.npcs = _g.active = [_c, _mid, _close]
_c.alert(_g, (300.0, 300.0))
assert _close.alerted and not _mid.alerted
_c.update_alarm_call(_g, 5.0)
assert _mid.alerted
# Abbruch: Betaeuben/Fesseln/Ergeben/Schlaf/Tod stoppt den Funk.
for _attr, _val in (('stun', 2.0), ('bound_t', 9.0),
                    ('surrender_t', 9.0), ('sleep', 9.0),
                    ('freeze', 2.0), ('dead', True)):
    _g = _SearchG(); _c = _patrol_npc(_g)
    _far = _patrol_npc(_g, x=740.0)
    _g.npcs = _g.active = [_c, _far]
    _c.alert(_g, (300.0, 300.0))
    assert _c.alarm_call_t > 0 and not _far.alerted
    setattr(_c, _attr, _val)
    _c.update_alarm_call(_g, 0.1)
    assert _c.alarm_call_t == 0.0 and not _far.alerted, _attr
    assert 'abgebrochen' in _c.bark[0]
# Roboter meldet schneller, spread=False ruft nie.
_g = _SearchG(); _c = _patrol_npc(_g, 'drone', 'patrol')
_far = _patrol_npc(_g, 'guard', 'guard', x=740.0)
_g.npcs = _g.active = [_c, _far]
_c.alert(_g, (300.0, 300.0))
assert _c.alarm_call_t == D.BAL['alarm_call_robot_s']
_c.update_alarm_call(_g, D.BAL['alarm_call_robot_s'])
assert _far.alerted
_g = _SearchG(); _c = _patrol_npc(_g)
_near = _patrol_npc(_g, x=340.0); _g.npcs = [_c, _near]
_c.alert(_g, (300.0, 300.0), spread=False)
assert _c.alerted and not _near.alerted and _c.alarm_call_t == 0.0
# Verdrahtung in actors/game/data.
_asrc = open('actors.py', encoding='utf-8').read()
assert 'def update_alarm_call' in _asrc
assert 'self.update_alarm_call(g, dt)' in _asrc
assert 'ALARMRUF %ss' in open('game.py', encoding='utf-8').read()
assert 'alarm_radio_r' in open('data.py', encoding='utf-8').read()



# Verstaerkung ehrlich: gemeldeter Ort eingefroren, ETA-Ansage,
# Halbzeit-Warnung, Alarm loeschen bestellt ab, Explosionen
# zaehlen, ohne Eingang Retry statt Spawn vor den Augen.
assert any('Verstaerkung ehrlich' in t and 'bestellt sie ab' in t
           for t in D.TIPS)
import combat_fx as _CFX2
class _ReinfW(_SearchW):
    def __init__(self, los=False, restricted=True):
        super().__init__(los); self._r = restricted
    def restricted_px(self, x, y): return self._r
    def free_spot_near(self, x, y, r=10): return (x, y)
def _reinf_g(los=False, restricted=True, floor=1):
    g = _SearchG(los)
    g.world = _ReinfW(los, restricted)
    g.floor = floor; g.alarm = 0.0; g.wanted = 0.0
    g.boss = None; g._loud = 0.0; g._reinf_done = False
    g._reinf_wait = None; g.missions = []; g._mdone = 0
    g._alarm_seen = False; g.credits = 0; g.total_credits = 0
    g.toasts = []; g.alarms = []
    g.toast = lambda msg, col=None: g.toasts.append(msg)
    def _alarm_on(x, y, msg=None):
        g.alarms.append((x, y, msg)); g.alarm = 14.0
    g.alarm_on = _alarm_on
    g.ring = lambda *a: None; g.flash = lambda *a: None
    g._hitstop_at = -9.0; g.hitstop = 0.0; g.particles = []
    return g
class _ReinfP:
    is_player = True; downed = False; mods = []
    def __init__(self, x, y): self.x, self.y = x, y
# Unter Schwelle nichts, bei Schwelle Ansage mit Anzahl + ETA,
# Ort eingefroren (Spieler zieht danach weit weg).
_g = _reinf_g(); _p = _ReinfP(240.0, 240.0); _g.players = [_p]
assert not _CFX2.loud_add(_g, 240.0, 240.0, 3.0)
assert _g._reinf_wait is None and not _g.alarms
assert _CFX2.loud_add(_g, 240.0, 240.0, 3.0)
assert _g._reinf_wait['x'] == 240.0 and _g._reinf_wait['eta'] == D.BAL['reinf_eta_s']
assert any('2 Mann in 8 s' in t for t in _g.toasts)
assert not _CFX2.loud_add(_g, 900.0, 900.0, 99.0)  # eine Welle
_p.x, _p.y = 2000.0, 2000.0
_CFX2._update(_g, 4.1)                     # Halbzeit-Warnung
assert any('weg vom gemeldeten Ort' in t for t in _g.toasts)
assert not _g.npcs
_CFX2._update(_g, 4.0)                     # Ankunft
assert len(_g.npcs) == 2
for _n in _g.npcs:                         # Suche am Melde-Ort,
    assert _n.goal == (240.0, 240.0)       # nie an Live-Position
    assert _n.state == 'search' and _n.alerted
    assert _n.search_t == D.BAL['reinf_search_s']
assert any('eingetroffen: 2 Mann' in t for t in _g.toasts)
assert _g._reinf_wait is None and _g._reinf_done
# Spaete Ebene: einer mehr, schwerer Typ dabei.
_g = _reinf_g(floor=6); _g.players = [_ReinfP(240.0, 240.0)]
assert _CFX2.reinf_count(_g) == 3
assert _CFX2.reinforce(_g, (240.0, 240.0)) == 3
assert any(_n.kind == 'heavy' for _n in _g.npcs)
# Alarm loeschen bestellt ab; neuer Dauerlaerm darf wieder rufen.
_g = _reinf_g(); _g.players = [_ReinfP(240.0, 240.0)]
assert _CFX2.loud_add(_g, 240.0, 240.0, 6.0)
_CFX2._update(_g, 1.0); _g.alarm = 0.0
_CFX2._update(_g, 0.1)
assert _g._reinf_wait is None and not _g.npcs
assert not _g._reinf_done and _g._loud == 0.0
assert any('abbestellt' in t for t in _g.toasts)
assert _CFX2.loud_add(_g, 240.0, 240.0, 6.0)
# Explosionen im Sperrbereich zaehlen, draussen nicht; kaputter
# Laerm-Wert ruft nichts; Boss-Ebene bleibt ohne Welle.
_g = _reinf_g(); _g.players = [_ReinfP(240.0, 240.0)]
_CFX2.on_explode(_g, 240.0, 240.0, 60)
assert _g._loud == D.BAL['reinf_explode_loud'] and _g._reinf_wait is None
_CFX2.on_explode(_g, 240.0, 240.0, 60)
assert _g._reinf_wait is not None
_g = _reinf_g(restricted=False); _g.players = [_ReinfP(240.0, 240.0)]
_CFX2.on_explode(_g, 240.0, 240.0, 60)
assert _g._loud == 0.0 and _g._reinf_wait is None
assert not _CFX2.loud_add(_g, 0, 0, float('nan'))
_g.boss = object()
assert not _CFX2.loud_add(_g, 0, 0, 99.0)
# Kein ungesehener Eingang: Retry mit Ansage, dann ehrlich auf-
# geben statt vor den Augen zu spawnen; Zaehler startet neu.
_g = _reinf_g(los=True); _g.players = [_ReinfP(240.0, 240.0)]
assert _CFX2.reinforce(_g, (240.0, 240.0)) == 0 and not _g.npcs
assert _CFX2.loud_add(_g, 240.0, 240.0, 6.0)
_CFX2._update(_g, 8.1)
assert _g._reinf_wait is not None and _g._reinf_wait['retries'] == 1
assert any('keinen Eingang' in t for t in _g.toasts)
for _i in range(3):
    _CFX2._update(_g, 3.1)
assert _g._reinf_wait is None and not _g.npcs
assert not _g._reinf_done
assert any('kommt nicht durch' in t for t in _g.toasts)
# Himmelsrichtung + Verdrahtung.
assert _CFX2._reinf_direction(500, 0) == 'aus dem Osten'
assert _CFX2._reinf_direction(0, -500) == 'aus dem Norden'
assert _CFX2._reinf_direction(10, 10) == 'in der Nähe'
_csrc = open('combat_fx.py', encoding='utf-8').read()
assert 'def loud_add' in _csrc and 'def reinforce(g, pos)' in _csrc
assert "start_search((px, py), bal['reinf_search_s'])" in _csrc
assert 'reinf_eta_s' in open('data.py', encoding='utf-8').read()
assert 'Verstaerkung ehrlich' in open('LIESMICH.txt', encoding='utf-8').read()

# Lampen ehrlich: E schaltet leise aus/an (dunkel schuetzt echt),
# Ausschiessen knallt und bleibt dunkel, Patrouille bemerkt die
# Spur, sucht dort und schaltet nur Ausgeschaltetes wieder ein.
assert any('Lampen ehrlich' in t and '240 px' in t for t in D.TIPS)
assert GM.PROP_HP['streetlamp'] == D.BAL['lamp_hp']
assert GM.PROP_HP['neon_sign'] == D.BAL['neon_hp']
assert 'streetlamp' in GM.BULLET_STOP and 'neon_sign' in GM.BULLET_STOP
def _lamp_game(kind='streetlamp'):
    g = GM.Game.__new__(GM.Game)
    g.world = type('LW', (), {'los': lambda s, *a: True,
                              'remove_prop_block': lambda s, p: None})()
    g.active = []; g.players = []; g.zones = []
    g.reveal_lights = []; g.lights_static = []; g.prop_at = {}
    g.power_on = True; g.time = 0.0
    g.weather = type('W', (), {'flash': 0.0, 'noise_mult': 1.0})()
    g.noises = []; g.floats = []; g.toasts = []
    g.sfx = lambda *a, **k: None
    g.puff = lambda *a, **k: None
    g.float_text = lambda x, y, t, *a, **k: g.floats.append(t)
    g.toast = lambda t, *a, **k: g.toasts.append(t)
    g.noise = lambda x, y, r, src=None, quiet=False: \
        g.noises.append((r, quiet))
    prop = GM.Prop({'kind': kind, 'x': 2, 'y': 2})
    g.props = [prop]; g.add_prop_light(prop)
    return g, prop
class _LampP:
    is_player = True; faction = 'player'; x = y = 96.0
    def __init__(self): self.cloak_broken = False
    def break_cloak(self): self.cloak_broken = True
_g, _lp = _lamp_game(); _p = _LampP()
assert GM.light_label(_g.light_exposure(_lp.x, _lp.y)) == 'Hell'
assert _g.prop_action(_lp, _p) == ('Lampe ausschalten',
                                   D.BAL['lamp_switch_hold'], 'lamp_off')
_desc = GM.interact_desc(_g, _p, 'lamp_off', _lp)
assert '70 px' in _desc and '240 px' in _desc, _desc
assert _g.switch_lamp(_p, _lp, True) and _p.cloak_broken
assert _g.noises == [(D.BAL['lamp_switch_noise'], True)]
assert GM.light_label(_g.light_exposure(_lp.x, _lp.y)) == 'Dunkel'
assert _g.lamp_traces[id(_lp)]['kind'] == 'off'
assert not _g.switch_lamp(_p, _lp, True)      # schon aus: nichts
assert _g.prop_action(_lp, _p)[2] == 'lamp_on'
assert _g.switch_lamp(_p, _lp, False)
assert GM.light_label(_g.light_exposure(_lp.x, _lp.y)) == 'Hell'
assert _g.lamp_traces == {}
# Spur: Patrouille sieht die dunkle Lampe (langsamer im Dunkeln),
# Verdacht sichtbar, dann Suche am Lampenort.
_g, _lp = _lamp_game(); _p = _LampP(); _g.switch_lamp(_p, _lp, True)
_n = _DoorN(); _n.x, _n.y, _n.ang = _lp.x + 200.0, _lp.y, 3.14159
_g.active = [_n]
_g.check_lamp_traces(0.25)
assert 0 < _n.suspicion < 1.0 and _n.state == 'calm'
for _ in range(12):
    _g.check_lamp_traces(0.25)
assert _n.state == 'search' and _n.goal == (_lp.x, _lp.y)
assert _n.search_t == D.BAL['lamp_search_s']
assert 'LAMPE AUS!' in _g.floats
# Finder aus der Naehe schaltet wieder ein, Spur weg.
_n.x = _lp.x + 40.0
_g.check_lamp_traces(0.25)
assert not _lp.lamp_off and _g.lamp_traces == {}
assert 'LAMPE WIEDER AN!' in _g.floats
assert GM.light_label(_g.light_exposure(_lp.x, _lp.y)) == 'Hell'
# Gegenfaelle: Zivilist, Schlaf und Ruecken bemerken nichts.
for _mut in ('civil', 'sleep', 'back'):
    _g, _lp = _lamp_game(); _g.switch_lamp(_LampP(), _lp, True)
    _n = _DoorN(); _n.x, _n.y, _n.ang = _lp.x + 200.0, _lp.y, 3.14159
    if _mut == 'civil': _n.faction = 'civil'
    if _mut == 'sleep': _n.sleep = 5.0
    if _mut == 'back': _n.ang = 0.0
    _g.active = [_n]
    for _ in range(12):
        _g.check_lamp_traces(0.25)
    assert _n.state == 'calm' and _n.suspicion == 0.0, _mut
    assert _lp.lamp_off
# Zerbrochen: Glas-Knall sucht, bleibt dunkel, kein Wiedereinschalten.
_g, _lp = _lamp_game('neon_sign'); _p = _LampP()
_g.hurt_prop(_lp, D.BAL['neon_hp'], _p, cause='laut')
assert _lp.dead and _lp.lamp_off and not _g.lights_static
assert _g.noises == [(D.BAL['lamp_break_noise'], False)], _g.noises
assert _g.lamp_traces[id(_lp)]['kind'] == 'broken'
assert 'LICHT AUS!' in _g.floats
assert not _g.switch_lamp(_p, _lp, False)
_n = _DoorN(); _n.x, _n.y, _n.ang = _lp.x + 200.0, _lp.y, 3.14159
_g.active = [_n]
for _ in range(12):
    _g.check_lamp_traces(0.25)
assert _n.state == 'search' and 'LAMPE ZERBROCHEN!' in _g.floats
_n.x = _lp.x + 30.0
_g.check_lamp_traces(0.25)
assert _lp.dead and id(_lp) in _g.lamp_traces   # bleibt dunkel
# EMP legt Lampe zeitweise lahm wie Kamera/Geschuetz.
_g, _lp = _lamp_game()
_g.ring = lambda *a, **k: None
_g.light_flash = lambda *a, **k: None
_g.unlock_doors = lambda x, y, r: 0
_hit = _g.emp(_lp.x, _lp.y, _LampP())
assert _lp.disabled > 0 and _hit['props'] == 1
_g.reveal_lights = []; _g._reveal_ver += 1   # EMP-Blitz ist vorbei
assert GM.light_label(_g.light_exposure(_lp.x, _lp.y)) == 'Dunkel'
# Verdrahtung an den echten Quellen.
_gsrc = open('game.py', encoding='utf-8').read()
assert 'def switch_lamp' in _gsrc and 'def check_lamp_traces' in _gsrc
assert 'self.check_lamp_traces(dt)' in _gsrc
assert "getattr(prop, 'lamp_off', False)" in _gsrc
assert 'lamp_switch_hold' in open('data.py', encoding='utf-8').read()
assert 'Lampen ehrlich' in open('LIESMICH.txt', encoding='utf-8').read()

# Kamera-Neigung ehrlich: Lochkamera Draufsicht -> leicht 3D (tilt.py)
import tilt as _TI
# Draufsicht ist Identitaet, Fokus bleibt, Ferne schrumpft, Nahe waechst.
assert _TI.project(100, 200, 948, 533, 0.0) == (100.0, 200.0)
_fx, _fy = _TI.project(474, 0.56 * 533, 948, 533, 1.0)
assert abs(_fx - 474) < 0.01 and abs(_fy - 0.56 * 533) < 0.01
assert _TI.scale_at(40, 533, 1.0) < 0.9 < _TI.scale_at(500, 533, 1.0)
assert _TI.scale_at(40, 533, 0.45) < 1.0 < _TI.scale_at(500, 533, 0.45)
# Horizont: oben entsteht Skyline-Zone, unten fuellt der Boden.
assert _TI.horizon_y(533, 1.0) > 60 and _TI.horizon_y(533, 0.0) == 0.0
assert _TI.project(474, 533, 948, 533, 1.0)[1] > 500
# Hoehe schiebt nach oben, mehr Neigung = mehr Wirkung.
assert _TI.project(474, 300, 948, 533, 1.0, height=100)[1] < _TI.project(474, 300, 948, 533, 1.0)[1] - 20
assert _TI.facade_extra(100, 0.0) == 0.0 and abs(_TI.facade_extra(100, 1.0) - 115.0) < 0.01
# Inverse ist echt: Rundreise Boden -> Bild -> Boden.
for _t in (0.25, 0.45, 0.7, 1.0):
    for _pt in ((100, 120), (474, 300), (800, 480), (300, 520)):
        _sx, _sy = _TI.project(_pt[0], _pt[1], 948, 533, _t)
        _bx, _by = _TI.unproject(_sx, _sy, 948, 533, _t)
        assert abs(_bx - _pt[0]) < 0.6 and abs(_by - _pt[1]) < 0.6, (_t, _pt, _bx, _by)
# Grenzen/NaN ehrlich, Stufen und Namen eine Quelle.
assert _TI.clamp_tilt(float('nan')) == _TI.TILT_DEFAULT
assert _TI.clamp_tilt(9) == 1.0 and _TI.clamp_tilt(-9) == 0.0
assert _TI.tilt_step(0.55, 1) == 0.8 and _TI.tilt_step(0.55, -1) == 0.3
assert _TI.tilt_name(0.0) == 'Draufsicht' and _TI.tilt_name(1.0) == 'Fernsicht'
assert 55 <= _TI.building_height(3, 4, 8) <= 165
# Easing ohne Ueberschwingen.
_e = 0.0
for _ in range(240):
    _e = _TI.ease(_e, 1.0, 1 / 60)
    assert _e <= 1.0
assert _e == 1.0
# Software-Warp: Horizont ist Skyline (kein Schwarz), Boden bleibt Boden.
_src = pygame.Surface((640, 360)); _src.fill((60, 80, 60))
_dst = pygame.Surface((640, 360))
_TI.warp_surface(_src, _dst, 1.0)
assert _dst.get_at((320, 4))[:3] != (0, 0, 0)
assert _dst.get_at((320, 340))[1] > 40
_dst2 = pygame.Surface((640, 360)); _TI.warp_surface(_src, _dst2, 0.0)
assert _dst2.get_at((320, 4))[:3] == (60, 80, 60)
# Einstellung + Option + Eingabe verdrahtet.
_SE.set('cam_tilt', 0.55); assert _SE.get('cam_tilt') == 0.55
_SE.set('cam_tilt', True); assert _SE.get('cam_tilt') == 0.55
_SE.set('cam_tilt', 7); assert _SE.get('cam_tilt') == 1.0
_pmT = _UI.PauseMenu(); assert 'Kamera-Neigung' in _pmT.opt.entries[51]
_pmT._opt_change(51, -1); assert _SE.get('cam_tilt') == 0.8
_SE.set('cam_tilt', 0.55)
_gsrc = open('game.py', encoding='utf-8').read()
assert 'tilt_t' in _gsrc and 'draw_facade' in _gsrc and 'proj_ui' in _gsrc
assert 'u_tilt' in open('fx.py', encoding='utf-8').read()
assert 'tilt_up' in open('inputs.py', encoding='utf-8').read()
assert 'Kamera-Neigung' in open('LIESMICH.txt', encoding='utf-8').read()
assert any('Kamera-Neigung' in t for t in D.TIPS)


# Stadtform ehrlich: Motive je Ebene, Ecken, Vorplaetze, Raum-Inlays.
import stadtform as _SF
import levelgen as _LG
import const as _C
_motifs = [_SF.motif(f)[0] for f in range(1, 11)]
assert len(set(_motifs)) == 10, _motifs
for _f in range(1, 11):
    _shapes = _SF.shapes(_f, 60, 46, (24, 18, 14, 11), (4.5, 23.5), (55.5, 4.5))
    assert len(_shapes) >= 3
    for _s in _shapes:
        assert _s['motif'] == _motifs[_f - 1] and _s['width'] > 0
        assert all(1.2 <= x <= 58.8 and 1.2 <= y <= 44.8 for x, y in _s['points'])
        assert _SF.edge_cells(_s, step=3.4)
for _kind in ('home', 'bar', 'shop', 'office', 'lab', 'vault', 'factory', 'hideout', 'arena'):
    _ins = _SF.room_inlay({'kind': _kind, 'rect': (5, 5, 9, 7)})
    assert _ins['kind'] and 0 < _ins['strength'] <= 1 and _ins['rx'] > 0
for _f in (1, 3, 7, 9, 10):
    _L = _LG.generate(_f, 4242)
    assert _L['stadtform_motif'] == _motifs[_f - 1] and len(_L['stadtform']) >= 3
    assert len(_L['notches']) >= 2, (_f, _L['notches'])
    assert len(_L['entrances']) >= 5
    assert sum(1 for _p in _L['props'] if _p['tag'] == 'stadtform') >= 12
    for _n in _L['notches']:
        _x, _y = _n['cell']
        assert _L['tiles'][_y][_x] in _C.OUTDOOR_TILES
    for _e in _L['entrances']:
        _x, _y = _e['pos']
        assert _L['tiles'][_y][_x] in (_C.T_DOOR, _C.T_DOOR_LOCKED)
_gsrc = open('game.py', encoding='utf-8').read()
assert 'def draw_stadtform' in _gsrc and 'self.draw_stadtform(v)' in _gsrc
assert 'chamfer_corners' in open('levelgen.py', encoding='utf-8').read()
assert 'Handdesign statt Blockraster' in open('LIESMICH.txt', encoding='utf-8').read()
# Handdesign ehrlich: festes Skelett je Ebene, Achse/Schleife/Ruhe/Entdeckung,
# Jahreszeiten 1+8/9/10 Winter, Palette je Ebene verschieden.
_seasons = [_SF.composition(f)['season'] for f in range(1, 11)]
assert _seasons == ['winter','spring','summer','autumn','spring','summer','autumn','winter','winter','winter'], _seasons
assert len({_SF.composition(f)['palette'] for f in range(1, 11)}) == 10
for _f in range(1, 11):
    _a, _b = _LG.generate(_f, 11), _LG.generate(_f, 99)
    assert (_a['w'], _a['h']) == (_b['w'], _b['h']), _f  # Skelett fest, kein Zufalls-Layout
    _layers = {sh.get('layer') for sh in _a['stadtform']}
    assert {'axis','flank','loop','quiet','discovery','cover','sight','negative'} <= _layers, (_f, _layers)
    assert _a['handdesign']['season'] == _seasons[_f - 1]
    # Achse/Flanke sind echte Strassenrouten: Punkte fast alle Aussenboden,
    # Flanke weicht echt von der Hauptachse ab (zweiter Weg, kein Duplikat).
    for _lay in ('axis', 'flank'):
        _pts = [pt for sh in _a['stadtform'] if sh.get('layer') == _lay for pt in sh['points']]
        _out = sum(1 for x, y in _pts if _a['tiles'][int(y)][int(x)] in _C.OUTDOOR_TILES or _a['tiles'][int(y)][int(x)] in _C.FLOOR_TILES)
        assert _pts and _out / len(_pts) >= 0.9, (_f, _lay, _out, len(_pts))
    assert _a['hand_routes']['main'] > 4 and _a['hand_routes']['flank_far'] >= 3, (_f, _a['hand_routes'])
    assert len(_a['stadtform']) <= 26, (_f, len(_a['stadtform']))  # kein Linien-Spam

print('NACHT OK')
