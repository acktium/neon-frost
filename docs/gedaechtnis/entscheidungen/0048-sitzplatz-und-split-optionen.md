# E-0048: Sitzplatz-Option; „Dynamisch“ folgt weiter der Trennrichtung

Status: angenommen

Datum: 2026-12-25

## Kontext
Wichtigster Wunsch nach Partie 2: einstellbar, wer links sitzt, samt Lebensanzeige (W-40).

## Optionen
Hälften immer nach Sitzplatz · weiter nach Trennrichtung. Verworfen: Anhalten beim Teilen; Teilung oben/unten (ein Bruder skeptisch, nicht gebaut).

## Entscheidung
Pause > Optionen > Sitzplatz. Der Schlüssel `seat` nennt den Bruder (`big` oder `small`), nicht den Spielerindex. Die HUD-Felder folgen dem Sitzplatz, in „Immer geteilt“ auch die Hälften. In „Dynamisch“ gilt die Sitzordnung nur bei senkrechter oder unklarer Trennung. Grund: Das Folgen der Trennrichtung war gelobt worden (E-0028).

## Folgen
In „Dynamisch“ kann eine Hälfte auf der anderen Seite liegen als das eigene HUD-Feld; Farbstreifen (Lemar cyan, Lian magenta) und Namensschild zeigen den Besitzer. Ungespielt (Stand 2026-12-25).
