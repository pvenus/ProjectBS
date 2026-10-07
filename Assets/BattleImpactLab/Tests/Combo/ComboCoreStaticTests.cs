#if BATTLE_IMPACT_LAB_STATIC_TESTS
using System;
using BattleImpactLab;
internal static class ComboCoreStaticTests
{
    static void Check(bool value, string name) { if (!value) throw new Exception(name); }
    static AttackCommitted Attack(string id, double at = 0, string parent = null) => new AttackCommitted { CasterId = "pilot", ExecutionId = id, At = at, ParentOpportunityId = parent };
    static CommandProfile Profile() => new CommandProfile { InputMode = CommandInputMode.Rhythm, PerfectWindow = .1f, GoodWindow = .15f, BadWindow = .2f, Steps = new[] { new CommandStep { Action = "J", Symbol = "덩", Offset = 1 } } };
    static void Main()
    {
        var core = new ComboCore(Profile()); int followups = 0, judgements = 0;
        core.Followup += x => { followups++; Check(x.ParentOpportunityId != null, "parent carried"); };
        core.Judged += x => { judgements++; Check(x.Grade != JudgementGrade.Fail || !x.Completed, "failure never reports successful pattern completion"); };
        Check(core.Commit(Attack("miss")), "miss commit opens without contact");
        string id = core.Active.Id;
        Check(!core.Commit(Attack("miss")), "duplicate commit");
        Check(!core.Commit(Attack("other", .1)), "no active reset");
        Check(core.Active.Id == id && core.Active.OpenedAt == 0, "identity preserved");
        core.Tick(.5); core.Tick(.5); Check(core.Active.State == OpportunityState.Active, "paused clock stable");
        core.Input(new CommandInputIntent { OpportunityId = "stale", Action = "J", At = 1 });
        Check(judgements == 0, "stale input ignored");
        core.Input(new CommandInputIntent { OpportunityId = id, Action = "J", At = 1.2 });
        Check(core.Active.State == OpportunityState.Success && followups == 1, "inclusive success boundary");
        core.Input(new CommandInputIntent { OpportunityId = id, Action = "J", At = 1.2 });
        Check(followups == 1, "followup once");
        Check(!core.Commit(Attack("follow", 1.3, id)), "no recursive opportunity");
        Check(!core.Commit(Attack("other", 1.3)), "ignored active receipt retained");
        Check(core.Commit(Attack("new", 1.3)), "next attack opens");
        core.Input(new CommandInputIntent { OpportunityId = core.Active.Id, Action = "K", At = 2.3 });
        Check(core.Active.State == OpportunityState.Failed && followups == 1, "wrong action fails without followup");
        Check(core.Commit(Attack("expiry", 2.3)), "combat continues after failure");
        core.Tick(3.50001); Check(core.Active.State == OpportunityState.Expired, "missed step expires");
        Check(core.Commit(Attack("cancel", 3.6)), "combat continues after expiry");
        core.Cancel(); core.Cancel(); Check(core.Active.State == OpportunityState.Cancelled && judgements == 4, "cancel once");
        Check(!core.Commit(Attack("past", 0)), "clock rewind ignored");
        var repeat = new ComboCore(new CommandProfile { Steps = new[] { new CommandStep { Action="K", Offset=1 }, new CommandStep { Action="K", Offset=2 } } });
        repeat.Commit(Attack("repeat"));
        repeat.Input(new CommandInputIntent { OpportunityId=repeat.Active.Id, Action="K", At=1 });
        Check(repeat.Active.StepIndex == 1 && repeat.Active.State == OpportunityState.Active, "repeat count data driven");
        repeat.Input(new CommandInputIntent { OpportunityId=repeat.Active.Id, Action="K", At=2 });
        Check(repeat.Active.State == OpportunityState.Success, "repeat complete");
        bool invalid = false; try { new ComboCore(new CommandProfile { Steps = new CommandStep[0] }); } catch (ArgumentException) { invalid = true; }
        Check(invalid, "invalid profile rejected");
        PerCommandAttackRegression();
        InputModesAndGradesRegression();
        Console.WriteLine("PASS ComboCore: commit, dedup, pause clock, boundary, stale input, followup, failure, expiry, cancel, rewind, repeat profile, seven per-command attack callbacks, unlimited sequence mode, four rhythm grades on both boundary sides, rhythm expiry, parent nonrecursion and failure/cancel suppression.");
    }

