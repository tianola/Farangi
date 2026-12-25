param([ValidateSet('Make','Look','Windows')][string]$Method='Make',[string]$Raw="$PWD\Artifacts\rim-source\Made",[string]$Pictures="$PWD\Artifacts\rim",[switch]$Clean)
if (Get-Process Unity -ErrorAction SilentlyContinue | Where-Object { $_.Path -like '*Editor*' }) { throw 'Close Unity first.' }
New-Item -ItemType Directory -Force $Pictures | Out-Null; $log="$PWD\Artifacts\rim-$Method.log"
$a=@('-batchmode','-quit','-projectPath',"`"$PWD\Client`"",'-logFile',"`"$log`"",'-executeMethod',"StorybookFarm.Rim.RimBuild.$Method",'-rimRaw',"`"$Raw`""); if ($Method -ne 'Windows') { $a+=@('-rimShots',"`"$Pictures`"") }
if ($Clean) { $a+='-rimClean' }
$p=Start-Process (& .\Tools\Find-Unity.ps1) -PassThru -ArgumentList $a; $null=$p.Handle; $p.WaitForExit()
Select-String -Path $log -Pattern 'error CS|Exception:|^\[Rim\]|Shader error|Build Finished' | Select-Object -Unique -First 40 | ForEach-Object { $_.Line.Substring(0,[Math]::Min(300,$_.Line.Length)) }
exit $p.ExitCode
