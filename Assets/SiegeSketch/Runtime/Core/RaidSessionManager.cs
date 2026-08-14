using System;
using UnityEngine;

namespace SiegeSketch.Runtime.Core
{
    /// <summary>
    /// Controls the high-level state of a Siege Sketch raid session.
    /// Prototype 0 flow:
    /// Planning -> PathValidated -> Raid -> Result -> Planning
    /// </summary>
    public sealed class RaidSessionManager : MonoBehaviour
    {
        public enum RaidState
        {
            Planning,
            PathValidated,
            Raid,
            Result
        }

        [SerializeField]
        private RaidState currentState = RaidState.Planning;

        public RaidState CurrentState => currentState;

        public bool IsPlanning =>
            currentState == RaidState.Planning ||
            currentState == RaidState.PathValidated;

        public bool CanLaunchRaid =>
            currentState == RaidState.PathValidated;

        public event Action<RaidState> StateChanged;
        public event Action RaidStarted;
        public event Action RaidReset;
        public event Action<bool> RaidFinished;

        private void Awake()
        {
            SetState(RaidState.Planning, true);
        }

        /// <summary>
        /// Called when the player's route becomes valid.
        /// </summary>
        public void NotifyPathValidated()
        {
            if (currentState != RaidState.Planning &&
                currentState != RaidState.PathValidated)
            {
                return;
            }

            SetState(RaidState.PathValidated);
        }

        /// <summary>
        /// Called when the current route is no longer valid.
        /// </summary>
        public void NotifyPathInvalidated()
        {
            if (currentState != RaidState.PathValidated)
            {
                return;
            }

            SetState(RaidState.Planning);
        }

        /// <summary>
        /// Attempts to start the raid.
        /// Returns true only when the path had previously been validated.
        /// </summary>
        public bool TryStartRaid()
        {
            if (!CanLaunchRaid)
            {
                return false;
            }

            SetState(RaidState.Raid);
            RaidStarted?.Invoke();

            return true;
        }

        /// <summary>
        /// Ends the current raid and enters the Result state.
        /// </summary>
        public void FinishRaid(bool victory)
        {
            if (currentState != RaidState.Raid)
            {
                return;
            }

            SetState(RaidState.Result);
            RaidFinished?.Invoke(victory);
        }

        /// <summary>
        /// Resets the prototype to a fresh Planning state.
        /// Scene objects will subscribe to RaidReset later.
        /// </summary>
        public void ResetRaid()
        {
            SetState(RaidState.Planning);
            RaidReset?.Invoke();
        }

        private void SetState(RaidState newState, bool force = false)
        {
            if (!force && currentState == newState)
            {
                return;
            }

            currentState = newState;
            StateChanged?.Invoke(currentState);

            Debug.Log($"[Siege Sketch] Raid state -> {currentState}", this);
        }
    }
}
