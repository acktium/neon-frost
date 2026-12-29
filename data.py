"""NEON FROST - game data: classes, weapons, items, cyber-mods, npc stats, texts (German)."""
import const as C

# ---------------------------------------------------------------- damage types
# multipliers [flesh, armor, robot]
DTYPES = {
    'kinetic':   (1.0, 0.6, 0.8),
    'energy':    (1.0, 1.5, 1.0),
    'shock':     (0.8, 0.9, 2.2),
    'fire':      (1.5, 0.8, 0.4),
    'cryo':      (1.0, 1.0, 1.0),
    'explosive': (1.0, 1.0, 1.2),
    'blade':     (1.4, 0.6, 0.7),
    'blunt':     (1.0, 1.0, 1.3),
    'tranq':     (1.0, 0.3, 0.0),
}
DTYPE_COLOR = {
    'kinetic': (255, 230, 150), 'energy': (120, 255, 255), 'shock': (200, 140, 255),
    'fire': (255, 140, 40), 'cryo': (170, 220, 255), 'explosive': (255, 200, 80),
    'blade': (140, 255, 230), 'blunt': (230, 230, 230), 'tranq': (140, 255, 140),
}
DTYPE_NAME = {'kinetic': 'Kinetisch', 'energy': 'Energie', 'shock': 'Schock', 'fire': 'Feuer',
              'cryo': 'Kryo', 'explosive': 'Explosiv', 'blade': 'Klinge', 'blunt': 'Wucht', 'tranq': 'Betäubung'}
BODY = {'flesh': 0, 'armor': 1, 'robot': 2}
BODY_ORDER = ('flesh', 'armor', 'robot')
BODY_NAME = {'flesh': 'Fleisch', 'armor': 'Panzer', 'robot': 'Roboter'}

def dtype_mult(dtype, body):
    """Schadensfaktor je Schadensart/Koerper -- einzige Quelle fuer
    Ausfuehrung (game.hurt) und Anzeige (dtype_truth). Unbekannt = 1,0
    statt KeyError mitten im Kampf."""
    row = DTYPES.get(dtype)
    idx = BODY.get(body)
    if row is None or idx is None:
        return 1.0
    return row[idx]

def dtype_truth(dtype):
    """Exakte Koerperwerte als Text, z. B. 'Schock: Fleisch 80% ·
    Panzerung 90% · Roboter 220%'. Betäubung macht keinen Schaden,
    sondern Schlaf -- darum Sekunden statt Prozenten."""
    name = DTYPE_NAME.get(dtype, dtype or '')
    if dtype == 'tranq':
        bal = globals().get('BAL') or {}
        return ('%s: Fleisch %g s Schlaf · Panzer %g s · '
                'Roboter/Boss immun' % (
                    name, bal.get('tranq_sleep_flesh', 14.0),
                    bal.get('tranq_sleep_armor', 7.0))).replace('.', ',')
    if dtype not in DTYPES:
        return name
    return '%s: %s' % (name, ' · '.join(
        '%s %g%%' % (BODY_NAME[b], dtype_mult(dtype, b) * 100)
        for b in BODY_ORDER))

# ---------------------------------------------------------------- weapons
# dmg per projectile, rate = shots per second, spread in degrees, speed px/s, ammo = max ammo (None = infinite)
# special: handled in game code. tier 0 = starter, 1..3 = loot quality
def _w(name, dtype, dmg, rate, spread=3, speed=900, pellets=1, ammo=None, rng=620, noise=420,
       special=None, tier=1, auto=True, desc='', color=None, melee=False, arc=90, reach=58, kb=140):
    return dict(name=name, dtype=dtype, dmg=dmg, rate=rate, spread=spread, speed=speed, pellets=pellets,
                ammo=ammo, range=rng, noise=noise, special=special, tier=tier, auto=auto, desc=desc,
                color=color or DTYPE_COLOR[dtype], melee=melee, arc=arc, reach=reach, kb=kb)

WEAPONS = {
    # ---- guns
    'pistol':   _w('Neun-Volt', 'kinetic', 14, 3.6, 3, 950, tier=0, auto=False, noise=380,
                   desc='Treue Dienstpistole. Munition geht nie aus.'),
    'smg':      _w('Summer', 'kinetic', 8, 11, 7, 950, ammo=180, tier=1,
                   desc='Spuckt Blei. Schwach gegen Panzerung.'),
    'shotgun':  _w('Türöffner', 'kinetic', 9, 1.25, 16, 850, pellets=7, ammo=28, rng=330, noise=520, tier=1, auto=False, kb=320,
                   special='breach', desc='7 Schrote, wirft Gegner zurück, zerlegt Türen und Fenster.'),
    'rifle':    _w('Laserkarabiner', 'energy', 22, 4.2, 1, 1500, ammo=60, rng=800, tier=2, special='pierce',
                   desc='Durchschlägt Gegner. Stark gegen Panzerung.'),
    'railgun':  _w('Polarstern', 'energy', 95, 0.75, 0, 0, ammo=12, rng=900, noise=600, tier=3, auto=False, special='rail',
                   desc='Schießt DURCH Wände. Ein Schuss, eine Linie aus Licht.'),
    'rocket':   _w('Knallfrosch', 'explosive', 70, 0.8, 2, 520, ammo=8, rng=900, noise=800, tier=3, auto=False, special='rocket',
                   desc='Rakete. Macht aus Wänden Türen.'),
    'launcher': _w('Kartoffelwerfer', 'explosive', 55, 1.3, 4, 460, ammo=14, rng=520, noise=700, tier=2, auto=False, special='bounce_nade',
                   desc='Granaten, die um Ecken hüpfen.'),
    'minigun':  _w('Schneefräse', 'kinetic', 9, 20, 9, 1000, ammo=400, tier=3, special='spinup', kb=60,
                   desc='Braucht Anlauf, macht langsam, hört nicht auf.'),
    'tranq':    _w('Sandmännchen', 'tranq', 1, 1.6, 1, 800, ammo=14, noise=40, tier=1, auto=False, special='sleep',
                   desc='Lautlos. Schläfert Menschen ein, Roboter lachen nur.'),
    'snowgun':  _w('Schneekanone', 'cryo', 6, 5, 6, 620, ammo=90, rng=420, noise=160, tier=2, special='freeze',
                   desc='Friert Gegner ein. Gefrorene zersplittern im Nahkampf (x3).'),
    'flamer':   _w('Glühweinkocher', 'fire', 4, 30, 12, 420, ammo=300, rng=230, noise=260, tier=2, special='flame',
                   desc='Setzt alles in Brand. Fleisch brennt gut, Stahl weniger.'),
    'tesla':    _w('Lichterkette', 'shock', 20, 2.4, 0, 0, ammo=45, rng=340, noise=300, tier=2, special='chain',
                   desc='Blitz springt auf bis zu 4 Ziele. Roboter-Killer, betäubt.'),
    'ricochet': _w('Querschläger', 'blade', 26, 2.2, 2, 700, ammo=36, rng=1400, noise=200, tier=2, auto=False, special='ricochet',
                   desc='Sägeblätter prallen 4x von Wänden ab.'),
    'giftgun':  _w('Bescherung', 'explosive', 30, 1.5, 5, 500, ammo=24, rng=600, noise=500, tier=3, auto=False, special='gift',
                   desc='Verschießt Geschenke. Inhalt: Überraschung.'),
    # ---- melee (rate = swings per second)
    'fist':     _w('Fäuste', 'blunt', 12, 2.6, tier=0, melee=True, arc=80, reach=46, noise=60, kb=160,
                   desc='Immer dabei.'),
    'bat':      _w('Nagelkeule', 'blunt', 24, 1.9, tier=1, melee=True, arc=110, reach=60, noise=90, kb=380, special='stun',
                   desc='Schleudert Gegner weg und betäubt kurz.'),
    'katana':   _w('Neon-Katana', 'blade', 30, 2.8, tier=2, melee=True, arc=130, reach=66, noise=40, kb=90, special='deflect',
                   desc='Schnell. Wehrt Kugeln im Schwung ab. Hinterhalt = x3.'),
    'hammer':   _w('Abrissbirne', 'blunt', 55, 0.9, tier=2, melee=True, arc=150, reach=70, noise=300, kb=520, special='demolish',
                   desc='Langsam. Reißt Wände ein. Schockwelle.'),
    'baton':    _w('Schockstab', 'shock', 18, 2.4, tier=1, melee=True, arc=90, reach=58, noise=70, kb=120, special='stun',
                   desc='Betäubt. Brät Roboter.'),
    'iceblade': _w('Eiszapfen', 'cryo', 22, 2.3, tier=2, melee=True, arc=110, reach=64, noise=40, kb=100, special='freeze',
                   desc='Friert bei Treffer ein.'),
    'candycane': _w('Zuckerstange', 'blunt', 26, 2.2, tier=3, melee=True, arc=120, reach=66, noise=60, kb=260, special='lifesteal',
                    desc='Süß. Jeder Kill heilt dich.'),
    'chainsaw': _w('Tannenfäller', 'blade', 7, 14, tier=3, melee=True, arc=50, reach=58, noise=420, kb=20, special='saw',
                   desc='Gedrückt halten. Sägt sich durch alles - auch Türen.'),
}
GUNS = [k for k, v in WEAPONS.items() if not v['melee']]
MELEES = [k for k, v in WEAPONS.items() if v['melee']]

# ---------------------------------------------------------------- consumable items
ITEMS = {
    'medkit':    dict(name='Medkit', desc='Heilt 60 LP.', price=40),
    'grenade':   dict(name='Splittergranate', desc='Werfen. Bumm. Wände weg.', price=35),
    'emp':       dict(name='EMP-Granate', desc='Roboter/Geschütze/Kameras 20 s lahm, Generator 65 Schaden + 20 s aus, öffnet verriegelte Türen.', price=35),
    'molotov':   dict(name='Molotow', desc='Feuerteppich.', price=30),
    'keycard':   dict(name='Schlüsselkarte', desc='Öffnet eine verschlossene Tür oder einen Safe.', price=45),
    'cookie':    dict(name='Lebkuchen', desc='Heilt 20 LP. Rentiere lieben ihn.', price=10),
    'gluehwein': dict(name='Glühwein', desc='Heilt 35 LP, 20s +40% Schaden, leicht wackelig.', price=25),
    'stim':      dict(name='Stim', desc='15s: schneller, Fähigkeit lädt doppelt so schnell.', price=30),
    'shield':    dict(name='Schildzelle', desc='+50 Schild.', price=45),
}
USABLE = tuple(ITEMS.keys())

# ---------------------------------------------------------------- player classes (= loadouts of the brothers)
CLASSES = {
    'runner': dict(name='Kurier', hp=100, speed=265, gun='smg', melee='fist', items=['medkit'],
                   ability='dash', cd=3.0, aname='Blitzschritt',
                   adesc='Teleport-Sprint durch Gegner und Kugeln, hinterlässt Schockspur.',
                   passive='Schnell. Ausweichrolle lädt 40% schneller.'),
    'hacker': dict(name='Netzläufer', hp=85, speed=235, gun='pistol', melee='baton', items=['emp'],
                   ability='hack', cd=9.0, aname='Fernhack',
                   adesc='Hackt alles in der Nähe: Geschütze + Drohnen wechseln die Seite, Türen + Safes öffnen.',
                   passive='Terminals, Safes und Türen sofort. Sieht Gegner durch Wände.'),
    'tank':   dict(name='Brecher', hp=150, speed=210, gun='shotgun', melee='hammer', items=[],
                   ability='charge', cd=6.0, aname='Rammbock',
                   adesc='Stürmt los - durch Wände, Türen und Leute.',
                   passive='Viel Leben, 25% weniger Schaden. Langsam.'),
    'medic':  dict(name='Straßendoc', hp=100, speed=235, gun='tranq', melee='fist', items=['medkit', 'medkit'],
                   ability='heal', cd=14.0, aname='Nanowolke',
                   adesc='Heilfeld: heilt beide Brüder, belebt Bruder sofort wieder.',
                   passive='Wiederbeleben doppelt so schnell. Regeneriert langsam. Startet mit Pistole + Sandmännchen.'),
    'ghost':  dict(name='Schatten', hp=85, speed=250, gun='pistol', melee='katana', items=[],
                   ability='cloak', cd=11.0, aname='Tarnfeld',
                   adesc='5s unsichtbar. Erster Treffer aus der Tarnung: x3 Schaden.',
                   passive='Leise Schritte. Hinterhalt-Schaden auf ahnungslose Gegner.'),
    'pyro':   dict(name='Feuerwerker', hp=110, speed=230, gun='launcher', melee='fist', items=['grenade', 'molotov'],
                   ability='nade', cd=5.0, aname='Böllerwurf',
                   adesc='Wirft eine Sprengladung. Wände? Welche Wände?',
                   passive='Immun gegen eigenes Feuer, 50% weniger Explosionsschaden.'),
    'santa':  dict(name='Der Alte in Rot', hp=120, speed=235, gun='giftgun', melee='candycane', items=['cookie', 'gluehwein'],
                   ability='gifts', cd=10.0, aname='Bescherung',
                   adesc='Lässt Geschenke regnen: Heilung, Munition ... oder Sprengstoff für die Unartigen.',
                   passive='Ho. Ho. Ho. (Geheim-Klasse)'),
}
CLASS_ORDER = ['runner', 'hacker', 'tank', 'medic', 'ghost', 'pyro']
BROTHERS = {
    'big':   dict(name='Lemar', nick='der Große'),
    'small': dict(name='Lian', nick='der Kleine'),
}

def start_guns(cls):
    """Start-Schusswaffen einer Klasse in echter Reihenfolge.

    Einzige Quelle fuer Player-Start und Klassenwahl-Karte: Der
    Strassendoc startet mit Pistole UND Sandmaennchen (Pistole zuerst),
    die Karte darf die Pistole nicht verschweigen."""
    cdef = CLASSES.get(cls) or {}
    guns = [cdef['gun']] if cdef.get('gun') in WEAPONS else []
    if cls == 'medic' and 'pistol' in WEAPONS:
        guns.insert(0, 'pistol')
    return guns

# ---------------------------------------------------------------- cyber mods (passive upgrades; pickups + rest-stop choices)
MODS = {
    'hp':        dict(name='Titanknochen', desc='+35 max. Leben, volle Heilung.', color=(255, 90, 90)),
    'speed':     dict(name='Sehnen-Booster', desc='+12% Tempo.', color=(90, 255, 220)),
    'crit':      dict(name='Zielauge Mk.II', desc='20% Chance auf doppelten Schaden.', color=(255, 220, 90)),
    'vamp':      dict(name='Blutfilter', desc='Nahkampf-Kills heilen 10 LP.', color=(220, 60, 90)),
    'armor':     dict(name='Subdermal-Panzer', desc='-20% erlittener Schaden.', color=(160, 170, 200)),
    'ammo':      dict(name='Mag-Schmied', desc='+50% Munition aus allen Quellen, Schuss kostet manchmal nichts.', color=(240, 200, 120)),
    'cool':      dict(name='Kryo-Kühler', desc='Fähigkeit lädt 30% schneller.', color=(120, 200, 255)),
    'ricochet':  dict(name='Smart-Munition', desc='Kugeln prallen einmal von Wänden ab.', color=(200, 255, 120)),
    'regen':     dict(name='Nanoschwarm', desc='Regeneriert 1.5 LP/s außerhalb des Kampfes.', color=(120, 255, 160)),
    'boom':      dict(name='Schwarzpulver-Drüse', desc='Explosionen 35% größer, Kills explodieren manchmal.', color=(255, 150, 60)),
    'frost':     dict(name='Frostkern', desc='Treffer verlangsamen Gegner, 10% Einfrier-Chance.', color=(170, 230, 255)),
    'second':    dict(name='Zweites Herz', desc='1x pro Ebene: statt zu Boden zu gehen, 40% Leben.', color=(255, 120, 180)),
    'magnet':    dict(name='Geldmagnet', desc='Credits fliegen zu dir, +25% Credits.', color=(255, 230, 100)),
    'berserk':   dict(name='Adrenalinpumpe', desc='Unter 35% Leben: +50% Schaden, +20% Tempo.', color=(255, 70, 40)),
    'drone':     dict(name='Begleitdrohne "Wichtel"', desc='Kleine Drohne schießt auf Gegner in der Nähe.', color=(150, 255, 255)),
    'thorns':    dict(name='Tesla-Haut', desc='Nahkampf-Angreifer bekommen einen Schlag (Schock).', color=(200, 150, 255)),
    'dodge':     dict(name='Reflex-Prozessor', desc='Ausweichrolle lädt 35% schneller, Rolle wehrt Kugeln ab.', color=(140, 255, 200)),
    'melee':     dict(name='Gorilla-Arme', desc='+40% Nahkampfschaden und Reichweite.', color=(255, 170, 110)),
    'shield':    dict(name='Schildemitter', desc='25 Schild, lädt sich außerhalb des Kampfes auf.', color=(110, 170, 255)),
    'brother':   dict(name='Bruderherz', desc='In der Nähe deines Bruders: +20% Schaden, -15% erlittener Schaden.', color=(255, 200, 220)),
}

