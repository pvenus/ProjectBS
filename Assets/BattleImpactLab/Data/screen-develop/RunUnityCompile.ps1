$ErrorActionPreference = 'Stop'
# API/type verification against actual installed Unity assemblies. No Editor run.
$prototypeRoot = Split-Path (Split-Path $PSScriptRoot)
$unityData = 'C:/Program Files/Unity/Hub/Editor/6000.3.10f1/Editor/Data'
$compiler = 'C:/Program Files/dotnet/sdk/8.0.300/Roslyn/bincore/csc.dll'
$screenCompileRoot = Join-Path ([IO.Path]::GetTempPath()) ('BattleImpactScreenCompile-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $screenCompileRoot | Out-Null
$screenSources = @('Scripts/ScreenEffects/NativeCameraEffect.cs','Scripts/ScreenEffects/NativeCameraBaselineReset.cs','Scripts/ScreenEffects/NativeEffectOptions.cs','Scripts/ScreenEffects/NativeParticleEffect.cs','Scripts/ScreenEffects/Presentation/NativeScreenPresentation.cs','Scripts/ScreenEffects/Presentation/NativeScreenFlashEffect.cs','Scripts/Coordination/NativePresentationEvents.cs')
$screenArgs = @('/nologo','/nostdlib+','/target:library',('/out:"' + $screenCompileRoot + '/Screen.dll"'))
$screenArgs += '/reference:"' + $unityData + '/NetStandard/ref/2.1.0/netstandard.dll"'
$screenArgs += Get-ChildItem ($unityData + '/Managed/UnityEngine') -Filter '*.dll' | ForEach-Object { '/reference:"' + $_.FullName + '"' }
$screenArgs += $screenSources | ForEach-Object { '"' + (Join-Path $prototypeRoot $_) + '"' }
$screenResponse = Join-Path $screenCompileRoot 'screen.rsp'
Set-Content -LiteralPath $screenResponse -Value $screenArgs
dotnet $compiler ('@' + $screenResponse)
if ($LASTEXITCODE -ne 0) { throw 'Screen Unity API compile failed.' }
Write-Output 'PASS: screen modules, legacy options/particles and shared bus against actual Unity/netstandard2.1 APIs.'
$nativeResponse = Get-ChildItem 'Library/Bee/artifacts' -Recurse -Filter 'Assembly-CSharp.rsp' | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($null -eq $nativeResponse) { throw 'Unity runtime response file required for whole-runtime static compile.' }
$nativeArgs = Get-Content $nativeResponse.FullName | Where-Object { $_ -notmatch '^[-/](out:|refout:|analyzer:|additionalfile:)' }
$nativeArgs += '-out:"' + $screenCompileRoot + '/Assembly-CSharp.dll"'
foreach ($source in Get-ChildItem (Join-Path $prototypeRoot 'Scripts') -Recurse -Filter '*.cs') {
    if (-not ($nativeArgs -match [regex]::Escape($source.Name))) { $nativeArgs += '"' + $source.FullName + '"' }
}
$nativePath = Join-Path $screenCompileRoot 'native.rsp'
Set-Content -LiteralPath $nativePath -Value $nativeArgs
dotnet $compiler ('@' + $nativePath) > (Join-Path $screenCompileRoot 'native.log') 2>&1
if ($LASTEXITCODE -ne 0) { Get-Content (Join-Path $screenCompileRoot 'native.log') | Select-String 'error'; throw 'Whole-runtime static compile failed.' }
Write-Output 'PASS: actual whole-runtime Assembly-CSharp source/reference compile with currently present prototype sources.'
Write-Output "Output: $screenCompileRoot; Unity Import/Inspector/Play Mode unverified."
