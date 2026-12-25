# E-0055: Zwei Klon-Chips; ohne Chip eine Ebene zurück statt Game Over

Status: angenommen

Datum: 2026-12-25

## Kontext
Nach Partie 2 fanden die Brüder drei Chips zu viel und das Auffüllen zu leicht. Liegen beide am Boden, wollten sie lieber eine Strafe als ganz von vorn.

## Optionen
3 Chips wie bisher · weniger Chips und bei Tod beider von vorn · weniger Chips und eine Strafe.

## Entscheidung
Höchstens 2 Chips je Lauf (`data.CHIPS_MAX`). Nichts füllt automatisch auf: Ein Boss repariert höchstens einen, einer je Lauf ist kaufbar. Ohne Chip wird der Lauf eine Ebene zurückgeworfen (neues Layout, 60 % Leben, halbe Credits), höchstens zweimal je Lauf (`data.SETBACKS_MAX`) und nie unter Ebene 1; danach Game Over. Grund: Wunsch der Brüder.

## Folgen
Löst E-0010 ab. Das HUD zeigt die Zahl der Rückfälle nicht. Zusammen mit der knappen Heilung (E-0056) kann das für Menschen zu hart sein. Code geprüft 2026-12-25; ungespielt.
