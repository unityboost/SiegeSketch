using SiegeSketch.Runtime.Core;
using UnityEngine;

namespace SiegeSketch.Runtime.Feedback
{
    /// <summary>
    /// P0 UI phase visibility controller.
    ///
    /// Planning / PathValidated:
    /// - title + hint visible
    /// - planning RETRY / RAID buttons visible
    /// - prototype HUD visible (PATH counter)
    ///
    /// Raid:
    /// - planning title/hint/buttons hidden
    /// - prototype HUD visible (timer)
    ///
    /// Result:
    /// - planning UI hidden
    /// - prototype HUD hidden
    /// - RaidResultPanel is handled independently by RaidResultUI
    /// </summary>
    public sealed class RaidPhaseUIController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RaidSessionManager sessionManager;

        [Header("Planning UI")]
        [SerializeField] private GameObject titleObject;
        [SerializeField] private GameObject hintObject;
        [SerializeField] private GameObject retryButtonObject;
        [SerializeField] private GameObject raidButtonObject;

        [Header("Prototype HUD")]
        [SerializeField] private GameObject prototypeHudRoot;

        private RaidSessionManager.RaidState lastState;
        private bool initialized;

        private void Awake()
        {
            RefreshNow();
        }

        private void Update()
        {
            if (sessionManager == null)
            {
                return;
            }

            RaidSessionManager.RaidState state =
                sessionManager.CurrentState;

            if (!initialized || state != lastState)
            {
                ApplyState(state);
            }
        }

        public void RefreshNow()
        {
            if (sessionManager == null)
            {
                return;
            }

            ApplyState(sessionManager.CurrentState);
        }

        private void ApplyState(
            RaidSessionManager.RaidState state)
        {
            initialized = true;
            lastState = state;

            bool planning =
                state == RaidSessionManager.RaidState.Planning ||
                state == RaidSessionManager.RaidState.PathValidated;

            bool raid =
                state == RaidSessionManager.RaidState.Raid;

            bool result =
                state == RaidSessionManager.RaidState.Result;

            SetActiveSafe(titleObject, planning);
            SetActiveSafe(hintObject, planning);
            SetActiveSafe(retryButtonObject, planning);
            SetActiveSafe(raidButtonObject, planning);

            // RaidPrototypeHUD internally chooses PATH vs timer.
            // It is only needed before/during the raid, never on Result.
            SetActiveSafe(
                prototypeHudRoot,
                planning || raid);

            // Explicit local variable keeps intent obvious in inspector/debugging.
            _ = result;
        }

        private static void SetActiveSafe(
            GameObject target,
            bool active)
        {
            if (target != null &&
                target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }
    }
}
