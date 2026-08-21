using SiegeSketch.Runtime.Core;
using UnityEngine;

namespace SiegeSketch.Runtime.Squad
{
    /// <summary>
    /// P0 defeat rule: if no living soldiers remain during a Raid,
    /// end the raid as a defeat.
    ///
    /// This monitor is danger-agnostic: cannon, mines and future traps all
    /// contribute automatically because SoldierAgent is the single health source.
    /// </summary>
    public sealed class SquadDefeatMonitor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RaidSessionManager sessionManager;
        [SerializeField] private Transform squadRoot;

        [Header("Debug")]
        [SerializeField] private bool logDefeat = true;

        private bool defeatSent;

        public int AliveCount { get; private set; }

        private void Awake()
        {
            if (squadRoot == null)
            {
                squadRoot = transform;
            }
        }

        private void Update()
        {
            if (sessionManager == null ||
                sessionManager.CurrentState != RaidSessionManager.RaidState.Raid)
            {
                defeatSent = false;
                return;
            }

            AliveCount = CountLivingSoldiers();

            if (!defeatSent && AliveCount <= 0)
            {
                defeatSent = true;

                if (logDefeat)
                {
                    Debug.Log(
                        "[Siege Sketch] No living soldiers remain -> DEFEAT.",
                        this);
                }

                sessionManager.FinishRaid(false);
            }
        }

        private int CountLivingSoldiers()
        {
            if (squadRoot == null)
            {
                return 0;
            }

            SoldierAgent[] agents =
                squadRoot.GetComponentsInChildren<SoldierAgent>(true);

            int alive = 0;

            for (int i = 0; i < agents.Length; i++)
            {
                SoldierAgent agent = agents[i];

                if (agent == null ||
                    agent.IsDead ||
                    !agent.gameObject.activeInHierarchy)
                {
                    continue;
                }

                alive++;
            }

            return alive;
        }
    }
}
