# Einen Boss-Angriff ändern oder hinzufügen

## Wann
Ein Boss soll anders angreifen, oder ein vorhandener Angriff soll dazukommen.

## Dateien
- `Content/bosses/<kennung>.json`
- Nur für eine ganz neue Angriffsart: Rezept `baustein`, Familie `boss_attack`

## Schritte
1. Sieh dir den Boss an: `dotnet run --project dotnet/Tools -- explain boss krampus`. Jede Phase hat eine eigene Liste `attacks`.
2. Werte ändern: `announceSeconds` ist die sichtbare Ansage, `recoverySeconds` die Pause, in der der Boss angreifbar steht.
3. Angriff hinzufügen: Suche in `docs/felder.md` die Abschnitte "Bossangriff ..." und wähle eine Art.
4. Kopiere einen vorhandenen Eintrag aus `attacks` und füge ihn mit Komma dahinter ein. Setze `type` auf die neue Art.
5. Passe die Felder an: genau die Pflichtfelder aus dem Abschnitt, keine anderen.
6. `weight` bestimmt, wie oft er drankommt. Derselbe Angriff kommt nie zweimal nacheinander.
7. Soll der Angriff in beiden Phasen vorkommen, trage ihn in beide Listen ein.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
`dotnet run --project dotnet/Tools -- explain boss krampus` zeigt unter "Daraus folgt" die Angriffe je Phase. Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- `Unbekanntes Feld`: Das Feld gehört zur alten Art. Lösche es oder nimm den vorgeschlagenen Namen.
- `ACHTUNG: ... noch nicht programmiert`: Der Angriff lädt, tut aber nichts. Rezept `baustein`.
- Mehr Kugeln, damit es schwerer wird: Dagegen steht W-10. Besser weniger Erholung oder eine andere Fläche.
- Ansage zu kurz: Zwei Brüder müssen sie sehen und ausweichen können.