    static void InputModesAndGradesRegression()
    {
        double[] errors = { .18, .18001, .35, .35001, .65, .65001 };
        JudgementGrade[] grades = { JudgementGrade.Perfect, JudgementGrade.Good, JudgementGrade.Good, JudgementGrade.Bad, JudgementGrade.Bad, JudgementGrade.Fail };
        for (int i = 0; i < errors.Length; i++) {
            foreach (int side in new[] { -1, 1 }) {
                var profile = new CommandProfile { InputMode = CommandInputMode.Rhythm, Steps = new[] { new CommandStep { Action = "J", Offset = 1 } } };
                var core = new ComboCore(profile); int count = 0; JudgementGrade grade = JudgementGrade.Fail; bool completed = false;
                core.Judged += j => { count++; grade = j.Grade; completed = j.Completed; };
                core.Commit(Attack("boundary"));
                core.Input(new CommandInputIntent { OpportunityId = core.Active.Id, Action = "J", At = 1 + side * errors[i] });
                Check(count == 1 && grade == grades[i], "rhythm inclusive grade boundary " + errors[i] + "/" + side);
                Check(completed == (grades[i] != JudgementGrade.Fail), "Bad progresses; Fail does not complete");
            }
        }
        var sequenceProfile = new CommandProfile { Steps = new[] { new CommandStep { Action="J", Offset=1 }, new CommandStep { Action="K", Offset=2 } } };
        var sequence = new ComboCore(sequenceProfile); int successes = 0; int completions = 0;
        sequence.Judged += j => { if (j.Grade != JudgementGrade.Fail) { Check(j.Grade == JudgementGrade.Good, "sequence correct key always Good"); successes++; } if(j.Completed) completions++; };
        sequence.Commit(Attack("unlimited"));
        Check(double.IsPositiveInfinity(sequence.Active.ExpiresAt), "sequence has no deadline");
        // Mutating the input profile does not change the frozen opportunity mode/windows.
        sequenceProfile.InputMode = CommandInputMode.Rhythm; sequenceProfile.BadWindow = 99;
        sequence.Tick(100000);
        Check(sequence.Active.State == OpportunityState.Active && sequence.Active.Profile.InputMode == CommandInputMode.SequenceOnly && sequence.Active.Profile.BadWindow == .65f, "mode/windows snapshot and no timeout");
        sequence.Input(new CommandInputIntent { OpportunityId=sequence.Active.Id, Action="J", At=100000 });
        sequence.Input(new CommandInputIntent { OpportunityId=sequence.Active.Id, Action="K", At=200000 });
        Check(successes == 2 && completions == 1, "long-delay sequence completes");
        sequence.Commit(Attack("wrong-sequence", 200001));
        sequence.Input(new CommandInputIntent { OpportunityId=sequence.Active.Id, Action="K", At=300000 });
        Check(sequence.Active.State == OpportunityState.Failed && successes == 2 && completions == 1, "sequence wrong order fails without attack");
        sequence.Commit(Attack("cancel-sequence", 300001)); sequence.Cancel();
        Check(sequence.Active.State == OpportunityState.Cancelled && completions == 1, "sequence explicit cancel");
        var rhythm = new ComboCore(new CommandProfile { InputMode=CommandInputMode.Rhythm });
        rhythm.Commit(Attack("rhythm-expiry")); rhythm.Tick(.8 + .65 + .00001);
        Check(rhythm.Active.State == OpportunityState.Expired, "rhythm current-step deadline expiry");
    }

