"""Consolidate selected review assets; never assign them to a Unity consumer."""
from pathlib import Path
import copy
import hashlib
import json
from PIL import Image

DATA = Path(__file__).resolve().parent
ROOT = DATA.parents[4]

def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))

def relative(path):
    p = Path(path)
    return p.relative_to(ROOT).as_posix() if p.is_absolute() else p.as_posix()

assets = []
for worker in ('ui', 'poses-a', 'poses-b'):
    raw = read(DATA / worker / 'Manifest.json')
    rows = raw if isinstance(raw, list) else raw['assets']
    for source in rows:
        row = copy.deepcopy(source)
        row['worker_manifest'] = (DATA / worker / 'Manifest.json').relative_to(ROOT).as_posix()
        row['path'] = relative(row['path'])
        assets.append(row)

dung_revision = read(DATA / 'DungRevision.json')
dung = next(row for row in assets if row['id'] == 'dung')
prior_dung = copy.deepcopy(dung)
dung.clear()
dung.update({'id': 'dung', 'previous_version': prior_dung, 'worker_manifest': prior_dung['worker_manifest']})
dung['path'] = dung_revision['selected_path']
dung['original_path'] = dung_revision['original_path']
dung['prompt'] = dung_revision['prompt']
dung['revision_record'] = (DATA / 'DungRevision.json').relative_to(ROOT).as_posix()

for row in assets:
    path = ROOT / row['path']
    meta = Path(str(path) + '.meta').read_text(encoding='utf-8-sig')
    row['guid'] = next(line.split(':', 1)[1].strip() for line in meta.splitlines() if line.startswith('guid:'))
    row['sha256'] = hashlib.sha256(path.read_bytes()).hexdigest()
    row['original_sha256'] = hashlib.sha256(Path(row['original_path']).read_bytes()).hexdigest()
    row['byte_identical_to_original'] = row['sha256'] == row['original_sha256']
    with Image.open(path) as image:
        row['width'], row['height'], row['mode'] = image.width, image.height, image.mode
        if 'A' in image.getbands():
            alpha = image.getchannel('A')
            histogram = alpha.histogram()
            row['alpha_min'], row['alpha_max'] = alpha.getextrema()
            row['alpha_zero_pixels'] = histogram[0]
            row['alpha_partial_pixels'] = sum(histogram[1:255])
            row['alpha_opaque_pixels'] = histogram[255]
            row['alpha_solid_pixels'] = histogram[255]
            row['alpha_bbox'] = list(alpha.getbbox())
    row['sprite_fileID'] = 21300000
    row['ppu'] = 100
    row['pivot'] = [0.5, 0.5]
    row['status'] = 'pending user approval; not assigned'
    row['verification_file'] = 'Assets/Prototypes/BattleImpactLab/Data/image-review/Verification.json'

by_id = {row['id']: row for row in assets}
order = ['rhythm-option-1', 'rhythm-option-2', 'dung', 'gi', 'deok', 'kung', 'deo', 'reo']
assert len(assets) == len(by_id) == 8
assert all(row['byte_identical_to_original'] for row in assets)
assert len({row['guid'] for row in assets}) == 8
result = {
    'task': 'Battle common image review, 2026-10-01', 'tool': 'built-in image_gen',
    'user_approved': False, 'scene_or_runtime_assigned': False, 'unity_import_verified': False,
    'assets': [by_id[name] for name in order],
    'native_pose_sequence': ['dung', 'gi', 'deok', 'kung', 'deo', 'reo', 'reo', 'reo'],
    'native_key_sequence': ['J', 'K', 'K', 'L', 'I', 'I', 'I', 'I'],
    'native_syllables': ['덩', '기', '덕', '쿵', '더', '러', '러', '러'],
    'concept_caveats': [
        '4.1 seconds shown on option 1 is a concept example; rhythm mode total duration and input windows remain undecided.',
        'Accuracy wording does not establish implemented damage bonuses; current judgement presentation is visual.',
        'The full sequence table on option 2 is explanatory only; the active HUD exposes one current key.',
    ],
}
(DATA / 'SpriteManifest.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps([{'id': r['id'], 'path': r['path'], 'guid': r['guid']} for r in result['assets']], ensure_ascii=False, indent=2))
