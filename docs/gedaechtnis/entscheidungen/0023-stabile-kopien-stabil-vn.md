# E-0023: Geprüfte Stände als spielbare Kopien stabil_vN

Status: abgelöst durch 0069

Datum: 2026-12-24

## Kontext
Am 24.12. gab es kein Git, und die Brüder wollten spielen, während gebaut wurde (W-26).

## Optionen
In den Chats nicht festgehalten.

## Entscheidung
Vor jeder Entwicklungsrunde wird der geprüfte Stand in einen Ordner stabil_vN kopiert, mit eigener `start.bat`, die das Python der `.venv` im Hauptordner nutzt. Korrekturen während einer Partie entstanden im Nebenordner `_next/` und wurden erst nach Spielende getestet und übernommen. Grund: Die Brüder haben immer eine geprüfte, spielbare Fassung.

## Folgen
`stabil_v1/` bis `stabil_v3/` sind Rückfall für die Brüder und Vergleichsstand für Messungen; nie bearbeiten. `_next/` ist ein Überbleibsel. Mit Git (E-0062) ist neu zu entscheiden, ob weitere Kopien nötig sind. Die Regel „nie gleichzeitig bauen und spielen“ bleibt.
