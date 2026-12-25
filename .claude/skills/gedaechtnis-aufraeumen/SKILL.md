---
name: gedaechtnis-aufraeumen
description: Räumt das Projektgedächtnis von NEON FROST auf - Dubletten zusammenführen, Überholtes ablösen, auf die Größenbudgets kürzen, Einträge gegen den Code prüfen und mit dem Kaltstart-Test abnehmen. Verwenden etwa alle 10 Sitzungen, wenn tools_gedaechtnis_test.py ein Größenlimit meldet, wenn sich Einträge widersprechen oder wenn die Brüder "Gedächtnis aufräumen" sagen.
---

# Gedächtnis aufräumen

Ziel: wenig, richtig, auffindbar. Jede Tatsache hat genau ein Zuhause; der Code gewinnt gegen jeden Eintrag. Regeln, Kennungen und das Kürzel `PY` erklärt `AGENTS.md`. Ins Gedächtnis schreibt nur der Koordinator.

Vorher die laufende Arbeit mit `/sitzung-abschliessen` festhalten. Das Aufräumen soll als eigener, lesbarer Diff dastehen.

1. **Bestand aufnehmen.** `PY tools_gedaechtnis_test.py` ausführen und Fehler, Warnungen und überschrittene Richtgrößen notieren. Dann `AGENTS.md` und jede Datei aus dessen Wegweiser einmal ganz lesen.
2. **Gegen den Code prüfen.** Je Datei die genannten Namen, Zahlen und Befehle am Code nachsehen, zuerst die mit altem Prüfvermerk oder dem Vermerk "ungeprüft". Falsches korrigieren, den Prüfvermerk auf heute setzen. Was sich nicht prüfen lässt, bleibt als ungeprüft markiert.
3. **Zusammenführen.** Steht dieselbe Tatsache an zwei Stellen, bleibt sie an ihrem Zuhause, und die andere Stelle verweist per Kennung oder Dateiname: Wunsch in WUENSCHE.md, Grund einer Entscheidung in `entscheidungen/`, Fallstrick in LEKTIONEN.md, Befehl und Erfolgsbild in ABLAEUFE.md, Zustand in STAND.md. Widersprechen sich zwei Einträge, entscheidet der Code; sagt der nichts dazu, die Brüder fragen.
4. **Ablösen statt umschreiben.** Ein überholter Wunsch behält Text und Kennung und bekommt den Status "abgelöst durch W-xx". Eine überholte Entscheidung bekommt eine neue Datei; in der alten ändert sich nur die Statuszeile. Kennungen werden nie neu vergeben, Lücken bleiben.
5. **Kürzen auf die Budgets** (der Doku-Test nennt sie). `AGENTS.md` höchstens 150 Zeilen: Einzeiler, die die tägliche Arbeit nicht mehr betreffen, und Fallstricke, die im Code behoben und lange nicht mehr aufgetreten sind, verlassen `AGENTS.md` und bleiben in WUENSCHE.md bzw. LEKTIONEN.md. STAND.md höchstens 60 Zeilen. Wächst eine Themendatei über ihre Richtgröße, nach Thema teilen und die neue Datei in den Wegweiser eintragen. Nicht gekürzt werden: der Wortlaut der Wünsche, angenommene Entscheidungen und das Journal.
6. **Pläne.** Abgeschlossene Pläne aus `docs/gedaechtnis/plaene/` in dessen Unterordner für Erledigtes verschieben (so nennt ihn der Wegweiser bzw. die Datei dort).
7. **Erzeugtes erneuern.** `PY tools_codekarte.py`.
8. **Kaltstart-Test.** Nach dem Ablauf in `docs/gedaechtnis/KALTSTART.md`: ein frischer Agent ohne Chat-Verlauf beantwortet die Fragen aus Teil 1 nur mit dem Projektordner; der Koordinator vergleicht mit Teil 2. Jede falsche oder nicht gefundene Antwort führt zu einer Korrektur im Gedächtnis; danach die betroffenen Fragen mit einem neuen Agenten wiederholen.
9. **Abnahme.** `PY tools_gedaechtnis_test.py`, bis die letzte Zeile mit `GEDAECHTNIS OK` beginnt.
10. **Bericht und Journal.** Den Brüdern kurz sagen, was zusammengeführt, abgelöst und gekürzt wurde, was dabei entfernt wurde und wie der Kaltstart-Test ausging; auf geänderte Zeilen in `AGENTS.md` und WUENSCHE.md zum Gegenlesen hinweisen. Einen Journal-Eintrag anhängen. Committen nur, wenn die Brüder darum gebeten haben; sonst nennen, was uncommittet ist.
