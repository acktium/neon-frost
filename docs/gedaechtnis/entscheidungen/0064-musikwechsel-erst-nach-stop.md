# E-0064: Ein Musikstück startet erst nach einem harten Stopp

Status: angenommen

Datum: 2026-12-24

## Kontext
In Partie 1 stand das Bild mehrfach 0,5 bis 0,9 s still. Ursache: SDL_mixer blockiert beim Laden eines Stücks, solange ein anderes ausgeblendet wird. Auslöser war das Hin und Her zwischen Baum-Musik und Gebietsstück.

## Optionen
Ausblenden behalten und Standbilder hinnehmen · vor jedem Laden hart stoppen. Laden im Hintergrund wurde nicht untersucht.

## Entscheidung
`music._play` ruft vor jedem Laden `pygame.mixer.music.stop()` auf; das neue Stück blendet ein. Dazu Hysterese am Weihnachtsbaum: Baum-Musik an bei 230 px, aus erst bei 320 px. Grund: gemessen 915 ms → 4 ms je Wechsel.

## Folgen
Zwei Dateistücke blenden nie ineinander über. Wer Übergänge verschönern will, darf nie laden, während eine Ausblendung läuft. Das Gebietsstück setzt an der gemerkten Stelle fort. Code geprüft 2026-12-25.
