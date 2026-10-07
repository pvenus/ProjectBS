# Battle common image review receipt

Korean mirror: Receipt-ko.md. Task: common battle images. Updated 2026-10-01. User acceptance: pending. No scene, existing Sprite, runtime code or generated SO was assigned or changed by this image worker.

## Selected deliverables

Two Korean HUD concept PNGs are 1536 × 1024 RGB. Six transparent pose PNGs are uniformly 1254 × 1254 RGBA with actual alpha 0–255. The built-in tool did not return the requested 1536-square pose canvas; original dimensions and bytes were retained. Six v1 pose versions remain for provenance; eight selected deliverables are listed in SpriteManifest.json. All fourteen workspace PNGs were generated with built-in image_gen, including targeted tool edits. No CLI replacement, code-drawn artwork, Python image editing, resizing or alpha manipulation was used.

Paths below are relative to Assets/Prototypes/BattleImpactLab/Art/ReviewRequests/.

| Asset | Selected path | PNG meta GUID |
| --- | --- | --- |
| Rhythm option 1 | RhythmUI/rhythm-option-1-v1.png | eeba9e5ff63947569940028a2dc8b361 |
| Rhythm option 2 | RhythmUI/rhythm-option-2-v1.png | ba228f7989554021af84c9fa24e15d05 |
| Dung | SeojinPoses/A/seojin-dung-v2.png | 3259afbd791f4cf8b5446cb3a7e4c123 |
| Gi | SeojinPoses/A/seojin-gi-v2.png | 5de4457df118453e9c049f6fad12cff1 |
| Deok | SeojinPoses/A/seojin-deok-v2.png | 8664ca6f6dab4dba8e6186c8b3df9db0 |
| Kung | SeojinPoses/B/seojin-kung-v2.png | b3392025d6104ff1a290223c1bddb47f |
| Deo | SeojinPoses/B/seojin-deo-v2.png | 12bc9d0592c745b1b5fa6e07bbfb26e0 |
| Reo | SeojinPoses/B/seojin-reo-v2.png | 19b387888a5f40f8b4481d7fdc88d0bd |

Intended Single Sprite identity: fileID 21300000, type 3, PPU 100, center pivot (0.5, 0.5), Full Rect, sRGB, no mipmaps, clamp, source alpha, no NPOT scaling, uncompressed default texture. This is a static importer contract; Unity AssetDatabase resolution remains unverified.

## Concept interpretation

Both drawings show J K K L I I I I / 덩 기 덕 쿵 더 러 러 러. Option 1 shows fixed keys and left-to-right fill, including broad Perfect/Good/Bad activation. Option 2 shows moving notes into the fixed right circle, successful-key input as the gauge replacement trigger, one currently exposed key, and a shared I-four-syllable gauge.

The full sequence table at the top of option 2 is explanation-only; it is not the active HUD. The option 1 label 4.1 seconds is a concept example. Native offsets were consulted for proportional positions, but future rhythm-mode total duration/windows are not approved implementation values. The decorative accuracy/result wording does not establish a damage bonus: the existing judgement display is visual and no bonus implementation was verified. The coordinator independently inspected both system concepts and agreed the core mechanics are correctly communicated.

## Identity, quality and evidence

The character SO and linked right-facing idle PNG, existing portrait and actual jangdan active5/6/7/8 PNGs were inspected as identity/action references. Canonical character JSON independently confirms Seojin, Player/SoldierBase and scale .3. IdentitySpec.md records costume, body proportion, weapon and viewpoint. Pose choreography proposes distinct committed actions matching native skill semantics; it is not proof of native animation timing. Same character identity, muted watercolor/ink, right-facing view, canvas dimensions and import pivot are maintained. Pixel-exact body size and foot alignment are not guaranteed by image generation; Gi's rising sword and Reo's wide follow-through use more canvas, and Deok has a foreshortened blade. Runtime WorldHeight/Offset tuning remains a consumer review item.

All eight selected originals/copies match SHA-256. VerifyImages.py inspected PNG integrity, actual dimensions, alpha, near-opaque artwork, edge pixels and metadata; Verification.json records results. Six pose canvases are 70.11%–78.06% fully transparent, with substantial alpha ≥ 240 artwork. Strict zero-alpha outer borders are not universal: Gi has seven trace pixels at the bottom and Deo one at the left. Other selected pose borders are fully transparent. The recorded vivid RGB heuristic found fringe/speck remnants at alpha ≤ 4/255; none meets alpha ≥ 32. Raw image inspection can show these more strongly than ordinary alpha compositing. Source bytes were preserved rather than edited by code.

Root visually inspected the actual two HUDs and six selected pose PNGs. Full bodies/weapons remain inside frames, with no baked character text/HUD/backdrop. Margin cleanup improved Gi/Deok/Deo/Reo but does not promise a uniform numeric margin at every pose extremity. The review decision is the user's: choose UI option 1/2 and approve/revise individual poses.

## Authorized handoff and validation boundary

Intended recipients: coordinator 01a0f5c1-93b1-7193-bc00-8d3dd6c426b4, rhythm UI 01a0f5c3-a6d2-7440-932f-728c7b18b156, attack presentation 01a0f69b-7dd5-71b0-935f-b74001bc552a. The outbound batch was interrupted by the user before any result returned, so actual delivery is unknown. The coordinator then explicitly confirmed reading and accepting all eight images and documents directly and instructed this worker to stop further outbound calls. HandoffRecord.json records these facts. No additional user chat was created; three subagents worked in this image chat.

Attack slots are Dung/Gi/Deok/Kung/Deo/Reo; eight commits use Dung/Gi/Deok/Kung/Deo/Reo/Reo/Reo. Attack presenter approval should remain false until explicit acceptance. Do not auto-discover or assign these assets from this handoff. UI rhythm changes await option selection. Unity Import, Inspector, final Sprite scale/sorting, alpha compositing over the real combat backdrop and Play Mode remain unverified. File validation does not establish runtime acceptance.
