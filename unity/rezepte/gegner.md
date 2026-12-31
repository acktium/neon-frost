# Einen Gegner anlegen

## Wann
Es soll eine neue Gegnerart geben, die sich wie ein Schläger oder ein Schütze verhält.

## Dateien
- `Content/enemies/<kennung>.json` (neu)
- `Content/floors/<nn>.json`: auf welchen Ebenen es ihn gibt
- `Content/levels/e<nn>_v<nn>.json`: wo er steht

## Schritte
1. Wähle eine englische Kennung, klein, mit Unterstrich (`frost_guard`); der deutsche Name steht nur in `name`. Lege ihn an: `dotnet run --project dotnet/Tools -- new enemy ice_brute` (Nahkampf) oder `new enemy ice_sniper shooter` (Schütze).
2. Ändere in der neuen Datei `name`, `health`, `body` und `speedPxPerSecond`.
3. Unter `attack`: `weapon` bestimmt den Grundschaden, `damageFactor` multipliziert ihn. Zustände, die eine Waffe auslöst (brennen, einfrieren, betäuben), treffen nur Gegner, nie die Brüder.
4. Lass Ansage (`windupSeconds`) und Pausen lieber lang. Schwerer wird es über Leben, Panzerung und Stellung (W-10).
5. Prüfe die Rechnung: `dotnet run --project dotnet/Tools -- explain enemy ice_brute`. Sie zeigt Treffer bis zum Umfallen und die ruhigen Grenzen.
6. Trage ihn in `Content/floors/03.json` unter `enemyMix` ein: `"ice_brute": 10`. Die Zahl ist das Gewicht neben den anderen.
7. Setze ihn in die Karten: Suche in `Content/levels/e03_v01.json` unter `spawns` eine Figur mit `"kind": "thug"` ohne `role` und ändere nur `kind`. Sie wird ersetzt, die Karte bekommt keinen Gegner mehr.
8. In wie viele Karten? Was der Auftrag sagt. Sagt er nur "auf Ebene 3", dann in jede, die `floors/03.json` unter `levels` nennt. Je Lauf wird eine davon gewählt: Steht er nur in einer von fünf, trifft man ihn etwa jedes fünfte Mal. Sag das im Bericht.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
`explain` nennt unter "Benutzt" die Ebene und die Karten. Fehlt eine Karte, steht er dort nicht. Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- Er taucht nie auf: `enemyMix` allein stellt ihn nicht in die Karte (Schritt 7).
- Meldung zu `windupSeconds` oder Pausen: `Content/tuning/calm.json` verlangt Mindestzeiten. Erhöhe die Zeit, nicht die Grenze.
- Schütze ohne `shot` oder Nahkämpfer mit Schusswaffe: Nimm die passende Vorlage (`shooter` oder `brawler`).
- Eine Figur mit `role` (Zielperson, Kartenträger) umgestellt: Der Auftrag kann sich ändern. Nimm eine ohne `role`.
- Neues Aussehen: eigene Figuren brauchen viele Bilder, erst fragen (Rezept `bild`). Bis dahin nimm unter `characters` eine vorhandene und hebe sie mit `scale` ab (1.2 ist deutlich größer).
