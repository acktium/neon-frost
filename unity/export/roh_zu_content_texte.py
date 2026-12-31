# ALTBESTAND, nicht mehr ausführen: Die Quelle ist unity/Content (siehe README.md in diesem Ordner).
"""Deutsche Texte für roh_zu_content.py: Beschreibungen mit Platzhaltern statt Zahlen (W-19).

{feld} ist ein Feld derselben Datei, {baustein.feld} ein Feld eines Bausteins, {thema.feld} eine Zahl aus tuning.
Zusätze: :percent (0,4 = 40), :bonus (1,2 = 20), :reduction (0,8 = 20), :meters (Pixel in Meter).
"""

WAFFEN = {
    'pistol': 'Treue Dienstpistole. Munition geht nie aus.',
    'smg': 'Spuckt Blei. Schwach gegen Panzerung.',
    'shotgun': '{behavior.projectilesPerShot} Schrote, wirft Gegner zurück, zerlegt Türen, auch verriegelte.',
    'rifle': 'Durchschlägt Gegner. Stark gegen Panzerung.',
    'railgun': 'Lädt kurz auf und lange nach, {magazineSize} Schuss. Strahl durch Wände und bis zu '
               '{behavior.maxTargets} Gegner; jeder weitere bekommt weniger ab.',
    'rocket': 'Rakete. Macht aus Wänden Türen.',
    'launcher': 'Granaten prallen bis zu {behavior.bounces}-mal ab und explodieren im Umkreis von '
                '{explode.radiusPx:meters} m, auch um Ecken.',
    'minigun': 'Braucht {behavior.spinUpSeconds} s Anlauf, macht langsam, hört nicht auf.',
    'tranq': 'Lautlos. Schläfert Menschen ein, Gepanzerte nur kurz. Roboter lachen nur.',
    'snowgun': 'Kälte stapelt sich und friert Gegner für {chill.freezeSeconds} s ein. Bosse und Cyberpsychos werden nur '
               'langsamer. Gefrorene nehmen im Nahkampf {combat.frozenMeleeDamageFactor}-fachen Schaden.',
    'flamer': 'Kurze Reichweite, säuft Sprit. Aus der Nähe brutal, zündet Fässer und Kisten. Stahl und Türen halten stand.',
    'tesla': 'Blitz springt auf bis zu {behavior.maxTargets} Ziele, jedes nächste bekommt '
             '{behavior.damageFactorPerJump:reduction} % weniger Schaden. Verschont Passanten, betäubt.',
    'ricochet': 'Sägeblätter prallen bis zu {behavior.bounces}-mal von Wänden ab.',
    'giftgun': 'Geschenk explodiert im Umkreis von {explode.radiusPx:meters} m. '
               '{drop_loot.chance:percent} % Chance auf Lebkuchen, Munition oder Medkit.',
    'fist': 'Immer dabei.',
    'bat': 'Schleudert Gegner weg, betäubt {stun.seconds} s (Bosse nicht).',
    'katana': 'Schnell. Wehrt Kugeln im Schwung ab.',
    'hammer': 'Langsam. Reißt Wände und verriegelte Türen ein.',
    'baton': 'Betäubt {stun.seconds} s (Bosse nicht). Brät Roboter.',
    'iceblade': 'Friert bei einem Treffer sofort {freeze.freezeSeconds} s ein. Bosse und Cyberpsychos werden nur langsamer.',
    'candycane': 'Süß. Wer damit tötet, heilt {lifesteal.healthPerKill} LP, höchstens alle {lifesteal.cooldownSeconds} s.',
    'chainsaw': 'Gedrückt halten. Sägt sich durch alles, auch Türen. Überhitzt nach {behavior.heatSeconds} s Dauerbetrieb, '
                'dann {behavior.lockSeconds} s Pause.',
}

ITEMS = {
    'medkit': 'Heilt {use.health} LP. Selten, also gut überlegen, wann.',
    'grenade': 'Werfen. Bumm. Reißt Wände und verriegelte Türen weg.',
    'emp': 'Betäubt Roboter {use.robotStunSeconds} s, legt Geschütze und Kameras {use.deviceOffSeconds} s lahm, beschädigt '
           'Generatoren und öffnet verriegelte Türen.',
    'molotov': 'Feuerteppich für {use.seconds} s.',
    'keycard': 'Öffnet eine verriegelte Tür oder einen Safe.',
    'cookie': 'Heilt {use.health} LP. Rentiere lieben ihn.',
    'gluehwein': 'Heilt {use.health} LP und gibt {use.seconds} s lang {use.damageFactor:bonus} % mehr Schaden. Leicht wackelig.',
    'stim': '{use.seconds} s lang {use.speedFactor:bonus} % mehr Tempo, und die Fähigkeit lädt '
            '{use.abilityRechargeFactor}-mal so schnell.',
    'shield': 'Gibt {use.shield} Schild, höchstens bis {use.maxShield}.',
}

