# Portable attack presentation handoff

Date: 2026-10-07 (Asia/Seoul)

The attack pose, added movement, confirmed-hit reactions and impact images now depend on `BattleActorBridge` rather than ProjectBS character, skill, party, stat or session classes.

## Files and asset identity

- `Scripts/AttackPresentation/NativeComboAttackPresentation.cs`: moved from `Scripts/Integration/AttackPresentation`; GUID `44448a987c0047c999acd8fc3fa1375e` retained.
- `Scripts/HitFeedback/SharpContactFeedback.cs`: moved from `Scripts/Integration/Option2`; GUID `d82891e5e72c4ae3b44e92a5e38060ea` retained.
- Existing MonoBehaviour class names, inspector fields, six pose slots and presentation event names are retained. No assembly definition is added.

## Host boundary

The coordinator publishes the existing presentation cues. `BattleActorBridge.VisualRoot` supplies the sprite/animation hierarchy. The host retains ordinary animation ownership; failed replacement clears its lease and leaves the ordinary animation visible. The package never writes the victim's renderer visibility or creates an extra completion attack.

`SweepMove` receives a requested displacement and returns the actual applied displacement. Only forward displacement consumes the budget; blocked or invalid movement terminates. Commit movement respects `ExternalMovementActive`, maximum distance, per-tick time and expiry. Caster action/movement gates use `CanAct`/`CanMove`; victim validity uses `IsAlive`, so stagger does not erase the newly scheduled hit reaction. `Stagger` remains host-owned and must extend rather than shorten any existing stagger. Boss caps and the per-opportunity stagger budget remain in the presenter.

Damage/attack identity resolves the bridge from parent objects. Sharp contact feedback accepts a player bridge, not a hard-coded Seojin character ID. Its existing package-local `SideDepthPolicy` preserves horizontal slash direction.

## Verification

`RunPortableAttackChecks.ps1` passed 24 executable checks against actual pose-selection and bounded-motion policy sources, plus source guards for dependency removal, host movement/reaction boundaries, duplicate receipts, victim visibility and transactional pose release. Evidence: `C:\Users\machal89\AppData\Local\Temp\PortableAttackChecks-6e30f76024d1424c9c12d44f0c7c318b`.

Package-wide Unity API compilation is owned by the coordinator. Unity Import, collision behavior, pose visibility/sorting and Play Mode remain unverified by this handoff. Historical `Editor/AttackPresentation/RunAttackPresentationRegression.ps1` is a ProjectBS-native regression and references old paths; archive it rather than advertise it as a portable package test.
