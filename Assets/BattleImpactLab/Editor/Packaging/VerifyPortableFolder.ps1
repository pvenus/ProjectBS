param([string]$UnityData='C:/Program Files/Unity/Hub/Editor/6000.3.10f1/Editor/Data')
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$repo=Split-Path (Split-Path $root)
if(Test-Path (Join-Path $root 'Scripts/Core')){throw 'Broad Core folder remains'}
if(@(Get-ChildItem $root -Recurse -File | Where-Object {$_.Extension -in '.asmdef','.asmref'}).Count){throw 'Unexpected assembly definitions'}
$ids=@{}
foreach($file in Get-ChildItem $root -Recurse -File -Filter '*.meta'){
    $match=[regex]::Match((Get-Content -Raw -LiteralPath $file.FullName),'(?m)^guid: ([a-f0-9]{32})')
    if(!$match.Success){throw "Missing GUID: $($file.FullName)"}
    $id=$match.Groups[1].Value
    if($ids.ContainsKey($id)){throw "Duplicate GUID: $id"}
    $ids[$id]=$file.FullName
}
foreach($asset in Get-ChildItem $root -Recurse | Where-Object {$_.Extension -ne '.meta'}){
    if(!(Test-Path -LiteralPath ($asset.FullName+'.meta'))){throw "Missing .meta: $($asset.FullName)"}
}
foreach($asset in Get-ChildItem $root -Recurse -File | Where-Object {$_.Extension -in '.unity','.prefab','.asset'}){
    foreach($match in [regex]::Matches((Get-Content -Raw -LiteralPath $asset.FullName),'guid: ([a-f0-9]{32})')){
        $id=$match.Groups[1].Value
        if(!$ids.ContainsKey($id) -and $id -notmatch '^0{16}[ef]0{15}$' -and $id -ne ('0'*32)){throw "External GUID $id in $($asset.FullName)"}
    }
}
$sources=Get-ChildItem (Join-Path $root 'Scripts') -File -Recurse -Filter '*.cs'
foreach($file in $sources){
    if((Get-Content -Raw $file.FullName) -match 'using\s+(Character|Session|Skill|Party|Stat)[.;]|\b(GameSession|CharacterManager|BattleExtensionHooks)\b'){throw "Native dependency: $($file.FullName)"}
}
if(Test-Path (Join-Path $repo 'Assets/Scripts')){
    $leak=& rg -l 'BattleImpactLab|BattleExtensionHooks' (Join-Path $repo 'Assets/Scripts') -g '*.cs'
    if($leak){throw ('Native script leak: '+($leak -join ', '))}
}
$out=Join-Path ([IO.Path]::GetTempPath()) ('BattleImpactPortableCompile-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $out|Out-Null
$compiler='C:/Program Files/dotnet/sdk/8.0.300/Roslyn/bincore/csc.dll'
$refs=@('/nologo','/nostdlib+','/target:library')
$refs+='/reference:"'+$UnityData+'/NetStandard/ref/2.1.0/netstandard.dll"'
$refs+=Get-ChildItem ($UnityData+'/Managed/UnityEngine') -Filter '*.dll'|ForEach-Object {'/reference:"'+$_.FullName+'"'}
$refs+=$sources|ForEach-Object {'"'+$_.FullName+'"'}
$modes=@('Legacy')
$inputDll=Join-Path $repo 'Library/ScriptAssemblies/Unity.InputSystem.dll'
if(Test-Path $inputDll){$modes+=@('InputSystem','Both')}
foreach($mode in $modes){
    $argsList=@($refs)
    $defines=if($mode -eq 'Legacy'){'ENABLE_LEGACY_INPUT_MANAGER'}elseif($mode -eq 'InputSystem'){'ENABLE_INPUT_SYSTEM'}else{'ENABLE_INPUT_SYSTEM;ENABLE_LEGACY_INPUT_MANAGER'}
    if($mode -ne 'Legacy'){$argsList+='/reference:"'+$inputDll+'"'}
    $argsList+='/define:'+$defines
    $argsList+='/out:"'+(Join-Path $out ($mode+'.dll'))+'"'
    $rsp=Join-Path $out ($mode+'.rsp');Set-Content -LiteralPath $rsp -Value $argsList
    & dotnet $compiler ('@'+$rsp)
    if($LASTEXITCODE -ne 0){throw "Portable compile failed: $mode"}
    Write-Output "PASS: $mode compile using Unity API only"
}
Write-Output "PASS: unique $($ids.Count) GUIDs, .meta coverage, serialized closure, no asmdef/Core/native dependencies. Evidence: $out"
