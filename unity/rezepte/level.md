# Eine Karte ändern oder anlegen

## Wann
Auf einer Karte soll etwas anders stehen, oder eine Ebene soll eine weitere Variante bekommen. Ganz eigener Grundriss: Rezept `karte-neu`.

## Dateien
- `Content/levels/e<nn>_v<nn>.json`: die Karte (`e03_v02` ist Ebene 3, Variante 2)
- `Content/floors/<nn>.json`: welche Karten die Ebene benutzt
- `docs/levelformat.md`: was jedes Feld bedeutet

## Schritte
1. Lies in `docs/levelformat.md` die Abschnitte "Grundregeln" und "Kachelkarte".
2. Neue Variante: `dotnet run --project dotnet/Tools -- new level e03_v06 e03_v02` kopiert `e03_v02` und trägt die Kopie in `Content/floors/03.json` ein.
3. Figur oder Möbel versetzen: Suche die Kennung unter `spawns` oder `props` und ändere `xPx`, `yPx`. Eine Kachel ist 48 Pixel groß; die Mitte von Kachel (x, y) liegt bei `48x + 24`, `48y + 24`. Gezählt wird ab 0.
4. Neues Möbel: Kopiere einen Eintrag unter `props` und gib ihm eine freie Kennung (`p...`) und den Ort einer freien Bodenkachel.
5. Wand ändern: Ersetze unter `tiles` genau ein Zeichen. Jede Zeile behält ihre Länge. Zeichen für Türen (`D`, `L`) nicht anfassen: Sie stehen auch unter `doors`.
6. Prüfe nach jeder Änderung sofort: `dotnet run --project dotnet/Tools -- levels e03_v06`. Er meldet, was nicht erreichbar ist, feststeckt oder fehlt. Danach `bot --karte e03_v06`: Zwei Bots spielen sie durch.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen. Steht darin `NICHT geprüft` und dahinter `Karten`, hat niemand die Erreichbarkeit geprüft. Sag das im Bericht.

## Ansehen
`dotnet run --project dotnet/Tools -- explain level e03_v06` zeigt die Listen, und unter "Benutzt" die Ebene. Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- Unterschiedlich lange Zeilen in `tiles`: Beim Ersetzen kam ein Zeichen dazu oder ging verloren.
- Figur in Wand oder Möbel: Der Ort muss auf einer Bodenkachel ohne Möbel liegen.
- Zielfigur gelöscht: Aufträge nennen ihre Ziele mit Kennung. Versetzen ist sicher, löschen nicht.
- Die neue Karte kommt nie vor: Der Eintrag in `floors` fehlt.
- `seed`, `check` und `repairs` beschreiben nur die Herkunft und dürfen fehlen. `checked` auf `false` sperrt eine unfertige Karte.
