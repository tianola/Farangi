param([string]$Mode='-rimBot',[string]$Pictures='',[int]$Limit=300,[int]$Width=1920,[int]$Height=1080,[switch]$Whole)
$log="$PWD\Artifacts\rim-play.log"; $a=@($Mode,'-logFile',"`"$log`""); if (-not $Whole) { $a+=@('-screen-fullscreen','0','-screen-width',$Width,'-screen-height',$Height) }; if ($Pictures) { $a+=@('-rimPictures',"`"$Pictures`"") }
$p=Start-Process "$PWD\Artifacts\Gonia\Gonia.exe" -PassThru -ArgumentList $a; $null=$p.Handle
if (-not $p.WaitForExit($Limit*1000)) { Stop-Process -Id $p.Id; "stopped after $Limit s" } else { "exit $($p.ExitCode)" }
Select-String -Path $log -Pattern '^\[Rim\]|Exception|Error|at Storybook' | Select-Object -First 60 | ForEach-Object { $_.Line.Substring(0,[Math]::Min(260,$_.Line.Length)) }
