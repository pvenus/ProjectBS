#if BATTLE_IMPACT_NATIVE_STATIC_TESTS
using System;
using BattleImpactLab;
internal static class NativeCommandPatternStaticTests
{
    static void Check(bool condition,string name) { if(!condition)throw new Exception(name); }
    static void Main()
    {
        var profile=NativeCommandPattern.CreateNativeProfile();
        var expectedActions=new[]{"J","K","K","L","I","I","I","I"};
        var expectedSlots=new[]{"active_5","active_6","active_7","active_5","active_8","active_8","active_8","active_8"};
        var expectedHits=new[]{0,0,1,1,0,1,2,3};
        var expectedSyllables=new[]{"덩","기","덕","쿵","더","러","러","러"};
        Check(profile.Steps.Length==8,"native 4-input sequence length");
        int nativeProjectiles=0,commandAttacks=0,completion=0;
        var core=new ComboCore(profile);
        core.Commit(new AttackCommitted{CasterId="native-seojin",ExecutionId="basic-1",At=0});
        string parent=core.Active.Id;
        core.Judged+=j=>{
            if(j.Grade==JudgementGrade.Fail)return;
            int i=j.StepIndex;
            Check(core.Active.Id==parent,"same parent");
            Check(profile.Steps[i].Action==expectedActions[i],"action "+i);
            Check(NativeCommandPattern.Slot(i)==expectedSlots[i],"native slot "+i);
            Check(NativeCommandPattern.Hit(i)==expectedHits[i],"native hit "+i);
            commandAttacks++;
            int n=NativeCommandPattern.SubhitCount(i);nativeProjectiles+=n;
            Check(n==1 && NativeCommandPattern.Syllable(i)==expectedSyllables[i],"one key / one attack / one syllable "+i);
            for(int sub=0;sub<n;sub++)
                Check((NativeCommandPattern.ComboIndex(i,sub)==3)==(i==7&&sub==0),"only final roll attack requests final native stun");
            Check(!core.Commit(new AttackCommitted{CasterId="native-seojin",ExecutionId="child-"+i,ParentOpportunityId=parent,At=profile.Steps[i].Offset}),"child never opens opportunity");
        };
        core.Followup+=r=>completion++;
        for(int i=0;i<8;i++)core.Input(new CommandInputIntent{OpportunityId=parent,Action=expectedActions[i],At=profile.Steps[i].Offset});
        Check(commandAttacks==8 && nativeProjectiles==8 && completion==1,"8 command attacks / 8 syllables / no completion attack");
        bool rejected=false;try{NativeCommandPattern.Slot(8);}catch(ArgumentOutOfRangeException){rejected=true;}
        Check(rejected,"out-of-range native selection rejected");
        Console.WriteLine("PASS native pattern: 8 actions, native slot/hit mapping, one attack per syllable, final-only stun, parent nonrecursion, completion without extra attack.");
    }
}
#endif
