param([ValidateSet('Make','MakeLevel','Shots','Windows')][string]$Method='Make',[string]$Raw="$PWD\Artifacts\rim-source\Made",[string]$Kit="$PWD\Artifacts\gorge-source\Kit",[string]$Pictures="$PWD\Artifacts\gorge",[string]$Only='',[string]$Level='',[int]$Wait=120)
if ($Method -eq 'MakeLevel' -and -not $Level) { throw 'Say which one: -Level rave' }
. .\Tools\Unity-Turn.ps1; Enter-UnityTurn "gorge $Method $Level" $Wait
New-Item -ItemType Directory -Force $Pictures | Out-Null; $log="$PWD\Artifacts\gorge-$Method.log"
$a=@('-batchmode','-quit','-projectPath',"`"$PWD\Client`"",'-logFile',"`"$log`"",'-executeMethod',"StorybookFarm.Gorge.GorgeBuild.$Method",'-rimRaw',"`"$Raw`"",'-gorgeKit',"`"$Kit`""); if ($Method -ne 'Windows') { $a+=@('-gorgeShots',"`"$Pictures`"") }; if ($Only) { $a+=@('-gorgeOnly',$Only) }; if ($Level) { $a+=@('-gorgeLevel',$Level) }
try { $p=Start-Process (& .\Tools\Find-Unity.ps1) -PassThru -ArgumentList $a; $null=$p.Handle; $p.WaitForExit() } finally { Exit-UnityTurn }
Select-String -Path $log -Pattern 'error CS|Exception:|^\[Gorge\]|^\[Rim\]|Shader error|Build Finished|at Storybook' | Select-Object -Unique -First 40 | ForEach-Object { $_.Line.Substring(0,[Math]::Min(300,$_.Line.Length)) }
exit $p.ExitCode
