@echo off
rem Der eine Befehl zum Testen des ganzen Projekts. Zusatz: PRUEFEN.bat voll
rem Langsamer oder ausgelasteter Rechner: vorher  set NF_ZEITLIMIT_MINUTEN=60  gibt jedem Schritt mehr Zeit.
rem Diese Datei bleibt ohne Umlaute: cmd.exe verliert sonst Zeichen am Zeilenanfang.
setlocal
chcp 65001 >nul
set DOTNET_CLI_TELEMETRY_OPTOUT=1
set DOTNET_NOLOGO=1
set DOTNET_CLI_UI_LANGUAGE=en
where dotnet >nul 2>nul
if errorlevel 1 (
  echo Das .NET SDK fehlt. Installiere .NET 7 oder neuer von dotnet.microsoft.com.
  echo FEHLER ^(1^) - zuerst: DOTNET in PRUEFEN.bat
  exit /b 1
)
rem Das Startprogramm kennt Kern und Presentation nicht: Es laeuft auch, wenn dort etwas nicht uebersetzt.
dotnet build "%~dp0dotnet\Start\Start.csproj" -v q --nologo "-clp:NoSummary;ShowProjectFile=false" -p:GenerateFullPaths=false -p:PreferredUILang=de-DE
if errorlevel 1 (
  echo.
  echo Das Pruefprogramm selbst laesst sich nicht bauen ^(Dateinamen oben gelten ab dotnet/Start^).
  echo Tu das: Gib deinem Agenten die Meldungen oben.
  echo FEHLER ^(1^) - zuerst: BAU in dotnet/Start
  exit /b 1
)
dotnet run --no-build --project "%~dp0dotnet\Start\Start.csproj" -- %*
exit /b %errorlevel%
