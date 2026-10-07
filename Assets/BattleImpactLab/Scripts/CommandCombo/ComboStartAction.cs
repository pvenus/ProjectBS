using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BattleImpactLab
{
    [DefaultExecutionOrder(-18000)]
    public sealed class ComboStartAction : MonoBehaviour
    {
        public ComboCoordinator Coordinator;
        public KeyCode StartKey = KeyCode.Space;
        public KeyCode CancelKey = KeyCode.C;
        [Min(0)] public float StartCooldown = .5f;
        KeyCode startKey, cancelKey;
        float cooldown;
        double nextStart;
        void Awake()
        {
            if (Coordinator == null) Coordinator = GetComponent<ComboCoordinator>();
            startKey = StartKey; cancelKey = CancelKey; cooldown = Mathf.Max(0, StartCooldown);
        }
        void Update()
        {
            if (Coordinator == null || Coordinator.Combat == null || !Coordinator.Combat.InputAllowed) return;
            if (Pressed(cancelKey)) Coordinator.CancelCombo();
            if (Coordinator.CanAcceptCommands && Pressed(startKey) && Coordinator.ClockNow >= nextStart && Coordinator.TryStartManualAction())
                nextStart = Coordinator.ClockNow + cooldown;
        }
        static bool Pressed(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            string name = key.ToString();
            if (Enum.TryParse(name, true, out Key inputKey) && inputKey != Key.None &&
                Keyboard.current != null && Keyboard.current[inputKey].wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            return Input.GetKeyDown(key);
#else
            return false;
#endif
        }
    }
}
