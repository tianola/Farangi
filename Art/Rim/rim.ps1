param([ValidateSet('Make','Look','Windows')][string]$Method='Make',[string]$Raw="$PWD\Artifacts\rim-source\Made",[string]$Pictures="$PWD\Artifacts\rim",[switch]$Clean)
. .\Tools\Unity-Turn.ps1; Enter-UnityTurn "rim $Method"
New-Item -ItemType Directory -Force $Pictures | Out-Null; $log="$PWD\Artifacts\rim-$Method.log"
$a=@('-batchmode','-quit','-projectPath',"`"$PWD\Client`"",'-logFile',"`"$log`"",'-executeMethod',"StorybookFarm.Rim.RimBuild.$Method",'-rimRaw',"`"$Raw`""); if ($Method -ne 'Windows') { $a+=@('-rimShots',"`"$Pictures`"") }
if ($Clean) { $a+='-rimClean' }
try { $p=Start-Process (& .\Tools\Find-Unity.ps1) -PassThru -ArgumentList $a; $null=$p.Handle; $p.WaitForExit() } finally { Exit-UnityTurn }
Select-String -Path $log -Pattern 'error CS|Exception:|^\[Rim\]|Shader error|Build Finished' | Select-Object -Unique -First 40 | ForEach-Object { $_.Line.Substring(0,[Math]::Min(300,$_.Line.Length)) }
exit $p.ExitCode
