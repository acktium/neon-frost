# Exportbericht Level

Stand: 2026-12-30. Vorlage: Python-Fassung "Polishing 15" (`<VORLAGE>`). Skript: `unity/export/export_level.py`. Format: `unity/docs/levelformat.md`. Ergebnis: 50 geprüfte Karten (10 Ebenen x 5 Varianten) in `unity/Content/levels`, zusammen 2,7 MB, dazu `unity/export/roh/welt/props.json` (34 Möbelarten), `tiles.json` (19 Kachelarten), `doors.json`.

Neu erzeugen (vom Projektordner aus; `PY` wie in AGENTS.md):
`PY -I unity/export/export_level.py <VORLAGE> unity/Content/levels --roh unity/export/roh/welt --protokoll <Wegwerfdatei>`
Zwei Läufe hintereinander ergaben bytegleiche Dateien.

## Karten
Feinde = Gang, Konzern, Polizei und Cyberpsychos, ohne Forscher, aber **mit** den beiden Gang-Ecken (anfangs friedlich). Figuren = alle, auch Zivilisten und Dienste.

| Ebene | Variante | Seed | Kacheln | Feinde / Figuren | Möbel | Türen | Aufträge | entfernte Möbel |
|---|---|---|---|---|---|---|---|---|
| 1 | 1 | 1 | 66 x 41 | 19 / 45 | 176 | 16 | rescue, kill | 3 |
| 1 | 2 | 2 | 66 x 41 | 18 / 40 | 175 | 14 | rescue, kill | 2 |
| 1 | 3 | 3 | 66 x 41 | 19 / 47 | 177 | 18 | kill, hack | 1 |
| 1 | 4 | 5 | 66 x 41 | 19 / 38 | 172 | 13 | rescue, kill | 0 |
| 1 | 5 | 6 | 66 x 41 | 19 / 46 | 172 | 14 | steal, hack | 4 |
| 2 | 1 | 1 | 64 x 43 | 20 / 47 | 221 | 25 | destroy, rescue | 1 |
| 2 | 2 | 2 | 64 x 43 | 20 / 46 | 249 | 26 | rescue, steal | 6 |
| 2 | 3 | 3 | 64 x 43 | 20 / 51 | 251 | 26 | rescue, kill | 2 |
| 2 | 4 | 4 | 64 x 43 | 22 / 51 | 237 | 25 | kill, destroy | 3 |
| 2 | 5 | 5 | 64 x 43 | 21 / 50 | 241 | 26 | rescue, kill | 5 |
| 3 | 1 | 1 | 66 x 47 | 22 / 47 | 263 | 25 | steal, kill, hack | 6 |
| 3 | 2 | 3 | 66 x 47 | 22 / 49 | 256 | 22 | rescue, steal, destroy | 3 |
| 3 | 3 | 4 | 66 x 47 | 22 / 50 | 250 | 24 | hack, destroy, steal | 5 |
| 3 | 4 | 5 | 66 x 47 | 21 / 51 | 263 | 24 | steal, rescue, hack | 3 |
| 3 | 5 | 8 | 66 x 47 | 21 / 44 | 261 | 23 | steal, rescue, hack | 9 |
| 4 | 1 | 1 | 77 x 43 | 23 / 51 | 274 | 33 | kill, rescue, steal | 4 |
| 4 | 2 | 2 | 77 x 43 | 23 / 53 | 268 | 34 | kill, rescue, destroy | 8 |
| 4 | 3 | 3 | 77 x 43 | 23 / 52 | 256 | 29 | kill, steal, destroy | 12 |
| 4 | 4 | 4 | 77 x 43 | 23 / 53 | 283 | 34 | steal, kill, rescue | 7 |
| 4 | 5 | 5 | 77 x 43 | 23 / 54 | 267 | 32 | steal, rescue, destroy | 5 |
| 5 | 1 | 1 | 74 x 48 | 25 / 52 | 207 | 17 | kill, destroy, steal | 3 |
| 5 | 2 | 2 | 74 x 48 | 22 / 45 | 199 | 19 | steal, destroy, hack | 2 |
| 5 | 3 | 3 | 74 x 48 | 22 / 51 | 205 | 19 | steal, hack, rescue | 2 |
| 5 | 4 | 4 | 74 x 48 | 25 / 47 | 201 | 18 | destroy, steal, kill | 3 |
| 5 | 5 | 7 | 74 x 48 | 25 / 54 | 208 | 20 | destroy, steal, kill | 3 |
| 6 | 1 | 1 | 79 x 52 | 9 / 23 | 191 | 12 | steal, boss | 0 |
| 6 | 2 | 2 | 79 x 52 | 8 / 23 | 191 | 12 | destroy, boss | 0 |
| 6 | 3 | 3 | 79 x 52 | 7 / 23 | 194 | 9 | rescue, boss | 7 |
| 6 | 4 | 4 | 79 x 52 | 8 / 23 | 186 | 11 | kill, boss | 1 |
| 6 | 5 | 5 | 79 x 52 | 11 / 24 | 185 | 10 | kill, boss | 2 |
| 7 | 1 | 1 | 78 x 50 | 26 / 50 | 259 | 21 | kill, hack, destroy | 5 |
| 7 | 2 | 2 | 78 x 50 | 25 / 55 | 246 | 22 | rescue, steal, hack | 5 |
| 7 | 3 | 3 | 78 x 50 | 24 / 49 | 242 | 18 | destroy, hack, rescue | 3 |
| 7 | 4 | 4 | 78 x 50 | 26 / 48 | 265 | 23 | hack, steal, kill | 4 |
| 7 | 5 | 5 | 78 x 50 | 26 / 49 | 255 | 21 | steal, kill, destroy | 3 |
| 8 | 1 | 1 | 78 x 49 | 27 / 57 | 297 | 25 | hack, destroy, steal | 6 |
| 8 | 2 | 2 | 78 x 49 | 27 / 58 | 292 | 23 | rescue, steal, hack | 9 |
| 8 | 3 | 3 | 78 x 49 | 27 / 49 | 287 | 25 | steal, hack, kill | 2 |
| 8 | 4 | 4 | 78 x 49 | 27 / 51 | 293 | 24 | steal, hack, destroy | 4 |
| 8 | 5 | 5 | 78 x 49 | 25 / 53 | 300 | 27 | steal, rescue, hack | 4 |
| 9 | 1 | 1 | 42 x 74 | 15 / 44 | 253 | 20 | destroy, hack, kill | 3 |
| 9 | 2 | 3 | 42 x 74 | 14 / 44 | 257 | 22 | destroy, hack, steal | 4 |
| 9 | 3 | 5 | 42 x 74 | 15 / 43 | 251 | 19 | destroy, kill, hack | 2 |
| 9 | 4 | 6 | 42 x 74 | 15 / 46 | 270 | 21 | hack, destroy, rescue | 10 |
| 9 | 5 | 7 | 42 x 74 | 15 / 37 | 255 | 20 | kill, destroy, hack | 1 |
| 10 | 1 | 1 | 83 x 54 | 14 / 28 | 244 | 17 | destroy, boss | 2 |
| 10 | 2 | 2 | 83 x 54 | 13 / 28 | 257 | 18 | steal, boss | 2 |
| 10 | 3 | 3 | 83 x 54 | 15 / 28 | 256 | 18 | kill, boss | 4 |
| 10 | 4 | 4 | 83 x 54 | 13 / 31 | 243 | 17 | hack, boss | 3 |
| 10 | 5 | 5 | 83 x 54 | 16 / 31 | 244 | 17 | kill, boss | 3 |

