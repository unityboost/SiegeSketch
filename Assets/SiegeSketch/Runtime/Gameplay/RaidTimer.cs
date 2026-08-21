using SiegeSketch.Runtime.Core;
using UnityEngine;

namespace SiegeSketch.Runtime.Gameplay
{
    /// <summary>
    /// P0 raid timeout controller.
    ///
    /// Starts when RaidSessionManager enters Raid, stops on any result/reset,
    /// and ends the raid in defeat if the time limit reaches zero.
    /// </summary>
    public sealed class RaidTimer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RaidSessionManager sessionManager;

        [Header("Timer")]
        [SerializeField, Min(1f)] private float timeLimit = 45f;

        [Header("Debug")]
        [SerializeField] private bool logTimeout = true;

        private bool running;

        public float TimeLimit => timeLimit;
        public float RemainingTime { get; private set; }
        public float ElapsedTime => Mathf.Max(0f, timeLimit - RemainingTime);
        public bool IsRunning => running;

        private void Awake()
        {
            RemainingTime = timeLimit;
        }

        private void OnEnable()
        {
            if (sessionManager == null)
            {
                return;
            }

            sessionManager.RaidStarted += HandleRaidStarted;
            sessionManager.RaidReset += HandleRaidReset;
            sessionManager.RaidFinished += HandleRaidFinished;
        }

        private void OnDisable()
        {
            if (sessionManager == null)
            {
                return;
            }

            sessionManager.RaidStarted -= HandleRaidStarted;
            sessionManager.RaidReset -= HandleRaidReset;
            sessionManager.RaidFinished -= HandleRaidFinished;
        }

        private void Update()
        {
            if (!running || sessionManager == null)
            {
                return;
            }

            if (sessionManager.CurrentState != RaidSessionManager.RaidState.Raid)
            {
                running = false;
                return;
            }

            RemainingTime =
                Mathf.Max(
                    0f,
                    RemainingTime - Time.deltaTime);

            if (RemainingTime > 0f)
            {
                return;
            }

            running = false;

            if (logTimeout)
            {
                Debug.Log(
                    "[Siege Sketch] Raid timer reached 0 -> TIME OUT -> DEFEAT.",
                    this);
            }

            sessionManager.FinishRaid(false);
        }

        private void HandleRaidStarted()
        {
            RemainingTime = timeLimit;
            running = true;

            if (logTimeout)
            {
                Debug.Log(
                    "[Siege Sketch] Raid timer started: " +
                    timeLimit.ToString("0.0") +
                    " s.",
                    this);
            }
        }

        private void HandleRaidReset()
        {
            running = false;
            RemainingTime = timeLimit;
        }

        private void HandleRaidFinished(bool victory)
        {
            running = false;
        }

        public void ResetTimer()
        {
            running = false;
            RemainingTime = timeLimit;
        }
    }
}