# ---------------------------------------------------------------- npc stats
# body: flesh/armor/robot. faction: civil/gang/law/corp. weapon: key of WEAPONS or None
def _n(name, hp, speed, body, faction, weapon=None, dmg=1.0, sight=380, radius=14, credits=(0, 6), flying=False, flee=False, scale=1.0):
    return dict(name=name, hp=hp, speed=speed, body=body, faction=faction, weapon=weapon, dmg=dmg, sight=sight,
                radius=radius, credits=credits, flying=flying, flee=flee, scale=scale)

NPCS = {
    'civilian':  _n('Passant', 30, 120, 'flesh', 'civil', flee=True),
    'hobo':      _n('Obdachloser', 35, 100, 'flesh', 'civil', flee=True),
    'merchant':  _n('Händlerin', 60, 110, 'flesh', 'civil', flee=True),
    'scientist': _n('Forscher', 30, 125, 'flesh', 'corp', flee=True, credits=(4, 12)),
    'hostage':   _n('Gefangener', 40, 150, 'flesh', 'civil', flee=True),
    'thug':      _n('Schläger', 42, 165, 'flesh', 'gang', 'bat', 0.6, 330, credits=(3, 10)),
    'gunner':    _n('Schütze', 36, 150, 'flesh', 'gang', 'pistol', 0.55, 420, credits=(4, 12)),
    'cop':       _n('Bulle', 60, 155, 'armor', 'law', 'pistol', 0.6, 420, credits=(5, 12)),
    'guard':     _n('Wachmann', 55, 150, 'armor', 'corp', 'smg', 0.5, 420, credits=(6, 14)),
    'heavy':     _n('Schwerer', 150, 105, 'armor', 'corp', 'shotgun', 0.7, 400, radius=17, credits=(12, 25)),
    'ninja':     _n('Klinge', 60, 250, 'flesh', 'corp', 'katana', 0.6, 440, credits=(10, 20)),
    'drone':     _n('Wachdrohne', 34, 170, 'robot', 'corp', 'rifle', 0.35, 460, radius=13, credits=(3, 8), flying=True),
    'elfbot':    _n('Wichtel-Bot', 26, 215, 'robot', 'corp', 'baton', 0.5, 400, radius=10, credits=(2, 6), scale=0.7),
    'reindeer':  _n('Rudi', 220, 230, 'robot', 'civil', None, 1.0, 380, radius=16),
    'krampus':   _n('K.R.A.M.P.U.S.', 1500, 150, 'armor', 'corp', None, 1.0, 900, radius=34, credits=(120, 160)),
    'nikolaus':  _n('N.I.K.O.L.A.U.S.', 2600, 120, 'robot', 'corp', None, 1.0, 1000, radius=42, credits=(0, 0)),
}

# enemy cyber-mods (elite affixes)
AFFIXES = {
    'schnell':   dict(name='Reflexbooster', color=(90, 255, 220)),     # +45% speed, +30% fire rate
    'panzer':    dict(name='Panzerhaut', color=(170, 180, 210)),       # +80% hp, body -> armor
    'schild':    dict(name='Schildgenerator', color=(110, 170, 255)),  # regenerating shield
    'tarn':      dict(name='Tarnhaut', color=(160, 120, 255)),         # mostly invisible until close
    'sprung':    dict(name='Sprungbeine', color=(255, 220, 90)),       # leaps at the target
    'feuer':     dict(name='Brandsatz', color=(255, 130, 40)),         # fire damage, explodes on death
    'frost':     dict(name='Kryo-Adern', color=(170, 230, 255)),       # attacks slow, freezing nova on death
    'vampir':    dict(name='Blutpumpe', color=(230, 60, 100)),         # heals when hitting
}

# ---------------------------------------------------------------- texts
BARKS = {
    'civil_idle': ['Kalt heute.', 'Seit der Abschaltung friert sogar das WLAN.', 'Früher gab es hier Lichterketten.',
                   'POLARIS sieht alles.', 'Hast du Strom? Nein? Niemand hat Strom.', 'Meine Tochter fragt, ob der Baum wieder leuchtet.',
                   'Schnee ist das Einzige, was hier noch gratis ist.', 'Frohes Fest. Oder so.'],
    'civil_hope': ['Das Licht ist wieder da!', 'Ihr seid die zwei Brüder, oder? Danke.', 'Es ist warm. Zum ersten Mal seit Wochen.',
                   'Frohe Weihnachten, ihr zwei.', 'Seht nur, der Baum!', 'Meine Kinder werden das nie vergessen.'],
    'civil_flee': ['Nicht schießen!', 'Hilfe!', 'Weg hier!', 'Ich hab nichts gesehen!'],
    'hobo': ['Setz dich ans Feuer, Junge.', 'Ein Lebkuchen für einen alten Mann?', 'Hinter mancher Wand liegt mehr als Dämmwolle.',
             'Die im Tower feiern. Wir frieren.', 'Ich hab mal ein Rentier mit roter Nase gesehen. Ich schwör.'],
    'gang': ['Falsches Viertel!', 'Her mit den Credits!', 'Die Brüder! Schnappt sie!', 'Das wird teuer für euch!'],
    'corp': ['Eindringling!', 'Sektor sichern!', 'POLARIS-Eigentum! Stehenbleiben!', 'Ziel erfasst.'],
    'law': ['Keine Bewegung!', 'Waffe fallen lassen!', 'Verstärkung anfordern!'],
    'psycho': ['ES JUCKT UNTER DEM CHROM!', 'ICH HÖRE DIE GLOCKEN!!', 'ZU VIEL METALL, ZU WENIG ICH!', 'HAHAHAHA!', 'ALLE LICHTER AUS!'],
    'robot': ['BZZT.', 'FROHE. FEINDTAGE.', 'UNARTIG.', 'ARTIGKEIT: 0%.'],
    'merchant': ['Schau dich um. Anfassen kostet.', 'Heute alles zum Normalpreis. Ist ja Weihnachten.', 'Gute Ware, kalte Finger.'],
    'hostage': ['Danke! Ich dachte, das war\'s.', 'Ihr schickt der Himmel!', 'Ich erzähle allen von euch.'],
    'rudi': ['*schnaub*', '*Nase blinkt fröhlich*'],
}

# rest-stop dialogues between the brothers (big = older, small = younger). One per completed floor.
CAMPFIRE = [
    [('small', 'Weißt du noch, wie Mama den Baum immer schief aufgestellt hat?'), ('big', 'Absichtlich. Sie sagte, gerade Bäume haben keine Seele.'), ('small', 'Wir holen das Licht zurück. Für sie.')],
    [('big', 'Du hast gut gekämpft da draußen.'), ('small', 'Hab vom Besten gelernt.'), ('big', '...vom Zweitbesten. Der Beste sitzt neben mir.')],
    [('small', 'Die Leute im Basar haben uns zugewinkt.'), ('big', 'Erstes Mal seit Jahren, dass uns jemand nicht anzeigt.'), ('small', 'Fühlt sich gut an, oder?')],
    [('big', 'Vierzehn Jahre Vorsprung und du rennst mir trotzdem davon.'), ('small', 'Einer muss ja auf dich aufpassen, alter Mann.')],
    [('small', 'Glaubst du, da oben im Tower schneit es auch?'), ('big', 'Da oben machen sie den Schnee. Und verkaufen ihn uns.'), ('small', 'Dann schalten wir die Maschine ab.')],
    [('big', 'Krampus ist Schrott. Die halbe Stadt hat wieder Strom.'), ('small', 'Hast du die Fenster gesehen? Überall Kerzen.'), ('big', 'Das ist kein Sieg. Das ist ein Anfang.')],
    [('small', 'Wenn das vorbei ist, will ich einfach nur schlafen. Im Warmen.'), ('big', 'Und ich koch uns was. Echtes Essen. Kein Paste-Zeug.'), ('small', 'Versprochen?'), ('big', 'Versprochen.')],
    [('big', 'Hör mal. Egal was da oben passiert -'), ('small', 'Sag es nicht. Wir gehen zusammen rein, wir gehen zusammen raus.'), ('big', '...Zusammen.')],
    [('small', 'Weißt du noch, wie alles an Heiligabend anfing?'), ('big', 'Jede Jahreszeit seitdem. Und wir stehen noch.'), ('small', 'Dann bringen wir das Licht zu Ende zurück.')],
]

INTRO = [
    'Neu-Nordheim, 24. Dezember 2099.',
    'Der Konzern POLARIS hat der Unterstadt den Strom abgedreht.',
    'Kein Licht. Keine Heizung. Kein Weihnachten.',
    'Oben im Nordpol-Tower rechnet die KI N.I.K.O.L.A.U.S. aus, wer "artig" genug für Wärme ist.',
    'Es begann mit zwei Brüdern, die genug vom Frieren hatten.',
    'Der Weg durch die Stadt sollte Jahre dauern. Sie gingen ihn trotzdem.',
]
OUTRO = [
    'N.I.K.O.L.A.U.S. ist verstummt.',
    'Ebene für Ebene springt das Netz wieder an.',
    'In der Unterstadt gehen die Lichter an - erst eines, dann tausende.',
    'Irgendwo stellt jemand einen schiefen Baum auf.',
    'Die Sonne geht auf über Neu-Nordheim.',
    'Frohe Weihnachten.',
]
TIPS = [
    'Wände aus Beton lassen sich sprengen, rammen oder einreißen.',
    'Schock-Waffen zerlegen Roboter. Energie durchschlägt Panzerung. Feuer liebt Fleisch.',
    'Gefrorene Gegner zersplittern im Nahkampf.',
    'Liegt jemand am Boden: hingehen und Interagieren halten. Allein rettet dich ein Klon-Chip.',
    'Schlüsselkarten öffnen Türen und Safes. Wachen tragen welche.',
    'Der Weihnachtsbaum auf dem Platz hat jedes Mal etwas für euch.',
    'Cyberpsychos greifen ALLE an. Lasst sie für euch arbeiten.',
    'Explosive Fässer sind Freunde. Aus der Ferne.',
    'Zivilisten nicht verletzen - Zeugen melden Verbrechen, Sterne steigen langsam bis sechs.',
    'Ab fünf Sternen kennt die Polizei eure Position. Darunter sehen nur wache Polizisten mit Sichtlinie euch; sonst sucht sie am letzten echten Ort oder ohne Sichtung breit.',
    'Bei sechs Sternen jagt MaxTac euch wie Cyberpsychos, mit Terminator-Polizei.',
    'Lebkuchen heilt. Rentiere mögen ihn auch.',
]

# ---------------------------------------------------------------- round 2, area C: living world
NPCS.update({
    'zombie':      _n('Klon-Zombie', 120, 88, 'flesh', 'psycho', 'fist', 1.1, 320, credits=(0, 3)),
    'swat':        _n('SEK', 120, 150, 'armor', 'law', 'shotgun', 0.6, 440, radius=15, credits=(10, 20)),
    'maxtac':      _n('MaxTac', 210, 145, 'armor', 'law', 'rifle', 0.72, 500, radius=16, credits=(25, 45)),
    'terminator':  _n('Terminator-Polizei', 340, 118, 'robot', 'law', 'shotgun', 0.85, 470, radius=19, credits=(40, 70)),
    'sani':        _n('Sanitäterin', 60, 150, 'flesh', 'civil', flee=True),
    'fireman':     _n('Feuerwehrmann', 90, 140, 'flesh', 'civil', flee=True),
    'barkeeper':   _n('Barkeeper', 70, 110, 'flesh', 'civil', flee=True),
    'bouncer':     _n('Türsteher', 160, 130, 'armor', 'civil', 'bat', 0.8, 300, radius=16, credits=(8, 16)),
    'dj':          _n('DJ Frostbeat', 40, 120, 'flesh', 'civil', flee=True),
    'fixer':       _n('Fixerin', 60, 130, 'flesh', 'civil', flee=True),
    'merc':        _n('Söldnerin', 150, 165, 'armor', 'civil', 'rifle', 0.7, 460, credits=(0, 0)),
    'streetdoc':   _n('Straßendoc', 60, 120, 'flesh', 'civil', flee=True),
    'dealer':      _n('Waffenhändler', 80, 120, 'flesh', 'civil', flee=True),
    'drunk_santa': _n('Betrunkener Weihnachtsmann', 80, 70, 'flesh', 'civil', flee=True),
})
BARKS.update({
    'zombie': ['Hrrrrgh ...', 'Kloooon ...', 'Fleeeisch.', '*gurgelt*'],
    'sani': ['Platz da, Sanitäter!', 'Puls? ... Na ja.', 'Den flicken wir wieder zusammen.', 'Nicht anfassen, das ist Kassenleistung.'],
    'fireman': ['Wasser marsch!', 'Zurücktreten!', 'Wer zündet an Heiligabend Mülltonnen an?!', 'Schlauch steht!'],
    'barkeeper': ['Was darf\'s sein?', 'Wer redet, erfährt was. Wer zahlt, erfährt mehr.', 'Heute Glühwein-Spezial.'],
    'bouncer': ['Benehmt euch da drin.', 'Waffen bleiben im Holster.', 'Ich seh alles.'],
    'dj': ['Nächster Track: Stille Nacht, 174 BPM.', 'Hände hoch! ... Nein, zum Tanzen.', 'Bass ist auch Heizung.'],
    'fixer': ['Ich hätte da was für zwei wie euch.', 'Gutes Geld, kurze Arbeit.', 'Diskretion kostet extra.'],
    'merc': ['Für Credits schieße ich in jede Richtung.', 'Ich arbeite auch an Feiertagen.', 'Bezahlt wird vorher.'],
    'streetdoc': ['Tut gleich kurz weh. Also: lang.', 'Chrom rein, Schmerz raus.', 'Garantie? Haha.'],
    'dealer': ['Fällt alles vom Laster. Fast neu.', 'Qualität hat ihren Preis.', 'Keine Fragen, keine Quittung.'],
    'drunk_santa': ['Hohoho-hick!', 'Wo hab ich den Schlitten geparkt?', 'Ihr wart ... hick ... halbwegs artig.',
                    'Rudi! RUDI! Ach, vergiss es.'],
    'singer': ['♪ Stille Nacht ... ♪', '♪ O Tannenbaum ... ♪', '♪ Leise rieselt der Schnee ... ♪', '♪ Alle Jahre wieder ... ♪'],
    'ev_watch': ['Das film ich!', 'Guck mal, da drüben!', 'Schon wieder Blaulicht.', 'Hier ist immer was los.', 'Nicht hinschauen, Kind.'],
    'shakedown': ['Schutzgeld. Heute doppelt, ist ja Weihnachten.', 'Schöner Laden. Wäre schade drum.', 'Kasse auf!'],
    'cop_arrive': ['Aussteigen! Zugriff!', 'Da sind sie!', 'Fahndung läuft - stehenbleiben!'],
    'maxtac': ['MaxTac: Cyberpsycho-Verdacht. Keine Verhandlungen.', 'Ziel als Cyberpsycho einstufen. Zugriff.', 'MaxTac übernimmt die Jagd.'],
    'terminator': ['WIDERSTAND IST ZWECKLOS.', 'ZIEL ERFASST. STILLSTEHEN.', 'MAXTAC-SPEZIALEINHEIT AKTIV.'],
    'cop_calm': ['Weitergehen.', 'Alles ruhig hier?', 'Frohe Weihnachten. Und keine Dummheiten.'],
    'guest': ['Prost!', 'Der DJ ist heute gut.', 'Noch einer geht.', 'Hier drin ist es wenigstens warm.'],
    'informant': ['Ich höre viel. Kostet aber.', 'Psst. Ihr sucht doch was.'],
})

