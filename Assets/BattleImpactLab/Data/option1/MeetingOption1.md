# Battle option 1 meeting receipt

Scene: `Assets/Prototypes/BattleImpactLab/Scenes/BattleOption1.unity`

Definition: RhythmText + Free360 + FixedCommand. This is a new independent scene copied from the latest native `BattleImpactLab.unity`; GameSession, Seojin, the Chapter 1 environment, native skills, movement and evasion remain the existing implementation.

Open the scene and press Play. WASD moves; the mouse aims; left click performs the native basic attack and opens the command opportunity after a committed attack, including a miss. Enter J K K L I I I I to perform the eight native follow-up attacks. Space uses the native evade and C cancels the opportunity. The top-right control card can be hidden during the demonstration.

The saved `NativeGameSettings.CommandSystem` remains the latest user's `SequenceOnly` default. Select `Rhythm` in that Inspector component before starting Play to compare timing judgement. There is no runtime mode change during an opportunity. The existing command board, hit text, camera effects, eight skill-presentation profiles and native-animation fallback are preserved. No pending rhythm-UI design or attack-pose approval is selected by this scene.

The original scene and Blockout are preserved byte-for-byte. New files are the independent scene, its metadata, the control-card script and metadata, and this receipt.

Validation at creation: unique scene GUID; original source hashes preserved; native component references retained; guide references the existing NativeGameSettings. Static source compilation and actual Editor/Play verification are recorded separately by the coordinator. A scene clone and static checks do not establish Unity Play Mode success.

Remaining: user approval for the two rhythm-UI images and six attack-pose images; integration of any approved visual assets; final Play Mode evidence for this new scene.
