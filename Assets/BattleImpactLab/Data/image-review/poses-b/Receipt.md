# Seojin poses B review receipt

Korean mirror: Receipt-ko.md. Task: common battle image review, 2026-10-01.

Status: pending user approval. Final selection is v2; v1 files and Manifest-v1.json/Verification-v1.json remain preserved. No scene, existing Sprite, source code, SO or runtime assignment changed.

The built-in image_gen tool generated three individual transparent poses using the inspected authoritative idle frame and portrait. The inspected native jangdan active_5 frame-09 and active_8 frame-02/frame-07 supplied action semantics. NativeCommandPattern mapping is Kung=L/active_5 hit1, Deo=I/active_8 hit0, Reo=I/active_8 hits1/2/3. Reo is a repeated sword follow-through, not a somersault.

| Asset | Art proposal | GUID |
|---|---|---|
| seojin-kung-v2.png | Planted two-handed downward finishing cut | b3392025d6104ff1a290223c1bddb47f |
| seojin-deo-v2.png | Low forward draw-cut opening | 12bc9d0592c745b1b5fa6e07bbfb26e0 |
| seojin-reo-v2.png | Low lateral follow-through, reused three times | 19b387888a5f40f8b4481d7fdc88d0bd |

PNG files are in Assets/Prototypes/BattleImpactLab/Art/ReviewRequests/SeojinPoses/B. Each is a byte-identical copy of the selected built-in original. Reo received one targeted built-in correction to remove the extra sheathed sword handle while retaining its empty scabbard; the first generation and final correction paths are recorded in prompts.json and Manifest.json.

Read-only Pillow inspection measured all three as 1254x1254 RGBA with alpha extrema 0..255. Requested size was 1536x1536, and no code resizing was performed. SHA256, source equality, alpha counts, frame-edge pixels and threshold bounds are in Verification.json. Final Kung and Reo have zero nonzero edge pixels; Deo has one with alpha=1. The v2 built-in edits requested neutral edge cleanup and wider framing for Deo/Reo. The strict vivid RGB detector found maximum alpha3/255 for Kung and Deo, alpha2/255 for Reo, and zero vivid pixels at alpha>=32. Raw preview can exaggerate these trace colors.

At alpha>=32, left/top/right/bottom margins are Kung 11.80/5.42/4.07/5.98%, Deo 6.46/13.48/3.11/10.29%, and Reo 5.02/8.13/3.43/8.69%. Full body and weapon remain contained. The requested minimum5% margin was not fully achieved on the right by Deo/Reo; this is recorded rather than claimed as passed.

Visual review via view_image confirmed distinct committed poses, the same face/costume/watercolor direction, full body and whole sword, one sword, and no text, HUD or background. Pose-dependent body bounding boxes and foot positions differ. Fine watercolor edge specks remain in original bytes. These are review assets; Unity Import, Inspector and Play Mode remain untested.

PNG metas adapt the existing ink-slash-v1.png.meta with fresh GUID/spriteID, Single Sprite, intended fileID 21300000, center pivot and PPU100. Owned folder metas are present. Only the owned B art folder and poses-b data folder were written.

Handoff: root image coordinator receives Manifest.json, paths, GUIDs, measured dimensions and edge notes. User-facing chat deliveries to battle integration and attack presentation are recorded by the root coordinator. User approval remains required before runtime application.
