param([ValidateSet('Make','Shots','Windows')][string]$Method='Make',[string]$Raw="$PWD\Artifacts\rim-source\Made",[string]$Kit="$PWD\Artifacts\gorge-source\Kit",[string]$Pictures="$PWD\Artifacts\gorge",[string]$Only='')
if (Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { $_.Path -like '*Editor*' }) { throw 'Close Unity first.' }
New-Item -ItemType Directory -Force $Pictures | Out-Null; $log="$PWD\Artifacts\gorge-$Method.log"
$a=@('-batchmode','-quit','-projectPath',"`"$PWD\Client`"",'-logFile',"`"$log`"",'-executeMethod',"StorybookFarm.Gorge.GorgeBuild.$Method",'-rimRaw',"`"$Raw`"",'-gorgeKit',"`"$Kit`""); if ($Method -ne 'Windows') { $a+=@('-gorgeShots',"`"$Pictures`"") }; if ($Only) { $a+=@('-gorgeOnly',$Only) }
$p=Start-Process (& .\Tools\Find-Unity.ps1) -PassThru -ArgumentList $a; $null=$p.Handle; $p.WaitForExit()
Select-String -Path $log -Pattern 'error CS|Exception:|^\[Gorge\]|^\[Rim\]|Shader error|Build Finished|at Storybook' | Select-Object -Unique -First 40 | ForEach-Object { $_.Line.Substring(0,[Math]::Min(300,$_.Line.Length)) }
exit $p.ExitCode
