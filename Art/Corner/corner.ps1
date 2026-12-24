param([string]$Only='',[switch]$Phone,[string]$Looks='')
if (Get-Process Unity -ErrorAction SilentlyContinue) { 'Unity is running; not starting'; exit 3 }
$t=Get-Date; $log="$PWD\Artifacts\corner.log"; $out="$PWD\Artifacts\corner"
$a=@('-batchmode','-quit','-projectPath',"`"$PWD\Client`"",'-executeMethod','StorybookFarm.EditorBuild.CornerReview.Shoot','-cornerShots',"`"$out`"",'-logFile',"`"$log`""); if ($Only) { $a+=@('-cornerOnly',"`"$Only`"") }
if ($Looks) { $a+=@('-cornerLooks',"`"$Looks`"") }
if ($Phone) { $a+='-cornerPhone' }
$p=Start-Process (& .\Tools\Find-Unity.ps1) -PassThru -ArgumentList $a; $null=$p.Handle; $p.WaitForExit()
"exit $($p.ExitCode) after $([int]((Get-Date)-$t).TotalSeconds)s"
Select-String -Path $log -Pattern 'error CS|Exception|^\[Corner\]' | Select-Object -First 24 | ForEach-Object { $_.Line }
