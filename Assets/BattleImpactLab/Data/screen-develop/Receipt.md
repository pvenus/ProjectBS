# Option 2 development — committed combo screen presentation

Korean mirror: [Receipt-ko.md](Receipt-ko.md). Task date: 2026-10-04 (Asia/Seoul). Owner: delegated screen presentation worker. Next owner: coordinator for scene integration and independent review.

## Scope and authority

Only `Scripts/ScreenPresentation/NativeScreenPresentation.cs`, `Scripts/Effects/NativeCameraEffect.cs`, and this `Data/screen-develop` folder were changed. Existing runtime GUIDs are preserved. No scenes, shared event bus, adapter, attack presentation, gameplay/production camera, SOs, art or root documents were edited. `NativePresentationEvents.CommandCommitted` supplies actual committed attacks; starting, input success and damage are different events. No new damage, opportunities or judgement are produced by presentation.

The user selected the incoming-note rhythm direction (Option 2). This screen increment layers visual emphasis on each actual syllable and prepares coordinator-owned scene tuning. Existing scenes preserve their appearance because `UseCommandStepEffects` defaults false. Approval-dependent pose/image selection is outside this work.

## Inspector controls and suggested scene values

`NativeScreenPresentation` adds `UseCommandStepEffects`, `ZoomPulseOnCommand`, `ShakeOnCommand`, and `CommandSteps` (8 entries, ordered by the actual cue StepIndex). Step fields are: `Enabled`, display-only `Syllable`, `FlashAlphaMultiplier`, `FlashDurationMultiplier`, `ShakeStrength`, `ShakeDuration`, `ZoomPulseScale`, `ZoomAttackSeconds`, `ZoomHoldSeconds`, `ZoomReleaseSeconds`.

Enable `UseCommandStepEffects` in the selected development scene only. Keep `CommandFlash.Alpha` as the artist's base control; suggested base `.08`, duration `.08s`, frequency `EverySubHit`. `CommandFlash.Enabled`, `FlashEnabled` and the flash component remain master switches. The original unprofiled flash is the safe fallback for a missing/null/out-of-range profile. A disabled valid entry emits no step effects.

| Index / syllable | Flash multiplier | Alpha at base .08 | Cast shake | Relative zoom pulse |
| --- | ---: | ---: | ---: | ---: |
| 0 / 덩 | 1 | .080 | .014 | .975 |
| 1 / 기 | .65 | .052 | .008 | .990 |
| 2 / 덕 | .90 | .072 | .012 | .980 |
| 3 / 쿵 | 1.25 | .100 | .022 | .960 |
| 4 / 더 | .65 | .052 | .008 | .990 |
| 5 / 러 | .70 | .056 | .009 | .987 |
| 6 / 러 | .80 | .064 | .011 | .982 |
| 7 / 러 | 1.20 | .096 | .020 | .955 |

All default cast shakes last `.08s`. Zoom pulses default `.035s` attack, `.01s` hold, `.10s` release; the multiplier applies on top of the live combo zoom rather than replacing it. Keep start zoom `.88 / .16s`, restore `.18s`. For gentle scene emphasis, keep hit shake `.06 / .12s` and reduce existing completion shake from `.12` to `.06 / .16s` when integrating; these existing fields are not automatically rewritten by this worker. Completed outward zoom remains optional and off by default.

## Camera contract and lifecycle

- `PulseComboZoom(at, scale, attack, hold, release)` overlays the held/native frame. Repeated notes begin at the live pulse factor, without an abrupt jump or accumulated camera scale. Both base factor and pulse are capped before render; native map clamp remains the authority.
- `EndComboZoom` restores the held frame while allowing the last committed pulse to finish. This preserves the final stroke when completion is emitted in the exact same tick as the final commit. Optional outward completion zoom uses the existing separate `Zoom` effect, which replaces the pulse.
- `ShakeCommand(at,strength,duration)` is an independent cast-emphasis channel. It can play on a miss; it does not claim a hit. Actual finite positive `DamageApplied` continues to drive `Shake`/HitFlash. Cast and hit channels coexist, and the stronger current envelope supplies the render displacement instead of summing them or allowing a weak cast to overwrite a confirmed hit.
- `CancelComboPulse`, `CancelCommandShake` clear those independent optional contributions. `CancelComboZoom` clears the base zoom while allowing pulse-only presentation. Existing `CancelZoom`, `CancelShake`, `Clear` still clear all appropriate channels.
- Master camera/flash gates, legacy camera option/component state, event rebinding, cancellation, actor-owned cancellation and component disable clear effects. Turning pulse or cast shake off clears that channel; re-enabling consumes future commits only. A disabled/replaced target camera does not inherit or replay the old effect.
- Shared bus time is the only envelope clock. Pause/hitstop/frozen clock do not advance these effects. Native follow/focus, bounds, actor/input behavior and production timing remain external authorities. Camera contributions are removed before native updates and built-in/SRP render completion; baseline is re-read each frame.

## Validation

`RunStaticTests.ps1` compiles the real camera/presenter/bus/options/flash sources with minimal Unity stubs. PASS original lifecycle coverage plus all eight step multipliers, pulse timing/frozen clock, base restoration, same-tick final completion, interrupt continuity, pulse-only mode, independent pulse/cast switches and no replay, cast-vs-hit channel isolation, missing profiles, nonfinite damage, target replacement, 200 changing native frames with overlapping pulses and 200 original held-frame checks. Harness retained: `C:/Users/machal89/AppData/Local/Temp/BattleImpactScreen-7f9f9005c355454194064822b79b6834`.

`RunUnityCompile.ps1` PASS against installed Unity 6000.3.10f1/netstandard2.1 APIs and actual whole-runtime sources/references, output `C:/Users/machal89/AppData/Local/Temp/BattleImpactScreenCompile-1948d53370c849edb9f7abca9c289715`. Coordinator should repeat its broader integration checks after its own scene/adapter changes. Unity Import, Inspector serialization, GPU appearance, real native render/follow ordering, map edges, pause/hitstop and manual gameplay remain unverified by the stub/static checks.

Suggested manual sequence: selected development scene; begin native combo, miss once, then land a hit, input all eight syllables and inspect the final stroke; freeze/unfreeze during a pulse; disable/re-enable pulse/cast/camera/flash separately; cancel midway; move near map edge; complete. Confirm native frame restores, hit shake remains stronger than cast, and no old effects replay. Compare bright background and darkest background before raising the base flash alpha.