    // Models the coordinator's grade-filtered callback; does not execute native Runner attacks.
    static void PerCommandAttackRegression()
    {
        var core = new ComboCore();
        string[] actions = { "J", "K", "K", "L", "I", "I", "I" };
        string[] symbols = { "덩", "기덕", "기덕", "쿵", "더러러러", "더러러러", "더러러러" };
        var seenActions = new System.Collections.Generic.List<string>();
        var seenSymbols = new System.Collections.Generic.List<string>();
        int completedEvents = 0, completionTraces = 0, expectedStep = 0;
        double suppliedTime = 0;
        core.Judged += judgement => {
            if (judgement.Grade == JudgementGrade.Fail) {
                Check(!judgement.Completed, "miss/cancel cannot report completed success");
                return;
            }
            var opportunity = core.Active;
            var step = opportunity.Profile.Steps[judgement.StepIndex];
            Check(judgement.StepIndex == expectedStep++, "each successful step exactly once and in order");
            seenActions.Add(step.Action);
            seenSymbols.Add(step.Symbol);
            if (judgement.Completed) completedEvents++;
            string id = opportunity.Id;
            double openedAt = opportunity.OpenedAt;
            int nextStep = opportunity.StepIndex;
            var state = opportunity.State;
            Check(!core.Commit(Attack("command-child-" + seenActions.Count, suppliedTime, judgement.OpportunityId)), "per-command child attack cannot open opportunity");
            Check(object.ReferenceEquals(core.Active, opportunity) && core.Active.Id == id && core.Active.OpenedAt == openedAt && core.Active.StepIndex == nextStep && core.Active.State == state,
                "child attack preserves active opportunity including final success");
        };
        core.Followup += request => completionTraces++;
        Check(core.Commit(Attack("seven-steps")), "default sequence opens");
        for (int i = 0; i < actions.Length; i++) {
            suppliedTime = core.Active.OpenedAt + core.Active.Profile.Steps[i].Offset;
            core.Input(new CommandInputIntent { OpportunityId = core.Active.Id, Action = actions[i], At = suppliedTime });
        }
        Check(seenActions.Count == 7 && seenSymbols.Count == 7, "seven successful attack callbacks");
        for (int i = 0; i < 7; i++) Check(seenActions[i] == actions[i] && seenSymbols[i] == symbols[i], "action/symbol sequence " + i);
        Check(completedEvents == 1 && completionTraces == 1, "one completion event and trace without extra attack callback");

        expectedStep = 0; suppliedTime = 4;
        Check(core.Commit(Attack("middle-miss", suppliedTime)), "miss regression opens");
        suppliedTime = core.Active.OpenedAt + core.Active.Profile.Steps[0].Offset;
        core.Input(new CommandInputIntent { OpportunityId=core.Active.Id, Action="J", At=suppliedTime });
        int beforeMiss = seenActions.Count;
        suppliedTime = core.Active.OpenedAt + core.Active.Profile.Steps[1].Offset;
        core.Input(new CommandInputIntent { OpportunityId=core.Active.Id, Action="wrong", At=suppliedTime });
        Check(core.Active.State == OpportunityState.Failed && seenActions.Count == beforeMiss, "middle miss does not request success attack");

        expectedStep = 0; suppliedTime = 6;
        Check(core.Commit(Attack("middle-cancel", suppliedTime)), "cancel regression opens");
        suppliedTime = core.Active.OpenedAt + core.Active.Profile.Steps[0].Offset;
        core.Input(new CommandInputIntent { OpportunityId=core.Active.Id, Action="J", At=suppliedTime });
        int beforeCancel = seenActions.Count;
        core.Cancel();
        Check(core.Active.State == OpportunityState.Cancelled && seenActions.Count == beforeCancel, "middle cancel does not request success attack");
        Check(completedEvents == 1 && completionTraces == 1, "failed/cancelled sequences do not emit successful completion");
    }
}
#endif


