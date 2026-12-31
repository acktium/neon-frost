# ALTBESTAND, nicht mehr ausführen: Die Quelle ist unity/Content (siehe README.md in diesem Ordner).
"""Macht aus den Rohdaten der Vorlage einmalig die Inhaltsdateien des Remakes.

Aufruf:  python -I -B roh_zu_content.py <ROHORDNER> <CONTENTORDNER> [--ueberschreiben]

<ROHORDNER> ist unity/export/roh, <CONTENTORDNER> unity/Content (dort müssen levels, sounds, sprites schon liegen).
Danach sind die JSON-Dateien die Quelle; dieses Skript bleibt als Herkunftsnachweis: Es zeigt je Feld, woher die Zahl kam.
Ohne --ueberschreiben bleibt jede vorhandene Datei stehen, damit ein Lauf keine Handarbeit zerstört.
Abweichungen von der Vorlage sind hier mit "Abweichung" markiert und stehen in unity/ABWEICHUNGEN.md.
"""
import collections
import glob
import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import roh_zu_content_texte as texte  # noqa: E402
from roh_zu_content_werte import tuning_tabelle  # noqa: E402

GRENZE_TEMPO, GRENZE_WEITE = 285, 430   # Ruhegrenzen, siehe tuning/calm.json
VIERTEL = ['undercity', 'neonBazaar', 'frostHarbor', 'corporate', 'northTower']


# ---------------------------------------------------------------- Lesen und Schreiben
def lies(pfad):
    with open(pfad, encoding='utf-8') as f:
        return json.load(f)


class Rohdaten:
    """Öffnet Tabellen aus roh/daten und merkt sie sich."""

    def __init__(self, ordner):
        self.ordner = ordner
        self.tabellen = {}

    def __getitem__(self, name):
        if name not in self.tabellen:
            self.tabellen[name] = lies(os.path.join(self.ordner, 'daten', name + '.json'))['daten']
        return self.tabellen[name]

    def konstante(self, pfad):
        gruppe, name = pfad.split('.')
        return self['konstanten_aus_code'][gruppe][name]['wert']

    def balance(self, name):
        for gruppe in self['balance'].values():
            if name in gruppe:
                return gruppe[name]
        raise KeyError(name)


def zahl(wert):
    """Rundet Rechenreste weg; ganze Zahlen bleiben ohne Komma."""
    if isinstance(wert, bool) or not isinstance(wert, (int, float)):
        return wert
    gerundet = round(wert, 4)
    return int(gerundet) if gerundet == int(gerundet) else gerundet


def farbe(rgb):
    return '#%02x%02x%02x' % tuple(rgb)


def grad(bogenmass):
    return round(math.degrees(bogenmass), 2)


def als_text(wert, einzug=0):
    """JSON mit einem Feld je Zeile; Listen aus einfachen Werten bleiben in einer Zeile, solange sie kurz sind."""
    rand = '  ' * einzug
    if isinstance(wert, dict):
        zeilen = ['%s  %s: %s' % (rand, json.dumps(k, ensure_ascii=False), als_text(v, einzug + 1)) for k, v in wert.items()]
        return '{}' if not zeilen else '{\n' + ',\n'.join(zeilen) + '\n' + rand + '}'
    if isinstance(wert, (list, tuple)):
        einzeilig = '[' + ', '.join(als_text(v) for v in wert) + ']'
        if '\n' not in einzeilig and len(einzeilig) + 2 * einzug < 120:
            return einzeilig
        return '[\n' + ',\n'.join(rand + '  ' + als_text(v, einzug + 1) for v in wert) + '\n' + rand + ']'
    return json.dumps(zahl(wert), ensure_ascii=False)


class Ausgabe:
    """Schreibt Inhaltsdateien und zählt mit."""

    def __init__(self, ordner, ueberschreiben):
        self.ordner = ordner
        self.ueberschreiben = ueberschreiben
        self.geschrieben = collections.Counter()
        self.behalten = 0

    def schreibe(self, art, kennung, inhalt):
        pfad = os.path.join(self.ordner, art, kennung + '.json')
        if os.path.exists(pfad) and not self.ueberschreiben:
            self.behalten += 1
            return
        os.makedirs(os.path.dirname(pfad), exist_ok=True)
        with open(pfad, 'w', encoding='utf-8', newline='\n') as f:
            f.write(als_text(inhalt) + '\n')
        self.geschrieben[art] += 1


# ---------------------------------------------------------------- Balance ohne eigenen Gegenstand
def tuning(roh, aus):
    k, b = roh.konstante, roh.balance
    tueren = lies(os.path.join(roh.ordner, 'welt', 'doors.json'))

    def tuer(pfad):
        art, feld = pfad.split('.')
        return tueren[art][feld]

    def dienst(name):
        preis = roh['preise']['dienste'][name]
        return preis['grund'], preis['jeEbene']

    tabelle = tuning_tabelle(
        K=k, B=b, S=roh['skalierung'].__getitem__, A=roh['angriffsregeln'].__getitem__,
        AL=roh['auftraege']['alarm'].__getitem__, FA=roh['fahndung'].__getitem__, G=roh['gangs']['werte'].__getitem__,
        IW=roh['items']['wirkung'].__getitem__, L=roh['lauf'].__getitem__, D=dienst,
        M=roh['meldungen']['dauer'].__getitem__, DO=tuer, MATRIX=roh['schadensmatrix']['matrix'])
    tabelle['psycho'].update(psycho_angriffe(k))
    tabelle['tiles'] = kacheln(roh)
    tabelle['weather'] = wetter(roh)
    for thema, werte in tabelle.items():
        aus.schreibe('tuning', thema, werte)


def psycho_angriffe(k):
    c = 'cyberpsycho.'
    erster = k(c + 'ersterSpezialangriff')
    return {
        'firstAbilityMinSeconds': erster[0], 'firstAbilityMaxSeconds': erster[1],
        'abilities': {
            'mantis': {
                'name': 'Mantis-Sprung', 'windupSeconds': k(c + 'ansageMantis'), 'cooldownSeconds': k(c + 'pauseMantis'),
                'minDistancePx': k(c + 'reichweiteMantis')[0], 'maxDistancePx': k(c + 'reichweiteMantis')[1],
                'speedPxPerSecond': k(c + 'mantisSprung')},
            'sandevistan': {
                'name': 'Sandevistan', 'windupSeconds': k(c + 'ansageSandevistan'),
                'cooldownSeconds': k(c + 'pauseSandevistan'), 'minDistancePx': k(c + 'reichweiteSandevistan')[0],
                'maxDistancePx': k(c + 'reichweiteSandevistan')[1], 'speedPxPerSecond': k(c + 'sandevistanSatz'),
                'sprintSeconds': k(c + 'sandevistanDauer'), 'damageTakenFactor': k('schaden.psychoAusweichen')},
            'schockwelle': {
                'name': 'Schockwelle', 'windupSeconds': k(c + 'ansageSchockwelle'),
                'cooldownSeconds': k(c + 'pauseSchockwelle'), 'maxDistancePx': k(c + 'reichweiteSchockwelle'),
                'radiusPx': k(c + 'schockwelleRadius'), 'damage': k(c + 'schockwelleSchaden'),
                'knockbackPxPerSecond': k(c + 'schockwelleRueckstoss')},
            'hackkonter': {
                'name': 'Hackkonter', 'windupSeconds': k(c + 'ansageHackkonter'),
                'cooldownSeconds': k(c + 'pauseHackkonter'), 'maxDistancePx': k(c + 'reichweiteHackkonter'),
                'abilityJamSeconds': k(c + 'hackkonterFaehigkeit'), 'fireJamSeconds': k(c + 'hackkonterFeuer')}}}


