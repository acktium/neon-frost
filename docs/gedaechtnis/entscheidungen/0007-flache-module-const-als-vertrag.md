# E-0007: Flache Modulstruktur, `const.py` als Vertrag

Status: angenommen

Datum: 2026-12-24

## Kontext
In der ersten Stunde bauten sechs Subagenten gleichzeitig je ein Modul.

## Optionen
Flach im Wurzelordner · Werkzeuge in einen Unterordner (Idee aus PLAN.md, am 2026-12-25 verworfen).

## Entscheidung
Alle Module liegen im Wurzelordner, Werkzeuge heißen `tools_*.py`. `const.py` ist der gemeinsame Vertrag (Auflösung, Kachelgröße, Kachel-IDs, Namenslisten); Spielwerte und alle deutschen Texte stehen in `data.py`. Grund: Parallele Agenten brauchen feste Konstanten und Importe ohne Paketpfad.

## Folgen
`const.py` und `data.py` werden nur erweitert. Kein Unterordner für Werkzeuge oder Tests: Ein Umzug bräche alle Importe und die Paketregel „alles außer tools_*“ (E-0047). Kein Modul darf wie eines der Python-Standardbibliothek heißen (E-0057).
