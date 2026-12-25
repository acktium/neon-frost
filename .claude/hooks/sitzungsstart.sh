#!/usr/bin/env bash
# NEON FROST - SessionStart-Hook von Claude Code (eingetragen in .claude/settings.json).
# Druckt den Projektstand als Text; Claude Code legt die Ausgabe in den Kontext der neuen Sitzung.
# Nur lesend: ändert keine Datei, ruft kein Netz auf, endet immer mit Exit 0.
# Von Hand ausführen (vom Projektordner aus): bash .claude/hooks/sitzungsstart.sh

export GIT_OPTIONAL_LOCKS=0                    # git status frischt den Index dann nicht auf (kein Schreiben in .git)
{ export LC_ALL=C.UTF-8; } 2>/dev/null         # Längen in Zeichen zählen, nicht in Bytes

STAND="docs/gedaechtnis/STAND.md"
MAX_STAND=3300          # Zeichen aus STAND.md
MAX_ZEILE=80            # Zeichen je git-Zeile
MAX_GESAMT=5900         # Obergrenze der ganzen Ausgabe (Claude Code kappt bei 10.000)

# In den Projektordner wechseln: zwei Ebenen über diesem Skript.
wurzel="$(cd "$(dirname "${BASH_SOURCE[0]:-$0}")/../.." 2>/dev/null && pwd)"
if [ -n "$wurzel" ]; then cd "$wurzel" 2>/dev/null; fi

# Liest von der Standardeingabe: höchstens $1 Zeilen, jede auf MAX_ZEILE Zeichen gekürzt.
kuerze() {
  local n=0 zeile
  while IFS= read -r zeile || [ -n "$zeile" ]; do
    n=$((n + 1))
    if [ "$n" -gt "$1" ]; then break; fi
    zeile="${zeile%$'\r'}"
    if [ "${#zeile}" -gt "$MAX_ZEILE" ]; then zeile="${zeile:0:$((MAX_ZEILE - 3))}..."; fi
    printf '%s\n' "$zeile"
  done
}

# Druckt STAND.md, höchstens MAX_STAND Zeichen, nur ganze Zeilen.
zeige_stand() {
  local summe=0 gezeigt=0 gesamt=0 zeile
  while IFS= read -r zeile || [ -n "$zeile" ]; do
    gesamt=$((gesamt + 1))
    zeile="${zeile%$'\r'}"
    if [ "$gezeigt" -lt "$((gesamt - 1))" ]; then continue; fi
    if [ "$((summe + ${#zeile} + 1))" -gt "$MAX_STAND" ]; then continue; fi
    summe=$((summe + ${#zeile} + 1))
    gezeigt=$gesamt
    printf '%s\n' "$zeile"
  done < "$STAND"
  if [ "$gezeigt" -lt "$gesamt" ]; then
    echo "(gekürzt: gezeigt sind die ersten $gezeigt von $gesamt Zeilen, der Rest steht in der Datei)"
  fi
}

hat_git() {
  [ -e .git ] && command -v git >/dev/null 2>&1 && git rev-parse --git-dir >/dev/null 2>&1
}

# Alter einer Zeitangabe in ganzen Tagen ($1 = Sekunden seit 1970).
tage_seit() {
  local jetzt
  jetzt="$(date +%s 2>/dev/null)"
  case "$1$jetzt" in ''|*[!0-9]*) echo "?"; return;; esac
  echo $(( (jetzt - $1) / 86400 ))
}

zeige_alter() {
  local datum="" sek="" seit="" letzter="" offen="" eigen=""
  if [ ! -f "$STAND" ]; then
    echo "Alter von STAND.md: nicht bestimmbar, die Datei fehlt."
    return
  fi
  eigen="$(grep -m1 -o -E 'Stand: *[0-9]{4}-[0-9]{2}-[0-9]{2}' "$STAND" 2>/dev/null)"
  if hat_git; then
    letzter="$(git log -1 --format=%H -- "$STAND" 2>/dev/null)"
    offen="$(git status --short -- "$STAND" 2>/dev/null)"
  fi
  if [ -n "$letzter" ] && [ -z "$offen" ]; then
    datum="$(git log -1 --format=%cs -- "$STAND" 2>/dev/null)"
    sek="$(git log -1 --format=%ct -- "$STAND" 2>/dev/null)"
    seit="$(git rev-list --count "$letzter"..HEAD 2>/dev/null)"
    echo "Alter von STAND.md: zuletzt committet am ${datum:-?} (vor $(tage_seit "$sek") Tagen); seitdem ${seit:-?} weitere Commits."
    case "$seit" in ''|0|*[!0-9]*) ;; *) echo "STAND.md beschreibt damit nicht die letzten $seit Commits; die Commit-Liste oben ist neuer.";; esac
  else
    sek="$(stat -c %Y "$STAND" 2>/dev/null || stat -f %m "$STAND" 2>/dev/null)"
    datum="$(date -r "$STAND" +%Y-%m-%d 2>/dev/null)"
    if hat_git; then
      echo "Alter von STAND.md: Datei zuletzt geändert am ${datum:-?} (vor $(tage_seit "$sek") Tagen); diese Fassung ist noch nicht committet."
    else
      echo "Alter von STAND.md: Datei zuletzt geändert am ${datum:-?} (vor $(tage_seit "$sek") Tagen). Ohne Git-Repository gibt es keine Commit-Zählung."
    fi
  fi
  if [ -n "$eigen" ]; then echo "STAND.md nennt in ihrer Kopfzeile: $eigen."; fi
}

bericht() {
  local status zahl
  echo "PROJEKTSTAND NEON FROST (Ausgabe des Start-Hooks, der nur liest; erzeugt am $(date '+%Y-%m-%d %H:%M' 2>/dev/null))"
  echo "Regeln, Befehle und Wegweiser stehen in AGENTS.md. Bei Widerspruch zwischen Gedächtnis und Code gilt der Code."
  echo
  if [ -f "$STAND" ]; then
    echo "== $STAND =="
    zeige_stand
  else
    echo "== $STAND fehlt =="
    echo "Der aktuelle Stand ist nicht festgehalten. Das Sitzungsprotokoll in AGENTS.md beschreibt, wann STAND.md geschrieben wird."
  fi
  echo
  if hat_git; then
    if git rev-parse --verify -q HEAD >/dev/null 2>&1; then
      echo "== git log --oneline -10 =="
      git log --oneline -10 2>/dev/null | kuerze 10
    else
      echo "Das Git-Repository hat noch keinen Commit."
    fi
    status="$(git -c core.quotepath=false status --short 2>/dev/null)"
    if [ -z "$status" ]; then
      echo "git status: keine uncommitteten Änderungen."
    else
      zahl="$(printf '%s\n' "$status" | grep -c '')"
      echo "== git status --short ($zahl Zeilen, gezeigt höchstens 15) =="
      printf '%s\n' "$status" | kuerze 15
    fi
  else
    echo "Git: In diesem Ordner liegt kein Repository (oder Git ist nicht installiert). Commit-Liste und Status entfallen."
  fi
  echo
  zeige_alter
}

ausgabe="$(bericht 2>/dev/null)"
if [ "${#ausgabe}" -gt "$MAX_GESAMT" ]; then
  ausgabe="${ausgabe:0:$((MAX_GESAMT - 60))}"$'\n'"(Ausgabe des Hooks hier gekürzt)"
fi
printf '%s\n' "$ausgabe"
exit 0