def kacheln(roh):
    arten = {}
    for kennung, t in lies(os.path.join(roh.ordner, 'welt', 'tiles.json')).items():
        art = {'solid': t['solid'], 'blocksSight': t['blocksSight'], 'outdoor': t['outdoor'],
               'tall': t['tall'], 'slippery': t['slippery']}
        if t['destructible']:
            art['health'], art['becomes'] = t['hp'], t['becomes']
        art['minimapColor'] = t['minimapColor']
        arten[kennung] = art
    return {'kinds': arten}


def wetter(roh):
    k, w = roh.konstante, roh['wetter']
    boe, folge = w['boe'], w['folge']
    zustaende = {}
    for kennung, z in w['zustaende'].items():
        eintrag = {'name': z['name']}
        if z['hint']:
            eintrag['hint'] = z['hint']
        eintrag.update({'snow': z['snow'], 'rain': z['rain'], 'storm': z['storm'], 'fog': z['fog'], 'clouds': z['clouds'],
                        'sun': z['sun'], 'wind': z['wind'], 'lightFactor': z['amb'], 'minSeconds': z['dur'][0],
                        'maxSeconds': z['dur'][1], 'next': folge[kennung]})
        zustaende[kennung] = eintrag
    return {
        # Blendzeit, Tempo- und Sichtverluste, Lärm in der Böe, Sonnenpreis und Blitzabstand: docs/vorlage/bereich_*.md
        'startState': 'schnee', 'blendSeconds': 5, 'snowSlowdown': 0.1, 'stormSightLoss': 0.28, 'rainSightLoss': 0.08,
        'fogSightLoss': 0.06, 'gustNoiseFactor': 0.6, 'sunShopFactor': 0.85,
        'gustSeconds': boe['GUST_LEN'], 'gustFadeSeconds': boe['GUST_FADE'], 'gustPauseMinSeconds': boe['GUST_PAUSE'][0],
        'gustPauseMaxSeconds': boe['GUST_PAUSE'][1], 'gustSightFactor': 1 - boe['GUST_SIGHT'],
        'lightningRadiusPx': k('wetter.blitzRadius'), 'lightningWarningSeconds': 2,
        'lightningDamage': k('wetter.blitzSchaden')[0], 'lightningDamagePerFloor': k('wetter.blitzSchaden')[1],
        'lightningGapMinSeconds': 12, 'lightningGapMaxSeconds': 18,
        'lightningPlayerStunSeconds': k('wetter.blitzBetaeubungSpieler'),
        'lightningStunSeconds': k('wetter.blitzBetaeubung'), 'states': zustaende}


# ---------------------------------------------------------------- Waffen
def geschoss(w, radius, bild, **mehr):
    block = {'type': 'projectile', 'projectilesPerShot': w['pellets'], 'spreadDegrees': w['spread'],
             'speedPxPerSecond': w['speed'], 'rangePx': w['range'], 'radiusPx': radius}
    block.update(mehr)
    block['sprite'] = 'fx/' + bild
    return block


def schuss_baustein(kennung, w, k, b):
    if kennung == 'shotgun':
        tempo = k('schuss.schrotTempo')
        return geschoss(w, 4, 'bullet_small', minSpeedFactor=tempo[0], maxSpeedFactor=tempo[1])
    if kennung == 'rifle':
        return geschoss(w, 4, 'bullet_large', piercesActors=True)
    if kennung == 'minigun':
        return geschoss(w, 4, 'bullet_small', spinUpSeconds=b('spinup_s'), chargeSpeedFactor=0.6)
    if kennung == 'ricochet':
        return geschoss(w, 6, 'projectile_saw', bounces=b('saw_bounces'))
    if kennung == 'rocket':
        return geschoss(w, 6, 'projectile_round')
    if kennung == 'giftgun':
        return geschoss(w, 7, 'projectile_round')
    if kennung == 'railgun':
        return {'type': 'beam', 'chargeSeconds': b('rail_charge'), 'chargeSpeedFactor': 0.6, 'rangePx': w['range'],
                'halfWidthPx': k('schuss.railgunTrefferbreite')[0], 'maxTargets': b('rail_max'),
                'damageFactorPerTarget': b('rail_falloff'), 'damageFactorBehindWall': b('rail_wall')}
    if kennung == 'tesla':
        return {'type': 'chain', 'rangePx': w['range'], 'jumpRangePx': b('chain_jump'), 'maxTargets': b('chain_max'),
                'damageFactorPerJump': b('chain_falloff'), 'aimHalfAngleDegrees': grad(k('schuss.kettenblitzKegel'))}
    if kennung == 'flamer':
        return {'type': 'cone', 'spreadDegrees': w['spread'], 'speedPxPerSecond': w['speed'], 'rangePx': w['range'],
                'radiusPx': 7, 'maxTargets': 2, 'farDamageFactor': k('geschosse.flammeAbfall')[0], 'sprite': 'fx/flame_puff'}
    if kennung == 'launcher':
        radius, flugzeit = k('schuss.prallgranate')
        return {'type': 'lob', 'speedPxPerSecond': w['speed'], 'spreadDegrees': w['spread'], 'flightSeconds': flugzeit,
                'bounces': b('bounce_nade_bounces'), 'radiusPx': radius, 'sprite': 'fx/projectile_round'}
    return geschoss(w, 4, 'bullet_small')


def trefferwirkungen(kennung, k, b):
    frost = b('frost_freeze_s')
    am_ziel = {
        'shotgun': [{'type': 'breach', 'tileDamage': k('geschosse.kachelSchrot')}],
        'ricochet': [{'type': 'breach', 'tileDamage': k('geschosse.kachelSaege')}],
        'tranq': [{'type': 'sleep', 'fleshSeconds': b('tranq_sleep_flesh'), 'armorSeconds': b('tranq_sleep_armor')}],
        'snowgun': [{'type': 'chill', 'chillSeconds': b('chill_hit'), 'freezeAtChillSeconds': b('chill_freeze'),
                     'freezeSeconds': frost}],
        'flamer': [{'type': 'burn', 'secondsPerHit': b('burn_flame_add'), 'maxSeconds': b('burn_flame_cap')}],
        'bat': [{'type': 'stun', 'seconds': b('melee_stun_s')}],
        'baton': [{'type': 'stun', 'seconds': b('melee_stun_s')}],
        'hammer': [{'type': 'breach', 'tileDamage': k('nahkampf.kachelschadenHammer')}],
        'chainsaw': [{'type': 'breach', 'tileDamage': k('nahkampf.kachelschadenSaege')}],
        'iceblade': [{'type': 'freeze', 'freezeSeconds': frost, 'bossSlowSeconds': b('frost_boss_slow_s')}],
        'candycane': [{'type': 'lifesteal', 'healthPerKill': b('lifesteal_heal'), 'cooldownSeconds': b('killheal_cd')}],
    }
    am_einschlag = {
        'rocket': [{'type': 'explode', 'radiusPx': b('rocket_radius')}],
        'launcher': [{'type': 'explode', 'radiusPx': b('nade_radius')}],
        'giftgun': [{'type': 'explode', 'radiusPx': b('gift_radius'), 'tileDamageChance': b('gift_tile_chance')},
                    {'type': 'drop_loot', 'chance': b('gift_loot_chance'), 'items': ['cookie', 'ammo', 'medkit']}],
    }
    return am_ziel.get(kennung), am_einschlag.get(kennung)


