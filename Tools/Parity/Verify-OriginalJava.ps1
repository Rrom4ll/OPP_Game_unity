param([string]$JavaProject = '')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$manifestPath = Join-Path $PSScriptRoot 'Fixtures/java-source-sha256.json'
if ([string]::IsNullOrWhiteSpace($JavaProject)) { $JavaProject = Join-Path (Split-Path $projectRoot -Parent) 'OOP_Game' }
if (-not (Test-Path -LiteralPath $manifestPath)) { throw 'Original pre-port manifest is unavailable.' }
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$failures = @()
foreach ($entry in $manifest) {
    $filePath = Join-Path $JavaProject $entry.Path
    if (-not (Test-Path -LiteralPath $filePath)) { $failures += ('Missing: ' + $entry.Path); continue }
    if ((Get-FileHash -LiteralPath $filePath -Algorithm SHA256).Hash -ne $entry.SHA256) {
        $failures += ('Changed: ' + $entry.Path)
    }
}
$currentFiles = @(Get-ChildItem -LiteralPath (Join-Path $JavaProject 'src'),(Join-Path $JavaProject 'resources') -Recurse -File)
if ($currentFiles.Count -ne $manifest.Count) { $failures += 'Source/resource file count changed.' }
if ($failures.Count -gt 0) { throw ($failures -join [Environment]::NewLine) }
Write-Output ('Original Java unchanged: all ' + $manifest.Count + ' source/resource SHA-256 hashes match the pre-port manifest.')
