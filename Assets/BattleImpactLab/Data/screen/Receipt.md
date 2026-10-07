# Variant 1 — Native screen presentation receipt

Korean mirror: [Receipt-ko.md](Receipt-ko.md). Delivered for coordinator integration/review on 2026-10-01. Task: screen worker chat `01a0f69b-91ae-7023-8469-a259bcd56afb`; coordinator `01a0f5c1-93b1-7193-bc00-8d3dd6c426b4`.

## Scope and sources

Read `AgentDocs/task-handoffs/battle/impact-lab-control/NativeIntegrationReceipt.md`, `Variant1ExecutionHandoff.md`, `MainRoleDelegationAndTaskLifecycleGuide.md`, and `StageSceneFastDevelopmentMode-ko.md`. Consumed the coordinator-owned `Scripts/Integration/NativePresentationEvents.cs` read-only. The latest coordinator instruction sets eight keys/eight attacks, one subhit per syllable, and ComboStarted only on a new opportunity. This supersedes the handoff's older 24-subhit description.

Changed only owned `Scripts/Effects`, new `Scripts/ScreenPresentation`, `Data/screen`, and their metas. Existing effects retain their GUIDs. No scene, shared bus, attack presentation, UI, production camera, generated SO, original asset, staging, or reset writes. NativeParticleEffect is unchanged; attack-contact particles remain the attack worker's responsibility. No additional agents or unrelated chat messages were used.

## Files / public API / GUIDs

| File under prototype root | Public API / role | GUID |
| --- | --- | --- |
| `Scripts/ScreenPresentation/NativeScreenPresentation.cs` | `Events`, `CameraEffect`, `FlashEffect`, `LegacyOptions`; Inspector settings; `Clear()`; bus consumer | `f03934a7a61c496fb0d5261b09d87689` |
| `Scripts/ScreenPresentation/NativeScreenFlashEffect.cs` | `Flash(double at, Color color, float opacity, float seconds)`, `Tick(double at)`, `Clear()`, `GuiDepth` | `135f7de4748b45b78933e18d9f56f171` |
| `Scripts/Effects/NativeCameraEffect.cs` | Existing `Target`, `Shake`, `Zoom`, `Tick`, `Clear`, `CancelZoom`, `CancelShake`; new `BeginComboZoom(at,scale,duration)`, `EndComboZoom(at,restoreDuration)`, `Func<Camera,Vector3,Vector3> ClampPosition` | `ea845e0985824fd39b44128415e06130` (preserved) |
| `Scripts/Effects/NativeCameraBaselineReset.cs` | Automatically added by camera Awake; early Update/FixedUpdate restoration | `d1536602a89c40a3a400ead3093f9272` |
| `Scripts/Effects/NativeEffectOptions.cs` | New `ScreenPresentation`, `EmitParticleAttack`; legacy `EmitAttack` forwards to particles only | `89e195cf76fd4dd08fa49ffaac1d119e` (preserved) |
| `Data/screen/RunStaticTests.ps1` | Standalone lifecycle/math harness runner | `78440984620c4f7587e49dc1d507fe96` |
| `Data/screen/ScreenStaticHarness.cs.txt` | Harness/stubs; not a Unity runtime source | `027c18ad0c054b1db320278758c62f69` |
| `Data/screen/RunUnityCompile.ps1` | Real Unity API subset + actual whole-runtime source/reference compile | `8a868a3c1dd94004acba042b2e839e06` |
| `Data/screen/Receipt.md` | English integration/validation record | `7d11e116de134178a9445096cea69830` |
| `Data/screen/Receipt-ko.md` | Korean mirror | `5c6ab67b81164087a8274d1419477ecf` |

`NativeFlashSettings` exposes Enabled, Color, Alpha, Duration. `NativeCommandFlashFrequency` selects EverySubHit or FirstSubHitPerStep. With the current one-subhit-per-syllable pattern, both produce one flash per committed syllable.

## Integration contract

Coordinator owns scene and adapter wiring. Add NativeScreenPresentation and a separate child/GO with NativeScreenFlashEffect. Assign:

```csharp
screen.Events = events;
screen.CameraEffect = options.CameraEffect;
screen.FlashEffect = flash;
screen.LegacyOptions = options;
options.ScreenPresentation = screen;
screen.CameraEffect.ClampPosition = (camera, p) => {
    var xy = Battle.BattleMapBoundsContext.ClampCameraCenter((Vector2)p, camera);
    return new Vector3(xy.x, xy.y, p.z);
};
```

The clamp must use the native zone/map authority. Without it, the component suppresses shake displacement. No new map data or actor/control caps are introduced. Render-only zoom is restored before native gameplay reads the next frame's camera size; MorpgEnvironmentRuntime also uses camera size in actor bounds calculations, which motivated post-render and early FixedUpdate cleanup.

Remove adapter direct `Effects.Hit` / `Effects.ComboSuccess` camera calls; bus owns screen presentation. `Effects.EmitParticleAttack` remains available for basic/native cast-only image fallback; it does not produce contact particles or zoom. Adapter may continue calling `Effects.Tick` for the fallback particle lifetime. Assign `options.ScreenPresentation` so its old ZoomMode.Off tick cannot cancel the new held zoom. Legacy Hit/ComboSuccess become no-ops when this reference is assigned. Legacy tuning fields no longer configure camera effects when the bus presenter owns them; tune NativeScreenPresentation instead. No bus Tick should be duplicated by the screen consumer.

