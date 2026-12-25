# E-0063: Pseudo-3D aus vorgerenderten Wandstreifen

Status: angenommen

Datum: 2026-12-24

## Kontext
Die Brüder wollten 2D von oben, das wie 3D wirkt; echtes 3D galt als zu aufwendig (W-02).

## Optionen
In den Chats nicht festgehalten. Gegenstücke wären flache Kacheln oder echtes 3D.

## Entscheidung
Wände, Fenster und Türen sind erhöhte Blöcke: Ihre Oberseite ist um `const.WALL_H` (30 px) nach oben versetzt. `world.py` rendert je Kachelzeile einmal einen Streifen aus Oberseiten und Südfassaden vor. `Game.draw_view` sortiert Streifen und Figuren nach y; so verschwinden Figuren hinter Wänden. Grund (aus dem Code abgeleitet, in den Chats nicht eigens begründet): Tiefenwirkung für einen Blit je Zeile.

## Folgen
Ändert sich eine Kachel, wird ihr Streifen neu gebaut (`World._build_strip`). Wer Kacheln zeichnet oder Lichtverdecker berechnet, rechnet `WALL_H` ein. Code geprüft 2026-12-25.
