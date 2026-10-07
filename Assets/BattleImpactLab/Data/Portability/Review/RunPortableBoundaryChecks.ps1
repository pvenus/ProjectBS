param([string]$LabRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path)
$ErrorActionPreference = 'Stop'
$labPath = (Resolve-Path -LiteralPath $LabRoot).Path
$metas = Get-ChildItem -LiteralPath $labPath -Recurse -File -Filter '*.meta'
$byGuid = @{}
foreach ($meta in $metas) {
    $source = Get-Content -Raw -LiteralPath $meta.FullName
    if ($source -notmatch '(?m)^guid: ([0-9a-f]{32})\r?$') { throw "Missing GUID: $($meta.FullName)" }
    $assetGuid = $Matches[1]
    if ($byGuid.ContainsKey($assetGuid)) { throw "Duplicate GUID: $assetGuid; $($byGuid[$assetGuid]); $($meta.FullName)" }
    $byGuid[$assetGuid] = $meta.FullName
}
Write-Output "PASS: $($byGuid.Count) unique package GUIDs"
$assets = Get-ChildItem -LiteralPath $labPath -Recurse -File | Where-Object {
    $_.FullName -notmatch '[\\/]Archives[\\/]' -and
    $_.Extension -in @('.unity','.prefab','.asset','.mat','.controller','.overrideController','.anim','.meta')
}
$referenceCount = 0
foreach ($asset in $assets) {
    $source = Get-Content -Raw -LiteralPath $asset.FullName
    foreach ($match in [regex]::Matches($source, '\bguid:\s*([0-9a-f]{32})\b')) {
        $dependencyGuid = $match.Groups[1].Value
        if ($dependencyGuid.StartsWith('0000000000000000')) { continue } # Unity built-in assets.
        if (!$byGuid.ContainsKey($dependencyGuid)) { throw "External serialized dependency: $dependencyGuid in $($asset.FullName)" }
        $referenceCount++
    }
}
Write-Output "PASS: $referenceCount serialized references resolve inside the package or to Unity built-ins"
$assemblyFiles = Get-ChildItem -LiteralPath $labPath -Recurse -File | Where-Object { $_.Extension -in @('.asmdef','.asmref') }
if ($assemblyFiles) { throw 'Assembly boundaries remain in the package' }
$coreFolders = Get-ChildItem -LiteralPath (Join-Path $labPath Scripts) -Recurse -Directory | Where-Object Name -eq Core
if ($coreFolders) { throw 'A broad Core feature folder remains' }
$sources = Get-ChildItem -LiteralPath $labPath -Recurse -File -Filter '*.cs' | Where-Object { $_.FullName -notmatch '[\\/]Archives[\\/]' }
foreach ($sourceFile in $sources) {
    $source = Get-Content -Raw -LiteralPath $sourceFile.FullName
    if ($source -match '\busing\s+(Character|Skill|Session|Party|Battle)[.;]|\b(GameSession|CharacterManager|BattleExtensionHooks)\b') {
        throw "ProjectBS dependency: $($sourceFile.FullName)"
    }
}
Write-Output "PASS: feature folders, no asmdef/asmref, no ProjectBS native types in active code ($($sources.Count) scripts)"
Write-Output 'Boundary audit is static; actual Unity Import/Play Mode and physical input require their separate evidence.'
