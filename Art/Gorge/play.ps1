param([string]$Mode='-gorgeHands',[string]$Style='',[string]$Wish='',[int]$Days=1,[int]$Speed=4,[string]$Pictures='',[string]$Save="$PWD\Artifacts\gorge-play\farm.json",[int]$Limit=560,[int]$Width=1920,[int]$Height=1080,[switch]$Whole,[int]$Wait=120)
. .\Tools\Unity-Turn.ps1; Enter-UnityTurn "play $Mode $Style" $Wait
$log="$PWD\Artifacts\gorge-play.log"; New-Item -ItemType Directory -Force (Split-Path $Save) | Out-Null; Get-ChildItem (Split-Path $Save) -Filter "$([IO.Path]::GetFileName($Save))*" | Remove-Item
$a=@($Mode); if ($Style) { $a+=@($Style,'-gorgeDays',$Days,'-gorgeSpeed',$Speed) }; if ($Wish) { $a+=@('-gorgeWish',$Wish) }; $a+=@('-gorgeSave',"`"$Save`"",'-logFile',"`"$log`""); if (-not $Whole) { $a+=@('-screen-fullscreen','0','-screen-width',$Width,'-screen-height',$Height) }; if ($Pictures) { $a+=@('-gorgePictures',"`"$Pictures`"") }
try { $p=Start-Process "$PWD\Artifacts\Farangi\Farangi.exe" -PassThru -ArgumentList $a; $null=$p.Handle
if (-not $p.WaitForExit($Limit*1000)) { Stop-Process -Id $p.Id; "stopped after $Limit s" } else { "exit $($p.ExitCode)" } } finally { Exit-UnityTurn }
Select-String -Path $log -Pattern '^\[Gorge\]|Exception|Error|at Storybook' | Select-Object -First 200 | ForEach-Object { $_.Line.Substring(0,[Math]::Min(260,$_.Line.Length)) }