# ---------------------------------------------------------------- B (Runde 2): Magazine, Nachladen, Balance, wahre Texte
# magazine size, reload seconds. gun['ammo'] stays the TOTAL (magazine + reserve); gun['mag'] = rounds in the magazine
_MAG = {'pistol': (12, 0.9), 'smg': (30, 1.2), 'shotgun': (6, 1.5), 'rifle': (20, 1.3), 'railgun': (3, 1.8), 'rocket': (2, 1.9),
        'launcher': (4, 1.6), 'minigun': (120, 2.2), 'tranq': (5, 1.2), 'snowgun': (40, 1.3), 'flamer': (50, 1.5),
        'tesla': (12, 1.4), 'ricochet': (8, 1.3), 'giftgun': (6, 1.5)}
for _k, (_m, _r) in _MAG.items():
    WEAPONS[_k]['mag'] = _m
    WEAPONS[_k]['reload'] = _r
# flamethrower: short range, strong only up close, drinks fuel, burn over time instead of instant kills
WEAPONS['flamer'].update(dmg=3, range=150, ammo=250,
                         desc='Kurze Reichweite, säuft Sprit. Aus der Nähe brutal, zündet Fässer und Kisten. Stahl und Türen halten stand.')
WEAPONS['tranq']['desc'] = 'Lautlos. Schläfert Menschen ein (Gepanzerte nur kurz), Roboter lachen nur.'
WEAPONS['shotgun']['desc'] = '7 Schrote, wirft Gegner zurück, zerlegt Türen - auch verriegelte.'
WEAPONS['hammer']['desc'] = 'Langsam. Reißt Wände und verriegelte Türen ein.'
WEAPONS['railgun']['desc'] = 'Schießt DURCH Wände, Gegner und Kisten. Passanten bleiben verschont.'
WEAPONS['tesla']['desc'] = 'Blitz springt auf bis zu 4 Ziele, verschont Passanten. Roboter-Killer, betäubt.'
WEAPONS['katana']['desc'] = 'Schnell. Wehrt Kugeln im Schwung ab. Hinterhalt = x3.'
WEAPONS['chainsaw']['desc'] = 'Gedrückt halten. Sägt sich durch alles - auch verriegelte Türen.'
ITEMS['emp']['desc'] = 'Roboter/Geschütze/Kameras 20 s lahm, Generator 65 Schaden + 20 s aus, öffnet verriegelte Türen.'
ITEMS['grenade']['desc'] = 'Werfen. Bumm. Wände und verriegelte Türen weg.'
CLASSES['hacker'].update(cd=7.0, adesc='Datenstrahl auf alles im Umkreis: Roboter, Drohnen und Geschütze wechseln die Seite, '
                                        'Kameras aus, Türen + Safes auf, Automaten spucken Credits.')
CLASSES['ghost'].update(cd=9.0, adesc='6s unsichtbar und 30% schneller. Erster Treffer aus der Tarnung: x3 Schaden.',
                        passive='Leise Schritte. Hinterhalt x3 auf ahnungslose Gegner (alle anderen x2).')
MODS['ammo']['desc'] = '+50% Munition aus allen Quellen, Schuss kostet manchmal nichts.'
TIPS += [
    'Verriegelte Türen: E halten knackt das Schloss in 6 s (Klicks hört man nah) - oder Schlüsselkarte, Hack, Sprengstoff, Türöffner, Abrissbirne. Kugeln prallen ab.',
    'Ausweichrolle + Nahkampf = Sprunghieb mit Extra-Schaden und Wucht.',
    'Ahnungslose Gegner trifft man doppelt so hart. Leise lohnt sich.',
    'Wer im Sperrbereich laut schießt, ruft Verstärkung. Aufträge ohne Alarm geben Bonus-Credits.',
    'Große Zahl = Magazin, kleine Zahl = Reserve. Nachgeladen wird automatisch.',
    'Cyber-Mods sind selten: Cyberpsychos und Bosse tragen welche.',
    'Vorsicht: Kugeln und Explosionen treffen auch den Bruder (25% Schaden).',
]

# ---------------------------------------------------------------- RUHE-DURCHGANG (calm pass, 24.12. late)
# Difficulty comes from health, armour, damage per landed hit - never from speed or bullet count.
# All pace numbers of the enemies in one place (actors.py / game.py / combat_fx.py read them).
CALM = dict(
    proj_range=430,                     # enemy bullets die after this distance (was 560): fewer strays crossing the screen
    proj_mult=0.34, proj_cap=285,       # enemy bullets: about 60 % of the old 470 px/s (brothers' guns: 420-1500, unchanged)
    turret_speed=270, turret_cd=0.55,   # sentry guns: slower single shots instead of a stream
    hp_base=1.85, hp_floor=0.11,        # fewer enemies, each one tougher (mass cut in levelgen.populate)
    dmg_base=1.55, dmg_floor=0.09,      # damage per landed, telegraphed hit - never more bullets
    armor_chance=0.25, armor_floor=0.02,    # share of thugs / gunners wearing plates, on every floor
    elite_late=0.06,                    # extra elite chance on floors 6+
)
NPCS['krampus'].update(hp=2100, speed=128)      # was 1500 / 150
NPCS['nikolaus'].update(hp=3100, speed=104)     # was 2600 / 120

# ---------------------------------------------------------------- RUNDE 3, Bereich B: Balance nach Partie 2
# Condensed feedback after play session 2: Polarstern too strong, healing too plentiful, reindeer ally too strong,
# Nikolaus too easy, too many clone chips.
# Harder, never more hectic: nothing in here makes an enemy faster or adds bullets.
CHIPS_MAX = 2            # clone chips per run: start value and cap
START_CREDITS = 30       # credits a fresh run starts with (Game.__init__ + retry preview)
SETBACKS_MAX = 2         # both down without a chip: thrown back one floor - at most this often per run, then game over
CHIP_PRICE = 600         # suggested price for game.buy_chip(price) (works once per run)
BAL = dict(
    # ---- sustain of the brothers
    shield_pool=20, shield_delay=8.0, shield_rate=2.5,      # Schildemitter: was 25, after 5 s, 6 per second
    regen_delay=8.0, regen_rate=0.8, regen_cap=0.6,         # Nanoschwarm: was 1.5/s up to full health
    medic_rate=0.5, medic_cap=0.5,                          # Straßendoc passive: was 0.8/s up to full health
    vamp_heal=5, lifesteal_heal=4, killheal_cd=2.0,         # Blutfilter 10 -> 5, Zuckerstange 8 -> 4, one kill-heal per 2 s
    heal_medkit=45, heal_cookie=12, heal_wine=20, heal_ability=30, shield_cell=35, shield_cell_cap=60,
    heal_loot_keep=0.45,     # share of the free healing pickups that really appear (the rest turns into ammo / credits)
    hp_mod=25,               # Titanknochen: +25 max health and 25 healed (was +35 and a full heal)
    dr_cap=0.42,             # class armour + Subdermal-Panzer + Bruderherz together never take off more than this
    dmg_cap=2.6,             # all damage bonuses of a brother multiplied (without the ambush / cloak bonus)
    # ---- enemies keep up with the implants (average mods of both brothers): health and damage per hit, never speed
    mod_hp=0.03, mod_max=16, mod_dmg=0.012, boss_mod_hp=0.035, boss_dmg=1.12, boss_mod_dmg=0.02,
    elite_mods=0.006,        # extra elite chance per average mod on floors 6+
    # ---- allies help, they do not carry
    ally_dmg=0.55, ally_stun=0.3, ally_leash=340, hack_life=25.0, rudi_fight=30.0, rudi_rest=40.0,
    # ---- outlier weapons
    rail_charge=0.45, rail_falloff=0.6, rail_max=3, rail_wall=0.6,
    saw_heat_s=3.2, saw_lock_s=2.2, saw_cool=0.45,
    # ---- bosses
    boss_stun_max=0.5, boss_stun_cd=9.0, boss_guard_dr=0.3, boss_p3=0.35,
    # ---- early floors: a little more ammo from kills, one free weapon near the start
    early_floors=3, early_ammo=0.27,
)
CALM.update(elite_late=0.02)  # + Hauptwurf in game.py: spaet ~18 % Elites, nicht ~42 %
NPCS['krampus'].update(hp=2500)                  # was 2100: the fight was over in half a minute against a late build
# Polarstern: still one line of light through everything - but it has to charge, holds two shots and reloads slowly;
# every further body and every wall on the line takes power out of the beam.
WEAPONS['railgun'].update(dmg=110, rate=1.1, ammo=12, mag=2, reload=2.2,
                          desc='Lädt kurz auf, 2 Schuss, lädt lange nach. Strahl durch Wände und bis zu 3 Gegner - jeder weitere bekommt weniger ab.')
WEAPONS['chainsaw']['desc'] = 'Gedrückt halten. Sägt sich durch alles - überhitzt aber nach 3 s und braucht dann 2 s Pause.'
WEAPONS['candycane']['desc'] = 'Süß. Kills heilen dich ein wenig.'
WEAPONS['giftgun'].update(dmg=36)                                  # was the weakest tier-3 gun by far
WEAPONS['minigun'].update(dmg=8)
WEAPONS['rifle'].update(dmg=19)                                    # was 22: 1.3 s per floor-8 guard, far ahead of every other gun
ITEMS['medkit']['desc'] = 'Heilt 45 LP. Selten - gut überlegen, wann.'
ITEMS['cookie']['desc'] = 'Heilt 12 LP. Rentiere lieben ihn.'
ITEMS['gluehwein']['desc'] = 'Heilt 20 LP, 20s +40% Schaden, leicht wackelig.'
ITEMS['shield']['desc'] = '+35 Schild (höchstens 60).'
MODS['hp']['desc'] = '+25 max. Leben, heilt 25 LP.'
MODS['vamp']['desc'] = 'Nahkampf-Kills heilen 5 LP (höchstens alle 2 s).'
MODS['regen']['desc'] = 'Nach 8 s ohne Treffer: regeneriert langsam bis 60% Leben.'
MODS['shield']['desc'] = '20 Schild. Lädt sich erst nach 8 s ohne Treffer langsam wieder auf.'
MODS['armor']['desc'] = '-20% erlittener Schaden (alle Panzerungen zusammen höchstens -42%).'
MODS['melee']['desc'] = '+40% Nahkampfschaden, +30% Reichweite.'
MODS['drone']['desc'] = 'Kleine Drohne schießt auf Gegner in der Nähe. Hilft, trägt aber keinen Kampf.'
# class abilities: one plain sentence that says what the ability is FOR (the courier's was understood after 35 minutes)
CLASSES['runner'].update(adesc='Blitzschritt: springt ein Stück in Blickrichtung - DURCH Gegner und Kugeln hindurch. Alle auf der Linie '
                               'bekommen einen Schock. Zum Entkommen oder um hinter Gegner zu kommen. Bosse lassen dich abprallen.')
CLASSES['hacker'].update(adesc='Netzläufer-Scan: Ziele nach Blickrichtung, RAM-Budget 10 (regeneriert), X wechselt Quickhack Übernahme/Kurzschluss/Überhitzung/Systemreset. Trace steigt, Gegenhack möglich. '
                               'An Terminals hackt jede Klasse taktisch mit X-Modus, Kosten und Risiko.')
CLASSES['tank'].update(adesc='Rammbock: stürmt geradeaus durch Wände, Türen und Gegner. Macht eigene Eingänge und wirft alles um.')
CLASSES['medic'].update(cd=17.0, adesc='Nanowolke: heilt alle im Kreis um 30 LP und stellt einen Gefallenen sofort wieder auf.',
                        passive='Wiederbeleben doppelt so schnell. Regeneriert langsam bis 50% Leben. Startet mit Pistole + Sandmännchen.')
CLASSES['ghost'].update(adesc='Tarnfeld: 6 s unsichtbar und schneller - Gegner verlieren dich. Der erste Treffer aus der Tarnung macht x3 Schaden.')
CLASSES['pyro'].update(adesc='Böllerwurf: wirft eine Sprengladung, die Wände, Türen und Gruppen wegräumt. Abstand halten!')
CLASSES['santa'].update(adesc='Bescherung: wirft Sprenggeschenke nach vorn und legt drei Päckchen (Heilung, Munition ...) hinter dich.')
# first-use hint per class (toast the first time a brother presses the ability in a run; split-screen shows ~60 characters)
ABILITY_HINT = {
    'runner': 'Blitzschritt: Sprung DURCH Gegner und Kugeln, schockt.',
    'hacker': 'Scan + RAM + Quickhacks (X): Ziele nach Blickrichtung, nicht alles automatisch.',
    'tank': 'Rammbock: geradeaus durch Wände, Türen und Gegner.',
    'medic': 'Nanowolke: heilt beide im Kreis, stellt den Bruder auf.',
    'ghost': 'Tarnfeld: 6 s unsichtbar - erster Treffer dreifach.',
    'pyro': 'Böllerwurf: prallt ab, sprengt Wände. Abstand halten!',
    'santa': 'Bescherung: Sprenggeschenke nach vorn, Päckchen hinter dir.',
}
TIPS += [
    'Klon-Chips retten euch, wenn niemand mehr steht. Koop: zwei, Singleplayer: drei.',
    'Heilung ist knapp: ein Medkit ist eine Entscheidung. Schild und Regeneration brauchen 8 s Ruhe.',
    'Bosse lassen sich nicht einfrieren und kaum betäuben. Grüner Ring = er erholt sich, jetzt ran.',
    'Verbündete helfen nur kurz: gehackte Roboter brennen nach 25 s durch, Rudi braucht Pausen.',
]

# ---------------------------------------------------------------- round 3, area E: people who sell things, gangs
NPCS.update({
    'armorer':     _n('Panzerschmiedin', 90, 115, 'flesh', 'civil', flee=True),
})
BARKS.update({
    'armorer': ['Platten halten, was Haut nicht hält.', 'Kevlar ist auch nur Stoff mit Abitur.', 'Einmal festschnallen - hält bis zum nächsten Treffer.'],
    'cop_leave': ['Einsatz beendet. Abrücken.', 'Zurück zum Wagen.', 'Hier ist nichts mehr.'],
})

