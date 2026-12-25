# E-0024: Erweiterungspunkte in `game.py` für parallele Agenten

Status: angenommen

Datum: 2026-12-24

## Kontext
In Runde 2 sollten vier Agenten gleichzeitig bauen, ohne dieselben Funktionen zu ändern.

## Optionen
In den Chats nicht festgehalten. Das Gegenstück wären direkte Eingriffe aller in `game.py`.

## Entscheidung
Haken `game.update_hooks`, `game.floor_hooks`, `game.draw_hooks['ground']` und `['top']`. `Game.__init__` importiert `combat_fx`, `events` und `districts`, falls vorhanden, und ruft deren `attach(game)` auf. Grund: Neue Systeme leben in eigenen Modulen; die Spielschleife bleibt absturzfest.

## Folgen
Ein fehlschlagender Haken wird einmal gemeldet und entfernt. Das ist ein still fehlendes Feature, kein Absturz; die Ausgabe des Schnelltests muss deshalb gelesen werden. Neue Systeme hängen sich ein, statt geteilte Funktionen umzuschreiben. Code geprüft 2026-12-25.
