# E-0047: Weitergabe als portables Paket mit eingebettetem Python

Status: angenommen

Datum: 2026-12-24

## Kontext
Das Spiel soll als Datei auf einem anderen Windows-PC ohne Installation laufen (W-35).

## Optionen
In den Chats nicht festgehalten.

## Entscheidung
Ein Ordner mit eingebettetem Python 3.11 samt Paketen, den Spielmodulen ohne `tools_*.py`, der Musik als mp3 und drei Startdateien (starten, im Fenster, Fehlersuche). Grund: in etwa 5 Minuten aus einem geprüften Stand baubar und mit dem mitgelieferten Python prüfbar.

## Folgen
168 MB ungezippt, als Zip etwa 140 MB. Der Paketordner muss beschreibbar sein (Einstellungen, Profil, Spielstand, Protokolle). Im Paket steht die Standardbibliothek im Suchpfad vor dem Spielordner. Stand 2026-12-25 abends: Dieses Paket wurde nur mit dem Stand von `stabil_v3/` gebaut und geprüft. Für Runde 3 ändert sich die Form: Der Projektordner selbst trägt das Python in `runtime/python/` und drei Startdateien (P-15); geprüft und freigegeben ist das noch nicht. Das Bauskript liegt nicht im Projekt.
