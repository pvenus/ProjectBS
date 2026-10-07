from pathlib import Path
from PIL import Image
import json,hashlib,re
root=Path("C:/_UnityProjects/ProjectBS")
data=root/"Assets/Prototypes/BattleImpactLab/Data/glyph-review/b"
payload=json.loads((data/"Prompts.json").read_text(encoding="utf-8"))
assets=[]
for job in payload["assets"]:
 p=root/("Assets/Prototypes/BattleImpactLab/Art/ReviewRequests/JangdanGlyphs/syllable-"+job["id"]+"-v1.png")
 with Image.open(p) as im:
  a=im.getchannel("A"); w,h=im.size; hist=a.histogram()
  bbox=a.point(lambda v:255 if v>=32 else 0).getbbox()
  edge_values=list(a.crop((0,0,w,1)).get_flattened_data())+list(a.crop((0,h-1,w,h)).get_flattened_data())+list(a.crop((0,1,1,h-1)).get_flattened_data())+list(a.crop((w-1,1,w,h-1)).get_flattened_data())
  vivid=[al for r,g,b,al in im.get_flattened_data() if al>0 and max(r,g,b)>=240 and min(r,g,b)<=100 and max(r,g,b)-min(r,g,b)>=160]
  sha=hashlib.sha256(p.read_bytes()).hexdigest()
  meta=Path(str(p)+".meta").read_text(encoding="utf-8-sig")
  asset={**job,"path":p.relative_to(root).as_posix(),"guid":re.search(r"^guid: ([a-f0-9]+)",meta,re.M).group(1),"width":w,"height":h,"mode":im.mode,"alpha_min":a.getextrema()[0],"alpha_max":a.getextrema()[1],"sha256":sha,"bytecopy_matches_original":sha==hashlib.sha256(Path(job["original_path"]).read_bytes()).hexdigest(),"alpha_zero_pixels":hist[0],"alpha_partial_pixels":sum(hist[1:255]),"alpha_opaque_pixels":hist[255],"alpha_bbox":a.getbbox(),"alpha32_bbox":bbox,"alpha32_top_percent":round(100*bbox[1]/h,2),"alpha32_baseline_percent":round(100*bbox[3]/h,2),"alpha32_height_percent":round(100*(bbox[3]-bbox[1])/h,2),"nonzero_edge_pixels":sum(v>0 for v in edge_values),"max_edge_alpha":max(edge_values),"vivid_detector":"maxRGB>=240,minRGB<=100,span>=160,alpha>0","vivid_max_alpha":max(vivid,default=0),"vivid_alpha32_count":sum(v>=32 for v in vivid),"sprite_file_id":21300000,"pixels_per_unit":100,"pivot":[0.5,0.5],"approved":False,"applied_to_game":False,"visual_review":{"exact_syllable":True,"only_one_syllable":True,"black_brush_and_ivory_rim":True,"no_hud_key_or_character":True}}
  assets.append(asset)
manifest={"task":"Rhythm option2 glyph review, 2026-10-04; B","tool":"built-in image_gen","requested_size":[1024,1024],"approved":False,"applied_to_game":False,"assets":assets,"limits":["Requested framing matches actual dung master; generated visible height and baseline vary. See measured values.","No code image edits, raster font substitutes, resizing or alpha manipulation.","Unity Import/Inspector/AssetDatabase Sprite identity/PlayMode unverified."]}
(data/"Manifest.json").write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
(data/"Verification.json").write_text(json.dumps({"method":"Pillow read-only alpha/RGB/bbox + SHA256; no PNG modification","assets":[{k:v for k,v in a.items() if k not in ["prompt","generation_history"]} for a in assets]},ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
print(json.dumps([{k:a[k] for k in ["id","width","height","mode","alpha_min","alpha_max","alpha32_bbox","alpha32_top_percent","alpha32_baseline_percent","alpha32_height_percent","nonzero_edge_pixels","vivid_max_alpha","vivid_alpha32_count","bytecopy_matches_original"]} for a in assets],indent=2))
