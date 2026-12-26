# Builds the gorge and pictures it twice: as it is, and with the scans named in -Swap. Pictures go to Artifacts\texture-try\before and after.
param([Parameter(Mandatory)][string]$Swap,[string]$Only='',[int]$Wait=240)
. .\Tools\Unity-Turn.ps1; Enter-UnityTurn "gorge texture try" $Wait
$pictures="$PWD\Artifacts\texture-try"; New-Item -ItemType Directory -Force $pictures | Out-Null; $log="$PWD\Artifacts\gorge-Try.log"
$a=@('-batchmode','-quit','-projectPath',"`"$PWD\Client`"",'-logFile',"`"$log`"",'-executeMethod','StorybookFarm.Gorge.GorgeBuild.Try','-rimRaw',"`"$PWD\Artifacts\rim-source\Made`"",'-gorgeKit',"`"$PWD\Artifacts\gorge-source\Kit`"",'-gorgeShots',"`"$pictures`"",'-gorgeTry',"`"$Swap`""); if ($Only) { $a+=@('-gorgeOnly',$Only) }
try { $p=Start-Process (& .\Tools\Find-Unity.ps1) -PassThru -ArgumentList $a; $null=$p.Handle; $p.WaitForExit() } finally { Exit-UnityTurn }
Select-String -Path $log -Pattern 'error CS|Exception:|^\[Gorge\]|^\[Rim\]|Shader error|at Storybook' | Select-Object -Unique -First 40 | ForEach-Object { $_.Line.Substring(0,[Math]::Min(300,$_.Line.Length)) }
exit $p.ExitCode