# ---------------------------------------------------------------- Schwächen-Runde 2026-12-26
# Heilung war halbiert und nur 2 Chips: auf Ebene 5/10 laut Bot zu hart. Chips bleiben 2 (Wunsch der Brüder),
# aber Heil-Beute erscheint öfter und ein Medkit trägt weiter. Weiter knapp, nur nicht mehr unfair (W-09/W-20).
BAL.update(heal_loot_keep=0.65, heal_medkit=55)
ITEMS['medkit']['desc'] = 'Heilt 55 LP. Selten - gut überlegen, wann.'
AFFIXES.pop('schnell', None)    # W-10: schwerer über Leben/Panzerung/Stellung, nie über Tempo
# Elite-Affixe ehrlich (28.12.): Zahlen eine Quelle fuer Ausfuehrung,
# Beschreibung und Tests. Kein Affix macht Angriffe schneller (W-10).
BAL.update(
    affix_panzer_hp=1.8,                       # +80% Leben, Koerper wird Panzerung
    affix_schild=40.0, affix_schild_delay=3.0, affix_schild_rate=20.0,
    affix_tarn_alpha=28, affix_tarn_near_alpha=110, affix_tarn_near=130,
    affix_sprung_cd=4.5, affix_sprung_melee=(130, 300), affix_sprung_ranged=170,
    affix_feuer_radius=75, affix_feuer_dmg=22,
    affix_frost_chill=2.0, affix_frost_nova_radius=120, affix_frost_nova_chill=3.0,
    affix_vampir_frac=0.5,                     # heilt 50% des echten LP-Schadens
)
AFFIXES['panzer']['desc'] = '+80% Leben, Körper zählt als Panzerung (Energie wirkt, Klinge weniger).'
AFFIXES['schild']['desc'] = '40 Schild, lädt nach 3 s ohne Treffer mit 20/s wieder auf.'
AFFIXES['tarn']['desc'] = 'Fast unsichtbar, bis er nah ist (130 px), angreift oder getroffen wird.'
AFFIXES['sprung']['desc'] = 'Springt alle 4,5 s auf dich zu oder seitlich weg.'
AFFIXES['feuer']['desc'] = 'Angriffe sind Feuer und zünden; beim Tod Explosion (22 Schaden, Abstand halten).'
AFFIXES['frost']['desc'] = 'Treffer kühlen dich 2 s (langsamer); beim Tod Kältewelle 3 s in der Nähe.'
AFFIXES['vampir']['desc'] = 'Heilt sich um die Hälfte des Schadens, der wirklich durchkommt.'
TIPS += ['Elite-Namen über dem Kopf sind ihre Implantate: Panzerhaut, Schildgenerator, Tarnhaut, '
         'Sprungbeine, Brandsatz, Kryo-Adern, Blutpumpe. Cyberpsychos tragen zwei davon.']

# ---------------------------------------------------------------- Cyberpsycho-Runde 2026-12-26
TIPS += [
    'Cyberpsychos jagen Bewohner. Wer sie befreit, muss sie danach stoppen, sonst wüten sie in der Stadt.',
    'Cyberpsycho-Fähigkeiten sind angesagt: Treffer bricht die Ansage. Mantis springt, Sandevistan weicht aus, Schockwelle braucht Abstand.',
    'Gepanzerte Cyberpsychos: Schock und Explosion wirken besser als normale Kugeln.',
]

# Netzlaeufer-Quickhacks (28.12.): genau EIN Ziel nach Blickrichtung, nie Flaechen-Automatik.
# X wechselt abseits von Terminals den Quickhack, am Terminal den taktischen Terminal-Modus.
QUICKHACKS = (
    ('takeover', 'Übernahme', 'Roboter/Geschütze kämpfen kurz für euch, Kameras/Safes/Mainframe werden übernommen, Implantate werden blockiert.'),
    ('short', 'Kurzschluss', 'Betäubt Gegner und legt Systeme kurz lahm; Generatoren bekommen schweren Schaden.'),
    ('overheat', 'Überhitzung', 'Setzt Gegner in Brand und schmilzt Generatoren/Sicherheit; laut und sichtbar.'),
    ('reset', 'Systemreset', 'Lange Betäubung ohne Schaden, Kameras aus, Safes/Mainframe leise öffnen.'),
)
CLASSES['hacker'].update(adesc='Netzläufer-Scan: Die Klammer zeigt vor F genau das Ziel in Blickrichtung (Gegner, Roboter, Kamera, Safe, Generator, Mainframe) '
                               'mit RAM-Kosten, Wirkung, Trace und Alarm/Gegenhack. RAM-Budget 10 regeneriert, X wechselt abseits von Terminals '
                               'Übernahme/Kurzschluss/Überhitzung/Systemreset. Am Terminal wechselt X stattdessen den taktischen Terminal-Modus.')
ABILITY_HINT['hacker'] = 'Klammer = Ziel, Kosten und Folge. F hackt genau dieses Ziel, X wechselt den Quickhack.'

# ---------------------------------------------------------------- Cyber-Mods ehrlich (28.12.)
# Eine Zahlenquelle fuer Ausfuehrung (actors/game) und Upgrade-Karte
# (ui.mod_truth): Was die Karte verspricht, ist das, was der Code tut.
BAL.update(
    crit_chance=0.2, crit_mult=2.0,
    armor_mult=0.8, brother_dmg_mult=1.2, brother_dr_mult=0.85,
    brother_range=260.0,
    ammo_free_chance=0.2, ammo_gain_mult=1.5,
    cool_cdr=1.43, ricochet_bounces=1,
    boom_radius_mult=1.35, boom_kill_chance=0.2,
    boom_kill_radius=70.0, boom_kill_dmg=30.0,
    frost_slow_s=1.5, frost_boss_slow_s=2.0, frost_slow_mult=0.55,
    frost_freeze_chance=0.1, frost_freeze_s=4.0,
    second_frac=0.4, second_invuln_s=1.5,
    magnet_range=150.0, credit_range=70.0, magnet_mult=1.25,
    berserk_frac=0.35, berserk_dmg_mult=1.5, berserk_speed_mult=1.2,
    drone_dmg=7.0, drone_cd=0.55, drone_retry_s=0.25, drone_range=330.0,
    thorns_dmg=14.0, dodge_cd_mult=0.65,
    melee_dmg_mult=1.4, melee_reach_mult=1.3, speed_mult=1.12,
)
MODS['crit']['desc'] = '20% Chance auf doppelten Schaden (Gesamtbonus höchstens ×2,6).'
MODS['armor']['desc'] = '-20% erlittener Schaden (alle Panzerungen zusammen höchstens -42%).'
MODS['ammo']['desc'] = 'Munition aus Pickups/Händler +50%. 20% der Schüsse kosten nichts.'
MODS['cool']['desc'] = 'Fähigkeit lädt schneller: Wartezeit ×0,70 (Stim/Wärme ändern sie weiter).'
MODS['ricochet']['desc'] = 'Normale, durchschlagende, Schlaf- und Frostkugeln prallen 1× von Wänden ab. Spezialgeschosse unverändert.'
MODS['regen']['desc'] = 'Nach 8 s ohne Treffer: +0,8 LP/s bis 60% Leben.'
MODS['boom']['desc'] = 'Deine Explosionen: Radius +35% (Kill-Explosion: 70 px Basis, 30 Schaden, 20% je Kill).'
MODS['frost']['desc'] = 'Direkte Treffer: Gegner 1,5 s auf 55% Tempo, 10% frieren 4 s ein. Bosse/Psychos frieren nicht ein.'
MODS['second']['desc'] = '1× pro Ebene: statt zu Boden zu gehen, 40% Leben und 1,5 s unverwundbar.'
MODS['magnet']['desc'] = 'Credits fliegen aus 150 statt 70 px her. +25% Credits, Rest-Cent wird mitgenommen.'
MODS['berserk']['desc'] = 'Unter 35% Leben: +50% Schaden (Gesamtbonus höchstens ×2,6), +20% Tempo.'
MODS['drone']['desc'] = 'Drohne: 7 Schaden alle 0,55 s auf feindliche Gegner mit Sichtlinie, Kantenabstand bis 330 px.'
MODS['thorns']['desc'] = 'Nahkampf-Angreifer bekommt 14 Schock (betäubt kurz).'
MODS['dodge']['desc'] = 'Ausweichrolle: Wartezeit -35%, wehrt Kugeln ab (zurückgeworfen).'
MODS['shield']['desc'] = 'Sofort bis 20 Schild. Lädt nach 8 s ohne Treffer bis 20 auf (+2,5/s); Zellen/Platten darüber bleiben, laden nicht nach.'
MODS['brother']['desc'] = 'Stehender Bruder unter 260 px neben dir: +20% Schaden, -15% erlittener Schaden.'


# ---------------------------------------------------------------- Klassen ehrlich (28.12.)
# Eine Zahlenquelle fuer Klassenkarte, Hinweise und Ausfuehrung.
# Ueberraschung/Zustand multiplizieren sich nie: Tarnungs-Angriff,
# Ahnungslos, Schlaf und Gefroren geben nur den hoechsten einzelnen
# Faktor (frueher Tarnung x3 * ahnungslos x3 * Schlaf x2 = x18).
BAL.update(
    runner_dodge_cd=0.9, runner_dodge_mult=0.6,
    dash_steps=11, dash_step=17.0, dash_damage=22, dash_invuln=0.35,
    hacker_door_hold=0.35, hacker_safe_hold=0.4,
    hacker_terminal_hold=0.4, hacker_atm_hold=0.4,
    hacker_mainframe_hold=1.2, hacker_sight_x=520, hacker_sight_y=420,
    tank_dr_mult=0.75, charge_seconds=0.42, charge_speed=640.0,
    charge_damage=45, charge_invuln=0.55,
    revive_base_seconds=2.2, medic_revive_mult=0.5,
    heal_radius=260.0, heal_revive_frac=0.4,
    cloak_seconds=6.0, cloak_speed_mult=1.3,
    ambush_mult=3.0, unaware_ghost_mult=3.0, unaware_mult=2.0,
    sleep_mult=2.0, frozen_mult=3.0,
    pyro_explosive_mult=0.5, pyro_nade_damage=65,
    santa_gift_count=5, santa_gift_damage=40, santa_pack_count=3,
)
CLASSES['runner'].update(
    adesc='Blitzschritt: bis 3,9 m in Blickrichtung durch Gegner/Kugeln, 22 Schock auf der Linie, 0,35 s unverwundbar. Wand/Boss stoppt ihn.',
    passive='Tempo 265. Ausweichrolle: 0,54 statt 0,90 s Wartezeit.')
CLASSES['hacker'].update(
    adesc='Netzläufer-Scan: Die Klammer zeigt vor F genau das Ziel in Blickrichtung (Gegner, Roboter, Kamera, Safe, Generator, Mainframe) mit RAM-Kosten, Wirkung, Trace und Alarm/Gegenhack. RAM-Budget 10 regeneriert, X wechselt abseits von Terminals Übernahme/Kurzschluss/Überhitzung/Systemreset. Am Terminal wechselt X stattdessen den taktischen Terminal-Modus.',
    passive='Hacken: Tür 0,35 s, Safe/Terminal/Geldautomat 0,40 s, Mainframe 1,20 s. Feindliche Nicht-Fliehende (520×420 px) sind durch Wände markiert.')
CLASSES['tank'].update(
    adesc='Rammbock: 0,42 s geradeaus, bricht Wände/Türen/Props, 45 Wucht je Gegner-Kontakt, 0,55 s unverwundbar und laut.',
    passive='150 Leben, Tempo 210. Erlittener Schaden ×0,75; alle Panzerungen zusammen höchstens -42%.')
CLASSES['medic'].update(
    adesc='Nanowolke: Brüder bis 5,4 m heilen 30 LP und Brand geht aus; ein liegender Bruder im Kreis steht mit 40% Leben auf.',
    passive='Aufhelfen 1,10 statt 2,20 s. Nach 8 s ohne Treffer +0,5 LP/s bis 50% Leben. Startet mit Pistole + Sandmännchen.')
CLASSES['ghost'].update(
    adesc='Tarnfeld: 6 s unsichtbar, +30% Tempo, Gegner verlieren dich. Erster direkter Angriff ×3 insgesamt; stapelt nicht mit ahnungslos/Schlaf/gefroren.',
    passive='Schritte machen keinen Lärm. Direkter Treffer auf Ahnungslose ×3 statt ×2; Bosse/Fliehende geben keinen Ahnungslos-Bonus.')
CLASSES['pyro'].update(
    adesc='Böllerwurf: Sprengladung mit 65 Explosivschaden; bricht Wände/Türen und trifft Gruppen. Abstand halten!',
    passive='Eigenes Feuer schadet dir nicht. Explosivschaden an dir wird halbiert.')
CLASSES['santa'].update(
    adesc='Bescherung: 5 Sprenggeschenke nach vorn (40 Explosivschaden), 3 Päckchen hinter dich (Medkit/Munition/Lebkuchen/Glühwein/Schildzelle).',
    passive='Ho. Ho. Ho. Keine zusätzliche Passive; die Stärke sind Bescherung, Geschenkwerfer und Zuckerstange.')
ABILITY_HINT.update(
    runner='Blitzschritt: bis 3,9 m durch Gegner/Kugeln, 22 Schock.',
    tank='Rammbock: 0,42 s durch Wände/Türen, 45 Wucht je Kontakt.',
    medic='Nanowolke: bis 5,4 m +30 LP, Bruder steht mit 40% auf.',
    ghost='Tarnfeld: 6 s, erster direkter Angriff x3 insgesamt.',
    pyro='Böllerwurf: 65 Explosivschaden. Abstand halten!',
    santa='Bescherung: 5 Sprenggeschenke vorn, 3 Päckchen hinten.')

# ---------------------------------------------------------------- Waffen ehrlich (28.12.)
BAL.update(chain_max=4, chain_falloff=0.8, chain_jump=190.0,
           chill_hit=0.9, chill_freeze=2.2,
           shock_stun_robot=1.1, shock_stun_flesh=0.45, shock_stun_boss_mult=0.3,
           melee_stun_s=0.7, spinup_s=0.55,
           rocket_radius=105.0, nade_radius=95.0, gift_radius=80.0,
           gift_tile_chance=0.5, gift_loot_chance=0.25,
           bounce_nade_bounces=3, saw_bounces=4)
WEAPONS['snowgun']['desc'] = 'Kälte stapelt sich: 3 Treffer frieren ein (4 s). Bosse/Psychos werden nur langsamer. Gefrorene: Nahkampf x3.'
WEAPONS['iceblade']['desc'] = 'Friert bei Treffer sofort 4 s ein. Bosse/Psychos werden nur langsamer.'
WEAPONS['tesla']['desc'] = 'Blitz springt auf bis zu 4 Ziele, jedes nächste -20% Schaden. Verschont Passanten, betäubt.'
WEAPONS['candycane']['desc'] = 'Süß. Nahkampf-Kills heilen 4 LP, höchstens alle 2 s.'
WEAPONS['giftgun']['desc'] = 'Geschenk explodiert (80 px). 25% Chance auf Lebkuchen, Munition oder Medkit.'
WEAPONS['launcher']['desc'] = 'Granaten prallen 3x ab, explodieren dann (95 px) - auch um Ecken.'
WEAPONS['minigun']['desc'] = 'Braucht 0,55 s Anlauf, macht langsam, hört nicht auf.'
WEAPONS['bat']['desc'] = 'Schleudert Gegner weg, betäubt 0,7 s (Bosse nicht).'
WEAPONS['baton']['desc'] = 'Betäubt 0,7 s (Bosse nicht). Brät Roboter.'

# ---------------------------------------------------------------- Schadensarten ehrlich (28.12.)
# Koerperwerte stehen auf Klassenkarte und Pickup (dtype_truth), nicht
# nur als vager Tipp. Betäubung: Schlaf-Sekunden eine Quelle fuer
# Ausfuehrung (game.hurt) und Anzeige.
BAL.update(tranq_sleep_flesh=14.0, tranq_sleep_armor=7.0)
# Status ehrlich (28.12.): Brand-Zahlen eine Quelle fuer Ausfuehrung
# (actors.tick_status, game.hurt), HUD-Chips und LIESMICH. Tick-Schaden
# laeuft weiter durch die Feuer-Koerperwerte (Fleisch 150%, Roboter 40%).
BAL.update(burn_tick_dmg=5.0, burn_tick_s=0.25, burn_s=2.5,
           burn_s_player=1.5, burn_flame_cap=2.0, burn_flame_add=0.12,
           burn_s_overheat=4.0, burn_s_zone=1.0, fire_zone_tick_dmg=7.0)
TIPS[TIPS.index('Schock-Waffen zerlegen Roboter. Energie durchschlägt Panzerung. Feuer liebt Fleisch.')] = (
    'Schadensart zählt: Schock Roboter 220%, Energie Panzerung 150%, '
    'Feuer Fleisch 150% aber Roboter nur 40%. Die Waffenzeile nennt alle Körperwerte.')
TIPS.append('Schild frisst Schaden, auch Brand über Zeit. Status wie Brand, '
            'Kälte und Schock wirkt trotzdem; die Schadenszahl nennt den Schildanteil.')
