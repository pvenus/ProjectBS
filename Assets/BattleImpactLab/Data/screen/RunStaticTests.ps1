$ErrorActionPreference = 'Stop'
$screenTestRoot = Join-Path ([IO.Path]::GetTempPath()) ('BattleImpactScreen-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $screenTestRoot | Out-Null
$prototypeRoot = Split-Path (Split-Path $PSScriptRoot)
$screenSources = @('Scripts/ScreenEffects/NativeCameraEffect.cs','Scripts/ScreenEffects/NativeCameraBaselineReset.cs','Scripts/ScreenEffects/NativeEffectOptions.cs','Scripts/ScreenEffects/Presentation/NativeScreenPresentation.cs','Scripts/ScreenEffects/Presentation/NativeScreenFlashEffect.cs','Scripts/Coordination/NativePresentationEvents.cs')
foreach ($screenSource in $screenSources) { Copy-Item -LiteralPath (Join-Path $prototypeRoot $screenSource) -Destination $screenTestRoot }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ScreenStaticHarness.cs.txt') -Destination (Join-Path $screenTestRoot 'ScreenStaticHarness.cs')
$dotnetRoot = Split-Path (Get-Command dotnet).Source
$compiler = Join-Path $dotnetRoot 'sdk/8.0.300/Roslyn/bincore/csc.dll'
$references = Join-Path $dotnetRoot 'packs/Microsoft.NETCore.App.Ref/8.0.5/ref/net8.0'
$compilerArgs = @('/nologo','/target:exe',('/out:' + (Join-Path $screenTestRoot 'Tests.dll')))
$compilerArgs += Get-ChildItem -LiteralPath $references -Filter '*.dll' | ForEach-Object { '/reference:' + $_.FullName }
$compilerArgs += Get-ChildItem -LiteralPath $screenTestRoot -Filter '*.cs' | ForEach-Object FullName
dotnet $compiler @compilerArgs
if ($LASTEXITCODE -ne 0) { throw 'Screen static harness compile failed.' }
'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.5"}}}' | Set-Content -LiteralPath (Join-Path $screenTestRoot 'Tests.runtimeconfig.json')
dotnet (Join-Path $screenTestRoot 'Tests.dll')
if ($LASTEXITCODE -ne 0) { throw 'Screen static harness failed.' }
Write-Output "Harness retained at $screenTestRoot (stubbed Unity lifecycle/math; not Unity Import or Play Mode)."