NativeScreenPresentation subscribes ComboStarted, BasicCommitted, CommandCommitted, DamageApplied, ComboCompleted, Cancelled, Ticked. CommandStarting is intentionally unused: no effect starts before actual commit. The coordinator confirmed the bus publishes both real Seojin outgoing and incoming damage. The screen consumer uses actual positive damage without direction filtering; its Inspector header states this. Global native cues need no CommandReceipt for shake/flash and are not claimed as command hit provenance. Completion is published after the final queued attack actually commits; cancellation covers death/CC/Fail/C/disable. Coordinator reported scene references and clamp wiring complete; this is not Unity execution evidence.

## Behavior / lifecycle

- ComboStarted: default enabled zoom to `.88`, ease-in `.16s`, hold until completion/cancel. Repeated active start with the same ID does not restart it. Additional basics do not alter zoom.
- BasicCommitted: optional basic flash, default off; no rhythm text is produced here.
- DamageApplied: only positive non-NaN damage triggers default `.06`/`.12s` shake; optional hit flash defaults off.
- CommandCommitted: default white comic-impact flash, alpha `.16`, duration `.08s`, FirstSubHitPerStep. This is actual cast/commit feedback and does not claim contact.
- ComboCompleted: restore over `.18s`; optional outward pulse defaults off (`1.06`, `.22s`); optional completion shake defaults on (`.12`, `.2s`). Completion is visual only.
- Cancelled: immediately clear flash, shake and zoom. No attack, damage, judgement, opportunity or stun is generated by presentation.
- CameraEnabled and FlashEnabled are independent. Each child component or GO can also be disabled. OnDisable/OnDestroy immediately restores or clears its effect. Disabling the options component calls screen.Clear; disabling the hierarchy triggers child cleanup. Re-enabling only consumes future receipts and never reconstructs the past active combo/effects.
- All effect ages use supplied bus times. Update/FixedUpdate/LateUpdate/render callbacks manage baseline application only; they do not advance time. A frozen bus clock freezes envelopes. Native follow and unrelated production skill-focus clocks remain native-owned.
- NativeCameraBaselineReset runs at -30000 before native Update/FixedUpdate. Camera contribution is added at LateUpdate 20000, after Follow 9000 and Focus 10000. Built-in Camera.onPostRender and SRP endCameraRendering remove only this effect's actual applied delta and size multiplier. The baseline is re-read every frame rather than capturing a permanent startup camera pose. Target camera disable clears transient state at the next effect update.
- Flash uses desktop IMGUI repaint, a solid full-screen tint, no input capture, and restores GUI.color/depth. Alpha, duration and color are Inspector settings. It creates no texture assets and adds no UI package dependency.

## Validation / limits

PASS `Data/screen/RunStaticTests.ps1`: actual production presentation and legacy options sources compiled with minimal Unity stubs. Simulated 200 rendered frames with changing native baseline show no position/size accumulation. Built-in/SRP callback restoration, clamp use, missing-clamp displacement suppression, frozen clock, positive damage gate, command frequency, legacy bus ownership, immediate cancel, independent switches and disable/re-enable no replay pass. Harness: `C:/Users/machal89/AppData/Local/Temp/BattleImpactScreen-5d1a15a3bb1742ecb38bff8cc920c8e5`. Stubs simulate lifecycle; they do not prove Unity callback ordering/rendering.

PASS `Data/screen/RunUnityCompile.ps1`: screen sources + unchanged fallback particles + bus compiled against installed Unity 6000.3.10f1/netstandard2.1; actual Assembly-CSharp source/reference set including current prototype sources compiled. Output: `C:/Users/machal89/AppData/Local/Temp/BattleImpactScreenCompile-858a6b0382604fc290c4d7b3b63f8d8e`.

PASS latest `Editor/Integration/RunStaticValidation.ps1`: isolated modules/Editor APIs, whole-runtime compile, core tests and eight-action native pattern checks. Coordinator corrected the isolated source selection to exclude native-dependent AttackPresentation. Output: `C:/Users/machal89/AppData/Local/Temp/BattleImpactLabValidation-ed4e4b5b83f9490bbbcae58c7a32ae38`. Coordinator owns final scene validation.

Unity Import, Inspector, Test Runner, actual camera/render pipeline, flash appearance, map edges/focus/transition interactions, pause/hitstop and Play Mode are **unverified**. No claim of runtime acceptance or scene integration is made. Oversized viewport fit remains native map policy; the callback does not invent a second viewport-size cap. Scene wiring and full-screen IMGUI readability must be confirmed in the copied scene.

Next owner: coordinator. After wiring, run `Assets/Prototypes/BattleImpactLab/Scenes/BattleImpactLab.unity`: start a combo via a committed native basic (including a miss), observe held zoom, execute eight syllables and flashes, finish/cancel, disable/re-enable Camera Effects and Flash independently, pause during a flash/shake, and confirm camera/focus/map edges and native actor movement remain stable. Receipts are delivered; coordinator review, integration and user visual acceptance remain pending, so archive conditions are not yet satisfied.
