# E-0015: Dateien in `music/` ersetzen die eingebaute Musik

Status: angenommen

Datum: 2026-12-24

## Kontext
Musik ist Nebensache, soll aber gut sein. Die Brüder erzeugen die Stücke selbst und legen sie nur in einen Ordner (W-15).

## Optionen
In den Chats nicht festgehalten.

## Entscheidung
`music.py` ist die einzige Schaltstelle. Eine Datei namens menu, campfire, unterstadt, neonbasar, frosthafen, konzern, nordpol oder boss (optional combat, xmas, gameover) ersetzt das Synth-Stück; gesucht wird als mp3, dann ogg, dann wav. Grund: Das Spiel läuft auch ohne Musikdatei vollständig.

## Folgen
`music/levels.json` gleicht die Lautstärke je Stück aus (gemessene Faktoren 0,71 bis 1,0). Nach neuen Dateien `tools_music_levels.py` laufen lassen. Ohne combat-Datei bleibt im Kampf das Gebietsstück an. Kein Agent hat die Musik je gehört.
