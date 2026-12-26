#!/usr/bin/env bash
# bench/run.sh [music] [same] [route] [step]: builds, then measures on .NET and on the 64-bit Mono of a built player. Needs no open Unity.
# PLAYER is the folder of a Windows build of the game.
set -e; cd "$(dirname "$0")"; : "${PLAYER:?set PLAYER to the folder of a Windows build}"; dotnet build -c Release --nologo -v q
./bin/Release/net10.0/Farangi.Bench.exe "$@"; echo; python mono64.py "$PLAYER" bin/Release/netstandard2.1/Farangi.Bench.dll "$@"
