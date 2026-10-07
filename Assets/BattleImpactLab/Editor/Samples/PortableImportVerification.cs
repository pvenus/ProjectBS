#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BattleImpactLab.EditorTools
{
    public static class PortableImportVerification
    {
        static int assertions;
        static readonly List<string> evidence = new List<string>();
        static readonly string[] Keys = { "J","K","K","L","I","I","I","I" };
        const string BatchKey="BattleImpactLab.PortableVerification.Running";
        [InitializeOnLoadMethod]
        static void ResumeAfterReload()
        {
            if(!SessionState.GetBool(BatchKey,false)) return;
            assertions=SessionState.GetInt(BatchKey+".Assertions",0);
            var path=EvidencePath();
            if(File.Exists(path)) evidence.AddRange(File.ReadAllLines(path));
            EditorApplication.playModeStateChanged-=PlayState;
            EditorApplication.playModeStateChanged+=PlayState;
            EditorApplication.update-=AwaitPlay;
            EditorApplication.update+=AwaitPlay;
        }
        public static void RunBatch()
        {
            try
            {
                PortableBattleSceneBuilder.BuildAll();
                CheckAssetClosure();
                EditorSceneManager.OpenScene(PortableBattleSceneBuilder.DefaultScene);
                SessionState.SetBool(BatchKey,true);
                SessionState.SetInt(BatchKey+".Assertions",assertions);
                File.WriteAllLines(EvidencePath(),evidence);
                EditorApplication.playModeStateChanged += PlayState;
                EditorApplication.update+=AwaitPlay;
                EditorApplication.EnterPlaymode();
            }
            catch(Exception error) { Finish(error); }
        }
        static void PlayState(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode) { EditorApplication.update-=AwaitPlay;EditorApplication.update+=AwaitPlay; }
        }
        static void AwaitPlay()
        {
            if(!Application.isPlaying||EditorApplication.isCompiling) return;
            EditorApplication.update-=AwaitPlay;
            RunPlayChecks();
        }
        static void Require(bool value,string name)
        {
            assertions++;
            if(!value) throw new InvalidOperationException(name);
            evidence.Add("PASS: "+name);
        }
        static void CheckAssetClosure()
        {
            var root=PortableBattleSceneBuilder.Root.TrimEnd('/');
            foreach(string scene in new[] {"BattleImpactLab","BattleOption1","BattleOption2","BattleOption3"})
            {
                foreach(string dependency in AssetDatabase.GetDependencies(root+"/Scenes/"+scene+".unity",true))
                    Require(dependency.StartsWith(root+"/",StringComparison.Ordinal) || dependency.StartsWith("Resources/unity_builtin_extra",StringComparison.Ordinal) || dependency.StartsWith("Library/unity default resources",StringComparison.Ordinal),"self-contained scene dependency: "+dependency);
            }
        }
        static void Advance(ComboCoordinator c,float seconds)
        {
            while(seconds>.00001f) { float dt=Mathf.Min(.02f,seconds); c.TickSimulation(dt); seconds-=dt; }
        }
        static ComboCoordinator Probe(out PortableProbeBridge bridge,ComboStartCondition start=ComboStartCondition.ManualAction)
        {
            var go=new GameObject("Portable adversarial verification"); go.SetActive(false);
            var actor=go.AddComponent<SpriteBattleActor>(); actor.Player=true;
            var settings=go.AddComponent<NativeGameSettings>(); settings.CommandSystem=CommandInputMode.SequenceOnly;settings.ComboStart=start;
            bridge=go.AddComponent<PortableProbeBridge>(); bridge.Player=actor;
            var bus=go.AddComponent<NativePresentationEvents>();
            var c=go.AddComponent<ComboCoordinator>(); c.Settings=settings;c.Combat=bridge;c.Presentation=bus;c.ShowDiagnostics=false;
            go.SetActive(true); c.TickSimulation(.01f); return c;
        }
        static void BeginPending(ComboCoordinator c)
        {
            var backend=(PortableProbeBridge)c.Combat;int before=backend.Attempts;
            Require(c.TryStartManualAction(),"manual starter accepted");c.SubmitCommand("J");Advance(c,.14f);
            Require(c.HasPendingAttacks&&backend.Attempts==before+1&&backend.LastRequest.ParentOpportunityId==c.ActiveOpportunity.Id,"fresh asynchronous request dispatched for this case");
        }
        static void RunPlayChecks()
        {
            try
            {
                Require(Application.isPlaying,"entered actual Unity Play Mode in empty project");
                var sample=UnityEngine.Object.FindFirstObjectByType<SampleCombatBridge>();
                var c=UnityEngine.Object.FindFirstObjectByType<ComboCoordinator>();
                Require(sample!=null&&c!=null,"standalone scene has sample backend/coordinator");
                sample.IgnoreFocusForAutomatedTests=true;
                c.TickSimulation(.02f);
                Require(sample.Player.Body!=null&&sample.Player.Body.sprite!=null,"Seojin sprite assigned");
                Require(sample.Targets.Length==3&&sample.Targets[0].Body.sprite!=null,"real enemy sprites assigned");
                Require(GameObject.Find("Chapter 1 - first battle background").GetComponent<SpriteRenderer>().sprite!=null,"chapter 1 map sprite assigned");
                var poses=c.GetComponent<NativeComboAttackPresentation>();
                Require(poses.AttackPoseSpritesApproved&&poses.PoseMode==NativeAttackPoseMode.AttackPoseSprites&&poses.DungPose.Ready&&poses.GiPose.Ready&&poses.DeokPose.Ready&&poses.KungPose.Ready&&poses.DeoPose.Ready&&poses.ReoPose.Ready,"six approved poses usable");
                Require(!c.RhythmText.GlyphSpritesApproved&&!c.RhythmText.UseGlyphSprites,"unapproved glyphs not enabled");
                int commitCount=sample.CommittedCommandCount,damageCount=sample.AppliedDamageCount;
                Require(c.TryStartManualAction(),"scene Space action API starts rhythm opportunity");
                double opened=c.ActiveOpportunity.OpenedAt;
                var pattern=c.ActiveOpportunity.Profile.Steps;
                for(int i=0;i<8;i++)
                {
                    Advance(c,(float)(opened+pattern[i].Offset-c.ClockNow));
                    var position=sample.Player.Position;
                    c.SubmitCommand(Keys[i]);c.TickSimulation(.001f);
                    if(i==0)
                    {
                        Advance(c,.04f);
                        c.Paused=true;c.TickSimulation(.1f);
                        poses.SendMessage("FixedUpdate",SendMessageOptions.RequireReceiver);
                        Require(sample.Player.Position==position,"pause clears unspent presentation movement budget");
                        c.Paused=false;Advance(c,.04f);
                        poses.SendMessage("FixedUpdate",SendMessageOptions.RequireReceiver);
                        Require(sample.Player.Position.x>position.x,"committed command moves caster in explicit Play Mode physics step");
                    }
                }
                Advance(c,.85f);
                Require(sample.CommittedCommandCount==commitCount+8,"eight successful rhythm syllables execute exactly eight attacks");
                Require(sample.AppliedDamageCount>damageCount,"commands apply actual positive damage");
                Require(c.RhythmText.ShownCount==8,"one spoken syllable per committed command; no starter syllable");
                foreach(var target in sample.Targets) Require(target.Body.enabled&&!target.Body.forceRenderingOff&&target.Body.color.a==1,"target remains visible after hits: "+target.name);
                Require(sample.Player.Body.enabled&&!sample.Player.Body.forceRenderingOff,"player body restored after combo pose lease");
                c.Paused=true;double paused=c.ClockNow;var before=sample.Player.Position;c.TickSimulation(1);
                Require(c.ClockNow==paused&&sample.Player.Position==before,"pause freezes shared clock and motion");c.Paused=false;
                var wall=new GameObject("Collider sweep verification wall").AddComponent<BoxCollider2D>();
                wall.size=new Vector2(.1f,1);wall.transform.position=sample.Player.Position+new Vector2(.4f,.2f);
                Physics2D.SyncTransforms();var swept=sample.Player.SweepMove(new Vector2(.5f,0));
                Require(swept.x>=0&&swept.x<.15f,"real Collider2D sweep prevents crossing solid wall");
                UnityEngine.Object.DestroyImmediate(wall.gameObject);
                AdversarialChecks();
                Finish(null);
            }
            catch(Exception error){Finish(error);}
        }
        static void AdversarialChecks()
        {
            var c=Probe(out var b);int commands=0,completed=0,cancelled=0;
            c.Presentation.CommandCommitted+=_=>commands++;
            c.Presentation.ComboCompleted+=_=>completed++;
            c.Presentation.Cancelled+=_=>cancelled++;
            BeginPending(c);var callback=b.LastCallback;var cue=b.LastCue;
            callback(cue);callback(cue);
            Require(commands==1,"duplicate asynchronous commit callback ignored");
            c.CancelCombo();callback(cue);Require(commands==1,"callback after explicit cancellation ignored");
            BeginPending(c);callback=b.LastCallback;cue=b.LastCue;
            c.Paused=true;c.TickSimulation(.1f);callback(cue);
            Require(commands==1&&!c.HasPendingAttacks,"pause cancels pending execution and invalidates callback");c.Paused=false;c.TickSimulation(.01f);
            BeginPending(c);callback=b.LastCallback;cue=b.LastCue;b.Allowed=false;c.TickSimulation(.1f);callback(cue);
            Require(commands==1&&!c.HasPendingAttacks,"focus/input block invalidates pending commit");b.Allowed=true;c.TickSimulation(.01f);
            BeginPending(c);Advance(c,2.1f);
            Require(!c.HasPendingAttacks&&commands==1,"admission without actual commit times out without attack presentation");
            BeginPending(c);callback=b.LastCallback;cue=b.LastCue;int oldCancels=b.CancelCount;
            var newBackend=c.gameObject.AddComponent<PortableProbeBridge>();newBackend.Player=b.Player;c.Combat=newBackend;c.TickSimulation(.01f);callback(cue);
            Require(b.CancelCount>oldCancels&&commands==1,"backend swap cancels old producer and ignores its callback");b=newBackend;
            Require(c.TryStartManualAction(),"new backend can start");b.Player.Stagger(.2f,c.ClockNow);c.SubmitCommand("J");
            Require(c.ActiveOpportunity.StepIndex==0,"staggered player cannot get a false successful input");Advance(c,.3f);c.CancelCombo();
            c.Presentation.CommandStarting+=_=>c.CancelCombo();int attempts=b.Attempts;
            Require(c.TryStartManualAction(),"reentrant start case begins");c.SubmitCommand("J");Advance(c,.14f);
            Require(b.Attempts==attempts,"reentrant cancellation from starting event prevents backend execution");
            UnityEngine.Object.DestroyImmediate(c.gameObject);
            c=Probe(out b);c.CommandJudged+=_=>c.CancelCombo();Require(c.TryStartManualAction(),"reentrant judgement case starts");c.SubmitCommand("J");c.TickSimulation(.1f);
            Require(b.Attempts==0&&!c.HasPendingAttacks,"reentrant judgement cancellation cannot enqueue attack");UnityEngine.Object.DestroyImmediate(c.gameObject);
            c=Probe(out b);commands=0;completed=0;c.Presentation.CommandCommitted+=_=>commands++;c.Presentation.ComboCompleted+=_=>completed++;
            Require(c.TryStartManualAction(),"failure-drain case starts");c.SubmitCommand("J");c.SubmitCommand("wrong");c.TickSimulation(.02f);
            Require(b.Attempts==1,"successful key preceding wrong key is retained");b.LastCallback(b.LastCue);c.TickSimulation(.01f);
            Require(commands==1&&completed==0,"failed pattern drains accepted attack without full-combo success");UnityEngine.Object.DestroyImmediate(c.gameObject);
            c=Probe(out b,ComboStartCondition.AttackCommitted);int basic=0;c.Presentation.BasicCommitted+=_=>basic++;
            b.SendBasic(new NativeAttackCue{Caster=b.Player.gameObject,Receipt="invalid",At=double.NaN});
            Require(basic==0&&c.ActiveOpportunity==null,"invalid basic timestamp cannot start/publish");
            var valid=new NativeAttackCue{Caster=b.Player.gameObject,Receipt="basic-valid",At=c.ClockNow};b.SendBasic(valid);b.SendBasic(valid);
            Require(basic==1&&c.ActiveOpportunity?.State==OpportunityState.Active,"duplicate basic receipt publishes/starts once");
            int damages=0;c.Presentation.DamageApplied+=_=>damages++;
            b.SendDamage(new NativeDamageCue{Attacker=b.Player.gameObject,Target=b.Player.gameObject,Damage=1,At=double.PositiveInfinity});
            Require(damages==0,"invalid damage timestamp rejected");UnityEngine.Object.DestroyImmediate(c.gameObject);
            c=Probe(out b,ComboStartCondition.Always);Advance(c,1.5f);
            Require(c.ActiveOpportunity?.State==OpportunityState.Active,"Always initial restart delay opens first opportunity");
            c.SubmitCommand("wrong");c.TickSimulation(.01f);
            Require(c.ActiveOpportunity.State==OpportunityState.Failed,"Always does not reopen before failed presentation cleanup");Advance(c,1.5f);
            Require(c.ActiveOpportunity.State==OpportunityState.Active,"Always reopens after configured delay");UnityEngine.Object.DestroyImmediate(c.gameObject);
            var first=Probe(out var firstBackend);var second=Probe(out var secondBackend);
            BeginPending(first);BeginPending(second);
            Require(firstBackend.LastRequest.Receipt!=secondBackend.LastRequest.Receipt,"different coordinators cannot reuse command damage receipts");
            UnityEngine.Object.DestroyImmediate(first.gameObject);UnityEngine.Object.DestroyImmediate(second.gameObject);
        }
        static void Finish(Exception error)
        {
            string path=EvidencePath();
            evidence.Add(error==null?"RESULT: PASS / assertions="+assertions:"RESULT: FAIL / "+error);
            File.WriteAllLines(path,evidence);
            EditorApplication.playModeStateChanged-=PlayState;
            EditorApplication.update-=AwaitPlay;
            SessionState.SetBool(BatchKey,false);
            if(error!=null) Debug.LogException(error);else Debug.Log("Portable import and actual Play Mode checks PASS: "+assertions);
            EditorApplication.Exit(error==null?0:1);
        }
        static string EvidencePath()=>Path.Combine(Directory.GetParent(Application.dataPath).FullName,"PortableImportEvidence.txt");
    }
}
#endif
