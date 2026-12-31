# Einen Auftrag anlegen

## Wann
Auf einer Ebene soll es eine neue Aufgabe geben, die einem vorhandenen Ziel folgt.

## Dateien
- `Content/objectives/<kennung>.json` (neu): Texte, Belohnung, Ziel
- `Content/floors/<nn>.json`: auf welchen Ebenen es ihn gibt
- `Content/levels/e<nn>_v<nn>.json`: wo das Ziel steht

## Schritte
1. Lege ihn an: `dotnet run --project dotnet/Tools -- new objective silence`.
2. Wähle das Ziel (`goal`): In `docs/felder.md` stehen die Abschnitte "Auftragsart ...": `kill` (eine Zielperson ausschalten), `hunt` (eine Zahl Gegner einer Seite), `interact` (etwas benutzen), `free` (jemanden befreien), `destroy` (zerstören). Die Vorlage ist `kill`; für ein anderes Ziel ersetze das Objekt `goal` ganz.
3. Schreibe `titles`, `descriptions` und `ways` (Lösungswege). `{target}` ist der Name der Zielperson und passt nur zu `kill`; nimm es sonst aus allen Texten der Vorlage heraus.
4. Setze `rewardCredits`. Vergleiche mit `dotnet run --project dotnet/Tools -- explain objective kill`.
5. Trage die Kennung in `Content/floors/03.json` unter `objectives` ein.
6. Öffne eine Karte aus der Liste `levels` derselben Datei. Suche oben den Abschnitt `objectives` und dort einen Auftrag mit demselben Ziel.
7. Ändere dort nur `type` auf die neue Kennung. Marke (`tag`), `props` und `spawns` bleiben, damit das Ziel in der Karte steht. Prüfe mit `dotnet run --project dotnet/Tools -- levels e03_v01`.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
`explain objective silence` nennt unter "Benutzt" die Ebene und die Karte. Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- Der Auftrag kommt nie vor: Schritt 5 oder 7 fehlt. `explain` zeigt, welcher.
- Das Ziel passt nicht: Ein Auftrag zum Ausschalten oder Befreien braucht `spawns`, einer zum Benutzen oder Zerstören `props`.
- `Der Zielperson fehlt ein Name`: In den Texten steht noch `{target}`, aber der Auftrag hat keine Zielperson.
- Den Auftrag in der Karte neu statt umgestellt: Er braucht dann ein eigenes Ziel und eine eigene Marke.
- Ein Ziel, das es noch nicht gibt (etwas beschützen, fliehen): Rezept `baustein`, Familie `objective`.
