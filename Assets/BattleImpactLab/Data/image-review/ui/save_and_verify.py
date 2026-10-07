"""Copy built-in originals verbatim and inspect PNGs; never edit image pixels."""
import hashlib, json, shutil, uuid
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
ART = ROOT / "Art/ReviewRequests/RhythmUI"
DATA = Path(__file__).resolve().parent
META_TEMPLATE = ROOT / "Art/ImpactSets/Ink/ink-slash-v1.png.meta"
info = json.loads((DATA / "Prompts.json").read_text(encoding="utf-8"))
ART.mkdir(parents=True, exist_ok=True)
for folder in (ART, DATA):
    meta = Path(str(folder) + ".meta")
    if not meta.exists():
        meta.write_text("fileFormatVersion: 2\nguid: " + uuid.uuid4().hex + "\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n", encoding="utf-8")
assets = []
for item in info["assets"]:
    src = Path(item["source"])
    dst = ART / item["filename"]
    if dst.exists():
        raise FileExistsError(dst)
    shutil.copyfile(src, dst)
    original_hash = hashlib.sha256(src.read_bytes()).hexdigest()
    copied_hash = hashlib.sha256(dst.read_bytes()).hexdigest()
    assert original_hash == copied_hash
    guid = uuid.uuid4().hex
    template = META_TEMPLATE.read_text(encoding="utf-8")
    old_guid = next(line.split(": ")[1] for line in template.splitlines() if line.startswith("guid:"))
    Path(str(dst) + ".meta").write_text(template.replace(old_guid, guid), encoding="utf-8")
    with Image.open(dst) as im:
        alpha = im.getchannel("A").getextrema() if "A" in im.getbands() else (255, 255)
        entry = {"id": item["id"], "path": dst.as_posix(), "guid": guid,
                 "original_path": src.as_posix(), "prompt": item["prompt"],
                 "width": im.width, "height": im.height, "mode": im.mode,
                 "alpha_min": alpha[0], "alpha_max": alpha[1],
                 "sha256": copied_hash, "byte_identical_to_original": True,
                 "sprite_file_id": 21300000, "pixels_per_unit": 100,
                 "semantic_review": item["semantic_review"],
                 "status": "pending user approval; no scene/code/Sprite assignment"}
    entry["selected_source"] = src.as_posix()
    entry["prompt_file"] = (DATA / "Prompts.json").as_posix()
    if "revision" in item:
        entry["generation_history"] = [
            {"role": "initial_generation", "source": item["revision"]["source"], "prompt": item["prompt"]},
            {"role": "selected_edit", "source": src.as_posix(), "prompt": item["revision"]["prompt"]}]
        entry["prompt"] = item["revision"]["prompt"]
    else:
        entry["generation_history"] = [{"role": "selected_generation", "source": src.as_posix(), "prompt": item["prompt"]}]
    assets.append(entry)
(DATA / "Manifest.json").write_text(json.dumps({"tool": "built-in image_gen", "assets": assets}, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(assets, ensure_ascii=False, indent=2))
