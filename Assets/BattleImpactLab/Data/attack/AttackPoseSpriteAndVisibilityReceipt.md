# Attack pose Sprites and victim visibility follow-up

Korean mirror: [AttackPoseSpriteAndVisibilityReceipt-ko.md](AttackPoseSpriteAndVisibilityReceipt-ko.md). Updated 2026-10-01. Owner chat: Battle - 캐릭터 공격 연출 (`01a0f69b-7dd5-71b0-935f-b74001bc552a`), already in 비나리 - Battle. Coordinator: `01a0f5c1-93b1-7193-bc00-8d3dd6c426b4`.

## Visibility defect and correction

The old `Damaged` path added a victim `Pose` with no clip. It copied current Sprite/renderer/shader state and set every victim original renderer's `enabled=false`, without proving the clone could render. This interacted with the existing Chapter 1 `NpcVisualScalePresentationMono` in `Assets/Scripts/Actor/Character/presentation/NpcCastGroundConeTelegraphMono.cs`: the native owner's original source is disabled while its `__NpcVisualScaleProxy` is enabled. If another owner disables both, the native `ApplyPresentation` captures `sourceEnabledBeforeProxy=false` because its proxy appears disabled. Restoring the lab snapshot leaves that contaminated native baseline in place, so the next native tick disables the proxy again. This persistent-hidden state is reproduced by executing the native method bodies with lightweight renderer carriers. The specific reported user's frame has not been reproduced in Unity.

`CharacterManager` applies this native scale presentation to black-cloth/chain-dragger raiders. Native `AnimationMono.UpdateAttackDisabledCcPresentation` selects the AttackDisabledCc clip while stunned and restores idle afterward. Reviewed chain-dragger `stun.v2.anim` has four non-null Sprite keys and flipX, without an enabled/alpha curve. ShaderControllerMono's HitFlash/StunBlink adjusts rim/pulse rather than directly disabling the renderer. These remain native owners; no production source was edited here.

Correction: victims receive only real native stun, displacement and receipt-filtered impact particles. Victim pose/clone creation is removed entirely. Attack leases never write a source `renderer.enabled`; validated replacement visuals temporarily use `forceRenderingOff`, preserving native visibility baselines. Sampled attack poses reject null clips and missing/disabled/null Sprite sources, validate a visible replacement before suppression, and return to native body playback on failure. Sample failure cannot hide originals. Only our proxy enabled flag may be changed. Original shader/CC owners continue to tick.

## Six approved Sprite slots

`PoseMode`: `NativeAttackPoseMode.Default` (existing clip-end pose) or `AttackPoseSprites`. `AttackPoseSpritesApproved` defaults false. No image loading, folder scanning or automatic assignment was added for attack poses. The image chat `01a0f6db-978a-77e2-b660-e6baebad0270` owns generation and direct user approval; the coordinator may wire approved assets afterward.

Public slots: `DungPose`, `GiPose`, `DeokPose`, `KungPose`, `DeoPose`, `ReoPose`, each `NativeAttackPoseSpriteSlot` with `Sprite`, `Offset` (world XY from captured native visual center), `WorldHeight` (default 1.8), `Mirror` (Off/AttackDirection/NativeFacing) and `Hold` (default .12s). WorldHeight normalizes differing canvas/PPU sizes. Sprite mode uses a fresh SpriteRenderer rather than copying native hit/dissolve shader state. `PoseSlot(int stepIndex)` selects a slot; missing/invalid Sprite, nonpositive dimensions/hold or absent approval returns to native animation. Global ComicPose and per-step HoldComicPose remain the replacement toggles.

| Command step | Syllable | Slot |
| --- | --- | --- |
| 0 | 덩 | DungPose |
| 1 | 기 | GiPose |
| 2 | 덕 | DeokPose |
| 3 | 쿵 | KungPose |
| 4 | 더 | DeoPose |
| 5, 6, 7 | 러 | ReoPose reused |

`UsesPoseReplacement(NativeAttackCue cue)` is the current adapter gate: it checks component/step settings, combo cue, native actor/visual availability and actual clip or approved slot readiness. The coordinator updated adapter Starting to use it before skipping full body playback, and rechecks before commit so approval/slot changes during preparation restore native body playback. Actual `CommandCommitted` shows the replacement immediately; no input-only pose or guessed damage contact is created. Misses can show committed attack poses, but victim reactions/impact particles still require actual positive damage and an exact token.

Holds clear on expiry/new actual attack/basic/cancel/disable/death/CC/transition/completion. Source visual root or ancestor disable clears even an unparented Sprite proxy; inactive holds are removed rather than recreated by TickVisuals. Re-enabling never replays them. Switching mode or revoking image approval clears the old image hold. `forceRenderingOff` restores only the values borrowed by this lease, leaving native `.enabled` unchanged.

## Files and evidence

Modified: NativeAttackPresentationSettings.cs, NativeComboAttackPresentation.cs, NativeSpritePoseLease.cs, NativeComboAttackPresentationEditor.cs and bilingual receipts, within owned folders only. Added: Scripts/AttackPresentation/NativeAttackPoseSelection.cs; Editor/AttackPresentation/RunAttackPresentationRegression.ps1; Editor/AttackPresentation/AttackPresentationRegressionHarness.cs.txt and this bilingual receipt, all with metas. Component GUID remains `44448a987c0047c999acd8fc3fa1375e`; new selector GUID `d034ae8d3866433782790fc39a156383`, regression runner `465b3eff0837492d8a608b31f68aa00c`, text harness `ab16ee3446f7439186aebaecf48b83e7`.

`RunAttackPresentationRegression.ps1`: PASS 23 checks. The runner extracts actual current native `ApplyPresentation/RestoreAndHide` method bodies and executes them with renderer carriers: old lease contamination, no-victim-lease stability, render-only suppression and correct native restore. It also executes the actual production pose selection code for all eight steps, unsupported steps, missing/unapproved slots, Default clip fallback and disabled/missing visual conditions. Source guards reject victim pose creation, writes to native enabled, suppression before validation, inactive-root ghost survival and TickVisuals replay. This is standalone logic/source verification, not GPU rendering. Evidence: `C:/Users/machal89/AppData/Local/Temp/AttackPresentationRegression-d84908c943434f229ac653a50a4db052/`.

`RunAttackPresentationStaticValidation.ps1`: final whole-native-runtime plus owner Inspector static compilation PASS, Unity6000.3.10f1 references. Evidence: `C:/Users/machal89/AppData/Local/Temp/AttackPresentationValidation-8c03567c9f774a79816923c22813d836/`. Coordinator owns the final shared integration compile and scene serialization. No scene, adapter, shared event, native gameplay source or art was edited by this worker.

Next Unity check: restart the copied BattleImpactLab scene, repeatedly hit black-cloth and chain-dragger enemies and check visible body during/after native stun; cancel and disable presentation mid-hit. Confirm Default mode still displays all eight committed poses. With approval false or a missing Sprite, native body must remain visible and play normally. After the user approves six images, coordinator assigns slots and enables Sprite mode/approval; check matching poses, the three reused 러 commands, world size/mirror/offset, pause/disable/death, visual-root-only disable/re-enable and no old pose replay. Image approval/application and Unity visual acceptance remain pending.
