# E-0042: Schwierigkeit über Leben, Schaden und Panzerung, nie über Tempo

Status: angenommen

Datum: 2026-12-24

## Kontext
Das ruhigere Spiel (E-0040) sollte nicht leichter werden (W-09, W-10).

## Optionen
Schnellere oder mehr Gegner und Kugeln · zähere, härter treffende Gegner.

## Entscheidung
Gegner bekommen mehr Leben und Schaden mit Zuwachs je Ebene, mehr Gepanzerte und ab Ebene 6 etwas mehr Elite (nie der Tempo-Affix); Bosse mehr Leben. Nichts macht Gegner schneller oder bringt mehr Kugeln ins Bild. Grund: Ein Spieler muss immer sehen, was ihn bedroht, und Zeit zum Reagieren haben.

## Folgen
Nach Partie 2 erhöht (Zuwachs je Ebene auf 0,09), weil die Ebenen 7 und 8 in 155 und 139 s ohne Zu-Boden-Gehen durch waren. Die Stellschrauben stehen an je einer Stelle: `data.CALM`, `data.BAL`, Konstanten oben in `events.py`, `class Weather`. In `data.py` gilt die letzte Zuweisung. Bei jeder Abwägung gewinnt die ruhigere Variante.
