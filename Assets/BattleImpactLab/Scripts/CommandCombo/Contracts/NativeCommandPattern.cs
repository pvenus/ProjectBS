using System;
namespace BattleImpactLab
{
    public static class NativeCommandPattern
    {
        public static CommandProfile CreateNativeProfile()
        {
            return new CommandProfile { Id = "v1-native-jangdan", Steps = new[] {
                new CommandStep { Symbol="덩",Action="J",Offset=.8f },
                new CommandStep { Symbol="기덕",Action="K",Offset=1.4f },
                new CommandStep { Symbol="기덕",Action="K",Offset=1.7f },
                new CommandStep { Symbol="쿵",Action="L",Offset=2.3f },
                new CommandStep { Symbol="더러러러",Action="I",Offset=2.9f },
                new CommandStep { Symbol="더러러러",Action="I",Offset=3.25f },
                new CommandStep { Symbol="더러러러",Action="I",Offset=3.6f },
                new CommandStep { Symbol="더러러러",Action="I",Offset=3.95f } } };
        }
        public static string Slot(int step)
        {
            if (step < 0 || step >= 8) throw new ArgumentOutOfRangeException(nameof(step));
            return step == 0 || step == 3 ? "active_5" : step == 1 ? "active_6" : step == 2 ? "active_7" : "active_8";
        }
        public static int Hit(int step) { Slot(step); return step == 2 || step == 3 ? 1 : step >= 4 ? step - 4 : 0; }
        // One accepted key is one attack and one spoken syllable.
        public static int SubhitCount(int step) { Slot(step); return 1; }
        public static string Syllable(int step, int subhit = 0)
        {
            if (subhit < 0 || subhit >= SubhitCount(step)) throw new ArgumentOutOfRangeException(nameof(subhit));
            return step == 0 ? "덩" : step == 1 ? "기" : step == 2 ? "덕" : step == 3 ? "쿵" : step == 4 ? "더" : "러";
        }
        public static int ComboIndex(int step,int subhit)
        {
            int hit=Hit(step);
            if(subhit<0 || subhit>=SubhitCount(step))throw new ArgumentOutOfRangeException(nameof(subhit));
            return step>=4 ? (step==7 ? 3 : Math.Min(hit,2)) : hit;
        }
    }
}
