using System;
using UnityEditor;
using UnityEngine;

namespace BattleImpactLab.EditorTools
{
    public static class MotionBoundaryChecks
    {
        [MenuItem("Tools/Battle Impact Lab/Check Motion Boundaries")]
        public static void Run()
        {
            const double started = 10;
            const float start = .04f, end = .22f;
            Require(!EvadeWindow.Contains(started + start - .000001, started, start, end), "Before iframe start");
            Require(EvadeWindow.Contains(started + start, started, start, end), "Inclusive iframe start");
            Require(EvadeWindow.Contains(started + end - .000001, started, start, end), "Before iframe end");
            Require(!EvadeWindow.Contains(started + end, started, start, end), "Exclusive iframe end");
            Require(!EvadeWindow.Contains(started, started, 0, 0), "Empty window");
            var go = new GameObject("MotionBoundaryCheck");
            try
            {
                go.AddComponent<Rigidbody2D>();
                go.AddComponent<BoxCollider2D>();
                var motion = go.AddComponent<MotionController>();
                motion.Initialize();
                motion.BlockingLayers = 0;
                Require(motion.BeginEvade(Vector2.right, started), "First evade accepted");
                Require(!motion.BeginEvade(Vector2.up, started), "Repeated evade rejected");
                motion.Tick(started + start, 0);
                Require(motion.IsInvulnerable, "Runtime inclusive boundary");
                Vector2 pausedAt = go.GetComponent<Rigidbody2D>().position;
                motion.Tick(started + start, 0);
                Require(go.GetComponent<Rigidbody2D>().position == pausedAt, "Shared clock pause freezes movement");
                motion.Cancel();
                Require(!motion.IsInvulnerable && !motion.IsBusy, "Cancel removes immunity and movement lock");
                var contact = new HitContact { At = started + 1, Direction = Vector2.right };
                Vector2 before = go.GetComponent<Rigidbody2D>().position;
                Require(motion.React(contact, new ReactionProfile { IsBoss = true, Distance = 5, ControlDuration = 5, BossDisplacementCap = .08f, BossControlCap = .03f }), "Boss reaction accepted");
                Require(Vector2.Distance(before, go.GetComponent<Rigidbody2D>().position) <= .08001f, "Boss displacement capped");
                motion.Tick(contact.At + .030001, 0);
                Require(!motion.IsBusy, "Boss control capped");
                Debug.Log("Battle Impact Lab motion boundaries passed (editor checks; Play Mode/collision proof remains separate).");
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        static void Require(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("Motion check failed: " + name);
        }
    }
}
