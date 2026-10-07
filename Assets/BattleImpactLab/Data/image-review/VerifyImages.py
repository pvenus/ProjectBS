"""Read-only raster inspection; never edits or renders the generated artwork."""
from pathlib import Path
from PIL import Image
import hashlib
import json

ROOT = Path(__file__).resolve().parents[5]
REVIEW = ROOT / 'Assets/Prototypes/BattleImpactLab/Art/ReviewRequests'
DATA = Path(__file__).resolve().parent

def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

rows = []
manifest = json.loads((DATA / 'SpriteManifest.json').read_text(encoding='utf-8-sig'))
selected_paths = [ROOT / row['path'] for row in manifest['assets']]
for path in selected_paths:
    with Image.open(path) as image:
        image.verify()
    with Image.open(path) as image:
        alpha = image.getchannel('A') if 'A' in image.getbands() else None
        histogram = alpha.histogram() if alpha else None
        pixels = image.width * image.height
        edges = None
        if alpha:
            edges = {
                'top_nonzero': sum(alpha.getpixel((x, 0)) > 0 for x in range(image.width)),
                'bottom_nonzero': sum(alpha.getpixel((x, image.height - 1)) > 0 for x in range(image.width)),
                'left_nonzero': sum(alpha.getpixel((0, y)) > 0 for y in range(image.height)),
                'right_nonzero': sum(alpha.getpixel((image.width - 1, y)) > 0 for y in range(image.height)),
            }
        meta = Path(str(path) + '.meta')
        text = meta.read_text(encoding='utf-8-sig') if meta.exists() else ''
        guid_lines = [line.split(':', 1)[1].strip() for line in text.splitlines() if line.startswith('guid:')]
        is_pose = 'SeojinPoses' in path.parts
        colored_alpha = []
        if image.mode == 'RGBA':
            for r, g, b, a in image.get_flattened_data():
                if (r > 180 and g < 80 and b < 80) or (g > 180 and r < 80 and b < 80) or (r > 180 and g > 180 and b < 80):
                    colored_alpha.append(a)
        row = {
            'path': path.relative_to(ROOT).as_posix(), 'width': image.width, 'height': image.height,
            'mode': image.mode, 'sha256': sha256(path), 'guid': guid_lines[0] if guid_lines else None,
            'alpha_extrema': list(alpha.getextrema()) if alpha else None,
            'transparent_fraction': histogram[0] / pixels if histogram else 0,
            'partial_alpha_pixels': sum(histogram[1:255]) if histogram else 0,
            'opaque_pixels': histogram[255] if histogram else pixels,
            'near_opaque_pixels_alpha_ge_240': sum(histogram[240:]) if histogram else pixels,
            'alpha_bbox': list(alpha.getbbox()) if alpha else None,
            'alpha_ge_32_bbox': list(alpha.point(lambda v: 255 if v >= 32 else 0).getbbox()) if alpha else None,
            'colored_fringe_pixel_count': len(colored_alpha),
            'colored_fringe_max_alpha': max(colored_alpha) if colored_alpha else 0,
            'colored_fringe_alpha_ge_32_pixels': sum(a >= 32 for a in colored_alpha),
            'edge_nonzero': edges, 'transparent_required': is_pose,
            'real_transparency_pass': bool(alpha and histogram[0] and sum(histogram[1:])) if is_pose else None,
            'single_sprite_metadata_pass': all(token in text for token in ('spriteMode: 1', 'textureType: 8', 'internalID: 21300000', 'enableMipMap: 0')),
        }
        rows.append(row)

result = {
    'status': 'static-file-inspection-only', 'expected_requested_deliverables': 8,
    'selected_deliverable_count': len(rows),
    'generated_png_count_in_review_tree_including_retained_versions': len(list(REVIEW.rglob('*.png'))),
    'files': rows,
    'pose_dimensions_uniform': len({(r['width'], r['height']) for r in rows if r['transparent_required']}) == 1,
    'unity_import_verified': False, 'play_mode_verified': False, 'user_approved': False,
}
(DATA / 'Verification.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps(result, ensure_ascii=False, indent=2))