def waffen(roh, aus):
    k, b, preise = roh.konstante, roh.balance, roh['preise']['laden']
    for kennung, w in list(roh['waffen'].items()) + list(roh['nahkampf'].items()):
        nah = w['melee']
        d = {'name': w['name'], 'description': texte.WAFFEN[kennung], 'kind': 'melee' if nah else 'gun', 'tier': w['tier'],
             'damageType': w['dtype'], 'damage': w['dmg'],
             # Abweichung: die Rate, mit der die Vorlage bei 60 Bildern/s wirklich angreift
             'attacksPerSecond': w['rateIst60Hz'],
             'knockbackPxPerSecond': w['kb'], 'noiseRadiusPx': w['noise']}
        if w.get('schwer'):
            d['feelsHeavy'] = True
        d['color'], d['icon'] = farbe(w['color']), 'icons/' + kennung
        if kennung != 'fist':
            d['handSprite'] = 'weapons/' + kennung
        d['sound'] = w['klang'] if not nah else ('katana' if w['dtype'] == 'blade' else 'melee_swing')
        if kennung in preise:
            d['shopPriceCredits'] = preise[kennung]
        if nah:
            d['behavior'] = {'type': 'melee_arc', 'reachPx': w['reach'], 'arcDegrees': w['arc']}
            if kennung == 'chainsaw':
                d['behavior'].update(type='melee_saw', heatSeconds=b('saw_heat_s'), lockSeconds=b('saw_lock_s'),
                                     coolPerSecond=b('saw_cool'))
            if kennung == 'katana':
                d['behavior']['deflectsBullets'] = True
            d['behavior']['sprite'] = 'fx/swing_' + kennung
        else:
            d['behavior'] = schuss_baustein(kennung, w, k, b)
        am_ziel, am_einschlag = trefferwirkungen(kennung, k, b)
        if am_ziel:
            d['onHit'] = am_ziel
        if am_einschlag:
            d['onImpact'] = am_einschlag
        if not nah:
            d['magazineSize'], d['reloadSeconds'] = w['mag'], w['reload']
            if w['ammo'] is None:
                d['endlessAmmo'] = True
            else:
                d['maxAmmo'] = w['ammo']
            if w['huelse']:
                d['ejectsCasings'] = True
        aus.schreibe('weapons', kennung, d)


# ---------------------------------------------------------------- Gegner und Bosse
DIENSTE = {'merchant': 'shop', 'barkeeper': 'bar', 'dj': 'music', 'fixer': 'jobs', 'streetdoc': 'doctor',
           'dealer': 'weapons', 'armorer': 'armor'}
STELLUNG = {'thug': 'hunter', 'zombie': 'hunter', 'bouncer': 'hunter', 'ninja': 'flanker', 'elfbot': 'flanker',
            'drone': 'flanker', 'heavy': 'close', 'swat': 'anchor', 'maxtac': 'anchor', 'terminator': 'anchor'}
SPRUECHE = {'civilian': 'civil_idle', 'scientist': 'civil_flee', 'thug': 'gang', 'gunner': 'gang', 'cop': 'cop_calm',
            'guard': 'corp', 'heavy': 'corp', 'ninja': 'corp', 'drone': 'robot', 'elfbot': 'robot', 'reindeer': 'rudi',
            'swat': 'law'}
NUR_GEREIZT = ('cop', 'bouncer')


def verhalten(kennung, g, k, b):
    if kennung == 'hostage':
        return {'type': 'captive'}
    if kennung == 'reindeer':
        return {'type': 'pet', 'fightSeconds': b('rudi_fight'), 'restSeconds': b('rudi_rest'), 'leashPx': b('ally_leash')}
    if kennung == 'merc':
        return {'type': 'mercenary', 'leashPx': b('ally_leash')}
    if kennung in DIENSTE:
        return {'type': 'service', 'service': DIENSTE[kennung]}
    if not g['weapon']:
        return {'type': 'civilian', 'reportsCrimes': True}
    block = {'type': 'brawler' if g['nahkampf'] else 'shooter', 'stance': STELLUNG.get(kennung, 'mixed')}
    if not g['nahkampf']:
        salve = g['weapon'] == 'smg'
        block['shotsPerAttack'] = k('gegnerBewegung.salveSmg') if salve else 1
        if salve:
            block['shotGapSeconds'] = k('gegnerBewegung.salvenabstand')
    if kennung in NUR_GEREIZT:
        block['onlyWhenProvoked'] = True
    if kennung == 'zombie':
        block['attacksEveryone'] = True
    return block


def angriff(g, roh):
    k, w = roh.konstante, {**roh['waffen'], **roh['nahkampf']}[g['weapon']]
    a = {'weapon': g['weapon'], 'damageFactor': g['dmg'], 'windupSeconds': g['ansage']}
    if g['nahkampf']:
        fest, durch_rate = k('gegnerAngriff.pauseNahkampf')
        a['pauseMinSeconds'] = a['pauseMaxSeconds'] = max(fest, durch_rate / w['rate'])
        return a
    fest, zufall, schrot = k('gegnerAngriff.pauseSchuss')
    faktor = schrot if g['weapon'] == 'shotgun' else 1
    streuung = w['spread'] + k('schuss.gegnerStreuung')
    a['pauseMinSeconds'], a['pauseMaxSeconds'] = fest * faktor, (fest + zufall) * faktor
    a['shot'] = {'projectileSpeedPxPerSecond': w['gegnerGeschossTempo'],
                 'projectileRangePx': roh['skalierung']['proj_range'], 'projectilesPerShot': w['gegnerKugeln'],
                 'spreadDegrees': streuung * (k('schuss.gegnerSchrotStreuung') if w['pellets'] > 1 else 1)}
    return a


