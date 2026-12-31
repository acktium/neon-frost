# Ein Implantat (Mod) anlegen

## Wann
Es soll ein neues Cyber-Implantat geben, das aus vorhandenen Dauerwirkungen besteht.

## Dateien
- `Content/mods/<kennung>.json` (neu)

## Schritte
1. Lege es an: `dotnet run --project dotnet/Tools -- new mod warm_heart`.
2. Wähle unter `passives` eine oder mehrere Dauerwirkungen. Alle stehen in `docs/felder.md` unter "Dauerwirkung ...".
3. Der einfachste Fall ist `stat_factor`: ein Wert (`stat`) mal ein Faktor. `1.15` heißt 15 % mehr, `0.85` heißt 15 % weniger.
4. Schreibe `name` und `description`. Die Zahl kommt als Platzhalter `{<type>.<feld>}`, zum Beispiel `{regenerate.delaySeconds}`. Ein Faktor wird mit `{stat_factor.factor:bonus} %` oder `:reduction` zu Prozent.
5. Ändere `color`, die Farbe im Menü, als `#rrggbb`.
6. Mehr ist nicht nötig: Rast und Doc wählen aus allen Implantaten.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
`dotnet run --project dotnet/Tools -- explain mod warm_heart` zeigt unter "So steht es im Spiel" den fertigen Text. Lies ihn: Stimmt jedes Wort mit der Wirkung überein? Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- Nach dem Wechsel der Dauerwirkung steht im Text noch der alte Platzhalter. Die Meldung nennt ihn.
- `ACHTUNG: ... noch nicht programmiert`: Das Implantat wäre ohne Wirkung. Andere Dauerwirkung wählen oder Rezept `baustein`.
- Nur Vorteile: Ein gutes Implantat verändert, wie man spielt. Zu starke entschärfen, nicht langweilig machen (W-12).
- Implantate sind Absicht selten. Fundraten nicht nebenbei erhöhen.
