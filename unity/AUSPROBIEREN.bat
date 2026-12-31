@echo off
rem Startet den zuletzt gebauten Stand mit den Inhalten, wie sie JETZT im Ordner Content liegen.
rem Beispiele: AUSPROBIEREN.bat -ebene 3        AUSPROBIEREN.bat -raum e03_v02        AUSPROBIEREN.bat -fenster
rem Neuer Code (Dateien in Assets) wirkt erst nach BAUEN.bat.
setlocal
set "SPIEL=%~dp0Builds\pruefung\NEON FROST.exe"
if not exist "%SPIEL%" set "SPIEL=%~dp0Builds\spielen\NEON FROST.exe"
if not exist "%SPIEL%" (
  echo Es gibt noch keinen gebauten Stand. Starte zuerst BAUEN.bat.
  pause
  exit /b 1
)
start "" "%SPIEL%" -content "%~dp0Content" %*
exit /b 0
