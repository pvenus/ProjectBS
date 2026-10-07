# Variant 1 motion receipt

Ownership: V1-11 / V1-12 / V1-13, independent prototype only.

Attach `MotionController` to an XY actor with `Rigidbody2D` and `Collider2D`.
`Initialize()` sets kinematic body, zero gravity, and fixed rotation. Coordinator
must call `Tick(clock.Now, simulationDt)` before inputs and hurt checks each frame;
`simulationDt` is the delta of the shared simulation clock, zero during pause or
hitstop. Do not call `Move` with unscaled wall-clock delta.

- `Move(direction, simulationDt)` clamps free walking input to unit length.
- `BeginSkill(direction, SkillMotionProfile)` returns false while busy; committed
  movement snapshots distance/duration/progress curve and walking permission.
- `BeginEvade(direction, now)` returns false during evade or reaction control;
  otherwise it cancels skill displacement and starts a Free360 dash. Configure
  `EvadeDuration`, `EvadeSpeed`, `InvulnerableStart`, `InvulnerableEnd` beforehand.
  Invulnerability is start-inclusive/end-exclusive on shared simulation time.
- `React(HitContact, ReactionProfile)` rejects invulnerable hits, cancels active
  movement, applies a wall-clamped displacement, and applies bounded control time.
  Boss displacement/control are capped independently. Coordinator owns contact
  deduplication and target routing; do not feed repeated collider contacts twice.
- `Cancel()` cleans movement, control lock, and immunity; call for death/reset.
  Disabling the component also cancels. `IsBusy` gates committed attack input.

Set `BlockingLayers` to intended wall/solid actor layers; trigger colliders are
excluded. Collider casts include skin and fail closed on query saturation.
Do not attach a production lunge service to the prototype actor.

Validation on 2026-10-01: runtime + Editor checks compiled successfully using
Unity 6000.3.10f1 bundled Roslyn and Unity Core/Physics2D/Editor references.
Five pure iframe checks executed against the compiled implementation via .NET
reflection: before start, exact start, before end, exact end, and empty window.
The first PowerShell attempt had an array-expression error and its printed pass
was discarded; the corrected stop-on-error run executed all five checks.

Unity Import, Editor component checks, wall collision, and Play Mode were not run.
Next action: in Unity invoke `Tools > Battle Impact Lab > Check Motion Boundaries`,
then inspect Console for its pass line. This menu additionally checks runtime
pause/cancel, repeated evade rejection, and boss displacement/control caps.
The coordinator's scene still needs Play Mode wall/dash observation.