TIPS.append('Status steht ehrlich da: Brand/Eingefroren/Betäubt/Schlaf/Langsam '
            'mit Restsekunden im Panel und über dem Kopf, Kälte mit den Treffern bis zum Einfrieren.')

# Verbündete ehrlich (28.12.): Dauer/Ende eine Quelle fuer Vorschau,
# Ausfuehrung, Statuszeile und Tipp. Gehackte Roboter brennen nach
# der Uebernahme durch (kein Loot), Geschuetze sind danach kurz aus,
# Terminal-Drohnen halten laenger als Quickhack-Roboter.
BAL.update(ally_turret_life=25.0, ally_turret_rest=3.0,
           ally_terminal_drone_life=30.0)

# Zeugen ehrlich (28.12.): Nur wache Zivilisten/Polizisten mit echter
# Sichtlinie melden eine Tat und verraten den Tatort. Schlaf, Betäubung
# und Einfrieren verhindern die Meldung; Rudi und Gefangene melden nie.
# Ohne Zeugen bleibt nur ein Gerücht (Verdacht steigt wenig, die Polizei
# kennt den Ort nicht). Ein Polizist als Opfer meldet per Funk/Dispatch
# (volle Punkte), verrät ohne Zeugen aber auch keinen Ort.
BAL.update(witness_range=560.0, witness_many=3, witness_many_mult=1.25,
           crime_unseen_mult=0.2, crime_known_s=10.0,
           police_known_base_s=9.0, police_known_per_star_s=1.0,
           police_seen_wanted_base_s=32.0, police_seen_wanted_per_star_s=5.0)
# Kameras ehrlich (28.12.): Erkennung ist sichtbar statt 3-px-Punkt mit
# zufaelligem Startwert. Nur Sperrbereich oder Fahndung + Sichtlinie +
# Reichweite zaehlt; Tarnung verhindert Erkennung, Sensorblindheit macht
# sie ehrlich langsamer statt unsichtbar. Alarm meldet den Bruder-Ort
# (Suchanker), nicht die Kamera-Position.
BAL.update(camera_range=190.0, camera_detect_s=1.1,
           camera_blind_detect_s=4.9, camera_forget_s=2.2)
# Geschuetze ehrlich (28.12.): Reichweite/Zielen/Schaden waren versteckte
# Literale, "Sensoren blind" galt fuer Geschuetze gar nicht (sie feuerten
# weiter), die Aktivierung (nur Alarm/Sperrbereich, ab Ebene 9 immer) und
# die Aus-Restzeit waren unsichtbar, der erste Schuss kam ohne Telegraph.
# Jetzt eine Quelle fuer Ausfuehrung, Label, Vorschau, Tipp und LIESMICH;
# feindliche Kadenz/Kugeltempo bleiben in CALM (Ruhe-Durchgang).
BAL.update(turret_range=330.0, turret_turn=3.0, turret_lock_arc=0.2,
           turret_lock_s=0.45, turret_cd_ally=0.32,
           turret_speed_ally=430.0, turret_dmg_base=6.0,
           turret_dmg_floor=0.4, turret_dmg_mult_hostile=1.6,
           turret_life_ally=1.2, turret_life_hostile=1.9)
# Laerm ehrlich (28.12.): Waffenkarte nennt den Grundradius (Laut Xm),
# aber Waende daempften gar nicht, betaeubte/eingefrorene Gegner hoerten
# mit und suchten, und die eigene Fraktion suchte den eigenen Schuetzen.
# Jetzt: ohne Sichtlinie nur noise_wall_mult des Radius, Schlaf/Betaeubung/
# Einfrieren hoert nichts, eigene Fraktion sucht nicht den eigenen Laerm.
# Regen/Sturm daempfen weiter ueber weather.noise_mult.
BAL.update(noise_wall_mult=0.45, noise_search_s=6.0,
           noise_step_radius=70.0)
# Wahrnehmung ehrlich (28.12.): Gegner sahen 360 Grad sofort auf volle
# Sichtweite -- von hinten anschleichen ging nur mit Tarnung, und der
# Alarm sprang im selben Moment auf die ganze Fraktion. Jetzt echtes
# Sichtfeld (150 Grad, alarmiert/Psycho/Verbündete 220 Grad), Nahbereich
# 95 px in jede Richtung, und Verdacht baut sich sichtbar auf: nah
# 0,35 s, am Sichtrand 1,5 s, am Feldrand langsamer. Erst bei vollem
# Verdacht wird es Kampf + Alarmierung; Weggehen lässt ihn in 2,5 s
# vergessen. Tarnung bleibt bis 50 px unsichtbar.
BAL.update(sight_fov_half=1.31, sight_alert_fov_half=1.92,
           sight_close=95.0, sight_cloak=50.0,
           detect_near_s=0.35, detect_far_s=1.5,
           detect_edge_mult=1.6, detect_alert_mult=0.35,
           detect_psycho_mult=0.6, suspicion_decay_s=2.5,
           suspicion_stare=0.3)
# Leichen ehrlich (28.12.): Tote wurden nur als Bild in die Welt
# gestempelt -- Patrouillen liefen ueber den Koerper hinweg, ohne
# etwas zu merken, leises Toeten hatte keine Spur. Jetzt bleibt jede
# Leiche (Roboter: Wrack) als Fundort liegen: nur wach, im Sichtfeld
# und mit Sichtlinie wird sie in body_detect_s erkannt (Verdacht
# sichtbar), dann sucht die eigene Fraktion body_search_s am Ort,
# Zivilisten fliehen und melden ungesehene Zivil-/Polizei-Tote.
BAL.update(body_sight=340.0, body_detect_s=0.9, body_search_s=9.0,
           body_decay_s=2.5)
TIPS.append('Leichen ehrlich: Tote bleiben als Fundort liegen. Wer wach '
            'im Sichtfeld (bis 340 px, Sichtlinie) hinsieht, erkennt '
            'die Leiche in 0,9 s (Verdacht ueber dem Kopf) - dann sucht '
            'die eigene Fraktion 9 s den Ort ab, Zivilisten fliehen '
            'und melden ungesehene Zivil- oder Polizei-Tote. Schlaf, '
            'Betaeubung, Einfrieren und Waende verhindern den Fund.')
TIPS.append('Wahrnehmung ehrlich: Gegner sehen in einem Sichtfeld vor '
            'sich (150 Grad), nicht durch den Rücken. Nur bis 95 px '
            'bemerken sie euch in jede Richtung. Verdacht (? und Prozent '
            'über dem Kopf) baut sich auf: nah in 0,35 s, am Sichtrand '
            'in 1,5 s. Erst dann alarmieren sie ihre Fraktion. '
            'Weggehen lässt den Verdacht in 2,5 s vergessen, von hinten '
            'bleibt der Hinterhalt möglich.')
TIPS.append('Lärm ehrlich: Die Waffenkarte nennt den Grundradius (Laut Xm). '
            'Wände dämpfen ihn auf 45 %, Regen und Sturm machen ihn '
            'kleiner. Schlafende, betäubte oder eingefrorene Gegner hören '
            'nichts. Wer Lärm hört, sucht 6 s am Lärmort (? über dem Kopf). '
            'Schritte hört man nur bis 70 px, Schatten-Klasse und Tarnung '
            'machen Schritte lautlos.')
TIPS.append('Geschütze ehrlich: Feindliche Geschütze zielen bis 330 px mit '
            'Sichtlinie, aber nur bei Alarm oder im Sperrbereich (ab Ebene 9 '
            'immer) - sonst steht BEREIT darüber. ZIELT nennt die Sekunden '
            'bis zum Schuss (mindestens 0,45 s Anvisieren), die Ziellinie '
            'zeigt die Richtung. Blinde Sensoren sehen euch wirklich nicht: '
            'feindliche Geschütze erfassen dann kein Ziel, eure eigenen '
            'feuern weiter. AUS nennt die Restsekunden.')
TIPS.append('Kameras ehrlich: Im Sperrbereich oder bei Fahndung erkennen '
            'sie euch bis 190 px mit Sichtlinie - die Anzeige ueber der '
            'Kamera zeigt die Restzeit bis zum Alarm (1,1 s, bei blinden '
            'Sensoren 4,9 s). Tarnung verhindert Erkennung, Weggehen '
            'laesst sie in 2,2 s vergessen. Der Alarm meldet euren Ort, '
            'nicht den der Kamera.')
TIPS[TIPS.index('Zivilisten nicht verletzen - Zeugen melden Verbrechen, Sterne steigen langsam bis sechs.')] = (
    'Zeugen melden Verbrechen nur wach und mit Sichtlinie (bis 560 px): '
    'Schlaf, Betäubung oder Einfrieren verhindert die Meldung, Rudi und '
    'Gefangene melden nie. Ohne Zeugen nur Gerücht: Verdacht steigt wenig, '
    'die Polizei kennt den Tatort nicht. Sterne steigen langsam bis sechs.')
TIPS.append('Polizei-Wissen ist ehrlich: Schlafende, betäubte oder eingefrorene '
            'Polizisten sehen euch nicht. Ein falsches Signal wirkt nur unter '
            'fünf Sternen und endet, sobald euch ein wacher Polizist wirklich sieht.')
TIPS[TIPS.index('Verbündete helfen nur kurz: gehackte Roboter brennen nach 25 s durch, Rudi braucht Pausen.')] = (
    'Verbündete NPCs treffen mit 55% Schaden. Quickhack-Roboter/Geschütz: '
    '25 s für euch, Roboter brennt dann durch, Geschütz ist 3 s aus. '
    'Terminal-Drohnen 30 s. Rudi kämpft 30 s, pausiert 40 s. '
    'Eure Explosionen verletzen Verbündete nicht.')
# Bewusstlose ehrlich (28.12.): Schlafende/Betaeubte lagen wie Moebel
# in der Welt -- Patrouillen liefen vorbei, niemand weckte sie, leises
# Betaeuben hatte keine Spur. Jetzt wie Leichen: nur wach, im Sichtfeld
# (down_sight) und mit Sichtlinie wird ein Bewusstloser in
# down_detect_s erkannt (Verdacht sichtbar). Die eigene Fraktion (und
# Polizei bei jedem) geht hin und ruettelt ihn in down_wake_s wach
# (Schlaf/Betaeubung weg, down_groggy_s benommen, dann sucht er den
# Ort ab); Eingefrorene kann man nicht wachruetteln, da wird nur
# gesucht. Zivilisten wecken Zivilisten, fliehen aber vor einem
# bewusstlosen Polizisten und melden ihn. Schaden weckt weiter sofort
# (on_hit), kurze Kampf-Betaeubung laeuft vor der Erkennung aus.
BAL.update(down_sight=340.0, down_detect_s=0.9, down_decay_s=2.5,
           down_wake_range=70.0, down_wake_s=1.2, down_search_s=9.0,
           down_groggy_s=0.8)
TIPS.append('Bewusstlose ehrlich: Schlafende und Betäubte werden '
            'entdeckt wie Leichen (wach, Sichtfeld bis 340 px, '
            'Sichtlinie, 0,9 s Verdacht). Die eigene Fraktion geht hin '
            'und rüttelt sie in 1,2 s wach - danach suchen beide den '
            'Ort 9 s ab. Eingefrorene kann man nicht wachrütteln. '
            'Zivilisten wecken Zivilisten, fliehen aber vor einem '
            'bewusstlosen Polizisten und melden ihn. Schaden weckt '
            'sofort.')
# Koerper ziehen ehrlich (28.12.): Leichen/Bewusstlose wurden
# entdeckt, aber es gab kein Gegenmittel ausser Weglaufen. Jetzt E
# in der Naehe (drag_range): der Koerper folgt traege hinterher,
# der Bruder laeuft nur drag_speed_mult und kann nicht schiessen/
# schlagen/Faehigkeit/Item nutzen (Rolle laesst los). Schleifen ist
# hoerbar (drag_noise_radius, nur Kopfdrehen), Schlafende wachen
# beim Ziehen schneller auf (drag_sleep_extra zusaetzlich), schon
# Entdeckte bleiben entdeckt. E laesst wieder los.
BAL.update(drag_range=56.0, drag_speed_mult=0.45, drag_follow=34.0,
           drag_pull_speed=260.0, drag_noise_radius=120.0,
           drag_noise_every=0.6, drag_sleep_extra=0.5)
TIPS.append('Körper ziehen ehrlich: E bei einer Leiche oder einem '
            'Bewusstlosen zieht den Körper hinter euch her (E lässt '
            'los, Rolle lässt los). Ihr lauft dann nur 45 % Tempo und '
            'könnt nicht schießen, schlagen oder Items nutzen. Das '
            'Schleifen hört man bis 120 px (Kopfdrehen), Schlafende '
            'wachen beim Ziehen schneller auf, schon Entdeckte bleiben '
            'entdeckt - verstecken lohnt sich vor der Patrouille, '
            'nicht danach.')
# Licht ehrlich (28.12.): Lampen/Neon/Feuer waren nur Deko -- ob ein
# Bruder im Lichtkegel oder im Dunkeln stand, aenderte an der
# Wahrnehmung nichts. Jetzt zaehlt die echte Licht-Exposure am Ort
# (statische Prop-Lichter, Soft-Summe, Ambient light_ambient):
# dunkel (<= light_dark_max) = Sichtweite x light_dark_sight_mult und
# Erkennung dauert x light_dark_detect_mult; hell
# (>= light_bright_min) = Sichtweite x light_bright_sight_mult und
# Erkennung x light_bright_detect_mult; dazwischen fliesst es ueber
# den Neutralpunkt light_neutral. Gilt fuer Gegner-Wahrnehmung,
# Kameras und Leichen-/Bewusstlosen-Fund. Der HUD-Chip
# Dunkel/Halbdunkel/Hell zeigt den echten Zustand am Bruder.
BAL.update(light_ambient=0.15, light_dark_max=0.30,
           light_neutral=0.50, light_bright_min=0.70,
           light_dark_sight_mult=0.65, light_bright_sight_mult=1.10,
           light_dark_detect_mult=1.70, light_bright_detect_mult=0.75)
# Dynamisches Licht ehrlich (28.12.): Muendungsfeuer, Explosion,
# EMP, Feuerzonen, brennende Figuren und Gewitterblitz verraten
# euch auch im Dunkeln -- unabhaengig von der Komfort-Einstellung
# Blitze (die darf nur das Bild, nie die Spielregeln aendern).
# Leise Waffen (Laerm <= dyn_muzzle_quiet_noise) blitzen klein und
# kurz, laute gross und laenger; Waende blockieren dynamisches
# Licht (Sichtlinie), anders als das weiche Prop-Licht.
BAL.update(dyn_muzzle_quiet_noise=160.0, dyn_muzzle_quiet_r=70.0,
           dyn_muzzle_quiet_strength=0.35, dyn_muzzle_quiet_s=0.18,
           dyn_muzzle_loud_r=300.0, dyn_muzzle_loud_strength=0.85,
           dyn_muzzle_loud_s=0.45, dyn_explosion_r_mult=2.2,
           dyn_explosion_strength=0.95, dyn_explosion_s=0.7,
           dyn_emp_r_mult=1.6, dyn_emp_strength=0.8, dyn_emp_s=0.5,
           dyn_melee_r=110.0, dyn_melee_strength=0.6, dyn_melee_s=0.25,
           dyn_fire_zone_r=150.0, dyn_fire_zone_strength=0.75,
           dyn_burning_r=90.0, dyn_burning_strength=0.75,
           dyn_lightning_exposure=0.8)
TIPS.append('Dynamisches Licht ehrlich: Mündungsfeuer, Explosionen, '
            'EMP, Feuer und Gewitterblitze verraten euch auch im '
            'Dunkeln. Leise Waffen blitzen nur klein und kurz '
            '(0,18 s), laute groß bis 300 px für 0,45 s. Wände '
            'blockieren den Blitz, und wer brennt oder neben Feuer '
            'steht, ist hell. Die Komfort-Einstellung Blitze ändert '
            'nur das Bild, nie diese Regel.')
