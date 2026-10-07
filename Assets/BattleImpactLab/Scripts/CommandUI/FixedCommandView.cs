using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BattleImpactLab
{
    /// <summary>Display and input intent only. Present is driven by the coordinator clock.</summary>
    public sealed class FixedCommandView : MonoBehaviour, ICommandView
    {
        [Serializable]
        public sealed class Binding
        {
            public string Action;
            public KeyCode Key;
            public Binding(string action, KeyCode key) { Action = action; Key = key; }
        }

        public Binding[] Bindings = {
            new Binding("J", KeyCode.J), new Binding("K", KeyCode.K),
            new Binding("L", KeyCode.L), new Binding("I", KeyCode.I) };
        public Font DisplayFont;
        [Tooltip("Normalized board center: (0.5, 0.62) is slightly below screen center.")]
        public Vector2 Anchor = new Vector2(.5f, .62f);
        public Vector2 PixelOffset;
        public float BottomMargin = 0f;
        public float ResultSeconds = 1.2f;
        [Min(1)] public float SuccessBorderThickness = 3f;
        public Color SuccessBorderColor = new Color(.3f, .9f, .55f, 1f);
        public bool CaptureKeyboard = true;
        public event Action<string> InputIntent;

        ComboOpportunity current;
        ComboOpportunity lastPresented;
        string trackedId, result;
        double now, resultUntil;
        int inputFrame = -1;
        bool wasActive;
        Font fallbackFont;
        GUIStyle slotStyle, resultStyle, keyStyle, keyStateStyle;
        JudgementGrade?[] grades = new JudgementGrade?[0];

        void Awake()
        {
            // Windows Korean font first; Unity chooses an installed fallback from this list.
            fallbackFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "Noto Sans CJK KR", "Apple SD Gothic Neo", "Arial Unicode MS", "Arial" }, 20);
        }

        public void Present(ComboOpportunity opportunity, double clockNow)
        {
            now = clockNow;
            bool active = opportunity != null && opportunity.State == OpportunityState.Active;
            if (opportunity != null && opportunity.Id != trackedId)
            {
                trackedId = opportunity.Id;
                grades = new JudgementGrade?[opportunity.Profile?.Steps?.Length ?? 0];
                result = null;
                wasActive = false;
            }
            if (wasActive && !active)
                SetResult(opportunity == null ? "종료" : TerminalLabel(opportunity.State));
            current = opportunity;
            if (opportunity != null) lastPresented = opportunity;
            wasActive = active;
            if (!active || !CaptureKeyboard || !isActiveAndEnabled || inputFrame == Time.frameCount) return;
            inputFrame = Time.frameCount;
            // Poll each physical key once; repeated profile steps do not duplicate input.
            if (Bindings == null) return;
            for (int i = 0; i < Bindings.Length; i++)
            {
                Binding binding = Bindings[i];
                if (binding == null || string.IsNullOrEmpty(binding.Action) || !HasAction(binding.Action)) continue;
                bool duplicate = false;
                for (int j = 0; j < i; j++)
                    if (Bindings[j] != null && Bindings[j].Key == binding.Key && HasAction(Bindings[j].Action)) duplicate = true;
                if (!duplicate && Pressed(binding.Key))
                {
                    InputIntent?.Invoke(binding.Action);
                    SyncTerminalState();
                    // Core may synchronously terminate the opportunity in the event callback.
                    if (current == null || current.State != OpportunityState.Active) break;
                }
            }
        }

        public void ShowJudgement(CommandJudgement judgement)
        {
            if (judgement.OpportunityId != trackedId) return;
            if (judgement.StepIndex >= 0 && judgement.StepIndex < grades.Length)
                grades[judgement.StepIndex] = judgement.Grade;
            SetResult(judgement.Completed && judgement.Grade != JudgementGrade.Fail ? "패턴 성공" : GradeLabel(judgement.Grade));
            SyncTerminalState();
        }

        void SyncTerminalState()
        {
            bool active = current != null && current.State == OpportunityState.Active;
            if (wasActive && !active)
                SetResult(current == null ? "종료" : TerminalLabel(current.State));
            wasActive = active;
        }

        string TimingLabel(CommandStep step)
        {
            // Mirror the core's window tolerance for guidance only; never emit a grade.
            const double epsilon = .000001;
            double delta = now - (current.OpenedAt + step.Offset);
            if (Math.Abs(delta) <= current.Profile.PerfectWindow + epsilon) return "Perfect 구간";
            if (Math.Abs(delta) <= current.Profile.GoodWindow + epsilon) return "Good 구간";
            if (Math.Abs(delta) <= current.Profile.BadWindow + epsilon) return "Bad 구간";
            return delta < 0 ? "대기" : "늦음";
        }

        bool HasAction(string action)
        {
            var steps = current?.Profile?.Steps;
            if (steps == null) return false;
            foreach (var step in steps) if (step != null && step.Action == action) return true;
            return false;
        }

        static bool Pressed(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null) return false;
            string name = key.ToString();
            if (key == KeyCode.UpArrow) name = "UpArrow";
            if (Enum.TryParse(name, true, out Key inputKey) && inputKey != Key.None)
                return Keyboard.current[inputKey].wasPressedThisFrame;
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(key);
#else
            return false;
