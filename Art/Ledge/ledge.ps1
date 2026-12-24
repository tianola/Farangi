param([ValidateSet('Make','Look','Windows')][string]$Method='Make',[string]$Pictures="$PWD\Artifacts\ledge",[switch]$Quick)
if (Get-Process Unity -ErrorAction SilentlyContinue) { throw 'Close Unity first.' }
New-Item -ItemType Directory -Force $Pictures | Out-Null; $log="$PWD\Artifacts\ledge-$Method.log"
$a=@('-batchmode','-quit','-projectPath',"`"$PWD\Client`"",'-logFile',"`"$log`"",'-executeMethod',"StorybookFarm.Ledge.LedgeBuild.$Method",'-ledgeShots',"`"$Pictures`"")
if ($Quick) { $a+='-ledgeQuick' }
$p=Start-Process (& .\Tools\Find-Unity.ps1) -PassThru -ArgumentList $a; $null=$p.Handle; $p.WaitForExit()
Select-String -Path $log -Pattern 'error CS|Exception:|^\[Ledge\]|Shader error|Build Finished' | Select-Object -Unique -First 40 | ForEach-Object Line
exit $p.ExitCode
