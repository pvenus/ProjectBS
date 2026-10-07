using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BattleImpactLab
{
    public enum ApproachingNoteExposure { CurrentPhrase, AllUpcoming }

    // Presentation and input intent only: positions and pulses never judge or execute an attack.
    public sealed class ApproachingNotesView : MonoBehaviour, ICommandView
    {
        [Header("Layout and font")]
        public bool CaptureKeyboard = true;
        public Font DisplayFont;
        [Tooltip("Normalized center of the board; pixel offset is applied afterwards.")]
        public Vector2 Anchor = new Vector2(.5f, .72f);
        public Vector2 PixelOffset;
        [Min(1)] public float RailWidth = 920;
        [Min(1)] public float RailHeight = 94;
        [Min(1)] public float NoteSize = 52;
        [Min(1)] public float TargetCircleDiameter = 72;
        [Min(1)] public int NoteFontSize = 30;
        [Min(1)] public int LabelFontSize = 20;
        [Header("Note presentation")]
        public ApproachingNoteExposure Exposure = ApproachingNoteExposure.CurrentPhrase;
        [Min(.001f)] public float ApproachSeconds = 2.2f;
        [Min(0)] public float ResultSeconds = 1.2f;
        [Min(.001f)] public float GradePulseSeconds = .3f;
        [Min(.001f)] public float AnticipationSeconds = .35f;
        public Color NoteColor = new Color(.3f, .86f, 1, 1);
        public Color TargetColor = new Color(.8f, .95f, 1, 1);
        public Color PerfectColor = new Color(.35f, .95f, .6f, 1);
        public Color GoodColor = new Color(.35f, .8f, 1, 1);
        public Color BadColor = new Color(1, .7f, .3f, 1);
        public Color FailColor = new Color(1, .35f, .35f, 1);
        public event Action<string> InputIntent;

        ComboOpportunity current, lastPresented;
        string trackedId, result;
        double now, resultUntil, pulseStarted = double.NegativeInfinity;
        int inputFrame = -1;
        JudgementGrade? pulseGrade;
        JudgementGrade?[] grades = new JudgementGrade?[0];
        GUIStyle noteStyle, labelStyle, historyStyle;
        Font fallbackFont;
        Texture2D circle;
        bool wasActive;
        static readonly KeyCode[] PhysicalKeys = { KeyCode.J, KeyCode.K, KeyCode.L, KeyCode.I };

        public void Present(ComboOpportunity opportunity, double at)
        {
            now = at;
            bool active = opportunity != null && opportunity.State == OpportunityState.Active;
            if (opportunity != null && opportunity.Id != trackedId)
            {
                ResetPresentation();
                trackedId = opportunity.Id;
                grades = new JudgementGrade?[opportunity.Profile?.Steps?.Length ?? 0];
            }
            if (wasActive && !active) SetResult(opportunity == null ? "종료" : TerminalLabel(opportunity.State));
            current = opportunity;
            if (opportunity != null) lastPresented = opportunity;
            wasActive = active;
            if (!active || !CaptureKeyboard || !isActiveAndEnabled || inputFrame == Time.frameCount) return;
            inputFrame = Time.frameCount;
            // Each physical key is sampled once, regardless of repeated profile steps.
            foreach (var key in PhysicalKeys)
            {
                if (!HasAction(key.ToString()) || !Pressed(key)) continue;
                InputIntent?.Invoke(key.ToString());
                SyncTerminalState();
                if (current == null || current.State != OpportunityState.Active) break;
            }
        }

        public void ShowJudgement(CommandJudgement judgement)
        {
            if (judgement.OpportunityId != trackedId || judgement.StepIndex < 0 || judgement.StepIndex >= grades.Length) return;
            grades[judgement.StepIndex] = judgement.Grade;
            pulseGrade = judgement.Grade;
            pulseStarted = now;
            SetResult(judgement.Completed && Accepted(judgement.Grade) ? "패턴 완료 · " + judgement.Grade : judgement.Grade.ToString());
            SyncTerminalState();
        }

        void SyncTerminalState()
        {
            bool active = current != null && current.State == OpportunityState.Active;
            if (wasActive && !active) SetResult(current == null ? "종료" : TerminalLabel(current.State));
            wasActive = active;
        }
        void SetResult(string label) { result = label; resultUntil = now + Mathf.Max(0, ResultSeconds); }
        static string TerminalLabel(OpportunityState state) => state == OpportunityState.Success ? "패턴 완료" : state == OpportunityState.Cancelled ? "취소" : state == OpportunityState.Expired ? "시간 종료" : "실패";
        static bool Accepted(JudgementGrade grade) => grade == JudgementGrade.Perfect || grade == JudgementGrade.Good || grade == JudgementGrade.Bad;
        bool HasAction(string action)
        {
            var steps = current?.Profile?.Steps;
            if (steps == null) return false;
            foreach (var step in steps) if (step != null && step.Action == action) return true;
            return false;
        }

        // Public geometry API retained: positive offsets approach the right target from the left.
        public static float NotePosition(float judgeX, float travelWidth, double secondsUntil, float approachSeconds)
        {
            return judgeX - (float)(secondsUntil / Math.Max(.001, approachSeconds)) * travelWidth;
        }
        public struct BoardLayout
        {
            public Rect Board, Header, Rail, Caption, History;
            public float Scale;
        }
        // Fits tiny viewports and out-of-range Inspector values without negative rectangles.
        public static BoardLayout CalculateLayout(float screenWidth, float screenHeight, Vector2 anchor,
            Vector2 offset, float requestedWidth, float requestedHeight)
        {
            float w = Mathf.Max(1, Finite(screenWidth, 1)), h = Mathf.Max(1, Finite(screenHeight, 1));
            float margin = Mathf.Min(12, Mathf.Min(w, h) * .04f);
            float availableW = Mathf.Max(.01f, w - margin * 2), availableH = Mathf.Max(.01f, h - margin * 2);
            float scale = Mathf.Min(1, Mathf.Min(availableW / 560, availableH / 210));
            float width = Mathf.Min(availableW, Mathf.Max(1, Finite(requestedWidth, 920)));
            float railHeight = Mathf.Clamp(Finite(requestedHeight, 94) * scale, .01f, Mathf.Max(.01f, availableH - 96 * scale));
            float boardHeight = Mathf.Min(availableH, railHeight + 96 * scale);
            float left = Mathf.Clamp(w * Mathf.Clamp01(Finite(anchor.x, .5f)) + Finite(offset.x, 0) - width * .5f, margin, w - margin - width);
            float top = Mathf.Clamp(h * Mathf.Clamp01(Finite(anchor.y, .72f)) + Finite(offset.y, 0) - boardHeight * .5f, margin, h - margin - boardHeight);
            return new BoardLayout {
                Scale = scale, Board = new Rect(left, top, width, boardHeight),
                Header = new Rect(left, top, width, 34 * scale),
                Rail = new Rect(left, top + 36 * scale, width, railHeight),
                Caption = new Rect(left, top + 38 * scale + railHeight, width, 26 * scale),
                History = new Rect(left, top + 66 * scale + railHeight, width, 28 * scale) };
        }
        static float Finite(float value, float fallback) => float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;

        // Contiguous matching symbols are one phrase, including the two notes in 기덕.
        public static void PhraseRange(CommandStep[] steps, int index, out int first, out int last)
        {
            first = last = index;
            if (steps == null || index < 0 || index >= steps.Length || steps[index] == null) return;
            while (first > 0 && SamePhrase(steps[first - 1], steps[index])) first--;
            while (last + 1 < steps.Length && SamePhrase(steps[last + 1], steps[index])) last++;
        }
        static bool SamePhrase(CommandStep a, CommandStep b) => a != null && b != null && a.Symbol == b.Symbol && a.Action == b.Action;

        void OnGUI()
        {
            bool active = current != null && current.State == OpportunityState.Active;
            bool showResult = !string.IsNullOrEmpty(result) && now < resultUntil;
            if (!active && !showResult) return;
            var display = current ?? lastPresented;
            var steps = display?.Profile?.Steps;
            if (steps == null || steps.Length == 0) return;
            var layout = CalculateLayout(Screen.width, Screen.height, Anchor, PixelOffset, RailWidth, RailHeight);
            EnsureStyles(layout.Scale);
            Color saved = GUI.color;
            // One outer clip also protects the header and history on small viewports.
            GUI.BeginGroup(layout.Board);
            try
            {
                Rect header = Local(layout.Header, layout.Board), rail = Local(layout.Rail, layout.Board);
                Rect caption = Local(layout.Caption, layout.Board), history = Local(layout.History, layout.Board);
                Fill(new Rect(0, 0, layout.Board.width, layout.Board.height), new Color(.025f, .045f, .07f, .94f));
                int index = Mathf.Clamp(display.StepIndex, 0, steps.Length - 1);
                PhraseRange(steps, index, out int first, out int last);
                if (steps[index] != null)
                {
                    string title = active ? steps[index].Symbol + "  [" + steps[index].Action + " × " + (last - first + 1) + "]" : showResult ? result : TerminalLabel(display.State);
                    if (active && showResult) title += "  ·  " + result;
                    GUI.color = Color.white;
                    GUI.Label(header, title, labelStyle);
                }
                DrawRail(rail, display, active, index, first, last, layout.Scale);
                GUI.color = Color.white;
                GUI.Label(caption, active ? TimingHint(display, index) : "입력 기록 · 테두리는 코어가 승인한 성공 판정", labelStyle);
                DrawHistory(history, steps, active ? index : -1);
            }
            finally { GUI.EndGroup(); GUI.color = saved; }
        }

        void DrawRail(Rect rail, ComboOpportunity opportunity, bool active, int index, int first, int last, float scale)
        {
            GUI.BeginGroup(rail);
            try
            {
                Rect inside = new Rect(0, 0, rail.width, rail.height);
                Fill(inside, new Color(.06f, .09f, .14f, 1));
                float diameter = Mathf.Clamp(Finite(TargetCircleDiameter, 72) * scale, .01f, Mathf.Min(rail.width, rail.height) * .88f);
                float padding = Mathf.Min(12 * scale, rail.width * .04f);
                float judgeX = Mathf.Max(diameter * .5f, rail.width - padding - diameter * .5f);
                float travel = Mathf.Max(.001f, judgeX - padding - diameter * .5f);
                var profile = opportunity.Profile;
                if (active && profile.InputMode == CommandInputMode.Rhythm)
                {
                    Band(inside, judgeX, travel, profile.BadWindow, WithAlpha(BadColor, .17f));
                    Band(inside, judgeX, travel, profile.GoodWindow, WithAlpha(GoodColor, .24f));
                    Band(inside, judgeX, travel, profile.PerfectWindow, WithAlpha(PerfectColor, .32f));
                }
                Fill(new Rect(padding, inside.height * .5f - scale, Mathf.Max(0, judgeX - padding), Mathf.Max(.01f, 2 * scale)), new Color(.23f, .36f, .46f));
                Color target = TargetColor;
                float anticipation = 0;
                if (active && profile.Steps[index] != null)
                {
                    double until = opportunity.OpenedAt + profile.Steps[index].Offset - now;
                    anticipation = profile.InputMode == CommandInputMode.SequenceOnly ? 1 : Mathf.Clamp01(1 - (float)Math.Abs(until) / Mathf.Max(.001f, AnticipationSeconds));
                }
                float pulse = pulseGrade.HasValue ? Mathf.Clamp01(1 - (float)(now - pulseStarted) / Mathf.Max(.001f, GradePulseSeconds)) : 0;
                if (pulse > 0) target = GradeColor(pulseGrade.Value);
                Rect targetRect = new Rect(judgeX - diameter * .5f, (rail.height - diameter) * .5f, diameter, diameter);
                CircleRing(targetRect, target, Mathf.Max(.01f, (2 + anticipation * 2 + pulse * 3) * scale));
                if (!active) return;
                var steps = profile.Steps;
                int from = Exposure == ApproachingNoteExposure.CurrentPhrase ? first : index;
                int to = Exposure == ApproachingNoteExposure.CurrentPhrase ? last : steps.Length - 1;
                float size = Mathf.Clamp(Finite(NoteSize, 52) * scale, .01f, Mathf.Min(rail.height * .72f, rail.width));
                for (int i = from; i <= to; i++)
                {
                    if (steps[i] == null) continue;
                    // Approved notes remain in history; the shared phrase rail stays through a roll.
                    if (i < grades.Length && grades[i].HasValue && Accepted(grades[i].Value)) continue;
                    double until = opportunity.OpenedAt + steps[i].Offset - now;
                    float x = profile.InputMode == CommandInputMode.SequenceOnly ? judgeX - (i - index) * size * 1.35f : NotePosition(judgeX, travel, until, Mathf.Max(.001f, ApproachSeconds));
                    bool next = i == index;
                    Rect note = new Rect(x - size * .5f, (rail.height - size) * .5f, size, size);
                    if (note.xMax < 0 || note.x > rail.width || float.IsNaN(x) || float.IsInfinity(x)) continue;
                    Fill(note, next ? NoteColor : new Color(.17f, .37f, .48f, 1));
                    if (next) Border(note, Color.white, Mathf.Max(.01f, 2 * scale));
                    GUI.color = new Color(.015f, .045f, .065f, 1);
                    GUI.Label(note, steps[i].Action, noteStyle);
                }
            }
            finally { GUI.EndGroup(); }
        }

        string TimingHint(ComboOpportunity opportunity, int index)
        {
            var step = opportunity.Profile.Steps[index];
            if (step == null) return "커맨드 데이터 없음";
            if (opportunity.Profile.InputMode == CommandInputMode.SequenceOnly) return "순서 입력 · 오른쪽 원의 키부터 입력";
            double until = opportunity.OpenedAt + step.Offset - now;
            string time = until > 0 ? "도달 " + until.ToString("F2") + "초" : "도달 후 " + (-until).ToString("F2") + "초";
            return "[" + step.Action + "] → 오른쪽 원  ·  " + time + "  ·  Perfect / Good / Bad 성공";
        }
        void DrawHistory(Rect area, CommandStep[] steps, int next)
        {
            float cell = area.width / steps.Length;
            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i] == null) continue;
                Rect rect = new Rect(area.x + i * cell, area.y, Mathf.Max(.01f, cell - Mathf.Min(4, cell * .08f)), area.height);
                JudgementGrade? grade = i < grades.Length ? grades[i] : null;
                Color color = grade.HasValue ? GradeColor(grade.Value) : i == next ? TargetColor : new Color(.4f, .5f, .57f);
                Fill(rect, WithAlpha(color, grade.HasValue ? .2f : .07f));
                if (grade.HasValue && Accepted(grade.Value)) Border(rect, color, Mathf.Max(.01f, rect.height * .08f));
                GUI.color = color;
                GUI.Label(rect, steps[i].Action + (grade.HasValue ? " " + GradeMark(grade.Value) : ""), historyStyle);
            }
        }
        static string GradeMark(JudgementGrade grade) => grade == JudgementGrade.Perfect ? "P" : grade == JudgementGrade.Good ? "G" : grade == JudgementGrade.Bad ? "B" : "×";
        Color GradeColor(JudgementGrade grade) => grade == JudgementGrade.Perfect ? PerfectColor : grade == JudgementGrade.Good ? GoodColor : grade == JudgementGrade.Bad ? BadColor : FailColor;
        static Color WithAlpha(Color color, float alpha) { color.a = alpha; return color; }
        static Rect Local(Rect rect, Rect parent) => new Rect(rect.x - parent.x, rect.y - parent.y, rect.width, rect.height);
        void Band(Rect rail, float judgeX, float travel, float tolerance, Color color)
        {
            float halfWidth = travel * Mathf.Max(0, tolerance) / Mathf.Max(.001f, ApproachSeconds);
            float from = Mathf.Max(rail.x, judgeX - halfWidth), to = Mathf.Min(rail.xMax, judgeX + halfWidth);
            Fill(new Rect(from, rail.y, Mathf.Max(0, to - from), rail.height), color);
        }
        void EnsureStyles(float scale)
        {
            if (!fallbackFont) fallbackFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Noto Sans CJK KR", "Arial" }, 24);
            if (noteStyle == null) noteStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            if (labelStyle == null) labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
            if (historyStyle == null) historyStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Clip };
            noteStyle.font = labelStyle.font = historyStyle.font = DisplayFont ? DisplayFont : fallbackFont;
            noteStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, NoteFontSize) * scale));
            labelStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, LabelFontSize) * scale));
            historyStyle.fontSize = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(1, LabelFontSize - 3) * scale));
            if (!circle)
            {
                circle = new Texture2D(64, 64, TextureFormat.RGBA32, false) { name = "Approaching notes procedural circle", hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color[64 * 64];
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                {
                    float dx = x - 31.5f, dy = y - 31.5f;
                    pixels[y * 64 + x] = new Color(1, 1, 1, Mathf.Clamp01(32 - Mathf.Sqrt(dx * dx + dy * dy)));
                }
                circle.SetPixels(pixels); circle.Apply();
            }
        }
        void Circle(Rect rect, Color color) { GUI.color = color; GUI.DrawTexture(rect, circle); }
        void CircleRing(Rect rect, Color color, float thickness)
        {
            Circle(rect, color);
            float inset = Mathf.Clamp(thickness, 0, Mathf.Min(rect.width, rect.height) * .5f);
            Circle(new Rect(rect.x + inset, rect.y + inset, Mathf.Max(.01f, rect.width - inset * 2), Mathf.Max(.01f, rect.height - inset * 2)), new Color(.06f, .09f, .14f));
        }
        static void Fill(Rect rect, Color color) { GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); }
        static void Border(Rect r, Color color, float requestedThickness)
        {
            float t = Mathf.Clamp(requestedThickness, 0, Mathf.Min(r.width, r.height) * .5f);
            Fill(new Rect(r.x, r.y, r.width, t), color); Fill(new Rect(r.x, r.yMax - t, r.width, t), color);
            Fill(new Rect(r.x, r.y + t, t, Mathf.Max(0, r.height - t * 2)), color); Fill(new Rect(r.xMax - t, r.y + t, t, Mathf.Max(0, r.height - t * 2)), color);
        }
        static bool Pressed(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Enum.TryParse(key.ToString(), true, out Key inputKey) && inputKey != Key.None && Keyboard.current[inputKey].wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(key);
#else
            return false;
#endif
        }
        void ResetPresentation()
        {
            current = lastPresented = null; trackedId = result = null; grades = new JudgementGrade?[0];
            wasActive = false; pulseGrade = null; pulseStarted = double.NegativeInfinity; resultUntil = 0;
        }
        void OnDisable() { ResetPresentation(); inputFrame = -1; }
        void OnDestroy() { if (fallbackFont) Destroy(fallbackFont); if (circle) Destroy(circle); }
    }
}
