# Jangdan glyph particle review receipt

Korean mirror: Receipt-ko.md. Task: 2026-10-04 rhythm option 2 glyph improvement. Status: pending user approval; game_applied=false.

## Deliverables and visual decision

Six independent transparent PNGs display exactly 덩 / 기 / 덕 / 쿵 / 더 / 러. A bold black dry-ink brush with solid dark cores, restrained grain, nearby ink droplets and a thin warm ivory contour provides a common readable particle style. There are no keys, English, HUD, characters, scenery or extra syllables baked into these glyphs. The 덩 image is the shared style master, inspected and referenced by each subsequent generation.

All selected images are actual 1254 × 1254 RGBA with alpha 0–255. The requested 1024-square size was not returned by the built-in tool; original bytes and actual dimensions are preserved. Six initial individual built-in image_gen generations were followed by a targeted ㄹ correction for 러 and alignment edits for 쿵/더. The rejected 러 first generation remains in tool-output provenance; two alignment drafts are preserved as syllable-kung-draft1.png and syllable-deo-draft1.png with their original GUIDs. Final names remain the requested v1 filenames.

Root inspected the actual selected PNGs. Hangul components are unambiguous: 덩 ㄷ+ㅓ+ㅇ, 기 ㄱ+ㅣ, 덕 ㄷ+ㅓ+ㄱ, 쿵 ㅋ+ㅜ+ㅇ, 더 ㄷ+ㅓ, 러 ㄹ+ㅓ. The first 러 was incorrectly shaped like 터; built-in targeted editing corrected the right upper connector and left lower connector of ㄹ. This is human visual review, not an automated OCR claim.

## Files and importer intent

Paths below are relative to Assets/Prototypes/BattleImpactLab/Art/ReviewRequests/JangdanGlyphs/.

| Syllable | Selected file | PNG meta GUID |
| --- | --- | --- |
| 덩 | syllable-dung-v1.png | fa7b5f61311e4935b2ccf2505ff00c5a |
| 기 | syllable-gi-v1.png | 14f09323e5a24051aaa54601fe715209 |
| 덕 | syllable-deok-v1.png | 1862618b0fb045138b730fc2a51263dc |
| 쿵 | syllable-kung-v1.png | 8fcdb6f750304d1f8d6ad999d91978dd |
| 더 | syllable-deo-v1.png | 6882666e68794197a64226b4c6da910d |
| 러 | syllable-reo-v1.png | 894bd9ff9e9c472bae86148c1659b715 |

Metas adapt the repository's existing ink-slash importer with fresh GUIDs and matching spriteID. Intended Single Sprite fileID 21300000/type3, PPU100, center pivot(0.5,0.5), Full Rect, sRGB, source alpha, no mipmaps, clamp, no NPOT scaling and uncompressed default texture. Actual Unity AssetDatabase resolution is unverified. The six-image sequence maps to eight syllable commits as dung/gi/deok/kung/deo/reo/reo/reo, but this worker does not assign that mapping to code or SOs.

## Evidence and limits

SpriteManifest.json consolidates the selected originals, exact prompts/reference paths, SHA-256, GUIDs, dimensions, alpha and approval state. DungPrompt.json records the master generation; a/PromptHistory.json and b/Prompts.json record worker generations and edits. Verification.json is the read-only file inspection produced by VerifyGlyphs.py. Every selected workspace copy matches its built-in original byte-for-byte. PNG integrity, genuine transparent pixels, visible near-opaque dark ink cores and required Sprite metadata passed.

Visible alpha≥32 artwork heights are 76.87%–80.30% of canvas, a 3.43 percentage-point spread; baselines are 89.87%–92.34%, a 2.47-point spread. The 쿵/더 alignment edits reduced the earlier 8.69-point height mismatch. Baseline/framing are consistent by visual review but not pixel-exact typography metrics; bboxes also include nearby droplets. No code resizing or font rasterization was used. 쿵 retains three nonzero trace pixels on the bottom border and 더 nineteen on the left; other selected borders are fully transparent. Worker verification records these low-alpha remnants; they are not cropped glyph strokes.

PoseScopeSnapshot.json and PoseScopeVerification.json confirm nine existing pose PNGs remained byte-identical across this task. Only the owned new JangdanGlyphs and glyph-review trees plus metas were written. No scenes, existing poses, SOs, fonts, runtime scripts, previous image-review records or other workers' source were modified; no commit/staging occurred.

Unity Import, final HUD-size readability over the real battle backdrop, particle lifetime/tint/sorting and Play Mode remain unverified. User approval applies to the image style and individual glyphs after reviewing the six actual PNGs. Game application remains false until explicitly authorized in the consumer workflow.

## Handoff

HandoffRecord.json records local-only delivery. No other-chat send tool was called and no new user chat was created. The coordinator 01a0f5c1-93b1-7193-bc00-8d3dd6c426b4 will read the final result and these paths directly. Receipt of this new glyph set has not been independently confirmed. The final answer in this image chat displays all six selected local PNGs for user acceptance.
