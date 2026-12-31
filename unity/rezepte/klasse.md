# Eine Klasse anlegen

## Wann
Kai und Milo sollen eine weitere Klasse wählen können, mit vorhandener Fähigkeit.

## Dateien
- `Content/classes/<kennung>.json` (neu)
- `Content/sprites/`: Figur und Porträt je Bruder, nur wenn es eigene gibt

## Schritte
1. Lege sie an: `dotnet run --project dotnet/Tools -- new class ice_runner`.
2. Ändere `name`. Setze `order` auf eine freie Zahl; sie bestimmt den Platz in der Auswahl.
3. Setze `health` und `speedPxPerSecond`. `dotnet run --project dotnet/Tools -- explain class ice_runner` zeigt das Leben im Vergleich zu allen Klassen.
4. Wähle Startwaffen (`guns`, `melee`) und `items` aus vorhandenen Kennungen.
5. Wähle die Fähigkeit: In `docs/felder.md` stehen die Abschnitte "Fähigkeit ...". Ersetze das Objekt `ability` ganz.
6. Wähle die Dauerwirkungen (`passives`) aus den Abschnitten "Dauerwirkung ...".
7. Schreibe `abilityName`, `abilityDescription`, `abilityHint` und `passiveDescription` passend dazu. Zahlen nur als Platzhalter.
8. Gib ihr eine Schwäche. Eine Klasse, die alles kann, macht die anderen überflüssig.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
`explain` zeigt Felder und Vergleich. Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- Platzhalter der alten Fähigkeit im Text (`{ability.distancePx:meters}`): Nach dem Wechsel gibt es das Feld nicht mehr. Die Meldung nennt es.
- `ACHTUNG: ... noch nicht programmiert`: Die Fähigkeit wirkt noch nicht. Andere wählen oder Rezept `baustein`.
- Keine eigenen Bilder: `characters` und `portraits` der Vorlage stehen lassen.
- Zwei Klassen mit derselben `order`: Beide brauchen eine eigene Zahl.
