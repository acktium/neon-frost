# E-0065: AGENTS.md ist die kanonische Einstiegsdatei

Status: angenommen

Datum: 2026-12-25

## Kontext
Auch ein anderer Programmieragent soll sofort arbeiten können (W-31). Claude Code liest CLAUDE.md, andere Agenten lesen AGENTS.md.

## Optionen
Nur CLAUDE.md · AGENTS.md mit CLAUDE.md als Import · zusätzlich .claude/rules.

## Entscheidung
AGENTS.md trägt Befehle, Regeln, Fallstricke, Sitzungsprotokoll und Wegweiser, höchstens 150 Zeilen. CLAUDE.md enthält „@AGENTS.md“ und höchstens 10 Zeilen Claude-Spezifisches; kein Symlink (Windows). Grund: Kein Agent bleibt ausgesperrt; eine große Einstiegsdatei wird schlechter befolgt.

## Folgen
Keine Regeldateien unter .claude/rules: Sie wären doppelt, und pfadgebundene Regeln kehren nach einer Kompaktierung nicht zurück. Das Protokoll steht vollständig in AGENTS.md, weil Hooks und Skills in anderen Agenten nicht laufen. Aufnahme nur bei stehendem Wunsch oder wiederholt beobachtetem Fehler.
