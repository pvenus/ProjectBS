from pathlib import Path
from PIL import Image
import hashlib,json,re
root=Path("C:/_UnityProjects/ProjectBS")
data=root/"Assets/Prototypes/BattleImpactLab/Data/image-review/poses-b"
prompts=json.loads((data/"prompts-v2.json").read_text())
assets=[]
for job in prompts["poses"]:
 p=root/("Assets/Prototypes/BattleImpactLab/Art/ReviewRequests/SeojinPoses/B/seojin-"+job["id"]+"-v2.png")
 with Image.open(p) as im:
  a=im.getchannel("A"); w,h=im.size; hist=a.histogram()
  bbox32=a.point(lambda v:255 if v>=32 else 0).getbbox()
  edges=list(a.crop((0,0,w,1)).get_flattened_data())+list(a.crop((0,h-1,w,h)).get_flattened_data())+list(a.crop((0,1,1,h-1)).get_flattened_data())+list(a.crop((w-1,1,w,h-1)).get_flattened_data())
  vivid=[al for r,g,b,al in im.get_flattened_data() if al>0 and max(r,g,b)>=240 and min(r,g,b)<=100 and max(r,g,b)-min(r,g,b)>=160]
  meta=Path(str(p)+".meta").read_text(encoding="utf-8-sig")
  sha=hashlib.sha256(p.read_bytes()).hexdigest()
  asset={"id":job["id"],"path":p.relative_to(root).as_posix(),"guid":re.search(r"^guid: ([a-f0-9]+)",meta,re.M).group(1),"original_path":job["original_path"],"prompt":job["prompt"],"source_v1":job["source_v1"],"width":w,"height":h,"mode":im.mode,"alpha_min":a.getextrema()[0],"alpha_max":a.getextrema()[1],"alpha_zero_pixels":hist[0],"alpha_partial_pixels":sum(hist[1:255]),"alpha_opaque_pixels":hist[255],"alpha_bbox":a.getbbox(),"alpha32_bbox":bbox32,"alpha32_margins_pixels":[bbox32[0],bbox32[1],w-bbox32[2],h-bbox32[3]],"alpha32_margins_percent":[round(100*bbox32[0]/w,2),round(100*bbox32[1]/h,2),round(100*(w-bbox32[2])/w,2),round(100*(h-bbox32[3])/h,2)],"nonzero_edge_pixels":sum(v>0 for v in edges),"max_edge_alpha":max(edges),"vivid_detector":"max RGB>=240,min RGB<=100,span>=160,alpha>0","vivid_pixel_count":len(vivid),"vivid_max_alpha":max(vivid,default=0),"vivid_alpha32_count":sum(v>=32 for v in vivid),"sha256":sha,"bytecopy_matches_original":sha==hashlib.sha256(Path(job["original_path"]).read_bytes()).hexdigest(),"sprite_file_id":21300000,"pixels_per_unit":100,"pivot":[0.5,0.5],"visual_review":{"distinct_pose":True,"full_body_and_whole_weapon":True,"no_text_hud_background":True,"same_identity_costume_style":True,"one_sword_only":True,"status":"pending user approval"}}
  assets.append(asset)
manifest={"task":"2026-10-01 battle common image review; poses B","tool":"built-in image_gen","selected_version":2,"requested_size":[1536,1536],"status":"pending user approval; no runtime assignment","assets":assets,"history_manifest":"Manifest-v1.json","limits":["Tool requested1536square; actual1254square; originals bytecopied without code image changes.","v2 requests neutral silhouette edge cleanup and about5percent margin; actual margins are measured.","Vivid fringe can appear stronger in raw image previews; inspect its recorded alpha.","Native action semantics matched, committed choreography is an art proposal.","Pose-specific body scale/anchor differs; Unity Import/Inspector/PlayMode untested."]}
(data/"Manifest.json").write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
(data/"Verification.json").write_text(json.dumps({"read_only_method":"Pillow alpha/RGB read plus SHA256; no image changes","assets":[{k:v for k,v in a.items() if k!="prompt"} for a in assets]},ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
print(json.dumps([{k:a[k] for k in ["id","guid","width","height","mode","alpha_min","alpha_max","alpha32_margins_percent","nonzero_edge_pixels","max_edge_alpha","vivid_max_alpha","vivid_alpha32_count","bytecopy_matches_original"]} for a in assets],indent=2))

