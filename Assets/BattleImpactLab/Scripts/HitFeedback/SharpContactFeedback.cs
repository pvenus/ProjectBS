using UnityEngine;
using System.Collections.Generic;

namespace BattleImpactLab
{
    // Option 2's dominant slash is emitted only after positive native damage.
    // It shares the same contact-dedup/pool presenter as the other visual styles.
    public sealed class SharpContactFeedback : MonoBehaviour
    {
        public NativePresentationEvents Events;
        public HitFeedbackProfile Profile;
        public Font FontOverride;
        [Header("Slash and ink tuning when Profile is unassigned")]
        [Min(.05f)] public float EffectLifetime = .8f;
        [Min(0)] public float EffectHoldSeconds = .45f;
        [Range(0, 1)] public float EffectOpacity = 1;
        [Min(0)] public float SlashLength = 2.8f;
        [Min(0)] public float SlashWidth = .10f;
        [Range(0, 8)] public int InkDotCount = 5;
        [Min(.01f)] public float InkRadius = .065f;
        HitFeedbackPresenter presenter;
        HitFeedbackProfile fallbackProfile;
        int untaggedReceipt;
        readonly Dictionary<string,string> syllables = new Dictionary<string,string>();
        readonly Queue<string> receiptOrder = new Queue<string>();

        void Awake()
        {
            presenter = gameObject.AddComponent<HitFeedbackPresenter>();
            presenter.FontOverride = FontOverride;
            if (Profile == null)
            {
                fallbackProfile = ScriptableObject.CreateInstance<HitFeedbackProfile>();
                fallbackProfile.TextSize = .13f;
                fallbackProfile.TextOffset = new Vector2(0, .35f);
                fallbackProfile.TextColor = new Color(.4f, .9f, 1f);
                fallbackProfile.SlashLength = SlashLength;
                fallbackProfile.SlashWidth = SlashWidth;
                fallbackProfile.Lifetime = EffectLifetime;
                fallbackProfile.EffectHoldSeconds = EffectHoldSeconds;
                fallbackProfile.EffectOpacity = EffectOpacity;
                fallbackProfile.InkDotCount = InkDotCount;
                fallbackProfile.InkRadius = InkRadius;
                fallbackProfile.InkColor = new Color(.08f, .12f, .16f);
            }
            presenter.Profile = Profile != null ? Profile : fallbackProfile;
            presenter.SortingOrder = 11980;
        }
        void OnEnable() { if (presenter != null) presenter.enabled = true; if (Events != null) { Events.DamageApplied += Damage; Events.CommandStarting += Command; Events.CommandCommitted += Command; Events.Ticked += Tick; } }
        void Command(NativeAttackCue cue)
        {
            if (string.IsNullOrEmpty(cue.Receipt)) return;
            if (!syllables.ContainsKey(cue.Receipt)) receiptOrder.Enqueue(cue.Receipt);
            syllables[cue.Receipt] = cue.Syllable;
            while (receiptOrder.Count > 256) syllables.Remove(receiptOrder.Dequeue());
        }
        void Damage(NativeDamageCue cue)
        {
            if (cue.Attacker == null || cue.Target == null || cue.Damage <= 0 || float.IsNaN(cue.Damage) || float.IsInfinity(cue.Damage) || presenter == null) return;
            var attacker = cue.Attacker.GetComponentInParent<BattleActorBridge>();
            var target = cue.Target.GetComponentInParent<BattleActorBridge>();
            if (attacker == null || !attacker.IsPlayer) return;
            Vector2 direction = SideDepthPolicy.AttackAim((Vector2)(cue.Target.transform.position - cue.Attacker.transform.position));
            presenter.Contact(new HitContact {
                ExecutionId = string.IsNullOrEmpty(cue.CommandReceipt) ? "native-hit-" + (++untaggedReceipt) : cue.CommandReceipt,
                TargetRootId = (target != null ? target.GetInstanceID() : cue.Target.GetInstanceID()).ToString(), SubHitIndex = 0,
                // Whitespace suppresses text without triggering the shared presenter's
                // empty-symbol fallback. Basic attacks never invent a 덩 syllable.
                Symbol = !string.IsNullOrEmpty(cue.CommandReceipt) && syllables.TryGetValue(cue.CommandReceipt, out string syllable) ? syllable : " ", Point = cue.Target.transform.position, Direction = direction, At = cue.At
            });
        }
        void Tick(double at) { if (presenter != null) presenter.Tick(at); }
        void OnDisable()
        {
            if (Events != null) { Events.DamageApplied -= Damage; Events.CommandStarting -= Command; Events.CommandCommitted -= Command; Events.Ticked -= Tick; }
            syllables.Clear(); receiptOrder.Clear();
            if (presenter != null) presenter.enabled = false;
        }
        void OnDestroy() { if (fallbackProfile != null) Destroy(fallbackProfile); }
    }
}