# Tragen zwei Bausteine denselben Typ, teilen sie sich einen Platzhalternamen; dort beschreibt der Text ohne Zahl.
MODS = {
    'hp': '{max_health.amount} mehr höchstes Leben, heilt sofort {max_health.healNow} LP.',
    'speed': '{stat_factor.factor:bonus} % mehr Tempo.',
    'crit': '{crit.chance:percent} % Chance auf {crit.damageFactor}-fachen Schaden. Alle Boni zusammen höchstens '
            'x{combat.maxDamageFactor}.',
    'vamp': 'Tötungen im Nahkampf heilen {kill_heal.health} LP, höchstens alle {kill_heal.cooldownSeconds} s.',
    'armor': '{stat_factor.factor:reduction} % weniger erlittener Schaden. Alle Panzerungen zusammen höchstens '
             '{combat.maxDamageReduction:percent} %.',
    'ammo': '{stat_factor.factor:bonus} % mehr Munition aus Funden und Läden. {free_shot.chance:percent} % der Schüsse '
            'kosten nichts.',
    'cool': 'Die Fähigkeit ist {stat_factor.factor:reduction} % früher wieder bereit.',
    'ricochet': 'Einfache Kugeln prallen {bouncing_bullets.bounces}-mal von Wänden ab. Raketen, Granaten, Flammen und '
                'Sägeblätter bleiben, wie sie sind.',
    'regen': 'Nach {regenerate.delaySeconds} s ohne Treffer heilt {regenerate.healthPerSecond} LP je Sekunde, bis '
             '{regenerate.maxHealthFraction:percent} % Leben.',
    'boom': 'Deine Explosionen reichen {stat_factor.factor:bonus} % weiter. {kill_explosion.chance:percent} % deiner '
            'Tötungen lösen eine kleine Explosion mit {kill_explosion.damage} Schaden aus.',
    'frost': 'Direkte Treffer bremsen Gegner {frost_hits.slowSeconds} s auf {frost_hits.speedFactor:percent} % Tempo, '
             '{frost_hits.freezeChance:percent} % frieren {frost_hits.freezeSeconds} s ein. Bosse und Cyberpsychos '
             'frieren nicht ein.',
    'second': 'Einmal je Ebene: statt zu Boden zu gehen {second_life.healthFraction:percent} % Leben und '
              '{second_life.invulnerableSeconds} s unverwundbar.',
    'magnet': 'Credits fliegen aus doppelter Entfernung zu dir und sind mehr wert.',
    'berserk': 'Unter {low_health_rage.belowHealthFraction:percent} % Leben {low_health_rage.damageFactor:bonus} % mehr '
               'Schaden und {low_health_rage.speedFactor:bonus} % mehr Tempo. Alle Boni zusammen höchstens '
               'x{combat.maxDamageFactor}.',
    'drone': 'Drohne schießt alle {companion_drone.intervalSeconds} s auf feindliche Gegner in Sicht, '
             '{companion_drone.damage} Schaden, bis {companion_drone.rangePx:meters} m.',
    'thorns': 'Wer dich im Nahkampf trifft, bekommt {thorns.damage} Schockschaden und ist kurz betäubt.',
    'dodge': 'Die Ausweichrolle ist {stat_factor.factor:reduction} % früher wieder bereit und wirft Kugeln zurück.',
    'melee': 'Mehr Nahkampfschaden und mehr Reichweite.',
    'shield': 'Eigener Schild bis {shield_emitter.shield}. Lädt nach {shield_emitter.delaySeconds} s ohne Treffer mit '
              '{shield_emitter.shieldPerSecond} je Sekunde nach.',
    'brother': 'Steht dein Bruder höchstens {brother_bond.rangePx:meters} m neben dir: {brother_bond.damageFactor:bonus} % '
               'mehr Schaden, {brother_bond.damageTakenFactor:reduction} % weniger erlittener Schaden.',
}
AFFIXE = {
    'panzer': '{armor_skin.healthFactor:bonus} % mehr Leben, der Körper zählt als Panzerung: Energie wirkt, Klingen weniger.',
    'schild': '{shield_emitter.shield} Schild, lädt nach {shield_emitter.delaySeconds} s ohne Treffer wieder auf.',
    'tarn': 'Fast unsichtbar, bis er nah ist, angreift oder getroffen wird.',
    'sprung': 'Springt alle {leaper.cooldownSeconds} s auf dich zu oder weg.',
    'feuer': 'Angriffe setzen in Brand. Explodiert beim Tod mit {death_explosion.damage} Schaden, also Abstand halten.',
    'frost': 'Treffer kühlen dich {chill_attacks.chillSeconds} s. Beim Tod Kältewelle in der Nähe.',
    'vampir': 'Heilt sich um {drain.damageFraction:percent} % des Schadens, der wirklich durchkommt.',
}

