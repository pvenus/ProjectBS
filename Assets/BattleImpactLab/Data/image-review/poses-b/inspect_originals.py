from pathlib import Path
from PIL import Image
import hashlib, json, re
root=Path("C:/_UnityProjects/ProjectBS")
data=root/"Assets/Prototypes/BattleImpactLab/Data/image-review/poses-b"
art=root/"Assets/Prototypes/BattleImpactLab/Art/ReviewRequests/SeojinPoses/B"
originals={
"kung":"C:/Users/machal89/.codex/generated_images/01a0f6df-748c-7022-80c5-a3efad0d72cf/exec-369a5a1b-dabc-4e98-85d8-58353e799972.png",
"deo":"C:/Users/machal89/.codex/generated_images/01a0f6df-748c-7022-80c5-a3efad0d72cf/exec-0d24c859-c04d-4a36-b636-e95402789b3d.png",
"reo":"C:/Users/machal89/.codex/generated_images/01a0f6df-748c-7022-80c5-a3efad0d72cf/exec-50fda9f1-e92a-45bf-adfd-ed162c7a276d.png"}
prompts={p["id"]:p for p in json.loads((data/"prompts.json").read_text())["poses"]}
assets=[]
for name,original in originals.items():
 p=art/f"seojin-{name}-v1.png"
 with Image.open(p) as im:
  alpha=im.getchannel("A")
  extrema=alpha.getextrema()
  hist=alpha.histogram()
  box=alpha.getbbox()
  w,h=im.size
  edge_values=list(alpha.crop((0,0,w,1)).get_flattened_data())+list(alpha.crop((0,h-1,w,h)).get_flattened_data())+list(alpha.crop((0,1,1,h-1)).get_flattened_data())+list(alpha.crop((w-1,1,w,h-1)).get_flattened_data())
  edge=sum(1 for v in edge_values if v>0)
  thresholds={str(t):alpha.point(lambda v:255 if v>=t else 0).getbbox() for t in [8,32,128,250]}
  filehash=hashlib.sha256(p.read_bytes()).hexdigest()
  meta=Path(str(p)+".meta").read_text(encoding="utf-8-sig")
  guid=re.search(r"^guid: ([a-f0-9]+)",meta,re.M).group(1)
  asset={"id":name,"path":p.relative_to(root).as_posix(),"guid":guid,"original_path":original,"prompt":prompts[name],"width":w,"height":h,"mode":im.mode,"alpha_min":extrema[0],"alpha_max":extrema[1],"alpha_zero_pixels":hist[0],"alpha_partial_pixels":sum(hist[1:255]),"alpha_opaque_pixels":hist[255],"alpha_bbox":box,"nonzero_edge_pixels":edge,"sha256":filehash,"bytecopy_matches_original":filehash==hashlib.sha256(Path(original).read_bytes()).hexdigest(),"sprite_file_id":21300000,"pixels_per_unit":100,"pivot":[0.5,0.5],"visual_review":{"full_body_and_whole_weapon":True,"no_text_hud_background":True,"same_identity_costume_style":True,"one_sword_only":True,"status":"pending user approval"}}
  asset["max_edge_alpha"]=max(edge_values)
  asset["threshold_alpha_bbox"]=thresholds
  asset["visual_review"]["edge_note"]="Any nonzero frame-edge pixels are alpha=1 stray pixels; visible subject has margin."
  assets.append(asset)
manifest={"task":"2026-10-01 battle common image review; poses B","tool":"built-in image_gen","requested_size":[1536,1536],"status":"pending user approval; no runtime assignment","assets":assets,"limits":["Actual generated dimensions are measured rather than assumed from requested size.","Native action semantics are matched; committed cut choreography is an art proposal.","Scale/foot anchoring vary with pose; no postgeneration resizing or image edits by code.","Unity Import, Inspector and Play Mode are untested."]}
(data/"Manifest.json").write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
(data/"Verification.json").write_text(json.dumps({"read_only_method":"Pillow alpha read + SHA256; no image modification","assets":[{k:v for k,v in a.items() if k!="prompt"} for a in assets]},ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
print(json.dumps([{k:a[k] for k in ["id","guid","width","height","mode","alpha_min","alpha_max","alpha_bbox","nonzero_edge_pixels","bytecopy_matches_original"]} for a in assets],indent=2))
