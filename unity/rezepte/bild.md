# Ein Bild hinzufügen oder tauschen

## Wann
Ein Symbol, eine Waffe in der Hand oder ein Möbel soll anders aussehen oder ein eigenes Bild bekommen.

## Dateien
- `Content/sprites/<ordner>/<name>.png`: das Bild, mit durchsichtigem Hintergrund
- `Content/sprites/sprites.json`: Größe und Ankerpunkt
- Der Inhalt, der es benutzt, zum Beispiel `Content/weapons/<kennung>.json`, Felder `icon` und `handSprite`

## Schritte
1. Sieh dir das Bild an, das du ersetzen oder nachahmen willst: `icons/smg` liegt unter `Content/sprites/icons/smg.png`.
2. Nur tauschen: Überschreibe die PNG-Datei in derselben Größe. Fertig, weiter mit Prüfen.
3. Neu: Lege das Bild ab, zum Beispiel `Content/sprites/icons/ice_rifle.png`. Symbole sind 28 x 28 Bildpunkte.
4. Suche in `sprites.json` die Zeile mit `"id": "icons/smg"`, kopiere sie und setze `id` auf `icons/ice_rifle`.
5. Trage `width` und `height` des Bildes ein. `anchorX`, `anchorY` ist der Punkt, der auf der Stelle im Spiel sitzt: bei Symbolen die Mitte, bei Waffen in der Hand der Griff links.
6. `glow` bleibt `false`, außer es gibt dazu `ice_rifle_glow.png` in derselben Größe mit den leuchtenden Teilen.
7. Trage die Kennung im Inhalt ein: `"icon": "icons/ice_rifle"`.

## Prüfen
`PRUEFEN.bat` im Ordner `unity`. Die letzte Zeile darf nicht mit `FEHLER` beginnen.

## Ansehen
Öffne die PNG-Datei und lege sie neben ein vorhandenes Bild derselben Art. Im Spiel sehen kann es nur ein Mensch: Unity öffnen und starten. Bis dahin heißt es im Bericht "gebaut und geprüft, nicht gespielt".

## Häufige Fehler
- `.png` in der Kennung: Kennungen haben keine Endung.
- Weißer Kasten um das Bild: Der Hintergrund muss durchsichtig sein (RGBA).
- Andere Größe als in `sprites.json`: Das Bild sitzt schief. Kein Prüfschritt vergleicht das bisher.
- Ganze Figuren (`characters`): Sie brauchen viele Einzelbilder in allen Blickrichtungen. Erst fragen.
- Platzhalter-Kleckse: Die Grafik soll detailliert sein (W-02).