# Fussspuren ehrlich (28.12.): Spuren im tiefen Schnee waren nur
# Deko-Stempel. Jetzt verraten frische Spuren die Laufrichtung:
# Patrouillen (Gang/Konzern/Polizei/Psycho), die sie wach im
# Sichtfeld mit Sichtlinie sehen, folgen ihr. Kaelte haelt sie
# track_life_s, Schneefall/Regen/Sturm loeschen schneller,
# Jahreszeit schmilzt (Sommer fast sofort). Schleifspur beim
# Koerper-Ziehen haelt doppelt und faellt schneller auf.
# Tarnung loescht keine Spur -- Fuesse sind physisch.
BAL.update(track_life_s=45.0, track_sight=300.0,
           track_detect_s=1.4, track_follow_s=7.0,
           track_fresh_min=0.35, track_ahead=130.0,
           track_drag_life_mult=2.0, track_drag_detect_mult=0.55,
           track_max=240)
TIPS.append('Fußspuren ehrlich: Im tiefen Schnee bleiben eure '
            'Spuren 45 s lesbar - Patrouillen, die frische Spuren '
            'sehen, folgen der Laufrichtung. Schneefall, Regen '
            'und Sommer löschen sie schneller, Eis und Straße '
            'tragen keine. Tarnung löscht keine Spur, und die '
            'Schleifspur beim Körper-Ziehen hält doppelt so '
            'lang. Plant den Rückweg über Eis oder Straße.')
# Blutspur ehrlich (28.12.): Blut war nur ein Stempel am Todesort.
# Wer unter blood_frac Leben faellt und sich bewegt, tropft echt:
# Patrouillen folgen frischem Bruder-Blut in Laufrichtung, eigene
# Fraktion sucht bei eigenem Blut, Polizei bei jedem, Zivilisten
# fliehen. Heilen ueber die Schwelle stoppt neue Tropfen, alte
# bleiben lesbar; Regen waescht sie weg, Kaelte haelt sie.
# Roboter/Drohnen bluten nicht. Tarnung loescht kein Blut.
BAL.update(blood_frac=0.35, blood_heavy_frac=0.18,
           blood_drip_s=0.55, blood_heavy_drip_s=0.3,
           blood_life_s=60.0, blood_sight=320.0,
           blood_detect_s=1.1, blood_follow_s=8.0,
           blood_fresh_min=0.3, blood_ahead=140.0,
           blood_heavy_detect_mult=0.7, blood_move_min=30.0,
           blood_max=200)
TIPS.append('Blutspur ehrlich: Unter 35 % Leben tropft ihr beim '
            'Laufen Blut, unter 18 % deutlich mehr - der Chip '
            'Blutet im Panel warnt euch. Frische Tropfen bleiben '
            '60 s lesbar, Patrouillen folgen ihnen in eure '
            'Laufrichtung, Zivilisten fliehen davor. Heilen über '
            '35 % stoppt neue Tropfen, Regen wäscht alte weg, '
            'Tarnung löscht kein Blut.')
# Ablenkung ehrlich (28.12.): Es gab kein Schleich-Verb, um eine
# Patrouille wegzulocken -- nur Kampf, Tarnung oder Warten. Jetzt
# wirft G (Pad: L-Stick drücken) eine Flasche bis distract_range
# in Blickrichtung; sie fliegt echt, prallt an der ersten Wand
# ab und zerschellt dort. Der Aufprall ist Laerm am Aufprallort
# (nicht am Bruder): wache Patrouillen im Radius gehen suchen,
# Kampfgegner/Bosse/Schlafende ignorieren ihn, Zivilisten drehen
# nur den Kopf. Wiederholung macht misstrauisch: zweiter Trick
# in distract_memory_s halbiert die Suche, dritter wird erkannt
# und ignoriert. Abklingzeit je Bruder, Tarnung bleibt (leise
# Hand), Haende voll beim Koerper-Ziehen geht nicht.
BAL.update(distract_range=340.0, distract_speed=620.0,
           distract_cd=4.0, distract_noise=300.0,
           distract_search_s=7.0, distract_memory_s=20.0)
TIPS.append('Ablenkung ehrlich: G (Pad: L-Stick drücken) wirft '
            'eine Flasche bis 340 px in Blickrichtung. Sie '
            'zerschellt an der ersten Wand, und Patrouillen '
            'suchen 7 s am Aufprallort statt bei euch. '
            'Kampfgegner, Bosse und Schlafende ignorieren sie, '
            'Zivilisten drehen nur den Kopf. Derselbe Trick '
            'zweimal kurz hintereinander wirkt nur halb, '
            'beim dritten Mal wird er erkannt. 4 s Abklingzeit, '
            'Tarnung bleibt, mit Körper in den Händen geht '
            'es nicht.')
# Schleichen ehrlich (28.12.): Es gab Wahrnehmung, Licht, Laerm,
# Spuren und Ablenkung, aber keine Haltung, die all das aktiv
# nutzt -- nur Tarnung als Faehigkeit. Jetzt Strg halten (Pad:
# L-Stick halb): geduckt = sneak_speed_mult Tempo, Schritte nur
# sneak_step_mult des Laermradius, Gegner/Kameras sehen
# sneak_sight_mult weit und erkennen sneak_detect_mult langsamer,
# Nahbereich sneak_close_mult, Fussspuren flacher (sneak_track_*
# Lebensdauer/Erkennung). Rolle, Rammbock, Boden und Koerper-Ziehen
# beenden die Haltung ehrlich; Schiessen bleibt moeglich, aber
# Muendungsfeuer/Laerm verraten weiter wie bisher.
BAL.update(sneak_speed_mult=0.45, sneak_step_mult=0.35,
           sneak_sight_mult=0.72, sneak_detect_mult=1.65,
           sneak_close_mult=0.65, sneak_track_life_mult=0.55,
           sneak_track_detect_mult=1.5)
TIPS.append('Schleichen ehrlich: Strg halten (Controller: '
            'L-Stick nur halb drücken) duckt euch. Ihr lauft dann '
            'nur 45 % Tempo, Schritte hört man nur bis etwa 25 px, '
            'Gegner und Kameras sehen euch nur 72 % weit und '
            'erkennen euch 65 % langsamer, auch der Nahbereich '
            'schrumpft. Fußspuren im Schnee sind flacher und '
            'verblassen schneller. Rolle, Rammbock und '
            'Körper-Ziehen beenden das Schleichen; Schießen '
            'verrät euch weiter über Lärm und Mündungsfeuer.')
# Schloesser ehrlich (28.12.): Verriegelte Tueren hatten fuer
# Nicht-Netzlaeufer ohne Schluesselkarte nur Gewalt -- kein leiser
# Weg, obwohl Schleichen/Ablenkung/Deckung laengst da sind. Jetzt
# knackt E halten das Schloss in lockpick_hold s; alle
# lockpick_click_every s klickt es leise (lockpick_noise, nur
# Kopfdrehen, Wand daempft wie jeder Laerm). Geduckt mit Karte
# knackt statt die Karte zu verbrauchen (Karte sparen gegen Zeit
# und Klicks tauschen); Netzlaeufer hackt weiter schnell. Tarnung
# bricht beim Knacken (Haende am Schloss), Abbruch/Weggehen/
# Bodenlage setzt den Kanal ehrlich zurueck.
BAL.update(lockpick_hold=6.0, lockpick_noise=90.0,
           lockpick_click_every=1.5)
TIPS.append('Schlösser ehrlich: Verriegelte Türen könnt ihr '
            'mit E halten in 6 s knacken, auch ohne '
            'Schlüsselkarte. Alle 1,5 s klickt das Schloss '
            'leise - nahe Patrouillen drehen den Kopf, Wände '
            'dämpfen. Geduckt knackt ihr auch mit Karte, statt '
            'sie zu verbrauchen; stehend öffnet die Karte '
            'sofort. Der Netzläufer hackt Türen weiter in '
            'unter einer Sekunde. Tarnung bricht beim Knacken.')
# Niederschlag ehrlich (28.12.): Geduckt (oder getarnt) von hinten
# war Nahkampf immer ein Meuchel-Kill (x3) -- kein nichttoedlicher
# Schleich-Weg, obwohl Bewusstlose entdeckt/wachgeruettelt/gezogen
# werden. Jetzt startet Nahkampf in takedown_range hinter einem
# ahnungslosen Ziel (Verdacht < takedown_suspicion_max, kein Kampf/
# Alarm) einen Kanal takedown_hold s: Mensch schlaeft
# takedown_sleep_s, Roboter ist takedown_robot_stun_s aus (EMP-Griff).
# Schwere/Elite-Ziele dauern laenger und wachen frueher auf,
# Boss/Psycho/Flieger/Verbuendete/Geiseln sind ehrlich immun (dann
# bleibt es der normale Schlag). Kampf-Laerm takedown_noise am Ort,
# Zeugen melden wie bei jedem Angriff (Opfer selbst nicht: es
# schlaeft schon), Tarnung bricht beim Griff, Schaden/Rolle/Ziel
# dreht sich brechen den Kanal ab und verraten den Bruder.
BAL.update(takedown_range=64.0, takedown_behind_cos=-0.35,
           takedown_hold=0.8, takedown_sleep_s=25.0,
           takedown_robot_stun_s=14.0, takedown_noise=110.0,
           takedown_suspicion_max=0.5, takedown_heavy_hold_mult=1.5,
           takedown_heavy_sleep_mult=0.7,
           takedown_elite_hold_mult=1.6,
           takedown_elite_sleep_mult=0.6,
           takedown_fast_hold_mult=1.25)
TIPS.append('Niederschlag ehrlich: Geduckt oder getarnt von hinten '
            'startet Nahkampf (Rechtsklick) statt Meuchel-Kill einen '
            '0,8-s-Griff: Der Mensch schläft dann 25 s, ein Roboter '
            'ist per EMP-Griff 14 s aus - kein Schaden, kein Kill, '
            'Auftragsziel lebt weiter. Schwere und Elite-Ziele '
            'dauern länger und wachen früher auf, Bosse und '
            'Cyberpsychos sind immun. Der Kampf ist bis 110 px '
            'hörbar, Zeugen melden ihn wie jeden Angriff, Tarnung '
            'bricht beim Griff. Dreht sich das Ziel um oder werdet '
            'ihr getroffen, bricht der Griff ab und ihr seid '
            'entdeckt. Danach: Körper ins Dunkle ziehen, bevor '
            'jemand ihn wachrüttelt.')
TIPS.append('Licht ehrlich: Lampen, Neon und Feuer machen euch '
            'sichtbar, Dunkelheit schützt. Der Chip im Panel zeigt '
            'Dunkel, Halbdunkel oder Hell. Im Dunkeln sehen Gegner '
            'und Kameras nur 65 % weit und erkennen euch 70 % '
            'langsamer, im hellen Licht 10 % weiter und 25 % '
            'schneller. Auch Leichen und Bewusstlose werden im '
            'Dunkeln später gefunden - Körper ins Dunkle ziehen '
            'lohnt sich doppelt.')



# Tueren ehrlich (28.12.): Tueren oeffneten sich automatisch und
# fuer NPCs lautlos, sobald ein Bruder in der Naehe stand -- auch
# geduckt, also kein Moment zum Lauschen/Peeken, und eine offene
# Tuer war keine Spur. Jetzt: stehend oeffnet sie sich mit
# door_open_noise (nur Kopfdrehen, Wand daempft), im Dash knallt
# sie (door_slam_noise, Patrouillen suchen am Ort). Geduckt oeffnet
# sie gar nicht von selbst: E halten (door_sneak_hold s) oeffnet
# leise (door_sneak_noise), E an offener Tuer schliesst leise
# wieder. Von selbst zufallende Tueren knallen leise
# (door_close_noise). Eine vom Bruder geoeffnete Tuer bleibt
# door_trace_s als Spur: Patrouillen, die sie offen sehen (wach,
# Sichtfeld, Sichtlinie, Licht), erkennen sie in door_detect_s
# und suchen door_search_s an der Tuer. Von NPCs geoeffnete
# Tueren sind normal und keine Spur; eigene Fraktion kennt den
# eigenen Tuer-Laerm (noise()).
BAL.update(door_open_noise=170.0, door_sneak_noise=60.0,
           door_slam_noise=280.0, door_close_noise=130.0,
           door_npc_noise=150.0, door_sneak_hold=0.6,
           door_close_hold=0.5, door_trace_s=20.0,
           door_sight=320.0, door_detect_s=1.0,
           door_search_s=6.0, door_decay_s=2.5,
           door_open_hold=5.0)
TIPS.append('Türen ehrlich: Stehend öffnen sich Türen von selbst, '
            'aber hörbar - nahe Patrouillen drehen bis 170 px den '
            'Kopf, im Dash knallt die Tür und sie suchen am Ort. '
            'Geduckt öffnet sie sich nicht von selbst: E halten '
            'öffnet in 0,6 s leise (nur 60 px), E an einer offenen '
            'Tür schließt sie leise wieder. Geöffnete Türen fallen '
            'erst nach 5 s zu und sind offen eine Spur: Patrouillen, die sie offen '
            'sehen, suchen an der Tür. Zufallende Türen knallen '
            'leise - also geduckt selbst schließen.')

# Fenster ehrlich (28.12.): Glas war nur eine durchsichtige Wand --
# geduckt darunter sah man euch genauso wie stehend, leise
# durchsteigen ging gar nicht, und ein zerbrochenes Fenster war
# keine Spur. Jetzt: Wer geduckt dicht unter der Fensterbank
# steht (window_sill_range), ist durch das Glas unsichtbar;
# stehend erkennt man euch durch Glas langsamer
# (window_glass_detect_mult, Spiegelung). Geduckt E halten
# oeffnet das Fenster leise und steigt durch
# (window_climb_hold s, window_open_noise px nur Kopfdrehen),
# durch ein offenes Fenster geht es geduckt schneller zurueck
# (window_through_hold), stehend E schliesst es wieder. Offen
# oder zerbrochen ist ein Fenster eine Spur: Patrouillen, die es
# sehen, erkennen es in window_detect_s und suchen
# window_search_s am Ort; die Spur haelt window_trace_s.
# Einschlagen knallt window_break_noise px, und wer ueber
# Scherben laeuft, knirscht alle window_shard_every s bis
# window_shard_noise px (geduckt halb so weit).
BAL.update(window_climb_hold=2.8, window_through_hold=1.4,
           window_close_hold=1.2, window_open_noise=70.0,
           window_break_noise=260.0, window_sill_range=78.0,
           window_glass_detect_mult=1.35, window_trace_s=45.0,
           window_sight=320.0, window_detect_s=1.2,
           window_search_s=7.0, window_decay_s=2.5,
           window_shard_noise=110.0, window_shard_every=0.7,
           window_shard_sneak_mult=0.5)
TIPS.append('Fenster ehrlich: Geduckt dicht unter der Fensterbank '
            'seid ihr durchs Glas unsichtbar, stehend erkennt man '
            'euch durch Glas langsamer. Geduckt E halten öffnet '
            'ein Fenster in 2,8 s leise (nur 70 px) und steigt '
            'durch, durch ein offenes geht es in 1,4 s zurück, '
            'stehend E schließt es wieder. Offen oder zerbrochen '
            'ist ein Fenster eine Spur: Patrouillen suchen dort. '
            'Einschlagen knallt bis 260 px, und über Scherben '
            'laufen knirscht bis 110 px (geduckt halb so weit).')

