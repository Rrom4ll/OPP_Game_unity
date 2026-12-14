param([string]$JavaProject = '')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
if ([string]::IsNullOrWhiteSpace($JavaProject)) { $JavaProject = Join-Path (Split-Path $projectRoot -Parent) 'OOP_Game' }
$sourceRoot = (Resolve-Path -LiteralPath $JavaProject).Path
$referenceRoot = Join-Path $projectRoot 'Temp/java-reference'
if (-not (Test-Path -LiteralPath (Join-Path $sourceRoot 'src/dungeon/game/Game.java'))) { throw 'Java source project not found.' }
New-Item -ItemType Directory -Path $referenceRoot -Force | Out-Null
foreach ($name in @('src','resources','test','docs','scripts')) {
    Copy-Item -LiteralPath (Join-Path $sourceRoot $name) -Destination $referenceRoot -Recurse -Force
}
Get-ChildItem -LiteralPath $sourceRoot -File | Where-Object {
    $_.Extension -in @('.vbs','.cmd','.bat','.ps1','.txt','.md')
} | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $referenceRoot -Force }
# All compilation, generated files and original-suite output stay in the copy.
& (Join-Path $referenceRoot 'Build.ps1') -VerifyAll
if ($LASTEXITCODE -ne 0) { throw 'Copied Java verification build failed.' }
& (Join-Path $PSScriptRoot 'Build-JavaBaselines.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Java baseline export failed.' }
& (Join-Path $PSScriptRoot 'Verify-OriginalJava.ps1') -JavaProject $sourceRoot
