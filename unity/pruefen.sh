#!/usr/bin/env bash
# Prüft das ganze Projekt. Zusatz: ./pruefen.sh voll
# Rechner ausgelastet? NF_ZEITLIMIT_MINUTEN=60 ./pruefen.sh gibt jedem Schritt 60 statt 20 Minuten.
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
start="$here/dotnet/Start/Start.csproj"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_CLI_UI_LANGUAGE=en

if ! command -v dotnet >/dev/null 2>&1; then
    echo "Das .NET SDK fehlt. Installiere .NET 7 oder neuer von dotnet.microsoft.com."
    echo "FEHLER (1) - zuerst: DOTNET in pruefen.sh"
    exit 1
fi

# Das Startprogramm kennt Kern und Presentation nicht: Es läuft auch, wenn dort etwas nicht übersetzt.
if ! dotnet build "$start" -v q --nologo "-clp:NoSummary;ShowProjectFile=false" -p:GenerateFullPaths=false -p:PreferredUILang=de-DE; then
    echo
    echo "Das Prüfprogramm selbst lässt sich nicht bauen (Dateinamen oben gelten ab dotnet/Start)."
    echo "Tu das: Gib deinem Agenten die Meldungen oben."
    echo "FEHLER (1) - zuerst: BAU in dotnet/Start"
    exit 1
fi

exec dotnet run --no-build --project "$start" -- "$@"