# Verstecke ehrlich (28.12.): Muellcontainer und Spinde waren nur
# Deckung, obwohl Schleichen/Ablenkung/Wahrnehmung laengst da sind.
# E halten steigt in hide_enter_hold s ein (Deckel/Tuer hide_enter_noise
# px, geduckt hide_sneak_noise_mult), E steigt in hide_exit_hold s
# wieder aus. Drinnen unsichtbar fuer Gegner/Kameras/Geschuetze und
# kein Schuss/Schlag/Item -- aber kein Zauber: Wer das Einsteigen
# wach im Sichtfeld mit Sichtlinie sieht (hide_seen_range), kennt das
# Versteck hide_known_s lang, geht hin und zieht den Bruder nach
# hide_open_hold s heraus (hide_eject_stun s benommen). Suchende
# Patrouillen dicht daneben (hide_discover_range) hoeren/sehen die
# Spur in hide_discover_s; ruhige nur ganz nah und langsam
# (hide_calm_range/hide_calm_mult). Besetzt ist besetzt, Feuer und
# ein zerstoertes Versteck werfen den Bruder ehrlich heraus.
BAL.update(hide_enter_hold=1.1, hide_exit_hold=0.8,
           hide_enter_noise=90.0, hide_exit_noise=70.0,
           hide_sneak_noise_mult=0.55, hide_seen_range=460.0,
           hide_known_s=18.0, hide_open_hold=1.6,
           hide_eject_stun=0.7, hide_discover_range=96.0,
           hide_discover_s=2.2, hide_calm_range=54.0,
           hide_calm_mult=0.35, hide_decay_s=3.0,
           hide_suspicion_decay_mult=2.5)
TIPS.append('Verstecke ehrlich: E halten steigt in 1,1 s in einen '
            'Müllcontainer oder Spind (Deckel bis 90 px hörbar, '
            'geduckt leiser), E steigt in 0,8 s wieder aus. '
            'Drinnen sehen euch Gegner, Kameras und Geschütze '
            'nicht, aber ihr könnt auch nichts tun. Wer das '
            'Einsteigen sieht, kennt das Versteck, kommt her und '
            'zieht euch heraus - also erst Sicht brechen, dann '
            'rein. Suchende Patrouillen dicht daneben entdecken '
            'euch trotzdem, Feuer und Zerstörung werfen euch raus.')

# Fesseln ehrlich (28.12.): Niederschlag/Betaeubung lief ab und
# Patrouillen ruettelten wach -- kein Weg, einen Bewusstlosen
# laenger aus dem Spiel zu nehmen, ohne ihn zu toeten. Jetzt
# geduckt E halten (bind_hold s, Rascheln bind_noise px nur
# Kopfdrehen) fesselt Schlafende/Betaeubte fuer bind_s s
# (Roboter: Klemme bind_robot_s s); stehend E bleibt Ziehen,
# geduckt E an Gefesselten loest in bind_untie_hold s wieder.
# Schwere/Elite dauern laenger und kommen frueher frei,
# Boss/Psycho/Flieger/Verbuendete/Geiseln/Eingefrorene immun.
# Gefesselt = keine Bewegung/Wahrnehmung/Zeugenschaft; schlafend
# strampelt es leise (bind_struggle_noise), wach ruft es alle
# bind_shout_every s laut (bind_shout_noise, Patrouillen suchen
# am Ort). Eigene Fraktion/Polizei loest die Fesseln in
# bind_helper_untie_s statt wachzuruetteln, danach erst wecken.
# Ablauf = ehrlich frei: Verdacht am Ort, Suche/Flucht, Knall
# bind_break_noise. Ziehen geht weiter, weckt Gefesselte aber
# nicht schneller. Zeugen melden Fesseln wie jeden Angriff.
BAL.update(bind_hold=2.2, bind_s=55.0, bind_robot_s=35.0,
           bind_noise=80.0, bind_rustle_every=0.55,
           bind_untie_hold=1.4, bind_helper_untie_s=2.0,
           bind_heavy_hold_mult=1.4, bind_heavy_s_mult=0.65,
           bind_elite_hold_mult=1.5, bind_elite_s_mult=0.6,
           bind_fast_hold_mult=1.2,
           bind_struggle_every=4.0, bind_struggle_noise=110.0,
           bind_shout_noise=240.0, bind_break_noise=160.0,
           bind_groggy_s=0.8, bind_suspicion=0.85)

# Koerper verstauen ehrlich (28.12.): Gezogene Leichen/Bewusstlose
# verschwanden nie -- sie lagen offen, wurden entdeckt/wachgeruettelt.
# Jetzt E halten am freien Muellcontainer/Spind verstaut den
# gezogenen Koerper in stash_hold s (Deckel stash_noise px): drinnen
# keine Entdeckung/Wachruetteln, besetzt fuer Brueder und zweiten
# Koerper, E holt ihn in stash_out_hold s wieder heraus. Kein
# Zauber: Zeugen kennen das Versteck stash_known_s und oeffnen es
# nach stash_open_hold s (Leiche gefunden, Gefesselter befreit),
# suchende Patrouillen dicht daneben entdecken den Geruch langsamer
# (stash_discover_mult), Gefesselte rufen gedempft (stash_shout_noise
# statt bind_shout_noise, Strampeln stash_struggle_noise), wach und
# ungefesselt drinnen bricht nach stash_escape_s s polternd aus
# (stash_bang_noise). Zerstoertes Versteck wirft den Koerper heraus.
# Verhoer ehrlich (28.12.): Wach Gefesselte waren nur ein
# Ruf-Risiko -- ihr Wissen war wertlos. Jetzt geduckt E halten
# verhoert sie in interrogate_hold s (Stimmen bis
# interrogate_noise px, Patrouillen suchen am Ort; gleiche
# Uniform = schneller und leiser, Netzlaeufer liest Roboter
# schneller aus, Verwundete reden schneller, Schwere/Elite
# langsamer). Ertrag einmal je Person: Intel-Markierungen
# der eigenen Fraktion (Konzern/Polizei/Roboter auch Kameras/
# Geschuetze) fuer interrogate_intel_s s durch Waende sichtbar,
# Wachen/Schwere tragen eine Schluesselkarte. Danach loest
# geduckt E die Fesseln wie bisher. Schlafende kann man nicht
# verhoeren, Zivilisten zaehlen als Verbrechen.
BAL.update(interrogate_hold=3.5, interrogate_noise=150.0,
           interrogate_noise_every=1.0, interrogate_intel_s=60.0,
           interrogate_heavy_mult=1.4, interrogate_elite_mult=1.5,
           interrogate_lowhp_mult=0.75, interrogate_lowhp_frac=0.35,
           interrogate_disguise_mult=0.6,
           interrogate_disguise_noise_mult=0.55,
           interrogate_hacker_robot_mult=0.5)
TIPS.append('Verhör ehrlich: Geduckt E halten verhört einen '
            'wach Gefesselten in 3,5 s - Stimmen sind bis '
            '150 px hörbar, Patrouillen suchen dann am Ort. '
            'Dafür sind seine Leute (bei Konzern/Polizei auch '
            'Kameras und Geschütze) 60 s durch Wände markiert, '
            'und Wachen oder Schwere tragen eine Schlüsselkarte. '
            'Gleiche Uniform macht es schneller und leiser, '
            'Verwundete reden schneller, Schwere und Elite '
            'langsamer. Einmal je Person; danach löst geduckt E '
            'die Fesseln. Schlafende kann man nicht verhören.')

# Ergeben ehrlich (28.12.): Ein isolierter, ahnungsloser
# Bewaffneter liess sich nur toeten, niederschlagen oder
# betaeuben -- Aufgabe gab es nicht. Jetzt stehend E halten
# (surrender_hold s, Ruf surrender_noise px, Patrouillen suchen
# am Ort) zwingt ihn in surrender_range mit Waffe im Anschlag
# zur Aufgabe: Waffe faellt, Haende hoch fuer surrender_s s,
# danach geduckt E fesseln und verhoeren wie bisher. Eigene
# Leute in Sicht (surrender_ally_range) machen Mut -- dann nur
# verwundet (surrender_lowhp_frac) und langsamer
# (surrender_ally_mult); verwundet, zweiter Bruder im Anschlag
# und gleiche Uniform machen es schneller. Schwere/Elite/
# Boss/Psycho/Roboter/Zivilisten ergeben sich nie. Wer ihn so
# sieht, rettet ihn (Suche/Alarm am Ort), Weggehen laesst die
# Zeit ablaufen: dann flieht/sucht er mit Verdacht statt
# still wieder normal zu werden. Schaden beendet die Aufgabe.
BAL.update(surrender_range=170.0, surrender_hold=1.2,
           surrender_s=20.0, surrender_noise=180.0,
           surrender_noise_every=0.6,
           surrender_ally_range=280.0,
           surrender_ally_mult=1.8,
           surrender_lowhp_frac=0.35,
           surrender_lowhp_mult=0.7,
           surrender_brother_mult=0.7,
           surrender_disguise_mult=0.7,
           surrender_guard_range=240.0,
           surrender_suspicion=0.85)
TIPS.append('Ergeben ehrlich: Stehend E halten zwingt einen '
            'isolierten, ahnungslosen Bewaffneten in 1,2 s zur '
            'Aufgabe, wenn ihr ihn im Anschlag habt - der Ruf '
            'ist bis 180 px hörbar, Patrouillen suchen am Ort. '
            'Die Waffe fällt, er hält 20 s die Hände hoch: '
            'geduckt E fesselt ihn dann, danach geht das '
            'Verhör. Sehen ihn eigene Leute, gibt er nur '
            'verwundet und langsamer auf; verwundet, mit '
            'zweitem Bruder im Anschlag oder gleicher Uniform '
            'geht es schneller. Schwere, Elite, Bosse, '
            'Cyberpsychos, Roboter und Zivilisten ergeben sich '
            'nie. Wer ihn so sieht, rettet ihn - und wer '
            'weggeht, lässt ihn fliehen oder suchen.')

BAL.update(stash_hold=1.8, stash_out_hold=1.2, stash_noise=100.0,
           stash_out_noise=80.0, stash_known_s=18.0,
           stash_open_hold=1.6, stash_discover_mult=0.6,
           stash_shout_noise=150.0, stash_struggle_noise=70.0,
           stash_escape_s=7.0, stash_bang_noise=170.0)
TIPS.append('Körper verstauen ehrlich: Zieht ihr eine Leiche oder '
            'einen Bewusstlosen, verstaut E halten ihn in 1,8 s in '
            'einem freien Müllcontainer oder Spind (Deckel bis '
            '100 px hörbar). Drinnen wird er nicht entdeckt und '
            'nicht wachgerüttelt, das Versteck ist dann aber '
            'besetzt; E holt ihn in 1,2 s wieder heraus. Wer das '
            'Verstauen sieht, kennt das Versteck und öffnet es - '
            'Gefesselte rufen drinnen gedämpft, und wer wach und '
            'ungefesselt drinnen liegt, bricht polternd aus. '
            'Also erst fesseln, dann verstauen.')
TIPS.append('Fesseln ehrlich: Geduckt E halten fesselt einen '
            'Schlafenden oder Betäubten in 2,2 s für 55 s '
            '(Roboter-Klemme 35 s, Rascheln bis 80 px); stehend '
            'E zieht den Körper weiter, geduckt E löst die '
            'Fesseln wieder. Gefesselte bewegen sich nicht und '
            'melden nichts, strampeln aber leise - und wer wach '
            'wird, ruft alle 4 s laut um Hilfe, Patrouillen '
            'suchen dann am Ort. Die eigene Fraktion löst die '
            'Fesseln, statt wachzurütteln. Schwere und Elite '
            'kommen früher frei, Bosse und Cyberpsychos sind '
            'immun. Zeugen melden Fesseln wie jeden Angriff.')

def track_life(season, weather_state, drag=False, sneak=False):
    """Sekunden, die eine Spur lesbar bleibt: Jahreszeit schmilzt,
    Niederschlag loescht, Schleifspur haelt laenger. Kaputt = Winter."""
    life = BAL['track_life_s']
    life *= {'winter': 1.0, 'spring': 0.55, 'autumn': 0.4,
             'summer': 0.22}.get(season, 1.0)
    life *= {'blizzard': 0.35, 'sturm': 0.4, 'regen': 0.45,
             'herbst': 0.45, 'fruehling': 0.55, 'schnee': 0.7,
             'nebel': 0.85}.get(weather_state, 1.0)
    if drag:
        life *= BAL['track_drag_life_mult']
    elif sneak:
        life *= BAL['sneak_track_life_mult']
    return life

def blood_life(season, weather_state):
    """Sekunden, die ein Bluttropfen lesbar bleibt: Regen waescht,
    Sommer trocknet, Kaelte haelt. Kaputt = Winter/klar."""
    life = BAL['blood_life_s']
    life *= {'winter': 1.0, 'spring': 0.9, 'autumn': 0.8,
             'summer': 0.6}.get(season, 1.0)
    life *= {'regen': 0.35, 'herbst': 0.4, 'fruehling': 0.5,
             'sturm': 0.5, 'blizzard': 0.5, 'schnee': 0.8,
             'nebel': 0.9}.get(weather_state, 1.0)
    return life

def _light_frac(v):
    try:
        v = float(v)
    except Exception:
        return BAL['light_neutral']
    if v != v or v in (float('inf'), float('-inf')):
        return BAL['light_neutral']
    return max(0.0, min(1.0, v))


def _light_interp(e, dark, bright):
    if e <= BAL['light_dark_max']:
        return dark
    if e >= BAL['light_bright_min']:
        return bright
    if e < BAL['light_neutral']:
        f = (e - BAL['light_dark_max']) / max(
            0.01, BAL['light_neutral'] - BAL['light_dark_max'])
        return dark + f * (1.0 - dark)
    f = (e - BAL['light_neutral']) / max(
        0.01, BAL['light_bright_min'] - BAL['light_neutral'])
    return 1.0 + f * (bright - 1.0)


def light_sight_mult(exposure):
    """Sichtweiten-Faktor: dunkel kuerzer, hell weiter, neutral 1,0."""
    return _light_interp(_light_frac(exposure),
                         BAL['light_dark_sight_mult'],
                         BAL['light_bright_sight_mult'])


def light_detect_mult(exposure):
    """Erkennungszeit-Faktor: dunkel laenger, hell schneller."""
    return _light_interp(_light_frac(exposure),
                         BAL['light_dark_detect_mult'],
                         BAL['light_bright_detect_mult'])


def light_label(exposure):
    e = _light_frac(exposure)
    if e <= BAL['light_dark_max']:
        return 'Dunkel'
    if e >= BAL['light_bright_min']:
        return 'Hell'
    return 'Halbdunkel'


def muzzle_light(noise):
    """(Radius, Staerke, Sekunden) des Muendungsblitzes je Waffen-
    Laerm: leise Waffen klein/kurz, laute gross/laenger (Radius
    waechst mit dem Laerm bis dyn_muzzle_loud_r). Kaputter Laerm
    gilt als laut, nie als unsichtbar."""
    try:
        n = float(noise)
    except Exception:
        n = 999.0
    if n != n or n in (float('inf'), float('-inf')):
        n = 999.0
    if n <= BAL['dyn_muzzle_quiet_noise']:
        return (BAL['dyn_muzzle_quiet_r'],
                BAL['dyn_muzzle_quiet_strength'],
                BAL['dyn_muzzle_quiet_s'])
    return (min(BAL['dyn_muzzle_loud_r'], 150.0 + 0.2 * n),
            BAL['dyn_muzzle_loud_strength'],
            BAL['dyn_muzzle_loud_s'])

# Verkleidung ehrlich (28.12.): H (Pad: LB+A, Tastatur 2: L) nimmt
# die Uniform eines Bewusstlosen/Gefesselten oder einer Leiche der
# Fraktionen Gang/Konzern/Polizei in disguise_hold s (Rascheln
# disguise_noise px, Zeugen sehen den Wechsel und kennen das Gesicht
# disguise_known_s lang); H legt sie in disguise_off_hold s wieder ab.
# Kein Zauber: Die eigene Fraktion erkennt den Bruder nur noch bei
# naher Kontrolle (disguise_inspect_range, Elite schneller, Bosse/
# Cyberpsychos sehen durch), Konzern-Verkleidung darf in den
# Sperrbereich und taeuscht Kameras/Geschuetze (nicht bei Alarm),
# andere Fraktionen bleiben feindlich wie bisher. Geduckt, Koerper
# ziehen, Bluten, beschaedigte Uniform (Leiche = blutig) und Alarm
# machen die Kontrolle weiter/schneller. Laut schiessen oder
# Nahkampf vor Zeugen der eigenen Fraktion fliegt auf. Wer ohne
# Uniform aufwacht, ruft und sucht. Je Ebene neu (Uniform passt
# nicht zum naechsten Gebiet).
BAL.update(disguise_range=62.0, disguise_hold=2.6,
           disguise_off_hold=1.4, disguise_noise=70.0,
           disguise_rustle_every=0.65, disguise_known_s=20.0,
           disguise_inspect_range=120.0,
           disguise_detect_mult=2.2,
           disguise_elite_detect_mult=0.55,
           disguise_sneak_range_mult=1.3,
           disguise_drag_range_mult=1.8,
           disguise_blood_range_mult=1.5,
           disguise_alarm_range_mult=1.4,
           disguise_alarm_detect_mult=0.6,
           disguise_dead_integrity=0.55,
           disguise_down_integrity=0.85,
           disguise_bound_integrity=1.0)
