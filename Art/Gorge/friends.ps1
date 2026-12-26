# Two copies of the built game live a day on one farm, through the real server on this computer.
param([string]$Pictures="$PWD\Artifacts\gorge-friends",[int]$Limit=560,[int]$Port=5291,[int]$Wait=120)
. .\Tools\Unity-Turn.ps1; Enter-UnityTurn 'friends' $Wait
$home_="$PWD\Artifacts\gorge-friends-run"; if (Test-Path $home_) { Remove-Item $home_ -Recurse -Force }; New-Item -ItemType Directory $home_ | Out-Null; $exe="$PWD\Artifacts\Farangi\Farangi.exe"
dotnet build Server -c Release -v q --nologo | Select-String ' error ' | Select-Object -First 5
$host_=Start-Process dotnet -PassThru -WindowStyle Hidden -RedirectStandardOutput "$home_\server.log" -RedirectStandardError "$home_\server-errors.log" -ArgumentList "`"$PWD\Server\bin\Release\net10.0\StorybookFarm.Server.dll`"",'--gorge','--urls',"http://127.0.0.1:$Port",'--Gorge:SavePath',"`"$home_\farms`""
try {
  $all=foreach ($who in 'Anna','Nikos') {
    $a=@('-gorgeFriend',$who,'-gorgeServer',"127.0.0.1:$Port",'-gorgeCode',"`"$home_\code.txt`"",'-gorgeSecret',("$who-only-for-this-check-").PadRight(40,'x'),'-gorgeSave',"`"$home_\$who.json`"",'-gorgePictures',"`"$Pictures\$who`"",'-logFile',"`"$home_\$who.log`"",'-screen-fullscreen','0','-screen-width','1280','-screen-height','720'); if ($who -eq 'Anna') { $a+='-gorgeFound' }
    $p=Start-Process $exe -PassThru -ArgumentList $a; $null=$p.Handle; $p }
  $end=(Get-Date).AddSeconds($Limit); foreach ($p in $all) { $left=[int]($end-(Get-Date)).TotalMilliseconds; if (-not $p.WaitForExit([Math]::Max(1,$left))) { Stop-Process -Id $p.Id; 'stopped, out of time' } else { "exit $($p.ExitCode)" } }
} finally { if (-not $host_.HasExited) { Stop-Process -Id $host_.Id }; Exit-UnityTurn }
foreach ($who in 'Anna','Nikos') { "--- $who"; Select-String -Path "$home_\$who.log" -Pattern '^\[Gorge\]|Exception|Error|at Storybook' | Where-Object { $_.Line -notmatch '^\[Gorge\] (slow|hears|nothing under)' } | Select-Object -First 80 | ForEach-Object { $_.Line.Substring(0,[Math]::Min(240,$_.Line.Length)) } }
'--- server'; Get-Content "$home_\server.log","$home_\server-errors.log" | Select-Object -First 20; Get-ChildItem "$home_\farms" | ForEach-Object { "$($_.Name) $($_.Length)" }
