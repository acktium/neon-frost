# Einen Klang hinzufügen oder tauschen

## Wann
Etwas soll anders klingen oder einen eigenen Klang bekommen. Musik ist etwas anderes: `rezepte/musik.md`.

## Dateien
- `Content/sounds/<name>.wav`: die Klangdatei
- `Content/sounds/sounds.json`: wie laut, wie oft, wie weit hörbar
- Der Inhalt, der ihn benutzt, zum Beispiel `Content/weapons/<kennung>.json`, Feld `sound`

## Schritte
1. Nur tauschen: Überschreibe die WAV-Datei unter demselben Namen. Weiter mit Schritt 6.
2. Neu: Lege die Datei als `Content/sounds/shoot_ice_0.wav` ab. Mehrere Varianten zählen hoch: `_1`, `_2`.
3. Öffne `sounds.json`. Kopiere unter `sounds` den Eintrag eines ähnlichen Klangs (für Waffen `shoot_smg`) samt Komma.
4. Gib der Kopie die Kennung `shoot_ice` und nenne unter `files` deine Dateien.
5. `category`, `volumeMin`, `volumeMax`, `pitchJitter` und `variantRates` lässt du wie kopiert: Sie beschreiben die Herkunft und ändern im Spiel nichts. Lautstärke stellst du mit `volume` ein.
6. Trage unter `lengthSeconds` die Länge der längsten Datei ein.
7. Trage die Kennung dort ein, wo er klingen soll:
   - Waffe: `"sound": "shoot_ice"`
   - Zerbrechen eines Möbels: `breakSound` in `Content/props/<kennung>.json`, `breakSoundFactor` für die Lautstärke (0 heißt still). Ohne Angabe gilt `events.propBreakSound` in `Content/tuning/audio.json`
   - Zerbrechen einer Kachel (Scheibe, Tür): `breakSound` in `Content/tuning/tiles.json`
8. Miss ihn: `dotnet run --project dotnet/Tools -- sounds`. Der Befehl vergleicht Dateien und Eintrag, Länge und Lautheit; er ändert nichts.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
Hören kann es nur ein Mensch. Sag im Bericht ausdrücklich, dass niemand den Klang im Spiel gehört hat.

## Häufige Fehler
- MP3 oder OGG: Klänge sind WAV.
- Zu laut: `volume` senken, nicht die Datei verändern. Vergleiche mit ähnlichen Klängen.
- Dauerfeuer dröhnt: `minGapSeconds` ist die Sperre, bis derselbe Klang am selben Ort wieder spielt; mit `"gapEverywhere": true` gilt sie überall.
- Datei liegt da, wird aber nirgends genannt: Sie klingt nie.
- Fremde Klänge: nur eigene oder frei nutzbare. Das Repository ist öffentlich.
