# Levelformat

Stand: 2026-12-30. Gilt für `unity/Content/levels/e<nn>_v<nn>.json` (`e03_v02` = Ebene 3, Variante 2). Erzeugt von `unity/export/export_level.py`; Herkunft, Reparaturen und Lücken: `docs/vorlage/exportbericht_level.md`. Die Dateien sind fertige Daten: keine Formeln, kein Verweis auf Python. Man darf sie von Hand ändern, muss sie dann aber neu prüfen (Abschnitt "Prüfung").

## Grundregeln
- **Pixel und Kacheln:** Felder mit `Px` sind Weltpixel, Felder mit `Tile` sind Kachelnummern. Eine Kachel ist 48 px. Kachel (x, y) reicht von (48x, 48y) bis (48x+48, 48y+48). x wächst nach rechts, y nach unten.
- **Rechtecke** als Kacheln: `[x, y, Breite, Höhe]`.
- **Winkel** in Grad: 0 = rechts, 90 = unten, 180 = links, 270 = oben.
- **Kennungen** gelten nur innerhalb einer Datei: `p…` Möbel, `n…` Figuren, `d…` Türen, Zahlen für Räume.
- **Optionale Felder** fehlen, wenn sie nicht zutreffen (unten mit "?" markiert). Leere Listen bleiben stehen.
- Möbelmaße, Leben und Interaktionen stehen nicht im Level, sondern je Art in `props` (Rohdaten: `unity/export/roh/welt/props.json`), Kacheleigenschaften in `tiles.json`, Türwerte in `doors.json`.