#endif
        }

        string KeyLabel(string action)
        {
            if (Bindings != null)
                foreach (var binding in Bindings)
                    if (binding != null && binding.Action == action) return binding.Key.ToString();
            return "—";
        }

        void SetResult(string label) { result = label; resultUntil = now + Mathf.Max(0, ResultSeconds); }
        static string GradeLabel(JudgementGrade grade) => grade.ToString();
        static string TerminalLabel(OpportunityState state) => state == OpportunityState.Success ? "패턴 성공" : state == OpportunityState.Cancelled ? "취소" : state == OpportunityState.Expired ? "시간 종료" : "실패";

        void OnGUI()
        {
            bool active = current != null && current.State == OpportunityState.Active;
            bool showResult = !string.IsNullOrEmpty(result) && now < resultUntil;
            if (!active && !showResult) return;
            if (slotStyle == null)
            {
                slotStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, fontSize = 28, wordWrap = true };
                resultStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 24 };
                keyStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 40, fontStyle = FontStyle.Bold };
                keyStateStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
            }
            slotStyle.font = resultStyle.font = keyStyle.font = keyStateStyle.font = DisplayFont != null ? DisplayFont : fallbackFont;
            float center = Mathf.Clamp01(Anchor.x) * Screen.width + PixelOffset.x;
            var display = current ?? lastPresented;
            // Retain the sequence receipt during the result duration, even after null closure.
            var steps = active || showResult && display?.Profile?.InputMode == CommandInputMode.SequenceOnly
                ? display?.Profile?.Steps : null;
            Color previous = GUI.color;
            float top = Mathf.Clamp01(Anchor.y) * Screen.height + PixelOffset.y - BottomMargin - 63;
            if (steps != null && steps.Length > 0)
            {
                if (display.Profile.InputMode == CommandInputMode.Rhythm)
                    top = DrawRhythm(steps, center);
                else
                {
                    int columns = Mathf.Max(1, Mathf.Min(steps.Length, Mathf.FloorToInt((Screen.width - 24f) / 104f)));
                    int rows = Mathf.CeilToInt(steps.Length / (float)columns);
                    float width = Mathf.Min(116, Mathf.Max(1, (Screen.width - 24f) / columns));
                    float left = Mathf.Clamp(center - columns * width * .5f, 0, Mathf.Max(0, Screen.width - columns * width));
                    top = Mathf.Clamp01(Anchor.y) * Screen.height + PixelOffset.y - BottomMargin - rows * 55;
                    for (int i = 0; i < steps.Length; i++)
                    {
                        var step = steps[i];
                        if (step == null) continue;
                        bool next = active && i == display.StepIndex;
                        GUI.color = Color.white;
                        string mark = i < grades.Length && grades[i].HasValue ? GradeLabel(grades[i].Value) : next ? "▶ 다음" : (i + 1).ToString();
                        Rect keyRect = new Rect(left + i % columns * width, top + i / columns * 110, width - 6, 104);
                        GUI.Label(new Rect(keyRect.x, keyRect.y + 8, keyRect.width, 52), KeyLabel(step.Action), keyStyle);
                        GUI.Label(new Rect(keyRect.x, keyRect.y + 66, keyRect.width, 28), mark, keyStateStyle);
                        // Only a grade received from core can create a success outline.
                        if (i < grades.Length && grades[i].HasValue && grades[i].Value != JudgementGrade.Fail)
                            DrawSuccessBorder(keyRect);
                    }
                    GUI.color = Color.white;
                    GUI.Label(new Rect(0, top - 32, Screen.width, 30), "커맨드 키 순서 · 시간 제한 없음", resultStyle);
                }
            }
            GUI.color = Color.white;
            if (showResult) GUI.Label(new Rect(0, top - 64, Screen.width, 30), result, resultStyle);
            GUI.color = previous;
        }

        float DrawRhythm(CommandStep[] steps, float center)
        {
            int index = current.StepIndex;
            float top = Mathf.Clamp01(Anchor.y) * Screen.height + PixelOffset.y - BottomMargin - 111;
            if (index < 0 || index >= steps.Length || steps[index] == null) return top;
            int first = index, last = index;
            // A roll is one phrase. Other repeated commands remain individual cues.
            if (steps[index].Symbol == "더러러러")
            {
                while (first > 0 && SamePhrase(steps[first - 1], steps[index])) first--;
                while (last + 1 < steps.Length && SamePhrase(steps[last + 1], steps[index])) last++;
            }
            int count = last - first + 1;
            top = Mathf.Clamp01(Anchor.y) * Screen.height + PixelOffset.y - BottomMargin - 111;
            float width = Mathf.Min(760, Mathf.Max(1, Screen.width - 32));
            float left = Mathf.Clamp(center - width / 2, 0, Mathf.Max(0, Screen.width - width));
            GUI.color = Color.white;
            GUI.Box(new Rect(left, top, width, 92), steps[index].Symbol + "  [" + KeyLabel(steps[index].Action) + "]\n입력 " + (index - first) + "/" + count + " · " + TimingLabel(steps[index]), slotStyle);
            GUI.Label(new Rect(left, top + 94, width, 30), "Perfect / Good / Bad · 세 구간 모두 성공", resultStyle);
            Rect gauge = new Rect(left, top + 128, width, 64);
            Fill(gauge, new Color(.12f, .14f, .18f));
            double start = steps[first].Offset - current.Profile.BadWindow;
            double end = steps[last].Offset + current.Profile.BadWindow;
            double span = Math.Max(.001, end - start);
            // One shared bar: only the current step's windows move as inputs advance.
            DrawWindow(gauge, steps[index].Offset, current.Profile.BadWindow, start, span, new Color(.68f, .4f, .18f));
            DrawWindow(gauge, steps[index].Offset, current.Profile.GoodWindow, start, span, new Color(.2f, .55f, .7f));
            DrawWindow(gauge, steps[index].Offset, current.Profile.PerfectWindow, start, span, new Color(.3f, .7f, .4f));
            for (int beat = first; beat <= last; beat++)
            {
                float x = gauge.x + (float)((steps[beat].Offset - start) / span) * gauge.width;
                bool completed = beat < grades.Length && grades[beat].HasValue && grades[beat].Value != JudgementGrade.Fail;
                Fill(new Rect(x - 1, gauge.y + 34, 2, 30), Color.white);
                if (completed) Fill(new Rect(x - 5, gauge.y + 52, 10, 10), Color.white);
                string mark = completed ? "✓" : beat == index ? "▶" : "";
                GUI.color = Color.white;
                GUI.Label(new Rect(Mathf.Clamp(x - 40, gauge.x, Mathf.Max(gauge.x, gauge.xMax - 80)), gauge.y, 80, 32), (beat - first + 1) + " " + mark, resultStyle);
            }
            float cursor = gauge.x + Mathf.Clamp01((float)((now - current.OpenedAt - start) / span)) * gauge.width;
            Fill(new Rect(Mathf.Min(cursor, gauge.xMax - 3), gauge.y, 3, gauge.height), Color.yellow);
            GUI.color = Color.white;
            GUI.Label(new Rect(left, gauge.yMax + 2, width, 28), "현재 " + (now - current.OpenedAt).ToString("F2") + "초 · 다음 박자 " + steps[index].Offset.ToString("F2") + "초", resultStyle);
            return top;
        }

        static bool SamePhrase(CommandStep a, CommandStep b) => a != null && a.Symbol == b.Symbol && a.Action == b.Action;
        void DrawSuccessBorder(Rect rect)
        {
            float thickness = Mathf.Clamp(SuccessBorderThickness, 1, Mathf.Min(rect.width, rect.height) * .5f);
            Color saved = GUI.color;
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), SuccessBorderColor);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), SuccessBorderColor);
            Fill(new Rect(rect.x, rect.y + thickness, thickness, rect.height - thickness * 2), SuccessBorderColor);
            Fill(new Rect(rect.xMax - thickness, rect.y + thickness, thickness, rect.height - thickness * 2), SuccessBorderColor);
            GUI.color = saved;
        }
        static void Fill(Rect rect, Color color) { GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); }
        static void DrawWindow(Rect bar, float offset, float window, double start, double span, Color color)
        {
            float from = Mathf.Clamp01((float)((offset - window - start) / span));
            float to = Mathf.Clamp01((float)((offset + window - start) / span));
            Fill(new Rect(bar.x + from * bar.width, bar.y, (to - from) * bar.width, bar.height), color);
        }

        void OnDisable() { current = null; lastPresented = null; trackedId = null; wasActive = false; result = null; inputFrame = -1; }
        void OnDestroy() { if (fallbackFont != null) Destroy(fallbackFont); }
    }
}
