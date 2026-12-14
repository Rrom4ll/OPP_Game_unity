param([switch]$SkipCompilation)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$referencePath = Join-Path $projectRoot 'Temp/java-reference'
$parityPath = Join-Path $projectRoot 'Temp/parity'
$jarPath = Join-Path $referencePath 'game.jar'
$classesPath = Join-Path $parityPath 'classes'
$baselinePath = Join-Path $parityPath 'baselines'
New-Item -ItemType Directory -Path $classesPath,$baselinePath -Force | Out-Null
if (-not $SkipCompilation) {
    & javac --release 21 -encoding UTF-8 -cp $jarPath -d $classesPath (Join-Path $PSScriptRoot 'JavaReference.java')
    if ($LASTEXITCODE -ne 0) { throw 'Java reference harness compilation failed.' }
}
$classpath = $jarPath + [IO.Path]::PathSeparator + $classesPath
function Invoke-Reference([string]$OutputName, [string[]]$ReferenceArgs) {
    & java '-Djava.awt.headless=true' -cp $classpath JavaReference @ReferenceArgs |
        Set-Content -LiteralPath (Join-Path $baselinePath $OutputName) -Encoding utf8
    if ($LASTEXITCODE -ne 0) { throw ('Java reference failed: ' + $OutputName) }
}
Invoke-Reference 'rng.jsonl' @('--rng','true')
& java '-Djava.awt.headless=true' -cp $classpath JavaReference --catalogs true |
    Set-Content -LiteralPath (Join-Path $parityPath 'catalogs.json') -Encoding utf8
if ($LASTEXITCODE -ne 0) { throw 'Java catalog export failed.' }
$scenarioIds = @(& java '-Djava.awt.headless=true' -cp $classpath JavaReference --scenarios ids)
if ($LASTEXITCODE -ne 0) { throw 'Cannot enumerate Java scenarios.' }
$commandsPath = Join-Path $parityPath 'common-commands.txt'
@('W','A','W','D','S','OPEN','TAKE','I','0','M','0','SKILLS',
  'VIEW surge','LEARN surge','CAST surge','CAST brace','CAST arcane_spark',
  'R','R','CLOSE_RELOAD','B','N','H','G','Z','C','V',
  'I','1','0','I','2','0','I','3','0','R','R','CLOSE_RELOAD','V','H',
  'T','BUY 1','SELL 1','0','A','F','FUSE 1 2','0','D','W','W','W','S','A','W','D') |
    Set-Content -LiteralPath $commandsPath -Encoding utf8NoBOM
foreach ($scenarioId in $scenarioIds) {
    Invoke-Reference ('scenario-' + $scenarioId + '.jsonl') @('--scenario',$scenarioId,'--commands',$commandsPath,'--auto-rewards','true')
}
foreach ($className in @('VANGUARD','DUELIST','ARCANIST')) {
    foreach ($seedCode in @('42','K7MP4X9R','BAAAAAAAAAAA','-1')) {
        Invoke-Reference ('class-' + $className + '-' + $seedCode + '.jsonl') @('--class',$className,'--seed',$seedCode,'--commands',$commandsPath,'--auto-rewards','true')
    }
}
Write-Output ('Java baselines generated for ' + $scenarioIds.Count + ' scenarios, 12 class/seed combinations, and RNG vectors.')
