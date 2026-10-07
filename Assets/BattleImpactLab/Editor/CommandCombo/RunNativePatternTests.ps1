$ErrorActionPreference = 'Stop'
$testRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('BattleImpactNativePattern-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null
$prototypeRoot = Split-Path (Split-Path $PSScriptRoot)
Copy-Item -LiteralPath (Join-Path $prototypeRoot 'Scripts/CommandCombo/Contracts/LabContracts.cs') -Destination $testRoot
Copy-Item -LiteralPath (Join-Path $prototypeRoot 'Scripts/CommandCombo/Judgement/ComboCore.cs') -Destination $testRoot
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'NativeCommandPatternStaticTests.cs') -Destination $testRoot
Copy-Item -LiteralPath (Join-Path $prototypeRoot 'Scripts/CommandCombo/Contracts/NativeCommandPattern.cs') -Destination $testRoot
@'
namespace UnityEngine { public struct Vector2 {} public static class Mathf { public static float Max(float a, float b) => System.Math.Max(a,b); } }
'@ | Set-Content -LiteralPath (Join-Path $testRoot 'UnityStub.cs')
$dotnetRoot = Split-Path (Get-Command dotnet).Source
$compiler = Join-Path $dotnetRoot 'sdk/8.0.300/Roslyn/bincore/csc.dll'
$references = Join-Path $dotnetRoot 'packs/Microsoft.NETCore.App.Ref/8.0.5/ref/net8.0'
$compilerArgs = @('/nologo', '/target:exe', '/define:BATTLE_IMPACT_NATIVE_STATIC_TESTS', ('/out:' + (Join-Path $testRoot 'Tests.dll')))
$compilerArgs += Get-ChildItem -LiteralPath $references -Filter '*.dll' | ForEach-Object { '/reference:' + $_.FullName }
$compilerArgs += Get-ChildItem -LiteralPath $testRoot -Filter '*.cs' | ForEach-Object FullName
dotnet $compiler @compilerArgs
if ($LASTEXITCODE -ne 0) { throw 'Combo static harness compile failed.' }
'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.5"}}}' | Set-Content -LiteralPath (Join-Path $testRoot 'Tests.runtimeconfig.json')
dotnet (Join-Path $testRoot 'Tests.dll')
if ($LASTEXITCODE -ne 0) { throw 'Combo static harness failed.' }
Write-Output "Harness retained at $testRoot (standalone .NET; not Unity Import or Play Mode)."