# Kennung: (Beschreibung der Fähigkeit, Kurzhinweis, Dauerwirkung)
KLASSEN = {
    'runner': ('Bis {ability.distancePx:meters} m in Blickrichtung durch Gegner und Kugeln, {ability.damage} Schockschaden auf '
               'der Linie, {ability.invulnerableSeconds} s unverwundbar. Wand oder Boss stoppt ihn.',
               'Bis {ability.distancePx:meters} m durch Gegner und Kugeln, {ability.damage} Schock.',
               'Tempo {speedPxPerSecond}. Die Ausweichrolle ist {stat_factor.factor:reduction} % früher wieder bereit.'),
    'hacker': ('Die Klammer zeigt das Ziel in Blickrichtung und seine Kosten. Roboter und Geschütze kämpfen '
               '{ability.takeoverSeconds} s für euch, Menschen bekommen {ability.personDamage} Schockschaden, Türen und Safes '
               'gehen auf, Kameras aus. Speicher {ability.memoryMax}, lädt nach.',
               'Klammer zeigt Ziel und Kosten. Hackt genau dieses Ziel.',
               'Hackt Türen in {fast_hacking.doorSeconds} s, Safe, Terminal und Geldautomat in {fast_hacking.machineSeconds} s, '
               'den Mainframe in {fast_hacking.mainframeSeconds} s. Sieht nahe Gegner durch Wände.'),
    'tank': ('{ability.seconds} s geradeaus, bricht Wände, Türen und Props, {ability.damage} Wucht je Gegner, '
             '{ability.invulnerableSeconds} s unverwundbar und laut.',
             '{ability.seconds} s durch Wände und Türen, {ability.damage} Wucht je Gegner.',
             '{health} Leben, Tempo {speedPxPerSecond}. {stat_factor.factor:reduction} % weniger erlittener Schaden; alle '
             'Panzerungen zusammen höchstens {combat.maxDamageReduction:percent} %.'),
    'medic': ('Heilt Brüder im Umkreis von {ability.radiusPx:meters} m um {ability.health} LP und löscht Brand. Ein liegender '
              'Bruder im Kreis steht mit {ability.reviveHealthFraction:percent} % Leben auf.',
              'Heilt im Umkreis {ability.health} LP und stellt den Bruder auf.',
              'Hilft {stat_factor.factor:reduction} % schneller auf. Nach {regenerate.delaySeconds} s ohne Treffer heilt er '
              '{regenerate.healthPerSecond} LP je Sekunde bis {regenerate.maxHealthFraction:percent} % Leben. Startet mit '
              'Pistole und Sandmännchen.'),
    'ghost': ('{ability.seconds} s unsichtbar, {ability.speedFactor:bonus} % mehr Tempo, Gegner verlieren dich. Der erste '
              'Angriff trifft mit {ability.ambushDamageFactor}-fachem Schaden und beendet die Tarnung.',
              '{ability.seconds} s unsichtbar, erster Angriff {ability.ambushDamageFactor}-facher Schaden.',
              'Schritte machen keinen Lärm. Ahnungslose nehmen {ambusher.damageFactor}-fachen statt '
              '{combat.unawareDamageFactor}-fachen Schaden.'),
    'pyro': ('Sprengladung mit {ability.damage} Explosivschaden. Bricht Wände und Türen und trifft Gruppen. Abstand halten!',
             '{ability.damage} Explosivschaden. Abstand halten!',
             'Eigenes Feuer schadet dir nicht. Explosionen treffen dich {stat_factor.factor:reduction} % schwächer.'),
    'santa': ('{ability.giftCount} Sprenggeschenke nach vorn mit je {ability.damage} Explosivschaden, {ability.packCount} '
              'Päckchen hinter dich.',
              '{ability.giftCount} Sprenggeschenke vorn, {ability.packCount} Päckchen hinten.',
              'Ho. Ho. Ho. Keine Dauerwirkung; die Stärke sind Bescherung, Geschenkwerfer und Zuckerstange.'),
}

