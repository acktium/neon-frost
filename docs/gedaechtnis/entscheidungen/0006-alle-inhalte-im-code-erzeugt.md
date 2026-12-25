# E-0006: Alle Inhalte entstehen im Code, keine Asset-Dateien

Status: angenommen

Datum: 2026-12-24

## Kontext
Eine Stunde Entwicklungszeit, keine Quelle für Grafik oder Klang; gewünscht war detaillierte Optik (W-02).

## Optionen
In den Chats nicht festgehalten. Das Gegenstück wären fertige Bild- und Klangdateien.

## Entscheidung
Sprites (`sprites_world.py`, `sprites_chars.py`), Klänge und Ersatzmusik (`audio.py`), Ebenen (`levelgen.py`) und Oberfläche (`ui.py`) entstehen prozedural. Einzige Fremddateien sind die Musikstücke der Brüder in `music/`. Grund: Subagenten liefern Grafik und Klang als Code; Spiel und Tests brauchen keine externen Dateien.

## Folgen
Neue Grafik heißt neuer Zeichencode, keine Bilddatei. Fehlt ein Sprite, zeichnet `gfx.py` einen Platzhalter in Magenta, statt abzustürzen. Wer einen erzeugten Klang ändert, erhöht `audio._VERSION`; sonst lädt der alte Zwischenspeicher.
