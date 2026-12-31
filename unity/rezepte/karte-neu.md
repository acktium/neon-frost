# Eine eigene Karte von Hand bauen

## Wann
Eine Ebene soll eine Karte mit eigenem Grundriss bekommen. Soll nur etwas anders stehen, nimm das Rezept `level`: Eine kopierte Karte ist schneller fertig und voller Leben.

## Dateien
- `Content/levels/e<nn>_v<nn>.json` (neu), Vorlage `Content/_vorlagen/levels.json`
- `Content/floors/<nn>.json`: nennt die Karte; der Befehl in Schritt 1 trägt sie ein
- `docs/levelformat.md`: was jedes Feld bedeutet

## Schritte
1. `dotnet run --project dotnet/Tools -- new level e02_v06` (Ebene 2, nächste freie Nummer). Er kopiert die kleine Vorlage, setzt Ebene, Viertel und Aussehen und trägt die Karte bei der Ebene ein. Ändere `name` ("Viertel - Ort"). Lieber mit einer vollen Karte beginnen: dieselbe Zeile mit `e02_v01` am Ende.
2. Prüfe sofort und nach jedem weiteren Schritt: `dotnet run --project dotnet/Tools -- levels e02_v06`. Am Anfang fehlen Laden, Bar, Baum und mehr; jede Meldung nennt, was zu tun ist.
3. Zeichne `tiles`. Jede Zeile hat genau `widthTiles` Zeichen, es gibt genau `heightTiles` Zeilen. Zähle mit einem kleinen Skript nach, nicht mit dem Auge. Jedes benutzte Zeichen steht in `legend`. Schnee (`*`) als zusammenhängende Fläche, nicht als einzelne Kachel: Sonst sieht man helle Quadrate.
4. Räume, Häuser, Türen: Jede Türkachel (`D`, `L`) hat einen Eintrag unter `doors`. Die Mitte von Kachel (x, y) liegt bei `48x + 24`, `48y + 24`, gezählt ab 0.
5. Verriegelte Türen brauchen eine Schlüsselkarte davor: eine Figur mit `"drops": "keycard"` oder ein Fund `keycard`. Eine Karte öffnet eine Tür.
6. Auftrag: Übernimm ihn samt Ziel aus einer Karte derselben Ebene. Eine Geisel (`rescue`) besteht aus fünf Teilen; suche in `e02_v01.json` nach `"m1"` und `"cell"`: der Eintrag unter `objectives`, die Figur `hostage`, die Tür `L` mit `leadsTo` und `barrierProp`, das Möbel `cell_door` auf der Kachel gleich hinter der Tür, der Kartenträger.
7. Mach sie spielbar, nicht nur gültig. Richtwerte aus den fertigen Karten der Ebenen 1 bis 3 (66 x 41 bis 66 x 47 Kacheln): 18 bis 24 Gegner, 10 bis 16 Funde, 55 bis 90 Lichter, 170 bis 260 Möbel. Kleinere Karte: entsprechend weniger. Null Lichter oder null Funde meldet die Prüfung als Warnung.
8. Kein Gegner näher als 500 Pixel (gut 10 Kacheln) am Start; unter 360 ist es ein Fehler. Zivilisten dürfen dort stehen. Gegner bewachen etwas: das Ziel, die Tür, die Karte.
9. Lass sie durchspielen: `dotnet run --project dotnet/Tools -- bot --karte e02_v06`. "festgesteckt" ist ein Mangel der Karte, "tot" nicht.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
`dotnet run --project dotnet/Tools -- preview --ebene 2 --karte e02_v06 --schritte 60 --out <datei>.png` zeichnet den Start als Bild; `<datei>` liegt außerhalb des Projekts. Sieh es dir an: Ist es zu dunkel, zu leer, steht ein Gegner neben den Brüdern? Im Spiel sehen kann es nur ein Mensch. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- Alles auf einmal schreiben: Ein Dutzend Meldungen zugleich. Besser Schritt für Schritt mit `levels`.
- "Keine Fehler" für "gut" halten: `levels` prüft Wege und Pflichtinhalte. Eine öde Karte besteht auch.
- `seed`, `check`, `repairs`, `movedSpawns`, `droppedSpawns` nachtragen: unnötig. Sie beschreiben nur die Herkunft der mitgelieferten Karten und dürfen fehlen.
- Die Karte kommt selten vor: Je Lauf wird eine der Karten unter `levels` gewählt. Sag das im Bericht.
- `PRUEFEN.bat` läuft, während du schreibst: Das Ergebnis gilt dann für keinen der beiden Stände.
