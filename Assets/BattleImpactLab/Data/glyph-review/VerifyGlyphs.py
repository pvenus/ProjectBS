"""Read-only inspection and provenance consolidation for generated glyph PNGs."""
from pathlib import Path
from PIL import Image
import hashlib
import json
import re

DATA = Path(__file__).resolve().parent
ROOT = DATA.parents[4]
ART = ROOT / 'Assets/Prototypes/BattleImpactLab/Art/ReviewRequests/JangdanGlyphs'

def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

entries = [read(DATA / 'DungPrompt.json')]
for worker in ('a', 'b'):
    source = read(DATA / worker / 'Manifest.json')
    worker_entries = source if isinstance(source, list) else source['assets']
    for source_entry in worker_entries:
        row = dict(source_entry)
        row['worker_manifest'] = f'Assets/Prototypes/BattleImpactLab/Data/glyph-review/{worker}/Manifest.json'
        entries.append(row)

by_id = {row['id']: row for row in entries}
order = [('dung','덩'),('gi','기'),('deok','덕'),('kung','쿵'),('deo','더'),('reo','러')]
assert len(entries) == len(by_id) == 6, 'Expected six distinct selected syllables'
verified = []
for name, syllable in order:
    row = dict(by_id[name])
    row['id'], row['syllable'] = name, syllable
    path = Path(row['path'])
    path = path if path.is_absolute() else ROOT / path
    row['path'] = path.relative_to(ROOT).as_posix()
    assert path.parent == ART
    assert path.name == f'syllable-{name}-v1.png'
    original = Path(row['original_path'])
    row['sha256'], row['original_sha256'] = digest(path), digest(original)
    row['byte_identical_to_original'] = row['sha256'] == row['original_sha256']
    assert row['byte_identical_to_original']
    meta = Path(str(path)+'.meta').read_text(encoding='utf-8-sig')
    row['guid'] = re.search(r'^guid: ([0-9a-f]{32})\s*$',meta,re.M).group(1)
    assert 'spriteID: '+row['guid'] in meta
    tokens = ('spriteMode: 1','textureType: 8','internalID: 21300000','enableMipMap: 0','spritePixelsToUnits: 100','spritePivot: {x: 0.5, y: 0.5}','alphaIsTransparency: 1')
    row['sprite_metadata_pass'] = all(token in meta for token in tokens)
    assert row['sprite_metadata_pass']
    with Image.open(path) as image:
        image.verify()
    with Image.open(path) as image:
        assert image.mode == 'RGBA'
        alpha = image.getchannel('A')
        histogram = alpha.histogram()
        pixels = image.width * image.height
        bbox = alpha.point(lambda a: 255 if a >= 32 else 0).getbbox()
        dark_ink_count = sum(a>=200 and max(r,g,b)<90 for r,g,b,a in image.get_flattened_data())
        assert dark_ink_count > 1000, 'Black ink cores must be actual visible pixels'
        row.update({
            'width':image.width,'height':image.height,'mode':image.mode,
            'alpha_min':alpha.getextrema()[0],'alpha_max':alpha.getextrema()[1],
            'fully_transparent_pixels':histogram[0], 'transparent_fraction':histogram[0]/pixels,
            'partial_alpha_pixels':sum(histogram[1:255]),'opaque_pixels':histogram[255],
            'near_opaque_pixels_alpha_ge_240':sum(histogram[240:]),
            'visible_dark_ink_pixels_alpha_ge_200_rgb_max_lt_90':dark_ink_count,
            'alpha_bbox':list(alpha.getbbox()),'alpha_ge_32_bbox':list(bbox),
            'visible_height_fraction':(bbox[3]-bbox[1])/image.height,
            'visible_baseline_fraction':bbox[3]/image.height,
            'sprite_fileID':21300000,'ppu':100,'pivot':[0.5,0.5],
            'approved':False,'game_applied':False,
            'visual_review':'Root manually inspected Hangul components and style; this is not an automated OCR assertion.',
        })
        row['edge_nonzero']={
            'top':sum(alpha.getpixel((x,0))>0 for x in range(image.width)),
            'bottom':sum(alpha.getpixel((x,image.height-1))>0 for x in range(image.width)),
            'left':sum(alpha.getpixel((0,y))>0 for y in range(image.height)),
            'right':sum(alpha.getpixel((image.width-1,y))>0 for y in range(image.height)),
        }
        assert histogram[0]>0 and sum(histogram[240:])>0
    verified.append(row)

assert len({row['guid'] for row in verified}) == 6
result={
    'task':'2026-10-04 rhythm option 2 Jangdan glyph particle review',
    'tool':'built-in image_gen', 'requested_size':[1024,1024],
    'approved':False,'game_applied':False,'unity_import_verified':False,'play_mode_verified':False,
    'assets':verified, 'native_sequence':['dung','gi','deok','kung','deo','reo','reo','reo'],
    'uniform_dimensions':len({(row['width'],row['height']) for row in verified})==1,
    'workspace_png_count_including_retained_drafts':len(list(ART.glob('*.png'))),
    'visible_height_spread':max(r['visible_height_fraction'] for r in verified)-min(r['visible_height_fraction'] for r in verified),
    'visible_baseline_spread':max(r['visible_baseline_fraction'] for r in verified)-min(r['visible_baseline_fraction'] for r in verified),
    'inspection_limit':'Bboxes include nearby ink droplets; numeric matching is not a typography font metric or Unity rendering proof.',
}
for name in ('SpriteManifest.json','Verification.json'):
    (DATA/name).write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps({k:v for k,v in result.items() if k!='assets'},ensure_ascii=False,indent=2))
print(json.dumps([{k:r[k] for k in ('id','syllable','path','guid','width','height','alpha_min','alpha_max','visible_height_fraction','visible_baseline_fraction','edge_nonzero')} for r in verified],ensure_ascii=False,indent=2))