## Kopf
| Feld | Bedeutung |
|---|---|
| `formatVersion` | Fassung dieses Formats, zurzeit 1 |
| `floor` | Ebene 1 bis 10 |
| `stage`? | Kennung der Turm-Etage auf Ebene 10: `lobby`, `security`, `panorama`, `core`; fehlt bei ganzen Ebenen und an der Spitze |
| `name` | Anzeigename, z. B. "Neon-Basar - Die Arkaden" |
| `district`, `theme` | Viertel 1 bis 5 und seine Kennung: `undercity`, `neon_bazaar`, `frost_harbor`, `corporate`, `north_tower` |
| `seed`? | Seed des Python-Generators (nur Herkunft, in C# nicht nachrechenbar) |
| `checked`? | fehlt oder `true`; `false` sperrt eine unfertige Karte |
| `check`? | was der Generator geprüft hat, siehe "Prüfung" |
| `repairs`? | entfernte Möbel: `removed` (Art), `tileX`, `tileY`, `blocked` (was dadurch versperrt war) |
| `movedSpawns`?, `droppedSpawns`? | Zahl der Figuren, die aus Möbeln oder unerreichbaren Nischen versetzt bzw. gestrichen wurden |
| `widthTiles`, `heightTiles`, `tileSizePx` | Maße |
| `surroundings` | was jenseits der Karte zu sehen ist: `roof`, `water`, `sky` |
| `weather` | `outdoor`: false = die ganze Ebene ist überdacht, kein Wetter. `roofedTileRects`: überdachte Bereiche einer sonst offenen Ebene (nur Ebene 9). Häuser zählen hier nicht; ob eine Kachel im Freien liegt, sagt `outdoor` in `tiles.json` |
| `startPoints` | je Bruder `player` (`big` = Kai, `small` = Milo), `xPx`, `yPx`. Das ist die Ankunft; die Vorlage hat keinen Ankunftsaufzug |
| `elevator` | Abfahrt: Mitte `xPx`, `yPx`, `tileRect` und Möbelkennung `prop` |
| `landmarks` | drei Punkte `[x, y]`: `mainPx` Wahrzeichen, `quietPx` Ruheort, `discoveryPx` Entdeckungsort |

## Kachelkarte
`tiles` ist eine Zeile Text je Kachelreihe, `legend` nennt zu jedem vorkommenden Zeichen die Kachelart.

| Zeichen | Art | Zeichen | Art |
|---|---|---|---|
| `_` | `void` außerhalb | `v` | `floor_vault` Tresorraum |
| `=` | `street` Straße | `f` | `floor_factory` Fabrik, Versteck, Arena |
| `.` | `sidewalk` Gehweg, Hof | `r` | `rubble` Schutt (entsteht erst im Spiel) |
| `*` | `snow` Schnee | `#` | `wall` Wand, zerstörbar |
| `i` | `ice` Eis, rutschig | `X` | `wall_steel` Stahlwand, unzerstörbar |
| `h` | `floor_home` Wohnung | `W` | `window` Fenster, zerbrechlich, durchsichtig |
| `b` | `floor_bar` Bar | `D` | `door` Tür |
| `s` | `floor_shop` Laden | `L` | `door_locked` verriegelte Tür |
| `o` | `floor_office` Büro | `O` | `door_open` offene Tür (nur im Spiel) |
| `l` | `floor_lab` Labor | | |

## Listen
**`objectives`** Aufträge: `type` (`steal`, `kill`, `destroy`, `rescue`, `hack`, `boss`), `tag` (Marke `m0` …), `room`, `target` (Name der Zielperson, nur bei `kill`; Titel und Beschreibung stehen in `Content/objectives`), `props` und `spawns` (Kennungen der Ziele). `steal`: Tresor; `destroy`: alle genannten Generatoren; `hack`: Mainframe; `kill`, `boss`, `rescue`: Figur.

**`rooms`** `id`, `kind` (`home`, `bar`, `shop`, `office`, `lab`, `vault`, `factory`, `hideout`, `police`, `secret`, `arena`), `tileRect` (Innenraum ohne Wände), `owner` (`civil`, `gang`, `corp`, `law`), `restricted` (Betreten macht verdächtig), `use`? (`shop`, `bar`, `club`, `clinic`, `weaponShop`).

**`buildings`** `kind`, `owner`, `restricted`, `rooms`, `outerTileRects` (Außenmaße der Räume mit Wänden; zusammen die Hausform, z. B. für Dächer).

**`cutCorners`** abgeschrägte Hausecken: `tileX`, `tileY` der offenen Eckkachel, `towards` `[dx, dy]` Richtung ins Haus. Nur Optik; die Kachel ist in `tiles` bereits offen.

**`zones`** Gebiete, entweder Kreis (`xPx`, `yPx` Mitte, `radiusPx`) oder Rechteck (`xPx`, `yPx` linke obere Ecke, `widthPx`, `heightPx`), dazu `room`? :
- `start`: Umkreis des Starts ohne Straßenfeinde (Gang-Ecken dürfen hineinragen, sie sind anfangs friedlich)
- `safe`: Laden, Bar, Club, Klinik, Waffenladen
- `gangTerritory`: Revier mit `group`, `name`, `color`; Mitglieder sind die `spawns` mit derselben `group`; wie weit sie warnen, steht in `tuning/gangs.json` (`territoryRadiusPx`)
- `danceFloor`, `arena`, `secret` (Geheimraum ohne Tür), `lobby` (überdachter Teil von Ebene 9)
- `balcony` (nur Turm-Etagen, immer ein Rechteck): der Balkon. Nördlich seiner Oberkante liegen einige leere Kachelreihen für die Aussicht; er reicht bis an die Fensterwand, und `roofedTileRects` überdacht alles südlich davon. An den Ecken darf das Rechteck Leere enthalten (Panorama-Ring)

**`doors`** `id`, `tileX`, `tileY`, `wall` (`horizontal`: die Wand läuft waagerecht, man geht senkrecht hindurch; `vertical`: umgekehrt), `locked`, `rooms` (angrenzende Räume, 0 bis 2), `outsideTile`? (Kachel davor, nur Außentüren), `front`? (Vorder- oder Hintereingang), `leadsTo`? (nur verriegelt: `vault`, `cell`, `restricted`), `barrierProp`? (Energiebarriere der Zelle; **sie geht mit der Tür auf**, sonst wäre die Geisel nur durch Zerstören erreichbar). Alle verriegelten Türen öffnen sich mit den Mitteln aus `doors.json` (Schlüsselkarte, Hack, Dietrich, Gewalt, Werkzeug).

**`stations`** Orte zum Ansprechen oder Benutzen: `kind`, `xPx`, `yPx`, `room`?, entweder `spawn` (Person: `shop`, `bar`, `fixer`, `mercenary`, `doc`, `weaponDealer`, `armorer`) oder `prop` (Gerät: `vending`, `atm`, `terminal`). `offerSlotsPx`?: Plätze für ausliegende Ware (Doc 2 Implantate, Waffenhändler 3 Waffen). Welche Ware dort liegt, entscheidet das Spiel. Die Ware des Ladens steht mit Preis in `pickups`.

**`security`** `kind` (`camera`, `turret`), `prop`, `xPx`, `yPx`, `facingDeg` (Anfangsblick). Andere Fallen kennt die Vorlage nicht; explosive Fässer sind Möbel der Art `barrel`.

**`spawns`** alle Figuren, Zivilisten eingeschlossen:
| Feld | Bedeutung |
|---|---|
| `id`, `kind`, `xPx`, `yPx` | Art wie in `enemies` (Schläger `thug`, Schütze `gunner` …) und Ort |
| `faction` | `gang`, `corp`, `law`, `civil`, `psycho` |
| `behavior` | `idle` steht, `wander` schlendert, `guard` hält den Posten, `patrol` läuft `patrolPx` ab |
| `patrolPx`? | Wachroute als Punkte `[x, y]`, mindestens 2, danach von vorn |
| `room`? | Raum; fehlt im Freien |
| `role`? | `target` Tötungsziel (Vorlage: Leben × 2,2), `boss`, `hostage`, `keyholder` trägt die Schlüsselkarte, `psycho`, `gangLeader`, `guest`, `informant` |
| `group`? | Gang-Ecke, zu der die Figur gehört (`gang1`, `gang2`) |
| `tag`? | Marke des Auftrags; `m0_key` = Kartenträger zu Auftrag `m0`; `rudi` = Rentier |
| `affixes`? | Implantate: `panzer`, `schild`, `tarn`, `sprung`, `feuer`, `frost`, `vampir` |
| `armorPlates`? | `true`: trägt Platten (Vorlage: Körper zählt als Panzer, Leben × 1,2) |
| `psychoAbility`? | `schockwelle`, `mantis`, `hackkonter`, `sandevistan` |
| `drops`? | fällt sicher: `keycard` oder `credits` |
| `facingDeg`? | Anfangsblick; fehlt = 90 (nach unten) |

**`pickups`** `item`, `xPx`, `yPx`, `priceCredits`? (Ware im Laden; fehlt = frei), `amount`? (nur bei `credits`).

**`props`** `id`, `kind`, `xPx`, `yPx` (Mittelpunkt der Kachel bzw. Kachelgruppe; der Körper sitzt um seinen Versatz darunter), `rotationDeg` (zurzeit immer 0, die Vorlage dreht nichts), `variant` (Bildvariante ab 0), `room`?, `tag`? (nur Auftragsziele und Zellenbarriere).

**`lights`** ruhende Lichter: `prop` (Quelle; ist sie zerstört, geht das Licht aus), `xPx`, `yPx`, `radiusPx`, `color`, `intensity`. Der Aufzug hat 0 und bekommt beim Öffnen den Wert `intensityWhenOpen` aus `props.json`.

## Prüfung
**Karte von Hand gebaut:** Die sechs Felder `seed`, `checked`, `check`, `repairs`, `movedSpawns` und `droppedSpawns` weglassen; sie sind nur Herkunft und wirken nicht im Spiel. Gemessen und geprüft wird bei jedem Lauf neu: `dotnet run --project dotnet/Tools -- levels e03_v06` druckt Räume, Stationen, Figuren, Waren, begehbare Kacheln und den Abstand zum Aufzug und nennt jeden Mangel mit Abhilfe.

**Pflichtinhalte jeder Karte:** genau 1 Laden mit mindestens 3 Waren (`priceCredits`), genau 1 `xmas_tree`, 2 bis 4 `snowman`, mindestens 3 `gift`, 2 Wohnungen (`home`), 1 Bar, 1 Geheimraum, 500 begehbare Kacheln und 16 Kacheln Luftlinie vom Start zum Aufzug; auf Bossebenen eine `arena` von mindestens 19 x 12 Kacheln. Die Grenzen stehen in `Core/World/LevelContentCheck.cs`.

**Turm-Etagen** (Karten mit `stage`, Dateiname `e10_<etage>_v01.json`) haben eigene Pflichtinhalte: genau 1 Auftrag, 1 Laden oder Automat (höchstens 1 Laden, dann mindestens 3 Waren), 2 Verstecke, 4 schaltbare Lampen, 1 Geheimraum, genau 1 `balcony`, kein Boss; 500 begehbare Kacheln und 16 Kacheln zum Aufzug gelten auch hier. Baum, Schneemänner, Geschenke, Wohnungen, Bar und Arena sind keine Pflicht. Die Grenzen stehen in `Core/World/StageContentCheck.cs`. Dass kein einzelnes Nadelöhr ein Ziel abschneidet, prüft `TowerStageTests`. Gezeichnet sind die Grundrisse in `export/turm`.

**Der Generator der Vorlage** prüfte so (und so prüft auch `LevelChecker`):
Vor dem Schreiben prüft das Skript mit einer Flutfüllung (Raster `gridPx` = 4) ab dem Start. Ein Kreis mit `checkRadiusPx` = 12 px muss durchpassen; die Brüder haben 10,4 px, der Rest ist Reserve gegen Haarspalte. Es gelten die echten Möbelkörper, kein Möbel gilt als zerstört. Türen und Zellenbarrieren gelten als offen, Fenster als zu.

Felder in `check`: `startPoints` (freie Startpunkte), `elevator`, `objectiveTargets`, `stations`, `rooms` (alle außer Geheimraum; davon `roomShareReachable` = 70 % der freien Fläche begehbar), `pickups` (außer Geheimraum), `spawns` (stehen frei, sind erreichbar, Wachrouten frei), `keycardWithoutLockedDoor` (mindestens eine Schlüsselkarte liegt oder läuft vor allen verriegelten Türen), `reachPx` = 40 (so nah kommt man an jedes Ziel heran, ohne Wand dazwischen; bei Funden 24). Mit Zahlen ist die geprüfte Anzahl gemeint. Schwebende Drohnen müssen nur frei von Wänden sein.

## Beispiel (stark gekürzt)
```json
{
  "formatVersion": 1, "floor": 4, "name": "Neon-Basar - Die Arkaden", "district": 2, "theme": "neon_bazaar", "seed": 1, "checked": true,
  "startPoints": [
    {"player": "big", "xPx": 824, "yPx": 1656},
    {"player": "small", "xPx": 856, "yPx": 1656}
  ],
  "elevator": {"xPx": 3600, "yPx": 96, "tileRect": [74, 1, 2, 2], "prop": "p5"},
  "legend": {"_": "void", ".": "sidewalk", "#": "wall", "W": "window", "D": "door", "L": "door_locked", "f": "floor_factory"},
  "tiles": [
    "_...#W#.*......_",
    "_..#fff#.......D"
  ],
  "objectives": [
    {"type": "steal", "tag": "m2", "room": 12, "props": ["p140"], "spawns": []}
  ],
  "doors": [
    {"id": "d1", "tileX": 51, "tileY": 3, "wall": "horizontal", "locked": true, "rooms": [2], "outsideTile": [51, 2], "front": true, "leadsTo": "restricted"}
  ],
  "spawns": [
    {"id": "n1", "kind": "drone", "xPx": 2232, "yPx": 120, "faction": "corp", "behavior": "patrol", "patrolPx": [[2232, 120], [2808, 120]]}
  ],
  "props": [
    {"id": "p1", "kind": "streetlamp", "xPx": 408, "yPx": 72, "rotationDeg": 0, "variant": 0}
  ]
}
```

## Rohdaten `unity/export/roh/welt`
- **`props.json`** je Möbelart: `body` (Kollisionsrechteck relativ zum Ort: `xPx`, `yPx` linke obere Ecke, `widthPx`, `heightPx`; `null` = begehbar), `blocksMovement`, `blocksBullets`, `blocksSight` (immer `false`: Möbel verdecken nie die Sichtlinie, Deckung regelt `cover`), `cover` (`high` verdeckt stehend, `low` nur geduckt, `none`), `destructible`, `hp`, `explosion` (`radiusPx`, `damage`), `interaction` (`type` und Werte), `lootOnDestroy`, `light` (relativ zum Ort; `streetlamp` nimmt im Level Farbe und Radius des Viertels), `sprite` (Vorschlag der Bildkennung), `spriteVariants`, `spriteWidthPx`, `spriteHeightPx`, `tileFootprint` (belegte Kacheln), `camera`, `turret` (nur bei diesen Arten).
- **`tiles.json`** je Kachelart: `char`, `templateId` (Nummer der Vorlage), `solid`, `walkable`, `blocksSight`, `outdoor`, `tall`, `destructible`, `hp`, `becomes` (nach Zerstörung), `slippery`, `minimapColor`.
- **`doors.json`** Werte für `door`, `door_locked` und `cell_barrier`: Leben, Öffnungsabstand, Haltezeiten, Lärmradien, `opensFor`, `unlockMethods`, `minHitDamageWithoutTool` (schwächere Treffer prallen ab).

**Etagen eintragen (End Tower, Ebene 10):** Hat eine Ebene in `Content/floors` das Feld `stages`, ersetzt es `levels`: je Etage `id`, `name`, `levels`, von unten nach oben. Das Feld `stage` einer Karte nennt die `id` ihrer Etage; die Karten der letzten Etage sind ganze Ebenen ohne `stage`, mit dem Boss als einzigem Auftrag. `new level e10_lobby_v02 e10_lobby_v01` legt eine weitere Karte an und trägt sie bei ihrer Etage ein.
