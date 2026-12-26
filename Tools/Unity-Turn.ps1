# One Unity at a time on this computer, for every worktree of the repository. Dot-source it and call Enter-UnityTurn before starting Unity or the built game.
# The turn is an open file: Windows closes it when the program that opened it ends, so nobody can leave it locked. Tickets only keep the order.
# In a console that stays open the program does not end with the script: put the work in try { } finally { Exit-UnityTurn }.
# Tools\Unity-Turn.ps1 -Show says who has the turn and who waits.
param([switch]$Show)
$script:TurnFolder = Join-Path (Resolve-Path (& git -C $PSScriptRoot rev-parse --path-format=absolute --git-common-dir)).Path 'unity-queue'
New-Item -ItemType Directory -Force $script:TurnFolder | Out-Null

function Get-UnityTickets {
    foreach ($f in Get-ChildItem $script:TurnFolder -Filter '*.ticket' | Sort-Object Name) {
        $id = [int]($f.BaseName -split '-')[1]; $p = Get-Process -Id $id -ErrorAction SilentlyContinue
        # A ticket whose script is gone, or whose number now belongs to a younger program, counts no more.
        if ($null -eq $p -or $p.StartTime -gt $f.CreationTime) { Remove-Item $f.FullName -ErrorAction SilentlyContinue; continue }
        $f
    }
}
# An editor that somebody opened by hand does not stand in the queue, but it is a Unity too.
function Get-UnityEditors { Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { $_.Path -like '*\Editor\Unity.exe' } }

function Enter-UnityTurn([string]$What = 'Unity', [int]$Minutes = 120) {
    if ($script:Turn) { return }
    # What an earlier script left behind in this same console: nobody waits for themselves.
    if ($global:UnityTurnLeft) { $global:UnityTurnLeft.Dispose(); $global:UnityTurnLeft = $null }; Remove-Item (Join-Path $script:TurnFolder "*-$PID.ticket") -ErrorAction SilentlyContinue
    $ticket = Join-Path $script:TurnFolder ('{0:D19}-{1}.ticket' -f [DateTime]::UtcNow.Ticks, $PID)
    [IO.File]::WriteAllText($ticket, "$What, $PWD, since $(Get-Date -Format 'HH:mm')"); $end = (Get-Date).AddMinutes($Minutes); $said = ''
    while ($true) {
        $before = @(Get-UnityTickets | Where-Object { $_.FullName -lt $ticket }); $open = @(Get-UnityEditors); $why = ''
        if ($before.Count) { $why = "waiting for $($before.Count) before: " + (Get-Content $before[0].FullName -ErrorAction SilentlyContinue) }
        elseif ($open.Count) { $why = "waiting for the Unity that is open (process $($open[0].Id))" }
        else { try { $script:Turn = [IO.File]::Open((Join-Path $script:TurnFolder 'turn.lock'), 'OpenOrCreate', 'ReadWrite', 'None') } catch [IO.IOException] { $why = 'waiting for the turn to be given back' } }
        if ($script:Turn) { $script:Ticket = $ticket; $global:UnityTurnLeft = $script:Turn; if ($said) { Write-Host "[turn] $(Get-Date -Format 'HH:mm') $What begins" }; return }
        if ($why -ne $said) { Write-Host "[turn] $(Get-Date -Format 'HH:mm') $why"; $said = $why }
        if ((Get-Date) -gt $end) { Remove-Item $ticket -ErrorAction SilentlyContinue; throw "No turn within $Minutes minutes: $why" }
        Start-Sleep -Seconds 3
    }
}
function Exit-UnityTurn { if ($script:Turn) { $script:Turn.Dispose(); $script:Turn = $null; $global:UnityTurnLeft = $null; Remove-Item $script:Ticket -ErrorAction SilentlyContinue } }

if ($Show) { $all = @(Get-UnityTickets); if (-not $all.Count) { 'nobody' }; $n = 0; foreach ($t in $all) { "$(if ($n++) { 'waits' } else { 'has it' }): $(Get-Content $t.FullName)" }; foreach ($u in Get-UnityEditors) { "a Unity runs: process $($u.Id)" } }
