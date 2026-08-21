using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Gameplay;
using SiegeSketch.Runtime.Path;
using UnityEngine;
using UnityEngine.UI;

namespace SiegeSketch.Runtime.Feedback
{
    /// <summary>
    /// Minimal P0 HUD V1.1.
    /// Directly reads RaidPathDrawer V2.4 every frame.
    /// </summary>
    public sealed class RaidPrototypeHUD : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RaidSessionManager sessionManager;
        [SerializeField] private RaidTimer raidTimer;
        [SerializeField] private RaidPathDrawer pathDrawer;
        [SerializeField] private Text timerText;
        [SerializeField] private Text pathBudgetText;

        private void Update()
        {
            UpdateTimer();
            UpdatePathBudget();
        }

        private void UpdateTimer()
        {
            if (timerText == null ||
                sessionManager == null ||
                raidTimer == null)
            {
                return;
            }

            bool show =
                sessionManager.CurrentState ==
                RaidSessionManager.RaidState.Raid;

            timerText.gameObject.SetActive(show);

            if (!show)
            {
                return;
            }

            int seconds =
                Mathf.CeilToInt(
                    raidTimer.RemainingTime);

            timerText.text =
                seconds.ToString();
        }

        private void UpdatePathBudget()
        {
            if (pathBudgetText == null ||
                sessionManager == null ||
                pathDrawer == null)
            {
                return;
            }

            bool show =
                sessionManager.CurrentState ==
                    RaidSessionManager.RaidState.Planning ||
                sessionManager.CurrentState ==
                    RaidSessionManager.RaidState.PathValidated;

            pathBudgetText.gameObject.SetActive(show);

            if (!show)
            {
                return;
            }

            int used =
                pathDrawer.WorkingLength <= 0.001f
                    ? 0
                    : Mathf.CeilToInt(pathDrawer.WorkingLength);

            int max =
                Mathf.RoundToInt(pathDrawer.MaxPathLength);

            pathBudgetText.text =
                "PATH " +
                used +
                " / " +
                max;

            bool warning =
                pathDrawer.IsOverPathBudget ||
                !pathDrawer.PathStayedInsidePlayableArea;

            pathBudgetText.color =
                warning
                    ? new Color(0.95f, 0.18f, 0.14f, 1f)
                    : Color.white;
        }
    }
}
