# Eine Waffe anlegen

## Wann
Es soll eine neue Schuss- oder Nahkampfwaffe geben, die mit vorhandenem Verhalten auskommt.

## Dateien
- `Content/weapons/<kennung>.json` (neu)
- Zum Ausprobieren: `Content/classes/<klasse>.json`

## Schritte
1. Lege sie an: `dotnet run --project dotnet/Tools -- new weapon ice_rifle`. Für den Nahkampf: `new weapon ice_club melee`.
2. Öffne die neue Datei. Ändere `name` und `description`; Zahlen darin nur als Platzhalter wie `{damage}`.
3. Setze `damageType`. Davon hängt ab, gegen wen sie stark ist; die Tabelle zeigt `dotnet run --project dotnet/Tools -- explain tuning combat` unter `damageByBody`.
4. Setze `tier`: 1 bis 3 fällt als Beute, je höher desto später. 0 fällt nie.
5. Setze Schaden, Tempo, Magazin und Nachladen. Jedes Feld steht in `docs/felder.md`, Abschnitt `weapons`.
6. Vergleiche: `dotnet run --project dotnet/Tools -- explain weapon ice_rifle`. Die letzte Zeile der Rechnung zeigt alle Waffen derselben Stufe. Bleib in deren Bereich.
7. Gib ihr eine Schwäche, die man merkt: kurze Reichweite, langes Nachladen, kleines Magazin (W-11).
8. Preis: Der Waffenhändler verkauft zufällig gewählte Waffen der Stufe 2, später auch 3, von selbst; Preis in `Content/tuning/economy.json` (`tierTwoGunPrice`, `tierThreeGunPrice`). `shopPriceCredits` gilt nur für Ware, die in einer Karte unter `pickups` mit `priceCredits` ausliegt. Soll sie sicher zu kaufen sein, lege sie dort neben die andere Ware, im selben Raum. Schreib in den Bericht, welcher Weg gilt.
9. Zusatzwirkung am Ziel: `"onHit": [{ "type": "stun", ... }]`. Alle Arten stehen in `docs/felder.md` unter "Trefferwirkung". Passt keine: Rezept `baustein`.
10. Zum Ausprobieren trage die Kennung vorübergehend in `Content/classes/medic.json` unter `guns` ein (Nahkampf: `melee`). Nicht in `runner.json`: Darauf bauen die Regeltests auf.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
`explain` zeigt die Werte. Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- `ACHTUNG: Der Baustein ... ist noch nicht programmiert`: Die Waffe lädt, aber diese Wirkung fehlt. Nimm eine andere oder Rezept `baustein`.
- Verhalten passt nicht zu `kind`: `melee_arc` und `melee_saw` nur bei `melee`, alles andere bei `gun`.
- Kennung deutsch: Kennungen sind englisch und klein (`ice_needle`), der Name im Spiel ist deutsch.
- Eigenes Bild oder eigener Klang: Rezepte `bild` und `klang`. Bis dahin bleibt das der Vorlage.
- Die Klasse nach dem Ausprobieren nicht zurückgestellt.
