# Variant 1 native attack presentation receipt

Korean mirror: [AttackPresentationReceipt-ko.md](AttackPresentationReceipt-ko.md). Updated 2026-10-01.

Current follow-up: [AttackPoseSpriteAndVisibilityReceipt.md](AttackPoseSpriteAndVisibilityReceipt.md) records the victim visibility fix, renderer ownership change and approval-gated six-pose system. It supersedes the first increment's victim visual-freeze implementation and adapter helper.

Owner: attack presentation work chat `01a0f69b-7dd5-71b0-935f-b74001bc552a`. Coordinator: `01a0f5c1-93b1-7193-bc00-8d3dd6c426b4`. Only `Scripts/AttackPresentation`, `Editor/AttackPresentation`, `Data/attack` and their metas were written by this worker. No scene, Integration, Effects, ScreenPresentation, CommandUI, production scripts, generated SOs or art importers were changed by this worker. Existing dirty work was preserved; no staging/reset was performed.

## Public integration surface

`BattleImpactLab.NativeComboAttackPresentation` is a MonoBehaviour with public `NativePresentationEvents Events`, independent `Movement`, `Reactions`, `ComicPose`, `Particles` switches, `Steps[8]`, `SpriteSet`, `InkImpactSprites`, `ComicImpactSprites`, `CustomImpactSprites`, `MaxParticles`, `ReceiptLifetime`, `MaxStaggerApplicationsPerCombo`, read-only `ActiveParticleCount`, `UsesComicPose(int stepIndex)` and `Clear()`.

`NativeAttackStepPresentation` exposes `MoveDistance`, `MoveSpeed`, `HitStaggerSeconds`, `KnockbackDistance`, `GatherDistance`, `ReactionSpeed`, `GatherStopRadius`, `BossDistanceCap`, `BossStaggerCap`, `HoldComicPose`, `ComicSample`, `ComicHold`, `ParticleScale`, `ParticleLifetime`, `ParticleColor`, `HitSpriteOverride`. `NativeHitSpriteSet` values are Ink, ComicSfx, Custom. Step override wins over the selected Sprite array. Missing sprites produce no substitute impact image. Inspector includes a reversible assignment button for the generated impact paths; it never changes importers.

Latest contract: J K K L I I I I emits eight native attacks, one per syllable: 덩 기 덕 쿵 더 러 러 러. All eight default step profiles hold the end pose on actual commit, with `.98` normalized sample and `.12s` hold. Each step can disable this. The `.98` sample avoids sampling a looping clip exactly at its length. These are initial Inspector defaults, not measured animation authoring proof.

Coordinator wiring: attach the component to the copied scene's options group, assign Events, and assign the adapter's `AttackPresentation` reference. Use `UsesPoseReplacement(cue)` to decide whether the actual clip/approved Sprite replacement is ready; `UsesComicPose(step)` is the legacy Default-mode helper only. `CommandStarting` prepares movement/receipt only; `CommandCommitted` samples the body proxy or displays an approved Sprite immediately with the same timestamp as HUD/flash. The next command's preparation preserves the previous committed pose until hold expiry or the next actual commit. A minimum `.12s` interval between commits is recommended for fast I steps; coordinator owns queue spacing and scene serialization.

## Provenance and actual reactions

Read-only investigation found the existing `SkillUseContext.ComboToken → ProjectileRuntimeData.comboToken` chain, including runtime data copies in resolver/factory. This worker proposed the minimum native extension, which the coordinator applied: `CharacterDamageRequest.sourceExecutionToken`, set from `runtimeData.comboToken` by `ProjectileHitHandler.BuildDamageRequest`. The coordinator forwards it unchanged as `NativeDamageCue.CommandReceipt`. Starting and committed receipts match the actual `token + ":sub:0"` sent to native UseSkill.

Consumer gates: positive damage, exact unexpired receipt, matching caster/attacker and target CharacterManager root. Dedup is receipt plus target root. Missing provenance never falls back to the latest step. Misses, rejected casts and zero damage produce no reaction/impact particles. Lethal successful damage can produce the impact sprite; corpses receive no added reaction.

Actual added stun uses native `Mouse3CrowdControlPolicy.ResolveDuration`, then `SetStat(StunDuration, max(existing, resolved))`. Boss duration is capped by `BossStaggerCap`. At most `MaxStaggerApplicationsPerCombo` (default 3) successful added stun applications occur per target/opportunity; counts survive unlimited SequenceOnly waiting while that opportunity remains active. Existing native skill CC remains in charge and can independently impose a longer stun. Disabling Reactions stops future applications and removes this worker's displacement queue. Victim visual snapshots were removed in the follow-up; native CC animation/hit-flash/stun-blink retains exclusive victim renderer ownership. Successfully applied native stun expires through the native status tick; it is never rolled back or deleted because another owner may have written the same stat.

