using System;
using System.Collections.Generic;
using UnityEngine;

namespace BattleImpactLab
{
    /// <summary>Portable example actor. A host game can replace this with its own BattleActorBridge.</summary>
    public sealed class SpriteBattleActor : BattleActorBridge
    {
        public SpriteRenderer Body;
        public bool Player, Boss;
        [Min(1)] public float MaxHealth = 300;
        public Rect MovementBounds = new Rect(-8, -3, 16, 6);
        public LayerMask BlockingLayers;
        [Min(0)] public float CollisionSkin = .015f;
        [Min(.01f)] public float MaximumMovePerCall = .5f;
        [Min(0)] public float MaximumStaggerSeconds = 1.5f;
        [Min(0)] public float BossStaggerCap = .15f;
        [Range(0, 1)] public float BossMovementMultiplier = .35f;
        public Color AliveTint = Color.white;
        public Color CorpseTint = new Color(.45f, .45f, .45f, 1);
        public bool SortByDepth = true;
        public int BaseSortingOrder = 100;
        public float Health { get; private set; }
        public bool Dead => initialized && Health <= 0;
        public override bool IsAlive => isActiveAndEnabled && !Dead;
        public override bool CanAct => isActiveAndEnabled && !Dead && now >= staggerUntil;
        public override bool CanMove => CanAct;
        public override bool ExternalMovementActive => now < externalMovementUntil;
        public override bool IsBoss => Boss;
        public override bool IsPlayer => Player;
        public override Transform VisualRoot => Body != null ? Body.transform : transform;
        public bool Invulnerable => now < invulnerableUntil;

        double now, staggerUntil, invulnerableUntil, externalMovementUntil;
        bool initialized;
        Collider2D bodyCollider;
        readonly RaycastHit2D[] hits = new RaycastHit2D[16];
        readonly HashSet<string> damageReceipts = new HashSet<string>();
        readonly Queue<string> receiptOrder = new Queue<string>();

        void Awake() { Initialize(); }
        void Initialize()
        {
            if (initialized) return;
            initialized = true;
            Health = Mathf.Max(1, Finite(MaxHealth) ? MaxHealth : 300);
            if (Body == null) Body = GetComponentInChildren<SpriteRenderer>();
            bodyCollider = GetComponent<Collider2D>();
            if (Body != null) Body.color = AliveTint;
        }

        public override void Tick(double at)
        {
            Initialize();
            if (!Finite(at) || at < now) return;
            now = at;
            if (Body != null && SortByDepth) Body.sortingOrder = SideDepthPolicy.SortingOrder(Position.y, BaseSortingOrder);
        }

        // Called only by an actual damage producer, never by animation or a command view.
        public bool TryReceiveDamage(float requestedDamage, string receipt, int subHit, double at,
            out float actualDamage, out bool died)
        {
            actualDamage = 0;
            died = false;
            Tick(at);
            if (!isActiveAndEnabled || Dead || Invulnerable || !Finite(at) || at < now ||
                !Finite(requestedDamage) || requestedDamage <= 0 || string.IsNullOrEmpty(receipt)) return false;
            string key = receipt + ":hit:" + subHit;
            if (!damageReceipts.Add(key)) return false;
            receiptOrder.Enqueue(key);
            while (receiptOrder.Count > 256) damageReceipts.Remove(receiptOrder.Dequeue());
            actualDamage = Mathf.Min(Health, requestedDamage);
            Health = Mathf.Max(0, Health - actualDamage);
            died = Health <= 0;
            // Keep the actor visible on hits and on death. No renderer-enable lease is acquired.
            if (died && Body != null) { var tint = CorpseTint; tint.a = 1; Body.color = tint; }
            return actualDamage > 0;
        }

        public override void Stagger(float seconds, double at)
        {
            Tick(at);
            if (!Finite(at) || at < now || Dead || !Finite(seconds)) return;
            float cap = Boss ? Mathf.Min(MaximumStaggerSeconds, BossStaggerCap) : MaximumStaggerSeconds;
            staggerUntil = Math.Max(staggerUntil, now + Mathf.Clamp(seconds, 0, Mathf.Max(0, cap)));
        }

        public void BeginInvulnerability(float seconds, double at)
        {
            Tick(at);
            if (Finite(at) && at >= now && Finite(seconds) && !Dead)
                invulnerableUntil = Math.Max(invulnerableUntil, now + Mathf.Clamp(seconds, 0, 2));
        }

        public void MarkExternalMovement(float seconds, double at)
        {
            Tick(at);
            if (Finite(at) && at >= now && Finite(seconds))
                externalMovementUntil = Math.Max(externalMovementUntil, now + Mathf.Clamp(seconds, 0, 2));
        }

        public override Vector2 SweepMove(Vector2 requestedDisplacement)
        {
            Initialize();
            if (!isActiveAndEnabled || Dead || !Finite(requestedDisplacement.x) || !Finite(requestedDisplacement.y)) return Vector2.zero;
            Vector2 origin = Position;
            float cap = Finite(MaximumMovePerCall) ? Mathf.Max(.01f, MaximumMovePerCall) : .5f;
            var displacement = Vector2.ClampMagnitude(requestedDisplacement, cap);
            if (Boss && !Player) displacement *= Mathf.Clamp01(BossMovementMultiplier);
            var destination = origin + displacement;
            if (Finite(MovementBounds.xMin) && Finite(MovementBounds.xMax) && MovementBounds.width > 0)
                destination.x = Mathf.Clamp(destination.x, MovementBounds.xMin, MovementBounds.xMax);
            if (Finite(MovementBounds.yMin) && Finite(MovementBounds.yMax) && MovementBounds.height > 0)
                destination.y = Mathf.Clamp(destination.y, MovementBounds.yMin, MovementBounds.yMax);
            displacement = destination - origin;
            float distance = displacement.magnitude;
            if (bodyCollider != null && bodyCollider.enabled && BlockingLayers.value != 0 && distance > .00001f)
            {
                // The sample deliberately moves transforms; synchronize before querying their colliders.
                Physics2D.SyncTransforms();
                var filter = new ContactFilter2D();
                filter.SetLayerMask(BlockingLayers);
                filter.useTriggers = false;
                // Static colliders share a null attached body; do not exclude every static wall as a sibling.
                // The explicit hierarchy filter below excludes only this actor's own colliders.
                int count = bodyCollider.Cast(displacement / distance, filter, hits, distance + Mathf.Max(0, CollisionSkin), false);
                float permitted = distance;
                for (int i = 0; i < count; i++)
                    if (hits[i].collider != null && hits[i].collider != bodyCollider && !hits[i].collider.transform.IsChildOf(transform))
                        permitted = Mathf.Min(permitted, Mathf.Max(0, hits[i].distance - Mathf.Max(0, CollisionSkin)));
                displacement *= permitted / distance;
            }
            var position = transform.position;
            position.x += displacement.x;
            position.y += displacement.y;
            transform.position = position;
            return displacement;
        }

        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