## Verworfene Seeds
Acht Karten, alle aus demselben Grund: Keine Schlüsselkarte ist erreichbar, ohne vorher eine verriegelte Tür zu öffnen. Der Generator prüft das nur kachelweise. Betroffen: Ebene 1 Seed 4; Ebene 3 Seeds 2, 6, 7; Ebene 5 Seeds 5, 6; Ebene 9 Seeds 2, 4. Genommen wurde der jeweils nächste Seed.

## Reparaturen
- 191 Möbel in 47 Karten entfernt (nicht versetzt), höchstens 12 je Karte: 68 Stühle, 63 Pflanzen, 24 Schreibtische, 22 Tische, 5 Neonschilder, 3 Kisten, 2 Serverschränke, 2 Spinde, 1 Regal, 1 Sofa. Jede Karte nennt sie einzeln unter `repairs`, samt dem, was versperrt war.
- Entfernte Möbel nach dem, was sie versperrten: Terminal 47, Automat 28, Tresor 10, Geisel 5, Mainframe 2, Raum 81 (weniger als 70 % der freien Fläche begehbar), übrige 18: Kartenträger, Händler, Funde. Die Bosse waren nie versperrt.
- **Geiseln:** Die Zellenbarriere (`cell_door`) verschließt den Durchgang hinter der Zellentür vollständig (es fehlt weniger als 1 px). In der Vorlage muss man sie zerschießen. Im Levelformat gehört sie als `barrierProp` zur Tür und geht mit ihr auf; so gerechnet waren 5 von 21 Geiseln zusätzlich durch Möbel versperrt und sind repariert.
- 43 Figuren standen in Möbeln oder in Nischen und wurden im selben Raum auf den nächsten freien Platz versetzt (höchstens 119 px). Gestrichen wurde keine.

