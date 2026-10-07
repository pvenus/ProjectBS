#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleImpactLab.EditorTools
{
    public static class PortableBattleSceneBuilder
    {
        public const string Root = "Assets/BattleImpactLab/";
        public const string DefaultScene = Root + "Scenes/BattleOption2.unity";
        [MenuItem("Tools/Battle Impact Lab/Open Portable Rhythm Sample")]
        public static void OpenSample()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(DefaultScene);
        }
        [MenuItem("Tools/Battle Impact Lab/Rebuild Portable Samples")]
        public static void RebuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAll();
        }
        public static void BuildAll()
        {
            if(!AssetDatabase.IsValidFolder(Root+"Prefabs")) AssetDatabase.CreateFolder(Root.TrimEnd('/'),"Prefabs");
            if(!AssetDatabase.IsValidFolder(Root+"Prefabs/CommandUI")) AssetDatabase.CreateFolder(Root+"Prefabs","CommandUI");
            Build("BattleOption1", CommandMode.FixedCommand);
            Build("BattleOption3", CommandMode.BeatSweep);
            Build("BattleImpactLab", CommandMode.ApproachingNotes);
            Build("BattleOption2", CommandMode.ApproachingNotes);
            AssetDatabase.SaveAssets();
            Debug.Log("Portable BattleImpactLab scenes rebuilt. No ProjectBS scene, script, SO or prefab is required.");
        }
        static Sprite Sprite(string relative)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + relative);
            if (!sprite) throw new InvalidOperationException("Missing package sprite: " + relative);
            return sprite;
        }
        static SpriteBattleActor Actor(string name, Sprite sprite, Vector2 feet, bool player)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.position = feet;
            var visual = new GameObject("Body");
            visual.transform.SetParent(go.transform, false);
            var body = visual.AddComponent<SpriteRenderer>();
            body.sprite = sprite;
            float worldHeight = player ? 1.9f : 1.8f;
            visual.transform.localScale = Vector3.one * worldHeight / Mathf.Max(.001f, sprite.bounds.size.y);
            visual.transform.localPosition = Vector3.up * worldHeight * .5f;
            body.sortingOrder = 100;
            var collider = go.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(.55f, .4f);
            collider.offset = new Vector2(0, .2f);
            collider.isTrigger = true;
            var actor = go.AddComponent<SpriteBattleActor>();
            actor.Body = body; actor.Player = player; actor.MaxHealth = player ? 1000 : 500;
            actor.MovementBounds = new Rect(-7, -2.8f, 14, 4.4f);
            actor.BlockingLayers = 1; // Default-layer solid colliders; actors use trigger colliders.
            go.SetActive(true);
            return actor;
        }
        static void Build(string name, CommandMode mode)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera"; camera.orthographic = true; camera.orthographicSize = 5.4f;
            camera.transform.position = new Vector3(0, 0, -10);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.04f, .04f, .055f);
            var map = new GameObject("Chapter 1 - first battle background").AddComponent<SpriteRenderer>();
            map.sprite = Sprite("Art/Maps/Chapter1FirstBattle.png");
            map.sortingOrder = -100;
            map.transform.localScale = Vector3.one * 10.8f / map.sprite.bounds.size.y;
            var player = Actor("Seojin", Sprite("Art/Characters/SeojinIdle.png"), new Vector2(-2.2f, -1.4f), true);
            var enemySprite = Sprite("Art/Characters/BlackClothRaiderIdle.png");
            var enemy1 = Actor("Black cloth raider 1", enemySprite, new Vector2(-.15f, -1.4f), false);
            var enemy2 = Actor("Black cloth raider 2", enemySprite, new Vector2(.9f, -1.15f), false);
            var enemy3 = Actor("Black cloth raider 3", enemySprite, new Vector2(1.75f, -1.5f), false);
            var rig = new GameObject("BattleImpactLab - settings and coordination");
            rig.SetActive(false);
            var settings = rig.AddComponent<NativeGameSettings>();
            settings.CommandSystem = mode == CommandMode.FixedCommand ? CommandInputMode.SequenceOnly : CommandInputMode.Rhythm;
            settings.ComboStart = ComboStartCondition.ManualAction;
            var backend = rig.AddComponent<SampleCombatBridge>();
            backend.Player = player; backend.Targets = new[] { enemy1, enemy2, enemy3 };
            var bus = rig.AddComponent<NativePresentationEvents>();
            var effects = rig.AddComponent<NativeEffectOptions>();
            effects.ParticleEnabled = false;
            var cameraEffect = rig.AddComponent<NativeCameraEffect>(); cameraEffect.Target = camera;
            effects.CameraEffect = cameraEffect;
            var screen = rig.AddComponent<NativeScreenPresentation>();
            screen.Events = bus; screen.CameraEffect = cameraEffect;
            screen.FlashEffect = rig.AddComponent<NativeScreenFlashEffect>();
            screen.LegacyOptions = effects; screen.UseCommandStepEffects = true;
            effects.ScreenPresentation = screen;
            var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "Art/Fonts/EBSHunminjeongeumSB.ttf");
            var text = rig.AddComponent<CommandRhythmTextPresenter>();
            text.FontOverride = font; text.WorldCamera = camera;
            text.FontSize = 64; text.Lifetime = .9f; text.HoldSeconds = .25f; text.PopScale = .15f;
            // Pose approval does not authorize the separate glyph image set.
            text.UseGlyphSprites = false; text.GlyphSpritesApproved = false;
            MonoBehaviour view;
            var ui = new GameObject("Command board - adjust Anchor and PixelOffset");
            ui.SetActive(false);
            if (mode == CommandMode.FixedCommand) { var v = ui.AddComponent<FixedCommandView>(); v.DisplayFont = font; view = v; }
            else if (mode == CommandMode.BeatSweep) { var v = ui.AddComponent<InkBeatSweepView>(); v.DisplayFont = font; view = v; }
            else { var v = ui.AddComponent<ApproachingNotesView>(); v.DisplayFont = font; v.Anchor = new Vector2(.5f,.72f); view = v; }
            ui.SetActive(true);
            PrefabUtility.SaveAsPrefabAssetAndConnect(ui,Root+"Prefabs/CommandUI/"+mode+".prefab",InteractionMode.AutomatedAction);
            var attack = rig.AddComponent<NativeComboAttackPresentation>();
            attack.Events = bus; attack.MoveOnCommandCommit = true; attack.HoldPoseUntilNextCommand = true;
            attack.PoseGapHoldSeconds = .8f;
            attack.PoseMode = NativeAttackPoseMode.AttackPoseSprites; attack.AttackPoseSpritesApproved = true;
            var paths = new[] { "A/seojin-dung-v2.png", "A/seojin-gi-v2.png", "A/seojin-deok-v2.png", "B/seojin-kung-v2.png", "B/seojin-deo-v2.png", "B/seojin-reo-v2.png" };
            var slots = new[] { attack.DungPose, attack.GiPose, attack.DeokPose, attack.KungPose, attack.DeoPose, attack.ReoPose };
            for (int i=0;i<slots.Length;i++) { slots[i].Sprite=Sprite("Art/ReviewRequests/SeojinPoses/"+paths[i]); slots[i].Hold=.15f; slots[i].WorldHeight=2.1f; }
            attack.InkImpactSprites = new[] { Sprite("Art/ImpactSets/Ink/ink-impact-v1.png"), Sprite("Art/ImpactSets/Ink/ink-slash-v1.png") };
            attack.ComicImpactSprites = new[] { Sprite("Art/ImpactSets/ComicSfx/comic-impact-v1.png"), Sprite("Art/ImpactSets/ComicSfx/comic-slash-v1.png") };
            attack.OverrideParticleTiming = true; attack.ParticleHoldSeconds = .45f; attack.ParticleFadeSeconds = .35f;
            var distances = new[] { .55f,.25f,.25f,.7f,.12f,.12f,.12f,.12f };
            for(int i=0;i<8;i++) { attack.Steps[i].MoveDistance=distances[i]; attack.Steps[i].MoveSpeed=5; }
            var slash = rig.AddComponent<SharpContactFeedback>(); slash.Events=bus;slash.FontOverride=font;
            var coordinator = rig.AddComponent<ComboCoordinator>();
            coordinator.Settings=settings; coordinator.Combat=backend; coordinator.CommandView=view;
            coordinator.Presentation=bus; coordinator.RhythmText=text; coordinator.Effects=effects;
            var action = rig.AddComponent<ComboStartAction>(); action.Coordinator=coordinator;
            rig.SetActive(true);
            if (!EditorSceneManager.SaveScene(scene, Root+"Scenes/"+name+".unity")) throw new InvalidOperationException("Scene save failed: "+name);
        }
    }
}
#endif
