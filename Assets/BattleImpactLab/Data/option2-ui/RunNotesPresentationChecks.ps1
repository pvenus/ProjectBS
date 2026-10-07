param([string]$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../../..')).Path)
$ErrorActionPreference = 'Stop'
$notesOutput = Join-Path ([IO.Path]::GetTempPath()) ('ApproachingNotesChecks-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $notesOutput | Out-Null
$compiler = 'C:/Program Files/dotnet/sdk/8.0.300/Roslyn/bincore/csc.dll'
$refs = 'C:/Program Files/dotnet/packs/Microsoft.NETCore.App.Ref/8.0.5/ref/net8.0'
if (-not (Test-Path -LiteralPath $compiler) -or -not (Test-Path -LiteralPath $refs)) { throw 'Existing .NET 8.0.300/8.0.5 runtime required; this runner does not install dependencies.' }
$argsList = @('/nologo','/nostdlib+','/target:exe','/define:ENABLE_LEGACY_INPUT_MANAGER',('/out:"'+$notesOutput+'/Checks.dll"'))
$argsList += Get-ChildItem -LiteralPath $refs -Filter '*.dll' | ForEach-Object { '/reference:"' + $_.FullName + '"' }
foreach ($source in @('Assets/BattleImpactLab/Scripts/CommandCombo/Contracts/LabContracts.cs','Assets/BattleImpactLab/Scripts/CommandCombo/Judgement/ComboCore.cs','Assets/BattleImpactLab/Scripts/CommandUI/ApproachingNotesView.cs','Assets/BattleImpactLab/Data/option2-ui/NotesPresentationChecks.cs.txt')) {
    $argsList += '"' + (Join-Path $ProjectRoot $source) + '"'
}
$response = Join-Path $notesOutput 'compile.rsp'
Set-Content -LiteralPath $response -Value $argsList
& dotnet $compiler ('@'+$response)
if ($LASTEXITCODE -ne 0) { throw 'Notes presentation source harness compile failed' }
'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.5"}}}' | Set-Content -LiteralPath (Join-Path $notesOutput 'Checks.runtimeconfig.json')
& dotnet (Join-Path $notesOutput 'Checks.dll')
if ($LASTEXITCODE -ne 0) { throw 'Notes presentation source checks failed' }
Write-Output ('Output: '+$notesOutput)
