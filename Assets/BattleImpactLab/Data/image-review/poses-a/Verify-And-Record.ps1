$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing.Common,System.Private.Windows.GdiPlus,System.Private.Windows.Core,System.Drawing.Primitives -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
public class PoseAlphaAudit {
 public static long[] Read(string path) {
 using (Bitmap b = new Bitmap(path)) {
 int w=b.Width,h=b.Height,min=255,max=0,x0=w,y0=h,x1=-1,y1=-1,sx0=w,sy0=h,sx1=-1,sy1=-1; long zero=0,partial=0,solid=0,edge=0,significantEdge=0;
 BitmapData d=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
 try {
 byte[] bytes=new byte[Math.Abs(d.Stride)*h]; Marshal.Copy(d.Scan0,bytes,0,bytes.Length);
 for(int y=0;y<h;y++) for(int x=0;x<w;x++) {
 int a=bytes[y*Math.Abs(d.Stride)+x*4+3]; min=Math.Min(min,a);max=Math.Max(max,a);
 if(a==0)zero++;else { if(a==255)solid++;else partial++;x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x);y1=Math.Max(y1,y);if(x==0||y==0||x==w-1||y==h-1)edge++; }
 if(a>=16) {sx0=Math.Min(sx0,x);sy0=Math.Min(sy0,y);sx1=Math.Max(sx1,x);sy1=Math.Max(sy1,y);if(x==0||y==0||x==w-1||y==h-1)significantEdge++;}
 }
 } finally { b.UnlockBits(d); }
 return new long[]{w,h,min,max,zero,partial,solid,edge,x0,y0,x1,y1,significantEdge,sx0,sy0,sx1,sy1};
 }
 }
}
'@
$repoPath = 'C:/_UnityProjects/ProjectBS'
$dataPath = Join-Path $repoPath 'Assets/BattleImpactLab/Data/image-review/poses-a'
$promptSet = Get-Content -LiteralPath (Join-Path $dataPath 'Prompts.json') -Raw | ConvertFrom-Json
$template = Get-Content -LiteralPath (Join-Path $repoPath 'Assets/BattleImpactLab/Art/ImpactSets/Ink/ink-slash-v1.png.meta') -Raw
$records = foreach ($item in $promptSet) {
 $assetPath = Join-Path $repoPath $item.path
 $metaPath = $assetPath + '.meta'
 if (Test-Path -LiteralPath $metaPath) { $spriteGuid = [regex]::Match((Get-Content -LiteralPath $metaPath -Raw),'(?m)^guid: ([0-9a-f]+)').Groups[1].Value }
 else { $spriteGuid = [guid]::NewGuid().ToString('N'); $template.Replace('d368d1823cf447d2bf310af55036f25f',$spriteGuid) | Set-Content -LiteralPath $metaPath -Encoding utf8 }
 $measure=[PoseAlphaAudit]::Read($assetPath)
 $pngHash=(Get-FileHash -LiteralPath $assetPath -Algorithm SHA256).Hash.ToLowerInvariant()
 $sourceHash=(Get-FileHash -LiteralPath $item.original_path -Algorithm SHA256).Hash.ToLowerInvariant()
 if ($pngHash -ne $sourceHash) { throw ('Original byte mismatch: '+$item.id) }
 [pscustomobject][ordered]@{id=$item.id;path=$item.path;guid=$spriteGuid;original_path=$item.original_path;prompt=$item.prompt;width=$measure[0];height=$measure[1];mode='RGBA';alpha_min=$measure[2];alpha_max=$measure[3];alpha_zero_pixels=$measure[4];alpha_partial_pixels=$measure[5];alpha_solid_pixels=$measure[6];nonzero_alpha_edge_pixels=$measure[7];alpha_bbox=@($measure[8],$measure[9],$measure[10],$measure[11]);alpha16_edge_pixels=$measure[12];alpha16_bbox=@($measure[13],$measure[14],$measure[15],$measure[16]);sha256=$pngHash;original_sha256=$sourceHash;bytes_preserved=$true;requested_size='1536x1536';sprite_fileID=21300000;ppu=100;pivot=@(0.5,0.5);status='pending user approval; not applied';choreography='art proposal matching native command meaning; not runtime proof'}
}
$records | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $dataPath 'AllVersions.json') -Encoding utf8
$selectedRecords = @($records | Group-Object id | ForEach-Object { $_.Group[-1] })
$selectedRecords | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $dataPath 'Manifest.json') -Encoding utf8
$records | Select-Object id,width,height,alpha_min,alpha_max,nonzero_alpha_edge_pixels,guid | ConvertTo-Json
