# E-0067: Kein Vektorindex, keine Datenbank: Markdown, Textsuche und Code-Karte

Status: angenommen

Datum: 2026-12-25

## Kontext
Die Brüder nannten Markdown als Mindestform und ließen Ergänzungen offen (W-32). Alles liegt im Ordner und läuft ohne Konto (W-33).

## Optionen
Embedding-Index · SQLite-Volltext · Wissensgraph über MCP (braucht Node.js je Rechner) · nur Markdown mit Textsuche.

## Entscheidung
Markdown-Dateien mit Größenbudget, dazu die erzeugte Code-Karte (`tools_codekarte.py`) und die Prüfung `tools_gedaechtnis_test.py`. Grund: Bei rund 30 Modulen genügt Textsuche; jedes Zusatzsystem müsste je Rechner installiert und gepflegt werden.

## Folgen
Keine semantische Suche; neu bewerten ab etwa 100 Gedächtnisdateien. Eine Datei je Entscheidung statt einer wachsenden Sammeldatei: unveränderlich, gezielt nachladbar, ohne Merge-Konflikte. Das Auto-Memory von Claude Code bleibt an, ist aber höchstens privater Zwischenspeicher.