def gegner(roh, aus):
    k, b, sprueche = roh.konstante, roh.balance, roh['texte_sprueche']
    for kennung, g in roh['gegner'].items():
        if kennung in roh['bosse']['bosse']:
            continue
        figuren = [kennung] + (['civilian_%d' % i for i in range(1, 8)] if kennung == 'civilian' else [])
        d = {'name': g['name'], 'characters': figuren, 'health': g['hp'], 'speedPxPerSecond': g['speed'],
             'radiusPx': g['radius']}
        if g['scale'] != 1:
            d['scale'] = g['scale']
        d.update({'body': g['body'], 'faction': g['faction'], 'sightPx': g['sight'], 'creditsMin': g['credits'][0],
                  'creditsMax': g['credits'][1]})
        if g['flying']:
            d['flying'] = True
        if g['kampfart']:
            d['canBeElite'] = True
        d['deathSound'] = 'robot_death' if g['body'] == 'robot' else 'npc_death'
        gruppe = SPRUECHE.get(kennung, kennung)
        if gruppe in sprueche:
            d['barks'] = 'barks.' + gruppe
        d['brain'] = verhalten(kennung, g, k, b)
        if g['weapon']:
            d['attack'] = angriff(g, roh)
        aus.schreibe('enemies', kennung, d)


def boss_angriffe(k, ist_krampus, raserei):
    """Alle Angriffe; Erholungen und Reihenzahlen: docs/vorlage/bereich_gegner."""
    def kopf(typ, gewicht, ansage, erholung, **mehr):
        return {'type': typ, 'weight': gewicht, **mehr, 'announceSeconds': ansage, 'recoverySeconds': erholung}

    kugelmasse = {'projectileSpeedPxPerSecond': k('bossKugelring.kugel')[0],
                  # Abweichung: 430 statt 544 px, wie alle Gegnerkugeln
                  'projectileRangePx': min(GRENZE_WEITE, k('bossKugelring.kugel')[0] * k('bossKugelring.kugelLebenRadius')[0]),
                  'projectileRadiusPx': k('bossKugelring.kugelLebenRadius')[1]}
    salven, _, takt = k('bossSpirale.schuesse')
    schuesse, laser_ansage, schussabstand = k('bossLaser.schuesse')
    zuender, zuender_schritt = k('bossMoerser.zuender')
    streuung = k('bossMoerser.streuung')
    radius, wucht = k('boss.moerserEinschlag')
    return {
        'charge': {
            **kopf('charge', 2, k('bossAnsturm.ansageBis'), 1.6, mayRepeat=True), 'lockSeconds': k('bossAnsturm.zieltBis'),
            'runSeconds': k('bossAnsturm.laufBis') - k('bossAnsturm.ansageBis'), 'speedPxPerSecond': k('bossAnsturm.tempo'),
            'damage': k('bossAnsturm.schadenKrampus'), 'hitMarginPx': k('bossAnsturm.trefferZuschlag'),
            'knockbackPxPerSecond': k('bossAnsturm.rueckstoss'), 'wallRecoverySeconds': 2},
        'chain_pull': {
            **kopf('chain_pull', 2, k('bossKette.ansageBis'), 1.6, minDistancePx=k('boss.nahangriffUnter'),
                   maxDistancePx=k('boss.mittelangriffUnter')),
            'lockSeconds': k('bossKette.zieltBis'), 'lengthPx': k('bossKette.laenge'),
            'halfWidthPx': k('bossKette.halbeBreite'), 'damage': k('bossKette.schaden')},
        'stomp': {
            **kopf('stomp', 3, k('bossStampfstoss.ansageBis'), 1.5, mayRepeat=True,
                   maxDistancePx=k('boss.nahangriffUnter')),
            'radiusPx': k('bossStampfstoss.radius'), 'damage': k('bossStampfstoss.schaden'),
            'knockbackPxPerSecond': k('bossStampfstoss.rueckstoss')},
        'bullet_ring': {
            **kopf('bullet_ring', 1, k('bossKugelring.takt')[0], 1.7),
            'rings': k('bossKugelring.ringeRaserei' if raserei else 'bossKugelring.ringe'),
            'ringGapSeconds': k('bossKugelring.takt')[1],
            'bulletsPerRing': k('bossKugelring.kugelnKrampus' if ist_krampus else 'bossKugelring.kugelnNikolaus'),
            **kugelmasse, 'damage': k('bossKugelring.kugel')[1], 'damageType': 'fire' if ist_krampus else 'energy'},
        'bullet_spiral': {
            **kopf('bullet_spiral', 1, k('bossSpirale.start'), 1.8),
            'arms': k('bossSpirale.armeRaserei' if raserei else 'bossSpirale.arme'),
            'turnDegreesPerSecond': grad(k('bossSpirale.drehung')), 'shotsPerArm': salven, 'shotGapSeconds': takt,
            **kugelmasse, 'damage': k('bossSpirale.kugel')[1]},
        'mortar': {
            **kopf('mortar', 1, k('bossMoerser.start'), 2), 'marksPerBrother': 3 if raserei else 2, 'fuseSeconds': zuender,
            'fuseStepSeconds': zuender_schritt, 'scatterMinPx': streuung[0], 'scatterMaxPx': streuung[0] + streuung[1],
            'radiusPx': radius, 'damage': wucht},
        'laser_sweep': {
            **kopf('laser_sweep', 1, laser_ansage, 1.6), 'lockSeconds': k('bossLaser.zieltBis'),
            'startOffsetDegrees': grad(k('bossLaser.startwinkel')), 'turnDegreesPerSecond': grad(k('bossLaser.drehung')),
            'shots': schuesse, 'shotGapSeconds': schussabstand,
            # Abweichung: 285 px/s und 430 px statt 420 px/s und 798 px
            'projectileSpeedPxPerSecond': min(GRENZE_TEMPO, k('bossLaser.kugel')[0]), 'projectileRangePx': GRENZE_WEITE,
            'projectileRadiusPx': k('bossLaser.kugelLebenRadius')[1], 'damage': k('bossLaser.kugel')[1]},
        'bomb_carpet': {
            **kopf('bomb_carpet', 2, k('bossTeppich.start'), 2), 'rows': 3, 'bombsPerRow': 3,
            'firstRowPx': k('bossTeppich.reiheAbstand')[0], 'rowGapPx': k('bossTeppich.reiheAbstand')[1],
            'bombGapPx': k('bossTeppich.spaltenAbstand')[0], 'fuseSeconds': k('bossTeppich.zuender')[0],
            'fuseStepSeconds': k('bossTeppich.zuender')[1], 'radiusPx': radius, 'damage': wucht}}


