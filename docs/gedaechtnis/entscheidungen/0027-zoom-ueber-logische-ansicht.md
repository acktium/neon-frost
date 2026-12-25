# E-0027: Zoom über eine logische Ansicht, Oberfläche bleibt 1:1

Status: angenommen

Datum: 2026-12-24

## Kontext
In Partie 1 war alles zu klein; die Brüder wollten näher heran und selbst zoomen (W-39).

## Optionen
In den Chats nicht festgehalten. Das Gegenstück wäre, HUD und Schrift mitzuskalieren.

## Entscheidung
Die Welt wird in 1280/zoom x 720/zoom Pixeln gezeichnet und auf der Grafikkarte hochskaliert. HUD, Menüs, Namensschilder, Marker, Schadenszahlen und Fadenkreuz bleiben 1:1. Stufen 1,0 bis 1,7, Vorgabe 1,35 (`settings.ZOOMS`). Grund: scharfe Oberfläche; das Zeichnen wurde laut Bericht rund 25 % billiger.

## Folgen
Welt und Oberfläche haben verschiedene Maßstäbe. Wer auf der UI-Ebene an einer Weltposition zeichnet, rechnet um (`Game.world_at` ist die Umkehrung); Code, der eine Weltansicht von 1280x720 annimmt, sitzt falsch. Zoom 1,0 ist das weiteste Bild. Die nahe Kamera wurde nach Partie 2 gelobt (W-36).
