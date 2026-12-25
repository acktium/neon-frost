# E-0026: Große Runden: feste Zuständigkeiten, dann Integrator, Review, Fixer

Status: angenommen

Datum: 2026-12-24

## Kontext
Mehrere Agenten arbeiten im selben flachen Ordner. Ohne Aufteilung überschrieben sie sich Dateien.

## Optionen
In den Chats nicht festgehalten.

## Entscheidung
Vor der Runde wird der geprüfte Stand gesichert. Jeder Bau-Agent besitzt feste Dateien und Funktionen und ändert nichts Fremdes. Danach prüft ein Integrator allein im Code und schreibt den Stand; dann lesende Prüfer mit Gegenprüfung; dann ein Fixer. Grund: Tempo (W-23) ohne Überschreiben. Reviews fanden jedes Mal Fehler, die Simulation und Bot nicht zeigten (6, 36 und 13 Befunde).

## Folgen
Laufende Agenten sind nicht erreichbar; ein Wunsch mitten in der Runde braucht einen eigenen Durchgang danach. Runde 2 brauchte rund 70 statt der angesagten 40 bis 50 Minuten: Zeiten ehrlich ansagen.
