# The tests inside Unity (EditMode). The rules have their own: dotnet test Tests.
param([string]$Filter='',[int]$Wait=120)
. .\Tools\Unity-Turn.ps1; Enter-UnityTurn 'EditMode tests' $Wait
$r="$PWD\Artifacts\editmode-tests.xml"; $log="$PWD\Artifacts\editmode-tests.log"; New-Item -ItemType Directory -Force "$PWD\Artifacts" | Out-Null; Remove-Item $r -ErrorAction SilentlyContinue
$a=@('-batchmode','-projectPath',"`"$PWD\Client`"",'-runTests','-testPlatform','EditMode','-testResults',"`"$r`"",'-logFile',"`"$log`""); if ($Filter) { $a+=@('-testFilter',"`"$Filter`"") }
try { $p=Start-Process (& .\Tools\Find-Unity.ps1) -PassThru -ArgumentList $a; $null=$p.Handle; $p.WaitForExit() } finally { Exit-UnityTurn }
Select-String -Path $log -Pattern 'error CS' | Select-Object -Unique -First 20 | ForEach-Object Line
if (-not (Test-Path $r)) { "no results, exit $($p.ExitCode)"; exit 1 }
$x=([xml](Get-Content $r -Raw)).'test-run'; "total $($x.total) passed $($x.passed) failed $($x.failed)"; Select-Xml -Path $r -XPath "//test-case[@result='Failed']" | ForEach-Object { $_.Node.fullname; $_.Node.failure.message.InnerText }
exit $p.ExitCode
