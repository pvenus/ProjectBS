# Independent portability review

Date: 2026-10-07. Scope: `Assets/BattleImpactLab` runtime, adapters, sample combat, presentation and serialized assets. The verifier reviewed shared implementation files without editing them.

## Result

Static portability boundary: PASS. All four generated sample scenes and active prefab/data/import metadata references resolve within this folder or to Unity built-in assets. There are no asmdef/asmref files, broad `Core` feature directories, or ProjectBS native types in active C# sources. `Assets/Scripts` contains no BattleImpactLab or BattleExtensionHooks references.

The independent boundary check is reproducible with `Data/Portability/Review/RunPortableBoundaryChecks.ps1`. Runtime and Editor sources also compiled independently against Unity 6000.3.10f1 and netstandard 2.1 references without ProjectBS assemblies. Existing pure combo regression tests and the sample actor/backend Legacy/InputSystem/Both compatibility checks passed.

## Reviewed behavior

- Actor authority gates input while the actor is dead, disabled or staggered.
- Actual commit receipts and damage reports use the coordinator's shared clock. Duplicate, stale, invalid and cancelled callbacks cannot invent an attack presentation.
- A failed later input drains earlier accepted attacks; explicit cancellation clears pending execution. Full-combo completion never adds a ninth attack.
- Backend replacement cancels the old producer. Reentrant cancellation during judgement or command-start events cannot enqueue or dispatch an attack afterward.
- Terminal presentation finishes before auto-reopening. Command receipts include coordinator identity so separate coordinators do not collide in target damage deduplication.
- Pausing discards unspent presentation movement budgets. Collision casts retain solid world colliders while explicitly filtering the actor's own hierarchy.
- Hit reactions never hide enemy renderers. Approved attack-pose leases restore the player's source renderer. The sample uses its bundled Korean font for both command and contact text.

The final disposable project evidence was inspected independently: **actual Unity Import and Play Mode PASS, 175 assertions**. This includes the assigned map/character/approved-pose assets, eight real command attacks, positive damage, renderer restoration, explicitly stepped command motion, pause-budget clearing, real Collider2D wall sweeps, duplicate/stale/timeout callbacks, backend replacement, reentrant cancellation, accepted-attack drain after failure and distinct coordinator receipts. See the final package validation evidence for the retained run log and complete assertion list.

These are automated Unity API checks with deterministic stepping. Physical keyboard input and GPU visual framing/quality remain unverified. ProjectBS's original combat flow is passive archived material; these results cover the independent portable samples.
