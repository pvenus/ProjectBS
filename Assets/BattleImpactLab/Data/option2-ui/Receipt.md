# Option 2 approaching-note development receipt

Date: 2026-10-04 (Asia/Seoul)
Owner: rhythm UI; coordinator owns scene and adapter integration.

## Delivered

`Scripts/Option2/ApproachingNotesView.cs` now presents a fixed right-side circular judgement target, left-to-right arriving notes, the core profile's three tolerance bands, arrival countdown, anticipation ring, actual received-grade pulse, and a persistent eight-input receipt strip. The board is centered by normalized `Anchor` plus `PixelOffset`; `RailWidth`, `RailHeight`, `NoteSize`, `TargetCircleDiameter`, `NoteFontSize`, `LabelFontSize` and `DisplayFont` are Inspector fields. The procedural circle is local code-owned UI and uses no pending artwork.

`Exposure = CurrentPhrase` is the default. Matching contiguous Symbol+Action steps share a rail: 덩/J once, 기덕/K twice, 쿵/L once, 더러러러/I four times for the native eight-step profile. Accepted notes leave the rail but keep their grade in the history strip. Input inside a phrase never restarts its clock or gauge. `AllUpcoming` exposes later uncompleted notes on the same rail for comparison.

Only `ComboCore` advances the step and grades input. `NotePosition` and the tolerance bands are guidance, never alternative judgement logic. The existing static `NotePosition` signature/behavior is retained. The view samples each J/K/L/I physical key once per frame and only for actions present in the current profile; capture/active-component gates remain. It never invokes attacks.

History borders require actual Perfect/Good/Bad receipts; Fail shows a red mark without a success border. StepIndex alone cannot imply success. Success, failure, cancellation, expiry and subsequent null closure retain the final receipt during `ResultSeconds`, including the eighth success in the same frame. New opportunities and disable clear grades/result/pulse/history; result expiry hides the board. All view time and pulse lifetime use the coordinator-provided clock.

Layout sanitizes nonfinite anchors/offsets/sizes and fits the entire board inside the viewport; nested GUI groups clip rail notes at board boundaries. GUI color and groups are restored. Tiny viewports remain geometrically valid; readability at microscopic window sizes is not claimed.

## Recommended Inspector starting values

- Anchor `(0.5, 0.72)`, PixelOffset `(0, 0)`
- RailWidth `920`, RailHeight `94`, NoteSize `52`, TargetCircleDiameter `72`
- NoteFontSize `30`, LabelFontSize `20`; assign the project font to DisplayFont
- Exposure `CurrentPhrase`, ApproachSeconds `2.2`
- GradePulseSeconds `0.3`, AnticipationSeconds `0.35`, ResultSeconds `1.2`

Previously serialized scene Anchor `(0.5, 0.8)` is preserved unless the coordinator updates it. No scene, controller, core, trigger, adapter or shared event file was edited by this owner.

## Verification and limits

Unity 6000.3.10f1/netstandard 2.1 actual API compile passed for the actual view and contracts twice: legacy-only, and ENABLE_INPUT_SYSTEM plus ENABLE_LEGACY_INPUT_MANAGER (InputSystem-selected branch).

`RunNotesPresentationChecks.ps1` compiles and executes the actual view, contracts and ComboCore against renderer/API carriers. It passed **232 assertions**, covering the five existing note-coordinate expectations, seven viewport sizes and outside/nonfinite configuration, both exposure modes, 1/2/1/4 phrase membership, stale/invalid grades, no StepIndex-inferred success, all four grade receipts/pulses, new/disabled resets, one input poll per frame, actual eight-input core completion, terminal-null final receipt, expiry/failure/cancel behavior, GUI groups/color restoration and safe empty profiles. The script uses existing .NET tools and writes compiled outputs only to OS temp.

Recorded outputs:

- Unity API compile: `%TEMP%/ApproachingNotesValidation-8b9e6d9543804e1790a7aee7ce0e04bc`
- Source harness: `%TEMP%/ApproachingNotesChecks-d099ab3efb7546f3aff9c42cd2f5c9df`

This proves static API compatibility and CPU presentation/state flow, not actual Unity GUI pixels, imported font rendering, OS keyboard devices or Play Mode. In Unity, verify 1280x720 and 640x360, the two K notes and four I notes on the shared rail, accepted-grade border/pulse, last eighth receipt after completion, cancel and a second opportunity with empty history. Original tolerance/attack timing remains unchanged.

