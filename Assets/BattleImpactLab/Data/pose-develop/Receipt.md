# Rhythm command pose and displacement development

Date: 2026-10-04 (Asia/Seoul). Owner: attack presentation. Scene integration: coordinator.

## Result

Each accepted, actually executed command samples its existing native attack clip into a still panel. `HoldPoseUntilNextCommand` extends that panel through the gap until the next actual command replaces it, bounded by the larger of `PoseGapHoldSeconds` and the existing Step/approved Sprite slot hold. A new basic attack, cancellation, component/event disable, invalid actor, inactive visual root, mode change or approval revocation restores the source. This remains a visual proxy: attack timing, damage, hit admission and animation data retain their existing owners.

`MoveOnCommandCommit` now starts the per-Step added displacement on the confirmed attack rather than during preparation. A duplicate receipt does not replay either the panel or the displacement. Distance is capped by `MaxCommandMoveDistance`; accumulated clock time is capped per physics step by `MaxCommandMotionTickSeconds`, preventing a catch-up leap. `RespectNativeMotion` yields to native skill movement and knockback instead of replacing them. The added movement expires after its expected duration plus 0.25 seconds rather than firing later. Native `MovementMono.ApplyDisplacement` still performs collision and battle-bounds sweeps. Direction is exactly the adapter's resolved direction, preserving Option2 horizontal/depth policy. No new restrictions on walking or evade input are introduced.

The existing renderer force-rendering lease, transactional sampled-image validation, six Sprite slots/user approval gate, enemy native visual ownership and particle hold/fade settings are preserved. The user approved the previously generated six poses on 2026-10-04; the coordinator owns assigning them to Option2. Every new actual commit releases the prior panel even when its next slot is missing, so native fallback playback remains visible.

## Inspector and proposed scene demonstration

Object: `Combo Attack Presentation`, component: `Native Combo Attack Presentation`.

Enable `MoveOnCommandCommit`, `HoldPoseUntilNextCommand` and `RespectNativeMotion`; use `PoseGapHoldSeconds=0.8`, `MaxCommandMoveDistance=1.5`, `MaxCommandMotionTickSeconds=0.05`. Use `PoseMode=AttackPoseSprites` and `AttackPoseSpritesApproved=true` for the explicitly approved six poses, assigning each corresponding slot. Unapproved sets remain off. Missing slots fall back to native playback, and failed proxy creation restores rendering before fallback. Per-Step `HoldComicPose=true`, `ComicSample=0.98`, `ComicHold=0.14..0.18` controls the existing-clip mode.

| Step | Syllable | Proposed MoveDistance | MoveSpeed |
|---|---|---:|---:|
| 0 | 덩 | 0.55 | 5 |
| 1 | 기 | 0.25 | 5 |
| 2 | 덕 | 0.25 | 5 |
| 3 | 쿵 | 0.70 | 5 |
| 4 | 더 | 0.12 | 5 |
| 5 | 러 | 0.12 | 5 |
| 6 | 러 | 0.12 | 5 |
| 7 | 러 | 0.12 | 5 |

These are recommendations for coordinator-owned Option2 scene integration, not an assertion of serialized scene values. Existing other-scene values are unchanged by this owner.

## Verification boundary

`RunAttackPresentationRegression.ps1`: 31 checks passed (existing 23 visibility/approval/mapping checks plus 8 bounded motion/hold checks) and source guards passed. Evidence: `%TEMP%/AttackPresentationRegression-f3c263cef37544bfb7d3b23cf121f2c2`. This executes extracted native visibility method bodies using renderer carriers and the actual pure movement/hold policy. Whole-runtime/editor compilation is delegated to the coordinator after parallel integration.

Unity Import, GPU sampled poses, actual collision, visual quality and Inspector wiring remain unverified by this owner. Play Mode acceptance: execute eight syllables; each actual commit changes the panel, the previous panel survives preparation, panel follows a bounded lunge; verify last roll releases by timeout, pause/hitstop freeze the battle-clock budgets, no jump after a stall, wall/depth/evade coexistence, basic/cancel/disable/death/source-root-off restores without ghosts, and existing ink hold/fade remains intact. Successful grading is input acceptance; effects still follow the actual attack commit.

