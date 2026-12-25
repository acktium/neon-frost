# E-0013: Leistungsziel: 60 Bilder je Sekunde auf integrierter Grafik

Status: angenommen

Datum: 2026-12-24

## Kontext
Der Rechner der Brüder ist ein Laptop mit Intel Iris Xe (OpenGL 3.3). Die erste Lichtberechnung war dort zu langsam.

## Optionen
In den Chats nicht festgehalten.

## Entscheidung
Lichtpuffer 400x225 statt halber Bildgröße, weniger Schattenschritte, höchstens 48 Lichter je Bild (`fx.MAX_LIGHTS`). Grund: Das Spiel muss auf genau diesem Laptop flüssig laufen.

## Folgen
Richtwert der Aufträge: ein Bild höchstens etwa 13 ms, ein neuer Bereich höchstens 0,5 bis 1 ms. Gemessen nach Runde 3: 5,5 bis 9,4 ms, geteilt bis 10,2 ms. Die Lichterliste wird nicht vorab gekürzt; der GL-Renderer behält die 48 stärksten im Bild. Bildzeiten nur gegen einen Vergleichsstand messen: Der Rechner drosselt zeitweise um den Faktor 3.
