# Rebuild the server and the Windows player from the current source, then launch the game with the normal launcher.
# If the Unity editor has the project open it cannot build in the background; the last build is launched instead.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$unity = & (Join-Path $root 'Tools\Find-Unity.ps1')
$log = Join-Path $root 'LocalData\fresh-build.log'
New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null

# The server outlives the game window and holds its DLL, so a leftover one would keep running old rules.
# Only the server this launcher recorded is stopped, and only while no game window is open.
$serverBin = Join-Path $root 'Server\bin\Release\'
$statePath = Join-Path $root 'LocalData\server-process.json'
if ((Test-Path $statePath) -and -not (Get-Process StorybookFarm -ErrorAction SilentlyContinue)) {
    $saved = Get-Content $statePath -Raw | ConvertFrom-Json
    $old = Get-CimInstance Win32_Process -Filter "ProcessId = $([int]$saved.pid)"
    if ($old -and $old.CommandLine -and $old.CommandLine.Contains($serverBin) -and
        $old.CreationDate.ToUniversalTime().ToString('o') -eq $saved.startedUtc) {
        Write-Host 'Stopping the server left over from the last game...'
        Stop-Process -Id $old.ProcessId -Force
        Wait-Process -Id $old.ProcessId -Timeout 10 -ErrorAction SilentlyContinue
    }
}
Write-Host 'Building the server...'
& dotnet build (Join-Path $root 'Server') -c Release --nologo -v q
if ($LASTEXITCODE -ne 0) { Write-Host 'Server build failed; the last server build will run. Close any open game and try again.' }

$editorOpen = @(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -notmatch '-batchmode' }).Count -gt 0
if ($editorOpen) {
    Write-Host 'Unity editor is open: launching the last build. Close the editor to get a fresh one.'
} elseif (-not $unity) {
    Write-Host 'The Unity version in Client\ProjectSettings\ProjectVersion.txt is not installed: launching the last build.'
} else {
    Write-Host 'Building the fresh player (about a minute)...'
    $p = Start-Process $unity -ArgumentList '-batchmode','-nographics','-quit','-projectPath',"`"$root\Client`"",'-executeMethod','StorybookFarm.EditorBuild.StorybookBuild.BuildWindows','-logFile',"`"$log`"" -Wait -PassThru
    if ($p.ExitCode -ne 0) { Write-Host "Build failed (exit $($p.ExitCode)); see $log. Launching the last build." }
}
& (Join-Path $root 'Play-StorybookFarm.cmd')
