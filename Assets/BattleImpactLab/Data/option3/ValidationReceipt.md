# Battle Option 3 — Ink Hybrid implementation receipt

Date: 2026-10-01. Implementation owner: `/root/option3`.

Scene: `Assets/Prototypes/BattleImpactLab/Scenes/BattleOption3.unity`.
Open: `Tools > Battle Impact Lab > Meeting > 3 - Ink Hybrid`, then Play.

## Original definition

Recovered from
`C:/Users/machal89/.codex/visualizations/2026/09/30/01a0f09f-64eb-78a1-bcbc-4e3a7b228dd5/battle-impact-lab-site/dist/data.js`,
variant `ink`, number `03`: `OrientalInk / HybridDepth / BeatSweep / AimDepthStep / InkDash`.
The recorded definition calls for side-facing posture with limited cursor depth,
some full-direction ground skills, fixed letter cells with a moving ink beat line,
and prominent ink marks/dots/residue.

## Implemented behavior

- The current actual-character/native-map scene is copied with a distinct scene GUID.
- `InkBeatSweepView` implements the existing `ICommandView` contract. Fixed letters remain in eight cells.
  One continuous beat line crosses each cell center exactly at that step's native timing offset.
  All four I inputs remain in one continuous roll phrase. The combo core owns all judgement.
- The scene starts in Rhythm / AttackCommitted mode. J K K L I I I I execute eight native attacks;
  no ninth completion attack is added. Success borders are driven by received core grades.
- `Option3InkPolicy` installs a scene-local skill-direction hook. Directional attacks retain left/right
  side dominance and clamp depth slope to 0.55. Authoritative GroundPoint skills retain full aim.
  Command steps 0 and 3 retain full ground direction; other command steps use HybridDepth.
  Held shortcut keys cannot change the basic attack's policy.
- The contact hook admits native Seojin contacts within 1.2 gameplay world units of the projectile's
  spawn depth, before damage/CC/hit history. Other actors preserve their existing contact rules.
- Native damage receipts drive the existing Ink impact Sprite set. Ink tint/size/lifetime are
  adjusted through the existing attack presentation settings; no damage is fabricated.
- Observed fast native movement emits fading body-sprite residue (cap 16, lifetime 0.28s).
  Space retains the native keyboard-direction evade and native invulnerability authority.
  Merely pressing Space does not fabricate a successful evade or residue.
- Hook ownership is restored on disable. Trail sprites clear immediately on disable.
- Six pending pose images remain unassigned and `AttackPoseSpritesApproved` remains false.
  Neither pending rhythm A/B image was selected or applied.

## Play instructions

WASD: ground movement/depth. Mouse: side plus bounded depth aim. LMB: native basic attack
opens the combo. Input J K K L I I I I when the beat line reaches each matching cell.
Space: native evade. C: cancel opportunity and queued commands.
Native ground-point skill shortcuts retain full direction. Inspector tuning is available
on the Option3 policy; changing NativeGameSettings requires a Play restart.

## Evidence

- Whole native Assembly-CSharp source compile against installed Unity 6000.3.10f1 APIs passed.
  The final compile log location is recorded in `SourceHashes.json`.
- 35 checks executed against the actual compiled Option3 API using installed Unity managed types:
  left/right retention, normalized direction, depth bound, zero/NaN fallback, zero-depth policy,
  sweep early/late limits, all eight monotonic offsets, and all eight exact offset-to-key-center matches.
- Static scene validation passed: 92 unique serialized object IDs; every component reference resolves;
  one InkBeatSweepView; Rhythm selection; approved-pose gate off; canonical Contents battle/map binding.
- Native camera/bootstrap/map serialized prefix is byte-identical to the current native baseline.
- Production source scene SHA256 remains
  `54A5A0BA204AA306A5D83E5025A274CEB57617C42E7F7D855A4402290483F473`.
- No source scene, shared SO, generated review image, git commit, push, merge, or public deployment
  was changed by the Option3 owner. Shared adapter/hooks/menu are coordinator-owned changes.

## Runtime acceptance and follow-up

Unity Import, real Play Mode, keyboard focus, native collision/depth response, actual dash
invulnerability, trail appearance, and final GUI readability are pending the coordinator's
independent Unity verification. Static and standalone .NET passes are not runtime acceptance.
The verification agent received the final scene, API contracts, and file paths.

Follow-up: observe the Chapter 1 map/Seojin startup, actual contacts and eight command attacks;
compare UI in Game view at meeting resolution; tune depth tolerance/movement threshold after
observing native projection; test scene disable/stop cleanup. User approval of rhythm A/B and
six pose images remains a separate pending decision and was not inferred.
