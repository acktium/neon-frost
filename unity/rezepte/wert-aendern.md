# Einen Wert ändern

## Wann
Etwas soll stärker, schwächer, schneller, teurer oder länger werden. Kein Code nötig.

## Dateien
- `Content/<art>/<kennung>.json`: Werte eines einzelnen Dings (Waffe, Gegner, Item, Klasse ...)
- `Content/tuning/<thema>.json`: Werte, die für alle gelten (Tempo der Rolle, Preise, Alarm ...)

## Schritte
1. Finde die Kennung. `dotnet run --project dotnet/Tools -- explain weapon` listet alle Waffen; ebenso `enemy`, `boss`, `class`, `mod`, `item`, `tuning`.
2. Sieh dir den Inhalt an, zum Beispiel `dotnet run --project dotnet/Tools -- explain weapon smg`. Dort stehen Bedeutung, erlaubte Grenzen und was aus den Zahlen folgt.
3. Schreibe dir die alten Werte unter "Daraus folgt" auf.
4. Ändere höchstens zwei Zahlen in der Datei. Kommazahlen mit Punkt: `0.5`.
5. Rufe `explain` noch einmal auf und vergleiche mit den alten Werten.
6. "20 Prozent mehr" rechnest du vom alten Wert: 150 wird 180.
7. Weicht der neue Wert von der Vorlage ab, schreibe eine Zeile in `ABWEICHUNGEN.md`: Vorlage, Remake, Grund.
8. Nenne im Bericht jede Zahl als alt -> neu.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
`explain` zeigt die Rechnung, nicht das Spielgefühl. Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- Komma statt Punkt (`0,5`): Die Datei lädt nicht; die Meldung nennt die Zeile.
- `WeaponDamageMatchesTheOriginal` oder `BossHealthMatchesTheOriginal` scheitert: Einige Werte haben einen Prüfwert aus der Vorlage. War die Änderung gewünscht, ziehe die Zahl im genannten Test und in `ABWEICHUNGEN.md` nach. Das ist die einzige erlaubte Teständerung.
- Die Grenze ist im Weg: Grenzen sind Absicht. Nicht hochsetzen, sondern die Brüder fragen.
- Zahl im Text nachtragen: nicht nötig. Texte benutzen Platzhalter wie `{damage}` und ändern sich mit.
- Eine Waffe trifft auch Gegner in Feindhand: Gegner rechnen mit dem Schaden ihrer Waffe. `explain` zeigt unter "Benutzt", wer sie trägt.
- Balance nach Gefühl des Agenten ändern: Balance folgt echten Partien (W-20). Sagt ein Bruder "zu stark", ist das eine: ändern, nicht diskutieren.
