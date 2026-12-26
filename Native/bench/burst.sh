#!/usr/bin/env bash
# bench/burst.sh <SSE2|AVX2>: gives Same.cs to the Burst compiler of the editor. Unity itself stays closed.
set -e; cd "$(dirname "$0")"; u="${UNITY_DATA:-G:/Unity/Editors/6000.7.1f1/Editor/Data}"; o="$(pwd -W)/burst/bin/Release/netstandard2.1"; t="${1:-AVX2}"; [ "$t" = SSE2 ] && t=X64_SSE2
"$u/Tools/Burst/Client/bcl/bcl.exe" --platform=Windows --target=$t --backend=burst-llvm-21 --format=Coff --output="$o/burst_${1:-AVX2}" --root-assembly="$o/Farangi.Burst.dll" --assembly-folder="$o" --assembly-folder="$u/UnityReferenceAssemblies/unity-4.8-api" --cache-directory="$o/cache_$t" --debug=None --disable-safety-checks > "$o/$t.log" 2>&1 || { cat "$o/$t.log"; exit 1; }
