# E-0066: Genau ein lesender SessionStart-Hook, als Bash-Skript

Status: angenommen

Datum: 2026-12-25

## Kontext
Nach Start, Fortsetzen, Leeren und Kompaktierung soll der aktuelle Stand ohne Zutun im Kontext stehen.

## Optionen
Kein Hook · SessionStart-Hook in Python · in Bash · zusätzlich ein Stop-Hook.

## Entscheidung
`.claude/settings.json` ruft `.claude/hooks/sitzungsstart.sh` auf, Shell ausdrücklich bash. Das Skript liest nur, gibt den Stand als Tatsachen aus und bleibt unter 6.000 Zeichen. Bash statt Python: Auf dem zweiten Rechner ist kein Python im PATH garantiert; Git Bash braucht Claude Code auf Windows ohnehin. Kein Stop-Hook: Er kann das Beenden blockieren und in Schleifen geraten.

## Folgen
Der Hook läuft erst, nachdem dem Ordner vertraut wurde, und in anderen Agenten gar nicht; deshalb steht dasselbe Protokoll in AGENTS.md. Er ändert nichts, weitet keine Rechte aus und schaltet keine Prüfung ab.
