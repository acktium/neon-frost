# E-0071: Web-Fassung mit Pyodide, eigener WebGL-Ausgabe und unverändertem Spielcode

Status: angenommen

Datum: 2026-12-26

## Kontext
Versionen sollen direkt im Browser spielbar und teilbar sein (W-47). Das Spiel braucht pygame-ce, numpy und OpenGL; moderngl und Threads gibt es im Browser nicht.

## Optionen
Neu schreiben in JavaScript · pygbag ohne Effekte · Pyodide mit eigener Ausgabe.

## Entscheidung
Pyodide führt den unveränderten Spielcode aus. pygame zeichnet nur in Flächen; `web/host.js` zeigt sie mit den Shadern aus `fx.py` in WebGL2 und übernimmt Ton und Eingabe. Grund: ein Spielcode für alle Fassungen, volles Bild.

## Folgen
Gemessen im unsichtbaren Chromium auf dem Entwicklungsrechner (Iris Xe): je Bild 12 bis 18 ms, rund 56 Bilder je Sekunde, einzelne Aussetzer bis 50 ms, auch geteilt und auf Ebene 10. Ohne `web/blit` (SIMD) waren es rund 38 ms. Handy: Touch-Steuerung als virtuelles Gamepad, vorerst Einzelspieler; geprüft in Chromium mit simulierten Fingern und in WebKit (ohne Ton), auf keinem echten Gerät. Firefox ungeprüft. Aufbau und Regeln: `web/README.md`.
