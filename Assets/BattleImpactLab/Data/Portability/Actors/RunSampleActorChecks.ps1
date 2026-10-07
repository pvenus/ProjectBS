param([string]$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../../../..')).Path)
$ErrorActionPreference = 'Stop'
$labRoot = Join-Path $ProjectRoot 'Assets/BattleImpactLab'
$unityData = 'C:/Program Files/Unity/Hub/Editor/6000.3.10f1/Editor/Data'
$compiler = 'C:/Program Files/dotnet/sdk/8.0.300/Roslyn/bincore/csc.dll'
$evidenceRoot = Join-Path ([IO.Path]::GetTempPath()) ('PortableSampleActors-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $evidenceRoot | Out-Null
$sourcePaths = @(
    'Scripts/Samples/SpriteBattleActor.cs', 'Scripts/Samples/SampleCombatBridge.cs',
    'Scripts/Adapters/BattleActorBridge.cs', 'Scripts/Adapters/BattleCombatBridge.cs',
    'Scripts/Coordination/NativePresentationEvents.cs',
    'Scripts/CommandCombo/Contracts/LabContracts.cs', 'Scripts/ActorMotion/SideDepthPolicy.cs'
) | ForEach-Object { Join-Path $labRoot $_ }
$common = @('/nologo', '/nostdlib+', '/target:library')
$common += '/reference:"' + $unityData + '/NetStandard/ref/2.1.0/netstandard.dll"'
$common += Get-ChildItem ($unityData + '/Managed/UnityEngine') -Filter '*.dll' | ForEach-Object { '/reference:"' + $_.FullName + '"' }
$common += $sourcePaths | ForEach-Object { '"' + $_ + '"' }
foreach($mode in @('Legacy', 'InputSystem', 'Both')) {
    $argsList = @($common)
    $defines = 'UNITY_EDITOR;'
    if ($mode -eq 'Legacy' -or $mode -eq 'Both') { $defines += 'ENABLE_LEGACY_INPUT_MANAGER;' }
    if ($mode -eq 'InputSystem' -or $mode -eq 'Both') {
        $defines += 'ENABLE_INPUT_SYSTEM;'
        $argsList += '/reference:"' + (Join-Path $ProjectRoot 'Library/ScriptAssemblies/Unity.InputSystem.dll') + '"'
    }
    $argsList += '/define:' + $defines
    $argsList += '/out:"' + (Join-Path $evidenceRoot ($mode + '.dll')) + '"'
    $response = Join-Path $evidenceRoot ($mode + '.rsp')
    Set-Content -LiteralPath $response -Value $argsList
    & dotnet $compiler ('@' + $response) > (Join-Path $evidenceRoot ($mode + '.log')) 2>&1
    if ($LASTEXITCODE -ne 0) { Get-Content (Join-Path $evidenceRoot ($mode + '.log')); throw "$mode compile failed" }
    Write-Output "PASS: $mode sample actor/backend compile with Unity API references only"
}
$actorSource = Get-Content -Raw $sourcePaths[0]
$bridgeSource = Get-Content -Raw $sourcePaths[1]
if (($actorSource + $bridgeSource) -match 'using (Character|Session|Skill|Party|Battle|UnityEngine.EventSystems)[.;]') { throw 'Native game dependency leaked into the sample' }
if ($actorSource -match '\.enabled\s*=' -or $actorSource -match 'forceRenderingOff\s*=') { throw 'Sample actor must not hide a renderer on hits' }
if ($bridgeSource -match '\bvoid\s+(Update|FixedUpdate|LateUpdate)\s*\(' -or $bridgeSource -match 'Time\.(deltaTime|time)\b') { throw 'Sample backend acquired a separate combat clock' }
if ($bridgeSource -notmatch 'Math\.Abs\(request\.At - now\)' -or $bridgeSource -notmatch 'commandReceipts.Contains' -or $actorSource -notmatch 'damageReceipts.Add') { throw 'Clock and receipt admission guards missing' }
Write-Output 'PASS: source ownership guards (dependencies, renderer visibility, coordinator clock, dedup)'
Write-Output ('Evidence: ' + $evidenceRoot + '; Unity Import/Play Mode/collision/physical input remain unverified.')
