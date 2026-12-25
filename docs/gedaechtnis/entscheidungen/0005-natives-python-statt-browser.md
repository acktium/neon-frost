# E-0005: Natives Python mit moderngl statt Browser-Spiel

Status: angenommen

Datum: 2026-12-24

## Kontext
Der erste Plan der Projektleitung war ein Browser-Spiel. Die Brüder wollten ein Spiel direkt auf dem PC, mit besseren Grafikeffekten (W-03).

## Optionen
Browser-Spiel · natives Python mit Bibliotheken.

## Entscheidung
Python 3.11 in projekteigener `.venv`: pygame-ce für Fenster, Eingabe und Zeichnen, moderngl für Licht, Schatten, Bloom und Wetter als Shader, numpy für die Klangsynthese. Grund: Vorschlag der Brüder.

## Folgen
Ein zweiter PC braucht das portable Paket (E-0047) oder eine neu angelegte `.venv`; die vorhandene lässt sich nicht kopieren. Ohne OpenGL 3.3 greift der Software-Renderer (`NEONFROST_SOFT=1` erzwingt ihn). Nicht auf Browser oder eine andere Engine umstellen.
