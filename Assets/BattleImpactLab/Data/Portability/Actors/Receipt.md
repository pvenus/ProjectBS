# Portable sample actor and combat boundary

Owned sources are `Scripts/Samples/SpriteBattleActor.cs` and `Scripts/Samples/SampleCombatBridge.cs`. They import only System and UnityEngine, with conditional Input System support. No ProjectBS character, skill, session, party, or EventSystems API is referenced.

## Responsibilities

- `SpriteBattleActor` owns example health, alive/action states, invulnerability, bounded stagger, boss movement/stagger caps, collision sweeps, and depth sorting. Damage needs a valid positive finite amount and a unique receipt/sub-hit pair. Health clamps actual reported damage to remaining HP. Hits preserve the character sprite; death retains an opaque corpse tint.
- `SampleCombatBridge` owns example WASD/arrow movement, F/left mouse basic attacks, Left Ctrl evade, and accepted command execution. The coordinator calls `Tick(now)` with its scaled clock. Frozen clocks or blocked input admit no physical controls or movement. A long frame clamps movement delta and never accumulates collision-blocked evade motion.
- Command admission requires a live actionable player, host input permission, a current coordinator timestamp, a unique receipt, a parent opportunity ID, a callback, and one of eight step indices. Each accepted command synchronously reports exactly one committed attack. Actual hit reports come afterward, independently of whether the cast hit anything.
- `ControlsLocked` prevents ordinary movement/basic/evade during combos. The coordinator owns its value. Command execution remains available while this flag is set. Root actor motion/presentation owns movement per command and hit reactions.
- `IgnoreFocusForAutomatedTests` is compiled only for the editor and bypasses focus only during explicit batch-mode verification. It does not enable input when `InputEnabled` is false.

## Inspector defaults and customization

Assign Player, Targets, and each actor's SpriteRenderer. Configure maximum HP, world movement Rect, movement speed, attack range/depth tolerance, command damage/multipliers, evade distance/speed/invulnerability/cooldown, and boss caps. BlockingLayers defaults to an empty mask, so bounds still apply without scene colliders. Set a blocking mask and non-trigger Collider2D to enable sweeps. Actors sharing a hierarchy root still collide correctly; only the actor's own colliders are ignored.

## Verification

`RunSampleActorChecks.ps1` compiled the actual sources against Unity 6000.3.10f1 API references and netstandard 2.1 in Legacy, InputSystem-only, and Both modes. All three passed. Source guards check dependencies, renderer visibility ownership, coordinator clock ownership, and receipt admission.

Evidence directory: `C:/Users/machal89/AppData/Local/Temp/PortableSampleActors-0677e958581e45918cad5f5ba8470bd6` (first successful run; subsequent current source run is reported by the script).

These checks are compilation/source evidence. Unity Import, physical input, Collider2D sweep behavior, sprite appearance, and actual damage callbacks in Play Mode remain unverified here.
