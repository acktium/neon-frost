# Ein Item anlegen

## Wann
Es soll ein neues Ding zum Einstecken und Benutzen geben (heilen, werfen, aufputschen).

## Dateien
- `Content/items/<kennung>.json` (neu)

## Schritte
1. Lege es an: `dotnet run --project dotnet/Tools -- new item hot_soup`.
2. Wähle die Wirkung: In `docs/felder.md` stehen die Abschnitte "Item-Wirkung ...". Ersetze das Objekt `use` ganz.
3. Schreibe `name` und `description`. Zahlen als Platzhalter aus `use`, zum Beispiel `{use.seconds}`.
4. Setze `shopPriceCredits`. Vergleiche mit `dotnet run --project dotnet/Tools -- explain item medkit`.
5. Setze `lootWeight` (Beute) und `vendingWeight` (Automat). Größer heißt häufiger, 0 heißt nie.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
`dotnet run --project dotnet/Tools -- explain item hot_soup` zeigt Felder und den fertigen Text. Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- Unbekannter Platzhalter: Er gehörte zur Wirkung der Vorlage. Nimm die Felder der neuen Wirkung.
- `ACHTUNG: ... noch nicht programmiert`: Das Item lädt, tut aber nichts. Andere Wirkung oder Rezept `baustein`.
- Kennung schon vergeben: Waffen und Items teilen sich die Kennungen, weil beide auf dem Boden liegen können.
- Eigenes Bild: Rezept `bild`, Kennung `icons/<kennung>`, dann `icon` umstellen.
