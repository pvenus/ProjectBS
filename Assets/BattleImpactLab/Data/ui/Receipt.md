# V1-05 / V1-06 / V1-07 — Command UI receipt

2026-10-01: sequence-key success-outline increment delivered for coordinator integration and review. Korean mirror: [Receipt-ko.md](Receipt-ko.md). Coordinator: `01a0f5c1-93b1-7193-bc00-8d3dd6c426b4`, Battle - 전투 통합·검증. User authorized completion reporting to that chat. Acceptance pending; no archival.

## Changed files and API

This increment changes only `Scripts/CommandUI/FixedCommandView.cs` and these two `Data/ui/Receipt` documents. Shared contracts, core, integration, scene, state and Dispatch remain untouched.

`BattleImpactLab.FixedCommandView : MonoBehaviour, ICommandView` retains `event Action<string> InputIntent`, `Present(ComboOpportunity, double now)` and `ShowJudgement(CommandJudgement)`. Added Inspector fields: `SuccessBorderThickness` (default 3 pixels, minimum 1) and `SuccessBorderColor` (default green). Actual rendering caps thickness at half the key rectangle's smaller dimension.

Existing `Editor/CommandUI/FixedCommandPrefabBuilder.cs` is unchanged and included in compilation. Menu: Tools/Battle Impact Lab/Create Fixed Command UI Prefab. Coordinator creates the shared Prefabs parent before generation; existing prefab is selected without overwriting. No prefab generated here.

## Current behavior

- SequenceOnly presents a physical-key list: 40px bold keys and 18px grade/current-step text. All native steps J K K L I I I I remain visible, wrapping on narrower screens. Keys use neutral text; success is four explicit outline edges, not a filled background. Perfect, Good and Bad received from core create the outline. Fail, unjudged steps and stale-opportunity events do not. Earlier accepted steps keep outlines if a later key fails.
- Terminal sequence results retain the full key list and received grades for ResultSeconds (default 1.2 simulation seconds), including all eight success outlines on completion. The last supplied opportunity is retained for display after null closure. A new opportunity resets grades; expiry hides the board; disabling clears it. The retained object is display-only and never generates input. Success does not claim that an attack executed.
- Anchor remains normalized board center (.5,.62); PixelOffset and BottomMargin remain editable. Border drawing restores GUI color. Input preserves once-per-physical-key intent per frame and same-frame terminal synchronization. UI does not judge, execute skills, infer success from StepIndex, apply a timing cutoff, or switch modes.
- Existing Rhythm display is unchanged: current phrase only, one 64px bar/cursor, roll ticks/completion markers, current-step bands and input progress. New Rhythm UI concepts 1/2 and images are deferred to the designated image part and user selection.

## Coordinator wiring and source boundaries

Tick core then call Present(core.Active, clock.Now) every simulation frame. Route InputIntent with current opportunity ID/time; subscribe core.Judged to ShowJudgement. Core mutates the supplied opportunity in place; callbacks synchronize terminal state in the same frame. Null closure has no cause in the contract, so generic closure is labelled 종료 when no terminal object was available. Coordinator rejects paused/hitstop input; CaptureKeyboard=false permits a separate router.

NativeCommandPattern.CreateNativeProfile supplies eight steps; shared CommandProfile default still has seven. NativeGameSettings snapshots mode and .18/.35/.65 windows before Play. Coordinator reported serialized Command Board and pre-Play Inspector placement. No scene edit/runtime mode toggle here. Korean font fallback and explicit DisplayFont remain supported.

## Verification and next owner

PASS: actual Unity 6000.3.10f1 DLL + netstandard 2.1 Roslyn compilation of contracts, FixedCommandView and existing editor builder, separately with ENABLE_INPUT_SYSTEM and ENABLE_LEGACY_INPUT_MANAGER. Temporary output is outside Assets; no shared code edits. View SHA256: AD5269BB3331DBE55CFB044F1B2D8E64E2D20F8D31B4E5972E354E74657F21A2.

PASS: executable source regression using current ComboCore, native eight-step profile and FixedCommandView with stubbed Unity drawing/input. Checked eight visible keys; received Perfect/Good/Bad outlines; Fail has no outline; stale judgement rejection; no inferred outlines from StepIndex; duplicate physical bindings and repeated Present in one frame emit once; eight commands at long delays still succeed in SequenceOnly; same-frame eight-outline completion; null closure retention; frozen-clock retention and expiry; new-opportunity reset; Inspector thickness/color and Anchor/PixelOffset. This is source behavior evidence with captured drawing calls, not Unity rendering or keyboard proof.

Unity Import, Inspector serialization, actual border/glyph readability, prefab generation, focus, pause/hitstop integration and Play Mode remain unverified here. Next owner: Battle - 전투 통합·검증. In the integrated scene, complete eight SequenceOnly keys and observe outlines on accepted keys and all eight retained during result duration; enter a wrong key and check only earlier accepted keys have outlines. Check Inspector border color/thickness and placement. Coordinator owns full integration validation; Rhythm concept selection/implementation remain separate pending work.

Completion-message status: prepared but NOT sent. Automatic approval review rejected send_message_to_thread twice, including after reading the original coordinator user request. Review reason: authorization was considered untrusted thread/tool evidence rather than direct trusted user approval for this report. No workaround attempted. Receipt files remain available for coordinator review; direct user approval is required before retrying the message.

