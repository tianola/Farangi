# Prints the path of the Unity editor this project was last saved with, or nothing if it is not installed.
# UNITY_EDITOR overrides the search.
$version = (Select-String -LiteralPath (Join-Path $PSScriptRoot '..\Client\ProjectSettings\ProjectVersion.txt') -Pattern '^m_EditorVersion: (\S+)').Matches[0].Groups[1].Value
$folders = @('G:\Unity\Editors', (Join-Path $env:ProgramFiles 'Unity\Hub\Editor'))
@($env:UNITY_EDITOR) + @($folders | ForEach-Object { Join-Path $_ "$version\Editor\Unity.exe" }) |
    Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
