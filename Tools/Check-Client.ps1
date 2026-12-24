# Client checks that need no Unity licence, so CI can run them on every push.
# A missing or duplicate .meta gives an asset a new identity, and references to it break without an error.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$files = @(git -C $root ls-files --cached --others --exclude-standard -- Client/Assets | Where-Object { Test-Path -LiteralPath (Join-Path $root $_) })
$known = [Collections.Generic.HashSet[string]]::new([string[]]$files)
$folders = [Collections.Generic.HashSet[string]]::new()
$problems = [Collections.Generic.List[string]]::new()
$owners = @{}

foreach ($file in $files) {
    $parent = $file.Substring(0, $file.LastIndexOf('/'))
    while ($parent -ne 'Client/Assets' -and $folders.Add($parent)) { $parent = $parent.Substring(0, $parent.LastIndexOf('/')) }
}
foreach ($file in $files) {
    if (-not $file.EndsWith('.meta')) {
        if (-not $known.Contains("$file.meta")) { $problems.Add("No .meta file: $file") }
        continue
    }
    $asset = $file.Substring(0, $file.Length - 5)
    if (-not $known.Contains($asset) -and -not $folders.Contains($asset)) { $problems.Add("The .meta has no asset: $file") }
    $guid = [regex]::Match([IO.File]::ReadAllText((Join-Path $root $file)), '(?m)^guid: (\w+)').Groups[1].Value
    if ($owners.ContainsKey($guid)) { $problems.Add("Same guid in $file and $($owners[$guid])") } else { $owners[$guid] = $file }
}
foreach ($folder in $folders) { if (-not $known.Contains("$folder.meta")) { $problems.Add("No .meta file for folder: $folder") } }
if ([IO.File]::ReadAllText((Join-Path $root 'Client/Packages/manifest.json')) -match '"file:([A-Za-z]:|/)') {
    $problems.Add('Client/Packages/manifest.json points at a folder that exists on one computer only.')
}

if ($problems.Count) { $problems | ForEach-Object { Write-Host $_ }; exit 1 }
Write-Host "Client assets: $($files.Count) files checked."