def bosse(roh, aus):
    k, b, daten = roh.konstante, roh.balance, roh['bosse']
    raserei = daten['raserei']
    for kennung, g in daten['bosse'].items():
        ist_krampus = kennung == 'krampus'
        ruhig, wild = boss_angriffe(k, ist_krampus, False), boss_angriffe(k, ist_krampus, True)
        helfer = daten['beschwoerung'][kennung]
        betaeubt = k('bossHelfer.betaeubt')
        if ist_krampus:
            namen = ['charge', 'chain_pull', 'stomp', 'bullet_ring']
            phasen = [{'fromHealthFraction': 1, 'damageFactor': 1, 'attacks': [ruhig[n] for n in namen]},
                      {'fromHealthFraction': raserei['BOSS_RAGE_FRAC'], 'damageFactor': raserei['BOSS_RAGE_DMG'],
                       'notice': 'notices.krampus_rage', 'attacks': [wild[n] for n in namen]}]
            schwellen = helfer['beiLebensanteil']
        else:
            namen = ['bullet_spiral', 'mortar', 'laser_sweep', 'bullet_ring']
            # Abweichung: Raserei (0,4) und Phase drei (0,35) sind eine Wendung, die zweite Beschwörung rückt auf 0,5
            phasen = [{'fromHealthFraction': 1, 'damageFactor': 1, 'attacks': [ruhig[n] for n in namen]},
                      {'fromHealthFraction': b('boss_p3'), 'damageFactor': raserei['BOSS_RAGE_DMG'],
                       'notice': 'notices.nikolaus_guards', 'attacks': [wild[n] for n in namen + ['bomb_carpet']]}]
            schwellen = [helfer['beiLebensanteil'][0], 0.5]
        rufe = [{'atHealthFraction': s, 'enemies': ['thug', 'elfbot'] if ist_krampus else ['elfbot'],
                 'countSolo': helfer['helfer'], 'countCoop': helfer['helferZuZweit'], 'stunSeconds': betaeubt[0]}
                for s in schwellen]
        if not ist_krampus:
            rufe.append({'atHealthFraction': b('boss_p3'), 'enemies': ['elfbot'], 'countSolo': 2, 'countCoop': 3,
                         'stunSeconds': k('boss.phase3WachenBetaeubt')[0], 'healthFactor': k('boss.phase3WachenLeben'),
                         'bossDamageTakenFactor': b('boss_guard_dr')})
        aus.schreibe('bosses', kennung, {
            'name': g['name'], 'character': kennung, 'health': g['hp'], 'speedPxPerSecond': g['speed'], 'radiusPx': g['radius'],
            'body': g['body'], 'faction': g['faction'], 'sightPx': g['sight'], 'wakePx': k('boss.erwachtUnter'),
            'creditsMin': g['credits'][0], 'creditsMax': g['credits'][1], 'touchDamage': k('boss.beruehrungSchaden'),
            'touchPauseSeconds': k('boss.beruehrungPause'), 'firstAttackSeconds': k('gegnerGrundwerte.bossErsterAngriff'),
            'approachSeconds': k('boss.naechsterAngriff'), 'approachUntilPx': k('boss.naehertSichAb'),
            'roarSound': 'boss_roar', 'deathSound': 'robot_death', 'phases': phasen, 'summons': rufe,
            'rollAnswer': [{n: w for n, w in ruhig['stomp'].items() if n not in ('maxDistancePx', 'mayRepeat')} | {'weight': 1}]})


# ---------------------------------------------------------------- Klassen, Implantate, Affixe, Items
def faktor(wert, betrag):
    return {'type': 'stat_factor', 'stat': wert, 'factor': betrag}


def faehigkeiten(k, b):
    granate, geschenk = k('faehigkeiten.prallgranate'), k('faehigkeiten.geschenke')
    regen = {'type': 'regenerate', 'delaySeconds': b('regen_delay'), 'healthPerSecond': b('medic_rate'),
             'maxHealthFraction': b('medic_cap')}
    return {
        'runner': ('ability_dash', {
            'type': 'dash', 'distancePx': b('dash_steps') * b('dash_step'), 'damage': b('dash_damage'), 'damageType': 'shock',
            'hitHalfWidthPx': k('faehigkeiten.dashTrefferbreite'), 'invulnerableSeconds': b('dash_invuln')},
            [faktor('rollCooldown', b('runner_dodge_mult'))]),
        # Abweichung: ein Fernhack statt vier Quickhacks; Kosten aus game.py quickhack_candidates (Roboter und
        # Geschütz wie Übernahme, Menschen wie Kurzschluss)
        'hacker': ('hack_done', {
            'type': 'hack', 'rangePx': 420, 'memoryMax': 10, 'memoryPerSecond': 0.8, 'memoryCostPerson': 3,
            'memoryCostRobot': 4, 'memoryCostTurret': 4, 'memoryCostDoor': 2, 'memoryCostSafe': 3, 'memoryCostMainframe': 6,
            'takeoverSeconds': b('hack_life'), 'personStunSeconds': 3, 'personDamage': 25, 'cameraOffSeconds': 20},
            [{'type': 'fast_hacking', 'doorSeconds': b('hacker_door_hold'), 'machineSeconds': b('hacker_safe_hold'),
              'mainframeSeconds': b('hacker_mainframe_hold')},
             {'type': 'enemy_sense', 'halfWidthPx': b('hacker_sight_x'), 'halfHeightPx': b('hacker_sight_y')}]),
        'tank': ('ability_charge', {
            'type': 'charge', 'seconds': b('charge_seconds'), 'speedPxPerSecond': b('charge_speed'),
            'damage': b('charge_damage'), 'hitMarginPx': k('faehigkeiten.rammeTrefferabstand'),
            'knockbackPxPerSecond': k('faehigkeiten.rammeRueckstoss'), 'propDamage': k('faehigkeiten.rammePropSchaden'),
            'invulnerableSeconds': b('charge_invuln'), 'noiseRadiusPx': k('faehigkeiten.laerm')},
            [faktor('damageTaken', b('tank_dr_mult'))]),
        'medic': ('ability_heal', {
            'type': 'heal_cloud', 'radiusPx': b('heal_radius'), 'health': b('heal_ability'),
            'reviveHealthFraction': b('heal_revive_frac')}, [faktor('reviveTime', b('medic_revive_mult')), regen]),
        'ghost': ('ability_cloak', {
            'type': 'cloak', 'seconds': b('cloak_seconds'), 'speedFactor': b('cloak_speed_mult'),
            'ambushDamageFactor': b('ambush_mult'), 'enemySearchSeconds': k('faehigkeiten.tarnungSuchzeit')},
            [{'type': 'silent_steps'}, {'type': 'ambusher', 'damageFactor': b('unaware_ghost_mult')}]),
        'pyro': ('ability_grenade', {
            'type': 'throw_charge', 'damage': b('pyro_nade_damage'), 'radiusPx': b('nade_radius'),
            'speedPxPerSecond': granate[0], 'flightSeconds': granate[1], 'bounces': granate[3],
            'projectileRadiusPx': granate[2]},
            [{'type': 'own_fire_immunity'}, faktor('explosionDamageTaken', b('pyro_explosive_mult'))]),
        'santa': ('ability_gift', {
            'type': 'gifts', 'giftCount': b('santa_gift_count'), 'damage': b('santa_gift_damage'),
            'radiusPx': b('gift_radius'), 'stepDegrees': grad(geschenk[0]), 'speedPxPerSecond': geschenk[1],
            'flightSeconds': k('faehigkeiten.geschenkeLeben'), 'packCount': b('santa_pack_count'),
            'packItems': ['medkit', 'ammo', 'cookie', 'gluehwein', 'shield']}, [])}


