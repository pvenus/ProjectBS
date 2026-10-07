$ErrorActionPreference = 'Stop'
$packageRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$component = Get-Content -LiteralPath (Join-Path $packageRoot 'Scripts/AttackPresentation/NativeComboAttackPresentation.cs') -Raw
$feedback = Get-Content -LiteralPath (Join-Path $packageRoot 'Scripts/HitFeedback/SharpContactFeedback.cs') -Raw
$lease = Get-Content -LiteralPath (Join-Path $packageRoot 'Scripts/AttackPresentation/Poses/NativeSpritePoseLease.cs') -Raw
function Method-Body([string]$source, [string]$signature) {
    $start = $source.IndexOf($signature)
    if ($start -lt 0) { throw ('Missing method: ' + $signature) }
    $brace = $source.IndexOf('{', $start)
    $depth = 0
    for ($cursor = $brace; $cursor -lt $source.Length; $cursor++) {
        if ($source[$cursor] -eq '{') { $depth++ }
        if ($source[$cursor] -eq '}') { $depth--; if ($depth -eq 0) { return $source.Substring($start, $cursor - $start + 1) } }
    }
    throw ('Unterminated method: ' + $signature)
}
if (($component + $feedback) -match 'using\s+(Character|Party|Skill|Session|Stat)\s*;|CharacterManager|AnimationMono|MovementMono|Mouse3CrowdControlPolicy|GameSession|Assets/Scripts') { throw 'ProjectBS dependency reintroduced.' }
$damage = Method-Body $component 'void Damaged(NativeDamageCue cue)'
if ($damage -match 'poses\.Add|Lease\.Begin|forceRenderingOff|\.enabled\s*=') { throw 'Victim renderer ownership violated.' }
if ($damage -notmatch 'actor\.Stagger\(hold, cue\.At\)' -or $damage -notmatch 'actor\.IsBoss') { throw 'Host stagger/boss boundary missing.' }
$committed = Method-Body $component 'void Committed(NativeAttackCue cue)'
if ($committed.IndexOf('poses[i].Lease.Clear()') -lt 0 -or $committed.IndexOf('poses[i].Lease.Clear()') -gt $committed.IndexOf('if (replacePose)')) { throw 'Next commit must clear a prior lease before testing new slot availability.' }
if ($committed -notmatch 'existing\.Committed\) return;' -or $committed -notmatch 'if \(MoveOnCommandCommit\) BeginCommandMotion') { throw 'Actual commit/dedup movement contract missing.' }
$physics = Method-Body $component 'void FixedUpdate()'
if ($physics -notmatch 'motion\.Actor\.SweepMove\(requested\)' -or $physics -notmatch 'Vector2\.Dot\(applied' -or $physics -notmatch 'motion\.Actor\.ExternalMovementActive') { throw 'Host collision/actual displacement/external motion boundary missing.' }
if ($lease -match '(originals\[[^\]]+\]|renderer)\.enabled\s*=') { throw 'Pose lease must never write original renderer enabled.' }
$begin = Method-Body $lease 'public bool Begin(Transform visualRoot, AnimationClip clip, float normalized)'
if ($begin.IndexOf('HasVisibleProxy()') -lt 0 -or $begin.IndexOf('HideOriginals()') -lt $begin.IndexOf('HasVisibleProxy()')) { throw 'Proxy visibility must be validated before hiding the source.' }
$completed = Method-Body $component 'void Completed(double at)'
if ($completed -match 'BeginCommandMotion|Committed\(|Emit\(') { throw 'Completion must not fabricate another attack.' }
if ($feedback -notmatch 'GetComponentInParent<BattleActorBridge>' -or $feedback -notmatch '!attacker\.IsPlayer' -or $feedback -match 'character\.seojin\.') { throw 'Hit feedback host identity is not portable.' }
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('PortableAttackChecks-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'PortableAttackChecks.cs.txt') -Destination (Join-Path $testRoot 'Checks.cs')
Copy-Item -LiteralPath (Join-Path $packageRoot 'Scripts/AttackPresentation/Poses/NativeCommandMotionPolicy.cs') -Destination $testRoot
Copy-Item -LiteralPath (Join-Path $packageRoot 'Scripts/AttackPresentation/Poses/NativeAttackPoseSelection.cs') -Destination $testRoot
$dotnetRoot = Split-Path (Get-Command dotnet).Source
$compiler = Join-Path $dotnetRoot 'sdk/8.0.300/Roslyn/bincore/csc.dll'
$references = Join-Path $dotnetRoot 'packs/Microsoft.NETCore.App.Ref/8.0.5/ref/net8.0'
$compilerArgs = @('/nologo', '/target:exe', ('/out:' + (Join-Path $testRoot 'Tests.dll')))
$compilerArgs += Get-ChildItem -LiteralPath $references -Filter '*.dll' | ForEach-Object { '/reference:' + $_.FullName }
$compilerArgs += Get-ChildItem -LiteralPath $testRoot -Filter '*.cs' | ForEach-Object FullName
dotnet $compiler @compilerArgs
if ($LASTEXITCODE -ne 0) { throw 'Portable attack policy compile failed.' }
'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.5"}}}' | Set-Content -LiteralPath (Join-Path $testRoot 'Tests.runtimeconfig.json')
dotnet (Join-Path $testRoot 'Tests.dll')
if ($LASTEXITCODE -ne 0) { throw 'Portable attack policy checks failed.' }
Write-Output 'PASS: portable dependency / host movement and reaction boundary / commit receipt / victim ownership / transactional pose guards.'
Write-Output ('Evidence: ' + $testRoot + '; no Unity Import or Play Mode proof.')