## Was geprüft ist
1. Im Skript, je Karte vor dem Schreiben: Punkte unter `check` (Beschreibung in `levelformat.md`). Dazu an 600 Punkten je Karte Vergleich der eigenen Freiraumkarte mit der echten Kollision der Vorlage (`World.box_free`): keine Abweichung.
2. Mit einem zweiten, getrennt geschriebenen Wegwerf-Skript, das nur die fertigen JSON-Dateien liest: Raster 3 px, Radius 10,4 px, Kollision der Vorlage. Alle Ziele, Dienste, Warenplätze und Funde erreichbar, Figuren und Wachrouten frei, Schlüsselkarte vor den verriegelten Türen, Kennungen eindeutig, Türzahl gleich der Karte; Wege zum Aufzug und zu jedem Auftragsziel mit `World.move` abgelaufen. Ergebnis: 50 von 50 ohne Befund. In einem früheren Stand fand es 7 Karten mit Fehlern (Haarspalte als Weg, Feuerfass auf einer Wachroute, falsche Türausrichtung). Deshalb gilt jetzt 12 px als Prüfradius.
3. Drei Karten als Übersichtsbild erzeugt, zwei davon angesehen (Ebenen 4 und 9).

**Nicht geprüft:** gespielt hat die Karten niemand, weder im Remake noch exakt so in der Vorlage. Es gibt noch keinen C#-Lader und keinen `LevelChecker`, der sie gelesen hat. Balance ist unbewertet.

## Laufzeit
0,5 bis 3,7 s je Karte, 75 bis 120 s für alle 50. Die teure Wegsuche der Vorlage wird nicht benutzt; der Generator selbst braucht rund 0,1 s, der Rest ist Prüfung.

## Abweichungen von der Vorlage
- Bar, Club, Doc, Waffenhändler, Panzerschmiedin, Fixerin, Söldnerin, Gang-Ecken, Implantate, Platten, Cyberpsychos und die freie Waffe der Ebenen 1 bis 3 würfelt die Vorlage erst beim Laden der Ebene. Hier sind sie nach denselben Regeln, aber mit festem Zufall und nur an erreichbaren Plätzen in die Karte geschrieben.
- Ein Cyberpsycho trägt genau zwei Implantate (in der Vorlage konnte ein drittes übrig bleiben). Tötungsziele, Kartenträger und Gang-Mitglieder werden nie zum Cyberpsycho.
- Die Zusatzchance auf Implantate durch eigene Cyber-Mods fehlt, weil sie vom Lauf abhängt.
- Auftragstexte ohne den Anhang "Wege: ..." (enthält feste Zahlen, W-19).

## Bekannte Lücken
- Das Straßennetz ist je Ebene fest; die Varianten unterscheiden sich in Häusern, Räumen, Möbeln, Aufträgen, Figuren und Beute.
- Nicht enthalten: Glücksautomat, Spendenbox, leuchtende Bodenbänder, Jahreszeit, Gang-Fahnen und Graffiti, Hinweistexte.
- Bossebenen 6 und 10 haben Barräume, aber wie in der Vorlage keine Dienste außer dem Laden.
- Der Umkreis um den Start ist frei von Straßenfeinden, Gang-Ecken dürfen aber hineinragen (Mitte mindestens 620 px entfernt).
- Mit den Gang-Ecken liegt die Zahl der Bewaffneten über dem Feindbudget des Generators (8 + 0,8 je Ebene). Ob das ruhig genug ist (W-10), muss das Spielen zeigen.
- Zahlen, die in der Vorlage als nackte Ziffern im Code stehen (Explosion von Fass, Auto und Generator, Haltezeiten 5 / 2,5 / 3 s, Kistenbeute), sind im Skript von Hand übertragen.
- Bildkennungen in `props.json` (`props/<art>`) sind ein Vorschlag und nicht mit dem Bildexport abgeglichen.