TIPS.append('Verkleidung ehrlich: H (Pad: LB+A) nimmt in 2,6 s die '
            'Uniform eines Bewusstlosen, Gefesselten oder einer '
            'Leiche von Gang, Konzern oder Polizei; H legt sie '
            'wieder ab. Die eigene Fraktion erkennt euch dann nur '
            'bei naher Kontrolle (120 px, Elite schneller, Bosse '
            'und Cyberpsychos sehen durch), Konzern-Uniform darf '
            'in den Sperrbereich und täuscht Kameras und '
            'Geschütze - aber nicht bei Alarm. Andere Fraktionen '
            'bleiben feindlich. Geduckt, Körper ziehen, Bluten '
            'und eine blutige Uniform von einer Leiche fallen '
            'schneller auf, laut Schießen vor Zeugen fliegt auf. '
            'Wer ohne Uniform aufwacht, ruft um Hilfe.')

DISGUISE_NAME = {'gang': 'Gang', 'corp': 'Konzern', 'law': 'Polizei'}


def disguise_inspect_range(p, alarm=0.0):
    """Kontroll-Reichweite der eigenen Fraktion in px: Basis mal
    Auffaelligkeit (geduckt/Ziehen/Bluten/Alarm) geteilt durch
    Uniform-Zustand. Kaputt = Basis, nie unsichtbar."""
    r = BAL['disguise_inspect_range']
    if getattr(p, 'sneaking', False):
        r *= BAL['disguise_sneak_range_mult']
    if getattr(p, 'drag', None):
        r *= BAL['disguise_drag_range_mult']
    try:
        hp, mx = float(p.hp), float(p.maxhp)
        if mx > 0 and 0 < hp / mx <= BAL['blood_frac']:
            r *= BAL['disguise_blood_range_mult']
    except Exception:
        pass
    try:
        if float(alarm or 0.0) > 0:
            r *= BAL['disguise_alarm_range_mult']
    except Exception:
        pass
    try:
        integ = float(getattr(p, 'disguise_integrity', 1.0))
    except Exception:
        integ = 1.0
    if integ != integ or integ in (float('inf'), float('-inf')):
        integ = 1.0
    return r / max(0.35, min(1.0, integ))


def disguise_detect_mult(n, alarm=0.0):
    """Erkennungszeit-Faktor bei der Kontrolle: langsam, Elite und
    Alarm schneller. Kaputt = langsam, nie sofort."""
    m = BAL['disguise_detect_mult']
    if getattr(n, 'affixes', None):
        m *= BAL['disguise_elite_detect_mult']
    try:
        if float(alarm or 0.0) > 0:
            m *= BAL['disguise_alarm_detect_mult']
    except Exception:
        pass
    return max(0.2, m)

# Deckung ehrlich (28.12.): Kisten/Sofas/Autos waren nur
# Kugelstopper -- die Wahrnehmung sah durch sie hindurch, als
# waeren sie Luft. Jetzt zaehlt die Hoehe: Hinter hoher Deckung
# (Automat, Regal, Auto, Container ...) ist ein Bruder dicht
# dahinter unsichtbar, hinter niedriger (Kiste, Sofa, Tisch,
# Bett, Bank ...) nur geduckt; stehend erkennt man ihn dahinter
# langsamer (cover_stand_detect_mult). Ganz nah (cover_close_range)
# sieht man ueber/ums Eck, Schiessen/Nahkampf verraten fuer
# cover_reveal_s s, und wer weit hinter der Deckung steht
# (cover_near), ist nicht mehr gedeckt. Gilt fuer Gegner,
# Kameras, Geschuetze und Zeugen. BAL ist die eine Quelle.
BAL.update(cover_near=46.0, cover_close_range=90.0,
           cover_stand_detect_mult=1.8,
           cover_stand_sight_mult=0.8,
           cover_reveal_s=1.2)
COVER_LOW = frozenset(('crate', 'barrel', 'fire_barrel', 'table',
                       'bed', 'sofa', 'bench', 'desk',
                       'bar_counter', 'snowman', 'pedestal'))
COVER_HIGH = frozenset(('vending', 'atm', 'terminal', 'server',
                        'safe', 'generator', 'locker', 'shelf',
                        'lab_tank', 'dumpster', 'car', 'mainframe',
                        'xmas_tree'))
TIPS.append('Deckung ehrlich: Hinter hoher Deckung (Automat, '
            'Regal, Auto, Container) seid ihr dicht dahinter '
            'unsichtbar, hinter niedriger (Kiste, Sofa, Tisch, '
            'Bett, Bank) nur geduckt - stehend erkennt man euch '
            'dahinter langsamer. Ganz nah sieht man über oder '
            'ums Eck, Schießen und Nahkampf verraten euch kurz, '
            'und weit hinter der Deckung stehen deckt nichts. '
            'Der Chip "In Deckung" sagt, ob ihr gerade gedeckt '
            'seid; Kameras und Geschütze sehen genauso wenig '
            'durch Deckung wie Gegner.')

# Suche ehrlich (28.12.): Suchende gingen zum Ziel und wurden bei
# Ankunft sofort ruhig -- die angesagte Suchzeit (noise_search_s,
# down_search_s ...) lief nie zu Ende, niemand schaute sich um,
# hinter Deckung oder in Ecken. Jetzt wird der Ort echt abgesucht:
# Am Ziel stehen bleiben und den Blick schwenken
# (search_look_s, search_look_arc), dann bis zu search_points
# Punkte im Umkreis (search_sweep_r1/r2) ablaufen -- Stellen ohne
# Sichtlinie zum Suchort zuerst, weil dort jemand stecken kann --
# und an jedem wieder schauen. Erst wenn die Zeit um ist oder alle
# Punkte geprueft sind, wird es ruhig. Zivilisten/Verbündete/
# Bosse suchen nicht. Die Statuszeile nennt die echte Restzeit
# ("SUCHT Xs"). BAL ist die eine Quelle.
BAL.update(search_alert_s=6.0, search_look_s=1.1,
           search_look_arc=1.15, search_points=5,
           search_sweep_r1=115.0, search_sweep_r2=195.0,
           search_arrive=30.0)
TIPS.append('Suche ehrlich: Wer sucht, geht nicht nur zum Ort '
            'und vergisst dann alles - er bleibt stehen, schaut '
            'sich um und prüft Ecken und Stellen hinter Deckung '
            'im Umkreis. Die Anzeige "SUCHT Xs" über dem Kopf '
            'nennt die echte Restzeit; erst danach wird es '
            'ruhig. Wegschleichen lohnt sich also, solange die '
            'Zeit läuft - und eine Ablenkung zieht die Suche '
            'wirklich weg.')

# Patrouillen ehrlich (28.12.): Wegpunkt-Pause war ein starrer
# Blick in Laufrichtung, Posten starrten ewig nach Sueden, ein
# unerreichbarer Wegpunkt hing fuer immer -- und niemand fiel auf,
# wenn der Partner laengst gefesselt im Container lag. Jetzt
# schaut die Patrouille am Wegpunkt echt umher (patrol_pause_s/
# patrol_look_arc), der Posten schwenkt den Blick
# (guard_look_period_s/guard_look_arc), ein Wegpunkt wird nach
# patrol_goal_timeout_s ehrlich uebersprungen, und alle
# radio_interval_s meldet sich der naechste Partner derselben
# Fraktion per Funk: keine Antwort (tot/bewusstlos/gefesselt/
# ergeben/verstaut) = Suche an seinem Posten, zweite Funkstille
# alarmiert die Fraktion im Umkreis. BAL ist die eine Quelle.
BAL.update(patrol_pause_s=1.7, patrol_look_arc=1.05,
           patrol_speed_mult=0.5, patrol_arrive=34.0,
           patrol_goal_timeout_s=14.0,
           guard_look_period_s=7.0, guard_look_arc=0.9,
           radio_first_s=24.0, radio_interval_s=30.0,
           radio_range=950.0, radio_search_s=10.0,
           radio_escalate_s=14.0, radio_spread=500.0)
TIPS.append('Patrouillen ehrlich: Am Wegpunkt bleibt die '
            'Patrouille stehen und schaut sich echt um, der '
            'Posten schwenkt den Blick - von hinten ist also '
            'nicht immer frei. Alle 30 Sekunden meldet sich '
            'der Partner per Funk: Wer jemanden fesselt, '
            'verstaut oder niederschlaegt, hat nur bis zum '
            'naechsten Funk-Check Ruhe, dann sucht die '
            'Fraktion an seinem Posten. "PARTNER VERMISST" '
            'ueber dem Kopf sagt es ehrlich.')

# Alarmruf ehrlich (28.12.): alert() verbreitete sich telepathisch
# sofort im Quadrat an die ganze Fraktion -- keine Stimme, kein
# Funk, keine Chance zu unterbrechen. Jetzt hoeren nur Nahe den
# Ruf sofort (alarm_shout_r, Waende daempfen auf
# alarm_wall_mult), der Rest der Fraktion bekommt die Meldung
# erst nach dem Funk-Kanal (alarm_call_s, Roboter schneller,
# Gang langsamer) im Umkreis alarm_radio_r am gemeldeten Ort.
# Betaeuben/Fesseln/Ergeben/Schlaf/Einfrieren/Tod bricht den Ruf
# ehrlich ab, Empfaenger rufen nicht weiter (kein Kettenalarm),
# Cooldown alarm_call_cd_s gegen Ruf-Spam. Die Statuszeile nennt
# die echte Restzeit ("ALARMRUF Xs"). BAL ist die eine Quelle.
BAL.update(alarm_call_s=1.4, alarm_call_robot_s=0.5,
           alarm_call_gang_mult=1.25, alarm_shout_r=230.0,
           alarm_wall_mult=0.45, alarm_radio_r=620.0,
           alarm_call_cd_s=12.0)
TIPS.append('Alarmruf ehrlich: Wer euch erkennt, alarmiert '
            'nicht telepathisch die ganze Fraktion. Nahe '
            'Leute hoeren den Ruf sofort, Waende daempfen '
            'ihn - der Rest bekommt die Meldung erst nach '
            'dem Funk-Kanal. "ALARMRUF" ueber dem Kopf nennt '
            'die Restzeit: Wer den Rufer vorher betaeubt, '
            'fesselt oder zur Aufgabe zwingt, bricht die '
            'Meldung ehrlich ab. Gemeldet wird der letzte '
            'bekannte Ort, nicht eure aktuelle Position.')

# Verstaerkung ehrlich (28.12.): Laerm im Sperrbereich rief eine
# Welle, die 8 s spaeter telepathisch an der AKTUELLEN Position
# des Schuetzen suchte, ohne Ansage, ohne Abbruch und bei
# fehlendem ungesehenem Eingang still verloren ging. Jetzt ist
# der gemeldete Ort eingefroren, Anzahl/ETA werden angesagt
# (Halbzeit-Warnung), Alarm loeschen bestellt die Welle ab,
# Explosionen im Sperrbereich zaehlen als Laerm, und ohne
# Eingang wird ehrlich erneut versucht statt zu spawnen, wo
# man hinschaut. BAL ist die eine Quelle.
BAL.update(reinf_loud_need=6.0, reinf_loud_noise=380.0,
           reinf_loud_decay=0.8, reinf_shot_cap=1.0,
           reinf_shot_mult=1.5, reinf_explode_loud=3.0,
           reinf_eta_s=8.0, reinf_count_base=2,
           reinf_count_late_floor=6, reinf_heavy_floor=4,
           reinf_search_s=16.0, reinf_door_min=400.0,
           reinf_door_max=800.0, reinf_player_clear=380.0,
           reinf_fallback_min=480.0, reinf_fallback_max=680.0,
           reinf_retry_s=3.0, reinf_retry_max=3)
TIPS.append('Verstaerkung ehrlich: Dauerlaerm oder Explosionen '
            'im Sperrbereich rufen eine Welle - Anzahl und '
            'Ankunftszeit werden angesagt, auf halber Strecke '
            'kommt eine Warnung. Sie sucht am gemeldeten Ort, '
            'nicht an eurer aktuellen Position: Weggehen und '
            'Verstecken hilft ehrlich. Wer den Alarm vorher '
            'loescht, bestellt sie ab. Sie kommt durch einen '
            'Eingang ausser Sicht, nie neben euch.')

# Lampen ehrlich (28.12.): Strassenlampen/Neon waren unzerstoerbar
# (HP 1e9) und nicht abschaltbar -- Dunkelheit war nur Zufall der
# Karte, nie ein Schleich-Werkzeug. Jetzt: E halten schaltet leise
# aus/an (lamp_switch_hold, Klick nur Kopfdrehen), Schuss/Nahkampf/
# Explosion zerstoert sie echt (lamp_hp/neon_hp, Glas-Knall sucht
# am Ort). Aus/Zerbrochen ist eine Spur: Patrouillen erkennen sie
# wach im Sichtfeld (im Dunkeln langsamer, wie alles) und suchen
# dort; eine nur ausgeschaltete Lampe schaltet der Finder aus der
# Naehe wieder ein, eine zerbrochene bleibt dunkel. EMP legt sie
# wie Kameras/Geschuetze zeitweise lahm. BAL ist die eine Quelle.
BAL.update(lamp_hp=18.0, neon_hp=14.0,
           lamp_switch_hold=1.2, lamp_switch_noise=70.0,
           lamp_break_noise=240.0, lamp_trace_s=50.0,
           lamp_sight=340.0, lamp_detect_s=1.3,
           lamp_search_s=7.0, lamp_decay_s=3.0,
           lamp_relight_range=64.0)
TIPS.append('Lampen ehrlich: E halten schaltet eine Lampe oder '
            'Neonreklame leise aus (und wieder an) - im Dunkeln '
            'sehen Gegner und Kameras euch spaeter. Ausschiessen '
            'geht auch, knallt aber bis 240 px und die Patrouille '
            'sucht am Ort. Eine ausgeschaltete Lampe ist eine '
            'Spur: Wer sie bemerkt, sucht dort und schaltet sie '
            'wieder ein. Zerbrochen bleibt sie dunkel.')

# Kamera-Neigung (28.12.): Draufsicht -> leicht 3D per Lochkamera-
# Projektion (tilt.py), Fassaden wachsen mit. Text = Versprechen.
TIPS.append('Kamera-Neigung: Mittlere Maustaste halten und hoch/runter '
            'bewegen neigt die Welt von Draufsicht zu leicht 3D - '
            'Fassaden wachsen, oben kommt der Horizont. Links/rechts '
            'sieht man sich um. Bild hoch/runter neigt auch, Pos1 '
            'setzt auf Normal zurueck. In den Optionen unter '
            'Bild & Split einstellbar.')

# Polishing-Balance (28.12., gerechnet statt gefuehlt): Minigun dominierte
# Tier 3 (DPS + groesster Pool), Katana Tier 2 schlug Tier-3-Nahkampf,
# Rakete/Schneekanone lagen unter der Startpistole. Gezielt, nicht langweilig.
WEAPONS['minigun'].update(dmg=7, mag=90)
WEAPONS['katana'].update(rate=2.4)
WEAPONS['rocket'].update(dmg=80, ammo=12)
WEAPONS['snowgun'].update(dmg=8)
