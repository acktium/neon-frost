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
import persist

T = C.TILE

def soft_mult(values, cap):
    """Viele Stadt-Systeme multiplizieren denselben Kanal (Preis/Trace/RAM/
    Drain/Stille/Geruecht). Ungebremst wuerden 57 Systeme Heilung, RAM oder
    Kaelte absurd machen (W-09/W-10: nie unfair, nie trivial). Log-Summe mit
    tanh-Saettigung: eine Wirkung bleibt fast gleich, viele gleichgerichtete
    naehern sich weich der Grenze cap bzw. 1/cap, Gegenwirkungen heben sich
    ehrlich auf. Reihenfolge egal, kein System wird geloescht."""
    s = 0.0
    for v in values:
        try:
            v = float(v)
        except (TypeError, ValueError):
            continue
        if v > 0:
            s += math.log(v)
    k = math.log(max(1.01, float(cap)))
    return math.exp(k * math.tanh(s / k))

def soft_sum(values, cap):
    """Wie soft_mult fuer additive Kanaele (Rast-Waerme): kleine Beitraege
    zaehlen fast voll, die Summe saettigt weich bei +/-cap statt zu kippen."""
    s = 0.0
    for v in values:
        try:
            s += float(v)
        except (TypeError, ValueError):
            continue
    cap = max(1.0, float(cap))
    return cap * math.tanh(s / cap)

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

# Handdesignte Level-Identitaet: jedes Level unique, kein Blocklayout-Gefuehl.
FLOOR_IDENTITY = {
 1: ('Die Gasse', 'Schiefer Baum am Ende', 'Enge Gassen, erste Wärme-Orte, Winteranfang der Reise.'),
 2: ('Der Block', 'Marktplatz in der Mitte', 'Frühling: Regen spiegelt Neon, Bewohner öffnen Läden.'),
 3: ('Der Markt', 'Neon-Basar', 'Sommerfest: Stände, Musik, Händlerpreise reagieren auf Ruf.'),
 4: ('Die Arkaden', 'Überdachte Gänge', 'Herbstnebel: Arkaden schützen vor Sicht und Kälte.'),
 5: ('Die Kais', 'Frosthafen-Wasser', 'Frühling am Wasser: Kais, Container-Deckung, Drohnenrouten.'),
 6: ('Das Trockendock', 'Krampus-Arena im Dock', 'Sommerhitze im Dock: Schatten und Wasser sind Ressourcen.'),
 7: ('Die Plaza', 'Große Plaza', 'Herbstmarkt: offene Fläche, News-Displays, Gerüchte wandern schnell.'),
 8: ('Der Campus', 'Konzern-Campus', 'Winter kehrt zurück: Kameras, Gegenhack, kalte Glasfassaden.'),
 9: ('Der Eingang', 'Vorplatz des Nordpol-Towers', 'Winter: Glasfront und Tor in die Lobby, Wärme nur für Artige.'),
 10: ('Die Spitze', 'Im Tower', 'Winter drinnen: kein Himmel, Wand-News, Entscheidung über die Stadt.'),
}

PSYCHO_PEOPLE = (
    ('Mara, Ex-Sanitäterin', 'Sie hat Wunden genäht, bis ihre Hände nicht mehr aufhörten.'),
    ('Viktor, Ex-Polizist', 'Er jagt noch immer Verbrecher. Nur weiss er nicht mehr, wer das ist.'),
    ('Juno, Straßenmusikerin', 'Ihre Implantate spielen weiter, auch wenn sie schreit.'),
    ('Silas, Hafenarbeiter', 'Er hat Krane mit bloßen Händen gestoppt. Danach ihn niemand.'),
    ('Noa, Klinik-Technikerin', 'Sie kennt jeden Herzschlag der Stadt. Und jeden Stillstand.'),
    ('Rex, Arena-Kämpfer', 'Die Menge hat ihn geliebt. Das hat ihn zerstoert.'),
)
# Gesichter des Stadtgedaechtnisses: drei benannte Bewohner je Viertel, die sich
# ueber Durchgaenge erinnern (gesehen/geholfen/Angst). Sie sind keine Questgeber
# mit Ausrufezeichen, sondern Alltag: Tee, Werkstatt, Klinik, Hafen, Campus.
# Ihre Stimmung faerbt Barks, News und kleine Gesten - Ruf bleibt verdient,
# ein Gesicht macht ihn persoenlich statt nur eine Zahl am Viertel.
RESIDENTS = {
 0: (('Mina, Tee-Stand', 'Tee für kalte Hände. Eure kenne ich.', (255, 205, 150)),
     ('Oskar, Hausmeister', 'Heizung läuft wieder. Fragt nicht, wie.', (170, 220, 255)),
     ('Ruth, Nachtapotheke', 'Verband oder nur Wärme? Beides geht.', (190, 255, 210))),
 1: (('Jae, Neon-Werkstatt', 'Eure Schilder flackern weniger, seit ihr da wart.', (255, 120, 220)),
     ('Pia, Marktstand', 'Frische Ware. Für Freunde wird es günstiger.', (255, 220, 150)),
     ('Tomas, Straßenmusik', 'Ich spiele leiser, wenn Streifen kommen.', (150, 230, 255))),
 2: (('Sven, Kranführer', 'Der Hafen vergisst nichts. Ich auch nicht.', (255, 190, 110)),
     ('Aya, Fährfrau', 'Bei Nebel fahre ich nur für Leute, die ich kenne.', (140, 230, 220)),
     ('Bruno, Dock-Küche', 'Suppe ist fertig. Setzt euch kurz.', (255, 210, 160))),
 3: (('Lena, Klinik-Technik', 'Eure Herzschläge sind ruhiger als früher.', (190, 225, 255)),
     ('Ivo, Campus-Pförtner', 'Kameras sehen viel. Ich entscheide, was ich melde.', (220, 230, 255)),
     ('Noor, Archiv', 'Akten lügen. Menschen manchmal weniger.', (200, 255, 230))),
 4: (('Vera, Tower-Kantine', 'Oben gibt es Wärme nur für Artige. Hier unten auch für euch.', (255, 170, 140)),
     ('Kian, Aufzugwart', 'Der Tower atmet. Hört ihr es?', (255, 220, 170)),
     ('Marta, Glasreinigung', 'Von oben sieht die Stadt kleiner aus. Und trauriger.', (180, 215, 255))),
}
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
# Waerme: die Stadt ist kalt, Waerme ist Ressource UND Erzaehlung (N.I.K.O.L.A.U.S.
# verteilt sie nur an 'Artige'). 0..100 je Bruder. Kaelte zehrt je Jahreszeit/
# Wetter, Tee-Orte/Markt/Innen/Brudernaehe waermen. Wirkung klein, nie toedlich:
# warm = Faehigkeit laedt schneller, kalt = etwas langsamer, erfroren = deutlich
# langsamer + Zittern. Kein HP-Schaden (fair, W-09), aber echter Druck, warme
# Orte zu suchen - und Geruecht/Ruf oeffnen Tee, Angst schliesst ihn.
WAERME_DRAIN = {'winter': 0.28, 'autumn': 0.16, 'spring': 0.08, 'summer': 0.0}
WAERME_STUFEN = ((70, 'warm'), (40, 'kuehl'), (18, 'kalt'), (0, 'erfroren'))
def waerme_stufe(v):
    for grenze, name in WAERME_STUFEN:
        if v >= grenze:
            return name
    return 'erfroren'
def waerme_mult(v):
    # (tempo, faehigkeits-ladung) - bewusst sanft, stapelt nicht mit Chill ins Unfaire
    return {'warm': (1.0, 1.18), 'kuehl': (1.0, 1.0), 'kalt': (0.94, 0.9),
            'erfroren': (0.86, 0.78)}[waerme_stufe(v)]
WAERME_LABEL = {'warm': 'warm', 'kuehl': 'kühl', 'kalt': 'kalt', 'erfroren': 'erfroren'}
def waerme_hud(v, rate=0.0, quelle='', stadt=None):
    """Ehrliche Waerme-Anzeige statt 3-px-Balken ohne Wert: Stufe, Trend,
    Sekunden bis zur naechsten Stufe bei aktueller Rate, echte Wirkung in
    Prozent (aus waerme_mult, nicht geraten) und die gemeinsame Stadt-Waerme,
    die zusaetzlich RAM/Tempo/Geraeusch traegt. NaN/Inf wird nie angezeigt."""
    try:
        v = float(v)
    except Exception:
        v = 82.0
    if not math.isfinite(v):
        v = 82.0
    v = max(0.0, min(100.0, v))
    try:
        rate = float(rate or 0.0)
    except Exception:
        rate = 0.0
    if not math.isfinite(rate):
        rate = 0.0
    stufe = waerme_stufe(v)
    tempo, cdr = waerme_mult(v)
    trend = 1 if rate > 0.05 else -1 if rate < -0.05 else 0
    next_label, next_s = None, None
    if trend > 0:
        for grenze, name in ((18.0, 'kalt'), (40.0, 'kühl'), (70.0, 'warm')):
            if v < grenze:
                next_label, next_s = name, int(math.ceil((grenze - v) / rate))
                break
    elif trend < 0:
        for grenze, name in ((70.0, 'kühl'), (40.0, 'kalt'), (18.0, 'erfroren')):
            if v >= grenze:
                next_label = name
                next_s = int(math.ceil(max(0.0, v - grenze) / -rate))
                break
    stadt_v = None
    if stadt is not None:
        try:
            stadt_v = float(stadt)
        except Exception:
            stadt_v = None
        if stadt_v is not None and not math.isfinite(stadt_v):
            stadt_v = None
        if stadt_v is not None:
            stadt_v = int(max(0.0, min(100.0, stadt_v)))
    return {'value': int(v), 'frac': v / 100.0, 'stufe': stufe,
            'label': WAERME_LABEL[stufe], 'trend': trend,
            'next_label': next_label, 'next_s': next_s,
            'tempo_pct': int(round((tempo - 1.0) * 100)),
            'cdr_pct': int(round((cdr - 1.0) * 100)),
            'quelle': str(quelle or '') if trend > 0 else '',
            'stadt': stadt_v}
# Stadtpuls: die Stadt hat einen Tagesrhythmus, kein Dauerzustand. Vier ruhige
# Phasen je Ebene (240 s Zyklus, Versatz je Ebene/Viertel): Alltag oeffnet
# Maerkte, Schichtwechsel fuellt Strassen und senkt Preise, Blaue Stunde macht
# Geruechte/News lauter und Waerme-Orte wichtiger, Nachtwache macht Streifen
# und Gegenhack wachsamer, dafuer laedt RAM schneller und Strassen leeren sich.
# Alles klein, lesbar, nie Tempo/Kugelhagel (W-10): Spieler koennen warten,
# einkaufen, schleichen oder hacken, je nachdem was die Phase belohnt.
PULSE_PHASES = (
    {'name': 'Alltag', 'dur': 75, 'price': 1.0, 'patrol': 1.0, 'ram': 1.0,
     'drain': 1.0, 'col': (170, 220, 255),
     'desc': 'Märkte offen, Routinen laufen, Preise normal.',
     'bark': 'Markt ist offen. Tee, Brot, keine Fragen.'},
    {'name': 'Schichtwechsel', 'dur': 45, 'price': 0.94, 'patrol': 1.25, 'ram': 1.0,
     'drain': 0.9, 'col': (255, 220, 150),
     'desc': 'Straßen voll, Händler senken Preise, Streifen kommen seltener durch.',
     'bark': 'Schichtwechsel. Alle wollen nur nach Hause.'},
    {'name': 'Blaue Stunde', 'dur': 60, 'price': 1.03, 'patrol': 0.9, 'ram': 1.15,
     'drain': 1.15, 'col': (150, 180, 255),
     'desc': 'Gerüchte und News sind lauter, Kälte zieht an, Netz ist klarer.',
     'bark': 'Blaue Stunde. Man erzählt sich Geschichten.'},
    {'name': 'Nachtwache', 'dur': 60, 'price': 1.06, 'patrol': 0.75, 'ram': 1.3,
     'drain': 1.25, 'col': (255, 160, 140),
     'desc': 'Straßen leer, Streifen wachsam, RAM lädt schnell, Kälte am stärksten.',
     'bark': 'Nachtwache. Läden zu, Augen offen.'},
)
PULSE_CYCLE = sum(p['dur'] for p in PULSE_PHASES)
def pulse_at(t, offset=0.0):
    """(index, phase, rest_sekunden) fuer Zeitpunkt t im Stadtpuls-Zyklus."""
    x = (float(t) + float(offset)) % PULSE_CYCLE
    for i, p in enumerate(PULSE_PHASES):
        if x < p['dur']:
            return i, p, p['dur'] - x
        x -= p['dur']
    return 0, PULSE_PHASES[0], PULSE_PHASES[0]['dur']
_cache = {}


def _txt(s, size=12, col=(255, 255, 255)):
    import game as GM
    return GM.text_surf(s, size, col)


def _fresh_district():
    return {'ruf': 0, 'gerettet': 0, 'verloren': 0, 'chaos': 0,
            'festung_genommen': 0, 'festung_offen': 0, 'psycho_chaos': 0,
            'geruecht': 0.0, 'geruecht_art': '',
            'versorgung': 50, 'hoffnung': 50, 'sicherheit': 50,
            'route': '', 'route_staerke': 0, 'stadt_schuld': 0,
            'netz': 50, 'propaganda': 50,
            'versprechen_art': '', 'versprechen_frist': 0, 'versprechen_gesicht': '',
            'projekt_art': '', 'projekt_fortschritt': 0, 'projekt_fertig': 0,
            'verrat_ebene': 0, 'zuflucht_vorrat': 0, 'werkstatt': 50,
            'klinik': 50, 'radio_netz': 50, 'waermestuben': 50,
            'garten': 50, 'saatgut': 2, 'wachstum': 0,
            'archiv': 50, 'namen': 0, 'namen_gesendet': 0,
            'wasser': 50, 'brunnen': 2, 'schulweg': 50,
            'bibliothek': 50, 'buecher': 0,
            'nachtbus': 50, 'fahrkarten': 2, 'tauschregal': 50,
            'werkzeuge': 1, 'chor': 50, 'lieder': 0,
            'botennetz': 50, 'pakete': 1, 'kueche': 50, 'mahlzeiten': 0,
            'kleiderkammer': 50, 'maentel': 1,
            'fotolabor': 50, 'beweise': 1, 'brandwache': 50,
            'loeschmittel': 1, 'tierstation': 50, 'tiere': 1,
            'schlafsaal': 50, 'betten': 1, 'lastenrad': 50,
            'raeder': 1, 'kuehlkette': 50, 'medizin': 1,
            'speicher': 50, 'ladungen': 1, 'daecher': 50,
            'material': 1, 'rechtsberatung': 50, 'faelle': 1,
            'flurpaten': 50, 'schluessel': 1, 'dolmetschen': 50,
            'sprachen': 1, 'pflegekreis': 50, 'besuche': 1,
            'waschkueche': 50, 'seife': 1, 'mobilitaet': 50,
            'teile': 1, 'jugendraum': 50, 'spiele': 1,
            'trauerkreis': 50, 'kerzen': 1, 'telefonkette': 50,
            'anrufe': 1, 'energieberatung': 50, 'daemmung': 1,
            'kinderbetreuung': 50, 'betreuungsplaetze': 1,
            'schuldnerberatung': 50, 'schuldenplaene': 1,
            'krisenraum': 50, 'ruheplaetze': 1,
            'offline_raum': 50, 'funkstille': 1,
            'daten_nachlass': 50, 'nachlassbriefe': 1,
            'prothesen_werkstatt': 50, 'prothesenteile': 1,
            'hebammen_netz': 50, 'geburtskoffer': 1,
            'harm_reduction': 50, 'schutzpakete': 1,
            'entlassungs_netz': 50, 'besuchspakete': 1,
            'zeitbank': 50, 'zeitguthaben': 1,
            'begleit_netz': 50, 'begleitpaare': 1,
            'nachtapotheke': 50, 'notfallbeutel': 1,
            'schattenraeume': 50, 'schattenplaetze': 1,
            'stille_alarme': 50, 'lichtsignale': 1,
            'hygiene_depot': 50, 'wuerdepakete': 1}


# Geruechte: schneller als Ruf, wandern zwischen Vierteln, verblassen langsam.
# Wert -5..5 (Vorzeichen = Stimmung), Art = letzte grosse Geschichte.
RUMOR_ART = {'gerettet': 'helfer', 'festung_genommen': 'festung',
             'verloren': 'angst', 'chaos': 'angst', 'psycho_chaos': 'psycho',
             'festung_offen': 'angst'}
RUMOR_BARKS_POS = ('Ihr seid die Brüder, oder? Danke für neulich.',
                   'Man erzählt sich Gutes über euch. Tee geht aufs Haus.',
                   'Meine Schwester sagt, ihr habt die Festung geknackt.')
RUMOR_BARKS_NEG = ('Bitte... wir wollen keinen Ärger.',
                   'Man sagt, wo ihr auftaucht, brennt es.',
                   'Nicht näher. Ich habe Familie.')


# Echo-Orte: grosse Taten hinterlassen einen Ort im Viertel-Gedaechtnis
# (Kerzen vor der Klinik, vernagelte Tuer, befreites Tor). Ein Echo ist
# staerker als ein Geruecht, aber nicht ewig: es verblasst je Ebene und eine
# Gegentat schreibt es um. Wirkung klein/lesbar: Preise, Patrouillen-Takt,
# Rast-Waerme, Plakat/Toast/News - nie Kampfwerte, nie unfair (W-09/W-10).
ECHO_ART = {'gerettet': ('kerzen', 1), 'festung_genommen': ('tor', 2),
            'verloren': ('trauer', -1), 'chaos': ('brand', -1),
            'psycho_chaos': ('warnung', -2), 'festung_offen': ('tor_zu', -1)}
ECHO_TEXT = {
    'kerzen': ('Kerzen vor der Klinik', 'Jemand stellt hier Kerzen auf, seit ihr geholfen habt.'),
    'tor': ('Befreites Tor', 'Das Festungstor steht offen. Kinder spielen, wo Wachen standen.'),
    'trauer': ('Blumen an der Mauer', 'Hier ist jemand verloren gegangen. Die Stadt vergisst das nicht.'),
    'brand': ('Vernagelte Tür', 'Brandspuren und Bretter: Hier war Chaos, und alle wissen es.'),
    'warnung': ('Psycho-Warnung', 'Warnschilder und leere Straßen: Der Cyberpsycho ist noch Gesprächsthema.'),
    'tor_zu': ('Verschlossenes Tor', 'Die Festung hält weiter. Man senkt den Blick, wenn man vorbeigeht.'),
}

# Versorgungsrouten: Taten oeffnen oder blockieren die Wege, auf denen Tee,
# Brot und Medizin ins Viertel kommen. Route ist staerker als ein Geruecht,
# aber kuerzer als ein Echo (2 Ebenen). Blockiert + guter Ruf wird Schmuggel:
# Freunde bringen trotzdem was durch, teurer und unter Streifen-Augen.
ROUTE_ART = {'festung_genommen': 'offen', 'gerettet': 'hilfe',
             'chaos': 'blockiert', 'psycho_chaos': 'blockiert',
             'festung_offen': 'blockiert', 'verloren': 'blockiert'}
ROUTE_TEXT = {
    'offen': ('Versorgungsweg offen', 'Lastenräder rollen wieder. Tee und Brot kommen an.'),
    'hilfe': ('Nachbarschaftshilfe', 'Nachbarn teilen, was da ist. Niemand bleibt ganz kalt.'),
    'blockiert': ('Versorgung blockiert', 'Straßen zu, Läden leer. Nur stille Orte helfen noch.'),
    'schmuggel': ('Schmuggelweg', 'Freunde bringen Tee durch Hintergassen. Teuer, aber warm.'),
}
# Stadt-Schulden: positiv = die Stadt schuldet den Bruedern was (Hilfe, Festung),
# negativ = die Brueder schulden der Stadt was (Chaos, Verluste). Eingeloest
# wird sichtbar am Ebenenstart; abgetragen wird durch Taten und stille Momente,
# nie durch Credits allein - Wiedergutmachung ist Verhalten, kein Kauf.
SCHULD_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': -1,
                'chaos': -1, 'psycho_chaos': -2, 'festung_offen': -1}
# Energie-Netz: N.I.K.O.L.A.U.S. verteilt Strom/Waerme an 'Artige'. Festung
# fallen = Netz zurueck ans Viertel (Heizung, Tee, RAM, guenstiger); Chaos/
# Psycho = Leitungen kaputt (kalt, teuer, Streifen mit Notstrom). Drift zur
# Mitte, starke Netze helfen Nachbarn - Infrastruktur ist Stadtgedaechtnis.
NETZ_DELTA = {'gerettet': 4, 'festung_genommen': 12, 'verloren': -4,
              'chaos': -10, 'psycho_chaos': -12, 'festung_offen': -8}
# Konzern-Propaganda: Tower-News verdreht Taten. Chaos fuettert sie, Hilfe
# und Festungsfall widerlegen sie sichtbar. Hohe Propaganda macht Preise/
# Streifen/Trace schlechter und Geruechte negativer; niedrige laesst Wahrheit
# schneller wandern. Gegenmittel sind Taten, keine Credits.
PROPAGANDA_DELTA = {'gerettet': -6, 'festung_genommen': -12, 'verloren': 5,
                    'chaos': 9, 'psycho_chaos': 11, 'festung_offen': 7}
# Versprechen an ein Gesicht: persoenlich, mit Frist (2 Ebenen). Entsteht nur
# bei verdientem Vertrauen (Freund-Gesicht oder Ruf>=2), Art folgt der
# groessten Not des Viertels. Erfuellt durch Rettung/Festung; gebrochen durch
# Fristablauf oder Chaos. Wirkung: Schuld, Geruecht, Gesicht, Waerme-Geste.
VERSPRECHEN_TEXT = {
    'versorgung': 'Bringt Versorgung zurück ins Viertel',
    'hoffnung': 'Gebt dem Viertel einen Grund zu hoffen',
    'sicherheit': 'Macht die Straßen wieder sicher',
    'waerme': 'Sorgt dafür, dass hier niemand erfriert',
}
# Reparatur-Projekte: ein langfristiges Bauvorhaben je Viertel, gewaehlt nach
# groesster Not. Taten bauen mit (Rettung/Festung), Chaos reisst ab. Ab 50%
# wirkt es schon halb, bei 100% dauerhaft auf Netz/Versorgung/Sicherheit/
# Hoffnung - und der Tower sieht es (Tower-Blick steigt). Kein Kauf, nur Taten.
PROJEKT = {
    'heizhaus': ('Heizhaus reparieren', 'Rohre, Ventile, ein Kessel, der wieder singt.'),
    'markt': ('Markthalle öffnen', 'Dach, Stände, Lastenräder: Versorgung für alle.'),
    'laternen': ('Laternen-Netz anzünden', 'Licht gegen Angst. Streifen meiden helle Straßen.'),
    'plaza': ('Plaza begrünen', 'Baum, Bänke, Kerzen: ein Ort, der Hoffnung trägt.'),
}
PROJEKT_DELTA = {'gerettet': 25, 'festung_genommen': 45, 'verloren': -10,
                 'chaos': -20, 'psycho_chaos': -25, 'festung_offen': -15}
PROJEKT_BONUS = {'heizhaus': {'netz': 18, 'versorgung': 6},
                 'markt': {'versorgung': 18, 'hoffnung': 6},
                 'laternen': {'sicherheit': 18, 'propaganda': -8},
                 'plaza': {'hoffnung': 18, 'versorgung': 4}}
# Tower-Blick: N.I.K.O.L.A.U.S. Aufmerksamkeit, global ueber alle Viertel.
# Festung/Hilfe macht sichtbar, Chaos macht gefaehrlich, stille Momente und
# ein starkes Warnnetz verstecken die Brueder. Drift zur Mitte je Ebene.
TOWER_DELTA = {'gerettet': 3, 'festung_genommen': 12, 'verloren': 2,
               'chaos': 8, 'psycho_chaos': 10, 'festung_offen': -3}
# Zuflucht der Brueder: Vorraete, die Gesichter/Nachbarn in Hinterzimmern
# verstecken. Hilfe fuellt, Chaos plueundert, Tower+Propaganda findet sie -
# ausser starkes Warnnetz versteckt sie. Verbrauch nur bei echter Not.
ZUFLUCHT_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': -1,
                  'chaos': -1, 'psycho_chaos': -2, 'festung_offen': -1}
# Werkstatt-Netz: Reparatur von Cyberware/Waffen/Heizungen. Hilfe bringt
# Teile/Vertrauen, Chaos zerstoert Laeden. RAM/Trace/Preis/Patrouille.
WERKSTATT_DELTA = {'gerettet': 6, 'festung_genommen': 12, 'verloren': -5,
                   'chaos': -10, 'psycho_chaos': -12, 'festung_offen': -7}
# Klinik-Netz: Sanitaeter, Nachtapotheke, Hinterzimmer-Aerzte. Hilfe bringt
# Personal/Medizin, Chaos vertreibt sie. Wirkung: Rast-/Stille-Heilung, Preise,
# Streifen (Sanis auf der Strasse). Tower-Jagd treibt Kliniken in den
# Untergrund: halbe Heilung, dafuer schwerer zu verfolgen. Blockierte Route
# halbiert Heilung, Schmuggelweg bringt Medizin trotzdem durch.
KLINIK_DELTA = {'gerettet': 6, 'festung_genommen': 12, 'verloren': -6,
                'chaos': -10, 'psycho_chaos': -12, 'festung_offen': -7}
# Piratenradio: Sender auf Daechern gegen Tower-News. Hilfe/Festung baut
# Sender, stehende Festung stoert (Jamming), Chaos zerstoert Antennen.
# Wirkung: Propaganda zerfaellt schneller, Geruechte wandern weiter, RAM/
# Trace/Preise. Tower-Blick >=85 stoert das Netz auf halbe Staerke.
RADIO_DELTA = {'gerettet': 5, 'festung_genommen': 11, 'verloren': -3,
               'chaos': -8, 'psycho_chaos': -10, 'festung_offen': -9}
# Waermestuben: Holzofen-Raeume, Tee-Kuechen, offene Keller. Unabhaengig vom
# Energie-Netz (Holz statt Strom): starkes Netz + dunkles Stromnetz = Oefen
# kompensieren die Kaelte. Tower+Propaganda raeumt offene Stuben aus, ausser
# ein starkes Warnnetz versteckt sie. Wirkung Drain/Tee/Rast/Preis/Streifen.
WAERMESTUBEN_DELTA = {'gerettet': 7, 'festung_genommen': 10, 'verloren': -5,
                      'chaos': -9, 'psycho_chaos': -11, 'festung_offen': -6}
# Saatgut/Gaerten: Zukunft, die man nicht kaufen kann. Gesichter verstecken
# Samen, Hilfe/Festung pflanzt und schuetzt Beete, Chaos zertrampelt, Psycho
# verseucht, stehende Festung beschlagnahmt. Wachstum folgt echter Jahreszeit
# und Wetterfront (Fruehling keimt, Sommer waechst/thirstet, Herbst erntet,
# Winter bewahrt Samen). Ernte fuellt Versorgung/Zuflucht/Schuld/Geruecht und
# gibt Saatgut zurueck - der Kreislauf ist das System, nicht ein Bonusbalken.
GARTEN_DELTA = {'gerettet': 6, 'festung_genommen': 10, 'verloren': -4,
                'chaos': -12, 'psycho_chaos': -16, 'festung_offen': -8}
SAATGUT_DELTA = {'gerettet': 1, 'festung_genommen': 1, 'verloren': 0,
                 'chaos': -1, 'psycho_chaos': -1, 'festung_offen': -1}
WACHSTUM_SAISON = {'winter': 0, 'spring': 35, 'summer': 45, 'autumn': 25}
# Archiv der Namen: Tower-News loescht Menschen aus Akten, Gesichter wie Noor
# schreiben sie zurueck. Hilfe/Festung bewahrt Namen, Verlust wird erinnert
# (Name bleibt, Archiv leidet), Chaos/Psycho verbrennt Akten, stehende Festung
# zensiert. Namen sind kein Loot: Piratenradio sendet sie erst, wenn genug
# neue bewahrt sind - dann zerfaellt Propaganda, Hoffnung steigt, aber der
# Tower hoert mit. Starkes Archiv macht Geruechte wahrer, Trace langsamer
# (falsche Akten), stille Momente heilen als Gedenken; verbranntes Archiv
# macht Tower-Luegen glaubwuerdiger. Zensur-Razzia wie bei Stuben/Gaerten,
# Warnnetz versteckt die Kisten.
ARCHIV_DELTA = {'gerettet': 6, 'festung_genommen': 11, 'verloren': -3,
                'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -8}
NAMEN_DELTA = {'gerettet': 2, 'festung_genommen': 3, 'verloren': 1,
               'chaos': -2, 'psycho_chaos': -3, 'festung_offen': -1}
# Wasser/Brunnen: Tower rationiert Wasser wie Waerme. Hilfe/Festung oeffnet
# Pumpen und Brunnen, Chaos bricht Rohre, Psycho verseucht, stehende Festung
# stellt ab. Brunnen-Reserve ist Notwasser (wie Zuflucht, aber fuer alle):
# Regen fuellt sie, Kaltfront friert Rohre ohne Netz/Waermestuben ein, Hitze
# macht Durst echt. Starkes Wasser traegt Klinik (Hygiene), Gaerten (Giessen),
# Tee und Rast; schwaches macht alles teurer und die Stadt muede. Nachbarn
# helfen per Piratenradio, wenn sie Ueberschuss haben - Wasser wandert.
WASSER_DELTA = {'gerettet': 6, 'festung_genommen': 11, 'verloren': -4,
                'chaos': -10, 'psycho_chaos': -14, 'festung_offen': -8}
BRUNNEN_DELTA = {'gerettet': 1, 'festung_genommen': 1, 'verloren': 0,
                 'chaos': -1, 'psycho_chaos': -1, 'festung_offen': -1}
# Schulweg/Kinder: Zukunft auf zwei Beinen, nie Kampfziel. Sichere Wege
# entstehen durch Hilfe, Laternen, Festungsfall und Bibliothek; Angst,
# Chaos und Tower-Einschuechterung leeren sie. Kinder grussen, warnen
# (kleines Warnnetz-Gefuehl ohne Mechanik-Klau), Hoffnung waechst, Streifen
# meiden belebte Schulwege, stille Momente zaehlen als Pausenhof-Frieden.
# Leere Schulwege sind das lauteste Zeichen, dass ein Viertel Angst hat.
SCHULWEG_DELTA = {'gerettet': 7, 'festung_genommen': 10, 'verloren': -6,
                  'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -7}
# Offene Bibliothek: Buecher statt Tower-Bildschirme. Hilfe sammelt Buecher,
# Festung befreit Lesesaele, Chaos verbrennt Regale, stehende Festung
# zensiert. Buecher sind Kreislauf wie Saatgut/Namen: ab 3 neuen Buechern
# und starkem Archiv/Radio wird ein Lesekreis daraus (Propaganda faellt,
# Schulweg und Hoffnung steigen, Tower hoert zu). Starke Bibliothek macht
# Geruechte wahrer, RAM klarer (Wissen), Trace langsamer (falsche Ausweise
# aus Papier), stille Momente tiefer. Wissen ist Stadtgedaechtnis mit Zukunft.
BIBLIOTHEK_DELTA = {'gerettet': 6, 'festung_genommen': 10, 'verloren': -3,
                    'chaos': -11, 'psycho_chaos': -12, 'festung_offen': -8}
BUECHER_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 0,
                 'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Nachtbus/Fahrdienst: Mobilitaet ist Freiheit. Busse bringen Menschen zu
# Klinik, Schulweg, Markt und Waermestuben; stehende Festung kontrolliert
# Haltestellen, Chaos blockiert Strassen. Fahrkarten sind Reserve wie
# Brunnen: bei blockierter Route oder Not faehrt der Bus trotzdem (Nachtfahrt
# bringt Versorgung/Medizin/Kinder durch), Tower sieht es. Starker Bus traegt
# Geruechte von Viertel zu Viertel und macht Streifen-Kontrollen seltener.
NACHTBUS_DELTA = {'gerettet': 6, 'festung_genommen': 11, 'verloren': -4,
                  'chaos': -10, 'psycho_chaos': -12, 'festung_offen': -8}
FAHRKARTEN_DELTA = {'gerettet': 1, 'festung_genommen': 1, 'verloren': 0,
                    'chaos': -1, 'psycho_chaos': -1, 'festung_offen': -1}
# Tauschregal/Leihladen: Teilen statt Kaufen. Hilfe fuellt Regale mit
# Werkzeug, Kleidung, Ersatzteilen; Chaos pluendert, Festung beschlagnahmt.
# Werkzeuge sind Kreislauf: ab 3 leiht das Viertel sie fuer Projekt/Werkstatt
# aus (Baufortschritt ohne Credits), Schuld sinkt durch Gegenseitigkeit.
# Starkes Regal macht Preise ehrlicher und Werkstatt/Klinik-Geraete heilbar.
TAUSCHREGAL_DELTA = {'gerettet': 7, 'festung_genommen': 10, 'verloren': -4,
                     'chaos': -11, 'psycho_chaos': -12, 'festung_offen': -8}
WERKZEUGE_DELTA = {'gerettet': 1, 'festung_genommen': 1, 'verloren': 0,
                   'chaos': -1, 'psycho_chaos': -2, 'festung_offen': -1}
# Chor/Musikraeume: Lieder gegen Tower-Bildschirme. Hilfe oeffnet Proberaeume,
# Festung befreit Saele, Chaos vertreibt Saenger, stehende Festung verbietet
# Versammlungen. Lieder sind Kreislauf: ab 3 + Radio/Fest/Trauer wird ein
# Konzert daraus (Propaganda faellt, Hoffnung/Geruecht steigen, Tower hoert
# zu). Starker Chor traegt stille Momente, Bibliothek und Schulweg.
CHOR_DELTA = {'gerettet': 6, 'festung_genommen': 10, 'verloren': -5,
              'chaos': -10, 'psycho_chaos': -13, 'festung_offen': -8}
LIEDER_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Botennetz: Fahrradkuriere und Hintergassen statt Tower-Post. Hilfe oeffnet
# Treffpunkte, Festung befreit Routen, Chaos jagt Boten, stehende Festung
# kontrolliert Taschen. Pakete sind Kreislauf: ab 3 + Not (Route blockiert,
# Klinik schwach, Versorgung knapp) wird eine Lieferung daraus (Versorgung/
# Klinik/Archiv/Hoffnung, Tower sieht es). Starke Boten tragen Geruechte
# schneller als Busse und machen Trace langsamer (falsche Spuren).
BOTENNETZ_DELTA = {'gerettet': 6, 'festung_genommen': 11, 'verloren': -4,
                   'chaos': -10, 'psycho_chaos': -12, 'festung_offen': -8}
PAKETE_DELTA = {'gerettet': 1, 'festung_genommen': 1, 'verloren': 0,
                'chaos': -1, 'psycho_chaos': -1, 'festung_offen': -1}
# Gemeinschaftskueche: Suppe statt Rationen. Hilfe fuellt Toepfe, Festung
# befreit Kantinen, Chaos kippt Kuechen, stehende Festung schliesst sie als
# 'Versammlung'. Mahlzeiten sind Kreislauf: ab 3 + Not (Versorgung knapp,
# Waermestuben schwach, Trauer) wird ein gemeinsames Essen daraus (Waerme/
# Zuflucht/Schuld/Geruecht, Tower hoert das Lachen). Starke Kueche senkt
# Kaelte-Drain und Preise, schwache macht Hunger teuer und muede.
KUECHE_DELTA = {'gerettet': 7, 'festung_genommen': 10, 'verloren': -5,
                'chaos': -11, 'psycho_chaos': -12, 'festung_offen': -7}
MAHLZEITEN_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 0,
                    'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Kleiderkammer: Maentel, Handschuhe, trockene Schuhe gegen Tower-Kaelte.
# Hilfe sortiert Spenden, Festung befreit Lager, Chaos pluendert, stehende
# Festung beschlagnahmt 'Uniformen'. Maentel sind Kreislauf: ab 3 + Kaelte/
# Schulweg-Not wird eine Ausgabe daraus (Schulweg/Hoffnung/Waermestuben,
# Tower sieht die Schlange). Starke Kammer senkt Drain spuerbar, schwache
# laesst Kinder und Alte frieren - sichtbar, nie Kampfwert.
KLEIDERKAMMER_DELTA = {'gerettet': 6, 'festung_genommen': 10, 'verloren': -5,
                       'chaos': -10, 'psycho_chaos': -12, 'festung_offen': -8}
MAENTEL_DELTA = {'gerettet': 1, 'festung_genommen': 1, 'verloren': 0,
                 'chaos': -1, 'psycho_chaos': -2, 'festung_offen': -1}
# Fotolabor/Beweisfotos: Tower-Kameras luegen, Gesichter fotografieren zurueck.
# Hilfe/Festung oeffnet Dunkelkammern, Chaos zerstoert Filme, stehende Festung
# beschlagnahmt Kameras. Beweise sind Kreislauf: ab 3 + Propaganda-Not wird
# eine Ausstellung daraus (Propaganda faellt, Archiv/Hoffnung steigen,
# Brandwache bekommt Brandfotos, Tower sieht die Bilder). Starkes Labor macht
# Geruechte wahrer, Trace langsamer (falsche Fotos), RAM klarer.
FOTOLABOR_DELTA = {'gerettet': 6, 'festung_genommen': 11, 'verloren': -3,
                   'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -8}
BEWEISE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                 'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Brandwache: Nachbarn mit Eimern, Loeschern und nassen Decken. Holzofen-
# Stuben, Kuechen und Archive brennen sonst zuerst. Hilfe/Festung ruestet
# Depots aus, Chaos legt Feuer, stehende Festung verbietet 'Milizen'.
# Loeschmittel ist Kreislauf: ab 3 + Feuer-Not wird ein Einsatz daraus
# (Sicherheit/Archiv/Kueche/Stuben gerettet, Tower sieht die Eimerkette).
# Wasser traegt die Wache, Fotos beweisen Brandstiftung.
BRANDWACHE_DELTA = {'gerettet': 7, 'festung_genommen': 10, 'verloren': -5,
                    'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -7}
LOESCHMITTEL_DELTA = {'gerettet': 1, 'festung_genommen': 1, 'verloren': 0,
                      'chaos': -1, 'psycho_chaos': -2, 'festung_offen': -1}
# Tierstation: Streuner, verletzte Tauben, alte Hunde. Kueche gibt Reste,
# Kinder vom Schulweg helfen, Tiere warnen vor Streifen und waermen im
# stillen Moment. Chaos vertreibt sie, stehende Festung 'raeumt' Strassen.
# Vermittlung ist Kreislauf: ab 3 Tieren + Not bekommen Gesichter Tiere
# (Schulweg/Hoffnung/Geruecht/Zuflucht, Tower sieht die Kinderschlange).
# Tiere nie Kampfziel, nie Loot.
TIERSTATION_DELTA = {'gerettet': 7, 'festung_genommen': 10, 'verloren': -5,
                     'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -8}
TIERE_DELTA = {'gerettet': 1, 'festung_genommen': 1, 'verloren': 0,
               'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Schlafsaal/Notbetten: Schlaf ist kein Luxus. Hilfe/Festung oeffnet Saele,
# Chaos vertreibt Schlafende, stehende Festung raeumt 'Illegale'. Betten sind
# Kreislauf: ab 3 + Not (Stuben/Kleider/Hoffnung schwach, Trauer) wird eine
# Nacht fuer alle daraus (Stuben/Schulweg/Hoffnung/Zuflucht/Waerme, Tower
# sieht die Schlange). Kleiderkammer traegt Betten, Tiere waermen Fuesse.
SCHLAFSAAL_DELTA = {'gerettet': 7, 'festung_genommen': 10, 'verloren': -5,
                    'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -8}
BETTEN_DELTA = {'gerettet': 1, 'festung_genommen': 1, 'verloren': 0,
                'chaos': -1, 'psycho_chaos': -2, 'festung_offen': -1}
# Lastenrad-Flotte: schwere Hilfe ohne Motor. Werkstatt repariert, Boten
# fahren, Chaos stiehlt Raeder, Festung beschlagnahmt 'Fluchtfahrzeuge'.
# Raeder sind Kreislauf: ab 3 + Not (Route blockiert, Versorgung/Kueche/
# Boten schwach) wird eine Lasten-Fahrt daraus (Versorgung/Kueche/Boten/
# Klinik/Hoffnung, Tower sieht die Kolonne). Geruechte rollen mit.
LASTENRAD_DELTA = {'gerettet': 6, 'festung_genommen': 11, 'verloren': -4,
                   'chaos': -10, 'psycho_chaos': -12, 'festung_offen': -8}
RAEDER_DELTA = {'gerettet': 1, 'festung_genommen': 1, 'verloren': 0,
                'chaos': -1, 'psycho_chaos': -2, 'festung_offen': -1}
# Medikamenten-Kuehlkette: Insulin und Impfstoff brauchen Strom, Eis und
# Wege. Netz kuehlt, Lastenraeder liefern, Klinik verteilt; Chaos bricht
# Kuehlboxen, Festung rationiert. Medizin ist Kreislauf: ab 3 + Not
# (Klinik/Netz/Wasser schwach) wird eine Ausgabe daraus (Klinik/Schlafsaal/
# Hoffnung/Sicherheit/Waerme, Tower sieht die Schlange). Nie Kampf-Loot.
KUEHLKETTE_DELTA = {'gerettet': 6, 'festung_genommen': 11, 'verloren': -5,
                    'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -8}
MEDIZIN_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 0,
                 'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Notstrom-Speicher: Batterien in Kellern/Hoefen, wenn Tower Strom rationiert.
# Netz laedt, Werkstatt wartet, Kuehlkette/Radio/Klinik haengen dran. Chaos
# sprengt Speicher, Festung beschlagnahmt 'illegale' Akkus. Ladungen sind
# Kreislauf: ab 3 + Blackout-Not (Netz/Kuehlkette/Radio schwach) ueberbrueckt
# das Viertel eine Nacht (Netz/Kuehlkette/Radio/Klinik/Hoffnung, Tower sieht
# die hellen Fenster). Nie Waffenstrom, nie Kampf-Loot.
SPEICHER_DELTA = {'gerettet': 6, 'festung_genommen': 11, 'verloren': -4,
                  'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -8}
LADUNGEN_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 0,
                  'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Dach-Winterfest: undichte Daecher machen Schlafsaal/Stuben/Kueche krank.
# Brandwache kennt die Haeuser, Tauschregal leiht Leitern, Werkstatt schweisst.
# Chaos reisst Planen ab, Festung verbietet 'illegale' Reparaturen. Material
# ist Kreislauf: ab 3 + Not (Schlafsaal/Stuben/Brandwache schwach) wird ein
# Dachwochenende daraus (Schlafsaal/Stuben/Kueche/Sicherheit/Hoffnung/Waerme,
# Tower sieht die Leitern). Wohnen bleibt, keine Credits kaufen Dichtheit.
DAECHER_DELTA = {'gerettet': 7, 'festung_genommen': 10, 'verloren': -5,
                 'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -8}
MATERIAL_DELTA = {'gerettet': 1, 'festung_genommen': 1, 'verloren': 0,
                  'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Mieter-Rechtsberatung: Raeumungsbriefe sind Tower-Waffen ohne Schuss.
# Archiv kennt Akten, Fotolabor beweist Zustaende, Bibliothek kennt Paragraphen.
# Chaos verbrennt Ordner, Festung schliesst die Beratung als 'Aufwiegelung'.
# Faelle sind Kreislauf: ab 3 + Not (Schlafsaal/Propaganda/Hoffnung/Sicherheit)
# wird ein gewonnener Fall daraus (Schlafsaal/Hoffnung/Sicherheit, Propaganda
# runter, Schuld/Geruecht, Tower liest das Urteil). Recht statt Rache.
RECHTSBERATUNG_DELTA = {'gerettet': 7, 'festung_genommen': 11, 'verloren': -5,
                        'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -9}
FAELLE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 0,
                'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Flurpaten/Hausflur-Netz: Nachbarn, die Treppenhaeuser kennen, Schluessel
# hueten und nachts hoeren, ob jemand faellt. Hilfe/Festung oeffnet Hoefe,
# Chaos jagt Paten, Festung nimmt Schluessel als 'Sicherheitsmassnahme'.
# Schluessel sind Kreislauf: ab 3 + Not (Schlafsaal/Sicherheit/Stuben) wird
# eine Schluesselrunde daraus (Sicherheit/Hoffnung/Schlafsaal/Brandwache/
# Stuben/Waerme, Tower sieht offene Hoftore). Vertrauen statt Ueberwachung.
FLURPATEN_DELTA = {'gerettet': 7, 'festung_genommen': 10, 'verloren': -5,
                   'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -8}
SCHLUESSEL_DELTA = {'gerettet': 1, 'festung_genommen': 1, 'verloren': 0,
                    'chaos': -1, 'psycho_chaos': -2, 'festung_offen': -1}
# Dolmetsch-Netz: Gesichter, die Briefe, Aerzte, Aemter und Tower-News in
# alle Sprachen des Viertels uebersetzen. Hilfe/Festung oeffnet Sprechstunden,
# Chaos vertreibt sie, Festung verbietet 'fremde' Versammlungen. Sprachen
# sind Kreislauf: ab 3 + Not (Propaganda/Schulweg/Hoffnung) wird eine
# Sprechstunde daraus (Propaganda runter, Schulweg/Archiv/Bibliothek/
# Hoffnung/Schuld/Geruecht, Tower hoert viele Stimmen). Verstehen ist Macht.
DOLMETSCHEN_DELTA = {'gerettet': 7, 'festung_genommen': 11, 'verloren': -4,
                     'chaos': -10, 'psycho_chaos': -12, 'festung_offen': -9}
SPRACHEN_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                  'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Pflegekreis: Besuche bei Alten, Kranken und Einsamen, die keine Klinik
# mehr erreicht. Kueche kocht mit, Tiere waermen, Klinik schickt Medizin.
# Chaos vertreibt Pflegende, Festung verbietet 'illegale' Hausbesuche.
# Besuche sind Kreislauf: ab 3 + Not (Klinik/Schlafsaal/Hoffnung) wird eine
# Besuchsrunde daraus (Klinik/Schlafsaal/Hoffnung/Stuben/Kueche/Waerme,
# Tower sieht offene Tueren). Fuersorge ist Infrastruktur, nie Loot.
PFLEGEKREIS_DELTA = {'gerettet': 7, 'festung_genommen': 10, 'verloren': -6,
                     'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -8}
BESUCHE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                 'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}

# Waschkueche: saubere Kleidung ist Wuerde, Hygiene und Waerme zugleich.
# Wasser traegt sie, Kleiderkammer sortiert, Klinik schickt Bettwaesche.
# Chaos zerstoert Maschinen, Festung rationiert Seife als 'Luxus'. Seife ist
# Kreislauf: ab 3 + Not (Klinik/Schlafsaal/Kleiderkammer schwach) wird ein
# Waschtag daraus (Klinik/Schlafsaal/Kleiderkammer/Hoffnung/Waerme, Tower
# sieht Dampf aus den Fenstern). Sauberkeit ist kein Kampfwert.
WASCHKUECHE_DELTA = {'gerettet': 7, 'festung_genommen': 10, 'verloren': -5,
                     'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -8}
SEIFE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 0,
               'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Mobilitaets-Werkstatt: Rollstuehle, Gehhilfen, Rampen und Prothesen werden
# hier repariert, damit niemand ans Haus gefesselt bleibt. Werkstatt schweisst,
# Lastenrad bringt Teile, Flurpaten kennen stufenlose Wege. Chaos stiehlt
# Raeder, Festung beschlagnahmt 'unregistrierte' Hilfsmittel. Teile sind
# Kreislauf: ab 3 + Not (Pflegekreis/Schulweg/Klinik schwach) wird ein
# Reparaturtag daraus (Pflegekreis/Schulweg/Klinik/Sicherheit/Hoffnung,
# Tower sieht offene Rampen). Barrierefreiheit ist Infrastruktur.
MOBILITAET_DELTA = {'gerettet': 7, 'festung_genommen': 11, 'verloren': -5,
                    'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -9}
TEILE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
               'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Jugendraum: ein warmer Raum, in dem Kinder und Jugendliche spielen, lernen
# und nicht von Gang oder Tower rekrutiert werden. Schulweg bringt sie sicher
# her, Bibliothek/Archiv geben Buecher und Namen, Chor leiht Instrumente.
# Chaos leert den Raum, Festung schliesst ihn als 'Versammlung'. Spiele sind
# Kreislauf: ab 3 + Not (Schulweg/Hoffnung/Propaganda) wird ein Spielenachmittag
# daraus (Schulweg/Hoffnung/Bibliothek/Archiv, Propaganda runter, Tower hoert
# Lachen). Kinder nie Kampfziel, nie Rekruten, nie Loot.
JUGENDRAUM_DELTA = {'gerettet': 7, 'festung_genommen': 11, 'verloren': -6,
                    'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -9}
SPIELE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Trauerkreis: Abschied ist Arbeit, die die Stadt zusammen haelt. Archiv kennt
# Namen, Chor singt, Pflegekreis sitzt daneben, Jugendraum lernt Erinnern.
# Chaos loescht Kerzen, Festung verbietet Versammlungen als 'Kult'. Kerzen sind
# Kreislauf: ab 3 + Not (Hoffnung/Archiv/Chor schwach) wird eine Abschiedsrunde
# daraus (Archiv/Hoffnung/Chor/Pflege/Jugend, Propaganda runter, Tower sieht
# das Licht). Trauer nie Loot, nie Kampfwert, Namen bleiben.
TRAUERKREIS_DELTA = {'gerettet': 7, 'festung_genommen': 10, 'verloren': 4,
                     'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -9}
KERZEN_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 2,
                'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Telefonkette: Nachbarn rufen sich der Reihe nach an, bis alle geantwortet
# haben. Pflegekreis kennt die Einsamen, Flurpaten die Hoefe, Dolmetsch-Netz
# die Sprachen, Radio die Frequenzen. Chaos kappt Leitungen, Festung hoert mit
# und verbietet 'illegale' Ketten. Anrufe sind Kreislauf: ab 3 + Not (Pflege/
# Sicherheit/Hoffnung schwach) wird eine Anrufrunde daraus (Pflege/Sicherheit/
# Hoffnung/Flur/Dolmetsch, Tower hoert das Klingeln). Niemand verschwindet leise.
TELEFONKETTE_DELTA = {'gerettet': 7, 'festung_genommen': 11, 'verloren': -4,
                      'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -9}
ANRUFE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Energieberatung: Daemmung, Fensterdichtung, Heizkurven statt Tower-Rechnungen.
# Daecher kennt undichte Haeuser, Speicher die Blackouts, Rechtsberatung die
# Abrechnungen, Werkstatt schweisst Rohre. Chaos reisst Daemmung ab, Festung
# schliesst die Beratung als 'Sabotage'. Daemmung ist Kreislauf: ab 3 + Not
# (Netz/Stuben/Daecher schwach) wird ein Daemmtag daraus (Netz/Stuben/Daecher/
# Speicher/Hoffnung/Waerme, Tower sieht warme Fenster ohne seine Rechnung).
ENERGIEBERATUNG_DELTA = {'gerettet': 7, 'festung_genommen': 11, 'verloren': -5,
                         'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -9}
DAEMMUNG_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 0,
                  'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Kinderbetreuung: Eltern koennen arbeiten, pflegen, schlafen, weil jemand
# verlaesslich auf die Kleinen achtet. Schulweg kennt Wege, Jugendraum Spiele,
# Pflegekreis erschoepfte Eltern, Kueche Mittagessen. Chaos leert Raeume,
# Festung nennt Betreuung 'Umerziehung' und schliesst sie. Plaetze sind
# Kreislauf: ab 3 + Not (Schulweg/Pflege/Hoffnung schwach) wird ein
# Betreuungstag daraus (Schulweg/Pflege/Jugend/Kueche/Hoffnung/Waerme, Tower
# hoert Kinderlachen). Kinder nie Kampfziel, Rekruten oder Loot.
KINDERBETREUUNG_DELTA = {'gerettet': 8, 'festung_genommen': 11, 'verloren': -4,
                         'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -9}
BETREUUNGSPLAETZE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                           'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Schuldnerberatung: Tower-Kredite fuer Waerme, Medizin, Miete sind die
# leise Festung. Rechtsberatung kennt Paragraphen, Archiv die Vertraege,
# Dolmetsch die Kleingedruckten, Radio die Warnungen. Chaos treibt in
# Notkredite, Festung schuetzt Glaeubiger. Plaene sind Kreislauf: ab 3 + Not
# (Propaganda/Hoffnung/Schlafsaal/Sicherheit) wird ein Befreiungstag daraus
# (Schlaf/Hoffnung/Sicherheit/Archiv, Propaganda + Stadt-Schuld runter, Tower
# liest gestrichene Forderungen). Schulden nie mit Credits wegkaufen.
SCHULDNERBERATUNG_DELTA = {'gerettet': 7, 'festung_genommen': 11, 'verloren': -5,
                           'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -9}
SCHULDENPLAENE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 0,
                        'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Krisenraum: ruhiger Raum, Wasser, Decke, jemand bleibt da - ohne Diagnose,
# ohne Strafe, ohne Tower-Akte. Klinik kennt Koerper, Pflegekreis Naehe,
# Trauerkreis Abschied, Telefonkette Erreichbarkeit. Chaos macht ihn unsicher,
# Festung nennt ihn 'Schwaeche-Depot'. Ruheplaetze sind Kreislauf: ab 3 + Not
# (Klinik/Hoffnung/Pflege/Trauer schwach) wird eine Krisennacht daraus
# (Klinik/Pflege/Trauer/Hoffnung/Waerme, Tower sieht nur ein stilles Fenster).
# Krise nie Loot, nie Kampfwert, Rueckfall nie bestraft.
KRISENRAUM_DELTA = {'gerettet': 8, 'festung_genommen': 10, 'verloren': 3,
                    'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -9}
RUHEPLAETZE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                     'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}

# Offline-Raum: Raum ohne Netz, Kameras, Mikros - Handy draussen, Tee drinnen.
# Krisenraum kennt Ruhe, Archiv Papier, Flurpaten Tueren, Radio den Gegenpol.
# Chaos macht ihn unsicher, Festung nennt Funkstille 'Verschwoerung'. Funkstille
# ist Kreislauf: ab 3 + Not (Propaganda hoch / Sicherheit, Hoffnung schwach)
# wird eine stille Nacht daraus (Sicherheit/Hoffnung/Archiv/Krise, Propaganda
# runter, Trace-Vorteil, aber RAM langsamer: offline ist Schutz mit Preis).
# Niemand wird gezwungen, Stille nie Strafe.
OFFLINE_RAUM_DELTA = {'gerettet': 8, 'festung_genommen': 11, 'verloren': -3,
                      'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -9}
FUNKSTILLE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                    'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Daten-Nachlass: Accounts, Implantate und Schulden Toter gehoeren den
# Angehoerigen, nicht dem Tower. Archiv kennt Namen, Trauerkreis Abschied,
# Rechtsberatung Vollmachten, Schuldnerberatung Forderungen. Chaos loescht
# Spuren, Festung verkauft Identitaeten. Briefe sind Kreislauf: ab 3 + Not
# (Propaganda/Archiv/Trauer) wird ein Loeschtag daraus (Archiv/Trauer/Recht/
# Schuld/Hoffnung, Propaganda runter, Tower verliert Gesichter).
# Tote nie Loot, Daten nie Ware.
DATEN_NACHLASS_DELTA = {'gerettet': 7, 'festung_genommen': 11, 'verloren': 2,
                        'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -9}
NACHLASSBRIEFE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                        'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Prothesen-Werkstatt: Haende, Beine, Augen reparieren statt wegwerfen.
# Mobilitaet kennt Rampen, Klinik Koerper, Werkstatt Teile, Kuehlkette
# Sensoren. Chaos zerstoert Ersatzteile, Festung rationiert Koerper.
# Teile sind Kreislauf: ab 3 + Not (Mobilitaet/Klinik/Pflege schwach) wird
# ein Anpassungstag daraus (Mobilitaet/Klinik/Pflege/Hoffnung/Waerme, RAM
# schneller durch kalibrierte Interfaces, Tower sieht Menschen statt Nummern).
# Koerper nie Upgrade-Ware, Reparatur nie Kampf-Pflicht.
PROTHESEN_WERKSTATT_DELTA = {'gerettet': 8, 'festung_genommen': 11, 'verloren': -4,
                             'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -9}
PROTHESENTEILE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 0,
                        'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Hebammen-Netz: Geburt ohne Tower-Klinik-Zwang, Hausbesuche, Wochenbett.
# Klinik/Kinderbetreuung/Pflege/Kuehlkette tragen es; Chaos vertreibt,
# Festung nennt es 'unkontrollierte Geburt'. Koffer Kreislauf ab 3 + Not
# (Klinik/Kinder/Pflege schwach): Geburtsnacht (Klinik/Kinder/Pflege/
# Hoffnung/Waerme, Tower sieht nur ein warmes Fenster). Geburt nie Loot,
# Eltern/Kinder nie Druckmittel.
HEBAMMEN_NETZ_DELTA = {'gerettet': 8, 'festung_genommen': 11, 'verloren': 2,
                       'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -9}
GEBURTSKOFFER_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                       'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Harm-Reduction-Raum: Wasser, Ruhe, sauberes Material, jemand bleibt da -
# ohne Strafe, ohne Akte, ohne Abstinenz-Zwang. Krisenraum/Klinik/Pflege/
# Offline tragen ihn; Chaos macht ihn unsicher, Festung nennt ihn
# 'Drogenhoehle' und raeumt. Pakete Kreislauf ab 3 + Not (Krise/Klinik/
# Hoffnung): Schutznacht (Krise/Klinik/Pflege/Hoffnung/Waerme). Tradeoff:
# Diskretion senkt Trace, aber Geruechte wandern langsamer (niemand erzaehlt
# vom Raum). Sucht nie Loot/Kampfwert, Rueckfall nie bestraft.
HARM_REDUCTION_DELTA = {'gerettet': 8, 'festung_genommen': 10, 'verloren': 3,
                        'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -9}
SCHUTZPAKETE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                      'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Entlassungs-Netz: Besuch, Briefe, Bett und Arbeit nach dem Knast statt
# Tower-Akte fuer immer. Recht/Archiv/Schuldner/Schlafsaal tragen es;
# Chaos schliesst Tueren, Festung nennt Heimkehr 'Sicherheitsrisiko'.
# Pakete Kreislauf ab 3 + Not (Schlaf/Recht/Hoffnung/Propaganda):
# Heimkehrtag (Schlaf/Recht/Archiv/Schuld/Hoffnung, Propaganda + Stadt-
# Schuld runter, Tower liest Namen statt Nummern). Vergangenheit nie
# Kampfwert, niemand wird Rekrut oder Informant gezwungen.
ENTLASSUNGS_NETZ_DELTA = {'gerettet': 7, 'festung_genommen': 11, 'verloren': 1,
                          'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -9}
BESUCHSPAKETE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                       'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Zeitbank: Stunden statt Credits. Wer hilft, bekommt Zeit zurueck, nicht
# Lohn vom Tower. Tauschregal/Kueche/Pflege/Boten tragen sie; Chaos macht
# Hilfe gefaehrlich, Festung nennt sie Schwarzarbeit. Guthaben Kreislauf
# ab 3 + Not (Versorgung/Pflege/Kueche/Hoffnung): Zeittag (Versorgung/
# Pflege/Kueche/Boten/Hoffnung, Stadt-Schuld runter, Geruecht wandert
# schneller weil viele Haende viele Geschichten tragen). Tradeoff: sichtbar
# = Trace rauf. Zeit nie kaeuflich, Hilfe nie Pflicht.
ZEITBANK_DELTA = {'gerettet': 8, 'festung_genommen': 10, 'verloren': 2,
                  'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -9}
ZEITGUTHABEN_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                      'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Begleit-Netz: niemand geht nachts allein nach Hause. Paare statt
# Streifen, Anruf statt Kamera. Flurpaten/Telefon/Schulweg/Nachtbus
# tragen es; Chaos jagt Paare, Festung nennt Begleitung Aufmarsch.
# Paare Kreislauf ab 3 + Not (Sicherheit/Schulweg/Hoffnung): Begleitnacht
# (Sicherheit/Schulweg/Telefon/Flur/Hoffnung, Streifen langsamer).
# Begleitung nie Zwang, Wege nie verraten.
BEGLEIT_NETZ_DELTA = {'gerettet': 8, 'festung_genommen': 11, 'verloren': 2,
                      'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -9}
BEGLEITPAARE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                      'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Nachtapotheke: Verband, Tee, Schmerzmittel ohne Tower-Rezept-Akte.
# Klinik/Kuehlkette/Hebammen/Schutzraum tragen sie; Chaos pluendert,
# Festung rationiert Schmerz. Beutel Kreislauf ab 3 + Not (Klinik/
# Kuehlkette/Hoffnung): Apothekennacht (Klinik/Kuehlkette/Hebammen/
# Schutz/Hoffnung/Waerme, stiller Moment heilt besser). Tradeoff:
# Schlange ist sichtbar (Trace rauf), dafuer quiet stark. Schmerz nie
# Ware, Hilfe nie an Akte gebunden.
NACHTAPOTHEKE_DELTA = {'gerettet': 8, 'festung_genommen': 11, 'verloren': 3,
                       'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -9}
NOTFALLBEUTEL_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                       'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Schattenraeume: kuehle Keller, Hoefe, Bibliotheks-Ecken gegen
# Hitze, die der Tower als Wetter verkauft. Wasser/Energie/Daecher/
# Gaerten tragen sie; Chaos zerschlaegt Ventilatoren, Festung verkauft
# Schatten als Premium. Plaetze Kreislauf ab 3 + Not (Wasser/Energie/
# Klinik/Hoffnung): Schattennacht (Wasser/Klinik/Energie/Garten/
# Hoffnung, Drain stark runter, stiller Moment kuehlt). Hitze ist
# Gewalt, Schatten kein Luxus.
SCHATTENRAEUME_DELTA = {'gerettet': 8, 'festung_genommen': 10, 'verloren': 2,
                      'chaos': -11, 'psycho_chaos': -13, 'festung_offen': -9}
SCHATTENPLAETZE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                      'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Stille Alarme: Lichtsignale, Vibration, Gebaerden statt Sirenen,
# die Gehoerlose nie erreichen. Flur/Dolmetsch/Telefon/Begleitung
# tragen sie; Chaos reisst Lampen ab, Festung nennt Warnung Stoerung.
# Signale Kreislauf ab 3 + Not (Sicherheit/Flur/Dolmetsch/Hoffnung):
# Lichtnacht (Sicherheit/Flur/Dolmetsch/Begleitung/Hoffnung, Trace
# stark runter, Streifen langsamer). Warnung ist Recht, kein Laerm.
STILLE_ALARME_DELTA = {'gerettet': 8, 'festung_genommen': 11, 'verloren': 2,
                      'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -9}
LICHTSIGNALE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                      'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Hygiene-Depot: Periodenprodukte, Windeln, Inkontinenz-Material
# ohne Scham, ohne Tower-Akte, ohne Fragen. Waschkueche/Klinik/
# Nachtapotheke/Kinderbetreuung tragen es; Chaos pluendert, Festung
# rationiert Wuerde. Pakete Kreislauf ab 3 + Not (Wasch/Klinik/
# Schulweg/Hoffnung): Wuerdenacht (Wasch/Klinik/Schulweg/Kinder/
# Hoffnung/Waerme, stiller Moment staerker). Wuerde nie Ware.
HYGIENE_DEPOT_DELTA = {'gerettet': 8, 'festung_genommen': 11, 'verloren': 3,
                      'chaos': -12, 'psycho_chaos': -14, 'festung_offen': -9}
WUERDEPAKETE_DELTA = {'gerettet': 1, 'festung_genommen': 2, 'verloren': 1,
                      'chaos': -2, 'psycho_chaos': -2, 'festung_offen': -1}
# Wetterfronten: Vorhersage je Ebene (deterministisch aus Seed), Wechsel nach
# 150 s als echte Front. Wirkung klein/lesbar: Waerme-Drain, Sicht, Geraeusch,
# RAM - Spieler koennen Front abwarten oder nutzen (Nebel = schleichen).
FRONTS = {
    'kaltfront': {'name': 'Kaltfront', 'drain': 1.45, 'sight': 1.05, 'noise': 1.0, 'ram': 1.0,
                  'desc': 'Klare, beissende Luft. Sicht weit, Kaelte zieht doppelt.'},
    'klar': {'name': 'Klare Nacht', 'drain': 0.85, 'sight': 1.1, 'noise': 1.05, 'ram': 1.1,
             'desc': 'Sterne ueber Neon. Man sieht weit - und wird gesehen.'},
    'regenfront': {'name': 'Regenfront', 'drain': 1.2, 'sight': 0.88, 'noise': 0.75, 'ram': 0.95,
                   'desc': 'Regen schluckt Geraeusche. Schleichen wird leichter, Tee wichtiger.'},
    'nebelbank': {'name': 'Nebelbank', 'drain': 1.05, 'sight': 0.72, 'noise': 0.9, 'ram': 1.0,
                  'desc': 'Nebel frisst die Strassen. Streifen sehen fast nichts.'},
    'hitze': {'name': 'Hitzewelle', 'drain': 0.55, 'sight': 1.0, 'noise': 0.95, 'ram': 0.9,
              'desc': 'Warme Luft, Ventilatoren, muede Streifen. Schatten ist Gold.'},
}
FRONT_BY_SEASON = {'winter': ('kaltfront', 'klar', 'nebelbank', 'kaltfront'),
                   'spring': ('regenfront', 'klar', 'nebelbank', 'regenfront'),
                   'summer': ('hitze', 'klar', 'hitze', 'regenfront'),
                   'autumn': ('nebelbank', 'regenfront', 'kaltfront', 'nebelbank')}
def front_at(seed, floor, season, step=0):
    """Deterministische Wetterfront + naechste Front (Vorhersage ist planbar)."""
    lst = FRONT_BY_SEASON.get(season, FRONT_BY_SEASON['winter'])
    i = (int(seed or 0) + int(floor or 1) * 7 + int(step)) % len(lst)
    return lst[i], lst[(i + 1) % len(lst)]

def _fresh():
    return {'version': 2, 'durchgaenge': 0, 'letzter': None, 'tower_blick': 30,
            'viertel': {str(i): _fresh_district() for i in range(5)},
            'gesichter': {str(i): {} for i in range(5)},
            'echo': {str(i): {'art': '', 'staerke': 0, 'ebene': 0} for i in range(5)}}


def _parse_memory(d):
    """Gespeicherte Stadtgeschichte ehrlich lesen: 0 bleibt 0 (ein zerstoertes
    System darf beim Neustart nicht auf 50 auferstehen), fehlende Felder
    bekommen frische Defaults, kaputte Werte fallen einzeln zurueck."""
    if not isinstance(d, dict):
        return None
    base = _fresh()
    base['durchgaenge'] = int(d.get('durchgaenge', 0))
    base['tower_blick'] = max(0, min(100, int(d.get('tower_blick', 30) if d.get('tower_blick') is not None else 30)))
    base['letzter'] = d.get('letzter') if isinstance(d.get('letzter'), dict) else None
    v = d.get('viertel') or {}
    for i in range(5):
        src = v.get(str(i)) or {}
        if isinstance(src, dict):
            for k in base['viertel'][str(i)]:
                if k not in src:
                    continue
                try:
                    base['viertel'][str(i)][k] = int(src.get(k, 0))
                except Exception:
                    pass
            for k in ('versorgung', 'hoffnung', 'sicherheit'):
                base['viertel'][str(i)][k] = max(0, min(100, base['viertel'][str(i)][k]))
            base['viertel'][str(i)]['ruf'] = max(-5, min(5, base['viertel'][str(i)]['ruf']))
            try:
                base['viertel'][str(i)]['geruecht'] = max(-5.0, min(5.0, (float(src.get('geruecht', 0)) if float(src.get('geruecht', 0))==float(src.get('geruecht', 0)) else 0.0)))
            except Exception:
                pass
            art = src.get('geruecht_art')
            base['viertel'][str(i)]['geruecht_art'] = art if art in RUMOR_ART.values() else ''
            route = src.get('route')
            base['viertel'][str(i)]['route'] = route if route in ROUTE_TEXT else ''
            base['viertel'][str(i)]['route_staerke'] = max(0, min(3, int(base['viertel'][str(i)].get('route_staerke', 0))))
            base['viertel'][str(i)]['stadt_schuld'] = max(-5, min(5, int(base['viertel'][str(i)].get('stadt_schuld', 0))))
            for k in ('netz', 'propaganda'):
                base['viertel'][str(i)][k] = max(0, min(100, int(base['viertel'][str(i)].get(k, 50))))
            va = src.get('versprechen_art')
            base['viertel'][str(i)]['versprechen_art'] = va if va in VERSPRECHEN_TEXT else ''
            base['viertel'][str(i)]['versprechen_frist'] = max(0, int(base['viertel'][str(i)].get('versprechen_frist', 0)))
            vg = src.get('versprechen_gesicht')
            base['viertel'][str(i)]['versprechen_gesicht'] = vg if vg in [f[0] for f in RESIDENTS[i]] else ''
            pa = src.get('projekt_art')
            base['viertel'][str(i)]['projekt_art'] = pa if pa in PROJEKT else ''
            base['viertel'][str(i)]['projekt_fortschritt'] = max(0, min(99, int(base['viertel'][str(i)].get('projekt_fortschritt', 0))))
            base['viertel'][str(i)]['projekt_fertig'] = max(0, int(base['viertel'][str(i)].get('projekt_fertig', 0)))
            base['viertel'][str(i)]['verrat_ebene'] = max(0, int(base['viertel'][str(i)].get('verrat_ebene', 0)))
            base['viertel'][str(i)]['zuflucht_vorrat'] = max(0, min(5, int(base['viertel'][str(i)].get('zuflucht_vorrat', 0))))
            base['viertel'][str(i)]['werkstatt'] = max(0, min(100, int(base['viertel'][str(i)].get('werkstatt', 50))))
            for k in ('klinik', 'radio_netz', 'waermestuben', 'garten', 'archiv', 'wasser', 'schulweg', 'bibliothek', 'nachtbus', 'tauschregal', 'chor', 'botennetz', 'kueche', 'kleiderkammer', 'fotolabor', 'brandwache', 'tierstation', 'schlafsaal', 'lastenrad', 'kuehlkette', 'speicher', 'daecher', 'rechtsberatung', 'flurpaten', 'dolmetschen', 'pflegekreis', 'waschkueche', 'mobilitaet', 'jugendraum', 'trauerkreis', 'telefonkette', 'energieberatung', 'kinderbetreuung', 'schuldnerberatung', 'krisenraum', 'offline_raum', 'daten_nachlass', 'prothesen_werkstatt', 'hebammen_netz', 'harm_reduction', 'entlassungs_netz', 'zeitbank', 'begleit_netz', 'nachtapotheke', 'schattenraeume', 'stille_alarme', 'hygiene_depot'):
                base['viertel'][str(i)][k] = max(0, min(100, int(base['viertel'][str(i)].get(k, 50))))
            _w = base['viertel'][str(i)].get('wachstum', 0)
            base['viertel'][str(i)]['wachstum'] = max(0, min(100, int(_w or 0)))
            base['viertel'][str(i)]['saatgut'] = max(0, min(5, int(base['viertel'][str(i)].get('saatgut', 2) or 0)))
            base['viertel'][str(i)]['namen'] = max(0, int(base['viertel'][str(i)].get('namen', 0)))
            base['viertel'][str(i)]['namen_gesendet'] = max(0, min(base['viertel'][str(i)]['namen'],
                int(base['viertel'][str(i)].get('namen_gesendet', 0))))
            base['viertel'][str(i)]['brunnen'] = max(0, min(5, int(base['viertel'][str(i)].get('brunnen', 2) or 0)))
            base['viertel'][str(i)]['buecher'] = max(0, int(base['viertel'][str(i)].get('buecher', 0)))
            base['viertel'][str(i)]['fahrkarten'] = max(0, min(5, int(base['viertel'][str(i)].get('fahrkarten', 2) or 0)))
            base['viertel'][str(i)]['werkzeuge'] = max(0, min(5, int(base['viertel'][str(i)].get('werkzeuge', 1) or 0)))
            base['viertel'][str(i)]['lieder'] = max(0, int(base['viertel'][str(i)].get('lieder', 0)))
            base['viertel'][str(i)]['pakete'] = max(0, min(5, int(base['viertel'][str(i)].get('pakete', 1) or 0)))
            base['viertel'][str(i)]['mahlzeiten'] = max(0, int(base['viertel'][str(i)].get('mahlzeiten', 0)))
            base['viertel'][str(i)]['maentel'] = max(0, min(5, int(base['viertel'][str(i)].get('maentel', 1) or 0)))
            base['viertel'][str(i)]['beweise'] = max(0, min(5, int(base['viertel'][str(i)].get('beweise', 1) or 0)))
            for _rk in ('schluessel', 'sprachen', 'besuche', 'seife', 'teile', 'spiele', 'kerzen', 'anrufe', 'daemmung', 'betreuungsplaetze', 'schuldenplaene', 'ruheplaetze', 'funkstille', 'nachlassbriefe', 'prothesenteile', 'geburtskoffer', 'schutzpakete', 'besuchspakete', 'zeitguthaben', 'begleitpaare', 'notfallbeutel', 'schattenplaetze', 'lichtsignale', 'wuerdepakete'):
                base['viertel'][str(i)][_rk] = max(0, min(5, int(base['viertel'][str(i)].get(_rk, 1) or 0)))
            base['viertel'][str(i)]['loeschmittel'] = max(0, min(5, int(base['viertel'][str(i)].get('loeschmittel', 1) or 0)))
            base['viertel'][str(i)]['tiere'] = max(0, min(5, int(base['viertel'][str(i)].get('tiere', 1) or 0)))
            base['viertel'][str(i)]['betten'] = max(0, min(5, int(base['viertel'][str(i)].get('betten', 1) or 0)))
            base['viertel'][str(i)]['raeder'] = max(0, min(5, int(base['viertel'][str(i)].get('raeder', 1) or 0)))
            base['viertel'][str(i)]['medizin'] = max(0, min(5, int(base['viertel'][str(i)].get('medizin', 1) or 0)))
            base['viertel'][str(i)]['ladungen'] = max(0, min(5, int(base['viertel'][str(i)].get('ladungen', 1) or 0)))
            base['viertel'][str(i)]['material'] = max(0, min(5, int(base['viertel'][str(i)].get('material', 1) or 0)))
            base['viertel'][str(i)]['faelle'] = max(0, min(5, int(base['viertel'][str(i)].get('faelle', 1) or 0)))
    ech = d.get('echo') or {}
    for i in range(5):
        src = ech.get(str(i)) or {}
        if isinstance(src, dict) and src.get('art') in ECHO_TEXT:
            base['echo'][str(i)] = {'art': src['art'],
                'staerke': max(-5, min(5, int(src.get('staerke', 0)))),
                'ebene': int(src.get('ebene', 0))}
    ges = d.get('gesichter') or {}
    for i in range(5):
        src = ges.get(str(i)) or {}
        if isinstance(src, dict):
            for name, _line, _col in RESIDENTS[i]:
                e = src.get(name) or {}
                if isinstance(e, dict):
                    base['gesichter'][str(i)][name] = {
                        k: max(0, int(e.get(k, 0)))
                        for k in ('gesehen', 'geholfen', 'angst')}
    return base


def _preserve_corrupt(path):
    persist.preserve_corrupt(path)


def load_memory(path=None):
    path = path or MEMORY_PATH
    d = persist.load_dict(path, lambda d: _parse_memory(d) is not None)
    return _parse_memory(d) if d is not None else _fresh()


_SAVE_TIMER = None
_SAVE_PENDING = None


def flush_memory():
    """Ausstehendes Stadtgedaechtnis sofort schreiben (Quit/Ebenenwechsel)."""
    global _SAVE_TIMER, _SAVE_PENDING
    if _SAVE_TIMER is not None:
        _SAVE_TIMER.cancel()
        _SAVE_TIMER = None
    if _SAVE_PENDING is None:
        return True
    mem, _SAVE_PENDING = _SAVE_PENDING, None
    return persist.write_dict(MEMORY_PATH, mem)


def save_memory(mem, path=None):
    """Atomar + Backup ueber persist.py. Im Spiel (Standardpfad) gebuendelt:
    Ereignisse setzen nur den neuesten Stand, geschrieben wird nach 1 s Ruhe
    statt JSON+fsync mitten im Kampf (Hitch). Expliziter Pfad = sofort."""
    global _SAVE_TIMER, _SAVE_PENDING
    if path is not None:
        return persist.write_dict(path, mem)
    if not isinstance(mem, dict):
        return False
    _SAVE_PENDING = mem
    if _SAVE_TIMER is not None:
        _SAVE_TIMER.cancel()
    import threading
    _SAVE_TIMER = threading.Timer(1.0, flush_memory)
    _SAVE_TIMER.daemon = True
    _SAVE_TIMER.start()
    return True


try:
    import atexit as _atexit
    _atexit.register(flush_memory)
except Exception:
    pass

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
        self.warmth = 70.0  # Waerme der Brueder 0..100, bleibt ueber Ebenen
        self.warm_band = 'warm'
        self.quiet_moments = 0
        self.reset_floor()

    # ------------------------------------------------------------------ Gedächtnis
    def district_mem(self, d=None):
        d = int(getattr(self.g, 'district', 0) if d is None else d) % 5
        return self.mem['viertel'][str(d)]

    def face_state(self, district, name):
        return self.mem.setdefault('gesichter', {}).setdefault(str(district % 5), {}).setdefault(
            name, {'gesehen': 0, 'geholfen': 0, 'angst': 0})

    def face_mood(self, district, name):
        e = self.face_state(district, name)
        score = e['geholfen'] * 2 - e['angst'] * 2 + (1 if self.district_mem(district)['ruf'] >= 2 else
                                                     -1 if self.district_mem(district)['ruf'] <= -2 else 0)
        return 'freund' if score >= 2 else 'angst' if score <= -2 else 'bekannt' if e['gesehen'] else 'neu'

    def echo(self, d=None):
        d = int(getattr(self.g, 'district', 0) if d is None else d) % 5
        return self.mem.setdefault('echo', _fresh()['echo']).setdefault(
            str(d), {'art': '', 'staerke': 0, 'ebene': 0})

    def echo_effect(self, d=None):
        """Lesbare, kleine Wirkung eines Echo-Orts (Preis/Patrouille/Rast-Waerme)."""
        e = self.echo(d); s = int(e.get('staerke', 0))
        title, desc = ECHO_TEXT.get(e.get('art', ''), ('', ''))
        return {'art': e.get('art', ''), 'staerke': s, 'title': title, 'desc': desc,
                'price_mult': max(0.94, min(1.08, 1.0 - 0.012 * s)),
                'patrol_t': None if not s else (62.0 if s >= 3 else 24.0 if s <= -3 else None),
                'rast_waerme': 6.0 if s >= 2 else -6.0 if s <= -2 else 0.0}

    def route_effect(self, d=None):
        """Versorgungsroute aus Taten: Preis/Patrouille/Tee/Rast, fair gedeckelt.
        Blockiert + verdienter Ruf/Gesicht-Freund = Schmuggel statt Sackgasse."""
        dm = self.district_mem(d)
        art = dm.get('route', '') if int(dm.get('route_staerke', 0)) > 0 else ''
        if art == 'blockiert':
            dd = int(getattr(self.g, 'district', 0) if d is None else d) % 5
            friend = any(self.face_mood(dd, f[0]) == 'freund' for f in RESIDENTS[dd])
            if int(dm.get('ruf', 0)) >= 2 or friend or float(dm.get('geruecht', 0)) >= 3.0:
                art = 'schmuggel'
        eff = {'': (1.0, None, 1.0, 0.0), 'offen': (0.95, 64.0, 1.25, 6.0),
               'hilfe': (0.97, None, 1.4, 4.0), 'blockiert': (1.09, 26.0, 0.55, -4.0),
               'schmuggel': (1.03, 34.0, 0.9, 0.0)}[art]
        title, desc = ROUTE_TEXT.get(art, ('', ''))
        return {'art': art, 'title': title, 'desc': desc, 'price_mult': eff[0],
                'patrol_t': eff[1], 'tee_mult': eff[2], 'rast_waerme': eff[3]}

    def schuld(self, d=None):
        return int(self.district_mem(d).get('stadt_schuld', 0))

    def netz_effect(self, d=None):
        """Energie-Netz 0..100: Preis/Patrouille/Tee/RAM/Rast-Waerme/Drain."""
        n = max(0, min(100, int(self.district_mem(d).get('netz', 50))))
        label = ('hell und warm' if n >= 70 else 'stabil' if n >= 40
                 else 'flackernd' if n >= 20 else 'fast dunkel')
        return {'netz': n, 'label': label,
                'price_mult': max(0.94, min(1.10, 1.0 + (50 - n) * 0.002)),
                'patrol_t': 64.0 if n >= 70 else 28.0 if n <= 20 else None,
                'tee_mult': 1.25 if n >= 70 else 0.6 if n <= 20 else 1.0,
                'ram_mult': 1.25 if n >= 70 else 0.75 if n <= 20 else 1.0,
                'rast_waerme': 6.0 if n >= 70 else -6.0 if n <= 20 else 0.0,
                'drain_mult': 0.85 if n >= 70 else 1.3 if n <= 20 else 1.0}

    def propaganda_effect(self, d=None):
        """Propaganda 0..100: Preis/Patrouille/Trace/Geruecht-Verzerrung."""
        p = max(0, min(100, int(self.district_mem(d).get('propaganda', 50))))
        label = ('Tower lügt laut' if p >= 70 else 'Tower spinnt' if p >= 40
                 else 'Wahrheit gewinnt' if p >= 20 else 'Stadt glaubt euch')
        return {'propaganda': p, 'label': label,
                'price_mult': max(0.96, min(1.09, 1.0 + (p - 50) * 0.0018)),
                'patrol_t': 26.0 if p >= 70 else 66.0 if p <= 20 else None,
                'trace_mult': 1.3 if p >= 70 else 0.8 if p <= 20 else 1.0,
                'rumor_bias': -0.6 if p >= 70 else 0.4 if p <= 20 else 0.0}

    def versprechen(self, d=None):
        dm = self.district_mem(d)
        art = dm.get('versprechen_art', '')
        if art not in VERSPRECHEN_TEXT:
            return {'art': '', 'text': '', 'frist': 0, 'gesicht': ''}
        return {'art': art, 'text': VERSPRECHEN_TEXT[art],
                'frist': int(dm.get('versprechen_frist', 0)),
                'gesicht': dm.get('versprechen_gesicht', '')}

    def projekt_effect(self, d=None):
        """Reparatur-Projekt: Fortschritt, Halbzeit-Wirkung, Fertig-Zahl."""
        dm = self.district_mem(d)
        art = dm.get('projekt_art', '')
        if art not in PROJEKT:
            return {'art': '', 'title': '', 'desc': '', 'fortschritt': 0,
                    'fertig': int(dm.get('projekt_fertig', 0)),
                    'price_mult': 1.0, 'patrol_t': None, 'rast_waerme': 0.0}
        f = max(0, min(99, int(dm.get('projekt_fortschritt', 0))))
        return {'art': art, 'title': PROJEKT[art][0], 'desc': PROJEKT[art][1],
                'fortschritt': f, 'fertig': int(dm.get('projekt_fertig', 0)),
                'price_mult': 0.98 if f >= 50 else 1.0,
                'patrol_t': 58.0 if art == 'laternen' and f >= 50 else None,
                'rast_waerme': 4.0 if art == 'heizhaus' and f >= 50 else 0.0}

    def warnnetz_effect(self, d=None):
        """Gesichter als Warnnetz oder Verrat: Freunde warnen (Sensoren blind,
        Trace langsamer), verängstigte Gesichter + laute Propaganda verraten."""
        dd = int(getattr(self.g, 'district', 0) if d is None else d) % 5
        moods = [self.face_mood(dd, f[0]) for f in RESIDENTS[dd]]
        freunde, angst = moods.count('freund'), moods.count('angst')
        ruf = int(self.district_mem(dd).get('ruf', 0))
        prop = int(self.district_mem(dd).get('propaganda', 50))
        stark = freunde >= 2 or (freunde >= 1 and ruf >= 2)
        verrat = angst >= 2 and prop >= 60
        return {'freunde': freunde, 'angst': angst, 'stark': stark, 'verrat': verrat,
                'label': 'stark' if stark else 'Verrat droht' if verrat else 'schwach',
                'trace_mult': 0.75 if stark else 1.25 if verrat else 1.0,
                'sensor_blind': 25.0 if stark else 0.0}

    def tower_effect(self):
        """Tower-Blick global: Patrouillen-Takt und Trace, fair gedeckelt."""
        t = max(0, min(100, int(self.mem.get('tower_blick', 30))))
        label = ('jagt euch' if t >= 75 else 'wachsam' if t >= 50
                 else 'beobachtet' if t >= 25 else 'schläft fast')
        return {'tower_blick': t, 'label': label,
                'patrol_t': 24.0 if t >= 75 else 64.0 if t <= 20 else None,
                'trace_mult': 1.3 if t >= 75 else 0.85 if t <= 20 else 1.0}

    def zuflucht_effect(self, d=None):
        dm = self.district_mem(d)
        v = max(0, min(5, int(dm.get('zuflucht_vorrat', 0))))
        gefahr = (self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'] and v > 0)
        return {'vorrat': v, 'gefahr': gefahr,
                'label': 'gut versteckt' if v >= 3 else 'kleiner Vorrat' if v else 'leer',
                'rast_waerme': 2.0 * v}

    def _zuflucht_rast(self, g, d):
        """Ebenenstart: Gefahr frisst Vorrat, Not verbraucht ihn sichtbar.
        Rueckgabe +1 verbraucht, -1 gepluendert, 0 nichts."""
        dm = self.district_mem(d); eff = self.zuflucht_effect(d)
        if eff['gefahr']:
            dm['zuflucht_vorrat'] = eff['vorrat'] - 1; save_memory(self.mem)
            try: g.toast('Zuflucht gefunden: Tower-Leute haben ein Hinterzimmer ausgeräumt. Freunde hätten es versteckt - Warnnetz zählt.', (255, 165, 145))
            except Exception: pass
            return -1
        ps = list(getattr(g, 'players', []))
        notlage = (getattr(self, 'warmth', 70.0) < 45 or any(
            float(getattr(p, 'waerme', 80)) < 45 or
            float(getattr(p, 'hp', 100)) < 0.6 * float(getattr(p, 'maxhp', 100)) for p in ps))
        if eff['vorrat'] and notlage:
            dm['zuflucht_vorrat'] = eff['vorrat'] - 1; save_memory(self.mem)
            self.warmth = min(100.0, getattr(self, 'warmth', 70.0) + 15.0)
            for p in ps:
                p.waerme = min(100.0, float(getattr(p, 'waerme', 80)) + 18.0)
                p.hp = min(float(getattr(p, 'maxhp', 100)), float(getattr(p, 'hp', 100)) + 0.08 * float(getattr(p, 'maxhp', 100)))
                p.waerme_mult, p.waerme_cdr = waerme_mult(p.waerme)
            try: g.toast('Zuflucht: Tee, Verband, trockene Handschuhe aus dem Vorrat. Noch %d übrig. Die Stadt passt auf euch auf.' % dm['zuflucht_vorrat'], (170, 255, 210))
            except Exception: pass
            return 1
        return 0

    def werkstatt_effect(self, d=None):
        w = max(0, min(100, int(self.district_mem(d).get('werkstatt', 50))))
        label = ('Werkstätten offen' if w >= 70 else 'repariert, was geht' if w >= 40
                 else 'Ersatzteile knapp' if w >= 20 else 'Läden vernagelt')
        return {'werkstatt': w, 'label': label,
                'ram_mult': 1.3 if w >= 70 else 0.75 if w <= 20 else 1.0,
                'trace_mult': 0.85 if w >= 70 else 1.2 if w <= 20 else 1.0,
                'price_mult': max(0.95, min(1.08, 1.0 + (50 - w) * 0.0016)),
                'patrol_t': 60.0 if w >= 70 else 30.0 if w <= 20 else None}

    def fest_effect(self, d=None):
        """Stadtfest/Trauer aus echtem Zustand: Hoffnung+Gereruecht+Echo+
        Projekte gegen Propaganda. Fest guenstiger/ruhiger/waermer, Trauer
        teuer/Streifen dichter/Kaelte - stille Momente zaehlen dort doppelt."""
        dm = self.district_mem(d); ds = self.district_state(d)
        score = (ds['hoffnung'] + float(dm.get('geruecht', 0)) * 6
                 + int(self.echo(d).get('staerke', 0)) * 4
                 + int(dm.get('projekt_fertig', 0)) * 5 + max(0, int(dm.get('garten', 50)) - 60) * 0.3
                 - int(dm.get('propaganda', 50)) * 0.3)
        art = 'fest' if score >= 82 else 'trauer' if score <= 22 else ''
        eff = {'': (1.0, None, 1.0, 1.0), 'fest': (0.95, 62.0, 0.85, 1.12),
               'trauer': (1.05, 30.0, 1.15, 0.9)}[art]
        return {'art': art, 'score': round(score, 1),
                'title': 'Straßenfest' if art == 'fest' else 'Trauer im Viertel' if art else '',
                'desc': ('Musik, Tee, Kinder mit Laternen: Die Stadt feiert, dass sie noch lebt.' if art == 'fest'
                         else 'Kerzen, leise Straßen, geschlossene Läden: Das Viertel trauert.' if art else ''),
                'price_mult': eff[0], 'patrol_t': eff[1], 'drain_mult': eff[2], 'ram_mult': eff[3]}

    def klinik_effect(self, d=None):
        """Klinik-Netz: Rast-/Stille-Heilung, Preis, Streifen. Tower-Jagd +
        laute Propaganda = Untergrund (halbe Heilung, Trace langsamer),
        blockierte Route halbiert, Schmuggel bringt Medizin durch."""
        dm = self.district_mem(d)
        k = max(0, min(100, int(dm.get('klinik', 50))))
        untergrund = (k >= 40 and self.tower_effect()['tower_blick'] >= 75
                      and int(dm.get('propaganda', 50)) >= 70)
        rast = 0.08 if k >= 70 else 0.04 if k >= 40 else 0.0
        if untergrund:
            rast *= 0.5
        if self.route_effect(d)['art'] == 'blockiert':
            rast *= 0.5
        label = ('Untergrund-Klinik' if untergrund else 'Sanis überall' if k >= 70
                 else 'Nachtapotheke offen' if k >= 40
                 else 'Medizin knapp' if k >= 20 else 'keine Hilfe zu finden')
        return {'klinik': k, 'label': label, 'untergrund': untergrund,
                'rast_heal': rast,
                'quiet_mult': 1.25 if k >= 70 else 0.85 if k <= 20 else 1.0,
                'trace_mult': 0.85 if untergrund else 1.0,
                'price_mult': max(0.96, min(1.07, 1.0 + (50 - k) * 0.0014)),
                'patrol_t': 58.0 if k >= 70 else 30.0 if k <= 20 else None}

    def radio_effect(self, d=None):
        """Piratenradio: Propaganda-Zerfall je Ebene, Geruecht-Reichweite,
        RAM/Trace/Preis/Streifen. Tower-Blick >=85 = Jamming auf halbe Kraft."""
        dm = self.district_mem(d)
        r = max(0, min(100, int(dm.get('radio_netz', 50))))
        gestoert = self.tower_effect()['tower_blick'] >= 85
        eff = r // 2 if gestoert else r
        label = ('gestört vom Tower' if gestoert and r >= 40 else 'Sender überall' if eff >= 70
                 else 'Piratenradio läuft' if eff >= 40
                 else 'nur Rauschen' if eff >= 20 else 'Tower hat das Wort')
        return {'radio': r, 'effektiv': eff, 'gestoert': gestoert, 'label': label,
                'propaganda_decay': -3 if eff >= 70 else 2 if eff <= 20 else 0,
                'rumor_mult': 1.25 if eff >= 70 else 0.8 if eff <= 20 else 1.0,
                'ram_mult': 1.2 if eff >= 70 else 0.85 if eff <= 20 else 1.0,
                'trace_mult': 0.8 if eff >= 70 else 1.2 if eff <= 20 else 1.0,
                'price_mult': 0.98 if eff >= 70 else 1.04 if eff <= 20 else 1.0,
                'patrol_t': 60.0 if eff >= 70 else 28.0 if eff <= 20 else None}

    def waermestuben_effect(self, d=None):
        """Waermestuben (Holz statt Strom): Drain/Tee/Rast/Preis/Streifen.
        Dunkles Energie-Netz wird kompensiert; Tower+Propaganda raeumt offene
        Stuben aus, starkes Warnnetz versteckt sie (gefahr nur als Warnung,
        der Abzug passiert einmal am Ebenenstart in on_floor)."""
        dm = self.district_mem(d)
        w = max(0, min(100, int(dm.get('waermestuben', 50))))
        gefahr = (w >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        drain = 0.78 if w >= 70 else 1.18 if w <= 20 else 1.0
        if w >= 70 and int(dm.get('netz', 50)) <= 20:
            drain *= 0.9  # Holzofen gegen dunkles Netz
        label = ('Öfen überall' if w >= 70 else 'Tee-Küchen offen' if w >= 40
                 else 'wenige warme Räume' if w >= 20 else 'alle Türen zu')
        return {'waermestuben': w, 'label': label, 'gefahr': gefahr,
                'drain_mult': drain,
                'tee_mult': 1.35 if w >= 70 else 0.65 if w <= 20 else 1.0,
                'rast_waerme': 8.0 if w >= 70 else -5.0 if w <= 20 else 0.0,
                'price_mult': 0.97 if w >= 70 else 1.05 if w <= 20 else 1.0,
                'patrol_t': 58.0 if w >= 70 else 30.0 if w <= 20 else None}

    def garten_effect(self, d=None):
        """Saatgut/Gaerten: Stufe aus Gesundheit+Wachstum+Jahreszeit.
        Wirkung Preis/Streifen/Drain/Tee/Rast, fair gedeckelt."""
        dm = self.district_mem(d)
        g = max(0, min(100, int(dm.get('garten', 50) or 0)))
        w = max(0, min(100, int(dm.get('wachstum', 0))))
        saat = max(0, min(5, int(dm.get('saatgut', 0))))
        season = getattr(self.g, 'season', 'winter')
        gefahr = (g >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        if w >= 100:
            label = 'Ernte bereit'
        elif g <= 20:
            label = 'Beete zertrampelt'
        elif season == 'winter':
            label = 'Saatgut-Kammer' if saat else 'kein Saatgut'
        elif w >= 60:
            label = 'grüne Dächer'
        elif w > 0:
            label = 'Keimlinge'
        else:
            label = 'bereit zum Pflanzen' if saat else 'kein Saatgut'
        stark, schwach = g >= 70, g <= 20
        return {'garten': g, 'wachstum': w, 'saatgut': saat, 'label': label,
                'gefahr': gefahr, 'ernte_bereit': w >= 100,
                'price_mult': 0.96 if stark else 1.05 if schwach else 1.0,
                'patrol_t': 58.0 if stark else 30.0 if schwach else None,
                'drain_mult': 0.93 if stark else 1.0,
                'tee_mult': 1.25 if stark else 0.8 if schwach else 1.0,
                'rast_waerme': 6.0 if stark else -3.0 if schwach else 0.0,
                'quiet_mult': 1.15 if stark else 0.9 if schwach else 1.0}

    def _garten_ebene(self, g, d):
        """Ebenenstart: pflanzen, wachsen, ernten, beschlagnahmen.
        Rueckgabe dict mit Ereignis fuer Toast/Test; veraendert Gedächtnis echt."""
        dm = self.district_mem(d)
        season = getattr(g, 'season', 'winter')
        front = getattr(self, 'front_key', 'klar')
        eff = self.garten_effect(d)
        ereignis = ''
        # Tower beschlagnahmt sichtbare Gaerten, Warnnetz versteckt sie.
        if eff['gefahr']:
            dm['garten'] = max(0, eff['garten'] - 12)
            dm['wachstum'] = eff['wachstum'] // 2
            dm['saatgut'] = max(0, eff['saatgut'] - 1)
            ereignis = 'beschlagnahmt'
            eff = self.garten_effect(d)
        # Piratenradio organisiert Saatgut-Tausch: Nachbar mit Ueberschuss hilft.
        if eff['saatgut'] == 0 and self.radio_effect(d)['effektiv'] >= 70:
            for j in ((d - 1) % 5, (d + 1) % 5):
                nb = self.mem['viertel'][str(j)]
                if int(nb.get('saatgut', 0)) > 2:
                    nb['saatgut'] = int(nb['saatgut']) - 1
                    dm['saatgut'] = 1
                    ereignis = ereignis or 'saatgut_tausch'
                    eff = self.garten_effect(d)
                    break
        # Pflanzen: nur wenn Beete nicht zerstoert sind und Samen da ist.
        if season in ('spring', 'summer') and eff['wachstum'] == 0 and eff['saatgut'] > 0 and eff['garten'] >= 20:
            dm['saatgut'] = eff['saatgut'] - 1
            dm['wachstum'] = 10
            ereignis = ereignis or 'gepflanzt'
            eff = self.garten_effect(d)
        # Wachstum: Jahreszeit + Front + Infrastruktur. Hitze ohne Strom
        # verdurstet, Regen hilft, Kaltfront bremst, Klinik-Kraeuter pflegen,
        # Waermestuben sind im Winter Gewaechshaus statt Frosttod.
        if eff['wachstum'] > 0 and eff['garten'] >= 20:
            delta = WACHSTUM_SAISON.get(season, 0)
            if front == 'regenfront':
                delta += 10
            elif front == 'hitze':
                delta += 5 if int(dm.get('netz', 50)) >= 70 else -15
            elif front == 'kaltfront':
                delta -= 15
            elif front == 'nebelbank':
                delta += 5
            if int(dm.get('klinik', 50)) >= 70:
                delta += 5
            if season == 'winter' and int(dm.get('waermestuben', 50)) >= 70:
                delta += 10
            if self.route_effect(d)['art'] == 'blockiert':
                delta -= 10  # kein Duenger, kein Wasser von aussen
            _w = int(dm.get('wasser', 50))
            delta += 10 if _w >= 70 else -12 if _w <= 20 else 0  # Giessen oder Durst
            dm['wachstum'] = max(0, min(100, eff['wachstum'] + delta))
            if season == 'winter' and int(dm.get('waermestuben', 50)) < 70 and dm['wachstum'] < 100:
                dm['wachstum'] = dm['wachstum'] // 2  # Frost nimmt die Haelfte
            eff = self.garten_effect(d)
        # Ernte: Ertrag aus Gesundheit, Route entscheidet Verteilung,
        # Saatgut kehrt zurueck (Kreislauf), Stadt erinnert sich.
        ertrag = 0
        if eff['ernte_bereit']:
            ertrag = 1 + eff['garten'] // 35
            route = self.route_effect(d)['art']
            if route == 'blockiert':
                ertrag = max(1, ertrag // 2)
            dm['versorgung'] = max(0, min(100, int(dm.get('versorgung', 50)) + 4 * ertrag))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 3 * ertrag))
            dm['stadt_schuld'] = max(-5, min(5, int(dm.get('stadt_schuld', 0)) + 1))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.4))
            dm['saatgut'] = max(0, min(5, int(dm.get('saatgut', 0)) + 1))
            if ertrag >= 2:
                dm['zuflucht_vorrat'] = max(0, min(5, int(dm.get('zuflucht_vorrat', 0)) + 1))
            dm['wachstum'] = 20 if season == 'autumn' else 0
            ereignis = 'ernte'
            eff = self.garten_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, 'ertrag': ertrag, **eff}

    def archiv_effect(self, d=None):
        """Archiv der Namen: Preis/Streifen/Trace/Geruecht/Propaganda/Stille."""
        dm = self.district_mem(d)
        a = max(0, min(100, int(dm.get('archiv', 50) or 0)))
        namen = max(0, int(dm.get('namen', 0)))
        neu = max(0, namen - int(dm.get('namen_gesendet', 0)))
        gefahr = (a >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Namen bewahrt' if a >= 70 else 'Akten lueckenhaft' if a >= 40
                 else 'Akten verbrannt' if a <= 20 else 'Zensur droht')
        stark, schwach = a >= 70, a <= 20
        return {'archiv': a, 'namen': namen, 'namen_neu': neu, 'label': label,
                'gefahr': gefahr, 'sendebereit': neu >= 3 and self.radio_effect(d)['effektiv'] >= 70,
                'price_mult': 0.97 if stark else 1.04 if schwach else 1.0,
                'patrol_t': 60.0 if stark else 28.0 if schwach else None,
                'trace_mult': 0.8 if stark else 1.15 if schwach else 1.0,
                'rumor_mult': 1.25 if stark else 0.8 if schwach else 1.0,
                'propaganda_decay': -3 if stark else 2 if schwach else 0,
                'quiet_mult': 1.2 if stark else 0.9 if schwach else 1.0,
                'rast_waerme': 4.0 if stark else -3.0 if schwach else 0.0}

    def _archiv_ebene(self, g, d):
        """Ebenenstart: Zensur-Razzia oder Namen-Sendung per Piratenradio.
        Razzia frisst Akten+Namen; Sendung braucht 3 neue Namen + starkes
        Radio, kostet Tower-Aufmerksamkeit, kauft Wahrheit mit Sichtbarkeit."""
        dm = self.district_mem(d)
        eff = self.archiv_effect(d)
        ereignis = ''
        if eff['gefahr']:
            dm['archiv'] = max(0, eff['archiv'] - 14)
            dm['namen'] = max(0, eff['namen'] - 2)
            dm['namen_gesendet'] = min(dm['namen'], int(dm.get('namen_gesendet', 0)))
            dm['propaganda'] = max(0, min(100, int(dm.get('propaganda', 50)) + 5))
            ereignis = 'zensur'
            eff = self.archiv_effect(d)
        elif eff['sendebereit']:
            dm['namen_gesendet'] = eff['namen']
            dm['propaganda'] = max(0, min(100, int(dm.get('propaganda', 50)) - 8))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 4))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.3))
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 3))
            ereignis = 'namen_sendung'
            eff = self.archiv_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def wasser_effect(self, d=None):
        """Wasser/Brunnen: Preis/Streifen/Drain/Tee/Rast/Stille, Gefahr wie Stuben."""
        dm = self.district_mem(d)
        w = max(0, min(100, int(dm.get('wasser', 50) or 0)))
        brunnen = max(0, min(5, int(dm.get('brunnen', 0))))
        gefahr = (w >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Brunnen laufen' if w >= 70 else 'Wasser rationiert' if w >= 40
                 else 'Schlangen am Hahn' if w >= 20 else 'Hähne trocken')
        stark, schwach = w >= 70, w <= 20
        return {'wasser': w, 'brunnen': brunnen, 'label': label, 'gefahr': gefahr,
                'price_mult': 0.96 if stark else 1.06 if schwach else 1.0,
                'patrol_t': 58.0 if stark else 30.0 if schwach else None,
                'drain_mult': 0.94 if stark else 1.08 if schwach else 1.0,
                'tee_mult': 1.3 if stark else 0.7 if schwach else 1.0,
                'rast_waerme': 5.0 if stark else -4.0 if schwach else 0.0,
                'quiet_mult': 1.1 if stark else 0.92 if schwach else 1.0}

    def _wasser_ebene(self, g, d):
        """Ebenenstart: Abstellung, Notbrunnen, Regen, Frost, Durst, Nachbarhilfe."""
        dm = self.district_mem(d)
        season, front = getattr(g, 'season', 'winter'), getattr(self, 'front_key', 'klar')
        eff, ereignis = self.wasser_effect(d), ''
        if eff['gefahr']:
            dm['wasser'] = max(0, eff['wasser'] - 12)
            dm['brunnen'] = max(0, eff['brunnen'] - 1)
            ereignis = 'abgestellt'; eff = self.wasser_effect(d)
        # Nachbar-Ueberschuss per Piratenradio: Wasser wandert wie Saatgut.
        if eff['wasser'] <= 20 and self.radio_effect(d)['effektiv'] >= 70:
            for j in ((d - 1) % 5, (d + 1) % 5):
                nb = self.mem['viertel'][str(j)]
                if int(nb.get('wasser', 50) or 0) > 75:
                    nb['wasser'] = int(nb['wasser']) - 8
                    dm['wasser'] = min(100, eff['wasser'] + 10)
                    ereignis = ereignis or 'nachbar_wasser'; eff = self.wasser_effect(d)
                    break
        # Notbrunnen: Reserve wird nur bei echter Knappheit geoeffnet.
        if eff['wasser'] <= 20 and eff['brunnen'] > 0:
            dm['brunnen'] = eff['brunnen'] - 1
            dm['wasser'] = min(100, eff['wasser'] + 12)
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 2))
            ereignis = ereignis or 'notbrunnen'; eff = self.wasser_effect(d)
        if front == 'regenfront' and eff['wasser'] >= 40 and eff['brunnen'] < 5:
            dm['brunnen'] = eff['brunnen'] + 1
            ereignis = ereignis or 'regen_brunnen'; eff = self.wasser_effect(d)
        if front == 'kaltfront' and int(dm.get('netz', 50)) < 40 and int(dm.get('waermestuben', 50)) < 70:
            dm['wasser'] = max(0, eff['wasser'] - 8)
            ereignis = ereignis or 'eingefroren'; eff = self.wasser_effect(d)
        elif (season == 'summer' or front == 'hitze') and eff['wasser'] < 70:
            dm['wasser'] = max(0, eff['wasser'] - 6)
            ereignis = ereignis or 'durst'; eff = self.wasser_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def schulweg_effect(self, d=None):
        """Schulweg/Kinder: Preis/Streifen/Trace/Rast/Stille, Einschuechterungs-Gefahr."""
        dm = self.district_mem(d)
        s = max(0, min(100, int(dm.get('schulweg', 50) or 0)))
        gefahr = (s >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Kinder lachen' if s >= 70 else 'Schulweg belebt' if s >= 40
                 else 'Kinder bleiben drinnen' if s >= 20 else 'Schulweg leer')
        stark, schwach = s >= 70, s <= 20
        return {'schulweg': s, 'label': label, 'gefahr': gefahr,
                'price_mult': 0.97 if stark else 1.05 if schwach else 1.0,
                'patrol_t': 62.0 if stark else 28.0 if schwach else None,
                'trace_mult': 0.9 if stark else 1.1 if schwach else 1.0,
                'rast_waerme': 4.0 if stark else -3.0 if schwach else 0.0,
                'quiet_mult': 1.15 if stark else 0.9 if schwach else 1.0}

    def _schulweg_ebene(self, g, d):
        """Ebenenstart: Einschuechterung oder Kinder-Gruss; Sicherheit/Bibliothek tragen."""
        dm = self.district_mem(d)
        eff, ereignis = self.schulweg_effect(d), ''
        if eff['gefahr']:
            dm['schulweg'] = max(0, eff['schulweg'] - 12)
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) - 3))
            ereignis = 'eingeschuechtert'; eff = self.schulweg_effect(d)
        elif eff['schulweg'] >= 70:
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 2))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.2))
            ereignis = 'kinder_gruss'
        elif eff['schulweg'] <= 20:
            dm['sicherheit'] = max(0, min(100, int(dm.get('sicherheit', 50)) - 2))
            ereignis = 'schulweg_leer'
        if int(dm.get('sicherheit', 50)) >= 70 and int(dm.get('bibliothek', 50)) >= 70:
            dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 3))
            eff = self.schulweg_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def bibliothek_effect(self, d=None):
        """Offene Bibliothek: Preis/Streifen/Trace/Geruecht/Propaganda/RAM/Stille."""
        dm = self.district_mem(d)
        b = max(0, min(100, int(dm.get('bibliothek', 50) or 0)))
        buecher = max(0, int(dm.get('buecher', 0)))
        gefahr = (b >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Lesesaal offen' if b >= 70 else 'Bücher wandern' if b >= 40
                 else 'Regale leer' if b >= 20 else 'Bücher verbrannt')
        stark, schwach = b >= 70, b <= 20
        return {'bibliothek': b, 'buecher': buecher, 'label': label, 'gefahr': gefahr,
                'lesekreis_bereit': buecher >= 3 and (int(dm.get('archiv', 50)) >= 70
                                                     or self.radio_effect(d)['effektiv'] >= 70),
                'price_mult': 0.97 if stark else 1.04 if schwach else 1.0,
                'patrol_t': 60.0 if stark else 28.0 if schwach else None,
                'trace_mult': 0.85 if stark else 1.12 if schwach else 1.0,
                'rumor_mult': 1.2 if stark else 0.85 if schwach else 1.0,
                'propaganda_decay': -3 if stark else 2 if schwach else 0,
                'ram_mult': 1.15 if stark else 0.9 if schwach else 1.0,
                'quiet_mult': 1.2 if stark else 0.9 if schwach else 1.0,
                'rast_waerme': 3.0 if stark else -2.0 if schwach else 0.0}

    def _bibliothek_ebene(self, g, d):
        """Ebenenstart: Zensur-Razzia oder Lesekreis aus 3 Buechern."""
        dm = self.district_mem(d)
        eff, ereignis = self.bibliothek_effect(d), ''
        if eff['gefahr']:
            dm['bibliothek'] = max(0, eff['bibliothek'] - 14)
            dm['buecher'] = max(0, eff['buecher'] - 2)
            dm['propaganda'] = max(0, min(100, int(dm.get('propaganda', 50)) + 5))
            ereignis = 'bibliothek_raz'; eff = self.bibliothek_effect(d)
        elif eff['lesekreis_bereit']:
            dm['buecher'] = eff['buecher'] - 3
            dm['propaganda'] = max(0, min(100, int(dm.get('propaganda', 50)) - 6))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 4))
            dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 6))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.3))
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 2))
            ereignis = 'lesekreis'; eff = self.bibliothek_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}


    def nachtbus_effect(self, d=None):
        """Nachtbus: Preis/Streifen/Trace/Geruecht/Rast, Kontroll-Gefahr, Nachtfahrt."""
        dm = self.district_mem(d)
        b = max(0, min(100, int(dm.get('nachtbus', 50) or 0)))
        karten = max(0, int(dm.get('fahrkarten', 0)))
        gefahr = (b >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Busse fahren' if b >= 70 else 'Linien duenn' if b >= 40
                 else 'Haltestellen leer' if b >= 20 else 'Keine Busse')
        stark, schwach = b >= 70, b <= 20
        notlage = (self.route_effect(d)['art'] == 'blockiert'
                   or int(dm.get('klinik', 50)) <= 20
                   or int(dm.get('schulweg', 50)) <= 20)
        return {'nachtbus': b, 'fahrkarten': karten, 'label': label, 'gefahr': gefahr,
                'fahrt_bereit': karten >= 2 and notlage,
                'price_mult': 0.97 if stark else 1.05 if schwach else 1.0,
                'patrol_t': 62.0 if stark else 28.0 if schwach else None,
                'trace_mult': 0.9 if stark else 1.1 if schwach else 1.0,
                'rumor_mult': 1.25 if stark else 0.85 if schwach else 1.0,
                'rast_waerme': 4.0 if stark else -3.0 if schwach else 0.0,
                'quiet_mult': 1.1 if stark else 0.9 if schwach else 1.0}

    def _nachtbus_ebene(self, g, d):
        """Ebenenstart: Haltestellen-Kontrolle oder Nachtfahrt durch die Not."""
        dm = self.district_mem(d)
        eff, ereignis = self.nachtbus_effect(d), ''
        if eff['gefahr']:
            dm['nachtbus'] = max(0, eff['nachtbus'] - 14)
            dm['fahrkarten'] = max(0, eff['fahrkarten'] - 2)
            dm['propaganda'] = max(0, min(100, int(dm.get('propaganda', 50)) + 4))
            ereignis = 'bus_kontrolle'; eff = self.nachtbus_effect(d)
        elif eff['fahrt_bereit']:
            dm['fahrkarten'] = eff['fahrkarten'] - 2
            dm['versorgung'] = max(0, min(100, int(dm.get('versorgung', 50)) + 6))
            dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 4))
            dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 4))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 3))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.2))
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 2))
            ereignis = 'nachtfahrt'; eff = self.nachtbus_effect(d)
        if int(dm.get('netz', 50)) >= 70:  # Strom traegt Fahrplan + Anzeigen
            dm['nachtbus'] = max(0, min(100, int(dm.get('nachtbus', 50)) + 3))
            eff = self.nachtbus_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def tauschregal_effect(self, d=None):
        """Tauschregal: Preis/Streifen/RAM/Rast/Stille, Beschlagnahme, Ausleihe."""
        dm = self.district_mem(d)
        t = max(0, min(100, int(dm.get('tauschregal', 50) or 0)))
        werkzeuge = max(0, int(dm.get('werkzeuge', 0)))
        gefahr = (t >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Regale voll' if t >= 70 else 'Teilen laeuft' if t >= 40
                 else 'Regale leer' if t >= 20 else 'Pluenderung')
        stark, schwach = t >= 70, t <= 20
        return {'tauschregal': t, 'werkzeuge': werkzeuge, 'label': label, 'gefahr': gefahr,
                'ausleihe_bereit': werkzeuge >= 3 and (bool(dm.get('projekt_art'))
                                    or int(dm.get('werkstatt', 50)) <= 20),
                'price_mult': 0.94 if stark else 1.06 if schwach else 1.0,
                'patrol_t': 58.0 if stark else 28.0 if schwach else None,
                'ram_mult': 1.1 if stark else 0.92 if schwach else 1.0,
                'trace_mult': 0.92 if stark else 1.08 if schwach else 1.0,
                'rast_waerme': 3.0 if stark else -2.0 if schwach else 0.0,
                'quiet_mult': 1.1 if stark else 0.92 if schwach else 1.0}

    def _tauschregal_ebene(self, g, d):
        """Ebenenstart: Beschlagnahme oder Werkzeug-Ausleihe fuer Projekt/Werkstatt."""
        dm = self.district_mem(d)
        eff, ereignis = self.tauschregal_effect(d), ''
        if eff['gefahr']:
            dm['tauschregal'] = max(0, eff['tauschregal'] - 14)
            dm['werkzeuge'] = max(0, eff['werkzeuge'] - 2)
            dm['versorgung'] = max(0, min(100, int(dm.get('versorgung', 50)) - 4))
            ereignis = 'regal_beschlagnahmt'; eff = self.tauschregal_effect(d)
        elif eff['ausleihe_bereit']:
            dm['werkzeuge'] = eff['werkzeuge'] - 3
            if dm.get('projekt_art'):
                dm['projekt_fortschritt'] = min(99, int(dm.get('projekt_fortschritt', 0)) + 20)
            dm['werkstatt'] = max(0, min(100, int(dm.get('werkstatt', 50)) + 8))
            dm['versorgung'] = max(0, min(100, int(dm.get('versorgung', 50)) + 4))
            dm['stadt_schuld'] = max(-5, min(5, int(dm.get('stadt_schuld', 0)) + 1))
            ereignis = 'ausleihe'; eff = self.tauschregal_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def chor_effect(self, d=None):
        """Chor: Preis/Streifen/Trace/Geruecht/Propaganda/Stille, Verbot, Konzert."""
        dm = self.district_mem(d)
        c = max(0, min(100, int(dm.get('chor', 50) or 0)))
        lieder = max(0, int(dm.get('lieder', 0)))
        gefahr = (c >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Chor singt' if c >= 70 else 'Proben laufen' if c >= 40
                 else 'Saele leer' if c >= 20 else 'Singen verboten')
        stark, schwach = c >= 70, c <= 20
        return {'chor': c, 'lieder': lieder, 'label': label, 'gefahr': gefahr,
                'konzert_bereit': lieder >= 3 and (self.radio_effect(d)['effektiv'] >= 70
                                   or self.fest_effect(d)['art'] in ('fest', 'trauer')),
                'price_mult': 0.97 if stark else 1.04 if schwach else 1.0,
                'patrol_t': 60.0 if stark else 28.0 if schwach else None,
                'trace_mult': 0.88 if stark else 1.1 if schwach else 1.0,
                'rumor_mult': 1.2 if stark else 0.85 if schwach else 1.0,
                'propaganda_decay': -3 if stark else 2 if schwach else 0,
                'quiet_mult': 1.25 if stark else 0.9 if schwach else 1.0,
                'rast_waerme': 4.0 if stark else -2.0 if schwach else 0.0}

    def _chor_ebene(self, g, d):
        """Ebenenstart: Versammlungsverbot oder Konzert aus 3 Liedern."""
        dm = self.district_mem(d)
        eff, ereignis = self.chor_effect(d), ''
        if eff['gefahr']:
            dm['chor'] = max(0, eff['chor'] - 14)
            dm['lieder'] = max(0, eff['lieder'] - 2)
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) - 4))
            ereignis = 'chor_verbot'; eff = self.chor_effect(d)
        elif eff['konzert_bereit']:
            dm['lieder'] = eff['lieder'] - 3
            dm['propaganda'] = max(0, min(100, int(dm.get('propaganda', 50)) - 6))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 5))
            dm['bibliothek'] = max(0, min(100, int(dm.get('bibliothek', 50)) + 3))
            dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 3))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.3))
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 2))
            ereignis = 'konzert'; eff = self.chor_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}


    def botennetz_effect(self, d=None):
        """Botennetz: Preis/Streifen/Trace/Geruecht/RAM/Rast/Stille, Kontrolle, Lieferung."""
        dm = self.district_mem(d)
        b = max(0, min(100, int(dm.get('botennetz', 50) or 0)))
        pakete = max(0, int(dm.get('pakete', 0)))
        gefahr = (b >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Boten fahren' if b >= 70 else 'Routen duenn' if b >= 40
                 else 'Treffpunkte leer' if b >= 20 else 'Keine Boten')
        stark, schwach = b >= 70, b <= 20
        notlage = (self.route_effect(d)['art'] == 'blockiert'
                   or int(dm.get('klinik', 50)) <= 20
                   or int(dm.get('versorgung', 50)) <= 30)
        return {'botennetz': b, 'pakete': pakete, 'label': label, 'gefahr': gefahr,
                'lieferung_bereit': pakete >= 3 and notlage,
                'price_mult': 0.97 if stark else 1.05 if schwach else 1.0,
                'patrol_t': 60.0 if stark else 28.0 if schwach else None,
                'trace_mult': 0.88 if stark else 1.1 if schwach else 1.0,
                'rumor_mult': 1.3 if stark else 0.85 if schwach else 1.0,
                'ram_mult': 1.08 if stark else 0.92 if schwach else 1.0,
                'rast_waerme': 3.0 if stark else -2.0 if schwach else 0.0,
                'quiet_mult': 1.1 if stark else 0.92 if schwach else 1.0}

    def _botennetz_ebene(self, g, d):
        """Ebenenstart: Taschen-Kontrolle oder Lieferung durch die Not."""
        dm = self.district_mem(d)
        eff, ereignis = self.botennetz_effect(d), ''
        if eff['gefahr']:
            dm['botennetz'] = max(0, eff['botennetz'] - 14)
            dm['pakete'] = max(0, eff['pakete'] - 2)
            dm['propaganda'] = max(0, min(100, int(dm.get('propaganda', 50)) + 4))
            ereignis = 'boten_kontrolle'; eff = self.botennetz_effect(d)
        elif eff['lieferung_bereit']:
            dm['pakete'] = eff['pakete'] - 3
            dm['versorgung'] = max(0, min(100, int(dm.get('versorgung', 50)) + 5))
            dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 4))
            dm['archiv'] = max(0, min(100, int(dm.get('archiv', 50)) + 3))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 3))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.2))
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 2))
            ereignis = 'lieferung'; eff = self.botennetz_effect(d)
        if int(dm.get('nachtbus', 50)) >= 70:  # Bus + Boten = Wege offen
            dm['botennetz'] = max(0, min(100, int(dm.get('botennetz', 50)) + 3))
            eff = self.botennetz_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def kueche_effect(self, d=None):
        """Gemeinschaftskueche: Preis/Streifen/Drain/Rast/Stille, Schliessung, Essen."""
        dm = self.district_mem(d)
        k = max(0, min(100, int(dm.get('kueche', 50) or 0)))
        mahlzeiten = max(0, int(dm.get('mahlzeiten', 0)))
        gefahr = (k >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Toepfe voll' if k >= 70 else 'Suppe laeuft' if k >= 40
                 else 'Kueche kalt' if k >= 20 else 'Kueche geschlossen')
        stark, schwach = k >= 70, k <= 20
        notlage = (int(dm.get('versorgung', 50)) <= 30
                   or int(dm.get('waermestuben', 50)) <= 20
                   or self.fest_effect(d)['art'] == 'trauer')
        return {'kueche': k, 'mahlzeiten': mahlzeiten, 'label': label, 'gefahr': gefahr,
                'essen_bereit': mahlzeiten >= 3 and notlage,
                'price_mult': 0.95 if stark else 1.06 if schwach else 1.0,
                'patrol_t': 58.0 if stark else 28.0 if schwach else None,
                'drain_mult': 0.9 if stark else 1.08 if schwach else 1.0,
                'rast_waerme': 6.0 if stark else -3.0 if schwach else 0.0,
                'quiet_mult': 1.2 if stark else 0.9 if schwach else 1.0}

    def _kueche_ebene(self, g, d):
        """Ebenenstart: Kuechen-Schliessung oder gemeinsames Essen in der Not."""
        dm = self.district_mem(d)
        eff, ereignis = self.kueche_effect(d), ''
        if eff['gefahr']:
            dm['kueche'] = max(0, eff['kueche'] - 14)
            dm['mahlzeiten'] = max(0, eff['mahlzeiten'] - 2)
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) - 4))
            ereignis = 'kueche_geschlossen'; eff = self.kueche_effect(d)
        elif eff['essen_bereit']:
            dm['mahlzeiten'] = eff['mahlzeiten'] - 3
            dm['versorgung'] = max(0, min(100, int(dm.get('versorgung', 50)) + 5))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 5))
            dm['zuflucht_vorrat'] = max(0, min(5, int(dm.get('zuflucht_vorrat', 0)) + 1))
            dm['stadt_schuld'] = max(-5, min(5, int(dm.get('stadt_schuld', 0)) + 1))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.3))
            self.warmth = min(100.0, getattr(self, 'warmth', 70.0) + 10.0)
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 2))
            ereignis = 'gemeinsames_essen'; eff = self.kueche_effect(d)
        if int(dm.get('garten', 50)) >= 70:  # Ernte fuellt Toepfe
            dm['kueche'] = max(0, min(100, int(dm.get('kueche', 50)) + 3))
            eff = self.kueche_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def kleiderkammer_effect(self, d=None):
        """Kleiderkammer: Preis/Streifen/Drain/Rast/Stille, Beschlagnahme, Ausgabe."""
        dm = self.district_mem(d)
        k = max(0, min(100, int(dm.get('kleiderkammer', 50) or 0)))
        maentel = max(0, int(dm.get('maentel', 0)))
        gefahr = (k >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Regale voll' if k >= 70 else 'Sortieren laeuft' if k >= 40
                 else 'Regale leer' if k >= 20 else 'Kammer gepluendert')
        stark, schwach = k >= 70, k <= 20
        notlage = (int(dm.get('schulweg', 50)) <= 20
                   or int(dm.get('waermestuben', 50)) <= 20
                   or int(dm.get('netz', 50)) <= 20)
        return {'kleiderkammer': k, 'maentel': maentel, 'label': label, 'gefahr': gefahr,
                'ausgabe_bereit': maentel >= 3 and notlage,
                'price_mult': 0.97 if stark else 1.04 if schwach else 1.0,
                'patrol_t': 58.0 if stark else 28.0 if schwach else None,
                'drain_mult': 0.88 if stark else 1.1 if schwach else 1.0,
                'rast_waerme': 5.0 if stark else -3.0 if schwach else 0.0,
                'quiet_mult': 1.15 if stark else 0.9 if schwach else 1.0}

    def _kleiderkammer_ebene(self, g, d):
        """Ebenenstart: Beschlagnahme oder Maentel-Ausgabe gegen die Kaelte."""
        dm = self.district_mem(d)
        eff, ereignis = self.kleiderkammer_effect(d), ''
        if eff['gefahr']:
            dm['kleiderkammer'] = max(0, eff['kleiderkammer'] - 14)
            dm['maentel'] = max(0, eff['maentel'] - 2)
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) - 4))
            ereignis = 'kammer_beschlagnahmt'; eff = self.kleiderkammer_effect(d)
        elif eff['ausgabe_bereit']:
            dm['maentel'] = eff['maentel'] - 3
            dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 5))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 4))
            dm['waermestuben'] = max(0, min(100, int(dm.get('waermestuben', 50)) + 4))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.2))
            self.warmth = min(100.0, getattr(self, 'warmth', 70.0) + 8.0)
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 2))
            ereignis = 'maentel_ausgabe'; eff = self.kleiderkammer_effect(d)
        if int(dm.get('tauschregal', 50)) >= 70:  # Teilen sortiert mit
            dm['kleiderkammer'] = max(0, min(100, int(dm.get('kleiderkammer', 50)) + 3))
            eff = self.kleiderkammer_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def fotolabor_effect(self, d=None):
        """Fotolabor: Preis/Streifen/Trace/Geruecht/RAM/Rast/Stille/Propaganda, Razzia, Ausstellung."""
        dm = self.district_mem(d)
        f = max(0, min(100, int(dm.get('fotolabor', 50) or 0)))
        beweise = max(0, int(dm.get('beweise', 0)))
        gefahr = (f >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Dunkelkammer offen' if f >= 70 else 'Filme trocknen' if f >= 40
                 else 'Kameras versteckt' if f >= 20 else 'Filme verbrannt')
        stark, schwach = f >= 70, f <= 20
        notlage = (int(dm.get('propaganda', 50)) >= 55
                   or int(dm.get('archiv', 50)) <= 20
                   or int(dm.get('radio_netz', 50)) >= 70)
        return {'fotolabor': f, 'beweise': beweise, 'label': label, 'gefahr': gefahr,
                'ausstellung_bereit': beweise >= 3 and notlage,
                'price_mult': 0.97 if stark else 1.05 if schwach else 1.0,
                'patrol_t': 58.0 if stark else 28.0 if schwach else None,
                'trace_mult': 0.88 if stark else 1.1 if schwach else 1.0,
                'rumor_mult': 1.25 if stark else 0.85 if schwach else 1.0,
                'ram_mult': 1.08 if stark else 0.92 if schwach else 1.0,
                'propaganda_decay': -2 if stark else 1 if schwach else 0,
                'rast_waerme': 2.0 if stark else -2.0 if schwach else 0.0,
                'quiet_mult': 1.12 if stark else 0.92 if schwach else 1.0}

    def _fotolabor_ebene(self, g, d):
        """Ebenenstart: Kamera-Razzia oder Beweisfoto-Ausstellung gegen Luegen."""
        dm = self.district_mem(d)
        eff, ereignis = self.fotolabor_effect(d), ''
        if eff['gefahr']:
            dm['fotolabor'] = max(0, eff['fotolabor'] - 14)
            dm['beweise'] = max(0, eff['beweise'] - 2)
            dm['propaganda'] = max(0, min(100, int(dm.get('propaganda', 50)) + 4))
            ereignis = 'kamera_raz'; eff = self.fotolabor_effect(d)
        elif eff['ausstellung_bereit']:
            dm['beweise'] = eff['beweise'] - 3
            dm['propaganda'] = max(0, min(100, int(dm.get('propaganda', 50)) - 7))
            dm['archiv'] = max(0, min(100, int(dm.get('archiv', 50)) + 5))
            dm['brandwache'] = max(0, min(100, int(dm.get('brandwache', 50)) + 3))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 4))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.3))
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 2))
            ereignis = 'beweis_ausstellung'; eff = self.fotolabor_effect(d)
        if int(dm.get('archiv', 50)) >= 70:  # Namen + Gesichter = Wahrheit
            dm['fotolabor'] = max(0, min(100, int(dm.get('fotolabor', 50)) + 3))
            eff = self.fotolabor_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def brandwache_effect(self, d=None):
        """Brandwache: Preis/Streifen/Drain/Rast/Stille, Verbot, Einsatz."""
        dm = self.district_mem(d)
        b = max(0, min(100, int(dm.get('brandwache', 50) or 0)))
        loeschmittel = max(0, int(dm.get('loeschmittel', 0)))
        gefahr = (b >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Eimerkette bereit' if b >= 70 else 'Depots halb voll' if b >= 40
                 else 'Eimer leer' if b >= 20 else 'Keine Wache')
        stark, schwach = b >= 70, b <= 20
        notlage = (int(dm.get('waermestuben', 50)) <= 20
                   or int(dm.get('kueche', 50)) <= 20
                   or int(dm.get('archiv', 50)) <= 20
                   or int(dm.get('netz', 50)) <= 20)
        return {'brandwache': b, 'loeschmittel': loeschmittel, 'label': label, 'gefahr': gefahr,
                'einsatz_bereit': loeschmittel >= 3 and notlage,
                'price_mult': 0.97 if stark else 1.05 if schwach else 1.0,
                'patrol_t': 60.0 if stark else 26.0 if schwach else None,
                'drain_mult': 0.94 if stark else 1.08 if schwach else 1.0,
                'rast_waerme': 4.0 if stark else -3.0 if schwach else 0.0,
                'quiet_mult': 1.1 if stark else 0.9 if schwach else 1.0}

    def _brandwache_ebene(self, g, d):
        """Ebenenstart: Wachen-Verbot oder Brand-Einsatz rettet Stuben/Kueche/Archiv."""
        dm = self.district_mem(d)
        eff, ereignis = self.brandwache_effect(d), ''
        if eff['gefahr']:
            dm['brandwache'] = max(0, eff['brandwache'] - 14)
            dm['loeschmittel'] = max(0, eff['loeschmittel'] - 2)
            dm['sicherheit'] = max(0, min(100, int(dm.get('sicherheit', 50)) - 4))
            ereignis = 'wache_verboten'; eff = self.brandwache_effect(d)
        elif eff['einsatz_bereit']:
            dm['loeschmittel'] = eff['loeschmittel'] - 3
            dm['sicherheit'] = max(0, min(100, int(dm.get('sicherheit', 50)) + 5))
            dm['archiv'] = max(0, min(100, int(dm.get('archiv', 50)) + 3))
            dm['kueche'] = max(0, min(100, int(dm.get('kueche', 50)) + 3))
            dm['waermestuben'] = max(0, min(100, int(dm.get('waermestuben', 50)) + 3))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 3))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.2))
            self.warmth = min(100.0, getattr(self, 'warmth', 70.0) + 6.0)
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 2))
            ereignis = 'brand_einsatz'; eff = self.brandwache_effect(d)
        if int(dm.get('wasser', 50)) >= 70:  # Brunnen fuellen Eimer
            dm['brandwache'] = max(0, min(100, int(dm.get('brandwache', 50)) + 3))
            eff = self.brandwache_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def tierstation_effect(self, d=None):
        """Tierstation: Preis/Streifen/Drain/Trace/Geruecht/Rast/Stille, Raeumung, Vermittlung."""
        dm = self.district_mem(d)
        t = max(0, min(100, int(dm.get('tierstation', 50) or 0)))
        tiere = max(0, int(dm.get('tiere', 0)))
        gefahr = (t >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Station offen' if t >= 70 else 'Naepfe halb voll' if t >= 40
                 else 'Tiere versteckt' if t >= 20 else 'Strassen leer')
        stark, schwach = t >= 70, t <= 20
        notlage = (int(dm.get('schulweg', 50)) <= 20
                   or int(dm.get('hoffnung', 50)) <= 30
                   or self.fest_effect(d)['art'] == 'trauer')
        return {'tierstation': t, 'tiere': tiere, 'label': label, 'gefahr': gefahr,
                'vermittlung_bereit': tiere >= 3 and notlage,
                'price_mult': 0.96 if stark else 1.04 if schwach else 1.0,
                'patrol_t': 62.0 if stark else 28.0 if schwach else None,
                'drain_mult': 0.92 if stark else 1.06 if schwach else 1.0,
                'trace_mult': 0.92 if stark else 1.06 if schwach else 1.0,
                'rumor_mult': 1.15 if stark else 0.9 if schwach else 1.0,
                'rast_waerme': 5.0 if stark else -2.0 if schwach else 0.0,
                'quiet_mult': 1.2 if stark else 0.9 if schwach else 1.0}

    def _tierstation_ebene(self, g, d):
        """Ebenenstart: Strassen-Raeumung oder Tier-Vermittlung an Gesichter/Kinder."""
        dm = self.district_mem(d)
        eff, ereignis = self.tierstation_effect(d), ''
        if eff['gefahr']:
            dm['tierstation'] = max(0, eff['tierstation'] - 14)
            dm['tiere'] = max(0, eff['tiere'] - 2)
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) - 4))
            ereignis = 'tiere_geraeumt'; eff = self.tierstation_effect(d)
        elif eff['vermittlung_bereit']:
            dm['tiere'] = eff['tiere'] - 3
            dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 5))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 5))
            dm['zuflucht_vorrat'] = max(0, min(5, int(dm.get('zuflucht_vorrat', 0)) + 1))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.3))
            self.warmth = min(100.0, getattr(self, 'warmth', 70.0) + 8.0)
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 1))
            ereignis = 'tier_vermittlung'; eff = self.tierstation_effect(d)
        if int(dm.get('kueche', 50)) >= 70:  # Reste fuellen Naepfe
            dm['tierstation'] = max(0, min(100, int(dm.get('tierstation', 50)) + 3))
            eff = self.tierstation_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def schlafsaal_effect(self, d=None):
        """Schlafsaal: Preis/Streifen/Drain/Geruecht/Rast/Stille, Raeumung, Betten-Nacht."""
        dm = self.district_mem(d)
        v = max(0, min(100, int(dm.get('schlafsaal', 50) or 0)))
        betten = max(0, int(dm.get('betten', 0)))
        gefahr = (v >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Betten frei' if v >= 70 else 'Saal halb voll' if v >= 40
                 else 'Matratzen versteckt' if v >= 20 else 'Saal geraeumt')
        stark, schwach = v >= 70, v <= 20
        notlage = (int(dm.get('waermestuben', 50)) <= 30
                   or int(dm.get('kleiderkammer', 50)) <= 30
                   or int(dm.get('hoffnung', 50)) <= 30
                   or self.fest_effect(d)['art'] == 'trauer')
        return {'schlafsaal': v, 'betten': betten, 'label': label, 'gefahr': gefahr,
                'nacht_bereit': betten >= 3 and notlage,
                'price_mult': 0.97 if stark else 1.05 if schwach else 1.0,
                'patrol_t': 60.0 if stark else 28.0 if schwach else None,
                'drain_mult': 0.92 if stark else 1.08 if schwach else 1.0,
                'rumor_mult': 1.1 if stark else 0.92 if schwach else 1.0,
                'rast_waerme': 6.0 if stark else -3.0 if schwach else 0.0,
                'quiet_mult': 1.15 if stark else 0.9 if schwach else 1.0}

    def _schlafsaal_ebene(self, g, d):
        """Ebenenstart: Saal-Raeumung oder Betten-Nacht fuer alle."""
        dm = self.district_mem(d)
        eff, ereignis = self.schlafsaal_effect(d), ''
        if eff['gefahr']:
            dm['schlafsaal'] = max(0, eff['schlafsaal'] - 14)
            dm['betten'] = max(0, eff['betten'] - 2)
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) - 4))
            ereignis = 'saal_geraeumt'; eff = self.schlafsaal_effect(d)
        elif eff['nacht_bereit']:
            dm['betten'] = eff['betten'] - 3
            dm['waermestuben'] = max(0, min(100, int(dm.get('waermestuben', 50)) + 4))
            dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 3))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 4))
            dm['zuflucht_vorrat'] = max(0, min(5, int(dm.get('zuflucht_vorrat', 0)) + 1))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.25))
            self.warmth = min(100.0, getattr(self, 'warmth', 70.0) + 10.0)
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 1))
            ereignis = 'betten_nacht'; eff = self.schlafsaal_effect(d)
        if int(dm.get('kleiderkammer', 50)) >= 70:
            dm['schlafsaal'] = max(0, min(100, int(dm.get('schlafsaal', 50)) + 3))
            eff = self.schlafsaal_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def lastenrad_effect(self, d=None):
        """Lastenrad: Preis/Streifen/Trace/Geruecht/RAM/Rast/Stille, Beschlagnahme, Fahrt."""
        dm = self.district_mem(d)
        v = max(0, min(100, int(dm.get('lastenrad', 50) or 0)))
        raeder = max(0, int(dm.get('raeder', 0)))
        gefahr = (v >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Flotte rollt' if v >= 70 else 'Raeder halb heil' if v >= 40
                 else 'Raeder versteckt' if v >= 20 else 'Keine Raeder')
        stark, schwach = v >= 70, v <= 20
        notlage = (self.route_effect(d)['art'] == 'blockiert'
                   or int(dm.get('versorgung', 50)) <= 35
                   or int(dm.get('kueche', 50)) <= 30
                   or int(dm.get('botennetz', 50)) <= 30)
        return {'lastenrad': v, 'raeder': raeder, 'label': label, 'gefahr': gefahr,
                'fahrt_bereit': raeder >= 3 and notlage,
                'price_mult': 0.96 if stark else 1.05 if schwach else 1.0,
                'patrol_t': 62.0 if stark else 27.0 if schwach else None,
                'trace_mult': 0.9 if stark else 1.08 if schwach else 1.0,
                'rumor_mult': 1.2 if stark else 0.88 if schwach else 1.0,
                'ram_mult': 1.05 if stark else 0.94 if schwach else 1.0,
                'rast_waerme': 3.0 if stark else -2.0 if schwach else 0.0,
                'quiet_mult': 1.08 if stark else 0.94 if schwach else 1.0}

    def _lastenrad_ebene(self, g, d):
        """Ebenenstart: Rad-Beschlagnahme oder Lasten-Fahrt durch die Not."""
        dm = self.district_mem(d)
        eff, ereignis = self.lastenrad_effect(d), ''
        if eff['gefahr']:
            dm['lastenrad'] = max(0, eff['lastenrad'] - 14)
            dm['raeder'] = max(0, eff['raeder'] - 2)
            dm['versorgung'] = max(0, min(100, int(dm.get('versorgung', 50)) - 4))
            ereignis = 'raeder_beschlagnahmt'; eff = self.lastenrad_effect(d)
        elif eff['fahrt_bereit']:
            dm['raeder'] = eff['raeder'] - 3
            dm['versorgung'] = max(0, min(100, int(dm.get('versorgung', 50)) + 6))
            dm['kueche'] = max(0, min(100, int(dm.get('kueche', 50)) + 3))
            dm['botennetz'] = max(0, min(100, int(dm.get('botennetz', 50)) + 3))
            dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 2))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 3))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.25))
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 2))
            ereignis = 'lasten_fahrt'; eff = self.lastenrad_effect(d)
        if int(dm.get('werkstatt', 50)) >= 70:
            dm['lastenrad'] = max(0, min(100, int(dm.get('lastenrad', 50)) + 3))
            eff = self.lastenrad_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}

    def kuehlkette_effect(self, d=None):
        """Kuehlkette: Preis/Streifen/Trace/RAM/Rast/Stille, Rationierung, Ausgabe."""
        dm = self.district_mem(d)
        v = max(0, min(100, int(dm.get('kuehlkette', 50) or 0)))
        medizin = max(0, int(dm.get('medizin', 0)))
        gefahr = (v >= 70 and self.tower_effect()['tower_blick'] >= 75
                  and int(dm.get('propaganda', 50)) >= 70
                  and not self.warnnetz_effect(d)['stark'])
        label = ('Kuehlboxen kalt' if v >= 70 else 'Eis halb geschmolzen' if v >= 40
                 else 'Boxen versteckt' if v >= 20 else 'Kette gerissen')
        stark, schwach = v >= 70, v <= 20
        notlage = (int(dm.get('klinik', 50)) <= 35
                   or int(dm.get('netz', 50)) <= 30
                   or int(dm.get('wasser', 50)) <= 30)
        return {'kuehlkette': v, 'medizin': medizin, 'label': label, 'gefahr': gefahr,
                'ausgabe_bereit': medizin >= 3 and notlage,
                'price_mult': 0.97 if stark else 1.06 if schwach else 1.0,
                'patrol_t': 58.0 if stark else 28.0 if schwach else None,
                'trace_mult': 0.94 if stark else 1.06 if schwach else 1.0,
                'ram_mult': 1.06 if stark else 0.92 if schwach else 1.0,
                'rast_waerme': 2.0 if stark else -2.0 if schwach else 0.0,
                'quiet_mult': 1.18 if stark else 0.88 if schwach else 1.0}

    def _kuehlkette_ebene(self, g, d):
        """Ebenenstart: Medizin-Rationierung oder Ausgabe an Klinik/Schlafsaal."""
        dm = self.district_mem(d)
        eff, ereignis = self.kuehlkette_effect(d), ''
        if eff['gefahr']:
            dm['kuehlkette'] = max(0, eff['kuehlkette'] - 14)
            dm['medizin'] = max(0, eff['medizin'] - 2)
            dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) - 4))
            ereignis = 'medizin_rationiert'; eff = self.kuehlkette_effect(d)
        elif eff['ausgabe_bereit']:
            dm['medizin'] = eff['medizin'] - 3
            dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 6))
            dm['schlafsaal'] = max(0, min(100, int(dm.get('schlafsaal', 50)) + 3))
            dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 4))
            dm['sicherheit'] = max(0, min(100, int(dm.get('sicherheit', 50)) + 2))
            dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.25))
            self.warmth = min(100.0, getattr(self, 'warmth', 70.0) + 4.0)
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 2))
            ereignis = 'medizin_ausgabe'; eff = self.kuehlkette_effect(d)
        if int(dm.get('netz', 50)) >= 70:
            dm['kuehlkette'] = max(0, min(100, int(dm.get('kuehlkette', 50)) + 3))
            eff = self.kuehlkette_effect(d)
        if int(dm.get('lastenrad', 50)) >= 70:
            dm['kuehlkette'] = max(0, min(100, int(dm.get('kuehlkette', 50)) + 3))
            eff = self.kuehlkette_effect(d)
        save_memory(self.mem)
        return {'ereignis': ereignis, **eff}


    def _infra(self, feld, ress, d, labels, notlage, bereit_key):
        dm=self.district_mem(d); v=max(0,min(100,int(dm.get(feld,50) or 0)))
        r=max(0,int(dm.get(ress,0))); stark,schwach=v>=70,v<=20
        gefahr=(v>=70 and self.tower_effect()['tower_blick']>=75 and int(dm.get('propaganda',50))>=70 and not self.warnnetz_effect(d)['stark'])
        return {feld:v,ress:r,'label':labels[0] if stark else labels[1] if v>=40 else labels[2] if v>=20 else labels[3],
                'gefahr':gefahr,bereit_key:r>=3 and notlage,
                'price_mult':0.97 if stark else 1.05 if schwach else 1.0,
                'patrol_t':60.0 if stark else 28.0 if schwach else None,
                'trace_mult':0.92 if stark else 1.07 if schwach else 1.0,
                'ram_mult':1.07 if stark else 0.93 if schwach else 1.0,
                'drain_mult':0.93 if stark else 1.07 if schwach else 1.0,
                'rumor_mult':1.12 if stark else 0.92 if schwach else 1.0,
                'rast_waerme':4.0 if stark else -3.0 if schwach else 0.0,
                'quiet_mult':1.14 if stark else 0.9 if schwach else 1.0,
                'propaganda_decay':-2 if stark else 1 if schwach else 0}
    def speicher_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('netz',50))<=35 or int(dm.get('kuehlkette',50))<=30 or int(dm.get('radio_netz',50))<=30)
        return self._infra('speicher','ladungen',d,('Fenster hell','Akkus halb voll','Akkus versteckt','Speicher leer'),notlage,'nacht_bereit')
    def _speicher_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.speicher_effect(d); ereignis=''
        if eff['gefahr']:
            dm['speicher']=max(0,eff['speicher']-14); dm['ladungen']=max(0,eff['ladungen']-2)
            dm['netz']=max(0,min(100,int(dm.get('netz',50))-4)); ereignis='akkus_beschlagnahmt'
        elif eff['nacht_bereit']:
            dm['ladungen']=eff['ladungen']-3
            for k,dv in (('netz',5),('kuehlkette',4),('radio_netz',4),('klinik',3),('hoffnung',4)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.25))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+6.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='blackout_nacht'
        for feld in ('netz','werkstatt'):
            if int(dm.get(feld,50))>=70: dm['speicher']=max(0,min(100,int(dm.get('speicher',50))+3))
        save_memory(self.mem); return {'ereignis':ereignis,**self.speicher_effect(d)}
    def daecher_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('schlafsaal',50))<=30 or int(dm.get('waermestuben',50))<=30 or int(dm.get('brandwache',50))<=30)
        return self._infra('daecher','material',d,('Daecher dicht','Planen halten','Eimer in Fluren','Daecher offen'),notlage,'wochenende_bereit')
    def _daecher_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.daecher_effect(d); ereignis=''
        if eff['gefahr']:
            dm['daecher']=max(0,eff['daecher']-14); dm['material']=max(0,eff['material']-2)
            dm['schlafsaal']=max(0,min(100,int(dm.get('schlafsaal',50))-4)); ereignis='reparatur_verboten'
        elif eff['wochenende_bereit']:
            dm['material']=eff['material']-3
            for k,dv in (('schlafsaal',5),('waermestuben',4),('kueche',3),('sicherheit',3),('hoffnung',4)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.25))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+8.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='dach_wochenende'
        for feld in ('brandwache','tauschregal','werkstatt'):
            if int(dm.get(feld,50))>=70: dm['daecher']=max(0,min(100,int(dm.get('daecher',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.daecher_effect(d)}
    def rechtsberatung_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('schlafsaal',50))<=30 or int(dm.get('propaganda',50))>=65 or int(dm.get('hoffnung',50))<=30 or int(dm.get('sicherheit',50))<=30)
        return self._infra('rechtsberatung','faelle',d,('Beratung offen','Ordner halb voll','Briefe versteckt','Beratung geschlossen'),notlage,'fall_bereit')
    def _rechtsberatung_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.rechtsberatung_effect(d); ereignis=''
        if eff['gefahr']:
            dm['rechtsberatung']=max(0,eff['rechtsberatung']-14); dm['faelle']=max(0,eff['faelle']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='beratung_geschlossen'
        elif eff['fall_bereit']:
            dm['faelle']=eff['faelle']-3
            for k,dv in (('schlafsaal',5),('hoffnung',5),('sicherheit',4),('archiv',3)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['propaganda']=max(0,min(100,int(dm.get('propaganda',50))-6))
            dm['stadt_schuld']=max(-5,min(5,int(dm.get('stadt_schuld',0))+1))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.35))
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='fall_gewonnen'
        for feld in ('archiv','fotolabor','bibliothek'):
            if int(dm.get(feld,50))>=70: dm['rechtsberatung']=max(0,min(100,int(dm.get('rechtsberatung',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.rechtsberatung_effect(d)}
    def flurpaten_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('schlafsaal',50))<=30 or int(dm.get('sicherheit',50))<=30 or int(dm.get('waermestuben',50))<=30)
        return self._infra('flurpaten','schluessel',d,('Hoefe offen','Schluessel bei Nachbarn','Flure dunkel','Paten vertrieben'),notlage,'runde_bereit')
    def _flurpaten_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.flurpaten_effect(d); ereignis=''
        if eff['gefahr']:
            dm['flurpaten']=max(0,eff['flurpaten']-14); dm['schluessel']=max(0,eff['schluessel']-2)
            dm['sicherheit']=max(0,min(100,int(dm.get('sicherheit',50))-4)); ereignis='schluessel_abgenommen'
        elif eff['runde_bereit']:
            dm['schluessel']=eff['schluessel']-3
            for k,dv in (('sicherheit',5),('hoffnung',4),('schlafsaal',3),('brandwache',3),('waermestuben',3)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.25))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+6.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='schluesselrunde'
        for feld in ('schlafsaal','brandwache','rechtsberatung'):
            if int(dm.get(feld,50))>=70: dm['flurpaten']=max(0,min(100,int(dm.get('flurpaten',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.flurpaten_effect(d)}
    def dolmetschen_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('propaganda',50))>=65 or int(dm.get('schulweg',50))<=30 or int(dm.get('hoffnung',50))<=30)
        return self._infra('dolmetschen','sprachen',d,('Sprechstunde offen','Briefe werden gelesen','Sprachen versteckt','Sprechstunde geschlossen'),notlage,'sprechstunde_bereit')
    def _dolmetschen_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.dolmetschen_effect(d); ereignis=''
        if eff['gefahr']:
            dm['dolmetschen']=max(0,eff['dolmetschen']-14); dm['sprachen']=max(0,eff['sprachen']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='sprechstunde_verboten'
        elif eff['sprechstunde_bereit']:
            dm['sprachen']=eff['sprachen']-3
            for k,dv in (('schulweg',4),('archiv',3),('bibliothek',3),('hoffnung',4)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['propaganda']=max(0,min(100,int(dm.get('propaganda',50))-6))
            dm['stadt_schuld']=max(-5,min(5,int(dm.get('stadt_schuld',0))+1))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.35))
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='sprechstunde'
        for feld in ('archiv','bibliothek','radio_netz','rechtsberatung'):
            if int(dm.get(feld,50))>=70: dm['dolmetschen']=max(0,min(100,int(dm.get('dolmetschen',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.dolmetschen_effect(d)}
    def pflegekreis_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('klinik',50))<=30 or int(dm.get('schlafsaal',50))<=30 or int(dm.get('hoffnung',50))<=30)
        return self._infra('pflegekreis','besuche',d,('Tueren offen','Besuche laufen','Besuche versteckt','Pflege vertrieben'),notlage,'besuchsrunde_bereit')
    def _pflegekreis_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.pflegekreis_effect(d); ereignis=''
        if eff['gefahr']:
            dm['pflegekreis']=max(0,eff['pflegekreis']-14); dm['besuche']=max(0,eff['besuche']-2)
            dm['klinik']=max(0,min(100,int(dm.get('klinik',50))-4)); ereignis='besuche_verboten'
        elif eff['besuchsrunde_bereit']:
            dm['besuche']=eff['besuche']-3
            for k,dv in (('klinik',5),('schlafsaal',4),('hoffnung',5),('waermestuben',3),('kueche',3)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+8.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='besuchsrunde'
        for feld in ('klinik','kueche','tierstation'):
            if int(dm.get(feld,50))>=70: dm['pflegekreis']=max(0,min(100,int(dm.get('pflegekreis',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.pflegekreis_effect(d)}

    def waschkueche_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('klinik',50))<=30 or int(dm.get('schlafsaal',50))<=30 or int(dm.get('kleiderkammer',50))<=30)
        return self._infra('waschkueche','seife',d,('Maschinen laufen','Waesche duftet','Seife versteckt','Waschkueche zu'),notlage,'waschtag_bereit')
    def _waschkueche_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.waschkueche_effect(d); ereignis=''
        if eff['gefahr']:
            dm['waschkueche']=max(0,eff['waschkueche']-14); dm['seife']=max(0,eff['seife']-2)
            dm['klinik']=max(0,min(100,int(dm.get('klinik',50))-4)); ereignis='seife_rationiert'
        elif eff['waschtag_bereit']:
            dm['seife']=eff['seife']-3
            for k,dv in (('klinik',5),('schlafsaal',4),('kleiderkammer',4),('hoffnung',4),('waermestuben',3)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+7.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='waschtag'
        for feld in ('wasser','kleiderkammer','klinik'):
            if int(dm.get(feld,50))>=70: dm['waschkueche']=max(0,min(100,int(dm.get('waschkueche',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.waschkueche_effect(d)}
    def mobilitaet_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('pflegekreis',50))<=30 or int(dm.get('schulweg',50))<=30 or int(dm.get('klinik',50))<=30)
        return self._infra('mobilitaet','teile',d,('Rampen offen','Raeder rollen','Teile versteckt','Werkstatt zu'),notlage,'reparaturtag_bereit')
    def _mobilitaet_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.mobilitaet_effect(d); ereignis=''
        if eff['gefahr']:
            dm['mobilitaet']=max(0,eff['mobilitaet']-14); dm['teile']=max(0,eff['teile']-2)
            dm['sicherheit']=max(0,min(100,int(dm.get('sicherheit',50))-4)); ereignis='hilfsmittel_beschlagnahmt'
        elif eff['reparaturtag_bereit']:
            dm['teile']=eff['teile']-3
            for k,dv in (('pflegekreis',5),('schulweg',4),('klinik',4),('sicherheit',4),('hoffnung',4)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+5.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='reparaturtag'
        for feld in ('werkstatt','lastenrad','flurpaten'):
            if int(dm.get(feld,50))>=70: dm['mobilitaet']=max(0,min(100,int(dm.get('mobilitaet',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.mobilitaet_effect(d)}
    def jugendraum_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('schulweg',50))<=30 or int(dm.get('hoffnung',50))<=30 or int(dm.get('propaganda',50))>=65)
        return self._infra('jugendraum','spiele',d,('Raum voller Lachen','Spiele laufen','Spiele versteckt','Jugendraum zu'),notlage,'spielenachmittag_bereit')
    def _jugendraum_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.jugendraum_effect(d); ereignis=''
        if eff['gefahr']:
            dm['jugendraum']=max(0,eff['jugendraum']-14); dm['spiele']=max(0,eff['spiele']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='jugendraum_geschlossen'
        elif eff['spielenachmittag_bereit']:
            dm['spiele']=eff['spiele']-3
            for k,dv in (('schulweg',5),('hoffnung',5),('bibliothek',3),('archiv',3),('sicherheit',3)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['propaganda']=max(0,min(100,int(dm.get('propaganda',50))-6))
            dm['stadt_schuld']=max(-5,min(5,int(dm.get('stadt_schuld',0))+1))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.35))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+6.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='spielenachmittag'
        for feld in ('schulweg','bibliothek','chor'):
            if int(dm.get(feld,50))>=70: dm['jugendraum']=max(0,min(100,int(dm.get('jugendraum',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.jugendraum_effect(d)}
    def trauerkreis_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('hoffnung',50))<=30 or int(dm.get('archiv',50))<=30 or int(dm.get('chor',50))<=30)
        return self._infra('trauerkreis','kerzen',d,('Kerzen brennen','Abschied laeuft','Kerzen versteckt','Trauer verboten'),notlage,'abschied_bereit')
    def _trauerkreis_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.trauerkreis_effect(d); ereignis=''
        if eff['gefahr']:
            dm['trauerkreis']=max(0,eff['trauerkreis']-14); dm['kerzen']=max(0,eff['kerzen']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='abschied_verboten'
        elif eff['abschied_bereit']:
            dm['kerzen']=eff['kerzen']-3
            for k,dv in (('archiv',5),('hoffnung',5),('chor',3),('pflegekreis',3),('jugendraum',3)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['propaganda']=max(0,min(100,int(dm.get('propaganda',50))-6))
            dm['stadt_schuld']=max(-5,min(5,int(dm.get('stadt_schuld',0))+1))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.35))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+6.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='abschiedsrunde'
        for feld in ('archiv','chor','pflegekreis'):
            if int(dm.get(feld,50))>=70: dm['trauerkreis']=max(0,min(100,int(dm.get('trauerkreis',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.trauerkreis_effect(d)}
    def telefonkette_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('pflegekreis',50))<=30 or int(dm.get('sicherheit',50))<=30 or int(dm.get('hoffnung',50))<=30)
        return self._infra('telefonkette','anrufe',d,('Kette klingelt','Anrufe laufen','Nummern versteckt','Kette zerschlagen'),notlage,'anrufrunde_bereit')
    def _telefonkette_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.telefonkette_effect(d); ereignis=''
        if eff['gefahr']:
            dm['telefonkette']=max(0,eff['telefonkette']-14); dm['anrufe']=max(0,eff['anrufe']-2)
            dm['sicherheit']=max(0,min(100,int(dm.get('sicherheit',50))-4)); ereignis='kette_zerschlagen'
        elif eff['anrufrunde_bereit']:
            dm['anrufe']=eff['anrufe']-3
            for k,dv in (('pflegekreis',5),('sicherheit',4),('hoffnung',4),('flurpaten',3),('dolmetschen',3)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+5.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='anrufrunde'
        for feld in ('pflegekreis','flurpaten','dolmetschen','radio_netz'):
            if int(dm.get(feld,50))>=70: dm['telefonkette']=max(0,min(100,int(dm.get('telefonkette',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.telefonkette_effect(d)}
    def energieberatung_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('netz',50))<=35 or int(dm.get('waermestuben',50))<=30 or int(dm.get('daecher',50))<=30)
        return self._infra('energieberatung','daemmung',d,('Fenster warm','Daemmung laeuft','Plaene versteckt','Beratung geschlossen'),notlage,'daemmtag_bereit')
    def _energieberatung_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.energieberatung_effect(d); ereignis=''
        if eff['gefahr']:
            dm['energieberatung']=max(0,eff['energieberatung']-14); dm['daemmung']=max(0,eff['daemmung']-2)
            dm['waermestuben']=max(0,min(100,int(dm.get('waermestuben',50))-4)); ereignis='energieberatung_geschlossen'
        elif eff['daemmtag_bereit']:
            dm['daemmung']=eff['daemmung']-3
            for k,dv in (('netz',5),('waermestuben',5),('daecher',4),('speicher',3),('hoffnung',4)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+9.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='daemmtag'
        for feld in ('daecher','speicher','rechtsberatung','werkstatt'):
            if int(dm.get(feld,50))>=70: dm['energieberatung']=max(0,min(100,int(dm.get('energieberatung',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.energieberatung_effect(d)}
    def kinderbetreuung_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('schulweg',50))<=30 or int(dm.get('pflegekreis',50))<=30 or int(dm.get('hoffnung',50))<=30)
        return self._infra('kinderbetreuung','betreuungsplaetze',d,('Kinderlachen im Hof','Betreuung laeuft','Plaetze versteckt','Betreuung geschlossen'),notlage,'betreuungstag_bereit')
    def _kinderbetreuung_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.kinderbetreuung_effect(d); ereignis=''
        if eff['gefahr']:
            dm['kinderbetreuung']=max(0,eff['kinderbetreuung']-14); dm['betreuungsplaetze']=max(0,eff['betreuungsplaetze']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='betreuung_geschlossen'
        elif eff['betreuungstag_bereit']:
            dm['betreuungsplaetze']=eff['betreuungsplaetze']-3
            for k,dv in (('schulweg',5),('pflegekreis',5),('jugendraum',4),('kueche',3),('hoffnung',5)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.35))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+7.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='betreuungstag'
        for feld in ('schulweg','jugendraum','pflegekreis','kueche'):
            if int(dm.get(feld,50))>=70: dm['kinderbetreuung']=max(0,min(100,int(dm.get('kinderbetreuung',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.kinderbetreuung_effect(d)}
    def schuldnerberatung_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('propaganda',50))>=65 or int(dm.get('hoffnung',50))<=30 or int(dm.get('schlafsaal',50))<=30 or int(dm.get('sicherheit',50))<=30)
        return self._infra('schuldnerberatung','schuldenplaene',d,('Forderungen gestrichen','Plaene laufen','Briefe versteckt','Beratung geschlossen'),notlage,'befreiungstag_bereit')
    def _schuldnerberatung_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.schuldnerberatung_effect(d); ereignis=''
        if eff['gefahr']:
            dm['schuldnerberatung']=max(0,eff['schuldnerberatung']-14); dm['schuldenplaene']=max(0,eff['schuldenplaene']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='schuldnerberatung_geschlossen'
        elif eff['befreiungstag_bereit']:
            dm['schuldenplaene']=eff['schuldenplaene']-3
            for k,dv in (('schlafsaal',5),('hoffnung',5),('sicherheit',4),('archiv',3),('rechtsberatung',3)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['propaganda']=max(0,min(100,int(dm.get('propaganda',50))-6))
            dm['stadt_schuld']=max(-5,min(5,int(dm.get('stadt_schuld',0))+1))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.35))
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='befreiungstag'
        for feld in ('rechtsberatung','archiv','dolmetschen','radio_netz'):
            if int(dm.get(feld,50))>=70: dm['schuldnerberatung']=max(0,min(100,int(dm.get('schuldnerberatung',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.schuldnerberatung_effect(d)}
    def krisenraum_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('klinik',50))<=30 or int(dm.get('hoffnung',50))<=30 or int(dm.get('pflegekreis',50))<=30 or int(dm.get('trauerkreis',50))<=30)
        return self._infra('krisenraum','ruheplaetze',d,('Stilles Fenster leuchtet','Raum ist offen','Decken versteckt','Krisenraum zu'),notlage,'krisennacht_bereit')
    def _krisenraum_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.krisenraum_effect(d); ereignis=''
        if eff['gefahr']:
            dm['krisenraum']=max(0,eff['krisenraum']-14); dm['ruheplaetze']=max(0,eff['ruheplaetze']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='krisenraum_geschlossen'
        elif eff['krisennacht_bereit']:
            dm['ruheplaetze']=eff['ruheplaetze']-3
            for k,dv in (('klinik',5),('pflegekreis',4),('trauerkreis',4),('hoffnung',5),('telefonkette',3)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+9.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='krisennacht'
        for feld in ('klinik','pflegekreis','trauerkreis','telefonkette'):
            if int(dm.get(feld,50))>=70: dm['krisenraum']=max(0,min(100,int(dm.get('krisenraum',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.krisenraum_effect(d)}

    def offline_raum_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('propaganda',50))>=65 or int(dm.get('sicherheit',50))<=30 or int(dm.get('hoffnung',50))<=30)
        eff=self._infra('offline_raum','funkstille',d,('Kein Signal, nur Tee','Raum ist offen','Antennen versteckt','Offline-Raum zu'),notlage,'stillenacht_bereit')
        if eff['offline_raum']>=70: eff['trace_mult']=0.75; eff['ram_mult']=0.9; eff['rumor_mult']=0.85
        elif eff['offline_raum']<=20: eff['trace_mult']=1.15
        return eff
    def _offline_raum_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.offline_raum_effect(d); ereignis=''
        if eff['gefahr']:
            dm['offline_raum']=max(0,eff['offline_raum']-14); dm['funkstille']=max(0,eff['funkstille']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='offline_raum_geschlossen'
        elif eff['stillenacht_bereit']:
            dm['funkstille']=eff['funkstille']-3
            for k,dv in (('sicherheit',5),('hoffnung',5),('archiv',3),('krisenraum',4),('telefonkette',2)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['propaganda']=max(0,min(100,int(dm.get('propaganda',50))-6))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+6.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='stillenacht'
        for feld in ('krisenraum','archiv','flurpaten','telefonkette'):
            if int(dm.get(feld,50))>=70: dm['offline_raum']=max(0,min(100,int(dm.get('offline_raum',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.offline_raum_effect(d)}
    def daten_nachlass_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('propaganda',50))>=65 or int(dm.get('archiv',50))<=30 or int(dm.get('trauerkreis',50))<=30)
        eff=self._infra('daten_nachlass','nachlassbriefe',d,('Namen gehoeren uns','Briefe laufen','Schluessel versteckt','Nachlass geraubt'),notlage,'loeschtag_bereit')
        if eff['daten_nachlass']>=70: eff['trace_mult']=0.8
        elif eff['daten_nachlass']<=20: eff['trace_mult']=1.12
        return eff
    def _daten_nachlass_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.daten_nachlass_effect(d); ereignis=''
        if eff['gefahr']:
            dm['daten_nachlass']=max(0,eff['daten_nachlass']-14); dm['nachlassbriefe']=max(0,eff['nachlassbriefe']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='daten_nachlass_geraubt'
        elif eff['loeschtag_bereit']:
            dm['nachlassbriefe']=eff['nachlassbriefe']-3
            for k,dv in (('archiv',5),('trauerkreis',4),('rechtsberatung',3),('schuldnerberatung',3),('hoffnung',5)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['propaganda']=max(0,min(100,int(dm.get('propaganda',50))-6))
            dm['stadt_schuld']=max(-5,min(5,int(dm.get('stadt_schuld',0))+1))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='loeschtag'
        for feld in ('archiv','trauerkreis','rechtsberatung','schuldnerberatung'):
            if int(dm.get(feld,50))>=70: dm['daten_nachlass']=max(0,min(100,int(dm.get('daten_nachlass',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.daten_nachlass_effect(d)}
    def prothesen_werkstatt_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('mobilitaet',50))<=30 or int(dm.get('klinik',50))<=30 or int(dm.get('pflegekreis',50))<=30)
        eff=self._infra('prothesen_werkstatt','prothesenteile',d,('Haende funktionieren','Werkstatt offen','Teile versteckt','Werkstatt zu'),notlage,'anpassungstag_bereit')
        if eff['prothesen_werkstatt']>=70: eff['ram_mult']=1.15; eff['drain_mult']=0.9
        elif eff['prothesen_werkstatt']<=20: eff['ram_mult']=0.9
        return eff
    def _prothesen_werkstatt_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.prothesen_werkstatt_effect(d); ereignis=''
        if eff['gefahr']:
            dm['prothesen_werkstatt']=max(0,eff['prothesen_werkstatt']-14); dm['prothesenteile']=max(0,eff['prothesenteile']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='prothesen_werkstatt_geschlossen'
        elif eff['anpassungstag_bereit']:
            dm['prothesenteile']=eff['prothesenteile']-3
            for k,dv in (('mobilitaet',5),('klinik',4),('pflegekreis',4),('hoffnung',5),('werkstatt',3)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.35))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+7.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='anpassungstag'
        for feld in ('mobilitaet','klinik','pflegekreis','werkstatt'):
            if int(dm.get(feld,50))>=70: dm['prothesen_werkstatt']=max(0,min(100,int(dm.get('prothesen_werkstatt',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.prothesen_werkstatt_effect(d)}

    def hebammen_netz_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('klinik',50))<=30 or int(dm.get('kinderbetreuung',50))<=30 or int(dm.get('pflegekreis',50))<=30)
        eff=self._infra('hebammen_netz','geburtskoffer',d,('Warmes Fenster leuchtet','Besuche laufen','Koffer versteckt','Netz vertrieben'),notlage,'geburtsnacht_bereit')
        if eff['hebammen_netz']>=70: eff['quiet_mult']=1.25; eff['drain_mult']=0.9
        elif eff['hebammen_netz']<=20: eff['quiet_mult']=0.9
        return eff
    def _hebammen_netz_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.hebammen_netz_effect(d); ereignis=''
        if eff['gefahr']:
            dm['hebammen_netz']=max(0,eff['hebammen_netz']-14); dm['geburtskoffer']=max(0,eff['geburtskoffer']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='hebammen_vertrieben'
        elif eff['geburtsnacht_bereit']:
            dm['geburtskoffer']=eff['geburtskoffer']-3
            for k,dv in (('klinik',5),('kinderbetreuung',5),('pflegekreis',4),('hoffnung',6),('kueche',3)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+9.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='geburtsnacht'
        for feld in ('klinik','kinderbetreuung','pflegekreis','kuehlkette'):
            if int(dm.get(feld,50))>=70: dm['hebammen_netz']=max(0,min(100,int(dm.get('hebammen_netz',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.hebammen_netz_effect(d)}
    def harm_reduction_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('krisenraum',50))<=30 or int(dm.get('klinik',50))<=30 or int(dm.get('hoffnung',50))<=30)
        eff=self._infra('harm_reduction','schutzpakete',d,('Stiller Raum, offenes Licht','Raum ist offen','Pakete versteckt','Raum geraeumt'),notlage,'schutznacht_bereit')
        if eff['harm_reduction']>=70: eff['trace_mult']=0.82; eff['rumor_mult']=0.8; eff['quiet_mult']=1.3
        elif eff['harm_reduction']<=20: eff['trace_mult']=1.12; eff['quiet_mult']=0.88
        return eff
    def _harm_reduction_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.harm_reduction_effect(d); ereignis=''
        if eff['gefahr']:
            dm['harm_reduction']=max(0,eff['harm_reduction']-14); dm['schutzpakete']=max(0,eff['schutzpakete']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='schutzraum_geraeumt'
        elif eff['schutznacht_bereit']:
            dm['schutzpakete']=eff['schutzpakete']-3
            for k,dv in (('krisenraum',5),('klinik',5),('pflegekreis',4),('hoffnung',5),('offline_raum',3)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.2))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+9.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='schutznacht'
        for feld in ('krisenraum','klinik','pflegekreis','offline_raum'):
            if int(dm.get(feld,50))>=70: dm['harm_reduction']=max(0,min(100,int(dm.get('harm_reduction',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.harm_reduction_effect(d)}
    def entlassungs_netz_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('schlafsaal',50))<=30 or int(dm.get('rechtsberatung',50))<=30 or int(dm.get('hoffnung',50))<=30 or int(dm.get('propaganda',50))>=65)
        eff=self._infra('entlassungs_netz','besuchspakete',d,('Tuer steht offen','Besuche laufen','Pakete versteckt','Netz geschlossen'),notlage,'heimkehrtag_bereit')
        if eff['entlassungs_netz']>=70: eff['trace_mult']=0.88; eff['propaganda_decay']=-3
        elif eff['entlassungs_netz']<=20: eff['trace_mult']=1.1
        return eff
    def _entlassungs_netz_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.entlassungs_netz_effect(d); ereignis=''
        if eff['gefahr']:
            dm['entlassungs_netz']=max(0,eff['entlassungs_netz']-14); dm['besuchspakete']=max(0,eff['besuchspakete']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='heimkehr_verboten'
        elif eff['heimkehrtag_bereit']:
            dm['besuchspakete']=eff['besuchspakete']-3
            for k,dv in (('schlafsaal',5),('rechtsberatung',4),('archiv',3),('schuldnerberatung',3),('hoffnung',5)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['propaganda']=max(0,min(100,int(dm.get('propaganda',50))-6))
            dm['stadt_schuld']=max(-5,min(5,int(dm.get('stadt_schuld',0))+1))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+6.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='heimkehrtag'
        for feld in ('rechtsberatung','archiv','schuldnerberatung','schlafsaal'):
            if int(dm.get(feld,50))>=70: dm['entlassungs_netz']=max(0,min(100,int(dm.get('entlassungs_netz',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.entlassungs_netz_effect(d)}

    def zeitbank_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('versorgung',50))<=30 or int(dm.get('pflegekreis',50))<=30 or int(dm.get('kueche',50))<=30 or int(dm.get('hoffnung',50))<=30)
        eff=self._infra('zeitbank','zeitguthaben',d,('Stunden kreisen','Zeit wird getauscht','Guthaben versteckt','Zeitbank zu'),notlage,'zeittag_bereit')
        if eff['zeitbank']>=70: eff['rumor_mult']=1.3; eff['trace_mult']=1.08; eff['price_mult']=0.94
        elif eff['zeitbank']<=20: eff['rumor_mult']=0.85; eff['price_mult']=1.06
        return eff
    def _zeitbank_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.zeitbank_effect(d); ereignis=''
        if eff['gefahr']:
            dm['zeitbank']=max(0,eff['zeitbank']-14); dm['zeitguthaben']=max(0,eff['zeitguthaben']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='zeitbank_geschlossen'
        elif eff['zeittag_bereit']:
            dm['zeitguthaben']=eff['zeitguthaben']-3
            for k,dv in (('versorgung',5),('pflegekreis',4),('kueche',4),('botennetz',3),('hoffnung',5)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['stadt_schuld']=max(-5,min(5,int(dm.get('stadt_schuld',0))+1))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.4))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+6.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='zeittag'
        for feld in ('tauschregal','kueche','pflegekreis','botennetz'):
            if int(dm.get(feld,50))>=70: dm['zeitbank']=max(0,min(100,int(dm.get('zeitbank',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.zeitbank_effect(d)}
    def begleit_netz_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('sicherheit',50))<=30 or int(dm.get('schulweg',50))<=30 or int(dm.get('hoffnung',50))<=30)
        eff=self._infra('begleit_netz','begleitpaare',d,('Niemand allein','Paare laufen','Paare versteckt','Netz gejagt'),notlage,'begleitnacht_bereit')
        if eff['begleit_netz']>=70: eff['patrol_t']=75.0; eff['trace_mult']=0.85; eff['quiet_mult']=1.2
        elif eff['begleit_netz']<=20: eff['patrol_t']=24.0; eff['trace_mult']=1.12
        return eff
    def _begleit_netz_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.begleit_netz_effect(d); ereignis=''
        if eff['gefahr']:
            dm['begleit_netz']=max(0,eff['begleit_netz']-14); dm['begleitpaare']=max(0,eff['begleitpaare']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='begleitung_gejagt'
        elif eff['begleitnacht_bereit']:
            dm['begleitpaare']=eff['begleitpaare']-3
            for k,dv in (('sicherheit',6),('schulweg',4),('telefonkette',3),('flurpaten',3),('hoffnung',5)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+7.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='begleitnacht'
        for feld in ('flurpaten','telefonkette','schulweg','nachtbus'):
            if int(dm.get(feld,50))>=70: dm['begleit_netz']=max(0,min(100,int(dm.get('begleit_netz',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.begleit_netz_effect(d)}
    def nachtapotheke_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('klinik',50))<=30 or int(dm.get('kuehlkette',50))<=30 or int(dm.get('hoffnung',50))<=30)
        eff=self._infra('nachtapotheke','notfallbeutel',d,('Licht brennt die Nacht','Fenster offen','Beutel versteckt','Apotheke gepluendert'),notlage,'apothekennacht_bereit')
        if eff['nachtapotheke']>=70: eff['quiet_mult']=1.35; eff['trace_mult']=1.06; eff['drain_mult']=0.9
        elif eff['nachtapotheke']<=20: eff['quiet_mult']=0.85
        return eff
    def _nachtapotheke_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.nachtapotheke_effect(d); ereignis=''
        if eff['gefahr']:
            dm['nachtapotheke']=max(0,eff['nachtapotheke']-14); dm['notfallbeutel']=max(0,eff['notfallbeutel']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='apotheke_gepluendert'
        elif eff['apothekennacht_bereit']:
            dm['notfallbeutel']=eff['notfallbeutel']-3
            for k,dv in (('klinik',6),('kuehlkette',4),('hebammen_netz',3),('harm_reduction',3),('hoffnung',5)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+8.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='apothekennacht'
        for feld in ('klinik','kuehlkette','hebammen_netz','harm_reduction'):
            if int(dm.get(feld,50))>=70: dm['nachtapotheke']=max(0,min(100,int(dm.get('nachtapotheke',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.nachtapotheke_effect(d)}
    def schattenraeume_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('wasser',50))<=30 or int(dm.get('energieberatung',50))<=30 or int(dm.get('klinik',50))<=30 or int(dm.get('hoffnung',50))<=30)
        eff=self._infra('schattenraeume','schattenplaetze',d,('Kühle Räume offen', 'Schatten gesucht', 'Plätze versteckt', 'Schattenräume zu'),notlage,'schattennacht_bereit')
        if eff['schattenraeume']>=70: eff['drain_mult']=0.82; eff['quiet_mult']=1.25; eff['patrol_t']=68.0
        elif eff['schattenraeume']<=20: eff['drain_mult']=1.12; eff['quiet_mult']=0.88
        return eff
    def _schattenraeume_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.schattenraeume_effect(d); ereignis=''
        if eff['gefahr']:
            dm['schattenraeume']=max(0,eff['schattenraeume']-14); dm['schattenplaetze']=max(0,eff['schattenplaetze']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='schatten_geschlossen'
        elif eff['schattennacht_bereit']:
            dm['schattenplaetze']=eff['schattenplaetze']-3
            for k,dv in (('wasser',4),('klinik',5),('energieberatung',4),('garten',3),('hoffnung',5)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+5.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='schattennacht'
        for feld in ('wasser','energieberatung','daecher','garten'):
            if int(dm.get(feld,50))>=70: dm['schattenraeume']=max(0,min(100,int(dm.get('schattenraeume',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.schattenraeume_effect(d)}
    def stille_alarme_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('sicherheit',50))<=30 or int(dm.get('flurpaten',50))<=30 or int(dm.get('dolmetschen',50))<=30 or int(dm.get('hoffnung',50))<=30)
        eff=self._infra('stille_alarme','lichtsignale',d,('Licht warnt alle', 'Signale laufen', 'Signale versteckt', 'Nur Sirenen'),notlage,'lichtnacht_bereit')
        if eff['stille_alarme']>=70: eff['trace_mult']=0.8; eff['patrol_t']=78.0; eff['rumor_mult']=1.2
        elif eff['stille_alarme']<=20: eff['trace_mult']=1.14; eff['patrol_t']=24.0
        return eff
    def _stille_alarme_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.stille_alarme_effect(d); ereignis=''
        if eff['gefahr']:
            dm['stille_alarme']=max(0,eff['stille_alarme']-14); dm['lichtsignale']=max(0,eff['lichtsignale']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='signale_abgerissen'
        elif eff['lichtnacht_bereit']:
            dm['lichtsignale']=eff['lichtsignale']-3
            for k,dv in (('sicherheit',6),('flurpaten',4),('dolmetschen',4),('begleit_netz',3),('hoffnung',5)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+6.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='lichtnacht'
        for feld in ('flurpaten','dolmetschen','telefonkette','begleit_netz'):
            if int(dm.get(feld,50))>=70: dm['stille_alarme']=max(0,min(100,int(dm.get('stille_alarme',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.stille_alarme_effect(d)}
    def hygiene_depot_effect(self,d=None):
        dm=self.district_mem(d)
        notlage=(int(dm.get('waschkueche',50))<=30 or int(dm.get('klinik',50))<=30 or int(dm.get('schulweg',50))<=30 or int(dm.get('hoffnung',50))<=30)
        eff=self._infra('hygiene_depot','wuerdepakete',d,('Würde ohne Scham', 'Depot offen', 'Pakete versteckt', 'Depot beschlagnahmt'),notlage,'wuerdenacht_bereit')
        if eff['hygiene_depot']>=70: eff['quiet_mult']=1.3; eff['drain_mult']=0.9; eff['price_mult']=0.95
        elif eff['hygiene_depot']<=20: eff['quiet_mult']=0.86; eff['price_mult']=1.06
        return eff
    def _hygiene_depot_ebene(self,g,d):
        dm=self.district_mem(d); eff=self.hygiene_depot_effect(d); ereignis=''
        if eff['gefahr']:
            dm['hygiene_depot']=max(0,eff['hygiene_depot']-14); dm['wuerdepakete']=max(0,eff['wuerdepakete']-2)
            dm['hoffnung']=max(0,min(100,int(dm.get('hoffnung',50))-4)); ereignis='depot_beschlagnahmt'
        elif eff['wuerdenacht_bereit']:
            dm['wuerdepakete']=eff['wuerdepakete']-3
            for k,dv in (('waschkueche',5),('klinik',4),('schulweg',4),('kinderbetreuung',3),('hoffnung',6)):
                dm[k]=max(0,min(100,int(dm.get(k,50))+dv))
            dm['geruecht']=max(-5.0,min(5.0,float(dm.get('geruecht',0.0))+0.3))
            self.warmth=min(100.0,getattr(self,'warmth',70.0)+8.0)
            self.mem['tower_blick']=max(0,min(100,int(self.mem.get('tower_blick',30))+2)); ereignis='wuerdenacht'
        for feld in ('waschkueche','klinik','nachtapotheke','kinderbetreuung'):
            if int(dm.get(feld,50))>=70: dm['hygiene_depot']=max(0,min(100,int(dm.get('hygiene_depot',50))+2))
        save_memory(self.mem); return {'ereignis':ereignis,**self.hygiene_depot_effect(d)}
    def _projekt_waehlen(self, dm, d):
        """Projekt nach groesster Not waehlen (deterministisch, lesbar)."""
        ds = self.district_state(d)
        if int(dm.get('netz', 50)) <= 35:
            art = 'heizhaus'
        elif ds['versorgung'] <= 40:
            art = 'markt'
        elif ds['sicherheit'] <= 40:
            art = 'laternen'
        else:
            art = 'plaza'
        dm['projekt_art'] = art
        dm['projekt_fortschritt'] = 0
        return art

    def _versprechen_ende(self, dm, district, erfuellt):
        """Versprechen einloesen/brechen: Schuld, Geruecht, Gesicht, Toast."""
        v = self.versprechen(district)
        if not v['art']:
            return
        dm['versprechen_art'] = ''; dm['versprechen_frist'] = 0
        gesicht = v['gesicht']
        dm['versprechen_gesicht'] = ''
        if gesicht:
            e = self.face_state(district, gesicht)
            e['geholfen' if erfuellt else 'angst'] += 2
        dm['stadt_schuld'] = max(-5, min(5, int(dm.get('stadt_schuld', 0)) + (1 if erfuellt else -2)))
        dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + (0.8 if erfuellt else -1.0)))
        dm['propaganda'] = max(0, min(100, int(dm.get('propaganda', 50)) + (-5 if erfuellt else 6)))
        self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + (-4 if erfuellt else 4)))
        if erfuellt:
            self.warmth = min(100.0, getattr(self, 'warmth', 70.0) + 8.0)
        try:
            self.g.toast(('Versprechen gehalten%s: %s. Die Stadt erzählt es weiter.' %
                          ((' an ' + gesicht) if gesicht else '', v['text'])) if erfuellt else
                         ('Versprechen gebrochen%s: %s. Das vergisst man hier nicht.' %
                          ((' an ' + gesicht) if gesicht else '', v['text'])),
                         (170, 255, 210) if erfuellt else (255, 165, 145))
        except Exception:
            pass

    def _remember_echo(self, key, amount, district):
        if key not in ECHO_ART:
            return
        art, sign = ECHO_ART[key]
        e = self.echo(district)
        cur = int(e.get('staerke', 0))
        # Gegentat loescht erst das alte Echo, dann schreibt sie ein neues:
        # Wiedergutmachung ist moeglich, aber nicht mit einem einzigen Klick.
        neu = cur + sign * amount if (cur == 0 or (cur > 0) == (sign > 0)) else cur + sign * amount
        e['staerke'] = max(-5, min(5, neu))
        if e['staerke'] == 0:
            e['art'] = ''
        elif abs(e['staerke']) >= abs(cur) or (cur > 0) != (sign > 0):
            e['art'] = art
        e['ebene'] = int(getattr(self.g, 'floor', 1))

    def remember(self, key, amount=1, ruf=0):
        d = str(int(getattr(self.g, 'district', 0)) % 5)
        for store in (self.mem['viertel'][d], self.run[d]):
            store[key] = int(store.get(key, 0)) + amount
            if ruf:
                store['ruf'] = max(-5, min(5, int(store.get('ruf', 0)) + ruf))
        # Geruecht entsteht aus derselben Tat, aber schneller und lauter als Ruf:
        # Hilfe erzaehlt sich weiter, Angst noch weiter. Chaos ohne Ruf faerbt mit.
        dm = self.mem['viertel'][d]
        delta = ruf * 1.4 + (-0.5 if key in ('chaos', 'psycho_chaos') and not ruf else 0.0)
        if delta:
            before = float(dm.get('geruecht', 0.0))
            dm['geruecht'] = max(-5.0, min(5.0, before + delta))
            if key in RUMOR_ART:
                dm['geruecht_art'] = RUMOR_ART[key]
            crossed = (before < 3.0 <= dm['geruecht']) or (before > -3.0 >= dm['geruecht'])
            if crossed and not getattr(self, 'rumor_told', False):
                self.rumor_told = True
                if dm['geruecht'] > 0:
                    self.radio('Ein gutes Gerücht über die Brüder macht die Runde.', (150, 255, 190))
                else:
                    self.radio('Angst-Gerüchte über die Brüder verbreiten sich.', (255, 160, 140))
        # Gesichter erinnern sich persoenlich: Hilfe zaehlt doppelt, Angst auch.
        # Nur ein Gesicht je Tat (das naechste bekannte), kein Ruf-Farmen an allen.
        faces = RESIDENTS[int(d)]
        known = [f for f in faces if self.face_state(int(d), f[0])['gesehen']]
        pick = (known or list(faces))[(len(key) + amount + dm['gerettet'] * 3 + dm['chaos'] * 5
                                       + dm['festung_genommen'] * 7) % len(known or faces)]  # deterministisch, kein hash()
        e = self.face_state(int(d), pick[0])
        if key in ('gerettet', 'festung_genommen'):
            e['geholfen'] += amount
        elif key in ('verloren', 'chaos', 'psycho_chaos', 'festung_offen'):
            e['angst'] += amount
        # Viertel-Zustand: Taten veraendern Versorgung/Hoffnung/Sicherheit echt.
        # Festung faellt -> Versorgung+Hoffnung rauf, Sicherheit kurz runter (Vakuum);
        # Chaos -> alles runter; Rettung -> Hoffnung+Sicherheit rauf.
        deltas = {'gerettet': (2, 6, 4), 'festung_genommen': (8, 10, -3),
                  'festung_offen': (-4, -6, -8), 'verloren': (-2, -7, -4),
                  'chaos': (-5, -5, -7), 'psycho_chaos': (-3, -8, -9)}
        if key in deltas:
            for store in (self.mem['viertel'][d], self.run[d]):
                for k, dv in zip(('versorgung', 'hoffnung', 'sicherheit'), deltas[key]):
                    store[k] = max(0, min(100, int(store.get(k, 50)) + dv * amount))
        self._remember_echo(key, amount, int(d))
        # Route + Schuld aus derselben Tat: Festung oeffnet Wege und die Stadt
        # schuldet was; Chaos blockiert Wege und die Brueder schulden was.
        if key in ROUTE_ART:
            dm['route'] = ROUTE_ART[key]
            dm['route_staerke'] = 2
        if key in SCHULD_DELTA:
            dm['stadt_schuld'] = max(-5, min(5, int(dm.get('stadt_schuld', 0)) + SCHULD_DELTA[key] * amount))
        if key in NETZ_DELTA:
            dm['netz'] = max(0, min(100, int(dm.get('netz', 50)) + NETZ_DELTA[key] * amount))
        if key in PROPAGANDA_DELTA:
            dm['propaganda'] = max(0, min(100, int(dm.get('propaganda', 50)) + PROPAGANDA_DELTA[key] * amount))
        # Reparatur-Projekt: Taten bauen, Chaos reisst ab, Fertigstellung wirkt
        # dauerhaft und macht die Brueder fuer den Tower sichtbarer.
        if key in PROJEKT_DELTA and dm.get('projekt_art') in PROJEKT:
            art = dm['projekt_art']
            f = int(dm.get('projekt_fortschritt', 0)) + PROJEKT_DELTA[key] * amount
            if f >= 100:
                for k, dv in PROJEKT_BONUS[art].items():
                    dm[k] = max(0, min(100, int(dm.get(k, 50)) + dv))
                if art == 'plaza':
                    dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.8))
                # Projekt-Synergie: Gebautes traegt Infrastruktur dauerhaft mit.
                for feld, dv in {'heizhaus': (('waermestuben', 15), ('wasser', 10), ('tauschregal', 8), ('kueche', 10), ('kleiderkammer', 8), ('brandwache', 12), ('tierstation', 6), ('schlafsaal', 12), ('kuehlkette', 8), ('speicher', 12), ('daecher', 10), ('flurpaten', 10), ('pflegekreis', 10), ('waschkueche', 12), ('mobilitaet', 8), ('jugendraum', 8), ('trauerkreis', 8), ('telefonkette', 8), ('energieberatung', 14), ('kinderbetreuung', 10), ('schuldnerberatung', 8), ('krisenraum', 12), ('offline_raum', 10), ('daten_nachlass', 8), ('prothesen_werkstatt', 10), ('hebammen_netz', 10), ('harm_reduction', 10), ('entlassungs_netz', 8), ('zeitbank', 8), ('begleit_netz', 8), ('nachtapotheke', 10), ('schattenraeume', 10), ('stille_alarme', 10), ('hygiene_depot', 10)),
                                 'markt': (('klinik', 10), ('garten', 10), ('schulweg', 5), ('bibliothek', 5), ('nachtbus', 10), ('tauschregal', 12), ('botennetz', 10), ('kueche', 12), ('fotolabor', 8), ('tierstation', 10), ('lastenrad', 12), ('schlafsaal', 8), ('rechtsberatung', 8), ('daecher', 8), ('dolmetschen', 10), ('pflegekreis', 8), ('waschkueche', 10), ('mobilitaet', 12), ('jugendraum', 10), ('trauerkreis', 8), ('telefonkette', 12), ('energieberatung', 10), ('kinderbetreuung', 12), ('schuldnerberatung', 10), ('krisenraum', 8), ('offline_raum', 10), ('daten_nachlass', 8), ('prothesen_werkstatt', 10), ('hebammen_netz', 10), ('harm_reduction', 10), ('entlassungs_netz', 8), ('zeitbank', 8), ('begleit_netz', 8), ('nachtapotheke', 10), ('schattenraeume', 10), ('stille_alarme', 10), ('hygiene_depot', 10)),
                                 'plaza': (('radio_netz', 8), ('waermestuben', 8), ('garten', 15), ('archiv', 10), ('bibliothek', 15), ('schulweg', 10), ('chor', 15), ('tauschregal', 8), ('kueche', 10), ('kleiderkammer', 10), ('fotolabor', 10), ('tierstation', 12), ('schlafsaal', 10), ('lastenrad', 8), ('rechtsberatung', 12), ('flurpaten', 10), ('dolmetschen', 12), ('pflegekreis', 12), ('waschkueche', 8), ('mobilitaet', 10), ('jugendraum', 15), ('trauerkreis', 14), ('telefonkette', 10), ('energieberatung', 8), ('kinderbetreuung', 14), ('schuldnerberatung', 10), ('krisenraum', 12), ('offline_raum', 10), ('daten_nachlass', 8), ('prothesen_werkstatt', 10), ('hebammen_netz', 10), ('harm_reduction', 10), ('entlassungs_netz', 8), ('zeitbank', 8), ('begleit_netz', 8), ('nachtapotheke', 10), ('schattenraeume', 10), ('stille_alarme', 10), ('hygiene_depot', 10)),
                                 'laternen': (('radio_netz', 10), ('archiv', 5), ('schulweg', 15), ('nachtbus', 12), ('chor', 8), ('botennetz', 12), ('fotolabor', 8), ('brandwache', 10), ('lastenrad', 10), ('kuehlkette', 6), ('speicher', 10), ('rechtsberatung', 8), ('flurpaten', 12), ('dolmetschen', 8), ('waschkueche', 6), ('mobilitaet', 12), ('jugendraum', 10), ('trauerkreis', 8), ('telefonkette', 12), ('energieberatung', 10), ('kinderbetreuung', 10), ('schuldnerberatung', 10), ('krisenraum', 10), ('offline_raum', 10), ('daten_nachlass', 8), ('prothesen_werkstatt', 10), ('hebammen_netz', 10), ('harm_reduction', 10), ('entlassungs_netz', 8), ('zeitbank', 8), ('begleit_netz', 8), ('nachtapotheke', 10), ('schattenraeume', 10), ('stille_alarme', 10), ('hygiene_depot', 10))}[art]:
                    dm[feld] = max(0, min(100, int(dm.get(feld, 50)) + dv))
                dm['stadt_schuld'] = max(-5, min(5, int(dm.get('stadt_schuld', 0)) + 1))
                dm['projekt_fertig'] = int(dm.get('projekt_fertig', 0)) + 1
                dm['projekt_art'] = ''; dm['projekt_fortschritt'] = 0
                self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 6))
                try:
                    self.g.toast('Projekt fertig: %s. %s Die Stadt hat es selbst gebaut - mit euch.'
                                 % PROJEKT[art], (170, 255, 210))
                except Exception:
                    pass
            else:
                dm['projekt_fortschritt'] = max(0, f)
        if key in ZUFLUCHT_DELTA:
            dm['zuflucht_vorrat'] = max(0, min(5, int(dm.get('zuflucht_vorrat', 0)) + ZUFLUCHT_DELTA[key] * amount))
        if key in WERKSTATT_DELTA:
            dm['werkstatt'] = max(0, min(100, int(dm.get('werkstatt', 50)) + WERKSTATT_DELTA[key] * amount))
        for feld, delta_map in (('klinik', KLINIK_DELTA), ('radio_netz', RADIO_DELTA),
                                ('waermestuben', WAERMESTUBEN_DELTA), ('garten', GARTEN_DELTA)):
            if key in delta_map:
                dm[feld] = max(0, min(100, int(dm.get(feld, 50)) + delta_map[key] * amount))
        if key in SAATGUT_DELTA:
            dm['saatgut'] = max(0, min(5, int(dm.get('saatgut', 0)) + SAATGUT_DELTA[key] * amount))
        if key in ('chaos', 'psycho_chaos'):
            dm['wachstum'] = max(0, int(dm.get('wachstum', 0)) - (15 if key == 'chaos' else 25) * amount)
        for feld, delta_map in (('wasser', WASSER_DELTA), ('schulweg', SCHULWEG_DELTA),
                                ('bibliothek', BIBLIOTHEK_DELTA)):
            if key in delta_map:
                dm[feld] = max(0, min(100, int(dm.get(feld, 50)) + delta_map[key] * amount))
        if key in BRUNNEN_DELTA:
            dm['brunnen'] = max(0, min(5, int(dm.get('brunnen', 0)) + BRUNNEN_DELTA[key] * amount))
        if key in BUECHER_DELTA:
            dm['buecher'] = max(0, int(dm.get('buecher', 0)) + BUECHER_DELTA[key] * amount)
        for feld, delta_map in (('nachtbus', NACHTBUS_DELTA), ('tauschregal', TAUSCHREGAL_DELTA),
                                ('chor', CHOR_DELTA), ('botennetz', BOTENNETZ_DELTA),
                                ('kueche', KUECHE_DELTA), ('kleiderkammer', KLEIDERKAMMER_DELTA),
                                ('fotolabor', FOTOLABOR_DELTA), ('brandwache', BRANDWACHE_DELTA),
                                ('tierstation', TIERSTATION_DELTA), ('schlafsaal', SCHLAFSAAL_DELTA),
                                ('lastenrad', LASTENRAD_DELTA), ('kuehlkette', KUEHLKETTE_DELTA),
                                ('speicher', SPEICHER_DELTA), ('daecher', DAECHER_DELTA),
                                ('rechtsberatung', RECHTSBERATUNG_DELTA), ('flurpaten', FLURPATEN_DELTA),
                                ('dolmetschen', DOLMETSCHEN_DELTA), ('pflegekreis', PFLEGEKREIS_DELTA),
                                ('waschkueche', WASCHKUECHE_DELTA), ('mobilitaet', MOBILITAET_DELTA),
                                ('jugendraum', JUGENDRAUM_DELTA), ('trauerkreis', TRAUERKREIS_DELTA),
                                ('telefonkette', TELEFONKETTE_DELTA), ('energieberatung', ENERGIEBERATUNG_DELTA),
                                ('kinderbetreuung', KINDERBETREUUNG_DELTA), ('schuldnerberatung', SCHULDNERBERATUNG_DELTA),
                                ('krisenraum', KRISENRAUM_DELTA), ('offline_raum', OFFLINE_RAUM_DELTA),
                                ('daten_nachlass', DATEN_NACHLASS_DELTA), ('prothesen_werkstatt', PROTHESEN_WERKSTATT_DELTA),
                                ('hebammen_netz', HEBAMMEN_NETZ_DELTA), ('harm_reduction', HARM_REDUCTION_DELTA),
                                ('entlassungs_netz', ENTLASSUNGS_NETZ_DELTA), ('zeitbank', ZEITBANK_DELTA),
                                ('begleit_netz', BEGLEIT_NETZ_DELTA), ('nachtapotheke', NACHTAPOTHEKE_DELTA),
                                ('schattenraeume', SCHATTENRAEUME_DELTA), ('stille_alarme', STILLE_ALARME_DELTA),
                                ('hygiene_depot', HYGIENE_DEPOT_DELTA)):
            if key in delta_map:
                dm[feld] = max(0, min(100, int(dm.get(feld, 50)) + delta_map[key] * amount))
        if key in ZEITGUTHABEN_DELTA:
            dm['zeitguthaben'] = max(0, min(5, int(dm.get('zeitguthaben', 0)) + ZEITGUTHABEN_DELTA[key] * amount))
        if key in BEGLEITPAARE_DELTA:
            dm['begleitpaare'] = max(0, min(5, int(dm.get('begleitpaare', 0)) + BEGLEITPAARE_DELTA[key] * amount))
        if key in NOTFALLBEUTEL_DELTA:
            dm['notfallbeutel'] = max(0, min(5, int(dm.get('notfallbeutel', 0)) + NOTFALLBEUTEL_DELTA[key] * amount))
        if key in SCHATTENPLAETZE_DELTA:
            dm['schattenplaetze'] = max(0, min(5, int(dm.get('schattenplaetze', 0)) + SCHATTENPLAETZE_DELTA[key] * amount))
        if key in LICHTSIGNALE_DELTA:
            dm['lichtsignale'] = max(0, min(5, int(dm.get('lichtsignale', 0)) + LICHTSIGNALE_DELTA[key] * amount))
        if key in WUERDEPAKETE_DELTA:
            dm['wuerdepakete'] = max(0, min(5, int(dm.get('wuerdepakete', 0)) + WUERDEPAKETE_DELTA[key] * amount))
        if key in FAHRKARTEN_DELTA:
            dm['fahrkarten'] = max(0, min(5, int(dm.get('fahrkarten', 0)) + FAHRKARTEN_DELTA[key] * amount))
        if key in WERKZEUGE_DELTA:
            dm['werkzeuge'] = max(0, min(5, int(dm.get('werkzeuge', 0)) + WERKZEUGE_DELTA[key] * amount))
        if key in LIEDER_DELTA:
            dm['lieder'] = max(0, int(dm.get('lieder', 0)) + LIEDER_DELTA[key] * amount)
        if key in PAKETE_DELTA:
            dm['pakete'] = max(0, min(5, int(dm.get('pakete', 0)) + PAKETE_DELTA[key] * amount))
        if key in MAHLZEITEN_DELTA:
            dm['mahlzeiten'] = max(0, int(dm.get('mahlzeiten', 0)) + MAHLZEITEN_DELTA[key] * amount)
        if key in MAENTEL_DELTA:
            dm['maentel'] = max(0, min(5, int(dm.get('maentel', 0)) + MAENTEL_DELTA[key] * amount))
        if key in BEWEISE_DELTA:
            dm['beweise'] = max(0, min(5, int(dm.get('beweise', 0)) + BEWEISE_DELTA[key] * amount))
        if key in LOESCHMITTEL_DELTA:
            dm['loeschmittel'] = max(0, min(5, int(dm.get('loeschmittel', 0)) + LOESCHMITTEL_DELTA[key] * amount))
        if key in TIERE_DELTA:
            dm['tiere'] = max(0, min(5, int(dm.get('tiere', 0)) + TIERE_DELTA[key] * amount))
        if key in BETTEN_DELTA:
            dm['betten'] = max(0, min(5, int(dm.get('betten', 0)) + BETTEN_DELTA[key] * amount))
        if key in RAEDER_DELTA:
            dm['raeder'] = max(0, min(5, int(dm.get('raeder', 0)) + RAEDER_DELTA[key] * amount))
        if key in MEDIZIN_DELTA:
            dm['medizin'] = max(0, min(5, int(dm.get('medizin', 0)) + MEDIZIN_DELTA[key] * amount))
        for feld, delta_map in (('ladungen', LADUNGEN_DELTA), ('material', MATERIAL_DELTA), ('faelle', FAELLE_DELTA), ('schluessel', SCHLUESSEL_DELTA), ('sprachen', SPRACHEN_DELTA), ('besuche', BESUCHE_DELTA), ('seife', SEIFE_DELTA),
                                ('teile', TEILE_DELTA), ('spiele', SPIELE_DELTA), ('kerzen', KERZEN_DELTA),
                                ('anrufe', ANRUFE_DELTA), ('daemmung', DAEMMUNG_DELTA),
                                ('betreuungsplaetze', BETREUUNGSPLAETZE_DELTA), ('schuldenplaene', SCHULDENPLAENE_DELTA),
                                ('ruheplaetze', RUHEPLAETZE_DELTA), ('funkstille', FUNKSTILLE_DELTA),
                                ('nachlassbriefe', NACHLASSBRIEFE_DELTA), ('prothesenteile', PROTHESENTEILE_DELTA),
                                ('geburtskoffer', GEBURTSKOFFER_DELTA), ('schutzpakete', SCHUTZPAKETE_DELTA),
                                ('besuchspakete', BESUCHSPAKETE_DELTA)):
            if key in delta_map:
                dm[feld] = max(0, min(5, int(dm.get(feld, 0)) + delta_map[key] * amount))
        if key in ARCHIV_DELTA:
            dm['archiv'] = max(0, min(100, int(dm.get('archiv', 50)) + ARCHIV_DELTA[key] * amount))
            dm['namen'] = max(0, int(dm.get('namen', 0)) + NAMEN_DELTA[key] * amount)
            dm['namen_gesendet'] = min(dm['namen'], int(dm.get('namen_gesendet', 0)))
        # Tower-Blick: sichtbar werden kostet, Warnnetz versteckt die Haelfte.
        if key in TOWER_DELTA:
            delta = TOWER_DELTA[key] * amount
            if delta > 0 and self.warnnetz_effect(int(d))['stark']:
                delta = delta // 2
            self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + delta))
        # Versprechen: Rettung/Festung erfuellt, Chaos/Psycho bricht es sofort.
        if dm.get('versprechen_art'):
            if key in ('gerettet', 'festung_genommen'):
                self._versprechen_ende(dm, int(d), True)
            elif key in ('chaos', 'psycho_chaos'):
                self._versprechen_ende(dm, int(d), False)
        save_memory(self.mem)

    def district_state(self, d=None):
        dm = self.district_mem(d)
        v, h, si = (int(dm.get(k, 50)) for k in ('versorgung', 'hoffnung', 'sicherheit'))
        label = ('blühend' if min(v, h, si) >= 65 else 'hoffnungsvoll' if h >= 65
                 else 'notleidend' if v <= 30 else 'verängstigt' if si <= 30
                 else 'resigniert' if h <= 30 else 'angespannt' if min(v, h, si) <= 40 else 'stabil')
        # Preis: knappe Versorgung teuer, gute Versorgung + Hoffnung guenstig, fair gedeckelt
        price = max(0.88, min(1.15, 1.0 + (50 - v) * 0.003 - max(0, h - 60) * 0.001))
        return {'versorgung': v, 'hoffnung': h, 'sicherheit': si, 'label': label, 'price_mult': price}

    def rumor(self, d=None):
        return float(self.district_mem(d).get('geruecht', 0.0))

    def spread_rumors(self):
        """Bei Ebenenwechsel: Geruechte verblassen im Ursprung und wandern
        abgeschwaecht in die Nachbarviertel - sie eilen den Bruedern voraus."""
        vals = [float(self.mem['viertel'][str(i)].get('geruecht', 0.0)) for i in range(5)]
        arts = [self.mem['viertel'][str(i)].get('geruecht_art', '') for i in range(5)]
        for i in range(5):
            if abs(vals[i]) >= 1.5:
                for j in ((i - 1) % 5, (i + 1) % 5):
                    dm = self.mem['viertel'][str(j)]
                    cur = float(dm.get('geruecht', 0.0))
                    # Annäherung statt Addition: kein Aufschaukeln durch Rückkopplung,
                    # ein schwächeres Nachbar-Gerücht wird vom stärkeren überschrieben.
                    if abs(vals[i]) > abs(cur):
                        # Piratenradio traegt Geruechte weiter, Jamming bremst sie.
                        faktor = min(0.5, 0.35 * soft_mult([self.radio_effect(i)['rumor_mult'], self.archiv_effect(i)['rumor_mult'], self.bibliothek_effect(i)['rumor_mult'], self.nachtbus_effect(i)['rumor_mult'], self.chor_effect(i)['rumor_mult'], self.botennetz_effect(i)['rumor_mult'], self.fotolabor_effect(i)['rumor_mult'], self.tierstation_effect(i)['rumor_mult'], self.schlafsaal_effect(i)['rumor_mult'], self.lastenrad_effect(i)['rumor_mult'], self.speicher_effect(i)['rumor_mult'], self.daecher_effect(i)['rumor_mult'], self.rechtsberatung_effect(i)['rumor_mult'], self.flurpaten_effect(i)['rumor_mult'], self.dolmetschen_effect(i)['rumor_mult'], self.pflegekreis_effect(i)['rumor_mult'], self.waschkueche_effect(i)['rumor_mult'], self.mobilitaet_effect(i)['rumor_mult'], self.jugendraum_effect(i)['rumor_mult'], self.trauerkreis_effect(i)['rumor_mult'], self.telefonkette_effect(i)['rumor_mult'], self.energieberatung_effect(i)['rumor_mult'], self.kinderbetreuung_effect(i)['rumor_mult'], self.schuldnerberatung_effect(i)['rumor_mult'], self.krisenraum_effect(i)['rumor_mult'], self.offline_raum_effect(i)['rumor_mult'], self.daten_nachlass_effect(i)['rumor_mult'], self.prothesen_werkstatt_effect(i)['rumor_mult'], self.hebammen_netz_effect(i)['rumor_mult'], self.harm_reduction_effect(i)['rumor_mult'], self.entlassungs_netz_effect(i)['rumor_mult'], self.zeitbank_effect(i)['rumor_mult'], self.begleit_netz_effect(i)['rumor_mult'], self.nachtapotheke_effect(i)['rumor_mult'], self.schattenraeume_effect(i)['rumor_mult'], self.stille_alarme_effect(i)['rumor_mult'], self.hygiene_depot_effect(i)['rumor_mult']], 1.9))
                        dm['geruecht'] = max(-5.0, min(5.0, cur + (vals[i] - cur) * faktor))
                    if abs(vals[i]) >= 3.0 and arts[i]:
                        dm['geruecht_art'] = arts[i]
            dm = self.mem['viertel'][str(i)]
            # Zustand driftet langsam zur Mitte, Hoffnung strahlt schwach auf Nachbarn
            for k in ('versorgung', 'hoffnung', 'sicherheit'):
                cur = int(dm.get(k, 50)); dm[k] = max(0, min(100, cur + (1 if cur < 50 else -1 if cur > 50 else 0)))
            if int(dm.get('hoffnung', 50)) >= 70:
                for j in ((i - 1) % 5, (i + 1) % 5):
                    nb = self.mem['viertel'][str(j)]
                    nb['hoffnung'] = max(0, min(100, int(nb.get('hoffnung', 50)) + 1))
            wk = int(dm.get('werkstatt', 50)); dm['werkstatt'] = max(0, min(100, wk + (1 if wk < 50 else -1 if wk > 50 else 0)))
            for k in ('klinik', 'radio_netz', 'waermestuben', 'garten', 'archiv', 'wasser', 'schulweg', 'bibliothek', 'nachtbus', 'tauschregal', 'chor', 'botennetz', 'kueche', 'kleiderkammer', 'fotolabor', 'brandwache', 'tierstation', 'schlafsaal', 'lastenrad', 'kuehlkette', 'speicher', 'daecher', 'rechtsberatung', 'flurpaten', 'dolmetschen', 'pflegekreis', 'waschkueche', 'mobilitaet', 'jugendraum', 'trauerkreis', 'telefonkette', 'energieberatung', 'kinderbetreuung', 'schuldnerberatung', 'krisenraum', 'offline_raum', 'daten_nachlass', 'prothesen_werkstatt', 'hebammen_netz', 'harm_reduction', 'entlassungs_netz', 'zeitbank', 'begleit_netz', 'nachtapotheke', 'schattenraeume', 'stille_alarme', 'hygiene_depot'):
                cur = int(dm.get(k, 50)); dm[k] = max(0, min(100, cur + (1 if cur < 50 else -1 if cur > 50 else 0)))
            if int(dm.get('werkstatt', 50)) >= 70:  # Werkstatt haelt Klinik-Geraete am Laufen
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
            if int(dm.get('wasser', 50)) >= 70:  # Hygiene + Giessen tragen Klinik/Garten
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
                dm['garten'] = max(0, min(100, int(dm.get('garten', 50)) + 1))
            if int(dm.get('nachtbus', 50)) >= 70:  # Mobilitaet traegt Klinik + Schulweg
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
                dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 1))
            if int(dm.get('tauschregal', 50)) >= 70:  # Teilen traegt Werkstatt + Versorgung
                dm['werkstatt'] = max(0, min(100, int(dm.get('werkstatt', 50)) + 1))
                dm['versorgung'] = max(0, min(100, int(dm.get('versorgung', 50)) + 1))
            if int(dm.get('chor', 50)) >= 70:  # Singen traegt Hoffnung + Bibliothek
                dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 1))
                dm['bibliothek'] = max(0, min(100, int(dm.get('bibliothek', 50)) + 1))
            if int(dm.get('botennetz', 50)) >= 70:  # Boten tragen Archiv + Klinik
                dm['archiv'] = max(0, min(100, int(dm.get('archiv', 50)) + 1))
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
            if int(dm.get('kueche', 50)) >= 70:  # Suppe traegt Versorgung + Hoffnung
                dm['versorgung'] = max(0, min(100, int(dm.get('versorgung', 50)) + 1))
                dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 1))
            if int(dm.get('kleiderkammer', 50)) >= 70:  # Maentel tragen Schulweg + Stuben
                dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 1))
                dm['waermestuben'] = max(0, min(100, int(dm.get('waermestuben', 50)) + 1))
            if int(dm.get('fotolabor', 50)) >= 70:  # Bilder tragen Archiv + Brandwache
                dm['archiv'] = max(0, min(100, int(dm.get('archiv', 50)) + 1))
                dm['brandwache'] = max(0, min(100, int(dm.get('brandwache', 50)) + 1))
            if int(dm.get('brandwache', 50)) >= 70:  # Wache schuetzt Archiv + Kueche
                dm['archiv'] = max(0, min(100, int(dm.get('archiv', 50)) + 1))
                dm['kueche'] = max(0, min(100, int(dm.get('kueche', 50)) + 1))
            if int(dm.get('tierstation', 50)) >= 70:  # Tiere tragen Schulweg + Hoffnung
                dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 1))
                dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 1))
            if int(dm.get('schlafsaal', 50)) >= 70:  # Schlaf traegt Stuben + Schulweg
                dm['waermestuben'] = max(0, min(100, int(dm.get('waermestuben', 50)) + 1))
                dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 1))
            if int(dm.get('lastenrad', 50)) >= 70:  # Raeder tragen Versorgung + Boten
                dm['versorgung'] = max(0, min(100, int(dm.get('versorgung', 50)) + 1))
                dm['botennetz'] = max(0, min(100, int(dm.get('botennetz', 50)) + 1))
            if int(dm.get('kuehlkette', 50)) >= 70:  # Medizin traegt Klinik + Schlafsaal
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
                dm['schlafsaal'] = max(0, min(100, int(dm.get('schlafsaal', 50)) + 1))
            if int(dm.get('speicher', 50)) >= 70:  # Akkus tragen Netz + Kuehlkette
                dm['netz'] = max(0, min(100, int(dm.get('netz', 50)) + 1))
                dm['kuehlkette'] = max(0, min(100, int(dm.get('kuehlkette', 50)) + 1))
            if int(dm.get('daecher', 50)) >= 70:  # Dichte Daecher tragen Schlaf + Stuben
                dm['schlafsaal'] = max(0, min(100, int(dm.get('schlafsaal', 50)) + 1))
                dm['waermestuben'] = max(0, min(100, int(dm.get('waermestuben', 50)) + 1))
            if int(dm.get('rechtsberatung', 50)) >= 70:  # Recht traegt Schlaf + Hoffnung
                dm['schlafsaal'] = max(0, min(100, int(dm.get('schlafsaal', 50)) + 1))
                dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 1))
            if int(dm.get('flurpaten', 50)) >= 70:  # Paten tragen Sicherheit + Schlaf
                dm['sicherheit'] = max(0, min(100, int(dm.get('sicherheit', 50)) + 1))
                dm['schlafsaal'] = max(0, min(100, int(dm.get('schlafsaal', 50)) + 1))
            if int(dm.get('dolmetschen', 50)) >= 70:  # Verstehen traegt Schulweg + Archiv
                dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 1))
                dm['archiv'] = max(0, min(100, int(dm.get('archiv', 50)) + 1))
            if int(dm.get('pflegekreis', 50)) >= 70:  # Besuche tragen Klinik + Hoffnung
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
                dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 1))
            if int(dm.get('waschkueche', 50)) >= 70:  # Hygiene traegt Klinik + Kleider
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
                dm['kleiderkammer'] = max(0, min(100, int(dm.get('kleiderkammer', 50)) + 1))
            if int(dm.get('mobilitaet', 50)) >= 70:  # Rampen tragen Pflege + Schulweg
                dm['pflegekreis'] = max(0, min(100, int(dm.get('pflegekreis', 50)) + 1))
                dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 1))
            if int(dm.get('jugendraum', 50)) >= 70:  # Lachen traegt Schulweg + Hoffnung
                dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 1))
                dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 1))
            if int(dm.get('trauerkreis', 50)) >= 70:  # Abschied traegt Archiv + Hoffnung
                dm['archiv'] = max(0, min(100, int(dm.get('archiv', 50)) + 1))
                dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 1))
            if int(dm.get('telefonkette', 50)) >= 70:  # Anrufe tragen Pflege + Sicherheit
                dm['pflegekreis'] = max(0, min(100, int(dm.get('pflegekreis', 50)) + 1))
                dm['sicherheit'] = max(0, min(100, int(dm.get('sicherheit', 50)) + 1))
            if int(dm.get('energieberatung', 50)) >= 70:  # Daemmung traegt Netz + Stuben
                dm['netz'] = max(0, min(100, int(dm.get('netz', 50)) + 1))
                dm['waermestuben'] = max(0, min(100, int(dm.get('waermestuben', 50)) + 1))
            if int(dm.get('kinderbetreuung', 50)) >= 70:  # Betreuung traegt Schulweg + Pflege
                dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 1))
                dm['pflegekreis'] = max(0, min(100, int(dm.get('pflegekreis', 50)) + 1))
            if int(dm.get('schuldnerberatung', 50)) >= 70:  # Befreiung traegt Schlaf + Hoffnung
                dm['schlafsaal'] = max(0, min(100, int(dm.get('schlafsaal', 50)) + 1))
                dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 1))
            if int(dm.get('krisenraum', 50)) >= 70:  # Ruhe traegt Klinik + Hoffnung
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
                dm['hoffnung'] = max(0, min(100, int(dm.get('hoffnung', 50)) + 1))
            if int(dm.get('offline_raum', 50)) >= 70:  # Stille traegt Sicherheit + Krise
                dm['sicherheit'] = max(0, min(100, int(dm.get('sicherheit', 50)) + 1))
                dm['krisenraum'] = max(0, min(100, int(dm.get('krisenraum', 50)) + 1))
            if int(dm.get('daten_nachlass', 50)) >= 70:  # Namen traegen Archiv + Trauer
                dm['archiv'] = max(0, min(100, int(dm.get('archiv', 50)) + 1))
                dm['trauerkreis'] = max(0, min(100, int(dm.get('trauerkreis', 50)) + 1))
            if int(dm.get('prothesen_werkstatt', 50)) >= 70:  # Koerper traegt Mobilitaet + Klinik
                dm['mobilitaet'] = max(0, min(100, int(dm.get('mobilitaet', 50)) + 1))
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
            if int(dm.get('hebammen_netz', 50)) >= 70:  # Geburt traegt Klinik + Kinder
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
                dm['kinderbetreuung'] = max(0, min(100, int(dm.get('kinderbetreuung', 50)) + 1))
            if int(dm.get('harm_reduction', 50)) >= 70:  # Schutz traegt Krise + Pflege
                dm['krisenraum'] = max(0, min(100, int(dm.get('krisenraum', 50)) + 1))
                dm['pflegekreis'] = max(0, min(100, int(dm.get('pflegekreis', 50)) + 1))
            if int(dm.get('entlassungs_netz', 50)) >= 70:  # Heimkehr traegt Recht + Schlaf
                dm['rechtsberatung'] = max(0, min(100, int(dm.get('rechtsberatung', 50)) + 1))
                dm['schlafsaal'] = max(0, min(100, int(dm.get('schlafsaal', 50)) + 1))
            if int(dm.get('zeitbank', 50)) >= 70:  # Zeit traegt Pflege + Kueche
                dm['pflegekreis'] = max(0, min(100, int(dm.get('pflegekreis', 50)) + 1))
                dm['kueche'] = max(0, min(100, int(dm.get('kueche', 50)) + 1))
            if int(dm.get('begleit_netz', 50)) >= 70:  # Paare tragen Sicherheit + Schulweg
                dm['sicherheit'] = max(0, min(100, int(dm.get('sicherheit', 50)) + 1))
                dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 1))
            if int(dm.get('nachtapotheke', 50)) >= 70:  # Licht traegt Klinik + Kuehlkette
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
                dm['kuehlkette'] = max(0, min(100, int(dm.get('kuehlkette', 50)) + 1))
            if int(dm.get('schattenraeume', 50)) >= 70:  # Schatten kuehlt Wasser + Klinik
                dm['wasser'] = max(0, min(100, int(dm.get('wasser', 50)) + 1))
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
            if int(dm.get('stille_alarme', 50)) >= 70:  # Licht traegt Sicherheit + Flur
                dm['sicherheit'] = max(0, min(100, int(dm.get('sicherheit', 50)) + 1))
                dm['flurpaten'] = max(0, min(100, int(dm.get('flurpaten', 50)) + 1))
            if int(dm.get('hygiene_depot', 50)) >= 70:  # Wuerde traegt Wasch + Klinik
                dm['waschkueche'] = max(0, min(100, int(dm.get('waschkueche', 50)) + 1))
                dm['klinik'] = max(0, min(100, int(dm.get('klinik', 50)) + 1))
            if int(dm.get('bibliothek', 50)) >= 70:  # Wissen traegt Schulweg + Archiv
                dm['schulweg'] = max(0, min(100, int(dm.get('schulweg', 50)) + 1))
                dm['archiv'] = max(0, min(100, int(dm.get('archiv', 50)) + 1))
            # Piratenradio laesst Tower-Luegen zerfallen, schwaches Radio laesst sie wachsen.
            dm['propaganda'] = max(0, min(100, int(dm.get('propaganda', 50))
                                           + self.radio_effect(i)['propaganda_decay'] + self.archiv_effect(i)['propaganda_decay'] + self.bibliothek_effect(i)['propaganda_decay'] + self.chor_effect(i)['propaganda_decay'] + self.fotolabor_effect(i)['propaganda_decay'] + self.rechtsberatung_effect(i)['propaganda_decay'] + self.dolmetschen_effect(i)['propaganda_decay'] + self.jugendraum_effect(i)['propaganda_decay'] + self.trauerkreis_effect(i)['propaganda_decay'] + self.telefonkette_effect(i)['propaganda_decay'] + self.schuldnerberatung_effect(i)['propaganda_decay'] + self.krisenraum_effect(i)['propaganda_decay'] + self.offline_raum_effect(i)['propaganda_decay'] + self.daten_nachlass_effect(i)['propaganda_decay'] + self.entlassungs_netz_effect(i)['propaganda_decay'] + self.zeitbank_effect(i)['propaganda_decay'] + self.begleit_netz_effect(i)['propaganda_decay'] + self.nachtapotheke_effect(i)['propaganda_decay'] + self.schattenraeume_effect(i)['propaganda_decay'] + self.stille_alarme_effect(i)['propaganda_decay'] + self.hygiene_depot_effect(i)['propaganda_decay']))
            if self.fest_effect(i)['art'] == 'fest' and float(dm.get('geruecht', 0)) > 0:
                dm['geruecht'] = max(-5.0, min(5.0, float(dm['geruecht']) + 0.3))
            for k in ('netz', 'propaganda'):
                cur = int(dm.get(k, 50)); dm[k] = max(0, min(100, cur + (1 if cur < 50 else -1 if cur > 50 else 0)))
            if int(dm.get('netz', 50)) >= 70:  # starkes Netz stuetzt Nachbarn
                for j in ((i - 1) % 5, (i + 1) % 5):
                    nb = self.mem['viertel'][str(j)]
                    nb['netz'] = max(0, min(100, int(nb.get('netz', 50)) + 1))
            dm['geruecht'] = float(dm.get('geruecht', 0.0)) * 0.88
            if abs(dm['geruecht']) < 0.4:
                dm['geruecht'] = 0.0
                dm['geruecht_art'] = ''
            # Echo-Orte verblassen langsamer als Geruechte (1 Stufe je 2 Ebenen
            # ueber den Betrag), verschwinden aber ohne neue Taten irgendwann.
            # Routen halten zwei Ebenen, dann normalisiert sich die Versorgung.
            if int(dm.get('route_staerke', 0)) > 0:
                dm['route_staerke'] = int(dm['route_staerke']) - 1
                if not dm['route_staerke']:
                    dm['route'] = ''
            e = self.echo(i); s = int(e.get('staerke', 0))
            if s and abs(s) <= 2:
                e['staerke'] = s - (1 if s > 0 else -1)
                if not e['staerke']:
                    e['art'] = ''
        # Tower vergisst langsam, aber nie ganz: Drift Richtung 30 je Ebene.
        t = int(self.mem.get('tower_blick', 30))
        self.mem['tower_blick'] = max(0, min(100, t - 2 if t > 30 else t + 1 if t < 30 else t))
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
        self.news_displays = []  # dicts x,y,col,off - reine Welt-Displays, keine Hitbox
        self.radio_t = 6.0
        self.radio_cd = 0.0
        self.last_stars = 0
        self.last_seen = False
        self.known_told = False
        self.rumor_told = False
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
        self.quiet_used = set()
        self.quiet_hold = 0.0
        self.room_told = set()
        self.waerme_told = set()
        self.waerme_quelle = ''
        self.brother_t = random.uniform(20, 40)
        self.brother_seen = set()
        self.enemy_life_t = random.uniform(12, 25)
        self.pulse_offset = 0.0
        self.pulse_idx = 0
        self.pulse = PULSE_PHASES[0]
        self.pulse_told = False
        self.front_key, self.front_next = 'klar', 'klar'
        self.front = FRONTS['klar']
        self.front_switched = False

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
        self.spread_rumors()
        self.floor_seen = g.floor
        # Stadtpuls-Versatz: jede Ebene/Viertel startet in anderer Phase,
        # deterministisch aus Seed, damit Warten/Einkaufen/Hacken planbar ist.
        self.pulse_offset = (int(getattr(g, 'seed', 0)) + int(g.floor) * 37
                             + int(getattr(g, 'district', 0)) * 53) % PULSE_CYCLE
        self.pulse_idx, self.pulse, _rest = pulse_at(0, self.pulse_offset)
        g.pulse_phase = self.pulse['name']
        if not getattr(g, 'indoor', False):
            g.toast('Stadtpuls %s: %s' % (self.pulse['name'], self.pulse['desc']), self.pulse['col'])
        # Wetterfront + Vorhersage: planbar aus Seed, Wechsel nach 150 s.
        season0 = getattr(g, 'season', 'winter')
        self.front_key, self.front_next = front_at(getattr(g, 'seed', 0), g.floor, season0)
        self.front = FRONTS[self.front_key]
        g.wetterfront = self.front['name']
        if not getattr(g, 'indoor', False):
            g.toast('Wetterfront %s: %s Danach: %s.' % (self.front['name'], self.front['desc'],
                    FRONTS[self.front_next]['name']), (170, 215, 255))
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
        ident = FLOOR_IDENTITY.get(int(g.floor))
        if ident:
            g.toast('Ebene %d %s – %s. %s' % (g.floor, ident[0], ident[1], ident[2]), (255, 220, 170))
            ev0 = getattr(g, 'events', None)
            if ev0 is not None and g.players:
                ev0.signs.append((g.players[0].x, g.players[0].y - 90, ident[0].upper(), (255, 220, 170)))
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
        rumor = self.rumor(d)
        if abs(rumor) >= 2.5 and abs(ruf) < 2:
            # Das Geruecht war schneller als die Brueder: Viertel kennt sie schon.
            if rumor > 0:
                g.toast('Ein Gerücht ist euch vorausgeeilt: %s erwartet Helfer. Preise und Blicke sind freundlich.' % name,
                        (150, 255, 190))
            else:
                g.toast('Ein Gerücht ist euch vorausgeeilt: %s fürchtet euch schon. Läden vorsichtig, Streifen wachsam.' % name,
                        (255, 160, 140))
        echo = self.echo_effect(d)
        if echo['art'] and abs(echo['staerke']) >= 2 and not getattr(g, 'indoor', False):
            g.toast('Echo-Ort %s: %s' % (echo['title'], echo['desc']),
                    (170, 255, 210) if echo['staerke'] > 0 else (255, 175, 150))
        route = self.route_effect(d)
        if route['art'] and not getattr(g, 'indoor', False):
            g.toast('%s: %s' % (route['title'], route['desc']),
                    (170, 255, 210) if route['art'] in ('offen', 'hilfe') else (255, 190, 150))
        schuld = self.schuld(d)
        netz, prop = self.netz_effect(d), self.propaganda_effect(d)
        if not getattr(g, 'indoor', False) and (netz['netz'] >= 70 or netz['netz'] <= 20):
            g.toast('Energie-Netz %s (%d): %s' % (netz['label'], netz['netz'],
                    'Heizung, Tee und RAM laufen. Die Stadt ist hell.' if netz['netz'] >= 70
                    else 'Fenster dunkel, Tee schwach, Kälte zieht. Festung oder Hilfe bringt Strom zurück.'),
                    (170, 255, 210) if netz['netz'] >= 70 else (255, 175, 150))
        if not getattr(g, 'indoor', False) and (prop['propaganda'] >= 70 or prop['propaganda'] <= 20):
            g.toast('Propaganda %s (%d): %s' % (prop['label'], prop['propaganda'],
                    'Tower-News nennt euch Gefahr. Preise, Streifen und Trace spüren es.' if prop['propaganda'] >= 70
                    else 'Eure Taten widerlegen den Tower. Gerüchte wandern freundlich.'),
                    (255, 175, 150) if prop['propaganda'] >= 70 else (170, 255, 210))
        # Versprechen: Fristablauf bricht, neues nur bei verdientem Vertrauen.
        vsp = self.versprechen(d)
        if vsp['art'] and int(g.floor) > vsp['frist']:
            self._versprechen_ende(dm, d, False)
            vsp = self.versprechen(d)
        if not vsp['art'] and int(g.floor) < 9:
            friends = [f[0] for f in RESIDENTS[d] if self.face_mood(d, f[0]) == 'freund']
            if friends or ruf >= 2:
                ds0 = self.district_state(d)
                notlage = min(('versorgung', 'hoffnung', 'sicherheit'), key=lambda k: ds0[k])
                art = 'waerme' if netz['netz'] <= 25 else notlage
                gesicht = friends[0] if friends else RESIDENTS[d][0][0]
                dm['versprechen_art'] = art
                dm['versprechen_frist'] = int(g.floor) + 2
                dm['versprechen_gesicht'] = gesicht
                save_memory(self.mem)
                g.toast('Versprechen an %s bis Ebene %d: %s. Rettung oder Festung hält es, Chaos bricht es.'
                        % (gesicht, dm['versprechen_frist'], VERSPRECHEN_TEXT[art]), (255, 220, 180))
        # Reparatur-Projekt: neu waehlen, wenn keins laeuft (nicht im Tower).
        if dm.get('projekt_art') not in PROJEKT and int(g.floor) < 10:
            art = self._projekt_waehlen(dm, d)
            save_memory(self.mem)
            if not getattr(g, 'indoor', False):
                g.toast('Stadtprojekt %s: %s Rettung und Festung bauen mit, Chaos reisst ab.'
                        % PROJEKT[art], (190, 235, 255))
        projekt = self.projekt_effect(d)
        fest, werk, zuflucht = self.fest_effect(d), self.werkstatt_effect(d), self.zuflucht_effect(d)
        klinik, radio, stuben = self.klinik_effect(d), self.radio_effect(d), self.waermestuben_effect(d)
        if not getattr(g, 'indoor', False) and (klinik['klinik'] >= 70 or klinik['klinik'] <= 20 or klinik['untergrund']):
            g.toast('Klinik-Netz %s (%d): %s' % (klinik['label'], klinik['klinik'],
                    'Sanis kennen eure Gesichter. Rast heilt, stille Momente mehr.' if klinik['klinik'] >= 70 and not klinik['untergrund']
                    else 'Klinik versteckt sich vor dem Tower. Weniger Heilung, weniger Spur.' if klinik['untergrund']
                    else 'Kaum Medizin im Viertel. Hilfe und Festung bringen Sanis zurück.'),
                    (170, 255, 210) if klinik['klinik'] >= 70 else (255, 190, 150))
        if not getattr(g, 'indoor', False) and (radio['effektiv'] >= 70 or radio['effektiv'] <= 20):
            g.toast('Piratenradio %s (%d): %s' % (radio['label'], radio['radio'],
                    'Sender widerlegen den Tower. Gerüchte und RAM laufen.' if radio['effektiv'] >= 70
                    else 'Tower-News hat das Wort. Sender bauen heisst Wahrheit bauen.'),
                    (170, 255, 210) if radio['effektiv'] >= 70 else (255, 190, 150))
        if stuben['gefahr'] and not getattr(g, 'indoor', False):
            dm['waermestuben'] = max(0, stuben['waermestuben'] - 12)
            save_memory(self.mem)
            stuben = self.waermestuben_effect(d)
            g.toast('Wärmestuben geräumt: Tower-Leute haben offene Öfen geschlossen. '
                    'Freunde hätten sie versteckt - Warnnetz zählt.', (255, 165, 145))
        elif not getattr(g, 'indoor', False) and (stuben['waermestuben'] >= 70 or stuben['waermestuben'] <= 20):
            g.toast('Wärmestuben %s (%d): %s' % (stuben['label'], stuben['waermestuben'],
                    'Holzöfen und Tee-Küchen: Kälte zieht weniger, auch ohne Strom.' if stuben['waermestuben'] >= 70
                    else 'Alle warmen Räume zu. Die Kälte gehört dem Tower.'),
                    (255, 220, 170) if stuben['waermestuben'] >= 70 else (170, 210, 255))
        wasser = self._wasser_ebene(g, d) if not getattr(g, 'indoor', False) else self.wasser_effect(d)
        if not getattr(g, 'indoor', False) and (wasser.get('ereignis') or wasser['wasser'] >= 70 or wasser['wasser'] <= 20):
            _wt = {'abgestellt': 'Wasser abgestellt: Tower-Leute haben Pumpen geschlossen. Freunde hätten sie versteckt - Warnnetz zählt.',
                   'notbrunnen': 'Notbrunnen geöffnet: Reservewasser für alle. Hoffnung steigt, Brunnen leert sich.',
                   'nachbar_wasser': 'Nachbar-Wasser per Piratenradio: Ein Viertel mit Überschuss teilt.',
                   'regen_brunnen': 'Regen füllt die Brunnen-Reserve.',
                   'eingefroren': 'Rohre eingefroren: Kaltfront ohne Netz und Öfen nimmt das Wasser.',
                   'durst': 'Durst im Viertel: Hitze zehrt am Wasser. Brunnen und Schatten zählen.'}.get(wasser.get('ereignis'),
                   'Wasser/Brunnen %s (%d, Reserve %d): %s' % (wasser['label'], wasser['wasser'], wasser['brunnen'],
                    'Brunnen laufen, Tee und Klinik haben Wasser.' if wasser['wasser'] >= 70 else 'Hähne trocken. Hilfe öffnet Pumpen, Chaos bricht Rohre.'))
            g.toast(_wt, (150, 220, 255) if wasser['wasser'] >= 70 or wasser.get('ereignis') in ('notbrunnen', 'nachbar_wasser', 'regen_brunnen') else (255, 190, 150))
        garten = self._garten_ebene(g, d) if not getattr(g, 'indoor', False) else self.garten_effect(d)
        if not getattr(g, 'indoor', False) and (garten.get('ereignis') or garten['garten'] >= 70 or garten['garten'] <= 20 or garten['ernte_bereit']):
            _gt = {'ernte': 'Ernte im Viertel: %d Körbe Essen, Saatgut zurück in die Kammer. Versorgung und Hoffnung steigen.' % garten.get('ertrag', 0),
                   'beschlagnahmt': 'Gärten beschlagnahmt: Tower-Leute haben Beete geräumt. Freunde hätten sie versteckt - Warnnetz zählt.',
                   'gepflanzt': 'Gepflanzt: Gesichter haben Saatgut in die Beete gebracht. Jetzt entscheidet Wetter und Schutz.',
                   'saatgut_tausch': 'Saatgut-Tausch per Piratenradio: Ein Nachbarviertel hat Samen geschickt.'}.get(garten.get('ereignis'),
                   'Viertelgärten %s (%d, Wachstum %d, Saatgut %d): %s' % (garten['label'], garten['garten'], garten['wachstum'], garten['saatgut'],
                    'Grüne Dächer gegen Neon. Essen, Tee und Hoffnung wachsen hier.' if garten['garten'] >= 70 else 'Beete zertrampelt. Hilfe pflanzt Zukunft, Chaos nimmt sie.'))
            g.toast(_gt, (170, 255, 190) if garten['garten'] >= 70 or garten.get('ereignis') in ('ernte', 'gepflanzt', 'saatgut_tausch') else (255, 190, 150))
        archiv = self._archiv_ebene(g, d) if not getattr(g, 'indoor', False) else self.archiv_effect(d)
        if not getattr(g, 'indoor', False) and (archiv.get('ereignis') or archiv['archiv'] >= 70 or archiv['archiv'] <= 20):
            _at = {'zensur': 'Zensur-Razzia: Tower-Leute haben Archiv-Kisten verbrannt. Freunde hätten sie versteckt - Warnnetz zählt.',
                   'namen_sendung': 'Namen-Sendung: Piratenradio liest die bewahrten Namen vor. Propaganda zerfällt, der Tower hört mit.'}.get(archiv.get('ereignis'),
                   'Archiv der Namen %s (%d, %d Namen, %d neu): %s' % (archiv['label'], archiv['archiv'], archiv['namen'], archiv['namen_neu'],
                    'Gesichter schreiben zurueck, wen der Tower loeschen wollte.' if archiv['archiv'] >= 70 else 'Verbrannte Akten: Tower-Luegen haben leichtes Spiel. Hilfe bewahrt Namen.'))
            g.toast(_at, (200, 255, 230) if archiv['archiv'] >= 70 or archiv.get('ereignis') == 'namen_sendung' else (255, 190, 150))
        bibliothek = self._bibliothek_ebene(g, d) if not getattr(g, 'indoor', False) else self.bibliothek_effect(d)
        if not getattr(g, 'indoor', False) and (bibliothek.get('ereignis') or bibliothek['bibliothek'] >= 70 or bibliothek['bibliothek'] <= 20):
            _bt = {'bibliothek_raz': 'Bibliothek-Razzia: Tower-Leute haben Regale geräumt. Freunde hätten Bücher versteckt - Warnnetz zählt.',
                   'lesekreis': 'Lesekreis: Drei Bücher wandern durchs Viertel. Propaganda zerfällt, Schulweg wird sicherer.'}.get(bibliothek.get('ereignis'),
                   'Offene Bibliothek %s (%d, %d Bücher): %s' % (bibliothek['label'], bibliothek['bibliothek'], bibliothek['buecher'],
                    'Lesesaal offen: Wissen gegen Tower-Bildschirme.' if bibliothek['bibliothek'] >= 70 else 'Regale leer. Hilfe sammelt Bücher, Chaos verbrennt sie.'))
            g.toast(_bt, (200, 230, 255) if bibliothek['bibliothek'] >= 70 or bibliothek.get('ereignis') == 'lesekreis' else (255, 190, 150))
        schulweg = self._schulweg_ebene(g, d) if not getattr(g, 'indoor', False) else self.schulweg_effect(d)
        if not getattr(g, 'indoor', False) and (schulweg.get('ereignis') in ('eingeschuechtert', 'schulweg_leer') or schulweg['schulweg'] >= 70 or schulweg['schulweg'] <= 20):
            _st = {'eingeschuechtert': 'Schulweg eingeschüchtert: Tower-Leute haben Kinder vertrieben. Freunde hätten gewarnt - Warnnetz zählt.',
                   'schulweg_leer': 'Schulweg leer: Kinder bleiben drinnen. Das lauteste Zeichen von Angst.'}.get(schulweg.get('ereignis'),
                   'Schulweg %s (%d): %s' % (schulweg['label'], schulweg['schulweg'],
                    'Kinder lachen im Neon. Dafür lohnt sich alles.' if schulweg['schulweg'] >= 70 else 'Leere Wege. Sicherheit und Bibliothek bringen Kinder zurück.'))
            g.toast(_st, (255, 230, 180) if schulweg['schulweg'] >= 70 else (255, 190, 150))
        nachtbus = self._nachtbus_ebene(g, d) if not getattr(g, 'indoor', False) else self.nachtbus_effect(d)
        if not getattr(g, 'indoor', False) and (nachtbus.get('ereignis') or nachtbus['nachtbus'] >= 70 or nachtbus['nachtbus'] <= 20):
            _nt = {'bus_kontrolle': 'Haltestellen-Kontrolle: Tower-Leute haben Busse gestoppt. Freunde hätten gewarnt - Warnnetz zählt.',
                   'nachtfahrt': 'Nachtfahrt: Der Bus bringt Versorgung, Medizin und Kinder durch. Mobilität ist Freiheit.'}.get(nachtbus.get('ereignis'),
                   'Nachtbus %s (%d, Fahrkarten %d): %s' % (nachtbus['label'], nachtbus['nachtbus'], nachtbus['fahrkarten'],
                    'Busse fahren, Klinik und Schulweg erreichbar.' if nachtbus['nachtbus'] >= 70 else 'Keine Busse. Hilfe bringt Linien zurück, Chaos blockiert Straßen.'))
            g.toast(_nt, (170, 230, 255) if nachtbus['nachtbus'] >= 70 or nachtbus.get('ereignis') == 'nachtfahrt' else (255, 190, 150))
        tauschregal = self._tauschregal_ebene(g, d) if not getattr(g, 'indoor', False) else self.tauschregal_effect(d)
        if not getattr(g, 'indoor', False) and (tauschregal.get('ereignis') or tauschregal['tauschregal'] >= 70 or tauschregal['tauschregal'] <= 20):
            _tt = {'regal_beschlagnahmt': 'Tauschregal beschlagnahmt: Tower-Leute haben Regale geräumt. Freunde hätten sie versteckt - Warnnetz zählt.',
                   'ausleihe': 'Werkzeug-Ausleihe: Das Viertel leiht, was es hat. Projekt und Werkstatt kommen voran, ohne Credits.'}.get(tauschregal.get('ereignis'),
                   'Tauschregal %s (%d, Werkzeuge %d): %s' % (tauschregal['label'], tauschregal['tauschregal'], tauschregal['werkzeuge'],
                    'Regale voll: Teilen statt Kaufen.' if tauschregal['tauschregal'] >= 70 else 'Regale leer. Hilfe füllt sie, Chaos plündert.'))
            g.toast(_tt, (200, 255, 210) if tauschregal['tauschregal'] >= 70 or tauschregal.get('ereignis') == 'ausleihe' else (255, 190, 150))
        chor = self._chor_ebene(g, d) if not getattr(g, 'indoor', False) else self.chor_effect(d)
        if not getattr(g, 'indoor', False) and (chor.get('ereignis') or chor['chor'] >= 70 or chor['chor'] <= 20):
            _ct = {'chor_verbot': 'Chor verboten: Tower-Leute haben Säle geschlossen. Freunde hätten gewarnt - Warnnetz zählt.',
                   'konzert': 'Konzert im Viertel: Lieder gegen Tower-Bildschirme. Propaganda zerfällt, Hoffnung singt mit.'}.get(chor.get('ereignis'),
                   'Chor %s (%d, %d Lieder): %s' % (chor['label'], chor['chor'], chor['lieder'],
                    'Chor singt, die Stadt hört sich selbst.' if chor['chor'] >= 70 else 'Säele leer. Hilfe öffnet Proberäume, Chaos vertreibt Sänger.'))
            g.toast(_ct, (255, 215, 240) if chor['chor'] >= 70 or chor.get('ereignis') == 'konzert' else (255, 190, 150))
        botennetz = self._botennetz_ebene(g, d) if not getattr(g, 'indoor', False) else self.botennetz_effect(d)
        if not getattr(g, 'indoor', False) and (botennetz.get('ereignis') or botennetz['botennetz'] >= 70 or botennetz['botennetz'] <= 20):
            _bot = {'boten_kontrolle': 'Boten-Kontrolle: Tower-Leute haben Taschen durchsucht. Freunde hätten gewarnt - Warnnetz zählt.',
                   'lieferung': 'Lieferung durch die Not: Boten bringen Medizin, Essen und Namen durch Hintergassen.'}.get(botennetz.get('ereignis'),
                   'Botennetz %s (%d, Pakete %d): %s' % (botennetz['label'], botennetz['botennetz'], botennetz['pakete'],
                    'Kuriere fahren, Gerüchte und Hilfe sind schneller als der Tower.' if botennetz['botennetz'] >= 70 else 'Keine Boten. Hilfe öffnet Treffpunkte, Chaos jagt sie.'))
            g.toast(_bot, (170, 255, 230) if botennetz['botennetz'] >= 70 or botennetz.get('ereignis') == 'lieferung' else (255, 190, 150))
        kueche = self._kueche_ebene(g, d) if not getattr(g, 'indoor', False) else self.kueche_effect(d)
        if not getattr(g, 'indoor', False) and (kueche.get('ereignis') or kueche['kueche'] >= 70 or kueche['kueche'] <= 20):
            _kt = {'kueche_geschlossen': 'Küche geschlossen: Tower-Leute nennen Suppe eine Versammlung. Freunde hätten gewarnt - Warnnetz zählt.',
                   'gemeinsames_essen': 'Gemeinsames Essen: Suppe, Lachen, Wärme. Niemand isst allein, solange die Stadt lebt.'}.get(kueche.get('ereignis'),
                   'Gemeinschaftsküche %s (%d, Mahlzeiten %d): %s' % (kueche['label'], kueche['kueche'], kueche['mahlzeiten'],
                    'Töpfe voll: Essen ist Wärme, die man teilen kann.' if kueche['kueche'] >= 70 else 'Küche kalt. Hilfe füllt Töpfe, Chaos kippt sie.'))
            g.toast(_kt, (255, 220, 170) if kueche['kueche'] >= 70 or kueche.get('ereignis') == 'gemeinsames_essen' else (255, 190, 150))
        kleiderkammer = self._kleiderkammer_ebene(g, d) if not getattr(g, 'indoor', False) else self.kleiderkammer_effect(d)
        if not getattr(g, 'indoor', False) and (kleiderkammer.get('ereignis') or kleiderkammer['kleiderkammer'] >= 70 or kleiderkammer['kleiderkammer'] <= 20):
            _klt = {'kammer_beschlagnahmt': 'Kleiderkammer beschlagnahmt: Tower-Leute nehmen Mäntel. Freunde hätten sie versteckt - Warnnetz zählt.',
                   'maentel_ausgabe': 'Mäntel-Ausgabe: Kinder und Alte bekommen Wärme zum Anziehen. Der Schulweg atmet.'}.get(kleiderkammer.get('ereignis'),
                   'Kleiderkammer %s (%d, Mäntel %d): %s' % (kleiderkammer['label'], kleiderkammer['kleiderkammer'], kleiderkammer['maentel'],
                    'Regale voll: Niemand friert allein.' if kleiderkammer['kleiderkammer'] >= 70 else 'Regale leer. Hilfe sortiert Spenden, Chaos plündert.'))
            g.toast(_klt, (200, 230, 255) if kleiderkammer['kleiderkammer'] >= 70 or kleiderkammer.get('ereignis') == 'maentel_ausgabe' else (255, 190, 150))
        fotolabor = self._fotolabor_ebene(g, d) if not getattr(g, 'indoor', False) else self.fotolabor_effect(d)
        if not getattr(g, 'indoor', False) and (fotolabor.get('ereignis') or fotolabor['fotolabor'] >= 70 or fotolabor['fotolabor'] <= 20):
            _ft = {'kamera_raz': 'Kamera-Razzia: Tower-Leute haben Filme beschlagnahmt. Freunde hätten sie versteckt - Warnnetz zählt.',
                   'beweis_ausstellung': 'Beweisfoto-Ausstellung: Bilder zeigen, was Tower-News löscht. Propaganda zerfällt.'}.get(fotolabor.get('ereignis'),
                   'Fotolabor %s (%d, Beweise %d): %s' % (fotolabor['label'], fotolabor['fotolabor'], fotolabor['beweise'],
                    'Dunkelkammer offen: Wahrheit hat Gesichter.' if fotolabor['fotolabor'] >= 70 else 'Filme verbrannt. Hilfe öffnet Dunkelkammern, Chaos zerstört Beweise.'))
            g.toast(_ft, (255, 240, 190) if fotolabor['fotolabor'] >= 70 or fotolabor.get('ereignis') == 'beweis_ausstellung' else (255, 190, 150))
        brandwache = self._brandwache_ebene(g, d) if not getattr(g, 'indoor', False) else self.brandwache_effect(d)
        if not getattr(g, 'indoor', False) and (brandwache.get('ereignis') or brandwache['brandwache'] >= 70 or brandwache['brandwache'] <= 20):
            _brt = {'wache_verboten': 'Brandwache verboten: Tower-Leute nennen Eimer eine Miliz. Freunde hätten gewarnt - Warnnetz zählt.',
                    'brand_einsatz': 'Brand-Einsatz: Eimerkette rettet Stuben, Küche und Archiv. Die Stadt löscht selbst.'}.get(brandwache.get('ereignis'),
                    'Brandwache %s (%d, Löschmittel %d): %s' % (brandwache['label'], brandwache['brandwache'], brandwache['loeschmittel'],
                     'Eimerkette bereit: Feuer hat Gegner.' if brandwache['brandwache'] >= 70 else 'Keine Wache. Hilfe füllt Depots, Chaos legt Feuer.'))
            g.toast(_brt, (255, 190, 150) if brandwache['brandwache'] >= 70 or brandwache.get('ereignis') == 'brand_einsatz' else (255, 170, 140))
        tierstation = self._tierstation_ebene(g, d) if not getattr(g, 'indoor', False) else self.tierstation_effect(d)
        if not getattr(g, 'indoor', False) and (tierstation.get('ereignis') or tierstation['tierstation'] >= 70 or tierstation['tierstation'] <= 20):
            _tit = {'tiere_geraeumt': 'Tiere geräumt: Tower-Leute haben Streuner vertrieben. Freunde hätten sie versteckt - Warnnetz zählt.',
                    'tier_vermittlung': 'Tier-Vermittlung: Kinder und Gesichter bekommen Tiere. Hoffnung hat Fell und Pfoten.'}.get(tierstation.get('ereignis'),
                    'Tierstation %s (%d, Tiere %d): %s' % (tierstation['label'], tierstation['tierstation'], tierstation['tiere'],
                     'Station offen: Tiere warnen, wärmen, bleiben.' if tierstation['tierstation'] >= 70 else 'Strassen leer. Hilfe füllt Näpfe, Chaos vertreibt Tiere.'))
            g.toast(_tit, (210, 255, 200) if tierstation['tierstation'] >= 70 or tierstation.get('ereignis') == 'tier_vermittlung' else (255, 190, 150))
        schlafsaal = self._schlafsaal_ebene(g, d) if not getattr(g, 'indoor', False) else self.schlafsaal_effect(d)
        if not getattr(g, 'indoor', False) and (schlafsaal.get('ereignis') or schlafsaal['schlafsaal'] >= 70 or schlafsaal['schlafsaal'] <= 20):
            _sst = {'saal_geraeumt': 'Schlafsaal geräumt: Tower-Leute haben Schlafende vertrieben. Freunde hätten sie versteckt - Warnnetz zählt.',
                    'betten_nacht': 'Betten-Nacht: Niemand schläft draussen. Stuben, Schulweg und Hoffnung atmen.'}.get(schlafsaal.get('ereignis'),
                    'Schlafsaal %s (%d, Betten %d): %s' % (schlafsaal['label'], schlafsaal['schlafsaal'], schlafsaal['betten'],
                     'Betten frei: Schlaf ist Widerstand.' if schlafsaal['schlafsaal'] >= 70 else 'Saal geräumt. Hilfe öffnet Säle, Chaos vertreibt Schlafende.'))
            g.toast(_sst, (190, 220, 255) if schlafsaal['schlafsaal'] >= 70 or schlafsaal.get('ereignis') == 'betten_nacht' else (255, 190, 150))
        lastenrad = self._lastenrad_ebene(g, d) if not getattr(g, 'indoor', False) else self.lastenrad_effect(d)
        if not getattr(g, 'indoor', False) and (lastenrad.get('ereignis') or lastenrad['lastenrad'] >= 70 or lastenrad['lastenrad'] <= 20):
            _lrt = {'raeder_beschlagnahmt': 'Lastenräder beschlagnahmt: Tower-Leute nennen sie Fluchtfahrzeuge. Freunde hätten sie versteckt - Warnnetz zählt.',
                    'lasten_fahrt': 'Lasten-Fahrt: Räder bringen Essen, Medizin und Hoffnung durch die Not.'}.get(lastenrad.get('ereignis'),
                    'Lastenrad-Flotte %s (%d, Räder %d): %s' % (lastenrad['label'], lastenrad['lastenrad'], lastenrad['raeder'],
                     'Flotte rollt: Schwere Hilfe ohne Motor.' if lastenrad['lastenrad'] >= 70 else 'Keine Räder. Hilfe repariert, Chaos stiehlt sie.'))
            g.toast(_lrt, (170, 255, 210) if lastenrad['lastenrad'] >= 70 or lastenrad.get('ereignis') == 'lasten_fahrt' else (255, 190, 150))
        kuehlkette = self._kuehlkette_ebene(g, d) if not getattr(g, 'indoor', False) else self.kuehlkette_effect(d)
        if not getattr(g, 'indoor', False) and (kuehlkette.get('ereignis') or kuehlkette['kuehlkette'] >= 70 or kuehlkette['kuehlkette'] <= 20):
            _kkt = {'medizin_rationiert': 'Medizin rationiert: Tower-Leute zählen Kühlboxen. Freunde hätten sie versteckt - Warnnetz zählt.',
                    'medizin_ausgabe': 'Medizin-Ausgabe: Kühlboxen öffnen sich für Klinik und Schlafsaal. Niemand wird allein krank.'}.get(kuehlkette.get('ereignis'),
                    'Kühlkette %s (%d, Medizin %d): %s' % (kuehlkette['label'], kuehlkette['kuehlkette'], kuehlkette['medizin'],
                     'Kühlboxen kalt: Medizin kommt an.' if kuehlkette['kuehlkette'] >= 70 else 'Kette gerissen. Hilfe kühlt, Chaos bricht Boxen.'))
            g.toast(_kkt, (180, 240, 255) if kuehlkette['kuehlkette'] >= 70 or kuehlkette.get('ereignis') == 'medizin_ausgabe' else (255, 190, 150))
        speicher = self._speicher_ebene(g, d) if not getattr(g, 'indoor', False) else self.speicher_effect(d)
        if not getattr(g, 'indoor', False) and (speicher.get('ereignis') or speicher['speicher'] >= 70 or speicher['speicher'] <= 20):
            _spt = {'akkus_beschlagnahmt': 'Akkus beschlagnahmt: Tower-Leute nennen Notstrom Diebstahl. Warnnetz zählt.',
                    'blackout_nacht': 'Blackout-Nacht: Akkus tragen Klinik, Kühlboxen und Radio. Fenster bleiben hell.'}.get(speicher.get('ereignis'),
                    'Notstrom %s (%d, Ladungen %d): %s' % (speicher['label'], speicher['speicher'], speicher['ladungen'],
                     'Fenster hell: Die Stadt speichert Licht.' if speicher['speicher'] >= 70 else 'Speicher leer. Hilfe lädt, Chaos sprengt Akkus.'))
            g.toast(_spt, (255, 240, 170) if speicher['speicher'] >= 70 or speicher.get('ereignis') == 'blackout_nacht' else (255, 190, 150))
        daecher = self._daecher_ebene(g, d) if not getattr(g, 'indoor', False) else self.daecher_effect(d)
        if not getattr(g, 'indoor', False) and (daecher.get('ereignis') or daecher['daecher'] >= 70 or daecher['daecher'] <= 20):
            _dat = {'reparatur_verboten': 'Dach-Reparatur verboten: Tower-Leute nennen Leitern illegal. Warnnetz zählt.',
                    'dach_wochenende': 'Dach-Wochenende: Leitern, Planen, Nachbarn. Schlafsaal und Stuben bleiben trocken.'}.get(daecher.get('ereignis'),
                    'Dächer %s (%d, Material %d): %s' % (daecher['label'], daecher['daecher'], daecher['material'],
                     'Dächer dicht: Wohnen bleibt.' if daecher['daecher'] >= 70 else 'Dächer offen. Hilfe dichtet, Chaos reisst Planen ab.'))
            g.toast(_dat, (210, 230, 255) if daecher['daecher'] >= 70 or daecher.get('ereignis') == 'dach_wochenende' else (255, 190, 150))
        rechtsberatung = self._rechtsberatung_ebene(g, d) if not getattr(g, 'indoor', False) else self.rechtsberatung_effect(d)
        if not getattr(g, 'indoor', False) and (rechtsberatung.get('ereignis') or rechtsberatung['rechtsberatung'] >= 70 or rechtsberatung['rechtsberatung'] <= 20):
            _rbt = {'beratung_geschlossen': 'Rechtsberatung geschlossen: Tower nennt Paragraphen Aufwiegelung. Warnnetz zählt.',
                    'fall_gewonnen': 'Fall gewonnen: Räumung gestoppt. Schlafsaal bleibt, Urteil hängt im Fenster.'}.get(rechtsberatung.get('ereignis'),
                    'Rechtsberatung %s (%d, Fälle %d): %s' % (rechtsberatung['label'], rechtsberatung['rechtsberatung'], rechtsberatung['faelle'],
                     'Beratung offen: Recht statt Rache.' if rechtsberatung['rechtsberatung'] >= 70 else 'Beratung geschlossen. Hilfe öffnet Ordner, Chaos verbrennt sie.'))
            g.toast(_rbt, (200, 255, 220) if rechtsberatung['rechtsberatung'] >= 70 or rechtsberatung.get('ereignis') == 'fall_gewonnen' else (255, 190, 150))
        flurpaten = self._flurpaten_ebene(g, d) if not getattr(g, 'indoor', False) else self.flurpaten_effect(d)
        if not getattr(g, 'indoor', False) and (flurpaten.get('ereignis') or flurpaten['flurpaten'] >= 70 or flurpaten['flurpaten'] <= 20):
            _fpt = {'schluessel_abgenommen': 'Schlüssel abgenommen: Tower nennt Nachbarschaft ein Risiko. Warnnetz zählt.',
                    'schluesselrunde': 'Schlüsselrunde: Paten öffnen Höfe, schauen nach Alten, Flure werden warm.'}.get(flurpaten.get('ereignis'),
                    'Flurpaten %s (%d, Schlüssel %d): %s' % (flurpaten['label'], flurpaten['flurpaten'], flurpaten['schluessel'],
                     'Höfe offen: Vertrauen statt Überwachung.' if flurpaten['flurpaten'] >= 70 else 'Paten vertrieben. Hilfe öffnet Höfe, Chaos jagt sie.'))
            g.toast(_fpt, (255, 225, 180) if flurpaten['flurpaten'] >= 70 or flurpaten.get('ereignis') == 'schluesselrunde' else (255, 190, 150))
        dolmetschen = self._dolmetschen_ebene(g, d) if not getattr(g, 'indoor', False) else self.dolmetschen_effect(d)
        if not getattr(g, 'indoor', False) and (dolmetschen.get('ereignis') or dolmetschen['dolmetschen'] >= 70 or dolmetschen['dolmetschen'] <= 20):
            _dmt = {'sprechstunde_verboten': 'Sprechstunde verboten: Tower fürchtet viele Stimmen. Warnnetz zählt.',
                    'sprechstunde': 'Sprechstunde: Briefe werden gelesen, Ämter verstanden, Lügen übersetzt.'}.get(dolmetschen.get('ereignis'),
                    'Dolmetsch-Netz %s (%d, Sprachen %d): %s' % (dolmetschen['label'], dolmetschen['dolmetschen'], dolmetschen['sprachen'],
                     'Sprechstunde offen: Verstehen ist Macht.' if dolmetschen['dolmetschen'] >= 70 else 'Sprechstunde geschlossen. Hilfe öffnet sie, Chaos vertreibt Sprachen.'))
            g.toast(_dmt, (190, 240, 255) if dolmetschen['dolmetschen'] >= 70 or dolmetschen.get('ereignis') == 'sprechstunde' else (255, 190, 150))
        pflegekreis = self._pflegekreis_ebene(g, d) if not getattr(g, 'indoor', False) else self.pflegekreis_effect(d)
        if not getattr(g, 'indoor', False) and (pflegekreis.get('ereignis') or pflegekreis['pflegekreis'] >= 70 or pflegekreis['pflegekreis'] <= 20):
            _pkt = {'besuche_verboten': 'Besuche verboten: Tower nennt Fürsorge illegal. Warnnetz zählt.',
                    'besuchsrunde': 'Besuchsrunde: Türen öffnen sich, Tee, Medizin, niemand bleibt allein.'}.get(pflegekreis.get('ereignis'),
                    'Pflegekreis %s (%d, Besuche %d): %s' % (pflegekreis['label'], pflegekreis['pflegekreis'], pflegekreis['besuche'],
                     'Türen offen: Fürsorge ist Infrastruktur.' if pflegekreis['pflegekreis'] >= 70 else 'Pflege vertrieben. Hilfe bringt Besuche, Chaos vertreibt sie.'))
            g.toast(_pkt, (255, 210, 225) if pflegekreis['pflegekreis'] >= 70 or pflegekreis.get('ereignis') == 'besuchsrunde' else (255, 190, 150))
        waschkueche = self._waschkueche_ebene(g, d) if not getattr(g, 'indoor', False) else self.waschkueche_effect(d)
        if not getattr(g, 'indoor', False) and (waschkueche.get('ereignis') or waschkueche['waschkueche'] >= 70 or waschkueche['waschkueche'] <= 20):
            _wkt = {'seife_rationiert': 'Seife rationiert: Tower nennt Sauberkeit Luxus. Warnnetz zählt.',
                    'waschtag': 'Waschtag: Dampf, saubere Mäntel, Bettwäsche für Klinik und Schlafsaal.'}.get(waschkueche.get('ereignis'),
                    'Waschküche %s (%d, Seife %d): %s' % (waschkueche['label'], waschkueche['waschkueche'], waschkueche['seife'],
                     'Maschinen laufen: Sauberkeit ist Würde.' if waschkueche['waschkueche'] >= 70 else 'Waschküche zu. Hilfe öffnet sie, Chaos zerstört Maschinen.'))
            g.toast(_wkt, (190, 235, 255) if waschkueche['waschkueche'] >= 70 or waschkueche.get('ereignis') == 'waschtag' else (255, 190, 150))
        mobilitaet = self._mobilitaet_ebene(g, d) if not getattr(g, 'indoor', False) else self.mobilitaet_effect(d)
        if not getattr(g, 'indoor', False) and (mobilitaet.get('ereignis') or mobilitaet['mobilitaet'] >= 70 or mobilitaet['mobilitaet'] <= 20):
            _mbt = {'hilfsmittel_beschlagnahmt': 'Hilfsmittel beschlagnahmt: Tower nennt Rampen illegal. Warnnetz zählt.',
                    'reparaturtag': 'Reparaturtag: Rollstühle rollen, Gehhilfen halten, Rampen öffnen Wege.'}.get(mobilitaet.get('ereignis'),
                    'Mobilitäts-Werkstatt %s (%d, Teile %d): %s' % (mobilitaet['label'], mobilitaet['mobilitaet'], mobilitaet['teile'],
                     'Rampen offen: Niemand bleibt ans Haus gefesselt.' if mobilitaet['mobilitaet'] >= 70 else 'Werkstatt zu. Hilfe repariert, Chaos stiehlt Räder.'))
            g.toast(_mbt, (200, 255, 225) if mobilitaet['mobilitaet'] >= 70 or mobilitaet.get('ereignis') == 'reparaturtag' else (255, 190, 150))
        jugendraum = self._jugendraum_ebene(g, d) if not getattr(g, 'indoor', False) else self.jugendraum_effect(d)
        if not getattr(g, 'indoor', False) and (jugendraum.get('ereignis') or jugendraum['jugendraum'] >= 70 or jugendraum['jugendraum'] <= 20):
            _jrt = {'jugendraum_geschlossen': 'Jugendraum geschlossen: Tower fürchtet lachende Kinder. Warnnetz zählt.',
                    'spielenachmittag': 'Spielenachmittag: Spiele, Bücher, warmer Raum. Kein Kind wird Rekrut.'}.get(jugendraum.get('ereignis'),
                    'Jugendraum %s (%d, Spiele %d): %s' % (jugendraum['label'], jugendraum['jugendraum'], jugendraum['spiele'],
                     'Raum voller Lachen: Zukunft ist kein Tower-Eigentum.' if jugendraum['jugendraum'] >= 70 else 'Jugendraum zu. Hilfe öffnet ihn, Chaos leert ihn.'))
            g.toast(_jrt, (255, 235, 190) if jugendraum['jugendraum'] >= 70 or jugendraum.get('ereignis') == 'spielenachmittag' else (255, 190, 150))
        trauerkreis = self._trauerkreis_ebene(g, d) if not getattr(g, 'indoor', False) else self.trauerkreis_effect(d)
        if not getattr(g, 'indoor', False) and (trauerkreis.get('ereignis') or trauerkreis['trauerkreis'] >= 70 or trauerkreis['trauerkreis'] <= 20):
            _trt = {'abschied_verboten': 'Abschied verboten: Tower fürchtet Kerzen und Namen. Warnnetz zählt.',
                    'abschiedsrunde': 'Abschiedsrunde: Kerzen, Namen, ein Lied. Niemand wird vergessen.'}.get(trauerkreis.get('ereignis'),
                    'Trauerkreis %s (%d, Kerzen %d): %s' % (trauerkreis['label'], trauerkreis['trauerkreis'], trauerkreis['kerzen'],
                     'Kerzen brennen: Abschied ist kein Tower-Eigentum.' if trauerkreis['trauerkreis'] >= 70 else 'Trauer verboten. Hilfe zündet Kerzen, Chaos löscht sie.'))
            g.toast(_trt, (255, 220, 190) if trauerkreis['trauerkreis'] >= 70 or trauerkreis.get('ereignis') == 'abschiedsrunde' else (255, 190, 150))
        telefonkette = self._telefonkette_ebene(g, d) if not getattr(g, 'indoor', False) else self.telefonkette_effect(d)
        if not getattr(g, 'indoor', False) and (telefonkette.get('ereignis') or telefonkette['telefonkette'] >= 70 or telefonkette['telefonkette'] <= 20):
            _tkt = {'kette_zerschlagen': 'Telefonkette zerschlagen: Tower hört mit. Warnnetz zählt.',
                    'anrufrunde': 'Anrufrunde: Alle haben geantwortet. Niemand verschwindet leise.'}.get(telefonkette.get('ereignis'),
                    'Telefonkette %s (%d, Anrufe %d): %s' % (telefonkette['label'], telefonkette['telefonkette'], telefonkette['anrufe'],
                     'Kette klingelt: Niemand bleibt allein.' if telefonkette['telefonkette'] >= 70 else 'Kette zerschlagen. Hilfe verbindet, Chaos kappt Leitungen.'))
            g.toast(_tkt, (190, 240, 255) if telefonkette['telefonkette'] >= 70 or telefonkette.get('ereignis') == 'anrufrunde' else (255, 190, 150))
        energieberatung = self._energieberatung_ebene(g, d) if not getattr(g, 'indoor', False) else self.energieberatung_effect(d)
        if not getattr(g, 'indoor', False) and (energieberatung.get('ereignis') or energieberatung['energieberatung'] >= 70 or energieberatung['energieberatung'] <= 20):
            _ebt = {'energieberatung_geschlossen': 'Energieberatung geschlossen: Tower nennt Dämmung Sabotage. Warnnetz zählt.',
                    'daemmtag': 'Dämmtag: Fenster dicht, Rohre warm, Rechnung kleiner.'}.get(energieberatung.get('ereignis'),
                    'Energieberatung %s (%d, Dämmung %d): %s' % (energieberatung['label'], energieberatung['energieberatung'], energieberatung['daemmung'],
                     'Fenster warm: Wärme ohne Tower-Rechnung.' if energieberatung['energieberatung'] >= 70 else 'Beratung geschlossen. Hilfe dämmt, Chaos reißt ab.'))
            g.toast(_ebt, (255, 235, 190) if energieberatung['energieberatung'] >= 70 or energieberatung.get('ereignis') == 'daemmtag' else (255, 190, 150))
        kinderbetreuung = self._kinderbetreuung_ebene(g, d) if not getattr(g, 'indoor', False) else self.kinderbetreuung_effect(d)
        if not getattr(g, 'indoor', False) and (kinderbetreuung.get('ereignis') or kinderbetreuung['kinderbetreuung'] >= 70 or kinderbetreuung['kinderbetreuung'] <= 20):
            _kbt = {'betreuung_geschlossen': 'Betreuung geschlossen: Tower nennt Fürsorge Umerziehung. Warnnetz zählt.',
                    'betreuungstag': 'Betreuungstag: Kinder sicher, Eltern atmen durch. Lachen im Hof.'}.get(kinderbetreuung.get('ereignis'),
                    'Kinderbetreuung %s (%d, Plätze %d): %s' % (kinderbetreuung['label'], kinderbetreuung['kinderbetreuung'], kinderbetreuung['betreuungsplaetze'],
                     'Kinderlachen: Eltern können arbeiten und pflegen.' if kinderbetreuung['kinderbetreuung'] >= 70 else 'Betreuung zu. Hilfe öffnet sie, Chaos leert sie.'))
            g.toast(_kbt, (255, 240, 200) if kinderbetreuung['kinderbetreuung'] >= 70 or kinderbetreuung.get('ereignis') == 'betreuungstag' else (255, 190, 150))
        schuldnerberatung = self._schuldnerberatung_ebene(g, d) if not getattr(g, 'indoor', False) else self.schuldnerberatung_effect(d)
        if not getattr(g, 'indoor', False) and (schuldnerberatung.get('ereignis') or schuldnerberatung['schuldnerberatung'] >= 70 or schuldnerberatung['schuldnerberatung'] <= 20):
            _sbt = {'schuldnerberatung_geschlossen': 'Schuldnerberatung geschlossen: Tower schützt seine Kredite. Warnnetz zählt.',
                    'befreiungstag': 'Befreiungstag: Forderungen gestrichen, Briefe verbrannt. Niemand kauft Wärme mit Angst.'}.get(schuldnerberatung.get('ereignis'),
                    'Schuldnerberatung %s (%d, Pläne %d): %s' % (schuldnerberatung['label'], schuldnerberatung['schuldnerberatung'], schuldnerberatung['schuldenplaene'],
                     'Forderungen gestrichen: Schulden sind keine Kette mehr.' if schuldnerberatung['schuldnerberatung'] >= 70 else 'Beratung zu. Hilfe befreit, Chaos treibt in Notkredite.'))
            g.toast(_sbt, (200, 255, 220) if schuldnerberatung['schuldnerberatung'] >= 70 or schuldnerberatung.get('ereignis') == 'befreiungstag' else (255, 190, 150))
        krisenraum = self._krisenraum_ebene(g, d) if not getattr(g, 'indoor', False) else self.krisenraum_effect(d)
        if not getattr(g, 'indoor', False) and (krisenraum.get('ereignis') or krisenraum['krisenraum'] >= 70 or krisenraum['krisenraum'] <= 20):
            _krt = {'krisenraum_geschlossen': 'Krisenraum geschlossen: Tower nennt Ruhe Schwäche. Warnnetz zählt.',
                    'krisennacht': 'Krisennacht: Decke, Wasser, jemand bleibt da. Keine Akte, keine Strafe.'}.get(krisenraum.get('ereignis'),
                    'Krisenraum %s (%d, Ruheplätze %d): %s' % (krisenraum['label'], krisenraum['krisenraum'], krisenraum['ruheplaetze'],
                     'Stilles Fenster: Hilfe ohne Diagnose und Akte.' if krisenraum['krisenraum'] >= 70 else 'Krisenraum zu. Hilfe öffnet ihn, Chaos macht ihn unsicher.'))
            g.toast(_krt, (210, 235, 255) if krisenraum['krisenraum'] >= 70 or krisenraum.get('ereignis') == 'krisennacht' else (255, 190, 150))
        offline_raum = self._offline_raum_ebene(g, d) if not getattr(g, 'indoor', False) else self.offline_raum_effect(d)
        if not getattr(g, 'indoor', False) and (offline_raum.get('ereignis') or offline_raum['offline_raum'] >= 70 or offline_raum['offline_raum'] <= 20):
            _oft = {'offline_raum_geschlossen': 'Offline-Raum geschlossen: Tower nennt Funkstille Verschwörung. Warnnetz zählt.',
                    'stillenacht': 'Stille Nacht: Kein Signal, nur Tee und Atem. Niemand hört mit.'}.get(offline_raum.get('ereignis'),
                    'Offline-Raum %s (%d, Funkstille %d): %s' % (offline_raum['label'], offline_raum['offline_raum'], offline_raum['funkstille'],
                     'Kein Signal: Schutz mit Preis, RAM langsamer.' if offline_raum['offline_raum'] >= 70 else 'Raum zu. Hilfe öffnet ihn, Chaos macht ihn unsicher.'))
            g.toast(_oft, (200, 220, 255) if offline_raum['offline_raum'] >= 70 or offline_raum.get('ereignis') == 'stillenacht' else (255, 190, 150))
        daten_nachlass = self._daten_nachlass_ebene(g, d) if not getattr(g, 'indoor', False) else self.daten_nachlass_effect(d)
        if not getattr(g, 'indoor', False) and (daten_nachlass.get('ereignis') or daten_nachlass['daten_nachlass'] >= 70 or daten_nachlass['daten_nachlass'] <= 20):
            _dnt = {'daten_nachlass_geraubt': 'Daten-Nachlass geraubt: Tower verkauft Identitäten Toter. Warnnetz zählt.',
                    'loeschtag': 'Löschtag: Accounts gelöscht, Namen zurück bei den Familien.'}.get(daten_nachlass.get('ereignis'),
                    'Daten-Nachlass %s (%d, Briefe %d): %s' % (daten_nachlass['label'], daten_nachlass['daten_nachlass'], daten_nachlass['nachlassbriefe'],
                     'Namen gehören uns: Tote sind keine Ware.' if daten_nachlass['daten_nachlass'] >= 70 else 'Nachlass geraubt. Hilfe holt Namen zurück.'))
            g.toast(_dnt, (230, 210, 255) if daten_nachlass['daten_nachlass'] >= 70 or daten_nachlass.get('ereignis') == 'loeschtag' else (255, 190, 150))
        prothesen_werkstatt = self._prothesen_werkstatt_ebene(g, d) if not getattr(g, 'indoor', False) else self.prothesen_werkstatt_effect(d)
        if not getattr(g, 'indoor', False) and (prothesen_werkstatt.get('ereignis') or prothesen_werkstatt['prothesen_werkstatt'] >= 70 or prothesen_werkstatt['prothesen_werkstatt'] <= 20):
            _pwt = {'prothesen_werkstatt_geschlossen': 'Prothesen-Werkstatt geschlossen: Tower rationiert Körper. Warnnetz zählt.',
                    'anpassungstag': 'Anpassungstag: Hände greifen, Beine tragen, Augen sehen. Menschen statt Nummern.'}.get(prothesen_werkstatt.get('ereignis'),
                    'Prothesen-Werkstatt %s (%d, Teile %d): %s' % (prothesen_werkstatt['label'], prothesen_werkstatt['prothesen_werkstatt'], prothesen_werkstatt['prothesenteile'],
                     'Hände funktionieren: Reparatur statt Wegwerfen.' if prothesen_werkstatt['prothesen_werkstatt'] >= 70 else 'Werkstatt zu. Hilfe repariert, Chaos zerstört Teile.'))
            g.toast(_pwt, (255, 220, 190) if prothesen_werkstatt['prothesen_werkstatt'] >= 70 or prothesen_werkstatt.get('ereignis') == 'anpassungstag' else (255, 190, 150))
        hebammen_netz = self._hebammen_netz_ebene(g, d) if not getattr(g, 'indoor', False) else self.hebammen_netz_effect(d)
        if not getattr(g, 'indoor', False) and (hebammen_netz.get('ereignis') or hebammen_netz['hebammen_netz'] >= 70 or hebammen_netz['hebammen_netz'] <= 20):
            g.toast({'hebammen_vertrieben': 'Hebammen vertrieben: Tower will Geburt nur unter Kameras. Warnnetz zählt.',
                     'geburtsnacht': 'Geburtsnacht: Warmes Fenster, ruhige Hände, ein neuer Name im Viertel.'}.get(hebammen_netz.get('ereignis'),
                    'Hebammen-Netz %s (%d, Koffer %d): %s' % (hebammen_netz['label'], hebammen_netz['hebammen_netz'], hebammen_netz['geburtskoffer'],
                     'Geburt ohne Zwang: Eltern entscheiden.' if hebammen_netz['hebammen_netz'] >= 70 else 'Netz vertrieben. Hilfe bringt Koffer zurück.')),
                    (255, 230, 200) if hebammen_netz['hebammen_netz'] >= 70 or hebammen_netz.get('ereignis') == 'geburtsnacht' else (255, 190, 150))
        harm_reduction = self._harm_reduction_ebene(g, d) if not getattr(g, 'indoor', False) else self.harm_reduction_effect(d)
        if not getattr(g, 'indoor', False) and (harm_reduction.get('ereignis') or harm_reduction['harm_reduction'] >= 70 or harm_reduction['harm_reduction'] <= 20):
            g.toast({'schutzraum_geraeumt': 'Schutzraum geräumt: Tower nennt Fürsorge Verbrechen. Warnnetz zählt.',
                     'schutznacht': 'Schutznacht: Wasser, Ruhe, niemand allein, keine Akte.'}.get(harm_reduction.get('ereignis'),
                    'Schutzraum %s (%d, Pakete %d): %s' % (harm_reduction['label'], harm_reduction['harm_reduction'], harm_reduction['schutzpakete'],
                     'Diskret und sicher: Trace runter, Gerücht langsamer.' if harm_reduction['harm_reduction'] >= 70 else 'Raum geräumt. Hilfe öffnet ihn wieder.')),
                    (190, 255, 220) if harm_reduction['harm_reduction'] >= 70 or harm_reduction.get('ereignis') == 'schutznacht' else (255, 190, 150))
        entlassungs_netz = self._entlassungs_netz_ebene(g, d) if not getattr(g, 'indoor', False) else self.entlassungs_netz_effect(d)
        if not getattr(g, 'indoor', False) and (entlassungs_netz.get('ereignis') or entlassungs_netz['entlassungs_netz'] >= 70 or entlassungs_netz['entlassungs_netz'] <= 20):
            g.toast({'heimkehr_verboten': 'Heimkehr verboten: Tower will Akte statt Menschen. Warnnetz zählt.',
                     'heimkehrtag': 'Heimkehrtag: Bett, Briefe, offene Tür. Vergangenheit ist keine Akte.'}.get(entlassungs_netz.get('ereignis'),
                    'Entlassungs-Netz %s (%d, Pakete %d): %s' % (entlassungs_netz['label'], entlassungs_netz['entlassungs_netz'], entlassungs_netz['besuchspakete'],
                     'Tuer steht offen: Niemand bleibt Nummer.' if entlassungs_netz['entlassungs_netz'] >= 70 else 'Netz geschlossen. Hilfe öffnet Türen.')),
                    (210, 235, 255) if entlassungs_netz['entlassungs_netz'] >= 70 or entlassungs_netz.get('ereignis') == 'heimkehrtag' else (255, 190, 150))
        if fest['art'] and not getattr(g, 'indoor', False):
            g.toast('%s: %s' % (fest['title'], fest['desc']),
                    (255, 225, 170) if fest['art'] == 'fest' else (200, 205, 230))
        if zuflucht['vorrat'] and not getattr(g, 'indoor', False):
            g.toast('Zuflucht %s: %d Vorrat versteckt. Nur in Not verbraucht, Tower sucht ihn.' % (zuflucht['label'], zuflucht['vorrat']), (190, 235, 255))
        warn = self.warnnetz_effect(d)
        tower = self.tower_effect()
        if not getattr(g, 'indoor', False) and projekt['art'] and projekt['fortschritt'] >= 50:
            g.toast('Stadtprojekt %s zu %d%% fertig: %s' % (projekt['title'], projekt['fortschritt'],
                    projekt['desc']), (190, 235, 255))
        if not getattr(g, 'indoor', False) and tower['tower_blick'] >= 75:
            g.toast('Tower-Blick %s (%d): N.I.K.O.L.A.U.S. sucht euch. Streifen und Trace spüren es, '
                    'stille Momente und Freunde verstecken euch.' % (tower['label'], tower['tower_blick']),
                    (255, 160, 140))
        ev = getattr(g, 'events', None)
        if ev is not None:
            if warn['stark']:
                ev.sensor_blind_t = max(float(getattr(ev, 'sensor_blind_t', 0)), warn['sensor_blind'])
                if not getattr(g, 'indoor', False):
                    g.toast('Warnnetz stark: %d Gesichter warnen euch. Sensoren sind erst blind, '
                            'der Tower sieht nur die Hälfte.' % warn['freunde'], (170, 255, 210))
            elif warn['verrat'] and int(dm.get('verrat_ebene', 0)) != int(g.floor):
                dm['verrat_ebene'] = int(g.floor)
                self.mem['tower_blick'] = max(0, min(100, int(self.mem.get('tower_blick', 30)) + 5))
                save_memory(self.mem)
                ev.trace = min(100.0, float(getattr(ev, 'trace', 0)) + 15.0)
                if not getattr(g, 'indoor', False):
                    g.toast('Verrat: Verängstigte Gesichter haben dem Tower euren Weg verraten. '
                            'Trace steigt. Hilfe statt Chaos dreht das.', (255, 165, 145))
            # Preise: Ruf wirkt stark, Geruecht schwaecher aber frueher - klein und fair

        zeitbank = self._zeitbank_ebene(g, d) if not getattr(g, 'indoor', False) else self.zeitbank_effect(d)
        if not getattr(g, 'indoor', False) and (zeitbank.get('ereignis') or zeitbank['zeitbank'] >= 70 or zeitbank['zeitbank'] <= 20):
            g.toast({'zeitbank_geschlossen': 'Zeitbank geschlossen: Tower nennt Hilfe Schwarzarbeit. Warnnetz zählt.',
                     'zeittag': 'Zeittag: Viele Hände, keine Rechnung. Zeit kommt zurück.'}.get(zeitbank.get('ereignis'),
                    'Zeitbank %s (%d, Guthaben %d): %s' % (zeitbank['label'], zeitbank['zeitbank'], zeitbank['zeitguthaben'],
                     'Stunden kreisen, Gerücht wandert schneller.' if zeitbank['zeitbank'] >= 70 else 'Zeitbank zu. Hilfe bringt Stunden zurück.')),
                    (255, 240, 190) if zeitbank['zeitbank'] >= 70 or zeitbank.get('ereignis') == 'zeittag' else (255, 190, 150))
        begleit_netz = self._begleit_netz_ebene(g, d) if not getattr(g, 'indoor', False) else self.begleit_netz_effect(d)
        if not getattr(g, 'indoor', False) and (begleit_netz.get('ereignis') or begleit_netz['begleit_netz'] >= 70 or begleit_netz['begleit_netz'] <= 20):
            g.toast({'begleitung_gejagt': 'Begleitung gejagt: Tower will einsame Wege. Warnnetz zählt.',
                     'begleitnacht': 'Begleitnacht: Paare auf allen Wegen, niemand allein.'}.get(begleit_netz.get('ereignis'),
                    'Begleit-Netz %s (%d, Paare %d): %s' % (begleit_netz['label'], begleit_netz['begleit_netz'], begleit_netz['begleitpaare'],
                     'Niemand allein, Streifen langsamer.' if begleit_netz['begleit_netz'] >= 70 else 'Netz gejagt. Hilfe bringt Paare zurück.')),
                    (190, 240, 255) if begleit_netz['begleit_netz'] >= 70 or begleit_netz.get('ereignis') == 'begleitnacht' else (255, 190, 150))
        schattenraeume = self._schattenraeume_ebene(g, d) if not getattr(g, 'indoor', False) else self.schattenraeume_effect(d)
        if not getattr(g, 'indoor', False) and (schattenraeume.get('ereignis') or schattenraeume['schattenraeume'] >= 70 or schattenraeume['schattenraeume'] <= 20):
            g.toast({'schatten_geschlossen': 'Schattenräume geschlossen: Tower verkauft Kühle. Warnnetz zählt.',
                     'schattennacht': 'Schattennacht: Kühle Räume, Wasser, Ruhe. Hitze verliert.'}.get(schattenraeume.get('ereignis'),
                    'Schattenräume %s (%d, Plätze %d): %s' % (schattenraeume['label'], schattenraeume['schattenraeume'], schattenraeume['schattenplaetze'],
                     'Kühle offen, Hitze zehrt weniger.' if schattenraeume['schattenraeume'] >= 70 else 'Zu. Hilfe öffnet Schatten wieder.')),
                    (170, 235, 255) if schattenraeume['schattenraeume'] >= 70 or schattenraeume.get('ereignis') == 'schattennacht' else (255, 190, 150))
        stille_alarme = self._stille_alarme_ebene(g, d) if not getattr(g, 'indoor', False) else self.stille_alarme_effect(d)
        if not getattr(g, 'indoor', False) and (stille_alarme.get('ereignis') or stille_alarme['stille_alarme'] >= 70 or stille_alarme['stille_alarme'] <= 20):
            g.toast({'signale_abgerissen': 'Stille Alarme abgerissen: Tower will nur Sirenen. Warnnetz zählt.',
                     'lichtnacht': 'Lichtnacht: Lampen warnen alle, auch ohne Ton.'}.get(stille_alarme.get('ereignis'),
                    'Stille Alarme %s (%d, Signale %d): %s' % (stille_alarme['label'], stille_alarme['stille_alarme'], stille_alarme['lichtsignale'],
                     'Licht warnt, Trace sinkt.' if stille_alarme['stille_alarme'] >= 70 else 'Nur Sirenen. Hilfe hängt Signale zurück.')),
                    (255, 245, 180) if stille_alarme['stille_alarme'] >= 70 or stille_alarme.get('ereignis') == 'lichtnacht' else (255, 190, 150))
        hygiene_depot = self._hygiene_depot_ebene(g, d) if not getattr(g, 'indoor', False) else self.hygiene_depot_effect(d)
        if not getattr(g, 'indoor', False) and (hygiene_depot.get('ereignis') or hygiene_depot['hygiene_depot'] >= 70 or hygiene_depot['hygiene_depot'] <= 20):
            g.toast({'depot_beschlagnahmt': 'Hygiene-Depot beschlagnahmt: Tower rationiert Würde. Warnnetz zählt.',
                     'wuerdenacht': 'Würdenacht: Pakete ohne Scham, ohne Fragen.'}.get(hygiene_depot.get('ereignis'),
                    'Hygiene-Depot %s (%d, Pakete %d): %s' % (hygiene_depot['label'], hygiene_depot['hygiene_depot'], hygiene_depot['wuerdepakete'],
                     'Würde ohne Scham, stiller Moment stärker.' if hygiene_depot['hygiene_depot'] >= 70 else 'Beschlagnahmt. Hilfe füllt Pakete zurück.')),
                    (255, 220, 240) if hygiene_depot['hygiene_depot'] >= 70 or hygiene_depot.get('ereignis') == 'wuerdenacht' else (255, 190, 150))
        nachtapotheke = self._nachtapotheke_ebene(g, d) if not getattr(g, 'indoor', False) else self.nachtapotheke_effect(d)
        if not getattr(g, 'indoor', False) and (nachtapotheke.get('ereignis') or nachtapotheke['nachtapotheke'] >= 70 or nachtapotheke['nachtapotheke'] <= 20):
            g.toast({'apotheke_gepluendert': 'Nachtapotheke geplündert: Tower rationiert Schmerz. Warnnetz zählt.',
                     'apothekennacht': 'Apothekennacht: Licht, Verband, Tee. Keine Akte.'}.get(nachtapotheke.get('ereignis'),
                    'Nachtapotheke %s (%d, Beutel %d): %s' % (nachtapotheke['label'], nachtapotheke['nachtapotheke'], nachtapotheke['notfallbeutel'],
                     'Licht brennt, stiller Moment heilt besser.' if nachtapotheke['nachtapotheke'] >= 70 else 'Geplündert. Hilfe bringt Beutel zurück.')),
                    (220, 255, 210) if nachtapotheke['nachtapotheke'] >= 70 or nachtapotheke.get('ereignis') == 'apothekennacht' else (255, 190, 150))
            ev.shop_factor = max(0.78, min(1.25, ev.shop_factor * (1.0 - 0.04 * ruf - 0.012 * rumor) * soft_mult([self.district_state(d)['price_mult'], echo['price_mult'], route['price_mult'], netz['price_mult'], prop['price_mult'], projekt['price_mult'], fest['price_mult'], werk['price_mult'], klinik['price_mult'], radio['price_mult'], stuben['price_mult'], garten['price_mult'], archiv['price_mult'], wasser['price_mult'], schulweg['price_mult'], bibliothek['price_mult'], nachtbus['price_mult'], tauschregal['price_mult'], chor['price_mult'], botennetz['price_mult'], kueche['price_mult'], kleiderkammer['price_mult'], fotolabor['price_mult'], brandwache['price_mult'], tierstation['price_mult'], schlafsaal['price_mult'], lastenrad['price_mult'], kuehlkette['price_mult'], speicher['price_mult'], daecher['price_mult'], rechtsberatung['price_mult'], flurpaten['price_mult'], dolmetschen['price_mult'], pflegekreis['price_mult'], waschkueche['price_mult'], mobilitaet['price_mult'], jugendraum['price_mult'], trauerkreis['price_mult'], telefonkette['price_mult'], energieberatung['price_mult'], kinderbetreuung['price_mult'], schuldnerberatung['price_mult'], krisenraum['price_mult'], offline_raum['price_mult'], daten_nachlass['price_mult'], prothesen_werkstatt['price_mult'], hebammen_netz['price_mult'], harm_reduction['price_mult'], entlassungs_netz['price_mult'], zeitbank['price_mult'], begleit_netz['price_mult'], nachtapotheke['price_mult'], schattenraeume['price_mult'], stille_alarme['price_mult'], hygiene_depot['price_mult']], 1.28)))
            for eff, good in ((projekt, True), (fest, fest['art'] == 'fest'), (werk, werk['werkstatt'] >= 70), (tower, tower['tower_blick'] <= 20), (klinik, klinik['klinik'] >= 70), (radio, radio['effektiv'] >= 70), (stuben, stuben['waermestuben'] >= 70), (garten, garten['garten'] >= 70), (archiv, archiv['archiv'] >= 70), (wasser, wasser['wasser'] >= 70), (schulweg, schulweg['schulweg'] >= 70), (bibliothek, bibliothek['bibliothek'] >= 70), (nachtbus, nachtbus['nachtbus'] >= 70), (tauschregal, tauschregal['tauschregal'] >= 70), (chor, chor['chor'] >= 70), (botennetz, botennetz['botennetz'] >= 70), (kueche, kueche['kueche'] >= 70), (kleiderkammer, kleiderkammer['kleiderkammer'] >= 70), (fotolabor, fotolabor['fotolabor'] >= 70), (brandwache, brandwache['brandwache'] >= 70), (tierstation, tierstation['tierstation'] >= 70), (schlafsaal, schlafsaal['schlafsaal'] >= 70), (lastenrad, lastenrad['lastenrad'] >= 70), (kuehlkette, kuehlkette['kuehlkette'] >= 70), (speicher, speicher['speicher'] >= 70), (daecher, daecher['daecher'] >= 70), (rechtsberatung, rechtsberatung['rechtsberatung'] >= 70), (flurpaten, flurpaten['flurpaten'] >= 70), (dolmetschen, dolmetschen['dolmetschen'] >= 70), (pflegekreis, pflegekreis['pflegekreis'] >= 70), (waschkueche, waschkueche['waschkueche'] >= 70), (mobilitaet, mobilitaet['mobilitaet'] >= 70), (jugendraum, jugendraum['jugendraum'] >= 70), (trauerkreis, trauerkreis['trauerkreis'] >= 70), (telefonkette, telefonkette['telefonkette'] >= 70), (energieberatung, energieberatung['energieberatung'] >= 70), (kinderbetreuung, kinderbetreuung['kinderbetreuung'] >= 70), (schuldnerberatung, schuldnerberatung['schuldnerberatung'] >= 70), (krisenraum, krisenraum['krisenraum'] >= 70), (offline_raum, offline_raum['offline_raum'] >= 70), (daten_nachlass, daten_nachlass['daten_nachlass'] >= 70), (prothesen_werkstatt, prothesen_werkstatt['prothesen_werkstatt'] >= 70), (hebammen_netz, hebammen_netz['hebammen_netz'] >= 70), (harm_reduction, harm_reduction['harm_reduction'] >= 70), (entlassungs_netz, entlassungs_netz['entlassungs_netz'] >= 70), (zeitbank, zeitbank['zeitbank'] >= 70), (begleit_netz, begleit_netz['begleit_netz'] >= 70), (nachtapotheke, nachtapotheke['nachtapotheke'] >= 70), (schattenraeume, schattenraeume['schattenraeume'] >= 70), (stille_alarme, stille_alarme['stille_alarme'] >= 70), (hygiene_depot, hygiene_depot['hygiene_depot'] >= 70)):
                if eff['patrol_t'] is not None:
                    ev.ambient_patrol_t = (max(ev.ambient_patrol_t, eff['patrol_t']) if good
                                           else min(ev.ambient_patrol_t, eff['patrol_t']))
            for eff, good in ((netz, netz['netz'] >= 70), (prop, prop['propaganda'] <= 20)):
                if eff['patrol_t'] is not None:
                    ev.ambient_patrol_t = (max(ev.ambient_patrol_t, eff['patrol_t']) if good
                                           else min(ev.ambient_patrol_t, eff['patrol_t']))
            if route['patrol_t'] is not None:
                ev.ambient_patrol_t = (max(ev.ambient_patrol_t, route['patrol_t']) if route['art'] == 'offen'
                                       else min(ev.ambient_patrol_t, route['patrol_t']))
            if schuld <= -3:
                ev.shop_factor = min(1.3, ev.shop_factor * 1.05)
                ev.ambient_patrol_t = min(ev.ambient_patrol_t, 30.0)
                g.toast('Stadt-Schuld: %s hat noch was gut bei euch. Preise und Streifen spüren das - Taten zahlen zurück.' % name, (255, 175, 150))
            if echo['patrol_t'] is not None:
                ev.ambient_patrol_t = (max(ev.ambient_patrol_t, echo['patrol_t']) if echo['staerke'] > 0
                                       else min(ev.ambient_patrol_t, echo['patrol_t']))
            if ruf <= -3 or rumor <= -3.5:
                ev.ambient_patrol_t = min(ev.ambient_patrol_t, 18.0 if ruf <= -3 else 26.0)
            elif ruf >= 3 or rumor >= 3.5:
                ev.ambient_patrol_t = max(ev.ambient_patrol_t, 70.0 if ruf >= 3 else 58.0)
            si = self.district_state(d)['sicherheit']
            if si <= 30:
                ev.ambient_patrol_t = min(ev.ambient_patrol_t, 22.0)
            elif si >= 70:
                ev.ambient_patrol_t = max(ev.ambient_patrol_t, 62.0)
        poster_texts = []
        if offline_raum['offline_raum'] >= 80 and offline_raum['funkstille'] >= 3:
            poster_texts = ['KEIN SIGNAL NUR TEE', 'NIEMAND HOERT MIT', 'STILLE IST SCHUTZ']
        elif daten_nachlass['daten_nachlass'] >= 80 and daten_nachlass['nachlassbriefe'] >= 3:
            poster_texts = ['NAMEN GEHOEREN UNS', 'TOTE SIND KEINE WARE', 'IDENTITAET ZURUECK']
        elif hebammen_netz['hebammen_netz'] >= 80 and hebammen_netz['geburtskoffer'] >= 3:
            poster_texts = ['WARMES FENSTER', 'GEBURT OHNE ZWANG', 'ELTERN ENTSCHEIDEN']
        elif harm_reduction['harm_reduction'] >= 80 and harm_reduction['schutzpakete'] >= 3:
            poster_texts = ['SCHUTZRAUM OFFEN', 'KEINE AKTE KEINE STRAFE', 'NIEMAND ALLEIN']
        elif entlassungs_netz['entlassungs_netz'] >= 80 and entlassungs_netz['besuchspakete'] >= 3:
            poster_texts = ['TUER STEHT OFFEN', 'HEIMKEHR IST RECHT', 'KEINE AKTE FUER IMMER']
        elif zeitbank['zeitbank'] >= 80 and zeitbank['zeitguthaben'] >= 3:
            poster_texts = ['ZEIT STATT CREDITS', 'HILFE KOMMT ZURUECK', 'STUNDEN KREISEN']
        elif begleit_netz['begleit_netz'] >= 80 and begleit_netz['begleitpaare'] >= 3:
            poster_texts = ['NIEMAND ALLEIN', 'PAARE STATT STREIFEN', 'WEGE BLEIBEN UNSER']
        elif schattenraeume['schattenraeume'] >= 80 and schattenraeume['schattenplaetze'] >= 3:
            poster_texts = ['SCHATTEN FUER ALLE', 'HITZE IST GEWALT', 'KUEHLE RAEUME OFFEN']
        elif stille_alarme['stille_alarme'] >= 80 and stille_alarme['lichtsignale'] >= 3:
            poster_texts = ['LICHT WARNT ALLE', 'WARNUNG IST RECHT', 'KEINE SIRENEN NOETIG']
        elif hygiene_depot['hygiene_depot'] >= 80 and hygiene_depot['wuerdepakete'] >= 3:
            poster_texts = ['WUERDE OHNE SCHAM', 'HYGIENE IST RECHT', 'KEINE FRAGEN']
        elif nachtapotheke['nachtapotheke'] >= 80 and nachtapotheke['notfallbeutel'] >= 3:
            poster_texts = ['NACHTAPOTHEKE OFFEN', 'SCHMERZ IST KEINE WARE', 'KEINE AKTE']
        elif prothesen_werkstatt['prothesen_werkstatt'] >= 80 and prothesen_werkstatt['prothesenteile'] >= 3:
            poster_texts = ['HAENDE FUNKTIONIEREN', 'REPARATUR STATT WEGWERFEN', 'MENSCHEN STATT NUMMERN']
        elif kinderbetreuung['kinderbetreuung'] >= 80 and kinderbetreuung['betreuungsplaetze'] >= 3:
            poster_texts = ['BETREUUNG OFFEN', 'ELTERN ATMEN DURCH', 'LACHEN IM HOF']
        elif schuldnerberatung['schuldnerberatung'] >= 80 and schuldnerberatung['schuldenplaene'] >= 3:
            poster_texts = ['FORDERUNGEN GESTRICHEN', 'SCHULDEN SIND KEINE KETTE', 'WAERME OHNE ANGST']
        elif krisenraum['krisenraum'] >= 80 and krisenraum['ruheplaetze'] >= 3:
            poster_texts = ['KRISENRAUM OFFEN', 'KEINE AKTE KEINE STRAFE', 'JEMAND BLEIBT DA']
        elif trauerkreis['trauerkreis'] >= 80 and trauerkreis['kerzen'] >= 3:
            poster_texts = ['KERZEN BRENNEN', 'NAMEN BLEIBEN', 'NIEMAND VERGESSEN']
        elif telefonkette['telefonkette'] >= 80 and telefonkette['anrufe'] >= 3:
            poster_texts = ['KETTE KLINGELT', 'ALLE ANTWORTEN', 'NIEMAND ALLEIN']
        elif energieberatung['energieberatung'] >= 80 and energieberatung['daemmung'] >= 3:
            poster_texts = ['FENSTER WARM', 'DAEMMUNG STATT RECHNUNG', 'WAERME BLEIBT']
        elif waschkueche['waschkueche'] >= 80 and waschkueche['seife'] >= 3:
            poster_texts = ['WASCHTAG FUER ALLE', 'SAUBERKEIT IST WUERDE', 'MASCHINEN LAUFEN']
        elif mobilitaet['mobilitaet'] >= 80 and mobilitaet['teile'] >= 3:
            poster_texts = ['RAMPEN OFFEN', 'NIEMAND BLEIBT DRAUSSEN', 'RAEDER ROLLEN']
        elif jugendraum['jugendraum'] >= 80 and jugendraum['spiele'] >= 3:
            poster_texts = ['JUGENDRAUM OFFEN', 'KEIN KIND WIRD REKRUT', 'LACHEN BLEIBT']
        elif flurpaten['flurpaten'] >= 80 and flurpaten['schluessel'] >= 3:
            poster_texts = ['HOEFE OFFEN', 'SCHLUESSEL BEI NACHBARN', 'VERTRAUEN STATT KAMERAS']
        elif dolmetschen['dolmetschen'] >= 80 and dolmetschen['sprachen'] >= 3:
            poster_texts = ['SPRECHSTUNDE OFFEN', 'ALLE SPRACHEN WILLKOMMEN', 'VERSTEHEN IST MACHT']
        elif pflegekreis['pflegekreis'] >= 80 and pflegekreis['besuche'] >= 3:
            poster_texts = ['TUEREN OFFEN', 'NIEMAND BLEIBT ALLEIN', 'BESUCHE FUER ALLE']
        elif speicher['speicher'] >= 80 and speicher['ladungen'] >= 3:
            poster_texts = ['FENSTER BLEIBEN HELL', 'NOTSTROM FUER ALLE', 'LICHT IST WIDERSTAND']
        elif daecher['daecher'] >= 80 and daecher['material'] >= 3:
            poster_texts = ['DAECHER DICHT', 'WOHNEN BLEIBT', 'NIEMAND IM REGEN']
        elif rechtsberatung['rechtsberatung'] >= 80 and rechtsberatung['faelle'] >= 3:
            poster_texts = ['RAEUMUNG GESTOPPT', 'RECHT STATT RACHE', 'URTEIL IM FENSTER']
        elif schlafsaal['schlafsaal'] >= 80 and schlafsaal['betten'] >= 3:
            poster_texts = ['BETTEN FREI', 'SCHLAF IST WIDERSTAND', 'NIEMAND DRAUSSEN']
        elif lastenrad['lastenrad'] >= 80 and lastenrad['raeder'] >= 3:
            poster_texts = ['RAEDER ROLLEN', 'LASTEN FUER ALLE', 'HILFE OHNE MOTOR']
        elif kuehlkette['kuehlkette'] >= 80 and kuehlkette['medizin'] >= 3:
            poster_texts = ['MEDIZIN BLEIBT KALT', 'KUEHLBOXEN OFFEN', 'NIEMAND ALLEIN KRANK']
        elif fotolabor['fotolabor'] >= 80 and fotolabor['beweise'] >= 3:
            poster_texts = ['BEWEISE BLEIBEN', 'BILDER LUEGEN NICHT', 'WAHRHEIT HAT GESICHTER']
        elif brandwache['brandwache'] >= 80 and brandwache['loeschmittel'] >= 3:
            poster_texts = ['EIMERKETTE BEREIT', 'FEUER HAT GEGNER', 'WIR LOESCHEN SELBST']
        elif tierstation['tierstation'] >= 80 and tierstation['tiere'] >= 3:
            poster_texts = ['TIERE BLEIBEN', 'NAEPFE VOLL', 'HOFFNUNG HAT PFOTEN']
        elif kueche['kueche'] >= 80 and kueche['mahlzeiten'] >= 3:
            poster_texts = ['SUPPE FÜR ALLE', 'NIEMAND ISST ALLEIN', 'KÜCHE OFFEN']
        elif kleiderkammer['kleiderkammer'] >= 80 and kleiderkammer['maentel'] >= 3:
            poster_texts = ['MÄNTEL FÜR ALLE', 'NIEMAND FRIERT ALLEIN', 'KAMMER OFFEN']
        elif botennetz['botennetz'] >= 80:
            poster_texts = ['BOTEN FAHREN', 'PAKETE KOMMEN DURCH', 'HINTERGASSEN LEBEN']
        elif chor['chor'] >= 80 and chor['lieder'] >= 3:
            poster_texts = ['CHOR SINGT', 'LIEDER BLEIBEN', 'WIR HOEREN UNS']
        elif nachtbus['nachtbus'] >= 80:
            poster_texts = ['BUSSE FAHREN', 'MOBILITAET IST FREIHEIT', 'HALTESTELLE OFFEN']
        elif tauschregal['tauschregal'] >= 80:
            poster_texts = ['TEILEN STATT KAUFEN', 'REGALE VOLL', 'WERKZEUG FUER ALLE']
        elif bibliothek['bibliothek'] >= 80 and bibliothek['buecher'] >= 3:
            poster_texts = ['BÜCHER FÜR ALLE', 'LESEKREIS OFFEN', 'WISSEN BLEIBT']
        elif schulweg['schulweg'] >= 80:
            poster_texts = ['SCHULWEG SICHER', 'KINDER LACHEN', 'ZUKUNFT GEHT HIER']
        elif wasser['wasser'] >= 80:
            poster_texts = ['BRUNNEN LAUFEN', 'WASSER FÜR ALLE', 'KEIN DURST']
        elif archiv['archiv'] >= 80 and archiv['namen'] >= 3:
            poster_texts = ['NAMEN BLEIBEN', 'WIR ERINNERN UNS', 'KEINE AKTE LUEGT']
        elif garten['ernte_bereit'] or garten['garten'] >= 80:
            poster_texts = ['ERNTE FÜR ALLE', 'SAATGUT IST ZUKUNFT', 'GRÜNE DÄCHER']
        elif echo['art'] and abs(echo['staerke']) >= 3:
            poster_texts = [echo['title'].upper(), 'WIR ERINNERN UNS',
                            'DANKE, BRÜDER' if echo['staerke'] > 0 else 'NICHT VERGESSEN']
        elif abs(rumor) >= 2.5 and abs(ruf) < 2:
            poster_texts = (['MAN ERZÄHLT SICH WAS', 'DIE BRÜDER KOMMEN', 'TEE BEREITHALTEN']
                            if rumor > 0 else
                            ['MAN ERZÄHLT SICH WAS', 'TÜREN ZU', 'NICHT ALLEIN RAUS'])
        elif ruf >= 2:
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
                g.add_pickup('medkit', pos[0][0], pos[0][1], sure=True)
                g.drop_credits(pos[0][0] + 36, pos[0][1], 45)
                if ev is not None:
                    ev.signs.append((pos[0][0], pos[0][1], 'HINTERTÜR', (150, 255, 190)))
        elif rumor >= 3.0:
            # Nur Geruecht, noch kein verdienter Ruf: kleine Geste, keine Hintertuer.
            pos = self._spots((C.T_SIDEWALK, C.T_SNOW), 1, 180, 520)
            if pos:
                g.drop_credits(pos[0][0], pos[0][1], 30)
                if ev is not None:
                    ev.signs.append((pos[0][0], pos[0][1], 'MAN KENNT EUCH', (170, 255, 210)))
        if schuld >= 3:
            # Die Stadt zahlt sichtbar zurueck und die Schuld sinkt echt.
            dm['stadt_schuld'] = schuld - 2
            save_memory(self.mem)
            pos = self._spots((C.T_SIDEWALK, C.T_SNOW), 1, 180, 520)
            if pos:
                g.add_pickup('medkit', pos[0][0], pos[0][1], sure=True)
                g.drop_credits(pos[0][0] + 36, pos[0][1], 60)
                if ev is not None:
                    ev.signs.append((pos[0][0], pos[0][1], 'STADT ZAHLT ZURÜCK', (170, 255, 210)))
            g.toast('Stadt-Schuld: %s zahlt was zurück. Medkit und Credits warten.' % name, (170, 255, 210))
        self._place_news_displays(main_col, counter_col)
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
        for pl in g.players:
            v = getattr(pl, 'waerme', None)
            pl.waerme = 82.0 if v is None else max(35.0, min(100.0, v + 22.0 + soft_sum([echo['rast_waerme'], route['rast_waerme'], netz['rast_waerme'], projekt['rast_waerme'], zuflucht['rast_waerme'], stuben['rast_waerme'], garten['rast_waerme'], archiv['rast_waerme'], wasser['rast_waerme'], schulweg['rast_waerme'], bibliothek['rast_waerme'], nachtbus['rast_waerme'], tauschregal['rast_waerme'], chor['rast_waerme'], botennetz['rast_waerme'], kueche['rast_waerme'], kleiderkammer['rast_waerme'], fotolabor['rast_waerme'], brandwache['rast_waerme'], tierstation['rast_waerme'], schlafsaal['rast_waerme'], lastenrad['rast_waerme'], kuehlkette['rast_waerme'], speicher['rast_waerme'], daecher['rast_waerme'], rechtsberatung['rast_waerme'], flurpaten['rast_waerme'], dolmetschen['rast_waerme'], pflegekreis['rast_waerme'], waschkueche['rast_waerme'], mobilitaet['rast_waerme'], jugendraum['rast_waerme'], trauerkreis['rast_waerme'], telefonkette['rast_waerme'], energieberatung['rast_waerme'], kinderbetreuung['rast_waerme'], schuldnerberatung['rast_waerme'], krisenraum['rast_waerme'], offline_raum['rast_waerme'], daten_nachlass['rast_waerme'], prothesen_werkstatt['rast_waerme'], hebammen_netz['rast_waerme'], harm_reduction['rast_waerme'], entlassungs_netz['rast_waerme'], zeitbank['rast_waerme'], begleit_netz['rast_waerme'], nachtapotheke['rast_waerme'], schattenraeume['rast_waerme'], stille_alarme['rast_waerme'], hygiene_depot['rast_waerme']], 34.0) + (8.0 if self.district_state(d)['hoffnung'] >= 65 else -6.0 if self.district_state(d)['hoffnung'] <= 30 else 0.0)))  # Rast waermt, Hoffnung/Echo/Route/Netz/Projekt/Stuben hilft
            if klinik['rast_heal'] and float(getattr(pl, 'hp', 100)) < float(getattr(pl, 'maxhp', 100)):
                pl.hp = min(float(pl.maxhp), float(pl.hp) + float(pl.maxhp) * klinik['rast_heal'] * (1.25 if wasser['wasser'] >= 70 else 0.75 if wasser['wasser'] <= 20 else 1.0))  # Hygiene traegt Heilung
            if season == 'summer':
                pl.waerme = max(pl.waerme, 75.0)
            pl.waerme_mult, pl.waerme_cdr = waerme_mult(pl.waerme)
        self._zuflucht_rast(g, d)


    # ------------------------------------------------------------------ News-Displays
    def _place_news_displays(self, main_col, counter_col):
        """3 ruhige News-Displays je Ebene in der Welt (kein HUD-Ticker, keine Hitbox).
        Ebene 10 (im Tower): Wandmontage an Innenboden-Kacheln statt Gehweg."""
        g = self.g
        spots = []
        # Handdesign: Displays an Landmarke, Ruhezone, Entdeckung (Blickziele),
        # nur auf gueltigem Boden; sonst Fallback wie bisher.
        hd = (getattr(g, 'level', None) or {}).get('handdesign') or {}
        for key in ('landmark', 'quiet', 'discovery'):
            pt = hd.get(key)
            if not pt:
                continue
            tx, ty = int(pt[0]), int(pt[1])
            for rad in range(0, 7):
                found = None
                for yy in range(ty - rad, ty + rad + 1):
                    for xx in range(tx - rad, tx + rad + 1):
                        if 0 <= xx < g.world.w and 0 <= yy < g.world.h \
                                and g.world.tile(xx, yy) in C.FLOOR_TILES and not g.world.blocked(xx, yy):
                            found = (xx * T + T / 2, yy * T + T / 2)
                            break
                    if found:
                        break
                if found:
                    if all(math.hypot(found[0]-q[0], found[1]-q[1]) > 240 for q in spots):
                        spots.append(found)
                    break
        if getattr(g, 'indoor', False):
            w = g.world
            cands = []
            for ty in range(w.h):
                for tx in range(w.w):
                    if w.tile(tx, ty) in C.FLOOR_TILES and not w.blocked(tx, ty):
                        cands.append((tx * T + T / 2, ty * T + T / 2))
            rng = random.Random(g.seed + g.floor * 977)
            rng.shuffle(cands)
            for pos in cands:
                if all(math.hypot(pos[0]-q[0], pos[1]-q[1]) > 420 for q in spots):
                    spots.append(pos)
                if len(spots) >= 3:
                    break
        else:
            if len(spots) < 3:
                spots += [q for q in self._spots((C.T_SIDEWALK, C.T_SNOW, C.T_STREET), 3, 240, 1500)
                          if all(math.hypot(q[0]-r[0], q[1]-r[1]) > 240 for r in spots)][:3-len(spots)]
        for i, pos in enumerate(spots[:3]):
            self.news_displays.append({'x': pos[0], 'y': pos[1],
                                       'col': main_col if i % 2 == 0 else counter_col,
                                       'off': i * 3.1, 'indoor': bool(getattr(g, 'indoor', False))})

    def news_lines(self):
        """Live-Zeilen aus echtem Spielstand: Fahndung, Festung, Ruf, Preise, Wetter, Jahreszeit."""
        g = self.g
        ev = getattr(g, 'events', None)
        d = int(getattr(g, 'district', 0)) % 5
        name = DISTRICT_NAMES[d]
        season = {'winter': 'Winter', 'spring': 'Frühling', 'summer': 'Sommer',
                  'autumn': 'Herbst'}.get(getattr(g, 'season', 'winter'), 'Winter')
        ident = FLOOR_IDENTITY.get(int(getattr(g, 'floor', 1)), ('', '', ''))
        lines = ['Ebene %d %s: %s.' % (getattr(g, 'floor', 1), ident[0], ident[2]), '%s im %s: %s' % (name, season, self.season_event[0] if self.season_event else 'Die Stadt atmet.')]
        _ap = getattr(g, 'last_approach', '')
        if _ap:
            lines.append('Letzter Auftrag: %s geloest. %s' % (_ap, {'leise':'Niemand hat was gehoert.','hack':'Spuren verwischt, Tower sucht ins Leere.','sozial':'Dankbarkeit geht von Tuer zu Tuer.','laut':'Alle haben es gehoert. Alle.','gewalt':'Truemmer bleiben sichtbar.','deal':'Der Boss lebt und haelt den Deal. Gang zieht ab.','vertrieben':'Der Boss lebt noch. Angst und Rache wachsen.'}.get(_ap, '')))
        stars = int(getattr(ev, 'stars', 0)) if ev is not None else 0
        if stars >= 4:
            lines.append('Fahndung %d Sterne: Polizei sucht zwei Brüder. Bleibt drinnen.' % stars)
        elif stars >= 1:
            lines.append('Polizei sucht Zeugen (%d Sterne). Hinweise an jede Wache.' % stars)
        else:
            lines.append('Keine Fahndung. Die Straßen gehören heute Nacht euch.')
        forts = getattr(ev, 'fortresses', []) if ev is not None else []
        if forts and all(f.get('cleared') for f in forts):
            lines.append('Festung gefallen: Gefangene frei, Viertel atmet auf.')
        elif forts:
            lines.append('Festung hält das Viertel im Griff. Bewohner meiden die Tore.')
        dm = self.district_mem(d)
        ruf, rumor, art = dm['ruf'], float(dm.get('geruecht', 0.0)), dm.get('geruecht_art', '')
        if rumor >= 3.5:
            lines.append('Gerücht: Die Brüder sind Helden dieser Stadt. Tee und Hintertüren überall.')
        elif rumor >= 1.5:
            lines.append('Gerücht: ' + ('Eine Festung soll durch zwei Brüder gefallen sein.' if art == 'festung'
                                        else 'Die Brüder helfen, sagt man. Man hofft.'))
        elif rumor <= -3.5:
            lines.append('Gerücht: Angst vor den Brüdern. Läden schließen früh, Straßen leeren sich.')
        elif rumor <= -1.5:
            lines.append('Gerücht: ' + ('Ein Cyberpsycho geht um. Und die Brüder mittendrin.' if art == 'psycho'
                                        else 'Wo die Brüder waren, blieb Chaos. Vorsicht.'))
        elif ruf >= 2:
            lines.append('Gerücht: Die Brüder helfen. Tee und Hintertüren für Freunde.')
        elif ruf <= -2:
            lines.append('Gerücht: Angst vor den Brüdern. Läden schließen früh.')
        else:
            lines.append('Gerücht: Zwei Brüder ziehen durch die Stadt. Ziel unbekannt.')
        sf = float(getattr(ev, 'shop_factor', 1.0)) if ev is not None else 1.0
        lines.append('Preise heute %s.' % ('günstig für Freunde der Stadt' if sf < 0.97 else
                                          'teuer, Angst treibt die Kurse' if sf > 1.03 else 'stabil'))
        wt = getattr(g, 'weather', None)
        wstate = getattr(wt, 'state', None)
        winfo = getattr(wt, 'STATES', {}).get(wstate, {}) if wt is not None else {}
        if winfo.get('name'):
            hint = winfo.get('hint') or 'Die Stadt hält den Atem an.'
            lines.append('Wetter: %s – %s.' % (winfo['name'], hint))
        wv = [getattr(pl, 'waerme', 80.0) for pl in getattr(g, 'players', [])]
        if wv and min(wv) < 18:
            lines.append('Kältewarnung: Brüder erfroren gesehen. Tee-Stände melden sich.')
        elif wv and min(wv) >= 70 and getattr(g, 'season', '') == 'winter':
            lines.append('Wärme geteilt: Jemand hat den Brüdern Tee gegeben. Die Stadt merkt sich das.')
        w = getattr(self, 'warmth', 70.0)
        lines.append('Wärme der Brüder: %s.' % ('sicher, Tee und trockene Handschuhe' if w >= 70 else 'kühl, ein warmer Ort würde helfen' if w >= 35 else 'gefährlich kalt, sucht Markt, Klinik oder Tee-Automaten'))
        ds = self.district_state(d)
        lines.append('Viertel %s: Versorgung %d, Hoffnung %d, Sicherheit %d.' % (ds['label'], ds['versorgung'], ds['hoffnung'], ds['sicherheit']))
        pulse = getattr(self, 'pulse', PULSE_PHASES[0])
        lines.append('Stadtpuls %s: %s' % (pulse['name'], pulse['desc']))
        echo = self.echo_effect(d)
        if echo['art']:
            lines.append('Echo-Ort %s: %s' % (echo['title'], echo['desc']))
        route = self.route_effect(d)
        if route['art']:
            lines.append('%s: %s' % (route['title'], route['desc']))
        schuld = self.schuld(d)
        if schuld >= 2:
            lines.append('Stadt-Schuld: %s schuldet den Brüdern was. Man zahlt in Tee, Medizin und offenen Türen.' % name)
        elif schuld <= -2:
            lines.append('Stadt-Schuld: Die Brüder schulden %s was. Wiedergutmachung zählt mehr als Worte.' % name)
        netz, prop = self.netz_effect(d), self.propaganda_effect(d)
        lines.append('Energie-Netz %s (%d): %s' % (netz['label'], netz['netz'],
                     'Heizung und Tee laufen, Fenster hell.' if netz['netz'] >= 70 else
                     'Dunkle Fenster, schwacher Tee, Kälte in den Wänden.' if netz['netz'] <= 20 else
                     'Strom reicht, Wärme ist verteilt wie Gerechtigkeit: ungleich.'))
        lines.append('Propaganda %s (%d): %s' % (prop['label'], prop['propaganda'],
                     'Tower nennt die Brüder Gefahr. Straßen glauben es halb.' if prop['propaganda'] >= 70 else
                     'Taten widerlegen den Tower. Man erzählt sich die Wahrheit.' if prop['propaganda'] <= 20 else
                     'Tower-News und Straßen-Gerücht widersprechen sich.'))
        vsp = self.versprechen(d)
        if vsp['art']:
            lines.append('Versprechen an %s bis Ebene %d: %s.' % (vsp['gesicht'], vsp['frist'], vsp['text']))
        projekt = self.projekt_effect(d)
        if projekt['art']:
            lines.append('Stadtprojekt %s: %d%% fertig. %s' % (projekt['title'], projekt['fortschritt'], projekt['desc']))
        elif projekt['fertig']:
            lines.append('Stadtprojekte fertig: %d. Die Stadt baut wieder.' % projekt['fertig'])
        warn = self.warnnetz_effect(d)
        if warn['stark']:
            lines.append('Warnnetz stark: Gesichter warnen die Brüder vor Streifen und Sensoren.')
        elif warn['verrat']:
            lines.append('Verrat droht: Angst und Tower-Lügen machen aus Nachbarn Informanten.')
        tower = self.tower_effect()
        lines.append('Tower-Blick %s (%d): %s' % (tower['label'], tower['tower_blick'],
                     'N.I.K.O.L.A.U.S. jagt die Brüder offen.' if tower['tower_blick'] >= 75 else
                     'Der Tower schaut weg. Nutzt die Ruhe.' if tower['tower_blick'] <= 20 else
                     'Kameras zählen Gesichter. Bleibt unauffällig oder werdet Helden.'))
        fest, werk, zuflucht = self.fest_effect(d), self.werkstatt_effect(d), self.zuflucht_effect(d)
        if fest['art']:
            lines.append('%s: %s' % (fest['title'], fest['desc']))
        lines.append('Werkstatt-Netz %s (%d): %s' % (werk['label'], werk['werkstatt'],
                     'Cyberware, Waffen und Heizungen werden repariert.' if werk['werkstatt'] >= 70 else
                     'Ersatzteile fehlen, Läden vernagelt.' if werk['werkstatt'] <= 20 else 'Repariert wird, was die Stadt hergibt.'))
        if zuflucht['vorrat']:
            lines.append('Zuflucht der Brüder: Vorrat %s (%d), versteckt von Nachbarn.%s' % (zuflucht['label'], zuflucht['vorrat'], ' Tower sucht ihn.' if zuflucht['gefahr'] else ''))
        klinik, radio, stuben = self.klinik_effect(d), self.radio_effect(d), self.waermestuben_effect(d)
        lines.append('Klinik-Netz %s (%d): %s' % (klinik['label'], klinik['klinik'],
                     'Sanis versorgen das Viertel und die Brüder.' if klinik['klinik'] >= 70 else
                     'Versteckte Ärzte, wenig Spur, halbe Heilung.' if klinik['untergrund'] else
                     'Medizin knapp, Warteschlangen lang.' if klinik['klinik'] <= 20 else 'Nachtapotheke offen, Hilfe ist da.'))
        lines.append('Piratenradio %s (%d): %s' % (radio['label'], radio['radio'],
                     'Sender erzählen die Wahrheit lauter als der Tower.' if radio['effektiv'] >= 70 else
                     'Tower stört die Sender. Antennen rauchen.' if radio['gestoert'] else
                     'Nur Tower-News im Äther.' if radio['effektiv'] <= 20 else 'Piratenstimmen zwischen den Frequenzen.'))
        lines.append('Wärmestuben %s (%d): %s%s' % (stuben['label'], stuben['waermestuben'],
                     'Holzöfen gegen die Kälte, Tee für alle.' if stuben['waermestuben'] >= 70 else
                     'Alle warmen Räume geschlossen.' if stuben['waermestuben'] <= 20 else 'Tee-Küchen haben offen.',
                     ' Tower sucht offene Öfen.' if stuben['gefahr'] else ''))
        garten = self.garten_effect(d)
        lines.append('Viertelgärten %s (%d, Wachstum %d, Saatgut %d): %s%s' % (garten['label'], garten['garten'], garten['wachstum'], garten['saatgut'],
                     'Ernte bereit: Essen für das Viertel, Saatgut für nächstes Jahr.' if garten['ernte_bereit'] else
                     'Grüne Dächer, Kräuter für Klinik und Tee.' if garten['garten'] >= 70 else
                     'Beete zertrampelt, Saatgut versteckt oder verloren.' if garten['garten'] <= 20 else
                     'Samen warten auf Frühling, Regen und Schutz.',
                     ' Tower sucht offene Beete.' if garten['gefahr'] else ''))
        archiv = self.archiv_effect(d)
        lines.append('Archiv der Namen %s (%d, %d Namen, %d neu): %s%s' % (archiv['label'], archiv['archiv'], archiv['namen'], archiv['namen_neu'],
                     'Piratenradio kann die Namen senden.' if archiv['sendebereit'] else
                     'Gesichter bewahren, wen der Tower loeschen wollte.' if archiv['archiv'] >= 70 else
                     'Verbrannte Akten, Tower-Luegen laut.' if archiv['archiv'] <= 20 else 'Noor schreibt Namen zurueck in die Stadt.',
                     ' Zensur droht.' if archiv['gefahr'] else ''))
        wasser = self.wasser_effect(d)
        lines.append('Wasser/Brunnen %s (%d, Reserve %d): %s%s' % (wasser['label'], wasser['wasser'], wasser['brunnen'],
                     'Brunnen laufen, Tee/Klinik/Gärten versorgt.' if wasser['wasser'] >= 70 else
                     'Hähne trocken, Schlangen und Durst.' if wasser['wasser'] <= 20 else 'Wasser rationiert wie Wärme: ungleich.',
                     ' Tower sucht offene Pumpen.' if wasser['gefahr'] else ''))
        schulweg = self.schulweg_effect(d)
        lines.append('Schulweg %s (%d): %s%s' % (schulweg['label'], schulweg['schulweg'],
                     'Kinder lachen, Streifen meiden belebte Wege.' if schulweg['schulweg'] >= 70 else
                     'Kinder bleiben drinnen. Angst hat einen Stundenplan.' if schulweg['schulweg'] <= 20 else 'Ranzen blinken im Neon.',
                     ' Einschüchterung droht.' if schulweg['gefahr'] else ''))
        bibliothek = self.bibliothek_effect(d)
        lines.append('Offene Bibliothek %s (%d, %d Bücher): %s%s' % (bibliothek['label'], bibliothek['bibliothek'], bibliothek['buecher'],
                     'Lesekreis bereit: Bücher gegen Propaganda.' if bibliothek['lesekreis_bereit'] else
                     'Lesesaal offen, Wissen wandert.' if bibliothek['bibliothek'] >= 70 else
                     'Regale leer, Tower-Bildschirme laut.' if bibliothek['bibliothek'] <= 20 else 'Bücher wandern von Hand zu Hand.',
                     ' Razzia droht.' if bibliothek['gefahr'] else ''))
        nachtbus = self.nachtbus_effect(d)
        lines.append('Nachtbus %s (%d, Fahrkarten %d): %s%s' % (nachtbus['label'], nachtbus['nachtbus'], nachtbus['fahrkarten'],
                     'Nachtfahrt bereit: Bus durch die Not.' if nachtbus['fahrt_bereit'] else
                     'Busse fahren, Klinik/Schulweg erreichbar.' if nachtbus['nachtbus'] >= 70 else
                     'Keine Busse, Wege werden Angst.' if nachtbus['nachtbus'] <= 20 else 'Linien dünn, Fahrplan Papier.',
                     ' Kontrolle droht.' if nachtbus['gefahr'] else ''))
        tauschregal = self.tauschregal_effect(d)
        lines.append('Tauschregal %s (%d, Werkzeuge %d): %s%s' % (tauschregal['label'], tauschregal['tauschregal'], tauschregal['werkzeuge'],
                     'Ausleihe bereit: Werkzeug für Projekt/Werkstatt.' if tauschregal['ausleihe_bereit'] else
                     'Regale voll, Teilen statt Kaufen.' if tauschregal['tauschregal'] >= 70 else
                     'Regale leer, Preise lügen.' if tauschregal['tauschregal'] <= 20 else 'Von Hand zu Hand, ohne Kasse.',
                     ' Beschlagnahme droht.' if tauschregal['gefahr'] else ''))
        chor = self.chor_effect(d)
        lines.append('Chor %s (%d, %d Lieder): %s%s' % (chor['label'], chor['chor'], chor['lieder'],
                     'Konzert bereit: Lieder gegen Propaganda.' if chor['konzert_bereit'] else
                     'Chor singt, Stadt hört sich selbst.' if chor['chor'] >= 70 else
                     'Singen verboten, Bildschirme laut.' if chor['chor'] <= 20 else 'Proben hinter dünnen Wänden.',
                     ' Verbot droht.' if chor['gefahr'] else ''))
        botennetz = self.botennetz_effect(d)
        lines.append('Botennetz %s (%d, Pakete %d): %s%s' % (botennetz['label'], botennetz['botennetz'], botennetz['pakete'],
                     'Lieferung bereit: Boten durch die Not.' if botennetz['lieferung_bereit'] else
                     'Kuriere schneller als Tower-Post.' if botennetz['botennetz'] >= 70 else
                     'Keine Boten, Taschen werden kontrolliert.' if botennetz['botennetz'] <= 20 else 'Hintergassen kennen die Wege.',
                     ' Kontrolle droht.' if botennetz['gefahr'] else ''))
        kueche = self.kueche_effect(d)
        lines.append('Gemeinschaftsküche %s (%d, Mahlzeiten %d): %s%s' % (kueche['label'], kueche['kueche'], kueche['mahlzeiten'],
                     'Gemeinsames Essen bereit: Suppe gegen Not.' if kueche['essen_bereit'] else
                     'Töpfe voll, niemand isst allein.' if kueche['kueche'] >= 70 else
                     'Küche geschlossen, Hunger ist Politik.' if kueche['kueche'] <= 20 else 'Suppe läuft, Teller wandern.',
                     ' Schließung droht.' if kueche['gefahr'] else ''))
        kleiderkammer = self.kleiderkammer_effect(d)
        lines.append('Kleiderkammer %s (%d, Mäntel %d): %s%s' % (kleiderkammer['label'], kleiderkammer['kleiderkammer'], kleiderkammer['maentel'],
                     'Mäntel-Ausgabe bereit: Wärme zum Anziehen.' if kleiderkammer['ausgabe_bereit'] else
                     'Regale voll, niemand friert allein.' if kleiderkammer['kleiderkammer'] >= 70 else
                     'Regale leer, Kälte hat Namen.' if kleiderkammer['kleiderkammer'] <= 20 else 'Spenden werden sortiert.',
                     ' Beschlagnahme droht.' if kleiderkammer['gefahr'] else ''))
        fotolabor = self.fotolabor_effect(d)
        lines.append('Fotolabor %s (%d, Beweise %d): %s%s' % (fotolabor['label'], fotolabor['fotolabor'], fotolabor['beweise'],
                     'Ausstellung bereit: Bilder gegen Propaganda.' if fotolabor['ausstellung_bereit'] else
                     'Dunkelkammer offen, Wahrheit hat Gesichter.' if fotolabor['fotolabor'] >= 70 else
                     'Filme verbrannt, Lügen haben leichtes Spiel.' if fotolabor['fotolabor'] <= 20 else 'Filme trocknen hinter Vorhängen.',
                     ' Razzia droht.' if fotolabor['gefahr'] else ''))
        brandwache = self.brandwache_effect(d)
        lines.append('Brandwache %s (%d, Löschmittel %d): %s%s' % (brandwache['label'], brandwache['brandwache'], brandwache['loeschmittel'],
                     'Einsatz bereit: Eimerkette gegen Feuer-Not.' if brandwache['einsatz_bereit'] else
                     'Eimerkette bereit, Feuer hat Gegner.' if brandwache['brandwache'] >= 70 else
                     'Keine Wache, Stuben brennen zuerst.' if brandwache['brandwache'] <= 20 else 'Depots werden gefüllt.',
                     ' Verbot droht.' if brandwache['gefahr'] else ''))
        tierstation = self.tierstation_effect(d)
        lines.append('Tierstation %s (%d, Tiere %d): %s%s' % (tierstation['label'], tierstation['tierstation'], tierstation['tiere'],
                     'Vermittlung bereit: Tiere zu Kindern und Gesichtern.' if tierstation['vermittlung_bereit'] else
                     'Station offen, Tiere warnen und wärmen.' if tierstation['tierstation'] >= 70 else
                     'Strassen leer, Tower hat geräumt.' if tierstation['tierstation'] <= 20 else 'Näpfe werden gefüllt.',
                     ' Räumung droht.' if tierstation['gefahr'] else ''))
        schlafsaal = self.schlafsaal_effect(d)
        lines.append('Schlafsaal %s (%d, Betten %d): %s%s' % (schlafsaal['label'], schlafsaal['schlafsaal'], schlafsaal['betten'],
                     'Betten-Nacht bereit: Niemand draussen.' if schlafsaal['nacht_bereit'] else
                     'Betten frei, Schlaf ist Widerstand.' if schlafsaal['schlafsaal'] >= 70 else
                     'Saal geräumt, Menschen draussen.' if schlafsaal['schlafsaal'] <= 20 else 'Matratzen werden gezählt.',
                     ' Räumung droht.' if schlafsaal['gefahr'] else ''))
        lastenrad = self.lastenrad_effect(d)
        lines.append('Lastenrad-Flotte %s (%d, Räder %d): %s%s' % (lastenrad['label'], lastenrad['lastenrad'], lastenrad['raeder'],
                     'Lasten-Fahrt bereit: Hilfe rollt durch die Not.' if lastenrad['fahrt_bereit'] else
                     'Flotte rollt, Versorgung kommt an.' if lastenrad['lastenrad'] >= 70 else
                     'Keine Räder, Lasten bleiben liegen.' if lastenrad['lastenrad'] <= 20 else 'Ketten werden geölt.',
                     ' Beschlagnahme droht.' if lastenrad['gefahr'] else ''))
        kuehlkette = self.kuehlkette_effect(d)
        lines.append('Kühlkette %s (%d, Medizin %d): %s%s' % (kuehlkette['label'], kuehlkette['kuehlkette'], kuehlkette['medizin'],
                     'Medizin-Ausgabe bereit: Kühlboxen für Klinik/Schlafsaal.' if kuehlkette['ausgabe_bereit'] else
                     'Kühlboxen kalt, Medizin kommt an.' if kuehlkette['kuehlkette'] >= 70 else
                     'Kette gerissen, Medizin wird warm.' if kuehlkette['kuehlkette'] <= 20 else 'Eis wird geteilt.',
                     ' Rationierung droht.' if kuehlkette['gefahr'] else ''))

        speicher = self.speicher_effect(d)
        lines.append('Notstrom %s (%d, Ladungen %d): %s%s' % (speicher['label'], speicher['speicher'], speicher['ladungen'],
                     'Blackout-Nacht bereit: Akkus für Klinik/Radio/Kühlboxen.' if speicher['nacht_bereit'] else
                     'Fenster hell, Licht ist Widerstand.' if speicher['speicher'] >= 70 else
                     'Speicher leer, Tower rationiert Licht.' if speicher['speicher'] <= 20 else 'Akkus werden geladen.',
                     ' Beschlagnahme droht.' if speicher['gefahr'] else ''))
        daecher = self.daecher_effect(d)
        lines.append('Dächer %s (%d, Material %d): %s%s' % (daecher['label'], daecher['daecher'], daecher['material'],
                     'Dach-Wochenende bereit: Leitern gegen Regen.' if daecher['wochenende_bereit'] else
                     'Dächer dicht, Wohnen bleibt.' if daecher['daecher'] >= 70 else
                     'Dächer offen, Eimer in Fluren.' if daecher['daecher'] <= 20 else 'Planen werden geflickt.',
                     ' Verbot droht.' if daecher['gefahr'] else ''))
        rechtsberatung = self.rechtsberatung_effect(d)
        lines.append('Rechtsberatung %s (%d, Fälle %d): %s%s' % (rechtsberatung['label'], rechtsberatung['rechtsberatung'], rechtsberatung['faelle'],
                     'Fall bereit: Räumung kann gestoppt werden.' if rechtsberatung['fall_bereit'] else
                     'Beratung offen, Recht statt Rache.' if rechtsberatung['rechtsberatung'] >= 70 else
                     'Beratung geschlossen, Briefe ohne Antwort.' if rechtsberatung['rechtsberatung'] <= 20 else 'Ordner wandern von Hand zu Hand.',
                     ' Schließung droht.' if rechtsberatung['gefahr'] else ''))
        flurpaten = self.flurpaten_effect(d)
        lines.append('Flurpaten %s (%d, Schlüssel %d): %s%s' % (flurpaten['label'], flurpaten['flurpaten'], flurpaten['schluessel'],
                     'Schlüsselrunde bereit: Höfe und Flure öffnen.' if flurpaten['runde_bereit'] else
                     'Höfe offen, Vertrauen statt Überwachung.' if flurpaten['flurpaten'] >= 70 else
                     'Paten vertrieben, Flure dunkel.' if flurpaten['flurpaten'] <= 20 else 'Schlüssel wandern von Hand zu Hand.',
                     ' Abnahme droht.' if flurpaten['gefahr'] else ''))
        dolmetschen = self.dolmetschen_effect(d)
        lines.append('Dolmetsch-Netz %s (%d, Sprachen %d): %s%s' % (dolmetschen['label'], dolmetschen['dolmetschen'], dolmetschen['sprachen'],
                     'Sprechstunde bereit: Briefe und Lügen werden übersetzt.' if dolmetschen['sprechstunde_bereit'] else
                     'Sprechstunde offen, Verstehen ist Macht.' if dolmetschen['dolmetschen'] >= 70 else
                     'Sprechstunde geschlossen, Briefe ohne Antwort.' if dolmetschen['dolmetschen'] <= 20 else 'Sprachen sammeln sich am Tee-Stand.',
                     ' Verbot droht.' if dolmetschen['gefahr'] else ''))
        pflegekreis = self.pflegekreis_effect(d)
        lines.append('Pflegekreis %s (%d, Besuche %d): %s%s' % (pflegekreis['label'], pflegekreis['pflegekreis'], pflegekreis['besuche'],
                     'Besuchsrunde bereit: Niemand bleibt allein.' if pflegekreis['besuchsrunde_bereit'] else
                     'Türen offen, Fürsorge ist Infrastruktur.' if pflegekreis['pflegekreis'] >= 70 else
                     'Pflege vertrieben, Türen bleiben zu.' if pflegekreis['pflegekreis'] <= 20 else 'Besuche laufen von Tür zu Tür.',
                     ' Verbot droht.' if pflegekreis['gefahr'] else ''))
        waschkueche = self.waschkueche_effect(d)
        lines.append('Waschküche %s (%d, Seife %d): %s%s' % (waschkueche['label'], waschkueche['waschkueche'], waschkueche['seife'],
                     'Waschtag bereit: Saubere Kleidung für alle.' if waschkueche['waschtag_bereit'] else
                     'Maschinen laufen, Sauberkeit ist Würde.' if waschkueche['waschkueche'] >= 70 else
                     'Waschküche zu, Seife rationiert.' if waschkueche['waschkueche'] <= 20 else 'Wäsche wandert von Hand zu Hand.',
                     ' Rationierung droht.' if waschkueche['gefahr'] else ''))
        mobilitaet = self.mobilitaet_effect(d)
        lines.append('Mobilitäts-Werkstatt %s (%d, Teile %d): %s%s' % (mobilitaet['label'], mobilitaet['mobilitaet'], mobilitaet['teile'],
                     'Reparaturtag bereit: Rampen und Räder für alle.' if mobilitaet['reparaturtag_bereit'] else
                     'Rampen offen, niemand bleibt ans Haus gefesselt.' if mobilitaet['mobilitaet'] >= 70 else
                     'Werkstatt zu, Hilfsmittel beschlagnahmt.' if mobilitaet['mobilitaet'] <= 20 else 'Teile wandern von Hand zu Hand.',
                     ' Beschlagnahme droht.' if mobilitaet['gefahr'] else ''))
        jugendraum = self.jugendraum_effect(d)
        lines.append('Jugendraum %s (%d, Spiele %d): %s%s' % (jugendraum['label'], jugendraum['jugendraum'], jugendraum['spiele'],
                     'Spielenachmittag bereit: Warmer Raum, kein Rekrut.' if jugendraum['spielenachmittag_bereit'] else
                     'Raum voller Lachen, Zukunft gehört den Kindern.' if jugendraum['jugendraum'] >= 70 else
                     'Jugendraum zu, Spiele versteckt.' if jugendraum['jugendraum'] <= 20 else 'Spiele sammeln sich am Tee-Stand.',
                     ' Schließung droht.' if jugendraum['gefahr'] else ''))
        trauerkreis = self.trauerkreis_effect(d)
        lines.append('Trauerkreis %s (%d, Kerzen %d): %s%s' % (trauerkreis['label'], trauerkreis['trauerkreis'], trauerkreis['kerzen'],
                     'Abschiedsrunde bereit: Kerzen und Namen.' if trauerkreis['abschied_bereit'] else
                     'Kerzen brennen, niemand wird vergessen.' if trauerkreis['trauerkreis'] >= 70 else
                     'Trauer verboten, Kerzen versteckt.' if trauerkreis['trauerkreis'] <= 20 else 'Kerzen sammeln sich am Fenster.',
                     ' Verbot droht.' if trauerkreis['gefahr'] else ''))
        telefonkette = self.telefonkette_effect(d)
        lines.append('Telefonkette %s (%d, Anrufe %d): %s%s' % (telefonkette['label'], telefonkette['telefonkette'], telefonkette['anrufe'],
                     'Anrufrunde bereit: Alle antworten.' if telefonkette['anrufrunde_bereit'] else
                     'Kette klingelt, niemand bleibt allein.' if telefonkette['telefonkette'] >= 70 else
                     'Kette zerschlagen, Nummern versteckt.' if telefonkette['telefonkette'] <= 20 else 'Anrufe laufen von Tür zu Tür.',
                     ' Zerschlagung droht.' if telefonkette['gefahr'] else ''))
        energieberatung = self.energieberatung_effect(d)
        lines.append('Energieberatung %s (%d, Dämmung %d): %s%s' % (energieberatung['label'], energieberatung['energieberatung'], energieberatung['daemmung'],
                     'Dämmtag bereit: Fenster und Rohre.' if energieberatung['daemmtag_bereit'] else
                     'Fenster warm, Rechnung kleiner.' if energieberatung['energieberatung'] >= 70 else
                     'Beratung geschlossen, Pläne versteckt.' if energieberatung['energieberatung'] <= 20 else 'Dämmung wandert von Hand zu Hand.',
                     ' Schließung droht.' if energieberatung['gefahr'] else ''))
        kinderbetreuung = self.kinderbetreuung_effect(d)
        lines.append('Kinderbetreuung %s (%d, Plätze %d): %s%s' % (kinderbetreuung['label'], kinderbetreuung['kinderbetreuung'], kinderbetreuung['betreuungsplaetze'],
                     'Betreuungstag bereit: Kinder sicher, Eltern atmen durch.' if kinderbetreuung['betreuungstag_bereit'] else
                     'Kinderlachen im Hof, Eltern können arbeiten und pflegen.' if kinderbetreuung['kinderbetreuung'] >= 70 else
                     'Betreuung geschlossen, Plätze versteckt.' if kinderbetreuung['kinderbetreuung'] <= 20 else 'Betreuungsplätze wandern von Hand zu Hand.',
                     ' Schließung droht.' if kinderbetreuung['gefahr'] else ''))
        schuldnerberatung = self.schuldnerberatung_effect(d)
        lines.append('Schuldnerberatung %s (%d, Pläne %d): %s%s' % (schuldnerberatung['label'], schuldnerberatung['schuldnerberatung'], schuldnerberatung['schuldenplaene'],
                     'Befreiungstag bereit: Forderungen werden gestrichen.' if schuldnerberatung['befreiungstag_bereit'] else
                     'Forderungen gestrichen, Schulden sind keine Kette mehr.' if schuldnerberatung['schuldnerberatung'] >= 70 else
                     'Beratung geschlossen, Briefe versteckt.' if schuldnerberatung['schuldnerberatung'] <= 20 else 'Pläne wandern von Hand zu Hand.',
                     ' Schließung droht.' if schuldnerberatung['gefahr'] else ''))
        krisenraum = self.krisenraum_effect(d)
        lines.append('Krisenraum %s (%d, Ruheplätze %d): %s%s' % (krisenraum['label'], krisenraum['krisenraum'], krisenraum['ruheplaetze'],
                     'Krisennacht bereit: Decke, Wasser, jemand bleibt da.' if krisenraum['krisennacht_bereit'] else
                     'Stilles Fenster leuchtet, Hilfe ohne Akte.' if krisenraum['krisenraum'] >= 70 else
                     'Krisenraum zu, Decken versteckt.' if krisenraum['krisenraum'] <= 20 else 'Ruheplätze sammeln sich am Fenster.',
                     ' Schließung droht.' if krisenraum['gefahr'] else ''))
        offline_raum = self.offline_raum_effect(d)
        lines.append('Offline-Raum %s (%d, Funkstille %d): %s%s' % (offline_raum['label'], offline_raum['offline_raum'], offline_raum['funkstille'],
                     'Stille Nacht bereit: Kein Signal, nur Tee.' if offline_raum['stillenacht_bereit'] else
                     'Kein Signal, niemand hört mit.' if offline_raum['offline_raum'] >= 70 else
                     'Raum geschlossen, Antennen versteckt.' if offline_raum['offline_raum'] <= 20 else 'Funkstille sammelt sich am Fenster.',
                     ' Schließung droht.' if offline_raum['gefahr'] else ''))
        daten_nachlass = self.daten_nachlass_effect(d)
        lines.append('Daten-Nachlass %s (%d, Briefe %d): %s%s' % (daten_nachlass['label'], daten_nachlass['daten_nachlass'], daten_nachlass['nachlassbriefe'],
                     'Löschtag bereit: Namen zurück zu den Familien.' if daten_nachlass['loeschtag_bereit'] else
                     'Namen gehören uns, Tote sind keine Ware.' if daten_nachlass['daten_nachlass'] >= 70 else
                     'Nachlass geraubt, Schlüssel versteckt.' if daten_nachlass['daten_nachlass'] <= 20 else 'Briefe wandern von Hand zu Hand.',
                     ' Raub droht.' if daten_nachlass['gefahr'] else ''))
        prothesen_werkstatt = self.prothesen_werkstatt_effect(d)
        lines.append('Prothesen-Werkstatt %s (%d, Teile %d): %s%s' % (prothesen_werkstatt['label'], prothesen_werkstatt['prothesen_werkstatt'], prothesen_werkstatt['prothesenteile'],
                     'Anpassungstag bereit: Hände, Beine, Augen.' if prothesen_werkstatt['anpassungstag_bereit'] else
                     'Hände funktionieren, Reparatur statt Wegwerfen.' if prothesen_werkstatt['prothesen_werkstatt'] >= 70 else
                     'Werkstatt zu, Teile versteckt.' if prothesen_werkstatt['prothesen_werkstatt'] <= 20 else 'Teile sammeln sich auf der Werkbank.',
                     ' Schließung droht.' if prothesen_werkstatt['gefahr'] else ''))
        hebammen_netz = self.hebammen_netz_effect(d)
        lines.append('Hebammen-Netz %s (%d, Koffer %d): %s%s' % (hebammen_netz['label'], hebammen_netz['hebammen_netz'], hebammen_netz['geburtskoffer'],
                     'Geburtsnacht bereit: Warmes Fenster, ruhige Hände.' if hebammen_netz['geburtsnacht_bereit'] else
                     'Geburt ohne Zwang, Eltern entscheiden.' if hebammen_netz['hebammen_netz'] >= 70 else
                     'Netz vertrieben, Koffer versteckt.' if hebammen_netz['hebammen_netz'] <= 20 else 'Besuche laufen von Tür zu Tür.',
                     ' Vertreibung droht.' if hebammen_netz['gefahr'] else ''))
        harm_reduction = self.harm_reduction_effect(d)
        lines.append('Schutzraum %s (%d, Pakete %d): %s%s' % (harm_reduction['label'], harm_reduction['harm_reduction'], harm_reduction['schutzpakete'],
                     'Schutznacht bereit: Wasser, Ruhe, keine Akte.' if harm_reduction['schutznacht_bereit'] else
                     'Diskret und sicher, niemand allein.' if harm_reduction['harm_reduction'] >= 70 else
                     'Raum geräumt, Pakete versteckt.' if harm_reduction['harm_reduction'] <= 20 else 'Licht brennt, Tür ist offen.',
                     ' Räumung droht.' if harm_reduction['gefahr'] else ''))
        entlassungs_netz = self.entlassungs_netz_effect(d)
        lines.append('Entlassungs-Netz %s (%d, Pakete %d): %s%s' % (entlassungs_netz['label'], entlassungs_netz['entlassungs_netz'], entlassungs_netz['besuchspakete'],
                     'Heimkehrtag bereit: Bett, Briefe, offene Tür.' if entlassungs_netz['heimkehrtag_bereit'] else
                     'Tuer steht offen, niemand bleibt Nummer.' if entlassungs_netz['entlassungs_netz'] >= 70 else
                     'Netz geschlossen, Pakete versteckt.' if entlassungs_netz['entlassungs_netz'] <= 20 else 'Briefe wandern Richtung Knast.',
                     ' Verbot droht.' if entlassungs_netz['gefahr'] else ''))

        zeitbank = self.zeitbank_effect(d)
        lines.append('Zeitbank %s (%d, Guthaben %d): %s%s' % (zeitbank['label'], zeitbank['zeitbank'], zeitbank['zeitguthaben'],
                     'Zeittag bereit: Viele Hände, keine Rechnung.' if zeitbank['zeittag_bereit'] else
                     'Stunden kreisen, Hilfe kommt zurück.' if zeitbank['zeitbank'] >= 70 else
                     'Zeitbank zu, Guthaben versteckt.' if zeitbank['zeitbank'] <= 20 else 'Stunden werden getauscht.',
                     ' Schließung droht.' if zeitbank['gefahr'] else ''))
        begleit_netz = self.begleit_netz_effect(d)
        lines.append('Begleit-Netz %s (%d, Paare %d): %s%s' % (begleit_netz['label'], begleit_netz['begleit_netz'], begleit_netz['begleitpaare'],
                     'Begleitnacht bereit: Niemand allein nach Hause.' if begleit_netz['begleitnacht_bereit'] else
                     'Paare laufen, Streifen langsamer.' if begleit_netz['begleit_netz'] >= 70 else
                     'Netz gejagt, Paare versteckt.' if begleit_netz['begleit_netz'] <= 20 else 'Anrufe statt Kameras.',
                     ' Jagd droht.' if begleit_netz['gefahr'] else ''))
        nachtapotheke = self.nachtapotheke_effect(d)
        lines.append('Nachtapotheke %s (%d, Beutel %d): %s%s' % (nachtapotheke['label'], nachtapotheke['nachtapotheke'], nachtapotheke['notfallbeutel'],
                     'Apothekennacht bereit: Licht, Verband, Tee.' if nachtapotheke['apothekennacht_bereit'] else
                     'Licht brennt die Nacht, keine Akte.' if nachtapotheke['nachtapotheke'] >= 70 else
                     'Geplündert, Beutel versteckt.' if nachtapotheke['nachtapotheke'] <= 20 else 'Fenster offen bis morgen.',
                     ' Plünderung droht.' if nachtapotheke['gefahr'] else ''))
        schattenraeume = self.schattenraeume_effect(d)
        lines.append('Schattenräume %s (%d, Plätze %d): %s%s' % (schattenraeume['label'], schattenraeume['schattenraeume'], schattenraeume['schattenplaetze'],
                     'Schattennacht bereit: Kühle Räume, Wasser, Ruhe.' if schattenraeume['schattennacht_bereit'] else
                     'Kühle Räume offen, Hitze ist keine Strafe.' if schattenraeume['schattenraeume'] >= 70 else
                     'Geschlossen, Plätze versteckt.' if schattenraeume['schattenraeume'] <= 20 else 'Schatten wird geteilt.',
                     ' Schließung droht.' if schattenraeume['gefahr'] else ''))
        stille_alarme = self.stille_alarme_effect(d)
        lines.append('Stille Alarme %s (%d, Signale %d): %s%s' % (stille_alarme['label'], stille_alarme['stille_alarme'], stille_alarme['lichtsignale'],
                     'Lichtnacht bereit: Lampen warnen alle.' if stille_alarme['lichtnacht_bereit'] else
                     'Lichtsignale laufen, niemand wird übersehen.' if stille_alarme['stille_alarme'] >= 70 else
                     'Abgerissen, Signale versteckt.' if stille_alarme['stille_alarme'] <= 20 else 'Lampen blinken im Flur.',
                     ' Abriss droht.' if stille_alarme['gefahr'] else ''))
        hygiene_depot = self.hygiene_depot_effect(d)
        lines.append('Hygiene-Depot %s (%d, Pakete %d): %s%s' % (hygiene_depot['label'], hygiene_depot['hygiene_depot'], hygiene_depot['wuerdepakete'],
                     'Würdenacht bereit: Pakete ohne Scham.' if hygiene_depot['wuerdenacht_bereit'] else
                     'Depot offen, niemand muss sich schämen.' if hygiene_depot['hygiene_depot'] >= 70 else
                     'Beschlagnahmt, Pakete versteckt.' if hygiene_depot['hygiene_depot'] <= 20 else 'Regale sind gefüllt.',
                     ' Beschlagnahme droht.' if hygiene_depot['gefahr'] else ''))
        front = getattr(self, 'front', FRONTS['klar'])
        lines.append('Wetterfront %s: %s Danach: %s.' % (front['name'], front['desc'],
                    FRONTS[getattr(self, 'front_next', 'klar')]['name']))
        lines.append(ROUTINE_LINES[(int(getattr(g, 'floor', 1)) + d) % len(ROUTINE_LINES)])
        faces = [(self.face_mood(d, f[0]), f) for f in RESIDENTS[d]]
        known = [f for mood, f in faces if mood != 'neu']
        if known:
            mood, f = next((m, f) for m, f in faces if f is known[0])
            lines.append('Gesicht des Viertels: %s %s.' % (f[0],
                'grüßt die Brüder wie alte Bekannte' if mood == 'freund' else
                'meidet die Brüder seit dem letzten Chaos' if mood == 'angst' else 'kennt die Brüder vom Sehen'))
        traits = getattr(g, 'direktor_traits', [])
        if traits:
            lines.append('Traits der Brüder: %s.' % ', '.join(traits))
        lines.append('Fraktionen: Polizei %s, Gang %s, Bewohner %s.' % (
            'jagt euch' if stars >= 3 else 'beobachtet', 'besetzt Straßen' if dm.get('chaos', 0) >= 3 else 'wartet ab',
            'helfen euch' if ruf >= 2 else 'fürchten euch' if ruf <= -2 else 'kennen eure Namen'))
        sch = getattr(g, 'direktor_schicksal', None)
        if sch:
            lines.append('Ein-Jahr-Reise: Retten %d, Verdammen %d, Übernehmen %d. Die Stadt wartet auf das Ende.' % (sch[1], sch[2], sch[3]))
        if getattr(g, 'floor', 1) >= 9:
            lines.append('Nordpol-Tower: Wärme nur für die Artigen, sagt N.I.K.O.L.A.U.S.')
        return lines

    def _populate_life(self, atmo):
        g = self.g
        ev = getattr(g, 'events', None)
        if ev is None:
            return
        d = int(getattr(g, 'district', 0)) % 5
        main_col, counter_col, _ = DISTRICT_LIGHT[d]
        market_names = (('Schattenräume', 'Markt', 'Tee-Stand', 'Schatten', 'Nachtmarkt') if self.schattenraeume_effect(d)['schattenraeume'] >= 70
                        else ('Stille Alarme', 'Markt', 'Tee-Stand', 'Licht', 'Nachtmarkt') if self.stille_alarme_effect(d)['stille_alarme'] >= 70
                        else ('Hygiene-Depot', 'Markt', 'Tee-Stand', 'Würde', 'Nachtmarkt') if self.hygiene_depot_effect(d)['hygiene_depot'] >= 70
                        else ('Zeitbank', 'Markt', 'Tee-Stand', 'Stunden', 'Nachtmarkt') if self.zeitbank_effect(d)['zeitbank'] >= 70
                        else ('Begleit-Netz', 'Markt', 'Tee-Stand', 'Paare', 'Nachtmarkt') if self.begleit_netz_effect(d)['begleit_netz'] >= 70
                        else ('Nachtapotheke', 'Markt', 'Tee-Stand', 'Beutel', 'Nachtmarkt') if self.nachtapotheke_effect(d)['nachtapotheke'] >= 70
                        else ('Hebammen-Netz', 'Markt', 'Tee-Stand', 'Koffer', 'Nachtmarkt') if self.hebammen_netz_effect(d)['hebammen_netz'] >= 70
                        else ('Schutzraum', 'Markt', 'Tee-Stand', 'Wasser', 'Nachtmarkt') if self.harm_reduction_effect(d)['harm_reduction'] >= 70
                        else ('Entlassungs-Netz', 'Markt', 'Tee-Stand', 'Briefe', 'Nachtmarkt') if self.entlassungs_netz_effect(d)['entlassungs_netz'] >= 70
                        else ('Offline-Raum', 'Markt', 'Tee-Stand', 'Funkstille', 'Nachtmarkt') if self.offline_raum_effect(d)['offline_raum'] >= 70
                        else ('Daten-Nachlass', 'Markt', 'Tee-Stand', 'Briefe', 'Nachtmarkt') if self.daten_nachlass_effect(d)['daten_nachlass'] >= 70
                        else ('Prothesen-Werkstatt', 'Markt', 'Tee-Stand', 'Teile', 'Nachtmarkt') if self.prothesen_werkstatt_effect(d)['prothesen_werkstatt'] >= 70
                        else ('Kinderbetreuung', 'Markt', 'Tee-Stand', 'Betreuung', 'Nachtmarkt') if self.kinderbetreuung_effect(d)['kinderbetreuung'] >= 70
                        else ('Schuldnerberatung', 'Markt', 'Tee-Stand', 'Pläne', 'Nachtmarkt') if self.schuldnerberatung_effect(d)['schuldnerberatung'] >= 70
                        else ('Krisenraum', 'Markt', 'Tee-Stand', 'Ruhe', 'Nachtmarkt') if self.krisenraum_effect(d)['krisenraum'] >= 70
                        else ('Trauerkreis', 'Markt', 'Tee-Stand', 'Kerzen', 'Nachtmarkt') if self.trauerkreis_effect(d)['trauerkreis'] >= 70
                        else ('Telefonkette', 'Markt', 'Tee-Stand', 'Anrufe', 'Nachtmarkt') if self.telefonkette_effect(d)['telefonkette'] >= 70
                        else ('Energieberatung', 'Markt', 'Tee-Stand', 'Dämmung', 'Nachtmarkt') if self.energieberatung_effect(d)['energieberatung'] >= 70
                        else ('Waschküche', 'Markt', 'Tee-Stand', 'Seife', 'Nachtmarkt') if self.waschkueche_effect(d)['waschkueche'] >= 70
                        else ('Mobilitäts-Werkstatt', 'Markt', 'Tee-Stand', 'Rampen', 'Nachtmarkt') if self.mobilitaet_effect(d)['mobilitaet'] >= 70
                        else ('Jugendraum', 'Markt', 'Tee-Stand', 'Spiele', 'Nachtmarkt') if self.jugendraum_effect(d)['jugendraum'] >= 70
                        else ('Flurpaten', 'Markt', 'Tee-Stand', 'Schlüssel', 'Nachtmarkt') if self.flurpaten_effect(d)['flurpaten'] >= 70
                        else ('Dolmetsch-Netz', 'Markt', 'Tee-Stand', 'Sprachen', 'Nachtmarkt') if self.dolmetschen_effect(d)['dolmetschen'] >= 70
                        else ('Pflegekreis', 'Markt', 'Tee-Stand', 'Besuche', 'Nachtmarkt') if self.pflegekreis_effect(d)['pflegekreis'] >= 70
                        else ('Notstrom', 'Markt', 'Tee-Stand', 'Akkus', 'Nachtmarkt') if self.speicher_effect(d)['speicher'] >= 70
                        else ('Dach-Wochenende', 'Markt', 'Tee-Stand', 'Leitern', 'Nachtmarkt') if self.daecher_effect(d)['daecher'] >= 70
                        else ('Rechtsberatung', 'Markt', 'Tee-Stand', 'Ordner', 'Nachtmarkt') if self.rechtsberatung_effect(d)['rechtsberatung'] >= 70
                        else ('Schlafsaal', 'Markt', 'Tee-Stand', 'Betten', 'Nachtmarkt') if self.schlafsaal_effect(d)['schlafsaal'] >= 70
                        else ('Lastenrad-Flotte', 'Markt', 'Tee-Stand', 'Räder', 'Nachtmarkt') if self.lastenrad_effect(d)['lastenrad'] >= 70
                        else ('Kühlkette', 'Markt', 'Tee-Stand', 'Kühlboxen', 'Nachtmarkt') if self.kuehlkette_effect(d)['kuehlkette'] >= 70
                        else ('Fotolabor', 'Markt', 'Tee-Stand', 'Dunkelkammer', 'Nachtmarkt') if self.fotolabor_effect(d)['fotolabor'] >= 70
                        else ('Brandwache', 'Markt', 'Tee-Stand', 'Eimer-Depot', 'Nachtmarkt') if self.brandwache_effect(d)['brandwache'] >= 70
                        else ('Tierstation', 'Markt', 'Tee-Stand', 'Tier-Näpfe', 'Nachtmarkt') if self.tierstation_effect(d)['tierstation'] >= 70
                        else ('Gemeinschaftsküche', 'Markt', 'Tee-Stand', 'Suppenküche', 'Nachtmarkt') if self.kueche_effect(d)['kueche'] >= 70
                        else ('Kleiderkammer', 'Markt', 'Tee-Stand', 'Mäntel', 'Nachtmarkt') if self.kleiderkammer_effect(d)['kleiderkammer'] >= 70
                        else ('Boten-Treff', 'Markt', 'Tee-Stand', 'Pakete', 'Nachtmarkt') if self.botennetz_effect(d)['botennetz'] >= 70
                        else ('Chor-Saal', 'Markt', 'Tee-Stand', 'Proberaum', 'Nachtmarkt') if self.chor_effect(d)['chor'] >= 70
                        else ('Nachtbus-Halt', 'Markt', 'Tee-Stand', 'Fahrkarten', 'Nachtmarkt') if self.nachtbus_effect(d)['nachtbus'] >= 70
                        else ('Tauschregal', 'Markt', 'Tee-Stand', 'Leihladen', 'Nachtmarkt') if self.tauschregal_effect(d)['tauschregal'] >= 70
                        else ('Viertelgarten', 'Markt', 'Tee-Stand', 'Werkstatt', 'Nachtmarkt') if self.garten_effect(d)['garten'] >= 70
                        else ('Offene Bibliothek', 'Markt', 'Tee-Stand', 'Lesekreis', 'Nachtmarkt') if self.bibliothek_effect(d)['bibliothek'] >= 70
                        else ('Brunnenplatz', 'Markt', 'Tee-Stand', 'Werkstatt', 'Nachtmarkt') if self.wasser_effect(d)['wasser'] >= 70
                        else ('Markt', 'Tee-Stand', 'Werkstatt', 'Klinik-Schlange', 'Nachtmarkt'))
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
        # Gesichter: erste drei Alltags-Bewohner werden benannte Viertel-Gesichter.
        # Wiedersehen ist sichtbar (Toast nur bei echter Vorgeschichte), Stimmung
        # steuert spaeter Bark und kleine Geste, nie Kampfwerte.
        for n, (fname, fline, fcol) in zip(self.routines, RESIDENTS[d]):
            n.name = fname
            n.face_line = fline
            n.face_col = fcol
            n.face_district = d
            e = self.face_state(d, fname)
            mood = self.face_mood(d, fname)
            if e['gesehen'] and mood == 'freund':
                g.toast('%s erkennt euch wieder: „%s“' % (fname, fline), fcol)
            elif e['gesehen'] and mood == 'angst':
                g.toast('%s weicht euren Blicken aus. Die Stadt hat es nicht vergessen.' % fname, (255, 170, 150))
            e['gesehen'] += 1
        save_memory(self.mem)
        # Liefer-/Verkehrsdrohnen als reine Welt-Objekte (keine Gegner), Polizei-Drohne bei Fahndung
        n_drones = (1, 2, 3, 4)[max(0, min(3, atmo))]
        for i in range(n_drones):
            pos = ev.out_spot(200, 1200, (C.T_STREET, C.T_SIDEWALK)) or (g.players[0].x + 400, g.players[0].y)
            self.drones.append({'x': pos[0], 'y': pos[1], 'tx': pos[0], 'ty': pos[1],
                                't': random.uniform(0, 6), 'police': False, 'hue': main_col})
        # Stille Momente: Tee-Automat / Dachblick-Punkte als Lichtorte
        for pos in self._spots((C.T_SIDEWALK, C.T_SNOW), 2, 300, 1200):
            self.quiet_spots.append(pos)
            ev.signs.append((pos[0], pos[1], 'WÄRME', (255, 205, 150)))
        for _eff, _sign, _col in ((self.wasser_effect(d), 'BRUNNEN', (150, 220, 255)),
                                  (self.schulweg_effect(d), 'SCHULWEG', (255, 230, 180)),
                                  (self.bibliothek_effect(d), 'BIBLIOTHEK', (200, 230, 255)),
                                  (self.nachtbus_effect(d), 'NACHTBUS', (170, 230, 255)),
                                  (self.tauschregal_effect(d), 'TAUSCHREGAL', (200, 255, 210)),
                                  (self.chor_effect(d), 'CHOR', (255, 215, 240)),
                                  (self.botennetz_effect(d), 'BOTEN', (170, 255, 230)),
                                  (self.kueche_effect(d), 'KUECHE', (255, 220, 170)),
                                  (self.kleiderkammer_effect(d), 'KLEIDER', (200, 230, 255)),
                                  (self.fotolabor_effect(d), 'FOTOS', (255, 240, 190)),
                                  (self.brandwache_effect(d), 'FEUERWACHE', (255, 190, 150)),
                                  (self.tierstation_effect(d), 'TIERE', (210, 255, 200)),
                                  (self.schlafsaal_effect(d), 'SCHLAFSAAL', (190, 220, 255)),
                                  (self.lastenrad_effect(d), 'LASTENRAD', (170, 255, 210)),
                                  (self.kuehlkette_effect(d), 'MEDIZIN', (180, 240, 255)),
                                  (self.speicher_effect(d), 'NOTSTROM', (255, 240, 170)),
                                  (self.daecher_effect(d), 'DAECHER DICHT', (210, 230, 255)),
                                  (self.rechtsberatung_effect(d), 'RECHTSBERATUNG', (200, 255, 220)),
                                  (self.flurpaten_effect(d), 'FLURPATEN', (255, 225, 180)),
                                  (self.dolmetschen_effect(d), 'SPRECHSTUNDE', (190, 240, 255)),
                                  (self.pflegekreis_effect(d), 'PFLEGEKREIS', (255, 210, 225)),
                                  (self.waschkueche_effect(d), 'WASCHKUECHE', (190, 235, 255)),
                                  (self.mobilitaet_effect(d), 'RAMPEN OFFEN', (200, 255, 225)),
                                  (self.jugendraum_effect(d), 'JUGENDRAUM', (255, 235, 190)),
                                  (self.trauerkreis_effect(d), 'TRAUERKREIS', (255, 220, 190)),
                                  (self.telefonkette_effect(d), 'TELEFONKETTE', (190, 240, 255)),
                                  (self.energieberatung_effect(d), 'ENERGIEBERATUNG', (255, 235, 190)),
                                  (self.kinderbetreuung_effect(d), 'KINDERBETREUUNG', (255, 240, 200)),
                                  (self.schuldnerberatung_effect(d), 'SCHULDNERBERATUNG', (200, 255, 220)),
                                  (self.krisenraum_effect(d), 'KRISENRAUM', (210, 235, 255)),
                                  (self.offline_raum_effect(d), 'OFFLINE-RAUM', (200, 220, 255)),
                                  (self.daten_nachlass_effect(d), 'DATEN-NACHLASS', (230, 210, 255)),
                                  (self.prothesen_werkstatt_effect(d), 'PROTHESEN', (255, 220, 190)),
                                  (self.hebammen_netz_effect(d), 'HEBAMMEN', (255, 230, 200)),
                                  (self.harm_reduction_effect(d), 'SCHUTZRAUM', (190, 255, 220)),
                                  (self.entlassungs_netz_effect(d), 'HEIMKEHR', (210, 235, 255)),
                                  (self.zeitbank_effect(d), 'ZEITBANK', (255, 240, 190)),
                                  (self.begleit_netz_effect(d), 'NIEMAND ALLEIN', (190, 240, 255)),
                                  (self.nachtapotheke_effect(d), 'NACHTAPOTHEKE', (220, 255, 210)),
                                  (self.schattenraeume_effect(d), 'SCHATTENRAEUME', (170, 235, 255)),
                                  (self.stille_alarme_effect(d), 'STILLE ALARME', (255, 245, 180)),
                                  (self.hygiene_depot_effect(d), 'HYGIENE-DEPOT', (255, 220, 240))):
            _v = next((_eff[k] for k in _eff if k not in ('label','gefahr','price_mult','patrol_t','trace_mult','ram_mult','drain_mult','rumor_mult','rast_waerme','quiet_mult','propaganda_decay') and not k.endswith('_bereit')), 50)
            if _v >= 70 or _v <= 20:
                _pos = self._spots((C.T_SIDEWALK, C.T_SNOW), 1, 250, 1100)
                if _pos:
                    ev.signs.append((_pos[0][0], _pos[0][1], _sign, _col))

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

    # ------------------------------------------------------------------ Waerme
    def _waerme_update(self, g, dt):
        season = getattr(g, 'season', 'winter')
        drain = WAERME_DRAIN.get(season, 0.4)
        wt = getattr(g, 'weather', None)
        winfo = getattr(wt, 'STATES', {}).get(getattr(wt, 'state', ''), {}) if wt else {}
        drain *= 1.0 + float(winfo.get('wind', 0)) * 0.9 + float(winfo.get('rain', 0)) * 0.7 + float(winfo.get('storm', 0)) * 1.2
        drain *= getattr(self, 'pulse', PULSE_PHASES[0])['drain']  # Nachtwache kaelter, Schichtwechsel waermer durch Menschen
        drain *= getattr(self, 'front', FRONTS['klar'])['drain']  # Kaltfront zieht, Hitze entlastet
        drain *= soft_mult([self.netz_effect()['drain_mult'], self.fest_effect()['drain_mult'], self.waermestuben_effect()['drain_mult'], self.garten_effect()['drain_mult'], self.wasser_effect()['drain_mult'], self.kueche_effect()['drain_mult'], self.kleiderkammer_effect()['drain_mult'], self.brandwache_effect()['drain_mult'], self.tierstation_effect()['drain_mult'], self.schlafsaal_effect()['drain_mult'], self.speicher_effect()['drain_mult'], self.daecher_effect()['drain_mult'], self.rechtsberatung_effect()['drain_mult'], self.flurpaten_effect()['drain_mult'], self.dolmetschen_effect()['drain_mult'], self.pflegekreis_effect()['drain_mult'], self.waschkueche_effect()['drain_mult'], self.mobilitaet_effect()['drain_mult'], self.jugendraum_effect()['drain_mult'], self.trauerkreis_effect()['drain_mult'], self.telefonkette_effect()['drain_mult'], self.energieberatung_effect()['drain_mult'], self.kinderbetreuung_effect()['drain_mult'], self.schuldnerberatung_effect()['drain_mult'], self.krisenraum_effect()['drain_mult'], self.offline_raum_effect()['drain_mult'], self.daten_nachlass_effect()['drain_mult'], self.prothesen_werkstatt_effect()['drain_mult'], self.hebammen_netz_effect()['drain_mult'], self.harm_reduction_effect()['drain_mult'], self.entlassungs_netz_effect()['drain_mult'], self.zeitbank_effect()['drain_mult'], self.begleit_netz_effect()['drain_mult'], self.nachtapotheke_effect()['drain_mult'], self.schattenraeume_effect()['drain_mult'], self.stille_alarme_effect()['drain_mult'], self.hygiene_depot_effect()['drain_mult']], 1.8)  # dunkles Netz/Trauer kaelter, Fest/Stuben waermer
        if getattr(g, 'indoor', False):
            drain = -1.6  # im Tower/Innen: langsam aufwaermen, aber N.I.K.O.L.A.U.S. zaehlt mit (News)
        rumor, ruf = self.rumor(), self.district_mem()['ruf']
        tee_offen = rumor > -2.5 and ruf > -3  # Angst schliesst Tee-Staende
        for pl in g.players:
            v = float(getattr(pl, 'waerme', 82.0))
            quelle = ''
            rate = -drain
            route = self.route_effect()
            if any(math.hypot(pl.x - x, pl.y - y) < 150 for x, y in self.quiet_spots):
                # Blockierte Versorgung: stille Orte sind Nachbarschaftshilfe, staerker.
                rate, quelle = (5.2 if route['art'] == 'blockiert' else 4.2), 'Tee-Automat'
            elif tee_offen and any(math.hypot(pl.x - x, pl.y - y) < 170 for x, y, _c, _n in self.markets):
                rate, quelle = (3.0 + max(0.0, rumor) * 0.35) * route['tee_mult'] * self.netz_effect()['tee_mult'] * self.waermestuben_effect()['tee_mult'] * self.garten_effect()['tee_mult'] * self.wasser_effect()['tee_mult'], 'Markt-Tee'
            elif any(f.get('cleared') and math.hypot(pl.x - f['x'], pl.y - f['y']) < 260
                     for f in getattr(getattr(g, 'events', None), 'fortresses', [])):
                rate, quelle = 2.4, 'befreite Festung'
            # Brudernaehe waermt echt: zusammen ist man weniger allein in der Kaelte
            others = [q for q in g.players if q is not pl and not getattr(q, 'downed', False)]
            if others and min(math.hypot(pl.x - q.x, pl.y - q.y) for q in others) < 130:
                rate += 0.85
                quelle = quelle or 'Brudernaehe'
            if getattr(pl, 'buff_wine', 0) > 0:
                rate += 1.1  # Gluehwein: waermt, wackelt dafuer schon im Zielen
            if getattr(pl, 'downed', False):
                rate = min(rate, -0.8)  # am Boden kuehlt man aus - Rettung wird dringender
            alt = waerme_stufe(v)
            v = max(0.0, min(100.0, v + rate * dt))
            pl.waerme = v
            pl.waerme_rate = rate          # HUD-Trend/Prognose aus derselben Rechnung
            pl.waerme_quelle = quelle if rate > 0 else ''
            pl.waerme_mult, pl.waerme_cdr = waerme_mult(v)
            neu = waerme_stufe(v)
            if neu in ('kalt', 'erfroren'):
                pl._waerme_war_kalt = True
            if neu != alt:
                key = (id(pl), neu)
                if neu in ('kalt', 'erfroren') and key not in self.waerme_told:
                    self.waerme_told.add(key)
                    g.toast('%s: %s. %s' % (getattr(pl, 'name', 'Bruder'),
                            'erfroren - Tempo und Fähigkeit leiden' if neu == 'erfroren' else 'kalt',
                            'Tee-Ort, Markt oder Brudernaehe waermt.' if tee_offen else 'Tee-Stände sind aus Angst zu - Festung oder Innenraum waermt.'),
                            (150, 210, 255))
                elif neu == 'warm' and getattr(pl, '_waerme_war_kalt', False):
                    pl._waerme_war_kalt = False
                    g.toast('%s ist wieder warm%s. Fähigkeit lädt schneller.' % (getattr(pl, 'name', 'Bruder'),
                            (' (' + quelle + ')') if quelle else ''), (255, 205, 150))
                    self.waerme_told.discard((id(pl), 'kalt')); self.waerme_told.discard((id(pl), 'erfroren'))
            if quelle and rate > 0:
                self.waerme_quelle = quelle

    # ------------------------------------------------------------------ Update
    def _warmth(self, g, dt):
        """Waerme als Ressource und Fluch: Kälte zehrt langsam, warme Orte und
        Bruder-Naehe geben sie zurueck. Warm = Faehigkeiten laden schneller und
        stille Momente heilen; kalt = etwas langsamer, nie unfair (W-09/W-10).
        Sommer dreht es um: Hitze zehrt, Schatten/Markt kuehlen."""
        season = getattr(g, 'season', 'winter')
        indoor = bool(getattr(g, 'indoor', False))
        base = {'winter': -0.55, 'autumn': -0.35, 'spring': -0.15, 'summer': -0.30}.get(season, -0.4)
        if indoor:
            base = 1.1 if season != 'summer' else 0.4
        wt = getattr(g, 'weather', None)
        if wt is not None and not indoor:
            base -= 0.35 * float(getattr(wt, 'cur', {}).get('storm', 0))
            base -= 0.20 * float(getattr(wt, 'cur', {}).get('rain', 0))
        players = [p for p in getattr(g, 'players', []) if not getattr(p, 'downed', False)]
        near_warm = False
        for p in players:
            for (x, y) in self.quiet_spots:
                if math.hypot(p.x - x, p.y - y) < 190:
                    near_warm = True
            for (x, y, _c, _n) in self.markets:
                if math.hypot(p.x - x, p.y - y) < 230:
                    near_warm = True
        # Begehbare Gebaeude wirken: Zuhause/Bar/Laden waermen, Klinik heilt langsam,
        # Bar verbreitet Geruechte, Laden zeigt Preise (einmal je Raumart/Ebene gesagt).
        wld = getattr(g, 'world', None)
        if wld is not None and hasattr(wld, 'room_px'):
            for p in players:
                room = wld.room_px(p.x, p.y)
                if not room: continue
                kind = room.get('kind', '')
                if kind in ('home', 'bar', 'shop', 'clinic'):
                    near_warm = True
                if kind == 'clinic' and p.hp < p.maxhp:
                    kk = self.klinik_effect()['klinik']
                    p.hp = min(p.maxhp, p.hp + dt * 0.7 * (1.6 if kk >= 70 else 0.6 if kk <= 20 else 1.0))
                if kind not in self.room_told and kind in ('home', 'bar', 'shop', 'clinic', 'vault', 'hideout'):
                    self.room_told.add(kind)
                    msg = {'home': 'Begehbar: Zuhause. Warm, sicher, kurz durchatmen.',
                           'bar': 'Begehbar: Bar. Wärme und Gerüchte an der Theke.',
                           'shop': 'Begehbar: Laden. Preise reagieren auf Ruf und Gerücht.',
                           'clinic': 'Begehbar: Klinik. Langsame Heilung, solange ihr drinnen bleibt.',
                           'vault': 'Begehbar: Tresorraum. Kalt, wertvoll, alarmiert.',
                           'hideout': 'Begehbar: Versteck. Deckung, aber Gang-Gebiet.'}[kind]
                    g.toast(msg, (200, 230, 255))
                    if kind == 'bar':
                        dm = self.district_mem()
                        dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) * 1.1))
                        save_memory(self.mem)
        if near_warm:
            base += 2.6
        if len(players) >= 2 and math.hypot(players[0].x - players[1].x, players[0].y - players[1].y) < 300:
            base += 0.45  # Brueder waermen einander: zusammen bleiben lohnt sich
        if base < 0 and 'frost' in getattr(g, 'direktor_traits', []): base *= 0.6
        self.warmth = max(0.0, min(100.0, self.warmth + base * dt))
        band = 'warm' if self.warmth >= 70 else 'kuehl' if self.warmth >= 35 else 'kalt'
        if band != self.warm_band:
            self.warm_band = band
            if band == 'kalt':
                g.toast('Wärme gefährlich niedrig: Markt, Klinik oder Tee-Automat (WÄRME-Schild) suchen. Ihr werdet langsamer.', (255, 170, 130))
            elif band == 'warm':
                g.toast('Wärme sicher: trockene Handschuhe, Fähigkeiten laden schneller.', (255, 220, 170))
        if self.warmth <= 35 and wt is not None:
            wt.move_mult *= 0.94
            wt.noise_mult *= 1.05  # Zittern ist hoerbar
        if self.warmth >= 70:
            for p in players:
                if getattr(p, 'acd', 0) > 0:
                    p.acd = max(0.0, p.acd - dt * 0.35)
        # Stiller Moment: beide (oder Solo einer) 3 s am Waerme-Ort, ohne Fahndung.
        ev = getattr(g, 'events', None)
        stars = int(getattr(ev, 'stars', 0)) if ev is not None else 0
        spot = None
        for i, (x, y) in enumerate(self.quiet_spots):
            if i not in self.quiet_used and players and all(math.hypot(p.x - x, p.y - y) < 170 for p in players):
                spot = i
        if spot is not None and stars == 0:
            self.quiet_hold += dt
            if self.quiet_hold >= 3.0:
                self.quiet_used.add(spot)
                self.quiet_hold = 0.0
                self.quiet_moments += 1
                self.warmth = min(100.0, self.warmth + (38.0 if 'frost' in getattr(g, 'direktor_traits', []) else 25.0))
                heal = (0.16 if self.route_effect()['art'] == 'blockiert' else 0.12) * (1.5 if self.fest_effect()['art'] == 'trauer' else 1.0) * soft_mult([self.klinik_effect()['quiet_mult'], self.garten_effect()['quiet_mult'], self.archiv_effect()['quiet_mult'], self.wasser_effect()['quiet_mult'], self.schulweg_effect()['quiet_mult'], self.bibliothek_effect()['quiet_mult'], self.nachtbus_effect()['quiet_mult'], self.tauschregal_effect()['quiet_mult'], self.chor_effect()['quiet_mult'], self.botennetz_effect()['quiet_mult'], self.kueche_effect()['quiet_mult'], self.kleiderkammer_effect()['quiet_mult'], self.fotolabor_effect()['quiet_mult'], self.brandwache_effect()['quiet_mult'], self.tierstation_effect()['quiet_mult'], self.schlafsaal_effect()['quiet_mult'], self.lastenrad_effect()['quiet_mult'], self.kuehlkette_effect()['quiet_mult'], self.speicher_effect()['quiet_mult'], self.daecher_effect()['quiet_mult'], self.rechtsberatung_effect()['quiet_mult'], self.flurpaten_effect()['quiet_mult'], self.dolmetschen_effect()['quiet_mult'], self.pflegekreis_effect()['quiet_mult'], self.waschkueche_effect()['quiet_mult'], self.mobilitaet_effect()['quiet_mult'], self.jugendraum_effect()['quiet_mult'], self.trauerkreis_effect()['quiet_mult'], self.telefonkette_effect()['quiet_mult'], self.energieberatung_effect()['quiet_mult'], self.kinderbetreuung_effect()['quiet_mult'], self.schuldnerberatung_effect()['quiet_mult'], self.krisenraum_effect()['quiet_mult'], self.offline_raum_effect()['quiet_mult'], self.daten_nachlass_effect()['quiet_mult'], self.prothesen_werkstatt_effect()['quiet_mult'], self.hebammen_netz_effect()['quiet_mult'], self.harm_reduction_effect()['quiet_mult'], self.entlassungs_netz_effect()['quiet_mult'], self.zeitbank_effect()['quiet_mult'], self.begleit_netz_effect()['quiet_mult'], self.nachtapotheke_effect()['quiet_mult'], self.schattenraeume_effect()['quiet_mult'], self.stille_alarme_effect()['quiet_mult'], self.hygiene_depot_effect()['quiet_mult']], 2.0)  # Trauer/Klinik: stille Momente zaehlen mehr
                if self.fest_effect()['art'] == 'trauer' and self.radio_effect()['effektiv'] >= 70:
                    heal *= 1.2  # Piratenradio spielt Gedenklieder: Trauer wird geteilt
                for p in players:
                    p.hp = min(p.maxhp, p.hp + p.maxhp * heal)
                extra = ''
                if self.archiv_effect()['archiv'] >= 70:
                    _dmq = self.district_mem()
                    _dmq['namen'] = int(_dmq.get('namen', 0)) + 1
                    extra += ' Ein Name wird laut gesagt und bewahrt.'
                if self.schuld() < 0:
                    dm0 = self.district_mem()
                    dm0['stadt_schuld'] = min(0, int(dm0.get('stadt_schuld', 0)) + 1)
                    extra = ' Stadt-Schuld ein Stück abgetragen.'
                g.toast(random.choice(QUIET_LINES) + ' (+Wärme, +Leben)' + extra, (255, 225, 180))
                dm = self.district_mem()
                dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) + 0.2))
                self.mem['tower_blick'] = max(0, int(self.mem.get('tower_blick', 30)) - 2)  # still = unsichtbarer
                save_memory(self.mem)
        else:
            self.quiet_hold = 0.0

    # ------------------------------------------------------------------ Brueder + Feinde-Alltag
    def brother_line(self, g):
        """Kontext-Dialog statt Zufallsspruch: Zustand entscheidet, wer was sagt.
        Prioritaet: Gefahr > Koerper > Waerme > Stadt > Jahreszeit. Jede Lage
        einmal je Ebene (brother_seen), damit es Herz ist und kein Spam (W-10)."""
        ps = [p for p in getattr(g, 'players', [])]
        if not ps:
            return None
        ev = getattr(g, 'events', None)
        stars = int(getattr(ev, 'stars', 0)) if ev is not None else 0
        a = ps[0]; b = ps[1] if len(ps) > 1 else None
        an, bn = getattr(a, 'name', 'Bruder'), getattr(b, 'name', 'Bruder') if b else ''
        rumor, ruf = self.rumor(), self.district_mem()['ruf']
        season = getattr(g, 'season', 'winter')
        ident = FLOOR_IDENTITY.get(int(getattr(g, 'floor', 1)), ('', '', ''))
        cases = []
        if b and (a.downed or b.downed):
            down, up = (a, b) if a.downed else (b, a)
            cases.append(('downed', up.name, 'Bleib bei mir, %s. Atmen. Ich bin da.' % down.name))
        if min(p.hp / max(1.0, p.maxhp) for p in ps) < 0.3:
            hurt = min(ps, key=lambda p: p.hp / max(1.0, p.maxhp))
            other = b if hurt is a else a
            cases.append(('hurt', getattr(other, 'name', an), 'Du blutest, %s. Klinik oder Medkit, keine Diskussion.' % hurt.name))
        if stars >= 4:
            cases.append(('stars', an, 'Großfahndung. Keine Heldentaten, %s. Schatten und Geduld.' % (bn or 'Bruder')))
        if min(float(getattr(p, 'waerme', 80)) for p in ps) < 18:
            cases.append(('cold', bn or an, 'Meine Hände zittern. Tee, Markt, irgendwas Warmes. Jetzt.'))
        if b and math.hypot(a.x - b.x, a.y - b.y) > 700:
            cases.append(('far', an, '%s? Du bist zu weit weg. Zusammen, wie immer.' % bn))
        if rumor >= 3:
            cases.append(('rumor_pos', bn or an, 'Die Leute grüßen uns. Fühlt sich ungewohnt an. Gut ungewohnt.'))
        if rumor <= -3:
            cases.append(('rumor_neg', an, 'Sie haben Angst vor uns. Das war nicht der Plan, %s.' % (bn or 'Bruder')))
        if ruf >= 3:
            cases.append(('ruf', bn or an, 'Dieses Viertel würde uns verstecken. Das vergesse ich nicht.'))
        route = self.route_effect()
        if route['art'] == 'blockiert':
            cases.append(('route_blockiert', an, 'Keine Versorgung hier. Stille Orte und Nachbarn, %s. Mehr bleibt nicht.' % (bn or 'Bruder')))
        elif route['art'] == 'schmuggel':
            cases.append(('route_schmuggel', bn or an, 'Sie schmuggeln Tee für uns. Das vergesse ich nicht.'))
        elif route['art'] in ('offen', 'hilfe'):
            cases.append(('route_offen', bn or an, 'Die Wege sind offen. Die Stadt atmet wieder.'))
        if self.schuld() <= -3:
            cases.append(('schuld', an, 'Wir schulden diesem Viertel was. Zahlen wir es mit Taten zurück.'))
        vsp = self.versprechen()
        if vsp['art']:
            cases.append(('versprechen', bn or an, 'Versprechen an %s bis Ebene %d. Wir halten Wort, %s.'
                          % (vsp['gesicht'], vsp['frist'], bn or 'Bruder')))
        if self.netz_effect()['netz'] <= 20:
            cases.append(('netz_dunkel', an, 'Hier ist fast alles dunkel. Der Tower nimmt den Strom, wir bringen ihn zurück.'))
        if self.propaganda_effect()['propaganda'] >= 70:
            cases.append(('propaganda', bn or an, 'Tower-News lügt über uns. Taten sind lauter, wenn wir sie richtig machen.'))
        projekt = self.projekt_effect()
        if projekt['art'] and projekt['fortschritt'] >= 50:
            cases.append(('projekt', bn or an, '%s ist halb fertig. Die Leute bauen mit, %s. Das ist mehr als ein Kampf.'
                          % (projekt['title'], bn or 'Bruder')))
        warn = self.warnnetz_effect()
        if warn['verrat']:
            cases.append(('verrat', an, 'Jemand hier hat Angst genug, uns zu verraten. Kein Vorwurf. Nur Vorsicht.'))
        elif warn['stark']:
            cases.append(('warnnetz', bn or an, 'Die Gesichter hier warnen uns. Freunde sind die beste Tarnung.'))
        if self.tower_effect()['tower_blick'] >= 75:
            cases.append(('tower_blick', an, 'Der Tower schaut direkt auf uns. Still werden, %s. Oder so laut helfen, dass es sich lohnt.' % (bn or 'Bruder')))
        fest = self.fest_effect()
        if fest['art'] == 'fest':
            cases.append(('fest', bn or an, 'Ein Straßenfest, %s. Dafür kämpfen wir. Nicht für den Tower.' % (bn or 'Bruder')))
        elif fest['art'] == 'trauer':
            cases.append(('trauer', an, 'Trauer im Viertel. Leise sein, helfen, wo es geht.'))
        if self.zuflucht_effect()['vorrat'] >= 3:
            cases.append(('zuflucht', bn or an, 'Die Nachbarn haben Vorräte versteckt. Wir sind nicht allein.'))
        if self.werkstatt_effect()['werkstatt'] <= 20:
            cases.append(('werkstatt', an, 'Werkstätten vernagelt. Ohne Teile wird alles schwerer.'))
        klinik = self.klinik_effect()
        if klinik['untergrund']:
            cases.append(('klinik_untergrund', bn or an, 'Die Klinik versteckt sich vor dem Tower. Leise klopfen, %s.' % (bn or 'Bruder')))
        elif klinik['klinik'] >= 70:
            cases.append(('klinik', bn or an, 'Die Sanis hier kennen uns. Das ist ein gutes Zeichen, %s.' % (bn or 'Bruder')))
        elif klinik['klinik'] <= 20:
            cases.append(('klinik_knapp', an, 'Kaum Medizin hier. Verletzungen zählen doppelt. Vorsichtig.'))
        radio = self.radio_effect()
        if radio['gestoert']:
            cases.append(('radio_gestoert', an, 'Der Tower stört die Sender. Er hat Angst vor der Wahrheit.'))
        elif radio['effektiv'] >= 70:
            cases.append(('radio', bn or an, 'Hörst du das? Piratenradio erzählt unsere Geschichte. Richtig herum.'))
        stuben = self.waermestuben_effect()
        if stuben['gefahr']:
            cases.append(('stuben_gefahr', an, 'Der Tower sucht offene Öfen. Freunde müssen die Stuben verstecken.'))
        elif stuben['waermestuben'] >= 70:
            cases.append(('stuben', bn or an, 'Überall Holzöfen. Die Stadt wärmt sich selbst, %s.' % (bn or 'Bruder')))
        garten = self.garten_effect()
        if garten['ernte_bereit']:
            cases.append(('garten_ernte', bn or an, 'Die Ernte ist bereit, %s. Essen, das der Tower nicht verteilt. Das ist Freiheit.' % (bn or 'Bruder')))
        elif garten['garten'] >= 70:
            cases.append(('garten', bn or an, 'Grüne Dächer im Neon. Die Stadt pflanzt Zukunft, %s.' % (bn or 'Bruder')))
        elif garten['garten'] <= 20:
            cases.append(('garten_kaputt', an, 'Zertrampelte Beete. Wer Zukunft zerstört, kämpft gegen Kinder, die noch nicht geboren sind.'))
        elif garten['saatgut'] == 0:
            cases.append(('saatgut', an, 'Kein Saatgut mehr hier. Ohne Samen kein nächstes Jahr.'))
        archiv = self.archiv_effect()
        if archiv['gefahr']:
            cases.append(('archiv_gefahr', an, 'Der Tower sucht das Archiv. Die Namen müssen versteckt bleiben, %s.' % (bn or 'Bruder')))
        elif archiv['sendebereit']:
            cases.append(('archiv_sendung', bn or an, 'Genug neue Namen fürs Piratenradio. Die Stadt soll sie hören, %s.' % (bn or 'Bruder')))
        elif archiv['archiv'] >= 70:
            cases.append(('archiv', bn or an, 'Die Namen bleiben. Dafür kämpfen wir auch, %s. Gegen das Löschen.' % (bn or 'Bruder')))
        elif archiv['archiv'] <= 20:
            cases.append(('archiv_kaputt', an, 'Verbrannte Akten überall. Der Tower lügt, weil niemand widersprechen kann. Noch nicht.'))
        wasser = self.wasser_effect()
        if wasser['gefahr']:
            cases.append(('wasser_gefahr', an, 'Der Tower sucht offene Pumpen, %s. Wasser verstecken wie Freunde.' % (bn or 'Bruder')))
        elif wasser['wasser'] >= 70:
            cases.append(('wasser', bn or an, 'Brunnen laufen. Tee, Klinik, Gärten - Wasser ist Leben, %s.' % (bn or 'Bruder')))
        elif wasser['wasser'] <= 20:
            cases.append(('wasser_knapp', an, 'Trockene Hähne überall. Wer Wasser rationiert, rationiert Leben.'))
        schulweg = self.schulweg_effect()
        if schulweg['gefahr']:
            cases.append(('schulweg_gefahr', an, 'Sie wollen Kinder einschüchtern, %s. Nicht mit uns.' % (bn or 'Bruder')))
        elif schulweg['schulweg'] >= 70:
            cases.append(('schulweg', bn or an, 'Kinder lachen auf dem Schulweg. Dafür, %s. Genau dafür.' % (bn or 'Bruder')))
        elif schulweg['schulweg'] <= 20:
            cases.append(('schulweg_leer', an, 'Kein Kind auf der Straße. Das ist die lauteste Angst.'))
        bibliothek = self.bibliothek_effect()
        if bibliothek['gefahr']:
            cases.append(('biblio_gefahr', an, 'Der Tower sucht die Bibliothek. Bücher verstecken, %s.' % (bn or 'Bruder')))
        elif bibliothek['lesekreis_bereit']:
            cases.append(('lesekreis', bn or an, 'Genug Bücher für einen Lesekreis. Wissen ist auch eine Waffe, %s. Eine gute.' % (bn or 'Bruder')))
        elif bibliothek['bibliothek'] >= 70:
            cases.append(('bibliothek', bn or an, 'Offene Bibliothek im Neon. Die Stadt liest sich frei, %s.' % (bn or 'Bruder')))
        elif bibliothek['bibliothek'] <= 20:
            cases.append(('biblio_kaputt', an, 'Verbrannte Regale. Wer Bücher verbrennt, fürchtet Leser.'))
        nachtbus = self.nachtbus_effect()
        if nachtbus['gefahr']:
            cases.append(('bus_gefahr', an, 'Der Tower kontrolliert Haltestellen, %s. Busse verstecken wie Freunde.' % (bn or 'Bruder')))
        elif nachtbus['fahrt_bereit']:
            cases.append(('nachtfahrt', bn or an, 'Genug Fahrkarten für eine Nachtfahrt durch die Not, %s.' % (bn or 'Bruder')))
        elif nachtbus['nachtbus'] >= 70:
            cases.append(('nachtbus', bn or an, 'Busse fahren wieder. Mobilität ist Freiheit, %s.' % (bn or 'Bruder')))
        elif nachtbus['nachtbus'] <= 20:
            cases.append(('bus_kaputt', an, 'Keine Busse mehr. Wer Wege schließt, schließt Leben.'))
        tauschregal = self.tauschregal_effect()
        if tauschregal['gefahr']:
            cases.append(('regal_gefahr', an, 'Der Tower sucht das Tauschregal. Regale verstecken, %s.' % (bn or 'Bruder')))
        elif tauschregal['ausleihe_bereit']:
            cases.append(('ausleihe', bn or an, 'Genug Werkzeug zum Ausleihen. Das Viertel baut selbst, %s.' % (bn or 'Bruder')))
        elif tauschregal['tauschregal'] >= 70:
            cases.append(('tauschregal', bn or an, 'Teilen statt Kaufen. So sieht Zukunft aus, %s.' % (bn or 'Bruder')))
        elif tauschregal['tauschregal'] <= 20:
            cases.append(('regal_kaputt', an, 'Leere Regale. Plündern ist auch eine Politik. Eine schlechte.'))
        chor = self.chor_effect()
        if chor['gefahr']:
            cases.append(('chor_gefahr', an, 'Sie wollen den Chor verbieten, %s. Singen ist kein Verbrechen.' % (bn or 'Bruder')))
        elif chor['konzert_bereit']:
            cases.append(('konzert', bn or an, 'Genug Lieder für ein Konzert. Die Stadt soll sich hören, %s.' % (bn or 'Bruder')))
        elif chor['chor'] >= 70:
            cases.append(('chor', bn or an, 'Der Chor singt im Neon. Dafür, %s. Auch dafür.' % (bn or 'Bruder')))
        elif chor['chor'] <= 20:
            cases.append(('chor_kaputt', an, 'Kein Singen mehr, nur Bildschirme. Das ändern wir.'))
        botennetz = self.botennetz_effect()
        if botennetz['gefahr']:
            cases.append(('boten_gefahr', an, 'Der Tower kontrolliert Boten-Taschen, %s. Routen verstecken.' % (bn or 'Bruder')))
        elif botennetz['lieferung_bereit']:
            cases.append(('lieferung', bn or an, 'Genug Pakete für eine Lieferung durch die Not, %s.' % (bn or 'Bruder')))
        elif botennetz['botennetz'] >= 70:
            cases.append(('botennetz', bn or an, 'Boten fahren durch Hintergassen. Schneller als Tower-Post, %s.' % (bn or 'Bruder')))
        elif botennetz['botennetz'] <= 20:
            cases.append(('boten_kaputt', an, 'Keine Boten mehr. Wer Wege jagt, jagt Hilfe.'))
        kueche = self.kueche_effect()
        if kueche['gefahr']:
            cases.append(('kueche_gefahr', an, 'Sie nennen Suppe eine Versammlung, %s. Töpfe verstecken.' % (bn or 'Bruder')))
        elif kueche['essen_bereit']:
            cases.append(('gemeinsames_essen', bn or an, 'Genug Mahlzeiten für ein gemeinsames Essen, %s. Niemand isst allein.' % (bn or 'Bruder')))
        elif kueche['kueche'] >= 70:
            cases.append(('kueche', bn or an, 'Die Küche kocht für alle. Dafür, %s. Auch dafür.' % (bn or 'Bruder')))
        elif kueche['kueche'] <= 20:
            cases.append(('kueche_kaputt', an, 'Kalte Küche, leerer Magen. Hunger ist Politik. Eine schlechte.'))
        kleiderkammer = self.kleiderkammer_effect()
        if kleiderkammer['gefahr']:
            cases.append(('kammer_gefahr', an, 'Der Tower nimmt Mäntel, %s. Kammer verstecken.' % (bn or 'Bruder')))
        elif kleiderkammer['ausgabe_bereit']:
            cases.append(('maentel_ausgabe', bn or an, 'Genug Mäntel für eine Ausgabe, %s. Wärme zum Anziehen.' % (bn or 'Bruder')))
        elif kleiderkammer['kleiderkammer'] >= 70:
            cases.append(('kleiderkammer', bn or an, 'Regale voll Mäntel. Niemand friert allein, %s.' % (bn or 'Bruder')))
        elif kleiderkammer['kleiderkammer'] <= 20:
            cases.append(('kammer_kaputt', an, 'Leere Kleiderkammer. Kälte hat hier Namen und Gesichter.'))
        fotolabor = self.fotolabor_effect()
        if fotolabor['gefahr']:
            cases.append(('foto_gefahr', an, 'Der Tower will die Filme, %s. Dunkelkammer verstecken.' % (bn or 'Bruder')))
        elif fotolabor['ausstellung_bereit']:
            cases.append(('beweis_ausstellung', bn or an, 'Genug Beweisfotos für eine Ausstellung, %s. Bilder lügen nicht.' % (bn or 'Bruder')))
        elif fotolabor['fotolabor'] >= 70:
            cases.append(('fotolabor', bn or an, 'Die Dunkelkammer ist offen. Wahrheit hat Gesichter, %s.' % (bn or 'Bruder')))
        elif fotolabor['fotolabor'] <= 20:
            cases.append(('foto_kaputt', an, 'Verbrannte Filme. Tower-Lügen haben leichtes Spiel.'))
        brandwache = self.brandwache_effect()
        if brandwache['gefahr']:
            cases.append(('wache_gefahr', an, 'Sie nennen Eimer eine Miliz, %s. Depots verstecken.' % (bn or 'Bruder')))
        elif brandwache['einsatz_bereit']:
            cases.append(('brand_einsatz', bn or an, 'Genug Löschmittel für einen Einsatz, %s. Eimerkette bereit.' % (bn or 'Bruder')))
        elif brandwache['brandwache'] >= 70:
            cases.append(('brandwache', bn or an, 'Die Brandwache steht. Feuer hat Gegner, %s.' % (bn or 'Bruder')))
        elif brandwache['brandwache'] <= 20:
            cases.append(('wache_kaputt', an, 'Keine Brandwache. Stuben und Archive brennen zuerst.'))
        tierstation = self.tierstation_effect()
        if tierstation['gefahr']:
            cases.append(('tier_gefahr', an, 'Der Tower räumt Tiere von der Straße, %s. Station verstecken.' % (bn or 'Bruder')))
        elif tierstation['vermittlung_bereit']:
            cases.append(('tier_vermittlung', bn or an, 'Genug Tiere für eine Vermittlung, %s. Hoffnung hat Pfoten.' % (bn or 'Bruder')))
        elif tierstation['tierstation'] >= 70:
            cases.append(('tierstation', bn or an, 'Die Tierstation ist offen. Tiere warnen uns, %s.' % (bn or 'Bruder')))
        elif tierstation['tierstation'] <= 20:
            cases.append(('tier_kaputt', an, 'Leere Straßen, keine Tiere. Der Tower war hier.'))
        schlafsaal = self.schlafsaal_effect()
        if schlafsaal['gefahr']:
            cases.append(('saal_gefahr', an, 'Der Tower räumt den Schlafsaal, %s. Betten verstecken.' % (bn or 'Bruder')))
        elif schlafsaal['nacht_bereit']:
            cases.append(('betten_nacht', bn or an, 'Genug Betten für eine Nacht für alle, %s. Niemand draussen.' % (bn or 'Bruder')))
        elif schlafsaal['schlafsaal'] >= 70:
            cases.append(('schlafsaal', bn or an, 'Der Schlafsaal ist offen. Schlaf ist Widerstand, %s.' % (bn or 'Bruder')))
        elif schlafsaal['schlafsaal'] <= 20:
            cases.append(('saal_kaputt', an, 'Geräumter Schlafsaal. Menschen draussen in der Kälte.'))
        lastenrad = self.lastenrad_effect()
        if lastenrad['gefahr']:
            cases.append(('rad_gefahr', an, 'Sie beschlagnahmen Lastenräder, %s. Flotte verstecken.' % (bn or 'Bruder')))
        elif lastenrad['fahrt_bereit']:
            cases.append(('lasten_fahrt', bn or an, 'Genug Räder für eine Lasten-Fahrt, %s. Hilfe rollt.' % (bn or 'Bruder')))
        elif lastenrad['lastenrad'] >= 70:
            cases.append(('lastenrad', bn or an, 'Die Lastenrad-Flotte rollt. Schwere Hilfe ohne Motor, %s.' % (bn or 'Bruder')))
        elif lastenrad['lastenrad'] <= 20:
            cases.append(('rad_kaputt', an, 'Keine Lastenräder. Lasten bleiben liegen, Menschen auch.'))
        kuehlkette = self.kuehlkette_effect()
        if kuehlkette['gefahr']:
            cases.append(('medizin_gefahr', an, 'Der Tower rationiert Medizin, %s. Kühlboxen verstecken.' % (bn or 'Bruder')))
        elif kuehlkette['ausgabe_bereit']:
            cases.append(('medizin_ausgabe', bn or an, 'Genug Medizin für eine Ausgabe, %s. Kühlboxen öffnen.' % (bn or 'Bruder')))
        elif kuehlkette['kuehlkette'] >= 70:
            cases.append(('kuehlkette', bn or an, 'Die Kühlkette hält. Medizin kommt kalt an, %s.' % (bn or 'Bruder')))
        elif kuehlkette['kuehlkette'] <= 20:
            cases.append(('kette_kaputt', an, 'Gerissene Kühlkette. Medizin wird warm, Menschen werden krank.'))
        for _feld, _eff, _bereit, _gut, _schlecht, _gefahr in (
                ('speicher', self.speicher_effect(), 'nacht_bereit', 'Die Akkus halten die Fenster hell, %s. Licht ist Widerstand.', 'Leere Speicher. Der Tower rationiert sogar Licht.', 'Sie beschlagnahmen Akkus, %s. Notstrom verstecken.'),
                ('daecher', self.daecher_effect(), 'wochenende_bereit', 'Genug Material für ein Dach-Wochenende, %s. Wohnen bleibt.', 'Offene Dächer, Eimer in Fluren. Wohnen ist kein Luxus.', 'Sie verbieten Dach-Reparaturen, %s. Leitern verstecken.'),
                ('rechtsberatung', self.rechtsberatung_effect(), 'fall_bereit', 'Genug Fälle für einen gewonnenen Prozess, %s. Recht statt Rache.', 'Geschlossene Beratung, Briefe ohne Antwort. Das ändern wir.', 'Sie schließen die Rechtsberatung, %s. Ordner verstecken.'),
                ('flurpaten', self.flurpaten_effect(), 'runde_bereit', 'Genug Schlüssel für eine Schlüsselrunde, %s. Höfe offen.', 'Vertriebene Flurpaten, dunkle Flure. Das ändern wir.', 'Sie nehmen Schlüssel ab, %s. Paten verstecken.'),
                ('dolmetschen', self.dolmetschen_effect(), 'sprechstunde_bereit', 'Genug Sprachen für eine Sprechstunde, %s. Verstehen ist Macht.', 'Geschlossene Sprechstunde, Briefe ohne Antwort. Das ändern wir.', 'Sie verbieten die Sprechstunde, %s. Sprachen verstecken.'),
                ('pflegekreis', self.pflegekreis_effect(), 'besuchsrunde_bereit', 'Genug Besuche für eine Besuchsrunde, %s. Niemand bleibt allein.', 'Vertriebener Pflegekreis, geschlossene Türen. Das ändern wir.', 'Sie verbieten Besuche, %s. Pflegekreis verstecken.'),
                ('waschkueche', self.waschkueche_effect(), 'waschtag_bereit', 'Genug Seife für einen Waschtag, %s. Sauberkeit ist Würde.', 'Geschlossene Waschküche, rationierte Seife. Das ändern wir.', 'Sie rationieren Seife, %s. Waschküche verstecken.'),
                ('mobilitaet', self.mobilitaet_effect(), 'reparaturtag_bereit', 'Genug Teile für einen Reparaturtag, %s. Rampen offen.', 'Geschlossene Mobilitäts-Werkstatt, beschlagnahmte Hilfsmittel. Das ändern wir.', 'Sie beschlagnahmen Hilfsmittel, %s. Werkstatt verstecken.'),
                ('jugendraum', self.jugendraum_effect(), 'spielenachmittag_bereit', 'Genug Spiele für einen Spielenachmittag, %s. Kein Kind wird Rekrut.', 'Geschlossener Jugendraum, versteckte Spiele. Das ändern wir.', 'Sie schließen den Jugendraum, %s. Spiele verstecken.'),
                ('trauerkreis', self.trauerkreis_effect(), 'abschied_bereit', 'Genug Kerzen für eine Abschiedsrunde, %s. Namen bleiben.', 'Verbotener Trauerkreis, versteckte Kerzen. Das ändern wir.', 'Sie verbieten den Abschied, %s. Kerzen verstecken.'),
                ('telefonkette', self.telefonkette_effect(), 'anrufrunde_bereit', 'Genug Anrufe für eine Anrufrunde, %s. Alle antworten.', 'Zerschlagene Telefonkette, versteckte Nummern. Das ändern wir.', 'Sie zerschlagen die Telefonkette, %s. Nummern verstecken.'),
                ('energieberatung', self.energieberatung_effect(), 'daemmtag_bereit', 'Genug Dämmung für einen Dämmtag, %s. Fenster warm.', 'Geschlossene Energieberatung, versteckte Pläne. Das ändern wir.', 'Sie schließen die Energieberatung, %s. Pläne verstecken.'),
                ('kinderbetreuung', self.kinderbetreuung_effect(), 'betreuungstag_bereit', 'Genug Plätze für einen Betreuungstag, %s. Eltern atmen durch.', 'Geschlossene Kinderbetreuung, versteckte Plätze. Das ändern wir.', 'Sie schließen die Betreuung, %s. Plätze verstecken.'),
                ('schuldnerberatung', self.schuldnerberatung_effect(), 'befreiungstag_bereit', 'Genug Pläne für einen Befreiungstag, %s. Forderungen streichen.', 'Geschlossene Schuldnerberatung, versteckte Briefe. Das ändern wir.', 'Sie schließen die Schuldnerberatung, %s. Briefe verstecken.'),
                ('krisenraum', self.krisenraum_effect(), 'krisennacht_bereit', 'Genug Ruheplätze für eine Krisennacht, %s. Jemand bleibt da.', 'Geschlossener Krisenraum, versteckte Decken. Das ändern wir.', 'Sie schließen den Krisenraum, %s. Decken verstecken.'),
                ('offline_raum', self.offline_raum_effect(), 'stillenacht_bereit', 'Genug Funkstille für eine stille Nacht, %s. Niemand hört mit.', 'Geschlossener Offline-Raum, versteckte Antennen. Das ändern wir.', 'Sie schließen den Offline-Raum, %s. Antennen verstecken.'),
                ('daten_nachlass', self.daten_nachlass_effect(), 'loeschtag_bereit', 'Genug Briefe für einen Löschtag, %s. Namen zurück.', 'Geraubter Daten-Nachlass, versteckte Schlüssel. Das ändern wir.', 'Sie rauben den Daten-Nachlass, %s. Schlüssel verstecken.'),
                ('prothesen_werkstatt', self.prothesen_werkstatt_effect(), 'anpassungstag_bereit', 'Genug Teile für einen Anpassungstag, %s. Hände funktionieren.', 'Geschlossene Prothesen-Werkstatt, versteckte Teile. Das ändern wir.', 'Sie schließen die Prothesen-Werkstatt, %s. Teile verstecken.'),
                ('hebammen_netz', self.hebammen_netz_effect(), 'geburtsnacht_bereit', 'Genug Koffer für eine Geburtsnacht, %s. Warmes Fenster.', 'Vertriebene Hebammen, versteckte Koffer. Das ändern wir.', 'Sie vertreiben die Hebammen, %s. Koffer verstecken.'),
                ('harm_reduction', self.harm_reduction_effect(), 'schutznacht_bereit', 'Genug Pakete für eine Schutznacht, %s. Niemand allein.', 'Geräumter Schutzraum, versteckte Pakete. Das ändern wir.', 'Sie räumen den Schutzraum, %s. Pakete verstecken.'),
                ('entlassungs_netz', self.entlassungs_netz_effect(), 'heimkehrtag_bereit', 'Genug Pakete für einen Heimkehrtag, %s. Tuer offen.', 'Geschlossenes Entlassungs-Netz, versteckte Pakete. Das ändern wir.', 'Sie verbieten Heimkehr, %s. Pakete verstecken.'),
                ('zeitbank', self.zeitbank_effect(), 'zeittag_bereit', 'Genug Guthaben für einen Zeittag, %s. Stunden kreisen.', 'Geschlossene Zeitbank, versteckte Stunden. Das ändern wir.', 'Sie schließen die Zeitbank, %s. Stunden verstecken.'),
                ('begleit_netz', self.begleit_netz_effect(), 'begleitnacht_bereit', 'Genug Paare für eine Begleitnacht, %s. Niemand allein.', 'Gejagtes Begleit-Netz, versteckte Paare. Das ändern wir.', 'Sie jagen die Begleitung, %s. Paare verstecken.'),
                ('schattenraeume', self.schattenraeume_effect(), 'schattennacht_bereit', 'Genug Plätze für eine Schattennacht, %s. Hitze verliert.', 'Geschlossene Schattenräume, versteckte Ventilatoren. Das ändern wir.', 'Sie schließen die Schattenräume, %s. Plätze verstecken.'),
                ('stille_alarme', self.stille_alarme_effect(), 'lichtnacht_bereit', 'Genug Signale für eine Lichtnacht, %s. Alle werden gewarnt.', 'Abgerissene Stille Alarme, versteckte Lampen. Das ändern wir.', 'Sie reißen die Signale ab, %s. Lampen verstecken.'),
                ('hygiene_depot', self.hygiene_depot_effect(), 'wuerdenacht_bereit', 'Genug Pakete für eine Würdenacht, %s. Keine Scham.', 'Beschlagnahmtes Hygiene-Depot, versteckte Pakete. Das ändern wir.', 'Sie beschlagnahmen das Depot, %s. Pakete verstecken.'),
                ('nachtapotheke', self.nachtapotheke_effect(), 'apothekennacht_bereit', 'Genug Beutel für eine Apothekennacht, %s. Licht brennt.', 'Geplünderte Nachtapotheke, versteckte Beutel. Das ändern wir.', 'Sie plündern die Apotheke, %s. Beutel verstecken.')):
            if _eff['gefahr']:
                cases.append((_feld + '_gefahr', an, _gefahr % (bn or 'Bruder')))
            elif _eff[_bereit]:
                cases.append((_feld + '_bereit', bn or an, _gut % (bn or 'Bruder')))
            elif _eff[_feld] >= 70:
                cases.append((_feld, bn or an, _gut % (bn or 'Bruder')))
            elif _eff[_feld] <= 20:
                cases.append((_feld + '_kaputt', an, _schlecht))
        front = getattr(self, 'front', FRONTS['klar'])
        if front['name'] in ('Kaltfront', 'Nebelbank', 'Regenfront'):
            cases.append(('front', bn or an, '%s. %s' % (front['name'], front['desc'])))
        sch = getattr(g, 'direktor_schicksal', None)
        if sch and getattr(g, 'floor', 1) >= 8:
            cases.append(('schicksal', an, 'Retten, verdammen oder übernehmen. Die Stadt wartet auf unsere Antwort.'))
        if self.quiet_spots and any(g.near_player(x, y, 220) for x, y in self.quiet_spots) and stars == 0:
            cases.append(('quiet', bn or an, 'Kurz stehen bleiben. Nur kurz. Die Stadt ist schön, wenn sie nicht schießt.'))
        cases.append(('season', an, {'winter': 'Winteranfang bis Winterende. Ein Jahr, %s. Wir schaffen das.' % (bn or 'Bruder'),
                                      'spring': 'Frühling. Die Stadt taut auf. Vielleicht wir auch.',
                                      'summer': 'Sommerfest und trotzdem Kälte im Tower. Merk dir dieses Licht.',
                                      'autumn': 'Herbstnebel. Tee danach, versprochen.'}.get(season, 'Weiter, Bruder.')))
        cases.append(('floor', bn or an, '%s. %s' % (ident[0], ident[2])))
        for key, speaker, line in cases:
            if key not in self.brother_seen:
                self.brother_seen.add(key)
                return speaker, line
        return None

    def _brother_dialogue(self, g, dt):
        self.brother_t -= dt
        if self.brother_t > 0:
            return
        self.brother_t = random.uniform(45, 80)
        got = self.brother_line(g)
        if got:
            speaker, line = got
            g.toast('%s: „%s“' % (speaker, line), (255, 215, 230))
            # Zusammen reden staerkt den Bond ein wenig - Herz als Mechanik, klein.
            direktor = getattr(g, 'direktor', None)
            ps = getattr(g, 'players', [])
            if direktor is not None and len(ps) >= 2 and math.hypot(ps[0].x - ps[1].x, ps[0].y - ps[1].y) < 340:
                br = direktor.state['brother']
                br['bond'] = min(100, br['bond'] + 1)

    ENEMY_LIFE = {
        'guard': ('Kaffee ist kalt. Schicht ist lang.', 'Noch zwei Stunden. Dann Feierabend.'),
        'gunner': ('Waffe geputzt. Langeweile ist auch ein Gegner.', 'Wer hat meine Riegel gegessen?'),
        'thug': ('Würfel, wer die nächste Runde zahlt.', 'Boss sagt warten. Also warten wir.'),
        'heavy': ('Rüstung scheuert. Egal. Stehen bleiben.', 'Niemand geht hier durch. Hoffentlich niemand.'),
        'ninja': ('…', 'Wind. Nur Wind.'),
        'cop': ('Zentrale, hier ist nichts. Wirklich nichts.', 'Schichtwechsel in zwanzig.'),
        'swat': ('Helm ab, kurz Luft. Dann weiter.', 'Lage ruhig. Zu ruhig?'),
    }
    def _enemy_life(self, g, dt):
        """Feinde mit Alltag: nur ruhige, nicht alarmierte Gegner in Hoerweite
        reden ueber Schicht, Kaffee, Angst. Kein Kampfwert, aber Lesbarkeit:
        wer redet, hat dich noch nicht gesehen - Schleichen wird belohnt."""
        self.enemy_life_t -= dt
        if self.enemy_life_t > 0:
            return
        self.enemy_life_t = random.uniform(25, 50)
        cands = [n for n in getattr(g, 'active', [])
                 if not n.dead and not getattr(n, 'alerted', False)
                 and getattr(n, 'state', '') == 'calm'
                 and getattr(n, 'faction', '') not in ('civil', 'ally')
                 and getattr(n, 'kind', '') in self.ENEMY_LIFE
                 and g.near_player(n.x, n.y, 520)]
        if not cands:
            return
        n = random.choice(cands)
        rumor = self.rumor()
        if rumor >= 3 and random.random() < 0.5:
            line = 'Man sagt, die Brüder helfen Leuten. Vielleicht lassen sie uns in Ruhe.'
        elif rumor <= -3 and random.random() < 0.5:
            line = 'Wenn die Brüder kommen, lauf ich. Sag es keinem.'
        elif 'schatten' in getattr(g, 'direktor_traits', []) and random.random() < 0.4:
            line = 'War da was? … Nein. Schattenläufer gibt es nicht.'
        else:
            line = random.choice(self.ENEMY_LIFE[n.kind])
        n.bark = [line, 3.2]

    def radio(self, text, col=(150, 200, 255)):
        if self.radio_cd > 0:
            return
        self.radio_cd = 7.0
        self.g.toast('Funk: %s' % text, col)

    def _pulse_update(self, g, dt):
        """Phasenwechsel wirkt reversibel: Preis/Patrouillen-Timer werden mit
        dem Verhaeltnis neu/alt skaliert, nie doppelt gestapelt. Toast + Funk
        nur bei echtem Wechsel, News liest self.pulse live."""
        idx, phase, _rest = pulse_at(self.life_t, getattr(self, 'pulse_offset', 0.0))
        if idx == getattr(self, 'pulse_idx', 0) and getattr(self, 'pulse_told', False):
            self.pulse = phase
            return
        old = getattr(self, 'pulse', PULSE_PHASES[0])
        self.pulse_idx, self.pulse = idx, phase
        g.pulse_phase = phase['name']
        ev = getattr(g, 'events', None)
        if ev is not None and getattr(self, 'pulse_told', False):
            ev.shop_factor = max(0.7, min(1.35, float(getattr(ev, 'shop_factor', 1.0))
                                          * phase['price'] / old['price']))
            ev.ambient_patrol_t = max(8.0, min(120.0, float(getattr(ev, 'ambient_patrol_t', 50.0))
                                               * phase['patrol'] / old['patrol']))
            # Blaue Stunde: Geruecht wird lauter erzaehlt, Nachtwache: Trace
            # kuehlt langsamer ab (wachsame Gegenhack-Operatoren), beides klein.
            if phase['name'] == 'Blaue Stunde':
                dm = self.district_mem()
                dm['geruecht'] = max(-5.0, min(5.0, float(dm.get('geruecht', 0.0)) * 1.08))
            if phase['name'] == 'Nachtwache' and float(getattr(ev, 'trace', 0)) > 0:
                ev.trace = min(100.0, float(ev.trace) + 3.0)
        if getattr(self, 'pulse_told', False):
            g.toast('Stadtpuls %s: %s' % (phase['name'], phase['desc']), phase['col'])
            self.radio('Stadtpuls: %s.' % phase['name'], phase['col'])
        self.pulse_told = True

    def update(self, g, dt):
        ev = getattr(g, 'events', None)
        self.life_t += dt
        self._pulse_update(g, dt)
        # Wetterfront zieht echt durch: nach 150 s kommt die vorhergesagte Front.
        if self.life_t >= 150.0 and not getattr(self, 'front_switched', False) and not getattr(g, 'indoor', False):
            self.front_switched = True
            self.front_key = self.front_next
            _cur, self.front_next = front_at(getattr(g, 'seed', 0), g.floor,
                                             getattr(g, 'season', 'winter'), step=1)
            self.front = FRONTS[self.front_key]
            g.wetterfront = self.front['name']
            g.toast('Wetterfront zieht durch: %s. %s' % (self.front['name'], self.front['desc']), (170, 215, 255))
            self.radio('Wetterfront: %s.' % self.front['name'], (170, 215, 255))
        if not getattr(g, 'indoor', False) and getattr(g, 'weather', None) is not None:
            front = getattr(self, 'front', FRONTS['klar'])
            g.weather.sight_mult *= front['sight']
            g.weather.noise_mult *= front['noise']
        self._warmth(g, dt)
        self._brother_dialogue(g, dt)
        self._enemy_life(g, dt)
        for p in getattr(g, 'players', []):
            if getattr(p, 'cls', '') == 'hacker':
                p.ram = min(10.0, float(getattr(p, 'ram', 10.0)) + dt * (1.1 if self.warmth >= 70 else 0.8)
                            * getattr(self, 'pulse', PULSE_PHASES[0])['ram']
                            * getattr(self, 'front', FRONTS['klar'])['ram']
                            * soft_mult([self.netz_effect()['ram_mult'], self.werkstatt_effect()['ram_mult'], self.fest_effect()['ram_mult'], self.radio_effect()['ram_mult'], self.bibliothek_effect()['ram_mult'], self.tauschregal_effect()['ram_mult'], self.botennetz_effect()['ram_mult'], self.fotolabor_effect()['ram_mult'], self.lastenrad_effect()['ram_mult'], self.kuehlkette_effect()['ram_mult'], self.speicher_effect()['ram_mult'], self.daecher_effect()['ram_mult'], self.rechtsberatung_effect()['ram_mult'], self.flurpaten_effect()['ram_mult'], self.dolmetschen_effect()['ram_mult'], self.pflegekreis_effect()['ram_mult'], self.waschkueche_effect()['ram_mult'], self.mobilitaet_effect()['ram_mult'], self.jugendraum_effect()['ram_mult'], self.trauerkreis_effect()['ram_mult'], self.telefonkette_effect()['ram_mult'], self.energieberatung_effect()['ram_mult'], self.kinderbetreuung_effect()['ram_mult'], self.schuldnerberatung_effect()['ram_mult'], self.krisenraum_effect()['ram_mult'], self.offline_raum_effect()['ram_mult'], self.daten_nachlass_effect()['ram_mult'], self.prothesen_werkstatt_effect()['ram_mult'], self.hebammen_netz_effect()['ram_mult'], self.harm_reduction_effect()['ram_mult'], self.entlassungs_netz_effect()['ram_mult'], self.zeitbank_effect()['ram_mult'], self.begleit_netz_effect()['ram_mult'], self.nachtapotheke_effect()['ram_mult'], self.schattenraeume_effect()['ram_mult'], self.stille_alarme_effect()['ram_mult'], self.hygiene_depot_effect()['ram_mult']], 1.7) * soft_mult([1.0/(self.werkstatt_effect()['trace_mult']), 1.0/(self.propaganda_effect()['trace_mult']), 1.0/(self.tower_effect()['trace_mult']), 1.0/(self.warnnetz_effect()['trace_mult']), 1.0/(self.radio_effect()['trace_mult']), 1.0/(self.klinik_effect()['trace_mult']), 1.0/(self.archiv_effect()['trace_mult']), 1.0/(self.schulweg_effect()['trace_mult']), 1.0/(self.bibliothek_effect()['trace_mult']), 1.0/(self.nachtbus_effect()['trace_mult']), 1.0/(self.tauschregal_effect()['trace_mult']), 1.0/(self.chor_effect()['trace_mult']), 1.0/(self.botennetz_effect()['trace_mult']), 1.0/(self.fotolabor_effect()['trace_mult']), 1.0/(self.tierstation_effect()['trace_mult']), 1.0/(self.lastenrad_effect()['trace_mult']), 1.0/(self.kuehlkette_effect()['trace_mult']), 1.0/(self.speicher_effect()['trace_mult']), 1.0/(self.daecher_effect()['trace_mult']), 1.0/(self.rechtsberatung_effect()['trace_mult']), 1.0/(self.flurpaten_effect()['trace_mult']), 1.0/(self.dolmetschen_effect()['trace_mult']), 1.0/(self.pflegekreis_effect()['trace_mult']), 1.0/(self.waschkueche_effect()['trace_mult']), 1.0/(self.mobilitaet_effect()['trace_mult']), 1.0/(self.jugendraum_effect()['trace_mult']), 1.0/(self.trauerkreis_effect()['trace_mult']), 1.0/(self.telefonkette_effect()['trace_mult']), 1.0/(self.energieberatung_effect()['trace_mult']), 1.0/(self.kinderbetreuung_effect()['trace_mult']), 1.0/(self.schuldnerberatung_effect()['trace_mult']), 1.0/(self.krisenraum_effect()['trace_mult']), 1.0/(self.offline_raum_effect()['trace_mult']), 1.0/(self.daten_nachlass_effect()['trace_mult']), 1.0/(self.prothesen_werkstatt_effect()['trace_mult']), 1.0/(self.hebammen_netz_effect()['trace_mult']), 1.0/(self.harm_reduction_effect()['trace_mult']), 1.0/(self.entlassungs_netz_effect()['trace_mult']), 1.0/(self.zeitbank_effect()['trace_mult']), 1.0/(self.begleit_netz_effect()['trace_mult']), 1.0/(self.nachtapotheke_effect()['trace_mult']), 1.0/(self.schattenraeume_effect()['trace_mult']), 1.0/(self.stille_alarme_effect()['trace_mult']), 1.0/(self.hygiene_depot_effect()['trace_mult'])], 1.9))
        self.radio_cd = max(0.0, self.radio_cd - dt)
        self._waerme_update(g, dt)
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
                        g.add_pickup('medkit', f['x'] - 60, f['y'] + 60, sure=True)
                        g.drop_credits(f['x'] + 60, f['y'] + 60, 80 + 10 * g.floor)
                    if state[1] and not self.fortress_state.get(key, (False, False))[1]:
                        self.remember('psycho_chaos', 1, ruf=-1)
                        self.remember('chaos', 1)
                    self.fortress_state[key] = state
        done = sum(1 for m in getattr(g, 'missions', []) if m.get('done'))
        if done > self.missions_done:
            self.remember('gerettet', done - self.missions_done, ruf=1)
            if 'retter' in getattr(g, 'direktor_traits', []):
                for p in g.players:
                    if not p.downed: p.hp = min(p.maxhp, p.hp + p.maxhp * 0.08)
                g.toast('Retter der Viertel: Mission heilt beide +8%.', (150, 255, 190))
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
            if not danger and self.rumor() <= -3.0 and g.near_player(n.x, n.y, 210):
                danger = True  # Angst-Geruecht: Bewohner weichen den Bruedern aus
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
                rumor = self.rumor()
                if getattr(n, 'face_line', None) and random.random() < 0.65:
                    mood = self.face_mood(getattr(n, 'face_district', 0), n.name)
                    line = (n.face_line if mood in ('freund', 'bekannt', 'neu') else
                            'Bitte geht weiter. Ich will keinen Ärger mehr.')
                    if mood == 'freund' and not getattr(n, 'face_gift', False):
                        n.face_gift = True
                        self.warmth = min(100.0, self.warmth + 6.0)
                        line += ' (Tee aufs Haus: +Wärme)'
                elif rumor >= 2.5 and random.random() < 0.75:
                    line = random.choice(RUMOR_BARKS_POS)
                elif rumor <= -2.5 and random.random() < 0.75:
                    line = random.choice(RUMOR_BARKS_NEG)
                elif random.random() < 0.45:
                    line = getattr(self, 'pulse', PULSE_PHASES[0])['bark']
                else:
                    line = random.choice(ROUTINE_LINES)
                n.bark = [line, 3.4]
            elif self.quiet_spots and any(g.near_player(x, y, 260) for x, y in self.quiet_spots):
                g.toast(random.choice(QUIET_LINES), (255, 225, 180))
        # Drohnen: Verkehr/Lieferung, bei Fahndung Polizei-Suchlicht (kein Schaden)
        for dr in self.drones:
            dr['t'] += dt
            dr['police'] = stars >= 3 or self.tower_effect()['tower_blick'] >= 85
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
        for (x, y) in self.quiet_spots:
            px, py = x - cx, y - cy
            if -160 < px < v.vw + 160 and -120 < py < v.vh + 160:
                k = 0.45 + 0.25 * math.sin(tm * 2.0 + x)
                pygame.draw.ellipse(gl, (int(120*k*atmo), int(70*k*atmo), int(25*k*atmo)), (px-58, py-18, 116, 38), 2)
                pygame.draw.rect(fr, (44, 34, 28), (px-14, py-34, 28, 34), 0, 4)
                pygame.draw.circle(gl, (255, 205, 150), (px, py-40), 4)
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

        # News-Displays in der Welt: ruhiger Ticker, eine Zeile, langsames Scrollen
        if self.news_displays:
            lines = self.news_lines()
            for disp in self.news_displays:
                px, py = disp['x'] - cx, disp['y'] - cy
                if not (-260 < px < v.vw + 260 and -220 < py < v.vh + 160):
                    continue
                col = disp['col']
                line = lines[int((tm + disp['off']) // 9) % len(lines)]
                key = ('news', line, col)
                panel = _cache.get(key)
                if panel is None:
                    if len(_cache) > 240:
                        _cache.clear()
                    head = _txt('STADT-NEWS', 10, col)
                    body = _txt(line, 12, (225, 240, 255))
                    panel = pygame.Surface((224, 52), pygame.SRCALPHA)
                    pygame.draw.rect(panel, (8, 12, 26, 232), panel.get_rect(), 0, 6)
                    pygame.draw.rect(panel, col, panel.get_rect(), 2, 6)
                    panel.blit(head, (10, 5))
                    pygame.draw.line(panel, col, (10, 22), (214, 22), 1)
                    # Text ggf. in zwei ruhige Zeilen umbrechen statt hektisch zu scrollen
                    words, rows, cur = line.split(), [], ''
                    for wd in words:
                        if len(cur) + len(wd) + 1 > 34 and cur:
                            rows.append(cur); cur = wd
                        else:
                            cur = (cur + ' ' + wd).strip()
                    if cur:
                        rows.append(cur)
                    for ri, row in enumerate(rows[:2]):
                        panel.blit(_txt(row, 12, (225, 240, 255)), (10, 26 + ri * 14))
                    _cache[key] = panel
                top = py - (118 if disp['indoor'] else 132)
                if not disp['indoor']:
                    pygame.draw.rect(fr, (30, 34, 52), (px - 3, top + 52, 6, 62))
                    pygame.draw.ellipse(fr, (16, 18, 30), (px - 22, py - 8, 44, 12))
                fr.blit(panel, (px - 112, top))
                gl.blit(panel, (px - 112, top))
        # Namens-Chips der Gesichter: klein, nur in der Naehe lesbar (W-10 ruhig)
        for n in self.routines:
            if n.dead or not getattr(n, 'face_col', None):
                continue
            px, py = n.x - cx, n.y - cy
            if not (-120 < px < v.vw + 120 and -80 < py < v.vh + 80):
                continue
            if not g.near_player(n.x, n.y, 340):
                continue
            key = ('face', n.name)
            s = _cache.get(key)
            if s is None:
                t = _txt(n.name, 10, n.face_col)
                s = pygame.Surface((t.get_width() + 12, t.get_height() + 8), pygame.SRCALPHA)
                pygame.draw.rect(s, (10, 12, 24, 210), s.get_rect(), 0, 5)
                pygame.draw.rect(s, n.face_col, s.get_rect(), 1, 5)
                s.blit(t, (6, 4))
                _cache[key] = s
            fr.blit(s, (px - s.get_width() // 2, py - 74))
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
