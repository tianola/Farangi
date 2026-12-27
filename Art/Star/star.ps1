# Runs one method of the sample's editor script in Unity, waiting for its turn. .\Art\Star\star.ps1 Make|Look [-Styles 0,1,2]
param([string]$Method='Make',[string]$Styles='0,1,2',[string]$Pictures="$PWD\Artifacts\star\unity",[int]$Wait=120)
. .\Tools\Unity-Turn.ps1; Enter-UnityTurn "star $Method" $Wait
$log="$PWD\Artifacts\star-$Method.log"; $a=@('-batchmode','-quit','-projectPath',"`"$PWD\Client`"",'-logFile',"`"$log`"",'-executeMethod',"StorybookFarm.Star.StarBuild.$Method",'-starShots',"`"$Pictures`"",'-starStyles',$Styles)
try { $p=Start-Process (& .\Tools\Find-Unity.ps1) -PassThru -ArgumentList $a; $null=$p.Handle; $p.WaitForExit() } finally { Exit-UnityTurn }
Select-String -Path $log -Pattern 'error CS|Exception:|^\[Star\]|Shader error|at Storybook' | Select-Object -Unique -First 30 | ForEach-Object { $_.Line.Substring(0,[Math]::Min(300,$_.Line.Length)) }
exit $p.ExitCode