def klassen(roh, aus):
    bausteine = faehigkeiten(roh.konstante, roh.balance)
    for platz, (kennung, c) in enumerate(roh['klassen'].items()):
        klang, faehigkeit, passive = bausteine[kennung]
        beschreibung, hinweis, dauer = texte.KLASSEN[kennung]
        d = {'name': c['name']}
        if not c['spielbar']:
            d['hidden'] = True
        d.update({
            'order': platz, 'health': c['hp'], 'speedPxPerSecond': c['speed'],
            'guns': ['pistol', 'tranq'] if kennung == 'medic' else [c['gun']], 'melee': c['melee'], 'items': c['items'],
            'characters': {bruder: 'hero_%s_%s' % (bruder, kennung) for bruder in ('big', 'small')},
            'portraits': {bruder: 'ui/portrait_%s_%s' % (bruder, kennung) for bruder in ('big', 'small')},
            'abilityName': c['aname'], 'abilityDescription': beschreibung, 'abilityHint': hinweis, 'passiveDescription': dauer,
            'abilityCooldownSeconds': c['cd'], 'abilitySound': klang, 'ability': faehigkeit})
        if passive:
            d['passives'] = passive
        aus.schreibe('classes', kennung, d)


def mods(roh, aus):
    b = roh.balance
    bausteine = {
        'hp': [{'type': 'max_health', 'amount': b('hp_mod'), 'healNow': b('hp_mod')}],
        'speed': [faktor('moveSpeed', b('speed_mult'))],
        'crit': [{'type': 'crit', 'chance': b('crit_chance'), 'damageFactor': b('crit_mult')}],
        'vamp': [{'type': 'kill_heal', 'health': b('vamp_heal'), 'cooldownSeconds': b('killheal_cd')}],
        'armor': [faktor('damageTaken', b('armor_mult'))],
        'ammo': [faktor('ammoGain', b('ammo_gain_mult')), {'type': 'free_shot', 'chance': b('ammo_free_chance')}],
        'cool': [faktor('abilityCooldown', round(1 / b('cool_cdr'), 2))],
        'ricochet': [{'type': 'bouncing_bullets', 'bounces': b('ricochet_bounces')}],
        'regen': [{'type': 'regenerate', 'delaySeconds': b('regen_delay'), 'healthPerSecond': b('regen_rate'),
                   'maxHealthFraction': b('regen_cap')}],
        'boom': [faktor('explosionRadius', b('boom_radius_mult')),
                 {'type': 'kill_explosion', 'chance': b('boom_kill_chance'), 'radiusPx': b('boom_kill_radius'),
                  'damage': b('boom_kill_dmg')}],
        'frost': [{'type': 'frost_hits', 'slowSeconds': b('frost_slow_s'), 'bossSlowSeconds': b('frost_boss_slow_s'),
                   'speedFactor': b('frost_slow_mult'), 'freezeChance': b('frost_freeze_chance'),
                   'freezeSeconds': b('frost_freeze_s')}],
        'second': [{'type': 'second_life', 'healthFraction': b('second_frac'), 'invulnerableSeconds': b('second_invuln_s')}],
        'magnet': [faktor('creditPickupRange', b('magnet_range') / b('credit_range')), faktor('creditGain', b('magnet_mult'))],
        'berserk': [{'type': 'low_health_rage', 'belowHealthFraction': b('berserk_frac'),
                     'damageFactor': b('berserk_dmg_mult'), 'speedFactor': b('berserk_speed_mult')}],
        'drone': [{'type': 'companion_drone', 'damage': b('drone_dmg'), 'intervalSeconds': b('drone_cd'),
                   'retrySeconds': b('drone_retry_s'), 'rangePx': b('drone_range'),
                   'speedPxPerSecond': roh.konstante('drohneDesSpielers.geschossTempo')}],
        'thorns': [{'type': 'thorns', 'damage': b('thorns_dmg')}],
        'dodge': [faktor('rollCooldown', b('dodge_cd_mult')), {'type': 'deflecting_roll'}],
        'melee': [faktor('meleeDamage', b('melee_dmg_mult')), faktor('meleeReach', b('melee_reach_mult'))],
        'shield': [{'type': 'shield_emitter', 'shield': b('shield_pool'), 'delaySeconds': b('shield_delay'),
                    'shieldPerSecond': b('shield_rate')}],
        'brother': [{'type': 'brother_bond', 'rangePx': b('brother_range'), 'damageFactor': b('brother_dmg_mult'),
                     'damageTakenFactor': b('brother_dr_mult')}]}
    for kennung, m in roh['mods'].items():
        aus.schreibe('mods', kennung, {
            'name': m['name'], 'description': texte.MODS[kennung], 'color': farbe(m['color']), 'icon': 'icons/mod_' + kennung,
            'passives': bausteine[kennung]})


def affixe(roh, aus):
    b = roh.balance
    deckkraft = 255
    nah = b('affix_sprung_melee')
    bausteine = {
        'panzer': [{'type': 'armor_skin', 'healthFactor': b('affix_panzer_hp')}],
        'schild': [{'type': 'shield_emitter', 'shield': b('affix_schild'), 'delaySeconds': b('affix_schild_delay'),
                    'shieldPerSecond': b('affix_schild_rate')}],
        'tarn': [{'type': 'near_invisible', 'nearPx': b('affix_tarn_near'),
                  'farOpacity': round(b('affix_tarn_alpha') / deckkraft, 2),
                  'nearOpacity': round(b('affix_tarn_near_alpha') / deckkraft, 2)}],
        'sprung': [{'type': 'leaper', 'cooldownSeconds': b('affix_sprung_cd'), 'meleeMinPx': nah[0], 'meleeMaxPx': nah[1],
                    'rangedBelowPx': b('affix_sprung_ranged')}],
        'feuer': [{'type': 'fire_attacks'}, {'type': 'death_explosion', 'radiusPx': b('affix_feuer_radius'),
                                             'damage': b('affix_feuer_dmg')}],
        'frost': [{'type': 'chill_attacks', 'chillSeconds': b('affix_frost_chill')},
                  {'type': 'death_frost', 'radiusPx': b('affix_frost_nova_radius'), 'chillSeconds': b('affix_frost_nova_chill')}],
        'vampir': [{'type': 'drain', 'damageFraction': b('affix_vampir_frac')}]}
    for kennung, a in roh['affixe'].items():
        aus.schreibe('affixes', kennung, {'name': a['name'], 'description': texte.AFFIXE[kennung], 'color': farbe(a['color']),
                                          'passives': bausteine[kennung]})


