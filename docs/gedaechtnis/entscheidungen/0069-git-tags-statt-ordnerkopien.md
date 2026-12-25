# E-0069: Git-Tags ersetzen die Ordnerkopien; Weitergabe als ZIP des ganzen Projekts

Status: angenommen

Datum: 2026-12-25

## Kontext
Mit Git (E-0062) war offen, ob geprüfte Stände weiter als Ordner kopiert werden (E-0023, rund 200 MB je Kopie) und wie das Projekt zum zweiten Bruder kommt.

## Optionen
Stände: Ordnerkopien · Git-Tags. Weitergabe: nur Spielpaket · `git bundle` · ZIP des ganzen Projekts.

## Entscheidung
Geprüfte Stände sind Tags `stabil_vN` auf dem geprüften Commit. Weitergegeben wird eine ZIP: frischer Klon ohne Remote plus `runtime/` und Klang-Zwischenspeicher. Grund: Ein Tag kostet nichts; mit einer einzigen Datei kann der zweite Bruder spielen und weiterbauen.

## Folgen
Die Ordner `stabil_v1/` bis `stabil_v3/` bleiben nur auf dem Entwicklungsrechner als Vergleichsstand. Alten Stand spielen: P-16. W-26 gilt weiter. Solange es keinen Rückweg gibt, baut immer nur ein Rechner (STAND.md).
