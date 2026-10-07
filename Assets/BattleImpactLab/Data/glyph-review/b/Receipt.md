# Jangdan glyphs B review receipt

Korean mirror: Receipt-ko.md. Task: rhythm option 2 glyph improvement, 2026-10-04.

Status: pending user approval. applied_to_game=false. Previous Seojin pose assets were not changed. No scene, SO, code or consuming Sprite reference was assigned.

The built-in image_gen tool generated each asset separately using the inspected saved dung style master as a reference. Each final is a byte-identical workspace copy of its selected original. No CLI, font raster substitution, code image editing, resizing or alpha manipulation was used.

| Syllable | PNG under Art/ReviewRequests/JangdanGlyphs | GUID |
|---|---|---|
| 쿵 | syllable-kung-v1.png | 8fcdb6f750304d1f8d6ad999d91978dd |
| 더 | syllable-deo-v1.png | 6882666e68794197a64226b4c6da910d |
| 러 | syllable-reo-v1.png | 894bd9ff9e9c472bae86148c1659b715 |

view_image inspection confirmed 쿵=ㅋ+ㅜ+ㅇ, 더=ㄷ+ㅓ, 러=ㄹ+ㅓ, one syllable per image, black brush strokes, thin warm ivory contours, modest nearby ink droplets and no key letters/HUD/character/background. The first Reo generation had an incorrect E-like initial consonant. One targeted built-in edit moved its upper connector to the right while retaining the lower-left connector, correctly restoring ㄹ. Prompts.json and Manifest.json preserve that rejected original path and full generation/edit history.

Read-only Pillow and SHA256 inspection measured all three as 1254x1254 RGBA with alpha0..255 and exact original byte equality. Requested canvas was 1024x1024; actual size is recorded rather than assumed. Manifest.json includes prompts, references, originals, GUIDs, hashes and measurements; Verification.json records alpha/RGB/bounds.

| Syllable | Alpha>=32 top | Artwork bottom baseline | Artwork height |
|---|---:|---:|---:|
| 쿵 | 12.04% | 92.34% | 80.30% |
| 더 | 11.16% | 90.67% | 79.51% |
| 러 | 13.08% | 89.95% | 76.87% |

The master is approximately12% top,90% baseline,78% height. One additional targeted built-in alignment edit was performed for Kung and Deo. Their former workspace v1 PNGs and metas were moved to syllable-kung-draft1.png and syllable-deo-draft1.png after checking resolved absolute paths stayed within the owned glyph directory. Draft bytes and original GUIDs remain intact. Final selected originals were bytecopied into the requested v1 basenames with new GUIDs. Manifest.json generation_history and Prompts.json preserve originals, prior GUIDs, draft paths and alignment prompts.

Initial Kung top/baseline/height was10.61/93.54/82.93%; initial Deo13.32/87.56/74.24%. Final height spread among B assets decreased from8.69 to3.43 percentage points. Framing remains approximate, including Kung baseline2.34 percentage points below the90% target. Sparse ink droplets are included in artwork bounds. No code normalization/resizing was performed; no further generation iterations were made.

A strict vivid RGB detector (max>=240,min<=100,span>=160) found maximum color-fringe alpha3/255 in all three finals; none were at alpha>=32. Raw previews can exaggerate these trace colors. Nonzero frame-edge pixels are measured in Verification.json; visible lettering remains inside the canvas.

PNG metas adapt ink-slash-v1.png.meta with fresh GUID/spriteID, Single Sprite intended fileID21300000, center pivot, PPU100. The owned b folder and data files have metas. Only the three owned glyph PNGs/metas, two preserved drafts/metas, and Data/glyph-review/b were written. Unity Import, Inspector, AssetDatabase Sprite identity and Play Mode are unverified.

Handoff: the root coordinator received first Kung path, final three paths/GUIDs, corrected Reo result and actual framing differences through internal collaboration. No other user chat was messaged.