def items(roh, aus):
    k, b, wirkung = roh.konstante, roh.balance, roh['items']['wirkung']
    beute, automat = roh['items']['beuteliste'], roh['preise']['automat']['VENDING_POOL']
    wurf = {'throwSpeedPxPerSecond': k('gegenstaende.wurf')[0], 'flightSeconds': k('gegenstaende.wurfLebenRadius')[0],
            'bounces': k('gegenstaende.wurfAbpraller')}
    zone = k('geschosse.molotowZone')
    benutzen = {
        'medkit': ('heal', {'type': 'heal', 'health': b('heal_medkit')}),
        'cookie': ('heal', {'type': 'heal', 'health': b('heal_cookie')}),
        'gluehwein': ('heal', {'type': 'mulled_wine', 'health': b('heal_wine'), 'seconds': wirkung['ITEM_WINE_SECONDS'],
                               'damageFactor': k('spieler.schadenGluehwein'),
                               'aimSwayDegrees': grad(k('spieler.gluehweinSchwanken')[1])}),
        'stim': ('powerup', {'type': 'stimulate', 'seconds': wirkung['ITEM_STIM_SECONDS'], 'speedFactor': k('spieler.tempoStim'),
                             'abilityRechargeFactor': k('spieler.stimAbklingen')}),
        'shield': ('powerup', {'type': 'add_shield', 'shield': b('shield_cell'), 'maxShield': b('shield_cell_cap')}),
        'keycard': ('door_open', {'type': 'unlock'}),
        'grenade': ('ability_grenade', {'type': 'throw_explosive', 'damage': k('gegenstaende.wurf')[1],
                                        'radiusPx': b('nade_radius'), **wurf}),
        'emp': ('ability_grenade', {
            'type': 'throw_emp', 'robotRadiusPx': wirkung['EMP_RADIUS'], 'deviceRadiusPx': wirkung['EMP_PROP_RADIUS'],
            'doorRadiusPx': k('emp.tuerenRadius'), 'robotStunSeconds': k('emp.betaeubung'),
            'bossStunSeconds': k('emp.betaeubungBoss'), 'robotDamage': k('emp.schaden'),
            'deviceOffSeconds': wirkung['EMP_DISABLE_SECONDS'], 'generatorDamage': wirkung['EMP_GENERATOR_DAMAGE'], **wurf}),
        'molotov': ('ability_grenade', {'type': 'throw_fire', 'radiusPx': zone[0], 'seconds': zone[1], **wurf})}
    for kennung, i in roh['items']['taschenitems'].items():
        klang, wirkt = benutzen[kennung]
        aus.schreibe('items', kennung, {
            'name': i['name'], 'description': texte.ITEMS[kennung], 'icon': 'icons/' + kennung,
            'shopPriceCredits': roh['preise']['laden'][kennung], 'lootWeight': beute.count(kennung),
            'vendingWeight': automat.count(kennung), 'sound': klang, 'use': wirkt})


# ---------------------------------------------------------------- Welt
def props(roh, aus):
    bilder = collections.defaultdict(list)
    for kennung, p in lies(os.path.join(aus.ordner, 'sprites', 'sprites.json'))['props'].items():
        if not p.get('district'):
            bilder[p['kind']].append((p['variant'], kennung))
    for kennung, p in lies(os.path.join(roh.ordner, 'welt', 'props.json')).items():
        d = {'name': texte.PROPS[kennung], 'sprites': [bild for _, bild in sorted(bilder[kennung])],
             'blocksMovement': p['blocksMovement'], 'blocksBullets': p['blocksBullets'], 'blocksSight': p['blocksSight'],
             'cover': p['cover'], 'footprintTilesX': p['tileFootprint'][0], 'footprintTilesY': p['tileFootprint'][1],
             'destructible': p['destructible']}
        if p['destructible']:
            d['health'] = p['hp']
        for feld in ('body', 'explosion'):
            if p[feld]:
                d[feld] = p[feld]
        if p['light']:
            licht = p['light']
            d['light'] = {'xPx': licht['xPx'], 'yPx': licht['yPx'], 'radiusPx': licht['radiusPx'],
                          'intensity': licht['intensity']}
            if 'intensityWhenOpen' in licht:
                d['light']['openIntensity'] = licht['intensityWhenOpen']
            d['light']['colors'] = licht.get('colorsByVariant') or [licht['color']]
        if p['interaction']:
            d['interaction'] = interaktion(p['interaction'])
        if 'turret' in p:
            d['turret'] = geschuetz(p['turret'], roh.balance)
        if 'camera' in p:
            d['camera'] = p['camera']
        if p['lootOnDestroy']:
            d['lootOnDestroy'] = [fund(f) for f in p['lootOnDestroy']]
        aus.schreibe('props', kennung, d)


def interaktion(i):
    umbenannt = {'type': 'kind', 'creditsHacker': 'hackerCredits'}
    # Automatenware steht als vendingWeight an den Items, Zeiten des Netzläufers an seiner Klasse
    ausgelassen = ('items', 'holdSecondsHacker', 'holdSecondsKeycard')
    return {umbenannt.get(k, k): v for k, v in i.items() if k not in ausgelassen}


def geschuetz(t, b):
    return {'rangePx': t['rangePx'], 'turnDegreesPerSecond': grad(t['turnRadPerSecond']),
            'lockArcDegrees': grad(t['lockArcRad']), 'lockSeconds': t['lockSeconds'], 'cooldownSeconds': t['cooldownSeconds'],
            'projectileSpeedPxPerSecond': t['bulletSpeedPx'],
            # Abweichung: 430 statt 513 px, wie alle Gegnerkugeln
            'projectileRangePx': min(GRENZE_WEITE, t['bulletSpeedPx'] * t['bulletLifeSeconds']),
            'damage': b('turret_dmg_base'), 'damagePerFloor': b('turret_dmg_floor'),
            'hostileDamageFactor': b('turret_dmg_mult_hostile')}


def fund(f):
    d = {'chance': f['chance'], 'items': f.get('itemPool') or [f['item']]}
    if 'min' in f:
        d['amountMin'], d['amountMax'] = f['min'], f['max']
    if f.get('onlyIfUnused'):
        d['onlyIfUnused'] = True
    return d


def auftraege(roh, aus):
    k, vorlage = roh.konstante, roh['auftraege']
    ziele = {
        'steal': {'type': 'interact', 'prop': 'safe', 'raisesAlarm': False},
        'hack': {'type': 'interact', 'prop': 'mainframe', 'raisesAlarm': True},
        'kill': {'type': 'kill', 'targetHealthFactor': k('ebene.auftragszielLeben'),
                 'targetAffixes': ['schild', 'panzer', 'tarn']},
        'destroy': {'type': 'destroy', 'prop': 'generator'},
        'rescue': {'type': 'free', 'captive': 'hostage'},
        'boss': {'type': 'defeat_boss'}}
    for kennung, (name, titel, beschreibungen, wege) in texte.AUFTRAEGE.items():
        quelle = vorlage['texte'].get(kennung, {})
        aus.schreibe('objectives', kennung, {
            'name': name, 'titles': titel or ziel_platzhalter(quelle['titel']),
            'descriptions': beschreibungen or ziel_platzhalter(quelle['beschreibung']), 'ways': wege,
            'rewardCredits': vorlage['grundlohn'], 'goal': ziele[kennung]})


def ziel_platzhalter(zeilen):
    return [z.replace('{n}', '{target}').replace('Keycard', 'Schlüsselkarte') for z in zeilen]


