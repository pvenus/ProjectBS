$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing.Common,System.Private.Windows.GdiPlus,System.Private.Windows.Core,System.Drawing.Primitives -TypeDefinition @'
using System; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices;
public class GlyphAAlphaAudit {
 public static long[] Read(string path) {
 using(Bitmap b=new Bitmap(path)) {
 int w=b.Width,h=b.Height,min=255,max=0,x0=w,y0=h,x1=-1,y1=-1;long zero=0,partial=0,solid=0,edge=0;
 BitmapData d=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
 try {byte[] bytes=new byte[Math.Abs(d.Stride)*h];Marshal.Copy(d.Scan0,bytes,0,bytes.Length);
 for(int y=0;y<h;y++)for(int x=0;x<w;x++){int a=bytes[y*Math.Abs(d.Stride)+x*4+3];min=Math.Min(min,a);max=Math.Max(max,a);
 if(a==0)zero++;else if(a==255)solid++;else partial++;
 if(a>=32){x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x);y1=Math.Max(y1,y);if(x==0||y==0||x==w-1||y==h-1)edge++;}}
 }finally{b.UnlockBits(d);}return new long[]{w,h,min,max,zero,partial,solid,edge,x0,y0,x1,y1};
 }
 }
}
'@
$repoPath='C:/_UnityProjects/ProjectBS'
$dataPath=Join-Path $repoPath 'Assets/BattleImpactLab/Data/glyph-review/a'
$prompts=Get-Content -LiteralPath (Join-Path $dataPath 'PromptHistory.json') -Raw | ConvertFrom-Json
$template=Get-Content -LiteralPath (Join-Path $repoPath 'Assets/BattleImpactLab/Art/ImpactSets/Ink/ink-slash-v1.png.meta') -Raw
$assets=@(foreach($item in $prompts){
 $assetPath=Join-Path $repoPath $item.path
 $metaPath=$assetPath+'.meta'
 if(Test-Path -LiteralPath $metaPath){$spriteGuid=[regex]::Match((Get-Content -LiteralPath $metaPath -Raw),'(?m)^guid: ([0-9a-f]+)').Groups[1].Value}
 else{$spriteGuid=[guid]::NewGuid().ToString('N');$template.Replace('d368d1823cf447d2bf310af55036f25f',$spriteGuid)|Set-Content -LiteralPath $metaPath -Encoding utf8}
 $measure=[GlyphAAlphaAudit]::Read($assetPath)
 $hash=(Get-FileHash -LiteralPath $assetPath -Algorithm SHA256).Hash.ToLowerInvariant()
 $originalHash=(Get-FileHash -LiteralPath $item.original_path -Algorithm SHA256).Hash.ToLowerInvariant()
 if($hash -ne $originalHash){throw ('Original byte mismatch: '+$item.id)}
 $header=[IO.File]::ReadAllBytes($assetPath)
 if($header[25] -ne 6){throw ('Expected PNG RGBA IHDR: '+$item.id)}
 [pscustomobject][ordered]@{id=$item.id;syllable=$item.syllable;path=$item.path;guid=$spriteGuid;original_path=$item.original_path;prompt=$item.prompt;referenced_image_paths=$item.referenced_image_paths;width=$measure[0];height=$measure[1];mode='RGBA';png_color_type=$header[25];alpha_min=$measure[2];alpha_max=$measure[3];alpha_zero_pixels=$measure[4];alpha_partial_pixels=$measure[5];alpha_solid_pixels=$measure[6];alpha32_edge_pixels=$measure[7];alpha32_bbox=@($measure[8],$measure[9],$measure[10],$measure[11]);sha256=$hash;original_sha256=$originalHash;bytes_preserved=$true;requested_size='1024x1024';sprite_fileID=21300000;sprite_type=3;ppu=100;pivot=@(0.5,0.5);version='v1';user_approved=$false;game_applied=$false;unity_import_verified=$false}
})
[ordered]@{task='2026-10-04 Jangdan glyph review';assets=$assets}|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $dataPath 'Manifest.json') -Encoding utf8
$assets|Select-Object id,syllable,guid,width,height,alpha_min,alpha_max,alpha32_edge_pixels,alpha32_bbox|ConvertTo-Json -Depth 4