# Kennung: (Name, Titel, Beschreibungen, Lösungswege); Titel und Beschreibungen None = aus der Vorlage
AUFTRAEGE = {
    'steal': ('Safe', None, None, ['Schlüsselkarte vom Manager', 'Als Netzläufer den Safe hacken',
                                   'Safe mit einer Sprengung öffnen']),
    'kill': ('Zielperson', None, None, ['Leise aus dem Hinterhalt', 'Ein explosives Fass in der Nähe nutzen',
                                        'Offener Kampf mit Deckung']),
    'destroy': ('Generatoren', None, None, ['Generatoren beschießen', 'EMP-Granate legt sie lahm und beschädigt sie',
                                            'Explosive Fässer daneben zünden']),
    'rescue': ('Geisel', None, None, ['Zellentür mit einer Schlüsselkarte', 'Als Netzläufer die Tür hacken',
                                      'Wachen ablenken, dann rein']),
    'hack': ('Mainframe', None, None, ['Mainframe direkt hacken', 'Vorher die Kameras ausschalten',
                                       'Der Netzläufer braucht viel weniger Zeit']),
    'boss': ('Boss', ['Der Weg nach oben führt über {target}'],
             ['{target} wartet. Bringt Feuerkraft mit, und nutzt die Deckung.'],
             ['Ansagen lesen, ausweichen, in der Erholung angreifen']),
}

HILFE = {
    'resolution': ('Auflösung', 'Auflösung für Monitor und Fenster. Niedriger entlastet den PC.'),
    'display': ('Anzeige', 'Vollbild oder Fenster. Die Wahl wird gespeichert.'),
    'zoom': ('Zoom', 'Kamera näher oder weiter. Im Spiel geht das auch mit + und −.'),
    'screen': ('Geteiltes Bild', 'Dynamisch teilt das Bild nur bei Abstand, sonst bleibt eine gemeinsame Kamera.'),
    'seat': ('Wer sitzt links', 'Anzeigen und Bildhälfte im geteilten Bild folgen dieser Wahl.'),
    'blend': ('Übergang', 'Wie ruhig das Bild beim Teilen und Zusammenführen überblendet.'),
    'split_zoom': ('Zoom im geteilten Bild', 'Etwas weiter herauszoomen, damit beide mehr Umgebung sehen.'),
    'crosshair': ('Fadenkreuz', 'Größeres Fadenkreuz, wenn das normale im Neon untergeht.'),
    'shake': ('Wackeln', 'Aus heißt wirklich aus: kein Wackeln und kein Kamerastoß.'),
    'flash': ('Blitze', 'Aus entfernt Vollbild-Blitze; Warnungen bleiben schwach sichtbar.'),
    'volume_master': ('Gesamtlautstärke', 'Regelt alles zusammen. Null ist wirklich stumm.'),
    'volume_music': ('Musik', 'Regelt die Musik, zusätzlich zur Gesamtlautstärke.'),
    'volume_sfx': ('Effekte', 'Regelt Effekte und Stadtgeräusche, zusätzlich zur Gesamtlautstärke.'),
    'aim_assist': ('Zielhilfe', 'Nur für das Gamepad. Aus heißt wirklich keine Zielhilfe.'),
    'rumble': ('Vibration', 'Vibration des Gamepads.'),
}

# Vorlagentexte, in denen eine Zahl fest im Satz steht
# Sätze, die durch einen anderen Anfang ersetzt werden: Der Anfang der Vorlage nennt eine persönliche Angabe.
SPRUCH_ERSATZ_NACH_ENDE = {
    'und du rennst mir trotzdem davon.': 'So viel Vorsprung, und du rennst mir trotzdem davon.',
}