def ebenen(roh, aus):
    level = collections.defaultdict(list)
    for pfad in sorted(glob.glob(os.path.join(aus.ordner, 'levels', '*.json'))):
        level[lies(pfad)['floor']].append((os.path.splitext(os.path.basename(pfad))[0], lies(pfad)))
    details = roh['viertel_details']
    for e in roh['ebenen']:
        nummer, viertel = e['ebene'], e['viertel']
        v = roh['viertel'][viertel]
        figuren = collections.Counter(s['kind'] for _, karte in level[nummer] for s in karte['spawns'] if s.get('role') != 'boss')
        d = {'number': nummer, 'name': e['name'], 'districtName': v['name'], 'district': VIERTEL[viertel]}
        if e['boss']:
            d['boss'] = e['boss']
        d.update({
            'track': e['musik'], 'levels': [kennung for kennung, _ in level[nummer]],
            'objectives': sorted({o['type'] for _, karte in level[nummer] for o in karte['objectives']}),
            'enemyMix': dict(figuren.most_common()), 'ambientLight': v['umgebungslicht'], 'accentColor': farbe(v['akzent']),
            'bulbColors': [farbe(f) for f in details['bulbs'][str(viertel)]],
            'windowColor': farbe(details['window'][str(viertel)])})
        aus.schreibe('floors', '%02d' % nummer, d)


# ---------------------------------------------------------------- Optionen und Texte
def optionen(roh, aus):
    stufen, wirkung = roh['optionen']['stufen'], roh['optionen']['wirkung']
    vorgaben = roh['optionen']['vorgaben']

    def paare(liste):
        return [{'id': str(kennung), 'name': name} for kennung, name in liste]

    def nummern(namen, werte=None):
        kennungen = ['off', 'soft', 'normal', 'strong']
        return [{'id': kennungen[i], 'name': name, **({'value': werte[str(i)]} if werte else {})}
                for i, name in enumerate(namen)]

    blitz = [{**wahl, 'lightFactor': wirkung['flash_level.light_mult'][str(i)],
              'hurtFactor': wirkung['flash_level.hurt_mult'][str(i)]}
             for i, wahl in enumerate(nummern(stufen['COMFORT_LEVELS'], wirkung['flash_level.flash_mult']))]
    laut = [{'id': str(i), 'name': 'Aus' if i == 0 else '%d %%' % (i * 10), 'value': i / 10} for i in stufen['VOL_STEPS']]
    alle = {
        'resolution': ('picture', paare(stufen['RESOLUTIONS']), vorgaben['resolution']['vorgabe']),
        'display': ('picture', paare(stufen['DISPLAY_MODES']), vorgaben['display']['vorgabe']),
        'zoom': ('picture', [{'id': 'x%d' % round(z * 100), 'name': '%d %%' % round(z * 100), 'value': z}
                             for z in stufen['ZOOMS']], 'x%d' % round(vorgaben['zoom']['vorgabe'] * 100)),
        'screen': ('picture', paare(stufen['SCREENS']), vorgaben['screen']['vorgabe']),
        'seat': ('picture', [{'id': 'big', 'name': 'Kai'}, {'id': 'small', 'name': 'Milo'}], vorgaben['seat']['vorgabe']),
        'blend': ('picture', [{'id': i, 'name': n, 'value': s} for i, n, s in stufen['BLENDS']], vorgaben['blend']['vorgabe']),
        'split_zoom': ('picture', [{'id': 'steps%d' % i, 'name': n, 'value': i} for i, n in stufen['SPLITZOOMS']],
                       'steps%d' % vorgaben['splitzoom']['vorgabe']),
        'crosshair': ('picture', paare(stufen['CROSSES']), vorgaben['cross']['vorgabe']),
        'shake': ('comfort', nummern(stufen['COMFORT_LEVELS'], wirkung['shake_level.shake_mult']), 'normal'),
        'flash': ('comfort', blitz, 'normal'),
        'volume_master': ('sound', laut, str(vorgaben['vol_master']['vorgabe'])),
        'volume_music': ('sound', laut, str(vorgaben['vol_music']['vorgabe'])),
        'volume_sfx': ('sound', laut, str(vorgaben['vol_sfx']['vorgabe'])),
        'aim_assist': ('controls', nummern(stufen['AIM_LEVELS'], wirkung['aim_level.aim_mult']), 'normal'),
        # Die Vorlage nennt für die Vibration keine Zahlen; "Sanft" halbiert sie
        'rumble': ('controls', nummern(stufen['RUMBLE_LEVELS'], {'0': 0, '1': 0.5, '2': 1}), 'normal')}
    for platz, (kennung, (gruppe, wahl, vorgabe)) in enumerate(alle.items()):
        name, hilfe = texte.HILFE[kennung]
        aus.schreibe('options', kennung, {'name': name, 'help': hilfe, 'group': gruppe, 'order': platz,
                                          'defaultChoice': vorgabe, 'choices': wahl})


def textdateien(roh, aus):
    def ersetzt(zeile):
        for ende, neu in texte.SPRUCH_ERSATZ_NACH_ENDE.items():
            if zeile.endswith(ende):
                return neu
        return texte.SPRUCH_ERSATZ.get(zeile, zeile)

    sprueche = {gruppe: [ersetzt(z) for z in zeilen] for gruppe, zeilen in roh['texte_sprueche'].items()}
    for gruppe, zeilen in roh['gangs']['sprueche'].items():
        sprueche['gang_' + gruppe] = zeilen
    aus.schreibe('texts', 'barks', {'entries': sprueche})
    dialoge = roh['texte_dialoge']
    entries = {'intro': [ersetzt(z) for z in dialoge['intro']], 'outro': dialoge['outro']}
    for i, gespraech in enumerate(dialoge['lagerfeuer'], 1):
        entries['campfire_%d' % i] = ['%s: %s' % (zeile['wer'], ersetzt(zeile['text'])) for zeile in gespraech]
    aus.schreibe('texts', 'dialogs', {'entries': entries})
    aus.schreibe('texts', 'tips', {'entries': {'loading': texte.TIPPS}})
    aus.schreibe('texts', 'notices', {'entries': texte.MELDUNGEN})
    orte = {'streets': roh['auftraege']['strassen'], 'targets': roh['auftraege']['zielnamen']}
    for viertel, strassen in roh['gangs']['strassen'].items():
        orte['streets_' + VIERTEL[int(viertel)]] = strassen
        orte['gangs_' + VIERTEL[int(viertel)]] = [name for name, _ in roh['gangs']['gangs'][viertel]]
    aus.schreibe('texts', 'names', {'entries': orte})
    # Mehr als drei Sterne kommen laut Triage später
    aus.schreibe('texts', 'wanted', {'entries': {'stars': roh['fahndung']['STAR_NAMES'][1:4]}})


def main():
    argumente = [a for a in sys.argv[1:] if not a.startswith('--')]
    if len(argumente) != 2:
        sys.exit(__doc__)
    roh, aus = Rohdaten(argumente[0]), Ausgabe(argumente[1], '--ueberschreiben' in sys.argv)
    for schritt in (tuning, waffen, gegner, bosse, klassen, mods, affixe, items, props, auftraege, ebenen, optionen, textdateien):
        schritt(roh, aus)
    print('CONTENT OK', dict(aus.geschrieben), 'unverändert gelassen:', aus.behalten)


if __name__ == '__main__':
    main()
