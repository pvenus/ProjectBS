using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BattleImpactLab
{
    // The existing combo core remains the only timing judge. This view draws its clock.
    public sealed class InkBeatSweepView : MonoBehaviour, ICommandView
    {
        public Vector2 Anchor = new Vector2(.5f, .76f);
        public float Width = 880, ResultSeconds = 1.2f;
        public bool CaptureKeyboard = true;
        public Font DisplayFont;
        public Color Paper = new Color(.89f,.86f,.77f,.94f);
        public Color Ink = new Color(.075f,.085f,.10f,1);
        public Color Success = new Color(.25f,.63f,.42f,1);
        public event Action<string> InputIntent;
        ComboOpportunity current;
        JudgementGrade?[] grades = Array.Empty<JudgementGrade?>();
        string trackedId, result;
        double now, resultUntil;
        int inputFrame = -1;
        bool wasActive;
        Font fallback;
        GUIStyle label, symbol, detail;

        void Awake()
        {
            fallback = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Noto Sans CJK KR", "Arial" }, 24);
        }
        public void Present(ComboOpportunity opportunity, double clockNow)
        {
            now = clockNow;
            if (opportunity != null && opportunity.Id != trackedId)
            {
                trackedId = opportunity.Id;
                grades = new JudgementGrade?[opportunity.Profile?.Steps?.Length ?? 0];
                result = null;
            }
            bool active=opportunity!=null&&opportunity.State==OpportunityState.Active;
            if (wasActive&&!active)
            {
                result = opportunity == null ? "Cancelled" : opportunity.State.ToString();
                resultUntil = now + ResultSeconds;
            }
            current = opportunity;
            wasActive=active;
            if (!CaptureKeyboard || !isActiveAndEnabled || current == null ||
                current.State != OpportunityState.Active || inputFrame == Time.frameCount) return;
            inputFrame = Time.frameCount;
            foreach (var key in new[] { KeyCode.J, KeyCode.K, KeyCode.L, KeyCode.I })
            {
                if (!Pressed(key)) continue;
                InputIntent?.Invoke(key.ToString());
                if (current.State != OpportunityState.Active) break;
            }
        }
        public void ShowJudgement(CommandJudgement judgement)
        {
            if (judgement.OpportunityId != trackedId) return;
            if (judgement.StepIndex >= 0 && judgement.StepIndex < grades.Length)
                grades[judgement.StepIndex] = judgement.Grade;
            result = judgement.Completed ? "Combo complete" : judgement.Grade.ToString();
            resultUntil = now + ResultSeconds;
        }
        static bool Pressed(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Enum.TryParse(key.ToString(), true, out Key mapped) &&
                Keyboard.current[mapped].wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(key);
#else
            return false;
#endif
        }
        // Each beat reaches its fixed letter cell center at the core's exact offset.
        public static float TimeToFraction(CommandProfile profile, double elapsed)
        {
            if (profile?.Steps == null || profile.Steps.Length == 0) return 0;
            int count=profile.Steps.Length;
            double previousTime=profile.Steps[0].Offset-profile.BadWindow;
            float previousPosition=0;
            if(elapsed<=previousTime)return 0;
            for(int i=0;i<count;i++)
            {
                double beat=profile.Steps[i].Offset;
                float center=(i+.5f)/count;
                if(elapsed<=beat)
                    return Mathf.Lerp(previousPosition,center,Mathf.Clamp01((float)((elapsed-previousTime)/Math.Max(.001,beat-previousTime))));
                previousTime=beat;previousPosition=center;
            }
            return Mathf.Lerp(previousPosition,1,Mathf.Clamp01((float)((elapsed-previousTime)/Math.Max(.001,profile.BadWindow))));
        }
        void OnGUI()
        {
            bool active = current != null && current.State == OpportunityState.Active;
            bool showResult = !string.IsNullOrEmpty(result) && now < resultUntil;
            if (!active && !showResult) return;
            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter, fontSize=20 };
                symbol = new GUIStyle(label) { fontSize=30, fontStyle=FontStyle.Bold };
                detail = new GUIStyle(label) { fontSize=14 };
            }
            var font = DisplayFont != null ? DisplayFont : fallback;
            label.font = symbol.font = detail.font = font;
            label.normal.textColor = symbol.normal.textColor = detail.normal.textColor = Ink;
            var saved = GUI.color;
            float width = Mathf.Min(Width, Mathf.Max(1,Screen.width-24));
            float left = Mathf.Clamp(Anchor.x*Screen.width-width/2, 12, Mathf.Max(12,Screen.width-width-12));
            float top = Mathf.Clamp(Anchor.y*Screen.height-76, 12, Mathf.Max(12,Screen.height-174));
            Fill(new Rect(left,top,width,158), Paper);
            GUI.color=Color.white;
            GUI.Label(new Rect(left,top+2,width,28), "03  수묵 하이브리드 · 고정 문자 / 박자선", label);
            var steps = current?.Profile?.Steps;
            if (steps != null && steps.Length > 0)
            {
                float cell = (width-20)/steps.Length;
                for (int i=0;i<steps.Length;i++)
                {
                    bool passed = i < grades.Length && grades[i].HasValue && grades[i] != JudgementGrade.Fail;
                    Rect rect = new Rect(left+10+i*cell+4,top+34,cell-8,74);
                    Border(rect, passed ? Success : active && i==current.StepIndex ? Ink : new Color(.42f,.42f,.4f,.45f),
                        passed || active && i==current.StepIndex ? 3 : 1);
                    GUI.color=Color.white;
                    GUI.Label(new Rect(rect.x,rect.y+3,rect.width,35), NativeCommandPattern.Syllable(i), symbol);
                    GUI.Label(new Rect(rect.x,rect.y+39,rect.width,27), steps[i].Action+
                        (i<grades.Length && grades[i].HasValue ? " · "+grades[i].Value : ""), detail);
                }
                Rect rail = new Rect(left+10,top+119,width-20,12);
                Fill(rail,new Color(.4f,.4f,.37f,.22f));
                for(int i=0;i<steps.Length;i++)
                {
                    float x = rail.x+TimeToFraction(current.Profile,steps[i].Offset)*rail.width;
                    Fill(new Rect(x-1,rail.y-3,2,18),Ink);
                }
                if(active && current.Profile.InputMode==CommandInputMode.Rhythm)
                {
                    float cursor = rail.x+TimeToFraction(current.Profile,now-current.OpenedAt)*rail.width;
                    Fill(new Rect(cursor-2,top+31,4,102),Ink);
                    Fill(new Rect(cursor-6,rail.y+8,12,5),Ink);
                }
                GUI.color=Color.white;
                GUI.Label(new Rect(left,top+132,width,22), current.Profile.InputMode==CommandInputMode.Rhythm ?
                    "박자선이 눈금에 닿을 때 입력 · I × 4 = 한 구절 · Perfect / Good / Bad" :
                    "순서 입력 · J K K L I I I I · I × 4 = 한 구절", detail);
            }
            if(showResult) { Fill(new Rect(left,top-29,width,28),Paper); GUI.color=Color.white; GUI.Label(new Rect(left,top-29,width,28),result,label); }
            GUI.color=saved;
        }
        static void Fill(Rect rect,Color color) { GUI.color=color; GUI.DrawTexture(rect,Texture2D.whiteTexture); }
        static void Border(Rect rect,Color color,float size)
        {
            Fill(new Rect(rect.x,rect.y,rect.width,size),color);
            Fill(new Rect(rect.x,rect.yMax-size,rect.width,size),color);
            Fill(new Rect(rect.x,rect.y,size,rect.height),color);
            Fill(new Rect(rect.xMax-size,rect.y,size,rect.height),color);
        }
        void OnDisable() { current=null; trackedId=null; result=null; inputFrame=-1; wasActive=false; }
        void OnDestroy() { if(fallback!=null)Destroy(fallback); }
    }
}