SPRUCH_ERSATZ = {
    'ARTIGKEIT: 0%.': 'ARTIGKEIT: NULL.',
    'Nächster Track: Stille Nacht, 174 BPM.': 'Nächster Track: Stille Nacht, doppeltes Tempo.',
    'Neu-Nordheim, 24. Dezember 2099.': 'Neu-Nordheim, Heiligabend {run.storyYear}.',
}

TIPPS = [
    'Wände aus Beton lassen sich sprengen, rammen oder einreißen.',
    'Die Schadensart zählt: Schock bricht Roboter, Energie bricht Panzerung, Feuer verbrennt Fleisch.',
    'Gefrorene Gegner zersplittern im Nahkampf.',
    'Liegt jemand am Boden: hingehen und {key:interact} halten. Allein rettet dich ein Klon-Chip.',
    'Schlüsselkarten öffnen Türen und Safes. Wachen tragen welche.',
    'Der Weihnachtsbaum auf dem Platz hat jedes Mal etwas für euch.',
    'Cyberpsychos greifen ALLE an. Lasst sie für euch arbeiten.',
    'Explosive Fässer sind Freunde. Aus der Ferne.',
    'Lebkuchen heilt. Rentiere mögen ihn auch.',
    'Verriegelte Türen: {key:interact} halten knackt das Schloss in {doors.lockpickSeconds} s, aber man hört es. Schneller '
    'gehen Schlüsselkarte, Hack, Sprengstoff, Türöffner und Abrissbirne.',
    'Ausweichrolle und dann Nahkampf ergibt einen Sprunghieb mit mehr Schaden und Wucht.',
    'Ahnungslose Gegner nehmen {combat.unawareDamageFactor}-fachen Schaden. Leise lohnt sich.',
    'Wer im Sperrbereich laut schießt, ruft Verstärkung. Aufträge ohne Alarm geben mehr Credits.',
    'Große Zahl: Magazin, kleine Zahl: Reserve. Nachgeladen wird automatisch.',
    'Implantate sind selten: Cyberpsychos und Bosse tragen welche.',
    'Vorsicht: Kugeln und Explosionen treffen auch den Bruder, aber viel schwächer.',
    'Klon-Chips retten euch, wenn niemand mehr steht: {run.chipsCoop} zu zweit, {run.chipsSolo} allein.',
    'Heilung ist knapp: Ein Medkit ist eine Entscheidung.',
    'Bosse lassen sich nicht einfrieren und kaum betäuben. Erholt sich einer: jetzt ran.',
    'Cyberpsychos jagen Bewohner. Wer sie befreit, muss sie danach stoppen.',
    'Spezialangriffe der Cyberpsychos sind angesagt: Ein Treffer bricht die Ansage.',
    'Gepanzerte Cyberpsychos: Schock und Explosionen wirken besser als normale Kugeln.',
]

MELDUNGEN = {
    'krampus_rage': ['K.R.A.M.P.U.S. dreht auf!'],
    'nikolaus_guards': ['Erst die Schild-Wichtel, dann N.I.K.O.L.A.U.S.!'],
    'nikolaus_guards_down': ['Schild-Wichtel erledigt: N.I.K.O.L.A.U.S. ist wieder verwundbar!'],
    'boss_charge': ['KEIN DURCHKOMMEN!'],
    'chain_pulled': ['HERANGEZOGEN!'],
}

PROPS = {
    'crate': 'Kiste', 'barrel': 'Explosives Fass', 'fire_barrel': 'Feuertonne', 'streetlamp': 'Laterne',
    'neon_sign': 'Neonreklame', 'vending': 'Automat', 'atm': 'Geldautomat', 'terminal': 'Terminal',
    'mainframe': 'Mainframe', 'server': 'Server', 'safe': 'Safe', 'generator': 'Generator', 'turret': 'Geschütz',
    'camera': 'Kamera', 'table': 'Tisch', 'chair': 'Stuhl', 'bed': 'Bett', 'sofa': 'Sofa', 'shelf': 'Regal',
    'plant': 'Pflanze', 'bar_counter': 'Theke', 'lab_tank': 'Labortank', 'desk': 'Schreibtisch', 'locker': 'Spind',
    'car': 'Auto', 'dumpster': 'Müllcontainer', 'bench': 'Bank', 'hydrant': 'Hydrant', 'xmas_tree': 'Weihnachtsbaum',
    'snowman': 'Schneemann', 'gift': 'Geschenk', 'elevator': 'Aufzug', 'cell_door': 'Zellengitter',
    'pedestal': 'Ladentisch',
}
