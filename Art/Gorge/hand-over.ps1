# Puts the built game where the owner opens it, together with the host of shared farms. Close both first.
param([Parameter(Mandatory)][string]$To)
$from="$PWD\Artifacts\Farangi"; if (-not (Test-Path "$from\Farangi.exe")) { throw 'Build the game first.' }
dotnet publish Server -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:DebugType=none -o "$from\Host" -v q --nologo; if ($LASTEXITCODE) { throw 'The host did not build.' }
Copy-Item "$PWD\Art\Gorge\Koini-Farma.cmd" $from -Force
robocopy $from $To /MIR /NFL /NDL /NJH /NP | Select-String 'Files|Failed'; if ($LASTEXITCODE -ge 8) { throw "robocopy $LASTEXITCODE" }; exit 0