Knockback/gather distance uses native resistance, a shared summed boss distance cap for both contributions in one receipt, and a snapshotted caster center with gather stop radius. Knockback then gather uses one ordered motion queue per actor. Shared `Ticked` clock deltas accumulate once; `FixedUpdate` at execution order 20000 consumes the budget once through native `MovementMono.ApplyDisplacement`. This API uses collider casts and the native MORPG sweep. Basic attack cues only clear presentation-owned caster motion/pose and never add movement. Native collision blocking may shorten the requested distance. No damage, hitbox, judgement or opportunity is generated here.

## Pose and cleanup evidence

`NativeSpritePoseLease` is attack-only. Default mode copies Transform/SpriteRenderer data into a presentation-only hierarchy; it does not clone gameplay scripts, Animator, colliders or events. `BodyClip.SampleAnimation` targets that hierarchy, then root transform is restored to the native visual root every frame, discarding sampled root motion. Valid replacement rendering is checked before suppressing originals through `forceRenderingOff`; source `renderer.enabled` is never written. Proxy sorting follows native layer/order. Native AnimationMono/control components, animator speed and coroutines are never changed by this worker.

Hold expiry, new actual commit, native basic commit, cancellation, source-bus disable/replacement, battle completion, actor death/transition/CC, own component/GameObject disable and destroy release proxy renderers and clear queued effects. OnDisable restores this worker's original `forceRenderingOff` values synchronously and deactivates transient roots before Destroy. Visual-root/ancestor disable clears and removes the hold, so re-enable cannot replay it. Clear removes all receipts/contact keys. No input/movement/facing lock is acquired. Native movement stopped by ApplyDisplacement is not resumed from a stale snapshot; the native input/AI owner issues its next action normally.

## Files and GUIDs

| File | meta GUID |
| --- | --- |
| Scripts/AttackPresentation/NativeComboAttackPresentation.cs | `44448a987c0047c999acd8fc3fa1375e` |
| Scripts/AttackPresentation/NativeAttackPresentationSettings.cs | `cd83393f611745feb92332c4ae80f284` |
| Scripts/AttackPresentation/NativeSpritePoseLease.cs | `2adc9f8688a04cdd82796a6d94c4a36e` |
| Editor/AttackPresentation/NativeComboAttackPresentationEditor.cs | `a4f6b40c9799448b8572f69a18cf0729` |
| Editor/AttackPresentation/RunAttackPresentationStaticValidation.ps1 | `552c2c96bf654ab689f0d0915a316241` |
| Data/attack/AttackPresentationReceipt.md / -ko.md | See adjacent generated metas |

Coordinator/image worker owns Sprite importing/scene assignment for the four `Art/ImpactSets/Ink/ink-{impact,slash}-v1.png` and `Art/ImpactSets/ComicSfx/comic-{impact,slash}-v1.png` files. Each Inspector assignment creates a two-Sprite array, with deterministic round-robin selection on confirmed contacts. Enum or per-step Sprite override swaps the contact set. Generated files are 1254px at PPU100, so default `ParticleScale=.15` makes the full Sprite about 1.88 world units wide. This is an initial size for runtime tuning. Local image inspection found ComicSfx's yellow-white burst brighter than the Ink dark burst; contrast over the actual Chapter 1 backdrop remains unverified.

## Validation boundary and next action

`Editor/AttackPresentation/RunAttackPresentationStaticValidation.ps1` compiles the actual whole Assembly-CSharp source/reference set plus all new prototype runtime sources, then this owner's Inspector against that freshly compiled native assembly and Unity Editor APIs. Final PASS on 2026-10-01 with Unity 6000.3.10f1 references / Roslyn .NET 8.0.300 after Sprite size/assignment and renderer layer/property-block preservation adjustments. Evidence output: `C:/Users/machal89/AppData/Local/Temp/AttackPresentationValidation-ce66576d028f4f48b9df0dbf4796179e/`. Every owned asset has an adjacent meta; the component GUID occurs in only its own asset meta. Later coordinator source edits require a fresh final integration check.

Unity Import, Inspector interaction, Play Mode, animation clip path compatibility, final imported Sprite scale/sorting, physics/input coexistence and perceived timing remain unverified. This is implemented/static-compiled code, not runtime visual acceptance. Per-contact GameObjects and proxy hierarchies are transient and bounded for this prototype; there is no production pool.

Coordinator's next action: wire the module in the copied `BattleImpactLab.unity`, import the generated Sprites and run Play. Check all eight committed end poses; compare a miss with a positive hit; adjust step movement/stun/knockback/gather and switch Ink/ComicSfx; then disable component/options GameObject mid-hold and during pause, re-enable, and confirm native body visibility/control returns with no old effects. Check wall/map bounds, resistant/boss targets, repeated roots and existing native stun preservation. Coordinator owns final integration and user acceptance.
