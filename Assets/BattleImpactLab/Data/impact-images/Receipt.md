# Variant 1 — Impact images receipt

Status: four generated raster assets delivered for coordinator / attack-worker integration on 2026-10-01. Unity Import and Play Mode are pending. Korean mirror: [Receipt-ko.md](Receipt-ko.md).

## Deliverables

Four separate built-in `image_gen` calls generated four distinct PNGs. No sprite sheet slicing, HTML/SVG asset substitution, CLI/API fallback, Python image editing, resizing or conversion occurred. The original PNGs were copied byte-for-byte from the built-in generated_images directory, with originals retained.

All four are 1254 × 1254 RGBA PNGs. Exact prompts and original paths: [PromptSet.json](PromptSet.json). Consumer paths, GUIDs and intended Sprite main fileID: [SpriteManifest.json](SpriteManifest.json). Read-only Pillow inspection / static metadata evidence: [Verification.json](Verification.json).

Paths below are relative to `Assets/Prototypes/BattleImpactLab/Art/ImpactSets/`.

| Asset | Relative PNG path | GUID |
| --- | --- | --- |
| ink-slash | `Ink/ink-slash-v1.png` | `d368d1823cf447d2bf310af55036f25f` |
| ink-impact | `Ink/ink-impact-v1.png` | `46a3d25a2f8a48f9b26a446f35bb2c20` |
| comic-slash | `ComicSfx/comic-slash-v1.png` | `64594b923901412e8f033c608b2e99e0` |
| comic-impact | `ComicSfx/comic-impact-v1.png` | `857266035fd24ca3b087e52aeef23c14` |

Every intended Sprite reference uses `fileID: 21300000`, `type: 3` and the listed GUID. This expected Single Sprite identity has not yet been resolved by Unity's AssetDatabase.

## Sprite import contract

Metas were adapted from the repository's existing prototype sprite `Assets/Prototypes/StageStoryDemo/Art/Board/Chapter1MapUnderlay.png.meta`. BattleImpactLab contained no existing PNG sprite meta when work started. Differences are Single Sprite (`spriteMode: 1`), empty slicing table, intended `internalID: 21300000`, no generated physics shape and uncompressed default texture data to preserve thin ink edges.

Settings: `textureType: 8`, source alpha / `alphaIsTransparency: 1`, sRGB, mipmaps disabled, bilinear filtering, clamp wrap, NPOT scaling disabled, 2048 max texture size, center pivot (0.5, 0.5), 100 pixels per unit, Full Rect mesh. Native sprite dimensions at PPU 100 are 12.54 × 12.54 world units; the consuming attack presenter owns display scale, tint, timing, sorting and animation. Use each set's slash + impact pair together. These are still images; playback is the consumer's responsibility.

## Static and visual verification

PASS: four distinct SHA-256 hashes; each source and workspace copy match exactly; PNG integrity; RGBA channels with real alpha range 0–255; both fully transparent and partially transparent pixels; required Single Sprite metadata fields.

Fully transparent canvas coverage: ink-slash 80.30%, ink-impact 65.91%, comic-slash 82.24%, comic-impact 70.32%. Dense artwork contains substantial near-opaque pixels (alpha ≥ 240); partial alpha includes brush grain and antialiasing.

The strict all-zero outer-edge check found trace alpha 1/255 pixels on ink-impact's left/bottom edges (9/11 pixels) and comic-impact's bottom edge (30 pixels). Other outer edges are completely transparent. No source cleanup was applied. This is recorded rather than claimed as a perfectly empty border.

All four actual saved PNGs were visually inspected on white and dark backgrounds at large preview size and at 96 px. The browser loaded all 16 preview instances at native 1254 × 1254. Shapes are recognizably slash / radial hit, with no visible text, character, weapon, frame, watermark or baked scenery. Ink shares black dry-brush / ivory accent vocabulary; ComicSfx shares creme/pale-gold fills and black graphic strokes. Dark-background ink relies on narrow ivory contours; ink-impact's black core and flecks lose contrast at small size. Runtime contrast and speed remain an integration review item.

[Preview.html](Preview.html) displays the real PNGs on review-only white/dark CSS backgrounds. [Preview-render.png](Preview-render.png) is the browser's saved full-page screenshot; it is diagnostic evidence, not a gameplay sprite.

## Handoff and limits

This worker owns only Art/ImpactSets, Data/impact-images and their metadata. No Scenes, Scripts, Editor, production assets or shared contracts were modified. No commit/staging performed.

The coordinator and attack worker must import in Unity, confirm each GUID resolves to a Sprite with main fileID 21300000, check Inspector alpha settings / thin edge fidelity, consume the two independent style sets, and verify sorting, scale, lifetime and bright/dark background readability in the independent test scene. Static checks and browser compositing do not establish Unity Import or Play Mode success.

