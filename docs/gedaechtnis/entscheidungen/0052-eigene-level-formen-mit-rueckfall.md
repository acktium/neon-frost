# E-0052: Jede Ebene hat eine eigene Form; bei Fehlschlag die klassische Karte

Status: angenommen

Datum: 2026-12-25

## Kontext
Gewünscht: je Ebene eigene Form und Größe passend zur Geschichte, eine Ebene als Eingang in den Turm (W-38).

## Optionen
In den Chats nicht festgehalten.

## Entscheidung
`levelgen.ARCH` beschreibt je Ebene ein eigenes Layout. Ebene 9 beginnt draußen vor dem Turm; innen und außen gelten dort je Position. Scheitert ein Layout, liefert `levelgen.generate` die klassische Karte; `USE_ARCH = False` stellt überall den alten Generator her. Grund: Ein ungültiges Level darf die Brüder nie erreichen.

## Folgen
Der Rückfall geschieht still; `level.get('arch')` zeigt, ob das eigene Layout gebaut wurde. Geprüft: 400 von 400 Leveln gültig. `tools_levelgen_test.py` kennt die Layouts nicht und meldet Fehlalarme; maßgeblich ist `levelgen.validate`. Ungespielt (Stand 2026-12-25).
