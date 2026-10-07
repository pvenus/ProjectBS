# BattleImpactLab

Folder-based Unity sample for jangdan command combos, moving rhythm notes, Seojin stop-motion poses, attack movement, hit reactions, ink and camera/flash effects. All scripts and sample assets live in `Assets/BattleImpactLab`. No asmdef/asmref, ProjectBS runtime DLLs, GameSession/skill SOs or modifications to `Assets/Scripts` are required.

## Import and run

1. Copy the **complete `Assets/BattleImpactLab` folder and `Assets/BattleImpactLab.meta`**, retaining internal `.meta` files, into another project's Assets directory. Or use Unity **Assets > Export Package** on this folder and import the `.unitypackage`.
2. Verification Editor: **Unity 6000.3.10f1**. Standard built-in Animation, IMGUI and Physics 2D modules are required; the verification project also enables Image Conversion. No third-party package is mandatory. If the new Input System is installed/enabled its conditional path is used; Legacy and Both are also supported.
3. Open `Scenes/BattleOption2.unity` and Play: **Space** starts; **J K K L I I I I** executes eight syllables. **F / left mouse** basic attack; **WASD / arrows** move; **left Ctrl** evade; **C** cancel.
4. Select **BattleImpactLab - settings and coordination** for settings/adapters/effects. Select **Command board - adjust Anchor and PixelOffset** to tune the notes. A Korean font is bundled.

`BattleOption1` compares sequence input, `BattleOption3` the sweep gauge, and `BattleImpactLab` is an alias of the selected moving-note sample. These newly constructed portable scenes use the actual Chapter 1 background, Seojin and raider sprites. They use sample combat rather than ProjectBS's entire chapter/session/enemy-AI flow. Previous native scenes/code/hooks are passive text in `Archives/ProjectBS`.

## Feature folders

| Folder | Responsibility |
| --- | --- |
| Scripts/CommandCombo | Profiles, four-grade judgement, eight syllables, start rules/input |
| Scripts/CommandUI | Input intent and commands/notes/gauge display only |
| Scripts/AttackPresentation | Approved pose leases and per-step movement/reaction/particles |
| Scripts/ActorMotion | Movement/depth-aim policies and optional general motion controller |
| Scripts/HitFeedback | Committed syllable HUD and proven-hit slash/ink |
| Scripts/ScreenEffects | Zoom, shake, flash and effect options |
| Scripts/Coordination | Shared clock, judgement connection, attack queue, cancellation, events |
| Scripts/Adapters | Host-facing BattleActorBridge / BattleCombatBridge contracts |
| Scripts/Samples | Replaceable sprite actor and sample combat |
| Scenes / Art / Data / Prefabs | Portable demos, images/font, tuning/provenance/checks, reusable UI |
| Editor / Tests | Authoring tools and verification |
| Archives/ProjectBS | Historical native implementation as noncompiled text |

Runtime uses normal Assembly-CSharp. Existing `Native*` class/field names and moved script GUIDs are retained for Inspector continuity, but those implementations no longer depend on ProjectBS classes. `FeatureCatalog.json` describes the live layout. Earlier dated Data receipts describe historical implementations, not current validation.

## Connect a host game's combat

```mermaid
flowchart LR
 UI[Command UI intent] --> Coordinator[ComboCoordinator]
 Coordinator --> Judge[CommandCombo judgement]
 Judge --> Coordinator
 Coordinator --> Combat[BattleCombatBridge]
 Combat --> Actor[BattleActorBridge]
 Combat -->|actual commit and positive damage| Coordinator
 Coordinator --> Events[Presentation events]
 Events --> Pose[Poses and reactions]
 Events --> Screen[Zoom shake flash]
 Events --> Hit[Hit feedback]
```

Subclass the two bridges in your own feature folder; assign the combat bridge to `ComboCoordinator.Combat` and an ICommandView component to `CommandView`. No global hooks or judgement changes are needed.

- The coordinator owns timing/judgement/queueing. `TickSimulation(delta)` supplies `Combat.Tick(now)` before dispatch. Set `DriveAutomatically=false` if your host supplies scaled delta once per frame.
- `TryExecuteCommand` returns admission only. Invoke its callback **once when the attack actually commits**, preserving receipt/parent/step/caster. Stamp all actual commit/damage cues with the latest supplied shared clock. Admission without execution times out; duplicate/stale callbacks do not create presentation or damage.
- Protected `ReportBasic`/`ReportDamage` report actual basic commits/finite positive damage. Command damage follows its committed callback and retains `CommandReceipt`. Host producers own contact/subhit dedup. This sample maps one successful key to one attack/subhit.
- Actor `IsAlive` validates targets independently of `CanAct` (stagger blocks actions). `CanMove` gates voluntary caster movement. `SweepMove` also handles forced enemy reactions and returns actual displacement after host collisions/bounds; stagger must not automatically block forced reactions. The host implements authoritative stagger/boss/existing-motion rules.
- A later failed key stops input but drains earlier accepted attacks. Explicit cancel, lost readiness, disabled coordination or input block cancel queued/preparing execution. Pause freezes the shared clock and cancels pending attacks; an active opportunity without pending attacks remains frozen. Completion never adds an attack.
- ManualAction uses Space. Parry requires a confirmed producer calling `NotifyParry(receipt)`. CriticalHit consumes confirmed outgoing positive critical damage, excluding command children. Start rules are snapshotted before Play.

## Inspector tuning

- NativeGameSettings: SequenceOnly/Rhythm, ComboStart, Perfect/Good/Bad windows, minimum attack spacing. **Bad activates its attack**.
- ApproachingNotesView: Anchor/PixelOffset, rail/note/target size, ApproachSeconds, CurrentPhrase exposure. 더/러/러/러 share one phrase rail.
- NativeComboAttackPresentation: approved six pose slots, Steps[0..7] movement distance/speed/stagger/gather/knockback/boss caps; ParticleScaleMultiplier/ParticleOpacity; OverrideParticleTiming + **ParticleHoldSeconds** for full opacity, ParticleFadeSeconds for fade.
- SharpContactFeedback: EffectOpacity, **EffectHoldSeconds**, EffectLifetime, SlashLength/Width and InkDotCount/Radius. Assign FontOverride or Profile.Font in custom setups.
- NativeScreenPresentation: CommandFlash.Alpha/Duration; UseCommandStepEffects and per-step flash/shake/zoom settings; basic/hit/zoom/shake switches. Individual effect objects/components can also be disabled.
- CommandRhythmTextPresenter: FontSize, Lifetime, HoldSeconds, offset, PopScale. The six prior v2 poses remain approved. The new glyph set remains **unapproved/unassigned**.

## Verification and Git scope

`Editor/Samples/PortableImportVerification.RunBatch` rebuilds scenes and checks dependency closure, actual Play Mode commits/damage/visibility, pause, explicit physics-step motion, real Collider2D sweep and adversarial async adapters. Run only in an isolated verification copy: it rebuilds samples and exits that Editor. The normal **Tools > Battle Impact Lab > Open Portable Rhythm Sample** menu opens an existing scene.

`Editor/Packaging/VerifyPortableFolder.ps1` checks layout/GUID/serialized-reference closure and compiles against installed Unity APIs without ProjectBS DLLs. Current results and the separate physical-input/visual boundary are in `Data/Portability/Receipt.md`.

Commit/export scope is this folder and its root `.meta`; unrelated repository changes are excluded. The runtime sample has no mandatory file dependency outside that scope. Standard Unity built-in modules are required; integrating the host's full battle flow requires its own bridge implementation.
